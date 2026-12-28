use std::sync::Arc;
use std::time::Duration;

use amp_audio::output::PlaybackSource;
use amp_audio::snapcast::SnapcastConnection;
use amp_core::state::{AmpState, ChangeSource, Channels, SharedState, SnapserverAddress, Track, check_crossover_hz, check_delay_usec, check_eq_band, check_eq_gain_db, check_gain_tenths_db, check_volume_db};
use tokio::sync::{Mutex, mpsc, watch};
use tonic::{Request, Response, Status};
use tokio_stream::wrappers::ReceiverStream;

use crate::proto::amp::{amp_service_server::AmpService, AmpSettings, SetLanguageRequest, SetLanguageResponse, SetMasterVolumeRequest, SetMasterVolumeResponse, SetSettingsResponse, SetTrackRequest, SetTrackResponse, TrackDto, WatchStateRequest, WatchStateResponse};

const CONNECT_TIMEOUT: Duration = Duration::from_secs(2);
const MONITOR_BUFFER_SIZE: usize = 1;

pub struct MaestroService {
    state: SharedState,
    slot: PlaybackSource,
    // Held for the whole handshake so concurrent handshakes run one at a time.
    current_watch_number: Arc<Mutex<u64>>,
    state_changes: watch::Receiver<()>,
}

impl MaestroService {
    pub fn new(state: SharedState, slot: PlaybackSource) -> Self {
        let (change_sender, state_changes) = watch::channel(());
        state
            .write()
            .expect("state lock poisoned")
            .change_listeners
            .push(Box::new(move |source| {
                if source == ChangeSource::Local {
                    change_sender.send_replace(());
                }
            }));
        Self { state, slot, current_watch_number: Arc::default(), state_changes }
    }
}

#[tonic::async_trait]
impl AmpService for MaestroService {

    type WatchStateStream = ReceiverStream<Result<WatchStateResponse, Status>>;

    async fn watch_state(
        &self,
        request: Request<WatchStateRequest>,
    ) -> Result<Response<Self::WatchStateStream>, Status> {
        let req = request.into_inner();

        if req.snapcast_host.trim().is_empty() {
            return Err(Status::invalid_argument("snapcast_host must not be empty"));
        }
        let port = u16::try_from(req.snapcast_port)
            .ok()
            .filter(|p| *p != 0)
            .ok_or_else(|| Status::invalid_argument("snapcast_port must be between 1 and 65535"))?;

        let mut current_watch_number = self.current_watch_number.lock().await;

        // Silence the output first, then stop the old stream and clear the old config.
        let old = self.slot.lock().expect("slot lock poisoned").take();
        if let Some(old) = old {
            old.stop().await;
        }
        self.state.write().expect("state lock poisoned").snapserver = None;

        let connection = SnapcastConnection::connect(req.snapcast_host.clone(), port, CONNECT_TIMEOUT)
            .await
            .map_err(|e| {
                eprintln!("failed to connect to snapserver: {e}");
                Status::failed_precondition(e)
            })?;

        // Let the audio output start playing this stream.
        *self.slot.lock().expect("slot lock poisoned") = Some(connection);
        {
            let mut state = self.state.write().expect("state lock poisoned");
            state.snapserver = Some(SnapserverAddress { host: req.snapcast_host, port });
            state.set_maestro_connected(true);
        }
        *current_watch_number += 1;
        let watch_number = *current_watch_number;

        let track = req.track.map(track_from_dto);
        self.state
            .write()
            .expect("state lock poisoned")
            .update(ChangeSource::Maestro, |state| state.set_track(track));

        println!("Connection successful!");

        let (sender, receiver) = mpsc::channel(MONITOR_BUFFER_SIZE);

        let state = self.state.clone();
        let slot = self.slot.clone();
        let current_watch_number = self.current_watch_number.clone();
        let mut state_changes = self.state_changes.clone();

        tokio::spawn(async move {
            loop {
                state_changes.mark_unchanged();
                let response = WatchStateResponse {
                    settings: Some(settings_snapshot(&state.read().expect("state lock poisoned"))),
                };
                if sender.send(Ok(response)).await.is_err() {
                    break;
                }
                tokio::select! {
                    _ = sender.closed() => break,
                    Ok(()) = state_changes.changed() => {}
                }
            }

            let current_watch_number = current_watch_number.lock().await;
            if *current_watch_number != watch_number {
                return;
            }
            let connection = slot.lock().expect("slot lock poisoned").take();
            if let Some(connection) = connection {
                connection.stop().await;
            }
            let mut state = state.write().expect("state lock poisoned");
            state.snapserver = None;
            state.update(ChangeSource::Maestro, |state| {
                state.set_maestro_connected(false);
                state.set_track(None);
            });
        });

        Ok(Response::new(ReceiverStream::new(receiver)))
    }

    async fn set_settings(
        &self,
        request: Request<AmpSettings>,
    ) -> Result<Response<SetSettingsResponse>, Status> {
        let settings = request.into_inner();
        let volume_db = settings.volume_db.map(check_volume_db).transpose().map_err(Status::invalid_argument)?;
        let gain_tenths_db = settings.gain_tenths_db.map(check_gain_tenths_db).transpose().map_err(Status::invalid_argument)?;
        let delay_usec = settings.delay_usec.map(check_delay_usec).transpose().map_err(Status::invalid_argument)?;
        let crossover_hz = settings.crossover_hz.map(check_crossover_hz).transpose().map_err(Status::invalid_argument)?;
        let eq_gains_db = settings
            .eq_gains_db
            .into_iter()
            .map(|(band, gain_db)| Ok((check_eq_band(band)?, i32::from(check_eq_gain_db(gain_db)?))))
            .collect::<Result<Vec<_>, String>>()
            .map_err(Status::invalid_argument)?;

        let mut state = self.state.write().expect("state lock poisoned");
        state.update(ChangeSource::Maestro, |state| {
            if let Some(volume_db) = volume_db {
                state.set_volume_db(volume_db).map_err(Status::invalid_argument)?;
            }
            if let Some(gain_tenths_db) = gain_tenths_db {
                state.set_gain_tenths_db(gain_tenths_db.into()).map_err(Status::invalid_argument)?;
            }
            if let Some(delay_usec) = delay_usec {
                state.set_delay_usec(delay_usec).map_err(Status::invalid_argument)?;
            }
            if let Some(crossover_hz) = crossover_hz {
                state.set_crossover_hz(crossover_hz).map_err(Status::invalid_argument)?;
            }
            for (band, gain_db) in eq_gains_db {
                state.set_eq_gain_db(band, gain_db).map_err(Status::invalid_argument)?;
            }
            if let Some(phase) = settings.phase {
                state.set_phase(phase);
            }
            if let Some(muted) = settings.muted {
                state.set_muted(muted);
            }
            if let Some(solo) = settings.solo {
                state.set_solo(solo);
            }
            if let Some(woofer_exists) = settings.woofer_exists {
                state.set_woofer_exists(woofer_exists);
            }
            if let Some(solo_exists) = settings.solo_exists {
                state.set_solo_exists(solo_exists);
            }
            if let Some(name) = settings.name {
                state.set_name(name);
            }
            let channels = state.channels;
            state.set_channels(Channels {
                left: settings.left.unwrap_or(channels.left),
                right: settings.right.unwrap_or(channels.right),
                woofer: settings.woofer.unwrap_or(channels.woofer),
            });
            Ok::<(), Status>(())
        })?;

        Ok(Response::new(SetSettingsResponse {}))
    }

    async fn set_track(
        &self,
        request: Request<SetTrackRequest>,
    ) -> Result<Response<SetTrackResponse>, Status> {
        let track = request.into_inner().track.map(track_from_dto);
        self.state
            .write()
            .expect("state lock poisoned")
            .update(ChangeSource::Maestro, |state| state.set_track(track));
        Ok(Response::new(SetTrackResponse {}))
    }

    async fn set_master_volume(
        &self,
        request: Request<SetMasterVolumeRequest>,
    ) -> Result<Response<SetMasterVolumeResponse>, Status> {
        let master_volume_percent = request.into_inner().master_volume_percent;
        self.state
            .write()
            .expect("state lock poisoned")
            .update(ChangeSource::Maestro, |state| {
                state.set_master_volume_percent(master_volume_percent).map_err(Status::invalid_argument)
            })?;
        Ok(Response::new(SetMasterVolumeResponse {}))
    }

    async fn set_language(
        &self,
        request: Request<SetLanguageRequest>,
    ) -> Result<Response<SetLanguageResponse>, Status> {
        let language = request.into_inner().language;
        self.state
            .write()
            .expect("state lock poisoned")
            .update(ChangeSource::Maestro, |state| state.set_language(language));
        Ok(Response::new(SetLanguageResponse {}))
    }
}

fn settings_snapshot(state: &AmpState) -> AmpSettings {
    AmpSettings {
        volume_db: Some(state.volume_db),
        gain_tenths_db: Some(state.gain_tenths_db.into()),
        delay_usec: Some(state.delay_usec),
        phase: Some(state.phase),
        muted: Some(state.muted),
        solo: Some(state.solo),
        crossover_hz: Some(state.crossover_hz),
        eq_gains_db: (0..).zip(state.eq_gains_db.map(i32::from)).collect(),
        left: Some(state.channels.left),
        right: Some(state.channels.right),
        woofer: Some(state.channels.woofer),
        woofer_exists: Some(state.woofer_exists),
        solo_exists: Some(state.solo_exists),
        name: Some(state.name.clone()),
    }
}

fn track_from_dto(track: TrackDto) -> Track {
    Track { title: track.title, artist: track.artist, art_url: track.art_url }
}
mod common;

use std::time::Duration;

use amp_audio::output::PlaybackSource;
use amp_control::proto::amp::amp_service_client::AmpServiceClient;
use amp_control::proto::amp::{AmpSettings, SetLanguageRequest, SetTrackRequest, TrackDto, WatchStateRequest, WatchStateResponse};
use amp_core::state::{MAX_VOLUME_DB, MIN_VOLUME_DB, SharedState, SnapserverAddress, Track};
use common::*;
use tonic::Streaming;
use tonic::transport::Channel;

const UPDATE_TIMEOUT: Duration = Duration::from_secs(5);
const NO_UPDATE_WAIT: Duration = Duration::from_millis(200);

struct Fixture {
    state: SharedState,
    slot: PlaybackSource,
    client: AmpServiceClient<Channel>,
}

async fn start_amp() -> Fixture {
    let port = free_port();
    let state = SharedState::default();
    let slot = PlaybackSource::default();
    tokio::spawn(amp_control::server::serve(
        format!("127.0.0.1:{port}").parse().unwrap(),
        state.clone(),
        slot.clone(),
    ));
    Fixture { state, slot, client: connect_client(port).await }
}

async fn watch_state(
    client: &mut AmpServiceClient<Channel>,
    host: &str,
    port: u32,
) -> Result<Streaming<WatchStateResponse>, tonic::Status> {
    client
        .watch_state(WatchStateRequest { snapcast_host: host.into(), snapcast_port: port, track: None })
        .await
        .map(|response| response.into_inner())
}

async fn next_volume(stream: &mut Streaming<WatchStateResponse>) -> f32 {
    tokio::time::timeout(UPDATE_TIMEOUT, stream.message())
        .await
        .expect("no update received")
        .unwrap()
        .expect("stream ended")
        .settings
        .and_then(|settings| settings.volume_db)
        .expect("volume missing")
}

async fn wait_until_stopped(fixture: &Fixture) {
    tokio::time::timeout(UPDATE_TIMEOUT, async {
        while fixture.state.read().unwrap().maestro_connected {
            tokio::task::yield_now().await;
        }
    })
    .await
    .expect("still connected");
    assert!(fixture.state.read().unwrap().snapserver.is_none());
    assert!(fixture.slot.lock().unwrap().is_none());
}

#[tokio::test]
async fn rejects_invalid_input() {
    let mut fixture = start_amp().await;
    for (host, port) in [("", 1704), ("   ", 1704), ("127.0.0.1", 0), ("127.0.0.1", 65536)] {
        let err = watch_state(&mut fixture.client, host, port).await.unwrap_err();
        assert_eq!(err.code(), tonic::Code::InvalidArgument, "host={host:?} port={port}");
    }
    assert!(fixture.state.read().unwrap().snapserver.is_none());
    assert!(fixture.slot.lock().unwrap().is_none());
}

#[tokio::test]
async fn connects_and_sends_current_volume_and_then_changes() {
    let mut fixture = start_amp().await;
    let snap_port = start_test_snapserver().await;
    let initial_volume = fixture.state.read().unwrap().volume_db;

    let mut stream = watch_state(&mut fixture.client, "127.0.0.1", snap_port as u32).await.unwrap();

    assert_eq!(
        fixture.state.read().unwrap().snapserver,
        Some(SnapserverAddress { host: "127.0.0.1".into(), port: snap_port })
    );
    assert!(fixture.slot.lock().unwrap().is_some());
    assert_eq!(next_volume(&mut stream).await, initial_volume);
    assert!(fixture.state.read().unwrap().maestro_connected);

    fixture.state.write().unwrap().set_volume_db(MAX_VOLUME_DB).unwrap();
    assert_eq!(next_volume(&mut stream).await, MAX_VOLUME_DB);

    drop(stream);
    wait_until_stopped(&fixture).await;
}

#[tokio::test]
async fn does_not_send_back_settings_from_maestro() {
    let mut fixture = start_amp().await;
    let snap_port = start_test_snapserver().await;
    let mut stream = watch_state(&mut fixture.client, "127.0.0.1", snap_port as u32).await.unwrap();
    next_volume(&mut stream).await;

    fixture
        .client
        .set_settings(AmpSettings { volume_db: Some(MIN_VOLUME_DB), ..Default::default() })
        .await
        .unwrap();
    assert!(tokio::time::timeout(NO_UPDATE_WAIT, stream.message()).await.is_err());
    assert_eq!(fixture.state.read().unwrap().volume_db, MIN_VOLUME_DB);

    fixture.state.write().unwrap().set_volume_db(MAX_VOLUME_DB).unwrap();
    assert_eq!(next_volume(&mut stream).await, MAX_VOLUME_DB);
}

#[tokio::test]
async fn new_watch_replaces_the_old_stream() {
    let mut fixture = start_amp().await;
    let first = start_test_snapserver().await;
    let second = start_test_snapserver().await;

    let old_stream = watch_state(&mut fixture.client, "127.0.0.1", first as u32).await.unwrap();
    let new_stream = watch_state(&mut fixture.client, "127.0.0.1", second as u32).await.unwrap();

    drop(old_stream);
    tokio::time::sleep(NO_UPDATE_WAIT).await;
    assert_eq!(fixture.state.read().unwrap().snapserver.as_ref().unwrap().port, second);
    assert!(fixture.state.read().unwrap().maestro_connected);
    assert!(fixture.slot.lock().unwrap().is_some());

    drop(new_stream);
    wait_until_stopped(&fixture).await;
}

#[tokio::test]
async fn failed_watch_clears_the_previous_stream() {
    let mut fixture = start_amp().await;
    let good = start_test_snapserver().await;

    let old_stream = watch_state(&mut fixture.client, "127.0.0.1", good as u32).await.unwrap();
    let err = watch_state(&mut fixture.client, "127.0.0.1", free_port() as u32).await.unwrap_err();

    assert_eq!(err.code(), tonic::Code::FailedPrecondition);
    assert!(fixture.state.read().unwrap().snapserver.is_none());
    assert!(fixture.slot.lock().unwrap().is_none());

    drop(old_stream);
    wait_until_stopped(&fixture).await;
}

#[tokio::test]
async fn stores_the_track_sent_when_watching() {
    let mut fixture = start_amp().await;
    let snap_port = start_test_snapserver().await;
    let track = TrackDto { title: "Song".into(), artist: "Artist".into(), art_url: String::new() };

    fixture
        .client
        .watch_state(WatchStateRequest {
            snapcast_host: "127.0.0.1".into(),
            snapcast_port: snap_port as u32,
            track: Some(track),
        })
        .await
        .unwrap();

    assert_eq!(
        fixture.state.read().unwrap().track,
        Some(Track { title: "Song".into(), artist: "Artist".into(), art_url: String::new() })
    );
}

#[tokio::test]
async fn does_not_send_back_settings_after_a_new_track() {
    let mut fixture = start_amp().await;
    let snap_port = start_test_snapserver().await;
    let mut stream = watch_state(&mut fixture.client, "127.0.0.1", snap_port as u32).await.unwrap();
    next_volume(&mut stream).await;

    fixture
        .client
        .set_track(SetTrackRequest { track: Some(TrackDto { title: "Song".into(), ..Default::default() }) })
        .await
        .unwrap();

    assert!(tokio::time::timeout(NO_UPDATE_WAIT, stream.message()).await.is_err());
    assert_eq!(fixture.state.read().unwrap().track.as_ref().unwrap().title, "Song");
}

#[tokio::test]
async fn keeps_the_language_when_watch_ends() {
    let mut fixture = start_amp().await;
    let snap_port = start_test_snapserver().await;
    let stream = watch_state(&mut fixture.client, "127.0.0.1", snap_port as u32).await.unwrap();

    fixture.client.set_language(SetLanguageRequest { language: "hr".into() }).await.unwrap();
    assert_eq!(fixture.state.read().unwrap().language, "hr");

    drop(stream);
    wait_until_stopped(&fixture).await;
    assert_eq!(fixture.state.read().unwrap().language, "hr");
}

#[tokio::test]
async fn clears_the_track_when_watch_ends() {
    let mut fixture = start_amp().await;
    let snap_port = start_test_snapserver().await;
    let stream = fixture
        .client
        .watch_state(WatchStateRequest {
            snapcast_host: "127.0.0.1".into(),
            snapcast_port: snap_port as u32,
            track: Some(TrackDto { title: "Song".into(), artist: "Artist".into(), art_url: String::new() }),
        })
        .await
        .unwrap()
        .into_inner();

    assert!(fixture.state.read().unwrap().track.is_some());

    drop(stream);
    wait_until_stopped(&fixture).await;
    assert!(fixture.state.read().unwrap().track.is_none());
}

mod common;

use std::sync::mpsc;

use amp_audio::output::PlaybackSource;
use amp_control::proto::amp::SetVolumeRequest;
use amp_core::state::{MAX_VOLUME_PERCENT, SharedState};
use common::*;

#[tokio::test]
async fn set_volume_updates_state_and_rejects_out_of_range() {
    let port = free_port();
    let state = SharedState::default();

    let (change_sender, change_receiver) = mpsc::channel();

    state
        .write()
        .unwrap()
        .change_listeners
        .push(Box::new(move || change_sender.send(()).unwrap()));

    tokio::spawn(amp_control::server::serve(
        format!("127.0.0.1:{port}").parse().unwrap(),
        state.clone(),
        PlaybackSource::default(),
    ));

    let mut client = connect_client(port).await;

    for volume in [0, MAX_VOLUME_PERCENT] {
        client
            .set_volume(SetVolumeRequest {
                volume: volume.into(),
            })
            .await
            .unwrap();

        assert_eq!(state.read().unwrap().volume_percent_maestro, volume);
        assert!(change_receiver.try_recv().is_ok());
    }

    let previous_volume = state.read().unwrap().volume_percent_maestro;

    for volume in [
        u32::from(MAX_VOLUME_PERCENT) + 1,
        u32::from(u8::MAX) + 1,
    ] {
        let err = client
            .set_volume(SetVolumeRequest { volume })
            .await
            .unwrap_err();

        assert_eq!(err.code(), tonic::Code::InvalidArgument);
        assert_eq!(state.read().unwrap().volume_percent_maestro, previous_volume);
        assert!(change_receiver.try_recv().is_err());
    }
}

mod common;

use std::sync::mpsc;

use amp_audio::output::PlaybackSource;
use amp_control::proto::amp::SetVolumeRequest;
use amp_core::state::{MAX_VOLUME_DB, MIN_VOLUME_DB, SharedState};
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

    for volume in [MIN_VOLUME_DB, MAX_VOLUME_DB] {
        client.set_volume(SetVolumeRequest { volume_db: volume }).await.unwrap();
        assert_eq!(state.read().unwrap().volume_db, volume);
        assert!(change_receiver.try_recv().is_ok());
    }

    for volume in [
        MAX_VOLUME_DB + 1.0,
        MIN_VOLUME_DB - 1.0,
        f32::NAN,
    ] {
        let err = client
            .set_volume(SetVolumeRequest { volume_db: volume })
            .await
            .unwrap_err();

        assert_eq!(err.code(), tonic::Code::InvalidArgument);
        assert_eq!(state.read().unwrap().volume_db, MAX_VOLUME_DB);
        assert!(change_receiver.try_recv().is_err());
    }
}

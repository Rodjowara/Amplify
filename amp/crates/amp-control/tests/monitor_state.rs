mod common;

use std::time::Duration;

use amp_audio::output::PlaybackSource;
use amp_control::proto::amp::{MonitorStateRequest, MonitorStateResponse};
use amp_core::state::{MAX_VOLUME_PERCENT, SharedState};
use common::*;
use tonic::Streaming;

const UPDATE_TIMEOUT: Duration = Duration::from_secs(5);

async fn next_volume(stream: &mut Streaming<MonitorStateResponse>) -> u32 {
    tokio::time::timeout(UPDATE_TIMEOUT, stream.message())
        .await
        .expect("no update received")
        .unwrap()
        .expect("stream ended")
        .volume
}

#[tokio::test]
async fn monitor_state_sends_current_volume_and_then_changes() {
    let port = free_port();
    let state = SharedState::default();
    tokio::spawn(amp_control::server::serve(
        format!("127.0.0.1:{port}").parse().unwrap(),
        state.clone(),
        PlaybackSource::default(),
    ));
    let mut client = connect_client(port).await;
    let initial_volume = u32::from(state.read().unwrap().volume_percent);

    let mut stream = client.monitor_state(MonitorStateRequest {}).await.unwrap().into_inner();
    assert_eq!(next_volume(&mut stream).await, initial_volume);
    assert!(state.read().unwrap().maestro_connected);

    state.write().unwrap().set_volume(MAX_VOLUME_PERCENT.into()).unwrap();
    assert_eq!(next_volume(&mut stream).await, u32::from(MAX_VOLUME_PERCENT));

    drop(stream);
    tokio::time::timeout(UPDATE_TIMEOUT, async {
        while state.read().unwrap().maestro_connected {
            tokio::task::yield_now().await;
        }
    })
    .await
    .expect("still connected");
}

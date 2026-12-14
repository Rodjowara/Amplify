mod common;

use amp_audio::output::PlaybackSource;
use amp_control::proto::amp::amp_service_client::AmpServiceClient;
use amp_control::proto::amp::{SetTrackRequest, TrackDto};
use amp_core::state::{SharedState, Track};
use common::*;
use tonic::transport::Channel;

async fn start_amp() -> (SharedState, AmpServiceClient<Channel>) {
    let port = free_port();
    let state = SharedState::default();
    tokio::spawn(amp_control::server::serve(
        format!("127.0.0.1:{port}").parse().unwrap(),
        state.clone(),
        PlaybackSource::default(),
    ));
    (state, connect_client(port).await)
}

#[tokio::test]
async fn stores_the_track_and_clears_it() {
    let (state, mut client) = start_amp().await;

    client
        .set_track(SetTrackRequest {
            track: Some(TrackDto { title: "Song".into(), artist: "Artist".into(), art_url: "http://example.com/art.png".into() }),
        })
        .await
        .unwrap();
    assert_eq!(
        state.read().unwrap().track,
        Some(Track { title: "Song".into(), artist: "Artist".into(), art_url: "http://example.com/art.png".into() })
    );

    client.set_track(SetTrackRequest { track: None }).await.unwrap();
    assert_eq!(state.read().unwrap().track, None);
}

mod common;

use amp_audio::output::PlaybackSource;
use amp_control::proto::amp::AmpSettings;
use amp_control::proto::amp::amp_service_client::AmpServiceClient;
use amp_core::state::{
    Channels, EQ_BAND_COUNT, MAX_CROSSOVER_HZ, MAX_DELAY_USEC, MAX_EQ_GAIN_DB, MAX_GAIN_TENTHS_DB, MAX_VOLUME_DB,
    SharedState,
};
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
async fn applies_only_the_fields_that_are_set() {
    let (state, mut client) = start_amp().await;
    let initial_gain = state.read().unwrap().gain_tenths_db;

    client
        .set_settings(AmpSettings {
            volume_db: Some(MAX_VOLUME_DB),
            woofer: Some(true),
            woofer_exists: Some(true),
            eq_gains_db: [(1, i32::from(MAX_EQ_GAIN_DB))].into(),
            ..Default::default()
        })
        .await
        .unwrap();

    let updated = state.read().unwrap();
    assert_eq!(updated.volume_db, MAX_VOLUME_DB);
    assert_eq!(updated.eq_gains_db[0], 0);
    assert_eq!(updated.eq_gains_db[1], MAX_EQ_GAIN_DB);
    assert_eq!(updated.channels, Channels { woofer: true, ..Channels::default() });
    assert!(updated.woofer_exists);
    assert_eq!(updated.gain_tenths_db, initial_gain);
}

#[tokio::test]
async fn rejects_the_whole_update_when_one_field_is_invalid() {
    let (state, mut client) = start_amp().await;
    let initial_volume = state.read().unwrap().volume_db;
    let valid = AmpSettings { volume_db: Some(MAX_VOLUME_DB), muted: Some(true), ..Default::default() };

    for invalid in [
        AmpSettings { volume_db: Some(f32::NAN), ..valid.clone() },
        AmpSettings { gain_tenths_db: Some(i32::from(MAX_GAIN_TENTHS_DB) + 1), ..valid.clone() },
        AmpSettings { delay_usec: Some(MAX_DELAY_USEC + 1), ..valid.clone() },
        AmpSettings { crossover_hz: Some(MAX_CROSSOVER_HZ + 1.0), ..valid.clone() },
        AmpSettings { eq_gains_db: [(EQ_BAND_COUNT as u32, 0)].into(), ..valid.clone() },
        AmpSettings { eq_gains_db: [(0, i32::from(MAX_EQ_GAIN_DB) + 1)].into(), ..valid.clone() },
    ] {
        let err = client.set_settings(invalid).await.unwrap_err();

        assert_eq!(err.code(), tonic::Code::InvalidArgument);
        let unchanged = state.read().unwrap();
        assert_eq!(unchanged.volume_db, initial_volume);
        assert!(!unchanged.muted);
    }
}

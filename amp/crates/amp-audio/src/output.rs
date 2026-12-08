use cpal::traits::{DeviceTrait, HostTrait, StreamTrait};

use std::sync::{Arc, Mutex};

use amp_core::state::SharedState;

use crate::dsp::volume::apply_volume;
use crate::dsp::channels::apply_channels;
use crate::snapcast::SnapcastConnection;

pub type PlaybackSource = Arc<Mutex<Option<SnapcastConnection>>>;

pub fn start_output(slot: PlaybackSource, state: SharedState) -> Option<cpal::Stream> {
    let device = cpal::default_host().default_output_device()?;
    let config = device.default_output_config().ok()?;
    println!("[Audio] Output: {:?}", config.config());

    let stream_config: cpal::StreamConfig = config.into();
    let output_sample_rate = stream_config.sample_rate.0;
    let output_channels = stream_config.channels;
    let mut volume_percent = state.read().expect("state lock poisoned").volume_percent;
    let mut muted = state.read().expect("state lock poisoned").muted;
    let mut channels = state.read().expect("state lock poisoned").channels;
    let stream = device
        .build_output_stream(
            &stream_config,
            move |data: &mut [f32], callback_info: &cpal::OutputCallbackInfo| {
                if let Ok(state) = state.try_read() {
                    volume_percent = state.volume_percent;
                    muted = state.muted;
                    channels = state.channels;
                }
                if let Ok(mut guard) = slot.try_lock()
                    && let Some(client) = guard.as_mut()
                {
                    client.pull_synced_f32(
                        data,
                        dac_latency_usec(callback_info),
                        output_sample_rate,
                        output_channels,
                    );
                    apply_channels(data, output_channels, channels);
                    if muted {
                        data.fill(0.0);
                    } else {
                        apply_volume(data, volume_percent);
                    }
                    return;
                }
                data.fill(0.0);
            },
            |err| eprintln!("[Audio] cpal stream error: {err}"),
            None,
        )
        .ok()?;

    stream.play().ok()?;
    Some(stream)
}

fn dac_latency_usec(callback_info: &cpal::OutputCallbackInfo) -> i64 {
    let timestamps = callback_info.timestamp();
    timestamps
        .playback
        .duration_since(&timestamps.callback)
        .map_or(0, |duration| duration.as_micros() as i64)
}

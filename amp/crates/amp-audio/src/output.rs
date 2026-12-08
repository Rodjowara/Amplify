use cpal::traits::{DeviceTrait, HostTrait, StreamTrait};
use amp_core::state::SharedState;
use amp_core::state::SharedState;
use std::sync::{Arc, Mutex};

use crate::snapcast::SnapcastConnection;
use crate::dsp;
use crate::dsp;

pub type PlaybackSource = Arc<Mutex<Option<SnapcastConnection>>>;

pub fn start_output(slot: PlaybackSource, state: SharedState) -> Option<cpal::Stream> {
    let device = cpal::default_host().default_output_device()?;
    let config = device.default_output_config().ok()?;
    println!("[Audio] Output: {:?}", config.config());

    let stream_config: cpal::StreamConfig = config.into();
    let output_sample_rate = stream_config.sample_rate.0;
    let output_channels = stream_config.channels;
    let mut chain = dsp::Chain::new(output_sample_rate, usize::from(output_channels));
    let mut chain = dsp::Chain::new(output_sample_rate, usize::from(output_channels));
    let stream = device
        .build_output_stream(
            &stream_config,
            move |data: &mut [f32], callback_info: &cpal::OutputCallbackInfo| {
                if let Ok(current) = state.try_read() {
                    chain.apply(&current);
                if let Ok(current) = state.try_read() {
                    chain.apply(&current);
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
                    //return;
                }
                else{
                    data.fill(0.0);
                }
                chain.process(data);
                chain.process(data);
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
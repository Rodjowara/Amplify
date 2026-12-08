mod gain;

use amp_core::state::{AmpState, MAX_VOLUME_PERCENT};
use gain::Gain;

const TENTHS_PER_DB: f32 = 10.0;
const INITIAL_GAIN_TENTHS_DB: i16 = 0;

pub mod volume;

pub(crate) struct Chain {
    gain: Gain,
    applied_gain_tenths_db: i16,
    volume_percent: u8,
    muted: bool,
}

impl Chain {
    pub(crate) fn new(sample_rate: u32, channels: usize) -> Self {
        Self {
            gain: Gain::new(sample_rate, channels),
            applied_gain_tenths_db: INITIAL_GAIN_TENTHS_DB,
            volume_percent: MAX_VOLUME_PERCENT,
            muted: false,
        }
    }

    pub(crate) fn apply(&mut self, state: &AmpState) {
        if state.gain_tenths_db != self.applied_gain_tenths_db {
            self.gain.set_gain_db(f32::from(state.gain_tenths_db) / TENTHS_PER_DB);
            self.applied_gain_tenths_db = state.gain_tenths_db;
        }

        self.volume_percent = state.volume_percent;
        self.muted = state.muted;
    }

    pub(crate) fn process(&mut self, samples: &mut [f32]) {
        self.gain.process(samples);
        if self.muted {
            samples.fill(0.0);
        } else {
            volume::apply_volume(samples, self.volume_percent);
        }
    }
}

#[cfg(test)]
mod tests {
    use super::*;

    const SAMPLE_RATE: u32 = 48_000;
    const CHANNELS: usize = 2;
    const SETTLE_FRAMES: usize = SAMPLE_RATE as usize;
    const MINUS_TWELVE_DB_TENTHS: i32 = -120;
    const MIN_GAIN_AMPLITUDE: f32 = 0.251_189;
    const TOLERANCE: f32 = 1e-3;

    #[test]
    fn chain_applies_the_gain_stored_in_the_state() {
        let mut state = AmpState::default();
        state.set_gain_tenths_db(MINUS_TWELVE_DB_TENTHS).unwrap();
        state.set_volume(MAX_VOLUME_PERCENT.into()).unwrap();

        let mut chain = Chain::new(SAMPLE_RATE, CHANNELS);
        let mut samples = vec![1.0; SETTLE_FRAMES * CHANNELS];

        chain.apply(&state);
        chain.process(&mut samples);

        assert!((samples.last().unwrap() - MIN_GAIN_AMPLITUDE).abs() < TOLERANCE);
    }

    #[test]
    fn chain_outputs_silence_when_muted() {
        let mut state = AmpState::default();
        state.set_muted(true);

        let mut chain = Chain::new(SAMPLE_RATE, CHANNELS);
        let mut samples = vec![1.0; SETTLE_FRAMES * CHANNELS];

        chain.apply(&state);
        chain.process(&mut samples);

        assert!(samples.iter().all(|&sample| sample == 0.0));
    }
}

mod gain;
mod delay;
mod phase;
mod eq;
mod crossover;
pub mod channels;

use amp_core::state::{AmpState, MAX_MASTER_VOLUME_PERCENT, MAX_VOLUME_DB};
use gain::Gain;
use delay::Delay;
use phase::Phase;
use eq::Equalizer;
use crossover::{Crossover, Mode as CrossoverMode};

const TENTHS_PER_DB: f32 = 10.0;
const USEC_PER_MSEC: f32 = 1_000.0;
const DECIBEL_BASE: f32 = 10.0;
const DECIBELS_PER_DECADE: f32 = 20.0;

fn db_to_amplitude(db: f32) -> f32 {
    DECIBEL_BASE.powf(db / DECIBELS_PER_DECADE)
}

pub mod volume;

pub(crate) struct Chain {
    gain: Gain,
    delay: Delay,
    phase: Phase,
    eq: Equalizer,
    crossover: Crossover,
    volume_db: f32,
    master_volume_percent: u8,
    muted: bool
}

impl Chain {
    pub(crate) fn new(sample_rate: u32, channels: usize) -> Self {
        Self {
            gain: Gain::new(sample_rate, channels),
            delay: Delay::new(sample_rate, channels),
            phase: Phase::new(),
            crossover: Crossover::new(sample_rate, channels),
            eq: Equalizer::new(sample_rate, channels),
            volume_db: MAX_VOLUME_DB,
            master_volume_percent: MAX_MASTER_VOLUME_PERCENT,
            muted: false
        }
    }

    fn crossover_mode(state: &AmpState) -> CrossoverMode {
        if state.channels.woofer {
            CrossoverMode::LowPass
        } else if state.woofer_exists {
            CrossoverMode::HighPass
        } else {
            CrossoverMode::Bypass
        }
    }

    pub(crate) fn apply(&mut self, state: &AmpState) {
        if state.solo_exists && !state.solo {
            self.muted = true;
        } else {
            self.muted = state.muted;
        }

        self.gain.set_gain_db(state.gain_tenths_db as f32 / TENTHS_PER_DB);
        self.delay.set_delay_ms(state.delay_usec as f32 / USEC_PER_MSEC);
        self.phase.set_phase_shift(state.phase);
        self.eq.set_gains_db(&state.eq_gains_db);
        self.crossover.set_frequency_hz(f64::from(state.crossover_hz));
        self.crossover.set_mode(Self::crossover_mode(state));
        self.volume_db = state.volume_db;
        self.master_volume_percent = state.master_volume_percent;
    }

    pub(crate) fn process(&mut self, samples: &mut [f32]) {
        if self.muted {
            for sample in samples.iter_mut() {
                *sample = 0.0;
            }
            return;
        }
        
        self.delay.process(samples);
        self.eq.process(samples);
        self.crossover.process(samples);
        self.gain.process(samples);
        self.phase.process(samples);

        volume::apply_volume(samples, self.volume_db, self.master_volume_percent);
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
        state.set_volume_db(MAX_VOLUME_DB).unwrap();

        let mut chain = Chain::new(SAMPLE_RATE, CHANNELS);
        let mut samples = vec![1.0; SETTLE_FRAMES * CHANNELS];

        chain.apply(&state);
        chain.process(&mut samples);

        assert!((samples.last().unwrap() - MIN_GAIN_AMPLITUDE).abs() < TOLERANCE);
    }
}
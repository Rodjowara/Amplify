mod gain;
mod delay;
mod phase;
mod eq;
pub mod channels;

use amp_core::state::{AmpState, MAX_VOLUME_PERCENT};
use gain::Gain;
use delay::Delay;
use phase::Phase;
use eq::Equalizer;

const TENTHS_PER_DB: f32 = 10.0;
const USEC_PER_MSEC: f32 = 1_000.0;

pub mod volume;

pub(crate) struct Chain {
    gain: Gain,
    delay: Delay,
    phase: Phase,
    eq: Equalizer,
    volume_percent: u8,
    volume_maestro: u8,
    muted: bool
}

impl Chain {
    pub(crate) fn new(sample_rate: u32, channels: usize) -> Self {
        Self {
            gain: Gain::new(sample_rate, channels),
            delay: Delay::new(sample_rate, channels),
            phase: Phase::new(),
            //crossover
            eq: Equalizer::new(sample_rate, channels),
            volume_percent: MAX_VOLUME_PERCENT,
            volume_maestro: MAX_VOLUME_PERCENT,
            muted: false
        }
    }

    pub(crate) fn apply(&mut self, state: &AmpState) {
        self.gain.set_gain_db(state.gain_tenths_db as f32 / TENTHS_PER_DB);
        self.delay.set_delay_ms(state.delay_usec as f32 / USEC_PER_MSEC);
        self.phase.set_phase_shift(state.phase);
        self.eq.set_gains_db(&state.eq_gains_db);
        self.muted = state.muted;
        self.volume_percent = state.volume_percent;
        self.volume_maestro = state.volume_percent_maestro;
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
        self.gain.process(samples);
        self.phase.process(samples);

        volume::apply_volume(samples, self.volume_percent, self.volume_maestro);
    }
}

#[cfg(test)]
mod tests {
    use super::*;
    use amp_core::state::MAX_VOLUME_PERCENT;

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
        state.set_volume_maestro(MAX_VOLUME_PERCENT.into()).unwrap();

        let mut chain = Chain::new(SAMPLE_RATE, CHANNELS);
        let mut samples = vec![1.0; SETTLE_FRAMES * CHANNELS];

        chain.apply(&state);
        chain.process(&mut samples);

        assert!((samples.last().unwrap() - MIN_GAIN_AMPLITUDE).abs() < TOLERANCE);
    }
}
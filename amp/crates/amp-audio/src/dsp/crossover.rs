use std::f64::consts::{FRAC_1_SQRT_2, PI};

const SECTION_COUNT: usize = 2;
const BUTTERWORTH_Q: f64 = FRAC_1_SQRT_2;
const MIN_FREQUENCY_HZ: f64 = 20.0;
const MAX_FREQUENCY_RATIO: f64 = 0.45;
const INITIAL_FREQUENCY_HZ: f64 = 120.0;
const SMOOTHING_SECONDS: f64 = 0.02;
const FREQUENCY_SNAP_RATIO: f64 = 1.0001;
const MIX_SNAP: f64 = 1e-4;
const FULLY_DRY: f64 = 0.0;
const FULLY_FILTERED: f64 = 1.0;

#[derive(Clone, Copy, PartialEq, Eq)]
pub(super) enum Mode {
    Bypass,
    LowPass,
    HighPass,
}

#[derive(Clone, Copy)]
struct Coefficients {
    b0: f64,
    b1: f64,
    b2: f64,
    a1: f64,
    a2: f64,
}

impl Coefficients {
    const PASSTHROUGH: Self = Self { b0: 1.0, b1: 0.0, b2: 0.0, a1: 0.0, a2: 0.0 };

    fn new(shape: Mode, frequency_hz: f64, sample_rate: f64) -> Self {
        let omega = 2.0 * PI * frequency_hz / sample_rate;
        let alpha = omega.sin() / (2.0 * BUTTERWORTH_Q);
        let cosine = omega.cos();
        let a0 = 1.0 + alpha;
        let (b0, b1) = match shape {
            Mode::HighPass => ((1.0 + cosine) / 2.0, -(1.0 + cosine)),
            Mode::LowPass | Mode::Bypass => ((1.0 - cosine) / 2.0, 1.0 - cosine),
        };
        Self {
            b0: b0 / a0,
            b1: b1 / a0,
            b2: b0 / a0,
            a1: -2.0 * cosine / a0,
            a2: (1.0 - alpha) / a0,
        }
    }
}

pub(super) struct Crossover {
    channels: usize,
    sample_rate: f64,
    mix_step: f64,
    mode: Mode,
    shape: Mode,
    target_hz: f64,
    current_hz: f64,
    mix: f64,
    coefficients: Coefficients,
    states: Vec<[[f64; 2]; SECTION_COUNT]>,
}

impl Crossover {
    pub(super) fn new(sample_rate: u32, channels: usize) -> Self {
        let sample_rate = f64::from(sample_rate);
        Self {
            channels,
            sample_rate,
            mix_step: 1.0 - (-1.0 / (SMOOTHING_SECONDS * sample_rate)).exp(),
            mode: Mode::Bypass,
            shape: Mode::LowPass,
            target_hz: INITIAL_FREQUENCY_HZ,
            current_hz: INITIAL_FREQUENCY_HZ,
            mix: FULLY_DRY,
            coefficients: Coefficients::PASSTHROUGH,
            states: vec![[[0.0; 2]; SECTION_COUNT]; channels],
        }
    }

    pub(super) fn set_mode(&mut self, mode: Mode) {
        self.mode = mode;
    }

    pub(super) fn set_frequency_hz(&mut self, frequency_hz: f64) {
        if frequency_hz.is_finite() {
            self.target_hz = frequency_hz.clamp(MIN_FREQUENCY_HZ, self.sample_rate * MAX_FREQUENCY_RATIO);
        }
    }

    fn reset_states(&mut self) {
        self.states.iter_mut().for_each(|sections| *sections = [[0.0; 2]; SECTION_COUNT]);
    }

    fn prepare_block(&mut self, frames: usize) -> f64 {
        let mut target_mix = FULLY_DRY;
        if self.mode != Mode::Bypass && (self.shape == self.mode || self.mix <= FULLY_DRY) {
            if self.shape != self.mode {
                self.shape = self.mode;
                self.reset_states();
            }
            target_mix = FULLY_FILTERED;
        }
        if self.mix <= FULLY_DRY && target_mix <= FULLY_DRY {
            self.reset_states();
            return target_mix;
        }
        let step = 1.0 - (-(frames as f64) / (SMOOTHING_SECONDS * self.sample_rate)).exp();
        let ratio = self.target_hz / self.current_hz;
        self.current_hz = if ratio.max(1.0 / ratio) < FREQUENCY_SNAP_RATIO {
            self.target_hz
        } else {
            self.current_hz * ratio.powf(step)
        };
        self.coefficients = Coefficients::new(self.shape, self.current_hz, self.sample_rate);
        target_mix
    }

    fn filter(&mut self, channel: usize, input: f64) -> f64 {
        let coefficients = self.coefficients;
        self.states[channel].iter_mut().fold(input, |value, state| {
            let output = coefficients.b0 * value + state[0];
            state[0] = coefficients.b1 * value - coefficients.a1 * output + state[1];
            state[1] = coefficients.b2 * value - coefficients.a2 * output;
            output
        })
    }

    pub(super) fn process(&mut self, samples: &mut [f32]) {
        let target_mix = self.prepare_block(samples.len() / self.channels);
        if self.mix <= FULLY_DRY && target_mix <= FULLY_DRY {
            return;
        }
        for frame in samples.chunks_exact_mut(self.channels) {
            self.mix += (target_mix - self.mix) * self.mix_step;
            if (target_mix - self.mix).abs() < MIX_SNAP {
                self.mix = target_mix;
            }
            for (channel, sample) in frame.iter_mut().enumerate() {
                let dry = f64::from(*sample);
                let wet = self.filter(channel, dry);
                *sample = (dry + (wet - dry) * self.mix) as f32;
            }
        }
    }
}

#[cfg(test)]
mod tests {
    use super::*;

    const SAMPLE_RATE: u32 = 48_000;
    const CHANNELS: usize = 1;
    const TEST_FRAMES: usize = SAMPLE_RATE as usize;
    const MEASURE_FRAMES: usize = 480;
    const CROSSOVER_HZ: f64 = 1_000.0;
    const TONE_LOW_HZ: f64 = 100.0;
    const TONE_HIGH_HZ: f64 = 10_000.0;
    const UNITY_AMPLITUDE: f32 = 1.0;
    const HALF_AMPLITUDE: f32 = 0.5;
    const SILENT_AMPLITUDE: f32 = 0.01;
    const TOLERANCE: f32 = 0.05;

    fn sine(frequency_hz: f64) -> Vec<f32> {
        (0..TEST_FRAMES)
            .map(|frame| (2.0 * PI * frequency_hz * frame as f64 / f64::from(SAMPLE_RATE)).sin() as f32)
            .collect()
    }

    fn tail_amplitude(samples: &[f32]) -> f32 {
        let mean_square = samples[samples.len() - MEASURE_FRAMES..]
            .iter()
            .map(|sample| sample * sample)
            .sum::<f32>()
            / MEASURE_FRAMES as f32;
        mean_square.sqrt() * std::f32::consts::SQRT_2
    }

    fn crossover_in(mode: Mode) -> Crossover {
        let mut crossover = Crossover::new(SAMPLE_RATE, CHANNELS);
        crossover.set_frequency_hz(CROSSOVER_HZ);
        crossover.set_mode(mode);
        crossover
    }

    fn amplitude_after(mode: Mode, tone_hz: f64) -> f32 {
        let mut crossover = crossover_in(mode);
        let mut samples = sine(tone_hz);
        crossover.process(&mut samples);
        tail_amplitude(&samples)
    }

    #[test]
    fn bypass_leaves_audio_unchanged() {
        assert!((amplitude_after(Mode::Bypass, TONE_LOW_HZ) - UNITY_AMPLITUDE).abs() < TOLERANCE);
    }

    #[test]
    fn low_pass_passes_a_tone_below_the_crossover_and_blocks_one_above() {
        assert!((amplitude_after(Mode::LowPass, TONE_LOW_HZ) - UNITY_AMPLITUDE).abs() < TOLERANCE);
        assert!(amplitude_after(Mode::LowPass, TONE_HIGH_HZ) < SILENT_AMPLITUDE);
    }

    #[test]
    fn high_pass_passes_a_tone_above_the_crossover_and_blocks_one_below() {
        assert!((amplitude_after(Mode::HighPass, TONE_HIGH_HZ) - UNITY_AMPLITUDE).abs() < TOLERANCE);
        assert!(amplitude_after(Mode::HighPass, TONE_LOW_HZ) < SILENT_AMPLITUDE);
    }

    #[test]
    fn both_filters_are_six_db_down_at_the_crossover_frequency() {
        assert!((amplitude_after(Mode::LowPass, CROSSOVER_HZ) - HALF_AMPLITUDE).abs() < TOLERANCE);
        assert!((amplitude_after(Mode::HighPass, CROSSOVER_HZ) - HALF_AMPLITUDE).abs() < TOLERANCE);
    }

    #[test]
    fn switching_from_low_pass_to_high_pass_ends_with_the_new_filter() {
        let mut crossover = crossover_in(Mode::LowPass);
        crossover.process(&mut sine(TONE_LOW_HZ));
        crossover.set_mode(Mode::HighPass);
        crossover.process(&mut sine(TONE_LOW_HZ));
        let mut samples = sine(TONE_LOW_HZ);

        crossover.process(&mut samples);

        assert!(tail_amplitude(&samples) < SILENT_AMPLITUDE);
    }
}
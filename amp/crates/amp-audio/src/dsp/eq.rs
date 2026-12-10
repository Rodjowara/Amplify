use amp_core::state::EQ_BAND_COUNT;
use std::f64::consts::PI;

const BAND_FREQUENCIES_HZ: [f64; EQ_BAND_COUNT] = [
    31.0, 62.0, 125.0, 250.0, 500.0, 1_000.0, 2_000.0, 4_000.0, 8_000.0, 16_000.0,
];
const QUALITY_FACTOR: f64 = 1.414;
const DECIBEL_BASE: f64 = 10.0;
const PEAKING_GAIN_DIVISOR: f64 = 40.0;
const MAX_FREQUENCY_RATIO: f64 = 0.45;
const SMOOTHING_SECONDS: f64 = 0.02;
const SNAP_THRESHOLD_DB: f64 = 0.001;
const FLAT_GAIN_DB: f64 = 0.0;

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

    fn peaking(frequency_hz: f64, sample_rate: f64, gain_db: f64) -> Self {
        let amplitude = DECIBEL_BASE.powf(gain_db / PEAKING_GAIN_DIVISOR);
        let omega = 2.0 * PI * frequency_hz / sample_rate;
        let alpha = omega.sin() / (2.0 * QUALITY_FACTOR);
        let cosine = omega.cos();
        let a0 = 1.0 + alpha / amplitude;
        Self {
            b0: (1.0 + alpha * amplitude) / a0,
            b1: -2.0 * cosine / a0,
            b2: (1.0 - alpha * amplitude) / a0,
            a1: -2.0 * cosine / a0,
            a2: (1.0 - alpha / amplitude) / a0,
        }
    }
}

struct Band {
    frequency_hz: f64,
    usable: bool,
    target_gain_db: f64,
    current_gain_db: f64,
    settled: bool,
    coefficients: Coefficients,
    states: Vec<[f64; 2]>,
}

impl Band {
    fn new(frequency_hz: f64, sample_rate: f64, channels: usize) -> Self {
        Self {
            frequency_hz,
            usable: frequency_hz < sample_rate * MAX_FREQUENCY_RATIO,
            target_gain_db: FLAT_GAIN_DB,
            current_gain_db: FLAT_GAIN_DB,
            settled: true,
            coefficients: Coefficients::PASSTHROUGH,
            states: vec![[0.0; 2]; channels],
        }
    }

    fn is_bypassed(&self) -> bool {
        self.settled && self.target_gain_db.abs() < SNAP_THRESHOLD_DB
    }

    fn set_target(&mut self, gain_db: f64) {
        if self.usable && (gain_db - self.target_gain_db).abs() >= SNAP_THRESHOLD_DB {
            self.target_gain_db = gain_db;
            self.settled = false;
        }
    }

    fn advance(&mut self, step: f64, sample_rate: f64) {
        if self.settled {
            return;
        }
        let difference = self.target_gain_db - self.current_gain_db;
        if difference.abs() < SNAP_THRESHOLD_DB {
            self.current_gain_db = self.target_gain_db;
            self.settled = true;
        } else {
            self.current_gain_db += difference * step;
        }
        self.coefficients = Coefficients::peaking(self.frequency_hz, sample_rate, self.current_gain_db);
        if self.is_bypassed() {
            self.states.iter_mut().for_each(|state| *state = [0.0; 2]);
        }
    }

    fn filter(&mut self, channel: usize, input: f64) -> f64 {
        let state = &mut self.states[channel];
        let coefficients = &self.coefficients;
        let output = coefficients.b0 * input + state[0];
        state[0] = coefficients.b1 * input - coefficients.a1 * output + state[1];
        state[1] = coefficients.b2 * input - coefficients.a2 * output;
        output
    }
}

pub(super) struct Equalizer {
    channels: usize,
    sample_rate: f64,
    bands: [Band; EQ_BAND_COUNT],
}

impl Equalizer {
    pub(super) fn new(sample_rate: u32, channels: usize) -> Self {
        let sample_rate = f64::from(sample_rate);
        Self {
            channels,
            sample_rate,
            bands: BAND_FREQUENCIES_HZ.map(|frequency_hz| Band::new(frequency_hz, sample_rate, channels)),
        }
    }

    pub(super) fn set_gains_db(&mut self, gains_db: &[i8; EQ_BAND_COUNT]) {
        for (band, gain_db) in self.bands.iter_mut().zip(gains_db) {
            band.set_target(f64::from(*gain_db));
        }
    }

    pub(super) fn process(&mut self, samples: &mut [f32]) {
        let frames = samples.len() / self.channels;
        let step = 1.0 - (-(frames as f64) / (SMOOTHING_SECONDS * self.sample_rate)).exp();
        for band in &mut self.bands {
            band.advance(step, self.sample_rate);
        }
        for frame in samples.chunks_exact_mut(self.channels) {
            for (channel, sample) in frame.iter_mut().enumerate() {
                let mut value = f64::from(*sample);
                for band in self.bands.iter_mut().filter(|band| !band.is_bypassed()) {
                    value = band.filter(channel, value);
                }
                *sample = value as f32;
            }
        }
    }
}

#[cfg(test)]
mod tests {
    use super::*;

    const SAMPLE_RATE: u32 = 48_000;
    const CHANNELS: usize = 1;
    const BAND_1K: usize = 5;
    const BAND_62_HZ: usize = 1;
    const TONE_1K_HZ: f64 = 1_000.0;
    const TONE_8K_HZ: f64 = 8_000.0;
    const TEST_FRAMES: usize = SAMPLE_RATE as usize;
    const MEASURE_FRAMES: usize = 480;
    const BOOST_DB: i8 = 12;
    const CUT_DB: i8 = -12;
    const BOOST_AMPLITUDE: f32 = 3.981;
    const CUT_AMPLITUDE: f32 = 0.251;
    const UNITY_AMPLITUDE: f32 = 1.0;
    const TOLERANCE: f32 = 0.05;
    const LOW_SAMPLE_RATE: u32 = 8_000;
    const MEASURE_FRAMES_F32: f32 = MEASURE_FRAMES as f32;

    fn tail_amplitude(samples: &[f32]) -> f32 {
        let mean_square = samples[samples.len() - MEASURE_FRAMES..]
            .iter()
            .map(|sample| sample * sample)
            .sum::<f32>()
            / MEASURE_FRAMES_F32;
        mean_square.sqrt() * std::f32::consts::SQRT_2
    }

    fn amplitude_after_eq(tone_hz: f64, gains: &[i8; EQ_BAND_COUNT]) -> f32 {
        let mut equalizer = Equalizer::new(SAMPLE_RATE, CHANNELS);
        equalizer.set_gains_db(gains);
        let mut samples = sine(tone_hz, TEST_FRAMES, SAMPLE_RATE);
        equalizer.process(&mut samples);
        tail_amplitude(&samples)
    }

    fn sine(frequency_hz: f64, frames: usize, sample_rate: u32) -> Vec<f32> {
        (0..frames)
            .map(|frame| (2.0 * PI * frequency_hz * frame as f64 / f64::from(sample_rate)).sin() as f32)
            .collect()
    }

    fn gains_with(band: usize, gain_db: i8) -> [i8; EQ_BAND_COUNT] {
        let mut gains = [0; EQ_BAND_COUNT];
        gains[band] = gain_db;
        gains
    }

    #[test]
    fn flat_equalizer_leaves_audio_unchanged() {
        let peak = amplitude_after_eq(TONE_1K_HZ, &[0; EQ_BAND_COUNT]);

        assert!((peak - UNITY_AMPLITUDE).abs() < TOLERANCE);
    }

    #[test]
    fn boosting_a_band_raises_a_tone_at_its_frequency() {
        let peak = amplitude_after_eq(TONE_1K_HZ, &gains_with(BAND_1K, BOOST_DB));

        assert!((peak - BOOST_AMPLITUDE).abs() < TOLERANCE);
    }

    #[test]
    fn cutting_a_band_lowers_a_tone_at_its_frequency() {
        let peak = amplitude_after_eq(TONE_1K_HZ, &gains_with(BAND_1K, CUT_DB));

        assert!((peak - CUT_AMPLITUDE).abs() < TOLERANCE);
    }

    #[test]
    fn a_band_far_from_the_tone_leaves_it_unchanged() {
        let peak = amplitude_after_eq(TONE_8K_HZ, &gains_with(BAND_62_HZ, BOOST_DB));

        assert!((peak - UNITY_AMPLITUDE).abs() < TOLERANCE);
    }

    #[test]
    fn bands_above_the_usable_frequency_are_ignored() {
        let mut equalizer = Equalizer::new(LOW_SAMPLE_RATE, CHANNELS);
        equalizer.set_gains_db(&[BOOST_DB; EQ_BAND_COUNT]);
        let mut samples = sine(TONE_1K_HZ, TEST_FRAMES, LOW_SAMPLE_RATE);

        equalizer.process(&mut samples);

        assert!(samples.iter().all(|sample| sample.is_finite()));
    }
}
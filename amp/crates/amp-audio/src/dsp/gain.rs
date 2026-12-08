const DECIBEL_BASE: f32 = 10.0;
const DECIBELS_PER_DECADE: f32 = 20.0;
const MIN_GAIN_DB: f32 = -12.0;
const MAX_GAIN_DB: f32 = 12.0;
const SMOOTHING_SECONDS: f32 = 0.02;
const UNITY_GAIN: f32 = 1.0;

pub(super) struct Gain {
    channels: usize,
    smoothing: f32,
    target: f32,
    current: f32,
}

impl Gain {
    pub(super) fn new(sample_rate: u32, channels: usize) -> Self {
        let smoothing = 1.0 - (-1.0 / (SMOOTHING_SECONDS * sample_rate as f32)).exp();
        Self {
            channels,
            smoothing,
            target: UNITY_GAIN,
            current: UNITY_GAIN,
        }
    }

    pub(super) fn set_gain_db(&mut self, gain_db: f32) {
        if !gain_db.is_finite() {
            return;
        }
        let clamped = gain_db.clamp(MIN_GAIN_DB, MAX_GAIN_DB);
        self.target = DECIBEL_BASE.powf(clamped / DECIBELS_PER_DECADE);
    }

    pub(super) fn process(&mut self, samples: &mut [f32]) {
        for frame in samples.chunks_exact_mut(self.channels) {
            self.current += (self.target - self.current) * self.smoothing;
            for sample in frame {
                *sample *= self.current;
            }
        }
    }
}

#[cfg(test)]
mod tests {
    use super::*;

    const SAMPLE_RATE: u32 = 48_000;
    const CHANNELS: usize = 2;
    const SETTLE_FRAMES: usize = SAMPLE_RATE as usize;
    const HALF_AMPLITUDE_DB: f32 = -6.0206;
    const TOLERANCE: f32 = 1e-3;

    fn settled_output(gain_db: f32) -> f32 {
        let mut gain = Gain::new(SAMPLE_RATE, CHANNELS);
        gain.set_gain_db(gain_db);
        let mut samples = vec![1.0; SETTLE_FRAMES * CHANNELS];
        gain.process(&mut samples);
        *samples.last().unwrap()
    }

    #[test]
    fn zero_db_leaves_samples_unchanged() {
        assert!((settled_output(0.0) - 1.0).abs() < TOLERANCE);
    }

    #[test]
    fn non_finite_gain_is_ignored() {
        assert!((settled_output(f32::NAN) - 1.0).abs() < TOLERANCE);
    }

    #[test]
    fn minus_six_db_halves_the_amplitude() {
        let output = settled_output(HALF_AMPLITUDE_DB);

        assert!((output - 0.5).abs() < TOLERANCE);
    }
}
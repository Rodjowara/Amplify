const MILLISECONDS_PER_SECOND: f32 = 1_000.0;
const TRANSITION_SECONDS: f32 = 0.020;
const MAX_DELAY_MS: f32 = 30.0;

pub(super) struct Delay {
    channels: usize,
    buffer: Vec<f32>,
    write_position: usize,
    sample_rate: u32,

    current_delay_frames: usize,
    target_delay_frames: usize,

    transition_position: usize,
    transition_frames: usize,
}

impl Delay {
    pub(super) fn new(sample_rate: u32, channels: usize) -> Self {
        let max_frames =
            (MAX_DELAY_MS * sample_rate as f32
                / MILLISECONDS_PER_SECOND).ceil() as usize;

        Self {
            channels,
            sample_rate,
            buffer: vec![0.0; (max_frames + 1) * channels],
            write_position: 0,
            current_delay_frames: 0,
            target_delay_frames: 0,
            transition_position: 0,
            transition_frames:
                (TRANSITION_SECONDS * sample_rate as f32) as usize,
        }
    }

    pub(super) fn set_delay_ms(&mut self, delay_ms: f32) {
        if !delay_ms.is_finite() || delay_ms < 0.0 {
            return;
        }

        let frames =
            (delay_ms * self.sample_rate as f32
                / MILLISECONDS_PER_SECOND).round() as usize;

        let max_frames = self.buffer.len() / self.channels - 1;
        let frames = frames.min(max_frames);

        if frames == self.target_delay_frames {
            return;
        }

        self.current_delay_frames = self.target_delay_frames;
        self.target_delay_frames = frames;
        self.transition_position = 0;
    }

    pub(super) fn process(&mut self, samples: &mut [f32]) {
        let buffer_frames = self.buffer.len() / self.channels;

        for frame in samples.chunks_exact_mut(self.channels) {
            let transitioning =
                self.current_delay_frames != self.target_delay_frames;

            let blend = if transitioning {
                (self.transition_position as f32
                    / self.transition_frames.max(1) as f32)
                    .min(1.0)
            } else {
                1.0
            };

            for (channel, sample) in frame.iter_mut().enumerate() {
                let input = *sample;
                self.buffer[self.write_position * self.channels + channel] = input;

                let old_read = (self.write_position + buffer_frames
                    - self.current_delay_frames) % buffer_frames;

                let new_read = (self.write_position + buffer_frames
                    - self.target_delay_frames) % buffer_frames;

                let old_sample = self.buffer[old_read * self.channels + channel];
                let new_sample = self.buffer[new_read * self.channels + channel];

                *sample = old_sample * (1.0 - blend) + new_sample * blend;
            }

            self.write_position = (self.write_position + 1) % buffer_frames;

            if transitioning {
                self.transition_position += 1;

                if self.transition_position >= self.transition_frames.max(1) {
                    self.current_delay_frames = self.target_delay_frames;
                }
            }
        }
    }
}


#[cfg(test)]
mod tests {
    use super::*;

    const SAMPLE_RATE: u32 = 1_000;
    const CHANNELS: usize = 1;
    const TOLERANCE: f32 = 1e-5;

    const SETTLE_FRAMES: usize = 100;

    fn settle(delay: &mut Delay, channels: usize) {
        let mut silence = vec![0.0; SETTLE_FRAMES * channels];
        delay.process(&mut silence);
    }

    fn make_delay() -> Delay {
        Delay::new(SAMPLE_RATE, CHANNELS)
    }

    #[test]
    fn zero_delay_passes_audio_unchanged() {
        let mut delay = make_delay();
        let mut samples = vec![0.25, -0.5, 0.75, -1.0];

        delay.process(&mut samples);

        for (actual, expected) in samples.iter().zip([0.25, -0.5, 0.75, -1.0]) {
            assert!((actual - expected).abs() < TOLERANCE);
        }
    }

    #[test]
    fn delay_outputs_silence_before_delayed_audio_arrives() {
        let mut delay = make_delay();
        delay.set_delay_ms(10.0);
        settle(&mut delay, CHANNELS);

        let mut samples = vec![1.0; 10];

        delay.process(&mut samples);

        assert!(samples.iter().all(|sample| sample.abs() < TOLERANCE));
    }

    #[test]
    fn delay_outputs_audio_after_requested_number_of_frames() {
        let mut delay = make_delay();
        delay.set_delay_ms(10.0);
        settle(&mut delay, CHANNELS);

        let mut impulse = vec![0.0; 11];
        impulse[0] = 1.0;

        delay.process(&mut impulse);

        assert!(impulse[0].abs() < TOLERANCE);
        assert!(impulse[9].abs() < TOLERANCE);
        assert!((impulse[10] - 1.0).abs() < TOLERANCE);
    }

    #[test]
    fn delay_preserves_stereo_channel_separation() {
        const STEREO_CHANNELS: usize = 2;
        let mut delay = Delay::new(SAMPLE_RATE, STEREO_CHANNELS);
        delay.set_delay_ms(2.0);
        settle(&mut delay, STEREO_CHANNELS);

        let mut samples = vec![
            1.0, -1.0,
            0.0, 0.0,
            0.0, 0.0,
        ];

        delay.process(&mut samples);

        assert!(samples[0].abs() < TOLERANCE);
        assert!(samples[1].abs() < TOLERANCE);
        assert!((samples[4] - 1.0).abs() < TOLERANCE);
        assert!((samples[5] + 1.0).abs() < TOLERANCE);
    }

    #[test]
    fn changing_delay_fades_out_the_old_delay_and_settles_on_the_new_one() {
        const OLD_DELAY_FRAMES: usize = 10;
        const NEW_DELAY_FRAMES: usize = 5;
        let mut impulse = vec![0.0; SETTLE_FRAMES];
        impulse[0] = 1.0;
        let mut delay = make_delay();
        delay.set_delay_ms(OLD_DELAY_FRAMES as f32);
        settle(&mut delay, CHANNELS);

        delay.set_delay_ms(NEW_DELAY_FRAMES as f32);
        let mut during_change = impulse.clone();
        delay.process(&mut during_change);
        let mut after_change = impulse.clone();
        delay.process(&mut after_change);

        assert!((during_change[OLD_DELAY_FRAMES] - 0.5).abs() < TOLERANCE);
        assert!((during_change[NEW_DELAY_FRAMES] - 0.25).abs() < TOLERANCE);
        assert!(after_change[OLD_DELAY_FRAMES].abs() < TOLERANCE);
        assert!((after_change[NEW_DELAY_FRAMES] - 1.0).abs() < TOLERANCE);
    }
}

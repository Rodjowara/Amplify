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
    pending_delay_frames: Option<usize>,

    transition_position: usize,
    transition_frames: usize,
}

impl Delay {
    pub(super) fn new(sample_rate: u32, channels: usize) -> Self {
        assert!(sample_rate > 0);
        assert!(channels > 0);

        let max_frames =
            (MAX_DELAY_MS * sample_rate as f32
                / MILLISECONDS_PER_SECOND)
                .ceil() as usize;

        Self {
            channels,
            sample_rate,
            buffer: vec![0.0; (max_frames + 1) * channels],
            write_position: 0,
            current_delay_frames: 0,
            target_delay_frames: 0,
            pending_delay_frames: None,
            transition_position: 0,
            transition_frames:
                (TRANSITION_SECONDS * sample_rate as f32) as usize,
        }
    }

    fn start_transition(&mut self, frames: usize) {
        self.target_delay_frames = frames;
        self.transition_position = 0;
    }

    pub(super) fn set_delay_ms(&mut self, delay_ms: f32) {
        if !delay_ms.is_finite() || delay_ms < 0.0 {
            return;
        }

        let frames =
            (delay_ms * self.sample_rate as f32
                / MILLISECONDS_PER_SECOND)
                .round() as usize;

        let max_frames = self.buffer.len() / self.channels - 1;
        let frames = frames.min(max_frames);

        if frames == self.target_delay_frames {
            self.pending_delay_frames = None;
            return;
        }

        if self.current_delay_frames != self.target_delay_frames {
            // Let the current crossfade finish, then move to the
            // latest requested delay.
            self.pending_delay_frames = Some(frames);
        } else {
            self.start_transition(frames);
        }
    }

    pub(super) fn process(&mut self, samples: &mut [f32]) {
        let buffer_frames = self.buffer.len() / self.channels;
        let transition_frames = self.transition_frames.max(1);

        for frame in samples.chunks_exact_mut(self.channels) {
            let transitioning =
                self.current_delay_frames != self.target_delay_frames;

            let blend = if transitioning {
                (self.transition_position as f32
                    / transition_frames as f32)
                    .min(1.0)
            } else {
                1.0
            };

            for (channel, sample) in frame.iter_mut().enumerate() {
                let input = *sample;

                // A zero-frame delay means the current input,
                // not the old contents of the ring buffer.
                let old_sample = if self.current_delay_frames == 0 {
                    input
                } else {
                    let read_position =
                        (self.write_position + buffer_frames
                            - self.current_delay_frames)
                            % buffer_frames;

                    self.buffer[read_position * self.channels + channel]
                };

                let new_sample = if self.target_delay_frames == 0 {
                    input
                } else {
                    let read_position =
                        (self.write_position + buffer_frames
                            - self.target_delay_frames)
                            % buffer_frames;

                    self.buffer[read_position * self.channels + channel]
                };

                self.buffer[self.write_position * self.channels + channel] =
                    input;

                *sample = old_sample * (1.0 - blend)
                    + new_sample * blend;
            }

            self.write_position = (self.write_position + 1) % buffer_frames;

            if transitioning {
                self.transition_position += 1;

                if self.transition_position >= transition_frames {
                    self.current_delay_frames = self.target_delay_frames;

                    if let Some(pending) = self.pending_delay_frames.take()
                        && pending != self.current_delay_frames
                    {
                        self.start_transition(pending);
                    }
                }
            }
        }
    }
}


#[cfg(test)]
mod tests {
    use super::*;

    const SAMPLE_RATE: u32 = 1_000;
    const TOLERANCE: f32 = 1e-5;
    const SETTLE_FRAMES: usize = 100;

    fn make_delay(channels: usize) -> Delay {
        Delay::new(SAMPLE_RATE, channels)
    }

    fn settle(delay: &mut Delay, channels: usize) {
        let mut silence = vec![0.0; SETTLE_FRAMES * channels];
        delay.process(&mut silence);
    }

    #[test]
    fn zero_delay_passes_audio_unchanged() {
        let mut delay = make_delay(1);
        let mut samples = vec![0.25, -0.5, 0.75, -1.0];

        delay.process(&mut samples);

        for (actual, expected) in samples.iter().zip([0.25, -0.5, 0.75, -1.0]) {
            assert!((actual - expected).abs() < TOLERANCE);
        }
    }

    #[test]
    fn delay_outputs_silence_before_delayed_audio_arrives() {
        let mut delay = make_delay(1);
        delay.set_delay_ms(10.0);

        settle(&mut delay, 1);

        let mut impulse = vec![0.0; 11];
        impulse[0] = 1.0;

        delay.process(&mut impulse);

        assert!(impulse[0].abs() < TOLERANCE);
        assert!(impulse[9].abs() < TOLERANCE);
        assert!((impulse[10] - 1.0).abs() < TOLERANCE);
    }

    #[test]
    fn delay_preserves_stereo_channel_separation() {
        let mut delay = make_delay(2);
        delay.set_delay_ms(2.0);

        settle(&mut delay, 2);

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
    fn changing_delay_does_not_clear_existing_audio() {
        let mut delay = make_delay(1);
        delay.set_delay_ms(10.0);

        let mut first_block = vec![0.0; 4];
        first_block[0] = 1.0;
        delay.process(&mut first_block);

        delay.set_delay_ms(5.0);

        let mut second_block = vec![0.0; 40];
        delay.process(&mut second_block);

        assert!(
            second_block.iter().any(|sample| sample.abs() > TOLERANCE),
            "expected buffered audio to remain audible after changing delay"
        );
    }

    #[test]
    fn zero_delay_can_be_selected_after_a_delay() {
        let mut delay = make_delay(1);
        delay.set_delay_ms(10.0);
        settle(&mut delay, 1);

        delay.set_delay_ms(0.0);

        let mut samples = vec![0.5; 30];
        delay.process(&mut samples);

        let tail = &samples[21..];

        assert!(
            tail.iter().all(|sample| (*sample - 0.5).abs() < TOLERANCE)
        );
    }
}
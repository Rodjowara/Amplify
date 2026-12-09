use amp_core::state::Channels;

pub fn apply_channels(samples: &mut [f32], output_channels: u16, channels: Channels) {
    let output_channels = usize::from(output_channels);
    let stereo = channels.left && channels.right && !channels.woofer;
    if output_channels < 2 || stereo {
        return;
    }
    for frame in samples.chunks_exact_mut(output_channels) {
        let (left, right) = (frame[0], frame[1]);
        let sample = if channels.woofer {
            (left + right) / 2.0
        } else if channels.left {
            left
        } else if channels.right {
            right
        } else {
            0.0
        };
        frame.fill(sample);
    }
}

#[cfg(test)]
mod tests {
    use super::*;

    const STEREO: [f32; 4] = [0.2, 0.8, 0.4, 0.6];

    fn route(left: bool, right: bool, woofer: bool) -> Vec<f32> {
        let mut samples = STEREO.to_vec();
        apply_channels(&mut samples, 2, Channels { left, right, woofer });
        samples
    }

    #[test]
    fn left_and_right_keep_stereo() {
        assert_eq!(route(true, true, false), STEREO);
    }

    #[test]
    fn left_only_plays_left_on_every_output() {
        assert_eq!(route(true, false, false), [0.2, 0.2, 0.4, 0.4]);
    }

    #[test]
    fn right_only_plays_right_on_every_output() {
        assert_eq!(route(false, true, false), [0.8, 0.8, 0.6, 0.6]);
    }

    #[test]
    fn woofer_plays_the_mono_mix_even_with_left_and_right() {
        assert_eq!(route(true, true, true), [0.5, 0.5, 0.5, 0.5]);
    }

    #[test]
    fn nothing_selected_is_silent() {
        assert_eq!(route(false, false, false), [0.0; 4]);
    }
}

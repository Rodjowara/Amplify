pub(super) struct Phase {
    phase: bool
}

impl Phase{
    pub(super) fn new() -> Self {
        Self {
            phase: false
        }
    }

    pub(super) fn set_phase_shift(&mut self, phase: bool) {
        self.phase = phase;
    }

    pub(super) fn process(&mut self, samples: &mut [f32]) {
        if self.phase {
            for sample in samples.iter_mut() {
                *sample = -*sample;
            }
        }
    }
}
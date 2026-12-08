use amp_core::state::MAX_VOLUME_PERCENT;

pub fn apply_volume(samples: &mut [f32], volume_percent: u8, volume_maestro: u8) {
    let level = f32::from(volume_percent) / f32::from(MAX_VOLUME_PERCENT);
    let level_maestro = f32::from(volume_maestro) / f32::from(MAX_VOLUME_PERCENT);
    let gain = level * level * level_maestro * level_maestro;
    for sample in samples {
        *sample *= gain;
    }
}
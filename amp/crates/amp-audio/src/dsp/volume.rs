use amp_core::state::MAX_MASTER_VOLUME_PERCENT;

use super::db_to_amplitude;

pub fn apply_volume(samples: &mut [f32], volume_db: f32, master_volume_percent: u8) {
    let level_maestro = f32::from(master_volume_percent) / f32::from(MAX_MASTER_VOLUME_PERCENT);
    let gain = db_to_amplitude(volume_db) * level_maestro * level_maestro;
    for sample in samples {
        *sample *= gain;
    }
}

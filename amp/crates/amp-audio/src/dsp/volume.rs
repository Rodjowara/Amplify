use super::db_to_amplitude;

pub fn apply_volume(samples: &mut [f32], volume_db: f32) {
    let gain = db_to_amplitude(volume_db);
    for sample in samples {
        *sample *= gain;
    }
}

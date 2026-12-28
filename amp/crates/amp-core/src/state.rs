use std::sync::{Arc, RwLock};

#[derive(Debug, Clone, PartialEq)]
pub struct SnapserverAddress {
    pub host: String,
    pub port: u16,
}

#[derive(Debug, Clone, Copy, PartialEq)]
pub struct Channels {
    pub left: bool,
    pub right: bool,
    pub woofer: bool,
}

impl Default for Channels {
    fn default() -> Self {
        Self { left: true, right: true, woofer: false }
    }
}

#[derive(Debug, Clone, PartialEq)]
pub struct Track {
    pub title: String,
    pub artist: String,
    pub art_url: String,
}

pub const MAX_VOLUME_DB: f32 = 0.0;
pub const MIN_VOLUME_DB: f32 = -60.0;
const DEFAULT_VOLUME_DB: f32 = -30.0;

pub const MAX_MASTER_VOLUME_PERCENT: u8 = 100;
const DEFAULT_MASTER_VOLUME_PERCENT: u8 = MAX_MASTER_VOLUME_PERCENT;

pub const MAX_GAIN_TENTHS_DB: i16 = 120;
pub const MIN_GAIN_TENTHS_DB: i16 = -120;
const DEFAULT_GAIN_TENTHS_DB: i16 = 0;

pub const MIN_DELAY_USEC: u32 = 0;
pub const MAX_DELAY_USEC: u32 = 30_000;
const DEFAULT_DELAY_USEC: u32 = 0;

pub const MIN_CROSSOVER_HZ: f32 = 40.0;
pub const MAX_CROSSOVER_HZ: f32 = 250.0;
const DEFAULT_CROSSOVER_HZ: f32 = 120.0;

pub const EQ_BAND_COUNT: usize = 10;
pub const MIN_EQ_GAIN_DB: i8 = -12;
pub const MAX_EQ_GAIN_DB: i8 = 12;
const DEFAULT_EQ_GAIN_DB: i8 = 0;

#[derive(Debug, Clone, Copy, PartialEq)]
pub enum ChangeSource {
    Local,
    Maestro,
}

pub struct AmpState {
    pub snapserver: Option<SnapserverAddress>,
    pub name: String,
    pub volume_db: f32,
    pub master_volume_percent: u8,
    pub gain_tenths_db: i16,
    pub eq_gains_db: [i8; EQ_BAND_COUNT],
    pub muted: bool,
    pub solo: bool,
    pub channels: Channels,
    pub track: Option<Track>,
    pub language: String,
    pub maestro_connected: bool,
    pub delay_usec: u32,
    pub phase: bool,
    pub crossover_hz: f32,
    pub solo_exists: bool,
    pub woofer_exists: bool,
    pub change_listeners: Vec<Box<dyn Fn(ChangeSource) + Send + Sync>>,
    updating: bool,
    changed_while_updating: bool,
}

pub fn check_volume_db(volume_db: f32) -> Result<f32, String> {
    if !(MIN_VOLUME_DB..=MAX_VOLUME_DB).contains(&volume_db) {
        return Err(format!("volume must be between {MIN_VOLUME_DB} and {MAX_VOLUME_DB} dB"));
    }
    Ok(volume_db)
}

pub fn check_gain_tenths_db(gain_tenths_db: i32) -> Result<i16, String> {
    i16::try_from(gain_tenths_db)
        .ok()
        .filter(|gain| (MIN_GAIN_TENTHS_DB..=MAX_GAIN_TENTHS_DB).contains(gain))
        .ok_or_else(|| format!("gain must be between {MIN_GAIN_TENTHS_DB} and {MAX_GAIN_TENTHS_DB} tenths of a dB"))
}

pub fn check_delay_usec(delay_usec: u32) -> Result<u32, String> {
    if !(MIN_DELAY_USEC..=MAX_DELAY_USEC).contains(&delay_usec) {
        return Err(format!("delay must be between {MIN_DELAY_USEC} and {MAX_DELAY_USEC} microseconds"));
    }
    Ok(delay_usec)
}

pub fn check_crossover_hz(crossover_hz: f32) -> Result<f32, String> {
    if !(MIN_CROSSOVER_HZ..=MAX_CROSSOVER_HZ).contains(&crossover_hz) {
        return Err(format!("crossover must be between {MIN_CROSSOVER_HZ} and {MAX_CROSSOVER_HZ} Hz"));
    }
    Ok(crossover_hz)
}

pub fn check_eq_band(band: u32) -> Result<usize, String> {
    usize::try_from(band)
        .ok()
        .filter(|band| *band < EQ_BAND_COUNT)
        .ok_or_else(|| format!("eq band must be below {EQ_BAND_COUNT}"))
}

pub fn check_eq_gain_db(gain_db: i32) -> Result<i8, String> {
    i8::try_from(gain_db)
        .ok()
        .filter(|gain| (MIN_EQ_GAIN_DB..=MAX_EQ_GAIN_DB).contains(gain))
        .ok_or_else(|| format!("eq gain must be between {MIN_EQ_GAIN_DB} and {MAX_EQ_GAIN_DB} dB"))
}

impl AmpState {
    pub fn set_volume_db(&mut self, volume_db: f32) -> Result<(), String> {
        self.volume_db = check_volume_db(volume_db)?;
        self.notify_listeners();
        Ok(())
    }

    pub fn set_master_volume_percent(&mut self, master_volume_percent: u32) -> Result<(), String> {
        self.master_volume_percent = u8::try_from(master_volume_percent)
            .ok()
            .filter(|volume| *volume <= MAX_MASTER_VOLUME_PERCENT)
            .ok_or_else(|| format!("master volume must be between 0 and {MAX_MASTER_VOLUME_PERCENT}"))?;
        self.notify_listeners();
        Ok(())
    }

    pub fn set_name(&mut self, name: String) {
        if self.name != name {
            self.name = name;
            self.notify_listeners();
        }
    }

    pub fn set_gain_tenths_db(&mut self, gain_tenths_db: i32) -> Result<(), String> {
        self.gain_tenths_db = check_gain_tenths_db(gain_tenths_db)?;
        self.notify_listeners();
        Ok(())
    }

    pub fn set_delay_usec(&mut self, delay_usec: u32) -> Result<(), String> {
        self.delay_usec = check_delay_usec(delay_usec)?;
        self.notify_listeners();
        Ok(())
    }

    pub fn set_crossover_hz(&mut self, crossover_hz: f32) -> Result<(), String> {
        self.crossover_hz = check_crossover_hz(crossover_hz)?;
        self.notify_listeners();
        Ok(())
    }

    pub fn set_phase(&mut self, phase: bool) {
        if self.phase != phase {
            self.phase = phase;
            self.notify_listeners();
        }
    }

    pub fn set_eq_gain_db(&mut self, band: usize, gain_db: i32) -> Result<(), String> {
        let gain = check_eq_gain_db(gain_db)?;
        let slot = self
            .eq_gains_db
            .get_mut(band)
            .ok_or_else(|| format!("band must be between 0 and {}", EQ_BAND_COUNT - 1))?;
        *slot = gain;
        self.notify_listeners();
        Ok(())
    }

    pub fn set_solo(&mut self, solo: bool) {
        if self.solo != solo {
            self.solo = solo;
            self.notify_listeners();
        }
    }

    pub fn set_solo_exists(&mut self, solo_exists: bool) {
        if self.solo_exists != solo_exists {
            self.solo_exists = solo_exists;
            self.notify_listeners();
        }
    }

    pub fn solo(&self) -> bool {
        self.solo
    }

    pub fn set_woofer_exists(&mut self, woofer_exists: bool) {
        if self.woofer_exists != woofer_exists {
            self.woofer_exists = woofer_exists;
            self.notify_listeners();
        }
    }

    pub fn set_maestro_connected(&mut self, connected: bool) {
        if self.maestro_connected != connected {
            self.maestro_connected = connected;
            self.notify_listeners();
        }
    }

    pub fn set_muted(&mut self, muted: bool) {
        if self.muted != muted {
            self.muted = muted;
            self.notify_listeners();
        }
    }

    pub fn set_channels(&mut self, channels: Channels) {
        if self.channels != channels {
            self.channels = channels;
            self.notify_listeners();
        }
    }

    pub fn set_track(&mut self, track: Option<Track>) {
        if self.track != track {
            self.track = track;
            self.notify_listeners();
        }
    }

    pub fn set_language(&mut self, language: String) {
        if self.language != language {
            self.language = language;
            self.notify_listeners();
        }
    }

    pub fn update<T>(&mut self, source: ChangeSource, apply: impl FnOnce(&mut Self) -> T) -> T {
        self.updating = true;
        let result = apply(self);
        self.updating = false;
        if std::mem::take(&mut self.changed_while_updating) {
            self.notify_listeners_from(source);
        }
        result
    }

    fn notify_listeners(&mut self) {
        if self.updating {
            self.changed_while_updating = true;
        } else {
            self.notify_listeners_from(ChangeSource::Local);
        }
    }

    fn notify_listeners_from(&self, source: ChangeSource) {
        for notify_listener in &self.change_listeners {
            notify_listener(source);
        }
    }
}

impl Default for AmpState {
    fn default() -> Self {
        Self { snapserver: None, 
            name: "Slim Shady".to_string(),
            volume_db: DEFAULT_VOLUME_DB,
            master_volume_percent: DEFAULT_MASTER_VOLUME_PERCENT,
            gain_tenths_db: DEFAULT_GAIN_TENTHS_DB,
            eq_gains_db: [DEFAULT_EQ_GAIN_DB; EQ_BAND_COUNT],
            phase: false, 
            muted: false,
            crossover_hz: DEFAULT_CROSSOVER_HZ,
            solo: false,
            solo_exists: false,
            woofer_exists: false,
            channels: Channels::default(), maestro_connected: false,
            track: None,
            language: String::new(),
            delay_usec: DEFAULT_DELAY_USEC, 
            change_listeners: Vec::new(),
            updating: false,
            changed_while_updating: false,
        }
    }
}

pub type SharedState = Arc<RwLock<AmpState>>;

#[cfg(test)]
mod tests {
    use super::*;
    use std::sync::atomic::{AtomicUsize, Ordering};

    #[test]
    fn set_muted_notifies_listeners_only_when_it_changes() {
        let notifications = Arc::new(AtomicUsize::new(0));
        let counter = notifications.clone();
        let mut state = AmpState::default();
        state.change_listeners.push(Box::new(move |_| {
            counter.fetch_add(1, Ordering::SeqCst);
        }));

        state.set_muted(true);
        state.set_muted(true);

        assert!(state.muted);
        assert_eq!(notifications.load(Ordering::SeqCst), 1);
    }

    #[test]
    fn update_notifies_listeners_once_with_its_source() {
        let sources = Arc::new(RwLock::new(Vec::new()));
        let recorded_sources = sources.clone();
        let mut state = AmpState::default();
        state.change_listeners.push(Box::new(move |source| {
            recorded_sources.write().unwrap().push(source);
        }));

        state.update(ChangeSource::Maestro, |state| {
            state.set_muted(true);
            state.set_solo(true);
        });
        state.update(ChangeSource::Maestro, |state| state.set_muted(true));

        assert_eq!(*sources.read().unwrap(), [ChangeSource::Maestro]);
    }

    #[test]
    fn set_gain_tenths_db_accepts_the_range_and_rejects_values_outside_it() {
        let mut state = AmpState::default();

        assert!(state.set_gain_tenths_db(i32::from(MAX_GAIN_TENTHS_DB) + 1).is_err());
        assert!(state.set_gain_tenths_db(i32::from(MIN_GAIN_TENTHS_DB) - 1).is_err());
        assert!(state.set_gain_tenths_db(i32::from(MIN_GAIN_TENTHS_DB)).is_ok());
        assert_eq!(state.gain_tenths_db, MIN_GAIN_TENTHS_DB);
    }

    #[test]
    fn set_delay_usec_accepts_the_range_and_rejects_values_outside_it() {
        let mut state = AmpState::default();

        assert!(state.set_delay_usec(MAX_DELAY_USEC + 1).is_err());
        assert!(state.set_delay_usec(MAX_DELAY_USEC).is_ok());
        assert_eq!(state.delay_usec, MAX_DELAY_USEC);
    }

    #[test]
    fn set_eq_gain_db_changes_only_the_requested_band_and_rejects_bad_input() {
        const BAND: usize = 3;
        const GAIN_DB: i8 = 5;
        let mut state = AmpState::default();

        state.set_eq_gain_db(BAND, i32::from(GAIN_DB)).unwrap();

        assert!(state.set_eq_gain_db(EQ_BAND_COUNT, 0).is_err());
        assert!(state.set_eq_gain_db(0, i32::from(MAX_EQ_GAIN_DB) + 1).is_err());
        for (band, gain) in state.eq_gains_db.iter().enumerate() {
            let expected = if band == BAND { GAIN_DB } else { DEFAULT_EQ_GAIN_DB };
            assert_eq!(*gain, expected);
        }
    }
}

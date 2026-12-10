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

pub const MAX_VOLUME_PERCENT: u8 = 100;
const DEFAULT_VOLUME_PERCENT: u8 = 50;

pub const MAX_GAIN_TENTHS_DB: i16 = 120;
pub const MIN_GAIN_TENTHS_DB: i16 = -120;
const DEFAULT_GAIN_TENTHS_DB: i16 = 0;

pub const MIN_DELAY_USEC: u32 = 0;
pub const MAX_DELAY_USEC: u32 = 30_000;
const DEFAULT_DELAY_USEC: u32 = 0;

pub const EQ_BAND_COUNT: usize = 10;
pub const MIN_EQ_GAIN_DB: i8 = -12;
pub const MAX_EQ_GAIN_DB: i8 = 12;
const DEFAULT_EQ_GAIN_DB: i8 = 0;

pub struct AmpState {
    pub snapserver: Option<SnapserverAddress>,
    pub volume_percent: u8,
    pub volume_percent_maestro: u8,
    pub gain_tenths_db: i16,
    pub eq_gains_db: [i8; EQ_BAND_COUNT],
    pub muted: bool,
    pub solo: bool,
    pub channels: Channels,
    pub maestro_connected: bool,
    pub delay_usec: u32,
    pub phase: bool,
    pub change_listeners: Vec<Box<dyn Fn() + Send + Sync>>,
}

impl AmpState {
    pub fn set_volume(&mut self, volume_percent: u32) -> Result<(), String> {
        self.volume_percent = u8::try_from(volume_percent)
            .ok()
            .filter(|volume| *volume <= MAX_VOLUME_PERCENT)
            .ok_or_else(|| format!("volume must be between 0 and {MAX_VOLUME_PERCENT}"))?;
        self.notify_listeners();
        Ok(())
    }

    pub fn set_volume_maestro(&mut self, volume_percent: u32) -> Result<(), String> {
        self.volume_percent_maestro = u8::try_from(volume_percent)
            .ok()
            .filter(|volume| *volume <= MAX_VOLUME_PERCENT)
            .ok_or_else(|| format!("volume must be between 0 and {MAX_VOLUME_PERCENT}"))?;
        self.notify_listeners();
        Ok(())
    }

    pub fn set_gain_tenths_db(&mut self, gain_tenths_db: i32) -> Result<(), String> {
        self.gain_tenths_db = i16::try_from(gain_tenths_db)
            .ok()
            .filter(|gain| (MIN_GAIN_TENTHS_DB..=MAX_GAIN_TENTHS_DB).contains(gain))
            .ok_or_else(|| {
                format!("gain must be between {MIN_GAIN_TENTHS_DB} and {MAX_GAIN_TENTHS_DB} tenths of a dB")
            })?;
        self.notify_listeners();
        Ok(())
    }

    pub fn set_delay_usec(&mut self, delay_usec: u32) -> Result<(), String> {
        if !(MIN_DELAY_USEC..=MAX_DELAY_USEC).contains(&delay_usec) {
            return Err(format!("delay must be between {MIN_DELAY_USEC} and {MAX_DELAY_USEC} microseconds"));
        }
        self.delay_usec = delay_usec;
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
        let gain = i8::try_from(gain_db)
            .ok()
            .filter(|gain| (MIN_EQ_GAIN_DB..=MAX_EQ_GAIN_DB).contains(gain))
            .ok_or_else(|| format!("gain must be between {MIN_EQ_GAIN_DB} and {MAX_EQ_GAIN_DB} dB"))?;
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

    pub fn solo(&self) -> bool {
        self.solo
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

    fn notify_listeners(&self) {
        for notify_listener in &self.change_listeners {
            notify_listener();
        }
    }
}

impl Default for AmpState {
    fn default() -> Self {
        Self { snapserver: None, 
            volume_percent_maestro: DEFAULT_VOLUME_PERCENT, 
            volume_percent: DEFAULT_VOLUME_PERCENT, 
            gain_tenths_db: DEFAULT_GAIN_TENTHS_DB,
            eq_gains_db: [DEFAULT_EQ_GAIN_DB; EQ_BAND_COUNT],
            phase: false, 
            muted: false,
            solo: false,
            channels: Channels::default(), maestro_connected: false, 
            delay_usec: DEFAULT_DELAY_USEC, 
            change_listeners: Vec::new() 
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
        state.change_listeners.push(Box::new(move || {
            counter.fetch_add(1, Ordering::SeqCst);
        }));

        state.set_muted(true);
        state.set_muted(true);

        assert!(state.muted);
        assert_eq!(notifications.load(Ordering::SeqCst), 1);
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
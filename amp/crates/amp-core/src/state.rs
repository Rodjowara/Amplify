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

pub struct AmpState {
    pub snapserver: Option<SnapserverAddress>,
    pub volume_percent: u8,
    pub muted: bool,
    pub channels: Channels,
    pub maestro_connected: bool,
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
        Self { snapserver: None, volume_percent: DEFAULT_VOLUME_PERCENT, muted: false, channels: Channels::default(), maestro_connected: false, change_listeners: Vec::new() }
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
}

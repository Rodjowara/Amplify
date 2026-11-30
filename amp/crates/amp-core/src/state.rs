use std::sync::{Arc, RwLock};

#[derive(Debug, Clone, PartialEq)]
pub struct SnapserverAddress {
    pub host: String,
    pub port: u16,
}

pub const MAX_VOLUME_PERCENT: u8 = 100;
const DEFAULT_VOLUME_PERCENT: u8 = 50;

pub struct AmpState {
    pub snapserver: Option<SnapserverAddress>,
    pub volume_percent: u8,
    pub change_listeners: Vec<Box<dyn Fn() + Send + Sync>>,
}

impl AmpState {
    pub fn set_volume(&mut self, volume_percent: u32) -> Result<(), String> {
        self.volume_percent = u8::try_from(volume_percent)
            .ok()
            .filter(|volume| *volume <= MAX_VOLUME_PERCENT)
            .ok_or_else(|| format!("volume must be between 0 and {MAX_VOLUME_PERCENT}"))?;
        for notify_listener in &self.change_listeners {
            notify_listener();
        }
        Ok(())
    }
}

impl Default for AmpState {
    fn default() -> Self {
        Self { snapserver: None, volume_percent: DEFAULT_VOLUME_PERCENT, change_listeners: Vec::new() }
    }
}

pub type SharedState = Arc<RwLock<AmpState>>;
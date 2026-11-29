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
}

impl Default for AmpState {
    fn default() -> Self {
        Self { snapserver: None, volume_percent: DEFAULT_VOLUME_PERCENT }
    }
}

pub type SharedState = Arc<RwLock<AmpState>>;
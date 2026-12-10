use amp_core::state::{Channels, SharedState};
use qtbridge::{QmlObject, qobject};
use std::cell::RefCell;
use std::net::UdpSocket;
use std::rc::Rc;

#[derive(Default)]
pub struct Greeter {}

const ROUTE_PROBE_ADDRESS: &str = "8.8.8.8:80";

fn ip_address() -> String {
    UdpSocket::bind("0.0.0.0:0")
        .and_then(|socket| {
            socket.connect(ROUTE_PROBE_ADDRESS)?;
            socket.local_addr()
        })
        .map(|address| address.ip().to_string())
        .unwrap_or_default()
}

#[qobject(Singleton)]
impl Greeter {
    qproperty!("message", Read = message, Constant);

    fn message(&self) -> String {
        ip_address()
    }
}

pub struct AmpBackend {
    state: SharedState,
}

impl AmpBackend {
    pub fn new(state: SharedState) -> Rc<RefCell<Self>> {
        let backend = Rc::new(RefCell::new(Self { state: state.clone() }));
        Self::attach_qobject(&backend);
        let qt_thread = backend.borrow().get_thread_handle();
        state.write().expect("state lock poisoned").change_listeners
            .push(Box::new(move || qt_thread.invoke_mut(Self::state_changed)));
        backend
    }

    fn update_channels(&self, update: impl FnOnce(&mut Channels)) {
        let mut state = self.state.write().expect("state lock poisoned");
        let mut channels = state.channels;
        update(&mut channels);
        state.set_channels(channels);
    }
}

#[qobject(NoQmlElement)]
impl AmpBackend {
    qproperty!("volumePercent", Read = volume_percent, Write = set_volume_percent, Notify = state_changed);
    qproperty!("gainTenthsDb", Read = gain_tenths_db, Write = set_gain_tenths_db, Notify = state_changed);
    qproperty!("delayMsec", Read = delay_msec, Write = set_delay_msec, Notify = state_changed);
    qproperty!("phase", Read = phase, Write = set_phase, Notify = state_changed);
    qproperty!("maestroConnected", Read = maestro_connected, Notify = state_changed);
    qproperty!("muted", Read = muted, Write = set_muted, Notify = state_changed);
    qproperty!("solo", Read = solo, Write = set_solo, Notify = state_changed);
    qproperty!("leftChannel", Read = left_channel, Write = set_left_channel, Notify = state_changed);
    qproperty!("rightChannel", Read = right_channel, Write = set_right_channel, Notify = state_changed);
    qproperty!("wooferChannel", Read = woofer_channel, Write = set_woofer_channel, Notify = state_changed);

    fn volume_percent(&self) -> u8 {
        self.state.read().expect("state lock poisoned").volume_percent
    }

    fn set_volume_percent(&mut self, volume_percent: u8) {
        if let Err(e) = self.state.write().expect("state lock poisoned").set_volume(volume_percent.into()) {
            eprintln!("failed to set volume: {e}");
        }
    }

    fn gain_tenths_db(&self) -> i32 {
        self.state.read().expect("state lock poisoned").gain_tenths_db.into()
    }
    
    fn set_gain_tenths_db(&mut self, gain_tenths_db: i32) {
        if let Err(e) = self.state.write().expect("state lock poisoned").set_gain_tenths_db(gain_tenths_db) {
            eprintln!("failed to set gain: {e}");
        }
    }

    fn delay_msec(&self) -> u32 {
        self.state.read().expect("state lock poisoned").delay_usec / 1_000
    }

    fn set_delay_msec(&mut self, delay_msec: u32) {
        if let Err(e) = self.state.write().expect("state lock poisoned").set_delay_usec(delay_msec * 1_000) {
            eprintln!("failed to set delay: {e}");
        }
    }

    fn solo(&self) -> bool {
        self.state.read().expect("state lock poisoned").solo
    }

    fn set_solo(&mut self, solo: bool) {
        self.state.write().expect("state lock poisoned").set_solo(solo);
    }

    #[qslot]
    fn set_eq_gain_db(&mut self, band: i32, gain_db: f64) {
        let Ok(band) = usize::try_from(band) else {
            eprintln!("failed to set equalizer gain: invalid band {band}");
            return;
        };
        if !gain_db.is_finite() {
            eprintln!("failed to set equalizer gain: {gain_db} is not a valid gain");
            return;
        }
        let gain = gain_db.round() as i32;
        if let Err(e) = self.state.write().expect("state lock poisoned").set_eq_gain_db(band, gain) {
            eprintln!("failed to set equalizer gain: {e}");
        }
    }

    #[qslot]
    fn eq_gain_db(&self, band: i32) -> i32 {
        usize::try_from(band)
            .ok()
            .and_then(|band| self.state.read().expect("state lock poisoned").eq_gains_db.get(band).copied())
            .map(i32::from)
            .unwrap_or_default()
    }

    fn phase(&self) -> bool {
        self.state.read().expect("state lock poisoned").phase
    }

    fn set_phase(&mut self, phase: bool) {
        self.state.write().expect("state lock poisoned").set_phase(phase);
    }

    fn maestro_connected(&self) -> bool {
        self.state.read().expect("state lock poisoned").maestro_connected
    }

    fn muted(&self) -> bool {
        self.state.read().expect("state lock poisoned").muted
    }

    fn set_muted(&mut self, muted: bool) {
        self.state.write().expect("state lock poisoned").set_muted(muted);
    }

    fn left_channel(&self) -> bool {
        self.state.read().expect("state lock poisoned").channels.left
    }

    fn set_left_channel(&mut self, left: bool) {
        self.update_channels(|channels| channels.left = left);
    }

    fn right_channel(&self) -> bool {
        self.state.read().expect("state lock poisoned").channels.right
    }

    fn set_right_channel(&mut self, right: bool) {
        self.update_channels(|channels| channels.right = right);
    }

    fn woofer_channel(&self) -> bool {
        self.state.read().expect("state lock poisoned").channels.woofer
    }

    fn set_woofer_channel(&mut self, woofer: bool) {
        self.update_channels(|channels| channels.woofer = woofer);
    }

    #[qsignal]
    fn state_changed(&mut self);
}
use amp_core::state::{Channels, SharedState, Track};
use qtbridge::{QmlObject, qobject};
use std::cell::RefCell;
use std::net::UdpSocket;
use std::rc::Rc;

#[derive(Default)]
pub struct Greeter {}

const ROUTE_PROBE_ADDRESS: &str = "8.8.8.8:80";
const USEC_PER_MSEC: f32 = 1_000.0;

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
            .push(Box::new(move |_| qt_thread.invoke_mut(Self::state_changed)));
        backend
    }

    fn update_channels(&self, update: impl FnOnce(&mut Channels)) {
        let mut state = self.state.write().expect("state lock poisoned");
        let mut channels = state.channels;
        update(&mut channels);
        state.set_channels(channels);
    }

    fn track_field(&self, field: impl FnOnce(&Track) -> String) -> String {
        self.state.read().expect("state lock poisoned").track.as_ref().map(field).unwrap_or_default()
    }
}

#[qobject(NoQmlElement)]
impl AmpBackend {
    qproperty!("volumeDb", Read = volume_db, Write = set_volume_db, Notify = state_changed);
    qproperty!("gainTenthsDb", Read = gain_tenths_db, Write = set_gain_tenths_db, Notify = state_changed);
    qproperty!("delayMsec", Read = delay_msec, Write = set_delay_msec, Notify = state_changed);
    qproperty!("phase", Read = phase, Write = set_phase, Notify = state_changed);
    qproperty!("maestroConnected", Read = maestro_connected, Notify = state_changed);
    qproperty!("muted", Read = muted, Write = set_muted, Notify = state_changed);
    qproperty!("solo", Read = solo, Write = set_solo, Notify = state_changed);
    qproperty!("crossoverHz", Read = crossover_hz, Write = set_crossover_hz, Notify = state_changed);
    qproperty!("eqGainsDb", Read = eq_gains_db, Notify = state_changed);
    qproperty!("leftChannel", Read = left_channel, Write = set_left_channel, Notify = state_changed);
    qproperty!("rightChannel", Read = right_channel, Write = set_right_channel, Notify = state_changed);
    qproperty!("wooferChannel", Read = woofer_channel, Write = set_woofer_channel, Notify = state_changed);
    qproperty!("trackTitle", Read = track_title, Notify = state_changed);
    qproperty!("trackArtist", Read = track_artist, Notify = state_changed);
    qproperty!("trackArtUrl", Read = track_art_url, Notify = state_changed);
    qproperty!("ampName", Read = amp_name, Notify = state_changed);
    qproperty!("language", Read = language, Notify = state_changed);

    fn volume_db(&self) -> f32 {
        self.state.read().expect("state lock poisoned").volume_db
    }

    fn set_volume_db(&mut self, volume_db: f32) {
        if let Err(e) = self.state.write().expect("state lock poisoned").set_volume_db(volume_db) {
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

    fn delay_msec(&self) -> f32 {
        self.state.read().expect("state lock poisoned").delay_usec as f32 / USEC_PER_MSEC
    }

    fn set_delay_msec(&mut self, delay_msec: f32) {
        let delay_usec = (delay_msec * USEC_PER_MSEC).round() as u32;
        if let Err(e) = self.state.write().expect("state lock poisoned").set_delay_usec(delay_usec) {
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

    fn eq_gains_db(&self) -> Vec<i32> {
        self.state.read().expect("state lock poisoned").eq_gains_db.map(i32::from).to_vec()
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

    fn crossover_hz(&self) -> f32 {
        self.state.read().expect("state lock poisoned").crossover_hz
    }

    fn set_crossover_hz(&mut self, crossover_hz: f32) {
        if let Err(e) = self.state.write().expect("state lock poisoned").set_crossover_hz(crossover_hz) {
            eprintln!("failed to set crossover: {e}");
        }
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

    fn track_title(&self) -> String {
        self.track_field(|track| track.title.clone())
    }

    fn track_artist(&self) -> String {
        self.track_field(|track| track.artist.clone())
    }

    fn track_art_url(&self) -> String {
        self.track_field(|track| track.art_url.clone())
    }

    fn amp_name(&self) -> String {
        self.state.read().expect("state lock poisoned").name.clone()
    }

    fn language(&self) -> String {
        self.state.read().expect("state lock poisoned").language.clone()
    }

    #[qsignal]
    fn state_changed(&mut self);
}
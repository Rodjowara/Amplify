use amp_core::state::SharedState;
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
}

#[qobject(NoQmlElement)]
impl AmpBackend {
    qproperty!("volumePercent", Read = volume_percent, Write = set_volume_percent, Notify = state_changed);
    qproperty!("gainTenthsDb", Read = gain_tenths_db, Write = set_gain_tenths_db, Notify = state_changed);
    qproperty!("delayMsec", Read = delay_msec, Write = set_delay_msec, Notify = state_changed);
    qproperty!("phase", Read = phase, Write = set_phase, Notify = state_changed);
    qproperty!("maestroConnected", Read = maestro_connected, Notify = state_changed);
    qproperty!("muted", Read = muted, Write = set_muted, Notify = state_changed);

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

    fn delay_msec(&self) -> f64 {
        f64::from(self.state.read().expect("state lock poisoned").delay_msec) / 1000.0
    }

    fn set_delay_msec(&mut self, delay_msec: f64) {
        if !delay_msec.is_finite() || delay_msec < 0.0 {
            eprintln!("failed to set delay: {delay_msec} is not a valid delay");
            return;
        }
        let delay_msec = (delay_msec * 1000.0).round() as u32;
        if let Err(e) = self.state.write().expect("state lock poisoned").set_delay_msec(delay_msec) {
            eprintln!("failed to set delay: {e}");
        }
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

    #[qsignal]
    fn state_changed(&mut self);
}
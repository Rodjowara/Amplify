use amp_core::state::SharedState;
use qtbridge::qobject;
use std::net::UdpSocket;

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
        .unwrap_or_else(|_| "No network".into())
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
    pub fn new(state: SharedState) -> Self {
        Self { state }
    }
}

#[qobject(NoQmlElement)]
impl AmpBackend {
    qproperty!("volumePercent", Read = volume_percent, Write = set_volume_percent, Notify = volume_percent_changed);

    fn volume_percent(&self) -> u8 {
        self.state.read().expect("state lock poisoned").volume_percent
    }

    fn set_volume_percent(&mut self, volume_percent: u8) {
        self.state.write().expect("state lock poisoned").volume_percent = volume_percent;
        self.volume_percent_changed();
    }

    #[qsignal]
    fn volume_percent_changed(&mut self);
}

use std::net::SocketAddr;
use std::thread::{self, JoinHandle};
use std::time::Duration;

use amp_audio::output::PlaybackSource;
use amp_core::state::SharedState;
use tonic::transport::Server;

use crate::maestro_service::MaestroService;
use crate::proto::amp::amp_service_server::AmpServiceServer;

const KEEPALIVE_INTERVAL: Duration = Duration::from_secs(5);

pub async fn serve(
    addr: SocketAddr,
    state: SharedState,
    slot: PlaybackSource,
) -> Result<(), tonic::transport::Error> {
    Server::builder()
        .http2_keepalive_interval(Some(KEEPALIVE_INTERVAL))
        .add_service(AmpServiceServer::new(MaestroService::new(state, slot)))
        .serve(addr)
        .await
}

/// Runs the gRPC server on its own thread with its own tokio runtime.
pub fn spawn(addr: SocketAddr, state: SharedState, slot: PlaybackSource) -> JoinHandle<()> {
    thread::Builder::new()
        .name("amp-control".into())
        .spawn(move || {
            let runtime = tokio::runtime::Builder::new_multi_thread()
                .enable_all()
                .build()
                .expect("failed to build tokio runtime");

            if let Err(e) = runtime.block_on(serve(addr, state, slot)) {
                eprintln!("gRPC server stopped: {e}");
            }
        })
        .expect("failed to spawn control thread")
}
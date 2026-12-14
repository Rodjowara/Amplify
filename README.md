# Amplify

Maestro runs on a laptop and streams music over the local network to one or more amps (Raspberry Pis with speakers).

## Running the whole system

The laptop and the amps must be on the same network. The laptop's firewall has to allow incoming TCP 1704 (audio), and each amp's TCP 50051 (control).

1. **Start the amp.** Either [on a Raspberry Pi](amp/README.md), or on a Linux PC after the [Linux setup](amp/README.md#linux-setup), with `amp-run` from `amp/`. Its IP address is shown in the top bar and printed in the console.
2. **Start Maestro** on the laptop after the [Linux](maestro/README.md#linux-setup), [macOS](maestro/README.md#macos-setup-apple-silicon) or [Windows](maestro/README.md#windows-setup) setup. Run only one Maestro per laptop, because it needs port 1704.
3. **Connect them.** In Maestro's sidebar press **+** next to **Amps** and enter a name and the amp's IP address. The amp then shows "Paired to: Maestro".
4. **Play something.** On the **Debug** page paste the path of an audio file and press **Add to playlist**, then press **Play** on the **Playlist** page.

Both can run on one Linux PC for development. Use `127.0.0.1` as the amp's IP address.

**Project structure**<br>
Maestro -> code for the Maestro part of the project<br>
Amp -> code for the Amp part of the project<br>
Shared -> proto file and all other files that need to be shared across subprojects<br>

**Amp subproject, folder explanation**<br>
crates/amp-app -> main.rs, startup, wiring, tokio runtime<br>
crates/amp-core -> shared state of the system (eg. audio volume is needed for both the screen and the DSP chain)<br>
crates/amp-control -> gRPC server<br>
crates/amp-audio -> DSP chain and Snapcast wrapper<br>
crates/amp-ui -> Qt Bridge<br>
crates/amp-ui/qml -> QML files<br>

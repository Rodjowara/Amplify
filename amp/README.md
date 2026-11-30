# Amp

## Linux setup

Needs Rust 1.88+, g++ and **Qt 6.12+**.

```
aqt install-qt linux desktop 6.12.0 linux_gcc_64 -O ~/Qt
curl -sSf https://sh.rustup.rs | sh
# add to your shell profile:
export QtDir=~/Qt/6.12.0/gcc_64
alias amp-run='PATH=$QtDir/bin:$PATH LD_LIBRARY_PATH=$QtDir/lib cargo run -p amp-app'
```

Then run `amp-run` from `amp/`. Qt Bridge for Rust comes from crates.io, so there's nothing to install for it.

## From handshake to music playing

```mermaid
sequenceDiagram
  participant M as Maestro
  participant Svc as MaestroService
  participant St as SharedState
  participant C as SnapcastConnection
  participant Srv as snapserver
  participant Spk as sound card (cpal)

  M->>Svc: Handshake(host, port)
  Svc->>Svc: stop the current stream, speaker goes silent
  Svc->>C: connect(host, port)
  C->>Srv: TCP connect
  Srv-->>C: connected
  C-->>Svc: Ok
  Svc->>Svc: make it the current stream
  Svc->>St: save snapserver address
  Svc-->>M: success: true

  loop while connected
    Srv->>C: audio chunks + time sync
  end

  loop every sound card buffer
    Spk->>C: audio callback: pull_synced_f32
    C-->>Spk: chunk for the moment it reaches the speaker, as f32
  end
```

## Translations
All visible text uses `qsTr()`. The amp loads `i18n/qml_<lang>.qm` next to `main.qml` and follows `Qt.uiLanguage`.

To add a language, from `amp/crates/amp-ui`:
1. `lupdate qml ../../../shared/qml -ts qml/i18n/qml_<lang>.ts` (create `qml/i18n` first)
2. Translate the `.ts` file with Qt Linguist.
3. `lrelease qml/i18n/qml_<lang>.ts`
4. Commit the `.ts` and `.qm` files.

Use the tools from Qt 6 (`<Qt>/6.12.0/<compiler>/bin`). Other Qt installs on the PATH, like Anaconda's Qt 5, fail on `pragma ComponentBehavior`.

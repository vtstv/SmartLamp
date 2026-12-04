## SmartLamp Studio v3.5.3

### 🚀 What's New & Bug Fixes

- **💡 Brightness Presets & Partial Status Push Fix**:
  - Fixed an issue where clicking brightness quick-presets (`1%`, `25%`, `50%`, `75%`, `100%`) or adjusting sliders could flip the lamp state to `POWERED OFF` or trigger a false `OFFLINE` status.
  - Added explicit `HasPowerState` and `HasMode` tracking on `LampStatus` so partial/delta `0x08 Status` push frames (containing only brightness, color temp, or color DPs) preserve the active power and mode state.
  - Tracked `_lastUserCommandTime` across all brightness, color temperature, color palette, and scene controls.

- **🔌 Protocol & Socket Stability (`TuyaNet.Native`)**:
  - Prevented unsolicited `0x08 Status` push frames from hijacking `DpQuery`, `DpQueryNew`, and `ControlNew` command responses in `TuyaSession`.
  - Fixed `SetDpsAsync` JSON response handling so `Status`/JSON payloads starting with `{` are validated cleanly instead of being misread as binary error return codes.
  - Added automatic connection cleanup (`CleanupConnection`) in `TuyaSession.ReceiveLoopAsync` when the remote socket closes, eliminating zombie sockets and 4-second timeout hangs.
  - Aligned local operation timeouts (5s) to allow transparent retry/reconnect inside `SendReceiveCoreAsync`.

- **🛡️ Resilient UI Status Indicators**:
  - Added frozen status brushes, background failure dampening (`_consecutiveOfflineCount`), exception protection in `RefreshStatusAsync`, and re-entrancy guards in `OnWindowActivatedOrRestored`.
  - Extracted UI status handling into modular [`MainWindow.Status.cs`](src/Views/MainWindow.Status.cs), keeping all C# source files well under 500 lines.

- **🧪 Automated Testing**:
  - Expanded test suite to **128 passing unit tests**, covering delta DPS parsing, remote socket disconnect cleanup, and `DpQueryNew` push isolation.

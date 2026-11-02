# Capture the Neo+ control protocol

This hardware milestone requires the official Oraimo Sound Android app and the user's Neo+ earbuds. Windows pairing and screenshot curves alone do not reveal all control commands.

## Short capture procedure

1. On your Android phone, enable developer options and **Bluetooth HCI snoop log**. Names and export paths vary by manufacturer; use the phone's own instructions. Do not use an emulator as a substitute for a real Bluetooth link.
2. Connect the Neo+ to the phone and open Oraimo Sound. Disconnect its PC control connection while doing this.
3. Record the earbud model, firmware version and visible left/right/case battery values. Keep these with a timestamped action list.
4. Capture one action at a time, with a few seconds between actions: ANC → Off → Transparency; game off/on/off; Sound360 off/on/off; EQ presets; one custom EQ band change; one touch action change and its restoration. Only test the finder with buds out of your ears.
5. Note each action time and its previous/new state. Keep the capture short. Do not perform firmware updates or factory reset for this task.
6. Export the phone's Bluetooth snoop file through its supported method or developer bug report. Extract only the relevant `btsnoop_hci.log` when sharing; a full Android bug report can contain unrelated personal information.
7. In Audio Companion, import the short capture. Android HCI UART btsnoop (version 1, link 1002) is supported. ACL fragments and candidate RCSP streams are reassembled separately per connection, direction and RFCOMM stream.

The importer saves `capture-candidates.json` locally with direction, relative time, opcode, sequence, reply status and payload. Other file types receive a raw candidate scan, clearly labelled without transport/direction guarantees. Capture size is limited to 128 MB. Importing never enables a hardware write command automatically.

## What must be verified before a control is enabled

- The actual Neo+ service/channel and mutual authentication.
- Command and response framing, action/state mapping, successful acknowledgement, and readback.
- Settings changed by the official app reflected in PC state.
- Battery left/right ordering, missing-case semantics and any charging bits, tested independently by changing one physical condition at a time.
- Timeouts, reconnection and interrupted commands without changing unrelated settings.

The published related Neo reference verifies only limited battery/gesture behaviour on one firmware. Do not assume the Neo+ shares its full attribute layout. No raw arbitrary-write console is provided.

## Separate case investigation

The USB baseline comparison can identify newly enumerated interfaces. It cannot establish battery capacity, wear, lid or docking state unless the device explicitly reports those values. Health needs capacity/cycle/health telemetry with verified units and meaning; discharge timing alone is not a health measurement.

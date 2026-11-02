# Verified capability checklist

This is a hardware-validation release, not complete mobile-app parity.

| Capability | Current evidence / status |
|---|---|
| Windows playback outputs | Live discovery found Neo+ headphones, Realtek audio and OMEN virtual audio. |
| Neo+ Bluetooth identity and services | Windows PnP found SpaceBuds Neo+ and JL_SPP. Legacy Bluetooth enumeration was denied in the agent context; the app supports PnP fallback. |
| EQ, spatial matrix, profiles and bypass | Implemented; configuration/state/headroom regressions pass. Audible operation still needs installed APO and listening checks. |
| Screenshot presets | Seven bands implemented from the accepted approximate values. UI preset selection checked. |
| APO integration and restore | Temporary configuration fixtures verify preservation, backups, later edits and UTF-16 handling. Real system installation/listening check remains pending. |
| Native UI and theme | App opened; deep-violet/black sound editor, settings/device pages and diagnostics visually reviewed. |
| RCSP authentication algorithm | Matches both published captured Neo vectors. This does not establish Neo+ interoperability. |
| Live Neo+ RCSP | Direct local 0.1.2 probe succeeded: mutual authentication, target information and C1 attribute reads on the standard SPP service. JL_SPP reflected requests and is rejected. |
| ANC / off / transparency | Not yet verified; write controls disabled. |
| Onboard game mode / Sound360 | Not yet verified; write controls disabled. |
| Onboard EQ / touch remapping / finder | Not yet verified; write controls disabled. |
| Left/right/case battery | Live attribute bytes yielded provisional left/right readings of 60%/50%. Left/right mapping still needs physical/official-app comparison. Case byte zero remains ambiguous. |
| Windows-reported battery | Successfully read the Neo+ cached Windows Bluetooth battery property: 60% at 16:58 WAT on 2 November 2026. Aggregate device reading; not left/right/case or health. |
| Charging, docked buds and case lid | Not yet verified; no values inferred. |
| Battery health, capacity, cycles, voltage, temperature | No verified telemetry source. No synthetic health percentage. |
| USB charging-case interface | Controlled user unplug/replug comparison: same 10 USB identities and no new interface, with no discovery errors. USB telemetry was not detected in this tested configuration. |
| Android captures | HCI UART btsnoop reassembly tested with synthetic fragmented packets; official-app Neo+ capture pending. |
| Microphone use, sleep/wake, USB audio listening | Recovery handling implemented; end-to-end hardware scenarios pending. |
| Startup and tray | Implemented; optional startup is off by default. Registry startup change not enabled during QA. |

The app reports uninvestigated fields as **Not yet verified**, confirmed absent fields as **Not reported by device**, and previously obtained readings as **last known** when stale. Unverified interpretations remain labelled unverified after disconnection.

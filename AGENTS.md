# Repository instructions

## Start here

Read README.md, docs/HANDOFF.md, MILESTONES.md and docs/KNOWN-CAPABILITIES.md before continuing. This is a native C#/.NET 10 WPF application for Windows 11. Keep the clean black/deep-violet acrylic interface; do not replace it with Electron or a web shell.

## Product and hardware boundaries

- Initial hardware target: Oraimo SpaceBuds Neo+ (OTW-323P). Related SpaceBuds Neo implementations are references, not proof of Neo+ compatibility.
- Bluetooth, USB and jack outputs receive PC audio processing through Equalizer APO when installed and registered. A jack endpoint cannot identify passive headphones; preserve manually named profiles.
- Keep PC EQ/spatial processing separate from onboard EQ/Sound360. Never enable two effects silently.
- Enable hardware writes only after confirming the command, response/readback and physical effect on this model. ANC, game mode, Sound360, onboard EQ, touch remapping and finder are currently disabled and incomplete.
- Missing telemetry is unknown, not a measured zero. Preserve source, timestamp, stale state and unverified interpretations. USB attachment does not establish charging, docking or lid state. Battery percentage does not establish health.
- Preserve existing Equalizer APO configuration and restoration behaviour. Elevation is limited to backend integration/setup; normal processing/profile changes should not repeatedly require elevation.
- Firmware updates, reset, cloud/accounts and microphone processing are outside the current scope.

## Implementation and validation

- Core models, protocol, profiles and DSP live in src/AudioCompanion.Core. Native discovery, transports, UI and tray live in src/AudioCompanion.Windows. Keep transport separate from device command semantics.
- Run `./scripts/build.ps1` from Windows PowerShell to restore, build with warnings as errors, execute regressions and publish. Serial MSBuild (`-m:1 -nr:false`) is intentional for this environment.
- Current runnable deliverable: outputs/AudioCompanion-win-x64-0.2.0/AudioCompanion.exe. Keep all companion DLL/JSON/license files beside it. This is framework-dependent and needs .NET 10 Desktop Runtime x64.
- Verify the local delivery with `node scripts/verify-package.mjs --folder-only`. The check compares the app binaries against the Release build and the delivered docs against source docs. `./scripts/package.ps1` optionally creates ZIP archives and verifies their contents.
- Use meaningful core regressions for protocol, persistence, diagnostics and DSP changes. Native UI inspection and physical/listening tests are separate evidence; passing unit checks does not prove hardware parity or audible APO operation.
- Do not freeze playback/UI on timeouts, disconnects, reconnects or sleep/wake. Avoid speculative device writes during discovery.

## Progress, data and Git

- Update MILESTONES.md after every milestone, including evidence and what remains. Update docs/HANDOFF.md and docs/VERIFICATION.md when acceptance changes. Historical entries are historical, not current acceptance.
- Keep one current runnable release in outputs. Remove obsolete release copies only after the replacement is verified. Do not delete settings/captures or other user data as part of release cleanup.
- work/, outputs/, bin/, obj/, GATES.md and .unlazy/ are local/generated and ignored. Never commit raw device logs, Bluetooth addresses, captures, credentials or app settings. Keep third-party attribution and licenses.
- The existing private remote is https://github.com/Zerospectra/Sound-companion. Use normal commits/pushes; no force-push. The user published successfully from their own Windows session. Agent access to Windows Git Credential Manager previously failed; do not use a different connected GitHub account to bypass that limitation.
- The executable is local/generated, not tracked on GitHub. A clone builds it with scripts/build.ps1. Do not claim a local commit was pushed without successful push evidence.

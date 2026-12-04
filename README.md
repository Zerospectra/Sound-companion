# Sound Companion

An unofficial, open-source Windows 11 companion app for **Oraimo SpaceBuds Neo+** earbuds (Jieli-based), built with C#/.NET 10 and WPF. System-wide EQ via Equalizer APO, saved profiles, PC spatial widening, battery readout and Bluetooth diagnostics. Everything stays local: no account, no telemetry.

> **Not affiliated with Oraimo or Jieli.** Trademarks belong to their owners. Use at your own risk.

<!-- TODO: add a screenshot or GIF of the app here -->

## Status

**Hardware-validation build (v0.2.0).** The desktop app, profiles, DSP generator, Equalizer APO integration and capture tools work. Earbud setting *writes* are disabled until each command is verified on real hardware. See [docs/KNOWN-CAPABILITIES.md](docs/KNOWN-CAPABILITIES.md) for what is verified and what isn't.

## Contributing

Help is most useful in these areas:

- **Protocol captures.** If you own a Neo+ or another Jieli-based Oraimo model, follow [docs/CAPTURE-GUIDE.md](docs/CAPTURE-GUIDE.md) to record official-app traffic so commands can be verified.
- **Other models.** Support for more Oraimo or Jieli earbuds.
- **Testing.** Report how EQ and battery readings behave on your setup.

Open an issue before large changes.

## Run

Download the latest build from the Releases page, or build from source (below). The app needs the **.NET 10 Desktop Runtime x64**. See [docs/SETUP.md](docs/SETUP.md) for Equalizer APO installation and listening checks.

## Continue development

Read [AGENTS.md](AGENTS.md) and [docs/HANDOFF.md](docs/HANDOFF.md). Claude also has a root `CLAUDE.md` entry point. [MILESTONES.md](MILESTONES.md) records completed milestones and remaining acceptance; [docs/KNOWN-CAPABILITIES.md](docs/KNOWN-CAPABILITIES.md) distinguishes verified features from incomplete hardware controls.

## Build and verify

Install the .NET 10 SDK, then run in PowerShell:

```powershell
./scripts/build.ps1
node scripts/verify-package.mjs --folder-only
```

The build uses Windows Desktop reference assemblies; there are no third-party NuGet dependencies in the app. `scripts/build.ps1` restores, builds with warnings treated as errors, runs the regression executable and publishes a framework-dependent Windows package. It does not install Equalizer APO or change the system audio driver configuration.

## Structure

- `src/AudioCompanion.Core`: profile storage, EQ generation, APO configuration management, diagnostic states, RCSP framing/authentication, Android btsnoop inspection.
- `src/AudioCompanion.Windows`: WPF app, Windows endpoint/PnP/Bluetooth discovery, read-only RFCOMM probe, setup helper, tray/startup controls.
- `tests/AudioCompanion.Tests`: dependency-free regression executable; includes two published real-capture authentication vectors and synthetic corruption/fragmentation fixtures.
- `MILESTONES.md`: current work, evidence and remaining hardware tasks.

## Important behaviour

System EQ uses Equalizer APO's post-mix processing per endpoint GUID. The app appends one marked include, creates a timestamped backup, and writes only its own configuration. Restoration removes its block while preserving later edits. A narrowly scoped elevated helper grants the current Windows account modification rights on the app-owned APO subfolder, so slider changes do not repeatedly request elevation.

The PC spatial effect is stereo widening with crossfeed. It is independent of onboard Sound360 and is not an HRTF renderer, surround decoder or head-tracking implementation. PC and onboard EQ are separate. Preset curves are approximations from the provided screenshots.

Battery percentage does not establish health or case state. Unverified mappings stay labelled unverified when stale; previously measured values are retained as last known if an update is unavailable. Charging-only USB does not provide telemetry by itself.

## Hardware status

Windows discovery found the SpaceBuds Neo+, its serial services, and Realtek output. Windows' cached Bluetooth battery property yielded 60% during validation. The direct local probe on the standard SPP service completed mutual authentication and returned target information, an attribute table and provisional earbud battery values of 60%/50%. The vendor JL_SPP endpoint echoed requests; reflection is now explicitly rejected. Full settings control remains unverified. A controlled unplug/replug test found no new USB data interface. See `docs/KNOWN-CAPABILITIES.md` and `docs/CAPTURE-GUIDE.md`.

Authentication constants and algorithm were ported from the Apache-2.0 `Desmond123-arch/spacebuds-ctl` project, which credits Jieli's published implementation. See `THIRD-PARTY-NOTICES.md`. This app is not affiliated with Oraimo or Jieli.

## License

Apache License 2.0. See [LICENSE](LICENSE) and [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).

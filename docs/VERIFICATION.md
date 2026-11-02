# Verification record - Sound Companion 0.2.0

## Automated evidence

- Release build: zero warnings, zero errors.
- Regression executable: 26 checks passed, covering profile storage, DSP/headroom, APO preservation/restoration, protocol framing, capture parsing, stale values and authentication reflection rejection.
- App/source archives were decompressed and compared against current files during delivery. Obsolete/duplicate archives are removed at the handoff checkpoint; `node scripts/verify-package.mjs --folder-only` verifies the retained release against current Release binaries and source documentation. `scripts/package.ps1` can recreate archives later.
- Machine-specific gate evidence and raw device logs are excluded from source delivery and Git.

## Native interface evidence

The 0.2.0 WPF window was opened and inspected on Windows 11. The home screen uses native desktop acrylic with translucent violet/black panels, an icon rail, a battery card and six settings rows. Home, Equalizer, Device controls, Diagnostics and System navigation were checked. Flat reset all seven gains to zero and updated headroom. The selected page is exposed through Windows accessibility. System reports the missing Equalizer APO backend; unsupported hardware controls remain disabled. The window exits through Ctrl+Q. Desktop acrylic falls back to an opaque background when unavailable or high contrast is active.

## Actual device observations

- Windows discovered the Oraimo SpaceBuds Neo+ and serial services.
- Windows cached aggregate battery returned 60% at 16:58 WAT on 2 November 2026; a later UI check returned 40%. These are cached values, not health or separate bud/case measurements.
- Controlled USB case test: the same 10 USB identities unplugged and connected, with no added/removed interface or discovery error. No USB data interface was detected in that setup.
- The direct local 0.1.2 probe completed mutual authentication and target/C1 reads on standard SPP. The provisional battery bytes were 60/50/0. Case zero remains ambiguous. Vendor JL_SPP reflected requests; reflected authentication/commands are rejected.
- Agent-context Bluetooth remains denied (10013). Running the app directly from Windows previously succeeded.

## Outstanding acceptance

- Official-app captures and verified read/write/readback for ANC, game mode, Sound360, onboard EQ, gestures and finder.
- Independent battery mapping and charging/docking/lid/health telemetry if exposed.
- Equalizer APO installation/registration and audible EQ/bypass across browser/music/game and Bluetooth/jack/USB outputs; microphone and sleep/wake behaviour.

## Repository publication

The user successfully ran the publishing script under Windows GitHub account Zerospectra. The private repository is https://github.com/Zerospectra/Sound-companion; the publication milestone commit is f8c4283. Later local changes require their own successful push.

Acceptance ledger: 4 met, 2 pending, 0 abandoned. Hardware and listening acceptance remain open. No unverified hardware setting writes are enabled.

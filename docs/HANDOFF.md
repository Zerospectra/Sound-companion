# Continuation checkpoint - 2 November 2026

## Where to continue

Local project: `C:\Users\deshi\Documents\Sound companion`.
Private source repository: https://github.com/Zerospectra/Sound-companion (main).
The user successfully published the initial source and milestone commit `f8c4283` from their normal Windows PowerShell. The original Codex-generated directory is empty; use this relocated checkout.

Run `outputs/AudioCompanion-win-x64-0.2.0/AudioCompanion.exe`. Keep its DLLs/JSON files and notices together. The laptop has the required .NET 10 Desktop Runtime x64. Build outputs are ignored by Git; another checkout needs `./scripts/build.ps1`.

## Working software

- Native WPF, black/deep violet Windows 11 acrylic; compact icon rail, device/battery Home card and settings rows. Opaque fallback when acrylic is unavailable. All five pages, preset reset, Back to home and Ctrl+Q were checked. X normally keeps the tray app running.
- Seven-band screenshot-derived presets, endpoint/manual jack profiles, persistent custom presets, bypass, stereo widening/crossfeed and conservative headroom.
- Equalizer APO configuration generation, app-owned include integration, backup and restoration; no backend was found in the default location during validation. Generated configuration is not proof of audible processing.
- Windows audio/PnP/Bluetooth discovery, cached Windows battery, bounded read-only RCSP probe, USB baseline comparison and Android btsnoop inspection.
- 26 core regressions passed and Release built without warnings. Core acceptance ledger: four met, two pending (actual hardware controls and audible APO operation).

## Real hardware evidence

The user has Oraimo SpaceBuds Neo+ OTW-323P, paired with this Windows 11 laptop, and jack-connected headphones available for testing. Request physical state changes when needed; do not assume the pairing/USB state has remained unchanged.

- Controlled unplug/replug with the user's reported data cable produced the same 10 USB identities, no added/removed interface and no discovery errors. No USB data interface was detected in that setup. Charging/docking/lid/health telemetry remains unverified.
- Windows cached aggregate battery was 60% at 16:58 WAT; a later query was 40%. A query timestamp is not the device's original report time.
- A direct local 0.1.2 probe at 17:05 WAT authenticated successfully through the standard serial service `00001101-0000-1000-8000-00805f9b34fb`. Read-only target info (03) and advanced attributes (C1) succeeded. The vendor JL_SPP service reflected requests; authentication now rejects reflected challenges/commands.
- C1 attribute 0 returned bytes 60/50/0. The app labels provisional left/right interpretations unverified and stale when disconnected. Case zero is ambiguous; Home displays a dash. Charging and docked states are not inferred.
- Other returned attributes included gesture bytes, work-mode byte 01, ANC cycle mask 00000007 and product bytes 05D600000000. Their meanings/physical effects are not yet independently verified. Firmware is not decoded in the app.
- The agent execution environment returned Bluetooth socket error 10013, while the user launching the app directly completed the probe. Do not regress the working standard-SPP selection because an agent probe is denied.

Local evidence (ignored/private): `%LOCALAPPDATA%\AudioCompanion\last-probe.json`, telemetry.json, discovery.json and settings.json. `work/` contains controlled USB snapshots, reference sources, downloaded SDK/disassembly notes and PNG conversions of the original preset photos. QA data is in `work/qa-data`; do not confuse it with production app data. `AUDIO_COMPANION_DATA` can override the data directory. Raw logs may contain device identifiers; keep them local.

## Next milestones

1. Obtain an Android HCI snoop capture of the official Oraimo app changing one setting at a time, following CAPTURE-GUIDE.md. No official-app capture has been collected yet. Compare commands, responses and actual bud behaviour.
2. Confirm model-specific telemetry mappings and hardware controls individually: ANC/off/transparency, game mode, Sound360, onboard EQ, touch remapping and nearby sound finder. Keep `OraimoAdapter.SetAsync` disabled until each capability is verified. Do not send speculative settings writes.
3. Add capability-specific controls/readback and meaningful captured protocol fixtures once evidence exists. Preserve unknown vs unavailable vs unsupported and stale/provisional semantics.
4. Install/configure Equalizer APO with the user's Windows session as needed. Validate audible EQ/bypass in browser, music and game on Bluetooth/jack/USB outputs actually available, then check microphone use and sleep/wake. No audible validation has been completed.
5. Rebuild, verify, retain only the current runnable release and update MILESTONES.md, capability checklist and verification evidence.

Reference investigation: https://github.com/Desmond123-arch/spacebuds-ctl (related Neo, Apache-2.0); https://github.com/Jieli-Tech/Android-JL_Bluetooth and https://doc.zh-jieli.com/Apps/Android/jielihome/zh-cn/master/ (official SDK/docs). SDK notes in work suggest public GetSysInfo opcode 07 can read EQ/ANC attributes with a selective mask; this is research, not an implemented or Neo+-verified path. Avoid all-ones masks or undocumented writes. Recheck the exact SDK request/response contract before extending the read allowlist.

## Delivery and publication

The source repo was published successfully. This handoff update should be committed and pushed using the same origin. Agent credential access previously failed; if a normal push fails, leave a clean local commit and give the user the exact push command. Do not claim GitHub is current without push evidence.

Use `node scripts/verify-package.mjs --folder-only` for the single local release, and `./scripts/package.ps1` if ZIP delivery is needed later. Settings remain in LocalAppData; cleanup of old release folders must not remove them. Firmware updates, factory reset, accounts/cloud, microphone processing and public distribution remain deferred.

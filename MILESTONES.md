# Audio Companion — implementation milestones

Target: Windows 11; Oraimo SpaceBuds Neo+ (OTW-323P), plus the user's jack-connected headphones.

Current checkpoint (2 November 2026): version 0.2.0, native violet/black acrylic interface, 26 passing regressions. Private GitHub publication succeeded under Zerospectra. Read docs/HANDOFF.md and AGENTS.md for continuation; earlier entries below describe historical releases. Hardware-control verification and audible APO acceptance remain open.

Design amendment: purple and black, specifically deep violet; violet panels, dark backgrounds and lighter violet control highlights replace the original green theme.

## Milestone 1 — audio and protocol foundation (software checks passed)

Implemented: solution and project structure; seven-band presets; endpoint profiles; atomic settings persistence and invalid-file recovery; APO configuration generation, bypass and non-destructive include integration; stereo spatial matrix and conservative headroom; RCSP framing, attribute parsing and authentication port; native Windows audio/Bluetooth/USB discovery; read-only candidate Neo+ probe; explicit telemetry availability and timestamps.

Verification: Release build succeeded with zero warnings and errors. All 18 core regression checks passed, including the two captured authentication vectors, fragmented/corrupt protocol frames, conservative stereo headroom and preservation/restoration of existing APO configurations. No device settings have been written.

## Milestone 2 — desktop interface (implemented; native review passed)

Implemented: sound editor, profile/preset actions, spatial control, device controls/capture investigation, diagnostics, USB baseline comparison, backend setup, tray and startup controls. Native window opened successfully and the deep-violet/black theme was visually inspected. Selecting HavyBass updated the seven sliders and showed -11 dB headroom. Device and setup pages expose verification/backend requirements. Diagnostic fields contain no invented values. Additional fixes keep provisional interpretations explicitly unverified even when stale.

## Milestone 3 — live validation (remaining)

Discovery confirmed the connected playback endpoint `Headphones (oraimo SpaceBuds Neo+)`, the Realtek audio output, the Neo+ Bluetooth identity and a `JL_SPP` service. Native Bluetooth enumeration returned access denied in the execution environment; Windows PnP discovery succeeded. The read-only RFCOMM probe was denied socket access (10013), before exchanging bytes. This is an access limitation, not proof of a protocol mismatch. Actual controls still require a locally run probe and official-app command captures. USB comparison is recorded below. EQ listening checks require an installed and configured APO backend.

### Controlled USB result — 2 November 2026, 16:56 WAT

The user unplugged the case, the app recorded the USB baseline, then the user reconnected it with the reported data-capable cable. Both snapshots contained the same 10 USB device identities, with no added or removed device and no discovery errors. **No USB data interface was detected in the tested configuration.** Charging/docked/lid/health telemetry cannot currently be obtained from this connection. This does not establish how every cable or case mode behaves. Evidence: `USB-CASE-CHECK.json`.

### Diagnostics usability correction

The user's local app directory had discovery/settings files but no `last-probe.json`, so no completed probe was recorded. The old panel showed generic telemetry requirements without the read-attempt status. Version 0.1.1 adds the exact probe state/error to the Diagnostics page, a prominent Read device now button, persistent prior-attempt status and a separate cached Windows battery query where available. Unknown capability remains distinct from confirmed unsupported telemetry.

### Windows battery result — 2 November 2026, 16:58 WAT

The Neo+'s Windows Bluetooth battery cache returned **60%** from its Hands-Free AG device node. The updated app displays this independently of the RCSP probe and labels the data source. This is an aggregate cached device reading, not individual bud/case charge or health. The app now resolves the advertised JL_SPP service via Windows SDP, instead of hard-coding the related Neo's candidate channel. The source builds without warnings and all 24 regression checks pass.

## Milestone 4 — delivery (software package verified; hardware acceptance remains open)

### Direct Neo+ protocol milestone — 2 November 2026, 17:05 WAT

The user ran 0.1.2 directly from Windows. Mutual authentication and target-info/C1 reads succeeded through the standard serial service. The Neo+ returned provisional earbud battery bytes 60/50, a zero case byte, gesture settings, work-mode byte and ANC cycle-mask attributes. The vendor JL_SPP endpoint had reflected every request; authentication now rejects reflected challenges and reflected commands. All 26 regression checks pass. Full companion writes remain disabled while protocol attribute meanings and physical effects are verified.

### Repository relocation and publication (requested; in progress)

Move the working project to Documents\Sound companion; initialize main; commit source/docs; create a private Sound-companion repository under the machine's authenticated GitHub account and push. Build artifacts, diagnostic logs, packet captures and machine-specific gate evidence are excluded. Windows denied agent access to Git Credential Manager; a local-account publishing handoff is being prepared instead of using the separate connected GitHub account.

Published `AudioCompanion-win-x64-0.1.1/AudioCompanion.exe` with setup/capture guides, capability checklist and third-party license notices. Created the runnable ZIP and source ZIP. Package verification opens both ZIP central directories, decompresses their entries, and compares all delivered application files and source files against the current local artifacts. Release builds without warnings. All 24 regression checks pass.

Recorded acceptance: **3 met, 3 pending, 0 abandoned**. Met: Release build, automated regressions, runnable/source delivery. Pending: final native interaction checks for 0.1.1 after the user stopped desktop automation, actual Neo+ companion commands/readback, and audible APO validation across applications/outputs. The user has been given the updated executable and asked to use Read device now; its status will determine the next protocol step.

This is a usable software preview with a verified Windows battery reader; it is not yet a complete Oraimo mobile-app replacement. Full hardware-control parity remains open, and Equalizer APO still needs installation/configuration for audible system-wide EQ.

## Current limitations

- Hardware control writes remain disabled pending Neo+ verification.
- USB charging does not establish diagnostic support; battery health remains unverified.
- Equalizer APO has not been detected in the default installation location.

This file is updated after each milestone and significant validation finding.

## Milestone 5 - glass interface and project relocation (implemented)

Moved all project contents into C:\Users\deshi\Documents\Sound companion. The original generated directory remains empty because the chat holds its directory handle.

Version 0.2.0 replaces the dense shell with a clean Galaxy Buds Client-inspired layout: native Windows 11 desktop acrylic, deep-violet/black translucent panels, compact icon navigation, a device/battery card and simple settings rows. The earbud illustrations are original vector shapes; no Galaxy Buds Client image assets were copied. EQ, profiles, backend setup, capture tools and diagnostics remain accessible. Unverified and stale battery values remain labelled; an ambiguous zero case byte is not presented as a measured case level on Home.

Native inspection confirmed Home, Equalizer, Device controls, Diagnostics and System navigation and Back to home. Flat reset all seven gains and updated headroom. Fixed selected-page accessibility and added dark scrollbars. Ctrl+Q closed the application. Release and archive checks are recorded in docs/VERIFICATION.md. Hardware parity and audible APO validation remain pending.

Repository publication: the local source is prepared for Git; generated packages, raw captures, machine identifiers in logs and gate evidence are ignored. scripts/publish-github.ps1 creates a private Sound-companion repository under the account returned by the normal Windows Git credential helper, then pushes without force. Agent access to that credential helper was denied; publication requires that script in the user's normal Windows session.

### Local Git repository prepared
Initialized main in Documents\Sound companion and staged 41 source, documentation and script files. Generated artifacts and diagnostic/capture data are excluded. GitHub creation and push are still pending the Windows credential-session handoff.

### GitHub publication complete
Private repository: https://github.com/Zerospectra/Sound-companion
Published under the GitHub account returned by the machine's Git credential helper.

## Milestone 6 - continuation handoff and current executable (2 November 2026)

Added root AGENTS.md and CLAUDE.md plus docs/HANDOFF.md, and updated README and verification notes. The handoff records the actual standard-SPP success, provisional battery/USB evidence, disabled controls, pending official-app captures and audible APO validation, build commands, data locations and Git credential limitation. GitHub publication under Zerospectra is confirmed by the user's successful script and local origin/main state.

Rebuilt Release with zero warnings/errors; all 26 regressions passed. Refreshed the local 0.2.0 delivery from the new publish and verified EXE/DLL/JSON hashes against it. Added folder-only delivery verification, including equality with current Release binaries/source docs and rejection of extra release folders. Source packaging now includes both agent entry points and the handoff guide.

Removed 0.1.1 and 0.1.2 delivery folders, duplicate app/source ZIPs and stale acceptance notes. After the user closed the remaining process, the original unversioned release was removed too. Only the current 0.2.0 delivery remains. Retained working app: outputs/AudioCompanion-win-x64-0.2.0/AudioCompanion.exe. All build outputs remain local/ignored by Git; user settings and captures were preserved.

Hardware-control parity, interpretable case/charging/health telemetry and audible APO/microphone/sleep-wake acceptance remain open. The app is a software preview suitable for continuation, not a complete mobile-app replacement.

Handoff completion: only the 0.2.0 release folder remains; folder-only verification passed against fresh Release binaries. The handoff was committed locally (7d8af8c). The subsequent agent push failed because Windows blocked Git Credential Manager; a normal Windows-session git push is still required for this update.

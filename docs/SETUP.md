# Audio Companion setup

## Launch the app

1. Keep the extracted `AudioCompanion-win-x64-0.2.0` folder intact.
2. Double-click `AudioCompanion.exe`. It runs as a normal user.
3. If Windows reports a missing framework, install the **.NET 10 Desktop Runtime, Windows x64** from https://dotnet.microsoft.com/en-us/download/dotnet/10.0. The development laptop already has it.
4. Choose a playback output. Realtek's output may represent the laptop's speakers and jack headphones under the same identity. Use **New headphone profile** to name each wired headset's tuning.

The app saves settings to `%LOCALAPPDATA%\AudioCompanion`. Development/QA can override this using `AUDIO_COMPANION_DATA`. Closing the window keeps it in the tray by default; use the tray's Exit command or Ctrl+Q to quit completely.

## Enable system-wide processing

1. Download Equalizer APO **1.4.2 or newer** from its official project: https://sourceforge.net/projects/equalizerapo/. Version 1.4.2 specifically fixes GraphicEQ processing for Bluetooth on Windows 11.
2. Run its installer and accept the Windows administrator prompt yourself.
3. In Equalizer APO **Device Selector**, select the Neo+ headphone playback output and the Realtek output used for the jack. Select any USB audio output you also want to process. Leave microphone/capture devices alone for this build.
4. Complete its installation test. Restart the audio service or computer if the installer requests it; restarting audio interrupts playback.
5. In Audio Companion → Setup & settings, confirm the config folder, normally `C:\Program Files\EqualizerAPO\config`.
6. Click **Connect audio backend** and approve the app's administrator prompt. The helper backs up `config.txt`, appends a marked include, and grants your Windows account access only to the `audio-companion` subfolder. It does not replace the original audio driver.
7. Select a preset and click **Apply to PC audio**. Later slider changes update after a short delay while the backend is linked.

The status **linked** proves configuration integration, not an audible effect. Existing EQ/effects elsewhere in the APO configuration can add gain beyond this app's own headroom calculation.

## Listening verification

At a comfortable listening level, play familiar audio. Apply HavyBass or another obvious curve; toggle **Bypass all PC effects** and check for a repeatable difference. Bypass affects Audio Companion's own processing only. Repeat in a browser, music player and game, on Bluetooth and jack outputs.

If there is no difference, confirm the application is using the selected output, ensure audio enhancements are enabled, and rerun Device Selector's installation test. Exclusive/ASIO/raw/offloaded paths may bypass processing. Using a Bluetooth microphone may change audio routing or quality; refresh outputs afterward. PC spatial processing applies only to stereo-to-stereo paths.

Use **Restore previous configuration** to remove the app's marked include. The helper preserves existing configuration and edits made since integration. Timestamped backups and the inactive app-owned folder remain for recovery.

## Read the Neo+

Pair the **SpaceBuds Neo+ (OTW-323P)**, disconnect it from the phone, and open Device controls. Select the paired device and click **Read device diagnostics**, or use **Read device now** in Diagnostics. The probe resolves the standard Bluetooth serial service, which successfully returned RCSP data from the tested Neo+. The vendor JL_SPP service echoed requests and is not used for this probe. It sends only authentication plus read commands 0x03 and 0xC1. It does not send settings, firmware or reset commands. The exact status/error appears on both pages and is saved to `last-probe.json`.

The app also queries Windows' cached Bluetooth battery property independently of the companion protocol. This produced **60%** on the user's Neo+ during validation. The displayed timestamp is the time of the Windows query, not a guaranteed fresh report from the earbuds. It does not establish separate left/right/case charge, charging state or health.

If Bluetooth access is denied, run the app directly from Windows rather than an agent terminal. If authentication times out or mismatches, stop probing and follow CAPTURE-GUIDE.md. A failed probe does not establish that the device lacks these features.

Any battery bytes decoded using the related Neo's layout remain explicitly unverified until compared with the official app. Case zero values are ambiguous; charging/docking/lid/health are not inferred from them.

## USB charging-case investigation

1. Unplug the case. In Diagnostics, save the unplugged USB baseline.
2. Connect the case with a known data-capable cable and compare USB devices.
3. Repeat with the lid open/closed and each bud in/out. Record observations without assuming that a disconnected bud is docked.

No new data interface means USB diagnostics were not detected with that cable and state. It does not prove the cable is data-capable or that every case mode is charge-only. If a new interface appears, identify it before interpreting telemetry. Generic USB descriptors are not battery-health readings. Bluetooth readings may still work independently.

## Local records

Use **Open app data** to inspect settings, last probe, device discovery, telemetry cache, USB comparison and imported capture candidates. **Export diagnostics** writes only to a location you choose and does not upload anything. These records can include Bluetooth addresses, USB identifiers and protocol bytes.

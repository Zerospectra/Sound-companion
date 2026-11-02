# Third-party notices

## spacebuds-ctl

The Jieli authentication tables and algorithm port in `JieliAuth.cs`, protocol reference, and two captured authentication test vectors derive from:

- Author: Desmond Opoku Mends / Desmond123-arch
- Project: https://github.com/Desmond123-arch/spacebuds-ctl
- License: Apache License 2.0 (included in `docs/licenses/spacebuds-ctl-APACHE-2.0.txt`).
- Original authentication implementation credited by that project: Jieli-Tech/WeChat-Mini-Program-OTA, `jl_auth_2.0.0.js`.

Changes: authentication algorithm ported from Python to C#; stricter host challenge-response verification; stream framing, timeouts, bounded parsing, diagnostic availability and app integration written for this project. Hardware-specific semantics are not asserted beyond the recorded evidence.

## Equalizer APO

Equalizer APO is a separately installed system-audio component, not bundled or modified here. Official project: https://sourceforge.net/projects/equalizerapo/. Its own distribution and license apply. Audio Companion generates text configuration consumed by that component.

## .NET / WPF / Windows Forms

This package is framework-dependent and uses the installed Microsoft .NET 10 Desktop Runtime. Runtime source, license and third-party notices: https://github.com/dotnet/runtime and https://github.com/dotnet/wpf. The app does not bundle a private runtime.

Oraimo names identify compatible hardware. This independent app is not affiliated with Oraimo or Jieli. No manufacturer icons, app artwork or firmware binaries are distributed.

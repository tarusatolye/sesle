<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/readme/afis-koyu.svg">
  <source media="(prefers-color-scheme: light)" srcset="docs/readme/afis-acik.svg">
  <img alt="Sesle — Windows" src="docs/readme/afis-koyu.svg" width="100%">
</picture>

<p align="center">
  <a href="LICENSE"><img alt="Lisans: MIT" src="https://img.shields.io/badge/lisans-MIT-c8b89a?style=flat-square&labelColor=0c0b0a"></a>
  <img alt="Platform: Windows" src="https://img.shields.io/badge/platform-Windows-c8b89a?style=flat-square&labelColor=0c0b0a">
  <a href="https://github.com/tarusatolye/sesle/releases/latest"><img alt="Son sürüm" src="https://img.shields.io/github/v/release/tarusatolye/sesle?style=flat-square&color=c8b89a&labelColor=0c0b0a&label=s%C3%BCr%C3%BCm"></a>
</p>

<p align="center"><a href="README.md">Türkçe</a> · <b>English</b></p>

**Sesle** is a lightweight native C# / WPF Windows 10/11 desktop utility for managing **master volume**, **per-app WASAPI audio mixing**, **output device switching**, and a **10-band Equalizer APO** directly from the system tray.

### ◢ Screenshots

| Tarus Style | Windows Style |
|---|---|
| ![Sesle Tarus Style](docs/screenshots/sesle-flyout-en.png) | ![Sesle Windows Style](docs/screenshots/sesle-windows-en.png) |

![Sesle 10-Band Equalizer](docs/screenshots/sesle-eq-en.png)

### ◢ What it does

- **Master Volume & Per-App Mixer (WASAPI)**: Adjust system master volume and individual running application volumes/mutes in real time.
- **One-Click Output Device Switching**: Switch between speakers, headphones, and monitor audio outputs from the tray flyout or via global hotkey.
- **10-Band Equalizer (`31 Hz – 16 kHz`)**: Real-time 10-band EQ powered by Equalizer APO with customizable presets.
- **App Rules (Auto EQ)**: Automatically switch EQ presets or apply a custom 10-band EQ curve when a specific app or game comes into focus.
- **Dual Flyout Styles (Tarus / Windows)**: Pick the signature Tarus card layout or a native Windows-style flyout, and toggle visible sections from the filter menu.
- **Global Hotkeys & OSD**: Keyboard shortcuts for volume, mute, EQ preset cycling, and output device switching with a compact desktop OSD.
- **Portable Mode (`portable.flag`)**: When `portable.flag` exists next to `Sesle.exe`, settings are stored in a local `data` folder instead of `%APPDATA%`.
- **Bilingual & Themed**: 9 Tarus themes (including Windows System), custom accent colors, and instant **Turkish / English** switching.
- **Local connection**: while the app is open, other programs on the same computer can also read and change the volume: [details (Turkish)](docs/yerel-baglanti.md).

### ◢ Install

[**Download the latest release →**](https://github.com/tarusatolye/sesle/releases/latest)

- **Windows 10/11:** download `Sesle.exe` and run it. If SmartScreen warns about an unsigned build, choose *More info → Run anyway*.

### ◢ Build from source

```powershell
powershell -ExecutionPolicy Bypass -File .\native\build.ps1
.\native\dist\Sesle.exe --probe
.\native\dist\Sesle.exe --self-test
```

### ◢ License

- Terms & Disclaimer (TR): [KULLANIM-SOZLESMESI.md](KULLANIM-SOZLESMESI.md)
- Open-source license: [LICENSE](LICENSE)

<p align="center"><sub><a href="https://tarus.tr">tarus.tr</a> · <a href="mailto:bilgi@tarus.tr">bilgi@tarus.tr</a> · PAFTA 12 · MİKSER · ÇARŞAMBA, SAMSUN</sub></p>

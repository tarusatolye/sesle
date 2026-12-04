# Sesle

[🇹🇷 Türkçe](README.md) | 🇬🇧 **English**

[![Version](https://img.shields.io/badge/version-0.2.0-2c7be5?style=flat-square)](https://github.com/tarusatolye/sesle/releases/tag/0.2.0)
[![Platform](https://img.shields.io/badge/platform-Windows%2010%2F11-0f172a?style=flat-square)](#)
[![License](https://img.shields.io/badge/license-MIT-16a34a?style=flat-square)](LICENSE)

**Sesle** is a lightweight native C# / WPF Windows 10/11 desktop utility for managing **master volume**, **per-app WASAPI audio mixing**, **output device switching**, and a **10-band Equalizer APO** directly from the system tray.

## Screenshots

| Tarus Style | Windows Style |
|---|---|
| ![Sesle Tarus Style](docs/screenshots/sesle-flyout-en.png) | ![Sesle Windows Style](docs/screenshots/sesle-windows-en.png) |

![Sesle 10-Band Equalizer](docs/screenshots/sesle-eq-en.png)

## Key Features

- **Master Volume & Per-App Mixer (WASAPI)**: Adjust system master volume and individual running application volumes/mutes in real time.
- **One-Click Output Device Switching**: Switch between speakers, headphones, and monitor audio outputs from the tray flyout or via global hotkey.
- **10-Band Equalizer (`31 Hz – 16 kHz`)**: Real-time 10-band EQ powered by Equalizer APO with customizable presets.
- **App Rules (Auto EQ)**: Automatically switch EQ presets or apply a custom 10-band EQ curve when a specific app or game comes into focus.
- **Dual Flyout Styles (Tarus / Windows)**: Pick the signature Tarus card layout or a native Windows-style flyout, and toggle visible sections from the filter menu.
- **Global Hotkeys & OSD**: Keyboard shortcuts for volume, mute, EQ preset cycling, and output device switching with a compact desktop OSD.
- **Portable Mode (`portable.flag`)**: When `portable.flag` exists next to `Sesle.exe`, settings are stored in a local `data` folder instead of `%APPDATA%`.
- **Bilingual & Themed**: 9 Tarus themes (including Windows System), custom accent colors, and instant **Turkish / English** switching.

## Build & Verify

```powershell
powershell -ExecutionPolicy Bypass -File .\native\build.ps1
.\native\dist\Sesle.exe --probe
.\native\dist\Sesle.exe --self-test
```

## macOS

The Tauri build runs on macOS 11+: master volume plus output device listing and switching (CoreAudio). macOS has no per-app volume or system-wide EQ API, so those sections stay empty/disabled there.

```bash
npm install
npm run tauri build -- --bundles app
src-tauri/target/release/bundle/macos/Sesle.app/Contents/MacOS/sesle --probe
```

## User Agreement & License

- Terms & Disclaimer (TR): [KULLANIM-SOZLESMESI.md](KULLANIM-SOZLESMESI.md)
- Open-source license: [LICENSE](LICENSE)

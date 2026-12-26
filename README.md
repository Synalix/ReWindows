<p align="center">
  <img src="Assets/banner.png" alt="ReWindows" width="100%" />
</p>

<p align="center">
  <b>Take your Windows install back.</b><br/>
  A fast, portable tweak and debloat tool built with <a href="https://avaloniaui.net/">Avalonia</a> and <a href="https://github.com/kikipoulet/SukiUI">SukiUI</a>. 82 tweaks, 37 removable apps, a restore point before every change, and individual or bulk revert actions. No telemetry, no installer, no nonsense.
</p>

<p align="center">
  <a href="../../releases/latest"><b>Download the latest release</b></a>
</p>

<p align="center">
  <img src="https://img.shields.io/badge/platform-Windows-blue" alt="Platform: Windows" />
  <a href="../../releases/latest"><img src="https://img.shields.io/github/v/release/Synalix/ReWindows?color=purple" alt="Latest release" /></a>
  <img src="https://img.shields.io/github/downloads/Synalix/ReWindows/total?color=blue" alt="Downloads" />
  <img src="https://img.shields.io/badge/.NET-10.0-blueviolet" alt=".NET 10.0" />
  <img src="https://img.shields.io/badge/license-MIT-green" alt="License: MIT" />
</p>

---

## Screenshots

| Tweaks | Debloat |
|--------|---------|
| ![Tweaks](Assets/screenshots/tweaks.png) | ![Debloat](Assets/screenshots/debloat.png) |

---

## What's new in 0.1.3

This is the biggest release so far, and close to a new app. If you used 0.1.2, this is what you get:

- **A completely redesigned interface** with clearer rows, safety badges, filter chips, search and a bottom action bar. It scales down to 720 px wide.
- **82 tweaks, up from 33**, rebuilt from scratch, each with a Safe, Moderate or Dangerous label.
- **37 removable apps, up from 19**, with restore through winget (and ReWindows installs winget for you if it is missing).
- **A verified restore point before every change**, with Retry and Apply anyway if Windows refuses.
- **A built-in updater** with a banner, checksum verification and **Restart now**.
- **Dozens of fixes**, including more accurate revert behavior for policy tweaks. Registry tweaks currently revert to their configured Windows defaults; they do not capture every value that was present before the tweak was applied.

Full details are in the [changelog](CHANGELOG.md).

---

## Features

- **82 registry & power tweaks** across four groups: **Debloat** (23), **Privacy** (17), **Performance** (19), and **Improve** (23)
- **App Debloat** — uninstall 37 preinstalled Microsoft, AI, Xbox, and promoted third-party apps, and reinstall them through `winget` (ReWindows can install winget for you if it is missing)
- **Live state checks** — scans your current registry and AppX state off the UI thread after the window opens; nothing changes until you confirm
- **Individual or bulk revert** — revert ticked tweaks, or leave everything unchecked to revert all applied tweaks. Registry values are restored to the defaults declared by each tweak, not to a snapshot of their previous custom values.
- **Restore point before changes** — automatically creates and verifies a Windows System Restore point before applying or reverting tweaks (when elevated; turns System Restore on for `C:` if it was off; can be toggled off in Settings)
- **Built-in update check** — checks the latest GitHub release on startup, verifies the SHA-256 digest GitHub publishes for `ReWindows.exe`, and installs it when you click **Restart now** or on the next launch (can be toggled off in Settings)
- **Themes & persistence** — dark/light mode, background style, restore point, and update preferences persist in `%AppData%\ReWindows\settings.json`

---

## How to run

1. Go to the [Releases](../../releases) page and download `ReWindows.exe`.
2. Run it directly — no installation required.
   Windows SmartScreen may say "Windows protected your PC" because the exe is not code-signed yet. Click **More info**, then **Run anyway**. The source is all in this repository, and you can check the SHA-256 GitHub shows next to the download.
3. For most tweaks (`HKEY_LOCAL_MACHINE` and services) and restore point creation, click **Restart as admin** in the bottom-left sidebar.

> **Warning:** Create a Windows restore point before applying tweaks. ReWindows attempts to create and verify one automatically when running as administrator, but you should keep a backup for anything marked **Moderate** or **Dangerous**.

---

## Tweaks and apps overview

| Group | Count |
|-------|-------|
| Debloat | 23 |
| Improve | 23 |
| Performance | 19 |
| Privacy | 17 |
| **Total tweaks** | **82** |
| Removable apps (Debloat tab) | 37 |

### Safety levels

- **Safe** (57) — reversible settings with minimal impact on normal Windows use.
- **Moderate** (24) — reversible, but disables features, services, or changes system behavior (for example Xbox services, SysMain, Search indexing, or power throttling).
- **Dangerous** (1) — affects core system security (currently **Disable VBS**). Read the description carefully before applying.

---

## How updates work

When **Check for updates** is enabled in Settings, ReWindows queries the GitHub Releases API for the latest release. If a newer version is available, a banner appears at the top of each page with **Update** and **Later**.

- When running from the published `ReWindows.exe`, **Update** downloads the new executable alongside the current one, verifies its SHA-256 digest against the release metadata, renames the running exe to `.old`, and puts the new one in place. You can click **Restart now** or let it take effect on the next launch.
- When running from a development build or another filename, **Update** opens the GitHub Releases page in your browser instead.

---

## Requirements

- Windows 10 or Windows 11
- Administrator rights (needed for `HKEY_LOCAL_MACHINE` tweaks, service changes, and System Restore points)
- [winget](https://learn.microsoft.com/en-us/windows/package-manager/winget/) (only needed to restore removed apps; it ships with Windows 11 and current Windows 10 but is missing on some LTSC, Server and stripped-down installs)

---

## Building from source

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- Visual Studio or Rider

```bash
git clone https://github.com/Synalix/ReWindows.git
cd ReWindows
dotnet build -c Debug
```

For a single self-contained Release executable (packaging settings are configured in `ReWindows.csproj` for `Release`):

```bash
dotnet publish -c Release
```

Output lands in `bin/Release/net10.0-windows/win-x64/publish/`.

### Releasing

Update `<InformationalVersion>` in `ReWindows.csproj` and add a section to `CHANGELOG.md`, then push a tag such as `v0.1.4`. GitHub Actions builds the single-file exe and publishes the release with the changelog text as its notes.

---

## Known limitations

- Some tweaks need a reboot or sign-out to take effect (service changes, GPU scheduling, mouse precision, Explorer tweaks).
- Removing an app removes it for your Windows account only. Other accounts on the PC keep their copy, and Windows may offer it again to new accounts.

---

## Built with

- [Avalonia](https://avaloniaui.net/) (12.2.2)
- [SukiUI](https://github.com/kikipoulet/SukiUI) (7.0.1)
- [CommunityToolkit.Mvvm](https://github.com/CommunityToolkit/dotnet) (8.4.2)

---

## License

MIT — see [LICENSE](LICENSE) for details.

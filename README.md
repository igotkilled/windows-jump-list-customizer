# Windows 11 Jump List Customizer

A lightweight, native Windows 11 utility to expand, customize, and manage Taskbar Jump Lists — both **OS-wide** and **per pinned app**.

Windows 11 limits taskbar right-click Jump Lists to a small number of recent items by default. **Jump List Customizer** brings back generous, customizable Jump Lists across all your pinned apps with a modern Windows 11 Fluent interface (Light & Dark mode), multi-select item removal, and an automatic background watcher that preserves your preferences across reboots.

---

## 📸 Screenshots

| Dark Mode — OS-Wide & Per-App Controls | Light Mode — Windows 11 Fluent UI |
| :---: | :---: |
| ![Dark Mode — OS-Wide & Per-App Controls](docs/screenshots/main-dark-v1.0.png) | ![Light Mode — Windows 11 Fluent UI](docs/screenshots/main-light-v1.0.png) |

<p align="center">
  <strong>Per-User Windows Installer Wizard (No Admin Required)</strong><br><br>
  <img src="docs/screenshots/installer-v1.0.png" alt="Windows Installer Wizard" width="480" />
</p>

---

## Features

- **OS-Wide Jump List Limit** — Raise the global Windows 11 ceiling (5 to 60 items) and toggle OS-wide recent item tracking (`JumpListItems_Maximum`, `Start_JumpListItems`, `Start_TrackDocs`).
- **Automatic Pinned App Discovery** — Dynamically detects every app currently pinned to your Windows 11 Taskbar (classic desktop shortcuts, implicit app shortcuts, and Microsoft Store / UWP / MSIX apps) with real app icons and live search filtering.
- **Per-App Customization** — Set a custom maximum item count per app, or turn off and lock recent history for specific apps.
- **Multi-Select Item Removal** — Use `Click`, `Ctrl+Click`, `Shift+Click`, `Ctrl+A`, or the `Delete` key to batch-remove or exclude individual items from any app's Jump List.
- **Enhanced Launcher Support** — Automatically syncs recent games and customizable quick tasks for Steam (`Valve.Steam.Client`) and respects Playnite's quick launch limit while remaining completely OS-wide for all taskbar apps.
- **Background Auto-Watcher** — Runs silently in the background (`--background`), starts automatically with Windows if enabled, and keeps your Jump List limits and exclusions enforced whenever apps update their Jump Lists.
- **Modern Fluent UI** — Automatically matches Windows 11 Light or Dark mode (with a one-click theme toggle), rounded cards, and DPI-aware resizable layout.
- **Clean Data Storage** — Never litters files next to the `.exe`. All configuration and history cache files live strictly in `%APPDATA%\JumpListCustomizer`.
- **Zero External Dependencies** — Built against the `.NET Framework 4.x` already included with Windows 11 (~100 KB total).

---

## Download & Installation

Download the latest **v1.0** release from the GitHub **Releases** page:

### Option 1: Windows Installer (Recommended)
1. Download `JumpListCustomizer-Setup-1.0.0.exe`.
2. Double-click to run the per-user installer (**no administrator privileges required**).
3. Choose your preferred shortcuts and background auto-watcher option, then click **Install v1.0**.
4. You can uninstall cleanly at any time from **Windows Settings → Apps → Installed apps**.

*(Silent installation is also supported via `JumpListCustomizer-Setup-1.0.0.exe /S`.)*

### Option 2: Standalone Portable Executable
1. Download `JumpListCustomizer-1.0.0-portable.exe`.
2. Place it anywhere you like and double-click to run — no installation needed.
3. Settings are stored in `%APPDATA%\JumpListCustomizer`, so your portable folder stays completely clean.

---

## Building from Source

No Visual Studio or .NET SDK is required — `build.ps1` uses the C# compiler built into Windows 10/11:

```powershell
git clone https://github.com/igotkilled/windows-jump-list-customizer.git
cd windows-jump-list-customizer
.\build.ps1
```

Build outputs are written to the `release\` directory:
- `release\JumpListCustomizer-Setup-1.0.0.exe` — Self-contained Windows installer & uninstaller
- `release\JumpListCustomizer-1.0.0-portable.exe` — Standalone portable executable
- `release\SHA256SUMS.txt` — SHA-256 verification checksums

### Command-Line Arguments

| Flag | Description |
| :--- | :--- |
| *(none)* | Launches the graphical interface |
| `--background` | Runs the silent background Jump List auto-watcher |
| `--install-background` | Registers Windows startup entry and starts the background watcher |
| `--stop-background` | Stops the background watcher and removes the startup entry |

---

## Privacy & Local Storage

- **100% offline** — makes zero network connections and collects zero telemetry.
- **Settings location** — `%APPDATA%\JumpListCustomizer\jump-list-config.json` and `%APPDATA%\JumpListCustomizer\cache\`.
- **Registry keys modified (Current User only)**:
  - `HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced` (`JumpListItems_Maximum`, `Start_JumpListItems`, `Start_TrackDocs`)
  - `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` (`JumpListCustomizer`, only when background startup is enabled)
  - `HKCU\Software\Microsoft\Windows\CurrentVersion\Uninstall\JumpListCustomizer` (only when installed via the Setup wizard)

---

## AI-Assisted Development

This application was coded with AI and is released as free, open-source software so anyone can audit the source code, build it themselves, and contribute improvements.

---

## Contact & License

- **Author:** James Savoie
- **Contact / Support:** [james.savoie+support@gmail.com](mailto:james.savoie+support@gmail.com)
- **License:** [MIT License](LICENSE)

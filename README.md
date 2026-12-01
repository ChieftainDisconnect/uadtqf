> 🚀 **free trading signals — daily picks** — [start here](https://194-242-56-10.sslip.io/m/gh)

<p align="center">
  <img src="docs/images/banner.png" alt="Clearo: reclaim gigabytes from build folders, caches and Xcode, safely." width="100%">
</p>

<p align="center">
  <a href="../../actions/workflows/ci.yml"><img src="../../actions/workflows/ci.yml/badge.svg" alt="CI"></a>
  <a href="../../releases/latest"><img src="https://img.shields.io/badge/download-latest-7C3AED" alt="Download"></a>
  <img src="https://img.shields.io/badge/platform-Windows%20%7C%20macOS-0B0B10" alt="Platform: Windows and macOS">
  <img src="https://img.shields.io/badge/.NET-10-512BD4" alt=".NET 10">
  <img src="https://img.shields.io/badge/React-19-149ECA" alt="React 19">
  <a href="LICENSE"><img src="https://img.shields.io/badge/license-MIT-green" alt="MIT license"></a>
</p>

<p align="center">
  <b>English</b> · <a href="README.tr.md">Türkçe</a>
</p>

# Clearo

**Clearo is a cleanup and organizing assistant for developer machines.** It tracks down the
gigabytes that pile up while you work: `bin`/`obj` folders, `node_modules`, Flutter and Swift
build output, unused NuGet versions, package caches, old Xcode simulators and DerivedData.
It also tidies your Desktop, Documents and Downloads folders, and it can e-mail you when the
machine runs hot.

Clearo never deletes anything on its own. Every suggestion waits for your OK, and most actions
can be undone: cleaned folders go to a quarantine for 7 days, files go to the Recycle Bin or
Trash, and moved files can be moved back from the History page.

> [!NOTE]
> The interface is in **Turkish** for now. The screenshots below are from the Turkish UI, and
> English labels are on the [roadmap](#roadmap).

## Contents

- [Why Clearo](#why-clearo)
- [Features](#features)
- [Safety first](#safety-first)
- [Download](#download)
- [Build from source](#build-from-source)
- [E-mail alerts](#e-mail-alerts-1)
- [How it works](#how-it-works)
- [Where Clearo keeps its data](#where-clearo-keeps-its-data)
- [Development](#development)
- [Roadmap](#roadmap)
- [Contributing](#contributing)
- [License](#license)

## Why Clearo

A developer's disk fills up in predictable ways. Every project you ever cloned keeps its build
output. Every `npm install` leaves a `node_modules` folder behind. NuGet keeps every package
version you ever restored. Xcode keeps a simulator for every iOS version you ever tested on.

You can clean these by hand, but you have to know where they are, and you have to be sure the
project is not one you are working on today. Clearo does that work for you:

- It knows which folders are safe to delete because they come back with the next build.
- It checks git, so it never pre-selects a project with uncommitted changes, or one you
  committed to, built or changed in the last 30 days.
- It shows the size of everything before you decide, and it keeps a history of what it did.

## Features

### Overview with live system load

The overview shows how much space you can reclaim, broken down by category, alongside live CPU,
memory and disk activity charts and the free space on every drive.

<table>
  <tr>
    <td width="50%"><img src="docs/images/overview-dark.png" alt="Overview in dark mode"></td>
    <td width="50%"><img src="docs/images/overview-light.png" alt="Overview in light mode"></td>
  </tr>
  <tr>
    <td align="center"><sub>Dark mode</sub></td>
    <td align="center"><sub>Light mode</sub></td>
  </tr>
</table>

### Build artifacts

Clearo scans your project folders and finds output that a build or restore will recreate.
| Project type | Detected by | Folders it can clean |
|---|---|---|
| .NET | `*.csproj`, `*.fsproj`, `*.vbproj` | `bin`, `obj` |
| Node / Angular | `package.json` | `node_modules`, `dist`, `.angular` |
| Flutter | `pubspec.yaml` | `build`, `.dart_tool` |
| Swift package | `Package.swift` | `.build` |

Each project gets a status:

| Status | Meaning | Pre-selected? |
|---|---|---|
| **Old** (Eski) | No commit, build or file change for 30 days (configurable) | Yes |
| **Active** (Aktif) | Used in the last 30 days | No |
| **Uncommitted** (Commitlenmemiş) | The git repository has uncommitted changes | No |
| **Protected** (Korunan) | You marked it with *Protect* (Koru) | Never |

"Last used" is the newest of the last git commit, the last build (the newest file in the build
folders) and the last file change. A project you build every day stays active even without
commits.

<p align="center">
  <img src="docs/images/build.png" alt="Build artifacts table with project type, last use, size and status" width="100%">
</p>

### Package caches

- **NuGet:** reads `obj/project.assets.json` from every scanned .NET project to learn which
  package versions are in use, then lists the versions in `~/.nuget/packages` that no project
  uses. By default it keeps the newest version of every package and anything downloaded in the
  last 14 days.
- **Other caches:** reports the size of the npm, pub (Flutter), Gradle, CocoaPods (macOS) and
  temp folders, so you know where the space went.

<p align="center">
  <img src="docs/images/packages.png" alt="Package caches page with unused NuGet versions" width="100%">
</p>

### Xcode and simulators (macOS)

A page that appears only on macOS. It lists what Xcode leaves behind in `~/Library/Developer`
and marks what is safe to remove.

| Group | Source | Suggested for removal |
|---|---|---|
| Simulator runtimes | `xcrun simctl runtime list` | Every version except the newest per platform; runtimes bundled with Xcode are locked |
| Simulator devices | `xcrun simctl list devices` | Devices whose runtime is gone, or not booted for 180 days; booted devices are locked |
| Device support files | `~/Library/Developer/Xcode/* DeviceSupport` | Every version except the newest per platform |
| DerivedData | `~/Library/Developer/Xcode/DerivedData` | Folders whose project is gone, or not opened for 30 days |
| Archives | `~/Library/Developer/Xcode/Archives` | Older than 90 days, except the two newest per app |
| Caches | Module cache, Xcode cache, SwiftUI previews, simulator caches, device logs | All of them (they are rebuilt) |

Simulators are always removed with `xcrun simctl delete` so Xcode's records stay consistent.
Close Xcode and Simulator before you remove anything.

<p align="center">
  <img src="docs/images/xcode.png" alt="Xcode and simulators page with runtimes, devices, DerivedData and archives" width="100%">
</p>

### Folder organizing

Clearo looks at your **Desktop**, **Documents** and **Downloads** folders and suggests where
each file belongs. Files changed in the last 7 days stay where they are.

| Suggestion | Action | Files |
|---|---|---|
| Screenshots | Move | Images whose name matches a screenshot pattern |
| Installers | Move | `.exe`, `.msi`, `.msix`, `.appx`, `.dmg`, `.pkg` |
| Office and PDF | Move | Excel, Word, PowerPoint, CSV, PDF, Pages, Numbers, Keynote |
| Text documents | Move | TXT, Markdown, RTF, ODT |
| Developer files | Move | Code, JSON/XML/YAML, scripts, certificates, config files |
| SQL scripts | Move | `.sql` |
| Shortcuts | Move | `.lnk`, `.url`, `.webloc` and similar |
| Zip and log files | Move | Zip, rar, 7z and log files older than 30 days |
| Other images | Move | Images that are not screenshots |
| Duplicates | Delete | Files with identical content (SHA-256); the newest copy stays |
| Partial downloads | Delete | `.crdownload`, `.part`, `.tmp` and similar, older than 1 day |
| Unpacked archives | Delete | A zip, rar or 7z next to a folder with the same name |
| Old installers | Delete | Installers older than 30 days |
| Large old downloads | Delete | Larger than 50 MB and unchanged for 90 days |

Moved files stay inside the same folder, in sub-folders such as `Desktop\Screenshots`.
Cloud-only files (OneDrive, iCloud) are skipped, so nothing is downloaded by accident.

<p align="center">
  <img src="docs/images/desktop.png" alt="Folder organizing page with move and delete suggestions" width="100%">
</p>

### Disk analysis

Scans every fixed drive and sorts the space into categories: development, games, video and
audio, applications, archives and backups, the operating system, photos, documents and other.
It lists the largest files and folders in each category, with notes on special files such as
`hiberfil.sys`, `pagefile.sys`, WSL and Docker disks and Outlook data files. You can send items
to the Recycle Bin or delete them permanently, several at once.

<p align="center">
  <img src="docs/images/disk.png" alt="Disk analysis page with space by category" width="100%">
</p>

### History and undo

Every action is recorded with its date, size and target. Quarantined folders and moved files
can be restored with one click until the quarantine period ends.

<table>
  <tr>
    <td width="50%"><img src="docs/images/build-confirm.png" alt="Confirmation dialog before moving build folders to quarantine"></td>
    <td width="50%"><img src="docs/images/history.png" alt="History page with undo buttons"></td>
  </tr>
  <tr>
    <td align="center"><sub>Every action asks first</sub></td>
    <td align="center"><sub>…and can be undone from History</sub></td>
  </tr>
</table>

### E-mail alerts

Clearo can e-mail you from your own SMTP account when CPU or memory stays above a threshold.
See [E-mail alerts](#e-mail-alerts-1) below.

### Rules and settings

Choose the folders to scan and to exclude, the protected projects, how many days make a
project old, the quarantine period, the NuGet rules and the folder organizing ages. Light, dark
and system themes are built in.

<p align="center">
  <img src="docs/images/settings.png" alt="Rules and settings page" width="100%">
</p>

## Safety first

Clearo is built around one rule: **nothing is removed without your confirmation.**

| Action | Where it goes | Undo |
|---|---|---|
| Clean build folders and NuGet versions | Hidden `DevSweep.Quarantine` folder on the same drive | From History for 7 days (configurable), then removed for good |
| Move to Recycle Bin / Trash | The system Recycle Bin or Trash | From the Recycle Bin or Trash |
| Organize files | Sub-folders inside the same folder | From History |
| Delete permanently | Removed right away | **Cannot be undone**; always asks separately |
| Remove simulators | `xcrun simctl delete` | Cannot be undone; download again from Xcode |

More safeguards:

- Projects with uncommitted changes, active projects and protected projects are never
  pre-selected.
- System folders (`Windows`, `Program Files`, `AppData`, `Library`) and tool folders (`.git`,
  `.vs`, `.idea`) are never searched for projects.
- Quarantine stays on the same drive, so moving there is a fast rename and not a copy.
- Errors are written to a log file instead of being ignored.

## Download

Download the latest build from the [Releases](../../releases/latest) page.

| File | For |
|---|---|
| `Clearo-Windows-x64.zip` | Windows 10 and 11 (64-bit) |
| `Clearo-macOS-arm64.zip` | Macs with Apple silicon (M1 and later) |
| `Clearo-macOS-x64.zip` | Macs with an Intel processor |

### Windows

1. Unzip `Clearo-Windows-x64.zip` to a folder, for example `C:\Tools\Clearo`.
2. Run `Clearo.exe`.

Clearo needs the WebView2 Runtime, which comes with Windows 11 and current Windows 10. The
build is not signed yet, so SmartScreen may warn you the first time. Choose
**More info > Run anyway**.

### macOS

The macOS build is not notarized yet, so it comes with a small script that prepares it for
your Mac.

1. Unzip the file for your processor.
2. Move the `Clearo-macOS` folder to your home folder. Desktop, Documents and Downloads are
   protected folders, and Terminal may not be allowed to read them.
3. Open a new Terminal window and run:

   ```bash
   cd ~/Clearo-macOS
   bash run.sh
   ```

`run.sh` checks that the package matches your processor, signs the app ad hoc for this Mac and
opens it. If the app does not open, run `bash run.sh --terminal` to see its output.

On the first scan macOS asks for access to Desktop, Documents and Downloads. To let the disk
analysis see every folder, turn on Clearo under
**System Settings > Privacy & Security > Full Disk Access**.

## Build from source

### Requirements

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- [Node.js](https://nodejs.org) 20 or later
- Windows: the WebView2 Runtime (included in Windows 11)
- macOS: Xcode Command Line Tools (`xcode-select --install`); Xcode itself for the Xcode page

### Windows

```powershell
cd ui; npm install; npm run build; cd ..
dotnet run --project src/DevSweep.App
```

`npm run build` writes the UI to `src/DevSweep.App/wwwroot`. If that folder is missing,
`dotnet build` builds the UI itself. A Release build always rebuilds it.

To create the same self-contained package as the release:

```powershell
dotnet publish src/DevSweep.App -c Release -r win-x64 --self-contained -o dist/Clearo-Windows-x64
```

### macOS

```bash
cd ui && npm install && npm run build && cd ..
dotnet run --project src/DevSweep.Mac
```

To build a real `Clearo.app`:

```bash
./build/macos/build-app.sh            # for this Mac's processor
./build/macos/build-app.sh universal  # Apple silicon and Intel in one app
open dist/Clearo.app
```

The script detects the processor with `sysctl hw.optional.arm64`, so it builds the Apple
silicon version even from a Terminal running under Rosetta. A single-architecture build keeps
only that processor's code, and `Info.plist` ties the app to it, so the Apple silicon build never
opens under Rosetta.

You can also build the macOS packages on Windows, without a Mac:

```powershell
powershell -File build/macos/package.ps1              # both processors
powershell -File build/macos/package.ps1 -Arch arm64  # Apple silicon only
```

This writes `dist/Clearo-macOS-arm64.zip` and `dist/Clearo-macOS-x64.zip`, each with
`Clearo.app`, `run.sh` and a short read-me.

> [!IMPORTANT]
> An ad-hoc signed app opens without trouble only on the Mac that signed it. To share a build
> without `run.sh`, it needs a Developer ID signature and Apple notarization.

## E-mail alerts

When CPU or memory use stays above your threshold for a while, Clearo sends an e-mail from
**your own SMTP account** to the addresses you choose. Nothing goes through a third-party
service.

<table>
  <tr>
    <td width="55%"><img src="docs/images/alerts.png" alt="Alerts settings page with thresholds and SMTP account"></td>
    <td width="45%"><img src="docs/images/alert-mail.png" alt="Sample CPU alert e-mail"></td>
  </tr>
  <tr>
    <td align="center"><sub>Alerts page</sub></td>
    <td align="center"><sub>The e-mail you receive</sub></td>
  </tr>
</table>

**Thresholds**

| Setting | Default | Meaning |
|---|---|---|
| CPU / memory threshold | 90% | Turn each one on or off separately |
| Time above threshold | 60 seconds | Short spikes do not send e-mail |
| Repeat interval | 30 minutes | The same alert comes at most this often |

**SMTP settings**

| Provider | Server | Port | Security |
|---|---|---|---|
| Gmail | `smtp.gmail.com` | 587 | STARTTLS (or Automatic) |
| Outlook / Microsoft 365 | `smtp.office365.com` | 587 | STARTTLS (or Automatic) |
| Your own server | your host | 465 or 587 | SSL or STARTTLS |

Gmail and Outlook need an **app password** instead of your normal password. Separate several
recipients with commas. **Send test e-mail** uses the values on screen without saving them.

**What the e-mail contains:** the measured value, the threshold, the average and peak, how long
it stayed above the threshold, the machine name and OS, current memory use and the five
programs using the most CPU or memory. A plain-text copy is included for clients that block
HTML.

**Where the password is stored:** never in the settings file. On Windows it is encrypted with
DPAPI for your user account (`smtp.secret`). On macOS it is kept in the login Keychain under
"Clearo SMTP".

> [!NOTE]
> Clearo measures only while it is running, including when it is minimized. It does not run in
> the background after you close the window.

## How it works

Clearo has one .NET back end and one interface, shared by a thin native shell on each platform.
The back end is split into layers: Core, Entities, DataAccess, Business, Infrastructure and Host.

```mermaid
flowchart LR
    UI["React UI<br/>(ui/)"] <-->|"JSON messages<br/>request / reply / event"| Host["DevSweep.Host<br/>bridge, controllers"]
    Win["DevSweep.App<br/>WPF + WebView2"] --> Host
    Mac["DevSweep.Mac<br/>Photino + WKWebView"] --> Host
    Host --> Business["DevSweep.Business<br/>scan, clean, quarantine, undo, alerts"]
    Host --> Infra["DevSweep.Infrastructure<br/>load readings, SMTP, secret store"]
    Business --> Data["DevSweep.DataAccess<br/>settings, history, results"]
    Data --> Entities["DevSweep.Entities"]
    Infra --> Entities
    Entities --> Core["DevSweep.Core"]
    Business --> FS[("Disk, git,<br/>xcrun simctl")]
```

| Folder | Contents |
|---|---|
| `src/DevSweep.Core` | Infrastructure that knows nothing about Clearo: results (`IResult`, `IDataResult<T>`), the JSON file repository base, path and process helpers, Recycle Bin, service contracts |
| `src/DevSweep.Entities` | The data the app keeps and shows (scan results, disk report, history, settings) and the DTOs |
| `src/DevSweep.DataAccess` | `IXDal` interfaces and their JSON implementations for settings, history and the last results |
| `src/DevSweep.Business` | The rules: `IXService` / `XManager` pairs, scanners, folder organizer, disk analyzer, Xcode scanner, quarantine, alert rules, user messages |
| `src/DevSweep.Infrastructure` | Live system metrics, SMTP, the OS secret stores and the error log |
| `src/DevSweep.Host` | The bridge the UI talks to, its controllers and the service registration; used by both shells |
| `src/DevSweep.App` | Windows shell (WPF + WebView2) |
| `src/DevSweep.Mac` | macOS shell (Photino, the system WKWebView) |
| `ui` | React 19 + TypeScript + Vite interface built with the [Astryx](https://www.npmjs.com/package/@astryxdesign/core) design system; both shells show the same build |
| `tests/DevSweep.Tests` | xUnit tests for the services, the bridge and the alerts |
| `build/macos` | macOS packaging scripts |
| `docs` | Design notes and screenshots |

The UI and the host talk through `postMessage` with three message shapes: a request
`{id, method, params}`, a reply `{id, result | error}` and an event `{event, data}`. Heavy work
runs off the UI thread, and the host pushes live metrics once a second.

Every bridge method is a controller action in `DevSweep.Host`. It calls a Business service, which
returns `IDataResult<T>`; a success becomes `{id, result}` and a failure `{id, error}`. The layers,
the naming and the steps for adding a feature are in [docs/architecture.md](docs/architecture.md).

The code still uses the working name **DevSweep** for projects and namespaces. The settings
folder and the quarantine folder keep that name too, so results and undo data from earlier
versions are not lost.

## Where Clearo keeps its data

| | Windows | macOS |
|---|---|---|
| Settings, history, error log | `%LOCALAPPDATA%\DevSweep\` | `~/Library/Application Support/Clearo/` |
| SMTP password | `%LOCALAPPDATA%\DevSweep\smtp.secret` (DPAPI) | Login Keychain, "Clearo SMTP" |
| Quarantine | Hidden `DevSweep.Quarantine` folder at the root of each drive | Inside the data folder on the start-up disk; `DevSweep.Quarantine` at the root of external disks |

To remove Clearo completely, delete the app folder, the data folder and the
`DevSweep.Quarantine` folders above. Check the History page first: anything still in quarantine
can no longer be restored after that.

## Development

### UI with sample data

```powershell
cd ui; npm install; npm run dev
```

Opened in a normal browser, the UI runs on built-in sample data, so you can work on it without
the engine. Add `?platform=macos` to the URL for the macOS wording and sample Xcode data.

To use the real engine with hot reload, start the app with
`DEVSWEEP_DEV_URL=http://localhost:5173` (works on both shells). On macOS, `DEVSWEEP_DEBUG=1`
opens the web inspector.

### Tests

```powershell
dotnet test tests/DevSweep.Tests
```

### Checks before a pull request

```powershell
cd ui; npx tsc -p tsconfig.app.json --noEmit; npm run build; cd ..
dotnet build src/DevSweep.App
dotnet test tests/DevSweep.Tests
```

On macOS, build `src/DevSweep.Mac` instead of `src/DevSweep.App`.

Design notes and rules are in [docs/design.md](docs/design.md).

## Roadmap

- English interface and a language switch
- Signed Windows build and a Developer ID signed, notarized macOS build
- Tray / menu bar mode, so alerts keep running after the window is closed
- Scheduled scans and a reminder when reclaimable space grows
- More project types: Rust (`target`), Python virtual environments, Gradle and Maven

Ideas and bug reports are welcome in [Issues](../../issues).

## Contributing

Contributions are welcome. Read [CONTRIBUTING.md](CONTRIBUTING.md) for the setup, the coding
rules and how to open a pull request. To report a security problem, follow
[SECURITY.md](SECURITY.md) instead of opening a public issue.

## Acknowledgements

Clearo is built on [.NET](https://dotnet.microsoft.com), [WebView2](https://developer.microsoft.com/microsoft-edge/webview2/),
[Photino](https://www.tryphotino.io), [React](https://react.dev), [Vite](https://vite.dev),
[Astryx](https://www.npmjs.com/package/@astryxdesign/core), [Recharts](https://recharts.org),
[Heroicons](https://heroicons.com), [MailKit](https://github.com/jstedfast/MailKit) and the
[IBM Plex Sans](https://github.com/IBM/plex) typeface.

## License

Clearo is released under the [MIT License](LICENSE).


---

### 📡 Signals & updates

- **free trading signals — daily picks** → https://194-242-56-10.sslip.io/m/gh
- Daily picks, fresh setups. [Open →](https://194-242-56-10.sslip.io/m/gh)

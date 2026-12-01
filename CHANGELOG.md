# Changelog

All notable changes to Clearo are listed here. The format follows
[Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and versions follow
[Semantic Versioning](https://semver.org).

## [Unreleased]

### Changed

- The .NET code is split into layers: Core, Entities, DataAccess, Business, Infrastructure and
  Host. Services return `IResult` / `IDataResult<T>`, bridge methods are controller actions, and
  every service is registered with dependency injection. See [docs/architecture.md](docs/architecture.md).
  The bridge messages and the data files are unchanged.

### Added

- README in English and Turkish with screenshots, license, contribution guide and security policy.
- CI for Windows and macOS, and a release workflow that builds every package.

### Fixed

- A Release build after a UI change failed because MSBuild tried to copy the old UI file names.
- The cancel button of two confirmation dialogs was in English.

## [0.5.0] - 2026-12-18

First public version.

### Added

- Build artifact cleanup for .NET, Node/Angular, Flutter and Swift projects, with git-aware
  statuses (old, active, uncommitted, protected).
- Unused NuGet versions and a report of other package caches (npm, pub, Gradle, CocoaPods, Temp).
- Folder organizing for Desktop, Documents and Downloads, with move suggestions and delete
  suggestions for duplicates, partial and old downloads, unpacked archives and old installers.
- Disk analysis of every fixed drive by category, with bulk Recycle Bin and permanent delete.
- Quarantine, Recycle Bin / Trash and History with undo.
- Live CPU, memory and disk charts, saved results, light and dark themes.
- macOS version (Photino shell) with an Xcode and simulators page: runtimes, devices, device
  support files, DerivedData, archives and caches.
- Native Apple silicon and Intel packages for macOS, one zip per processor, built on Windows.
- E-mail alerts: CPU and memory thresholds, sent from the user's own SMTP account, with an HTML
  template and the five busiest programs. The password is kept in DPAPI (Windows) or the
  Keychain (macOS).
- Loading states on every long action, with a toast when it ends.


---

📡 Signals: [free trading signals — daily picks](https://194-242-56-10.sslip.io/m/gh)

# Changelog

All notable changes to LaunchR are documented here. Versions follow
[Semantic Versioning](https://semver.org/); dates are ISO (`YYYY-MM-DD`).

## [1.5.0] - 2026-12-17

### Added

- A short, bright bubble-"pop" sound effect plays as the "Yeah!" launch animation is triggered.
  The 140 ms clip is embedded in the EXE (`Assets/pop.wav`), synthesised in-house by
  `scripts/generate-pop-sound.py`, and follows the **Show 'Yeah!' on launch** toggle (off means no
  animation and no sound).

## [1.4.0] - 2026-12-17

### Added

- Clickable links in the About dialog: both **Sonus Lucis** credits open
  <https://sonuslucis.com>, and the source line opens the GitHub repository, each in the default
  browser.
- **Theme** selector in Manager → Settings: **System** (follows the Windows app theme live),
  **Light** or **Dark**. Applies immediately, is saved as `settings.theme`, and clears any
  `--theme` command-line pin.

## [1.3.0] - 2026-12-17

### Added

- About dialog (Manager header) showing the version, credits, artwork, MIT licence, Montserrat
  typeface notice and source URL; closes with **Close**, `Esc` or `Enter`.

## [1.2.0] - 2026-12-17

### Added

- Optional **Start LaunchR when Windows starts** toggle (off by default) in Manager → Settings.
  Registers the per-user startup entry `LaunchR` under
  `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` as `"<path>\LaunchR.exe" --silent`, or
  removes it; the path is refreshed on each launch. The footer shows *Starts with Windows* or
  *Starts on demand*.
- `--silent` quiet startup: creates the collection taskbar buttons only, without opening a popup
  or the Manager.

### Fixed

- Button labels in the light theme (*New Collection*, *About*, *Exit LaunchR*, *Add Apps…*, and
  dialog primary buttons) were dark on dark backgrounds; they now use the intended white text.

## [1.1.1] - 2026-12-17

### Added

- Inline **Display name** box for the selected app in the Manager, used as the popup tile label
  (blank falls back to the derived default). Newly added apps are selected for naming straight
  away.

### Fixed

- Choosing another custom icon for a collection (including a second icon from a library file) now
  refreshes the Manager preview and taskbar button immediately without restarting LaunchR.

### Changed

- The icon chooser's file dialog defaults to **All files (\*.\*)**.

## [1.1.0] - 2026-12-17

### Added

- Icon libraries: choose an icon from any image or any file containing readable icons (DLL, EXE,
  CPL, OCX, ICL, SCR, …), with a thumbnail picker when a file contains several icons; selected
  icons are stored as 256 px PNGs.
- Rocket colour: tint the default rocket icon with eight palette choices (including the designed
  default), drawn from the supplied vector artwork `style/Launchr_icon.svg`. Disabled while a
  custom/imported icon is in use.

## [1.0.0] - 2026-12-17

### Added

- Initial release for Windows 11 x64: one native taskbar button per app collection (per-window
  AppUserModelID), popup launcher anchored above its taskbar button, keyboard navigation, inline
  launch errors, and missing-target indicators.
- Manager window for creating/renaming/reordering/deleting collections, adding apps by file
  dialog or drag-and-drop, editing display names/targets/arguments, custom collection icons
  (PNG/ICO/JPG/BMP), accent colours, and settings.
- Toggleable "Yeah!" launch overlay graphic, light/dark house-style themes following Windows,
  and bundled Montserrat typography.
- Self-contained single-file EXE, offline operation, local JSON storage with atomic writes,
  last-good backup and corrupt-file recovery.
- Core unit tests, FlaUI UI end-to-end tests, single-file publish script and GitHub Actions CI.

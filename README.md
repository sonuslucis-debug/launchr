# Launch*R*

**Collections of apps under one taskbar icon — for Windows 11.**

Launch*R* gives each curated group of apps its own icon on the Windows taskbar. Click a
Launch*R* taskbar icon and a compact popup opens above it with that collection's apps; click an
app to launch it. Create as many collections as you like — Internet, Audio, Art & Design, Work —
each with its own icon, name and accent colour.

![LaunchR Manager — light theme](docs/screenshots/manager-light.png)

| Popup — light | Popup — dark |
| --- | --- |
| ![LaunchR popup, Art & Design collection, light theme](docs/screenshots/popup-light.png) | ![LaunchR popup, Art & Design collection, dark theme](docs/screenshots/popup-dark.png) |

![LaunchR Manager — dark theme](docs/screenshots/manager-dark.png)

## Features

- **One real taskbar button per collection.** Each collection is launched from its own native
  Windows 11 taskbar button, with its own icon. This works even with the default *Combine taskbar
  buttons: Always* setting.
- **Popup launcher.** Clicking a collection's taskbar button toggles a popup above the taskbar,
  horizontally aligned with the button. Click-away or `Esc` dismisses it; clicking an app launches
  it and closes the popup.
- **App tile grid with custom display names.** Real Windows shell icons are extracted for
  executables, shortcuts (`.lnk` resolves to its target icon), scripts, documents and folders. Web
  links use your default browser's icon. **Each app's label is freely editable** — select it in
  Manager and type in the inline **Display name** box (or use **Edit…**) — so long default names
  can be shortened to fit the two-line tile label without dots; the full name is always in the
  tile's tooltip. A blank name falls back to the derived default. Missing targets are marked with
  a red `!` badge and show an inline error when clicked instead of closing the popup.
- **Keyboard friendly.** Arrow keys, `Home`/`End`, `Tab`, `Enter`/`Space` and `Esc` all work in the
  popup; every control has a text label and a 2 px focus ring.
- **Manager window.** Create, rename, reorder and delete collections; add apps with a file picker
  or by dragging files, shortcuts, folders or `http(s)` links onto the window; edit an app's name,
  target and arguments; reorder or remove apps.
- **Custom collection icons — images or any icon library.** Use the bundled rocket, choose a
  PNG/ICO/JPG/BMP image, or browse **any** file that contains icons: DLLs, EXEs, CPLs, OCXs, ICLs,
  SCRs (for example `shell32.dll`, `imageres.dll`, `notepad.exe`, or any app's EXE). A file with
  one icon is applied straight away; a file with several opens an icon picker grid. The selected
  icon is saved as a 256 px PNG in LaunchR's data folder. **Use Rocket** returns to the default.
- **Rocket colour and accent colour.** Tint the default rocket icon (drawn from the supplied
  `style/Launchr_icon.svg` vector) using the same swatches as the accent colour: `Default` keeps
  the designed `#C7D4EF` periwinkle, while Sky, Teal, Green, Amber, Coral, Magenta or Violet
  recolour the taskbar button and Manager previews. Accent colours control the popup's
  hover/focus highlights (or `Default` follows the OS theme). Custom/imported icons keep their own
  colours, so the rocket colour swatches are disabled until you return to the rocket.
- **Light, Dark or System theme — switchable in the app.** The Manager's Settings panel has a
  **Theme** choice: **System** (follows the Windows app theme and switches live when Windows
  changes), **Light** or **Dark**. Selecting one applies immediately across every window and is
  saved in `collections.json` (`settings.theme`). Both palettes come from the Sonus Lucis house
  style. (The `--theme` command-line option still pins a theme for a single run.)
- **"Yeah!" launch flourish.** A toggleable "Yeah!" burst pops up from the launched app's tile,
  floats upward, shrinks and fades (default on). The graphic lives at
  `src/LaunchR.App/Assets/yeah_icon.png` (source: `style/yeah!_icon.png`); if the resource is ever
  missing, the app falls back to styled text.
- **Starts on demand — with an optional "Start LaunchR when Windows starts" toggle.** Off by
  default: LaunchR creates **no** startup entry (no Run key, no Startup-folder shortcut, no
  scheduled task). Flip the toggle in **Settings** to register LaunchR in the current user's
  Windows startup (`HKCU\Software\Microsoft\Windows\CurrentVersion\Run`, value `LaunchR` =
  `"<path>\LaunchR.exe" --silent`); turn it off to remove the entry. When Windows starts it,
  LaunchR opens **quietly**: collection taskbar buttons are put in place with no popup and no
  Manager window. No administrator rights are needed, and each launch repairs the path if the EXE
  has moved.
- **Fully offline, single EXE.** Self-contained .NET 10 WPF application — no installer, no runtime
  prerequisite, no network access, no accounts.
- **Your data stays local.** A single human-readable JSON file plus copied icons under
  `%APPDATA%\LaunchR`.
- **Resilient storage.** Atomic writes keep a last-good backup; a damaged `collections.json` is
  moved aside and restored from `collections.bak.json` when possible.

## Install and run

### Requirements

- Windows 11 (x64). Built and tested on Windows 11 with the default taskbar settings.

### Run the published EXE

1. Get `dist\LaunchR.exe` (build it with `scripts\publish.ps1` or download the CI artifact — see
   [Build from source](#build-from-source)). It is a single self-contained file (~59 MB).
2. Double-click **LaunchR.exe**. That's it — no installation or .NET runtime needed.
   - **First run:** creates a default collection called *My Apps* and opens the Manager window so
     you can add apps.
   - **Later runs:** opens the first collection's popup. (For a direct Manager shortcut, run
     `LaunchR.exe --manager`.)
   - **Already running:** starting `LaunchR.exe` again brings the Manager window to the front
     instead of opening a second copy.
3. Optional: put `LaunchR.exe` wherever you like (for example a `Tools` folder), create a
   shortcut to it in your Start menu, or pin that shortcut. Every running collection still gets its
   own separate taskbar button while LaunchR is running.

> LaunchR is not code-signed, so Windows SmartScreen may ask for confirmation the first time you
> run a build you downloaded or copied from another machine.

### Starting with Windows (optional, off by default)

- LaunchR does **not** start with Windows unless you turn on **Start LaunchR when Windows starts**
  in the Manager's **Settings** panel. The toggle is a normal on/off choice: it takes effect
  immediately and is remembered in `collections.json` (`settings.startWithWindows`).
- **On:** LaunchR writes one per-user startup entry, `LaunchR` under
  `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`, containing
  `"<full path>\LaunchR.exe" --silent`. At sign-in Windows starts LaunchR quietly — your collection
  taskbar buttons are ready, but no popup or Manager window appears. The footer shows **Starts
  with Windows** while this is active.
- **Off:** the `LaunchR` Run value is removed and the footer shows **Starts on demand**. Quit a
  running copy from **Exit LaunchR** in the Manager header when you are done.
- The entry points at the executable you were running when you enabled the toggle. If you move
  `LaunchR.exe`, start it once from its new home and the startup command is updated automatically.
- Windows' own **Task Manager → Startup apps** (and Settings → Apps → Startup) will list LaunchR
  too, so you can inspect or disable it there. No administrator rights or scheduled tasks are
  involved.
- To start with Windows by hand instead, create a shortcut to
  `LaunchR.exe --silent` in your Startup folder — the same quiet behaviour applies.

## Usage guide

### Taskbar buttons

- While LaunchR is running, each collection has its own taskbar button showing the collection icon
  and a tooltip like `Internet - 1 running window`.
- **Left-click** a collection's button to open its popup; click it again (or click elsewhere / press
  `Esc`) to close it. Clicking another collection's button switches popups.
- **Right-click → Close window** on a collection only dismisses its popup; LaunchR keeps running.
  Use **Exit LaunchR** in the Manager to quit completely.
- Renaming a collection updates the popup header and Manager immediately; the Windows taskbar
  tooltip keeps the old name until LaunchR is restarted.

### Popup

- Shows a navy header with the *LaunchR* wordmark, the collection name and an **Edit** button that
  opens the Manager for that collection.
- Apps are shown in a wrap grid of up to four columns. Up to five rows are visible at once, then the
  grid scrolls; the popup always stays above the taskbar and within the monitor's work area.
- **Left-click** an app to launch it. On success the popup closes, the app starts, and (if enabled)
  the "Yeah!" graphic rises from the tile's position on screen. If the launch fails, the popup
  stays open with a red error strip explaining why.
- Keyboard: arrow keys move between tiles, `Home`/`End` jump to the first/last tile, `Enter` or
  `Space` launches the focused tile, `Esc` closes the popup.

### Manager window

Open it on first run, from a popup's **Edit** button, by launching `LaunchR.exe --manager`, or by
starting `LaunchR.exe` again while it is already running.

| Area | What you can do |
| --- | --- |
| **Collections** (left) | **New** adds a collection and selects its name for typing; edit the name in the **Name** box (`Enter` or click away to save); **Delete** asks for confirmation; **Up / Down** reorder the list. |
| **Collection** (top right) | **Name** renames the collection. **Choose Icon…** picks an image (PNG, ICO, JPG, BMP) or browses any file with icons (DLL, EXE, CPL, OCX, ICL, SCR, …) and opens an icon picker when there are several; **Use Rocket** returns to the default rocket. **Accent colour** recolours the popup's hover/focus highlights (`Default` follows the OS theme). **Icon colour (rocket)** tints the default rocket icon (`Default` is the designed periwinkle `#C7D4EF`); it is disabled while a custom/imported icon is in use. |
| **Apps** (bottom right) | **Add Apps…** opens a multi-select file picker; you can also drag files, `.lnk` shortcuts, folders or web links onto the Manager window. Select an app row to rename it right away in the inline **Display name** box (`Enter` or click away to save; `Esc` reverts; blank restores the derived default). **Edit…** opens a fuller dialog for display name, target with **Browse…**, and optional arguments. **Remove** deletes the app; **Up / Down** reorder it. Duplicate targets are ignored, and newly added apps are selected so you can name them immediately. |
| **Settings** (left, bottom) | Toggle **Show 'Yeah!' on launch** and **Start LaunchR when Windows starts** (off by default). The startup toggle adds/removes LaunchR's entry in the current user's Windows Run key; when on, sign-in launches it quietly with taskbar buttons only. The footer shows **Starts with Windows** or **Starts on demand**. Choose **Theme: System / Light / Dark** — applies immediately and is saved; System follows the Windows app theme live. |
| **Header** | **New Collection** shortcut, **About** (version, credits, licence, typeface and source URL; close with **Close** or `Esc`) and **Exit LaunchR**. Closing the Manager window (X) only hides it; LaunchR keeps running. |

Supported app targets include `.exe`, `.lnk`, `.bat`, `.cmd`, `.com`, `.msc`, documents, folders
and URLs (`http`, `https`, `mailto`, `ms-settings`, `shell`, …). Targets are launched through the
Windows shell, with the optional arguments appended.

### Choosing a collection icon

1. Select a collection, then choose **Choose Icon…**. The file dialog opens with **All files
   (*.*)** selected as the file type, so nothing is hidden; its filter list also includes *Images,
   icon libraries and programs* (`*.png;*.ico;*.jpg;*.jpeg;*.bmp;*.dll;*.exe;*.cpl;*.ocx;*.icl;*.scr`)
   plus narrower image and library filters. Browse anywhere: `C:\Windows\System32\shell32.dll`,
   `imageres.dll`, `moricons.dll`, a program's `.exe`, a `.cpl` Control Panel applet, third-party
   DLLs, your own icon library, or an image file.
2. **If it is an image** (PNG, ICO, JPG/JPEG or BMP), it is copied in as the collection icon.
3. **If it contains one icon** (for example a typical application EXE), that icon is extracted and
   used immediately as a 256 px PNG.
4. **If it contains several icons** (for example `shell32.dll`), a **Choose an icon from
   \<file\>** dialog opens showing what was found. Click any tile to select it (the first tile is
   selected initially), then click **Use Icon**; **Cancel** or `Esc` leaves the current icon
   unchanged. Up to the first 400 icons in a file are offered; the grid scrolls.
5. **Use Rocket** removes the custom icon (and its copied file) and returns to the tintable vector
   rocket. If a chosen file holds no readable icons, the status line explains that and nothing
   changes.
6. Choosing another icon later replaces the previous one immediately — Manager previews, the
   collection list and the taskbar button all refresh in place without restarting LaunchR.

### About dialog and credits

The **About** button in the Manager header shows the app version and credits: design and app
direction by **Sonus Lucis**, programming **Built with DeepSeek V4.1 Flash 1214 via Opencode**,
the LaunchR rocket/"Yeah!" artwork and house style by Sonus Lucis, the MIT licence, the bundled
Montserrat typeface (SIL OFL 1.1), and the repository URL. The dialog closes with **Close**, `Esc`,
or `Enter`.

**Active links** (underlined, in the accent colour): both **Sonus Lucis** credits open
<https://sonuslucis.com>, and the source line **github.com/sonuslucis-debug/launchr** opens
<https://github.com/sonuslucis-debug/launchr> — each in your default browser.

![LaunchR About dialog — light theme](docs/screenshots/about-light.png)

### Updating, backup and recovery

- **Auto-save:** every change in the Manager is written immediately.
- **Location:** `%APPDATA%\LaunchR\collections.json`, with custom icons in
  `%APPDATA%\LaunchR\icons\`. Use `--data-dir <folder>` for a different location (portable use or
  testing).
- **Backup:** each save keeps the previous file as `collections.bak.json`.
- **Recovery:** if `collections.json` cannot be parsed, LaunchR moves it to
  `collections.corrupt-<timestamp>.json`, restores `collections.bak.json` when it is valid, and
  otherwise starts with a fresh configuration. The Manager's status line reports what happened.

### Command-line options

| Option | Effect |
| --- | --- |
| `--manager` | Start with the Manager window open instead of the first collection's popup. |
| `--silent` | Quiet start: create the collection taskbar buttons only (no popup, no Manager). This is the argument used by the Windows startup entry. |
| `--data-dir <folder>` | Use `<folder>` for `collections.json` and `icons\` instead of `%APPDATA%\LaunchR`. |
| `--theme light\|dark` | Pin the theme for this run, overriding the saved Settings → Theme choice and Windows (handy for screenshots or testing). Choosing a theme in the app clears the pin. |

## Build from source

### Prerequisites

- Windows 11 x64
- [.NET 10 SDK](https://dotnet.microsoft.com/) (only needed to build and test; the published EXE
  is self-contained)

### Commands

```powershell
# Build everything
dotnet build LaunchR.slnx -c Release

# Run from source
dotnet run --project src/LaunchR.App -c Release -- --manager

# Core unit tests (fast, no desktop interaction)
dotnet test tests/LaunchR.Core.Tests/LaunchR.Core.Tests.csproj -c Release

# Automated UI end-to-end tests (drive real taskbar buttons on the interactive desktop)
dotnet test tests/LaunchR.UiTests/LaunchR.UiTests.csproj -c Release

# Self-contained single-file EXE -> dist\LaunchR.exe
powershell -ExecutionPolicy Bypass -File scripts\publish.ps1
```

The
[publish command](scripts/publish.ps1) is equivalent to:

```powershell
dotnet publish src/LaunchR.App/LaunchR.csproj -c Release -r win-x64 --self-contained true `
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true `
  -p:EnableCompressionInSingleFile=true -p:DebugType=None -p:DebugSymbols=false -o dist
```

### Testing notes

- **Unit tests (77):** configuration storage (round-trip, atomic writes, backups, corrupt-file
  recovery, normalisation including `iconColor`, `startWithWindows` and `theme`), theme mode
  normalisation, target/URL handling, accents, rocket colour resolution, icon import rules
  (including extracted PNG data), reorder helpers, and the Windows startup manager (Run value
  quoting/updates/removal, custom value names and command parsing, against an isolated test
  registry key).
- **UI tests (32, FlaUI + UI Automation):** launch the real `LaunchR.exe` with an isolated
  `--data-dir` each time. They cover first-run setup, per-collection taskbar buttons, popup
  anchoring and keyboard navigation, tile launch + marker file + "Yeah!" overlay timing (on and
  off), missing-target inline errors, rename/delete flows, add/edit/reorder/remove apps including
  the real Windows file dialog, inline app display-name editing (used as the popup tile label,
  with blank falling back to the default) and renaming via the Edit App dialog, image icon
  import/reset, rocket colour selection and persistence, the colour swatches being disabled with a
  custom icon, choosing an icon from `shell32.dll` (multi-icon picker with a non-default tile),
  choosing a **second** library icon in the same session and verifying the preview actually
  decodes the new PNG, extracting an icon from a different file (`LaunchR.exe`), cancelling the
  picker, accent and setting persistence, single-instance hand-off, Manager close-hides
  behaviour, the About dialog's version and credits, its Sonus Lucis and GitHub hyperlinks
  (target URLs verified without opening a browser) and closing it with `Esc`, `Enter` or
  **Close**; theme buttons applying Dark/Light immediately, persisting the choice, returning to
  System, and a saved Dark preference being applied at startup; Exit cleanup, opt-in startup:
  default-off leaves the real Run key untouched,
  toggling on writes the quoted `"LaunchR.exe" --silent` value and saves the setting, toggling
  off removes it, a stale startup path is refreshed on launch, and `--silent` creates taskbar
  buttons without showing a popup or the Manager. Startup UI tests use a throw-away HKCU test key
  (via the `LAUNCHR_AUTOSTART_KEY` environment override) so they never modify the real Run key.
  Because they click real taskbar buttons with the mouse, run them locally on an unlocked,
  interactive desktop where the taskbar is visible; they are intentionally not part of the CI job.
- **CI:** GitHub Actions (`.github/workflows/ci.yml`) builds the solution in Release, runs the core
  unit tests, publishes the single-file EXE and uploads it as the `LaunchR-win-x64` artifact.

## Project structure

```
LaunchR.slnx
src/
  LaunchR.Core/            Models, JSON config store, icon store, target helpers, accent palette,
                           rocket colour defaults (RocketColors), theme modes (ThemeModes),
                           Windows startup manager (AutoStartManager)
  LaunchR.App/             WPF application (AssemblyName: LaunchR -> LaunchR.exe)
    App.xaml(.cs)          Startup, single-instance handling, theme selection
    Themes/                Dark.xaml, Light.xaml (house style tokens), Styles.xaml
    Controls/              Wordmark.xaml (Launch + slanted italic R)
    Services/              AppController, WindowIdentity, TaskbarLocator, ScreenGeometry,
                           ThemeService, ShellIconLoader, ImageLoader, AppLauncher, DwmHelper,
                           RocketIconRenderer (vector rocket in any colour), IconLibrary (DLL/EXE icons)
    Windows/               ManagerWindow, CollectionWindow (taskbar button + popup),
                           YeahOverlayWindow
    Assets/                app.ico, launchr_logo.png, yeah_icon.png, Fonts/Montserrat*.otf + OFL.txt
tests/
  LaunchR.Core.Tests/      xUnit unit tests
  LaunchR.UiTests/         FlaUI UI end-to-end tests
docs/screenshots/          README images (manager, popup, About dialog; light and dark)
scripts/publish.ps1        Single-file publish helper
style/                     Original house style CSS, fonts, logo and "Yeah!" artwork from Sonus Lucis
```

## How it works

- **Separate taskbar buttons without separate processes.** Windows 11 groups taskbar buttons by
  AppUserModelID. LaunchR runs one process, but gives every collection window its own per-window
  `System.AppUserModel.ID` (`SonusLucis.LaunchR.Collection.<id>`) and a friendly
  `RelaunchDisplayNameResource` via `SHGetPropertyStoreForWindow`. Windows therefore shows one
  taskbar button per collection, each with its own icon (the window's `Icon`), even when taskbar
  buttons are set to always combine. No taskbar injection, Explorer patching or shell hacks are
  used, which keeps it robust across Windows updates. (Third-party toolbars/deskbands are no
  longer supported in Windows 11, and tray icons were kept only as a fallback idea; they were not
  needed.)
- **A minimized window that becomes a popup.** Each collection window stays minimized between uses
  so its taskbar button persists. Clicking the taskbar button restores it; LaunchR catches that,
  lays out the popup, positions it above the taskbar button (found via UI Automation by its
  `Appid: …` automation id, with a bottom-centre work-area fallback) and focuses the first tile.
  Dismissing minimizes it again. `Close window` is intercepted so it only hides the popup.
- **Theme and style.** The house-style dark and light CSS tokens are ported to XAML
  `ResourceDictionary` files; switching the dictionaries swaps every brush live. Montserrat
  (OFL) is embedded as WPF resources. `ThemeService` resolves the active theme as
  `ForcedTheme (--theme) ?? PreferredTheme (Settings → Theme) ?? Windows app theme`, and the OS
  theme-change event only applies when the preference is **System**. Choosing a theme in Manager
  calls `AppController.TrySetTheme`, which saves `settings.theme`, clears any `--theme` pin and
  applies the dictionary immediately.
- **About links.** The Sonus Lucis credits and repository line are WPF `Hyperlink`s with
  `NavigateUri`; `RequestNavigate` opens the URL through the Windows shell in the default browser
  (`Process.Start` with `UseShellExecute`). The `TextBlock` wrappers keep the same automation ids,
  while each link is exposed as a `Hyperlink` element with its target in `HelpText`.
- **Placement and DPI.** `ScreenGeometry` uses Win32 monitor rectangles and per-monitor DPI
  (`GetDpiForMonitor`) to place popups and the click-through "Yeah!" overlay in physical pixels.
- **"Yeah!" overlay.** A small transparent topmost click-through window (`WS_EX_TRANSPARENT |
  WS_EX_NOACTIVATE | WS_EX_TOOLWINDOW`) shows `yeah_icon.png` starting at the clicked tile's screen
  point, then animates it upward, shrinking and fading out over ~1.15 s. Each launch gets its own
  overlay window.
- **Rocket icon colours.** `RocketIconRenderer` draws the paths from `style/Launchr_icon.svg`
  (navy `#0E3A5B` badge and portholes, rocket fill from the collection's `iconColor` or the default
  `#C7D4EF`) into cached, frozen `RenderTargetBitmap`s per colour and pixel size. Those bitmaps
  become the window/taskbar icon (`Window.Icon` honours per-collection `iconColor`) and the Manager
  and popup previews. Custom icons bypass the renderer and are loaded from the data folder.
- **Icon libraries.** `IconLibrary` counts icons with `ExtractIconEx(path, -1, …)`, then extracts
  individual icons with `PrivateExtractIcons` at the requested pixel size (falling back to
  `ExtractIconEx`'s 32 px icon). Previews are shown at 48 px; the selected icon is extracted at
  256 px (then 64/32 if unavailable), PNG-encoded by WPF, and written by `IconStore.ImportPng`.
  Any file is attempted, so unusual icon-bearing formats work too; files with no readable icons
  are rejected with a status message.
- **Icon refresh.** Custom collection icons are always stored under the same predictable file
  name, so replacing one writes a new file over the old path. `ImageLoader.LoadFile` reads the
  bytes and decodes from a `MemoryStream` rather than a URI; a URI-based `BitmapImage` can return
  WPF's cached previous image for the same path, which previously left the preview/taskbar icon
  stale until restart. Decoding from memory guarantees every wake, notification and Manager
  refresh picks up the newly chosen icon.
- **Display names.** Each `AppEntry.Name` is independent of its target (`TargetInfo.DeriveName`
  only supplies the initial default). The inline Display name box, the Edit App dialog and newly
  added rows all write that field; popup tiles use it as both the visible label (two lines, then
  an ellipsis for unusually long names) and the automation/tooltip name, with the full name in
  the tooltip.
- **Optional Windows startup.** `AutoStartManager` (Core) writes/deletes the `LaunchR` string
  value in `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` as
  `"<Environment.ProcessPath>" --silent`. The Manager toggle calls
  `AppController.TrySetStartWithWindows`, which updates the registry and saves
  `settings.startWithWindows`; failures revert the toggle and show an error. On every start with
  the setting on, the command is rewritten for the current executable path. With `--silent`,
  `AppController.Start` creates the collection windows and hidden Manager handle, then returns
  without opening a popup or the Manager. Re-launching `LaunchR.exe` normally still surfaces the
  Manager through the single-instance message.
- **Readable themed button labels.** The implicit `TextBlock` style deliberately sets no
  `Foreground`; windows supply `Foreground="{DynamicResource TextBrush}"`. Button text therefore
  inherits each button's own style foreground (white `OnAccentBrush` for primary buttons, white
  `HeaderInkBrush` for header buttons, etc.) instead of being overridden by the implicit dark
  `TextBrush` in the light theme.

### Known limitations

- Windows 11 x64 only. Placement code supports multiple monitors and mixed DPI, but the automated
  tests ran on a single 125 %-scaled display.
- The startup entry is per Windows user (HKCU) and points at the executable you ran when enabling
  it; moving the EXE means starting it once from the new location so the path is repaired. If you
  manage the `LaunchR` Run value with other tools while LaunchR is open, re-open the Manager to
  see the refreshed toggle state.
- The icon picker shows up to the first 400 icons of a file; for larger libraries only those are
  offered. Requested 256 px icons are scaled up by Windows when a file only contains smaller sizes.
- Rocket colour tinting applies to the default rocket icon; custom image/library icons keep their
  own colours (the swatches are disabled until **Use Rocket** is pressed).
- Popup tile labels are limited to two lines (about 26 characters); if a display name is still
  too long it ends with an ellipsis, and the full name is available in the tile tooltip. Rename
  the app to a shorter display name to avoid truncation.
- A collection rename does not update the Windows taskbar tooltip until LaunchR restarts (the
  popup header and Manager update immediately).
- Web links share the default browser's icon (no favicon downloading — LaunchR is offline).
- Unsigned test builds may trigger SmartScreen/publisher prompts on other machines.
- No "Start with Windows" option yet (intentionally, per the brief).

## Licence and credits

- **Licence:** [MIT](LICENSE) © 2026 Sonus Lucis.
- **Design and app direction:** Sonus Lucis (logo, rocket vector artwork `style/Launchr_icon.svg`
  and `launchr_logo.png`, "Yeah!" artwork, house style).
- **Code and programming:** Built with DeepSeek V4.1 Flash 1214 via Opencode.
- **Typeface:** [Montserrat](https://fonts.google.com/specimen/Montserrat) by Julieta Ulanovsky
  and contributors, licensed under the SIL Open Font License 1.1. The licence text is bundled at
  `src/LaunchR.App/Assets/Fonts/OFL.txt`.
- **Test dependencies:** xUnit, FlaUI, Microsoft.NET.Test.Sdk and coverlet (via NuGet; not part of
  the shipped app).

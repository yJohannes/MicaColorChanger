# MicaColorChanger

Tiny Windows tray app that covers the desktop behind the icons with a color or
image while the real Windows wallpaper stays set. Mica samples the real wallpaper,
so apps keep their color tint on a desktop that looks different.

## Build and run

- `build.cmd` builds `MicaColorChanger.exe` from `src\*.cs` with the C# compiler included in Windows,
  with `assets\app.ico` as the exe's icon.
- Running the exe turns the cover on, opens the window and adds the tray icon.
  Running it again while it runs only opens the window of the running copy.
- A copy that isn't installed offers to install itself (`src/Installer.cs`). If the app is
  installed, any other copy opens the installed one instead, updating it first when newer
  (a higher version, or the same version with a different, later-built file: so running a fresh
  build updates the installed copy).
  `/installed` (after installing) and `/uninstall` (from Settings > Apps) are the other arguments.
- `MicaColorChanger.exe /tray` (used by Start with Windows) starts without the window.
- Exit MicaColorChanger (tray menu or window) before rebuilding, or the exe is locked.

## Release

- Version: `src/AssemblyInfo.cs` (shown in the exe's details and the How it works dialog).
- Raise it, add a `CHANGELOG.md` section, merge to `main`, push a `vX.Y.Z` tag on `main`.
  `.github/workflows/build.yml` (runs on GitHub) builds pushes to `main` and pull requests; for a
  tag on `main` it checks the tag against `AssemblyInformationalVersion` and publishes a release
  with the exe and the changelog section.
- Text files are CRLF in the working tree (`.gitattributes`).

## Constraints

- C# 5 only: the built-in `csc.exe` rejects newer syntax (`$""`, `?.`, `nameof`, `out var`).
- Keep it one small exe: no NuGet, SDK, project file or files next to the exe. It installs itself
  per user (no admin, no separate installer).
- UI is the tray menu plus the one small window. The only other window is the standard
  Windows file picker; the color picker is built into the window (the old Win32 color
  dialog looked out of place).
- Never change the Windows wallpaper setting. Mica depends on it.
- Idle cost: no CPU beyond the one-second check (which runs only while the cover is on),
  and no full-size images kept in memory.

## Layout

- `src/AssemblyInfo.cs`: name and version.
- `src/Program.cs`: entry point, single instance, tray menu, pickers, memory trimming.
- `src/Cover.cs`: the window between the wallpaper and the icons, and its painting.
- `src/Icons.cs`: the logo, drawn at runtime (tray on/off, window). A dark square (the covered
  desktop) under a frosted pane in the blues of Bloom, Windows 11's dark wallpaper (a Mica window).
- `design/logo/`: `logo.cmd` draws `final.png` (the logo from `Icons.Paint`), `concepts.png` (every
  idea tried, in `Logo.cs`) and `assets\app.ico`. After changing `Icons.cs`, run it, then `build.cmd`.
- `src/MainWindow.cs`, `Toggle.cs`, `FlatButton.cs`, `ColorPicker.cs`, `Theme.cs`:
  the window, drawn in Windows 11 Settings style with a tall (48 px) custom title bar and a
  Mica backdrop; follows light/dark mode, accent color and per-monitor DPI.
- `src/Dialog.cs`: messages (like a bad image) as a WinUI ContentDialog-style card inside the
  window, which is dimmed meanwhile (`Draw.Modal`); there is no separate message box window.
- `src/Draw.cs`: drawing helpers. On Mica every control draws with GDI+ into a premultiplied
  32-bit buffer and copies it to the window, because plain GDI can't draw alpha.
- `src/Text.cs`: text with DirectWrite (as WinUI draws it) through a software Direct2D DC render
  target, called through COM vtables. `Draw.Text`/`Draw.Wrapped` queue text during a paint and
  `Draw.Buffered` draws it last; GDI+ text is the fallback. Fonts: Segoe UI Variable (`Draw.UiFont`).
- `src/Picture.cs`: image loading (EXIF orientation) and fill-and-crop scaling. GDI+ first, then
  WIC (`PresentationCore`, built into .NET; `build.cmd` references it) for WebP, HEIC, AVIF and
  files GDI+ rejects. `Kind` sniffs the real format for the error message.
- `src/Installer.cs`: self-install to `%LOCALAPPDATA%\Programs\Mica Color Changer`, Start menu
  shortcut, Settings > Apps entry (`HKCU\...\Uninstall\MicaColorChanger`), update and uninstall.
- `src/Settings.cs`: `%APPDATA%\MicaColorChanger\settings.txt` with `color=#RRGGBB` and `image=<path>`.
- `src/Startup.cs`: Start with Windows via `HKCU\...\CurrentVersion\Run`.
- `src/Native.cs`: Win32 declarations.

## How it works

`Cover.Attach()` sends Progman the undocumented message `0x052C`, which separates the
wallpaper from the icons, then creates a child window between them:

- **Raised desktop (Windows 11 24H2+)**: Progman has `WS_EX_NOREDIRECTIONBITMAP`.
  The cover is a layered child of Progman, directly below `SHELLDLL_DefView` (the icons).
  Layered child windows need the `supportedOS` entries in `app.manifest`.
- **Older layout**: the cover is a child of the `WorkerW` that follows the
  top-level window containing `SHELLDLL_DefView`.

`Cover.Update()` runs every second while on: it re-attaches after an Explorer restart,
fixes size and z-order, and repaints when the monitor layout changes. Three seconds after
any fresh attach it detaches and attaches once more: without that, Alt+Tab showed the
real wallpaper after an Explorer restart.

Painting: a plain color uses GDI only. With an image, the file is decoded once, a copy is
scaled to each monitor (fill and crop) and the full-size image is released. Windows keeps
showing what was painted, so the per-monitor copies are dropped after 5 seconds; they only
exist so the 3-second re-attach repaints instantly. A missing or unreadable image falls
back to the color.

Single instance: a mutex (`Local\MicaColorChanger`); a second copy finds the hidden message-only
window titled `MicaColorChanger.Ipc` and posts it `WM_APP+1` to show the window. After the window
closes or a picker returns, `WM_APP+2` triggers a GC and a working-set trim, so the idle
app sits around 2 MB.

The tray icon re-adds itself after Explorer restarts (WinForms `NotifyIcon` handles
`TaskbarCreated`).

## Status

Confirmed on Windows 11 (build 26300, single 2880×1800 monitor at 200%):

- [x] Desktop is covered, icons are visible and clickable
- [x] Mica keeps the real wallpaper's color
- [x] Off restores the wallpaper; Exit restores it and removes the tray icon
- [x] Survives an Explorer restart (cover, Alt+Tab and tray icon)
- [x] Color and image pickers, fill-and-crop, fallback to color, settings remembered
- [x] Install, opening the installed copy from another copy, uninstall from Settings > Apps
- [x] Update by running a newer copy
- [ ] Survives a resolution change
- [ ] Covers all monitors, including mixed DPI
- [ ] Older desktop layout (Windows 10, Windows 11 before 24H2)

# Mica Color Changer

Mica Color Changer covers your Windows desktop with a solid color or an image, while your real
wallpaper stays set underneath.

Why: Windows 11 Mica windows take their tint from the wallpaper. With a black wallpaper,
Mica turns flat gray. Mica Color Changer lets you have a black (or any) desktop and still keep
the colorful Mica tint from the wallpaper you actually set.

It is a single exe of about 125 KB that installs itself, with no dependencies and no admin
rights needed. It uses about 2 MB of memory and no CPU while idle.

## Features

- Cover the desktop behind the icons with any color, or an image: JPG, PNG, BMP, GIF, TIFF,
  WebP, and HEIC or AVIF with their Microsoft Store extensions
- Images fill each monitor separately, cropped, never stretched
- Tray icon and a small Windows 11-style window: Start/Stop, color, image, Start with Windows
- Follows light/dark mode, your accent color and display scaling
- Recovers on its own when Explorer restarts

## Use

Download `MicaColorChanger.exe` from the
[Releases page](https://github.com/yJohannes/MicaColorChanger/releases) and run it. The exe isn't signed, so
Windows may show "Windows protected your PC" the first time: choose More info, then Run anyway.

It offers to install itself: it's copied to `%LOCALAPPDATA%\Programs\Mica Color Changer` and
added to the Start menu and to Settings > Apps. Not now runs it from where it is. To update,
download the new version and run it: it replaces the installed one.

The cover turns on and a small window opens. Closing the window keeps Mica Color Changer in
the tray; opening it again from the Start menu brings the window back. The ⓘ button in the
title bar explains how it works.

To change the Mica tint, change the real wallpaper in Settings > Personalization > Background.

Your choices are saved in `%APPDATA%\MicaColorChanger\settings.txt`.

To remove Mica Color Changer, uninstall it in Settings > Apps. That also removes Start with
Windows and your settings. If you didn't install it, choose Quit, turn off Start with Windows
first, then delete the exe and `%APPDATA%\MicaColorChanger`.

## Requirements

Windows 10 (1607 or later) or Windows 11. So far only tested on a recent Windows 11 build with
a single monitor. Mica Color Changer relies on an undocumented Explorer message to draw behind
the desktop icons, so a future Windows update could break it.

## Build

Run `build.cmd`. It uses the C# compiler that ships with Windows (.NET Framework 4.x), so
there is nothing to install.

The logo is drawn in code (`src/Icons.cs`). After changing it, run `design\logo\logo.cmd` to
redraw the preview sheets and `assets\app.ico`, then `build.cmd`.

## Release

1. Raise the version in `src/AssemblyInfo.cs` and add a section for it to `CHANGELOG.md`.
2. Merge to `main`, tag that commit as `v` plus the version (for example `v1.0.0`) and push
   `main` and the tag.

The GitHub workflow (run by GitHub, not locally) builds every push to `main` and every pull
request. For a tag on `main` it checks that the tag matches `AssemblyInfo.cs`, then publishes a
release with `MicaColorChanger.exe` and that version's changelog section as its notes.

## License

MIT, see [LICENSE](LICENSE).

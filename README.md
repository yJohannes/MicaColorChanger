# Mica Color Changer

A black (or any color, or any image) desktop without losing the colorful Mica tint in Windows 11.

![Windows Settings and Mica Color Changer on a black desktop. Settings still has the blue Mica tint of the real wallpaper, Windows 11's dark Bloom.](docs/mica-color-changer.png)

## Why

Mica, the material behind Windows 11 apps, takes its tint from your wallpaper. Set a black
wallpaper and every Mica window turns flat gray.

Mica Color Changer draws a color or image over the desktop, behind the icons, while your real
wallpaper stays set. The desktop looks the way you want, and apps keep the tint of the wallpaper
underneath. To change the tint, change the wallpaper in Settings > Personalization > Background.

- One 125 KB exe, no dependencies, no admin rights
- About 2 MB of memory and no CPU while idle
- Never changes your wallpaper setting
- Fits Windows 11: Mica window, light and dark mode, accent color, display scaling

## Install

Download `MicaColorChanger.exe` from [Releases](https://github.com/yJohannes/MicaColorChanger/releases)
and run it. It isn't signed, so Windows may say "Windows protected your PC": choose More info,
then Run anyway.

It offers to install itself to your user folder, the Start menu and Settings > Apps. To update,
run a newer download. To uninstall, use Settings > Apps.

## Use

- Pick a color, or an image (JPG, PNG, BMP, GIF, TIFF, WebP; HEIC and AVIF with their Microsoft
  Store extensions). Images fill each monitor, cropped, never stretched.
- Start/Stop turns the cover on and off. Closing the window keeps the app in the tray.
- Turn on Start with Windows to keep it on.

## Requirements

Windows 10 (1607 or later) or Windows 11. Tested so far on Windows 11 24H2+ with one monitor.
It relies on an undocumented Explorer message, so a future Windows update could break it.

## Build

Run `build.cmd`. It uses the C# compiler that ships with Windows, so there is nothing to install.
The logo is drawn in `src/Icons.cs`; `design\logo\logo.cmd` redraws its previews and `assets\app.ico`.

To release, raise the version in `src/AssemblyInfo.cs`, add it to `CHANGELOG.md`, and push a
`vX.Y.Z` tag on `main`. The GitHub workflow builds the exe and publishes the release.

## License

MIT, see [LICENSE](LICENSE).

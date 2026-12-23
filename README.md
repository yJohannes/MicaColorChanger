# MicaColorChanger

MicaColorChanger covers your Windows desktop with a solid color or an image, while your real
wallpaper stays set underneath.

Why: Windows 11 Mica windows take their tint from the wallpaper. With a black wallpaper,
Mica turns flat gray. MicaColorChanger lets you have a black (or any) desktop and still keep
the colorful Mica tint from the wallpaper you actually set.

It is a single 45 KB exe with no installer and no dependencies. It uses about 1 MB of
memory and no CPU while idle.

## Features

- Cover the desktop behind the icons with any color, or a JPG, PNG or BMP image
- Images fill each monitor separately, cropped, never stretched
- Tray icon and a small window: On/Off, color, image, Start with Windows
- Follows light/dark mode and your accent color
- Recovers on its own when Explorer restarts

## Use

Run `MicaColorChanger.exe`. The cover turns on and a small window opens; closing it keeps
MicaColorChanger in the tray. Running it again brings the window back.

Your choices are saved in `%APPDATA%\MicaColorChanger\settings.txt`.

To remove MicaColorChanger: turn off Start with Windows, choose Quit in the window (or Exit in
the tray menu), then delete the exe and `%APPDATA%\MicaColorChanger`.

## Build

Run `build.cmd`. It uses the C# compiler that ships with Windows
(.NET Framework 4.x), so there is nothing to install.

## Requirements

Windows 10 (1607 or later) or Windows 11. So far only tested on a recent Windows 11
build with a single monitor. MicaColorChanger relies on an
undocumented Explorer message to draw behind the desktop icons, so a future
Windows update could break it.

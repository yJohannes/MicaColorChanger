using System;
using System.Drawing;
using Microsoft.Win32;

static class Theme
{
    public static bool Dark;
    public static bool Mica; // the window has the Mica backdrop; otherwise Back is painted
    public static Color Back, Card, Border, Fore, Secondary, Stroke, Accent, Knob;
    public static Color Button, ButtonHover, ButtonPressed, ButtonBorder;
    public static Color Subtle, SubtlePressed, Success, Critical;

    // Windows 11 colors; most are translucent so Mica shows through.
    public static void Load()
    {
        Dark = ReadInt(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "AppsUseLightTheme", 1) == 0;
        Back = Argb(255, Dark ? 0x202020 : 0xF3F3F3);
        Card = Dark ? Argb(13, 0xFFFFFF) : Argb(179, 0xFFFFFF);
        Border = Dark ? Argb(26, 0x000000) : Argb(15, 0x000000);
        Fore = Dark ? Argb(255, 0xFFFFFF) : Argb(228, 0x000000);
        Secondary = Dark ? Argb(200, 0xFFFFFF) : Argb(155, 0x000000);
        Stroke = Dark ? Argb(154, 0xFFFFFF) : Argb(155, 0x000000);
        Knob = Argb(255, Dark ? 0x000000 : 0xFFFFFF);
        Button = Dark ? Argb(15, 0xFFFFFF) : Argb(179, 0xFFFFFF);
        ButtonHover = Dark ? Argb(21, 0xFFFFFF) : Argb(128, 0xF9F9F9);
        ButtonPressed = Dark ? Argb(8, 0xFFFFFF) : Argb(77, 0xF9F9F9);
        ButtonBorder = Dark ? Argb(24, 0xFFFFFF) : Argb(30, 0x000000);
        Subtle = Dark ? Argb(15, 0xFFFFFF) : Argb(10, 0x000000);        // hover on a transparent button
        SubtlePressed = Dark ? Argb(11, 0xFFFFFF) : Argb(6, 0x000000);
        Success = Argb(255, Dark ? 0x6CCB5F : 0x0F7B0F);
        Critical = Argb(255, Dark ? 0xFF6B6B : 0xC42B1C);
        Accent = Argb(255, Dark ? 0x60CDFF : 0x005FB8);

        // Accent palette: 8 RGBA colors from lightest to darkest. Windows 11 uses Light 2 in dark mode, Dark 1 in light mode.
        byte[] p = null;
        try
        {
            using (RegistryKey k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Explorer\Accent"))
                if (k != null) p = k.GetValue("AccentPalette") as byte[];
        }
        catch (Exception) { }
        if (p != null && p.Length >= 32)
        {
            int i = Dark ? 4 : 16;
            Accent = Color.FromArgb(p[i], p[i + 1], p[i + 2]);
        }
    }

    // Lets the tray menu follow dark mode (undocumented uxtheme exports, present since Windows 10 1903).
    public static void AllowDarkMenus()
    {
        try { Native.SetPreferredAppMode(1); Native.FlushMenuThemes(); }
        catch (Exception) { }
    }

    static int ReadInt(string key, string name, int fallback)
    {
        try
        {
            using (RegistryKey k = Registry.CurrentUser.OpenSubKey(key))
            {
                object v = k == null ? null : k.GetValue(name);
                return v is int ? (int)v : fallback;
            }
        }
        catch (Exception) { return fallback; }
    }

    static Color Argb(int a, int v) { return Color.FromArgb(a, (v >> 16) & 255, (v >> 8) & 255, v & 255); }
}

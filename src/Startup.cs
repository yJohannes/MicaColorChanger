using System;
using System.Windows.Forms;
using Microsoft.Win32;

// Start with Windows: HKCU\...\CurrentVersion\Run starts the exe with /tray.
static class Startup
{
    const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run", Value = "MicaColorChanger";

    static string Command(string exe) { return "\"" + exe + "\" /tray"; }

    // On when the Run key starts this exe.
    public static bool Enabled
    {
        get { return string.Equals(Read(), Command(Application.ExecutablePath), StringComparison.OrdinalIgnoreCase); }
        set { if (value) Set(Application.ExecutablePath); else Clear(); }
    }

    // On for any copy, such as one run before installing.
    public static bool IsSet { get { return Read() != null; } }

    public static void Set(string exe)
    {
        using (RegistryKey k = Registry.CurrentUser.CreateSubKey(RunKey)) k.SetValue(Value, Command(exe));
    }

    public static void Clear()
    {
        using (RegistryKey k = Registry.CurrentUser.CreateSubKey(RunKey)) k.DeleteValue(Value, false);
    }

    static string Read()
    {
        using (RegistryKey k = Registry.CurrentUser.OpenSubKey(RunKey))
            return k == null ? null : k.GetValue(Value) as string;
    }
}

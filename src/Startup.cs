using System;
using System.Windows.Forms;
using Microsoft.Win32;

static class Startup
{
    const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";

    static string Command { get { return "\"" + Application.ExecutablePath + "\" /tray"; } }

    public static bool Enabled
    {
        get
        {
            using (RegistryKey k = Registry.CurrentUser.OpenSubKey(RunKey))
            {
                string v = k == null ? null : k.GetValue("MicaColorChanger") as string;
                return string.Equals(v, Command, StringComparison.OrdinalIgnoreCase);
            }
        }
        set
        {
            using (RegistryKey k = Registry.CurrentUser.CreateSubKey(RunKey))
            {
                if (value) k.SetValue("MicaColorChanger", Command);
                else k.DeleteValue("MicaColorChanger", false);
            }
        }
    }
}

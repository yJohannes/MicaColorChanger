using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

// The exe installs itself, per user and without admin rights:
// - %LOCALAPPDATA%\Programs\Mica Color Changer\MicaColorChanger.exe
// - a Start menu shortcut
// - an entry in Settings > Apps whose Uninstall runs "MicaColorChanger.exe /uninstall"
// A copy run from anywhere else (say Downloads) opens the installed app instead, updating it
// first if the copy is newer. Not installed, it runs as is and the window offers to install.
static class Installer
{
    const string UninstallKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\MicaColorChanger";

    public static string Folder
    {
        get { return Path.Combine(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs"), Program.Name); }
    }

    public static string Exe { get { return Path.Combine(Folder, "MicaColorChanger.exe"); } }

    static string Shortcut
    {
        get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), Program.Name + ".lnk"); }
    }

    public static bool IsInstalledCopy
    {
        get { return string.Equals(Path.GetFullPath(Application.ExecutablePath), Path.GetFullPath(Exe), StringComparison.OrdinalIgnoreCase); }
    }

    static Version Mine { get { return Assembly.GetExecutingAssembly().GetName().Version; } }

    static Version Installed
    {
        get
        {
            try { return File.Exists(Exe) ? new Version(FileVersionInfo.GetVersionInfo(Exe).FileVersion) : null; }
            catch (Exception) { return null; }
        }
    }

    // For a copy that isn't the installed one: if the app is installed, update it when this copy
    // is newer, then start the installed app with the same arguments. True if this copy should exit.
    public static bool HandOff(string[] args)
    {
        Version installed = Installed;
        if (installed == null) return false;
        if (Newer(installed) && !Install(true)) return false; // couldn't update: run this copy instead
        try { Process.Start(Exe, Quote(args)); return true; }
        catch (Exception) { return false; }
    }

    // A higher version, or the same version built later (a new build while developing; release
    // downloads of one version are identical, so they just open the installed app).
    static bool Newer(Version installed)
    {
        if (Mine != installed) return Mine > installed;
        try
        {
            string me = Application.ExecutablePath;
            if (File.GetLastWriteTimeUtc(me) <= File.GetLastWriteTimeUtc(Exe)) return false;
            byte[] a = File.ReadAllBytes(me), b = File.ReadAllBytes(Exe);
            if (a.Length != b.Length) return true;
            for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return true;
            return false;
        }
        catch (Exception) { return false; }
    }

    // Copies this exe into place, adds the Start menu shortcut and the Settings > Apps entry, and
    // moves Start with Windows to the installed exe. stop: first ask the running app to exit
    // (an update started before this copy runs; never from the running app itself).
    public static bool Install(bool stop)
    {
        try
        {
            if (stop) StopRunning();
            Directory.CreateDirectory(Folder);
            for (int i = 0; ; i++) // the stopped app may hold the file a moment longer
            {
                try { File.Copy(Application.ExecutablePath, Exe, true); break; }
                catch (IOException) { if (i == 20) throw; Thread.Sleep(100); }
            }
            Register();
            CreateShortcut();
            if (Startup.IsSet) Startup.Set(Exe);
            return true;
        }
        catch (Exception) { return false; }
    }

    // Run by Settings > Apps. Settings has already asked the user, so nothing is shown.
    public static void Uninstall()
    {
        StopRunning();
        Startup.Clear();
        try { File.Delete(Shortcut); } catch (Exception) { }
        try { Registry.CurrentUser.DeleteSubKeyTree(UninstallKey, false); } catch (Exception) { }
        try { Directory.Delete(Settings.Folder, true); } catch (Exception) { }
        // This exe is running from the folder, so a hidden cmd removes it once this copy has exited.
        try
        {
            ProcessStartInfo p = new ProcessStartInfo("cmd.exe",
                "/c ping -n 3 127.0.0.1 >nul & rd /s /q \"" + Folder + "\"");
            p.CreateNoWindow = true;
            p.WindowStyle = ProcessWindowStyle.Hidden;
            p.UseShellExecute = false;
            p.WorkingDirectory = Path.GetTempPath(); // not inside the folder it removes
            Process.Start(p);
        }
        catch (Exception) { }
    }

    // Asks a running copy to exit and waits until it has (it holds the single-instance mutex).
    static void StopRunning()
    {
        IntPtr h = Native.FindWindowEx(Native.HWND_MESSAGE, IntPtr.Zero, null, Program.IpcTitle);
        if (h == IntPtr.Zero) return;
        Native.PostMessage(h, Program.WM_EXIT, IntPtr.Zero, IntPtr.Zero);
        for (int i = 0; i < 50; i++)
        {
            try { using (Mutex.OpenExisting(Program.MutexName)) { } }
            catch (WaitHandleCannotBeOpenedException) { return; }
            catch (Exception) { return; }
            Thread.Sleep(100);
        }
    }

    static void Register()
    {
        using (RegistryKey k = Registry.CurrentUser.CreateSubKey(UninstallKey))
        {
            FileVersionInfo v = FileVersionInfo.GetVersionInfo(Exe);
            k.SetValue("DisplayName", Program.Name);
            k.SetValue("DisplayVersion", v.ProductVersion);
            k.SetValue("Publisher", "yJohannes");
            k.SetValue("DisplayIcon", Exe + ",0");
            k.SetValue("InstallLocation", Folder);
            k.SetValue("UninstallString", "\"" + Exe + "\" /uninstall");
            k.SetValue("QuietUninstallString", "\"" + Exe + "\" /uninstall");
            k.SetValue("InstallDate", DateTime.Now.ToString("yyyyMMdd"));
            k.SetValue("EstimatedSize", (int)((new FileInfo(Exe).Length + 1023) / 1024), RegistryValueKind.DWord);
            k.SetValue("NoModify", 1, RegistryValueKind.DWord);
            k.SetValue("NoRepair", 1, RegistryValueKind.DWord);
        }
    }

    static void CreateShortcut()
    {
        IShellLinkW link = (IShellLinkW)new ShellLink();
        try
        {
            link.SetPath(Exe);
            link.SetWorkingDirectory(Folder);
            link.SetDescription("Cover the desktop with a color or image while Mica keeps the wallpaper's tint");
            ((IPersistFile)link).Save(Shortcut, true);
        }
        finally { Marshal.ReleaseComObject(link); }
    }

    static string Quote(string[] args)
    {
        StringBuilder s = new StringBuilder();
        foreach (string a in args) s.Append(s.Length > 0 ? " " : "").Append('"').Append(a).Append('"');
        return s.ToString();
    }

    [ComImport, Guid("00021401-0000-0000-C000-000000000046")] class ShellLink { }

    [ComImport, InterfaceType(ComInterfaceType.InterfaceIsIUnknown), Guid("000214F9-0000-0000-C000-000000000046")]
    interface IShellLinkW
    {
        void GetPath([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder file, int max, IntPtr data, int flags);
        void GetIDList(out IntPtr list);
        void SetIDList(IntPtr list);
        void GetDescription([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder name, int max);
        void SetDescription([MarshalAs(UnmanagedType.LPWStr)] string name);
        void GetWorkingDirectory([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder dir, int max);
        void SetWorkingDirectory([MarshalAs(UnmanagedType.LPWStr)] string dir);
        void GetArguments([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder args, int max);
        void SetArguments([MarshalAs(UnmanagedType.LPWStr)] string args);
        void GetHotkey(out short key);
        void SetHotkey(short key);
        void GetShowCmd(out int cmd);
        void SetShowCmd(int cmd);
        void GetIconLocation([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder path, int max, out int index);
        void SetIconLocation([MarshalAs(UnmanagedType.LPWStr)] string path, int index);
        void SetRelativePath([MarshalAs(UnmanagedType.LPWStr)] string path, int reserved);
        void Resolve(IntPtr hwnd, int flags);
        void SetPath([MarshalAs(UnmanagedType.LPWStr)] string file);
    }

    [ComImport, InterfaceType(ComInterfaceType.InterfaceIsIUnknown), Guid("0000010b-0000-0000-C000-000000000046")]
    interface IPersistFile
    {
        void GetClassID(out Guid id);
        [PreserveSig] int IsDirty();
        void Load([MarshalAs(UnmanagedType.LPWStr)] string file, int mode);
        void Save([MarshalAs(UnmanagedType.LPWStr)] string file, [MarshalAs(UnmanagedType.Bool)] bool remember);
        void SaveCompleted([MarshalAs(UnmanagedType.LPWStr)] string file);
        void GetCurFile([MarshalAs(UnmanagedType.LPWStr)] out string file);
    }
}

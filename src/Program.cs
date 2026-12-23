using System;
using System.IO;
using System.Threading;
using System.Windows.Forms;

static class Program
{
    public const int WM_SHOW = 0x8001; // WM_APP + 1: a second copy asks us to show the window
    public const int WM_TRIM = 0x8002; // WM_APP + 2: release memory once the window is gone
    public const int WM_EXIT = 0x8003; // WM_APP + 3: an update or uninstall asks us to quit
    public const string IpcTitle = "MicaColorChanger.Ipc";
    public const string MutexName = @"Local\MicaColorChanger";
    public const string Name = "Mica Color Changer"; // shown to users; files and settings use MicaColorChanger

    static Cover cover = new Cover();
    static System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer();
    static NotifyIcon tray;
    static MenuItem onItem, removeItem, startupItem;
    static MainWindow window; // null while closed
    static Ipc ipc;
    static Mutex single;
    static bool on, dialogOpen;

    public static bool IsOn { get { return on; } }

    [STAThread]
    static void Main(string[] args)
    {
        // "/tray" is used by Start with Windows: no window, and nothing to do if already running.
        // "/installed": just installed by another copy, say so. "/uninstall": from Settings > Apps.
        bool quiet = Has(args, "/tray"), installed = Has(args, "/installed");
        if (Has(args, "/uninstall")) { Installer.Uninstall(); return; }
        if (!Installer.IsInstalledCopy && Installer.HandOff(args)) return;

        bool first;
        using (single = new Mutex(true, MutexName, out first))
        {
            if (!first) { if (!quiet) ShowRunningCopy(); return; }

            Settings.Load();
            Theme.AllowDarkMenus();
            Theme.Load();
            Icons.Load();
            ipc = new Ipc();

            timer.Interval = 1000;
            timer.Tick += delegate { cover.Update(); };

            MenuItem open = new MenuItem("Open " + Name, delegate { ShowMain(); });
            open.DefaultItem = true;
            onItem = new MenuItem("On", delegate { SetOn(!on); });
            removeItem = new MenuItem("Remove image", delegate { RemoveImage(); });
            startupItem = new MenuItem("Start with Windows", delegate { SetStartup(!Startup.Enabled); });
            ContextMenu menu = new ContextMenu(new MenuItem[] {
                open, new MenuItem("-"), onItem, new MenuItem("-"),
                new MenuItem("Choose color\u2026", delegate { ChooseColor(); }),
                new MenuItem("Choose image\u2026", delegate { ChooseImage(null); }),
                removeItem, new MenuItem("-"), startupItem, new MenuItem("-"),
                new MenuItem("Exit", delegate { Exit(); }) });
            menu.Popup += delegate
            {
                onItem.Checked = on;
                removeItem.Visible = Settings.ImagePath.Length > 0;
                startupItem.Checked = Startup.Enabled;
            };

            // NotifyIcon re-adds itself when Explorer restarts (TaskbarCreated).
            tray = new NotifyIcon();
            tray.ContextMenu = menu;
            tray.MouseClick += delegate(object s, MouseEventArgs e) { if (e.Button == MouseButtons.Left) ShowMain(); };
            SetOn(true);
            tray.Visible = true;
            if (quiet) Trim();
            else
            {
                ShowMain();
                if (installed)
                    window.ShowMessage("Installed",
                        Name + " is in the Start menu now, and you can uninstall it in Settings > Apps. " +
                        "You can delete the file you downloaded.");
                else if (!Installer.IsInstalledCopy)
                    window.Ask("Install " + Name + "?",
                        "It's copied to your user folder and added to the Start menu and to Settings > Apps, " +
                        "where you can uninstall it. No admin rights needed.\n\nNot now runs it from where it is.",
                        "Install", "Not now", Install);
            }

            Application.Run();
        }
    }

    static bool Has(string[] args, string flag)
    {
        foreach (string a in args) if (string.Equals(a, flag, StringComparison.OrdinalIgnoreCase)) return true;
        return false;
    }

    // Installs this copy, then quits it and starts the installed one, which takes over.
    static void Install()
    {
        if (!Installer.Install(false))
        {
            window.ShowMessage("Couldn't install", Name + " couldn't be copied to " + Installer.Folder + ". It keeps running from where it is.");
            return;
        }
        Exit();
        single.ReleaseMutex(); // let the installed copy start as the only one
        try { System.Diagnostics.Process.Start(Installer.Exe, "/installed"); }
        catch (Exception) { }
    }

    static void ShowRunningCopy()
    {
        for (int i = 0; i < 50; i++) // the first copy may still be starting
        {
            IntPtr h = Native.FindWindowEx(Native.HWND_MESSAGE, IntPtr.Zero, null, IpcTitle);
            if (h != IntPtr.Zero)
            {
                Native.AllowSetForegroundWindow(-1); // ASFW_ANY: let it bring its window to the front
                Native.PostMessage(h, WM_SHOW, IntPtr.Zero, IntPtr.Zero);
                return;
            }
            Thread.Sleep(100);
        }
    }

    public static void SetOn(bool value)
    {
        on = value;
        if (on) { cover.Update(); timer.Start(); }
        else { timer.Stop(); cover.Off(); }
        tray.Icon = on ? Icons.On : Icons.Off;
        tray.Text = Name + (on ? ": on" : ": off");
        if (window != null) window.Sync();
    }

    // The tray menu's Choose color: the picker is in the window.
    public static void ChooseColor()
    {
        ShowMain();
        window.OpenColor();
    }

    // final is false while dragging in the picker: then nothing is saved, and an image
    // (which only shows the color through transparent parts) isn't re-rendered.
    public static void SetColor(System.Drawing.Color c, bool final)
    {
        Settings.Color = c;
        if (final) Settings.Save();
        if (final || Settings.ImagePath.Length == 0) cover.Repaint();
        if (window == null) return;
        if (final) window.Sync();
        else window.ShowColor(c); // mid-drag: update only what shows the color
    }

    public static void ChooseImage(IWin32Window owner)
    {
        if (dialogOpen) return;
        dialogOpen = true;
        try
        {
            using (OpenFileDialog d = new OpenFileDialog())
            {
                d.Title = "Choose an image";
                d.Filter = Picture.Filter;
                string dir = "";
                try { if (Settings.ImagePath.Length > 0) dir = Path.GetDirectoryName(Settings.ImagePath); }
                catch (Exception) { }
                d.InitialDirectory = Directory.Exists(dir) ? dir : Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);
                if (d.ShowDialog(owner) != DialogResult.OK) return;
                if (!Picture.CanRead(d.FileName))
                {
                    ShowMain(); // the message is shown in the window, also when chosen from the tray
                    window.ShowMessage("Can't open this image", WhyUnreadable(d.FileName));
                    return;
                }
                Settings.ImagePath = d.FileName;
                Changed();
            }
        }
        finally { dialogOpen = false; Trim(); }
    }

    // Names what the file really is when that explains it: a .jpg is often WebP, HEIC or AVIF,
    // which need a decoder from the Microsoft Store if Windows doesn't have one yet.
    static string WhyUnreadable(string path)
    {
        string file = "\u201C" + Path.GetFileName(path) + "\u201D", kind = Picture.Kind(path);
        string store = kind == "HEIC" ? "HEIF Image Extensions" : kind == "AVIF" ? "AV1 Video Extension" : kind == "WebP" ? "Webp Image Extensions" : null;
        if (store != null)
            return file + " is a " + kind + " image, and Windows can't open " + kind + " images yet. " +
                "Install " + store + " from the Microsoft Store, then choose it again.";
        if (kind != null)
            return file + " is a " + kind + " image, but it seems damaged or uses a variant Windows can't read.";
        return Name + " can't read " + file + ". Choose a JPG, PNG, BMP, GIF, TIFF, WebP, HEIC or AVIF image.";
    }

    public static void RemoveImage()
    {
        Settings.ImagePath = "";
        Changed();
    }

    static void Changed()
    {
        Settings.Save();
        cover.Repaint();
        if (window != null) window.Sync();
    }

    public static void SetStartup(bool value)
    {
        Startup.Enabled = value;
        if (window != null) window.Sync();
    }

    public static void ShowMain()
    {
        if (window == null)
        {
            window = new MainWindow();
            window.FormClosed += delegate { window = null; Trim(); };
            window.Show();
        }
        else if (window.WindowState == FormWindowState.Minimized)
            window.WindowState = FormWindowState.Normal;
        window.Activate();
    }

    // Runs after pending messages, so a closed window has been disposed by then.
    public static void Trim() { if (ipc != null) Native.PostMessage(ipc.Handle, WM_TRIM, IntPtr.Zero, IntPtr.Zero); }

    public static void FreeMemory()
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
        Native.SetProcessWorkingSetSize(Native.GetCurrentProcess(), (IntPtr)(-1), (IntPtr)(-1));
    }

    public static void Exit()
    {
        timer.Stop();
        cover.Off();
        tray.Visible = false;
        tray.Dispose();
        if (window != null) window.Close();
        Application.ExitThread();
    }
}

// Hidden message-only window that a second copy finds and posts WM_SHOW to.
class Ipc : NativeWindow
{
    public Ipc()
    {
        CreateParams cp = new CreateParams();
        cp.Caption = Program.IpcTitle;
        cp.Parent = Native.HWND_MESSAGE;
        CreateHandle(cp);
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == Program.WM_SHOW) Program.ShowMain();
        else if (m.Msg == Program.WM_TRIM) Program.FreeMemory();
        else if (m.Msg == Program.WM_EXIT) Program.Exit();
        else base.WndProc(ref m);
    }
}

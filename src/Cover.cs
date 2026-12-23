using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

// The window between the wallpaper and the desktop icons, filled with the chosen color or image.
class Cover : NativeWindow
{
    IntPtr parent, iconView;
    bool raised;
    int refreshIn; // ticks until a fresh attach is redone once
    string monitors; // monitor layout the cover was painted for

    // The image scaled to each monitor. Windows keeps showing what was painted, so this
    // is only kept for a few seconds, enough to repaint instantly when the cover is re-attached.
    Bitmap[] cache;
    Point[] cacheAt; // screen position of each monitor
    int cacheTtl;    // ticks until the cache is dropped

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == 0x000F) // WM_PAINT
        {
            Native.PAINTSTRUCT ps;
            IntPtr dc = Native.BeginPaint(m.HWnd, out ps);
            try { Paint(dc); }
            catch (Exception) { DropCache(); FillColor(dc); } // e.g. an image too large to scale
            Native.EndPaint(m.HWnd, ref ps);
            m.Result = IntPtr.Zero;
            return;
        }
        if (m.Msg == 0x0014) { m.Result = (IntPtr)1; return; } // WM_ERASEBKGND
        base.WndProc(ref m);
    }

    // Attaches the window, and re-attaches it if Explorer restarts or the screen size changes.
    public void Update()
    {
        if (Handle != IntPtr.Zero && !Native.IsWindow(Handle)) ReleaseHandle();
        if (Handle == IntPtr.Zero)
        {
            if (!Attach()) return;
            refreshIn = 3;
        }
        else if (refreshIn > 0 && --refreshIn == 0)
        {
            // Some views, such as Alt+Tab, keep showing the wallpaper until the cover is
            // removed with a desktop repaint and attached again (seen after Explorer restarts).
            Detach();
            if (!Attach()) return;
        }

        Native.RECT want, have;
        Native.GetClientRect(parent, out want);
        Native.GetClientRect(Handle, out have);
        bool sizeOk = want.Right == have.Right && want.Bottom == have.Bottom;
        bool orderOk = !raised || Native.GetWindow(iconView, 2) == Handle; // GW_HWNDNEXT
        if (!sizeOk || !orderOk)
            Native.SetWindowPos(Handle, raised ? iconView : IntPtr.Zero, 0, 0, want.Right, want.Bottom, 0x0010 | 0x0040); // NOACTIVATE, SHOW

        string layout = Native.MonitorKey();
        bool moved = layout != monitors;
        if (moved) { monitors = layout; DropCache(); }
        if (!sizeOk || moved) Native.InvalidateRect(Handle, IntPtr.Zero, false);
        if (cacheTtl > 0 && --cacheTtl == 0) DropCache();
    }

    // Call after the color or image changes.
    public void Repaint()
    {
        DropCache();
        if (Handle != IntPtr.Zero) Native.InvalidateRect(Handle, IntPtr.Zero, false);
    }

    public void Off()
    {
        Detach();
        DropCache();
    }

    void Paint(IntPtr dc)
    {
        if (cache == null && Settings.ImagePath.Length > 0) Render();
        if (cache == null) { FillColor(dc); return; }

        Native.RECT win;
        Native.GetWindowRect(Handle, out win);
        using (Graphics g = Graphics.FromHdc(dc))
        {
            g.CompositingMode = System.Drawing.Drawing2D.CompositingMode.SourceCopy;
            g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.NearestNeighbor; // same size: copy pixels
            for (int i = 0; i < cache.Length; i++)
                g.DrawImage(cache[i], new Rectangle(cacheAt[i].X - win.Left, cacheAt[i].Y - win.Top, cache[i].Width, cache[i].Height),
                    0, 0, cache[i].Width, cache[i].Height, GraphicsUnit.Pixel);
        }
        cacheTtl = 5;
    }

    // Decodes the image once and scales a copy to each monitor; the full-size image is released at once.
    void Render()
    {
        using (Image img = Picture.Load(Settings.ImagePath))
        {
            if (img == null) return; // missing or unreadable: the color is used
            List<Native.RECT> mons = Native.Monitors();
            Bitmap[] b = new Bitmap[mons.Count];
            Point[] at = new Point[mons.Count];
            for (int i = 0; i < b.Length; i++)
            {
                Native.RECT r = mons[i];
                at[i] = new Point(r.Left, r.Top);
                b[i] = Picture.Fill(img, new Size(r.Right - r.Left, r.Bottom - r.Top), Settings.Color);
            }
            cache = b;
            cacheAt = at;
        }
    }

    void FillColor(IntPtr dc)
    {
        Native.RECT r;
        Native.GetClientRect(Handle, out r);
        IntPtr brush = Native.CreateSolidBrush(ColorTranslator.ToWin32(Settings.Color));
        Native.FillRect(dc, ref r, brush);
        Native.DeleteObject(brush);
    }

    void DropCache()
    {
        cacheTtl = 0;
        if (cache == null) return;
        foreach (Bitmap b in cache) b.Dispose();
        cache = null;
        Program.Trim();
    }

    void Detach()
    {
        if (Handle != IntPtr.Zero)
        {
            if (Native.IsWindow(Handle)) DestroyHandle();
            else ReleaseHandle();
        }
        if (Native.IsWindow(parent))
            Native.RedrawWindow(parent, IntPtr.Zero, IntPtr.Zero, 0x0001 | 0x0004 | 0x0080); // invalidate, erase, children
    }

    bool Attach()
    {
        IntPtr progman = Native.FindWindow("Progman", null);
        if (progman == IntPtr.Zero) return false;

        // Ask Explorer to split the wallpaper from the icons.
        IntPtr ignored;
        Native.SendMessageTimeout(progman, 0x052C, (IntPtr)0xD, (IntPtr)1, 0, 1000, out ignored);

        // Windows 11 24H2 and later: icons and wallpaper are both children of Progman.
        raised = (Native.GetWindowLong(progman, -20) & 0x00200000) != 0; // WS_EX_NOREDIRECTIONBITMAP
        parent = IntPtr.Zero;
        iconView = IntPtr.Zero;
        if (raised)
        {
            iconView = Native.FindWindowEx(progman, IntPtr.Zero, "SHELLDLL_DefView", null);
            if (iconView != IntPtr.Zero) parent = progman;
        }
        else
        {
            // Earlier versions: the wallpaper is the WorkerW right after the window that holds the icons.
            Native.EnumWindows(delegate(IntPtr top, IntPtr l)
            {
                if (Native.FindWindowEx(top, IntPtr.Zero, "SHELLDLL_DefView", null) != IntPtr.Zero)
                    parent = Native.FindWindowEx(IntPtr.Zero, top, "WorkerW", null);
                return true;
            }, IntPtr.Zero);
        }
        if (parent == IntPtr.Zero) return false;

        CreateParams cp = new CreateParams();
        cp.Caption = "MicaColorChanger";
        cp.Parent = parent;
        cp.Style = 0x40000000;               // WS_CHILD
        cp.ExStyle = 0x08000000;             // WS_EX_NOACTIVATE
        if (raised) cp.ExStyle |= 0x00080000; // WS_EX_LAYERED
        CreateHandle(cp);
        if (raised) Native.SetLayeredWindowAttributes(Handle, 0, 255, 2); // opaque
        return true;
    }
}

using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

// The small window: Windows 11 Settings style with Mica and a tall title bar that holds
// the Start/Stop button, the centered name and the close button. Follows light/dark mode
// and each monitor's DPI.
class MainWindow : Form
{
    class Row
    {
        public string Title, Subtitle;
        public Control[] Controls; // placed right to left
        public Control Panel;      // shown below the row when it is expanded
        public Rectangle Card;
        public Row(string title, params Control[] controls) { Title = title; Controls = controls; }
    }

    const int TitleH = 48, CloseW = 46; // tall title bar, at 96 DPI
    static readonly string HowItWorks = "MicaColorChanger covers your desktop with the color or image you choose here. " +
        "Your real wallpaper stays set in Windows underneath it.\n\n" +
        "Mica in your apps takes its tint from that real wallpaper. To change the tint, change the wallpaper " +
        "in Settings > Personalization > Background.\n\nVersion " + Application.ProductVersion;

    Toggle startupToggle = new Toggle();
    FlatButton power = new FlatButton(), colorButton = new FlatButton(), chooseButton = new FlatButton(), removeButton = new FlatButton(), quitButton = new FlatButton(), infoButton = new FlatButton();
    ColorPicker picker = new ColorPicker();
    Row colorRow, imageRow;
    Row[] rows;
    Rectangle hintRect;
    Dialog dialog; // the open message, or null
    Font small, caption;
    int dpi = 96, rowH;
    bool active, closeHover, closePressed, colorOpen;

    public MainWindow()
    {
        Text = Program.Name;
        Icon = Icons.App;
        FormBorderStyle = FormBorderStyle.FixedSingle;
        ControlBox = false; // the close button is drawn in the title bar
        AutoScaleMode = AutoScaleMode.None; // scaled by Relayout for each monitor's DPI
        StartPosition = FormStartPosition.Manual;
        KeyPreview = true;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.Opaque | ControlStyles.ResizeRedraw, true);

        colorRow = new Row("Desktop color", colorButton);
        colorRow.Panel = picker;
        imageRow = new Row("Desktop image", chooseButton, removeButton);
        rows = new Row[] { colorRow, imageRow, new Row("Start with Windows", startupToggle) };

        power.Subtle = true;
        power.GlyphSize = 20;
        startupToggle.AccessibleName = "Start with Windows";
        colorButton.AccessibleName = "Show color picker";
        chooseButton.Text = "Choose\u2026";
        chooseButton.AccessibleName = "Choose image";
        removeButton.Text = "Remove";
        removeButton.AccessibleName = "Remove image";
        quitButton.Text = "Quit";
        quitButton.OnWindow = true;
        quitButton.AccessibleName = "Quit: remove the cover and the tray icon";
        infoButton.Caption = true;
        infoButton.Glyph = FlatButton.Glyphs.Info;
        infoButton.GlyphSize = 16;
        infoButton.AccessibleName = "How it works";

        power.Click += delegate { Program.SetOn(!Program.IsOn); };
        startupToggle.Changed += delegate { Program.SetStartup(startupToggle.On); };
        colorButton.Click += delegate { ToggleColor(); };
        picker.ColorChanged += delegate(Color c, bool final) { Program.SetColor(c, final); };
        chooseButton.Click += delegate { Program.ChooseImage(this); };
        removeButton.Click += delegate { Program.RemoveImage(); };
        quitButton.Click += delegate { Program.Exit(); };
        infoButton.Click += delegate { ShowMessage("How it works", HowItWorks); };

        Control[] tabOrder = { power, infoButton, colorButton, picker, removeButton, chooseButton, startupToggle, quitButton };
        for (int i = 0; i < tabOrder.Length; i++) tabOrder[i].TabIndex = i;
        Controls.AddRange(tabOrder);

        Sync();
        Screen screen = Screen.FromPoint(Cursor.Position);
        Relayout(Native.DpiOf(screen));
        // Centered across, and nearer the top: a quarter of the free height above, the rest below.
        Rectangle wa = screen.WorkingArea;
        Location = new Point(wa.X + (wa.Width - Width) / 2, wa.Y + Math.Max(0, wa.Height - Height) / 4);
    }

    public void Sync()
    {
        bool on = Program.IsOn;
        power.Text = on ? "Stop" : "Start";
        power.AccessibleName = on ? "Stop the cover" : "Start the cover";
        power.Glyph = on ? FlatButton.Glyphs.Stop : FlatButton.Glyphs.Play;
        power.GlyphColor = on ? Color.IndianRed : Color.LimeGreen;
        infoButton.GlyphColor = Theme.Fore;
        infoButton.Invalidate();
        power.Invalidate();
        startupToggle.On = Startup.Enabled;
        colorButton.Swatch = Settings.Color;
        picker.Color = Settings.Color;
        colorRow.Subtitle = Settings.Hex(Settings.Color);
        string path = Settings.ImagePath;
        removeButton.Visible = path.Length > 0;
        if (path.Length == 0) imageRow.Subtitle = "None";
        else if (File.Exists(path)) imageRow.Subtitle = Path.GetFileName(path);
        else imageRow.Subtitle = Path.GetFileName(path) + " not found, using the color";
        Invalidate();
    }

    // While dragging in the picker: only the swatch and the hex text change.
    public void ShowColor(Color c)
    {
        colorButton.Swatch = c;
        colorRow.Subtitle = Settings.Hex(c);
        Invalidate(new Rectangle(colorRow.Card.X, colorRow.Card.Y, colorRow.Card.Width, rowH));
    }

    int S(int v) { return (v * dpi + 48) / 96; }

    void ToggleColor()
    {
        colorOpen = !colorOpen;
        Relayout(dpi);
    }

    // Used by the tray menu's Choose color.
    public void OpenColor()
    {
        if (!colorOpen) ToggleColor();
        picker.Focus();
    }

    Rectangle CloseRect { get { return new Rectangle(ClientSize.Width - S(CloseW), 0, S(CloseW), S(TitleH)); } }

    void Relayout(int newDpi)
    {
        dpi = newDpi;
        Font = Draw.UiFont(14f * dpi / 96f, FontStyle.Regular);
        small = Draw.UiFont(12f * dpi / 96f, FontStyle.Regular);
        caption = Draw.UiFont(13f * dpi / 96f, FontStyle.Bold);

        int width = S(400), pad = S(16), gap = S(4);
        rowH = S(60);
        int y = S(TitleH) + S(4);
        foreach (Row row in rows)
        {
            row.Card = new Rectangle(pad, y, width - 2 * pad, rowH);
            if (row.Panel != null)
            {
                bool open = row.Panel == picker && colorOpen;
                row.Panel.Visible = open;
                if (open)
                {
                    picker.Dpi = dpi;
                    int pw = row.Card.Width - S(32);
                    row.Panel.Bounds = new Rectangle(row.Card.X + S(13), y + rowH + S(1), pw + S(6), ColorPicker.HeightFor(pw + S(6), dpi));
                    row.Card.Height += row.Panel.Height + S(14);
                }
            }
            int right = row.Card.Right - S(16); // where the next control's visible edge goes
            foreach (Control c in row.Controls)
            {
                // Each control keeps a margin around its visible shape for the focus ring.
                int margin;
                Toggle t = c as Toggle;
                FlatButton b = c as FlatButton;
                if (t != null)
                {
                    t.Dpi = dpi;
                    margin = S(5);
                    t.Size = new Size(S(96), S(32));
                }
                else
                {
                    b.Dpi = dpi;
                    margin = S(3);
                    b.Size = b.IsSwatch
                        ? new Size(S(44) + 2 * margin, S(30) + 2 * margin)
                        : new Size(Math.Max(S(80), TextRenderer.MeasureText(b.Text, Font).Width + S(24)) + 2 * margin, S(32) + 2 * margin);
                }
                c.Location = new Point(right + margin - c.Width, row.Card.Y + (rowH - c.Height) / 2);
                right = c.Left + margin - S(8);
            }
            y += row.Card.Height + gap;
        }

        // Start/Stop at the top left of the title bar, as far from the top edge as from the left,
        // as wide as the longer of its two labels. The 20 px glyph has 9 px on every side, and
        // the text as much after it. The control is 3 px larger all round for the focus ring.
        power.Dpi = dpi;
        int textW = Math.Max(TextRenderer.MeasureText("Start", Font).Width, TextRenderer.MeasureText("Stop", Font).Width);
        int fm = S(3), visibleH = S(9) + S(20) + S(9), edge = (S(TitleH) - visibleH) / 2;
        power.Bounds = new Rectangle(edge - fm, edge - fm, S(9) + S(20) + S(9) + textW + S(9) + 2 * fm, visibleH + 2 * fm);

        // How it works: left of the close button and the same size.
        infoButton.Dpi = dpi;
        infoButton.Bounds = new Rectangle(width - 2 * S(CloseW), 0, S(CloseW), S(TitleH));

        // Footer: Quit at the right, lined up with the cards' right edge, and at its left two lines
        // that say how closing and quitting differ, lined up with the text in the cards.
        y += S(4);
        int qm = S(3);
        quitButton.Dpi = dpi;
        quitButton.Size = new Size(Math.Max(S(80), TextRenderer.MeasureText(quitButton.Text, Font).Width + S(24)) + 2 * qm, S(32) + 2 * qm);
        quitButton.Location = new Point(width - pad + qm - quitButton.Width, y);
        int hintLeft = pad + S(16);
        hintRect = new Rectangle(hintLeft, y + qm, quitButton.Left + qm - S(12) - hintLeft, S(32));
        SetSize(width, y + quitButton.Height + S(12));
        if (dialog != null) dialog.Arrange(dpi, ClientSize, Font);
        Invalidate(true);
    }

    // The client area is the whole window (see WM_NCCALCSIZE). Growing keeps it on screen.
    void SetSize(int w, int h)
    {
        if (!IsHandleCreated) { Size = new Size(w, h); return; }
        Rectangle wa = Screen.FromHandle(Handle).WorkingArea;
        int top = Math.Max(wa.Top, Math.Min(Top, wa.Bottom - h));
        Native.SetWindowPos(Handle, IntPtr.Zero, Left, top, w, h, 0x0004 | 0x0010); // NOZORDER, NOACTIVATE
    }

    void ApplyFrame()
    {
        int dark = Theme.Dark ? 1 : 0;
        Native.DwmSetWindowAttribute(Handle, 20, ref dark, 4); // DWMWA_USE_IMMERSIVE_DARK_MODE, also tints Mica
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        // Let the backdrop show through the whole window, and ask for Mica (Windows 11 22H2+).
        Native.MARGINS all = new Native.MARGINS();
        all.Left = all.Right = all.Top = all.Bottom = -1;
        Native.DwmExtendFrameIntoClientArea(Handle, ref all);
        int mica = 2; // DWMSBT_MAINWINDOW
        Theme.Mica = Native.DwmSetWindowAttribute(Handle, 38, ref mica, 4) == 0; // DWMWA_SYSTEMBACKDROP_TYPE
        ApplyFrame();
        Native.SetWindowPos(Handle, IntPtr.Zero, 0, 0, 0, 0, 0x0001 | 0x0002 | 0x0004 | 0x0010 | 0x0020); // FRAMECHANGED: drop the title bar

        int centerX = Left + Width / 2; // keep it centered across and its top where it is
        Relayout((int)Native.GetDpiForWindow(Handle));
        Location = new Point(centerX - Width / 2, Top);
    }

    protected override void OnActivated(EventArgs e)
    {
        base.OnActivated(e);
        active = true;
        Sync();
    }

    protected override void OnDeactivate(EventArgs e)
    {
        base.OnDeactivate(e);
        active = false;
        Invalidate(new Rectangle(0, 0, ClientSize.Width, S(TitleH)));
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == 0x0083 && m.WParam != IntPtr.Zero) // WM_NCCALCSIZE: no system title bar, the client is the whole window
        {
            m.Result = IntPtr.Zero;
            return;
        }
        if (m.Msg == 0x0084) // WM_NCHITTEST: the drawn title bar drags the window
        {
            int lp = unchecked((int)m.LParam.ToInt64());
            Point p = PointToClient(new Point((short)(lp & 0xFFFF), (short)(lp >> 16)));
            m.Result = (IntPtr)(p.Y < S(TitleH) && !CloseRect.Contains(p) ? 2 : 1); // HTCAPTION : HTCLIENT
            return;
        }
        if (m.Msg == 0x02E0) // WM_DPICHANGED: moved to a monitor with another scale
        {
            Native.RECT r = (Native.RECT)Marshal.PtrToStructure(m.LParam, typeof(Native.RECT));
            Relayout(m.WParam.ToInt32() & 0xFFFF);
            Native.SetWindowPos(Handle, IntPtr.Zero, r.Left, r.Top, 0, 0, 0x0001 | 0x0004 | 0x0010); // NOSIZE, NOZORDER, NOACTIVATE
            m.Result = IntPtr.Zero;
            return;
        }
        if (m.Msg == 0x001A && m.LParam != IntPtr.Zero && Marshal.PtrToStringUni(m.LParam) == "ImmersiveColorSet")
        {
            Theme.Load(); // light/dark mode or accent color changed
            ApplyFrame();
            Sync();
            Invalidate(true);
        }
        base.WndProc(ref m);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        bool h = CloseRect.Contains(e.Location);
        if (h != closeHover) { closeHover = h; Invalidate(CloseRect); }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        closeHover = closePressed = false;
        Invalidate(CloseRect);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button == MouseButtons.Left && CloseRect.Contains(e.Location)) { closePressed = true; Invalidate(CloseRect); }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        bool click = closePressed && CloseRect.Contains(e.Location);
        closePressed = false;
        Invalidate(CloseRect);
        if (click) Close();
    }

    protected override void OnPaint(PaintEventArgs e) { Draw.Buffered(this, e.Graphics, ClientSize.Width, ClientSize.Height, Render); }

    void Render(Graphics g)
    {
        Draw.WindowBack(g);
        int w = ClientSize.Width;

        // Title bar: the name centered, and a tall close button that turns red on hover.
        Color captionColor = active ? Theme.Fore : Theme.Secondary;
        Draw.Text(g, Text, caption, captionColor, new RectangleF(S(CloseW), 0, w - 2 * S(CloseW), S(TitleH)), StringAlignment.Center);
        Rectangle close = CloseRect;
        if (closeHover || closePressed)
        {
            using (SolidBrush b = new SolidBrush(closePressed ? Color.FromArgb(230, 196, 43, 28) : Color.FromArgb(196, 43, 28)))
                g.FillRectangle(b, close);
            captionColor = Color.White;
        }
        float cx = close.X + close.Width / 2f, cy = close.Height / 2f, half = S(10) / 2f;
        using (Pen p = new Pen(captionColor, Math.Max(1f, dpi / 96f)))
        {
            g.DrawLine(p, cx - half, cy - half, cx + half, cy + half);
            g.DrawLine(p, cx - half, cy + half, cx + half, cy - half);
        }

        // Cards with each row's title and, below it, a smaller subtitle.
        using (SolidBrush fill = new SolidBrush(Theme.Card))
        using (Pen border = new Pen(Theme.Border))
        {
            foreach (Row row in rows)
            {
                Rectangle c = row.Card;
                using (GraphicsPath p = Draw.Round(new RectangleF(c.X + 0.5f, c.Y + 0.5f, c.Width - 1, c.Height - 1), S(4)))
                {
                    g.FillPath(fill, p);
                    g.DrawPath(border, p);
                }

                int left = c.X + S(16), right = c.Right - S(16);
                foreach (Control k in row.Controls)
                    if (k.Visible) right = Math.Min(right, k.Left - S(4));
                if (row.Panel != null && row.Panel.Visible)
                    using (Pen line = new Pen(Theme.Border)) g.DrawLine(line, c.X, c.Y + rowH, c.Right - 1, c.Y + rowH);
                if (row.Subtitle == null)
                    Draw.Text(g, row.Title, Font, Theme.Fore, new RectangleF(left, c.Y, right - left, rowH), StringAlignment.Near);
                else
                {
                    int top = c.Y + (rowH - S(38)) / 2;
                    Draw.Text(g, row.Title, Font, Theme.Fore, new RectangleF(left, top, right - left, S(20)), StringAlignment.Near);
                    Draw.Text(g, row.Subtitle, small, Theme.Secondary, new RectangleF(left, top + S(20), right - left, S(18)), StringAlignment.Near);
                }
            }
        }

        RectangleF line1 = new RectangleF(hintRect.X, hintRect.Y, hintRect.Width, hintRect.Height / 2);
        RectangleF line2 = new RectangleF(hintRect.X, line1.Bottom, hintRect.Width, hintRect.Height / 2);
        Draw.Text(g, "Closing this window keeps it in the tray.", small, Theme.Secondary, line1, StringAlignment.Near);
        Draw.Text(g, "Quit removes the cover and the tray icon.", small, Theme.Secondary, line2, StringAlignment.Near);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Escape) { if (dialog != null) CloseMessage(); else Close(); e.Handled = true; }
        base.OnKeyDown(e);
    }

    // A message over the window, like WinUI's ContentDialog. The rest of the window is dimmed
    // and can't be used until OK (or Escape) closes it; only the window's close button still works.
    public void ShowMessage(string title, string text) { Ask(title, text, null, "OK", null); }

    // A message with a primary button (the main action, run after the message closes) and a
    // close button. Escape and the close button just close it.
    public void Ask(string title, string text, string primaryText, string closeText, Action onPrimary)
    {
        if (dialog != null) CloseMessage();
        dialog = new Dialog(title, text, primaryText, closeText);
        dialog.Done += delegate(bool yes) { CloseMessage(); if (yes && onPrimary != null) onPrimary(); };
        foreach (Control c in Controls) c.Enabled = false;
        Controls.Add(dialog);
        dialog.BringToFront();
        Draw.Modal = dialog;
        dialog.Arrange(dpi, ClientSize, Font);
        Invalidate(true);
        dialog.Button.Focus();
    }

    void CloseMessage()
    {
        if (dialog == null) return;
        Draw.Modal = null;
        Controls.Remove(dialog);
        dialog.Dispose();
        dialog = null;
        foreach (Control c in Controls) c.Enabled = true;
        Invalidate(true);
        power.Focus();
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        if (dialog != null) Draw.Modal = null;
        base.OnFormClosed(e);
    }
}

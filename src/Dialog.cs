using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

// A message in the style of WinUI's ContentDialog, shown inside the window: the rest of the
// window is dimmed (see Draw.Modal) and this card holds a title, the message and an OK button.
// The control is the card itself, clipped to its rounded shape so the dimmed window shows
// around the corners.
class Dialog : Control
{
    readonly string title, message;
    readonly FlatButton ok = new FlatButton();
    int dpi = 96, footerH;
    Font titleFont, messageFont;

    public event EventHandler Done;

    public Dialog(string title, string message)
    {
        this.title = title;
        this.message = message;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.Opaque | ControlStyles.ResizeRedraw, true);
        AccessibleRole = AccessibleRole.Dialog;
        AccessibleName = title;
        AccessibleDescription = message;

        ok.Text = "OK";
        ok.Accent = true;
        ok.Click += delegate { if (Done != null) Done(this, EventArgs.Empty); };
        Controls.Add(ok);
    }

    public FlatButton Button { get { return ok; } }

    int S(int v) { return (v * dpi + 48) / 96; }

    // Sizes the card to its text and centers it in the parent's client area.
    public void Arrange(int newDpi, Size client, Font font)
    {
        dpi = newDpi;
        if (titleFont != null) { titleFont.Dispose(); messageFont.Dispose(); }
        titleFont = new Font("Segoe UI Semibold", 20f * dpi / 96f, GraphicsUnit.Pixel);
        if (titleFont.Name != "Segoe UI Semibold") { titleFont.Dispose(); titleFont = new Font("Segoe UI", 20f * dpi / 96f, FontStyle.Bold, GraphicsUnit.Pixel); }
        messageFont = new Font(font.FontFamily, font.Size, font.Style, GraphicsUnit.Pixel);

        int pad = S(24), w = Math.Min(S(548), client.Width - 2 * S(16));
        int textW = w - 2 * pad, messageH;
        using (Bitmap b = new Bitmap(1, 1))
        using (Graphics g = Graphics.FromImage(b))
        using (StringFormat f = Wrapping())
            messageH = (int)Math.Ceiling(g.MeasureString(message, messageFont, textW, f).Height);
        footerH = pad + S(32) + pad;
        int h = pad + S(28) + S(12) + messageH + pad + footerH;
        Bounds = new Rectangle((client.Width - w) / 2, (client.Height - h) / 2, w, h);
        using (GraphicsPath p = Draw.Round(new RectangleF(0, 0, w, h), S(8)))
            Region = new Region(p);

        // Like ContentDialog with only a close button: it takes the right half of the footer.
        int m = S(3); // the button's room for its focus ring
        ok.Dpi = dpi;
        int bw = (textW - S(8)) / 2;
        ok.Bounds = new Rectangle(w - pad - bw - m, h - pad - S(32) - m, bw + 2 * m, S(32) + 2 * m);
        ok.Surface = Footer;
        Invalidate(true);
    }

    static StringFormat Wrapping()
    {
        StringFormat f = (StringFormat)StringFormat.GenericTypographic.Clone();
        f.FormatFlags = 0; // wrap at words; no LineLimit, which can drop the last line
        f.Trimming = StringTrimming.None;
        return f;
    }

    static Color Body { get { return Theme.Dark ? Color.FromArgb(0x2B, 0x2B, 0x2B) : Color.White; } }
    static Color Footer { get { return Theme.Dark ? Color.FromArgb(0x20, 0x20, 0x20) : Color.FromArgb(0xF3, 0xF3, 0xF3); } }

    protected override void OnPaint(PaintEventArgs e) { Draw.Buffered(this, e.Graphics, Width, Height, Render); }

    void Render(Graphics g)
    {
        if (titleFont == null) return;
        // The few pixels the region keeps outside the rounded shape: the dimmed window.
        Draw.WindowBack(g);
        using (SolidBrush smoke = new SolidBrush(Draw.Smoke)) g.FillRectangle(smoke, 0, 0, Width, Height);

        float stroke = Math.Max(1f, dpi / 96f);
        RectangleF r = new RectangleF(stroke / 2, stroke / 2, Width - stroke, Height - stroke);
        using (GraphicsPath p = Draw.Round(r, S(8)))
        {
            using (SolidBrush b = new SolidBrush(Body)) g.FillPath(b, p);
            // The footer: the bottom of the same rounded shape, in its own color.
            Region old = g.Clip;
            g.SetClip(new RectangleF(0, Height - footerH, Width, footerH), CombineMode.Intersect);
            using (SolidBrush b = new SolidBrush(Footer)) g.FillPath(b, p);
            g.Clip = old;
            old.Dispose();
            using (Pen line = new Pen(Theme.Border, stroke))
                g.DrawLine(line, r.X, Height - footerH, r.Right, Height - footerH);
            using (Pen border = new Pen(Color.FromArgb(102, 0x75, 0x75, 0x75), stroke))
                g.DrawPath(border, p);
        }

        int pad = S(24);
        float textW = Width - 2 * pad, y = pad;
        Draw.Text(g, title, titleFont, Theme.Fore, new RectangleF(pad, y, textW, S(28)), StringAlignment.Near);
        y += S(28) + S(12);
        using (StringFormat f = Wrapping())
        using (SolidBrush b = new SolidBrush(Theme.Fore))
            g.DrawString(message, messageFont, b, new RectangleF(pad, y, textW, Height - footerH - y), f);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing && titleFont != null) { titleFont.Dispose(); messageFont.Dispose(); }
        base.Dispose(disposing);
    }
}

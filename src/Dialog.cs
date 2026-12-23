using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

// A message in the style of WinUI's ContentDialog, shown inside the window: the rest of the
// window is dimmed (see Draw.Modal) and this card holds a title, the message and its buttons:
// a close button, and optionally a primary button for the main action.
// The control is the card itself, clipped to its rounded shape so the dimmed window shows
// around the corners.
class Dialog : Control
{
    readonly string title, message;
    readonly FlatButton close = new FlatButton(), primary; // primary is null for a plain message
    int dpi = 96, footerH;
    Font titleFont, messageFont;

    public event Action<bool> Done; // true: the primary button

    public Dialog(string title, string message) : this(title, message, null, "OK") { }

    public Dialog(string title, string message, string primaryText, string closeText)
    {
        this.title = title;
        this.message = message;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.Opaque | ControlStyles.ResizeRedraw, true);
        AccessibleRole = AccessibleRole.Dialog;
        AccessibleName = title;
        AccessibleDescription = message;

        close.Text = closeText;
        close.Click += delegate { if (Done != null) Done(false); };
        Controls.Add(close);
        if (primaryText != null)
        {
            primary = new FlatButton();
            primary.Text = primaryText;
            primary.Accent = true;
            primary.Click += delegate { if (Done != null) Done(true); };
            Controls.Add(primary);
        }
        else close.Accent = true;
    }

    // The button that gets the focus: the main action.
    public FlatButton Button { get { return primary ?? close; } }

    int S(int v) { return (v * dpi + 48) / 96; }

    // Sizes the card to its text and centers it in the parent's client area.
    public void Arrange(int newDpi, Size client, Font font)
    {
        dpi = newDpi;
        if (titleFont != null) { titleFont.Dispose(); messageFont.Dispose(); }
        titleFont = Draw.TitleFont(20f * dpi / 96f);
        messageFont = Draw.UiFont(14f * dpi / 96f, FontStyle.Regular);

        int pad = S(24), w = Math.Min(S(548), client.Width - 2 * S(16));
        int textW = w - 2 * pad, messageH = Draw.TextHeight(message, messageFont, textW);
        footerH = pad + S(32) + pad;
        int h = pad + S(28) + S(12) + messageH + pad + footerH;
        Bounds = new Rectangle((client.Width - w) / 2, (client.Height - h) / 2, w, h);
        using (GraphicsPath p = Draw.Round(new RectangleF(0, 0, w, h), S(8)))
            Region = new Region(p);

        // Like ContentDialog: the close button takes the right half of the footer, the primary
        // button (if any) the left half.
        int m = S(3); // the button's room for its focus ring
        int bw = (textW - S(8)) / 2, by = h - pad - S(32) - m;
        close.Dpi = dpi;
        close.Bounds = new Rectangle(w - pad - bw - m, by, bw + 2 * m, S(32) + 2 * m);
        close.Surface = Footer;
        if (primary != null)
        {
            primary.Dpi = dpi;
            primary.Bounds = new Rectangle(pad - m, by, bw + 2 * m, S(32) + 2 * m);
            primary.Surface = Footer;
        }
        Invalidate(true);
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
        Draw.Wrapped(g, message, messageFont, Theme.Fore, new RectangleF(pad, y, textW, Height - footerH - y));
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing && titleFont != null) { titleFont.Dispose(); messageFont.Dispose(); }
        base.Dispose(disposing);
    }
}

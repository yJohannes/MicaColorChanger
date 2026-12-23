using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;

// The logo, drawn at runtime in flat colors: a dark square (the covered desktop) with a blue
// pane over it (a Mica window, still tinted by the real wallpaper). Off: the back square shows
// the wallpaper's deeper blue. The blues are from Bloom, Windows 11's default dark wallpaper.
// design\logo\logo.cmd draws the same icon into preview sheets and assets\app.ico (the exe's icon).
static class Icons
{
    public static Icon On, Off, App;

    public static void Load()
    {
        int small = SystemInformation.SmallIconSize.Width;
        On = Make(small, true);
        Off = Make(small, false);
        App = Make(SystemInformation.IconSize.Width, true);
    }

    static Icon Make(int s, bool on)
    {
        using (Bitmap b = Render(s, on))
            return Icon.FromHandle(b.GetHicon()); // lives as long as the app
    }

    public static Bitmap Render(int s, bool on)
    {
        Bitmap b = new Bitmap(s, s, PixelFormat.Format32bppPArgb);
        using (Graphics g = Graphics.FromImage(b))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            Paint(g, s, on);
        }
        return b;
    }

    static readonly Color Cover = Color.FromArgb(0x3A, 0x3A, 0x3A);     // back square, on
    static readonly Color Wallpaper = Color.FromArgb(0x1A, 0x4C, 0xD0); // back square, off: Bloom's royal blue
    static readonly Color Pane = Color.FromArgb(0x5C, 0x9D, 0xFF);      // front pane: Bloom's bright blue

    public static void Paint(Graphics g, float s, bool on)
    {
        float m = s * 0.06f, w = (s - 2 * m) / 1.5f, stroke = Math.Max(1f, s / 32f), rad = s * 0.14f;
        RectangleF back = new RectangleF(m, m, w, w);
        RectangleF front = new RectangleF(m + w / 2, m + w / 2, w, w); // its corner on the back square's center

        using (GraphicsPath p = Draw.Round(back, rad))
        using (SolidBrush b = new SolidBrush(on ? Cover : Wallpaper))
            g.FillPath(b, p);

        // The pane, with a thin dark outline just outside it that keeps it apart from the back
        // square and from light backgrounds. (Antialiased paths only: a Region fill is jagged.)
        using (GraphicsPath p = Draw.Round(front, rad))
        using (SolidBrush b = new SolidBrush(Pane))
            g.FillPath(b, p);
        using (GraphicsPath o = Draw.Round(RectangleF.Inflate(front, stroke / 2, stroke / 2), rad + stroke / 2))
        using (Pen pen = new Pen(Color.FromArgb(90, 0, 0, 0), stroke)) g.DrawPath(pen, o);
    }

    // Bloom's colors as a gradient: pale blue into bright blue, royal blue and deep navy.
    // The logo is flat now; the concepts in design\logo still use this.
    public static Brush Bloom(RectangleF r)
    {
        LinearGradientBrush b = new LinearGradientBrush(r, Color.Black, Color.Black, 45f);
        ColorBlend cb = new ColorBlend();
        cb.Colors = new Color[] { Color.FromArgb(0xA8, 0xD2, 0xFF), Color.FromArgb(0x3F, 0x8C, 0xFF), Color.FromArgb(0x1A, 0x4C, 0xD0), Color.FromArgb(0x0A, 0x1E, 0x5E) };
        cb.Positions = new float[] { 0f, 0.35f, 0.7f, 1f };
        b.InterpolationColors = cb;
        return b;
    }
}

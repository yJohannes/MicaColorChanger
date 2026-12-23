using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;

// The logo, drawn at runtime: a dark square (the covered desktop) with a frosted blue pane over
// it (a Mica window, still tinted by the real wallpaper). Off: the back square shows the
// wallpaper too. The blues are from Bloom, Windows 11's default dark wallpaper.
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

    const int Frost = 60; // white over the pane's blues: higher is paler, more like Mica

    public static void Paint(Graphics g, float s, bool on)
    {
        float m = s * 0.06f, w = (s - 2 * m) / 1.5f, stroke = Math.Max(1f, s / 32f), rad = s * 0.14f;
        RectangleF back = new RectangleF(m, m, w, w);
        RectangleF front = new RectangleF(m + w / 2, m + w / 2, w, w); // its corner on the back square's center

        using (GraphicsPath p = Draw.Round(back, rad))
        using (Brush b = on ? (Brush)new LinearGradientBrush(back, Color.FromArgb(0x5A, 0x5A, 0x5A), Color.FromArgb(0x10, 0x10, 0x10), 45f) : Bloom(back))
            g.FillPath(b, p);

        RectangleF fr = new RectangleF(front.X + stroke / 2, front.Y + stroke / 2, front.Width - stroke, front.Height - stroke);
        using (GraphicsPath p = Draw.Round(fr, rad))
        {
            using (Brush b = Bloom(front)) g.FillPath(b, p);
            using (SolidBrush b = new SolidBrush(Color.FromArgb(Frost, 0xFF, 0xFF, 0xFF))) g.FillPath(b, p);
            using (Pen pen = new Pen(Color.FromArgb(230, 0xFF, 0xFF, 0xFF), stroke)) g.DrawPath(pen, p); // glass edge
            using (GraphicsPath o = Draw.Round(RectangleF.Inflate(fr, stroke, stroke), rad + stroke))
            using (Pen pen = new Pen(Color.FromArgb(90, 0, 0, 0), stroke)) g.DrawPath(pen, o); // keeps the edge visible on light backgrounds
        }
    }

    // Bloom's colors: pale blue into bright blue, royal blue and deep navy.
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

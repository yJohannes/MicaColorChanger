using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;

// Icons are drawn at runtime: a colorful "wallpaper" square, covered in black when on.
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
            RectangleF r = new RectangleF(s * 0.06f, s * 0.06f, s * 0.88f, s * 0.88f);
            using (GraphicsPath p = Draw.Round(r, s * 0.2f))
            using (LinearGradientBrush br = new LinearGradientBrush(r, Color.FromArgb(0x4F, 0x8B, 0xFF), Color.FromArgb(0xC2, 0x5B, 0xF0), 45f))
                g.FillPath(br, p);
            if (on)
            {
                RectangleF inner = RectangleF.Inflate(r, -s * 0.16f, -s * 0.16f);
                using (GraphicsPath p = Draw.Round(inner, s * 0.08f))
                    g.FillPath(Brushes.Black, p);
            }
        }
        return b;
    }
}

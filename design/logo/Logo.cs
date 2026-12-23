using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;

// Draws the logo sheets and the exe's icon. Run logo.cmd, which compiles this with src\Icons.cs
// (the real logo, also drawn by the app at runtime) and writes:
//   final.png    the logo (Icons.Paint) on and off, at tray to large sizes, on dark and light
//   concepts.png every idea tried on the way there, kept for later tweaks
//   ..\..\assets\app.ico the exe's icon, from Icons.Paint (on), 16 to 256 px
static class Logo
{
    delegate void Painter(Graphics g, float s, bool on);

    static void Main(string[] args)
    {
        string dir = args.Length > 0 ? args[0] : ".";
        Sheet(Path.Combine(dir, "final.png"), new string[] { "Final: flat Bloom pane over the covered desktop (from B1)" },
            new Painter[] { Icons.Paint });
        Sheet(Path.Combine(dir, "concepts.png"),
            new string[] {
                "1  Peeled corner", "1b Peeled corner, color underneath", "2  Frosted pane", "3  Split desktop",
                "B  Black cover, pane tinted by the wallpaper", "C  Same in grays",
                "B1 Bloom blues, light frost (chosen)", "B2 Bloom blues, stronger frost", "B3 Bloom blues, no frost" },
            new Painter[] {
                delegate(Graphics g, float s, bool on) { Peel(g, s, on, false); },
                delegate(Graphics g, float s, bool on) { Peel(g, s, on, true); },
                delegate(Graphics g, float s, bool on) { Pane(g, s, on, 0); },
                Split,
                delegate(Graphics g, float s, bool on) { Pane(g, s, on, 1); },
                delegate(Graphics g, float s, bool on) { Pane(g, s, on, 2); },
                delegate(Graphics g, float s, bool on) { BloomPane(g, s, on, 60); },
                delegate(Graphics g, float s, bool on) { BloomPane(g, s, on, 120); },
                delegate(Graphics g, float s, bool on) { BloomPane(g, s, on, 0); } });
        WriteIcon(Path.Combine(dir, Path.Combine("..", Path.Combine("..", Path.Combine("assets", "app.ico")))), new int[] { 16, 20, 24, 32, 40, 48, 64, 256 });
    }

    // ---- Sheets ----

    static Bitmap Render(Painter p, int s, bool on)
    {
        Bitmap b = new Bitmap(s, s, PixelFormat.Format32bppArgb);
        using (Graphics g = Graphics.FromImage(b))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            p(g, s, on);
        }
        return b;
    }

    // One row per painter: on, then off; each as 16 px at 4x, then 16 24 32 48 96 px.
    static void Sheet(string file, string[] names, Painter[] painters)
    {
        int[] sizes = { 16, 24, 32, 48, 96 };
        int rowH = 150, panelW = 760, W = 2 * panelW, H = 40 + names.Length * rowH;
        Color[] backs = { Color.FromArgb(0x20, 0x20, 0x20), Color.FromArgb(0xF3, 0xF3, 0xF3) };
        Color[] fores = { Color.FromArgb(0xE0, 0xE0, 0xE0), Color.FromArgb(0x20, 0x20, 0x20) };
        using (Bitmap sheet = new Bitmap(W, H))
        using (Graphics g = Graphics.FromImage(sheet))
        using (Font label = new Font("Segoe UI", 15, GraphicsUnit.Pixel))
        using (Font head = new Font("Segoe UI", 13, GraphicsUnit.Pixel))
        {
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            for (int panel = 0; panel < 2; panel++)
            {
                int px = panel * panelW;
                using (SolidBrush b = new SolidBrush(backs[panel])) g.FillRectangle(b, px, 0, panelW, H);
                using (SolidBrush f = new SolidBrush(fores[panel]))
                {
                    g.DrawString((panel == 0 ? "Dark" : "Light") + "      on | off        16 px at 4x   then 16 24 32 48 96", head, f, px + 16, 12);
                    for (int i = 0; i < names.Length; i++)
                    {
                        int y = 40 + i * rowH, x = px + 16;
                        g.DrawString(names[i], label, f, px + 16, y);
                        foreach (bool on in new bool[] { true, false })
                        {
                            using (Bitmap ic = Render(painters[i], 16, on))
                            {
                                g.InterpolationMode = InterpolationMode.NearestNeighbor;
                                g.PixelOffsetMode = PixelOffsetMode.Half;
                                g.DrawImage(ic, new Rectangle(x, y + 26, 64, 64));
                                g.InterpolationMode = InterpolationMode.Default;
                                g.PixelOffsetMode = PixelOffsetMode.Default;
                            }
                            x += 80;
                            foreach (int s in sizes)
                            {
                                using (Bitmap ic = Render(painters[i], s, on)) g.DrawImageUnscaled(ic, x, y + 26 + (s < 96 ? (96 - s) / 2 : 0) - 16);
                                x += s + 12;
                            }
                            x += 4;
                            if (on) using (Pen sep = new Pen(Color.FromArgb(60, fores[panel]))) g.DrawLine(sep, x - 8, y + 24, x - 8, y + 128);
                        }
                    }
                }
            }
            sheet.Save(file, ImageFormat.Png);
        }
    }

    // ---- app.ico: 32-bit images, PNG for 256 px, uncompressed for the rest ----

    static void WriteIcon(string file, int[] sizes)
    {
        List<byte[]> images = new List<byte[]>();
        foreach (int s in sizes)
            using (Bitmap b = Render(Icons.Paint, s, true))
                images.Add(s >= 256 ? Png(b) : Dib(b));
        using (BinaryWriter w = new BinaryWriter(File.Create(file)))
        {
            w.Write((short)0); w.Write((short)1); w.Write((short)sizes.Length);
            int offset = 6 + 16 * sizes.Length;
            for (int i = 0; i < sizes.Length; i++)
            {
                w.Write((byte)(sizes[i] >= 256 ? 0 : sizes[i])); w.Write((byte)(sizes[i] >= 256 ? 0 : sizes[i]));
                w.Write((byte)0); w.Write((byte)0); w.Write((short)1); w.Write((short)32);
                w.Write(images[i].Length); w.Write(offset);
                offset += images[i].Length;
            }
            foreach (byte[] img in images) w.Write(img);
        }
    }

    static byte[] Png(Bitmap b)
    {
        using (MemoryStream m = new MemoryStream()) { b.Save(m, ImageFormat.Png); return m.ToArray(); }
    }

    static byte[] Dib(Bitmap b)
    {
        int s = b.Width, maskRow = ((s + 31) / 32) * 4;
        using (MemoryStream m = new MemoryStream())
        using (BinaryWriter w = new BinaryWriter(m))
        {
            w.Write(40); w.Write(s); w.Write(s * 2); w.Write((short)1); w.Write((short)32);
            w.Write(0); w.Write(s * s * 4 + maskRow * s); w.Write(0); w.Write(0); w.Write(0); w.Write(0);
            for (int y = s - 1; y >= 0; y--) // bottom-up, straight BGRA
                for (int x = 0; x < s; x++)
                {
                    Color c = b.GetPixel(x, y);
                    w.Write(c.B); w.Write(c.G); w.Write(c.R); w.Write(c.A);
                }
            w.Write(new byte[maskRow * s]); // AND mask unused with alpha
            return m.ToArray();
        }
    }

    // ---- Concepts tried before the final logo ----

    static GraphicsPath Round(RectangleF r, float radius) { return Draw.Round(r, radius); }
    static RectangleF Tile(float s) { float m = s * 0.06f; return new RectangleF(m, m, s - 2 * m, s - 2 * m); }
    static Brush MonoWall(RectangleF r) { return new LinearGradientBrush(r, Color.FromArgb(0xF2, 0xF2, 0xF2), Color.FromArgb(0x8C, 0x8C, 0x8C), 45f); }
    static Brush DarkBack(RectangleF r) { return new LinearGradientBrush(r, Color.FromArgb(0x5A, 0x5A, 0x5A), Color.FromArgb(0x10, 0x10, 0x10), 45f); }

    static Brush ColorWall(RectangleF r)
    {
        LinearGradientBrush b = new LinearGradientBrush(r, Color.Black, Color.Black, 45f);
        ColorBlend cb = new ColorBlend();
        cb.Colors = new Color[] { Color.FromArgb(0x3A, 0x8D, 0xFF), Color.FromArgb(0x8E, 0x5B, 0xF0), Color.FromArgb(0xF0, 0x6B, 0x9A) };
        cb.Positions = new float[] { 0f, 0.55f, 1f };
        b.InterpolationColors = cb;
        return b;
    }

    static readonly Color Cover = Color.FromArgb(0x1C, 0x1C, 0x1C);

    // A dark cover with its bottom-right corner folded back over it, showing the wallpaper.
    static void Peel(Graphics g, float s, bool on, bool color)
    {
        RectangleF r = Tile(s);
        float f = s * 0.42f, stroke = Math.Max(1f, s / 32f);
        using (GraphicsPath tile = Round(r, s * 0.2f))
        using (Brush wall = color ? ColorWall(r) : MonoWall(r))
        {
            g.FillPath(wall, tile);
            if (!on) return;
            using (GraphicsPath cut = new GraphicsPath())
            {
                cut.AddPolygon(new PointF[] { new PointF(r.Right - f, r.Bottom + 1), new PointF(r.Right + 1, r.Bottom + 1), new PointF(r.Right + 1, r.Bottom - f) });
                using (Region cover = new Region(tile))
                {
                    cover.Exclude(cut);
                    using (SolidBrush b = new SolidBrush(Cover)) g.FillRegion(b, cover);
                }
            }
            PointF a = new PointF(r.Right - f, r.Bottom), c = new PointF(r.Right, r.Bottom - f), k = new PointF(r.Right - f, r.Bottom - f);
            using (GraphicsPath shadow = new GraphicsPath())
            {
                shadow.AddPolygon(new PointF[] { new PointF(a.X - stroke, a.Y), new PointF(c.X, c.Y - stroke), new PointF(k.X - stroke, k.Y - stroke) });
                using (SolidBrush sb = new SolidBrush(Color.FromArgb(120, 0, 0, 0))) g.FillPath(sb, shadow);
            }
            using (GraphicsPath flap = new GraphicsPath())
            using (LinearGradientBrush fb = new LinearGradientBrush(new RectangleF(k.X, k.Y, f, f), Color.White, Color.FromArgb(0xB4, 0xB4, 0xB4), 45f))
            {
                flap.AddPolygon(new PointF[] { a, c, k });
                g.FillPath(fb, flap);
            }
        }
    }

    // Two squares, the front one's corner on the back one's center.
    // mode 0: plain frosted pane. 1: black cover, pane in the wallpaper's colors. 2: same in grays.
    static void Pane(Graphics g, float s, bool on, int mode)
    {
        float m = s * 0.06f, w = (s - 2 * m) / 1.5f, stroke = Math.Max(1f, s / 32f), rad = s * 0.14f;
        RectangleF back = new RectangleF(m, m, w, w), front = new RectangleF(m + w / 2, m + w / 2, w, w);
        using (GraphicsPath p = Round(back, rad))
        {
            Brush b = mode == 0 ? DarkBack(back)
                : on ? (Brush)new SolidBrush(Color.FromArgb(0x0A, 0x0A, 0x0A))
                : mode == 1 ? ColorWall(back) : MonoWall(back);
            using (b) g.FillPath(b, p);
            if (mode != 0) using (Pen pen = new Pen(Color.FromArgb(110, 0x80, 0x80, 0x80), stroke)) g.DrawPath(pen, p);
        }
        RectangleF fr = new RectangleF(front.X + stroke / 2, front.Y + stroke / 2, front.Width - stroke, front.Height - stroke);
        using (GraphicsPath p = Round(fr, rad))
        {
            if (mode == 0) { if (on) using (SolidBrush b = new SolidBrush(Color.FromArgb(170, 0xF4, 0xF4, 0xF4))) g.FillPath(b, p); }
            else
            {
                using (Brush b = mode == 1 ? ColorWall(front) : MonoWall(front)) g.FillPath(b, p);
                using (SolidBrush b = new SolidBrush(Color.FromArgb(110, 0xFF, 0xFF, 0xFF))) g.FillPath(b, p);
            }
            Edges(g, fr, rad, stroke);
        }
    }

    // B1 to B3: dark back, Bloom pane with the given frost. B1 (frost 60) became Icons.Paint.
    static void BloomPane(Graphics g, float s, bool on, int frost)
    {
        float m = s * 0.06f, w = (s - 2 * m) / 1.5f, stroke = Math.Max(1f, s / 32f), rad = s * 0.14f;
        RectangleF back = new RectangleF(m, m, w, w), front = new RectangleF(m + w / 2, m + w / 2, w, w);
        using (GraphicsPath p = Round(back, rad))
        using (Brush b = on ? DarkBack(back) : Icons.Bloom(back))
            g.FillPath(b, p);
        RectangleF fr = new RectangleF(front.X + stroke / 2, front.Y + stroke / 2, front.Width - stroke, front.Height - stroke);
        using (GraphicsPath p = Round(fr, rad))
        {
            using (Brush b = Icons.Bloom(front)) g.FillPath(b, p);
            if (frost > 0) using (SolidBrush b = new SolidBrush(Color.FromArgb(frost, 0xFF, 0xFF, 0xFF))) g.FillPath(b, p);
            Edges(g, fr, rad, stroke);
        }
    }

    static void Edges(Graphics g, RectangleF fr, float rad, float stroke)
    {
        using (GraphicsPath p = Round(fr, rad))
        using (Pen pen = new Pen(Color.FromArgb(230, 0xFF, 0xFF, 0xFF), stroke)) g.DrawPath(pen, p);
        using (GraphicsPath o = Round(RectangleF.Inflate(fr, stroke, stroke), rad + stroke))
        using (Pen pen = new Pen(Color.FromArgb(90, 0, 0, 0), stroke)) g.DrawPath(pen, o);
    }

    static void Split(Graphics g, float s, bool on)
    {
        RectangleF r = Tile(s);
        using (GraphicsPath tile = Round(r, s * 0.2f))
        using (Brush wall = MonoWall(r))
        {
            g.FillPath(wall, tile);
            if (!on) return;
            Region old = g.Clip;
            g.SetClip(new RectangleF(r.X, r.Y, r.Width / 2, r.Height), CombineMode.Intersect);
            using (SolidBrush b = new SolidBrush(Cover)) g.FillPath(b, tile);
            g.Clip = old;
            using (Pen pen = new Pen(Color.FromArgb(0x70, 0x70, 0x70), Math.Max(1f, s / 32f))) g.DrawLine(pen, r.X + r.Width / 2, r.Y, r.X + r.Width / 2, r.Bottom);
        }
    }
}

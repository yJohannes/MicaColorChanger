using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Windows.Forms;

// Drawing for the window. On Mica, transparent pixels let the backdrop through, but plain GDI
// can't draw alpha, so everything is drawn with GDI+ into a premultiplied 32-bit buffer that
// is then copied to the window as is. Text is drawn last, with DirectWrite (see Text.cs).
static class Draw
{
    // While a Dialog is open, everything else is drawn under this smoke (WinUI's SmokeFillColorDefault).
    public static Control Modal;
    public static readonly Color Smoke = Color.FromArgb(0x4D, 0, 0, 0);

    static List<Text.Item> queue; // text to draw with DirectWrite once the current paint is done

    public static void Buffered(Control owner, Graphics target, int w, int h, Action<Graphics> paint)
    {
        bool dim = Modal != null && owner != Modal && !Modal.Contains(owner);
        if (w <= 0 || h <= 0) return;
        IntPtr hdc = target.GetHdc();
        try
        {
            Native.BITMAPINFOHEADER bi = new Native.BITMAPINFOHEADER();
            bi.biSize = 40; bi.biWidth = w; bi.biHeight = -h; bi.biPlanes = 1; bi.biBitCount = 32; // top-down
            IntPtr bits;
            IntPtr dib = Native.CreateDIBSection(hdc, ref bi, 0, out bits, IntPtr.Zero, 0);
            if (dib == IntPtr.Zero) return;
            IntPtr mem = Native.CreateCompatibleDC(hdc);
            IntPtr old = Native.SelectObject(mem, dib);
            using (Bitmap b = new Bitmap(w, h, w * 4, PixelFormat.Format32bppPArgb, bits)) // starts transparent
            {
                List<Text.Item> items = global::Text.Available ? new List<Text.Item>() : null;
                using (Graphics g = Graphics.FromImage(b))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.TextRenderingHint = TextRenderingHint.AntiAlias; // icons, and text if DirectWrite fails
                    queue = items;
                    try { paint(g); }
                    finally { queue = null; }
                }
                if (items != null && items.Count > 0) global::Text.Render(mem, w, h, items);
                if (dim)
                    using (Graphics g = Graphics.FromImage(b))
                    using (SolidBrush s = new SolidBrush(Smoke))
                        g.FillRectangle(s, 0, 0, w, h);
            }
            Native.BitBlt(hdc, 0, 0, w, h, mem, 0, 0, 0x00CC0020); // SRCCOPY keeps the alpha
            Native.SelectObject(mem, old);
            Native.DeleteDC(mem);
            Native.DeleteObject(dib);
        }
        finally { target.ReleaseHdc(hdc); }
    }

    // The window background: transparent on Mica, solid otherwise.
    public static void WindowBack(Graphics g)
    {
        if (!Theme.Mica) g.Clear(Theme.Back);
    }

    // The inside of a card, for controls that sit on one.
    public static void CardBack(Graphics g, int w, int h)
    {
        WindowBack(g);
        using (SolidBrush b = new SolidBrush(Theme.Card)) g.FillRectangle(b, 0, 0, w, h);
    }

    public static void Text(Graphics g, string s, Font font, Color color, RectangleF r, StringAlignment align)
    {
        if (Queue(s, font, color, r, align, false)) return;
        using (StringFormat f = (StringFormat)StringFormat.GenericTypographic.Clone())
        using (SolidBrush b = new SolidBrush(color))
        {
            f.Alignment = align;
            f.LineAlignment = StringAlignment.Center;
            f.Trimming = StringTrimming.EllipsisCharacter;
            f.FormatFlags |= StringFormatFlags.NoWrap;
            // Centering uses the whole line box, whose top includes the room for accents, so the
            // letters sit low. Move them up so the capitals are centered (cap height ~0.7 em).
            FontFamily ff = font.FontFamily;
            float em = ff.GetEmHeight(font.Style), lineSpacing = ff.GetLineSpacing(font.Style);
            float units = ff.GetCellAscent(font.Style) - 0.35f * em - lineSpacing / 2;
            r.Y -= units * font.GetHeight(g) / lineSpacing;
            g.DrawString(s, font, b, r, f);
        }
    }

    // Text that wraps at words, from the top of r. TextHeight gives the height it needs.
    public static void Wrapped(Graphics g, string s, Font font, Color color, RectangleF r)
    {
        if (Queue(s, font, color, r, StringAlignment.Near, true)) return;
        using (StringFormat f = Wrapping())
        using (SolidBrush b = new SolidBrush(color))
            g.DrawString(s, font, b, r, f);
    }

    static bool Queue(string s, Font font, Color color, RectangleF r, StringAlignment align, bool wrap)
    {
        if (queue == null) return false;
        Text.Item it = new Text.Item();
        it.S = s; it.Font = font; it.Color = color; it.Rect = r; it.Align = align; it.Wrap = wrap;
        queue.Add(it);
        return true;
    }

    public static int TextHeight(string s, Font font, int width)
    {
        if (global::Text.Available) return global::Text.Height(s, font, width);
        using (Bitmap b = new Bitmap(1, 1))
        using (Graphics g = Graphics.FromImage(b))
        using (StringFormat f = Wrapping())
            return (int)Math.Ceiling(g.MeasureString(s, font, width, f).Height);
    }

    static StringFormat Wrapping()
    {
        StringFormat f = (StringFormat)StringFormat.GenericTypographic.Clone();
        f.FormatFlags = 0; // wrap at words; no LineLimit, which can drop the last line
        f.Trimming = StringTrimming.None;
        return f;
    }

    // WinUI 3's text font: Segoe UI Variable on Windows 11 (Text for body sizes, Display for
    // large titles), Segoe UI on Windows 10. GDI+ cuts family names at 31 characters.
    public static Font UiFont(float px, FontStyle style)
    {
        return Named("Segoe UI Variable Text", "Segoe UI", px, style);
    }

    public static Font TitleFont(float px)
    {
        return Named("Segoe UI Variable Display Semib", "Segoe UI Semibold", px, FontStyle.Regular);
    }

    static Font Named(string name, string fallback, float px, FontStyle style)
    {
        Font font = new Font(name, px, style, GraphicsUnit.Pixel);
        if (font.Name == name) return font; // a missing font silently becomes another
        font.Dispose();
        return new Font(fallback, px, style, GraphicsUnit.Pixel);
    }

    // A glyph from the Windows icon font (the one WinUI's FontIcon uses): Segoe Fluent Icons on
    // Windows 11, Segoe MDL2 Assets on Windows 10. Both have a line box exactly one em tall,
    // so centering the line in a size-by-size box places the glyph as WinUI does.
    public static void Icon(Graphics g, string glyph, float size, Color color, RectangleF box)
    {
        using (Font font = IconFont(size))
        using (StringFormat f = (StringFormat)StringFormat.GenericTypographic.Clone())
        using (SolidBrush b = new SolidBrush(color))
        {
            f.Alignment = StringAlignment.Center;
            f.LineAlignment = StringAlignment.Center;
            // Not LineLimit (on in GenericTypographic): the line is a hair taller than the box,
            // and LineLimit then draws nothing at all.
            f.FormatFlags = StringFormatFlags.NoWrap | StringFormatFlags.NoClip;
            g.DrawString(glyph, font, b, box, f);
        }
    }

    static Font IconFont(float size)
    {
        Font font = new Font("Segoe Fluent Icons", size, GraphicsUnit.Pixel);
        if (font.Name == "Segoe Fluent Icons") return font; // a missing font silently becomes another
        font.Dispose();
        return new Font("Segoe MDL2 Assets", size, GraphicsUnit.Pixel);
    }

    public static GraphicsPath Round(RectangleF r, float radius)
    {
        GraphicsPath p = new GraphicsPath();
        float d = Math.Min(radius * 2, Math.Min(r.Width, r.Height));
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }
}

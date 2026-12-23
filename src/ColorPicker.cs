using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;

// The color picker inside the expanded Color card: presets, a hue/saturation spectrum
// with a brightness slider, and a hex field (click it, then type or paste).
class ColorPicker : Control
{
    // Dark shades first: this is a desktop color.
    static readonly int[] Presets = {
        0x000000, 0x101010, 0x1C1C1C, 0x2B2B2B, 0x404040, 0x606060, 0x9A9A9A, 0xFFFFFF,
        0x001F3F, 0x0F2D52, 0x003B3B, 0x0B3D2E, 0x3B2F0B, 0x4A1C1C, 0x3A1F4A, 0x2E2A4F };
    const int Cols = 8, PresetRows = 2;

    public int Dpi = 96;
    public event Action<Color, bool> ColorChanged; // the color, and whether the choice is final (not mid-drag)

    Color color = Color.Black;
    float hue, sat, val;   // the color as HSV, kept separately so hue survives at zero saturation or brightness
    string typed;          // hex digits typed so far, or null when not typing
    int drag;              // 1 while dragging on the spectrum, 2 on the brightness slider
    Bitmap spectrum;

    public ColorPicker()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.Opaque |
                 ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
        TabStop = true;
        AccessibleName = "Color picker";
    }

    public Color Color
    {
        get { return color; }
        set
        {
            if (value.ToArgb() == color.ToArgb()) return; // our own choice coming back: keep the hue
            color = value;
            ToHsv(value);
            typed = null;
            Invalidate();
        }
    }

    int S(int v) { return (v * Dpi + 48) / 96; }
    static int S(int v, int dpi) { return (v * dpi + 48) / 96; }

    public static int HeightFor(int width, int dpi) { return PresetRows * (width / Cols) + S(187, dpi); }

    int Pitch { get { return Width / Cols; } }
    Rectangle PresetRect(int i) { int p = Pitch; return new Rectangle(i % Cols * p + S(3), i / Cols * p + S(3), p - S(6), p - S(6)); }
    // Inset by a handle's radius so the handles never get cut off at the edges.
    Rectangle Spectrum { get { return new Rectangle(S(10), PresetRows * Pitch + S(10), Width - S(20), S(96)); } }
    Rectangle Slider { get { Rectangle s = Spectrum; return new Rectangle(s.X, s.Bottom + S(20), s.Width, S(12)); } }
    Rectangle HexBox { get { return new Rectangle(S(3), Slider.Bottom + S(14), S(120), S(32)); } }

    void Choose(Color c, bool final)
    {
        color = c;
        Invalidate();
        if (ColorChanged != null) ColorChanged(c, final);
    }

    void ChooseRgb(int rgb)
    {
        Color c = Color.FromArgb(255, (rgb >> 16) & 255, (rgb >> 8) & 255, rgb & 255);
        ToHsv(c);
        Choose(c, true);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        Focus();
        if (e.Button != MouseButtons.Left) return;
        typed = null;
        for (int i = 0; i < Presets.Length; i++)
            if (PresetRect(i).Contains(e.Location)) { ChooseRgb(Presets[i]); return; }
        Rectangle slider = Slider;
        slider.Inflate(0, S(8));
        if (Spectrum.Contains(e.Location)) drag = 1;
        else if (slider.Contains(e.Location)) drag = 2;
        else if (HexBox.Contains(e.Location)) typed = "";
        if (drag != 0) Track(e.Location, false);
        Invalidate();
    }

    protected override void OnMouseMove(MouseEventArgs e) { base.OnMouseMove(e); if (drag != 0) Track(e.Location, false); }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (drag == 0) return;
        Track(e.Location, true);
        drag = 0;
    }

    void Track(Point p, bool final)
    {
        if (drag == 1)
        {
            Rectangle s = Spectrum;
            hue = Math.Min(359.9f, Clamp((p.X - s.X) / (float)s.Width) * 360f);
            sat = 1f - Clamp((p.Y - s.Y) / (float)s.Height);
            if (val == 0) val = 1; // from black, show the hue that was picked
        }
        else
        {
            Rectangle s = Slider;
            val = Clamp((p.X - s.X) / (float)s.Width);
        }
        Choose(Hsv(hue, sat, val), final);
    }

    static float Clamp(float f) { return f < 0 ? 0 : f > 1 ? 1 : f; }

    protected override bool IsInputKey(Keys keyData)
    {
        Keys k = keyData & Keys.KeyCode;
        return k == Keys.Back || k == Keys.Enter || base.IsInputKey(keyData);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Control && e.KeyCode == Keys.V)
        {
            string t = Clipboard.ContainsText() ? Clipboard.GetText().Trim().TrimStart('#') : "";
            int rgb;
            if (t.Length == 6 && int.TryParse(t, System.Globalization.NumberStyles.HexNumber, null, out rgb)) { typed = null; ChooseRgb(rgb); }
            e.Handled = true;
        }
    }

    protected override void OnKeyPress(KeyPressEventArgs e)
    {
        base.OnKeyPress(e);
        char c = char.ToUpperInvariant(e.KeyChar);
        if ((c >= '0' && c <= '9') || (c >= 'A' && c <= 'F'))
        {
            if (typed == null || typed.Length >= 6) typed = "";
            typed += c;
        }
        else if (c == '\b' && typed != null && typed.Length > 0)
            typed = typed.Substring(0, typed.Length - 1);
        else if (c == '\r' && typed != null && typed.Length == 3) // #RGB shorthand
            typed = new string(new char[] { typed[0], typed[0], typed[1], typed[1], typed[2], typed[2] });
        else
            return;
        e.Handled = true;
        if (typed.Length == 6)
        {
            int rgb = Convert.ToInt32(typed, 16);
            typed = null;
            ChooseRgb(rgb);
        }
        Invalidate();
    }

    protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); typed = null; Invalidate(); }
    protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }

    protected override void OnPaint(PaintEventArgs e) { Draw.Buffered(this, e.Graphics, Width, Height, Render); }

    void Render(Graphics g)
    {
        Draw.CardBack(g, Width, Height);
        float stroke = Math.Max(1f, Dpi / 96f);
        int rgbNow = color.ToArgb() & 0xFFFFFF;

        using (Pen border = new Pen(Theme.ButtonBorder, stroke))
        using (Pen ring = new Pen(Theme.Fore, stroke * 2))
        {
            for (int i = 0; i < Presets.Length; i++)
            {
                Rectangle r = PresetRect(i);
                using (GraphicsPath p = Draw.Round(r, S(4)))
                using (SolidBrush b = new SolidBrush(Color.FromArgb(255, Color.FromArgb(Presets[i]))))
                {
                    g.FillPath(b, p);
                    g.DrawPath(border, p);
                }
                if (Presets[i] == rgbNow)
                    using (GraphicsPath p = Draw.Round(RectangleF.Inflate(r, S(2), S(2)), S(6))) g.DrawPath(ring, p);
            }

            // Spectrum: hue left to right, saturation top to bottom, at full brightness.
            Rectangle sp = Spectrum;
            if (spectrum == null || spectrum.Size != sp.Size)
            {
                if (spectrum != null) spectrum.Dispose();
                spectrum = MakeSpectrum(sp.Width, sp.Height);
            }
            using (TextureBrush tb = new TextureBrush(spectrum))
            using (GraphicsPath p = Draw.Round(sp, S(4)))
            {
                tb.TranslateTransform(sp.X, sp.Y);
                g.FillPath(tb, p);
                g.DrawPath(border, p);
            }
            Marker(g, sp.X + hue / 360f * sp.Width, sp.Y + (1 - sat) * sp.Height, S(7), Color.Transparent, stroke);

            // Brightness slider: black to the picked hue and saturation.
            Rectangle sl = Slider;
            using (LinearGradientBrush lb = new LinearGradientBrush(Rectangle.Inflate(sl, 1, 0), Color.Black, Hsv(hue, sat, 1), 0f))
            using (GraphicsPath p = Draw.Round(sl, sl.Height / 2f))
            {
                g.FillPath(lb, p);
                g.DrawPath(border, p);
            }
            Marker(g, sl.X + val * sl.Width, sl.Y + sl.Height / 2f, S(9), color, stroke);

            // Hex field.
            Rectangle hx = HexBox;
            bool editing = typed != null && Focused;
            using (GraphicsPath p = Draw.Round(hx, S(4)))
            using (SolidBrush b = new SolidBrush(Theme.Button))
            {
                g.FillPath(b, p);
                g.DrawPath(border, p);
            }
            if (editing)
                using (Pen accent = new Pen(Theme.Accent, stroke * 2))
                    g.DrawLine(accent, hx.X + S(4), hx.Bottom - stroke, hx.Right - S(4), hx.Bottom - stroke);
            RectangleF text = new RectangleF(hx.X + S(12), hx.Y, hx.Width - S(16), hx.Height);
            string shown = editing ? "#" + typed : Settings.Hex(color);
            Draw.Text(g, shown, Font, Theme.Fore, text, StringAlignment.Near);
            if (editing) // caret after the typed text
            {
                float x = text.X + g.MeasureString(shown, Font, PointF.Empty, StringFormat.GenericTypographic).Width + S(1);
                using (Pen caret = new Pen(Theme.Fore, stroke))
                    g.DrawLine(caret, x, hx.Y + S(8), x, hx.Bottom - S(8));
            }
            else if (Focused && ShowFocusCues)
                using (GraphicsPath p = Draw.Round(RectangleF.Inflate(hx, S(2), S(2)), S(6))) g.DrawPath(ring, p);

            Draw.Text(g, "Type or paste a hex color", Font, Theme.Secondary,
                new RectangleF(hx.Right + S(12), hx.Y, Width - hx.Right - S(12), hx.Height), StringAlignment.Near);
        }
    }

    // A round handle: white ring with a dark outline, filled with fill if it isn't transparent.
    static void Marker(Graphics g, float x, float y, float r, Color fill, float stroke)
    {
        RectangleF c = new RectangleF(x - r, y - r, 2 * r, 2 * r);
        if (fill.A > 0) using (SolidBrush b = new SolidBrush(fill)) g.FillEllipse(b, c);
        using (Pen white = new Pen(Color.White, stroke * 2)) g.DrawEllipse(white, c);
        c.Inflate(stroke * 1.5f, stroke * 1.5f);
        using (Pen dark = new Pen(Color.FromArgb(140, 0, 0, 0), stroke)) g.DrawEllipse(dark, c);
    }

    static Bitmap MakeSpectrum(int w, int h)
    {
        Bitmap b = new Bitmap(w, h, PixelFormat.Format32bppPArgb);
        BitmapData d = b.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.WriteOnly, PixelFormat.Format32bppPArgb);
        int[] row = new int[w];
        for (int y = 0; y < h; y++)
        {
            float s = 1f - (float)y / Math.Max(1, h - 1);
            for (int x = 0; x < w; x++) row[x] = Hsv(x * 360f / w, s, 1f).ToArgb();
            Marshal.Copy(row, 0, d.Scan0 + y * d.Stride, w);
        }
        b.UnlockBits(d);
        return b;
    }

    static Color Hsv(float h, float s, float v)
    {
        float c = v * s, x = c * (1 - Math.Abs(h / 60f % 2 - 1)), m = v - c, r, g, b;
        if (h < 60) { r = c; g = x; b = 0; }
        else if (h < 120) { r = x; g = c; b = 0; }
        else if (h < 180) { r = 0; g = c; b = x; }
        else if (h < 240) { r = 0; g = x; b = c; }
        else if (h < 300) { r = x; g = 0; b = c; }
        else { r = c; g = 0; b = x; }
        return Color.FromArgb(255, (int)Math.Round((r + m) * 255), (int)Math.Round((g + m) * 255), (int)Math.Round((b + m) * 255));
    }

    void ToHsv(Color c)
    {
        float max = Math.Max(c.R, Math.Max(c.G, c.B)) / 255f, min = Math.Min(c.R, Math.Min(c.G, c.B)) / 255f;
        val = max;
        sat = max == 0 ? 0 : (max - min) / max;
        if (max == min) return; // gray: keep the previous hue
        hue = c.GetHue();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing && spectrum != null) spectrum.Dispose();
        base.Dispose(disposing);
    }
}

using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

// A Windows 11-style button on a card, showing its text or a color swatch.
// A subtle button has no background until hovered, and can show a glyph before its text.
// OnWindow puts a regular button on the window background, Surface on another color, instead
// of on a card. An Accent button is filled with the accent color.
class FlatButton : Control
{
    public enum Glyphs { None, Play, Stop }

    bool hover, pressed, isSwatch;
    Color swatch;
    public int Dpi = 96;
    public bool Subtle;
    public bool OnWindow; // sits on the window background instead of on a card
    public Color Surface = Color.Empty; // or on this color
    public bool Accent; // filled with the accent color, for the main action
    public int GlyphSize = 16; // at 96 DPI
    public Glyphs Glyph;
    public Color GlyphColor;

    public FlatButton()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.Opaque |
                 ControlStyles.ResizeRedraw | ControlStyles.Selectable | ControlStyles.StandardClick, true);
        SetStyle(ControlStyles.StandardDoubleClick, false);
        TabStop = true;
        AccessibleRole = AccessibleRole.PushButton;
    }

    public bool IsSwatch { get { return isSwatch; } }

    public Color Swatch
    {
        get { return swatch; }
        set { swatch = value; isSwatch = true; Invalidate(); }
    }

    int S(int v) { return (v * Dpi + 48) / 96; }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter) { OnClick(EventArgs.Empty); e.Handled = true; }
    }

    protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { pressed = true; Invalidate(); } base.OnMouseDown(e); }
    protected override void OnMouseUp(MouseEventArgs e) { pressed = false; Invalidate(); base.OnMouseUp(e); }
    protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
    protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }
    protected override void OnTextChanged(EventArgs e) { Invalidate(); base.OnTextChanged(e); }

    protected override void OnPaint(PaintEventArgs e) { Draw.Buffered(this, e.Graphics, Width, Height, Render); }

    void Render(Graphics g)
    {
        float stroke = Math.Max(1f, Dpi / 96f);
        int m = S(3); // room for the focus ring
        RectangleF r = new RectangleF(m + stroke / 2, m + stroke / 2, Width - 2 * m - stroke, Height - 2 * m - stroke);

        if (Subtle)
        {
            Draw.WindowBack(g);
            if (hover || pressed)
                using (GraphicsPath p = Draw.Round(r, S(4)))
                using (SolidBrush b = new SolidBrush(pressed ? Theme.SubtlePressed : Theme.Subtle))
                    g.FillPath(b, p);
            float gs = S(GlyphSize);
            float pad = (r.Height - gs) / 2; // the same padding on all sides of the glyph
            float x = r.X + (Glyph != Glyphs.None ? pad : S(12));
            if (Glyph != Glyphs.None)
            {
                string ch = Glyph == Glyphs.Play ? "\uE768" : "\uE71A"; // Play, Stop
                Draw.Icon(g, ch, gs, GlyphColor, new RectangleF(x, r.Y + (r.Height - gs) / 2, gs, gs));
                x += gs + pad;
            }
            Draw.Text(g, Text, Font, pressed ? Theme.Secondary : Theme.Fore, new RectangleF(x, r.Y, r.Right - x, r.Height), StringAlignment.Near);
        }
        else
        {
            if (Surface != Color.Empty) { Draw.WindowBack(g); using (SolidBrush b = new SolidBrush(Surface)) g.FillRectangle(b, 0, 0, Width, Height); }
            else if (OnWindow) Draw.WindowBack(g);
            else Draw.CardBack(g, Width, Height);
            using (GraphicsPath p = Draw.Round(r, S(4)))
            {
                if (Accent) // hover and pressed fade the accent a little, as in WinUI
                    using (SolidBrush b = new SolidBrush(Color.FromArgb(pressed ? 204 : hover ? 230 : 255, Theme.Accent)))
                        g.FillPath(b, p);
                else
                    using (SolidBrush b = new SolidBrush(pressed ? Theme.ButtonPressed : hover ? Theme.ButtonHover : Theme.Button))
                    using (Pen pen = new Pen(Theme.ButtonBorder, stroke))
                    {
                        g.FillPath(b, p);
                        g.DrawPath(pen, p);
                    }
            }

            if (isSwatch)
            {
                RectangleF inner = RectangleF.Inflate(r, -S(4), -S(4));
                using (GraphicsPath p = Draw.Round(inner, S(2)))
                using (SolidBrush b = new SolidBrush(swatch))
                using (Pen pen = new Pen(Theme.ButtonBorder, stroke))
                {
                    g.FillPath(b, p);
                    g.DrawPath(pen, p);
                }
            }
            else
                Draw.Text(g, Text, Font, Accent ? (Theme.Dark ? Color.Black : Color.White) : pressed ? Theme.Secondary : Theme.Fore, r, StringAlignment.Center);
        }

        if (Focused && ShowFocusCues)
        {
            RectangleF f = RectangleF.Inflate(r, S(2), S(2));
            using (GraphicsPath p = Draw.Round(f, S(6)))
            using (Pen pen = new Pen(Theme.Fore, stroke * 2))
                g.DrawPath(pen, p);
        }
    }
}

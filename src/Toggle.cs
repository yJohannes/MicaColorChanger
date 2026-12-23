using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

// A Windows 11-style on/off switch with its "On"/"Off" text on the left.
class Toggle : Control
{
    bool on, hover;
    public int Dpi = 96;
    public event EventHandler Changed;

    public Toggle()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.Opaque |
                 ControlStyles.ResizeRedraw | ControlStyles.Selectable | ControlStyles.StandardClick, true);
        SetStyle(ControlStyles.StandardDoubleClick, false);
        TabStop = true;
    }

    public bool On
    {
        get { return on; }
        set
        {
            if (on == value) return;
            on = value;
            Invalidate();
            AccessibilityNotifyClients(AccessibleEvents.StateChange, -1);
        }
    }

    public void Flip()
    {
        On = !on;
        if (Changed != null) Changed(this, EventArgs.Empty);
    }

    int S(int v) { return (v * Dpi + 48) / 96; }

    protected override void OnClick(EventArgs e) { base.OnClick(e); Flip(); }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.KeyCode == Keys.Space) { Flip(); e.Handled = true; }
    }

    protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
    protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }

    protected override void OnPaint(PaintEventArgs e) { Draw.Buffered(this, e.Graphics, Width, Height, Render); }

    void Render(Graphics g)
    {
        Draw.CardBack(g, Width, Height);
        Rectangle pill = new Rectangle(Width - S(40) - S(5), (Height - S(20)) / 2, S(40), S(20));
        Draw.Text(g, on ? "On" : "Off", Font, Theme.Fore, new RectangleF(0, 0, pill.Left - S(12), Height), StringAlignment.Far);

        float stroke = Math.Max(1f, Dpi / 96f);
        RectangleF pr = new RectangleF(pill.X + stroke / 2, pill.Y + stroke / 2, pill.Width - stroke, pill.Height - stroke);
        using (GraphicsPath path = Draw.Round(pr, pr.Height / 2))
        {
            if (on)
            {
                using (SolidBrush b = new SolidBrush(Theme.Accent)) g.FillPath(b, path);
                using (Pen p = new Pen(Theme.Accent, stroke)) g.DrawPath(p, path);
            }
            else
                using (Pen p = new Pen(Theme.Stroke, stroke)) g.DrawPath(p, path);
        }

        float d = S(hover ? 14 : 12);
        float cx = on ? pill.Right - S(10) : pill.Left + S(10);
        float cy = pill.Top + pill.Height / 2f;
        using (SolidBrush b = new SolidBrush(on ? Theme.Knob : Theme.Stroke))
            g.FillEllipse(b, cx - d / 2, cy - d / 2, d, d);

        if (Focused && ShowFocusCues)
        {
            RectangleF f = pill;
            f.Inflate(S(3), S(3));
            using (GraphicsPath fp = Draw.Round(f, f.Height / 2))
            using (Pen p = new Pen(Theme.Fore, stroke * 2))
                g.DrawPath(p, fp);
        }
    }

    protected override AccessibleObject CreateAccessibilityInstance() { return new ToggleAccessible(this); }

    class ToggleAccessible : ControlAccessibleObject
    {
        Toggle t;
        public ToggleAccessible(Toggle t) : base(t) { this.t = t; }
        public override AccessibleRole Role { get { return AccessibleRole.CheckButton; } }
        public override AccessibleStates State
        {
            get { return t.on ? base.State | AccessibleStates.Checked : base.State; }
        }
        public override string DefaultAction { get { return "Toggle"; } }
        public override void DoDefaultAction() { t.Flip(); }
    }
}

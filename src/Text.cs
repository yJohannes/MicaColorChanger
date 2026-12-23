using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;

// Text drawn with DirectWrite through a Direct2D DC render target, the way WinUI draws it
// (grayscale antialiasing, DirectWrite's gamma and spacing). GDI+ text looks noticeably off
// next to WinUI apps. Draw.Text and Draw.Wrapped queue text while a control paints with GDI+;
// Draw.Buffered then draws the queue over the GDI+ result into the same premultiplied buffer.
// The COM interfaces are called through their vtables, so no interop library is needed.
static class Text
{
    public class Item
    {
        public string S;
        public Font Font;
        public Color Color;
        public RectangleF Rect;
        public StringAlignment Align;
        public bool Wrap; // wraps from the top; otherwise one line, centered vertically, with an ellipsis
    }

    static IntPtr d2d, dwrite, target;
    static bool failed;

    public static bool Available { get { return Init(); } }

    static bool Init()
    {
        if (target != IntPtr.Zero) return true;
        if (failed) return false;
        try
        {
            Guid d2dId = new Guid("06152247-6f50-465a-9245-118bfd3b6007"); // ID2D1Factory
            Guid dwId = new Guid("b859ee5a-d838-4b5b-a2e8-1adc7d93db48");  // IDWriteFactory
            if (D2D1CreateFactory(0, ref d2dId, IntPtr.Zero, out d2d) != 0) throw new Exception();
            if (DWriteCreateFactory(0, ref dwId, out dwrite) != 0) throw new Exception();
            RenderTargetProperties p = new RenderTargetProperties();
            p.Type = 1;         // software: no GPU device, keeps memory low
            p.Format = 87;      // DXGI_FORMAT_B8G8R8A8_UNORM, like the buffer
            p.AlphaMode = 1;    // premultiplied
            p.DpiX = p.DpiY = 96; // units are pixels
            if (Fn<CreateDCRenderTargetFn>(d2d, 16)(d2d, ref p, out target) != 0) throw new Exception();
            return true;
        }
        catch (Exception) { failed = true; return false; }
    }

    // Draws the queued text onto the DC that holds the buffer.
    public static void Render(IntPtr hdc, int w, int h, List<Item> items)
    {
        RECT r = new RECT(); r.Right = w; r.Bottom = h;
        if (Fn<BindDCFn>(target, 57)(target, hdc, ref r) != 0) return;
        Fn<VoidFn>(target, 48)(target); // BeginDraw
        Fn<SetIntVoidFn>(target, 34)(target, 2); // D2D1_TEXT_ANTIALIAS_MODE_GRAYSCALE: ClearType can't be drawn with alpha
        foreach (Item it in items)
        {
            IntPtr layout = Layout(it.S, it.Font, it.Rect.Width, it.Rect.Height, it.Wrap, it.Align);
            if (layout == IntPtr.Zero) continue;
            float y = it.Rect.Y;
            if (!it.Wrap)
            {
                // Center the capitals (about 0.7 em tall) instead of the whole line box.
                LineMetrics[] lm = new LineMetrics[1];
                int count;
                Fn<GetLineMetricsFn>(layout, 59)(layout, lm, 1, out count);
                y = it.Rect.Y + it.Rect.Height / 2 - (lm[0].Baseline - 0.35f * it.Font.Size);
            }
            ColorF c = new ColorF();
            c.R = it.Color.R / 255f; c.G = it.Color.G / 255f; c.B = it.Color.B / 255f; c.A = it.Color.A / 255f;
            IntPtr brush;
            if (Fn<CreateSolidColorBrushFn>(target, 8)(target, ref c, IntPtr.Zero, out brush) == 0)
            {
                Point2F origin = new Point2F(); origin.X = it.Rect.X; origin.Y = y;
                Fn<DrawTextLayoutFn>(target, 28)(target, origin, layout, brush, 0);
                Release(brush);
            }
            Release(layout);
        }
        Fn<EndDrawFn>(target, 49)(target, IntPtr.Zero, IntPtr.Zero);
    }

    // The height wrapped text needs at this width.
    public static int Height(string s, Font font, int width)
    {
        IntPtr layout = Layout(s, font, width, 100000, true, StringAlignment.Near);
        if (layout == IntPtr.Zero) return 0;
        TextMetrics m;
        Fn<GetMetricsFn>(layout, 60)(layout, out m);
        Release(layout);
        return (int)Math.Ceiling(m.Height);
    }

    static IntPtr Layout(string s, Font font, float w, float h, bool wrap, StringAlignment align)
    {
        string family; int weight;
        Family(font, out family, out weight);
        IntPtr format;
        if (Fn<CreateTextFormatFn>(dwrite, 15)(dwrite, family, IntPtr.Zero, weight, 0, 5, font.Size, "en-us", out format) != 0)
            return IntPtr.Zero;
        Fn<SetIntFn>(format, 3)(format, align == StringAlignment.Center ? 2 : align == StringAlignment.Far ? 1 : 0); // text alignment
        Fn<SetIntFn>(format, 5)(format, wrap ? 0 : 1); // word wrapping: wrap, no wrap
        IntPtr sign = IntPtr.Zero;
        if (!wrap && Fn<CreateEllipsisFn>(dwrite, 20)(dwrite, format, out sign) == 0)
        {
            Trimming t = new Trimming(); t.Granularity = 1; // character
            Fn<SetTrimmingFn>(format, 9)(format, ref t, sign);
        }
        IntPtr layout;
        int hr = Fn<CreateTextLayoutFn>(dwrite, 18)(dwrite, s, s.Length, format, Math.Max(0, w), Math.Max(0, h), out layout);
        if (sign != IntPtr.Zero) Release(sign);
        Release(format);
        return hr == 0 ? layout : IntPtr.Zero;
    }

    // GDI+ names styles as families and cuts names at 31 characters ("... Display Semib").
    static void Family(Font font, out string family, out int weight)
    {
        family = font.Name;
        weight = font.Bold ? 700 : 400;
        foreach (string suffix in new string[] { " Semibold", " Semib" })
            if (family.EndsWith(suffix)) { family = family.Substring(0, family.Length - suffix.Length); weight = 600; break; }
    }

    static void Release(IntPtr p) { Fn<ReleaseFn>(p, 2)(p); }

    static T Fn<T>(IntPtr obj, int slot) where T : class
    {
        IntPtr f = Marshal.ReadIntPtr(Marshal.ReadIntPtr(obj), slot * IntPtr.Size);
        return (T)(object)Marshal.GetDelegateForFunctionPointer(f, typeof(T));
    }

    [DllImport("d2d1.dll")] static extern int D2D1CreateFactory(int type, ref Guid riid, IntPtr options, out IntPtr factory);
    [DllImport("dwrite.dll")] static extern int DWriteCreateFactory(int type, ref Guid riid, out IntPtr factory);

    [StructLayout(LayoutKind.Sequential)] struct RenderTargetProperties { public int Type, Format, AlphaMode; public float DpiX, DpiY; public int Usage, MinLevel; }
    [StructLayout(LayoutKind.Sequential)] struct RECT { public int Left, Top, Right, Bottom; }
    [StructLayout(LayoutKind.Sequential)] struct ColorF { public float R, G, B, A; }
    [StructLayout(LayoutKind.Sequential)] struct Point2F { public float X, Y; }
    [StructLayout(LayoutKind.Sequential)] struct Trimming { public int Granularity, Delimiter, DelimiterCount; }
    [StructLayout(LayoutKind.Sequential)] struct TextMetrics { public float Left, Top, Width, WidthWithTrailing, Height, LayoutWidth, LayoutHeight; public int MaxBidiDepth, LineCount; }
    [StructLayout(LayoutKind.Sequential)] struct LineMetrics { public int Length, TrailingWhitespace, NewlineLength; public float Height, Baseline; public int IsTrimmed; }

    [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate uint ReleaseFn(IntPtr self);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int CreateDCRenderTargetFn(IntPtr self, ref RenderTargetProperties p, out IntPtr rt);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int BindDCFn(IntPtr self, IntPtr hdc, ref RECT r);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate void VoidFn(IntPtr self);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate void SetIntVoidFn(IntPtr self, int v);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int EndDrawFn(IntPtr self, IntPtr tag1, IntPtr tag2);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int CreateSolidColorBrushFn(IntPtr self, ref ColorF c, IntPtr props, out IntPtr brush);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate void DrawTextLayoutFn(IntPtr self, Point2F origin, IntPtr layout, IntPtr brush, int options);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    delegate int CreateTextFormatFn(IntPtr self, [MarshalAs(UnmanagedType.LPWStr)] string family, IntPtr collection,
        int weight, int style, int stretch, float size, [MarshalAs(UnmanagedType.LPWStr)] string locale, out IntPtr format);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    delegate int CreateTextLayoutFn(IntPtr self, [MarshalAs(UnmanagedType.LPWStr)] string text, int length, IntPtr format, float w, float h, out IntPtr layout);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int CreateEllipsisFn(IntPtr self, IntPtr format, out IntPtr sign);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int SetIntFn(IntPtr self, int v);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int SetTrimmingFn(IntPtr self, ref Trimming t, IntPtr sign);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int GetMetricsFn(IntPtr self, out TextMetrics m);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int GetLineMetricsFn(IntPtr self, [Out] LineMetrics[] m, int max, out int count);
}

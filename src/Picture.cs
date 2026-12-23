using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using Wic = System.Windows.Media.Imaging;

// Loads images and scales them to fill a monitor. GDI+ reads JPG, PNG, BMP, GIF and TIFF;
// anything else (WebP, HEIC, AVIF, or a JPG it chokes on) goes through WIC, Windows' own image
// decoders, which also has whatever codecs the user installed from the Store.
static class Picture
{
    public const string Filter = "Images|*.jpg;*.jpeg;*.png;*.bmp;*.gif;*.tif;*.tiff;*.webp;*.heic;*.heif;*.avif|All files|*.*";

    // Checks a chosen file by reading only its header.
    public static bool CanRead(string path)
    {
        try
        {
            using (FileStream fs = File.OpenRead(path))
            using (Image img = Image.FromStream(fs, false, false))
                if (img.Width > 0 && img.Height > 0) return true;
        }
        catch (Exception) { }
        try
        {
            using (FileStream fs = File.OpenRead(path))
            {
                Wic.BitmapDecoder d = Wic.BitmapDecoder.Create(fs, Wic.BitmapCreateOptions.DelayCreation, Wic.BitmapCacheOption.None);
                return d.Frames.Count > 0 && d.Frames[0].PixelWidth > 0;
            }
        }
        catch (Exception) { return false; }
    }

    // Returns null if the file is missing or can't be read.
    public static Image Load(string path)
    {
        if (!File.Exists(path)) return null;
        try
        {
            Image img = Image.FromFile(path);
            Orient(img, Array.IndexOf(img.PropertyIdList, 0x0112) < 0 ? 1 : img.GetPropertyItem(0x0112).Value[0]);
            return img;
        }
        catch (Exception) { }
        try { return LoadWic(path); }
        catch (Exception) { return null; }
    }

    static Bitmap LoadWic(string path)
    {
        using (FileStream fs = File.OpenRead(path))
        {
            Wic.BitmapDecoder d = Wic.BitmapDecoder.Create(fs, Wic.BitmapCreateOptions.None, Wic.BitmapCacheOption.OnLoad);
            Wic.BitmapFrame frame = d.Frames[0];
            Wic.FormatConvertedBitmap src = new Wic.FormatConvertedBitmap(frame, System.Windows.Media.PixelFormats.Pbgra32, null, 0);
            int w = src.PixelWidth, h = src.PixelHeight;
            Bitmap b = new Bitmap(w, h, PixelFormat.Format32bppPArgb);
            BitmapData data = b.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.WriteOnly, PixelFormat.Format32bppPArgb);
            try { src.CopyPixels(System.Windows.Int32Rect.Empty, data.Scan0, data.Stride * h, data.Stride); }
            finally { b.UnlockBits(data); }

            int orientation = 1;
            try
            {
                Wic.BitmapMetadata meta = frame.Metadata as Wic.BitmapMetadata;
                object o = meta == null ? null : meta.GetQuery("System.Photo.Orientation");
                if (o is ushort) orientation = (ushort)o;
            }
            catch (Exception) { }
            Orient(b, orientation);
            return b;
        }
    }

    // Photos from phones and cameras store their rotation in the EXIF orientation tag (1 to 8).
    static void Orient(Image img, int o)
    {
        RotateFlipType[] turn = {
            RotateFlipType.RotateNoneFlipNone, RotateFlipType.RotateNoneFlipNone, RotateFlipType.RotateNoneFlipX,
            RotateFlipType.Rotate180FlipNone, RotateFlipType.Rotate180FlipX, RotateFlipType.Rotate90FlipX,
            RotateFlipType.Rotate90FlipNone, RotateFlipType.Rotate270FlipX, RotateFlipType.Rotate270FlipNone };
        if (o > 1 && o < turn.Length) img.RotateFlip(turn[o]);
    }

    // What a file really is, from its first bytes, for the message when it can't be read
    // (a .jpg saved from a browser or phone is often WebP, HEIC or AVIF). Null if unknown.
    public static string Kind(string path)
    {
        byte[] h = new byte[16];
        try { using (FileStream fs = File.OpenRead(path)) if (fs.Read(h, 0, h.Length) < 12) return null; }
        catch (Exception) { return null; }
        string ascii = System.Text.Encoding.ASCII.GetString(h);
        if (ascii.StartsWith("RIFF") && ascii.Substring(8, 4) == "WEBP") return "WebP";
        if (ascii.Substring(4, 4) == "ftyp")
        {
            string brand = ascii.Substring(8, 4);
            if (brand == "avif" || brand == "avis") return "AVIF";
            if (brand == "heic" || brand == "heix" || brand == "mif1" || brand == "msf1" || brand == "hevc") return "HEIC";
        }
        if (h[0] == 0xFF && h[1] == 0xD8) return "JPG";
        if (h[0] == 0x89 && ascii.Substring(1, 3) == "PNG") return "PNG";
        return null;
    }

    // Scales the image to cover size, cropping the overflow evenly and never stretching.
    // Transparent parts show the background color.
    public static Bitmap Fill(Image img, Size size, Color background)
    {
        Bitmap b = new Bitmap(size.Width, size.Height, PixelFormat.Format32bppPArgb);
        using (Graphics g = Graphics.FromImage(b))
        using (ImageAttributes a = new ImageAttributes())
        {
            a.SetWrapMode(WrapMode.TileFlipXY); // no faded edges
            g.Clear(background);
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            float scale = Math.Max((float)size.Width / img.Width, (float)size.Height / img.Height);
            float sw = size.Width / scale, sh = size.Height / scale;
            g.DrawImage(img, new Rectangle(Point.Empty, size), (img.Width - sw) / 2, (img.Height - sh) / 2, sw, sh, GraphicsUnit.Pixel, a);
        }
        return b;
    }
}

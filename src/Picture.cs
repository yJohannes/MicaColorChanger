using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

// Loads JPG, PNG and BMP files and scales them to fill a monitor.
static class Picture
{
    // Reads only the header, to check a chosen file.
    public static bool CanRead(string path)
    {
        try
        {
            using (FileStream fs = File.OpenRead(path))
            using (Image img = Image.FromStream(fs, false, false))
                return img.Width > 0 && img.Height > 0;
        }
        catch (Exception) { return false; }
    }

    // Returns null if the file is missing or can't be read.
    public static Image Load(string path)
    {
        try
        {
            if (!File.Exists(path)) return null;
            Image img = Image.FromFile(path);
            Orient(img);
            return img;
        }
        catch (Exception) { return null; }
    }

    // Photos from phones and cameras store their rotation in the EXIF orientation tag.
    static void Orient(Image img)
    {
        if (Array.IndexOf(img.PropertyIdList, 0x0112) < 0) return;
        RotateFlipType[] turn = {
            RotateFlipType.RotateNoneFlipNone, RotateFlipType.RotateNoneFlipNone, RotateFlipType.RotateNoneFlipX,
            RotateFlipType.Rotate180FlipNone, RotateFlipType.Rotate180FlipX, RotateFlipType.Rotate90FlipX,
            RotateFlipType.Rotate90FlipNone, RotateFlipType.Rotate270FlipX, RotateFlipType.Rotate270FlipNone };
        int o = img.GetPropertyItem(0x0112).Value[0];
        if (o > 1 && o < turn.Length) img.RotateFlip(turn[o]);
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

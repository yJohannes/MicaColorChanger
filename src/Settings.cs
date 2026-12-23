using System;
using System.Drawing;
using System.Globalization;
using System.IO;

// The chosen color and image, kept in %APPDATA%\MicaColorChanger\settings.txt as key=value lines.
static class Settings
{
    public static Color Color = Color.Black;
    public static string ImagePath = "";

    public static string Folder
    {
        get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MicaColorChanger"); }
    }

    static string FilePath { get { return Path.Combine(Folder, "settings.txt"); } }

    public static void Load()
    {
        try
        {
            if (!File.Exists(FilePath)) return;
            foreach (string line in File.ReadAllLines(FilePath))
            {
                int eq = line.IndexOf('=');
                if (eq < 0) continue;
                string key = line.Substring(0, eq).Trim(), value = line.Substring(eq + 1).Trim();
                int rgb;
                if (key == "color" && value.Length == 7 && value[0] == '#' &&
                    int.TryParse(value.Substring(1), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out rgb))
                    Color = Color.FromArgb(255, (rgb >> 16) & 255, (rgb >> 8) & 255, rgb & 255);
                else if (key == "image")
                    ImagePath = value;
            }
        }
        catch (Exception) { } // unreadable settings: keep the defaults
    }

    public static void Save()
    {
        try
        {
            Directory.CreateDirectory(Folder);
            File.WriteAllLines(FilePath, new string[] { "color=" + Hex(Color), "image=" + ImagePath });
        }
        catch (Exception) { }
    }

    public static string Hex(Color c) { return string.Format("#{0:X2}{1:X2}{2:X2}", c.R, c.G, c.B); }
}

using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;

namespace QsoLogger.App;

/// <summary>
/// Main menu icons, drawn in code on a 32x32 grid: one style per theme, so there are no
/// image files to ship. Users can instead point to a folder of their own PNG files.
/// </summary>
internal static class IconSets
{
    public const string MatchTheme = "Match theme", Custom = "Custom folder";

    // Set names are the theme names.
    public static readonly string[] Options =
        { MatchTheme, "Slate dark", "Daylight", "Phosphor", "Amber CRT", "Night red", "Technical colours", "Cyberpunk", "Field camouflage", "Cyberpunk neon", "High contrast dark", "High contrast light", "Windows", Custom };

    /// <summary>Custom sets use these file names: browser.png, world.png and so on.</summary>
    public static readonly string[] Names = { "browser", "world", "settings", "about", "exit" };

    /// <summary>The same place on every install: Documents\QsoLogger\Icons.</summary>
    public static string Folder => Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.MyDocuments), "QsoLogger", "Icons");

    // Creates the folder with a sample set the user can copy or replace.
    public static void EnsureFolder()
    {
        if (Directory.Exists(Folder)) return;
        Directory.CreateDirectory(Folder);
        foreach (var name in Names)
        {
            using var icon = Draw(name, "Daylight", Color.FromArgb(124, 77, 255));
            icon.Save(Path.Combine(Folder, name + ".png"), ImageFormat.Png);
        }
        File.WriteAllText(Path.Combine(Folder, "readme.txt"),
            "Replace browser.png, world.png, settings.png, about.png and exit.png with your own.\r\n" +
            "Square images with transparent backgrounds work best. Then choose 'Custom folder' under Menu icons.");
    }

    public static Bitmap Get(string name, string choice, string themeName, Color accent)
    {
        if (choice == Custom && FromFile(Path.Combine(Folder, name + ".png")) is { } own) return own;
        // "Match theme" (and any missing custom file) follows the theme.
        if (choice == MatchTheme || choice == Custom) return Draw(name, themeName, accent);
        // A chosen set is a look of its own: same style and colour under every theme.
        return Draw(name, choice, Theme.Find(choice).Accent);
    }

    private static Bitmap? FromFile(string path)
    {
        try
        {
            using var stream = new MemoryStream(File.ReadAllBytes(path));
            using var image = new Bitmap(stream);
            return new Bitmap(image, 28, 28);
        }
        catch (System.Exception e) when (e is IOException || e is System.ArgumentException || e is System.UnauthorizedAccessException)
        {
            return null;   // missing or unreadable: use the built-in icon
        }
    }

    private static Bitmap Draw(string name, string set, Color accent)
    {
        const int size = 28;
        var bitmap = new Bitmap(size, size, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(bitmap))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.ScaleTransform(size / 32f, size / 32f);
            var colour = accent;
            var width = 2.4f;

            if (set == "Daylight")   // white symbol on a solid rounded badge
            {
                using var fill = new SolidBrush(accent);
                g.FillEllipse(fill, 0, 0, 31, 31);
                Shrink(g, 0.7f);
                colour = Color.White;
                width = 3f;
            }
            else if (set == "Technical colours")   // a dial: tick marks round an amber pointer mark
            {
                colour = Color.FromArgb(79, 227, 193);
                using var tick = new Pen(Color.FromArgb(236, 233, 223), 1);
                for (var a = 135; a <= 405; a += 27)
                {
                    var r = a * System.Math.PI / 180;
                    g.DrawLine(tick, 16 + (float)(13.5 * System.Math.Cos(r)), 16 + (float)(13.5 * System.Math.Sin(r)),
                        16 + (float)(15.5 * System.Math.Cos(r)), 16 + (float)(15.5 * System.Math.Sin(r)));
                }
                using var index = new SolidBrush(Color.FromArgb(255, 184, 46));
                g.FillEllipse(index, 14, 28.5f, 4, 3.5f);
                Shrink(g, 0.68f);
                width = 2.6f;
            }
            else if (set == "Cyberpunk")   // neon tube with a cyan and yellow offset "glitch"
            {
                var state = g.Save();
                g.TranslateTransform(-1.8f, 0);
                using (var cyan = new Pen(Color.FromArgb(0, 240, 255), 2)) Symbol(g, name, cyan);
                g.TranslateTransform(3.6f, 1);
                using (var yellow = new Pen(Color.FromArgb(252, 238, 10), 2)) Symbol(g, name, yellow);
                g.Restore(state);
                colour = Color.FromArgb(255, 77, 157);
                width = 2.2f;
            }
            else if (set == "Field camouflage")   // stencilled kit on a camouflage patch
            {
                using var patch = new SolidBrush(Color.FromArgb(75, 83, 32));
                using var dark = new SolidBrush(Color.FromArgb(46, 52, 28));
                using var tan = new SolidBrush(Color.FromArgb(128, 112, 70));
                g.FillRectangle(patch, 0, 0, 32, 32);
                g.FillEllipse(dark, -6, 2, 22, 15);
                g.FillEllipse(tan, 17, -5, 20, 17);
                g.FillEllipse(dark, 14, 21, 24, 15);
                g.FillEllipse(tan, -7, 24, 17, 12);
                Shrink(g, 0.72f);
                colour = Color.FromArgb(240, 232, 200);
                width = 3f;
            }
            else if (set == "Cyberpunk neon")   // black symbol on a yellow plate with clipped corners
            {
                using var plate = new SolidBrush(Color.FromArgb(252, 238, 10));
                using var edge = new Pen(Color.FromArgb(0, 240, 255), 1.6f);
                var shape = new[] { new PointF(1, 1), new PointF(24, 1), new PointF(31, 8), new PointF(31, 31), new PointF(8, 31), new PointF(1, 24) };
                g.FillPolygon(plate, shape);
                g.DrawPolygon(edge, shape);
                using var stripe = new SolidBrush(Color.FromArgb(255, 42, 85));
                g.FillRectangle(stripe, 1, 1, 9, 3);
                Shrink(g, 0.68f);
                colour = Color.FromArgb(10, 10, 0);
                width = 3.2f;
            }
            else if (set == "High contrast dark" || set == "High contrast light") width = 3.8f;   // heavy, plain lines
            else if (set == "Night red")   // fine lines inside a ring
            {
                using var ring = new Pen(accent, 1);
                g.DrawEllipse(ring, 0.5f, 0.5f, 30, 30);
                Shrink(g, 0.66f);
                width = 2f;
            }
            else if (set == "Amber CRT")   // soft glow behind each line
            {
                using var glow = new Pen(Color.FromArgb(70, accent), 6) { LineJoin = LineJoin.Round };
                Symbol(g, name, glow);
                width = 2f;
            }
            else if (set == "Windows")   // a different colour for each job
            {
                colour = name == "browser" ? Color.SteelBlue : name == "world" ? Color.SeaGreen :
                    name == "settings" ? Color.DimGray : name == "about" ? Color.DarkOrange : Color.Firebrick;
                width = 3f;
            }
            else if (set == "Phosphor")   // terminal frame with a gentle glow
            {
                using var frame = new Pen(Color.FromArgb(110, accent), 1.2f);
                g.DrawRectangle(frame, 0.8f, 0.8f, 30.4f, 30.4f);
                Shrink(g, 0.72f);
                using var glow = new Pen(Color.FromArgb(60, accent), 5) { LineJoin = LineJoin.Round };
                Symbol(g, name, glow);
                width = 2.2f;
            }

            using var pen = new Pen(colour, width) { LineJoin = LineJoin.Round, StartCap = LineCap.Round, EndCap = LineCap.Round };
            Symbol(g, name, pen);
        }
        return bitmap;
    }

    private static void Shrink(Graphics g, float scale)
    {
        var inset = 16 * (1 - scale);
        g.TranslateTransform(inset, inset);
        g.ScaleTransform(scale, scale);
    }

    private static void Symbol(Graphics g, string name, Pen pen)
    {
        switch (name)
        {
            case "browser":   // a logbook with entries
                g.DrawRectangle(pen, 6, 3, 20, 26);
                for (var y = 10; y <= 22; y += 6)
                {
                    g.DrawLine(pen, 10, y, 11, y);
                    g.DrawLine(pen, 15, y, 22, y);
                }
                break;
            case "world":     // a globe with meridian and latitudes
                g.DrawEllipse(pen, 3, 3, 26, 26);
                g.DrawEllipse(pen, 10, 3, 12, 26);
                g.DrawLine(pen, 3, 16, 29, 16);
                break;
            case "settings":  // a cog
                var teeth = new PointF[32];
                for (var i = 0; i < 32; i++)
                {
                    var angle = i * System.Math.PI / 16;
                    var r = i % 4 < 2 ? 14 : 10;
                    teeth[i] = new PointF(16 + (float)(r * System.Math.Cos(angle)), 16 + (float)(r * System.Math.Sin(angle)));
                }
                g.DrawPolygon(pen, teeth);
                g.DrawEllipse(pen, 11.5f, 11.5f, 9, 9);
                break;
            case "about":     // information
                g.DrawEllipse(pen, 3, 3, 26, 26);
                g.DrawLine(pen, 16, 15, 16, 23);
                g.DrawLine(pen, 16, 9, 16, 10);
                break;
            default:          // exit: a door with an arrow leaving it
                g.DrawLines(pen, new[] { new PointF(17, 4), new PointF(5, 4), new PointF(5, 28), new PointF(17, 28) });
                g.DrawLine(pen, 12, 16, 28, 16);
                g.DrawLines(pen, new[] { new PointF(22, 10), new PointF(28, 16), new PointF(22, 22) });
                break;
        }
    }
}

using System.Drawing;
using System.Drawing.Drawing2D;

namespace QsoLogger.App;

/// <summary>
/// The world view toolbar symbols. One set for every theme: transparent vector line art on a
/// 24x24 grid, drawn in whatever colour contrasts with the button, so it is sharp at any scale.
/// </summary>
internal static class ToolIcons
{
    public static readonly string[] Names =
    {
        "+ Add contact", "Zoom +", "Zoom -", "Reset view", "Full screen", "Aurora", "Meteors", "Contacts", "Satellites", "Lines",
        "Rings", "Radar sweep", "Data stream", "Borders", "Lat/long", "Time zones", "Screenshot", "Download data", "Set"
    };

    public static void Draw(Graphics g, RectangleF box, string name, Color colour)
    {
        var state = g.Save();
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.TranslateTransform(box.X, box.Y);
        g.ScaleTransform(box.Width / 24, box.Height / 24);
        using var p = new Pen(colour, 1.8f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
        using var f = new SolidBrush(colour);

        void Line(float a, float b, float c, float d) => g.DrawLine(p, a, b, c, d);
        void Path(params float[] v)
        {
            var points = new PointF[v.Length / 2];
            for (var i = 0; i < points.Length; i++) points[i] = new PointF(v[i * 2], v[i * 2 + 1]);
            g.DrawLines(p, points);
        }
        void Circle(float x, float y, float r) => g.DrawEllipse(p, x - r, y - r, r * 2, r * 2);
        void Dot(float x, float y, float r) => g.FillEllipse(f, x - r, y - r, r * 2, r * 2);
        void Arc(float x, float y, float r, float from, float sweep) => g.DrawArc(p, x - r, y - r, r * 2, r * 2, from, sweep);

        switch (name)
        {
            case "+ Add contact":   // a log page with a plus
                Path(13, 21, 4, 21, 4, 3, 17, 3, 17, 10);
                Line(8, 8, 13, 8); Line(8, 12, 11, 12);
                p.Width = 2.6f; Line(17, 13, 17, 21); Line(13, 17, 21, 17);
                break;
            case "Zoom +":
            case "Zoom -":          // magnifier
                Circle(10, 10, 7); p.Width = 2.8f; Line(15.5f, 15.5f, 21, 21);
                p.Width = 1.8f; Line(7, 10, 13, 10);
                if (name == "Zoom +") Line(10, 7, 10, 13);
                break;
            case "Reset view":      // "locate me" reticle
                Circle(12, 12, 6.5f); Dot(12, 12, 2.5f);
                Line(12, 2, 12, 5); Line(12, 19, 12, 22); Line(2, 12, 5, 12); Line(19, 12, 22, 12);
                break;
            case "Full screen":     // four corners pushing outwards
                Path(3, 9, 3, 3, 9, 3); Path(15, 3, 21, 3, 21, 9);
                Path(21, 15, 21, 21, 15, 21); Path(9, 21, 3, 21, 3, 15);
                Line(3, 3, 9, 9); Line(21, 3, 15, 9); Line(21, 21, 15, 15); Line(3, 21, 9, 15);
                break;
            case "Aurora":          // a folded curtain: rippling hem with rays rising from it
                g.DrawBezier(p, 2, 15, 8, 10, 15, 20, 22, 13);
                p.Width = 1.5f;
                Line(4, 11.5f, 4, 6); Line(8, 11.5f, 8, 3); Line(12, 13.5f, 12, 7); Line(16, 14.5f, 16, 4); Line(20, 12, 20, 8);
                p.Width = 1.8f; Arc(12, 37, 17, 240, 60);   // the planet's edge
                break;
            case "Meteors":         // heads with trails, falling together
                Line(3, 3, 11, 11); Dot(12, 12, 2.3f);
                Line(12, 3, 17, 8); Dot(18, 9, 1.8f);
                Line(3, 12, 8, 17); Dot(9, 18, 1.8f);
                break;
            case "Contacts":        // map pin
                Arc(12, 9, 6.5f, 150, 240); Path(6.4f, 12.3f, 12, 21.5f, 17.6f, 12.3f); Dot(12, 9, 2.4f);
                break;
            case "Satellites":      // body with two solar panels, and a downlink
                var flat = g.Save();
                g.TranslateTransform(10, 10); g.RotateTransform(45);
                g.FillRectangle(f, -2.3f, -3, 4.6f, 6);
                g.DrawRectangle(p, -9.5f, -2.5f, 5, 5); g.DrawRectangle(p, 4.5f, -2.5f, 5, 5);
                Line(-4.5f, 0, 4.5f, 0);
                g.Restore(flat);
                Arc(11, 13, 6, 20, 70); Arc(11, 13, 10, 20, 70);
                break;
            case "Lines":           // great circle path between two stations
                g.DrawBezier(p, 4.5f, 18, 7, 5, 16, 4, 19.5f, 12);
                Dot(4.5f, 18.5f, 3); Dot(19.5f, 13, 3);
                break;
            case "Rings":           // transmitting mast
                Dot(12, 9, 2); Line(12, 10, 12, 21); Path(8, 21, 12, 13, 16, 21);
                Arc(12, 9, 5, 140, 80); Arc(12, 9, 5, -40, 80); Arc(12, 9, 9, 140, 80); Arc(12, 9, 9, -40, 80);
                break;
            case "Radar sweep":     // scope, range ring, beam and echo
                using (var wedge = new SolidBrush(Color.FromArgb(110, colour))) g.FillPie(wedge, 2, 2, 20, 20, -90, 60);
                Circle(12, 12, 10); p.Width = 1.1f; Circle(12, 12, 5);
                p.Width = 1.8f; Line(12, 12, 20.6f, 7); Dot(7.5f, 15.5f, 1.8f);
                break;
            case "Data stream":     // traffic in both directions
                Line(3, 8, 7, 8); Line(10, 8, 20, 8); Path(16, 4, 20.5f, 8, 16, 12);
                Line(21, 16.5f, 17, 16.5f); Line(14, 16.5f, 4, 16.5f); Path(8, 12.5f, 3.5f, 16.5f, 8, 20.5f);
                break;
            case "Borders":         // two territories sharing a frontier
                g.DrawPolygon(p, new[] { new PointF(3, 7), new PointF(9, 3), new PointF(15, 6), new PointF(21, 4),
                    new PointF(20, 14), new PointF(22, 19), new PointF(13, 21), new PointF(4, 18) });
                p.DashStyle = DashStyle.Dash; p.DashCap = DashCap.Round; p.Width = 1.5f;
                Path(15, 6, 11, 11, 14, 15, 13, 21);
                break;
            case "Lat/long":        // graticule
                Circle(12, 12, 10); p.Width = 1.2f;
                g.DrawEllipse(p, 7, 2, 10, 20); Line(12, 2, 12, 22);
                Line(2, 12, 22, 12); Line(3.8f, 6.5f, 20.2f, 6.5f); Line(3.8f, 17.5f, 20.2f, 17.5f);
                break;
            case "Time zones":      // a globe's meridians with a clock in front
                var behind = g.Save();
                using (var badge = new GraphicsPath())
                {
                    badge.AddEllipse(8.5f, 8.5f, 15, 15);
                    g.SetClip(badge, CombineMode.Exclude);
                }
                Circle(11, 11, 9); p.Width = 1.2f;
                g.DrawEllipse(p, 7.5f, 2, 7, 18); Line(2, 11, 20, 11);
                g.Restore(behind);
                Circle(16, 16, 6); Path(16, 12.8f, 16, 16, 18.6f, 17.3f);
                break;
            case "Screenshot":      // camera
                Path(3, 7, 7.5f, 7, 9.5f, 4, 14.5f, 4, 16.5f, 7, 21, 7, 21, 20, 3, 20, 3, 7);
                Circle(12, 13, 4);
                break;
            case "Download data":   // into the tray
                Line(12, 3, 12, 14); Path(7, 10, 12, 15, 17, 10); Path(3, 16, 3, 21, 21, 21, 21, 16);
                break;
            default:                // "Set": apply the typed values
                p.Width = 2.8f; Path(4, 13, 9.5f, 18.5f, 20, 6);
                break;
        }
        g.Restore(state);
    }
}

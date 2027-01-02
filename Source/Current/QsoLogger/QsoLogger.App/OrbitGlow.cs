using System.Drawing.Drawing2D;

namespace QsoLogger.App;

// Makes satellites that are heading for your alert range easy to pick out.
public sealed partial class GlobeForm
{
    private bool _trackGlow = true;   // highlight orbits that reach the alert range

    /// <summary>A theme colour that stands apart from the accent used for the in-range stretch.</summary>
    private Color OrbitColour()
    {
        var world = WorldColours.For(_theme);
        static int Apart(Color a, Color b) => Math.Abs(a.R - b.R) + Math.Abs(a.G - b.G) + Math.Abs(a.B - b.B);
        return new[] { world.Satellite, world.Zones, world.Sweep, world.Borders }.First(c => Apart(c, _theme.Accent) > 110);
    }

    // The whole coming orbit: a soft halo, a fine core, and dots flowing the way it travels.
    private void DrawOrbitGlow(Graphics g, (double Lat, double Lon, double Height)[] points, PointF c, float radius)
    {
        using var path = new GraphicsPath();
        var run = new List<PointF>();
        void Flush()
        {
            if (run.Count > 1)
            {
                path.StartFigure();
                path.AddLines(run.ToArray());
            }
            run.Clear();
        }
        foreach (var p in points)
            if (Project(p.Lat, p.Lon, c, radius, p.Height) is { } at) run.Add(at);
            else Flush();   // break where it passes behind the globe
        Flush();

        var colour = OrbitColour();
        using var halo = new Pen(Color.FromArgb(35, colour), 7) { LineJoin = LineJoin.Round };
        using var core = new Pen(Color.FromArgb(125, colour), 1.3f);
        // Dash lengths are in pen widths; a falling offset moves the dots forward.
        using var flow = new Pen(Color.FromArgb(220, colour), 2.6f)
        {
            DashCap = DashCap.Round, DashPattern = new[] { 0.6f, 11f }, DashOffset = -(float)(Seconds * 6 % 11.6)
        };
        g.DrawPath(halo, path);
        g.DrawPath(core, path);
        g.DrawPath(flow, path);
    }

    // A breathing ring round the satellite, with how long until it reaches your range.
    private void DrawApproachMarker(Graphics g, Satellite sat, (double Lat, double Lon, double Height)[] points,
        PointF at, DateTime now, bool inRange)
    {
        var colour = inRange ? _theme.Accent : OrbitColour();
        var size = 9 + (float)Math.Sin(Seconds * 3) * 2;
        using var ring = new Pen(Color.FromArgb(190, colour), 1.5f);
        g.DrawEllipse(ring, at.X - size, at.Y - size, size * 2, size * 2);

        var first = Array.FindIndex(points, InAlertRange);
        var wait = _rendered.AddMinutes(1440 / sat.RevsPerDay * first / (points.Length - 1)) - now;
        var text = inRange ? "in range" : first < 0 ? "" : $"in {Math.Max(1, Math.Ceiling(wait.TotalMinutes)):0} min";
        using var ink = new SolidBrush(colour);
        var font = UiFont.World(-3);
        g.DrawString(text, font, ink, at.X + 5, at.Y + 5);
    }
}

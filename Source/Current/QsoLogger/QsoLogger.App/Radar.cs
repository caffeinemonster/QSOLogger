using System.Drawing.Drawing2D;

namespace QsoLogger.App;

// Range-to-furthest-contact maths and the radar sweep. Decoration only: nothing is transmitted.
public sealed partial class GlobeForm
{
    private const double KmPerDegree = 111.19;
    private const double SweepSeconds = 6;     // one full turn
    private bool _radar;

    /// <summary>Angle in degrees from home to the furthest contact on show (28 if there is none).</summary>
    private double Reach((double Lat, double Lon) home) =>
        _contacts.Count == 0 ? 28 : Math.Max(3, _contacts.Max(k => Angle(home.Lat, home.Lon, k.Lat, k.Lon)));

    private static double Bearing((double Lat, double Lon) from, double lat, double lon)
    {
        double p1 = from.Lat * Sky.Rad, p2 = lat * Sky.Rad, d = (lon - from.Lon) * Sky.Rad;
        var b = Math.Atan2(Math.Sin(d) * Math.Cos(p2),
            Math.Cos(p1) * Math.Sin(p2) - Math.Sin(p1) * Math.Cos(p2) * Math.Cos(d)) / Sky.Rad;
        return (b + 360) % 360;
    }

    private double? _alertKm;   // set when satellite alerts use a fixed distance

    // A dashed circle round your position showing the alert distance.
    private void DrawAlertRange(Graphics g, PointF c, float radius)
    {
        if (!_sats || _alertKm is not { } km || _home is not { } home) return;
        using var pen = new Pen(Color.FromArgb(160, WorldColours.For(_theme).Satellite), 1.5f) { DashStyle = DashStyle.Dash };
        PointF? last = null;
        for (var bearing = 0; bearing <= 360; bearing += 4)
        {
            var (lat, lon) = Around(home.Lat, home.Lon, km / KmPerDegree, bearing);
            var next = Project(lat, lon, c, radius);
            if (last is { } from && next is { } to) g.DrawLine(pen, from, to);
            last = next;
        }
    }

    private void DrawRadar(Graphics g, (double Lat, double Lon) home, PointF c, float radius)
    {
        var reach = Reach(home);
        var sweep = Seconds % SweepSeconds / SweepSeconds * 360;   // beam bearing now
        var colours = WorldColours.For(_theme);
        var accent = colours.Sweep;
        PointF? At(double distance, double bearing)
        {
            var (lat, lon) = Around(home.Lat, home.Lon, distance, bearing);
            return Project(lat, lon, c, radius);
        }
        void Line(Pen pen, PointF? from, PointF? to)
        {
            if (from is { } a && to is { } b) g.DrawLine(pen, a, b);
        }

        // Scope face: three range rings with distances, and a spoke every 45 degrees.
        using var grid = new Pen(Color.FromArgb(90, colours.Scope), 1);
        using var text = new SolidBrush(Color.FromArgb(220, colours.Scope));
        var font = UiFont.World(-2);
        for (var ring = 1; ring <= 3; ring++)
        {
            var distance = reach * ring / 3;
            for (var b = 0; b < 360; b += 6) Line(grid, At(distance, b), At(distance, b + 6));
            if (At(distance, 0) is { } top) g.DrawString($"{distance * KmPerDegree:N0} km", font, text, top.X + 3, top.Y - 12);
        }
        for (var b = 0; b < 360; b += 45)
            for (var k = 0; k < 8; k++) Line(grid, At(reach * k / 8, b), At(reach * (k + 1) / 8, b));

        if (_theme.Name == "Technical colours")   // true bearings, ticked every 10 degrees
            for (var b = 0; b < 360; b += 10)
            {
                Line(grid, At(reach, b), At(reach * 1.035, b));
                if (b % 30 == 0 && At(reach * 1.11, b) is { } mark)
                    g.DrawString($"{b:000}°", font, text, mark.X - 14, mark.Y - 7);
            }

        // Afterglow: thin slices behind the beam, fading with age.
        using var glow = new SolidBrush(accent);
        for (var slice = 0; slice < 14; slice++)
        {
            double newer = sweep - slice * 3.5, older = newer - 3.5;
            glow.Color = Color.FromArgb(110 - slice * 7, accent);
            for (var k = 0; k < 8; k++)
            {
                double near = reach * k / 8, far = reach * (k + 1) / 8;
                var corners = new[] { At(near, older), At(far, older), At(far, newer), At(near, newer) };
                if (corners.All(p => p is not null)) g.FillPolygon(glow, corners.Select(p => p!.Value).ToArray());
            }
        }
        using var beam = new Pen(accent, 2);
        for (var k = 0; k < 12; k++) Line(beam, At(reach * k / 12, sweep), At(reach * (k + 1) / 12, sweep));

        // Pings: each contact lights up as the beam passes, then fades.
        var taken = new List<RectangleF>();
        foreach (var (lat, lon, q) in _contacts)
        {
            var age = (sweep - Bearing(home, lat, lon) + 360) % 360 / 360 * SweepSeconds;
            if (age > 2.5 || Project(lat, lon, c, radius) is not { } dot) continue;
            var fade = 1 - age / 2.5;
            var size = 6 + (float)age * 12;
            using var ping = new Pen(Color.FromArgb((int)(230 * fade), accent), 2);
            g.DrawEllipse(ping, dot.X - size, dot.Y - size, size * 2, size * 2);
            using var blip = new SolidBrush(Color.FromArgb((int)(255 * fade), accent));
            g.FillEllipse(blip, dot.X - 4, dot.Y - 4, 8, 8);

            // The same label choices as the ordinary contact labels.
            var label = string.Join(" · ", new[]
            {
                _labelCall ? q.Call : null, _labelTown ? q.Qth : null, _labelGrid ? q.GridSquare : null, DistanceLabel(lat, lon)
            }.Where(part => !string.IsNullOrEmpty(part)));
            var box = new RectangleF(new PointF(dot.X + 9, dot.Y - 8), g.MeasureString(label, UiFont.World()));
            if (label == "" || taken.Any(box.IntersectsWith)) continue;
            using var ink = new SolidBrush(Color.FromArgb((int)(255 * Math.Min(1, fade * 1.6)), accent));
            using var shade = new SolidBrush(Color.FromArgb((int)(190 * fade), _theme.Back));
            g.FillRectangle(shade, box);
            g.DrawString(label, UiFont.World(), ink, box.Location);
            taken.Add(box);
        }
    }
}

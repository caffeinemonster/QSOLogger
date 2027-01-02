using System.Drawing.Drawing2D;

namespace QsoLogger.App;

// The decorative animations. Nothing here is an observation or a real transmission.
public sealed partial class GlobeForm
{
    private const int Segments = 90;   // points round each aurora oval

    // Curtain layers from the bright green base to the faint violet top: (height, height, colour).
    private static readonly (double From, double To, int Alpha, Color Colour)[] Curtain =
    {
        (1.000, 1.018, 120, Color.FromArgb(80, 255, 150)),
        (1.018, 1.040, 80, Color.FromArgb(60, 235, 180)),
        (1.040, 1.068, 46, Color.FromArgb(90, 170, 255)),
        (1.068, 1.100, 22, Color.FromArgb(180, 90, 255))
    };

    private static double Seconds => Environment.TickCount64 / 1000.0;

    /// <summary>The point a given angle away from a centre, on a compass bearing.</summary>
    private static (double Lat, double Lon) Around(double lat, double lon, double distance, double bearing)
    {
        double p = lat * Sky.Rad, d = distance * Sky.Rad, b = bearing * Sky.Rad;
        var to = Math.Asin(Math.Clamp(Math.Sin(p) * Math.Cos(d) + Math.Cos(p) * Math.Sin(d) * Math.Cos(b), -1, 1));
        var east = Math.Atan2(Math.Sin(b) * Math.Sin(d) * Math.Cos(p), Math.Cos(d) - Math.Sin(p) * Math.Sin(to));
        return (to / Sky.Rad, lon + east / Sky.Rad);
    }

    /// <summary>Ovals round both geomagnetic poles. They widen with Kp and are brightest at night.</summary>
    private void DrawAurora(Graphics g, PointF c, float radius, (double Lat, double Lon) sun)
    {
        using var brush = new SolidBrush(Color.Transparent);
        var time = Seconds;
        foreach (var (poleLat, poleLon) in new[] { (80.7, -72.7), (-80.7, 107.3) })
        {
            var ring = new (double Lat, double Lon, double Glow, double Lift)[Segments + 1];
            for (var i = 0; i <= Segments; i++)
            {
                var a = i * 2 * Math.PI / Segments;
                // Whole-number multiples of the angle, so the oval joins up without a seam.
                var ripple = Math.Sin(a * 5 + time * 0.9) + 0.6 * Math.Sin(a * 11 - time * 1.7);
                var (lat, lon) = Around(poleLat, poleLon, 16 + _kp * 1.8 + ripple * 0.9, a / Sky.Rad);
                var cosSun = Math.Sin(lat * Sky.Rad) * Math.Sin(sun.Lat * Sky.Rad) +
                             Math.Cos(lat * Sky.Rad) * Math.Cos(sun.Lat * Sky.Rad) * Math.Cos((lon - sun.Lon) * Sky.Rad);
                // Faint in daylight rather than hidden, or one pole vanishes for months.
                var dark = Math.Clamp((0.15 - cosSun) / 0.3, 0.3, 1);
                var shimmer = 0.7 + 0.3 * Math.Sin(a * 17 + time * 2.6);
                ring[i] = (lat, lon, dark * shimmer, 1 + 0.25 * Math.Sin(a * 7 + time * 1.3));
            }

            foreach (var layer in Curtain)
                for (var i = 0; i < Segments; i++)
                {
                    var (p, q) = (ring[i], ring[i + 1]);
                    var a = Project(p.Lat, p.Lon, c, radius, 1 + (layer.From - 1) * p.Lift);
                    var b = Project(q.Lat, q.Lon, c, radius, 1 + (layer.From - 1) * q.Lift);
                    var top = Project(q.Lat, q.Lon, c, radius, 1 + (layer.To - 1) * q.Lift);
                    var left = Project(p.Lat, p.Lon, c, radius, 1 + (layer.To - 1) * p.Lift);
                    if (a is null || b is null || top is null || left is null) continue;
                    brush.Color = Color.FromArgb((int)(layer.Alpha * p.Glow), layer.Colour);
                    g.FillPolygon(brush, new[] { a.Value, b.Value, top.Value, left.Value });
                }
        }
    }

    /// <summary>Rings spreading from your location, and pulses travelling to recent contacts.</summary>
    private void DrawTransmissions(Graphics g, (double Lat, double Lon) home, PointF c, float radius)
    {
        var time = Seconds;
        using var pen = new Pen(Color.White, 2) { StartCap = LineCap.Round, EndCap = LineCap.Round };

        if (_rings)
        {
            // Rings travel out as far as the furthest contact on show.
            var reach = Reach(home);
            if (_contacts.Count > 0)
            {
                var (lat, lon, q) = _contacts.MaxBy(k => Angle(home.Lat, home.Lon, k.Lat, k.Lon));
                if (Project(lat, lon, c, radius) is { } far)
                {
                    using var ink = new SolidBrush(WorldColours.For(_theme).Rings);
                    g.DrawString($"Furthest: {q.Call}  {reach * KmPerDegree:N0} km", UiFont.World(-2), ink, far.X + 8, far.Y + 8);
                }
            }
            for (var ring = 0; ring < 3; ring++)
            {
                var age = (time / 3.6 + ring / 3.0) % 1;   // 0 = just sent, 1 = faded out
                pen.Color = Color.FromArgb((int)(200 * (1 - age)), WorldColours.For(_theme).Rings);
                PointF? last = null;
                for (var bearing = 0; bearing <= 360; bearing += 8)
                {
                    var (lat, lon) = Around(home.Lat, home.Lon, age * reach, bearing);
                    var next = Project(lat, lon, c, radius);
                    if (last is { } from && next is { } to) g.DrawLine(pen, from, to);
                    last = next;
                }
            }
        }

        if (!_stream) return;
        // Only the 40 newest, to keep it readable and cheap. Colour shows band, size shows power.
        var newest = _contacts.TakeLast(40).ToList();
        for (var n = 0; n < newest.Count; n++)
        {
            var (lat, lon, q) = newest[n];
            var colour = BandColour(q.Band);
            var phase = (time / 3.0 + n * 0.37) % 1.25;   // the gap past 1 is a pause between pulses
            // Sent: from you to them. Received: back again, half a cycle later.
            Pulse(g, pen, home, (lat, lon), phase, PulseWidth(q.TxPowerWatts), colour, c, radius);
            Pulse(g, pen, (lat, lon), home, (phase + 0.625) % 1.25, PulseWidth(q.RxPowerWatts), Rst.Mix(colour, Color.White, 0.45), c, radius);
        }

    }

    // Colour key for the data stream. It starts below whatever text is above it and wraps,
    // so any font size fits without overlapping.
    private void DrawBandLegend(Graphics g, Size size, float left, float top)
    {
        if (!_stream || !_paths || _home is null) return;
        var bands = _contacts.TakeLast(40).Select(k => k.Qso.Band ?? "?")
            .Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        var font = UiFont.World(-1);
        var dot = font.Height * 0.55f;
        var start = left + 12;
        var (x, y) = (start, top);
        foreach (var band in bands)
        {
            var width = dot + g.MeasureString(band, font).Width + 14;
            if (x > start && x + width > size.Width - 100)   // keep clear of the moon
                (x, y) = (start, y + font.Height + 4);
            using var brush = new SolidBrush(BandColour(band));
            g.FillEllipse(brush, x, y + (font.Height - dot) / 2, dot, dot);
            g.DrawString(band, font, brush, x + dot + 3, y);
            x += width;
        }
    }

    // Grows slowly with power: about 2 px at QRP to 6 px at high power; 3 px if unknown.
    private static float PulseWidth(decimal? watts) =>
        watts is > 0 ? (float)Math.Clamp(1 + Math.Log10((double)watts.Value) * 1.8, 2, 6) : 3;

    private static Color BandColour(string? band) => band?.ToLowerInvariant() switch
    {
        "160m" or "80m" or "60m" => Color.FromArgb(255, 110, 110),
        "40m" or "30m" => Color.FromArgb(255, 170, 60),
        "20m" or "17m" => Color.FromArgb(250, 230, 80),
        "15m" or "12m" or "10m" => Color.FromArgb(100, 230, 120),
        "6m" or "4m" => Color.FromArgb(80, 220, 230),
        "2m" => Color.FromArgb(110, 160, 255),
        "70cm" or "23cm" => Color.FromArgb(200, 130, 255),
        _ => Color.Silver
    };

    private void Pulse(Graphics g, Pen pen, (double Lat, double Lon) from, (double Lat, double Lon) to,
        double head, float width, Color colour, PointF c, float radius)
    {
        pen.Width = width;
        PointF? last = null;
        for (var k = 0; k <= 8; k++)
        {
            var t = head - 0.16 + k * 0.02;   // a short tail behind the head
            var next = t is >= 0 and <= 1 ? Along(from, to, t, c, radius) : null;
            pen.Color = Color.FromArgb(30 + k * 28, colour);
            if (last is { } a && next is { } b) g.DrawLine(pen, a, b);
            last = next;
        }
    }

    /// <summary>Screen position a fraction of the way along the great circle from a to b.</summary>
    private PointF? Along((double Lat, double Lon) a, (double Lat, double Lon) b, double t, PointF c, float radius)
    {
        static (double X, double Y, double Z) Vector((double Lat, double Lon) p) =>
            (Math.Cos(p.Lat * Sky.Rad) * Math.Cos(p.Lon * Sky.Rad),
             Math.Cos(p.Lat * Sky.Rad) * Math.Sin(p.Lon * Sky.Rad), Math.Sin(p.Lat * Sky.Rad));
        var (u, v) = (Vector(a), Vector(b));
        double x = u.X + (v.X - u.X) * t, y = u.Y + (v.Y - u.Y) * t, z = u.Z + (v.Z - u.Z) * t;
        var length = Math.Sqrt(x * x + y * y + z * z);
        return length < 1e-6 ? null : Project(Math.Asin(z / length) / Sky.Rad, Math.Atan2(y, x) / Sky.Rad, c, radius);
    }
}

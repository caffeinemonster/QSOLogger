using System.Drawing.Drawing2D;
using System.Text.Json;

namespace QsoLogger.App;

// Country borders and time zones, drawn as vector paths so they stay sharp when zoomed.
public sealed partial class GlobeForm
{
    private const float DetailZoom = 1.7f;   // layers appear from this zoom level

    /// <summary>One outline set: name, label point, width in degrees and rings of lon,lat pairs.</summary>
    private sealed record Area(string Name, double Lon, double Lat, double Width, float[][] Rings,
        (double Lat, double Lon, double Reach)[] Bounds, string Code);

    // map.json is read once, and only if somebody zooms in.
    private static readonly Lazy<(Area[] Countries, Area[] Zones)> Map = new(() =>
    {
        using var stream = typeof(GlobeForm).Assembly.GetManifestResourceStream("map.json")!;
        using var json = JsonDocument.Parse(stream);
        return (Read("countries"), Read("zones"));

        Area[] Read(string key) => json.RootElement.GetProperty(key).EnumerateArray().Select(a =>
        {
            var rings = a.GetProperty("r").EnumerateArray()
                .Select(r => r.EnumerateArray().Select(v => v.GetSingle()).ToArray()).ToArray();
            return new Area(a.GetProperty("n").GetString()!, a.GetProperty("x").GetDouble(), a.GetProperty("y").GetDouble(),
                a.GetProperty("w").GetDouble(), rings, rings.Select(Bound).ToArray(),
                a.TryGetProperty("c", out var code) ? code.GetString()! : "");
        }).ToArray();
    });

    // A rough circle round a ring, used to skip everything that is off screen.
    private static (double Lat, double Lon, double Reach) Bound(float[] ring)
    {
        double lat = ring[1], lon = ring[0], reach = 0;
        for (var i = 0; i < ring.Length; i += 2) reach = Math.Max(reach, Angle(lat, lon, ring[i + 1], ring[i]));
        return (lat, lon, reach);
    }

    private static double Angle(double lat1, double lon1, double lat2, double lon2) =>
        Math.Acos(Math.Clamp(Math.Sin(lat1 * Sky.Rad) * Math.Sin(lat2 * Sky.Rad) + Math.Cos(lat1 * Sky.Rad) *
            Math.Cos(lat2 * Sky.Rad) * Math.Cos((lon2 - lon1) * Sky.Rad), -1, 1)) / Sky.Rad;

    // Outlines only change when the view does, so the paths are cached between frames.
    private readonly GraphicsPath _borderPath = new(), _zonePath = new();
    private (double, double, float, PointF, Size) _pathView;

    private void DrawLayers(Graphics g, PointF c, float radius, Size size)
    {
        if (_zoom < DetailZoom || !(_borders || _zones)) return;

        var view = (_lat0, _lon0, radius, c, size);
        if (view != _pathView)
        {
            var visible = Math.Asin(Math.Min(1, Math.Sqrt(size.Width * size.Width + size.Height * size.Height) / 2 / radius)) / Sky.Rad;
            Build(_borderPath, Map.Value.Countries, c, radius, visible);
            Build(_zonePath, Map.Value.Zones, c, radius, visible);
            _pathView = view;
        }

        var colours = WorldColours.For(_theme);
        var taken = new List<RectangleF>();   // shared, so the two sets of names never overlap
        if (_borders)
        {
            using var pen = new Pen(Color.FromArgb(170, colours.Borders), 1);
            using var names = new SolidBrush(colours.Borders);
            g.DrawPath(pen, _borderPath);
            Names(g, Map.Value.Countries, c, radius, names, taken);
        }
        if (_zones)
        {
            using var pen = new Pen(Color.FromArgb(150, colours.Zones), 1) { DashStyle = DashStyle.Dash };
            using var ink = new SolidBrush(colours.Zones);
            g.DrawPath(pen, _zonePath);
            Names(g, Map.Value.Zones, c, radius, ink, taken);
        }
    }

    private void Build(GraphicsPath path, Area[] areas, PointF c, float radius, double visible)
    {
        path.Reset();
        var line = new List<PointF>();
        void Flush()
        {
            if (line.Count > 1)
            {
                path.StartFigure();
                path.AddLines(line.ToArray());
            }
            line.Clear();
        }

        foreach (var area in areas)
            for (var n = 0; n < area.Rings.Length; n++)
            {
                var bound = area.Bounds[n];
                if (Angle(_lat0, _lon0, bound.Lat, bound.Lon) > visible + bound.Reach) continue;
                var ring = area.Rings[n];
                for (var i = 0; i < ring.Length; i += 2)
                    if (Project(ring[i + 1], ring[i], c, radius) is { } point) line.Add(point);
                    else Flush();   // break the line where it goes round the back
                Flush();
            }
    }

    // Largest areas are first in the file, so they get first claim on the space.
    private void Names(Graphics g, Area[] areas, PointF c, float radius, Brush ink, List<RectangleF> taken)
    {
        foreach (var area in areas)
        {
            if (Project(area.Lat, area.Lon, c, radius) is not { } at) continue;
            if (!g.VisibleClipBounds.Contains(at)) continue;
            var room = (float)(area.Width * Sky.Rad) * radius * 1.15f;   // on-screen width of the area
            // Try a size that suits the zoom, then smaller ones, and skip if none fits.
            for (var extra = (int)Math.Min(3, _zoom - 2); extra >= -3; extra--)
            {
                var font = UiFont.World(extra);
                var measure = g.MeasureString(area.Name, font);
                var box = new RectangleF(at.X - measure.Width / 2, at.Y - measure.Height / 2, measure.Width, measure.Height);
                if (measure.Width > room || taken.Any(box.IntersectsWith)) continue;
                g.DrawString(area.Name, font, Brushes.Black, box.X + 1, box.Y + 1);
                g.DrawString(area.Name, font, ink, box.Location);
                taken.Add(box);
                if (area.Code != "") _hover.Add((at, null, $"country:{area.Code}:{area.Name}"));
                break;
            }
        }
    }
}

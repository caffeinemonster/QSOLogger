using System.Drawing.Drawing2D;

namespace QsoLogger.App;

// Latitude and longitude lines, projected point by point like the borders and time zones.
public sealed partial class GlobeForm
{
    private bool _latLong = true;
    private readonly GraphicsPath _gridPath = new();
    private (double, double, float, PointF, int) _gridView;

    // Well-known parallels, highlighted and named when zoomed in.
    private static readonly (double Lat, string Name)[] Named =
    {
        (66.5636, "Arctic Circle"), (23.4364, "Tropic of Cancer"), (0, "Equator"),
        (-23.4364, "Tropic of Capricorn"), (-66.5636, "Antarctic Circle")
    };

    /// <summary>Degrees between lines: wider when zoomed out.</summary>
    private int GridStep => _zoom < DetailZoom ? 30 : _zoom < 2.5f ? 15 : _zoom < 4 ? 10 : _zoom < 5 ? 5 : _zoom < 11 ? 2 : 1;

    private static string Degrees(double value, string positive, string negative) =>
        value == 0 ? "0°" : $"{Math.Abs(value):0}°{(value > 0 ? positive : negative)}";

    // Points every degree, so curves are true to the projection.
    private void Curve(GraphicsPath path, Func<double, (double Lat, double Lon)> at, double from, double to, PointF c, float radius)
    {
        var line = new List<PointF>();
        for (var v = from; v <= to; v += 1)
        {
            var (lat, lon) = at(v);
            if (Project(lat, lon, c, radius) is { } point) line.Add(point);
            if (Project(lat, lon, c, radius) is null || v + 1 > to)
            {
                if (line.Count > 1)
                {
                    path.StartFigure();
                    path.AddLines(line.ToArray());
                }
                line.Clear();
            }
        }
    }

    private void DrawGraticule(Graphics g, PointF c, float radius, Size size)
    {
        if (!_latLong) return;
        var step = GridStep;
        var view = (_lat0, _lon0, radius, c, step);
        if (view != _gridView)
        {
            _gridPath.Reset();
            for (var lat = -90 + step; lat < 90; lat++)
                if (lat % step == 0) { var p = (double)lat; Curve(_gridPath, lon => (p, lon), -180, 180, c, radius); }
            for (var lon = -180; lon < 180; lon++)
                if (lon % step == 0) { var m = (double)lon; Curve(_gridPath, lat => (lat, m), -88, 88, c, radius); }
            _gridView = view;
        }
        using var pen = new Pen(Color.FromArgb(75, WorldColours.For(_theme).Grid), 1);
        g.DrawPath(pen, _gridPath);
        if (_zoom < DetailZoom) return;

        // Detail: named parallels and degree labels.
        var font = UiFont.World(-2);
        using var ink = new SolidBrush(Color.FromArgb(230, WorldColours.For(_theme).Grid));
        using var special = new Pen(Color.FromArgb(170, WorldColours.For(_theme).Grid), 1) { DashStyle = DashStyle.Dot };
        var taken = new List<RectangleF>();
        var visible = Math.Asin(Math.Min(1, Math.Min(size.Width, size.Height) / 2.0 / radius)) / Sky.Rad;
        void Label(string text, double lat, double lon)
        {
            if (Project(lat, lon, c, radius) is not { } at) return;
            var box = new RectangleF(at, g.MeasureString(text, font));
            if (!g.VisibleClipBounds.Contains(box) || taken.Any(box.IntersectsWith)) return;
            g.DrawString(text, font, ink, at);
            taken.Add(box);
        }
        foreach (var (lat, name) in Named)
        {
            using var path = new GraphicsPath();
            Curve(path, lon => (lat, lon), -180, 180, c, radius);
            g.DrawPath(special, path);
            Label(name, lat, _lon0 + visible * 0.3);
        }
        // Labels sit left of and below centre, away from the middle of the view.
        for (var lat = -90 + step; lat < 90; lat++)
            if (lat % step == 0) Label(Degrees(lat, "N", "S"), lat, _lon0 - visible * 0.6);
        var row = Math.Clamp(_lat0 - visible * 0.55, -80, 80);
        var centre = (int)Math.Round(_lon0 / step) * step;
        for (var k = -180 / step; k < 180 / step; k++)
        {
            var lon = (int)Math.IEEERemainder(centre + k * step, 360);
            Label(Degrees(lon, "E", "W"), row, lon);
        }
        CursorReadout(g, c, radius, size, ink);
    }

    // Exact position and grid square under the mouse (the projection run backwards).
    private void CursorReadout(Graphics g, PointF c, float radius, Size size, Brush ink)
    {
        double x = (_mouse.X - c.X) / radius, y = (c.Y - _mouse.Y) / radius;
        if (_mouse.X <= 0 || x * x + y * y > 1) return;
        double z = Math.Sqrt(1 - x * x - y * y), s0 = Math.Sin(_lat0 * Sky.Rad), c0 = Math.Cos(_lat0 * Sky.Rad);
        var lat = Math.Asin(Math.Clamp(z * s0 + y * c0, -1, 1)) / Sky.Rad;
        var lon = Math.IEEERemainder(_lon0 + Math.Atan2(x, z * c0 - y * s0) / Sky.Rad, 360);
        var text = $"{Math.Abs(lat):0.00}°{(lat >= 0 ? "N" : "S")}  {Math.Abs(lon):0.00}°{(lon >= 0 ? "E" : "W")}  {Sky.Locator(lat, lon)}";
        var font = UiFont.World();
        var measure = g.MeasureString(text, font);
        g.DrawString(text, font, ink, (size.Width - measure.Width) / 2, size.Height - measure.Height - 8);
    }
}

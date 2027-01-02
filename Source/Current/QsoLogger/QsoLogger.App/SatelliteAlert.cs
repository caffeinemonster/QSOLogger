using System.Drawing.Drawing2D;
using System.Globalization;
using System.Text.RegularExpressions;

namespace QsoLogger.App;

/// <summary>
/// One satellite alert: the maths as seen from your station, and the card that shows it.
/// Figures use a spherical Earth and the simplified orbit model, so treat them as close estimates.
/// </summary>
internal sealed class SatelliteAlert
{
    private const double Earth = 6378.137, Light = 299792.458, Mu = 398600.4418;

    private readonly Satellite _sat;
    private readonly (double Lat, double Lon) _home;
    private readonly List<string> _links;
    private readonly int _others;
    private readonly List<(double Az, double El)> _track = new();   // the pass, for the sky plot
    private readonly DateTime? _rise, _set;
    private readonly double _peak;

    public SatelliteAlert(Satellite sat, (double Lat, double Lon) home, List<string> links, int others)
    {
        (_sat, _home, _links, _others) = (sat, home, links, others);

        // Find the pass in progress, or the next one within 45 minutes, in 10 second steps.
        var now = DateTime.UtcNow;
        var t = now;
        while (t > now.AddMinutes(-30) && Look(t).El > 0) t = t.AddSeconds(-10);
        for (; t < now.AddMinutes(45); t = t.AddSeconds(10))
        {
            var look = Look(t);
            if (look.El > 0)
            {
                _rise ??= t;
                _track.Add((look.Az, look.El));
                _peak = Math.Max(_peak, look.El);
            }
            else if (_rise is not null)
            {
                _set = t;
                break;
            }
        }
    }

    /// <summary>Direction, height above the horizon and straight-line distance at a moment.</summary>
    private (double Az, double El, double Slant, double Lat, double Lon, double Radius) Look(DateTime t)
    {
        var (lat, lon, height) = _sat.At(t);
        var r = height * Earth;
        double p1 = _home.Lat * Sky.Rad, p2 = lat * Sky.Rad, d = (lon - _home.Lon) * Sky.Rad;
        var cos = Math.Clamp(Math.Sin(p1) * Math.Sin(p2) + Math.Cos(p1) * Math.Cos(p2) * Math.Cos(d), -1, 1);
        var slant = Math.Sqrt(r * r + Earth * Earth - 2 * r * Earth * cos);
        var el = Math.Asin((r * cos - Earth) / slant) / Sky.Rad;
        var az = Math.Atan2(Math.Sin(d) * Math.Cos(p2), Math.Cos(p1) * Math.Sin(p2) - Math.Sin(p1) * Math.Cos(p2) * Math.Cos(d)) / Sky.Rad;
        return ((az + 360) % 360, el, slant, lat, lon, r);
    }

    private static string Compass(double az) =>
        new[] { "N", "NNE", "NE", "ENE", "E", "ESE", "SE", "SSE", "S", "SSW", "SW", "WSW", "W", "WNW", "NW", "NNW" }[(int)Math.Round(az / 22.5) % 16];

    private static string Span(TimeSpan s) => $"{(int)s.TotalMinutes:00}:{s.Seconds:00}";

    public string Id => _sat.Id;

    /// <summary>A pass is active while the satellite is above your horizon or inside the alert distance.</summary>
    public bool Active(double? rangeKm)
    {
        var here = Look(DateTime.UtcNow);
        if (here.El > 0) return true;
        var cos = (here.Radius * here.Radius + Earth * Earth - here.Slant * here.Slant) / (2 * here.Radius * Earth);
        return rangeKm is { } km && Math.Acos(Math.Clamp(cos, -1, 1)) * 6371 <= km;
    }

    /// <summary>The satellite as a card, with figures for this moment.</summary>
    public InfoCard Card()
    {
        var now = DateTime.UtcNow;
        var here = Look(now);
        // Range rate from one second either side gives the Doppler shift.
        var rate = (Look(now.AddSeconds(1)).Slant - Look(now.AddSeconds(-1)).Slant) / 2;
        var speed = Math.Sqrt(Mu * (2 / here.Radius - 1 / Math.Cbrt(Mu / Math.Pow(_sat.RevsPerDay * 2 * Math.PI / 86400, 2))));
        var ground = Math.Acos(Math.Clamp((here.Radius * here.Radius + Earth * Earth - here.Slant * here.Slant) / (2 * here.Radius * Earth), -1, 1)) * 6371;
        var card = new InfoCard
        {
            Kicker = Active(null) ? "SATELLITE IN RANGE" : "SATELLITE", Title = _sat.Name,
            Plot = (g, area, font) => DrawSky(g, area, here.Az, here.El, font),
            Footer = $"NORAD {_sat.Id}  ·  orbit data {(now - _sat.Epoch).TotalDays:0.0} days old" + (_others > 0 ? $"  ·  +{_others} more in range" : "")
        };
        card.Stats.AddRange(new[]
        {
            ("Elevation", $"{here.El:0.0}°"), ("Azimuth", $"{here.Az:000}° {Compass(here.Az)}"),
            ("Range", $"{here.Slant:N0} km"), ("Ground", $"{ground:N0} km"),
            ("Altitude", $"{here.Radius - Earth:N0} km"), ("Speed", $"{speed:0.00} km/s")
        });
        var pass = _rise is not { } rise ? "none in 45 min" :
            now < rise ? "AOS in " + Span(rise - now) : _set is { } set && now < set ? "LOS in " + Span(set - now) : "over";
        card.Grid.AddRange(new[]
        {
            ("Pass", pass), ("Peak", _peak > 0 ? $"{_peak:0}°" : "--"),
            ("Footprint", $"{Math.Acos(Earth / here.Radius) * 6371:N0} km"), ("Period", $"{1440 / _sat.RevsPerDay:0.0} min"),
            ("Over", Sky.Locator(here.Lat, here.Lon)), ("Incl.", $"{_sat.Inc:0.0}°"),
            ("Rate", $"{rate:+0.00;-0.00} km/s"), ("Trend", rate < 0 ? "approaching" : "receding")
        });
        card.Lines.AddRange(_links);
        if (_links.Count == 0) card.Highlight.Add(("No frequencies downloaded", null));
        else
        {
            // Corrected for the first link: listen shifted one way, transmit the other.
            string Tune(string key, double factor) =>
                Regex.Match(_links[0], key + @" (\d+\.\d+)") is { Success: true } m
                    ? (double.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture) * factor).ToString("0.000", CultureInfo.InvariantCulture)
                    : "--";
            card.Highlight.Add(($"Doppler now:  RX {Tune("down", 1 - rate / Light)}   TX {Tune("up", 1 + rate / Light)}", null));
        }
        return card;
    }

    // Polar sky plot as seen from your station: centre is straight up, the rim is the horizon.
    private void DrawSky(Graphics g, RectangleF area, double az, double el, Font font)
    {
        var theme = Theme.Active;
        var c = new PointF(area.X + area.Width / 2, area.Y + area.Height / 2);
        var radius = area.Width / 2;
        PointF At(double a, double e)
        {
            var d = radius * (90 - Math.Clamp(e, 0, 90)) / 90;
            return new PointF(c.X + (float)(d * Math.Sin(a * Sky.Rad)), c.Y - (float)(d * Math.Cos(a * Sky.Rad)));
        }
        using var face = new SolidBrush(theme.Surface);
        using var grid = new Pen(theme.Line, 1);
        using var path = new Pen(theme.Accent, 2) { DashStyle = DashStyle.Dash };
        using var accent = new SolidBrush(theme.Accent);
        using var ink = new SolidBrush(theme.Text);
        g.FillEllipse(face, area);
        foreach (var ring in new[] { 1f, 2f / 3, 1f / 3 })   // 0, 30 and 60 degrees
            g.DrawEllipse(grid, c.X - radius * ring, c.Y - radius * ring, radius * ring * 2, radius * ring * 2);
        g.DrawLine(grid, c.X - radius, c.Y, c.X + radius, c.Y);
        g.DrawLine(grid, c.X, c.Y - radius, c.X, c.Y + radius);
        g.DrawString("N", font, ink, c.X - 5, c.Y - radius - 2);
        g.DrawString("E", font, ink, c.X + radius - font.Height, c.Y - font.Height);
        if (_track.Count > 1) g.DrawLines(path, _track.Select(p => At(p.Az, p.El)).ToArray());
        var dot = At(az, el);
        if (el > 0) g.FillEllipse(accent, dot.X - 5, dot.Y - 5, 10, 10);
        else g.DrawEllipse(path, dot.X - 5, dot.Y - 5, 10, 10);   // hollow: still below your horizon
    }
}

/// <summary>Desktop pop-up, used when the world view is not the active window. Never takes focus.</summary>
internal sealed class AlertToast : Form
{
    private readonly System.Windows.Forms.Timer _tick = new() { Interval = 1000 };
    private int _seconds = 30;

    public AlertToast(SatelliteAlert alert)
    {
        Font font = UiFont.App(), small = UiFont.App(-1), title = UiFont.App(4, FontStyle.Bold);
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        TopMost = true;
        DoubleBuffered = true;
        StartPosition = FormStartPosition.Manual;
        Size = new Size(alert.Card().Width(font), alert.Card().Height(font, small, title));
        var area = Screen.PrimaryScreen!.WorkingArea;
        Location = new Point(area.Right - Width - 16, Math.Max(area.Top, area.Bottom - Height - 16));
        Paint += (_, e) => alert.Card().Draw(e.Graphics, ClientRectangle, font, small, title, null, Point.Empty);
        Click += (_, _) => Close();
        _tick.Tick += (_, _) => { if (--_seconds <= 0) Close(); else Invalidate(); };
        _tick.Start();
        Disposed += (_, _) => _tick.Dispose();
    }

    protected override bool ShowWithoutActivation => true;
}

using QsoLogger.Core;

namespace QsoLogger.App;

/// <summary>
/// Checks the ticked satellites every 10 seconds and alerts once as each comes into range.
/// Range is the ground distance from you to the point under the satellite.
/// </summary>
internal sealed class SatelliteWatch : IDisposable
{
    public const string Horizon = "Above my horizon", DefaultRange = "2000 km";
    public static readonly string[] Ranges = { Horizon, "500 km", "1000 km", "1500 km", "2000 km", "2500 km", "3000 km", "4000 km" };

    private readonly LogStore _store;
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 10_000 };
    private readonly HashSet<string> _inRange = new();
    private List<Satellite> _satellites = new();
    private string _loaded = "";   // which download and selection are parsed

    public SatelliteWatch(LogStore store)
    {
        _store = store;
        _timer.Tick += (_, _) => Check();
        _timer.Start();
    }

    /// <summary>Kilometres for a saved choice; null means "above the horizon".</summary>
    public static double? Kilometres(string? choice) =>
        choice == Horizon ? null : double.TryParse((choice ?? DefaultRange).Replace(" km", ""), out var km) ? km : 2000;

    private void Check()
    {
        try
        {
            var s = _store.Settings();
            if (s.GetValueOrDefault("SatAlert") != "true") { _inRange.Clear(); return; }
            if (Sky.Place(s.GetValueOrDefault("MyLat"), s.GetValueOrDefault("MyLon"), s.GetValueOrDefault("MyGrid")) is not { } home) return;

            // Parse the orbit data only when it or the selection changes.
            var key = s.GetValueOrDefault("TleTime") + "|" + s.GetValueOrDefault("Satellites");
            if (key != _loaded)
            {
                _satellites = Satellite.Parse(s.GetValueOrDefault("Tle", ""), s.GetValueOrDefault("Satellites"));
                _loaded = key;
            }

            var now = DateTime.UtcNow;
            var limit = Kilometres(s.GetValueOrDefault("SatAlertRange"));
            var arrived = new List<(Satellite Sat, double Km)>();
            foreach (var sat in _satellites)
            {
                if ((now - sat.Epoch).TotalDays > 14) continue;   // too old to trust
                var (km, height) = Distance(sat, home, now);
                var max = limit ?? Math.Acos(1 / height) * 6371;   // horizon depends on altitude
                if (km <= max)
                {
                    if (_inRange.Add(sat.Id)) arrived.Add((sat, km));
                }
                else if (km > max * 1.05) _inRange.Remove(sat.Id);   // margin stops repeat alerts at the edge
            }
            if (arrived.Count == 0) return;
            AlertSounds.Play(s.GetValueOrDefault("SatAlertSound", AlertSounds.Default));
            // One card for the nearest; the rest are counted on it.
            Present(Build(s, arrived.MinBy(x => x.Km).Sat, home, arrived.Count - 1));
        }
        catch (Exception e)
        {
            // A background check must never interrupt logging; stop rather than fail every 10 seconds.
            System.Diagnostics.Debug.WriteLine(e);
            _timer.Stop();
        }
    }

    private static (double Km, double Height) Distance(Satellite sat, (double Lat, double Lon) home, DateTime now)
    {
        var (lat, lon, height) = sat.At(now);
        double p1 = home.Lat * Sky.Rad, p2 = lat * Sky.Rad;
        var angle = Math.Acos(Math.Clamp(Math.Sin(p1) * Math.Sin(p2) +
            Math.Cos(p1) * Math.Cos(p2) * Math.Cos((lon - home.Lon) * Sky.Rad), -1, 1));
        return (angle * 6371, height);
    }

    internal static SatelliteAlert Build(IReadOnlyDictionary<string, string> s, Satellite sat, (double Lat, double Lon) home, int others)
    {
        // Downloaded frequencies if there are any, otherwise the built-in note.
        var links = Transmitters.Saved(s).GetValueOrDefault(sat.Id)
            ?? sat.Label.Split("  ", 2).Skip(1).ToList();
        return new SatelliteAlert(sat, home, links, others);
    }

    // On the world view if you are using it; otherwise (including minimised) on the desktop.
    private static void Present(SatelliteAlert alert)
    {
        if (Form.ActiveForm is GlobeForm { TopLevel: true } view && view.WindowState != FormWindowState.Minimized &&
            view.ShowAlert(alert)) return;
        new AlertToast(alert).Show();
    }

    /// <summary>Shows the card for the nearest ticked satellite now, so it can be checked without waiting.</summary>
    public static string? Preview(LogStore store)
    {
        var s = store.Settings();
        if (Sky.Place(s.GetValueOrDefault("MyLat"), s.GetValueOrDefault("MyLon"), s.GetValueOrDefault("MyGrid")) is not { } home)
            return "Set your position or grid square first.";
        var list = Satellite.Parse(s.GetValueOrDefault("Tle", ""), s.GetValueOrDefault("Satellites"));
        if (list.Count == 0) return "Download the satellite data first, and tick at least one satellite.";
        var now = DateTime.UtcNow;
        Present(Build(s, list.MinBy(x => Distance(x, home, now).Km)!, home, 0));
        return null;
    }

    public void Dispose() => _timer.Dispose();
}

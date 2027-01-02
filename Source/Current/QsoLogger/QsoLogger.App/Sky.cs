namespace QsoLogger.App;

/// <summary>Approximate sun, moon, grid square and meteor shower calculations.</summary>
internal static class Sky
{
    public const double Rad = Math.PI / 180;

    public static (double Lat, double Lon) SubSolar(DateTime utc)
    {
        var n = (utc - new DateTime(2000, 1, 1, 12, 0, 0, DateTimeKind.Utc)).TotalDays;
        var g = (357.528 + 0.9856003 * n) * Rad;
        var l = (280.46 + 0.9856474 * n + 1.915 * Math.Sin(g) + 0.02 * Math.Sin(2 * g)) * Rad;
        const double tilt = 23.439 * Rad;
        var lat = Math.Asin(Math.Sin(tilt) * Math.Sin(l)) / Rad;
        var ra = Math.Atan2(Math.Cos(tilt) * Math.Sin(l), Math.Cos(l)) / Rad;
        var lon = Math.IEEERemainder(ra - (280.46061837 + 360.98564736629 * n), 360);
        return (lat, lon);
    }

    /// <summary>Days since new moon.</summary>
    public static double MoonAge(DateTime utc)
    {
        var days = (utc - new DateTime(2000, 1, 6, 18, 14, 0, DateTimeKind.Utc)).TotalDays % 29.530588853;
        return days < 0 ? days + 29.530588853 : days;
    }

    /// <summary>The exact position when both coordinates are readable, otherwise the grid square's centre.</summary>
    public static (double Lat, double Lon)? Place(string? lat, string? lon, string? grid) =>
        QsoLogger.Core.Geo.Parse(lat, true) is { } y && QsoLogger.Core.Geo.Parse(lon, false) is { } x ? (y, x) : Grid(grid);

    /// <summary>The 6 character Maidenhead locator for a position.</summary>
    public static string Locator(double lat, double lon)
    {
        var x = Math.Clamp(lon + 180, 0, 359.99999);
        var y = Math.Clamp(lat + 90, 0, 179.99999);
        return $"{(char)('A' + (int)(x / 20))}{(char)('A' + (int)(y / 10))}{(int)(x % 20 / 2)}{(int)(y % 10)}" +
               $"{(char)('a' + (int)(x % 2 * 12))}{(char)('a' + (int)(y % 1 * 24))}";
    }

    /// <summary>Centre of a 4 or 6 character Maidenhead locator.</summary>
    public static (double Lat, double Lon)? Grid(string? g)
    {
        g = g?.Trim().ToUpperInvariant();
        if (g is null || g.Length < 4 || g[0] is < 'A' or > 'R' || g[1] is < 'A' or > 'R' ||
            !char.IsDigit(g[2]) || !char.IsDigit(g[3])) return null;
        var lon = (g[0] - 'A') * 20 - 180 + (g[2] - '0') * 2.0;
        var lat = (g[1] - 'A') * 10 - 90 + (g[3] - '0') * 1.0;
        if (g.Length >= 6 && g[4] is >= 'A' and <= 'X' && g[5] is >= 'A' and <= 'X')
            return (lat + (g[5] - 'A' + 0.5) / 24, lon + (g[4] - 'A' + 0.5) / 12);
        return (lat + 0.5, lon + 1);
    }

    // Typical peak dates; they shift by a day or so from year to year.
    private static readonly (string Name, int Month, int Day)[] Showers =
    {
        ("Quadrantids", 1, 3), ("Lyrids", 4, 22), ("Eta Aquariids", 5, 6), ("Perseids", 8, 12),
        ("Orionids", 10, 21), ("Leonids", 11, 17), ("Geminids", 12, 14), ("Ursids", 12, 22)
    };

    public static (string Name, DateTime Peak) NextShower(DateTime utc) =>
        Showers.SelectMany(s => new[] { utc.Year, utc.Year + 1 }.Select(y => (s.Name, Peak: new DateTime(y, s.Month, s.Day))))
            .Where(s => s.Peak >= utc.Date).OrderBy(s => s.Peak).First();
}

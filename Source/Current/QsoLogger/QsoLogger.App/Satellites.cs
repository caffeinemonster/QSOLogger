using System.Globalization;

namespace QsoLogger.App;

/// <summary>A short list of popular ham satellites and an approximate orbit model (Kepler plus J2).</summary>
internal sealed record Satellite(string Label, DateTime Epoch, double Inc, double Raan, double Ecc, double ArgP, double M, double RevsPerDay, string Id)
{
    // Matched by catalogue number, or by name where given as text. Frequencies in MHz.
    private static readonly (string Match, string Label)[] Wanted =
    {
        ("25544", "ISS  FM down 437.800 up 145.990 (67.0)"),
        ("27607", "SO-50  FM down 436.795 up 145.850 (67.0)"),
        ("ASRTU", "AO-123  FM down 435.400 up 145.850 (67.0)"),
        ("44909", "RS-44  linear down 435.610-435.670"),
        ("07530", "AO-7  linear down 145.925-145.975"),
        ("43803", "JO-97")
    };

    public string Name => Label.Split("  ")[0];

    /// <summary>Catalogue numbers ticked by the user, or the popular defaults.</summary>
    public static IEnumerable<string> Chosen(string? saved) =>
        saved?.Split(',', StringSplitOptions.RemoveEmptyEntries) ??
        new[] { "25544", "27607", "61781", "44909", "07530", "43803" };

    /// <summary>Every satellite in the downloaded list.</summary>
    public static List<SatelliteChoice> Available(string tle)
    {
        var lines = tle.Split('\n').Select(l => l.TrimEnd()).Where(l => l.Length > 0).ToList();
        var found = new List<SatelliteChoice>();
        for (var i = 0; i + 2 < lines.Count; i++)
            if (lines[i + 1].StartsWith("1 ") && lines[i + 2].StartsWith("2 ") && lines[i + 1].Length > 7)
            {
                var id = lines[i + 1].Substring(2, 5);
                // AO-123 is matched by name, so file it under its default number.
                if (lines[i].Contains("ASRTU")) id = "61781";
                found.Add(new SatelliteChoice(id, lines[i].Trim()));
            }
        return found.OrderBy(c => c.Name).ToList();
    }

    public static List<Satellite> Parse(string tle, string? saved = null)
    {
        var lines = tle.Split('\n').Select(l => l.TrimEnd()).Where(l => l.Length > 0).ToList();
        var found = new List<Satellite>();
        for (var i = 0; i + 2 < lines.Count; i++)
        {
            string name = lines[i], a = lines[i + 1], b = lines[i + 2];
            if (!a.StartsWith("1 ") || !b.StartsWith("2 ") || a.Length < 32 || b.Length < 63) continue;
            var id = a.Substring(2, 5);
            var key = name.Contains("ASRTU") ? "61781" : id;
            if (!Chosen(saved).Contains(key)) continue;
            // Known satellites keep their frequency notes; others show their name.
            var label = Wanted.FirstOrDefault(w => w.Match == id || name.Contains(w.Match, StringComparison.OrdinalIgnoreCase)).Label ?? name.Trim();
            double N(string s) => double.Parse(s, NumberStyles.Float, CultureInfo.InvariantCulture);
            var year = 2000 + int.Parse(a.Substring(18, 2));
            var epoch = new DateTime(year, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddDays(N(a.Substring(20, 12)) - 1);
            found.Add(new Satellite(label, epoch, N(b.Substring(8, 8)), N(b.Substring(17, 8)),
                N("0." + b.Substring(26, 7).Trim()), N(b.Substring(34, 8)), N(b.Substring(43, 8)), N(b.Substring(52, 11)), key));
        }
        return found;
    }

    /// <summary>Point below the satellite, and its distance from Earth's centre in Earth radii.</summary>
    public (double Lat, double Lon, double Height) At(DateTime utc)
    {
        var t = (utc - Epoch).TotalSeconds;
        var n = RevsPerDay * 2 * Math.PI / 86400;
        var a = Math.Cbrt(398600.4418 / (n * n));
        var p = a * (1 - Ecc * Ecc);
        var k = 1.5 * 1.08263e-3 * Math.Pow(6378.137 / p, 2) * n;
        var i = Inc * Sky.Rad;
        var raan = Raan * Sky.Rad - k * Math.Cos(i) * t;
        var argp = ArgP * Sky.Rad + k * (2 - 2.5 * Math.Pow(Math.Sin(i), 2)) * t;
        var mean = (M * Sky.Rad + n * t) % (2 * Math.PI);
        var e = mean;
        for (var step = 0; step < 6; step++) e -= (e - Ecc * Math.Sin(e) - mean) / (1 - Ecc * Math.Cos(e));
        var u = argp + Math.Atan2(Math.Sqrt(1 - Ecc * Ecc) * Math.Sin(e), Math.Cos(e) - Ecc);
        var r = a * (1 - Ecc * Math.Cos(e));
        var x = Math.Cos(raan) * Math.Cos(u) - Math.Sin(raan) * Math.Sin(u) * Math.Cos(i);
        var y = Math.Sin(raan) * Math.Cos(u) + Math.Cos(raan) * Math.Sin(u) * Math.Cos(i);
        var z = Math.Sin(u) * Math.Sin(i);
        var days = (utc - new DateTime(2000, 1, 1, 12, 0, 0, DateTimeKind.Utc)).TotalDays;
        var lon = Math.IEEERemainder(Math.Atan2(y, x) / Sky.Rad - (280.46061837 + 360.98564736629 * days), 360);
        return (Math.Asin(z) / Sky.Rad, lon, r / 6378.137);
    }
}

/// <summary>An entry in the Settings list.</summary>
internal sealed record SatelliteChoice(string Id, string Name)
{
    public override string ToString() => Name;
}

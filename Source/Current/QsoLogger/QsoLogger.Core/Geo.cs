using System.Globalization;

namespace QsoLogger.Core;

/// <summary>Latitude and longitude as decimal degrees or ADIF text such as "N052 35.172".</summary>
public static class Geo
{
    public static double? Parse(string? text, bool latitude)
    {
        var t = text?.Trim().ToUpperInvariant() ?? "";
        var max = latitude ? 90 : 180;
        var letters = latitude ? "NS" : "EW";
        double value;
        if (t.Length > 1 && letters.Contains(t[0]))
        {
            var parts = t[1..].Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length != 2 || !Number(parts[0], out var degrees) || !Number(parts[1], out var minutes) ||
                degrees < 0 || minutes < 0 || minutes >= 60) return null;
            value = (degrees + minutes / 60) * (t[0] == letters[1] ? -1 : 1);
        }
        else if (!Number(t, out value)) return null;
        return Math.Abs(value) <= max ? value : null;

        static bool Number(string s, out double n) => double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out n);
    }

    public static string ToAdif(double value, bool latitude)
    {
        var letter = latitude ? (value < 0 ? 'S' : 'N') : (value < 0 ? 'W' : 'E');
        var minutes = Math.Round(Math.Abs(value) * 60, 3);   // round first, so minutes never reach 60
        var degrees = (int)(minutes / 60);
        return string.Create(CultureInfo.InvariantCulture, $"{letter}{degrees:000} {minutes - degrees * 60:00.000}");
    }

    /// <summary>Decimal degrees for showing in a text box; blank if not readable.</summary>
    public static string Show(string? text, bool latitude) =>
        Parse(text, latitude)?.ToString("0.#####", CultureInfo.InvariantCulture) ?? "";
}

namespace QsoLogger.App;

/// <summary>Reading and colouring RST reports: Readability 1-5, Strength 1-9, Tone 1-9 (CW).</summary>
internal static class Rst
{
    public static readonly Color Good = Color.FromArgb(61, 214, 140), Fair = Color.FromArgb(255, 184, 46),
        Bad = Color.FromArgb(255, 77, 77), Unknown = Color.FromArgb(140, 150, 165);

    /// <summary>Returns zeros for blank or non-RST reports, such as FT8 decibel values.</summary>
    public static (int R, int S, int T) Parse(string? text)
    {
        var t = text?.Trim() ?? "";
        static int Digit(string s, int i, int max) => s.Length > i && s[i] >= '1' && s[i] - '0' <= max ? s[i] - '0' : 0;
        var r = Digit(t, 0, 5);
        var strength = Digit(t, 1, 9);
        return r == 0 || strength == 0 ? (0, 0, 0) : (r, strength, Digit(t, 2, 9));
    }

    /// <summary>Strength on a smooth scale: S1 red, through amber at S5, to S9 green.</summary>
    public static Color Strength(string? text)
    {
        var s = Parse(text).S;
        if (s == 0) return Unknown;
        return s <= 5 ? Mix(Bad, Fair, (s - 1) / 4.0) : Mix(Fair, Good, (s - 5) / 4.0);
    }

    /// <summary>Darkens a report colour when it sits on a light panel, so it stays readable.</summary>
    public static Color OnSurface(Color colour) =>
        Theme.Active.Surface.GetBrightness() > 0.6f ? Mix(colour, Color.Black, 0.5) : colour;

    public static Color Mix(Color a, Color b, double t) => Color.FromArgb(
        (int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t));

    /// <summary>Red for a poor report (R 1-2 or S 1-3), amber for fair, green for good.</summary>
    public static Color Colour(string? text)
    {
        var (r, s, _) = Parse(text);
        if (r == 0) return Unknown;
        if (r <= 2 || s <= 3) return Bad;
        return r == 3 || s <= 6 ? Fair : Good;
    }
}

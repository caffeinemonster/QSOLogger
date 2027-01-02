using System.Drawing.Imaging;

namespace QsoLogger.App;

/// <summary>A country name and its position in the flag strip.</summary>
internal sealed record Country(string Name, int Index, string Code)
{
    public override string ToString() => Name;
}

/// <summary>
/// Country names and flags from two small embedded files: countries.txt (code|name)
/// and flags.png (one 24x18 flag per line of the text file, stacked vertically).
/// Both are loaded once, the first time they are needed.
/// </summary>
internal static class Countries
{
    public static readonly IReadOnlyList<Country> All = Load();
    private static readonly Dictionary<string, int> ByName =
        All.ToDictionary(c => c.Name, c => c.Index, StringComparer.OrdinalIgnoreCase);
    private static readonly Bitmap Strip = LoadStrip();
    private static readonly Dictionary<int, Bitmap> Cache = new();

    /// <summary>The flag for a country name, or null if the name is not in the list.</summary>
    public static Bitmap? Flag(string? name)
    {
        if (name is null || !ByName.TryGetValue(name, out var i)) return null;
        if (!Cache.TryGetValue(i, out var flag))
            Cache[i] = flag = Strip.Clone(new Rectangle(0, i * 18, 24, 18), PixelFormat.Format32bppArgb);
        return flag;
    }

    private static Stream Resource(string name) => typeof(Countries).Assembly.GetManifestResourceStream(name)!;

    private static List<Country> Load()
    {
        using var reader = new StreamReader(Resource("countries.txt"));
        return reader.ReadToEnd().Split('\n', StringSplitOptions.RemoveEmptyEntries)
            .Select((line, i) => new Country(line.Split('|')[1].Trim(), i, line.Split('|')[0])).ToList();
    }

    private static Bitmap LoadStrip()
    {
        using var stream = Resource("flags.png");
        using var image = new Bitmap(stream);
        return new Bitmap(image);   // a copy that no longer needs the stream
    }
}

/// <summary>Drop-down list showing each country with its flag. Type a letter to jump to it.</summary>
internal sealed class CountryBox : ComboBox
{
    public CountryBox(string? current = null)
    {
        DropDownStyle = ComboBoxStyle.DropDownList;
        DrawMode = DrawMode.OwnerDrawFixed;
        ItemHeight = 20;
        MaxDropDownItems = 15;
        Items.Add("");   // no country
        Items.AddRange(Countries.All.ToArray<object>());
        // Keep a name imported from elsewhere, even though it has no flag.
        if (!string.IsNullOrEmpty(current) && Countries.Flag(current) is null) Items.Add(current);
    }

    protected override void OnDrawItem(DrawItemEventArgs e)
    {
        e.DrawBackground();
        if (e.Index < 0) return;
        var name = Items[e.Index]?.ToString() ?? "";
        if (Countries.Flag(name) is { } flag) e.Graphics.DrawImage(flag, e.Bounds.X + 2, e.Bounds.Y + 1, 24, 18);
        TextRenderer.DrawText(e.Graphics, name, Font, new Point(e.Bounds.X + 30, e.Bounds.Y + 2), e.ForeColor);
    }
}

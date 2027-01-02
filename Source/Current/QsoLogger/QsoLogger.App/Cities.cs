namespace QsoLogger.App;

/// <summary>
/// Towns per country with grid squares, from GeoNames: the 100 most populous,
/// plus the largest town in every other 4-character grid square.
/// </summary>
internal static class Cities
{
    // cities.txt holds one "country code|town|grid" per line, loaded on first use.
    private static readonly ILookup<string, (string Name, string Grid)> ByCountry = Load();

    private static ILookup<string, (string Name, string Grid)> Load()
    {
        using var reader = new StreamReader(typeof(Cities).Assembly.GetManifestResourceStream("cities.txt")!);
        return reader.ReadToEnd().Split('\n', StringSplitOptions.RemoveEmptyEntries)
            .Select(line => line.Trim().Split('|'))
            .ToLookup(p => p[0], p => (p[1], p[2]));
    }

    public static int Count(string code) => ByCountry[code].Count();

    /// <summary>
    /// Keeps a town box in step with its country box, and fills the grid square when a
    /// listed town is chosen. A grid the user typed themselves is never overwritten.
    /// </summary>
    public static void Link(ComboBox country, ComboBox town, TextBox grid)
    {
        var filled = "";   // the grid we last wrote
        var choices = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        void Reload()
        {
            var code = Countries.All.FirstOrDefault(c => c.Name == country.Text)?.Code ?? "";
            choices.Clear();
            foreach (var (name, square) in ByCountry[code]) choices.TryAdd(name, square);

            var typed = town.Text;
            town.BeginUpdate();
            town.Items.Clear();
            town.Items.AddRange(choices.Keys.OrderBy(n => n).ToArray<object>());
            town.EndUpdate();
            town.Text = typed;
        }

        Reload();
        country.SelectedIndexChanged += (_, _) =>
        {
            // Clear a town and grid that came from the previous country.
            if (filled != "" && grid.Text == filled) { grid.Text = ""; town.Text = ""; }
            Reload();
        };
        town.TextChanged += (_, _) =>
        {
            if (!choices.TryGetValue(town.Text.Trim(), out var square))
            {
                if (filled != "" && grid.Text == filled) grid.Text = "";
                filled = "";
            }
            else if (grid.Text.Trim() == "" || grid.Text == filled)
                grid.Text = filled = square;
        };
    }
}

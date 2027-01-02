namespace QsoLogger.App;

/// <summary>
/// Title bar icons that match the main menu button used to reach each window,
/// in the icon set chosen in Settings. The main menu keeps the application icon.
/// </summary>
internal static class FormIcons
{
    private static string _set = IconSets.MatchTheme;
    // Each icon is made once and reused, so no Windows handles pile up.
    private static readonly Dictionary<string, Icon> Cache = new();

    /// <summary>Called whenever the settings are read.</summary>
    public static void Choose(string set) => _set = set;

    public static void Apply(Form form, Theme theme)
    {
        var name = form switch
        {
            MainForm or ContactForm or LookupForm => "browser",
            GlobeForm => "world",
            SettingsForm => "settings",
            AboutForm => "about",
            _ => null
        };
        if (name is null) return;
        var key = $"{name}|{_set}|{theme.Name}";
        if (!Cache.TryGetValue(key, out var icon))
        {
            using var picture = IconSets.Get(name, _set, theme.Name, theme.Accent);
            Cache[key] = icon = Icon.FromHandle(picture.GetHicon());
        }
        form.Icon = icon;
    }
}

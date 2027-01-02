using System.Globalization;
using QsoLogger.Core;

namespace QsoLogger.App;

/// <summary>The fonts chosen in Settings, one set for the app and one for the world view.</summary>
internal static class UiFont
{
    // All of these ship with Windows.
    public static readonly string[] Families =
        { "Verdana", "Segoe UI", "Tahoma", "Calibri", "Arial", "Trebuchet MS", "Georgia", "Consolas" };
    public static readonly string[] Sizes = { "8", "9", "10", "11", "12", "14" };
    public const string DefaultFamily = "Verdana", DefaultAppSize = "9", DefaultWorldSize = "9";

    // Fonts are created once and reused, so repainting never allocates new ones.
    private static readonly Dictionary<(string, float, FontStyle), Font> Cache = new();
    private static string _appFamily = DefaultFamily, _worldFamily = DefaultFamily;
    private static float _appSize = 9, _worldSize = 9;

    public static void Load(LogStore store)
    {
        var s = store.Settings();
        string Text(string key, string fallback) => s.GetValueOrDefault(key) is { Length: > 0 } v ? v : fallback;
        float Number(string key, string fallback) => float.Parse(Text(key, fallback), CultureInfo.InvariantCulture);
        _appFamily = Text("AppFont", DefaultFamily);
        _worldFamily = Text("WorldFont", DefaultFamily);
        _appSize = Number("AppFontSize", DefaultAppSize);
        _worldSize = Number("WorldFontSize", DefaultWorldSize);
    }

    /// <summary>The app font; extra adds points for headings.</summary>
    public static Font App(float extra = 0, FontStyle style = FontStyle.Regular) => Get(_appFamily, _appSize + extra, style);

    public static Font World(float extra = 0, FontStyle style = FontStyle.Regular) => Get(_worldFamily, _worldSize + extra, style);

    private static Font Get(string family, float size, FontStyle style) =>
        Cache.TryGetValue((family, size, style), out var font) ? font : Cache[(family, size, style)] = new Font(family, size, style);
}

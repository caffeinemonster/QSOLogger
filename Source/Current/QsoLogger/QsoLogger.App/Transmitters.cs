using System.Globalization;
using System.Net;
using System.Text.Json;
using QsoLogger.Core;

namespace QsoLogger.App;

/// <summary>
/// Satellite frequencies from SatNOGS DB (Libre Space Foundation), a public amateur radio database.
/// The whole list is fetched in one request, and only when the user asks.
/// </summary>
internal static class Transmitters
{
    private const string Url = "https://db.satnogs.org/api/transmitters/?format=json";
    private const string Key = "SatFrequencies";

    public static async Task Download(LogStore store)
    {
        using var handler = new HttpClientHandler { AutomaticDecompression = DecompressionMethods.All };
        using var http = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(60) };
        http.DefaultRequestHeaders.UserAgent.ParseAdd("QsoLogger/0.2");
        var found = Parse(await http.GetStringAsync(Url));
        if (found.Count == 0) throw new InvalidDataException("No frequencies were returned.");
        store.SaveSettings(new Dictionary<string, string> { [Key] = JsonSerializer.Serialize(found) });
    }

    /// <summary>Working amateur links, keyed by 5-digit catalogue number; voice links come first.</summary>
    public static Dictionary<string, List<string>> Parse(string json)
    {
        using var doc = JsonDocument.Parse(json);
        static string? Text(JsonElement e, string name) =>
            e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;
        static double? Number(JsonElement e, string name) =>
            e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number ? v.GetDouble() : null;
        static string MHz(double hz) => (hz / 1e6).ToString("0.000", CultureInfo.InvariantCulture);

        return doc.RootElement.EnumerateArray()
            .Where(t => Text(t, "service") == "Amateur" && Text(t, "status") == "active" &&
                        Number(t, "norad_cat_id") is not null && Number(t, "downlink_low") is not null)
            .OrderBy(t => Number(t, "uplink_low") is null)          // two-way links first
            .ThenBy(t => Text(t, "mode") is not ("FM" or "SSB" or "USB"))
            .GroupBy(t => ((int)Number(t, "norad_cat_id")!.Value).ToString("00000"))
            .ToDictionary(g => g.Key, g => g.Select(t =>
                $"{Text(t, "mode")}  down {MHz(Number(t, "downlink_low")!.Value)}" +
                (Number(t, "uplink_low") is { } up ? $"  up {MHz(up)}" : "")).Distinct().ToList());
    }

    public static Dictionary<string, List<string>> Saved(IReadOnlyDictionary<string, string> settings) =>
        settings.TryGetValue(Key, out var json)
            ? JsonSerializer.Deserialize<Dictionary<string, List<string>>>(json)! : new();
}

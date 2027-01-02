using System.Globalization;
using System.Text;

namespace QsoLogger.Core;

public static class Adif
{
    private const string IdTag = "APP_QSOLOGGER_ID";

    public static (List<Qso> Qsos, int Skipped) Parse(string text)
    {
        var list = new List<Qso>();
        var skipped = 0;
        var rec = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var i = 0;
        while ((i = text.IndexOf('<', i)) >= 0)
        {
            var end = text.IndexOf('>', i);
            if (end < 0) break;
            var tag = text[(i + 1)..end].Split(':');
            i = end + 1;
            if (tag[0].Equals("EOH", StringComparison.OrdinalIgnoreCase)) rec.Clear();
            else if (tag[0].Equals("EOR", StringComparison.OrdinalIgnoreCase))
            {
                if (ToQso(rec) is { } q) list.Add(q); else skipped++;
                rec.Clear();
            }
            else if (tag.Length > 1 && int.TryParse(tag[1], out var len) && len >= 0)
            {
                len = Math.Min(len, text.Length - i);
                rec[tag[0]] = text.Substring(i, len);
                i += len;
            }
        }
        return (list, skipped);
    }

    private static DateTimeOffset? When(string? date, string? time)
    {
        if (time?.Length == 4) time += "00";
        return DateTimeOffset.TryParseExact(date + time, "yyyyMMddHHmmss", CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeUniversal, out var t) ? t : null;
    }

    private static Qso? ToQso(Dictionary<string, string> r)
    {
        string? Take(string key) => r.Remove(key, out var v) ? v : null;

        var call = Take("CALL");
        var mode = Take("MODE");
        var date = Take("QSO_DATE");
        var start = When(date, Take("TIME_ON"));
        if (string.IsNullOrWhiteSpace(call) || string.IsNullOrWhiteSpace(mode) || start is null) return null;

        var q = new Qso
        {
            Id = Guid.TryParse(Take(IdTag), out var id) ? id : Guid.NewGuid(),
            Call = call.Trim().ToUpperInvariant(),
            Mode = mode,
            StartUtc = start.Value
        };
        var endDate = Take("QSO_DATE_OFF");
        q.EndUtc = When(endDate ?? date, Take("TIME_OFF"));
        if (endDate is null && q.EndUtc < q.StartUtc) q.EndUtc = q.EndUtc?.AddDays(1);

        foreach (var (name, prop) in Fields.All)
            if (r.TryGetValue(name, out var v) && Fields.Set(q, prop, v)) r.Remove(name);
        foreach (var pair in r) q.Extras[pair.Key] = pair.Value;
        return q;
    }

    public static string Write(IEnumerable<Qso> qsos)
    {
        var sb = new StringBuilder("Exported by QsoLogger\n<ADIF_VER:5>3.1.4\n<EOH>\n");
        void Add(string name, string? v)
        {
            if (!string.IsNullOrEmpty(v)) sb.Append($"<{name}:{v.Length}>{v} ");
        }
        string F(DateTimeOffset? t, string format) =>
            t?.UtcDateTime.ToString(format, CultureInfo.InvariantCulture) ?? "";

        foreach (var q in qsos)
        {
            Add(IdTag, q.Id.ToString());
            Add("QSO_DATE", F(q.StartUtc, "yyyyMMdd"));
            Add("TIME_ON", F(q.StartUtc, "HHmmss"));
            Add("QSO_DATE_OFF", F(q.EndUtc, "yyyyMMdd"));
            Add("TIME_OFF", F(q.EndUtc, "HHmmss"));
            foreach (var (name, prop) in Fields.All) Add(name, Fields.Get(q, prop));
            foreach (var pair in q.Extras) Add(pair.Key, pair.Value);
            sb.Append("<EOR>\n");
        }
        return sb.ToString();
    }
}

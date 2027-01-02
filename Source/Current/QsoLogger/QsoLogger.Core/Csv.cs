using System.Globalization;
using System.Text;

namespace QsoLogger.Core;

/// <summary>Spreadsheet export: one row per contact, ADIF names as column headings.</summary>
public static class Csv
{
    public static string Write(IEnumerable<Qso> qsos)
    {
        var sb = new StringBuilder("QSO_DATE_TIME_UTC,END_UTC," + string.Join(",", Fields.All.Select(f => f.Adif)) + "\r\n");
        string Time(DateTimeOffset? t) => t?.UtcDateTime.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) ?? "";

        foreach (var q in qsos)
        {
            var cells = new[] { Time(q.StartUtc), Time(q.EndUtc) }.Concat(Fields.All.Select(f => Fields.Get(q, f.Prop)));
            sb.Append(string.Join(",", cells.Select(Cell))).Append("\r\n");
        }
        return sb.ToString();
    }

    private static string Cell(string? value)
    {
        var v = value ?? "";
        // Stop spreadsheets running imported text as a formula (reports such as -12 are left alone).
        if (v.Length > 0 && (v[0] is '=' or '@' || (v[0] is '+' or '-' && !v.Skip(1).All(char.IsDigit)))) v = "'" + v;
        return v.IndexOfAny(new[] { ',', '"', '\r', '\n' }) < 0 ? v : "\"" + v.Replace("\"", "\"\"") + "\"";
    }
}

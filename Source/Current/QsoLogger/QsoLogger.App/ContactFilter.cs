namespace QsoLogger.App;

/// <summary>The choices for which contacts appear on the globe: by count, by age, or all.</summary>
internal static class ContactFilter
{
    public const string Default = "Latest 25";

    public static readonly string[] Options =
    {
        "Latest 10", "Latest 25", "Latest 50", "Latest 100", "Latest 200",
        "Last hour", "Last 6 hours", "Last 24 hours", "Last 7 days", "Last 30 days", "Last 12 months",
        "All contacts"
    };

    /// <summary>The saved choice, falling back to the older count-only setting.</summary>
    public static string Saved(IReadOnlyDictionary<string, string> settings)
    {
        var choice = settings.GetValueOrDefault("WvShow") ?? "Latest " + settings.GetValueOrDefault("WvRecent");
        return Options.Contains(choice) ? choice : Default;
    }

    /// <summary>Filters a list that is already sorted newest first.</summary>
    public static IEnumerable<T> Apply<T>(IEnumerable<T> newestFirst, Func<T, DateTimeOffset> time, string choice, DateTimeOffset now)
    {
        if (choice.StartsWith("Latest ")) return newestFirst.Take(int.Parse(choice[7..]));
        DateTimeOffset? since = choice switch
        {
            "Last hour" => now.AddHours(-1),
            "Last 6 hours" => now.AddHours(-6),
            "Last 24 hours" => now.AddHours(-24),
            "Last 7 days" => now.AddDays(-7),
            "Last 30 days" => now.AddDays(-30),
            "Last 12 months" => now.AddMonths(-12),
            _ => null
        };
        return since is null ? newestFirst : newestFirst.Where(item => time(item) >= since);
    }
}

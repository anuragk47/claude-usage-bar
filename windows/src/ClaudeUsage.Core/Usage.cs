using System.Globalization;
using System.Text.Json;

namespace ClaudeUsage.Core;

/// <summary>One usage limit, e.g. the 5-hour session or the 7-day limit.</summary>
public sealed record UsageWindow(string Id, string Title, double Percent, DateTimeOffset? ResetsAt);

/// <summary>Everything one successful fetch returned.</summary>
public sealed record UsageSnapshot(IReadOnlyList<UsageWindow> Windows, string? Account, DateTimeOffset FetchedAt)
{
    public const string SessionId = "five_hour";
    public const string WeeklyId = "seven_day";

    public UsageWindow? Session => Windows.FirstOrDefault(w => w.Id == SessionId);
    public UsageWindow? Weekly => Windows.FirstOrDefault(w => w.Id == WeeklyId);

    /// <summary>Weekly limits for single models (Opus, Sonnet…), when the plan has them.</summary>
    public IEnumerable<UsageWindow> ModelLimits => Windows.Where(w => w.Id != SessionId && w.Id != WeeklyId);
}

/// <summary>
/// Reads the usage JSON that both Anthropic's OAuth usage endpoint and claude.ai's
/// /api/organizations/{id}/usage return: { "five_hour": { "utilization": 58, "resets_at": "…" }, … }.
/// Same rules as the Mac app's UsageStore.parse.
/// </summary>
public static class UsageParser
{
    static readonly Dictionary<string, string> Titles = new()
    {
        ["five_hour"] = "Current session",
        ["seven_day"] = "This week",
        ["seven_day_opus"] = "Opus",
        ["seven_day_sonnet"] = "Sonnet",
        ["seven_day_oauth_apps"] = "Apps",
    };

    static readonly string[] Order = { "five_hour", "seven_day", "seven_day_opus", "seven_day_sonnet" };

    public static IReadOnlyList<UsageWindow> Parse(string json) => Parse(JsonDocument.Parse(json).RootElement);

    public static IReadOnlyList<UsageWindow> Parse(JsonElement usage)
    {
        var result = new List<UsageWindow>();
        if (usage.ValueKind != JsonValueKind.Object) return result;
        foreach (var prop in usage.EnumerateObject())
        {
            var value = prop.Value;
            if (value.ValueKind != JsonValueKind.Object) continue;
            if (!value.TryGetProperty("utilization", out var util) || util.ValueKind != JsonValueKind.Number) continue;
            DateTimeOffset? resets = null;
            if (value.TryGetProperty("resets_at", out var r) && r.ValueKind == JsonValueKind.String)
                resets = ParseDate(r.GetString());
            result.Add(new UsageWindow(prop.Name, TitleFor(prop.Name), util.GetDouble(), resets));
        }
        return result
            .OrderBy(w => Array.IndexOf(Order, w.Id) is var i && i >= 0 ? i : 99)
            .ThenBy(w => w.Id, StringComparer.Ordinal)
            .ToList();
    }

    public static string TitleFor(string key)
    {
        if (Titles.TryGetValue(key, out var title)) return title;
        var words = key.Replace("seven_day_", "").Replace('_', ' ');
        return CultureInfo.InvariantCulture.TextInfo.ToTitleCase(words);
    }

    public static DateTimeOffset? ParseDate(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        return DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var d) ? d : null;
    }
}

/// <summary>What a fetch from either source came back with.</summary>
public abstract record FetchResult
{
    public sealed record Success(UsageSnapshot Snapshot) : FetchResult;

    /// <summary>The sign-in has lapsed or was never there; the person has to act.</summary>
    public sealed record SignedOut(string Message) : FetchResult;

    /// <summary>HTTP 429.</summary>
    public sealed record RateLimited(TimeSpan? RetryAfter) : FetchResult;

    /// <summary>Network trouble, timeouts, server errors: worth trying again later.</summary>
    public sealed record Failed(string Message) : FetchResult;
}

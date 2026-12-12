using System.Globalization;

namespace ClaudeUsage.Core;

/// <summary>The words the tray tooltip and the flyout use for times.</summary>
public static class Format
{
    /// <summary>"in 1 hr 48 min", "in 12 min", "in 2 days 4 hr", "now".</summary>
    public static string Relative(DateTimeOffset at, DateTimeOffset now)
    {
        var secs = (long)Math.Floor((at - now).TotalSeconds);
        if (secs <= 0) return "now";
        long d = secs / 86400, h = secs % 86400 / 3600, m = secs % 3600 / 60;
        if (d > 0) return h > 0 ? $"in {d} {Plural(d, "day")} {h} hr" : $"in {d} {Plural(d, "day")}";
        if (h > 0) return m > 0 ? $"in {h} hr {m} min" : $"in {h} hr";
        return $"in {Math.Max(m, 1)} min";
    }

    /// <summary>"7:31 PM" today, otherwise "Thu, 9:30 AM", in the person's own time format.</summary>
    public static string Clock(DateTimeOffset at, DateTimeOffset now, TimeZoneInfo? zone = null, CultureInfo? culture = null)
    {
        zone ??= TimeZoneInfo.Local;
        culture ??= CultureInfo.CurrentCulture;
        var local = TimeZoneInfo.ConvertTime(at, zone);
        var today = TimeZoneInfo.ConvertTime(now, zone);
        var time = local.ToString("t", culture);
        return local.Date == today.Date ? time : $"{local.ToString("ddd", culture)}, {time}";
    }

    /// <summary>The reset line under a bar.</summary>
    public static string ResetLine(UsageWindow w, DateTimeOffset now)
    {
        if (w.ResetsAt is not { } at) return "";
        if (w.Percent >= 100) return $"Available again at {Clock(at, now)}";
        return w.Id == UsageSnapshot.SessionId ? $"Resets {Relative(at, now)}" : $"Resets {Clock(at, now)}";
    }

    /// <summary>Footer text: "Updated just now", "Updated 3 min ago", "Updated 2 hr ago".</summary>
    public static string Updated(DateTimeOffset? at, DateTimeOffset now)
    {
        if (at is null) return "Not updated yet";
        var mins = (int)Math.Floor((now - at.Value).TotalMinutes);
        if (mins < 1) return "Updated just now";
        if (mins < 60) return $"Updated {mins} min ago";
        var hrs = mins / 60;
        return hrs < 24 ? $"Updated {hrs} hr ago" : $"Updated {hrs / 24} {Plural(hrs / 24, "day")} ago";
    }

    /// <summary>
    /// The tray tooltip, e.g. "Claude · Session 78% (resets in 1 hr 48 min) · Week 34%".
    /// Windows cuts tooltips at 127 characters, so it is kept under that.
    /// </summary>
    public static string Tooltip(UsageSnapshot? snap, DateTimeOffset now, bool includeWeekly, string? problem = null)
    {
        string text;
        if (snap?.Session is not { } s)
        {
            text = problem is null ? "Claude Usage" : $"Claude Usage · {problem}";
        }
        else
        {
            text = $"Claude · Session {Levels.Whole(s.Percent)}%";
            if (s.ResetsAt is { } at) text += $" (resets {Relative(at, now)})";
            if (includeWeekly && snap.Weekly is { } w) text += $" · Week {Levels.Whole(w.Percent)}%";
            if (problem is not null) text += $" · {problem}";
        }
        return text.Length <= 127 ? text : text.Substring(0, 126) + "…";
    }

    static string Plural(long n, string word) => n == 1 ? word : word + "s";
}

namespace ClaudeUsage.Core;

/// <summary>What the scheduler knows when it decides when to fetch next.</summary>
public sealed record PollContext
{
    public DateTimeOffset Now { get; init; }

    /// <summary>Last known session %, or null before the first fetch.</summary>
    public double? SessionPercent { get; init; }

    /// <summary>Every known reset time (session, weekly, model limits).</summary>
    public IReadOnlyList<DateTimeOffset> ResetTimes { get; init; } = Array.Empty<DateTimeOffset>();

    /// <summary>No keyboard or mouse input for 10 minutes.</summary>
    public bool Idle { get; init; }

    /// <summary>Locked, asleep, display off, or offline: no fetching at all.</summary>
    public bool Paused { get; init; }

    /// <summary>Windows battery saver is on.</summary>
    public bool EnergySaver { get; init; }

    /// <summary>Failed fetches in a row (0 after a success).</summary>
    public int Failures { get; init; }

    /// <summary>Set when the last fetch was rate limited (HTTP 429).</summary>
    public bool RateLimited { get; init; }

    /// <summary>The Retry-After the server sent with a 429, if any.</summary>
    public TimeSpan? RetryAfter { get; init; }

    /// <summary>-1…1, spreads retries so many PCs don't retry in step. 0 in tests.</summary>
    public double Jitter { get; init; }
}

/// <summary>
/// When to fetch next. See "Usage data and polling" in the Windows implementation plan:
/// every 2 min normally, faster near the limit, slower when idle, never while paused,
/// and always just after a known reset.
/// </summary>
public static class PollPolicy
{
    public static readonly TimeSpan Normal = TimeSpan.FromMinutes(2);
    public static readonly TimeSpan NearLimit = TimeSpan.FromSeconds(60);
    public static readonly TimeSpan AtEdge = TimeSpan.FromSeconds(30);
    public static readonly TimeSpan IdleInterval = TimeSpan.FromMinutes(10);
    public static readonly TimeSpan AfterReset = TimeSpan.FromSeconds(5);
    public static readonly TimeSpan MinRateLimitWait = TimeSpan.FromMinutes(5);
    public static readonly TimeSpan Minimum = TimeSpan.FromSeconds(5);
    public static readonly TimeSpan IdleThreshold = TimeSpan.FromMinutes(10);

    /// <summary>A fetch counts as fresh enough for opening the flyout for this long.</summary>
    public static readonly TimeSpan FreshFor = TimeSpan.FromSeconds(30);

    /// <summary>Each fetch gives up after this long, so it can never hang.</summary>
    public static readonly TimeSpan RequestTimeout = TimeSpan.FromSeconds(15);

    static readonly TimeSpan[] Backoff =
    {
        TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(2), TimeSpan.FromMinutes(4),
        TimeSpan.FromMinutes(8), TimeSpan.FromMinutes(15),
    };

    /// <summary>The delay until the next fetch, or null to wait for an event (unlock, resume, network back).</summary>
    public static TimeSpan? NextDelay(PollContext c)
    {
        if (c.Paused) return null;

        TimeSpan delay;
        if (c.RateLimited)
        {
            delay = c.RetryAfter is { } ra && ra > MinRateLimitWait ? ra : MinRateLimitWait;
        }
        else if (c.Failures > 0)
        {
            var b = Backoff[Math.Min(c.Failures, Backoff.Length) - 1];
            delay = b.Times(1 + 0.2 * Num.Clamp(c.Jitter, -1, 1));
        }
        else
        {
            var pct = c.SessionPercent ?? 0;
            if (pct >= 100)
            {
                // Limit reached: nothing changes until the reset. Fetch just after it (capped below);
                // if the reset time is unknown, check now and then.
                delay = c.Idle ? IdleInterval : Normal.Times(5);
            }
            else
            {
                delay = c.Idle ? IdleInterval
                    : pct >= Levels.CriticalAt ? AtEdge
                    : pct >= Levels.WarningAt ? NearLimit
                    : Normal;
                if (c.EnergySaver) delay = delay.Times(2);
            }
        }

        // Always fetch right after a reset, so the icon empties straight away.
        foreach (var reset in c.ResetTimes)
        {
            var untilReset = reset - c.Now + AfterReset;
            if (untilReset > TimeSpan.Zero && untilReset < delay) delay = untilReset;
        }

        return delay < Minimum ? Minimum : delay;
    }
}

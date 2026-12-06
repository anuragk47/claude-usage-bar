// Plain checks for ClaudeUsage.Core, with no test framework so they run anywhere:
//   dotnet run --project windows/tests/ClaudeUsage.Core.Checks
// Exits with code 1 if any check fails.
using System.Globalization;
using ClaudeUsage.Core;

var failures = 0;
void Check(string name, bool ok, string? detail = null)
{
    Console.WriteLine($"{(ok ? "ok  " : "FAIL")} {name}{(ok || detail is null ? "" : $"  ({detail})")}");
    if (!ok) failures++;
}
void Equal<T>(string name, T expected, T actual) =>
    Check(name, EqualityComparer<T>.Default.Equals(expected, actual), $"expected {expected}, got {actual}");

var now = new DateTimeOffset(2026, 12, 7, 12, 0, 0, TimeSpan.Zero);

// ---- Parsing (same shape both endpoints return) ----
var json = """
{
  "five_hour": { "utilization": 78.4, "resets_at": "2026-12-07T13:48:00.123+00:00" },
  "seven_day": { "utilization": 34, "resets_at": "2026-12-10T04:00:00Z" },
  "seven_day_sonnet": { "utilization": 12, "resets_at": null },
  "seven_day_opus": null,
  "extra_usage": { "is_enabled": false }
}
""";
var windows = UsageParser.Parse(json);
Equal("parse: keeps only limits with a utilization", 3, windows.Count);
Equal("parse: session first", "five_hour", windows[0].Id);
Equal("parse: weekly second", "seven_day", windows[1].Id);
Equal("parse: session title", "Current session", windows[0].Title);
Equal("parse: weekly title", "This week", windows[1].Title);
Equal("parse: model title", "Sonnet", windows[2].Title);
Equal("parse: percent", 78.4, windows[0].Percent);
Equal("parse: fractional-second date", new DateTimeOffset(2026, 12, 7, 13, 48, 0, 123, TimeSpan.Zero), windows[0].ResetsAt);
Equal("parse: null reset", null, windows[2].ResetsAt);
Equal("parse: unknown key title", "Oauth Apps Beta", UsageParser.TitleFor("seven_day_oauth_apps_beta"));
var snap = new UsageSnapshot(windows, "Max plan", now);
Equal("snapshot: session", 78.4, snap.Session!.Percent);
Equal("snapshot: weekly", 34.0, snap.Weekly!.Percent);
Equal("snapshot: model limits", 1, snap.ModelLimits.Count());

// ---- Levels and icon steps ----
Equal("level 74.9", UsageLevel.Normal, Levels.For(74.9));
Equal("level 75", UsageLevel.Warning, Levels.For(75));
Equal("level 89.9", UsageLevel.Warning, Levels.For(89.9));
Equal("level 90", UsageLevel.Critical, Levels.For(90));
Equal("level 100", UsageLevel.Full, Levels.For(100));
Equal("badge warning", "Getting close", Levels.Badge(UsageLevel.Warning));
Equal("badge normal", null, Levels.Badge(UsageLevel.Normal));
Equal("step 0", 0, Levels.IconStep(0));
Equal("step 1 shows a sliver", 5, Levels.IconStep(1));
Equal("step 77 → 75", 75, Levels.IconStep(77));
Equal("step 78 → 80", 80, Levels.IconStep(78));
Equal("step 99 stays below full", 95, Levels.IconStep(99));
Equal("step 100", 100, Levels.IconStep(100));
Equal("step clamps above 100", 100, Levels.IconStep(130));
Equal("icon text 78.4", "78", Levels.IconText(78.4));
Equal("icon text 99.6", "100", Levels.IconText(99.6));
Equal("icon text at limit", "!", Levels.IconText(100));

// ---- Formatting ----
Equal("relative 1h48m", "in 1 hr 48 min", Format.Relative(now.AddMinutes(108), now));
Equal("relative 1h48m30s", "in 1 hr 48 min", Format.Relative(now.AddSeconds(108 * 60 + 30), now));
Equal("relative 59m59s", "in 59 min", Format.Relative(now.AddSeconds(3599), now));
Equal("relative exactly 2 hr", "in 2 hr", Format.Relative(now.AddHours(2), now));
Equal("relative 20s", "in 1 min", Format.Relative(now.AddSeconds(20), now));
Equal("relative days", "in 2 days 4 hr", Format.Relative(now.AddHours(52), now));
Equal("relative 1 day", "in 1 day", Format.Relative(now.AddHours(24), now));
Equal("relative past", "now", Format.Relative(now.AddSeconds(-5), now));
var us = CultureInfo.GetCultureInfo("en-US");
Equal("clock same day", "1:48 PM", Spaces(Format.Clock(now.AddMinutes(108), now, TimeZoneInfo.Utc, us)));
Equal("clock other day", "Thu, 4:00 AM", Spaces(Format.Clock(new DateTimeOffset(2026, 12, 10, 4, 0, 0, TimeSpan.Zero), now, TimeZoneInfo.Utc, us)));
Equal("updated just now", "Updated just now", Format.Updated(now.AddSeconds(-20), now));
Equal("updated 12 min", "Updated 12 min ago", Format.Updated(now.AddMinutes(-12), now));
Equal("updated 2 hr", "Updated 2 hr ago", Format.Updated(now.AddMinutes(-130), now));
Equal("tooltip", "Claude · Session 78% (resets in 1 hr 48 min) · Week 34%", Format.Tooltip(snap, now, true));
Equal("tooltip without weekly", "Claude · Session 78% (resets in 1 hr 48 min)", Format.Tooltip(snap, now, false));
Equal("tooltip signed out", "Claude Usage · Signed out", Format.Tooltip(null, now, true, "Signed out"));
Check("tooltip under 128 chars", Format.Tooltip(snap, now, true, new string('x', 200)).Length <= 127);

// ---- Polling policy (one check per row of the plan's polling table) ----
TimeSpan? Next(PollContext c) => PollPolicy.NextDelay(c);
var baseCtx = new PollContext { Now = now, SessionPercent = 40 };
Equal("poll: normal every 2 min", TimeSpan.FromMinutes(2), Next(baseCtx));
Equal("poll: before first fetch", TimeSpan.FromMinutes(2), Next(baseCtx with { SessionPercent = null }));
Equal("poll: 75% every 60 s", TimeSpan.FromSeconds(60), Next(baseCtx with { SessionPercent = 75 }));
Equal("poll: 90% every 30 s", TimeSpan.FromSeconds(30), Next(baseCtx with { SessionPercent = 92 }));
Equal("poll: idle every 10 min", TimeSpan.FromMinutes(10), Next(baseCtx with { Idle = true }));
Equal("poll: idle beats near-limit", TimeSpan.FromMinutes(10), Next(baseCtx with { Idle = true, SessionPercent = 92 }));
Equal("poll: paused", null, Next(baseCtx with { Paused = true }));
Equal("poll: battery saver doubles", TimeSpan.FromMinutes(4), Next(baseCtx with { EnergySaver = true }));
Equal("poll: battery saver at 90%", TimeSpan.FromSeconds(60), Next(baseCtx with { EnergySaver = true, SessionPercent = 95 }));
Equal("poll: limit reached waits for reset + 5 s", TimeSpan.FromMinutes(7) + TimeSpan.FromSeconds(5),
    Next(baseCtx with { SessionPercent = 100, ResetTimes = new[] { now.AddMinutes(7) } }));
Equal("poll: limit reached, reset unknown", TimeSpan.FromMinutes(10), Next(baseCtx with { SessionPercent = 100 }));
Equal("poll: reset soon cuts the wait", TimeSpan.FromSeconds(50),
    Next(baseCtx with { ResetTimes = new[] { now.AddSeconds(45) } }));
Equal("poll: past reset ignored", TimeSpan.FromMinutes(2), Next(baseCtx with { ResetTimes = new[] { now.AddMinutes(-3) } }));
Equal("poll: weekly reset also counts", TimeSpan.FromSeconds(65),
    Next(baseCtx with { ResetTimes = new[] { now.AddHours(3), now.AddMinutes(1) } }));
Equal("poll: 1st failure 1 min", TimeSpan.FromMinutes(1), Next(baseCtx with { Failures = 1 }));
Equal("poll: 3rd failure 4 min", TimeSpan.FromMinutes(4), Next(baseCtx with { Failures = 3 }));
Equal("poll: 9th failure capped at 15 min", TimeSpan.FromMinutes(15), Next(baseCtx with { Failures = 9 }));
Equal("poll: jitter +20%", TimeSpan.FromMinutes(4.8), Next(baseCtx with { Failures = 3, Jitter = 1 }));
Equal("poll: 429 without Retry-After", TimeSpan.FromMinutes(5), Next(baseCtx with { RateLimited = true }));
Equal("poll: 429 short Retry-After still 5 min", TimeSpan.FromMinutes(5), Next(baseCtx with { RateLimited = true, RetryAfter = TimeSpan.FromSeconds(30) }));
Equal("poll: 429 long Retry-After", TimeSpan.FromMinutes(12), Next(baseCtx with { RateLimited = true, RetryAfter = TimeSpan.FromMinutes(12) }));
Equal("poll: never under 5 s", TimeSpan.FromSeconds(5), Next(baseCtx with { ResetTimes = new[] { now.AddSeconds(-4) } }));

// Hours idle: about 6 fetches an hour, not 30.
var t = now; var count = 0;
while (t < now.AddHours(1)) { t += Next(baseCtx with { Now = t, Idle = true })!.Value; count++; }
Equal("poll: idle hour ≈ 6 fetches", 6, count);

// ---- Claude Code credentials ----
var credJson = """{"claudeAiOauth":{"accessToken":"sk-ant-oat01-abc","refreshToken":"r","expiresAt":1796600000000,"subscriptionType":"max"}}""";
var creds = ClaudeCodeCredentials.Parse(credJson);
Equal("creds: token", "sk-ant-oat01-abc", creds.Token);
Equal("creds: plan capitalised", "Max", creds.Plan);
Equal("creds: expiry", DateTimeOffset.FromUnixTimeMilliseconds(1796600000000), creds.ExpiresAt);
Check("creds: expired check", creds.IsExpired(DateTimeOffset.FromUnixTimeMilliseconds(1796600000000).AddSeconds(-10)));
Check("creds: not expired", !creds.IsExpired(DateTimeOffset.FromUnixTimeMilliseconds(1796600000000).AddHours(-1)));
var tmp = Path.Combine(Path.GetTempPath(), $"cu-{Guid.NewGuid():N}.json");
File.WriteAllText(tmp, credJson);
Equal("creds: read file", "sk-ant-oat01-abc", ClaudeCodeCredentials.Read(tmp).Token);
File.Delete(tmp);
Check("creds: missing file message", Throws(() => ClaudeCodeCredentials.Read(tmp), "isn't signed in"));
Check("creds: bad json message", Throws(() => ClaudeCodeCredentials.Parse("""{"x":1}"""), "format"));

// ---- Web answers ----
Equal("web: request id", "abc", WebScript.RequestId("""{"id":"abc","signedOut":true}"""));
Check("web: signed out", WebScript.Interpret("""{"id":"a","signedOut":true}""", now) is FetchResult.SignedOut);
Check("web: rate limited", WebScript.Interpret("""{"id":"a","rateLimited":true,"retryAfter":"120"}""", now)
    is FetchResult.RateLimited { RetryAfter.TotalSeconds: 120 });
Check("web: error", WebScript.Interpret("""{"id":"a","error":"claude.ai answered HTTP 500"}""", now)
    is FetchResult.Failed { Message: "claude.ai answered HTTP 500." });
var ok = WebScript.Interpret("""{"id":"a","org":"Anurag's org","usage":{"five_hour":{"utilization":10,"resets_at":null}}}""", now);
Check("web: success", ok is FetchResult.Success { Snapshot.Account: "Anurag's org" } s2 && s2.Snapshot.Session!.Percent == 10);
Check("web: script has the id", WebScript.Build("req-7").Contains("\"req-7\""));

Console.WriteLine(failures == 0 ? "\nAll checks passed." : $"\n{failures} check(s) failed.");
return failures == 0 ? 0 : 1;

// .NET on ICU puts a narrow no-break space before AM/PM.
static string Spaces(string s) => s.Replace('\u202F', ' ').Replace('\u00A0', ' ');

static bool Throws(Action a, string contains)
{
    try { a(); return false; }
    catch (ClaudeCodeCredentials.Failure f) { return f.Message.Contains(contains); }
}

using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;

namespace ClaudeUsage.Core;

/// <summary>
/// Claude Code's saved sign-in. On Windows it lives in %USERPROFILE%\.claude\.credentials.json
/// (or under CLAUDE_CONFIG_DIR when that is set), with the same JSON the Mac keychain item holds.
/// </summary>
public sealed record ClaudeCodeCredentials(string Token, DateTimeOffset? ExpiresAt, string? Plan)
{
    public bool IsExpired(DateTimeOffset now) => ExpiresAt is { } e && e < now.AddSeconds(30);

    public sealed class Failure : Exception
    {
        public Failure(string message) : base(message) { }
    }

    public static string DefaultPath()
    {
        var configDir = Environment.GetEnvironmentVariable("CLAUDE_CONFIG_DIR");
        if (string.IsNullOrWhiteSpace(configDir))
            configDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".claude");
        return Path.Combine(configDir, ".credentials.json");
    }

    public static ClaudeCodeCredentials Read(string? path = null)
    {
        path ??= DefaultPath();
        string json;
        try
        {
            json = File.ReadAllText(path);
        }
        catch (Exception e) when (e is FileNotFoundException or DirectoryNotFoundException)
        {
            throw new Failure("Claude Code isn't signed in on this PC. Sign in to Claude Code first, or use claude.ai sign-in.");
        }
        catch (Exception e)
        {
            throw new Failure($"Couldn't read Claude Code's sign-in ({e.Message}).");
        }
        return Parse(json);
    }

    public static ClaudeCodeCredentials Parse(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            var oauth = doc.RootElement.GetProperty("claudeAiOauth");
            var token = oauth.GetProperty("accessToken").GetString();
            if (string.IsNullOrEmpty(token)) throw new KeyNotFoundException();
            DateTimeOffset? expires = oauth.TryGetProperty("expiresAt", out var e) && e.ValueKind == JsonValueKind.Number
                ? DateTimeOffset.FromUnixTimeMilliseconds(e.GetInt64())
                : null;
            string? plan = oauth.TryGetProperty("subscriptionType", out var p) && p.ValueKind == JsonValueKind.String
                ? Capitalize(p.GetString()!)
                : null;
            return new ClaudeCodeCredentials(token, expires, plan);
        }
        catch (Exception e) when (e is JsonException or KeyNotFoundException or InvalidOperationException)
        {
            throw new Failure("Claude Code's sign-in isn't in a format this app understands.");
        }
    }

    static string Capitalize(string s) => s.Length == 0 ? s : char.ToUpperInvariant(s[0]) + s.Substring(1);
}

/// <summary>Anthropic's usage endpoint, called with Claude Code's sign-in (same request as the Mac app).</summary>
public sealed class AnthropicUsageClient
{
    public const string ExpiredMessage = "Claude Code's sign-in has expired. It renews itself only when you use Claude Code.";
    static readonly Uri Endpoint = new("https://api.anthropic.com/api/oauth/usage");

    readonly HttpClient http;

    public AnthropicUsageClient(HttpClient? http = null)
    {
        this.http = http ?? new HttpClient { Timeout = PollPolicy.RequestTimeout };
    }

    public async Task<FetchResult> FetchAsync(ClaudeCodeCredentials creds, CancellationToken ct = default)
    {
        if (creds.IsExpired(DateTimeOffset.UtcNow)) return new FetchResult.SignedOut(ExpiredMessage);
        using var request = new HttpRequestMessage(HttpMethod.Get, Endpoint);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", creds.Token);
        request.Headers.Add("anthropic-beta", "oauth-2025-04-20");
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        try
        {
            using var response = await http.SendAsync(request, ct).ConfigureAwait(false);
            if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
                return new FetchResult.SignedOut(ExpiredMessage);
            if (response.StatusCode == HttpStatusCode.TooManyRequests)
                return new FetchResult.RateLimited(response.Headers.RetryAfter?.Delta);
            if (!response.IsSuccessStatusCode)
                return new FetchResult.Failed($"The usage request failed (HTTP {(int)response.StatusCode}).");
            var body = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
            var windows = UsageParser.Parse(body);
            var account = creds.Plan is { } plan ? $"{plan} plan · via Claude Code" : "Via Claude Code";
            return new FetchResult.Success(new UsageSnapshot(windows, account, DateTimeOffset.UtcNow));
        }
        catch (TaskCanceledException) when (!ct.IsCancellationRequested)
        {
            return new FetchResult.Failed("Anthropic isn't responding. Check your internet connection.");
        }
        catch (HttpRequestException e)
        {
            return new FetchResult.Failed($"Couldn't reach Anthropic ({e.Message}).");
        }
        catch (JsonException)
        {
            return new FetchResult.Failed("Anthropic sent an unexpected response.");
        }
    }
}

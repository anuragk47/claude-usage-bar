using System.Text.Json;

namespace ClaudeUsage.Core;

/// <summary>
/// The script the hidden claude.ai page runs to read usage (the same requests as the Mac app),
/// and the reading of its answer. The script posts its answer back with
/// window.chrome.webview.postMessage, because WebView2's ExecuteScriptAsync doesn't wait for promises.
/// </summary>
public static class WebScript
{
    public static string Build(string requestId) => """
        (async () => {
          const id = "__ID__";
          const reply = (o) => window.chrome.webview.postMessage(JSON.stringify(Object.assign({id}, o)));
          try {
            const get = (url) => {
              const c = new AbortController();
              const t = setTimeout(() => c.abort(), 15000);
              return fetch(url, {credentials: 'include', signal: c.signal}).finally(() => clearTimeout(t));
            };
            const o = await get('/api/organizations');
            if (o.status === 401 || o.status === 403) return reply({signedOut: true});
            if (o.status === 429) return reply({rateLimited: true, retryAfter: o.headers.get('Retry-After')});
            if (!o.ok) return reply({error: 'claude.ai answered HTTP ' + o.status});
            const orgs = await o.json();
            if (!Array.isArray(orgs) || orgs.length === 0) return reply({signedOut: true});
            const org = orgs.find(x => (x.capabilities || []).includes('chat')) || orgs[0];
            const u = await get('/api/organizations/' + org.uuid + '/usage');
            if (u.status === 401 || u.status === 403) return reply({signedOut: true});
            if (u.status === 429) return reply({rateLimited: true, retryAfter: u.headers.get('Retry-After')});
            if (!u.ok) return reply({error: 'The usage request failed (HTTP ' + u.status + ')'});
            reply({org: org.name, usage: await u.json()});
          } catch (e) {
            reply({error: e && e.name === 'AbortError' ? "claude.ai isn't responding" : String(e && e.message || e)});
          }
        })();
        """.Replace("__ID__", requestId);

    /// <summary>The request id in a posted answer, to match it to the fetch that asked.</summary>
    public static string? RequestId(string message)
    {
        try
        {
            using var doc = JsonDocument.Parse(message);
            return doc.RootElement.TryGetProperty("id", out var id) ? id.GetString() : null;
        }
        catch (JsonException) { return null; }
    }

    public const string SignedOutMessage = "You're signed out of claude.ai. Sign in again.";

    public static FetchResult Interpret(string message, DateTimeOffset now)
    {
        try
        {
            using var doc = JsonDocument.Parse(message);
            var root = doc.RootElement;
            if (root.TryGetProperty("signedOut", out var so) && so.ValueKind == JsonValueKind.True)
                return new FetchResult.SignedOut(SignedOutMessage);
            if (root.TryGetProperty("rateLimited", out var rl) && rl.ValueKind == JsonValueKind.True)
            {
                TimeSpan? retry = root.TryGetProperty("retryAfter", out var ra) && ra.ValueKind == JsonValueKind.String
                                  && double.TryParse(ra.GetString(), out var secs) ? TimeSpan.FromSeconds(secs) : null;
                return new FetchResult.RateLimited(retry);
            }
            if (root.TryGetProperty("error", out var err) && err.ValueKind == JsonValueKind.String)
                return new FetchResult.Failed(err.GetString() + ".");
            if (!root.TryGetProperty("usage", out var usage))
                return new FetchResult.Failed("claude.ai sent an unexpected response.");
            var account = root.TryGetProperty("org", out var org) && org.ValueKind == JsonValueKind.String ? org.GetString() : null;
            return new FetchResult.Success(new UsageSnapshot(UsageParser.Parse(usage), account, now));
        }
        catch (JsonException)
        {
            return new FetchResult.Failed("claude.ai sent an unexpected response.");
        }
    }
}

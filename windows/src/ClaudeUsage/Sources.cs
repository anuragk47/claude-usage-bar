using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Interop;
using ClaudeUsage.Core;
using Microsoft.Web.WebView2.Core;

namespace ClaudeUsage;

interface IUsageSource
{
    Task<FetchResult> FetchAsync(CancellationToken ct);
}

/// <summary>Sample numbers for screenshots and automated QA (CLAUDE_USAGE_DEMO="session,weekly").</summary>
sealed class DemoSource : IUsageSource
{
    readonly double session, weekly;

    DemoSource(double session, double weekly)
    {
        this.session = session;
        this.weekly = weekly;
    }

    public static DemoSource? FromEnvironment()
    {
        var value = Environment.GetEnvironmentVariable("CLAUDE_USAGE_DEMO");
        if (string.IsNullOrWhiteSpace(value)) return null;
        var parts = value.Split(',');
        double Read(int i, double fallback) =>
            parts.Length > i && double.TryParse(parts[i], System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture, out var v) ? v : fallback;
        return new DemoSource(Read(0, 78), Read(1, 34));
    }

    public Task<FetchResult> FetchAsync(CancellationToken ct)
    {
        var now = DateTimeOffset.UtcNow;
        var windows = new List<UsageWindow>
        {
            new(UsageSnapshot.SessionId, "Current session", session, now.AddMinutes(108)),
            new(UsageSnapshot.WeeklyId, "This week", weekly, now.Date.AddDays(3).AddHours(4)),
        };
        return Task.FromResult<FetchResult>(new FetchResult.Success(new UsageSnapshot(windows, "Demo account", now)));
    }
}

/// <summary>Claude Code's saved sign-in, sent to Anthropic's usage endpoint.</summary>
sealed class ClaudeCodeSource : IUsageSource
{
    readonly AnthropicUsageClient client = new();
    ClaudeCodeCredentials? creds;

    /// <summary>Set when the credentials file is missing or unreadable (not merely expired).</summary>
    public bool NotSignedIn { get; private set; }

    public async Task<FetchResult> FetchAsync(CancellationToken ct)
    {
        NotSignedIn = false;
        try
        {
            // Claude Code renews its sign-in while it's used, so re-read the file whenever ours has lapsed.
            if (creds is null || creds.IsExpired(DateTimeOffset.UtcNow))
                creds = await Task.Run(() => ClaudeCodeCredentials.Read(), ct);
        }
        catch (ClaudeCodeCredentials.Failure f)
        {
            NotSignedIn = true;
            return new FetchResult.SignedOut(f.Message);
        }
        var result = await client.FetchAsync(creds, ct);
        if (result is FetchResult.SignedOut) creds = null;
        return result;
    }

    public void Forget() => creds = null;

    /// <summary>
    /// Opens a terminal running `claude`: starting Claude Code renews its saved sign-in, and the
    /// next fetch picks it up.
    /// </summary>
    public static void RenewInTerminal()
    {
        const string script = """
            @echo off
            title Renew Claude Code sign-in
            where claude >nul 2>nul
            if errorlevel 1 (
              echo Claude Code isn't installed on this PC, so there's nothing to renew.
              echo Use "Switch to claude.ai sign-in" in Claude Usage instead.
              goto :eof
            )
            echo Starting Claude Code to renew its sign-in for Claude Usage.
            echo Once it has loaded, type /exit and press Enter. You can then close this window.
            echo.
            claude
            """;
        try
        {
            var path = Path.Combine(Path.GetTempPath(), "Renew Claude Code sign-in.cmd");
            File.WriteAllText(path, script.Replace("\n", "\r\n"));
            Process.Start(new ProcessStartInfo("cmd.exe", $"/k \"\"{path}\"\"") { UseShellExecute = true });
        }
        catch (Exception e)
        {
            Log.Write($"Couldn't open a terminal: {e.Message}");
        }
    }
}

/// <summary>One WebView2 profile for the whole app, kept in %LOCALAPPDATA%\ClaudeUsageData\WebView2.</summary>
static class WebEnvironment
{
    static Task<CoreWebView2Environment>? env;

    public static Task<CoreWebView2Environment> GetAsync() =>
        env ??= CoreWebView2Environment.CreateAsync(null, Path.Combine(Settings.Folder, "WebView2"));

    public static bool IsRuntimeMissing(Exception e) => e is WebView2RuntimeNotFoundException;

    public const string MissingRuntimeMessage =
        "Microsoft Edge WebView2 is missing on this PC. Install it from Microsoft, or use Claude Code's sign-in.";
}

/// <summary>
/// claude.ai, signed in, kept in a hidden WebView2 page. It reads the same numbers as claude.ai →
/// Settings → Usage, with the same requests as the Mac app's hidden page.
/// </summary>
sealed class WebUsageSource : IUsageSource, IDisposable
{
    static readonly TimeSpan LoadTimeout = TimeSpan.FromSeconds(20);
    static readonly TimeSpan ScriptTimeout = TimeSpan.FromSeconds(20);
    const string Home = "https://claude.ai/";

    readonly Dictionary<string, TaskCompletionSource<string>> pending = new();
    Window? host;
    CoreWebView2Controller? controller;
    CoreWebView2? web;
    bool ready;
    TaskCompletionSource<bool>? loading;

    public async Task<FetchResult> FetchAsync(CancellationToken ct)
    {
        try
        {
            await EnsureAsync();
        }
        catch (Exception e)
        {
            Log.Write($"WebView2 failed to start: {e}");
            return new FetchResult.Failed(WebEnvironment.IsRuntimeMissing(e) ? WebEnvironment.MissingRuntimeMessage : $"Couldn't start the claude.ai page ({e.Message}).");
        }

        if (!ready)
        {
            var loaded = loading ?? Navigate();
            var finished = await Task.WhenAny(loaded.Task, Task.Delay(LoadTimeout, ct));
            if (finished != loaded.Task || !loaded.Task.Result)
            {
                loading = null; // try a fresh load next time
                return new FetchResult.Failed("claude.ai is taking too long to load. Check your internet connection (or VPN).");
            }
        }

        var id = Guid.NewGuid().ToString("N");
        var answer = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        pending[id] = answer;
        try
        {
            await web!.ExecuteScriptAsync(WebScript.Build(id));
            var done = await Task.WhenAny(answer.Task, Task.Delay(ScriptTimeout, ct));
            if (done != answer.Task)
            {
                ready = false; // reload the page before the next try
                return new FetchResult.Failed("claude.ai isn't responding. Check your internet connection.");
            }
            return WebScript.Interpret(answer.Task.Result, DateTimeOffset.UtcNow);
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            ready = false;
            return new FetchResult.Failed($"The claude.ai page failed ({e.Message}).");
        }
        finally
        {
            pending.Remove(id);
        }
    }

    async Task EnsureAsync()
    {
        if (web is not null) return;
        var env = await WebEnvironment.GetAsync();
        // A window that is never shown gives WebView2 somewhere to live.
        host ??= new Window
        {
            Width = 800, Height = 600, ShowInTaskbar = false, ShowActivated = false,
            WindowStyle = WindowStyle.None, Title = "Claude Usage (claude.ai)",
        };
        var hwnd = new WindowInteropHelper(host).EnsureHandle();
        controller = await env.CreateCoreWebView2ControllerAsync(hwnd);
        controller.IsVisible = false;
        web = controller.CoreWebView2;
        web.Settings.AreDevToolsEnabled = false;
        web.Settings.AreDefaultScriptDialogsEnabled = false;
        web.Settings.IsStatusBarEnabled = false;
        web.WebMessageReceived += (_, e) =>
        {
            string message;
            try { message = e.TryGetWebMessageAsString(); } catch { return; }
            if (WebScript.RequestId(message) is { } id && pending.TryGetValue(id, out var tcs))
                tcs.TrySetResult(message);
        };
        web.NavigationCompleted += (_, e) =>
        {
            ready = e.IsSuccess;
            if (!e.IsSuccess) Log.Write($"claude.ai page didn't load: {e.WebErrorStatus}");
            loading?.TrySetResult(e.IsSuccess);
            loading = null;
        };
        web.ProcessFailed += (_, e) =>
        {
            Log.Write($"claude.ai page process failed: {e.ProcessFailedKind}");
            ready = false;
            loading = null;
        };
    }

    TaskCompletionSource<bool> Navigate()
    {
        ready = false;
        loading = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        web!.Navigate(Home);
        return loading;
    }

    /// <summary>After signing in: load claude.ai again so the hidden page picks up the new session.</summary>
    public void Reload()
    {
        ready = false;
        loading = null;
    }

    public async Task SignOutAsync()
    {
        try
        {
            await EnsureAsync();
            web!.CookieManager.DeleteAllCookies();
            await web.Profile.ClearBrowsingDataAsync();
        }
        catch (Exception e)
        {
            Log.Write($"Sign out cleanup failed: {e.Message}");
        }
        ready = false;
        loading = null;
    }

    /// <summary>The fallback for when sign-in in the window doesn't work: paste claude.ai's sessionKey cookie.</summary>
    public async Task SetSessionKeyAsync(string value)
    {
        await EnsureAsync();
        var cookie = web!.CookieManager.CreateCookie("sessionKey", value, ".claude.ai", "/");
        cookie.IsSecure = true;
        cookie.Expires = DateTime.Now.AddDays(30);
        web.CookieManager.AddOrUpdateCookie(cookie);
        Reload();
    }

    public void Dispose()
    {
        controller?.Close();
        host?.Close();
    }
}

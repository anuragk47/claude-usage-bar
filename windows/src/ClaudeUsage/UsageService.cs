using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.NetworkInformation;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;
using ClaudeUsage.Core;
using Microsoft.Win32;
using Windows.System.Power;

namespace ClaudeUsage;

/// <summary>Why the numbers on screen might not be current.</summary>
enum Problem
{
    None,
    /// <summary>The sign-in lapsed; last numbers shown faded.</summary>
    Expired,
    /// <summary>Fetches keep failing (or are rate limited) and the numbers are over 15 minutes old.</summary>
    Stale,
    /// <summary>No network.</summary>
    Offline,
    /// <summary>The first load hasn't worked yet.</summary>
    FirstLoadFailed,
}

/// <summary>
/// Fetches usage on the adaptive schedule from <see cref="PollPolicy"/>, watches for idle, lock,
/// sleep, network and battery saver, and keeps the state the tray icon and flyout draw from.
/// Everything runs on the UI thread.
/// </summary>
sealed class UsageService
{
    static readonly TimeSpan StaleAfter = TimeSpan.FromMinutes(15);

    readonly Settings settings;
    readonly ClaudeCodeSource claudeCode = new();
    public WebUsageSource Web { get; } = new();
    readonly DispatcherTimer pollTimer;
    readonly DispatcherTimer idleTimer;
    readonly Random random = new();

    Task? running;
    /// <summary>Bumped on connect and sign-out, so an answer to an older request is ignored.</summary>
    int generation;
    int failures;
    bool rateLimited;
    TimeSpan? retryAfter;
    bool locked, suspended, offline, idle, energySaver;

    public UsageSnapshot? Snapshot { get; private set; }
    public DateTimeOffset? LastSuccess { get; private set; }
    public DateTimeOffset? LastAttempt { get; private set; }
    public Problem Problem { get; private set; }
    public string? ProblemMessage { get; private set; }
    /// <summary>Shown on the connect screen after a first connection didn't work.</summary>
    public string? SetupMessage { get; private set; }
    /// <summary>When the first load began (no numbers yet), for the "taking a while" hint.</summary>
    public DateTimeOffset? LoadingSince { get; private set; }
    public bool IsRefreshing => running is { IsCompleted: false };
    public bool SignInWindowOpen { get; set; }

    /// <summary>
    /// Sample numbers instead of a real account, for screenshots and automated QA:
    /// CLAUDE_USAGE_DEMO="78,34" (session %, weekly %). Never set in normal use.
    /// </summary>
    readonly DemoSource? demo = DemoSource.FromEnvironment();

    public bool IsDemo => demo is not null;
    public SourceKind Source => demo is not null ? SourceKind.ClaudeAi : settings.Source;
    public bool NeedsSetup => demo is null && settings.Source == SourceKind.None;
    public bool IsLoading => !NeedsSetup && Snapshot is null;
    public bool IsStale => Problem is Problem.Expired || (LastSuccess is { } t && DateTimeOffset.UtcNow - t > StaleAfter);
    public bool IsOffline => offline;

    public event Action? Changed;
    public event Action<string, string>? Alert;
    /// <summary>The first time numbers arrive after connecting.</summary>
    public event Action? Connected;

    public UsageService(Settings settings)
    {
        this.settings = settings;
        pollTimer = new DispatcherTimer(DispatcherPriority.Background);
        pollTimer.Tick += (_, _) => { pollTimer.Stop(); Refresh(); };
        idleTimer = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromSeconds(20) };
        idleTimer.Tick += (_, _) => CheckIdle();
    }

    public void Start()
    {
        var ui = Application.Current.Dispatcher;
        offline = !NetworkInterface.GetIsNetworkAvailable();
        try { energySaver = PowerManager.EnergySaverStatus == EnergySaverStatus.On; } catch { }

        SystemEvents.SessionSwitch += (_, e) => ui.InvokeAsync(() =>
        {
            if (e.Reason is SessionSwitchReason.SessionLock or SessionSwitchReason.ConsoleDisconnect or SessionSwitchReason.RemoteDisconnect)
                SetPaused(ref locked, true);
            else if (e.Reason is SessionSwitchReason.SessionUnlock or SessionSwitchReason.ConsoleConnect or SessionSwitchReason.RemoteConnect)
                SetPaused(ref locked, false);
        });
        SystemEvents.PowerModeChanged += (_, e) => ui.InvokeAsync(() =>
        {
            if (e.Mode == PowerModes.Suspend) SetPaused(ref suspended, true);
            else if (e.Mode == PowerModes.Resume) SetPaused(ref suspended, false);
        });
        NetworkChange.NetworkAvailabilityChanged += (_, e) => ui.InvokeAsync(() =>
        {
            SetPaused(ref offline, !e.IsAvailable);
            Changed?.Invoke();
        });
        try
        {
            PowerManager.EnergySaverStatusChanged += (_, _) => ui.InvokeAsync(() =>
            {
                energySaver = PowerManager.EnergySaverStatus == EnergySaverStatus.On;
                Schedule();
            });
        }
        catch (Exception e)
        {
            Log.Write($"Battery saver status unavailable: {e.Message}");
        }

        idleTimer.Start();
        Refresh();
    }

    bool Paused => locked || suspended || offline;

    void SetPaused(ref bool flag, bool value)
    {
        if (flag == value) return;
        flag = value;
        if (!value && !Paused)
            RefreshIfStale(); // back from lock, sleep or offline: fetch now if needed
        else
            Schedule();
    }

    void CheckIdle()
    {
        var nowIdle = Native.IdleTime() >= PollPolicy.IdleThreshold;
        if (nowIdle == idle) return;
        idle = nowIdle;
        if (!idle) RefreshIfStale(); else Schedule();
    }

    /// <summary>Opening the flyout, coming back from idle: fetch only if the numbers are over 30 s old.</summary>
    public void RefreshIfStale()
    {
        if (LastAttempt is { } t && DateTimeOffset.UtcNow - t < PollPolicy.FreshFor && Problem != Problem.FirstLoadFailed)
        {
            Schedule();
            return;
        }
        Refresh();
    }

    /// <summary>The Refresh button: try now, even while backing off.</summary>
    public void RefreshNow()
    {
        failures = 0;
        rateLimited = false;
        Refresh();
    }

    public void Refresh()
    {
        if (IsRefreshing) return; // a fetch is already on its way; it will update everyone
        if (NeedsSetup)
        {
            pollTimer.Stop();
            Changed?.Invoke();
            return;
        }
        if (Paused)
        {
            Schedule();
            Changed?.Invoke();
            return;
        }
        if (Snapshot is null) LoadingSince ??= DateTimeOffset.UtcNow;
        running = RunAsync();
        Changed?.Invoke();
    }

    async Task RunAsync()
    {
        var source = settings.Source;
        var gen = generation;
        IUsageSource impl = demo is not null ? demo : source == SourceKind.ClaudeCode ? claudeCode : Web;
        LastAttempt = DateTimeOffset.UtcNow;
        FetchResult result;
        try
        {
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(60));
            result = await impl.FetchAsync(cts.Token);
        }
        catch (Exception e)
        {
            result = new FetchResult.Failed(e.Message);
        }
        if (gen != generation || settings.Source != source) return; // switched or signed out meanwhile

        running = null;
        Apply(result);
        Schedule();
        Changed?.Invoke();
    }

    void Apply(FetchResult result)
    {
        switch (result)
        {
            case FetchResult.Success ok:
                var first = Snapshot is null;
                Snapshot = ok.Snapshot;
                LastSuccess = ok.Snapshot.FetchedAt;
                failures = 0;
                rateLimited = false;
                retryAfter = null;
                Problem = Problem.None;
                ProblemMessage = null;
                SetupMessage = null;
                LoadingSince = null;
                Log.Write($"Fetched: session {ok.Snapshot.Session?.Percent:0.#}%, week {ok.Snapshot.Weekly?.Percent:0.#}%");
                if (first) Connected?.Invoke();
                CheckAlerts(ok.Snapshot);
                break;

            case FetchResult.SignedOut so:
                Log.Write($"Signed out: {so.Message}");
                failures = 0;
                rateLimited = false;
                if (Snapshot is null)
                {
                    if (SignInWindowOpen) return; // still signing in
                    // The first connection didn't work: back to the choices, saying why.
                    ResetToSetup(so.Message);
                    return;
                }
                Problem = Problem.Expired;
                ProblemMessage = so.Message;
                break;

            case FetchResult.RateLimited rl:
                Log.Write("Rate limited");
                rateLimited = true;
                retryAfter = rl.RetryAfter;
                SoftFail("Anthropic is limiting how often usage can be checked. Retrying shortly.");
                break;

            case FetchResult.Failed f:
                Log.Write($"Fetch failed: {f.Message}");
                failures++;
                rateLimited = false;
                SoftFail(f.Message);
                break;
        }
    }

    /// <summary>A failure that may fix itself: keep the numbers on screen quietly until they're 15 minutes old.</summary>
    void SoftFail(string message)
    {
        if (Snapshot is null)
        {
            Problem = Problem.FirstLoadFailed;
            ProblemMessage = message;
        }
        else if (LastSuccess is { } t && DateTimeOffset.UtcNow - t > StaleAfter)
        {
            Problem = Problem.Stale;
            ProblemMessage = message;
        }
    }

    void Schedule()
    {
        pollTimer.Stop();
        if (NeedsSetup) return;
        var resets = Snapshot?.Windows.Select(w => w.ResetsAt).OfType<DateTimeOffset>().ToList() ?? new List<DateTimeOffset>();
        var delay = PollPolicy.NextDelay(new PollContext
        {
            Now = DateTimeOffset.UtcNow,
            SessionPercent = Snapshot?.Session?.Percent,
            ResetTimes = resets,
            Idle = idle,
            Paused = Paused,
            EnergySaver = energySaver,
            Failures = failures,
            RateLimited = rateLimited,
            RetryAfter = retryAfter,
            Jitter = random.NextDouble() * 2 - 1,
        });
        if (delay is not { } d) return; // paused: an unlock, resume or network event starts it again
        pollTimer.Interval = d;
        pollTimer.Start();
    }

    // ---- Connecting and signing out ----

    public void UseClaudeCode()
    {
        claudeCode.Forget();
        Connect(SourceKind.ClaudeCode);
    }

    /// <summary>Called once the sign-in window has landed back on claude.ai, signed in.</summary>
    public void UseClaudeAi()
    {
        Web.Reload();
        Connect(SourceKind.ClaudeAi);
    }

    public async Task UseSessionKeyAsync(string key)
    {
        await Web.SetSessionKeyAsync(key);
        Connect(SourceKind.ClaudeAi);
    }

    void Connect(SourceKind kind)
    {
        settings.Source = kind;
        settings.Save();
        SetupMessage = null;
        Snapshot = null;
        LastSuccess = null;
        LastAttempt = null;
        Problem = Problem.None;
        ProblemMessage = null;
        LoadingSince = DateTimeOffset.UtcNow;
        failures = 0;
        rateLimited = false;
        generation++;
        running = null;
        Refresh();
    }

    public async Task SignOutAsync()
    {
        var wasWeb = settings.Source == SourceKind.ClaudeAi;
        ResetToSetup(null);
        if (wasWeb) await Web.SignOutAsync();
    }

    void ResetToSetup(string? message)
    {
        settings.Source = SourceKind.None;
        settings.Save();
        claudeCode.Forget();
        Snapshot = null;
        LastSuccess = null;
        LastAttempt = null;
        LoadingSince = null;
        Problem = Problem.None;
        ProblemMessage = null;
        SetupMessage = message;
        failures = 0;
        generation++;
        running = null;
        pollTimer.Stop();
        Changed?.Invoke();
    }

    // ---- Alerts (Windows notifications) ----

    void CheckAlerts(UsageSnapshot snap)
    {
        double[] thresholds = settings.Alerts switch
        {
            AlertMode.At90 => new[] { 90.0 },
            AlertMode.At75And90 => new[] { 75.0, 90.0 },
            _ => Array.Empty<double>(),
        };
        if (thresholds.Length == 0) return;
        var now = DateTimeOffset.UtcNow;
        var changed = false;
        foreach (var w in new[] { snap.Session, snap.Weekly })
        {
            if (w is null) continue;
            // Only the highest threshold crossed, once per limit window.
            var crossed = thresholds.Where(t => w.Percent >= t).DefaultIfEmpty(-1).Max();
            if (crossed < 0) continue;
            var key = $"{w.Id}-{crossed:0}-{w.ResetsAt?.ToUnixTimeSeconds() ?? 0}";
            if (settings.SentAlerts.Contains(key)) continue;
            settings.SentAlerts.Add(key);
            changed = true;
            var title = w.Id == UsageSnapshot.SessionId
                ? $"Claude session at {Levels.Whole(w.Percent)}%"
                : $"Claude weekly limit at {Levels.Whole(w.Percent)}%";
            var body = w.ResetsAt is { } at ? $"Resets {Format.Relative(at, now)}." : "";
            Alert?.Invoke(title, body);
        }
        if (changed) settings.Save();
    }
}

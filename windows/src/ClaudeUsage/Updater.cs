using System;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows.Threading;
using Velopack;
using Velopack.Sources;

namespace ClaudeUsage;

/// <summary>
/// Updates from the repo's GitHub Releases (the same releases as the Mac .dmg). Downloads in the
/// background; the new version starts when the person picks "Restart to update" or next quits.
/// Does nothing when the app wasn't installed with the installer (a portable or dev copy).
/// </summary>
sealed class Updater
{
    const string RepoUrl = "https://github.com/anuragk47/claude-usage-bar";

    readonly Settings settings;
    readonly DispatcherTimer daily = new() { Interval = TimeSpan.FromHours(24) };
    UpdateManager? manager;
    UpdateInfo? pending;
    bool checking;

    public event Action? Changed;

    public Updater(Settings settings)
    {
        this.settings = settings;
        try
        {
            var m = new UpdateManager(new GithubSource(RepoUrl, null, false));
            if (m.IsInstalled) manager = m;
        }
        catch (Exception e)
        {
            Log.Write($"Updates unavailable: {e.Message}");
        }
        daily.Tick += async (_, _) => { if (settings.AutoUpdate) await CheckAsync(userAsked: false); };
    }

    public bool CanUpdate => manager is not null;

    public string CurrentVersion =>
        manager?.CurrentVersion?.ToString()
        ?? Assembly.GetExecutingAssembly().GetName().Version?.ToString(3)
        ?? "dev";

    public string? PendingVersion => pending?.TargetFullRelease.Version.ToString();

    public void Start()
    {
        if (manager is null) return;
        daily.Start();
        if (settings.AutoUpdate)
            _ = Task.Delay(TimeSpan.FromMinutes(1)).ContinueWith(_ => CheckAsync(userAsked: false),
                TaskScheduler.FromCurrentSynchronizationContext());
    }

    /// <summary>Checks and downloads; returns a line for the Settings window.</summary>
    public async Task<string> CheckAsync(bool userAsked)
    {
        if (manager is null) return "Updates work when Claude Usage is installed with the installer.";
        if (pending is not null) return $"Version {PendingVersion} is ready. Restart to update.";
        if (checking) return "Already checking for updates…";
        checking = true;
        try
        {
            var info = await manager.CheckForUpdatesAsync();
            if (info is null) return $"Version {CurrentVersion} is the latest.";
            await manager.DownloadUpdatesAsync(info);
            pending = info;
            Log.Write($"Update {PendingVersion} downloaded");
            Changed?.Invoke();
            return $"Version {PendingVersion} is ready. Restart to update.";
        }
        catch (Exception e)
        {
            Log.Write($"Update check failed: {e.Message}");
            return userAsked ? "Couldn't check for updates. Try again later." : "";
        }
        finally
        {
            checking = false;
        }
    }

    public void RestartToUpdate()
    {
        if (manager is null || pending is null) return;
        manager.ApplyUpdatesAndRestart(pending.TargetFullRelease);
    }

    /// <summary>On quit: install a downloaded update so the next start is the new version.</summary>
    public void ApplyOnExit()
    {
        if (manager is null || pending is null) return;
        try { manager.WaitExitThenApplyUpdates(pending.TargetFullRelease, silent: true, restart: false); }
        catch (Exception e) { Log.Write($"Couldn't schedule the update: {e.Message}"); }
    }
}

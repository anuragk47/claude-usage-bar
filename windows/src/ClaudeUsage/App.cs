using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;
using ClaudeUsage.Core;
using Microsoft.Win32;
using Velopack;

namespace ClaudeUsage;

static class Program
{
    [STAThread]
    public static void Main(string[] args)
    {
        // Installer hooks first: on uninstall, stop starting with Windows.
        VelopackApp.Build()
            .OnBeforeUninstallFastCallback(_ => StartupRegistration.Set(false))
            .Run();

        // QA: write every tray icon variant as PNG files and exit (used by the qa workflow).
        var renderAt = Array.IndexOf(args, "--render-icons");
        if (renderAt >= 0 && renderAt + 1 < args.Length)
        {
            IconSheet.Write(args[renderAt + 1]);
            return;
        }

        using var mutex = new Mutex(true, @"Local\ClaudeUsage.Tray", out var first);
        using var showSignal = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\ClaudeUsage.Show");
        if (!first)
        {
            // Already running (opened again from Start): ask the running copy to open its flyout.
            showSignal.Set();
            return;
        }

        var app = new App(startedByWindows: args.Contains("--startup"), args);
        var waiter = new Thread(() =>
        {
            while (showSignal.WaitOne())
                app.Dispatcher.InvokeAsync(app.ShowFlyout);
        }) { IsBackground = true, Name = "Show signal" };
        waiter.Start();
        app.Run();
    }
}

/// <summary>Wires the tray icon, flyout, menu, settings and sign-in to the usage service.</summary>
public sealed class App : Application
{
    public static App Instance { get; private set; } = null!;

    readonly bool startedByWindows;
    readonly string[] args;
    readonly DispatcherTimer trayTimer = new() { Interval = TimeSpan.FromSeconds(30) };
    TrayIcon? tray;
    FlyoutWindow? flyout;
    MenuWindow? menu;
    SettingsWindow? settingsWindow;
    SignInWindow? signIn;

    internal Settings Settings { get; private set; } = null!;
    internal Theme Theme { get; private set; } = null!;
    internal UsageService Usage { get; private set; } = null!;
    internal Updater Updater { get; private set; } = null!;

    public App(bool startedByWindows, string[] args)
    {
        this.startedByWindows = startedByWindows;
        this.args = args;
        Instance = this;
        ShutdownMode = ShutdownMode.OnExplicitShutdown;
    }

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        DispatcherUnhandledException += (_, ex) =>
        {
            Log.Write($"Unhandled: {ex.Exception}");
            ex.Handled = true;
        };
        AppDomain.CurrentDomain.UnhandledException += (_, ex) => Log.Write($"Fatal: {ex.ExceptionObject}");
        TaskScheduler.UnobservedTaskException += (_, ex) => { Log.Write($"Unobserved: {ex.Exception}"); ex.SetObserved(); };

        Resources.MergedDictionaries.Add(new ResourceDictionary
        {
            Source = new Uri("pack://application:,,,/ClaudeUsage;component/Styles.xaml", UriKind.Absolute),
        });

        Settings = Settings.Load();
        Theme = new Theme();
        Usage = new UsageService(Settings);
        Updater = new Updater(Settings);
        Log.Write($"Started {Updater.CurrentVersion} (source: {Settings.Source})");

        tray = new TrayIcon();
        tray.LeftClick += ToggleFlyout;
        tray.RightClick += ToggleMenu;
        tray.AlertClicked += ShowFlyout;

        Usage.Changed += UpdateTray;
        Usage.Alert += (title, body) => tray.ShowAlert(title, body);
        Usage.Connected += OnConnected;
        Theme.Changed += UpdateTray;
        SystemEvents.DisplaySettingsChanged += (_, _) => Dispatcher.InvokeAsync(UpdateTray);
        trayTimer.Tick += (_, _) => UpdateTray(); // keeps the tooltip's countdown and the faded state current
        trayTimer.Start();

        UpdateTray();
        Usage.Start();
        Updater.Start();

        // Opened by hand and not connected yet: show the connect screen.
        if (!startedByWindows && Usage.NeedsSetup)
            Dispatcher.InvokeAsync(ShowFlyout, DispatcherPriority.ApplicationIdle);

        // QA: open a window on start so the qa workflow can take a screenshot.
        if (args.Contains("--show-flyout") || args.Contains("--show-menu") || args.Contains("--show-settings"))
        {
            var qa = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };
            qa.Tick += (_, _) =>
            {
                qa.Stop();
                if (args.Contains("--show-flyout")) ShowFlyout();
                if (args.Contains("--show-menu")) ShowMenu();
                if (args.Contains("--show-settings")) OpenSettings();
            };
            qa.Start();
        }
    }

    // ---- Tray icon ----

    internal void UpdateTray()
    {
        if (tray is null) return;
        var snap = Usage.Snapshot;
        var session = snap?.Session;
        var state = new IconState(
            Style: Settings.IconStyle,
            Step: session is null ? 0 : Levels.IconStep(session.Percent),
            Text: session is null ? "–" : Levels.IconText(session.Percent),
            Level: session is null ? UsageLevel.Normal : Levels.For(session.Percent),
            Stale: snap is not null && Usage.IsStale,
            SignedOut: Usage.NeedsSetup,
            TaskbarDark: Theme.TaskbarDark,
            Size: Native.TrayIconSize());

        string? problem =
            Usage.NeedsSetup ? "Not connected"
            : Usage.Problem == Problem.Expired ? "Sign-in expired"
            : Usage.IsOffline ? "Offline"
            : snap is null ? (Usage.Problem == Problem.FirstLoadFailed ? "Couldn't load usage" : "Loading…")
            : Usage.IsStale ? "Not updated recently"
            : null;
        tray.Update(state, Format.Tooltip(snap, DateTimeOffset.UtcNow, Settings.TooltipShowsWeekly, problem));
    }

    internal void SetIconStyle(IconStyle style)
    {
        Settings.IconStyle = style;
        Settings.Save();
        UpdateTray();
    }

    internal void SetStartWithWindows(bool enabled)
    {
        StartupRegistration.Set(enabled);
        Settings.StartupChoiceMade = true;
        Settings.Save();
    }

    void OnConnected()
    {
        // Start with Windows is turned on after the first successful sign-in, unless the person chose already.
        if (!Settings.StartupChoiceMade && !Usage.IsDemo)
        {
            StartupRegistration.Set(true);
            Settings.StartupChoiceMade = true;
            Settings.Save();
        }
    }

    // ---- Flyout and menu ----

    void ToggleFlyout()
    {
        flyout ??= new FlyoutWindow();
        if (flyout.IsVisible) { flyout.Close(); return; }
        // The click that just closed it (by taking focus away) shouldn't reopen it.
        if ((DateTime.UtcNow - flyout.LastHidden).TotalMilliseconds < 400) return;
        ShowFlyout();
    }

    internal void ShowFlyout()
    {
        flyout ??= new FlyoutWindow();
        menu?.Close();
        Usage.RefreshIfStale();
        flyout.ShowNearTray();
    }

    void ToggleMenu()
    {
        menu ??= new MenuWindow();
        if (menu.IsVisible) { menu.Close(); return; }
        if ((DateTime.UtcNow - menu.LastHidden).TotalMilliseconds < 400) return;
        ShowMenu();
    }

    internal void ShowMenu()
    {
        menu ??= new MenuWindow();
        flyout?.Close();
        menu.ShowAtCursor();
    }

    internal void OpenSettings()
    {
        if (settingsWindow is null)
        {
            settingsWindow = new SettingsWindow();
            settingsWindow.Closed += (_, _) => settingsWindow = null;
        }
        settingsWindow.Show();
        if (settingsWindow.WindowState == WindowState.Minimized) settingsWindow.WindowState = WindowState.Normal;
        settingsWindow.Activate();
    }

    // ---- Connecting ----

    internal void SignInWithClaudeAi()
    {
        if (signIn is not null)
        {
            signIn.Activate();
            return;
        }
        signIn = new SignInWindow();
        Usage.SignInWindowOpen = true;
        var succeeded = false;
        signIn.SignedIn += () =>
        {
            succeeded = true;
            Usage.UseClaudeAi();
        };
        signIn.Closed += (_, _) =>
        {
            signIn = null;
            Usage.SignInWindowOpen = false;
            if (!succeeded) return;
            // Show the numbers arriving; fetch again if the first try ran while the window was still open.
            if (Usage.IsLoading && !Usage.IsRefreshing) Usage.RefreshNow();
            Dispatcher.InvokeAsync(ShowFlyout, DispatcherPriority.ApplicationIdle);
        };
        signIn.Show();
        signIn.Activate();
    }

    /// <summary>Leaves Claude Code's sign-in for claude.ai's; the switch happens once sign-in succeeds.</summary>
    internal void SwitchToClaudeAi() => SignInWithClaudeAi();

    internal async void PasteSessionKey()
    {
        var dialog = new SessionKeyWindow();
        if (dialog.ShowDialog() != true) return;
        try
        {
            await Usage.UseSessionKeyAsync(dialog.Key);
            ShowFlyout();
        }
        catch (Exception e)
        {
            Log.Write($"Session key failed: {e.Message}");
            MessageBox.Show($"Couldn't use that session key ({e.Message}).", "Claude Usage", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    internal Task SignOutAsync() => Usage.SignOutAsync();

    internal void Quit()
    {
        Log.Write("Quit");
        Updater.ApplyOnExit();
        tray?.Dispose();
        Usage.Web.Dispose();
        Shutdown();
    }
}

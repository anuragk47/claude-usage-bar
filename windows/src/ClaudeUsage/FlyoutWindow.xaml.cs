using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using ClaudeUsage.Core;

namespace ClaudeUsage;

public partial class FlyoutWindow : PopupWindow
{
    static readonly TimeSpan LoadingHintAfter = TimeSpan.FromSeconds(10);

    readonly App app = App.Instance;
    readonly DispatcherTimer tick;

    public FlyoutWindow()
    {
        InitializeComponent();
        AnimatedContent = Root;
        // While open: keep "Updated …" and reset countdowns current, and show the loading hint on time.
        tick = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        tick.Tick += (_, _) => Render();
        IsVisibleChanged += (_, _) => { if (IsVisible) tick.Start(); else tick.Stop(); };
        SessionBar.SizeChanged += (_, _) => SizeFill(SessionBar, SessionFill);
        WeeklyBar.SizeChanged += (_, _) => SizeFill(WeeklyBar, WeeklyFill);
        app.Theme.Changed += Render;
    }

    /// <summary>Bottom-right, 12 px above the taskbar on the screen with the tray (the one under the pointer).</summary>
    public void ShowNearTray()
    {
        Render();
        Native.GetCursorPos(out var cursor);
        ShowPlaced((w, h) =>
        {
            var (work, scale) = Native.MonitorAt(cursor);
            int gap = (int)Math.Round(12 * scale);
            return (work.Right - w - gap, work.Bottom - h - gap);
        });
    }

    public void Render()
    {
        var usage = app.Usage;
        var now = DateTimeOffset.UtcNow;

        TipCard.Visibility = Vis(!app.Settings.TrayTipDismissed && !usage.NeedsSetup);
        SetupPanel.Visibility = Vis(usage.NeedsSetup);
        LoadingPanel.Visibility = Vis(usage.IsLoading && usage.Problem != Problem.FirstLoadFailed);
        UsagePanel.Visibility = Vis(usage.Snapshot is not null);
        RefreshButton.IsEnabled = !usage.NeedsSetup;

        // Not connected
        SetupMessageCard.Visibility = Vis(usage.SetupMessage is not null);
        SetupMessageText.Text = usage.SetupMessage ?? "";

        // Loading
        var slow = usage.LoadingSince is { } since && now - since > LoadingHintAfter;
        LoadingHint.Visibility = Vis(slow);
        LoadingText.Text = usage.IsOffline ? "Waiting for an internet connection…" : "Loading your usage…";

        RenderBanner(usage);

        // Numbers
        var snap = usage.Snapshot;
        if (snap is not null)
        {
            RenderWindow(snap.Session, SessionValue, SessionBar, SessionFill, SessionBadge, SessionBadgeText, SessionReset, now);
            WeeklyCard.Visibility = Vis(snap.Weekly is not null);
            RenderWindow(snap.Weekly, WeeklyValue, WeeklyBar, WeeklyFill, WeeklyBadge, WeeklyBadgeText, WeeklyReset, now);
            var models = snap.ModelLimits.Select(m => new ModelRow(m.Title, $"{Levels.Whole(m.Percent)}%")).ToList();
            if (ModelLimits.ItemsSource is not List<ModelRow> shown || !shown.SequenceEqual(models))
                ModelLimits.ItemsSource = models;
            ModelLimits.Visibility = Vis(models.Count > 0);
            // Faded, like the Mac app, when the numbers can't be trusted to be current.
            UsagePanel.Opacity = usage.IsStale ? 0.5 : 1;
        }

        // Header glyph follows the session
        var pct = snap?.Session?.Percent ?? 0;
        GlyphFill.Data = ArcGeometry(pct);
        GlyphFill.Stroke = app.Theme.BarBrush(Levels.For(pct));
        GlyphFill.Visibility = Vis(snap?.Session is not null && pct > 0);

        // Footer
        FooterText.Text =
            usage.NeedsSetup ? "Not connected"
            : usage.IsOffline ? (usage.LastSuccess is { } t ? $"Offline · {Format.Updated(t, now).Replace("Updated", "updated")}" : "Offline")
            : usage.IsRefreshing && snap is null ? "Connecting…"
            : snap is null ? ""
            : Format.Updated(usage.LastSuccess, now);
        FooterText.ToolTip = snap?.Account;
    }

    string? bannerKey;

    void RenderBanner(UsageService usage)
    {
        // Rebuild only when it changes: rebuilding every second would swallow clicks on its buttons.
        var key = $"{usage.Problem}|{usage.Source}|{usage.ProblemMessage}";
        if (key == bannerKey) return;
        bannerKey = key;
        BannerActions.Children.Clear();
        string? text = usage.Problem switch
        {
            Problem.Expired => usage.Source == SourceKind.ClaudeCode
                ? $"{usage.ProblemMessage} Showing your last numbers."
                : "You're signed out of claude.ai. Showing your last numbers.",
            Problem.Stale => $"{usage.ProblemMessage} These numbers may be out of date.",
            Problem.FirstLoadFailed => usage.ProblemMessage,
            _ => null,
        };
        Banner.Visibility = Vis(text is not null);
        if (text is null) return;
        BannerText.Text = text;
        BannerIcon.Foreground = (Brush)Application.Current.Resources[usage.Problem == Problem.Expired ? "CriticalBrush" : "WarningBrush"];

        if (usage.Problem == Problem.Expired && usage.Source == SourceKind.ClaudeCode)
        {
            AddAction("Renew in Terminal", () => { ClaudeCodeSource.RenewInTerminal(); Close(); });
            AddAction("Switch to claude.ai sign-in", () => app.SwitchToClaudeAi());
        }
        else if (usage.Problem == Problem.Expired)
        {
            AddAction("Sign in again", () => app.SignInWithClaudeAi());
        }
        else
        {
            AddAction("Try again", () => usage.RefreshNow());
            if (usage.Problem == Problem.FirstLoadFailed)
                AddAction("Choose another way to connect", () => _ = app.SignOutAsync());
        }
    }

    void AddAction(string label, Action action)
    {
        var button = new Button
        {
            Content = label,
            Style = (Style)FindResource("SecondaryButton"),
            Margin = new Thickness(0, 0, 6, 6),
            FontSize = 12,
            MinHeight = 28,
            Padding = new Thickness(10, 3, 10, 3),
        };
        button.Click += (_, _) => action();
        BannerActions.Children.Add(button);
    }

    void RenderWindow(UsageWindow? w, TextBlock value, Grid bar, Border fill, Border badge, TextBlock badgeText,
                      TextBlock reset, DateTimeOffset now)
    {
        if (w is null) return;
        var level = Levels.For(w.Percent);
        value.Text = $"{Levels.Whole(w.Percent)}%";
        bar.Tag = Math.Clamp(w.Percent, 0, 100);
        fill.Background = app.Theme.BarBrush(level);
        SizeFill(bar, fill);
        reset.Text = Format.ResetLine(w, now);

        var label = Levels.Badge(level);
        badge.Visibility = Vis(label is not null);
        if (label is not null)
        {
            var warn = level == UsageLevel.Warning;
            badge.Background = (Brush)Application.Current.Resources[warn ? "WarningBadgeBackground" : "CriticalBadgeBackground"];
            badgeText.Foreground = (Brush)Application.Current.Resources[warn ? "WarningBadgeText" : "CriticalBadgeText"];
            badgeText.Text = label;
        }
    }

    static void SizeFill(Grid bar, Border fill)
    {
        var pct = bar.Tag is double d ? d : 0;
        fill.Width = bar.ActualWidth * pct / 100.0;
        // A visible sliver for small values, like the round-capped bars in Windows.
        if (pct > 0 && fill.Width < 4) fill.Width = Math.Min(4, bar.ActualWidth);
    }

    /// <summary>The fill arc of the 20 × 20 header gauge (half circle centred at 10,14, radius 7).</summary>
    static Geometry ArcGeometry(double percent)
    {
        var p = Math.Clamp(percent, 0, 100) / 100.0;
        if (p <= 0) return Geometry.Empty;
        var angle = Math.PI * (1 - p);
        var end = new Point(10 + 7 * Math.Cos(angle), 14 - 7 * Math.Sin(angle));
        if (p >= 1) end = new Point(17, 14);
        var figure = new PathFigure { StartPoint = new Point(3, 14), IsClosed = false };
        figure.Segments.Add(new ArcSegment(end, new Size(7, 7), 0, false, SweepDirection.Clockwise, true));
        var geometry = new PathGeometry(new[] { figure });
        geometry.Freeze();
        return geometry;
    }

    public sealed record ModelRow(string Title, string Value);

    static Visibility Vis(bool visible) => visible ? Visibility.Visible : Visibility.Collapsed;

    // ---- Buttons ----

    void Refresh_Click(object sender, RoutedEventArgs e) => app.Usage.RefreshNow();

    void Settings_Click(object sender, RoutedEventArgs e)
    {
        Close();
        app.OpenSettings();
    }

    void More_Click(object sender, RoutedEventArgs e)
    {
        Close();
        app.ShowMenu();
    }

    void SignInClaudeAi_Click(object sender, RoutedEventArgs e)
    {
        Close();
        app.SignInWithClaudeAi();
    }

    void UseClaudeCode_Click(object sender, RoutedEventArgs e) => app.Usage.UseClaudeCode();

    void PasteKey_Click(object sender, RoutedEventArgs e)
    {
        Close();
        app.PasteSessionKey();
    }

    void ChooseAnother_Click(object sender, RoutedEventArgs e) => _ = app.SignOutAsync();

    void OpenTaskbarSettings_Click(object sender, RoutedEventArgs e)
    {
        Close();
        try { Process.Start(new ProcessStartInfo("ms-settings:taskbar") { UseShellExecute = true }); }
        catch (Exception ex) { Log.Write($"Couldn't open taskbar settings: {ex.Message}"); }
    }

    void DismissTip_Click(object sender, RoutedEventArgs e)
    {
        app.Settings.TrayTipDismissed = true;
        app.Settings.Save();
        Render();
    }
}

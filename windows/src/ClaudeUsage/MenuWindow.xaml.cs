using System;
using System.Diagnostics;
using System.Windows;
using ClaudeUsage.Core;

namespace ClaudeUsage;

public partial class MenuWindow : PopupWindow
{
    readonly App app = App.Instance;

    public MenuWindow()
    {
        InitializeComponent();
        AnimatedContent = Root;
    }

    /// <summary>Opens above the pointer, kept inside the screen's work area, like Windows' tray menus.</summary>
    public void ShowAtCursor()
    {
        var style = app.Settings.IconStyle;
        CheckGauge.Visibility = style == IconStyle.Gauge ? Visibility.Visible : Visibility.Hidden;
        CheckGaugeNumber.Visibility = style == IconStyle.GaugeWithNumber ? Visibility.Visible : Visibility.Hidden;
        CheckNumber.Visibility = style == IconStyle.Number ? Visibility.Visible : Visibility.Hidden;
        CheckStartup.Visibility = StartupRegistration.IsEnabled ? Visibility.Visible : Visibility.Hidden;
        UpdateRow.Visibility = app.Updater.PendingVersion is null ? Visibility.Collapsed : Visibility.Visible;
        UpdateText.Text = $"Restart to update to {app.Updater.PendingVersion}";

        Native.GetCursorPos(out var cursor);
        ShowPlaced((w, h) =>
        {
            var (work, _) = Native.MonitorAt(cursor);
            int x = Num.Clamp(cursor.X - w / 2, work.Left, Math.Max(work.Left, work.Right - w));
            int y = Num.Clamp(cursor.Y - h, work.Top, Math.Max(work.Top, work.Bottom - h));
            return (x, y);
        });
    }

    void Refresh_Click(object sender, RoutedEventArgs e)
    {
        Close();
        app.Usage.RefreshNow();
    }

    void OpenUsage_Click(object sender, RoutedEventArgs e)
    {
        Close();
        try { Process.Start(new ProcessStartInfo("https://claude.ai/settings/usage") { UseShellExecute = true }); }
        catch (Exception ex) { Log.Write($"Couldn't open the browser: {ex.Message}"); }
    }

    void StyleGauge_Click(object sender, RoutedEventArgs e) => PickStyle(IconStyle.Gauge);
    void StyleGaugeNumber_Click(object sender, RoutedEventArgs e) => PickStyle(IconStyle.GaugeWithNumber);
    void StyleNumber_Click(object sender, RoutedEventArgs e) => PickStyle(IconStyle.Number);

    void PickStyle(IconStyle style)
    {
        Close();
        app.SetIconStyle(style);
    }

    void Startup_Click(object sender, RoutedEventArgs e)
    {
        Close();
        app.SetStartWithWindows(!StartupRegistration.IsEnabled);
    }

    void Settings_Click(object sender, RoutedEventArgs e)
    {
        Close();
        app.OpenSettings();
    }

    void Update_Click(object sender, RoutedEventArgs e)
    {
        Close();
        app.Updater.RestartToUpdate();
    }

    void Quit_Click(object sender, RoutedEventArgs e)
    {
        Close();
        app.Quit();
    }
}

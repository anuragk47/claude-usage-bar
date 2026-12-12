using System;
using System.Diagnostics;
using System.Windows;

namespace ClaudeUsage;

public partial class SettingsWindow : FluentWindow
{
    readonly App app = App.Instance;
    bool loading;

    public SettingsWindow()
    {
        InitializeComponent();
        // Never taller than the screen (laptops at 150% scaling have little height); scroll instead.
        MaxHeight = SystemParameters.WorkArea.Height - 24;
        app.Usage.Changed += RenderAccount;
        Closed += (_, _) => app.Usage.Changed -= RenderAccount;
        Load();
    }

    void Load()
    {
        loading = true;
        var s = app.Settings;
        StyleGauge.IsChecked = s.IconStyle == IconStyle.Gauge;
        StyleGaugeNumber.IsChecked = s.IconStyle == IconStyle.GaugeWithNumber;
        StyleNumber.IsChecked = s.IconStyle == IconStyle.Number;
        TooltipWeekly.IsChecked = s.TooltipShowsWeekly;
        AlertOff.IsChecked = s.Alerts == AlertMode.Off;
        Alert90.IsChecked = s.Alerts == AlertMode.At90;
        Alert7590.IsChecked = s.Alerts == AlertMode.At75And90;
        StartupBox.IsChecked = StartupRegistration.IsEnabled;
        AutoUpdateBox.IsChecked = s.AutoUpdate;
        VersionText.Text = $"Version {app.Updater.CurrentVersion}";
        CheckUpdatesButton.IsEnabled = app.Updater.CanUpdate;
        RenderAccount();
        loading = false;
    }

    void RenderAccount()
    {
        var usage = app.Usage;
        AccountText.Text = usage.Source switch
        {
            SourceKind.ClaudeAi => "Connected with claude.ai sign-in",
            SourceKind.ClaudeCode => "Connected with Claude Code's sign-in",
            _ => "Not connected",
        };
        AccountDetail.Text = usage.Snapshot?.Account ?? "";
        AccountDetail.Visibility = string.IsNullOrEmpty(AccountDetail.Text) ? Visibility.Collapsed : Visibility.Visible;
        ClaudeAiButton.Visibility = usage.Source == SourceKind.ClaudeAi ? Visibility.Collapsed : Visibility.Visible;
        ClaudeCodeButton.Visibility = usage.Source == SourceKind.ClaudeCode ? Visibility.Collapsed : Visibility.Visible;
        SignOutButton.Visibility = usage.NeedsSetup ? Visibility.Collapsed : Visibility.Visible;
    }

    void ClaudeAi_Click(object sender, RoutedEventArgs e) => app.SwitchToClaudeAi();

    void ClaudeCode_Click(object sender, RoutedEventArgs e) => app.Usage.UseClaudeCode();

    async void SignOut_Click(object sender, RoutedEventArgs e) => await app.SignOutAsync();

    void Style_Checked(object sender, RoutedEventArgs e)
    {
        if (loading) return;
        var style = sender == StyleNumber ? IconStyle.Number
            : sender == StyleGaugeNumber ? IconStyle.GaugeWithNumber
            : IconStyle.Gauge;
        app.SetIconStyle(style);
    }

    void TooltipWeekly_Changed(object sender, RoutedEventArgs e)
    {
        if (loading) return;
        app.Settings.TooltipShowsWeekly = TooltipWeekly.IsChecked == true;
        app.Settings.Save();
        app.UpdateTray();
    }

    void Alerts_Checked(object sender, RoutedEventArgs e)
    {
        if (loading) return;
        app.Settings.Alerts = sender == AlertOff ? AlertMode.Off : sender == Alert7590 ? AlertMode.At75And90 : AlertMode.At90;
        app.Settings.Save();
    }

    void Startup_Changed(object sender, RoutedEventArgs e)
    {
        if (loading) return;
        app.SetStartWithWindows(StartupBox.IsChecked == true);
    }

    void AutoUpdate_Changed(object sender, RoutedEventArgs e)
    {
        if (loading) return;
        app.Settings.AutoUpdate = AutoUpdateBox.IsChecked == true;
        app.Settings.Save();
    }

    async void CheckUpdates_Click(object sender, RoutedEventArgs e)
    {
        CheckUpdatesButton.IsEnabled = false;
        VersionText.Text = "Checking for updates…";
        var result = await app.Updater.CheckAsync(userAsked: true);
        VersionText.Text = result;
        CheckUpdatesButton.IsEnabled = true;
    }

    void OpenLogs_Click(object sender, RoutedEventArgs e) => Open(Log.Folder);

    void OpenGitHub_Click(object sender, RoutedEventArgs e) => Open("https://github.com/anuragk47/claude-usage-bar");

    static void Open(string target)
    {
        try
        {
            if (!target.StartsWith("http", StringComparison.Ordinal)) System.IO.Directory.CreateDirectory(target);
            Process.Start(new ProcessStartInfo(target) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            Log.Write($"Couldn't open {target}: {ex.Message}");
        }
    }
}

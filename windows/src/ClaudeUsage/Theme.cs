using System;
using System.Windows;
using System.Windows.Media;
using ClaudeUsage.Core;
using Microsoft.Win32;
using Windows.UI.ViewManagement;

namespace ClaudeUsage;

/// <summary>
/// Light/dark and accent colours, read from Windows and kept up to date. The flyout follows the
/// apps theme; the tray icon follows the taskbar theme (they can differ). Colours match the
/// design canvas ("Claude Usage Windows flyout").
/// </summary>
sealed class Theme
{
    const string PersonalizeKey = @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";

    readonly UISettings ui = new();

    public bool AppsDark { get; private set; }
    public bool TaskbarDark { get; private set; }
    public bool TransparencyOn { get; private set; }
    public Color Accent { get; private set; }

    public event Action? Changed;

    public Theme()
    {
        Read();
        Apply();
        SystemEvents.UserPreferenceChanged += (_, e) =>
        {
            if (e.Category is UserPreferenceCategory.General or UserPreferenceCategory.Color or UserPreferenceCategory.VisualStyle)
                Application.Current.Dispatcher.InvokeAsync(Refresh);
        };
        ui.ColorValuesChanged += (_, _) => Application.Current.Dispatcher.InvokeAsync(Refresh);
    }

    void Refresh()
    {
        var before = (AppsDark, TaskbarDark, TransparencyOn, Accent);
        Read();
        if (before == (AppsDark, TaskbarDark, TransparencyOn, Accent)) return;
        Apply();
        Changed?.Invoke();
    }

    void Read()
    {
        using var key = Registry.CurrentUser.OpenSubKey(PersonalizeKey);
        AppsDark = key?.GetValue("AppsUseLightTheme") is int apps && apps == 0;
        // The taskbar follows "Windows mode"; it defaults to dark on Windows 11.
        TaskbarDark = key?.GetValue("SystemUsesLightTheme") is not int sys || sys == 0;
        TransparencyOn = key?.GetValue("EnableTransparency") is not int t || t != 0;
        try
        {
            var c = ui.GetColorValue(AppsDark ? UIColorType.AccentLight2 : UIColorType.AccentDark1);
            Accent = Color.FromArgb(255, c.R, c.G, c.B);
        }
        catch
        {
            Accent = AppsDark ? Hex("#60CDFF") : Hex("#005FB8");
        }
    }

    void Apply()
    {
        var r = Application.Current.Resources;
        void Set(string key, Color c)
        {
            var brush = new SolidColorBrush(c);
            brush.Freeze();
            r[key] = brush;
        }

        Set("AccentBrush", Accent);
        if (AppsDark)
        {
            Set("TextPrimary", Hex("#FFFFFF"));
            Set("TextSecondary", Hex("#D0D0D0"));
            Set("TextTertiary", Hex("#B4B4B4"));
            Set("PanelStroke", Hex("#17FFFFFF"));
            Set("PanelFallback", Hex("#2C2C2C"));
            Set("CardBackground", Hex("#0FFFFFFF"));
            Set("CardStroke", Hex("#0FFFFFFF"));
            Set("PanelTint", Hex("#8C202020"));
            Set("SubtleFill", Hex("#0FFFFFFF"));
            Set("FooterBackground", Hex("#33000000"));
            Set("FooterStroke", Hex("#0FFFFFFF"));
            Set("TrackBrush", Hex("#2EFFFFFF"));
            Set("ButtonBackground", Hex("#0FFFFFFF"));
            Set("ButtonStroke", Hex("#14FFFFFF"));
            Set("ButtonHover", Hex("#1AFFFFFF"));
            Set("ButtonPressed", Hex("#0AFFFFFF"));
            Set("SubtleHover", Hex("#0FFFFFFF"));
            Set("SubtlePressed", Hex("#0AFFFFFF"));
            Set("Divider", Hex("#15FFFFFF"));
            Set("WarningBrush", Hex("#E8A33D"));
            Set("CriticalBrush", Hex("#FF99A4"));
            Set("WarningBadgeBackground", Hex("#29FCE100"));
            Set("WarningBadgeText", Hex("#FCE100"));
            Set("CriticalBadgeBackground", Hex("#33FF99A4"));
            Set("CriticalBadgeText", Hex("#FF99A4"));
            Set("PrimaryText", Hex("#000000"));
            Set("SkeletonBrush", Hex("#14FFFFFF"));
        }
        else
        {
            Set("TextPrimary", Hex("#1A1A1A"));
            Set("TextSecondary", Hex("#5C5C5C"));
            Set("TextTertiary", Hex("#616161"));
            Set("PanelStroke", Hex("#14000000"));
            Set("PanelFallback", Hex("#F3F3F3"));
            Set("CardBackground", Hex("#9EFFFFFF"));
            Set("CardStroke", Hex("#0F000000"));
            Set("PanelTint", Hex("#A6F3F3F3"));
            Set("SubtleFill", Hex("#80FFFFFF"));
            Set("FooterBackground", Hex("#0C000000"));
            Set("FooterStroke", Hex("#0F000000"));
            Set("TrackBrush", Hex("#1A000000"));
            Set("ButtonBackground", Hex("#B3FFFFFF"));
            Set("ButtonStroke", Hex("#14000000"));
            Set("ButtonHover", Hex("#80F9F9F9"));
            Set("ButtonPressed", Hex("#4DF9F9F9"));
            Set("SubtleHover", Hex("#09000000"));
            Set("SubtlePressed", Hex("#06000000"));
            Set("Divider", Hex("#0F000000"));
            Set("WarningBrush", Hex("#C47F12"));
            Set("CriticalBrush", Hex("#C42B1C"));
            Set("WarningBadgeBackground", Hex("#FFF4CE"));
            Set("WarningBadgeText", Hex("#7A4D00"));
            Set("CriticalBadgeBackground", Hex("#FDE7E9"));
            Set("CriticalBadgeText", Hex("#A4262C"));
            Set("PrimaryText", Hex("#FFFFFF"));
            Set("SkeletonBrush", Hex("#0F000000"));
        }
    }

    /// <summary>Bar colour for a usage level: the Windows accent colour until 75%, then amber, then red.</summary>
    public Brush BarBrush(UsageLevel level) => level switch
    {
        UsageLevel.Normal => (Brush)Application.Current.Resources["AccentBrush"],
        UsageLevel.Warning => (Brush)Application.Current.Resources["WarningBrush"],
        _ => (Brush)Application.Current.Resources["CriticalBrush"],
    };

    public static Color Hex(string hex) => (Color)ColorConverter.ConvertFromString(hex);
}

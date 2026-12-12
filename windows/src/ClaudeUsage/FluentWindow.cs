using System;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;

namespace ClaudeUsage;

/// <summary>
/// A normal window (Settings, the session key dialog) drawn like a Windows 11 app window: Mica
/// backdrop, dark or light title bar following the Windows theme, Segoe UI and theme colours.
/// Falls back to a solid background where Mica isn't available.
/// </summary>
public class FluentWindow : Window
{
    readonly Theme theme = App.Instance.Theme;
    IntPtr hwnd;

    public FluentWindow()
    {
        FontFamily = new FontFamily("Segoe UI");
        FontSize = 14;
        UseLayoutRounding = true;
        SetResourceReference(ForegroundProperty, "TextPrimary");
        SourceInitialized += (_, _) =>
        {
            hwnd = new WindowInteropHelper(this).Handle;
            Apply();
        };
        theme.Changed += Apply;
        Closed += (_, _) => theme.Changed -= Apply;
    }

    void Apply()
    {
        if (hwnd == IntPtr.Zero) return;
        Native.SetDwmInt(hwnd, Native.DWMWA_USE_IMMERSIVE_DARK_MODE, theme.AppsDark ? 1 : 0);
        var source = HwndSource.FromHwnd(hwnd);
        if (Native.SupportsSystemBackdrop && theme.TransparencyOn)
        {
            if (source?.CompositionTarget is { } target) target.BackgroundColor = Colors.Transparent;
            var margins = new Native.MARGINS(-1);
            Native.DwmExtendFrameIntoClientArea(hwnd, ref margins);
            Native.SetDwmInt(hwnd, Native.DWMWA_SYSTEMBACKDROP_TYPE, Native.DWMSBT_MAINWINDOW);
            Background = Brushes.Transparent;
        }
        else
        {
            var solid = (SolidColorBrush)Application.Current.Resources["PanelFallback"];
            if (source?.CompositionTarget is { } target) target.BackgroundColor = solid.Color;
            Background = solid;
        }
    }
}

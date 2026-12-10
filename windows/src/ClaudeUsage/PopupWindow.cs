using System;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shell;
using System.Windows.Threading;

namespace ClaudeUsage;

/// <summary>
/// A Windows 11 flyout: Acrylic backdrop drawn by the system, rounded corners, no title bar,
/// not in Alt+Tab, closes on Esc or when you click anywhere else. Used by the usage flyout and the
/// right-click menu. When Acrylic isn't available (transparency effects off, Windows 10, older
/// Windows 11) it falls back to a solid panel, as Windows' own flyouts do.
/// </summary>
public class PopupWindow : Window
{
    readonly Theme theme;
    readonly DispatcherTimer activateRetry;
    IntPtr hwnd;
    Func<int, int, (int X, int Y)>? placer;

    /// <summary>When it last closed: a click on the tray icon that closed it shouldn't reopen it.</summary>
    public DateTime LastHidden { get; private set; } = DateTime.MinValue;

    /// <summary>The element that slides up and fades in when the popup opens.</summary>
    protected FrameworkElement? AnimatedContent { get; set; }

    public PopupWindow()
    {
        theme = App.Instance.Theme;
        ResizeMode = ResizeMode.NoResize;
        ShowInTaskbar = false;
        ShowActivated = true;
        Topmost = true;
        SizeToContent = SizeToContent.Height;
        Background = Brushes.Transparent;
        FontFamily = new FontFamily("Segoe UI");
        UseLayoutRounding = true;
        WindowStartupLocation = WindowStartupLocation.Manual;
        Left = -32000;
        Top = -32000;

        WindowChrome.SetWindowChrome(this, new WindowChrome
        {
            CaptionHeight = 0,
            GlassFrameThickness = new Thickness(-1),
            ResizeBorderThickness = new Thickness(0),
            CornerRadius = new CornerRadius(0),
            UseAeroCaptionButtons = false,
        });

        SourceInitialized += (_, _) =>
        {
            hwnd = new WindowInteropHelper(this).Handle;
            Native.MakeToolWindow(hwnd);
            ApplyBackdrop();
        };
        Deactivated += (_, _) => Close();
        PreviewKeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape) { Close(); e.Handled = true; }
        };
        IsVisibleChanged += (_, _) =>
        {
            if (!IsVisible) LastHidden = DateTime.UtcNow;
        };
        theme.Changed += ApplyBackdrop;
        // Content changed height while open (new state, banner): keep the bottom edge where it was.
        // Keep the popup anchored as its height changes (a banner appears, a new state) and when it
        // lands on a screen with different scaling. The size comes from WPF's own layout, not from
        // the window rectangle, which can still hold the old size at this moment.
        SizeChanged += (_, e) => { if (IsVisible) Place(e.NewSize); };
        DpiChanged += (_, _) =>
        {
            if (IsVisible) Dispatcher.InvokeAsync(() => Place(null), DispatcherPriority.Loaded);
        };

        // If Windows didn't hand us the foreground, we'd never get "deactivated" and the popup
        // would stay open; try again shortly after opening.
        activateRetry = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
        activateRetry.Tick += (_, _) =>
        {
            activateRetry.Stop();
            if (IsVisible && !IsActive) { Native.SetForegroundWindow(hwnd); Activate(); }
        };
    }

    /// <summary>Hides instead of closing, so the window can be shown again.</summary>
    public new void Close() => Hide();

    protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
    {
        // Alt+F4 and the system menu: hide rather than destroy.
        e.Cancel = true;
        Hide();
        base.OnClosing(e);
    }

    void ApplyBackdrop()
    {
        if (hwnd == IntPtr.Zero) return;
        Native.SetDwmInt(hwnd, Native.DWMWA_USE_IMMERSIVE_DARK_MODE, theme.AppsDark ? 1 : 0);
        if (Native.IsWindows11)
            Native.SetDwmInt(hwnd, Native.DWMWA_WINDOW_CORNER_PREFERENCE, Native.DWMWCP_ROUND);

        var source = HwndSource.FromHwnd(hwnd);
        bool acrylic = Native.SupportsSystemBackdrop && theme.TransparencyOn;
        if (acrylic)
        {
            if (source?.CompositionTarget is { } target) target.BackgroundColor = Colors.Transparent;
            var margins = new Native.MARGINS(-1);
            Native.DwmExtendFrameIntoClientArea(hwnd, ref margins);
            Native.SetDwmInt(hwnd, Native.DWMWA_SYSTEMBACKDROP_TYPE, Native.DWMSBT_TRANSIENTWINDOW);
            Background = Brushes.Transparent;
        }
        else
        {
            var fallback = (SolidColorBrush)Application.Current.Resources["PanelFallback"];
            if (source?.CompositionTarget is { } target) target.BackgroundColor = fallback.Color;
            Background = fallback;
        }
    }

    /// <summary>Lays the window out off-screen, then places it with <paramref name="place"/> (pixel width, height → x, y).</summary>
    protected void ShowPlaced(Func<int, int, (int X, int Y)> place)
    {
        if (!IsVisible)
        {
            Left = -32000;
            Top = -32000;
            Show();
        }
        UpdateLayout();
        placer = place;
        Place(null);
        Activate();
        Native.SetForegroundWindow(hwnd);
        Focus();
        activateRetry.Start();
        PlayOpenAnimation();
    }

    /// <summary>Moves the window so its edges land where <see cref="placer"/> says, in physical pixels.</summary>
    void Place(Size? size)
    {
        if (placer is null || hwnd == IntPtr.Zero) return;
        var dpi = VisualTreeHelper.GetDpi(this);
        var w = (int)Math.Round((size?.Width ?? ActualWidth) * dpi.DpiScaleX);
        var h = (int)Math.Round((size?.Height ?? ActualHeight) * dpi.DpiScaleY);
        if (w <= 0 || h <= 0) return;
        var (x, y) = placer(w, h);
        Native.MoveWindow(hwnd, x, y);
    }

    /// <summary>Slide up 40 px and fade in over 250 ms (skipped when Windows animations are off).</summary>
    void PlayOpenAnimation()
    {
        if (AnimatedContent is null) return;
        if (!SystemParameters.ClientAreaAnimation)
        {
            AnimatedContent.Opacity = 1;
            AnimatedContent.RenderTransform = Transform.Identity;
            return;
        }
        var shift = new TranslateTransform(0, 40);
        AnimatedContent.RenderTransform = shift;
        var ease = new ExponentialEase { EasingMode = EasingMode.EaseOut, Exponent = 6 };
        var duration = new Duration(TimeSpan.FromMilliseconds(250));
        shift.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(40, 0, duration) { EasingFunction = ease });
        AnimatedContent.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, duration) { EasingFunction = ease });
    }
}

using System;
using System.Threading.Tasks;
using System.Windows;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;

namespace ClaudeUsage;

/// <summary>
/// claude.ai's own sign-in page in a window. It shares the hidden page's WebView2 profile, so once the
/// person is signed in here the hidden page is too. "Continue with Google/Apple" open pop-ups, which
/// WebView2 shows as real windows linked to this page.
/// </summary>
sealed class SignInWindow : Window
{
    readonly WebView2 web = new();
    bool signedIn;
    bool cookieChecked;

    /// <summary>The window landed back on claude.ai past its sign-in screens (or a session cookie exists after closing).</summary>
    public event Action? SignedIn;

    public SignInWindow()
    {
        Title = "Sign in to Claude";
        Width = 480;
        Height = 720;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Content = web;
        Loaded += async (_, _) => await InitAsync();
        Closing += async (_, e) =>
        {
            if (signedIn || cookieChecked || web.CoreWebView2 is null) return;
            e.Cancel = true; // look for the session cookie first, then close for real
            cookieChecked = true;
            await CheckCookieAsync();
            Close();
        };
        Closed += (_, _) => web.Dispose();
    }

    async Task InitAsync()
    {
        try
        {
            await web.EnsureCoreWebView2Async(await WebEnvironment.GetAsync());
        }
        catch (Exception e)
        {
            Log.Write($"Sign-in window failed to start WebView2: {e}");
            MessageBox.Show(this,
                WebEnvironment.IsRuntimeMissing(e) ? WebEnvironment.MissingRuntimeMessage : $"Couldn't open the sign-in page ({e.Message}).",
                "Claude Usage", MessageBoxButton.OK, MessageBoxImage.Warning);
            Close();
            return;
        }
        var core = web.CoreWebView2;
        // Light, like the Mac app's sign-in window: in dark mode Google's prompt inside claude.ai
        // can get a white box behind it.
        core.Profile.PreferredColorScheme = CoreWebView2PreferredColorScheme.Light;
        core.Settings.AreDevToolsEnabled = false;
        core.NavigationCompleted += (_, _) => CheckSignedIn();
        core.Navigate("https://claude.ai/login");
    }

    void CheckSignedIn()
    {
        if (signedIn || web.CoreWebView2?.Source is not { } source) return;
        if (!Uri.TryCreate(source, UriKind.Absolute, out var uri)) return;
        var onClaude = uri.Host == "claude.ai" || uri.Host.EndsWith(".claude.ai", StringComparison.Ordinal);
        var path = uri.AbsolutePath;
        if (onClaude && !path.StartsWith("/login", StringComparison.Ordinal) && !path.StartsWith("/magic-link", StringComparison.Ordinal))
        {
            signedIn = true;
            SignedIn?.Invoke();
            Close();
        }
    }

    /// <summary>Closed by hand: if claude.ai's session cookie is there anyway, treat it as signed in.</summary>
    async Task CheckCookieAsync()
    {
        try
        {
            var cookies = await web.CoreWebView2.CookieManager.GetCookiesAsync("https://claude.ai");
            foreach (var c in cookies)
            {
                if (c.Name == "sessionKey" && !string.IsNullOrEmpty(c.Value))
                {
                    signedIn = true;
                    SignedIn?.Invoke();
                    break;
                }
            }
        }
        catch (Exception e)
        {
            Log.Write($"Cookie check failed: {e.Message}");
        }
    }
}

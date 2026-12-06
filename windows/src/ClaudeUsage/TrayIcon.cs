using System;
using System.Drawing;
using System.Windows.Forms;

namespace ClaudeUsage;

/// <summary>
/// The notification-area icon. Redraws only when what it shows changes (fill step, colour, style,
/// taskbar theme, size), so most polls leave it untouched.
/// </summary>
sealed class TrayIcon : IDisposable
{
    readonly NotifyIcon icon = new() { Text = "Claude Usage" };
    IconState? shown;
    Icon? current;

    public event Action? LeftClick;
    public event Action? RightClick;
    public event Action? AlertClicked;

    public TrayIcon()
    {
        icon.MouseUp += (_, e) =>
        {
            if (e.Button == MouseButtons.Left) LeftClick?.Invoke();
            else if (e.Button == MouseButtons.Right) RightClick?.Invoke();
        };
        icon.BalloonTipClicked += (_, _) => AlertClicked?.Invoke();
    }

    public void Update(IconState state, string tooltip)
    {
        if (shown != state)
        {
            var next = IconRenderer.Render(state);
            icon.Icon = next;
            current?.Dispose();
            current = next;
            shown = state;
        }
        if (icon.Text != tooltip) icon.Text = tooltip;
        if (!icon.Visible) icon.Visible = true;
    }

    /// <summary>Shown by Windows 11 as a regular notification from Claude Usage.</summary>
    public void ShowAlert(string title, string body) =>
        icon.ShowBalloonTip(8000, title, string.IsNullOrEmpty(body) ? " " : body, ToolTipIcon.None);

    public void Dispose()
    {
        icon.Visible = false;
        icon.Dispose();
        current?.Dispose();
    }
}

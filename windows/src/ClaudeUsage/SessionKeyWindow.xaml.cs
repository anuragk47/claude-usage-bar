using System.Windows;

namespace ClaudeUsage;

public partial class SessionKeyWindow : FluentWindow
{
    public string Key => KeyBox.Password.Trim();

    public SessionKeyWindow()
    {
        InitializeComponent();
        Loaded += (_, _) => KeyBox.Focus();
    }

    void Connect_Click(object sender, RoutedEventArgs e)
    {
        if (Key.Length == 0) { KeyBox.Focus(); return; }
        DialogResult = true;
    }
}

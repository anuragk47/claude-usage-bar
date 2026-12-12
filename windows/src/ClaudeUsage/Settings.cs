using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Win32;

namespace ClaudeUsage;

public enum IconStyle { Gauge, GaugeWithNumber, Number }

public enum AlertMode { Off, At90, At75And90 }

public enum SourceKind { None, ClaudeAi, ClaudeCode }

/// <summary>Saved in %LOCALAPPDATA%\ClaudeUsageData\settings.json.</summary>
public sealed class Settings
{
    public SourceKind Source { get; set; } = SourceKind.None;
    public IconStyle IconStyle { get; set; } = IconStyle.Gauge;
    public bool TooltipShowsWeekly { get; set; } = true;
    public AlertMode Alerts { get; set; } = AlertMode.At90;
    public bool AutoUpdate { get; set; } = true;
    public bool TrayTipDismissed { get; set; }
    /// <summary>Set once the person has made a choice, so start-with-Windows isn't forced back on.</summary>
    public bool StartupChoiceMade { get; set; }
    public List<string> SentAlerts { get; set; } = new();

    /// <summary>
    /// Kept apart from the install folder (%LOCALAPPDATA%\ClaudeUsage), which the installer owns.
    /// </summary>
    public static string Folder { get; } =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ClaudeUsageData");

    static string FilePath => Path.Combine(Folder, "settings.json");

    static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },
    };

    public static Settings Load()
    {
        try
        {
            if (File.Exists(FilePath))
                return JsonSerializer.Deserialize<Settings>(File.ReadAllText(FilePath), Json) ?? new Settings();
        }
        catch (Exception e)
        {
            Log.Write($"Settings unreadable, starting fresh: {e.Message}");
        }
        return new Settings();
    }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(Folder);
            SentAlerts = SentAlerts.Skip(Math.Max(0, SentAlerts.Count - 50)).ToList();
            var tmp = FilePath + ".tmp";
            File.WriteAllText(tmp, JsonSerializer.Serialize(this, Json));
            if (File.Exists(FilePath)) File.Replace(tmp, FilePath, null);
            else File.Move(tmp, FilePath);
        }
        catch (Exception e)
        {
            Log.Write($"Couldn't save settings: {e.Message}");
        }
    }
}

/// <summary>Start with Windows, through the per-user Run key (no admin rights needed).</summary>
static class StartupRegistration
{
    const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    const string ValueName = "ClaudeUsage";

    public static bool IsEnabled
    {
        get
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKey);
            return key?.GetValue(ValueName) is string;
        }
    }

    public static void Set(bool enabled)
    {
        try
        {
            using var key = Registry.CurrentUser.CreateSubKey(RunKey);
            if (enabled)
                key.SetValue(ValueName, $"\"{ExePath()}\" --startup");
            else
                key.DeleteValue(ValueName, throwOnMissingValue: false);
        }
        catch (Exception e)
        {
            Log.Write($"Couldn't change start with Windows: {e.Message}");
        }
    }

    /// <summary>The installer keeps a stable launcher one folder up from the versioned app folder.</summary>
    static string ExePath()
    {
        var exe = Process.GetCurrentProcess().MainModule!.FileName;
        var dir = Path.GetDirectoryName(exe)!;
        if (string.Equals(Path.GetFileName(dir), "current", StringComparison.OrdinalIgnoreCase))
        {
            var stub = Path.Combine(Path.GetDirectoryName(dir)!, Path.GetFileName(exe));
            if (File.Exists(stub)) return stub;
        }
        return exe;
    }
}

/// <summary>A small rolling log in %LOCALAPPDATA%\ClaudeUsageData\logs, for helping friends debug.</summary>
static class Log
{
    static readonly object Gate = new();
    static string Dir => Path.Combine(Settings.Folder, "logs");
    static string FilePath => Path.Combine(Dir, "claude-usage.log");

    public static void Write(string message)
    {
        try
        {
            lock (Gate)
            {
                Directory.CreateDirectory(Dir);
                var info = new FileInfo(FilePath);
                if (info.Exists && info.Length > 512 * 1024)
                {
                    var old = Path.Combine(Dir, "claude-usage.old.log");
                    if (File.Exists(old)) File.Delete(old);
                    File.Move(FilePath, old);
                }
                File.AppendAllText(FilePath, $"{DateTimeOffset.Now:yyyy-MM-dd HH:mm:ss} {message}{Environment.NewLine}");
            }
        }
        catch
        {
            // Logging must never break the app.
        }
        Debug.WriteLine(message);
    }

    public static string Folder => Dir;
}

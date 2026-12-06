using System.Globalization;

namespace ClaudeUsage.Core;

public enum UsageLevel
{
    /// <summary>Under 75%.</summary>
    Normal,
    /// <summary>75% to 89%: amber, "Getting close".</summary>
    Warning,
    /// <summary>90% to 99%: red, "Almost at limit".</summary>
    Critical,
    /// <summary>100%: red, "Limit reached".</summary>
    Full,
}

public static class Levels
{
    public const double WarningAt = 75;
    public const double CriticalAt = 90;

    public static UsageLevel For(double percent) => percent switch
    {
        >= 100 => UsageLevel.Full,
        >= CriticalAt => UsageLevel.Critical,
        >= WarningAt => UsageLevel.Warning,
        _ => UsageLevel.Normal,
    };

    public static string? Badge(UsageLevel level) => level switch
    {
        UsageLevel.Warning => "Getting close",
        UsageLevel.Critical => "Almost at limit",
        UsageLevel.Full => "Limit reached",
        _ => null,
    };

    /// <summary>The gauge fill drawn in the tray icon: the nearest 5%, which is about as fine as 16 px can show.</summary>
    public static int IconStep(double percent)
    {
        var step = (int)Math.Round(Math.Clamp(percent, 0, 100) / 5.0, MidpointRounding.AwayFromZero) * 5;
        // Never show an empty gauge for real use, or a full one before the limit is actually hit.
        if (step == 0 && percent > 0) step = 5;
        if (step == 100 && percent < 100) step = 95;
        return step;
    }

    /// <summary>Whole percent for display, 0–100.</summary>
    public static int Whole(double percent) => (int)Math.Round(Math.Clamp(percent, 0, 100), MidpointRounding.AwayFromZero);

    /// <summary>Text drawn inside the icon in the number styles: digits, or "!" at the limit.</summary>
    public static string IconText(double percent) => percent >= 100 ? "!" : Whole(percent).ToString(CultureInfo.InvariantCulture);
}

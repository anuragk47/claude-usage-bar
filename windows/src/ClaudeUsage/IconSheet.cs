using System.IO;
using ClaudeUsage.Core;

namespace ClaudeUsage;

/// <summary>QA: every tray icon variant as a PNG (style × level × taskbar theme × size).</summary>
static class IconSheet
{
    public static void Write(string folder)
    {
        Directory.CreateDirectory(folder);
        var cases = new (string Name, double Percent, bool Stale, bool SignedOut)[]
        {
            ("p0", 0, false, false), ("p40", 40, false, false), ("p78", 78, false, false),
            ("p92", 92, false, false), ("p100", 100, false, false), ("stale", 60, true, false), ("signedout", 0, false, true),
        };
        foreach (var style in new[] { IconStyle.Gauge, IconStyle.GaugeWithNumber, IconStyle.Number })
        foreach (var dark in new[] { true, false })
        foreach (var size in new[] { 16, 20, 24, 32 })
        foreach (var c in cases)
        {
            var state = new IconState(style, Levels.IconStep(c.Percent), Levels.IconText(c.Percent),
                Levels.For(c.Percent), c.Stale, c.SignedOut, dark, size);
            using var bmp = IconRenderer.RenderBitmap(state);
            bmp.Save(Path.Combine(folder, $"{style}-{(dark ? "dark" : "light")}-{size}-{c.Name}.png"),
                System.Drawing.Imaging.ImageFormat.Png);
        }
    }
}

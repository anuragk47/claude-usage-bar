using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;
using ClaudeUsage.Core;

namespace ClaudeUsage;

/// <summary>What the tray icon should show. Equal states draw identical icons, so the tray skips redraws.</summary>
readonly record struct IconState(
    IconStyle Style,
    int Step,          // 0–100 in 5% steps (Levels.IconStep)
    string Text,       // digits, or "!" at the limit
    UsageLevel Level,
    bool Stale,        // sign-in expired, or no fresh data for 15 min: drawn at 40% opacity
    bool SignedOut,    // empty track with a small dot
    bool TaskbarDark,
    int Size);         // pixels: 16, 20, 24, 32…

/// <summary>
/// Draws the tray icon fresh at the size Windows asks for, so it stays sharp at every display scale.
/// The gauge is the same half-dial as the Mac app and the flyout header: a track, and a fill arc that
/// grows with the session %.
/// </summary>
static class IconRenderer
{
    static readonly Color Amber = ColorTranslator.FromHtml("#E8A33D");
    static readonly Color AmberOnLight = ColorTranslator.FromHtml("#C47F12");
    static readonly Color Red = ColorTranslator.FromHtml("#FF6B78");
    static readonly Color RedOnLight = ColorTranslator.FromHtml("#C42B1C");

    public static Icon Render(IconState s)
    {
        using var bmp = new Bitmap(s.Size, s.Size, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.TextRenderingHint = TextRenderingHint.AntiAlias;
            g.Clear(Color.Transparent);
            Draw(g, s);
        }
        return ToIcon(bmp);
    }

    static void Draw(Graphics g, IconState s)
    {
        float k = s.Size / 20f; // the design is drawn on a 20 × 20 grid
        int alpha = s.Stale ? 102 : 255;
        Color ink = s.TaskbarDark ? Color.White : ColorTranslator.FromHtml("#1A1A1A");
        Color track = s.TaskbarDark ? Color.FromArgb(77, 255, 255, 255) : Color.FromArgb(56, 0, 0, 0);
        Color fill = s.Level switch
        {
            UsageLevel.Normal => ink,
            UsageLevel.Warning => s.TaskbarDark ? Amber : AmberOnLight,
            _ => s.TaskbarDark ? Red : RedOnLight,
        };
        fill = Color.FromArgb(alpha * fill.A / 255, fill);
        track = Color.FromArgb(alpha * track.A / 255, track);

        if (s.SignedOut)
        {
            DrawArc(g, 10 * k, 14 * k, 7 * k, 3 * k, 100, track);
            using var dot = new SolidBrush(Color.FromArgb(alpha, ink));
            float d = Math.Max(4 * k, 3);
            g.FillEllipse(dot, s.Size - d - 0.5f, s.Size - d - 0.5f, d, d);
            return;
        }

        switch (s.Style)
        {
            case IconStyle.Gauge:
                DrawArc(g, 10 * k, 14 * k, 7 * k, 3 * k, 100, track);
                if (s.Step > 0) DrawArc(g, 10 * k, 14 * k, 7 * k, 3 * k, s.Step, fill);
                break;

            case IconStyle.GaugeWithNumber:
                // A smaller dial across the top, digits underneath.
                DrawArc(g, 10 * k, 8.6f * k, 6.2f * k, 2.2f * k, 100, track);
                if (s.Step > 0) DrawArc(g, 10 * k, 8.6f * k, 6.2f * k, 2.2f * k, s.Step, fill);
                DrawText(g, s.Text, new RectangleF(0, 9.2f * k, s.Size, s.Size - 9.2f * k), s.Size,
                         Color.FromArgb(alpha, s.Level == UsageLevel.Normal ? ink : fill), heightShare: 0.86f);
                break;

            case IconStyle.Number:
                DrawText(g, s.Text, new RectangleF(0, 0, s.Size, s.Size), s.Size, fill,
                         heightShare: s.Text.Length >= 3 ? 0.5f : 0.66f);
                break;
        }
    }

    /// <summary>Part of the top half-circle, from the left end, with round caps (percent of the half-circle).</summary>
    static void DrawArc(Graphics g, float cx, float cy, float r, float stroke, int percent, Color color)
    {
        using var pen = new Pen(color, stroke) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        float sweep = 180f * Math.Clamp(percent, 0, 100) / 100f;
        if (sweep < 1) sweep = 1;
        g.DrawArc(pen, cx - r, cy - r, 2 * r, 2 * r, 180, sweep);
    }

    /// <summary>Bold digits, centred in the box, scaled so their ink fills the given share of the box height.</summary>
    static void DrawText(Graphics g, string text, RectangleF box, int size, Color color, float heightShare)
    {
        using var family = new FontFamily("Segoe UI");
        using var path = new GraphicsPath();
        path.AddString(text, family, (int)FontStyle.Bold, 100f, PointF.Empty, StringFormat.GenericTypographic);
        var bounds = path.GetBounds();
        if (bounds.Width <= 0 || bounds.Height <= 0) return;

        float scale = Math.Min(box.Height * heightShare / bounds.Height, box.Width * 0.96f / bounds.Width);
        using var m = new Matrix();
        m.Translate(box.X + (box.Width - bounds.Width * scale) / 2f, box.Y + (box.Height - bounds.Height * scale) / 2f);
        m.Scale(scale, scale);
        m.Translate(-bounds.X, -bounds.Y);
        path.Transform(m);
        using var brush = new SolidBrush(color);
        g.FillPath(brush, path);
    }

    /// <summary>
    /// Wraps the bitmap in a one-image .ico (PNG inside) and loads it, which keeps the alpha channel
    /// exactly and leaves no icon handle to clean up.
    /// </summary>
    static Icon ToIcon(Bitmap bmp)
    {
        using var png = new MemoryStream();
        bmp.Save(png, ImageFormat.Png);
        var data = png.ToArray();

        var ico = new MemoryStream();
        using (var w = new BinaryWriter(ico, System.Text.Encoding.UTF8, leaveOpen: true))
        {
            w.Write((short)0); // reserved
            w.Write((short)1); // type: icon
            w.Write((short)1); // one image
            w.Write((byte)(bmp.Width >= 256 ? 0 : bmp.Width));
            w.Write((byte)(bmp.Height >= 256 ? 0 : bmp.Height));
            w.Write((byte)0);  // no palette
            w.Write((byte)0);  // reserved
            w.Write((short)1); // colour planes
            w.Write((short)32); // bits per pixel
            w.Write(data.Length);
            w.Write(6 + 16);   // image data offset
            w.Write(data);
        }
        ico.Position = 0;
        return new Icon(ico, bmp.Width, bmp.Height);
    }
}

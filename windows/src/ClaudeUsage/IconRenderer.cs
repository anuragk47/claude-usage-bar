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
        using var bmp = RenderBitmap(s);
        return ToIcon(bmp);
    }

    public static Bitmap RenderBitmap(IconState s)
    {
        var bmp = new Bitmap(s.Size, s.Size, PixelFormat.Format32bppArgb);
        using var g = Graphics.FromImage(bmp);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.TextRenderingHint = TextRenderingHint.AntiAlias;
        g.Clear(Color.Transparent);
        Draw(g, s);
        return bmp;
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
            // Not connected: the gauge drawn as an empty outline, like an empty tank.
            float w = Math.Max(1.2f * k, 1f);
            using var pen = new Pen(Color.FromArgb(alpha, ink), w) { LineJoin = LineJoin.Round };
            using var band = new GraphicsPath();
            float cx = 10 * k, cy = 14 * k, outer = 8.4f * k, inner = 5.6f * k;
            band.AddArc(cx - outer, cy - outer, 2 * outer, 2 * outer, 180, 180);
            band.AddLine(cx + outer, cy, cx + inner, cy);
            band.AddArc(cx - inner, cy - inner, 2 * inner, 2 * inner, 0, -180);
            band.CloseFigure();
            g.DrawPath(pen, band);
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
    /// Wraps the bitmap in a one-image .ico (classic 32-bit BGRA with alpha, the format every part of
    /// Windows reads) and loads it. Keeps the alpha channel exactly and leaves no icon handle to clean up.
    /// </summary>
    static Icon ToIcon(Bitmap bmp)
    {
        int w = bmp.Width, h = bmp.Height;
        var data = bmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        var pixels = new byte[w * h * 4];
        try
        {
            for (int y = 0; y < h; y++)
                System.Runtime.InteropServices.Marshal.Copy(data.Scan0 + y * data.Stride, pixels, y * w * 4, w * 4);
        }
        finally
        {
            bmp.UnlockBits(data);
        }

        int maskStride = ((w + 31) / 32) * 4;           // 1 bit per pixel, rows padded to 4 bytes
        int imageSize = 40 + pixels.Length + maskStride * h;

        var ico = new MemoryStream();
        using (var wr = new BinaryWriter(ico, System.Text.Encoding.UTF8, leaveOpen: true))
        {
            // ICONDIR
            wr.Write((short)0); wr.Write((short)1); wr.Write((short)1);
            // ICONDIRENTRY
            wr.Write((byte)(w >= 256 ? 0 : w)); wr.Write((byte)(h >= 256 ? 0 : h));
            wr.Write((byte)0); wr.Write((byte)0);
            wr.Write((short)1); wr.Write((short)32);
            wr.Write(imageSize); wr.Write(6 + 16);
            // BITMAPINFOHEADER (height counts the colour rows and the mask rows)
            wr.Write(40); wr.Write(w); wr.Write(h * 2);
            wr.Write((short)1); wr.Write((short)32);
            wr.Write(0); wr.Write(pixels.Length + maskStride * h);
            wr.Write(0); wr.Write(0); wr.Write(0); wr.Write(0);
            // Colour rows, bottom-up, BGRA (LockBits already gives BGRA byte order)
            for (int y = h - 1; y >= 0; y--) wr.Write(pixels, y * w * 4, w * 4);
            // AND mask: all zero, the alpha channel decides transparency
            wr.Write(new byte[maskStride * h]);
        }
        ico.Position = 0;
        return new Icon(ico, w, h);
    }
}

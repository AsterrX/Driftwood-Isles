using System.Numerics;
using Raylib_cs;

namespace Driftwood;

public enum Align { Left, Center, Right }

/// <summary>
/// Crisp pixel text. Silkscreen is rasterised large and each 125-unit design pixel is
/// sampled at its centre, giving an exact 8px bitmap font with no blur.
/// </summary>
public static unsafe class Text
{
    public static Font Font;
    public const int LineH = 10;

    public static void Load()
    {
        string path = Path.Combine(Paths.Assets, "fonts", "Silkscreen.ttf");
        Font = BuildPixelFont(path, 128, 12.5f, 103f, 8);
    }

    static Font BuildPixelFont(string path, int big, float ps, float baseline, int newBaseline)
    {
        var cps = Enumerable.Range(32, 95).Concat(Enumerable.Range(160, 96)).ToArray();
        var f = Raylib.LoadFontEx(path, big, cps, cps.Length);
        int gc = f.GlyphCount;
        var imgs = new List<(int w, int h, bool[] px)>();
        var offs = new List<(int x, int y)>();
        for (int g = 0; g < gc; g++)
        {
            var gi = f.Glyphs[g];
            var im = gi.Image;
            Color* c = Raylib.LoadImageColors(im);
            int ox = gi.OffsetX, oy = gi.OffsetY;
            int i0 = (int)Math.Floor(ox / ps), i1 = (int)Math.Floor((ox + im.Width) / ps);
            int j0 = (int)Math.Floor((oy - baseline) / ps), j1 = (int)Math.Floor((oy + im.Height - baseline) / ps);
            int w = Math.Max(1, i1 - i0 + 1), h = Math.Max(1, j1 - j0 + 1);
            var px = new bool[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int sx = (int)((i0 + x + 0.5f) * ps) - ox, sy = (int)(baseline + (j0 + y + 0.5f) * ps) - oy;
                    px[y * w + x] = sx >= 0 && sy >= 0 && sx < im.Width && sy < im.Height && c[sy * im.Width + sx].A > 127;
                }
            Raylib.UnloadImageColors(c);
            imgs.Add((w, h, px));
            offs.Add((i0, newBaseline + j0));
        }
        int AW = 256, cx = 1, cy = 1, rowh = 0;
        var pos = new (int x, int y)[gc];
        for (int g = 0; g < gc; g++)
        {
            var (w, h, _) = imgs[g];
            if (cx + w + 1 > AW) { cx = 1; cy += rowh + 1; rowh = 0; }
            pos[g] = (cx, cy); cx += w + 1; rowh = Math.Max(rowh, h);
        }
        int AH = cy + rowh + 2;
        var atlas = Raylib.GenImageColor(AW, AH, Pal.Clear);
        Color* d = (Color*)atlas.Data;
        for (int g = 0; g < gc; g++)
        {
            var (w, h, px) = imgs[g];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    if (px[y * w + x]) d[(pos[g].y + y) * AW + pos[g].x + x] = Color.White;
            f.Recs[g] = new Rectangle(pos[g].x, pos[g].y, w, h);
            f.Glyphs[g].OffsetX = offs[g].x;
            f.Glyphs[g].OffsetY = offs[g].y;
            f.Glyphs[g].AdvanceX = (int)Math.Round(f.Glyphs[g].AdvanceX / ps);
        }
        f.Texture = Raylib.LoadTextureFromImage(atlas);
        Raylib.UnloadImage(atlas);
        f.BaseSize = 8;
        f.GlyphPadding = 0;
        Raylib.SetTextureFilter(f.Texture, TextureFilter.Point);
        return f;
    }

    public static int Width(string s, int scale = 1)
    {
        if (string.IsNullOrEmpty(s)) return 0;
        return (int)Raylib.MeasureTextEx(Font, s, 8 * scale, 0).X;
    }

    public static int Draw(string s, float x, float y, Color c, int scale = 1, Align align = Align.Left,
        Color? shadow = null)
    {
        if (string.IsNullOrEmpty(s)) return 0;
        int w = Width(s, scale);
        if (align == Align.Center) x -= w / 2;
        else if (align == Align.Right) x -= w;
        x = MathF.Round(x); y = MathF.Round(y);
        if (shadow.HasValue)
        {
            var sh = shadow.Value;
            if (c.A < 255) sh = Pal.A(sh, Math.Min((int)sh.A, (int)c.A));
            Raylib.DrawTextEx(Font, s, new Vector2(x + scale, y + scale), 8 * scale, 0, sh);
        }
        Raylib.DrawTextEx(Font, s, new Vector2(x, y), 8 * scale, 0, c);
        return w;
    }

    /// <summary>Draws text with a full 1px outline (for text over the world).</summary>
    public static int DrawOutlined(string s, float x, float y, Color c, Color outline, int scale = 1,
        Align align = Align.Left)
    {
        int w = Width(s, scale);
        if (align == Align.Center) x -= w / 2;
        else if (align == Align.Right) x -= w;
        x = MathF.Round(x); y = MathF.Round(y);
        if (c.A < 255) outline = Pal.A(outline, Math.Min((int)outline.A, (int)c.A));
        for (int dy = -1; dy <= 1; dy++)
            for (int dx = -1; dx <= 1; dx++)
                if (dx != 0 || dy != 0)
                    Raylib.DrawTextEx(Font, s, new Vector2(x + dx * scale, y + dy * scale), 8 * scale, 0, outline);
        Raylib.DrawTextEx(Font, s, new Vector2(x, y), 8 * scale, 0, c);
        return w;
    }

    public static List<string> Wrap(string s, int width, int scale = 1)
    {
        var lines = new List<string>();
        foreach (var para in s.Split('\n'))
        {
            string cur = "";
            foreach (var word in para.Split(' '))
            {
                string test = cur.Length == 0 ? word : cur + " " + word;
                if (Width(test, scale) <= width) cur = test;
                else
                {
                    if (cur.Length > 0) lines.Add(cur);
                    cur = word;
                    while (Width(cur, scale) > width && cur.Length > 1)
                    {
                        int n = cur.Length - 1;
                        while (n > 1 && Width(cur.Substring(0, n), scale) > width) n--;
                        lines.Add(cur.Substring(0, n));
                        cur = cur.Substring(n);
                    }
                }
            }
            lines.Add(cur);
        }
        return lines;
    }

    /// <summary>Draws wrapped text and returns the height used.</summary>
    public static int DrawWrapped(string s, float x, float y, int width, Color c, int lineH = LineH, int maxLines = 99)
    {
        var lines = Wrap(s, width);
        int n = Math.Min(lines.Count, maxLines);
        for (int i = 0; i < n; i++)
        {
            string ln = lines[i];
            if (i == maxLines - 1 && lines.Count > maxLines) ln = Fit(ln + "...", width);
            Draw(ln, x, y + i * lineH, c);
        }
        return n * lineH;
    }

    /// <summary>Shortens text with ".." so it fits in maxWidth.</summary>
    public static string Fit(string s, int maxWidth, int scale = 1)
    {
        if (Width(s, scale) <= maxWidth) return s;
        while (s.Length > 1 && Width(s + "..", scale) > maxWidth) s = s.Substring(0, s.Length - 1);
        return s.TrimEnd() + "..";
    }
}

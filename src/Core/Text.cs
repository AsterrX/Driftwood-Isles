using System.Numerics;
using Raylib_cs;

namespace Driftwood;

public enum Align { Left, Center, Right }

/// <summary>Crisp pixel text, drawn with the game's own letters (see <see cref="Lettering"/>).</summary>
public static unsafe class Text
{
    public static Font Font;
    public const int LineH = 10;

    public static void Load()
    {
        var plain = Lettering.All();
        var glyphs = new List<(int cp, int w, int h, int oy, bool[] px)>();
        void Add(int cp, int w, int h, int oy, bool[] px) => glyphs.Add((cp, w, h, oy, px));
        Add(' ', 3, 1, Top, new bool[3]); Add(160, 3, 1, Top, new bool[3]);
        foreach (var (cp, g) in plain) Add(cp, g.w, g.h, Top, g.px);
        for (int cp = 192; cp < 256; cp++)
        {
            var (ch, mark) = Lettering.Accent(cp);
            if (mark == 0 || plain.ContainsKey(cp)) continue;
            var b = plain[ch];
            var rows = Lettering.Mark(mark).Split('/');
            bool low = char.IsLower(ch), under = mark == 7;
            // small letters have two free rows above them; capitals grow upwards
            int up = under || low && rows.Length <= 2 ? 0 : rows.Length;
            int w = Math.Max(b.w, rows[0].Length), h = Math.Max(b.h + up, under ? 9 : 0), dx = (w - b.w) / 2, mx = (w - rows[0].Length + 1) / 2;
            var px = new bool[w * h];
            for (int y = 0; y < b.h; y++) for (int x = 0; x < b.w; x++) if (b.px[y * b.w + x] && !(ch == 'i' && y == 0)) px[(y + up) * w + x + dx] = true;
            for (int y = 0; y < rows.Length; y++) for (int x = 0; x < rows[0].Length; x++) if (rows[y][x] == '#') px[(y + (under ? 7 : 0)) * w + x + mx] = true;
            Add(cp, w, h, Top - up, px);
        }
        Font = Pack(glyphs);
    }

    const int Top = 0;

    /// <summary>Puts the letters on one small texture and wraps them up as a raylib font.</summary>
    static Font Pack(List<(int cp, int w, int h, int oy, bool[] px)> gs)
    {
        const int AW = 256, AH = 128;
        var f = new Font { BaseSize = 8, GlyphCount = gs.Count, GlyphPadding = 0 };
        f.Glyphs = (GlyphInfo*)Raylib.MemAlloc((uint)(gs.Count * sizeof(GlyphInfo)));
        f.Recs = (Rectangle*)Raylib.MemAlloc((uint)(gs.Count * sizeof(Rectangle)));
        var atlas = Raylib.GenImageColor(AW, AH, Pal.Clear);
        Color* d = (Color*)atlas.Data;
        int cx = 1, cy = 1;
        for (int i = 0; i < gs.Count; i++)
        {
            var g = gs[i];
            if (cx + g.w + 1 > AW) { cx = 1; cy += 12; }
            for (int y = 0; y < g.h; y++) for (int x = 0; x < g.w; x++) if (g.px[y * g.w + x]) d[(cy + y) * AW + cx + x] = Color.White;
            f.Recs[i] = new Rectangle(cx, cy, g.w, g.h);
            f.Glyphs[i] = new GlyphInfo { Value = g.cp, OffsetX = 0, OffsetY = g.oy, AdvanceX = g.w + 1 };
            cx += g.w + 1;
        }
        f.Texture = Raylib.LoadTextureFromImage(atlas);
        Raylib.UnloadImage(atlas);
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

using System.Numerics;
using Raylib_cs;

namespace Driftwood;

/// <summary>The name of the game as fat brush letters that bob on the water, each on its own.</summary>
public static class Logo
{
    static readonly Dictionary<(char, int), (Texture2D tex, int left)> made = new();

    static List<Vector2> Curve(Vector2 a, Vector2 b, Vector2 c, int n = 14) =>
        Enumerable.Range(0, n + 1).Select(i => i / (float)n).Select(t => (1 - t) * (1 - t) * a + 2 * t * (1 - t) * b + t * t * c).ToList();
    static List<Vector2> Oval(float cx, float cy, float rx, float ry, float from = 0, float to = 360, int n = 30) =>
        Enumerable.Range(0, n + 1).Select(i => (from + (to - from) * i / n) * MathF.PI / 180).Select(a => new Vector2(cx + MathF.Cos(a) * rx, cy + MathF.Sin(a) * ry)).ToList();
    static List<Vector2> Line(params float[] p) => Enumerable.Range(0, p.Length / 2).Select(i => new Vector2(p[i * 2], p[i * 2 + 1])).ToList();

    /// <summary>Brush strokes of each letter. 0 is the top of a capital, 1 the line it stands on.</summary>
    static (float w, List<Vector2>[] strokes) Shape(char c) => c switch
    {
        'D' => (0.72f, new[] { Line(0, 0, 0, 1), Oval(0.06f, 0.5f, 0.66f, 0.5f, -90, 90), Line(0, 0, 0.1f, 0), Line(0, 1, 0.1f, 1) }),
        'r' => (0.4f, new[] { Line(0, 0.42f, 0, 1), Curve(new(0, 0.66f), new(0.06f, 0.4f), new(0.4f, 0.44f)) }),
        'i' => (0f, new[] { Line(0, 0.44f, 0, 1), Line(0, 0.12f, 0, 0.14f) }),
        'f' => (0.46f, new[] { Curve(new(0.5f, 0.04f), new(0.16f, -0.1f), new(0.17f, 0.34f)), Line(0.17f, 0.34f, 0.17f, 1), Line(-0.02f, 0.44f, 0.42f, 0.44f) }),
        't' => (0.46f, new[] { Line(0.17f, 0.12f, 0.17f, 0.74f), Curve(new(0.17f, 0.74f), new(0.17f, 1.04f), new(0.46f, 0.98f)), Line(-0.02f, 0.42f, 0.44f, 0.42f) }),
        'w' => (0.88f, new[] { Line(0, 0.42f, 0.2f, 1, 0.44f, 0.52f, 0.68f, 1, 0.88f, 0.42f) }),
        'o' => (0.62f, new[] { Oval(0.31f, 0.71f, 0.31f, 0.29f) }),
        'd' => (0.6f, new[] { Oval(0.3f, 0.71f, 0.3f, 0.29f), Line(0.6f, 0, 0.6f, 1) }),
        'I' => (0.4f, new[] { Line(0.2f, 0, 0.2f, 1), Line(0, 0, 0.4f, 0), Line(0, 1, 0.4f, 1) }),
        's' => (0.46f, new[] { Curve(new(0.46f, 0.46f), new(0.02f, 0.34f), new(0.04f, 0.58f)), Curve(new(0.04f, 0.58f), new(0.1f, 0.68f), new(0.26f, 0.71f)), Curve(new(0.26f, 0.71f), new(0.5f, 0.76f), new(0.46f, 0.88f)), Curve(new(0.46f, 0.88f), new(0.4f, 1.08f), new(0, 0.96f)) }),
        'l' => (0f, new[] { Line(0, 0, 0, 1) }),
        'e' => (0.56f, new[] { Line(0.03f, 0.69f, 0.54f, 0.69f), Oval(0.28f, 0.71f, 0.28f, 0.29f, -8, -318) }),
        _ => (0.2f, Array.Empty<List<Vector2>>()),
    };

    static float Dist(Vector2 p, Vector2 a, Vector2 b)
    {
        var d = b - a; float l = d.LengthSquared();
        float k = l < 1e-6f ? 0 : Math.Clamp(Vector2.Dot(p - a, d) / l, 0, 1);
        return Vector2.Distance(p, a + d * k);
    }

    const int Pad = 8;

    static (Texture2D tex, int left) Letter(char ch, int size)
    {
        if (made.TryGetValue((ch, size), out var m)) return m;
        var (w, strokes) = Shape(ch);
        float r = size * 0.118f;
        int cw = (int)(w * size + r * 2) + Pad * 2, chh = (int)(size + r * 2) + Pad * 2;
        var ink = new bool[cw, chh];
        for (int y = 0; y < chh; y++)
            for (int x = 0; x < cw; x++)
            {
                var p = new Vector2(x + 0.5f - Pad - r, y + 0.5f - Pad - r) / size;
                foreach (var s in strokes) for (int i = 1; i < s.Count && !ink[x, y]; i++) ink[x, y] = Dist(p, s[i - 1], s[i]) * size <= r;
            }
        bool In(int x, int y) => x >= 0 && y >= 0 && x < cw && y < chh && ink[x, y];
        Color top = Pal.Hex("fff3cf"), mid = Pal.Hex("ffcf74"), low = Pal.Hex("f08a5d"), side = Pal.Hex("a8483f"), line = Pal.Hex("2a2038");
        var c = new Canvas(cw, chh);
        // a thick edge below and a dark line round everything, so it reads on any sky
        for (int y = 0; y < chh; y++) for (int x = 0; x < cw; x++)
        {
            bool near = false;
            for (int d = 0; d <= 3 && !near; d++) for (int a = -1; a <= 1 && !near; a++) for (int b = -1; b <= 1 && !near; b++) near = In(x + a, y + b - d);
            if (near) c.Set(x, y, line);
        }
        for (int y = 0; y < chh; y++) for (int x = 0; x < cw; x++)
        {
            if (In(x, y))
            {
                float t = Math.Clamp((y - Pad) / (size + r * 2), 0, 1);
                // two flat steps with a checkered seam between them, like the rest of the pixel art
                float q = t * 4 + ((x + y) % 2 == 0 ? 0.16f : -0.16f);
                var col = q < 1 ? top : q < 2 ? Pal.Mix(top, mid, 0.6f) : q < 2.9f ? mid : q < 3.6f ? Pal.Mix(mid, low, 0.55f) : low;
                if (!In(x, y - 1)) col = Color.White;
                else if (!In(x, y + 1)) col = Pal.Shade(col, 0.86f);
                c.Set(x, y, col);
            }
            else if (In(x, y - 1) || In(x, y - 2) || In(x, y - 3)) c.Set(x, y, side);
        }
        return made[(ch, size)] = (c.ToTexture(), (int)(w * size + r * 2));
    }

    /// <summary>Draws the name with its top left corner at x, y. Returns its width.</summary>
    public static int Draw(float x, float y, float t, int size = 34)
    {
        int Word(string s, float x0, float y0, int sz, int seed)
        {
            float cx = x0;
            for (int i = 0; i < s.Length; i++)
            {
                var (tex, w) = Letter(s[i], sz);
                float bob = MathF.Round(MathF.Sin(t * 1.5f - (i + seed) * 0.55f) * 1.6f);
                Raylib.DrawTexture(tex, (int)cx - Pad, (int)(y0 + bob) - Pad, Color.White);
                cx += w + sz / 14f;
            }
            return (int)(cx - x0);
        }
        int a = Word("Driftwood", x, y, size, 0);
        int b = Word("Isles", x + size * 0.9f, y + size * 1.34f, size, 3);
        Waves(x + size * 0.9f + b + 8, y + size * 2.2f, a - b - size * 0.9f - 8, t);
        return a;
    }

    /// <summary>Three little lines of sea with a sail going by.</summary>
    static void Waves(float x, float y, float w, float t)
    {
        if (w < 30) return;
        float bx = x + w / 2 + MathF.Sin(t * 0.25f) * (w / 2 - 12), by = y - 6 + MathF.Round(MathF.Sin(t * 1.7f));
        bool right = MathF.Cos(t * 0.25f) > 0;
        void P(int dx, int dy, int pw, int ph, Color c) => Raylib.DrawRectangle((int)bx + (right ? dx : -dx - pw), (int)by + dy, pw, ph, c);
        var o = Pal.Hex("2a2038");
        P(-9, -1, 18, 6, o); P(-1, -18, 3, 18, o); for (int i = 0; i < 8; i++) { P(1, -17 + i * 2, 2 + i, 2, o); P(-2 - i / 2 * 1, -12 + i * 2 - 2, 2 + i / 2, 2, o); }
        P(-8, 0, 16, 2, Pal.Hex("e07a5a")); P(-6, 2, 12, 2, Pal.Hex("a8483f")); P(0, -17, 1, 17, Pal.Hex("c99a62"));
        for (int i = 0; i < 7; i++) { P(1, -15 + i * 2, 1 + i, 2, Pal.Hex(i < 4 ? "fffaec" : "f2dfb8")); if (i > 1) P(-1 - i / 2, -13 + i * 2 - 2, i / 2, 2, Pal.Hex("b4dccb")); }
        for (int k = 0; k < 3; k++)
            for (int i = 0; i < w; i += 2)
            {
                float yy = y + k * 5 + MathF.Sin(i * 0.22f + t * (1.6f - k * 0.3f) + k * 2) * 1.5f;
                float edge = Math.Min(1, Math.Min(i, w - i) / 14f);
                if (Util.Hash01((int)(i / 2 + t * (k + 1)), k, 5) < 0.12f) continue;
                Raylib.DrawRectangle((int)x + i, (int)yy + 1, 2, 2, Pal.A(o, 0.5f * edge));
                Raylib.DrawRectangle((int)x + i, (int)yy, 2, 1, Pal.A(k == 0 ? Color.White : Pal.Hex("bfe9ec"), edge * (1 - k * 0.22f)));
            }
    }
}

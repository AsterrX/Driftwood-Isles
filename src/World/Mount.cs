using System.Numerics;
using Raylib_cs;

namespace Driftwood;

/// <summary>
/// A tall mountain with a path that winds all the way round it. The front of every turn is a ledge you can see;
/// at each end the path slips behind the mountain, and comes out higher up on the other side.
/// </summary>
public sealed class Mount
{
    public const int CW = 320, CH = 280, High = 226;
    public readonly float Bx, By;                        // middle of its foot, in pixels
    readonly (float x0, float y0, float x1, float y1, bool back)[] legs;
    public Prop Body, Lips;
    const float TopY = -214, TopRx = 33, TopRy = 11;

    static float Half(float h) => 134 - 0.47f * h;       // half as wide as the mountain is at a height

    public Mount(float bx, float by)
    {
        Bx = bx; By = by;
        const float Out = 11;
        var l = new List<(float, float, float, float, bool)>();
        float lx = -146, ly = 3;
        foreach (var (h1, h2) in new[] { (44f, 70f), (104f, 130f), (160f, 184f) })
        {
            float rx = Half(h1) + Out, nx = -(Half(h2) + Out);
            l.Add((lx, ly, rx, -h1, false)); l.Add((rx, -h1, nx, -h2, true));
            lx = nx; ly = -h2;
        }
        l.Add((lx, ly, -8, TopY + 6, false));
        legs = l.ToArray();
    }

    public Vector2 Summit => new(Bx, By + TopY);
    /// <summary>A spot on the front of a turn (0 is the lowest), from 0 at its left to 1 at its right.</summary>
    public Vector2 Ledge(int turn, float t) { var g = legs[turn * 2]; return new(Bx + g.x0 + (g.x1 - g.x0) * t, By + g.y0 + (g.y1 - g.y0) * t); }

    bool OnTop(float x, float y) { float dx = x / TopRx, dy = (y - TopY) / TopRy; return dx * dx + dy * dy <= 1; }

    int Leg(float x, float y, float slack = 0)
    {
        int best = -1; float bd = 7 + slack;
        for (int i = 0; i < legs.Length; i++)
        {
            var (x0, y0, x1, y1, _) = legs[i]; float a = Math.Min(x0, x1) - 5, b = Math.Max(x0, x1) + 5;
            if (x < a || x > b) continue;
            float t = Math.Clamp((x - x0) / (x1 - x0), 0, 1), d = MathF.Abs(y - (y0 + (y1 - y0) * t));
            if (d < bd) { bd = d; best = i; }
        }
        return best;
    }

    /// <summary>True where the mountain decides who can stand, instead of the ground.</summary>
    public bool Covers(float wx, float wy)
    {
        float x = wx - Bx, y = wy - By, h = -y;
        if (x < -170 || x > 170 || h > High + 20 || h < -20) return false;
        if (x < -139 && h < 16) return false;                          // the first step of the path lies on open ground
        if (Leg(x, y, 4) >= 0 && h > 2) return true;
        float foot = 13 * MathF.Sqrt(Math.Max(0, 1 - x * x / (136f * 136f)));
        // the turns of the path stick out past the rock: up there, off the path is a drop, not the ground behind
        return h > 0 ? MathF.Abs(x) < Half(h) + (h > 30 ? 22 : 4) : MathF.Abs(x) < 136 && -h < foot;
    }

    public bool Stands(float wx, float wy) { float x = wx - Bx, y = wy - By; return Leg(x, y) >= 0 || OnTop(x, y); }

    /// <summary>0 not on it, 1 on the front, 2 round the back.</summary>
    public int Side(float wx, float wy)
    {
        float x = wx - Bx, y = wy - By;
        if (x < -170 || x > 170 || y < -High - 10 || y > 12) return 0;
        if (OnTop(x, y)) return 1;
        int l = Leg(x, y, 3);
        return l < 0 || l == 0 && x < -139 ? 0 : legs[l].back ? 2 : 1;
    }

    /// <summary>Which stretch of path you're on. Where two meet at a turn, the one you were on wins.</summary>
    public int LegAt(float wx, float wy, int prefer)
    {
        float x = wx - Bx, y = wy - By;
        int l = Leg(x, y, 3);
        if (prefer >= 0 && prefer < legs.Length && l != prefer && Near(prefer, x, y) < 4) return prefer;
        return l;
    }

    float Near(int i, float x, float y)
    {
        var (x0, y0, x1, y1, _) = legs[i];
        if (x < Math.Min(x0, x1) - 5 || x > Math.Max(x0, x1) + 5) return 99;
        float t = Math.Clamp((x - x0) / (x1 - x0), 0, 1); return MathF.Abs(y - (y0 + (y1 - y0) * t));
    }

    /// <summary>At a turn: the stretch above (up) or below this one, if you're standing where they meet.</summary>
    public int Turn(int leg, float wx, float wy, bool up)
    {
        if (leg < 0) return -1;
        int o = up ? leg + 1 : leg - 1;
        if (o < 0 || o >= legs.Length) return -1;
        var (x0, y0, x1, y1, _) = legs[up ? leg : o];       // the lower one ends where the higher one starts
        return Vector2.Distance(new(wx - Bx, wy - By), new(x1, y1)) < 9 ? o : -1;
    }

    public float SlopeOf(int leg) => leg < 0 ? 0 : (legs[leg].y1 - legs[leg].y0) / (legs[leg].x1 - legs[leg].x0);

    /// <summary>How steeply the path climbs where you stand, so walking along it keeps you on it.</summary>
    public float Slope(float wx, float wy)
    {
        if (OnTop(wx - Bx, wy - By)) return 0;
        int l = Leg(wx - Bx, wy - By, 3); if (l < 0) return 0;
        var g = legs[l]; return (g.y1 - g.y0) / (g.x1 - g.x0);
    }

    public float? SortFor(float x, float y) => Side(x, y) switch { 1 => By + 1 + (y - By) * 0.002f, 2 => By - 1, _ => null };

    // ------------------------------------------------------------------ painting
    public static (Canvas body, Canvas lips) Paint()
    {
        var m = new Mount(CW / 2, CH - 24);
        var body = new Canvas(CW, CH); var lips = new Canvas(CW, CH);
        Color rockHi = Pal.Hex("a9bcd8"), rock = Pal.Hex("8196b8"), rockLo = Pal.Hex("5f7297"), deep = Pal.Hex("42527a"), snow = Pal.Hex("f7fbff"), snowLo = Pal.Hex("cfdef0"), track = Pal.Hex("e3eaf4"), trackLo = Pal.Hex("b9c9df");
        static float N(float x, float y) => World.NoiseAt(x, y);
        bool Inside(float x, float h)
        {
            if (h > High) return false;
            if (h < 0) return -h < 13 * MathF.Sqrt(Math.Max(0, 1 - x * x / (136f * 136f)));
            float rough = (N(h * 0.11f + (x > 0 ? 40 : 0), 3) - 0.5f) * 9 + (N(h * 0.3f + (x > 0 ? 80 : 0), 7) - 0.5f) * 4;
            return MathF.Abs(x) < Half(h) + rough * Math.Min(1, (High - h) / 30f);
        }
        for (int py = 0; py < CH; py++)
            for (int px = 0; px < CW; px++)
            {
                float x = px + 0.5f - m.Bx, y = py + 0.5f - m.By, h = -y;
                if (Inside(x, h))
                {
                    // big facets of rock lit from the left, with snow lying on whatever faces up
                    float w = Half(Math.Max(0, h)), u = x / w;
                    float ridge = N(x * 0.035f + h * 0.012f + 5, h * 0.03f) * 0.65f + N(x * 0.09f - h * 0.04f, h * 0.07f + 9) * 0.35f;
                    float lit = 0.56f - u * 0.30f + (ridge - 0.5f) * 1.25f;
                    float crack = MathF.Abs(N(x * 0.06f + 30, h * 0.045f + x * 0.02f) - 0.5f);
                    var c = lit > 0.72f ? rockHi : lit > 0.46f ? rock : lit > 0.24f ? rockLo : deep;
                    if (crack < 0.018f) c = Pal.Mix(c, deep, 0.7f);
                    float cover = h / High * 0.75f + (N(x * 0.05f + 70, h * 0.09f) - 0.5f) * 1.1f + (N(x * 0.21f, h * 0.3f) - 0.5f) * 0.25f;
                    if (cover > 0.46f) c = lit > 0.42f ? snow : snowLo;
                    else if (cover > 0.42f) c = snowLo;
                    if (h < 10) c = Pal.Mix(c, snow, (10 - h) / 16f);
                    body.Set(px, py, c);
                }
            }
        // the ledges cut into the front
        void Cut(Canvas g, float x0, float y0, float x1, float y1, bool lip)
        {
            for (int px = 0; px < CW; px++)
            {
                float x = px + 0.5f - m.Bx;
                if (x < Math.Min(x0, x1) - 7 || x > Math.Max(x0, x1) + 7) continue;
                float t = Math.Clamp((x - x0) / (x1 - x0), 0, 1), line = y0 + (y1 - y0) * t, wob = (N(x * 0.08f, y0) - 0.5f) * 3;
                float over = Math.Max(0, Math.Max(Math.Min(x0, x1) - x, x - Math.Max(x0, x1))), pinch = over * over * 0.12f;
                int top = (int)(m.By + line - 8 + wob + pinch), bot = (int)(m.By + line + 5 + wob * 0.6f - pinch);
                if (!lip) for (int k = 1; k <= 13; k++) if (g.Solid(px, top - k)) g.Set(px, top - k, Pal.Mix(g.Get(px, top - k), deep, 0.62f - k * 0.04f));
                for (int py = top; py <= bot; py++)
                {
                    float q = (py - top) / (float)Math.Max(1, bot - top), n = Util.Hash01(px / 2, py / 2, 17);
                    var c = q < 0.18f ? trackLo : n < 0.16f ? trackLo : n > 0.9f ? snow : track;
                    g.Set(px, py, c);
                }
                for (int k = 1; k <= 4; k++) if (lip || g.Solid(px, bot + k) || over == 0) g.Set(px, bot + k, k == 1 ? snow : k < 4 ? rockLo : deep);
                if (!lip) for (int k = 5; k <= 12; k++) if (g.Solid(px, bot + k)) g.Set(px, bot + k, Pal.Mix(g.Get(px, bot + k), deep, 0.42f - k * 0.03f));
            }
        }
        foreach (var (x0, y0, x1, y1, back) in m.legs)
        {
            if (!back) { Cut(body, x0 < -140 ? -137 : x0, y0, x1, y1, false); continue; }
            Cut(lips, x0 - 26, y0 + (y1 - y0) * 26 / (x0 - x1), x0, y0, true); Cut(lips, x1, y1, x1 + 26, y1 - (y1 - y0) * 26 / (x0 - x1), true);
        }
        // the summit
        for (int py = 0; py < CH; py++)
            for (int px = 0; px < CW; px++)
            {
                float x = (px + 0.5f - m.Bx) / (TopRx + 3), y = (py + 0.5f - m.By - TopY) / (TopRy + 2), d = x * x + y * y;
                if (d < 1) body.Set(px, py, d > 0.86f ? snowLo : Util.Hash01(px / 2, py / 2, 18) < 0.12f ? trackLo : track);
                else if (d < 1.5f && y > 0 && MathF.Abs(x) < 1) body.Set(px, py, rockLo);
            }
        return (body.Outlined(Pal.Hex("33406a")), lips.Outlined(Pal.Hex("33406a")));
    }

    /// <summary>Puts the mountain into the world as two layers that people can walk between.</summary>
    public void Raise()
    {
        Prop P(string tex, float sort) => new() { Tex = Art.T[tex], X = Bx, Y = By, DrawX = Bx - CW / 2, DrawY = By - (CH - 24), Sort = sort, Kind = "mount", Flat = true, InteractPos = new(Bx, By) };
        Lips = P("mount_lips", By - 2); Body = P("mount", By);
    }
}

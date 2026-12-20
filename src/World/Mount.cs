using System.Numerics;
using Raylib_cs;

namespace Driftwood;

/// <summary>
/// A tall mountain with a path that winds all the way round it. The front of every turn is a ledge you can see;
/// at each end the path slips behind the mountain, and comes out higher up on the other side.
/// </summary>
public sealed class Mount
{
    // tall and slim: about twelve people high, and only a little wider at its foot than it is tall at its waist
    public const int CW = 300, CH = 404, High = 374;
    const float Foot = 116, TopY = -360, TopRx = 30, TopRy = 10, Out = 3;
    public readonly float Bx, By;                        // middle of its foot, in pixels
    readonly (float x0, float y0, float x1, float y1, bool back)[] legs;
    public Prop Body, Lips;

    static float Half(float h) => Foot - 0.235f * h;     // half as wide as the mountain is at a height
    public int Legs => legs.Length;
    float StartX => legs[0].x0;

    public Mount(float bx, float by)
    {
        Bx = bx; By = by;
        var l = new List<(float, float, float, float, bool)>();
        float lx = -(Foot + 12), ly = 3;
        // each pair: where a stretch on the front reaches the right edge, and where the one behind comes out on the left
        foreach (var (h1, h2) in new[] { (46f, 70f), (110f, 134f), (174f, 198f), (238f, 262f), (290f, 306f) })
        {
            float rx = Half(h1) + Out, nx = -(Half(h2) + Out);
            l.Add((lx, ly, rx, -h1, false)); l.Add((rx, -h1, nx, -h2, true));
            lx = nx; ly = -h2;
        }
        l.Add((lx, ly, 20, TopY + 6, false));              // the last stretch comes out onto the summit
        legs = l.ToArray();
    }

    public Vector2 Summit => new(Bx, By + TopY);
    /// <summary>Where you land after sliding down: just off the foot of the path.</summary>
    public Vector2 Bottom => new(Bx + StartX - 14, By + 8);
    /// <summary>How many turns the front of the path has (the last one ends on the summit).</summary>
    public int Fronts => (legs.Length + 1) / 2;
    /// <summary>A spot on the front of a turn (0 is the lowest), from 0 at its left to 1 at its right.</summary>
    public Vector2 Ledge(int turn, float t) { var g = legs[turn * 2]; return new(Bx + g.x0 + (g.x1 - g.x0) * t, By + g.y0 + (g.y1 - g.y0) * t); }

    bool OnTop(float x, float y) { float dx = x / TopRx, dy = (y - TopY) / TopRy; return dx * dx + dy * dy <= 1; }
    public bool AtSummit(float wx, float wy) => OnTop(wx - Bx, wy - By);

    int Leg(float x, float y, float slack = 0)
    {
        int best = -1; float bd = 99;
        for (int i = 0; i < legs.Length; i++)
        {
            var (x0, y0, x1, y1, _) = legs[i]; float a = Math.Min(x0, x1) - 5, b = Math.Max(x0, x1) + 5;
            if (x < a || x > b) continue;
            float t = Math.Clamp((x - x0) / (x1 - x0), 0, 1), d = MathF.Abs(y - (y0 + (y1 - y0) * t));
            // a steep stretch is a little wider up and down, so both feet still fit on it
            float room = 7 + slack + MathF.Abs((y1 - y0) / (x1 - x0)) * 6;
            if (d < room && d < bd) { bd = d; best = i; }
        }
        return best;
    }

    /// <summary>True where the mountain decides who can stand, instead of the ground.</summary>
    public bool Covers(float wx, float wy)
    {
        float x = wx - Bx, y = wy - By, h = -y;
        if (x < -(Foot + 40) || x > Foot + 40 || h > High + 20 || h < -20) return false;
        if (x < StartX + 7 && h < 16) return false;                     // the first step of the path lies on open ground
        if (Leg(x, y, 4) >= 0 && h > 2) return true;
        float foot = 12 * MathF.Sqrt(Math.Max(0, 1 - x * x / (Foot * Foot)));
        // the turns of the path stick out past the rock: up there, off the path is a drop, not the ground behind
        return h > 0 ? MathF.Abs(x) < Half(h) + (h > 30 ? 22 : 4) : MathF.Abs(x) < Foot && -h < foot;
    }

    public bool Stands(float wx, float wy) { float x = wx - Bx, y = wy - By; return Leg(x, y) >= 0 || OnTop(x, y); }

    /// <summary>0 not on it, 1 on the front, 2 round the back.</summary>
    public int Side(float wx, float wy)
    {
        float x = wx - Bx, y = wy - By;
        if (x < -(Foot + 40) || x > Foot + 40 || y < -High - 10 || y > 12) return 0;
        if (OnTop(x, y)) return 1;
        int l = Leg(x, y, 3);
        return l < 0 || l == 0 && x < StartX + 7 ? 0 : legs[l].back ? 2 : 1;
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

    /// <summary>
    /// At a bend, step round to the back of the mountain (W) or back out to the front (S), going up or coming down.
    /// Gives the stretch you'd be on, or -1 if there's no bend here that way.
    /// </summary>
    public int Step(int leg, float wx, float wy, bool toBack)
    {
        if (leg < 0 || leg >= legs.Length || legs[leg].back == toBack) return -1;
        var at = new Vector2(wx - Bx, wy - By);
        foreach (int o in new[] { leg + 1, leg - 1 })
        {
            if (o < 0 || o >= legs.Length || legs[o].back != toBack) continue;
            var joint = o > leg ? new Vector2(legs[leg].x1, legs[leg].y1) : new Vector2(legs[leg].x0, legs[leg].y0);
            if (Vector2.Distance(at, joint) < 13) return o;
        }
        return -1;
    }

    /// <summary>
    /// From a low bit of the path out front, the snow you'd land on if you hopped down (S), or null if it's too high
    /// or there's no room. Lets you step off the lowest stretch anywhere, not only at its far end.
    /// </summary>
    public Vector2? DropBelow(float wx, float wy, Func<float, float, bool> free)
    {
        if (Side(wx, wy) != 1 || AtSummit(wx, wy) || By - wy > 56) return null;
        for (int d = 6; d <= 90; d += 2)
            if (Side(wx, wy + d) == 0 && !Covers(wx, wy + d) && free(wx, wy + d)) return new Vector2(wx, wy + d);
        return null;
    }

    /// <summary>At a bend: 1 if W takes you round the back, 2 if S brings you out in front, 0 if this isn't a bend.</summary>
    public int StepHere(int leg, float wx, float wy) => Step(leg, wx, wy, true) >= 0 ? 1 : Step(leg, wx, wy, false) >= 0 ? 2 : 0;

    /// <summary>The height of a stretch of path at x, in world pixels.</summary>
    public float YOn(int leg, float wx)
    {
        var (x0, y0, x1, y1, _) = legs[leg];
        float t = Math.Clamp((wx - Bx - x0) / (x1 - x0), 0, 1); return By + y0 + (y1 - y0) * t;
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
        Color rockHi = Pal.Hex("a9bcd8"), rock = Pal.Hex("8196b8"), rockLo = Pal.Hex("5f7297"), deep = Pal.Hex("42527a"), snow = Pal.Hex("f7fbff"), snowLo = Pal.Hex("cfdef0");
        // the path is trodden snow, a little greyer than fresh snow, so it reads as a track and not a shelf
        Color track = Pal.Hex("cdd8e8"), trackHi = Pal.Hex("e4ebf5"), trackLo = Pal.Hex("aebdd4"), print = Pal.Hex("9aabc7"), stone = Pal.Hex("6d7fa3");
        static float N(float x, float y) => World.NoiseAt(x, y);
        bool Inside(float x, float h)
        {
            if (h > High) return false;
            if (h < 0) return -h < 12 * MathF.Sqrt(Math.Max(0, 1 - x * x / (Foot * Foot)));
            float rough = (N(h * 0.11f + (x > 0 ? 40 : 0), 3) - 0.5f) * 9 + (N(h * 0.3f + (x > 0 ? 80 : 0), 7) - 0.5f) * 4;
            // a craggy crown above the summit ledge
            float crown = h > -TopY ? -(h + TopY) * 1.6f + (N(x * 0.2f, 31) - 0.5f) * 10 : 0;
            return MathF.Abs(x) < Half(h) + rough * Math.Min(1, (High - h) / 30f) + crown;
        }
        for (int py = 0; py < CH; py++)
            for (int px = 0; px < CW; px++)
            {
                float x = px + 0.5f - m.Bx, y = py + 0.5f - m.By, h = -y;
                if (Inside(x, h))
                {
                    // big facets of rock lit from the left, with snow lying on whatever faces up
                    float w = Half(Math.Max(0, h)), u = x / Math.Max(8, w);
                    float ridge = N(x * 0.035f + h * 0.012f + 5, h * 0.03f) * 0.65f + N(x * 0.09f - h * 0.04f, h * 0.07f + 9) * 0.35f;
                    float lit = 0.56f - u * 0.30f + (ridge - 0.5f) * 1.25f;
                    float crack = MathF.Abs(N(x * 0.06f + 30, h * 0.045f + x * 0.02f) - 0.5f);
                    var c = lit > 0.72f ? rockHi : lit > 0.46f ? rock : lit > 0.24f ? rockLo : deep;
                    if (crack < 0.018f) c = Pal.Mix(c, deep, 0.7f);
                    float cover = h / High * 0.55f + (N(x * 0.05f + 70, h * 0.09f) - 0.5f) * 1.1f + (N(x * 0.21f, h * 0.3f) - 0.5f) * 0.25f;
                    if (cover > 0.46f) c = lit > 0.42f ? snow : snowLo;
                    else if (cover > 0.42f) c = snowLo;
                    if (h < 10) c = Pal.Mix(c, snow, (10 - h) / 16f);
                    body.Set(px, py, c);
                }
            }
        // the path is cut into the face: a shadowed wall above it, trodden snow, and a rim of stones on the drop side
        void Cut(Canvas g, float x0, float y0, float x1, float y1, bool lip, bool curlLeft = true)
        {
            for (int px = 0; px < CW; px++)
            {
                float x = px + 0.5f - m.Bx;
                if (x < Math.Min(x0, x1) - (curlLeft ? 5 : 0) || x > Math.Max(x0, x1) + 5) continue;
                float t = Math.Clamp((x - x0) / (x1 - x0), 0, 1), line = y0 + (y1 - y0) * t, wob = (N(x * 0.08f, y0) - 0.5f) * 2;
                // past its ends the path wraps round the side of the mountain, like a ring round a post seen from above:
                // it turns up and away, getting thinner, and goes behind the rock. Both bends are drawn this way, so the
                // stretch in front and the one behind read as one path
                float over = Math.Max(0, Math.Max(Math.Min(x0, x1) - x, x - Math.Max(x0, x1))), pinch = over * over * 0.2f;
                line -= over * over * 0.12f;
                int top = (int)(m.By + line - 6 + wob + pinch), bot = (int)(m.By + line + 3 + wob * 0.5f - pinch);
                if (bot < top) continue;
                // on the front the path is cut into the rock, right out to the edge, where it curls round the bend
                void Put(int py, Color c) => g.Set(px, py, c);
                if (!lip) for (int k = 1; k <= 7; k++) if (g.Solid(px, top - k)) g.Set(px, top - k, Pal.Mix(g.Get(px, top - k), deep, 0.5f - k * 0.06f));
                for (int py = top; py <= bot; py++)
                {
                    float q = (py - top) / (float)Math.Max(1, bot - top), n = Util.Hash01(px / 2, py / 2, 17);
                    // shadowed against the wall, catching the light towards the drop
                    var c = q < 0.25f ? trackLo : q > 0.75f ? trackHi : n < 0.12f ? trackLo : track;
                    Put(py, c);
                }
                // footprints down the middle, two by two
                int mid = (top + bot) / 2;
                if (over == 0 && (px + (int)y0) % 7 is 0 or 1) Put(mid + ((px + (int)y0) / 7 % 2 == 0 ? -1 : 1), print);
                // the rim: a few stones, then the dark rock below
                bool rock1 = Util.Hash01(px / 3, (int)y0, 23) < 0.55f;
                Put(bot + 1, rock1 ? stone : rockLo); Put(bot + 2, deep);
                if (rock1 && Util.Hash01(px / 3, (int)y0, 24) < 0.35f) Put(bot, stone);
                if (!lip) for (int k = 3; k <= 9; k++) if (g.Solid(px, bot + k)) g.Set(px, bot + k, Pal.Mix(g.Get(px, bot + k), deep, 0.34f - k * 0.03f));
            }
        }
        foreach (var (x0, y0, x1, y1, back) in m.legs)
        {
            // the stretches behind are hidden: the front ones curl round to meet them (the first starts on flat ground)
            if (!back) Cut(body, x0 < m.StartX + 4 ? m.StartX + 9 : x0, y0, x1, y1, false, x0 >= m.StartX + 4);
        }
        // the summit
        for (int py = 0; py < CH; py++)
            for (int px = 0; px < CW; px++)
            {
                float x = (px + 0.5f - m.Bx) / (TopRx + 3), y = (py + 0.5f - m.By - TopY) / (TopRy + 2), d = x * x + y * y;
                if (d < 1) body.Set(px, py, d > 0.86f ? snowLo : Util.Hash01(px / 2, py / 2, 18) < 0.12f ? trackLo : snow);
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

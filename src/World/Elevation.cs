using System.Numerics;
using Raylib_cs;

namespace Driftwood;

/// <summary>A flight of steps between a hill's level and the one below it (2 tiles wide, always facing south).</summary>
public sealed class Stair
{
    public int X, Y;        // left tile, first tile below the edge
    public int Level;       // the upper level
    public string Region;
}

/// <summary>A cave mouth, or the way back out. Walking into Area takes you to To.</summary>
public sealed class Portal
{
    public string Cave;
    public bool In;                 // true: from the islands into the cave
    public Rectangle Area;
    public Vector2 To;
    public Dir Face;
}

/// <summary>Hills, mountains and cliffs. Every tile has a level; cliffs are drawn and blocked where levels meet.</summary>
public sealed partial class World
{
    public const int FaceH = 24;                // how tall a cliff looks, in pixels
    public readonly byte[] Hgt = new byte[W * H];
    readonly bool[] cliffNear = new bool[W * H];
    public readonly List<Stair> Stairs = new();
    public readonly List<Rectangle> Passes = new();   // stairs and cave mouths: places where levels connect
    public readonly List<Portal> Portals = new();
    public readonly List<(Vector2 top, float w, string kind)> Falls = new();

    // ------------------------------------------------------------------ shaping
    void Raise(float cx, float cy, float rx, float ry, byte level, int seed, float amp = 0.1f)
    {
        var r = new Random(seed);
        float p0 = (float)r.NextDouble() * 6.28f, p1 = (float)r.NextDouble() * 6.28f;
        for (int y = Math.Max(2, (int)(cy - ry * 1.3f) - 1); y < Math.Min(H - 2, (int)(cy + ry * 1.3f) + 2); y++)
            for (int x = Math.Max(2, (int)(cx - rx * 1.3f) - 1); x < Math.Min(W - 2, (int)(cx + rx * 1.3f) + 2); x++)
            {
                float dx = (x + 0.5f - cx) / rx, dy = (y + 0.5f - cy) / ry;
                float a = MathF.Atan2(dy, dx);
                if (MathF.Sqrt(dx * dx + dy * dy) > 1 + amp * (0.6f * MathF.Sin(3 * a + p0) + 0.4f * MathF.Sin(5 * a + p1))) continue;
                if (T[I(x, y)] == Tl.Ocean || Tl.Plank(T[I(x, y)])) continue;
                Hgt[I(x, y)] = Math.Max(Hgt[I(x, y)], level);
                // every level stands on a wider one, so there's always a ledge to walk on
                for (int l = level - 1, m = 2; l >= 1; l--, m += 2)
                    for (int oy = -m; oy <= m + 1; oy++)
                        for (int ox = -m; ox <= m; ox++)
                            if (In(x + ox, y + oy) && T[I(x + ox, y + oy)] != Tl.Ocean && !Tl.Plank(T[I(x + ox, y + oy)]))
                                Hgt[I(x + ox, y + oy)] = Math.Max(Hgt[I(x + ox, y + oy)], (byte)l);
            }
    }

    /// <summary>Takes off one-tile bumps so cliffs run in clean curves.</summary>
    void SmoothHills()
    {
        for (int pass = 0; pass < 4; pass++)
        {
            var o = (byte[])Hgt.Clone();
            for (int y = 1; y < H - 1; y++)
                for (int x = 1; x < W - 1; x++)
                {
                    byte h = o[I(x, y)];
                    byte l = o[I(x - 1, y)], r = o[I(x + 1, y)], u = o[I(x, y - 1)], d = o[I(x, y + 1)];
                    if (h > 0 && l < h && r < h) Hgt[I(x, y)] = Math.Max(l, r);
                    else if (h > 0 && u < h && d < h) Hgt[I(x, y)] = Math.Max(u, d);
                    else if (l > h && r > h && T[I(x, y)] != Tl.Ocean) Hgt[I(x, y)] = Math.Min(l, r);
                }
        }
    }

    /// <summary>Makes the cliff's south edge straight around a column and returns the last tile on top of it.</summary>
    int StraightEdge(int x0, int x1, int ty, int level)
    {
        int e = ty;
        while (e < H - 4 && Hgt[I((x0 + x1) / 2, e + 1)] >= level) e++;
        for (int x = x0; x <= x1; x++)
        {
            for (int y = e - 2; y <= e; y++) if (Hgt[I(x, y)] < level) Hgt[I(x, y)] = (byte)level;
            for (int y = e + 1; y <= e + 4; y++) if (Hgt[I(x, y)] >= level) Hgt[I(x, y)] = (byte)(level - 1);
            for (int y = e - 1; y <= e + 3; y++) Reserved.Add(I(x, y));
        }
        return e;
    }

    void AddStair(int tx, int ty, int level)
    {
        int e = StraightEdge(tx - 1, tx + 2, ty, level);
        Stairs.Add(new Stair { X = tx, Y = e + 1, Level = level, Region = RegionIds[Reg[I(tx, e)]] });
        for (int y = e - 1; y <= e + 4; y++) for (int x = tx - 1; x <= tx + 2; x++) occupied.Add(I(x, y));
    }

    readonly List<(string cave, int x, int y)> mouths = new();

    void AddCaveMouth(string cave, int tx, int ty, int level)
    {
        int e = StraightEdge(tx - 1, tx + 1, ty, level);
        mouths.Add((cave, tx, e + 1));
        for (int y = e - 1; y <= e + 4; y++) for (int x = tx - 1; x <= tx + 1; x++) { occupied.Add(I(x, y)); Reserved.Add(I(x, y)); }
    }

    void GenHills()
    {
        // Willowmere highlands, with the old lookout on top
        Raise(71, 58, 15, 6.6f, 1, 31);
        Raise(77, 55.5f, 7, 2.8f, 2, 32);
        AddStair(67, 60, 1);
        AddStair(74, 56, 2);
        AddCaveMouth("cave_willow", 79, 60, 1);
        // Mossy Marsh: a dry knoll over the pools
        Raise(23, 105, 8.5f, 3.4f, 1, 33);
        AddStair(28, 105, 1);
        // Coral Cay: palm hill
        Raise(123, 120.5f, 6, 3.8f, 1, 34);
        AddStair(121, 121, 1);
        // Frostpine peaks
        Raise(122, 15.5f, 15, 6.2f, 1, 35);
        Raise(124, 14, 10, 3.4f, 2, 36);
        Raise(125.5f, 12.4f, 5, 1.8f, 3, 37);
        AddStair(115, 18, 1);
        AddStair(120, 15, 2);
        AddStair(125, 12, 3);
        AddCaveMouth("cave_frost", 131, 18, 1);
        // Ember Rock: the caldera sits up on the volcano's shoulder
        Raise(174, 92.5f, 9.5f, 7.2f, 1, 38);
        Raise(177, 84.5f, 8, 3.0f, 2, 39);
        AddStair(172, 96, 1);
        AddStair(181, 85, 2);
        AddCaveMouth("cave_ember", 178, 96, 1);
        // Starfall Atoll: the lighthouse cliff
        Raise(32, 17, 9, 4.0f, 1, 40);
        AddStair(27, 18, 1);
        for (int i = 0; i < Hgt.Length; i++) if (T[i] == Tl.Ocean || Tl.Plank(T[i])) Hgt[i] = 0;
        SmoothHills();
        // smoothing must not undo the straight edges
        foreach (var s in Stairs) StraightEdge(s.X - 1, s.X + 2, s.Y - 1, s.Level);
        foreach (var (_, x, y) in mouths) StraightEdge(x - 1, x + 1, y - 1, 1);
        // the highland spring runs off the edge into the Lily Pond, and the caldera spills over its rim
        Falls.Add((new Vector2(61 * TS + 8, FallEdge(61, 60, 1) * TS), 22, "water"));
        Falls.Add((new Vector2(168 * TS + 8, FallEdge(168, 95, 1) * TS), 18, "lava"));
        MarkCliffs();
    }

    /// <summary>Straightens the edge under a spring and returns the first tile row below it.</summary>
    int FallEdge(int tx, int ty, int level)
    {
        int e = StraightEdge(tx - 1, tx + 1, ty, level);
        byte liquid = T[I(tx, ty)];
        for (int y = ty; y <= e + 3; y++)
            for (int x = tx; x <= tx; x++) if (!Tl.Water(T[I(x, y)])) T[I(x, y)] = Tl.Water(liquid) && liquid != Tl.Ocean ? liquid : T[I(x, y)];
        return e + 1;
    }

    void MarkCliffs()
    {
        Array.Clear(cliffNear);
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                byte h = Hgt[I(x, y)];
                for (int dy = -3; dy <= 1 && !cliffNear[I(x, y)]; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                        if (In(x + dx, y + dy) && Hgt[I(x + dx, y + dy)] != h) { cliffNear[I(x, y)] = true; break; }
            }
    }

    /// <summary>Level ground with no cliff edge or face touching it.</summary>
    public bool Flat(int x, int y)
    {
        if (!In(x, y)) return false;
        byte h = Hgt[I(x, y)];
        for (int dy = -2; dy <= 1; dy++)
            for (int dx = -1; dx <= 1; dx++)
                if (!In(x + dx, y + dy) || Hgt[I(x + dx, y + dy)] != h) return false;
        return true;
    }

    // ------------------------------------------------------------------ per-pixel queries
    /// <summary>How much a pixel belongs to level L or higher: &gt;= 0.5 is on it.</summary>
    float Rise(int L, float px, float py)
    {
        float fx = px / TS - 0.5f, fy = py / TS - 0.5f;
        int x0 = (int)MathF.Floor(fx), y0 = (int)MathF.Floor(fy);
        float ax = fx - x0, ay = fy - y0;
        float G(int x, int y) => In(x, y) && Hgt[y * W + x] >= L ? 1f : 0f;
        float v = (G(x0, y0) * (1 - ax) + G(x0 + 1, y0) * ax) * (1 - ay) + (G(x0, y0 + 1) * (1 - ax) + G(x0 + 1, y0 + 1) * ax) * ay;
        if (v > 0.02f && v < 0.98f) v += (Noise(px * 0.08f + L * 31, py * 0.08f) - 0.5f) * 0.3f + (Noise(px * 0.25f, py * 0.25f + L * 17) - 0.5f) * 0.1f;
        return v;
    }

    public const int OnFace = -1;

    /// <summary>The level you'd stand on at a pixel, or OnFace on a cliff's side.</summary>
    public int LevelAtPx(float px, float py)
    {
        int tx = (int)MathF.Floor(px / TS), ty = (int)MathF.Floor(py / TS);
        if (!In(tx, ty)) return 0;
        if (!cliffNear[I(tx, ty)]) return Hgt[I(tx, ty)];
        int lv = 0;
        for (int L = 3; L >= 1; L--) if (Rise(L, px, py) >= 0.5f) { lv = L; break; }
        for (int L = lv + 1; L <= 3; L++)
            for (int k = 2; k <= FaceH; k += 2)
                if (Rise(L, px, py - k) >= 0.5f) return OnFace;
        return lv;
    }

    bool InPass(float px, float py)
    {
        foreach (var r in Passes) if (px >= r.X && px < r.X + r.Width && py >= r.Y && py < r.Y + r.Height) return true;
        return false;
    }

    /// <summary>True when a cliff runs through the rectangle (so it can't be walked across here).</summary>
    bool CliffBlocks(Rectangle r)
    {
        int x0 = (int)(r.X / TS), x1 = (int)((r.X + r.Width - 1) / TS), y0 = (int)(r.Y / TS), y1 = (int)((r.Y + r.Height - 1) / TS);
        bool near = false;
        for (int y = y0; y <= y1 && !near; y++) for (int x = x0; x <= x1; x++) if (In(x, y) && cliffNear[I(x, y)]) { near = true; break; }
        if (!near) return false;
        int seen = -9;
        for (int k = 0; k < 6; k++)
        {
            float px = r.X + (k % 3) * (r.Width - 1) / 2, py = r.Y + (k / 3) * (r.Height - 1);
            if (InPass(px, py)) continue;
            int l = LevelAtPx(px, py);
            if (l == OnFace || (seen != -9 && l != seen)) return true;
            seen = l;
        }
        return false;
    }

    /// <summary>Whether someone can walk between two neighbouring tiles.</summary>
    public bool CanStep(int x0, int y0, int x1, int y1)
    {
        for (int k = 0; k <= 4; k++)
        {
            float x = (x0 + (x1 - x0) * k / 4f) * TS + 3, y = (y0 + (y1 - y0) * k / 4f) * TS + 6;
            if (CliffBlocks(new Rectangle(x, y, 10, 5))) return false;
        }
        return true;
    }

    /// <summary>Where you'd land if you hopped down off the ledge in front of you, or null.</summary>
    public Vector2? HopDown(Vector2 feet, Func<float, float, Rectangle> box)
    {
        int lv = LevelAtPx(feet.X, feet.Y - 2);
        if (lv <= 0) return null;
        for (int d = 10; d <= FaceH * 2; d += 2)
        {
            float y = feet.Y + d;
            int l = LevelAtPx(feet.X, y - 2);
            if (l == OnFace) continue;
            if (l >= lv) { if (d > 14) return null; continue; }
            if (!Collides(box(feet.X, y + 2), true)) return new Vector2(feet.X, y + 2);
        }
        return null;
    }

    // ------------------------------------------------------------------ painting
    static readonly Dictionary<string, (string hi, string mid, string lo, string dark)> CliffCols = new()
    {
        ["willow"] = ("b08a62", "94704e", "78583e", "523a2c"), ["marsh"] = ("8a8460", "706c4c", "58563c", "3a3a2a"),
        ["coral"] = ("ecc896", "d4a878", "b4865c", "82583c"), ["frost"] = ("b4c8dc", "92aac6", "7088a8", "4a5e80"),
        ["ember"] = ("6c5860", "54444c", "403238", "281e24"), ["starfall"] = ("b4a4d0", "9484b4", "746696", "4c4268"),
        ["lantern"] = ("c4b098", "a8927c", "8a7464", "5c4a48"), ["hollow"] = ("74708e", "5a5674", "444060", "2a2640"), ["thalassa"] = ("e4dccc", "c8c0b0", "a49c90", "6c6a70"),
        ["cave_willow"] = ("80706a", "685a58", "504448", "302830"), ["cave_frost"] = ("88a8d0", "6c88b4", "506894", "303e60"),
        ["cave_ember"] = ("785048", "5c3c3a", "442c2e", "261a1e"),
    };

    static (Color hi, Color mid, Color lo, Color dark) CliffPal(string region)
    {
        var c = CliffCols.TryGetValue(region, out var v) ? v : CliffCols["willow"];
        return (Pal.Hex(c.hi), Pal.Hex(c.mid), Pal.Hex(c.lo), Pal.Hex(c.dark));
    }

    Color FaceColor(string region, int px, int k, Color lip, int py)
    {
        var (hi, mid, lo, dark) = CliffPal(region);
        bool cave = region.StartsWith("cave");
        int hang = cave ? 1 : 2 + (int)(Util.Hash01(px / 2, 5, 61) * 3.4f);
        if (k <= hang) return Pal.Shade(lip, k == hang ? 0.7f : 0.88f);
        if (k >= FaceH - 1) return dark;
        // stacked, uneven slabs of rock
        int row = (k + (int)(Noise(px * 0.06f, py * 0.02f) * 5)) / 8, inRow = (k + (int)(Noise(px * 0.06f, py * 0.02f) * 5)) % 8;
        int wide = 9 + (int)(Util.Hash01(row, 3, 62) * 5);
        int at = px + (int)(Util.Hash01(row, 9, 63) * 40);
        int slab = at / wide, inX = at % wide;
        float tone = Util.Hash01(slab, row, 64);
        var c = tone < 0.3f ? Pal.Mix(mid, lo, 0.45f) : tone > 0.75f ? Pal.Mix(mid, hi, 0.4f) : mid;
        if (inX == 0 || inRow == 7) c = lo;
        else if (inRow == 0 || inX == 1) c = Pal.Mix(c, hi, 0.65f);
        if (inX == 0 && inRow == 7) c = dark;
        if (region is "ember" or "cave_ember" && inX == 0 && tone > 0.72f) c = Pal.Hex(inRow % 2 == 0 ? "ff7a2a" : "d8501a");
        if (region is "starfall" && Util.Hash01(px, py, 65) > 0.985f) c = Pal.Hex("fff4b0");
        if (region is "cave_frost" && Util.Hash01(px, py, 66) > 0.985f) c = Pal.Hex("d8f4ff");
        if (region is "willow" or "marsh" or "coral" or "lantern" or "thalassa" && k > FaceH - 7 && Util.Hash01(px / 2, k / 2, 67) < 0.28f) c = Pal.Mix(c, Pal.Hex("6f9a52"), 0.6f);
        return Pal.Shade(c, 1.04f - 0.26f * k / FaceH);
    }

    void BakeCliffs(Canvas g)
    {
        for (int ty = 1; ty < H - 1; ty++)
            for (int tx = 1; tx < W - 1; tx++)
            {
                int ti = I(tx, ty);
                bool wall = T[ti] == Tl.Void;
                if (!cliffNear[ti])
                {
                    if (wall) g.Rect(tx * TS, ty * TS, TS, TS, Pal.Hex("0c0a12"));
                    else if (Hgt[ti] > 0 && !Tl.Water(T[ti]))
                        for (int y = 0; y < TS; y++)
                            for (int x = 0; x < TS; x++) { int i = (ty * TS + y) * g.W + tx * TS + x; g.P[i] = Lift(g.P[i], Hgt[ti]); }
                    continue;
                }
                string reg = NearReg(tx, ty);
                for (int y = 0; y < TS; y++)
                    for (int x = 0; x < TS; x++)
                    {
                        int px = tx * TS + x, py = ty * TS + y, i = py * g.W + px;
                        int lv = 0; float top = 0;
                        for (int L = 3; L >= 1; L--) { top = Rise(L, px + 0.5f, py + 0.5f); if (top >= 0.5f) { lv = L; break; } }
                        int face = 0, shade = 0;
                        for (int L = lv + 1; L <= 3 && face == 0; L++)
                            for (int k = 1; k <= FaceH + 6; k++)
                                if (Rise(L, px + 0.5f, py + 0.5f - k) >= 0.5f) { if (k <= FaceH) face = k; else if (shade == 0) shade = k - FaceH; break; }
                        if (face > 0)
                        {
                            byte above = At(tx, (py - face) / TS);
                            var lip = above == Tl.Void ? CliffPal(reg).hi : Tl.Water(above) ? CliffPal(reg).hi : Art.Tiles[Tl.Name(above)][0].Get(8, 8);
                            g.P[i] = FaceColor(reg, px, face, lip, py);
                            continue;
                        }
                        if (lv > 0 && (wall || reg.StartsWith("cave")))
                        {
                            // the rock above a cave: a lit rim that fades into darkness
                            float t = Math.Clamp((top - 0.5f) / 0.45f, 0, 1);
                            var (hi, mid, _, dark) = CliffPal(reg);
                            g.P[i] = top < 0.56f ? Pal.Shade(mid, 0.8f) : Pal.Mix(Pal.Shade(dark, 0.9f), Pal.Hex("0c0a12"), t * 1.2f);
                            continue;
                        }
                        var c = Lift(g.P[i], lv);
                        if (lv > 0 && !Tl.Water(T[ti]))
                        {
                            if (top < 0.56f) c = Pal.Shade(c, 0.74f);
                            else if (top < 0.68f) c = Pal.Mix(c, Color.White, 0.16f);
                        }
                        if (shade > 0) c = Pal.Shade(c, 0.72f + shade * 0.045f);
                        else if (lv < 3 && Rise(lv + 1, px - 3.5f, py - 1) >= 0.5f) c = Pal.Shade(c, 0.84f);
                        g.P[i] = c;
                    }
            }
        var rock = Pal.Hex("0c0a12");
        g.Rect(0, SeaH * TS, W * TS, TS, rock); g.Rect(0, (H - 1) * TS, W * TS, TS, rock);
        g.Rect(0, SeaH * TS, TS, (H - SeaH) * TS, rock); g.Rect((W - 1) * TS, SeaH * TS, TS, (H - SeaH) * TS, rock);
        foreach (var s in Stairs) PaintStair(g, s);
        foreach (var (cave, x, y) in mouths) PaintMouth(g, cave, x, y);
    }

    /// <summary>Higher ground catches a little more light.</summary>
    static Color Lift(Color c, int level) => level == 0 ? c : Pal.Mix(c, Pal.Hex("fff8e0"), 0.05f * level);

    string NearReg(int tx, int ty)
    {
        for (int r = 0; r <= 4; r++)
            for (int dy = -r; dy <= r; dy++)
                for (int dx = -r; dx <= r; dx++)
                    if (In(tx + dx, ty + dy) && Reg[I(tx + dx, ty + dy)] != 0) return RegionIds[Reg[I(tx + dx, ty + dy)]];
        return "willow";
    }

    void PaintStair(Canvas g, Stair s)
    {
        var (hi, mid, lo, dark) = CliffPal(s.Region);
        int x0 = s.X * TS + 1, y0 = s.Y * TS - 4, w = 30, h = FaceH + 6;
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                Color c;
                if (x < 3 || x >= w - 3) c = x is 0 || x == w - 1 ? dark : y % 8 == 0 ? lo : Pal.Mix(mid, hi, x == 1 || x == w - 2 ? 0.7f : 0.2f);
                else
                {
                    int st = y % 5;
                    c = st < 3 ? Pal.Mix(hi, Color.White, 0.22f - st * 0.05f) : st == 3 ? mid : lo;
                    if (st < 3 && Util.Hash01(x0 + x, y0 + y, 71) < 0.08f) c = mid;
                    c = Pal.Shade(c, 1.03f - 0.14f * y / h);
                }
                g.Set(x0 + x, y0 + y, c);
            }
        // a soft shadow where the last step meets the ground
        for (int x = 1; x < w - 1; x++) for (int k = 0; k < 2; k++) g.Set(x0 + x, y0 + h + k, Pal.Shade(g.Get(x0 + x, y0 + h + k), 0.75f + k * 0.12f));
    }

    void PaintMouth(Canvas g, string cave, int tx, int ty)
    {
        int cx = tx * TS + 8, by = ty * TS + FaceH;      // centre, and the ground line
        var (hi, mid, _, dark) = CliffPal(NearReg(tx, ty));
        for (int y = -23; y <= 1; y++)
            for (int x = -13; x <= 13; x++)
            {
                float dx = x / 9.5f, dy = y < -10 ? (y + 10) / 11f : 0, d = MathF.Sqrt(dx * dx + dy * dy);
                if (d < 1) g.Set(cx + x, by + y, d < 0.82f ? Pal.Mix(Pal.Hex("0a0810"), Pal.Hex("241a28"), Math.Clamp((y + 4) / 6f, 0, 1)) : Pal.Hex("1a1420"));
                else if (d < 1.34f) g.Set(cx + x, by + y, d > 1.26f ? dark : (x + y * 2 + 60) % 7 == 0 ? mid : Pal.Mix(hi, Color.White, 0.1f));
            }
    }
}

using System.Collections.Concurrent;
using System.Numerics;
using Raylib_cs;

namespace Driftwood;

/// <summary>
/// The painted ground. It's far too big for one picture, so it is painted in squares, on other threads, shortly
/// before they come into view. Squares that haven't been looked at for a while are thrown away again.
/// </summary>
public sealed partial class World
{
    public const int Ck = 256;                          // a square, in pixels
    const int CkT = Ck / TS, Keep = 90;

    sealed class Square_
    {
        public int X, Y;
        public Canvas Ground, Field;
        public Texture2D GroundTex, FieldTex;
        public bool Painted, Up;
        public long Seen;
        public Task Job;
    }
    readonly Dictionary<int, Square_> squares = new();
    long look;
    static readonly int SqW = (W * TS + Ck - 1) / Ck, SqH = (H * TS + Ck - 1) / Ck;

    Square_ SquareAt(int x, int y, bool now)
    {
        if (x < 0 || y < 0 || x >= SqW || y >= SqH) return null;
        int k = y * 4096 + x;
        if (!squares.TryGetValue(k, out var s)) squares[k] = s = new() { X = x, Y = y };
        s.Seen = look;
        if (!s.Painted && s.Job == null) { if (now) Paint(s); else s.Job = Task.Run(() => Paint(s)); }
        if (now && !s.Painted) s.Job?.Wait();
        if (now && !s.Up)
        {
            s.GroundTex = s.Ground.ToTexture(); s.FieldTex = s.Field.ToTexture();
            Raylib.SetTextureFilter(s.FieldTex, TextureFilter.Bilinear);
            s.Ground = s.Field = null; s.Up = true;
        }
        return s;
    }

    void Paint(Square_ s)
    {
        s.Ground = PaintGround(s.X, s.Y);
        var f = new Canvas(Ck / 2 + 2, Ck / 2 + 2);
        for (int y = 0; y < f.H; y++)
            for (int x = 0; x < f.W; x++)
            {
                float px = s.X * Ck + (x - 1) * 2 + 1, py = s.Y * Ck + (y - 1) * 2 + 1, v = Math.Clamp(Field(px, py), 0, 1);
                f.P[y * f.W + x] = new Color((int)(v * 255), PlankAtPx(px, py) || (v < 0.6f && LevelAtPx(px, py) == OnFace) ? 255 : 0, 0, 255);
            }
        s.Field = f; s.Painted = true;
    }

    /// <summary>Gets everything around a view ready. Call once per frame, before drawing.</summary>
    public void LookAt(int cx, int cy, int vw, int vh, float vx = 0, float vy = 0)
    {
        look++;
        int x0 = FloorDiv(cx), y0 = FloorDiv(cy), x1 = FloorDiv(cx + vw), y1 = FloorDiv(cy + vh);
        // anything missing right here is painted at once, on all cores
        var missing = new List<Square_>();
        for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++) if (SquareAt(x, y, false) is { Painted: false } s) missing.Add(s);
        foreach (var s in missing) s.Job.Wait();
        for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++) SquareAt(x, y, true);
        int ax = vx > 20 ? 2 : 1, bx = vx < -20 ? 2 : 1, ay = vy > 20 ? 2 : 1, by = vy < -20 ? 2 : 1;
        int uploads = 0;
        for (int y = y0 - by; y <= y1 + ay; y++)
            for (int x = x0 - bx; x <= x1 + ax; x++)
                if (SquareAt(x, y, false) is { Painted: true, Up: false } && uploads++ < 1) SquareAt(x, y, true);
        if (squares.Count <= Keep) return;
        foreach (var (k, s) in squares.Where(q => q.Value.Seen < look - 120 && (q.Value.Up || q.Value.Painted)).OrderBy(q => q.Value.Seen).Take(squares.Count - Keep).ToList())
        {
            if (s.Up) { Raylib.UnloadTexture(s.GroundTex); Raylib.UnloadTexture(s.FieldTex); }
            squares.Remove(k);
        }
    }

    static int FloorDiv(int v) => (int)MathF.Floor(v / (float)Ck);

    /// <summary>Draws a piece of the painted world at (dx, dy). field: the coastline data instead of the picture.</summary>
    public void DrawGround(int wx, int wy, int w, int h, int dx = 0, int dy = 0, bool field = false)
    {
        for (int y = FloorDiv(wy); y <= FloorDiv(wy + h - 1); y++)
            for (int x = FloorDiv(wx); x <= FloorDiv(wx + w - 1); x++)
            {
                if (SquareAt(x, y, true) is not Square_ s) continue;
                int a = Math.Max(wx, x * Ck), b = Math.Max(wy, y * Ck), c = Math.Min(wx + w, (x + 1) * Ck), d = Math.Min(wy + h, (y + 1) * Ck);
                var dst = new Rectangle(dx + a - wx, dy + b - wy, c - a, d - b); float u = a - x * Ck, v = b - y * Ck;
                if (field) Raylib.DrawTexturePro(s.FieldTex, new Rectangle(1 + u / 2, 1 + v / 2, (c - a) / 2f, (d - b) / 2f), dst, Vector2.Zero, 0, Color.White);
                else Raylib.DrawTexturePro(s.GroundTex, new Rectangle(u, v, c - a, d - b), dst, Vector2.Zero, 0, Color.White);
            }
    }

    /// <summary>One flat picture of part of the world, for tests and the map.</summary>
    public Canvas Picture(int tx0, int ty0, int tw, int th)
    {
        var o = new Canvas(tw * TS, th * TS) { OX = tx0 * TS, OY = ty0 * TS };
        var list = new List<(int, int)>();
        for (int y = ty0 / CkT; y <= (ty0 + th - 1) / CkT; y++) for (int x = tx0 / CkT; x <= (tx0 + tw - 1) / CkT; x++) list.Add((x, y));
        Parallel.ForEach(list, q => { var g = PaintGround(q.Item1, q.Item2); for (int y = 0; y < Ck; y++) for (int x = 0; x < Ck; x++) o.Set(g.OX + x, g.OY + y, g.P[y * Ck + x]); });
        o.OX = o.OY = 0;
        return o;
    }

    // ------------------------------------------------------------------ painting one square
    static int Vary(int tx, int ty) => (int)(Util.Hash01(tx, ty, 99) * 3.999f);

    static readonly Dictionary<string, (string a, string b, string c, string rim)> PathCols = new()
    {
        ["willow"] = ("dcbd90", "cda97c", "ead3aa", "a98658"), ["marsh"] = ("a08a5c", "8e784c", "b49e70", "5e6238"), ["coral"] = ("f2dcae", "e2c792", "fbecc8", "c9a978"),
        ["lantern"] = ("e2cdb8", "d0b6a0", "f0e0d0", "a98f88"), ["frost"] = ("cad6e6", "b8c6da", "dde7f2", "98aac6"), ["hollow"] = ("8f86a2", "7d7492", "a59cb6", "504a68"),
        ["ember"] = ("8d7078", "7b5f68", "a1858a", "40323a"), ["starfall"] = ("c9b8e2", "b7a4d4", "ddd0f0", "9280b4"), ["thalassa"] = ("ece6da", "dcd4c6", "f8f4ec", "a8b0a0"),
    };

    Color ShoreCol(byte lt) => lt == Tl.Rock ? Pal.Hex("3a2a30") : Pal.Shade(Art.Tiles[Tl.Name(lt)][0].Get(8, 8), 0.84f);

    Canvas PaintGround(int cx, int cy)
    {
        int X0 = cx * CkT, Y0 = cy * CkT, X1 = Math.Min(W, X0 + CkT), Y1 = Math.Min(H, Y0 + CkT);
        var g = new Canvas(Ck, Ck) { OX = cx * Ck, OY = cy * Ck };
        // 1) water everywhere (also under rounded land corners)
        for (int ty = Y0; ty < Y1; ty++)
            for (int tx = X0; tx < X1; tx++)
            {
                byte t = T[I(tx, ty)], wt = Tl.Water(t) ? t : Tl.Ocean;
                if (!Tl.Water(t))
                {
                    foreach (var (dx, dy) in Near4) if (In(tx + dx, ty + dy) && Tl.Water(T[I(tx + dx, ty + dy)])) { wt = T[I(tx + dx, ty + dy)]; break; }
                    bool any = false;
                    for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++) if (In(tx + dx, ty + dy) && Tl.Water(T[I(tx + dx, ty + dy)])) any = true;
                    if (!any) continue;
                }
                for (int y = 0; y < TS; y++) for (int x = 0; x < TS; x++) { int px = tx * TS + x, py = ty * TS + y; g.P[g.At(px, py)] = WaterColor(wt, px, py, tx, ty); }
            }
        // 2) land, drawn from the smooth coastline field and blended terrain types (no blocky tiles)
        for (int ty = Y0; ty < Y1; ty++)
            for (int tx = X0; tx < X1; tx++)
            {
                byte t = T[I(tx, ty)];
                if (Tl.Plank(t)) continue;
                bool mixed = false, landNear = false, lavaNear = false;
                for (int dy = -1; dy <= 1; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        if (!In(tx + dx, ty + dy)) continue;
                        byte n = T[I(tx + dx, ty + dy)];
                        if (n != t) mixed = true;
                        if (!Tl.Water(n) && !Tl.Plank(n)) landNear = true;
                        if (n == Tl.Lava) lavaNear = true;
                    }
                int v = Vary(tx, ty);
                if (!Tl.Water(t) && !mixed)
                {
                    var full = Art.Tiles[Tl.Name(t)][v];
                    for (int y = 0; y < TS; y++) Array.Copy(full.P, y * 16, g.P, g.At(tx * TS, ty * TS + y), 16);
                }
                else if (!Tl.Water(t) || landNear)
                {
                    byte fallback = t;
                    if (Tl.Water(t)) foreach (var (dx, dy) in Near8) if (IsLand(tx + dx, ty + dy)) { fallback = T[I(tx + dx, ty + dy)]; break; }
                    for (int y = 0; y < TS; y++)
                        for (int x = 0; x < TS; x++)
                        {
                            int px = tx * TS + x, py = ty * TS + y, idx = g.At(px, py);
                            float f = Field(px + 0.5f, py + 0.5f);
                            if (f >= 0.5f)
                            {
                                byte lt = LandTypeAt(px + 0.5f, py + 0.5f, fallback);
                                var c = Art.Tiles[Tl.Name(lt)][v].P[y * 16 + x]; var sc = ShoreCol(lt);
                                if (f < 0.57f) c = sc; else if (f < 0.6f && !lavaNear) c = Pal.Mix(c, sc, 0.5f);
                                g.P[idx] = c;
                            }
                            else if (f > 0.43f && !lavaNear) g.P[idx] = Pal.Mix(g.P[idx], Color.White, 0.35f);
                        }
                }
                if (landNear && trailGrid.ContainsKey(I(tx, ty))) PaintTrail(g, tx, ty);
            }
        BakeCliffs(g, X0, Y0, X1, Y1);
        PaintPiers(g, X0 - 1, Y0 - 2, X1 + 1, Y1 + 1);
        for (int ty = Math.Max(0, Y0 - 1); ty < Math.Min(H, Y1 + 1); ty++) for (int tx = Math.Max(0, X0 - 1); tx < Math.Min(W, X1 + 1); tx++) Sprinkle(g, tx, ty);
        return g;
    }

    static readonly (int, int)[] Near4 = { (1, 0), (-1, 0), (0, 1), (0, -1) };
    static readonly (int, int)[] Near8 = { (0, -1), (0, 1), (-1, 0), (1, 0), (-1, -1), (1, -1), (-1, 1), (1, 1) };

    void PaintTrail(Canvas g, int tx, int ty)
    {
        var k = PathCols.TryGetValue(RegionIds[Near[I(tx, ty)]], out var pc) ? pc : PathCols["willow"];
        Color a = Pal.Hex(k.a), b = Pal.Hex(k.b), c = Pal.Hex(k.c), rim = Pal.Hex(k.rim);
        for (int y = 0; y < TS; y++)
            for (int x = 0; x < TS; x++)
            {
                int px = tx * TS + x, py = ty * TS + y;
                float d = TrailDist(px + 0.5f, py + 0.5f);
                if (d > 8) continue;
                d += (Noise(px * 0.075f + 9, py * 0.075f) - 0.5f) * 9 + (Noise(px * 0.28f, py * 0.28f + 60) - 0.5f) * 3.4f;
                if (d > 2.2f || Field(px + 0.5f, py + 0.5f) < 0.6f) continue;
                int i = g.At(px, py);
                float n = Util.Hash01(px, py, 23), stone = Util.Hash01(px / 3, py / 2, 24);
                if (d > 0) { g.P[i] = Pal.Mix(g.P[i], rim, d > 1.2f ? 0.28f : 0.6f); continue; }
                var q = stone < 0.035f ? rim : n < 0.10f ? b : n > 0.93f ? c : a;
                if (d > -2.4f && n < 0.45f) q = b;                       // worn edges
                if (d < -6) q = Pal.Mix(q, c, Math.Min(0.45f, (-6 - d) * 0.05f) * Noise(px * 0.06f, py * 0.06f + 12));   // the middle is trodden pale
                g.P[i] = q;
            }
    }

    void PaintPiers(Canvas g, int X0, int Y0, int X1, int Y1)
    {
        Color edgeDark = Pal.Hex("5a3a24"), edgeLight = Pal.Hex("8a5a34"), pile = Pal.Hex("4a3020"), pileHi = Pal.Hex("6b4430");
        bool WaterTile(int x, int y) => In(x, y) && Tl.Water(T[I(x, y)]);
        void Darken(int px, int py, float k)
        {
            if (!g.In(px, py) || !WaterTile(px / TS, py / TS) || LandAtPx(px + 0.5f, py + 0.5f)) return;
            g.Set(px, py, Pal.Mix(g.Get(px, py), Pal.Hex("0a1830"), k));
        }
        for (int ty = Math.Max(0, Y0); ty < Math.Min(H, Y1); ty++)
            for (int tx = Math.Max(0, X0); tx < Math.Min(W, X1); tx++)
            {
                byte t = T[I(tx, ty)];
                if (!Tl.Plank(t)) continue;
                int X = tx * TS, Y = ty * TS;
                g.Blit(Art.Tiles[Tl.Name(t)][Vary(tx, ty)], X, Y, false);
                bool wN = WaterTile(tx, ty - 1), wS = WaterTile(tx, ty + 1), wW = WaterTile(tx - 1, ty), wE = WaterTile(tx + 1, ty);
                for (int k = 0; k < TS; k++)
                {
                    if (wN) { g.Set(X + k, Y, edgeDark); g.Set(X + k, Y + 1, edgeLight); }
                    if (wS) { g.Set(X + k, Y + 15, edgeDark); g.Set(X + k, Y + 14, edgeLight); }
                    if (wW) { g.Set(X, Y + k, edgeDark); g.Set(X + 1, Y + k, edgeLight); }
                    if (wE) { g.Set(X + 15, Y + k, edgeDark); g.Set(X + 14, Y + k, edgeLight); }
                }
                if (wS) for (int k = 1; k <= 6; k++) for (int x = 0; x < TS; x++) Darken(X + x + 1, Y + 15 + k, 0.42f - k * 0.06f);
                if (wE) for (int k = 1; k <= 2; k++) for (int y = 2; y < TS; y++) Darken(X + 15 + k, Y + y, 0.3f - k * 0.1f);
                if (wS)
                    foreach (int ox in new[] { 2, 11 })
                    {
                        if ((tx + ox) % 2 == 1 && ox == 11) continue;
                        g.Rect(X + ox, Y + 16, 3, 4, pile); g.Rect(X + ox, Y + 16, 1, 4, pileHi);
                        for (int x = -1; x <= 3; x++) Darken(X + ox + x, Y + 20, 0.25f);
                    }
                if ((wW || wE) && ty % 2 == 0)
                {
                    if (wW) { g.Rect(X - 1, Y + 5, 3, 3, pile); g.Set(X, Y + 5, pileHi); }
                    if (wE) { g.Rect(X + 14, Y + 5, 3, 3, pile); g.Set(X + 15, Y + 5, pileHi); }
                }
                if (wS && wW) g.Rect(X, Y + 13, 3, 3, pile);
                if (wS && wE) g.Rect(X + 13, Y + 13, 3, 3, pile);
                if (wN && wW) g.Rect(X, Y, 3, 3, pile);
                if (wN && wE) g.Rect(X + 13, Y, 3, 3, pile);
            }
    }

    static readonly string[] Petals = { "ff8fb0", "fff27a", "ffffff", "b49cff", "ff9a5a" };

    /// <summary>Small things painted on the ground. The dice are thrown per tile, so every square agrees about them.</summary>
    void Sprinkle(Canvas g, int tx, int ty)
    {
        byte t = T[I(tx, ty)];
        if (t == Tl.Ocean && Depth[I(tx, ty)] > 5 || t == Tl.Void || Tl.Plank(t) || cliffNear[I(tx, ty)]) return;
        float r = Util.Hash01(tx, ty, 101);
        if (r > 0.55f) return;
        for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++)
            if (In(tx + dx, ty + dy) && Tl.Water(T[I(tx + dx, ty + dy)]) != Tl.Water(t) && t != Tl.Ocean && t != Tl.Mud && t != Tl.Moss) return;
        if (trailGrid.ContainsKey(I(tx, ty)) && TrailDist(tx * TS + 8, ty * TS + 8) < 10) return;
        int X = tx * TS, Y = ty * TS, n = 0;
        float Roll() => Util.Hash01(tx * 31 + ++n, ty, 102);
        int At(int a, int b) => a + (int)(Roll() * (b - a));
        if (t is Tl.Grass or Tl.Tropic or Tl.SeaGrass && r < 0.14 && !Reserved.Contains(I(tx, ty)))
        {
            var c = Pal.Hex(Petals[At(0, 5)]); int fx = X + At(2, 13), fy = Y + At(2, 13);
            g.Set(fx, fy - 1, c); g.Set(fx - 1, fy, c); g.Set(fx + 1, fy, c); g.Set(fx, fy + 1, c); g.Set(fx, fy, Pal.Hex("ffd050"));
        }
        else if (t == Tl.Blossom)
            for (int i = 0; i < 4; i++) { int fx = X + At(0, 16), fy = Y + At(0, 16); g.Set(fx, fy, Pal.Hex(i % 2 == 0 ? "ffc0d8" : "ffe4ee")); if (i == 0) g.Set(fx + 1, fy, Pal.Hex("ffa8c8")); }
        else if (t == Tl.Grass && r < 0.28)
        {
            int fx = X + At(2, 12), fy = Y + At(4, 13);
            for (int i = 0; i < 3; i++) { g.Set(fx + i * 2, fy - i % 2, Pal.Hex("5f9448")); g.Set(fx + i * 2, fy - 1 - i % 2, Pal.Hex("6fa356")); }
        }
        else if (t == Tl.SpringW && r < 0.22)
        {
            int lx = X + At(2, 9), ly = Y + At(2, 10);
            g.Ellipse(lx + 3.5f, ly + 2.5f, 3.5f, 2.5f, Pal.Hex("5ab884")); g.Ellipse(lx + 3, ly + 2, 1.6f, 1.2f, Pal.Hex("86d8a4"));
            if (Roll() < 0.6f) { foreach (var (ox, oy) in new[] { (0, 0), (2, 0), (4, 0), (1, -1), (3, -1), (2, -2), (1, 1), (3, 1) }) g.Set(lx + 1 + ox, ly + 1 + oy, Pal.Hex(oy < 0 ? "ffd8ec" : "ff9ac8")); g.Set(lx + 3, ly + 1, Pal.Hex("fff08a")); }
        }
        else if (t == Tl.Pond && r < 0.2)
        {
            int lx = X + At(2, 9), ly = Y + At(2, 10);
            g.Ellipse(lx + 3.5f, ly + 2.5f, 3.5f, 2.5f, Pal.Hex("5aa04a")); g.Set(lx + 3, ly + 2, Pal.Hex("5fb3a6")); g.Set(lx + 4, ly + 2, Pal.Hex("5fb3a6"));
            if (Roll() < 0.35f) { g.Set(lx + 2, ly + 1, Pal.Hex("ffb0d0")); g.Set(lx + 1, ly + 1, Pal.Hex("ff8ab8")); }
        }
        else if (t == Tl.MarshW && r < 0.12) g.Ellipse(X + At(2, 10) + 2.5f, Y + At(2, 11) + 2, 2.5f, 1.8f, Pal.Hex("6a9a4a"));
        else if (t == Tl.Rock && r < 0.06) { int fx = X + At(2, 12), fy = Y + At(2, 12); g.Line(fx, fy, fx + 3, fy + 1, Pal.Hex("c0502a")); }
        else if (t == Tl.Snow && r < 0.1) g.Set(X + At(0, 16), Y + At(0, 16), Pal.Hex("b8d0e8"));
        else if (t == Tl.Sand && r < 0.04) { int fx = X + At(3, 12), fy = Y + At(3, 12); g.Set(fx, fy, Pal.Hex("ffb0a0")); g.Set(fx + 1, fy, Pal.Hex("ffd0c0")); }
        else if (t == Tl.Ocean && RegionIds[Near[I(tx, ty)]] == "coral" && r < 0.08)
        {
            int fx = X + At(2, 10), fy = Y + At(2, 10); var col = Pal.Hex(Roll() < 0.5f ? "ff7aa0" : "ffb060");
            g.Line(fx, fy + 4, fx, fy, col); g.Line(fx, fy + 2, fx - 2, fy, col); g.Line(fx, fy + 1, fx + 2, fy - 1, col);
        }
    }
}

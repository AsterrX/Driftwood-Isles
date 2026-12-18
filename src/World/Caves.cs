using System.Numerics;
using Raylib_cs;

namespace Driftwood;

/// <summary>The caves under the islands. They live in extra rows below the sea and are reached through cave mouths.</summary>
public sealed partial class World
{
    public const int SeaH = 420;        // rows of the overworld; caves come after

    public sealed class CaveDef
    {
        public string Id;
        public int X0, X1;              // columns it owns
        public byte Floor, Pool;
        public Vector2 Entry;           // where you arrive
        public int DoorX, DoorY;
    }

    public static readonly List<CaveDef> Caves = new()
    {
        new() { Id = "cave_willow", X0 = 6, X1 = 88, Floor = Tl.CaveFloor, Pool = Tl.CaveW },
        new() { Id = "cave_frost", X0 = 98, X1 = 180, Floor = Tl.CaveIce, Pool = Tl.CrystalW },
        new() { Id = "cave_ember", X0 = 190, X1 = 272, Floor = Tl.CaveAsh, Pool = Tl.Lava },
    };

    public static bool InCaves(float py) => py >= SeaH * TS;
    public CaveDef CaveAt(float px, float py) => InCaves(py) ? Caves.FirstOrDefault(c => px / TS >= c.X0 - 4 && px / TS <= c.X1 + 4) : null;

    /// <summary>Where on the islands a spot in a cave is (its entrance), for the map and the boat.</summary>
    public Vector2 Surface(float px, float py)
    {
        var c = CaveAt(px, py);
        if (c == null) return new Vector2(px, py);
        var p = Portals.FirstOrDefault(q => q.Cave == c.Id && !q.In);
        return p?.To ?? new Vector2(px, py);
    }

    void Dig(CaveDef c, float cx, float cy, float rx, float ry, byte tile, int seed, float amp = 0.16f)
    {
        var r = new Random(seed);
        float p0 = (float)r.NextDouble() * 6.28f, p1 = (float)r.NextDouble() * 6.28f;
        byte reg = (byte)RegionIndex(c.Id);
        for (int y = SeaH + 3; y < H - 2; y++)
            for (int x = c.X0; x < c.X1; x++)
            {
                float dx = (x + 0.5f - cx) / rx, dy = (y + 0.5f - cy) / ry, a = MathF.Atan2(dy, dx);
                if (MathF.Sqrt(dx * dx + dy * dy) > 1 + amp * (0.6f * MathF.Sin(3 * a + p0) + 0.4f * MathF.Sin(5 * a + p1))) continue;
                if (Tl.Water(tile) && (T[I(x, y)] != c.Floor || !Flat(x, y))) continue;
                T[I(x, y)] = tile; Hgt[I(x, y)] = 0; Reg[I(x, y)] = reg;
            }
    }

    void Tunnel(CaveDef c, float x0, float y0, float x1, float y1, float r = 2.2f)
    {
        int n = (int)(MathF.Abs(x1 - x0) + MathF.Abs(y1 - y0)) + 1;
        for (int k = 0; k <= n; k++)
        {
            float t = k / (float)n;
            Dig(c, x0 + (x1 - x0) * t, y0 + (y1 - y0) * t + MathF.Sin(t * 5) * 1.2f, r, r + 0.5f, c.Floor, k, 0.05f);
        }
    }

    void GenCaves()
    {
        for (int y = SeaH; y < H; y++) for (int x = 0; x < W; x++) { T[I(x, y)] = Tl.Void; Hgt[I(x, y)] = 1; Reg[I(x, y)] = 0; }
        foreach (var c in Caves)
        {
            float mx = (c.X0 + c.X1) / 2f;
            // entrance hall, a wide main chamber with a pool, and two side rooms
            Dig(c, mx, SeaH + 41, 5.5f, 3.6f, c.Floor, 3);
            Tunnel(c, mx, SeaH + 40, mx, SeaH + 28, 2.6f);
            Dig(c, mx, SeaH + 22, 15, 8.5f, c.Floor, 5);
            Tunnel(c, mx - 12, SeaH + 22, mx - 25, SeaH + 18);
            Dig(c, mx - 27, SeaH + 17, 8, 6.5f, c.Floor, 7);
            Tunnel(c, mx + 12, SeaH + 24, mx + 24, SeaH + 29);
            Dig(c, mx + 26, SeaH + 29, 8.5f, 6.5f, c.Floor, 9);
            Tunnel(c, mx + 26, SeaH + 24, mx + 27, SeaH + 13, 2.1f);
            Dig(c, mx + 27, SeaH + 11, 6, 4.8f, c.Floor, 11);
            // the way out: a straight passage south
            int dx = (int)mx;
            for (int y = SeaH + 42; y <= SeaH + 48; y++) for (int x = dx - 1; x <= dx + 1; x++) { T[I(x, y)] = c.Floor; Hgt[I(x, y)] = 0; Reg[I(x, y)] = (byte)RegionIndex(c.Id); Reserved.Add(I(x, y)); }
            c.DoorX = dx; c.DoorY = SeaH + 48;
            c.Entry = new Vector2(dx * TS + 8, (SeaH + 46) * TS + 4);
        }
        SmoothHills();
        foreach (var c in Caves)
        {
            float mx = (c.X0 + c.X1) / 2f;
            Dig(c, mx - 1, SeaH + 22.5f, 7.5f, 3.6f, c.Pool, 21, 0.2f);
            Dig(c, mx - 28, SeaH + 18, 3.4f, 2.2f, c.Pool, 22, 0.2f);
            if (c.Pool != Tl.Lava) Dig(c, mx + 27, SeaH + 30.5f, 3.8f, 2.2f, c.Pool, 23, 0.2f);
        }
        // doors between the two worlds
        foreach (var (cave, x, y) in mouths)
        {
            var c = Caves.First(k => k.Id == cave);
            float cx = x * TS + 8, by = y * TS + FaceH;
            Passes.Add(new Rectangle(cx - 8, by - 16, 16, 22));
            Portals.Add(new Portal { Cave = cave, In = true, Area = new Rectangle(cx - 9, by - 16, 18, 13), To = c.Entry, Face = Dir.Up });
            Portals.Add(new Portal { Cave = cave, In = false, Area = new Rectangle(c.DoorX * TS - 18, (c.DoorY - 1) * TS + 8, 52, 30), To = new Vector2(cx, by + 7), Face = Dir.Down });
        }
        foreach (var s in Stairs) Passes.Add(new Rectangle(s.X * TS + 3, s.Y * TS - 8, 26, FaceH + 16));
    }

    void FurnishCaves()
    {
        var r = new Random(505);
        foreach (var c in Caves)
        {
            var lit = c.Id switch { "cave_willow" => new Color(90, 220, 190, 255), "cave_frost" => new Color(130, 190, 255, 255), _ => new Color(255, 130, 60, 255) };
            string glow = c.Id switch { "cave_willow" => "shroom", "cave_frost" => "crystal_blue", _ => "crystal_red" };
            var free = new List<(int x, int y)>();
            for (int y = SeaH + 2; y < H - 2; y++) for (int x = c.X0; x < c.X1; x++) if (T[I(x, y)] == c.Floor && Flat(x, y) && !Reserved.Contains(I(x, y))) free.Add((x, y));
            bool Hug(int x, int y) { for (int dy = -3; dy <= 2; dy++) for (int dx = -2; dx <= 2; dx++) if (At(x + dx, y + dy) == Tl.Void) return true; return false; }
            bool Pooled(int x, int y) { for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++) if (Tl.Water(At(x + dx, y + dy))) return true; return false; }
            // never put anything solid in a narrow passage
            bool Tight(int x, int y)
            {
                int Run(int dx, int dy) { int n = 1; for (int s = -1; s <= 1; s += 2) for (int k = 1; k < 6 && Walkable(x + dx * k * s, y + dy * k * s) && CanStep(x + dx * (k - 1) * s, y + dy * (k - 1) * s, x + dx * k * s, y + dy * k * s); k++) n++; return n; }
                return Run(1, 0) < 4 || Run(0, 1) < 4 || Run(1, 1) < 4 || Run(1, -1) < 4;
            }
            var used = new List<Vector2>();
            bool Room(Vector2 p, float d) => used.All(u => Vector2.DistanceSquared(u, p) > d * d);
            // treasure in the far rooms
            float mx = (c.X0 + c.X1) / 2f;
            var (chx, chy) = free.MinBy(f => Vector2.Distance(new Vector2(f.x, f.y), new Vector2(mx + 27, SeaH + 11)));
            AddSmall("chest", chx * TS + 8, chy * TS + 12, 14, 6, "chest", "chest", "Open chest", c.Id + "_chest", 8);
            used.Add(new Vector2(chx * TS + 8, chy * TS + 12));
            foreach (var (gx, gy, n) in new[] { (mx - 30, SeaH + 14f, 1), (mx + 9, SeaH + 17f, 2), (mx + 30, SeaH + 27f, 3), (mx - 11, SeaH + 27f, 4) })
            {
                var (fx, fy) = free.Where(f => !Pooled(f.x, f.y) && Room(new Vector2(f.x * TS + 8, f.y * TS + 12), 30)).MinBy(f => Vector2.Distance(new Vector2(f.x, f.y), new Vector2(gx, gy)));
                var geo = AddSmall("geode", fx * TS + 8, fy * TS + 13, 12, 6, "geode", "geode", "Crack it open", c.Id + "#" + n, 7);
                geo.LightList.Add(new LightSpec { Dx = 8, Dy = 7, R = 20, C = lit });
                used.Add(new Vector2(fx * TS + 8, fy * TS + 13));
            }
            foreach (var (x, y) in free.OrderBy(_ => r.Next()).ToList())
            {
                var p = new Vector2(x * TS + 8 + r.Next(-4, 5), y * TS + 11 + r.Next(-3, 4));
                bool hug = Hug(x, y) && !Tight(x, y), wet = Pooled(x, y);
                double roll = r.NextDouble();
                if (hug && roll < 0.30 && Room(p, 34))
                {
                    var q = AddSmall(glow + (r.Next(2) == 0 ? "" : "2"), p.X, p.Y, 8, 4, "glow", shadow: 5);
                    q.LightList.Add(new LightSpec { Dx = q.Width / 2, Dy = q.Height / 2, R = 46, C = lit });
                    used.Add(p);
                }
                else if (hug && roll < 0.62 && Room(p, 24)) { AddSmall(c.Id == "cave_frost" ? "spike_ice" : c.Id == "cave_ember" ? "spike_ash" : "spike", p.X, p.Y, 8, 4, "deco", shadow: 5); used.Add(p); }
                else if (!wet && roll is > 0.94 && Room(p, 26)) { AddSmall("pebbles_" + (c.Id == "cave_frost" ? "snow" : "dark"), p.X, p.Y, 0, 0, "deco"); used.Add(p); }
            }
        }
    }
}

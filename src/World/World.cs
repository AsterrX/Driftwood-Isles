using System.Numerics;
using Raylib_cs;

namespace Driftwood;

public static class Tl
{
    public const byte Ocean = 0, Pond = 1, FrostW = 2, MarshW = 3, Lava = 4, StarPool = 5, CaveW = 6, CrystalW = 7, SpringW = 8, GhostW = 9, RuinW = 31;
    public const byte Sand = 10, Grass = 11, WhiteSand = 12, StarSand = 13, Snow = 14, Ice = 15, Rock = 16, Mud = 17,
        Path = 18, PlankH = 19, PlankV = 20, Moss = 21, CaveFloor = 22, CaveIce = 23, CaveAsh = 24, Blossom = 25, Gloom = 26, Marble = 27, SeaGrass = 28, Tropic = 29, Void = 30;
    public static bool Water(byte t) => t < 10 || t == RuinW;
    public static bool Plank(byte t) => t == PlankH || t == PlankV;
    public static string Name(byte t) => t switch
    {
        Sand => "sand", Grass => "grass", WhiteSand => "whitesand", StarSand => "starsand", Snow => "snow", Ice => "ice",
        Rock => "rock", Mud => "mud", Path => "path", PlankH => "plank_h", PlankV => "plank_v", Moss => "moss",
        CaveFloor or Void => "cave", CaveIce => "caveice", CaveAsh => "caveash", Blossom => "blossom", Gloom => "gloom", Marble => "marble", SeaGrass => "seagrass", Tropic => "tropic", _ => "grass",
    };
}

public sealed class Dock
{
    public string Region;
    public Vector2 Moor;       // where the boat waits
    public bool MoorVertical;
    public Vector2 PostPos;   // the "call boat" post
    public Vector2 NpcPos, BarrelPos;
}

public sealed class IslandDef
{
    public string Id, Name;
    public float Cx, Cy, Rx, Ry;
}

/// <summary>The archipelago: generation, baked ground texture, collisions and zones.</summary>
public sealed partial class World
{
    public const int W = 280, H = 262, TS = 16;
    public readonly byte[] T = new byte[W * H];
    public readonly byte[] Reg = new byte[W * H];
    public readonly float[] Depth = new float[W * H];
    public readonly byte[] Near = new byte[W * H];
    public readonly bool[] Landing = new bool[W * H];   // pier boards that sit on the beach
    public readonly HashSet<int> Reserved = new();
    public readonly List<Prop> Props = new();
    public readonly List<Npc> Npcs = new();
    public readonly List<Dock> Docks = new();
    readonly Dictionary<int, List<Rectangle>> solidGrid = new();
    public readonly List<(int x, int y)> HotspotSpots = new();
    public readonly List<Vector2> LavaLights = new();
    public readonly List<Ball> Balls = new();
    public Vector2 LighthouseTop;
    public Texture2D Ground, DepthTex, TypeTex, FieldTex;
    public Canvas MapCanvas;

    public static readonly string[] RegionIds = { "", "willow", "marsh", "coral", "frost", "ember", "starfall", "gnome", "duck", "cave_willow", "cave_frost", "cave_ember", "lantern", "hollow", "thalassa" };
    public static readonly Dictionary<string, string> RegionNames = new()
    {
        ["willow"] = "Willowmere", ["marsh"] = "Mossy Marsh", ["coral"] = "Coral Cay", ["frost"] = "Frostpine",
        ["ember"] = "Ember Rock", ["starfall"] = "Starfall Atoll", ["gnome"] = "Gnome Isle", ["duck"] = "Duck Islet",
        ["lantern"] = "Lantern Isle", ["hollow"] = "Hollow Reach", ["thalassa"] = "Old Thalassa",
        ["cave_willow"] = "Echo Cavern", ["cave_frost"] = "Crystal Grotto", ["cave_ember"] = "Magma Tunnels",
    };

    public static readonly List<IslandDef> Islands = new()
    {
        // centres after spreading the islands out (see Relocate)
        new() { Id = "willow", Name = "Willowmere", Cx = 97, Cy = 109, Rx = 17, Ry = 12 },
        new() { Id = "marsh", Name = "Mossy Marsh", Cx = 38, Cy = 167, Rx = 15, Ry = 10 },
        new() { Id = "coral", Name = "Coral Cay", Cx = 157, Cy = 176, Rx = 14, Ry = 9 },
        new() { Id = "frost", Name = "Frostpine", Cx = 175, Cy = 40, Rx = 18, Ry = 11 },
        new() { Id = "ember", Name = "Ember Rock", Cx = 241, Cy = 135, Rx = 15, Ry = 12 },
        new() { Id = "starfall", Name = "Starfall Atoll", Cx = 41, Cy = 40, Rx = 14, Ry = 10 },
        new() { Id = "lantern", Name = "Lantern Isle", Cx = 170, Cy = 106, Rx = 15, Ry = 12 },
        new() { Id = "hollow", Name = "Hollow Reach", Cx = 107, Cy = 42, Rx = 16, Ry = 12 },
        new() { Id = "thalassa", Name = "Old Thalassa", Cx = 24, Cy = 102, Rx = 14, Ry = 12 },
        new() { Id = "gnome", Name = "Gnome Isle", Cx = 266, Cy = 19, Rx = 3.6f, Ry = 2.6f },
        new() { Id = "duck", Name = "Duck Islet", Cx = 257, Cy = 195, Rx = 2.8f, Ry = 2.2f },
    };
    public static readonly (float cx, float cy, float rx, float ry) Trench = (253, 66, 16, 15);

    static int I(int x, int y) => y * W + x;
    public bool In(int x, int y) => x >= 0 && y >= 0 && x < W && y < H;
    public byte At(int x, int y) => In(x, y) ? T[I(x, y)] : Tl.Ocean;
    public string RegionAt(int x, int y) => In(x, y) ? RegionIds[Reg[I(x, y)]] : "";
    public bool IsLand(int x, int y) => In(x, y) && !Tl.Water(T[I(x, y)]) && !Tl.Plank(T[I(x, y)]);
    public bool Walkable(int x, int y) => In(x, y) && !Tl.Water(T[I(x, y)]) && T[I(x, y)] != Tl.Void;

    // ------------------------------------------------------------------ smooth coastlines
    static float Noise(float x, float y)
    {
        int x0 = (int)MathF.Floor(x), y0 = (int)MathF.Floor(y);
        float fx = x - x0, fy = y - y0;
        fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
        float a = Util.Hash01(x0, y0, 7), b = Util.Hash01(x0 + 1, y0, 7), c = Util.Hash01(x0, y0 + 1, 7), d = Util.Hash01(x0 + 1, y0 + 1, 7);
        return (a + (b - a) * fx) + ((c + (d - c) * fx) - (a + (b - a) * fx)) * fy;
    }

    /// <summary>Smooth land amount at a world pixel: &gt;= 0.5 is land. Docks count as water.</summary>
    public float Field(float px, float py)
    {
        float fx = px / TS - 0.5f, fy = py / TS - 0.5f;
        int x0 = (int)MathF.Floor(fx), y0 = (int)MathF.Floor(fy);
        float ax = fx - x0, ay = fy - y0;
        float L(int x, int y) => IsLand(x, y) || (In(x, y) && Landing[I(x, y)]) ? 1f : 0f;
        float v = (L(x0, y0) * (1 - ax) + L(x0 + 1, y0) * ax) * (1 - ay) + (L(x0, y0 + 1) * (1 - ax) + L(x0 + 1, y0 + 1) * ax) * ay;
        if (v > 0.02f && v < 0.98f) v += (Noise(px * 0.09f, py * 0.09f) - 0.5f) * 0.24f + (Noise(px * 0.23f, py * 0.23f) - 0.5f) * 0.08f;
        return v;
    }

    public bool PlankAtPx(float px, float py) => Tl.Plank(At((int)MathF.Floor(px / TS), (int)MathF.Floor(py / TS)));
    public bool LandAtPx(float px, float py) => Field(px, py) >= 0.5f;

    /// <summary>Index of the water tile that "owns" this water pixel (the tile itself, or a neighbour for smoothed corners).</summary>
    public int WaterTileAt(float px, float py)
    {
        int tx = (int)MathF.Floor(px / TS), ty = (int)MathF.Floor(py / TS);
        if (In(tx, ty) && Tl.Water(T[I(tx, ty)])) return I(tx, ty);
        int best = -1; float bd = 999;
        for (int dy = -1; dy <= 1; dy++)
            for (int dx = -1; dx <= 1; dx++)
            {
                int x = tx + dx, y = ty + dy;
                if (!In(x, y) || !Tl.Water(T[I(x, y)])) continue;
                float d = MathF.Abs((x + 0.5f) * TS - px) + MathF.Abs((y + 0.5f) * TS - py);
                if (d < bd) { bd = d; best = I(x, y); }
            }
        return best;
    }

    /// <summary>The water type at a pixel, or 255 if it's land or a dock.</summary>
    public byte WaterTypePx(float px, float py)
    {
        if (LandAtPx(px, py) || PlankAtPx(px, py) || LevelAtPx(px, py) == OnFace) return 255;
        int i = WaterTileAt(px, py);
        return i < 0 ? Tl.Ocean : T[i];
    }

    public bool SwimmablePx(float px, float py)
    {
        if (LandAtPx(px, py) || PlankAtPx(px, py)) return false;
        int i = WaterTileAt(px, py);
        if (i < 0) return false;
        return Swimmable(i % W, i / W);
    }

    /// <summary>Shallow, warm-ish water the player can swim in.</summary>
    public bool Swimmable(int x, int y)
    {
        if (!In(x, y)) return false;
        byte t = T[I(x, y)];
        if (t is Tl.Pond or Tl.MarshW or Tl.CaveW or Tl.SpringW or Tl.RuinW) return true;
        return t == Tl.Ocean && Depth[I(x, y)] <= 3 && !InTrench(x + 0.5f, y + 0.5f);
    }

    public World()
    {
        GenLand();
        GenDetails();
        GenHills();
        Place();
        Relocate();
        GenNewIsles();
        GenCaves();
        MarkCliffs();
        FurnishCaves();
        DressIsles();
        PlaceBallFields();
        PlaceNature();
        ComputeDepth();
        foreach (var p in Props) AddSolid(p.Solid);
        foreach (var r in extraSolids) AddSolid(r);
        FileProps();
        FindHotspots();
        PlaceCritters();
    }

    // ------------------------------------------------------------------ spreading the islands
    // The islands are designed on a compact layout, then each one (with everything on it)
    // is moved further apart so the sea between them feels big.
    static readonly (string id, float ox, float oy, int dx, int dy, float r)[] Moves =
    {
        ("willow", 70, 78, 27, 31, 17), ("marsh", 30, 118, 8, 49, 15), ("coral", 112, 124, 45, 52, 14), ("frost", 124, 30, 51, 10, 18),
        ("ember", 170, 96, 71, 39, 15), ("starfall", 32, 30, 9, 10, 14), ("gnome", 187, 16, 79, 3, 4), ("duck", 100, 64, 157, 131, 3),
    };

    public static (int dx, int dy) MoveFor(float tx, float ty)
    {
        float best = float.MaxValue; (int, int) m = (0, 0);
        foreach (var mv in Moves)
        {
            float d = MathF.Sqrt((tx - mv.ox) * (tx - mv.ox) + (ty - mv.oy) * (ty - mv.oy)) / mv.r;   // relative to island size
            if (d < best) { best = d; m = (mv.dx, mv.dy); }
        }
        return m;
    }

    void Relocate()
    {
        var t2 = new byte[W * H];
        var r2 = new byte[W * H];
        var l2 = new bool[W * H];
        var h2 = new byte[W * H];
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                int i = I(x, y);
                if (T[i] == Tl.Ocean) continue;
                var (dx, dy) = MoveFor(x, y);
                int nx = x + dx, ny = y + dy;
                if (!In(nx, ny)) continue;
                t2[I(nx, ny)] = T[i];
                r2[I(nx, ny)] = Reg[i];
                l2[I(nx, ny)] = Landing[i];
                h2[I(nx, ny)] = Hgt[i];
            }
        Array.Copy(t2, T, T.Length);
        Array.Copy(r2, Reg, Reg.Length);
        Array.Copy(l2, Landing, Landing.Length);
        Array.Copy(h2, Hgt, Hgt.Length);
        foreach (var s in Stairs) { var (dx, dy) = MoveFor(s.X, s.Y); s.X += dx; s.Y += dy; }
        for (int i = 0; i < mouths.Count; i++) { var (c, x, y) = mouths[i]; var (dx, dy) = MoveFor(x, y); mouths[i] = (c, x + dx, y + dy); }
        var res = Reserved.Select(i => { var (dx, dy) = MoveFor(i % W, i / W); return I(Math.Clamp(i % W + dx, 0, W - 1), Math.Clamp(i / W + dy, 0, H - 1)); }).ToList();
        Reserved.Clear(); foreach (var i in res) Reserved.Add(i);
        Vector2 Shift(Vector2 p) { var (dx, dy) = MoveFor(p.X / TS, p.Y / TS); return p + new Vector2(dx * TS, dy * TS); }
        foreach (var p in Props)
        {
            var (dx, dy) = MoveFor(p.X / TS, p.Y / TS);
            float ox = dx * TS, oy = dy * TS;
            p.X += ox; p.Y += oy; p.DrawX += ox; p.DrawY += oy; p.Sort += oy;
            p.InteractPos += new Vector2(ox, oy);
            if (p.Solid.HasValue) { var s = p.Solid.Value; p.Solid = new Rectangle(s.X + ox, s.Y + oy, s.Width, s.Height); }
        }
        foreach (var n in Npcs)
        {
            var (dx, dy) = MoveFor(n.X / TS, n.Y / TS);
            n.X += dx * TS; n.Y += dy * TS; n.HomeX = n.X; n.HomeY = n.Y;
        }
        foreach (var d in Docks)
        {
            var mv = Moves.First(m => m.id == d.Region);
            var o = new Vector2(mv.dx * TS, mv.dy * TS);
            d.Moor += o; d.PostPos += o; d.NpcPos += o; d.BarrelPos += o;
        }
        for (int i = 0; i < LavaLights.Count; i++) LavaLights[i] = Shift(LavaLights[i]);
        LighthouseTop = Shift(LighthouseTop);
        for (int i = 0; i < Falls.Count; i++) Falls[i] = (Shift(Falls[i].top), Falls[i].w, Falls[i].kind);
    }

    // ------------------------------------------------------------------ generation
    void Blob(float cx, float cy, float rx, float ry, byte tile, int region = 0, float amp = 0.12f, byte[] only = null, int seed = 0)
    {
        var r = new Random(seed);
        float p0 = (float)r.NextDouble() * 6.28f, p1 = (float)r.NextDouble() * 6.28f, p2 = (float)r.NextDouble() * 6.28f;
        for (int y = Math.Max(0, (int)(cy - ry * 1.3f) - 1); y < Math.Min(H, (int)(cy + ry * 1.3f) + 2); y++)
            for (int x = Math.Max(0, (int)(cx - rx * 1.3f) - 1); x < Math.Min(W, (int)(cx + rx * 1.3f) + 2); x++)
            {
                float dx = (x + 0.5f - cx) / rx, dy = (y + 0.5f - cy) / ry;
                float a = MathF.Atan2(dy, dx), d = MathF.Sqrt(dx * dx + dy * dy);
                float lim = 1 + amp * (0.5f * MathF.Sin(3 * a + p0) + 0.3f * MathF.Sin(5 * a + p1) + 0.2f * MathF.Sin(8 * a + p2));
                if (d <= lim && (only == null || only.Contains(T[I(x, y)])))
                {
                    T[I(x, y)] = tile;
                    if (region > 0) Reg[I(x, y)] = (byte)region;
                }
            }
    }

    void Fill(int x0, int y0, int x1, int y1, byte tile, byte[] only = null, int region = 0, bool reserve = true)
    {
        for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
                if (In(x, y) && (only == null || only.Contains(T[I(x, y)])))
                {
                    T[I(x, y)] = tile;
                    if (region > 0) Reg[I(x, y)] = (byte)region;
                    if (reserve) Reserved.Add(I(x, y));
                }
    }

    int RegionIndex(string id) => Array.IndexOf(RegionIds, id);

    void Rim(int region, byte from, byte to)
    {
        var rim = new List<int>();
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                if (T[I(x, y)] != from || Reg[I(x, y)] != region) continue;
                bool nearWater = false;
                for (int dy = -1; dy <= 1 && !nearWater; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                        if (In(x + dx, y + dy) && T[I(x + dx, y + dy)] == Tl.Ocean) { nearWater = true; break; }
                if (nearWater) rim.Add(I(x, y));
            }
        foreach (var i in rim) T[i] = to;
    }

    void GenLand()
    {
        Blob(70, 78, 17, 12, Tl.Grass, RegionIndex("willow"), 0.10f, seed: 1);
        Blob(30, 118, 15, 10, Tl.Mud, RegionIndex("marsh"), 0.15f, seed: 4);
        Blob(112, 124, 14, 9, Tl.Grass, RegionIndex("coral"), 0.12f, seed: 11);
        Blob(124, 30, 18, 11, Tl.Snow, RegionIndex("frost"), 0.12f, seed: 2);
        Blob(170, 96, 15, 12, Tl.Rock, RegionIndex("ember"), 0.14f, seed: 3);
        Blob(32, 30, 14, 10, Tl.StarSand, RegionIndex("starfall"), 0.06f, seed: 12);
        // the high north of every island
        Blob(71, 60, 18, 9.5f, Tl.Grass, RegionIndex("willow"), 0.09f, seed: 51);
        Blob(24, 106, 12, 6.5f, Tl.Mud, RegionIndex("marsh"), 0.12f, seed: 52);
        Blob(123, 121.5f, 9, 7, Tl.Grass, RegionIndex("coral"), 0.08f, seed: 53);
        Blob(122, 17, 18, 8.8f, Tl.Snow, RegionIndex("frost"), 0.1f, seed: 54);
        Blob(176, 85, 12, 7, Tl.Rock, RegionIndex("ember"), 0.1f, seed: 55);
        Blob(32, 18, 13, 7, Tl.StarSand, RegionIndex("starfall"), 0.08f, seed: 56);
        Blob(187, 16, 3.6f, 2.6f, Tl.Grass, RegionIndex("gnome"), 0.05f, seed: 13);
        Blob(100, 64, 2.8f, 2.2f, Tl.Sand, RegionIndex("duck"), 0.05f, seed: 14);
        Blob(112.5f, 137.5f, 1.4f, 1.0f, Tl.Sand, 0, 0.0f, seed: 17);   // secret sandbar, reachable by swimming

        Rim(RegionIndex("willow"), Tl.Grass, Tl.Sand);
        Rim(RegionIndex("gnome"), Tl.Grass, Tl.Sand);
        Rim(RegionIndex("coral"), Tl.Grass, Tl.WhiteSand);
        Rim(RegionIndex("coral"), Tl.Grass, Tl.WhiteSand);   // double-wide beach
        Rim(RegionIndex("marsh"), Tl.Mud, Tl.Mud);
        // marsh: dry mossy middle
        Blob(29, 117, 8, 5, Tl.Moss, 0, 0.2f, new[] { Tl.Mud }, 15);
        // starfall: the atoll's inner lagoon
        Blob(32, 30.5f, 8.5f, 5.5f, Tl.StarPool, 0, 0.08f, new[] { Tl.StarSand }, 16);
    }

    void GenDetails()
    {
        // Willowmere
        Blob(62, 71, 4.4f, 2.8f, Tl.Pond, 0, 0.1f, new[] { Tl.Grass }, 5);
        Blob(61.5f, 66.5f, 2.0f, 2.6f, Tl.Pond, 0, 0.05f, new[] { Tl.Grass }, 57);
        Blob(61.5f, 60, 3.0f, 1.9f, Tl.Pond, 0, 0.1f, new[] { Tl.Grass }, 58);     // the highland spring
        byte[] land = { Tl.Grass, Tl.Sand };
        Fill(55, 80, 85, 81, Tl.Path, land);          // main street
        Fill(72, 82, 73, 92, Tl.Path, land);          // to the dock
        Fill(66, 74, 67, 79, Tl.Path, land);          // to the pond
        // Frostpine lake
        Blob(127, 29, 7.4f, 4.5f, Tl.Ice, 0, 0.08f, new[] { Tl.Snow }, 6);
        Blob(127, 29, 5.2f, 3.0f, Tl.FrostW, 0, 0.1f, new[] { Tl.Ice }, 7);
        // Ember caldera
        Blob(173, 95, 5.4f, 3.6f, Tl.Lava, 0, 0.15f, new[] { Tl.Rock }, 8);
        Blob(166, 101, 2.4f, 1.6f, Tl.Lava, 0, 0.1f, new[] { Tl.Rock }, 9);
        // marsh pools
        var pools = new[] { (22f, 116f, 2.8f, 1.9f), (30f, 122f, 3.2f, 2.0f), (37f, 115f, 2.2f, 1.5f), (21f, 123f, 2.0f, 1.4f), (34f, 111.5f, 1.8f, 1.3f), (27f, 112f, 1.6f, 1.2f) };
        for (int i = 0; i < pools.Length; i++)
            Blob(pools[i].Item1, pools[i].Item2, pools[i].Item3, pools[i].Item4, Tl.MarshW, 0, 0.15f, new[] { Tl.Mud, Tl.Moss }, 20 + i);
        // Coral Cay paths
        // Docks: start inside the island, walk in a direction until water, then build planks
        MakeDock("willow", 72, 86, 0, 1, 7);
        MakeDock("marsh", 36, 116, 1, 0, 6);
        MakeDock("coral", 112, 122, 0, -1, 6);
        MakeDock("frost", 122, 34, 0, 1, 6);
        MakeDock("ember", 162, 96, -1, 0, 6);
        MakeDock("starfall", 32, 37, 0, 1, 5);
    }

    void MakeDock(string region, int sx, int sy, int dx, int dy, int len)
    {
        int reg = RegionIndex(region);
        int x = sx, y = sy;
        while (In(x, y) && !Tl.Water(T[I(x, y)])) { x += dx; y += dy; }
        // (x,y) = first water tile
        // boards run ACROSS the walkway: an east-west pier uses vertical boards, a north-south pier horizontal ones
        byte plank = dx != 0 ? Tl.PlankV : Tl.PlankH;
        int px = -dy, py = dx;   // perpendicular (width 2)
        // the pier starts one board onto the land, so it meets the shore cleanly
        for (int w = 0; w < 2; w++)
        {
            int lx = x - dx + px * w, ly = y - dy + py * w;
            if (In(lx, ly) && !Tl.Water(T[I(lx, ly)])) { T[I(lx, ly)] = plank; Reg[I(lx, ly)] = (byte)reg; Landing[I(lx, ly)] = true; }
        }
        for (int k = 0; k < len; k++)
        {
            int ax = x + dx * k, ay = y + dy * k;
            for (int w = 0; w < 2; w++)
            {
                int tx = ax + px * w, ty = ay + py * w;
                if (In(tx, ty) && T[I(tx, ty)] == Tl.Ocean) { T[I(tx, ty)] = plank; Reg[I(tx, ty)] = (byte)reg; }
                Reserved.Add(I(tx, ty));
            }
        }
        // end platform 4 wide x 2 deep
        int ex = x + dx * (len - 1), ey = y + dy * (len - 1);
        for (int a = -1; a <= 2; a++)
            for (int b = 0; b < 2; b++)
            {
                int tx = ex + px * a + dx * b, ty = ey + py * a + dy * b;
                if (In(tx, ty) && T[I(tx, ty)] == Tl.Ocean) { T[I(tx, ty)] = plank; Reg[I(tx, ty)] = (byte)reg; }
                Reserved.Add(I(tx, ty));
            }
        // keep the approach clear
        for (int k = 1; k < 4; k++)
            for (int w = -1; w <= 2; w++) Reserved.Add(I(Math.Clamp(x - dx * k + px * w, 0, W - 1), Math.Clamp(y - dy * k + py * w, 0, H - 1)));
        Vector2 Cell(float a, float b) => new((ex + px * a + dx * b + 0.5f) * TS, (ey + py * a + dy * b + 0.5f) * TS);
        var d = new Dock { Region = region, MoorVertical = dy != 0 };
        d.Moor = Cell(0.5f, 1.5f) + new Vector2(dx, dy) * 22;
        d.PostPos = Cell(2, 1) + new Vector2(0, 5);
        d.NpcPos = Cell(-1, 0) + new Vector2(0, 4);
        d.BarrelPos = Cell(-1, 1) + new Vector2(0, 5);
        Docks.Add(d);
    }

    /// <summary>Euclidean distance to the nearest land (round depth contours, not diamonds).</summary>
    void ComputeDepth()
    {
        var src = new int[W * H];
        var q = new Queue<int>();
        for (int i = 0; i < W * H; i++)
        {
            byte t = T[i];
            if (i >= W * SeaH) { Depth[i] = 0; Near[i] = Reg[i]; src[i] = -1; continue; }
            if (t != Tl.Ocean && !Tl.Plank(t)) { Depth[i] = 0; src[i] = i; q.Enqueue(i); Near[i] = Reg[i]; }
            else { Depth[i] = 999; src[i] = -1; }
        }
        while (q.Count > 0)
        {
            int i = q.Dequeue();
            int x = i % W, y = i / W, s = src[i];
            int sx = s % W, sy = s / W;
            for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    if (dx == 0 && dy == 0) continue;
                    int nx = x + dx, ny = y + dy;
                    if (!In(nx, ny)) continue;
                    int j = I(nx, ny);
                    float d = MathF.Sqrt((nx - sx) * (nx - sx) + (ny - sy) * (ny - sy));
                    if (d < Depth[j] - 0.001f) { Depth[j] = d; src[j] = s; Near[j] = Near[s]; q.Enqueue(j); }
                }
        }
    }

    /// <summary>Which land texture shows at a pixel: an organic, noisy blend of the 4 surrounding tiles.</summary>
    byte LandTypeAt(float px, float py, byte fallback)
    {
        float fx = px / TS - 0.5f, fy = py / TS - 0.5f;
        int x0 = (int)MathF.Floor(fx), y0 = (int)MathF.Floor(fy);
        float ax = fx - x0, ay = fy - y0;
        Span<byte> ts = stackalloc byte[4];
        Span<float> ws = stackalloc float[4];
        ts[0] = At(x0, y0); ws[0] = (1 - ax) * (1 - ay);
        ts[1] = At(x0 + 1, y0); ws[1] = ax * (1 - ay);
        ts[2] = At(x0, y0 + 1); ws[2] = (1 - ax) * ay;
        ts[3] = At(x0 + 1, y0 + 1); ws[3] = ax * ay;
        byte best = fallback; float bw = -1;
        for (int k = 0; k < 4; k++)
        {
            byte t = ts[k];
            if (Tl.Water(t) || Tl.Plank(t) || t == Tl.Void) continue;
            float w = 0;
            for (int m = 0; m < 4; m++) if (ts[m] == t) w += ws[m];
            w += (Noise(px * 0.13f + t * 7.3f, py * 0.13f - t * 3.1f) - 0.5f) * 0.35f;
            if (t == Tl.Path) w -= 0.06f;   // keep paths a touch narrower and softer
            if (w > bw) { bw = w; best = t; }
        }
        return best;
    }

    public static bool InTrench(float tx, float ty)
    {
        float dx = (tx - Trench.cx) / Trench.rx, dy = (ty - Trench.cy) / Trench.ry;
        return dx * dx + dy * dy <= 1;
    }

    public string ZoneAt(float px, float py)
    {
        if (WaterTypePx(px, py) == 255) return null;
        int wi = WaterTileAt(px, py);
        if (wi < 0) return null;
        int x = wi % W, y = wi / W;
        byte t = T[wi];
        switch (t)
        {
            case Tl.Pond: return "pond";
            case Tl.FrostW: return "frost";
            case Tl.MarshW: return "marsh";
            case Tl.Lava: return "lava";
            case Tl.StarPool: return "starfall";
            case Tl.CaveW: return "cavern";
            case Tl.CrystalW: return "crystal";
            case Tl.SpringW: return "lotus";
            case Tl.GhostW: return "ghost";
            case Tl.RuinW: return "ruins";
            case Tl.Ocean:
                if (InTrench(x + 0.5f, y + 0.5f)) return "abyss";
                float d = Depth[I(x, y)];
                if (RegionIds[Near[I(x, y)]] == "coral" && d <= 8) return "reef";
                if (d <= 3) return "coast";
                if (d <= 12) return "ocean";
                return "deep";
        }
        return null;
    }

    // ------------------------------------------------------------------ placement
    HashSet<int> occupied = new();

    void Reserve(Rectangle r, int margin = 1)
    {
        for (int ty = (int)r.Y / TS - margin; ty <= (int)(r.Y + r.Height - 1) / TS + margin; ty++)
            for (int tx = (int)r.X / TS - margin; tx <= (int)(r.X + r.Width - 1) / TS + margin; tx++)
                if (In(tx, ty)) Reserved.Add(I(tx, ty));
    }

    (int x, int y) FreeSpot(int tx, int ty, int maxR = 10)
    {
        for (int r = 0; r <= maxR; r++)
            for (int dy = -r; dy <= r; dy++)
                for (int dx = -r; dx <= r; dx++)
                {
                    if (Math.Max(Math.Abs(dx), Math.Abs(dy)) != r) continue;
                    int x = tx + dx, y = ty + dy;
                    if (IsLand(x, y) && IsLand(x, y - 1) && Flat(x, y) && !occupied.Contains(I(x, y))) return (x, y);
                }
        return (tx, ty);
    }

    Prop AddBuilding(string tex, float x, float y, (float x, float y, float w, float h) solid, List<LightSpec> lights = null,
        string interact = null, string prompt = null, string key = null)
    {
        var t = Art.T[tex];
        var s = new Rectangle(x + solid.x, y + solid.y, solid.w, solid.h);
        var p = new Prop
        {
            Tex = t, DrawX = x, DrawY = y, X = x + t.Width / 2f, Y = s.Y + s.Height, Sort = s.Y + s.Height, Solid = s, Kind = "building",
            Interact = interact, Prompt = prompt ?? "", Key = key, InteractPos = new Vector2(s.X + s.Width / 2, s.Y + s.Height),
        };
        if (lights != null) p.LightList = lights;
        Props.Add(p);
        Reserve(s, 1);
        Reserve(new Rectangle(s.X, s.Y + s.Height, s.Width, 28), 0);
        return p;
    }

    /// <summary>A gnome peeking out from behind the corner of a building.</summary>
    void Beside(Prop b, int side, string key) { var s = b.Solid.Value; HideGnome(side > 0 ? s.X + s.Width + 2 : s.X - 2, s.Y + 7, key); }

    Prop AddSmall(string tex, float fx, float fy, int solidW, int solidH, string kind = "prop", string interact = null,
        string prompt = null, string key = null, float shadow = 0)
    {
        var t = Art.T[tex];
        var p = new Prop
        {
            Tex = t, X = fx, Y = fy, DrawX = fx - t.Width / 2f, DrawY = fy - t.Height + 1, Sort = fy,
            Solid = solidW > 0 ? new Rectangle(fx - solidW / 2f, fy - solidH, solidW, solidH) : null,
            Kind = kind, Interact = interact, Prompt = prompt ?? "", Key = key, InteractPos = new Vector2(fx, fy - 4), ShadowW = shadow,
        };
        Props.Add(p);
        int tx = (int)(fx / TS), ty = (int)(fy / TS);
        Reserved.Add(I(tx, ty));
        occupied.Add(I(tx, ty));
        return p;
    }

    Prop Lantern(float fx, float fy)
    {
        var p = AddSmall("lantern", fx, fy, 4, 3, "lantern", shadow: 4);
        p.LightList.Add(new LightSpec { Dx = 5, Dy = 5, R = 46, C = new Color(255, 190, 120, 255) });
        return p;
    }

    Prop Sign(float fx, float fy, string key) => AddSmall("sign", fx, fy, 6, 3, "sign", "sign", "Read sign", key, 5);

    Npc AddNpc(string key, float fx, float fy, Dir face = Dir.Down)
    {
        var n = new Npc(key, fx, fy, face);
        Npcs.Add(n);
        int tx = (int)(fx / TS), ty = (int)(fy / TS);
        for (int dx = -1; dx <= 1; dx++) for (int dy = -1; dy <= 1; dy++) if (In(tx + dx, ty + dy)) { Reserved.Add(I(tx + dx, ty + dy)); occupied.Add(I(tx + dx, ty + dy)); }
        return n;
    }

    Vector2 Px(int tx, int ty) => new(tx * TS + 8, ty * TS + 12);

    Npc NpcNear(string key, int tx, int ty, Dir face = Dir.Down)
    {
        var (x, y) = FreeSpot(tx, ty);
        var p = Px(x, y);
        return AddNpc(key, p.X, p.Y, face);
    }

    Prop SmallNear(string tex, int tx, int ty, int sw, int sh, string kind = "prop", string interact = null, string prompt = null, string key = null, float shadow = 0)
    {
        var (x, y) = FreeSpot(tx, ty);
        var p = Px(x, y);
        return AddSmall(tex, p.X, p.Y, sw, sh, kind, interact, prompt, key, shadow);
    }

    Prop AddTree(string kind, int x, int y)
    {
        var tex = Art.T["tree_" + kind + "0"];
        var p = new Prop
        {
            Tex = tex, X = x * TS + 8, Y = y * TS + 14, DrawX = x * TS + 8 - tex.Width / 2, DrawY = y * TS + 15 - tex.Height, Sort = y * TS + 14,
            Solid = new Rectangle(x * TS + 4, y * TS + 9, 8, 6), Kind = "tree", ShadowW = 12, Sway = 1.2f,
        };
        Props.Add(p);
        return p;
    }

    /// <summary>A spot near (tx,ty) that is covered by the crown of a tree planted just in front of it.</summary>
    Vector2 BehindTree(string tree, int tx, int ty)
    {
        bool Free(int x, int y) => IsLand(x, y) && Flat(x, y) && !Reserved.Contains(I(x, y)) && !occupied.Contains(I(x, y));
        for (int r = 0; r < 10; r++)
            for (int dy = -r; dy <= r; dy++)
                for (int dx = -r; dx <= r; dx++)
                {
                    int x = tx + dx, y = ty + dy;
                    if (Math.Max(Math.Abs(dx), Math.Abs(dy)) != r) continue;
                    bool ok = true;
                    for (int oy = -1; oy <= 1 && ok; oy++) for (int ox = -1; ox <= 1; ox++) if (!Free(x + ox, y + oy)) { ok = false; break; }
                    if (!ok) continue;
                    for (int oy = -1; oy <= 1; oy++) for (int ox = -1; ox <= 1; ox++) Reserved.Add(I(x + ox, y + oy));
                    AddTree(tree, x, y + 1);
                    occupied.Add(I(x, y + 1));
                    return new Vector2(x * TS + 8, y * TS + 12);
                }
        return Px(tx, ty);
    }

    /// <summary>Gnomes hide behind things: only the tip of a red hat pokes out.</summary>
    void HideGnome(float fx, float fy, string key) =>
        AddSmall("gnome", fx, fy, 0, 0, "gnome", "gnome", "Pick up gnome", key).Reach = 17;

    void Place()
    {
        var warm = new Color(255, 200, 120, 255);
        // ---------------- Willowmere ----------------
        int baseY = 80 * TS;
        House("cottage", 57 * TS + 26, baseY - 2);
        var shop = House("shop", 76 * TS + 30, baseY - 2);
        AddSmall("crate", 76 * TS + 74, baseY - 2, 12, 8, shadow: 6);
        AddSmall("barrel", 76 * TS - 12, baseY - 2, 12, 6, shadow: 6);
        AddNpc("pip", 76 * TS + 48, 81 * TS + 6, Dir.Down);
        AddBuilding("stall", 76 * TS, 82 * TS + 6, (4, 29, 48, 12));
        AddNpc("marla", 76 * TS + 66, 82 * TS + 40, Dir.Left);
        AddSmall("barrel", 76 * TS - 6, 82 * TS + 48, 12, 6, shadow: 6);
        AddSmall("mirror", 55 * TS + 4, baseY - 2, 8, 4, "mirror", "mirror", "Change your look", shadow: 5);
        AddSmall("mailbox", 64 * TS + 10, baseY - 4, 4, 3, "mailbox", "mailbox", "Check mail", shadow: 4);
        var fire = new Prop
        {
            Frames = Art.Anim["campfire"], Fps = 7, X = 66 * TS, Y = 84 * TS, DrawX = 66 * TS - 8, DrawY = 84 * TS - 14, Sort = 84 * TS,
            Solid = new Rectangle(66 * TS - 6, 84 * TS - 5, 12, 5), Kind = "campfire", Interact = "campfire", Prompt = "Rest by the fire",
            InteractPos = new Vector2(66 * TS, 84 * TS - 4),
        };
        fire.LightList.Add(new LightSpec { Dx = 8, Dy = 8, R = 80, C = new Color(255, 170, 90, 255), Flicker = true });
        Props.Add(fire);
        Reserve(fire.Solid.Value, 1);
        AddSmall("bench", 63 * TS, 85 * TS, 22, 5, shadow: 10);
        var cat = new Prop
        {
            Frames = Art.Anim["cat"], Fps = 1.2f, X = 61 * TS, Y = 80 * TS - 2, DrawX = 61 * TS - 8, DrawY = 80 * TS - 15, Sort = 80 * TS - 2,
            Kind = "cat", Interact = "cat", Prompt = "Pet Biscuit", InteractPos = new Vector2(61 * TS, 80 * TS - 6), ShadowW = 6,
        };
        Props.Add(cat);
        AddSmall("well", 69 * TS, 84 * TS + 8, 18, 8, shadow: 10);
        Sign(70 * TS + 4, 79 * TS + 10, "welcome");
        Sign(65 * TS, 74 * TS + 10, "pond");
        Sign(74 * TS + 6, 88 * TS + 8, "dock");
        Lantern(60 * TS, 82 * TS + 10);
        Lantern(75 * TS - 4, 79 * TS + 12);
        Lantern(84 * TS, 82 * TS + 10);
        Lantern(71 * TS - 2, 91 * TS);
        AddSmall("pot", 56 * TS + 18, 82 * TS + 4, 6, 4, shadow: 4);
        AddSmall("fence", 82 * TS, 79 * TS + 8, 14, 4);
        // Willowmere dock: Tobias + call post
        var wd = Docks[0];
        AddNpc("tobias", wd.NpcPos.X, wd.NpcPos.Y, Dir.Down);
        AddSmall("barrel", wd.BarrelPos.X, wd.BarrelPos.Y, 12, 6, shadow: 6);
        // the Driftwood Rod is buried: a patch of loose soil under a tree crown
        var bury = BehindTree("oak", 82, 74);
        AddSmall("mound", bury.X, bury.Y, 0, 0, "chest", "chest", "Dig", "driftwood").Reach = 12;
        Beside(shop, 1, "g_willow");

        // ---------------- Mossy Marsh ----------------
        House("shack", 20 * TS + 30, 111 * TS + 46);
        NpcNear("fen", 25, 114);
        var mg = BehindTree("willow", 41, 120); HideGnome(mg.X + 9, mg.Y, "g_marsh");
        SmallNear("chest", 18, 120, 14, 6, "chest", "chest", "Open chest", "marsh_chest", 8);
        Sign(Px(FreeSpot(33, 116).x, FreeSpot(33, 116).y).X, Px(FreeSpot(33, 116).x, FreeSpot(33, 116).y).Y, "marsh");
        var l1 = FreeSpot(28, 116); Lantern(Px(l1.x, l1.y).X, Px(l1.x, l1.y).Y);

        // ---------------- Coral Cay ----------------
        var tiki = House("tiki", 104 * TS + 28, 121 * TS + 4, 66, 18);
        NpcNear("nalu", 111, 125);
        Beside(tiki, -1, "g_coral");
        SmallNear("chest", 100, 127, 14, 6, "chest", "chest", "Open chest", "coral_chest", 8);
        var l2 = FreeSpot(115, 121); Lantern(Px(l2.x, l2.y).X, Px(l2.x, l2.y).Y);
        var s2 = FreeSpot(109, 120); Sign(Px(s2.x, s2.y).X, Px(s2.x, s2.y).Y, "coral");

        // ---------------- Frostpine ----------------
        House("hut", 112 * TS + 30, 26 * TS + 36);
        NpcNear("yuki", 118, 31);
        var fg = BehindTree("snowpine", 136, 34); HideGnome(fg.X - 4, fg.Y + 3, "g_frost");
        SmallNear("chest", 133, 21, 14, 6, "chest", "chest", "Open chest", "goldworm", 8);
        var l3 = FreeSpot(121, 35); Lantern(Px(l3.x, l3.y).X, Px(l3.x, l3.y).Y);
        var s3 = FreeSpot(124, 35); Sign(Px(s3.x, s3.y).X, Px(s3.x, s3.y).Y, "frost");

        // ---------------- Ember Rock ----------------
        var forge = House("forge", 160 * TS + 30, 89 * TS + 56);
        NpcNear("cinder", 163, 95);
        Beside(forge, 1, "g_ember");
        SmallNear("chest", 180, 89, 14, 6, "chest", "chest", "Open chest", "ember_chest", 8);
        var l4 = FreeSpot(165, 98); Lantern(Px(l4.x, l4.y).X, Px(l4.x, l4.y).Y);
        var s4 = FreeSpot(161, 98); Sign(Px(s4.x, s4.y).X, Px(s4.x, s4.y).Y, "ember");
        LavaLights.Add(new Vector2(173 * TS, 95 * TS));
        LavaLights.Add(new Vector2(166 * TS, 101 * TS));

        // ---------------- Starfall Atoll ----------------
        var (lx, ly) = FreeSpot(31, 22);
        var lh = new Prop
        {
            Tex = Art.T["lighthouse"], X = lx * TS + 8, Y = ly * TS + 14, DrawX = lx * TS + 8 - 26, DrawY = ly * TS + 14 - 122, Sort = ly * TS + 14,
            Solid = new Rectangle(lx * TS - 8, ly * TS + 0, 32, 14), Kind = "lighthouse", Interact = "lighthouse", Prompt = "Look at lighthouse",
            InteractPos = new Vector2(lx * TS + 8, ly * TS + 12), ShadowW = 14,
        };
        Props.Add(lh);
        Reserve(lh.Solid.Value, 1);
        LighthouseTop = new Vector2(lh.DrawX + 26, lh.DrawY + 24);
        NpcNear("orla", 36, 23);
        var (tx, ty) = FreeSpot(43, 30);
        var tent = AddSmall("tent", tx * TS + 8, ty * TS + 14, 30, 10, "tent");
        tent.Hidden = true; tent.NightOnly = true;
        tent.LightList.Add(new LightSpec { Dx = 22, Dy = 30, R = 40, C = new Color(180, 170, 255, 255) });
        var moon = NpcNear("moon", tx - 2, ty + 1);
        moon.NightOnly = true;
        HideGnome(lh.X + 9, lh.Solid.Value.Y - 4, "g_starfall");
        SmallNear("chest", 42, 36, 14, 6, "chest", "chest", "Open chest", "starfall_chest", 8);
        var l5 = FreeSpot(30, 37); Lantern(Px(l5.x, l5.y).X, Px(l5.x, l5.y).Y);

        // ---------------- v2: altar, quest objects, sandbar ----------------
        {
            var (ax, ay) = FreeSpot(70, 72);
            var altar = AddSmall("altar", ax * TS + 8, ay * TS + 14, 18, 6, "altar", "altar", "Enchant rod", null, 10);
            var (nx, ny) = FreeSpot(121, 128);
            var nk = AddSmall("necklace", nx * TS + 8, ny * TS + 12, 0, 0, "questobj", "questobj", "Pick up", "necklace#1");
            int k = 1;
            foreach (var (lx2, ly2) in new[] { (18, 113), (37, 121), (26, 125) })
            {
                var (fx, fy) = FreeSpot(lx2, ly2);
                AddSmall("lamp_off", fx * TS + 8, fy * TS + 13, 4, 3, "questobj", "questobj", "Light the lamp", "marsh_lamp#" + k++, 4);
            }
            k = 1;
            foreach (var (sx2, sy2) in new[] { (22, 29), (43, 27), (38, 37) })
            {
                var (fx, fy) = FreeSpot(sx2, sy2);
                AddSmall("star_stone", fx * TS + 8, fy * TS + 14, 10, 4, "questobj", "questobj", "Read the stone", "star_stone#" + k++, 6);
            }
            var (bx2, by2) = FreeSpot(112, 137, 2);
            AddSmall("chest", bx2 * TS + 8, by2 * TS + 12, 14, 6, "chest", "chest", "Open chest", "sandbar", 8);
        }

        // ---------------- secret islets ----------------
        NpcNear("gnomeking", 187, 16);
        var (dxx, dyy) = FreeSpot(100, 64);
        var duck = AddSmall("duck_statue", dxx * TS + 8, dyy * TS + 14, 22, 8, "duck", "duck", "Say hello to the duck", shadow: 14);

        // ---------------- villagers: no shops, no quests, just neighbours
        NpcNear("nib", 69, 79); NpcNear("wren", 67, 72); NpcNear("bram", 81, 84);
        NpcNear("moss", 31, 118); NpcNear("kiki", 108, 126); NpcNear("sven", 131, 34);
        NpcNear("ash", 168, 103); NpcNear("lumi", 27, 35);
        var (ex, ey) = FreeSpot(66, 71);
        AddSmall("easel", ex * TS + 8, ey * TS + 13, 8, 4, "deco", shadow: 5);

        // the notice board by Willow Dock
        {
            var dk = Docks[0];
            SmallNear("board", (int)(dk.PostPos.X / TS) - 3, (int)(dk.PostPos.Y / TS) - 3, 22, 4, "board", "board", "Records", shadow: 11);
        }
        // dock call-posts
        foreach (var d in Docks)
        {
            var post = AddSmall("post", d.PostPos.X, d.PostPos.Y, 6, 3, "post", "post", "Call your boat", d.Region, 4);
        }
    }

    /// <summary>Finds an open bit of grass or sand on Willowmere and Coral Cay for a goal and a ball.</summary>
    void PlaceBallFields()
    {
        foreach (var (reg, cx, cy) in new[] { ("willow", 92, 116), ("coral", 154, 180) })
        {
            const int FW = 6, FH = 6;
            (int x, int y)? best = null; float bd = 1e9f;
            for (int y = cy - 44; y < cy + 12; y++)
                for (int x = cx - 24; x < cx + 24; x++)
                {
                    bool ok = true;
                    for (int dy = 0; dy < FH && ok; dy++)
                        for (int dx = 0; dx < FW && ok; dx++)
                            ok = IsLand(x + dx, y + dy) && Flat(x + dx, y + dy) && T[I(x + dx, y + dy)] != Tl.Path && !Reserved.Contains(I(x + dx, y + dy)) && !occupied.Contains(I(x + dx, y + dy));
                    if (!ok) continue;
                    var area = new Rectangle(x * TS, y * TS, FW * TS, FH * TS);
                    if (Props.Any(p => p.Solid is Rectangle s && Raylib.CheckCollisionRecs(s, area)) || Npcs.Any(n => Raylib.CheckCollisionPointRec(new(n.X, n.Y), area))) continue;
                    float d = (x + 3 - cx) * (x + 3 - cx) + (y + 3 - cy) * (y + 3 - cy);
                    if (d < bd) { bd = d; best = (x, y); }
                }
            if (best is not var (bx, by) || RegionAt(bx, by) != reg) continue;
            for (int dy = 0; dy < FH; dy++) for (int dx = 0; dx < FW; dx++) Reserved.Add(I(bx + dx, by + dy));
            float gx = (bx + FW / 2f) * TS, gy = by * TS + 20;
            var t = Art.T["goal"];
            Props.Add(new Prop
            {
                Tex = t, X = gx, Y = gy, DrawX = gx - t.Width / 2, DrawY = gy - t.Height + 1, Sort = gy - 6, Kind = "goal", Key = reg,
                Solid = new Rectangle(gx - 18, gy - 11, 36, 4), InteractPos = new Vector2(gx, gy),
            });
            Balls.Add(new Ball(gx, gy + 48, new Vector2(gx, gy), reg));
        }
    }

    void AddSolid(Rectangle? solid)
    {
        if (solid is not Rectangle r) return;
        for (int ty = (int)r.Y / TS; ty <= (int)(r.Y + r.Height - 1) / TS; ty++)
            for (int tx = (int)r.X / TS; tx <= (int)(r.X + r.Width - 1) / TS; tx++)
            {
                int k = I(Math.Clamp(tx, 0, W - 1), Math.Clamp(ty, 0, H - 1));
                if (!solidGrid.TryGetValue(k, out var l)) solidGrid[k] = l = new List<Rectangle>();
                l.Add(r);
            }
    }

    void FindHotspots()
    {
        for (int y = 2; y < H - 2; y++)
            for (int x = 2; x < W - 2; x++)
            {
                byte t = T[I(x, y)];
                if (!Tl.Water(t) || t == Tl.Lava) continue;
                if (Depth[I(x, y)] >= 2 && Depth[I(x, y)] <= 6 || t != Tl.Ocean) HotspotSpots.Add((x, y));
            }
    }

    // ------------------------------------------------------------------ collision
    public bool Collides(Rectangle r, bool swim = false, Npc self = null)
    {
        // the ground: sample the smooth coastline at the corners and centre of the feet
        Span<Vector2> pts = stackalloc Vector2[] {
            new(r.X, r.Y), new(r.X + r.Width - 1, r.Y), new(r.X, r.Y + r.Height - 1), new(r.X + r.Width - 1, r.Y + r.Height - 1),
            new(r.X + r.Width / 2, r.Y + r.Height / 2) };
        foreach (var p in pts)
        {
            if (!In((int)(p.X / TS), (int)(p.Y / TS))) return true;
            if (PlankAtPx(p.X, p.Y)) continue;
            if (LandAtPx(p.X, p.Y)) continue;
            if (swim && SwimmablePx(p.X, p.Y)) continue;
            return true;
        }
        if (CliffBlocks(r)) return true;
        for (int ty = (int)r.Y / TS; ty <= (int)(r.Y + r.Height - 1) / TS; ty++)
            for (int tx = (int)r.X / TS; tx <= (int)(r.X + r.Width - 1) / TS; tx++)
            {
                if (solidGrid.TryGetValue(I(tx, ty), out var l))
                    foreach (var s in l) if (Raylib.CheckCollisionRecs(r, s)) return true;
            }
        foreach (var n in Npcs) if (n != self && n.Visible && Raylib.CheckCollisionRecs(r, n.Solid)) return true;
        return false;
    }

    public bool BoatBlocked(Rectangle r)
    {
        for (float y = r.Y; y <= r.Y + r.Height; y += Math.Max(1, r.Height / 4))
            for (float x = r.X; x <= r.X + r.Width; x += Math.Max(1, r.Width / 6))
            {
                if (!In((int)(x / TS), (int)(y / TS))) return true;
                if (WaterTypePx(x, y) != Tl.Ocean) return true;   // boats stay on the sea, off land and docks
            }
        return false;
    }

    // ------------------------------------------------------------------ baking
    static int[,] Bayer = { { 0, 8, 2, 10 }, { 12, 4, 14, 6 }, { 3, 11, 1, 9 }, { 15, 7, 13, 5 } };

    static readonly Color[] OceanRamp =
    {
        Pal.Hex("8edfe2"), Pal.Hex("6ccbd9"), Pal.Hex("52b2d2"), Pal.Hex("4198c6"), Pal.Hex("357fb6"),
        Pal.Hex("2c69a2"), Pal.Hex("255790"), Pal.Hex("1f477c"), Pal.Hex("1a3a68"),
    };
    static readonly float[] OceanKeys = { 0, 1.2f, 2.5f, 4, 6, 9, 13, 18, 24 };

    float DepthAtPx(float px, float py)
    {
        float fx = px / TS - 0.5f, fy = py / TS - 0.5f;
        int x0 = (int)MathF.Floor(fx), y0 = (int)MathF.Floor(fy);
        float ax = fx - x0, ay = fy - y0;
        float D(int x, int y) => In(x, y) ? Math.Min(Depth[I(x, y)], 40) : 40;
        float top = D(x0, y0) * (1 - ax) + D(x0 + 1, y0) * ax;
        float bot = D(x0, y0 + 1) * (1 - ax) + D(x0 + 1, y0 + 1) * ax;
        return top * (1 - ay) + bot * ay;
    }

    Color OceanColor(float d, int px, int py, bool reef, float trench)
    {
        float th = (Bayer[py & 3, px & 3] + 0.5f) / 16f;
        int k = 0;
        while (k < OceanKeys.Length - 2 && d > OceanKeys[k + 1]) k++;
        float f = Math.Clamp((d - OceanKeys[k]) / (OceanKeys[k + 1] - OceanKeys[k]), 0, 1);
        var c = f > th ? OceanRamp[k + 1] : OceanRamp[k];
        if (reef) c = Pal.Mix(c, Pal.Hex("4ee0c8"), Math.Clamp(0.45f - d * 0.04f, 0, 0.45f));
        if (trench > 0)
        {
            var dark = (Bayer[py & 3, px & 3] / 16f) < trench ? Pal.Hex("120e2a") : Pal.Hex("1a2050");
            c = Pal.Mix(c, dark, Math.Min(1, trench * 1.3f));
        }
        return c;
    }

    Color WaterColor(byte t, int px, int py, int tx, int ty)
    {
        switch (t)
        {
            case Tl.Ocean:
            {
                float d = DepthAtPx(px + 0.5f, py + 0.5f);
                string nr = RegionIds[Near[I(tx, ty)]]; bool reef = nr is "coral" or "thalassa";
                float dx = (px / 16f - Trench.cx) / Trench.rx, dy = (py / 16f - Trench.cy) / Trench.ry;
                float tr = Math.Clamp((1.15f - MathF.Sqrt(dx * dx + dy * dy)) / 0.35f, 0, 1);
                return OceanColor(d, px, py, reef, tr);
            }
            case Tl.Pond: return Pal.Hex(Util.Hash01(px, py) < 0.02f ? "6ac4b6" : "5fb3a6");
            case Tl.FrostW: return Pal.Hex(Util.Hash01(px, py) < 0.02f ? "a0d8f0" : "7ec6e2");
            case Tl.SpringW: return Pal.Hex(Util.Hash01(px, py) < 0.02f ? "b4f0e4" : "7cdcd0");
            case Tl.GhostW: return Pal.Hex(Util.Hash01(px / 2, py / 2, 4) < 0.05f ? "3a7a78" : "28545c");
            case Tl.RuinW: { int q = (px / 8 + py / 8) % 2; return Pal.Hex(px % 8 == 0 || py % 8 == 0 ? "52b4cc" : q == 0 ? "6ad0e0" : "62c6da"); }
            case Tl.CaveW: return Pal.Hex(Util.Hash01(px, py) < 0.02f ? "4a9aa8" : "2f7688");
            case Tl.CrystalW: return Pal.Hex(Util.Hash01(px, py) < 0.02f ? "a0c8ff" : Util.Hash01(px / 3, py / 3, 3) < 0.1f ? "5a7ae0" : "4a62c8");
            case Tl.MarshW: return Pal.Hex(Util.Hash01(px, py) < 0.06f ? "4a7058" : "55806a");
            case Tl.Lava:
            {
                float h = Util.Hash01(px / 3, py / 3, 5);
                return Pal.Hex(h < 0.12f ? "d8501a" : h > 0.92f ? "ffb040" : "ff7a2a");
            }
            case Tl.StarPool:
            {
                float h = Util.Hash01(px, py, 9);
                if (h > 0.995f) return Pal.Hex("fff4b0");
                return Pal.Hex(Util.Hash01(px / 2, py / 2, 3) < 0.1f ? "4a4aa0" : "3a3a8a");
            }
        }
        return Pal.Hex("2c69a2");
    }

    public void Bake()
    {
        var g = new Canvas(W * TS, H * TS);
        var rng = new Random(99);
        // 1) water everywhere (also under rounded land corners)
        for (int ty = 0; ty < H; ty++)
            for (int tx = 0; tx < W; tx++)
            {
                byte t = T[I(tx, ty)];
                byte wt = Tl.Water(t) ? t : Tl.Ocean;
                if (!Tl.Water(t))
                {
                    // the water under a land tile: borrow a neighbouring water type
                    foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                        if (In(tx + dx, ty + dy) && Tl.Water(T[I(tx + dx, ty + dy)])) { wt = T[I(tx + dx, ty + dy)]; break; }
                    bool any = false;
                    for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++) if (In(tx + dx, ty + dy) && Tl.Water(T[I(tx + dx, ty + dy)])) any = true;
                    if (!any) continue;
                }
                for (int y = 0; y < TS; y++)
                    for (int x = 0; x < TS; x++)
                    {
                        int px = tx * TS + x, py = ty * TS + y;
                        g.P[py * g.W + px] = WaterColor(wt, px, py, tx, ty);
                    }
            }
        // 2) land, drawn from the smooth coastline field and blended terrain types (no blocky tiles)
        var variant = new byte[W * H];
        for (int i = 0; i < variant.Length; i++) variant[i] = (byte)rng.Next(4);
        var shoreCols = new Dictionary<byte, Color>();
        Color ShoreCol(byte lt)
        {
            if (!shoreCols.TryGetValue(lt, out var c))
                shoreCols[lt] = c = lt == Tl.Rock ? Pal.Hex("3a2a30") : Pal.Shade(Art.Tiles[Tl.Name(lt)][0].Get(8, 8), 0.84f);
            return c;
        }
        for (int ty = 0; ty < H; ty++)
            for (int tx = 0; tx < W; tx++)
            {
                byte t = T[I(tx, ty)];
                if (Tl.Plank(t)) continue;
                bool mixed = false, landNear = false;
                for (int dy = -1; dy <= 1; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        if (!In(tx + dx, ty + dy)) continue;
                        byte n = T[I(tx + dx, ty + dy)];
                        if (n != t) mixed = true;
                        if (!Tl.Water(n) && !Tl.Plank(n)) landNear = true;
                    }
                if (!Tl.Water(t) && !mixed)
                {
                    var full = Art.Tiles[Tl.Name(t)][variant[I(tx, ty)]];
                    for (int y = 0; y < TS; y++) Array.Copy(full.P, y * 16, g.P, (ty * TS + y) * g.W + tx * TS, 16);
                    continue;
                }
                if (Tl.Water(t) && !landNear) continue;
                byte fallback = t;
                if (Tl.Water(t))
                    foreach (var (dx, dy) in new[] { (0, -1), (0, 1), (-1, 0), (1, 0), (-1, -1), (1, -1), (-1, 1), (1, 1) })
                        if (IsLand(tx + dx, ty + dy)) { fallback = T[I(tx + dx, ty + dy)]; break; }
                bool lavaNear = false;
                for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++) if (At(tx + dx, ty + dy) == Tl.Lava) lavaNear = true;
                int v = variant[I(tx, ty)];
                for (int y = 0; y < TS; y++)
                    for (int x = 0; x < TS; x++)
                    {
                        int px = tx * TS + x, py = ty * TS + y;
                        float f = Field(px + 0.5f, py + 0.5f);
                        int idx = py * g.W + px;
                        if (f >= 0.5f)
                        {
                            byte lt = LandTypeAt(px + 0.5f, py + 0.5f, fallback);
                            var c = Art.Tiles[Tl.Name(lt)][v].P[y * 16 + x];
                            var sc = ShoreCol(lt);
                            if (f < 0.57f) c = sc;
                            else if (f < 0.6f && !lavaNear) c = Pal.Mix(c, sc, 0.5f);
                            g.P[idx] = c;
                        }
                        else if (f > 0.43f && !lavaNear)
                            g.P[idx] = Pal.Mix(g.P[idx], Color.White, 0.35f);
                    }
            }
        BakeCliffs(g);
        // 3) piers: boards, edges, a soft shadow on the water and wooden support posts
        var edgeDark = Pal.Hex("5a3a24");
        var edgeLight = Pal.Hex("8a5a34");
        var pile = Pal.Hex("4a3020");
        var pileHi = Pal.Hex("6b4430");
        bool WaterTile(int x, int y) => In(x, y) && Tl.Water(T[I(x, y)]);
        void Darken(int px, int py, float k)
        {
            if (px < 0 || py < 0 || px >= g.W || py >= g.H) return;
            int tx = px / TS, ty = py / TS;
            if (!WaterTile(tx, ty) || LandAtPx(px + 0.5f, py + 0.5f)) return;
            g.P[py * g.W + px] = Pal.Mix(g.P[py * g.W + px], Pal.Hex("0a1830"), k);
        }
        for (int ty = 0; ty < H; ty++)
            for (int tx = 0; tx < W; tx++)
            {
                byte t = T[I(tx, ty)];
                if (!Tl.Plank(t)) continue;
                int X = tx * TS, Y = ty * TS;
                var tile = Art.Tiles[Tl.Name(t)][variant[I(tx, ty)]];
                for (int y = 0; y < TS; y++) Array.Copy(tile.P, y * 16, g.P, (Y + y) * g.W + X, 16);
                bool wN = WaterTile(tx, ty - 1), wS = WaterTile(tx, ty + 1), wW = WaterTile(tx - 1, ty), wE = WaterTile(tx + 1, ty);
                // edges on every side that faces water
                for (int k = 0; k < TS; k++)
                {
                    if (wN) { g.Set(X + k, Y, edgeDark); g.Set(X + k, Y + 1, edgeLight); }
                    if (wS) { g.Set(X + k, Y + 15, edgeDark); g.Set(X + k, Y + 14, edgeLight); }
                    if (wW) { g.Set(X, Y + k, edgeDark); g.Set(X + 1, Y + k, edgeLight); }
                    if (wE) { g.Set(X + 15, Y + k, edgeDark); g.Set(X + 14, Y + k, edgeLight); }
                }
                // shadow cast onto the water below and to the right
                if (wS)
                    for (int k = 1; k <= 6; k++)
                        for (int x = 0; x < TS; x++) Darken(X + x + 1, Y + 15 + k, 0.42f - k * 0.06f);
                if (wE)
                    for (int k = 1; k <= 2; k++)
                        for (int y = 2; y < TS; y++) Darken(X + 15 + k, Y + y, 0.3f - k * 0.1f);
                // support posts under the south edge, and post tops along the sides
                if (wS)
                    foreach (int ox in new[] { 2, 11 })
                    {
                        if ((tx + ox) % 2 == 1 && ox == 11) continue;
                        g.Rect(X + ox, Y + 16, 3, 4, pile);
                        g.Rect(X + ox, Y + 16, 1, 4, pileHi);
                        for (int x = -1; x <= 3; x++) Darken(X + ox + x, Y + 20, 0.25f);
                    }
                if ((wW || wE) && ty % 2 == 0)
                {
                    if (wW) { g.Rect(X - 1, Y + 5, 3, 3, pile); g.Set(X, Y + 5, pileHi); }
                    if (wE) { g.Rect(X + 14, Y + 5, 3, 3, pile); g.Set(X + 15, Y + 5, pileHi); }
                }
                // corner caps where two water sides meet
                if (wS && wW) g.Rect(X, Y + 13, 3, 3, pile);
                if (wS && wE) g.Rect(X + 13, Y + 13, 3, 3, pile);
                if (wN && wW) g.Rect(X, Y, 3, 3, pile);
                if (wN && wE) g.Rect(X + 13, Y, 3, 3, pile);
            }
        // 4) ground decorations
        var flowers = new[] { "ff8fb0", "fff27a", "ffffff", "b49cff", "ff9a5a" };
        for (int ty = 0; ty < H; ty++)
            for (int tx = 0; tx < W; tx++)
            {
                byte t = T[I(tx, ty)];
                int X = tx * TS, Y = ty * TS;
                double r = rng.NextDouble();
                bool edgeTile = false;
                for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++)
                    if (In(tx + dx, ty + dy) && Tl.Water(T[I(tx + dx, ty + dy)]) != Tl.Water(t)) edgeTile = true;
                if (edgeTile && t != Tl.Ocean && t != Tl.Mud && t != Tl.Moss) continue;
                if (cliffNear[I(tx, ty)]) continue;
                if (t is Tl.Grass or Tl.Tropic or Tl.SeaGrass && r < 0.14 && !Reserved.Contains(I(tx, ty)))
                {
                    var c = Pal.Hex(flowers[rng.Next(flowers.Length)]);
                    int fx = X + rng.Next(2, 13), fy = Y + rng.Next(2, 13);
                    g.Set(fx, fy - 1, c); g.Set(fx - 1, fy, c); g.Set(fx + 1, fy, c); g.Set(fx, fy + 1, c); g.Set(fx, fy, Pal.Hex("ffd050"));
                }
                else if (t == Tl.Blossom && r < 0.55)
                    for (int i = 0; i < 4; i++) { int fx = X + rng.Next(16), fy = Y + rng.Next(16); g.Set(fx, fy, Pal.Hex(i % 2 == 0 ? "ffc0d8" : "ffe4ee")); if (i == 0) g.Set(fx + 1, fy, Pal.Hex("ffa8c8")); }
                else if (t == Tl.Grass && r < 0.28)
                {
                    int fx = X + rng.Next(2, 12), fy = Y + rng.Next(4, 13);
                    for (int i = 0; i < 3; i++) { g.Set(fx + i * 2, fy - i % 2, Pal.Hex("5f9448")); g.Set(fx + i * 2, fy - 1 - i % 2, Pal.Hex("6fa356")); }
                }
                else if (t == Tl.SpringW && r < 0.22)
                {
                    int lx = X + rng.Next(2, 9), ly = Y + rng.Next(2, 10);
                    g.Ellipse(lx + 3.5f, ly + 2.5f, 3.5f, 2.5f, Pal.Hex("5ab884")); g.Ellipse(lx + 3, ly + 2, 1.6f, 1.2f, Pal.Hex("86d8a4"));
                    if (rng.NextDouble() < 0.6) { foreach (var (ox, oy) in new[] { (0, 0), (2, 0), (4, 0), (1, -1), (3, -1), (2, -2), (1, 1), (3, 1) }) g.Set(lx + 1 + ox, ly + 1 + oy, Pal.Hex(oy < 0 ? "ffd8ec" : "ff9ac8")); g.Set(lx + 3, ly + 1, Pal.Hex("fff08a")); }
                }
                else if (t == Tl.Pond && r < 0.2)
                {
                    int lx = X + rng.Next(2, 9), ly = Y + rng.Next(2, 10);
                    g.Ellipse(lx + 3.5f, ly + 2.5f, 3.5f, 2.5f, Pal.Hex("5aa04a"));
                    g.Set(lx + 3, ly + 2, Pal.Hex("5fb3a6")); g.Set(lx + 4, ly + 2, Pal.Hex("5fb3a6"));
                    if (rng.NextDouble() < 0.35) { g.Set(lx + 2, ly + 1, Pal.Hex("ffb0d0")); g.Set(lx + 1, ly + 1, Pal.Hex("ff8ab8")); }
                }
                else if (t == Tl.MarshW && r < 0.12)
                {
                    int lx = X + rng.Next(2, 10), ly = Y + rng.Next(2, 11);
                    g.Ellipse(lx + 2.5f, ly + 2, 2.5f, 1.8f, Pal.Hex("6a9a4a"));
                }
                else if (t == Tl.Rock && r < 0.06)
                {
                    int fx = X + rng.Next(2, 12), fy = Y + rng.Next(2, 12);
                    g.Line(fx, fy, fx + 3, fy + 1, Pal.Hex("c0502a"));
                }
                else if (t == Tl.Snow && r < 0.1) g.Set(X + rng.Next(16), Y + rng.Next(16), Pal.Hex("b8d0e8"));
                else if (t == Tl.Sand && r < 0.04) { int fx = X + rng.Next(3, 12), fy = Y + rng.Next(3, 12); g.Set(fx, fy, Pal.Hex("ffb0a0")); g.Set(fx + 1, fy, Pal.Hex("ffd0c0")); }
                else if (t == Tl.Ocean && Depth[I(tx, ty)] <= 5 && RegionIds[Near[I(tx, ty)]] == "coral" && r < 0.08)
                {
                    var cc = Art.Tiles["sand"][0];
                    int fx = X + rng.Next(2, 10), fy = Y + rng.Next(2, 10);
                    var col = Pal.Hex(rng.NextDouble() < 0.5 ? "ff7aa0" : "ffb060");
                    g.Line(fx, fy + 4, fx, fy, col); g.Line(fx, fy + 2, fx - 2, fy, col); g.Line(fx, fy + 1, fx + 2, fy - 1, col);
                }
            }
        Ground = g.ToTexture();

        // data textures for the water shader (1 texel per tile)
        // distance-to-shore for every water tile (inland waters need it for foam)
        var sd = new float[W * H];
        var q = new Queue<int>();
        for (int i = 0; i < W * H; i++) { if (!Tl.Water(T[i])) { sd[i] = 0; q.Enqueue(i); } else sd[i] = 999; }
        while (q.Count > 0)
        {
            int i = q.Dequeue(); int x = i % W, y = i / W;
            foreach (var (ddx, ddy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
            {
                int nx = x + ddx, ny = y + ddy;
                if (!In(nx, ny)) continue;
                int j = I(nx, ny);
                if (sd[j] > sd[i] + 1) { sd[j] = sd[i] + 1; q.Enqueue(j); }
            }
        }
        var dc = new Canvas(W, H);
        var tc = new Canvas(W, H);
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                float d = Tl.Plank(T[I(x, y)]) ? 0 : Math.Min(Depth[I(x, y)], 40);
                if (!Tl.Water(T[I(x, y)]) && !Tl.Plank(T[I(x, y)])) d = 0;
                if (Tl.Water(T[I(x, y)]) && T[I(x, y)] != Tl.Ocean) d = Math.Min(sd[I(x, y)], 6);
                dc.Set(x, y, new Color((int)(d / 40f * 255), 0, 0, 255));
                byte t = T[I(x, y)];
                int TypeOf(byte tt, int xx, int yy) => tt switch { Tl.Ocean => InTrench(xx + 0.5f, yy + 0.5f) ? 7 : 1, Tl.Pond => 2, Tl.FrostW => 3, Tl.MarshW => 4, Tl.Lava => 5, Tl.StarPool => 6, Tl.CaveW => 2, Tl.CrystalW => 6, Tl.SpringW => 8, Tl.GhostW => 9, Tl.RuinW => 10, _ => 0 };
                int type = TypeOf(t, x, y);
                if (type == 0)   // land / docks next to water borrow the water's type (for smooth shores)
                    foreach (var (ddx, ddy) in new[] { (0, -1), (0, 1), (-1, 0), (1, 0), (-1, -1), (1, -1), (-1, 1), (1, 1) })
                        if (In(x + ddx, y + ddy) && Tl.Water(T[I(x + ddx, y + ddy)])) { type = TypeOf(T[I(x + ddx, y + ddy)], x + ddx, y + ddy); break; }
                tc.Set(x, y, new Color(type * 16, 0, 0, 255));
            }
        DepthTex = dc.ToTexture();
        Raylib.SetTextureFilter(DepthTex, TextureFilter.Bilinear);
        TypeTex = tc.ToTexture();
        // smooth coastline field at 2px per texel (docks count as land so waves skip them)
        var fc = new Canvas(W * 8, H * 8);
        for (int y = 0; y < fc.H; y++)
            for (int x = 0; x < fc.W; x++)
            {
                float px = x * 2 + 1, py = y * 2 + 1;
                float f = Math.Clamp(Field(px, py), 0, 1);
                fc.P[y * fc.W + x] = new Color((int)(f * 255), PlankAtPx(px, py) || (f < 0.6f && LevelAtPx(px, py) == OnFace) ? 255 : 0, 0, 255);
            }
        FieldTex = fc.ToTexture();
        Raylib.SetTextureFilter(FieldTex, TextureFilter.Bilinear);

        MapCanvas = DrawMap();
    }

    // ------------------------------------------------------------------ map
    public static bool Secret(string region) => region is "gnome" or "duck";
    public string NearestRegion(float px, float py)
    {
        int x = (int)(px / TS), y = (int)(py / TS);
        return In(x, y) ? RegionIds[Near[I(x, y)]] : "";
    }

    readonly Dictionary<string, Rectangle> landBoxes = new();

    /// <summary>The box around all the land of an island.</summary>
    public Rectangle LandBox(string id)
    {
        if (landBoxes.TryGetValue(id, out var box)) return box;
        int x0 = W, y0 = H, x1 = 0, y1 = 0;
        for (int y = 0; y < SeaH; y++)
            for (int x = 0; x < W; x++)
                if (IsLand(x, y) && RegionAt(x, y) == id) { x0 = Math.Min(x0, x); y0 = Math.Min(y0, y); x1 = Math.Max(x1, x + 1); y1 = Math.Max(y1, y + 1); }
        return landBoxes[id] = new Rectangle(x0 * TS, y0 * TS, (x1 - x0) * TS, (y1 - y0) * TS);
    }

    Texture2D mapTex;
    string mapKey;

    /// <summary>The map as this character knows it: secret islets stay off it until they've been found.</summary>
    public Texture2D MapFor(Profile p)
    {
        bool gnome = p.Visited.Contains("gnome"), duck = p.Visited.Contains("duck"), sandbar = p.Flag("chest_sandbar");
        string key = $"{gnome}{duck}{sandbar}";
        if (key == mapKey) return mapTex;
        // turn hidden islets into open sea while the map is drawn, then put everything back
        var tiles = (byte[])T.Clone(); var depth = (float[])Depth.Clone(); var near = (byte[])Near.Clone();
        for (int i = 0; i < T.Length; i++)
        {
            if (Tl.Water(T[i])) continue;
            string reg = RegionIds[Reg[i]];
            if (reg == "gnome" && !gnome || reg == "duck" && !duck || reg == "" && !sandbar) T[i] = Tl.Ocean;
        }
        ComputeDepth();
        var map = DrawMap();
        Array.Copy(tiles, T, T.Length); Array.Copy(depth, Depth, Depth.Length); Array.Copy(near, Near, Near.Length);
        if (mapKey != null) Raylib.UnloadTexture(mapTex);
        mapTex = map.ToTexture();
        mapKey = key;
        return mapTex;
    }

    /// <summary>The whole archipelago at 2px per tile.</summary>
    Canvas DrawMap()
    {
        var map = new Canvas(W * 2, SeaH * 2);
        for (int my = 0; my < SeaH * 2; my++)
            for (int mx = 0; mx < W * 2; mx++)
            {
                float px = mx * 8 + 4, py = my * 8 + 4;
                int tx = mx / 2, ty = my / 2;
                byte t = T[I(tx, ty)];
                Color c;
                if (Tl.Plank(t)) c = Pal.Hex("8a5a34");
                else if (LandAtPx(px, py))
                {
                    byte lt = t;
                    if (Tl.Water(t))
                        foreach (var (dx, dy) in new[] { (0, -1), (0, 1), (-1, 0), (1, 0), (-1, -1), (1, 1), (1, -1), (-1, 1) })
                            if (IsLand(tx + dx, ty + dy)) { lt = T[I(tx + dx, ty + dy)]; break; }
                    c = lt == Tl.Path ? Pal.Hex("d0ac78") : Art.Tiles[Tl.Name(lt)][0].Get(8, 8);
                }
                else
                {
                    int wi = WaterTileAt(px, py);
                    c = WaterColor(wi >= 0 ? T[wi] : Tl.Ocean, (int)px, (int)py, wi >= 0 ? wi % W : tx, wi >= 0 ? wi / W : ty);
                }
                int lv = LevelAtPx(px, py);
                c = lv == OnFace ? CliffPal(NearReg(tx, ty)).lo : Lift(c, lv * 2);
                map.Set(mx, my, c);
            }
        foreach (var p in Props)
        {
            if (!IsLand((int)(p.X / TS), (int)(p.Sort / TS))) continue;   // on an islet that's hidden from the map
            if (p.Kind == "tree") { map.Set((int)(p.X / 8), (int)(p.Sort / 8) - 1, Pal.Hex("3a6a32")); map.Set((int)(p.X / 8) + 1, (int)(p.Sort / 8) - 1, Pal.Hex("467a3f")); }
            if (p.Kind == "building" && p.Solid.HasValue)
            {
                var s = p.Solid.Value;
                map.Rect((int)(s.X / 8), (int)(s.Y / 8) - 2, (int)(s.Width / 8), (int)(s.Height / 8) + 2, Pal.Hex("b5524a"));
            }
        }
        return map;
    }

    // things are filed by 128-pixel squares, so drawing and brushing past them never has to look at the whole world
    const int Sq = 128;
    readonly Dictionary<int, List<Prop>> propGrid = new();

    void FileProps()
    {
        propGrid.Clear();
        foreach (var p in Props)
        {
            int k = (int)(p.Y / Sq) * 4096 + (int)(p.X / Sq);
            if (!propGrid.TryGetValue(k, out var l)) propGrid[k] = l = new();
            l.Add(p);
        }
    }

    /// <summary>Props standing in (or close to) an area.</summary>
    public IEnumerable<Prop> PropsIn(float x0, float y0, float x1, float y1)
    {
        for (int gy = (int)MathF.Floor(y0 / Sq); gy <= (int)MathF.Floor(y1 / Sq); gy++)
            for (int gx = (int)MathF.Floor(x0 / Sq); gx <= (int)MathF.Floor(x1 / Sq); gx++)
                if (gx >= 0 && gy >= 0 && propGrid.TryGetValue(gy * 4096 + gx, out var l))
                    foreach (var p in l) yield return p;
    }

    public IEnumerable<Prop> PropsNear(float x, float y) => PropsIn(x - 48, y - 32, x + 48, y + 96);

    public IEnumerable<Entity> Visible(float cx, float cy, int vw, int vh, bool night)
    {
        var view = new Rectangle(cx - 64, cy - 48, vw + 128, vh + 140);
        foreach (var p in PropsIn(cx - 64, cy - 48, cx + vw + 64, cy + vh + 92))
        {
            if (p.Hidden && !(p.NightOnly && night)) continue;
            if (Raylib.CheckCollisionRecs(view, new Rectangle(p.DrawX, p.DrawY, p.Width, p.Height))) yield return p;
        }
        foreach (var n in Npcs)
        {
            if (!n.Visible) continue;
            if (Raylib.CheckCollisionPointRec(new Vector2(n.X, n.Y), view)) yield return n;
        }
        foreach (var c in Critters)
            if (!c.Gone && Raylib.CheckCollisionPointRec(new Vector2(c.X, c.Y), view)) yield return c;
    }
}

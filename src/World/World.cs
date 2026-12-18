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
    public Vector2 NpcPos, BarrelPos, Landing;   // Landing: where it meets the shore
}

public sealed class IslandDef
{
    public string Id, Name;
    public float Cx, Cy, Rx, Ry;
}

/// <summary>The archipelago: generation, baked ground texture, collisions and zones.</summary>
public sealed partial class World
{
    public const int W = 500, H = SeaH + 52, TS = 16;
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
    public Texture2D DepthTex, TypeTex;
    public Canvas MapCanvas;

    public static readonly string[] RegionIds = { "", "willow", "marsh", "coral", "frost", "ember", "starfall", "gnome", "duck", "cave_willow", "cave_frost", "cave_ember", "lantern", "hollow", "thalassa", "castaway", "wild" };
    public static readonly Dictionary<string, string> RegionNames = new()
    {
        ["willow"] = "Willowmere", ["marsh"] = "Mossy Marsh", ["coral"] = "Coral Cay", ["frost"] = "Frostpine",
        ["ember"] = "Ember Rock", ["starfall"] = "Starfall Atoll", ["gnome"] = "Gnome Isle", ["duck"] = "Duck Islet", ["castaway"] = "Castaway Key",
        ["lantern"] = "Lantern Isle", ["hollow"] = "Hollow Reach", ["thalassa"] = "Old Thalassa",
        ["cave_willow"] = "Echo Cavern", ["cave_frost"] = "Crystal Grotto", ["cave_ember"] = "Magma Tunnels",
    };

    static int I(int x, int y) => y * W + x;
    public bool In(int x, int y) => x >= 0 && y >= 0 && x < W && y < H;
    public byte At(int x, int y) => In(x, y) ? T[I(x, y)] : Tl.Ocean;
    public string RegionAt(int x, int y) => In(x, y) ? RegionIds[Reg[I(x, y)]] : "";
    public bool IsLand(int x, int y) => In(x, y) && !Tl.Water(T[I(x, y)]) && !Tl.Plank(T[I(x, y)]);
    public bool Walkable(int x, int y) => In(x, y) && !Tl.Water(T[I(x, y)]) && T[I(x, y)] != Tl.Void;

    // ------------------------------------------------------------------ smooth coastlines
    public static float NoiseAt(float x, float y) => Noise(x, y);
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

    /// <summary>Water the player can swim in: all of it, except lava and the humming star pool. Boats are just faster.</summary>
    public bool Swimmable(int x, int y)
    {
        if (!In(x, y)) return false;
        byte t = T[I(x, y)];
        return Tl.Water(t) && t is not (Tl.Lava or Tl.StarPool);
    }

    public World()
    {
        GenIsles();
        GenCaves();
        MarkCliffs();
        FurnishCaves();
        Dress();
        PlaceBallFields();
        PlaceNature();
        ComputeDepth();
        foreach (var p in Props) AddSolid(p.Solid);
        foreach (var r in extraSolids) AddSolid(r);
        FileProps();
        FindHotspots();
        PlaceCritters();
    }

    // ------------------------------------------------------------------ generation
    void Blob(float cx, float cy, float rx, float ry, byte tile, int region = 0, float amp = 0.12f, byte[] only = null, int seed = 0, int inland = 0)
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
                    bool shore = false;
                    for (int oy = -inland; inland > 0 && oy <= inland && !shore; oy++) for (int ox = -inland; ox <= inland; ox++) if (At(x + ox, y + oy) is Tl.Ocean or Tl.Sand or Tl.WhiteSand) shore = true;
                    if (shore) continue;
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

    void MakeDock(string region, int sx, int sy, int dx, int dy, int len)
    {
        byte reg = (byte)RegionIndex(region);
        // boards run ACROSS the walkway: an east-west pier uses vertical boards, a north-south pier horizontal ones
        byte plank = dx != 0 ? Tl.PlankV : Tl.PlankH;
        int px = -dy, py = dx;   // perpendicular (width 2)
        void Board(int x, int y, bool landing) { if (!In(x, y)) return; T[I(x, y)] = plank; Reg[I(x, y)] = reg; Hgt[I(x, y)] = 0; Landing[I(x, y)] = landing; Reserved.Add(I(x, y)); }
        // each of the two rows of boards finds the shore by itself, then both run out equally far
        var shore = new int[2];
        for (int w = 0; w < 2; w++) { int k = 0; while (k < 60 && !Tl.Water(T[I(sx + dx * k + px * w, sy + dy * k + py * w)])) k++; shore[w] = k; }
        int end = Math.Max(shore[0], shore[1]) + len - 1, from = Math.Min(shore[0], shore[1]) - 1;
        for (int w = 0; w < 2; w++) for (int k = from; k <= end; k++) Board(sx + dx * k + px * w, sy + dy * k + py * w, k < shore[w]);
        int ex = sx + dx * end, ey = sy + dy * end;
        // end platform 4 wide x 2 deep
        for (int a = -1; a <= 2; a++) for (int b = 0; b < 2; b++) Board(ex + px * a + dx * b, ey + py * a + dy * b, false);
        // keep the approach clear
        for (int k = 1; k < 5; k++) for (int w = -1; w <= 2; w++) Reserved.Add(I(sx + dx * (from - k) + px * w, sy + dy * (from - k) + py * w));
        Vector2 Cell(float a, float b) => new((ex + px * a + dx * b + 0.5f) * TS, (ey + py * a + dy * b + 0.5f) * TS);
        Docks.Add(new Dock
        {
            Region = region, MoorVertical = dy != 0, Moor = Cell(0.5f, 1.5f) + new Vector2(dx, dy) * 26, PostPos = Cell(2, 1) + new Vector2(0, 5), NpcPos = Cell(-1, 0) + new Vector2(0, 4), BarrelPos = Cell(-1, 1) + new Vector2(0, 5),
            Landing = new((sx + dx * from + px * 0.5f + 0.5f) * TS, (sy + dy * from + py * 0.5f + 0.5f) * TS),
        });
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

    /// <summary>Finds an open bit of grass or sand on Willowmere and Coral Cay for a goal and a ball.</summary>
    void PlaceBallFields()
    {
        foreach (var (reg, cx, cy) in new[] { ("willow", 266, 226), ("coral", 250, 358) })
        {
            const int FW = 6, FH = 6;
            (int x, int y)? best = null; float bd = 1e9f;
            for (int y = cy - 14; y < cy + 14; y++)
                for (int x = cx - 24; x < cx + 24; x++)
                {
                    bool ok = true;
                    for (int dy = 0; dy < FH && ok; dy++)
                        for (int dx = 0; dx < FW && ok; dx++)
                            ok = IsLand(x + dx, y + dy) && Flat(x + dx, y + dy) && !IsPath(x + dx, y + dy) && !Reserved.Contains(I(x + dx, y + dy)) && !occupied.Contains(I(x + dx, y + dy));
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
            if (Peak.Covers(p.X, p.Y)) { if (Peak.Stands(p.X, p.Y)) continue; return true; }
            if (PlankAtPx(p.X, p.Y)) continue;
            if (LandAtPx(p.X, p.Y)) continue;
            if (swim && SwimmablePx(p.X, p.Y)) continue;
            return true;
        }
        bool high = Peak.Side(r.X + r.Width / 2, r.Y + r.Height / 2) > 0;
        if (!high && CliffBlocks(r)) return true;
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

    /// <summary>Small textures the water shader reads: how deep it is, and what kind of water.</summary>
    public void Bake()
    {
        // distance to the shore for every water tile (inland waters need it for foam)
        var sd = new float[W * H];
        var q = new Queue<int>();
        for (int i = 0; i < W * H; i++) { if (!Tl.Water(T[i])) { sd[i] = 0; q.Enqueue(i); } else sd[i] = 999; }
        while (q.Count > 0)
        {
            int i = q.Dequeue(), x = i % W, y = i / W;
            foreach (var (dx, dy) in Near4)
            {
                if (!In(x + dx, y + dy)) continue;
                int j = I(x + dx, y + dy);
                if (sd[j] > sd[i] + 1) { sd[j] = sd[i] + 1; q.Enqueue(j); }
            }
        }
        var dc = new Canvas(W, H); var tc = new Canvas(W, H);
        int TypeOf(byte t, int x, int y) => t switch { Tl.Ocean => InTrench(x + 0.5f, y + 0.5f) ? 7 : 1, Tl.Pond => 2, Tl.FrostW => 3, Tl.MarshW => 4, Tl.Lava => 5, Tl.StarPool => 6, Tl.CaveW => 2, Tl.CrystalW => 6, Tl.SpringW => 8, Tl.GhostW => 9, Tl.RuinW => 10, _ => 0 };
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                byte t = T[I(x, y)];
                float d = Tl.Plank(t) || !Tl.Water(t) ? 0 : t != Tl.Ocean ? Math.Min(sd[I(x, y)], 6) : Math.Min(Depth[I(x, y)], 40);
                dc.Set(x, y, new Color((int)(d / 40f * 255), 0, 0, 255));
                int type = TypeOf(t, x, y);
                if (type == 0)   // land and docks next to water borrow the water's type (for smooth shores)
                    foreach (var (dx, dy) in Near8)
                        if (In(x + dx, y + dy) && Tl.Water(T[I(x + dx, y + dy)])) { type = TypeOf(T[I(x + dx, y + dy)], x + dx, y + dy); break; }
                tc.Set(x, y, new Color(type * 16, 0, 0, 255));
            }
        DepthTex = dc.ToTexture(); Raylib.SetTextureFilter(DepthTex, TextureFilter.Bilinear);
        TypeTex = tc.ToTexture();
        MapCanvas = DrawMap();
        MapTex = MapCanvas.ToTexture();
    }

    // ------------------------------------------------------------------ map
    public static bool Secret(string region) => region is "gnome" or "duck" or "castaway" or "wild";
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

    public Texture2D MapTex;

    /// <summary>The whole archipelago at 2px per tile.</summary>
    Canvas DrawMap()
    {
        var map = new Canvas(W * 2, SeaH * 2);
        Parallel.For(0, SeaH * 2, my =>
        {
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
                    if (Tl.Water(t)) foreach (var (dx, dy) in Near8) if (IsLand(tx + dx, ty + dy)) { lt = T[I(tx + dx, ty + dy)]; break; }
                    c = Art.Tiles[Tl.Name(lt)][0].Get(8, 8);
                    if (TrailDist(px, py) < 1 && PathCols.TryGetValue(RegionIds[Near[I(tx, ty)]], out var pc)) c = Pal.Hex(pc.a);
                }
                else
                {
                    int wi = WaterTileAt(px, py);
                    c = WaterColor(wi >= 0 ? T[wi] : Tl.Ocean, (int)px, (int)py, wi >= 0 ? wi % W : tx, wi >= 0 ? wi / W : ty);
                }
                int lv = LevelAtPx(px, py);
                map.Set(mx, my, lv == OnFace ? CliffPal(NearReg(tx, ty)).lo : Lift(c, lv * 2));
            }
        });
        // the mountain, painted small
        for (int y = -27; y <= 1; y++)
            for (int x = -17; x <= 17; x++)
            {
                float half = 17 * (1 - MathF.Pow(Math.Max(0, -y) / 28f, 1.2f) * 0.8f); if (MathF.Abs(x) > half) continue;
                map.Set((int)(Peak.Bx / 8) + x, (int)(Peak.By / 8) + y, y < -14 + x % 3 ? (x < 2 ? Pal.Hex("f7fbff") : Pal.Hex("cfdef0")) : (x + y * 2 + 90) % 7 < 2 || x > 4 ? Pal.Hex("5f7297") : Pal.Hex("8196b8"));
            }
        foreach (var p in Props)
        {
            if (p.Y >= SeaH * TS) continue;
            if (p.Kind == "tree") { map.Set((int)(p.X / 8), (int)(p.Sort / 8) - 1, Pal.Hex("3a6a32")); map.Set((int)(p.X / 8) + 1, (int)(p.Sort / 8) - 1, Pal.Hex("467a3f")); }
            if (p.Kind is "building" or "mill" && p.Solid is Rectangle s)
            {
                map.Rect((int)(s.X / 8), (int)(s.Y / 8) - 3, (int)(s.Width / 8), (int)(s.Height / 8) + 3, Pal.Hex("f0dcb8"));
                map.Rect((int)(s.X / 8) - 1, (int)(s.Y / 8) - 4, (int)(s.Width / 8) + 2, 3, Pal.Hex("c65f4c"));
            }
        }
        return map;
    }

    // things are filed by 128-pixel squares, so drawing and brushing past them never has to look at the whole world
    const int Sq = 128;
    readonly Dictionary<int, List<Prop>> propGrid = new();

    /// <summary>Things far taller than the screen search reaches (the mountain): always checked by their whole picture.</summary>
    readonly List<Prop> tallProps = new();

    void FileProps()
    {
        propGrid.Clear(); tallProps.Clear();
        foreach (var p in Props)
        {
            if (p.Height > 200) tallProps.Add(p);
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
            if (p.Hidden && !(p.NightOnly && night) || p.Height > 200) continue;
            if (Raylib.CheckCollisionRecs(view, new Rectangle(p.DrawX, p.DrawY, p.Width, p.Height))) yield return p;
        }
        foreach (var p in tallProps)
            if (!p.Hidden && Raylib.CheckCollisionRecs(view, new Rectangle(p.DrawX, p.DrawY, p.Width, p.Height))) yield return p;
        foreach (var n in Npcs)
        {
            if (!n.Visible) continue;
            if (Raylib.CheckCollisionPointRec(new Vector2(n.X, n.Y), view)) yield return n;
        }
        foreach (var c in Critters)
            if (!c.Gone && Raylib.CheckCollisionPointRec(new Vector2(c.X, c.Y), view)) yield return c;
    }
}

using System.Numerics;
using Raylib_cs;

namespace Driftwood;

/// <summary>
/// The islands, laid out by hand. Everything about an island is written in tiles from its middle, so an island can be
/// moved by changing one line of the list below.
/// </summary>
public sealed partial class World
{
    public static readonly List<IslandDef> Islands = new()
    {
        new() { Id = "willow", Name = "Willowmere", Cx = 250, Cy = 215, Rx = 33, Ry = 28 },
        new() { Id = "marsh", Name = "Mossy Marsh", Cx = 130, Cy = 300, Rx = 28, Ry = 20 },
        new() { Id = "coral", Name = "Coral Cay", Cx = 265, Cy = 350, Rx = 29, Ry = 19 },
        new() { Id = "lantern", Name = "Lantern Isle", Cx = 385, Cy = 250, Rx = 27, Ry = 22 },
        new() { Id = "frost", Name = "Frostpine", Cx = 370, Cy = 75, Rx = 31, Ry = 26 },
        new() { Id = "hollow", Name = "Hollow Reach", Cx = 225, Cy = 75, Rx = 28, Ry = 21 },
        new() { Id = "ember", Name = "Ember Rock", Cx = 445, Cy = 355, Rx = 28, Ry = 22 },
        new() { Id = "starfall", Name = "Starfall Atoll", Cx = 75, Cy = 65, Rx = 25, Ry = 23 },
        new() { Id = "thalassa", Name = "Old Thalassa", Cx = 55, Cy = 195, Rx = 25, Ry = 22 },
        new() { Id = "castaway", Name = "Castaway Key", Cx = 178, Cy = 148, Rx = 8, Ry = 6 },
        new() { Id = "gnome", Name = "Gnome Isle", Cx = 478, Cy = 22, Rx = 6, Ry = 4.5f },
        new() { Id = "duck", Name = "Duck Islet", Cx = 182, Cy = 396, Rx = 4, Ry = 3 },
    };
    public static readonly Dictionary<string, IslandDef> IslandById = Islands.ToDictionary(i => i.Id);
    /// <summary>Specks of sand far out at sea, where things wash up.</summary>
    public static readonly (int x, int y)[] Specks = { (330, 160), (332, 318), (160, 222), (300, 120), (120, 130), (210, 290), (420, 190) };

    public static readonly (float cx, float cy, float rx, float ry) Trench = (455, 150, 20, 18);

    /// <summary>A spot on an island, in pixels.</summary>
    public static Vector2 Spot(string isle, float x, float y) { var i = IslandById[isle]; return new((i.Cx + x) * TS, (i.Cy + y) * TS); }

    static Seal S(string id, string kind, string opens, string helper, string title, string says)
    {
        var (cx, cy, rx, ry) = id == "trench" ? (Trench.cx, Trench.cy, 30f, 27f) : (IslandById[id].Cx, IslandById[id].Cy, 46f, 40f);
        return new() { Id = id, Cx = cx * TS, Cy = cy * TS, Rx = rx * TS, Ry = ry * TS, Kind = kind, Opens = opens, Helper = helper, Title = title, Says = says };
    }

    /// <summary>In the order they open.</summary>
    public static readonly List<Seal> Seals = new()
    {
        S("coral", "current", "marsh_light", "fen", "Coral Cay", "The wild currents have calmed."),
        S("lantern", "mist", "reef_song", "nalu", "Lantern Isle", "Little lights shine through the mist."),
        S("frost", "ice", "paper_lights", "hana", "Frostpine", "The pack ice has broken up."),
        S("hollow", "ghost", "frozen_glow", "yuki", "Hollow Reach", "The ghost fog lets you through."),
        S("ember", "ash", "last_voyage", "bones", "Ember Rock", "The ash storm has burned out."),
        S("starfall", "star", "ember_heart", "cinder", "Starfall Atoll", "The star veil parts for you."),
        S("trench", "maelstrom", "the_lighthouse", "orla", "Abyss Trench", "The lighthouse stills the maelstrom."),
        S("thalassa", "tide", "starfall", "orla", "Old Thalassa", "A sunken city rises from the sea!"),
    };
    public static readonly Dictionary<string, Seal> SealById = Seals.ToDictionary(s => s.Id);

    public Mount Peak;

    // ------------------------------------------------------------------ small helpers, all in tiles from the island's middle
    float ox, oy;
    string isle;
    int seedAt;

    void On(string id) { var d = IslandById[id]; ox = d.Cx; oy = d.Cy; isle = id; seedAt = RegionIndex(id) * 100; }
    void Land(float x, float y, float rx, float ry, byte tile, float amp = 0.1f) => Blob(ox + x, oy + y, rx, ry, tile, RegionIndex(isle), amp, seed: ++seedAt);
    void Pool(float x, float y, float rx, float ry, byte tile, float amp, params byte[] only) => Blob(ox + x, oy + y, rx, ry, tile, 0, amp, only, ++seedAt, tile is Tl.Moss or Tl.Marble or Tl.Ice ? 0 : 2);
    /// <summary>Takes a bite out of the coast: a bay for a pier to sit in.</summary>
    void Bay(float x, float y, float rx, float ry)
    {
        for (int ty = (int)(oy + y - ry) - 1; ty <= oy + y + ry + 1; ty++)
            for (int tx = (int)(ox + x - rx) - 1; tx <= ox + x + rx + 1; tx++)
            {
                float dx = (tx + 0.5f - ox - x) / rx, dy = (ty + 0.5f - oy - y) / ry;
                if (In(tx, ty) && dx * dx + dy * dy <= 1) { T[I(tx, ty)] = Tl.Ocean; Reg[I(tx, ty)] = 0; }
            }
    }
    void Hill(float x, float y, float rx, float ry, byte level) => Raise(ox + x, oy + y, rx, ry, level, ++seedAt);
    void Steps(int x, int y, int level) => AddStair((int)ox + x, (int)oy + y, level);
    /// <summary>The row just below a flight of steps, in local tiles.</summary>
    float Foot(int x) => Stairs.First(s => s.X == (int)ox + x).Y + 1.6f - oy;
    float Head(int x) => Stairs.First(s => s.X == (int)ox + x).Y - 0.8f - oy;
    Dock Pier(int x, int y, int dx, int dy, int len) { MakeDock(isle, (int)ox + x, (int)oy + y, dx, dy, len); return Docks[^1]; }

    Prop Thing(string tex, float x, float y, int sw, int sh, string kind = "prop", string interact = null, string prompt = null, string key = null, float shadow = 0) =>
        AddSmall(tex, (int)((ox + x) * TS), (int)((oy + y) * TS), sw, sh, kind, interact, prompt, key, shadow);
    Prop Build(string tex, float x, float y, int solidW = 0, int solidH = 30) => House(tex, (int)((ox + x) * TS), (int)((oy + y) * TS), solidW, solidH);
    Prop M(string tex, float x, float y, int sw, int sh, string kind = "deco", float shadow = 0, int margin = 0) => Mark(tex, (int)(ox + x), (int)(oy + y), sw, sh, kind, shadow, margin);
    Npc Who(string key, float x, float y, Dir face = Dir.Down) => NpcNear(key, (int)MathF.Floor(ox + x), (int)MathF.Floor(oy + y), face);
    /// <summary>Someone who stands at an exact spot, like behind their counter.</summary>
    Npc At(string key, float x, float y, Dir face = Dir.Down) => AddNpc(key, (ox + x) * TS, (oy + y) * TS, face);
    void Post(float x, float y, string key) => Sign((int)((ox + x) * TS), (int)((oy + y) * TS), key);
    Prop Lamp(float x, float y) => Lantern((int)((ox + x) * TS), (int)((oy + y) * TS));
    void Loot(float x, float y, string key) => Chest((int)(ox + x), (int)(oy + y), key);
    void Find(string tex, string group, string prompt, int sw, int sh, params (int x, int y)[] spots) => Hunts(tex, group, prompt, sw, sh, spots.Select(s => ((int)ox + s.x, (int)oy + s.y)).ToArray());
    static void Neon(Prop p)
    {
        p.LightList.Add(new LightSpec { Dx = p.Width / 2, Dy = 22, R = 62, C = new Color(255, 170, 210, 255) });
        p.LightList.Add(new LightSpec { Dx = p.Width / 2, Dy = p.Height - 12, R = 44, C = new Color(255, 200, 120, 255) });
    }
    /// <summary>A basket you can fill your pockets from without going into the shop.</summary>
    void Basket(string what, float x, float y) => Thing("bulk_" + what.Split(':')[1], x, y, 14, 6, "bulk", "bulk", "Quick buy", what, 8).Reach = 20;
    /// <summary>A rod someone left in an odd place, for whoever finds it.</summary>
    Prop Niche(string rod, float x, float y, string tex = "rodniche")
    {
        var p = Thing(tex, x, y, 0, 0, "niche", "niche", "Something is hidden here", rod); p.Reach = 22;
        return p;
    }

    // ------------------------------------------------------------------ land, hills, piers and paths
    void GenIsles()
    {
        // ---------------- Willowmere: a village round a square, woods and highlands behind it, a farm in the east
        On("willow");
        Land(0, 3, 29, 19, Tl.Grass); Land(0, -17, 27, 14, Tl.Grass, 0.08f); Land(22, 8, 13, 9, Tl.Grass); Land(-22, 0, 11, 10, Tl.Grass);
        Bay(3.5f, 25, 8, 5);
        Rim(RegionIndex("willow"), Tl.Grass, Tl.Sand); Rim(RegionIndex("willow"), Tl.Grass, Tl.Sand);
        Pool(-13, -3.5f, 6, 3.8f, Tl.Pond, 0.1f, Tl.Grass); Pool(-13.5f, -9, 2.2f, 3.6f, Tl.Pond, 0.05f, Tl.Grass); Pool(-13.5f, -16.5f, 3.2f, 2.1f, Tl.Pond, 0.1f, Tl.Grass);
        Hill(0, -20, 20, 9, 1); Hill(8, -24, 9, 4, 2);
        Steps(-6, -16, 1); Steps(5, -22, 2); AddCaveMouth("cave_willow", (int)ox + 13, (int)oy - 16, 1);

        // ---------------- Mossy Marsh: pools, mud and mushrooms bigger than houses
        On("marsh");
        Land(0, 4, 27, 15, Tl.Mud, 0.14f); Land(-9, -9, 19, 11, Tl.Mud, 0.12f); Land(17, -2, 10, 9, Tl.Mud, 0.12f);
        Bay(29, 3, 6, 4);
        Pool(-1, 5, 15, 8, Tl.Moss, 0.2f, Tl.Mud); Pool(-12, -13, 12, 4.5f, Tl.Moss, 0.2f, Tl.Mud);
        foreach (var (x, y, rx, ry) in new[] { (-14f, 3f, 4f, 2.6f), (5f, 12.5f, 5f, 2.6f), (10f, -1.5f, 3.2f, 2.2f), (-17f, 13f, 3.4f, 2f), (4.5f, -4f, 2.6f, 1.9f), (-6.5f, 1.5f, 2.2f, 1.5f), (18f, 10f, 3f, 2f) }) Pool(x, y, rx, ry, Tl.MarshW, 0.15f, Tl.Mud, Tl.Moss);
        Hill(-11, -12, 13, 5, 1); Steps(-4, -10, 1);

        // ---------------- Coral Cay: one long beach with a palm hill
        On("coral");
        Land(0, 2, 26, 15, Tl.Tropic, 0.12f); Land(16, -7, 14, 11, Tl.Tropic, 0.08f); Land(-17, 8, 12, 8, Tl.Tropic);
        Bay(1, 18.5f, 8, 5);
        for (int k = 0; k < 3; k++) Rim(RegionIndex("coral"), Tl.Tropic, Tl.WhiteSand);
        Blob(ox + 5, oy + 27, 2.4f, 1.7f, Tl.WhiteSand, RegionIndex("coral"), 0, seed: 17);        // a sandbar within swimming distance
        Hill(16, -9, 9, 5.5f, 1); Steps(13, -6, 1);

        // ---------------- Lantern Isle: a festival that never quite ends
        On("lantern");
        Land(0, 3, 26, 16, Tl.Blossom); Land(0, -12, 22, 12, Tl.Blossom, 0.08f);
        Bay(0, 21, 8, 4.5f);
        Rim(RegionIndex("lantern"), Tl.Blossom, Tl.Sand); Rim(RegionIndex("lantern"), Tl.Blossom, Tl.Sand);
        Pool(-15, 1, 4.6f, 3, Tl.SpringW, 0.12f, Tl.Blossom); Pool(17, -1, 4, 2.7f, Tl.SpringW, 0.12f, Tl.Blossom);
        Hill(0, -15, 16, 6.5f, 1); Steps(-1, -11, 1);

        // ---------------- Frostpine: one great mountain
        On("frost");
        Land(0, 6, 30, 16, Tl.Snow, 0.12f); Land(-2, -14, 28, 14, Tl.Snow);
        Bay(-4, 25, 8, 5);
        Pool(15, 8, 9, 5, Tl.Ice, 0.08f, Tl.Snow); Pool(15, 8, 6.6f, 3.4f, Tl.FrostW, 0.1f, Tl.Ice);
        Hill(-19, -12, 8, 5.5f, 1); Steps(-16, -9, 1); AddCaveMouth("cave_frost", (int)ox - 21, (int)oy - 10, 1);
        Peak = new Mount((ox + 7) * TS, (oy - 5) * TS);

        // ---------------- Hollow Reach: a crooked crescent
        On("hollow");
        Land(0, 2, 24, 15, Tl.Gloom, 0.2f); Land(8, -11, 18, 11, Tl.Gloom, 0.12f); Land(-18, 8, 13, 9, Tl.Gloom, 0.12f);
        Bay(0, 19.5f, 8, 5);
        Pool(15, 8, 4.5f, 3, Tl.GhostW, 0.16f, Tl.Gloom); Pool(-10, -5, 3.4f, 2.4f, Tl.GhostW, 0.16f, Tl.Gloom);
        Hill(7, -14, 13, 6, 1); Steps(5, -10, 1);

        // ---------------- Ember Rock: a volcano with its top blown off
        On("ember");
        Land(0, 3, 26, 17, Tl.Rock, 0.14f); Land(10, -12, 19, 12, Tl.Rock);
        Bay(-27, 3.5f, 6, 4.5f);
        Hill(5, -4, 16, 11.5f, 1); Hill(10, -16, 13, 5, 2);
        Pool(3, -2, 8, 4.6f, Tl.Lava, 0.14f, Tl.Rock); Pool(-15, 11, 3.2f, 2.2f, Tl.Lava, 0.1f, Tl.Rock); Pool(-3.5f, 9.6f, 2.4f, 1.6f, Tl.Lava, 0.1f, Tl.Rock);
        Steps(2, 4, 1); Steps(17, -14, 2); AddCaveMouth("cave_ember", (int)ox + 11, (int)oy + 3, 1);

        // ---------------- Starfall Atoll: a ring of sand round a piece of the night sky
        On("starfall");
        Land(0, 3, 24, 16, Tl.StarSand, 0.06f); Land(0, -14, 22, 12, Tl.StarSand, 0.08f);
        Bay(0, 22, 7, 4.5f);
        Pool(0, 3, 13.5f, 8, Tl.StarPool, 0.08f, Tl.StarSand);
        Hill(0, -16, 15, 7, 1); Steps(-8, -12, 1);

        // ---------------- Old Thalassa: risen from the sea
        On("thalassa");
        Land(0, 3, 24, 16, Tl.SeaGrass, 0.08f); Land(0, -12, 21, 12.5f, Tl.SeaGrass, 0.07f);
        Bay(25, 4.5f, 5, 4.5f);
        Rim(RegionIndex("thalassa"), Tl.SeaGrass, Tl.WhiteSand); Rim(RegionIndex("thalassa"), Tl.SeaGrass, Tl.WhiteSand);
        Pool(0, 4, 14, 8.5f, Tl.Marble, 0.04f, Tl.SeaGrass); Pool(0, 5, 7.5f, 4, Tl.RuinW, 0.02f, Tl.Marble); Pool(-18, -2, 3.8f, 2.6f, Tl.RuinW, 0.1f, Tl.SeaGrass);
        Hill(0, -15, 15.5f, 6.5f, 1); Steps(-1, -12, 1);

        // ---------------- the little ones
        On("castaway"); Land(0, 0, 7, 5, Tl.Tropic, 0.12f); Rim(RegionIndex("castaway"), Tl.Tropic, Tl.Sand); Rim(RegionIndex("castaway"), Tl.Tropic, Tl.Sand);
        On("gnome"); Land(0, 0, 5.2f, 3.8f, Tl.Grass, 0.06f); Rim(RegionIndex("gnome"), Tl.Grass, Tl.Sand);
        On("duck"); Land(0, 0, 3.6f, 2.8f, Tl.Sand, 0.05f);
        for (int k = 0; k < Specks.Length; k++) Blob(Specks[k].x, Specks[k].y, 2.6f + k % 3 * 0.5f, 1.9f + k % 2 * 0.5f, Tl.Sand, RegionIndex("wild"), 0.1f, seed: 900 + k);

        // ---------------- cliffs
        for (int i = 0; i < Hgt.Length; i++) if (T[i] == Tl.Ocean) Hgt[i] = 0;
        SmoothHills();
        // smoothing must not undo the straight edges
        foreach (var s in Stairs) StraightEdge(s.X - 1, s.X + 2, s.Y - 1, s.Level);
        foreach (var (_, x, y) in mouths) StraightEdge(x - 1, x + 1, y - 1, 1);
        // the highland spring runs off the edge into the Lily Pond, and the caldera spills over its rim
        var w = IslandById["willow"]; var e = IslandById["ember"];
        Falls.Add((new Vector2((w.Cx - 14) * TS + 8, FallEdge((int)w.Cx - 14, (int)w.Cy - 16, 1) * TS), 22, "water"));
        Falls.Add((new Vector2((e.Cx - 4) * TS + 8, FallEdge((int)e.Cx - 4, (int)e.Cy - 2, 1) * TS), 18, "lava"));
        MarkCliffs();
        LayPaths();
    }

    readonly List<(List<Vector2> line, float every, float off)> litPaths = new();

    void LayPaths()
    {
        void Lit(List<Vector2> t, float every = 7.5f, float off = 2.1f) => litPaths.Add((t, every, off));
        On("willow");
        Pier(4, 14, 0, 1, 6);
        float land = Docks[^1].Landing.Y / TS - oy;
        Square(0.5f, 3.5f, 4.3f);
        Lit(Trail(2.6f, (0.5f, 5), (2, 10), (5.2f, 15), (4, land + 0.5f)));
        Lit(Trail(2.2f, (0, 4), (-6, 6.2f), (-13, 10.2f), (-19, 8.6f), (-25, 3)));
        Lit(Trail(2.3f, (1, 3), (9, 3.6f), (16, 7), (23, 5), (31, 8.5f)));
        Trail(2, (0, 2), (-1.5f, -3), (-5.5f, -6.5f), (-5, Foot(-6)));
        Trail(1.5f, (-4, -5.4f), (-6.5f, -2), (-6.3f, 1), (-4, 3.6f));
        Trail(1.9f, (2, 1), (4.4f, -4), (9, -6.5f), (13.5f, -9.2f));
        Trail(1.6f, (-5, Head(-6)), (-4, -16), (1, -17.5f), (6, Foot(5)));
        Trail(1.5f, (2.5f, 11), (7, 11.4f), (10, 10.4f));
        Trail(1.4f, (6, Head(5)), (7.5f, -23), (11, -24.5f));

        On("marsh");
        Pier(18, 2, 1, 0, 6);
        land = Docks[^1].Landing.X / TS - ox;
        Lit(Trail(2, (land - 0.5f, 3), (18, 4.5f), (9, 5.4f), (1, 6)), 8);
        Square(0, 6, 2.6f);
        Trail(1.8f, (0, 6), (-5, 9.5f), (-10, 9.8f), (-18, 8.6f), (-22.5f, 4), (-22, 0.5f));
        Trail(1.7f, (0, 6), (1.2f, 0), (-1.5f, -4), (-3, Foot(-4)));
        Trail(1.5f, (13, 5), (15, 8), (13.5f, 10.5f));

        On("coral");
        Pier(2, 7, 0, 1, 6);
        land = Docks[^1].Landing.Y / TS - oy;
        Lit(Trail(2.4f, (2, land + 0.5f), (2.6f, 9), (0, 4)));
        Square(0, 3.5f, 3.3f);
        Trail(1.8f, (0, 4), (4, 8), (9, 8.6f), (15, 9));
        Trail(2, (0, 3), (-7, 5.8f), (-13, 5.4f), (-20, 9));
        Trail(1.8f, (0, 3), (5, -1), (10, 0.4f), (14, Foot(13)));
        Trail(1.8f, (0, 2), (0.5f, -2));
        Trail(1.4f, (14, Head(13)), (17, -7), (20, -8.5f));

        On("lantern");
        Pier(0, 12, 0, 1, 6);
        land = Docks[^1].Landing.Y / TS - oy;
        Trail(2.6f, (0, land + 0.5f), (0, 13), (2.4f, 9), (0, 4), (0, -1), (0, Foot(-1)));
        Square(1, 7, 3);
        Trail(1.8f, (2, 7), (7, 8.2f), (12, 7.4f), (18, 5), (18, 2.6f));
        Trail(1.8f, (0, 7), (-6, 9.4f), (-12, 8.8f), (-17, 6), (-16, 4.6f));
        Trail(2, (0, Head(-1)), (0, -13));

        On("frost");
        Pier(-4, 13, 0, 1, 6);
        land = Docks[^1].Landing.Y / TS - oy;
        Lit(Trail(2.2f, (-4, land + 0.5f), (-2.6f, 14), (-5, 8), (-5, 5)));
        Square(-5, 5, 3);
        Trail(1.8f, (-5, 5), (-4.6f, 0), (-2.4f, -4.7f), (0, -4.9f));
        Trail(1.8f, (-5, 5), (-10, 5.2f), (-15, 4), (-19, 0), (-20.5f, -3.4f));
        Trail(1.8f, (-3, 6), (2, 11), (7, 14.6f), (16, 15), (23, 11), (24.5f, 6));
        Trail(1.5f, (-17, 2), (-14.6f, -2), (-15, Foot(-16)));

        On("hollow");
        Pier(0, 10, 0, 1, 6);
        land = Docks[^1].Landing.Y / TS - oy;
        Trail(2, (0, land + 0.5f), (-1.6f, 10.5f), (-3.6f, 5.5f), (1, 1), (5.5f, -2), (6, Foot(5)));
        Trail(1.7f, (-3, 6.5f), (-9, 9.6f), (-17, 10.8f), (-24, 9));
        Trail(1.7f, (1.6f, 0.8f), (8, 2.8f), (16, 1.6f));
        Trail(1.5f, (6, Head(5)), (8.5f, -11.4f), (14, -12));

        On("ember");
        Pier(-18, 4, -1, 0, 6);
        land = Docks[^1].Landing.X / TS - ox;
        Lit(Trail(2, (land + 0.5f, 4), (-19, 4.4f), (-14, 2.2f), (-10, 5.2f), (-8.4f, 11), (-3, 13.6f), (3, Foot(2))));
        Trail(1.8f, (0, 12.4f), (7, 13.4f), (11.5f, 10.4f));
        Trail(1.7f, (3, Head(2)), (9, 4.2f), (13.4f, 0), (15, -5), (18, Foot(17)));

        On("starfall");
        Pier(1, 14, 0, 1, 5);
        land = Docks[^1].Landing.Y / TS - oy;
        Trail(2, (1, land + 0.5f), (0, 14), (-9, 12.6f), (-17, 6), (-16.6f, -2), (-11, -6), (-7, Foot(-8)));
        Trail(1.9f, (0, 14), (9, 12.6f), (17, 6.4f), (17.5f, -0.6f));
        Trail(1.6f, (-7, Head(-8)), (-4, -13.4f), (1, -13.6f));

        On("thalassa");
        Pier(16, 4, 1, 0, 5);
        land = Docks[^1].Landing.X / TS - ox;
        Trail(2.6f, (land - 0.5f, 5), (16, 5.5f), (11, 5));
        Trail(2.4f, (0, -2.5f), (0, Foot(-1))); Trail(2.4f, (0, Head(-1)), (0, -11));
        Trail(1.8f, (-11, 4), (-16, 3), (-18, 1.4f));

        FinishTrails();
    }

    // ------------------------------------------------------------------ everything that stands on them
    void Dress()
    {
        DressWillow(); DressMarsh(); DressCoral(); DressLantern(); DressFrost(); DressHollow(); DressEmber(); DressStarfall(); DressThalassa(); DressSmall();
        foreach (var (line, every, off) in litPaths) LampsAlong(line, every, off, (x, y) => Lantern(x, y));
        foreach (var d in Docks) AddSmall("post", d.PostPos.X, d.PostPos.Y, 6, 3, "post", "post", "Call boat or ferry", d.Region, 4);
    }

    void DressWillow()
    {
        On("willow");
        // round the square
        Thing("well", 0.5f, 4, 18, 8, shadow: 10);
        var shop = Build("shop", 10, 2); At("pip", 13.4f, 2.9f);
        Thing("crate", 4.9f, 2.2f, 12, 8, shadow: 6);
        Basket("bait:worm", 6.4f, 3); Basket("bait:shrimp", 7.9f, 3); Basket("item:coffee", 12, 3);
        Build("stall", 10.5f, 9.9f, 48, 12); At("marla", 13.2f, 9.8f, Dir.Left); Thing("barrel", 7.9f, 9.7f, 12, 6, shadow: 6); Thing("barrel", 7.1f, 10, 12, 6, shadow: 6);
        Build("cottage", -13, 8.7f);
        Thing("mailbox", -9.6f, 8.8f, 4, 3, "mailbox", "mailbox", "Check mail", shadow: 4);
        Thing("mirror", -16.6f, 8.7f, 8, 4, "mirror", "mirror", "Change your look", shadow: 5);
        Thing("pot", -15.8f, 9, 6, 4, shadow: 4); Thing("cat_bowl", -10.6f, 9, 0, 0);
        SmallNear("board", (int)ox - 4, (int)oy, 22, 4, "board", "board", "Records", shadow: 11);
        Post(3.8f, -1.4f, "welcome"); Post(-5.2f, -3.8f, "pond"); Post(7, 14.2f, "dock");
        // a fire to sit around
        var fire = new Prop
        {
            Frames = Art.Anim["campfire"], Fps = 7, X = (ox - 6) * TS, Y = (oy + 10.5f) * TS, DrawX = (ox - 6) * TS - 8, DrawY = (oy + 10.5f) * TS - 14, Sort = (oy + 10.5f) * TS,
            Solid = new Rectangle((ox - 6) * TS - 6, (oy + 10.5f) * TS - 5, 12, 5), Kind = "campfire", Interact = "campfire", Prompt = "Rest by the fire", InteractPos = new Vector2((ox - 6) * TS, (oy + 10.5f) * TS - 4),
        };
        fire.LightList.Add(new LightSpec { Dx = 8, Dy = 8, R = 80, C = new Color(255, 170, 90, 255), Flicker = true });
        Props.Add(fire); Reserve(fire.Solid.Value, 2);
        Thing("bench", -8.6f, 11.4f, 22, 5, shadow: 10); Thing("bench", -3.4f, 11.4f, 22, 5, shadow: 10);
        var cat = new Prop
        {
            Frames = Art.Anim["cat"], Fps = 1.2f, X = (ox - 11.4f) * TS, Y = (oy + 8.7f) * TS, DrawX = (ox - 11.4f) * TS - 8, DrawY = (oy + 8.7f) * TS - 13, Sort = (oy + 8.7f) * TS,
            Kind = "cat", Interact = "cat", Prompt = "Pet Biscuit", InteractPos = new Vector2((ox - 11.4f) * TS, (oy + 8.7f) * TS - 4), ShadowW = 6,
        };
        Props.Add(cat);
        var wd = Docks[0];
        AddNpc("tobias", wd.NpcPos.X, wd.NpcPos.Y); AddSmall("barrel", wd.BarrelPos.X, wd.BarrelPos.Y, 12, 6, shadow: 6);
        Thing("nets", 9.4f, 16, 34, 5, shadow: 14); Thing("crate", 12, 16, 12, 8, shadow: 6); Thing("anchor", -1.2f, 16, 12, 5, shadow: 6);
        // the farm
        var mill = Build("mill", 26, 2.6f, 40, 16); mill.Kind = "mill";
        At("olive", 22, 6.9f); Basket("item:luck_tea", 20.2f, 7.8f);
        foreach (var (x, y) in new[] { (28f, 12f), (25f, 13f), (30f, 5f) }) M("haybale", x, y, 20, 8, shadow: 11);
        M("scarecrow", 23, 11, 6, 4, shadow: 6);
        foreach (var (x, y) in new[] { (20, 11), (20, 13), (25, 10) }) M("crops", x, y, 0, 0);
        foreach (var (x, y) in new[] { (5f, 0f), (-4.5f, 8f), (-18f, 11.5f), (15f, 4f), (-9f, 4f) }) M("flowerbed", x, y, 34, 7);
        // neighbours
        Who("nib", -2, 7); Who("wren", -7.5f, -1.5f); Thing("easel", -8.2f, -0.4f, 8, 4, "deco", shadow: 5); Who("bram", 17, 10);
        // up in the hills
        Thing("altar", 1, -15, 18, 6, "altar", "altar", "Enchant rod", shadow: 10);
        Loot(14, -24, "willow_peak");
        Niche("cascade", -13.5f, Falls[0].top.Y / TS + 1.9f - oy);
        var bury = BehindTree("oak", (int)ox - 22, (int)oy - 12);
        AddSmall("mound", bury.X, bury.Y, 0, 0, "chest", "chest", "Dig", "driftwood").Reach = 12;
        Beside(shop, 1, "g_willow");
    }

    void DressMarsh()
    {
        On("marsh");
        Build("shack", -10, 8.6f); Who("fen", -6, 8); Basket("bait:glow", -6.6f, 10.8f);
        Post(21, 5.6f, "marsh"); Lamp(-2.8f, 4.6f);
        var g = BehindTree("willow", (int)ox + 20, (int)oy - 5); HideGnome(g.X + 9, g.Y, "g_marsh");
        Loot(-16, -13, "marsh_chest"); Who("moss", 3, 8);
        // Rusty buys what nobody else wants
        M("junkpile", 15, 12, 40, 12, shadow: 18); Who("rusty", 12, 11); M("junkpile2", 10, 13, 26, 8, shadow: 12);
        foreach (var (x, y, v) in new[] { (-19, -7, ""), (14, -6, "2"), (-22, 10, "2"), (10, 8, ""), (-5, 14, ""), (-14, -15, "2"), (22, -2, ""), (-3, -1, "2") }) Glowing(M("bigshroom" + v, x, y, 12, 6, shadow: 12), 23, 10, v == "" ? 34 : 44, v == "" ? "ff9a70" : "90b0ff");
        // the hollow one
        var hollow = Build("hollowshroom", -22, 0, 30, 12); Glowing(hollow, 32, 52, 30, "a0e0ff"); Niche("spore", -22, 0.45f);
        Find("lamp_off", "marsh_lamp", "Light the lamp", 4, 3, (-15, -1), (16, -4), (8, 15));
    }

    void DressCoral()
    {
        On("coral");
        var tiki = Build("tiki", 9.5f, 7.6f, 66, 18); Who("nalu", 6, 9.4f); Beside(tiki, 1, "g_coral");
        Basket("bait:reef", 13, 8); Basket("item:firework", 14.4f, 8);
        Neon(Build("arcade", -12.5f, 4.2f)); At("dot", -9, 5.2f); Build("juicebar", -5.2f, 0.6f, 44, 12);
        var casino = Build("casino", 0.5f, -2.4f, 104, 30); Neon(casino); Reserve(new Rectangle(casino.DrawX, casino.DrawY, casino.Width, casino.Height), 0); At("vera", 5.4f, -1.9f, Dir.Left); At("coco", -2.6f, 1.2f, Dir.Left);
        Post(5, 10.6f, "coral"); Who("kiki", -3, 8);
        Loot(22, -9, "coral_chest"); Find("necklace", "necklace", "Pick up", 0, 0, (-24, 8));
        foreach (var (x, y) in new[] { (-9, 11), (12, 13), (22, 3), (-20, 12), (8, 13) }) M("parasol", x, y, 8, 4);
        foreach (var (x, y) in new[] { (-10, 12), (13, 14), (21, 4) }) M("towel", x, y, 0, 0);
        M("surfboards", 16, 6, 30, 6); M("sandcastle", -16, 13, 28, 8); M("sandcastle", 18, 12, 28, 8);
        Chest((int)ox + 5, (int)oy + 27, "sandbar");
    }

    void DressLantern()
    {
        On("lantern");
        Build("pagoda", 0, -14, 72, 30); foreach (float y in new[] { -4.6f, 1.6f, 14.4f }) Gate(ox * TS, (oy + y) * TS);
        Build("teahouse", 12, 6.2f); Who("hana", 8, 7); Basket("bait:mochi", 8.4f, 9.8f); Basket("item:luck_tea", 9.9f, 9.8f);
        Neon(Build("arcade2", -12, 7.6f)); At("momo", -8.4f, 8.2f); Who("taro", -4, 12, Dir.Up);
        foreach (float y in new[] { -6f, -2.6f, 0.4f, 3.2f, 12f, 15.6f }) foreach (float d in new[] { -2f, 2f }) if (IsLand((int)(ox + d), (int)(oy + y)) && Flat((int)(ox + d), (int)(oy + y))) LanternPost((ox + d) * TS, (oy + y) * TS);
        foreach (var (x, y) in new[] { (-20, -1), (-10, -1), (12, -2), (22, 1), (-10, -14), (10, -14) }) Glowing(M("stone_lantern", x, y, 10, 5, shadow: 6), 9, 12, 40, "ffc880");
        Post(3.4f, 15.4f, "lantern"); Loot(-12, -17, "lantern_chest");
        Find("stone_lantern", "spirit_lantern", "Light the lantern", 10, 5, (-21, 3), (19, 8), (-9, 14), (8, -17));
        M("picnic", 15, 11, 0, 0); M("picnic", -18, 11, 0, 0);
    }

    void DressFrost()
    {
        On("frost");
        // nothing grows on the mountain, at its foot or behind its path
        for (int y = -30; y <= -2; y++) for (int x = -5; x <= 19; x++) if (y >= -7 && x is >= -4 and <= 17 || Peak.Covers((ox + x) * TS + 8, (oy + y) * TS + 8) || Peak.Covers((ox + x) * TS + 8, (oy + y) * TS + 24)) { Reserved.Add(I((int)ox + x, (int)oy + y)); occupied.Add(I((int)ox + x, (int)oy + y)); }
        Peak.Raise(); Props.Add(Peak.Lips); Props.Add(Peak.Body);
        void Up(Prop p) { p.Sort = Peak.SortFor(p.X, p.Y) ?? p.Sort; p.Solid = null; }
        Vector2 a = Peak.Ledge(2, 0.5f), top = Peak.Summit;
        Up(AddSmall("chest", a.X, a.Y, 0, 0, "chest", "chest", "Open chest", "goldworm"));
        foreach (var (t, k) in new[] { (0, 0.3f), (0, 0.85f), (1, 0.15f), (2, 0.8f), (3, 0.3f), (4, 0.7f) }) { var q = Peak.Ledge(t, k); var l = AddSmall("lantern", q.X, q.Y - 4, 0, 0, "lantern"); l.LightList.Add(new LightSpec { Dx = 5, Dy = 5, R = 40, C = new Color(255, 190, 120, 255) }); Up(l); }
        var tent = AddSmall("summit_tent", top.X - 17, top.Y - 1, 0, 0, "deco"); Up(tent); Glowing(tent, 14, 14, 34, "ffb060");
        var flag = AddSmall("summit_flag", top.X + 22, top.Y - 5, 0, 0, "deco"); Up(flag);
        AddNpc("edda", top.X + 3, top.Y);
        // the quick way down
        var sled = AddSmall("sled", top.X + 13, top.Y + 6, 0, 0, "sled", "sled", "Slide down"); sled.Reach = 22; Up(sled);

        Build("hut", -15, 3); Who("yuki", -11, 4.6f); Basket("bait:frostgrub", -10, 2.2f);
        Build("smokehouse", 5, 12.5f, 44, 16); At("greta", 8, 13.3f);
        var g = BehindTree("snowpine", (int)ox + 25, (int)oy + 13); HideGnome(g.X - 4, g.Y + 3, "g_frost");
        Post(-1.6f, 16.6f, "frost"); Who("sven", 20, 13);
        Glowing(M("igloo", 25, 5, 50, 22, margin: 1), 41, 36, 40, "ffb868");
        foreach (var (x, y) in new[] { (21, 4), (-10, 10), (-20, 8), (-1, 8) }) M("snowman", x, y, 16, 7, shadow: 9);
        foreach (var (x, y) in new[] { (-24, 3), (24, -4), (-11, -8), (22, -14) }) Glowing(M("crystal_blue", x, y, 12, 6, "glow", 7), 10, 10, 46, "90c8ff");
        Loot(-21, -14, "frost_shelf");
    }

    void DressHollow()
    {
        On("hollow");
        Build("witchhut", 10, -12.6f, 54); Who("willa", 14, -11); Basket("bait:gravemoss", 5, -12.2f); Basket("item:gold_brew", 3.4f, -12.4f);
        Glowing(M("cauldron", 7, -13, 16, 7, shadow: 9), 12, 8, 46, "70f0a0", true);
        Build("wreck", -18, 10.1f, 128, 26); Who("bones", -13, 11.4f);
        for (int k = 0; k < 16; k++) M("grave" + k * 7 % 3, 7 + k % 5 * 2.2f, 4.6f + k / 5 * 2.2f, 12, 5, shadow: 6);
        for (int k = 0; k < 8; k++) Glowing(M("pumpkin", 14 + k * 5 % 6, -3 + k * 3 % 4, 11, 6, shadow: 6), 8, 8, 26, "ffa040", true);
        foreach (var (x, y) in new[] { (-5.6f, 7f), (2.6f, 13f), (3, -1.4f), (-12, 12.4f), (8, 1), (12, -13) }) { var (fx, fy) = FreeSpot((int)(ox + x), (int)(oy + y)); Glowing(AddSmall("lamp_on", fx * TS + 8, fy * TS + 13, 4, 3, "lantern", shadow: 4), 5, 5, 52, "80f0c8"); }
        Post(2.4f, 11, "hollow"); Loot(19, -14, "hollow_chest");
        Find("log_page", "log_page", "Pick up", 0, 0, (-26, 6), (-8, -9), (20, -8), (8, 14));
    }

    void DressEmber()
    {
        On("ember");
        var forge = Build("forge", -15, 1.1f); Who("cinder", -11, 2.4f); Beside(forge, 1, "g_ember"); Basket("bait:magmagrub", -10, 0.8f);
        Post(-20, 6.4f, "ember"); Loot(12, -17, "ember_chest"); Who("ash", -2, 15.4f);
        foreach (var (x, y) in new[] { (0f, -2f), (6f, -2f), (-15f, 11f), (-3.5f, 9.6f) }) LavaLights.Add(new Vector2((ox + x) * TS, (oy + y) * TS));
        Niche("obsidian", -6.6f, 8.6f);
        Glowing(M("dragonskull", -14, 16, 54, 14, margin: 1), 42, 25, 36, "ff8030", true); M("ribs", -5, 18, 70, 8); M("ribs", 5, 18, 70, 8);
        foreach (var (x, y, v) in new[] { (-21, 0, ""), (20, 4, "2"), (17, 10, ""), (-20, 12, "2"), (22, -10, ""), (-11, -7, "2"), (12, 15, ""), (2, -18, "2") }) Glowing(M("obsidian" + v, x, y, 24, 8, shadow: 13), 17, 30, 34, "ff6a30");
        foreach (var (x, y) in new[] { (-18, 8), (4, 16), (19, 0), (16, 6), (-6, -5), (14, -18) }) { var v = M("vent", x, y, 22, 8, "vent", 12); Glowing(v, 15, 41, 40, "ff8030", true); if (v != null) v.Fades = false; }
    }

    void DressStarfall()
    {
        On("starfall");
        float lx = (int)((ox + 2) * TS), ly = (int)((oy - 14.6f) * TS);
        var lh = new Prop
        {
            Tex = Art.T["lighthouse"], X = lx, Y = ly, DrawX = lx - 26, DrawY = ly - 122, Sort = ly, Solid = new Rectangle(lx - 16, ly - 14, 32, 14), Kind = "lighthouse",
            Interact = "lighthouse", Prompt = "Look at lighthouse", InteractPos = new Vector2(lx, ly - 2), ShadowW = 14, Fades = true,
        };
        Props.Add(lh); Reserve(lh.Solid.Value, 1); occupied.Add(I((int)(lx / TS), (int)(ly / TS) - 1));
        LighthouseTop = new Vector2(lh.DrawX + 26, lh.DrawY + 24);
        HideGnome(lh.X + 9, lh.Solid.Value.Y - 4, "g_starfall");
        Who("orla", 6, -13);
        var (tx, ty) = FreeSpot((int)ox + 19, (int)oy + 9);
        var tent = AddSmall("tent", tx * TS + 8, ty * TS + 14, 30, 10, "tent"); tent.Hidden = true; tent.NightOnly = true;
        tent.LightList.Add(new LightSpec { Dx = 22, Dy = 30, R = 40, C = new Color(180, 170, 255, 255) });
        NpcNear("moon", tx - 2, ty + 1).NightOnly = true;
        Loot(-19, 10, "starfall_chest"); Who("lumi", -12, 13);
        Glowing(Build("observatory", 17.5f, -1.6f, 50, 24), 23, 66, 28, "ffc878");
        foreach (var (x, y) in new[] { (-4, 13), (19, 13), (-20, 2), (21, 3), (-12, -16), (11, -16), (-18, -8) }) Glowing(M("floatstone", x, y, 16, 6, "float", 10), 22, 10, 44, "b090ff");
        Find("star_stone", "star_stone", "Read the stone", 10, 4, (-21, -3), (13, -10), (7, 15));
        Lamp(-2.2f, 16.4f);
    }

    void DressThalassa()
    {
        On("thalassa");
        Build("temple", 0, -12.4f, 106, 34); Who("thalia", 6, -4); Who("atlas", 13, 8); Basket("bait:pearl", 8.6f, -3);
        Glowing(M("colossus", 16, -3, 62, 18), 38, 20, 36, "80f0ff");
        foreach (var (x, y, v) in new[] { (-12, -1, 0), (-12, 5, 1), (-10, 10, 0), (11, -1, 0), (10, 11, 1), (0, 13, 2), (-18, 6, 2), (-6, -5, 0), (6, -7, 1), (-21, 2, 0), (18, 11, 2) }) M("column" + v, x, y, v == 2 ? 34 : 14, 7, shadow: v == 2 ? 14 : 8);
        M("arch", -17, 11, 0, 0); M("arch", 14, 14, 0, 0);
        foreach (var (x, y) in new[] { (-7, 0), (7, 0), (-6, 11), (8, 10), (-14, -8), (14, -9) }) M("amphora", x, y, 9, 5, shadow: 5);
        foreach (var (x, y) in new[] { (-10, 2), (10, 2), (-10, 8), (10, 8), (-3, -5), (3, -5) }) Glowing(M("crystal_blue2", x, y, 9, 5, "glow", 6), 10, 12, 44, "70e0ff");
        Post(18.4f, 7.6f, "thalassa"); Loot(-14, -15, "thalassa_chest");
        Find("tide_rune", "tide_rune", "Touch the rune", 14, 5, (-20, 8), (17, -10), (2, 15), (-11, -16));
    }

    void DressSmall()
    {
        On("castaway");
        M("shipwrecked", -2, 0, 40, 12); Who("robin", 2, 1); Niche("castaway", -2.4f, -1.9f); Loot(-4, 2, "castaway_chest");
        On("gnome"); Who("gnomeking", 0, 0);
        On("duck"); Thing("duck_statue", 0.5f, 0.9f, 22, 8, "duck", "duck", "Say hello to the duck", shadow: 14);
    }
}

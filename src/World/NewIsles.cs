using System.Numerics;
using Raylib_cs;

namespace Driftwood;

/// <summary>A wall of wild weather around an island. It stays until the story clears the way.</summary>
public sealed class Seal
{
    public string Id, Opens, Kind, Helper;     // region (or "trench"), the quest that clears it, how it looks, who to see
    public string Title, Says;
    public float Cx, Cy, Rx, Ry;               // in pixels
    public float Reach(float x, float y) { float dx = (x - Cx) / Rx, dy = (y - Cy) / Ry; return MathF.Sqrt(dx * dx + dy * dy); }
}

/// <summary>The later islands, and the landmarks that give every island its own character.</summary>
public sealed partial class World
{
    static Seal S(string id, float cx, float cy, float rx, float ry, string kind, string opens, string helper, string title, string says) =>
        new() { Id = id, Cx = cx * TS, Cy = cy * TS, Rx = rx * TS, Ry = ry * TS, Kind = kind, Opens = opens, Helper = helper, Title = title, Says = says };

    /// <summary>In the order they open.</summary>
    public static readonly List<Seal> Seals = new()
    {
        S("coral", 157, 176, 27, 22, "current", "marsh_light", "fen", "Coral Cay", "The wild currents have calmed."),
        S("lantern", 170, 107, 26, 22, "mist", "reef_song", "nalu", "Lantern Isle", "Little lights shine through the mist."),
        S("frost", 175, 34, 30, 25, "ice", "paper_lights", "hana", "Frostpine", "The pack ice has broken up."),
        S("hollow", 108, 41, 25, 21, "ghost", "frozen_glow", "yuki", "Hollow Reach", "The ghost fog lets you through."),
        S("ember", 241, 133, 27, 23, "ash", "last_voyage", "bones", "Ember Rock", "The ash storm has burned out."),
        S("starfall", 41, 37, 26, 23, "star", "ember_heart", "cinder", "Starfall Atoll", "The star veil parts for you."),
        S("trench", 253, 66, 23, 20, "maelstrom", "the_lighthouse", "orla", "Abyss Trench", "The lighthouse stills the maelstrom."),
        S("thalassa", 24, 103, 23, 21, "tide", "starfall", "orla", "Old Thalassa", "A sunken city rises from the sea!"),
    };
    public static readonly Dictionary<string, Seal> SealById = Seals.ToDictionary(s => s.Id);

    readonly List<Rectangle> extraSolids = new();

    // ------------------------------------------------------------------ land
    void GenNewIsles()
    {
        int la = RegionIndex("lantern"), ho = RegionIndex("hollow"), th = RegionIndex("thalassa");
        // Lantern Isle
        Blob(170, 108, 15, 10.5f, Tl.Blossom, la, 0.1f, seed: 71); Blob(170, 98, 13, 7.5f, Tl.Blossom, la, 0.08f, seed: 72);
        Rim(la, Tl.Blossom, Tl.Sand);
        // Hollow Reach: a crooked crescent
        Blob(108, 42, 15, 10.5f, Tl.Gloom, ho, 0.2f, seed: 73); Blob(112, 34, 11, 7, Tl.Gloom, ho, 0.12f, seed: 74); Blob(96, 47, 8, 6, Tl.Gloom, ho, 0.12f, seed: 75);
        // Old Thalassa
        Blob(24, 105, 14, 10, Tl.SeaGrass, th, 0.08f, seed: 76); Blob(24, 95, 12.5f, 7.5f, Tl.SeaGrass, th, 0.07f, seed: 77);
        Rim(th, Tl.SeaGrass, Tl.WhiteSand);
        for (int i = 0; i < T.Length; i++) if (T[i] == Tl.Grass && Reg[i] == RegionIndex("coral")) T[i] = Tl.Tropic;

        // pools
        Blob(160.5f, 108, 3.6f, 2.4f, Tl.SpringW, 0, 0.12f, new[] { Tl.Blossom }, 81); Blob(179.5f, 105.5f, 3.2f, 2.1f, Tl.SpringW, 0, 0.12f, new[] { Tl.Blossom }, 82);
        Blob(116.5f, 47, 3.4f, 2.2f, Tl.GhostW, 0, 0.16f, new[] { Tl.Gloom }, 83); Blob(102.5f, 38.5f, 2.6f, 1.8f, Tl.GhostW, 0, 0.16f, new[] { Tl.Gloom }, 84);
        Blob(24, 105.5f, 8.5f, 5.2f, Tl.Marble, 0, 0.04f, new[] { Tl.SeaGrass }, 85); Blob(24, 106, 4.6f, 2.5f, Tl.RuinW, 0, 0.02f, new[] { Tl.Marble }, 86); Blob(13.5f, 101, 2.4f, 1.7f, Tl.RuinW, 0, 0.1f, new[] { Tl.SeaGrass }, 87);

        // hills
        Raise(170, 96.5f, 9.5f, 3.8f, 1, 91); Raise(112, 32.5f, 8, 3.6f, 1, 92); Raise(24, 94, 9.5f, 3.8f, 1, 93);
        SmoothHills();
        AddStair(169, 98, 1); AddStair(111, 34, 1); AddStair(23, 95, 1);

        // paths and piers
        Fill(169, StairFoot(169) + 1, 170, 119, Tl.Path, new[] { Tl.Blossom, Tl.Sand });
        Fill(111, StairFoot(111) + 1, 112, 44, Tl.Path, new[] { Tl.Gloom }); Fill(107, 44, 112, 45, Tl.Path, new[] { Tl.Gloom }); Fill(107, 45, 108, 54, Tl.Path, new[] { Tl.Gloom });
        Fill(23, StairFoot(23) + 1, 24, 102, Tl.Marble, new[] { Tl.SeaGrass }); Fill(32, 105, 40, 106, Tl.Marble, new[] { Tl.SeaGrass, Tl.WhiteSand });
        MakeDock("lantern", 169, 112, 0, 1, 6); MakeDock("hollow", 107, 47, 0, 1, 6); MakeDock("thalassa", 32, 105, 1, 0, 6);
    }

    int StairFoot(int x) => Stairs.First(s => s.X == x).Y + 1;

    // ------------------------------------------------------------------ landmarks
    /// <summary>The closest open, level patch of wTiles x hTiles whose bottom middle is near (tx, ty).</summary>
    (int x, int y)? OpenPatch(int tx, int ty, int wt, int ht, int maxR = 16)
    {
        (int, int)? best = null; float bd = 1e9f;
        for (int y = ty - maxR; y <= ty + maxR; y++)
            for (int x = tx - maxR; x <= tx + maxR; x++)
            {
                float d = (x - tx) * (x - tx) + (y - ty) * (y - ty);
                if (d >= bd) continue;
                bool ok = true;
                for (int dy = 0; dy < ht && ok; dy++)
                    for (int dx = 0; dx < wt && ok; dx++)
                    {
                        int qx = x - wt / 2 + dx, qy = y - ht + 1 + dy;
                        ok = IsLand(qx, qy) && Flat(qx, qy) && T[I(qx, qy)] != Tl.Path && !occupied.Contains(I(qx, qy)) && !Reserved.Contains(I(qx, qy));
                    }
                if (ok) { bd = d; best = (x, y); }
            }
        return best;
    }

    static readonly Dictionary<string, (float x, float y, float r, string c)[]> BuildingLights = new()
    {
        ["shop"] = new[] { (21f, 59f, 34f, ""), (59, 60, 30, "") }, ["cottage"] = new[] { (21f, 61f, 32f, ""), (60, 61, 32, ""), (54, 33, 22, "") },
        ["hut"] = new[] { (20f, 62f, 34f, ""), (60, 62, 34, "") }, ["forge"] = new[] { (24f, 74f, 56f, "ff9a50"), (63, 66, 24, "") }, ["shack"] = new[] { (21f, 57f, 30f, ""), (58, 57, 30, ""), (72, 55, 34, "") },
        ["tiki"] = new[] { (40f, 46f, 56f, "ffb070") }, ["pagoda"] = new[] { (24f, 99f, 36f, ""), (64, 99, 36, ""), (33, 63, 24, ""), (54, 63, 24, ""), (44, 35, 22, ""), (4, 90, 22, "ff9a60"), (84, 90, 22, "ff9a60") },
        ["teahouse"] = new[] { (8f, 45f, 34f, "ff9060"), (70, 45, 34, "ff9060"), (21, 54, 30, ""), (58, 54, 30, "") }, ["witchhut"] = new[] { (23f, 76f, 26f, ""), (56, 76, 26, ""), (40, 49, 36, "90f0a0"), (24, 92, 24, "ffb050") },
        ["wreck"] = new[] { (98f, 97f, 46f, "60e8c8"), (64, 92, 22, "60e8c8"), (46, 92, 22, "60e8c8"), (28, 92, 22, "60e8c8"), (18, 67, 20, ""), (31, 67, 20, "") },
        ["temple"] = new[] { (62f, 60f, 74f, "70e8f0"), (62, 21, 30, "ffe090") }, ["mill"] = new[] { (32f, 54f, 26f, "") }, ["observatory"] = new[] { (23f, 66f, 28f, ""), (56, 66, 28, "") }, ["igloo"] = new[] { (41f, 36f, 36f, "ffb868") },
    };

    /// <summary>Puts a building with the middle of its doorstep at a spot (in pixels).</summary>
    Prop House(string tex, float footX, float footY, int solidW = 0, int solidH = 30)
    {
        var t = Art.T[tex];
        if (solidW == 0) solidW = t.Width - 18;
        int x = (int)(footX - t.Width / 2f), y = (int)(footY - t.Height + 2);
        var lights = BuildingLights.TryGetValue(tex, out var l) ? l.Select(q => new LightSpec { Dx = q.x, Dy = q.y, R = q.r, C = q.c == "" ? new Color(255, 200, 120, 255) : Pal.Hex(q.c), Flicker = tex == "forge" && q.r > 50 }).ToList() : null;
        var p = AddBuilding(tex, x, y, ((t.Width - solidW) / 2f, t.Height - 1 - solidH, solidW, solidH - 2), lights);
        p.Fades = true;
        var s = p.Solid.Value;
        for (int ty = (int)s.Y / TS; ty <= (int)(s.Y + s.Height) / TS; ty++) for (int tx = (int)s.X / TS; tx <= (int)(s.X + s.Width) / TS; tx++) occupied.Add(I(tx, ty));
        return p;
    }

    /// <summary>A landmark near a tile, if there's room for it.</summary>
    Prop Mark(string tex, int tx, int ty, int solidW, int solidH, string kind = "deco", float shadow = 0, int margin = 0)
    {
        var t = Art.T.TryGetValue(tex, out var q) ? q : Art.Anim[tex][0];
        int wt = Math.Max(1, (Math.Max(solidW, 10) + 15) / 16) + margin, ht = Math.Max(1, (solidH + 15) / 16) + (margin > 0 ? 1 : 0);
        if (OpenPatch(tx, ty, wt, ht) is not var (x, y)) return null;
        float fx = x * TS + (wt % 2 == 0 ? 0 : 8), fy = y * TS + 12;
        var p = new Prop
        {
            Tex = t, X = fx, Y = fy, DrawX = (int)(fx - t.Width / 2f), DrawY = (int)(fy - t.Height + 2), Sort = fy, Kind = kind, ShadowW = shadow, InteractPos = new Vector2(fx, fy - 4),
            Solid = solidW > 0 ? new Rectangle(fx - solidW / 2f, fy - solidH, solidW, solidH) : null, Fades = t.Height > 44,
        };
        if (Art.Anim.TryGetValue(tex, out var fr)) { p.Frames = fr; p.Fps = 7; }
        Props.Add(p);
        for (int dy = 0; dy < ht; dy++) for (int dx = 0; dx < wt; dx++) { Reserved.Add(I(x - wt / 2 + dx, y - dy)); occupied.Add(I(x - wt / 2 + dx, y - dy)); }
        return p;
    }

    static void Glowing(Prop p, float dx, float dy, float r, string c, bool flicker = false) => p?.LightList.Add(new LightSpec { Dx = dx, Dy = dy, R = r, C = Pal.Hex(c), Flicker = flicker });

    void LanternPost(float fx, float fy) => Glowing(AddSmall("paper_lantern", fx, fy, 5, 3, "lantern", shadow: 4), 12, 14, 50, "ff9a60");

    /// <summary>A gate you can walk through: only its two posts are solid.</summary>
    void Gate(float fx, float fy)
    {
        var p = AddSmall("torii", fx, fy, 0, 0, "deco"); p.Fades = true;
        extraSolids.Add(new Rectangle(fx - 22, fy - 5, 7, 5)); extraSolids.Add(new Rectangle(fx + 15, fy - 5, 7, 5));
    }

    void DressIsles()
    {
        // ---------------- Lantern Isle: a festival that never quite ends
        var pg = House("pagoda", 170 * TS, 96 * TS + 4, 72, 30);
        float px = 170 * TS; int foot = StairFoot(169);
        Gate(px, (foot + 2) * TS); Gate(px, 112 * TS);
        House("teahouse", 177 * TS, 112 * TS); NpcNear("hana", 177, 113); NpcNear("taro", 162, 111, Dir.Up);
        foreach (int y in new[] { foot + 1, foot + 5, foot + 9 }) foreach (float d in new[] { -27f, 27f }) if (IsLand((int)((px + d) / TS), y)) LanternPost(px + d, y * TS + 10);
        foreach (var (x, y) in new[] { (157, 106), (164, 106), (176, 103), (183, 107), (163, 96), (177, 96) }) Glowing(Mark("stone_lantern", x, y, 10, 5, shadow: 6), 9, 12, 40, "ffc880");
        Sign(Px(FreeSpot(172, 116).x, 0).X, Px(0, FreeSpot(172, 116).y).Y, "lantern");
        Chest(160, 100, "lantern_chest");
        Hunts("stone_lantern", "spirit_lantern", "Light the lantern", 10, 5, (158, 101), (181, 110), (164, 114), (175, 94));

        // ---------------- Hollow Reach: a graveyard of ships
        House("witchhut", 112 * TS + 8, 32 * TS + 12, 54); NpcNear("willa", 116, 34);
        Glowing(Mark("cauldron", 107, 33, 16, 7, shadow: 9), 12, 8, 46, "70f0a0", true);
        var wreck = House("wreck", 97 * TS, 48 * TS, 128, 26); NpcNear("bones", 98, 50);
        for (int k = 0; k < 14; k++) Mark("grave" + (k * 7 % 3), 101 + k % 5 * 2, 41 + k / 5 * 2, 12, 5, shadow: 6);
        for (int k = 0; k < 8; k++) Glowing(Mark("pumpkin", 118 + k * 5 % 6, 40 + k * 3 % 5, 11, 6, shadow: 6), 8, 8, 26, "ffa040", true);
        foreach (var (x, y) in new[] { (105, 47), (110, 47), (114, 40), (109, 37) }) { var (fx, fy) = FreeSpot(x, y); var l = AddSmall("lamp_on", fx * TS + 8, fy * TS + 13, 4, 3, "lantern", shadow: 4); Glowing(l, 5, 5, 52, "80f0c8"); }
        Sign(Px(FreeSpot(105, 50).x, 0).X, Px(0, FreeSpot(105, 50).y).Y, "hollow");
        Chest(120, 36, "hollow_chest");
        Hunts("log_page", "log_page", "Pick up", 0, 0, (93, 46), (104, 41), (118, 33), (113, 50));

        // ---------------- Old Thalassa: risen from the sea
        House("temple", 24 * TS, 94 * TS + 4, 106, 34);
        NpcNear("thalia", 27, 101); NpcNear("atlas", 31, 108);
        var col = Mark("colossus", 33, 102, 62, 18, shadow: 0); Glowing(col, 38, 20, 36, "80f0ff");
        foreach (var (x, y, v) in new[] { (17, 102, 0), (17, 106, 1), (18, 110, 0), (30, 101, 0), (30, 110, 1), (24, 111, 2), (14, 105, 2), (20, 99, 0), (28, 99, 1), (11, 104, 0) }) Mark("column" + v, x, y, v == 2 ? 34 : 14, 7, shadow: v == 2 ? 14 : 8);
        Mark("arch", 13, 108, 0, 0, shadow: 0); Mark("arch", 33, 111, 0, 0);
        foreach (var (x, y) in new[] { (20, 103), (28, 103), (21, 109), (29, 107), (16, 98), (32, 98) }) Mark("amphora", x, y, 9, 5, shadow: 5);
        foreach (var (x, y) in new[] { (18, 104), (30, 104), (18, 108), (30, 108), (22, 101), (25, 101) }) { var c = Mark("crystal_blue2", x, y, 9, 5, "glow", 6); Glowing(c, 10, 12, 44, "70e0ff"); }
        Sign(Px(FreeSpot(35, 107).x, 0).X, Px(0, FreeSpot(35, 107).y).Y, "thalassa");
        Chest(11, 98, "thalassa_chest");
        Hunts("tide_rune", "tide_rune", "Touch the rune", 14, 5, (12, 106), (34, 98), (24, 113), (16, 94));

        // ---------------- Willowmere: a farm, a windmill and gardens
        var mill = Mark("mill", 110, 106, 40, 16, "mill", margin: 1); if (mill != null) { mill.Sort = mill.Y; Glowing(mill, 32, 54, 26, "ffc878"); }
        foreach (var (x, y) in new[] { (106, 109), (108, 111), (113, 110) }) Mark("haybale", x, y, 20, 8, shadow: 11);
        Mark("scarecrow", 111, 107, 6, 4, shadow: 6);
        foreach (var (x, y) in new[] { (87, 112), (93, 114), (100, 110), (90, 109), (104, 108) }) Mark("flowerbed", x, y, 34, 7);
        Mark("nets", 96, 119, 34, 5, shadow: 14);
        // ---------------- Mossy Marsh: giant mushrooms
        foreach (var (x, y, v) in new[] { (29, 161, ""), (44, 160, "2"), (33, 170, "2"), (47, 171, ""), (25, 168, ""), (39, 155, "2") }) Glowing(Mark("bigshroom" + v, x, y, 12, 6, shadow: 12), 23, 10, v == "" ? 34 : 44, v == "" ? "ff9a70" : "90b0ff");
        // ---------------- Coral Cay: beach life
        foreach (var (x, y) in new[] { (148, 181), (165, 182), (170, 175) }) Mark("parasol", x, y, 8, 4);
        Mark("surfboards", 152, 172, 30, 6); Mark("sandcastle", 160, 183, 28, 8); Mark("sandcastle", 145, 177, 28, 8);
        // ---------------- Frostpine: snow people
        Glowing(Mark("igloo", 184, 47, 50, 22, margin: 1), 41, 36, 40, "ffb868"); foreach (var (x, y) in new[] { (181, 49), (168, 46), (160, 42), (187, 36) }) Mark("snowman", x, y, 16, 7, shadow: 9);
        foreach (var (x, y) in new[] { (165, 35), (190, 40), (178, 33) }) { var c = Mark("crystal_blue", x, y, 12, 6, "glow", 7); Glowing(c, 10, 10, 46, "90c8ff"); }
        // ---------------- Ember Rock: the bones of something enormous
        Glowing(Mark("dragonskull", 234, 143, 54, 14, margin: 1), 42, 25, 36, "ff8030", true); Mark("ribs", 241, 146, 70, 8); Mark("ribs", 250, 143, 70, 8);
        foreach (var (x, y, v) in new[] { (229, 132, ""), (252, 130, "2"), (248, 140, ""), (233, 148, "2"), (254, 125, ""), (227, 139, "2"), (245, 149, "") }) Glowing(Mark("obsidian" + v, x, y, 24, 8, shadow: 13), 17, 30, 34, "ff6a30");
        foreach (var (x, y) in new[] { (231, 137), (238, 148), (250, 136), (246, 127), (236, 127) }) { var v = Mark("vent", x, y, 22, 8, "vent", 12); Glowing(v, 15, 41, 40, "ff8030", true); if (v != null) v.Fades = false; }
        // ---------------- Starfall Atoll: watching the sky
        Glowing(Mark("observatory", 52, 29, 50, 24, margin: 1), 23, 66, 28, "ffc878");
        foreach (var (x, y) in new[] { (30, 33), (51, 46), (31, 46), (53, 36), (36, 25), (46, 25) }) { var f = Mark("floatstone", x, y, 16, 6, "float", 10); Glowing(f, 22, 10, 44, "b090ff"); }
    }

    /// <summary>Things to find for a quest, one near each spot.</summary>
    void Hunts(string tex, string group, string prompt, int solidW, int solidH, params (int x, int y)[] spots)
    {
        for (int k = 0; k < spots.Length; k++)
        {
            var (x, y) = FreeSpot(spots[k].x, spots[k].y); occupied.Add(I(x, y));
            var p = AddSmall(tex, x * TS + 8, y * TS + 13, solidW, solidH, "questobj", "questobj", prompt, group + "#" + k, solidW > 0 ? 6 : 0);
            p.Reach = 24;
        }
    }

    void Chest(int tx, int ty, string key) => SmallNear("chest", tx, ty, 14, 6, "chest", "chest", "Open chest", key, 8);
}

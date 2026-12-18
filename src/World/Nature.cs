using System.Numerics;
using Raylib_cs;

namespace Driftwood;

/// <summary>
/// Plants the islands. Slow noise decides where the woods, glades and meadows are; trees keep their distance from
/// each other, undergrowth gathers at their feet, rocks gather under cliffs and along the shore.
/// </summary>
public sealed partial class World
{
    readonly Dictionary<int, List<(Vector2 p, float r)>> planted = new();

    static int Cell(float x, float y) => (int)(y / 32) * 4096 + (int)(x / 32);

    bool Clear(Vector2 p, float r)
    {
        for (int dy = -2; dy <= 2; dy++)
            for (int dx = -2; dx <= 2; dx++)
                if (planted.TryGetValue(Cell(p.X + dx * 32, p.Y + dy * 32), out var l))
                    foreach (var (q, qr) in l)
                    {
                        float ex = p.X - q.X, ey = (p.Y - q.Y) * 1.25f, d = r + qr;     // things in front of each other need less room
                        if (ex * ex + ey * ey < d * d) return false;
                    }
        return true;
    }

    void Mark(Vector2 p, float r)
    {
        int k = Cell(p.X, p.Y);
        if (!planted.TryGetValue(k, out var l)) planted[k] = l = new();
        l.Add((p, r));
    }

    /// <summary>A spot where something can grow: level, dry, and not kept free for people.</summary>
    bool Plantable(Vector2 p, int margin, bool paths = false)
    {
        int tx = (int)(p.X / TS), ty = (int)(p.Y / TS);
        if (!IsLand(tx, ty) || !Flat(tx, ty) || Reserved.Contains(I(tx, ty))) return false;
        for (int dy = -margin; dy <= margin; dy++)
            for (int dx = -margin; dx <= margin; dx++)
            {
                int x = tx + dx, y = ty + dy;
                if (!IsLand(x, y) || IsPath(x, y) && !paths) return false;
            }
        return TrailDist(p.X, p.Y) > 4 && Field(p.X - 5, p.Y) >= 0.6f && Field(p.X + 5, p.Y) >= 0.6f && Field(p.X, p.Y - 6) >= 0.6f;
    }

    Prop Plant(string tex, Vector2 p, float room, Rectangle? solid = null, string kind = "deco", float shadow = 0, float sway = 0)
    {
        var t = Art.T[tex];
        var prop = new Prop
        {
            Tex = t, X = p.X, Y = p.Y, DrawX = (int)p.X - t.Width / 2, DrawY = (int)p.Y - t.Height + 1, Sort = p.Y, Solid = solid, Kind = kind, ShadowW = shadow,
            Sway = sway, Flip = Util.Hash01((int)p.X, (int)p.Y, 81) > 0.5f, InteractPos = p,
        };
        Props.Add(prop);
        if (room > 0) Mark(p, room);
        return prop;
    }

    void PlantTree(string kind, Vector2 p, int v)
    {
        var t = Plant($"tree_{kind}{v}", p, v == 2 ? 12 : 16, new Rectangle(p.X - 5, p.Y - 6, 10, 7), "tree", v == 2 ? 11 : 16, v == 2 ? 1 : 1.6f);
        t.Fades = v != 2;
    }

    /// <summary>Trees are tall: none may grow right in front of something people need to see or use.</summary>
    bool ShopFront(Vector2 p)
    {
        foreach (var q in Props)
            if (q.Interact != null && q.Kind != "gnome" && q.Key != "driftwood" && q.Kind != "tree" || q.Kind is "building" or "lamp" or "bench" or "flowerbed")
                if (p.Y > q.Sort && p.Y < q.Sort + 62 && MathF.Abs(p.X - q.X) < 22 + q.Width * 0.4f) return true;
        foreach (var n in Npcs) if (p.Y > n.Y && p.Y < n.Y + 64 && MathF.Abs(p.X - n.X) < 34) return true;
        return false;
    }

    void PlaceNature()
    {
        var r = new Random(77);
        foreach (var p in Props) if (p.Sort < SeaH * TS) Mark(new Vector2(p.X, p.Sort), p.Kind is "building" or "mill" ? 26 : p.Kind == "mount" ? 0 : p.Kind == "gnome" || p.Key == "driftwood" ? 5 : p.Kind is "bulk" or "board" or "chest" or "niche" or "mirror" or "mailbox" ? 20 : 13);
        foreach (var n in Npcs) Mark(new Vector2(n.X, n.Y), 14);

        // candidate spots in random order, a few per tile
        var spots = new List<Vector2>();
        for (int y = 2; y < SeaH - 2; y++)
            for (int x = 2; x < W - 2; x++)
                if (IsLand(x, y)) for (int k = 0; k < 3; k++) spots.Add(new Vector2(x * TS + r.Next(16), y * TS + r.Next(16)));
        for (int i = spots.Count - 1; i > 0; i--) { int j = r.Next(i + 1); (spots[i], spots[j]) = (spots[j], spots[i]); }

        float Wood(Vector2 p) => Noise(p.X / 92f + 13, p.Y / 92f + 4) * 0.7f + Noise(p.X / 38f, p.Y / 38f + 50) * 0.3f;

        // 1) woods
        foreach (var p in spots)
        {
            int tx = (int)(p.X / TS), ty = (int)(p.Y / TS);
            byte t = T[I(tx, ty)];
            string reg = RegionAt(tx, ty);
            float w = Wood(p);
            var (kind, edge, loner) = (reg, t) switch
            {
                ("willow", Tl.Grass) => ("oak", 0.53f, 0.016),
                ("coral", Tl.Tropic) => ("palm", 0.50f, 0.03),
                ("lantern", Tl.Blossom) => ("sakura", 0.50f, 0.03),
                ("hollow", Tl.Gloom) => ("hollow", 0.55f, 0.02),
                ("thalassa", Tl.SeaGrass) => ("palm", 0.56f, 0.02),
                ("gnome", Tl.Grass) => ("apple", 0.30f, 0.05),
                ("castaway", Tl.Tropic) => ("palm", 0.30f, 0.06),
                ("frost", Tl.Snow) => ("snowpine", 0.49f, 0.02),
                ("marsh", Tl.Mud or Tl.Moss) => ("willow", 0.56f, 0.016),
                ("starfall", Tl.StarSand) => ("starpalm", 0.55f, 0.016),
                ("ember", Tl.Rock) => ("dead", 0.62f, 0.014),
                _ => (null, 9f, 0d),
            };
            if (kind == null || (w < edge && r.NextDouble() > loner)) continue;
            bool deep = w > edge + 0.07f;
            // winding trails run through every wood, and stairs and cave mouths keep a clearing
            if (MathF.Abs(Noise(p.X / 74f + 300, p.Y / 74f + 20) - 0.5f) < 0.055f) continue;
            if (Passes.Any(s => p.X > s.X - 30 && p.X < s.X + s.Width + 30 && p.Y > s.Y - 34 && p.Y < s.Y + s.Height + 62)) continue;
            float gap = deep ? 6 : 12;
            if (!Plantable(p, 1) || !Clear(p, 15 + gap) || ShopFront(p)) continue;
            if (kind == "oak")
            {
                // one kind of tree per grove: blossoms by the pond, an orchard in the east, autumn leaves on the hill
                float g = Noise(p.X / 150f + 70, p.Y / 150f + 9);
                kind = Hgt[I(tx, ty)] >= 2 ? "autumn" : Hgt[I(tx, ty)] == 1 && g > 0.55f ? "autumn" : g < 0.4f ? "blossom" : g > 0.62f ? "apple" : "oak";
                if (r.NextDouble() < 0.12) kind = "oak";
            }
            if (kind == "sakura") kind = Noise(p.X / 110f + 40, p.Y / 110f) > 0.6f ? "bamboo" : "blossom";
            if (kind == "hollow") kind = r.NextDouble() < 0.3 ? "dead" : "gloom";
            if (kind == "snowpine" && r.NextDouble() < 0.12) kind = "pine";
            int v = kind == "dead" ? r.Next(2) : deep ? r.Next(5) switch { 0 => 2, 1 or 2 => 1, _ => 0 } : r.Next(3) == 0 ? 0 : 2;
            PlantTree(kind, p, v);
        }

        // 2) rocks: at the foot of cliffs, on headlands, and a few on their own
        foreach (var p in spots)
        {
            int tx = (int)(p.X / TS), ty = (int)(p.Y / TS);
            byte t = T[I(tx, ty)];
            string stone = t switch { Tl.Grass or Tl.Tropic or Tl.Blossom or Tl.Gloom or Tl.SeaGrass => "grey", Tl.Sand or Tl.WhiteSand => "sand", Tl.Snow or Tl.Ice => "snow", Tl.Rock => "dark", Tl.Mud or Tl.Moss => "moss", Tl.StarSand => "star", _ => null };
            if (stone == null || !Plantable(p, 0)) continue;
            bool foot = Hgt[I(tx, ty - 3)] > Hgt[I(tx, ty)];
            float n = Noise(p.X / 44f + 200, p.Y / 44f);
            double chance = foot ? 0.16 : n > 0.74f ? 0.10 : 0.004;
            if (stone == "sand") chance *= 0.35;
            if (r.NextDouble() > chance) continue;
            double kind = r.NextDouble();
            if (kind < 0.22 && Clear(p, 20)) Plant("rock_big_" + stone, p, 15, new Rectangle(p.X - 12, p.Y - 9, 24, 9), "boulder", 13);
            else if (kind < 0.6 && Clear(p, 13)) Plant("rock_mid_" + stone, p, 9, new Rectangle(p.X - 7, p.Y - 6, 14, 6), "boulder", 8);
            else if (Clear(p, 6)) Plant("pebbles_" + stone, p, 5);
        }

        // 3) undergrowth, flowers and beach finds
        foreach (var p in spots)
        {
            int tx = (int)(p.X / TS), ty = (int)(p.Y / TS);
            byte t = T[I(tx, ty)];
            string reg = RegionAt(tx, ty);
            if (!Plantable(p, 0, true)) continue;
            float w = Wood(p), flower = Noise(p.X / 34f + 400, p.Y / 34f + 120), grass = Noise(p.X / 26f + 900, p.Y / 26f);
            double q = r.NextDouble();
            int v = r.Next(3);
            if (t == Tl.Gloom)
            {
                if (w > 0.48f && q < 0.05 && Clear(p, 8)) { var c = Plant(r.Next(2) == 0 ? "shroom" : "shroom2", p, 8, kind: "glow"); c.LightList.Add(new LightSpec { Dx = 10, Dy = 9, R = 30, C = new Color(90, 220, 190, 255) }); }
                else if (q is > 0.1 and < 0.106 && Clear(p, 18)) Plant(r.Next(2) == 0 ? "log" : "stump", p, 14, new Rectangle(p.X - 8, p.Y - 6, 16, 6), shadow: 9);
                else if (grass > 0.5f && q is > 0.2 and < 0.45 && Clear(p, 4)) Plant("tuft_gloom" + v, p, 3, sway: 1);
            }
            else if (t is Tl.Grass or Tl.Tropic or Tl.Blossom or Tl.SeaGrass)
            {
                bool palm = reg is "coral" or "thalassa" or "castaway";
                if (w > 0.5f && q < 0.10 && Clear(p, 6)) Plant(palm ? "fern_palm" : "fern", p, 5, sway: 1);
                else if (w > 0.48f && q is > 0.1 and < 0.125 && !palm && Clear(p, 7)) Plant(r.Next(2) == 0 ? "mushroom" : "mushroom2", p, 6);
                else if (w > 0.44f && q is > 0.13 and < 0.155 && Plantable(p, 1) && Clear(p, 13)) Plant(palm ? "hibiscus" : r.Next(3) == 0 ? "bush_berry" : "bush", p, 9, new Rectangle(p.X - 6, p.Y - 5, 12, 5), shadow: 8, sway: 0.6f);
                else if (w > 0.5f && !palm && q is > 0.155 and < 0.162 && Plantable(p, 1) && Clear(p, 18)) Plant(r.Next(2) == 0 ? "log" : "stump", p, 14, new Rectangle(p.X - 8, p.Y - 6, 16, 6), shadow: 9);
                else if (w is > 0.42f and < 0.52f && q is > 0.17 and < 0.185 && !palm && Clear(p, 10)) Plant("sapling", p, 8, sway: 1);
                else if (flower > 0.66f && q < 0.5 && Clear(p, 4)) Plant("bloom" + (int)(Noise(p.X / 60f + 33, p.Y / 60f) * 4.99f), p, 3.5f, sway: 1);
                else if (grass > 0.5f && q < 0.32 && Clear(p, 3.5f)) Plant($"tuft_{(palm ? "palm" : "green")}{v}", p, 3, sway: 1);
            }
            else if (t == Tl.Snow)
            {
                if (w > 0.46f && q < 0.03 && Clear(p, 11)) Plant(r.Next(2) == 0 ? "sapling_snow" : "bush_snow", p, 8, sway: 0.6f);
                else if (q is > 0.03 and < 0.036 && Clear(p, 14)) Plant("icicle_rock", p, 10, new Rectangle(p.X - 7, p.Y - 5, 14, 5), "boulder", 7);
                else if (grass > 0.56f && q is > 0.1 and < 0.28 && Clear(p, 4)) Plant("tuft_snow" + v, p, 3.5f, sway: 1);
            }
            else if (t is Tl.Mud or Tl.Moss)
            {
                bool pool = false;
                for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++) if (At(tx + dx, ty + dy) == Tl.MarshW) pool = true;
                if (pool && q < 0.3 && Clear(p, 5)) Plant("cattail", p, 4.5f, sway: 1.5f);
                else if (w > 0.5f && q < 0.06 && Clear(p, 7)) Plant(r.Next(3) == 0 ? "mushroom2" : "fern", p, 5, sway: 0.8f);
                else if (q is > 0.3 and < 0.306 && Clear(p, 18)) Plant("log", p, 14, new Rectangle(p.X - 10, p.Y - 6, 20, 6), shadow: 9);
                else if (grass > 0.48f && q is > 0.4 and < 0.7 && Clear(p, 3.5f)) Plant("tuft_marsh" + v, p, 3, sway: 1);
            }
            else if (t == Tl.StarSand)
            {
                if (q < 0.012 && Plantable(p, 1) && Clear(p, 14)) { var c = Plant(r.Next(2) == 0 ? "crystal_star" : "crystal_star2", p, 11, new Rectangle(p.X - 5, p.Y - 5, 10, 5), "glow", 6); c.LightList.Add(new LightSpec { Dx = 10, Dy = 12, R = 34, C = new Color(170, 140, 255, 255) }); }
                else if (grass > 0.54f && q is > 0.1 and < 0.3 && Clear(p, 4)) Plant("tuft_star" + v, p, 3.5f, sway: 1);
            }
            else if (t == Tl.Rock)
            {
                if (grass > 0.6f && q < 0.12 && Clear(p, 5)) Plant("tuft_dry" + v, p, 4, sway: 0.8f);
                else if (q is > 0.2 and < 0.206 && Clear(p, 15)) { var c = Plant("crystal_red2", p, 11, new Rectangle(p.X - 5, p.Y - 5, 10, 5), "glow", 6); c.LightList.Add(new LightSpec { Dx = 10, Dy = 12, R = 30, C = new Color(255, 120, 60, 255) }); }
            }
            else if (t is Tl.Sand or Tl.WhiteSand)
            {
                if (q < 0.006 && Clear(p, 14)) Plant("driftwood", p, 12);
                else if (q is > 0.02 and < 0.036 && Clear(p, 10)) Plant(r.Next(2) == 0 ? "shell" : "starfish", p, 6);
                else if (grass > 0.62f && q is > 0.1 and < 0.22 && Clear(p, 5)) Plant("tuft_dry" + v, p, 4, sway: 1);
            }
        }
    }
}

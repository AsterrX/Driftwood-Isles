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
    readonly List<Rectangle> extraSolids = new();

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
                        ok = IsLand(qx, qy) && Flat(qx, qy) && !IsPath(qx, qy) && !occupied.Contains(I(qx, qy)) && !Reserved.Contains(I(qx, qy));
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

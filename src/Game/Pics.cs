using System.Numerics;
using Raylib_cs;

namespace Driftwood;

/// <summary>Little pictures used instead of words: what a quest wants, what it pays, who it's for.</summary>
public static class Pics
{
    public static readonly Dictionary<string, string> ZoneColor = new()
    {
        ["pond"] = "5ab0a8", ["coast"] = "6ac8d8", ["reef"] = "4ad0c0", ["marsh"] = "7a9a4a", ["cavern"] = "3a8a90", ["ocean"] = "3a80c0",
        ["frost"] = "b0e0f8", ["crystal"] = "7a8af0", ["deep"] = "2a4a8a", ["lava"] = "ff7a2a", ["abyss"] = "40308a", ["starfall"] = "b890ff",
        ["lotus"] = "ff9ac0", ["ghost"] = "7ad0b0", ["ruins"] = "e0c88a", ["legend"] = "ffd24a",
    };

    /// <summary>Someone's face, 16 x 12 pixels times the scale, centred.</summary>
    public static void Head(string npc, float cx, float cy, int scale = 1) => Head(People.NpcLooks.TryGetValue(npc, out var l) ? l : new Look(), cx, cy, scale);

    public static void Head(Look look, float cx, float cy, int scale = 1)
    {
        Raylib.DrawTexturePro(People.Sheet(look), new Rectangle(2, People.HeadY(look), 20, 17), new Rectangle((int)(cx - 10 * scale), (int)(cy - 9 * scale), 20 * scale, 17 * scale), Vector2.Zero, 0, Color.White);
    }

    public static void Fish(string fid, float cx, float cy, int scale = 1, string mut = null, bool shape = false) =>
        FishArt.Draw(fid, mut, new Rectangle((int)(cx - 12 * scale), (int)(cy - 8 * scale), 24 * scale, 16 * scale), shape);

    public static void Icon(string icon, float cx, float cy, int scale = 1, Color? tint = null)
    {
        if (!Art.Icons.TryGetValue(icon, out var t)) return;
        Raylib.DrawTexturePro(t, new Rectangle(0, 0, t.Width, t.Height), new Rectangle((int)(cx - t.Width * scale / 2f), (int)(cy - t.Height * scale / 2f), t.Width * scale, t.Height * scale), Vector2.Zero, 0, tint ?? Color.White);
    }

    public static void Rod(string id, float cx, float cy) { var t = RodArt.Icon(id); Raylib.DrawTexture(t, (int)cx - t.Width / 2, (int)cy - t.Height / 2, Color.White); }

    /// <summary>A rod in all its glory. shape: only its dark outline, for the ones you haven't found.</summary>
    public static void RodCard(string id, float cx, float cy, int scale = 2, bool shape = false)
    {
        var t = RodArt.Card(id);
        Raylib.DrawTexturePro(t, new Rectangle(0, 0, t.Width, t.Height), new Rectangle((int)(cx - t.Width * scale / 2f), (int)(cy - t.Height * scale / 2f), t.Width * scale, t.Height * scale), Vector2.Zero, 0, shape ? new Color(40, 30, 50, 255) : Color.White);
    }

    public static void Bait(string id, float cx, float cy)
    {
        var c = Pal.Hex(Items.BaitById[id].Color);
        int x = (int)cx - 5, y = (int)cy - 3;
        // a plump little wriggler in the bait's colour
        foreach (var (dx, dy, w) in new[] { (0, 3, 3), (2, 1, 3), (4, 2, 3), (6, 4, 3), (8, 2, 2) }) Raylib.DrawRectangle(x + dx - 1, y + dy - 1, w + 2, 5, Pal.Outline);
        foreach (var (dx, dy, w) in new[] { (0, 3, 3), (2, 1, 3), (4, 2, 3), (6, 4, 3), (8, 2, 2) }) { Raylib.DrawRectangle(x + dx, y + dy, w, 3, c); Raylib.DrawRectangle(x + dx, y + dy, w, 1, Pal.Mix(c, Color.White, 0.5f)); }
    }

    /// <summary>A small pool in the zone's colours with a fish in it.</summary>
    public static void Zone(string zone, float cx, float cy, bool night = false)
    {
        var c = Pal.Hex(ZoneColor[zone]);
        Raylib.DrawEllipse((int)cx, (int)cy, 13, 9, Pal.Outline);
        Raylib.DrawEllipse((int)cx, (int)cy, 12, 8, c);
        Raylib.DrawEllipse((int)cx, (int)cy - 1, 10, 5, Pal.Mix(c, Color.White, 0.25f));
        Icon("fish", cx, cy);
        if (night) Icon("moon", cx + 10, cy - 6);
    }

    /// <summary>What an objective asks for, centred in about 26 x 18 pixels.</summary>
    public static void Objective(Objective o, float cx, float cy)
    {
        switch (o.Type)
        {
            case "catch_species" or "deliver": Fish(o.Target, cx, cy); break;
            case "catch_zone": Zone(o.Target, cx, cy); break;
            case "catch_night_zone": Zone(o.Target, cx, cy, true); break;
            case "catch_heavy": Icon("fish", cx - 5, cy); Icon("muscle", cx + 7, cy); break;
            case "sell_coins": Icon("fish", cx - 6, cy); Icon("coin", cx + 7, cy); break;
            case "buy_rod": Rod("bamboo", cx, cy); break;
            case "talk": Head(o.Target, cx, cy); break;
            case "have_item": Icon("shard", cx, cy); break;
            case "enchant": Icon("relic", cx, cy); break;
            case "catch_mutation": Fish("sunfish_bream", cx, cy, 1, "Golden"); Icon("sparkle", cx + 9, cy - 5); break;
            case "catch_rarity": Fish("sunfish_bream", cx, cy, 1, null, true); Icon("star", cx + 9, cy - 5); break;
            case "derby": Icon("clock", cx + 7, cy); Icon("fish", cx - 6, cy); break;
            case "find": Icon(o.Target switch { "necklace" => "sparkle", "marsh_lamp" or "spirit_lantern" => "fire", "log_page" => "quest", "tide_rune" => "music", _ => "starfall" }, cx, cy); break;
            case "legend": FishArt.Draw(o.Target, null, new Rectangle((int)cx - 12, (int)cy - 8, 24, 16)); Icon("trophy", cx + 10, cy - 5); break;
            case "dig": Icon("treasure", cx, cy); break;
            case "firework": Icon("rocket", cx, cy); break;
            default: Icon("fish", cx, cy); break;
        }
    }

    /// <summary>Dots for small counts, a bar for big ones. Returns the width used.</summary>
    public static float Progress(Objective o, int have, float x, float y, Color ink)
    {
        if (o.Type is "talk" or "buy_rod" or "dig" or "legend" or "enchant" or "catch_mutation" or "catch_rarity") return 0;
        if (o.Type == "catch_heavy") { string t = $"{o.Count}+ KG"; Text.Draw(t, x, y - 4, ink); return Text.Width(t); }
        if (o.Count == 1) return 0;
        if (o.Count <= 6)
        {
            for (int i = 0; i < o.Count; i++)
            {
                Raylib.DrawCircle((int)x + 3 + i * 8, (int)y, 3, Pal.Outline);
                Raylib.DrawCircle((int)x + 3 + i * 8, (int)y, 2, i < have ? Pal.Green : Pal.A(Pal.PaperDark, 90));
            }
            return o.Count * 8;
        }
        string s = $"{have}/{o.Count}";
        Ui.Bar(new Rectangle((int)x + 1, (int)y - 6, 44, 3), have / (float)o.Count, Pal.Green);
        Text.Draw(s, x + 1, y, ink);
        return Math.Max(46, Text.Width(s));
    }

    /// <summary>One reward as a picture with its amount. Returns the width used.</summary>
    public static float Reward(string item, float x, float cy, Color ink)
    {
        var p = item.Split(':');
        string n = p.Length > 2 && p[2] != "1" ? p[2] : "", tip = "";
        switch (p[0])
        {
            case "coin": Icon("coin", x + 6, cy); tip = "Coins"; break;
            case "xp": Icon("star", x + 6, cy); tip = "Experience"; break;
            case "bait": Bait(p[1], x + 6, cy); tip = Items.BaitById[p[1]].Name; break;
            case "item": Icon(Items.ItemById[p[1]].Icon, x + 6, cy); tip = Items.ItemById[p[1]].Name; break;
            case "rod": Rod(p[1], x + 7, cy); tip = Items.RodById[p[1]].Name; n = ""; break;
            case "hat": Icon("hat", x + 6, cy); tip = Items.HatById[p[1]].Name; n = ""; break;
            case "outfit": Icon("shirt", x + 6, cy); tip = Items.OutfitById[p[1]].Name; n = ""; break;
            case "bag": Icon("bag_up", x + 6, cy); tip = "Bigger bag"; n = ""; break;
            case "boat": Icon("boat", x + 6, cy); tip = Items.BoatById[p[1]].Name; n = ""; break;
        }
        float w = 14;
        if (n != "") { Text.Draw(n, x + 14, cy - 4, ink); w += Text.Width(n) + 1; }
        if (Input.Hover(new Rectangle(x, cy - 7, w, 14))) Ui.Tooltip(tip + (n != "" ? " x" + n : ""));
        return w + 5;
    }

    public static float Rewards(int coins, int xp, IEnumerable<string> items, float x, float cy, Color ink)
    {
        float x0 = x;
        if (coins > 0) x += Reward("coin::" + coins, x, cy, ink);
        if (xp > 0) x += Reward("xp::" + xp, x, cy, ink);
        foreach (var it in items) x += Reward(it, x, cy, ink);
        return x - x0;
    }

    /// <summary>A key that bobs up and down as if it's being pressed.</summary>
    public static float Key(string label, float x, float y, bool pressed)
    {
        int w = Math.Max(11, Text.Width(label) + 6), d = pressed ? 2 : 0;
        var r = new Rectangle((int)x, (int)y + d, w, 11);
        Ui.RRect(new Rectangle(r.X - 1, (int)y - 1 + d, w + 2, 15 - d), Pal.Outline);
        Ui.RRect(new Rectangle(r.X, (int)y + 2, w, 11), Pal.Shade(Pal.PaperDark, 0.75f));
        Ui.RRect(r, pressed ? Pal.Select : Pal.PaperLight);
        Text.Draw(label, r.CX(), r.Y + 2, Pal.Ink, 1, Align.Center);
        return w + 3;
    }
}

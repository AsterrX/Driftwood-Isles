using System.Numerics;
using Raylib_cs;

namespace Driftwood;

/// <summary>Treasure maps: an X somewhere on an island you know, and something good under it.</summary>
public sealed partial class Session
{
    static readonly string[] MapIsles = { "willow", "marsh", "coral", "lantern", "frost", "hollow", "ember", "starfall", "thalassa" };
    static readonly int[] MapCoins = { 120, 200, 420, 700, 1100, 1600, 2400, 3600, 6500 };

    public Prop DigSpot;

    /// <summary>The X for the open map. Picks a spot the first time you look.</summary>
    public (int x, int y)? MapTarget(bool pick = false)
    {
        if (P.Dig.Count == 2) return (P.Dig[0], P.Dig[1]);
        if (!pick || P.Item("treasure_map") <= 0) return null;
        // usually one of the two furthest islands you've reached, so it's worth the trip
        var known = MapIsles.Where(i => i == "willow" || P.Visited.Contains(i)).ToList();
        string isle = known[Math.Max(0, known.Count - 1 - Util.RandI(0, Math.Min(2, known.Count - 1)))];
        var box = W.LandBox(isle);
        for (int tries = 0; tries < 4000; tries++)
        {
            int x = Util.RandI((int)box.X / 16, (int)box.Right() / 16), y = Util.RandI((int)box.Y / 16, (int)box.Bottom() / 16);
            if (W.RegionAt(x, y) != isle || !DigOk(x, y)) continue;
            P.Dig = new() { x, y }; PlaceDig();
            return (x, y);
        }
        return null;
    }

    bool DigOk(int x, int y)
    {
        if (!W.IsLand(x, y) || !W.Flat(x, y) || W.At(x, y) is Tl.Path or Tl.PlankH or Tl.PlankV or Tl.Marble) return false;
        // room to stand below it, and nothing on top
        foreach (var (dx, dy) in new[] { (0, 0), (0, 1), (1, 0), (-1, 0) }) if (W.Collides(Pl.Feet((x + dx) * 16 + 8, (y + dy) * 16 + 10), true)) return false;
        return !W.Props.Any(p => !p.Flat && Math.Abs(p.X - x * 16 - 8) < 15 && Math.Abs(p.Y - y * 16 - 10) < 12) && (reach ??= Walkabout()).Contains(y * World.W + x);
    }
    HashSet<int> reach;

    /// <summary>Every tile you can get to on foot from a dock.</summary>
    HashSet<int> Walkabout()
    {
        var seen = new HashSet<int>(); var q = new Queue<(int x, int y)>();
        bool Ok(int x, int y) => x >= 0 && y >= 0 && x < World.W && y < World.SeaH && !W.Collides(Pl.Feet(x * 16 + 8, y * 16 + 10), true);
        foreach (var d in W.Docks)
            for (int dy = -3; dy <= 3; dy++) for (int dx = -3; dx <= 3; dx++)
                { int x = (int)(d.PostPos.X / 16) + dx, y = (int)(d.PostPos.Y / 16) + dy; if (Ok(x, y) && seen.Add(y * World.W + x)) q.Enqueue((x, y)); }
        while (q.Count > 0)
        {
            var (x, y) = q.Dequeue();
            foreach (var (dx, dy) in new[] { (0, 1), (1, 0), (-1, 0), (0, -1) })
                if (Ok(x + dx, y + dy) && W.CanStep(x, y, x + dx, y + dy) && seen.Add((y + dy) * World.W + x + dx)) q.Enqueue((x + dx, y + dy));
        }
        return seen;
    }

    void PlaceDig()
    {
        DigSpot = null; digHits = 0;
        if (MapTarget() is not var (x, y)) return;
        float fx = x * 16 + 8, fy = y * 16 + 11;
        DigSpot = new Prop { Tex = Art.T["dig_mark"], X = fx, Y = fy, DrawX = fx - 8, DrawY = fy - 9, Sort = fy - 8, Kind = "dig", Interact = "dig", Prompt = "Dig", InteractPos = new Vector2(fx, fy - 4), Flat = true, Reach = 22 };
    }

    int digHits;
    void DigHere()
    {
        if (DigSpot == null || MapTarget() is not var (x, y)) return;
        Shake = 0.1f;
        Burst(DigSpot.X, DigSpot.Y - 4, Pal.Hex("a87a4a"), 10, 50);
        if (++digHits < 4) { Snd.PlayVar("step_sand", 0.15f); Snd.PlayVar("thud", 0.15f, 0.4f); FloatAt(new[] { "Dig!", "Deeper...", "Clunk!" }[digHits - 1], DigSpot.X, DigSpot.Y - 22, Pal.Paper); return; }
        string isle = W.RegionAt(x, y) ?? "willow";
        int tier = Math.Max(0, Array.IndexOf(MapIsles, isle));
        var at = new Vector2(DigSpot.X, DigSpot.Y);
        P.Dig.Clear(); DigSpot = null; digHits = 0;
        P.AddItem("treasure_map", -1); ValidateHotbar();
        int coins = (int)(MapCoins[tier] * Util.Rand(0.85f, 1.25f));
        P.Coins += coins; P.AddStat("earned", coins); P.AddStat("digs");
        var loot = new List<string> { Util.Pick(new[] { tier < 2 ? "bait:glow:4" : tier < 4 ? "bait:reef:5" : tier < 6 ? "bait:golden:4" : "bait:golden:8", tier < 3 ? "item:luck_tea:1" : "item:gold_brew:1", tier < 4 ? "item:coffee:2" : "item:giant_brew:1" }) };
        if (tier >= 2 && Util.Chance(0.12 + tier * 0.05)) loot.Add("item:relic:1");
        if (Util.Chance(0.22)) loot.Add("item:treasure_map:1");
        Toast($"Buried treasure! {coins}c, " + string.Join(", ", loot.Select(GiveReward)), Pal.Gold, "chest");
        AddXp(60 + tier * 60);
        Snd.Play("chest"); Snd.Play("tada", 1.1f, 0.5f);
        Burst(at.X, at.Y - 8, Pal.Gold, 34, 90);
        QuestEvent("dig");
        if (P.Stat("digs") >= 5 && !P.Hats.Contains("pirate")) Toast(GiveReward("hat:pirate"), Pal.Gold, "hat");
    }
}

/// <summary>An old scrap of parchment with an X on it.</summary>
public class TreasureMenu : Menu
{
    readonly (int x, int y)? at;
    readonly float ox, oy;
    public TreasureMenu(Session s) : base(s)
    {
        at = s.MapTarget(true);
        var r = new Random(at is var (x, y) ? x * 31 + y : 0); ox = r.Next(-14, 15); oy = r.Next(-6, 7);
        Snd.Play("page");
    }

    protected override void Draw(float dt)
    {
        if (Esc() || Input.Ok || Input.Click && T > 0.2f) { Input.ClickConsumed = true; Close(); return; }
        const int w = 248, h = 168;
        float open = Math.Min(1, T / 0.25f);
        var r = new Rectangle((Game.VW - w) / 2, (Game.VH - h) / 2 - 8 + (1 - open) * 14, w, h);
        // a torn edge
        Raylib.DrawRectangle((int)r.X + 3, (int)r.Y + 5, w, h, new Color(10, 8, 20, 90));
        for (int y = 0; y < h; y++)
        {
            int a = (int)(Util.Hash01(y / 3, 7, 3) * 5), b = (int)(Util.Hash01(y / 3, 9, 4) * 5);
            Raylib.DrawRectangle((int)r.X + a - 1, (int)r.Y + y, w - a - b + 2, 1, Pal.Outline);
            Raylib.DrawRectangle((int)r.X + a, (int)r.Y + y, w - a - b, 1, y is 0 or h - 1 ? Pal.Outline : Pal.Mix(Pal.Hex("ecd6a4"), Pal.Hex("d4b47a"), Util.Hash01(y / 2, 2, 8) * 0.35f));
        }
        if (at is not var (tx, ty)) { Text.Draw("The ink has run. Nothing to see.", r.CX(), r.CY(), Pal.Ink, 1, Align.Center); return; }
        var view = new Rectangle(r.X + 14, r.Y + 22, w - 28, h - 44);
        const int Z = 2;     // map pixels are 8 world pixels wide
        float vw = view.Width / Z, vh = view.Height / Z, sx = Math.Clamp(tx * 2 + ox - vw / 2, 0, World.W * 2 - vw), sy = Math.Clamp(ty * 2 + oy - vh / 2, 0, World.SeaH * 2 - vh);
        Raylib.DrawTexturePro(S.W.MapFor(S.P), new Rectangle(sx, sy, vw, vh), view, Vector2.Zero, 0, new Color(255, 226, 176, 255));
        Raylib.DrawRectangleRec(view, Pal.A(Pal.Hex("e0c088"), 120));
        Ui.Frame(view, Pal.Hex("7a5230"));
        Vector2 M(float px, float py) => new(view.X + (px / 8 - sx) * Z, view.Y + (py / 8 - sy) * Z);
        var x0 = M(tx * 16 + 8, ty * 16 + 8);
        // a dashed trail from the nearest dock, then the X
        var dock = S.W.Docks.MinBy(d => Vector2.Distance(d.PostPos, new(tx * 16, ty * 16))); var from = M(dock.PostPos.X, dock.PostPos.Y);
        Raylib.BeginScissorMode((int)view.X, (int)view.Y, (int)view.Width, (int)view.Height);
        float len = Vector2.Distance(from, x0); var bend = new Vector2(-(x0 - from).Y, (x0 - from).X) * 0.18f;
        for (float d = 0; d < len * Math.Min(1, T * 1.6f) - 8; d += 7) { float k = d / len; var p = Vector2.Lerp(from, x0, k) + bend * MathF.Sin(k * MathF.PI); Raylib.DrawRectangle((int)p.X, (int)p.Y, 4, 2, Pal.Hex("8a3a2a")); }
        if (T > 0.5f) for (int i = -6; i <= 6; i++) foreach (int s in new[] { 1, -1 }) Raylib.DrawRectangle((int)x0.X + i - 1, (int)x0.Y + i * s - 1, 3, 3, Pal.Hex("c8302a"));
        Pics.Icon("anchor", from.X, from.Y);
        var me = M(S.W.Surface(S.Pl.X, S.Pl.Y).X, S.W.Surface(S.Pl.X, S.Pl.Y).Y);
        Pics.Head(S.Pl.Look, me.X, me.Y);
        Raylib.EndScissorMode();
        string isle = World.RegionNames.TryGetValue(S.W.RegionAt(tx, ty) ?? "", out var nm) ? nm : "???";
        Text.Draw(isle, r.CX(), r.Y + 10, Pal.Hex("5a3420"), 1, Align.Center);
        Text.Draw("Find the X, then dig with E", r.CX(), r.Bottom() - 16, Pal.Hex("7a5230"), 1, Align.Center);
    }
}

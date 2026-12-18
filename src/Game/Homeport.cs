using System.Numerics;
using Raylib_cs;

namespace Driftwood;

/// <summary>Things that make the isles worth another round: bait crates, what washes up every day, chests that fill again, and the ferry.</summary>
public sealed partial class Session
{
    /// <summary>How far along an island is: 0 for Willowmere, 8 for Old Thalassa.</summary>
    public static int IsleTier(string region)
    {
        region = region != null && region.StartsWith("cave_") ? region[5..] : region;
        return region switch { "castaway" => 1, "gnome" => 4, "duck" => 2, _ => Math.Max(0, Array.IndexOf(MapIsles, region)) };
    }

    /// <summary>The furthest island you've set foot on.</summary>
    public int Progress => P.Visited.Count == 0 ? 0 : P.Visited.Max(IsleTier);

    // ------------------------------------------------------------------ bait crates
    public static readonly string[] Crates = { "wood", "iron", "gold", "star" };
    public const double CrateChance = 0.035;
    public bool Spores;      // the Sporecap Rod's cloud, waiting for the next cast

    public static string PickCrate(int tier, Random r)
    {
        double[] w = { Math.Max(14, 78 - tier * 9), 20 + tier * 3, 2 + tier * 3.2, 0.25 + tier * 0.75 };
        double at = r.NextDouble() * w.Sum();
        for (int i = 0; i < 4; i++) if ((at -= w[i]) <= 0) return Crates[i];
        return "wood";
    }

    static int ZoneTier(string zone) => zone switch { "pond" or "coast" => 0, "marsh" or "cavern" => 1, "reef" => 2, "lotus" or "ocean" => 3, "frost" or "crystal" => 4, "ghost" or "deep" => 5, "lava" => 6, "starfall" or "abyss" => 7, "ruins" => 8, _ => 0 };

    /// <summary>Now and then a crate comes up on the same line.</summary>
    void FishUpCrate(CatchResult c, FishDef f)
    {
        if (f.Zone == "legend" || c.Note2 != null || !Util.Chance(CrateChance * (Rod.Ability == "Beachcomber" ? 2 : 1))) return;
        string id = "crate_" + PickCrate(ZoneTier(c.Zone), Util.Rng);
        GiveReward($"item:{id}:1");
        c.Note2 = "A " + Items.ItemById[id].Name.ToLower() + " came up with it!";
        c.Crate = id;
        P.AddStat("crates_found");
        Snd.Play("crack", 1.2f, 0.6f);
    }

    /// <summary>What's inside. Better crates roll on better shelves, and nothing from an island you haven't seen.</summary>
    public List<string> CrateLoot(string kind, Random r)
    {
        bool Seen(string isle) => P.Visited.Contains(isle);
        string Of(params (string id, int lo, int hi, double w)[] shelf)
        {
            double at = r.NextDouble() * shelf.Sum(s => s.w);
            foreach (var s in shelf) if ((at -= s.w) <= 0) return $"{(Items.BaitById.ContainsKey(s.id) ? "bait" : "item")}:{s.id}:{r.Next(s.lo, s.hi + 1)}";
            return $"bait:{shelf[0].id}:{shelf[0].lo}";
        }
        double If(bool b, double w) => b ? w : 0;
        var good = new (string, int, int, double)[] { ("glow", 4, 7, 3), ("shrimp", 6, 10, 2), ("reef", 4, 6, If(Seen("coral"), 3)), ("mochi", 4, 6, If(Seen("lantern"), 3)), ("frostgrub", 4, 6, If(Seen("frost"), 3)) };
        var best = new (string, int, int, double)[] { ("golden", 3, 5, 3), ("gravemoss", 5, 8, If(Seen("hollow"), 3)), ("magmagrub", 5, 8, If(Seen("ember"), 3)), ("moonbait", 4, 6, If(Seen("starfall"), 3)), ("mystery", 3, 4, 1.5) };
        var loot = new List<string>();
        switch (kind)
        {
            case "wood": loot.Add(Of(("worm", 8, 15, 5), ("shrimp", 4, 7, 4), ("glow", 2, 4, 2))); if (r.NextDouble() < 0.35) loot.Add(Of(("worm", 5, 8, 2), ("glow", 2, 3, 1))); break;
            case "iron": loot.Add(Of(good)); loot.Add(Of(good)); if (r.NextDouble() < 0.25) loot.Add(Of(("coffee", 1, 1, 2), ("luck_tea", 1, 1, 2), ("firework", 2, 3, 1))); break;
            case "gold": loot.Add(Of(best)); loot.Add(Of(good)); loot.Add(Of(("luck_tea", 1, 2, 3), ("smoothie", 1, 2, 2), ("rain_charm", 1, 1, 2), ("treasure_map", 1, 1, 1))); break;
            default:
                loot.Add(Of(("pearl", 4, 6, If(Seen("thalassa"), 3)), ("goldworm", 2, 4, 2), ("mystery", 4, 6, 2))); loot.Add(Of(best));
                loot.Add(Of(("gold_brew", 1, 1, 3), ("treasure_map", 1, 2, 3), ("star_charm", 1, 1, 1.5), ("relic", 1, 1, 1))); break;
        }
        // two of the same thing make one bigger pile
        return loot.Select(l => l.Split(':')).GroupBy(p => p[0] + ":" + p[1]).Select(g => $"{g.Key}:{g.Sum(p => int.Parse(p[2]))}").ToList();
    }

    // ------------------------------------------------------------------ what washes up
    /// <summary>Small finds lying about on the islands you know. New ones every morning, in new places, for every player their own.</summary>
    public readonly List<Prop> Finds = new();
    readonly HashSet<string> laid = new();
    int findsDay = -1;
    public const int FindsPerIsle = 3;
    Task<HashSet<int>> walk;
    void StartWalking() => walk = Task.Run(Walkabout);

    string FindKey(string isle, int i) => $"find_{isle}_{i}";
    public int FindsLeft(string isle) => Enumerable.Range(0, FindsPerIsle).Count(i => P.Stat(FindKey(isle, i)) != P.Day);

    Prop[] niches;
    void UpdateFinds()
    {
        // hidden rods show themselves only to someone who comes and looks; a sold one leaves an empty spot
        foreach (var n in niches ??= W.Props.Where(q => q.Kind == "niche").ToArray())
        {
            n.Hidden = P.Rods.Contains(n.Key);
            n.Fade = Math.Clamp((58 - Vector2.Distance(n.InteractPos, new(Pl.X, Pl.Y))) / 22, 0, n.Key == "cascade" ? 0.8f : 1);
        }
        if (findsDay != P.Day) { findsDay = P.Day; laid.Clear(); Finds.Clear(); RefreshChests(); }
        foreach (var isle in MapIsles)
        {
            var d = World.IslandById[isle];
            if (laid.Contains(isle) || MathF.Abs(Pl.X / 16 - d.Cx) > d.Rx + 30 || MathF.Abs(Pl.Y / 16 - d.Cy) > d.Ry + 24) continue;
            if (!P.Visited.Contains(isle) && isle != "willow") continue;
            laid.Add(isle);
            LayFinds(isle);
            return;         // one island a frame is plenty
        }
    }

    public void LayFinds(string isle)
    {
        var r = new Random(HashCodeOf(P.Created.Ticks, P.Day, isle));
        var box = W.LandBox(isle);
        int tier = IsleTier(isle);
        for (int i = 0; i < FindsPerIsle; i++)
            for (int tries = 0; tries < 400; tries++)
            {
                int x = r.Next((int)box.X / 16, (int)box.Right() / 16), y = r.Next((int)box.Y / 16, (int)box.Bottom() / 16);
                if (W.RegionAt(x, y) != isle || !DigOk(x, y) || Finds.Any(q => MathF.Abs(q.X - x * 16) < 120 && MathF.Abs(q.Y - y * 16) < 90)) continue;
                double roll = r.NextDouble();
                string kind = roll < 0.3 ? "crate_" + PickCrate(tier, r) : roll < 0.7 ? "pouch" : "shell";
                if (P.Stat(FindKey(isle, i)) != P.Day) Finds.Add(MakeFind(kind, x * 16 + 8, y * 16 + 11, FindKey(isle, i)));
                break;
            }
    }

    static int HashCodeOf(long a, int b, string s) { unchecked { int h = (int)(a ^ a >> 32) * 397 ^ b * 7919; foreach (char c in s) h = h * 31 + c; return h; } }

    static Prop MakeFind(string kind, float x, float y, string key)
    {
        var t = Art.T["find_" + kind];
        return new Prop
        {
            Tex = t, X = x, Y = y, DrawX = (int)(x - t.Width / 2), DrawY = (int)(y - t.Height + 2), Sort = y, Kind = "find", Interact = "find", Key = key + "|" + kind, ShadowW = 5,
            Prompt = kind.StartsWith("crate") ? "Pick up crate" : "Pick up", InteractPos = new Vector2(x, y - 4), Reach = 22,
        };
    }

    void PickUp(Prop p)
    {
        var q = p.Key.Split('|');
        Finds.Remove(p);
        P.Stats[q[0]] = P.Day;
        P.AddStat("finds");
        int tier = IsleTier(q[0].Split('_')[1]);
        string got;
        if (q[1].StartsWith("crate")) { got = GiveReward($"item:{q[1]}:1"); Snd.Play("chest"); P.AddStat("crates_found"); }
        else
        {
            int c = (int)(Util.RandI(14, 30) * (1 + tier * (q[1] == "shell" ? 0.8f : 1.3f)));
            P.Coins += c; P.AddStat("earned", c); got = $"+{c}c"; Snd.Play("coin"); Snd.PlayVar("sparkle", 0.1f, 0.5f);
        }
        FloatAt(got, p.X, p.Y - 18, Pal.Gold);
        Burst(p.X, p.Y - 6, Pal.Gold, 14, 55);
        AddXp(8 + tier * 8);
        if (FindsLeft(q[0].Split('_')[1]) == 0) { Toast("You found everything here today!", Pal.Gold, "sparkle"); AddXp(15 + tier * 15); }
    }

    // ------------------------------------------------------------------ chests
    public const int ChestRest = 5;         // days until a chest you emptied has something in it again

    public bool ChestEmpty(string key) => P.Flag("chest_" + key) && (key == "driftwood" || P.Day - P.Stat("chestday_" + key) < ChestRest);

    void RefreshChests()
    {
        foreach (var p in W.Props)
            if (p.Kind == "chest") p.Tex = Art.T[ChestEmpty(p.Key) ? "chest_open" : p.Key == "driftwood" ? "mound" : "chest"];
    }

    /// <summary>The second time round there's less in it, but never nothing.</summary>
    void RefilledChest(Prop p)
    {
        P.Stats["chestday_" + p.Key] = P.Day;
        p.Tex = Art.T["chest_open"];
        Snd.Play("chest");
        Burst(p.X, p.Y - 8, Pal.Gold, 16);
        int tier = IsleTier(W.RegionAt((int)(p.X / 16), (int)(p.Y / 16)));
        int c = (int)((30 + MapCoins[Math.Min(tier, 8)] * 0.18f) * Util.Rand(0.8f, 1.2f));
        P.Coins += c; P.AddStat("earned", c); P.AddStat("chests");
        string msg = $"{c}c";
        if (Util.Chance(0.6)) msg += " and " + GiveReward($"item:crate_{PickCrate(tier, Util.Rng)}:1");
        Toast("The chest has filled up again! " + msg, Pal.Gold, "chest");
    }

    // ------------------------------------------------------------------ the ferry
    public int FerryPrice(Dock from, Dock to) => 15 + (int)(Vector2.Distance(from.PostPos, to.PostPos) / 16 * 0.55f / 5) * 5;
    public IEnumerable<Dock> FerryStops(string from) => W.Docks.Where(d => d.Region != from && (d.Region == "willow" || P.Visited.Contains(d.Region)) && IsOpen(d.Region));

    /// <summary>There in a blink, with your own boat towed along. The scenic route is free.</summary>
    public void TakeFerry(Dock to)
    {
        if (InBoat) P.InBoat = Boat.Occupied = false;
        CallBoat(to.Region, false);
        Pl.X = to.Landing.X; Pl.Y = to.Landing.Y;
        for (int r = 0; r < 40 && W.Collides(Pl.Feet(Pl.X, Pl.Y)); r++) { float a = r * 2.4f; Pl.X = to.Landing.X + MathF.Cos(a) * r; Pl.Y = to.Landing.Y + MathF.Sin(a) * r; }
        Pl.Moving = false;
        if (!Online) { P.Clock += 1; if (P.Clock >= 24) { P.Clock -= 24; P.Day++; } }
        CamX = Pl.X - Game.VW / 2f; CamY = Pl.Y - 10 - Game.VH / 2f;
        camLead = Vector2.Zero;
        ClampCamera(); RememberPositions();
        Parts.Clear();
        Fade = 1.5f;
        P.AddStat("ferries");
        Snd.Play("bell", 0.8f); Snd.Play("splash", 0.7f, 0.5f);
    }

    // ------------------------------------------------------------------ the arcades
    public const int PlaysPerDay = 5, PlayPrice = 25;
    public int PlaysLeft => P.Stat("arcade_day") == P.Day ? Math.Max(0, PlaysPerDay - (int)P.Stat("arcade_plays")) : PlaysPerDay;
    public void CountPlay()
    {
        if (P.Stat("arcade_day") != P.Day) { P.Stats["arcade_day"] = P.Day; P.Stats["arcade_plays"] = 0; }
        P.AddStat("arcade_plays"); P.AddStat("arcade_games");
    }
}

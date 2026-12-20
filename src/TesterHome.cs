using System.Numerics;
using Raylib_cs;

namespace Driftwood;

/// <summary>Checks everything that came with the Homeport update (DI_QUICK=8).</summary>
public static partial class Tester
{

    /// <summary>What an hour of fishing pays at every step of the journey (DI_QUICK=balance).</summary>
    static void Balance()
    {
        Session.ShowReveals = false; var p = new Profile { Name = "Robin" }; p.Flags.Add("intro"); Game.StartSession(p, 2);
        var S = ((PlayScreen)Game.Screen).S; S.P.Clock = 12; S.P.Weather = "clear";
        var steps = new (string rod, string zone, string bait, string next)[]
        {
            ("willow", "coast", null, "bamboo"), ("willow", "pond", "worm", "bamboo"), ("bamboo", "coast", "worm", "mosswood"), ("bamboo", "marsh", "worm", "mosswood"), ("mosswood", "marsh", "shrimp", "cascade"), ("mosswood", "ocean", "shrimp", "swift"), ("cascade", "marsh", "shrimp", "spore"), ("spore", "cavern", "shrimp", "swift"),
            ("swift", "reef", "shrimp", "coral"), ("coral", "reef", "reef", "steady"), ("sakura", "lotus", "mochi", "castaway"), ("castaway", "ocean", "mochi", "frostbite"), ("frostbite", "frost", "frostgrub", "phantom"), ("frostbite", "crystal", "frostgrub", "phantom"), ("phantom", "ghost", "gravemoss", "skyline"), ("skyline", "ghost", "gravemoss", "magma"),
            ("magma", "lava", "magmagrub", "harpoon"), ("harpoon", "deep", "magmagrub", "moon"), ("clockwork", "lava", "magmagrub", "obsidian"), ("obsidian", "lava", "magmagrub", "abyss"), ("obsidian", "starfall", "magmagrub", "abyss"), ("abyss", "abyss", "pearl", "tidecaller"), ("tidecaller", "ruins", "pearl", "tidecaller"), ("starlight", "abyss", "pearl", "tidecaller"),
        };
        Console.WriteLine("BALANCE\n  rod         zone       per catch  secs  snaps  bait/c   c/min   next rod          minutes");
        foreach (var (rod, zone, bait, next) in steps)
        {
            S.P.Rod = rod; if (!S.P.Rods.Contains(rod)) S.P.Rods.Add(rod); S.P.Bait = bait; if (bait != null) S.P.Baits[bait] = 99999;
            double sum = 0, secs = 0; int snaps = 0; const int N = 6000;
            for (int i = 0; i < N; i++) { S.P.Clock = i % 24; var (f, t) = S.Fish.DebugRoll(zone); secs += t; if (f.W > S.MaxKg) snaps++; else sum += f.Value; }
            var b = bait == null ? null : Items.BaitById[bait]; double bc = b == null ? 0 : b.Price / (double)b.Qty, per = sum / N, min = (per * 0.88 - bc) / (secs / N) * 60; var nx = Items.RodById[next];
            Console.WriteLine($"  {rod,-11} {zone,-10} {per,8:0}  {secs / N,5:0.0} {100.0 * snaps / N,5:0}% {bc,6:0} {min,8:0}    {nx.Name,-16} {nx.Price / min,6:0}");
        }
    }

    /// <summary>
    /// A new player's whole road, simulated with the real catch rolls (DI_QUICK=journey): fish the best water you can,
    /// sell everything, buy the next rod as soon as you can afford it. Prints when each one comes, and your level then.
    /// </summary>
    static void Journey()
    {
        Session.ShowReveals = false; var p = new Profile { Name = "Robin" }; p.Flags.Add("intro"); Game.StartSession(p, 2);
        var S = ((PlayScreen)Game.Screen).S; S.P.Weather = "clear";
        var road = new (string rod, string zone, string bait)[]
        {
            ("willow", "coast", null), ("bamboo", "coast", "worm"), ("mosswood", "marsh", "worm"), ("cascade", "marsh", "shrimp"), ("spore", "cavern", "shrimp"),
            ("swift", "reef", "shrimp"), ("coral", "reef", "reef"), ("sakura", "lotus", "mochi"), ("frostbite", "crystal", "frostgrub"), ("phantom", "ghost", "gravemoss"),
            ("skyline", "ghost", "gravemoss"), ("magma", "lava", "magmagrub"), ("obsidian", "lava", "magmagrub"), ("abyss", "abyss", "pearl"), ("tidecaller", "ruins", "pearl"), ("starlight", "abyss", "pearl"),
        };
        double coins = S.P.Coins, secs = 0; int level = 1, xp = 0, catches = 0; var seen = new HashSet<string>(); var r = new Random(1);
        Console.WriteLine("JOURNEY\n  minute  level  catches  rod (bought)      fishing at");
        for (int k = 0; k < road.Length; k++)
        {
            var (rod, zone, bait) = road[k];
            Console.WriteLine($"  {secs / 60,6:0}  {level,5}  {catches,7}  {Items.RodById[rod].Name,-16}  {zone}");
            if (k == road.Length - 1) break;
            var next = Items.RodById[road[k + 1].rod];
            S.P.Rod = rod; if (!S.P.Rods.Contains(rod)) S.P.Rods.Add(rod); S.P.Bait = bait; if (bait != null) S.P.Baits[bait] = 99999;
            var b = bait == null ? null : Items.BaitById[bait]; double bc = b == null ? 0 : b.Price / (double)b.Qty;
            while (coins < next.Price && secs < 60 * 60 * 40)
            {
                S.P.Level = level; S.P.Clock = (float)(secs / 60 % 24);
                var (f, t) = S.Fish.DebugRoll(zone); secs += t; catches++; coins -= bc;
                if (f.W > S.MaxKg) continue;
                var fd = FishData.ById[f.Fid];
                coins += f.Value * 0.88;
                xp += (int)(FishData.RarityXp[fd.Rarity] * (f.Mut != null ? 1.5f : 1) * (seen.Add(f.Fid) ? 2 : 1));
                while (xp >= FishData.XpToNext(level)) { xp -= FishData.XpToNext(level); level++; }
            }
            coins -= next.Price;
        }
        Console.WriteLine($"  that's {secs / 3600:0.0} hours of fishing to the Starlight Rod, at level {level}, with {seen.Count} species");
    }

    static void Home()
    {
        fails = 0; Console.WriteLine("HOMEPORT"); Session.ShowReveals = false;
        var p = new Profile { Name = "Robin", Coins = 500000 }; p.Flags.Add("intro");
        Game.StartSession(p, 2);
        var S = ((PlayScreen)Game.Screen).S; S.Menu = null; S.P.WeatherLeft = 999; S.P.Clock = 11;
        foreach (var r in World.RegionIds) if (r != "") S.P.Visited.Add(r);
        Prop At(string kind, string key = null) => S.W.Props.First(q => q.Interact == kind && (key == null || q.Key == key));
        /// Walks up to something and presses E on it.
        bool Use(Prop q, Func<bool> done)
        {
            foreach (var (dx, dy, f) in new[] { (0, 12, Dir.Up), (14, 0, Dir.Left), (-14, 0, Dir.Right), (0, -12, Dir.Down), (0, 20, Dir.Up), (10, 12, Dir.Up), (-10, 12, Dir.Up), (0, 3, Dir.Up) })
            {
                float x = q.InteractPos.X + dx, y = q.InteractPos.Y + dy;
                if (S.W.Collides(S.Pl.Feet(x, y), true)) continue;
                Put(S, x, y); S.Pl.Face = f; Frames(2);
                if (S.Target != q) continue;
                Key(KeyboardKey.E); Frames(2);
                if (done()) return true;
            }
            return false;
        }

        Try("baskets", () =>
        {
            foreach (var q in S.W.Props.Where(q => q.Interact == "bulk").ToList())
            {
                bool ok = Use(q, () => S.Menu is BulkMenu);
                Check(ok, "basket " + q.Key); if (!ok) continue;
                if (q.Key == "bait:worm") { Frames(14); Shot("h_bulk"); }
                var m = (BulkMenu)S.Menu; var id = q.Key.Split(':'); long c = S.P.Coins, cost = m.Cost(12);
                int Have() => id[0] == "bait" ? S.P.Baits.GetValueOrDefault(id[1]) : S.P.Item(id[1]);
                int had = Have(), pack = id[0] == "bait" ? Items.BaitById[id[1]].Qty : 1;
                Frames(12); Key(KeyboardKey.One); Key(KeyboardKey.Two); Key(KeyboardKey.Space); Frames(2);
                Check(S.Menu == null && Have() == had + 12 * pack && S.P.Coins == c - cost, $"  12 at once for {cost}c");
            }
        });
        Try("hidden rods", () =>
        {
            foreach (var rd in Items.Rods.Where(r => r.Shop == "hidden" && r.Id != "skyline"))
            {
                bool ok = Use(At("niche", rd.Id), () => S.Menu is NicheMenu);
                Check(ok, "found " + rd.Id); if (!ok) continue;
                S.Menu = null; Frames(20); Shot("h_place_" + rd.Id);
                S.Menu = new NicheMenu(S, rd.Id); Frames(30); Shot("h_niche_" + rd.Id); Key(KeyboardKey.Enter); Frames(2);
                Check(S.P.Rods.Contains(rd.Id) && S.P.Rod == rd.Id, "  bought it");
            }
            var e = S.W.Npcs.First(n => n.Key == "edda"); Put(S, e.X - 12, e.Y + 3); Frames(60); Shot("h_summit");
        });
        Try("rods in hand", () =>
        {
            var at = World.Spot("willow", 0.5f, 8);
            foreach (var rd in Items.Rods) { if (!S.P.Rods.Contains(rd.Id)) S.P.Rods.Add(rd.Id); }
            int k = 0;
            foreach (var rd in Items.Rods) { Put(S, at.X, at.Y); S.Pl.Face = (Dir)(k++ % 4); S.AddToHotbar("rod:" + rd.Id, true, true); Frames(12); if (k % 6 == 1) Shot("h_rod_" + rd.Id); }
            S.Open(new BagMenu(S)); ((BagMenu)S.Menu).SetTab(1); Frames(20); Shot("h_bag_rods"); S.Menu = null;
            S.Open(new ShopMenu(S, "pip", "Pip")); Frames(20); Shot("h_shop"); S.Menu = null;
        });
        Try("crates", () =>
        {
            foreach (var c in Session.Crates)
            {
                S.P.AddItem("crate_" + c, 2); S.UseItem("crate_" + c); Frames(30); if (c == "gold") Shot("h_crate_shut"); Frames(90); Shot("h_crate_" + c);
                Check(S.Menu is CrateMenu && S.P.Item("crate_" + c) == 1, "opened a " + c + " crate"); S.Menu = null; Frames(1);
            }
            foreach (var c in Session.Crates)
            {
                double sum = 0; var r = new Random(5);
                for (int i = 0; i < 4000; i++) foreach (var l in S.CrateLoot(c, r)) { var q = l.Split(':'); sum += q[0] == "bait" ? Items.BaitById[q[1]].Price / (double)Items.BaitById[q[1]].Qty * int.Parse(q[2]) : Items.ItemById[q[1]].Price * int.Parse(q[2]); }
                Console.WriteLine($"  {c} crate: worth about {sum / 4000:0}c");
            }
        });
        Try("legends put on a show", () =>
        {
            Session.ShowReveals = true;
            foreach (var l in Session.Legends)
            {
                S.Result = null; S.Menu = null; S.P.Rods.Add("leviathan"); S.P.Rod = "leviathan"; S.AddToHotbar("rod:leviathan", true, true); S.P.Clock = l.Id is "nocturne" or "the_drowned_captain" ? 22 : 12;
                Put(S, l.X - 60, l.Y + 10, true); S.Boat.Heading = 0; S.Pl.Face = Dir.Right; Frames(30);
                S.Fish.Boss = l; S.Fish.Aim = new(1, 0); S.Fish.DebugBoss(l, new Vector2(l.X + 20, l.Y));
                Check(S.Fish.Rising && S.Busy, l.Id + " makes an entrance");
                Frames(62); Shot($"h_rise_{l.Id}_1"); Frames(44); Shot($"h_rise_{l.Id}_2"); Frames(150);
                Check(!S.Fish.Rising && S.Fish.State == "reel", "  then the fight starts");
                S.Fish.Phase = 2; S.Fish.Progress = 0.999f; S.Fish.BarX = Math.Clamp(S.Fish.FishX - S.Fish.BarW / 2, 0, 1 - S.Fish.BarW); Frames(2);
                for (int g = 0; g < 60 && S.Fish.State == "reel"; g++) { S.Fish.Progress = 0.999f; S.Fish.BarX = Math.Clamp(S.Fish.FishX - S.Fish.BarW / 2, 0, 1 - S.Fish.BarW); Frames(1); }
                Check(S.Fish.State == "haul", "  and out it comes"); Frames(30); Shot($"h_haul_{l.Id}_1"); Frames(40); Shot($"h_haul_{l.Id}_2"); Frames(36); Shot($"h_haul_{l.Id}_3"); Frames(90);
                Check(S.Result != null && S.Fish.State == "idle" && S.LegendBeaten(l.Id), "  into the bag"); if (l.Id == "magmaw") { Frames(30); Shot("h_result_boss"); }
                S.Result = null; S.P.Bag.Clear();
            }
            S.P.SetFlag("rise_magmaw"); var m = Session.Legends[5]; Put(S, m.X - 60, m.Y + 10, true); S.Fish.DebugBoss(m, new Vector2(m.X + 20, m.Y)); Frames(40); Key(KeyboardKey.Space); Frames(60);
            Check(!S.Fish.Rising, "seen before: it can be skipped"); S.Fish.Cancel();
            foreach (var (id, kg) in new[] { ("sunny_snapper", 2f), ("manta_ray", 120f) })
            {
                var at = World.Spot("willow", 0.5f, 8); Put(S, Deck.X, Deck.Y); S.Pl.Face = Dir.Right; S.Fish.Aim = new(1, 0); S.Fish.DebugStart(new FishItem { Fid = id, W = kg, Value = 10 }, new Vector2(Deck.X + 64, Deck.Y), "coast");
                for (int g = 0; g < 90 && S.Fish.State == "reel"; g++) { S.Fish.Progress = 0.999f; S.Fish.BarX = Math.Clamp(S.Fish.FishX - S.Fish.BarW / 2, 0, 1 - S.Fish.BarW); Frames(1); }
                Frames(14); Shot("h_fly_" + id); Frames(60); Check(S.Result?.Item.Fid == id, $"{id} flies into your hands"); S.Result = null;
            }
            Session.ShowReveals = false;
        });
        Try("finds", () =>
        {
            foreach (var i in World.Islands.Take(9))
            {
                Put(S, i.Cx * 16, i.Cy * 16); Frames(4); int tier = Session.IsleTier(i.Id);
                var mine = S.Finds.Where(f => f.Key.StartsWith("find_" + i.Id + "_")).ToList();
                Check(mine.Count == Session.FindsPerIsle, $"{i.Id}: {mine.Count} finds ({string.Join(", ", mine.Select(f => f.Key.Split('|')[1]))})");
                if (mine.Count == 0) continue;
                var q = mine[0]; Put(S, q.X, q.Y + 13); S.Pl.Face = Dir.Up; Frames(4); if (i.Id is "willow" or "coral") Shot("h_find_" + i.Id);
                Key(KeyboardKey.E); Frames(2);
                Check(!S.Finds.Contains(q) && S.FindsLeft(i.Id) == 2, "  picked one up");
            }
            var before = S.Finds.Select(f => (f.X, f.Y)).ToHashSet(); S.P.Day++; Put(S, World.Spot("willow", 0, 6).X, World.Spot("willow", 0, 6).Y); Frames(4);
            Check(S.Finds.Count == 3 && S.Finds.Any(f => !before.Contains((f.X, f.Y))), "new ones the next morning");
        });
        Try("chests", () =>
        {
            foreach (var key in new[] { "willow_peak", "castaway_chest", "frost_shelf", "marsh_chest" })
            {
                var c = At("chest", key); long had = S.P.Coins; S.TestOpen(c); Check(S.P.Coins > had && S.ChestEmpty(key), "opened " + key);
                had = S.P.Coins; S.TestOpen(c); Check(S.P.Coins == had, "  empty after that");
                S.P.Day += Session.ChestRest; S.TestOpen(c); Check(S.P.Coins > had, $"  {S.P.Coins - had}c five days later"); S.Toasts.Clear();
            }
        });
        Try("ferry", () =>
        {
            foreach (var d in S.W.Docks)
            {
                Check(Use(S.W.Props.First(q => q.Interact == "post" && q.Key == d.Region), () => S.Menu is PostMenu), "post at " + d.Region);
                if (d.Region == "willow") { Frames(12); Shot("h_post"); }
                S.Menu = null;
                foreach (var to in S.FerryStops(d.Region).ToList())
                {
                    S.TakeFerry(to); Frames(1);
                    if (S.Region != to.Region || S.W.Collides(S.Pl.Feet(S.Pl.X, S.Pl.Y)) || Vector2.Distance(new(S.Boat.X, S.Boat.Y), to.Moor) > 4) Check(false, $"ferry {d.Region} to {to.Region}");
                }
            }
            var w = S.W.Docks[0]; Console.WriteLine("  fares from Willowmere: " + string.Join(", ", S.FerryStops("willow").Select(d => $"{d.Region} {S.FerryPrice(w, d)}c")));
        });
        Try("arcade", () =>
        {
            S.Fade = 0;
            foreach (var who in new[] { "dot", "momo" })
            {
                S.Menu = new ArcadeMenu(S, who); Frames(20); Shot("h_arcade_" + who);
                foreach (var g in who == "dot" ? new[] { "crabs", "rings" } : new[] { "lights" })
                {
                    var m = new ArcadeMenu(S, who); S.Menu = m; m.Start(g); Frames(g == "lights" ? 75 : 130); Shot("h_game_" + g);
                    float t = 0;
                    while (t < 120 && S.P.Stat("tickets") == 0 && S.P.Records.GetValueOrDefault("arcade_" + g) == 0)
                    {
                        if (g == "crabs") { foreach (var k in new[] { KeyboardKey.Q, KeyboardKey.S, KeyboardKey.C, KeyboardKey.E, KeyboardKey.Z }) Input.SimPressed.Add(k); }
                        if (g == "rings" && (int)(t * 60) % 70 == 0) Input.SimPressed.Add(KeyboardKey.Space);
                        if (g == "lights" && m.MyTurn && (int)(t * 60) % 10 == 0) Input.SimPressed.Add(new[] { KeyboardKey.Left, KeyboardKey.Up, KeyboardKey.Down, KeyboardKey.Right }[m.NextNote]);
                        Frames(1); t += 1 / 60f;
                    }
                    Frames(60); Shot("h_score_" + g);
                    Check(S.P.Records.GetValueOrDefault("arcade_" + g) > 0 && S.P.Stat("tickets") > 0, $"{g}: {S.P.Records.GetValueOrDefault("arcade_" + g)} points, {S.P.Stat("tickets")} tickets in {t:0} s");
                    S.P.Stats["tickets"] = 0;
                }
            }
            Check(S.PlaysLeft == Session.PlaysPerDay - 3, "three of today's games used");
            S.Menu = null;
        });
        Try("traders", () =>
        {
            S.P.Bag.Clear();
            S.P.Bag.Add(new FishItem { Uid = 901, Fid = "old_boot", W = 1, Value = 10 }); S.P.Bag.Add(new FishItem { Uid = 902, Fid = "lily_perch", W = 1, Value = 20 }); S.P.Bag.Add(new FishItem { Uid = 903, Fid = "manta_ray", W = 200, Value = 100 });
            foreach (var who in new[] { "rusty", "greta", "olive", "coco", "robin", "edda", "dot", "momo" })
            {
                var n = S.W.Npcs.First(x => x.Key == who); Put(S, n.X + 14, n.Y + 4); S.Pl.Face = Dir.Left; Frames(50); Shot("h_meet_" + who);
                S.Menu = new NpcMenu(S, n); Frames(30); Shot("h_talk_" + who); S.Menu = null;
            }
            S.Menu = new SellMenu(S, "Greta", f => f.W >= 30, 1.2f, "x"); Frames(10); Shot("h_sell_greta"); S.Menu = null;
        });
        Console.WriteLine(fails == 0 ? "ALL GOOD" : $"{fails} FAILED");
    }
}

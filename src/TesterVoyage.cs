using System.Numerics;
using Raylib_cs;

namespace Driftwood;

/// <summary>Checks the grand voyage from the first wall to the last legend (DI_QUICK=7).</summary>
public static partial class Tester
{
    static void Put(Session S, float x, float y, bool boat = false)
    {
        S.P.InBoat = S.Boat.Occupied = boat; S.Boat.Vx = S.Boat.Vy = 0;
        S.Pl.X = x; S.Pl.Y = y; if (boat) { S.Boat.X = x; S.Boat.Y = y; }
        S.CamX = x - Game.VW / 2; S.CamY = y - Game.VH / 2; Input.SimDown.Clear();
    }

    /// <summary>Plays the reel like a decent human: hold when the fish is above the bar's middle.</summary>
    static bool Fight(Session S, float limit = 90, string shot = null)
    {
        float t = 0; int leaps = 0;
        while (S.Fish.State == "reel" && t < limit)
        {
            var F = S.Fish; float ahead = F.BarX + F.BarW / 2 + F.BarV * 0.16f;
            if (F.FishX > ahead) Input.SimDown.Add(KeyboardKey.Space); else Input.SimDown.Remove(KeyboardKey.Space);
            Frames(1); t += 1 / 60f;
            if (shot != null && F.LeapT > 0.45f && F.LeapT < 0.6f && leaps == 0) { leaps++; Shot(shot + "_leap"); }
            if (shot != null && F.Move != null && F.MoveT > 1.2f && leaps == 1) { leaps++; Shot(shot + "_move"); }
        }
        Input.SimDown.Remove(KeyboardKey.Space);
        fightT = t;
        return S.Result is { Snapped: false };
    }
    static float fightT;

    /// <summary>One number for the whole world (DI_QUICK=hash). It has to be the same on every kind of computer, or friends would walk through each other's trees.</summary>
    static void WorldHash()
    {
        Game.StartSession(new Profile { Name = "Robin" }, 2);
        var S = ((PlayScreen)Game.Screen).S; ulong h = 14695981039346656037; int n = 0;
        void Add(string v) { foreach (char c in v) h = (h ^ c) * 1099511628211; n++; }
        for (int y = 0; y < World.H; y++) for (int x = 0; x < World.W; x++) Add($"{S.W.At(x, y)}{S.W.RegionAt(x, y)}{S.W.Flat(x, y)}");
        Console.WriteLine($"tiles {h:x16} ({n})"); n = 0;
        foreach (var p in S.W.Props) Add($"{p.Kind}|{p.Key}|{MathF.Round(p.X)}|{MathF.Round(p.Y)}|{p.Solid?.X:0}|{p.Solid?.Width:0}");
        Console.WriteLine($"things {h:x16} ({n})"); n = 0;
        foreach (var c in S.W.Npcs) Add($"{c.Key}|{c.X:0}|{c.Y:0}"); foreach (var l in Session.Legends) Add($"{l.Id}|{l.X:0}|{l.Y:0}"); foreach (var b in S.W.Balls) Add($"{b.X:0}|{b.Y:0}"); foreach (var c in S.Courses) foreach (var g in c.Gates) Add($"{g.X:0}|{g.Y:0}");
        Console.WriteLine($"everyone {h:x16} ({n})");
    }

    static void Voyage()
    {
        fails = 0; Console.WriteLine("VOYAGE"); Session.ShowReveals = true;
        var p = new Profile { Name = "Robin" }; p.Flags.Add("intro");
        Game.StartSession(p, 2);
        var S = ((PlayScreen)Game.Screen).S; S.Menu = null; S.P.WeatherLeft = 999; S.P.Clock = 11;
        S.AcceptQuest("first_cast", true);

        Try("walls", () =>
        {
            foreach (var q in World.Seals)
            {
                // sail straight at it from eight sides
                int held = 0, tried = 0;
                for (int k = 0; k < 8; k++)
                {
                    float a = k * MathF.PI / 4, x = q.Cx + MathF.Cos(a) * q.Rx * 1.25f, y = q.Cy + MathF.Sin(a) * q.Ry * 1.25f;
                    if (x < 40 || y < 40 || x > World.W * 16 - 40 || y > World.SeaH * 16 - 40 || S.W.BoatBlocked(new Rectangle(x - 20, y - 14, 40, 28))) continue;
                    if (World.Seals.Any(z => z != q && z.Reach(x, y) < 1.1f)) continue;
                    tried++; Put(S, x, y, true);
                    if (MathF.Cos(a) > 0.3f) Input.SimDown.Add(KeyboardKey.A); if (MathF.Cos(a) < -0.3f) Input.SimDown.Add(KeyboardKey.D);
                    if (MathF.Sin(a) > 0.3f) Input.SimDown.Add(KeyboardKey.W); if (MathF.Sin(a) < -0.3f) Input.SimDown.Add(KeyboardKey.S);
                    Frames(260);
                    if (q.Reach(S.Boat.X, S.Boat.Y) > 0.97f) held++;
                    if (k == 2) { S.Toasts.RemoveAll(_ => false); Shot("v_wall_" + q.Id); }
                }
                Input.SimDown.Clear();
                Check(held == tried && tried > 0, $"the wall around {q.Id} holds ({held}/{tried})");
            }
            Put(S, World.SealById["frost"].Cx, World.SealById["frost"].Cy + World.SealById["frost"].Ry * 1.08f, true); S.Pl.Face = Dir.Up;
            S.Fish.Press(null); S.Fish.Power = 1; S.Fish.Release(); Frames(40);
            Check(S.Fish.State == "idle", "you can't fish through a wall");
        });

        Try("chain", () =>
        {
            var order = new List<string>();
            Put(S, 97 * 16, 113 * 16);
            S.P.Quests.Clear();
            for (int guard = 0; guard < 40; guard++)
            {
                var q = Quests.All.FirstOrDefault(q => q.Main && S.QuestAvailable(q));
                if (q == null) break;
                var giver = S.W.Npcs.First(n => n.Key == q.Giver);
                string reg = S.W.RegionAt((int)(giver.X / 16), (int)(giver.Y / 16));
                Check(S.IsOpen(reg), $"{q.Id}: {q.Giver} can be reached ({reg})");
                if (!S.P.Visited.Contains(reg)) S.P.Visited.Add(reg);
                S.AcceptQuest(q.Id, true);
                foreach (var o in q.Objectives)
                {
                    string z = o.Type == "catch_species" ? FishData.ById[o.Target].Zone : o.Type == "catch_zone" ? o.Target : null;
                    if (o.Type == "legend") Check(S.LegendAwake(Session.Legends.First(l => l.Id == o.Target)), $"{q.Id}: {o.Target} is out there");
                    if (o.Type == "find") { int n = S.W.Props.Count(r => r.Kind == "questobj" && r.Key.StartsWith(o.Target + "#")); Check(n >= o.Count, $"{q.Id}: {n} x {o.Target} in the world"); }
                }
                S.CompleteQuest(q.Id); order.Add(q.Id);
                bool shot = q.Id is "marsh_light" or "reef_song" or "starfall";
                if (shot) { Frames(150); Shot("v_reveal_" + q.Id); }
                for (int i = 0; i < 60 && (S.Busy || i < 2); i++) Frames(10);
                Check(!S.Busy, $"{q.Id}: the reveal ends");
            }
            Console.WriteLine("   story: " + string.Join(" > ", order));
            Check(order.Count == Quests.All.Count(q => q.Main), $"the whole story can be played ({order.Count})");
            Check(World.Seals.All(S.IsOpen), "every sea is open at the end");
            foreach (var q in Quests.All.Where(q => !q.Main)) Check(q.Requires.All(Quests.ById.ContainsKey), q.Id + " requires real quests");
        });

        Try("hunts", () =>
        {
            S.P.Quests.Clear(); S.P.QuestsDone.RemoveAll(q => Hunt.All.Values.Any(h => h.Quest == q));
            S.P.Flags.RemoveAll(f => f.StartsWith("found_"));
            foreach (var (g, h) in Hunt.All)
            {
                S.P.Quests[h.Quest] = new int[Quests.ById[h.Quest].Objectives.Length]; S.ApplyWorldFlags(); S.P.Clock = h.Night ? 22 : 11;
                int got = 0, all = 0;
                foreach (var o in S.W.Props.Where(r => r.Kind == "questobj" && r.Key.StartsWith(g + "#")).ToList())
                {
                    all++;
                    bool ok = false;
                    foreach (var (dx, dy, f) in new[] { (0, 12, Dir.Up), (0, 16, Dir.Up), (-14, 0, Dir.Right), (14, 0, Dir.Left), (0, -10, Dir.Down), (0, 2, Dir.Up) })
                    {
                        float x = o.X + dx, y = o.Y + dy;
                        if (S.W.Collides(S.Pl.Feet(x, y), true)) continue;
                        Put(S, x, y); S.Pl.Face = f; Frames(2);
                        if (S.Target != o) continue;
                        Key(KeyboardKey.E); Frames(2); ok = S.P.Flag("found_" + o.Key); S.Menu = null; break;
                    }
                    if (ok) got++; else Console.WriteLine($"     missed {o.Key} at {o.X / 16:0.0},{o.Y / 16:0.0}");
                }
                Check(got == all && all > 0, $"{g}: all {all} can be found");
                S.P.Quests.Remove(h.Quest);
            }
            S.P.Clock = 11; Frames(1);
        });

        Try("chests", () =>
        {
            foreach (var c in S.W.Props.Where(q => q.Kind == "chest"))
            {
                long before = S.P.Coins; string reg = S.W.RegionAt((int)(c.X / 16), (int)(c.Y / 16));
                bool stood = false;
                foreach (var (dx, dy) in new[] { (0, 10), (0, 14), (-14, 0), (14, 0), (0, -8) }) if (!S.W.Collides(S.Pl.Feet(c.X + dx, c.Y + dy), true)) stood = true;
                Put(S, c.X, c.Y + 12); for (int i = 0; i < 4; i++) S.TestOpen(c);
                Check(S.P.Flag("chest_" + c.Key) && stood, $"chest {c.Key} ({reg}): +{S.P.Coins - before}c");
            }
        });

        Try("legends", () =>
        {
            S.P.Stats.Clear(); S.P.Flags.RemoveAll(f => f.StartsWith("legend_")); S.P.Stats["paid"] = S.P.Level;
            if (!S.P.QuestsDone.Contains("sunken_song")) S.P.QuestsDone.Add("sunken_song");
            var rods = new[] { "clover", "coral", "sakura", "phantom", "phantom", "magma", "moon", "tidecaller" };
            for (int i = 0; i < Session.Legends.Length; i++)
            {
                var l = Session.Legends[i]; S.P.Clock = i % 3 == 2 ? 21 : 13;
                S.P.Rods = new() { rods[i] }; S.P.Rod = rods[i]; S.P.Hotbar[0] = "rod:" + rods[i]; S.P.HotbarSel = 0; S.P.Enchants.Clear(); S.P.Perks.Clear();
                Check(S.MaxKg >= l.Fish.WMax, $"{rods[i]} can hold {l.Id}");
                // come alongside and cast for real
                Put(S, l.X - 70, l.Y, true); S.Boat.Heading = 0; S.Pl.Face = Dir.Right; Frames(60); Shot("v_legend_" + l.Id);
                Check(S.LegendNear == l, $"{l.Id} shows itself");
                bool hooked = false;
                for (int k = 0; k < 12 && !hooked; k++)
                {
                    var (at, _) = S.LegendAt(l); S.Fish.Cancel(); Put(S, l.X + 4, l.Y + 72, true); S.Boat.Heading = 0; Frames(2);
                    S.Fish.Press(S.LegendAt(l).at); S.Fish.State = "charge"; S.Fish.Power = Math.Clamp((Vector2.Distance(at, new(S.Pl.X, S.Pl.Y - 4)) - 20) / 80f, 0, 1); S.Fish.Release();
                    for (int f = 0; f < 240 && S.Fish.State is "cast" or "wait"; f++) Frames(1);
                    if (S.Fish.State == "bite" && S.Fish.Boss == l) { Key(KeyboardKey.Space); hooked = S.Fish.State == "reel"; }
                }
                Check(hooked, $"{l.Id} takes the bait");
                int tries = 0; bool won = false;
                for (; tries < 6 && !won; tries++)
                {
                    if (tries > 0) { S.Result = null; S.Fish.Boss = l; S.Fish.DebugBoss(l, S.Fish.Bob); }
                    won = Fight(S, 120, tries == 0 ? "v_fight_" + l.Id : null);
                }
                Check(won, $"{l.Id} can be beaten (try {tries}, {fightT:0}s)");
                if (i is 2 or 7) { S.ResultT = 1.4f; Frames(2); Shot("v_won_" + l.Id); }
                S.Result = null; S.Menu = null; Frames(2);
                Check(S.LegendBeaten(l.Id) && !S.LegendAwake(l), $"{l.Id} rests afterwards");
            }
            Check(S.P.Hats.Contains("o:knight") && S.P.Hats.Contains("halo"), "legend outfits handed out");
            Put(S, 97 * 16, 113 * 16);
        });

        Try("maps", () =>
        {
            for (int k = 0; k < 8; k++)
            {
                S.P.Items["treasure_map"] = 1; var t = S.MapTarget(true);
                Check(t != null, "a map leads somewhere"); if (t is not var (x, y)) continue;
                string reg = S.W.RegionAt(x, y);
                if (k == 0) { S.Open(new TreasureMenu(S)); Frames(70); Shot("v_treasure_map"); S.Menu = null; }
                Put(S, x * 16 + 8, y * 16 + 18); S.Pl.Face = Dir.Up; Frames(40);
                if (k < 2) Shot("v_dig_" + k);
                long c = S.P.Coins;
                for (int h = 0; h < 4; h++) { Key(KeyboardKey.E); Frames(3); S.Menu = null; }
                Check(S.DigSpot == null && S.P.Coins > c, $"dug up {S.P.Coins - c}c on {reg}");
            }
            Check(S.P.Hats.Contains("pirate"), "pirate hat after five digs");
        });

        Try("rods", () =>
        {
            foreach (var r in Items.Rods)
            {
                S.P.Rods = new() { r.Id }; S.P.Rod = r.Id; S.P.Hotbar[0] = "rod:" + r.Id; S.P.HotbarSel = 0; S.P.Weather = "rain"; S.P.Baits.Clear(); S.P.Bait = null; S.Result = null; S.Menu = null;
                foreach (var z in new[] { "lotus", "ghost", "ruins", "ocean" }) { S.Fish.DebugStart(null, new Vector2(S.Pl.X, S.Pl.Y + 60), z); S.Fish.Update(0.1f, true); S.Fish.Cancel(); }
            }
            S.P.Weather = "clear";
            // every line, side by side
            S.Pl.X = 99 * 16 + 8; S.Pl.Y = 124 * 16 + 8; S.Pl.Face = Dir.Down; Frames(40);
            foreach (var id in new[] { "mosswood", "sakura", "festival", "phantom", "harpoon", "clockwork", "tidecaller", "prism", "storm", "leviathan" })
            {
                S.P.Rods = new() { id }; S.P.Rod = id; S.P.Hotbar[0] = "rod:" + id; S.Fish.Cancel(); S.Pl.Face = Dir.Right; S.Fish.Aim = new(1, 0);
                S.Fish.Bob = new Vector2(S.Pl.X + 70, S.Pl.Y + 16); S.Fish.State = "wait"; S.Fish.T = 9; Frames(30); Crop("v_rod_" + id, S, S.Pl.X + 34, S.Pl.Y - 4, 110, 60, 3);
            }
            S.Fish.Cancel();
            // mastery
            S.P.Stats.Clear(); S.P.Stats["paid"] = S.P.Level; float kg = S.MaxKg;
            for (int i = 0; i < 30; i++) { S.P.Bag.Clear(); S.OnCatch(new CatchResult { Item = new FishItem { Fid = "pond_minnow", W = 0.1f, Value = 5 }, Zone = "pond" }); S.Result = null; }
            Check(S.RodStars == 2 && S.MaxKg > kg, "thirty fish: two stars on the rod");
        });

        Try("levels", () =>
        {
            var old = new Profile { Name = "Old", Level = 22 }; old.Flags.Add("intro"); old.MapVersion = 2; old.Visited.AddRange(new[] { "willow", "coral", "starfall" }); old.QuestsDone.AddRange(new[] { "first_cast", "gear_up", "set_sail", "marsh_light", "reef_song", "frozen_glow", "ember_heart", "the_lighthouse" });
            Game.StartSession(old, 2); var O = ((PlayScreen)Game.Screen).S; O.Menu = null;
            Check(old.Hats.Contains("o:robe") && old.Hats.Contains("hat:shark".Split(':')[1]) && old.Hats.Contains("o:flowers"), "an old level 22 character gets the clothes it earned");
            Check(O.IsOpen("trench") && O.IsOpen("coral") && O.IsOpen("starfall") && O.QuestAvailable(Quests.ById["paper_lights"]) && O.QuestAvailable(Quests.ById["starfall"]), "old saves can go on");
            var hop = new Profile { Name = "Hop", Level = 3, MapVersion = 2 }; hop.Flags.Add("intro"); hop.Visited.AddRange(new[] { "willow", "starfall", "marsh" });
            Game.StartSession(hop, 2); var H = ((PlayScreen)Game.Screen).S;
            Check(!H.IsOpen("starfall") && !H.IsOpen("coral") && hop.Visited.Contains("marsh"), "an old save that skipped ahead has to sail the story too");
            Game.StartSession(old, 2); O = ((PlayScreen)Game.Screen).S; O.Menu = null;
            Session.ShowLevelCard = true;
            O.AddXp(FishData.XpToNext(22) + FishData.XpToNext(23) + FishData.XpToNext(24)); Frames(70);
            Check(O.Menu is LevelMenu && old.Boats.Contains("dragonboat"), "level 25: the card, and a dragon boat"); Shot("v_level"); O.Menu = null; Session.ShowLevelCard = false;
            O.Open(new PerkMenu(O)); Frames(10); Shot("v_perks"); O.Menu = null;
            O.P.Visited.Clear(); O.P.QuestsDone.Clear(); O.P.QuestsDone.AddRange(new[] { "first_cast", "gear_up", "set_sail", "marsh_light" }); O.P.Flags.Remove("open_trench"); O.P.Visited.AddRange(new[] { "willow", "marsh", "coral" });
            O.Open(new MapMenu(O)); Frames(10); Shot("v_map"); O.Menu = null;
            var b = new BestiaryMenu(O); O.Open(b); b.SetPage(FishData.Zones.ToList().FindIndex(z => z.Id == "legend")); Frames(6); Shot("v_bestiary"); O.Menu = null;
            O.P.Rods.AddRange(new[] { "mosswood", "sakura", "phantom", "harpoon" }); O.P.Stats["rod_sakura"] = 80; O.P.Enchants["sakura"] = "glimmer"; var bag = new BagMenu(O); O.Open(bag); bag.SetTab(1); Frames(6); Shot("v_rods"); O.Menu = null;
            foreach (var n in new[] { "hana", "taro", "willa", "bones", "thalia", "atlas", "fen" }) { O.P.QuestsDone = Quests.All.Where(q => q.Main && q.Giver != n).Select(q => q.Id).ToList(); var npc = O.W.Npcs.First(x => x.Key == n); Put(O, npc.X, npc.Y + 18); Frames(30); var m = new NpcMenu(O, npc); O.Menu = m; m.SkipLines(); Frames(6); Shot("v_npc_" + n); O.Menu = null; }
            foreach (var n in new[] { "fen", "hana", "willa", "bones", "thalia" }) { O.Menu = new ShopMenu(O, n, Npcs.Name(n)); Frames(5); Shot("v_shop_" + n); O.Menu = null; }
        });
        Console.WriteLine(fails == 0 ? "ALL OK" : $"{fails} FAILURES");
    }
}

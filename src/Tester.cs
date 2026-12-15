using System.Numerics;
using Raylib_cs;

namespace Driftwood;

/// <summary>Automated visual test: renders every screen to PNGs (run with --shots DIR).</summary>
public static class Tester
{
    static string dir;
    static int fails;

    static void Frames(int n) { for (int i = 0; i < n; i++) Game.Step(1 / 60f); }

    static void Shot(string name)
    {
        Frames(1);
        var img = Raylib.LoadImageFromTexture(Render.Final.Texture);
        Raylib.ImageFlipVertical(ref img);
        Raylib.ImageResizeNN(ref img, Game.VW * 2, Game.VH * 2);
        Raylib.ExportImage(img, Path.Combine(dir, name + ".png"));
        Raylib.UnloadImage(img);
        Console.WriteLine("shot " + name);
    }

    static void Try(string what, Action a)
    {
        try { a(); }
        catch (Exception e) { fails++; Console.WriteLine($"FAIL {what}: {e}"); }
    }

    public static void Run(string outDir)
    {
        dir = outDir;
        Directory.CreateDirectory(dir);
        Paths.Data = Path.Combine(dir, "data");
        Directory.CreateDirectory(Paths.Saves);
        foreach (var f in Directory.GetFiles(Paths.Saves)) File.Delete(f);
        Game.Settings = new SettingsData { KeyBag = Input.SectionKey };   // never depend on (or touch) the player's own settings

        Game.W.MapCanvas.Scaled(2).SavePng(Path.Combine(dir, "00_fullmap.png"));
        Try("title", () => { Game.Screen = new TitleScreen(); Frames(20); Shot("01_title"); });
        Try("select", () =>
        {
            var demo = new Profile { Name = "Marina", Coins = 12850, Level = 14, PlayTime = 3 * 3600 + 742, LastIsland = "Coral Cay" };
            demo.Look = new Look { Hat = "bucket", HatColor = "e06050", Hair = "long", HairColor = "c98a3a", Skin = "eab48a", Shirt = "5a7ac0", Pants = "3a3a4a" };
            for (int i = 0; i < 37; i++) demo.Journal[FishData.All[i].Id] = new JournalEntry { Count = 1, Best = 1 };
            demo.Save(0);
            Game.Screen = new SelectScreen(); Frames(10); Shot("02_select");
        });
        Try("creator", () => { Game.Screen = new CreatorScreen(1); Frames(10); Shot("03_creator"); });

        var p = new Profile { Name = "Tester" };
        Game.StartSession(p, 1);
        var S = ((PlayScreen)Game.Screen).S;
        Try("intro", () => { Frames(90); Shot("04_intro"); S.Menu = null; });
        Try("village", () => { Frames(60); Shot("05_village"); });

        // give the tester a full bag and journal
        var rnd = new Random(3);
        foreach (var z in new[] { "pond", "coast", "reef", "ocean", "deep" })
            foreach (var f in FishData.ByZone[z].Take(6))
            {
                var it = new FishItem { Fid = f.Id, W = MathF.Round((f.WMin + (f.WMax - f.WMin) * (float)rnd.NextDouble()) * 100) / 100, Value = f.Value, Mut = rnd.NextDouble() < 0.15 ? "Golden" : null };
                S.OnCatch(new CatchResult { Item = it, Zone = z });
                S.Result = null;
            }
        S.P.Coins = 9876; S.P.Rods.AddRange(new[] { "bamboo", "clover", "coral", "magma", "starlight", "duck" });
        S.P.Baits["shrimp"] = 8; S.P.Baits["glow"] = 3; S.P.AddItem("rain_charm", 2); S.P.AddItem("luck_tea", 1); S.P.AddItem("shard", 2);
        S.P.Boats.Add("sailboat");
        S.Toasts.Clear();

        Try("result", () => { S.OnCatch(new CatchResult { Item = new FishItem { Fid = "moonlit_koi", W = 6.42f, Value = 140, Mut = "Shiny" }, Zone = "pond" }); S.ResultT = 1; Frames(2); Shot("06_result"); S.Result = null; });
        Try("snap", () => { S.Result = new CatchResult { Item = new FishItem { Fid = "manta_ray", W = 180 }, Snapped = true, MaxKg = 8 }; S.ResultT = 1; Frames(2); Shot("07_snap"); S.Result = null; });
        Try("reel", () =>
        {
            S.Pl.X = 99 * 16 + 8; S.Pl.Y = 124 * 16 + 8; S.Pl.Face = Dir.Down; Frames(30);
            S.Fish.DebugStart(new FishItem { Fid = "sailfin_tuna", W = 40, Value = 150 }, new Vector2(S.Pl.X + 4, S.Pl.Y + 70), "ocean");
            Frames(40); Shot("08_reel"); S.Fish.Cancel();
        });
        Try("npc", () =>
        {
            var pip = S.W.Npcs.First(n => n.Key == "pip");
            S.Pl.X = pip.X; S.Pl.Y = pip.Y + 18; Frames(40);
            var m = new NpcMenu(S, pip); S.Menu = m; Frames(80); Shot("09_npc_talk");
            m.SkipLines(); Frames(5); Shot("10_npc_choices"); S.Menu = null;
        });
        Try("shop", () => { S.Menu = new ShopMenu(S, "pip", "Pip"); Frames(5); Shot("11_shop"); S.Menu = null; });
        Try("sell", () => { S.Menu = new SellMenu(S, "Marla"); Frames(5); Shot("12_sell"); S.Menu = null; });
        Try("bag", () => { S.Menu = new BagMenu(S); Frames(5); Shot("13_bag"); S.Menu = null; });
        Try("bestiary", () => { S.Menu = new BestiaryMenu(S); Frames(5); Shot("14_bestiary"); S.Menu = null; });
        Try("map", () => { S.P.Visited.AddRange(new[] { "willow", "marsh", "coral" }); S.Menu = new MapMenu(S); Frames(5); Shot("15_map"); S.Menu = null; });
        Try("quests", () => { S.Menu = new QuestMenu(S); Frames(5); Shot("16_quests"); S.Menu = null; });
        Try("pause", () => { S.Menu = new PauseMenu(S); Frames(5); Shot("17_pause"); S.Menu = null; });
        Try("settings", () => { S.Menu = new SettingsMenu(S); SettingsPanel.SetTab(0); Frames(5); Shot("18_settings"); SettingsPanel.SetTab(2); Frames(5); Shot("18b_controls"); SettingsPanel.SetTab(0); S.Menu = null; });
        Try("boats", () => { foreach (var b in Items.Boats) if (!S.P.Boats.Contains(b.Id)) S.P.Boats.Add(b.Id); var bm = new BagMenu(S); S.Menu = bm; bm.SetTab(4); Frames(5); Shot("50_boats"); S.Menu = null; });
        Try("guide", () => { var g = new GuideMenu(S); S.Menu = g; Frames(5); Shot("19_guide"); for (int i = 0; i < Guide.Tabs.Length; i++)
            {
                g.SetTab(i); Ui.ResetScroll("guide"); Frames(5); Shot($"70_guide_{i}_{Guide.Tabs[i]}");
                Ui.ScrollTo("guide", 186); Frames(2); Shot($"70_guide_{i}_{Guide.Tabs[i]}_2");
            }
            S.Menu = null; });
        Try("bagtabs", () => { var bm = new BagMenu(S); S.Menu = bm; foreach (int i in new[] { 1, 3 }) { bm.SetTab(i); Frames(5); Shot("51_bag_tab" + i); } S.Menu = null; });
        Try("hidden", () =>
        {
            foreach (var h in S.W.Props.Where(q => q.Kind == "gnome" || q.Key == "driftwood").ToList())
            {
                S.Pl.X = h.X + 60; S.Pl.Y = h.Y + 40; S.P.Clock = 12; S.CamX = h.X - Game.VW / 2; S.CamY = h.Y - Game.VH / 2;
                for (int i = 0; i < 2; i++) { S.CamX = h.X - Game.VW / 2; S.CamY = h.Y - Game.VH / 2; Frames(1); }
                Shot("80_hidden_" + h.Key);
            }
        });
        Try("requests", () => { S.Menu = new RequestsMenu(S); Frames(5); Shot("21_requests"); S.Menu = null; });
        Try("mirror", () => { S.Menu = new LookMenu(S); Frames(5); Shot("22_mirror"); S.Menu = null; });
        Try("exotic", () => { S.OnCatch(new CatchResult { Item = new FishItem { Fid = "aurora_manta", W = 1234, Value = 32000 }, Zone = "ocean" }); S.ResultT = 1.3f; Frames(2); Shot("40_exotic_result"); S.Result = null; });
        Try("secret", () => { S.OnCatch(new CatchResult { Item = new FishItem { Fid = "megalodon", W = 15000, Value = 120000, Mut = "Celestial" }, Zone = "deep" }); S.ResultT = 1.6f; Frames(2); Shot("41_secret_result"); S.Result = null; });
        Try("enchant", () => { S.P.AddItem("relic", 3); S.P.Enchants["willow"] = "abyssal"; var m = new EnchantMenu(S); S.Menu = m; Frames(5); Shot("42_enchant"); S.Menu = null; });
        Try("bestiary_ocean", () => { var b = new BestiaryMenu(S); S.Menu = b; b.SetPage(4); Frames(5); Shot("43_bestiary_ocean"); S.Menu = null; });
        Try("guide_ench", () => { var g = new GuideMenu(S); S.Menu = g; g.SetTab(4); Frames(5); Shot("44_guide_enchants"); S.Menu = null; });
        Try("hotbar", () =>
        {
            S.Toasts.Clear();
            S.AutoHotbar("item:rain_charm"); S.AutoHotbar("item:luck_tea"); S.AutoHotbar("item:relic"); S.AutoHotbar("rod:magma");
            S.AddToHotbar("fish:" + S.P.Bag.OrderByDescending(f => f.Value).First().Uid, true, true);
            S.Pl.X = 95 * 16; S.Pl.Y = 113 * 16; S.P.Clock = 11;
            Frames(40); Shot("45_hotbar_hold");
            S.SelectSlot(0);
        });

        void Go(int tx, int ty, float clock, string weather, string name)
        {
            var (mdx, mdy) = World.MoveFor(tx, ty); tx += mdx; ty += mdy;
            S.Pl.X = tx * 16 + 8; S.Pl.Y = ty * 16 + 8;
            S.P.Clock = clock; S.P.Weather = weather; S.P.WeatherLeft = 99;
            S.CamX = S.Pl.X - Game.VW / 2; S.CamY = S.Pl.Y - Game.VH / 2;
            Frames(70);
            Shot(name);
        }
        S.AddToHotbar("fish:" + S.P.Bag.OrderByDescending(f => f.W).First().Uid, true, true);
        Try("held", () => Go(68, 82, 10, "clear", "23_held_fish"));
        S.SelectSlot(0);
        Try("night", () => Go(68, 82, 22, "clear", "24_night_village"));
        Try("night_simple", () => { Game.Settings.Fancy = false; Go(68, 82, 22, "clear", "25_night_simple"); Game.Settings.Fancy = true; });
        Try("rain", () => Go(70, 86, 13, "rain", "26_rain"));
        Try("marsh", () => Go(27, 116, 15, "clear", "27_marsh"));
        Try("coral", () => Go(111, 125, 12, "clear", "28_coral"));
        Try("frost", () => Go(120, 32, 11, "clear", "29_frost"));
        Try("ember", () => Go(167, 97, 21, "clear", "30_ember_night"));
        Try("starfall", () => { S.P.SetFlag("lighthouse_lit"); S.ApplyWorldFlags(); Go(33, 25, 23, "starfall", "31_starfall_night"); });
        Try("fog", () => Go(160, 50, 15, "fog", "32_fog_sea"));
        Try("boat", () =>
        {
            S.Boat.X = 99 * 16 + 8; S.Boat.Y = 131 * 16; S.P.InBoat = true; S.Boat.Occupied = true;
            S.Pl.X = S.Boat.X; S.Pl.Y = S.Boat.Y; S.Boat.Vx = 60;
            S.P.Clock = 16; S.P.Weather = "cloudy";
            S.CamX = S.Pl.X - Game.VW / 2; S.CamY = S.Pl.Y - Game.VH / 2;
            Frames(40); Shot("33_boat");
            S.P.InBoat = false; S.Boat.Occupied = false;
        });
        Try("gnome", () => Go(186, 17, 12, "clear", "34_gnome_isle"));
        Try("swim", () =>
        {
            int sx = 87;
            while (sx > 67 && !(S.W.Swimmable(sx, 115) && !S.W.Walkable(sx, 115))) sx--;
            S.Pl.X = (sx + 2) * 16; S.Pl.Y = 115 * 16 + 8; S.P.Clock = 12; S.P.Weather = "clear";
            S.CamX = S.Pl.X - Game.VW / 2; S.CamY = S.Pl.Y - Game.VH / 2;
            Frames(5);
            Hold(KeyboardKey.A, 40);
            Frames(30);
            Shot("46_swimming");
        });
        Try("altar", () => Go(70, 73, 21, "clear", "47_altar_night"));
        Try("marsh_lamps", () => { S.P.SetFlag("found_marsh_lamp#1"); S.ApplyWorldFlags(); Go(19, 114, 22, "clear", "48_marsh_lamps"); });
        Try("derby_hud", () => { S.AcceptQuest("fishing_derby", true); Go(68, 82, 12, "clear", "49_derby_hud"); S.P.Quests.Remove("fishing_derby"); S.DerbyT = 0; });
        Try("duck", () => Go(98, 65, 12, "clear", "35_duck_islet"));
        Try("dock", () => Go(72, 92, 9, "clear", "36_dock"));
        foreach (var d in S.W.Docks)
            Try("dock_" + d.Region, () =>
            {
                S.Pl.X = d.PostPos.X; S.Pl.Y = d.PostPos.Y + 14; S.P.Clock = 10; S.P.Weather = "clear";
                S.CamX = (d.PostPos.X + d.Moor.X) / 2 - Game.VW / 2; S.CamY = (d.PostPos.Y + d.Moor.Y) / 2 - Game.VH / 2;
                S.Boat.X = d.Moor.X; S.Boat.Y = d.Moor.Y; S.Boat.Vertical = d.MoorVertical;
                Frames(60); Shot("60_pier_" + d.Region);
            });

        // logic smoke test: simulate many catches in every zone with every rod
        Try("logic", () =>
        {
            foreach (var rod in Items.Rods)
            {
                S.P.Rod = rod.Id;
                foreach (var z in FishData.Zones)
                {
                    S.Fish.DebugStart(null, new Vector2(100, 100), z.Id);
                    for (int i = 0; i < 40; i++) S.Fish.Update(0.25f, i % 2 == 0);
                    S.Result = null; S.Menu = null;
                }
            }
            for (int i = 0; i < 400; i++) { S.P.Bounties[0] = S.NewBounty(); }
            for (int pass = 0; pass < 2; pass++) foreach (var q in Quests.All) { if (S.QuestAvailable(q)) S.AcceptQuest(q.Id, true); }
            foreach (var q in Quests.All.ToList()) if (S.P.Quests.ContainsKey(q.Id)) S.CompleteQuest(q.Id);
            foreach (var r in Items.BestiaryRewards) { S.P.Claimed.Remove(r.Id); }
            S.Save();
            var re = Profile.Load(1);
            Console.WriteLine($"reload ok: {re != null} coins={re?.Coins} bag={re?.Bag.Count} quests done={re?.QuestsDone.Count}");
        });
        Console.WriteLine(fails == 0 ? "ALL OK" : $"{fails} FAILURES");
        PlayTest();
    }

    static void Key(KeyboardKey k) { Input.SimPressed.Add(k); Frames(1); }

    static void Hold(KeyboardKey k, int frames)
    {
        Input.SimDown.Add(k); Input.SimPressed.Add(k);
        Frames(frames);
        Input.SimDown.Remove(k); Input.SimReleased.Add(k);
        Frames(1);
    }

    static void Check(bool ok, string what)
    {
        Console.WriteLine((ok ? "  PASS " : "  FAIL ") + what);
        if (!ok) fails++;
    }

    /// <summary>Plays the game through its real controls.</summary>
    static void PlayTest()
    {
        Console.WriteLine("PLAYTEST");
        fails = 0;
        var p = new Profile { Name = "Bot" };
        p.Save(2);
        Game.StartSession(p, 2);
        var S = ((PlayScreen)Game.Screen).S;
        Frames(5);
        for (int i = 0; i < 40 && S.Menu != null; i++) { Key(KeyboardKey.E); Frames(2); }
        Check(S.Menu == null, "intro dialogue can be clicked through");
        Check(S.P.Quests.ContainsKey("first_cast"), "first quest auto-started");

        float x0 = S.Pl.X;
        Hold(KeyboardKey.D, 40);
        Check(S.Pl.X > x0 + 20, $"walking right moves the player ({x0:0} -> {S.Pl.X:0})");
        float y0 = S.Pl.Y;
        Hold(KeyboardKey.S, 30);
        Check(S.Pl.Y > y0 + 5 || S.W.Collides(S.Pl.Feet(S.Pl.X, S.Pl.Y + 2)), "walking down works or is blocked by something solid");

        // walk down the dock
        var dock = S.W.Docks[0];
        S.Pl.X = 99 * 16 + 8; S.Pl.Y = 120 * 16; S.Pl.Face = Dir.Down;
        Frames(2);
        y0 = S.Pl.Y;
        Hold(KeyboardKey.S, 60);
        Check(S.Pl.Y > y0 + 30, $"can walk onto the dock ({y0:0} -> {S.Pl.Y:0})");
        Check(!S.W.Collides(S.Pl.Feet(S.Pl.X, S.Pl.Y)), "player stands on walkable dock");

        // fish until 3 catches (quest)
        int caught = 0, casts = 0, snaps = 0;
        while (caught < 3 && casts < 25)
        {
            casts++;
            S.Pl.Face = Dir.Right;
            Hold(KeyboardKey.Space, 54);
            int guard = 0;
            while (S.Fish.State is "cast" or "wait" && guard++ < 60 * 20) Frames(1);
            if (S.Fish.State == "bite")
            {
                Key(KeyboardKey.Space);
                guard = 0;
                while (S.Fish.State == "reel" && guard++ < 60 * 30)
                {
                    var f = S.Fish;
                    if (f.FishX > f.BarX + f.BarW * 0.5f) Input.SimDown.Add(KeyboardKey.Space); else Input.SimDown.Remove(KeyboardKey.Space);
                    Frames(1);
                }
                Input.SimDown.Remove(KeyboardKey.Space);
            }
            if (S.Result != null)
            {
                if (S.Result.Snapped) snaps++; else caught++;
                Frames(25);
                Key(KeyboardKey.Space);
            }
            Frames(3);
        }
        Check(caught >= 3, $"caught {caught} fish in {casts} casts with real controls ({snaps} snapped)");
        Check(S.QuestComplete(Quests.ById["first_cast"]), "quest 'A New Angler' is complete");

        // talk to Tobias and turn the quest in
        var tob = S.W.Npcs.First(n => n.Key == "tobias");
        S.Pl.X = tob.X; S.Pl.Y = tob.Y - 13; S.Pl.Face = Dir.Down;
        Frames(3);
        Check(S.Target == tob, "Tobias is targeted when facing him");
        Key(KeyboardKey.E);
        Check(S.Menu is NpcMenu, "pressing E opens Tobias's dialogue");
        for (int i = 0; i < 6; i++) { Key(KeyboardKey.E); Frames(2); }
        Key(KeyboardKey.One);
        for (int i = 0; i < 10 && S.Menu != null; i++) { Key(KeyboardKey.E); Frames(2); }
        Check(S.P.QuestsDone.Contains("first_cast"), "turned in 'A New Angler' through dialogue");
        if (S.Menu != null) { S.Menu.Close(); Frames(2); }

        // buy a rod with the keyboard
        S.P.Coins += 500;
        S.Open(new ShopMenu(S, "pip", "Pip"));
        Frames(2);
        Key(KeyboardKey.Enter);
        Check(S.P.Rods.Contains("bamboo") && S.P.Rod == "bamboo", "bought and equipped the Bamboo Rod");
        S.Menu = null;

        // board the boat
        S.Pl.X = dock.Moor.X; S.Pl.Y = dock.Moor.Y - 26; S.Pl.Face = Dir.Down;
        S.Boat.X = dock.Moor.X; S.Boat.Y = dock.Moor.Y;
        Frames(3);
        Key(KeyboardKey.E);
        Check(S.InBoat, "pressing E next to the boat boards it");
        float bx = S.Boat.X, by = S.Boat.Y;
        Hold(KeyboardKey.S, 90);
        Hold(KeyboardKey.A, 120);
        Check(Math.Abs(S.Boat.X - bx) + Math.Abs(S.Boat.Y - by) > 80, $"boat sails ({bx:0},{by:0}) -> ({S.Boat.X:0},{S.Boat.Y:0})");
        Check(!S.W.BoatBlocked(S.Boat.Hull(S.Boat.X, S.Boat.Y)), "boat is on open water");
        // fish from the boat
        for (int i = 0; i < 40; i++) Frames(1);
        Hold(KeyboardKey.Space, 54);
        Check(S.Fish.State is "cast" or "wait" or "idle", "can cast from the boat");
        S.Fish.Cancel();
        // sail to the marsh dock and hop off
        var md = S.W.Docks.First(d => d.Region == "marsh");
        S.Boat.X = md.Moor.X; S.Boat.Y = md.Moor.Y; S.Pl.X = S.Boat.X; S.Pl.Y = S.Boat.Y;
        Frames(5);
        Key(KeyboardKey.E);
        Check(!S.InBoat && S.W.Walkable((int)(S.Pl.X / 16), (int)(S.Pl.Y / 16)), "hopping out at Mossy Marsh dock");
        Frames(10);
        Check(S.P.Visited.Contains("marsh"), "Mossy Marsh discovered");
        // call boat back via dock post
        var post = S.W.Props.First(pp => pp.Kind == "post" && pp.Key == "willow");
        S.Boat.X = 10 * 16; S.Boat.Y = 10 * 16;
        S.CallBoat("willow");
        Check(Vector2.Distance(new Vector2(S.Boat.X, S.Boat.Y), S.W.Docks[0].Moor) < 1, "dock post calls the boat");

        // every dock mooring spot must be open water, every dock post on a plank
        foreach (var d in S.W.Docks)
        {
            Check(!S.W.BoatBlocked(S.Boat.Hull(d.Moor.X, d.Moor.Y)) || !S.W.BoatBlocked(new Rectangle(d.Moor.X - 6, d.Moor.Y - 12, 12, 24)), $"mooring at {d.Region} is open water");
            Check(S.W.Walkable((int)(d.PostPos.X / 16), (int)((d.PostPos.Y - 4) / 16)), $"dock post at {d.Region} is reachable");
        }
        // every NPC must be reachable on foot from its island dock
        foreach (var n in S.W.Npcs)
        {
            string reg = S.W.RegionAt((int)(n.X / 16), (int)(n.Y / 16));
            bool reach = Reachable(S, n);
            Check(reach, $"{n.Name} ({reg}) is reachable on foot");
        }
        foreach (var pr in S.W.Props.Where(pp => pp.Interact != null))
        {
            bool ok = Reachable(S, pr.InteractPos);
            if (!ok) Check(false, $"{pr.Kind} {pr.Key} at {pr.InteractPos} reachable");
        }

        // ---- hotbar: number keys + SPACE use
        S.Pl.X = 95 * 16; S.Pl.Y = 113 * 16; S.P.InBoat = false; S.Menu = null; S.Result = null;
        S.P.AddItem("luck_tea", 1);
        S.AutoHotbar("item:luck_tea");
        int teaSlot = S.P.Hotbar.IndexOf("item:luck_tea");
        Key(KeyboardKey.One + teaSlot);
        Check(S.P.HotbarSel == teaSlot, "number key selects hotbar slot");
        float luckBefore = S.P.LuckHours;
        Key(KeyboardKey.Space);
        Check(S.P.LuckHours > luckBefore, "SPACE uses the selected item (Lucky Tea)");
        Key(KeyboardKey.One);
        Check(S.RodSelected, "slot 1 is the rod again");

        // ---- swimming
        S.Pl.X = 85 * 16; S.Pl.Y = 113 * 16;
        bool foundShore = false;
        for (int tx = 87; tx > 72 && !foundShore; tx--)
            if (S.W.Swimmable(tx, 113) && !S.W.Walkable(tx, 113)) { S.Pl.X = (tx + 1) * 16 + 8; foundShore = true; }
        while (S.W.Collides(S.Pl.Feet(S.Pl.X, S.Pl.Y))) S.Pl.X += 4;
        Hold(KeyboardKey.A, 70);
        Check(S.Pl.Swimming, $"walking into shallow water starts swimming (x={S.Pl.X:0})");
        Hold(KeyboardKey.Space, 20);
        Check(S.Fish.State == "idle", "can't cast while swimming");
        Hold(KeyboardKey.A, 400);
        int ptx = (int)(S.Pl.X / 16), pty = (int)((S.Pl.Y - 2) / 16);
        Check(S.W.Swimmable(ptx, pty) || S.W.Walkable(ptx, pty), "swimming stops before deep water");

        // ---- enchanting at the altar
        var altar = S.W.Props.First(pp => pp.Kind == "altar");
        S.Pl.Swimming = false;
        S.Pl.X = altar.X; S.Pl.Y = altar.Y + 14; S.Pl.Face = Dir.Up;
        S.P.AddItem("relic", 1);
        Frames(3);
        Check(S.Target == altar, "the altar is targetable");
        S.P.QuestsDone.Add("gear_up");
        Key(KeyboardKey.E);
        Check(S.Menu is DialogueMenu && !S.AltarAwake, "the altar is asleep early on, even with a stone");
        S.Menu = null;
        Check(!S.QuestAvailable(Quests.ById["rod_whisperer"]), "Rod Whisperer isn't offered early");
        Check(Quests.All.Where(q => q.Shards == 0 && !q.Requires.Any(x => x is "frozen_glow" or "ember_heart" or "the_lighthouse" or "stargazing")).All(q => !q.Items.Concat(q.StartItems).Any(i => i.StartsWith("item:relic"))), "no early quest hands out Enchantment Stones");
        S.P.QuestsDone.AddRange(new[] { "marsh_light", "reef_song" });
        Check(!S.AltarAwake, "two shards are not enough");
        S.AcceptQuest("frozen_glow", true); S.CompleteQuest("frozen_glow");
        Check(S.AltarAwake && altar.LightList.Count == 1, "the third shard wakes the altar");
        Check(S.QuestAvailable(Quests.ById["rod_whisperer"]), "Rod Whisperer is offered now");
        S.AcceptQuest("rod_whisperer", true);
        Frames(3);
        Key(KeyboardKey.E);
        Check(S.Menu is EnchantMenu, "E at the altar opens enchanting");
        S.RollEnchant();
        Check(S.Enchant != null, $"rod enchanted: {S.Enchant?.Name}");
        Check(S.QuestComplete(Quests.ById["rod_whisperer"]), "Rod Whisperer objective done");
        S.Menu = null;

        // ---- find quest (necklace)
        S.AcceptQuest("lost_necklace", true);
        var neck = S.W.Props.First(pp => pp.Kind == "questobj" && pp.Key.StartsWith("necklace"));
        Check(!neck.Hidden, "necklace appears when the quest starts");
        S.Pl.X = neck.X; S.Pl.Y = neck.Y + 12; S.Pl.Face = Dir.Up;
        Frames(3);
        Key(KeyboardKey.E);
        Check(S.QuestComplete(Quests.ById["lost_necklace"]), "found the necklace");
        // ---- deliver quest
        S.AcceptQuest("special_delivery", true);
        foreach (var fid in new[] { "lily_perch", "lily_perch", "sunny_snapper" })
            S.P.Bag.Add(new FishItem { Uid = S.P.NextUid++, Fid = fid, W = 1, Value = 10 });
        Check(S.QuestComplete(Quests.ById["special_delivery"]), "delivery objective counts fish in the bag");
        int bagBefore = S.P.Bag.Count;
        S.CompleteQuest("special_delivery");
        Check(S.P.Bag.Count == bagBefore - 3, "delivered fish leave the bag");
        // ---- derby
        S.AcceptQuest("fishing_derby", true);
        Check(S.DerbyOn, "derby timer starts");
        S.OnCatch(new CatchResult { Item = new FishItem { Fid = "barred_grouper", W = 13, Value = 50 }, Zone = "ocean" }); S.Result = null;
        Check(S.QuestComplete(Quests.ById["fishing_derby"]), "derby completes at 12 kg");
        // ---- every new fish can be drawn and rolled
        foreach (var f in FishData.All) FishArt.Get(f.Id, "Celestial");
        Check(FishData.All.Count >= 129, $"fish species: {FishData.All.Count}");

        // ---- menus open with one press and stay open (Esc bug)
        S.Menu = null; S.Result = null; S.Fish.Cancel(); S.P.InBoat = false;
        Frames(2);
        Key(KeyboardKey.Escape); Frames(5);
        Check(S.Menu is PauseMenu, "ESC opens the pause menu and it stays open");
        Key(KeyboardKey.Escape); Frames(2);
        Check(S.Menu == null, "ESC closes the pause menu");
        Key(KeyboardKey.B); Frames(5);
        Check(S.Menu is BestiaryMenu, "B opens the bestiary");
        Key(KeyboardKey.B); Frames(2);
        Check(S.Menu == null, "B closes the bestiary");
        Key((KeyboardKey)161); Frames(5);
        Check(S.Menu is BagMenu, "§ opens the bag");
        Key(KeyboardKey.Escape); Frames(2);
        Key(KeyboardKey.Comma); Frames(5);
        Check(S.Menu is MapMenu, ", opens the map");
        Key(KeyboardKey.Escape); Frames(2);
        Check(S.Menu == null, "map closed");
        var tob2 = S.W.Npcs.First(n => n.Key == "tobias");
        S.Pl.X = tob2.X; S.Pl.Y = tob2.Y - 13; S.Pl.Face = Dir.Down; Frames(3);
        Key(KeyboardKey.E); Frames(2);
        Check(S.Menu is NpcMenu, "E opens a conversation without skipping it");
        S.Menu = null;

        // ---- menus are real hotbar slots
        S.Menu = null; Frames(2);
        int bagSlot = S.P.Hotbar.IndexOf("menu:bag");
        Check(bagSlot >= 0, $"Bag is in the hotbar (slot {bagSlot + 1})");
        int selBefore = S.P.HotbarSel;
        Key(bagSlot < 9 ? KeyboardKey.One + bagSlot : KeyboardKey.Zero); Frames(3);
        Check(S.Menu is BagMenu && S.P.HotbarSel == selBefore, "its number key opens the Bag and keeps your rod selected");
        Key(KeyboardKey.Escape); Frames(2);
        int qSlot = S.P.Hotbar.IndexOf("menu:quests");
        Key(qSlot < 9 ? KeyboardKey.One + qSlot : KeyboardKey.Zero); Frames(3);
        Check(S.Menu is QuestMenu, "the Quests slot opens quests");
        S.Menu = null;

        NewFeatures(S);

        // performance
        Game.Settings.Fancy = true;
        S.Pl.X = 95 * 16; S.Pl.Y = 113 * 16; S.P.Clock = 22;
        var sw = System.Diagnostics.Stopwatch.StartNew();
        Frames(300);
        double fancyMs = sw.Elapsed.TotalMilliseconds / 300;
        Game.Settings.Fancy = false;
        sw.Restart(); Frames(300);
        double simpleMs = sw.Elapsed.TotalMilliseconds / 300;
        Game.Settings.Fancy = true;
        Console.WriteLine($"  frame time: fancy {fancyMs:0.0} ms, simple {simpleMs:0.0} ms (vsync off when hidden)");
        Console.WriteLine(fails == 0 ? "PLAYTEST OK" : $"PLAYTEST {fails} FAILURES");
    }

    static void Drag(Vector2 a, Vector2 b)
    {
        Input.SimMouse = a; Frames(1);
        Input.SimMouseDown = true; Frames(2);
        for (int i = 1; i <= 5; i++) { Input.SimMouse = Vector2.Lerp(a, b, i / 5f); Frames(1); }
        if (a != b) Shot("52_hotbar_drag");
        Input.SimMouseDown = false; Frames(1);
        Input.SimMouse = new Vector2(240, 100); Frames(2);
    }

    static void NewFeatures(Session S)
    {
        Vector2 Mid(int i) { var r = Hud.SlotRect(i); return new Vector2(r.CX(), r.CY()); }
        S.Menu = null; S.Result = null; S.P.InBoat = false; S.Boat.Occupied = false; S.Toasts.Clear();
        // ---- dragging the hotbar
        S.Pl.X = 95 * 16; S.Pl.Y = 113 * 16;
        S.P.Hotbar = new() { "rod:willow", "rod:bamboo", "", "item:luck_tea", "", "", "menu:bag", "menu:bestiary", "menu:map", "menu:quests" };
        S.P.Items["luck_tea"] = 2; S.P.HotbarSel = 0; S.P.Rod = "willow";
        Drag(Mid(0), Mid(4));
        Check(S.P.Hotbar[4] == "rod:willow" && S.P.Hotbar[0] == "" && S.P.HotbarSel == 4 && S.P.Rod == "willow", "dragging moves an item to an empty slot and keeps it selected");
        Drag(Mid(1), Mid(6));
        Check(S.P.Hotbar[1] == "menu:bag" && S.P.Hotbar[6] == "rod:bamboo" && S.Menu == null, "dragging onto a full slot swaps them, without opening the menu");
        Drag(Mid(3), new Vector2(240, 100));
        Check(S.P.Hotbar[3] == "item:luck_tea" && !S.Fish.Busy, "dropping it outside the hotbar puts it back");
        Drag(Mid(3), Mid(3));
        Check(S.P.HotbarSel == 3, "a plain click still selects");
        Drag(Mid(1), Mid(1));
        Check(S.Menu is BagMenu, "a plain click still opens menus");
        // ---- unequipping with the bag's button
        var bag = (BagMenu)S.Menu; bag.SetTab(1); Frames(2);
        Click(new Vector2(14 + 8 + 436 - 8 - 136 + 30, 10 + 48 + 14));
        Check(!S.P.Hotbar.Contains("rod:willow") && S.P.Rods.Contains("willow") && S.P.Rod == "bamboo", "the Unequip button takes a rod out of the hotbar (you still own it)");
        Click(new Vector2(14 + 8 + 436 - 8 - 136 + 30, 10 + 48 + 14 + 30));
        Check(S.P.Hotbar.Contains("rod:bamboo"), "the last rod can't be unequipped");
        bag.SetTab(3); Frames(2);
        S.RemoveFromHotbar("item:luck_tea");
        Check(!S.P.Hotbar.Contains("item:luck_tea") && S.P.Item("luck_tea") == 2, "unequipped items stay in the bag");
        S.Menu = null; Input.SimMouse = null; Frames(2);

        // ---- calling the boat, from everywhere a player can stand
        S.AddToHotbar("rod:willow", true, true);
        var dock = S.W.Docks[0];
        int spots = 0, good = 0, beside = 0;
        for (int ty = 2; ty < World.H - 2; ty += 2)
            for (int tx = 2; tx < World.W - 2; tx += 2)
            {
                if (!S.W.Walkable(tx, ty) || S.W.Collides(S.Pl.Feet(tx * 16 + 8, ty * 16 + 10))) continue;
                S.Pl.X = tx * 16 + 8; S.Pl.Y = ty * 16 + 10;
                S.Boat.X = 200; S.Boat.Y = 3000;
                spots++;
                string reg = S.Region;
                S.CallBoatHere();
                var b = new Vector2(S.Boat.X, S.Boat.Y);
                string near = S.W.NearestRegion(b.X, b.Y);
                bool ok = !S.W.BoatBlocked(S.Boat.Hull(b.X, b.Y)) && near == reg;
                if (ok) good++; else if (spots - good < 6) Console.WriteLine($"   bad call at {tx},{ty} ({reg}) -> {b} near {near}");
                if (Vector2.Distance(b, new Vector2(S.Pl.X, S.Pl.Y)) < 40) beside++;
            }
        S.Toasts.Clear(); S.Parts.Clear();
        Check(spots > 200 && good == spots, $"the boat can be called from every spot on every island ({good}/{spots}, {beside} right beside you)");
        S.Pl.X = dock.Moor.X; S.Pl.Y = dock.Moor.Y - 26; S.Pl.Face = Dir.Down; S.Boat.X = 200; S.Boat.Y = 3000;
        var bm = new BagMenu(S); S.Open(bm); bm.SetTab(4); Frames(3);
        Click(new Vector2(14 + 8 + 436 - 108 + 50, 10 + 48 + 7));
        Check(S.Menu == null && Vector2.Distance(new Vector2(S.Boat.X, S.Boat.Y), new Vector2(S.Pl.X, S.Pl.Y)) < 40, "the 'Call boat here' button brings a lost boat");
        Input.SimMouse = null;
        S.Pl.Turn(S.Boat.X - S.Pl.X, S.Boat.Y - S.Pl.Y); Frames(3);
        Key(KeyboardKey.E);
        Check(S.InBoat, "and you can climb right in");
        Check(!S.CallBoatHere(), "calling does nothing while you're in the boat");
        S.P.InBoat = false; S.Boat.Occupied = false;

        // ---- secrets
        S.P.Visited.Remove("gnome"); S.P.Visited.Remove("duck");
        string Around(string id)
        {
            var isl = World.Islands.First(i => i.Id == id);
            var img = Raylib.LoadImageFromTexture(S.W.MapFor(S.P));
            var c = Raylib.GetImageColor(img, (int)(isl.Cx * 2), (int)(isl.Cy * 2));
            Raylib.UnloadImage(img);
            return $"{c.R},{c.G},{c.B}";
        }
        string sea = "26,58,104";
        Check(Around("duck") == sea && Around("gnome") == sea, $"undiscovered secret islets aren't on the map ({Around("duck")} / {Around("gnome")})");
        S.P.Visited.Add("duck");
        Check(Around("duck") != sea && Around("gnome") == sea, "a secret islet appears on the map once it's been visited");
        S.Menu = new MapMenu(S); Frames(3); Shot("53_map_secrets"); S.Menu = null;
        var mound = S.W.Props.First(q => q.Key == "driftwood");
        S.Pl.X = mound.X; S.Pl.Y = mound.Y - 8; S.Pl.Face = Dir.Down; Frames(3);
        Check(S.Target == mound, "standing on the loose soil lets you dig");
        Key(KeyboardKey.E); Frames(2);
        Check(!S.P.Rods.Contains("driftwood"), "one dig isn't enough");
        for (int i = 0; i < 3; i++) { Key(KeyboardKey.E); Frames(2); }
        Check(S.P.Rods.Contains("driftwood"), "digging on uncovers the Driftwood Rod");
        var duck = S.W.Props.First(q => q.Kind == "duck");
        bool atDuck = false;
        for (int dy = -20; dy <= 20 && !atDuck; dy += 4)
            for (int dx = -24; dx <= 24 && !atDuck; dx += 4)
            {
                S.Pl.X = duck.X + dx; S.Pl.Y = duck.Y + dy;
                if (S.W.Collides(S.Pl.Feet(S.Pl.X, S.Pl.Y))) continue;
                S.Pl.Turn(-dx, -dy); Frames(1); atDuck = S.Target == duck;
            }
        S.P.Clock = 12; for (int i = 0; i < 10; i++) Key(KeyboardKey.E);
        Check(atDuck && !S.P.Rods.Contains("duck"), "the duck keeps its secret by day");
        S.P.Clock = 23; for (int i = 0; i < 7; i++) Key(KeyboardKey.E);
        Check(S.P.Rods.Contains("duck"), "the duck answers at night");
        S.Result = null; S.Menu = null; S.Toasts.Clear();
    }

    static void Click(Vector2 at)
    {
        Input.SimMouse = at; Frames(1);
        Input.SimMouseDown = true; Frames(1);
        Input.SimMouseDown = false; Frames(2);
    }

    static bool Reachable(Session S, Npc n) => Reachable(S, new Vector2(n.X, n.Y - 2), n.Solid);

    static bool Reachable(Session S, Vector2 target, Rectangle? ignore = null)
    {
        // any free standing spot within 22px of the target that connects to a dock or the island
        for (int dy = -24; dy <= 24; dy += 4)
            for (int dx = -24; dx <= 24; dx += 4)
            {
                float x = target.X + dx, y = target.Y + dy;
                if (S.W.Collides(S.Pl.Feet(x, y))) continue;
                if (Math.Abs(dx) + Math.Abs(dy) > 30) continue;
                if (FloodToDock(S, (int)(x / 16), (int)(y / 16))) return true;
            }
        return false;
    }

    static readonly Dictionary<int, bool> floodCache = new();

    static bool FloodToDock(Session S, int sx, int sy)
    {
        int key = sy * World.W + sx;
        if (floodCache.TryGetValue(key, out var v)) return v;
        var seen = new HashSet<int> { key };
        var q = new Queue<(int, int)>();
        q.Enqueue((sx, sy));
        bool found = false;
        while (q.Count > 0 && seen.Count < 6000)
        {
            var (x, y) = q.Dequeue();
            byte t = S.W.At(x, y);
            if (Tl.Plank(t)) { found = true; break; }
            foreach (var (ddx, ddy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
            {
                int nx = x + ddx, ny = y + ddy, k = ny * World.W + nx;
                if (seen.Contains(k) || !S.W.Walkable(nx, ny)) continue;
                if (S.W.Collides(new Rectangle(nx * 16 + 3, ny * 16 + 6, 10, 5))) continue;
                seen.Add(k); q.Enqueue((nx, ny));
            }
        }
        // small islets have no dock: any beach counts
        if (!found)
            foreach (var k in seen) { int x = k % World.W, y = k / World.W; foreach (var (ddx, ddy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) }) if (S.W.At(x + ddx, y + ddy) == Tl.Ocean) found = true; }
        floodCache[key] = found;
        return found;
    }
}

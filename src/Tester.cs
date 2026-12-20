using System.Numerics;
using Raylib_cs;

namespace Driftwood;

/// <summary>Automated visual test: renders every screen to PNGs (run with --shots DIR).</summary>
public static partial class Tester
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
        Session.ShowLevelCard = false; Session.ShowReveals = false;
        Paths.Data = Path.Combine(dir, "data");
        Directory.CreateDirectory(Paths.Saves);
        foreach (var f in Directory.GetFiles(Paths.Saves)) File.Delete(f);
        Game.Settings = new SettingsData { KeyBag = Input.SectionKey };   // never depend on (or touch) the player's own settings

        Game.ForcedSize = (960, 540);   // a 480 x 270 view
        Game.Settings.VSync = false;
        Raylib.ClearWindowState(ConfigFlags.VSyncHint);

        Game.W.MapCanvas.Scaled(2).SavePng(Path.Combine(dir, "00_fullmap.png"));
        if (Environment.GetEnvironmentVariable("DI_QUICK") is null or "1" or "ground") Try("ground", () =>
        {
            foreach (var i in World.Islands.Take(9)) Game.W.Picture((int)i.Cx - 40, (int)i.Cy - 34, 80, 68).SavePng(Path.Combine(dir, $"00_ground_{i.Id}.png"));
        });
        var quick = Environment.GetEnvironmentVariable("DI_QUICK");
        if (quick == "ground") return;
        if (quick == "people") { PeopleSheet(); PropSheet(); return; }
        if (quick == "fish") { FishSheet(); return; }
        if (quick == "bench") { Bench(); return; }
        if (quick == "hash") { WorldHash(); return; }
        if (quick == "at") { ShotsAt(Environment.GetEnvironmentVariable("DI_AT") ?? ""); return; }
        if (quick == "1") { WorldShots(); return; }
        if (quick == "2") { RideShots(); return; }
        if (quick == "3") { UiShots(); return; }
        if (quick == "4") { Game.StartSession(new Profile { Name = "Robin" }, 2); var qs = ((PlayScreen)Game.Screen).S; Frames(5); qs.Menu = null; FunFeatures(qs); return; }
        if (quick == "guide")
        {
            Game.StartSession(new Profile { Name = "Robin" }, 2); var gs = ((PlayScreen)Game.Screen).S; Frames(5);
            var g = new GuideMenu(gs); gs.Menu = g; int roam = Array.IndexOf(Guide.Tabs, "Fun");
            g.SetTab(roam); Frames(5); Shot("guide_roam"); Ui.ScrollTo("guide", 186); Frames(30); Shot("guide_roam_2"); return;
        }
        if (quick == "update") { UpdateTest(); return; }
        if (quick == "promo") { Promo(); return; }
        if (quick == "trailer") { Trailer(); return; }
        if (quick == "clips") { Clips(); return; }
        if (quick == "bodies") { Bodies(); return; }
        if (quick == "faces")
        {
            // the eight views, standing and mid-step, for a few heads: zoomed so every pixel shows
            var looks = new[] { new Look(), new Look { Hat = "none" }, new Look { Hat = "none", Hair = "long", HairColor = "e0a040" }, new Look { Hat = "none", Hair = "curly", HairColor = "3a2a2a", Skin = "8a5a3a" }, new Look { Hat = "none", Hair = "spiky", Extra = "glasses" } };
            const int Z = 6; int[] poses = { 0, 1 }; int cw = People.CW, fh = People.FH;
            var o = new Canvas(cw * 8 * poses.Length * Z, fh * looks.Length * Z);
            for (int li = 0; li < looks.Length; li++)
            {
                var sh = People.BuildSheet(looks[li]);
                for (int d = 0; d < 8; d++) for (int pi = 0; pi < poses.Length; pi++)
                    for (int y = 0; y < fh; y++) for (int x = 0; x < cw; x++)
                    {
                        var col = sh.Get(poses[pi] * cw + x, d * fh + y); if (col.A == 0) col = new Color(200, 190, 170, 255);
                        int ox = ((d * poses.Length + pi) * cw + x) * Z, oy = (li * fh + y) * Z;
                        for (int j = 0; j < Z; j++) for (int i = 0; i < Z; i++) o.Set(ox + i, oy + j, col);
                    }
            }
            o.SavePng(Path.Combine(dir, "faces.png")); return;
        }
        if (quick == "mountmap")
        {
            Game.StartSession(new Profile { Name = "Robin" }, 2); var ms = ((PlayScreen)Game.Screen).S; Frames(5);
            var m = ms.W.Peak; int x0 = (int)m.Bx - 220, y0 = (int)m.By - 400, w = 440, h = 470;
            var c = new Canvas(w, h);
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
            {
                float wx = x0 + x, wy = y0 + y;
                bool hit = ms.W.Collides(ms.Pl.Feet(wx, wy)), on = m.Stands(wx, wy), cov = m.Covers(wx, wy);
                c.Set(x, y, on ? Pal.Hex(m.Side(wx, wy) == 2 ? "4060c0" : "40c060") : hit ? (cov ? Pal.Hex("803030") : Pal.Hex("402020")) : cov ? Pal.Hex("ff40ff") : Pal.Hex("d0d0d0"));
            }
            c.Scaled(2).SavePng(Path.Combine(dir, "mountmap.png"));
            Console.WriteLine($"map at {x0},{y0}");
            return;
        }
        if (quick == "odds")
        {
            Game.StartSession(new Profile { Name = "Robin", Level = 40 }, 2); var os = ((PlayScreen)Game.Screen).S; Frames(5); os.Menu = null;
            Odds(os);
            Console.WriteLine(fails == 0 ? "ODDS OK" : $"ODDS: {fails} FAILED");
            return;
        }
        if (quick == "fullscreen")
        {
            // fullscreen must never change the screen's own resolution (it did with raylib's borderless mode on Mac)
            Game.StartSession(new Profile { Name = "Robin" }, 2); Frames(10);
            int m = Raylib.GetCurrentMonitor(); var before = (Raylib.GetMonitorWidth(m), Raylib.GetMonitorHeight(m));
            Console.WriteLine($"screen before {before}");
            Game.Settings.Fullscreen = true; Game.ApplyFullscreen();
            for (int i = 0; i < 300; i++) Frames(1);
            var during = (Raylib.GetMonitorWidth(m), Raylib.GetMonitorHeight(m));
            Console.WriteLine($"screen during {during}, window {Raylib.GetScreenWidth()}x{Raylib.GetScreenHeight()}, mac fullscreen {(OperatingSystem.IsMacOS() ? MacWindow.IsFullscreen() : false)}");
            Shot("fullscreen");
            Check(during == before, "fullscreen keeps the screen's resolution");
            Game.Settings.Fullscreen = false; Game.ApplyFullscreen();
            for (int i = 0; i < 300; i++) Frames(1);
            var after = (Raylib.GetMonitorWidth(m), Raylib.GetMonitorHeight(m));
            Console.WriteLine($"screen after {after}, window {Raylib.GetScreenWidth()}x{Raylib.GetScreenHeight()}");
            Check(after == before, "leaving fullscreen keeps the screen's resolution");
            Console.WriteLine(fails == 0 ? "FULLSCREEN OK" : $"FULLSCREEN: {fails} FAILED");
            return;
        }
        if (quick == "casino")
        {
            Game.StartSession(new Profile { Name = "Robin" }, 2); var ks = ((PlayScreen)Game.Screen).S; Frames(5); ks.Menu = null;
            Session.ShowReveals = false;
            var vera = ks.W.Npcs.First(q => q.Key == "vera");
            ks.Pl.X = vera.X; ks.Pl.Y = vera.Y + 30; ks.CamX = ks.Pl.X - Game.VW / 2; ks.CamY = ks.Pl.Y - Game.VH / 2 - 20; Frames(60); Shot("casino_outside");
            Casino(ks);
            Console.WriteLine(fails == 0 ? "CASINO OK" : $"CASINO: {fails} FAILED");
            return;
        }
        if (quick == "climb")
        {
            Game.StartSession(new Profile { Name = "Robin" }, 2); var cs = ((PlayScreen)Game.Screen).S; Frames(5); cs.Menu = null;
            Session.ShowReveals = false;
            var edda = cs.W.Npcs.First(q => q.Key == "edda");
            Check(Climb(cs, edda), "walked all the way up to Edda, pressing W or S at each bend");
            Mountain(cs);
            Console.WriteLine(fails == 0 ? "CLIMB OK" : $"CLIMB: {fails} FAILED");
            return;
        }
        if (quick == "6") { Try("friends", FriendsTest); return; }
        if (quick == "7") { Voyage(); return; }
        if (quick == "8") { Home(); return; }
        if (quick == "balance") { Balance(); return; }
        if (quick == "account") { Accounts(); return; }
        if (quick == "feedback") { Feedbacks(); return; }
        if (quick == "reveals") { Reveals(); return; }
        if (quick == "v330") { V330(); return; }
        if (quick == "journey") { Journey(); return; }
        if (quick == "mount")
        {
            // the mountain on its own, three times as big, to look at its bends
            var rt = Raylib.LoadRenderTexture(Mount.CW * 3, Mount.CH * 3);
            Raylib.BeginTextureMode(rt); Raylib.ClearBackground(Pal.Hex("eef4fb"));
            foreach (var tex in new[] { "mount_lips", "mount" })
                Raylib.DrawTexturePro(Art.T[tex], new Rectangle(0, 0, Mount.CW, Mount.CH), new Rectangle(0, 0, Mount.CW * 3, Mount.CH * 3), System.Numerics.Vector2.Zero, 0, Color.White);
            Raylib.EndTextureMode();
            var img = Raylib.LoadImageFromTexture(rt.Texture); Raylib.ImageFlipVertical(ref img);
            Raylib.ExportImage(img, Path.Combine(dir, "mount.png")); Raylib.UnloadImage(img);
            Console.WriteLine("MOUNT OK"); return;
        }
        if (quick == "logo")
        {
            // the name on its own, see-through, for the website and press kit
            var rt = Raylib.LoadRenderTexture(300, 110);
            Raylib.BeginTextureMode(rt); Raylib.ClearBackground(Pal.Clear); Logo.Draw(8, 6, 0, 34); Raylib.EndTextureMode();
            var img = Raylib.LoadImageFromTexture(rt.Texture); Raylib.ImageFlipVertical(ref img);
            Raylib.ExportImage(img, Path.Combine(dir, "logo.png")); Raylib.UnloadImage(img);
            Console.WriteLine("LOGO OK"); return;
        }
        if (quick == "title") { Try("menus", () => { Titles(); }); return; }
        if (quick == "5") { OldSaves(Environment.GetEnvironmentVariable("DI_SAVES")); return; }
        Titles();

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
            S.Pl.X = Deck.X; S.Pl.Y = Deck.Y; S.Pl.Face = Dir.Down; Frames(30);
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
        Try("biggest bag", () =>
        {
            // buying the last bag from inside the Bag once crashed it
            int lv = S.P.BagLevel; long coins = S.P.Coins;
            S.P.BagLevel = Items.BagSizes.Length - 2; S.P.Coins = 1_000_000;
            S.Menu = new BagMenu(S); Frames(5);
            Click(new Vector2(BagMenu.LastUpgrade.CX(), BagMenu.LastUpgrade.CY())); Frames(5);
            Check(S.P.BagLevel == Items.BagSizes.Length - 1, $"the biggest bag can be bought from the Bag ({S.BagCap} fish)");
            Check(S.Menu is BagMenu, "and the Bag stays open");
            S.Menu = null; S.P.BagLevel = lv; S.P.Coins = coins;
        });
        Try("casino", () => { long had = S.P.Coins; Casino(S, false); S.P.Coins = had; S.Menu = null; });
        Try("bestiary", () => { S.Menu = new BestiaryMenu(S); Frames(5); Shot("14_bestiary"); S.Menu = null; });
        Try("map", () => { S.P.Visited.AddRange(new[] { "willow", "marsh", "coral" }); S.Menu = new MapMenu(S); Frames(5); Shot("15_map"); S.Menu = null; });
        Try("quests", () => { S.Menu = new QuestMenu(S); Frames(5); Shot("16_quests"); S.Menu = null; });
        Try("pause", () => { S.Menu = new PauseMenu(S); Frames(5); Shot("17_pause"); S.Menu = new NotesMenu(S); Frames(5); Shot("17b_notes"); Key(KeyboardKey.Escape); Frames(2); Check(S.Menu is PauseMenu, "closing the patch notes goes back to the pause menu"); S.Menu = null; });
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
        Try("bestiary_ocean", () => { var b = new BestiaryMenu(S); S.Menu = b; b.SetPage(5); Frames(5); Shot("43_bestiary_ocean"); S.Menu = null; });
        Try("guide_ench", () => { var g = new GuideMenu(S); S.Menu = g; g.SetTab(Array.IndexOf(Guide.Tabs, "Gear")); Frames(5); Shot("44_guide_gear"); S.Menu = null; });
        Try("hotbar", () =>
        {
            S.Toasts.Clear();
            S.AutoHotbar("item:rain_charm"); S.AutoHotbar("item:luck_tea"); S.AutoHotbar("item:relic"); S.AutoHotbar("rod:magma");
            S.AddToHotbar("fish:" + S.P.Bag.OrderByDescending(f => f.Value).First().Uid, true, true);
            S.Pl.X = Sq.X; S.Pl.Y = Sq.Y; S.P.Clock = 11;
            Frames(40); Shot("45_hotbar_hold");
            S.SelectSlot(0);
        });

        void Go(string isle, float lx, float ly, float clock, string weather, string name)
        {
            var at = World.Spot(isle, lx, ly); S.Pl.X = at.X; S.Pl.Y = at.Y;
            S.P.Clock = clock; S.P.Weather = weather; S.P.WeatherLeft = 99;
            S.CamX = S.Pl.X - Game.VW / 2; S.CamY = S.Pl.Y - Game.VH / 2;
            Frames(70);
            Shot(name);
        }
        S.AddToHotbar("fish:" + S.P.Bag.OrderByDescending(f => f.W).First().Uid, true, true);
        Try("held", () => Go("willow", -1.5f, 6.4f, 10, "clear", "23_held_fish"));
        S.SelectSlot(0);
        Try("night", () => Go("willow", -1.5f, 6.4f, 22, "clear", "24_night_village"));
        Try("night_simple", () => { Game.Settings.Fancy = false; Go("willow", -1.5f, 6.4f, 22, "clear", "25_night_simple"); Game.Settings.Fancy = true; });
        Try("rain", () => Go("willow", 2, 11, 13, "rain", "26_rain"));
        Try("marsh", () => Go("marsh", 0, 6, 15, "clear", "27_marsh"));
        Try("coral", () => Go("coral", 3, 10, 12, "clear", "28_coral"));
        Try("frost", () => Go("frost", -3, 8, 11, "clear", "29_frost"));
        Try("ember", () => Go("ember", -3, 13, 21, "clear", "30_ember_night"));
        Try("starfall", () => { S.P.SetFlag("lighthouse_lit"); S.ApplyWorldFlags(); Go("starfall", 0, 14, 23, "starfall", "31_starfall_night"); });
        Try("fog", () => Go("willow", 60, -20, 15, "fog", "32_fog_sea"));
        Try("boat", () =>
        {
            S.Boat.X = Sea.X; S.Boat.Y = Sea.Y; S.P.InBoat = true; S.Boat.Occupied = true;
            S.Pl.X = S.Boat.X; S.Pl.Y = S.Boat.Y; S.Boat.Vx = 60;
            S.P.Clock = 16; S.P.Weather = "cloudy";
            S.CamX = S.Pl.X - Game.VW / 2; S.CamY = S.Pl.Y - Game.VH / 2;
            Frames(40); Shot("33_boat");
            S.P.InBoat = false; S.Boat.Occupied = false;
        });
        Try("gnome", () => Go("gnome", 0, 1, 12, "clear", "34_gnome_isle"));
        Try("swim", () =>
        {
            var sh = Shore(S); S.Pl.X = sh.X + 16; S.Pl.Y = sh.Y; S.P.Clock = 12; S.P.Weather = "clear";
            S.CamX = S.Pl.X - Game.VW / 2; S.CamY = S.Pl.Y - Game.VH / 2;
            Frames(5);
            Hold(KeyboardKey.A, 40);
            Frames(30);
            Shot("46_swimming");
        });
        Try("altar", () => Go("willow", 0, -13, 21, "clear", "47_altar_night"));
        Try("marsh_lamps", () => { S.P.SetFlag("found_marsh_lamp#1"); S.ApplyWorldFlags(); Go("marsh", -13, 1, 22, "clear", "48_marsh_lamps"); });
        Try("derby_hud", () => { S.AcceptQuest("fishing_derby", true); Go("willow", -1.5f, 6.4f, 12, "clear", "49_derby_hud"); S.P.Quests.Remove("fishing_derby"); S.DerbyT = 0; });
        Try("duck", () => Go("duck", 0, 1, 12, "clear", "35_duck_islet"));
        Try("dock", () => Go("willow", 4, 15, 9, "clear", "36_dock"));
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

    /// <summary>Just the scenery (set DI_QUICK=1).</summary>
    static void WorldShots()
    {
        var p = new Profile { Name = "Tester" };
        p.Flags.Add("intro");
        Game.StartSession(p, 1);
        var S = ((PlayScreen)Game.Screen).S;
        void At(string name, float x, float y, float clock = 12, string weather = "clear")
        {
            S.Pl.X = x; S.Pl.Y = y; S.P.Clock = clock; S.P.Weather = weather; S.P.WeatherLeft = 99; S.Menu = null;
            S.CamX = x - Game.VW / 2; S.CamY = y - Game.VH / 2;
            Frames(40); Shot(name);
        }
        foreach (var st in S.W.Stairs) At($"90_stairs_{st.Region}_{st.Level}", st.X * 16 + 16, st.Y * 16 + 40);
        foreach (var po in S.W.Portals.Where(q => q.In)) At("91_mouth_" + po.Cave, po.Area.CX(), po.Area.Y + 30);
        foreach (var c in World.Caves)
        {
            float mx = (c.X0 + c.X1) / 2f * 16, y = World.SeaH * 16;
            At($"92_{c.Id}_door", c.Entry.X, c.Entry.Y); At($"92_{c.Id}_main", mx + 8, y + 27.5f * 16); At($"92_{c.Id}_west", mx - 25 * 16, y + 20 * 16); At($"92_{c.Id}_east", mx + 27 * 16, y + 12 * 16);
        }
        foreach (var (n, x, y) in new[] { ("willow", 0, 5), ("willow", -13, 0), ("marsh", 0, 5), ("coral", -5, 5), ("lantern", 0, 5), ("frost", 0, 5), ("hollow", 0, 5), ("ember", 0, 12), ("starfall", 0, 12), ("thalassa", 0, 10) }) { var at = World.Spot(n, x, y); At($"93_{n}{x}", at.X, at.Y); };
        At("94_night", Sq.X, Sq.Y, 22); At("94_sunset", Sq.X, Sq.Y - 300, 18.9f);
        Console.WriteLine(fails == 0 ? "ALL OK" : "FAILURES");
    }

    static void Crop(string name, Session S, float wx, float wy, int w, int h, int zoom)
    {
        var img = Raylib.LoadImageFromTexture(Render.Final.Texture);
        Raylib.ImageFlipVertical(ref img);
        Raylib.ImageCrop(ref img, new Rectangle((int)(wx - S.CamX) - w / 2, (int)(wy - S.CamY) - h / 2, w, h));
        Raylib.ImageResizeNN(ref img, w * zoom, h * zoom);
        Raylib.ExportImage(img, Path.Combine(dir, name + ".png"));
        Raylib.UnloadImage(img);
    }

    /// <summary>Boats and rod poses from every side (set DI_QUICK=2).</summary>
    static void RideShots()
    {
        var p = new Profile { Name = "Tester" };
        p.Flags.Add("intro");
        Game.StartSession(p, 1);
        var S = ((PlayScreen)Game.Screen).S;
        S.P.Clock = 12; S.P.WeatherLeft = 99;
        // rods: each way, each state
        S.Pl.X = Deck.X; S.Pl.Y = Deck.Y;
        foreach (var d in new[] { Dir.Down, Dir.Up, Dir.Left, Dir.Right })
        {
            S.Fish.Cancel(); S.Pl.Face = d; Frames(40); Crop($"r_{d}_0idle", S, S.Pl.X, S.Pl.Y - 8, 64, 56, 4);
            Input.SimDown.Add(KeyboardKey.Space); Input.SimPressed.Add(KeyboardKey.Space); Frames(52); Crop($"r_{d}_1charge", S, S.Pl.X, S.Pl.Y - 8, 64, 56, 4);
            Input.SimDown.Remove(KeyboardKey.Space); Input.SimReleased.Add(KeyboardKey.Space); Frames(8); Crop($"r_{d}_2cast", S, S.Pl.X, S.Pl.Y - 8, 64, 56, 4);
            var v = Player.Vec(d) * 60;
            S.Fish.Bob = new Vector2(S.Pl.X + v.X, S.Pl.Y + v.Y); S.Fish.State = "wait"; S.Fish.T = 9; Frames(40); Crop($"r_{d}_3wait", S, S.Pl.X, S.Pl.Y - 8, 64, 56, 4);
            S.Fish.DebugStart(new FishItem { Fid = "sailfin_tuna", W = 4, Value = 150 }, new Vector2(S.Pl.X + v.X, S.Pl.Y + v.Y), "ocean"); Frames(30); Crop($"r_{d}_4reel", S, S.Pl.X, S.Pl.Y - 8, 64, 56, 4);
        }
        // the diagonals: a three-quarter view, holding the rod and winding up
        foreach (var (d, l) in new[] { (Dir.Down, 1), (Dir.Down, -1), (Dir.Up, 1), (Dir.Up, -1) })
        {
            S.Fish.Cancel(); S.Pl.Face = d; S.Pl.Lean = l; Frames(30); Crop($"r_diag_{d}{l}_0idle", S, S.Pl.X, S.Pl.Y - 8, 64, 56, 4);
            Input.SimDown.Add(KeyboardKey.Space); Input.SimPressed.Add(KeyboardKey.Space); Frames(52); Crop($"r_diag_{d}{l}_1charge", S, S.Pl.X, S.Pl.Y - 8, 64, 56, 4);
            Input.SimDown.Remove(KeyboardKey.Space); Input.SimReleased.Add(KeyboardKey.Space); Frames(8);
            Check(S.Fish.State != "idle" && MathF.Sign(S.Fish.Aim.X) == l, $"a diagonal cast goes {d} and to the side ({l})");
        }
        S.Fish.Cancel(); S.Menu = null; S.Result = null;
        // walking diagonally really does turn you that way
        var sq = Sq; S.Pl.X = sq.X; S.Pl.Y = sq.Y;
        foreach (var (kx, ky, name) in new[] { (KeyboardKey.D, KeyboardKey.W, "upright"), (KeyboardKey.A, KeyboardKey.W, "upleft"), (KeyboardKey.D, KeyboardKey.S, "downright"), (KeyboardKey.A, KeyboardKey.S, "downleft") })
        {
            Input.SimDown.Add(kx); Input.SimDown.Add(ky); Frames(14); Crop($"r_walk_{name}", S, S.Pl.X, S.Pl.Y - 8, 64, 56, 4);
            Input.SimDown.Clear(); Frames(4);
            Check(S.Pl.Lean == (kx == KeyboardKey.D ? 1 : -1) && S.Pl.Face == (ky == KeyboardKey.W ? Dir.Up : Dir.Down), $"walking {name} leans that way");
        }
        Input.SimDown.Add(KeyboardKey.D); Frames(4); Input.SimDown.Clear(); Check(S.Pl.Lean == 0 && S.Pl.Face == Dir.Right, "walking straight again stops leaning");
        // letting go of the keys a frame apart keeps the diagonal
        Input.SimDown.Add(KeyboardKey.D); Input.SimDown.Add(KeyboardKey.S); Frames(10); Input.SimDown.Remove(KeyboardKey.S); Frames(3); Input.SimDown.Clear(); Frames(4);
        Check(S.Pl.Lean == 1 && S.Pl.Face == Dir.Down, "letting go of S then D still faces down-right");
        Input.SimDown.Add(KeyboardKey.D); Input.SimDown.Add(KeyboardKey.S); Frames(10); Input.SimDown.Remove(KeyboardKey.S); Frames(30); Input.SimDown.Clear();
        Check(S.Pl.Lean == 0 && S.Pl.Face == Dir.Right, "keeping D held after a diagonal turns you right");
        S.Pl.X = Deck.X; S.Pl.Y = Deck.Y;
        // put away: on the back, or floating along for the magic ones
        int rodSlot = S.P.HotbarSel, empty = S.P.Hotbar.FindIndex(e => e == null || !e.StartsWith("rod:"));
        if (empty < 0) { empty = S.P.Hotbar.Count - 1; S.P.Hotbar[empty] = null; }
        foreach (var rid in new[] { "willow", "phantom" })
        {
            S.P.Rod = rid; S.P.HotbarSel = empty;
            foreach (var d in new[] { Dir.Down, Dir.Up, Dir.Left, Dir.Right })
            { S.Pl.Face = d; Frames(30); Crop($"r_{d}_5away_{rid}", S, S.Pl.X, S.Pl.Y - 8, 64, 56, 4); }
            foreach (var (d, l) in new[] { (Dir.Down, 1), (Dir.Up, -1) })
            { S.Pl.Face = d; S.Pl.Lean = l; Frames(30); Crop($"r_diag_{d}{l}_5away_{rid}", S, S.Pl.X, S.Pl.Y - 8, 64, 56, 4); }
        }
        // walking with a floating rod: it trails behind, and you're drawn over it when it's on the far side
        S.P.Rod = "phantom"; S.P.HotbarSel = empty; S.Pl.X = sq.X; S.Pl.Y = sq.Y;
        foreach (var (keys, name) in new[] { (new[] { KeyboardKey.S }, "down"), (new[] { KeyboardKey.W }, "up"), (new[] { KeyboardKey.D }, "right"), (new[] { KeyboardKey.A }, "left"), (new[] { KeyboardKey.D, KeyboardKey.S }, "downright"), (new[] { KeyboardKey.A, KeyboardKey.W }, "upleft") })
        {
            foreach (var k in keys) Input.SimDown.Add(k);
            Frames(40); Crop($"r_float_walk_{name}", S, S.Pl.X, S.Pl.Y - 8, 64, 56, 4);
            var v = S.Pl.FaceVec; var fa = S.Fish.FloatSpot;
            Check(Vector2.Dot(fa - new Vector2(S.Pl.X, S.Pl.Y - 16), v) < 0, $"walking {name}, the floating rod trails behind");
            Input.SimDown.Clear(); Frames(2);
            S.Pl.X = sq.X; S.Pl.Y = sq.Y;
        }
        S.Pl.X = Deck.X; S.Pl.Y = Deck.Y;
        S.P.Rod = "willow"; S.P.HotbarSel = rodSlot;
        foreach (var b in Items.Boats)
        {
            S.P.Boats.Add(b.Id); S.P.Boat = b.Id; S.Boat.Id = b.Id; S.P.InBoat = true; S.Boat.Occupied = true;
            for (int k = 0; k < 8; k++)
            {
                S.Boat.X = Sea.X; S.Boat.Y = Sea.Y; S.Boat.Wake.Clear();
                float a = k * MathF.PI / 4;
                S.Boat.Heading = a; S.Boat.Vx = MathF.Cos(a) * b.Speed; S.Boat.Vy = MathF.Sin(a) * b.Speed;
                int mx = Math.Sign(MathF.Round(MathF.Cos(a))), my = Math.Sign(MathF.Round(MathF.Sin(a)));
                if (mx > 0) Input.SimDown.Add(KeyboardKey.D); if (mx < 0) Input.SimDown.Add(KeyboardKey.A);
                if (my > 0) Input.SimDown.Add(KeyboardKey.S); if (my < 0) Input.SimDown.Add(KeyboardKey.W);
                S.CamX = S.Boat.X - Game.VW / 2; S.CamY = S.Boat.Y - Game.VH / 2;
                Frames(26); Crop($"b_{b.Id}_{k}", S, S.Boat.X, S.Boat.Y - 8, 110, 84, 2);
                Input.SimDown.Clear();
            }
        }
        S.P.Boat = S.Boat.Id = "sailboat"; S.Boat.Heading = 0.3f; Hold(KeyboardKey.D, 60); Shot("c_sailing");
        Console.WriteLine("ALL OK");
    }

    /// <summary>Places the tests like to stand: the village square, a clear lane across it, the end of the pier, open water.</summary>
    internal static Vector2 Sq => World.Spot("willow", -1.5f, 6.4f);
    internal static Vector2 Lane => World.Spot("willow", -3.5f, 1.4f);
    internal static Vector2 Sea => World.Spot("willow", -10, 42);
    internal static Vector2 Deck { get { var d = ((PlayScreen)Game.Screen).S.W.Docks[0]; return d.Moor - new Vector2(0, 30); } }
    /// <summary>The last dry step on Willowmere's west beach.</summary>
    internal static Vector2 Shore(Session S)
    {
        int ty = (int)World.IslandById["willow"].Cy + 6;
        for (int tx = (int)World.IslandById["willow"].Cx - 18; tx > 180; tx--) if (S.W.Swimmable(tx, ty) && !S.W.Walkable(tx, ty)) return new((tx + 1) * 16 + 8, ty * 16 + 8);
        return Sq;
    }

    static void Key(KeyboardKey k) { Input.SimPressed.Add(k); Frames(1); }

    static void Hold(KeyboardKey k, int frames)
    {
        Input.SimDown.Add(k); Input.SimPressed.Add(k);
        Frames(frames);
        Input.SimDown.Remove(k); Input.SimReleased.Add(k);
        Frames(1);
    }

    /// <summary>
    /// The updater end to end, against a copy (DI_QUICK=update, DI_FAKE_VERSION=older, DI_UPDATE_TARGET=a spare .app):
    /// finds the newest release, shows the card, downloads and checks it, and hands over to the script that swaps the app.
    /// </summary>
    static void UpdateTest()
    {
        Game.Screen = new TitleScreen();
        Updater.Check();
        for (int i = 0; i < 600 && Updater.State == "idle"; i++) { Thread.Sleep(50); Frames(1); }
        Check(Updater.State == "found", $"a newer version is found ({Updater.Latest})");
        Frames(5); Shot("u_found");
        Updater.Start();
        for (int i = 0; i < 6000 && Updater.State == "downloading"; i++) { Thread.Sleep(50); if (i == 40) { Frames(1); Shot("u_downloading"); } }
        Frames(2); Shot("u_" + Updater.State);
        Check(Updater.State == "installing", $"downloaded and checked ({Updater.Error})");
        // the game only closes once the helper that swaps the app is running
        for (int i = 0; i < 1200 && Game.Running && Updater.State == "installing"; i++) Thread.Sleep(50);
        Check(!Game.Running, $"the game closes for the helper to swap it ({Updater.Error})");
        Console.WriteLine(fails == 0 ? "UPDATE OK" : "UPDATE FAILED");
    }

    static void PatchNotesTest()
    {
        Check(PatchNotes.All[0].Version == PatchNotes.Current, $"patch notes for {PatchNotes.Current}");
        foreach (var l in PatchNotes.All.SelectMany(p => p.Lines)) if (!Art.Icons.ContainsKey(l.Icon)) Check(false, $"patch notes icon {l.Icon}");
        // a new player isn't interrupted, somebody who updated sees them once
        var old = Profile.Load(0);
        for (int i = 0; i < 3; i++) Profile.Delete(i);
        Game.Settings.SeenNotes = ""; Check(!PatchNotes.ShouldShow(), "no patch notes for a new player");
        new Profile { Name = "Robin" }.Save(0);
        Game.Settings.SeenNotes = ""; Check(PatchNotes.ShouldShow(), "patch notes after an update from before they existed");
        Check(!PatchNotes.ShouldShow(), "patch notes only once");
        Game.Settings.SeenNotes = "1.9.0";
        Game.Screen = new TitleScreen(); Frames(5); Shot("01b_notes");
        Key(KeyboardKey.Down); Frames(2); Key(KeyboardKey.Down); Frames(2); Key(KeyboardKey.Down); Frames(2); Key(KeyboardKey.Down); Frames(2); Key(KeyboardKey.Down); Frames(2); Shot("01c_notes_end");
        Key(KeyboardKey.Escape); Frames(5); Shot("01d_title");
        Check(Game.Settings.SeenNotes == PatchNotes.Current, "patch notes remembered");
    }

    static void Titles()
    {
        Try("title", () => { Game.Screen = new TitleScreen(); Frames(60); Shot("01_title"); });
        Try("patch notes", PatchNotesTest);
        Try("select", () =>
        {
            var demo = new Profile { Name = "Marina", Coins = 12850, Level = 14, PlayTime = 3 * 3600 + 742, LastIsland = "Coral Cay" };
            demo.Look = new Look { Hat = "bucket", HatColor = "e06050", Hair = "long", HairColor = "c98a3a", Skin = "eab48a", Shirt = "5a7ac0", Pants = "3a3a4a" };
            for (int i = 0; i < 37; i++) demo.Journal[FishData.All[i].Id] = new JournalEntry { Count = 1, Best = 1 };
            demo.Save(0);
            Game.Screen = new SelectScreen(); Frames(60); Shot("02_select"); Game.Screen = new FriendsScreen(); Frames(20); Shot("02b_friends"); Game.Screen = new AccountScreen(true); Frames(20); Shot("02c_account");
        });
        Try("creator", () => { Game.Screen = new CreatorScreen(1); Frames(10); Shot("03_creator"); });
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
        S.Pl.X = S.W.Docks[0].Landing.X; S.Pl.Y = S.W.Docks[0].Landing.Y; S.Pl.Face = Dir.Down;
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
        tob.GoHome();
        S.Pl.X = tob.X; S.Pl.Y = tob.Y - 13; S.Pl.Face = Dir.Down;
        Frames(3);
        Check(S.Target == tob, "Tobias is targeted when facing him");
        Key(KeyboardKey.E);
        Check(S.Menu is NpcMenu, "pressing E opens Tobias's dialogue");
        Frames(5); Key(KeyboardKey.One); Frames(5);
        Check(S.P.QuestsDone.Contains("first_cast"), "one press turns in 'A New Angler'");
        for (int i = 0; i < 4; i++) { Key(KeyboardKey.E); Frames(2); }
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
        Key(KeyboardKey.E); Frames(30);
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
        Key(KeyboardKey.E); Frames(30);
        Check(!S.InBoat && S.W.Walkable((int)(S.Pl.X / 16), (int)(S.Pl.Y / 16)), "hopping out at Mossy Marsh dock");
        Frames(10);
        Check(S.P.Visited.Contains("marsh"), "Mossy Marsh discovered");
        // call boat back via dock post
        var post = S.W.Props.First(pp => pp.Kind == "post" && pp.Key == "willow");
        S.Boat.X = 160; S.Boat.Y = 160;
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
            n.GoHome();
            string reg = S.W.RegionAt((int)(n.X / 16), (int)(n.Y / 16));
            bool reach = n.Key == "edda" ? Climb(S, n) : Reachable(S, n);
            Check(reach, $"{n.Name} ({reg}) is reachable on foot");
        }
        foreach (var pr in S.W.Props.Where(pp => pp.Interact != null))
        {
            bool ok = Reachable(S, pr.InteractPos) || Swims(S, pr.InteractPos, S.W.Docks.MinBy(d => Vector2.Distance(d.Landing, pr.InteractPos)));
            if (!ok) Check(false, $"{pr.Kind} {pr.Key} at {pr.InteractPos} reachable");
        }

        // ---- hotbar: number keys + SPACE use
        S.Pl.X = Sq.X; S.Pl.Y = Sq.Y; S.P.InBoat = false; S.Menu = null; S.Result = null;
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
        var beach = Shore(S); S.Pl.X = beach.X; S.Pl.Y = beach.Y;
        while (S.W.Collides(S.Pl.Feet(S.Pl.X, S.Pl.Y))) S.Pl.X += 4;
        Hold(KeyboardKey.A, 70);
        Check(S.Pl.Swimming, $"walking into shallow water starts swimming (x={S.Pl.X:0})");
        Hold(KeyboardKey.Space, 20);
        Check(S.Fish.State == "idle", "can't cast while swimming");
        Hold(KeyboardKey.A, 400);
        int ptx = (int)(S.Pl.X / 16), pty = (int)((S.Pl.Y - 2) / 16);
        Check(S.Pl.Swimming && S.W.Depth[pty * World.W + ptx] > 3, $"you can swim out into deep water (depth {S.W.Depth[pty * World.W + ptx]:0.0})");
        // ...but not through a wall of weather, and never into lava
        {
            var q = World.Seals.First(z => !S.IsOpen(z));
            float ang = 0; Vector2 edge = default;
            for (; ang < MathF.PI * 2; ang += 0.05f)
            {
                edge = new Vector2(q.Cx + MathF.Cos(ang) * q.Rx * 1.25f, q.Cy + MathF.Sin(ang) * q.Ry * 1.25f);
                if (S.W.SwimmablePx(edge.X, edge.Y - 2) && !S.W.Collides(S.Pl.Feet(edge.X, edge.Y), true)) break;
            }
            S.Pl.X = edge.X; S.Pl.Y = edge.Y; Frames(2);
            var inward = Vector2.Normalize(new Vector2(q.Cx, q.Cy) - edge);
            KeyboardKey kx = inward.X < 0 ? KeyboardKey.A : KeyboardKey.D, ky = inward.Y < 0 ? KeyboardKey.W : KeyboardKey.S;
            Hold(Math.Abs(inward.X) > Math.Abs(inward.Y) ? kx : ky, 600);
            Check(q.Reach(S.Pl.X, S.Pl.Y) > 1.0f, $"a closed sea stops swimmers too ({q.Id}, reach {q.Reach(S.Pl.X, S.Pl.Y):0.00})");
        }
        {
            int lava = Array.FindIndex(S.W.T, t => t == Tl.Lava), star = Array.FindIndex(S.W.T, t => t == Tl.StarPool);
            Check(lava >= 0 && !S.W.Swimmable(lava % World.W, lava / World.W) && star >= 0 && !S.W.Swimmable(star % World.W, star / World.W), "no swimming in lava or the Starfall lake");
        }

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
        bool Late(QuestDef q) => q.Shards > 0 || q.Id == "frozen_glow" || q.Requires.Any(x => Late(Quests.ById[x]));
        Check(Quests.All.Where(q => !Late(q)).All(q => !q.Items.Concat(q.StartItems).Any(i => i.StartsWith("item:relic"))), "no early quest hands out Enchantment Stones");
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
        tob2.GoHome();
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
        Try("fun", () => FunFeatures(S));

        // performance
        Game.Settings.Fancy = true;
        S.Pl.X = Sq.X; S.Pl.Y = Sq.Y; S.P.Clock = 22;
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
        S.Pl.X = Sq.X; S.Pl.Y = Sq.Y;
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
        Click(new Vector2(14 + 8 + 436 - 8 - 136 + 30, 10 + 48 + 22));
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
        for (int ty = 2; ty < World.SeaH - 2; ty += 2)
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
        Key(KeyboardKey.E); Frames(30);
        Check(S.InBoat, "and you can climb right in");
        Check(!S.CallBoatHere(), "calling does nothing while you're in the boat");
        S.P.InBoat = false; S.Boat.Occupied = false;

        // ---- secrets
        S.P.Visited.Remove("gnome"); S.P.Visited.Remove("duck");
        var duckIsle = World.Spot("duck", 0, 0);
        Check(!S.Explored(duckIsle.X, duckIsle.Y), "undiscovered secret islets lie under fog on the chart");
        S.Uncover(duckIsle, 16);
        Check(S.Explored(duckIsle.X, duckIsle.Y) && !S.Explored(World.Spot("gnome", 0, 0).X, World.Spot("gnome", 0, 0).Y), "sailing past lifts the fog there, and only there");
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

    /// <summary>Steers the boat with the keys towards a point.</summary>
    static void Steer(Session S, Vector2 to)
    {
        var d = to - new Vector2(S.Boat.X, S.Boat.Y);
        float a = MathF.Atan2(d.Y, d.X);
        int k = ((int)MathF.Round(a / (MathF.PI / 4)) + 8) % 8;
        Input.SimDown.Clear();
        if (k is 7 or 0 or 1) Input.SimDown.Add(KeyboardKey.D); if (k is 3 or 4 or 5) Input.SimDown.Add(KeyboardKey.A);
        if (k is 1 or 2 or 3) Input.SimDown.Add(KeyboardKey.S); if (k is 5 or 6 or 7) Input.SimDown.Add(KeyboardKey.W);
        float off = MathF.Abs(MathF.IEEERemainder(a - S.Boat.Heading, MathF.PI * 2));
        if (off < 0.5f && d.Length() > 90 && (S.Boat.Wind > 0.5f || S.Boat.Boosting)) Input.SimDown.Add(KeyboardKey.LeftShift);
    }

    static void FunFeatures(Session S)
    {
        S.Menu = null; S.Result = null; S.P.InBoat = false; S.Boat.Occupied = false; S.Fish.Cancel(); S.DerbyT = 0; Input.SimMouse = null; S.P.Clock = 12; S.P.Weather = "clear"; S.P.WeatherLeft = 99;
        foreach (var reg in World.RegionIds) if (reg != "" && !S.P.Visited.Contains(reg)) S.P.Visited.Add(reg);     // every sea open
        // ---- same movement at any frame rate
        var ends = new List<float>(); var boats = new List<float>();
        foreach (int fps in new[] { 30, 60, 144, 240 })
        {
            S.Pl.X = Lane.X; S.Pl.Y = Lane.Y; S.Pl.Swimming = false; Game.Step(1f / 60);
            S.Pl.X = Lane.X; S.Pl.Y = Lane.Y;
            Input.SimDown.Add(KeyboardKey.D); for (int i = 0; i < fps; i++) Game.Step(1f / fps); Input.SimDown.Clear();
            ends.Add(S.Pl.X);
            S.P.InBoat = true; S.Boat.Occupied = true; S.Boat.X = Sea.X; S.Boat.Y = Sea.Y; S.Boat.Vx = S.Boat.Vy = 0; S.Boat.Heading = 0;
            Input.SimDown.Add(KeyboardKey.D); for (int i = 0; i < fps * 2; i++) Game.Step(1f / fps); Input.SimDown.Clear();
            boats.Add(S.Boat.X); S.P.InBoat = false; S.Boat.Occupied = false;
        }
        Check(ends.Max() - ends.Min() < 2 && ends.Min() > Lane.X + 40, $"walking is the same at 30/60/144/240 fps ({string.Join(", ", ends.Select(e => $"{e:0.0}"))})");
        Check(boats.Max() - boats.Min() < 4 && boats.Min() > Sea.X + 60, $"sailing is the same at 30/60/144/240 fps ({string.Join(", ", boats.Select(e => $"{e:0.0}"))})");

        // ---- upgrading the bag from inside the bag
        S.P.BagLevel = 0; S.P.Coins = 500;
        S.Open(new BagMenu(S)); Frames(3);
        var u = BagMenu.UpgradeRect(Ui.Center(452, 250)); Click(new Vector2(u.CX(), u.CY()));
        Check(S.BagCap == 35 && S.P.Coins == 100, "the bag can be upgraded from inside the bag");
        Click(new Vector2(u.CX(), u.CY()));
        Check(S.BagCap == 35, "but not without the coins");
        S.Menu = null; Input.SimMouse = null;

        // ---- skills
        S.P.Level = 5; S.P.Perks.Clear();
        Check(S.PerkPoints == 4, "each level gives a skill point");
        float kg = S.MaxKg;
        S.Open(new PerkMenu(S)); Frames(2);
        var pc = PerkMenu.Card(Ui.Center(340, 250), 2); Click(new Vector2(pc.CX(), pc.CY()));
        Check(S.PerkLevel("muscle") == 1 && S.PerkPoints == 3 && S.MaxKg > kg, "clicking a skill spends a point and works");
        S.Menu = null; Input.SimMouse = null;

        // ---- cooking
        var meal = new FishItem { Uid = S.P.NextUid++, Fid = "moonlit_koi", W = 2, Value = 80 }; S.P.Bag.Add(meal);
        float luck = S.Fish.Luck(); S.P.FedHours = 0;
        Check(S.Cook(meal) && !S.P.Bag.Contains(meal) && S.P.FedHours > 0 && S.Fish.Luck() > luck, "a cooked fish is eaten and brings luck");

        // ---- feelings
        var tob = S.W.Npcs.First(n => n.Key == "tobias"); tob.GoHome();
        S.Pl.X = tob.X; S.Pl.Y = tob.Y - 30; Frames(2);
        Key(KeyboardKey.T); Frames(3); Check(S.WheelOpen, "T opens the wheel of feelings");
        Key(KeyboardKey.One + 2); Frames(70);
        Check(S.Emote == "laugh" && !S.WheelOpen && tob.Emote == "laugh", "and people nearby answer");

        // ---- ball
        Check(S.W.Balls.Count == 2, $"there are two ball fields ({string.Join(" ", S.W.Balls.Select(b => $"{b.X / 16:0},{b.Y / 16:0}"))})");
        foreach (var n in S.W.Npcs) n.GoHome();
        var ball = S.W.Balls[0]; ball.Reset(); ball.Z = 0; ball.Vz = 0;
        long goals = S.P.Stat("goals");
        S.Pl.X = ball.X; S.Pl.Y = ball.Y + 16; S.Pl.Swimming = false; S.SelectSlot(S.P.Hotbar.FindIndex(h => h.StartsWith("rod:")));
        Input.SimDown.Add(KeyboardKey.W);
        for (int i = 0; i < 150 && S.P.Stat("goals") == goals; i++) Frames(1);
        Input.SimDown.Clear();
        Check(S.P.Stat("kicks") > 0, "running into the ball kicks it"); Check(S.P.Stat("goals") > goals, "and it can go in the goal");
        Frames(100);
        var bat = new FishItem { Uid = S.P.NextUid++, Fid = "manta_ray", W = 60, Value = 80 }; S.P.Bag.Add(bat); S.AddToHotbar("fish:" + bat.Uid, true, true);
        S.SelectSlot(S.P.Hotbar.IndexOf("fish:" + bat.Uid));
        S.Pl.X = tob.X; S.Pl.Y = tob.Y - 12; S.Pl.Face = Dir.Down; long bonks = S.P.Stat("bonks"); tob.GoHome(); Frames(2);
        Key(KeyboardKey.Space); Frames(2); Check(S.P.Stat("bonks") == bonks + 1, "people can be bonked with a fish"); Frames(30);
        S.SelectSlot(S.P.Hotbar.FindIndex(h => h.StartsWith("rod:")));
        S.P.Items["firework"] = 1; Check(S.UseItem("firework") && S.Rockets.Count == 1 && S.P.Item("firework") == 0, "fireworks launch"); Frames(80); Check(S.Rockets.Count == 0 && S.Flashes.Count > 0, "and go off");

        // ---- free derby
        S.StartDerby(true); S.OnCatch(new CatchResult { Item = new FishItem { Fid = "barred_grouper", W = 45, Value = 50 }, Zone = "ocean" }); S.Result = null;
        S.DerbyT = 0.01f; Frames(3); Check(!S.DerbyOn && S.Record("derby") >= 45, "the derby can be played again for a record");

        // ---- races: sail every course with the keys
        Check(S.Courses.Count == 9, $"every big island has a boat race ({string.Join(", ", S.Courses.Select(c => $"{c.Id} {c.Length:0}px"))})");
        foreach (var (boat, perk) in new[] { ("rowboat", 0), ("skiff", 2), ("gondola", 5) })
        {
            S.P.Boat = S.Boat.Id = boat; S.P.Perks["wheel"] = perk; S.P.CoffeeHours = 0;
            foreach (var c in S.Courses)
            {
                S.P.Records.Remove("race_" + c.Id); S.P.Ghosts.Remove(c.Id); S.Race = null; S.P.InBoat = false; S.Boat.Occupied = false; Frames(250); S.Menu = null; S.Result = null;
                var start = c.Gates[0]; var back = Vector2.Normalize(c.Gates[0] - c.Gates[1]);
                S.Boat.X = start.X + back.X * 26; S.Boat.Y = start.Y + back.Y * 26; S.Boat.Vx = -back.X * 60; S.Boat.Vy = -back.Y * 60; S.Boat.Heading = MathF.Atan2(-back.Y, -back.X); S.Boat.Wind = 1;
                S.P.InBoat = true; S.Boat.Occupied = true; S.Pl.X = S.Boat.X; S.Pl.Y = S.Boat.Y;
                for (int i = 0; i < 60 * 6; i++) { if (S.Race != null) break; if (S.RaceHere == c) S.AskRace(); Steer(S, start); Frames(1); }
                int g = 0;
                while (S.Race != null && g++ < 60 * 200) { Steer(S, c.Gates[S.Race.Next % c.Gates.Count]); for (int k = 0; k < 3; k++) Game.Step(1 / 60f); if (boat == "skiff" && c.Id == "willow" && g == 60) Shot("c_race"); }
                Input.SimDown.Clear();
                float t = S.Record("race_" + c.Id);
                Check(t > 0 && S.P.Ghosts.ContainsKey(c.Id), $"{boat} round {c.Id}: {t:0.0}s = medal {c.Medal(t)} (pars {c.Par(1):0}/{c.Par(2):0}/{c.Par(3):0})");
                Frames(1); S.Race = null;
            }
        }
        S.P.InBoat = false; S.Boat.Occupied = false;
        S.Save(); var re = Profile.Load(2);
        Check(re.Records.Count > 5 && re.Ghosts.Count == 9 && re.Perks.Count > 0, "records, ghosts and skills are saved");
    }

    /// <summary>Loads copies of saves from an older version out of a folder, also standing anywhere on the islands (DI_QUICK=5, DI_SAVES=folder).</summary>
    static void OldSaves(string folder)
    {
        foreach (var f in Directory.GetFiles(folder, "*.json"))
        {
            Profile.Delete(1); File.Copy(f, Path.Combine(Paths.GuestSaves, "slot1.json"), true);
            var p = Profile.Load(1);
            Check(p != null, "an old save loads"); if (p == null) continue;
            long coins = p.Coins; int fish = p.Bag.Count, level = p.Level;
            Game.StartSession(p, 1); var S = ((PlayScreen)Game.Screen).S; Frames(30); S.Menu = null; Frames(10); Shot("old_save");
            Check(S.P.Coins == coins && S.P.Bag.Count == fish && S.P.Level == level, $"with everything in it (level {level}, {fish} fish)");
            Check(!S.W.Collides(S.Pl.Feet(S.Pl.X, S.Pl.Y)) || S.InBoat || S.Pl.Swimming, "and the player isn't stuck");
        }
        int stuck = 0, tried = 0; var r = new Random(4);
        for (int i = 0; i < 60; i++)
        {
            var isl = World.Islands[r.Next(6)];
            var p = new Profile { Name = "Old", X = (isl.Cx + r.Next(-12, 13)) * 16, Y = (isl.Cy + r.Next(-9, 10)) * 16 };
            Game.StartSession(p, 2); var S = ((PlayScreen)Game.Screen).S; Frames(8); S.Menu = null; Frames(2);
            if (S.Pl.Swimming) continue;
            tried++;
            var a = new Vector2(S.Pl.X, S.Pl.Y); float far = 0;
            foreach (var k in new[] { KeyboardKey.W, KeyboardKey.D, KeyboardKey.S, KeyboardKey.A }) { Input.SimDown.Add(k); Frames(12); Input.SimDown.Clear(); far = Math.Max(far, Vector2.Distance(a, new(S.Pl.X, S.Pl.Y))); }
            if (far < 6) { stuck++; Console.WriteLine($"  stuck at {a}"); }
        }
        Check(stuck == 0, $"standing anywhere on the islands still works ({tried} spots)");
    }

    /// <summary>Menus, HUD and hints (set DI_QUICK=3).</summary>
    static void UiShots()
    {
        var p = new Profile { Name = "Robin" };
        Game.StartSession(p, 1);
        var S = ((PlayScreen)Game.Screen).S;
        void At(float x, float y) { S.Pl.X = x; S.Pl.Y = y; S.CamX = x - Game.VW / 2; S.CamY = y - Game.VH / 2; }
        Frames(90); Shot("a_intro"); S.Menu = null;
        Frames(10); Shot("b_start"); S.P.Stats["h_move"] = 500;
        At(Deck.X, Deck.Y); S.Pl.Face = Dir.Right; Frames(60 * 7); Shot("b_dock");
        Input.SimDown.Add(KeyboardKey.Space); Input.SimPressed.Add(KeyboardKey.Space); Frames(40); Shot("b_charge"); Input.SimDown.Clear(); Input.SimReleased.Add(KeyboardKey.Space); Frames(5);
        S.Fish.DebugStart(new FishItem { Fid = "sunny_snapper", W = 2, Value = 12 }, new Vector2(S.Pl.X + 60, S.Pl.Y), "coast"); Frames(30); Shot("b_reel"); S.Fish.Cancel();
        S.OnCatch(new CatchResult { Item = new FishItem { Fid = "moonlit_koi", W = 6.42f, Value = 140, Mut = "Shiny" }, Zone = "pond" }); S.ResultT = 1.6f; Frames(2); Shot("c_result"); S.Result = null;
        S.Result = new CatchResult { Item = new FishItem { Fid = "manta_ray", W = 180 }, Snapped = true, MaxKg = 8 }; S.ResultT = 1; Frames(2); Shot("c_snap"); S.Result = null;
        foreach (var f in FishData.All.Take(22)) { S.OnCatch(new CatchResult { Item = new FishItem { Fid = f.Id, W = f.WMax * 0.6f, Value = f.Value }, Zone = "pond" }); S.Result = null; }
        S.P.Coins = 2450; S.P.Level = 6; S.Toasts.Clear();
        var tob = S.W.Npcs.First(n => n.Key == "tobias"); tob.GoHome(); At(tob.X, tob.Y - 13); Frames(20);
        S.Open(new NpcMenu(S, tob)); Frames(60); Shot("d_npc"); Key(KeyboardKey.One); Frames(60); Shot("d_done"); for (int i = 0; i < 3; i++) { Key(KeyboardKey.E); Frames(40); } Shot("d_after"); S.Menu = null;
        var pip = S.W.Npcs.First(n => n.Key == "pip"); pip.GoHome(); At(pip.X, pip.Y + 16);
        S.Open(new NpcMenu(S, pip)); Frames(50); Key(KeyboardKey.One); Frames(70); Shot("d_offer"); Key(KeyboardKey.E); Frames(5); S.Menu = null;
        foreach (var q in new[] { "market_day", "special_delivery", "set_sail", "pond_life", "big_one" }) S.AcceptQuest(q, true);
        S.Open(new QuestMenu(S)); Frames(5); Shot("e_quests"); S.Open(new MapMenu(S)); Frames(5); Shot("e_map"); S.Open(new PerkMenu(S)); Frames(5); Shot("e_perks");
        S.Open(new BagMenu(S)); Frames(5); Shot("e_bag"); S.Open(new CampMenu(S)); Frames(5); Shot("e_camp"); S.Open(new CampMenu(S, true)); Frames(5); Shot("e_cook");
        S.P.Records["race_willow"] = 40; S.P.Records["race_marsh"] = 70; S.P.Records["keepup"] = 7; S.Open(new BoardMenu(S)); Frames(5); Shot("e_board"); S.Menu = null;
        SettingsPanel.SetTab(1); S.Open(new SettingsMenu(S)); Frames(5); Shot("e_settings"); SettingsPanel.SetTab(0); S.Menu = null;
        S.P.LuckHours = 2; S.P.FedHours = 5; S.P.FedLuck = 0.3f;
        foreach (var n in S.W.Npcs) n.GoHome();
        var b = S.W.Balls[0]; At(b.X + 10, b.Y + 14); S.Pl.Face = Dir.Up; var nib = S.W.Npcs.First(n => n.Key == "nib"); nib.X = b.X - 40; nib.Y = b.Y + 6; nib.Say("Kick the ball!"); Frames(8); Shot("f_ball");
        var bd = S.W.Props.First(q => q.Kind == "board"); At(bd.X, bd.Y + 14); Frames(40); Shot("f_board");
        S.WheelOpen = true; Frames(3); Shot("f_wheel"); S.WheelOpen = false; S.Feel("heart"); Frames(50); Shot("f_feel");
        S.P.Clock = 22; S.P.AddItem("firework", 3); for (int i = 0; i < 3; i++) { S.UseItem("firework"); Frames(14); } Frames(45); Shot("f_fireworks");
        S.P.Clock = 12; var c = S.Courses[0]; var g0 = c.Gates[0]; S.Boat.X = g0.X - 40; S.Boat.Y = g0.Y - 20; S.P.InBoat = true; S.Boat.Occupied = true; S.Boat.Wind = 0.6f; Frames(40); Shot("g_gate");
        S.P.InBoat = false; S.Boat.Occupied = false;
        foreach (var (w, h) in new[] { (1280, 720), (1440, 900), (3440, 1440), (2560, 1600) }) { Game.ForcedSize = (w, h); At(Sq.X, Sq.Y); Frames(40); Shot($"h_{w}x{h}"); S.Open(new NpcMenu(S, tob)); Frames(40); Shot($"h_{w}x{h}_npc"); S.Menu = null; }
        Game.ForcedSize = (960, 540); Frames(5);
        Console.WriteLine("ALL OK");
    }

    static void Click(Vector2 at)
    {
        Input.SimMouse = at; Frames(1);
        Input.SimMouseDown = true; Frames(1);
        Input.SimMouseDown = false; Frames(2);
    }

    /// <summary>Walks all the way round and up the mountain with the keys, the way a player would.</summary>
    static bool Climb(Session S, Npc n)
    {
        var m = S.W.Peak; S.Menu = null; S.P.InBoat = false; S.Boat.Occupied = false;
        S.Pl.X = m.Bx - 150; S.Pl.Y = m.By + 3; Frames(3);
        bool right = true; int shot = 0;
        // walk to the end of each stretch, then W to go round the back or S to come out in front
        for (int leg = 0; leg < m.Legs + 1; leg++, right = !right)
        {
            Input.SimDown.Clear();
            Console.WriteLine($"  leg {leg}: at {S.Pl.X - m.Bx:0.0},{S.Pl.Y - m.By:0.0} on {S.Climbing}, bend {S.TurnWay}");
            if (leg == 1) Shot("climb_turn");
            if (leg > 0)
            {
                int was = S.Climbing, way = S.TurnWay;
                Check(way == (leg % 2 == 1 ? 1 : 2), $"bend {leg} asks for {(leg % 2 == 1 ? "W" : "S")} ({way})");
                Input.SimDown.Add(way == 2 ? KeyboardKey.S : KeyboardKey.W); Frames(8); Input.SimDown.Clear();
                if (leg <= 2) Check(S.Climbing == was + 1, $"pressing {(way == 2 ? "S" : "W")} at bend {leg} goes round ({was} to {S.Climbing})");
            }
            Input.SimDown.Add(right ? KeyboardKey.D : KeyboardKey.A);
            float last = -1; int still = 0;
            for (int f = 0; f < 900 && still < 6; f++) { last = S.Pl.X; Frames(1); still = MathF.Abs(S.Pl.X - last) < 0.2f ? still + 1 : 0; if (f == 60 && shot++ < 12) Shot("climb_" + leg); if (Vector2.Distance(new(S.Pl.X, S.Pl.Y), new(n.X, n.Y)) < 22) { Input.SimDown.Clear(); Shot("climb_top"); return true; } }
        }
        Input.SimDown.Clear();
        Console.WriteLine($"  got to {S.Pl.X - m.Bx:0},{S.Pl.Y - m.By:0}");
        return false;
    }

    /// <summary>The sled at the top takes you to the foot; and you can walk back down the way you came.</summary>
    static void Mountain(Session S)
    {
        var sled = S.W.Props.First(p => p.Kind == "sled");
        S.Pl.X = sled.X - 2; S.Pl.Y = sled.Y + 10; S.Pl.Face = Dir.Up; S.Climbing = S.W.Peak.Legs - 1; Frames(3);
        Check(S.Target == sled, "the sled at the summit can be used");
        Shot("sled_top");
        Key(KeyboardKey.E); Frames(40);
        Check(S.Pl.Y > S.W.Peak.By && Math.Abs(S.Pl.X - S.W.Peak.Bx) < 220 && !S.W.Collides(S.Pl.Feet(S.Pl.X, S.Pl.Y)), $"the sled lands you at the foot ({S.Pl.X - S.W.Peak.Bx:0},{S.Pl.Y - S.W.Peak.By:0})");
        Shot("sled_bottom");
        // and the long way: from the summit, walk back down, pressing W or S at each bend
        var m = S.W.Peak; var top = m.Ledge(m.Fronts - 1, 1);
        S.Pl.X = top.X; S.Pl.Y = top.Y; S.Climbing = m.Legs - 1; Frames(3);
        bool left = true;
        for (int leg = 0; leg < m.Legs + 1 && S.Climbing != -1; leg++, left = !left)
        {
            Input.SimDown.Clear();
            if (leg > 0 && S.TurnWay != 0) { Input.SimDown.Add(S.TurnWay == 2 ? KeyboardKey.S : KeyboardKey.W); Frames(8); Input.SimDown.Clear(); }
            Input.SimDown.Add(left ? KeyboardKey.A : KeyboardKey.D);
            float last; int still = 0;
            for (int f = 0; f < 900 && still < 6; f++) { last = S.Pl.X; Frames(1); still = MathF.Abs(S.Pl.X - last) < 0.2f ? still + 1 : 0; if (m.Side(S.Pl.X, S.Pl.Y) == 0) break; }
            if (m.Side(S.Pl.X, S.Pl.Y) == 0) break;
        }
        Input.SimDown.Clear();
        Check(m.Side(S.Pl.X, S.Pl.Y) == 0 && S.Pl.Y > m.By - 20, $"and you can walk all the way back down ({S.Pl.X - m.Bx:0},{S.Pl.Y - m.By:0})");
        // anywhere along the lowest stretch, holding S hops you down onto the snow
        int off = 0, spots = 0;
        foreach (float t in new[] { 0.25f, 0.4f, 0.55f, 0.7f, 0.85f, 0.97f })
        {
            var at = m.Ledge(0, t); S.Pl.X = at.X; S.Pl.Y = at.Y; S.Climbing = 0; Frames(2); spots++;
            Input.SimDown.Clear(); Input.SimDown.Add(KeyboardKey.S); Frames(50); Input.SimDown.Clear(); Frames(5);
            bool down = m.Side(S.Pl.X, S.Pl.Y) == 0 && S.Pl.Y > at.Y + 4 && !S.W.Collides(S.Pl.Feet(S.Pl.X, S.Pl.Y));
            if (down) off++; else Console.WriteLine($"    stuck at {t}: {S.Pl.X - m.Bx:0},{S.Pl.Y - m.By:0}");
        }
        Check(off == spots, $"from the lowest stretch, S hops you down onto the snow ({off}/{spots})");
        // and higher up, S does nothing silly: you stay on the path
        var high = m.Ledge(2, 0.5f); S.Pl.X = high.X; S.Pl.Y = high.Y; S.Climbing = 4; Frames(2);
        Input.SimDown.Add(KeyboardKey.S); Frames(40); Input.SimDown.Clear(); Frames(3);
        Check(m.Side(S.Pl.X, S.Pl.Y) == 1, "higher up, S keeps you on the path");
    }

    /// <summary>Can you get from the dock to here on foot and by swimming?</summary>
    static bool Swims(Session S, Vector2 to, Dock from)
    {
        const int G = 6; (int, int) K(Vector2 p) => ((int)(p.X / G), (int)(p.Y / G));
        var seen = new HashSet<(int, int)> { K(from.Landing) }; var q = new Queue<(int, int)>(seen);
        while (q.Count > 0 && seen.Count < 200000)
        {
            var (x, y) = q.Dequeue();
            if (Vector2.Distance(new(x * G, y * G), to) < 18) return true;
            foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                if (!seen.Contains((x + dx, y + dy)) && !S.W.Collides(S.Pl.Feet((x + dx) * G, (y + dy) * G), true)) { seen.Add((x + dx, y + dy)); q.Enqueue((x + dx, y + dy)); }
        }
        return false;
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
            if (Tl.Plank(t) && y < World.SeaH || S.W.Portals.Any(p => !p.In && Raylib.CheckCollisionRecs(p.Area, new Rectangle(x * 16 - 8, y * 16 - 8, 32, 32)))) { found = true; break; }
            foreach (var (ddx, ddy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
            {
                int nx = x + ddx, ny = y + ddy, k = ny * World.W + nx;
                if (seen.Contains(k) || !S.W.Walkable(nx, ny) || !S.W.CanStep(x, y, nx, ny)) continue;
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

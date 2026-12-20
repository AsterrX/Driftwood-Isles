using System.Numerics;
using Raylib_cs;

namespace Driftwood;

/// <summary>
/// Short tall clips for TikTok and the like (DI_QUICK=clips): the game as it is, at 270x480 game pixels (four times
/// that is 1080x1920). Each clip goes to its own folder under [shots]; DI_HOOKS=0 leaves out the line of text on top.
/// swift tools/make_promo.swift [folder] [out.mp4] turns each one into a video.
/// </summary>
public static partial class Tester
{
    static bool hooks = true;
    static void Hook(string text) { if (hooks) Say(text); }

    static Session ClipSession()
    {
        var p = new Profile { Name = "Marina", Coins = 25000, Level = 24 };
        p.Look = new Look { Hat = "bucket", HatColor = "e06050", Hair = "long", HairColor = "c98a3a", Skin = "eab48a", Shirt = "5a7ac0", Pants = "3a3a4a" };
        p.Flags.Add("intro");
        Game.StartSession(p, 3);
        var S = ((PlayScreen)Game.Screen).S;
        S.Menu = null; Hud.Clean = true;
        foreach (var r in World.RegionIds) if (r != "") S.P.Visited.Add(r);
        S.P.SetFlag("open_trench");
        return S;
    }

    static void PlaceAt(Session S, Vector2 at, float clock, string weather = "clear", Dir face = Dir.Down)
    {
        S.Fish.Cancel(); S.Result = null; S.Menu = null; S.P.InBoat = false; S.Boat.Occupied = false; S.Climbing = -1; S.Emote = null;
        Input.SimDown.Clear();
        S.Pl.X = at.X; S.Pl.Y = at.Y; S.Pl.Face = face;
        S.P.Clock = clock; S.P.Weather = weather; S.P.WeatherLeft = 99;
        S.CamX = S.Pl.X - Game.VW / 2; S.CamY = S.Pl.Y - Game.VH / 2;
        var mute = Snd.Heard; Snd.Heard = null;
        Frames(40); S.Toasts.Clear(); S.CamX = S.Pl.X - Game.VW / 2; S.CamY = S.Pl.Y - Game.VH / 2;
        Snd.Heard = mute;
    }

    static void ReelLikeAPlayer(Session S, float finishIn, int most = 420, Action<int> extra = null)
    {
        int i = 0, from = recN;
        while (S.Fish.State is "reel" or "haul" && i < most)
        {
            var F = S.Fish; float ahead = F.BarX + F.BarW / 2 + F.BarV * 0.16f;
            if (F.State == "reel" && F.FishX > ahead) Input.SimDown.Add(KeyboardKey.Space); else Input.SimDown.Remove(KeyboardKey.Space);
            if (F.State == "reel") F.Progress = Math.Max(F.Progress, Math.Min(0.999f, (recN - from) / finishIn));
            extra?.Invoke(i);
            Rec("reel", 1); i++;
        }
        Input.SimDown.Remove(KeyboardKey.Space);
    }

    static void StartClip(string folder)
    {
        RecTo(folder); heard.Clear(); music.Clear(); caption = null; bigText = null; blackout = false; flashAt = -99;
        Snd.Heard = (name, pitch, vol) => heard.Add((recN, name, pitch, vol));
    }

    static void EndClip(string folder)
    {
        Snd.Heard = null; caption = null;
        File.WriteAllLines(Path.Combine(recDir, "scenes.txt"), new[] { $"clip 0 {recN}" });
        WriteSoundtrack(folder, recN);
        Console.WriteLine($"CLIP {folder}: {recN} frames, {recN / 30f:0.0}s");
    }

    /// <summary>A quick cast from where you stand: a short wind-up, and the line out.</summary>
    static void QuickCast(Session S, int wind = 7, int fly = 12)
    {
        Hold(KeyboardKey.Space); Input.SimPressed.Add(KeyboardKey.Space); Rec("cast", wind);
        Hold(); Input.SimReleased.Add(KeyboardKey.Space); Rec("cast", fly);
    }

    /// <summary>Walks one way until close enough to who, then lets go of the keys.</summary>
    static void RunTo(Session S, Vector2 to, float near, int most = 90)
    {
        for (int i = 0; i < most; i++)
        {
            var d = to - new Vector2(S.Pl.X, S.Pl.Y);
            if (d.Length() < near) break;
            var keys = new List<KeyboardKey>();
            if (d.X > 3) keys.Add(KeyboardKey.D); if (d.X < -3) keys.Add(KeyboardKey.A);
            if (d.Y > 3) keys.Add(KeyboardKey.S); if (d.Y < -3) keys.Add(KeyboardKey.W);
            Hold(keys.ToArray()); Rec("run", 1);
        }
        Hold();
    }

    static void Clips()
    {
        hooks = Environment.GetEnvironmentVariable("DI_HOOKS") != "0";
        string tag = hooks ? "" : "_clean";
        string only = Environment.GetEnvironmentVariable("DI_CLIP") ?? "";
        bool Want(string n) => only == "" || only.Split(',').Contains(n);
        Game.ExactView = Environment.GetEnvironmentVariable("DI_WIDE") == "1" ? (480, 270) : (270, 480);   // four times that is 1080x1920, close enough to see faces
        Game.Overlay = DrawFx;
        Session.ShowReveals = false;
        captionTop = true;
        var S = ClipSession();
        var dock = Deck;

        // ---- 1. catch after catch, up the rarities, all the way to a Mythic
        if (Want("combo"))
        {
            StartClip("tt_combo" + tag);
            var ladder = new[] { "Common", "Uncommon", "Rare", "Epic", "Legendary", "Mythic" }
                .Select(r => FishData.All.Where(f => !f.Junk && f.Rarity == r).OrderBy(f => f.Id.GetHashCode() & 0xffff).First()).ToList();
            if (!S.P.Rods.Contains("starlight")) S.P.Rods.Add("starlight");
            S.P.Rod = "starlight"; S.AddToHotbar("rod:starlight", true, true);
            PlaceAt(S, dock, 11, "clear", Dir.Down);
            Hook("fishing until I get a MYTHIC");
            for (int k = 0; k < ladder.Count; k++)
            {
                var fd = ladder[k]; bool last = k == ladder.Count - 1;
                QuickCast(S, k == 0 ? 10 : 6, k == 0 ? 14 : 10);
                S.Fish.DebugStart(new FishItem { Fid = fd.Id, W = MathF.Round((fd.WMin + fd.WMax) * (last ? 0.8f : 0.5f), 2), Value = fd.Value, Mut = last ? "Shiny" : null }, S.Fish.Bob, "ocean");
                ReelLikeAPlayer(S, last ? 70 : 14, last ? 200 : 60, i => { if (last) S.Shake = Math.Max(S.Shake, 0.08f + i * 0.002f); });
                if (last) { Flash(10); S.Shake = 0.7f; S.Feel("wow"); Hook("MYTHIC!!"); }
                else Hook($"#{k + 1}  {fd.Rarity}...");
                Rec("card", last ? 75 : 16);
                S.Result = null;
            }
            S.Feel("heart"); Rec("end", 20);
            music.Add((0, recN, CoralWithDrums(40), 0, 0.85f, 0, 20));
            EndClip("tt_combo" + tag);
        }

        // ---- 2. a fish is a perfectly good bat
        if (Want("bonk"))
        {
            StartClip("tt_bonk" + tag);
            var ball = S.W.Balls[0]; ball.Reset(); ball.Z = 0; ball.Vz = 0; ball.Vx = ball.Vy = 0;
            var bat = new FishItem { Uid = S.P.NextUid++, Fid = "manta_ray", W = 60, Value = 80 };
            S.P.Bag.Add(bat); S.AddToHotbar("fish:" + bat.Uid, true, true); S.SelectSlot(S.P.Hotbar.IndexOf("fish:" + bat.Uid));
            var start = new Vector2(ball.X - 80, ball.Y + 32);
            var folk = S.W.Npcs.Where(n => n.Visible && n.Villager && !n.Small).Take(3).ToList();
            for (int k = 0; k < folk.Count; k++)
            {
                var n = folk[k]; n.HomeX = n.X = start.X + 22 + k * 24; n.HomeY = n.Y = start.Y - 15; n.Roam = 0; n.Home = Dir.Down; n.GoHome();
            }
            PlaceAt(S, start, 15, "clear", Dir.Right);
            foreach (var n in folk) { n.X = n.HomeX; n.Y = n.HomeY; n.Face = Dir.Down; }
            Hook("when they won't stop talking");
            Rec("look", 8);
            foreach (var n in folk)
            {
                RunTo(S, new Vector2(n.X, n.Y + 15), 3, 40);
                S.Pl.Face = Dir.Up; Input.SimPressed.Add(KeyboardKey.Space); Rec("bonk", 12);
            }
            Hook("and for my next trick");
            RunTo(S, new Vector2(ball.X, ball.Y + 15), 3, 60);
            S.Pl.Face = Dir.Up; Rec("aim", 6);
            Input.SimPressed.Add(KeyboardKey.Space);
            Rec("smash", 70);
            S.Feel("laugh"); Rec("end", 16);
            S.SelectSlot(S.P.Hotbar.FindIndex(h => h.StartsWith("rod:")));
            music.Add((0, recN, Composer.Build("village"), 0, 0.85f, 0, 20));
            EndClip("tt_bonk" + tag);
        }

        // ---- 3. a boat race, flat out
        if (Want("race"))
        {
            StartClip("tt_race" + tag);
            var c = S.Courses.First(q => q.Id == "coral");
            S.P.Records.Remove("race_" + c.Id); S.P.Ghosts.Remove(c.Id); S.Race = null;
            if (!S.P.Boats.Contains("gondola")) S.P.Boats.Add("gondola");
            var s0 = c.Gates[0]; var back = Vector2.Normalize(c.Gates[0] - c.Gates[1]);
            PlaceAt(S, s0 + back * 26, 16.5f);
            S.P.Boat = S.Boat.Id = "gondola"; S.P.InBoat = true; S.Boat.Occupied = true;
            S.Boat.X = s0.X + back.X * 26; S.Boat.Y = s0.Y + back.Y * 26; S.Boat.Vx = -back.X * 60; S.Boat.Vy = -back.Y * 60; S.Boat.Heading = MathF.Atan2(-back.Y, -back.X); S.Boat.Wind = 1; S.Boat.Wake.Clear();
            S.Pl.X = S.Boat.X; S.Pl.Y = S.Boat.Y; S.CamX = S.Pl.X - Game.VW / 2; S.CamY = S.Pl.Y - Game.VH / 2;
            Hook("can I beat the gold time?");
            for (int i = 0; i < 90 && S.Race == null; i++) { if (S.RaceHere == c) S.AskRace(); Steer(S, s0); Rec("start", 1); }
            recSteps = 3;
            int r0 = recN;
            while (S.Race != null && recN - r0 < 600) { Steer(S, c.Gates[S.Race.Next % c.Gates.Count]); Rec("race", 1); }
            recSteps = 2; Input.SimDown.Clear();
            float t = S.Record("race_" + c.Id);
            if (t > 0) { Flash(6); Hook(c.Medal(t) >= 3 ? "GOLD." : $"{t:0.0}s - so close"); }
            Rec("finish", 60);
            S.P.InBoat = false; S.Boat.Occupied = false; S.Menu = null; S.Result = null;
            music.Add((0, recN, CoralWithDrums(60), 0, 0.9f, 0, 20));
            EndClip("tt_race" + tag);
        }

        // ---- 4. straight into a legend
        if (Want("legend"))
        {
            StartClip("tt_legend" + tag);
            var l = Session.Legends[5];
            if (!S.P.Rods.Contains("leviathan")) S.P.Rods.Add("leviathan");
            S.P.Rod = "leviathan"; S.AddToHotbar("rod:leviathan", true, true);
            if (!S.P.Boats.Contains("dragonboat")) S.P.Boats.Add("dragonboat");
            S.P.Boat = "dragonboat"; S.Boat.Id = "dragonboat";
            PlaceAt(S, new Vector2(l.X - 50, l.Y + 10), 20);
            Put(S, l.X - 50, l.Y + 10, true); S.Boat.Heading = 0; S.Pl.Face = Dir.Right;
            var mute = Snd.Heard; Snd.Heard = null; Frames(20); Snd.Heard = mute;
            Hook("it took 47 casts to find this thing");
            int boss0 = recN;
            S.Fish.Boss = l; S.Fish.Aim = new(1, 0); S.Fish.DebugBoss(l, new Vector2(l.X + 20, l.Y));
            Rec("rise", 2);
            recSteps = 3;
            while (S.Fish.Rising && recN - boss0 < 140) Rec("rise", 1);
            recSteps = 2;
            Hook("DON'T LET GO");
            Session.ShowReveals = true;     // the whole show when it's landed
            ReelLikeAPlayer(S, 110, 460, i => { if (i % 24 == 0) S.Shake = Math.Max(S.Shake, 0.35f); });
            Console.WriteLine($"landed at frame {recN}");
            Flash(8);
            Rec("haul", 50);
            Session.ShowReveals = false;
            // the boss music gives way to the legend's own fanfare
            int sting = heard.Where(h => h.Item2 == "legend_sting").Select(h => h.Item1).DefaultIfEmpty(recN).First();
            music.Add((0, Math.Min(recN, sting + 6), Composer.Build("boss"), 0, 0.85f, 0, 8));
            S.Result = null;
            EndClip("tt_legend" + tag);
        }

        // ---- 5. the mountain at triple speed, then the sled
        if (Want("sled"))
        {
            StartClip("tt_sled" + tag);
            var m = S.W.Peak;
            PlaceAt(S, m.Ledge(0, 0.1f), 13, "snow", Dir.Right); S.Climbing = 0;
            Hook("speedrunning the mountain");
            recSteps = 12;
            int c0 = recN;
            // along the front to the right, W round the back at the bend, along the back to the left, S out in front
            everyStep = () =>
            {
                bool front = S.Climbing < 0 || S.Climbing % 2 == 0, top = S.Climbing == m.Legs - 1;
                var keys = new List<KeyboardKey> { front ? KeyboardKey.D : KeyboardKey.A };
                if (front && S.TurnWay == 1 && !top && S.Pl.X > m.Bx) keys.Add(KeyboardKey.W);
                if (!front && S.TurnWay == 2 && S.Pl.X < m.Bx) keys.Add(KeyboardKey.S);
                Hold(keys.ToArray());
            };
            while (recN - c0 < 170 && !m.AtSummit(S.Pl.X, S.Pl.Y)) Rec("climb", 1);
            Console.WriteLine($"climbed in {recN - c0} frames, summit {m.AtSummit(S.Pl.X, S.Pl.Y)}, leg {S.Climbing}");
            everyStep = null; recSteps = 2; Hold();
            var sled = S.W.Props.First(q => q.Kind == "sled");
            PlaceAt(S, new Vector2(sled.X - 2, sled.Y + 10), 13, "snow", Dir.Up); S.Climbing = m.Legs - 1;
            Flash(5); Hook("the fast way down");
            Rec("summit", 12);
            Input.SimPressed.Add(KeyboardKey.E);
            Rec("sled", 80);
            S.Toasts.Clear();
            S.Feel("laugh"); Rec("bottom", 30);
            music.Add((0, recN, CoralWithDrums(48), 0, 0.85f, 0, 20));
            EndClip("tt_sled" + tag);
        }

        Game.Overlay = null; Game.ExactView = null; captionTop = false; recSteps = 2;
        Console.WriteLine("CLIPS OK");
    }

    /// <summary>Every rarity's bite and catch, to look at (DI_QUICK=reveals).</summary>
    static void Reveals()
    {
        Game.ExactView = (480, 270);
        var S = ClipSession(); Session.ShowReveals = true;
        S.P.Rod = "willow"; S.SelectSlot(S.P.Hotbar.FindIndex(h => h.StartsWith("rod:")));
        PlaceAt(S, Deck, 11, "clear", Dir.Down);
        foreach (var r in new[] { "Common", "Uncommon", "Rare", "Epic", "Legendary", "Mythic" })
        {
            var fd = FishData.All.First(f => !f.Junk && f.Rarity == r);
            Hold(KeyboardKey.Space); Input.SimPressed.Add(KeyboardKey.Space); Frames(14); Hold(); Input.SimReleased.Add(KeyboardKey.Space); Frames(40);
            S.Fish.State = "bite"; S.Fish.T = 5; S.Fish.Catch = new FishItem { Fid = fd.Id, W = fd.WMin, Value = fd.Value };
            Frames(6); Crop($"bite_{r}", S, S.Pl.X, S.Pl.Y - 30, 60, 40, 4);
            S.Fish.DebugStart(S.Fish.Catch, S.Fish.Bob, "ocean");
            for (int i = 0; i < 400 && S.Fish.State is "reel" or "haul"; i++) { S.Fish.Progress = Math.Max(S.Fish.Progress, i / 20f); Frames(1); }
            foreach (int f in new[] { 2, 4, 6, 10, 26 }) { while (S.ResultT < f / 30f) Frames(1); Shot($"card_{r}_{f}"); }
            S.Result = null; Frames(10);
        }
        Game.ExactView = null;
        Console.WriteLine("REVEALS OK");
    }

    /// <summary>3.3.0's new bits: the next-rod chip, the daily board, and a legend's first appearance (DI_QUICK=v330).</summary>
    static void V330()
    {
        Game.ExactView = Environment.GetEnvironmentVariable("DI_TALL") == "1" ? (270, 480) : (480, 270);
        var S = ClipSession(); Session.ShowReveals = true;
        PlaceAt(S, Deck, 11, "clear", Dir.Down);
        S.P.Level = 9; S.P.Coins = 6200; S.P.Rods = new() { "willow", "bamboo", "mosswood", "cascade", "spore", "swift", "coral" };
        Hud.Clean = false; S.P.Stats["daily_date"] = 0;
        Frames(4); Shot("hud_saving");
        S.P.Coins = 9800; Frames(4); Shot("hud_ready");
        S.P.AddStat("caught", 7); S.P.AddStat("perfects", 9);
        S.Open(new QuestMenu(S)); Frames(30); Shot("dailies");
        S.P.AddStat("perfects", 10); S.P.AddStat("caught", 40); Frames(4); S.Menu = null; Frames(50); Shot("daily_toast"); Console.WriteLine($"coins after daily {S.P.Coins}");
        var l = Session.Legends[2]; S.Omen = l; S.OmenT = 0;
        foreach (float t in new[] { 0.12f, 0.3f, 0.6f, 0.95f, 1.2f, 2.0f, 2.55f }) { S.OmenT = t - 1 / 60f; Frames(1); Shot($"omen_{t:0.00}"); }
        Game.ExactView = null;
        Console.WriteLine("V330 OK");
    }
}

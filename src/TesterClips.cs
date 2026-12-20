using System.Numerics;
using Raylib_cs;

namespace Driftwood;

/// <summary>
/// Short tall clips for TikTok and the like (DI_QUICK=clips): the game as it is, at 360x640 game pixels (three times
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

    static void Clips()
    {
        hooks = Environment.GetEnvironmentVariable("DI_HOOKS") != "0";
        string tag = hooks ? "" : "_clean";
        Game.ExactView = (360, 640);
        Game.Overlay = DrawFx;
        Session.ShowReveals = false;
        captionTop = true;
        var S = ClipSession();

        // ---- 1. a boot, then a legend
        StartClip("tt_legend" + tag);
        var dock = Deck;
        PlaceAt(S, dock + new Vector2(-14, -50), 6.4f);
        Hook("cast #1");
        var walk = new Walker(S, dock + new Vector2(-6, -24), dock);
        Rec("walk", 50, _ => walk.Step());
        Input.SimDown.Clear(); S.Pl.Face = Dir.Down; Rec("look", 10);
        Hold(KeyboardKey.Space); Input.SimPressed.Add(KeyboardKey.Space); Rec("cast", 20);
        Hold(); Input.SimReleased.Add(KeyboardKey.Space); Rec("cast", 36);
        S.Fish.DebugStart(new FishItem { Fid = "old_boot", W = 0.8f, Value = 2 }, S.Fish.Bob, "coast");
        ReelLikeAPlayer(S, 40, 120);
        Rec("boot", 34);
        S.Result = null; S.Feel("dots"); Rec("dots", 34);
        int legend0 = recN;
        music.Add((0, legend0, Composer.Build("waves"), 0, 0.55f, 15, 4));
        blackout = true; caption = null; Rec("cut", 4); blackout = false;
        var l = Session.Legends[5];
        if (!S.P.Rods.Contains("leviathan")) S.P.Rods.Add("leviathan");
        S.P.Rod = "leviathan"; S.AddToHotbar("rod:leviathan", true, true);
        if (!S.P.Boats.Contains("dragonboat")) S.P.Boats.Add("dragonboat");
        S.P.Boat = "dragonboat"; S.Boat.Id = "dragonboat";
        PlaceAt(S, new Vector2(l.X - 50, l.Y + 10), 20);
        Put(S, l.X - 50, l.Y + 10, true); S.Boat.Heading = 0; S.Pl.Face = Dir.Right;
        var mute = Snd.Heard; Snd.Heard = null; Frames(20); Snd.Heard = mute;
        Flash(8); Hook("cast #47");
        int boss0 = recN;
        S.Fish.Boss = l; S.Fish.Aim = new(1, 0); S.Fish.DebugBoss(l, new Vector2(l.X + 20, l.Y));
        Rec("rise", 2);
        while (S.Fish.Rising && recN - boss0 < 200) Rec("rise", 1);
        ReelLikeAPlayer(S, 130);
        Rec("haul", 80);
        music.Add((boss0, recN, Composer.Build("boss"), 0, 0.8f, 8, 24));
        S.Result = null;
        EndClip("tt_legend" + tag);

        // ---- 2. a night on Lantern Isle, with fireworks
        StartClip("tt_fireworks" + tag);
        var gate = World.Spot("lantern", 0, 4);
        PlaceAt(S, gate + new Vector2(10, 80), 21.5f, "clear", Dir.Up);
        Hook("a night on Lantern Isle");
        walk = new Walker(S, gate + new Vector2(-8, 44), gate + new Vector2(0, 10));
        Rec("walk", 110, _ => walk.Step());
        Input.SimDown.Clear(); S.Pl.Face = Dir.Up; Rec("look", 12);
        int f0 = recN, rockets = 0;
        Rec("fireworks", 230, i =>
        {
            if (rockets < 8 && recN - f0 >= rockets * 22 + (rockets > 4 ? 30 : 0))
            {
                float side = (rockets % 3 - 1) * 60;
                S.Rockets.Add(new Rocket { X = S.Pl.X + side, Y = S.Pl.Y + 60, C = Pal.HSV(rockets * 0.19f, 0.7f, 1) });
                Snd.PlayVar("launch", 0.08f);
                if (rockets == 1) S.Feel("wow");
                if (rockets == 6) S.Feel("heart");
                rockets++;
            }
        });
        music.Add((0, recN, Composer.Build("lantern"), 0, 0.85f, 10, 30));
        EndClip("tt_fireworks" + tag);

        // ---- 3. up the mountain, and the sled down
        StartClip("tt_sled" + tag);
        var m = S.W.Peak;
        PlaceAt(S, m.Ledge(2, 0.85f), 13, "snow", Dir.Left); S.Climbing = 4;
        Hook("climb all the way up...");
        Rec("climb", 75, i => Hold(i < 64 ? new[] { KeyboardKey.A } : Array.Empty<KeyboardKey>()));
        Hold();
        var sled = S.W.Props.First(q => q.Kind == "sled");
        PlaceAt(S, new Vector2(sled.X - 2, sled.Y + 10), 13, "snow", Dir.Up); S.Climbing = m.Legs - 1;
        Flash(5); Hook("...then take the sled");
        Rec("summit", 24);
        Input.SimPressed.Add(KeyboardKey.E);
        Rec("sled", 75);
        S.Toasts.Clear();
        Hook("wheee"); S.Feel("laugh"); Rec("bottom", 45);
        music.Add((0, recN, CoralWithDrums(64), 0, 0.85f, 0, 20));
        EndClip("tt_sled" + tag);

        // ---- 4. a cosy morning: a cast, something shiny, and off to sea
        StartClip("tt_cozy" + tag);
        PlaceAt(S, dock + new Vector2(-14, -50), 7.2f);
        Hook("a slow morning");
        walk = new Walker(S, dock + new Vector2(-6, -24), dock);
        Rec("walk", 50, _ => walk.Step());
        Input.SimDown.Clear(); S.Pl.Face = Dir.Down; Rec("look", 10);
        Hold(KeyboardKey.Space); Input.SimPressed.Add(KeyboardKey.Space); Rec("cast", 20);
        Hold(); Input.SimReleased.Add(KeyboardKey.Space); Rec("cast", 40);
        S.Fish.DebugStart(new FishItem { Fid = "moonlit_koi", W = 6.42f, Value = 140, Mut = "Shiny" }, S.Fish.Bob, "coast");
        ReelLikeAPlayer(S, 90, 200);
        Hook("ooh, shiny");
        Rec("koi", 70);
        S.Result = null; S.Feel("heart"); Rec("heart", 30);
        var boat = Items.Boats.First(b => b.Id == "sailboat");
        if (!S.P.Boats.Contains(boat.Id)) S.P.Boats.Add(boat.Id);
        var sea = World.Spot("coral", -36, 18);
        PlaceAt(S, sea, 8);
        S.P.Boat = boat.Id; S.Boat.Id = boat.Id; S.P.InBoat = true; S.Boat.Occupied = true;
        S.Boat.X = sea.X; S.Boat.Y = sea.Y; S.Boat.Heading = -0.5f; S.Boat.Vx = boat.Speed * 0.6f; S.Boat.Vy = -boat.Speed * 0.3f; S.Boat.Wake.Clear();
        S.CamX = S.Boat.X - Game.VW / 2; S.CamY = S.Boat.Y - Game.VH / 2;
        Flash(5); Hook("then off to sea");
        Rec("sail", 120, i => Hold(i < 40 ? new[] { KeyboardKey.D, KeyboardKey.W } : i < 80 ? new[] { KeyboardKey.D } : new[] { KeyboardKey.D, KeyboardKey.S }));
        Hold(); S.P.InBoat = false; S.Boat.Occupied = false;
        music.Add((0, recN, Composer.Build("village"), 0, 0.85f, 15, 30));
        EndClip("tt_cozy" + tag);

        // ---- 5. a whistle-stop tour, one island per bar
        StartClip("tt_islands" + tag);
        var tour = new (string isle, float x, float y, float clock, string weather, string name)[]
        {
            ("willow", 0.5f, 0.45f, 10, "clear", "Willowmere"), ("coral", 0.5f, 0.5f, 17.5f, "clear", "Coral Cay"), ("frost", 0.5f, 0.7f, 13, "snow", "Frostpine"),
            ("marsh", 0.5f, 0.5f, 8, "rain", "Mossy Marsh"), ("lantern", 0.5f, 0.5f, 21, "clear", "Lantern Isle"), ("starfall", 0, 14, 23, "starfall", "Starfall Atoll"),
        };
        int t0 = recN;
        for (int k = 0; k < tour.Length; k++)
        {
            var (isle, x, y, clock, weather, name) = tour[k];
            var at = World.Spot(isle, x, y);
            PlaceAt(S, at, clock, weather, Dir.Right);
            if (k > 0) Flash(4);
            Hook(name);
            walk = new Walker(S, at + new Vector2(30, k % 2 == 0 ? -12 : 12), at + new Vector2(70, 0));
            int until = t0 + (int)MathF.Round((k + 1) * 4 * Beat104);
            Rec("isle", until - recN, _ => { if (!walk.Done) walk.Step(); else Input.SimDown.Clear(); });
            Input.SimDown.Clear();
        }
        music.Add((t0, recN, CoralWithDrums(tour.Length * 4 + 4), 0, 0.9f, 0, 14));
        EndClip("tt_islands" + tag);

        Game.Overlay = null; Game.ExactView = null; captionTop = false;
        Console.WriteLine("CLIPS OK");
    }
}

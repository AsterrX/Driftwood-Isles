using System.Numerics;
using Raylib_cs;

namespace Driftwood;

/// <summary>
/// Records the promo videos frame by frame (DI_QUICK=promo): the main menu on its own, and a short trailer.
/// Frames go to [shots]/menu and [shots]/trailer at 480x270, 30 per second; tools/make_promo.sh turns them into MP4s.
/// </summary>
public static partial class Tester
{
    static string recDir; static int recN;
    static readonly List<string> sceneLog = new();
    static string caption; static int captionAt; static bool captionTop;
    /// <summary>Game steps per recorded frame: 2 is real time at 30 fps, more is fast-forward.</summary>
    static int recSteps = 2;
    /// <summary>Called before every game step while recording (for steering at fast-forward).</summary>
    static Action everyStep;
    /// <summary>Game time per step: 1/60 is normal, less is slow motion, 0 holds the frame still (time keeps running for the edits).</summary>
    static float recDt = 1 / 60f;

    static void RecTo(string folder) { recDir = Path.Combine(dir, folder); Directory.CreateDirectory(recDir); recN = 0; sceneLog.Clear(); }

    /// <summary>Records n video frames (two game steps each), calling each(i) before every frame.</summary>
    static void Rec(string scene, int n, Action<int> each = null)
    {
        sceneLog.Add($"{scene} {recN} {n}");
        for (int i = 0; i < n; i++)
        {
            each?.Invoke(i);
            for (int s = 0; s < recSteps; s++) { everyStep?.Invoke(); Game.Step(recDt); }
            CamTick();
            var img = Raylib.LoadImageFromTexture(Render.Final.Texture);
            Raylib.ImageFlipVertical(ref img);
            Raylib.ExportImage(img, Path.Combine(recDir, $"f{recN++:00000}.png"));
            Raylib.UnloadImage(img);
        }
        File.WriteAllLines(Path.Combine(recDir, "scenes.txt"), sceneLog);
    }

    /// <summary>The title theme as a 16-bit WAV, as long as the video, fading out over its last two seconds.</summary>
    static void MusicFor(string folder, int frames)
    {
        var song = Composer.Build("title");
        int n = (int)(frames / 30f * Synth.SR), fade = 2 * Synth.SR;
        using var w = new BinaryWriter(File.Create(Path.Combine(dir, folder, "music.wav")));
        w.Write("RIFF"u8.ToArray()); w.Write(36 + n * 2); w.Write("WAVEfmt "u8.ToArray()); w.Write(16); w.Write((short)1); w.Write((short)1);
        w.Write(Synth.SR); w.Write(Synth.SR * 2); w.Write((short)2); w.Write((short)16); w.Write("data"u8.ToArray()); w.Write(n * 2);
        for (int i = 0; i < n; i++)
        {
            float v = song[i % song.Length] * Math.Min(1, (n - i) / (float)fade) * Math.Min(1, i / (0.3f * Synth.SR));
            w.Write((short)(Math.Clamp(v, -1, 1) * 30000));
        }
    }

    static void Caption(string text) { caption = text; captionAt = recN; }

    static void DrawCaption()
    {
        if (caption == null) return;
        float k = Math.Clamp((recN - captionAt) / 8f, 0, 1);
        int w = Text.Width(caption) * 2 + 28, h = 28, y = captionTop ? 6 : Game.VH - 44 + (int)((1 - k) * 8);
        var r = new Rectangle(Game.VW / 2 - w / 2, y, w, h);
        Raylib.DrawRectangleRec(r.Inflate(1), Pal.A(Pal.Outline, (int)(220 * k)));
        Raylib.DrawRectangleRec(r, Pal.A(Pal.Hex("1c2a44"), (int)(215 * k)));
        Raylib.DrawRectangle((int)r.X + 6, (int)r.Bottom() - 4, (int)r.Width - 12, 1, Pal.A(Pal.Hex("f2c063"), (int)(255 * k)));
        Text.DrawOutlined(caption, Game.VW / 2, y + 6, Pal.A(Pal.White, (int)(255 * k)), Pal.A(Pal.Outline, (int)(255 * k)), 2, Align.Center);
    }

    static void Promo()
    {
        Game.ForcedSize = (480, 270);
        Game.Overlay = DrawCaption;
        Session.ShowReveals = false;

        // ---- 1. the main menu, on its own
        RecTo("menu");
        Game.Screen = new TitleScreen(); Frames(30);
        Rec("title", 360);
        MusicFor("menu", recN);

        // ---- 2. the trailer
        RecTo("trailer");
        Game.Screen = new TitleScreen(); Frames(30);
        Rec("title", 135);

        var p = new Profile { Name = "Marina", Coins = 25000, Level = 18 };
        p.Look = new Look { Hat = "bucket", HatColor = "e06050", Hair = "long", HairColor = "c98a3a", Skin = "eab48a", Shirt = "5a7ac0", Pants = "3a3a4a" };
        p.Flags.Add("intro");
        Game.StartSession(p, 3);
        var S = ((PlayScreen)Game.Screen).S;
        S.Menu = null; Hud.Clean = true;
        foreach (var r in World.RegionIds) if (r != "") S.P.Visited.Add(r);
        S.P.SetFlag("open_trench");
        void Place(Vector2 at, float clock, string weather = "clear")
        {
            S.Fish.Cancel(); S.Result = null; S.Menu = null; S.P.InBoat = false; S.Boat.Occupied = false; S.Climbing = -1;
            S.Pl.X = at.X; S.Pl.Y = at.Y; S.Pl.Face = Dir.Down;
            S.P.Clock = clock; S.P.Weather = weather; S.P.WeatherLeft = 99;
            S.CamX = S.Pl.X - Game.VW / 2; S.CamY = S.Pl.Y - Game.VH / 2;
            Frames(40); S.Toasts.Clear(); S.CamX = S.Pl.X - Game.VW / 2; S.CamY = S.Pl.Y - Game.VH / 2;
        }
        void Hold(params KeyboardKey[] keys) { Input.SimDown.Clear(); foreach (var k in keys) Input.SimDown.Add(k); }

        // a stroll through the village
        Place(World.Spot("willow", -6, 6.6f), 9.5f);
        Caption("Explore cosy islands");
        Hold(KeyboardKey.D); Rec("walk", 90); Hold();

        // cast, reel, land something special
        Place(Deck, 16.5f); S.Pl.Face = Dir.Down; Frames(20);
        Caption("Catch rare fish");
        Hold(KeyboardKey.Space); Input.SimPressed.Add(KeyboardKey.Space); Rec("cast", 22);
        Hold(); Input.SimReleased.Add(KeyboardKey.Space); Rec("cast", 26);
        S.Fish.DebugStart(new FishItem { Fid = "sailfin_tuna", W = 40, Value = 150 }, new Vector2(S.Pl.X + 4, S.Pl.Y + 70), "ocean");
        Rec("reel", 45);
        S.Fish.Cancel();
        S.OnCatch(new CatchResult { Item = new FishItem { Fid = "moonlit_koi", W = 6.42f, Value = 140, Mut = "Shiny" }, Zone = "pond" });
        Rec("catch", 75); S.Result = null; S.Toasts.Clear();

        // out on the open sea
        var boat = Items.Boats[^1];
        if (!S.P.Boats.Contains(boat.Id)) S.P.Boats.Add(boat.Id);
        var sea = World.Spot("coral", -36, 18);
        Place(sea, 11);
        S.P.Boat = boat.Id; S.Boat.Id = boat.Id; S.P.InBoat = true; S.Boat.Occupied = true;
        S.Boat.X = sea.X; S.Boat.Y = sea.Y; S.Boat.Heading = 0; S.Boat.Vx = boat.Speed * 0.6f; S.Boat.Vy = 0; S.Boat.Wake.Clear();
        S.CamX = S.Boat.X - Game.VW / 2; S.CamY = S.Boat.Y - Game.VH / 2;
        Caption("Sail the open sea");
        Hold(KeyboardKey.D); Rec("sail", 105); Hold();
        S.P.InBoat = false; S.Boat.Occupied = false;

        // the casino
        var vera = S.W.Npcs.First(q => q.Key == "vera");
        Place(new Vector2(vera.X - 50, vera.Y + 46), 19.5f);
        Caption("Try your luck at the Shell Casino");
        Hold(KeyboardKey.W); Rec("casino_walk", 40); Hold();
        var cm = new CasinoMenu(S); S.Menu = cm; cm.TestSit("roulette"); captionTop = true;
        Rec("roulette", 30, i => { if (i == 4) cm.TestBet("red", 500); if (i == 10) cm.TestBet("n17", 100); if (i == 16) cm.TestBet("d2", 200); if (i == 22) cm.TestBet("n23", 100); });
        cm.TestSpin(17);
        Rec("spin", 125);
        S.Menu = null; S.Toasts.Clear(); captionTop = false;

        // up the mountain, and the sled back down
        var m = S.W.Peak;
        var ledge = m.Ledge(2, 0.85f);
        Place(ledge, 13, "snow"); S.Climbing = 4;
        Caption("Climb the frozen peak");
        Hold(KeyboardKey.A); Rec("climb", 60); Hold();
        var sled = S.W.Props.First(q => q.Kind == "sled");
        Place(new Vector2(sled.X - 2, sled.Y + 10), 13, "snow"); S.Pl.Face = Dir.Up; S.Climbing = m.Legs - 1; Frames(3);
        Caption("...and sled back down");
        Rec("summit", 25);
        Input.SimPressed.Add(KeyboardKey.E); Rec("sled", 50); S.Toasts.Clear();

        // a starry night
        S.P.SetFlag("lighthouse_lit"); S.ApplyWorldFlags();
        Place(World.Spot("starfall", 0, 14), 23, "starfall");
        Caption("Chase legends under the stars");
        Rec("night", 90);

        // and back to the title
        caption = null; Hud.Clean = false;
        Game.Screen = new TitleScreen(); Frames(30);
        Caption("Free on Windows and Mac");
        Rec("end", 135);
        caption = null; Game.Overlay = null;
        MusicFor("trailer", recN);
        Console.WriteLine($"PROMO OK: {recN} trailer frames");
    }
}

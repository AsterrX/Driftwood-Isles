using System.Numerics;
using Raylib_cs;

namespace Driftwood;

public static partial class Game
{
    public const int VW = 480, VH = 270;
    public static SettingsData Settings;
    public static World W;
    public static IScreen Screen;
    public static bool Running = true;
    static float scale = 3;
    static Vector2 offset;

    public static void Main(string[] args)
    {
        // installed copies have no console, so leave a note behind if something goes wrong
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
        {
            try { File.WriteAllText(Path.Combine(Paths.Data, "crash.txt"), $"{DateTime.Now}\n{Environment.OSVersion}\n{e.ExceptionObject}"); } catch { }
        };
        Paths.Ensure();
        Settings = SettingsData.Load();
        string shotsDir = null;
        for (int i = 0; i < args.Length; i++) if (args[i] == "--shots" && i + 1 < args.Length) shotsDir = args[i + 1];
        var flags = ConfigFlags.ResizableWindow | ConfigFlags.VSyncHint;
        if (shotsDir != null) flags |= ConfigFlags.HiddenWindow;
        Raylib.SetConfigFlags(flags);
        Raylib.SetTraceLogLevel(TraceLogLevel.Warning);
        Raylib.InitWindow(VW * 3, VH * 3, "Driftwood Isles");
        Raylib.SetWindowMinSize(VW, VH);
        FitWindow();
        Raylib.SetExitKey(KeyboardKey.Null);
        Raylib.SetTargetFPS(60);
        Text.Load();
        Render.Final = Raylib.LoadRenderTexture(VW, VH);
        Loading("Painting pixels...");
        Art.Build();
        SetIcon();
        Loading("Building the islands...");
        W = new World();
        W.Bake();
        Snd.Init(Settings, Loading);
        Render.Init();
        if (Settings.Fullscreen) ApplyFullscreen();
        if (shotsDir != null) { Tester.Run(shotsDir); Raylib.CloseWindow(); return; }
        for (int i = 0; i < args.Length; i++)
            if (args[i] == "--export-icon" && i + 1 < args.Length) { AppIcon().Scaled(16).SavePng(args[i + 1]); Raylib.CloseWindow(); return; }
        Screen = new TitleScreen();
        while (Running && !Raylib.WindowShouldClose())
        {
            float dt = Math.Min(0.05f, Raylib.GetFrameTime());
            Step(dt);
        }
        if (Screen is PlayScreen ps) ps.S.Save();
        Settings.Save();
        Raylib.CloseAudioDevice();
        Raylib.CloseWindow();
    }

    /// <summary>Small laptop screens can't fit the 3x window: use 2x there so nothing ends up off screen.</summary>
    static void FitWindow()
    {
        int m = Raylib.GetCurrentMonitor();
        int mw = Raylib.GetMonitorWidth(m), mh = Raylib.GetMonitorHeight(m);
        if (mw <= 0 || mh <= 0 || (mw >= VW * 3 && mh >= VH * 3 + 80)) return;
        Raylib.SetWindowSize(VW * 2, VH * 2);
        Raylib.SetWindowPosition((mw - VW * 2) / 2, Math.Max(30, (mh - VH * 2) / 2));
    }

    public static void Step(float dt)
    {
        int sw = Raylib.GetScreenWidth(), sh = Raylib.GetScreenHeight();
        scale = Math.Max(1, Math.Min(sw / VW, sh / VH));
        if (sw / (float)VW < 1 || sh / (float)VH < 1) scale = Math.Min(sw / (float)VW, sh / (float)VH);
        offset = new Vector2((sw - VW * scale) / 2, (sh - VH * scale) / 2);
        Input.Update(scale, offset);
        if (Raylib.IsKeyPressed(KeyboardKey.F11)) { Settings.Fullscreen = !Settings.Fullscreen; ApplyFullscreen(); }
        Snd.Update(dt);
        Ui.BeginFrame();
        Screen.Frame(dt);
        Ui.EndFrame();
        Input.EndFrame();
        if (Settings.ShowFps) Text.DrawOutlined($"{Raylib.GetFPS()} FPS", VW - 4, VH - 44, Pal.White, Pal.Outline, 1, Align.Right);
        Raylib.EndTextureMode();
        Raylib.BeginDrawing();
        Raylib.ClearBackground(new Color(14, 10, 22, 255));
        Raylib.DrawTexturePro(Render.Final.Texture, new Rectangle(0, 0, VW, -VH), new Rectangle(offset.X, offset.Y, VW * scale, VH * scale), Vector2.Zero, 0, Color.White);
        Raylib.EndDrawing();
    }

    public static void StartSession(Profile p, int slot)
    {
        var s = new Session(p, slot, W);
        Screen = new PlayScreen(s);
    }

    public static void ApplyFullscreen()
    {
        bool isFs = Raylib.IsWindowState(ConfigFlags.BorderlessWindowMode);
        if (Settings.Fullscreen != isFs) Raylib.ToggleBorderlessWindowed();
    }

    /// <summary>64x64 pixel-art app icon: a koi leaping over a moonlit sea.</summary>
    public static Canvas AppIcon()
    {
        var c = new Canvas(64, 64);
        for (int y = 0; y < 64; y++)
            for (int x = 0; x < 64; x++)
            {
                bool corner = (x < 6 && y < 6 && (6 - x) * (6 - x) + (6 - y) * (6 - y) > 36) || (x > 57 && y < 6 && (x - 57) * (x - 57) + (6 - y) * (6 - y) > 36)
                    || (x < 6 && y > 57 && (6 - x) * (6 - x) + (y - 57) * (y - 57) > 36) || (x > 57 && y > 57 && (x - 57) * (x - 57) + (y - 57) * (y - 57) > 36);
                if (corner) continue;
                float t = y / 63f;
                var sky = Pal.Mix(Pal.Hex("2a2a5a"), Pal.Hex("5a5aa0"), t * 1.4f);
                c.Set(x, y, y < 40 ? sky : Pal.Mix(Pal.Hex("3a7ab8"), Pal.Hex("1f477c"), (y - 40) / 24f));
            }
        c.Circle(48, 14, 7, Pal.Hex("fff4c8"));
        for (int y = 4; y < 20; y++)
            for (int x = 42; x < 60; x++)
                if ((x + 0.5f - 51) * (x + 0.5f - 51) + (y + 0.5f - 12) * (y + 0.5f - 12) <= 36)
                    c.Set(x, y, Pal.Mix(Pal.Hex("2a2a5a"), Pal.Hex("5a5aa0"), y / 63f * 1.4f));
        foreach (var (x, y) in new[] { (10, 8), (20, 14), (30, 6), (8, 24), (38, 22), (58, 30) }) c.Set(x, y, Pal.Hex("fff4b0"));
        for (int x = 2; x < 62; x += 5) c.Rect(x + (x / 5 % 2) * 2, 44 + (x / 5 % 3), 3, 1, Pal.Hex("a0d8f0"));
        c.Rect(0, 40, 64, 1, Pal.Hex("c8f0ff"));
        var fish = FishArt.Base(FishData.ById["moonlit_koi"]).Scaled(2);
        c.Blit(fish, 8, 20);
        for (int i = 0; i < 6; i++) { c.Set(12 - i, 50 - i * 2, Pal.Hex("e8f8ff")); c.Set(52 + i, 50 - i * 2, Pal.Hex("e8f8ff")); }
        var frame = c.Outlined(Pal.Outline);
        return frame;
    }

    static unsafe void SetIcon()
    {
        var c = FishArt.Base(FishData.ById["moonlit_koi"]).Scaled(4);
        var big = new Canvas(96, 96);
        big.Circle(48, 48, 46, Pal.Hex("3a8ab8"));
        big.Circle(48, 48, 40, Pal.Hex("5fb3d6"));
        big.Blit(c, 0, 16);
        var img = Raylib.GenImageColor(96, 96, Pal.Clear);
        var d = (Color*)img.Data;
        for (int i = 0; i < big.P.Length; i++) d[i] = big.P[i];
        if (!OperatingSystem.IsMacOS()) Raylib.SetWindowIcon(img);
        Raylib.UnloadImage(img);
        try { big.Scaled(2).SavePng(Path.Combine(Paths.Cache, "icon.png")); } catch { }
    }

    public static void Loading(string msg)
    {
        Raylib.BeginTextureMode(Render.Final);
        Raylib.ClearBackground(Pal.Hex("2b3a5a"));
        Text.DrawOutlined("DRIFTWOOD ISLES", VW / 2, VH / 2 - 30, Pal.Hex("ffecb4"), Pal.Outline, 3, Align.Center);
        Text.Draw(msg, VW / 2, VH / 2 + 8, Pal.Hex("b4c8e6"), 1, Align.Center);
        Text.Draw("(the first launch composes the music - just a moment)", VW / 2, VH / 2 + 22, Pal.Hex("7890b0"), 1, Align.Center);
        Raylib.EndTextureMode();
        Raylib.BeginDrawing();
        Raylib.ClearBackground(Color.Black);
        int sw = Raylib.GetScreenWidth(), sh = Raylib.GetScreenHeight();
        float sc = Math.Max(1, Math.Min(sw / VW, sh / VH));
        Raylib.DrawTexturePro(Render.Final.Texture, new Rectangle(0, 0, VW, -VH), new Rectangle((sw - VW * sc) / 2, (sh - VH * sc) / 2, VW * sc, VH * sc), Vector2.Zero, 0, Color.White);
        Raylib.EndDrawing();
    }
}

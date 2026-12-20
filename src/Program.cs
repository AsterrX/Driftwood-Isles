using System.Numerics;
using Raylib_cs;

namespace Driftwood;

public static partial class Game
{
    /// <summary>The smallest view every menu fits in. The real view (VW x VH) grows with the window.</summary>
    public const int MinVW = 480, MinVH = 270;
    public static int VW = MinVW, VH = MinVH;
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
        var flags = ConfigFlags.ResizableWindow;
        if (Settings.VSync) flags |= ConfigFlags.VSyncHint;
        if (shotsDir != null) flags |= ConfigFlags.HiddenWindow;
        Raylib.SetConfigFlags(flags);
        Raylib.SetTraceLogLevel(TraceLogLevel.Warning);
        Raylib.InitWindow(MinVW * 3, MinVH * 3, "Driftwood Isles");
        Raylib.SetWindowMinSize(MinVW, MinVH);
        if (shotsDir == null) { ApplyWindowSize(); ApplyFrameRate(); }
        Raylib.SetExitKey(KeyboardKey.Null);
        Text.Load();
        FitView();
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
        Account.Load();
        Profile.SealOld();
        Cloud.Pull();
        Updater.Check();
        if (!Account.SignedIn && !Settings.AskedAccount) { Settings.AskedAccount = true; Settings.Save(); Screen = new AccountScreen(welcome: true); }
        else Screen = new TitleScreen();
        while (Running && !Raylib.WindowShouldClose())
        {
            float dt = Math.Min(0.1f, Raylib.GetFrameTime());
            Step(dt);
        }
        if (Screen is PlayScreen ps) { ps.S.LeaveRoom(wait: true); ps.S.Save(); Cloud.Saved(ps.S.Slot, true); }
        // what was saved last goes online before the window closes; if it can't, it goes next time
        if (Account.SignedIn) { Account.Finish(2500); if (Screen is PlayScreen last) { Cloud.Saved(last.S.Slot, true); Account.Finish(2500); } }
        RememberWindowSize();
        Settings.Save();
        Raylib.CloseAudioDevice();
        Raylib.CloseWindow();
    }

    // ------------------------------------------------------------------ display
    public static readonly (int w, int h)[] WindowSizes =
    {
        (640, 360), (960, 540), (1280, 720), (1366, 768), (1440, 810), (1600, 900), (1920, 1080), (2560, 1440), (2560, 1080), (3440, 1440), (3840, 2160),
    };

    static (int w, int h) Monitor()
    {
        int m = Raylib.GetCurrentMonitor();
        int mw = Raylib.GetMonitorWidth(m), mh = Raylib.GetMonitorHeight(m);
        return mw > 0 && mh > 0 ? (mw, mh) : (1440, 900);
    }

    /// <summary>Window sizes this screen has room for.</summary>
    public static List<(int w, int h)> FittingSizes()
    {
        var (mw, mh) = Monitor();
        return WindowSizes.Where(s => s.w <= mw && s.h <= mh).ToList();
    }

    /// <summary>Uses the window size picked in the settings, or the biggest comfortable one when it's on Auto.</summary>
    public static void ApplyWindowSize()
    {
        if (fsOn) return;
        var (mw, mh) = Monitor();
        int w = Settings.WinW, h = Settings.WinH;
        if (w < MinVW || h < MinVH || w > mw || h > mh)
        {
            int k = Math.Max(1, Math.Min((int)(mw * 0.95f) / MinVW, (mh - 90) / MinVH));
            (w, h) = (MinVW * k, MinVH * k);
        }
        Raylib.SetWindowSize(w, h);
        Raylib.SetWindowPosition((mw - w) / 2, Math.Max(30, (mh - h) / 2));
    }

    static void RememberWindowSize()
    {
        if (Settings.Fullscreen || Settings.WinW == 0) return;
        Settings.WinW = Raylib.GetScreenWidth(); Settings.WinH = Raylib.GetScreenHeight();
    }

    public static int RefreshRate => Math.Max(30, Raylib.GetMonitorRefreshRate(Raylib.GetCurrentMonitor()));

    /// <summary>Frames drawn per second. The game itself always runs at Session.Tick, so this only changes how smooth it looks.</summary>
    public static void ApplyFrameRate()
    {
        if (Settings.VSync) Raylib.SetWindowState(ConfigFlags.VSyncHint); else Raylib.ClearWindowState(ConfigFlags.VSyncHint);
        int cap = Settings.FpsCap;
        if (cap == 0) cap = RefreshRate;
        // with vsync the display sets the pace; the limiter only steps in when asked for less (or if vsync doesn't work)
        if (Settings.VSync && (cap < 0 || cap >= RefreshRate)) cap = RefreshRate + 8;
        Raylib.SetTargetFPS(cap < 0 ? 0 : cap);
    }

    /// <summary>
    /// Picks how many virtual pixels fit in the window. Pixels are always a whole number of screen pixels,
    /// so art stays crisp, and the view widens to fill any shape of screen without black bars.
    /// </summary>
    static void FitView()
    {
        int sw = Math.Max(1, Raylib.GetScreenWidth()), sh = Math.Max(1, Raylib.GetScreenHeight());
        SetView(sw, sh);
    }

    public static void SetView(int sw, int sh)
    {
        int vw, vh;
        if (sw < MinVW || sh < MinVH)
        {
            scale = Math.Min(sw / (float)MinVW, sh / (float)MinVH);
            vw = (int)MathF.Ceiling(sw / scale); vh = (int)MathF.Ceiling(sh / scale);
        }
        else
        {
            int k = Math.Min(sw / MinVW, sh / MinVH);
            int widest = Math.Max(1, (sw + 899) / 900);
            k = Math.Max(Math.Min(k, widest), k - Settings.ViewZoom);
            scale = k;
            vw = (sw + k - 1) / k; vh = (sh + k - 1) / k;
        }
        offset = Vector2.Zero;
        if (vw == VW && vh == VH && Render.Final.Id != 0) return;
        VW = vw; VH = vh;
        Render.Resize();
    }

    static void Present()
    {
        Raylib.BeginDrawing();
        Raylib.ClearBackground(new Color(14, 10, 22, 255));
        Raylib.DrawTexturePro(Render.Final.Texture, new Rectangle(0, 0, VW, -VH), new Rectangle(offset.X, offset.Y, VW * scale, VH * scale), Vector2.Zero, 0, Color.White);
        Raylib.EndDrawing();
    }

    /// <summary>The automated tester draws at a fixed size, whatever the window is.</summary>
    public static (int w, int h)? ForcedSize;
    /// <summary>The tester's exact view in game pixels, even below the usual minimum (the tall TikTok clips).</summary>
    public static (int w, int h)? ExactView;
    /// <summary>Drawn over everything each frame (the promo recorder's captions).</summary>
    public static Action Overlay;

    public static void Step(float dt)
    {
        if (ExactView is (int ew, int eh)) { if (VW != ew || VH != eh || Render.Final.Id == 0) { VW = ew; VH = eh; scale = 1; offset = Vector2.Zero; Render.Resize(); } }
        else if (ForcedSize is (int fw, int fh)) SetView(fw, fh); else FitView();
        Input.Update(scale, offset);
        if (Raylib.IsKeyPressed(KeyboardKey.F11)) { Settings.Fullscreen = !Settings.Fullscreen; ApplyFullscreen(); }
        FollowFullscreen();
        Snd.Update(dt);
        Account.Update();
        Ui.BeginFrame();
        Screen.Frame(dt);
        Ui.EndFrame();
        Input.EndFrame();
        if (Settings.ShowFps) Text.DrawOutlined($"{Raylib.GetFPS()} FPS", VW - 4, VH - 12, Pal.White, Pal.Outline, 1, Align.Right);
        Overlay?.Invoke();
        Raylib.EndTextureMode();
        Present();
    }

    public static void StartSession(Profile p, int slot)
    {
        var s = new Session(p, slot, W);
        Play(s);
    }

    public static void Play(Session s)
    {
        Cloud.Playing(s.Slot);
        Screen = new PlayScreen(s);
    }

    static bool fsOn;
    static double fsAsked = -10;

    /// <summary>
    /// Fullscreen that never touches the screen's own resolution. (raylib's ToggleBorderlessWindowed hands the
    /// window to the monitor, and on a Mac that switches the whole display to another mode.)
    /// Mac: the system's own fullscreen, like the green button. Windows and Linux: a borderless window as big as the screen.
    /// </summary>
    public static void ApplyFullscreen()
    {
        if (Settings.Fullscreen == fsOn) return;
        fsOn = Settings.Fullscreen; fsAsked = Raylib.GetTime();
        if (OperatingSystem.IsMacOS()) { MacWindow.ToggleFullscreen(); return; }
        if (fsOn)
        {
            int m = Raylib.GetCurrentMonitor(); var at = Raylib.GetMonitorPosition(m);
            Raylib.SetWindowState(ConfigFlags.UndecoratedWindow);
            Raylib.SetWindowPosition((int)at.X, (int)at.Y);
            Raylib.SetWindowSize(Raylib.GetMonitorWidth(m), Raylib.GetMonitorHeight(m));
        }
        else { Raylib.ClearWindowState(ConfigFlags.UndecoratedWindow); ApplyWindowSize(); }
    }

    /// <summary>On a Mac you can also leave fullscreen with the green button or Ctrl+Cmd+F: keep the setting in step.</summary>
    static void FollowFullscreen()
    {
        if (!OperatingSystem.IsMacOS() || Raylib.GetTime() - fsAsked < 2) return;
        bool real = MacWindow.IsFullscreen();
        if (real != fsOn) { fsOn = Settings.Fullscreen = real; if (!real) ApplyWindowSize(); }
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
        Present();
    }
}

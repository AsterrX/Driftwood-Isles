using System.Numerics;
using System.Text.Json;
using Raylib_cs;

namespace Driftwood;

public static class Paths
{
    public static string Assets = Path.Combine(AppContext.BaseDirectory, "assets");
    public static string Data = DefaultData();

    /// <summary>macOS: ~/Library/Application Support, Windows: %APPDATA%, Linux: ~/.config</summary>
    static string DefaultData()
    {
        if (OperatingSystem.IsMacOS())
            return Path.Combine(Environment.GetEnvironmentVariable("HOME") ?? ".", "Library", "Application Support", "DriftwoodIsles");
        string root = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData, Environment.SpecialFolderOption.Create);
        return Path.Combine(string.IsNullOrEmpty(root) ? "." : root, "DriftwoodIsles");
    }

    public static string GuestSaves => Path.Combine(Data, "saves");
    public static string Saves => Account.SignedIn ? Path.Combine(GuestSaves, "@" + Account.Name.ToLowerInvariant()) : GuestSaves;
    public static string Cache => Path.Combine(Data, "cache");

    public static void Ensure()
    {
        if (!Directory.Exists(Assets))
        {
            // inside a Mac app bundle they're in Contents/Resources; with "dotnet run" they're in the source tree
            foreach (var alt in new[] { Path.Combine(AppContext.BaseDirectory, "..", "Resources", "assets"), Path.Combine(Directory.GetCurrentDirectory(), "assets") })
                if (Directory.Exists(alt)) { Assets = alt; break; }
        }
        Directory.CreateDirectory(Data);
        Directory.CreateDirectory(Saves);
        Directory.CreateDirectory(Cache);
    }
}

public class SettingsData
{
    public float Master { get; set; } = 0.8f;
    public float Music { get; set; } = 0.55f;
    public float Sfx { get; set; } = 0.75f;
    public float Ambience { get; set; } = 0.5f;
    public float UiVol { get; set; } = 0.6f;
    public bool Fancy { get; set; } = true;          // shaders at all
    public bool WaterFull { get; set; } = true;
    public bool Shadows { get; set; } = true;
    public bool Reflections { get; set; } = true;
    public bool Bloom { get; set; } = true;
    public bool SkyFx { get; set; } = true;          // cloud shadows, sunbeams, heat haze
    public bool Grade { get; set; } = true;
    public int Particles { get; set; } = 1;          // 0 few, 1 normal, 2 lots
    public float Brightness { get; set; } = 1f;

    public static readonly string[] Presets = { "Low", "Medium", "High", "Ultra" };
    (bool, bool, bool, bool, bool, bool, bool, int) Looks() => (Fancy, WaterFull, Shadows, Reflections, Bloom, SkyFx, Grade, Particles);
    static (bool, bool, bool, bool, bool, bool, bool, int) PresetLooks(int p) => p switch
    {
        0 => (false, false, false, false, false, false, false, 0), 1 => (true, false, true, false, false, false, true, 1),
        2 => (true, true, true, true, true, true, true, 1), _ => (true, true, true, true, true, true, true, 2),
    };
    /// <summary>Which preset the switches add up to, or -1 for a mix of your own.</summary>
    [System.Text.Json.Serialization.JsonIgnore] public int Preset => Enumerable.Range(0, 4).Where(p => PresetLooks(p).Equals(Looks()) || p == 0 && !Fancy).DefaultIfEmpty(-1).First();
    public void UsePreset(int p) => (Fancy, WaterFull, Shadows, Reflections, Bloom, SkyFx, Grade, Particles) = PresetLooks(p);
    public bool Fullscreen { get; set; } = false;
    public bool ScreenShake { get; set; } = true;
    public bool ShowFps { get; set; } = false;
    public int WinW { get; set; } = 0;        // window size, 0 = automatic
    public int WinH { get; set; } = 0;
    public int ViewZoom { get; set; } = 0;    // 0 close, 1 far, 2 very far
    public bool VSync { get; set; } = true;
    public int FpsCap { get; set; } = 0;      // 0 = same as the display, -1 = no limit
    public int LastSlot { get; set; } = -1;
    public bool HadAccount { get; set; }          // someone signed in here before
    public bool AskedAccount { get; set; }        // the welcome window was shown
    public string SeenNotes { get; set; } = "";   // the last version whose patch notes were shown
    public string SkipUpdate { get; set; } = "";  // a version the player said "not this one" to
    // quick-open keybinds (0 = none); defaults: § bag (I on Windows, which has no § key), B bestiary, comma map, J quests
    public int KeyBag { get; set; } = OperatingSystem.IsMacOS() ? Input.SectionKey : (int)KeyboardKey.I;
    public int KeyBestiary { get; set; } = (int)KeyboardKey.B;
    public int KeyMap { get; set; } = (int)KeyboardKey.Comma;
    public int KeyQuests { get; set; } = (int)KeyboardKey.J;

    static string File_ => Path.Combine(Paths.Data, "settings.json");

    public static SettingsData Load()
    {
        try
        {
            if (File.Exists(File_)) return JsonSerializer.Deserialize<SettingsData>(File.ReadAllText(File_)) ?? new();
        }
        catch { }
        return new SettingsData();
    }

    public void Save()
    {
        try { File.WriteAllText(File_, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true })); }
        catch { }
    }
}

/// <summary>Keyboard / mouse state in virtual (pixel) coordinates.</summary>
public static class Input
{
    public static Vector2 Mouse;
    public static bool Click, RClick, MouseDown, MouseReleased;
    public static float Wheel;
    public static string Typed = "";
    public static bool ClickConsumed;
    // simulated input (used by the automated tester)
    public static readonly HashSet<KeyboardKey> SimDown = new(), SimPressed = new(), SimReleased = new();
    /// <summary>Letters a test types: they arrive with the next frame.</summary>
    public static string SimTyped = "";

    public static Vector2? SimMouse;
    public static bool SimMouseDown;
    static bool simWasDown;

    public static void EndFrame() { SimPressed.Clear(); SimReleased.Clear(); }

    static bool blocked;
    /// <summary>Ignore every key press for the rest of this frame.</summary>
    public static void BlockKeys() { blocked = true; Click = false; ClickConsumed = true; }

    public const int SectionKey = 161;   // the § key on ISO Mac keyboards (GLFW_KEY_WORLD_1)
    static bool Bound(int key)
    {
        if (key <= 0 || blocked) return false;
        if (Pressed((KeyboardKey)key)) return true;
        return key == SectionKey && (Typed.Contains('§') || Typed.Contains('±'));
    }
    /// <summary>True when the player has given this key to one of the menus.</summary>
    public static bool Taken(KeyboardKey k) => Game.Settings.KeyBag == (int)k || Game.Settings.KeyBestiary == (int)k || Game.Settings.KeyMap == (int)k || Game.Settings.KeyQuests == (int)k;
    public static bool BagKey => Bound(Game.Settings.KeyBag);
    public static bool BestiaryKey => Bound(Game.Settings.KeyBestiary);
    public static bool MapKey => Bound(Game.Settings.KeyMap);
    public static bool QuestKey => Bound(Game.Settings.KeyQuests);

    /// <summary>Keys the game already uses, which can't be rebound to menus.</summary>
    public static readonly HashSet<int> Reserved = new()
    {
        (int)KeyboardKey.W, (int)KeyboardKey.A, (int)KeyboardKey.S, (int)KeyboardKey.D, (int)KeyboardKey.Up, (int)KeyboardKey.Down,
        (int)KeyboardKey.Left, (int)KeyboardKey.Right, (int)KeyboardKey.E, (int)KeyboardKey.Q, (int)KeyboardKey.Space, (int)KeyboardKey.Escape,
        (int)KeyboardKey.Enter, (int)KeyboardKey.F11, (int)KeyboardKey.One, (int)KeyboardKey.Two, (int)KeyboardKey.Three, (int)KeyboardKey.Four,
        (int)KeyboardKey.Five, (int)KeyboardKey.Six, (int)KeyboardKey.Seven, (int)KeyboardKey.Eight, (int)KeyboardKey.Nine, (int)KeyboardKey.Zero,
        (int)KeyboardKey.T, (int)KeyboardKey.P, (int)KeyboardKey.LeftShift, (int)KeyboardKey.RightShift,
    };

    public static string KeyName(int k)
    {
        if (k <= 0) return "";
        if (k == SectionKey) return "§";
        var key = (KeyboardKey)k;
        if (k >= 'A' && k <= 'Z') return ((char)k).ToString();
        if (k >= '0' && k <= '9') return ((char)k).ToString();
        return key switch
        {
            KeyboardKey.Comma => ",", KeyboardKey.Period => ".", KeyboardKey.Slash => "/", KeyboardKey.Semicolon => ";",
            KeyboardKey.Apostrophe => "'", KeyboardKey.LeftBracket => "[", KeyboardKey.RightBracket => "]", KeyboardKey.Backslash => "\\",
            KeyboardKey.Minus => "-", KeyboardKey.Equal => "=", KeyboardKey.Grave => "`", KeyboardKey.Tab => "TAB",
            KeyboardKey.LeftShift => "L-SHIFT", KeyboardKey.RightShift => "R-SHIFT", KeyboardKey.LeftControl => "CTRL",
            KeyboardKey.LeftAlt => "ALT", KeyboardKey.CapsLock => "CAPS", KeyboardKey.Backspace => "BKSP",
            _ => key.ToString().ToUpper(),
        };
    }

    public static bool Released(KeyboardKey k) => Raylib.IsKeyReleased(k) || SimReleased.Contains(k);

    public static void Update(float scale, Vector2 offset)
    {
        var m = Raylib.GetMousePosition();
        Mouse = new Vector2((m.X - offset.X) / scale, (m.Y - offset.Y) / scale);
        Click = Raylib.IsMouseButtonPressed(MouseButton.Left);
        RClick = Raylib.IsMouseButtonPressed(MouseButton.Right);
        MouseDown = Raylib.IsMouseButtonDown(MouseButton.Left);
        MouseReleased = Raylib.IsMouseButtonReleased(MouseButton.Left);
        Wheel = Raylib.GetMouseWheelMove();
        if (SimMouse.HasValue)
        {
            Mouse = SimMouse.Value;
            Click = SimMouseDown && !simWasDown;
            MouseReleased = !SimMouseDown && simWasDown;
            MouseDown = simWasDown = SimMouseDown;
        }
        ClickConsumed = false;
        blocked = false;
        Typed = "";
        int ch;
        while ((ch = Raylib.GetCharPressed()) != 0)
            if ((ch >= 32 && ch < 127) || ch == 167 || ch == 177) Typed += (char)ch;
        Typed += SimTyped; SimTyped = "";
    }

    public static bool Pressed(params KeyboardKey[] keys)
    {
        if (blocked) return false;
        foreach (var k in keys) if (Raylib.IsKeyPressed(k) || SimPressed.Contains(k)) return true;
        return false;
    }

    public static bool Repeat(params KeyboardKey[] keys)
    {
        foreach (var k in keys) if (Raylib.IsKeyPressed(k) || Raylib.IsKeyPressedRepeat(k) || SimPressed.Contains(k)) return true;
        return false;
    }

    public static bool Down(params KeyboardKey[] keys)
    {
        foreach (var k in keys) if (Raylib.IsKeyDown(k) || SimDown.Contains(k)) return true;
        return false;
    }

    public static bool Hover(Rectangle r) => Raylib.CheckCollisionPointRec(Mouse, r);

    /// <summary>True once per click inside r (and consumes the click).</summary>
    public static bool Clicked(Rectangle r)
    {
        if (Click && !ClickConsumed && Hover(r)) { ClickConsumed = true; return true; }
        return false;
    }

    public static bool Up => Pressed(KeyboardKey.Up, KeyboardKey.W);
    public static bool DownK => Pressed(KeyboardKey.Down, KeyboardKey.S);
    public static bool Left => Pressed(KeyboardKey.Left, KeyboardKey.A);
    public static bool Right => Pressed(KeyboardKey.Right, KeyboardKey.D);
    public static bool Ok => Pressed(KeyboardKey.Enter, KeyboardKey.Space, KeyboardKey.E, KeyboardKey.KpEnter);
    public static bool Back => Pressed(KeyboardKey.Escape, KeyboardKey.Backspace);
}

public static class R
{
    public static Rectangle Rect(float x, float y, float w, float h) => new Rectangle(x, y, w, h);
    public static Rectangle Inflate(this Rectangle r, float d) => new Rectangle(r.X - d, r.Y - d, r.Width + 2 * d, r.Height + 2 * d);
    public static Rectangle Move(this Rectangle r, float dx, float dy) => new Rectangle(r.X + dx, r.Y + dy, r.Width, r.Height);
    public static float Right(this Rectangle r) => r.X + r.Width;
    public static float Bottom(this Rectangle r) => r.Y + r.Height;
    public static float CX(this Rectangle r) => r.X + r.Width / 2;
    public static float CY(this Rectangle r) => r.Y + r.Height / 2;
}

public static class Util
{
    public static readonly Random Rng = new();
    public static float Rand(float a, float b) => a + (float)Rng.NextDouble() * (b - a);
    public static int RandI(int a, int bInclusive) => Rng.Next(a, bInclusive + 1);
    public static bool Chance(double p) => Rng.NextDouble() < p;
    public static T Pick<T>(IList<T> list) => list[Rng.Next(list.Count)];

    public static T Weighted<T>(IList<T> items, IList<double> weights)
    {
        double total = weights.Sum();
        double r = Rng.NextDouble() * total;
        for (int i = 0; i < items.Count; i++)
        {
            r -= weights[i];
            if (r <= 0) return items[i];
        }
        return items[^1];
    }

    public static float Approach(float v, float target, float step) =>
        v < target ? Math.Min(v + step, target) : Math.Max(v - step, target);

    public static string Kg(float w)
    {
        if (w >= 100) return $"{w:0} kg";
        if (w >= 10) return $"{w:0.0} kg";
        return $"{w:0.00} kg";
    }

    public static string Coins(long c) => c.ToString("N0");

    public static string PlayTime(double seconds)
    {
        var t = TimeSpan.FromSeconds(seconds);
        if (t.TotalHours >= 1) return $"{(int)t.TotalHours}h {t.Minutes:00}m";
        return $"{t.Minutes}m {t.Seconds:00}s";
    }

    public static int Hash(int x, int y, int seed = 0)
    {
        unchecked
        {
            int h = x * 374761393 + y * 668265263 + seed * 982451653;
            h = (h ^ (h >> 13)) * 1274126177;
            return h ^ (h >> 16);
        }
    }

    public static float Hash01(int x, int y, int seed = 0) => (Hash(x, y, seed) & 0xffff) / 65535f;
}

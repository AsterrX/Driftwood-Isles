using Raylib_cs;

namespace Driftwood;

public sealed class Look
{
    public string Hat { get; set; } = "straw";
    public string Hair { get; set; } = "short";
    public string HatColor { get; set; } = "f2cf6b";
    public string HairColor { get; set; } = "7a4a2a";
    public string Skin { get; set; } = "f6cfa8";
    public string Shirt { get; set; } = "4fae9b";
    public string Pants { get; set; } = "4a5a8c";
    public string Outfit { get; set; } = "plain";
    public string Extra { get; set; } = "none";

    public Look Clone() => (Look)MemberwiseClone();
    public string Key => $"{Hat}|{Hair}|{HatColor}|{HairColor}|{Skin}|{Shirt}|{Pants}|{Outfit}|{Extra}";
}

/// <summary>
/// Paints 24x32 character sheets from a Look: 4 directions, and 7 poses each
/// (0 standing, 1-4 walking, 5 breathing in, 6 arms forward with a rod).
/// </summary>
public static class People
{
    public const int CW = 24, CH = 32, Foot = 30, Poses = 7;

    static readonly Dictionary<string, Texture2D> cache = new();

    public static Texture2D Sheet(Look look)
    {
        if (!cache.TryGetValue(look.Key, out var t)) cache[look.Key] = t = BuildSheet(look).ToTexture();
        return t;
    }

    /// <summary>Draws someone standing with their feet at (x, y). rows: how much of them shows, from the top.</summary>
    public static void Draw(Look look, Dir dir, int pose, float x, float y, int rows = CH, Color? tint = null) =>
        Raylib.DrawTextureRec(Sheet(look), new Rectangle(pose * CW, (int)dir * CH, CW, rows), new System.Numerics.Vector2(MathF.Floor(x) - CW / 2, MathF.Floor(y) - Foot), tint ?? Color.White);

    public static void DrawIn(Look look, Dir dir, int pose, Rectangle dst, int rows = CH, Color? tint = null) =>
        Raylib.DrawTexturePro(Sheet(look), new Rectangle(pose * CW, (int)dir * CH, CW, rows), dst, System.Numerics.Vector2.Zero, 0, tint ?? Color.White);

    public static Color FixedHatColor(string hat, Color chosen) => hat switch
    {
        "captain" => Pal.Hex("2f3e66"), "frog" => Pal.Hex("6ac05a"), "gnome" => Pal.Hex("e04a4a"), "crown" => Pal.Hex("ffcd50"), "pirate" => Pal.Hex("33304a"),
        "laurel" => Pal.Hex("ffd050"), "diver" => Pal.Hex("d09a48"), "halo" => Pal.Hex("fff0a0"), "shark" => Pal.Hex("7a98b8"), "flame" => Pal.Hex("ff7a30"), _ => chosen,
    };

    // ------------------------------------------------------------------ colours
    sealed class Ramp
    {
        public Color L, M, D, X;        // light, middle, dark, darkest
        public Ramp(Color c)
        {
            M = c;
            L = Pal.Mix(c, Pal.Hex("fff6d8"), 0.28f);
            D = Pal.Mix(Pal.Shade(c, 0.78f), Pal.Hex("4a3a78"), 0.10f);
            X = Pal.Mix(Pal.Shade(c, 0.58f), Pal.Hex("3a2a68"), 0.16f);
        }
    }

    sealed class Kit
    {
        public Look L;
        public Ramp Hair, Skin, Shirt, Pants, Hat, Boot = new(Pal.Hex("6b4630"));
    }

    /// <summary>Fills rows of pixels: (y, first x, last x).</summary>
    static void Rows(Canvas c, Color col, int dy, params (int y, int a, int b)[] rows) { foreach (var (y, a, b) in rows) for (int x = a; x <= b; x++) c.Set(x, y + dy, col); }
    static void Dots(Canvas c, Color col, int dy, params (int x, int y)[] at) { foreach (var (x, y) in at) c.Set(x, y + dy, col); }

    public static Canvas BuildSheet(Look look)
    {
        var k = new Kit
        {
            L = look, Hair = new(Pal.Hex(look.HairColor)), Skin = new(Pal.Hex(look.Skin)), Shirt = new(Pal.Hex(look.Shirt)), Pants = new(Pal.Hex(look.Pants)),
            Hat = new(FixedHatColor(look.Hat, Pal.Hex(look.HatColor))),
        };
        var sheet = new Canvas(CW * Poses, CH * 4);
        for (int dir = 0; dir < 4; dir++)
            for (int pose = 0; pose < Poses; pose++)
            {
                var c = dir switch { 0 => Front(k, pose), 1 => Back(k, pose), _ => Side(k, pose) };
                c = c.Outlined(Pal.Outline);
                if (dir == 3) c = c.FlipH();
                sheet.Blit(c, pose * CW, dir * CH, false);
            }
        return sheet;
    }

    /// <summary>How far the upper body sits down or up in a pose.</summary>
    static int Bob(int pose) => pose switch { 2 or 4 => -1, 5 => 1, _ => 0 };

    // ------------------------------------------------------------------ legs and body, seen from the front or the back
    static void LegsFB(Canvas c, Kit k, int pose)
    {
        bool robe = k.L.Outfit is "robe" or "kimono";
        for (int s = 0; s < 2; s++)
        {
            int x = s == 0 ? 8 : 13;
            bool up = pose == (s == 0 ? 1 : 3), fwd = pose == (s == 0 ? 3 : 1);
            int foot = up ? 27 : 29;
            for (int y = 23; y <= foot - 2; y++) { c.Set(x, y, s == 0 ? k.Pants.L : k.Pants.M); c.Set(x + 1, y, k.Pants.M); c.Set(x + 2, y, k.Pants.D); }
            if (s == 1) c.Set(13, 24, k.Pants.D);
            var b = k.L.Outfit == "diver" ? new Ramp(Pal.Hex("8a8a98")) : k.Boot;
            Rows(c, b.M, 0, (foot - 1, x, x + 2), (foot, x, x + 2));
            c.Set(x, foot - 1, b.L); c.Set(x + 2, foot - 1, b.D); c.Set(x + 2, foot, b.D);
            if (fwd) c.Set(x + 1, foot, b.L);
        }
        if (!robe) return;
        var cl = k.Shirt;
        for (int y = 22; y <= 27; y++)
        {
            int w = 4 + (y - 22) / 3, sw = pose is 1 ? -1 : pose is 3 ? 1 : 0;
            int a = 12 - w + (y > 25 ? sw : 0), b2 = 11 + w + (y > 25 ? sw : 0);
            for (int x = a; x <= b2; x++) c.Set(x, y, x == a ? cl.L : x > b2 - 2 ? cl.D : (x + y / 2) % 5 == 0 && y > 23 ? cl.D : cl.M);
        }
        Rows(c, k.L.Outfit == "kimono" ? k.Pants.L : cl.X, 0, (27, 7, 16));
    }

    static void ArmsFB(Canvas c, Kit k, int pose, int dy, bool back)
    {
        bool bare = k.L.Outfit is "flowers" or "apron" or "plain" or "overalls";
        bool wide = k.L.Outfit is "robe" or "kimono";
        var sl = k.L.Outfit == "overalls" || k.L.Outfit == "apron" ? k.Shirt : k.Shirt;
        for (int s = 0; s < 2; s++)
        {
            int x = s == 0 ? 5 : 17, swing = pose == 1 ? (s == 0 ? 1 : -1) : pose == 3 ? (s == 0 ? -1 : 1) : 0;
            if (pose == 6)
            {
                // both hands held in front (or, from behind, hidden by the body)
                Rows(c, sl.M, dy, (17, x, x + 1), (18, x, x + 1), (19, x, x + 1), (20, x, x + 1));
                c.Set(s == 0 ? x : x + 1, 19 + dy, sl.D);
                if (!back) { int hx = s == 0 ? 7 : 15; Rows(c, sl.M, dy, (21, hx - 1, hx + 1)); Rows(c, k.Skin.M, dy, (21, hx + (s == 0 ? 1 : -1), hx + (s == 0 ? 2 : 0)), (22, hx + (s == 0 ? 1 : -1), hx + (s == 0 ? 2 : 0))); }
                continue;
            }
            int end = 23 + swing;
            for (int y = 17; y <= end; y++)
            {
                bool hand = y >= end - 1, skin = hand || bare && y > 19;
                var a = skin ? k.Skin.M : sl.M; var b = skin ? k.Skin.D : sl.D;
                c.Set(x, y + dy, s == 0 ? (skin ? k.Skin.L : sl.L) : a);
                c.Set(x + 1, y + dy, s == 0 ? a : b);
                if (wide && y is > 19 and < 23) c.Set(s == 0 ? x - 1 : x + 2, y + dy, s == 0 ? sl.L : sl.D);
            }
            if (bare) c.Set(x + (s == 0 ? 1 : 0), 19 + dy, sl.D);
        }
    }

    static void TorsoFB(Canvas c, Kit k, int dy, bool back)
    {
        var s = k.Shirt; string o = k.L.Outfit;
        for (int y = 16; y <= 23; y++)
            for (int x = 7; x <= 16; x++)
            {
                if (y == 16 && (x == 7 || x == 16)) continue;
                c.Set(x, y + dy, x <= 8 ? s.L : x >= 15 ? s.D : s.M);
            }
        Rows(c, s.D, dy, (16, 9, 14));                                   // the chin's shadow
        bool belt = true;
        switch (o)
        {
            case "overalls":
                Rows(c, k.Pants.M, dy, (19, 8, 15), (20, 8, 15), (21, 7, 16), (22, 7, 16), (23, 7, 16));
                foreach (int x in new[] { 8, 14 }) for (int y = 16; y < 19; y++) { c.Set(x, y + dy, k.Pants.L); c.Set(x + 1, y + dy, k.Pants.M); }
                for (int y = 19; y <= 23; y++) c.Set(15, y + dy, k.Pants.D);
                if (!back) { Dots(c, Pal.Gold, dy, (9, 19), (14, 19)); Rows(c, k.Pants.D, dy, (21, 10, 13)); Rows(c, k.Pants.L, dy, (20, 10, 13)); }
                belt = false; break;
            case "stripes":
                for (int y = 17; y <= 22; y += 2) for (int x = 7; x <= 16; x++) c.Set(x, y + dy, x >= 15 ? Pal.Hex("d8d0c8") : Pal.Hex("fbf4e8"));
                break;
            case "vest":
                Rows(c, Pal.Hex("f4ead8"), dy, (17, 10, 13), (18, 10, 13), (19, 10, 13), (20, 11, 12), (21, 11, 12), (22, 11, 12));
                if (back) for (int y = 17; y < 23; y++) Rows(c, s.M, dy, (y, 9, 14)); else { Rows(c, s.X, dy, (20, 8, 9), (20, 14, 15)); Dots(c, Pal.Gold, dy, (10, 21), (13, 21)); }
                break;
            case "coat":
                if (!back) { for (int y = 17; y <= 23; y++) c.Set(11, y + dy, s.X); Dots(c, Pal.Gold, dy, (10, 18), (13, 18), (10, 20), (13, 20), (10, 22), (13, 22)); Rows(c, s.L, dy, (16, 8, 9), (17, 9, 10), (16, 14, 15), (17, 13, 14)); }
                else for (int y = 20; y <= 23; y++) c.Set(11, y + dy, s.X);
                Rows(c, s.M, dy, (24, 7, 16)); Rows(c, s.D, dy, (24, 15, 16)); belt = false; break;
            case "apron":
                if (!back) { for (int y = 18; y <= 24; y++) for (int x = 8; x <= 15; x++) c.Set(x, y + dy, x == 15 ? Pal.Hex("d8c8b0") : Pal.Hex("f8eeda")); Rows(c, Pal.Hex("f8eeda"), dy, (17, 9, 9), (17, 14, 14)); Rows(c, Pal.Hex("d8c8b0"), dy, (22, 10, 13)); }
                else { Rows(c, Pal.Hex("f8eeda"), dy, (20, 7, 16)); Dots(c, Pal.Hex("f8eeda"), dy, (10, 21), (13, 21), (9, 22), (14, 22)); }
                belt = false; break;
            case "kimono":
                if (!back) { Dots(c, Pal.White, dy, (9, 16), (10, 17), (11, 18), (12, 19), (14, 16), (13, 17), (12, 18)); }
                Rows(c, k.Pants.M, dy, (20, 7, 16), (21, 7, 16), (22, 7, 16)); Rows(c, k.Pants.L, dy, (20, 7, 13)); Rows(c, Pal.Gold, dy, (21, 7, 16));
                if (back) { Rows(c, k.Pants.L, dy, (19, 9, 14), (20, 8, 15), (21, 9, 14)); Rows(c, k.Pants.X, dy, (20, 11, 12)); }
                belt = false; break;
            case "robe":
                if (!back) { Rows(c, k.Pants.M, dy, (16, 10, 13), (17, 11, 12)); for (int y = 18; y <= 23; y++) c.Set(12, y + dy, s.D); }
                Rows(c, Pal.Hex("e8c060"), dy, (21, 7, 16)); belt = false; break;
            case "hoodie":
                Rows(c, s.L, dy, (16, 8, 15)); Rows(c, s.D, dy, (17, 9, 14));
                if (!back) { Dots(c, Pal.White, dy, (10, 17), (13, 17), (10, 18), (13, 18)); Rows(c, s.D, dy, (21, 9, 14), (22, 8, 8), (22, 15, 15)); }
                else Rows(c, s.D, dy, (18, 9, 14), (19, 10, 13));
                break;
            case "flowers":
                foreach (var (x, y) in new[] { (8, 18), (12, 17), (15, 20), (10, 21), (13, 22), (8, 22) }) { c.Set(x, y + dy, Pal.Hex("fff27a")); c.Set(x + 1, y + dy, Pal.White); c.Set(x, y + 1 + dy, Pal.White); }
                break;
            case "diver":
                Rows(c, Pal.Hex("8a8a98"), dy, (16, 8, 15), (17, 7, 16)); Rows(c, Pal.Hex("c8c8d4"), dy, (16, 8, 12));
                if (!back) { c.Set(11, 19 + dy, Pal.Gold); c.Set(12, 19 + dy, Pal.Gold); c.Set(11, 20 + dy, Pal.Gold); c.Set(12, 20 + dy, Pal.Shade(Pal.Gold, 0.8f)); }
                else Rows(c, Pal.Hex("c89040"), dy, (18, 9, 14), (19, 9, 14), (20, 9, 14), (21, 9, 14), (22, 9, 14));
                break;
            case "starry":
                foreach (var (x, y) in new[] { (8, 18), (13, 17), (15, 21), (10, 20), (12, 23), (8, 22) }) c.Set(x, y + dy, Pal.Hex("fff4b0"));
                break;
            case "knight":
                var m = new Ramp(Pal.Hex("a8b4c8"));
                for (int y = 17; y <= 22; y++) for (int x = 7; x <= 16; x++) c.Set(x, y + dy, x <= 9 ? m.L : x >= 14 ? m.D : m.M);
                Rows(c, m.X, dy, (20, 8, 15)); if (!back) { for (int y = 17; y < 23; y++) c.Set(12, y + dy, m.L); Dots(c, Pal.Gold, dy, (11, 18), (12, 18), (11, 19), (12, 19)); }
                break;
            default:
                if (!back) { Rows(c, s.L, dy, (16, 10, 10), (16, 13, 13)); Dots(c, s.X, dy, (12, 18), (12, 20)); Rows(c, s.D, dy, (19, 14, 15)); }
                break;
        }
        if (belt) { Rows(c, Pal.Hex("5a3a28"), dy, (23, 7, 16)); if (!back) Rows(c, Pal.Gold, dy, (23, 11, 12)); }
    }

    // ------------------------------------------------------------------ heads
    static readonly (int, int, int)[] HeadRows = { (5, 9, 14), (6, 7, 16), (7, 6, 17), (8, 6, 17), (9, 6, 17), (10, 6, 17), (11, 6, 17), (12, 6, 17), (13, 6, 17), (14, 7, 16), (15, 9, 14) };

    static Canvas Front(Kit k, int pose)
    {
        var c = new Canvas(CW, CH);
        int dy = Bob(pose);
        if (k.L.Hair is "long" or "braids" or "curly" or "ponytail") BackHair(c, k, dy, true);
        LegsFB(c, k, pose);
        TorsoFB(c, k, dy, false);
        ArmsFB(c, k, pose, dy, false);
        var s = k.Skin;
        Rows(c, s.M, dy, HeadRows);
        Rows(c, s.D, dy, (14, 14, 16), (15, 12, 14), (13, 17, 17), (12, 17, 17), (11, 17, 17), (10, 17, 17));
        Rows(c, s.L, dy, (12, 7, 8), (9, 7, 9));
        // eyes with a glint, cheeks and a small smile
        var eye = Pal.Hex("2a2036");
        foreach (int x in new[] { 8, 14 }) { Rows(c, eye, dy, (10, x, x + 1), (11, x, x + 1), (12, x, x + 1)); c.Set(x, 10 + dy, Pal.White); c.Set(x + 1, 12 + dy, Pal.Mix(eye, Pal.Hex("8a6ab0"), 0.6f)); }
        var blush = Pal.Mix(s.M, Pal.Hex("f07070"), 0.42f);
        Rows(c, blush, dy, (13, 7, 8), (13, 15, 16));
        Rows(c, Pal.Mix(s.X, Pal.Hex("a04048"), 0.4f), dy, (14, 11, 12));
        Extras(c, k, dy, 0);
        FrontHair(c, k, dy);
        Hat(c, k, dy, 0);
        return c;
    }

    static Canvas Back(Kit k, int pose)
    {
        var c = new Canvas(CW, CH);
        int dy = Bob(pose);
        LegsFB(c, k, pose);
        ArmsFB(c, k, pose, dy, true);
        TorsoFB(c, k, dy, true);
        var h = k.Hair;
        Rows(c, k.Skin.D, dy, (14, 8, 15), (15, 9, 14));
        if (k.L.Hair is "bald" or "mohawk")
        {
            Rows(c, k.Skin.M, dy, HeadRows); Rows(c, k.Skin.L, dy, (6, 8, 11), (7, 7, 9)); Rows(c, k.Skin.D, dy, (11, 16, 17), (12, 15, 17), (13, 14, 17), (14, 8, 16), (15, 9, 14));
            if (k.L.Hair == "mohawk") { for (int y = 5; y < 13; y++) { Rows(c, h.M, dy, (y, 10, 13)); c.Set(13, y + dy, h.D); } TopHair(c, k, dy); }
            Hat(c, k, dy, 1);
            return c;
        }
        Rows(c, h.M, dy, (4, 9, 14), (5, 7, 16), (6, 6, 17), (7, 6, 17), (8, 6, 17), (9, 6, 17), (10, 6, 17), (11, 6, 17), (12, 6, 17), (13, 7, 16));
        Rows(c, h.L, dy, (5, 9, 12), (6, 8, 11), (7, 7, 9));
        Rows(c, h.D, dy, (8, 16, 17), (9, 16, 17), (10, 16, 17), (11, 15, 17), (12, 14, 17), (13, 9, 9), (13, 12, 12), (13, 15, 16), (12, 8, 8), (11, 11, 11));
        if (k.L.Hair is "long" or "braids" or "curly" or "ponytail") BackHair(c, k, dy, false);
        TopHair(c, k, dy);
        Hat(c, k, dy, 1);
        return c;
    }

    /// <summary>The hair that hangs down behind the shoulders.</summary>
    static void BackHair(Canvas c, Kit k, int dy, bool front)
    {
        var h = k.Hair;
        switch (k.L.Hair)
        {
            case "long":
                for (int y = 7; y <= 20; y++) for (int x = y > 18 ? 6 : 5; x <= (y > 18 ? 17 : 18); x++) if (!front || x < 8 || x > 15) c.Set(x, y + dy, x < 7 ? h.L : x > 15 ? h.D : (x + y / 3) % 4 == 0 ? h.D : h.M);
                break;
            case "curly":
                foreach (var (x, y, r) in new[] { (6f, 9f, 3f), (18f, 9f, 3f), (5.5f, 13f, 3f), (18.5f, 13f, 3f), (7f, 16.5f, 2.6f), (17f, 16.5f, 2.6f) }) { c.Circle(x, y + dy, r, x > 12 ? h.D : h.M); c.Circle(x - 0.7f, y + dy - 0.8f, r * 0.45f, x > 12 ? h.M : h.L); }
                if (!front) foreach (var (x, y, r) in new[] { (9f, 15f, 3f), (14.5f, 15f, 3f), (12f, 12f, 3f) }) { c.Circle(x, y + dy, r, h.M); c.Circle(x - 0.7f, y + dy - 0.8f, r * 0.45f, h.L); }
                break;
            case "braids":
                foreach (int x in new[] { 5, 16 })
                    for (int y = 12; y <= 21; y++) { int w = y % 3 == 0 ? 2 : 3; for (int i = 0; i < w; i++) c.Set(x + i, y + dy, y == 20 ? Pal.Hex("f07080") : i == 0 ? h.L : y % 3 == 0 ? h.X : h.M); }
                break;
            case "ponytail":
                if (front) break;
                Rows(c, Pal.Hex("f07080"), dy, (10, 10, 13));
                for (int y = 11; y <= 20; y++) { int w = y < 14 ? 2 : y > 18 ? 1 : 3; Rows(c, h.M, dy, (y, 12 - w, 11 + w)); c.Set(12 - w, y + dy, h.L); c.Set(11 + w, y + dy, h.D); }
                break;
        }
    }

    static void TopHair(Canvas c, Kit k, int dy)
    {
        var h = k.Hair;
        bool hat = k.L.Hat is not ("none" or "halo" or "laurel" or "flame" or "crown");
        if (hat) return;
        switch (k.L.Hair)
        {
            case "bun":
                c.Circle(12, 2.5f + dy, 3, h.M); Rows(c, h.L, dy, (1, 10, 11), (2, 10, 10)); Rows(c, h.D, dy, (4, 11, 14), (3, 14, 14)); break;
            case "spiky":
                foreach (var (x, y) in new[] { (7, 3), (10, 1), (13, 1), (16, 3) }) { c.Poly(new[] { (x - 1.5f, y + dy * 1f), (x + 3f, 6f + dy), (x - 2f, 6f + dy) }, h.M); c.Set(x - 1, y + 1 + dy, h.L); } break;
            case "mohawk":
                for (int y = 0; y <= 6; y++) { Rows(c, h.M, dy, (y, 10, 13)); c.Set(10, y + dy, h.L); c.Set(13, y + dy, h.D); } break;
        }
    }

    static void FrontHair(Canvas c, Kit k, int dy)
    {
        var h = k.Hair;
        if (k.L.Hair == "bald") { TopHair(c, k, dy); return; }
        if (k.L.Hair == "mohawk") { Rows(c, h.M, dy, (5, 10, 13), (6, 10, 13), (7, 10, 13), (8, 11, 12)); Rows(c, k.Skin.D, dy, (6, 7, 9), (6, 14, 16)); TopHair(c, k, dy); return; }
        Rows(c, h.M, dy, (4, 9, 14), (5, 7, 16), (6, 6, 17), (7, 6, 17), (8, 6, 17));
        Rows(c, h.L, dy, (5, 9, 12), (6, 8, 10));
        Rows(c, h.D, dy, (6, 16, 17), (7, 16, 17), (8, 16, 17));
        // the fringe
        switch (k.L.Hair)
        {
            case "short": Dots(c, h.M, dy, (6, 9), (7, 9), (9, 9), (10, 9), (13, 9), (6, 10), (17, 9), (17, 10)); Dots(c, h.D, dy, (11, 8), (12, 8), (14, 8)); break;
            case "spiky": Dots(c, h.M, dy, (6, 9), (8, 9), (11, 9), (14, 9), (17, 9), (6, 10), (17, 10)); Dots(c, h.D, dy, (9, 8), (12, 8), (15, 8)); break;
            case "bun": Rows(c, k.Skin.M, dy, (8, 9, 14)); Rows(c, h.D, dy, (7, 10, 13)); Dots(c, h.M, dy, (6, 9), (17, 9), (6, 10)); break;
            case "curly": foreach (int x in new[] { 7, 10, 13, 16 }) { c.Circle(x, 7.5f + dy, 2.1f, x > 12 ? h.D : h.M); c.Set(x - 1, 6 + dy, h.L); } break;
            default:    // long, braids, ponytail: parted in the middle
                Rows(c, h.M, dy, (9, 6, 8), (9, 15, 17), (10, 6, 7), (10, 16, 17), (11, 6, 6), (11, 17, 17), (12, 6, 6), (12, 17, 17)); Rows(c, k.Skin.M, dy, (8, 11, 12)); Dots(c, h.D, dy, (11, 6), (11, 5), (11, 7)); break;
        }
        TopHair(c, k, dy);
    }

    static void Extras(Canvas c, Kit k, int dy, int view)
    {
        switch (k.L.Extra)
        {
            case "beard":
                var h = k.Hair;
                if (view == 0) { Rows(c, h.M, dy, (13, 6, 7), (13, 10, 13), (13, 16, 17), (14, 6, 17), (15, 7, 16), (16, 8, 15), (17, 9, 14), (18, 10, 13)); Rows(c, h.D, dy, (15, 14, 16), (16, 13, 15), (17, 12, 14)); Rows(c, h.L, dy, (14, 8, 10), (15, 9, 10)); Rows(c, Pal.Hex("8a4048"), dy, (14, 11, 12)); }
                else { Rows(c, h.M, dy, (12, 10, 11), (13, 10, 17), (14, 10, 17), (15, 11, 17), (16, 12, 16), (17, 13, 15)); Rows(c, h.D, dy, (15, 11, 13), (16, 12, 13)); }
                break;
            case "mustache":
                if (view == 0) { Rows(c, k.Hair.D, dy, (13, 9, 14), (14, 8, 9), (14, 14, 15)); Rows(c, k.Skin.M, dy, (14, 11, 12)); }
                else Rows(c, k.Hair.D, dy, (13, 14, 17), (14, 14, 14)); break;
            case "glasses":
                var g = Pal.Hex("3a3048");
                if (view == 0) { foreach (int x in new[] { 7, 13 }) { Rows(c, g, dy, (9, x, x + 3), (13, x, x + 3)); for (int y = 10; y < 13; y++) { c.Set(x, y + dy, g); c.Set(x + 3, y + dy, g); } } Rows(c, g, dy, (11, 11, 12)); }
                else { Rows(c, g, dy, (9, 13, 16), (13, 13, 16), (10, 9, 12)); for (int y = 10; y < 13; y++) { c.Set(13, y + dy, g); c.Set(16, y + dy, g); } }
                break;
            case "shades":
                if (view == 0) Rows(c, Pal.Hex("241e30"), dy, (10, 6, 17), (11, 7, 10), (11, 13, 16), (12, 8, 9), (12, 14, 15)); else Rows(c, Pal.Hex("241e30"), dy, (10, 9, 17), (11, 13, 17), (12, 14, 16));
                Dots(c, Pal.Hex("8ac0f0"), dy, view == 0 ? (8, 11) : (14, 11)); break;
            case "freckles":
                if (view == 0) Dots(c, k.Skin.X, dy, (7, 12), (9, 13), (14, 13), (16, 12)); else Dots(c, k.Skin.X, dy, (13, 12), (14, 13)); break;
            case "patch":
                if (view == 0) { Rows(c, Pal.Hex("241e30"), dy, (10, 13, 16), (11, 13, 16), (12, 14, 15)); Dots(c, Pal.Hex("241e30"), dy, (12, 9), (11, 8), (17, 9)); }
                else { Rows(c, Pal.Hex("241e30"), dy, (10, 13, 16), (11, 13, 16), (12, 14, 15), (9, 9, 12)); }
                break;
        }
    }

    // ------------------------------------------------------------------ from the side (facing right)
    static Canvas Side(Kit k, int pose)
    {
        var c = new Canvas(CW, CH);
        int dy = Bob(pose);
        var h = k.Hair; var s = k.Skin; var sh = k.Shirt;
        if (k.L.Hair == "long") for (int y = 8; y <= 19; y++) { int a = y > 17 ? 6 : 5; Rows(c, h.M, dy, (y, a, 10)); c.Set(a, y + dy, h.L); c.Set(9, y + dy, h.D); c.Set(7, y + dy, y % 3 == 0 ? h.D : h.M); }
        if (k.L.Hair == "curly") foreach (var (x, y, r) in new[] { (7f, 9f, 3.2f), (6.5f, 13f, 3f), (8f, 16f, 2.6f) }) { c.Circle(x, y + dy, r, h.M); c.Circle(x - 0.7f, y + dy - 0.8f, r * 0.45f, h.L); }
        if (k.L.Hair == "ponytail") { for (int y = 9; y <= 18; y++) { int w = y < 11 ? 1 : y > 16 ? 1 : 2; int sway = pose is 1 or 3 ? (y > 13 ? -1 : 0) : 0; Rows(c, h.M, dy, (y, 4 - w + 1 + sway, 4 + w + sway)); c.Set(4 - w + 1 + sway, y + dy, h.L); } Rows(c, Pal.Hex("f07080"), dy, (9, 5, 6)); }
        // the far arm
        if (pose == 1) Rows(c, sh.X, dy, (18, 14, 15), (19, 15, 16), (20, 16, 17)); else if (pose == 3) Rows(c, sh.X, dy, (18, 8, 9), (19, 7, 8), (20, 6, 7));
        if (pose == 1) Rows(c, s.D, dy, (21, 16, 18)); else if (pose == 3) Rows(c, s.D, dy, (21, 5, 7));
        // legs: (x at the foot, how high it's lifted) for the far one, then the near one
        var (fx, fl, nx, nl) = pose switch { 1 => (6, 1, 14, 0), 2 => (9, 2, 10, 0), 3 => (14, 0, 6, 1), 4 => (10, 0, 9, 2), _ => (11, 0, 9, 0) };
        void Leg(int x, int lift, Ramp p, bool far)
        {
            var b = k.L.Outfit == "diver" ? new Ramp(Pal.Hex("8a8a98")) : k.Boot;
            int foot = 29 - lift;
            for (int y = 23; y <= foot - 2; y++)
            {
                int at = (int)MathF.Round(10 + (x - 10) * (y - 22) / (float)(foot - 23));
                c.Set(at, y, far ? p.D : p.L); c.Set(at + 1, y, far ? p.D : p.M); c.Set(at + 2, y, far ? p.X : p.D);
            }
            Rows(c, far ? b.D : b.M, 0, (foot - 1, x, x + 2), (foot, x, x + 3));
            if (!far) { c.Set(x + 3, foot, b.L); c.Set(x, foot - 1, b.L); }
        }
        Leg(fx, fl, k.Pants, true); Leg(nx, nl, k.Pants, false);
        if (k.L.Outfit is "robe" or "kimono")
        {
            for (int y = 22; y <= 27; y++) { int a = 8 - (y - 22) / 3 - (pose is 1 or 3 && y > 25 ? 1 : 0), b = 14 + (y - 22) / 3 + (pose is 1 or 3 && y > 25 ? 1 : 0); for (int x = a; x <= b; x++) c.Set(x, y, x == a ? sh.L : x > b - 2 ? sh.D : sh.M); }
            Rows(c, k.L.Outfit == "kimono" ? k.Pants.L : sh.X, 0, (27, 7, 15));
        }
        // body
        for (int y = 16; y <= 23; y++) for (int x = 8; x <= 14; x++) if (y > 16 || x is > 8 and < 14) c.Set(x, y + dy, x <= 9 ? sh.L : x >= 13 ? sh.D : sh.M);
        Rows(c, sh.D, dy, (16, 10, 14));
        bool belt = true;
        switch (k.L.Outfit)
        {
            case "overalls": for (int y = 19; y <= 23; y++) { Rows(c, k.Pants.M, dy, (y, 8, 14)); c.Set(14, y + dy, k.Pants.D); } Rows(c, k.Pants.L, dy, (16, 11, 12), (17, 11, 12), (18, 11, 12)); belt = false; break;
            case "stripes": for (int y = 17; y <= 22; y += 2) Rows(c, Pal.Hex("fbf4e8"), dy, (y, 8, 14)); break;
            case "vest": for (int y = 17; y <= 22; y++) Rows(c, Pal.Hex("f4ead8"), dy, (y, 13, 14)); break;
            case "coat": Rows(c, sh.M, dy, (24, 8, 14)); Dots(c, Pal.Gold, dy, (14, 18), (14, 20), (14, 22)); belt = false; break;
            case "apron": for (int y = 18; y <= 24; y++) Rows(c, Pal.Hex("f8eeda"), dy, (y, 13, 14)); Rows(c, Pal.Hex("f8eeda"), dy, (21, 8, 14)); belt = false; break;
            case "kimono": Rows(c, k.Pants.M, dy, (20, 8, 14), (21, 8, 14), (22, 8, 14)); Rows(c, Pal.Gold, dy, (21, 8, 14)); Rows(c, k.Pants.L, dy, (19, 6, 7), (20, 5, 7), (21, 6, 7)); belt = false; break;
            case "robe": Rows(c, Pal.Hex("e8c060"), dy, (21, 8, 14)); belt = false; break;
            case "hoodie": Rows(c, sh.D, dy, (16, 7, 9), (17, 7, 8), (18, 7, 8)); Rows(c, sh.L, dy, (16, 12, 14)); break;
            case "flowers": Dots(c, Pal.White, dy, (9, 18), (13, 17), (12, 21), (9, 22)); Dots(c, Pal.Hex("fff27a"), dy, (10, 18), (14, 17), (13, 21)); break;
            case "diver": Rows(c, Pal.Hex("8a8a98"), dy, (16, 8, 14), (17, 8, 14)); for (int y = 17; y <= 22; y++) Rows(c, Pal.Hex(y % 3 == 0 ? "a87030" : "c89040"), dy, (y, 5, 7)); break;
            case "starry": Dots(c, Pal.Hex("fff4b0"), dy, (9, 18), (13, 17), (12, 21), (9, 22)); break;
            case "knight": var m = new Ramp(Pal.Hex("a8b4c8")); for (int y = 17; y <= 22; y++) { Rows(c, m.M, dy, (y, 8, 14)); c.Set(8, y + dy, m.L); c.Set(9, y + dy, m.L); c.Set(14, y + dy, m.D); } Rows(c, m.X, dy, (20, 8, 14)); break;
        }
        if (belt) Rows(c, Pal.Hex("5a3a28"), dy, (23, 8, 14));
        // head
        Rows(c, s.M, dy, (5, 9, 14), (6, 7, 16), (7, 6, 17), (8, 6, 17), (9, 6, 17), (10, 6, 17), (11, 6, 18), (12, 6, 18), (13, 6, 17), (14, 8, 16), (15, 10, 14));
        Rows(c, s.D, dy, (14, 8, 11), (15, 10, 13), (13, 9, 10));
        var eye = Pal.Hex("2a2036");
        Rows(c, eye, dy, (10, 14, 15), (11, 14, 15), (12, 14, 15)); c.Set(15, 10 + dy, Pal.White);
        Rows(c, Pal.Mix(s.M, Pal.Hex("f07070"), 0.42f), dy, (13, 13, 14));
        c.Set(17, 14 + dy, Pal.Clear); Rows(c, Pal.Mix(s.X, Pal.Hex("a04048"), 0.4f), dy, (14, 15, 16));
        Extras(c, k, dy, 2);
        if (k.L.Hair == "mohawk") { for (int y = 0; y <= 5; y++) Rows(c, y < 1 ? h.L : h.M, dy, (y, 7, 14)); Rows(c, h.M, dy, (6, 6, 8), (7, 6, 7), (8, 6, 7), (9, 6, 6)); }
        else if (k.L.Hair != "bald")
        {
            Rows(c, h.M, dy, (4, 9, 14), (5, 7, 16), (6, 6, 17), (7, 6, 17), (8, 6, 15), (9, 6, 11), (10, 6, 10), (11, 6, 9), (12, 6, 8), (13, 7, 8));
            Rows(c, h.L, dy, (5, 9, 12), (6, 8, 11), (7, 7, 8));
            Rows(c, h.D, dy, (8, 13, 15), (10, 9, 10), (11, 8, 9), (12, 7, 8), (13, 7, 8));
            Rows(c, s.D, dy, (11, 10, 11), (12, 10, 10));        // the ear
            Rows(c, s.M, dy, (10, 11, 11));
            if (k.L.Hair is "short" or "spiky") Dots(c, h.M, dy, (16, 8), (17, 8), (14, 9));
            if (k.L.Hair is "long" or "braids") Rows(c, h.M, dy, (13, 6, 8), (14, 6, 8), (9, 12, 12));
            if (k.L.Hair == "curly") foreach (int x in new[] { 8, 11, 14 }) { c.Circle(x, 6f + dy, 2.4f, x > 12 ? h.D : h.M); c.Set(x - 1, 5 + dy, h.L); }
            if (k.L.Hair == "braids") for (int y = 13; y <= 21; y++) { int w = y % 3 == 0 ? 2 : 3; for (int i = 0; i < w; i++) c.Set(7 + i, y + dy, y == 20 ? Pal.Hex("f07080") : i == 0 ? h.L : y % 3 == 0 ? h.X : h.M); }
            if (k.L.Hat is "none" or "halo" or "laurel" or "flame" or "crown")
            {
                if (k.L.Hair == "bun") { c.Circle(7, 4f + dy, 3, h.M); Rows(c, h.L, dy, (2, 5, 6), (3, 5, 5)); Rows(c, h.D, dy, (6, 7, 9)); }
                if (k.L.Hair == "spiky") foreach (var (x, y) in new[] { (6, 4), (9, 2), (12, 1), (15, 3) }) { c.Poly(new[] { (x - 2f, y + dy * 1f), (x + 3f, 6f + dy), (x - 1f, 7f + dy) }, h.M); c.Set(x - 1, y + 1 + dy, h.L); }
            }
        }
        // the near arm
        bool bare = k.L.Outfit is "flowers" or "apron" or "plain" or "overalls";
        if (pose == 6) { Rows(c, sh.L, dy, (17, 10, 11)); Rows(c, sh.M, dy, (18, 10, 12), (19, 11, 14)); Rows(c, sh.D, dy, (20, 12, 15)); Rows(c, s.M, dy, (19, 15, 17), (20, 16, 17)); }
        else
        {
            int lean = pose switch { 1 => -1, 3 => 1, _ => 0 };
            for (int y = 17; y <= 23; y++)
            {
                int x = 10 + (int)MathF.Round(lean * (y - 17) * 0.75f), yy = y - (lean != 0 && y > 21 ? 1 : 0);
                bool skin = y >= 22 || bare && y > 19;
                c.Set(x, yy + dy, skin ? s.L : sh.L); c.Set(x + 1, yy + dy, skin ? s.M : sh.M); c.Set(x + 2, yy + dy, skin ? s.D : sh.X);
            }
        }
        Hat(c, k, dy, 2);
        return c;
    }

    // ------------------------------------------------------------------ hats (view: 0 front, 1 back, 2 side)
    static void Hat(Canvas c, Kit k, int dy, int v)
    {
        var h = k.Hat; bool side = v == 2;
        void Dome(int top, Ramp r, int a = 7, int b = 16)
        {
            for (int y = top; y <= 6; y++)
            {
                int cut = y == top ? 3 : y == top + 1 ? 1 : 0;
                for (int x = a + cut; x <= b - cut; x++) c.Set(x, y + dy, x - a < 3 ? r.L : b - x < 2 ? r.D : r.M);
            }
        }
        switch (k.L.Hat)
        {
            case "straw":
            case "bucket":
            {
                bool straw = k.L.Hat == "straw";
                Dome(straw ? 0 : 1, h);
                if (straw) { var band = new Ramp(Pal.Hex("c4573d")); Rows(c, band.M, dy, (5, 7, 16), (4, 7, 16)); Rows(c, band.D, dy, (4, 14, 16), (5, 14, 16)); for (int y = 0; y < 4; y++) for (int x = 8; x < 16; x++) if ((x + y) % 3 == 0 && c.Solid(x, y + dy)) c.Set(x, y + dy, h.D); }
                int o = straw ? 1 : 0;
                Rows(c, h.L, dy, (6, 5 - o, 12)); Rows(c, h.M, dy, (6, 13, 18 + o), (7, 4 - o, 19 + o)); Rows(c, h.D, dy, (8, 5 - o, 18 + o), (7, 17, 19 + o));
                if (!straw) Rows(c, h.D, dy, (5, 7, 16));
                break;
            }
            case "kasa":
                for (int y = 0; y <= 7; y++) { int w = 1 + y * 13 / 8; for (int x = 12 - w; x <= 11 + w; x++) c.Set(x, y + dy, (x * 2 + y) % 5 == 0 ? h.D : x < 11 ? h.L : h.M); }
                Rows(c, h.X, dy, (8, 2, 21)); break;
            case "beanie":
                Dome(1, h); Rows(c, h.L, dy, (6, 6, 17), (7, 6, 17)); for (int x = 7; x <= 17; x += 2) { c.Set(x, 6 + dy, h.D); c.Set(x, 7 + dy, h.D); }
                c.Circle(12, 0.8f + dy, 2, Pal.White); break;
            case "cap":
                Dome(2, h); Rows(c, h.D, dy, (3, 11, 12));
                if (v == 0) { Rows(c, h.D, dy, (7, 6, 17), (8, 7, 16)); Rows(c, h.L, dy, (6, 6, 17)); Rows(c, Pal.White, dy, (4, 11, 12), (5, 11, 12)); }
                else if (v == 1) { Rows(c, h.D, dy, (7, 7, 16)); Rows(c, k.Hair.M, dy, (6, 11, 12)); }
                else { Rows(c, h.M, dy, (6, 6, 17)); Rows(c, h.D, dy, (7, 6, 21)); Rows(c, h.L, dy, (6, 17, 20)); }
                break;
            case "bandana":
                Dome(3, h); Rows(c, h.M, dy, (6, 6, 17), (7, 6, 17)); Rows(c, h.D, dy, (7, 6, 17)); Dots(c, Pal.White, dy, (9, 5), (12, 4), (15, 6), (12, 6), (7, 6));
                if (v == 1) { Rows(c, h.D, dy, (8, 10, 13), (9, 9, 10), (9, 13, 14), (10, 9, 9), (10, 14, 14)); } else if (side) Rows(c, h.D, dy, (8, 4, 6), (9, 3, 5), (10, 3, 4)); break;
            case "captain":
                Rows(c, h.M, dy, (0, 6, 17), (1, 5, 18), (2, 5, 18), (3, 6, 17)); Rows(c, h.L, dy, (0, 7, 11), (1, 6, 9)); Rows(c, h.D, dy, (2, 15, 18), (3, 13, 17));
                Rows(c, Pal.Hex("f0e0a0"), dy, (4, 6, 17), (5, 6, 17)); Rows(c, Pal.Hex("c8a040"), dy, (5, 6, 17));
                if (v == 0) { Rows(c, Pal.Gold, dy, (1, 11, 12), (2, 10, 13), (3, 11, 12)); Rows(c, h.X, dy, (6, 6, 17), (7, 6, 17), (8, 8, 15)); }
                else if (side) Rows(c, h.X, dy, (6, 6, 20), (7, 14, 21)); else Rows(c, h.X, dy, (6, 6, 17)); break;
            case "frog":
                Dome(2, h); Rows(c, h.M, dy, (6, 6, 17), (7, 6, 17)); Rows(c, h.D, dy, (7, 6, 17));
                foreach (int x in side ? new[] { 13 } : new[] { 7, 16 }) { c.Circle(x + 0.5f, 1.5f + dy, 2.2f, h.M); if (v != 1) { c.Circle(x + 0.5f, 1.3f + dy, 1.2f, Pal.White); c.Set(x, 1 + dy, Pal.Outline); } }
                if (v == 0) Rows(c, h.X, dy, (5, 10, 13)); break;
            case "gnome":
                for (int y = -0; y <= 6; y++) { int w = 1 + y, lean = side ? -2 + y / 3 : (6 - y) / 4; Rows(c, h.M, dy, (y, 12 - w + lean, 11 + w + lean)); c.Set(12 - w + lean, y + dy, h.L); c.Set(13 - w + lean, y + dy, h.L); c.Set(11 + w + lean, y + dy, h.D); }
                Rows(c, Pal.White, dy, (7, 5, 18)); Rows(c, Pal.Hex("d8d8e0"), dy, (8, 6, 17)); break;
            case "crown":
                Rows(c, h.M, dy, (3, 7, 16), (4, 7, 16), (5, 7, 16)); Rows(c, h.L, dy, (3, 7, 10)); Rows(c, h.D, dy, (5, 7, 16));
                Dots(c, h.M, dy, (7, 1), (7, 2), (11, 1), (12, 1), (11, 2), (12, 2), (16, 1), (16, 2), (9, 2), (14, 2)); Dots(c, Pal.Hex("e04a5a"), dy, (11, 4), (12, 4)); Dots(c, Pal.Hex("5ab0f0"), dy, (8, 4), (15, 4)); break;
            case "pirate":
                Rows(c, h.M, dy, (1, 9, 14), (2, 6, 17), (3, 4, 19), (4, 3, 20), (5, 3, 20), (6, 5, 18), (7, 6, 17)); Rows(c, h.L, dy, (2, 7, 10), (3, 5, 8)); Rows(c, Pal.Hex("e8c060"), dy, (6, 5, 18));
                if (v != 1) { int x = side ? 14 : 11; Rows(c, Pal.White, dy, (2, x - 1, x + 2), (3, x - 1, x + 2), (4, x, x + 1)); Dots(c, h.X, dy, (x - 0, 3), (x + 1, 3)); } break;
            case "witch":
                for (int y = -0; y <= 5; y++) { int w = 1 + y * 5 / 6, lean = (5 - y) / 2; Rows(c, h.M, dy, (y, 12 - w + lean, 11 + w + lean)); c.Set(12 - w + lean, y + dy, h.L); c.Set(11 + w + lean, y + dy, h.D); }
                Rows(c, Pal.Hex("e8a030"), dy, (5, 7, 16)); Rows(c, h.M, dy, (6, 3, 20), (7, 2, 21)); Rows(c, h.L, dy, (6, 3, 9)); Rows(c, h.D, dy, (8, 4, 19)); break;
            case "laurel":
                Rows(c, h.M, dy, (6, 6, 17)); for (int x = 6; x <= 17; x += 2) { c.Set(x, 5 + dy, h.L); c.Set(x + 1, 7 + dy, h.D); } break;
            case "diver":
                c.Ellipse(12, 9f + dy, 8.2f, 8.4f, h.M); c.Ellipse(9.5f, 5f + dy, 3.5f, 2.4f, h.L); Rows(c, h.D, dy, (15, 8, 17), (14, 15, 18), (13, 17, 19), (16, 8, 15));
                if (v != 1) { float x = side ? 15 : 12; c.Ellipse(x, 10f + dy, side ? 3.6f : 5, 4.2f, h.X); c.Ellipse(x, 10f + dy, side ? 2.6f : 4, 3.2f, Pal.Hex("8ad0e8")); Dots(c, Pal.White, dy, ((int)x - 2, 8), ((int)x - 1, 8), ((int)x - 2, 9)); Dots(c, Pal.Hex("2a2036"), dy, ((int)x - 1, 10), ((int)x - 1, 11), ((int)x + 1, 10), ((int)x + 1, 11)); }
                break;
            case "halo": Rows(c, h.M, dy, (0, 8, 15), (1, 6, 8), (1, 15, 17), (2, 8, 15)); Rows(c, Pal.White, dy, (0, 9, 12)); break;
            case "shark":
                Dome(2, h); Rows(c, h.M, dy, (6, 6, 17), (7, 6, 17)); c.Poly(new[] { (10f, 3f + dy), (14f, -2f + dy), (15f, 3f + dy) }, h.D);
                if (v == 0) { for (int x = 6; x <= 17; x++) c.Set(x, 8 + dy, x % 2 == 0 ? Pal.White : h.X); Dots(c, Pal.Outline, dy, (8, 5), (15, 5)); } else if (side) { Rows(c, h.M, dy, (6, 17, 20), (5, 15, 19)); c.Set(15, 5 + dy, Pal.Outline); for (int x = 14; x <= 20; x++) c.Set(x, 7 + dy, x % 2 == 0 ? Pal.White : h.X); } break;
            case "flame":
                foreach (var (x, y) in new[] { (8, 3), (11, 0), (14, 2), (16, 4) }) c.Poly(new[] { (x * 1f, y + dy * 1f), (x + 3f, 7f + dy), (x - 3f, 7f + dy) }, h.M);
                foreach (var (x, y) in new[] { (9, 5), (12, 3), (14, 5) }) c.Poly(new[] { (x * 1f, y + dy * 1f), (x + 2f, 8f + dy), (x - 2f, 8f + dy) }, Pal.Hex("ffd850")); break;
        }
    }

    public static readonly Dictionary<string, Look> NpcLooks = new()
    {
        ["tobias"] = new Look { Hat = "captain", Hair = "short", HairColor = "e8e8e8", Skin = "e8b890", Shirt = "3a4a78", Pants = "5a4a3a", Outfit = "coat", Extra = "beard" },
        ["pip"] = new Look { Hat = "cap", HatColor = "6fb35a", Hair = "short", HairColor = "c98a3a", Skin = "f6cfa8", Shirt = "f0c05a", Pants = "6b4a3a", Outfit = "overalls", Extra = "freckles" },
        ["marla"] = new Look { Hat = "bandana", HatColor = "e0604a", Hair = "long", HairColor = "3a2a2a", Skin = "e8b890", Shirt = "f4f0e8", Pants = "3a6aa8", Outfit = "apron" },
        ["fen"] = new Look { Hat = "bucket", HatColor = "7a8a4a", Hair = "long", HairColor = "9a9a8a", Skin = "e8c098", Shirt = "8a7a4a", Pants = "4a5a3a", Outfit = "vest", Extra = "glasses" },
        ["nalu"] = new Look { Hat = "none", Hair = "bun", HairColor = "2a1e1a", Skin = "9a6444", Shirt = "ff9ab0", Pants = "e8803a", Outfit = "flowers" },
        ["yuki"] = new Look { Hat = "beanie", HatColor = "9cc8e8", Hair = "long", HairColor = "4a3a5a", Skin = "f4dcc8", Shirt = "8ab4d8", Pants = "4a4a6a", Outfit = "coat" },
        ["cinder"] = new Look { Hat = "bandana", HatColor = "5a4a52", Hair = "spiky", HairColor = "2a2020", Skin = "c98a62", Shirt = "a04a2a", Pants = "3a3030", Outfit = "apron" },
        ["orla"] = new Look { Hat = "none", Hair = "bun", HairColor = "e8e8e8", Skin = "eab48a", Shirt = "5a7ac0", Pants = "3a3a4a", Outfit = "robe", Extra = "glasses" },
        ["moon"] = new Look { Hat = "bucket", HatColor = "3a3a6a", Hair = "long", HairColor = "c8c8f0", Skin = "c8c0e0", Shirt = "2a2a4a", Pants = "1a1a2a", Outfit = "robe" },
        ["nib"] = new Look { Hat = "none", Hair = "spiky", HairColor = "c86a30", Skin = "f6cfa8", Shirt = "e8503a", Pants = "4a6ac0", Outfit = "stripes", Extra = "freckles" },
        ["wren"] = new Look { Hat = "bandana", HatColor = "8a5ab0", Hair = "long", HairColor = "5a3a2a", Skin = "c98a62", Shirt = "f4f0e8", Pants = "6a5a8a", Outfit = "apron" },
        ["bram"] = new Look { Hat = "straw", HatColor = "e0c070", Hair = "short", HairColor = "8a5a3a", Skin = "eab48a", Shirt = "6a9a5a", Pants = "4a6090", Outfit = "overalls", Extra = "beard" },
        ["moss"] = new Look { Hat = "beanie", HatColor = "6a8a4a", Hair = "short", HairColor = "4a3a2a", Skin = "9a6444", Shirt = "c8a060", Pants = "4a4a3a", Outfit = "vest" },
        ["kiki"] = new Look { Hat = "cap", HatColor = "ffd050", Hair = "long", HairColor = "2a1e1a", Skin = "9a6444", Shirt = "5ac8c0", Pants = "f08a5a", Outfit = "stripes" },
        ["sven"] = new Look { Hat = "beanie", HatColor = "e05a4a", Hair = "short", HairColor = "e8c878", Skin = "f4dcc8", Shirt = "4a6a9a", Pants = "3a3a4a", Outfit = "coat", Extra = "beard" },
        ["ash"] = new Look { Hat = "bucket", HatColor = "e8a030", Hair = "short", HairColor = "2a2a2a", Skin = "6e4630", Shirt = "8a8a94", Pants = "5a4a3a", Outfit = "vest" },
        ["lumi"] = new Look { Hat = "none", Hair = "bun", HairColor = "b0a0e8", Skin = "eab48a", Shirt = "6a5ab0", Pants = "3a3a5a", Outfit = "robe" },
        ["gnomeking"] = new Look { Hat = "crown", Hair = "short", HairColor = "f0f0f0", Skin = "f6cfa8", Shirt = "3a7a3a", Pants = "5a3a2a", Outfit = "robe", Extra = "beard" },
        ["hana"] = new Look { Hat = "none", Hair = "bun", HairColor = "2a1e2a", Skin = "f4dcc8", Shirt = "e05a78", Pants = "8a3a5a", Outfit = "kimono" },
        ["taro"] = new Look { Hat = "kasa", HatColor = "d8b878", Hair = "short", HairColor = "3a2a2a", Skin = "eab48a", Shirt = "4a6ab0", Pants = "2a3a5a", Outfit = "kimono", Extra = "beard" },
        ["bones"] = new Look { Hat = "pirate", Hair = "long", HairColor = "d8e0e0", Skin = "a8d8d0", Shirt = "7a3a4a", Pants = "3a3a4a", Outfit = "coat", Extra = "patch" },
        ["willa"] = new Look { Hat = "witch", HatColor = "5a4a8a", Hair = "long", HairColor = "c86a30", Skin = "f4dcc8", Shirt = "5a4a8a", Pants = "2a2440", Outfit = "robe" },
        ["thalia"] = new Look { Hat = "laurel", HatColor = "ffd050", Hair = "curly", HairColor = "3a5ab0", Skin = "c98a62", Shirt = "f4f0e8", Pants = "c8c0b0", Outfit = "robe" },
        ["atlas"] = new Look { Hat = "diver", HatColor = "c89040", Hair = "short", HairColor = "2a2a2a", Skin = "9a6444", Shirt = "c8783a", Pants = "5a4a3a", Outfit = "diver" },
    };

}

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
    /// <summary>"slim", "regular" or "broad": how wide the shoulders and body are.</summary>
    public string Build { get; set; } = "regular";
    /// <summary>"short", "regular" or "tall".</summary>
    public string Height { get; set; } = "regular";

    public static readonly string[] Builds = { "slim", "regular", "broad" }, Heights = { "short", "regular", "tall" };
    /// <summary>How many pixels taller than usual (tall +2, short -2), for things held at hand height.</summary>
    public int Lift => Height switch { "tall" => 2, "short" => -2, _ => 0 };

    public Look Clone() => (Look)MemberwiseClone();
    public string Key => $"{Hat}|{Hair}|{HatColor}|{HairColor}|{Skin}|{Shirt}|{Pants}|{Outfit}|{Extra}|{Build}|{Height}";
}

/// <summary>
/// Paints 24x36 character sheets from a Look: 4 directions, and 14 poses each
/// (0 standing, 1-4 walking, 5 breathing in, 6 arms forward with a rod, 7 sitting, 8-9 rowing, 10 sitting with a rod,
/// 11 arms in the air, 12-13 working with one hand).
/// </summary>
public static class People
{
    public const int CW = 24, CH = 36, Foot = 34, Poses = 14;
    /// <summary>Spare rows above each frame of the sheet, so tall anglers have room for their hats.</summary>
    public const int Pad = 4, FH = CH + Pad;
    /// <summary>Where the top of the head starts on someone's sheet (for portraits).</summary>
    public static int HeadY(Look look) => Pad - (look?.Lift ?? 0);
    public const int Sit = 7, Row = 8, SitRod = 10, Cheer = 11, Work = 12;

    static readonly Dictionary<string, Texture2D> cache = new();

    public static Texture2D Sheet(Look look, bool kid = false)
    {
        string key = kid ? look.Key + "|kid" : look.Key;
        if (!cache.TryGetValue(key, out var t)) cache[key] = t = BuildSheet(look, kid).ToTexture();
        return t;
    }

    /// <summary>Draws someone standing with their feet at (x, y). rows: how much of them shows, from the top.</summary>
    /// <summary>
    /// Which row of the sheet: the four straight views, then the diagonals (lean -1 or 1 while facing up or down):
    /// 4 down-right, 5 up-right, 6 down-left, 7 up-left.
    /// </summary>
    public static int SheetRow(Dir dir, int lean) => lean == 0 || dir is Dir.Left or Dir.Right ? (int)dir : (dir == Dir.Down ? 4 : 5) + (lean < 0 ? 2 : 0);

    public static void Draw(Look look, Dir dir, int pose, float x, float y, int rows = CH, Color? tint = null, bool kid = false, int lean = 0) =>
        Raylib.DrawTextureRec(Sheet(look, kid), new Rectangle(pose * CW, SheetRow(dir, lean) * FH, CW, rows + Pad), new System.Numerics.Vector2(MathF.Floor(x) - CW / 2, MathF.Floor(y) - Foot - Pad), tint ?? Color.White);

    public static void DrawIn(Look look, Dir dir, int pose, Rectangle dst, int rows = CH, Color? tint = null, int lean = 0)
    {
        float k = dst.Height / rows;        // the spare rows on top go above the box, so everyone keeps their size
        Raylib.DrawTexturePro(Sheet(look), new Rectangle(pose * CW, SheetRow(dir, lean) * FH, CW, rows + Pad), new Rectangle(dst.X, dst.Y - Pad * k, dst.Width, dst.Height + Pad * k), System.Numerics.Vector2.Zero, 0, tint ?? Color.White);
    }

    public static Color FixedHatColor(string hat, Color chosen) => hat switch
    {
        "captain" => Pal.Hex("2f3e66"), "frog" => Pal.Hex("6ac05a"), "gnome" => Pal.Hex("e04a4a"), "crown" => Pal.Hex("ffcd50"), "pirate" => Pal.Hex("33304a"),
        "laurel" => Pal.Hex("ffd050"), "diver" => Pal.Hex("d09a48"), "halo" => Pal.Hex("fff0a0"), "cat" => Pal.Hex("4a4258"), "shark" => Pal.Hex("7a98b8"), "flame" => Pal.Hex("ff7a30"), _ => chosen,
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

    public static Canvas BuildSheet(Look look, bool kid = false)
    {
        var k = new Kit
        {
            L = look, Hair = new(Pal.Hex(look.HairColor)), Skin = new(Pal.Hex(look.Skin)), Shirt = new(Pal.Hex(look.Shirt)), Pants = new(Pal.Hex(look.Pants)),
            Hat = new(FixedHatColor(look.Hat, Pal.Hex(look.HatColor))),
        };
        var sheet = new Canvas(CW * Poses, FH * 8);
        for (int dir = 0; dir < 8; dir++)
            for (int pose = 0; pose < Poses; pose++)
            {
                // 0 front, 1 back, 2-3 sides, then three-quarter views: 4 and 6 front, 5 and 7 back (6 and 7 mirrored)
                var c = dir switch { 0 => Front(k, pose), 1 => Back(k, pose), 2 or 3 => Side(k, pose), 4 or 6 => Front(k, pose, true), _ => Back(k, pose, true) };
                c = Widen(c, pose, look.Build);
                if (kid) c = Shorter(c, pose);
                var tall = new Canvas(CW, FH); tall.Blit(c, 0, Pad, false);
                c = kid ? tall : Stretch(tall, pose, look.Height);
                c = c.Outlined(Pal.Outline);
                if (dir is 3 or 6 or 7) c = c.FlipH();
                sheet.Blit(c, pose * CW, dir * FH, false);
            }
        return sheet;
    }

    /// <summary>
    /// Body types, made from the regular sprite so every outfit fits them: a broad body pushes each half of the torso
    /// and arms one pixel out, a slim one pulls them in; tall doubles two rows of the legs, short leaves two out.
    /// </summary>
    static Canvas Widen(Canvas c, int pose, string build)
    {
        int body = Bob(pose);
        if (build is not null and not "regular")
        {
            var o = new Canvas(CW, CH);
            for (int y = 0; y < CH; y++)
                for (int x = 0; x < CW; x++)
                {
                    bool torso = y >= 16 + body && y <= 24 + body;
                    int from = !torso ? x : build == "broad" ? (x <= 10 ? x + 1 : x >= 13 ? x - 1 : x) : (x <= 11 ? x - 1 : x + 1);
                    o.Set(x, y, from is >= 0 and < CW ? c.Get(from, y) : Pal.Clear);
                }
            c = o;
        }
        return c;
    }

    /// <summary>Tall doubles two rows of the legs and short leaves two out; works on a padded frame (FH rows).</summary>
    static Canvas Stretch(Canvas c, int pose, string height)
    {
        int body = Bob(pose);
        if (height is not null and not "regular")
        {
            var rows = Sits(pose) ? new[] { 20 + body + Pad } : new[] { 27 + Pad, 30 + Pad };
            var o = new Canvas(CW, FH);
            int to = FH - 1;
            for (int y = FH - 1; y >= 0 && to >= 0; y--)
            {
                bool listed = rows.Contains(y);
                if (listed && height == "short") continue;
                for (int x = 0; x < CW; x++) o.Set(x, to, c.Get(x, y));
                to--;
                if (listed && height == "tall" && to >= 0) { for (int x = 0; x < CW; x++) o.Set(x, to, c.Get(x, y)); to--; }
            }
            c = o;
        }
        return c;
    }

    /// <summary>Children: the same head on a smaller body. Whole rows are left out, so the pixels stay square.</summary>
    static Canvas Shorter(Canvas c, int pose)
    {
        int body = Bob(pose);
        var skip = Sits(pose) ? new[] { 19 + body, 21 + body } : new[] { 19 + body, 21 + body, 26, 28, 30 };
        var o = new Canvas(CW, CH);
        int to = CH - 1;
        for (int y = CH - 1; y >= 0 && to >= 0; y--) { if (skip.Contains(y)) continue; for (int x = 0; x < CW; x++) o.Set(x, to, c.Get(x, y)); to--; }
        return o;
    }

    static bool Sits(int pose) => pose is >= 7 and <= 10;

    /// <summary>How far the upper body sits down or up in a pose.</summary>
    static int Bob(int pose) => pose switch { 2 or 4 or 11 => -1, 5 or 13 => 1, 7 or 8 or 9 or 10 => 8, _ => 0 };

    // ------------------------------------------------------------------ legs and body, seen from the front or the back
    static Ramp Boots(Kit k) => k.L.Outfit == "diver" ? new Ramp(Pal.Hex("8a8a98")) : k.Boot;

    static void LegsFB(Canvas c, Kit k, int pose, bool back)
    {
        bool robe = k.L.Outfit is "robe" or "kimono";
        var cl = k.Shirt; var b = Boots(k);
        if (Sits(pose))
        {
            // sitting: from behind a seat and nothing more, from the front two knees and a pair of boots
            var q = robe ? cl : k.Pants;
            if (back) { Rows(c, q.M, 0, (31, 7, 16), (32, 6, 17), (33, 7, 16)); Rows(c, q.L, 0, (32, 6, 8)); Rows(c, q.D, 0, (32, 14, 17), (33, 8, 16)); return; }
            for (int s = 0; s < 2; s++)
            {
                int x = s == 0 ? 7 : 13;
                Rows(c, q.M, 0, (29, x, x + 3), (30, x - (s == 0 ? 1 : 0), x + (s == 0 ? 3 : 4)), (31, x - (s == 0 ? 1 : 0), x + (s == 0 ? 3 : 4))); Rows(c, q.L, 0, (29, x, x + 2), (30, x, x + 1)); Rows(c, q.D, 0, (31, x + 2, x + 3));
                Rows(c, b.M, 0, (32, x, x + 2), (33, x, x + 2)); c.Set(x, 32, b.L); c.Set(x + 2, 33, b.D);
            }
            Rows(c, q.X, 0, (29, 11, 12), (30, 11, 12), (31, 11, 12));
            return;
        }
        for (int s = 0; s < 2; s++)
        {
            int x = s == 0 ? 8 : 13;
            bool up = pose == (s == 0 ? 1 : 3), fwd = pose == (s == 0 ? 3 : 1);
            int foot = up ? 31 : 33, top = 24;
            for (int y = top; y <= foot - 2; y++) { c.Set(x, y, s == 0 ? k.Pants.L : k.Pants.M); c.Set(x + 1, y, k.Pants.M); c.Set(x + 2, y, k.Pants.D); }
            if (s == 0) Rows(c, k.Pants.M, 0, (24, 11, 11)); else { c.Set(12, 24, k.Pants.D); c.Set(13, 25, k.Pants.D); }
            Rows(c, b.M, 0, (foot - 2, x, x + 2), (foot - 1, x, x + 2), (foot, x, x + 2));
            Rows(c, b.L, 0, (foot - 2, x, x + 2)); c.Set(x + 2, foot - 1, b.D); c.Set(x + 2, foot, b.D);
            if (fwd) c.Set(x + 1, foot, b.L);
        }
        if (!robe) return;
        for (int y = 23; y <= 31; y++)
        {
            int w = 4 + (y - 22) / 4, sw = pose is 1 ? -1 : pose is 3 ? 1 : 0;
            int a = 12 - w + (y > 28 ? sw : 0), b2 = 11 + w + (y > 28 ? sw : 0);
            for (int x = a; x <= b2; x++) c.Set(x, y, x == a ? cl.L : x > b2 - 2 ? cl.D : (x + y / 3) % 5 == 0 && y > 25 ? cl.D : cl.M);
        }
        Rows(c, k.L.Outfit == "kimono" ? k.Pants.L : Pal.Hex("e8c060"), 0, (31, pose == 1 ? 5 : 6, pose == 3 ? 18 : 17));
    }

    static bool Bare(Kit k) => k.L.Outfit is "flowers" or "apron" or "plain" or "overalls";

    static void ArmsFB(Canvas c, Kit k, int pose, int dy, bool back)
    {
        bool bare = Bare(k), wide = k.L.Outfit is "robe" or "kimono";
        var sl = k.Shirt; var sk = k.Skin;
        for (int s = 0; s < 2; s++)
        {
            int X(int i) => s == 0 ? i : 23 - i;                // i counts inwards from their right side
            void P(int i, int y, int part, bool skin) { var r = skin ? sk : sl; c.Set(X(i), y + dy, (s == 0 ? part : 2 - part) switch { 0 => r.L, 1 => r.M, _ => r.D }); }
            bool front = pose is 6 or 10, rowing = pose is 8 or 9, up = pose == 11 || pose == 12 && s == 1, low = pose == 13 && s == 1;
            P(7, 17, 1, false); P(6, 18, 0, false); P(7, 18, 1, false);
            if (up)
            {
                foreach (var (i, y) in new[] { (6, 17), (5, 16), (5, 17), (4, 15), (4, 16), (4, 14), (3, 14), (3, 13), (4, 13) }) P(i, y, i < 5 ? 0 : 1, false);
                foreach (var (i, y) in new[] { (3, 12), (4, 12), (3, 11), (4, 11) }) P(i, y, i == 3 ? 0 : 1, true);
                continue;
            }
            if (front || rowing || low)
            {
                int reach = pose == 9 ? 1 : 0;
                for (int y = 19; y <= 20; y++) { P(6, y, 0, bare && y > 19); P(7, y, 1, bare && y > 19); }
                if (back) { P(6, 21, 1, bare); continue; }
                for (int i = 6; i <= 8; i++) P(i, 21 - reach, 0, bare); for (int i = 7; i <= 9; i++) P(i, 22 - reach, 1, bare || i == 9);
                P(9, 21 - reach, 0, true); P(10, 21 - reach, 0, true); P(10, 22 - reach, 1, true);
                continue;
            }
            int swing = pose == 1 ? (s == 0 ? 1 : -1) : pose == 3 ? (s == 0 ? -1 : 1) : 0, end = 24 + (Sits(pose) ? -1 : Math.Min(0, swing)), at = swing < 0 ? 6 : 5;
            for (int y = 19; y <= end; y++)
            {
                int i = y < 21 ? 6 : at; bool hand = y >= end - 1, skin = hand || bare && y > 19;
                P(i, y, 0, skin); P(i + 1, y, 1, skin);
                if (wide && y is > 19 and < 23) P(i - 1, y, 0, false);
                if (!bare && y == end - 2) { P(i, y, 1, false); P(i + 1, y, 2, false); }
            }
        }
    }

    static (int a, int b) Waist(Kit k, int y, bool side)
    {
        bool slim = k.L.Outfit is not ("robe" or "kimono" or "hoodie" or "diver" or "coat" or "knight");
        if (side) return y switch { 16 => (10, 13), 17 => (9, 14), 21 or 22 when slim => (9, 13), _ => (8, 14) };
        return y switch { 16 => (9, 14), 21 or 22 when slim && k.L.Outfit is not ("overalls" or "apron") => (9, 14), _ => (8, 15) };
    }

    /// <summary>Cuts the clothes to the shape of a body, and lights them from the left.</summary>
    static void Wear(Canvas c, Canvas cloth, Kit k, int dy, bool side)
    {
        for (int y = 16; y <= 24; y++)
        {
            var (a, b) = Waist(k, y, side);
            for (int x = a; x <= b; x++)
            {
                var q = cloth.Get(x, y); if (q.A == 0) q = k.Pants.M;
                c.Set(x, y + dy, x == a ? Pal.Mix(q, Pal.Hex("fff6d8"), 0.22f) : x >= b - 1 ? Pal.Mix(Pal.Shade(q, x == b ? 0.74f : 0.88f), Pal.Hex("3a2a68"), 0.08f) : q);
            }
        }
    }

    static void TorsoFB(Canvas body, Kit k, int at, bool back)
    {
        var s = k.Shirt; string o = k.L.Outfit;
        var c = new Canvas(CW, CH); const int dy = 0;
        for (int y = 16; y <= 23; y++) Rows(c, s.M, dy, (y, 7, 16));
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
        Wear(body, c, k, at, false);
    }

    // ------------------------------------------------------------------ heads
    static readonly (int, int, int)[] HeadRows = { (5, 9, 14), (6, 7, 16), (7, 6, 17), (8, 6, 17), (9, 6, 17), (10, 6, 17), (11, 6, 17), (12, 6, 17), (13, 7, 16), (14, 8, 15), (15, 10, 13) };

    static Canvas Front(Kit k, int pose, bool turned = false)
    {
        var c = new Canvas(CW, CH);
        int dy = Bob(pose);
        if (k.L.Hair is "long" or "braids" or "curly" or "ponytail") BackHair(c, k, dy, true);
        if (!Sits(pose)) LegsFB(c, k, pose, false);
        TorsoFB(c, k, dy, false);
        if (Sits(pose)) LegsFB(c, k, pose, false);
        ArmsFB(c, k, pose, dy, false);
        var s = k.Skin;
        Rows(c, s.M, dy, HeadRows);
        Rows(c, s.D, dy, (14, 13, 15), (15, 11, 13), (13, 16, 16), (12, 17, 17), (11, 17, 17), (10, 17, 17));
        Rows(c, s.L, dy, (12, 7, 8), (9, 7, 9));
        // eyes with a glint, cheeks and a small smile. Turned three-quarters (to our right), the whole face slides
        // one pixel that way, glasses and beard with it, and stays on the head
        var eye = Pal.Hex("2a2036");
        var blush = Pal.Mix(s.M, Pal.Hex("f07070"), 0.42f);
        var face = new Canvas(CW, CH);
        foreach (int x in new[] { 8, 14 }) { Rows(face, eye, dy, (10, x, x + 1), (11, x, x + 1), (12, x, x + 1)); face.Set(x, 10 + dy, Pal.White); face.Set(x + 1, 12 + dy, Pal.Mix(eye, Pal.Hex("8a6ab0"), 0.6f)); }
        if (turned) Rows(face, blush, dy, (13, 7, 8), (13, 15, 15)); else Rows(face, blush, dy, (13, 7, 8), (13, 15, 16));
        Rows(face, Pal.Mix(s.X, Pal.Hex("a04048"), 0.4f), dy, (14, 11, 12));
        Extras(face, k, dy, 0);
        int fx = turned ? 1 : 0;
        for (int y = 0; y < CH; y++) for (int x = 0; x < CW; x++)
        {
            var col = face.Get(x, y);
            if (col.A > 0 && (c.Solid(x + fx, y) || fx == 0)) c.Set(x + fx, y, col);
        }
        // turned, the far side of the face is in shade
        if (turned) Rows(c, s.D, dy, (11, 7, 7), (12, 7, 7), (13, 8, 8));
        FrontHair(c, k, dy);
        Hat(c, k, dy, 0);
        return c;
    }

    static Canvas Back(Kit k, int pose, bool turned = false)
    {
        var c = new Canvas(CW, CH);
        int dy = Bob(pose);
        LegsFB(c, k, pose, true);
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
        Crown(c, k, dy, true);
        if (k.L.Hair is "long" or "braids" or "curly" or "ponytail") BackHair(c, k, dy, false);
        TopHair(c, k, dy);
        if (turned && k.L.Hair is not ("long" or "braids" or "curly" or "ponytail")) Cheek(c, k, dy);
        Hat(c, k, dy, 1);
        return c;
    }

    /// <summary>Walking away and to one side, a sliver of cheek and ear shows past the hair.</summary>
    static void Cheek(Canvas c, Kit k, int dy)
    {
        var s = k.Skin;
        Rows(c, s.M, dy, (12, 17, 17), (13, 16, 17));
        Rows(c, s.D, dy, (14, 15, 15));
        c.Set(17, 11 + dy, k.Hair.D);
    }

    /// <summary>The hair that hangs down behind the shoulders.</summary>
    static void BackHair(Canvas c, Kit k, int dy, bool front)
    {
        var h = k.Hair;
        switch (k.L.Hair)
        {
            case "long":
                // falls past the shoulders and ends in uneven tips
                for (int y = 7; y <= 21; y++)
                    for (int x = 5; x <= 18; x++)
                    {
                        int tip = 18 + (x * 7 % 3) + (x is > 7 and < 16 ? 1 : 0), side = y > 14 ? 1 : 0;
                        if (y > tip || x < 5 + side - (y is > 8 and < 13 ? 1 : 0) || x > 18 - side || front && x is > 7 and < 16) continue;
                        c.Set(x, y + dy, x < 7 + side ? h.L : x > 15 ? h.D : (x * 3 + y / 4) % 5 == 0 ? h.D : (x + y / 5) % 7 == 1 ? h.L : h.M);
                    }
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

    static bool Covered(Kit k) => k.L.Hat is not ("none" or "halo" or "laurel" or "flame" or "crown" or "cat");

    /// <summary>The round of the hair over the head: soft at the edges, with a band of light and a few strands.</summary>
    static void Crown(Canvas c, Kit k, int dy, bool back)
    {
        var h = k.Hair;
        if (Covered(k)) Rows(c, h.M, dy, (6, 6, 17), (7, 6, 17), (8, 5, 18));
        else
        {
            Rows(c, h.M, dy, (3, 9, 14), (4, 7, 16), (5, 6, 17), (6, 5, 18), (7, 5, 18), (8, 5, 18));
            Rows(c, h.L, dy, (4, 8, 12), (5, 7, 9), (5, 11, 13), (6, 6, 7), (6, 12, 13)); c.Set(10, 5 + dy, h.M);
            Rows(c, h.D, dy, (4, 15, 16), (5, 16, 17), (6, 16, 18), (7, 16, 18), (8, 17, 18)); Dots(c, h.D, dy, (9, 7), (10, 6), (14, 6), (13, 7));
        }
        if (!back) return;
        Rows(c, h.M, dy, (9, 5, 18), (10, 5, 18), (11, 5, 18), (12, 6, 17), (13, 6, 17), (14, 8, 15));
        Rows(c, h.L, dy, (9, 6, 7), (10, 5, 6), (8, 7, 8));
        Rows(c, h.D, dy, (9, 16, 18), (10, 16, 18), (11, 15, 18), (12, 14, 17), (13, 13, 17), (14, 9, 15)); Dots(c, h.D, dy, (8, 12), (8, 13), (11, 11), (11, 12), (12, 13)); Dots(c, h.X, dy, (10, 14), (13, 14), (15, 13));
    }

    static void TopHair(Canvas c, Kit k, int dy)
    {
        var h = k.Hair;
        if (Covered(k)) return;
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
        Crown(c, k, dy, false);
        // the fringe, in locks, with its shadow on the forehead
        void Lock(int x, int y0, int y1, Color col) { for (int y = y0; y <= y1; y++) c.Set(x, y + dy, col); }
        Rows(c, k.Skin.D, dy, (9, 8, 15));
        switch (k.L.Hair)
        {
            case "short":       // swept to one side
                Rows(c, h.M, dy, (9, 5, 12), (9, 16, 18), (10, 5, 7), (10, 9, 10), (10, 17, 18), (11, 5, 5), (11, 18, 18)); Rows(c, h.L, dy, (8, 7, 8), (9, 6, 7)); Dots(c, h.D, dy, (11, 8), (12, 9), (10, 10), (8, 9), (17, 10), (18, 9), (18, 11), (14, 8)); break;
            case "spiky":
                foreach (var (x, y) in new[] { (5, 11), (6, 10), (8, 10), (9, 9), (11, 10), (12, 9), (14, 10), (15, 9), (17, 10), (18, 11) }) Lock(x, 8, y, x > 13 ? h.D : h.M); Dots(c, h.L, dy, (8, 8), (11, 8), (5, 8)); break;
            case "bun":         // combed back
                Rows(c, k.Skin.M, dy, (9, 7, 16)); Rows(c, k.Skin.D, dy, (8, 9, 14)); Rows(c, h.D, dy, (7, 9, 14)); Rows(c, h.M, dy, (9, 5, 6), (9, 17, 18), (10, 5, 5), (10, 18, 18), (11, 5, 5), (11, 18, 18)); break;
            case "curly":
                foreach (int x in new[] { 6, 9, 12, 15, 18 }) { c.Circle(x, 8.5f + dy, 1.9f, x > 12 ? h.D : h.M); c.Set(x - 1, 8 + dy, h.L); } break;
            default:            // long, braids, ponytail: parted in the middle
                Rows(c, h.M, dy, (9, 5, 9), (9, 14, 18), (10, 5, 7), (10, 16, 18), (11, 5, 6), (11, 17, 18), (12, 5, 6), (12, 17, 18), (13, 5, 5), (13, 18, 18)); Rows(c, k.Skin.D, dy, (8, 11, 12), (9, 10, 13));
                Dots(c, h.D, dy, (11, 4), (11, 5), (11, 6), (11, 7), (12, 7), (9, 9), (14, 9), (16, 10), (18, 9), (18, 10), (18, 11), (18, 12), (18, 13)); Dots(c, h.L, dy, (6, 9), (5, 10), (5, 11)); break;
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
        bool sits = Sits(pose), robe = k.L.Outfit is "robe" or "kimono";
        // the far arm
        if (pose == 1) { Rows(c, sh.X, dy, (18, 13, 14), (19, 14, 15), (20, 15, 16), (21, 15, 16)); Rows(c, s.D, dy, (22, 16, 17), (23, 16, 17)); }
        else if (pose == 3) { Rows(c, sh.X, dy, (18, 8, 9), (19, 7, 8), (20, 6, 7), (21, 6, 7)); Rows(c, s.D, dy, (22, 5, 6), (23, 5, 6)); }
        else if (pose is 8 or 9) { int r = pose == 8 ? 2 : -1; Rows(c, sh.X, dy, (19, 13, 14 + r), (20, 14 + r, 15 + r)); Rows(c, s.D, dy, (20, 16 + r, 17 + r)); }
        // legs: (x at the foot, how high it's lifted) for the far one, then the near one
        var (fx, fl, nx, nl) = pose switch { 1 => (5, 2, 14, 0), 2 => (8, 3, 10, 0), 3 => (14, 0, 5, 2), 4 => (10, 0, 8, 3), _ => (11, 0, 9, 0) };
        void Leg(int x, int lift, Ramp p, bool far)
        {
            var b = Boots(k);
            int foot = 33 - lift;
            for (int y = 24; y <= foot - 2; y++)
            {
                int at = (int)MathF.Round(10 + (x - 10) * (y - 23) / (float)(foot - 24));
                c.Set(at, y, far ? p.D : p.L); c.Set(at + 1, y, far ? p.D : p.M); c.Set(at + 2, y, far ? p.X : p.D);
            }
            Rows(c, far ? b.D : b.M, 0, (foot - 2, x, x + 2), (foot - 1, x, x + 2), (foot, x, x + 3));
            if (!far) { Rows(c, b.L, 0, (foot - 2, x, x + 1)); c.Set(x + 3, foot, b.L); c.Set(x, foot - 1, b.L); }
        }
        void SitLegs()
        {
            var q = robe ? sh : k.Pants; var b = Boots(k);
            Rows(c, q.M, 0, (29, 9, 16), (30, 8, 17), (31, 8, 18), (32, 9, 18)); Rows(c, q.L, 0, (29, 10, 15)); Rows(c, q.D, 0, (31, 8, 14), (32, 9, 15), (30, 8, 9));
            Rows(c, b.M, 0, (32, 16, 18), (33, 16, 19)); Rows(c, b.L, 0, (32, 16, 17)); c.Set(19, 33, b.L);
        }
        if (!sits) { Leg(fx, fl, k.Pants, true); Leg(nx, nl, k.Pants, false); }
        if (robe && !sits)
        {
            int sw = pose is 1 or 3 ? 1 : 0;
            for (int y = 23; y <= 31; y++) { int a = 8 - (y - 23) / 4 - (y > 28 ? sw : 0), b = 14 + (y - 23) / 4 + (y > 28 ? sw : 0); for (int x = a; x <= b; x++) c.Set(x, y, x == a ? sh.L : x > b - 2 ? sh.D : (x + y / 3) % 5 == 0 && y > 25 ? sh.D : sh.M); }
            Rows(c, k.L.Outfit == "kimono" ? k.Pants.L : Pal.Hex("e8c060"), 0, (31, 6 - sw, 16 + sw));
        }
        var body = c; int up = dy; c = new Canvas(CW, CH); dy = 0;
        // body
        for (int y = 16; y <= 23; y++) Rows(c, sh.M, dy, (y, 7, 15));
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
        var cloth = c; c = body; dy = up;
        if (k.L.Outfit == "kimono") Rows(c, k.Pants.L, dy, (19, 6, 7), (20, 5, 7), (21, 6, 7));
        if (k.L.Outfit == "diver") for (int y = 17; y <= 22; y++) Rows(c, Pal.Hex(y % 3 == 0 ? "a87030" : "c89040"), dy, (y, 5, 7));
        if (k.L.Outfit == "hoodie") Rows(c, sh.D, dy, (16, 7, 9), (17, 7, 8), (18, 7, 8));
        Wear(c, cloth, k, dy, true);
        if (sits) SitLegs();
        // head
        Rows(c, s.M, dy, (5, 9, 14), (6, 7, 16), (7, 6, 17), (8, 6, 17), (9, 6, 17), (10, 6, 17), (11, 6, 18), (12, 6, 18), (13, 7, 17), (14, 9, 16), (15, 10, 14));
        Rows(c, s.D, dy, (14, 9, 12), (15, 10, 13), (13, 8, 10), (9, 12, 16));
        var eye = Pal.Hex("2a2036");
        Rows(c, eye, dy, (10, 14, 15), (11, 14, 15), (12, 14, 15)); c.Set(15, 10 + dy, Pal.White);
        Rows(c, Pal.Mix(s.M, Pal.Hex("f07070"), 0.42f), dy, (13, 13, 14));
        c.Set(17, 14 + dy, Pal.Clear); Rows(c, Pal.Mix(s.X, Pal.Hex("a04048"), 0.4f), dy, (14, 15, 16));
        Extras(c, k, dy, 2);
        if (k.L.Hair == "mohawk") { if (!Covered(k)) for (int y = 0; y <= 5; y++) Rows(c, y < 1 ? h.L : h.M, dy, (y, 7, 14)); Rows(c, h.M, dy, (6, 6, 8), (7, 6, 7), (8, 6, 7), (9, 6, 6)); }
        else if (k.L.Hair != "bald")
        {
            if (Covered(k)) Rows(c, h.M, dy, (6, 6, 17), (7, 5, 17));
            else { Rows(c, h.M, dy, (3, 9, 14), (4, 7, 16), (5, 6, 17), (6, 5, 18), (7, 5, 18)); Rows(c, h.L, dy, (4, 8, 12), (5, 7, 9), (5, 11, 13), (6, 6, 7), (6, 13, 14)); Rows(c, h.D, dy, (4, 15, 16), (5, 16, 17), (6, 17, 18), (7, 16, 18)); Dots(c, h.D, dy, (10, 6), (9, 7)); }
            Rows(c, h.M, dy, (8, 5, 16), (9, 5, 12), (10, 5, 10), (11, 5, 9), (12, 5, 8), (13, 6, 8), (14, 7, 8));
            Rows(c, h.L, dy, (8, 6, 7), (9, 5, 6), (10, 5, 5));
            Rows(c, h.D, dy, (8, 14, 16), (10, 9, 10), (11, 8, 9), (12, 7, 8), (13, 6, 8), (14, 7, 8)); Dots(c, h.D, dy, (8, 9), (7, 10), (11, 9));
            Rows(c, s.D, dy, (11, 10, 11), (12, 10, 10));        // the ear
            Rows(c, s.M, dy, (10, 11, 11));
            if (k.L.Hair is "short" or "spiky") Dots(c, h.M, dy, (17, 8), (18, 8), (14, 9), (15, 9), (17, 9));
            if (k.L.Hair is "long" or "braids") Rows(c, h.M, dy, (13, 6, 8), (14, 6, 8), (9, 12, 12));
            if (k.L.Hair == "curly") foreach (int x in new[] { 8, 11, 14 }) { c.Circle(x, 6f + dy, 2.4f, x > 12 ? h.D : h.M); c.Set(x - 1, 5 + dy, h.L); }
            if (k.L.Hair == "braids") for (int y = 13; y <= 21; y++) { int w = y % 3 == 0 ? 2 : 3; for (int i = 0; i < w; i++) c.Set(7 + i, y + dy, y == 20 ? Pal.Hex("f07080") : i == 0 ? h.L : y % 3 == 0 ? h.X : h.M); }
            if (k.L.Hat is "none" or "halo" or "laurel" or "flame" or "crown" or "cat")
            {
                if (k.L.Hair == "bun") { c.Circle(7, 4f + dy, 3, h.M); Rows(c, h.L, dy, (2, 5, 6), (3, 5, 5)); Rows(c, h.D, dy, (6, 7, 9)); }
                if (k.L.Hair == "spiky") foreach (var (x, y) in new[] { (6, 4), (9, 2), (12, 1), (15, 3) }) { c.Poly(new[] { (x - 2f, y + dy * 1f), (x + 3f, 6f + dy), (x - 1f, 7f + dy) }, h.M); c.Set(x - 1, y + 1 + dy, h.L); }
            }
        }
        // the near arm
        bool bare = Bare(k);
        if (pose is 6 or 10 or 13) { Rows(c, sh.L, dy, (17, 10, 11)); Rows(c, sh.M, dy, (18, 10, 12), (19, 11, 14)); Rows(c, sh.D, dy, (20, 12, 15)); Rows(c, s.M, dy, (19, 15, 17), (20, 16, 17)); c.Set(15, 19 + dy, s.L); }
        else if (pose is 8 or 9) { int r = pose == 8 ? 2 : -1; Rows(c, sh.L, dy, (17, 10, 11)); Rows(c, sh.M, dy, (18, 10, 12), (19, 11, 13 + r), (20, 12 + r, 14 + r)); Rows(c, s.M, dy, (19, 14 + r, 15 + r), (20, 15 + r, 16 + r)); }
        else if (pose is 11 or 12) { Rows(c, sh.L, dy, (18, 10, 11), (17, 11, 12), (16, 12, 13), (15, 13, 14), (14, 14, 14)); Rows(c, sh.M, dy, (18, 12, 12), (17, 13, 13), (16, 14, 14), (15, 15, 15), (14, 15, 16)); Rows(c, s.M, dy, (12, 16, 17), (13, 15, 17)); }
        else
        {
            int lean = pose switch { 1 => -1, 3 => 1, _ => 0 };
            for (int y = 17; y <= 24; y++)
            {
                int x = 10 + (int)MathF.Round(lean * (y - 17) * 0.7f), yy = y - (lean != 0 && y > 22 ? 1 : 0);
                bool skin = y >= 23 || bare && y > 19;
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
            case "cat":
                // a black band with two ears on it: the hair shows underneath
                foreach (int x in side ? new[] { 11 } : new[] { 7, 14 })
                {
                    Rows(c, h.M, dy, (0, x + 1, x + 1), (1, x, x + 2), (2, x, x + 3), (3, x, x + 3)); Rows(c, h.L, dy, (1, x, x), (2, x, x));
                    if (v != 1) Rows(c, Pal.Hex("ffa0b4"), dy, (2, x + 1, x + 2), (3, x + 1, x + 2));
                }
                Rows(c, h.D, dy, (4, 7, 16)); break;
            case "flame":
                foreach (var (x, y) in new[] { (8, 3), (11, 0), (14, 2), (16, 4) }) c.Poly(new[] { (x * 1f, y + dy * 1f), (x + 3f, 7f + dy), (x - 3f, 7f + dy) }, h.M);
                foreach (var (x, y) in new[] { (9, 5), (12, 3), (14, 5) }) c.Poly(new[] { (x * 1f, y + dy * 1f), (x + 2f, 8f + dy), (x - 2f, 8f + dy) }, Pal.Hex("ffd850")); break;
        }
    }

    public static readonly Dictionary<string, Look> NpcLooks = new()
    {
        ["tobias"] = new Look { Hat = "captain", Hair = "short", HairColor = "e8e8e8", Skin = "e8b890", Shirt = "3a4a78", Pants = "5a4a3a", Outfit = "coat", Extra = "beard", Build = "broad" },
        ["pip"] = new Look { Hat = "cap", HatColor = "6fb35a", Hair = "short", HairColor = "c98a3a", Skin = "f6cfa8", Shirt = "f0c05a", Pants = "6b4a3a", Outfit = "overalls", Extra = "freckles", Height = "short" },
        ["marla"] = new Look { Hat = "bandana", HatColor = "e0604a", Hair = "long", HairColor = "3a2a2a", Skin = "e8b890", Shirt = "f4f0e8", Pants = "3a6aa8", Outfit = "apron", Build = "broad" },
        ["fen"] = new Look { Hat = "bucket", HatColor = "7a8a4a", Hair = "long", HairColor = "9a9a8a", Skin = "e8c098", Shirt = "8a7a4a", Pants = "4a5a3a", Outfit = "vest", Extra = "glasses" },
        ["nalu"] = new Look { Hat = "none", Hair = "bun", HairColor = "2a1e1a", Skin = "9a6444", Shirt = "ff9ab0", Pants = "e8803a", Outfit = "flowers" },
        ["yuki"] = new Look { Hat = "beanie", HatColor = "9cc8e8", Hair = "long", HairColor = "4a3a5a", Skin = "f4dcc8", Shirt = "8ab4d8", Pants = "4a4a6a", Outfit = "coat" },
        ["cinder"] = new Look { Hat = "bandana", HatColor = "5a4a52", Hair = "spiky", HairColor = "2a2020", Skin = "c98a62", Shirt = "a04a2a", Pants = "3a3030", Outfit = "apron", Build = "broad", Height = "tall" },
        ["orla"] = new Look { Hat = "none", Hair = "bun", HairColor = "e8e8e8", Skin = "eab48a", Shirt = "5a7ac0", Pants = "3a3a4a", Outfit = "robe", Extra = "glasses", Build = "slim", Height = "tall" },
        ["moon"] = new Look { Hat = "bucket", HatColor = "3a3a6a", Hair = "long", HairColor = "c8c8f0", Skin = "c8c0e0", Shirt = "2a2a4a", Pants = "1a1a2a", Outfit = "robe", Build = "slim" },
        ["nib"] = new Look { Hat = "none", Hair = "spiky", HairColor = "c86a30", Skin = "f6cfa8", Shirt = "e8503a", Pants = "4a6ac0", Outfit = "stripes", Extra = "freckles", Height = "short" },
        ["wren"] = new Look { Hat = "bandana", HatColor = "8a5ab0", Hair = "long", HairColor = "5a3a2a", Skin = "c98a62", Shirt = "f4f0e8", Pants = "6a5a8a", Outfit = "apron" },
        ["bram"] = new Look { Hat = "straw", HatColor = "e0c070", Hair = "short", HairColor = "8a5a3a", Skin = "eab48a", Shirt = "6a9a5a", Pants = "4a6090", Outfit = "overalls", Extra = "beard", Build = "broad" },
        ["moss"] = new Look { Hat = "beanie", HatColor = "6a8a4a", Hair = "short", HairColor = "4a3a2a", Skin = "9a6444", Shirt = "c8a060", Pants = "4a4a3a", Outfit = "vest" },
        ["kiki"] = new Look { Hat = "cap", HatColor = "ffd050", Hair = "long", HairColor = "2a1e1a", Skin = "9a6444", Shirt = "5ac8c0", Pants = "f08a5a", Outfit = "stripes", Height = "short" },
        ["sven"] = new Look { Hat = "beanie", HatColor = "e05a4a", Hair = "short", HairColor = "e8c878", Skin = "f4dcc8", Shirt = "4a6a9a", Pants = "3a3a4a", Outfit = "coat", Extra = "beard", Build = "broad", Height = "tall" },
        ["ash"] = new Look { Hat = "bucket", HatColor = "e8a030", Hair = "short", HairColor = "2a2a2a", Skin = "6e4630", Shirt = "8a8a94", Pants = "5a4a3a", Outfit = "vest" },
        ["lumi"] = new Look { Hat = "none", Hair = "bun", HairColor = "b0a0e8", Skin = "eab48a", Shirt = "6a5ab0", Pants = "3a3a5a", Outfit = "robe" },
        ["gnomeking"] = new Look { Hat = "crown", Hair = "short", HairColor = "f0f0f0", Skin = "f6cfa8", Shirt = "3a7a3a", Pants = "5a3a2a", Outfit = "robe", Extra = "beard" },
        ["hana"] = new Look { Hat = "none", Hair = "bun", HairColor = "2a1e2a", Skin = "f4dcc8", Shirt = "e05a78", Pants = "8a3a5a", Outfit = "kimono", Height = "short" },
        ["taro"] = new Look { Hat = "kasa", HatColor = "d8b878", Hair = "short", HairColor = "3a2a2a", Skin = "eab48a", Shirt = "4a6ab0", Pants = "2a3a5a", Outfit = "kimono", Extra = "beard" },
        ["bones"] = new Look { Hat = "pirate", Hair = "long", HairColor = "d8e0e0", Skin = "a8d8d0", Shirt = "7a3a4a", Pants = "3a3a4a", Outfit = "coat", Extra = "patch", Build = "slim", Height = "tall" },
        ["willa"] = new Look { Hat = "witch", HatColor = "5a4a8a", Hair = "long", HairColor = "c86a30", Skin = "f4dcc8", Shirt = "5a4a8a", Pants = "2a2440", Outfit = "robe", Build = "slim" },
        ["thalia"] = new Look { Hat = "laurel", HatColor = "ffd050", Hair = "curly", HairColor = "3a5ab0", Skin = "c98a62", Shirt = "f4f0e8", Pants = "c8c0b0", Outfit = "robe", Build = "slim", Height = "tall" },
        ["olive"] = new Look { Hat = "straw", HatColor = "e8c878", Hair = "braids", HairColor = "b04a30", Skin = "f6cfa8", Shirt = "fbe8c0", Pants = "5a8a5a", Outfit = "overalls", Extra = "freckles" },
        ["rusty"] = new Look { Hat = "cap", HatColor = "a05a3a", Hair = "spiky", HairColor = "8a4a2a", Skin = "c98a62", Shirt = "7a7a88", Pants = "4a4038", Outfit = "vest", Extra = "shades", Build = "broad", Height = "short" },
        ["vera"] = new Look { Hat = "none", Hair = "bun", HairColor = "2a1a2a", Skin = "c88a5a", Shirt = "c83a4a", Pants = "2a2a3a", Outfit = "vest", Build = "slim", Height = "tall" },
        ["dot"] = new Look { Hat = "cat", Hair = "curly", HairColor = "e080b0", Skin = "9a6444", Shirt = "30c0c8", Pants = "3a3a6a", Outfit = "hoodie", Height = "short" },
        ["momo"] = new Look { Hat = "cat", Hair = "ponytail", HairColor = "2a1e1a", Skin = "f4dcc8", Shirt = "e05a8a", Pants = "5a2a5a", Outfit = "kimono" },
        ["coco"] = new Look { Hat = "bandana", HatColor = "ffb030", Hair = "curly", HairColor = "2a1e1a", Skin = "6e4630", Shirt = "ff8a5a", Pants = "f4f0e8", Outfit = "flowers" },
        ["greta"] = new Look { Hat = "bandana", HatColor = "c84a4a", Hair = "braids", HairColor = "e8c878", Skin = "f4dcc8", Shirt = "e8e0d0", Pants = "6a4a3a", Outfit = "apron", Height = "tall" },
        ["edda"] = new Look { Hat = "beanie", HatColor = "f0a040", Hair = "braids", HairColor = "e8e8e8", Skin = "eab48a", Shirt = "b04a5a", Pants = "4a4a5a", Outfit = "coat", Extra = "glasses", Height = "short" },
        ["robin"] = new Look { Hat = "none", Hair = "curly", HairColor = "c98a3a", Skin = "c98a62", Shirt = "e8e0c8", Pants = "7a6a4a", Outfit = "stripes", Extra = "beard" },
        ["atlas"] = new Look { Hat = "diver", HatColor = "c89040", Hair = "short", HairColor = "2a2a2a", Skin = "9a6444", Shirt = "c8783a", Pants = "5a4a3a", Outfit = "diver", Build = "broad", Height = "tall" },
    };

}

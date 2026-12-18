using Raylib_cs;

namespace Driftwood;

/// <summary>The things that arrived with the big islands: arcades, market baskets, oddities and the mountain.</summary>
public static partial class Art
{
    /// <summary>Makes a building taller by repeating a band of its wall just above a row, so its doors fit real people.</summary>
    static Canvas Taller(Canvas s, int y, int n, int period, int x0 = 0, int x1 = 0)
    {
        var o = new Canvas(s.W, s.H + n);
        for (int j = 0; j < o.H; j++)
            for (int i = 0; i < s.W; i++)
            {
                int p = i >= x0 && i < x1 ? 1 : period;
                int from = j < y ? j : j >= y + n ? j - n : y - p + (j - y) % p;
                o.P[j * o.W + i] = s.Get(i, from);
            }
        return o;
    }

    static void Bulbs(Canvas s, int x0, int x1, int y, int step = 5)
    {
        string[] cs = { "ffe070", "ff8a9a", "8ae0d0", "ffb060" };
        for (int x = x0, k = 0; x <= x1; x += step, k++) { s.Set(x, y, Pal.Hex(cs[k % 4])); s.Set(x, y + 1, Pal.Hex(cs[k % 4])); s.Set(x + 1, y, Pal.White); }
    }

    static void Stripes(Canvas s, int x, int y, int w, int h, string a, string b, int band = 8)
    {
        for (int j = 0; j < h; j++)
            for (int i = 0; i < w; i++)
            {
                var c = Pal.Hex((i / band) % 2 == 0 ? a : b);
                if (j == 0) c = Lt(c, 0.4f); if (i % band == band - 1) c = Dk(c, 0.9f);
                int lip = h - 1 - (i % band is 0 ? 2 : i % band == band - 1 ? 2 : i % band is 1 ? 1 : i % band == band - 2 ? 1 : 0);
                if (j > lip) continue; if (j >= lip - 1) c = Dk(c, 0.8f);
                s.Set(x + i, y + j, c);
            }
    }

    /// <summary>A games pavilion. v 0: on the beach, v 1: at the festival.</summary>
    static Canvas Arcade(int v)
    {
        var s = new Canvas(112, 98);
        string wall = v == 0 ? "f4dcb0" : "c8504a", wood = v == 0 ? "8a5a3a" : "5a2e34", sa = v == 0 ? "ff7a6a" : "ffd060", sb = v == 0 ? "fff6e4" : "e0484a";
        Wall(s, 10, 42, 92, 53, "plank", Pal.Hex(wall)); Beams(s, 10, 42, 92, 53, Pal.Hex(wood));
        // the inside: warm light, and the tops of the machines
        s.Rect(18, 56, 28, 37, Pal.Hex("3a2440")); s.Rect(66, 56, 28, 37, Pal.Hex("3a2440")); s.Rect(19, 57, 26, 35, Pal.Hex("6a3a58")); s.Rect(67, 57, 26, 35, Pal.Hex("6a3a58"));
        void Machine(int x, int y, string body, string screen) { s.Rect(x, y, 11, 92 - y, Pal.Hex(body)); s.Line(x, y, x, 91, Lt(Pal.Hex(body), 0.4f)); s.Rect(x + 2, y + 3, 7, 7, Pal.Hex("20183a")); s.Rect(x + 3, y + 4, 5, 5, Pal.Hex(screen)); s.Set(x + 4, y + 5, Pal.White); s.Rect(x + 1, y + 12, 9, 2, Dk(Pal.Hex(body), 0.7f)); s.Set(x + 3, y + 12, Pal.Red); s.Set(x + 7, y + 12, Pal.Gold); }
        Machine(20, 66, "4a9ad0", "8affd0"); Machine(33, 64, "e0706a", "ffe080"); Machine(68, 64, "7a6ad0", "ff9ad0"); Machine(81, 66, "5ab87a", "a0e0ff");
        // the way in, with a curtain held open
        s.Rect(48, 58, 16, 36, Pal.Hex(wood)); s.Rect(50, 60, 12, 34, Pal.Hex("2a1a30"));
        for (int j = 0; j < 30; j++) { int w = 3 - j / 12; s.Rect(50, 60 + j, w, 1, Pal.Hex(j % 4 == 0 ? "c83a4a" : "e8566a")); s.Rect(62 - w, 60 + j, w, 1, Pal.Hex(j % 4 == 0 ? "a82e40" : "d04a5e")); }
        Stripes(s, 6, 46, 100, 13, sa, sb);
        Roof(s, 56, 12, 46, 30, 52, Pal.Hex(v == 0 ? "3a9aa8" : "4a4a72"), curve: v == 0 ? 0.15f : 0.5f);
        // the sign: a ball, a star and a fish under a string of bulbs
        s.Rect(26, 17, 60, 21, Pal.Hex(wood)); s.Rect(28, 19, 56, 17, Pal.Hex("2a2450")); Bulbs(s, 27, 84, 16); Bulbs(s, 27, 84, 37);
        s.Circle(38, 27.5f, 5.5f, Pal.Hex("ff7a8a")); s.Circle(36.5f, 26, 2, Pal.Hex("ffc0c8"));
        s.Poly(new[] { (56f, 20f), (58f, 25f), (63.5f, 25.4f), (59.4f, 29f), (60.8f, 34.4f), (56f, 31.4f), (51.2f, 34.4f), (52.6f, 29f), (48.5f, 25.4f), (54f, 25f) }, Pal.Hex("ffe070"));
        s.Ellipse(73, 27.5f, 6, 3.6f, Pal.Hex("6ad8e8")); s.Poly(new[] { (78f, 27.5f), (83f, 23.5f), (83f, 31.5f) }, Pal.Hex("6ad8e8")); s.Set(69, 26, Pal.Outline);
        if (v == 1) foreach (int x in new[] { 8, 103 }) { s.Line(x, 59, x, 62, Pal.Hex("3a2a2a")); s.Ellipse(x + 0.5f, 67, 4.4f, 5, Pal.Hex("f0604a")); s.Ellipse(x - 0.5f, 66, 2.2f, 3.2f, Pal.Hex("ffc080")); }
        return s.Outlined(Pal.Outline);
    }

    /// <summary>The Shell Casino: cream walls, gold trim, a teal dome with a roulette wheel on top, and a red carpet.</summary>
    static Canvas Casino()
    {
        var s = new Canvas(128, 112);
        Color gold = Pal.Hex("f2c063"), goldDk = Pal.Hex("b8863a"), cream = Pal.Hex("f6e8cc"), red = Pal.Hex("d84a4a"), ink = Pal.Hex("2a2244");
        Wall(s, 8, 56, 112, 53, "stone", cream);
        s.Rect(8, 56, 112, 3, goldDk); s.Line(8, 56, 119, 56, gold); s.Rect(8, 106, 112, 3, Dk(cream, 0.7f));
        // gold columns
        foreach (int x in new[] { 8, 36, 88, 116 }) { s.Rect(x, 59, 4, 47, goldDk); s.Line(x + 1, 59, x + 1, 105, gold); s.Rect(x - 1, 59, 6, 3, gold); s.Rect(x - 1, 103, 6, 3, gold); }
        // tall arched windows full of warm light and a table's silhouette
        foreach (int x in new[] { 16, 96 })
        {
            s.Rect(x, 68, 16, 30, goldDk); s.Ellipse(x + 8, 68, 8, 6, goldDk);
            s.Rect(x + 2, 70, 12, 26, Pal.Hex("ffd27a")); s.Ellipse(x + 8, 70, 6, 4.4f, Pal.Hex("ffe6a8"));
            s.Rect(x + 2, 88, 12, 8, Pal.Hex("e0a050")); s.Ellipse(x + 8, 88, 5, 2, Pal.Hex("2a7a54")); s.Rect(x + 7, 88, 2, 8, Pal.Hex("8a5a34"));
            s.Line(x + 8, 66, x + 8, 96, goldDk);
        }
        // the doors: gold frame, deep red doors held open, warm inside
        s.Rect(48, 70, 32, 39, goldDk); s.Ellipse(64, 70, 16, 9, goldDk); s.Rect(50, 72, 28, 37, gold); s.Ellipse(64, 72, 14, 7.6f, gold);
        s.Rect(53, 74, 22, 35, Pal.Hex("4a1e2a")); s.Ellipse(64, 74, 11, 5.6f, Pal.Hex("4a1e2a"));
        s.Rect(56, 78, 16, 31, Pal.Hex("ffcf7a")); s.Ellipse(64, 78, 8, 4, Pal.Hex("ffe0a0"));
        s.Rect(53, 76, 3, 33, red); s.Rect(72, 76, 3, 33, red); s.Set(55, 92, gold); s.Set(72, 92, gold);
        // red carpet with gold ropes either side
        s.Poly(new[] { (57f, 108f), (71f, 108f), (75f, 111f), (53f, 111f) }, red); s.Line(57, 108, 70, 108, Pal.Hex("ff7a6a"));
        foreach (int x in new[] { 44, 83 }) { s.Rect(x, 99, 2, 10, goldDk); s.Circle(x + 1, 99, 1.6f, gold); }
        // awning over the doors
        Stripes(s, 44, 64, 40, 7, "d84a4a", "fff0d8", 5); for (int i = 0; i < 8; i++) s.Ellipse(46.5f + i * 5, 71, 2.5f, 1.6f, Pal.Hex(i % 2 == 0 ? "d84a4a" : "fff0d8"));
        // a teal dome
        Roof(s, 64, 14, 56, 18, 60, Pal.Hex("3aa0a0"), curve: 0.6f);
        s.Rect(6, 54, 116, 3, gold); s.Line(6, 54, 121, 54, Pal.Hex("fff0b0"));
        // the marquee
        s.Rect(24, 30, 80, 22, goldDk); s.Rect(26, 32, 76, 18, ink); Bulbs(s, 25, 102, 30, 4); Bulbs(s, 25, 102, 50, 4);
        void Suit(int k, float x, float y, Color c)
        {
            switch (k)
            {
                case 0: s.Circle(x - 2, y + 1, 2.4f, c); s.Circle(x + 2, y + 1, 2.4f, c); s.Poly(new[] { (x - 4.4f, y + 0.4f), (x + 4.4f, y + 0.4f), (x, y - 5f) }, c); s.Rect((int)x, (int)y + 1, 1, 4, c); break;
                case 1: s.Circle(x - 2, y - 1, 2.4f, c); s.Circle(x + 2, y - 1, 2.4f, c); s.Poly(new[] { (x - 4.4f, y - 0.4f), (x + 4.4f, y - 0.4f), (x, y + 5f) }, c); break;
                case 2: s.Poly(new[] { (x, y - 5f), (x + 3.6f, y), (x, y + 5f), (x - 3.6f, y) }, c); break;
                default: s.Circle(x, y - 2, 2.2f, c); s.Circle(x - 2.4f, y + 1, 2.2f, c); s.Circle(x + 2.4f, y + 1, 2.2f, c); s.Rect((int)x, (int)y + 1, 1, 4, c); break;
            }
        }
        Suit(0, 37, 41, Pal.Hex("e8e8f4")); Suit(1, 54, 41, Pal.Hex("ff5a6a")); Suit(2, 74, 41, Pal.Hex("ff5a6a")); Suit(3, 91, 41, Pal.Hex("e8e8f4"));
        // a little roulette wheel crowning the dome
        s.Rect(63, 8, 2, 8, goldDk);
        s.Circle(64, 8, 7.5f, goldDk); s.Circle(64, 8, 6.5f, Pal.Hex("c83a3a"));
        for (int k = 0; k < 8; k++) { float a = k * MathF.PI / 4; s.Poly(new[] { (64f, 8f), (64 + MathF.Cos(a) * 6.5f, 8 + MathF.Sin(a) * 6.5f), (64 + MathF.Cos(a + 0.39f) * 6.5f, 8 + MathF.Sin(a + 0.39f) * 6.5f) }, Pal.Hex("2a2a36")); }
        s.Circle(64, 8, 3, Pal.Hex("a87040")); s.Circle(64, 8, 1.4f, gold); s.Set(61, 5, Pal.White);
        return s.Outlined(Pal.Outline);
    }

    static Canvas JuiceBar()
    {
        var s = new Canvas(64, 62);
        foreach (int x in new[] { 7, 54 }) for (int y = 18; y < 60; y++) { s.Rect(x, y, 3, 1, Pal.Hex(y % 6 == 0 ? "6a8a3a" : "9ab84e")); s.Set(x, y, Pal.Hex("cde07a")); }
        s.Rect(10, 24, 44, 16, Pal.Hex("5a3a4a")); s.Line(10, 33, 53, 33, Pal.Hex("8a5a34"));
        foreach (var (x, c) in new[] { (13, "ff9a3a"), (19, "ffe060"), (25, "ff6a8a"), (31, "8ad05a"), (37, "b07ae0"), (43, "ff9a3a"), (48, "60c8d8") }) { s.Rect(x, 27, 4, 6, Pal.Hex(c)); s.Set(x + 1, 28, Pal.White); }
        s.Rect(4, 39, 56, 4, Pal.Hex("f2cf92")); s.Line(4, 39, 59, 39, Pal.Hex("fff0c8")); Wall(s, 6, 43, 52, 16, "board", Pal.Hex("e09a5a"));
        s.Circle(32, 50, 5.5f, Pal.Hex("fff6e0")); s.Circle(32, 50, 4.4f, Pal.Hex("ff9a3a")); for (int k = 0; k < 6; k++) { float a = k * 1.047f; s.Line(32, 50, (int)(32 + MathF.Cos(a) * 4), (int)(50 + MathF.Sin(a) * 4), Pal.Hex("ffd08a")); }
        foreach (var (x, c) in new[] { (12, "ff9a3a"), (16, "ff9a3a"), (48, "ffe060"), (52, "6ab84a") }) { s.Circle(x, 37, 2.4f, Pal.Hex(c)); s.Set(x - 1, 36, Pal.White); }
        s.Rect(24, 33, 4, 6, Pal.Hex("ffb0c8")); s.Line(27, 29, 25, 33, Pal.White); s.Rect(36, 33, 4, 6, Pal.Hex("ffe890")); s.Line(39, 29, 37, 33, Pal.Red);
        Stripes(s, 2, 8, 60, 13, "6ac8a8", "fff6e4", 6); for (int y = 0; y < 6; y++) for (int x = 6 - y; x < 58 + y; x++) s.Set(x, 3 + y, Pal.Hex((x - 2) / 6 % 2 == 0 ? "7ad8b8" : "fffaf0"));
        return s.Outlined(Pal.Outline);
    }

    static Canvas Smokehouse()
    {
        var s = new Canvas(70, 84);
        Wall(s, 9, 44, 52, 37, "log", Pal.Hex("8a6448")); Chimney(s, 42, 8, 24, "8a94a4");
        Roof(s, 35, 18, 46, 16, 34, Pal.Hex("7a5a50")); SnowCap(s, 35, 18, 46, 16, 34);
        s.Rect(14, 52, 24, 20, Pal.Hex("3a2420")); s.Rect(16, 54, 20, 16, Pal.Hex("5a3428")); s.Line(16, 55, 35, 55, Pal.Hex("b88a58"));
        foreach (var (x, c) in new[] { (18, "e09a5a"), (24, "d8804a"), (30, "f0b070") }) { s.Line(x + 1, 55, x + 1, 57, Pal.Hex("d8c8a0")); s.Ellipse(x + 1.5f, 62, 2.4f, 4.6f, Pal.Hex(c)); s.Poly(new[] { (x - 1f, 69f), (x + 4f, 69f), (x + 1.5f, 65f) }, Pal.Hex(c)); s.Set(x + 1, 59, Pal.Outline); }
        s.Rect(12, 72, 28, 3, Pal.Hex("d8ac74")); Door(s, 44, 52, 12, 27, "6a7a9a");
        return s.Outlined(Pal.Outline);
    }

    static Canvas JunkPile(int v)
    {
        var s = v == 0 ? new Canvas(50, 36) : new Canvas(34, 22); int b = s.H - 2;
        if (v == 0)
        {
            s.Ellipse(25, b, 23, 9, Pal.Hex("6a5a4a")); s.Rect(0, b + 1, 50, 3, Pal.Clear);
            s.Circle(13, 23, 9, Pal.Hex("8a5a34")); s.Circle(13, 23, 6, Pal.Hex("6a5a4a")); for (int k = 0; k < 8; k++) { float a = k * 0.785f; s.Line(13, 23, (int)(13 + MathF.Cos(a) * 8), (int)(23 + MathF.Sin(a) * 8), Pal.Hex("b07a48")); }   // a ship's wheel
            s.Rect(26, 12, 16, 20, Pal.Hex("5a8a9a")); s.Rect(27, 13, 2, 18, Pal.Hex("8ab8c8")); s.Rect(26, 18, 16, 2, Pal.Hex("3a5a6a")); s.Rect(26, 26, 16, 2, Pal.Hex("3a5a6a")); s.Rect(30, 8, 8, 4, Pal.Hex("c8a050"));
            s.Rect(17, 26, 10, 7, Pal.Hex("c89a62")); s.Line(17, 29, 26, 29, Pal.Hex("8a5a34")); s.Line(40, 34, 48, 14, Pal.Hex("a8a8b8"), 2); s.Circle(6, 31, 3, Pal.Hex("c8c8d4")); s.Set(5, 30, Pal.White);
        }
        else { s.Rect(3, 8, 13, 11, Pal.Hex("a8784a")); s.Line(3, 12, 15, 12, Pal.Hex("7a5034")); s.Line(3, 16, 15, 16, Pal.Hex("7a5034")); s.Rect(18, 11, 10, 8, Pal.Hex("8a8a98")); s.Rect(20, 8, 6, 3, Pal.Hex("b8b8c8")); s.Line(27, 13, 32, 10, Pal.Hex("8a8a98"), 2); s.Ellipse(9, 6, 5, 3, Pal.Hex("d0604a")); s.Rect(6, 4, 6, 2, Pal.Hex("e88a6a")); }
        return s.Outlined(Pal.Outline);
    }

    /// <summary>A mushroom as big as a house, with a hollow in its stem.</summary>
    static Canvas HollowShroom()
    {
        var s = new Canvas(66, 74);
        for (int y = 30; y < 72; y++) { float w = 11 + MathF.Pow((y - 30) / 42f, 2) * 9; for (int x = (int)(33 - w); x < 33 + w; x++) { float u = (x - 33) / w; s.Set(x, y, u < -0.6f ? Pal.Hex("fff6e4") : u > 0.5f ? Pal.Hex("c8b49a") : (x + y / 5) % 5 == 0 ? Pal.Hex("d8c8ae") : Pal.Hex("ecdfc8")); } }
        s.Ellipse(33, 61, 7.5f, 12, Pal.Hex("6a5646")); s.Ellipse(33, 62, 6, 10.5f, Pal.Hex("20283a")); s.Rect(20, 72, 26, 4, Pal.Clear);
        s.Ellipse(33, 24, 31, 20, Pal.Hex("4a6ab8")); s.Ellipse(30, 19, 24, 13, Pal.Hex("6a8ed4")); s.Ellipse(26, 13, 14, 6, Pal.Hex("94b4ec")); s.Ellipse(33, 35, 28, 6, Pal.Hex("2e4480")); for (int x = 8; x < 58; x += 3) s.Line(x, 33, 33 + (x - 33) / 2, 39, Pal.Hex("7a8cc0"));
        foreach (var (x, y, r) in new[] { (14f, 22f, 4f), (30f, 12f, 4.6f), (46f, 20f, 4f), (36f, 27f, 2.6f), (56f, 27f, 2.6f), (22f, 30f, 2f) }) { s.Ellipse(x, y, r, r * 0.8f, Pal.Hex("d8f4ff")); s.Ellipse(x + 0.7f, y + 0.7f, r * 0.6f, r * 0.5f, Pal.Hex("a0d8f4")); }
        return s.Outlined(Pal.Outline);
    }

    static Canvas Shipwrecked()
    {
        var s = new Canvas(62, 50);
        // half a rowboat propped up as a roof, with a flag made of trousers
        for (int y = 0; y < 22; y++) { float t = y / 21f, w = 8 + MathF.Sin(t * 1.5f) * 22; for (int x = (int)(30 - w); x < 30 + w; x++) s.Set(x, 18 + y, y % 5 == 4 ? Pal.Hex("7a4e30") : x < 30 - w + 3 ? Pal.Hex("d8a468") : y % 5 == 0 ? Pal.Hex("c08a52") : Pal.Hex("a8743e")); }
        s.Rect(12, 40, 3, 8, Pal.Hex("6a4a30")); s.Rect(45, 40, 3, 8, Pal.Hex("6a4a30")); s.Rect(17, 38, 26, 10, Pal.Hex("3a2a34")); s.Rect(20, 44, 18, 4, Pal.Hex("d8604a")); s.Rect(20, 43, 6, 3, Pal.Hex("fff4e0"));
        s.Line(50, 47, 52, 4, Pal.Hex("8a5a34"), 2); s.Poly(new[] { (53f, 4f), (61f, 6f), (60f, 12f), (57f, 9f), (55f, 13f) }, Pal.Hex("5a7ac0"));
        return s.Outlined(Pal.Outline);
    }

    static Canvas SummitTent()
    {
        var s = new Canvas(32, 28);
        for (int y = 0; y < 20; y++) { int w = y * 13 / 19 + 1; for (int x = 15 - w; x < 15 + w; x++) s.Set(x, 5 + y, x < 15 ? Pal.Hex(x < 17 - w ? "ffc080" : "f0904a") : Pal.Hex("d06a3a")); }
        for (int y = 0; y < 13; y++) { int w = y * 5 / 12 + 1; s.Rect(14 - w, 12 + y, w * 2, 1, Pal.Hex("ffe090")); s.Set(14 - w, 12 + y, Pal.Hex("a84a2a")); }
        s.Line(15, 2, 15, 6, Pal.Hex("8a5a34"));
        return s.Outlined(Pal.Outline);
    }

    static Canvas Bulk(string id)
    {
        // a shallow basket on a crate, heaped with one thing
        var s = new Canvas(22, 22);
        Wall(s, 2, 12, 18, 8, "plank", Pal.Hex("c08a54")); s.Rect(1, 10, 20, 3, Pal.Hex("e0b478")); s.Line(1, 12, 20, 12, Pal.Hex("8a5a34"));
        for (int k = 0; k < 14; k++)
        {
            int x = 3 + k % 7 * 2 + k / 7, y = 9 - k / 7 * 3 - (k % 3 == 0 ? 1 : 0);
            switch (id)
            {
                case "worm": s.Line(x, y, x + 2, y - 1, Pal.Hex(k % 2 == 0 ? "e08a9a" : "c86a80")); break;
                case "shrimp": s.Rect(x, y, 3, 2, Pal.Hex(k % 2 == 0 ? "ffa27a" : "f08058")); break;
                case "glow": s.Circle(x + 1, y, 1.6f, Pal.Hex(k % 2 == 0 ? "e4ff90" : "a8e050")); break;
                case "reef": s.Rect(x, y - 1, 3, 3, Pal.Hex(k % 2 == 0 ? "ff9ad0" : "e070b0")); break;
                case "mochi": s.Circle(x + 1, y, 1.9f, Pal.Hex(k % 3 == 0 ? "d0f0b0" : k % 3 == 1 ? "ffc8dc" : "fff6f0")); break;
                case "frostgrub": s.Circle(x + 1, y, 1.6f, Pal.Hex(k % 2 == 0 ? "e0faff" : "a0dcf4")); break;
                case "gravemoss": s.Circle(x + 1, y, 1.8f, Pal.Hex(k % 2 == 0 ? "80d0a8" : "4a9a78")); break;
                case "magmagrub": s.Circle(x + 1, y, 1.6f, Pal.Hex(k % 2 == 0 ? "ffb050" : "f06a2a")); break;
                case "pearl": s.Circle(x + 1, y, 1.8f, Pal.Hex(k % 2 == 0 ? "ffffff" : "d0ecf4")); break;
                case "coffee": s.Rect(x, y - 1, 3, 3, Pal.Hex(k % 2 == 0 ? "fff6e4" : "e8d8c0")); s.Rect(x, y - 1, 3, 1, Pal.Hex("6a4030")); break;
                case "luck_tea": s.Rect(x, y - 1, 3, 3, Pal.Hex(k % 2 == 0 ? "7ac86a" : "e8f0c0")); break;
                case "firework": s.Rect(x, y - 4, 2, 6, Pal.Hex(k % 3 == 0 ? "e86050" : k % 3 == 1 ? "5aa8e0" : "ffd050")); s.Set(x, y - 5, Pal.Gold); break;
                default: s.Rect(x, y - 3, 3, 5, Pal.Hex(k % 2 == 0 ? "ffc83c" : "fff0c8")); s.Set(x + 1, y - 4, Pal.Hex("a8784a")); break;
            }
        }
        // a price tag on a stick
        s.Line(19, 2, 19, 12, Pal.Hex("8a5a34")); s.Rect(14, 1, 7, 5, Pal.Paper); s.Line(15, 3, 19, 3, Pal.Hex("8a6a4a"));
        return s.Pad(1).Outlined(Pal.Outline);
    }

    static Canvas Niche()
    {
        // a rod lying across two mossy stones, half hidden, with something glinting on it
        var s = new Canvas(26, 20);
        s.Ellipse(6, 16, 5, 3.4f, Pal.Hex("8a8a98")); s.Ellipse(5, 15, 3, 1.6f, Pal.Hex("b8b8c4")); s.Ellipse(20, 16, 5, 3.4f, Pal.Hex("7a7a8a")); s.Ellipse(19, 15, 3, 1.6f, Pal.Hex("a8a8b8"));
        s.Rect(3, 13, 5, 1, Pal.Hex("7ab85a")); s.Rect(18, 13, 4, 1, Pal.Hex("7ab85a"));
        s.Line(2, 13, 23, 5, Pal.Hex("e8c070"), 2); s.Line(2, 12, 22, 4, Pal.Hex("fff0b0")); s.Circle(7, 12, 2.2f, Pal.Hex("c8a050")); s.Set(7, 11, Pal.White);
        return s.Outlined(Pal.Outline);
    }

    static void BuildExtras()
    {
        T["casino"] = Casino().ToTexture(); T["arcade"] = Arcade(0).ToTexture(); T["arcade2"] = Arcade(1).ToTexture(); T["juicebar"] = JuiceBar().ToTexture(); T["smokehouse"] = Smokehouse().ToTexture();
        T["junkpile"] = JunkPile(0).ToTexture(); T["junkpile2"] = JunkPile(1).ToTexture(); T["hollowshroom"] = HollowShroom().ToTexture(); T["shipwrecked"] = Shipwrecked().ToTexture();
        T["summit_tent"] = SummitTent().ToTexture(); T["rodniche"] = Niche().ToTexture();
        foreach (var b in new[] { "worm", "shrimp", "glow", "reef", "mochi", "frostgrub", "gravemoss", "magmagrub", "pearl", "coffee", "luck_tea", "firework", "gold_brew" }) T["bulk_" + b] = Bulk(b).ToTexture();
        foreach (var (id, wood, band, mark) in new[] { ("wood", "b8804a", "7a4e2c", "e8c088"), ("iron", "9a7450", "8a98ac", "e4ecf4"), ("gold", "a8683a", "f0b83c", "fff0a0"), ("star", "5a4aa0", "a8b8ff", "e8fcff") })
        {
            var bc = new Canvas(18, 15);
            bc.Rect(1, 3, 16, 11, Pal.Hex(wood)); bc.Rect(1, 3, 16, 3, Pal.Mix(Pal.Hex(wood), Color.White, 0.25f)); bc.Rect(1, 9, 16, 1, Pal.Shade(Pal.Hex(wood), 0.75f)); bc.Rect(1, 13, 16, 1, Pal.Shade(Pal.Hex(wood), 0.65f));
            foreach (int x in new[] { 1, 14 }) { bc.Rect(x, 3, 3, 11, Pal.Hex(band)); bc.Rect(x, 3, 1, 11, Pal.Mix(Pal.Hex(band), Color.White, 0.35f)); }
            bc.Rect(1, 6, 16, 1, Pal.Hex(band)); bc.Circle(8.5f, 8, 2.4f, Pal.Hex(band)); bc.Rect(8, 7, 2, 3, Pal.Hex(mark)); bc.Set(7, 8, Pal.Hex(mark)); bc.Set(10, 8, Pal.Hex(mark));
            T["find_crate_" + id] = bc.Pad(1).Outlined(Pal.Outline).ToTexture();
            var lid = new Canvas(18, 6); lid.Rect(1, 1, 16, 4, Pal.Hex(wood)); lid.Rect(1, 1, 16, 1, Pal.Mix(Pal.Hex(wood), Color.White, 0.3f)); lid.Rect(1, 1, 3, 4, Pal.Hex(band)); lid.Rect(14, 1, 3, 4, Pal.Hex(band)); T["lid_" + id] = lid.Pad(1).Outlined(Pal.Outline).ToTexture();
        }
        var po = new Canvas(12, 12); po.Circle(5.5f, 7.5f, 3.8f, Pal.Hex("a8683a")); po.Circle(4.6f, 6.6f, 2, Pal.Hex("c8884e")); po.Rect(4, 2, 4, 3, Pal.Hex("8a5230")); po.Rect(3, 4, 6, 1, Pal.Hex("ffd050")); po.Circle(9.5f, 10, 1.5f, Pal.Hex("ffd050")); T["find_pouch"] = po.Pad(1).Outlined(Pal.Outline).ToTexture();
        var sh = new Canvas(12, 11); for (int y = 0; y < 8; y++) { int w = y < 3 ? 3 + y : 5 - Math.Max(0, y - 5); for (int x = -w; x <= w; x++) sh.Set(6 + x, 1 + y, Pal.Hex(Math.Abs(x) % 3 == 1 ? "f0a0b0" : y < 3 ? "fff0e8" : "ffd0c8")); } sh.Rect(4, 9, 5, 1, Pal.Hex("d08090")); T["find_shell"] = sh.Pad(1).Outlined(Pal.Outline).ToTexture();
        var f = new Canvas(16, 30); f.Line(2, 1, 2, 28, Pal.Hex("a8744a"), 2); for (int y = 0; y < 9; y++) f.Rect(3, 2 + y, 11 - (y % 3 == 1 ? 0 : 1) - Math.Abs(4 - y) / 3, 1, Pal.Hex(y < 3 ? "ff8a6a" : y < 6 ? "fff4e0" : "5ab0d8")); T["summit_flag"] = f.Outlined(Pal.Outline).ToTexture();
        {
            // a wooden sled with a rope, for the quick way down
            var s = new Canvas(22, 11); Color wood = Pal.Hex("c08850"), woodLo = Pal.Hex("8a5a30"), runner = Pal.Hex("5a6478"), rope = Pal.Hex("e2c48e");
            for (int x = 3; x < 19; x++) { s.Rect(x, 3, 1, 4, x % 4 == 0 ? woodLo : wood); }
            s.Rect(3, 3, 16, 1, Pal.Hex("e0b080")); s.Rect(3, 6, 16, 1, woodLo);
            s.Rect(2, 8, 17, 1, runner); s.Rect(19, 6, 1, 2, runner); s.Rect(20, 5, 1, 1, runner);
            s.Rect(6, 7, 1, 1, runner); s.Rect(15, 7, 1, 1, runner);
            s.Line(19, 4, 21, 1, rope); s.Line(21, 1, 21, 3, rope);
            T["sled"] = s.Outlined(Pal.Outline).ToTexture();
        }
        var a = new Canvas(20, 24); a.Rect(9, 4, 3, 17, Pal.Hex("6a7488")); a.Line(9, 4, 9, 20, Pal.Hex("9aa6ba")); a.Rect(5, 7, 11, 2, Pal.Hex("8a5a34")); a.Circle(10.5f, 3, 2.6f, Pal.Hex("6a7488")); a.Circle(10.5f, 3, 1.2f, Pal.Clear); for (int k = -8; k <= 8; k++) a.Rect(10 + k, 20 - k * k / 9, 2, 3, Pal.Hex(k < 0 ? "8a96aa" : "5a6478")); T["anchor"] = a.Outlined(Pal.Outline).ToTexture();
        var c = new Canvas(10, 6); c.Ellipse(5, 3.5f, 4, 2, Pal.Hex("e06a5a")); c.Ellipse(5, 2.8f, 2.8f, 1.1f, Pal.Hex("8a5a3a")); T["cat_bowl"] = c.Outlined(Pal.Outline).ToTexture();
        var cr = new Canvas(44, 26); for (int r = 0; r < 3; r++) { cr.Rect(1, 5 + r * 8, 42, 4, Pal.Hex("8a6040")); cr.Line(1, 5 + r * 8, 42, 5 + r * 8, Pal.Hex("a87a52")); for (int x = 4; x < 42; x += 7) { var g = Pal.Hex("5fa04a"); cr.Rect(x, 2 + r * 8, 1, 4, g); cr.Set(x - 1, 2 + r * 8, Lt(g)); cr.Set(x + 1, 1 + r * 8, Lt(g)); cr.Set(x - 2, 3 + r * 8, g); cr.Set(x + 2, 2 + r * 8, g); if ((x + r) % 3 != 0) cr.Circle(x + 0.5f, 6 + r * 8, 1.5f, Pal.Hex(r == 1 ? "ff9a4a" : "e8605a")); } } T["crops"] = cr.ToTexture();
        var tw = new Canvas(16, 26); for (int y = 0; y < 24; y++) tw.Rect(1, 1 + y, 14, 1, Pal.Hex(y / 3 % 2 == 0 ? "ff8a7a" : "fff4e0")); T["towel"] = tw.ToTexture();
        var pc = new Canvas(34, 24); for (int y = 0; y < 20; y++) for (int x = 0; x < 30; x++) pc.Set(2 + x, 2 + y, Pal.Hex((x / 4 + y / 4) % 2 == 0 ? "e86a6a" : "fff4e8")); pc.Rect(8, 5, 9, 7, Pal.Hex("b07a48")); pc.Rect(8, 5, 9, 2, Pal.Hex("d8a468")); pc.Circle(22, 9, 2.4f, Pal.Hex("fff6d8")); pc.Circle(22, 9, 1.2f, Pal.Hex("ffc050")); pc.Circle(24, 15, 2, Pal.Hex("6ab84a")); T["picnic"] = pc.ToTexture();
        var (body, lips) = Mount.Paint(); T["mount"] = body.ToTexture(); T["mount_lips"] = lips.ToTexture();
    }
}

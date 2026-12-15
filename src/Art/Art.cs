using Raylib_cs;

namespace Driftwood;

/// <summary>All non-character, non-fish pixel art. Built once at start-up.</summary>
public static class Art
{
    public static readonly Dictionary<string, Canvas[]> Tiles = new();
    public static readonly Dictionary<string, Texture2D> T = new();
    public static readonly Dictionary<string, Texture2D[]> Anim = new();
    public static readonly Dictionary<string, Texture2D> Icons = new();
    public static Texture2D Light, Beam, White;

    public static readonly string[] IconNames =
    {
        "coin", "star", "sun", "moon", "cloud", "rain", "fog", "bag", "worm", "rod", "lock", "heart", "book", "fish",
        "map", "quest", "tea", "coffee", "shard", "anchor", "gnome", "chest", "gear", "boat", "excl", "question",
        "hat", "hand", "check", "starfall", "music", "trophy", "clock", "relic", "sparkle",
    };

    public static int StableHash(string s)
    {
        unchecked
        {
            int h = 23;
            foreach (char c in s) h = h * 31 + c;
            return h & 0x7fffffff;
        }
    }

    public static void Build()
    {
        BuildTiles();
        T["tree_oak"] = Tree("oak").ToTexture();
        T["tree_blossom"] = Tree("blossom").ToTexture();
        T["tree_apple"] = Tree("apple").ToTexture();
        T["tree_pine"] = Tree("pine").ToTexture();
        T["tree_snowpine"] = Tree("snowpine").ToTexture();
        T["tree_dead"] = Tree("dead").ToTexture();
        T["tree_willow"] = Tree("willow").ToTexture();
        T["tree_palm"] = Tree("palm").ToTexture();
        T["tree_starpalm"] = Tree("starpalm").ToTexture();
        T["bush"] = Bush("5d9e4f", false).ToTexture();
        T["bush_berry"] = Bush("5d9e4f", true).ToTexture();
        T["bush_snow"] = Bush("e8f0f8", false).ToTexture();
        foreach (var (k, c) in new[] { ("grey", "9a9aa4"), ("snow", "c8d4e0"), ("dark", "4a3e44"), ("moss", "7a8a5a"), ("sand", "d8c090"), ("star", "b0a8d8") })
            T["boulder_" + k] = Boulder(c).ToTexture();
        T["shop"] = House("c8574a", "9a3e36", "c8955a", "a87440", sign: true).ToTexture();
        T["cottage"] = House("5a7ac0", "3e5a96", "e8d0a8", "c8ac80", chimney: true).ToTexture();
        T["hut"] = House("7a8aa8", "5a6a88", "9a7a5a", "7a5a3a", snow: true, chimney: true).ToTexture();
        T["forge"] = House("4a3a3a", "2e2424", "7a6a6a", "5a4a4a", chimney: true).ToTexture();
        T["shack"] = House("6a7a4a", "4a5a34", "8a7050", "6a5038").ToTexture();
        T["tiki"] = Tiki().ToTexture();
        T["stall"] = Stall().ToTexture();
        T["lighthouse"] = Lighthouse(false).ToTexture();
        T["lighthouse_lit"] = Lighthouse(true).ToTexture();
        T["tent"] = Tent().ToTexture();
        T["lantern"] = Lantern().ToTexture();
        T["sign"] = Sign().ToTexture();
        T["barrel"] = Barrel().ToTexture();
        T["crate"] = Crate().ToTexture();
        T["chest"] = Chest(false).ToTexture();
        T["chest_open"] = Chest(true).ToTexture();
        T["mound"] = Mound().ToTexture();
        T["gnome"] = GnomeStatue().ToTexture();
        T["duck_statue"] = DuckStatue().ToTexture();
        T["mirror"] = Mirror().ToTexture();
        T["well"] = Well().ToTexture();
        T["bench"] = Bench().ToTexture();
        T["bobber"] = Bobber("e64640").ToTexture();
        T["reeds"] = Reeds().ToTexture();
        T["flowers"] = FlowerPatch().ToTexture();
        T["coral1"] = Coral("ff7aa0").ToTexture();
        T["coral2"] = Coral("ffb040").ToTexture();
        T["shell"] = Shell().ToTexture();
        T["post"] = Post().ToTexture();
        T["mailbox"] = Mailbox().ToTexture();
        T["fence"] = Fence().ToTexture();
        T["pot"] = FlowerPot().ToTexture();
        T["altar"] = Altar().ToTexture();
        T["lamp_off"] = MarshLamp(false).ToTexture();
        T["lamp_on"] = MarshLamp(true).ToTexture();
        T["star_stone"] = StarStone(false).ToTexture();
        T["star_stone_on"] = StarStone(true).ToTexture();
        T["necklace"] = Necklace().ToTexture();
        Anim["campfire"] = CampfireFrames().Select(c => c.ToTexture()).ToArray();
        Anim["cat"] = CatFrames().Select(c => c.ToTexture()).ToArray();
        foreach (var b in Items.Boats)
        {
            T["boat_" + b.Id + "_h"] = Boat(b.Id, false).ToTexture();
            T["boat_" + b.Id + "_v"] = Boat(b.Id, true).ToTexture();
        }
        BuildIcons();
        Light = LightTex(64).ToTexture();
        Raylib.SetTextureFilter(Light, TextureFilter.Bilinear);
        Beam = BeamTex().ToTexture();
        Raylib.SetTextureFilter(Beam, TextureFilter.Bilinear);
        var w = new Canvas(4, 4); w.Fill(Color.White); White = w.ToTexture();
    }

    // ------------------------------------------------------------------ tiles
    public static readonly string[] TileNames = { "grass", "sand", "whitesand", "starsand", "snow", "ice", "rock", "mud", "path", "plank_h", "plank_v", "moss" };

    static void Speckle(Canvas c, Random r, Color[] cols, int n)
    {
        for (int i = 0; i < n; i++) c.Set(r.Next(16), r.Next(16), cols[r.Next(cols.Length)]);
    }

    static void BuildTiles()
    {
        var r = new Random(42);
        foreach (var name in TileNames)
        {
            var arr = new Canvas[4];
            for (int v = 0; v < 4; v++)
            {
                var c = new Canvas(16, 16);
                switch (name)
                {
                    case "grass":
                        c.Fill(Pal.Hex("8bc06a"));
                        Speckle(c, r, new[] { Pal.Hex("7cb35e"), Pal.Hex("9ccd7a") }, 22);
                        for (int i = 0; i < 2 + v % 2; i++)
                        {
                            int x = r.Next(1, 14), y = r.Next(2, 15);
                            var g = Pal.Hex("6fa356");
                            c.Set(x, y, g); c.Set(x + 2, y, g); c.Set(x + 1, y + 1, g);
                        }
                        break;
                    case "moss":
                        c.Fill(Pal.Hex("6f8a50"));
                        Speckle(c, r, new[] { Pal.Hex("5f7a44"), Pal.Hex("7f9a5a"), Pal.Hex("8a9a58") }, 26);
                        break;
                    case "sand":
                        c.Fill(Pal.Hex("f0d9a0"));
                        Speckle(c, r, new[] { Pal.Hex("e4c88a"), Pal.Hex("f8e8bc") }, 26);
                        if (v == 3) c.Set(r.Next(3, 13), r.Next(3, 13), Pal.Hex("c8a878"));
                        break;
                    case "whitesand":
                        c.Fill(Pal.Hex("faf0d8"));
                        Speckle(c, r, new[] { Pal.Hex("f0e2c4"), Pal.Hex("fff8ea"), Pal.Hex("f8d8d0") }, 24);
                        break;
                    case "starsand":
                        c.Fill(Pal.Hex("e8e0f4"));
                        Speckle(c, r, new[] { Pal.Hex("d8cce8"), Pal.Hex("f8f4ff"), Pal.Hex("c8bce0") }, 24);
                        if (v % 2 == 0) c.Set(r.Next(2, 14), r.Next(2, 14), Pal.Hex("fff4b0"));
                        break;
                    case "snow":
                        c.Fill(Pal.Hex("eef4fa"));
                        Speckle(c, r, new[] { Pal.Hex("dce8f2"), Pal.Hex("ffffff"), Pal.Hex("d2e0ee") }, 20);
                        break;
                    case "ice":
                        c.Fill(Pal.Hex("bfe3f2"));
                        for (int i = 0; i < 3; i++) c.Set(3 + i + v * 2, 4 + i, Pal.Hex("e8f8ff"));
                        {
                            int x = r.Next(2, 12), y = r.Next(6, 14);
                            for (int i = 0; i < 4; i++) c.Set(Math.Min(15, x + i), y + i % 2, Pal.Hex("9ccbe0"));
                        }
                        break;
                    case "rock":
                        c.Fill(Pal.Hex("5e4e56"));
                        Speckle(c, r, new[] { Pal.Hex("6e5e66"), Pal.Hex("4e4048"), Pal.Hex("685860") }, 30);
                        if (v == 2) c.Set(r.Next(2, 14), r.Next(2, 14), Pal.Hex("b0503a"));
                        break;
                    case "mud":
                        c.Fill(Pal.Hex("6f7c48"));
                        Speckle(c, r, new[] { Pal.Hex("5f6c3e"), Pal.Hex("808e58"), Pal.Hex("7a6a40") }, 28);
                        break;
                    case "path":
                        c.Fill(Pal.Hex("d8b88a"));
                        Speckle(c, r, new[] { Pal.Hex("c8a476"), Pal.Hex("e6cca0") }, 24);
                        for (int i = 0; i < 2; i++)
                        {
                            int x = r.Next(1, 14), y = r.Next(1, 14);
                            c.Set(x, y, Pal.Hex("b8946a")); c.Set(x + 1, y, Pal.Hex("a8845a"));
                        }
                        break;
                    case "plank_h":
                    case "plank_v":
                        c.Fill(Pal.Hex("b9844f"));
                        for (int b = 0; b < 3; b++)
                        {
                            var tone = new[] { Pal.Hex("b9844f"), Pal.Hex("c48f58"), Pal.Hex("ad7a48") }[(b + v) % 3];
                            c.Rect(0, b * 5 + 1, 16, 4, tone);
                            for (int x = 0; x < 16; x++) c.Set(x, b * 5, Pal.Hex("7d522f"));
                            for (int i = 0; i < 2; i++) c.Set(r.Next(16), b * 5 + 2 + r.Next(2), Pal.Hex("a06c3e"));
                            c.Set(1, b * 5 + 2, Pal.Hex("5a3a22"));
                            c.Set(14, b * 5 + 2, Pal.Hex("5a3a22"));
                        }
                        for (int x = 0; x < 16; x++) c.Set(x, 15, Pal.Hex("7d522f"));
                        if (name == "plank_v") c = c.Rot90();
                        break;
                }
                arr[v] = c;
            }
            Tiles[name] = arr;
        }
    }

    // ------------------------------------------------------------------ nature
    static Canvas Canopy(int w, int h, (float cx, float cy, float r)[] circles, Color b, Color d, Color l, int seed,
        Color[] accents = null, int accentCount = 0)
    {
        var rng = new Random(seed);
        var c = new Canvas(w, h);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float best = 99;
                foreach (var (cx, cy, r) in circles)
                {
                    float dd = (x + 0.5f - cx) * (x + 0.5f - cx) + (y + 0.5f - cy) * (y + 0.5f - cy);
                    if (dd <= r * r)
                    {
                        float lx = MathF.Sqrt((x + 0.5f - (cx - r * 0.35f)) * (x + 0.5f - (cx - r * 0.35f)) + (y + 0.5f - (cy - r * 0.4f)) * (y + 0.5f - (cy - r * 0.4f))) / r;
                        best = Math.Min(best, lx);
                    }
                }
                if (best < 99)
                {
                    float n = (float)rng.NextDouble() * 0.25f;
                    c.Set(x, y, best + n < 0.55f ? l : best + n < 1.05f ? b : d);
                }
            }
        if (accents != null)
        {
            var pts = new List<(int, int)>();
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) if (c.Solid(x, y)) pts.Add((x, y));
            for (int i = 0; i < accentCount && pts.Count > 0; i++)
            {
                var p = pts[rng.Next(pts.Count)];
                c.Set(p.Item1, p.Item2, accents[rng.Next(accents.Length)]);
            }
        }
        return c;
    }

    static void Trunk(Canvas c, int x, int y, int w, int h, string col = "7a5034")
    {
        var cc = Pal.Hex(col);
        c.Rect(x, y, w, h, cc);
        for (int j = y; j < y + h; j++) c.Set(x + w - 1, j, Pal.Shade(cc, 0.75f));
    }

    public static Canvas Tree(string kind)
    {
        switch (kind)
        {
            case "oak":
            case "blossom":
            case "apple":
            {
                var c = new Canvas(28, 36);
                Trunk(c, 12, 22, 4, 12);
                Color b, d, l; Color[] acc = null; int n = 0;
                if (kind == "blossom") { b = Pal.Hex("f3a6c0"); d = Pal.Hex("d77fa0"); l = Pal.Hex("ffd0e0"); acc = new[] { Color.White, Pal.Hex("ffe0ec") }; n = 14; }
                else
                {
                    b = Pal.Hex("5d9e4f"); d = Pal.Hex("467a3f"); l = Pal.Hex("7cbf63");
                    if (kind == "apple") { acc = new[] { Pal.Hex("e8504a"), Pal.Hex("ff7a5a") }; n = 7; }
                }
                c.Blit(Canopy(28, 28, new[] { (14f, 12f, 9.5f), (8f, 16f, 7f), (20f, 16f, 7f) }, b, d, l, StableHash(kind), acc, n), 0, 1);
                return c.Outlined(Pal.Outline);
            }
            case "pine":
            case "snowpine":
            {
                var c = new Canvas(24, 38);
                Trunk(c, 10, 29, 4, 8, "6a4430");
                var b = Pal.Hex("3f7a5a"); var d = Pal.Hex("2f5e46");
                foreach (var (top, bot, half) in new[] { (3, 13, 6), (9, 21, 8), (16, 30, 10) })
                    for (int y = top; y < bot; y++)
                    {
                        float t = (y - top) / (float)Math.Max(1, bot - top - 1);
                        int hw = (int)(1 + half * t);
                        for (int x = 12 - hw; x < 12 + hw; x++)
                        {
                            var col = x >= 12 + hw / 3 ? d : b;
                            if (kind == "snowpine" && (y - top) < 2 + (Math.Abs(x - 12) < hw - 1 ? 1 : 0)) col = Pal.Hex("f4f8fc");
                            c.Set(x, y, col);
                        }
                    }
                return c.Outlined(Pal.Outline);
            }
            case "dead":
            {
                var c = new Canvas(24, 32);
                var col = Pal.Hex("3e3236");
                c.Line(12, 30, 12, 9, col, 3);
                c.Line(12, 17, 5, 10, col, 2);
                c.Line(12, 14, 19, 7, col, 2);
                c.Line(6, 11, 4, 6, col);
                c.Line(18, 8, 20, 4, col);
                c.Line(12, 10, 13, 4, col);
                foreach (var (x, y) in new[] { (5, 10), (19, 7), (13, 5) }) c.Set(x, y, Pal.Hex("ff7a3a"));
                return c.Outlined(Pal.Outline);
            }
            case "willow":
            {
                var c = new Canvas(30, 36);
                Trunk(c, 13, 22, 4, 12, "5a4a34");
                var b = Pal.Hex("7a9a4a"); var d = Pal.Hex("5a7a3a"); var l = Pal.Hex("9aba62");
                c.Blit(Canopy(30, 26, new[] { (15f, 11f, 9.5f), (9f, 14f, 6.5f), (21f, 14f, 6.5f) }, b, d, l, 5), 0, 0);
                for (int x = 5; x < 26; x += 3)
                {
                    int ln = 5 + (x * 7) % 6;
                    for (int y = 17; y < 17 + ln && y < 36; y++) c.Set(x, y, (x / 3) % 2 == 1 ? d : b);
                }
                return c.Outlined(Pal.Outline);
            }
            case "palm":
            case "starpalm":
            {
                var c = new Canvas(30, 40);
                var trunk = Pal.Hex(kind == "palm" ? "a8804a" : "b8a0c8");
                for (int y = 12; y < 38; y++)
                {
                    int x = 14 + (int)MathF.Round(MathF.Sin(y * 0.12f) * 2);
                    c.Rect(x, y, 3, 1, y % 3 == 0 ? Pal.Shade(trunk, 0.8f) : trunk);
                }
                var leaf = Pal.Hex(kind == "palm" ? "4aa84a" : "8a7ad8");
                var leafD = Pal.Shade(leaf, 0.75f);
                foreach (var (dx, dy) in new[] { (-12, 3), (12, 3), (-9, -6), (9, -6), (-4, 8), (5, 8), (0, -9) })
                {
                    for (int i = 0; i <= 12; i++)
                    {
                        float t = i / 12f;
                        int x = 15 + (int)(dx * t), y = 12 + (int)(dy * t + 4 * t * t * (dy > 0 ? 0.3f : 1));
                        c.Set(x, y, leaf); c.Set(x, y + 1, leafD);
                        if (i % 2 == 0) c.Set(x + (dx > 0 ? 0 : 0), y + 2, leafD);
                    }
                }
                c.Circle(15.5f, 13, 2.2f, Pal.Hex(kind == "palm" ? "7a5034" : "fff4b0"));
                return c.Outlined(Pal.Outline);
            }
        }
        throw new Exception(kind);
    }

    static Canvas Bush(string col, bool berries)
    {
        var b = Pal.Hex(col);
        var c = Canopy(16, 12, new[] { (8f, 7f, 5.5f), (4.5f, 8f, 3.5f), (11.5f, 8f, 3.5f) }, b, Pal.Shade(b, 0.78f), Pal.Shade(b, 1.15f), 9,
            berries ? new[] { Pal.Hex("e04a6a"), Pal.Hex("ff7a9a") } : null, berries ? 6 : 0);
        return c.Pad(1).Outlined(Pal.Outline);
    }

    static Canvas Boulder(string col)
    {
        var c = new Canvas(16, 13);
        var b = Pal.Hex(col);
        for (int y = 0; y < 13; y++)
            for (int x = 0; x < 16; x++)
            {
                float dx = (x + 0.5f - 8) / 6.5f, dy = (y + 0.5f - 7.5f) / 4.8f;
                if (dx * dx + dy * dy <= 1)
                    c.Set(x, y, dx + dy < -0.5f ? Pal.Shade(b, 1.2f) : dx + dy > 0.6f ? Pal.Shade(b, 0.8f) : b);
            }
        return c.Outlined(Pal.Outline);
    }

    static Canvas Reeds()
    {
        var c = new Canvas(14, 16);
        var r = new Random(3);
        for (int i = 0; i < 5; i++)
        {
            int x = 2 + i * 2 + r.Next(2), h = r.Next(7, 13);
            for (int y = 15; y > 15 - h; y--) c.Set(x, y, Pal.Hex("4a7a30"));
            c.Rect(x, 15 - h, 1, 3, Pal.Hex("7a5034"));
        }
        return c;
    }

    static Canvas FlowerPatch()
    {
        var c = new Canvas(16, 10);
        var cols = new[] { "ff8fb0", "fff27a", "ffffff", "b49cff", "ff9a5a" };
        var r = new Random(8);
        for (int i = 0; i < 5; i++)
        {
            int x = 2 + i * 3, y = 3 + r.Next(4);
            c.Line(x, y + 1, x, 9, Pal.Hex("5f9448"));
            var col = Pal.Hex(cols[r.Next(cols.Length)]);
            c.Set(x - 1, y, col); c.Set(x + 1, y, col); c.Set(x, y - 1, col); c.Set(x, y + 1, col);
            c.Set(x, y, Pal.Hex("ffd050"));
        }
        return c;
    }

    static Canvas Coral(string col)
    {
        var c = new Canvas(14, 14);
        var b = Pal.Hex(col);
        c.Line(7, 13, 7, 4, b, 2);
        c.Line(7, 9, 3, 5, b, 2);
        c.Line(7, 8, 11, 3, b, 2);
        c.Line(3, 5, 2, 2, b);
        c.Line(11, 3, 12, 1, b);
        return c.Outlined(Pal.Shade(b, 0.5f));
    }

    static Canvas Shell()
    {
        var c = new Canvas(8, 7);
        c.Ellipse(4, 4, 3.5f, 2.8f, Pal.Hex("ffd0c0"));
        for (int x = 2; x < 7; x += 2) c.Line(4, 6, x, 2, Pal.Hex("e8a898"));
        return c.Outlined(Pal.Hex("b87868"));
    }

    // ------------------------------------------------------------------ buildings
    static void Window(Canvas s, int x, int y, int w = 9, int h = 8)
    {
        s.Rect(x - 1, y - 1, w + 2, h + 2, Pal.Hex("5a3a24"));
        s.Rect(x, y, w, h, Pal.Hex("ffe39a"));
        s.Rect(x, y, w / 2, h / 2, Pal.Hex("fff4c8"));
        s.Line(x + w / 2, y, x + w / 2, y + h - 1, Pal.Hex("5a3a24"));
        s.Line(x, y + h / 2, x + w - 1, y + h / 2, Pal.Hex("5a3a24"));
    }

    static Canvas House(string roof, string roofD, string wall, string wallD, bool snow = false, bool chimney = false, bool sign = false)
    {
        int w = 60, h = 58;
        var s = new Canvas(w, h);
        s.Rect(7, 27, 46, 29, Pal.Hex(wall));
        for (int y = 30; y < 56; y += 4) s.Line(7, y, 52, y, Pal.Hex(wallD));
        s.Rect(25, 39, 10, 17, Pal.Hex("6b4430"));
        s.Rect(26, 40, 8, 16, Pal.Hex("7d5238"));
        s.Set(32, 47, Pal.Hex("ffd050"));
        s.Rect(23, 55, 14, 2, Pal.Hex("8a8a90"));
        Window(s, 12, 34);
        Window(s, 39, 34);
        if (chimney)
        {
            s.Rect(41, 6, 6, 12, Pal.Hex("8a7a7a"));
            s.Rect(40, 5, 8, 3, Pal.Hex("6a5a5a"));
        }
        s.Poly(new[] { (1f, 29f), (10f, 7f), (50f, 7f), (59f, 29f) }, Pal.Hex(roof));
        int i = 0;
        for (int y = 11; y < 29; y += 4, i++)
        {
            int inset = (int)(10 - (y - 7) * 9 / 22f);
            s.Line(inset + 1, y, w - inset - 2, y, Pal.Hex(roofD));
            for (int x = inset + 3 + (i % 2) * 3; x < w - inset - 3; x += 6) s.Set(x, y - 1, Pal.Hex(roofD));
        }
        if (snow)
        {
            s.Poly(new[] { (9f, 9f), (10f, 7f), (50f, 7f), (51f, 9f) }, Pal.Hex("f4f8fc"));
            for (int x = 4; x < 56; x += 3) s.Line(x, 26, x, x % 2 == 1 ? 28 : 27, Pal.Hex("f4f8fc"));
        }
        if (sign)
        {
            s.Rect(18, 13, 24, 11, Pal.Hex("5a3a24"));
            s.Rect(19, 14, 22, 9, Pal.Paper);
            foreach (var (x, y) in new[] { (23, 18), (24, 17), (25, 17), (26, 17), (27, 17), (28, 18), (27, 19), (26, 19), (25, 19), (24, 19), (29, 17), (29, 19), (30, 16), (30, 20) })
                s.Set(x, y, Pal.Hex("3a8ab8"));
            for (int x = 32; x < 38; x++) s.Set(x, 18, Pal.Hex("9a6a3a"));
            s.Set(35, 17, Pal.Hex("9a6a3a"));
        }
        return s.Outlined(Pal.Outline);
    }

    static Canvas Tiki()
    {
        var s = new Canvas(56, 52);
        foreach (int x in new[] { 8, 26, 45 }) s.Rect(x, 22, 3, 28, Pal.Hex("7a5034"));
        s.Rect(5, 36, 46, 10, Pal.Hex("c8a070"));
        for (int x = 5; x < 51; x += 4) s.Line(x, 36, x, 45, Pal.Hex("a88050"));
        s.Poly(new[] { (0f, 26f), (28f, 2f), (56f, 26f) }, Pal.Hex("d8b860"));
        for (int y = 6; y < 26; y += 3)
        {
            float half = (y - 2) * 28f / 24f;
            for (int x = (int)(28 - half); x < 28 + half; x += 2) s.Set(x, y, Pal.Hex("b89840"));
        }
        for (int x = 1; x < 55; x += 3) s.Line(x, 26, x, 28 + (x % 2), Pal.Hex("b89840"));
        // fish on display
        foreach (var (x, col) in new[] { (12, "ff8a2a"), (22, "3a6ad8"), (32, "5ad0c0"), (41, "ff5a7a") })
        {
            s.Rect(x, 32, 6, 3, Pal.Hex(col));
            s.Set(x - 1, 31, Pal.Hex(col)); s.Set(x - 1, 35, Pal.Hex(col));
        }
        return s.Outlined(Pal.Outline);
    }

    static Canvas Stall()
    {
        int w = 56, h = 46;
        var s = new Canvas(w, h);
        foreach (int x in new[] { 6, 47 }) s.Rect(x, 13, 3, 31, Pal.Hex("7a5034"));
        s.Rect(4, 29, 48, 10, Pal.Hex("b9844f"));
        s.Rect(4, 37, 48, 4, Pal.Hex("9a6a3e"));
        s.Line(4, 29, 51, 29, Pal.Hex("7d522f"));
        string[] cols = { "5a9ad0", "e8805a", "b8c8d8", "e0c050" };
        for (int i = 0; i < 4; i++)
        {
            int fx = 9 + i * 11;
            var col = Pal.Hex(cols[i]);
            s.Rect(fx, 25, 7, 4, col);
            s.Set(fx - 1, 26, col); s.Set(fx - 2, 25, col); s.Set(fx - 2, 28, col);
            s.Set(fx + 5, 26, Pal.Outline);
        }
        for (int i = 0; i < 9; i++)
        {
            var col = Pal.Hex(i % 2 == 0 ? "e8604a" : "fff4e0");
            s.Poly(new[] { (3f + i * 6, 5f), (9f + i * 6, 5f), (9f + i * 6, 16f), (3f + i * 6, 16f) }, col);
            s.Poly(new[] { (3f + i * 6, 16f), (9f + i * 6, 16f), (6f + i * 6, 19f) }, col);
        }
        s.Line(3, 5, 55, 5, Pal.Hex("9a3e36"));
        return s.Outlined(Pal.Outline);
    }

    static Canvas Tent()
    {
        var s = new Canvas(44, 38);
        s.Poly(new[] { (2f, 36f), (22f, 4f), (42f, 36f) }, Pal.Hex("3a3a6a"));
        s.Poly(new[] { (16f, 36f), (22f, 18f), (28f, 36f) }, Pal.Hex("1a1a3a"));
        for (int y = 8; y < 36; y += 5) s.Line(22, 4, 22 - (y - 4) * 20 / 32, y, Pal.Hex("4a4a8a"));
        foreach (var (x, y) in new[] { (12, 26), (30, 22), (20, 12), (33, 31) }) { s.Set(x, y, Pal.Hex("fff4b0")); s.Set(x + 1, y, Pal.Hex("fff4b0")); }
        s.Circle(22, 3, 2, Pal.Hex("ffe080"));
        return s.Outlined(Pal.Outline);
    }

    static Canvas Lighthouse(bool lit)
    {
        var s = new Canvas(34, 86);
        for (int y = 26; y < 84; y++)
        {
            float t = (y - 26) / 58f;
            int half = (int)(7 + t * 6);
            for (int x = 17 - half; x < 17 + half; x++)
                s.Set(x, y, ((y - 26) / 9) % 2 == 0 ? Pal.Hex("f0ece0") : Pal.Hex("d84a4a"));
            s.Set(17 + half - 1, y, Pal.Shade(s.Get(17 + half - 2, y), 0.8f));
        }
        s.Rect(13, 70, 8, 14, Pal.Hex("5a3a24"));
        s.Rect(9, 14, 16, 12, Pal.Hex("3a3a4a"));
        s.Rect(11, 16, 12, 9, lit ? Pal.Hex("fff4a0") : Pal.Hex("4a5a6a"));
        if (lit) s.Rect(12, 17, 5, 4, Color.White);
        s.Rect(7, 25, 20, 3, Pal.Hex("2a2a3a"));
        s.Poly(new[] { (8f, 14f), (17f, 4f), (26f, 14f) }, Pal.Hex("c84040"));
        s.Rect(16, 1, 2, 4, Pal.Hex("2a2a3a"));
        return s.Outlined(Pal.Outline);
    }

    static Canvas Lantern()
    {
        var s = new Canvas(10, 24);
        s.Rect(4, 8, 2, 15, Pal.Hex("5a3a24"));
        s.Rect(3, 21, 4, 2, Pal.Hex("4a3020"));
        s.Rect(2, 2, 6, 7, Pal.Hex("3a2a2a"));
        s.Rect(3, 3, 4, 5, Pal.Hex("ffe080"));
        s.Rect(3, 3, 2, 2, Pal.Hex("fff4c0"));
        s.Rect(1, 1, 8, 2, Pal.Hex("3a2a2a"));
        return s.Outlined(Pal.Outline);
    }

    static Canvas Sign()
    {
        var s = new Canvas(16, 16);
        s.Rect(7, 9, 2, 6, Pal.Hex("7a5034"));
        s.Rect(1, 2, 14, 8, Pal.Hex("b9844f"));
        s.Line(3, 5, 12, 5, Pal.Hex("8a5a34"));
        s.Line(3, 7, 10, 7, Pal.Hex("8a5a34"));
        return s.Outlined(Pal.Outline);
    }

    static Canvas Barrel()
    {
        var s = new Canvas(12, 14);
        s.Rect(1, 1, 10, 12, Pal.Hex("a8703e"));
        s.Rect(2, 1, 3, 12, Pal.Hex("c48a50"));
        foreach (int y in new[] { 3, 9 }) s.Line(1, y, 10, y, Pal.Hex("5a5a60"));
        s.Rect(2, 0, 8, 2, Pal.Hex("7a5034"));
        return s.Pad(1).Outlined(Pal.Outline);
    }

    static Canvas Crate()
    {
        var s = new Canvas(12, 11);
        s.Rect(0, 0, 12, 11, Pal.Hex("b9844f"));
        s.RectLine(0, 0, 12, 11, Pal.Hex("7d522f"));
        s.Line(0, 0, 11, 10, Pal.Hex("7d522f"));
        s.Line(0, 5, 11, 5, Pal.Hex("8a5a34"));
        return s.Pad(1).Outlined(Pal.Outline);
    }

    static Canvas Chest(bool open)
    {
        var s = new Canvas(16, 14);
        var b = Pal.Hex("9a6a3a"); var g = Pal.Hex("ffd050");
        s.Rect(1, 6, 14, 7, b);
        if (!open)
        {
            s.Rect(1, 2, 14, 4, Pal.Shade(b, 1.2f));
            s.Line(1, 6, 14, 6, g);
            s.Rect(7, 5, 2, 3, g);
        }
        else
        {
            s.Rect(1, 0, 14, 3, Pal.Shade(b, 0.8f));
            s.Rect(2, 4, 12, 3, Pal.Hex("ffe890"));
            s.Set(4, 4, Color.White); s.Set(10, 5, Color.White);
        }
        s.Line(1, 6, 1, 12, g); s.Line(14, 6, 14, 12, g);
        return s.Pad(1).Outlined(Pal.Outline);
    }

    /// <summary>Barely-there loose soil with a twig in it (same size as the chest that's buried there).</summary>
    static Canvas Mound()
    {
        var s = new Canvas(18, 16);
        var d = Pal.Hex("7a9a58"); var e = Pal.Hex("8a7a50");
        s.Rect(5, 12, 8, 2, d); s.Rect(4, 13, 10, 1, d);
        s.Set(6, 12, e); s.Set(9, 13, e); s.Set(11, 12, e);
        s.Set(8, 11, Pal.Hex("6a5038")); s.Set(8, 12, Pal.Hex("6a5038"));
        return s;
    }

    static Canvas GnomeStatue()
    {
        var s = new Canvas(10, 15);
        s.Poly(new[] { (2f, 6f), (5f, 0f), (8f, 6f) }, Pal.Hex("e04a4a"));
        s.Rect(3, 6, 4, 3, Pal.Hex("f6cfa8"));
        s.Rect(2, 8, 6, 3, Pal.Hex("f0f0f0"));
        s.Rect(2, 10, 6, 3, Pal.Hex("3a7ac0"));
        s.Rect(2, 13, 2, 2, Pal.Hex("5a3a24")); s.Rect(6, 13, 2, 2, Pal.Hex("5a3a24"));
        s.Set(4, 7, Pal.Outline); s.Set(6, 7, Pal.Outline);
        return s.Pad(1).Outlined(Pal.Outline);
    }

    static Canvas DuckStatue()
    {
        var s = new Canvas(30, 26);
        var y = Pal.Hex("ffd830"); var yd = Pal.Hex("e8b020");
        s.Ellipse(14, 18, 12, 7, y);
        s.Ellipse(19, 9, 6, 6, y);
        s.Ellipse(14, 20, 9, 4, yd);
        s.Poly(new[] { (24f, 9f), (29f, 10f), (24f, 12f) }, Pal.Hex("ff8a20"));
        s.Rect(20, 6, 2, 2, Pal.Outline);
        s.Set(20, 6, Color.White);
        s.Poly(new[] { (2f, 14f), (6f, 18f), (3f, 19f) }, y);
        return s.Pad(1).Outlined(Pal.Outline);
    }

    static Canvas Mirror()
    {
        var s = new Canvas(14, 22);
        s.Ellipse(7, 8, 6, 7.5f, Pal.Hex("9a6a3a"));
        s.Ellipse(7, 8, 4.5f, 6, Pal.Hex("bfe3f2"));
        s.Line(5, 4, 4, 7, Color.White);
        s.Rect(6, 15, 2, 5, Pal.Hex("7a5034"));
        s.Rect(3, 20, 8, 2, Pal.Hex("7a5034"));
        return s.Outlined(Pal.Outline);
    }

    static Canvas Altar()
    {
        var s = new Canvas(26, 28);
        s.Rect(3, 22, 20, 5, Pal.Hex("8a8a98"));
        s.Rect(5, 20, 16, 3, Pal.Hex("a0a0b0"));
        s.Rect(8, 9, 10, 12, Pal.Hex("9a9aaa"));
        s.Rect(9, 10, 2, 10, Pal.Hex("b0b0c0"));
        s.Rect(6, 7, 14, 3, Pal.Hex("7a7a8a"));
        s.Poly(new[] { (13f, 0f), (17f, 4f), (13f, 8f), (9f, 4f) }, Pal.Hex("b89cff"));
        s.Poly(new[] { (13f, 2f), (15f, 4f), (13f, 6f), (11f, 4f) }, Pal.Hex("ece4ff"));
        foreach (var (x, y) in new[] { (11, 13), (14, 15), (12, 17), (15, 12) }) s.Set(x, y, Pal.Hex("b89cff"));
        return s.Outlined(Pal.Outline);
    }

    static Canvas MarshLamp(bool lit)
    {
        var s = new Canvas(10, 22);
        s.Rect(4, 7, 2, 14, Pal.Hex("4a3a2a"));
        s.Rect(2, 1, 6, 7, Pal.Hex("3a4a3a"));
        s.Rect(3, 2, 4, 5, lit ? Pal.Hex("a0ffd0") : Pal.Hex("4a5a4a"));
        if (lit) s.Rect(3, 2, 2, 2, Color.White);
        s.Rect(1, 0, 8, 2, Pal.Hex("2a3a2a"));
        return s.Outlined(Pal.Outline);
    }

    static Canvas StarStone(bool lit)
    {
        var s = new Canvas(14, 16);
        s.Poly(new[] { (2f, 15f), (3f, 3f), (7f, 0f), (11f, 3f), (12f, 15f) }, Pal.Hex(lit ? "9a90c8" : "7a7890"));
        var c = Pal.Hex(lit ? "fff4b0" : "a8a4c0");
        foreach (var (x, y) in new[] { (5, 5), (8, 7), (6, 10), (9, 12), (5, 5) }) s.Set(x, y, c);
        s.Line(5, 5, 8, 7, Pal.A(c, 140)); s.Line(8, 7, 6, 10, Pal.A(c, 140)); s.Line(6, 10, 9, 12, Pal.A(c, 140));
        return s.Outlined(Pal.Outline);
    }

    static Canvas Necklace()
    {
        var s = new Canvas(12, 9);
        for (int i = 0; i < 9; i++) s.Set(2 + i, 2 + (int)(MathF.Sin(i * 0.4f) * 2.5f), Pal.Hex("ffe8c0"));
        s.Circle(6, 6, 2, Pal.Hex("fffaf0"));
        s.Set(5, 5, Pal.Hex("c8f0ff"));
        return s.Outlined(Pal.Hex("8a6a4a"));
    }

    static Canvas Well()
    {
        var s = new Canvas(22, 26);
        s.Rect(2, 14, 18, 10, Pal.Hex("9a9aa4"));
        for (int x = 2; x < 20; x += 4) s.Line(x, 14, x, 23, Pal.Hex("7a7a84"));
        s.Rect(3, 12, 16, 3, Pal.Hex("3a5a8a"));
        s.Rect(3, 3, 2, 11, Pal.Hex("7a5034")); s.Rect(17, 3, 2, 11, Pal.Hex("7a5034"));
        s.Poly(new[] { (0f, 4f), (11f, 0f), (22f, 4f) }, Pal.Hex("c8574a"));
        return s.Outlined(Pal.Outline);
    }

    static Canvas Bench()
    {
        var s = new Canvas(24, 12);
        s.Rect(0, 3, 24, 3, Pal.Hex("b9844f"));
        s.Rect(0, 7, 24, 2, Pal.Hex("a87444"));
        s.Rect(2, 9, 2, 3, Pal.Hex("5a3a24")); s.Rect(20, 9, 2, 3, Pal.Hex("5a3a24"));
        return s.Pad(1).Outlined(Pal.Outline);
    }

    static Canvas Post()
    {
        var s = new Canvas(6, 10);
        s.Rect(1, 0, 4, 10, Pal.Hex("6b4430"));
        s.Rect(1, 0, 4, 2, Pal.Hex("8a5a3a"));
        return s.Pad(1).Outlined(Pal.Outline);
    }

    static Canvas Mailbox()
    {
        var s = new Canvas(10, 16);
        s.Rect(4, 7, 2, 9, Pal.Hex("7a5034"));
        s.Rect(1, 1, 8, 6, Pal.Hex("5a7ac0"));
        s.Rect(7, 0, 2, 3, Pal.Hex("e04a4a"));
        return s.Outlined(Pal.Outline);
    }

    static Canvas Fence()
    {
        var s = new Canvas(16, 12);
        s.Rect(0, 3, 16, 2, Pal.Hex("c8a070")); s.Rect(0, 7, 16, 2, Pal.Hex("c8a070"));
        s.Rect(1, 1, 3, 11, Pal.Hex("e0c090")); s.Rect(12, 1, 3, 11, Pal.Hex("e0c090"));
        return s.Pad(1).Outlined(Pal.Outline);
    }

    static Canvas FlowerPot()
    {
        var s = new Canvas(10, 12);
        s.Poly(new[] { (1f, 6f), (9f, 6f), (8f, 12f), (2f, 12f) }, Pal.Hex("c8704a"));
        s.Circle(5, 3.5f, 3, Pal.Hex("5d9e4f"));
        s.Set(3, 2, Pal.Hex("ff8fb0")); s.Set(6, 3, Pal.Hex("fff27a")); s.Set(5, 1, Pal.Hex("ff8fb0"));
        return s.Pad(1).Outlined(Pal.Outline);
    }

    static IEnumerable<Canvas> CampfireFrames()
    {
        for (int f = 0; f < 3; f++)
        {
            var s = new Canvas(16, 16);
            foreach (var (x, y) in new[] { (2, 12), (13, 12), (4, 14), (11, 14), (7, 15), (2, 10), (13, 10) }) s.Circle(x, y, 1.2f, Pal.Hex("8a8a90"));
            s.Line(3, 13, 12, 10, Pal.Hex("7a5034"), 2);
            s.Line(3, 10, 12, 13, Pal.Hex("6a4430"), 2);
            int hs = new[] { 6, 7, 6 }[f], sway = new[] { 0, 1, -1 }[f];
            s.Poly(new[] { (4f, 12f), (11f, 12f), (8f + sway, 12f - hs - 2) }, Pal.Hex("ff7a2a"));
            s.Poly(new[] { (6f, 12f), (10f, 12f), (8f - sway, 12f - hs + 1) }, Pal.Hex("ffc040"));
            s.Set(8, 11, Pal.Hex("fff4c0"));
            yield return s;
        }
    }

    static IEnumerable<Canvas> CatFrames()
    {
        var o = Pal.Hex("f0a050"); var d = Pal.Hex("c87830"); var l = Pal.Hex("fcd8a0");
        for (int f = 0; f < 2; f++)
        {
            var s = new Canvas(16, 14);
            float ry = 3.3f + 0.5f * f;
            for (int y = 0; y < 14; y++)
                for (int x = 0; x < 16; x++)
                {
                    if (MathF.Pow((x + 0.5f - 9.5f) / 5.3f, 2) + MathF.Pow((y + 0.5f - 9.8f) / ry, 2) <= 1) s.Set(x, y, y >= 11 ? l : o);
                    if (MathF.Pow(x + 0.5f - 4.5f, 2) + MathF.Pow(y + 0.5f - 8.5f, 2) <= 9.5f) s.Set(x, y, o);
                }
            foreach (var (x, y) in new[] { (2, 5), (2, 4), (3, 5), (6, 5), (6, 4), (5, 5) }) s.Set(x, y, o);
            s.Set(2, 5, Pal.Hex("ff9aa0")); s.Set(6, 5, Pal.Hex("ff9aa0"));
            foreach (int sx in new[] { 9, 12 }) for (int y = (int)(9.8f - ry) + 1; y < (int)(9.8f - ry) + 3; y++) s.Set(sx, y, d);
            for (int x = 9; x < 15; x++) s.Set(x, 13, d);
            s.Set(15, 12, d); s.Set(15, 11, d);
            s = s.Outlined(Pal.Outline);
            s.Set(3, 8, Pal.Outline); s.Set(6, 8, Pal.Outline); s.Set(4, 9, Pal.Hex("e86a7a"));
            yield return s;
        }
    }

    public static Canvas Bobber(string col)
    {
        return Canvas.FromRows(new[] { "..k...", ".kwk..", "kwwwk.", "krrrk.", ".krk..", "..k..." },
            new() { ['k'] = Pal.Outline, ['w'] = Pal.Hex("fffaf0"), ['r'] = Pal.Hex(col) });
    }

    static Canvas Boat(string id, bool vertical)
    {
        // drawn facing right on a 36x22 canvas; vertical = rotated to face up
        var s = new Canvas(36, 22);
        string hullHex = id switch
        {
            "swan" => "f8f8f8", "sailboat" => "5a7ac0", "kayak" => "e8603a", "skiff" => "f0f0e8", "icebreaker" => "c83a3a",
            "gondola" => "2a2440", "duckboat" => "ffd830", _ => "a8784a",
        };
        var hull = Pal.Hex(hullHex);
        var hullD = Pal.Shade(hull, 0.72f);
        var inner = id switch
        {
            "swan" => Pal.Hex("e8e0f0"), "kayak" => Pal.Hex("3a3a4a"), "skiff" => Pal.Hex("a8c8e0"), "icebreaker" => Pal.Hex("d8d8e0"),
            "gondola" => Pal.Hex("8a2a4a"), "duckboat" => Pal.Hex("fff0a0"), _ => Pal.Hex("c89a62"),
        };
        if (id == "kayak")
        {
            s.Poly(new[] { (1f, 11f), (8f, 8f), (28f, 8f), (35f, 11f), (28f, 14f), (8f, 14f) }, hull);
            s.Poly(new[] { (1f, 11f), (35f, 11f), (28f, 14f), (8f, 14f) }, hullD);
            s.Ellipse(18, 11, 4, 2, inner);
            s.Line(18, 3, 18, 19, Pal.Hex("e8d8b0"));
            s.Rect(17, 2, 3, 3, Pal.Hex("5ab0e0")); s.Rect(17, 17, 3, 3, Pal.Hex("5ab0e0"));
        }
        else if (id == "gondola")
        {
            s.Poly(new[] { (1f, 9f), (6f, 7f), (28f, 7f), (34f, 3f), (35f, 5f), (30f, 11f), (28f, 15f), (6f, 15f) }, hull);
            s.Poly(new[] { (6f, 12f), (28f, 12f), (28f, 15f), (6f, 15f) }, hullD);
            s.Rect(8, 8, 18, 4, inner);
            for (int x = 6; x < 29; x += 2) s.Set(x, 7, Pal.Hex("ffd050"));
            s.Rect(33, 1, 2, 2, Pal.Hex("fff4b0"));
            s.Set(4, 6, Pal.Hex("ffd050")); s.Set(4, 5, Pal.Hex("ffd050"));
        }
        else
        {
            s.Poly(new[] { (3f, 6f), (26f, 5f), (34f, 11f), (26f, 17f), (3f, 16f), (1f, 11f) }, hull);
            s.Poly(new[] { (3f, 13f), (26f, 14f), (34f, 11f), (26f, 17f), (3f, 16f) }, hullD);
            s.Poly(new[] { (5f, 8f), (24f, 7.5f), (29f, 11f), (24f, 14.5f), (5f, 14f), (4f, 11f) }, inner);
        }
        if (id is "rowboat" or "sailboat")
            foreach (int x in new[] { 10, 18 }) s.Rect(x, 7, 2, 8, hullD);
        if (id == "sailboat") s.Rect(15, 0, 1, 12, Pal.Hex("5a3a24"));
        if (id is "swan" or "duckboat")
        {
            var neck = id == "swan" ? Pal.Hex("f8f8f8") : Pal.Hex("ffd830");
            s.Rect(28, 2, 3, 9, neck);
            s.Rect(29, 1, 4, 3, neck);
            s.Rect(33, 2, 2, 2, Pal.Hex("ff8a20"));
            s.Set(30, 2, Pal.Outline);
            s.Ellipse(8, 9, 4, 3, id == "swan" ? Pal.Hex("f0f0f8") : Pal.Hex("ffe060"));
        }
        if (id == "skiff")
        {
            s.Rect(5, 7, 9, 8, Pal.Hex("5a7ac0"));      // cabin
            s.Rect(6, 8, 7, 3, Pal.Hex("bfe3f2"));      // window
            s.Rect(0, 9, 3, 5, Pal.Hex("4a4a52"));      // outboard motor
            s.Rect(26, 10, 4, 2, Pal.Hex("e8603a"));    // stripe
        }
        if (id == "icebreaker")
        {
            s.Rect(6, 7, 12, 8, Pal.Hex("f4f4f8"));
            s.Rect(8, 8, 3, 2, Pal.Hex("5ab0e0")); s.Rect(13, 8, 3, 2, Pal.Hex("5ab0e0"));
            s.Rect(9, 3, 3, 5, Pal.Hex("2a2a3a"));      // funnel
            s.Line(3, 15, 32, 13, Pal.Hex("2a2a3a"));
        }
        var c = s.Outlined(Pal.Outline);
        if (vertical) c = c.Rot90().Rot90().Rot90();
        return c;
    }

    public static Canvas Sail()
    {
        var s = new Canvas(16, 18);
        s.Poly(new[] { (1f, 1f), (14f, 15f), (1f, 15f) }, Pal.Hex("fffaf0"));
        s.Line(1, 8, 8, 8, Pal.Hex("e0d8c8"));
        return s.Outlined(Pal.Outline);
    }

    // ------------------------------------------------------------------ icons
    static void BuildIcons()
    {
        foreach (var name in IconNames)
        {
            var s = new Canvas(12, 12);
            switch (name)
            {
                case "coin":
                    s.Circle(6, 6, 4.5f, Pal.Hex("e8a830")); s.Circle(6, 6, 3.4f, Pal.Hex("ffd050"));
                    s.Line(6, 4, 6, 8, Pal.Hex("e8a830")); s.Set(4, 4, Pal.Hex("fff4c0"));
                    break;
                case "star":
                case "starfall":
                {
                    var pts = new (float, float)[10];
                    for (int k = 0; k < 10; k++)
                    {
                        float r = k % 2 == 0 ? 5.2f : 2.3f, a = -MathF.PI / 2 + k * MathF.PI / 5;
                        pts[k] = (6 + MathF.Cos(a) * r, 6.3f + MathF.Sin(a) * r);
                    }
                    s.Poly(pts, Pal.Hex(name == "star" ? "ffd050" : "c8c0ff"));
                    if (name == "starfall") { s.Line(0, 0, 3, 3, Pal.Hex("fff4b0")); }
                    break;
                }
                case "sun":
                    for (int k = 0; k < 8; k++) { float a = k * MathF.PI / 4; s.Set((int)(6 + MathF.Cos(a) * 5), (int)(6 + MathF.Sin(a) * 5), Pal.Hex("ffb030")); }
                    s.Circle(6, 6, 3.2f, Pal.Hex("ffd050"));
                    break;
                case "moon":
                    s.Circle(6, 6, 4.5f, Pal.Hex("f4ecc8"));
                    s.Circle(8.2f, 4.8f, 3.4f, Pal.Clear);
                    break;
                case "cloud":
                case "rain":
                {
                    var col = name == "cloud" ? Pal.Hex("e8eef4") : Pal.Hex("a8b4c4");
                    s.Circle(4, 6, 2.4f, col); s.Circle(7, 5, 3.2f, col); s.Circle(9, 7, 2.2f, col); s.Rect(3, 6, 8, 3, col);
                    if (name == "rain") foreach (int x in new[] { 4, 7, 10 }) { s.Set(x - 1, 10, Pal.Hex("5aa8e8")); s.Set(x - 2, 11, Pal.Hex("5aa8e8")); }
                    break;
                }
                case "fog":
                    foreach (var (y, x0) in new[] { (3, 1), (6, 3), (9, 0) }) s.Line(x0, y, x0 + 9, y, Pal.Hex("d8dce4"));
                    break;
                case "bag":
                    s.Circle(6, 7, 4.5f, Pal.Hex("b9844f")); s.Rect(4, 2, 4, 3, Pal.Hex("9a6a3e")); s.Line(4, 4, 8, 4, Pal.Hex("5a3a24"));
                    break;
                case "worm":
                    for (int x = 2; x < 10; x++) { int y = 6 + (int)MathF.Round(MathF.Sin(x * 1.1f) * 1.5f); s.Set(x, y, Pal.Hex("e08a9a")); s.Set(x, y + 1, Pal.Hex("c86a7a")); }
                    break;
                case "rod":
                    s.Line(2, 10, 9, 2, Pal.Hex("a8784a")); s.Line(9, 2, 10, 8, Pal.Hex("e8e8e8")); s.Circle(4, 8, 1.2f, Pal.Hex("8a8a90"));
                    break;
                case "lock":
                    s.RectLine(4, 1, 4, 6, Pal.Hex("c8c8d0")); s.Rect(3, 5, 6, 5, Pal.Hex("ffd050"));
                    break;
                case "heart":
                    s.Blit(Canvas.FromRows(new[] { ".rr.rr.", "rrrrrrr", "rrrrrrr", ".rrrrr.", "..rrr..", "...r..." }, new() { ['r'] = Pal.Hex("ff6a8a") }), 2, 3);
                    break;
                case "book":
                    s.Rect(2, 2, 8, 9, Pal.Hex("5a7ac0")); s.Rect(3, 3, 6, 7, Pal.Paper); s.Line(6, 3, 6, 9, Pal.Hex("5a7ac0"));
                    break;
                case "fish":
                    s.Ellipse(6.5f, 6, 3.5f, 2.2f, Pal.Hex("5a9ad0")); s.Poly(new[] { (1f, 3f), (4f, 6f), (1f, 9f) }, Pal.Hex("5a9ad0")); s.Set(8, 5, Pal.Outline);
                    break;
                case "map":
                    s.Rect(1, 2, 10, 8, Pal.Hex("f4e4c1")); s.Line(4, 2, 4, 9, Pal.Hex("d8c090")); s.Line(8, 2, 8, 9, Pal.Hex("d8c090"));
                    s.Set(6, 5, Pal.Hex("e04a4a")); s.Set(6, 6, Pal.Hex("e04a4a")); s.Circle(3, 6, 1.2f, Pal.Hex("6ab85a"));
                    break;
                case "quest":
                    s.Rect(2, 1, 8, 10, Pal.Hex("f4e4c1")); s.Rect(1, 0, 10, 2, Pal.Hex("c8a070")); s.Rect(1, 10, 10, 2, Pal.Hex("c8a070"));
                    for (int y = 3; y < 9; y += 2) s.Line(3, y, 8, y, Pal.Hex("a08060"));
                    break;
                case "tea":
                    s.Rect(2, 5, 7, 6, Pal.Hex("f0f0f0")); s.Rect(3, 5, 5, 2, Pal.Hex("6ab85a")); s.RectLine(8, 6, 3, 3, Pal.Hex("f0f0f0"));
                    s.Set(4, 2, Pal.Hex("d0d0d0")); s.Set(5, 3, Pal.Hex("d0d0d0"));
                    break;
                case "coffee":
                    s.Rect(2, 4, 7, 7, Pal.Hex("c8704a")); s.Rect(3, 4, 5, 2, Pal.Hex("4a2a1a")); s.RectLine(8, 5, 3, 3, Pal.Hex("c8704a"));
                    break;
                case "shard":
                    s.Poly(new[] { (6f, 0f), (10f, 5f), (6f, 12f), (2f, 5f) }, Pal.Hex("a0e8ff")); s.Line(6, 1, 6, 10, Color.White);
                    break;
                case "anchor":
                    s.Line(6, 2, 6, 10, Pal.Hex("a0a8b8")); s.Line(3, 4, 9, 4, Pal.Hex("a0a8b8")); s.Circle(6, 1.5f, 1.4f, Pal.Hex("a0a8b8"));
                    s.Line(2, 8, 6, 10, Pal.Hex("a0a8b8")); s.Line(10, 8, 6, 10, Pal.Hex("a0a8b8"));
                    break;
                case "gnome":
                    s.Blit(GnomeStatue(), 0, -1);
                    break;
                case "chest":
                    s.Rect(1, 4, 10, 6, Pal.Hex("9a6a3a")); s.Rect(1, 2, 10, 3, Pal.Hex("b8804a")); s.Line(1, 5, 10, 5, Pal.Hex("ffd050")); s.Rect(5, 4, 2, 3, Pal.Hex("ffd050"));
                    break;
                case "gear":
                    s.Circle(6, 6, 4, Pal.Hex("a0a8b8")); s.Circle(6, 6, 1.6f, Pal.Clear);
                    foreach (var (x, y) in new[] { (6, 0), (6, 11), (0, 6), (11, 6) }) s.Set(x, y, Pal.Hex("a0a8b8"));
                    break;
                case "boat":
                    s.Poly(new[] { (1f, 6f), (11f, 6f), (9f, 10f), (3f, 10f) }, Pal.Hex("a8784a")); s.Line(6, 1, 6, 6, Pal.Hex("5a3a24"));
                    s.Poly(new[] { (6f, 1f), (10f, 5f), (6f, 5f) }, Pal.Hex("fffaf0"));
                    break;
                case "excl":
                    s.Rect(5, 1, 2, 7, Pal.Hex("ffd050")); s.Rect(5, 9, 2, 2, Pal.Hex("ffd050"));
                    break;
                case "question":
                    s.Blit(Canvas.FromRows(new[] { ".yyyy.", "y....y", ".....y", "...yy.", "..y...", "......", "..y..." }, new() { ['y'] = Pal.Hex("c0c0c0") }), 3, 2);
                    break;
                case "hat":
                    s.Ellipse(6, 8, 5, 2, Pal.Hex("f2cf6b")); s.Ellipse(6, 5.5f, 3, 3, Pal.Hex("f2cf6b")); s.Line(3, 7, 9, 7, Pal.Hex("c4673d"));
                    break;
                case "hand":
                    s.Rect(3, 5, 6, 6, Pal.Hex("f6cfa8")); for (int x = 3; x < 9; x += 2) s.Rect(x, 2, 1, 4, Pal.Hex("f6cfa8"));
                    break;
                case "check":
                    s.Line(2, 6, 5, 9, Pal.Hex("78c86e"), 2); s.Line(5, 9, 10, 3, Pal.Hex("78c86e"), 2);
                    break;
                case "music":
                    s.Line(4, 2, 4, 9, Pal.Hex("f0f0f0")); s.Line(9, 1, 9, 8, Pal.Hex("f0f0f0")); s.Line(4, 2, 9, 1, Pal.Hex("f0f0f0"));
                    s.Circle(3, 9.5f, 1.6f, Pal.Hex("f0f0f0")); s.Circle(8, 8.5f, 1.6f, Pal.Hex("f0f0f0"));
                    break;
                case "relic":
                    s.Poly(new[] { (6f, 0.5f), (10.5f, 4f), (9f, 11f), (3f, 11f), (1.5f, 4f) }, Pal.Hex("9a7ae0"));
                    s.Poly(new[] { (6f, 2f), (8.5f, 4.5f), (6f, 9f), (3.5f, 4.5f) }, Pal.Hex("d8c8ff"));
                    s.Set(5, 4, Color.White);
                    break;
                case "sparkle":
                    s.Line(6, 1, 6, 10, Pal.Hex("fff4c0")); s.Line(1, 6, 10, 6, Pal.Hex("fff4c0")); s.Rect(5, 5, 3, 3, Color.White);
                    break;
                case "clock":
                    s.Circle(6, 6, 5, Pal.Hex("f4f0e8")); s.Line(6, 6, 6, 3, Pal.Outline); s.Line(6, 6, 8, 7, Pal.Outline);
                    break;
                case "trophy":
                    s.Rect(3, 1, 6, 5, Pal.Hex("ffd050")); s.Rect(5, 6, 2, 3, Pal.Hex("e8a830")); s.Rect(3, 9, 6, 2, Pal.Hex("a8784a"));
                    s.Set(2, 2, Pal.Hex("ffd050")); s.Set(9, 2, Pal.Hex("ffd050"));
                    break;
            }
            Icons[name] = s.Outlined(Pal.Outline).ToTexture();
        }
    }

    static Canvas LightTex(int size)
    {
        var c = new Canvas(size, size);
        float r = size / 2f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = MathF.Sqrt((x + 0.5f - r) * (x + 0.5f - r) + (y + 0.5f - r) * (y + 0.5f - r)) / r;
                float v = Math.Clamp(1 - d, 0, 1);
                v = v * v * (3 - 2 * v);
                c.Set(x, y, new Color(255, 255, 255, (int)(v * 255)));
            }
        return c;
    }

    static Canvas BeamTex()
    {
        var c = new Canvas(128, 32);
        for (int y = 0; y < 32; y++)
            for (int x = 0; x < 128; x++)
            {
                float t = x / 128f;
                float half = 2 + t * 14;
                float d = MathF.Abs(y + 0.5f - 16) / half;
                float v = Math.Clamp(1 - d, 0, 1) * (1 - t) * Math.Min(1, t * 8);
                c.Set(x, y, new Color(255, 255, 255, (int)(v * 200)));
            }
        return c;
    }
}

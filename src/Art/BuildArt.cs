using Raylib_cs;

namespace Driftwood;

/// <summary>Buildings and landmarks. Every island has its own way of building.</summary>
public static partial class Art
{
    static Color Lt(Color c, float k = 0.25f) => Pal.Mix(c, Pal.Hex("fff6d8"), k);
    static Color Dk(Color c, float k = 0.78f) => Pal.Mix(Pal.Shade(c, k), Pal.Hex("3a2a68"), 0.08f);

    /// <summary>A wall of planks, logs, stones or plaster with beams, darker under the eaves.</summary>
    static void Wall(Canvas s, int x, int y, int w, int h, string kind, Color c)
    {
        for (int j = 0; j < h; j++)
            for (int i = 0; i < w; i++)
            {
                var q = c;
                float n = Util.Hash01(x + i, y + j, 41);
                switch (kind)
                {
                    case "plank":
                        if (j % 5 == 4) q = Dk(c, 0.74f); else if (j % 5 == 0) q = Lt(c, 0.16f);
                        if ((i + j / 5 * 13) % 23 == 0) q = Dk(c, 0.74f);
                        else if (n < 0.04f) q = Dk(c, 0.88f);
                        break;
                    case "board":       // standing boards
                        if (i % 5 == 4) q = Dk(c, 0.74f); else if (i % 5 == 0) q = Lt(c, 0.16f);
                        if (n < 0.05f) q = Dk(c, 0.88f);
                        break;
                    case "log":
                        q = (j % 6) switch { 0 => Lt(c, 0.28f), 1 => Lt(c, 0.12f), 4 => Dk(c, 0.84f), 5 => Dk(c, 0.6f), _ => c };
                        if (n < 0.05f && j % 6 < 4) q = Dk(c, 0.84f);
                        break;
                    case "stone":
                    {
                        int row = j / 5, at = i + (row % 2) * 4 + (int)(Util.Hash01(row, 2, 42) * 3), tone = (int)(Util.Hash01(at / 8, row, 43) * 3);
                        q = tone == 0 ? Dk(c, 0.9f) : tone == 1 ? Lt(c, 0.1f) : c;
                        if (j % 5 == 4 || at % 8 == 7) q = Dk(c, 0.64f); else if (j % 5 == 0) q = Lt(q, 0.16f);
                        break;
                    }
                    default:            // plaster
                        if (n < 0.06f) q = Dk(c, 0.95f);
                        break;
                }
                if (j < 3) q = Pal.Shade(q, 0.62f + j * 0.1f);
                if (i >= w - 4) q = Pal.Shade(q, 0.88f);
                s.Set(x + i, y + j, q);
            }
    }

    static void Beams(Canvas s, int x, int y, int w, int h, Color c)
    {
        foreach (int i in new[] { 0, w - 2 }) { s.Rect(x + i, y, 2, h, c); s.Line(x + i, y, x + i, y + h - 1, Lt(c, 0.15f)); }
        s.Rect(x, y + h / 2, w, 2, c); s.Rect(x, y + h - 2, w, 2, Dk(c));
    }

    /// <summary>A shingled roof seen from the front: bottom row is the eaves.</summary>
    static void Roof(Canvas s, float cx, int top, int bottom, float halfTop, float halfBottom, Color c, string kind = "shingle", float curve = 0)
    {
        int h = bottom - top;
        for (int y = top; y <= bottom; y++)
        {
            float t = (y - top) / (float)h, half = halfTop + (halfBottom - halfTop) * (curve == 0 ? t : MathF.Pow(t, 1 + curve));
            int a = (int)MathF.Round(cx - half), b = (int)MathF.Round(cx + half) - 1, row = (y - top) / 5, inRow = (y - top) % 5;
            for (int x = a; x <= b; x++)
            {
                var q = c;
                int at = x + row * 3 + 600, cell = at / 6;
                float tone = Util.Hash01(cell, row, 44);
                if (kind == "thatch")
                {
                    float n = Util.Hash01(x, (y - top + x % 3) / 4, 45);
                    q = n < 0.25f ? Dk(c, 0.82f) : n > 0.75f ? Lt(c, 0.2f) : c;
                    if (inRow == 4 && x % 2 == 0) q = Dk(c, 0.72f);
                }
                else
                {
                    if (tone < 0.2f) q = Dk(c, 0.9f); else if (tone > 0.85f) q = Lt(c, 0.14f);
                    if (inRow == 4) q = Dk(c, 0.68f); else if (inRow == 0) q = Lt(q, 0.2f);
                    if (at % 6 == 0 && inRow is > 0 and < 4) q = Dk(c, 0.76f);
                }
                if (x - a < 2) q = Lt(c, 0.3f); else if (b - x < 2) q = Dk(c, 0.7f);
                q = Pal.Shade(q, 1.06f - 0.16f * (x - a) / Math.Max(1, b - a));
                s.Set(x, y, q);
            }
            if (y == top) for (int x = a; x <= b; x++) s.Set(x, y, Lt(c, 0.38f));
            if (y >= bottom - 1) for (int x = a; x <= b; x++) s.Set(x, y, y == bottom ? Dk(c, 0.5f) : Dk(c, 0.66f));
        }
    }

    static void Pane(Canvas s, int x, int y, int w, int h, string frame = "5a3a24", string box = null, string shutter = null, bool round = false)
    {
        var f = Pal.Hex(frame);
        if (shutter != null) foreach (int sx in new[] { x - 5, x + w + 1 }) { s.Rect(sx, y - 1, 4, h + 2, Pal.Hex(shutter)); for (int j = y; j < y + h; j += 2) s.Line(sx, j, sx + 3, j, Dk(Pal.Hex(shutter))); }
        s.Rect(x - 1, y - 1, w + 2, h + 2, f);
        for (int j = 0; j < h; j++)
            for (int i = 0; i < w; i++) s.Set(x + i, y + j, i + j < (w + h) / 3 ? Pal.Hex("fff6d0") : i + j < (w + h) * 2 / 3 ? Pal.Hex("ffe090") : Pal.Hex("f4b860"));
        if (round) { s.Set(x - 1, y - 1, Pal.Clear); s.Set(x + w, y - 1, Pal.Clear); s.Set(x, y, f); s.Set(x + w - 1, y, f); }
        s.Line(x + w / 2, y, x + w / 2, y + h - 1, f); s.Line(x, y + h / 2, x + w - 1, y + h / 2, f);
        s.Line(x - 2, y + h + 1, x + w + 1, y + h + 1, Lt(f));
        if (box != null)
        {
            s.Rect(x - 2, y + h + 2, w + 4, 3, Pal.Hex("8a5a34")); s.Line(x - 2, y + h + 4, x + w + 1, y + h + 4, Pal.Hex("5a3a24"));
            for (int i = -2; i < w + 2; i++) { s.Set(x + i, y + h + 1, Pal.Hex(i % 2 == 0 ? "6aa84e" : "4e8a3e")); if ((i + 20) % 3 == 0) { s.Set(x + i, y + h, Pal.Hex(box)); s.Set(x + i + 1, y + h + 1, Pal.Hex("fff27a")); } }
        }
    }

    static void Door(Canvas s, int x, int y, int w, int h, string col, bool arch = true)
    {
        var c = Pal.Hex(col);
        s.Rect(x - 2, y - 1, w + 4, h + 1, Pal.Hex("4a3020"));
        for (int j = 0; j < h; j++) for (int i = 0; i < w; i++) s.Set(x + i, y + j, i % 4 == 3 ? Dk(c, 0.7f) : i % 4 == 0 ? Lt(c, 0.18f) : c);
        if (arch) { s.Set(x - 2, y - 1, Pal.Clear); s.Set(x + w + 1, y - 1, Pal.Clear); s.Set(x, y, Pal.Hex("4a3020")); s.Set(x + w - 1, y, Pal.Hex("4a3020")); }
        s.Rect(x + w / 2 - 2, y + 4, 4, 4, Pal.Hex("4a3020")); s.Rect(x + w / 2 - 1, y + 5, 2, 2, Pal.Hex("ffe090"));
        s.Set(x + w - 2, y + h / 2 + 2, Pal.Gold); s.Set(x + w - 2, y + h / 2 + 3, Pal.Shade(Pal.Gold, 0.75f));
        s.Rect(x - 3, y + h, w + 6, 2, Pal.Hex("a0a0a8")); s.Line(x - 3, y + h + 1, x + w + 2, y + h + 1, Pal.Hex("6a6a78"));
    }

    static void Chimney(Canvas s, int x, int y, int h, string col)
    {
        Wall(s, x, y, 8, h, "stone", Pal.Hex(col));
        s.Rect(x - 1, y - 2, 10, 3, Dk(Pal.Hex(col), 0.7f)); s.Line(x - 1, y - 2, x + 8, y - 2, Lt(Pal.Hex(col)));
    }

    static void SnowCap(Canvas s, float cx, int top, int bottom, float halfTop, float halfBottom)
    {
        for (int y = top - 1; y <= bottom; y++)
        {
            float t = (y - top) / (float)(bottom - top), half = halfTop + (halfBottom - halfTop) * Math.Max(0, t);
            for (int x = (int)(cx - half); x < cx + half; x++)
            {
                int hang = 6 + (int)(Util.Hash01(x / 3, 7, 46) * 7);
                bool snow = y - top < hang || y > bottom - 5 - (int)(Util.Hash01(x / 4, 8, 46) * 4) || (x - (cx - half)) < 4 + Util.Hash01(y / 2, 9, 46) * 4;
                if (snow) s.Set(x, y, x > cx + half * 0.5f ? Pal.Hex("d4e2f0") : Pal.Hex("f6fafe"));
            }
        }
        for (int x = (int)(cx - halfBottom) + 1; x < cx + halfBottom - 1; x += 3) { int l = 2 + (int)(Util.Hash01(x, 3, 47) * 5); s.Line(x, bottom + 1, x, bottom + l, Pal.Hex("c8e8fa")); }
    }

    static void BuildBuildings()
    {
        T["shop"] = Taller(TackleShop(), 78, 10, 5).ToTexture();
        T["cottage"] = Taller(Cottage(), 77, 9, 1).ToTexture();
        T["hut"] = Taller(LogCabin(), 77, 12, 6).ToTexture();
        T["forge"] = Taller(Forge(), 82, 10, 5, 12, 36).ToTexture();
        T["shack"] = Taller(StiltShack(), 66, 9, 1).ToTexture();
        T["tiki"] = TikiBar().ToTexture();
        T["pagoda"] = Taller(Pagoda(), 110, 9, 1).ToTexture();
        T["teahouse"] = Taller(TeaHouse(), 64, 8, 1).ToTexture();
        T["torii"] = Torii().ToTexture();
        T["stone_lantern"] = StoneLantern().ToTexture();
        T["paper_lantern"] = PaperLantern().ToTexture();
        T["wreck"] = Wreck().ToTexture();
        T["witchhut"] = WitchHut().ToTexture();
        T["grave0"] = Grave(0).ToTexture(); T["grave1"] = Grave(1).ToTexture(); T["grave2"] = Grave(2).ToTexture();
        T["pumpkin"] = Pumpkin().ToTexture();
        T["cauldron"] = Cauldron().ToTexture();
        T["temple"] = Temple().ToTexture();
        for (int i = 0; i < 3; i++) T["column" + i] = Column(i).ToTexture();
        T["colossus"] = Colossus().ToTexture();
        T["arch"] = RuinArch().ToTexture();
        T["amphora"] = Amphora().ToTexture();
        T["mill"] = MillBody().ToTexture();
        T["igloo"] = Igloo().ToTexture();
        T["snowman"] = Snowman().ToTexture();
        T["parasol"] = Parasol().ToTexture();
        T["surfboards"] = Surfboards().ToTexture();
        T["sandcastle"] = SandCastle().ToTexture();
        T["dragonskull"] = DragonSkull().ToTexture();
        T["ribs"] = Ribs().ToTexture();
        T["obsidian"] = Obsidian(0).ToTexture(); T["obsidian2"] = Obsidian(1).ToTexture();
        T["observatory"] = Observatory().ToTexture();
        T["bigshroom"] = BigShroom("d05a4a", 0).ToTexture(); T["bigshroom2"] = BigShroom("7a6ac0", 1).ToTexture();
        T["floatstone"] = FloatStone().ToTexture();
        T["haybale"] = HayBale().ToTexture();
        T["scarecrow"] = Scarecrow().ToTexture();
        T["flowerbed"] = FlowerBed().ToTexture();
        T["nets"] = Nets().ToTexture();
        BuildExtras();
        Anim["vent"] = Enumerable.Range(0, 6).Select(i => Vent(i).ToTexture()).ToArray();
    }

    static Canvas TackleShop()
    {
        var s = new Canvas(80, 84);
        Wall(s, 9, 44, 62, 37, "plank", Pal.Hex("d09a62")); Beams(s, 9, 44, 62, 37, Pal.Hex("7a4e30"));
        Chimney(s, 58, 8, 18, "9a8a8a");
        Roof(s, 40, 12, 46, 27, 39, Pal.Hex("cc5a4a"));
        // a front gable with the shop's sign
        Wall(s, 25, 30, 30, 20, "board", Pal.Hex("e4b87e"));
        for (int y = 0; y < 17; y++) { int w = y + 2; foreach (int d in new[] { -1, 1 }) for (int k = 0; k < 4; k++) s.Set(d < 0 ? 40 - w - k : 39 + w + k, 16 + y, k == 0 ? Pal.Hex("7a2e2a") : k == 3 ? Pal.Hex("f0907a") : Pal.Hex("b84a3e")); for (int x = 40 - w; x < 40 + w; x++) s.Set(x, 16 + y, x % 5 == 4 ? Pal.Hex("b88a56") : Pal.Hex("e4b87e")); }
        s.Rect(24, 31, 32, 13, Pal.Hex("5a3a24")); s.Rect(25, 32, 30, 11, Pal.Paper);
        var fish = Pal.Hex("3a8ab8");
        s.Ellipse(37, 37.5f, 7, 3.6f, fish); s.Ellipse(35, 36.5f, 4, 1.8f, Lt(fish, 0.4f)); s.Poly(new[] { (43f, 37.5f), (49f, 33.5f), (49f, 41.5f) }, fish); s.Set(32, 36, Pal.Outline);
        // awning over the window, a door, rods leaning on the wall
        Pane(s, 14, 53, 14, 12); Door(s, 34, 57, 13, 22, "6a8a5a");
        Pane(s, 54, 55, 11, 10, box: "ff8fb0");
        for (int i = 0; i < 6; i++) { var col = Pal.Hex(i % 2 == 0 ? "e8604a" : "fff4e0"); s.Poly(new[] { (11f + i * 3.4f, 48f), (14.4f + i * 3.4f, 48f), (13.4f + i * 3.8f - 1, 54f), (9.6f + i * 3.8f - 1, 54f) }, col); s.Set((int)(11 + i * 3.8f), 55, col); }
        foreach (var (x, c) in new[] { (50, "c8c060"), (52, "5ab0e0") }) s.Line(x + 2, 56, x - 1, 79, Pal.Hex(c));
        return s.Outlined(Pal.Outline);
    }

    static Canvas Cottage()
    {
        var s = new Canvas(80, 84);
        Wall(s, 9, 46, 62, 35, "plaster", Pal.Hex("f2e2c0")); Beams(s, 9, 46, 62, 35, Pal.Hex("7a5234"));
        s.Line(12, 80, 24, 64, Pal.Hex("7a5234"), 2); s.Line(68, 80, 56, 64, Pal.Hex("7a5234"), 2);
        Chimney(s, 14, 6, 22, "a89a94");
        Roof(s, 40, 12, 48, 26, 39, Pal.Hex("5a80c8"));
        // dormer
        Wall(s, 46, 25, 16, 14, "plaster", Pal.Hex("f2e2c0")); Pane(s, 50, 29, 8, 8, round: true);
        for (int y = 0; y < 9; y++) for (int x = 54 - y - 2; x <= 54 + y + 1; x++) s.Set(x, 17 + y, x < 54 - y ? Pal.Hex("8ab0ec") : x > 54 + y - 1 ? Pal.Hex("3e5a96") : y > 6 ? Pal.Hex("3e5a96") : Pal.Hex("5a80c8"));
        Pane(s, 15, 56, 12, 11, box: "ff6a7a", shutter: "5a8ac0"); Pane(s, 54, 56, 12, 11, box: "fff27a", shutter: "5a8ac0");
        Door(s, 34, 57, 13, 22, "c8744a");
        // ivy
        for (int i = 0; i < 46; i++) { int x = 62 + (int)(Util.Hash01(i, 1, 48) * 9), y = 40 + i; if (Util.Hash01(i, 2, 48) > 0.3f) { s.Rect(x, y, 3, 2, Pal.Hex(i % 2 == 0 ? "5a9a4a" : "7cbc5a")); } if (i > 36) break; }
        return s.Outlined(Pal.Outline);
    }

    static Canvas LogCabin()
    {
        var s = new Canvas(80, 84);
        Wall(s, 9, 46, 62, 35, "log", Pal.Hex("a8744a"));
        for (int y = 47; y < 80; y += 6) { s.Ellipse(9, y + 2, 2.6f, 2.8f, Pal.Hex("d8ac74")); s.Ellipse(71, y + 2, 2.6f, 2.8f, Pal.Hex("b88a58")); }
        Chimney(s, 56, 4, 26, "8a94a4");
        Roof(s, 40, 14, 48, 24, 39, Pal.Hex("7a6a78")); SnowCap(s, 40, 14, 48, 24, 39);
        s.Rect(55, 1, 10, 3, Pal.Hex("f6fafe"));
        Pane(s, 14, 57, 13, 11); Pane(s, 54, 57, 12, 11); Door(s, 34, 58, 13, 21, "a84a3e");
        s.Rect(12, 69, 17, 2, Pal.Hex("f6fafe")); s.Rect(52, 69, 16, 2, Pal.Hex("f6fafe"));
        // a wreath on the door, skis against the wall
        s.Circle(40.5f, 55, 0.1f, Pal.Clear); foreach (var (x, y) in new[] { (39, 63), (42, 63), (38, 64), (43, 64), (39, 66), (42, 66), (40, 62), (41, 62), (40, 67), (41, 67) }) s.Set(x, y, Pal.Hex("4a9a5a"));
        s.Set(40, 67, Pal.Red); s.Line(50, 56, 51, 79, Pal.Hex("e05a4a")); s.Line(48, 56, 49, 79, Pal.Hex("e05a4a"));
        return s.Outlined(Pal.Outline);
    }

    static Canvas Forge()
    {
        var s = new Canvas(80, 88);
        Wall(s, 9, 48, 62, 37, "stone", Pal.Hex("7c6e78"));
        Chimney(s, 14, 4, 34, "5e525c"); s.Rect(15, 1, 6, 2, Pal.Hex("ff8a3a"));
        Roof(s, 40, 22, 50, 27, 39, Pal.Hex("54444e"));
        for (int x = 8; x < 72; x += 4) s.Set(x, 49, Pal.Hex("ff8a3a"));
        // the furnace mouth
        s.Ellipse(24, 70, 10, 11, Pal.Hex("3a2e36")); s.Rect(14, 70, 20, 14, Pal.Hex("3a2e36"));
        s.Ellipse(24, 71, 7.5f, 8.5f, Pal.Hex("d8481a")); s.Rect(17, 71, 15, 12, Pal.Hex("d8481a"));
        s.Ellipse(24, 75, 5.5f, 7f, Pal.Hex("ff8a2a")); s.Ellipse(24, 78, 3.5f, 5f, Pal.Hex("ffd860")); s.Rect(14, 83, 20, 2, Pal.Hex("3a2e36"));
        Door(s, 43, 62, 13, 21, "6a4a3a"); Pane(s, 60, 62, 7, 9, "3a2e36");
        // hammer sign
        s.Rect(41, 36, 18, 12, Pal.Hex("3a2e36")); s.Rect(42, 37, 16, 10, Pal.Hex("c8a070")); s.Rect(46, 39, 8, 3, Pal.Hex("5a5a68")); s.Rect(49, 42, 2, 4, Pal.Hex("7a5034"));
        return s.Outlined(Pal.Outline);
    }

    static Canvas StiltShack()
    {
        var s = new Canvas(80, 84);
        foreach (int x in new[] { 12, 30, 48, 66 }) { s.Rect(x, 70, 3, 12, Pal.Hex("5a4430")); s.Line(x, 70, x, 81, Pal.Hex("7a6040")); }
        Wall(s, 10, 42, 60, 27, "board", Pal.Hex("9a7c54"));
        s.Rect(6, 68, 68, 4, Pal.Hex("8a6a44")); s.Line(6, 68, 73, 68, Pal.Hex("b89460")); s.Line(6, 71, 73, 71, Pal.Hex("5a4430"));
        Roof(s, 40, 14, 45, 22, 39, Pal.Hex("8a8a4e"), "thatch");
        for (int x = 4; x < 76; x += 2) { int l = 2 + (int)(Util.Hash01(x, 1, 49) * 6); s.Line(x, 46, x, 46 + l, Pal.Hex(x % 4 == 0 ? "6a8a3e" : "86a850")); }
        foreach (var (x, y, r) in new[] { (22f, 26f, 4f), (54f, 34f, 5f), (44f, 20f, 3f) }) { s.Ellipse(x, y, r * 1.4f, r * 0.7f, Pal.Hex("6f9a4c")); s.Ellipse(x - 1, y - 1, r, r * 0.4f, Pal.Hex("9ac466")); }
        Pane(s, 16, 53, 11, 9); Pane(s, 53, 53, 11, 9); Door(s, 34, 50, 12, 18, "5a7a5a");
        s.Rect(34, 72, 13, 3, Pal.Hex("a8845a")); s.Rect(33, 76, 15, 3, Pal.Hex("a8845a")); s.Rect(32, 80, 17, 2, Pal.Hex("a8845a"));
        // mushrooms on the roof and a hanging lantern
        foreach (var (x, y) in new[] { (60, 25), (64, 28) }) { s.Rect(x, y, 2, 4, Pal.Hex("f0e4cc")); s.Ellipse(x + 1, y, 3, 2, Pal.Hex("d05a4a")); s.Set(x, y - 1, Pal.White); }
        s.Line(72, 46, 72, 52, Pal.Hex("3a2a2a")); s.Rect(70, 52, 5, 6, Pal.Hex("3a2a2a")); s.Rect(71, 53, 3, 4, Pal.Hex("ffe080"));
        return s.Outlined(Pal.Outline);
    }

    static Canvas TikiBar()
    {
        var s = new Canvas(80, 76);
        foreach (int x in new[] { 9, 38, 67 }) for (int y = 30; y < 74; y++) { s.Rect(x, y, 4, 1, y % 5 == 0 ? Pal.Hex("5a3a24") : Pal.Hex("96683e")); s.Set(x, y, Pal.Hex("b8885a")); }
        s.Rect(13, 36, 54, 18, Pal.Hex("4a3430")); for (int x = 13; x < 67; x += 4) s.Line(x, 36, x, 53, Pal.Hex("3a2828"));
        foreach (var (x, c) in new[] { (17, "5ad0c0"), (22, "ff8a5a"), (26, "ffd050"), (47, "ff7aa0"), (52, "8ad05a"), (57, "6ab0f0"), (61, "ffd050") }) { s.Rect(x, 43, 3, 6, Pal.Hex(c)); s.Set(x + 1, 42, Pal.White); }
        s.Line(13, 49, 66, 49, Pal.Hex("8a5a34"));
        s.Rect(5, 54, 70, 4, Pal.Hex("e0b478")); s.Line(5, 54, 74, 54, Pal.Hex("f6d8a0")); s.Rect(7, 58, 66, 14, Pal.Hex("c08a52"));
        for (int x = 7; x < 73; x += 3) s.Line(x, 58, x, 71, Pal.Hex(x % 2 == 0 ? "a8743e" : "d8a468"));
        // carved masks on the counter
        foreach (int x in new[] { 18, 56 }) { s.Rect(x - 4, 59, 9, 12, Pal.Hex("7a4a2a")); s.Rect(x - 3, 62, 2, 2, Pal.White); s.Rect(x + 2, 62, 2, 2, Pal.White); s.Rect(x - 2, 67, 5, 2, Pal.Hex("fff4e0")); s.Rect(x - 4, 59, 9, 1, Pal.Hex("ffb040")); }
        Roof(s, 40, 3, 34, 5, 40, Pal.Hex("dcb860"), "thatch", 0.25f);
        for (int x = 1; x < 79; x += 2) s.Line(x, 34, x, 36 + (int)(Util.Hash01(x, 2, 50) * 4), Pal.Hex(x % 4 == 1 ? "b89440" : "e8cc80"));
        foreach (var (x, y, c) in new[] { (12, 36, "ff5a7a"), (26, 37, "ffd050"), (52, 37, "5ad0c0"), (66, 36, "ff5a7a") }) { s.Circle(x, y + 2, 2.4f, Pal.Hex(c)); s.Set(x - 1, y + 1, Pal.White); }
        return s.Outlined(Pal.Outline);
    }

    static Canvas Pagoda()
    {
        var s = new Canvas(88, 120);
        s.Rect(10, 112, 68, 6, Pal.Hex("9a98a4")); s.Line(10, 112, 77, 112, Pal.Hex("c8c6d0")); s.Rect(32, 114, 24, 5, Pal.Hex("b4b2bc"));
        var red = Pal.Hex("d04a40"); var roof = Pal.Hex("3e5a78");
        void Floor(int y, int h, int half) { Wall(s, 44 - half, y, half * 2, h, "plaster", Pal.Hex("f6ead2")); foreach (int x in new[] { 44 - half, 44 - half / 2, 44 + half / 2 - 2, 44 + half - 3 }) { s.Rect(x, y, 3, h, red); s.Line(x, y, x, y + h - 1, Lt(red)); } s.Rect(44 - half, y + h - 4, half * 2, 2, red); }
        void Eave(int top, int bot, float ht, float hb)
        {
            Roof(s, 44, top, bot, ht, hb, roof, curve: 0.5f);
            foreach (int d in new[] { -1, 1 }) { int x = (int)(44 + d * hb); for (int k = 0; k < 4; k++) { s.Set(x - (d > 0 ? 1 : 0) + d * (k / 2), bot - 1 - k, Pal.Hex("e8c060")); } s.Rect(x - (d > 0 ? 4 : -1), bot + 1, 3, 4, Pal.Hex("ffb050")); s.Set(x - (d > 0 ? 3 : -2), bot + 5, red); }
        }
        Floor(84, 28, 28); Floor(54, 18, 21); Floor(27, 15, 14);
        Eave(66, 86, 20, 42); Eave(39, 56, 14, 33); Eave(13, 29, 3, 25);
        s.Rect(43, 2, 2, 12, Pal.Hex("e8c060")); foreach (int y in new[] { 4, 7, 10 }) s.Rect(41, y, 6, 1, Pal.Hex("e8c060")); s.Circle(44, 2, 1.6f, Pal.Hex("fff0a0"));
        Door(s, 37, 92, 14, 20, "a83a34", false);
        foreach (int x in new[] { 20, 60 }) { s.Ellipse(x + 4, 99, 6, 6, Pal.Hex("6a2a28")); s.Ellipse(x + 4, 99, 5, 5, Pal.Hex("ffe090")); s.Line(x + 4, 94, x + 4, 104, Pal.Hex("6a2a28")); s.Line(x - 1, 99, x + 9, 99, Pal.Hex("6a2a28")); }
        Pane(s, 30, 60, 7, 7, "6a2a28"); Pane(s, 51, 60, 7, 7, "6a2a28"); Pane(s, 40, 32, 8, 6, "6a2a28");
        return s.Outlined(Pal.Outline);
    }

    static Canvas TeaHouse()
    {
        var s = new Canvas(80, 70);
        Wall(s, 10, 36, 60, 31, "plaster", Pal.Hex("f4e6ca")); Beams(s, 10, 36, 60, 31, Pal.Hex("6a4434"));
        for (int i = 0; i < 2; i++) { int x = 14 + i * 37; s.Rect(x, 45, 15, 19, Pal.Hex("6a4434")); for (int a = 0; a < 3; a++) for (int b = 0; b < 4; b++) s.Rect(x + 1 + a * 5, 46 + b * 4 + b / 2, 3, 3, Pal.Hex("fff0c8")); }
        s.Rect(32, 44, 16, 21, Pal.Hex("4a2e28")); s.Rect(34, 46, 12, 19, Pal.Hex("2a1a20"));
        for (int i = 0; i < 4; i++) { s.Rect(32 + i * 4, 43, 3, 9 - (i % 2), Pal.Hex("4a6ab0")); s.Set(33 + i * 4, 46, Pal.White); }
        Roof(s, 40, 10, 38, 18, 40, Pal.Hex("5a6a52"), "thatch", 0.4f);
        s.Rect(22, 8, 36, 3, Pal.Hex("6a4434")); s.Line(22, 8, 57, 8, Pal.Hex("9a6a4a"));
        foreach (int x in new[] { 8, 70 }) { s.Line(x, 38, x, 41, Pal.Hex("3a2a2a")); s.Ellipse(x + 0.5f, 45, 3.4f, 4, Pal.Hex("f0604a")); s.Ellipse(x - 0.5f, 44, 1.6f, 2.4f, Pal.Hex("ffb080")); s.Rect(x - 1, 41, 3, 1, Pal.Hex("3a2a2a")); }
        return s.Outlined(Pal.Outline);
    }

    static Canvas Torii()
    {
        var s = new Canvas(64, 62);
        var r = Pal.Hex("e0503e");
        foreach (int x in new[] { 11, 48 }) { for (int y = 12; y < 60; y++) { s.Rect(x, y, 5, 1, r); s.Set(x, y, Lt(r, 0.35f)); s.Set(x + 4, y, Dk(r, 0.7f)); } s.Rect(x - 1, 54, 7, 6, Pal.Hex("3a3040")); }
        s.Rect(6, 20, 52, 4, r); s.Line(6, 20, 57, 20, Lt(r, 0.35f)); s.Line(6, 23, 57, 23, Dk(r, 0.7f));
        for (int x = 1; x < 63; x++) { float u = (x - 32) / 31f; int y = 8 - (int)(u * u * 5); s.Rect(x, y, 1, 3, Pal.Hex("3a3040")); s.Rect(x, y + 3, 1, 4, r); s.Set(x, y, Pal.Hex("6a6078")); s.Set(x, y + 6, Dk(r, 0.7f)); }
        s.Rect(29, 13, 6, 9, Pal.Hex("3a3040")); s.Rect(30, 14, 4, 7, Pal.Gold);
        return s.Outlined(Pal.Outline);
    }

    static Canvas StoneLantern()
    {
        var s = new Canvas(18, 30); var c = Pal.Hex("a4a2ae");
        s.Rect(4, 26, 10, 3, Dk(c)); s.Rect(7, 17, 4, 9, c); s.Line(7, 17, 7, 25, Lt(c)); s.Rect(4, 15, 10, 2, c); s.Rect(5, 9, 8, 6, Dk(c)); s.Rect(6, 10, 6, 4, Pal.Hex("ffe090"));
        for (int y = 4; y < 9; y++) { int w = (y - 3) * 8 / 5; s.Rect(9 - w, y, w * 2, 1, y == 4 ? Lt(c) : c); } s.Circle(9, 3, 1.6f, Lt(c)); s.Rect(2, 8, 2, 1, Pal.Hex("6f9a4c")); s.Rect(4, 26, 4, 1, Pal.Hex("6f9a4c"));
        return s.Outlined(Pal.Outline);
    }

    static Canvas PaperLantern()
    {
        var s = new Canvas(18, 38);
        s.Rect(4, 4, 2, 33, Pal.Hex("6a4434")); s.Line(4, 4, 4, 36, Pal.Hex("96684a")); s.Rect(4, 4, 10, 2, Pal.Hex("6a4434"));
        s.Line(12, 6, 12, 8, Pal.Hex("3a2a2a")); s.Rect(10, 8, 5, 1, Pal.Hex("3a2a2a")); s.Ellipse(12.5f, 14, 4.5f, 5.5f, Pal.Hex("f0604a")); s.Ellipse(11.5f, 13, 2.4f, 3.6f, Pal.Hex("ffb478"));
        for (int y = 10; y < 19; y += 2) s.Line(8, y, 16, y, Pal.A(Pal.Hex("a83a34"), 255)); s.Ellipse(11.5f, 13.5f, 1.4f, 2.4f, Pal.Hex("ffe0a0")); s.Rect(10, 19, 5, 1, Pal.Hex("3a2a2a")); s.Line(12, 20, 12, 23, Pal.Gold);
        return s.Outlined(Pal.Outline);
    }

    /// <summary>An old galleon broken on the rocks.</summary>
    static Canvas Wreck()
    {
        var s = new Canvas(150, 118);
        var w = Pal.Hex("7a6250");
        // masts first
        s.Line(52, 84, 40, 12, Pal.Hex("5a4638"), 4); s.Line(51, 84, 39, 12, Pal.Hex("8a7058"));
        s.Line(96, 80, 104, 30, Pal.Hex("5a4638"), 4); s.Line(95, 80, 103, 30, Pal.Hex("8a7058")); s.Line(104, 30, 116, 26, Pal.Hex("5a4638"), 3);
        s.Line(24, 34, 66, 24, Pal.Hex("5a4638"), 3);
        // torn sails
        for (int y = 0; y < 38; y++) for (int x = 0; x < 38; x++)
        {
            float hole = Noise2(x * 0.16f, y * 0.16f); int ln = 24 + (int)(Util.Hash01(x / 3, 1, 51) * 14);
            if (hole > 0.68f || y > ln) continue;
            s.Set(27 + x, 33 + y - x / 4, (x + y / 3) % 9 == 0 ? Pal.Hex("a8b0a8") : x > 28 ? Pal.Hex("b4bcb4") : Pal.Hex("d4dcd0"));
        }
        s.Line(46, 46, 46, 50, Pal.Hex("5a6a68"), 3); s.Ellipse(45, 46, 5, 4.5f, Pal.Hex("5a6a68")); s.Rect(42, 45, 2, 2, Pal.Hex("d4dcd0")); s.Rect(47, 45, 2, 2, Pal.Hex("d4dcd0"));
        // hull, tilted
        for (int x = 4; x < 146; x++)
        {
            float u = (x - 75) / 71f; int top = 78 - (int)(u * 7) - (int)(MathF.Pow(MathF.Abs(u), 3) * 16), bot = 112 - (int)(MathF.Pow(MathF.Abs(u), 4) * 26);
            for (int y = top; y < bot; y++)
            {
                int row = (y - top + (int)(u * 2)) / 5; var q = Util.Hash01((x + row * 17) / 14, row, 52) < 0.3f ? Dk(w, 0.9f) : w;
                if ((y - top) % 5 == 4) q = Dk(w, 0.62f); else if ((y - top) % 5 == 0) q = Lt(w, 0.14f);
                if (y > bot - 8 && Util.Hash01(x / 2, y / 2, 53) < 0.4f) q = Pal.Hex("4e7a5a");
                if (y - top < 3) q = Pal.Hex(y == top ? "b8946a" : "96744e");
                s.Set(x, y, Pal.Shade(q, 1.04f - 0.2f * (x / 150f)));
            }
        }
        // a gaping hole with ribs, gun ports with a ghostly glow
        s.Ellipse(98, 95, 15, 11, Pal.Hex("1c1622")); foreach (int x in new[] { 89, 96, 103, 109 }) s.Line(x, 85, x - 2, 106, Pal.Hex("5a4638"), 2);
        s.Ellipse(98, 98, 6, 4, Pal.Hex("3a8a80")); s.Ellipse(98, 98, 3, 2, Pal.Hex("8af0d0"));
        foreach (int x in new[] { 24, 42, 60 }) { s.Rect(x, 88, 8, 7, Pal.Hex("3a2a28")); s.Rect(x + 1, 89, 6, 5, Pal.Hex("5ac8a8")); s.Rect(x + 2, 90, 2, 2, Pal.Hex("d0ffe8")); s.Rect(x - 1, 86, 10, 2, Pal.Hex("a07c54")); }
        // stern cabin
        Wall(s, 10, 58, 30, 18, "board", Pal.Hex("8a6e54")); s.Rect(8, 55, 34, 4, Pal.Hex("a8865e")); Pane(s, 15, 64, 7, 7, "3a2a28"); Pane(s, 28, 64, 7, 7, "3a2a28");
        for (int x = 8; x < 42; x += 5) s.Rect(x, 49, 2, 6, Pal.Hex("a8865e")); s.Rect(8, 47, 34, 2, Pal.Hex("b8946a"));
        return s.Outlined(Pal.Outline);
    }

    static float Noise2(float x, float y)
    {
        int a = (int)MathF.Floor(x), b = (int)MathF.Floor(y); float u = x - a, v = y - b; u = u * u * (3 - 2 * u); v = v * v * (3 - 2 * v);
        float t = Util.Hash01(a, b, 54) * (1 - u) + Util.Hash01(a + 1, b, 54) * u, d = Util.Hash01(a, b + 1, 54) * (1 - u) + Util.Hash01(a + 1, b + 1, 54) * u;
        return t * (1 - v) + d * v;
    }

    static Canvas WitchHut()
    {
        var s = new Canvas(80, 100);
        Wall(s, 14, 58, 52, 38, "board", Pal.Hex("6e5a6e")); Beams(s, 14, 58, 52, 38, Pal.Hex("42344a"));
        Chimney(s, 58, 30, 26, "6a6478");
        // a tall bent hat of a roof
        for (int y = 2; y <= 62; y++)
        {
            float t = (y - 2) / 60f, half = 2 + 37 * MathF.Pow(t, 1.35f), cx = 40 + 13 * MathF.Pow(1 - t, 2.4f);
            for (int x = (int)(cx - half); x < cx + half; x++)
            {
                int row = y / 6; var c = Pal.Hex("5a4a8a"); if (y % 6 == 5) c = Dk(c, 0.62f); else if (y % 6 == 0) c = Lt(c, 0.2f); if ((x + row * 4) % 7 == 0 && y % 6 < 5) c = Dk(c, 0.74f);
                if (x < cx - half + 2) c = Lt(Pal.Hex("5a4a8a"), 0.35f); if (x > cx + half - 5) c = Dk(c, 0.75f); if (y > 59) c = Pal.Hex("2e2448");
                s.Set(x, y, c);
            }
        }
        foreach (var (x, y) in new[] { (30, 44), (48, 34), (44, 52), (28, 56), (58, 54), (42, 22) }) { s.Set(x, y, Pal.Hex("ffe080")); s.Set(x + 1, y, Pal.Hex("ffe080")); s.Set(x, y - 1, Pal.Hex("fff4c0")); }
        s.Ellipse(40, 49, 6, 6, Pal.Hex("2e2448")); s.Ellipse(40, 49, 4.6f, 4.6f, Pal.Hex("a0f0a0")); s.Line(40, 44, 40, 53, Pal.Hex("2e2448")); s.Line(35, 49, 45, 49, Pal.Hex("2e2448"));
        Door(s, 34, 72, 13, 22, "4a7a5a"); Pane(s, 19, 72, 9, 9, "2e2448"); Pane(s, 52, 72, 9, 9, "2e2448");
        s.Circle(24, 92, 3.4f, Pal.Hex("e8843a")); s.Set(23, 91, Pal.Hex("ffe080")); s.Set(25, 91, Pal.Hex("ffe080")); s.Rect(24, 87, 1, 2, Pal.Hex("5a8a3a"));
        return s.Outlined(Pal.Outline);
    }

    static Canvas Grave(int v)
    {
        var s = new Canvas(18, 22); var c = Pal.Hex(v == 1 ? "8a94a0" : "9a9aa8");
        if (v == 2) { s.Rect(7, 2, 4, 18, c); s.Rect(3, 6, 12, 4, c); s.Line(7, 2, 7, 19, Lt(c)); s.Line(3, 6, 14, 6, Lt(c)); s.Line(10, 2, 10, 19, Dk(c)); }
        else { s.Ellipse(9, 8, 6, 6, c); s.Rect(3, 8, 12, 12, c); s.Line(3, 7, 3, 19, Lt(c)); s.Rect(13, 7, 2, 13, Dk(c)); s.Rect(6, 8, 6, 1, Dk(c, 0.6f)); s.Rect(6, 11, 5, 1, Dk(c, 0.6f)); if (v == 1) { s.Line(9, 3, 11, 8, Dk(c, 0.5f)); s.Line(11, 8, 9, 13, Dk(c, 0.5f)); } }
        for (int x = 2; x < 16; x++) if (Util.Hash01(x, v, 55) > 0.4f) s.Rect(x, 18, 1, 2, Pal.Hex(x % 2 == 0 ? "5a7a5a" : "6f9a6a"));
        return s.Outlined(Pal.Outline);
    }

    static Canvas Pumpkin()
    {
        var s = new Canvas(16, 14); var c = Pal.Hex("e8843a");
        s.Ellipse(8, 8, 6.5f, 5, c); s.Ellipse(5, 7.5f, 2.4f, 4, Lt(c)); s.Ellipse(12, 8.5f, 2, 4, Dk(c)); s.Rect(7, 1, 2, 3, Pal.Hex("5a8a3a"));
        s.Rect(5, 6, 2, 2, Pal.Hex("fff08a")); s.Rect(9, 6, 2, 2, Pal.Hex("fff08a")); s.Rect(5, 10, 6, 1, Pal.Hex("fff08a")); s.Set(6, 9, Pal.Hex("fff08a")); s.Set(9, 9, Pal.Hex("fff08a"));
        return s.Outlined(Pal.Outline);
    }

    static Canvas Cauldron()
    {
        var s = new Canvas(24, 24); var c = Pal.Hex("4a4658");
        s.Ellipse(12, 14, 9, 7.5f, c); s.Ellipse(9, 13, 3, 5, Lt(c, 0.18f)); s.Ellipse(12, 8, 9, 3, Pal.Hex("2e2a3a")); s.Ellipse(12, 8, 7, 2, Pal.Hex("6ae08a")); s.Set(9, 7, Pal.White); s.Circle(14, 5, 1.6f, Pal.Hex("9affb0")); s.Circle(10, 3, 1, Pal.Hex("9affb0"));
        s.Rect(5, 20, 2, 3, c); s.Rect(17, 20, 2, 3, c);
        return s.Outlined(Pal.Outline);
    }

    static readonly Color Marble = Pal.Hex("ece6da");

    static Canvas Temple()
    {
        var s = new Canvas(124, 104);
        for (int k = 0; k < 4; k++) { s.Rect(6 - k * 2 + 4, 84 + k * 5, 112 - 8 + k * 4, 5, k % 2 == 0 ? Marble : Dk(Marble, 0.94f)); s.Line(10 - k * 2, 84 + k * 5, 113 + k * 2, 84 + k * 5, Pal.White); s.Line(10 - k * 2, 88 + k * 5, 113 + k * 2, 88 + k * 5, Dk(Marble, 0.72f)); }
        s.Rect(16, 40, 92, 44, Pal.Hex("3a4668")); s.Rect(50, 48, 24, 36, Pal.Hex("1e2440")); s.Ellipse(62, 60, 7, 9, Pal.Hex("3a9ab0")); s.Ellipse(62, 60, 4, 6, Pal.Hex("9af0ee"));
        foreach (int x in new[] { 14, 32, 82, 100 })
        {
            for (int y = 40; y < 84; y++) for (int i = 0; i < 10; i++) s.Set(x + i, y, i is 0 or 1 ? Pal.White : i % 3 == 0 ? Dk(Marble, 0.78f) : i > 7 ? Dk(Marble, 0.84f) : Marble);
            s.Rect(x - 2, 38, 14, 4, Marble); s.Line(x - 2, 38, x + 11, 38, Pal.White); s.Rect(x - 2, 80, 14, 4, Dk(Marble, 0.9f));
        }
        s.Rect(8, 30, 108, 8, Marble); s.Line(8, 30, 115, 30, Pal.White); s.Line(8, 37, 115, 37, Dk(Marble, 0.7f));
        for (int x = 12; x < 112; x += 8) { s.Rect(x, 32, 4, 4, Pal.Hex("4a9ab8")); s.Set(x + 1, 33, Pal.Gold); }
        s.Poly(new[] { (6f, 30f), (62f, 4f), (118f, 30f) }, Marble); s.Poly(new[] { (22f, 28f), (62f, 10f), (102f, 28f) }, Pal.Hex("4a78a8"));
        s.Circle(62, 21, 5, Pal.Gold); s.Circle(61, 20, 2, Pal.Hex("fff4c0")); for (int d = -1; d <= 1; d += 2) for (int k = 0; k < 3; k++) s.Line(62 + d * (9 + k * 7), 26, 62 + d * (14 + k * 7), 24, Pal.Hex("9ad8e8"));
        // a broken corner and vines
        s.Poly(new[] { (100f, 18f), (119f, 18f), (119f, 34f), (108f, 33f) }, Pal.Clear);
        foreach (int x in new[] { 12, 30, 44, 78, 96 }) { int l = 6 + (int)(Util.Hash01(x, 3, 56) * 20); for (int y = 0; y < l; y++) { s.Set(x + (int)(MathF.Sin(y * 0.7f) * 1.4f), 36 + y, Pal.Hex(y % 3 == 0 ? "8ad07a" : "4a9a6a")); if (y % 4 == 2) s.Set(x + 1 + y % 3, 36 + y, Pal.Hex("8ad07a")); } }
        return s.Outlined(Pal.Outline);
    }

    static Canvas Column(int v)
    {
        int h = v == 0 ? 56 : v == 1 ? 34 : 20; var s = new Canvas(v == 2 ? 40 : 20, h + 4);
        if (v == 2)
        {   // fallen
            for (int x = 3; x < 37; x++) for (int y = 0; y < 11; y++) s.Set(x, 9 + y, y < 2 ? Pal.White : y % 3 == 0 ? Dk(Marble, 0.78f) : y > 8 ? Dk(Marble, 0.8f) : Marble);
            s.Rect(1, 7, 4, 15, Marble); s.Ellipse(37, 14, 2.4f, 5.5f, Dk(Marble, 0.86f)); s.Rect(14, 8, 6, 2, Pal.Hex("5aa06a")); return s.Outlined(Pal.Outline);
        }
        for (int y = 5; y < h; y++) for (int i = 0; i < 10; i++) { if (v == 1 && y < 10 + (int)(Util.Hash01(i / 2, 3, 57) * 6)) continue; s.Set(5 + i, y, i < 2 ? Pal.White : i % 3 == 0 ? Dk(Marble, 0.78f) : i > 7 ? Dk(Marble, 0.84f) : Marble); }
        s.Rect(2, h - 2, 16, 5, Marble); s.Line(2, h - 2, 17, h - 2, Pal.White); s.Line(2, h + 2, 17, h + 2, Dk(Marble, 0.7f));
        if (v == 0) { s.Rect(2, 2, 16, 4, Marble); s.Line(2, 2, 17, 2, Pal.White); s.Circle(3, 6, 2, Marble); s.Circle(17, 6, 2, Dk(Marble, 0.9f)); }
        for (int y = h / 2; y < h; y++) { s.Set(6 + (int)(MathF.Sin(y * 0.5f) * 3 + 3), y, Pal.Hex(y % 3 == 0 ? "8ad07a" : "4a9a6a")); }
        return s.Outlined(Pal.Outline);
    }

    /// <summary>The bust of a giant sea queen, half sunk in the ground.</summary>
    static Canvas Colossus()
    {
        var s = new Canvas(76, 84); var m = Pal.Hex("cfd2cc");
        s.Ellipse(38, 82, 34, 22, m); s.Ellipse(28, 76, 18, 10, Lt(m)); s.Rect(28, 46, 20, 20, Dk(m, 0.84f));
        s.Ellipse(38, 34, 22, 25, Dk(m, 0.72f)); s.Ellipse(36, 35, 18, 22, m); s.Ellipse(31, 30, 11, 14, Lt(m));
        for (int i = 0; i < 9; i++) { float a = 2.6f + i * 0.52f; s.Circle(38 + MathF.Cos(a) * 21, 30 - MathF.Sin(a - 3.1f) * 0 + MathF.Sin(a) * 22, 5, i % 2 == 0 ? Dk(m, 0.8f) : m); }
        foreach (int x in new[] { 26, 41 }) { s.Rect(x, 33, 9, 2, Dk(m, 0.6f)); s.Ellipse(x + 4, 37, 4, 2, Dk(m, 0.76f)); } s.Rect(36, 36, 3, 9, Dk(m, 0.82f)); s.Line(36, 36, 36, 44, Pal.White); s.Rect(32, 49, 10, 2, Dk(m, 0.6f)); s.Rect(33, 52, 8, 1, Lt(m));
        // crown of shells
        for (int i = 0; i < 5; i++) { int x = 20 + i * 9, y = 12 - (i == 2 ? 6 : i is 1 or 3 ? 3 : 0); s.Poly(new[] { (x - 4f, y + 9f), (x * 1f, y - 2f), (x + 4f, y + 9f) }, Pal.Hex("e0b848")); s.Line(x, y, x, y + 8, Pal.Hex("fff0a0")); }
        s.Rect(16, 18, 44, 4, Pal.Hex("c89a38")); s.Circle(38, 20, 2.4f, Pal.Hex("5ad0e0"));
        s.Line(46, 24, 52, 40, Dk(m, 0.55f)); s.Line(52, 40, 48, 52, Dk(m, 0.55f)); for (int x = 8; x < 68; x += 3) s.Rect(x, 76 + (x * 7) % 5, 3, 3, Pal.Hex(x % 2 == 0 ? "5aa06a" : "7cc07a"));
        return s.Outlined(Pal.Outline);
    }

    static Canvas RuinArch()
    {
        var s = new Canvas(72, 64);
        foreach (int x in new[] { 6, 54 }) for (int y = 26; y < 62; y++) for (int i = 0; i < 12; i++) s.Set(x + i, y, y % 9 == 0 ? Dk(Marble, 0.72f) : i < 2 ? Pal.White : i > 9 ? Dk(Marble, 0.84f) : Marble);
        for (int y = 2; y < 28; y++) for (int x = 4; x < 68; x++) { float dx = (x - 36) / 32f, dy = (y - 28) / 25f, d = dx * dx + dy * dy, e = ((x - 36) / 18f) * ((x - 36) / 18f) + ((y - 28) / 14f) * ((y - 28) / 14f); if (d > 1 || e < 1) continue; float a = MathF.Atan2(-dy, dx) * 5; if (a is > 3.2f and < 4.4f) continue; s.Set(x, y, MathF.Abs(a - MathF.Round(a)) < 0.06f ? Dk(Marble, 0.7f) : e < 1.2f ? Dk(Marble, 0.84f) : d > 0.88f ? Pal.White : Marble); }
        for (int y = 24; y < 50; y++) s.Set(8 + (int)(MathF.Sin(y * 0.6f) * 2 + 2), y, Pal.Hex(y % 3 == 0 ? "8ad07a" : "4a9a6a"));
        return s.Outlined(Pal.Outline);
    }

    static Canvas Amphora()
    {
        var s = new Canvas(16, 22); var c = Pal.Hex("c8744a");
        s.Ellipse(8, 11, 5.5f, 6.5f, c); s.Rect(6, 2, 4, 5, c); s.Rect(5, 1, 6, 2, Lt(c)); s.Rect(6, 17, 4, 3, Dk(c)); s.Ellipse(6, 10, 1.6f, 4, Lt(c)); s.Line(3, 10, 13, 10, Pal.Hex("3a4668")); s.Line(3, 12, 13, 12, Pal.Hex("3a4668")); s.Line(3, 5, 5, 3, Dk(c)); s.Line(13, 5, 11, 3, Dk(c));
        return s.Outlined(Pal.Outline);
    }

    static Canvas MillBody()
    {
        var s = new Canvas(64, 96);
        for (int y = 26; y < 94; y++) { float t = (y - 26) / 68f; int half = (int)(13 + t * 10); for (int x = 32 - half; x < 32 + half; x++) { float u = (x - 32) / (float)half; var c = Pal.Hex("f0e4c8"); if (y > 66) { int r = (y - 66) / 5; c = (x + r * 4) % 9 == 0 || (y - 66) % 5 == 4 ? Pal.Hex("8a7a6a") : Pal.Hex("b4a490"); } else if (Util.Hash01(x / 2, y / 2, 58) < 0.05f) c = Pal.Hex("d8c8a8"); s.Set(x, y, Pal.Shade(c, u < -0.6f ? 1.06f : u > 0.55f ? 0.8f : u > 0.2f ? 0.92f : 1)); } }
        Roof(s, 32, 6, 28, 3, 18, Pal.Hex("c85a4a"), curve: 0.2f); s.Rect(31, 1, 2, 6, Pal.Hex("5a3a24"));
        Door(s, 26, 74, 12, 18, "8a5a34"); Pane(s, 28, 50, 8, 8, round: true);
        return s.Outlined(Pal.Outline);
    }

    static Canvas Igloo()
    {
        var s = new Canvas(58, 42); var c = Pal.Hex("e4eef8");
        for (int y = 2; y < 40; y++) for (int x = 2; x < 56; x++) { float dx = (x - 27) / 25f, dy = (y - 38) / 35f; if (dx * dx + dy * dy > 1 || y > 38) continue; int row = y / 6; bool seam = y % 6 == 5 || (x + row * 5) % 11 == 0; s.Set(x, y, seam ? Pal.Hex("a8c0dc") : dx < -0.2f && dy < -0.3f ? Pal.White : dx > 0.45f ? Pal.Hex("c4d6ea") : c); }
        s.Ellipse(41, 30, 12, 12, Pal.Hex("f4f8fc")); s.Rect(29, 30, 25, 9, Pal.Hex("f4f8fc")); s.Ellipse(41, 32, 8, 9, Pal.Hex("3a4a70")); s.Rect(33, 32, 17, 7, Pal.Hex("3a4a70")); s.Ellipse(41, 36, 4, 4, Pal.Hex("ffb868"));
        return s.Outlined(Pal.Outline);
    }

    static Canvas Snowman()
    {
        var s = new Canvas(24, 34);
        s.Circle(12, 25, 8, Pal.Hex("f4f8fc")); s.Circle(12, 13, 6, Pal.Hex("fbfdff")); s.Ellipse(16, 27, 3, 5, Pal.Hex("cfdcea")); s.Rect(6, 5, 12, 2, Pal.Hex("3a3a4a")); s.Rect(8, 0, 8, 6, Pal.Hex("3a3a4a")); s.Rect(8, 4, 8, 1, Pal.Red);
        s.Set(10, 12, Pal.Outline); s.Set(14, 12, Pal.Outline); s.Rect(12, 13, 4, 1, Pal.Hex("ff8a3a")); s.Rect(6, 17, 12, 3, Pal.Hex("e05a4a")); s.Rect(14, 19, 3, 6, Pal.Hex("e05a4a")); s.Set(11, 23, Pal.Outline); s.Set(11, 27, Pal.Outline); s.Line(4, 20, 0, 15, Pal.Hex("6a4430")); s.Line(20, 20, 23, 16, Pal.Hex("6a4430"));
        return s.Outlined(Pal.Outline);
    }

    static Canvas Parasol()
    {
        var s = new Canvas(52, 46);
        s.Rect(25, 10, 2, 34, Pal.Hex("f0e4d0")); s.Poly(new[] { (6f, 42f), (34f, 42f), (40f, 36f), (14f, 36f) }, Pal.Hex("5ac8c0")); for (int i = 0; i < 4; i++) s.Line(12 + i * 7, 41, 19 + i * 6, 36, Pal.White);
        for (int y = 2; y < 20; y++) { float t = (y - 2) / 18f, h = 24 * MathF.Sqrt(1 - (1 - t) * (1 - t)); for (int x = (int)(26 - h); x < 26 + h; x++) { float u = (x - 26) / Math.Max(1, h); int seg = (int)((u + 1) * 3.5f); s.Set(x, y, Pal.Shade(Pal.Hex(seg % 2 == 0 ? "ff6a6a" : "fff4e0"), 1.04f - 0.2f * (u + 1) / 2 - (y > 17 ? 0.12f : 0))); } }
        s.Circle(26, 2, 1.6f, Pal.Gold);
        return s.Outlined(Pal.Outline);
    }

    static Canvas Surfboards()
    {
        var s = new Canvas(34, 46);
        foreach (var (x, c, d) in new[] { (8f, "ffd050", "ff6a6a"), (17f, "5ac8e0", "fff4e0"), (26f, "ff8ab0", "8a5ad0") }) { s.Ellipse(x, 23, 4.2f, 20, Pal.Hex(c)); s.Ellipse(x - 1, 20, 1.2f, 15, Lt(Pal.Hex(c), 0.5f)); s.Rect((int)x - 4, 28, 9, 3, Pal.Hex(d)); s.Rect((int)x - 4, 33, 9, 1, Pal.Hex(d)); }
        s.Rect(1, 36, 32, 3, Pal.Hex("96683e")); s.Rect(3, 36, 2, 9, Pal.Hex("7a5034")); s.Rect(29, 36, 2, 9, Pal.Hex("7a5034"));
        return s.Outlined(Pal.Outline);
    }

    static Canvas SandCastle()
    {
        var s = new Canvas(34, 30); var c = Pal.Hex("e8c888");
        s.Rect(4, 16, 26, 12, c); foreach (var (x, y, h) in new[] { (3, 11, 17), (13, 5, 23), (24, 11, 17) }) { s.Rect(x, y, 8, h, c); s.Line(x, y, x, y + h - 1, Lt(c, 0.5f)); s.Rect(x + 6, y, 2, h, Dk(c, 0.84f)); for (int i = 0; i < 8; i += 3) s.Rect(x + i, y - 2, 2, 2, c); }
        s.Rect(15, 20, 4, 8, Pal.Hex("a8844e")); s.Line(17, 0, 17, 4, Pal.Hex("7a5034")); s.Rect(18, 0, 4, 3, Pal.Red); s.Set(6, 15, Pal.Hex("ff9ab0")); s.Set(27, 16, Pal.Hex("ff9ab0"));
        return s.Outlined(Pal.Hex("8a6a44"));
    }

    static Canvas DragonSkull()
    {
        var s = new Canvas(72, 50); var b = Pal.Hex("e0d4c0");
        s.Line(50, 18, 66, 4, Dk(b, 0.8f), 5); s.Line(50, 18, 64, 5, b, 3); s.Line(44, 14, 54, 1, b, 3);
        s.Ellipse(46, 26, 16, 14, b); s.Poly(new[] { (44f, 14f), (6f, 26f), (4f, 34f), (44f, 38f) }, b); s.Poly(new[] { (44f, 14f), (10f, 25f), (40f, 24f) }, Lt(b, 0.5f));
        s.Poly(new[] { (52f, 38f), (10f, 40f), (8f, 45f), (48f, 46f) }, Dk(b, 0.84f)); s.Ellipse(42, 24, 5.5f, 5, Pal.Hex("2a1c22")); s.Ellipse(42, 25, 2.5f, 2.5f, Pal.Hex("ff7a2a")); s.Ellipse(11, 29, 2.4f, 1.6f, Pal.Hex("2a1c22"));
        for (int x = 8; x < 44; x += 6) { s.Poly(new[] { (x * 1f, 34f), (x + 4f, 34f), (x + 2f, 40f) }, Pal.White); s.Poly(new[] { (x + 3f, 42f), (x + 6f, 42f), (x + 4.5f, 37f) }, Pal.White); }
        return s.Outlined(Pal.Outline);
    }

    static Canvas Ribs()
    {
        var s = new Canvas(84, 44); var b = Pal.Hex("e0d4c0");
        s.Line(2, 40, 82, 36, b, 4); for (int i = 0; i < 6; i++) { int x = 8 + i * 13, h = 34 - Math.Abs(i - 2) * 4; for (int k = 0; k <= 30; k++) { float t = k / 30f; int px = (int)(x + MathF.Sin(t * 2.6f) * 10), py = (int)(40 - h * t); s.Rect(px, py, 4 - k / 12, 2, t < 0.2f ? Dk(b, 0.8f) : b); s.Set(px, py, Lt(b, 0.5f)); } }
        return s.Outlined(Pal.Outline);
    }

    static Canvas Obsidian(int v)
    {
        var s = new Canvas(34, v == 0 ? 52 : 34); int g = s.H - 2;
        foreach (var (x, h, l) in v == 0 ? new[] { (9, 30, -3), (25, 24, 4), (17, 48, 1) } : new[] { (10, 28, 2), (22, 18, 3) })
        { var c = Pal.Hex("3a2e44"); s.Poly(new[] { (x - 6f, g * 1f), (x - 4f + l, g - h + 8f), (x + l * 1f, g - h * 1f), (x + 5f + l, g - h + 9f), (x + 6f, g * 1f) }, c); s.Poly(new[] { (x - 5f, g * 1f), (x - 4f + l, g - h + 8f), (x + l * 1f, g - h * 1f), (x - 1f, g * 1f) }, Pal.Hex("6a5878")); s.Line(x + l, g - h + 1, x, g - 2, Pal.Hex("a890b8")); s.Line(x + 3, g - h / 2, x + 2, g - 3, Pal.Hex("ff6a2a")); }
        return s.Outlined(Pal.Outline);
    }

    static Canvas Vent(int f)
    {
        var s = new Canvas(30, 56); var c = Pal.Hex("5a4850");
        for (int i = 0; i < 7; i++) { float ph = ((f / 6f) + i / 7f) % 1; float y = 40 - ph * 36, r = 2 + ph * 5; int a = (int)(150 * (1 - ph)); for (int py = (int)(y - r); py <= y + r; py++) for (int px = 0; px < 30; px++) { float dx = px - (15 + MathF.Sin(i * 2 + ph * 5) * 4), dy = py - y; if (dx * dx + dy * dy < r * r) s.Blend(px, py, new Color(210, 200, 205, a)); } }
        var o = new Canvas(30, 56); o.Poly(new[] { (3f, 54f), (10f, 41f), (20f, 41f), (27f, 54f) }, c); o.Poly(new[] { (3f, 54f), (10f, 41f), (13f, 41f), (10f, 54f) }, Lt(c)); o.Ellipse(15, 41, 5.5f, 2, Pal.Hex(f % 3 == 0 ? "ffb040" : "ff7a2a")); o.Line(17, 44, 20, 52, Pal.Hex("ff6a2a"));
        s.Blit(o.Outlined(Pal.Outline), 0, 0);
        return s;
    }

    static Canvas Observatory()
    {
        var s = new Canvas(80, 92);
        Wall(s, 14, 48, 52, 40, "stone", Pal.Hex("b8aed4")); for (int y = 48; y < 88; y++) { s.Rect(14, y, 3, 1, Pal.Hex("d8d0ec")); s.Rect(60, y, 6, 1, Pal.Hex("8a80a8")); }
        s.Rect(10, 44, 60, 6, Pal.Hex("d8d0ec")); s.Line(10, 44, 69, 44, Pal.White); s.Line(10, 49, 69, 49, Pal.Hex("6a608c"));
        for (int y = 14; y < 44; y++) for (int x = 12; x < 68; x++) { float dx = (x - 40) / 27f, dy = (y - 44) / 30f; if (dx * dx + dy * dy > 1) continue; s.Set(x, y, MathF.Abs(dx * 5 - MathF.Round(dx * 5)) < 0.08f ? Pal.Hex("2e3a6a") : dx < -0.3f && dy < -0.3f ? Pal.Hex("7a90d8") : dx > 0.4f ? Pal.Hex("3a4a88") : Pal.Hex("5068b4")); }
        s.Poly(new[] { (34f, 42f), (38f, 16f), (50f, 16f), (52f, 42f) }, Pal.Hex("1c1c3a")); s.Line(45, 38, 64, 8, Pal.Hex("c89a48"), 7); s.Line(43, 36, 61, 8, Pal.Hex("f0cc78"), 2); s.Line(62, 11, 66, 5, Pal.Hex("8ad0f0"), 5);
        Door(s, 33, 66, 14, 20, "5a5a9a"); Pane(s, 20, 62, 7, 9, "4a4278", round: true); Pane(s, 53, 62, 7, 9, "4a4278", round: true); foreach (var (x, y) in new[] { (24, 30), (30, 22), (58, 34) }) s.Set(x, y, Pal.Hex("fff4b0"));
        return s.Outlined(Pal.Outline);
    }

    static Canvas BigShroom(string cap, int v)
    {
        var s = new Canvas(46, v == 0 ? 50 : 40); int g = s.H - 2; var c = Pal.Hex(cap); float top = v == 0 ? 17 : 15;
        for (int y = (int)top; y < g; y++) { int w = 4 + (y > g - 5 ? 2 : 0) + (y - (int)top) / 12; s.Rect(23 - w, y, w * 2, 1, Pal.Hex("ece0c8")); s.Rect(23 - w, y, 2, 1, Pal.White); s.Rect(23 + w - 3, y, 3, 1, Pal.Hex("c4b498")); }
        s.Ellipse(23, top + 1, 21, 5, Pal.Hex("e8d4b0")); for (int x = 4; x < 42; x += 3) s.Line(x, (int)top + 2, 23, (int)top + 5, Pal.Hex("c8ac84"));
        for (int y = 1; y <= top + 1; y++) for (int x = 0; x < 46; x++) { float dx = (x - 23) / 22f, dy = (y - top - 1) / top; if (dx * dx + dy * dy <= 1) s.Set(x, y, dx < -0.1f && dy < -0.45f ? Lt(c, 0.3f) : dx > 0.45f || dy > -0.12f ? Dk(c) : c); }
        foreach (var (x, y, r) in new[] { (13f, 10f, 2.6f), (25f, 6f, 3.2f), (35f, 12f, 2.2f), (20f, 14f, 1.6f) }) s.Ellipse(x, y, r, r * 0.8f, v == 0 ? Pal.White : Pal.Hex("c8f0ff"));
        return s.Outlined(Pal.Outline);
    }

    static Canvas FloatStone()
    {
        var s = new Canvas(44, 46); var c = Pal.Hex("a498c8");
        s.Poly(new[] { (3f, 18f), (41f, 18f), (30f, 34f), (22f, 44f), (14f, 34f) }, c); s.Poly(new[] { (3f, 18f), (16f, 18f), (18f, 38f), (14f, 34f) }, Lt(c)); s.Poly(new[] { (41f, 18f), (30f, 18f), (25f, 40f), (30f, 34f) }, Dk(c)); s.Ellipse(22, 17, 20, 5, Pal.Hex("e8e0f4")); s.Ellipse(19, 16, 14, 3, Pal.White);
        foreach (var (x, h) in new[] { (16, 12), (24, 15), (29, 8) }) { s.Poly(new[] { (x - 3f, 17f), (x - 2f, 17f - h + 3), (x * 1f, 17f - h), (x + 3f, 17f) }, Pal.Hex("b89cff")); s.Line(x - 1, 16, x - 1, 19 - h, Pal.Hex("f0e8ff")); }
        s.Set(20, 28, Pal.Hex("fff4b0")); s.Set(26, 24, Pal.Hex("fff4b0"));
        return s.Outlined(Pal.Outline);
    }

    static Canvas HayBale()
    {
        var s = new Canvas(26, 20); var c = Pal.Hex("e8c460");
        s.Ellipse(11, 10, 9, 8.5f, c); s.Rect(11, 1, 9, 18, c); s.Ellipse(19, 10, 5, 8.5f, Dk(c, 0.86f)); for (int r = 2; r < 9; r += 2) for (int k = 0; k < 24; k++) { float a = k * 0.262f; s.Set((int)(10 + MathF.Cos(a) * r), (int)(10 + MathF.Sin(a) * r), Pal.Hex(r % 4 == 2 ? "b88e34" : "f8dc88")); }
        return s.Outlined(Pal.Outline);
    }

    static Canvas Scarecrow()
    {
        var s = new Canvas(30, 40);
        s.Rect(14, 14, 2, 25, Pal.Hex("7a5034")); s.Rect(3, 18, 24, 2, Pal.Hex("7a5034")); s.Rect(9, 17, 12, 12, Pal.Hex("c85a4a")); for (int x = 9; x < 21; x += 4) s.Line(x, 17, x, 28, Pal.Hex("8a3a3a")); s.Rect(4, 17, 5, 5, Pal.Hex("c85a4a")); s.Rect(21, 17, 5, 5, Pal.Hex("c85a4a"));
        foreach (int x in new[] { 2, 3, 26, 27 }) s.Line(x, 18, x, 22, Pal.Hex("e8c460")); s.Circle(15, 11, 5, Pal.Hex("e8cc98")); s.Set(13, 11, Pal.Outline); s.Set(17, 11, Pal.Outline); s.Rect(13, 13, 5, 1, Pal.Hex("8a5a34")); s.Rect(7, 6, 16, 2, Pal.Hex("8a6a3a")); s.Rect(11, 1, 8, 5, Pal.Hex("8a6a3a")); s.Rect(11, 5, 8, 1, Pal.Red);
        return s.Outlined(Pal.Outline);
    }

    static Canvas FlowerBed()
    {
        var s = new Canvas(38, 18); var r = new Random(9); string[] cols = { "ff8fb0", "fff27a", "ffffff", "b49cff", "ff9a5a", "ff5a6a" };
        s.Rect(2, 10, 34, 6, Pal.Hex("7a5034")); for (int x = 2; x < 36; x += 6) { s.Ellipse(x + 3, 14, 3, 2.4f, Pal.Hex("a8a6b0")); s.Set(x + 2, 13, Pal.Hex("d0ced8")); }
        for (int i = 0; i < 13; i++) { int x = 4 + i * 5 / 2, y = 3 + r.Next(5); s.Line(x, y, x, 11, Pal.Hex("5a9a4a")); var c = Pal.Hex(cols[r.Next(6)]); s.Rect(x - 1, y - 1, 3, 3, c); s.Set(x, y, Pal.Hex("ffd050")); }
        return s.Outlined(Pal.Outline);
    }

    static Canvas Nets()
    {
        var s = new Canvas(40, 30);
        foreach (int x in new[] { 3, 34 }) { s.Rect(x, 2, 3, 27, Pal.Hex("8a5a34")); s.Line(x, 2, x, 28, Pal.Hex("b88a5a")); } s.Rect(2, 4, 36, 2, Pal.Hex("8a5a34"));
        for (int x = 7; x < 34; x++) { int l = 14 + (int)(MathF.Sin((x - 7) / 27f * MathF.PI) * 6); for (int y = 6; y < 6 + l; y++) if ((x + y) % 5 == 0 || (x - y + 50) % 5 == 0) s.Set(x, y, Pal.Hex("c8d4b8")); }
        foreach (var (x, y, c) in new[] { (12, 20, "e8604a"), (20, 24, "fff4e0"), (28, 20, "e8604a") }) s.Circle(x, y, 2.2f, Pal.Hex(c)); s.Ellipse(16, 13, 4, 2, Pal.Hex("6ab0e0")); s.Set(21, 12, Pal.Hex("6ab0e0")); s.Set(21, 14, Pal.Hex("6ab0e0"));
        return s.Outlined(Pal.Outline);
    }
}

/// <summary>Better versions of the small things every island uses.</summary>
public static partial class Art
{
    static void BuildSmall()
    {
        T["lighthouse"] = Beacon(false).ToTexture(); T["lighthouse_lit"] = Beacon(true).ToTexture();
        T["lantern"] = StreetLamp().ToTexture();
        T["chest"] = Coffer(false).ToTexture(); T["chest_open"] = Coffer(true).ToTexture();
        T["well"] = Well2().ToTexture(); T["bench"] = Bench2().ToTexture(); T["barrel"] = Barrel2().ToTexture(); T["crate"] = Crate2().ToTexture(); T["mirror"] = Mirror2().ToTexture(); T["altar"] = Altar2().ToTexture(); T["stall"] = Stall2().ToTexture();
        Anim["campfire"] = Enumerable.Range(0, 6).Select(i => Campfire(i).ToTexture()).ToArray();
        T["flower_lamp"] = T["lantern"];
    }

    static Canvas Beacon(bool lit)
    {
        var s = new Canvas(52, 126);
        for (int y = 42; y < 122; y++)
        {
            float t = (y - 42) / 80f; int half = (int)(11 + t * 8), band = (y - 42) / 14;
            for (int x = 26 - half; x < 26 + half; x++)
            {
                float u = (x - 26) / (float)half; var c = band % 2 == 0 ? Pal.Hex("f4efe2") : Pal.Hex("d84e48");
                if ((y - 42) % 7 == 6 && (x + (y / 7 % 2) * 4) % 9 < 7) c = Pal.Shade(c, 0.93f);
                s.Set(x, y, Pal.Mix(Pal.Shade(c, u < -0.65f ? 1.04f : u > 0.6f ? 0.72f : u > 0.2f ? 0.87f : 1), Pal.Hex("3a2a68"), u > 0.2f ? 0.08f : 0));
            }
        }
        for (int y = 112; y < 124; y++) for (int x = 4; x < 48; x++) { if (y < 116 && (x < 6 || x > 45)) continue; s.Set(x, y, (x + y / 4 * 3) % 8 == 0 || y % 4 == 3 ? Pal.Hex("6e6a80") : x < 14 ? Pal.Hex("b4b0c4") : Pal.Hex("9490a6")); }
        Door(s, 20, 98, 12, 18, "5a6aa8"); foreach (int y in new[] { 62, 80 }) Pane(s, 23, y, 6, 8, "4a3a4a", round: true);
        s.Rect(10, 38, 32, 4, Pal.Hex("3a3a52")); s.Line(10, 38, 41, 38, Pal.Hex("6a6a8a")); for (int x = 10; x < 42; x += 4) s.Rect(x, 32, 1, 6, Pal.Hex("4a4a66")); s.Rect(10, 31, 32, 2, Pal.Hex("5a5a7a"));
        s.Rect(15, 18, 22, 20, Pal.Hex("3a3a52")); s.Rect(17, 20, 18, 16, lit ? Pal.Hex("fff09a") : Pal.Hex("52647c")); if (lit) { s.Ellipse(26, 28, 6, 7, Pal.White); } else { s.Line(20, 33, 25, 22, Pal.Hex("7a90a8")); s.Line(22, 33, 27, 22, Pal.Hex("7a90a8")); } foreach (int x in new[] { 22, 29 }) s.Rect(x, 20, 1, 16, Pal.Hex("3a3a52"));
        Roof(s, 26, 7, 18, 3, 14, Pal.Hex("c8483e"), curve: 0.3f); s.Rect(25, 1, 2, 7, Pal.Hex("e8c060")); s.Circle(26, 2, 1.8f, Pal.Hex("fff0a0"));
        return s.Outlined(Pal.Outline);
    }

    static Canvas StreetLamp()
    {
        var s = new Canvas(14, 36); var m = Pal.Hex("4a4460");
        s.Rect(6, 13, 2, 21, m); s.Line(6, 13, 6, 33, Pal.Hex("7a7498")); s.Rect(4, 32, 6, 2, m); s.Rect(5, 22, 4, 1, Pal.Hex("7a7498"));
        s.Rect(3, 4, 8, 9, m); s.Rect(4, 5, 6, 7, Pal.Hex("ffd870")); s.Rect(5, 6, 3, 4, Pal.Hex("fff6cc")); s.Poly(new[] { (2f, 5f), (7f, 0f), (12f, 5f) }, m); s.Line(3, 4, 6, 1, Pal.Hex("7a7498")); s.Rect(3, 12, 8, 1, Pal.Hex("7a7498"));
        return s.Outlined(Pal.Outline);
    }

    static Canvas Coffer(bool open)
    {
        var s = new Canvas(24, 22); var b = Pal.Hex("a86a3a"); var g = Pal.Hex("ffd050"); var gd = Pal.Hex("c8902a");
        for (int x = 3; x < 21; x++) for (int y = 11; y < 20; y++) s.Set(x, y, y == 15 ? Dk(b, 0.7f) : x > 17 ? Dk(b) : y == 11 ? Lt(b) : b);
        if (open)
        {
            for (int x = 3; x < 21; x++) for (int y = 1; y < 8; y++) s.Set(x, y, y < 2 ? Lt(b) : y > 5 ? Pal.Hex("4a2a20") : Dk(b, 0.8f));
            s.Rect(4, 8, 16, 4, Pal.Hex("4a2a20")); foreach (var (x, y, r) in new[] { (7f, 10f, 2.4f), (12f, 9f, 3f), (17f, 10f, 2.4f) }) { s.Circle(x, y, r, g); s.Circle(x - 0.6f, y - 0.8f, r * 0.5f, Pal.Hex("fff4b0")); } s.Set(10, 8, Pal.Hex("ff6a8a")); s.Set(15, 9, Pal.Hex("6ad0ff"));
        }
        else { for (int x = 3; x < 21; x++) for (int y = 4; y < 11; y++) if (!(y == 4 && (x < 5 || x > 18))) s.Set(x, y, y < 6 ? Lt(b, 0.35f) : x > 17 ? Dk(b) : y == 8 ? Dk(b, 0.8f) : b); s.Rect(3, 10, 18, 2, gd); s.Line(3, 10, 20, 10, g); s.Rect(10, 8, 4, 6, g); s.Rect(11, 10, 2, 2, Pal.Hex("4a2a20")); }
        foreach (int x in new[] { 3, 19 }) { s.Rect(x, 12, 2, 8, gd); s.Line(x, 12, x, 19, g); }
        return s.Outlined(Pal.Outline);
    }

    static Canvas Well2()
    {
        var s = new Canvas(34, 42);
        foreach (int x in new[] { 6, 25 }) { s.Rect(x, 12, 3, 18, Pal.Hex("8a5a34")); s.Line(x, 12, x, 29, Pal.Hex("b8865a")); }
        s.Rect(8, 16, 18, 2, Pal.Hex("7a4e30")); s.Line(17, 18, 17, 24, Pal.Hex("e0d0a8")); s.Rect(14, 23, 7, 6, Pal.Hex("a8784a")); s.Line(14, 25, 20, 25, Pal.Hex("6a6a78"));
        s.Ellipse(17, 28, 13, 4, Pal.Hex("8a86a0")); s.Ellipse(17, 28, 10, 2.6f, Pal.Hex("2c4a78")); s.Rect(14, 24, 7, 4, Pal.Hex("a8784a"));
        for (int y = 28; y < 40; y++) for (int x = 4; x < 30; x++) { float u = (x - 17) / 13f; if (y - 28 < 3 * MathF.Sqrt(Math.Max(0, 1 - u * u)) - 0.5f) continue; if (y > 37 + 2 * MathF.Sqrt(Math.Max(0, 1 - u * u))) continue; int r = (y - 28) / 4; s.Set(x, y, (y - 28) % 4 == 3 || (x + r * 4) % 8 == 0 ? Pal.Hex("66627c") : u < -0.5f ? Pal.Hex("bcb8cc") : u > 0.5f ? Pal.Hex("7e7a94") : Pal.Hex("a09cb4")); }
        Roof(s, 17, 2, 13, 6, 16, Pal.Hex("cc5a4a")); s.Rect(5, 35, 4, 2, Pal.Hex("6fa050")); s.Rect(22, 33, 4, 2, Pal.Hex("6fa050"));
        return s.Outlined(Pal.Outline);
    }

    static Canvas Bench2()
    {
        var s = new Canvas(34, 20); var b = Pal.Hex("b8804a");
        foreach (int y in new[] { 2, 6 }) { s.Rect(2, y, 30, 3, b); s.Line(2, y, 31, y, Lt(b, 0.4f)); s.Line(2, y + 2, 31, y + 2, Dk(b)); } s.Rect(1, 11, 32, 3, Lt(b, 0.12f)); s.Line(1, 11, 32, 11, Lt(b, 0.5f)); s.Line(1, 14, 32, 14, Dk(b, 0.6f));
        foreach (int x in new[] { 3, 28 }) { s.Rect(x, 2, 2, 17, Pal.Hex("5a5270")); s.Line(x, 2, x, 18, Pal.Hex("8a82a4")); }
        return s.Outlined(Pal.Outline);
    }

    static Canvas Barrel2()
    {
        var s = new Canvas(18, 22); var b = Pal.Hex("b0743e");
        for (int y = 3; y < 20; y++) { float t = (y - 11) / 9f; int half = (int)(7.4f - t * t * 1.6f); for (int x = 9 - half; x < 9 + half; x++) { float u = (x - 9) / (float)half; s.Set(x, y, y is 6 or 7 or 15 or 16 ? (u < -0.3f ? Pal.Hex("a8a8ba") : Pal.Hex("6a6a80")) : (x - 9 + 12) % 4 == 0 ? Dk(b, 0.74f) : u < -0.35f ? Lt(b) : u > 0.5f ? Dk(b) : b); } }
        s.Ellipse(9, 3.5f, 6, 2, Pal.Hex("8a5a34")); s.Ellipse(9, 3.2f, 4.6f, 1.2f, Pal.Hex("c89058"));
        return s.Outlined(Pal.Outline);
    }

    static Canvas Crate2()
    {
        var s = new Canvas(20, 20); var b = Pal.Hex("c8955a");
        for (int y = 3; y < 18; y++) for (int x = 2; x < 18; x++) s.Set(x, y, (y - 3) % 5 == 4 ? Dk(b, 0.66f) : (y - 3) % 5 == 0 ? Lt(b) : b);
        s.Line(4, 16, 15, 5, Dk(b, 0.86f), 2); s.Rect(2, 2, 16, 2, Lt(b, 0.4f)); s.RectLine(2, 3, 16, 15, Dk(b, 0.7f)); foreach (int x in new[] { 2, 16 }) { s.Rect(x, 3, 2, 15, Dk(b, 0.84f)); s.Set(x, 4, Pal.Hex("6a6a78")); s.Set(x, 16, Pal.Hex("6a6a78")); }
        return s.Outlined(Pal.Outline);
    }

    static Canvas Mirror2()
    {
        var s = new Canvas(22, 38); var g = Pal.Hex("d8a040");
        s.Ellipse(11, 16, 9, 14, g); s.Ellipse(10, 15, 8, 13, Lt(g, 0.5f)); s.Ellipse(11, 16, 7.4f, 12.2f, Pal.Hex("8a6020")); s.Ellipse(11, 16, 6.6f, 11.4f, Pal.Hex("a8dcf0")); s.Line(8, 8, 6, 15, Pal.White, 2); s.Line(14, 18, 11, 25, Pal.Hex("d8f4ff")); s.Circle(11, 2.4f, 2, Pal.Hex("ff7a9a")); s.Rect(9, 29, 4, 5, g); s.Rect(4, 34, 14, 2, Dk(g));
        return s.Outlined(Pal.Outline);
    }

    static Canvas Altar2()
    {
        var s = new Canvas(44, 46); var c = Pal.Hex("a09cb8");
        for (int k = 0; k < 3; k++) { s.Rect(3 + k * 4, 38 - k * 4, 38 - k * 8, 5, k % 2 == 0 ? Dk(c, 0.9f) : c); s.Line(3 + k * 4, 38 - k * 4, 40 - k * 4, 38 - k * 4, Lt(c, 0.4f)); }
        foreach (int x in new[] { 6, 33 }) { s.Rect(x, 14, 5, 22, c); s.Line(x, 14, x, 35, Lt(c, 0.4f)); s.Line(x + 4, 14, x + 4, 35, Dk(c, 0.7f)); s.Poly(new[] { (x - 1f, 14f), (x + 2.5f, 8f), (x + 6f, 14f) }, Dk(c)); foreach (int y in new[] { 18, 24, 30 }) s.Rect(x + 1, y, 3, 2, Pal.Hex("b89cff")); }
        s.Rect(17, 24, 10, 10, c); s.Line(17, 24, 17, 33, Lt(c, 0.4f)); s.Rect(14, 21, 16, 3, Lt(c, 0.15f)); s.Line(14, 23, 29, 23, Dk(c, 0.7f));
        s.Poly(new[] { (22f, 2f), (28f, 10f), (22f, 19f), (16f, 10f) }, Pal.Hex("a080f0")); s.Poly(new[] { (22f, 2f), (22f, 19f), (16f, 10f) }, Pal.Hex("d0b8ff")); s.Poly(new[] { (22f, 5f), (22f, 12f), (18f, 10f) }, Pal.White);
        return s.Outlined(Pal.Outline);
    }

    static Canvas Stall2()
    {
        var s = new Canvas(72, 58);
        foreach (int x in new[] { 7, 62 }) { s.Rect(x, 14, 3, 42, Pal.Hex("7a4e30")); s.Line(x, 14, x, 55, Pal.Hex("a87a50")); }
        Wall(s, 5, 40, 62, 14, "board", Pal.Hex("c08a52")); s.Rect(3, 36, 66, 4, Pal.Hex("dca870")); s.Line(3, 36, 68, 36, Pal.Hex("f6d0a0"));
        // crates of fish on ice
        string[] cols = { "5a9ad0", "f08a5a", "b8c8d8", "e8c050" };
        for (int i = 0; i < 4; i++) { int x = 7 + i * 15; s.Rect(x, 30, 13, 7, Pal.Hex("8a5a34")); s.Rect(x + 1, 30, 11, 3, Pal.Hex("e0f4ff")); for (int k = 0; k < 2; k++) { var f = Pal.Hex(cols[(i + k) % 4]); s.Ellipse(x + 4 + k * 5, 29 - k, 3, 1.8f, f); s.Set(x + 3 + k * 5, 28 - k, Lt(f, 0.6f)); s.Set(x + 7 + k * 5, 27 - k, f); s.Set(x + 7 + k * 5, 30 - k, f); } }
        for (int i = 0; i < 9; i++) { var col = Pal.Hex(i % 2 == 0 ? "e8604a" : "fff4e0"); int a = 2 + i * 68 / 9, b = 2 + (i + 1) * 68 / 9; for (int y = 4; y < 18; y++) s.Rect(a, y, b - a, 1, Pal.Shade(col, y < 7 ? 1.05f : y > 13 ? 0.84f : 0.96f)); s.Ellipse((a + b) / 2f, 18, (b - a) / 2f, 3.4f, Pal.Shade(col, 0.82f)); } s.Rect(2, 3, 68, 2, Pal.Hex("a84034"));
        s.Rect(26, 42, 20, 9, Pal.Paper); s.Circle(32, 46.5f, 2.6f, Pal.Gold); s.Rect(37, 45, 6, 1, Pal.Ink); s.Rect(37, 47, 5, 1, Pal.Ink);
        return s.Outlined(Pal.Outline);
    }

    static Canvas Campfire(int f)
    {
        var s = new Canvas(24, 30); float ph = f / 6f * MathF.PI * 2;
        var o = new Canvas(24, 30);
        for (int i = 0; i < 9; i++) { float a = i * 0.7f; o.Ellipse(12 + MathF.Cos(a) * 9.4f, 24 + MathF.Sin(a) * 3.6f, 2.2f, 1.7f, Pal.Hex(i % 2 == 0 ? "9a96aa" : "7a768c")); }
        o.Line(5, 25, 18, 21, Pal.Hex("8a5a34"), 3); o.Line(6, 21, 19, 25, Pal.Hex("6a4028"), 3);
        s.Blit(o.Outlined(Pal.Outline), 0, 0);
        for (int y = 4; y < 25; y++) { float t = (25 - y) / 21f, sway = MathF.Sin(ph + t * 4) * 2.2f * t, w = 6.4f * MathF.Sin(MathF.Min(1, (1 - t) * 1.4f) * 1.57f) * (1 - t * 0.35f) + (MathF.Sin(ph * 2 + y) > 0.3f ? 0.8f : 0); if (t > 0.86f + 0.1f * MathF.Sin(ph)) continue; for (int x = (int)(12 + sway - w); x <= 12 + sway + w; x++) { float u = MathF.Abs(x - 12 - sway) / Math.Max(0.5f, w); s.Set(x, y, u + t * 0.9f < 0.5f ? Pal.Hex("fff4c0") : u + t * 0.7f < 0.8f ? Pal.Hex("ffc848") : u < 0.85f ? Pal.Hex("ff8a30") : Pal.Hex("e85a24")); } }
        return s;
    }

    /// <summary>Bamboo, and the twisted trees of Hollow Reach.</summary>
    static Canvas Bamboo(int v)
    {
        var s = new Canvas(30, v == 2 ? 36 : 54); int g = s.H - 2; var r = new Random(v + 3);
        for (int i = 0; i < (v == 2 ? 3 : 5); i++)
        {
            int x = 6 + i * (v == 2 ? 7 : 4) + r.Next(2), h = g - 8 - r.Next(v == 2 ? 10 : 16), lean = r.Next(5) - 2; var c = Pal.Hex(i % 2 == 0 ? "86c060" : "6aa84e");
            for (int y = 0; y < h; y++) { int px = x + (int)(lean * (float)y * y / h / h); s.Set(px, g - y, Lt(c)); s.Set(px + 1, g - y, y % 8 == 7 ? Dk(c, 0.6f) : c); s.Set(px + 2, g - y, Dk(c)); }
            for (int k = 0; k < 5; k++) { int y = h - 2 - k * 6, px = x + lean, d = k % 2 == 0 ? 1 : -1; if (y < 10) break; for (int q = 0; q < 6; q++) { s.Set(px + 1 + d * (q + 1), g - y + q / 2, Pal.Hex("7cc45e")); s.Set(px + 1 + d * q, g - y + q / 2 + 1, Pal.Hex("4e8e44")); } }
        }
        return s.Outlined(Pal.Outline);
    }
}

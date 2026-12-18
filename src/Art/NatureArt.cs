using Raylib_cs;

namespace Driftwood;

/// <summary>Plants, rocks and cave things. Trees come in several shapes so woods don't look stamped.</summary>
public static partial class Art
{
    public static int TreeKinds(string kind) => kind is "dead" ? 2 : 3;

    static void BuildNature()
    {
        foreach (var kind in new[] { "oak", "apple", "blossom", "autumn", "pine", "snowpine", "willow", "palm", "starpalm", "dead", "gloom", "bamboo" })
            for (int v = 0; v < TreeKinds(kind); v++) T[$"tree_{kind}{v}"] = TreeVar(kind, v).ToTexture();
        foreach (var (k, c) in new[] { ("grey", "9a9aa4"), ("snow", "c8d4e0"), ("dark", "5a4c54"), ("moss", "7a8a6a"), ("sand", "d8c090"), ("star", "b0a8d8") })
        {
            T["rock_big_" + k] = Rock(c, 0, k).ToTexture();
            T["rock_mid_" + k] = Rock(c, 1, k).ToTexture();
            T["pebbles_" + k] = Rock(c, 2, k).ToTexture();
        }
        foreach (var (k, a, b) in new[] { ("green", "7fb85c", "568a42"), ("marsh", "8a9a50", "5f6e38"), ("snow", "c8d8e4", "90a8bc"), ("star", "c0a8e8", "8c74c0"), ("dry", "a08a70", "6c5a4a"), ("palm", "8cc860", "5a9848"), ("gloom", "8a8ab0", "5c5c84") })
            for (int v = 0; v < 3; v++) T[$"tuft_{k}{v}"] = Tuft(a, b, v).ToTexture();
        string[] petals = { "ff8fb0", "fff27a", "ffffff", "b49cff", "ff9a5a" };
        for (int v = 0; v < petals.Length; v++) T["bloom" + v] = Bloom(petals[v], v).ToTexture();
        T["fern"] = Fern("5c9a4c", "3f7438").ToTexture();
        T["fern_palm"] = Fern("6cbc58", "3f8a48").ToTexture();
        T["mushroom"] = Mushroom("e0584a", "fff4e0").ToTexture();
        T["mushroom2"] = Mushroom("c89a62", "f0e0c0").ToTexture();
        T["log"] = Log().ToTexture();
        T["stump"] = Stump().ToTexture();
        T["sapling"] = Sapling("5d9e4f").ToTexture();
        T["sapling_snow"] = Sapling("d8e6f0").ToTexture();
        T["hibiscus"] = Hibiscus().ToTexture();
        T["driftwood"] = Driftwood().ToTexture();
        T["starfish"] = Starfish().ToTexture();
        T["cattail"] = Cattail().ToTexture();
        T["icicle_rock"] = Spike("b8dcf4", "8cb8dc", "e8f8ff", 0).ToTexture();
        T["spike"] = Spike("8a7a74", "62544f", "a89890", 1).ToTexture();
        T["spike_ice"] = Spike("9cc4ec", "6c94c8", "dcf2ff", 2).ToTexture();
        T["spike_ash"] = Spike("6a5254", "46363a", "8c7070", 3).ToTexture();
        foreach (var (k, a, b) in new[] { ("crystal_blue", "7ac0ff", "e0f6ff"), ("crystal_red", "ff7a4a", "ffe0a8"), ("crystal_star", "b89cff", "f0e8ff") })
        {
            T[k] = Crystal(a, b, 0).ToTexture();
            T[k + "2"] = Crystal(a, b, 1).ToTexture();
        }
        T["shroom"] = GlowShroom(0).ToTexture();
        T["shroom2"] = GlowShroom(1).ToTexture();
        T["float_crate"] = Crate().ToTexture();
        T["float_barrel"] = Canvas.FromRows(new[] { "..kkkkkkkk..", ".kbBrbbrBbk.", "kbbBrbbrBbbk", "kbbBrbbrBbbk", "kBBBRBBRBBBk", ".kBBRBBRBBk.", "..kkkkkkkk.." }, new() { ['k'] = Pal.Outline, ['b'] = Pal.Hex("b8804a"), ['B'] = Pal.Hex("96643a"), ['r'] = Pal.Hex("c8c8d0"), ['R'] = Pal.Hex("8a8a98") }).ToTexture();
        T["float_bottle"] = Canvas.FromRows(new[] { "...kk...", "...cc...", "..kgGk..", ".kgppGk.", ".kgppGk.", ".kgppGk.", "..kkkk.." }, new() { ['k'] = Pal.Outline, ['c'] = Pal.Hex("a8784a"), ['g'] = Pal.Hex("a8f0c8"), ['G'] = Pal.Hex("6ac89a"), ['p'] = Pal.Paper }).ToTexture();
        T["geode"] = Geode(false).ToTexture();
        T["geode_open"] = Geode(true).ToTexture();
    }

    /// <summary>How much bigger than a person-high bush a tree is: grown people should be able to walk under one.</summary>
    const float Grow = 1.42f;
    static int Big(float a) => (int)MathF.Round(a * Grow);

    static Canvas TreeVar(string kind, int v)
    {
        switch (kind)
        {
            case "oak":
            case "apple":
            case "blossom":
            case "autumn":
            case "gloom":
            {
                // v0 round, v1 tall, v2 small
                var (w, h) = v switch { 0 => (Big(34), Big(42)), 1 => (Big(32), Big(50)), _ => (Big(24), Big(32)) };
                var c = new Canvas(w, h);
                int cx = w / 2, crownH = h - Big(v == 2 ? 9 : 13);
                int tw = v == 2 ? 4 : 7;
                Trunk(c, cx - tw / 2, crownH - 8, tw, h - crownH + 6);
                c.Set(cx - tw / 2 - 1, h - 3, Pal.Hex("7a5034")); c.Set(cx + tw / 2 + 1, h - 3, Pal.Hex("5c3c28"));
                var (b, d, l) = kind switch
                {
                    "blossom" => ("f3a6c0", "d4799c", "ffd0e0"),
                    "autumn" => ("e8924a", "c06a34", "ffc06a"),
                    "gloom" => v == 1 ? ("5e5a94", "423e70", "7e7ab8") : ("7a5a94", "563e70", "9c7cb8"),
                    _ => v == 1 ? ("569a4c", "3c7038", "7cc062") : ("62a652", "44793c", "86c86a"),
                };
                Color[] acc = kind switch { "blossom" => new[] { Color.White, Pal.Hex("ffe0ec") }, "apple" => new[] { Pal.Hex("e8504a"), Pal.Hex("ff7a5a") }, "autumn" => new[] { Pal.Hex("ffd88a"), Pal.Hex("a85028") }, "gloom" => new[] { Pal.Hex("8af0d0"), Pal.Hex("5ac8a8") }, _ => null };
                var blobs = v switch
                {
                    0 => new[] { (17f, 12f, 10.5f), (9f, 18f, 8f), (25f, 18f, 8f), (17f, 21f, 9f) },
                    1 => new[] { (16f, 11f, 9f), (9.5f, 19f, 8f), (22.5f, 19f, 8f), (16f, 26f, 10.5f) },
                    _ => new[] { (12f, 9f, 7.5f), (7.5f, 13.5f, 5.5f), (16.5f, 13.5f, 5.5f) },
                };
                for (int i = 0; i < blobs.Length; i++) blobs[i] = (blobs[i].Item1 * Grow, blobs[i].Item2 * Grow, blobs[i].Item3 * Grow);
                c.Blit(LeafCrown(w, h, blobs, Pal.Hex(b), Pal.Hex(d), Pal.Hex(l), StableHash(kind) + v, acc, kind == "blossom" ? 26 : 9), 0, 1);
                return c.Outlined(Pal.Outline);
            }
            case "bamboo": return Bamboo(v);
            case "pine":
            case "snowpine":
            {
                var (w, h, tiers) = v switch
                {
                    0 => (26, 44, new[] { (2, 13, 6), (9, 22, 8), (17, 30, 10), (25, 38, 11) }),
                    1 => (28, 52, new[] { (2, 14, 6), (10, 24, 8), (19, 34, 11), (29, 46, 12) }),
                    _ => (20, 30, new[] { (2, 11, 5), (8, 18, 7), (14, 25, 8) }),
                };
                (w, h) = (Big(w), Big(h)); for (int i = 0; i < tiers.Length; i++) tiers[i] = (Big(tiers[i].Item1), Big(tiers[i].Item2), Big(tiers[i].Item3));
                var c = new Canvas(w, h);
                Trunk(c, w / 2 - 3, h - 12, 6, 10, "6a4430");
                var b = Pal.Hex("3f7a5a"); var d = Pal.Hex("2b5642"); var l = Pal.Hex("589670");
                foreach (var (top, bot, half) in tiers)
                    for (int y = top; y < bot; y++)
                    {
                        float t = (y - top) / (float)(bot - top - 1);
                        int hw = (int)(1 + half * t);
                        for (int x = w / 2 - hw; x < w / 2 + hw; x++)
                        {
                            int rel = x - w / 2;
                            var col = rel >= hw / 3 ? d : rel < -hw / 2 ? l : b;
                            if (y >= bot - 2 && (x + y) % 3 == 0) col = d;
                            if (kind == "snowpine" && (y - top < 3 + (Math.Abs(rel) * 2) % 3 && t < 0.55f || rel < 0 && y > bot - 4 && (x * 7 + top) % 5 < 3)) col = rel > hw / 3 ? Pal.Hex("cfdcea") : Pal.Hex("f6fafe");
                            c.Set(x, y, col);
                        }
                    }
                return c.Outlined(Pal.Outline);
            }
            case "willow":
            {
                var (w, h) = v switch { 0 => (Big(38), Big(44)), 1 => (Big(34), Big(50)), _ => (Big(26), Big(32)) };
                var c = new Canvas(w, h);
                int cx = w / 2;
                Trunk(c, cx - 3, h - 28, v == 2 ? 4 : 7, 26, "5a4a34");
                var b = Pal.Hex("7a9a4a"); var d = Pal.Hex("56743a"); var l = Pal.Hex("9cbc62");
                float s = w / 38f;
                c.Blit(LeafCrown(w, h - 14, new[] { (cx * 1f, 12 * s, 10.5f * s), (10 * s, 17 * s, 8 * s), (28 * s, 17 * s, 8 * s) }, b, d, l, 5 + v, null, 0), 0, 0);
                for (int x = 3; x < w - 3; x += 2)
                {
                    int y0 = (int)(18 * s), ln = 10 + (x * 7 + v * 3) % 13;
                    if (x % 4 == 1) ln += 6;
                    for (int y = y0; y < y0 + ln && y < h - 4; y++) if (c.Solid(x, y0 - 2) || y > y0) c.Set(x, y, x % 4 == 1 ? d : y % 5 == 0 ? l : b);
                }
                return c.Outlined(Pal.Outline);
            }
            case "palm":
            case "starpalm":
            {
                var (w, h, lean) = v switch { 0 => (Big(38), Big(46), 8), 1 => (Big(38), Big(54), -10), _ => (Big(30), Big(34), 4) };
                var c = new Canvas(w, h);
                var trunk = Pal.Hex(kind == "palm" ? "a8804a" : "b8a0c8");
                int topY = v == 2 ? 15 : 21, baseX = w / 2 - lean / 2;
                int tipX = baseX + lean;
                for (int y = topY; y < h - 1; y++)
                {
                    float t = (h - 2 - y) / (float)(h - 2 - topY);
                    int x = baseX + (int)MathF.Round(lean * t * t);
                    c.Rect(x - 2, y, 4, 1, y % 4 == 0 ? Pal.Shade(trunk, 0.75f) : trunk);
                    c.Set(x + 1, y, Pal.Shade(trunk, 0.78f)); if (y % 4 != 0) c.Set(x - 2, y, Pal.Shade(trunk, 1.12f));
                }
                var leaf = Pal.Hex(kind == "palm" ? "56b450" : "9484e0");
                float len = v == 2 ? 15 : 22;
                for (int k = 0; k < 8; k++)
                {
                    float a = -0.35f + k * (MathF.PI + 0.7f) / 7f;      // from the right, over the top, to the left
                    var col = k % 2 == 0 ? leaf : Pal.Shade(leaf, 0.8f);
                    for (int i = 0; i <= 34; i++)
                    {
                        float t = i / 34f;
                        float fx = tipX + MathF.Cos(a) * len * t, fy = topY - 1 - MathF.Sin(a) * len * 0.62f * t + t * t * len * 0.75f;
                        int half = t < 0.12f || t > 0.9f ? 0 : t is > 0.3f and < 0.7f ? 2 : 1;
                        for (int q = -half; q <= half + 1; q++) c.Set((int)fx, (int)fy + q, q > half ? Pal.Shade(col, 0.72f) : q < 0 ? Pal.Shade(col, 1.14f) : col);
                    }
                }
                foreach (int o in new[] { -2, 1 }) c.Circle(tipX + o * 1.5f + 0.5f, topY + 2, 2.4f, Pal.Hex(kind == "palm" ? "7a5034" : "fff4b0"));
                return c.Outlined(Pal.Outline);
            }
            default:
            {
                var c = new Canvas(Big(30), Big(v == 0 ? 40 : 30));
                var col = Pal.Hex("463840"); var lit = Pal.Hex("5e4c54");
                int b = (int)(c.H / Grow) - 2;
                void Limb(float x0, float y0, float x1, float y1, Color q, int w = 1) => c.Line(Big(x0), Big(y0), Big(x1), Big(y1), q, w);
                Limb(15, b, 15, b - 22 + v * 8, col, 6);
                Limb(15, b - 10, 6, b - 20 + v * 6, col, 3); Limb(15, b - 14, 24, b - 24 + v * 8, col, 3);
                Limb(7, b - 19 + v * 6, 4, b - 27 + v * 8, col, 2); Limb(23, b - 23 + v * 8, 26, b - 29 + v * 8, col, 2); Limb(15, b - 20 + v * 8, 17, b - 33 + v * 12, col, 3);
                Limb(14, b, 14, b - 18 + v * 6, lit, 2);
                foreach (var (x, y) in new[] { (6, b - 20 + v * 6), (24, b - 24 + v * 8), (17, b - 30 + v * 12) }) c.Set(Big(x), Big(y), Pal.Hex("ff7a3a"));
                return c.Outlined(Pal.Outline);
            }
        }
    }

    /// <summary>A crown made of leafy clumps: each has its own lit top and shaded underside, with ragged edges.</summary>
    static Canvas LeafCrown(int w, int h, (float cx, float cy, float r)[] blobs, Color b, Color d, Color l, int seed, Color[] accents, int n)
    {
        var rng = new Random(seed);
        var c = new Canvas(w, h);
        foreach (var (cx, cy, r) in blobs.OrderBy(q => q.cy))
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float dx = (x + 0.5f - cx) / r, dy = (y + 0.5f - cy) / r, dd = MathF.Sqrt(dx * dx + dy * dy);
                    float rag = 0.12f * Util.Hash01(x / 2, y / 2, seed);
                    if (dd > 1 - rag) continue;
                    float light = -dx * 0.45f - dy * 0.8f + (Util.Hash01(x / 2, y / 2, seed + 5) - 0.5f) * 0.55f;
                    c.Set(x, y, light > 0.42f ? l : light < -0.38f ? d : b);
                }
        // little leaf marks
        for (int i = 0; i < w * h / 45; i++)
        {
            int x = rng.Next(2, w - 2), y = rng.Next(2, h - 2);
            if (c.Solid(x, y) && c.Solid(x + 1, y + 1) && c.Solid(x - 1, y)) { c.Set(x, y, d); c.Set(x + 1, y, d); }
        }
        for (int i = 0, tries = 0; accents != null && i < n && tries < 400; tries++)
        {
            int x = rng.Next(2, w - 2), y = rng.Next(2, h - 2);
            if (!c.Solid(x, y) || !c.Solid(x + 1, y + 1)) continue;
            var a = accents[rng.Next(accents.Length)];
            c.Set(x, y, a); if (n < 10) { c.Set(x + 1, y, a); c.Set(x, y + 1, Pal.Shade(a, 0.8f)); c.Set(x + 1, y + 1, Pal.Shade(a, 0.8f)); }
            i++;
        }
        return c;
    }

    static Canvas Rock(string col, int size, string kind)
    {
        var b = Pal.Hex(col);
        if (size == 2)
        {
            var p = new Canvas(14, 8);
            foreach (var (x, y, r) in new[] { (3.5f, 5f, 2f), (8.5f, 4f, 2.4f), (11.5f, 5.8f, 1.3f) })
            { p.Ellipse(x, y, r, r * 0.8f, Pal.Shade(b, 0.82f)); p.Ellipse(x - 0.4f, y - 0.6f, r * 0.7f, r * 0.5f, Pal.Shade(b, 1.1f)); }
            return p.Outlined(Pal.Shade(b, 0.48f));
        }
        var (w, h) = size == 0 ? (30, 24) : (18, 15);
        var c = new Canvas(w, h);
        var lumps = size == 0 ? new[] { (19f, 12f, 9f, 9.5f), (10f, 16f, 8f, 6.5f), (23f, 18f, 5f, 4f) } : new[] { (8f, 8.5f, 6.5f, 5.5f), (13f, 10.5f, 3.5f, 3f) };
        foreach (var (cx, cy, rx, ry) in lumps)
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float dx = (x + 0.5f - cx) / rx, dy = (y + 0.5f - cy) / ry;
                    // a faceted boulder: squarish outline, flat lit planes
                    if (MathF.Pow(MathF.Abs(dx), 2.6f) + MathF.Pow(MathF.Abs(dy), 2.6f) > 1) continue;
                    float f = -dx * 0.5f - dy;
                    var t = f > 0.45f ? Pal.Shade(b, 1.22f) : f > -0.1f ? b : f > -0.65f ? Pal.Shade(b, 0.82f) : Pal.Shade(b, 0.66f);
                    if (dx > 0.35f && dy > -0.5f) t = Pal.Shade(t, 0.88f);
                    c.Set(x, y, t);
                }
        if (kind is "grey" or "moss")
            for (int x = 2; x < w - 2; x++) for (int y = 0; y < h; y++) if (c.Solid(x, y)) { int k = (int)(Util.Hash01(x / 2, 4, w) * 3.2f); for (int q = 0; q < k; q++) c.Set(x, y + q, Pal.Hex(q == 0 ? "8ab85e" : "6f9a4c")); break; }
        if (kind == "snow")
            for (int x = 1; x < w - 1; x++) for (int y = 0; y < h; y++) if (c.Solid(x, y)) { int k = 2 + (int)(Util.Hash01(x / 2, 4, w) * 3f); for (int q = 0; q < k; q++) c.Set(x, y + q, Pal.Hex("f6fafe")); break; }
        if (kind == "dark") { c.Line(w / 2, h / 2, w / 2 + 3, h - 5, Pal.Hex("d8582a")); }
        if (kind == "star") foreach (var (x, y) in new[] { (w / 3, h / 2), (w * 2 / 3, h / 3) }) c.Set(x, y, Pal.Hex("fff4b0"));
        return c.Outlined(Pal.Outline);
    }

    static Canvas Tuft(string a, string b, int v)
    {
        var c = new Canvas(11, 9);
        var r = new Random(v * 7 + 1);
        for (int i = 0; i < 5 + v; i++)
        {
            int x = 1 + (i * 9) / (5 + v), len = 3 + r.Next(4 + v / 2), lean = r.Next(3) - 1;
            for (int k = 0; k < len; k++) c.Set(x + (k > len / 2 ? lean : 0), 8 - k, k >= len - 1 ? Pal.Shade(Pal.Hex(a), 1.12f) : k < 2 ? Pal.Hex(b) : Pal.Hex(a));
        }
        return c;
    }

    static Canvas Bloom(string col, int v)
    {
        var c = new Canvas(12, 11);
        var p = Pal.Hex(col);
        foreach (var (x, y) in v % 2 == 0 ? new[] { (2, 5), (6, 2), (9, 6) } : new[] { (3, 2), (8, 4), (4, 7) })
        {
            for (int k = y + 1; k < 11; k++) c.Set(x, k, Pal.Hex("5f9448"));
            c.Set(x + 1, Math.Min(9, y + 3), Pal.Hex("6fa356"));
            c.Set(x - 1, y, p); c.Set(x + 1, y, p); c.Set(x, y - 1, p); c.Set(x, y + 1, Pal.Shade(p, 0.85f)); c.Set(x, y, Pal.Hex(v == 1 ? "e89040" : "ffd050"));
        }
        return c;
    }

    static Canvas Fern(string a, string b)
    {
        var c = new Canvas(17, 11);
        for (int k = 0; k < 6; k++)
        {
            float an = 0.25f + k * 0.53f;
            for (int i = 0; i < 12; i++)
            {
                float t = i / 11f;
                int x = (int)(8 + MathF.Cos(an) * 8 * t), y = (int)(10 - MathF.Sin(an) * 9 * t + t * t * 4);
                c.Set(x, y, Pal.Hex(k % 2 == 0 ? a : b));
                if (i % 2 == 1) c.Set(x, y - 1, Pal.Hex(a));
            }
        }
        return c;
    }

    static Canvas Mushroom(string cap, string dot)
    {
        var c = new Canvas(13, 11);
        c.Rect(4, 6, 2, 4, Pal.Hex("f0e4cc")); c.Rect(9, 8, 1, 2, Pal.Hex("f0e4cc"));
        c.Ellipse(5, 4.5f, 4, 2.8f, Pal.Hex(cap)); c.Rect(1, 6, 8, 1, Pal.Shade(Pal.Hex(cap), 0.7f));
        c.Ellipse(9.5f, 7.4f, 2, 1.3f, Pal.Hex(cap));
        c.Set(3, 3, Pal.Hex(dot)); c.Set(6, 4, Pal.Hex(dot)); c.Set(5, 2, Pal.Hex(dot));
        return c.Pad(1).Outlined(Pal.Outline);
    }

    static Canvas Log()
    {
        var c = new Canvas(28, 12);
        var b = Pal.Hex("8a6242");
        c.Rect(3, 3, 22, 7, b); c.Rect(3, 3, 22, 2, Pal.Shade(b, 1.2f)); c.Rect(3, 8, 22, 2, Pal.Shade(b, 0.75f));
        c.Ellipse(24.5f, 6.5f, 2.5f, 3.5f, Pal.Hex("d8b080")); c.Ellipse(24.5f, 6.5f, 1.2f, 1.8f, Pal.Hex("b08454"));
        for (int x = 5; x < 20; x++) if (Util.Hash01(x / 2, 1, 3) > 0.4f) { c.Set(x, 2, Pal.Hex("7fb85c")); c.Set(x, 3, Pal.Hex("6f9a4c")); }
        c.Line(9, 6, 14, 6, Pal.Shade(b, 0.75f));
        return c.Outlined(Pal.Outline);
    }

    static Canvas Stump()
    {
        var c = new Canvas(16, 13);
        c.Rect(3, 5, 10, 6, Pal.Hex("8a6242")); c.Set(2, 10, Pal.Hex("8a6242")); c.Set(13, 10, Pal.Hex("6a482e")); c.Rect(11, 5, 2, 6, Pal.Hex("6a482e"));
        c.Ellipse(8, 4.5f, 5, 2.8f, Pal.Hex("d8b080")); c.Ellipse(8, 4.5f, 2.6f, 1.4f, Pal.Hex("b88c5c"));
        return c.Outlined(Pal.Outline);
    }

    static Canvas Sapling(string col)
    {
        var b = Pal.Hex(col);
        var c = new Canvas(14, 18);
        Trunk(c, 6, 9, 2, 8);
        c.Blit(LeafCrown(14, 13, new[] { (7f, 5.5f, 5f), (4.5f, 8f, 3.5f), (9.5f, 8f, 3.5f) }, b, Pal.Shade(b, 0.75f), Pal.Shade(b, 1.2f), 3, null, 0), 0, 0);
        return c.Outlined(Pal.Outline);
    }

    static Canvas Hibiscus()
    {
        var b = Pal.Hex("4f9e54");
        var c = LeafCrown(20, 14, new[] { (10f, 7f, 6f), (5f, 8.5f, 4.5f), (15f, 8.5f, 4.5f) }, b, Pal.Shade(b, 0.75f), Pal.Shade(b, 1.2f), 8, null, 0);
        foreach (var (x, y) in new[] { (5, 6), (11, 4), (15, 8), (9, 10) }) { c.Rect(x - 1, y - 1, 3, 3, Pal.Hex("ff5a7a")); c.Set(x, y, Pal.Hex("fff27a")); }
        return c.Pad(1).Outlined(Pal.Outline);
    }

    static Canvas Driftwood()
    {
        var c = new Canvas(24, 11);
        var b = Pal.Hex("c8b498");
        c.Line(2, 8, 20, 6, b, 3); c.Line(2, 9, 20, 7, Pal.Shade(b, 0.78f)); c.Line(12, 6, 16, 2, b, 2); c.Line(6, 7, 4, 4, b);
        c.Line(4, 7, 18, 5, Pal.Shade(b, 1.15f));
        return c.Outlined(Pal.Hex("6a5844"));
    }

    static Canvas Starfish()
    {
        var c = new Canvas(9, 9);
        for (int k = 0; k < 5; k++) { float a = -MathF.PI / 2 + k * MathF.PI * 2 / 5; c.Line(4, 4, (int)MathF.Round(4 + MathF.Cos(a) * 3.2f), (int)MathF.Round(4 + MathF.Sin(a) * 3.2f), Pal.Hex("ff9a5a")); }
        c.Rect(3, 3, 3, 3, Pal.Hex("ffb47a"));
        return c.Outlined(Pal.Hex("b0603a"));
    }

    static Canvas Cattail()
    {
        var c = new Canvas(14, 22);
        foreach (var (x, h) in new[] { (3, 15), (6, 19), (9, 13), (11, 17) })
        {
            for (int y = 21; y > 21 - h; y--) c.Set(x + (y < 12 ? 1 : 0), y, Pal.Hex(x % 2 == 0 ? "6a8a40" : "557236"));
            c.Rect(x + 1, 21 - h, 2, 4, Pal.Hex("7a4e30"));
        }
        return c;
    }

    static Canvas Spike(string mid, string lo, string hi, int seed)
    {
        var c = new Canvas(18, 22);
        foreach (var (cx, hgt, half) in new[] { (5f, 12f, 3.2f), (10.5f, 19f, 4.2f), (14.5f, 9f, 2.6f) })
            for (int y = 0; y < hgt; y++)
            {
                float t = y / hgt, hw = half * t * t * 0.6f + half * t * 0.4f + 0.5f;
                for (int x = (int)(cx - hw); x <= (int)(cx + hw); x++)
                    c.Set(x, (int)(21 - hgt + y), Pal.Hex(x < cx - hw * 0.25f ? hi : x > cx + hw * 0.35f ? lo : mid));
            }
        return c.Outlined(Pal.Outline);
    }

    static Canvas Crystal(string col, string hi, int v)
    {
        var c = new Canvas(20, 22);
        var b = Pal.Hex(col);
        foreach (var (x, y, h, lean) in v == 0 ? new[] { (6, 20, 11, -3), (14, 20, 10, 3), (10, 21, 18, 0) } : new[] { (7, 20, 15, -1), (13, 20, 9, 2) })
        {
            c.Poly(new[] { (x - 3f, y * 1f), (x - 3f + lean, y - h + 4f), (x + lean * 1f, y - h * 1f), (x + 3f + lean, y - h + 4f), (x + 3f, y * 1f) }, b);
            c.Poly(new[] { (x * 1f, y * 1f), (x + lean * 1f, y - h * 1f), (x + 3f + lean, y - h + 4f), (x + 3f, y * 1f) }, Pal.Shade(b, 0.72f));
            c.Line(x - 2, y - 2, x - 2 + lean, y - h + 5, Pal.Hex(hi));
        }
        return c.Outlined(Pal.Shade(b, 0.35f));
    }

    static Canvas GlowShroom(int v)
    {
        var c = new Canvas(20, 18);
        foreach (var (x, y, r) in v == 0 ? new[] { (6, 9, 4.5f), (14, 12, 3.2f), (11, 5, 3.4f) } : new[] { (9, 7, 5.5f), (15, 12, 2.6f) })
        {
            for (int k = y; k < 17; k++) { c.Set(x, k, Pal.Hex("b8e8d8")); c.Set(x + 1, k, Pal.Hex("8ac0b0")); }
            c.Ellipse(x + 0.5f, y, r, r * 0.65f, Pal.Hex("4fd0b4")); c.Ellipse(x, y - 1, r * 0.7f, r * 0.35f, Pal.Hex("a8ffe8"));
            c.Set(x - 1, y, Color.White); c.Set(x + 2, y - 1, Color.White);
        }
        return c.Outlined(Pal.Hex("1c4448"));
    }

    static Canvas Geode(bool open)
    {
        var c = Rock("7c7078", 1, "").Copy();
        if (!open) { foreach (var (x, y) in new[] { (5, 6), (9, 5), (11, 8), (7, 9) }) { c.Set(x, y, Pal.Hex("c8f0ff")); c.Set(x + 1, y, Pal.Hex("8ac0f0")); } return c; }
        var o = new Canvas(18, 15);
        o.Rect(1, 9, 6, 4, Pal.Hex("6a5e66")); o.Rect(11, 9, 6, 4, Pal.Hex("6a5e66")); o.Rect(2, 8, 4, 2, Pal.Hex("b8e0ff")); o.Rect(12, 8, 4, 2, Pal.Hex("b8e0ff"));
        return o.Outlined(Pal.Outline);
    }
}

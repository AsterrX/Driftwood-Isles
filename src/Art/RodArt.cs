using System.Numerics;
using Raylib_cs;

namespace Driftwood;

/// <summary>
/// Every rod pixel by pixel: in the hand, on a card and as an icon. A rod is a curve from the handle to the tip;
/// what it's made of, what grows on it and how it moves is decided here.
/// </summary>
public static class RodArt
{
    static readonly Dictionary<(int x, int y), Color> px = new();
    static readonly Dictionary<string, Texture2D> cards = new(), icons = new();

    /// <summary>In the hand. hand, mid and tip are screen pixels.</summary>
    public static void DrawHeld(RodDef rod, Vector2 hand, Vector2 mid, Vector2 tip, float t, bool reeling)
    {
        Build(rod, hand, mid, tip, t, reeling);
        foreach (var (x, y) in px.Keys)
            foreach (var (dx, dy) in Around)
                if (!px.ContainsKey((x + dx, y + dy))) Raylib.DrawRectangle(x + dx, y + dy, 1, 1, rod.Id == "phantom" ? new Color(30, 60, 60, 110) : Pal.Outline);
        foreach (var (p, c) in px) Raylib.DrawRectangle(p.x, p.y, 1, 1, c);
    }
    static readonly (int, int)[] Around = { (1, 0), (-1, 0), (0, 1), (0, -1) };

    static Texture2D Paint(string id, int w, int h, Vector2 a, Vector2 m, Vector2 b)
    {
        Build(Items.RodById[id], a, m, b, 0.4f, false);
        var c = new Canvas(w, h);
        foreach (var (p, col) in px) if (p.x > 0 && p.y > 0 && p.x < w - 1 && p.y < h - 1) c.Set(p.x, p.y, col);
        return c.Outlined(Pal.Outline).ToTexture();
    }

    /// <summary>The big picture for cards and shops, 54x36.</summary>
    public static Texture2D Card(string id) => cards.TryGetValue(id, out var t) ? t : cards[id] = Paint(id, 54, 36, new(6, 31), new(27, 13), new(48, 5));
    public static Texture2D Icon(string id) => icons.TryGetValue(id, out var t) ? t : icons[id] = Paint(id, 20, 20, new(3, 16), new(9, 9), new(16, 3));

    static Vector2 a0, m0, b0;
    static Vector2 At(float u) => Vector2.Lerp(Vector2.Lerp(a0, m0, u), Vector2.Lerp(m0, b0, u), u);
    static Vector2 Along(float u) { var d = At(Math.Min(1, u + 0.04f)) - At(Math.Max(0, u - 0.04f)); return d.LengthSquared() < 0.01f ? new(1, 0) : Vector2.Normalize(d); }

    /// <summary>A pixel beside the rod: out to its upper side, and further along it.</summary>
    static void Dot(float u, float outward, float along, Color c)
    {
        var d = Along(u); var n = new Vector2(d.Y, -d.X); if (n.Y > 0) n = -n;
        var p = At(u) + n * outward + d * along;
        px[((int)MathF.Floor(p.X), (int)MathF.Floor(p.Y))] = c;
    }

    /// <summary>A small thing stuck on at one spot, drawn upright.</summary>
    static void Stick(float u, float outward, string[] rows, params (char k, string hex)[] pal)
    {
        var d = Along(u); var n = new Vector2(d.Y, -d.X); if (n.Y > 0) n = -n;
        var p = At(u) + n * outward; int w = rows.Max(r => r.Length);
        for (int y = 0; y < rows.Length; y++)
            for (int x = 0; x < rows[y].Length; x++)
                foreach (var (k, hex) in pal) if (rows[y][x] == k) px[((int)MathF.Floor(p.X) - w / 2 + x, (int)MathF.Floor(p.Y) - rows.Length / 2 + y)] = Pal.Hex(hex);
    }

    static void Build(RodDef rod, Vector2 a, Vector2 m, Vector2 b, float t, bool reeling)
    {
        px.Clear(); a0 = a; m0 = m; b0 = b;
        string id = rod.Id;
        var main = Pal.Hex(rod.Color); var lt = Pal.Mix(main, Color.White, 0.4f); var dk = Pal.Mix(Pal.Shade(main, 0.65f), Pal.Hex("3a2a68"), 0.15f);
        Color H(string h) => Pal.Hex(h);
        float len = Vector2.Distance(a, m) + Vector2.Distance(m, b);
        int n = Math.Max(8, (int)(len * 1.15f));
        bool fat = id is "steady" or "harpoon" or "abyss" or "leviathan" or "tidecaller" or "obsidian";
        for (int i = 0; i <= n; i++)
        {
            float u = i / (float)n;
            float wob = id switch { "driftwood" => MathF.Sin(i * 0.8f) * 0.8f, "storm" => (i / 3 % 2 == 0 ? 1 : -1) * 0.7f, "castaway" => MathF.Sin(i * 0.45f) * 0.7f, "mosswood" => MathF.Sin(i * 0.6f) * 0.5f, _ => 0 };
            var c = id switch
            {
                "bamboo" => i % 6 == 0 ? dk : i % 6 == 1 ? lt : main,
                "clover" => i % 5 < 2 ? H("8a5a34") : main,
                "mosswood" => i % 4 == 0 ? H("8ac05a") : H("7a5a3a"),
                "swift" => i % 7 < 2 ? H("f4fcff") : i % 7 == 2 ? H("a0e0ff") : main,
                "steady" => i % 9 == 0 ? H("ffd050") : i % 3 == 0 ? dk : main,
                "coral" => i % 5 == 0 ? H("ffd8e4") : i % 5 == 2 ? H("e85a88") : main,
                "sakura" => i % 4 == 0 ? H("8a5a50") : H("6a4038"),
                "festival" => i % 6 < 3 ? H("e04a6a") : H("fff0d0"),
                "frostbite" => i % 4 == 0 ? H("f4ffff") : i % 4 == 1 ? H("b8ecff") : main,
                "phantom" => Pal.A(i % 5 == 0 ? H("d8fff0") : main, 120 + (int)(90 * MathF.Sin(t * 3 + i * 0.4f))),
                "harpoon" => i % 5 == 0 ? H("e0d0b0") : i % 5 == 1 ? H("b89a6a") : H("8a94a4"),
                "magma" => (i + (int)(t * 6)) % 6 < 2 ? H("ffd050") : (i + (int)(t * 6)) % 6 == 2 ? H("ff6a2a") : H("4a3038"),
                "clockwork" => i % 6 == 0 ? H("fff0c0") : i % 6 == 3 ? H("8a5a28") : main,
                "moon" => i % 5 == 0 ? H("8a8ac8") : i % 2 == 0 ? H("f4f4ff") : main,
                "abyss" => i % 6 == 0 ? Pal.Mix(H("8a5aff"), H("d0b0ff"), 0.5f + 0.5f * MathF.Sin(t * 4 + i)) : main,
                "tidecaller" => (i - (int)(t * 8)) % 7 is 0 or -6 ? H("e8fffc") : i % 3 == 0 ? H("2a80b0") : main,
                "starlight" => i % 4 == 0 ? Color.White : Pal.HSV(u * 0.6f + t * 0.25f, 0.4f, 1),
                "cascade" => ((i - (int)(t * 14)) % 6 + 6) % 6 < 2 ? H("f0fcff") : i % 3 == 0 ? H("2a70b0") : main,
                "spore" => i % 5 == 0 ? H("d0ffb0") : i % 3 == 0 ? dk : main,
                "castaway" => i % 8 is 0 or 1 ? H("f0e0b0") : i % 4 == 2 ? H("8a5a30") : main,
                "skyline" => i % 6 < 2 ? Color.White : main,
                "obsidian" => i % 7 == (int)(t * 5) % 7 ? H("ff9050") : i % 3 == 0 ? H("8a6a98") : H("3a2a44"),
                "arcade" => Pal.Hex(new[] { "70f0f0", "ff70c0", "ffe060" }[((i - (int)(t * 8)) % 9 + 9) % 9 / 3]),
                "driftwood" => i % 5 == 0 ? H("8a6a4a") : i % 7 == 0 ? H("d8c8b0") : main,
                "gnome" => i % 4 == 0 ? Color.White : main,
                "duck" => i % 6 == 0 ? H("ffa020") : main,
                "collector" => i % 5 == 0 ? H("fff4c0") : i % 5 == 3 ? H("a86a18") : main,
                "prism" => i % 3 == 0 ? Color.White : Pal.HSV(u * 1.2f, 0.35f, 1),
                "storm" => i % 5 == (int)(t * 9) % 5 ? H("ffffa0") : i % 3 == 0 ? H("3a4878") : main,
                "leviathan" => i % 4 == 0 ? H("ffe070") : i % 2 == 0 ? H("1a6a90") : H("40b8d8"),
                _ => u > 0.85f ? lt : i % 5 == 0 ? dk : main,
            };
            Dot(u, wob, 0, c);
            if (u < (fat ? 0.75f : 0.42f)) Dot(u, wob - 1, 0, Pal.Mix(c, H("2a2048"), 0.35f));
        }
        // the grip, in cork, rope or something stranger
        var (g1, g2) = id switch
        {
            "steady" or "harpoon" or "castaway" => ("c8a870", "8a6a40"), "magma" or "obsidian" => ("6a4a50", "3a2a30"), "frostbite" or "skyline" => ("e8f4ff", "8ab8e0"), "abyss" or "spore" => ("3a2a60", "241a40"),
            "tidecaller" or "leviathan" or "collector" or "clockwork" => ("ffe090", "b8801c"), "moon" or "starlight" or "prism" => ("5a5aa0", "3a3a70"), "arcade" => ("4a3a80", "2a2050"), "gnome" or "festival" => ("ffd050", "c88a20"),
            "phantom" => ("6a9a90", "3a6a60"), "sakura" => ("f0c8d0", "c88898"), "duck" => ("ff9a30", "d06a10"), _ => ("d8b080", "a07848"),
        };
        int grip = Math.Max(4, n / 6);
        for (int i = 0; i <= grip; i++) for (int k = -1; k <= 0; k++) Dot(i / (float)n, k, 0, i == 0 || i == grip ? H("5a4a50") : H((i + k) % 2 == 0 ? g1 : g2));
        // the reel hangs underneath
        float ru = (grip + 2.5f) / n; bool spin = reeling && (int)(t * 16) % 2 == 0;
        if (id == "clockwork") Stick(ru, -4, spin ? new[] { ".o.o.", "ooooo", ".oko.", "ooooo", ".o.o." } : new[] { "..o..", ".ooo.", "ookoo", ".ooo.", "..o.." }, ('o', "f0c060"), ('k', "6a4418"));
        else if (id == "duck") Stick(ru, -4, new[] { ".yy..", "ykyo.", "yyyy.", ".yyyy" }, ('y', "ffe040"), ('k', "2b2135"), ('o', "ff8a20"));
        else Stick(ru, -3, spin ? new[] { ".rr", "rkr", "rr." } : new[] { "rr.", "rkr", ".rr" }, ('r', id is "collector" or "tidecaller" or "leviathan" ? "ffe890" : id is "arcade" ? "ffe060" : "d0d4e0"), ('k', "6a7088"));
        // and what makes it this rod and no other
        switch (id)
        {
            case "willow": Stick(0.8f, 1, new[] { ".g", "gg" }, ('g', "7ab85a")); break;
            case "clover": Stick(0.5f, 2, new[] { "g.g", ".l.", "g.g" }, ('g', "6ad06a"), ('l', "c8ffb0")); Stick(0.82f, 1, new[] { "g.", ".g" }, ('g', "6ad06a")); break;
            case "mosswood": Stick(0.45f, 2, new[] { ".gg", "ggl" }, ('g', "6aa84a"), ('l', "b8e888")); Stick(0.75f, 2, new[] { "gl", ".g" }, ('g', "6aa84a"), ('l', "b8e888")); break;
            case "swift": Stick(0.33f, 2, new[] { "w..", "ww.", ".ww" }, ('w', "d0f0ff")); Stick(0.4f, -2, new[] { ".w", "w." }, ('w', "a0d8ff")); break;
            case "coral": foreach (var (u, o) in new[] { (0.4f, 2f), (0.55f, -2f), (0.7f, 2f), (0.86f, -1.5f) }) Stick(u, o, new[] { "w.w", ".p." }, ('w', "fff0f4"), ('p', "ff8ab0")); break;
            case "sakura": foreach (var (u, o) in new[] { (0.42f, 2f), (0.62f, -2f), (0.8f, 2f), (0.97f, 0f) }) Stick(u, o, new[] { ".p.", "pyp", ".p." }, ('p', "ffb0cc"), ('y', "fff0a0")); break;
            case "festival": Stick(0.6f, -3, new[] { ".k.", "ryr", "ryr", ".k." }, ('k', "6a3a30"), ('r', "ff6a4a"), ('y', "ffe080")); Stick(0.92f, 1, new[] { "y.y", ".y." }, ('y', "ffd050")); break;
            case "frostbite": foreach (float u in new[] { 0.45f, 0.6f, 0.75f }) { Dot(u, 1, 0, H("e8fcff")); Dot(u, 2, 0, H("c8f0ff")); Dot(u, 3, 0, Color.White); } break;
            case "harpoon": Stick(0.98f, 0, new[] { "..w", "www", ".ws" }, ('w', "e8eef4"), ('s', "8a94a4")); Stick(0.4f, -2, new[] { "r", "r", "r" }, ('r', "e0c890")); break;
            case "magma": Stick(0.5f, 2, new[] { ".o", "oy" }, ('o', "ff7a2a"), ('y', "ffe070")); Stick(0.95f, 1, new[] { "o.", "yo" }, ('o', "ff7a2a"), ('y', "ffe070")); break;
            case "clockwork": Stick(0.62f, 2, (int)(t * 3) % 2 == 0 ? new[] { ".o.", "oko", ".o." } : new[] { "o.o", ".k.", "o.o" }, ('o', "ffd880"), ('k', "8a5a28")); break;
            case "moon": Stick(0.93f, 2, new[] { ".yy", "yy.", "yy.", ".yy" }, ('y', "fff8c8")); Dot(0.55f, 2, 0, H("fff8c8")); break;
            case "abyss": Stick(0.9f, 1, new[] { ".pp.", "p..p", "...p" }, ('p', "8a5ae0")); Dot(0.5f, 1, 0, H("c0a0ff")); Dot(0.68f, 1, 0, H("c0a0ff")); break;
            case "tidecaller": Stick(0.5f, 2, new[] { ".ww", "wt.", "t.." }, ('w', "f0ffff"), ('t', "50c8d8")); Stick(0.78f, 2, new[] { ".ww", "wt." }, ('w', "f0ffff"), ('t', "50c8d8")); Stick(0.97f, 0, new[] { "yy", "yw" }, ('y', "ffe080"), ('w', "fff8e0")); break;
            case "starlight": Stick(0.97f, 0, new[] { "..y..", ".yyy.", "yywyy", ".yyy.", "..y.." }, ('y', "ffe880"), ('w', "ffffff")); for (int i = 0; i < 3; i++) { float u = (t * 0.4f + i / 3f) % 1; Dot(u, 2 + i % 2, 0, Color.White); } break;
            case "cascade": for (int i = 0; i < 3; i++) { float k = (t * 1.3f + i / 3f) % 1; var p = At(0.4f + i * 0.2f); px[((int)p.X, (int)(p.Y + 2 + k * 5))] = H("c0ecff"); } break;
            case "spore": Stick(0.48f, 2, new[] { ".pp.", "pwpp", ".ss." }, ('p', "d060c0"), ('w', "fff0ff"), ('s', "f0e0d0")); Stick(0.75f, 2, new[] { "pwp", ".s." }, ('p', "a070e0"), ('w', "fff0ff"), ('s', "f0e0d0")); break;
            case "castaway": Stick(0.72f, 3, new[] { "ww.", "www", "rrr", "ww." }, ('w', "fff4e0"), ('r', "e86050")); break;
            case "skyline": Stick(0.38f, 2, new[] { "ww..", ".www", "..ww" }, ('w', "ffffff")); Stick(0.8f, 1, new[] { ".ww.", "wwww" }, ('w', "e8f6ff")); break;
            case "obsidian": foreach (float u in new[] { 0.42f, 0.58f, 0.74f }) { Dot(u, 1, 0, H("6a4a78")); Dot(u, 2, 0, H("c8a0d8")); } Stick(0.96f, 0, new[] { ".o", "oo" }, ('o', "ff7a3a")); break;
            case "arcade": Stick(0.55f, 2, new[] { "yyy", ".ky", ".y.", ".y." }, ('y', "ffe060"), ('k', "ffa030")); break;
            case "driftwood": Stick(0.55f, 2, new[] { "b.", ".b" }, ('b', "8a6a4a")); Stick(0.4f, -2, new[] { "ss" }, ('s', "ffe0d8")); break;
            case "gnome": Stick(0.95f, 1, new[] { "..r.", ".rr.", "rrrr", "wwww" }, ('r', "f05050"), ('w', "ffffff")); break;
            case "collector": foreach (var (u, c) in new[] { (0.42f, "ff6a8a"), (0.56f, "6ad0ff"), (0.7f, "8af08a"), (0.84f, "d09aff") }) { Dot(u, 1, 0, H(c)); Dot(u, 2, 0, Color.White); } break;
            case "prism": foreach (var (u, o) in new[] { (0.42f, 2f), (0.6f, -2f), (0.78f, 2f) }) Stick(u, o, new[] { "a.", "ab", ".b" }, ('a', "ffd0f0"), ('b', "a0d8ff")); break;
            case "storm": if ((int)(t * 7) % 3 != 0) Stick(0.75f + (int)(t * 7) % 2 * 0.1f, 3, new[] { "..y", ".y.", "yyy", ".y." }, ('y', "fff070")); Stick(0.4f, 2, new[] { ".cc", "ccc" }, ('c', "a8b8e0")); break;
            case "leviathan": foreach (float u in new[] { 0.36f, 0.48f, 0.6f, 0.72f, 0.84f }) { Dot(u, 1, 0, H("40d0e0")); Dot(u, 2, 0, H("a0fff0")); Dot(u, 3, -1, H("e0fffa")); } Stick(0.98f, 0, new[] { "yy", "yy" }, ('y', "ffe070")); break;
        }
    }
}

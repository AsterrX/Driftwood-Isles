using System.Numerics;
using Raylib_cs;

namespace Driftwood;

/// <summary>The 48x32 portraits of every fish: shaded bodies, rayed fins, scales and proper faces.</summary>
public static class BigFish
{
    public const int W = 48, H = 32;

    sealed class Pen
    {
        public readonly Canvas C = new(W, H);
        public readonly bool[] Skin = new bool[W * H];      // what patterns are painted on
        public readonly float[] Lit = new float[W * H];     // -1 dark .. 1 light
        public FishDef F;
        public Color Body, Belly, Fin;
        public Random R;

        /// <summary>A colour in five steps: cooler in the shade, warmer in the light.</summary>
        public static Color Tone(Color c, float v)
        {
            v = MathF.Round(Math.Clamp(v, -1, 1) * 2.5f) / 2.5f;
            return v < 0 ? Pal.Mix(c, Pal.Mix(Pal.Shade(c, 0.45f), Pal.Hex("2a2458"), 0.35f), -v * 0.85f) : Pal.Mix(c, Pal.Mix(Pal.Shade(c, 1.35f), Pal.Hex("fff8dc"), 0.45f), v * 0.7f);
        }

        public void Dot(int x, int y, Color c, float v, bool skin)
        {
            if (x < 1 || y < 1 || x >= W - 1 || y >= H - 1) return;
            C.Set(x, y, Tone(c, v)); Skin[y * W + x] = skin; Lit[y * W + x] = v;
        }

        /// <summary>Fills wherever inside() says so; it returns how deep in the shape a spot is (0 edge .. 1 middle) or a negative number.</summary>
        public void Fill(Func<float, float, float> inside, Func<float, float, Color> col, float cy, float ry, bool skin = true)
        {
            for (int y = 1; y < H - 1; y++)
                for (int x = 1; x < W - 1; x++)
                {
                    float d = inside(x + 0.5f, y + 0.5f);
                    if (d < 0) continue;
                    float v = (cy - y - 0.5f) / ry;
                    Dot(x, y, col(x + 0.5f, y + 0.5f), v * 0.95f - (d < 0.18f && v < 0 ? 0.35f : 0) + (v > 0.35f && d > 0.15f && d < 0.5f ? 0.25f : 0), skin);
                }
        }

        /// <summary>A fin: a soft polygon with rays running from its root.</summary>
        public void FinShape((float x, float y)[] p, Vector2 root, Color? c = null, float shade = 0, bool skin = false)
        {
            var col = c ?? Fin;
            var t = new Canvas(W, H); t.Poly(p, Color.White);
            float far = p.Max(q => Vector2.Distance(new(q.x, q.y), root)) + 0.01f;
            for (int y = 1; y < H - 1; y++)
                for (int x = 1; x < W - 1; x++)
                {
                    if (t.Get(x, y).A == 0) continue;
                    var d = new Vector2(x + 0.5f, y + 0.5f) - root;
                    float a = MathF.Atan2(d.Y, d.X), r = d.Length() / far;
                    bool ray = ((int)MathF.Floor(a * 7 + 40)) % 2 == 0;
                    Dot(x, y, col, (ray ? -0.35f : 0.1f) + r * 0.45f + shade, skin);
                }
        }

        public void Eye(int x, int y, int r = 2, bool mean = false)
        {
            if (r >= 2)
            {
                C.Ellipse(x + 0.5f, y + 0.5f, 2.6f, 2.6f, Pal.Hex("fffaf0"));
                C.Rect(x, y - 1, 2, 3, Pal.Hex("1c1428")); C.Set(x + 1, y - 1, Color.White); C.Set(x - 1, y, Pal.Hex("d8d0dc"));
                if (mean) { C.Set(x - 2, y - 2, Pal.Outline); C.Set(x - 1, y - 2, Pal.Outline); C.Set(x, y - 2, Pal.Outline); C.Set(x + 1, y - 1, Pal.Outline); C.Set(x + 2, y - 1, Pal.Outline); }
            }
            else { C.Rect(x - 1, y - 1, 3, 2, Pal.Hex("1c1428")); C.Set(x, y - 1, Color.White); }
        }

        public void Each(Func<int, int, Color, float, Color?> f)
        {
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) if (Skin[y * W + x] && f(x, y, C.Get(x, y), Lit[y * W + x]) is Color c) C.Set(x, y, c);
        }
    }

    public static Canvas Draw(FishDef f)
    {
        var p = new Pen { F = f, Body = Pal.Hex(f.Colors[0]), Belly = Pal.Hex(f.Colors[1]), Fin = Pal.Hex(f.Colors[2]), R = new Random(Art.StableHash(f.Id)) };
        bool mean = f.Rarity is "Epic" or "Legendary" or "Mythic" or "Exotic" or "Secret", fancy = f.Extras.Contains("fins");
        Action face = () => { };
        switch (f.Shape)
        {
            case "fish" or "slim" or "round": face = Swimmer(p, mean, fancy); break;
            case "long" or "dragon": face = Serpent(p, mean, fancy); break;
            case "flat": face = Ray(p, mean); break;
            case "jelly": face = Jelly(p); break;
            case "squid": face = Squid(p, mean); break;
            case "crab": face = Crab(p); break;
            case "seahorse": face = Seahorse(p, fancy); break;
            case "shark": face = Shark(p); break;
            case "whale": face = Whale(p, fancy); break;
            case "mola": face = Mola(p); break;
            case "turtle": face = Turtle(p); break;
            default: return FishArt.Base(f).Scaled(2);
        }
        Pattern(p);
        face();
        if (f.Extras.Contains("spines"))
        {
            var edge = new List<(int x, int y, int dx, int dy)>();
            for (int y = 2; y < H - 2; y++) for (int x = 10; x < W - 8; x++)
                    if (p.Skin[y * W + x]) foreach (var (dx, dy) in new[] { (0, -1), (0, 1) }) if (!p.C.Solid(x, y + dy) && x % 4 == 0) edge.Add((x, y, x < 24 ? -1 : x > 30 ? 1 : 0, dy));
            foreach (var (x, y, dx, dy) in edge) { p.C.Set(x + dx / 2, y + dy, Pen.Tone(p.Fin, -0.3f)); p.C.Set(x + dx, y + dy * 2, Pen.Tone(p.Fin, 0.3f)); }
        }
        return p.C.Outlined(Pal.Mix(Pal.Outline, Pal.Shade(p.Body, 0.4f), 0.3f));
    }

    static void Pattern(Pen p)
    {
        var dark = Pal.Mix(p.Body, p.Fin, 0.75f);
        switch (p.F.Pattern)
        {
            case "stripes": p.Each((x, y, c, v) => (x + (int)(MathF.Sin(y * 0.6f) * 1.3f)) % 6 < 2 && v > -0.35f ? Pen.Tone(dark, v) : null); break;
            case "bands": p.Each((x, y, c, v) => { int q = (x + (int)(MathF.Sin(y * 0.45f + 1) * 1.2f) + 2) % 11; return q < 3 ? Pen.Tone(p.Belly, v) : q == 3 ? Pen.Tone(p.Body, v - 0.4f) : null; }); break;
            case "spots":
            {
                var cells = new List<(float x, float y, float r)>();
                for (int i = 0; i < 60 && cells.Count < 11; i++)
                {
                    float x = p.R.Next(6, W - 6), y = p.R.Next(4, H - 6), r = 1.1f + (float)p.R.NextDouble() * 1.5f;
                    if (!p.Skin[(int)y * W + (int)x] || cells.Any(q => Vector2.Distance(new(q.x, q.y), new(x, y)) < q.r + r + 1.4f)) continue;
                    cells.Add((x, y, r));
                }
                p.Each((x, y, c, v) => cells.Any(q => (x - q.x) * (x - q.x) + (y - q.y) * (y - q.y) <= q.r * q.r) ? Pen.Tone(p.Fin, v * 0.8f) : null);
                break;
            }
            case "glow":
                for (int i = 0; i < 46; i++)
                {
                    int x = p.R.Next(5, W - 5), y = p.R.Next(3, H - 3);
                    if (!p.Skin[y * W + x]) continue;
                    var g = Pal.Mix(p.Fin, Color.White, 0.35f);
                    p.C.Set(x, y, g);
                    if (i % 3 == 0) foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) }) if (p.Skin[(y + dy) * W + x + dx]) p.C.Set(x + dx, y + dy, Pal.Mix(p.C.Get(x + dx, y + dy), g, 0.45f));
                }
                break;
            default:
                if (p.F.Shape is "fish" or "round") p.Each((x, y, c, v) => v is > -0.3f and < 0.75f && (y % 3 == 0 && (x + y / 3 % 2 * 2) % 4 == 0) ? Pen.Tone(p.Body, v - 0.45f) : null);
                break;
        }
    }

    static Action Swimmer(Pen p, bool mean, bool fancy)
    {
        var f = p.F;
        float ry = f.Shape == "fish" ? 7.4f : f.Shape == "slim" ? 4.6f : 9.6f, x0 = f.Shape == "round" ? 14 : 11, x1 = f.Shape == "round" ? 41 : 44, cy = 16.5f;
        float Half(float x) { float t = (x - x0) / (x1 - x0); if (t is < 0 or > 1) return -1; return ry * MathF.Pow(MathF.Sin(MathF.PI * MathF.Pow(t, 0.62f + (f.Shape == "round" ? 0.16f : 0))), 0.78f) * (t > 0.5f ? 1 : 0.32f + 0.68f * MathF.Pow(t * 2, 0.8f)); }
        float tl = f.Shape == "round" ? 9 : 11, sp = f.Shape == "slim" ? 5.5f : 8.2f; if (fancy) { tl += 1; sp += 3.4f; }
        // tail, back and belly fins
        p.FinShape(new[] { (x0 + 3, cy - 1.6f), (x0 - tl + 3, cy - sp), (x0 - tl + 1.5f, cy - sp * 0.75f), (x0 - tl + 6.5f, cy), (x0 - tl + 1.5f, cy + sp * 0.75f), (x0 - tl + 3, cy + sp), (x0 + 3, cy + 1.6f) }, new(x0 + 4, cy));
        float top = cy - ry, hi = f.Shape == "slim" ? 4 : 5; if (fancy) hi += 3.5f;
        p.FinShape(new[] { (x0 + 8, top + 4), (x0 + 9, top - hi * 0.45f), (x0 + 13, top - hi), (x0 + 18, top - hi * 0.7f), (x0 + 24, top + 1.5f), (x0 + 22, top + 4) }, new(x0 + 18, top + 9));
        p.FinShape(new[] { (x0 + 6, cy + ry * 0.55f), (x0 + 4, cy + ry + hi * 0.55f), (x0 + 11, cy + ry * 0.9f) }, new(x0 + 11, cy + 1), null, -0.2f);
        p.FinShape(new[] { (x0 + 17, cy + ry - 2.5f), (x0 + 13.5f, cy + ry + hi * 0.7f), (x0 + 17, cy + ry + hi * 0.6f), (x0 + 22, cy + ry - 2) }, new(x0 + 21, cy + 2), null, -0.2f);
        float bellyAt = 0.28f;
        p.Fill((x, y) => { float h = Half(x); return h <= 0 ? -1 : 1 - MathF.Abs(y - cy) / h; }, (x, y) => (y - cy) / Math.Max(1, Half(x)) > bellyAt + 0.12f * MathF.Sin(x * 0.5f) ? p.Belly : p.Body, cy, ry);
        return () =>
        {
            int hx = (int)(x0 + (x1 - x0) * 0.74f);
            // gill, side fin, mouth, eye
            for (int y = -(int)(ry * 0.5f); y <= (int)(ry * 0.55f); y++) { int x = hx - 3 - (int)(y * y * 0.07f); if (p.C.Solid(x, (int)cy + y)) p.C.Set(x, (int)cy + y, Pen.Tone(p.Body, -0.75f)); }
            float fl = f.Shape == "slim" ? 0.7f : 1;
            p.FinShape(new[] { (hx - 5f, cy + 0.5f), (hx - 13 * fl, cy + 2), (hx - 12 * fl, cy + 5.5f * fl), (hx - 7f, cy + 4.5f * fl) }, new(hx - 4, cy + 1), null, 0.25f);
            int mx = (int)x1 - 1, my = (int)cy + 2;
            foreach (var (dx, dy) in mean ? new[] { (0, 0), (-1, 0), (-2, 1), (-3, 1), (-4, 1) } : new[] { (0, 0), (-1, 0), (-2, 1) }) p.C.Set(mx + dx - 1, my + dy, Pal.Hex("3a2438"));
            int ey = (int)(cy - ry * 0.22f), ex = hx + (f.Shape == "slim" ? 2 : 1);
            p.Eye(ex, ey, f.Shape == "slim" ? 1 : 2, mean);
            if (f.Extras.Contains("eyes")) { p.C.Set(ex, ey - 1, Pal.Hex("60ff90")); p.C.Set(ex + 1, ey, Pal.Hex("60ff90")); p.C.Set(ex + 1, ey - 1, Pal.Hex("d0ffe0")); }
            if (f.Extras.Contains("whiskers")) for (int i = 0; i < 6; i++) { p.C.Set(mx - 2 - i / 3, my + 3 + i, Pen.Tone(p.Fin, -0.5f)); p.C.Set(mx - 5 - i / 2, my + 3 + i, Pen.Tone(p.Fin, -0.5f)); }
            if (f.Extras.Contains("lure")) { p.C.Line(hx, (int)(cy - ry), hx + 3, (int)(cy - ry) - 4, Pal.Outline); p.C.Line(hx + 3, (int)(cy - ry) - 4, hx + 8, (int)(cy - ry) - 3, Pal.Outline); p.C.Circle(hx + 10, cy - ry - 0.5f, 2, p.Fin); p.C.Set(hx + 9, (int)(cy - ry) - 1, Color.White); }
        };
    }

    static Action Serpent(Pen p, bool mean, bool fancy)
    {
        bool dragon = p.F.Shape == "dragon";
        float amp = dragon ? 5.6f : 3.4f, cy = dragon ? 18.5f : 17, fat = dragon ? 3.7f : 3.4f, freq = dragon ? 0.19f : 0.24f;
        float Mid(float x) => cy + MathF.Sin(x * freq + (dragon ? 1.9f : 0.9f)) * amp * Math.Clamp((40 - x) / 14, 0, 1);
        float Half(float x) { float t = (x - 2) / 38f; return t < 0 ? 0 : fat * MathF.Min(1, 0.22f + t * 2.1f); }
        // crest
        for (int x = 5; x < 36; x++)
        {
            int h = dragon ? (x % 4 == 0 ? 3 : 1) : fancy ? (x % 4 == 0 ? 4 : x % 2 == 0 ? 3 : 1) : x % 3 == 0 ? 2 : 1;
            int y0 = (int)(Mid(x) - Half(x));
            for (int k = 0; k <= h; k++) p.Dot(x - k / 2, y0 - k, p.Fin, 0.2f - k * 0.15f, false);
        }
        p.FinShape(new[] { (6f, Mid(4)), (1, Mid(2) - 6), (3, Mid(2)), (1, Mid(2) + 6) }, new(7, Mid(5)));
        for (int x = 2; x < 40; x++)
        {
            float m = Mid(x + 0.5f), h = Half(x + 0.5f);
            for (int y = 1; y < H - 1; y++) { float u = (y + 0.5f - m) / h; if (MathF.Abs(u) <= 1) p.Dot(x, y, u > 0.3f ? p.Belly : p.Body, -u * 0.95f, true); }
        }
        // legs with little claws
        if (dragon) foreach (int lx in new[] { 10, 27 }) { float m = Mid(lx) + Half(lx); p.C.Line(lx, (int)m - 1, lx - 2, (int)m + 3, Pen.Tone(p.Body, -0.3f), 2); for (int k = -1; k <= 2; k++) p.C.Set(lx - 2 + k, (int)m + 5, Pal.Hex("fff4d8")); }
        float hy = Mid(40), hx = 39;
        p.Fill((x, y) => { float dx = (x - hx) / 6.6f, dy = (y - hy) / (dragon ? 5.2f : 4.4f) * (x > hx ? 1 + (x - hx) * 0.05f : 1); float q = dx * dx + dy * dy; return q > 1 ? -1 : 1 - q; }, (x, y) => y > hy + 1.6f ? p.Belly : p.Body, hy, 4.6f);
        return () =>
        {
            int ex = 40, ey = (int)hy - 2;
            if (dragon)
            {
                // a long snout, a mane, antlers and whiskers
                for (int x = 42; x < 47; x++) for (int y = -1; y <= 2; y++) p.Dot(x, (int)hy + y, y > 0 ? p.Belly : p.Body, 0.4f - y * 0.25f, false);
                p.C.Set(46, (int)hy - 2, Pen.Tone(p.Body, 0.5f)); p.C.Set(45, (int)hy - 1, Pal.Hex("3a2438"));
                for (int i = 0; i < 10; i++) for (int k = 0; k < (i % 3 == 0 ? 5 : 3); k++) p.Dot(35 - k, (int)hy - 5 + i, p.Fin, 0.4f - k * 0.2f, false);
                var bone = Pal.Hex("fff0c8");
                foreach (int o in new[] { 0, 4 }) { p.C.Line(37 + o, (int)hy - 5, 34 + o, (int)hy - 10, bone); p.C.Set(36 + o, (int)hy - 8, bone); p.C.Set(37 + o, (int)hy - 9, bone); p.C.Set(34 + o, (int)hy - 11, bone); }
                for (int i = 0; i < 8; i++) p.C.Set(44 - i / 3 + (i > 5 ? 1 : 0), (int)hy + 3 + i, Pal.Mix(p.Fin, Color.White, 0.3f));
            }
            for (int i = 0; i < 5; i++) p.C.Set((dragon ? 46 : 44) - i, (int)hy + 1 + (i > 2 ? 1 : 0), Pal.Hex("3a2438"));
            if (mean) { p.C.Set(43, (int)hy + 2, Color.White); p.C.Set(41, (int)hy + 3, Color.White); }
            p.Eye(ex, ey, mean ? 2 : 1, mean);
        };
    }

    static Action Ray(Pen p, bool mean)
    {
        float cx = 27, cy = 16;
        for (int x = 1; x < 14; x++) { int y = (int)(cy + MathF.Sin(x * 0.4f) * 1.2f); p.Dot(x, y, p.Fin, -0.2f, false); if (x > 7) p.Dot(x, y + 1, p.Fin, -0.5f, false); }
        // wings sweep back
        float In(float x, float y)
        {
            float v = MathF.Abs(y - cy) / 14.2f; if (v > 1) return -1;
            float front = cx + 15 - 17 * MathF.Pow(v, 1.5f), back = cx - 14 + 8 * MathF.Pow(v, 0.8f) + (v > 0.6f ? (v - 0.6f) * 4 : 0);
            return x > front || x < back ? -1 : Math.Min(1, Math.Min(front - x, x - back) / 5);
        }
        for (int y = 1; y < H - 1; y++)
            for (int x = 1; x < W - 1; x++)
            {
                float d = In(x + 0.5f, y + 0.5f); if (d < 0) continue;
                float spine = MathF.Abs(y + 0.5f - cy), v = 0.45f - spine / 14f * 0.9f + (y < cy ? 0.25f : -0.2f) - (d < 0.12f ? 0.3f : 0);
                p.Dot(x, y, spine < 1.6f && x > 14 ? p.Belly : p.Body, v, true);
            }
        return () =>
        {
            for (int s = -1; s <= 1; s += 2) { for (int k = 0; k < 3; k++) p.C.Line(34 - k * 4, (int)(cy + s * 4), 33 - k * 4, (int)(cy + s * 6), Pen.Tone(p.Body, -0.8f)); p.C.Set(42, (int)(cy + s * 3), Pen.Tone(p.Fin, 0)); p.C.Set(43, (int)(cy + s * 3), Pen.Tone(p.Fin, 0)); }
            p.Eye(36, (int)cy - 4, 1); p.Eye(36, (int)cy + 4, 1);
        };
    }

    static Action Jelly(Pen p)
    {
        for (int i = 0; i < 7; i++)
            for (int y = 16; y < 30 - i % 3 * 2; y++)
            {
                int x = 14 + i * 3 + (int)MathF.Round(MathF.Sin(y * 0.55f + i * 1.4f) * 1.5f);
                p.Dot(x, y, i % 2 == 0 ? p.Fin : p.Belly, 0.3f - (y - 16) * 0.06f, false);
                if (i % 3 == 1) p.Dot(x + 1, y, p.Belly, 0, false);
            }
        p.Fill((x, y) => { float dx = (x - 24) / 13, dy = (y - 16) / 12.5f; return y > 17.5f + MathF.Sin(x * 1.1f) || dx * dx + dy * dy > 1 ? -1 : 1 - dx * dx - dy * dy; }, (x, y) => y > 14 ? p.Belly : p.Body, 11, 8);
        return () =>
        {
            for (int i = 0; i < 5; i++) p.C.Set(16 + i, 8 - i / 2, Color.White);
            p.C.Set(15, 10, Color.White); p.C.Set(15, 11, Color.White);
            p.Eye(21, 14, 1); p.Eye(29, 14, 1); p.C.Set(25, 15, Pal.Hex("3a2438")); p.C.Set(24, 15, Pal.Hex("3a2438"));
            for (int i = 0; i < p.C.P.Length; i++) if (p.C.P[i].A > 0) p.C.P[i] = Pal.A(p.C.P[i], 226);
        };
    }

    static Action Squid(Pen p, bool mean)
    {
        // the mantle leads, the arms trail behind
        for (int i = 0; i < 6; i++)
            for (int x = 2 + i % 2 * 3; x < 21; x++)
            {
                float y = 10.5f + i * 2.4f + MathF.Sin(x * 0.42f + i * 1.3f) * (2.3f - x * 0.08f);
                p.Dot(x, (int)y, i % 2 == 0 ? p.Body : p.Belly, 0.25f - i * 0.12f, false); p.Dot(x, (int)y + 1, i % 2 == 0 ? p.Body : p.Belly, -0.3f - i * 0.08f, false);
                if (x % 4 == 0) p.Dot(x, (int)y + 1, p.Belly, 0.7f, false);
            }
        p.FinShape(new[] { (36f, 16f), (39, 5), (45, 10), (46, 16), (45, 22), (39, 27) }, new(34, 16));
        p.Fill((x, y) => { float dx = (x - 30) / (x > 30 ? 14.5f : 12), dy = (y - 16) / 7.4f; float q = dx * dx + dy * dy; return q > 1 ? -1 : 1 - q; }, (x, y) => y > 19.5f ? p.Belly : p.Body, 16, 7.4f);
        return () =>
        {
            p.Eye(22, 15, 2, mean);
            if (p.F.Id == "the_drowned_captain")
            {
                // he still wears the hat
                p.C.Poly(new[] { (14f, 10f), (17, 6), (22, 2), (27, 1.5f), (30, 6), (33, 9.5f), (24, 8) }, Pal.Hex("2a2230")); p.C.Line(15, 9, 32, 9, Pal.Hex("e0b850")); p.C.Rect(23, 4, 3, 2, Color.White); p.C.Set(24, 6, Color.White);
            }
        };
    }

    static Action Crab(Pen p)
    {
        for (int s = -1; s <= 1; s += 2)
        {
            for (int k = 0; k < 3; k++) { int x = 24 + s * (9 + k * 2); p.C.Line(x, 21 + k / 2, x + s * 5, 23 + k, Pen.Tone(p.Body, -0.4f), 1); p.C.Line(x + s * 5, 23 + k, x + s * 7, 28, Pen.Tone(p.Fin, -0.2f), 1); }
            p.C.Line(24 + s * 11, 17, 24 + s * 16, 13, Pen.Tone(p.Body, -0.2f), 2);
            // claws
            float cx = 24 + s * 17.5f, cy = 8.5f;
            p.Fill((x, y) => { float dx = (x - cx) / 5, dy = (y - cy) / 5.6f, q = dx * dx + dy * dy; return q > 1 || y < cy && MathF.Abs(x - cx - s * 0.6f) < (cy - y) * 0.42f ? -1 : 1 - q; }, (x, y) => y < cy - 1 ? p.Fin : p.Body, cy, 5.4f, false);
        }
        p.Fill((x, y) => { float dx = (x - 24) / 12.5f, dy = (y - 18.5f) / (y < 18.5f ? 7.8f : 6.4f), q = dx * dx + dy * dy; return q > 1 ? -1 : 1 - q; }, (x, y) => y > 21 ? p.Belly : p.Body, 18, 7.5f);
        return () =>
        {
            foreach (int x in new[] { 19, 27 }) { p.C.Rect(x, 8, 2, 4, Pen.Tone(p.Body, 0)); p.C.Rect(x - 1, 5, 4, 4, Pal.Hex("fffaf0")); p.C.Rect(x, 6, 2, 3, Pal.Hex("1c1428")); p.C.Set(x + 1, 6, Color.White); }
            for (int x = 21; x < 28; x++) p.C.Set(x, 20 + (x is > 22 and < 26 ? 1 : 0), Pal.Hex("3a2438"));
        };
    }

    static Action Seahorse(Pen p, bool fancy)
    {
        float Mid(float y) => 23 + MathF.Sin((y - 4) * 0.24f) * 3.2f + (y > 22 ? -(y - 22) * 0.5f : 0);
        float Half(float y) => y < 9 ? 3.4f : y < 19 ? 3.4f + MathF.Sin((y - 9) / 10 * MathF.PI) * 2.3f : Math.Max(1.2f, 3.4f - (y - 19) * 0.22f);
        p.FinShape(new[] { (20f, 11f), (13, 10), (11.5f, 14), (14, 18), (20, 18) }, new(22, 14));
        if (fancy) foreach (var (x, y, s) in new[] { (28, 8, 1), (29, 19, 1), (16, 22, -1), (20, 3, -1), (25, 2, 1) }) for (int k = 0; k < 6; k++) { p.Dot(x + s * k, y - k / 2, p.Fin, 0.2f, false); p.Dot(x + s * k, y - k / 2 + 1, p.Fin, -0.2f, false); if (k is 3 or 4) p.Dot(x + s * k, y - k / 2 + 2, p.Fin, 0.1f, false); }
        for (int y = 3; y < 28; y++)
        {
            float m = Mid(y), h = Half(y);
            for (int x = 1; x < W - 1; x++) { float u = (x + 0.5f - m) / h; if (MathF.Abs(u) <= 1) p.Dot(x, y, u > 0.25f ? p.Belly : p.Body, (y % 3 == 0 ? -0.35f : 0.15f) - MathF.Abs(u) * 0.3f + (u < 0 ? 0.2f : -0.1f), true); }
        }
        foreach (var (x, y) in new[] { (19, 27), (18, 28), (17, 28), (16, 28), (15, 27), (15, 26), (16, 25), (17, 25), (17, 26) }) p.Dot(x, y, p.Body, 0, false);
        // head and snout
        p.Fill((x, y) => { float dx = (x - 25) / 5, dy = (y - 6.5f) / 4.3f, q = dx * dx + dy * dy; return q > 1 ? -1 : 1 - q; }, (x, y) => p.Body, 6, 4.5f, false);
        for (int x = 29; x < 37; x++) { p.Dot(x, 7, p.Body, 0.3f, false); p.Dot(x, 8, p.Belly, -0.2f, false); }
        p.Dot(36, 6, p.Body, 0, false); p.Dot(36, 9, p.Belly, -0.3f, false);
        for (int i = 0; i < 5; i++) { p.Dot(21 + i * 2, 2 - i % 2, p.Fin, 0.3f, false); p.Dot(21 + i * 2, 3 - i % 2, p.Fin, 0, false); }
        return () => p.Eye(26, 6, 1);
    }

    static Action Shark(Pen p)
    {
        var f = p.F; float cy = 17, ry = 6.3f, x0 = 8, x1 = 45;
        float Half(float x) { float t = (x - x0) / (x1 - x0); return t is < 0 or > 1 ? -1 : ry * MathF.Pow(MathF.Sin(MathF.PI * MathF.Pow(t, 0.7f)), 0.8f) * (t < 0.4f ? 0.3f + t * 1.75f : 1); }
        p.FinShape(new[] { (11f, cy - 1), (3, cy - 11), (2, cy - 10), (6, cy), (3, cy + 7), (5, cy + 7), (11, cy + 1.5f) }, new(13, cy), p.Body, -0.1f);
        p.FinShape(new[] { (21f, cy - 5), (22, cy - 14), (25, cy - 13), (31, cy - 5) }, new(27, cy), p.Body, 0.1f);
        p.FinShape(new[] { (25f, cy + 3), (19, cy + 12), (22, cy + 11.5f), (32, cy + 4) }, new(31, cy), p.Body, -0.35f);
        p.Fill((x, y) => { float h = Half(x); return h <= 0 ? -1 : 1 - MathF.Abs(y - cy) / h; }, (x, y) => y > cy + 1.4f ? p.Belly : p.Body, cy, ry);
        return () =>
        {
            for (int g = 0; g < 3; g++) for (int k = 0; k < 4; k++) p.C.Set(32 - g * 2, (int)cy - 2 + k, Pen.Tone(p.Body, -0.8f));
            int nose = (int)x1 - 1;
            if (f.Extras.Contains("hammer")) { for (int y = -6; y <= 5; y++) for (int x = 0; x < 4; x++) p.Dot(nose - 3 + x, (int)cy + y, p.Body, 0.4f - y * 0.1f, false); p.Eye(nose - 2, (int)cy - 5, 1); p.Eye(nose - 2, (int)cy + 5, 1); }
            else p.Eye(37, (int)cy - 2, 1);
            for (int x = 35; x < 43; x++) { p.C.Set(x, (int)cy + 2, Pal.Hex("3a2438")); if (x % 2 == 0) p.C.Set(x, (int)cy + 3, Color.White); }
            if (f.Extras.Contains("saw")) for (int x = nose - 2; x < W - 1; x++) { p.C.Set(x, (int)cy, p.Belly); }
            if (f.Extras.Contains("saw")) for (int x = 38; x < 47; x++) { p.C.Set(x, (int)cy - 1, Pen.Tone(p.Belly, 0.2f)); p.C.Set(x, (int)cy, Pen.Tone(p.Belly, -0.2f)); if (x % 2 == 0) { p.C.Set(x, (int)cy - 2, Color.White); p.C.Set(x, (int)cy + 1, Color.White); } }
            if (f.Extras.Contains("sword")) for (int x = 41; x < 47; x++) { p.C.Set(x, (int)cy - 1, Pen.Tone(p.Belly, 0.3f)); if (x < 45) p.C.Set(x, (int)cy, Pen.Tone(p.Belly, -0.3f)); }
        };
    }

    static Action Whale(Pen p, bool fancy)
    {
        bool tusk = p.F.Extras.Contains("tusk"); float cy = 17, x1 = tusk ? 37 : 45;
        p.FinShape(new[] { (10f, cy - 1), (5, cy - 8), (1, cy - 10), (3, cy - 4), (1, cy + 1), (5, cy + 1), (10, cy + 2) }, new(11, cy), p.Body);
        if (fancy) p.FinShape(new[] { (20f, cy - 8), (17, cy - 14), (25, cy - 13), (31, cy - 8) }, new(27, cy - 2));
        float Half(float x) { float t = (x - 7) / (x1 - 7); return t is < 0 or > 1 ? -1 : 9.6f * MathF.Pow(MathF.Sin(MathF.PI * MathF.Pow(t, 0.95f)), 0.55f) * (t < 0.45f ? 0.2f + t * 1.78f : 1); }
        p.Fill((x, y) => { float h = Half(x); return h <= 0 ? -1 : 1 - MathF.Abs(y - cy) / h; }, (x, y) => y > cy + 2.5f ? p.Belly : p.Body, cy, 9.6f);
        return () =>
        {
            for (int x = 22; x < (int)x1 - 2; x++) for (int y = (int)cy + 4; y < cy + 9; y += 2) if (p.Skin[y * W + x]) p.C.Set(x, y, Pen.Tone(p.Belly, -0.55f));
            p.FinShape(new[] { (25f, cy + 4), (18, cy + 13), (22, cy + 13), (31, cy + 5) }, new(30, cy + 2), p.Body, -0.2f);
            int ex = (int)x1 - 9; p.Eye(ex, (int)cy + 1, 1);
            for (int x = ex + 3; x < x1 - 1; x++) p.C.Set(x, (int)cy + 4 - (x - ex) / 5, Pal.Hex("3a2438"));
            if (tusk) for (int x = (int)x1 - 1; x < W - 1; x++) { int y = (int)(cy - 1 - (x - x1) * 0.5f); p.C.Set(x, y, x % 3 == 0 ? Pal.Hex("c8b890") : Pal.Hex("fff6e0")); p.C.Set(x, y + 1, Pal.Hex("d8c8a0")); }
        };
    }

    static Action Mola(Pen p)
    {
        p.FinShape(new[] { (19f, 8f), (17, 1), (21, 1), (27, 8) }, new(23, 12)); p.FinShape(new[] { (19f, 24f), (17, 31), (21, 31), (27, 24) }, new(23, 20));
        p.FinShape(new[] { (13f, 8f), (9, 11), (8, 16), (9, 21), (13, 24) }, new(20, 16));
        p.Fill((x, y) => { float dx = (x - 26) / (x > 26 ? 15 : 14), dy = (y - 16) / 10.4f, q = dx * dx + dy * dy; return q > 1 ? -1 : 1 - q; }, (x, y) => y > 20 ? p.Belly : p.Body, 16, 10.4f);
        return () => { p.Eye(34, 13, 2); p.C.Rect(39, 17, 2, 2, Pal.Hex("3a2438")); p.FinShape(new[] { (27f, 15f), (21, 14), (21, 19), (27, 18) }, new(29, 16), null, 0.2f); };
    }

    static Action Turtle(Pen p)
    {
        var skin = p.Belly;
        p.FinShape(new[] { (31f, 20f), (29, 30), (25, 30.5f), (26, 21) }, new(30, 17), skin, -0.15f); p.FinShape(new[] { (14f, 20f), (7, 27), (10, 28), (19, 22) }, new(18, 17), skin, -0.15f);
        p.FinShape(new[] { (9f, 18f), (4, 20), (9, 21) }, new(12, 18), skin);
        p.Fill((x, y) => { float dx = (x - 40) / 5.4f, dy = (y - 15) / 4.6f, q = dx * dx + dy * dy; return q > 1 ? -1 : 1 - q; }, (x, y) => skin, 15, 4.6f, false);
        for (int y = 15; y < 21; y++) for (int x = 31; x < 38; x++) p.Dot(x, y, skin, 0.2f - (y - 15) * 0.14f, false);
        p.Fill((x, y) => { float dx = (x - 22) / 14, dy = (y - 20) / (y < 20 ? 14.5f : 3.4f), q = dx * dx + dy * dy; return q > 1 ? -1 : 1 - q; }, (x, y) => p.Body, 14, 10);
        return () =>
        {
            // shell plates
            for (int x = 9; x < 36; x++) if (p.C.Solid(x, 19)) { p.C.Set(x, 19, Pen.Tone(p.Fin, 0.2f)); p.C.Set(x, 20, Pen.Tone(p.Fin, -0.3f)); }
            foreach (var (a, b, c, d) in new[] { (16, 8, 13, 18), (22, 6, 22, 18), (28, 8, 31, 18), (12, 13, 32, 13) }) p.C.Line(a, b, c, d, Pen.Tone(p.Body, -0.8f));
            if (p.F.Id == "old_mossback")
            {
                p.C.Line(20, 7, 20, 3, Pal.Hex("7a5030"), 2); foreach (var (x, y, r, c) in new[] { (20f, 2.5f, 4.2f, "3f7a3a"), (16.5f, 4f, 2.6f, "4f9448"), (24f, 4f, 2.8f, "4f9448"), (19f, 1.8f, 2.2f, "78bc5a") }) p.C.Ellipse(x, y, r, r * 0.7f, Pal.Hex(c));
                for (int i = 0; i < 9; i++) { p.C.Set(11 + i * 2 + i % 2, 11 + i % 3, Pal.Hex("78bc5a")); }
            }
            p.Eye(41, 13, 1); p.C.Set(43, 17, Pal.Hex("3a2438")); p.C.Set(42, 17, Pal.Hex("3a2438")); p.C.Set(41, 18, Pal.Hex("3a2438"));
        };
    }
}

using System.Numerics;
using Raylib_cs;

namespace Driftwood;

/// <summary>Procedural 24x16 fish sprites, plus mutation recolours.</summary>
public static class FishArt
{
    const int W = 24, H = 16;
    static readonly Dictionary<string, Texture2D> tex = new();
    static readonly Dictionary<string, Canvas> canv = new();

    public static Canvas Base(FishDef f)
    {
        if (canv.TryGetValue(f.Id, out var c)) return c;
        c = Draw(f);
        canv[f.Id] = c;
        return c;
    }

    public static Texture2D Get(string fid, string mutation = null)
    {
        string key = fid + "|" + (mutation ?? "");
        if (tex.TryGetValue(key, out var t)) return t;
        var c = Base(FishData.ById[fid]).Copy();
        if (mutation != null) Mutate(c, mutation);
        t = c.ToTexture();
        tex[key] = t;
        return t;
    }

    /// <summary>The 48x32 portrait.</summary>
    public static Texture2D Big(string fid, string mutation = null, bool shape = false)
    {
        string key = fid + "|big|" + (shape ? "sil" : mutation ?? "");
        if (tex.TryGetValue(key, out var t)) return t;
        if (!canv.TryGetValue(fid + "|big", out var c)) canv[fid + "|big"] = c = BigFish.Draw(FishData.ById[fid]);
        c = c.Copy();
        if (shape) c.Recolor(p => new Color(40, 34, 52, (int)p.A));
        else if (mutation != null) Mutate(c, mutation);
        return tex[key] = c.ToTexture();
    }

    /// <summary>Draws a fish into a box, using the detailed portrait whenever there's room for it.</summary>
    public static void Draw(string fid, string mut, Rectangle to, bool shape = false, bool flip = false, Color? tint = null, Vector2 origin = default, float angle = 0)
    {
        bool big = to.Width >= 36;
        var t = big ? Big(fid, mut, shape) : shape ? Silhouette(fid) : Get(fid, mut);
        Raylib.DrawTexturePro(t, new Rectangle(0, 0, flip ? -t.Width : t.Width, t.Height), to, origin, angle, tint ?? Color.White);
    }

    public static Texture2D Silhouette(string fid)
    {
        string key = fid + "|sil";
        if (tex.TryGetValue(key, out var t)) return t;
        var c = Base(FishData.ById[fid]).Copy();
        c.Recolor(p => new Color(40, 34, 52, (int)p.A));
        t = c.ToTexture();
        tex[key] = t;
        return t;
    }

    public static void Mutate(Canvas c, string mut)
    {
        var rng = new Random(7);
        for (int y = 0; y < c.H; y++)
            for (int x = 0; x < c.W; x++)
            {
                var p = c.Get(x, y);
                if (p.A == 0) continue;
                float lum = Pal.Lum(p);
                if (lum < 0.2f) continue;
                Color n = p;
                switch (mut)
                {
                    case "Albino": n = Pal.Mix(Pal.Hex("fff6f0"), p, 0.22f); break;
                    case "Golden": n = Pal.Mix(Pal.Hex("965a0a"), Pal.Hex("ffe46e"), Math.Min(1f, lum * 1.35f)); break;
                    case "Rainbow": n = Pal.HSV(x / 18f, 0.55f, 0.55f + 0.45f * lum); break;
                    case "Frosty": n = Pal.Mix(p, Pal.Hex("beebff"), 0.55f); if (rng.NextDouble() < 0.08) n = Color.White; break;
                    case "Scorched": n = Pal.Mix(p, Pal.Hex("461e18"), 0.45f); if (rng.NextDouble() < 0.1) n = Pal.Hex("ff8232"); break;
                    case "Abyssal": n = Pal.Mix(p, Pal.Hex("2a1a5a"), 0.5f); if (rng.NextDouble() < 0.07) n = Pal.Hex("a0f0ff"); break;
                    case "Starry": n = Pal.Mix(p, Pal.Hex("3a3a8a"), 0.45f); if (rng.NextDouble() < 0.1) n = Pal.Hex("fff4b0"); break;
                    case "Blossom": n = Pal.Mix(p, Pal.Hex("ffb8d8"), 0.5f); if (rng.NextDouble() < 0.1) n = Pal.Hex("fff0f6"); break;
                    case "Ghostly": n = Pal.A(Pal.Mix(p, Pal.Hex("a0f0d8"), 0.6f), 200); if (rng.NextDouble() < 0.06) n = Color.White; break;
                    case "Ancient": n = Pal.Mix(Pal.Hex(lum > 0.6f ? "f0dca0" : "a08a60"), p, 0.35f); if (rng.NextDouble() < 0.1) n = Pal.Hex("5aa890"); break;
                    case "Celestial": n = Pal.Mix(Pal.Hex("fff4d0"), Pal.HSV(0.55f + y / 40f, 0.35f, 1f), 0.5f - lum * 0.3f); if (rng.NextDouble() < 0.12) n = Color.White; break;
                }
                c.Set(x, y, new Color(n.R, n.G, n.B, mut == "Ghostly" ? Math.Min(n.A, p.A) : p.A));
            }
    }

    static Canvas Draw(FishDef f)
    {
        var body = Pal.Hex(f.Colors[0]);
        var belly = Pal.Hex(f.Colors[1]);
        var fin = Pal.Hex(f.Colors[2]);
        var rng = new Random(Art.StableHash(f.Id));
        var px = new Dictionary<(int, int), Color>();
        var bodyPx = new HashSet<(int, int)>();
        int alphaBody = 255;
        (int x, int y)? eye = null;
        float cx = 12, cy = 8;

        void Put(int x, int y, Color col)
        {
            if (x >= 1 && x < W - 1 && y >= 1 && y < H - 1) px[(x, y)] = col;
        }
        void Body(int x, int y, Color col)
        {
            Put(x, y, col);
            bodyPx.Add((x, y));
        }

        switch (f.Shape)
        {
            case "fish":
            case "slim":
            case "round":
            {
                cx = 13; cy = 8;
                float rx = f.Shape == "round" ? 5.6f : 7f, ry = f.Shape == "fish" ? 3.6f : f.Shape == "slim" ? 2.4f : 4.7f;
                int left = (int)(cx - rx);
                int tl = f.Shape == "round" ? 3 : 4;
                for (int i = 0; i <= tl; i++)
                {
                    int x = left - i + 1;
                    float spread = 0.5f + i * (f.Shape == "slim" ? 0.6f : 0.85f);
                    for (int y = (int)MathF.Round(cy - spread); y <= (int)MathF.Round(cy + spread); y++) Put(x, y, fin);
                }
                int hgt = f.Shape == "slim" ? 1 : 2;
                if (f.Extras.Contains("fins")) hgt += 2;
                for (int i = -3; i <= 1; i++)
                {
                    int top = (int)(cy - ry) - hgt + (i == -3 || i == 1 ? 1 : 0);
                    for (int y = top; y <= (int)(cy - ry); y++) Put((int)cx + i, y, fin);
                }
                for (int y = 0; y < H; y++)
                    for (int x = 0; x < W; x++)
                    {
                        float dx = (x + 0.5f - cx) / rx, dy = (y + 0.5f - cy) / ry;
                        if (dx * dx + dy * dy <= 1f) Body(x, y, (y + 0.5f - cy) > ry * 0.25f ? belly : body);
                    }
                Put((int)cx - 1, (int)cy + 1, fin);
                Put((int)cx - 2, (int)cy + 1, fin);
                if (f.Extras.Contains("fins")) { Put((int)cx - 2, (int)cy + 2, fin); Put((int)cx - 3, (int)cy + 3, fin); }
                eye = ((int)(cx + rx * 0.55f), (int)(cy - ry * 0.3f));
                if (f.Extras.Contains("spines"))
                    for (int a = 0; a < 360; a += 30)
                        Put((int)(cx + MathF.Cos(a * MathF.PI / 180) * (rx + 1.2f)), (int)(cy + MathF.Sin(a * MathF.PI / 180) * (ry + 1.2f)), fin);
                if (f.Extras.Contains("whiskers"))
                {
                    int mx = (int)(cx + rx), my = (int)cy + 1;
                    for (int i = 0; i < 3; i++) { Put(mx + i, my + i / 2, Pal.Outline); Put(mx + i - 1, my + 1 + i / 2, Pal.Outline); }
                }
                if (f.Extras.Contains("sword"))
                    for (int x = (int)(cx + rx); x < W - 1; x++) Put(x, (int)cy - 1, belly);
                if (f.Extras.Contains("gills"))
                {
                    int gx = (int)(cx + rx * 0.35f), gy = (int)(cy - ry);
                    foreach (var (dx, dy) in new[] { (0, -1), (-1, -2), (1, -2), (0, 1 + (int)(ry * 2)), (-1, 2 + (int)(ry * 2)), (1, 2 + (int)(ry * 2)) })
                        Put(gx + dx, gy + dy, fin);
                }
                if (f.Extras.Contains("ears"))
                {
                    int ex0 = (int)(cx + rx * 0.3f), ey0 = (int)(cy - ry);
                    Put(ex0, ey0 - 1, body); Put(ex0, ey0 - 2, body); Put(ex0 + 2, ey0 - 1, body); Put(ex0 + 2, ey0 - 2, body);
                    Put(ex0, ey0 - 3, fin); Put(ex0 + 2, ey0 - 3, fin);
                }
                if (f.Extras.Contains("nose"))
                {
                    int nx0 = (int)(cx + rx);
                    Put(nx0, (int)cy, belly); Put(nx0 + 1, (int)cy, belly); Put(nx0, (int)cy + 1, belly); Put(nx0 + 1, (int)cy + 1, fin);
                }
                if (f.Extras.Contains("lure"))
                {
                    int top = (int)(cy - ry);
                    Put((int)cx + 2, top - 1, Pal.Outline); Put((int)cx + 3, top - 2, Pal.Outline); Put((int)cx + 4, top - 2, Pal.Outline);
                    Put((int)cx + 5, top - 1, fin); Put((int)cx + 6, top - 1, fin); Put((int)cx + 5, top, fin);
                }
                break;
            }
            case "long" or "dragon":
                for (int x = 2; x < 22; x++)
                {
                    float t = (x - 2) / 19f;
                    float yc = 8 + MathF.Sin(x * 0.55f) * 1.6f * (1 - t);
                    float th = 0.7f + 1.5f * Math.Min(1f, t * 2.2f);
                    for (int y = 0; y < H; y++)
                    {
                        float d = y + 0.5f - yc;
                        if (MathF.Abs(d) <= th) Body(x, y, d > th * 0.3f ? belly : body);
                    }
                    if (x % 2 == 0 && x > 4 && x < 18) Put(x, (int)(yc - th) - 1, fin);
                    if (f.Extras.Contains("fins") && x % 2 == 1 && x > 3 && x < 20) Put(x, (int)(yc - th) - 2, fin);
                }
                eye = (19, 7);
                break;
            case "flat":
            {
                float rx = 8.5f, ry = 6f;
                for (int x = 1; x <= 5; x++) Put(x, (int)cy, fin);
                for (int y = 0; y < H; y++)
                    for (int x = 0; x < W; x++)
                    {
                        float dx = MathF.Abs(x + 0.5f - cx - 1) / rx, dy = MathF.Abs(y + 0.5f - cy) / ry;
                        if (dx + dy <= 1f) Body(x, y, MathF.Abs(y + 0.5f - cy) < 1.2f && x > cx ? belly : body);
                    }
                Put((int)cx + 4, (int)cy - 2, Pal.Hex("141020"));
                Put((int)cx + 4, (int)cy + 2, Pal.Hex("141020"));
                break;
            }
            case "jelly":
                alphaBody = 215;
                for (int y = 0; y < H; y++)
                    for (int x = 0; x < W; x++)
                    {
                        float dx = (x + 0.5f - 12) / 6.5f, dy = (y + 0.5f - 8) / 5.5f;
                        if (dx * dx + dy * dy <= 1f && y <= 8) Body(x, y, y >= 7 ? belly : body);
                    }
                foreach (int tx in new[] { 7, 10, 12, 14, 17 })
                    for (int y = 9; y < 15; y++) Put(tx + (int)MathF.Round(MathF.Sin(y * 0.9f + tx) * 0.8f), y, fin);
                Put(9, 5, Color.White);
                break;
            case "squid":
                for (int y = 0; y < H; y++)
                    for (int x = 0; x < W; x++)
                    {
                        float dx = (x + 0.5f - 15) / 6f, dy = (y + 0.5f - 7.5f) / 3.2f;
                        if (dx * dx + dy * dy <= 1f) Body(x, y, y >= 9 ? belly : body);
                    }
                foreach (var (x, y) in new[] { (21, 5), (22, 4), (21, 9), (22, 10), (21, 6), (21, 8) }) Put(x, y, fin);
                for (int i = 0; i < 4; i++)
                    for (int x = 2; x < 10; x++) Put(x, 6 + i + (int)MathF.Round(MathF.Sin(x * 0.8f + i) * 0.7f), i % 2 == 1 ? fin : body);
                eye = (11, 7);
                break;
            case "crab":
                for (int y = 0; y < H; y++)
                    for (int x = 0; x < W; x++)
                    {
                        float dx = (x + 0.5f - 12) / 6.5f, dy = (y + 0.5f - 9) / 3.6f;
                        if (dx * dx + dy * dy <= 1f) Body(x, y, y >= 10 ? belly : body);
                    }
                foreach (var (x, y) in new[] { (9, 4), (9, 5), (15, 4), (15, 5) }) Put(x, y, fin);
                Put(9, 3, Pal.Hex("141020")); Put(15, 3, Pal.Hex("141020"));
                foreach (float ccx in new[] { 3.5f, 20.5f })
                {
                    for (int y = 0; y < H; y++)
                        for (int x = 0; x < W; x++)
                            if ((x + 0.5f - ccx) * (x + 0.5f - ccx) + (y + 0.5f - 5.5f) * (y + 0.5f - 5.5f) <= 5f) Put(x, y, body);
                    px.Remove(((int)ccx, 3));
                }
                foreach (int lx in new[] { 6, 8, 16, 18 }) { Put(lx, 12, fin); Put(lx + (lx < 12 ? -1 : 1), 13, fin); }
                break;
            case "seahorse":
                for (int y = 3; y < 14; y++)
                {
                    float xc = 12 + MathF.Sin(y * 0.45f) * 1.5f;
                    float th = y < 6 ? 1.6f : y < 10 ? 2.4f : 1.4f;
                    for (int x = 0; x < W; x++)
                        if (MathF.Abs(x + 0.5f - xc) <= th) Body(x, y, x + 0.5f > xc + 0.6f ? belly : body);
                }
                for (int x = 13; x < 17; x++) Body(x, 4, body);
                Put(17, 4, fin);
                Put(11, 14, fin); Put(10, 13, fin); Put(9, 13, fin); Put(9, 12, fin);
                for (int y = 6; y < 11; y++) Put(9, y, fin);
                Put(12, 2, fin); Put(11, 2, fin);
                if (f.Extras.Contains("fins"))
                    foreach (var (x, y) in new[] { (8, 5), (7, 4), (8, 8), (6, 8), (15, 8), (16, 7), (15, 11), (16, 12), (9, 11), (8, 12), (13, 1), (14, 0) }) Put(x, y, fin);
                eye = (14, 3);
                break;
            case "shark":
            {
                cx = 13; cy = 8;
                float rx = 9f, ry = 3.2f;
                for (int y = 0; y < H; y++)
                    for (int x = 0; x < W; x++)
                    {
                        float dx = (x + 0.5f - cx) / rx, dy = (y + 0.5f - cy) / (ry * (dx > 0 ? 1 - dx * 0.45f : 1));
                        if (dx * dx + dy * dy <= 1f) Body(x, y, (y + 0.5f - cy) > 0.4f ? belly : body);
                    }
                // tall dorsal fin
                for (int i = 0; i < 5; i++) for (int y = (int)(cy - ry) - 4 + i; y <= (int)(cy - ry); y++) Put((int)cx - 2 + i, y, i < 3 ? body : Pal.Shade(body, 0.85f));
                // crescent tail
                for (int i = 0; i < 4; i++) { Put(3 - i / 2, (int)cy - 1 - i, body); Put(3 - i / 2, (int)cy + 1 + i / 2, body); }
                Put(4, (int)cy, body); Put(3, (int)cy, body);
                // pectoral fin + gills
                Put((int)cx + 1, (int)cy + 3, Pal.Shade(body, 0.85f)); Put((int)cx, (int)cy + 4, Pal.Shade(body, 0.85f));
                for (int g = 0; g < 3; g++) Put((int)cx + 4 - g, (int)cy, Pal.Shade(body, 0.7f));
                eye = ((int)(cx + rx * 0.62f), (int)cy - 1);
                if (f.Extras.Contains("hammer"))
                {
                    int hx = (int)(cx + rx) - 1;
                    for (int y = (int)cy - 3; y <= (int)cy + 2; y++) { Body(hx, y, body); Body(hx + 1, y, body); }
                    eye = (hx + 1, (int)cy - 3);
                }
                if (f.Extras.Contains("saw"))
                    for (int x = (int)(cx + rx); x < W - 1; x++) { Put(x, (int)cy, belly); if (x % 2 == 0) { Put(x, (int)cy - 1, Color.White); Put(x, (int)cy + 1, Color.White); } }
                if (f.Extras.Contains("sword"))
                    for (int x = (int)(cx + rx); x < W - 1; x++) Put(x, (int)cy - 1, belly);
                break;
            }
            case "whale":
            {
                cx = 13; cy = 8;
                float rx = 9.5f, ry = 4.6f;
                for (int y = 0; y < H; y++)
                    for (int x = 0; x < W; x++)
                    {
                        float dx = (x + 0.5f - cx) / rx, dy = (y + 0.5f - cy) / ry;
                        if (dx * dx + dy * dy <= 1f && x > 3) Body(x, y, (y + 0.5f - cy) > ry * 0.35f ? belly : body);
                    }
                // flukes
                foreach (var (x, y) in new[] { (3, 6), (2, 5), (1, 4), (3, 9), (2, 10), (1, 11), (2, 6), (2, 9), (3, 7), (3, 8) }) Put(x, y, body);
                Put((int)cx, (int)(cy + ry) - 1, Pal.Shade(body, 0.8f)); Put((int)cx - 1, (int)(cy + ry), Pal.Shade(body, 0.8f));
                eye = ((int)(cx + rx * 0.6f), (int)cy + 1);
                if (f.Extras.Contains("tusk")) for (int x = (int)(cx + rx); x < W - 1; x++) Put(x, (int)cy - 1 - (x - (int)(cx + rx)) / 3, (x % 2 == 0) ? Pal.Hex("fff8e8") : Pal.Hex("d8d0c0"));
                break;
            }
            case "turtle":
                cx = 11; cy = 9;
                for (int y = 0; y < H; y++)
                    for (int x = 0; x < W; x++)
                    {
                        float dx = (x + 0.5f - 11) / 7f, dy = (y + 0.5f - 10) / (y < 10 ? 6.5f : 2f);
                        if (dx * dx + dy * dy <= 1f) Body(x, y, body);
                    }
                foreach (var (x, y) in new[] { (18, 7), (19, 7), (20, 7), (18, 8), (19, 8), (20, 8), (21, 8), (18, 9), (19, 9), (20, 9), (17, 10), (18, 10), (14, 12), (14, 13), (13, 13), (5, 12), (4, 13), (5, 13), (3, 10), (2, 10) }) Put(x, y, belly);
                for (int x = 5; x < 18; x++) Put(x, 10, fin);
                eye = (20, 7);
                break;
            case "mola":
            {
                cx = 12; cy = 8;
                for (int y = 0; y < H; y++)
                    for (int x = 0; x < W; x++)
                    {
                        float dx = (x + 0.5f - cx) / 6.5f, dy = (y + 0.5f - cy) / 5.2f;
                        if (dx * dx + dy * dy <= 1f) Body(x, y, y > cy + 2 ? belly : body);
                    }
                for (int i = 0; i < 4; i++) { Put(10 + i / 2, 2 - i / 2 + 1, fin); Put(10 + i / 2, 13 + i / 2, fin); }
                for (int y = 4; y < 13; y++) Put(5, y, fin);
                eye = (16, 6);
                break;
            }
            case "boot":
                for (int y = 2; y < 12; y++) for (int x = 10; x < 16; x++) Put(x, y, body);
                for (int y = 9; y < 13; y++) for (int x = 4; x < 16; x++) Put(x, y, body);
                for (int x = 4; x < 16; x++) Put(x, 13, fin);
                foreach (int y in new[] { 4, 6, 8 }) { Put(12, y, belly); Put(13, y, belly); }
                break;
            case "can":
                for (int y = 3; y < 14; y++) for (int x = 7; x < 17; x++) Put(x, y, y >= 6 && y <= 10 ? fin : body);
                for (int x = 7; x < 17; x++) Put(x, 3, belly);
                Put(9, 4, Color.White);
                break;
            case "weed":
            {
                int[] bxs = { 7, 9, 11, 13, 15 };
                for (int i = 0; i < bxs.Length; i++)
                    for (int y = 2 + (i % 2) * 2; y < 15; y++) Put(bxs[i] + (int)MathF.Round(MathF.Sin(y * 0.6f + i) * 1.2f), y, i % 2 == 1 ? body : belly);
                for (int i = 0; i < 4; i++) Put(8 + i * 2, 6 + i, fin);
                break;
            }
            case "bottle":
                alphaBody = 210;
                for (int y = 6; y < 12; y++) for (int x = 4; x < 17; x++) Body(x, y, body);
                for (int y = 7; y < 11; y++) { for (int x = 17; x < 20; x++) Put(x, y, body); Put(20, y, Pal.Hex("9a6a3a")); }
                for (int y = 7; y < 11; y++) for (int x = 7; x < 14; x++) Put(x, y, fin);
                Put(6, 7, Color.White);
                break;
            case "ring":
                for (int y = 0; y < H; y++)
                    for (int x = 0; x < W; x++)
                    {
                        float d = MathF.Sqrt((x + 0.5f - 12) * (x + 0.5f - 12) + (y + 0.5f - 10) * (y + 0.5f - 10));
                        if (d <= 4.5f && d >= 2.6f) Put(x, y, y < 9 ? belly : body);
                    }
                for (int y = 3; y < 7; y++) for (int x = 10; x < 15; x++) if (Math.Abs(x - 12) + Math.Abs(y - 4.5) <= 2.5) Put(x, y, fin);
                Put(11, 4, Color.White);
                break;
            case "chest":
                for (int y = 7; y < 14; y++) for (int x = 4; x < 20; x++) Put(x, y, body);
                for (int y = 3; y < 7; y++) for (int x = 4; x < 20; x++) Put(x, y, Pal.Shade(body, 1.2f));
                for (int y = 3; y < 14; y++) { Put(4, y, belly); Put(19, y, belly); }
                for (int x = 4; x < 20; x++) Put(x, 7, belly);
                for (int y = 7; y < 10; y++) { Put(11, y, belly); Put(12, y, belly); }
                Put(12, 8, Pal.Outline);
                break;
            case "duck":
                for (int y = 0; y < H; y++)
                    for (int x = 0; x < W; x++)
                    {
                        float dx = (x + 0.5f - 11) / 7f, dy = (y + 0.5f - 10.5f) / 3.8f;
                        if (dx * dx + dy * dy <= 1f) Body(x, y, y > 11 ? belly : body);
                        float hx = (x + 0.5f - 15) / 3.4f, hy = (y + 0.5f - 5.5f) / 3.2f;
                        if (hx * hx + hy * hy <= 1f) Body(x, y, body);
                    }
                for (int x = 18; x < 21; x++) { Put(x, 6, fin); Put(x, 7, fin); }
                Put(4, 8, body); Put(3, 7, body);
                eye = (16, 4);
                break;
        }

        switch (f.Pattern)
        {
            case "stripes":
            {
                var sc = Pal.Mix(body, fin, 0.65f);
                foreach (var p in bodyPx) if (p.Item1 % 3 == 0 && px.TryGetValue(p, out var col) && col.Equals(body)) px[p] = sc;
                break;
            }
            case "bands":
                foreach (var p in bodyPx)
                    if ((p.Item1 >= cx - 3 && p.Item1 <= cx - 2) || (p.Item1 >= cx + 2 && p.Item1 <= cx + 3)) px[p] = belly;
                break;
            case "spots":
            {
                var cand = bodyPx.Where(p => px.TryGetValue(p, out var col) && (col.Equals(body) || col.Equals(belly))).OrderBy(p => p.Item1 * 100 + p.Item2).ToList();
                Shuffle(cand, rng);
                foreach (var p in cand.Take(Math.Max(3, cand.Count / 9))) px[p] = fin;
                break;
            }
            case "glow":
            {
                var cand = bodyPx.OrderBy(p => p.Item1 * 100 + p.Item2).ToList();
                Shuffle(cand, rng);
                foreach (var p in cand.Take(5)) px[p] = Pal.Shade(fin, 1.2f);
                break;
            }
        }

        foreach (var p in bodyPx.ToList())
            if (!bodyPx.Contains((p.Item1, p.Item2 - 1)) && px.TryGetValue(p, out var col) && col.Equals(body))
                px[p] = Pal.Shade(body, 1.18f);

        var c = new Canvas(W, H);
        foreach (var kv in px)
        {
            var col = kv.Value;
            int a = bodyPx.Contains(kv.Key) ? alphaBody : 255;
            c.Set(kv.Key.Item1, kv.Key.Item2, new Color(col.R, col.G, col.B, (byte)a));
        }
        c = c.Outlined(Pal.Mix(Pal.Outline, Pal.Shade(body, 0.4f), 0.3f));
        if (eye.HasValue)
        {
            var (ex, ey) = eye.Value;
            if (f.Extras.Contains("eyes"))
            {
                c.Set(ex, ey - 1, Pal.Hex("60ff90")); c.Set(ex - 1, ey - 1, Pal.Hex("60ff90"));
            }
            c.Set(ex, ey, Pal.Hex("141020"));
            c.Set(ex - 1, ey, Color.White);
        }
        return c;
    }

    static void Shuffle<T>(List<T> l, Random r)
    {
        for (int i = l.Count - 1; i > 0; i--)
        {
            int j = r.Next(i + 1);
            (l[i], l[j]) = (l[j], l[i]);
        }
    }
}

using Raylib_cs;

namespace Driftwood;

/// <summary>A CPU pixel buffer used to paint all procedural pixel art.</summary>
public sealed class Canvas
{
    public readonly int W, H;
    public readonly Color[] P;
    public int OX, OY;      // where its top-left corner lies, for canvases that are one piece of something bigger

    public Canvas(int w, int h)
    {
        W = w; H = h; P = new Color[w * h];
    }

    public bool In(int x, int y) { x -= OX; y -= OY; return x >= 0 && y >= 0 && x < W && y < H; }
    public int At(int x, int y) => (y - OY) * W + x - OX;
    public Color Get(int x, int y) => In(x, y) ? P[At(x, y)] : Pal.Clear;
    public bool Solid(int x, int y) => In(x, y) && P[At(x, y)].A > 40;

    public void Set(int x, int y, Color c)
    {
        if (In(x, y)) P[At(x, y)] = c;
    }

    /// <summary>Alpha-blends c over the existing pixel.</summary>
    public void Blend(int x, int y, Color c)
    {
        if (!In(x, y)) return;
        int at = At(x, y);
        if (c.A >= 255) { P[at] = c; return; }
        var d = P[at];
        float a = c.A / 255f;
        float oa = a + d.A / 255f * (1 - a);
        if (oa <= 0) return;
        P[at] = new Color(
            (int)((c.R * a + d.R * d.A / 255f * (1 - a)) / oa),
            (int)((c.G * a + d.G * d.A / 255f * (1 - a)) / oa),
            (int)((c.B * a + d.B * d.A / 255f * (1 - a)) / oa),
            (int)(oa * 255));
    }

    public void Fill(Color c) => Array.Fill(P, c);

    public void Rect(int x, int y, int w, int h, Color c)
    {
        for (int j = y; j < y + h; j++)
            for (int i = x; i < x + w; i++) Set(i, j, c);
    }

    public void RectLine(int x, int y, int w, int h, Color c)
    {
        for (int i = x; i < x + w; i++) { Set(i, y, c); Set(i, y + h - 1, c); }
        for (int j = y; j < y + h; j++) { Set(x, j, c); Set(x + w - 1, j, c); }
    }

    public void Ellipse(float cx, float cy, float rx, float ry, Color c)
    {
        for (int y = (int)(cy - ry - 1); y <= (int)(cy + ry + 1); y++)
            for (int x = (int)(cx - rx - 1); x <= (int)(cx + rx + 1); x++)
            {
                float dx = (x + 0.5f - cx) / rx, dy = (y + 0.5f - cy) / ry;
                if (dx * dx + dy * dy <= 1f) Set(x, y, c);
            }
    }

    public void Circle(float cx, float cy, float r, Color c) => Ellipse(cx, cy, r, r, c);

    public void Line(int x0, int y0, int x1, int y1, Color c, int width = 1)
    {
        int dx = Math.Abs(x1 - x0), sx = x0 < x1 ? 1 : -1;
        int dy = -Math.Abs(y1 - y0), sy = y0 < y1 ? 1 : -1;
        int err = dx + dy;
        while (true)
        {
            if (width <= 1) Set(x0, y0, c);
            else Rect(x0 - width / 2, y0 - width / 2, width, width, c);
            if (x0 == x1 && y0 == y1) break;
            int e2 = 2 * err;
            if (e2 >= dy) { err += dy; x0 += sx; }
            if (e2 <= dx) { err += dx; y0 += sy; }
        }
    }

    /// <summary>Scanline polygon fill.</summary>
    public void Poly((float x, float y)[] pts, Color c)
    {
        float minY = pts.Min(p => p.y), maxY = pts.Max(p => p.y);
        var xs = new List<float>();
        for (int y = (int)Math.Floor(minY); y <= (int)Math.Ceiling(maxY); y++)
        {
            float sy = y + 0.5f;
            xs.Clear();
            for (int i = 0; i < pts.Length; i++)
            {
                var a = pts[i]; var b = pts[(i + 1) % pts.Length];
                if ((a.y <= sy && b.y > sy) || (b.y <= sy && a.y > sy))
                    xs.Add(a.x + (sy - a.y) / (b.y - a.y) * (b.x - a.x));
            }
            xs.Sort();
            for (int k = 0; k + 1 < xs.Count; k += 2)
                for (int x = (int)Math.Ceiling(xs[k] - 0.5f); x <= (int)Math.Floor(xs[k + 1] - 0.5f); x++)
                    Set(x, y, c);
        }
    }

    /// <summary>Adds a 1px outline around every solid pixel.</summary>
    public Canvas Outlined(Color c, bool diagonal = false)
    {
        var o = Copy();
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                if (Solid(x, y)) continue;
                bool edge = Solid(x + 1, y) || Solid(x - 1, y) || Solid(x, y + 1) || Solid(x, y - 1);
                if (!edge && diagonal)
                    edge = Solid(x + 1, y + 1) || Solid(x - 1, y - 1) || Solid(x - 1, y + 1) || Solid(x + 1, y - 1);
                if (edge) o.P[y * W + x] = c;
            }
        return o;
    }

    public Canvas Copy()
    {
        var c = new Canvas(W, H);
        Array.Copy(P, c.P, P.Length);
        return c;
    }

    public Canvas Pad(int n)
    {
        var c = new Canvas(W + n * 2, H + n * 2);
        c.Blit(this, n, n);
        return c;
    }

    public void Blit(Canvas src, int dx, int dy, bool blend = true)
    {
        for (int y = 0; y < src.H; y++)
            for (int x = 0; x < src.W; x++)
            {
                var c = src.P[y * src.W + x];
                if (c.A == 0) continue;
                if (blend) Blend(dx + x, dy + y, c); else Set(dx + x, dy + y, c);
            }
    }

    public Canvas FlipH()
    {
        var c = new Canvas(W, H);
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++) c.P[y * W + (W - 1 - x)] = P[y * W + x];
        return c;
    }

    public Canvas Rot90()
    {
        var c = new Canvas(H, W);
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++) c.P[x * H + (H - 1 - y)] = P[y * W + x];
        return c;
    }

    public Canvas Scaled(int k)
    {
        var c = new Canvas(W * k, H * k);
        for (int y = 0; y < c.H; y++)
            for (int x = 0; x < c.W; x++) c.P[y * c.W + x] = P[(y / k) * W + x / k];
        return c;
    }

    public void Recolor(Func<Color, Color> f)
    {
        for (int i = 0; i < P.Length; i++) if (P[i].A > 0) P[i] = f(P[i]);
    }

    public unsafe Texture2D ToTexture()
    {
        var img = Raylib.GenImageColor(W, H, Pal.Clear);
        var d = (Color*)img.Data;
        for (int i = 0; i < P.Length; i++) d[i] = P[i];
        var t = Raylib.LoadTextureFromImage(img);
        Raylib.UnloadImage(img);
        Raylib.SetTextureFilter(t, TextureFilter.Point);
        return t;
    }

    public unsafe void SavePng(string path)
    {
        var img = Raylib.GenImageColor(W, H, Pal.Clear);
        var d = (Color*)img.Data;
        for (int i = 0; i < P.Length; i++) d[i] = P[i];
        Raylib.ExportImage(img, path);
        Raylib.UnloadImage(img);
    }

    /// <summary>Builds a sprite from rows of palette characters ('.' = transparent).</summary>
    public static Canvas FromRows(string[] rows, Dictionary<char, Color> pal)
    {
        var c = new Canvas(rows[0].Length, rows.Length);
        for (int y = 0; y < rows.Length; y++)
        {
            if (rows[y].Length != c.W) throw new Exception($"sprite row {y} length {rows[y].Length} != {c.W}: {rows[y]}");
            for (int x = 0; x < c.W; x++)
            {
                char ch = rows[y][x];
                if (ch != '.' && ch != ' ' && pal.TryGetValue(ch, out var col)) c.Set(x, y, col);
            }
        }
        return c;
    }
}

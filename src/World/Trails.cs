using System.Numerics;

namespace Driftwood;

/// <summary>Footpaths. They are smooth curves, measured per pixel, so they bend, meet and fade out like real trails.</summary>
public sealed partial class World
{
    readonly List<(Vector2 a, Vector2 b, float r)> trailBits = new();      // in tiles
    readonly Dictionary<int, List<int>> trailGrid = new();
    readonly List<List<Vector2>> trails = new();
    public readonly bool[] Trodden = new bool[W * H];

    void TrailBit(Vector2 a, Vector2 b, float r)
    {
        int k = trailBits.Count; trailBits.Add((a, b, r));
        int m = (int)r + 2;
        for (int y = (int)Math.Min(a.Y, b.Y) - m; y <= (int)Math.Max(a.Y, b.Y) + m; y++)
            for (int x = (int)Math.Min(a.X, b.X) - m; x <= (int)Math.Max(a.X, b.X) + m; x++)
                if (In(x, y)) { if (!trailGrid.TryGetValue(I(x, y), out var l)) trailGrid[I(x, y)] = l = new(); l.Add(k); }
    }

    /// <summary>A path through a few points (tiles from the island's middle), rounded into one flowing line.</summary>
    List<Vector2> Trail(float width, params (float x, float y)[] pts)
    {
        var p = pts.Select(q => new Vector2(ox + q.x, oy + q.y)).ToList();
        var line = new List<Vector2>();
        for (int i = 0; i + 1 < p.Count; i++)
        {
            Vector2 a = p[Math.Max(0, i - 1)], b = p[i], c = p[i + 1], d = p[Math.Min(p.Count - 1, i + 2)];
            int n = Math.Max(2, (int)(Vector2.Distance(b, c) * 1.6f));
            for (int k = 0; k < n; k++) line.Add(Curve(a, b, c, d, k / (float)n));
        }
        line.Add(p[^1]);
        for (int i = 0; i + 1 < line.Count; i++) TrailBit(line[i], line[i + 1], width / 2);
        trails.Add(line);
        return line;
    }

    static Vector2 Curve(Vector2 a, Vector2 b, Vector2 c, Vector2 d, float t) =>
        0.5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t * t * t);

    void Square(float x, float y, float r) => TrailBit(new(ox + x, oy + y), new(ox + x + 0.01f, oy + y), r);

    /// <summary>How far a pixel is from the edge of the nearest path: below 0 is on it.</summary>
    public float TrailDist(float px, float py)
    {
        int tx = (int)(px / TS), ty = (int)(py / TS);
        if (!In(tx, ty) || !trailGrid.TryGetValue(I(tx, ty), out var l)) return 99;
        var p = new Vector2(px / TS, py / TS); float best = 99;
        foreach (int k in l)
        {
            var (a, b, r) = trailBits[k]; var ab = b - a;
            float t = Math.Clamp(Vector2.Dot(p - a, ab) / Math.Max(0.0001f, ab.LengthSquared()), 0, 1);
            best = Math.Min(best, Vector2.Distance(p, a + ab * t) - r);
        }
        return best * TS;
    }

    public bool IsPath(int x, int y) => In(x, y) && Trodden[I(x, y)];

    /// <summary>Once every path is laid: remembers which tiles they cover and keeps them clear.</summary>
    void FinishTrails()
    {
        foreach (int i in trailGrid.Keys)
        {
            int x = i % W, y = i / W;
            if (!IsLand(x, y)) continue;
            float d = TrailDist(x * TS + 8, y * TS + 8);
            if (d < 2) Trodden[i] = true;
            if (d < 5) Reserved.Add(i);
        }
    }

    /// <summary>Lamps on alternating sides of a path.</summary>
    void LampsAlong(List<Vector2> line, float every, float off, Action<float, float> put)
    {
        float run = every * 0.5f; int side = 1;
        for (int i = 1; i < line.Count; i++)
        {
            run += Vector2.Distance(line[i - 1], line[i]);
            if (run < every) continue;
            var dir = line[i] - line[i - 1]; if (dir.LengthSquared() < 0.0001f) continue; dir = Vector2.Normalize(dir);
            for (int tries = 0; tries < 2; tries++, side = -side)
            {
                var q = line[i] + new Vector2(-dir.Y, dir.X) * side * off; int x = (int)q.X, y = (int)q.Y;
                if (!IsLand(x, y) || !Flat(x, y) || !Flat(x, y + 1) || occupied.Contains(I(x, y)) || TrailDist(q.X * TS, q.Y * TS) < 3 || Landing[I(x, y)]) continue;
                put(q.X * TS, q.Y * TS); occupied.Add(I(x, y)); Reserved.Add(I(x, y)); run = 0; side = -side; break;
            }
        }
    }
}

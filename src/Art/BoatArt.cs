using System.Numerics;
using Raylib_cs;

namespace Driftwood;

/// <summary>
/// Boats are small 3D shapes, looked at from a slant and baked to pixel art once for each of 32 headings.
/// Each is kept as a whole picture, plus whatever of it is nearer to us than the sailor, who sits in between.
/// </summary>
public static class BoatArt
{
    public const int Dirs = 32, Size = 96;
    const float Slant = 0.74f, Big = 1.36f;     // Big: how many pixels one unit of a shape is in the world

    sealed class Shape
    {
        public float L = 16, B = 6.6f, Hh = 5, Bow = 1.6f;   // half length, half width, side height, how much the bow rises
        public string Hull = "a8784a", Inner = "c89a62", Rim = "d8ac74", Seat = "7a5230";
        public float SeatU = -2;                              // where the sailor sits, along the boat
    }

    static readonly Dictionary<string, Shape> shapes = new()
    {
        ["rowboat"] = new(),
        ["kayak"] = new() { L = 18, B = 4.4f, Hh = 4, Hull = "e8603a", Inner = "f08a5a", Rim = "ffb07a", Seat = "3a3a4a", SeatU = -1 },
        ["sailboat"] = new() { L = 18, B = 7, Hull = "4f70b8", Inner = "d8b078", Rim = "f0e8d0", Seat = "9a6a3e", SeatU = -9 },
        ["skiff"] = new() { L = 18, B = 7, Hull = "f0f0e8", Inner = "a8c8e0", Rim = "ffffff", Seat = "5a6a80", SeatU = -5 },
        ["icebreaker"] = new() { L = 19, B = 7.6f, Hh = 7, Bow = 2.6f, Hull = "c83a3a", Inner = "b8a890", Rim = "f0f0f4", Seat = "5a5a6a", SeatU = 8 },
        ["swan"] = new() { L = 16, B = 7, Hh = 6, Bow = 1, Hull = "f4f4fa", Inner = "d8cce8", Rim = "ffffff", Seat = "c8a0c8", SeatU = -3 },
        ["gondola"] = new() { L = 20, B = 5.2f, Hh = 5, Bow = 7, Hull = "342c58", Inner = "8a2a4a", Rim = "ffd050", Seat = "c84a6a", SeatU = -5 },
        ["dragonboat"] = new() { L = 21, B = 5.4f, Hh = 5, Bow = 3, Hull = "d83a3a", Inner = "f0c070", Rim = "ffd050", Seat = "8a2a2a", SeatU = -6 },
        ["ghostship"] = new() { L = 19, B = 7, Hh = 7, Bow = 3.4f, Hull = "4a5a64", Inner = "6a8884", Rim = "90c8b8", Seat = "3a4a50", SeatU = -10 },
        ["duckboat"] = new() { L = 15, B = 7.6f, Hh = 6, Bow = 1, Hull = "ffd830", Inner = "fff0a0", Rim = "ffe870", Seat = "e8a830", SeatU = -3 },
    };

    static readonly Dictionary<string, (Texture2D whole, Texture2D front)> baked = new();

    static Shape Of(string id) => shapes.TryGetValue(id, out var s) ? s : shapes["rowboat"];

    /// <summary>Where the sailor's feet are on screen, relative to the middle of the boat.</summary>
    public static Vector2 Seat(string id, float heading) { float u = Of(id).SeatU * Big; return new(MathF.Round(MathF.Cos(heading) * u), MathF.Round(MathF.Sin(heading) * u * Slant)); }
    public static float Length(string id) => Of(id).L * Big;
    public static float Beam(string id) => Of(id).B * Big;

    static float Beam(Shape s, float u)
    {
        float t = u / s.L;
        if (t is > 1 or < -1) return -1;
        if (t > 0.15f) { float k = (t - 0.15f) / 0.85f; return s.B * MathF.Sqrt(Math.Max(0, 1 - k * k)); }
        if (t < -0.55f) { float k = (-t - 0.55f) / 0.45f; return s.B * (1 - 0.3f * k * k); }
        return s.B;
    }

    static Color? HullAt(string id, Shape s, float u, float v, float z)
    {
        float w = Beam(s, u);
        // folded wings along the sides of the bird boats
        if (id is "swan" or "duckboat" && MathF.Abs(MathF.Abs(v) - s.B + 0.4f) < 1.2f && u is > -11 and < 5 && z > 5 && z < 8.2f - MathF.Abs(u + 3) * 0.3f) return Pal.Shade(Pal.Hex(s.Hull), 0.95f);
        if (w <= 0 || MathF.Abs(v) > w) return null;
        float t = u / s.L;
        float top = s.Hh + (t > 0.2f ? s.Bow * (t - 0.2f) * (t - 0.2f) * 1.56f : 0) + (id == "gondola" && t < -0.4f ? 5 * (-t - 0.4f) * (-t - 0.4f) * 2.6f : 0);
        if (z > top) return null;
        // narrower towards the keel
        if (z < 2 && MathF.Abs(v) > w - (2 - z) * 0.9f) return null;
        bool shell = MathF.Abs(v) > w - 1.5f || Beam(s, u + 1.7f) <= 0 || Beam(s, u - 1.5f) <= 0;
        if (shell)
        {
            if (z > top - 1.1f) return Pal.Hex(s.Rim);
            var c = Pal.Hex(s.Hull);
            if (id == "icebreaker" && z > top - 2.4f) return Pal.Hex("f0f0f4");
            if (id == "skiff" && z is > 2 and < 3.1f) return Pal.Hex("3a8ac0");
            if (id is "rowboat" && (int)z % 2 == 1) return Pal.Shade(c, 0.82f);
            return Pal.Shade(c, 0.74f + 0.05f * z);
        }
        if (id == "kayak")
        {
            if (z > 3.2f) return null;
            return u is > -5 and < 4 && MathF.Abs(v) < 2.6f ? Pal.Hex("3a3a4a") : u > 9 || u < -11 ? Pal.Hex("ffd050") : Pal.Hex(s.Inner);
        }
        if (id is "swan" or "duckboat" && u > 6 && z < top - 0.5f) return Pal.Shade(Pal.Hex(s.Hull), 0.94f);
        foreach (float b in id is "rowboat" ? new[] { -7f, 0, 7 } : new[] { s.SeatU })
            if (MathF.Abs(u - b) < 1.4f && z < s.Hh - 1.4f && z > s.Hh - 2.8f) return Pal.Hex(s.Seat);
        if (z <= 1.2f) return (int)MathF.Floor(v / 2 + 40) % 2 == 0 ? Pal.Hex(s.Inner) : Pal.Shade(Pal.Hex(s.Inner), 0.9f);
        return null;
    }

    static bool Ball(float u, float v, float z, float cu, float cz, float r) => (u - cu) * (u - cu) + v * v + (z - cz) * (z - cz) < r * r;

    static Color? RigAt(string id, Shape s, float u, float v, float z)
    {
        switch (id)
        {
            case "sailboat":
                if (MathF.Abs(u - 3) < 1 && MathF.Abs(v) < 1 && z < 31) return Pal.Hex("6a4630");
                if (z is > 8 and < 10 && MathF.Abs(v - 0.2f) < 1 && u is > -11 and < 3) return Pal.Hex("6a4630");
                // the main sail bellies out to one side
                if (z is >= 10 and < 30 && u < 2.4f)
                {
                    float k = (z - 10) / 20, reach = 12.5f * (1 - k);
                    if (u > 2.4f - reach && MathF.Abs(v - 2.2f * MathF.Sin(Math.Clamp((2.4f - u) / Math.Max(1, reach), 0, 1) * MathF.PI)) < 1)
                        return z is > 15 and < 18 ? Pal.Hex("e86a50") : Pal.Shade(Pal.Hex("fffaf0"), 0.93f + 0.07f * k);
                }
                if (z is >= 7 and < 24 && u > 4 && u < 4 + 11 * (1 - (z - 7) / 17) && MathF.Abs(v - 1) < 0.9f) return Pal.Hex("f0e4d0");
                if (z is >= 31 and < 33 && u is > -2 and < 3 && MathF.Abs(v) < 0.8f) return Pal.Hex("e86a50");
                return null;
            case "skiff":
                if (u is > 2.5f and < 4 && MathF.Abs(v) < 5 && z is > 4 and < 10) return z > 8.8f ? Pal.Hex("f4f4f4") : Pal.Hex("8ad0f0");
                if (u is > -20 and < -15 && MathF.Abs(v) < 2.2f && z is > 1 and < 9) return z > 6 ? Pal.Hex("e8503a") : Pal.Hex("3a3a4a");
                return null;
            case "icebreaker":
                if (u is > -9 and < 3 && MathF.Abs(v) < 4.6f && z < 15)
                {
                    if (z > 13.6f) return Pal.Hex("c83a3a");
                    return z is > 8.5f and < 11.8f && ((int)MathF.Floor(u + 30) % 4 < 2 || u > 1.6f) && (MathF.Abs(v) > 3.4f || u > 1.6f || u < -7.6f) ? Pal.Hex("ffd890") : Pal.Hex("f0f0f4");
                }
                if (MathF.Abs(u + 6) < 1.8f && MathF.Abs(v) < 1.8f && z < 21) return z > 18.5f ? Pal.Hex("f0f0f4") : Pal.Hex("2a2a3a");
                return null;
            case "swan":
            case "duckboat":
            {
                bool swan = id == "swan";
                var body = Pal.Hex(s.Hull);
                float hz = swan ? 21 : 14, hu = swan ? 14.5f : 11;
                if (Ball(u, v, z, hu, hz, swan ? 3.1f : 4.6f)) return MathF.Abs(v) > (swan ? 2 : 3) && z > hz && z < hz + 1.9f && u > hu && u < hu + 2 ? Pal.Outline : body;
                if (u > hu && u < hu + (swan ? 6 : 8) && MathF.Abs(v) < (swan ? 1.4f : 2.4f) && MathF.Abs(z - hz + 1) < 1.3f) return Pal.Hex("ff8a2a");
                float nu = swan ? 12.5f + MathF.Sin((z - 5) / 16 * MathF.PI) * 2.6f : 10;
                if (z > 4 && z < hz && (u - nu) * (u - nu) + v * v < (swan ? 3.4f : 9)) return Pal.Shade(body, 0.95f);
                // tail and folded wings
                if (u < -11 && u > -18 && MathF.Abs(v) < 3.4f && MathF.Abs(z - 6 - (-11 - u) * 0.75f) < 1.5f) return body;
                return null;
            }
            case "dragonboat":
            {
                // a horned head up front, a curled tail behind, drums and shields between
                var red = Pal.Hex("e04848"); var gold = Pal.Hex("ffd050");
                float nu = 17.5f + MathF.Sin((z - 5) / 11 * MathF.PI) * 1.8f;
                if (z is > 5 and < 15 && (u - nu) * (u - nu) + v * v < 3.6f) return (int)z % 3 == 0 ? gold : red;
                if (Ball(u, v, z, 18.5f, 16.5f, 3)) return MathF.Abs(v) > 1.8f && z > 16.6f && z < 18.4f && u > 18.4f ? Color.White : red;
                if (u is > 20 and < 24 && MathF.Abs(v) < 1.7f && MathF.Abs(z - 15.6f) < 1.4f) return z < 15 ? Pal.Hex("a02a2a") : red;
                if (MathF.Abs(MathF.Abs(v) - 1.5f) < 0.6f && z is > 18 and < 23 && MathF.Abs(u - 17 + (z - 18) * 0.8f) < 0.9f) return gold;
                if (z is > 6 and < 18 && MathF.Abs(v) < 0.8f && u < nu - 1 && u > nu - 3.4f) return Pal.Hex("3aa070");
                if (u is < -15 and > -21 && MathF.Abs(v) < 1.3f && MathF.Abs(z - 6 - (-15 - u) * 1.3f) < 1.8f) return u < -19 ? gold : red;
                if (MathF.Abs(MathF.Abs(v) - 5.4f) < 0.8f && u is > -13 and < 13) { float q = (u + 13) % 6.5f - 3.2f; if (q * q + (z - 5) * (z - 5) < 5) return q * q + (z - 5) * (z - 5) < 1 ? Color.White : (int)((u + 13) / 6.5f) % 2 == 0 ? gold : Pal.Hex("3aa070"); }
                return null;
            }
            case "ghostship":
            {
                if (MathF.Abs(u - 2) < 1 && MathF.Abs(v) < 1 && z < 32) return Pal.Hex("3a4448");
                if (MathF.Abs(u - 2) < 0.9f && MathF.Abs(v) < 7.5f && MathF.Abs(z - 27) < 0.8f) return Pal.Hex("3a4448");
                // a tattered square sail, full of holes
                if (z is > 11 and < 27 && MathF.Abs(v) < 7 && MathF.Abs(u - 3.4f - 1.8f * MathF.Cos(v * 0.22f)) < 0.9f)
                {
                    if (z < 14 + MathF.Sin(v * 2.1f) * 1.8f || Util.Hash01((int)(v + 20) / 2, (int)z / 2, 4) < 0.11f) return null;
                    bool skull = MathF.Abs(v) < 2.4f && z is > 18 and < 23; bool eye = skull && MathF.Abs(MathF.Abs(v) - 1.1f) < 0.6f && z is > 19.8f and < 21.4f;
                    return eye ? Pal.Hex("2a3a40") : skull ? Color.White : Pal.Mix(Pal.Hex("7ab0a4"), Pal.Hex("b8e8d8"), (z - 11) / 16);
                }
                if (MathF.Abs(u - 16) < 0.7f && MathF.Abs(v) < 0.7f && z is > 9 and < 15) return Pal.Hex("3a4448");
                if (Ball(u, v, z, 16, 16, 1.9f)) return Pal.Hex("a0ffd8");
                return null;
            }
            case "gondola":
                if (MathF.Abs(u - 17) < 0.9f && MathF.Abs(v) < 0.9f && z is > 8 and < 17) return Pal.Hex("ffd050");
                if (Ball(u, v, z, 17, 18, 2.4f)) return Pal.Hex("fff4c0");
                if (u is > 1 and < 9 && MathF.Abs(MathF.Abs(v) - 3.6f) < 0.8f && z is > 5 and < 7) return Pal.Hex("ffd050");
                return null;
        }
        return null;
    }

    /// <summary>One heading: the whole boat, and the parts of it in front of the sailor.</summary>
    static (Canvas whole, Canvas front) Bake(string id, int dir, float big)
    {
        var s = Of(id);
        int size = (int)(Size * big / Big), mid = size / 2, deck = size * 2 / 3;
        var c = new Canvas(size, size); var near = new bool[size * size];
        float a = dir * MathF.PI * 2 / Dirs, co = MathF.Cos(a), si = MathF.Sin(a), seat = si * s.SeatU;
        bool rigged = id is not ("rowboat" or "kayak");
        for (int y = 1; y < size - 1; y++)
            for (int x = 1; x < size - 1; x++)
                for (float z = rigged ? 34 : 14; z >= 0; z -= 0.4f)
                {
                    float dx = (x + 0.5f - mid) / big, dy = ((y + 0.5f - deck) / big + z) / Slant;
                    float u = dx * co + dy * si, v = -dx * si + dy * co;
                    if (u is > 24 or < -22 || v is > 12 or < -12) continue;
                    var rig = rigged ? RigAt(id, s, u, v, z) : null;
                    var col = rig ?? HullAt(id, s, u, v, z);
                    if (col == null) continue;
                    c.Set(x, y, col.Value);
                    near[y * size + x] = dy > seat + 1.6f && (rig != null || z > s.Hh - 1.2f || MathF.Abs(v) > Beam(s, u) - 1.6f);
                    break;
                }
        var whole = c.Outlined(Pal.Outline); var front = new Canvas(size, size);
        bool Near(int x, int y) => x >= 0 && y >= 0 && x < size && y < size && near[y * size + x];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                if (Near(x, y) || whole.Solid(x, y) && !c.Solid(x, y) && (Near(x + 1, y) || Near(x - 1, y) || Near(x, y + 1) || Near(x, y - 1))) front.Set(x, y, whole.Get(x, y));
        return (whole, front);
    }

    static (Texture2D whole, Texture2D front) Sheets(string id)
    {
        if (baked.TryGetValue(id, out var t)) return t;
        Canvas a = new(Size * Dirs, Size), b = new(Size * Dirs, Size);
        var all = new (Canvas whole, Canvas front)[Dirs];
        Parallel.For(0, Dirs, d => all[d] = Bake(id, d, Big));
        for (int d = 0; d < Dirs; d++) { a.Blit(all[d].whole, d * Size, 0, false); b.Blit(all[d].front, d * Size, 0, false); }
        return baked[id] = (a.ToTexture(), b.ToTexture());
    }

    /// <summary>A still picture for menus: the whole boat, cropped tightly.</summary>
    public static Canvas Picture(string id, bool up)
    {
        var c = Bake(id, up ? Dirs * 3 / 4 : 1, 1).whole;
        int x0 = c.W, y0 = c.H, x1 = 0, y1 = 0;
        for (int y = 0; y < c.H; y++) for (int x = 0; x < c.W; x++) if (c.Solid(x, y)) { x0 = Math.Min(x0, x); x1 = Math.Max(x1, x); y0 = Math.Min(y0, y); y1 = Math.Max(y1, y); }
        var o = new Canvas(x1 - x0 + 1, y1 - y0 + 1);
        for (int y = 0; y < o.H; y++) for (int x = 0; x < o.W; x++) o.Set(x, y, c.Get(x + x0, y + y0));
        return o;
    }

    public static int DirOf(float heading) => ((int)MathF.Round(heading / (MathF.PI * 2) * Dirs) % Dirs + Dirs) % Dirs;

    /// <summary>Draws the boat with its waterline at (x, y): the whole of it, or only what's in front of the sailor.</summary>
    public static void Draw(string id, float heading, float x, float y, bool front, Color? tint = null)
    {
        var (whole, near) = Sheets(id);
        Raylib.DrawTextureRec(front ? near : whole, new Rectangle(DirOf(heading) * Size, 0, Size, Size), new Vector2((int)x - Size / 2, (int)y - Size * 2 / 3 + 3), tint ?? Color.White);
    }
}

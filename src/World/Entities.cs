using System.Numerics;
using Raylib_cs;

namespace Driftwood;

public enum Dir { Down = 0, Up = 1, Right = 2, Left = 3 }

public abstract class Entity
{
    public float X, Y;            // feet / anchor position in world pixels
    public virtual float SortY => Y;
    public string Interact;       // action id or null
    public string Prompt = "";
    public virtual Vector2 IPos => new(X, Y - 6);
    public abstract void Draw(float cx, float cy, float t);
    public virtual void DrawShadow(float cx, float cy) { }
    public virtual IEnumerable<(float x, float y, float r, Color c)> Lights(float t) { yield break; }
}

public sealed class LightSpec
{
    public float Dx, Dy, R;
    public Color C;
    public bool Flicker;
}

public sealed class Prop : Entity
{
    public Texture2D Tex;
    public Texture2D[] Frames;
    public float Fps = 6;
    public float DrawX, DrawY;      // top-left
    public float Sort;
    public Rectangle? Solid;
    public List<LightSpec> LightList = new();
    public string Kind = "prop";
    public string Key;              // sign text id, chest id, gnome id...
    public Vector2 InteractPos;
    public bool Hidden, Flat;       // Flat: lies on the ground, so it casts no shadow
    public float ShadowW;
    public bool NightOnly;
    public float Sway;              // how far the top moves in the wind, in pixels
    public bool Flip;
    public bool Fades;              // turns see-through when it hides the player
    public float Fade = 1, Nudge;   // Nudge: brushed by someone walking through
    public int Hits;
    public float Reach = 21;        // how close you must stand to interact

    public override float SortY => Sort;
    public override Vector2 IPos => InteractPos;
    public int Width => Frames != null ? Frames[0].Width : Tex.Width;
    public int Height => Frames != null ? Frames[0].Height : Tex.Height;

    public Texture2D Current(float t) => Frames != null ? Frames[(int)(t * Fps) % Frames.Length] : Tex;

    public override void DrawShadow(float cx, float cy)
    {
        if (ShadowW <= 0 || Hidden) return;
        Raylib.DrawEllipse((int)(X - cx), (int)(Sort - cy - 1), ShadowW, ShadowW * 0.35f, new Color(20, 30, 40, 55));
    }

    public override void Draw(float cx, float cy, float t)
    {
        if (Hidden) return;
        if (Kind == "niche" && Fade < 0.95f)
        {
            // from afar there's nothing but a wink of light every few seconds
            float p = (t + X * 0.013f) % 4.2f;
            if (p < 0.7f)
            {
                int g = (int)(MathF.Sin(p / 0.7f * MathF.PI) * 3.4f), gx = (int)(X - cx) + 3, gy = (int)(DrawY - cy) + 8;
                Raylib.DrawRectangle(gx - g, gy, g * 2 + 1, 1, Color.White); Raylib.DrawRectangle(gx, gy - g, 1, g * 2 + 1, Color.White);
            }
            if (Fade <= 0.02f) return;
        }
        var tex = Current(t);
        int x = (int)(DrawX - cx), y = (int)(DrawY - cy), w = Flip ? -tex.Width : tex.Width;
        var tint = Fade < 1 ? Pal.A(Color.White, Fade) : Color.White;
        float bend = Sway == 0 ? 0 : Sway * Wind(X, Y, t) + Nudge;
        int top = (int)MathF.Round(bend), mid = (int)MathF.Round(bend * 0.45f);
        if (Kind == "float") y -= 3 + (int)MathF.Round(MathF.Sin(t * 1.1f + X) * 3);
        if (top == 0 && mid == 0) { Raylib.DrawTextureRec(tex, new Rectangle(0, 0, w, tex.Height), new Vector2(x, y), tint); if (Kind == "mill") Sails(x + 32, y + 28, t, tint); return; }
        // bend in three slices: the foot stays put
        int h1 = tex.Height * 2 / 5, h2 = tex.Height / 3, h3 = tex.Height - h1 - h2;
        Raylib.DrawTextureRec(tex, new Rectangle(0, h1 + h2, w, h3), new Vector2(x, y + h1 + h2), tint);
        Raylib.DrawTextureRec(tex, new Rectangle(0, h1, w, h2), new Vector2(x + mid, y + h1), tint);
        Raylib.DrawTextureRec(tex, new Rectangle(0, 0, w, h1), new Vector2(x + top, y), tint);
    }

    static void Sails(int x, int y, float t, Color tint)
    {
        for (int k = 0; k < 4; k++)
        {
            float a = t * 0.5f * (0.7f + WindForce * 0.3f) + k * MathF.PI / 2; var d = new Vector2(MathF.Cos(a), MathF.Sin(a)); var n = new Vector2(-d.Y, d.X); var c = new Vector2(x, y);
            for (int i = 8; i < 42; i++)
                for (int j = -1; j < 10; j++)
                {
                    var p = c + d * i + n * j;
                    var col = j < 1 ? Pal.Hex("7a4e30") : i % 8 == 0 || j == 9 ? Pal.Hex("a87a50") : Pal.Hex(j > 6 ? "e0d4b8" : "fbf4e2");
                    Raylib.DrawRectangle((int)MathF.Round(p.X), (int)MathF.Round(p.Y), 1, 1, Pal.A(col, tint.A));
                }
            Raylib.DrawLineEx(c, c + d * 9, 3, Pal.Hex("7a4e30"));
        }
        Raylib.DrawCircle(x, y, 4, Pal.Outline); Raylib.DrawCircle(x, y, 3, Pal.Hex("c89a58"));
    }

    public static float WindForce = 1;

    /// <summary>Gusts that roll over the island from west to east.</summary>
    public static float Wind(float x, float y, float t) =>
        WindForce * (MathF.Sin(t * 1.7f - x * 0.018f + y * 0.007f) * 0.75f + MathF.Max(0, MathF.Sin(t * 0.55f - x * 0.006f)) * MathF.Sin(t * 4.1f - x * 0.05f) * 0.55f);

    public override IEnumerable<(float x, float y, float r, Color c)> Lights(float t)
    {
        if (Hidden) yield break;
        foreach (var l in LightList)
        {
            float r = l.R + (l.Flicker ? MathF.Sin(t * 9 + X) * 3 + MathF.Sin(t * 23) * 1.5f : 0);
            yield return (DrawX + l.Dx, DrawY + l.Dy, r, l.C);
        }
    }
}

public sealed class Boat : Entity
{
    public string Id = "rowboat";
    public float Vx, Vy;
    public float Heading;          // radians: 0 = east, a quarter turn = south
    public float Turning;          // -1..1, how hard it's turning
    public bool Occupied;
    public float Row;              // rowing stroke phase
    public float Wind = 1;         // what's left for a burst of speed
    public bool Boosting;
    public readonly List<(float x, float y, float hx, float hy, float age, float w)> Wake = new();
    public Action<float, float, bool> DrawSailor;   // draws whoever sits in it

    public Boat() { Interact = "boat"; Prompt = "Sail"; }

    /// <summary>Only used to park it: lying north-south or east-west.</summary>
    public bool Vertical
    {
        get => MathF.Abs(MathF.Sin(Heading)) > 0.71f;
        set { if (value != Vertical) Heading = value ? -MathF.PI / 2 : 0; }
    }

    public float Speed => MathF.Sqrt(Vx * Vx + Vy * Vy);

    /// <summary>The same box whatever way it points, so turning never gets it stuck.</summary>
    public Rectangle Hull(float x, float y) => new(x - 9, y - 6, 18, 13);

    public override Vector2 IPos => new(X, Y);
    public override float SortY => Y + 5;

    public float Bob(float t) => MathF.Sin(t * 2.2f + X * 0.02f) * (Occupied ? 0.9f : 0.6f) - Math.Min(1.4f, Speed * 0.008f);

    /// <summary>Where the sailor sits, on whole pixels and moving as one with the boat.</summary>
    public Vector2 Seat(float t) => new Vector2(MathF.Floor(X), MathF.Floor(Y + Bob(t)) + 1) + BoatArt.Seat(Id, Heading);

    public void UpdateWake(float dt)
    {
        for (int i = 0; i < Wake.Count; i++) { var w = Wake[i]; w.age += dt; Wake[i] = w; }
        Wake.RemoveAll(w => w.age > 1.7f);
        float sp = Speed;
        if (sp < 16) return;
        float hx = MathF.Cos(Heading), hy = MathF.Sin(Heading), L = BoatArt.Length(Id);
        float sx = X - hx * L * 0.7f, sy = Y - hy * L * 0.55f;
        if (Wake.Count > 0 && Vector2.DistanceSquared(new(Wake[^1].x, Wake[^1].y), new(sx, sy)) < 16) return;
        Wake.Add((sx, sy, hx, hy, 0, Math.Min(1.5f, sp / 110)));
    }

    public override void DrawShadow(float cx, float cy)
    {
        // the wake: two lines of foam that drift apart behind the boat, and churned water between them
        for (int i = 0; i < Wake.Count; i++)
        {
            var (x, y, hx, hy, age, w) = Wake[i];
            float k = age / 1.7f;
            int a = (int)(170 * (1 - k) * Math.Min(1, w));
            var c = new Color(240, 250, 255, a);
            Vector2 Side((float x, float y, float hx, float hy, float age, float w) q, int d)
            {
                float side = 4 + q.age * 13 * q.w;
                return new(MathF.Floor(q.x - q.hy * side * d - cx), MathF.Floor(q.y + q.hx * side * 0.74f * d - cy) + 2);
            }
            if (i + 1 < Wake.Count && Vector2.DistanceSquared(new(x, y), new(Wake[i + 1].x, Wake[i + 1].y)) < 400)
                for (int d = -1; d <= 1; d += 2)
                {
                    Raylib.DrawLineV(Side(Wake[i], d), Side(Wake[i + 1], d), c);
                    if (age < 0.5f) Raylib.DrawLineV(Side(Wake[i], d) + new Vector2(0, 1), Side(Wake[i + 1], d) + new Vector2(0, 1), Pal.A(c, a / 2));
                }
            if (age < 0.8f) Raylib.DrawRectangle((int)(x - cx + MathF.Sin(x * 3 + age * 9) * 3), (int)(y - cy + MathF.Cos(y * 5) * 2) + 2, 2, 1, Pal.A(c, (int)(a * 0.8f)));
        }
        // a dark patch of water under the hull
        float L = BoatArt.Length(Id);
        for (int i = -2; i <= 2; i++)
            Raylib.DrawEllipse((int)(X + MathF.Cos(Heading) * L * 0.36f * i - cx), (int)(Y + MathF.Sin(Heading) * L * 0.27f * i - cy) + 2, 8, 4.5f, new Color(16, 40, 70, 34));
    }

    public override void Draw(float cx, float cy, float t)
    {
        float x = MathF.Floor(X - cx), y = MathF.Floor(Y - cy + Bob(t));
        BoatArt.Draw(Id, Heading, x, y, false);
        if (DrawSailor != null)
        {
            bool rows = Occupied && Id is "rowboat" or "kayak";
            if (rows) DrawOars(x, y, true);
            DrawSailor(cx, cy, false);
            // a big sail between us and the sailor turns see-through
            BoatArt.Draw(Id, Heading, x, y, true, Id is "ghostship" or "sailboat" or "icebreaker" && MathF.Sin(Heading) > 0.25f ? new Color(255, 255, 255, 150) : null);
            if (rows) DrawOars(x, y, false);
            DrawSailor(cx, cy, true);
        }
        // foam at the bow
        float sp = Speed;
        if (sp > 30)
        {
            float L = BoatArt.Length(Id), hx = MathF.Cos(Heading), hy = MathF.Sin(Heading);
            for (int d = -1; d <= 1; d += 2)
                for (int i = 0; i < 3; i++)
                {
                    float u = L * (0.95f - i * 0.2f), v = (2.5f + i * 3f) * d, j = MathF.Sin(t * 17 + i * 2 + d);
                    Raylib.DrawRectangle((int)(x + hx * u - hy * v), (int)(y + (hy * u + hx * v) * 0.74f + 1 + j), sp > 110 ? 3 : 2, 1, new Color(245, 252, 255, 210));
                }
        }
    }

    /// <summary>The oars (or the kayak's paddle), held in the rower's hands. Far ones go behind the rower, near ones in front.</summary>
    void DrawOars(float x, float y, bool far)
    {
        float hx = MathF.Cos(Heading), hy = MathF.Sin(Heading);
        var wood = Pal.Hex("e0c090"); bool kayak = Id == "kayak";
        float beam = BoatArt.Beam(Id); var seat = BoatArt.Seat(Id, Heading);
        for (int d = -1; d <= 1; d += 2)
        {
            if ((hx * d + hy * 0.01f < 0) != far) continue;
            // the kayak has one paddle that dips left, then right
            float ph = Row + (kayak && d > 0 ? MathF.PI : 0);
            float swing = MathF.Cos(ph) * 8, lift = Math.Max(0, MathF.Sin(ph)) * 7;
            float u0 = 5 - MathF.Cos(ph) * (kayak ? 1 : -2), v0 = (kayak ? 1 : 2.5f) * d, u1 = 2 + swing, v1 = (beam + 12) * d;
            Vector2 On(float u, float v, float up) => new(MathF.Floor(x + seat.X + hx * u - hy * v), MathF.Floor(y + seat.Y + (hy * u + hx * v) * 0.74f - up));
            var a = On(u0, v0, 5); var b = On(u1, v1, lift - 2);
            Raylib.DrawLineEx(a + new Vector2(0, 1), b + new Vector2(0, 1), 2, Pal.Outline);
            Raylib.DrawLineV(a, b, wood);
            var tip = b + Vector2.Normalize(b - a) * 4;
            Raylib.DrawLineEx(b + new Vector2(0, 1), tip + new Vector2(0, 1), 5, Pal.Outline);
            Raylib.DrawLineEx(b, tip, 3, kayak ? Pal.Hex("ffd050") : Pal.Hex("f0d8a8"));
            if (lift == 0 && Speed > 12) { Raylib.DrawEllipseLines((int)tip.X, (int)tip.Y + 2, 5, 2, new Color(240, 250, 255, 190)); Raylib.DrawRectangle((int)tip.X - 3, (int)tip.Y + 2, 6, 1, new Color(240, 250, 255, 200)); }
        }
    }
}

public sealed class Player : Entity
{
    Dir face = Dir.Down;
    /// <summary>Which way they face. Setting it straightens them out (see Lean).</summary>
    public Dir Face { get => face; set { face = value; Lean = 0; } }
    /// <summary>
    /// Walking diagonally they face up or down and lean to one side (-1 left, 1 right), which shows a three-quarter view.
    /// Only the drawing and the casting direction use it; everything else goes by Face.
    /// </summary>
    public int Lean;
    /// <summary>The way they face as a direction, diagonals included.</summary>
    public Vector2 FaceVec => Lean == 0 || Face is Dir.Left or Dir.Right ? Vec(Face) : Vector2.Normalize(new Vector2(Lean, Face == Dir.Down ? 1 : -1));
    public float Anim;
    public bool Moving, Swimming;
    public Look Look;
    public float StepT;
    // hopping: off ledges, and in and out of the boat
    public float HopT, HopLen, Lift, Squash;
    public Vector2 HopFrom, HopTo;
    public Action HopDone;

    public override float SortY => Game.W?.Peak?.SortFor(X, Y) ?? Y;

    public Rectangle Feet(float x, float y) => new((int)x - 5, (int)y - 4, 10, 5);

    public int Frame => !Moving ? 0 : 1 + (int)Anim % 4;
    public bool Holding;           // both hands on a rod that's in use

    public Vector2 Hand => Face switch
    {
        Dir.Down => new Vector2(X + 5, Y - 12),
        Dir.Up => new Vector2(X - 5, Y - 13),
        Dir.Right => new Vector2(X + 5, Y - 13),
        _ => new Vector2(X - 5, Y - 13),
    };

    public override void DrawShadow(float cx, float cy)
    {
        if (!Swimming) Raylib.DrawEllipse((int)(X - cx), (int)(Y - cy), 7 - Lift * 0.2f, 2.5f - Lift * 0.05f, new Color(20, 30, 40, 70));
    }

    public override void Draw(float cx, float cy, float t)
    {
        if (!Swimming || HopT > 0) { DrawAt(X, Y, cx, cy, Moving ? Frame : Holding ? 6 : t % 2.4f < 1.1f ? 5 : 0); return; }
        // swimming: only head & shoulders above the water, with ripples
        float bob = MathF.Sin(t * 4) * 0.8f;
        People.Draw(Look, Face, 0, X - cx, Y - cy + 14 + bob, 19, lean: Lean);
        float ph = (t * 1.2f) % 1f;
        Raylib.DrawEllipseLines((int)(X - cx), (int)(Y - 2 - cy), 7 + ph * 5, 2.5f + ph * 1.5f, new Color(235, 250, 255, (int)(200 * (1 - ph))));
        Raylib.DrawRectangle((int)(X - 7 - cx), (int)(Y - 2 - cy), 14, 1, new Color(235, 250, 255, 200));
    }

    public void DrawAt(float x, float y, float cx, float cy, int frame)
    {
        int bob = -(int)Lift;
        if (Squash > 0)
        {
            // a soft landing: a little shorter and wider
            People.DrawIn(Look, Face, frame, new Rectangle((int)(x - cx) - 13, (int)(y - cy) - 31, 26, 33), lean: Lean);
            return;
        }
        People.Draw(Look, Face, frame, x - cx, y - cy + bob, lean: Lean);
    }

    public void Turn(float dx, float dy)
    {
        Face = Math.Abs(dx) > Math.Abs(dy) ? (dx > 0 ? Dir.Right : Dir.Left) : (dy > 0 ? Dir.Down : Dir.Up);
    }

    public static Vector2 Vec(Dir d) => d switch
    {
        Dir.Down => new Vector2(0, 1),
        Dir.Up => new Vector2(0, -1),
        Dir.Right => new Vector2(1, 0),
        _ => new Vector2(-1, 0),
    };
}

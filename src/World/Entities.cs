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
    public bool Hidden;
    public float ShadowW;
    public bool NightOnly;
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
        var tex = Current(t);
        Raylib.DrawTexture(tex, (int)(DrawX - cx), (int)(DrawY - cy), Color.White);
    }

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

public sealed class Npc : Entity
{
    public string Key, Name;
    public Look Look;
    public Dir Face = Dir.Down, Home = Dir.Down;
    public Rectangle Solid => new((int)X - 5, (int)Y - 4, 10, 5);
    public bool NightOnly;
    public bool Visible = true;
    public float Bob;

    public Npc(string key, float x, float y, Dir face = Dir.Down)
    {
        Key = key; Name = Npcs.Name(key); X = x; Y = y; Face = Home = face;
        Look = People.NpcLooks.TryGetValue(key, out var l) ? l : new Look();
        Interact = "npc";
        Prompt = "Talk to " + Name;
    }

    public override Vector2 IPos => new(X, Y - 4);

    public void Update(float px, float py)
    {
        float dx = px - X, dy = py - Y;
        if (dx * dx + dy * dy < 48 * 48)
            Face = Math.Abs(dx) > Math.Abs(dy) ? (dx > 0 ? Dir.Right : Dir.Left) : (dy > 0 ? Dir.Down : Dir.Up);
        else Face = Home;
    }

    public override void DrawShadow(float cx, float cy)
    {
        if (!Visible) return;
        Raylib.DrawEllipse((int)(X - cx), (int)(Y - cy), 6, 2, new Color(20, 30, 40, 70));
    }

    public override void Draw(float cx, float cy, float t)
    {
        if (!Visible) return;
        var sheet = People.Sheet(Look);
        int bob = ((t * 1.2f + X * 0.01f) % 2) < 0.25f ? 1 : 0;
        Raylib.DrawTextureRec(sheet, new Rectangle(0, (int)Face * 16, 16, 16), new Vector2((int)(X - 8 - cx), (int)(Y - 15 - cy + bob)), Color.White);
    }
}

public sealed class Boat : Entity
{
    public string Id = "rowboat";
    public float Vx, Vy;
    public bool Vertical;      // facing up/down
    public bool FlipX, FlipY;
    public bool Occupied;
    public float Rock;

    public Boat() { Interact = "boat"; Prompt = "Board boat"; }

    public Rectangle Hull(float x, float y) => Vertical
        ? new Rectangle(x - 6, y - 12, 12, 24)
        : new Rectangle(x - 13, y - 6, 26, 12);

    public override Vector2 IPos => new(X, Y);
    public override float SortY => Y + 6;

    public override void DrawShadow(float cx, float cy) { }

    public override void Draw(float cx, float cy, float t)
    {
        var tex = Art.T["boat_" + Id + (Vertical ? "_v" : "_h")];
        float bob = MathF.Sin(t * 2.2f + X * 0.05f) * (Occupied ? 0.8f : 0.5f);
        var src = new Rectangle(0, 0, FlipX ? -tex.Width : tex.Width, FlipY ? -tex.Height : tex.Height);
        var dst = new Rectangle((int)(X - tex.Width / 2 - cx), (int)(Y - tex.Height / 2 - cy + bob), tex.Width, tex.Height);
        // wake
        float sp = MathF.Sqrt(Vx * Vx + Vy * Vy);
        if (sp > 20)
        {
            var c = new Color(240, 250, 255, (int)Math.Min(120, sp));
            for (int i = 1; i < 5; i++)
            {
                float k = i * 6;
                float wx = X - Vx / sp * (14 + k), wy = Y - Vy / sp * (8 + k) + 2;
                Raylib.DrawRectangle((int)(wx - cx - i), (int)(wy - cy), 1 + i / 2, 1, c);
                Raylib.DrawRectangle((int)(wx - cx + i), (int)(wy - cy + 1), 1 + i / 2, 1, c);
            }
        }
        Raylib.DrawTexturePro(tex, src, dst, Vector2.Zero, 0, Color.White);
        if (Id == "sailboat")
        {
            var sail = SailTex();
            Raylib.DrawTexture(sail, (int)(X - 6 - cx), (int)(Y - 22 - cy + bob), Color.White);
        }
    }

    static Texture2D sailTex;
    static bool sailMade;
    static Texture2D SailTex()
    {
        if (!sailMade) { sailTex = Art.Sail().ToTexture(); sailMade = true; }
        return sailTex;
    }
}

public sealed class Player : Entity
{
    public Dir Face = Dir.Down;
    public float Anim;
    public bool Moving, Swimming;
    public Look Look;
    public float StepT;

    public Rectangle Feet(float x, float y) => new((int)x - 5, (int)y - 4, 10, 5);

    public int Frame => !Moving ? 0 : 1 + (int)Anim % 2;

    public Vector2 Hand => Face switch
    {
        Dir.Down => new Vector2(X + 4, Y - 4),
        Dir.Up => new Vector2(X - 4, Y - 6),
        Dir.Right => new Vector2(X + 3, Y - 4),
        _ => new Vector2(X - 3, Y - 4),
    };

    public override void DrawShadow(float cx, float cy)
    {
        if (!Swimming) Raylib.DrawEllipse((int)(X - cx), (int)(Y - cy), 6, 2, new Color(20, 30, 40, 70));
    }

    public override void Draw(float cx, float cy, float t)
    {
        if (!Swimming) { DrawAt(X, Y, cx, cy, Frame); return; }
        // swimming: only head & shoulders above the water, with ripples
        var sheet = People.Sheet(Look);
        float bob = MathF.Sin(t * 4) * 0.8f;
        Raylib.DrawTextureRec(sheet, new Rectangle(0, (int)Face * 16, 16, 11), new Vector2((int)(X - 8 - cx), (int)(Y - 12 - cy + bob)), Color.White);
        float ph = (t * 1.2f) % 1f;
        Raylib.DrawEllipseLines((int)(X - cx), (int)(Y - 2 - cy), 7 + ph * 5, 2.5f + ph * 1.5f, new Color(235, 250, 255, (int)(200 * (1 - ph))));
        Raylib.DrawRectangle((int)(X - 6 - cx), (int)(Y - 2 - cy), 12, 1, new Color(235, 250, 255, 200));
    }

    public void DrawAt(float x, float y, float cx, float cy, int frame)
    {
        var sheet = People.Sheet(Look);
        int bob = frame != 0 ? -1 : 0;
        Raylib.DrawTextureRec(sheet, new Rectangle(frame * 16, (int)Face * 16, 16, 16),
            new Vector2((int)(x - 8 - cx), (int)(y - 15 - cy + bob)), Color.White);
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

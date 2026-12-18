using System.Numerics;
using Raylib_cs;

namespace Driftwood;

/// <summary>Someone who lives on the isles. They potter about near home, stop to chat and have feelings.</summary>
public sealed class Npc : Entity
{
    public string Key, Name;
    public Look Look;
    public Dir Face = Dir.Down, Home = Dir.Down;
    public float HomeX, HomeY, Roam;
    public Rectangle Solid => new((int)X - 5, (int)Y - 4, 10, 5);
    public bool NightOnly, Villager;
    public bool Visible = true;
    // what they're doing
    float wait = 1, anim, hop, nextEmote = 4, pace;
    Vector2? goal;
    bool met;
    // the bubble above their head: an icon, or a few words
    public string Emote, Words;
    public float EmoteT;
    public float Lift => hop > 0 ? MathF.Sin(hop / 0.34f * MathF.PI) * 6 : 0;
    public bool Walking => goal != null;
    public bool Small => Key is "nib" or "kiki" or "gnomeking";

    static readonly Dictionary<string, (float roam, float pace, string[] likes)> Ways = new()
    {
        ["tobias"] = (0, 0, new[] { "fish", "boat", "music" }), ["pip"] = (30, 26, new[] { "worm", "rod", "star" }), ["marla"] = (12, 20, new[] { "coin", "fish", "heart" }),
        ["fen"] = (34, 16, new[] { "leaf", "fish", "dots" }), ["nalu"] = (40, 26, new[] { "music", "sun", "heart" }), ["yuki"] = (34, 24, new[] { "snow", "tea", "heart" }),
        ["cinder"] = (30, 20, new[] { "fire", "star", "dots" }), ["orla"] = (34, 16, new[] { "starfall", "book", "moon" }), ["moon"] = (8, 14, new[] { "moon", "dots", "starfall" }),
        ["gnomeking"] = (14, 18, new[] { "gnome", "trophy", "dots" }),
        ["hana"] = (26, 18, new[] { "tea", "heart", "leaf" }), ["taro"] = (70, 40, new[] { "rocket", "music", "star" }), ["willa"] = (26, 16, new[] { "moon", "brew", "dots" }),
        ["bones"] = (20, 14, new[] { "boat", "anchor", "dots" }), ["thalia"] = (34, 16, new[] { "music", "star", "heart" }), ["atlas"] = (30, 14, new[] { "fish", "anchor", "dots" }),
        ["nib"] = (110, 52, new[] { "star", "music", "heart" }), ["wren"] = (14, 18, new[] { "heart", "sun", "leaf" }), ["bram"] = (60, 22, new[] { "leaf", "sun", "music" }),
        ["moss"] = (64, 18, new[] { "leaf", "dots", "fish" }), ["kiki"] = (90, 46, new[] { "music", "sun", "star" }), ["sven"] = (30, 20, new[] { "fish", "snow", "coffee" }),
        ["ash"] = (54, 22, new[] { "fire", "relic", "dots" }), ["lumi"] = (44, 20, new[] { "starfall", "moon", "heart" }),
        ["olive"] = (0, 0, new[] { "tea", "leaf", "sun" }), ["rusty"] = (26, 18, new[] { "wheel", "boot", "dots" }), ["dot"] = (0, 0, new[] { "ticket", "star", "music" }), ["vera"] = (0, 0, new[] { "coin", "star", "heart" }),
        ["momo"] = (0, 0, new[] { "ticket", "heart", "star" }), ["coco"] = (0, 0, new[] { "smoothie", "sun", "music" }), ["greta"] = (0, 0, new[] { "fire", "fish", "coin" }),
        ["edda"] = (0, 0, new[] { "wind", "cloud", "snow" }), ["robin"] = (22, 16, new[] { "sun", "fish", "anchor" }),
    };

    /// <summary>What people do with their hands when nobody is talking to them: a pose, a second one, how long each lasts, and what they hold.</summary>
    static readonly Dictionary<string, (int a, int b, float beat, string tool)> Jobs = new()
    {
        ["cinder"] = (People.Work, People.Work + 1, 0.42f, "hammer"), ["wren"] = (People.Work, 0, 0.9f, "brush"), ["bram"] = (People.Work, People.Work + 1, 0.8f, "hoe"),
        ["rusty"] = (People.Work, People.Work + 1, 0.5f, "wrench"), ["coco"] = (People.Work, People.Work + 1, 0.22f, "shaker"), ["greta"] = (People.Work, People.Work + 1, 0.9f, "fan"),
        ["olive"] = (People.Work, People.Work + 1, 1.1f, "can"), ["willa"] = (People.Work, People.Work + 1, 0.7f, "ladle"), ["hana"] = (People.Work, 0, 1.4f, "pot"),
        ["bones"] = (People.Sit, People.Sit, 9, null), ["edda"] = (People.Sit, People.Sit, 9, null), ["lumi"] = (People.Sit, People.Sit, 9, null), ["fen"] = (People.SitRod, People.SitRod, 9, "rod"),
        ["sven"] = (People.SitRod, People.SitRod, 9, "rod"), ["orla"] = (0, 5, 2.4f, "book"), ["dot"] = (People.Cheer, 0, 0.8f, null), ["momo"] = (0, People.Cheer, 1.2f, null),
    };

    public Npc(string key, float x, float y, Dir face = Dir.Down)
    {
        Key = key; Name = Npcs.Name(key); X = HomeX = x; Y = HomeY = y; Face = Home = face;
        Look = People.NpcLooks.TryGetValue(key, out var l) ? l : new Look();
        Villager = Npcs.Hellos.ContainsKey(key);
        var w = Ways.TryGetValue(key, out var v) ? v : (20, 20, new[] { "dots" });
        Roam = w.roam; pace = w.pace;
        Interact = "npc";
        Prompt = "Talk";
        nextEmote = 2 + Util.Hash01((int)x, (int)y, 5) * 8;
    }

    public override Vector2 IPos => new(X, Y - 4);
    public override float SortY => Game.W?.Peak?.SortFor(X, Y) ?? Y;

    public void Feel(string icon, float t = 2.2f, bool jump = false)
    {
        Emote = icon; Words = null; EmoteT = t; nextEmote = Math.Max(nextEmote, t + 4);
        if (jump) hop = 0.34f;
    }

    public void Say(string words) { Words = words; Emote = null; EmoteT = 2 + words.Length * 0.05f; nextEmote = EmoteT + 4; }

    /// <summary>Back to where they live, standing still.</summary>
    public void GoHome() { X = HomeX; Y = HomeY; Face = Home; goal = null; wait = 3; }

    // ---- when playing at a friend's, their game decides where everyone walks
    public string Told;                  // what the host last told the others about them
    Vector2? follow;
    Dir followFace;
    public void Follow(float x, float y, Dir face) { follow = new Vector2(x, y); followFace = face; }
    public void Unfollow() { follow = null; goal = null; Told = null; }

    void FollowAlong(Session s, float dt, Vector2 to)
    {
        float gx = to.X - X, gy = to.Y - Y, l = MathF.Sqrt(gx * gx + gy * gy);
        if (l > 70) { X = to.X; Y = to.Y; l = 0; }
        if (l < 0.6f) { X = to.X; Y = to.Y; goal = null; anim = 0; Face = followFace; return; }
        // a little faster when falling behind
        float step = Math.Min(l, Math.Max(12, pace) * (0.9f + l * 0.05f) * dt);
        X += gx / l * step; Y += gy / l * step;
        goal = to; anim += dt * (4 + pace * 0.08f);
        Face = Math.Abs(gx) > Math.Abs(gy) ? (gx > 0 ? Dir.Right : Dir.Left) : (gy > 0 ? Dir.Down : Dir.Up);
    }

    public void LookAt(float px, float py)
    {
        float dx = px - X, dy = py - Y;
        Face = Math.Abs(dx) > Math.Abs(dy) ? (dx > 0 ? Dir.Right : Dir.Left) : (dy > 0 ? Dir.Down : Dir.Up);
    }

    public void Update(Session s, float dt)
    {
        EmoteT = Math.Max(0, EmoteT - dt);
        hop = Math.Max(0, hop - dt);
        var (close, closeBoat) = s.Nearest(X, Y);
        float px = close.X, py = close.Y, dx = px - X, dy = py - Y, d2 = dx * dx + dy * dy;
        bool led = s.NpcsFollow && follow != null;
        if (d2 > 560 * 560) { met = false; if (led) { X = follow.Value.X; Y = follow.Value.Y; goal = null; } return; }
        bool late = s.P.Clock is >= 22 or < 5.5f, sleepy = late && !NightOnly && Key is not ("orla" or "lumi");
        nextEmote -= dt;
        if (nextEmote <= 0 && d2 < 260 * 260)
        {
            nextEmote = Util.Rand(7, 18);
            string e = sleepy ? "zzz" : s.P.Weather == "rain" && Util.Chance(0.5) ? "rain" : Util.Pick(Ways.TryGetValue(Key, out var w) ? w.likes : new[] { "dots" });
            Emote = e; Words = null; EmoteT = 2.2f;
        }

        if (led)
        {
            FollowAlong(s, dt, follow.Value);
            if (goal == null && d2 < 34 * 34 && !closeBoat) { LookAt(px, py); if (!met) { met = true; if (EmoteT <= 0 && !sleepy) Feel("wave", 1.4f, Villager); } }
            if (d2 > 130 * 130) met = false;
            return;
        }

        // a ball! children can't leave one alone
        if (Key is "nib" or "kiki" && (s.Menu == null || s.Online) && !sleepy)
            foreach (var b in s.W.Balls)
            {
                float bx = b.X - X, by = b.Y - Y, bl = MathF.Sqrt(bx * bx + by * by);
                if (bl > 120 || MathF.Abs(b.X - HomeX) + MathF.Abs(b.Y - HomeY) > Roam + 260) continue;
                if (bl < 10 && b.Z < 12)
                {
                    // pass to whoever is playing, or have a go at the goal
                    var aim = d2 < 110 * 110 && d2 > 24 * 24 ? new Vector2(dx, dy) : b.Goal - new Vector2(b.X, b.Y);
                    if (b.Cool <= 0) { b.Kick(s, Vector2.Normalize(aim + new Vector2(Util.Rand(-12, 12), Util.Rand(-8, 8))), Util.Rand(80, 120), Util.Rand(30, 70), false); Face = Math.Abs(aim.X) > Math.Abs(aim.Y) ? (aim.X > 0 ? Dir.Right : Dir.Left) : aim.Y > 0 ? Dir.Down : Dir.Up; wait = Util.Rand(0.5f, 1.4f); goal = null; }
                    break;
                }
                if (wait > 0.5f && goal == null && near0(d2)) { wait -= dt; return; }
                var st = new Vector2(bx, by) / Math.Max(1, bl) * pace * 1.15f * dt;
                var ft = new Rectangle((int)(X + st.X) - 5, (int)(Y + st.Y) - 4, 10, 5);
                if (s.W.Collides(ft, false, this) || Raylib.CheckCollisionRecs(ft, s.Pl.Feet(px, py))) break;
                X += st.X; Y += st.Y; anim += dt * 8; goal = new Vector2(b.X, b.Y);
                Face = Math.Abs(bx) > Math.Abs(by) ? (bx > 0 ? Dir.Right : Dir.Left) : (by > 0 ? Dir.Down : Dir.Up);
                return;
            }

        // someone's here: stop, look, and say hello the first time
        bool near = d2 < 34 * 34 || (d2 < 60 * 60 && s.Menu is NpcMenu);
        if (near && !closeBoat)
        {
            goal = null; anim = 0; wait = Math.Max(wait, 1.2f);
            LookAt(px, py);
            if (!met) { met = true; if (EmoteT <= 0 && !sleepy) Feel("wave", 1.4f, Villager); }
            return;
        }
        if (d2 > 130 * 130) met = false;

        if (goal is Vector2 g)
        {
            float gx = g.X - X, gy = g.Y - Y, l = MathF.Sqrt(gx * gx + gy * gy), step = pace * dt;
            if (l < step + 0.5f) { goal = null; anim = 0; wait = Util.Rand(1.5f, 6); return; }
            float nx = X + gx / l * step, ny = Y + gy / l * step;
            var feet = new Rectangle((int)nx - 5, (int)ny - 4, 10, 5);
            if (s.W.Collides(feet, false, this) || Raylib.CheckCollisionRecs(feet, s.Pl.Feet(px, py))) { goal = null; anim = 0; wait = Util.Rand(0.6f, 2); return; }
            X = nx; Y = ny;
            anim += dt * (4 + pace * 0.08f);
            Face = Math.Abs(gx) > Math.Abs(gy) ? (gx > 0 ? Dir.Right : Dir.Left) : (gy > 0 ? Dir.Down : Dir.Up);
            return;
        }
        wait -= dt;
        if (wait > 0) return;
        wait = Util.Rand(1.5f, 5);
        if (Roam < 1 || sleepy) { Face = Home; return; }
        bool home = MathF.Abs(X - HomeX) + MathF.Abs(Y - HomeY) < 3;
        if (Jobs.ContainsKey(Key))
        {
            // back to work, and stay at it for a while
            if (home && Face != Home) { Face = Home; wait = Util.Rand(12, 26); return; }
            if (!home && Util.Chance(0.6) && Clear(s, new Vector2(HomeX, HomeY))) { goal = new Vector2(HomeX, HomeY); return; }
        }
        if (Util.Chance(0.3)) { Face = (Dir)Util.RandI(0, 3); return; }
        // a short stroll that stays near home and never crosses anything solid
        for (int tries = 0; tries < 6; tries++)
        {
            float a = Util.Rand(0, 6.28f), r = Util.Rand(0.3f, 1) * Roam;
            var to = new Vector2(HomeX + MathF.Cos(a) * r, HomeY + MathF.Sin(a) * r);
            if (Vector2.Distance(to, new Vector2(X, Y)) >= 14 && Clear(s, to)) { goal = to; return; }
        }
    }

    bool Clear(Session s, Vector2 to)
    {
        float len = Vector2.Distance(to, new Vector2(X, Y));
        for (float k = 8; k <= len + 4; k += 6)
        {
            var q = Vector2.Lerp(new Vector2(X, Y), to, Math.Min(1, k / Math.Max(1, len)));
            if (s.W.Collides(new Rectangle((int)q.X - 5, (int)q.Y - 4, 10, 5), false, this)) return false;
        }
        return true;
    }

    /// <summary>At their spot with nobody to talk to, so their hands are busy.</summary>
    bool Busy => !Walking && !met && Face == Home && MathF.Abs(X - HomeX) + MathF.Abs(Y - HomeY) < 3 && Jobs.ContainsKey(Key);

    static bool near0(float d2) => d2 < 120 * 120;

    public override void DrawShadow(float cx, float cy)
    {
        if (!Visible) return;
        Raylib.DrawEllipse((int)(X - cx), (int)(Y - cy), 7, 2.5f, new Color(20, 30, 40, 70));
    }

    public override void Draw(float cx, float cy, float t)
    {
        if (!Visible) return;
        int frame = goal != null ? 1 + (int)(anim * 1.5f) % 4 : (t * 0.8f + HomeX * 0.013f) % 2 < 0.9f ? 5 : 0;
        int up = (int)Lift;
        float x = (int)(X - cx), y = (int)(Y - cy) - up;
        
        if (Key == "tobias" && !Walking && Face == Home) DrawTobiasRod(x, y, t);
        if (Busy)
        {
            var (a, b, beat, tool) = Jobs[Key];
            bool first = (t + HomeX * 0.013f) % (beat * 2) < beat;
            People.Draw(Look, Face, first ? a : b, x, y, kid: Small);
            if (tool != null) DrawTool(tool, x, y, first, t);
            return;
        }
        People.Draw(Look, Face, frame, x, y, kid: Small);
    }

    /// <summary>A small thing in the hand that's working.</summary>
    void DrawTool(string tool, float x, float y, bool up, float t)
    {
        int d = Face == Dir.Left ? -1 : 1, hx = (int)x + 8 * d, hy = (int)y - (up ? 22 : 13);
        void Stick(int x0, int y0, int x1, int y1, string col) { Raylib.DrawLineEx(new(x0, y0 + 1), new(x1, y1 + 1), 3, Pal.Outline); Raylib.DrawLineEx(new(x0, y0), new(x1, y1), 1.4f, Pal.Hex(col)); }
        void Lump(int x0, int y0, int w, int h, string col) { Raylib.DrawRectangle(x0 - 1, y0 - 1, w + 2, h + 2, Pal.Outline); Raylib.DrawRectangle(x0, y0, w, h, Pal.Hex(col)); Raylib.DrawRectangle(x0, y0, w, 1, Pal.Mix(Pal.Hex(col), Color.White, 0.4f)); }
        switch (tool)
        {
            case "hammer":
                Stick(hx, hy, hx + 3 * d, hy - 6, "8a5a34"); Lump(hx + 3 * d - 3, hy - 9, 7, 4, "9aa4b4");
                if (!up) for (int i = 0; i < 4; i++) { float a = i * 1.3f + (int)(t * 12); Raylib.DrawRectangle((int)(hx + 4 * d + MathF.Cos(a) * 7), (int)(hy + 2 + MathF.Sin(a) * 4), 1, 1, Pal.Hex("ffd050")); }
                break;
            case "brush": Stick(hx, hy, hx + 4 * d, hy - 4, "c89a58"); Raylib.DrawRectangle(hx + 4 * d, hy - 6, 2, 2, Pal.HSV((int)(t / 3) * 0.21f % 1, 0.6f, 0.95f)); break;
            case "hoe": Stick(hx - 2 * d, hy - 6, hx + 8 * d, hy + 8, "a8784a"); Lump(hx + 8 * d - 2, hy + 7, 5, 2, "8a94a4"); break;
            case "wrench": Stick(hx, hy, hx + 5 * d, hy - 3, "a0aab8"); Lump(hx + 5 * d - 1, hy - 5, 3, 3, "c8d0dc"); break;
            case "shaker": Lump(hx - 2, hy - 7, 5, 8, "d8e0e8"); Raylib.DrawRectangle(hx - 1, hy - 9, 3, 2, Pal.Hex("a0aab8")); break;
            case "fan": Lump(hx - 3, hy - 6, 7, 5, "e8c078"); break;
            case "can":
                Lump(hx - 2, hy - 4, 6, 5, "6ab0a0");
                for (int i = 0; i < 3 && !up; i++) Raylib.DrawRectangle(hx + (6 + i) * d, hy + (int)((t * 16 + i * 4) % 9), 1, 2, Pal.Hex("a8e0ff"));
                break;
            case "ladle": Stick(hx - 2 * d, hy - 4, hx + 2 * d, hy + 8, "c89a58"); break;
            case "pot": Lump(hx - 3, hy - 3, 7, 5, "c86a50"); Raylib.DrawRectangle(hx + 4 * d, hy - 2, 2, 1, Pal.Hex("c86a50")); if (up) Raylib.DrawRectangle(hx + 1, hy - 7 - (int)(t * 5) % 4, 1, 2, new Color(255, 255, 255, 150)); break;
            case "book": Lump((int)x - 4, (int)y - 15, 9, 5, "5a6ab0"); Raylib.DrawRectangle((int)x - 3, (int)y - 15, 3, 3, Pal.Paper); Raylib.DrawRectangle((int)x + 1, (int)y - 15, 3, 3, Pal.Paper); break;
            case "rod": Stick((int)x + 5 * d, (int)y - 8, (int)x + 18 * d, (int)y - 19 + (MathF.Sin(t * 1.4f) > 0 ? 1 : 0), "a8784a"); Raylib.DrawLine((int)x + 18 * d, (int)y - 19, (int)x + 22 * d, (int)y + 4, new Color(236, 236, 220, 200)); Raylib.DrawRectangle((int)x + 22 * d - 1, (int)y + 3, 3, 2, Pal.Red); break;
        }
    }

    static void DrawTobiasRod(float x, float y, float t)
    {
        var a = new Vector2(x - 6, y - 12); var b = new Vector2(x - 21, y - 23 + (int)(MathF.Sin(t * 1.3f) * 1.4f)); var c = new Vector2(x - 28, y + 5 + (MathF.Sin(t * 2.1f) > 0 ? 1 : 0));
        Raylib.DrawLineV(a + new Vector2(0, 1), b + new Vector2(0, 1), Pal.Outline);
        Raylib.DrawLineV(a, b, Pal.Hex("a8784a"));
        Raylib.DrawLineV(b, c, new Color(236, 236, 220, 220));
        Raylib.DrawRectangle((int)c.X - 1, (int)c.Y - 1, 3, 2, Pal.Red); Raylib.DrawRectangle((int)c.X - 1, (int)c.Y + 1, 3, 1, Color.White);
    }
}

/// <summary>Small animals. They mind their own business until you come too close.</summary>
public sealed class Critter : Entity
{
    public string Kind;
    public bool Gone;            // flown off or dug in; comes back later
    public float HomeX, HomeY;
    float vx, vy, wait, anim, z, vz, away;
    bool right, scared;
    string mood = "rest";        // rest, walk, flee, fly

    public Critter(string kind, float x, float y) { Kind = kind; X = HomeX = x; Y = HomeY = y; wait = Util.Hash01((int)x, (int)y, 8) * 4; right = wait > 2; }

    (float walk, float run, float fear, float roam) Ways => Kind switch
    {
        "chicken" => (12, 62, 22, 44), "crab" => (20, 84, 40, 36), "frog" => (0, 0, 30, 44), "penguin" => (13, 40, 0, 70),
        "gull" => (9, 0, 44, 30), "bunny" => (0, 0, 54, 60), "lizard" => (22, 90, 40, 40), _ => (10, 40, 20, 40),
    };

    public void Scare(float fromX, float fromY) { var d = new Vector2(X - fromX, Y - fromY); Flee(d.LengthSquared() < 1 ? Vector2.UnitX : Vector2.Normalize(d)); }

    void Flee(Vector2 dir)
    {
        if (mood == "fly") return;
        if (Kind == "gull") { mood = "fly"; vx = dir.X * 70 + (dir.X >= 0 ? 25 : -25); vy = -30 + dir.Y * 20; vz = 46; right = vx > 0; Snd.PlayVar("gull", 0.12f, 0.5f); return; }
        float run = Ways.run;
        if (Kind is "frog" or "bunny") { if (z <= 0) Leap(dir, Kind == "bunny" ? 74 : 54); return; }
        if (!scared && Kind == "chicken") { Snd.PlayVar("cluck", 0.15f, 0.6f); }
        mood = "flee"; wait = Util.Rand(0.5f, 1); vx = dir.X * run; vy = dir.Y * run * (Kind == "crab" ? 0.3f : 1);
        if (Kind == "crab" && MathF.Abs(vx) < run * 0.5f) vx = run * (vx < 0 ? -1 : 1);
        scared = true;
    }

    void Leap(Vector2 dir, float speed)
    {
        mood = "walk"; vx = dir.X * speed; vy = dir.Y * speed * 0.8f; vz = Kind == "bunny" ? 52 : 62; z = 0.01f;
        if (MathF.Abs(vx) > 4) right = vx > 0;
    }

    public void Update(Session s, float dt)
    {
        float px = s.Pl.X, py = s.Pl.Y, dx = X - px, dy = Y - py, d2 = dx * dx + dy * dy;
        if (Gone)
        {
            away -= dt;
            if (away <= 0 && Vector2.DistanceSquared(new(px, py), new(HomeX, HomeY)) > 120 * 120) { Gone = false; X = HomeX; Y = HomeY; z = 0; mood = "rest"; wait = 2; }
            return;
        }
        if (d2 > 480 * 480) return;
        anim += dt;
        var ways = Ways;
        if (mood == "fly")
        {
            X += vx * dt; Y += vy * dt; z += vz * dt; vz *= MathF.Exp(-0.5f * dt);
            if (d2 > 330 * 330) { Gone = true; away = Util.Rand(12, 30); }
            return;
        }
        // frogs and bunnies move in leaps
        if (z > 0)
        {
            z += vz * dt; vz -= 260 * dt;
            Step(s, dt);
            if (z <= 0)
            {
                z = 0; mood = "rest"; wait = scared ? 0.05f : Util.Rand(0.8f, 4); scared = false;
                if (Kind == "frog" && s.W.SwimmablePx(X, Y)) { s.Parts.Add(new Particle { X = X, Y = Y, Life = 0.4f, Max = 0.4f, C = new Color(200, 225, 240, 255), Kind = "ring" }); Snd.PlayVar("nibble", 0.2f, 0.3f); }
            }
            return;
        }
        bool wantsFish = Kind == "penguin" && s.HeldFish != null && d2 < 130 * 130;
        bool close = !s.InBoat && d2 < ways.fear * ways.fear && (s.Pl.Moving || d2 < 12 * 12);
        if (close) { Flee(d2 < 1 ? Vector2.UnitX : Vector2.Normalize(new Vector2(dx, dy))); }
        else if (wantsFish)
        {
            // penguins waddle after anyone carrying a fish
            if (d2 > 20 * 20) { mood = "walk"; var to = Vector2.Normalize(new Vector2(-dx, -dy)); vx = to.X * 34; vy = to.Y * 34; wait = 0.2f; }
            else { mood = "rest"; wait = 0.3f; right = dx < 0; if (Util.Chance(dt * 0.6)) vz = 0; }
        }
        wait -= dt;
        if (mood is "walk" or "flee")
        {
            if (!Step(s, dt) || wait <= 0) { mood = "rest"; scared = false; wait = Util.Rand(0.6f, 3.5f); }
            if (MathF.Abs(vx) > 3) right = vx > 0;
            return;
        }
        if (wait > 0) return;
        var home = new Vector2(HomeX - X, HomeY - Y);
        float a = home.Length() > ways.roam ? MathF.Atan2(home.Y, home.X) + Util.Rand(-0.5f, 0.5f) : Util.Rand(0, 6.28f);
        if (Kind is "frog" or "bunny")
        {
            if (Kind == "frog" && Util.Chance(0.25) && d2 < 150 * 150) Snd.PlayVar("croak", 0.15f, 0.25f);
            Leap(new Vector2(MathF.Cos(a), MathF.Sin(a)), Util.Rand(22, 44));
            wait = 1;
            return;
        }
        if (Util.Chance(0.35)) { wait = Util.Rand(1, 3); return; }
        mood = "walk"; wait = Util.Rand(0.6f, 2);
        vx = MathF.Cos(a) * ways.walk; vy = MathF.Sin(a) * ways.walk * (Kind == "crab" ? 0.25f : 1);
        if (Kind == "crab") vx = ways.walk * (vx < 0 ? -1 : 1);
    }

    bool Step(Session s, float dt)
    {
        float nx = X + vx * dt, ny = Y + vy * dt;
        if (s.W.Collides(new Rectangle((int)nx - 4, (int)ny - 3, 8, 4), Kind is "frog" or "penguin")) { vx = -vx * 0.5f; vy = -vy * 0.5f; return false; }
        X = nx; Y = ny;
        return true;
    }

    public override void DrawShadow(float cx, float cy)
    {
        if (Gone) return;
        float k = Math.Clamp(1 - z / 60, 0.25f, 1);
        Raylib.DrawEllipse((int)(X - cx), (int)(Y - cy), 4.5f * k, 1.6f * k, new Color(20, 30, 40, (int)(64 * k)));
    }

    public override void Draw(float cx, float cy, float t)
    {
        if (Gone) return;
        var f = Art.Anim["c_" + Kind];
        int i = Kind switch
        {
            "gull" => mood == "fly" ? 1 + (int)(anim * 7) % 2 : 0,
            "frog" or "bunny" => z > 0 ? 1 : 0,
            "chicken" => mood == "rest" ? ((anim * 0.9f + HomeX) % 2.4f < 0.5f ? 1 : 0) : (int)(anim * (mood == "flee" ? 14 : 7)) % 2 * 2,
            _ => mood == "rest" ? 0 : (int)(anim * (mood == "flee" ? 14 : 7)) % 2,
        };
        var tex = f[Math.Min(i, f.Length - 1)];
        int wob = Kind == "penguin" && mood == "walk" && (int)(anim * 7) % 2 == 0 ? 1 : 0;
        Raylib.DrawTextureRec(tex, new Rectangle(0, 0, right ? tex.Width : -tex.Width, tex.Height), new Vector2((int)(X - tex.Width / 2 - cx), (int)(Y - tex.Height + 2 - z - cy) - wob), Color.White);
    }
}

public sealed partial class World
{
    public readonly List<Critter> Critters = new();

    void PlaceCritters()
    {
        var r = new Random(314);
        var spots = new Dictionary<(string, byte), List<Vector2>>();
        for (int y = 2; y < SeaH - 2; y++)
            for (int x = 2; x < W - 2; x++)
            {
                if (!IsLand(x, y) || !Flat(x, y) || Collides(new Rectangle(x * TS + 3, y * TS + 5, 10, 8))) continue;
                var k = (RegionAt(x, y), T[I(x, y)]);
                if (!spots.TryGetValue(k, out var l)) spots[k] = l = new();
                l.Add(new Vector2(x * TS + 8, y * TS + 10));
            }
        void Add(string kind, int n, string region, byte tile, Func<Vector2, bool> where = null)
        {
            if (!spots.TryGetValue((region, tile), out var l)) return;
            var ok = where == null ? l : l.Where(where).ToList();
            for (int i = 0; i < n && ok.Count > 0; i++) { var p = ok[r.Next(ok.Count)]; Critters.Add(new Critter(kind, p.X, p.Y)); }
        }
        bool Near(Vector2 p, byte tile, int d) { int tx = (int)(p.X / TS), ty = (int)(p.Y / TS); for (int dy = -d; dy <= d; dy++) for (int dx = -d; dx <= d; dx++) if (At(tx + dx, ty + dy) == tile) return true; return false; }
        Add("chicken", 5, "willow", Tl.Grass, p => p.X > 266 * 16 && p.Y > 218 * 16);
        Add("bunny", 5, "willow", Tl.Grass, p => p.Y < 205 * 16); Add("bunny", 2, "coral", Tl.Tropic);
        Add("frog", 4, "willow", Tl.Grass, p => Near(p, Tl.Pond, 2)); Add("frog", 8, "marsh", Tl.Mud, p => Near(p, Tl.MarshW, 2)); Add("frog", 3, "marsh", Tl.Moss);
        Add("crab", 3, "willow", Tl.Sand); Add("crab", 7, "coral", Tl.WhiteSand); Add("crab", 1, "duck", Tl.Sand);
        Add("gull", 4, "willow", Tl.Sand); Add("gull", 4, "coral", Tl.WhiteSand); Add("gull", 1, "gnome", Tl.Sand);
        Add("penguin", 9, "frost", Tl.Snow, p => p.Y > 74 * 16);
        Add("bunny", 5, "lantern", Tl.Blossom); Add("frog", 4, "lantern", Tl.Blossom); Add("frog", 5, "hollow", Tl.Gloom); Add("crab", 5, "thalassa", Tl.WhiteSand); Add("gull", 4, "thalassa", Tl.WhiteSand); Add("gull", 3, "lantern", Tl.Sand);
        Add("lizard", 7, "ember", Tl.Rock); Add("bunny", 4, "starfall", Tl.StarSand);
    }
}

public static partial class Art
{
    static void BuildCritters()
    {
        Texture2D[] Set(Dictionary<char, Color> pal, params string[][] frames) => frames.Select(f => Canvas.FromRows(f, pal).Pad(1).Outlined(Pal.Outline).ToTexture()).ToArray();
        Dictionary<char, Color> P(params (char c, string hex)[] cs) => cs.ToDictionary(c => c.c, c => Pal.Hex(c.hex));
        Anim["c_chicken"] = Set(P(('w', "fffaf0"), ('W', "e0d4c0"), ('r', "e04a4a"), ('e', "2b2135"), ('y', "ffb030")),
            new[] { "......r.", ".....ww.", "w....wey", "ww..www.", ".wwwwww.", ".wwWWww.", "..WWWW..", "...y.y.." },
            new[] { "........", "........", "w.......", "ww..ww..", ".wwwwwr.", ".wwWWwwe", "..WWWW.y", "...y.y.." },
            new[] { "......r.", ".....ww.", "w....wey", "ww..www.", ".wwwwww.", ".wwWWww.", "..WWWW..", "..y...y." });
        Anim["c_crab"] = Set(P(('c', "ff8a5a"), ('o', "e8603a"), ('e', "2b2135")),
            new[] { "c......c", "cc.ee.cc", ".cooooc.", "..oooo..", ".o.oo.o." }, new[] { "........", "ccceeccc", "c.oooo.c", "..oooo..", "o.o..o.o" });
        Anim["c_frog"] = Set(P(('e', "2b2135"), ('g', "7ac85a"), ('G', "b8e888")),
            new[] { ".e..e..", "ggggggg", "gGGGGgg", "gg.gg.g" }, new[] { ".e..e..", "ggggggg", "gGGGGgg", "g.....g", "g......" });
        Anim["c_penguin"] = Set(P(('d', "3a4460"), ('w', "fdfdff"), ('e', "2b2135"), ('y', "ffb030")),
            new[] { "..ddd..", ".ddddd.", ".dwewe.", ".dwwyyy", "ddwwwwd", "ddwwwwd", "ddwwwwd", ".dwwww.", "..yy.yy" }, new[] { "..ddd..", ".ddddd.", ".dwewe.", ".dwwyyy", "ddwwwwd", "ddwwwwd", "ddwwwwd", ".dwwww.", ".yy.yy." });
        Anim["c_gull"] = Set(P(('w', "fffdf8"), ('g', "a8b4c4"), ('e', "2b2135"), ('y', "ffb030")),
            new[] { "....ww..", "....wey.", "g..www..", "ggggww..", ".gwww...", "...y.y.." },
            new[] { "g.......g", "gg.....gg", ".ggg.ggg.", "..gwwwg..", "...wwwwey" }, new[] { ".........", "...www...", "..gwwwwey", ".ggg.ggg.", "gg.....gg" });
        Anim["c_bunny"] = Set(P(('w', "d8c0a0"), ('W', "f8f0e4"), ('e', "2b2135"), ('p', "f0a0a0")),
            new[] { ".....w.w", ".....w.w", ".....www", ".....wew", ".wwwwwwp", "Wwwwwww.", ".ww.www." }, new[] { "....w.w.", "....www.", ".....wew", "..wwwwwp", "Wwwwwww.", "ww....ww" });
        Anim["c_lizard"] = Set(P(('o', "f07a3a"), ('y', "ffc850"), ('e', "2b2135")),
            new[] { ".......oo.", "o...ooooeo", "oo.oyyyoo.", ".ooo.oo...", "...o..o..." }, new[] { ".......oo.", "....ooooeo", "oo.oyyyoo.", "oooo.oo...", "..o....o.." });
        // the dolphin, at five angles of its leap
        var d = new Canvas(30, 30);
        d.Ellipse(15, 15, 9.5f, 3.6f, Pal.Hex("6a94b8")); d.Ellipse(15, 17, 8, 2, Pal.Hex("d4e6f0")); d.Rect(23, 15, 4, 2, Pal.Hex("6a94b8"));
        d.Poly(new[] { (13f, 12f), (17f, 12f), (12f, 7.5f) }, Pal.Hex("54799c")); d.Poly(new[] { (7f, 15f), (1f, 11f), (3f, 15f), (1f, 19f) }, Pal.Hex("54799c")); d.Set(22, 14, Pal.Outline);
        Anim["dolphin"] = new[] { -45, -22, 0, 22, 45 }.Select(deg =>
        {
            var o = new Canvas(32, 32); float a = deg * MathF.PI / 180, c = MathF.Cos(a), s = MathF.Sin(a);
            for (int y = 0; y < 32; y++) for (int x = 0; x < 32; x++) { float dx = x - 16, dy = y - 16; o.Set(x, y, d.Get((int)MathF.Round(dx * c + dy * s + 15), (int)MathF.Round(-dx * s + dy * c + 15))); }
            return o.Outlined(Pal.Outline).ToTexture();
        }).ToArray();
        var wh = new Canvas(64, 24);
        wh.Ellipse(30, 22, 26, 13, Pal.Hex("3a5478")); wh.Ellipse(30, 25, 25, 11, Pal.Hex("46648c")); wh.Rect(0, 19, 64, 5, Pal.Clear);
        for (int i = 0; i < 9; i++) wh.Set(14 + i * 3, 14 + i % 3, Pal.Hex("5a7ca4"));
        T["whale"] = wh.Outlined(Pal.Outline).ToTexture();
        T["fluke"] = Canvas.FromRows(new[] { "bb........bb", "bbbb....bbbb", ".bbbbbbbbbb.", "...bbbbbb...", "....bbbb....", "....bbbb....", "....bbbb...." }, P(('b', "3a5478"))).Pad(1).Outlined(Pal.Outline).ToTexture();
        T["goal"] = Canvas.FromRows(new[] {
            "wwwwwwwwwwwwwwwwwwwwwwwwwwwwwwwwwwwwww", "wrrrrrrwwwwwwrrrrrrwwwwwwrrrrrrwwwwwww",
            "ww.n.n.n.n.n.n.n.n.n.n.n.n.n.n.n.n.nww", "wwn.n.n.n.n.n.n.n.n.n.n.n.n.n.n.n.n.ww", "ww.n.n.n.n.n.n.n.n.n.n.n.n.n.n.n.n.nww", "wwn.n.n.n.n.n.n.n.n.n.n.n.n.n.n.n.n.ww",
            "ww.n.n.n.n.n.n.n.n.n.n.n.n.n.n.n.n.nww", "wwn.n.n.n.n.n.n.n.n.n.n.n.n.n.n.n.n.ww", "ww.n.n.n.n.n.n.n.n.n.n.n.n.n.n.n.n.nww", "wwn.n.n.n.n.n.n.n.n.n.n.n.n.n.n.n.n.ww",
            "ww.n.n.n.n.n.n.n.n.n.n.n.n.n.n.n.n.nww", "wwn.n.n.n.n.n.n.n.n.n.n.n.n.n.n.n.n.ww", "ww..................................ww", "ww..................................ww", "ww..................................ww", "ww..................................ww", "ww..................................ww",
        }, new() { ['w'] = Pal.Hex("fffdf4"), ['r'] = Pal.Hex("e86050"), ['n'] = new Color(255, 255, 255, 120) }).Pad(1).Outlined(Pal.Outline).ToTexture();
        T["board"] = Canvas.FromRows(new[] {
            "rrrrrrrrrrrrrrrrrrrrrrrr", ".rrrrrrrrrrrrrrrrrrrrrr.", ".wbbbbbbbbbbbbbbbbbbbbw.", ".wbppppbbggggbbbppppbbw.", ".wbpkkpbbgyygbbbpkkpbbw.", ".wbppppbbgyygbbbpkkpbbw.", ".wbpkkpbbggggbbbppppbbw.", ".wbppppbbbbbbbbbbbbbbbw.", ".wbbbbbbpppppppbbcccbbw.",
            ".wbcccbbpkkkkkpbbcccbbw.", ".wbcccbbpppppppbbbbbbbw.", ".wbbbbbbbbbbbbbbbbbbbbw.", ".wwwwwwwwwwwwwwwwwwwwww.", "..ww................ww..", "..ww................ww..", "..ww................ww..",
        }, P(('r', "b0503e"), ('w', "7a5034"), ('b', "b8804a"), ('p', "fbf1da"), ('k', "8a8a98"), ('g', "a9c9a0"), ('y', "ffd050"), ('c', "e8a0a0"))).Pad(1).Outlined(Pal.Outline).ToTexture();
        T["easel"] = Canvas.FromRows(new[] { "......w.....", ".ffffffffff.", ".fssssssssf.", ".fssssysssf.", ".fsggssssgf.", ".fggggggggf.", ".fbbbbbbbbf.", ".ffffffffff.", "...w.w..w...", "...w.w..w...", "..w..w...w..", "..w.......w.", }, P(('w', "9a6a3e"), ('f', "c89a62"), ('s', "a8e0f0"), ('y', "ffd050"), ('g', "7ab85a"), ('b', "5aa8d0"))).Pad(1).Outlined(Pal.Outline).ToTexture();
        // faces and things people think about
        void Ic(string name, Action<Canvas> draw) { var c = new Canvas(12, 12); draw(c); Icons[name] = c.Outlined(Pal.Outline).ToTexture(); }
        void Face(string name, string mouth, string eyes, string col = "ffd858") => Ic(name, c =>
        {
            c.Circle(6, 6, 4.6f, Pal.Hex(col)); var k = Pal.Outline;
            switch (eyes) { case "dot": c.Rect(4, 4, 1, 2, k); c.Rect(7, 4, 1, 2, k); break; case "happy": c.Set(3, 5, k); c.Set(4, 4, k); c.Set(5, 5, k); c.Set(7, 5, k); c.Set(8, 4, k); c.Set(9, 5, k); break;
                case "cross": c.Set(3, 3, k); c.Set(4, 4, k); c.Set(8, 3, k); c.Set(7, 4, k); c.Set(4, 5, k); c.Set(7, 5, k); break; }
            switch (mouth) { case "smile": c.Set(4, 7, k); c.Rect(5, 8, 2, 1, k); c.Set(7, 7, k); break; case "open": c.Rect(4, 7, 4, 2, k); c.Rect(5, 8, 2, 1, Pal.Hex("ff6a6a")); break; case "o": c.Rect(5, 7, 2, 2, k); break; case "flat": c.Rect(4, 8, 4, 1, k); break; }
        });
        Face("smile", "smile", "dot"); Face("laugh", "open", "happy"); Face("wow", "o", "dot"); Face("angry", "flat", "cross", "ff7a5a");
        Ic("wave", c => { c.Rect(3, 6, 6, 5, Pal.Hex("f6cfa8")); for (int x = 3; x < 9; x += 2) c.Rect(x, 2, 1, 5, Pal.Hex("f6cfa8")); c.Rect(9, 6, 1, 2, Pal.Hex("f6cfa8")); c.Set(1, 3, Color.White); c.Set(0, 5, Color.White); c.Set(11, 3, Color.White); });
        Ic("zzz", c => { var k = Pal.Hex("8ab0e8"); void Z(int x, int y, int n) { c.Rect(x, y, n, 1, k); c.Rect(x, y + n - 1, n, 1, k); for (int i = 0; i < n; i++) c.Set(x + n - 1 - i, y + i, k); } Z(1, 6, 5); Z(7, 1, 4); });
        Ic("dots", c => { for (int i = 0; i < 3; i++) c.Rect(2 + i * 3, 5, 2, 2, Pal.Hex("80604a")); });
        Ic("leaf", c => { c.Ellipse(6, 6, 4.6f, 2.8f, Pal.Hex("7ac85a")); c.Line(1, 8, 10, 4, Pal.Hex("4a8a3a")); });
        Ic("fire", c => { c.Poly(new[] { (6f, 0f), (10f, 7f), (8f, 11f), (4f, 11f), (2f, 7f) }, Pal.Hex("ff7a2a")); c.Poly(new[] { (6f, 5f), (8f, 9f), (6f, 11f), (4f, 9f) }, Pal.Hex("ffd050")); });
        Ic("snow", c => { var k = Pal.Hex("c8ecff"); c.Line(6, 1, 6, 11, k); c.Line(1, 6, 11, 6, k); c.Line(2, 2, 10, 10, k); c.Line(10, 2, 2, 10, k); });
        Ic("cloud_sun", c => { c.Circle(6, 7, 4, Pal.Hex("ff9a4a")); c.Rect(0, 8, 12, 4, Pal.Clear); c.Rect(1, 8, 10, 1, Pal.Hex("e86a4a")); c.Rect(3, 10, 6, 1, Pal.Hex("e86a4a")); c.Set(6, 1, Pal.Gold); c.Set(1, 4, Pal.Gold); c.Set(11, 4, Pal.Gold); });
        Ic("full", c => { c.Circle(6, 8, 3.8f, Pal.Hex("e06050")); c.Rect(4, 3, 4, 3, Pal.Hex("9a6a3e")); });
        Ic("bag_up", c => { c.Circle(5, 8, 3.8f, Pal.Hex("b9844f")); c.Rect(3, 3, 4, 3, Pal.Hex("9a6a3e")); c.Poly(new[] { (9.5f, 0f), (12f, 4f), (7f, 4f) }, Pal.Hex("78c86e")); c.Rect(9, 4, 2, 4, Pal.Hex("78c86e")); });
        Ic("door", c => { c.Rect(3, 1, 6, 10, Pal.Hex("9a6a3e")); c.Rect(4, 2, 4, 8, Pal.Hex("b8804a")); c.Set(7, 6, Pal.Gold); });
        Ic("x", c => { c.Line(3, 3, 9, 9, Pal.Hex("e06050"), 2); c.Line(9, 3, 3, 9, Pal.Hex("e06050"), 2); });
        Ic("up", c => { c.Poly(new[] { (6f, 1f), (11f, 6f), (1f, 6f) }, Pal.Hex("78c86e")); c.Rect(4, 6, 4, 5, Pal.Hex("78c86e")); });
        Ic("muscle", c => { c.Circle(4, 8, 3, Pal.Hex("eab48a")); c.Rect(5, 6, 5, 4, Pal.Hex("eab48a")); c.Rect(8, 2, 3, 6, Pal.Hex("eab48a")); });
        Ic("boot", c => { c.Rect(3, 1, 4, 7, Pal.Hex("a8683a")); c.Rect(3, 7, 8, 3, Pal.Hex("a8683a")); c.Rect(3, 10, 8, 1, Pal.Hex("5a3a24")); });
        Ic("reel", c => { c.Circle(5, 6, 4, Pal.Hex("8a8a98")); c.Circle(5, 6, 1.8f, Pal.Hex("d8d8e4")); c.Rect(8, 5, 4, 2, Pal.Hex("a8784a")); });
        Ic("clover", c => { var g = Pal.Hex("6ac05a"); c.Circle(4, 4, 2.1f, g); c.Circle(8, 4, 2.1f, g); c.Circle(4, 8, 2.1f, g); c.Circle(8, 8, 2.1f, g); c.Line(6, 6, 7, 11, Pal.Hex("4a8a3a")); });
        Ic("wheel", c => { c.Circle(6, 6, 4.6f, Pal.Hex("b8804a")); c.Circle(6, 6, 3, Pal.Clear); c.Line(6, 0, 6, 11, Pal.Hex("8a5a34")); c.Line(0, 6, 11, 6, Pal.Hex("8a5a34")); c.Circle(6, 6, 1.2f, Pal.Gold); });
        Ic("pan", c => { c.Ellipse(5, 7, 4.5f, 2.6f, Pal.Hex("4a4a58")); c.Rect(8, 6, 4, 2, Pal.Hex("8a5a34")); c.Ellipse(5, 6, 2.6f, 1.3f, Pal.Hex("ffb070")); });
        Ic("wifi", c => { for (int i = 0; i < 3; i++) c.Rect(2 + i * 3, 8 - i * 3, 2, 3 + i * 3, i == 2 ? Pal.Red : Color.White); });
        Ic("ball", c => { c.Circle(6, 6, 4.8f, Color.White); c.Poly(new[] { (6f, 6f), (2f, 2f), (6f, 1f) }, Pal.Hex("e86050")); c.Poly(new[] { (6f, 6f), (11f, 5f), (9f, 10f) }, Pal.Hex("5aa8e0")); c.Poly(new[] { (6f, 6f), (2f, 9f), (1f, 5f) }, Pal.Hex("ffd050")); });
        Ic("brew", c => { c.Circle(6, 8, 3.6f, Pal.Hex("60b870")); c.Rect(5, 1, 3, 4, Pal.Hex("c8e8d8")); c.Rect(4, 1, 5, 1, Pal.Hex("a8784a")); c.Set(5, 7, Pal.Hex("c8ffc8")); c.Set(7, 9, Pal.Hex("c8ffc8")); c.Set(4, 9, Pal.Hex("c8ffc8")); });
        Ic("goldbrew", c => { c.Circle(6, 8, 3.6f, Pal.Hex("ffc83c")); c.Rect(5, 1, 3, 4, Pal.Hex("fff0c8")); c.Rect(4, 1, 5, 1, Pal.Hex("a8784a")); c.Set(5, 7, Color.White); c.Set(5, 6, Color.White); });
        Ic("treasure", c => { c.Rect(1, 2, 10, 9, Pal.Hex("e8cc90")); c.Rect(1, 2, 2, 2, Pal.Clear); c.Rect(9, 9, 2, 2, Pal.Clear); c.Line(2, 9, 4, 7, Pal.Hex("8a5a3a")); for (int i = -1; i <= 2; i++) { c.Set(6 + i, 5 + i, Pal.Hex("d0302a")); c.Set(7 - i, 5 + i, Pal.Hex("d0302a")); } });
        Ic("shirt", c => { c.Rect(3, 2, 6, 9, Pal.Hex("5ab0d0")); c.Rect(1, 2, 2, 4, Pal.Hex("4a98b8")); c.Rect(9, 2, 2, 4, Pal.Hex("4a98b8")); c.Rect(5, 2, 2, 1, Pal.Hex("f6cfa8")); c.Rect(3, 6, 6, 1, Color.White); });
        Ic("rocket", c => { c.Line(3, 11, 5, 6, Pal.Hex("a8784a")); c.Rect(4, 3, 4, 6, Pal.Hex("e86050")); c.Poly(new[] { (6f, 0f), (9f, 3f), (3f, 3f) }, Pal.Gold); c.Rect(4, 5, 4, 1, Color.White); });
        Ic("flag", c => { c.Line(2, 1, 2, 11, Pal.Hex("8a5a34")); for (int y = 0; y < 3; y++) for (int x = 0; x < 4; x++) c.Rect(3 + x * 2, 1 + y * 2, 2, 2, (x + y) % 2 == 0 ? Color.White : Pal.Hex("3a3a4a")); });
        Ic("smoothie", c => { c.Poly(new[] { (3f, 4f), (9f, 4f), (8f, 11f), (4f, 11f) }, Pal.Hex("ff9a6a")); c.Rect(3, 4, 6, 2, Pal.Hex("ffd27a")); c.Line(7, 4, 9, 0, Pal.Hex("f4f0e8")); c.Circle(3, 3, 1.8f, Pal.Hex("ffe060")); });
        foreach (var (id, wood, band, mark) in new[] { ("wood", "b8804a", "7a4e2c", "e8c088"), ("iron", "9aa8ba", "566078", "e4ecf4"), ("gold", "f0b83c", "a86a20", "fff0a0"), ("star", "6a5ab8", "32286a", "d8f8ff") })
            Ic("crate_" + id, c => { c.Rect(1, 2, 10, 9, Pal.Hex(wood)); c.Rect(1, 2, 10, 2, Pal.Hex(band)); c.Rect(1, 9, 10, 2, Pal.Hex(band)); c.Rect(1, 2, 1, 9, Pal.Hex(band)); c.Rect(10, 2, 1, 9, Pal.Hex(band)); c.Rect(5, 5, 2, 3, Pal.Hex(mark)); c.Rect(4, 6, 4, 1, Pal.Hex(mark)); c.Line(2, 2, 5, 2, Pal.Hex(mark)); });
        Ic("ticket", c => { c.Rect(1, 3, 10, 6, Pal.Hex("ff7a9a")); c.Rect(1, 3, 10, 1, Pal.Hex("ffb0c4")); c.Set(1, 6, Pal.Clear); c.Set(10, 6, Pal.Clear); c.Line(8, 4, 8, 8, Pal.Hex("c84a70")); c.Rect(3, 5, 3, 2, Pal.Hex("fff0c8")); });
        Ic("ferry", c => { c.Poly(new[] { (0f, 7f), (12f, 7f), (10f, 11f), (2f, 11f) }, Pal.Hex("e8e4dc")); c.Rect(0, 7, 12, 1, Pal.Hex("e05a4a")); c.Rect(3, 4, 6, 3, Pal.Hex("f4f0e8")); c.Rect(4, 5, 1, 1, Pal.Hex("5ab0e0")); c.Rect(7, 5, 1, 1, Pal.Hex("5ab0e0")); c.Rect(6, 1, 2, 3, Pal.Hex("e05a4a")); });
        Ic("key", c => { var k = Pal.Hex("f2c063"); c.Circle(3.5f, 5.5f, 3, k); c.Circle(3.5f, 5.5f, 1.2f, Pal.Clear); c.Rect(6, 5, 6, 2, k); c.Rect(8, 7, 1, 2, k); c.Rect(10, 7, 2, 2, k); });
        Ic("lantern", c => { c.Rect(4, 0, 4, 1, Pal.Hex("8a6a4c")); c.Rect(3, 2, 6, 1, Pal.Hex("5a4a5a")); c.Rect(3, 3, 6, 6, Pal.Hex("ffcf74")); c.Rect(5, 4, 2, 4, Pal.Hex("fff6d8")); c.Rect(2, 9, 8, 2, Pal.Hex("5a4a5a")); c.Rect(5, 1, 2, 1, Pal.Hex("5a4a5a")); });
        Ic("gull", c => { var w = Color.White; c.Ellipse(5, 7, 4.2f, 2.4f, w); c.Circle(9, 4, 2.1f, w); c.Rect(0, 6, 5, 2, Pal.Hex("a8b4c4")); c.Rect(11, 4, 1, 1, Pal.Hex("f0a040")); c.Set(9, 3, Pal.Outline); c.Rect(4, 9, 1, 2, Pal.Hex("f0a040")); c.Rect(6, 9, 1, 2, Pal.Hex("f0a040")); });
        Ic("wind", c => { var k = Pal.Hex("c8ecff"); c.Line(1, 3, 8, 3, k); c.Line(8, 3, 9, 1, k); c.Line(0, 6, 10, 6, k); c.Line(2, 9, 7, 9, k); c.Line(7, 9, 8, 11, k); });
    }
}

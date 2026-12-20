using System.Numerics;
using Raylib_cs;

namespace Driftwood;

/// <summary>A lap around an island, marked with buoys.</summary>
public sealed class Course
{
    public string Id;
    public readonly List<Vector2> Gates = new();   // the first one is start and finish
    public float Length;
    public int Tier;

    /// <summary>Time to beat for bronze (1), silver (2) and gold (3).</summary>
    public float Par(int medal) => Length / ((medal switch { 3 => 190f, 2 => 140f, _ => 95f }) * (1 + Tier * 0.065f));   // later islands expect a faster boat
    public int Medal(float time) => time <= 0 ? 0 : time <= Par(3) ? 3 : time <= Par(2) ? 2 : time <= Par(1) ? 1 : 0;
    public int Prize(int medal) => new[] { 80, 140, 220, 300, 400, 520, 700, 900, 1300 }[Tier] * (medal switch { 3 => 5, 2 => 2, _ => 1 });
}

public sealed class Race
{
    public Course Course;
    public int Next = 1;
    public float T, PassT;
    public readonly List<(float x, float y, float h)> Trace = new();
    public List<(float x, float y, float h)> Ghost;
}

public sealed partial class Session
{
    public readonly List<Course> Courses = new();
    public Race Race;
    const float TraceStep = 0.2f;
    float raceRest;
    bool wantsRace;

    /// <summary>The race you could start from here, if the boat is at a starting buoy.</summary>
    public Course RaceHere => Race != null || !InBoat || raceRest > 0 ? null : Courses.FirstOrDefault(c => Vector2.DistanceSquared(new(Boat.X, Boat.Y), c.Gates[0]) < 48 * 48);
    public void AskRace() => wantsRace = true;

    /// <summary>Medals won on the old courses keep counting, so their prizes are never paid twice.</summary>
    static int OldMedal(string isle, float time, string ghost)
    {
        if (Unpack(ghost) is not { Count: > 3 } t) return time > 0 ? 1 : 0;
        float len = 0; for (int i = 1; i < t.Count; i++) len += Vector2.Distance(new(t[i].x, t[i].y), new(t[i - 1].x, t[i - 1].y));
        int tier = Math.Max(0, Array.IndexOf(new[] { "willow", "marsh", "coral", "lantern", "frost", "hollow", "ember", "starfall", "thalassa" }, isle));
        return new Course { Id = isle, Tier = tier, Length = len * 0.95f }.Medal(time);
    }

    void LayCourses()
    {
        string[] order = { "willow", "marsh", "coral", "lantern", "frost", "hollow", "ember", "starfall", "thalassa" };
        foreach (var d in W.Docks)
        {
            if (Array.IndexOf(order, d.Region) is var tier && tier < 0) continue;
            var isl = World.Islands.First(i => i.Id == d.Region);
            var mid = new Vector2(isl.Cx * 16, isl.Cy * 16);
            bool Free(Vector2 p) => p.X > 60 && p.Y > 60 && p.X < World.W * 16 - 60 && p.Y < World.SeaH * 16 - 60 && !W.BoatBlocked(new Rectangle(p.X - 22, p.Y - 18, 44, 36));
            bool Open(Vector2 a, Vector2 b) { float l = Vector2.Distance(a, b); for (float k = 0; k <= l; k += 8) { var p = Vector2.Lerp(a, b, k / l); if (W.BoatBlocked(Boat.Hull(p.X, p.Y))) return false; } return true; }
            // feel for the coast from the sea, all the way round
            Vector2? Buoy(float a, float push)
            {
                var dir = new Vector2(MathF.Cos(a), MathF.Sin(a));
                float far = -1;
                for (float r = Math.Max(isl.Rx, isl.Ry) * 16 + 330; r > 40; r -= 6)
                {
                    bool f = Free(mid + dir * r);
                    if (f) far = r; else if (far > 0) break;
                }
                if (far < 0) return null;
                for (float p = push; p >= 0; p -= 10) if (Free(mid + dir * (far + p))) return mid + dir * (far + p);
                return mid + dir * far;
            }
            // the start lies round the corner from the pier, where it is in nobody's way
            float a0 = MathF.Atan2(d.Moor.Y - mid.Y, d.Moor.X - mid.X) + (d.Region is "hollow" or "ember" or "frost" ? -1.9f : 1.9f);
            const int N = 12;
            for (float push = 26; push < 190; push += 32)
            {
                var g = Enumerable.Range(0, N).Select(i => Buoy(a0 + i * MathF.PI * 2 / N, push)).ToList();
                if (g.Any(p => p == null)) continue;
                var pts = g.Select(p => p.Value).ToList();
                if (!Enumerable.Range(0, N).All(i => Open(pts[i], pts[(i + 1) % N]))) continue;
                var c = new Course { Id = d.Region, Tier = tier };
                c.Gates.AddRange(pts);
                for (int i = 0; i < N; i++) c.Length += Vector2.Distance(pts[i], pts[(i + 1) % N]);
                Courses.Add(c);
                break;
            }
        }
        Courses.Sort((a, b) => a.Tier.CompareTo(b.Tier));
    }

    void UpdateRace(float dt)
    {
        raceRest = Math.Max(0, raceRest - dt);
        var at = new Vector2(Boat.X, Boat.Y);
        if (Race == null)
        {
            if (!InBoat || raceRest > 0 || Fish.Busy) { wantsRace = false; return; }
            foreach (var c in Courses)
                if (wantsRace && Vector2.DistanceSquared(at, c.Gates[0]) < 48 * 48)
                {
                    wantsRace = false;
                    if (LineT > 0) return;
                    if (FriendsAtStart(c)) LineUp(c, true); else StartRace(c);
                    return;
                }
            wantsRace = false;
            return;
        }
        var r = Race;
        r.T += dt; r.PassT = Math.Max(0, r.PassT - dt);
        if (r.T >= r.Trace.Count * TraceStep && r.Trace.Count < 1500) r.Trace.Add((Boat.X, Boat.Y, Boat.Heading));
        var gate = r.Course.Gates[r.Next % r.Course.Gates.Count];
        if (!InBoat || r.T > r.Course.Par(1) * 2 || Vector2.Distance(at, gate) > 620) { Race = null; raceRest = 2; Snd.Play("escape"); return; }
        if (Vector2.Distance(at, gate) > 44) return;
        Snd.Play("coin", 1 + r.Next * 0.05f);
        Burst(gate.X, gate.Y - 6, Pal.Gold, 10, 60);
        Boat.Wind = Math.Min(1, Boat.Wind + 0.2f);      // every gate gives some wind back
        r.PassT = 0.4f;
        if (++r.Next <= r.Course.Gates.Count) return;
        Finish(r);
    }

    void StartRace(Course c)
    {
        Race = new Race { Course = c, Ghost = Unpack(P.Ghosts.TryGetValue(c.Id, out var g) ? g : null) };
        Snd.Play("go");
        FloatAt("GO!", Boat.X, Boat.Y - 26, Pal.Green);
    }

    void Finish(Race r)
    {
        Race = null; raceRest = 4;
        TellFinish(r.Course, r.T);
        string key = "race_" + r.Course.Id;
        float best = Record(key);
        int had = (int)Math.Max(P.Stat("medal_" + r.Course.Id), r.Course.Medal(best)), got = r.Course.Medal(r.T);
        bool record = best <= 0 || r.T < best;
        if (record) { SetRecord(key, r.T); P.Ghosts[r.Course.Id] = Pack(r.Trace); }
        int coins = 0;
        for (int m = had + 1; m <= got; m++) coins += r.Course.Prize(m);
        FloatAt($"{r.T:0.0}s", Boat.X, Boat.Y - 26, record ? Pal.Gold : Pal.White);
        Snd.Play(got > 0 ? "tada" : "whistle");
        for (int i = 0; i < 30 && got > 0; i++)
            Parts.Add(new Particle { X = Boat.X, Y = Boat.Y - 12, Vx = Util.Rand(-70, 70), Vy = Util.Rand(-90, -20), G = 110, Life = Util.Rand(0.7f, 1.4f), Max = 1.4f, C = Pal.HSV(Util.Rand(0, 1), 0.55f, 1), Size = 2, Kind = "confetti" });
        if (coins > 0) { Earn(coins); AddXp(30 * got * (1 + r.Course.Tier)); }
        if (got > 0) P.AddStat("race_medals");
        if (got > 0) Toast($"{new[] { "", "Bronze", "Silver", "Gold" }[got]}  {r.T:0.0}s" + (record && best > 0 ? $"  (-{best - r.T:0.0}s)" : ""), Pal.Gold, "trophy");
        else Toast($"{r.T:0.0}s  (bronze: {r.Course.Par(1):0}s)", Pal.Paper, "clock");
    }

    /// <summary>Where the ghost of your best lap is right now.</summary>
    public (float x, float y, float h)? GhostNow()
    {
        if (Race?.Ghost == null) return null;
        float k = Race.T / TraceStep; int i = (int)k;
        if (i + 1 >= Race.Ghost.Count) return null;
        var (a, b) = (Race.Ghost[i], Race.Ghost[i + 1]);
        return (a.x + (b.x - a.x) * (k - i), a.y + (b.y - a.y) * (k - i), a.h);
    }

    static string Pack(List<(float x, float y, float h)> t)
    {
        var s = new short[t.Count * 3];
        for (int i = 0; i < t.Count; i++) { s[i * 3] = (short)t[i].x; s[i * 3 + 1] = (short)t[i].y; s[i * 3 + 2] = (short)(t[i].h * 1000); }
        var b = new byte[s.Length * 2];
        Buffer.BlockCopy(s, 0, b, 0, b.Length);
        return Convert.ToBase64String(b);
    }

    static List<(float x, float y, float h)> Unpack(string p)
    {
        if (string.IsNullOrEmpty(p)) return null;
        try
        {
            var b = Convert.FromBase64String(p);
            var s = new short[b.Length / 2];
            Buffer.BlockCopy(b, 0, s, 0, s.Length * 2);
            return Enumerable.Range(0, s.Length / 3).Select(i => ((float)s[i * 3], (float)s[i * 3 + 1], s[i * 3 + 2] / 1000f)).ToList();
        }
        catch { return null; }
    }

    // ------------------------------------------------------------------ drawing
    static void DrawBuoy(float x, float y, float t, Color c, bool flag)
    {
        y += MathF.Sin(t * 2.2f + x * 0.05f) * 1.2f;
        Raylib.DrawEllipse((int)x, (int)y + 2, 7, 3, new Color(16, 40, 70, 60));
        Raylib.DrawCircle((int)x, (int)y - 1, 5, Pal.Outline);
        Raylib.DrawCircle((int)x, (int)y - 1, 4, c);
        Raylib.DrawRectangle((int)x - 4, (int)y - 1, 8, 2, Color.White);
        Raylib.DrawRectangle((int)x - 1, (int)y - 16, 2, 12, Pal.Outline);
        for (int i = 0; i < 4; i++)
        {
            int wave = (int)(MathF.Sin(t * 5 - i + x) * 1.2f);
            for (int j = 0; j < 3; j++)
                Raylib.DrawRectangle((int)x + 1 + i * 2, (int)y - 16 + j * 2 + wave, 2, 2, flag ? (i + j) % 2 == 0 ? Color.White : Pal.Outline : c);
        }
    }

    static void DrawFloat(float x, float y, float t)
    {
        y += MathF.Sin(t * 1.8f + x * 0.05f);
        Raylib.DrawEllipse((int)x, (int)y + 2, 4, 2, new Color(16, 40, 70, 50));
        Raylib.DrawCircle((int)x, (int)y, 3, Pal.Outline); Raylib.DrawCircle((int)x, (int)y, 2, Pal.Hex("d8887a")); Raylib.DrawRectangle((int)x - 2, (int)y, 5, 1, Pal.Hex("f4e8dc"));
    }

    public void DrawRace(int cx, int cy)
    {
        foreach (var c in Courses)
        {
            bool on = Race?.Course == c;
            if (Race != null && !on) continue;
            int n = c.Gates.Count;
            for (int i = 0; i < (on ? n : 1); i++)
            {
                int next = on ? Race.Next % n : 0;
                if (on && i != next && i != (next + 1) % n) continue;
                var g = c.Gates[i];
                if (MathF.Abs(g.X - cx - Game.VW / 2) > Game.VW || MathF.Abs(g.Y - cy - Game.VH / 2) > Game.VH) continue;
                var dir = Vector2.Normalize(c.Gates[(i + 1) % n] - c.Gates[(i + n - 1) % n]);
                var side = new Vector2(-dir.Y, dir.X) * 34;
                bool live = i == next;
                // a race you're not in is just a little buoy bobbing on the water, until you sail right up to it
                float near = on ? 1 : InBoat ? Math.Clamp((150 - Vector2.Distance(g, new(Boat.X, Boat.Y))) / 60, 0, 1) : 0;
                if (near <= 0) { DrawFloat(g.X - cx, g.Y - cy, Time); continue; }
                var col = !live ? Pal.Hex("9aa8b8") : i == 0 ? Pal.Hex("e86050") : Pal.Hex("ffb030");
                float x = g.X - cx, y = g.Y - cy;
                if (live)
                    for (int k = 0; k < 3; k++)     // chevrons on the water that point the way
                    {
                        float p = (Time * 0.9f + k / 3f) % 1;
                        var q = new Vector2(x, y) + dir * (p * 34 - 17);
                        var s2 = new Vector2(-dir.Y, dir.X) * 8;
                        var cc = Pal.A(Color.White, MathF.Sin(p * MathF.PI) * 0.75f * near);
                        Raylib.DrawLineEx(q + s2 - dir * 6, q, 2, cc); Raylib.DrawLineEx(q - s2 - dir * 6, q, 2, cc);
                    }
                DrawBuoy(x - side.X, y - side.Y, Time, col, i == 0);
                DrawBuoy(x + side.X, y + side.Y, Time, col, i == 0);
            }
        }
        if (GhostNow() is var (gx, gy, gh))
        {
            BoatArt.Draw(P.Boat, gh, gx - cx, gy - cy, false, new Color(190, 220, 255, 110));
        }
    }
}

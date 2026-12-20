using System.Numerics;
using Raylib_cs;

namespace Driftwood;

/// <summary>A beach ball. Run into it, juggle it, or whack it with a fish.</summary>
public sealed class Ball : Entity
{
    public float Z, Vx, Vy, Vz, HomeX, HomeY, Spin, Cool, Idle;
    public int Juggle;          // kicks since it last touched the ground
    public Vector2 Goal;        // the middle of the goal line
    public bool Mine = true;    // kicked last by this player (or by a child, when hosting): they keep the score
    bool rolling;
    public string Region;
    float scored;

    public Ball(float x, float y, Vector2 goal, string region) { X = HomeX = x; Y = HomeY = y; Goal = goal; Region = region; }
    public override float SortY => Y + 1;

    public void Reset() { X = HomeX; Y = HomeY; Z = 14; Vx = Vy = Vz = 0; Juggle = 0; scored = 0; Idle = 0; }

    public void Kick(Session s, Vector2 dir, float speed, float up, bool player)
    {
        if (Cool > 0) return;
        Cool = 0.22f; Idle = 0;
        Juggle = Z > 1 || Vz > 5 ? Juggle + (player ? 1 : 0) : player ? 1 : 0;
        Vx = dir.X * speed; Vy = dir.Y * speed; Vz = up; Z = Math.Max(Z, 0.5f);
        Mine = true; rolling = true;
        s.TellBall(this);
        Snd.PlayVar("kick", 0.1f, Math.Min(1, 0.45f + speed / 300));
        if (!player) return;
        s.P.AddStat("kicks");
        if (Juggle < 2) return;
        bool best = Juggle > s.Record("keepup");
        s.FloatAt(Juggle.ToString(), X, Y - Z - 12, best && Juggle > 2 ? Pal.Gold : Pal.White);
        if (best && Juggle > 2) { s.SetRecord("keepup", Juggle); s.Burst(X, Y - Z, Pal.Gold, 5, 40); if (Juggle % 5 == 0) { Snd.Play("tada"); s.AddXp(Juggle * 2); } }
    }

    public void Update(Session s, float dt)
    {
        Cool = Math.Max(0, Cool - dt);
        bool air = Z > 0 || Vz > 0;
        if (air)
        {
            Vz -= 230 * dt; Z += Vz * dt;
            if (Z <= 0)
            {
                Z = 0; Juggle = 0;
                if (s.W.SwimmablePx(X, Y)) { Vz = 0; Vx *= 0.3f; Vy *= 0.3f; s.Parts.Add(new Particle { X = X, Y = Y, Life = 0.6f, Max = 0.6f, C = new Color(235, 250, 255, 255), Kind = "ring" }); }
                else if (Vz < -28) { Vz *= -0.55f; Snd.PlayVar("kick", 0.2f, 0.18f); } else Vz = 0;
            }
        }
        else { float k = MathF.Exp(-1.9f * dt); Vx *= k; Vy *= k; }
        float sp = MathF.Sqrt(Vx * Vx + Vy * Vy);
        Spin += sp * dt * 0.12f * (Vx >= 0 ? 1 : -1);
        if (sp > 1)
        {
            if (Blocked(s, X + Vx * dt, Y)) Vx *= -0.6f; else X += Vx * dt;
            if (Blocked(s, X, Y + Vy * dt)) Vy *= -0.6f; else Y += Vy * dt;
        }
        // once it lies still, whoever kicked it tells the others exactly where
        if (Mine && rolling && sp < 1.5f && Z <= 0) { rolling = false; s.TellBall(this); }
        // over the line?
        if (scored > 0) { scored -= dt; if (scored <= 0) Reset(); return; }
        if (MathF.Abs(X - Goal.X) < 14 && Y > Goal.Y - 6 && Y < Goal.Y + 1 && Z < 15 && Vy < 12)
        {
            scored = 1.1f; Vx *= 0.2f; Vy *= 0.2f;
            s.GoalScored(this);
            return;
        }
        // kicked by someone's feet
        var pl = s.Pl;
        float dx = X - pl.X, dy = Y - pl.Y + 1, d2 = dx * dx + dy * dy;
        if (!s.InBoat && pl.HopT <= 0 && pl.Moving && d2 < 10 * 10 && Z < 13)
        {
            var dir = Player.Vec(pl.Face) * 0.8f + (d2 > 1 ? Vector2.Normalize(new Vector2(dx, dy)) * 0.35f : Vector2.Zero);
            Kick(s, Vector2.Normalize(dir), 84, 84, true);
        }
        Idle += dt;
        if (Idle > 25 && Vector2.DistanceSquared(s.Nearest(X, Y).at, new(X, Y)) > 160 * 160 && Vector2.DistanceSquared(new(X, Y), new(HomeX, HomeY)) > 30 * 30) Reset();
    }

    static bool Blocked(Session s, float x, float y) => s.W.Collides(new Rectangle((int)x - 3, (int)y - 3, 6, 4), true);

    public override void DrawShadow(float cx, float cy) => Raylib.DrawEllipse((int)(X - cx), (int)(Y - cy), Math.Max(2, 5 - Z * 0.08f), 2, new Color(20, 30, 40, 80));

    public override void Draw(float cx, float cy, float t)
    {
        int x = (int)(X - cx), y = (int)(Y - cy - Z) - 5;
        Raylib.DrawCircle(x, y, 6, Pal.Outline);
        Raylib.DrawCircle(x, y, 5, Color.White);
        for (int i = 0; i < 3; i++) Raylib.DrawCircleSector(new Vector2(x, y), 5, Spin * 57 + i * 120, Spin * 57 + i * 120 + 60, 6, Pal.Hex(i == 0 ? "e86050" : i == 1 ? "5aa8e0" : "ffd050"));
        Raylib.DrawRectangle(x - 2, y - 4, 2, 1, Color.White);
    }
}

public sealed class Rocket { public float X, Y, Z, T; public Color C; }

/// <summary>Things that are fun for their own sake, and more fun with friends around.</summary>
public sealed partial class Session
{
    // ------------------------------------------------------------------ personal bests
    public float Record(string id) => P.Records.TryGetValue(id, out var v) ? v : 0;
    public void SetRecord(string id, float v) => P.Records[id] = v;

    // ------------------------------------------------------------------ feelings
    public static readonly string[] Emotes = { "wave", "smile", "laugh", "heart", "music", "wow", "angry", "zzz" };
    public bool WheelOpen;
    public string Emote;
    public float EmoteT;
    float wheelT;
    readonly List<(Npc n, string icon, float at, Vector2 to)> replies = new();

    public Vector2 WheelSpot(int i) { float a = -MathF.PI / 2 + i * MathF.PI / 4; return new Vector2(MathF.Cos(a) * 38, MathF.Sin(a) * 34); }
    public Vector2 WheelCentre => new(Math.Clamp(Body.X - CamX, 60, Game.VW - 60), Math.Clamp(Body.Y - 8 - CamY, 56, Game.VH - 84));

    /// <summary>The wheel of feelings: hold T and let go over one, or tap T and click it (or press its number).</summary>
    bool UpdateWheel(float dt)
    {
        if (Input.Pressed(KeyboardKey.T) && !Input.Taken(KeyboardKey.T) && Fish.State is not ("reel" or "charge")) { WheelOpen = !WheelOpen; wheelT = 0; Snd.Play(WheelOpen ? "open" : "close"); return true; }
        if (!WheelOpen) return false;
        wheelT += dt;
        int hover = -1;
        var m = Input.Mouse - WheelCentre;
        if (m.Length() > 18 && m.Length() < 62) hover = (int)MathF.Round((MathF.Atan2(m.Y, m.X) + MathF.PI / 2) / (MathF.PI / 4) + 8) % 8;
        for (int i = 0; i < 8; i++) if (Input.Pressed(KeyboardKey.One + i)) { hover = i; wheelT = -1; }
        if (wheelT < 0 || Input.Click || (Input.Released(KeyboardKey.T) && wheelT > 0.25f && hover >= 0))
        {
            WheelOpen = false; Input.ClickConsumed = true;
            if (hover >= 0) Feel(Emotes[hover]);
            return true;
        }
        if (Input.Pressed(KeyboardKey.Escape, KeyboardKey.Space, KeyboardKey.E)) { WheelOpen = false; return true; }
        return true;
    }

    /// <summary>Shows what you feel above your head. Whoever is near answers.</summary>
    public void Feel(string icon)
    {
        Emote = icon; EmoteT = 2.2f;
        Learn("emote");
        Snd.Play("pop", 1 + Array.IndexOf(Emotes, icon) * 0.04f);
        Tell("e|" + icon);
        NpcsAnswer(icon, new Vector2(Pl.X, Pl.Y));
        if (icon == "heart") Hearts(Pl.X, Pl.Y - 18, 3);
    }

    void NpcsAnswer(string icon, Vector2 at)
    {
        foreach (var n in W.Npcs)
        {
            if (!n.Visible || Vector2.DistanceSquared(new(n.X, n.Y), at) > 100 * 100) continue;
            string back = icon switch { "angry" => "wow", "smile" => "wave", "wow" => "dots", "zzz" => "zzz", _ => icon };
            replies.Add((n, back, Time + Util.Rand(0.35f, 0.9f), at));
        }
    }

    void UpdateFeelings(float dt)
    {
        EmoteT = Math.Max(0, EmoteT - dt);
        if (Pl.HopT <= 0) Pl.Lift = EmoteT > 0 && !InBoat && !Pl.Swimming && Emote is "laugh" or "music" or "wow" or "heart" && EmoteT > 0.9f ? MathF.Abs(MathF.Sin(EmoteT * 8)) * 4 : 0;
        for (int i = replies.Count - 1; i >= 0; i--)
        {
            var (n, icon, at, to) = replies[i];
            if (Time < at) continue;
            replies.RemoveAt(i);
            n.LookAt(to.X, to.Y); n.Feel(icon, 1.8f, icon is "laugh" or "music" or "heart" or "wow");
        }
    }

    // ------------------------------------------------------------------ whacking things with a fish
    public float SwingT;
    void Bonk(FishItem held)
    {
        if (SwingT > 0) return;
        SwingT = 0.28f;
        Snd.PlayVar("whoosh", 0.1f, 0.5f);
        var f = Player.Vec(Pl.Face);
        var hit = new Vector2(Pl.X, Pl.Y - 4) + f * 14;
        bool any = false;
        foreach (var b in W.Balls)
            if (Vector2.Distance(new(b.X, b.Y - b.Z * 0.5f - 3), hit) < 17) { b.Cool = 0; b.Kick(this, f, 235, 46, true); any = true; }
        foreach (var n in W.Npcs)
            if (n.Visible && Vector2.Distance(new(n.X, n.Y - 5), hit) < 15)
            {
                n.LookAt(Pl.X, Pl.Y); n.Feel(Util.Chance(0.75) ? "angry" : "laugh", 2, true);
                any = true; P.AddStat("bonks");
                Burst(n.X, n.Y - 14, Color.White, 8, 60);
            }
        foreach (var c in W.Critters) if (!c.Gone && Vector2.Distance(new(c.X, c.Y), hit) < 26) c.Scare(Pl.X, Pl.Y);
        int friend = 0;
        foreach (var fr in Here)
            if (friend == 0 && Vector2.Distance(fr.Puppet.Body - new Vector2(0, 5), hit) < 16) { friend = fr.Id; any = true; P.AddStat("bonks"); Burst(fr.Puppet.Body.X, fr.Puppet.Body.Y - 14, Color.White, 8, 60); }
        Tell("b|" + friend);
        if (any) { Snd.PlayVar("bonk", 0.12f); Shake = Math.Max(Shake, 0.1f); return; }
        var fd = FishData.ById[held.Fid];
        Burst(Pl.X, Pl.Y - 30, Pal.Rarity(fd.Rarity), 8, 40);
    }

    // ------------------------------------------------------------------ ball games
    public void GoalScored(Ball b)
    {
        if (b.Mine) P.AddStat("goals");
        Snd.Play("tada"); Snd.Play("whistle");
        Shake = 0.15f;
        FloatAt("GOAL!", b.Goal.X, b.Goal.Y - 26, Pal.Gold);
        for (int i = 0; i < 46; i++)
            Parts.Add(new Particle { X = b.Goal.X + Util.Rand(-16, 16), Y = b.Goal.Y - 14, Vx = Util.Rand(-60, 60), Vy = Util.Rand(-95, -30), G = 110, Life = Util.Rand(0.8f, 1.6f), Max = 1.6f, C = Pal.HSV(Util.Rand(0, 1), 0.55f, 1), Size = 2, Kind = "confetti" });
        if (b.Mine && P.Stat("goal_day") != P.Day) { P.Stats["goal_day"] = P.Day; P.Stats["goals_today"] = 0; }
        if (b.Mine) { P.AddStat("goals_today"); if (P.Stat("goals_today") <= 10) AddXp(6); }
        foreach (var n in W.Npcs) if (Vector2.Distance(new(n.X, n.Y), new(b.X, b.Y)) < 150) n.Feel(n.Key is "nib" or "kiki" ? "laugh" : "wow", 2, true);
    }

    // ------------------------------------------------------------------ fireworks
    public readonly List<Rocket> Rockets = new();
    public readonly List<(float x, float y, Color c, float t)> Flashes = new();

    internal bool LaunchFirework()
    {
        if (InCave) { Snd.Play("error"); Feel("dots"); return false; }
        var f = Player.Vec(Pl.Face) * 16;
        float hue = Util.Rand(0, 1);
        Rockets.Add(new Rocket { X = Pl.X + f.X, Y = Pl.Y + f.Y, C = Pal.HSV(hue, 0.6f, 1) });
        Tell($"f|{F(Pl.X + f.X)}|{F(Pl.Y + f.Y)}|{hue:0.00}");
        Snd.PlayVar("launch", 0.08f);
        P.AddStat("fireworks");
        return true;
    }

    void UpdateFun(float dt)
    {
        SwingT = Math.Max(0, SwingT - dt);
        UpdateFeelings(dt);
        foreach (var b in W.Balls) if (Vector2.DistanceSquared(new(b.X, b.Y), Nearest(b.X, b.Y).at) < 700 * 700) b.Update(this, dt);
        for (int i = Flashes.Count - 1; i >= 0; i--) { var f = Flashes[i]; f.t -= dt; if (f.t <= 0) Flashes.RemoveAt(i); else Flashes[i] = f; }
        for (int i = Rockets.Count - 1; i >= 0; i--)
        {
            var r = Rockets[i];
            r.T += dt; r.Z = 20 * r.T + 72 * r.T * r.T;
            if (Util.Chance(dt * 60)) Parts.Add(new Particle { X = r.X, Y = r.Y - r.Z, Vx = Util.Rand(-6, 6), Vy = 22, Life = 0.4f, Max = 0.4f, C = new Color(255, 210, 120, 255), Kind = "spark" });
            if (r.T < 1.1f) continue;
            Rockets.RemoveAt(i);
            float x = r.X, y = r.Y - r.Z;
            Snd.PlayVar("firework", 0.12f);
            Flashes.Add((x, y, r.C, 1.1f));
            var c2 = Pal.HSV(Util.Rand(0, 1), 0.75f, 1);
            bool heart = Util.Chance(0.2);
            for (int k = 0; k < 90; k++)
            {
                float a = k / 90f * MathF.PI * 2, v = (k % 3 == 0 ? 70 : k % 3 == 1 ? 115 : 150) * Util.Rand(0.9f, 1.1f);
                float vx = MathF.Cos(a) * v, vy = MathF.Sin(a) * v;
                if (heart) { vx = 7.5f * 16 * MathF.Pow(MathF.Sin(a), 3) / 1.2f; vy = -7.5f * (13 * MathF.Cos(a) - 5 * MathF.Cos(2 * a) - 2 * MathF.Cos(3 * a) - MathF.Cos(4 * a)) / 1.2f; }
                Parts.Add(new Particle { X = x, Y = y, Vx = vx, Vy = vy, G = 34, Life = Util.Rand(1.1f, 1.8f), Max = 1.8f, C = k % 3 == 0 ? Color.White : k % 2 == 0 ? r.C : c2, Size = k % 3 == 0 ? 1 : 2, Kind = "burst" });
            }
            foreach (var n in W.Npcs)
                if (n.Visible && Vector2.Distance(new(n.X, n.Y), new(r.X, r.Y)) < 230)
                {
                    n.Feel("wow", 2, true);
                    if (n.Key == "lumi" && !P.Flag("lumi_firework")) { P.SetFlag("lumi_firework"); Hearts(n.X, n.Y - 14, 6); Toast(GiveReward("item:star_charm:1"), Pal.Gold, "starfall"); Snd.Play("quest"); AddXp(120); }
                }
        }
    }
}

// =====================================================================================
/// <summary>The notice board on Willow Dock: personal bests, race medals and collections, in pictures.</summary>
public class BoardMenu : Menu
{
    public BoardMenu(Session s) : base(s) { }

    public static void Medal(float cx, float cy, int kind)   // 0 none, 1 bronze, 2 silver, 3 gold
    {
        var c = kind switch { 3 => Pal.Gold, 2 => Pal.Hex("d0d8e4"), 1 => Pal.Hex("d08a50"), _ => Pal.PaperDark };
        if (kind > 0) { Raylib.DrawRectangle((int)cx - 3, (int)cy - 9, 3, 6, Pal.Red); Raylib.DrawRectangle((int)cx, (int)cy - 9, 3, 6, Pal.Blue); }
        Raylib.DrawCircle((int)cx, (int)cy, 6, Pal.Outline);
        Raylib.DrawCircle((int)cx, (int)cy, 5, c);
        if (kind > 0) Raylib.DrawRectangle((int)cx - 2, (int)cy - 3, 2, 1, Color.White);
    }

    protected override void Draw(float dt)
    {
        var r = Ui.Panel(Big);
        Pics.Icon("trophy", r.X + 20, r.Y + 16, 2);
        Text.Draw(S.P.Name, r.X + 38, r.Y + 8, Pal.Ink, 2);
        if (Ui.CloseButton(r) || Esc()) { Close(); return; }
        // heaviest catches
        var top = S.P.Journal.Where(j => !FishData.ById[j.Key].Junk).OrderByDescending(j => j.Value.Best).Take(3).ToList();
        for (int i = 0; i < 3; i++)
        {
            var c = new Rectangle(r.X + 10 + i * 94, r.Y + 34, 88, 66);
            Ui.Panel(c, Style.Inset, false);
            Medal(c.X + 10, c.Y + 13, 3 - i);
            if (i >= top.Count) continue;
            Pics.Fish(top[i].Key, c.CX() + 4, c.Y + 28, 2);
            Text.Draw(Util.Kg(top[i].Value.Best), c.CX(), c.Bottom() - 13, Pal.Ink, 1, Align.Center);
        }
        // boat races
        float y = r.Y + 108;
        foreach (var (co, i) in S.Courses.Select((c, i) => (c, i)))
        {
            var rr = new Rectangle(r.X + 10 + i % 3 * 94, y + i / 3 * 45, 88, 41);
            Ui.Panel(rr, Style.Inset, false);
            float best = S.Record("race_" + co.Id);
            Text.Draw(Text.Fit(World.RegionNames[co.Id], 82), rr.CX(), rr.Y + 4, Pal.Ink, 1, Align.Center);
            Medal(rr.X + 10, rr.Y + 28, co.Medal(best));
            Text.Draw(best > 0 ? $"{best:0.0}" : "--", rr.X + 19, rr.Y + 24, Pal.Ink);
            int next = Math.Min(3, co.Medal(best) + 1);
            Medal(rr.Right() - 34, rr.Y + 28, next); Text.Draw($"{co.Par(next):0}", rr.Right() - 25, rr.Y + 24, Pal.InkLight);
            var all = S.Best("race_" + co.Id, true);
            if (all.Count > 0 && (best <= 0 || all[0].v < best)) Pics.Head(all[0].look, rr.X + 8, rr.Y + 9);      // somebody else holds it
            if (all.Count > 1 || all.Count == 1 && best <= 0) { if (Input.Hover(rr)) Ui.Tooltip(string.Join("\n", all.Take(5).Select((a, k) => $"{k + 1}. {a.name}  {a.v:0.0}")) + $"\nNext medal: {co.Par(next):0}"); }
            else if (Input.Hover(rr)) Ui.Tooltip(best > 0 ? $"Your best: {best:0.0} seconds. The next medal needs {co.Par(next):0}." : $"Not raced yet. Bronze needs {co.Par(next):0} seconds.");
        }
        // the rest
        var s = new Rectangle(r.Right() - 148, r.Y + 34, 138, r.Height - 44);
        Ui.Panel(s, Style.Inset, false);
        var rows = new (string icon, string val, string tip)[]
        {
            ("ball", $"{S.Record("keepup"):0}", "Most kicks without the ball touching the ground"), ("flag", S.P.Stat("goals").ToString(), "Goals scored"),
            ("clock", $"{S.Record("derby"):0.0} kg", "Best derby haul in 3 minutes"), ("fish", Util.Coins(S.P.Stat("caught")), "Fish caught"),
            ("book", $"{S.Species}/{FishData.All.Count}", "Species found"), ("coin", Util.Coins(S.P.Stat("earned")), "Coins earned"),
            ("wheel", $"{S.P.Stat("sailed") / 60.0:0.0} nm", "Distance sailed"), ("relic", S.P.Stat("geodes").ToString(), "Geodes cracked"),
            ("pan", S.P.Stat("cooked").ToString(), "Fish cooked"), ("trophy", $"{S.LegendsBeaten}/{Session.Legends.Length}", "Sea Legends beaten"), ("treasure", S.P.Stat("digs").ToString(), "Treasures dug up"), ("angry", S.P.Stat("bonks").ToString(), "People bonked with a fish"),
        };
        for (int i = 0; i < rows.Length; i++)
        {
            var rr = new Rectangle(s.X + 6, s.Y + 5 + i * 16, s.Width - 12, 15);
            Pics.Icon(rows[i].icon, rr.X + 8, rr.CY());
            Text.Draw(rows[i].val, rr.Right() - 2, rr.Y + 4, Pal.Ink, 1, Align.Right);
            if (Input.Hover(rr)) Ui.Tooltip(rows[i].tip);
        }
    }
}

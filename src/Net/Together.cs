using System.Numerics;
using Raylib_cs;

namespace Driftwood;

public sealed partial class Session
{
    // ------------------------------------------------------------------ pulling together
    // One player has the legend on the hook. Friends nearby grab the line and pull in time with it.
    // Everyone's own list of beaten legends stays their own: helpers get a share of the prize instead.

    public const float HeaveBeat = 1.1f;
    public const int HeavesToShare = 3;
    const float HelpRange = 250;
    int myHeaves, beatTried = -1;
    double bossTold;
    bool toldBoss;
    public float HeaveFlash; public int HeaveGrade = -1;

    /// <summary>The friend whose fight you could join from where you are.</summary>
    public Friend Helping => !Online || Fish.Busy || Menu != null || Result != null ? null
        : Here.FirstOrDefault(f => f.Boss != null && !f.Puppet.Fish.Rising && Vector2.Distance(f.Puppet.Fish.Bob, Body) < HelpRange);

    public int MyHeaves => myHeaves;
    /// <summary>0 to 1 through the beat: pull when the rings meet, at 1.</summary>
    public float BeatNow => (float)(netNow % HeaveBeat / HeaveBeat);

    /// <summary>A pull: 2 right on the beat, 1 close to it, 0 for a miss.</summary>
    public void Heave()
    {
        if (Helping is not Friend f) return;
        int beat = (int)Math.Round(netNow / HeaveBeat);
        if (beat == beatTried) return;      // one pull each time
        beatTried = beat;
        float off = MathF.Abs((float)(netNow / HeaveBeat - beat));
        HeaveGrade = off < 0.11f ? 2 : off < 0.24f ? 1 : 0; HeaveFlash = 0.5f;
        var d = f.Puppet.Fish.Bob - Body; Pl.Turn(d.X, d.Y);
        if (HeaveGrade == 0) { Snd.Play("thud", 1.3f, 0.5f); return; }
        myHeaves++;
        Snd.Play(HeaveGrade == 2 ? "coin" : "tick", 1 + Math.Min(8, myHeaves) * 0.05f); Shake = Math.Max(Shake, 0.06f * HeaveGrade);
        FloatAt(HeaveGrade == 2 ? "HEAVE!" : "Pull!", Body.X, Body.Y - 40, HeaveGrade == 2 ? Pal.Gold : Pal.White);
        Tell($"H|{f.Id}|{HeaveGrade}");
    }

    void TellBoss()
    {
        bool on = Fish.Boss != null && Fish.State == "reel";
        if (!on) { if (toldBoss && Fish.State != "haul") { toldBoss = false; Tell("B|-1"); } return; }
        if (netNow < bossTold) return;
        bossTold = netNow + 0.25; toldBoss = true;
        Tell($"B|{Array.IndexOf(Legends, Fish.Boss)}|{Fish.Phase}|{Fish.Progress:0.00}|{Fish.RiseT:0.00}|{(Fish.LeapT > 0.8f ? 1 : 0)}");
    }

    void HearBoss(Friend who, string[] q)
    {
        int i = int.Parse(q[1]); var F = who.Puppet.Fish;
        if (i < 0 || i >= Legends.Length) { who.Boss = null; F.Boss = null; F.RiseT = -1; return; }
        var l = Legends[i];
        if (who.Boss != l) { who.Boss = l; myHeaves = 0; if (Vector2.Distance(who.Puppet.Body, Body) < 420) Toast($"{who.Name} hooked {l.Fish.Name}! Help pull!", Pal.Gold, "trophy"); }
        who.BossAt = netNow; F.Boss = l;
        int phase = (int)Num(q[2], 0, 3); F.Phase = phase; who.BossProgress = Num(q[3], 0, 1);
        float rise = Num(q[4], -1, 9);
        if (rise >= 0 && !F.Rising) { F.RiseT = rise; if (OnScreen(F.Bob)) Snd.Play("swell", 1, 0.7f); } else if (rise < 0 && F.Rising && F.RiseT < Fishing.RiseLen - 0.5f) F.RiseT = -1;
        if (q[5] == "1" && F.LeapT <= 0) { F.LeapT = 1.05f; if (OnScreen(F.Bob)) { Snd.Play("splash", 0.6f, 0.7f); Shake = Math.Max(Shake, 0.25f); } }
    }

    void HearHeave(Friend who, string[] q)
    {
        int at = int.Parse(q[1]), grade = (int)Num(q[2], 0, 2);
        if (grade == 0 || netNow - who.HeaveAt < HeaveBeat * 0.55f) return;     // nobody can pull faster than the beat
        who.HeaveAt = netNow; who.HeaveTo = at;
        if (at != MyId || Fish.Boss == null || Fish.State != "reel" || Fish.Playing || Fish.LeapT > 0) return;
        if (Vector2.Distance(who.Puppet.Body, Fish.Bob) > HelpRange + 80) return;
        Fish.Help(grade);
        FloatAt($"{who.Name}: heave!", who.Puppet.Body.X, who.Puppet.Body.Y - 40, grade == 2 ? Pal.Gold : Pal.White);
        Snd.PlayVar("coin", 0.1f, 0.4f);
    }

    /// <summary>The fighter landed it: whoever pulled gets a share, once a day for each legend.</summary>
    void HearBossWon(Friend who, string[] q)
    {
        int i = int.Parse(q[1]); if (i < 0 || i >= Legends.Length) return;
        var l = Legends[i]; bool helped = who.Boss == l && myHeaves >= HeavesToShare;
        myHeaves = 0; who.Boss = null; who.Puppet.Fish.Boss = null;
        if (!helped || P.Stat("help_" + l.Id) == P.Day) return;
        P.Stats["help_" + l.Id] = P.Day; P.AddStat("helped");
        int c = l.Coins / 4; P.Coins += c; P.AddStat("earned", c); AddXp(l.Xp / 4);
        string got = GiveReward("item:crate_iron:1");
        Banner = "WELL PULLED!"; BannerT = 3.2f; Snd.Play("tada"); Shake = 0.4f;
        Toast($"Your share: +{c}c and {got.TrimStart('+')}", Pal.Gold, "trophy");
        for (int k = 0; k < 3; k++) Burst(Body.X + Util.Rand(-40, 40), Body.Y - Util.Rand(20, 50), Pal.HSV(k * 0.3f, 0.6f, 1), 14, 80);
    }

    /// <summary>The legend a friend is fighting, so it's drawn where they fight it.</summary>
    Friend FightOver(Legend l) => Online ? Here.FirstOrDefault(f => f.Boss == l && netNow - f.BossAt < 3) : null;

    void UpdateTogether(float dt)
    {
        HeaveFlash = Math.Max(0, HeaveFlash - dt);
        foreach (var f in Friends.Values)
        {
            f.Puppet.Fish.Advance(dt);
            if (f.Boss != null && netNow - f.BossAt > 3) { f.Boss = null; f.Puppet.Fish.Boss = null; }
        }
    }

    /// <summary>Ropes from everyone who's pulling.</summary>
    public void DrawRopes(float cx, float cy)
    {
        void Rope(Vector2 a, Vector2 b, float k)
        {
            a -= new Vector2(cx, cy + 12); b -= new Vector2(cx, cy);
            for (int i = 0; i < 20; i++)
            {
                var p = Vector2.Lerp(a, b, i / 20f); var q = Vector2.Lerp(a, b, (i + 1) / 20f); float s = MathF.Sin(i / 20f * MathF.PI) * (1 - k) * 12, s2 = MathF.Sin((i + 1) / 20f * MathF.PI) * (1 - k) * 12;
                Raylib.DrawLineEx(p + new Vector2(0, s), q + new Vector2(0, s2), 2, i % 2 == 0 ? Pal.Hex("e8d0a0") : Pal.Hex("b89060"));
            }
        }
        if (!Online) return;
        if (Helping is Friend h && myHeaves > 0) Rope(Body, h.Puppet.Fish.Bob, Math.Min(1, HeaveFlash * 3));
        foreach (var f in Here)
        {
            float k = (float)(1 - (netNow - f.HeaveAt) / 1.6); if (k <= 0) continue;
            var to = f.HeaveTo == MyId ? Fish.Boss != null ? Fish.Bob : (Vector2?)null : Friends.TryGetValue(f.HeaveTo, out var g) && g.Boss != null ? g.Puppet.Fish.Bob : null;
            if (to is Vector2 b) Rope(f.Puppet.Body, b, Math.Clamp(k * 2 - 1, 0, 1));
        }
    }

    /// <summary>The rings to pull by, and how their fight is going.</summary>
    public void DrawHelp()
    {
        if (Helping is not Friend f) return;
        var l = f.Boss; float cx = Game.VW / 2, y = Game.VH - 88;
        var r = new Rectangle(cx - 96, y, 192, 50);
        Ui.Panel(r, Style.Dark, false);
        FishArt.Draw(l.Id, null, new Rectangle(r.X + 6, r.Y + 6, 36, 24));
        Text.Draw(l.Fish.Name, r.X + 48, r.Y + 6, Pal.Rarity(l.Fish.Rarity));
        for (int i = 0; i < Fishing.Rounds; i++) Pics.Icon("heart", r.X + 54 + i * 13, r.Y + 22, 1, i < f.Puppet.Fish.Phase ? new Color(255, 255, 255, 50) : Color.White);
        Ui.Bar(new Rectangle(r.X + 48, r.Y + 31, 88, 4), f.BossProgress, Pal.Mix(Pal.Hex("d07060"), Pal.Hex("7ab87a"), f.BossProgress));
        Text.Draw(myHeaves < HeavesToShare ? $"Pull {HeavesToShare - myHeaves} more for a share" : "You'll get a share!", r.X + 8, r.Y + 39, myHeaves < HeavesToShare ? Pal.Hex("e8dcc0") : Pal.Gold);
        // the ring closes in on the target: press when they touch
        var c = new Vector2(r.Right() - 26, r.CY() - 3); float b = BeatNow, gap = (1 - b) * 17;
        Raylib.DrawCircleV(c, 11, HeaveFlash > 0 ? HeaveGrade == 2 ? Pal.Gold : HeaveGrade == 1 ? Pal.Green : Pal.Red : Pal.Hex("5a4a70"));
        Raylib.DrawRing(c, 10 + gap, 12 + gap, 0, 360, 36, Pal.A(b > 0.85f ? Pal.Gold : Pal.White, 0.35f + b * 0.65f));
        Pics.Key("E", c.X - 5, c.Y - 6, b > 0.9f || b < 0.08f);
    }
}

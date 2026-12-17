using System.Numerics;
using Raylib_cs;

namespace Driftwood;

/// <summary>One of the eight giants that circle the isles.</summary>
public sealed class Legend
{
    public string Id, Seas, Near, Needs;    // the fish, the region it belongs to, where to look for a spot, a quest that has to be done first
    public float Cx, Cy, Rx, Ry;            // where its circle may lie, in tiles
    public string[] Moves;
    public string Prize;
    public int Coins, Xp;
    public float X, Y;                      // the middle of its circle, in pixels
    public FishDef Fish => FishData.ById[Id];
}

public sealed partial class Session
{
    /// <summary>In the order you can meet them. Every one fights with its own tricks.</summary>
    public static readonly Legend[] Legends =
    {
        new() { Id = "old_mossback", Seas = "marsh", Near = "Mossy Marsh", Cx = 37, Cy = 163, Rx = 24, Ry = 21, Moves = new[] { "heavy" }, Prize = "item:treasure_map:1", Coins = 400, Xp = 200 },
        new() { Id = "coral_empress", Seas = "coral", Near = "Coral Cay", Cx = 157, Cy = 176, Rx = 22, Ry = 18, Moves = new[] { "dash", "twin" }, Prize = "item:luck_tea:3", Coins = 900, Xp = 350 },
        new() { Id = "ryu_of_the_river", Seas = "lantern", Near = "Lantern Isle", Cx = 170, Cy = 107, Rx = 22, Ry = 18, Moves = new[] { "dash", "wave" }, Prize = "item:firework:10", Coins = 1600, Xp = 600 },
        new() { Id = "tusk_the_ice_king", Seas = "frost", Near = "Frostpine", Cx = 175, Cy = 34, Rx = 26, Ry = 21, Moves = new[] { "shrink", "wave" }, Prize = "item:relic:2", Coins = 2600, Xp = 900 },
        new() { Id = "the_drowned_captain", Seas = "hollow", Near = "Hollow Reach", Cx = 108, Cy = 41, Rx = 21, Ry = 17, Moves = new[] { "ink", "twin" }, Prize = "bait:gravemoss:15", Coins = 4000, Xp = 1300 },
        new() { Id = "magmaw", Seas = "ember", Near = "Ember Rock", Cx = 241, Cy = 133, Rx = 23, Ry = 19, Moves = new[] { "storm", "heavy" }, Prize = "bait:magmagrub:15", Coins = 6500, Xp = 1900 },
        new() { Id = "nocturne", Seas = "starfall", Near = "Starfall Atoll", Cx = 41, Cy = 37, Rx = 22, Ry = 19, Moves = new[] { "ink", "dash", "shrink" }, Prize = "item:star_charm:3", Coins = 10000, Xp = 2800 },
        new() { Id = "mother_of_tides", Seas = "thalassa", Near = "Old Thalassa", Cx = 24, Cy = 103, Rx = 20, Ry = 17, Moves = new[] { "wave", "storm", "twin", "shrink" }, Prize = "item:relic:5", Coins = 30000, Xp = 6000, Needs = "sunken_song" },
    };

    public const int LegendRest = 3;        // days until a beaten legend shows itself again

    /// <summary>Finds a quiet patch of deep water for each of them. The same spot in every game.</summary>
    void PlaceLegends()
    {
        if (Legends[0].X > 0) return;
        foreach (var l in Legends)
        {
            float best = -1;
            for (int a = 0; a < 48; a++)
                foreach (float k in new[] { 0.95f, 0.85f, 0.75f, 0.65f })
                {
                    float an = a * MathF.PI * 2 / 48 + 0.9f, x = l.Cx + MathF.Cos(an) * l.Rx * k, y = l.Cy + MathF.Sin(an) * l.Ry * k;
                    if (x < 8 || y < 7 || x > World.W - 8 || y > World.SeaH - 7) continue;
                    float room = 99;
                    for (int dy = -7; dy <= 7 && room > 0; dy++)
                        for (int dx = -7; dx <= 7; dx++)
                        {
                            float d = MathF.Sqrt(dx * dx + dy * dy);
                            if (d < room && W.At((int)x + dx, (int)y + dy) != Tl.Ocean) room = d;
                        }
                    room = Math.Min(room, 7);
                    // plenty of room first, then as far south as possible, where boats usually arrive
                    float score = room * 10 + (y - l.Cy) / l.Ry * 4;
                    if (score > best) { best = score; l.X = x * 16; l.Y = y * 16; }
                }
        }
    }

    public bool LegendBeaten(string id) => P.Flag("legend_" + id);
    public int LegendsBeaten => Legends.Count(l => LegendBeaten(l.Id));
    /// <summary>Out there right now: its sea is open, its story is told, and it isn't resting.</summary>
    public bool LegendAwake(Legend l) => IsOpen(l.Seas) && (l.Seas is "marsh" ? P.Visited.Contains("marsh") : true) && (l.Needs == null || P.QuestsDone.Contains(l.Needs))
        && (P.Stat("rest_" + l.Id) == 0 || P.Day >= P.Stat("rest_" + l.Id));

    /// <summary>Where it's swimming at the moment, and which way it's heading.</summary>
    public (Vector2 at, float heading) LegendAt(Legend l)
    {
        if (Fish.Boss == l && Fish.State is "reel" or "bite") return (Fish.Bob + new Vector2(MathF.Sin(Time * 2.2f) * 10, 8 + MathF.Cos(Time * 1.7f) * 4), MathF.Cos(Time * 2.2f) > 0 ? 0 : MathF.PI);
        float a = Time * 0.32f + l.Cx;
        return (new Vector2(l.X + MathF.Cos(a) * 46, l.Y + MathF.Sin(a) * 24), MathF.Atan2(MathF.Cos(a) * 24, -MathF.Sin(a) * 46));
    }

    /// <summary>The giant right under a cast, if there is one.</summary>
    public Legend LegendUnder(Vector2 p) => Legends.FirstOrDefault(l => LegendAwake(l) && Vector2.Distance(LegendAt(l).at, p) < 44);

    /// <summary>The closest one in sight, for its name plate.</summary>
    public Legend LegendNear;
    public float LegendNearT;

    void UpdateLegends(float dt)
    {
        Legend near = null; float bd = 190;
        foreach (var l in Legends)
        {
            if (!LegendAwake(l)) continue;
            float d = Vector2.Distance(new(l.X, l.Y), new(Pl.X, Pl.Y));
            if (d < 420 && Parts.Count < 400 && Util.Chance(dt * 3)) { var (at, _) = LegendAt(l); Parts.Add(new Particle { X = at.X + Util.Rand(-22, 22), Y = at.Y + Util.Rand(-8, 8), Life = 0.7f, Max = 0.7f, C = new Color(230, 248, 255, 200), Kind = "ring" }); }
            if (d < bd) { bd = d; near = l; }
        }
        if (near != LegendNear)
        {
            LegendNear = near;
            if (near != null)
            {
                Snd.Play("bell", 0.5f, 0.7f); LegendNearT = 0; Shake = Math.Max(Shake, 0.2f);
                if (!P.Flag("seen_" + near.Id)) { P.SetFlag("seen_" + near.Id); Toast("A Sea Legend! Cast right beside its shadow.", Pal.Gold, "trophy"); }
            }
        }
        LegendNearT += dt;
    }

    void LegendWon(CatchResult c)
    {
        var l = Legends.First(x => x.Id == c.Item.Fid);
        bool first = !LegendBeaten(l.Id);
        P.Stats["rest_" + l.Id] = P.Day + LegendRest;
        P.AddStat("legends");
        if (first)
        {
            P.SetFlag("legend_" + l.Id);
            P.Coins += l.Coins; P.AddStat("earned", l.Coins); AddXp(l.Xp);
            string got = GiveReward(l.Prize);
            c.Note2 = $"+{l.Coins}c and {got.TrimStart('+')}";
            int n = LegendsBeaten;
            if (n == 3) Toast(GiveReward("outfit:knight"), Pal.Gold, "hat");
            if (n == Legends.Length) Toast(GiveReward("hat:halo"), Pal.Gold, "hat");
        }
        else { c.Item.Value = (int)(c.Item.Value * 0.35f); c.Note2 = "It bows, and swims off for a few days."; }
        QuestEvent("legend", l.Id);
        Banner = "LEGEND CAUGHT!"; BannerT = 3.2f;
        Snd.Play("tada"); Shake = 0.8f;
        for (int i = 0; i < 5; i++) Burst(Pl.X + Util.Rand(-60, 60), Pl.Y - Util.Rand(20, 70), Pal.HSV(i * 0.2f, 0.6f, 1), 16, 90);
        Tell($"e|trophy");
    }

    // ------------------------------------------------------------------ drawing
    /// <summary>The great shadows, gliding just below the surface.</summary>
    public void DrawLegends(float cx, float cy)
    {
        foreach (var l in Legends)
        {
            if (!LegendAwake(l)) continue;
            var (at, h) = LegendAt(l);
            float x = at.X - cx, y = at.Y - cy;
            if (x < -120 || y < -90 || x > Game.VW + 120 || y > Game.VH + 90) continue;
            bool right = MathF.Cos(h) >= 0;
            float s = l.Id == "mother_of_tides" ? 3 : l.Cx > 100 && l.Id != "coral_empress" ? 2.4f : 2, w = 48 * s, hh = 32 * s * 0.8f;
            float squeeze = 0.82f + 0.18f * MathF.Abs(MathF.Cos(h)), bob = MathF.Sin(Time * 1.3f) * 2;
            var c = Pal.Mix(Pal.Hex(l.Fish.Colors[0]), Pal.Hex("0a1a34"), 0.72f);
            var to = new Rectangle((int)(x - w * squeeze / 2), (int)(y - hh / 2 + bob), w * squeeze, hh);
            FishArt.Draw(l.Id, null, new Rectangle(to.X + 3, to.Y + 7, to.Width, to.Height), true, !right, Pal.A(Pal.Hex("06101e"), 60));
            FishArt.Draw(l.Id, null, to, true, !right, Pal.A(c, 165));
            if (l.Fish.Pattern == "glow") FishArt.Draw(l.Id, null, to, false, !right, Pal.A(Color.White, 46 + (int)(24 * MathF.Sin(Time * 2))));
            // a fin breaking the surface
            float fx = x + (right ? -4 : 4) * s, up = 4 * s * (0.75f + 0.25f * MathF.Sin(Time * 1.1f));
            var fin = Pal.Shade(Pal.Hex(l.Fish.Colors[0]), 0.75f);
            for (int i = 0; i < (int)(6 * s); i++) { int fh = (int)(up * (1 - i / (6 * s))); Raylib.DrawRectangle((int)(fx + (right ? -i : i)), (int)(y - fh + bob), 1, fh, fin); }
            Raylib.DrawRectangle((int)(fx - 6 * s), (int)(y + bob), (int)(12 * s), 1, new Color(235, 250, 255, 190));
        }
    }
}

public sealed partial class Fishing
{
    // ------------------------------------------------------------------ boss fights
    public Legend Boss;
    public int Phase;                       // 0, 1, 2: three rounds to win
    public string Move;                     // the trick being played right now
    public float MoveT, LeapT;
    float nextMove, warnT, heavyT, shrinkT, inkT, twinT, twinX, stormT, stormX, baseW;
    string nextUp;
    public const int Rounds = 3;

    static string MoveName(string m) => m switch { "wave" => "A wave!", "ink" => "Darkness!", "dash" => "It bolts!", "heavy" => "It dives!", "shrink" => "Ice on the line!", "twin" => "Which one is it?", "storm" => "Dodge the lightning!", _ => "" };
    static string MoveIcon(string m) => m switch { "wave" => "rain", "ink" => "moon", "dash" => "boot", "heavy" => "anchor", "shrink" => "snow", "twin" => "question", "storm" => "excl", _ => "excl" };

    void StartBoss()
    {
        Phase = 0; Move = nextUp = null; nextMove = 3.2f; warnT = heavyT = shrinkT = inkT = twinT = stormT = LeapT = 0;
        baseW = Math.Max(0.17f, BarW); BarW = baseW; Progress = 0.35f; Gain *= 0.62f; Loss *= 0.6f;
        FishSpeed = Math.Min(FishSpeed, 0.18f + 0.5f * Boss.Fish.Speed / 10f);
        S.Banner = Boss.Fish.Name.ToUpper(); S.BannerT = 2.6f;
        Snd.Play("thunder", 1.4f, 0.5f); S.Shake = 0.5f;
    }

    /// <summary>Its tricks. Returns true while the fight is holding its breath.</summary>
    bool UpdateBoss(float dt)
    {
        if (LeapT > 0)
        {
            float before = LeapT; LeapT -= dt;
            if (before > 0.18f && LeapT <= 0.18f) { for (int i = 0; i < 3; i++) Splash(Bob + new Vector2(Util.Rand(-18, 18), Util.Rand(-4, 8)), new Color(235, 250, 255, 255)); Snd.Play("splash", 0.6f); S.Shake = 0.45f; }
            return true;
        }
        heavyT = Math.Max(0, heavyT - dt); shrinkT = Math.Max(0, shrinkT - dt); inkT = Math.Max(0, inkT - dt); twinT = Math.Max(0, twinT - dt);
        float want = baseW * (shrinkT > 0 ? 0.6f : 1); float mid = BarX + BarW / 2;
        BarW += (want - BarW) * Math.Min(1, dt * 6); BarX = Math.Clamp(mid - BarW / 2, 0, 1 - BarW);
        if (twinT > 0) twinX = Math.Clamp(1 - FishX + MathF.Sin(S.Time * 2) * 0.05f, 0.03f, 0.97f);
        if (stormT > 0)
        {
            float before = stormT; stormT -= dt;
            if (before > 0.35f && stormT <= 0.35f)
            {
                Snd.PlayVar("thunder", 0.1f, 0.6f); S.Lightning = 0.7f;
                if (stormX > BarX - 0.03f && stormX < BarX + BarW + 0.03f) { Progress = Math.Max(0.06f, Progress - 0.16f); ShakeT = 1.5f; S.Shake = 0.4f; S.FloatAt("Zap!", S.Body.X, S.Body.Y - 34, Pal.Red); }
            }
        }
        if (warnT > 0)
        {
            warnT -= dt;
            if (warnT <= 0)
            {
                Move = nextUp; MoveT = 1.6f;
                switch (Move)
                {
                    case "wave": BarV += (FishX > BarX + BarW / 2 ? -1 : 1) * (0.85f + Phase * 0.15f); Snd.PlayVar("splash", 0.1f); S.Shake = 0.2f; break;
                    case "dash": FishTarget = FishX > 0.5f ? Util.Rand(0.05f, 0.25f) : Util.Rand(0.75f, 0.95f); FishRetarget = 1.1f; dashT = 0.7f; Snd.Play("whoosh", 1.2f); break;
                    case "heavy": heavyT = 2.6f; Snd.Play("thud"); break;
                    case "shrink": shrinkT = 3.2f; Snd.Play("crack"); break;
                    case "ink": inkT = 2.4f; Snd.Play("whoosh", 0.6f); break;
                    case "twin": twinT = 3.6f; Snd.Play("sparkle", 0.7f); break;
                    case "storm": stormT = 1.45f; stormX = Math.Clamp(FishX + Util.Rand(-0.16f, 0.16f), 0.05f, 0.95f); break;
                }
            }
        }
        MoveT = Math.Max(0, MoveT - dt);
        nextMove -= dt;
        if (nextMove <= 0 && warnT <= 0)
        {
            nextUp = Boss.Moves.Length == 1 ? Boss.Moves[0] : Util.Pick(Boss.Moves.Where(m => m != nextUp).ToArray());
            warnT = 0.7f; nextMove = Util.Rand(3.4f, 4.8f) - Phase * 0.55f;
            Snd.Play("bite", 0.7f);
        }
        return false;
    }
    float dashT;

    /// <summary>A round is won: it leaps out of the water, and comes back angrier. True when that was the last one.</summary>
    bool NextRound()
    {
        if (++Phase >= Rounds) return true;
        Progress = 0.4f; LeapT = 1.1f; FishSpeed *= 1.13f; nextMove = 1.8f; warnT = stormT = 0;
        Snd.Play("catch_rare"); Snd.Play("splash", 0.7f); S.Shake = 0.4f;
        for (int i = 0; i < 3; i++) Splash(Bob + new Vector2(Util.Rand(-18, 18), 0), new Color(235, 250, 255, 255));
        S.FloatAt(Phase == 1 ? "Two more!" : "One more!", S.Body.X, S.Body.Y - 36, Pal.Gold);
        return false;
    }

    /// <summary>The whole animal, out of the water for a moment.</summary>
    void DrawLeap(float cx, float cy)
    {
        if (Boss == null || State != "reel" || LeapT <= 0) return;
        float k = 1 - LeapT / 1.1f, z = MathF.Sin(k * MathF.PI) * 46, s = Boss.Id == "mother_of_tides" ? 3 : 2;
        bool right = Bob.X < S.Body.X;
        float x = Bob.X - cx + (k - 0.5f) * 60 * (right ? 1 : -1), y = Bob.Y - cy - z;
        Raylib.DrawEllipse((int)x, (int)(Bob.Y - cy + 4), 30 * s / 2, 8, new Color(10, 24, 48, 90));
        Raylib.BeginScissorMode(0, 0, Game.VW, (int)Math.Max(1, Bob.Y - cy + 6));
        FishArt.Draw(Boss.Id, null, new Rectangle(x, y, 48 * s, 32 * s), false, !right, null, new Vector2(24 * s, 16 * s), (k - 0.5f) * 90 * (right ? 1 : -1));
        Raylib.EndScissorMode();
        for (int i = 0; i < 10; i++) { float a = i * 1.7f + k * 5; Raylib.DrawRectangle((int)(x + MathF.Cos(a) * 26 * s / 2), (int)(y + MathF.Sin(a) * 18 + k * 20), 2, 2, new Color(235, 250, 255, 220)); }
    }

    void DrawBossTrack(Rectangle track, float t)
    {
        int W = (int)track.Width;
        if (twinT > 0)
        {
            int tx = Math.Clamp((int)(track.X + twinX * W) - 12, (int)track.X, (int)track.Right() - 24);
            Raylib.DrawTextureRec(FishArt.Silhouette(Catch.Fid), new Rectangle(0, 1, 24, 15), new Vector2(tx, track.Y + 1), Pal.A(Color.White, 215));
        }
        if (stormT > 0)
        {
            int sx = (int)(track.X + stormX * W);
            if (stormT > 0.35f) { bool on = (int)(t * 14) % 2 == 0; Raylib.DrawRectangle(sx - 7, (int)track.Y, 14, 16, Pal.A(Pal.Hex("ffe850"), on ? 150 : 70)); Pics.Icon("excl", sx, track.Y - 8); }
            else for (int k = 0; k < 8; k++) { int ox = (k * 7 + (int)(t * 60)) % 5 - 2; Raylib.DrawRectangle(sx + ox - 1, (int)track.Y - 12 + k * 4, 3, 4, k % 2 == 0 ? Color.White : Pal.Hex("ffe850")); }
        }
        if (inkT > 0)
        {
            float a = Math.Min(1, inkT * 2);
            for (int x = 0; x < W; x += 6)
            {
                float d = MathF.Abs(x / (float)W - (BarX + BarW / 2));
                Raylib.DrawRectangle((int)track.X + x, (int)track.Y, Math.Min(6, W - x), 16, Pal.A(Pal.Hex("140e28"), a * Math.Clamp(d * 5.5f - 0.1f, 0.15f, 0.97f)));
            }
        }
        if (shrinkT > 0) for (int i = 0; i < 5; i++) Raylib.DrawRectangle((int)(track.X + BarX * W + (i + 0.5f) * BarW * W / 5) - 1, (int)track.Y - 1, 2, 4, Pal.Hex("d8f6ff"));
    }

    /// <summary>The name plate, the three rounds and the trick that's coming.</summary>
    void DrawBossPlate(Rectangle panel, float t)
    {
        var f = Boss.Fish;
        int w = Math.Max(150, Text.Width(f.Name) + 84);
        var r = new Rectangle((int)(panel.CX() - w / 2), panel.Y - 27, w, 21);
        Ui.Panel(r, Style.Dark, false);
        FishArt.Draw(f.Id, null, new Rectangle(r.X + 3, r.Y + 2, 24, 16));
        Text.Draw(f.Name, r.X + 30, r.Y + 7, Pal.Rarity(f.Rarity));
        for (int i = 0; i < Rounds; i++) Pics.Icon("heart", r.Right() - 42 + i * 14, r.CY(), 1, i < Phase ? new Color(255, 255, 255, 50) : Color.White);
        string m = warnT > 0 ? nextUp : MoveT > 0 ? Move : null;
        if (m == null) return;
        string say = MoveName(m); int mw = Text.Width(say) + 26;
        var b = new Rectangle((int)(panel.CX() - mw / 2), r.Y - 20, mw, 15);
        Ui.RRect(b.Inflate(1), Pal.Outline); Ui.RRect(b, warnT > 0 && (int)(t * 12) % 2 == 0 ? Pal.Gold : Pal.Hex("d05040"));
        Pics.Icon(MoveIcon(m), b.X + 10, b.CY()); Text.Draw(say, b.X + 20, b.Y + 4, Color.White);
    }
}

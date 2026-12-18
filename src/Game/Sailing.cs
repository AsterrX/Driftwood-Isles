using System.Numerics;
using Raylib_cs;

namespace Driftwood;

/// <summary>Something floating on the open sea that can be scooped up.</summary>
public sealed class Flotsam
{
    public float X, Y, Ttl = 90, Phase;
    public string Kind;     // crate, barrel, bottle
}

/// <summary>Riding the boat: steering, momentum, coasts, getting in and out, and things found at sea.</summary>
public sealed partial class Session
{
    /// <summary>How each boat handles: turning (radians a second), pull (how fast it gets going), grip (how little it drifts).</summary>
    static (float turn, float pull, float grip) Handling(string id) => id switch
    {
        "rowboat" => (3.4f, 1.6f, 4.2f), "kayak" => (4.6f, 2.2f, 4.4f), "sailboat" => (2.9f, 1.2f, 3.4f), "skiff" => (3.6f, 2.0f, 2.6f),
        "icebreaker" => (2.5f, 1.0f, 4.6f), "swan" => (3.3f, 1.4f, 3.8f), "gondola" => (3.7f, 1.6f, 3.2f), "duckboat" => (4.2f, 1.9f, 2.4f), _ => (3.3f, 1.4f, 3.6f),
    };

    public float BoatSpeed() => Boat.Speed;
    public float BoatTop => Items.BoatById[P.Boat].Speed * SpeedMult * (1 + Perk("wheel"));
    public readonly List<Flotsam> Afloat = new();
    float paddleT, bumpT, flotsamT = 6, sprayT;

    static float WrapAngle(float a) { while (a > MathF.PI) a -= MathF.PI * 2; while (a < -MathF.PI) a += MathF.PI * 2; return a; }

    void MoveBoat(float dt, int mx, int my, bool boost)
    {
        var (turn, pull, grip) = Handling(P.Boat);
        float top = BoatTop, hx = MathF.Cos(Boat.Heading), hy = MathF.Sin(Boat.Heading);
        float along = Boat.Vx * hx + Boat.Vy * hy, across = -Boat.Vx * hy + Boat.Vy * hx;
        bool steer = mx != 0 || my != 0;
        bumpT = Math.Max(0, bumpT - dt);

        // a burst of wind: holds for a few seconds, then needs to come back
        Boat.Boosting = boost && steer && Boat.Wind > 0 && (Boat.Boosting || Boat.Wind > 0.25f);
        Boat.Wind = Math.Clamp(Boat.Wind + (Boat.Boosting ? -dt / 2.6f : dt / 6f * (1 + 2 * Perk("wheel"))), 0, 1);
        if (Boat.Boosting && boostT <= 0) { boostT = 1; Learn("boost"); }
        boostT -= dt;
        if (Boat.Boosting) { top *= 1.5f; pull *= 2; }

        float want = 0, brake = 0.5f;
        if (steer)
        {
            float diff = WrapAngle(MathF.Atan2(my, mx) - Boat.Heading);
            // boats answer the rudder better once they're moving
            float rate = turn * (0.65f + 0.35f * Math.Min(1, MathF.Abs(along) / 50));
            float step = Math.Clamp(diff * 5, -rate, rate) * dt;
            Boat.Heading = WrapAngle(Boat.Heading + step);
            Boat.Turning += (Math.Clamp(diff, -1, 1) - Boat.Turning) * Math.Min(1, dt * 6);
            // a fast boat leans off the wind to make a tight turn
            float lean = MathF.Abs(diff);
            want = top * Math.Max(0.12f, MathF.Cos(Math.Min(lean * 1.15f, 1.5f)));
            if (along > want) brake = 1.1f + lean * 1.5f;
        }
        else Boat.Turning -= Boat.Turning * Math.Min(1, dt * 4);

        // pull towards the wanted speed, coast to a stop without it, and let the keel eat sideways drift
        along = steer ? Util.Approach(along, want, top * pull * dt * (along > want ? brake / pull : 1)) : along * MathF.Exp(-1.5f * dt);
        across *= MathF.Exp(-grip * dt);
        hx = MathF.Cos(Boat.Heading); hy = MathF.Sin(Boat.Heading);
        Boat.Vx = along * hx - across * hy; Boat.Vy = along * hy + across * hx;
        if (!steer && Boat.Speed < 2) Boat.Vx = Boat.Vy = 0;
        SlideAlong(dt);
        Pl.X = Boat.X; Pl.Y = Boat.Y;
        // the sailor only looks another way once the boat has clearly turned, so a diagonal course doesn't make them twitch
        bool wide = Pl.Face is Dir.Left or Dir.Right;
        if (wide ? MathF.Abs(hy) > MathF.Abs(hx) * 1.3f : MathF.Abs(hx) > MathF.Abs(hy) * 1.05f) wide = !wide;
        Pl.Face = wide ? (hx > 0 ? Dir.Right : Dir.Left) : hy > 0 ? Dir.Down : Dir.Up;

        float sp = Boat.Speed;
        bool rows = P.Boat is "rowboat" or "kayak";
        float rowBefore = Boat.Row;
        if (steer) Learn("sail");
        if (steer) Boat.Row += dt * (P.Boat == "kayak" ? 6.5f : 4.6f) * (Boat.Boosting ? 1.5f : 1);
        paddleT -= dt;
        if (rows ? steer && (int)(Boat.Row / (MathF.PI * 2)) != (int)(rowBefore / (MathF.PI * 2)) : sp > 30 && steer && paddleT <= 0)
        {
            paddleT = 1.1f;
            Snd.PlayVar(rows ? "paddle" : "whoosh", 0.1f, rows ? 0.7f : 0.35f);
        }
        Boat.UpdateWake(dt);
        sprayT -= dt;
        if (sp > 70 && sprayT <= 0)
        {
            sprayT = Boat.Boosting ? 0.02f : 0.07f;
            float L = BoatArt.Length(P.Boat), side = Util.Chance(0.5) ? 1 : -1;
            Parts.Add(new Particle
            {
                X = Boat.X + hx * L * 0.8f - hy * side * 4, Y = Boat.Y + hy * L * 0.6f + hx * side * 3,
                Vx = Boat.Vx * 0.45f - hy * side * Util.Rand(15, 35), Vy = Boat.Vy * 0.45f + hx * side * Util.Rand(10, 25) - Util.Rand(12, 30),
                Life = 0.4f, Max = 0.4f, G = 130, C = new Color(240, 250, 255, 230), Kind = "drop", Size = Util.Chance(0.3) ? 2 : 1,
            });
        }
        sailed += sp * dt;
        if (sailed > 160) { P.AddStat("sailed", (long)(sailed / 16)); sailed %= 16; }
        ScoopFlotsam();
    }
    float sailed, boostT;

    /// <summary>Moves the boat; against a coast it glides along instead of stopping dead.</summary>
    void SlideAlong(float dt)
    {
        float nx = Boat.X + Boat.Vx * dt, ny = Boat.Y + Boat.Vy * dt;
        if (!SeaBlocked(nx, ny)) { Boat.X = nx; Boat.Y = ny; return; }
        if (SealAhead(nx, ny) is Seal wall) SealHint(wall);
        float sp = Boat.Speed, a = MathF.Atan2(Boat.Vy, Boat.Vx);
        for (int k = 1; k <= 8; k++)
            for (int d = -1; d <= 1; d += 2)
            {
                float b = a + d * k * 0.19f, keep = MathF.Cos(k * 0.19f), vx = MathF.Cos(b) * sp * keep, vy = MathF.Sin(b) * sp * keep;
                if (sp * keep < 1 || SeaBlocked(Boat.X + vx * dt, Boat.Y + vy * dt)) continue;
                if (k >= 4) Bump(sp);
                Boat.X += vx * dt; Boat.Y += vy * dt;
                Boat.Vx = vx; Boat.Vy = vy;
                return;
            }
        Bump(sp);
        Boat.Vx *= -0.2f; Boat.Vy *= -0.2f;
        if (W.BoatBlocked(Boat.Hull(Boat.X, Boat.Y))) Unstick();
    }

    void Bump(float sp)
    {
        if (sp < 55 || bumpT > 0) return;
        bumpT = 0.5f;
        Snd.PlayVar("bump", 0.1f, Math.Min(1, sp / 150));
        Shake = Math.Max(Shake, 0.12f);
        for (int i = 0; i < 8; i++) Parts.Add(new Particle { X = Boat.X + Boat.Vx * 0.12f + Util.Rand(-5, 5), Y = Boat.Y + Boat.Vy * 0.1f, Vx = Util.Rand(-35, 35), Vy = Util.Rand(-50, -15), G = 150, Life = 0.45f, Max = 0.45f, C = new Color(240, 250, 255, 255), Kind = "drop" });
    }

    /// <summary>Finds the closest open water, for saves made before the coast changed.</summary>
    void Unstick()
    {
        for (float r = 4; r < 400; r += 4)
            for (int k = 0; k < 24; k++)
            {
                float a = k * MathF.PI / 12, x = Boat.X + MathF.Cos(a) * r, y = Boat.Y + MathF.Sin(a) * r;
                if (!W.BoatBlocked(Boat.Hull(x, y))) { Boat.X = x; Boat.Y = y; return; }
            }
    }

    // ------------------------------------------------------------------ in and out
    public void Board()
    {
        if (Boat.Id != P.Boat) Boat.Id = P.Boat;
        Boat.Vx = Boat.Vy = 0;
        Pl.Swimming = false;
        Pl.Turn(Boat.X - Pl.X, Boat.Y - Pl.Y);
        StartHop(new Vector2(Boat.X, Boat.Y) + BoatArt.Seat(Boat.Id, Boat.Heading));
        Pl.HopDone = () =>
        {
            P.InBoat = true;
            Boat.Occupied = true;
            Pl.X = Boat.X; Pl.Y = Boat.Y;
            RememberPositions();
            Snd.Play("board");
            for (int i = 0; i < 8; i++) Parts.Add(new Particle { X = Boat.X + Util.Rand(-14, 14), Y = Boat.Y + 5, Vx = Util.Rand(-25, 25), Vy = Util.Rand(-35, -10), G = 140, Life = 0.4f, Max = 0.4f, C = new Color(240, 250, 255, 230), Kind = "drop" });
        };
    }

    /// <summary>The best place to hop ashore from here, or null.</summary>
    public Vector2? LandingSpot()
    {
        Vector2? best = null; float bd = 9999;
        for (int ty = (int)(Boat.Y / 16) - 3; ty <= (int)(Boat.Y / 16) + 3; ty++)
            for (int tx = (int)(Boat.X / 16) - 3; tx <= (int)(Boat.X / 16) + 3; tx++)
            {
                if (!W.Walkable(tx, ty)) continue;
                var c = new Vector2(tx * 16 + 8, ty * 16 + 10);
                float d = Vector2.Distance(c, new Vector2(Boat.X, Boat.Y));
                if (d >= bd || d >= 48 || W.Collides(Pl.Feet(c.X, c.Y))) continue;
                bd = d; best = c;
            }
        return best;
    }

    /// <summary>Open water right beside the boat, to jump into.</summary>
    Vector2? SplashSpot()
    {
        for (int k = 0; k < 16; k++)
        {
            float a = Boat.Heading + MathF.PI / 2 + k * MathF.PI / 8, x = Boat.X + MathF.Cos(a) * 24, y = Boat.Y + MathF.Sin(a) * 18 + 4;
            if (W.SwimmablePx(x, y - 2) && !W.Collides(Pl.Feet(x, y), true) && SealOver(x, y) == null) return new Vector2(x, y);
        }
        return null;
    }

    void TryDisembark()
    {
        // no shore close by: jump in and swim
        if ((LandingSpot() ?? SplashSpot()) is not Vector2 best) { Snd.Play("error"); Toast("No room to hop out here.", Pal.Paper, "anchor"); return; }
        var from = Boat.Seat(Time);
        P.InBoat = false;
        Boat.Occupied = false;
        Boat.Vx *= 0.2f; Boat.Vy *= 0.2f;
        Pl.X = from.X; Pl.Y = from.Y;
        Pl.Turn(best.X - Boat.X, best.Y - Boat.Y);
        RememberPositions();
        StartHop(best);
        Boat.Vx = Boat.Vy = 0;
    }

    public void CallBoat(string region, bool tell = true)
    {
        var d = W.Docks.First(k => k.Region == region);
        Boat.Id = P.Boat;
        Boat.X = d.Moor.X; Boat.Y = d.Moor.Y; Boat.Vx = Boat.Vy = 0; Boat.Wake.Clear();
        Boat.Heading = d.MoorVertical ? MathF.Sign(d.Moor.Y - d.PostPos.Y) * MathF.PI / 2 : d.Moor.X > d.PostPos.X ? 0 : MathF.PI;
        if (!tell) return;
        Snd.Play("whoosh");
        Burst(Boat.X, Boat.Y, new Color(240, 250, 255, 255), 14, 30);
        Toast($"Here it comes!", Pal.Paper, "boat");
    }

    // ------------------------------------------------------------------ flotsam
    void UpdateFlotsam(float dt)
    {
        foreach (var f in Afloat)
        {
            f.Ttl -= dt;
            f.X += MathF.Sin(Time * 0.3f + f.Phase) * 3 * dt; f.Y += MathF.Cos(Time * 0.23f + f.Phase) * 2 * dt;
        }
        Afloat.RemoveAll(f => f.Ttl <= 0 || Vector2.DistanceSquared(new(f.X, f.Y), new(Pl.X, Pl.Y)) > 900 * 900);
        if (!InBoat) return;
        flotsamT -= dt * (0.25f + Boat.Speed / 130);
        if (flotsamT > 0 || Afloat.Count >= 4) return;
        // ahead of the boat, just out of sight, so sailing somewhere always turns something up
        float a = Boat.Heading + Util.Rand(-0.7f, 0.7f), r = MathF.Max(Game.VW, Game.VH) * Util.Rand(0.55f, 0.8f);
        float x = Boat.X + MathF.Cos(a) * r, y = Boat.Y + MathF.Sin(a) * r * 0.7f;
        if (y > (World.SeaH - 4) * 16 || W.BoatBlocked(Boat.Hull(x, y)) || W.ZoneAt(x, y) is null or "abyss") return;
        flotsamT = Util.Rand(5, 10);
        Afloat.Add(new Flotsam { X = x, Y = y, Phase = Util.Rand(0, 6), Kind = Util.Weighted(new[] { "crate", "barrel", "bottle" }, new double[] { 5, 3, 1 }) });
    }

    void ScoopFlotsam()
    {
        for (int i = Afloat.Count - 1; i >= 0; i--)
        {
            var f = Afloat[i];
            if (MathF.Abs(f.X - Boat.X) > 20 || MathF.Abs(f.Y - Boat.Y) > 16) continue;
            Afloat.RemoveAt(i);
            P.AddStat("flotsam");
            Burst(f.X, f.Y - 3, f.Kind == "bottle" ? Pal.Hex("a0f0c0") : Pal.Hex("c89a62"), 12, 55);
            Snd.PlayVar(f.Kind == "bottle" ? "sparkle" : "crack", 0.08f, 0.8f);
            string got;
            if (f.Kind == "bottle")
            {
                var b = new FishItem { Fid = "message_bottle", W = 0.5f, Value = FishData.ById["message_bottle"].Value, Uid = P.NextUid++, Day = P.Day };
                if (P.Bag.Count < BagCap) { P.Bag.Add(b); got = "Message Bottle"; } else { P.Coins += 40; got = "+40c"; }
            }
            else if (f.Kind == "barrel")
            {
                var bait = Util.Weighted(new[] { "worm", "shrimp", "glow", "golden" }, new double[] { 6, 4, 2, 0.5 });
                got = GiveReward($"bait:{bait}:{(bait == "worm" ? 5 : bait == "golden" ? 1 : 2)}");
            }
            else
            {
                int c = (int)(Util.RandI(12, 30) * (1 + P.Level * 0.12f));
                if (Util.Chance(Rod.Ability == "Beachcomber" ? 0.3 : 0.15)) { got = GiveReward($"item:crate_{PickCrate(Progress, Util.Rng)}:1"); P.AddStat("crates_found"); Snd.Play("chest"); }
                else { P.Coins += c; got = $"+{c}c"; Snd.Play("coin"); }
            }
            FloatAt(got, f.X, f.Y - 14, Pal.Gold);
            AddXp(4);
        }
    }
}

/// <summary>A leap out of the water.</summary>
public sealed class Leap
{
    public string Kind;          // dolphin, whale or a fish id
    public float X, Y, Vx, Vy, T, Len, High;
    public bool Right, Splashed;
}

public sealed partial class Session
{
    public readonly List<Leap> SeaLife = new();
    float dolphinT = 14, whaleT = 60, fishJumpT = 4;

    public void Hearts(float x, float y, int n)
    {
        for (int i = 0; i < n; i++) Parts.Add(new Particle { X = x + Util.Rand(-6, 6), Y = y, Vx = Util.Rand(-6, 6), Vy = -18 - i * 6, Life = 1.3f, Max = 1.3f, Kind = "heart" });
    }

    void SeaSplash(float x, float y, int n)
    {
        for (int i = 0; i < n; i++) Parts.Add(new Particle { X = x + Util.Rand(-4, 4), Y = y, Vx = Util.Rand(-30, 30), Vy = Util.Rand(-55, -18), G = 150, Life = 0.5f, Max = 0.5f, C = new Color(240, 250, 255, 240), Kind = "drop" });
        Parts.Add(new Particle { X = x, Y = y, Life = 0.6f, Max = 0.6f, C = new Color(235, 250, 255, 255), Kind = "ring" });
    }

    void UpdateSea(float dt)
    {
        for (int i = SeaLife.Count - 1; i >= 0; i--)
        {
            var d = SeaLife[i];
            float before = d.T;
            d.T += dt;
            if (d.T < 0) continue;
            if (before < 0 && d.Kind != "whale") { SeaSplash(d.X, d.Y, d.Kind == "dolphin" ? 8 : 4); if (d.Kind == "dolphin") Snd.PlayVar("splash", 0.15f, 0.35f); }
            d.X += d.Vx * dt; d.Y += d.Vy * dt;
            if (d.Kind == "whale" && d.T / d.Len is > 0.15f and < 0.6f && Util.Chance(dt * 70))
                Parts.Add(new Particle { X = d.X + (d.Right ? 12 : -12), Y = d.Y - 14, Vx = Util.Rand(-14, 14), Vy = Util.Rand(-95, -60), G = 150, Life = 0.9f, Max = 0.9f, C = new Color(240, 250, 255, 230), Kind = "drop", Size = 2 });
            if (d.T >= d.Len) { if (d.Kind != "whale") SeaSplash(d.X, d.Y, d.Kind == "dolphin" ? 10 : 4); SeaLife.RemoveAt(i); }
        }
        if (InCave) return;
        // a pod keeps up with a fast boat
        if (InBoat && Boat.Speed > 70)
        {
            dolphinT -= dt;
            if (dolphinT <= 0)
            {
                dolphinT = Util.Rand(16, 38);
                int side = Util.Chance(0.5) ? 1 : -1;
                float hx = MathF.Cos(Boat.Heading), hy = MathF.Sin(Boat.Heading);
                for (int k = 0; k < 3; k++)
                    for (int hop = 0; hop < 3; hop++)
                    {
                        float ahead = 20 - k * 22, off = side * (44 + k * 13), wait = 0.2f + k * 0.28f + hop * 1.25f;
                        var d = new Leap
                        {
                            Kind = "dolphin", Len = 0.85f, High = 17, T = -wait, Vx = Boat.Vx * 1.05f, Vy = Boat.Vy * 1.05f, Right = Boat.Vx >= 0,
                            X = Boat.X + hx * ahead - hy * off + Boat.Vx * wait, Y = Boat.Y + hy * ahead + hx * off * 0.8f + Boat.Vy * wait,
                        };
                        if (W.In((int)(d.X / 16), (int)(d.Y / 16)) && W.ZoneAt(d.X, d.Y) is "ocean" or "deep" or "coast" or "reef") SeaLife.Add(d);
                    }
            }
        }
        if (InBoat)
        {
            whaleT -= dt;
            if (whaleT <= 0)
            {
                whaleT = Util.Rand(70, 150);
                float a = Util.Rand(0, 6.28f), x = Boat.X + MathF.Cos(a) * 130, y = Boat.Y + MathF.Sin(a) * 75;
                if (W.ZoneAt(x, y) == "deep") { SeaLife.Add(new Leap { Kind = "whale", X = x, Y = y, Len = 6, Vx = Util.Chance(0.5) ? 7 : -7, Right = Util.Chance(0.5) }); Snd.PlayVar("surge", 0.1f, 0.5f); }
            }
        }
        // little fish jump wherever there's water in view
        fishJumpT -= dt;
        if (fishJumpT <= 0)
        {
            fishJumpT = Util.Rand(2.5f, 7);
            float x = CamX + Util.Rand(10, Game.VW - 10), y = CamY + Util.Rand(10, Game.VH - 10);
            var z = W.ZoneAt(x, y);
            if (z is null or "lava" or "abyss" || W.ZoneAt(x + 14, y) != z) return;
            var pool = FishData.ByZone[z].Where(f => f.Rarity is "Common" or "Uncommon" && f.WMax < 12).ToList();
            if (pool.Count > 0) { bool r = Util.Chance(0.5); SeaLife.Add(new Leap { Kind = Util.Pick(pool).Id, X = x, Y = y, Len = 0.6f, High = 13, Vx = r ? 22 : -22, Right = r, T = -0.01f }); }
        }
    }
}

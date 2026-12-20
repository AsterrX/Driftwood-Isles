using System.Numerics;
using Raylib_cs;

namespace Driftwood;

public sealed class CatchResult
{
    public FishItem Item;
    public string Zone;
    public bool New, Record, Kept, Snapped;
    public int Xp;
    public string Note2, Crate;
    public float MaxKg;
}

public sealed partial class Fishing
{
    readonly Session S;
    public string State = "idle";
    public float T, Power;
    public Vector2 Aim = new(0, 1);
    public Vector2 Bob, CastFrom, CastTo;
    public string Zone;
    public Hotspot Hotspot;
    public bool Perfect;
    public FishItem Catch;
    float nibble, nibbleT, zoneLabel;
    readonly List<Vector3> ripples = new();   // x, y, age
    // reel
    public float BarX, BarW, BarV, FishX, FishTarget, FishSpeed, FishRetarget, Progress, Gain, Loss, ShakeT, TickT, ReelT, SnapAt;
    public bool Freeze;

    public Fishing(Session s) { S = s; }

    public bool Busy => State != "idle";
    RodDef Rod => S.Rod;

    // ------------------------------------------------------------------ how the rod is held
    // The rod is a stick in the hand that tilts between straight ahead (0), straight up (90) and over the shoulder (150).
    // It leans along the direction you're aiming, so it looks right from every side.
    float pitch = 75, bend, carry = 1;
    const float RodLen = 24;

    float PitchGoal() => State switch
    {
        "charge" => 72 + Power * 54,      // wound up and back over the shoulder, not flat behind you
        "cast" => T < 0.1f ? 8 : 30,
        "wait" => nibble > 0 ? 28 : 34,
        "bite" => 24,
        "reel" => Rising ? 40 + 3 * MathF.Sin(S.Time * 34) : 58 + 8 * MathF.Sin(S.Time * 5),
        "haul" => haulBoss && HaulT < BossPull ? 66 + 5 * MathF.Sin(S.Time * 32) : 130,
        _ => 75,
    };

    void UpdatePose(float dt)
    {
        S.Pl.Holding = State != "idle";
        float goal = PitchGoal(), rate = State == "cast" ? 34 : State == "charge" ? 18 : 12;
        pitch += (goal - pitch) * Math.Min(1, dt * rate);
        float b = State switch { "reel" => 6.5f + 1.5f * MathF.Sin(S.Time * 19), "bite" => 4.5f + MathF.Sin(S.Time * 30), "wait" => nibble > 0 ? 2.5f : 0.8f, _ => 0 };
        bend += (b - bend) * Math.Min(1, dt * 16);
        // just carrying it: blend into the carrying pose (and quickly out of it when you start a cast)
        carry += ((State == "idle" ? 1 : 0) - carry) * Math.Min(1, dt * (State == "idle" ? 9 : 22));
        // a magic rod you aren't using floats along after you
        if (Rod != null && Floats)
        {
            var fg = FloatGoal();
            if (Vector2.Distance(floatAt, fg) > 90) floatAt = fg;
            floatAt += (fg - floatAt) * Math.Min(1, dt * (S.Pl.Moving ? 10 : 5));     // close behind while walking, drifting when you stop
            if (!S.RodSelected && Util.Chance(dt * 2.5f))
                S.Parts.Add(new Particle { X = floatAt.X + Util.Rand(-5, 5), Y = floatAt.Y + Util.Rand(-14, 8), Life = 0.6f, Max = 0.6f, C = Color.White, Kind = "glint" });
        }
    }

    // ------------------------------------------------------------------ when it's put away
    /// <summary>Rods with a bit of magic in them float beside you when you aren't holding them; the rest go on your back.</summary>
    static readonly HashSet<string> Floaty = new() { "phantom", "moon", "abyss", "tidecaller", "starlight", "prism", "storm", "leviathan", "skyline" };
    public bool Floats => Rod != null && Floaty.Contains(Rod.Id);
    Vector2 floatAt;
    public Vector2 FloatSpot => floatAt;

    /// <summary>The floating rod is on the far side of you, so you're drawn over it.</summary>
    bool floatBehind;

    Vector2 FloatGoal()
    {
        var side = S.Pl.Face switch { Dir.Down => new Vector2(14, -20), Dir.Up => new Vector2(-14, -20), Dir.Right => new Vector2(-15, -18), _ => new Vector2(15, -18) };
        floatBehind = false;
        if (S.Pl.Moving)
        {
            // walking, it trails along behind you: over your shoulder going down, below and in front going up, at your back going sideways
            var v = S.Pl.FaceVec;
            float off = MathF.Abs(v.X) < 0.3f ? (v.Y > 0 ? 10 : -10) : 0;
            side = new Vector2(-v.X * 7 + off, -20 - v.Y * 4);
            floatBehind = v.Y > -0.3f;
        }
        return new Vector2(S.Pl.X, S.Pl.Y - S.Pl.Lift - (S.Pl.Look?.Lift ?? 0)) + side + new Vector2(0, MathF.Sin(S.Time * 2.2f) * 2);
    }

    /// <summary>Slung across the back like a sword: the handle at one hip, the tip up past the other shoulder.</summary>
    (Vector2 hand, Vector2 tip) Stowed()
    {
        var b = new Vector2(S.Pl.X, S.Pl.Y - S.Pl.Lift - (S.Pl.Look?.Lift ?? 0));
        if (S.Pl.Moving) b.Y -= MathF.Abs(MathF.Sin(S.Time * 9.5f)) * 1f;
        return S.Pl.Face switch
        {
            Dir.Down => (b + new Vector2(-10, -4), b + new Vector2(12, -36)),
            Dir.Up => (b + new Vector2(10, -4), b + new Vector2(-12, -36)),
            Dir.Right => (b + new Vector2(1, -5), b + new Vector2(-13, -35)),
            _ => (b + new Vector2(-1, -5), b + new Vector2(13, -35)),
        };
    }

    void DrawPutAway(Vector2 o)
    {
        if (Floats)
        {
            float wob = MathF.Sin(S.Time * 1.3f) * 3;
            var hand = floatAt + new Vector2(-2, 11) - o; var tip = floatAt + new Vector2(3 + wob, -13) - o;
            Raylib.DrawEllipse((int)(floatAt.X - o.X), (int)(S.Pl.Y - S.Pl.Lift - o.Y + 1), 5, 2, new Color(20, 20, 40, 60));     // its shadow on the ground
            RodArt.DrawHeld(Rod, hand, Vector2.Lerp(hand, tip, 0.6f), tip, S.Time, false);
            return;
        }
        var (h, t) = Stowed();
        h -= o; t -= o;
        RodArt.DrawHeld(Rod, h, Vector2.Lerp(h, t, 0.6f), t, S.Time, false);
    }

    Vector2 RodAim => State == "idle" ? Player.Vec(S.Pl.Face) : Aim;   // carrying it ignores the lean: it stays at their side

    /// <summary>The hand, the middle of the rod and its tip, in world pixels, and whether it's on the far side of the body.</summary>
    (Vector2 hand, Vector2 mid, Vector2 tip, bool behind) Pose()
    {
        var body = S.Body;
        var f = S.Pl.Face;
        bool idle = State == "idle" || S.Pl.Moving;
        int lean = f is Dir.Down or Dir.Up ? S.Pl.Lean : 0;
        var hand = body + (f switch { Dir.Down => new Vector2(idle ? 6 : 1, idle ? -7 : -8), Dir.Up => new Vector2(6, -9), Dir.Right => new Vector2(idle ? 1 : 5, idle ? -7 : -10), _ => new Vector2(idle ? -1 : -5, idle ? -7 : -10) });
        // carried on a diagonal, it's in the hand on the side you're heading
        if (lean != 0 && idle) hand = body + new Vector2(lean * (f == Dir.Up ? 6 : 5), f == Dir.Up ? -9 : -7);
        hand.Y += S.InBoat ? 5 : -3;        // sitting down or standing up
        hand.Y -= S.Pl.Look?.Lift ?? 0;     // taller anglers hold it higher
        var aim = RodAim;
        float a = pitch * MathF.PI / 180, ahead = MathF.Cos(a), up = MathF.Sin(a);
        // facing us or away, the rod stays out to the side so the head and legs never hide it
        float side = f is Dir.Down or Dir.Up ? 0.45f : 0;
        if (f == Dir.Down) side += 1.1f * Math.Max(0, -ahead);      // wound back over the shoulder, well clear of the hat
        // held out towards us it points down the screen; swung back behind someone facing away, it mostly rises
        bool backAway = f == Dir.Up && ahead < 0;
        float toUs = backAway ? 0 : Math.Max(0, ahead * aim.Y);
        var dir = new Vector2(ahead * aim.X + side, ahead * aim.Y * (backAway ? 0.3f : 0.8f) - up * (1 - 0.75f * toUs));
        if (dir.LengthSquared() > 1) dir = Vector2.Normalize(dir);
        var rod = dir * RodLen;
        // carrying it: at your side, tip forward and up, swaying a little as you walk
        if (carry > 0.01f)
        {
            float sway = S.Pl.Moving ? MathF.Sin(S.Time * 11) * 0.07f : MathF.Sin(S.Time * 1.7f) * 0.025f;
            var c = lean != 0 ? new Vector2(lean * (f == Dir.Up ? 0.55f : 0.7f), f == Dir.Up ? -0.83f : -0.71f)
                : f switch { Dir.Right => new Vector2(0.74f, -0.67f), Dir.Left => new Vector2(-0.74f, -0.67f), _ => new Vector2(0.36f, -0.93f) };
            float cs = MathF.Cos(sway), sn = MathF.Sin(sway);
            c = new Vector2(c.X * cs - c.Y * sn, c.X * sn + c.Y * cs);
            rod = Vector2.Lerp(rod, c * 21, carry);
        }
        var mid = hand + rod * 0.6f;
        var tip = hand + rod;
        if (bend > 0.3f && State != "idle")
        {
            var pull = Bob - tip;
            if (pull.LengthSquared() > 1) tip += Vector2.Normalize(pull) * bend;
        }
        return (hand, mid, tip, carry > 0.5f ? f == Dir.Up : ahead * aim.Y < -0.12f || (f is Dir.Left or Dir.Right && ahead < -0.1f));
    }

    Vector2 Tip() => Pose().tip;

    /// <summary>Copies what a friend is doing, for their puppet.</summary>
    public void Act(Moment m, float dt)
    {
        if (m.AimX != 0 || m.AimY != 0) Aim = Vector2.Normalize(new Vector2(m.AimX, m.AimY));
        Power = m.Power;
        if (m.Fishing != State)
        {
            T = 0;
            if (m.Fishing == "cast") { CastFrom = Tip(); CastTo = new Vector2(m.BobX, m.BobY); }
            if (m.Fishing == "bite") ripples.Add(new Vector3(m.BobX, m.BobY, 0));
            State = m.Fishing;
        }
        T += dt;
        if (State is "wait" or "bite" or "reel")
        {
            Bob = new Vector2(m.BobX, m.BobY);
            if (Util.Chance(dt * (State == "reel" ? 5 : 0.7f))) ripples.Add(new Vector3(Bob, 0));
        }
        for (int i = ripples.Count - 1; i >= 0; i--) { var r = ripples[i]; r.Z += dt; if (r.Z > 1.2f) ripples.RemoveAt(i); else ripples[i] = r; }
        UpdatePose(dt);
    }

    /// <summary>
    /// The "!" over your head when something bites, in the colour of what's on the line: a plain one for the everyday
    /// fish, coloured from uncommon up, a double one from epic, and a glow for the rarest.
    /// </summary>
    public static void BiteMark(float x, float y, string rarity, float t)
    {
        int tier = rarity == null ? 0 : Math.Max(0, Array.IndexOf(FishData.Rarities, rarity));
        if (tier == 0) { Ui.Bubble(x, y, "!", Pal.Red); return; }      // common fish and junk: the old red one
        var c = Pal.Rarity(rarity);
        string mark = tier >= 3 ? "!!" : "!";
        int w = Math.Max(9, Text.Width(mark) + 6);
        var r = new Rectangle((int)(x - w / 2), (int)(y - 15), w, 11);
        // the rare ones shine: a soft pulse round the bubble, and a few sparks from legendary up
        if (tier >= 2)
        {
            float pulse = 0.5f + 0.5f * MathF.Sin(t * 10);
            for (int i = 3; i >= 1; i--) Ui.RRect(r.Inflate(i + (int)(pulse * 2)), Pal.A(c, 0.13f * (4 - i) * (0.5f + 0.5f * pulse)));
        }
        if (tier >= 4)
            for (int i = 0; i < 4; i++)
            {
                float a = t * 3 + i * MathF.PI / 2, d = 11 + MathF.Sin(t * 7 + i) * 2;
                int sx = (int)(r.CX() + MathF.Cos(a) * d * 1.2f), sy = (int)(r.CY() + MathF.Sin(a) * d * 0.8f);
                Raylib.DrawRectangle(sx, sy - 1, 1, 3, Pal.Mix(c, Color.White, 0.6f)); Raylib.DrawRectangle(sx - 1, sy, 3, 1, Pal.Mix(c, Color.White, 0.6f));
            }
        Ui.RRect(r.Inflate(1), Pal.Outline);
        Ui.RRect(r, c);
        Raylib.DrawRectangle((int)r.X + 2, (int)r.Y + 1, (int)r.Width - 4, 1, Pal.A(Color.White, 0.45f));   // a glint along the top
        Raylib.DrawTriangle(new Vector2(x - 3, r.Bottom()), new Vector2(x, r.Bottom() + 4), new Vector2(x + 4, r.Bottom()), Pal.Outline);
        Raylib.DrawTriangle(new Vector2(x - 2, r.Bottom() - 1), new Vector2(x, r.Bottom() + 2), new Vector2(x + 2, r.Bottom() - 1), c);
        Text.DrawOutlined(mark, r.CX(), r.Y + 2, Color.White, Pal.A(Pal.Outline, 0.8f), 1, Align.Center);
    }

    public bool RodBehind => Rod != null && !S.RodSelected ? (Floats ? floatBehind : S.Pl.Face != Dir.Up) : Pose().behind;

    /// <summary>Draws the rod in the hands. Called before or after the player, depending on RodBehind.</summary>
    public void DrawRod(float cx, float cy)
    {
        var o = new Vector2(cx, cy);
        if (Rod == null || S.Pl.Swimming || (S.InBoat && State == "idle")) return;
        if (!S.RodSelected) { DrawPutAway(o); return; }
        var (hand, mid, tip, _) = Pose();
        hand -= o; mid -= o; tip -= o;
        RodArt.DrawHeld(Rod, hand, mid, tip, S.Time, State == "reel");
        Grip(hand);
        if (State == "idle" && carry > 0.6f)
        {
            // the line runs back from the tip to the bobber, clipped to the rod just above the hand, sagging a little
            var clip = Vector2.Lerp(hand, tip, 0.28f) + new Vector2(0, 1);
            float sag = 2 + MathF.Sin(S.Time * (S.Pl.Moving ? 9 : 2.2f)) * (S.Pl.Moving ? 1.2f : 0.4f);
            var lineCol = Pal.A(Pal.Hex(Rod.LineA), 150);
            var halfway = Vector2.Lerp(tip, clip, 0.5f) + new Vector2(0, sag);
            Raylib.DrawLineV(tip, halfway, lineCol); Raylib.DrawLineV(halfway, clip, lineCol);
            Raylib.DrawRectangle((int)clip.X - 2, (int)clip.Y - 1, 4, 4, Pal.Outline);
            Raylib.DrawRectangle((int)clip.X - 1, (int)clip.Y, 2, 1, Pal.Red); Raylib.DrawRectangle((int)clip.X - 1, (int)clip.Y + 1, 2, 1, Color.White);
        }
    }

    /// <summary>A small fist round the handle, so the rod is held, not stuck on. Facing away, the body hides it.</summary>
    void Grip(Vector2 at)
    {
        if (S.Pl.Face == Dir.Up || S.Pl.Look == null) return;
        int x = (int)MathF.Round(at.X), y = (int)MathF.Round(at.Y);
        var skin = Pal.Hex(S.Pl.Look.Skin);
        Raylib.DrawRectangle(x - 2, y - 2, 4, 4, Pal.Outline);
        Raylib.DrawRectangle(x - 1, y - 1, 2, 2, skin);
        Raylib.DrawRectangle(x - 1, y - 1, 1, 1, Pal.Mix(skin, Color.White, 0.3f));
    }

    public void Cancel(string msg = null)
    {
        if (msg != null) S.Toast(msg, Pal.Paper);
        State = "idle";
        Catch = null; Boss = null; RiseT = -1; haul = null;
    }

    public void Press(Vector2? aimWorld)
    {
        switch (State)
        {
            case "idle":
                if (aimWorld.HasValue)
                {
                    var d = aimWorld.Value - new Vector2(S.Pl.X, S.Pl.Y - 6);
                    if (d.Length() < 1) d = S.Pl.FaceVec;
                    Aim = Vector2.Normalize(d);
                    S.Pl.Turn(d.X, d.Y);
                }
                else Aim = S.Pl.FaceVec;
                State = "charge"; T = 0; Power = 0;
                break;
            case "wait":
                Cancel();
                Snd.Play("click");
                break;
            case "bite":
                StartReel();
                break;
        }
    }

    public void Release()
    {
        if (State == "charge") Cast();
    }

    void Cast()
    {
        Perfect = Power > 0.92f;
        float dist = 20 + Power * (Rod.Ability == "Thin Air" ? 112 : 80);
        CastFrom = Tip();
        float tx = Math.Clamp(S.Pl.X + Aim.X * dist, 4, World.W * 16 - 4);
        float ty = Math.Clamp(S.Pl.Y - 4 + Aim.Y * dist, 4, World.H * 16 - 4);
        CastTo = new Vector2(tx, ty);
        S.Learn("cast");
        State = "cast"; T = 0;
        Snd.PlayVar("cast", 0.06f);
        if (Rod.Id == "duck") Snd.PlayVar("quack", 0.1f, 0.5f);
        if (Perfect) { S.FloatAt("Perfect!", S.Pl.X, S.Pl.Y - 44, Pal.Gold); S.P.AddStat("perfects"); }
    }

    void Land()
    {
        Bob = CastTo;
        byte tile = S.W.WaterTypePx(Bob.X, Bob.Y);
        if (tile == 255)
        {
            Snd.Play("thud");
            Cancel();
            S.FloatAt("?", Bob.X, Bob.Y - 8, Pal.White);
            return;
        }
        if (S.SealOver(Bob.X, Bob.Y) != null)
        {
            Snd.PlayVar("whoosh", 0.1f);
            Cancel("The wild weather swallows your line!");
            return;
        }
        // can't land on your own boat
        if (S.InBoat && Raylib.CheckCollisionPointRec(Bob, S.Boat.Hull(S.Boat.X, S.Boat.Y)))
        {
            Snd.Play("thud");
            Cancel("Cast a little further!");
            return;
        }
        if (tile == Tl.Lava && !Rod.Heatproof)
        {
            Snd.Play("snap");
            Splash(Bob, new Color(255, 140, 60, 255));
            Cancel("The line burned! Cinder sells a heat-proof rod.");
            return;
        }
        Zone = S.W.ZoneAt(Bob.X, Bob.Y);
        Hotspot = S.HotspotAt(Bob.X, Bob.Y);
        Snd.PlayVar("splash", 0.1f);
        Splash(Bob, tile == Tl.Lava ? new Color(255, 160, 80, 255) : new Color(235, 250, 255, 255));
        State = "wait";
        NewWait();
        Boss = S.LegendUnder(Bob);
        if (Boss != null) { T = 1.6f; nibbleT = 0.3f; S.Shake = 0.15f; }
        else if (Perfect && Rod.Ability == "Opening Act") { T = 0.35f; S.Burst(Bob.X, Bob.Y - 4, Pal.Hex("ffc040"), 14, 60); Snd.Play("pop"); }
        zoneLabel = 2.4f;
    }

    public float LureMult()
    {
        float m = Rod.Lure;
        var b = S.Bait;
        if (b != null) m *= b.Lure;
        if (S.P.Weather == "rain") m *= 1.3f;
        if (Hotspot != null) m *= 1.6f;
        if (Perfect) m *= 1.15f;
        if (S.P.CoffeeHours > 0) m *= 1.2f;
        if (S.P.JuiceHours > 0) m *= 1.25f;
        if (S.P.FedHours > 0) m *= 1.1f;
        if (Rod.Ability == "White Water" && Zone is "pond" or "lotus" or "marsh") m *= 1.5f;
        if (Rod.Ability == "Night Lure" && S.IsNight) m *= 1.5f;
        if (Rod.Ability == "Rain Dance" && S.P.Weather == "rain") m *= 1.6f;
        if (Rod.Ability == "Pressure Proof" && Zone is "deep" or "abyss") m *= 1.5f;
        var en = S.Enchant;
        if (en != null) { m *= en.Lure; if (Zone is "deep" or "abyss") m *= en.DeepLure; }
        return m;
    }

    public float Luck()
    {
        if (AdminMenu.Lucky) return 12;
        float l = Rod.Luck + S.Perk("clover") + (S.Company ? Session.CompanyLuck : 0) + (S.P.FedHours > 0 ? S.P.FedLuck : 0);
        var b = S.Bait;
        if (b != null) l += b.Luck + (S.IsNight ? b.NightLuck : 0);
        if (Hotspot != null) l += 0.5f;
        if (Perfect) l += Rod.Ability == "Thin Air" ? 0.8f : 0.15f;
        if (S.P.LuckHours > 0) l += 0.5f;
        if (Rod.Ability == "Night Lure" && S.IsNight) l += 0.5f;
        if (Rod.Ability == "Rain Dance" && S.P.Weather == "rain") l += 0.5f;
        l += S.RodStars * 0.05f;
        if (Rod.Ability == "Moonblessed" && S.IsNight) l *= 2f;
        if (Rod.Ability == "Thunderstruck" && S.P.Weather == "rain") l *= 2f;
        if (S.P.Weather == "starfall" && Zone == "starfall") l += 0.8f;
        l += S.MasteryLuck(Zone);
        var en = S.Enchant;
        if (en != null)
        {
            l += en.Luck;
            if (S.IsNight) l += en.NightLuck;
            if (Zone is "deep" or "abyss") l += en.DeepLuck;
        }
        return l;
    }

    void NewWait()
    {
        T = Util.Rand(3.2f, 9f) / LureMult();
        if (Rod.Ability == "Spore Cloud" && S.Spores) { T *= 0.5f; S.Spores = false; S.Burst(Bob.X, Bob.Y - 2, Pal.Hex("c8a0f0"), 10, 26); }
        nibbleT = Util.Rand(0.6f, 1.6f);
        nibble = 0;
    }

    /// <summary>One bite at a spot, for the tests.</summary>
    public FishDef TestRoll(string zone) { Zone = zone; Boss = null; Hotspot = null; Perfect = false; return FishData.ById[Roll().Fid]; }

    FishItem Roll()
    {
        if (Boss != null)
        {
            var lf = Boss.Fish;
            return new FishItem { Fid = lf.Id, W = MathF.Round(Util.Rand(lf.WMin, lf.WMax) * 100) / 100f, Value = lf.Value };
        }
        float luck = Luck();
        FishDef f;
        float junkChance = Zone is "lava" or "starfall" or "abyss" or "ruins" ? 0 : 0.085f / (1 + luck);
        if (Rod.Ability == "Treasure Sense") junkChance *= 1.6f;
        if (Util.Chance(junkChance))
        {
            float tr = Rod.Ability == "Treasure Sense" ? 4 : 1;
            var ids = new List<FishDef> { FishData.ById["old_boot"], FishData.ById["tin_can"], FishData.ById["seaweed_clump"], FishData.ById["message_bottle"], FishData.ById["lost_ring"], FishData.ById["treasure_chest"], FishData.ById["rubber_duck"] };
            var w = new List<double> { 30, 30, 30, 9 * tr, 2 * tr, 2.5 * (1 + luck) * tr, 0.6 };
            f = Util.Weighted(ids, w);
        }
        else
        {
            var pool = FishData.ByZone[Zone].Where(x =>
                !(x.Time == "day" && S.IsNight) && !(x.Time == "night" && !S.IsNight) &&
                (x.Weather == "" || x.Weather == S.P.Weather)).ToList();
            // first how rare, then which fish of that rarity, so a spot full of common species doesn't bury its rare one
            var odds = FishData.RarityOdds(pool.Select(x => x.Rarity), luck);
            string tier = Util.Weighted(odds.Keys.ToList(), odds.Values.ToList());
            var some = pool.Where(x => x.Rarity == tier).ToList();
            f = Util.Weighted(some, some.Select(x => Rod.Ability == "Collector" && !S.P.Journal.ContainsKey(x.Id) ? 2.0 : 1.0).ToList());
        }
        float wn = MathF.Pow((float)Util.Rng.NextDouble(), 2.2f);
        float kg = f.WMin + (f.WMax - f.WMin) * wn;
        string mut = null;
        float mutChance = 0.05f * (1 + luck * 0.6f) * (1 + (S.Bait?.Mutation ?? 0) + (Rod.Ability == "Coral Bloom" ? 0.75f : 0)) * (Rod.Ability == "Refraction" ? 2.5f : 1) * (S.Enchant?.Mutation ?? 1f);
        if (!f.Junk && Util.Chance(mutChance))
        {
            var names = Items.Mutations.Keys.ToList();
            var w = names.Select(n => Items.Mutations[n].weight).ToList();
            void Boost(string n, double v) => w[names.IndexOf(n)] = v;
            if (Zone == "frost") Boost("Frosty", 35);
            if (Zone == "lava") Boost("Scorched", 35);
            if (Zone == "abyss") Boost("Abyssal", 35);
            if (Zone == "starfall") Boost("Starry", 35);
            if (Zone == "lotus") Boost("Blossom", 35);
            if (Zone == "ghost") Boost("Ghostly", 35);
            if (Zone == "ruins") Boost("Ancient", 35);
            if (Rod.Ability == "Refraction") Boost("Rainbow", 22);
            mut = Util.Weighted(names, w);
            if (mut == "Giant") { kg *= 2.5f; wn = 1.5f; }
        }
        float mult = mut != null ? Items.Mutations[mut].mult : 1f;
        var en = S.Enchant;
        if (en != null) { kg *= en.Weight_; mult *= en.Value; }
        mult *= 1 + S.Perk("coin");
        if (S.P.GiantHours > 0) kg *= 1.4f;
        if (S.P.GoldHours > 0) mult *= 1.25f;
        if (Rod.Ability == "Volcanic Glass" && Zone == "lava") mult *= 1.5f;
        if (Rod.Ability == "Full Bloom") mult *= 1 + 0.06f * Math.Min(10, S.Streak);
        if (Rod.Ability == "Sea's Own") { kg *= 1.3f; mult *= 1.2f; }
        int value = Math.Max(1, (int)MathF.Round(f.Value * (0.75f + 0.6f * wn) * mult));
        return new FishItem { Fid = f.Id, W = MathF.Round(kg * 100) / 100f, Mut = mut, Value = value };
    }

    public void DebugStart(FishItem it, Vector2 bob, string zone)
    {
        Zone = zone; Bob = bob; Hotspot = null; Perfect = false;
        Catch = it ?? Roll();
        StartReel();
    }

    /// <summary>For the balance sheet: what comes up here, and roughly how many seconds a catch takes from cast to bag.</summary>
    public (FishItem fish, float secs) DebugRoll(string zone)
    {
        Zone = zone; Hotspot = null; Perfect = false; Boss = null; var it = Roll(); Catch = it; StartReel(); float reel = 0.7f / Gain / 0.8f; float wait = 6.1f / LureMult();
        State = "idle"; Catch = null; RiseT = -1; return (it, 4.2f + wait + reel);
    }

    /// <summary>For the tests: straight into a boss fight.</summary>
    public void DebugBoss(Legend l, Vector2 bob) { Zone = "ocean"; Bob = bob; Hotspot = null; Perfect = false; Boss = l; Catch = Roll(); StartReel(); }

    void StartReel()
    {
        S.Learn("hook");
        State = "reel";
        Snd.Play("hook");
        var f = FishData.ById[Catch.Fid];
        int sp = f.Speed;
        float pen = f.Rarity switch { "Legendary" => 0.03f, "Mythic" => 0.05f, "Exotic" => 0.07f, "Secret" => 0.09f, _ => 0f };
        var en = S.Enchant;
        BarW = Math.Clamp(Rod.Control + (en?.Control ?? 0) - pen, 0.1f, 0.6f);
        BarX = 0.5f - BarW / 2; BarV = 0;
        FishX = Util.Rand(0.3f, 0.7f); FishTarget = FishX;
        FishSpeed = (0.18f + sp * 0.075f) * (f.Rarity == "Secret" ? 1.25f : f.Rarity == "Exotic" ? 1.12f : 1f);
        FishRetarget = 0; Progress = 0.3f; TickT = 0; ReelT = 0;
        float wn = f.WMax > f.WMin ? Math.Clamp((Catch.W - f.WMin) / (f.WMax - f.WMin), 0, 1.5f) : 0;
        Gain = 0.30f * (1.12f - 0.22f * wn) * (en?.Reel ?? 1f) * (1 + S.Perk("reel")) * (f.Rarity == "Secret" ? 0.8f : f.Rarity == "Exotic" ? 0.88f : 1f);
        Loss = 0.20f * Math.Max(0.15f, 1 - Rod.Resil - (en?.Resil ?? 0)) * (1 + sp * 0.05f);
        Gain *= 1 + S.RodStars * 0.04f;
        if (Rod.Ability == "Whaler" && Catch.W > 50) Gain *= 1.45f;
        Freeze = Rod.Ability == "Freeze" || Rod.Ability == "Thunderstruck" && S.P.Weather == "rain";
        if (Freeze && Rod.Ability == "Thunderstruck") { S.Lightning = 0.8f; Snd.PlayVar("thunder", 0.1f, 0.5f); }
        peak = 0; dashT = 0;
        RiseT = -1;
        if (Boss != null) { StartBoss(); if (Session.ShowReveals) { RiseT = 0; S.BannerT = 0; } }
        SnapAt = Catch.W > S.MaxKg ? Util.Rand(0.9f, 1.7f) : -1;
    }

    void Splash(Vector2 p, Color c)
    {
        for (int i = 0; i < 12; i++)
        {
            float a = Util.Rand(MathF.PI, MathF.PI * 2), s = Util.Rand(20, 55);
            S.Parts.Add(new Particle { X = p.X, Y = p.Y, Vx = MathF.Cos(a) * s, Vy = MathF.Sin(a) * s, Life = 0.5f, Max = 0.5f, G = 150, C = c, Kind = "drop" });
        }
        ripples.Add(new Vector3(p.X, p.Y, 0));
    }

    public void Update(float dt, bool holding)
    {
        zoneLabel = Math.Max(0, zoneLabel - dt);
        UpdatePose(dt);
        for (int i = 0; i < ripples.Count; i++) ripples[i] = new Vector3(ripples[i].X, ripples[i].Y, ripples[i].Z + dt);
        ripples.RemoveAll(r => r.Z > 1.2f);
        switch (State)
        {
            case "charge":
            {
                T += dt;
                float ph = (T * 1.1f) % 2f;
                Power = ph <= 1 ? ph : 2 - ph;
                break;
            }
            case "cast":
                T += dt;
                if (T >= 0.45f) Land();
                break;
            case "wait":
                T -= dt;
                nibble = Math.Max(0, nibble - dt);
                nibbleT -= dt;
                if (nibbleT <= 0 && T > 0.8f)
                {
                    nibbleT = Util.Rand(0.8f, 2.2f);
                    if (Util.Chance(0.55)) { nibble = 0.18f; Snd.PlayVar("nibble", 0.1f); ripples.Add(new Vector3(Bob.X, Bob.Y, 0.3f)); }
                }
                if (Util.Chance(dt * 0.8)) ripples.Add(new Vector3(Bob.X, Bob.Y, 0));
                if (T <= 0)
                {
                    Catch = Roll();
                    State = "bite"; T = 1.15f;
                    int tier = Math.Max(0, Array.IndexOf(FishData.Rarities, FishData.ById[Catch.Fid].Rarity));
                    Snd.Play("bite", 1 + Math.Min(tier, 5) * 0.05f);
                    if (tier >= 4) Snd.Play("sparkle", 1.1f, 0.6f);
                    Splash(Bob, new Color(235, 250, 255, 255));
                    if (Rod.Ability == "Auto-Hook") StartReel();
                }
                break;
            case "bite":
                T -= dt;
                if (T <= 0)
                {
                    Snd.Play("escape");
                    S.FloatAt("...", S.Pl.X, S.Pl.Y - 26, Pal.Paper);
                    State = "wait";
                    NewWait();
                }
                break;
            case "reel":
                if (Rising) UpdateRise(dt); else UpdateReel(dt, holding);
                break;
            case "haul":
                UpdateHaul(dt);
                break;
        }
    }

    float peak;
    void UpdateReel(float dt, bool holding)
    {
        if (Boss != null && UpdateBoss(dt)) return;
        ReelT += dt;
        const float acc = 2.6f;
        BarV += (holding ? acc * (heavyT > 0 && Boss != null ? 0.72f : 1) : -acc * (heavyT > 0 && Boss != null ? 1.3f : 1)) * dt;
        // clockwork: the bar leans towards the fish by itself
        if (Rod.Ability == "Wind-Up") BarV += Math.Clamp((FishX - BarX - BarW / 2) * 4, -1, 1) * 0.85f * dt;
        BarV = Math.Clamp(BarV, -1.3f, 1.3f);
        BarX += BarV * dt;
        if (BarX < 0) { BarX = 0; if (BarV < 0) BarV = -BarV * 0.25f; }
        if (BarX > 1 - BarW) { BarX = 1 - BarW; if (BarV > 0) BarV = -BarV * 0.25f; }
        var f = FishData.ById[Catch.Fid];
        int sp = f.Speed;
        float slow = Freeze && ReelT < 3 ? 0.55f : 1f;
        FishRetarget -= dt;
        if (FishRetarget <= 0)
        {
            float jump = 0.15f + sp * 0.06f;
            FishTarget = Math.Clamp(FishX + Util.Rand(-jump, jump) * 2, 0.03f, 0.97f);
            FishRetarget = Util.Rand(0.35f, 1.5f) * (1.3f - sp * 0.07f);
        }
        float d = FishTarget - FishX;
        dashT = Math.Max(0, dashT - dt);
        float step = FishSpeed * slow * dt * (MathF.Abs(d) > 0.3f ? 1.6f : 1f) * (dashT > 0 ? 2.3f : 1);
        FishX += Math.Clamp(d, -step, step) + MathF.Sin(S.Time * (3 + sp)) * 0.0015f * sp * slow;
        FishX = Math.Clamp(FishX, 0.02f, 0.98f);
        bool inside = BarX <= FishX && FishX <= BarX + BarW || AdminMenu.Easy;
        if (inside)
        {
            Progress += Gain * dt;
            TickT -= dt;
            if (TickT <= 0) { TickT = 0.13f; Snd.PlayVar("tick", 0.15f); }
            ShakeT = Math.Max(0, ShakeT - dt * 3);
        }
        else
        {
            Progress -= Loss * dt;
            ShakeT = 1;
        }
        peak = Math.Max(peak, Progress);
        if (Rod.Ability == "High Tide" && peak >= 0.5f) Progress = Math.Max(Progress, 0.34f);
        if (SnapAt > 0 && ReelT >= SnapAt)
        {
            Snd.Play("snap");
            S.Shake = 0.25f;
            S.Result = new CatchResult { Item = Catch, Zone = Zone, Snapped = true, MaxKg = S.MaxKg };
            S.ResultT = 0; S.Streak = 0;
            State = "idle";
            Catch = null; Boss = null;
            return;
        }
        if (Progress >= 1 && (Boss == null || NextRound()))
        {
            var c = new CatchResult { Item = Catch, Zone = Zone };
            S.Learn("reel");
            if (Session.ShowReveals) { StartHaul(c); return; }
            State = "idle";
            Catch = null; Boss = null;
            S.OnCatch(c);
        }
        else if (Progress <= 0)
        {
            Snd.Play("escape");
            if (Boss != null) S.Toast($"{Boss.Fish.Name} slips away. Try again!", Pal.Paper, "fish");
            Cancel(); S.Streak = 0;
            S.FloatAt("Got away!", S.Pl.X, S.Pl.Y - 26, Pal.Paper);
        }
    }

    // ------------------------------------------------------------------ drawing
    static readonly Dictionary<string, Texture2D> bobbers = new();

    static Texture2D BobberTex(RodDef rod)
    {
        if (!bobbers.TryGetValue(rod.Id, out var t))
        {
            if (rod.Line == LineStyle.Duck)
            {
                var c = Canvas.FromRows(new[] { "..yy..", ".yyko.", "yyyyy.", ".yyy..", }, new() { ['y'] = Pal.Hex("ffd830"), ['k'] = Pal.Outline, ['o'] = Pal.Hex("ff8a20") });
                t = c.Outlined(Pal.Outline).ToTexture();
            }
            else t = Art.Bobber(rod.Bobber).ToTexture();
            bobbers[rod.Id] = t;
        }
        return t;
    }

    public void DrawUnder(float cx, float cy)
    {
        DrawGather(cx, cy, S.Time);
        foreach (var r in ripples)
        {
            float rad = 2 + r.Z * 9;
            var col = Pal.A(Pal.Mix(Color.White, new Color(120, 180, 210, 255), r.Z / 1.2f), 1 - r.Z / 1.3f);
            Raylib.DrawEllipseLines((int)(r.X - cx), (int)(r.Y - cy), rad, rad / 2, col);
        }
    }

    public void DrawWorld(float cx, float cy, float t)
    {
        if (State == "idle") return;
        DrawHaul(cx, cy);
        if (State == "haul" && (!haulBoss || HaulT > BossPull)) return;
        var rod = Rod;
        var tip = Tip();
        var btex = BobberTex(rod);
        if (State == "cast")
        {
            float u = Math.Min(1, T / 0.45f);
            var b = Vector2.Lerp(CastFrom, CastTo, u);
            b.Y -= MathF.Sin(u * MathF.PI) * 26;
            DrawLine(tip - new Vector2(cx, cy), b - new Vector2(cx, cy), -5 * (1 - u), t);
            Raylib.DrawTexture(btex, (int)(b.X - cx) - 3, (int)(b.Y - cy) - 3, Color.White);
        }
        else if (State == "charge")
        {
            // the bobber dangles from the tip while you wind up
            var b = tip + new Vector2(MathF.Sin(t * 9) * 2 * Power, 6);
            DrawLine(tip - new Vector2(cx, cy), b - new Vector2(cx, cy), 0, t);
            Raylib.DrawTexture(btex, (int)(b.X - cx) - 3, (int)(b.Y - cy) - 2, Color.White);
        }
        else
        {
            var b = Bob;
            int dip = 0;
            if (State == "wait") dip = (MathF.Sin(t * 3) > 0 ? 1 : 0) + (nibble > 0 ? 1 : 0);
            else if (State == "bite") dip = 3;
            else if (State is "reel" or "haul") { b.X += MathF.Sin(t * 13) * 2; dip = 2; }
            DrawLeap(cx, cy);
            float sag = State == "wait" ? 6 : 1;
            DrawLine(tip - new Vector2(cx, cy), b - new Vector2(cx, cy), sag, t);
            if (dip >= 3) Raylib.DrawTextureRec(btex, new Rectangle(0, 0, btex.Width, 3), new Vector2((int)(b.X - cx) - 3, (int)(b.Y - cy) - 1), Color.White);
            else Raylib.DrawTexture(btex, (int)(b.X - cx) - 3, (int)(b.Y - cy) - 3 + dip, Color.White);
        }
    }

    void DrawLine(Vector2 a, Vector2 b, float sag, float t)
    {
        var rod = Rod;
        const int N = 22;
        var pts = new Vector2[N + 1];
        for (int i = 0; i <= N; i++)
        {
            float u = i / (float)N;
            pts[i] = Vector2.Lerp(a, b, u) + new Vector2(0, MathF.Sin(u * MathF.PI) * sag);
        }
        var A = Pal.Hex(rod.LineA);
        var B = rod.LineB != null ? Pal.Hex(rod.LineB) : A;
        float len = 0;
        for (int i = 0; i < N; i++)
        {
            var p0 = pts[i]; var p1 = pts[i + 1];
            float segLen = Vector2.Distance(p0, p1);
            switch (rod.Line)
            {
                case LineStyle.Solid:
                case LineStyle.Duck:
                    Raylib.DrawLineV(p0, p1, A); break;
                case LineStyle.Thick:
                    Raylib.DrawLineEx(p0, p1, 2, B); Raylib.DrawLineV(p0, p1, A); break;
                case LineStyle.Dashed:
                    if (i % 2 == 0) Raylib.DrawLineV(p0, p1, A); else Raylib.DrawLineV(p0, p1, Pal.A(B, 140)); break;
                case LineStyle.Dotted:
                    if (i % 2 == 0) Raylib.DrawPixelV(p0, A);
                    Raylib.DrawPixelV(Vector2.Lerp(p0, p1, 0.5f), i % 2 == 0 ? B : A);
                    break;
                case LineStyle.Candy:
                    Raylib.DrawLineV(p0, p1, (i / 2) % 2 == 0 ? A : B); break;
                case LineStyle.Rainbow:
                    Raylib.DrawLineEx(p0, p1, 2, Pal.A(Pal.HSV(i / (float)N + t * 0.5f, 0.6f, 1f), 120));
                    Raylib.DrawLineV(p0, p1, Pal.HSV(i / (float)N + t * 0.5f, 0.45f, 1f)); break;
                case LineStyle.Glow:
                case LineStyle.Moon:
                    Raylib.DrawLineEx(p0, p1, 3, Pal.A(B, 90 + (int)(40 * MathF.Sin(t * 4 + i))));
                    Raylib.DrawLineV(p0, p1, A); break;
                case LineStyle.Gold:
                    Raylib.DrawLineV(p0, p1, A);
                    if ((int)(t * 8 + i) % 11 == 0) Raylib.DrawPixelV(p0 + new Vector2(0, -1), Color.White);
                    break;
                case LineStyle.Ice:
                case LineStyle.Sparkle:
                    Raylib.DrawLineV(p0, p1, A);
                    if ((int)(t * 6 + i * 3) % 9 == 0) { Raylib.DrawPixelV(p0 + new Vector2(0, -1), B); Raylib.DrawPixelV(p0 + new Vector2(1, 0), B); }
                    break;
                case LineStyle.Bubbles:
                    Raylib.DrawLineV(p0, p1, A);
                    if (i % 5 == 0) Raylib.DrawCircleLines((int)p0.X, (int)(p0.Y - 2 - (t * 6 + i) % 6), 1.5f, Pal.A(B, 180));
                    break;
                case LineStyle.Leaf:
                case LineStyle.Petals:
                    Raylib.DrawLineV(p0, p1, rod.Line == LineStyle.Leaf ? B : A);
                    if (i % 4 == 2) { int sd = i % 8 == 2 ? 1 : -2; Raylib.DrawRectangle((int)p0.X, (int)p0.Y + sd, 2, 1, rod.Line == LineStyle.Leaf ? A : B); Raylib.DrawRectangle((int)p0.X + (sd > 0 ? 1 : 0), (int)p0.Y + sd + (sd > 0 ? 1 : -1), 1, 1, A); }
                    if (rod.Line == LineStyle.Petals && i % 7 == 0 && Util.Chance(0.03)) S.Parts.Add(new Particle { X = p0.X + S.CamX, Y = p0.Y + S.CamY, Vx = Util.Rand(-12, 4), Vy = Util.Rand(6, 14), Life = 1.4f, Max = 1.4f, C = B, Kind = "petal" });
                    break;
                case LineStyle.Spark:
                {
                    // it never hangs quite still
                    var j0 = new Vector2(0, ((i * 13 + (int)(t * 18)) % 5 - 2) * (i is 0 or N ? 0 : 0.8f)); var j1 = new Vector2(0, (((i + 1) * 13 + (int)(t * 18)) % 5 - 2) * (i + 1 == N ? 0 : 0.8f));
                    Raylib.DrawLineEx(p0 + j0, p1 + j1, 3, Pal.A(B, 80)); Raylib.DrawLineV(p0 + j0, p1 + j1, A);
                    break;
                }
                case LineStyle.Ghost:
                    Raylib.DrawLineEx(p0, p1, 3, Pal.A(B, 50 + (int)(45 * MathF.Sin(t * 2.5f + i * 0.5f))));
                    Raylib.DrawLineV(p0, p1, Pal.A(A, 120 + (int)(100 * MathF.Sin(t * 2.5f + i * 0.5f)))); break;
                case LineStyle.Rope:
                    Raylib.DrawLineEx(p0, p1, 2, i % 2 == 0 ? A : B); break;
                case LineStyle.Gear:
                    Raylib.DrawLineV(p0, p1, A);
                    if (i % 5 == (int)(t * 4) % 5) { Raylib.DrawRectangle((int)p0.X - 1, (int)p0.Y, 3, 1, B); Raylib.DrawRectangle((int)p0.X, (int)p0.Y - 1, 1, 3, B); }
                    break;
                case LineStyle.Wave:
                {
                    var w0 = new Vector2(0, MathF.Sin(i * 0.9f - t * 7) * (i is 0 or N ? 0 : 1.6f)); var w1 = new Vector2(0, MathF.Sin((i + 1) * 0.9f - t * 7) * (i + 1 == N ? 0 : 1.6f));
                    Raylib.DrawLineEx(p0 + w0, p1 + w1, 2, Pal.A(B, 130)); Raylib.DrawLineV(p0 + w0, p1 + w1, A);
                    break;
                }
                case LineStyle.Prism:
                    Raylib.DrawLineV(p0 + new Vector2(0, -1), p1 + new Vector2(0, -1), Pal.A(Pal.Hex("ff90a0"), 150)); Raylib.DrawLineV(p0 + new Vector2(0, 1), p1 + new Vector2(0, 1), Pal.A(Pal.Hex("80d0ff"), 150));
                    Raylib.DrawLineV(p0, p1, (int)(t * 10 + i) % 9 == 0 ? Pal.HSV(i / (float)N, 0.5f, 1) : A); break;
                case LineStyle.Embers:
                    Raylib.DrawLineEx(p0, p1, 2, Pal.A(B, 110));
                    Raylib.DrawLineV(p0, p1, A);
                    if (i % 4 == 0 && Util.Chance(0.04))
                        S.Parts.Add(new Particle { X = p0.X + S.CamX, Y = p0.Y + S.CamY, Vx = Util.Rand(-5, 5), Vy = Util.Rand(-25, -10), Life = 0.8f, Max = 0.8f, C = new Color(255, 170, 60, 255), Kind = "ember" });
                    break;
            }
            len += segLen;
        }
    }

    public void DrawOverlay(float cx, float cy, float t)
    {
        float px = S.Body.X - cx, py = S.Body.Y - cy;
        if (State == "charge")
        {
            int w = 28;
            var r = new Rectangle((int)px - w / 2, (int)py - 32, w, 4);
            Ui.Bar(r, Power, Power > 0.92f ? Pal.Gold : Pal.Mix(Pal.Green, Pal.Gold, Power));
            Raylib.DrawRectangle((int)(r.X + w * 0.92f), (int)r.Y, 1, 4, Color.White);
        }
        else if (State == "bite")
        {
            int bounce = (int)(MathF.Abs(MathF.Sin(t * 14)) * 3);
            BiteMark(px, py - 24 - bounce, Catch == null ? null : FishData.ById[Catch.Fid].Rarity, t);
        }
        if (zoneLabel > 0 && !Hud.Clean && Zone != null && State is not ("idle" or "charge" or "haul") && !Rising)
        {
            float a = Math.Min(1, zoneLabel);
            string name = Boss != null ? Boss.Fish.Name : FishData.ZoneById[Zone].Name;
            if (Hotspot != null) name = "* " + name + " *";
            Text.DrawOutlined(name, Bob.X - cx, Bob.Y - cy - 20, Pal.A(Color.White, a), Pal.Outline, 1, Align.Center);
        }
    }

    public void DrawUi(float t)
    {
        if (State != "reel" || Catch == null || Rising) return;
        const int W = 240;
        int x0 = (Game.VW - W) / 2, y0 = Game.VH - (Boss != null ? 42 : 104);
        int sx = (int)(MathF.Sin(t * 50) * ShakeT * 1.2f);
        var panel = new Rectangle(x0 - 10 + sx, y0 - 9, W + 20, 45);
        Ui.Panel(panel);
        bool frozen = Freeze && ReelT < 3;
        if (SnapAt > 0) Pics.Icon("excl", Game.VW / 2 + sx, panel.Y - 10, (int)(t * 8) % 2 + 1);
        else if (!S.Knows("reel", 3))
        {
            // hold to push the bar right, let go and it slides back: the key acts out what's needed
            bool need = FishX > BarX + BarW / 2;
            float kw = Pics.Key("SPACE", Game.VW / 2 - 18, panel.Y - 18, need);
            Pics.Icon("up", Game.VW / 2 + (need ? 34 : -34), panel.Y - 11);
        }
        // water track
        var track = new Rectangle(x0 + sx, y0, W, 16);
        Ui.RRect(track.Inflate(1), Pal.Outline);
        Ui.RRect(track, frozen ? Pal.Hex("8ac0e0") : Pal.Hex("3a78a8"));
        Raylib.DrawRectangle((int)track.X + 1, (int)track.Y + 1, W - 2, 3, frozen ? Pal.Hex("a8d8f0") : Pal.Hex("4a8ab8"));
        // catch bar
        int bw = (int)(BarW * W);
        int bx = (int)(track.X + BarX * W);
        bx = Math.Clamp(bx, (int)track.X, (int)track.Right() - bw);
        bool inside = BarX <= FishX && FishX <= BarX + BarW;
        Raylib.DrawRectangle(bx, (int)track.Y, bw, 16, inside ? new Color(150, 220, 150, 150) : new Color(230, 235, 230, 110));
        Ui.Frame(new Rectangle(bx, track.Y, bw, 16), inside ? Pal.Hex("e8ffe8") : Pal.PaperLight);
        // fish icon, kept fully inside the track
        if (Boss != null) DrawBossPlate(panel, t);
        var icon = FishArt.Silhouette(Catch.Fid);
        int fx = (int)(track.X + FishX * W) - 12;
        fx = Math.Clamp(fx, (int)track.X, (int)track.Right() - 24);
        Raylib.DrawTextureRec(icon, new Rectangle(0, 1, 24, 15), new Vector2(fx, track.Y + 1), Color.White);
        if (Boss != null) DrawBossTrack(track, t);
        // progress
        var pr = new Rectangle(x0 + sx, y0 + 22, W, 6);
        Ui.Bar(pr, Progress, Pal.Mix(Pal.Hex("d07060"), Pal.Hex("7ab87a"), Progress));
        if (SnapAt > 0)
        {
            float tension = Math.Min(1, ReelT / SnapAt);
            Raylib.DrawRectangle((int)pr.X, (int)pr.Bottom() + 2, (int)(W * tension), 1, Pal.Red);
        }
    }
}

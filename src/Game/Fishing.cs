using System.Numerics;
using Raylib_cs;

namespace Driftwood;

public sealed class CatchResult
{
    public FishItem Item;
    public string Zone;
    public bool New, Record, Kept, Snapped;
    public int Xp;
    public string Note2;
    public float MaxKg;
}

public sealed class Fishing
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

    Vector2 Tip()
    {
        var h = S.InBoat ? new Vector2(S.Pl.X + Aim.X * 4, S.Pl.Y - 8) : S.Pl.Hand;
        return new Vector2(h.X + Aim.X * 10, h.Y - 10 + Aim.Y * 4);
    }

    public void Cancel(string msg = null)
    {
        if (msg != null) S.Toast(msg, Pal.Paper);
        State = "idle";
        Catch = null;
    }

    public void Press(Vector2? aimWorld)
    {
        switch (State)
        {
            case "idle":
                if (aimWorld.HasValue)
                {
                    var d = aimWorld.Value - new Vector2(S.Pl.X, S.Pl.Y - 6);
                    if (d.Length() < 1) d = Player.Vec(S.Pl.Face);
                    Aim = Vector2.Normalize(d);
                    S.Pl.Turn(d.X, d.Y);
                }
                else Aim = Player.Vec(S.Pl.Face);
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
        float dist = 20 + Power * 80;
        CastFrom = Tip();
        float tx = Math.Clamp(S.Pl.X + Aim.X * dist, 4, World.W * 16 - 4);
        float ty = Math.Clamp(S.Pl.Y - 4 + Aim.Y * dist, 4, World.H * 16 - 4);
        CastTo = new Vector2(tx, ty);
        State = "cast"; T = 0;
        Snd.PlayVar("cast", 0.06f);
        if (Rod.Id == "duck") Snd.PlayVar("quack", 0.1f, 0.5f);
        if (Perfect) S.FloatAt("Perfect!", S.Pl.X, S.Pl.Y - 28, Pal.Gold);
    }

    void Land()
    {
        Bob = CastTo;
        byte tile = S.W.WaterTypePx(Bob.X, Bob.Y);
        if (tile == 255)
        {
            Snd.Play("thud");
            Cancel("Missed the water!");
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
            Cancel("Your line burned up! You need a heat-proof rod (Magma Rod).");
            return;
        }
        Zone = S.W.ZoneAt(Bob.X, Bob.Y);
        Hotspot = S.HotspotAt(Bob.X, Bob.Y);
        Snd.PlayVar("splash", 0.1f);
        Splash(Bob, tile == Tl.Lava ? new Color(255, 160, 80, 255) : new Color(235, 250, 255, 255));
        State = "wait";
        NewWait();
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
        if (Rod.Ability == "Night Lure" && S.IsNight) m *= 1.5f;
        if (Rod.Ability == "Pressure Proof" && Zone is "deep" or "abyss") m *= 1.5f;
        var en = S.Enchant;
        if (en != null) { m *= en.Lure; if (Zone is "deep" or "abyss") m *= en.DeepLure; }
        return m;
    }

    public float Luck()
    {
        float l = Rod.Luck;
        var b = S.Bait;
        if (b != null) l += b.Luck + (S.IsNight ? b.NightLuck : 0);
        if (Hotspot != null) l += 0.5f;
        if (Perfect) l += 0.15f;
        if (S.P.LuckHours > 0) l += 0.5f;
        if (Rod.Ability == "Night Lure" && S.IsNight) l += 0.5f;
        if (Rod.Ability == "Moonblessed" && S.IsNight) l *= 2f;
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
        nibbleT = Util.Rand(0.6f, 1.6f);
        nibble = 0;
    }

    FishItem Roll()
    {
        float luck = Luck();
        FishDef f;
        float junkChance = Zone is "lava" or "starfall" or "abyss" ? 0 : 0.085f / (1 + luck);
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
            var weights = pool.Select(x =>
            {
                double wv = FishData.RarityWeight[x.Rarity] * Math.Max(0.15, 1 + luck * FishData.RarityLuck[x.Rarity]);
                if (Rod.Ability == "Collector" && !S.P.Journal.ContainsKey(x.Id)) wv *= 2;
                return wv;
            }).ToList();
            f = Util.Weighted(pool, weights);
        }
        float wn = MathF.Pow((float)Util.Rng.NextDouble(), 2.2f);
        float kg = f.WMin + (f.WMax - f.WMin) * wn;
        string mut = null;
        float mutChance = 0.05f * (1 + luck * 0.6f) * (1 + (S.Bait?.Mutation ?? 0) + (Rod.Ability == "Coral Bloom" ? 0.75f : 0)) * (S.Enchant?.Mutation ?? 1f);
        if (!f.Junk && Util.Chance(mutChance))
        {
            var names = Items.Mutations.Keys.ToList();
            var w = names.Select(n => Items.Mutations[n].weight).ToList();
            void Boost(string n, double v) => w[names.IndexOf(n)] = v;
            if (Zone == "frost") Boost("Frosty", 35);
            if (Zone == "lava") Boost("Scorched", 35);
            if (Zone == "abyss") Boost("Abyssal", 35);
            if (Zone == "starfall") Boost("Starry", 35);
            mut = Util.Weighted(names, w);
            if (mut == "Giant") { kg *= 2.5f; wn = 1.5f; }
        }
        float mult = mut != null ? Items.Mutations[mut].mult : 1f;
        var en = S.Enchant;
        if (en != null) { kg *= en.Weight_; mult *= en.Value; }
        int value = Math.Max(1, (int)MathF.Round(f.Value * (0.75f + 0.6f * wn) * mult));
        return new FishItem { Fid = f.Id, W = MathF.Round(kg * 100) / 100f, Mut = mut, Value = value };
    }

    public void DebugStart(FishItem it, Vector2 bob, string zone)
    {
        Zone = zone; Bob = bob; Hotspot = null; Perfect = false;
        Catch = it ?? Roll();
        StartReel();
    }

    void StartReel()
    {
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
        Gain = 0.30f * (1.12f - 0.22f * wn) * (en?.Reel ?? 1f) * (f.Rarity == "Secret" ? 0.8f : f.Rarity == "Exotic" ? 0.88f : 1f);
        Loss = 0.20f * Math.Max(0.15f, 1 - Rod.Resil - (en?.Resil ?? 0)) * (1 + sp * 0.05f);
        Freeze = Rod.Ability == "Freeze";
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
                    Snd.Play("bite");
                    Splash(Bob, new Color(235, 250, 255, 255));
                    if (Rod.Ability == "Auto-Hook") StartReel();
                }
                break;
            case "bite":
                T -= dt;
                if (T <= 0)
                {
                    Snd.Play("escape");
                    S.Toast("Too slow... it got away!", Pal.Paper);
                    State = "wait";
                    NewWait();
                }
                break;
            case "reel":
                UpdateReel(dt, holding);
                break;
        }
    }

    void UpdateReel(float dt, bool holding)
    {
        ReelT += dt;
        const float acc = 2.6f;
        BarV += (holding ? acc : -acc) * dt;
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
        float step = FishSpeed * slow * dt * (MathF.Abs(d) > 0.3f ? 1.6f : 1f);
        FishX += Math.Clamp(d, -step, step) + MathF.Sin(S.Time * (3 + sp)) * 0.0015f * sp * slow;
        FishX = Math.Clamp(FishX, 0.02f, 0.98f);
        bool inside = BarX <= FishX && FishX <= BarX + BarW;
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
        if (SnapAt > 0 && ReelT >= SnapAt)
        {
            Snd.Play("snap");
            S.Shake = 0.25f;
            S.Result = new CatchResult { Item = Catch, Zone = Zone, Snapped = true, MaxKg = S.MaxKg };
            S.ResultT = 0;
            State = "idle";
            Catch = null;
            return;
        }
        if (Progress >= 1)
        {
            var c = new CatchResult { Item = Catch, Zone = Zone };
            State = "idle";
            Catch = null;
            S.OnCatch(c);
        }
        else if (Progress <= 0)
        {
            Snd.Play("escape");
            Cancel("The fish got away!");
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
        var rod = Rod;
        var hand = S.InBoat ? new Vector2(S.Pl.X + Aim.X * 4, S.Pl.Y - 8) : S.Pl.Hand;
        var tip = Tip();
        float bend = 0;
        if (State == "reel") bend = 3 + 2 * MathF.Sin(t * 20);
        else if (State == "charge") tip -= new Vector2(Aim.X * Power * 5, 4 + Power * 5);
        tip.Y += bend;
        var rc = Pal.Hex(rod.Color);
        Raylib.DrawLineEx(new Vector2(hand.X - cx, hand.Y - cy + 1), new Vector2(tip.X - cx, tip.Y - cy + 1), 2, Pal.Outline);
        Raylib.DrawLineV(new Vector2(hand.X - cx, hand.Y - cy), new Vector2(tip.X - cx, tip.Y - cy), rc);
        var btex = BobberTex(rod);
        if (State == "cast")
        {
            float u = Math.Min(1, T / 0.45f);
            var b = Vector2.Lerp(CastFrom, CastTo, u);
            b.Y -= MathF.Sin(u * MathF.PI) * 26;
            DrawLine(tip - new Vector2(cx, cy), b - new Vector2(cx, cy), 0, t);
            Raylib.DrawTexture(btex, (int)(b.X - cx) - 3, (int)(b.Y - cy) - 3, Color.White);
        }
        else if (State != "charge")
        {
            var b = Bob;
            int dip = 0;
            if (State == "wait") dip = (MathF.Sin(t * 3) > 0 ? 1 : 0) + (nibble > 0 ? 1 : 0);
            else if (State == "bite") dip = 3;
            else if (State == "reel") { b.X += MathF.Sin(t * 13) * 2; dip = 2; }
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
        float px = S.Pl.X - cx, py = S.Pl.Y - cy;
        if (S.InBoat) py -= 6;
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
            Ui.Bubble(px, py - 24 - bounce, "!", Pal.Red);
        }
        if (zoneLabel > 0 && Zone != null && State != "idle" && State != "charge")
        {
            float a = Math.Min(1, zoneLabel);
            string name = FishData.ZoneById[Zone].Name;
            if (Hotspot != null) name += "  * HOTSPOT *";
            Text.DrawOutlined(name, Bob.X - cx, Bob.Y - cy - 20, Pal.A(Color.White, a), Pal.Outline, 1, Align.Center);
        }
    }

    public void DrawUi(float t)
    {
        if (State != "reel" || Catch == null) return;
        const int W = 240;
        int x0 = (Game.VW - W) / 2, y0 = Game.VH - 104;
        int sx = (int)(MathF.Sin(t * 50) * ShakeT * 1.2f);
        var panel = new Rectangle(x0 - 10 + sx, y0 - 18, W + 20, 54);
        Ui.Panel(panel);
        bool frozen = Freeze && ReelT < 3;
        string hint = SnapAt > 0 ? "LINE STRAIN! TOO HEAVY!" : frozen ? "FROZEN!  HOLD TO REEL" : "HOLD SPACE / MOUSE TO REEL";
        var hc = SnapAt > 0 ? Pal.A(Pal.Red, 0.6f + 0.4f * MathF.Sin(t * 12)) : frozen ? Pal.Hex("3a7ab0") : Pal.InkLight;
        Text.Draw(hint, Game.VW / 2 + sx, y0 - 12, hc, 1, Align.Center);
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
        var icon = FishArt.Silhouette(Catch.Fid);
        int fx = (int)(track.X + FishX * W) - 12;
        fx = Math.Clamp(fx, (int)track.X, (int)track.Right() - 24);
        Raylib.DrawTextureRec(icon, new Rectangle(0, 1, 24, 15), new Vector2(fx, track.Y + 1), Color.White);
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

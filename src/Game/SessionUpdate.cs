using System.Numerics;
using Raylib_cs;

namespace Driftwood;

public sealed partial class Session
{
    /// <summary>The game always advances in steps of this length, so it plays the same at any frame rate.</summary>
    public const float Tick = 1 / 120f;
    double tickLeft;
    int moveX, moveY;
    bool holding, boostHeld;

    /// <summary>Once per drawn frame: reads the input, then runs as many fixed steps as time has passed.</summary>
    public void Update(float dt)
    {
        if (Omen != null)   // the world holds still while a legend shows itself
        {
            OmenT += dt;
            if (OmenT >= OmenLen || OmenT > 1.1f && (Input.Ok || Input.Click || Input.Pressed(KeyboardKey.Escape))) { Input.ClickConsumed = true; Omen = null; }
            return;
        }
        bool free = Menu == null && Result == null && !Busy;
        if (Result != null)
        {
            ResultT += dt;
            if (ResultT > 0.35f && (Input.Pressed(KeyboardKey.Space, KeyboardKey.E, KeyboardKey.Enter, KeyboardKey.Escape) || Input.Click))
            {
                Input.ClickConsumed = true;
                Result = null;
                Snd.Play("close");
            }
        }
        moveX = moveY = 0;
        boostHeld = free && Input.Down(KeyboardKey.LeftShift, KeyboardKey.RightShift);
        if (free) HandleInput();
        else if (Fish.Playing && Menu == null && (Input.Ok || Input.Click)) { Input.ClickConsumed = true; Fish.Skip(); }
        else if (Fish.State is "charge") Fish.Release();
        holding = free && (Input.Down(KeyboardKey.Space) || (Input.MouseDown && !Hud.Dragging && !Hud.OverUi(Input.Mouse)));

        tickLeft += dt;
        while (tickLeft >= Tick - 1e-6)
        {
            tickLeft -= Tick;
            RememberPositions();
            FixedUpdate(Tick);
        }
        UpdateNet(dt);

        Target = Menu == null && Result == null && !Fish.Busy ? FindTarget() : null;
        UpdateRegion(dt);
        UpdateAudio();
        autosave -= dt;
        if (autosave <= 0) { autosave = 60; Save(); }
    }

    // ------------------------------------------------------------------ cave doors and hopping off ledges
    Portal going;
    float goT, pushT;
    public bool Travelling => going != null;
    /// <summary>Something is being played out that the player can't interrupt.</summary>
    public bool Busy => going != null || Pl.HopT > 0 || reveal != null || Fish.Playing;
    public bool InCave => World.InCaves(Pl.Y);
    /// <summary>How black the screen is while walking through a cave mouth.</summary>
    public float TravelDark => reveal != null ? RevealDark : going == null ? 0 : Math.Clamp(1.25f - MathF.Abs(goT - 0.35f) / 0.28f, 0, 1);

    void Travel(float dt)
    {
        bool before = goT < 0.35f;
        goT += dt;
        Pl.Face = going.Face;
        Pl.Moving = true;
        Pl.Anim += dt * 9.5f;
        if (before) Pl.Y += (going.In ? -14 : 14) * dt;
        if (before && goT >= 0.35f)
        {
            Pl.X = going.To.X; Pl.Y = going.To.Y;
            CamX = Pl.X - Game.VW / 2f; CamY = Pl.Y - Game.VH / 2f;
            ClampCamera();
            Parts.Clear();
            RememberPositions();
            Snd.Play(going.In ? "cave_in" : "whoosh", going.In ? 1f : 0.8f, 0.6f);
        }
        if (goT >= 0.62f) { going = null; Pl.Moving = false; }
    }

    void EnterPortals()
    {
        foreach (var p in W.Portals)
            if (p.Area.X <= Pl.X && Pl.X < p.Area.Right() && p.Area.Y <= Pl.Y && Pl.Y < p.Area.Bottom()) { going = p; goT = 0; return; }
    }

    void StartHop(Vector2 to)
    {
        Pl.HopFrom = new Vector2(Pl.X, Pl.Y); Pl.HopTo = to; Pl.HopT = Pl.HopLen = 0.36f;
        Pl.Moving = false;
        Snd.PlayVar("hop", 0.08f, 0.7f);
    }

    void UpdateHop(float dt)
    {
        Pl.HopT = Math.Max(0, Pl.HopT - dt);
        float k = 1 - Pl.HopT / Pl.HopLen;
        var p = Vector2.Lerp(Pl.HopFrom, Pl.HopTo, k);
        Pl.X = p.X; Pl.Y = p.Y;
        Pl.Lift = MathF.Sin(k * MathF.PI) * 13;
        if (Pl.HopT > 0) return;
        Pl.Lift = 0;
        Pl.Squash = 0.14f;
        if (Pl.HopDone != null) { var a = Pl.HopDone; Pl.HopDone = null; a(); return; }
        if (W.SwimmablePx(Pl.X, Pl.Y - 2)) return;      // the splash comes from starting to swim
        Footstep();
        for (int i = 0; i < 6; i++) Parts.Add(new Particle { X = Pl.X + Util.Rand(-6, 6), Y = Pl.Y, Vx = Util.Rand(-22, 22), Vy = Util.Rand(-10, 0), Life = 0.35f, Max = 0.35f, C = new Color(230, 220, 200, 200), Kind = "dust", Size = 2 });
    }

    void FixedUpdate(float dt)
    {
        Time += dt;
        P.PlayTime += dt;
        UpdateDailies(dt);
        if (Menu == null || !Menu.PausesTime || Online) AdvanceTime(dt);
        Fade = Math.Max(0, Fade - dt * 0.7f);
        Shake = Math.Max(0, Shake - dt);
        Pl.Squash = Math.Max(0, Pl.Squash - dt);
        bool free = Menu == null && Result == null;
        if (reveal != null) UpdateReveal(dt);
        else if (going != null) Travel(dt);
        else if (Pl.HopT > 0) UpdateHop(dt);
        else if (free)
        {
            bool still = Fish.Busy || LineT > 0;
            if (InBoat) MoveBoat(dt, still ? 0 : moveX, still ? 0 : moveY, !still && boostHeld);
            else if (!still) MovePlayer(dt, moveX, moveY);
            else Pl.Moving = false;
        }
        foreach (var n in W.Npcs)
        {
            if (n.NightOnly) n.Visible = IsNight;
            n.Update(this, dt);
        }
        foreach (var c in W.Critters) c.Update(this, dt);
        UpdateSea(dt);
        foreach (var p in nightProps ??= W.Props.Where(q => q.NightOnly).ToList()) p.Hidden = !IsNight;
        Fish.Update(dt, holding);
        UpdateCamera(dt);
        UpdateHotspots(dt);
        UpdateDerby(dt);
        UpdateFun(dt);
        UpdateVoyage(dt);
        UpdateLegends(dt);
        UpdateRanks();
        UpdateLineUp(dt);
        UpdateRace(dt);
        UpdateDerbyVerdict();
        UpdateTogether(dt);
        if (!InBoat) Boat.UpdateWake(dt);
        UpdateFlotsam(dt);
        UpdateExplore(dt);
        UpdateFoliage(dt);
        UpdateParticles(dt);
    }

    // ------------------------------------------------------------------ smooth drawing between steps
    List<Prop> nightProps;
    struct Pos { public float PlX, PlY, BoatX, BoatY, CamX, CamY; }
    Pos last, real;

    Pos Now() => new() { PlX = Pl.X, PlY = Pl.Y, BoatX = Boat.X, BoatY = Boat.Y, CamX = CamX, CamY = CamY };
    void Apply(Pos p) { Pl.X = p.PlX; Pl.Y = p.PlY; Boat.X = p.BoatX; Boat.Y = p.BoatY; CamX = p.CamX; CamY = p.CamY; }
    void RememberPositions() => last = Now();

    static float Between(float a, float b, float k) => Math.Abs(b - a) > 12 ? b : a + (b - a) * k;

    /// <summary>Moves things to where they are right now, between two fixed steps, for drawing.</summary>
    public void BeginView()
    {
        real = Now();
        if (last.CamX == 0 && last.CamY == 0) last = real;
        float k = Math.Clamp((float)(tickLeft / Tick), 0, 1);
        var v = new Pos
        {
            PlX = Between(last.PlX, real.PlX, k), PlY = Between(last.PlY, real.PlY, k),
            BoatX = Between(last.BoatX, real.BoatX, k), BoatY = Between(last.BoatY, real.BoatY, k),
            CamX = Between(last.CamX, real.CamX, k), CamY = Between(last.CamY, real.CamY, k),
        };
        // lock the camera to the same pixel grid as whoever it follows, or they'd shake against each other
        var (fx, fy) = InBoat ? (v.BoatX, v.BoatY) : (v.PlX, v.PlY);
        v.CamX = MathF.Floor(fx) - MathF.Round(fx - v.CamX);
        v.CamY = MathF.Floor(fy) - MathF.Round(fy - v.CamY);
        Apply(v);
    }

    public void EndView() => Apply(real);

    void AdvanceTime(float dt)
    {
        float hours = dt * 24f / DayLength;
        P.Clock += hours;
        if (P.Clock >= 24) { P.Clock -= 24; P.Day++; }
        P.LuckHours = Math.Max(0, P.LuckHours - hours);
        P.CoffeeHours = Math.Max(0, P.CoffeeHours - hours);
        P.JuiceHours = Math.Max(0, P.JuiceHours - hours);
        P.FedHours = Math.Max(0, P.FedHours - hours);
        P.GiantHours = Math.Max(0, P.GiantHours - hours);
        P.GoldHours = Math.Max(0, P.GoldHours - hours);
        if (geodeDay != P.Day) RefreshGeodes();
        UpdateFinds();
        if (!IsHost) return;        // the host decides about the weather
        P.WeatherLeft -= hours;
        if (P.WeatherLeft <= 0)
        {
            string old = P.Weather;
            var keys = WeatherWeights.Keys.ToList();
            string w = Util.Weighted(keys, keys.Select(k => WeatherWeights[k]).ToList());
            if (w == "starfall" && !IsNight) w = "clear";
            SetWeather(w);
            if (P.Weather != old)
                Toast(P.Weather switch
                {
                    "clear" => "The sky clears up.",
                    "cloudy" => "Clouds roll in.",
                    "rain" => "It's starting to rain. Fish are biting!",
                    "fog" => "A thick fog rolls over the sea...",
                    "starfall" => "Stars are falling from the sky!",
                    _ => "",
                }, Pal.Paper, P.Weather == "clear" ? "sun" : P.Weather == "cloudy" ? "cloud" : P.Weather);
        }
        if (P.Weather == "starfall" && !IsNight) SetWeather("clear");
    }

    // ------------------------------------------------------------------ input
    void HandleInput()
    {
        if (UpdateWheel(Raylib.GetFrameTime()))
        {
            // you can keep walking with the wheel open
            (moveX, moveY) = Steering();
            return;
        }
        if (Input.Pressed(KeyboardKey.P) && !Input.Taken(KeyboardKey.P)) { Open(new PerkMenu(this)); return; }
        // hotbar & menus
        for (int i = 0; i < 10; i++)
            if (Input.Pressed(i < 9 ? KeyboardKey.One + i : KeyboardKey.Zero)) { SelectSlot(i); if (Menu != null) return; }
        if (Input.Wheel != 0 && !Fish.Busy && !Hud.OverUi(Input.Mouse))
        {
            int n = P.HotbarSel;
            for (int step = 0; step < 10; step++)
            {
                n = (n + (Input.Wheel < 0 ? 1 : 9)) % 10;
                if (!P.Hotbar[n].StartsWith("menu:")) break;
            }
            SelectSlot(n);
        }
        if (Account.Admin && Input.Pressed(KeyboardKey.F1)) { Open(new AdminMenu(this)); return; }
        if (Input.BagKey) { Open(new BagMenu(this)); return; }
        if (Input.BestiaryKey) { Open(new BestiaryMenu(this)); return; }
        if (Input.MapKey) { Open(new MapMenu(this)); return; }
        if (Input.QuestKey) { Open(new QuestMenu(this)); return; }
        if (Input.Pressed(KeyboardKey.Escape))
        {
            if (Fish.Busy && Fish.State != "reel") { Fish.Cancel(); return; }
            if (Fish.State != "reel") { Open(new PauseMenu(this)); return; }
        }
        if (Input.Pressed(KeyboardKey.Q) && !Fish.Busy) CycleBait();

        var (mx, my) = Steering();
        if ((mx != 0 || my != 0) && Fish.State is "wait" or "bite") Fish.Cancel();

        // fishing
        if (Input.Pressed(KeyboardKey.Space))
        {
            if (!RodSelected) UseSelected();
            else if (Pl.Swimming && Fish.State == "idle") Toast("Not while swimming!", Pal.Paper);
            else if (InBoat && BoatSpeed() > 25 && Fish.State == "idle") Toast("Slow down to fish!", Pal.Paper);
            else Fish.Press(null);
        }
        if (Input.Released(KeyboardKey.Space)) Fish.Release();
        if (Input.Click && !Input.ClickConsumed && !Hud.OverUi(Input.Mouse))
        {
            if (!RodSelected) { UseSelected(); Input.ClickConsumed = true; }
            else if (Pl.Swimming) Toast("Not while swimming!", Pal.Paper);
            else if (!(InBoat && BoatSpeed() > 25 && Fish.State == "idle"))
            {
                Fish.Press(Fish.State == "idle" ? new Vector2(Input.Mouse.X + CamX, Input.Mouse.Y + CamY) : null);
                Input.ClickConsumed = true;
            }
        }
        if (Input.MouseReleased) Fish.Release();

        if (Input.Pressed(KeyboardKey.E) && !Fish.Busy)
        {
            if (Helping != null) Heave();
            else if (InBoat) { if (RaceHere != null) AskRace(); else TryDisembark(); }
            else if (Target != null) DoInteract(Target);
        }

        moveX = mx; moveY = my;
    }

    static (int, int) Steering() => (
        (Input.Down(KeyboardKey.D, KeyboardKey.Right) ? 1 : 0) - (Input.Down(KeyboardKey.A, KeyboardKey.Left) ? 1 : 0),
        (Input.Down(KeyboardKey.S, KeyboardKey.Down) ? 1 : 0) - (Input.Down(KeyboardKey.W, KeyboardKey.Up) ? 1 : 0));

    public void Open(Menu m)
    {
        if (Fish.State is "charge") Fish.Cancel();
        WheelOpen = false;
        Menu = m;
        Input.BlockKeys();   // the key that opened the menu must not also close it this frame
        Snd.Play("open");
    }

    public void CycleBait()
    {
        var opts = new List<string> { null };
        opts.AddRange(Items.Baits.Where(b => P.Baits.TryGetValue(b.Id, out var n) && n > 0).Select(b => b.Id));
        int i = opts.IndexOf(Bait?.Id);
        P.Bait = opts[(i + 1) % opts.Count];
        Snd.Play("equip");
        Learn("bait");
        FloatAt(Bait?.Name ?? "No bait", Pl.X, Pl.Y - 26, Pal.Paper);
    }

    /// <summary>The stretch of mountain path underfoot, -1 when not on the mountain.</summary>
    public int Climbing = -1;
    /// <summary>Standing where the path turns: up goes on round the mountain.</summary>
    public bool AtTurn => TurnWay != 0;
    /// <summary>At a turn of the mountain path: which way to keep walking to go on up (0 elsewhere).</summary>
    /// <summary>At a bend of the mountain path: 1 when W goes round the back, 2 when S comes out in front.</summary>
    public int TurnWay => InBoat || Climbing < 0 ? 0 : W.Peak.StepHere(Climbing, Pl.X, Pl.Y);
    Vector2 turnedAt = new(-999, -999);
    float dropT;

    float diagT = 1;
    float SpeedMult => (P.CoffeeHours > 0 ? 1.3f : 1f) * (AdminMenu.Fast ? 3 : 1);

    void MovePlayer(float dt, int mx, int my)
    {
        Pl.Moving = false;
        if (mx != 0 || my != 0)
        {
            float l = MathF.Sqrt(mx * mx + my * my);
            float sp = (Pl.Swimming ? 42 : 76) * SpeedMult * (1 + Perk("boot"));
            float vx = mx / l * sp * dt, vy = my / l * sp * dt;
            // diagonals face up or down and lean to the side (a three-quarter view), except on a mountain path, which runs sideways
            bool diag = mx != 0 && my != 0 && W.Peak.Side(Pl.X, Pl.Y) <= 0 && !InBoat;
            // letting go of a diagonal, one key always comes up a moment before the other: keep the diagonal facing
            // for that moment instead of snapping to straight left, right, up or down
            bool letGo = !diag && Pl.Lean != 0 && diagT < 0.12f && (mx == 0 ? my == (Pl.Face == Dir.Down ? 1 : -1) : mx == Pl.Lean);
            if (diag) { diagT = 0; Pl.Face = my > 0 ? Dir.Down : Dir.Up; Pl.Lean = Math.Sign(mx); }
            else if (letGo) diagT += dt;
            else Pl.Face = mx != 0 ? (mx > 0 ? Dir.Right : Dir.Left) : (my > 0 ? Dir.Down : Dir.Up);
            // a mountain path climbs as you walk along it
            if (W.Peak.Side(Pl.X, Pl.Y) > 0)
            {
                int leg = W.Peak.LegAt(Pl.X, Pl.Y, Climbing);
                // at a bend, W steps round to the back of the mountain and S comes back out in front
                if (my != 0 && W.Peak.Step(leg, Pl.X, Pl.Y, my < 0) is int o and >= 0) { leg = o; Pl.Y = W.Peak.YOn(o, Pl.X); turnedAt = new(Pl.X, Pl.Y); Learn("climb"); Snd.PlayVar("step_snow", 0.1f, 0.6f); }
                Climbing = leg;
                // low down at the front, holding S hops you off onto the snow below
                if (my > 0 && W.Peak.DropBelow(Pl.X, Pl.Y, (x, y) => !W.Collides(Pl.Feet(x, y))) is Vector2 snow)
                {
                    dropT += dt;
                    if (dropT > 0.16f) { dropT = 0; Climbing = -1; StartHop(snow); return; }
                }
                else dropT = 0;
                // the path only runs left and right: up and down just change sides at a bend
                if (leg >= 0 && !W.Peak.AtSummit(Pl.X, Pl.Y)) vy = 0;
                if (mx != 0) { float up = W.Peak.SlopeOf(leg) * vx; if (!W.Collides(Pl.Feet(Pl.X + vx, Pl.Y + up))) Pl.Y += up; }
            }
            else Climbing = -1;
            if (SwimSealed(Pl.X + vx, Pl.Y)) { }
            else if (!W.Collides(Pl.Feet(Pl.X + vx, Pl.Y), true)) { Pl.X += vx; Pl.Moving = true; }
            else if (!W.Collides(Pl.Feet(Pl.X + vx, Pl.Y))) { }
            else DeepWaterHint(Pl.X + vx * 4, Pl.Y);
            if (SwimSealed(Pl.X, Pl.Y + vy)) { }
            else if (!W.Collides(Pl.Feet(Pl.X, Pl.Y + vy), true)) { Pl.Y += vy; Pl.Moving = true; }
            else DeepWaterHint(Pl.X, Pl.Y + vy * 4);
            // lean against a ledge for a moment to hop down
            pushT = my > 0 && !Pl.Swimming && W.Collides(Pl.Feet(Pl.X, Pl.Y + vy), true) ? pushT + dt : 0;
            if (pushT > 0.16f && W.Peak.Side(Pl.X, Pl.Y) == 0 && W.HopDown(new Vector2(Pl.X, Pl.Y), Pl.Feet) is Vector2 down) { pushT = 0; StartHop(down); return; }
        }
        EnterPortals();
        bool wasSwimming = Pl.Swimming;
        Pl.Swimming = W.SwimmablePx(Pl.X, Pl.Y - 2);
        if (Pl.Swimming != wasSwimming)
        {
            Snd.PlayVar("splash", 0.1f, 0.6f);
            for (int i = 0; i < 8; i++) Parts.Add(new Particle { X = Pl.X + Util.Rand(-6, 6), Y = Pl.Y - 2, Vx = Util.Rand(-30, 30), Vy = Util.Rand(-50, -20), Life = 0.5f, Max = 0.5f, G = 150, C = new Color(235, 250, 255, 255), Kind = "drop" });
            if (Pl.Swimming) Learn("swim");
        }
        if (Pl.Moving) Learn("move");
        int before = Pl.Frame;
        Pl.Anim = Pl.Moving ? Pl.Anim + dt * 9.5f * SpeedMult : 0;
        if (Pl.Moving && Pl.Frame != before && Pl.Frame is 1 or 3) Footstep();
    }

    /// <summary>From the summit straight down to the foot of the mountain, in a whoosh of snow.</summary>
    void SledDown()
    {
        for (int i = 0; i < 18; i++) Parts.Add(new Particle { X = Pl.X + Util.Rand(-10, 10), Y = Pl.Y - 2, Vx = Util.Rand(-50, 50), Vy = Util.Rand(-70, -20), G = 160, Life = 0.6f, Max = 0.6f, C = new Color(245, 250, 255, 255), Kind = "drop" });
        Snd.Play("whoosh"); Snd.PlayVar("step_snow", 0.3f);
        var to = W.Peak.Bottom;
        Pl.X = to.X; Pl.Y = to.Y; Pl.Face = Dir.Down; Pl.Moving = false;
        Climbing = -1; turnedAt = new(-999, -999);
        CamX = Pl.X - Game.VW / 2f; CamY = Pl.Y - 10 - Game.VH / 2f; camLead = Vector2.Zero; ClampCamera();
        Fade = 0.9f; Shake = Math.Max(Shake, 0.2f);
        P.AddStat("sled_rides");
        Toast("Wheee!", Pal.Paper, "snow");
    }

    /// <summary>The walls of weather stop swimmers too: no swimming round the story.</summary>
    bool SwimSealed(float x, float y)
    {
        if (!W.SwimmablePx(x, y - 2)) return false;
        foreach (var q in World.Seals)
            if (!IsOpen(q) && q.Reach(x, y) is var r && r < 1.1f && r < q.Reach(Pl.X, Pl.Y)) { SealHint(q, new Vector2(Pl.X, Pl.Y - 8)); return true; }
        return false;
    }

    float deepHintT;
    void DeepWaterHint(float x, float y)
    {
        if (Time < deepHintT) return;
        int tx = (int)(x / 16), ty = (int)(y / 16);
        if (W.Walkable(tx, ty) || W.Swimmable(tx, ty)) return;
        byte t = W.At(tx, ty);
        if (!Tl.Water(t)) return;
        deepHintT = Time + 4;
        Toast(t == Tl.Lava ? "HOT!" : t == Tl.FrostW ? "Brrr!" : t == Tl.StarPool ? "It hums..." : "Too deep!", Pal.Paper, t == Tl.Ocean ? "boat" : "x");
    }

    void Footstep()
    {
        if (Pl.Swimming) { Snd.PlayVar("paddle", 0.15f, 0.5f); return; }
        byte t = W.At((int)(Pl.X / 16), (int)(Pl.Y / 16));
        string s = W.Peak.Side(Pl.X, Pl.Y) > 0 ? "step_snow" : W.TrailDist(Pl.X, Pl.Y) < 0 && t is not (Tl.Snow or Tl.Marble) ? "step_rock" : t switch
        {
            Tl.PlankH or Tl.PlankV => "step_wood",
            Tl.Sand or Tl.WhiteSand or Tl.StarSand => "step_sand",
            Tl.Snow or Tl.Ice => "step_snow",
            Tl.Rock or Tl.Marble => "step_rock",
            _ => "step_grass",
        };
        Snd.PlayVar(s, 0.12f);
    }

    /// <summary>
    /// Calls the boat from anywhere (the Boats tab in the bag). It comes to the closest shore you can walk or
    /// swim to from where you stand; if that's a long way off, it waits at the nearest dock instead.
    /// </summary>
    public bool CallBoatHere()
    {
        if (InBoat) { Snd.Play("error"); Toast("You're already in your boat!", Pal.Paper, "boat"); return false; }
        if (InCave) { Snd.Play("error"); Toast("No boat will fit in here!", Pal.Paper, "boat"); return false; }
        int sx = (int)(Pl.X / 16), sy = (int)((Pl.Y - 2) / 16);
        var steps = new Dictionary<(int, int), int> { [(sx, sy)] = 0 };
        var q = new Queue<(int x, int y)>();
        q.Enqueue((sx, sy));
        while (q.Count > 0)
        {
            var (x, y) = q.Dequeue();
            int n = steps[(x, y)];
            var foot = n == 0 ? new Vector2(Pl.X, Pl.Y) : new Vector2(x * 16 + 8, y * 16 + 10);
            if (BoatSpotNear(foot) is (Vector2 spot, bool vertical))
            {
                Boat.Id = P.Boat;
                Boat.X = spot.X; Boat.Y = spot.Y; Boat.Vertical = vertical;
                Boat.Vx = Boat.Vy = 0; Boat.Wake.Clear();
                Snd.Play("whoosh");
                Burst(Boat.X, Boat.Y, new Color(240, 250, 255, 255), 14, 30);
                Toast(n <= 2 ? $"Your {Items.BoatById[P.Boat].Name} is right beside you!" : $"Your {Items.BoatById[P.Boat].Name} is waiting at the closest shore.", Pal.Paper, "boat");
                return true;
            }
            if (n >= 14) continue;
            foreach (var (dx, dy) in new[] { (0, 1), (1, 0), (-1, 0), (0, -1) })
            {
                var k = (x + dx, y + dy);
                if (steps.ContainsKey(k) || W.Collides(Pl.Feet(k.Item1 * 16 + 8, k.Item2 * 16 + 10), true) || !W.CanStep(x, y, k.Item1, k.Item2)) continue;
                steps[k] = n + 1;
                q.Enqueue(k);
            }
        }
        var dock = W.Docks.FirstOrDefault(d => d.Region == Region) ?? W.Docks.MinBy(d => Vector2.Distance(d.Moor, new Vector2(Pl.X, Pl.Y)));
        CallBoat(dock.Region);
        return true;
    }

    /// <summary>Open water next to someone standing at p, close enough to board from there.</summary>
    (Vector2, bool)? BoatSpotNear(Vector2 p)
    {
        for (float d = 16; d <= 30; d += 2)
            foreach (var dir in new[] { new Vector2(0, 1), new Vector2(1, 0), new Vector2(-1, 0), new Vector2(0, -1) })
            {
                var c = p + new Vector2(0, -4) + dir * d;
                if (!W.BoatBlocked(Boat.Hull(c.X, c.Y))) return (c, dir.X != 0);
            }
        return null;
    }

    // ------------------------------------------------------------------ interaction
    Entity FindTarget()
    {
        if (InBoat) return null;
        var f = Player.Vec(Pl.Face);
        var front = new Vector2(Pl.X + f.X * 9, Pl.Y - 4 + f.Y * 9);
        Entity best = null; float bd = 21 * 21;
        foreach (var n in W.Npcs)
        {
            if (!n.Visible) continue;
            float d = Vector2.DistanceSquared(n.IPos, front);
            if (d < bd) { bd = d; best = n; }
        }
        foreach (var p in W.PropsNear(Pl.X, Pl.Y).Concat(Finds))
        {
            if (p.Interact == null || p.Hidden) continue;
            if (Math.Abs(p.InteractPos.X - front.X) > 40 || Math.Abs(p.InteractPos.Y - front.Y) > 40) continue;
            float d = Vector2.DistanceSquared(p.InteractPos, front);
            if (d < bd && d < p.Reach * p.Reach) { bd = d; best = p; }
        }
        if (DigSpot != null && Vector2.Distance(DigSpot.InteractPos, front) is var dd && dd < DigSpot.Reach && dd * dd < bd + 60) { bd = dd * dd; best = DigSpot; }
        if (Vector2.DistanceSquared(new Vector2(Boat.X, Boat.Y), front) < 26 * 26) { best = Boat; }
        return best;
    }

    void DoInteract(Entity e)
    {
        if (e is Npc { Villager: true } v)
        {
            v.LookAt(Pl.X, Pl.Y);
            v.Say(Util.Pick(Npcs.Hellos[v.Key]));
            Snd.Play("blip", v.Key is "nib" or "kiki" ? 1.5f : 1f);
            if (P.Stat("met_" + v.Key) != P.Day) { P.Stats["met_" + v.Key] = P.Day; AddXp(6); Hearts(v.X, v.Y - 14, 3); }
            return;
        }
        if (e is Npc n) { Open(new NpcMenu(this, n)); return; }
        if (e is Boat) { Board(); return; }
        if (e is not Prop p) return;
        switch (p.Interact)
        {
            case "sign":
                Open(new DialogueMenu(this, null, Signs.Text(p.Key), Signs.Title(p.Key)));
                break;
            case "chest":
                OpenChest(p);
                break;
            case "geode":
                CrackGeode(p);
                break;
            case "gnome":
                P.SetFlag(p.Key);
                p.Hidden = true;
                int count = P.Flags.Count(f => f.StartsWith("g_"));
                Snd.Play("gnome");
                Burst(p.X, p.Y - 6, Pal.Red, 12);
                Toast($"Gnome {count}/6", Pal.Gold, "gnome");
                if (count == 6) Toast("All 6 gnomes! Their king must hear about this...", Pal.Gold, "gnome");
                break;
            case "cat":
                Snd.PlayVar("meow", 0.1f);
                P.AddStat("pets");
                Hearts(p.X, p.Y - 8, 3);
                long pets = P.Stat("pets");
                if (pets == 1) Toast("Biscuit purrs happily.", Pal.Paper, "heart");
                if (pets == 10 && !P.Flag("cattreat"))
                {
                    P.SetFlag("cattreat");
                    GiveReward("bait:cattreat:10");
                    Snd.Play("sparkle");
                    Toast("+10 Cat Treats (secret bait!)", Pal.Gold, "heart");
                }
                break;
            case "campfire":
                Open(new CampMenu(this));
                break;
            case "board":
                Open(new BoardMenu(this));
                break;
            case "mirror":
                Open(new LookMenu(this));
                break;
            case "mailbox":
                Open(new DialogueMenu(this, null, Mail(), "Mailbox"));
                break;
            case "duck":
                Snd.PlayVar("quack", 0.15f);
                P.AddStat("quacks");
                FloatAt("Quack!", p.X, p.Y - 30, Pal.Gold);
                if (P.Stat("quacks") >= 30 && !P.Flag("duck_boat"))
                {
                    P.SetFlag("duck_boat");
                    GiveReward("boat:duckboat");
                    Snd.Play("chest");
                    Toast("The duck gives you... a BOAT?!", Pal.Gold, "boat");
                }
                if (IsNight && !P.Flag("duck_rod")) P.AddStat("night_quacks");
                if (P.Stat("night_quacks") >= 7 && !P.Flag("duck_rod"))
                {
                    P.SetFlag("duck_rod");
                    GiveReward("rod:duck");
                    Snd.Play("chest");
                    Toast("The duck gives you... a ROD?!", Pal.Gold, "rod");
                }
                break;
            case "post":
                Open(new PostMenu(this, p.Key));
                break;
            case "bulk":
                Open(new BulkMenu(this, p.Key));
                break;
            case "sled":
                SledDown();
                break;
            case "niche":
                if (P.Rods.Contains(p.Key)) Toast("An empty stand. You have what was on it.", Pal.Paper, "rod"); else Open(new NicheMenu(this, p.Key));
                break;
            case "find":
                PickUp(p);
                break;
            case "altar":
                TouchAltar();
                break;
            case "questobj":
                InteractQuestObject(p);
                break;
            case "dig":
                DigHere();
                break;
            case "lighthouse":
                Open(new DialogueMenu(this, null, P.Flag("lighthouse_lit")
                    ? new[] { "The Starfall Lighthouse shines brightly again, sweeping its warm light across the isles." }
                    : new[] { "The old lighthouse is dark. Its great lens is missing.", "Maybe the keeper nearby knows more." }, "Lighthouse"));
                break;
        }
    }

    int digs;
    public void TestOpen(Prop p) => OpenChest(p);
    void OpenChest(Prop p)
    {
        string flag = "chest_" + p.Key;
        if (ChestEmpty(p.Key)) { Toast(p.Key == "driftwood" ? "Only roots and worms now." : "It's empty. Look again in a few days.", Pal.Paper); return; }
        if (P.Flag(flag)) { RefilledChest(p); return; }
        if (p.Key == "driftwood" && ++digs < 4)
        {
            Snd.PlayVar("step_sand", 0.15f);
            Burst(p.X, p.Y - 3, Pal.Hex("8a6a4a"), 8, 40);
            FloatAt(digs == 1 ? "The soil is loose here..." : digs == 2 ? "Dig, dig..." : "Clunk!", p.X, p.Y - 20, Pal.Paper);
            return;
        }
        P.SetFlag(flag);
        P.Stats["chestday_" + p.Key] = P.Day;
        p.Tex = Art.T["chest_open"];
        Snd.Play("chest");
        Burst(p.X, p.Y - 8, Pal.Gold, 20);
        string msg = p.Key switch
        {
            "driftwood" => GiveReward("rod:driftwood") + " (secret rod!)",
            "goldworm" => GiveReward("bait:goldworm:5") + " (secret bait!)",
            "marsh_chest" => GiveReward("bait:mystery:2"),
            "coral_chest" => GiveReward("item:luck_tea:2"),
            "lantern_chest" => GiveReward("item:treasure_map:1"),
            "hollow_chest" => GiveReward("item:gold_brew:2"),
            "ember_chest" => GiveReward("bait:magmagrub:5"),
            "starfall_chest" => GiveReward("item:star_charm:1"),
            "thalassa_chest" => GiveReward("item:relic:2"),
            "sandbar" => GiveReward("bait:golden:3") + " (a swimmer's secret!)",
            "cave_willow_chest" => GiveReward("bait:glow:5"),
            "cave_frost_chest" => GiveReward("item:relic:1"),
            "cave_ember_chest" => GiveReward("bait:golden:5"),
            "willow_peak" => GiveReward("item:crate_wood:1"),
            "castaway_chest" => GiveReward("item:crate_iron:1"),
            "frost_shelf" => GiveReward("item:crate_gold:1"),
            _ => "Coins!",
        };
        int coins = p.Key switch
        {
            "willow_peak" => 60, "castaway_chest" => 150, "frost_shelf" => 450, "sandbar" => 200, "marsh_chest" => 120, "cave_willow_chest" => 100, "coral_chest" => 250, "lantern_chest" => 400, "cave_frost_chest" => 700,
            "hollow_chest" => 800, "ember_chest" => 1000, "cave_ember_chest" => 1200, "starfall_chest" => 1500, "thalassa_chest" => 4000, _ => 0,
        };
        if (coins > 0) { P.Coins += coins; msg += $" and {coins}c"; }
        Toast("Treasure! " + msg, Pal.Gold, "chest");
        P.AddStat("chests");
    }

    /// <summary>Geodes in the caves: three knocks open one, and they grow back overnight.</summary>
    void CrackGeode(Prop p)
    {
        if (P.Stat("geode_" + p.Key) == P.Day) return;
        Shake = 0.08f;
        Burst(p.X, p.Y - 6, Pal.Hex("c8c0d8"), 6, 45);
        if (++p.Hits < 3) { Snd.PlayVar("crack", 0.12f, 0.6f + p.Hits * 0.15f); p.Nudge = p.Hits % 2 == 0 ? 2 : -2; return; }
        p.Hits = 0;
        P.Stats["geode_" + p.Key] = P.Day;
        P.AddStat("geodes");
        if (P.Stat("geodes") >= 20 && !P.Rods.Contains("prism")) { GiveReward("rod:prism"); Snd.Play("chest"); Toast("Inside the twentieth geode... a ROD?!", Pal.Gold, "rod"); }
        Snd.Play("pop"); Snd.Play("sparkle");
        int tier = p.Key.StartsWith("cave_willow") ? 1 : p.Key.StartsWith("cave_frost") ? 3 : 5;
        string got;
        if (Util.Chance(0.02 * tier)) got = GiveReward("item:relic:1");
        else if (Util.Chance(0.3)) got = GiveReward(tier == 1 ? "bait:glow:2" : tier == 3 ? "bait:frostgrub:2" : "bait:magmagrub:2");
        else { int c = Util.RandI(25, 60) * tier; P.Coins += c; got = $"+{c}c"; Snd.Play("coin"); }
        FloatAt(got, p.X, p.Y - 18, Pal.Gold);
        Burst(p.X, p.Y - 8, p.LightList.Count > 0 ? p.LightList[0].C : Pal.Gold, 18, 70);
        AddXp(8 * tier);
        RefreshGeodes();
    }

    int geodeDay = -1;
    public void RefreshGeodes()
    {
        geodeDay = P.Day;
        foreach (var p in W.Props.Where(q => q.Kind == "geode"))
        {
            bool open = P.Stat("geode_" + p.Key) == P.Day;
            p.Tex = Art.T[open ? "geode_open" : "geode"];
            p.Interact = open ? null : "geode";
        }
    }

    string[] Mail()
    {
        var lines = new List<string>();
        if (P.Stat("mail_day") != P.Day)
        {
            P.Stats["mail_day"] = P.Day;
            var gift = Util.Pick(new[] { "bait:worm:5", "bait:shrimp:2", "item:coffee:1", "bait:glow:1" });
            lines.Add("A letter from the Willowmere Anglers' Club: 'Thanks for keeping the isles fed! Here's a little gift.' (" + GiveReward(gift) + ")");
            Snd.Play("sparkle");
        }
        else lines.Add("No new mail today. Check again tomorrow!");
        if (P.Flag("lighthouse_lit")) lines.Add("P.S. Everyone is talking about the lighthouse. You're a hero!");
        return lines.ToArray();
    }

    public void RestUntil(float hour, bool tell = true)
    {
        if (tell) Tell($"z|{hour:0.00}");
        if (hour <= P.Clock) P.Day++;
        P.Clock = hour;
        Fade = 1.2f;
        Snd.Play("rest");
        Hotspots.Clear();
        if (P.Weather == "starfall" && hour == 7f) SetWeather("clear");
    }

    // ------------------------------------------------------------------ world updates
    Vector2 camLead;
    void UpdateCamera(float dt)
    {
        if (reveal != null && RevealCamera()) return;
        float k = Math.Min(1, dt * 7);
        // in a boat, look a little ahead of where you're going
        var ahead = InBoat ? new Vector2(Boat.Vx, Boat.Vy) * 0.42f : Vector2.Zero;
        camLead += (ahead - camLead) * Math.Min(1, dt * 1.6f);
        if (Fish.Cinematic)
        {
            // it's all about the giant now
            float lean = Fish.Rising ? 0.72f : 0.6f;
            CamX += (Pl.X + (Fish.Bob.X - Pl.X) * lean - Game.VW / 2f - CamX) * k * 0.45f; CamY += (Pl.Y + (Fish.Bob.Y - Pl.Y) * lean - Game.VH * 0.66f - CamY) * k * 0.45f;
            ClampCamera();
            return;
        }
        if (Fish.Boss != null && Fish.State == "reel")
        {
            // hold you and the legend in view together, above the fight panel
            CamX += ((Pl.X + Fish.Bob.X) / 2 - Game.VW / 2f - CamX) * k * 0.5f;
            CamY += ((Pl.Y + Fish.Bob.Y) / 2 - Game.VH * 0.43f - CamY) * k * 0.5f;
            ClampCamera();
            return;
        }
        CamX += (Pl.X + camLead.X - Game.VW / 2f - CamX) * k;
        CamY += (Pl.Y - 10 + camLead.Y * 0.8f - Game.VH / 2f - CamY) * k;
        ClampCamera();
    }

    void ClampCamera()
    {
        // the sea and the caves share one big picture, so never let one show in the other
        float y0 = InCave ? World.SeaH * 16 : 0, y1 = InCave ? World.H * 16 : World.SeaH * 16;
        CamX = Math.Clamp(CamX, 0, Math.Max(0, World.W * 16 - Game.VW));
        CamY = y1 - y0 > Game.VH ? Math.Clamp(CamY, y0, y1 - Game.VH) : (y0 + y1 - Game.VH) / 2;
    }

    void UpdateRegion(float dt)
    {
        string reg = Region;
        if (!string.IsNullOrEmpty(reg) && reg != lastRegion)
        {
            Banner = World.RegionNames.TryGetValue(reg, out var nm) ? nm : null;
            BannerT = 3.2f;
            if (!P.Visited.Contains(reg))
            {
                P.Visited.Add(reg);
                if (reg == "coral") Toast(GiveReward("outfit:flowers"), Pal.Gold, "hat");
                if (reg != "willow")
                {
                    Snd.Play("sparkle");
                    Toast("+25 XP", Pal.Gold, "map");
                    AddXp(25);
                }
            }
        }
        if (!string.IsNullOrEmpty(reg)) lastRegion = reg;
        else if (InBoat) lastRegion = "";
        BannerT = Math.Max(0, BannerT - dt);
    }

    void UpdateHotspots(float dt)
    {
        hotspotTimer -= dt;
        if (hotspotTimer <= 0)
        {
            hotspotTimer = Util.Rand(5, 11);
            if (Hotspots.Count < 14 && W.HotspotSpots.Count > 0)
            {
                // spawn near the player most of the time so they're useful
                (int x, int y) spot = default;
                for (int tries = 0; tries < 30; tries++)
                {
                    spot = Util.Pick(W.HotspotSpots);
                    float d = Vector2.Distance(new Vector2(spot.x * 16, spot.y * 16), new Vector2(Pl.X, Pl.Y));
                    if (d < 420 || tries > 20) break;
                }
                float x = spot.x * 16 + 8, y = spot.y * 16 + 8;
                Hotspots.Add(new Hotspot { X = x, Y = y, Ttl = Util.Rand(80, 150), Zone = W.ZoneAt(x, y) });
            }
        }
        foreach (var h in Hotspots) h.Ttl -= dt;
        Hotspots.RemoveAll(h => h.Ttl <= 0 && Fish.Hotspot != h);
    }

    public Hotspot HotspotAt(float x, float y) => Hotspots.FirstOrDefault(h => (h.X - x) * (h.X - x) + (h.Y - y) * (h.Y - y) < 26 * 26);

    void UpdateParticles(float dt)
    {
        foreach (var p in Parts)
        {
            p.X += p.Vx * dt; p.Y += p.Vy * dt; p.Life -= dt;
            if (p.Kind is not ("butterfly" or "firefly")) p.Vy += p.G * dt;
            if (p.Kind == "burst") { float drag = 1 - 2.2f * dt; p.Vx *= drag; p.Vy *= drag; }
        }
        Parts.RemoveAll(p => p.Life <= 0);
        foreach (var t in Toasts) t.T -= dt;
        Toasts.RemoveAll(t => t.T <= 0);
        foreach (var f in Floats) { f.Y -= dt * 14; f.T -= dt; }
        Floats.RemoveAll(f => f.T <= 0);
        UpdateAmbience(dt);
        if (InCave) return;
        // fireflies over the grass on warm nights
        string here = Region;
        if (IsNight && P.Weather != "rain" && here is "willow" or "marsh" or "coral" or "gnome" && Parts.Count(p => p.Kind == "firefly") < 16 && Util.Chance(dt * 4))
        {
            float fx = CamX + Util.Rand(0, Game.VW), fy = CamY + Util.Rand(0, Game.VH);
            if (W.IsLand((int)(fx / 16), (int)(fy / 16))) Parts.Add(new Particle { X = fx, Y = fy, Life = 9, Max = 9, G = Util.Rand(0, 6), C = new Color(220, 255, 130, 255), Kind = "firefly" });
        }
        foreach (var p in Parts.Where(p => p.Kind == "firefly")) { p.Vx = MathF.Sin(Time * 0.8f + p.G * 3) * 9; p.Vy = MathF.Cos(Time * 0.6f + p.G * 5) * 7; }
        // weather particles (world space, near the camera)
        string reg = W.RegionAt((int)((CamX + Game.VW / 2) / 16), (int)((CamY + Game.VH / 2) / 16));
        bool About(string id) { var i = World.IslandById[id]; return reg == id || MathF.Abs((CamX + Game.VW / 2) / 16 - i.Cx) < i.Rx + 8 && MathF.Abs((CamY + Game.VH / 2) / 16 - i.Cy) < i.Ry + 8; }
        bool frosty = About("frost"), embery = About("ember");
        if (frosty && Parts.Count(p => p.Kind == "snow") < 90 * Busyness && Util.Chance(dt * 60 * Busyness))
            Parts.Add(new Particle { X = CamX + Util.Rand(-20, Game.VW + 20), Y = CamY - 4, Vx = Util.Rand(-6, 6), Vy = Util.Rand(12, 24), Life = 14, Max = 14, C = Color.White, Kind = "snow", Size = Util.Chance(0.3) ? 2 : 1 });
        if (embery && Parts.Count(p => p.Kind == "ember") < 50 * Busyness && Util.Chance(dt * 25 * Busyness))
            Parts.Add(new Particle { X = CamX + Util.Rand(0, Game.VW), Y = CamY + Game.VH + 4, Vx = Util.Rand(-8, 8), Vy = Util.Rand(-30, -16), Life = 9, Max = 9, C = Util.Chance(0.5) ? new Color(255, 170, 60, 255) : new Color(255, 110, 40, 255), Kind = "ember" });
        if (P.Weather == "starfall" && Util.Chance(dt * 1.2))
            Parts.Add(new Particle { X = CamX + Util.Rand(0, Game.VW), Y = CamY + Util.Rand(-10, 60), Vx = Util.Rand(-140, -90), Vy = Util.Rand(60, 90), Life = 1.2f, Max = 1.2f, C = new Color(255, 245, 200, 255), Kind = "star" });
        if (!IsNight && P.Weather is "clear" or "cloudy" && (reg is "willow" or "coral" or "gnome") && Parts.Count(p => p.Kind == "butterfly") < 4 && Util.Chance(dt * 0.5))
            Parts.Add(new Particle { X = CamX + Util.Rand(0, Game.VW), Y = CamY + Util.Rand(0, Game.VH), Life = 20, Max = 20, C = Util.Pick(new[] { new Color(255, 240, 120, 255), new Color(255, 170, 200, 255), new Color(200, 220, 255, 255) }), Kind = "butterfly", G = Util.Rand(0, 6) });
        foreach (var p in Parts.Where(p => p.Kind == "butterfly"))
        {
            p.Vx = MathF.Sin(Time * 0.9f + p.G) * 22;
            p.Vy = MathF.Cos(Time * 0.6f + p.G * 1.7f) * 14;
        }
        foreach (var p in Parts.Where(p => p.Kind == "snow")) p.Vx = MathF.Sin(Time + p.Y * 0.05f) * 8;
    }

    /// <summary>Trees turn see-through when you walk behind them; grass and flowers get brushed aside.</summary>
    readonly HashSet<Prop> stirred = new();
    void UpdateFoliage(float dt)
    {
        foreach (var p in W.PropsNear(Pl.X, Pl.Y)) if (p.Fades || p.Sway > 0 || p.Nudge != 0) stirred.Add(p);
        stirred.RemoveWhere(p => p.Fade >= 1 && MathF.Abs(p.Nudge) < 0.05f && (MathF.Abs(p.X - Pl.X) > 60 || MathF.Abs(p.Y - Pl.Y) > 110));
        foreach (var p in stirred)
        {
            if (p.Fades)
            {
                bool hides = !InBoat && p.Sort > Pl.Y && Pl.Y > p.DrawY + 8 && MathF.Abs(Pl.X - p.X) < p.Width * 0.5f + 1;
                p.Fade = Util.Approach(p.Fade, hides ? 0.42f : 1, dt * 4);
            }
            else
            {
                bool brushed = Pl.Moving && MathF.Abs(Pl.X - p.X) < 9 && MathF.Abs(Pl.Y - p.Y) < 7;
                if (brushed && MathF.Abs(p.Nudge) < 1) { Snd.PlayVar("step_grass", 0.3f, 0.25f); }
                p.Nudge = brushed ? MathF.Sign(p.X - Pl.X + 0.01f) * 3 : p.Nudge * MathF.Exp(-dt * 5);
            }
        }
    }

    // ------------------------------------------------------------------ audio
    void UpdateAudio()
    {
        string reg = Region;
        string track;
        if (InCave)
        {
            Snd.SetTrack("cave");
            Snd.Ambient("drips", 0.8f);
            Snd.Ambient("lava", reg == "cave_ember" ? 0.6f : 0);
            foreach (var a in new[] { "waves", "rain", "wind", "birds", "crickets", "frogs", "gulls" }) Snd.Ambient(a, 0);
            return;
        }
        Snd.Ambient("drips", 0);
        Snd.Ambient("frogs", reg == "marsh" ? (IsNight ? 0.8f : 0.35f) : reg == "willow" && IsNight ? 0.2f : 0);
        Snd.Ambient("gulls", !IsNight && P.Weather != "rain" && (InBoat && NearShore || !InBoat && NearestWater() < 5 && reg is "willow" or "coral") ? 0.4f : 0);
        if (InBoat && string.IsNullOrEmpty(reg)) track = "sailing";
        else if (reg is "starfall" or "hollow" or "lantern" or "thalassa") track = reg;
        else if (IsNight) track = "night";
        else track = reg switch { "lantern" => "lantern", "hollow" => "hollow", "thalassa" => "thalassa", "marsh" => "marsh", "coral" => "coral", "frost" => "frost", "ember" => "ember", _ => "village" };
        if (InBoat && BoatSpeed() > 20 && !string.IsNullOrEmpty(reg) == false) track = "sailing";
        if (Fish.Boss != null && Fish.State is "reel") track = "boss";
        Snd.SetTrack(track);

        float shore = Math.Min(1, 4f / Math.Max(1, NearestWater()));
        bool island = !string.IsNullOrEmpty(reg) && !InBoat;
        Snd.Ambient("waves", InBoat ? 0.9f : 0.25f + 0.6f * shore);
        Snd.Ambient("rain", P.Weather == "rain" ? 0.9f : 0);
        Snd.Ambient("wind", reg == "frost" || P.Weather == "fog" || (InBoat && string.IsNullOrEmpty(reg)) ? 0.55f : 0);
        Snd.Ambient("lava", Vector2.Distance(new Vector2(Pl.X, Pl.Y), World.Spot("ember", 2, 0)) < 320 ? 0.8f : 0);
        Snd.Ambient("birds", island && !IsNight && P.Weather is "clear" or "cloudy" && reg is "willow" or "coral" or "marsh" or "gnome" ? 0.5f : 0);
        Snd.Ambient("crickets", island && IsNight && reg is "willow" or "marsh" or "coral" ? 0.45f : 0);
    }

    bool NearShore { get { int x = (int)(Pl.X / 16), y = (int)(Pl.Y / 16); return W.In(x, y) && W.Depth[y * World.W + x] < 12; } }

    float NearestWater()
    {
        int tx = (int)(Pl.X / 16), ty = (int)(Pl.Y / 16);
        for (int r = 0; r < 8; r++)
            for (int dy = -r; dy <= r; dy++)
                for (int dx = -r; dx <= r; dx++)
                    if (Math.Max(Math.Abs(dx), Math.Abs(dy)) == r && W.In(tx + dx, ty + dy) && W.T[(ty + dy) * World.W + tx + dx] == Tl.Ocean) return r;
        return 8;
    }
}

public static class Signs
{
    public static string Title(string k) => k switch
    {
        "welcome" => "Willowmere", "pond" => "Lily Pond", "dock" => "Willow Dock", "marsh" => "Mossy Marsh",
        "coral" => "Coral Cay", "frost" => "Frostpine", "ember" => "Ember Rock", "lantern" => "Lantern Isle", "hollow" => "Hollow Reach", "thalassa" => "Old Thalassa", _ => "Sign",
    };

    public static string[] Text(string k) => k switch
    {
        "welcome" => new[] { "Welcome to Willowmere! Pip's Tackle is to the east, Marla's fish market is just south of it, and the dock is down the path.", "New to the isles? Press ESC and open the Guide. It's full of pictures!" },
        "pond" => new[] { "Lily Pond: freshwater fish live here. Some only bite at night!" },
        "dock" => new[] { "Willow Dock. Boats leave from here. Use a dock post to call your boat to any dock." },
        "marsh" => new[] { "Mossy Marsh. Fish in the murky pools. Beware: some marsh fish are VERY heavy." },
        "coral" => new[] { "Coral Cay! The lagoon around this island is the Coral Lagoon. Bright fish, big rays." },
        "frost" => new[] { "Frostpine. The lake fish are cold, quick and heavy. Bring a strong rod." },
        "ember" => new[] { "Ember Rock. DANGER: lava. Only heat-proof rods can fish the caldera." },
        "lantern" => new[] { "Lantern Isle. The Lotus Springs are warm, the tea is warmer. The festival never really ends." },
        "hollow" => new[] { "Hollow Reach. Fish the Ghostlight Pools at your own risk. Lost property: ask at the wreck." },
        "thalassa" => new[] { "OLD THALASSA, pearl of the sea. Population: crabs, mostly. Please do not wake the fountain." },
        _ => new[] { "..." },
    };
}

using System.Numerics;
using Raylib_cs;

namespace Driftwood;

/// <summary>
/// The two arcades. Every game here is about quick hands and a good memory: nothing is left to chance,
/// and tickets can only be swapped for prizes, never for coins.
/// </summary>
public class ArcadeMenu : Menu
{
    sealed class Game1 { public string Id, Name, How, Icon; }
    static readonly Game1 Crabs = new() { Id = "crabs", Name = "Crab Pop", How = "Pop the crabs. Gold ones count triple. Leave the pufferfish alone!", Icon = "hand" };
    static readonly Game1 Rings = new() { Id = "rings", Name = "Ring Toss", How = "Six rings. Let go when the ring is right over a bottle.", Icon = "ball" };
    static readonly Game1 Lights = new() { Id = "lights", Name = "Lantern Song", How = "Watch the lanterns, then play their song back.", Icon = "music" };

    /// <summary>What tickets buy: a reward string and its price.</summary>
    public static readonly (string what, int price)[] Prizes =
    {
        ("item:firework:3", 4), ("item:crate_wood:1", 5), ("item:smoothie:1", 8), ("item:crate_iron:1", 14), ("item:crate_gold:1", 40),
        ("hat:cat", 60), ("item:crate_star:1", 110), ("item:relic:1", 150), ("rod:arcade", 260),
    };

    readonly string keeper;
    readonly Game1[] games;
    Game1 playing;
    bool ranked;            // one of today's five games, so it pays tickets
    int won = -1; bool best;
    float gt;

    public ArcadeMenu(Session s, string keeper) : base(s) { this.keeper = keeper; games = keeper == "dot" ? new[] { Crabs, Rings } : new[] { Lights, Rings }; }
    public override bool PausesTime => true;

    protected override void Draw(float dt)
    {
        var r = Ui.Panel(Ui.Center(404, 236));
        // a string of bulbs round the whole thing
        for (int i = 0; i < 40; i++) { bool on = (i + (int)(T * 3)) % 3 == 0; Raylib.DrawRectangle((int)(r.X + 6 + i * 10), (int)r.Y - 2, 4, 4, Pal.Outline); Raylib.DrawRectangle((int)(r.X + 7 + i * 10), (int)r.Y - 1, 2, 2, on ? Pal.Hex("fff0a0") : Pal.HSV(i * 0.13f, 0.6f, 0.8f)); }
        if (playing != null) { gt += dt; if (won >= 0) Score(r); else Play(r, dt); return; }
        Ui.Title(r, keeper == "dot" ? "CORAL ARCADE" : "LANTERN ARCADE");
        if (Ui.CloseButton(r) || Esc()) { Close(); return; }
        Pics.Icon("ticket", r.Right() - 120, r.Y + 14); Text.Draw(S.P.Stat("tickets").ToString(), r.Right() - 110, r.Y + 10, Pal.Ink);
        Pics.Icon("coin", r.Right() - 80, r.Y + 14); Text.Draw(Util.Coins(S.P.Coins), r.Right() - 70, r.Y + 10, Pal.Ink);
        int left = S.PlaysLeft;
        for (int i = 0; i < games.Length; i++)
        {
            var g = games[i]; var c = new Rectangle(r.X + 10 + i * 194, r.Y + 34, 188, 74);
            Ui.Panel(c, Style.Inset, false);
            Pics.Icon(g.Icon, c.X + 20, c.Y + 20, 2); Text.Draw(g.Name, c.X + 40, c.Y + 8, Pal.Ink);
            Text.DrawWrapped(g.How, c.X + 40, c.Y + 20, 142, Pal.InkLight, 10, 3);
            float hi = S.Record("arcade_" + g.Id);
            if (hi > 0) { Pics.Icon("trophy", c.X + 12, c.Bottom() - 13); Text.Draw($"{hi:0}", c.X + 21, c.Bottom() - 17, Pal.Ink); }
            bool can = left == 0 || S.P.Coins >= Session.PlayPrice;
            if (Ui.Button(new Rectangle(c.Right() - 106, c.Bottom() - 20, 100, 15), left > 0 ? $"Play  ({Session.PlayPrice}c)" : "Play for fun", can, false, Pal.Accent) || Input.Pressed(KeyboardKey.One + i) && can) { Begin(g); return; }
        }
        Text.Draw(left > 0 ? $"{left} of today's {Session.PlaysPerDay} ticket games left" : "No more tickets today. Games are free until tomorrow!", r.CX(), r.Y + 113, Pal.InkLight, 1, Align.Center);
        // prizes
        Text.Draw("PRIZES", r.X + 12, r.Y + 126, Pal.Ink);
        for (int i = 0; i < Prizes.Length; i++)
        {
            var (what, price) = Prizes[i]; var q = what.Split(':');
            bool have = q[0] == "hat" ? S.P.Hats.Contains(q[1]) : q[0] == "rod" && S.P.Rods.Contains(q[1]);
            bool ok = !have && S.P.Stat("tickets") >= price;
            var t = new Rectangle(r.X + 10 + i * 43, r.Y + 138, 39, 40);
            string nm = q[0] switch { "hat" => Items.HatById[q[1]].Name, "rod" => Items.RodById[q[1]].Name + ": " + Items.RodById[q[1]].AbilityDesc, _ => Items.ItemById[q[1]].Name + (q[2] != "1" ? " x" + q[2] : "") };
            void Pic(float x, float y) { if (q[0] == "rod") Pics.Rod(q[1], x, y); else if (q[0] == "hat") People.Draw(new Look { Hat = "cat", Hair = "short" }, Dir.Down, 0, x, y + 22, 18); else Pics.Icon(Items.ItemById[q[1]].Icon, x, y, 2); }
            if (Ui.Tile(t, null, null, nm, have ? "yours" : price.ToString(), null, ok, Pic))
            {
                S.P.AddStat("tickets", -price);
                S.Toast(S.GiveReward(what), Pal.Gold, "ticket"); Snd.Play("tada", 1, 0.7f); S.Feel("heart");
            }
        }
        Text.DrawWrapped(keeper == "dot" ? "Dot: \"No luck, no tricks. Just hands!\"" : "Momo: \"My grandmother got eleven. Nobody's close.\"", r.X + 12, r.Y + 188, 300, Pal.InkLight);
        Text.DrawWrapped("Tickets are only good for prizes, and stay with you from day to day.", r.X + 12, r.Y + 204, 360, Pal.InkLight);
    }

    void Begin(Game1 g)
    {
        ranked = S.PlaysLeft > 0;
        if (ranked) { if (!S.Spend(Session.PlayPrice)) return; S.CountPlay(); }
        playing = g; won = -1; gt = 0; score = 0;
        StartCrabs(); StartRings(); StartLights();
        Snd.Play("go");
    }

    /// <summary>For the tester: straight to a finished game.</summary>
    public void Finish(string id, int points) { playing = id == "crabs" ? Crabs : id == "rings" ? Rings : Lights; ranked = S.PlaysLeft > 0; if (ranked) S.CountPlay(); score = points; End(); }
    public void Start(string id) => Begin(id == "crabs" ? Crabs : id == "rings" ? Rings : Lights);

    public static int Tickets(string game, int score) => Math.Clamp(game switch { "crabs" => score / 3, "rings" => (int)(score * 0.6f), _ => score + Math.Max(0, score - 6) }, 1, 12);

    void End()
    {
        won = ranked ? Tickets(playing.Id, score) : 0; gt = 0;
        string key = "arcade_" + playing.Id;
        best = score > S.Record(key); if (best) S.P.Records[key] = score;
        if (won > 0) S.P.AddStat("tickets", won);
        S.AddXp(5 + score);
        Snd.Play(best ? "tada" : "quest");
    }

    void Score(Rectangle r)
    {
        Text.Draw(playing.Name.ToUpper(), r.CX(), r.Y + 22, Pal.InkLight, 1, Align.Center);
        Text.Draw(((int)Math.Min(score, gt * 30)).ToString(), r.CX(), r.Y + 48, Pal.Ink, 4, Align.Center);
        if (best && gt > 0.6f) Text.Draw("NEW BEST!", r.CX(), r.Y + 92, Pal.Hex("c85a50"), 2, Align.Center);
        else Text.Draw($"best: {S.Record("arcade_" + playing.Id):0}", r.CX(), r.Y + 96, Pal.InkLight, 1, Align.Center);
        if (won > 0) for (int i = 0; i < won; i++) { float k = Math.Clamp((gt - 0.5f - i * 0.08f) * 5, 0, 1); if (k > 0) Pics.Icon("ticket", r.CX() - (won - 1) * 8 + i * 16, r.Y + 132 - MathF.Sin(k * MathF.PI) * 10, 1); }
        else Text.Draw("Just for fun!", r.CX(), r.Y + 128, Pal.InkLight, 1, Align.Center);
        if (Ui.Button(new Rectangle(r.CX() - 104, r.Bottom() - 50, 100, 18), S.PlaysLeft > 0 ? $"Again ({Session.PlayPrice}c)" : "Again", S.PlaysLeft == 0 || S.P.Coins >= Session.PlayPrice, false, Pal.Accent)) { Begin(playing); return; }
        if (Ui.Button(new Rectangle(r.CX() + 4, r.Bottom() - 50, 100, 18), "Done") || gt > 0.6f && Esc()) playing = null;
    }

    int score;
    void Play(Rectangle r, float dt)
    {
        if (Esc()) { End(); return; }
        Text.Draw(playing.Name.ToUpper(), r.X + 12, r.Y + 10, Pal.Ink);
        Text.Draw(score.ToString(), r.Right() - 14, r.Y + 7, Pal.Ink, 2, Align.Right);
        var f = new Rectangle(r.X + 10, r.Y + 28, r.Width - 20, r.Height - 38);
        Ui.RRect(f.Inflate(1), Pal.Outline);
        switch (playing.Id) { case "crabs": CrabGame(f, dt); break; case "rings": RingGame(f, dt); break; default: LightGame(f, dt); break; }
    }

    // ------------------------------------------------------------------ crab pop
    sealed class Hole { public float T, Len; public int Kind; public bool Hit; }     // 0 nothing, 1 crab, 2 gold, 3 pufferfish
    readonly Hole[] holes = Enumerable.Range(0, 9).Select(_ => new Hole()).ToArray();
    static readonly KeyboardKey[] HoleKeys = { KeyboardKey.Q, KeyboardKey.W, KeyboardKey.E, KeyboardKey.A, KeyboardKey.S, KeyboardKey.D, KeyboardKey.Z, KeyboardKey.X, KeyboardKey.C };
    const float CrabLen = 24;
    float nextCrab, clock;
    void StartCrabs() { foreach (var h in holes) h.Kind = 0; nextCrab = 0.7f; clock = CrabLen; }

    void CrabGame(Rectangle f, float dt)
    {
        Ui.RRect(f, Pal.Hex("f0d8a0"));
        for (int i = 0; i < 70; i++) Raylib.DrawRectangle((int)(f.X + Util.Hash01(i, 1) * (f.Width - 3)), (int)(f.Y + Util.Hash01(i, 2) * (f.Height - 3)), 2, 1, Pal.Hex(i % 2 == 0 ? "dcc088" : "fbe8bc"));
        for (int x = 0; x < f.Width; x += 4) Raylib.DrawRectangle((int)f.X + x, (int)f.Y, 4, 10 + (int)(MathF.Sin(T * 2 + x * 0.05f) * 3), Pal.Hex("6ad0d8"));
        clock -= dt; nextCrab -= dt;
        float hard = 1 - clock / CrabLen;
        if (nextCrab <= 0)
        {
            nextCrab = 0.75f - hard * 0.42f;
            var free = Enumerable.Range(0, 9).Where(i => holes[i].Kind == 0).ToList();
            if (free.Count > 0) { var h = holes[Util.Pick(free)]; h.Kind = Util.Chance(0.16) ? 3 : Util.Chance(0.14) ? 2 : 1; h.T = 0; h.Hit = false; h.Len = (h.Kind == 2 ? 0.85f : 1.35f) - hard * 0.45f; Snd.PlayVar("nibble", 0.2f, 0.5f); }
        }
        for (int i = 0; i < 9; i++)
        {
            var h = holes[i]; float x = f.CX() + (i % 3 - 1) * 92, y = f.Y + 52 + i / 3 * 54;
            Raylib.DrawEllipse((int)x, (int)y, 27, 9, Pal.Hex("b8905a")); Raylib.DrawEllipse((int)x, (int)y, 23, 7, Pal.Hex("5a3a2a"));
            if (h.Kind > 0)
            {
                h.T += dt;
                float up = h.Hit ? Math.Max(0, 1 - h.T * 6) : Math.Min(1, Math.Min(h.T * 8, (h.Len - h.T) * 8));
                Raylib.BeginScissorMode((int)x - 30, (int)y - 44, 60, 46);
                Crab(x, y + 22 - up * 26, h.Kind, h.Hit);
                Raylib.EndScissorMode();
                if (h.T > h.Len || h.Hit && h.T > 0.2f) h.Kind = 0;
            }
            Text.Draw(HoleKeys[i].ToString(), x + 32, y - 2, Pal.Hex("a88450"));
            bool hit = Input.Pressed(HoleKeys[i]) || Input.Clicked(new Rectangle(x - 30, y - 34, 60, 44));
            if (!hit) continue;
            if (h.Kind == 0 || h.Hit) { Snd.PlayVar("thud", 0.1f, 0.5f); continue; }
            h.Hit = true; h.T = 0;
            if (h.Kind == 3) { score = Math.Max(0, score - 3); Snd.Play("error"); }
            else { score += h.Kind == 2 ? 3 : 1; Snd.PlayVar("pop", 0.1f); if (h.Kind == 2) Snd.Play("coin"); }
        }
        Ui.Bar(new Rectangle(f.X + 8, f.Bottom() - 8, f.Width - 16, 4), clock / CrabLen, clock < 5 ? Pal.Red : Pal.Hex("8ab88a"));
        if (clock <= 0) End();
    }

    static void Crab(float x, float y, int kind, bool hit)
    {
        int X = (int)x, Y = (int)y; var o = Pal.Outline;
        if (kind == 3)
        {
            Raylib.DrawCircle(X, Y, 15, o); Raylib.DrawCircle(X, Y, 14, Pal.Hex("e8c860")); Raylib.DrawCircle(X, Y + 4, 10, Pal.Hex("fff4d0"));
            for (int i = 0; i < 9; i++) { float a = MathF.PI + i * MathF.PI / 8; Raylib.DrawLineEx(new(X + MathF.Cos(a) * 13, Y + MathF.Sin(a) * 13), new(X + MathF.Cos(a) * 18, Y + MathF.Sin(a) * 18), 2, o); }
        }
        else
        {
            var c = Pal.Hex(kind == 2 ? "ffc83c" : "f0684a"); var l = Pal.Mix(c, Color.White, 0.4f);
            foreach (int d in new[] { -1, 1 }) { Raylib.DrawCircle(X + d * 19, Y - 6, 7, o); Raylib.DrawCircle(X + d * 19, Y - 6, 6, c); Raylib.DrawTriangle(new(X + d * 19 - 3, Y - 13), new(X + d * 19, Y - 6), new(X + d * 19 + 3, Y - 13), o); Raylib.DrawRectangle(X + d * 6 - 1, Y - 17, 3, 8, o); }
            Raylib.DrawEllipse(X, Y + 2, 17, 12, o); Raylib.DrawEllipse(X, Y + 2, 16, 11, c); Raylib.DrawEllipse(X - 3, Y - 2, 9, 4, l);
            foreach (int d in new[] { -1, 1 }) { Raylib.DrawCircle(X + d * 6, Y - 17, 4, o); Raylib.DrawCircle(X + d * 6, Y - 17, 3, Color.White); }
        }
        foreach (int d in new[] { -1, 1 })
        {
            int ex = X + d * 6, ey = kind == 3 ? Y - 4 : Y - 17;
            if (hit) { Raylib.DrawLine(ex - 2, ey - 2, ex + 3, ey + 3, o); Raylib.DrawLine(ex + 2, ey - 2, ex - 3, ey + 3, o); } else Raylib.DrawRectangle(ex - 1, ey - 1, 2, 3, o);
        }
        Raylib.DrawRectangle(X - 2, Y + 5, 5, hit ? 3 : 1, o);
    }

    // ------------------------------------------------------------------ ring toss
    int rings; float aimT, flyT, flyX; int flyHit; float say;
    string said; readonly List<(int bottle, float dx)> onBottle = new();
    void StartRings() { rings = 6; aimT = 0; flyT = -1; onBottle.Clear(); said = null; }
    float AimX() => MathF.Sin(aimT * (1.5f + (6 - rings) * 0.28f)) * (0.86f + 0.14f * MathF.Sin(aimT * 0.7f));

    void RingGame(Rectangle f, float dt)
    {
        Raylib.DrawRectangleGradientV((int)f.X, (int)f.Y, (int)f.Width, (int)f.Height, Pal.Hex("5a3a72"), Pal.Hex("c86a7a"));
        for (int i = 0; i < 12; i++) { var c = Pal.Hex(i % 2 == 0 ? "ffe8c8" : "e86a6a"); Raylib.DrawRectangle((int)(f.X + i * f.Width / 12), (int)f.Y, (int)(f.Width / 12) + 1, 16, c); Raylib.DrawCircle((int)(f.X + (i + 0.5f) * f.Width / 12), (int)f.Y + 16, f.Width / 24, c); }
        float shelf = f.Bottom() - 46;
        Raylib.DrawRectangle((int)f.X, (int)shelf, (int)f.Width, 46, Pal.Hex("7a4a34")); Raylib.DrawRectangle((int)f.X, (int)shelf, (int)f.Width, 4, Pal.Hex("b87a4e"));
        aimT += flyT < 0 ? dt : 0; say -= dt;
        float half = f.Width / 2 - 30;
        for (int b = 0; b < 5; b++)
        {
            float x = f.CX() + (b - 2) * half * 0.42f; bool gold = b == 2; var g = Pal.Hex(gold ? "ffd050" : b % 2 == 0 ? "6ac0a0" : "6a9ad8");
            Raylib.DrawRectangle((int)x - 9, (int)shelf - 28, 18, 29, Pal.Outline); Raylib.DrawRectangle((int)x - 8, (int)shelf - 27, 16, 27, g); Raylib.DrawRectangle((int)x - 6, (int)shelf - 25, 3, 20, Pal.Mix(g, Color.White, 0.5f));
            Raylib.DrawRectangle((int)x - 4, (int)shelf - 42, 8, 15, Pal.Outline); Raylib.DrawRectangle((int)x - 3, (int)shelf - 41, 6, 15, g);
            int k = 0; foreach (var (w, dx) in onBottle) if (w == b) { Ring(x + dx, shelf - 24 + k * -4, 1); k++; }
            if (gold) Text.Draw("x2", x, shelf + 10, Pal.Gold, 1, Align.Center);
        }
        float ax = f.CX() + AimX() * half, top = f.Y + 44;
        if (flyT < 0 && rings > 0)
        {
            Ring(ax, top + MathF.Sin(T * 5) * 1.5f, 1);
            for (float y = top + 12; y < shelf - 44; y += 7) Raylib.DrawRectangle((int)ax, (int)y, 1, 3, Pal.A(Color.White, 90));
            if (gt > 0.3f && (Input.Pressed(KeyboardKey.Space, KeyboardKey.E, KeyboardKey.Enter) || Input.Clicked(f)))
            {
                flyT = 0; flyX = ax; rings--; flyHit = -1;
                for (int b = 0; b < 5; b++) if (MathF.Abs(ax - (f.CX() + (b - 2) * half * 0.42f)) < 13) flyHit = b;
                Snd.Play("whoosh", 1.3f, 0.6f);
            }
        }
        else if (flyT >= 0)
        {
            flyT += dt * 2.6f; float k = Math.Min(1, flyT), y = top + (flyHit >= 0 ? shelf - 34 - top : f.Bottom() - 12 - top) * k * k;
            Ring(flyX, y, 1);
            if (flyT >= 1)
            {
                flyT = -1;
                if (flyHit >= 0)
                {
                    float off = flyX - (f.CX() + (flyHit - 2) * half * 0.42f); bool dead = MathF.Abs(off) < 4; int p = (dead ? 3 : 1) * (flyHit == 2 ? 2 : 1);
                    score += p; onBottle.Add((flyHit, off * 0.3f)); said = dead ? $"Dead centre! +{p}" : $"+{p}"; Snd.Play(dead ? "sparkle" : "coin"); Snd.Play("pop");
                }
                else { said = "Miss!"; Snd.Play("thud", 1, 0.6f); }
                say = 1;
                if (rings == 0) gt = 0;
            }
        }
        else if (gt > 1) { End(); return; }
        if (say > 0) Text.DrawOutlined(said, f.CX(), f.Y + 72 - (1 - say) * 10, Pal.Gold, Pal.Outline, 2, Align.Center);
        for (int i = 0; i < rings; i++) Ring(f.X + 16 + i * 16, f.Bottom() - 10, 0.6f);
        Text.Draw("SPACE: let go", f.Right() - 8, f.Bottom() - 14, Pal.Hex("ffe8c8"), 1, Align.Right);
    }

    static void Ring(float x, float y, float s)
    {
        for (int i = 0; i < 3; i++) Raylib.DrawEllipseLines((int)x, (int)y + i, 12 * s, 4.5f * s, i == 1 ? Pal.Hex("ff8a5a") : Pal.Outline);
        Raylib.DrawEllipseLines((int)x, (int)y + 1, 11 * s, 4 * s, Pal.Hex("ffc08a"));
    }

    // ------------------------------------------------------------------ lantern song
    readonly List<int> song = new(); int at; float beat; bool listening; int lit = -1; float litT;
    static readonly KeyboardKey[][] LightKeys = { new[] { KeyboardKey.Left, KeyboardKey.A }, new[] { KeyboardKey.Up, KeyboardKey.W }, new[] { KeyboardKey.Down, KeyboardKey.S }, new[] { KeyboardKey.Right, KeyboardKey.D } };
    static readonly string[] LightCols = { "ff6a6a", "ffd050", "6ad08a", "6ab0ff" };
    static readonly float[] Notes = { 0.75f, 0.95f, 1.12f, 1.42f };
    void StartLights() { song.Clear(); song.Add(Util.RandI(0, 3)); song.Add(Util.RandI(0, 3)); at = 0; beat = 0.9f; listening = false; lit = -1; }
    public IReadOnlyList<int> Song => song; public bool MyTurn => listening && at < song.Count; public int NextNote => song[at];

    void LightGame(Rectangle f, float dt)
    {
        Raylib.DrawRectangleGradientV((int)f.X, (int)f.Y, (int)f.Width, (int)f.Height, Pal.Hex("1c1a40"), Pal.Hex("4a2a5a"));
        for (int i = 0; i < 40; i++) Raylib.DrawRectangle((int)(f.X + Util.Hash01(i, 5) * f.Width), (int)(f.Y + Util.Hash01(i, 6) * f.Height * 0.8f), 1, 1, Pal.A(Color.White, 60 + (int)(60 * MathF.Sin(T * 2 + i))));
        litT -= dt; if (litT <= 0) lit = -1;
        if (!listening)
        {
            beat -= dt;
            if (beat <= 0)
            {
                if (at < song.Count) { Light(song[at++]); beat = Math.Max(0.28f, 0.62f - song.Count * 0.03f); }
                else { listening = true; at = 0; }
            }
        }
        for (int i = 0; i < 4; i++)
        {
            float x = f.CX() + (i - 1.5f) * 82, y = f.Y + 92 + MathF.Sin(T * 1.4f + i) * 3; var c = Pal.Hex(LightCols[i]); bool on = lit == i;
            Raylib.DrawLine((int)x, (int)f.Y, (int)x, (int)y - 30, Pal.Hex("8a6a5a"));
            if (on) for (int g = 0; g < 4; g++) Raylib.DrawCircle((int)x, (int)y, 58 - g * 9, Pal.A(c, 26));
            Raylib.DrawEllipse((int)x, (int)y, 27, 31, Pal.Outline); Raylib.DrawEllipse((int)x, (int)y, 26, 30, on ? Pal.Mix(c, Color.White, 0.45f) : Pal.Shade(c, 0.55f));
            Raylib.DrawEllipse((int)x - 7, (int)y, 8, 27, on ? Pal.Mix(c, Color.White, 0.75f) : Pal.Shade(c, 0.68f));
            Raylib.DrawRectangle((int)x - 14, (int)y - 34, 28, 6, Pal.Outline); Raylib.DrawRectangle((int)x - 13, (int)y - 33, 26, 4, Pal.Hex("8a5a3a")); Raylib.DrawRectangle((int)x - 14, (int)y + 28, 28, 6, Pal.Outline); Raylib.DrawRectangle((int)x - 13, (int)y + 29, 26, 4, Pal.Hex("8a5a3a"));
            Ui.KeyCap(new[] { "<", "^", "v", ">" }[i], x - 6, y + 42);
            if (!listening || !(Input.Pressed(LightKeys[i]) || Input.Clicked(new Rectangle(x - 30, y - 36, 60, 74)))) continue;
            if (song[at] != i) { Snd.Play("error"); Light(song[at]); End(); return; }
            Light(i);
            if (++at < song.Count) continue;
            score = song.Count; listening = false; at = 0; beat = 0.9f; song.Add(Util.RandI(0, 3)); Snd.Play("sparkle", 1, 0.5f);
            if (score >= 14) { End(); return; }
        }
        Text.Draw(listening ? "Your turn!" : "Watch...", f.CX(), f.Bottom() - 18, Pal.Hex("ffe8c8"), 1, Align.Center);
    }

    void Light(int i) { lit = i; litT = 0.26f; Snd.Play("bell", Notes[i], 0.7f); }
}

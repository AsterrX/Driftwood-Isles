using System.Numerics;
using Raylib_cs;

namespace Driftwood;

/// <summary>
/// The Shell Casino on Coral Cay: roulette, blackjack and Casino Hold'em, played with your coins.
/// Every table has a smallest and a largest bet, and the house edge is the real one (a single-zero wheel,
/// blackjack paying 3 to 2, the dealer qualifying with a pair of fours).
/// </summary>
public class CasinoMenu : Menu
{
    public const long MinBet = 10, MaxBet = 5000;
    /// <summary>Moves the tables sideways, for the tall TikTok clips (where the wheel would sit off the left edge).</summary>
    public static float ShiftX;
    static readonly long[] Chips = { 10, 50, 100, 500, 1000 };
    static readonly string[] ChipColors = { "f4f0e6", "e0504a", "3a8ad0", "3aa060", "2a2a3a" };

    enum Table { Lobby, Roulette, Blackjack, Holdem }
    Table at = Table.Lobby;
    int chip = 1;                       // which chip is in your hand
    string say;                         // what the dealer says
    float sayT;

    public CasinoMenu(Session s) : base(s) { }
    public override bool PausesTime => true;

    // ------------------------------------------------------------------ shared
    static readonly Random Rng = new();
    static readonly Color Felt = Pal.Hex("1f6a4a"), FeltDark = Pal.Hex("17523a"), FeltLine = Pal.Hex("e8d9a8"), Gold = Pal.Hex("f2c063");

    void Say(string s) { say = s; sayT = 0; }

    void Won(long back, long staked, string how)
    {
        // back: everything returned, stake included
        if (back > 0) { S.P.Coins += back; Snd.Play(back > staked ? "coin" : "tick"); }
        long net = back - staked;
        S.P.AddStat("casino_net", net); if (net > 0) S.P.AddStat("casino_won", net);
        if (net > 0) { S.Feel("wow"); if (net >= 1000) Snd.Play("tada", 1, 0.7f); }
        Say(how);
    }

    bool Take(long n)
    {
        if (n <= 0) return false;
        if (S.P.Coins < n) { Snd.Play("error"); Say("Not enough coins for that."); return false; }
        S.P.Coins -= n; Snd.PlayVar("tick", 0.1f, 0.5f); return true;
    }

    /// <summary>The chips you can pick up, and how much each is worth.</summary>
    void ChipRack(float x, float y)
    {
        for (int i = 0; i < Chips.Length; i++)
        {
            var c = new Vector2(x + i * 22, y);
            bool hover = Input.Hover(new Rectangle(c.X - 9, c.Y - 9, 18, 18));
            DrawChip(c.X, c.Y - (i == chip ? 3 : 0), i, i == chip || hover);
            if (hover && Input.Click) { chip = i; Snd.PlayVar("tick", 0.1f, 0.4f); Input.ClickConsumed = true; }
        }
        
    }

    static void DrawChip(float x, float y, int i, bool lit = false)
    {
        var col = Pal.Hex(ChipColors[i]);
        Raylib.DrawCircle((int)x, (int)y + 1, 9, Pal.Outline);
        Raylib.DrawCircle((int)x, (int)y, 9, Pal.Outline);
        Raylib.DrawCircle((int)x, (int)y, 8, col);
        for (int k = 0; k < 6; k++) { float a = k * MathF.PI / 3; Raylib.DrawRectangle((int)(x + MathF.Cos(a) * 6.5f) - 1, (int)(y + MathF.Sin(a) * 6.5f) - 1, 2, 2, i == 0 ? Pal.Hex("c04040") : Pal.White); }
        Raylib.DrawCircle((int)x, (int)y, 5, lit ? Pal.Mix(col, Pal.White, 0.3f) : col);
        string v = Chips[i] >= 1000 ? $"{Chips[i] / 1000}k" : Chips[i].ToString();
        Text.Draw(v, x, y - 4, i is 0 ? Pal.Ink : Pal.White, 1, Align.Center);
    }

    /// <summary>A little pile of chips worth n, at the middle of a spot.</summary>
    static void Stack(float x, float y, long n)
    {
        int h = 0;
        for (int i = Chips.Length - 1; i >= 0 && h < 6; i--)
            while (n >= Chips[i] && h < 6) { n -= Chips[i]; DrawChipSmall(x, y - h * 2, i); h++; }
    }

    /// <summary>One chip in the corner of a spot, the colour of the biggest chip in the bet.</summary>
    static void Marker(float x, float y, long n)
    {
        int i = Chips.Length - 1; while (i > 0 && Chips[i] > n) i--;
        Raylib.DrawCircle((int)x, (int)y, 5, Pal.Outline); Raylib.DrawCircle((int)x, (int)y, 4, Pal.Hex(ChipColors[i]));
        Raylib.DrawCircle((int)x, (int)y, 2, Pal.Mix(Pal.Hex(ChipColors[i]), Pal.White, 0.4f));
    }

    static void DrawChipSmall(float x, float y, int i)
    {
        Raylib.DrawEllipse((int)x, (int)y + 1, 6, 3, Pal.Outline);
        Raylib.DrawEllipse((int)x, (int)y, 6, 3, Pal.Outline);
        Raylib.DrawEllipse((int)x, (int)y, 5, 2, Pal.Hex(ChipColors[i]));
    }

    static void Tri(Vector2 a, Vector2 b, Vector2 c, Color col)
    {
        // raylib wants them going one way round; take whichever order we're given
        float cross = (b.X - a.X) * (c.Y - a.Y) - (b.Y - a.Y) * (c.X - a.X);
        if (cross > 0) (b, c) = (c, b);
        Raylib.DrawTriangle(a, b, c, col);
    }

    /// <summary>A suit symbol: 0 spades, 1 hearts, 2 diamonds, 3 clubs.</summary>
    static void Suit(int s, float x, float y, float k, Color col)
    {
        switch (s)
        {
            case 1: Raylib.DrawCircle((int)(x - 2 * k), (int)(y - 1 * k), 2.2f * k, col); Raylib.DrawCircle((int)(x + 2 * k), (int)(y - 1 * k), 2.2f * k, col); Tri(new(x - 4.2f * k, y - 0.4f * k), new(x + 4.2f * k, y - 0.4f * k), new(x, y + 4.5f * k), col); break;
            case 2: Tri(new(x, y - 4.5f * k), new(x - 3.4f * k, y), new(x + 3.4f * k, y), col); Tri(new(x, y + 4.5f * k), new(x - 3.4f * k, y), new(x + 3.4f * k, y), col); break;
            case 0: Raylib.DrawCircle((int)(x - 2 * k), (int)(y + 1 * k), 2.2f * k, col); Raylib.DrawCircle((int)(x + 2 * k), (int)(y + 1 * k), 2.2f * k, col); Tri(new(x - 4.2f * k, y + 0.4f * k), new(x + 4.2f * k, y + 0.4f * k), new(x, y - 4.5f * k), col); Raylib.DrawRectangle((int)(x - 0.5f * k), (int)(y + 1 * k), (int)Math.Max(1, k), (int)(3.5f * k), col); break;
            default: Raylib.DrawCircle((int)x, (int)(y - 2 * k), 2 * k, col); Raylib.DrawCircle((int)(x - 2.2f * k), (int)(y + 0.8f * k), 2 * k, col); Raylib.DrawCircle((int)(x + 2.2f * k), (int)(y + 0.8f * k), 2 * k, col); Raylib.DrawRectangle((int)(x - 0.5f * k), (int)y, (int)Math.Max(1, k), (int)(4 * k), col); break;
        }
    }

    static readonly string[] RankName = { "A", "2", "3", "4", "5", "6", "7", "8", "9", "10", "J", "Q", "K" };

    /// <summary>A playing card (0-51: rank is c % 13 with the ace first, suit is c / 13).</summary>
    static void Card(float x, float y, int c, bool up = true, float lift = 0)
    {
        var r = new Rectangle(x, y - lift, 22, 30);
        Ui.Soft(r.Inflate(1).Move(0, 1), Pal.Outline); Ui.Soft(r.Inflate(1), Pal.Outline);
        if (!up)
        {
            Ui.Soft(r, Pal.Hex("b84a4a"));
            for (int i = 0; i < 5; i++) for (int j = 0; j < 7; j++) if ((i + j) % 2 == 0) Raylib.DrawRectangle((int)r.X + 2 + i * 4, (int)r.Y + 2 + j * 4, 2, 2, Pal.Hex("e07a6a"));
            return;
        }
        Ui.Soft(r, Pal.Hex("fffaf0"));
        int suit = c / 13 % 4, rank = c % 13;
        var col = suit is 1 or 2 ? Pal.Hex("c83a3a") : Pal.Hex("2a2a3a");
        Text.Draw(RankName[rank], r.X + 2, r.Y + 1, col);
        Suit(suit, r.X + 4.5f, r.Y + 14, 0.7f, col);
        Suit(suit, r.CX() + 2, r.CY() + 4, 1.25f, col);
    }

    // ------------------------------------------------------------------ the room
    protected override void Draw(float dt)
    {
        sayT += dt;
        var box = Ui.Center(452, 252); box.X += ShiftX;
        var r = Ui.Panel(box);
        // marquee bulbs along the top
        for (int i = 0; i < 44; i++) { bool on = (i + (int)(T * 4)) % 4 == 0; Raylib.DrawRectangle((int)(r.X + 6 + i * 10), (int)r.Y - 2, 4, 4, Pal.Outline); Raylib.DrawRectangle((int)(r.X + 7 + i * 10), (int)r.Y - 1, 2, 2, on ? Pal.Hex("fff0a0") : Pal.Hex("c8902a")); }
        Ui.Title(r, at switch { Table.Roulette => "ROULETTE", Table.Blackjack => "BLACKJACK", Table.Holdem => "CASINO HOLD'EM", _ => "THE SHELL CASINO" });
        Pics.Icon("coin", r.Right() - 86, r.Y + 14); Text.Draw(Util.Coins(S.P.Coins), r.Right() - 76, r.Y + 10, Pal.Ink);
        bool busy = at == Table.Roulette && spinning || at == Table.Blackjack && bjState is BJ.Dealer || at == Table.Holdem && heState == HE.Reveal && heT < 1.2f;
        if (Ui.CloseButton(r) || Esc())
        {
            if (at == Table.Lobby) { Close(); return; }
            if (!busy) { Leave(); return; }
        }
        var body = new Rectangle(r.X + 8, r.Y + 30, r.Width - 16, r.Height - 38);
        switch (at)
        {
            case Table.Lobby: Lobby(body); break;
            case Table.Roulette: Roulette(body, dt); break;
            case Table.Blackjack: Blackjack(body, dt); break;
            case Table.Holdem: Holdem(body, dt); break;
        }
    }

    /// <summary>Back to the lobby. Chips still on the roulette table come back to you.</summary>
    void Leave()
    {
        if (at == Table.Roulette && !spinning) { long on = bets.Values.Sum(); if (on > 0) S.P.Coins += on; bets.Clear(); }
        if (at == Table.Blackjack && bjState is BJ.Player) { Won(0, bjBet, ""); bjState = BJ.Bet; }        // walking away from a hand loses it
        if (at == Table.Holdem && heState == HE.Decide) { Won(0, heAnte, ""); heState = HE.Bet; }
        at = Table.Lobby; say = null;
    }

    void Lobby(Rectangle b)
    {
        var games = new (Table t, string name, string how, string odds)[]
        {
            (Table.Roulette, "Roulette", "Put chips on numbers or colours, then spin.", "Red, black, odd, even, high, low: 1 to 1. A dozen: 2 to 1. One number: 35 to 1."),
            (Table.Blackjack, "Blackjack", "Get closer to 21 than the dealer without going over.", "Win: 1 to 1. Blackjack: 3 to 2. The dealer stands on 17."),
            (Table.Holdem, "Casino Hold'em", "Poker against the dealer. Two cards each, five on the table.", "Dealer needs a pair of 4s. Ante pays up to 100 to 1."),
        };
        for (int i = 0; i < games.Length; i++)
        {
            var g = games[i]; var c = new Rectangle(b.X + i * 146, b.Y, 140, 150);
            Ui.Panel(c, Style.Inset, false);
            var pic = new Rectangle(c.X + 6, c.Y + 6, c.Width - 12, 46);
            Ui.Soft(pic, Felt);
            if (g.t == Table.Roulette) { DrawWheel(pic.CX(), pic.CY(), 20, T * 0.8f, -1, 0); }
            else if (g.t == Table.Blackjack) { Card(pic.CX() - 24, pic.Y + 8, 0); Card(pic.CX() + 2, pic.Y + 8, 12); }
            else { for (int k = 0; k < 3; k++) Card(pic.X + 14 + k * 24, pic.Y + 8, new[] { 9, 22, 48 }[k]); Card(pic.X + 90, pic.Y + 8, 0, false); }
            Text.Draw(g.name, c.CX(), c.Y + 56, Pal.Ink, 1, Align.Center);
            Text.DrawWrapped(g.how, c.X + 6, c.Y + 70, (int)c.Width - 12, Pal.InkLight, 10, 3);
            Text.DrawWrapped(g.odds, c.X + 6, c.Y + 102, (int)c.Width - 12, Pal.Hex("4a7a5a"), 10, 3);
            if (Ui.Button(new Rectangle(c.X + 20, c.Bottom() - 19, c.Width - 40, 14), "Sit down", true, false, Pal.Accent) || Input.Pressed(KeyboardKey.One + i))
            { at = g.t; say = null; Snd.Play("open"); if (at == Table.Blackjack) bjState = BJ.Bet; if (at == Table.Holdem) heState = HE.Bet; return; }
        }
        Text.Draw($"Bets from {MinBet} to {Util.Coins(MaxBet)} coins.", b.X + 4, b.Y + 158, Pal.InkLight);
        long net = (long)S.P.Stat("casino_net");
        Text.Draw(net >= 0 ? $"You're up {Util.Coins(net)} coins here." : $"You're down {Util.Coins(-net)} coins here.", b.X + 4, b.Y + 170, net >= 0 ? Pal.Hex("3a7a4a") : Pal.Hex("b4503a"));
        Text.DrawWrapped("Vera: \"The house always has a small edge, sweetheart. Play for fun, and stop while you're smiling.\"", b.X + 4, b.Y + 186, (int)b.Width - 8, Pal.InkLight);
    }

    void DealerLine(Rectangle b)
    {
        if (say == null) return;
        float k = Math.Clamp(sayT * 6, 0, 1);
        Text.DrawOutlined(say, b.CX(), b.Y + 2 - (1 - k) * 4, Pal.White, Pal.Outline, 1, Align.Center);
    }

    // ------------------------------------------------------------------ roulette
    static readonly int[] WheelOrder = { 0, 32, 15, 19, 4, 21, 2, 25, 17, 34, 6, 27, 13, 36, 11, 30, 8, 23, 10, 5, 24, 16, 33, 1, 20, 14, 31, 9, 22, 18, 29, 7, 28, 12, 35, 3, 26 };
    static readonly HashSet<int> Reds = new() { 1, 3, 5, 7, 9, 12, 14, 16, 18, 19, 21, 23, 25, 27, 30, 32, 34, 36 };
    static Color NumColor(int n) => n == 0 ? Pal.Hex("2a8a4a") : Reds.Contains(n) ? Pal.Hex("c83a3a") : Pal.Hex("2a2a36");

    readonly Dictionary<string, long> bets = new();
    readonly Dictionary<string, long> lastBets = new();
    bool spinning; float spinT, wheelA, ballA; int result = -1;
    const float SpinLen = 3.4f;

    /// <summary>Does a bet win on this number, and what does it pay (to 1)?</summary>
    public static int Pays(string bet, int n)
    {
        if (bet.StartsWith('n')) return int.Parse(bet[1..]) == n ? 35 : -1;
        if (n == 0) return -1;
        return bet switch
        {
            "red" => Reds.Contains(n) ? 1 : -1, "black" => !Reds.Contains(n) ? 1 : -1,
            "odd" => n % 2 == 1 ? 1 : -1, "even" => n % 2 == 0 ? 1 : -1,
            "low" => n <= 18 ? 1 : -1, "high" => n >= 19 ? 1 : -1,
            "d1" => n <= 12 ? 2 : -1, "d2" => n is >= 13 and <= 24 ? 2 : -1, "d3" => n >= 25 ? 2 : -1,
            _ => -1,
        };
    }

    static void DrawWheel(float cx, float cy, float rad, float turn, int lit, float ball, bool showBall = false)
    {
        Raylib.DrawCircle((int)cx, (int)cy, rad + 3, Pal.Outline);
        Raylib.DrawCircle((int)cx, (int)cy, rad + 2, Pal.Hex("8a5a30"));
        float step = 360f / 37;
        for (int i = 0; i < 37; i++)
        {
            int n = WheelOrder[i]; float a0 = turn * 57.3f + i * step;
            var col = NumColor(n); if (n == lit) col = Pal.Mix(col, Pal.White, 0.45f);
            Raylib.DrawCircleSector(new Vector2(cx, cy), rad, a0, a0 + step, 3, col);
        }
        Raylib.DrawCircle((int)cx, (int)cy, rad * 0.62f, Pal.Hex("6a4224"));
        Raylib.DrawCircle((int)cx, (int)cy, rad * 0.5f, Pal.Hex("a87040"));
        for (int k = 0; k < 4; k++) { float a = turn + k * MathF.PI / 2; Raylib.DrawLine((int)cx, (int)cy, (int)(cx + MathF.Cos(a) * rad * 0.48f), (int)(cy + MathF.Sin(a) * rad * 0.48f), Gold); }
        Raylib.DrawCircle((int)cx, (int)cy, 2.5f, Gold);
        if (showBall) { Raylib.DrawCircle((int)(cx + MathF.Cos(ball) * rad * 0.8f), (int)(cy + MathF.Sin(ball) * rad * 0.8f), 2.5f, Pal.Outline); Raylib.DrawCircle((int)(cx + MathF.Cos(ball) * rad * 0.8f), (int)(cy + MathF.Sin(ball) * rad * 0.8f), 1.8f, Pal.White); }
    }

    void Roulette(Rectangle b, float dt)
    {
        Ui.Soft(b, Felt);
        // the wheel
        float wx = b.X + 52, wy = b.Y + 62;
        if (spinning)
        {
            spinT += dt;
            float k = Math.Clamp(spinT / SpinLen, 0, 1), ease = 1 - (1 - k) * (1 - k) * (1 - k);
            wheelA = startWheel + ease * 9f;
            // the ball runs the other way, then drops into the winning pocket
            int idx = Array.IndexOf(WheelOrder, result);
            float pocket = wheelA + (idx + 0.5f) * MathF.PI * 2 / 37;
            ballA = startBall - ease * 22f; float landed = pocket;
            float blend = Math.Clamp((k - 0.7f) / 0.3f, 0, 1);
            ballA = ballA + (landed - ballA) * blend;
            if ((int)(spinT * 14) != (int)((spinT - dt) * 14) && k < 0.9f) Snd.Play("tick", 0.6f + k, 0.25f);
            if (k >= 1) Settle();
        }
        DrawWheel(wx, wy, 42, wheelA, spinning ? -1 : result, ballA, spinning || result >= 0);
        if (!spinning && result >= 0)
        {
            Raylib.DrawCircle((int)wx, (int)wy + 58, 11, Pal.Outline); Raylib.DrawCircle((int)wx, (int)wy + 58, 10, NumColor(result));
            Text.Draw(result.ToString(), wx, wy + 54, Pal.White, 1, Align.Center);
        }

        // the layout: 0, then three rows of twelve, then the outside bets
        float gx = b.X + 130, gy = b.Y + 12; const int cw = 24, ch = 18;
        bool canBet = !spinning;
        void Spot(Rectangle c, string key, string label, Color col, Color? text = null)
        {
            bool hover = canBet && Input.Hover(c);
            Raylib.DrawRectangleRec(c, hover ? Pal.Mix(col, Pal.White, 0.25f) : col);
            Raylib.DrawRectangleLinesEx(c, 1, FeltLine);
            if (label != null) Text.Draw(label, c.CX(), c.CY() - 4, text ?? Pal.White, 1, Align.Center);
            bool hit = !spinning && result >= 0 && Pays(key, result) > 0;
            if (hit) Raylib.DrawRectangleLinesEx(c.Inflate(1), 2, Gold);
            if (bets.TryGetValue(key, out var on) && on > 0) Marker(c.Right() - 5, c.Y + 5, on);
            if (hover)
            {
                Ui.Tooltip(bets.TryGetValue(key, out var v) && v > 0 ? $"{Util.Coins(v)} on {Name(key)}. Right-click takes it back." : $"Bet on {Name(key)}");
                if (Input.Click) { Place(key, Chips[chip]); Input.ClickConsumed = true; }
                if (Raylib.IsMouseButtonPressed(MouseButton.Right) && bets.TryGetValue(key, out var back)) { S.P.Coins += back; bets.Remove(key); Snd.PlayVar("tick", 0.1f, 0.4f); }
            }
        }
        Spot(new Rectangle(gx - cw, gy, cw, ch * 3), "n0", "0", NumColor(0));
        for (int col = 0; col < 12; col++)
            for (int row = 0; row < 3; row++)
            {
                int n = col * 3 + (3 - row);
                Spot(new Rectangle(gx + col * cw, gy + row * ch, cw, ch), "n" + n, n.ToString(), NumColor(n));
            }
        for (int d = 0; d < 3; d++) Spot(new Rectangle(gx + d * cw * 4, gy + ch * 3, cw * 4, ch), "d" + (d + 1), d switch { 0 => "1st 12", 1 => "2nd 12", _ => "3rd 12" }, FeltDark);
        var outs = new (string key, string label, Color col)[] { ("low", "1-18", FeltDark), ("even", "Even", FeltDark), ("red", null, NumColor(1)), ("black", null, NumColor(2)), ("odd", "Odd", FeltDark), ("high", "19-36", FeltDark) };
        for (int i = 0; i < outs.Length; i++)
        {
            var c = new Rectangle(gx + i * cw * 2, gy + ch * 4, cw * 2, ch);
            Spot(c, outs[i].key, outs[i].label, outs[i].col);
            if (outs[i].label == null) { Raylib.DrawPoly(new Vector2(c.CX(), c.CY()), 4, 5, 0, Pal.Outline); Raylib.DrawPoly(new Vector2(c.CX(), c.CY()), 4, 4, 0, outs[i].col == NumColor(1) ? Pal.Hex("ff6a5a") : Pal.Hex("5a5a6a")); }
        }

        DealerLine(new Rectangle(b.X, b.Bottom() - 70, b.Width, 12));
        // what's on the table, and the buttons
        long total = bets.Values.Sum();
        float by = b.Bottom() - 22;
        ChipRack(b.X + 24, by - 26);
        Text.Draw($"On the table: {Util.Coins(total)}", b.X + 136, by - 30, Pal.White);
        if (Ui.Button(new Rectangle(b.X + 136, by - 16, 56, 14), "Clear", canBet && total > 0)) { S.P.Coins += total; bets.Clear(); Snd.PlayVar("tick", 0.1f, 0.4f); }
        bool again = lastBets.Count > 0 && total == 0;
        if (Ui.Button(new Rectangle(b.X + 196, by - 16, 70, 14), "Same again", canBet && again && S.P.Coins >= lastBets.Values.Sum())) foreach (var (k, v) in lastBets) Place(k, v);
        if (Ui.Button(new Rectangle(b.Right() - 110, by - 16, 100, 20), spinning ? "..." : "Spin!", canBet && total > 0, false, Pal.Accent) || canBet && total > 0 && Input.Pressed(KeyboardKey.Space)) Spin();
        if (Ui.Button(new Rectangle(b.Right() - 110, by + 7, 100, 13), "Other tables", !spinning)) Leave();
    }

    static string Name(string key) => key switch
    {
        "red" => "red", "black" => "black", "odd" => "odd", "even" => "even", "low" => "1 to 18", "high" => "19 to 36",
        "d1" => "1 to 12", "d2" => "13 to 24", "d3" => "25 to 36", _ => "number " + key[1..],
    };

    void Place(string key, long n)
    {
        long total = bets.Values.Sum();
        n = Math.Min(n, MaxBet - total);
        if (n <= 0) { Snd.Play("error"); Say($"The table limit is {Util.Coins(MaxBet)}."); return; }
        if (result >= 0) result = -1;
        if (!Take(n)) return;
        bets[key] = (bets.TryGetValue(key, out var v) ? v : 0) + n;
    }

    float startWheel, startBall;
    void Spin()
    {
        if (bets.Values.Sum() < MinBet) { Snd.Play("error"); Say($"At least {MinBet} coins, please."); return; }
        spinning = true; spinT = 0; result = WheelOrder[Rng.Next(37)];
        startWheel = wheelA; startBall = ballA + 3;
        lastBets.Clear(); foreach (var (k, v) in bets) lastBets[k] = v;
        Snd.Play("whoosh"); Say("No more bets!");
        S.P.AddStat("casino_spins");
    }

    void Settle()
    {
        spinning = false;
        long staked = bets.Values.Sum(), back = 0;
        foreach (var (k, v) in bets) if (Pays(k, result) is int p and > 0) back += v * (p + 1);
        bets.Clear();
        string col = result == 0 ? "green" : Reds.Contains(result) ? "red" : "black";
        Won(back, staked, back > staked ? $"{result} {col}! You win {Util.Coins(back - staked)}!" : back == staked ? $"{result} {col}. You break even." : $"{result} {col}.");
    }

    // ------------------------------------------------------------------ blackjack
    enum BJ { Bet, Player, Dealer, Done }
    BJ bjState = BJ.Bet;
    long bjBet = 50; bool bjDoubled;
    readonly List<int> shoe = new(), you = new(), dealer = new();
    float bjT;

    int Draw1()
    {
        if (shoe.Count < 60) { shoe.Clear(); for (int d = 0; d < 6; d++) for (int c = 0; c < 52; c++) shoe.Add(c); for (int i = shoe.Count - 1; i > 0; i--) { int j = Rng.Next(i + 1); (shoe[i], shoe[j]) = (shoe[j], shoe[i]); } }
        int top = shoe[^1]; shoe.RemoveAt(shoe.Count - 1); return top;
    }

    /// <summary>The best total of a hand, and whether an ace is still counting as 11.</summary>
    public static (int total, bool soft) Score(IList<int> hand)
    {
        int t = 0, aces = 0;
        foreach (int c in hand) { int r = c % 13; if (r == 0) { aces++; t += 11; } else t += Math.Min(10, r + 1); }
        while (t > 21 && aces > 0) { t -= 10; aces--; }
        return (t, aces > 0);
    }

    static bool Natural(IList<int> h) => h.Count == 2 && Score(h).total == 21;

    void BetPicker(Rectangle b, ref long bet, string go, Action deal)
    {
        float y = b.Bottom() - 24;
        ChipRack(b.X + 24, y - 2);
        Text.Draw("Bet", b.X + 140, y - 12, Pal.White);
        Text.Draw(Util.Coins(bet), b.X + 140, y - 1, Gold, 2);
        if (Ui.Button(new Rectangle(b.X + 214, y - 12, 16, 12), "+")) bet = Math.Min(MaxBet, bet + Chips[chip]);
        if (Ui.Button(new Rectangle(b.X + 214, y + 2, 16, 12), "-")) bet = Math.Max(MinBet, bet - Chips[chip]);
        bet = Math.Clamp(bet, MinBet, MaxBet);
        if (Ui.Button(new Rectangle(b.Right() - 110, y - 12, 100, 20), go, S.P.Coins >= bet, false, Pal.Accent) || S.P.Coins >= bet && Input.Pressed(KeyboardKey.Space)) deal();
        if (Ui.Button(new Rectangle(b.Right() - 110, y + 11, 100, 13), "Other tables")) Leave();
    }

    void Blackjack(Rectangle b, float dt)
    {
        Ui.Soft(b, Felt);
        Raylib.DrawRectangleLinesEx(new Rectangle(b.X + 90, b.Y + 4, b.Width - 180, 98), 1, Pal.A(FeltLine, 90));
        Text.Draw("DEALER STANDS ON 17  -  BLACKJACK PAYS 3 TO 2", b.CX(), b.Y + 104, Pal.A(FeltLine, 180), 1, Align.Center);
        bjT += dt;
        // the dealer's hand along the top, yours along the bottom
        bool hide = bjState == BJ.Player;
        for (int i = 0; i < dealer.Count; i++) Card(b.CX() - dealer.Count * 13 + i * 26, b.Y + 18, dealer[i], !(hide && i == 1));
        if (dealer.Count > 0) Text.Draw(hide ? $"Dealer: {Score(new[] { dealer[0] }).total}" : $"Dealer: {Score(dealer).total}", b.CX(), b.Y + 52, Pal.White, 1, Align.Center);
        for (int i = 0; i < you.Count; i++) Card(b.CX() - you.Count * 13 + i * 26, b.Y + 66, you[i]);
        if (you.Count > 0) { var (t, soft) = Score(you); Text.Draw(soft && t < 21 ? $"You: {t - 10} or {t}" : $"You: {t}", b.CX(), b.Y + 115, Pal.White, 1, Align.Center); }
        DealerLine(new Rectangle(b.X, b.Y + 128, b.Width, 12));

        switch (bjState)
        {
            case BJ.Bet or BJ.Done:
                BetPicker(b, ref bjBet, bjState == BJ.Done ? "Deal again" : "Deal", Deal);
                break;
            case BJ.Player:
            {
                float y = b.Bottom() - 26;
                Text.Draw($"Bet {Util.Coins(bjBet * (bjDoubled ? 2 : 1))}", b.X + 12, y, Gold);
                if (Ui.Button(new Rectangle(b.CX() - 120, y - 4, 74, 18), "Hit  (H)", true, false, Pal.Accent) || Input.Pressed(KeyboardKey.H)) Hit();
                else if (Ui.Button(new Rectangle(b.CX() - 38, y - 4, 74, 18), "Stand  (S)") || Input.Pressed(KeyboardKey.S)) Stand();
                else if (Ui.Button(new Rectangle(b.CX() + 44, y - 4, 84, 18), "Double  (D)", you.Count == 2 && S.P.Coins >= bjBet, false, null, "Double your bet, take exactly one more card") || you.Count == 2 && S.P.Coins >= bjBet && Input.Pressed(KeyboardKey.D)) Double();
                break;
            }
            case BJ.Dealer:
                if (bjT > 0.55f)
                {
                    bjT = 0;
                    if (Score(dealer).total < 17) { dealer.Add(Draw1()); Snd.PlayVar("tick", 0.1f, 0.4f); }
                    else FinishHand();
                }
                break;
        }
    }

    void Deal()
    {
        if (!Take(bjBet)) return;
        you.Clear(); dealer.Clear(); bjDoubled = false;
        you.Add(Draw1()); dealer.Add(Draw1()); you.Add(Draw1()); dealer.Add(Draw1());
        Snd.PlayVar("tick", 0.1f, 0.5f); say = null;
        S.P.AddStat("casino_hands");
        if (Natural(you) || Natural(dealer)) { bjState = BJ.Dealer; bjT = 0; FinishHand(); return; }
        bjState = BJ.Player;
    }

    void Hit()
    {
        you.Add(Draw1()); Snd.PlayVar("tick", 0.1f, 0.4f);
        int t = Score(you).total;
        if (t > 21) { bjState = BJ.Done; Won(0, bjBet * (bjDoubled ? 2 : 1), $"Bust with {t}!"); }
        else if (t == 21) Stand();
    }

    void Stand() { bjState = BJ.Dealer; bjT = 0; }

    void Double()
    {
        if (!Take(bjBet)) return;
        bjDoubled = true; you.Add(Draw1());
        if (Score(you).total > 21) { bjState = BJ.Done; Won(0, bjBet * 2, $"Bust with {Score(you).total}!"); return; }
        Stand();
    }

    void FinishHand()
    {
        bjState = BJ.Done;
        long stake = bjBet * (bjDoubled ? 2 : 1);
        int yt = Score(you).total, dt = Score(dealer).total;
        bool yn = Natural(you), dn = Natural(dealer);
        if (yn && dn) Won(stake, stake, "Two blackjacks. A push.");
        else if (yn) Won(stake + stake * 3 / 2, stake, $"Blackjack! You win {Util.Coins(stake * 3 / 2)}!");
        else if (dn) Won(0, stake, "Dealer has blackjack.");
        else if (dt > 21) Won(stake * 2, stake, $"Dealer busts! You win {Util.Coins(stake)}!");
        else if (yt > dt) Won(stake * 2, stake, $"{yt} beats {dt}. You win {Util.Coins(stake)}!");
        else if (yt == dt) Won(stake, stake, $"{yt} each. A push.");
        else Won(0, stake, $"Dealer's {dt} beats your {yt}.");
    }

    // ------------------------------------------------------------------ casino hold'em
    enum HE { Bet, Decide, Reveal }
    HE heState = HE.Bet;
    long heAnte = 50; bool heCalled; float heT;
    readonly List<int> heYou = new(), heDealer = new(), board = new();

    /// <summary>What the ante pays (to 1) when you win, by your hand.</summary>
    public static int AnteBonus(int cat, bool royal) => royal ? 100 : cat switch { 8 => 20, 7 => 10, 6 => 3, 5 => 2, _ => 1 };

    void Holdem(Rectangle b, float dt)
    {
        Ui.Soft(b, Felt);
        heT += dt;
        bool show = heState == HE.Reveal;
        for (int i = 0; i < 2 && i < heDealer.Count; i++) Card(b.CX() - 26 + i * 26, b.Y + 6, heDealer[i], show && heT > 0.5f);
        int shown = heState == HE.Decide ? 3 : heState == HE.Reveal ? (heCalled ? 5 : 3) : 0;
        for (int i = 0; i < 5; i++)
        {
            float x = b.CX() - 67 + i * 27, y = b.Y + 48;
            if (i < shown && i < board.Count) Card(x, y, board[i]); else Raylib.DrawRectangleLinesEx(new Rectangle(x, y, 22, 30), 1, Pal.A(FeltLine, 90));
        }
        for (int i = 0; i < heYou.Count; i++) Card(b.CX() - 26 + i * 26, b.Y + 90, heYou[i]);
        if (heYou.Count > 0 && board.Count >= 3)
        {
            var mine = Best(heYou.Concat(board.Take(shown)).ToList());
            Text.Draw("You: " + HandName(mine), b.X + 10, b.Y + 104, Pal.White);
            if (show && heT > 0.5f) Text.Draw("Dealer: " + HandName(Best(heDealer.Concat(board).ToList())), b.X + 10, b.Y + 18, Pal.White);
        }
        // the ante paytable, for reference
        var pt = new[] { ("Royal flush", 100), ("Straight flush", 20), ("Four of a kind", 10), ("Full house", 3), ("Flush", 2), ("Anything else", 1) };
        for (int i = 0; i < pt.Length; i++) { Text.Draw(pt[i].Item1, b.Right() - 92, b.Y + 6 + i * 10, Pal.A(FeltLine, 200)); Text.Draw($"{pt[i].Item2}:1", b.Right() - 8, b.Y + 6 + i * 10, Gold, 1, Align.Right); }
        DealerLine(new Rectangle(b.X, b.Y + 128, b.Width, 12));

        switch (heState)
        {
            case HE.Bet:
                BetPicker(b, ref heAnte, "Deal  (ante)", HeDeal);
                Text.Draw("Then call for 2x the ante, or fold.", b.X + 10, b.Y + 142, Pal.A(FeltLine, 200));
                break;
            case HE.Decide:
            {
                float y = b.Bottom() - 26;
                Text.Draw($"Ante {Util.Coins(heAnte)}", b.X + 12, y, Gold);
                if (Ui.Button(new Rectangle(b.CX() - 90, y - 4, 96, 18), $"Call  {Util.Coins(heAnte * 2)}", S.P.Coins >= heAnte * 2, false, Pal.Accent) || S.P.Coins >= heAnte * 2 && Input.Pressed(KeyboardKey.C)) { if (Take(heAnte * 2)) { heCalled = true; heState = HE.Reveal; heT = 0; Snd.PlayVar("tick", 0.1f, 0.5f); } }
                else if (Ui.Button(new Rectangle(b.CX() + 12, y - 4, 70, 18), "Fold  (F)") || Input.Pressed(KeyboardKey.F)) { heCalled = false; heState = HE.Reveal; heT = 0; Won(0, heAnte, "You fold."); }
                break;
            }
            case HE.Reveal:
                if (heCalled && heT > 1.2f && say == null) HeSettle();
                if (heT > 1.2f || !heCalled) BetPicker(b, ref heAnte, "Deal again", HeDeal);
                break;
        }
    }

    void HeDeal()
    {
        if (!Take(heAnte)) return;
        heYou.Clear(); heDealer.Clear(); board.Clear(); heCalled = false; say = null;
        // one fresh deck every hand, so no card can turn up twice
        var deck = Enumerable.Range(0, 52).OrderBy(_ => Rng.Next()).ToList();
        heYou.AddRange(deck.Take(2)); heDealer.AddRange(deck.Skip(2).Take(2)); board.AddRange(deck.Skip(4).Take(5));
        heState = HE.Decide; heT = 0; Snd.PlayVar("tick", 0.1f, 0.5f);
        S.P.AddStat("casino_hands");
    }

    void HeSettle()
    {
        var mine = Best(heYou.Concat(board).ToList()); var theirs = Best(heDealer.Concat(board).ToList());
        long staked = heAnte * 3;
        // the dealer only plays with a pair of fours or better
        bool qualifies = theirs.cat > 1 || theirs.cat == 1 && theirs.top >= 4;
        int bonus = AnteBonus(mine.cat, mine.royal);
        if (!qualifies) Won(heAnte * (bonus + 1) + heAnte * 2, staked, $"Dealer doesn't qualify. Your ante pays {bonus} to 1!");
        else if (mine.score > theirs.score) Won(heAnte * (bonus + 1) + heAnte * 4, staked, $"{HandName(mine)} wins! +{Util.Coins(heAnte * bonus + heAnte * 2)}");
        else if (mine.score == theirs.score) Won(staked, staked, "A tie. Everything comes back.");
        else Won(0, staked, $"Dealer's {HandName(theirs).ToLower()} wins.");
    }

    // ------------------------------------------------------------------ poker hands
    public readonly record struct Hand(int cat, long score, int top, bool royal);
    static readonly string[] Cats = { "High card", "A pair", "Two pairs", "Three of a kind", "A straight", "A flush", "A full house", "Four of a kind", "A straight flush" };
    static string HandName(Hand h) => h.royal ? "A royal flush" : Cats[h.cat];

    /// <summary>The best five-card hand among the cards (5 to 7 of them).</summary>
    public static Hand Best(IList<int> cards)
    {
        Hand best = new(-1, -1, 0, false);
        int n = cards.Count;
        Span<int> five = stackalloc int[5];
        for (int a = 0; a < n; a++) for (int b = a + 1; b < n; b++) for (int c = b + 1; c < n; c++) for (int d = c + 1; d < n; d++) for (int e = d + 1; e < n; e++)
        {
            five[0] = cards[a]; five[1] = cards[b]; five[2] = cards[c]; five[3] = cards[d]; five[4] = cards[e];
            var h = Five(five);
            if (h.score > best.score) best = h;
        }
        return best;
    }

    static Hand Five(Span<int> cs)
    {
        Span<int> rank = stackalloc int[5]; Span<int> count = stackalloc int[15];
        bool flush = true;
        for (int i = 0; i < 5; i++) { int r = cs[i] % 13; rank[i] = r == 0 ? 14 : r + 1; count[rank[i]]++; if (cs[i] / 13 % 4 != cs[0] / 13 % 4) flush = false; }
        // ranks ordered by how many there are, then how high
        var order = new List<int>();
        for (int k = 4; k >= 1; k--) for (int r = 14; r >= 2; r--) if (count[r] == k) order.Add(r);
        int distinct = order.Count;
        int high = order.Max(), low = order.Min();
        bool straight = distinct == 5 && high - low == 4;
        if (distinct == 5 && count[14] == 1 && count[2] == 1 && count[3] == 1 && count[4] == 1 && count[5] == 1) { straight = true; order = new() { 5, 4, 3, 2, 1 }; }
        int cat;
        if (straight && flush) cat = 8;
        else if (count[order[0]] == 4) cat = 7;
        else if (count[order[0]] == 3 && distinct == 2) cat = 6;
        else if (flush) cat = 5;
        else if (straight) cat = 4;
        else if (count[order[0]] == 3) cat = 3;
        else if (count[order[0]] == 2 && distinct == 3) cat = 2;
        else if (count[order[0]] == 2) cat = 1;
        else cat = 0;
        long score = cat;
        foreach (int r in order) score = score * 16 + r;
        for (int i = order.Count; i < 5; i++) score *= 16;
        return new Hand(cat, score, order[0], cat == 8 && order[0] == 14);
    }

    // ------------------------------------------------------------------ for the tester
    public void TestSit(string table) { at = table switch { "roulette" => Table.Roulette, "blackjack" => Table.Blackjack, _ => Table.Holdem }; bjState = BJ.Bet; heState = HE.Bet; }
    public void TestBet(string key, long n) => Place(key, n);
    public void TestSpin(int forced) { Spin(); result = forced; }
    public bool Spinning => spinning;
    public void TestFinish() => Settle();
    public IEnumerable<int> HoldemCards() => heYou.Concat(heDealer).Concat(board);
    public void TestDeal() { if (at == Table.Blackjack) Deal(); else HeDeal(); }
    public void TestCall() { if (Take(heAnte * 2)) { heCalled = true; heState = HE.Reveal; heT = 0; } }
    public string Said => say;
}

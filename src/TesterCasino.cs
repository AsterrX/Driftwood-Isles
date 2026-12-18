namespace Driftwood;

/// <summary>The Shell Casino: the odds are right, the money adds up, and every table looks right (DI_QUICK=casino).</summary>
public static partial class Tester
{
    static void Casino(Session S, bool shots = true)
    {
        // ---- the rules, with no screen at all
        static List<int> C(params string[] cs) => cs.Select(c =>
        {
            int rank = "A23456789TJQK".IndexOf(c[0]), suit = "shdc".IndexOf(c[1]);
            return suit * 13 + rank;
        }).ToList();
        Check(CasinoMenu.Score(C("As", "Kh")) == (21, true), "blackjack: ace and king is a soft 21");
        Check(CasinoMenu.Score(C("As", "As", "9d")).total == 21, "blackjack: two aces and a nine is 21");
        Check(CasinoMenu.Score(C("Ts", "9h", "5d")).total == 24, "blackjack: 10, 9, 5 is bust at 24");
        Check(CasinoMenu.Score(C("As", "6h", "Td")) == (17, false), "blackjack: A, 6, 10 is a hard 17");
        string Cat(params string[] cs) { var h = CasinoMenu.Best(C(cs)); return h.royal ? "royal" : h.cat.ToString(); }
        Check(Cat("As", "Ks", "Qs", "Js", "Ts", "2d", "3c") == "royal", "poker: royal flush");
        Check(Cat("9s", "8s", "7s", "6s", "5s", "Ad", "Ac") == "8", "poker: straight flush beats the pair of aces");
        Check(Cat("Ah", "2d", "3c", "4s", "5h", "9d", "Kc") == "4", "poker: the wheel (A to 5) is a straight");
        Check(Cat("Ah", "Ad", "Ac", "Ks", "Kh", "2d", "3c") == "6", "poker: full house");
        Check(Cat("2h", "7h", "9h", "Jh", "Kh", "Ad", "Ac") == "5", "poker: a flush beats a pair");
        Check(Cat("2h", "2d", "9c", "9s", "Kh", "Kd", "4c") == "2", "poker: three pairs count as two pairs");
        Check(CasinoMenu.Best(C("Ah", "Ad", "Kc", "7s", "4h")).score > CasinoMenu.Best(C("Ah", "Ad", "Qc", "Js", "9h")).score, "poker: the kicker breaks a tie");
        Check(CasinoMenu.Best(C("6h", "5d", "4c", "3s", "2h")).score > CasinoMenu.Best(C("Ah", "2d", "3c", "4s", "5h")).score, "poker: a six-high straight beats the wheel");
        Check(CasinoMenu.Pays("n17", 17) == 35 && CasinoMenu.Pays("red", 0) < 0 && CasinoMenu.Pays("d3", 36) == 2 && CasinoMenu.Pays("black", 2) == 1 && CasinoMenu.Pays("red", 2) < 0, "roulette: payouts and the zero");
        // the house edge comes out near 1/37 over every number
        long edge = 0; for (int n = 0; n <= 36; n++) edge += CasinoMenu.Pays("red", n) > 0 ? 1 : -1;
        Check(edge == -1, $"roulette: red over the whole wheel loses one unit in 37 ({edge})");

        // ---- money really moves, and looks right
        S.P.Coins = 20000; long start = S.P.Coins;
        var m = new CasinoMenu(S); S.Menu = m; Frames(10);
        if (shots) Shot("casino_lobby");
        m.TestSit("roulette"); Frames(3);
        m.TestBet("red", 100); m.TestBet("n17", 50); m.TestBet("d2", 100);
        Check(S.P.Coins == start - 250, "roulette: chips leave your purse as you place them");
        if (shots) Shot("casino_roulette_bets");
        m.TestSpin(17); Frames(40); if (shots) Shot("casino_roulette_spin");
        for (int i = 0; i < 400 && m.Spinning; i++) Frames(1);
        // 17 is black: red loses, 17 pays 35 to 1, the middle dozen pays 2 to 1
        Check(S.P.Coins == start - 250 + 50 * 36 + 100 * 3, $"roulette: a 17 pays the number and the dozen ({S.P.Coins - start:+0;-0})");
        Frames(5); if (shots) Shot("casino_roulette_won");

        m.TestSit("blackjack"); Frames(3);
        long before = S.P.Coins; m.TestDeal(); Frames(5);
        Check(S.P.Coins < before || m.Said != null, "blackjack: a hand costs the bet");
        if (shots) Shot("casino_blackjack");
        for (int i = 0; i < 200; i++) Frames(1);
        if (shots) Shot("casino_blackjack_2");

        m.TestSit("holdem"); Frames(3);
        m.TestDeal(); Frames(5); if (shots) Shot("casino_holdem");
        Check(m.HoldemCards().Distinct().Count() == 9, "hold'em: nine different cards on the table");
        before = S.P.Coins; m.TestCall(); Check(S.P.Coins == before - 100, "hold'em: calling costs twice the ante");
        Frames(120); if (shots) Shot("casino_holdem_end");
        Check(m.Said != null, "hold'em: the dealer settles the hand");

        // over many fair hands, nobody walks off with a fortune (a broken payout would)
        S.Menu = null; S.P.Coins = 1_000_000; var sim = new CasinoMenu(S);
        sim.TestSit("roulette");
        for (int i = 0; i < 3000; i++) { sim.TestBet("red", 10); sim.TestSpin(new Random(i).Next(37)); while (sim.Spinning) sim.TestFinish(); }
        long lost = 1_000_000 - S.P.Coins;
        Check(lost is > -2500 and < 3500, $"roulette: 3000 red bets of 10 lose about 810 ({lost})");
        S.P.Coins = 40;
    }
}

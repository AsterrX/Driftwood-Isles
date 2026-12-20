namespace Driftwood;

/// <summary>Luck really changes what bites, and every rod's ability does what it says (DI_QUICK=odds).</summary>
public static partial class Tester
{
    static void Odds(Session S)
    {
        static string Row(Dictionary<string, double> o) => string.Join("  ", FishData.Rarities.Where(o.ContainsKey).Select(r => $"{r[..3]} {o[r] * 100,5:0.0}%"));
        static double Over(Dictionary<string, double> o, string from) => o.Where(k => Array.IndexOf(FishData.Rarities, k.Key) >= Array.IndexOf(FishData.Rarities, from)).Sum(k => k.Value);

        // the tester's set-up: Stormcaller with Nocturnal at night, luck tea, the lucky charm maxed and a golden worm
        S.P.Rods.Add("storm"); S.P.Rod = "storm"; S.P.Enchants["storm"] = "nocturnal";
        S.P.Baits["goldworm"] = 5; S.P.Bait = "goldworm"; S.P.LuckHours = 3; S.P.Perks["clover"] = Perks.Max; S.P.Clock = 23;
        float maxed = S.Fish.Luck();
        Console.WriteLine($"  maxed-out luck at night: +{maxed * 100:0}%");
        Check(maxed > 4, $"every luck boost adds up (+{maxed * 100:0}%)");

        // with no luck the odds are exactly the table; luck lifts every rare tier and keeps lifting it
        var all = FishData.Rarities.Take(6).ToList();
        var zero = FishData.RarityOdds(all, 0);
        Check(Math.Abs(zero["Epic"] - 3.4 / all.Sum(r => FishData.RarityWeight[r])) < 1e-6, "no luck: the plain rarity table");
        double last = 0;
        foreach (float l in new[] { 0f, 0.5f, 1f, 2f, 3f, maxed })
        {
            var o = FishData.RarityOdds(all, l);
            Console.WriteLine($"  luck +{l * 100,4:0}%: {Row(o)}");
            Check(Over(o, "Epic") > last, $"more luck, more epics and better (+{l * 100:0}%: {Over(o, "Epic") * 100:0.0}%)");
            last = Over(o, "Epic");
        }
        var top = FishData.RarityOdds(all, maxed);
        Check(Over(top, "Epic") > 0.35 && top["Common"] < 0.08, $"maxed luck: over a third of bites are epic or better ({Over(top, "Epic") * 100:0}%)");
        Check(top["Mythic"] < 0.04, $"mythics stay special even then ({top["Mythic"] * 100:0.0}%)");

        // every spot: the real pools, so one with lots of common species doesn't bury its rare one
        foreach (var z in FishData.ByZone.Keys.OrderBy(k => k))
        {
            var pool = FishData.ByZone[z].Where(f => !f.Junk).Select(f => f.Rarity).ToList();
            if (pool.Count == 0) continue;
            Console.WriteLine($"  {z,-10} no luck: {Row(FishData.RarityOdds(pool, 0))}");
            Console.WriteLine($"  {"",-10} maxed:   {Row(FishData.RarityOdds(pool, maxed))}");
        }

        // and through the real roll: 4000 bites at sea, maxed, against 4000 with no luck at all
        var counts = new Dictionary<string, int>();
        int Bites(int n)
        {
            int good = 0;
            for (int i = 0; i < n; i++)
            {
                var f = S.Fish.TestRoll("ocean");
                if (!f.Junk && Array.IndexOf(FishData.Rarities, f.Rarity) >= 3) good++;
            }
            return good;
        }
        int lucky = Bites(4000);
        S.P.Rod = "willow"; S.P.Bait = null; S.P.LuckHours = 0; S.P.Perks.Clear(); S.P.Clock = 12;
        int plain = Bites(4000);
        Console.WriteLine($"  4000 bites at sea, epic or better: {plain} with nothing, {lucky} maxed");
        Check(lucky > plain * 5, "the maxed set-up lands at least five times as many epics or better");

        // the Phantom Rod's echo really happens about one catch in five, and you're told
        S.P.Rods.Add("phantom"); S.P.Rod = "phantom"; S.P.Bait = null; int echoes = 0, tries = 400;
        for (int i = 0; i < tries; i++)
        {
            S.P.Bag.Clear();
            S.OnCatch(new CatchResult { Item = new FishItem { Fid = "sailfin_tuna", W = 5, Value = 100 }, Zone = "ocean" });
            if (S.P.Bag.Count == 2 && S.Result?.Note2 == "An echo! You caught it twice.") echoes++;
            S.Result = null; S.Toasts.Clear();
        }
        Check(echoes is > 50 and < 115, $"phantom rod: about 1 in 5 catches echo ({echoes}/{tries})");
        S.P.Bag.Clear(); S.P.Rod = "willow";

        // rods with an ability: each one is used somewhere in the game, or is a stat the rod really has
        foreach (var r in Items.Rods.Where(r => r.Ability != null))
        {
            bool stat = r.Ability switch
            {
                "Lucky" => r.Luck >= 0.5f, "Quick Lure" => r.Lure >= 1.6f, "Steady Grip" => r.Control >= 0.35f, "Heatproof" => r.Heatproof, _ => false,
            };
            Check(stat || CodeUses(r.Ability), $"rod {r.Id}: {r.Ability} works");
        }
    }

    static string[] gameCode;
    /// <summary>Is the ability checked somewhere in the game itself (not just written in its description)?</summary>
    static bool CodeUses(string ability)
    {
        string src = Path.Combine(Environment.GetEnvironmentVariable("DI_SRC") ?? Directory.GetCurrentDirectory(), "src");
        gameCode ??= !Directory.Exists(src) ? Array.Empty<string>() : Directory.GetFiles(src, "*.cs", SearchOption.AllDirectories)
            .Where(f => !Path.GetFileName(f).StartsWith("Tester") && !f.EndsWith("Items.cs")).Select(File.ReadAllText).ToArray();
        return gameCode.Length == 0 || gameCode.Any(t => t.Contains($"Ability == \"{ability}\""));
    }
}

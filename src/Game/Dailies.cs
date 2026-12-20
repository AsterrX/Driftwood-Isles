using Raylib_cs;

namespace Driftwood;

/// <summary>One of the day's three little challenges: a stat to push up by some amount.</summary>
public sealed class Daily
{
    public string Stat, Text, Icon;
    public Func<Session, bool> Open = _ => true;     // can you do it yet?
    public Func<int, int> Need = _ => 1;             // how many, at your level
}

/// <summary>
/// The daily board: three challenges a (real) day, the same for everyone on that day, paid out the moment they're done.
/// Each one watches a stat: what it was when the day began, and how far it's climbed since.
/// </summary>
public sealed partial class Session
{
    public static readonly Daily[] Dailies =
    {
        new() { Stat = "caught", Text = "Catch {0} fish", Icon = "fish", Need = lv => 15 + Math.Min(25, lv) },
        new() { Stat = "rares", Text = "Catch {0} Rare or better", Icon = "sparkle", Need = lv => 2 + Math.Min(4, lv / 6) },
        new() { Stat = "perfects", Text = "Make {0} perfect casts", Icon = "star", Need = lv => 5 + Math.Min(5, lv / 4) },
        new() { Stat = "earned", Text = "Earn {0} coins", Icon = "coin", Need = lv => Round2(2000 * Math.Pow(1.17, Math.Min(30, lv - 1))) },   // about ten minutes' fishing
        new() { Stat = "race_medals", Text = "Win a race medal", Icon = "trophy", Open = s => s.P.Level >= 4 },
        new() { Stat = "goals", Text = "Kick the ball into a goal", Icon = "ball" },
        new() { Stat = "bonks", Text = "Bonk {0} villagers", Icon = "hand", Need = _ => 3 },
        new() { Stat = "pets", Text = "Pet {0} animals", Icon = "heart", Need = _ => 3 },
        new() { Stat = "sled_rides", Text = "Sled down Frostpine", Icon = "snow", Open = s => s.P.Visited.Contains("frost") },
        new() { Stat = "crates", Text = "Open {0} bait crates", Icon = "chest", Need = _ => 2, Open = s => s.P.Level >= 3 },
    };

    /// <summary>Today, as a number like 20261220. Testers can move it.</summary>
    public static Func<long> Today = () => long.Parse(DateTime.Today.ToString("yyyyMMdd"));

    /// <summary>What each one pays: a couple of minutes' fishing at your level.</summary>
    public static int DailyCoins(int level) => Round2(300 * Math.Pow(1.17, Math.Min(30, level - 1)));

    /// <summary>To two figures, so the numbers look friendly: 2,700 not 2,738.</summary>
    static int Round2(double v) { double step = Math.Pow(10, Math.Max(0, Math.Floor(Math.Log10(v)) - 1)); return (int)(Math.Round(v / step) * step); }

    /// <summary>Today's three, as (challenge, have, need, done). Deals a new hand when the date changes.</summary>
    public List<(Daily d, long have, long need, bool done)> Today3()
    {
        if (P.Stat("daily_date") != Today()) DealDailies();
        var list = new List<(Daily, long, long, bool)>();
        for (int i = 0; i < 3; i++)
        {
            int k = (int)P.Stat($"daily_{i}");
            if (k < 0 || k >= Dailies.Length) continue;
            var d = Dailies[k]; long need = P.Stat($"daily_need_{i}");
            list.Add((d, Math.Min(need, P.Stat(d.Stat) - P.Stat($"daily_base_{i}")), need, P.Stat($"daily_done_{i}") == 1));
        }
        return list;
    }

    void DealDailies()
    {
        long day = Today();
        var r = new Random((int)(day % int.MaxValue));
        var pool = Enumerable.Range(0, Dailies.Length).Where(i => Dailies[i].Open(this)).OrderBy(_ => r.Next()).ToList();
        // always one about fishing, so there's something to do wherever you are
        int fishy = pool.First(i => Dailies[i].Stat is "caught" or "rares" or "perfects" or "earned");
        pool.Remove(fishy); pool.Insert(0, fishy);
        P.Stats["daily_date"] = day;
        for (int i = 0; i < 3; i++)
        {
            var d = Dailies[pool[i]];
            P.Stats[$"daily_{i}"] = pool[i]; P.Stats[$"daily_base_{i}"] = P.Stat(d.Stat);
            P.Stats[$"daily_need_{i}"] = d.Need(P.Level); P.Stats[$"daily_done_{i}"] = 0;
        }
        P.Stats["daily_lv"] = P.Level;
    }

    float dailyCheck;
    /// <summary>Pays out anything that's just been finished.</summary>
    void UpdateDailies(float dt)
    {
        if ((dailyCheck += dt) < 0.5f || !P.Flag("intro")) return;
        dailyCheck = 0;
        var today = Today3();
        for (int i = 0; i < today.Count; i++)
        {
            var (d, have, need, done) = today[i];
            if (done || have < need) continue;
            P.Stats[$"daily_done_{i}"] = 1;
            int coins = DailyCoins((int)P.Stat("daily_lv"));
            P.Coins += coins; FloatAt($"+{coins}c", Pl.X, Pl.Y - 30, Pal.Gold); AddXp(20 + (int)P.Stat("daily_lv") * 8);
            Toast($"Daily done: {string.Format(d.Text, need)}  +{coins}c", Pal.Gold, d.Icon);
            Snd.Play("tada", 1.1f, 0.6f);
            if (Enumerable.Range(0, 3).All(j => P.Stat($"daily_done_{j}") == 1))
            {
                Toast("All three dailies! " + GiveReward("bait:golden:3"), Pal.Gold, "sparkle");
                Burst(Pl.X, Pl.Y - 20, Pal.Gold, 24, 80);
            }
        }
    }
}

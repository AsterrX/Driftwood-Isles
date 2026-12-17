using System.Numerics;
using Raylib_cs;

namespace Driftwood;

/// <summary>Every level pays out: coins, gear, clothes and a new title now and then.</summary>
public static class Ranks
{
    public static readonly (int level, string title)[] Titles =
    {
        (1, "Beachcomber"), (5, "Deckhand"), (10, "Angler"), (15, "Skipper"), (20, "Stargazer"), (25, "Captain"), (30, "Tidewalker"), (35, "Storm Rider"), (40, "Sea Sage"), (50, "Myth"),
    };

    static readonly Dictionary<int, string[]> gifts = new()
    {
        [2] = new[] { "bait:worm:10" }, [3] = new[] { "bait:shrimp:5" }, [4] = new[] { "item:firework:3" }, [5] = new[] { "outfit:vest" }, [6] = new[] { "item:treasure_map:1" },
        [7] = new[] { "bait:glow:5" }, [8] = new[] { "item:luck_tea:2" }, [9] = new[] { "bait:golden:2" }, [10] = new[] { "bag:1" }, [11] = new[] { "item:treasure_map:1" }, [12] = new[] { "outfit:coat" },
        [13] = new[] { "item:gold_brew:1" }, [14] = new[] { "item:relic:1" }, [15] = new[] { "item:treasure_map:2" }, [16] = new[] { "hat:shark" }, [17] = new[] { "item:giant_brew:2" }, [18] = new[] { "bait:golden:5" },
        [19] = new[] { "item:star_charm:1" }, [20] = new[] { "outfit:robe", "item:relic:1" }, [22] = new[] { "item:treasure_map:2" }, [24] = new[] { "hat:diver" }, [25] = new[] { "boat:dragonboat" }, [26] = new[] { "item:relic:2" },
        [28] = new[] { "bait:pearl:5" }, [30] = new[] { "outfit:starry" }, [32] = new[] { "item:treasure_map:3" }, [35] = new[] { "item:relic:3" }, [38] = new[] { "bait:pearl:10" }, [40] = new[] { "item:star_charm:5" }, [45] = new[] { "item:relic:5" }, [50] = new[] { "item:relic:10" },
    };

    public static string Title(int level) => Titles.Last(t => level >= t.level).title;
    public static bool NewTitle(int level) => Titles.Any(t => t.level == level && level > 1);
    public static int Coins(int level) => (int)(MathF.Round(14 * MathF.Pow(level, 1.5f) / 10) * 10);
    public static string[] Gifts(int level) => gifts.TryGetValue(level, out var g) ? g : Array.Empty<string>();

    public static readonly int[] StarAt = { 10, 30, 75, 150, 300 };
    static readonly int[] starCoins = { 60, 200, 600, 1800, 6000 };
    public static int Stars(long catches) => StarAt.Count(n => catches >= n);
    public static int StarCoins(int star) => starCoins[star - 1];
}

public sealed partial class Session
{
    /// <summary>How many fish in a row without losing one.</summary>
    public int Streak;

    // ------------------------------------------------------------------ rod mastery
    public long RodCatches(string rod) => P.Stat("rod_" + rod);
    public int RodStars => Ranks.Stars(RodCatches(P.Rod));

    void PractiseRod()
    {
        int before = RodStars;
        P.AddStat("rod_" + P.Rod);
        if (RodStars == before) return;
        int c = Ranks.StarCoins(RodStars);
        P.Coins += c; AddXp(25 * RodStars * RodStars);
        Toast($"{Rod.Name}: {new string('*', RodStars)}  Stronger, luckier, +{c}c!", Pal.Gold, "star");
        Snd.Play("sparkle");
    }

    // ------------------------------------------------------------------ levels
    readonly List<int> newLevels = new();
    /// <summary>Off while the game is testing itself, so the card doesn't get in the way.</summary>
    public static bool ShowLevelCard = true;

    void OnLevelUp()
    {
        int lv = P.Level;
        P.Stats["paid"] = lv;
        P.Coins += Ranks.Coins(lv); P.AddStat("earned", Ranks.Coins(lv));
        foreach (var g in Ranks.Gifts(lv)) GiveReward(g);
        newLevels.Add(lv);
        Snd.Play("levelup");
        FloatAt("LEVEL UP!", Pl.X, Pl.Y - 36, Pal.Gold);
        Burst(Pl.X, Pl.Y - 10, Pal.Gold, 26, 80);
        Feel("star");
    }

    void UpdateRanks()
    {
        if (newLevels.Count == 0 || Menu != null || Result != null || Fish.Busy || Busy || DerbyOn || Race != null) return;
        if (!ShowLevelCard) { newLevels.Clear(); return; }
        Open(new LevelMenu(this, newLevels.ToArray())); newLevels.Clear();
    }

    /// <summary>Hands out clothes that belong to things already done, for characters from before they existed.</summary>
    void SyncUnlocks()
    {
        void Wear(string r) { var p = r.Split(':'); if (p[0] is "hat" or "outfit" or "rod" or "boat") GiveReward(r); }
        long paid = P.Stat("paid");
        if (paid == 0) for (int l = 2; l <= P.Level; l++) foreach (var g in Ranks.Gifts(l)) Wear(g);
        P.Stats["paid"] = P.Level;
        if (P.Visited.Contains("coral")) Wear("outfit:flowers");
        foreach (var q in P.QuestsDone.ToList()) if (Quests.ById.TryGetValue(q, out var d)) foreach (var i in d.Items) Wear(i);
        foreach (var r in Items.BestiaryRewards) if (P.Claimed.Contains(r.Id)) Wear(r.Item);
        PlaceDig();
    }
}

/// <summary>The card that celebrates a new level and shows what came with it.</summary>
public class LevelMenu : Menu
{
    readonly int[] levels;
    readonly List<(int x, float s, float d, Color c)> confetti = new();
    public LevelMenu(Session s, int[] levels) : base(s)
    {
        this.levels = levels; Snd.Play("tada");
        for (int i = 0; i < 70; i++) confetti.Add((Util.RandI(0, Game.VW), Util.Rand(38, 92), Util.Rand(0, 1.6f), Pal.HSV(Util.Rand(0, 1), 0.55f, 1)));
    }

    protected override void Draw(float dt)
    {
        int lv = levels[^1];
        var gifts = levels.SelectMany(Ranks.Gifts).ToList(); int coins = levels.Sum(Ranks.Coins);
        bool title = levels.Any(Ranks.NewTitle);
        float k = Math.Min(1, T / 0.3f), ease = 1 + MathF.Sin(k * MathF.PI) * 0.12f;
        int w = 216, h = 148;
        var r = new Rectangle((Game.VW - w) / 2, (Game.VH - h) / 2 - 10 - (1 - k) * 30, w, h);
        // rays behind the badge
        var c = new Vector2(r.CX(), r.Y + 38);
        for (int i = 0; i < 12; i++) { float a = i * MathF.PI / 6 + T * 0.35f; Raylib.DrawTriangle(c, c + new Vector2(MathF.Cos(a + 0.14f), MathF.Sin(a + 0.14f)) * 190 * k, c + new Vector2(MathF.Cos(a - 0.14f), MathF.Sin(a - 0.14f)) * 190 * k, new Color(255, 220, 120, 38)); }
        Ui.Panel(r);
        for (int i = 0; i < 8; i++) { float a = i * MathF.PI / 4 + T * 0.8f; Pics.Icon("star", c.X + MathF.Cos(a) * 34, c.Y + MathF.Sin(a) * 21); }
        Hud.LevelBadge(c.X, c.Y, S, (int)(19 * ease));
        Text.Draw("LEVEL UP!", r.CX(), r.Y + 64, Pal.Hex("b07818"), 2, Align.Center);
        Text.Draw(title ? $"You're a {Ranks.Title(lv)} now!" : Ranks.Title(lv), r.CX(), r.Y + 83, title ? Pal.Hex("8a4ab0") : Pal.InkLight, 1, Align.Center);
        var strip = new Rectangle(r.X + 14, r.Y + 94, w - 28, 22);
        Ui.RRect(strip, Pal.PaperDark);
        float need = 19 + Text.Width(coins.ToString()) + 19 + gifts.Sum(g => Width(g)), x = r.CX() - need / 2;
        x += Pics.Reward("coin::" + coins, x, strip.CY(), Pal.Ink);
        Pics.Icon("up", x + 6, strip.CY()); if (Input.Hover(new Rectangle(x, strip.Y, 14, 22))) Ui.Tooltip("A skill point! Press P to spend it."); x += 19;
        foreach (var g in gifts) x += Pics.Reward(g, x, strip.CY(), Pal.Ink);
        bool ok = Ui.Button(new Rectangle(r.CX() - 38, r.Bottom() - 24, 76, 16), "Yay!", true, false, Pal.Accent) || T > 0.4f && (Input.Ok || Esc());
        foreach (var (cx, s, d, col) in confetti) { float y = (T - d) * s; if (y > 0 && y < Game.VH + 10) Raylib.DrawRectangle(cx + (int)(MathF.Sin(T * 3 + cx) * 5), (int)y - 6, (int)(T * 9 + cx) % 3 == 0 ? 1 : 3, 2, col); }
        if (ok) Close();
    }

    static float Width(string g) { var p = g.Split(':'); return 19 + (p.Length > 2 && p[2] != "1" && p[0] != "bag" ? Text.Width(p[2]) + 1 : 0); }
}

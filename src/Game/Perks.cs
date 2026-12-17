using System.Numerics;
using Raylib_cs;

namespace Driftwood;

public sealed class PerkDef
{
    public string Id, Name, Gain;
    public float Step;
}

/// <summary>Skills: every level gives a point to spend on one of six.</summary>
public static class Perks
{
    public const int Max = 5;
    public static readonly PerkDef[] All =
    {
        new() { Id = "reel", Name = "Quick Hands", Step = 0.06f, Gain = "faster reeling" },
        new() { Id = "clover", Name = "Lucky Charm", Step = 0.08f, Gain = "luck" },
        new() { Id = "muscle", Name = "Strong Line", Step = 0.10f, Gain = "max weight" },
        new() { Id = "coin", Name = "Good Nose", Step = 0.04f, Gain = "fish value" },
        new() { Id = "boot", Name = "Light Feet", Step = 0.05f, Gain = "walking & swimming" },
        new() { Id = "wheel", Name = "Helmsman", Step = 0.05f, Gain = "boat speed & wind" },
    };
}

public sealed partial class Session
{
    public int PerkPoints => Math.Max(0, Math.Min(Perks.All.Length * Perks.Max, P.Level - 1) - P.Perks.Values.Sum());
    public int PerkLevel(string id) => P.Perks.TryGetValue(id, out var n) ? n : 0;
    public float Perk(string id) => PerkLevel(id) * Perks.All.First(p => p.Id == id).Step;

    public bool BuyPerk(string id)
    {
        if (PerkPoints <= 0 || PerkLevel(id) >= Perks.Max) { Snd.Play("error"); return false; }
        Learn("perks");
        P.Perks[id] = PerkLevel(id) + 1;
        Snd.Play("sparkle"); Snd.Play("equip", 1 + PerkLevel(id) * 0.08f);
        return true;
    }

    // ------------------------------------------------------------------ the bag
    public int BagUpgradePrice => P.BagLevel < Items.BagSizes.Length - 1 ? Items.BagPrices[P.BagLevel + 1] : -1;

    public bool UpgradeBag()
    {
        if (BagUpgradePrice < 0 || !Spend(BagUpgradePrice)) return false;
        P.BagLevel++;
        Snd.Play("quest");
        Toast($"{BagCap}", Pal.Gold, "bag_up");
        return true;
    }

    // ------------------------------------------------------------------ cooking
    public static (float luck, float hours) MealFor(string rarity)
    {
        int tier = Math.Max(0, Array.IndexOf(FishData.Rarities, rarity));
        return (0.10f + tier * 0.10f, 4 + tier * 0.5f);
    }

    public bool Cook(FishItem it)
    {
        var f = FishData.ById[it.Fid];
        if (f.Junk || !P.Bag.Remove(it)) return false;
        var (luck, hours) = MealFor(f.Rarity);
        P.FedLuck = P.FedHours > 0 ? Math.Max(P.FedLuck, luck) : luck;
        P.FedHours = Math.Min(16, P.FedHours + hours);
        P.AddStat("cooked");
        ValidateHotbar();
        Snd.Play("sizzle");
        Feel("heart");
        return true;
    }
}

// =====================================================================================
public class PerkMenu : Menu
{
    string flash; float flashT;
    public PerkMenu(Session s) : base(s) { }

    public static Rectangle Card(Rectangle r, int i) => new(r.X + 12 + i % 3 * 106, r.Y + 50 + i / 3 * 76, 100, 70);

    protected override void Draw(float dt)
    {
        flashT = Math.Max(0, flashT - dt);
        var r = Ui.Panel(Ui.Center(340, 250));
        if (Ui.CloseButton(r) || Esc()) { Close(); return; }
        Hud.LevelBadge(r.X + 25, r.Y + 24, S, 14);
        Text.Draw(Ranks.Title(S.P.Level), r.X + 46, r.Y + 11, Pal.Hex("8a5a20"));
        Ui.Bar(new Rectangle(r.X + 46, r.Y + 22, 150, 5), S.P.Xp / (float)FishData.XpToNext(S.P.Level), Pal.Hex("7aa8c8"));
        Text.Draw($"{S.P.Xp}/{FishData.XpToNext(S.P.Level)}", r.X + 202, r.Y + 20, Pal.InkLight);
        int pts = S.PerkPoints;
        Pics.Icon("star", r.Right() - 58, r.Y + 24, pts > 0 && (int)(T * 3) % 2 == 0 ? 2 : 1);
        Text.Draw(pts.ToString(), r.Right() - 44, r.Y + 17, pts > 0 ? Pal.Hex("b07818") : Pal.InkLight, 2);
        for (int i = 0; i < Perks.All.Length; i++)
        {
            var p = Perks.All[i];
            var c = Card(r, i);
            int lv = S.PerkLevel(p.Id);
            bool can = pts > 0 && lv < Perks.Max, hov = Input.Hover(c);
            Ui.RRect(c.Inflate(1), Pal.Outline);
            Ui.RRect(c, flash == p.Id && flashT > 0 ? Pal.Mix(Pal.PaperLight, Color.White, flashT * 2) : hov && can ? Pal.PaperLight : lv == Perks.Max ? Pal.Mix(Pal.Paper, Pal.Gold, 0.25f) : Pal.PaperDark);
            int lift = flash == p.Id ? (int)(MathF.Sin(flashT * 6) * 6) : hov && can ? (int)(MathF.Abs(MathF.Sin(T * 6)) * 2) : 0;
            Pics.Icon(p.Id, c.X + 20, c.Y + 22 - lift, 2);
            string now = lv == 0 ? "-" : $"+{lv * p.Step * 100:0}%";
            Text.Draw(now, c.X + 44, c.Y + 10, Pal.Ink);
            if (hov && lv < Perks.Max) Text.Draw($"> +{(lv + 1) * p.Step * 100:0}%", c.X + 44, c.Y + 22, Pal.Hex("4a9a4a"));
            Text.Draw(p.Name, c.CX(), c.Y + 42, Pal.InkLight, 1, Align.Center);
            for (int k = 0; k < Perks.Max; k++)
            {
                Raylib.DrawCircle((int)c.CX() - 24 + k * 12, (int)c.Y + 60, 4, Pal.Outline);
                Raylib.DrawCircle((int)c.CX() - 24 + k * 12, (int)c.Y + 60, 3, k < lv ? Pal.Gold : Pal.Paper);
            }
            if (hov) Ui.Tooltip($"+{p.Step * 100:0}% {p.Gain} each");
            if (Input.Clicked(c) && S.BuyPerk(p.Id)) { flash = p.Id; flashT = 0.5f; }
        }
        // what the next levels bring
        var road = new Rectangle(r.X + 12, r.Bottom() - 45, r.Width - 24, 36);
        Ui.RRect(road, Pal.PaperDark);
        for (int i = 0; i < 5; i++)
        {
            int lv = S.P.Level + 1 + i; float x = road.X + 6 + i * 61.5f;
            var g = Ranks.Gifts(lv);
            Raylib.DrawCircle((int)x + 8, (int)road.Y + 10, 8, Pal.Outline); Raylib.DrawCircle((int)x + 8, (int)road.Y + 10, 7, Ranks.NewTitle(lv) ? Pal.Gold : Pal.PaperLight);
            Text.Draw(lv.ToString(), x + 9, road.Y + 7, Pal.Ink, 1, Align.Center);
            float gx = x + 19; foreach (var q in g.Take(2)) gx += Pics.Reward(q, gx, road.Y + 10, Pal.Ink);
            Text.Draw($"+{Ranks.Coins(lv)}c", x + 1, road.Y + 23, Pal.InkLight);
            if (Ranks.NewTitle(lv) && Input.Hover(new Rectangle(x, road.Y + 2, 16, 16))) Ui.Tooltip("New title: " + Ranks.Title(lv));
        }
    }
}

// =====================================================================================
/// <summary>The campfire: rest until a time of day, or cook a fish.</summary>
public class CampMenu : Menu
{
    bool cooking;
    int sel;
    public CampMenu(Session s, bool cook = false) : base(s) { cooking = cook; }

    protected override void Draw(float dt)
    {
        if (cooking) { Cook(); return; }
        var r = Ui.Panel(Ui.Center(214, 62));
        if (Esc() || (Input.Click && !Input.Hover(r) && T > 0.2f)) { Close(); return; }
        var acts = new (string icon, string tip, Action act)[]
        {
            ("sun", "Rest until morning", () => S.RestUntil(7)), ("cloud_sun", "Rest until evening", () => S.RestUntil(19.5f)),
            ("moon", "Rest until midnight", () => S.RestUntil(0)), ("pan", "Cook a fish", null),
        };
        for (int i = 0; i < acts.Length; i++)
        {
            var b = new Rectangle(r.X + 9 + i * 50, r.Y + 8, 46, 46);
            if (!Ui.Tile(b, acts[i].icon, (i + 1).ToString(), acts[i].tip) && !Input.Pressed(KeyboardKey.One + i)) continue;
            if (acts[i].act == null) { cooking = true; return; }
            Close(); acts[i].act(); return;
        }
    }

    void Cook()
    {
        var r = Ui.Panel(Big);
        Pics.Icon("pan", r.X + 20, r.Y + 16, 2);
        if (Ui.CloseButton(r) || Esc()) { Close(); return; }
        if (S.P.FedHours > 0)
        {
            Pics.Icon("clover", r.X + 48, r.Y + 16); Text.Draw($"+{S.P.FedLuck * 100:0}%", r.X + 56, r.Y + 13, Pal.Hex("4a9a4a"));
            Pics.Icon("clock", r.X + 98, r.Y + 16); Text.Draw($"{S.P.FedHours:0.0}h", r.X + 106, r.Y + 13, Pal.InkLight);
        }
        var list = S.P.Bag.Where(f => !FishData.ById[f.Fid].Junk && !f.Fav).OrderByDescending(f => Array.IndexOf(FishData.Rarities, FishData.ById[f.Fid].Rarity)).ThenBy(f => f.Value).ToList();
        if (list.All(f => f.Uid != sel)) sel = list.LastOrDefault()?.Uid ?? 0;
        var area = new Rectangle(r.X + 8, r.Y + 32, 4 * (FishGrid.CW + 3), r.Height - 40);
        FishGrid.Draw(area, list, ref sel, "cook");
        var it = list.FirstOrDefault(f => f.Uid == sel);
        var d = new Rectangle(area.Right() + 12, r.Y + 32, r.Right() - area.Right() - 20, 112);
        FishGrid.Detail(d, it, S);
        if (it == null) return;
        var (luck, hours) = Session.MealFor(FishData.ById[it.Fid].Rarity);
        float y = d.Bottom() + 16;
        Pics.Icon("clover", d.X + 24, y, 2); Text.Draw($"+{luck * 100:0}%", d.X + 40, y - 4, Pal.Ink);
        Pics.Icon("clock", d.X + 104, y, 2); Text.Draw($"+{hours:0.#}h", d.X + 120, y - 4, Pal.Ink);
        if (Ui.Button(new Rectangle(d.X, r.Bottom() - 30, d.Width, 20), "Cook & eat", true, false, Pal.Accent) || Input.Pressed(KeyboardKey.Enter)) S.Cook(it);
    }
}

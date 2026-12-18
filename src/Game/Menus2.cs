using System.Numerics;
using Raylib_cs;

namespace Driftwood;

public static class FishGrid
{
    public const int CW = 52, CH = 40;

    public static void Draw(Rectangle area, List<FishItem> items, ref int selected, string id, int heldUid = 0)
    {
        int cols = Math.Max(1, (int)(area.Width / (CW + 3)));
        int rows = (items.Count + cols - 1) / cols;
        float contentH = rows * (CH + 3);
        float off = Ui.BeginScroll(id, area, contentH);
        for (int i = 0; i < items.Count; i++)
        {
            var it = items[i];
            var f = FishData.ById[it.Fid];
            var r = new Rectangle(area.X + (i % cols) * (CW + 3), area.Y + (i / cols) * (CH + 3) - off, CW, CH);
            if (r.Bottom() < area.Y || r.Y > area.Bottom()) continue;
            bool sel = it.Uid == selected;
            var rc = Pal.Rarity(f.Rarity);
            Ui.RRect(r.Inflate(1), sel ? Pal.Hull : Pal.Outline);
            if (sel) Ui.Frame(r.Inflate(2), Pal.Hull);
            if (f.Rarity is "Mythic" or "Exotic" or "Secret") Ui.Frame(r.Inflate(-1), Pal.A(Pal.Rarity(f.Rarity), 0.5f + 0.3f * MathF.Sin((float)Raylib.GetTime() * 4)));
            Ui.RRect(r, sel ? Pal.PaperLight : Pal.Paper);
            Raylib.DrawRectangle((int)r.X + 1, (int)r.Y + 1, (int)r.Width - 2, 2, rc);
            Raylib.DrawTexture(FishArt.Get(it.Fid, it.Mut), (int)r.CX() - 12, (int)r.Y + 5, Color.White);
            Text.Draw(Util.Kg(it.W), r.CX(), r.Y + 22, Pal.InkLight, 1, Align.Center);
            Text.Draw($"{it.Value}c", r.CX(), r.Y + 31, Pal.Ink, 1, Align.Center);
            if (it.Fav) Ui.Icon(Art.Icons["star"], r.Right() - 12, r.Y + 3);
            if (it.Mut != null) Raylib.DrawRectangle((int)r.X + 3, (int)r.Y + 5, 3, 3, Pal.Hex(Items.Mutations[it.Mut].color));
            if (it.Uid == heldUid) Ui.Icon(Art.Icons["hand"], r.X + 2, r.Y + 27);
            if (Input.Hover(r) && Input.Hover(area))
            {
                Ui.Tooltip((it.Mut != null ? it.Mut + " " : "") + f.Name);
                if (Input.Clicked(r)) { selected = it.Uid; Snd.Play("click"); }
            }
        }
        Ui.EndScroll(id, area, contentH);
        if (items.Count == 0) Text.Draw("Nothing here yet. Go catch something!", area.CX(), area.Y + 40, Pal.InkLight, 1, Align.Center);
    }

    public static void Detail(Rectangle r, FishItem it, Session s)
    {
        Ui.Panel(r, Style.Inset, false);
        if (it == null) { Text.Draw("Select a fish", r.CX(), r.Y + 50, Pal.InkLight, 1, Align.Center); return; }
        var f = FishData.ById[it.Fid];
        var rc = Pal.Rarity(f.Rarity);
        for (int i = 0; i < 3; i++) Raylib.DrawCircle((int)r.CX(), (int)r.Y + 30, 24 - i * 6, Pal.Mix(Pal.PaperDark, rc, 0.15f + i * 0.12f));
        FishArt.Draw(it.Fid, it.Mut, new Rectangle((int)r.CX() - 48, r.Y - 1, 96, 64));
        float y = r.Y + 58;
        Text.Draw(Text.Fit((it.Mut != null ? it.Mut + " " : "") + f.Name, (int)r.Width - 6), r.CX(), y, Pal.OnPaper(rc), 1, Align.Center); y += 12;
        Text.Draw(f.Rarity.ToUpper(), r.CX(), y, Pal.OnPaper(rc), 1, Align.Center); y += 11;
        Text.Draw(Util.Kg(it.W) + "  -  " + it.Value + "c", r.CX(), y, Pal.Ink, 1, Align.Center); y += 11;
        if (s.P.Journal.TryGetValue(f.Id, out var j) && Math.Abs(j.Best - it.W) < 0.001f) { Text.Draw("Your record!", r.CX(), y, Pal.Hex("b07818"), 1, Align.Center); }
    }
}

// =====================================================================================
public class ShopMenu : Menu
{
    sealed class Entry
    {
        public string Kind, Id, Name, Desc;
        public int Price;
        public Color Color;
        public string Icon;
    }

    readonly string shop, title;
    readonly List<(string tab, List<Entry> items)> tabs = new();
    int tab, sel;

    public ShopMenu(Session s, string shop, string title) : base(s)
    {
        this.shop = shop; this.title = title;
        var rods = Items.Rods.Where(r => r.Shop == shop).Select(r => new Entry { Kind = "rod", Id = r.Id, Name = r.Name, Desc = r.Desc, Price = r.Price, Color = Pal.Hex(r.Color) }).ToList();
        var baits = Items.Baits.Where(b => b.Shop == shop).Select(b => new Entry { Kind = "bait", Id = b.Id, Name = b.Name, Desc = b.Desc, Price = b.Price, Color = Pal.Hex(b.Color) }).ToList();
        var items = Items.Consumables.Where(c => Items.InShop(c.Shop, shop) && (c.Kind != "relic" || s.AltarAwake)).Select(c => new Entry { Kind = "item", Id = c.Id, Name = c.Name, Desc = c.Desc, Price = c.Price, Icon = c.Icon }).ToList();
        var boats = Items.Boats.Where(b => b.Shop == shop).Select(b => new Entry { Kind = "boat", Id = b.Id, Name = b.Name, Desc = b.Desc, Price = b.Price, Icon = "boat" }).ToList();
        if (rods.Count > 0) tabs.Add(("Rods", rods));
        if (baits.Count > 0) tabs.Add(("Bait", baits));
        if (items.Count > 0) tabs.Add(("Items", items));
        if (boats.Count > 0) tabs.Add(("Boats", boats));
        if (shop == "pip")
            tabs.Add(("Bags", Enumerable.Range(1, Items.BagSizes.Length - 1).Select(i => new Entry { Kind = "bag", Id = i.ToString(), Name = $"Bag of {Items.BagSizes[i]}", Desc = $"Carry {Items.BagSizes[i]} fish at once.", Price = Items.BagPrices[i], Icon = "bag" }).ToList()));
    }

    string Status(Entry e)
    {
        var P = S.P;
        switch (e.Kind)
        {
            case "rod": return P.Rod == e.Id ? "EQUIPPED" : P.Rods.Contains(e.Id) ? "OWNED" : $"{e.Price}c";
            case "bait": return $"{e.Price}c";
            case "item": return $"{e.Price}c";
            case "boat": return P.Boats.Contains(e.Id) ? (P.Boat == e.Id ? "IN USE" : "OWNED") : $"{e.Price}c";
            case "bag": int lv = int.Parse(e.Id); return lv <= P.BagLevel ? "OWNED" : lv > P.BagLevel + 1 ? "LOCKED" : $"{e.Price}c";
        }
        return "";
    }

    void Buy(Entry e)
    {
        var P = S.P;
        switch (e.Kind)
        {
            case "rod":
                if (P.Rods.Contains(e.Id)) { S.AddToHotbar("rod:" + e.Id, true, true); Snd.Play("equip"); S.Toast("Equipped " + e.Name, Pal.Paper, "rod"); return; }
                if (!S.Spend(e.Price)) return;
                P.Rods.Add(e.Id); S.AddToHotbar("rod:" + e.Id, true, true);
                S.Toast("Bought " + e.Name + "!", Pal.Gold, "rod");
                S.QuestEvent("buy_rod", e.Id);
                break;
            case "bait":
                if (!S.Spend(e.Price)) return;
                var bd = Items.BaitById[e.Id];
                P.Baits[e.Id] = (P.Baits.TryGetValue(e.Id, out var n) ? n : 0) + bd.Qty;
                P.Bait ??= e.Id;
                S.Toast($"+{bd.Qty} {bd.Name}", Pal.Gold, "worm");
                break;
            case "item":
                if (!S.Spend(e.Price)) return;
                P.AddItem(e.Id, 1);
                S.AutoHotbar("item:" + e.Id);
                S.Toast($"+1 {e.Name}", Pal.Gold, e.Icon);
                break;
            case "boat":
                if (P.Boats.Contains(e.Id)) { P.Boat = e.Id; if (!S.InBoat) S.Boat.Id = e.Id; Snd.Play("equip"); S.Toast($"Your {e.Name} is ready at the dock.", Pal.Paper, "boat"); return; }
                if (!S.Spend(e.Price)) return;
                P.Boats.Add(e.Id); P.Boat = e.Id;
                if (!S.InBoat) S.Boat.Id = e.Id;
                S.Toast($"{e.Name}!", Pal.Gold, "boat");
                break;
            case "bag":
                int lv = int.Parse(e.Id);
                if (lv <= P.BagLevel) { Snd.Play("error"); return; }
                if (lv > P.BagLevel + 1) { Snd.Play("error"); S.Toast("Buy the smaller bag first.", Pal.Red); return; }
                if (!S.Spend(e.Price)) return;
                P.BagLevel = lv;
                S.Toast($"Bag: {Items.BagSizes[lv]} fish!", Pal.Gold, "bag");
                break;
        }
    }

    protected override void Draw(float dt)
    {
        var r = Ui.Panel(Big);
        Ui.Title(r, title.ToUpper() + (shop == "tobias" ? "'S BOATS" : shop == "pip" ? "'S TACKLE" : shop == "coco" ? "'S JUICE BAR" : shop == "olive" ? "'S TEA GARDEN" : "'S SHOP"));
        Ui.Icon(Art.Icons["coin"], r.Right() - 86, r.Y + 8);
        Text.Draw(Util.Coins(S.P.Coins), r.Right() - 72, r.Y + 10, Pal.Ink);
        if (Ui.CloseButton(r) || Esc()) { Close(); return; }
        int nt = Ui.Tabs(new Rectangle(r.X + 8, r.Y + 30, 300, 12), tabs.Select(t => t.tab).ToArray(), tab);
        if (nt != tab) { tab = nt; sel = 0; }
        if (Input.Right && tabs.Count > 1) { tab = (tab + 1) % tabs.Count; sel = 0; Snd.Play("tab"); }
        if (Input.Left && tabs.Count > 1) { tab = (tab - 1 + tabs.Count) % tabs.Count; sel = 0; Snd.Play("tab"); }
        var list = tabs[tab].items;
        if (Input.Up) sel = (sel - 1 + list.Count) % list.Count;
        if (Input.DownK) sel = (sel + 1) % list.Count;
        sel = Math.Clamp(sel, 0, list.Count - 1);
        // list
        var la = new Rectangle(r.X + 8, r.Y + 48, 210, r.Height - 56);
        for (int i = 0; i < list.Count; i++)
        {
            var e = list[i];
            var rr = new Rectangle(la.X, la.Y + i * 17, la.Width, 15);
            bool on = i == sel;
            if (on) { Ui.RRect(rr, Pal.PaperDark); Ui.Frame(rr, Pal.InkLight); }
            if (Ui.Area(rr, !on)) sel = i;
            if (e.Kind == "rod") Pics.Rod(e.Id, rr.X + 8, rr.CY());
            else if (e.Kind == "bait") Pics.Bait(e.Id, rr.X + 8, rr.CY() - 1);
            else if (e.Icon != null) Ui.Icon(Art.Icons[e.Icon], rr.X + 2, rr.Y + 2);
            Text.Draw(Text.Fit(e.Name, 120), rr.X + 18, rr.Y + 4, Pal.Ink);
            string st = Status(e);
            Text.Draw(st, rr.Right() - 4, rr.Y + 4, st.EndsWith("c") ? (S.P.Coins >= e.Price ? Pal.Ink : Pal.Red) : st == "LOCKED" ? Pal.InkLight : Pal.Hex("4a9a4a"), 1, Align.Right);
        }
        // detail
        var e2 = list[sel];
        var d = new Rectangle(r.X + 228, r.Y + 48, r.Width - 236, r.Height - 56);
        Ui.Panel(d, Style.Inset, false);
        float x = d.X + 8, y = d.Y + 7, w = d.Width - 16;
        Text.Draw(e2.Name, x, y, Pal.Ink, 1); y += 13;
        foreach (var l in Text.Wrap(e2.Desc, (int)w - (e2.Kind == "rod" ? 60 : 0))) { Text.Draw(l, x, y, Pal.InkLight); y += 10; }
        y += 4;
        if (e2.Kind == "rod")
        {
            var rd = Items.RodById[e2.Id];
            Pics.RodCard(rd.Id, d.Right() - 34, d.Y + 24, 1); y = Math.Max(y, d.Y + 46);
            Stat(x, ref y, w, "Control", rd.Control / 0.42f, Pal.Green, $"{rd.Control:0.00}");
            Stat(x, ref y, w, "Luck", rd.Luck / 1.2f, Pal.Gold, $"+{rd.Luck * 100:0}%");
            Stat(x, ref y, w, "Lure", (rd.Lure - 0.8f) / 1.0f, Pal.Blue, $"x{rd.Lure:0.00}");
            Stat(x, ref y, w, "Resilience", rd.Resil / 0.6f, Pal.Hex("d08ad8"), $"{rd.Resil * 100:0}%");
            Text.Draw("Max weight", x, y, Pal.Ink); Text.Draw(rd.MaxKg >= 99999 ? "unlimited" : $"{rd.MaxKg:0} kg", x + w, y, Pal.Ink, 1, Align.Right); y += 12;
            if (rd.Ability != null) { foreach (var l in Text.Wrap($"Ability - {rd.Ability}: {rd.AbilityDesc}", (int)w)) { Text.Draw(l, x, y, Pal.Hex("8a5aa0")); y += 10; } }
            // line preview
            y += 2;
            Text.Draw("Line:", x, y, Pal.InkLight);
            for (int i = 0; i < 30; i++)
            {
                var c = rd.Line == LineStyle.Rainbow ? Pal.HSV(i / 30f + T * 0.5f, 0.5f, 1) : rd.Line == LineStyle.Candy ? ((i / 3) % 2 == 0 ? Pal.Hex(rd.LineA) : Pal.Hex(rd.LineB)) : (rd.Line is LineStyle.Dashed && (i / 3) % 2 == 1) ? Pal.Clear : Pal.Hex(rd.LineA);
                if (rd.Line == LineStyle.Dotted && i % 2 == 1) continue;
                Raylib.DrawRectangle((int)x + 30 + i * 3, (int)y + 3 + (int)(MathF.Sin(i * 0.2f) * 2), 3, rd.Line == LineStyle.Thick ? 2 : 1, c);
            }
        }
        else if (e2.Kind == "bait")
        {
            var b = Items.BaitById[e2.Id];
            Text.Draw($"Pack of {b.Qty}.  You have: {(S.P.Baits.TryGetValue(b.Id, out var n) ? n : 0)}", x, y, Pal.Ink); y += 12;
        }
        else if (e2.Kind == "item")
        {
            Text.Draw($"You have: {S.P.Item(e2.Id)}", x, y, Pal.Ink); y += 12;
        }
        string st2 = Status(e2);
        string btn = st2 is "OWNED" or "IN USE" or "EQUIPPED" ? (e2.Kind is "rod" ? "Equip" : e2.Kind == "boat" ? "Use this boat" : "Owned") : $"Buy for {e2.Price}c";
        bool enabled = !(st2 is "EQUIPPED" or "LOCKED") && !(e2.Kind == "bag" && st2 == "OWNED") && !(st2 == "IN USE");
        if (Ui.Button(new Rectangle(d.X + 8, d.Bottom() - 20, d.Width - 16, 14), btn, enabled, false, enabled && btn.StartsWith("Buy") ? Pal.Accent : null)
            || (enabled && Input.Pressed(KeyboardKey.Enter, KeyboardKey.E)))
            Buy(e2);
    }

    static void Stat(float x, ref float y, float w, string label, float frac, Color c, string val)
    {
        Text.Draw(label, x, y, Pal.Ink);
        Ui.Bar(new Rectangle(x + 64, y + 2, w - 110, 4), frac, c);
        Text.Draw(val, x + w, y, Pal.InkLight, 1, Align.Right);
        y += 11;
    }
}

// =====================================================================================
public class SellMenu : Menu
{
    readonly string buyer;
    int sel;

    readonly Func<FishItem, bool> takes; readonly float pays; readonly string note;

    /// <summary>takes: what this buyer wants (null: everything). pays: how much better than the usual price.</summary>
    public SellMenu(Session s, string buyer, Func<FishItem, bool> takes = null, float pays = 1, string note = null) : base(s) { this.buyer = buyer; this.takes = takes; this.pays = pays; this.note = note; }
    int Price(FishItem f) => (int)MathF.Round(f.Value * pays);

    protected override void Draw(float dt)
    {
        var r = Ui.Panel(Big);
        Ui.Title(r, "SELL FISH - " + buyer.ToUpper());
        Ui.Icon(Art.Icons["coin"], r.Right() - 86, r.Y + 8);
        Text.Draw(Util.Coins(S.P.Coins), r.Right() - 72, r.Y + 10, Pal.Ink);
        if (Ui.CloseButton(r) || Esc()) { Close(); return; }
        var list = S.P.Bag.Where(f => takes == null || takes(f)).OrderByDescending(f => f.Value).ToList();
        if (sel == 0 || list.All(f => f.Uid != sel)) sel = list.FirstOrDefault()?.Uid ?? 0;
        var area = new Rectangle(r.X + 8, r.Y + 32, 4 * (FishGrid.CW + 3), r.Height - 58);
        FishGrid.Draw(area, list, ref sel, "sell", S.HeldFish?.Uid ?? -1);
        var it = list.FirstOrDefault(f => f.Uid == sel);
        var d = new Rectangle(area.Right() + 12, r.Y + 32, r.Right() - area.Right() - 20, 112);
        FishGrid.Detail(d, it, S);
        float by = d.Bottom() + 6;
        if (it != null)
        {
            if (Ui.Button(new Rectangle(d.X, by, d.Width, 14), $"Sell for {Price(it)}c", !it.Fav, false, Pal.Accent, it.Fav ? "Favourited fish can't be sold. Unfavourite it first." : null))
                SellOne(it);
            if (Ui.Button(new Rectangle(d.X, by + 18, d.Width, 14), it.Fav ? "Unfavourite" : "Favourite (keep)")) { it.Fav = !it.Fav; Snd.Play("click"); }
        }
        var sellable = list.Where(f => !f.Fav).ToList();
        long total = sellable.Sum(f => (long)Price(f));
        if (Ui.Button(new Rectangle(d.X, r.Bottom() - 22, d.Width, 15), $"Sell all ({sellable.Count}) {total}c", sellable.Count > 0, false, Pal.Accent))
        {
            foreach (var f in sellable) S.P.Bag.Remove(f);
            Sold(total, sellable.Count);
        }
        if (list.Count == 0) Text.Draw(takes == null ? "Your bag is empty." : "Nothing here they'd want yet.", area.CX(), area.CY(), Pal.InkLight, 1, Align.Center);
        Text.Draw(note ?? $"BAG {S.P.Bag.Count}/{S.BagCap}   Favourites are never sold.", r.X + 10, r.Bottom() - 18, Pal.InkLight);
    }

    void SellOne(FishItem it)
    {
        S.P.Bag.Remove(it);
        Sold(Price(it), 1);
    }

    void Sold(long total, int n)
    {
        if (n == 0) return;
        S.ValidateHotbar();
        S.P.Coins += total;
        S.P.SoldTotal += total;
        S.P.AddStat("earned", total);
        S.QuestEvent("sell", null, (int)total);
        Snd.Play("buy");
        S.Toast($"Sold {n} fish for {total}c!", Pal.Gold, "coin");
    }
}

// =====================================================================================
public class BagMenu : Menu
{
    static readonly string[] TabNames = { "Fish", "Rods", "Bait", "Items", "Boats" };
    static readonly string[] Sorts = { "Value", "Newest", "Rarity", "Weight" };
    int tab, sel, sort;
    string message;

    public BagMenu(Session s) : base(s) { }
    public void SetTab(int t) => tab = t;
    /// <summary>Where the upgrade button was last drawn, for the tester.</summary>
    public static Rectangle LastUpgrade;
    public static Rectangle UpgradeRect(Rectangle r) => new(r.X + 64, r.Y + 6, 96, 15);

    protected override void Draw(float dt)
    {
        var r = Ui.Panel(Big);
        Ui.Title(r, "BAG");
        Text.Draw($"{S.P.Bag.Count}/{S.BagCap} FISH", r.Right() - 26, r.Y + 10, S.P.Bag.Count >= S.BagCap ? Pal.Red : Pal.InkLight, 1, Align.Right);
        if (Ui.CloseButton(r) || Esc() || Input.BagKey) { Close(); return; }
        if (S.BagUpgradePrice > 0)
        {
            // sew on another pocket, right here. Read everything first: buying the last bag leaves no next one to show.
            int price = S.BagUpgradePrice, next = Items.BagSizes[S.P.BagLevel + 1], now = S.BagCap;
            bool can = S.P.Coins >= price;
            var u = LastUpgrade = UpgradeRect(r);
            bool bought = Ui.Button(u, "", true, false, can ? Pal.Accent : null, $"Bigger bag: {now} > {next} fish");
            Pics.Icon("bag_up", u.X + 10, u.CY() - (can ? (int)(MathF.Abs(MathF.Sin(T * 3)) * 2) : 0));
            Text.Draw($"+{next - now}", u.X + 19, u.Y + 4, Pal.Ink);
            Pics.Icon("coin", u.X + 48, u.CY()); Text.Draw(Util.Coins(price), u.X + 56, u.Y + 4, can ? Pal.Ink : Pal.Red);
            if (bought) S.UpgradeBag();
        }
        tab = Ui.Tabs(new Rectangle(r.X + 8, r.Y + 30, 300, 12), TabNames, tab);
        var body = new Rectangle(r.X + 8, r.Y + 48, r.Width - 16, r.Height - 54);
        switch (tab)
        {
            case 0: FishTab(body); break;
            case 1: RodsTab(body); break;
            case 2: BaitTab(body); break;
            case 3: ItemsTab(body); break;
            case 4: BoatsTab(body); break;
        }
        if (message != null)
        {
            var mr = Ui.Panel(Ui.Center(360, 90));
            Text.DrawWrapped(message, mr.X + 10, mr.Y + 10, (int)mr.Width - 20, Pal.Ink);
            if (Ui.Button(new Rectangle(mr.CX() - 30, mr.Bottom() - 20, 60, 13), "OK") || Input.Pressed(KeyboardKey.Enter)) message = null;
        }
    }

    void FishTab(Rectangle body)
    {
        IEnumerable<FishItem> q = S.P.Bag;
        q = sort switch
        {
            0 => q.OrderByDescending(f => f.Value),
            1 => q.OrderByDescending(f => f.Uid),
            2 => q.OrderByDescending(f => Array.IndexOf(FishData.Rarities, FishData.ById[f.Fid].Rarity)).ThenByDescending(f => f.Value),
            _ => q.OrderByDescending(f => f.W),
        };
        var list = q.ToList();
        if (list.All(f => f.Uid != sel)) sel = list.FirstOrDefault()?.Uid ?? 0;
        var area = new Rectangle(body.X, body.Y + 16, 4 * (FishGrid.CW + 3), body.Height - 16);
        if (Ui.Button(new Rectangle(body.X, body.Y, 100, 12), "Sort: " + Sorts[sort])) sort = (sort + 1) % Sorts.Length;
        FishGrid.Draw(area, list, ref sel, "bag", S.HeldFish?.Uid ?? -1);
        var it = list.FirstOrDefault(f => f.Uid == sel);
        var d = new Rectangle(area.Right() + 12, body.Y, body.Right() - area.Right() - 12, 108);
        FishGrid.Detail(d, it, S);
        if (it == null) return;
        float y = d.Bottom() + 5;
        var f = FishData.ById[it.Fid];
        if (it.Fid == "message_bottle")
        {
            if (Ui.Button(new Rectangle(d.X, y, d.Width, 14), "Open bottle", true, false, Pal.Accent)) { message = S.OpenBottle(it); }
            y += 18;
        }
        bool inBar = S.P.Hotbar.Contains("fish:" + it.Uid);
        float half = (d.Width - 4) / 2;
        if (inBar && Ui.Button(new Rectangle(d.X + half + 4, y, half, 14), "Unequip", true, false, null, "Take it out of your hotbar. It stays in your bag.")) { S.RemoveFromHotbar("fish:" + it.Uid); return; }
        if (Ui.Button(new Rectangle(d.X, y, inBar ? half : d.Width, 14), inBar ? "Hold it now" : "Add to hotbar (hold it!)", true, false, Pal.Accent))
        {
            S.AddToHotbar("fish:" + it.Uid, true, inBar);
            Close(); return;
        }
        y += 18;
        if (Ui.Button(new Rectangle(d.X, y, d.Width, 14), it.Fav ? "Unfavourite" : "Favourite")) it.Fav = !it.Fav;
        y += 18;
        Text.DrawWrapped(f.Desc, d.X, y, (int)d.Width, Pal.InkLight, 10, 3);
    }

    void RodsTab(Rectangle body)
    {
        float y = body.Y;
        float off = Ui.BeginScroll("bag_rods", body, S.P.Rods.Count * 39);
        foreach (var id in S.P.Rods)
        {
            var rd = Items.RodById[id];
            var rr = new Rectangle(body.X, y - off, body.Width - 8, 36);
            bool eq = S.P.Rod == id;
            Ui.Panel(rr, eq ? Style.Paper : Style.Inset, false);
            Pics.Rod(id, rr.X + 13, rr.CY());
            Text.Draw(rd.Name, rr.X + 26, rr.Y + 4, Pal.Ink);
            Text.Draw(rd.MaxKg >= 99999 ? "unlimited kg" : $"max {rd.MaxKg:0} kg", rr.X + 160, rr.Y + 4, Pal.InkLight);
            int stars = Ranks.Stars(S.RodCatches(id));
            for (int k = 0; k < 5; k++) Raylib.DrawPoly(new Vector2((int)rr.X + 124 + k * 6, rr.Y + 8), 4, 2.6f, 0, k < stars ? Pal.Hex("e0a020") : Pal.A(Pal.InkLight, 60));
            if (Input.Hover(new Rectangle(rr.X + 120, rr.Y + 2, 34, 12))) Ui.Tooltip(stars < 5 ? $"{S.RodCatches(id)}/{Ranks.StarAt[stars]} fish to the next star" + (stars > 0 ? $"   now +{stars * 5}% luck, +{stars * 4}% reeling, +{stars * 6}% max kg" : "") : "Mastered! +25% luck, +20% reeling, +30% max kg");
            Text.DrawWrapped(rd.Ability != null ? rd.Ability + ": " + rd.AbilityDesc : rd.Desc, rr.X + 26, rr.Y + 14, (int)rr.Width - (S.P.Hotbar.Contains("rod:" + id) ? 172 : 106), Pal.InkLight, 10, 2);
            if (Ui.Button(new Rectangle(rr.Right() - 70, rr.Y + 16, 62, 13), eq ? "Equipped" : "Equip", !eq, eq))
            {
                if (S.Fish.Busy) S.Fish.Cancel();
                S.AddToHotbar("rod:" + id, true, S.P.Hotbar.Contains("rod:" + id));
            }
            if (S.P.Hotbar.Contains("rod:" + id))
            {
                bool can = S.CanRemoveFromHotbar("rod:" + id);
                var ub = new Rectangle(rr.Right() - 136, rr.Y + 16, 62, 13);
                if (Ui.Button(ub, "Unequip", can, false, null, "Take it out of your hotbar. You still own it.")) S.RemoveFromHotbar("rod:" + id);
                else if (!can && Input.Hover(ub)) Ui.Tooltip("Your hotbar always needs at least one rod.");
            }
            if (S.P.Enchants.TryGetValue(id, out var enc))
            {
                var ed = Items.EnchantById[enc];
                Text.Draw(ed.Name, rr.Right() - 8, rr.Y + 4, Pal.Shade(Pal.Hex(ed.Color), 0.7f), 1, Align.Right);
            }
            y += 39;
        }
        Ui.EndScroll("bag_rods", body, S.P.Rods.Count * 39);
    }

    void BaitTab(Rectangle body)
    {
        float y = body.Y;
        var owned = Items.Baits.Where(b => S.P.Baits.ContainsKey(b.Id)).ToList();
        if (owned.Count == 0) Text.Draw("No bait. Buy some at Pip's Tackle!", body.CX(), body.Y + 40, Pal.InkLight, 1, Align.Center);
        var none = new Rectangle(body.X, y, body.Width - 8, 18);
        Ui.Panel(none, S.P.Bait == null ? Style.Paper : Style.Inset, false);
        Text.Draw("No bait", none.X + 8, none.Y + 5, Pal.Ink);
        if (Ui.Button(new Rectangle(none.Right() - 70, none.Y + 3, 62, 12), S.P.Bait == null ? "Selected" : "Select", S.P.Bait != null, S.P.Bait == null)) S.P.Bait = null;
        y += 22;
        foreach (var b in owned)
        {
            var rr = new Rectangle(body.X, y, body.Width - 8, 24);
            bool on = S.P.Bait == b.Id;
            Ui.Panel(rr, on ? Style.Paper : Style.Inset, false);
            Raylib.DrawCircle((int)rr.X + 10, (int)rr.CY(), 4, Pal.Hex(b.Color));
            Text.Draw($"{b.Name}  x{S.P.Baits[b.Id]}", rr.X + 20, rr.Y + 3, Pal.Ink);
            Text.Draw(Text.Fit(b.Desc, (int)rr.Width - 110), rr.X + 20, rr.Y + 13, Pal.InkLight);
            if (Ui.Button(new Rectangle(rr.Right() - 70, rr.Y + 6, 62, 12), on ? "Selected" : "Select", !on, on)) { S.P.Bait = b.Id; Snd.Play("equip"); }
            y += 27;
        }
    }

    void ItemsTab(Rectangle body)
    {
        // the four menus can be taken out of the hotbar and put back from here
        var menus = new[] { ("menu:bag", "bag", "Bag"), ("menu:bestiary", "book", "Bestiary"), ("menu:map", "map", "Map"), ("menu:quests", "quest", "Quests") };
        float y = body.Y, mx = body.X;
        Text.Draw("MENUS IN HOTBAR:", mx, y + 3, Pal.InkLight);
        mx += 106;
        foreach (var (id, icon, name) in menus)
        {
            bool inBar = S.P.Hotbar.Contains(id);
            if (Ui.Button(new Rectangle(mx, y, 72, 13), name, true, inBar, null, inBar ? "In your hotbar. Click to unequip." : "Click to put it back in your hotbar."))
            {
                if (inBar) S.RemoveFromHotbar(id); else S.AddToHotbar(id, false);
            }
            mx += 78;
        }
        y += 18;
        var owned = Items.Consumables.Where(c => S.P.Item(c.Id) > 0).ToList();
        if (owned.Count == 0) Text.Draw("No items yet. Charms and potions show up here.", body.CX(), body.Y + 40, Pal.InkLight, 1, Align.Center);
        foreach (var it in owned)
        {
            var rr = new Rectangle(body.X, y, body.Width - 8, 24);
            Ui.Panel(rr, Style.Inset, false);
            if (Art.Icons.TryGetValue(it.Icon ?? "", out var ic)) Ui.Icon(ic, rr.X + 4, rr.Y + 6);
            Text.Draw($"{it.Name}  x{S.P.Item(it.Id)}", rr.X + 20, rr.Y + 3, Pal.Ink);
            Text.Draw(Text.Fit(it.Desc, (int)rr.Width - 162), rr.X + 20, rr.Y + 13, Pal.InkLight);
            if (it.Kind != "key")
            {
                if (Ui.Button(new Rectangle(rr.Right() - 70, rr.Y + 6, 62, 12), "Use")) S.UseItem(it.Id);
                bool inBar = S.P.Hotbar.Contains("item:" + it.Id);
                if (Ui.Button(new Rectangle(rr.Right() - 136, rr.Y + 6, 62, 12), inBar ? "Unequip" : "Hotbar", true, false, null, inBar ? "Take it out of your hotbar. It stays in your bag." : "Put it in your hotbar."))
                {
                    if (inBar) S.RemoveFromHotbar("item:" + it.Id); else S.AddToHotbar("item:" + it.Id, false);
                }
            }
            y += 27;
        }
    }

    void BoatsTab(Rectangle body)
    {
        var area = new Rectangle(body.X, body.Y + 20, body.Width, body.Height - 20);
        Text.Draw(S.InBoat ? "You're in your boat right now." : "Lost your boat? Call it and it comes to you.", body.X, body.Y + 4, Pal.InkLight);
        if (Ui.Button(new Rectangle(body.Right() - 108, body.Y, 100, 14), "Call boat here", !S.InBoat, false, Pal.Accent, "Your boat sails to the closest shore. Works anywhere!"))
        {
            S.CallBoatHere();
            Close();
            return;
        }
        float ch = S.P.Boats.Count * 33;
        float off = Ui.BeginScroll("bag_boats", area, ch);
        float y = area.Y - off;
        foreach (var id in S.P.Boats)
        {
            var b = Items.BoatById[id];
            var rr = new Rectangle(body.X, y, body.Width - 8, 30);
            bool on = S.P.Boat == id;
            Ui.Panel(rr, on ? Style.Paper : Style.Inset, false);
            var tex = Art.T["boat_" + id + "_h"];
            Raylib.DrawTexture(tex, (int)rr.X + 4, (int)rr.Y + 4, Color.White);
            Text.Draw($"{b.Name}  (speed {b.Speed:0})", rr.X + 46, rr.Y + 5, Pal.Ink);
            Text.Draw(Text.Fit(b.Desc, (int)rr.Width - 126), rr.X + 46, rr.Y + 16, Pal.InkLight);
            if (Ui.Button(new Rectangle(rr.Right() - 70, rr.Y + 8, 62, 13), on ? "In use" : "Use", !on, on))
            {
                S.P.Boat = id;
                if (!S.InBoat) S.Boat.Id = id; else S.Toast("You'll switch boats next time you board.", Pal.Paper);
                Snd.Play("equip");
            }
            y += 33;
        }
        Ui.EndScroll("bag_boats", area, ch);
    }
}

// =====================================================================================
public class RequestsMenu : Menu
{
    public RequestsMenu(Session s) : base(s) { }

    protected override void Draw(float dt)
    {
        var r = Ui.Panel(Ui.Center(400, 234));
        Ui.Title(r, "TOBIAS'S REQUESTS");
        if (Ui.CloseButton(r) || Esc()) { Close(); return; }
        Text.Draw($"Completed: {S.P.BountiesDone}" + (S.P.BountiesDone < 5 ? "  (finish 5 for a Captain Hat!)" : ""), r.X + 10, r.Y + 31, Pal.InkLight);
        for (int i = 0; i < S.P.Bounties.Count; i++)
        {
            var b = S.P.Bounties[i];
            var f = FishData.ById[b.Fid];
            bool known = S.P.Journal.ContainsKey(b.Fid);
            var rr = new Rectangle(r.X + 10, r.Y + 44 + i * 58, r.Width - 20, 54);
            Ui.Panel(rr, Style.Inset, false);
            FishArt.Draw(b.Fid, null, new Rectangle(rr.X + 4, rr.Y + 6, 48, 32), !known);
            string name = known ? f.Name : "??? fish";
            Text.Draw($"Catch {b.Need}x {name}", rr.X + 58, rr.Y + 6, Pal.Ink);
            string tm = f.Time == "night" ? " - at night" : f.Time == "day" ? " - by day" : "";
            Text.Draw(FishData.ZoneById[f.Zone].Name + tm, rr.X + 58, rr.Y + 17, Pal.InkLight);
            bool done = b.Have >= b.Need;
            Ui.Bar(new Rectangle(rr.X + 58, rr.Y + 31, 110, 5), b.Have / (float)b.Need, done ? Pal.Green : Pal.Blue);
            Text.Draw($"{Math.Min(b.Have, b.Need)}/{b.Need}", rr.X + 174, rr.Y + 29, Pal.Ink);
            Ui.Icon(Art.Icons["coin"], rr.Right() - 120, rr.Y + 5);
            Text.Draw($"{b.Reward}   +{b.Xp} XP", rr.Right() - 105, rr.Y + 7, Pal.Ink);
            if (Ui.Button(new Rectangle(rr.Right() - 120, rr.Y + 22, 110, 13), done ? "Claim reward!" : "In progress", done, false, done ? Pal.Accent : null))
            {
                S.P.Coins += b.Reward;
                S.AddXp(b.Xp);
                S.P.BountiesDone++;
                Snd.Play("quest");
                S.Toast($"Request complete! +{b.Reward}c", Pal.Gold, "check");
                S.P.Bounties[i] = S.NewBounty();
                if (S.P.BountiesDone == 5) { S.GiveReward("hat:captain"); S.Toast("Tobias gives you his spare Captain Hat!", Pal.Gold, "hat"); }
            }
            if (!done && Ui.Button(new Rectangle(rr.Right() - 120, rr.Y + 38, 110, 12), "New request (25c)", S.P.Coins >= 25))
            {
                S.P.Coins -= 25;
                S.P.Bounties[i] = S.NewBounty();
                Snd.Play("coin");
            }
        }
    }
}

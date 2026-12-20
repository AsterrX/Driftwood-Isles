using System.Numerics;
using Raylib_cs;

namespace Driftwood;

public class BestiaryMenu : Menu
{
    readonly List<string> pages = FishData.Zones.Select(z => z.Id).Concat(new[] { "junk", "rewards" }).ToList();
    int page, sel;

    public BestiaryMenu(Session s) : base(s) { }
    public void SetPage(int p) { page = p; sel = 0; }

    string PageName(string p) => p == "junk" ? "Oddities" : p == "rewards" ? "Milestones" : FishData.ZoneById[p].Name;
    List<FishDef> Fish(string p) => p == "junk" ? FishData.Junk : FishData.ByZone[p];

    protected override void Draw(float dt)
    {
        var r = Ui.Panel(Big, Style.Paper);
        Ui.Title(r, "BESTIARY");
        Text.Draw($"{S.Species}/{FishData.All.Count} SPECIES", r.Right() - 26, r.Y + 10, Pal.InkLight, 1, Align.Right);
        if (Ui.CloseButton(r) || Esc() || Input.BestiaryKey) { Close(); return; }
        if (Input.Up) { page = (page - 1 + pages.Count) % pages.Count; sel = 0; Snd.Play("page"); }
        if (Input.DownK) { page = (page + 1) % pages.Count; sel = 0; Snd.Play("page"); }
        // page list
        for (int i = 0; i < pages.Count; i++)
        {
            string p = pages[i];
            var pr = new Rectangle(r.X + 8, r.Y + 26 + i * 12, 112, 11);
            bool on = i == page;
            Ui.RRect(pr, on ? Pal.Hull : Pal.PaperDark);
            if (Ui.Area(pr, !on) && !on) { page = i; sel = 0; Snd.Play("page"); }
            string label = PageName(p);
            Color lc = on ? Pal.PaperLight : Pal.Ink;
            if (p == "rewards")
            {
                Text.Draw(label, pr.X + 4, pr.Y + 2, lc);
                if (S.RewardsReady > 0) Ui.Icon(Art.Icons["excl"], pr.Right() - 13, pr.Y - 1);
            }
            else
            {
                var fl = Fish(p);
                int c = fl.Count(f => S.P.Journal.ContainsKey(f.Id));
                Text.Draw(Text.Fit(label, 76), pr.X + 4, pr.Y + 2, lc);
                bool done = c == fl.Count;
                Text.Draw($"{c}/{fl.Count}", pr.Right() - 4, pr.Y + 2, done ? Pal.Hex("4a9a4a") : on ? Pal.Paper : Pal.InkLight, 1, Align.Right);
                var rw = Items.BestiaryRewards.FirstOrDefault(x => x.Zone == p);
                if (rw != null && S.RewardReady(rw)) Ui.Icon(Art.Icons["excl"], pr.Right() - 34, pr.Y - 1);
            }
        }
        var body = new Rectangle(r.X + 128, r.Y + 31, r.Width - 136, r.Height - 37);
        if (pages[page] == "rewards") DrawRewards(body);
        else DrawPage(body, pages[page]);
    }

    void DrawPage(Rectangle body, string p)
    {
        var list = Fish(p);
        int cols = 6, cw = 50, ch = 36;
        sel = Math.Clamp(sel, 0, list.Count - 1);
        if (Input.Right) sel = Math.Min(list.Count - 1, sel + 1);
        if (Input.Left) sel = Math.Max(0, sel - 1);
        for (int i = 0; i < list.Count; i++)
        {
            var f = list[i];
            bool known = S.P.Journal.ContainsKey(f.Id);
            var cr = new Rectangle(body.X + (i % cols) * (cw + 3), body.Y + (i / cols) * (ch + 3), cw, ch);
            bool on = i == sel;
            Ui.RRect(cr.Inflate(1), on ? Pal.Hull : Pal.Outline);
            if (on) Ui.Frame(cr.Inflate(2), Pal.Hull);
            Ui.RRect(cr, known ? Pal.PaperLight : Pal.PaperDark);
            Raylib.DrawRectangle((int)cr.X + 2, (int)cr.Y + 2, 4, 4, Pal.Rarity(f.Rarity));
            if (known && f.Rarity is "Mythic" or "Exotic" or "Secret") Ui.Frame(cr.Inflate(-1), Pal.A(Pal.Rarity(f.Rarity), 0.5f + 0.3f * MathF.Sin(T * 4)));
            FishArt.Draw(f.Id, null, new Rectangle((int)cr.CX() - 24, cr.Y + 2, 48, 32), !known);
            if (Input.Hover(cr)) Ui.Tooltip(known ? $"{f.Name} ({f.Rarity})" : $"??? ({f.Rarity})");
            if (Ui.Area(cr, false)) sel = i;
        }
        // detail
        var fd = list[sel];
        bool k = S.P.Journal.ContainsKey(fd.Id);
        int rowsUsed = (list.Count + cols - 1) / cols;
        float y = body.Y + rowsUsed * (ch + 3) + 4;
        var dr = new Rectangle(body.X, y, body.Width, body.Bottom() - y - (p == "junk" ? 0 : 22));
        Ui.Panel(dr, Style.Inset, false);
        float x = dr.X + 6;
        y = dr.Y + 5;
        var rc = Pal.Rarity(fd.Rarity);
        Text.Draw(k ? fd.Name : "???", x, y, Pal.OnPaper(rc));
        Text.Draw(fd.Rarity.ToUpper(), dr.Right() - 6, y, Pal.OnPaper(rc), 1, Align.Right);
        y += 12;
        if (k)
        {
            var j = S.P.Journal[fd.Id];
            y += Text.DrawWrapped(fd.Desc, x, y, (int)dr.Width - 12, Pal.InkLight, 11, 3);
            Text.Draw($"Caught {j.Count}   Best {Util.Kg(j.Best)}   Worth ~{fd.Value}c   Size {Util.Kg(fd.WMin)}-{Util.Kg(fd.WMax)}", x, y, Pal.Ink); y += 11;
            if (j.Muts.Count > 0) Text.Draw(Text.Fit("Mutations: " + string.Join(", ", j.Muts), (int)dr.Width - 12), x, y, Pal.Hex("8a5aa0"));
        }
        else
        {
            var hints = new List<string>();
            if (fd.Time == "night") hints.Add("bites at night");
            else if (fd.Time == "day") hints.Add("bites by day");
            if (fd.Zone == "legend") hints.Add($"a great shadow circles {Session.Legends.First(l => l.Id == fd.Id).Near}");
            if (fd.Weather != "") hints.Add($"only in {fd.Weather} weather");
            if (fd.Junk) hints.Add("found almost anywhere");
            if (!fd.Junk && fd.WMax > 20) hints.Add($"can weigh up to {fd.WMax:0} kg");
            Text.DrawWrapped("Hint: " + (hints.Count > 0 ? string.Join(", ", hints) : "keep fishing here!"), x, y, (int)dr.Width - 12, Pal.InkLight, 11, 3);
        }
        if (p == "junk") return;
        // page reward
        var rw = Items.BestiaryRewards.First(x2 => x2.Zone == p);
        var rr = new Rectangle(body.X, body.Bottom() - 18, body.Width, 16);
        bool claimed = S.P.Claimed.Contains(rw.Id), ready = S.RewardReady(rw);
        Ui.Icon(Art.Icons["trophy"], rr.X, rr.Y + 2);
        Text.Draw(Text.Fit($"Reward: {rw.Coins}c + {RewardName(rw.Item)}", (int)rr.Width - 80), rr.X + 15, rr.Y + 4, claimed ? Pal.InkLight : Pal.Ink);
        if (Input.Hover(rr)) Ui.Tooltip("Catch every fish on this page to claim it. Completing a page also gives +25% luck in this zone forever.");
        if (Ui.Button(new Rectangle(rr.Right() - 62, rr.Y + 1, 62, 13), claimed ? "Claimed" : ready ? "Claim!" : "Locked", ready, claimed, ready ? Pal.Accent : null))
            S.ClaimReward(rw);
    }

    public static string RewardName(string item)
    {
        var p = item.Split(':');
        return p[0] switch
        {
            "bait" => $"{p[2]}x {Items.BaitById[p[1]].Name}",
            "item" => $"{p[2]}x {Items.ItemById[p[1]].Name}",
            "rod" => Items.RodById[p[1]].Name,
            "hat" => Items.HatById[p[1]].Name,
            "bag" => "a free bag upgrade", "outfit" => Items.OutfitById[p[1]].Name, "boat" => Items.BoatById[p[1]].Name,
            _ => item,
        };
    }

    void DrawRewards(Rectangle body)
    {
        Text.Draw("Discover new species to earn milestone rewards!", body.X, body.Y, Pal.InkLight);
        float y = body.Y + 14;
        foreach (var rw in Items.BestiaryRewards.Where(x => x.Species > 0))
        {
            var rr = new Rectangle(body.X, y, body.Width, 26);
            bool claimed = S.P.Claimed.Contains(rw.Id), ready = S.RewardReady(rw);
            Ui.Panel(rr, claimed ? Style.Inset : Style.Paper, false);
            Ui.Icon(Art.Icons[claimed ? "check" : "trophy"], rr.X + 4, rr.Y + 7);
            Text.Draw(rw.Title, rr.X + 20, rr.Y + 4, Pal.Ink);
            bool secret = rw.Item.StartsWith("rod:") && !claimed;
            Text.Draw(Text.Fit($"{rw.Coins}c + {(secret ? "a secret rod!" : RewardName(rw.Item))}", 230), rr.X + 20, rr.Y + 14, Pal.InkLight);
            Ui.Bar(new Rectangle(rr.Right() - 150, rr.Y + 11, 70, 4), S.Species / (float)rw.Species, ready || claimed ? Pal.Green : Pal.Blue);
            Text.Draw($"{Math.Min(S.Species, rw.Species)}/{rw.Species}", rr.Right() - 76, rr.Y + 9, Pal.InkLight);
            if (Ui.Button(new Rectangle(rr.Right() - 44, rr.Y + 6, 40, 13), claimed ? "Done" : "Claim", ready, claimed, ready ? Pal.Accent : null))
                S.ClaimReward(rw);
            y += 28;
        }
    }
}

// =====================================================================================
public class QuestMenu : Menu
{
    public QuestMenu(Session s) : base(s) { }

    protected override void Draw(float dt)
    {
        var r = Ui.Panel(Big);
        Pics.Icon("quest", r.X + 20, r.Y + 16, 2);
        // how far the lighthouse story has come
        int story = S.P.QuestsDone.Count(q => Quests.ById[q].Main), all = Quests.All.Count(q => q.Main);
        Ui.Bar(new Rectangle(r.X + 40, r.Y + 14, 130, 5), story / (float)all, Pal.Gold);
        Pics.Icon("star", r.X + 178, r.Y + 16);
        if (Input.Hover(new Rectangle(r.X + 38, r.Y + 8, 150, 16))) Ui.Tooltip($"Story {story}/{all}");
        if (Ui.CloseButton(r) || Esc() || Input.QuestKey) { Close(); return; }
        int gnomes = S.P.Flags.Count(f => f.StartsWith("g_")), chests = S.P.Flags.Count(f => f.StartsWith("chest_"));
        int shards = Math.Min(4, S.P.Item("shard") + (S.P.QuestsDone.Contains("the_lighthouse") ? 4 : 0));
        float bx = r.X + 222;
        foreach (var (icon, n, of, tip) in new[] { ("shard", shards, 4, "Lens Shards"), (gnomes > 0 ? "gnome" : "question", gnomes, 6, gnomes > 0 ? "Garden gnomes" : "???"), ("chest", chests, S.W.Props.Count(q => q.Kind == "chest"), "Treasure chests") })
        {
            Pics.Icon(icon, bx, r.Y + 16); Text.Draw($"{n}/{of}", bx + 9, r.Y + 13, n >= of ? Pal.Hex("4a9a4a") : Pal.Ink);
            if (Input.Hover(new Rectangle(bx - 8, r.Y + 8, 50, 16))) Ui.Tooltip(tip);
            bx += 58;
        }
        var active = S.P.Quests.Keys.Select(k => Quests.ById[k]).OrderByDescending(q => S.QuestComplete(q)).ThenByDescending(q => q.Main).ToList();
        var offers = Quests.All.Where(S.QuestAvailable).ToList();
        var area = new Rectangle(r.X + 9, r.Y + 31, r.Width - 24, r.Height - 40);
        var today = S.P.Flag("intro") ? S.Today3() : new();
        float dh = today.Count > 0 ? 44 : 0;
        float ch = dh + active.Count * 47 + (offers.Count > 0 ? 8 + (offers.Count + 7) / 8 * 34 : 0);
        float y = area.Y - Ui.BeginScroll("quests", area, ch);
        // ---------------- today's three
        if (today.Count > 0)
        {
            float cw = (area.Width - 2 - 8) / 3f;
            for (int i = 0; i < today.Count; i++)
            {
                var (d, have, need, done) = today[i];
                var c = new Rectangle(area.X + i * (cw + 4), y, cw, 38);
                Ui.RRect(c, done ? Pal.Hex("d8ecc8") : Pal.Hex("f4e2b0"));
                Ui.Frame(c, done ? Pal.Hex("4a9a4a") : Pal.Hex("c89a40"));
                Raylib.DrawRectangle((int)c.X + 2, (int)c.Y + 2, (int)c.Width - 4, 1, Pal.A(Color.White, 120));
                Pics.Icon(d.Icon, c.X + 13, c.Y + 13, 1);
                string txt = string.Format(d.Text, Util.Coins(need));
                Text.Draw(Text.Fit(txt, (int)cw - 30), c.X + 24, c.Y + 6, done ? Pal.Hex("3a7a3a") : Pal.Ink);
                if (done) Pics.Icon("check", c.Right() - 10, c.Y + 26);
                else
                {
                    Ui.Bar(new Rectangle(c.X + 24, c.Y + 19, cw - 32, 3), have / (float)need, Pal.Gold);
                    Text.Draw(need > 1 ? $"{Util.Coins(Math.Max(0, have))}/{Util.Coins(need)}" : "", c.X + 24, c.Y + 26, Pal.InkLight);
                }
                Pics.Icon("coin", c.Right() - 12 - Text.Width(Util.Coins(Session.DailyCoins((int)S.P.Stat("daily_lv")))) - 4, c.Y + 29);
                if (!done) Text.Draw(Util.Coins(Session.DailyCoins((int)S.P.Stat("daily_lv"))), c.Right() - 6, c.Y + 26, Pal.InkLight, 1, Align.Right);
                if (Input.Hover(c) && Input.Hover(area)) Ui.Tooltip(done ? "Done! Back tomorrow for three more." : $"Daily: {txt}. Pays {Util.Coins(Session.DailyCoins((int)S.P.Stat("daily_lv")))}c. Finish all three for 3 Golden Flies.");
            }
            y += dh;
        }
        foreach (var q in active)
        {
            var c = new Rectangle(area.X, y, area.Width - 2, 43);
            bool tracked = S.P.TrackedQuest == q.Id, ready = S.QuestComplete(q), hov = Input.Hover(c) && Input.Hover(area);
            Ui.RRect(c, tracked ? Pal.PaperLight : Pal.PaperDark);
            Ui.Frame(c, tracked ? Pal.Hull : hov ? Pal.InkLight : Pal.Shade(Pal.PaperDark, 0.85f));
            Pics.Head(q.Giver, c.X + 16, c.Y + 16);
            if (q.Main) Pics.Icon("star", c.X + 16, c.Y + 33);
            Text.Draw(q.Title, c.X + 32, c.Y + 5, ready ? Pal.Hex("4a9a4a") : Pal.Ink);
            float x = c.X + 32;
            if (ready) { Pics.Icon("check", x + 6, c.Y + 28); Text.Draw("> " + Npcs.Name(q.Giver), x + 18, c.Y + 25, Pal.Hex("4a9a4a")); }
            else
                for (int i = 0; i < q.Objectives.Length; i++)
                {
                    var o = q.Objectives[i];
                    int have = S.ObjProgress(q, i);
                    Pics.Objective(o, x + 13, c.Y + 28);
                    if (have >= o.Count) Pics.Icon("check", x + 24, c.Y + 33);
                    if (Input.Hover(new Rectangle(x, c.Y + 17, 28, 22))) Ui.Tooltip(Quests.ObjectiveText(o));
                    x += 32 + Pics.Progress(o, have, x + 30, c.Y + 29, Pal.Ink) + 4;
                }
            float rw = (q.Coins > 0 ? 19 + Text.Width(q.Coins.ToString()) : 0) + (q.Xp > 0 ? 19 + Text.Width(q.Xp.ToString()) : 0) + q.Items.Length * 22;
            Pics.Rewards(q.Coins, q.Xp, q.Items, c.Right() - 26 - rw, c.Y + 30, Pal.InkLight);
            Pics.Icon("flag", c.Right() - 13, c.Y + 13, 1, tracked ? Color.White : new Color(255, 255, 255, 70));
            if (hov && Input.Clicked(c)) { S.P.TrackedQuest = q.Id; Snd.Play("click"); }
            y += 47;
        }
        if (active.Count == 0 && offers.Count == 0) Text.Draw("All done!", area.CX(), area.Y + 60, Pal.InkLight, 1, Align.Center);
        y += 8;
        for (int i = 0; i < offers.Count; i++)
        {
            var q = offers[i];
            var c = new Rectangle(area.X + i % 8 * 52, y + i / 8 * 34, 48, 30);
            Ui.RRect(c, Pal.PaperDark);
            Pics.Head(q.Giver, c.X + 16, c.CY()); Pics.Icon("excl", c.X + 34, c.CY() + (int)(MathF.Sin(T * 4 + i) * 1.5f));
            if (Input.Hover(c) && Input.Hover(area)) Ui.Tooltip($"{Npcs.Name(q.Giver)}: {q.Title}");
        }
        Ui.EndScroll("quests", area, ch);
    }
}

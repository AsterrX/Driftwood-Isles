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
            var pr = new Rectangle(r.X + 8, r.Y + 31 + i * 17, 112, 15);
            bool on = i == page;
            Ui.RRect(pr, on ? Pal.WoodDark : Pal.PaperDark);
            if (Ui.Area(pr, !on) && !on) { page = i; sel = 0; Snd.Play("page"); }
            string label = PageName(p);
            Color lc = on ? Pal.PaperLight : Pal.Ink;
            if (p == "rewards")
            {
                Text.Draw(label, pr.X + 4, pr.Y + 4, lc);
                if (S.RewardsReady > 0) Ui.Icon(Art.Icons["excl"], pr.Right() - 13, pr.Y + 2);
            }
            else
            {
                var fl = Fish(p);
                int c = fl.Count(f => S.P.Journal.ContainsKey(f.Id));
                Text.Draw(Text.Fit(label, 76), pr.X + 4, pr.Y + 4, lc);
                bool done = c == fl.Count;
                Text.Draw($"{c}/{fl.Count}", pr.Right() - 4, pr.Y + 4, done ? Pal.Hex("4a9a4a") : on ? Pal.Paper : Pal.InkLight, 1, Align.Right);
                var rw = Items.BestiaryRewards.FirstOrDefault(x => x.Zone == p);
                if (rw != null && S.RewardReady(rw)) Ui.Icon(Art.Icons["excl"], pr.Right() - 34, pr.Y + 2);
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
            Ui.RRect(cr.Inflate(1), on ? Pal.WoodDark : Pal.Outline);
            if (on) Ui.Frame(cr.Inflate(2), Pal.WoodDark);
            Ui.RRect(cr, known ? Pal.PaperLight : Pal.PaperDark);
            Raylib.DrawRectangle((int)cr.X + 2, (int)cr.Y + 2, 4, 4, Pal.Rarity(f.Rarity));
            var tex = known ? FishArt.Get(f.Id) : FishArt.Silhouette(f.Id);
            if (known && f.Rarity is "Mythic" or "Exotic" or "Secret") Ui.Frame(cr.Inflate(-1), Pal.A(Pal.Rarity(f.Rarity), 0.5f + 0.3f * MathF.Sin(T * 4)));
            Raylib.DrawTexturePro(tex, new Rectangle(0, 0, 24, 16), new Rectangle(cr.CX() - 24, cr.Y + 2, 48, 32), Vector2.Zero, 0, Color.White);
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
            Text.Draw(Text.Fit(fd.Desc, (int)dr.Width - 12), x, y, Pal.InkLight); y += 11;
            Text.Draw($"Caught {j.Count}   Best {Util.Kg(j.Best)}   Worth ~{fd.Value}c   Size {Util.Kg(fd.WMin)}-{Util.Kg(fd.WMax)}", x, y, Pal.Ink); y += 11;
            if (j.Muts.Count > 0) Text.Draw(Text.Fit("Mutations: " + string.Join(", ", j.Muts), (int)dr.Width - 12), x, y, Pal.Hex("8a5aa0"));
        }
        else
        {
            var hints = new List<string>();
            if (fd.Time == "night") hints.Add("bites at night");
            else if (fd.Time == "day") hints.Add("bites by day");
            if (fd.Weather != "") hints.Add($"only in {fd.Weather} weather");
            if (fd.Junk) hints.Add("found almost anywhere");
            if (!fd.Junk && fd.WMax > 20) hints.Add($"can weigh up to {fd.WMax:0} kg");
            Text.Draw(Text.Fit("Hint: " + (hints.Count > 0 ? string.Join(", ", hints) : "keep fishing here!"), (int)dr.Width - 12), x, y, Pal.InkLight);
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
            "bag" => "a free bag upgrade",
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
public class MapMenu : Menu
{
    Vector2 off;
    bool init, dragging;
    Vector2 dragStart, offStart;

    public MapMenu(Session s) : base(s) { }

    protected override void Draw(float dt)
    {
        var r = Ui.Panel(Big);
        Ui.Title(r, "MAP OF THE ISLES");
        if (Ui.CloseButton(r) || Esc() || Input.MapKey) { Close(); return; }
        var view = new Rectangle(r.X + 8, r.Y + 30, r.Width - 16, r.Height - 50);
        var tex = S.W.MapFor(S.P);
        float mw = tex.Width, mh = tex.Height;
        if (!init)
        {
            init = true;
            off = new Vector2(S.Pl.X / 8 - view.Width / 2, S.Pl.Y / 8 - view.Height / 2);
        }
        // pan
        if (Input.Hover(view) && Input.Click) { dragging = true; dragStart = Input.Mouse; offStart = off; Input.ClickConsumed = true; }
        if (!Input.MouseDown) dragging = false;
        if (dragging) off = offStart - (Input.Mouse - dragStart);
        if (Input.Hover(view) && Input.Wheel != 0) off.Y -= Input.Wheel * 24;
        float pan = 160 * dt;
        if (Input.Down(KeyboardKey.W, KeyboardKey.Up)) off.Y -= pan;
        if (Input.Down(KeyboardKey.S, KeyboardKey.Down)) off.Y += pan;
        if (Input.Down(KeyboardKey.A, KeyboardKey.Left)) off.X -= pan;
        if (Input.Down(KeyboardKey.D, KeyboardKey.Right)) off.X += pan;
        off.X = Math.Clamp(off.X, 0, Math.Max(0, mw - view.Width));
        off.Y = Math.Clamp(off.Y, 0, Math.Max(0, mh - view.Height));
        float ox = view.X - off.X, oy = view.Y - off.Y;
        if (mw < view.Width) ox = view.X + (view.Width - mw) / 2;
        Raylib.BeginScissorMode((int)view.X, (int)view.Y, (int)view.Width, (int)view.Height);
        Raylib.DrawRectangleRec(view, Pal.Hex("1a3a68"));
        Raylib.DrawTexture(tex, (int)ox, (int)oy, Color.White);
        Vector2 M(float wx, float wy) => new(ox + wx / 8, oy + wy / 8);
        // fog over undiscovered islands
        foreach (var isl in World.Islands)
        {
            if (S.P.Visited.Contains(isl.Id) || isl.Id == "willow" || World.Secret(isl.Id)) continue;
            var c = M(isl.Cx * 16, isl.Cy * 16);
            Raylib.DrawEllipse((int)c.X, (int)c.Y, isl.Rx * 2 + 4, isl.Ry * 2 + 4, new Color(26, 40, 70, 235));
            Text.DrawOutlined("???", c.X, c.Y - 4, Pal.Paper, Pal.Outline, 1, Align.Center);
        }
        // trench label
        var tr = M(World.Trench.cx * 16, World.Trench.cy * 16);
        Text.DrawOutlined("Abyss Trench", tr.X, tr.Y - 4, Pal.Hex("a090e0"), Pal.Outline, 1, Align.Center);
        foreach (var isl in World.Islands)
        {
            if (!S.P.Visited.Contains(isl.Id) && isl.Id != "willow") continue;
            var c = isl.Id == "coral" ? M(isl.Cx * 16, (isl.Cy + isl.Ry + 5.5f) * 16) : M(isl.Cx * 16, (isl.Cy - isl.Ry - 1.5f) * 16);
            Text.DrawOutlined(isl.Name, c.X, c.Y - 8, Pal.White, Pal.Outline, 1, Align.Center);
        }
        foreach (var d in S.W.Docks)
        {
            if (!S.P.Visited.Contains(d.Region) && d.Region != "willow") continue;
            var c = M(d.PostPos.X, d.PostPos.Y);
            Ui.Icon(Art.Icons["anchor"], c.X - 6, c.Y - 6);
        }
        foreach (var h in S.Hotspots)
        {
            string near = S.W.NearestRegion(h.X, h.Y);
            if (World.Secret(near) && !S.P.Visited.Contains(near)) continue;   // don't give secret islets away
            var c = M(h.X, h.Y);
            Raylib.DrawCircle((int)c.X, (int)c.Y, 2, Pal.Gold);
        }
        foreach (var n in S.W.Npcs)
        {
            if (!n.Visible) continue;
            string reg = S.W.RegionAt((int)(n.X / 16), (int)(n.Y / 16));
            if (!S.P.Visited.Contains(reg) && reg != "willow") continue;
            var c = M(n.X, n.Y);
            bool quest = Quests.All.Any(q => q.Giver == n.Key && (S.QuestAvailable(q) || (S.P.Quests.ContainsKey(q.Id) && S.QuestComplete(q))));
            Raylib.DrawRectangle((int)c.X - 1, (int)c.Y - 1, 3, 3, Pal.Hex("e65060"));
            if (quest) Text.DrawOutlined("!", c.X, c.Y - 12, Pal.Gold, Pal.Outline, 1, Align.Center);
        }
        if (S.P.Flag("lighthouse_lit"))
        {
            var c = M(S.W.LighthouseTop.X, S.W.LighthouseTop.Y);
            Raylib.DrawCircle((int)c.X, (int)c.Y + 8, 4 + MathF.Sin(T * 4), Pal.A(Pal.Gold, 160));
        }
        if (!S.InBoat)
        {
            var bc = M(S.Boat.X, S.Boat.Y);
            Ui.Icon(Art.Icons["boat"], bc.X - 6, bc.Y - 6);
        }
        var pc = M(S.Pl.X, S.Pl.Y);
        if (((int)(T * 3)) % 2 == 0 || true)
        {
            Raylib.DrawCircle((int)pc.X, (int)pc.Y, 4, Pal.Outline);
            Raylib.DrawCircle((int)pc.X, (int)pc.Y, 3, ((int)(T * 3)) % 2 == 0 ? Color.White : Pal.Gold);
        }
        Raylib.EndScissorMode();
        Ui.Frame(view.Inflate(1), Pal.Outline);
        // legend
        float lx = r.X + 10, ly = r.Bottom() - 16;
        Raylib.DrawCircle((int)lx + 3, (int)ly + 4, 3, Color.White); Text.Draw("You", lx + 9, ly, Pal.Ink); lx += 36;
        Raylib.DrawRectangle((int)lx, (int)ly + 2, 3, 3, Pal.Hex("e65060")); Text.Draw("People", lx + 7, ly, Pal.Ink); lx += 50;
        Ui.Icon(Art.Icons["anchor"], lx - 2, ly - 2); Text.Draw("Docks", lx + 12, ly, Pal.Ink); lx += 48;
        Ui.Icon(Art.Icons["boat"], lx - 2, ly - 2); Text.Draw("Your boat", lx + 12, ly, Pal.Ink); lx += 66;
        Raylib.DrawCircle((int)lx + 2, (int)ly + 4, 2, Pal.Gold); Text.Draw("Hotspots", lx + 8, ly, Pal.Ink);
        Text.Draw("DRAG / WASD TO PAN", r.Right() - 10, ly, Pal.InkLight, 1, Align.Right);
    }
}

// =====================================================================================
public class QuestMenu : Menu
{
    string sel;
    public QuestMenu(Session s) : base(s) { sel = s.P.TrackedQuest; }

    protected override void Draw(float dt)
    {
        var r = Ui.Panel(Big);
        Ui.Title(r, "QUESTS");
        if (Ui.CloseButton(r) || Esc() || Input.QuestKey) { Close(); return; }
        var active = S.P.Quests.Keys.Select(k => Quests.ById[k]).OrderByDescending(q => q.Main).ToList();
        var available = Quests.All.Where(q => S.QuestAvailable(q)).ToList();
        if (sel == null || !S.P.Quests.ContainsKey(sel)) sel = active.FirstOrDefault()?.Id;
        var la = new Rectangle(r.X + 8, r.Y + 31, 168, r.Height - 64);
        float y = la.Y;
        Text.Draw("ACTIVE", la.X, y, Pal.InkLight); y += 11;
        if (active.Count == 0) { Text.Draw("No active quests.", la.X + 4, y, Pal.InkLight); y += 12; }
        foreach (var q in active)
        {
            var rr = new Rectangle(la.X, y, la.Width, 15);
            bool on = q.Id == sel;
            if (on) Ui.RRect(rr, Pal.PaperDark);
            if (Ui.Area(rr, !on)) sel = q.Id;
            Ui.Icon(Art.Icons[S.QuestComplete(q) ? "check" : q.Main ? "star" : "quest"], rr.X + 1, rr.Y + 1);
            Text.Draw(Text.Fit(q.Title, 132), rr.X + 16, rr.Y + 4, Pal.Ink);
            if (S.P.TrackedQuest == q.Id) Text.Draw("<", rr.Right() - 6, rr.Y + 4, Pal.Hex("b07818"));
            y += 16;
        }
        y += 4;
        Text.Draw("NEW QUESTS AVAILABLE", la.X, y, Pal.InkLight); y += 11;
        foreach (var q in available.Take(5))
        {
            Ui.Icon(Art.Icons["excl"], la.X, y - 1);
            Text.Draw(Text.Fit($"{q.Title} ({Npcs.Name(q.Giver)})", 152), la.X + 14, y + 1, Pal.InkLight);
            y += 12;
        }
        if (available.Count == 0) { Text.Draw("Talk to people with a '!'", la.X + 4, y, Pal.InkLight); }
        // detail
        var d = new Rectangle(r.X + 186, r.Y + 31, r.Width - 194, r.Height - 64);
        Ui.Panel(d, Style.Inset, false);
        if (sel != null)
        {
            var q = Quests.ById[sel];
            float dy = d.Y + 6, dx = d.X + 8, w = d.Width - 16;
            Text.Draw(q.Title, dx, dy, Pal.Ink, 1); dy += 11;
            Text.Draw((q.Main ? "MAIN STORY  -  " : "SIDE QUEST  -  ") + "from " + Npcs.Name(q.Giver), dx, dy, q.Main ? Pal.Hex("b07818") : Pal.InkLight); dy += 14;
            dy += Text.DrawWrapped(q.Summary, dx, dy, (int)w, Pal.Ink) + 4;
            for (int i = 0; i < q.Objectives.Length; i++)
            {
                var o = q.Objectives[i];
                int have = S.ObjProgress(q, i);
                bool done = have >= o.Count;
                Ui.Icon(Art.Icons[done ? "check" : "fish"], dx, dy - 2);
                string prog = o.Type is "catch_heavy" or "talk" or "buy_rod" ? "" : $"  {have}/{o.Count}";
                Text.Draw(Text.Fit(Quests.ObjectiveText(o) + prog, (int)w - 16), dx + 15, dy, done ? Pal.Hex("4a9a4a") : Pal.Ink);
                dy += 13;
            }
            dy += 4;
            var rewards = new List<string>();
            if (q.Coins > 0) rewards.Add($"{q.Coins}c");
            if (q.Xp > 0) rewards.Add($"{q.Xp} XP");
            foreach (var it in q.Items) rewards.Add(it.StartsWith("item:shard") ? "a Lens Shard" : BestiaryMenu.RewardName(it));
            dy += Text.DrawWrapped("Rewards: " + string.Join(", ", rewards), dx, dy, (int)w, Pal.InkLight);
            if (S.QuestComplete(q)) Text.Draw($"Ready! Return to {Npcs.Name(q.Giver)}.", dx, dy + 4, Pal.Hex("4a9a4a"));
            if (Ui.Button(new Rectangle(d.Right() - 88, d.Bottom() - 19, 80, 13), S.P.TrackedQuest == sel ? "Tracking" : "Track", S.P.TrackedQuest != sel, S.P.TrackedQuest == sel))
                S.P.TrackedQuest = sel;
        }
        // collectibles
        int gnomes = S.P.Flags.Count(f => f.StartsWith("g_"));
        int shards = S.P.Item("shard") + (S.P.QuestsDone.Contains("the_lighthouse") ? 4 : 0);
        int chests = S.P.Flags.Count(f => f.StartsWith("chest_"));
        float by = r.Bottom() - 26;
        Ui.Icon(Art.Icons["shard"], r.X + 10, by); Text.Draw($"Lens shards {Math.Min(4, shards)}/4", r.X + 24, by + 2, Pal.Ink);
        Ui.Icon(Art.Icons[gnomes > 0 ? "gnome" : "question"], r.X + 130, by); Text.Draw(gnomes > 0 ? $"Gnomes {gnomes}/6" : "??? 0/6", r.X + 144, by + 2, Pal.Ink);
        Ui.Icon(Art.Icons["chest"], r.X + 230, by); Text.Draw($"Treasure chests {chests}/7", r.X + 244, by + 2, Pal.Ink);
        Text.Draw($"Main story: {S.P.QuestsDone.Count(q => Quests.ById[q].Main)}/{Quests.All.Count(q => q.Main)}", r.Right() - 10, by + 2, Pal.InkLight, 1, Align.Right);
    }
}

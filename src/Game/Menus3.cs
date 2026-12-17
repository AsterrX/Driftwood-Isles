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
            Ui.RRect(pr, on ? Pal.WoodDark : Pal.PaperDark);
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
            Ui.RRect(cr.Inflate(1), on ? Pal.WoodDark : Pal.Outline);
            if (on) Ui.Frame(cr.Inflate(2), Pal.WoodDark);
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
public class MapMenu : Menu
{
    Vector2 off;
    bool init, dragging;
    Vector2 dragStart, offStart;

    public MapMenu(Session s) : base(s) { }
    static string SealColor(string kind) => kind switch { "current" => "8ae0f0", "mist" => "f0d0dc", "ice" => "d8f0ff", "ghost" => "80c8a8", "ash" => "a05038", "star" => "b090f0", "maelstrom" => "5a50a0", _ => "50c0d0" };

    protected override void Draw(float dt)
    {
        var r = Ui.Panel(Big);
        Ui.Title(r, "MAP OF THE ISLES");
        if (Ui.CloseButton(r) || Esc() || Input.MapKey) { Close(); return; }
        var view = new Rectangle(r.X + 8, r.Y + 30, r.Width - 16, r.Height - 38);
        var tex = S.W.MapFor(S.P);
        float mw = tex.Width, mh = tex.Height;
        if (!init)
        {
            init = true;
            var at = S.W.Surface(S.Pl.X, S.Pl.Y);
            off = new Vector2(at.X / 8 - view.Width / 2, at.Y / 8 - view.Height / 2);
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
            var b = S.W.LandBox(isl.Id);
            c = M(b.X + b.Width / 2, b.Y + b.Height / 2);
            for (int i = 0; i < 4; i++) Raylib.DrawEllipse((int)c.X, (int)c.Y, b.Width / 16 * 1.3f + 10 - i * 3, b.Height / 16 * 1.3f + 10 - i * 3, new Color(26, 40, 70, i == 3 ? 255 : 90));
            if (World.SealById.TryGetValue(isl.Id, out var sq) && !S.IsOpen(sq)) continue;
            Text.DrawOutlined("???", c.X, c.Y - 4, Pal.Paper, Pal.Outline, 1, Align.Center);
        }
        // the closed seas: a ring of weather, a lock, and who might know how to open it
        foreach (var q in World.Seals)
        {
            if (S.IsOpen(q)) continue;
            var c = M(q.Cx, q.Cy); float rx = q.Rx / 8, ry = q.Ry / 8; var col = Pal.Hex(SealColor(q.Kind));
            for (int i = 0; i < 34; i++)
            {
                float a = i * MathF.PI * 2 / 34 + T * 0.12f, wob = 1 + 0.06f * MathF.Sin(i * 2.3f + T * 1.3f);
                Raylib.DrawCircle((int)(c.X + MathF.Cos(a) * rx * wob), (int)(c.Y + MathF.Sin(a) * ry * wob), 5 + i % 3, Pal.A(col, i % 2 == 0 ? 150 : 100));
            }
            bool next = World.Seals.First(z => !S.IsOpen(z)) == q;
            Pics.Icon("lock", c.X, c.Y - 4, next ? 2 : 1);
            if (next) { Pics.Head(q.Helper, c.X + 20, c.Y - 2); Pics.Icon("excl", c.X + 30, c.Y - 12 + (int)(MathF.Sin(T * 4) * 1.5f)); }
            if (Input.Hover(new Rectangle(c.X - rx, c.Y - ry, rx * 2, ry * 2)) && Input.Hover(view)) Ui.Tooltip(next ? $"Closed by wild weather. Help {Npcs.Name(q.Helper)}!" : "Closed by wild weather");
        }
        foreach (var l in Session.Legends)
        {
            if (!S.P.Flag("seen_" + l.Id) && !S.LegendBeaten(l.Id)) continue;
            var c = M(l.X, l.Y); bool up = S.LegendAwake(l);
            Raylib.DrawCircle((int)c.X, (int)c.Y, 9, Pal.Outline); Raylib.DrawCircle((int)c.X, (int)c.Y, 8, Pal.Hex(up ? "e8b83a" : "5a6478"));
            FishArt.Draw(l.Id, null, new Rectangle((int)c.X - 12, (int)c.Y - 8, 24, 16), !up);
            if (Input.Hover(new Rectangle(c.X - 9, c.Y - 9, 18, 18)) && Input.Hover(view)) Ui.Tooltip(l.Fish.Name + (up ? "" : $"   back on day {S.P.Stat("rest_" + l.Id)}"));
        }
        if (S.MapTarget() is var (xx, xy)) Pics.Icon("treasure", M(xx * 16 + 8, xy * 16 + 8).X, M(xx * 16 + 8, xy * 16 + 8).Y + (int)(MathF.Sin(T * 4) * 1.5f));
        // trench label
        var tr = M(World.Trench.cx * 16, World.Trench.cy * 16);
        if (S.IsOpen("trench")) Text.DrawOutlined("Abyss Trench", tr.X, tr.Y - 4, Pal.Hex("a090e0"), Pal.Outline, 1, Align.Center);
        foreach (var isl in World.Islands)
        {
            if (!S.P.Visited.Contains(isl.Id) && isl.Id != "willow") continue;
            var c = isl.Id == "coral" ? M(isl.Cx * 16, S.W.LandBox(isl.Id).Bottom() + 60) : M(isl.Cx * 16, S.W.LandBox(isl.Id).Y - 12);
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
            if (n.Villager) continue;
            Pics.Head(n.Key, c.X, c.Y - 2);
            if (quest) Pics.Icon("excl", c.X + 7, c.Y - 11 + (int)(MathF.Sin(T * 4) * 1.5f));
            if (Input.Hover(new Rectangle(c.X - 8, c.Y - 9, 16, 14)) && Input.Hover(view)) Ui.Tooltip(n.Name);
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
        var here = S.W.Surface(S.Pl.X, S.Pl.Y);
        var pc = M(here.X, here.Y);
        if (((int)(T * 3)) % 2 == 0 || true)
        {
            Raylib.DrawCircle((int)pc.X, (int)pc.Y, 4, Pal.Outline);
            Raylib.DrawCircle((int)pc.X, (int)pc.Y, 3, ((int)(T * 3)) % 2 == 0 ? Color.White : Pal.Gold);
        }
        // the boat races, and the way to your quest
        foreach (var co in S.Courses)
            if (S.P.Visited.Contains(co.Id) || co.Id == "willow")
            {
                var c = M(co.Gates[0].X, co.Gates[0].Y);
                Pics.Icon("flag", c.X, c.Y);
                if (Input.Hover(new Rectangle(c.X - 6, c.Y - 6, 12, 12))) Ui.Tooltip("Boat race");
            }
        foreach (var f in S.Here)
        {
            var at = S.W.Surface(f.Puppet.Pl.X, f.Puppet.Pl.Y); var c = M(at.X, at.Y);
            Raylib.DrawCircle((int)c.X, (int)c.Y, 9, Pal.Outline); Raylib.DrawCircle((int)c.X, (int)c.Y, 8, Hud.FriendColor(f));
            Pics.Head(f.Hello.Look, c.X, c.Y);
            if (Input.Hover(new Rectangle(c.X - 9, c.Y - 9, 18, 18)) && Input.Hover(view)) Ui.Tooltip(f.Name);
        }
        if (S.GoalSpot() is Vector2 goal)
        {
            var g = S.W.Surface(goal.X, goal.Y); var c = M(g.X, g.Y);
            float k = T % 1; Raylib.DrawCircleLines((int)c.X, (int)c.Y, 5 + k * 8, Pal.A(Pal.Gold, 1 - k)); Raylib.DrawCircleLines((int)c.X, (int)c.Y, 6 + k * 8, Pal.A(Pal.Gold, 1 - k));
        }
        Raylib.EndScissorMode();
        Ui.Frame(view.Inflate(1), Pal.Outline);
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
        float ch = active.Count * 47 + (offers.Count > 0 ? 8 + (offers.Count + 7) / 8 * 34 : 0);
        float y = area.Y - Ui.BeginScroll("quests", area, ch);
        foreach (var q in active)
        {
            var c = new Rectangle(area.X, y, area.Width - 2, 43);
            bool tracked = S.P.TrackedQuest == q.Id, ready = S.QuestComplete(q), hov = Input.Hover(c) && Input.Hover(area);
            Ui.RRect(c, tracked ? Pal.PaperLight : Pal.PaperDark);
            Ui.Frame(c, tracked ? Pal.WoodDark : hov ? Pal.InkLight : Pal.Shade(Pal.PaperDark, 0.85f));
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

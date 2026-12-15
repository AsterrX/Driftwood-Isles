using System.Numerics;
using Raylib_cs;

namespace Driftwood;

public static class Hud
{
    const int SlotW = 22, Gap = 2, Slots = 10;
    static int HotbarX => (Game.VW - (Slots * SlotW + (Slots - 1) * Gap)) / 2;
    static int HotbarY => Game.VH - 27;
    static int HotbarRight => HotbarX + Slots * (SlotW + Gap) - Gap;
    // dragging a slot: press, move, release over another slot to swap them
    static int dragFrom = -1;
    static bool dragMoved;
    static Vector2 dragStart;
    public static bool Dragging => dragFrom >= 0;
    static int lastSel = -1;
    static float nameT;

    static readonly (string icon, string name, string key)[] MenuButtons =
    {
        ("bag", "Bag", ""), ("book", "Bestiary", ""), ("map", "Map", ""), ("quest", "Quests", ""),
    };

    public static Rectangle SlotRect(int i) => new(HotbarX + i * (SlotW + Gap), HotbarY, SlotW, SlotW);
    static Rectangle InfoRect => new(Game.VW - 138, 39, 134, 38);
    static int MenuIndex(string e) => e switch { "menu:bag" => 0, "menu:bestiary" => 1, "menu:map" => 2, _ => 3 };

    static string MenuKeyLabel(int i) => Input.KeyName(i switch { 0 => Game.Settings.KeyBag, 1 => Game.Settings.KeyBestiary, 2 => Game.Settings.KeyMap, _ => Game.Settings.KeyQuests });

    public static bool OverUi(Vector2 m)
    {
        var bar = new Rectangle(HotbarX - 4, HotbarY - 6, HotbarRight - HotbarX + 8, SlotW + 10);
        return Raylib.CheckCollisionPointRec(m, bar) || Raylib.CheckCollisionPointRec(m, InfoRect.Inflate(3))
            || m.Y < 40 && (m.X < 130 || m.X > Game.VW - 130);
    }

    public static string EntryName(Session s, string e)
    {
        if (string.IsNullOrEmpty(e)) return "Empty slot";
        if (e.StartsWith("rod:"))
        {
            var r = Items.RodById[e[4..]];
            return s.P.Enchants.TryGetValue(r.Id, out var en) ? $"{Items.EnchantById[en].Name} {r.Name}" : r.Name;
        }
        if (e.StartsWith("fish:") && int.TryParse(e[5..], out int uid))
        {
            var f = s.P.Bag.FirstOrDefault(x => x.Uid == uid);
            return f == null ? "" : $"{(f.Mut != null ? f.Mut + " " : "")}{FishData.ById[f.Fid].Name} ({Util.Kg(f.W)})";
        }
        if (e.StartsWith("item:")) return $"{Items.ItemById[e[5..]].Name} x{s.P.Item(e[5..])}";
        if (e.StartsWith("menu:"))
        {
            int mi = MenuIndex(e);
            string kn = MenuKeyLabel(mi);
            return MenuButtons[mi].name + (kn != "" ? $"  [{kn}]" : "");
        }
        return e;
    }

    public static void Draw(Session s)
    {
        var P = s.P;
        // ---------------- coins & level
        Ui.Panel(new Rectangle(4, 4, 122, 31));
        Ui.Icon(Art.Icons["coin"], 8, 7);
        Text.Draw(Util.Coins(P.Coins), 23, 9, Pal.Ink);
        Text.Draw($"LV {P.Level}", 9, 21, Pal.Ink);
        Ui.Bar(new Rectangle(42, 23, 78, 4), P.Xp / (float)FishData.XpToNext(P.Level), Pal.Hex("7aa8c8"));

        // ---------------- clock & weather
        int h = (int)P.Clock, m = (int)((P.Clock - h) * 60) / 10 * 10;
        var cr = Ui.Panel(new Rectangle(Game.VW - 106, 4, 102, 31));
        Ui.Icon(Art.Icons[s.IsNight ? "moon" : "sun"], cr.X + 4, cr.Y + 3);
        Text.Draw($"{h:00}:{m:00}", cr.X + 19, cr.Y + 5, Pal.Ink);
        string wi = P.Weather switch { "cloudy" => "cloud", "rain" => "rain", "fog" => "fog", "starfall" => "starfall", _ => null };
        if (wi != null) Ui.Icon(Art.Icons[wi], cr.Right() - 17, cr.Y + 3);
        Text.Draw($"DAY {P.Day}  {P.Weather.ToUpper()}", cr.X + 5, cr.Y + 18, Pal.InkLight);
        float bx = cr.X - 16;
        if (P.LuckHours > 0) { Ui.Icon(Art.Icons["tea"], bx, cr.Y + 2); if (Input.Hover(new Rectangle(bx, cr.Y + 2, 12, 12))) Ui.Tooltip($"Lucky Tea: +50% luck ({P.LuckHours:0.0}h left)"); bx -= 14; }
        if (P.CoffeeHours > 0) { Ui.Icon(Art.Icons["coffee"], bx, cr.Y + 2); if (Input.Hover(new Rectangle(bx, cr.Y + 2, 12, 12))) Ui.Tooltip($"Sea Salt Coffee: faster walking & bites ({P.CoffeeHours:0.0}h left)"); }

        // ---------------- quest tracker & derby
        float ty = 40;
        var (title, line, ready) = s.Tracker();
        if (title != null)
        {
            int w = Math.Min(Math.Max(Text.Width(title), Text.Width(line)) + 22, 210);
            var qr = new Rectangle(4, ty, w, 25);
            Ui.Panel(qr, Style.Dark, false);
            Ui.Icon(Art.Icons[ready ? "check" : "star"], qr.X + 3, qr.Y + 2);
            Text.Draw(Text.Fit(title, w - 20), qr.X + 17, qr.Y + 3, Pal.Hex("f0dca0"));
            Text.Draw(Text.Fit(line, w - 8), qr.X + 5, qr.Y + 14, ready ? Pal.Hex("a8e0a0") : Pal.White);
            ty += 29;
        }
        if (s.DerbyOn)
        {
            var dr = new Rectangle(4, ty, 120, 25);
            Ui.Panel(dr, Style.Dark, false);
            int sec = (int)Math.Ceiling(s.DerbyT);
            Ui.Icon(Art.Icons["clock"], dr.X + 3, dr.Y + 2);
            Text.Draw($"DERBY  {sec / 60}:{sec % 60:00}", dr.X + 17, dr.Y + 3, sec < 30 ? Pal.Hex("ff9a8a") : Pal.Hex("f0dca0"));
            int goal = Quests.ById["fishing_derby"].Objectives[0].Count;
            Ui.Bar(new Rectangle(dr.X + 5, dr.Y + 16, 52, 4), s.DerbyKg / goal, Pal.Hex("7ab87a"));
            Text.Draw($"{s.DerbyKg:0.0}/{goal}kg", dr.Right() - 4, dr.Y + 14, Pal.White, 1, Align.Right);
        }

        DrawHotbar(s);

        // ---------------- rod, enchant & bait
        var ir = Ui.Panel(InfoRect);
        Text.Draw(Text.Fit(s.Rod.Name, 76), ir.X + 5, ir.Y + 4, Pal.Ink);
        Text.Draw(s.MaxKg >= 99999 ? "ANY KG" : $"{s.MaxKg:0} KG", ir.Right() - 5, ir.Y + 4, Pal.InkLight, 1, Align.Right);
        var en = s.Enchant;
        if (en != null)
        {
            Raylib.DrawRectangle((int)ir.X + 6, (int)ir.Y + 16, 4, 4, Pal.Hex(en.Color));
            Text.Draw(en.Name, ir.X + 14, ir.Y + 14, Pal.Shade(Pal.Hex(en.Color), 0.7f));
        }
        else Text.Draw("No enchant", ir.X + 6, ir.Y + 14, Pal.A(Pal.InkLight, 160));
        Ui.Icon(Art.Icons["worm"], ir.X + 3, ir.Y + 23);
        var bait = s.Bait;
        Text.Draw(bait != null ? Text.Fit($"{bait.Name} x{P.Baits[bait.Id]}", 92) : "No bait", ir.X + 17, ir.Y + 25, bait != null ? Pal.Ink : Pal.InkLight);
        Ui.KeyCap("Q", ir.Right() - 16, ir.Y + 24);
        if (Input.Hover(ir)) Ui.Tooltip((s.Rod.Ability != null ? $"{s.Rod.Name}: {s.Rod.AbilityDesc}" : s.Rod.Desc) + (en != null ? $"  Enchant {en.Name}: {en.Desc}" : ""));
        if (Input.Clicked(new Rectangle(ir.Right() - 18, ir.Y + 22, 16, 14))) s.CycleBait();

        DrawPrompt(s);
        DrawBanner(s);
        DrawToasts(s);
        if (s.Result != null) DrawResult(s);
    }

    static void DrawHotbar(Session s)
    {
        var P = s.P;
        if (P.HotbarSel != lastSel) { lastSel = P.HotbarSel; nameT = 2f; }
        nameT = Math.Max(0, nameT - Raylib.GetFrameTime());
        bool active = s.Menu == null && s.Result == null;
        if (!active) { dragFrom = -1; dragMoved = false; }
        for (int i = 0; i < Slots; i++)
        {
            var sr = SlotRect(i);
            bool sel = i == P.HotbarSel;
            if (sel) sr = sr.Move(0, -2);
            bool hov = Input.Hover(sr);
            Ui.RRect(sr.Inflate(1), sel ? Pal.WoodDark : Pal.Outline);
            Ui.RRect(sr, sel ? Pal.PaperLight : hov ? Pal.Mix(Pal.Paper, Color.White, 0.25f) : Pal.Paper);
            if (!sel) Ui.RRect(sr.Inflate(-2), Pal.PaperDark);
            else { Ui.Frame(sr.Inflate(1), Pal.WoodDark); Raylib.DrawRectangle((int)sr.X + 3, (int)sr.Bottom() + 1, (int)sr.Width - 6, 1, Pal.WoodDark); }
            string e = P.Hotbar[i];
            if (!(dragFrom == i && dragMoved)) DrawEntry(s, e, sr);
            Text.Draw(((i + 1) % 10).ToString(), sr.X + 2, sr.Y + 1, e == "" ? Pal.A(Pal.InkLight, 150) : Pal.InkLight);
            if (hov)
            {
                if (!dragMoved) Ui.Tooltip(EntryName(s, e) + (e == "" ? "  (add things from your Bag)" : "  (drag: move, right-click: remove)"));
                if (Input.Click && active) { Input.ClickConsumed = true; dragFrom = i; dragStart = Input.Mouse; dragMoved = false; }
                if (Input.RClick && e != "" && active && !Dragging) s.RemoveFromHotbar(e);
            }
        }
        if (Dragging) UpdateDrag(s);
        if (nameT > 0)
        {
            string nm = EntryName(s, s.SelEntry);
            float a = Math.Min(1, nameT * 2);
            Text.DrawOutlined(Text.Fit(nm, 220), Game.VW / 2, HotbarY - 14, Pal.A(Pal.White, a), Pal.Outline, 1, Align.Center);
        }
    }

    static void UpdateDrag(Session s)
    {
        string e = s.P.Hotbar[dragFrom];
        if (e != "" && Vector2.Distance(Input.Mouse, dragStart) > 4) dragMoved = true;
        if (Input.MouseDown)
        {
            if (!dragMoved) return;
            for (int i = 0; i < Slots; i++)
                if (i != dragFrom && Input.Hover(SlotRect(i).Inflate(1))) Ui.Frame(SlotRect(i).Inflate(2), Pal.Gold);
            var g = new Rectangle((int)Input.Mouse.X - SlotW / 2, (int)Input.Mouse.Y - SlotW / 2 - 3, SlotW, SlotW);
            Ui.Shadow(g);
            Ui.RRect(g.Inflate(1), Pal.WoodDark);
            Ui.RRect(g, Pal.PaperLight);
            DrawEntry(s, e, g);
            return;
        }
        // released: swap with the slot under the mouse; a plain click selects
        int from = dragFrom;
        bool moved = dragMoved;
        dragFrom = -1; dragMoved = false;
        if (!moved) { s.SelectSlot(from); return; }
        for (int i = 0; i < Slots; i++)
            if (Input.Hover(SlotRect(i).Inflate(1))) { s.SwapHotbar(from, i); return; }
    }

    /// <summary>Draws what's in a hotbar slot (the slot's background is drawn by the caller).</summary>
    public static void DrawEntry(Session s, string e, Rectangle sr)
    {
        var P = s.P;
        if (e.StartsWith("rod:"))
        {
            var rd = Items.RodById[e[4..]];
            bool ench = P.Enchants.ContainsKey(rd.Id);
            if (ench) Raylib.DrawLineEx(new Vector2(sr.X + 5, sr.Y + 17), new Vector2(sr.X + 17, sr.Y + 5), 4, Pal.A(Pal.Hex(Items.EnchantById[P.Enchants[rd.Id]].Color), 0.35f + 0.2f * MathF.Sin(s.Time * 3)));
            Raylib.DrawLineEx(new Vector2(sr.X + 5, sr.Y + 18), new Vector2(sr.X + 17, sr.Y + 5), 2, Pal.Outline);
            Raylib.DrawLineV(new Vector2(sr.X + 5, sr.Y + 17), new Vector2(sr.X + 17, sr.Y + 5), Pal.Hex(rd.Color));
            Raylib.DrawLineV(new Vector2(sr.X + 17, sr.Y + 5), new Vector2(sr.X + 18, sr.Y + 14), Pal.Hex(rd.LineA));
            Raylib.DrawCircle((int)sr.X + 8, (int)sr.Y + 15, 2, Pal.Hex("8a8a90"));
        }
        else if (e.StartsWith("fish:") && int.TryParse(e[5..], out int uid))
        {
            var f = P.Bag.FirstOrDefault(x => x.Uid == uid);
            if (f != null) Raylib.DrawTextureRec(FishArt.Get(f.Fid, f.Mut), new Rectangle(1, 0, 22, 16), new Vector2(sr.X, sr.Y + 3), Color.White);
        }
        else if (e.StartsWith("menu:"))
        {
            int mi = MenuIndex(e);
            Ui.RRect(sr.Inflate(-2), Pal.Mix(Pal.PaperDark, Pal.Hex("c8d4c0"), 0.4f));
            Ui.Icon(Art.Icons[MenuButtons[mi].icon], sr.X + 5, sr.Y + 6);
            string kl = MenuKeyLabel(mi);
            if (kl.Length <= 2) Text.Draw(kl, sr.Right() - 2, sr.Bottom() - 9, Pal.InkLight, 1, Align.Right);
            if ((mi == 1 && s.RewardsReady > 0) || (mi == 3 && P.Quests.Keys.Any(k => s.QuestComplete(Quests.ById[k])))) Badge(sr);
        }
        else if (e.StartsWith("item:"))
        {
            var it = Items.ItemById[e[5..]];
            if (Art.Icons.TryGetValue(it.Icon ?? "", out var ic)) Ui.Icon(ic, sr.X + 5, sr.Y + 4);
            Text.Draw(P.Item(it.Id).ToString(), sr.Right() - 2, sr.Bottom() - 9, Pal.Ink, 1, Align.Right);
        }
    }

    static void Badge(Rectangle sr)
    {
        Raylib.DrawCircle((int)sr.Right() - 1, (int)sr.Y + 1, 4, Pal.Outline);
        Raylib.DrawCircle((int)sr.Right() - 1, (int)sr.Y + 1, 3, Pal.Hex("d86050"));
        Text.Draw("!", sr.Right() - 2, sr.Y - 3, Pal.White);
    }

    static void DrawPrompt(Session s)
    {
        var parts = new List<(string k, string v)>();
        if (s.Menu == null && s.Result == null)
        {
            var f = s.Fish.State;
            if (f == "wait") parts.Add(("SPACE", "Reel in"));
            else if (f == "bite") parts.Add(("SPACE", "HOOK IT!"));
            else if (f == "charge") parts.Add(("RELEASE", "Cast"));
            else if (f == "idle")
            {
                if (s.InBoat) parts.Add(("E", "Hop out"));
                else if (s.Target != null) parts.Add(("E", s.Target.Prompt));
                var e = s.SelEntry;
                if (s.RodSelected) { if (!s.Pl.Swimming) parts.Add(("SPACE", "Cast")); }
                else if (e.StartsWith("fish:")) parts.Add(("SPACE", "Show off"));
                else if (e.StartsWith("item:")) parts.Add(("SPACE", "Use"));
            }
        }
        float maxW = HotbarX - 8;
        float y = Game.VH - 15;
        foreach (var (k, v) in parts.AsEnumerable().Reverse())
        {
            float x = 6;
            x += Ui.KeyCap(k, x, y);
            Text.DrawOutlined(Text.Fit(v, (int)(maxW - x)), x + 1, y + 1, Pal.White, Pal.Outline);
            y -= 15;
        }
    }

    static void DrawBanner(Session s)
    {
        if (s.BannerT <= 0 || s.Banner == null) return;
        float t = s.BannerT;
        float a = Math.Clamp(Math.Min(t / 0.5f, (3.2f - t) / 0.5f), 0, 1);
        string txt = "~ " + s.Banner + " ~";
        int w = Text.Width(txt, 2) + 24;
        var r = new Rectangle(Game.VW / 2 - w / 2, 42, w, 24);
        Ui.RRect(r, new Color(30, 22, 44, (int)(170 * a)));
        Text.Draw(txt, Game.VW / 2, r.Y + 5, Pal.A(Pal.White, a), 2, Align.Center, Pal.A(Pal.Outline, a));
    }

    static void DrawToasts(Session s)
    {
        var shown = s.Toasts.TakeLast(3).ToList();
        float y = Game.VH - 60 - 15 * (shown.Count - 1);
        foreach (var t in shown)
        {
            float a = Math.Min(1, t.T / 0.4f);
            string txt = Text.Fit(t.Text, 300);
            int w = Text.Width(txt) + 12 + (t.Icon != null ? 14 : 0);
            var r = new Rectangle(Game.VW / 2 - w / 2 - 20, y, w, 13);
            Ui.RRect(r, new Color(30, 22, 44, (int)(210 * a)));
            float tx = r.X + 6;
            if (t.Icon != null && Art.Icons.TryGetValue(t.Icon, out var ic)) { Ui.Icon(ic, r.X + 3, r.Y + 1, 1, Pal.A(Color.White, a)); tx += 13; }
            Text.Draw(txt, tx, r.Y + 3, Pal.A(t.Color, a));
            y += 15;
        }
    }

    /// <summary>Animated aura for the rarest fish.</summary>
    public static void Aura(float cx, float cy, float radius, string rarity, float t)
    {
        if (rarity is not ("Mythic" or "Exotic" or "Secret")) return;
        int rays = rarity == "Secret" ? 12 : 8;
        for (int i = 0; i < rays; i++)
        {
            float a = t * (rarity == "Secret" ? 0.9f : 0.5f) + i * MathF.PI * 2 / rays;
            var col = rarity == "Secret" ? Pal.HSV(i / (float)rays + t * 0.2f, 0.5f, 1f) : Pal.Rarity(rarity);
            var p1 = new Vector2(cx + MathF.Cos(a) * radius * 0.3f, cy + MathF.Sin(a) * radius * 0.3f);
            var p2 = new Vector2(cx + MathF.Cos(a - 0.12f) * radius, cy + MathF.Sin(a - 0.12f) * radius);
            var p3 = new Vector2(cx + MathF.Cos(a + 0.12f) * radius, cy + MathF.Sin(a + 0.12f) * radius);
            Raylib.DrawTriangle(p1, p3, p2, Pal.A(col, 0.28f));
        }
    }

    static void DrawResult(Session s)
    {
        var c = s.Result;
        var f = FishData.ById[c.Item.Fid];
        int W = 236, H = 134;
        float t = s.ResultT;
        float pop = Math.Min(1, t / 0.18f);
        var r = new Rectangle((Game.VW - W) / 2, (Game.VH - H) / 2 - 22 + (int)((1 - pop) * 20), W, H);
        bool top = f.Rarity is "Mythic" or "Exotic" or "Secret";
        if (top && !c.Snapped) Aura(r.CX(), r.Y + 50, 120, f.Rarity, t);
        Ui.Panel(r);
        var rc = c.Snapped ? Pal.Red : Pal.Rarity(f.Rarity);
        Raylib.DrawRectangle((int)r.X + 4, (int)r.Y + 4, W - 8, 3, rc);
        Text.Draw(c.Snapped ? "LINE SNAPPED!" : top ? $"~ {f.Rarity.ToUpper()} CATCH ~" : "YOU CAUGHT", r.CX(), r.Y + 10, c.Snapped ? Pal.Red : top ? Pal.OnPaper(rc) : Pal.InkLight, 1, Align.Center);
        float cx = r.CX(), cy = r.Y + 50;
        for (int i = 0; i < 3; i++) Raylib.DrawCircle((int)cx, (int)cy, 30 - i * 7, Pal.Mix(Pal.Paper, rc, 0.12f + i * 0.1f));
        int scale = c.Item.Mut == "Giant" ? 4 : 3;
        var tex = c.Snapped ? FishArt.Silhouette(c.Item.Fid) : FishArt.Get(c.Item.Fid, c.Item.Mut);
        int bob = (int)(MathF.Sin(t * 4) * 2);
        if (top && !c.Snapped)
            foreach (var (dx, dy) in new[] { (-1, 0), (1, 0), (0, -1), (0, 1) })
                Raylib.DrawTexturePro(FishArt.Silhouette(c.Item.Fid), new Rectangle(0, 0, 24, 16), new Rectangle(cx - 12 * scale + dx * 2, cy - 8 * scale + bob + dy * 2, 24 * scale, 16 * scale), Vector2.Zero, 0, Pal.A(rc, 0.6f));
        Raylib.DrawTexturePro(tex, new Rectangle(0, 0, 24, 16), new Rectangle(cx - 12 * scale, cy - 8 * scale + bob, 24 * scale, 16 * scale), Vector2.Zero, 0, Color.White);
        if (!c.Snapped && (c.Item.Mut is "Shiny" or "Rainbow" or "Golden" or "Starry" or "Celestial" || top))
            for (int i = 0; i < 6; i++)
            {
                float a = t * 2 + i * 1.05f;
                int sx = (int)(cx + MathF.Cos(a) * 30), sy = (int)(cy + MathF.Sin(a * 1.3f) * 19);
                Raylib.DrawRectangle(sx, sy, 1, 3, Color.White);
                Raylib.DrawRectangle(sx - 1, sy + 1, 3, 1, Color.White);
            }
        if (c.Snapped)
        {
            Text.Draw($"A ~{Util.Kg(c.Item.W)} fish was too heavy!", r.CX(), r.Y + 84, Pal.Ink, 1, Align.Center);
            Text.Draw($"Your rod holds up to {c.MaxKg:0} kg.", r.CX(), r.Y + 96, Pal.InkLight, 1, Align.Center);
            Text.Draw(s.AltarAwake ? "Upgrade or enchant your rod (Strong)!" : "Upgrade your rod to catch it!", r.CX(), r.Y + 108, Pal.Red, 1, Align.Center);
        }
        else
        {
            string name = (c.Item.Mut != null ? c.Item.Mut + " " : "") + f.Name;
            Text.Draw(Text.Fit(name, W - 16), r.CX(), r.Y + 82, Pal.OnPaper(rc), 1, Align.Center);
            Text.Draw($"{f.Rarity.ToUpper()}  |  {Util.Kg(c.Item.W)}  |  {c.Item.Value}c", r.CX(), r.Y + 95, Pal.Ink, 1, Align.Center);
            string note = c.Kept ? $"+{c.Xp} XP" + (c.New ? "   (first catch bonus!)" : "") : "Bag full! Released. Sell fish to make room.";
            Text.Draw(note, r.CX(), r.Y + 107, c.Kept ? Pal.InkLight : Pal.Red, 1, Align.Center);
            if (c.Note2 != null) Text.Draw(c.Note2, r.CX(), r.Y + 118, Pal.Hex("a07020"), 1, Align.Center);
            if (c.New)
            {
                var nb = new Rectangle(r.Right() - 42, r.Y - 6, 40, 13);
                Ui.RRect(nb.Inflate(1), Pal.Outline); Ui.RRect(nb, Pal.Hex("c85a50"));
                Text.Draw("NEW!", nb.CX(), nb.Y + 3, Pal.White, 1, Align.Center);
            }
            if (c.Record && !top) Text.Draw("* RECORD *", r.X + 8, r.Y + 10, Pal.Hex("a07020"));
        }
        if (t > 0.5f && ((int)(t * 2)) % 2 == 0) Text.Draw("SPACE", r.Right() - 7, r.Bottom() - 12, Pal.InkLight, 1, Align.Right);
    }

    /// <summary>Labels drawn over the lit scene (names, interaction bubbles).</summary>
    public static void DrawWorldLabels(Session s)
    {
        float cx = s.CamX, cy = s.CamY;
        var tgt = s.Target;
        if (tgt != null && s.Menu == null && s.Result == null && !s.Fish.Busy)
        {
            var ip = tgt.IPos;
            float top = tgt switch
            {
                Npc => tgt.Y - 22,
                Boat => tgt.Y - 14,
                Prop p => p.DrawY - 2,
                _ => tgt.Y - 20,
            };
            int bob = (int)(MathF.Sin(s.Time * 5) * 1.5f);
            Ui.Bubble(ip.X - cx, top - cy + bob, "E");
        }
        foreach (var n in s.W.Npcs)
        {
            if (!n.Visible) continue;
            float d2 = (n.X - s.Pl.X) * (n.X - s.Pl.X) + (n.Y - s.Pl.Y) * (n.Y - s.Pl.Y);
            string mark = null;
            Color mc = Pal.Hex("f0d890");
            if (Quests.All.Any(q => q.Giver == n.Key && s.P.Quests.ContainsKey(q.Id) && s.QuestComplete(q) && q.Objectives.All(o => o.Type != "talk"))) { mark = "?"; mc = Pal.Hex("a8e0a0"); }
            else if (Quests.All.Any(q => q.Giver == n.Key && s.QuestAvailable(q))) mark = "!";
            if (d2 > 70 * 70)
            {
                if (mark != null) Text.DrawOutlined(mark, n.X - cx, n.Y - cy - 30 + MathF.Sin(s.Time * 4) * 1.5f, mc, Pal.Outline, 1, Align.Center);
                continue;
            }
            bool targeted = tgt == n;
            float ny = n.Y - cy - (targeted ? 46 : 30);
            Text.DrawOutlined(n.Name, n.X - cx, ny, Pal.White, Pal.Outline, 1, Align.Center);
            if (mark != null) Text.DrawOutlined(mark, n.X - cx, ny - 11 + MathF.Sin(s.Time * 4) * 1.5f, mc, Pal.Outline, 1, Align.Center);
        }
        foreach (var f in s.Floats)
            Text.DrawOutlined(f.Text, f.X - cx, f.Y - cy, Pal.A(f.Color, Math.Min(1, f.T * 2)), Pal.Outline, 1, Align.Center);
        var held = s.HeldFish;
        if (held != null && !s.Fish.Busy && !s.Pl.Swimming)
        {
            int scale = held.W >= 100 ? 3 : held.W >= 5 ? 2 : 1;
            Text.DrawOutlined(Util.Kg(held.W), s.Pl.X - cx, s.Pl.Y - cy - 22 - 13 * scale + (s.InBoat ? -4 : 0), Pal.White, Pal.Outline, 1, Align.Center);
        }
        s.Fish.DrawOverlay(cx, cy, s.Time);
    }
}

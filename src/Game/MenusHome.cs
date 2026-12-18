using System.Numerics;
using Raylib_cs;

namespace Driftwood;

/// <summary>A basket in front of a shop: say how many, pay, done.</summary>
public class BulkMenu : Menu
{
    readonly string kind, id, name, icon, desc;
    readonly int unit, pack;
    int n = 1;
    public const int DealAt = 10;

    public BulkMenu(Session s, string what) : base(s)
    {
        (kind, id) = (what.Split(':')[0], what.Split(':')[1]);
        if (kind == "bait") { var b = Items.BaitById[id]; (name, unit, pack, desc) = (b.Name, b.Price, b.Qty, b.Desc); }
        else { var i = Items.ItemById[id]; (name, unit, pack, desc, icon) = (i.Name, i.Price, 1, i.Desc, i.Icon); }
        Snd.Play("open");
    }

    /// <summary>Ten or more at once are 10% cheaper.</summary>
    public long Cost(int k) => k >= DealAt ? (long)Math.Round(unit * k * 0.9) : (long)unit * k;
    int Most() { int k = (int)Math.Min(99, S.P.Coins / Math.Max(1, unit)); while (k < 99 && Cost(k + 1) <= S.P.Coins) k++; return Math.Max(1, k); }
    public void Set(int k) => n = Math.Clamp(k, 1, 99);

    public bool Buy()
    {
        if (!S.Spend(Cost(n))) return false;
        string got = S.GiveReward($"{kind}:{id}:{n * pack}");
        S.Toast(got, Pal.Gold, icon ?? "worm");
        S.P.AddStat("bulk", n);
        Snd.Play("pop");
        return true;
    }

    protected override void Draw(float dt)
    {
        var r = Ui.Panel(Ui.Center(220, 132));
        if (Ui.CloseButton(r) || Esc()) { Close(); return; }
        var pic = new Rectangle(r.X + 12, r.Y + 12, 40, 40);
        Ui.RRect(pic, Pal.PaperDark);
        if (icon != null) Pics.Icon(icon, pic.CX(), pic.CY(), 2); else { Pics.Bait(id, pic.CX() - 5, pic.CY() - 4); Pics.Bait(id, pic.CX() + 4, pic.CY() + 5); }
        Text.Draw(name, r.X + 60, r.Y + 12, Pal.Ink);
        Text.DrawWrapped(desc, r.X + 60, r.Y + 24, 140, Pal.InkLight, 10, 3);
        int have = kind == "bait" ? (S.P.Baits.TryGetValue(id, out var b) ? b : 0) : S.P.Item(id);
        // how many
        float y = r.Y + 62, cx = r.CX();
        if (Ui.Button(new Rectangle(cx - 88, y, 26, 18), "-10")) Set(n - 10);
        if (Ui.Button(new Rectangle(cx - 58, y, 20, 18), "-") || Input.Repeat(KeyboardKey.Left, KeyboardKey.A)) Set(n - 1);
        if (Ui.Button(new Rectangle(cx + 38, y, 20, 18), "+") || Input.Repeat(KeyboardKey.Right, KeyboardKey.D)) Set(n + 1);
        if (Ui.Button(new Rectangle(cx + 62, y, 26, 18), "+10")) Set(n + 10);
        if (Input.Wheel != 0) Set(n + MathF.Sign(Input.Wheel));
        if (Input.Up) Set(n + 10); if (Input.DownK) Set(n - 10);
        for (int k = 0; k < 10; k++) if (Input.Pressed(KeyboardKey.Zero + k)) Set(T - typed < 1 && n < 10 ? n * 10 + k : Math.Max(1, k), T);
        Text.Draw(n.ToString(), cx, y + 1, Pal.Ink, 2, Align.Center);
        Text.Draw(pack > 1 ? $"packs = {n * pack}    you have {have}" : $"you have {have}", cx, y + 24, Pal.InkLight, 1, Align.Center);
        if (Ui.Button(new Rectangle(r.X + 12, r.Bottom() - 26, 50, 16), "Most", true, false, null, "As many as you can pay for")) Set(Most());
        long cost = Cost(n); bool ok = S.P.Coins >= cost;
        if (Ui.Button(new Rectangle(r.X + 68, r.Bottom() - 26, r.Width - 80, 16), $"Buy for {Util.Coins(cost)}c", ok, false, Pal.Accent, "SPACE") || ok && T > 0.15f && Input.Ok) { if (Buy()) Close(); return; }
        // the deal
        string deal = n >= DealAt ? "10% off!" : $"{DealAt}+: 10% off";
        int dw = Text.Width(deal) + 10; var tag = new Rectangle(r.Right() - dw - 22, r.Y - 6, dw, 13);
        Ui.RRect(tag.Inflate(1), Pal.Outline); Ui.RRect(tag, n >= DealAt ? Pal.Gold : Pal.Hex("c85a50")); Text.Draw(deal, tag.CX(), tag.Y + 3, n >= DealAt ? Pal.Ink : Pal.White, 1, Align.Center);
    }
    float typed = -9;
    void Set(int k, float at) { Set(k); typed = at; }
}

// =====================================================================================
/// <summary>A rod someone left in an odd place, with a jar for the money next to it.</summary>
public class NicheMenu : Menu
{
    readonly RodDef rod;
    public NicheMenu(Session s, string id) : base(s) { rod = Items.RodById[id]; Snd.Play("sparkle"); s.P.SetFlag("niche_" + id); }

    static string Note(string id) => id switch
    {
        "cascade" => "Cold spray, smooth stone, and a rod somebody set down here long ago. There's a jar for coins.",
        "spore" => "Inside the hollow mushroom it's warm and smells of rain. A rod leans by a tin marked PAY HERE.",
        "castaway" => "Robin's best work, hidden behind the hut. A coconut shell says: FAIR PRICE ONLY.",
        "skyline" => "'One a year,' says Edda. 'Light as a cloud. Yours, if you can carry it down.'",
        "obsidian" => "Black glass, still warm. Whoever made it left it by the fire, and a bowl beside it.",
        _ => "Somebody left this here.",
    };

    protected override void Draw(float dt)
    {
        float k = Math.Min(1, T / 0.25f);
        var r = Ui.Panel(new Rectangle((Game.VW - 300) / 2, (Game.VH - 190) / 2 + (1 - k) * 16, 300, 190));
        if (Ui.CloseButton(r) || Esc()) { Close(); return; }
        var v = new Rectangle(r.X + 10, r.Y + 10, 128, 92);
        Ui.RRect(v.Inflate(1), Pal.Outline); Ui.RRect(v, Pal.Hex("2e2848"));
        Raylib.BeginScissorMode((int)v.X, (int)v.Y, (int)v.Width, (int)v.Height);
        for (int i = 0; i < 9; i++)
        {
            float a = i * 0.7f + T * 0.25f; var c = new Vector2(v.CX(), v.CY());
            Raylib.DrawTriangle(c, c + new Vector2(MathF.Cos(a + 0.16f), MathF.Sin(a + 0.16f)) * 90, c + new Vector2(MathF.Cos(a), MathF.Sin(a)) * 90, Pal.A(Pal.Hex(rod.LineA), 34));
        }
        Pics.RodCard(rod.Id, v.CX(), v.CY() + MathF.Sin(T * 2) * 2, 2);
        for (int i = 0; i < 6; i++) { float p = (T * 0.5f + i / 6f) % 1; Raylib.DrawRectangle((int)(v.X + 10 + Util.Hash01(i, 3) * 108), (int)(v.Bottom() - p * 92), 1, 1, Pal.A(Pal.Gold, 1 - p)); }
        Raylib.EndScissorMode();
        float x = v.Right() + 10, w = r.Right() - x - 10, y = r.Y + 12;
        Text.Draw(rod.Name, x, y, Pal.Ink); y += 13;
        void Stat(string icon, float frac, string val, string tip)
        {
            Pics.Icon(icon, x + 6, y + 5); Ui.Bar(new Rectangle(x + 16, y + 3, w - 62, 4), frac, Pal.Hex("8ab88a")); Text.Draw(val, x + w, y + 1, Pal.Ink, 1, Align.Right);
            if (Input.Hover(new Rectangle(x, y - 1, w, 12))) Ui.Tooltip(tip); y += 13;
        }
        Stat("muscle", MathF.Log(rod.MaxKg / 8) / 8, $"{rod.MaxKg:0} kg", "The heaviest fish it can hold");
        Stat("clover", rod.Luck / 1.2f, $"+{rod.Luck * 100:0}%", "Luck for rarer fish");
        Stat("clock", (rod.Lure - 0.8f), $"x{rod.Lure:0.0#}", "How fast fish bite");
        Stat("reel", rod.Control / 0.42f, $"{rod.Control * 100:0}", "How big your catch bar is");
        Text.DrawWrapped(rod.Ability + ": " + rod.AbilityDesc, x, y + 2, (int)w, Pal.Hex("8a5aa0"), 10, 4);
        Text.DrawWrapped(Note(rod.Id), r.X + 12, v.Bottom() + 10, (int)r.Width - 24, Pal.InkLight, 10, 4);
        bool owned = S.P.Rods.Contains(rod.Id), can = !owned && S.P.Coins >= rod.Price;
        if (Ui.Button(new Rectangle(r.X + 12, r.Bottom() - 26, 130, 17), owned ? "It's yours" : $"Pay {Util.Coins(rod.Price)}c", can, false, Pal.Accent) || can && Input.Pressed(KeyboardKey.Enter, KeyboardKey.E) && T > 0.4f)
        {
            if (!S.Spend(rod.Price)) return;
            S.P.Rods.Add(rod.Id); S.AddToHotbar("rod:" + rod.Id, true, true); S.QuestEvent("buy_rod", rod.Id);
            S.Toast($"{rod.Name}!", Pal.Gold, "rod"); Snd.Play("tada"); S.Burst(S.Pl.X, S.Pl.Y - 16, Pal.Hex(rod.LineA), 26, 80);
            Close(); return;
        }
        if (Ui.Button(new Rectangle(r.Right() - 92, r.Bottom() - 26, 80, 17), "Leave it")) Close();
        if (!can && !owned) Text.Draw($"you have {Util.Coins(S.P.Coins)}c", r.X + 148, r.Bottom() - 21, Pal.InkLight);
    }
}

// =====================================================================================
/// <summary>A bait crate: it rattles, the lid flies off, and out it comes.</summary>
public class CrateMenu : Menu
{
    readonly string kind;
    readonly List<string> loot;
    readonly int before;
    bool open;
    float openT;
    public CrateMenu(Session s, string kind) : base(s)
    {
        this.kind = kind; before = s.P.Item("crate_" + kind);
        loot = s.CrateLoot(kind, Util.Rng);
        foreach (var l in loot) s.GiveReward(l);
        s.P.AddStat("crates");
        Snd.Play("crack", 0.8f);
    }

    protected override void Draw(float dt)
    {
        float cx = Game.VW / 2, cy = Game.VH / 2 + 18;
        if (!open && (T > 0.95f || T > 0.2f && (Input.Ok || Input.Click))) { open = true; openT = 0; Input.ClickConsumed = true; Snd.Play("chest"); Snd.Play("pop", 0.9f); if (kind is "gold" or "star") Snd.Play("sparkle"); }
        else if (open) openT += dt;
        var glow = Pal.Hex(kind switch { "star" => "b8a8ff", "gold" => "ffd860", "iron" => "c8e0ff", _ => "ffe0b0" });
        if (open)
            for (int i = 0; i < 14; i++)
            {
                float a = i / 14f * MathF.Tau + T * 0.5f, l = Math.Min(1, openT * 3) * (74 + i % 3 * 16);
                Raylib.DrawTriangle(new(cx, cy), new Vector2(cx + MathF.Cos(a + 0.1f) * l, cy + MathF.Sin(a + 0.1f) * l), new Vector2(cx + MathF.Cos(a) * l, cy + MathF.Sin(a) * l), Pal.A(glow, 46));
            }
        var t = Art.T["find_crate_" + kind]; var lid = Art.T["lid_" + kind];
        float shake = open ? 0 : MathF.Sin(T * 46) * 3.4f * Math.Min(1, T * 1.4f), hop = open ? 0 : MathF.Abs(MathF.Sin(T * 11)) * 5;
        const int Z = 3;
        Ui.Sprite(t, cx - t.Width * Z / 2 + shake, cy - t.Height * Z / 2 - hop, Z);
        if (open && openT < 1.2f) Raylib.DrawTexturePro(lid, new Rectangle(0, 0, lid.Width, lid.Height), new Rectangle(cx + openT * 60, cy - 24 - openT * 190 + openT * openT * 260, lid.Width * Z, lid.Height * Z), new Vector2(lid.Width * Z / 2f, lid.Height * Z / 2f), openT * 420, Pal.A(Color.White, 1.2f - openT));
        Text.DrawOutlined(Items.ItemById["crate_" + kind].Name, cx, cy - 84, glow, Pal.Outline, 2, Align.Center);
        if (!open) return;
        for (int i = 0; i < loot.Count; i++)
        {
            float k = Math.Clamp((openT - 0.1f - i * 0.12f) / 0.35f, 0, 1); if (k <= 0) continue;
            float e = 1 + 1.7f * MathF.Pow(k - 1, 3) + 0.7f * (k - 1) * (k - 1);
            float x = cx + (i - (loot.Count - 1) / 2f) * 92 * e, y = cy - 46 * e + MathF.Sin(T * 2 + i) * 1.5f;
            var q = loot[i].Split(':');
            var r = new Rectangle((int)x - 42, (int)y - 17, 84, 34);
            Ui.Panel(r);
            if (q[0] == "bait") Pics.Bait(q[1], r.X + 14, r.CY()); else Pics.Icon(Items.ItemById[q[1]].Icon, r.X + 14, r.CY());
            string nm = q[0] == "bait" ? Items.BaitById[q[1]].Name : Items.ItemById[q[1]].Name;
            Text.DrawWrapped(nm, r.X + 27, r.Y + 5, 55, Pal.Ink, 9, 2); Text.Draw("x" + q[2], r.Right() - 5, r.Bottom() - 11, Pal.Hex("a07020"), 1, Align.Right);
        }
        int left = S.P.Item("crate_" + kind);
        bool ready = openT > 0.6f;
        if (ready && left > 0 && Ui.Button(new Rectangle(cx - 102, cy + 44, 98, 17), $"Open another ({left})", true, false, Pal.Accent)) { S.UseItem("crate_" + kind); return; }
        if (Ui.Button(new Rectangle(left > 0 ? cx + 4 : cx - 49, cy + 44, 98, 17), "Nice!") || ready && (Input.Ok || Esc())) Close();
    }
}

// =====================================================================================
/// <summary>The post at the end of every pier: whistle for your boat, or ride the ferry to somewhere you've been.</summary>
public class PostMenu : Menu
{
    readonly Dock here;
    readonly List<Dock> stops;
    public PostMenu(Session s, string region) : base(s) { here = s.W.Docks.First(d => d.Region == region); stops = s.FerryStops(region).ToList(); Snd.Play("open"); }

    protected override void Draw(float dt)
    {
        int cols = 4, rows = Math.Max(1, (stops.Count + cols - 1) / cols);
        var r = Ui.Panel(Ui.Center(330, 92 + rows * 42));
        Ui.Title(r, "DOCK POST");
        if (Ui.CloseButton(r) || Esc()) { Close(); return; }
        Ui.Icon(Art.Icons["coin"], r.Right() - 92, r.Y + 8); Text.Draw(Util.Coins(S.P.Coins), r.Right() - 78, r.Y + 10, Pal.Ink);
        var b = new Rectangle(r.X + 12, r.Y + 34, r.Width - 24, 22);
        bool call = Ui.Button(b, "Call your boat here   (free)", true, false, Pal.Accent) || Input.Pressed(KeyboardKey.E, KeyboardKey.Space, KeyboardKey.One) && T > 0.15f;
        Pics.Icon("boat", b.X + 16, b.CY());
        if (call) { Close(); S.CallBoat(here.Region); return; }
        Pics.Icon("ferry", r.X + 18, r.Y + 67); Text.Draw(stops.Count > 0 ? "Take the ferry to..." : "The ferry stops at every island you've visited.", r.X + 28, r.Y + 64, Pal.InkLight);
        for (int i = 0; i < stops.Count; i++)
        {
            var d = stops[i]; int price = S.FerryPrice(here, d);
            var t = new Rectangle(r.X + 12 + i % cols * 78, r.Y + 78 + i / cols * 42, 72, 36);
            bool ok = S.P.Coins >= price;
            if (!Ui.Tile(t, "ferry", null, World.RegionNames[d.Region], $"{price}c", null, ok, (x, y) => { IslePic(d.Region, new Rectangle(x - 34, y - 11, 68, 20)); })) continue;
            if (!S.Spend(price)) return;
            Close(); S.TakeFerry(d); return;
        }
    }

    /// <summary>A tiny postcard of an island: its colours, and one thing it's known for.</summary>
    public static void IslePic(string isle, Rectangle r)
    {
        var d = World.IslandById[isle]; var map = Game.W.MapTex;
        float w = 100, h = w * r.Height / r.Width;
        Raylib.DrawTexturePro(map, new Rectangle(d.Cx * 2 - w / 2, d.Cy * 2 - h / 2, w, h), r, Vector2.Zero, 0, Color.White);
        Text.DrawOutlined(World.RegionNames[isle].Split(' ') is { Length: > 1 } p ? (p[0] == "Old" ? p[1] : p[0]) : World.RegionNames[isle], r.CX(), r.CY() - 4, Color.White, Pal.Outline, 1, Align.Center);
    }
}

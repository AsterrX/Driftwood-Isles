using System.Numerics;
using Raylib_cs;

namespace Driftwood;

/// <summary>The picture guide: every entry is a small picture (real sprites, or a live crop of the world) with a short caption.</summary>
public static class GuideContent
{
    const int PicW = 74, PicH = 48;
    static readonly Color Purple = Pal.Hex("8a5aa0"), Water = Pal.Hex("4198c6");

    sealed class Card
    {
        public string Title, Text, Note;
        public Color? NoteColor;
        public Action<Rectangle> Pic;
    }

    static Session S;
    static Profile P => S.P;
    static float time;
    static Rectangle view;      // the scroll area (pictures must never draw outside it)
    static float x, y, w;
    static bool measure;

    public static void Draw(Rectangle area, string tab, Session s, float t)
    {
        S = s; time = t; view = area;
        x = area.X + 1; w = area.Width - 6;
        measure = true; y = 0;
        Page(tab);
        float contentH = y + 2;
        float off = Ui.BeginScroll("guide", area, contentH);
        measure = false; y = area.Y + 1 - off;
        Page(tab);
        Ui.EndScroll("guide", area, contentH);
    }

    static void Page(string tab)
    {
        switch (tab)
        {
            case "Basics": Basics(); break;
            case "Fishing": FishingPage(); break;
            case "Rods": RodsPage(); break;
            case "Bait": BaitPage(); break;
            case "Enchants": EnchantsPage(); break;
            case "Isles": Isles(); break;
            case "Voyage": VoyagePage(); break;
            case "Sky": WeatherPage(); break;
            case "Fun": FunPage(); break;
            case "Roam": RoamPage(); break;
            case "Mutations": MutationsPage(); break;
            case "Boats": BoatsPage(); break;
        }
    }

    // ------------------------------------------------------------------ layout
    static void Head(string s)
    {
        if (!measure) Text.Draw(s, x, y + 3, Pal.Ink);
        y += 15;
    }

    static void Para(string s, Color? c = null)
    {
        foreach (var l in Text.Wrap(s, (int)w)) { if (!measure) Text.Draw(l, x, y, c ?? Pal.Ink); y += 11; }
        y += 3;
    }

    static int CardHeight(Card c, float cw, int pw, int ph)
    {
        int tw = (int)cw - pw - 13;
        int lines = Text.Wrap(c.Title, tw).Count + (c.Text != null ? Text.Wrap(c.Text, tw).Count : 0) + (c.Note != null ? Text.Wrap(c.Note, tw).Count : 0);
        return Math.Max(ph + 6, lines * 10 + 8);
    }

    static void DrawCard(Card c, Rectangle r, int pw, int ph)
    {
        if (r.Bottom() < view.Y || r.Y > view.Bottom()) return;
        Ui.Panel(r, Style.Inset, false);
        var pr = new Rectangle(r.X + 3, r.Y + 3, pw, ph);
        Ui.RRect(pr, Pal.Outline);
        var inner = pr.Inflate(-1);
        Raylib.DrawRectangleRec(inner, Pal.PaperLight);
        Clip(inner);
        c.Pic(inner);
        Clip(view);
        float tx = pr.Right() + 5, ty = r.Y + 4;
        int tw = (int)r.Width - pw - 13;
        foreach (var l in Text.Wrap(c.Title, tw)) { Text.Draw(l, tx, ty, Pal.Ink); ty += 10; }
        if (c.Text != null) foreach (var l in Text.Wrap(c.Text, tw)) { Text.Draw(l, tx, ty, Pal.InkLight); ty += 10; }
        if (c.Note != null) foreach (var l in Text.Wrap(c.Note, tw)) { Text.Draw(l, tx, ty, c.NoteColor ?? Purple); ty += 10; }
    }

    /// <summary>Cards in columns. Every row is as tall as its tallest card.</summary>
    static void Cards(IList<Card> cards, int cols = 2, int pw = PicW, int ph = PicH)
    {
        float cw = (w - 5 * (cols - 1)) / cols;
        for (int i = 0; i < cards.Count; i += cols)
        {
            var row = cards.Skip(i).Take(cols).ToList();
            int h = row.Max(c => CardHeight(c, cw, pw, ph));
            if (!measure) for (int k = 0; k < row.Count; k++) DrawCard(row[k], new Rectangle(x + k * (cw + 5), y, cw, h), pw, ph);
            y += h + 4;
        }
        y += 2;
    }

    static Card C(string title, string text, Action<Rectangle> pic, string note = null, Color? noteColor = null) =>
        new() { Title = title, Text = text, Pic = pic, Note = note, NoteColor = noteColor };

    static void Clip(Rectangle r)
    {
        float x0 = Math.Max(r.X, view.X), y0 = Math.Max(r.Y, view.Y), x1 = Math.Min(r.Right(), view.Right()), y1 = Math.Min(r.Bottom(), view.Bottom());
        Raylib.EndScissorMode();
        Raylib.BeginScissorMode((int)x0, (int)y0, (int)Math.Max(0, x1 - x0), (int)Math.Max(0, y1 - y0));
    }

    // ------------------------------------------------------------------ pictures
    /// <summary>A live crop of the world, centred on a world position.</summary>
    static void Photo(Rectangle r, float wx, float wy, Color? tint = null)
    {
        int cx = (int)(wx - r.Width / 2), cy = (int)(wy - r.Height / 2);
        S.W.DrawGround(cx, cy, (int)r.Width, (int)r.Height, (int)r.X, (int)r.Y);
        float ox = cx - (int)r.X, oy = cy - (int)r.Y;
        var area = new Rectangle(cx - 40, cy - 60, r.Width + 80, r.Height + 120);
        // no secrets in the pictures!
        var ents = S.W.Props.Where(p => !p.Hidden && p.Kind is not ("gnome" or "questobj") && p.Key != "driftwood").Cast<Entity>().Concat(S.W.Npcs.Where(n => n.Visible))
            .Where(e => Raylib.CheckCollisionPointRec(new Vector2(e.X, e.Y), area)).OrderBy(e => e.SortY).ToList();
        foreach (var e in ents) e.DrawShadow(ox, oy);
        foreach (var e in ents) e.Draw(ox, oy, time);
        if (tint.HasValue) Raylib.DrawRectangleRec(r, tint.Value);
    }

    static void Player(float px, float py, Dir dir, int frame = 0) =>
        People.Draw(S.Pl.Look, dir, frame, px, py);

    static void Grass(Rectangle r) => Raylib.DrawRectangleRec(r, Pal.Hex("8bc06a"));

    static void Sea(Rectangle r)
    {
        Raylib.DrawRectangleRec(r, Water);
        for (int i = 0; i < 9; i++)
        {
            float k = (time * 0.3f + i * 0.37f) % 1f;
            Raylib.DrawRectangle((int)(r.X + (i * 29) % (int)r.Width + k * 4), (int)(r.Y + (i * 17) % (int)r.Height), 4, 1, Pal.A(Color.White, 0.5f * MathF.Sin(k * MathF.PI)));
        }
    }

    static void Sprite(Rectangle r, Texture2D t, int scale = 1, float dx = 0, float dy = 0, Color? tint = null) =>
        Ui.Sprite(t, r.CX() - t.Width * scale / 2f + dx, r.CY() - t.Height * scale / 2f + dy, scale, tint);

    static void Fish(Rectangle r, string id, string mut = null, int scale = 2, float dx = 0, float dy = 0, bool known = true)
    {
        FishArt.Draw(id, mut, new Rectangle((int)(r.CX() - 12 * scale + dx), (int)(r.CY() - 8 * scale + dy), 24 * scale, 16 * scale), !known);
    }

    static void Keys(Rectangle r, params string[] keys)
    {
        float tw = keys.Sum(k => Text.Width(k) + 10) - 4, kx = r.CX() - tw / 2;
        foreach (var k in keys) kx += Ui.KeyCap(k, kx, r.CY() - 6) + 2;
    }

    static void Slots(Rectangle r, string[] entries, int sel = -1, float dy = 0)
    {
        float sx = r.CX() - (entries.Length * 24 - 2) / 2f;
        for (int i = 0; i < entries.Length; i++)
        {
            var sr = new Rectangle((int)(sx + i * 24), (int)(r.CY() - 11 + dy), 22, 22);
            Ui.RRect(sr.Inflate(1), i == sel ? Pal.Hull : Pal.Outline);
            Ui.RRect(sr, i == sel ? Pal.PaperLight : Pal.PaperDark);
            Hud.DrawEntry(S, entries[i], sr);
        }
    }

    static void Cursor(float cx, float cy)
    {
        Raylib.DrawTriangle(new Vector2(cx - 1, cy - 2), new Vector2(cx - 1, cy + 11), new Vector2(cx + 9, cy + 7), Pal.Outline);
        Raylib.DrawTriangle(new Vector2(cx, cy), new Vector2(cx, cy + 9), new Vector2(cx + 6, cy + 6), Color.White);
    }

    static void Rod(Rectangle r, RodDef rd, bool hide = false, Color? glow = null)
    {
        var a = new Vector2(r.X + 10, r.Bottom() - 7);
        var b = new Vector2(r.X + 48, r.Y + 7);
        var end = new Vector2(r.X + 60, r.Bottom() - 13);
        if (glow.HasValue)
            for (int i = 0; i < 3; i++) Raylib.DrawLineEx(a, b, 14 - i * 4, Pal.A(glow.Value, 0.16f + 0.08f * MathF.Sin(time * 3 + i)));
        Pics.RodCard(rd.Id, r.CX() - 2, r.CY(), 1, hide);
        if (hide) Text.DrawOutlined("?", r.CX(), r.CY() - 8, Pal.White, Pal.Outline, 2, Align.Center);
    }

    // ------------------------------------------------------------------ pages
    static string Key(int k) => Input.KeyName(k);

    static void Basics()
    {
        var set = Game.Settings;
        string menuKeys = string.Join("  ", new[] { ("Bag", set.KeyBag), ("Bestiary", set.KeyBestiary), ("Map", set.KeyMap), ("Quests", set.KeyQuests) }
            .Where(m => m.Item2 > 0).Select(m => $"{m.Item1}: {Key(m.Item2)}"));
        Cards(new[]
        {
            C("Walk around", "WASD or the arrow keys.", r =>
            {
                Grass(r);
                int f = 1 + (int)(time * 6) % 2;
                Player(r.X + 16, r.CY() + 8, Dir.Right, f);
                Ui.KeyCap("W", r.X + 44, r.Y + 11);
                Ui.KeyCap("A", r.X + 33, r.Y + 25); Ui.KeyCap("S", r.X + 45, r.Y + 25); Ui.KeyCap("D", r.X + 56, r.Y + 25);
            }),
            C("Talk and use", "Press E near people, signs, boats, chests... and cats.", r =>
            {
                var c = S.W.Props.First(p => p.Kind == "cat");
                Photo(r, c.X + 8, c.Y - 8);
                Ui.Bubble(r.CX() - 8, r.CY() - 4 + MathF.Sin(time * 5) * 1.5f, "E");
            }),
            C("Follow the quests", "Talk to people with a '!'. Golden star quests tell the story.", r =>
            {
                var n = S.W.Npcs.First(q => q.Key == "pip");
                Photo(r, n.X, n.Y - 8);
                Text.DrawOutlined("!", r.CX(), r.CY() - 18 + MathF.Sin(time * 4) * 1.5f, Pal.Hex("f0d890"), Pal.Outline, 1, Align.Center);
                Ui.Icon(Art.Icons["star"], r.X + 4, r.Y + 4);
            }),
            C("Sell your fish", "Marla's market stall buys everything you catch.", r =>
            {
                var n = S.W.Npcs.First(q => q.Key == "marla");
                Photo(r, n.X - 22, n.Y - 14);
            }),
            C("Your hotbar", "Keys 1-9 and 0, or the mouse wheel, pick a slot. SPACE uses it.", r => Slots(r, new[] { "rod:willow", "item:luck_tea", "menu:bag" }, 0)),
            C("Move things", "Click, hold and drag a slot onto another one to swap them.", r =>
            {
                float k = Math.Clamp((time * 0.5f % 1f) * 1.6f - 0.2f, 0, 1);
                Slots(r, new[] { k < 1 ? "" : "menu:map", "", k < 1 ? "menu:map" : "" }, -1, 4);
                float gx = r.CX() - 11 + 24 - 48 * k;
                if (k < 1)
                {
                    var g = new Rectangle((int)gx, r.CY() - 13, 22, 22);
                    Ui.RRect(g.Inflate(1), Pal.Hull); Ui.RRect(g, Pal.PaperLight);
                    Hud.DrawEntry(S, "menu:map", g);
                }
                Cursor(gx + 12, r.CY() + 4);
            }),
            C("Unequip things", "Click Unequip in your Bag, or right-click the slot. You keep the item.", r =>
            {
                Slots(r, new[] { "item:luck_tea" }, -1, -9);
                Ui.RRect(new Rectangle(r.CX() - 27, r.Bottom() - 18, 54, 13), Pal.Outline);
                Ui.RRect(new Rectangle(r.CX() - 26, r.Bottom() - 17, 52, 11), Pal.PaperLight);
                Text.Draw("Unequip", r.CX(), r.Bottom() - 16, Pal.Ink, 1, Align.Center);
                Cursor(r.CX() + 18, r.Bottom() - 11);
            }),
            C("Menus", menuKeys, r =>
            {
                int i = 0;
                foreach (var ic in new[] { "bag", "book", "map", "quest" }) { Ui.Icon(Art.Icons[ic], r.X + 9 + i % 2 * 30, r.Y + 1 + i / 2 * 22, 2); i++; }
            }, "Change the keys in Settings > Controls."),
            C("Where to go", "The arrow at the edge points to your quest. Hover the card up left to open it.", r =>
            {
                Grass(r);
                float k = MathF.Sin(time * 4) * 2;
                Raylib.DrawCircle((int)(r.CX() - 4), (int)r.CY(), 11, Pal.A(Pal.Outline, 210));
                Pics.Head("tobias", r.CX() - 4, r.CY());
                Raylib.DrawTriangle(new Vector2(r.CX() + 12 + k, r.CY() - 6), new Vector2(r.CX() + 12 + k, r.CY() + 6), new Vector2(r.CX() + 20 + k, r.CY()), Pal.Gold);
            }),
            C("Skills", "Every level gives a point. Press P or click your level badge to spend it.", r =>
            {
                string[] ics = { "reel", "clover", "muscle", "coin", "boot", "wheel" };
                for (int i = 0; i < 6; i++) Ui.Icon(Art.Icons[ics[i]], r.X + 11 + i % 3 * 20, r.Y + 8 + i / 3 * 18);
            }),
            C("A bigger bag", "Open your Bag and click the green button, whenever you can pay.", r =>
            {
                Ui.Icon(Art.Icons["bag"], r.X + 10, r.CY() - 12, 2);
                Ui.Icon(Art.Icons["up"], r.X + 46, r.CY() - 6 + MathF.Sin(time * 4) * 2);
            }),
            C("Switch bait", "Q picks the next bait you own.", r => { Bait(r, "e08a9a", -14); Bait(r, "ffd040", 14); Ui.KeyCap("Q", r.CX() - 5, r.Bottom() - 14); }),
            C("Pause menu", "Guide, settings, save and quit. The game also saves by itself.", r => Keys(r, "ESC")),
        });
    }

    static void PowerBar(float cx, float cy, float p)
    {
        var b = new Rectangle((int)cx - 14, (int)cy, 28, 4);
        Ui.Bar(b, p, p > 0.92f ? Pal.Gold : Pal.Mix(Pal.Green, Pal.Gold, p));
        Raylib.DrawRectangle((int)(b.X + 26), (int)b.Y, 1, 4, Color.White);
    }

    /// <summary>The player at the water's edge, with the line out.</summary>
    static void Angler(Rectangle r, bool lineOut, string bubble = null)
    {
        Sea(r);
        Raylib.DrawRectangleRec(new Rectangle(r.X, r.Y, 26, r.Height), Pal.Hex("ecd29a"));
        Raylib.DrawRectangleRec(new Rectangle(r.X + 26, r.Y, 1, r.Height), Color.White);
        float px = r.X + 15, py = r.Bottom() - 8;
        Player(px, py, Dir.Right);
        var tip = new Vector2(px + 14, py - 17);
        Raylib.DrawLineEx(new Vector2(px + 3, py - 5), tip, 3, Pal.Outline);
        Raylib.DrawLineEx(new Vector2(px + 3, py - 5), tip, 1.5f, Pal.Hex("a8784a"));
        if (lineOut)
        {
            var bob = new Vector2(r.Right() - 14, py - 5 + (bubble != null ? 2 : MathF.Sin(time * 3)));
            Raylib.DrawLineV(tip, bob, Pal.Hex("ececdc"));
            float ph = time * 0.8f % 1f;
            Raylib.DrawEllipseLines((int)bob.X, (int)bob.Y + 2, 3 + ph * 7, 1.5f + ph * 3.5f, Pal.A(Color.White, 1 - ph));
            Raylib.DrawTexture(Art.T["bobber"], (int)bob.X - 3, (int)bob.Y - 3, Color.White);
        }
        if (bubble != null) Ui.Bubble(px, py - 19 - MathF.Abs(MathF.Sin(time * 8)) * 3, bubble, Pal.Red);
    }

    static void ReelBar(Rectangle r)
    {
        Sea(r);
        float fishX = 0.5f + 0.25f * MathF.Sin(time * 1.3f), barX = Math.Clamp(0.5f + 0.25f * MathF.Sin(time * 1.3f - 0.35f) - 0.22f, 0, 0.56f);
        var tr = new Rectangle(r.X + 4, r.CY() - 11, r.Width - 8, 16);
        Ui.RRect(tr.Inflate(1), Pal.Outline);
        Ui.RRect(tr, Pal.Hex("3a78a8"));
        var bar = new Rectangle((int)(tr.X + barX * tr.Width), tr.Y, (int)(tr.Width * 0.44f), 16);
        Raylib.DrawRectangleRec(bar, new Color(150, 220, 150, 150));
        Ui.Frame(bar, Pal.Hex("e8ffe8"));
        Raylib.DrawTextureRec(FishArt.Silhouette("sunny_snapper"), new Rectangle(0, 1, 24, 15), new Vector2((int)(tr.X + fishX * tr.Width) - 12, tr.Y + 1), Color.White);
        Ui.Bar(new Rectangle(tr.X, tr.Bottom() + 5, tr.Width, 4), time * 0.2f % 1f, Pal.Green);
    }

    static void FishingPage()
    {
        Cards(new[]
        {
            C("1. Cast", "Face the water. HOLD SPACE (or the mouse), then let go.", r =>
            {
                Angler(r, false);
                PowerBar(r.X + 20, r.Y + 8, MathF.Abs(MathF.Sin(time * 1.5f)));
            }, "Stop at the white mark for a PERFECT cast!"),
            C("2. Wait", "Your bobber floats until a fish comes by.", r => Angler(r, true)),
            C("3. Hook it!", "See a '!'? Quick, press SPACE!", r => Angler(r, true, "!")),
            C("4. Reel", "HOLD SPACE to push the green bar right, let go to drift left. Keep the fish inside!", ReelBar),
            C("Too heavy?", "Every rod has a MAX KG. Heavier fish SNAP your line.", r =>
            {
                Sea(r);
                Fish(r, "manta_ray", null, 2, 0, -4);
                Text.DrawOutlined("SNAP!", r.CX(), r.Bottom() - 14, Pal.Hex("ff9a8a"), Pal.Outline, 1, Align.Center);
            }),
            C("Hotspots", "Cast into sparkling bubbles for +50% luck and faster bites.", r =>
            {
                Sea(r);
                float ph = time * 0.8f % 1f;
                Raylib.DrawEllipseLines((int)r.CX(), (int)r.CY(), 6 + ph * 16, 3 + ph * 8, Pal.A(Pal.Hex("fffadc"), 1 - ph));
                for (int i = 0; i < 6; i++)
                {
                    float a = time * 1.5f + i * 1.05f;
                    Raylib.DrawRectangle((int)(r.CX() + MathF.Cos(a) * 10), (int)(r.CY() + 3 - (time * 12 + i * 5) % 14), 2, 2, i % 3 == 0 ? Pal.Gold : Color.White);
                }
            }),
        });
        Head("RARITIES: rarer fish are worth more and fight harder");
        if (!measure)
        {
            var picks = new[] { "Common", "Uncommon", "Rare", "Epic", "Legendary", "Mythic", "Exotic", "Secret" };
            float cw = (w - 9) / 4;
            for (int i = 0; i < picks.Length; i++)
            {
                var r = new Rectangle(x + i % 4 * (cw + 3), y + i / 4 * 35, cw, 32);
                var f = FishData.All.First(q => q.Rarity == picks[i]);
                Ui.Panel(r, Style.Inset, false);
                Raylib.DrawRectangle((int)r.X + 1, (int)r.Y + 1, (int)r.Width - 2, 2, Pal.Rarity(picks[i]));
                Fish(new Rectangle(r.X, r.Y + 4, r.Width, 16), f.Id, null, 1, 0, 0, i < 6);
                Text.Draw(picks[i], r.CX(), r.Y + 22, Pal.OnPaper(Pal.Rarity(picks[i])), 1, Align.Center);
            }
        }
        y += 72;
        Head("YOUR BESTIARY");
        BestiaryPage();
    }

    static string Where(string shop, int price) => shop is "start" or "story" or "quest" or "level" ? Items.ShopName(shop) : $"{Items.ShopName(shop)}: {price}c";

    static void RodsPage()
    {
        Cards(new[]
        {
            C("Pip's Tackle", "Your first rod shop, in Willowmere. Other islands sell stronger rods.", r =>
            {
                var n = S.W.Npcs.First(q => q.Key == "pip");
                Photo(r, n.X - 8, n.Y - 26);
            }),
            C("MAX KG matters most", "It's the heaviest fish a rod can hold.", r => { Fish(r, "sunny_snapper", null, 1, -22, 6); Fish(r, "manta_ray", null, 2, 12, 0); }),
        });
        Cards(Items.Rods.Select(rd =>
        {
            bool hide = rd.Secret && !P.Rods.Contains(rd.Id);
            if (hide) return C("??? (secret rod)", rd.SecretHint, r => Rod(r, rd, true));
            string kg = rd.MaxKg >= 99999 ? "ANY KG" : $"{rd.MaxKg:0} KG";
            return C($"{rd.Name}  {kg}", $"Luck +{rd.Luck * 100:0}%  Bites x{rd.Lure:0.0#}  " + (rd.Secret ? "Secret!" : Where(rd.Shop, rd.Price)), r => Rod(r, rd), rd.AbilityDesc);
        }).ToList());
    }

    static void Bait(Rectangle r, string color, float dx = 0, bool hide = false)
    {
        int cx = (int)(r.CX() + dx), cy = (int)r.CY() - 3;
        // a hook with a blob of bait on it
        Raylib.DrawRectangle(cx - 1, (int)r.Y, 2, cy - (int)r.Y + 8, Pal.Hex("8a8a90"));
        Raylib.DrawRing(new Vector2(cx - 5, cy + 8), 4, 6, 0, 180, 12, Pal.Hex("8a8a90"));
        Raylib.DrawCircle(cx, cy + 3, 8, Pal.Outline);
        Raylib.DrawCircle(cx, cy + 3, 7, hide ? Pal.Hex("6a5a5a") : Pal.Hex(color));
        if (hide) Text.Draw("?", cx, cy - 1, Pal.White, 1, Align.Center);
        else Raylib.DrawRectangle(cx - 4, cy - 1, 3, 2, Pal.A(Color.White, 0.7f));
    }

    static void BaitPage()
    {
        Para("Better bait means rarer fish. One is used up for every catch. Press Q to switch.");
        Cards(Items.Baits.Select(b =>
        {
            bool hide = b.Secret && !P.Baits.ContainsKey(b.Id);
            return hide ? C("??? (secret bait)", b.SecretHint, r => Bait(r, b.Color, 0, true))
                : C(b.Name, b.Desc, r => Bait(r, b.Color), b.Secret ? "Secret!" : $"{Items.ShopName(b.Shop)}: {b.Price}c for {b.Qty}", Pal.InkLight);
        }).ToList());
        Head("ITEMS");
        Cards(Items.Consumables.Where(i => i.Kind != "key").Select(it =>
            C(it.Name, it.Desc, r => Sprite(r, Art.Icons[it.Icon], 3), it.Price > 0 ? $"{Items.ShopName(it.Shop)}: {it.Price}c" : "Levels, bottles and quests", Pal.InkLight)).ToList());
        Cards(new[] { C("Bigger bags", "Upgrade it from inside the bag: up to 220 fish.", r => Sprite(r, Art.Icons["bag"], 3)) });
    }

    static void EnchantsPage()
    {
        var altar = S.W.Props.First(p => p.Kind == "altar");
        Cards(new[]
        {
            C("1. Wake the altar", $"The altar by the Lily Pond sleeps until you find {Session.AltarShards} Lens Shards.", r =>
                Photo(r, altar.X, altar.Y - 8, S.AltarAwake ? null : new Color(20, 20, 50, 90)),
                S.AltarAwake ? "It's awake!" : $"You have {S.ShardsFound}/{Session.AltarShards}"),
            C("2. Find a stone", "Enchantment Stones: levels, late quests and treasure, or 4000c from Willa and Orla.", r => Sprite(r, Art.Icons["relic"], 3)),
            C("3. Enchant!", "Equip a rod, press E at the altar and see what you get.", r => Rod(r, S.Rod, false, Pal.HSV(time * 0.2f, 0.5f, 1f))),
            C("Don't like it?", "Use another stone to roll again. The new one replaces the old.", r => { Sprite(r, Art.Icons["relic"], 2, -16); Sprite(r, Art.Icons["question"], 2, 14); }),
        });
        Head("POSSIBLE ENCHANTMENTS");
        Cards(Items.Enchants.Select(e => C(e.Name, e.Desc, r => Rod(r, S.Rod, false, Pal.Hex(e.Color)), e.Rarity, Pal.OnPaper(Pal.Rarity(e.Rarity)))).ToList());
    }

    static void Isles()
    {
        Cards(Guide.Islands.Select(i => C(i.name, i.desc, r =>
        {
            if (i.name == "Open Sea" || i.name == "Abyss Trench")
            {
                var c = i.name == "Open Sea" ? new Vector2(300 * 16, 280 * 16) : new Vector2((World.Trench.cx - World.Trench.rx + 2) * 16, World.Trench.cy * 16);
                Photo(r, c.X, c.Y);
                Sprite(r, Art.T["boat_rowboat_h"], 1, -12, MathF.Sin(time * 2));
            }
            else
            {
                var c = World.Spot(World.Islands.First(k => k.Name == i.name).Id, i.tx, i.ty);
                Photo(r, c.X, c.Y);
            }
            var q = World.Seals.FirstOrDefault(s => s.Title == i.name);
            if (q != null && !S.IsOpen(q)) { Raylib.DrawRectangleRec(r, new Color(24, 26, 60, 150)); Puffs(r, q.Kind); Pics.Icon("lock", r.CX(), r.CY(), 2); }
        }, i.fish, Pal.Hex("3a7aa8"))).ToList(), 2, 100, 62);
        Para("Storms, ice and fog close the later seas. Finish each island's golden star quest to clear the way to the next one.");
    }

    /// <summary>Clouds all round the edge of a picture.</summary>
    static void Puffs(Rectangle r, string kind)
    {
        var k = Render.SealLooks[kind];
        for (int i = 0; i < 26; i++)
        {
            float a = i / 26f * MathF.Tau + time * 0.1f, px = r.CX() + MathF.Cos(a) * r.Width * 0.52f, py = r.CY() + MathF.Sin(a) * r.Height * 0.54f;
            Raylib.DrawCircle((int)px, (int)py, 8 + i % 3 * 2, Pal.A(Pal.Hex(i % 2 == 0 ? k.c : k.b), 0.9f));
            Raylib.DrawCircle((int)px - 2, (int)py - 2, 4, Pal.A(Pal.Hex(k.d), 0.7f));
        }
    }

    static void VoyagePage()
    {
        Cards(new[]
        {
            C("Closed seas", "A wall of weather guards every later island. Your boat can't get through.", r => { Sea(r); Puffs(r, "mist"); Sprite(r, Art.T["boat_rowboat_h"], 1, 0, MathF.Sin(time * 2)); }),
            C("Clear the way", "Finish the golden star quest on your newest island and the next sea calms down.", r => { Sea(r); Pics.Icon("star", r.CX() - 18, r.CY(), 2); Pics.Icon("right", r.CX() + 2, r.CY()); Pics.Icon("map", r.CX() + 20, r.CY(), 2); }),
            C("Sea Legends", "Eight giants circle the isles. See a huge shadow? Cast right beside it!", r =>
            {
                Sea(r);
                FishArt.Draw("coral_empress", null, new Rectangle(r.CX() - 36 + MathF.Sin(time) * 6, r.CY() - 24, 72, 48), true, false, new Color(10, 24, 48, 130));
            }, "Bring a rod that can hold it."),
            C("The fight", "Empty its three hearts. It dives, bolts, spits ink... watch the red warning!", r => { ReelBar(r); for (int i = 0; i < 3; i++) Pics.Icon("heart", r.CX() - 14 + i * 14, r.Y + 7, 1, i < (int)time % 4 ? new Color(255, 255, 255, 60) : Color.White); }),
            C("Level rewards", "Every level pays coins, and many bring gear, clothes or a boat. See them with P.", r => { Sprite(r, Art.Icons["star"], 2, -18); Sprite(r, Art.Icons["coin"], 2, 2); Sprite(r, Art.Icons["shirt"], 2, 22); }),
            C("Rod stars", "Catch 10, 30, 75, 150 and 300 fish with a rod. Each star makes it stronger.", r =>
            {
                Rod(r, S.Rod);
                for (int i = 0; i < 5; i++) Raylib.DrawPoly(new Vector2(r.X + 12 + i * 12, r.Y + 8), 4, 4, 0, i <= (int)(time * 1.5f) % 6 - 1 ? Pal.Gold : Pal.PaperDark);
            }),
            C("Outfits", "Earn clothes from levels, quests and legends. Change at your mirror at home.", r =>
            {
                Grass(r);
                var fits = Items.Outfits;
                for (int i = 0; i < 3; i++) { var l = S.P.Look.Clone(); l.Outfit = fits[((int)(time * 0.7f) + i) % fits.Count].Id; People.Draw(l, Dir.Down, 0, r.X + 14 + i * 22, r.Bottom() - 9); }
            }),
            C("Friends", "Everyone clears their own way, so meet on an island you can all reach.", r => { Grass(r); Player(r.CX() - 14, r.Bottom() - 8, Dir.Right); Player(r.CX() + 14, r.Bottom() - 8, Dir.Left); }),
        });
        Head("THE SEA LEGENDS");
        Cards(Session.Legends.Select(l =>
        {
            bool won = S.LegendBeaten(l.Id), open = S.IsOpen(l.Seas);
            return C(won || open ? l.Fish.Name : "???", $"Near {l.Near}. Up to {l.Fish.WMax:0} kg.", r => { Sea(r); FishArt.Draw(l.Id, null, new Rectangle(r.CX() - 36, r.CY() - 24, 72, 48), !won); }, won ? "Beaten!" : null, Pal.Hex("4a9a4a"));
        }).ToList());
    }

    static void FunPage()
    {
        Cards(new[]
        {
            C("Boat races", "Sail between the flag buoys by a dock to start. Race your own ghost for medals!", r =>
            {
                Sea(r);
                float k = time * 0.35f % 1;
                Sprite(r, Art.T["boat_rowboat_h"], 1, -50 + k * 100 - 14, 2, new Color(190, 220, 255, 110));
                Sprite(r, Art.T["boat_rowboat_h"], 1, -50 + k * 100, 2);
                Ui.Icon(Art.Icons["flag"], r.CX() - 6, r.Y + 2); Ui.Icon(Art.Icons["flag"], r.CX() - 6, r.Bottom() - 14);
            }),
            C("Kick about", "Run into the beach ball. Keep it in the air, or score in the goal.", r =>
            {
                var b = S.W.Props.First(p => p.Kind == "goal");
                Photo(r, b.X, b.Y - 4);
                Ui.Icon(Art.Icons["ball"], r.CX() - 6 + MathF.Sin(time * 2) * 14, r.Bottom() - 17 - MathF.Abs(MathF.Sin(time * 4)) * 12);
            }),
            C("Show your feelings", "Press T, then 1-8. People nearby answer!", r =>
            {
                Grass(r);
                Player(r.CX(), r.Bottom() - 6, Dir.Down);
                Ui.IconBubble(r.CX(), r.Bottom() - 24, Session.Emotes[(int)time % Session.Emotes.Length]);
            }),
            C("Play with friends", "Press ESC, then Play with friends. Open a room and share the code!", r =>
            {
                Grass(r);
                float y = r.Bottom() - 6;
                Player(r.CX() - 20, y, Dir.Right); Player(r.CX() + 20, y, Dir.Left);
                Pics.Icon("heart", r.CX(), r.Y + 14 + MathF.Sin(time * 3) * 2);
            }),
            C("Bonk!", "Hold up a fish from your Bag, then press SPACE next to somebody.", r =>
            {
                Grass(r);
                bool hit = time % 1.4f > 0.9f;
                Player(r.CX() - 14, r.CY() + 14, Dir.Right);
                Fish(r, "sunny_snapper", null, 1, hit ? 6 : -8, hit ? 0 : -10);
                Pics.Head("pip", r.CX() + 18, r.CY() + 4 + (hit ? 3 : 0));
                if (hit) Pics.Icon("wow", r.CX() + 18, r.CY() - 12);
            }),
            C("Fireworks", "Buy a rocket, put it in your hotbar and press SPACE. Best at night.", r =>
            {
                Raylib.DrawRectangleRec(r, Pal.Hex("1a2050"));
                for (int b = 0; b < 2; b++)
                {
                    float k = (time * 0.7f + b * 0.5f) % 1;
                    for (int i = 0; i < 14; i++) { float a = i * 0.449f; Raylib.DrawRectangle((int)(r.CX() - 16 + b * 32 + MathF.Cos(a) * k * 20), (int)(r.CY() - 4 + b * 8 + MathF.Sin(a) * k * 20), 2, 2, Pal.A(Pal.HSV(i / 14f, 0.5f, 1), 1 - k)); }
                }
            }),
            C("Treasure maps", "Use one to see where X marks the spot. Stand on it and press E to dig.", r =>
            {
                Raylib.DrawRectangleRec(r, Pal.Hex("e2cc98"));
                for (int i = 0; i < 7; i++) Raylib.DrawRectangle((int)r.X + 8 + i * 6, (int)(r.Bottom() - 10 - i * 3 + MathF.Sin(i) * 3), 3, 2, Pal.Hex("a05a40"));
                Pics.Icon("x", r.X + 54, r.Y + 16, 2);
            }),
            C("Cook a fish", "Campfires turn a fish into a lucky meal. Rarer fish, more luck.", r =>
            {
                var f = S.W.Props.First(p => p.Kind == "campfire");
                Photo(r, f.X, f.Y - 8);
                Ui.Icon(Art.Icons["pan"], r.X + 4, r.Y + 4);
            }),
            C("Caves", "Dark doorways in the cliffs lead to caves with their own fish.", r =>
            {
                var p = S.W.Portals.First(q => q.In);
                Photo(r, p.Area.X + 9, p.Area.Y + 8);
            }),
            C("Geodes", "Crack them open in the caves. They grow back.", r =>
            {
                var g = S.W.Props.First(q => q.Kind == "geode");
                Photo(r, g.X, g.Y - 4);
                Ui.Bubble(r.CX(), r.CY() - 8 + MathF.Sin(time * 5) * 1.5f, "E");
            }),
            C("Fishing derby", "After his derby quest, Tobias lets you try again for a better medal.", r => { Sea(r); Ui.Icon(Art.Icons["clock"], r.X + 10, r.CY() - 12, 2); Ui.Icon(Art.Icons["trophy"], r.X + 40, r.CY() - 12, 2); }),
            C("Your records", "The board by Willow Dock keeps your best of everything.", r =>
            {
                var b = S.W.Props.First(q => q.Kind == "board");
                Photo(r, b.X, b.Y - 8);
            }),
        });
    }

    /// <summary>The things you find by wandering: hidden rods, baskets, crates, arcades, the ferry, the mountain.</summary>
    static void RoamPage()
    {
        Prop Find(Func<Prop, bool> f) => S.W.Props.FirstOrDefault(f);
        Cards(new[]
        {
            C("Hidden rods", "Some rods are tucked away: behind a waterfall, in a cave, up a mountain. Look for a glint and press E.", r =>
            {
                Raylib.DrawRectangleRec(r, Pal.Hex("4a6a7a"));
                for (int i = 0; i < 6; i++) Raylib.DrawRectangle((int)r.X + 8 + i * 10, (int)r.Y, 6, (int)r.Height, Pal.A(Pal.Hex("bfe6f0"), 0.35f + 0.2f * MathF.Sin(time * 4 + i)));
                Rod(r, Items.Rods.First(q => q.Shop == "hidden"), true);
                float k = time * 1.5f % 1;
                Pics.Icon("star", r.CX() + 16, r.Y + 10, 1, Pal.A(Color.White, MathF.Sin(k * MathF.PI)));
            }),
            C("Quick-buy baskets", "Baskets by the shops sell bait and drinks by the handful. Press E and pick how many.", r =>
            {
                var b = Find(q => q.Kind == "bulk");
                if (b != null) Photo(r, b.X, b.Y - 6); else Grass(r);
                Ui.Bubble(r.CX(), r.CY() - 12 + MathF.Sin(time * 5) * 1.5f, "E");
            }),
            C("Bait crates", "Fish them up or spot them on the shore. Wood, iron, gold and starlit: the rarer, the better the bait.", r =>
            {
                Sea(r);
                string[] ids = { "wood", "iron", "gold", "star" };
                for (int i = 0; i < 4; i++) Pics.Icon("crate_" + ids[i], r.X + 12 + i * 17, r.CY() + MathF.Sin(time * 2 + i) * 2);
            }, "Open one from your hotbar."),
            C("Things grow back", "Chests, crates and finds come back after a while, so the isles are worth a second look.", r =>
            {
                Grass(r);
                var c = Find(q => q.Kind == "chest");
                if (c != null) Photo(r, c.X, c.Y - 6);
                Ui.Icon(Art.Icons["clock"], r.X + 3, r.Y + 3);
            }),
            C("Arcades", "Coral Cay and Lantern Isle have arcades: games of skill, not luck. Win tickets for prizes.", r =>
            {
                var a = Find(q => q.Tex.Id == Art.T["arcade"].Id);
                if (a != null) Photo(r, a.X, a.Y - 24, new Color(30, 20, 70, 70)); else Raylib.DrawRectangleRec(r, Pal.Hex("2a2050"));
            }, "Five plays a day.", Purple),
            C("The ferry", "Every harbour has a ferry to islands you've visited before. Your boat comes with you.", r =>
            {
                Sea(r);
                Pics.Icon("ferry", r.X + 10 + (time * 12 % (r.Width - 20)), r.CY(), 2);
            }),
            C("Climbing the mountain", "On Frostpine, walk round the mountain to climb it. Just keep walking: at the end of a stretch you go round the back on your own.", r =>
            {
                Raylib.DrawRectangleRec(r, Pal.Hex("bfe0f0"));
                float bx = r.CX(), by = r.Bottom() - 4, hw = r.Width * 0.42f, top = r.Y + 6;
                Raylib.DrawTriangle(new Vector2(bx, top), new Vector2(bx - hw, by), new Vector2(bx + hw, by), Pal.Hex("7a8aa0"));
                Raylib.DrawTriangle(new Vector2(bx, top), new Vector2(bx - hw * 0.28f, top + (by - top) * 0.28f), new Vector2(bx + hw * 0.28f, top + (by - top) * 0.28f), Pal.Hex("f4f8fc"));
                // the path zig-zags up, dotted where it goes round the back
                Vector2 Leg(int i) { float k = i / 4f; float w = hw * (1 - k) * 0.85f; return new Vector2(bx + (i % 2 == 0 ? -w : w), by - 3 - k * (by - top - 8)); }
                for (int i = 0; i < 4; i++)
                {
                    var a = Leg(i); var b = Leg(i + 1);
                    for (float t = 0; t < 1; t += 0.06f) if (i % 2 == 0 || (int)(t * 16) % 2 == 0) Raylib.DrawRectangle((int)(a.X + (b.X - a.X) * t), (int)(a.Y + (b.Y - a.Y) * t), 2, 1, Pal.Hex("e8dcc0"));
                }
                float pk = time * 0.25f % 1; int leg = (int)(pk * 4); var p0 = Leg(leg); var p1 = Leg(leg + 1); float f = pk * 4 - leg;
                int wx = (int)(p0.X + (p1.X - p0.X) * f), wy = (int)(p0.Y + (p1.Y - p0.Y) * f);
                Raylib.DrawRectangle(wx - 1, wy - 6, 3, 4, Pal.Hex("4a8a6a")); Raylib.DrawRectangle(wx - 1, wy - 8, 3, 2, Pal.Hex("f0c8a0"));
                Raylib.DrawRectangle(wx - 2, wy - 9, 5, 1, Pal.Hex("e8c050")); Raylib.DrawRectangle(wx - 1, wy - 2, 1, 2, Pal.Hex("3a4a6a")); Raylib.DrawRectangle(wx + 1, wy - 2, 1, 2, Pal.Hex("3a4a6a"));
                if (leg % 2 == 1) Raylib.DrawRectangle(wx - 2, wy - 9, 5, 9, new Color(122, 138, 160, 130));
                Keys(new Rectangle(r.Right() - 30, r.Y + 2, 14, 12), "A"); Keys(new Rectangle(r.Right() - 15, r.Y + 2, 14, 12), "D");
            }, "Take the sled at the top to zoom back down."),
            C("The Shell Casino", "North of the square on Coral Cay. Vera runs roulette, blackjack and Casino Hold'em poker.", r =>
            {
                var a = Find(q => q.Tex.Id == Art.T["casino"].Id);
                if (a != null) Photo(r, a.X, a.Y - 64); else Raylib.DrawRectangleRec(r, Pal.Hex("1f6a4a"));
            }, "Bets from 10 to 5,000 coins.", Purple),
            C("Giants together", "When a friend hooks a sea giant, stand close and press E when the rings meet to heave with them.", r =>
            {
                Sea(r);
                Player(r.CX() - 18, r.Bottom() - 4, Dir.Up, (int)(time * 6) % 2); Player(r.CX() + 18, r.Bottom() - 4, Dir.Up, (int)(time * 6 + 1) % 2);
                Pics.Icon("heart", r.CX(), r.Y + 12 + MathF.Sin(time * 4) * 2);
            }, "Each angler gets their own win."),
        });
    }

    static void WeatherPage()
    {
        var v = World.Spot("willow", 1, 8);
        void Scene(Rectangle r, Color? tint) { Photo(r, v.X, v.Y + 40, tint); }
        Cards(new[]
        {
            C("Day", "6:00 to 20:00. A whole day lasts 12 minutes.", r => { Scene(r, null); Ui.Icon(Art.Icons["sun"], r.X + 3, r.Y + 3); }),
            C("Night", "Different fish come out after dark!", r => { Scene(r, new Color(20, 22, 70, 140)); Ui.Icon(Art.Icons["moon"], r.X + 3, r.Y + 3); }),
            C("Cloudy", "Calm and cozy.", r => { Scene(r, new Color(60, 70, 90, 60)); Ui.Icon(Art.Icons["cloud"], r.X + 3, r.Y + 3); }),
            C("Rain", "Fish bite 30% faster.", r =>
            {
                Scene(r, new Color(40, 60, 100, 70));
                for (int i = 0; i < 22; i++)
                {
                    int rx = (int)(r.X + (i * 37 + 200 - time * 20 % 37) % r.Width), ry = (int)(r.Y + (i * 31 + time * 110) % r.Height);
                    Raylib.DrawLine(rx, ry, rx - 2, ry + 6, new Color(175, 205, 235, 190));
                }
                Ui.Icon(Art.Icons["rain"], r.X + 3, r.Y + 3);
            }),
            C("Fog", "Something ancient wakes in the Abyss Trench...", r => { Scene(r, new Color(200, 205, 215, 150)); Ui.Icon(Art.Icons["fog"], r.X + 3, r.Y + 3); }),
            C("Starfall", "A rare night of falling stars. Starfall fish go wild!", r =>
            {
                Scene(r, new Color(30, 22, 80, 150));
                for (int i = 0; i < 4; i++)
                {
                    float k = (time * 0.6f + i * 0.27f) % 1f;
                    float sx = r.Right() - 4 - i * 14 - k * 24, sy = r.Y + k * 40;
                    Raylib.DrawLineV(new Vector2(sx, sy), new Vector2(sx + 8, sy - 6), Pal.A(Pal.Hex("fff4c8"), 1 - k));
                }
                Ui.Icon(Art.Icons["starfall"], r.X + 3, r.Y + 3);
            }),
            C("Rest by the campfire", "Skip to morning, evening or midnight.", r => { var f = S.W.Props.First(p => p.Kind == "campfire"); Photo(r, f.X, f.Y - 4); }),
            C("Charms", "Use one to change the weather right away.", r => { Sprite(r, Art.Icons["rain"], 2, -20); Sprite(r, Art.Icons["sun"], 2, 0, -4); Sprite(r, Art.Icons["star"], 2, 20); }),
        });
    }

    static void MutationsPage()
    {
        Para("Sometimes a fish is special! Mutated fish look different and sell for a lot more.");
        var src = new Dictionary<string, string>
        {
            ["Albino"] = "Anywhere", ["Shiny"] = "Anywhere", ["Giant"] = "Anywhere. Much heavier!", ["Golden"] = "Anywhere, rare", ["Frosty"] = "Frostpine only",
            ["Scorched"] = "Ember Caldera only", ["Blossom"] = "Lantern Isle only", ["Ghostly"] = "Hollow Reach only", ["Ancient"] = "Old Thalassa only", ["Abyssal"] = "Abyss Trench only", ["Starry"] = "Starfall Pool only", ["Rainbow"] = "Anywhere, very rare!", ["Celestial"] = "Almost never seen...",
        };
        var cards = new List<Card> { C("Normal", "What it usually looks like.", r => { Sea(r); Fish(r, "lily_perch"); }, "x1 value") };
        cards.AddRange(Items.Mutations.Select(m => C(m.Key, src.GetValueOrDefault(m.Key, "Anywhere"), r => { Sea(r); Fish(r, "lily_perch", m.Key, m.Key == "Giant" ? 3 : 2); }, $"x{m.Value.mult:0.#} value")));
        cards.Add(C("Want more?", "The Coral and Prism rods, Reef Squid, Grave Moss and luck all help.", r => { Bait(r, Items.BaitById["reef"].Color, -18); Sprite(r, Art.Icons["sparkle"], 2, 14); }));
        Cards(cards);
    }

    static void BoatsPage()
    {
        Cards(new[]
        {
            C("Your boat", "It's tied up at the end of Willow Dock. Press E next to it to climb in.", r =>
            {
                var d = S.W.Docks[0];
                Photo(r, d.Moor.X, d.Moor.Y - 12);
                var t = Art.T["boat_rowboat_" + (d.MoorVertical ? "v" : "h")];
                Sprite(r, t, 1, 0, 12 + MathF.Sin(time * 2));
                Ui.Bubble(r.CX(), r.CY() + 4, "E");
            }),
            C("Sailing", "WASD steers. Press E next to any shore or dock to hop out.", r =>
            {
                Sea(r);
                float bx = MathF.Sin(time * 0.8f) * 8, by = MathF.Sin(time * 2);
                Sprite(r, Art.T["boat_rowboat_h"], 1, bx, by + 4);
                People.Draw(S.Pl.Look, Dir.Right, People.Row + (int)(time * 2) % 2, r.CX() + bx - 2, r.CY() + by + 8, 31);
            }),
            C("Catch the wind", "Hold SHIFT for a burst of speed. The wind comes back by itself.", r =>
            {
                Sea(r);
                for (int i = 0; i < 5; i++) { float k = (time * 1.8f + i * 0.21f) % 1; Raylib.DrawRectangle((int)(r.Right() - k * r.Width), (int)r.Y + 5 + i * 9, 14, 1, Pal.A(Color.White, 0.7f)); }
                Sprite(r, Art.T["boat_rowboat_h"], 1, MathF.Sin(time * 2) * 5, 3);
                Ui.KeyCap("SHIFT", r.X + 4, r.Y + 3);
            }),
            C("Things at sea", "Sail over crates, barrels and bottles to scoop them up.", r =>
            {
                var t = Art.T["boat_rowboat_h"];
                Sea(r);
                float k = time * 0.4f % 1;
                Sprite(r, t, 1, -18 + k * 26, 4);
                if (k < 0.7f) Ui.Icon(Art.Icons["chest"], r.Right() - 22, r.CY() - 4 + MathF.Sin(time * 3)); else Text.DrawOutlined("+24c", r.Right() - 18, r.CY() - 8 - (k - 0.7f) * 20, Pal.Gold, Pal.Outline, 1, Align.Center);
            }),
            C("Lost your boat?", "Open your Bag, pick Boats and click 'Call boat here'. It works anywhere!", r =>
            {
                Sea(r);
                Raylib.DrawRectangleRec(new Rectangle(r.X, r.Y, 22, r.Height), Pal.Hex("ecd29a"));
                Player(r.X + 12, r.CY() + 12, Dir.Right);
                float k = Math.Min(1, time * 0.4f % 1.5f);
                Sprite(r, Art.T["boat_rowboat_h"], 1, 50 - 44 * k, 6);
                Ui.Bubble(r.X + 13, r.CY() - 6, "Hey!");
            }),
            C("Swimming", "Swim anywhere except lava and the Starfall lake. Boats are much faster. In your boat, press E far from shore to jump in.", r =>
            {
                Sea(r);
                float b = MathF.Sin(time * 4) * 0.8f;
                People.Draw(S.Pl.Look, Dir.Down, 0, r.CX(), r.CY() + 17 + b, 19);
                Raylib.DrawRectangle((int)r.CX() - 6, (int)r.CY() + 2, 12, 1, Color.White);
                float ph = time * 1.2f % 1f;
                Raylib.DrawEllipseLines((int)r.CX(), (int)r.CY() + 2, 8 + ph * 8, 3 + ph * 3, Pal.A(Color.White, 1 - ph));
            }),
        });
        Head("ALL BOATS");
        Cards(Items.Boats.OrderBy(b => b.Speed).Select(b =>
        {
            bool hide = b.Secret && !P.Boats.Contains(b.Id);
            return C(hide ? "???" : b.Name, hide ? "A very secret boat." : $"Speed {b.Speed:0}", r => { Sea(r); Sprite(r, Art.T[$"boat_{b.Id}_h"], 1, 0, MathF.Sin(time * 2 + b.Speed), hide ? Color.Black : null); },
                hide ? null : b.Secret ? "Secret!" : Where(b.Shop, b.Price), Pal.InkLight);
        }).ToList());
    }

    static void BestiaryPage()
    {
        string key = Game.Settings.KeyBestiary > 0 ? $" Press {Key(Game.Settings.KeyBestiary)} to open it." : "";
        Cards(new[]
        {
            C("Your fish book", "Every species you catch is added to it." + key, r => Sprite(r, Art.Icons["book"], 3)),
            C("Not caught yet", "Dark shapes show what's missing. Click one for a hint!", r => Fish(r, "moonlit_koi", null, 2, 0, 0, false)),
            C("Caught!", "See its best weight, value and mutations.", r => Fish(r, "lily_perch")),
            C("Finish a page", "Catch every fish in a zone for a prize and +25% luck there, forever.", r => Sprite(r, Art.Icons["trophy"], 3)),
            C("Milestones", "Rewards for 10, 25, 40 species and more: coins, hats and even a secret rod.", r => { Sprite(r, Art.Icons["hat"], 2, -16); Sprite(r, Art.Icons["coin"], 2, 14); }),
        });
    }
}

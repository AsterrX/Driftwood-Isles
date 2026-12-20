using System.Numerics;
using Raylib_cs;

namespace Driftwood;

/// <summary>The picture guide: every entry is a small picture (real sprites, or a live crop of the world) with a caption of a few words.</summary>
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
            case "Gear": GearPage(); break;
            case "Isles": Isles(); break;
            case "Legends": LegendsPage(); break;
            case "Fun": FunPage(); break;
        }
    }

    // ------------------------------------------------------------------ layout
    static void Head(string s)
    {
        if (!measure) Text.Draw(s, x, y + 3, Pal.Ink);
        y += 15;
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



    // Every caption is a few words: the picture does the explaining.

    static void Basics()
    {
        var set = Game.Settings;
        string menuKeys = string.Join("  ", new[] { ("Bag", set.KeyBag), ("Fish", set.KeyBestiary), ("Map", set.KeyMap), ("Quests", set.KeyQuests) }
            .Where(m => m.Item2 > 0).Select(m => $"{m.Item1} {Key(m.Item2)}"));
        Cards(new[]
        {
            C("Walk", "WASD or arrows.", r =>
            {
                Grass(r);
                int f = 1 + (int)(time * 6) % 2;
                Player(r.X + 16, r.CY() + 8, Dir.Right, f);
                Ui.KeyCap("W", r.X + 44, r.Y + 11);
                Ui.KeyCap("A", r.X + 33, r.Y + 25); Ui.KeyCap("S", r.X + 45, r.Y + 25); Ui.KeyCap("D", r.X + 56, r.Y + 25);
            }),
            C("Use", "E near people and things.", r =>
            {
                var c = S.W.Props.First(p => p.Kind == "cat");
                Photo(r, c.X + 8, c.Y - 8);
                Ui.Bubble(r.CX() - 8, r.CY() - 4 + MathF.Sin(time * 5) * 1.5f, "E");
            }),
            C("Quests", "Follow the '!'.", r =>
            {
                var n = S.W.Npcs.First(q => q.Key == "pip");
                Photo(r, n.X, n.Y - 8);
                Text.DrawOutlined("!", r.CX(), r.CY() - 18 + MathF.Sin(time * 4) * 1.5f, Pal.Hex("f0d890"), Pal.Outline, 1, Align.Center);
                Ui.Icon(Art.Icons["star"], r.X + 4, r.Y + 4);
            }),
            C("Sell", "Marla buys your fish.", r =>
            {
                var n = S.W.Npcs.First(q => q.Key == "marla");
                Photo(r, n.X - 22, n.Y - 14);
            }),
            C("Hotbar", "1-0 picks, SPACE uses.", r => Slots(r, new[] { "rod:willow", "item:luck_tea", "menu:bag" }, 0)),
            C("Menus", menuKeys, r =>
            {
                int i = 0;
                foreach (var ic in new[] { "bag", "book", "map", "quest" }) { Ui.Icon(Art.Icons[ic], r.X + 9 + i % 2 * 30, r.Y + 1 + i / 2 * 22, 2); i++; }
            }),
            C("Skills", "A point every level. P.", r =>
            {
                string[] ics = { "reel", "clover", "muscle", "coin", "boot", "wheel" };
                for (int i = 0; i < 6; i++) Ui.Icon(Art.Icons[ics[i]], r.X + 11 + i % 3 * 20, r.Y + 8 + i / 3 * 18);
            }),
            C("Your boat", "E to hop in. SHIFT for speed.", r =>
            {
                var d = S.W.Docks[0];
                Photo(r, d.Moor.X, d.Moor.Y - 12);
                var t = Art.T["boat_rowboat_" + (d.MoorVertical ? "v" : "h")];
                Sprite(r, t, 1, 0, 12 + MathF.Sin(time * 2));
                Ui.Bubble(r.CX(), r.CY() + 4, "E");
            }),
            C("Lost your boat?", "Bag > Boats > Call.", r =>
            {
                Sea(r);
                Raylib.DrawRectangleRec(new Rectangle(r.X, r.Y, 22, r.Height), Pal.Hex("ecd29a"));
                Player(r.X + 12, r.CY() + 12, Dir.Right);
                float k = Math.Min(1, time * 0.4f % 1.5f);
                Sprite(r, Art.T["boat_rowboat_h"], 1, 50 - 44 * k, 6);
            }),
            C("Pause", "ESC. It saves by itself.", r => Keys(r, "ESC")),
        });
    }

    static void FishingPage()
    {
        var v = World.Spot("willow", 1, 8);
        Cards(new[]
        {
            C("1. Cast", "Hold SPACE, let go.", r =>
            {
                Angler(r, false);
                PowerBar(r.X + 20, r.Y + 8, MathF.Abs(MathF.Sin(time * 1.5f)));
            }, "White mark: PERFECT!"),
            C("2. Hook", "'!' means SPACE, quick!", r => Angler(r, true, "!")),
            C("3. Reel", "Keep the fish in the green.", ReelBar),
            C("Too heavy?", "Over MAX KG snaps the line.", r =>
            {
                Sea(r);
                Fish(r, "manta_ray", null, 2, 0, -4);
                Text.DrawOutlined("SNAP!", r.CX(), r.Bottom() - 14, Pal.Hex("ff9a8a"), Pal.Outline, 1, Align.Center);
            }),
            C("Hotspots", "Cast in the bubbles.", r =>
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
            C("Bait", "Better bait, rarer fish. Q.", r => { Bait(r, "e08a9a", -14); Bait(r, "ffd040", 14); }),
            C("Night & weather", "Other fish come out.", r => { Photo(r, v.X, v.Y + 40, new Color(20, 22, 70, 140)); Ui.Icon(Art.Icons["moon"], r.X + 3, r.Y + 3); }),
            C("Fish book", "Shadows show what's missing.", r => Fish(r, "moonlit_koi", null, 2, 0, 0, false)),
        });
        Head("RARITIES");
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
    }

    static string Where(string shop, int price) => shop is "start" or "story" or "quest" or "level" ? Items.ShopName(shop) : $"{Items.ShopName(shop)}: {price}c";

    static void GearPage()
    {
        var altar = S.W.Props.First(p => p.Kind == "altar");
        Cards(new[]
        {
            C("Enchant", $"{Session.AltarShards} Lens Shards wake the altar. Then use a stone.", r =>
                Photo(r, altar.X, altar.Y - 8, S.AltarAwake ? null : new Color(20, 20, 50, 90))),
            C("Mutations", "Rare looks sell for more.", r => { Sea(r); Fish(r, "lily_perch", "Golden"); }),
        });
        Head("RODS");
        Cards(Items.Rods.Select(rd =>
        {
            bool hide = rd.Secret && !P.Rods.Contains(rd.Id);
            if (hide) return C("???", rd.SecretHint, r => Rod(r, rd, true));
            string kg = rd.MaxKg >= 99999 ? "ANY KG" : $"{rd.MaxKg:0} KG";
            return C($"{rd.Name}  {kg}", rd.Secret ? "Secret!" : Where(rd.Shop, rd.Price), r => Rod(r, rd));
        }).ToList());
        Head("BAIT");
        Cards(Items.Baits.Select(b =>
        {
            bool hide = b.Secret && !P.Baits.ContainsKey(b.Id);
            return hide ? C("???", b.SecretHint, r => Bait(r, b.Color, 0, true))
                : C(b.Name, b.Secret ? "Secret!" : $"{Items.ShopName(b.Shop)}: {b.Price}c", r => Bait(r, b.Color));
        }).ToList());
    }

    static void Isles()
    {
        Cards(new[]
        {
            C("Closed seas", "A gold-star quest opens the next one.", r => { Sea(r); Puffs(r, "mist"); Sprite(r, Art.T["boat_rowboat_h"], 1, 0, MathF.Sin(time * 2)); }),
        });
        Cards(Guide.Islands.Select(i => C(i.name, null, r =>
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
    }

    static void LegendsPage()
    {
        Cards(new[]
        {
            C("Find one", "Cast beside the huge shadow.", r =>
            {
                Sea(r);
                FishArt.Draw("coral_empress", null, new Rectangle(r.CX() - 36 + MathF.Sin(time) * 6, r.CY() - 24, 72, 48), true, false, new Color(10, 24, 48, 130));
            }),
            C("Fight it", "Empty three hearts.", r => { ReelBar(r); for (int i = 0; i < 3; i++) Pics.Icon("heart", r.CX() - 14 + i * 14, r.Y + 7, 1, i < (int)time % 4 ? new Color(255, 255, 255, 60) : Color.White); }),
            C("Together", "E when the rings meet.", r =>
            {
                Sea(r);
                Player(r.CX() - 18, r.Bottom() - 4, Dir.Up, (int)(time * 6) % 2); Player(r.CX() + 18, r.Bottom() - 4, Dir.Up, (int)(time * 6 + 1) % 2);
                Pics.Icon("heart", r.CX(), r.Y + 12 + MathF.Sin(time * 4) * 2);
            }),
            C("Rod stars", "More catches, stronger rod.", r =>
            {
                Rod(r, S.Rod);
                for (int i = 0; i < 5; i++) Raylib.DrawPoly(new Vector2(r.X + 12 + i * 12, r.Y + 8), 4, 4, 0, i <= (int)(time * 1.5f) % 6 - 1 ? Pal.Gold : Pal.PaperDark);
            }),
        });
        Head("THE EIGHT");
        Cards(Session.Legends.Select(l =>
        {
            bool won = S.LegendBeaten(l.Id), open = S.IsOpen(l.Seas);
            return C(won || open ? l.Fish.Name : "???", $"Near {l.Near}", r => { Sea(r); FishArt.Draw(l.Id, null, new Rectangle(r.CX() - 36, r.CY() - 24, 72, 48), !won); }, won ? "Beaten!" : null, Pal.Hex("4a9a4a"));
        }).ToList());
    }

    static void FunPage()
    {
        Prop Find(Func<Prop, bool> f) => S.W.Props.FirstOrDefault(f);
        Cards(new[]
        {
            C("Friends", "ESC > Play with friends.", r =>
            {
                Grass(r);
                float y = r.Bottom() - 6;
                Player(r.CX() - 20, y, Dir.Right); Player(r.CX() + 20, y, Dir.Left);
                Pics.Icon("heart", r.CX(), r.Y + 14 + MathF.Sin(time * 3) * 2);
            }),
            C("Boat races", "Sail through the buoys.", r =>
            {
                Sea(r);
                float k = time * 0.35f % 1;
                Sprite(r, Art.T["boat_rowboat_h"], 1, -50 + k * 100 - 14, 2, new Color(190, 220, 255, 110));
                Sprite(r, Art.T["boat_rowboat_h"], 1, -50 + k * 100, 2);
                Ui.Icon(Art.Icons["flag"], r.CX() - 6, r.Y + 2); Ui.Icon(Art.Icons["flag"], r.CX() - 6, r.Bottom() - 14);
            }),
            C("Bonk!", "Hold a fish. SPACE.", r =>
            {
                Grass(r);
                bool hit = time % 1.4f > 0.9f;
                Player(r.CX() - 14, r.CY() + 14, Dir.Right);
                Fish(r, "sunny_snapper", null, 1, hit ? 6 : -8, hit ? 0 : -10);
                Pics.Head("pip", r.CX() + 18, r.CY() + 4 + (hit ? 3 : 0));
                if (hit) Pics.Icon("wow", r.CX() + 18, r.CY() - 12);
            }),
            C("Feelings", "T, then 1-8.", r =>
            {
                Grass(r);
                Player(r.CX(), r.Bottom() - 6, Dir.Down);
                Ui.IconBubble(r.CX(), r.Bottom() - 24, Session.Emotes[(int)time % Session.Emotes.Length]);
            }),
            C("Beach ball", "Kick it in the goal.", r =>
            {
                var b = S.W.Props.First(p => p.Kind == "goal");
                Photo(r, b.X, b.Y - 4);
                Ui.Icon(Art.Icons["ball"], r.CX() - 6 + MathF.Sin(time * 2) * 14, r.Bottom() - 17 - MathF.Abs(MathF.Sin(time * 4)) * 12);
            }),
            C("Fireworks", "Best at night.", r =>
            {
                Raylib.DrawRectangleRec(r, Pal.Hex("1a2050"));
                for (int b = 0; b < 2; b++)
                {
                    float k = (time * 0.7f + b * 0.5f) % 1;
                    for (int i = 0; i < 14; i++) { float a = i * 0.449f; Raylib.DrawRectangle((int)(r.CX() - 16 + b * 32 + MathF.Cos(a) * k * 20), (int)(r.CY() - 4 + b * 8 + MathF.Sin(a) * k * 20), 2, 2, Pal.A(Pal.HSV(i / 14f, 0.5f, 1), 1 - k)); }
                }
            }),
            C("The mountain", "W and S at the bends.", r =>
            {
                Raylib.DrawRectangleRec(r, Pal.Hex("bfe0f0"));
                float bx = r.CX(), by = r.Bottom() - 4, hw = r.Width * 0.42f, top = r.Y + 6;
                Raylib.DrawTriangle(new Vector2(bx, top), new Vector2(bx - hw, by), new Vector2(bx + hw, by), Pal.Hex("7a8aa0"));
                Raylib.DrawTriangle(new Vector2(bx, top), new Vector2(bx - hw * 0.28f, top + (by - top) * 0.28f), new Vector2(bx + hw * 0.28f, top + (by - top) * 0.28f), Pal.Hex("f4f8fc"));
                Keys(new Rectangle(r.Right() - 30, r.Y + 2, 14, 12), "W"); Keys(new Rectangle(r.Right() - 15, r.Y + 2, 14, 12), "S");
            }, "Sled back down!"),
            C("Treasure", "X marks the spot. E digs.", r =>
            {
                Raylib.DrawRectangleRec(r, Pal.Hex("e2cc98"));
                for (int i = 0; i < 7; i++) Raylib.DrawRectangle((int)r.X + 8 + i * 6, (int)(r.Bottom() - 10 - i * 3 + MathF.Sin(i) * 3), 3, 2, Pal.Hex("a05a40"));
                Pics.Icon("x", r.X + 54, r.Y + 16, 2);
            }),
            C("Hidden rods", "Look for a glint.", r =>
            {
                Raylib.DrawRectangleRec(r, Pal.Hex("4a6a7a"));
                for (int i = 0; i < 6; i++) Raylib.DrawRectangle((int)r.X + 8 + i * 10, (int)r.Y, 6, (int)r.Height, Pal.A(Pal.Hex("bfe6f0"), 0.35f + 0.2f * MathF.Sin(time * 4 + i)));
                Rod(r, Items.Rods.First(q => q.Shop == "hidden"), true);
            }),
            C("Crates", "Open them from your hotbar.", r =>
            {
                Sea(r);
                string[] ids = { "wood", "iron", "gold", "star" };
                for (int i = 0; i < 4; i++) Pics.Icon("crate_" + ids[i], r.X + 12 + i * 17, r.CY() + MathF.Sin(time * 2 + i) * 2);
            }),
            C("Cooking", "Campfire: a lucky meal.", r =>
            {
                var f = S.W.Props.First(p => p.Kind == "campfire");
                Photo(r, f.X, f.Y - 8);
                Ui.Icon(Art.Icons["pan"], r.X + 4, r.Y + 4);
            }),
            C("Caves", "Their own fish and geodes.", r =>
            {
                var p = S.W.Portals.First(q => q.In);
                Photo(r, p.Area.X + 9, p.Area.Y + 8);
            }),
            C("Arcades", "Skill games, ticket prizes.", r =>
            {
                var a = Find(q => q.Tex.Id == Art.T["arcade"].Id);
                if (a != null) Photo(r, a.X, a.Y - 24, new Color(30, 20, 70, 70)); else Raylib.DrawRectangleRec(r, Pal.Hex("2a2050"));
            }),
            C("Casino", "Coral Cay, north square.", r =>
            {
                var a = Find(q => q.Tex.Id == Art.T["casino"].Id);
                if (a != null) Photo(r, a.X, a.Y - 64); else Raylib.DrawRectangleRec(r, Pal.Hex("1f6a4a"));
            }),
            C("Ferry", "To isles you've visited.", r =>
            {
                Sea(r);
                Pics.Icon("ferry", r.X + 10 + (time * 12 % (r.Width - 20)), r.CY(), 2);
            }),
            C("Records", "The board by Willow Dock.", r =>
            {
                var b = S.W.Props.First(q => q.Kind == "board");
                Photo(r, b.X, b.Y - 8);
            }),
        });
    }
}

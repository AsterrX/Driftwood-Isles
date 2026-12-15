using System.Numerics;
using Raylib_cs;

namespace Driftwood;

/// <summary>The Enchanting Altar: spend an Enchantment Stone to roll a random enchantment on the equipped rod.</summary>
public class EnchantMenu : Menu
{
    float rollT = -1, tickT;
    EnchantDef result;
    int shown;

    public EnchantMenu(Session s) : base(s) { }

    protected override void Draw(float dt)
    {
        var r = Ui.Panel(Big);
        Ui.Title(r, "ENCHANTING ALTAR");
        bool rolling = rollT >= 0 && rollT < 1.8f;
        if (!rolling && (Ui.CloseButton(r) || Esc())) { Close(); return; }

        // ---- left: the rod
        var left = new Rectangle(r.X + 10, r.Y + 32, 190, r.Height - 40);
        Ui.Panel(left, Style.Inset, false);
        var rod = S.Rod;
        float cx = left.CX(), cy = left.Y + 50;
        float glow = 0.5f + 0.5f * MathF.Sin(T * 3);
        var cur = S.Enchant;
        var gc = cur != null ? Pal.Hex(cur.Color) : Pal.Hex("b89cff");
        for (int i = 0; i < 3; i++) Raylib.DrawCircle((int)cx, (int)cy, 34 - i * 9, Pal.A(gc, (0.12f + i * 0.08f) * (rolling ? 1.6f : 1f) * (0.7f + 0.3f * glow)));
        Raylib.DrawLineEx(new Vector2(cx - 26, cy + 22), new Vector2(cx + 24, cy - 24), 5, Pal.Outline);
        Raylib.DrawLineEx(new Vector2(cx - 26, cy + 22), new Vector2(cx + 24, cy - 24), 3, Pal.Hex(rod.Color));
        Raylib.DrawLineV(new Vector2(cx + 24, cy - 24), new Vector2(cx + 27, cy + 14), Pal.Hex(rod.LineA));
        Raylib.DrawCircle((int)cx - 16, (int)cy + 14, 4, Pal.Hex("8a8a90"));
        if (rolling)
            for (int i = 0; i < 8; i++)
            {
                float a = T * 4 + i * 0.785f;
                Raylib.DrawRectangle((int)(cx + MathF.Cos(a) * 36), (int)(cy + MathF.Sin(a) * 26), 2, 2, Pal.HSV(i / 8f, 0.4f, 1f));
            }
        float y = left.Y + 92;
        Text.Draw(rod.Name, cx, y, Pal.Ink, 1, Align.Center); y += 13;
        if (rolling)
        {
            tickT -= dt;
            if (tickT <= 0)
            {
                tickT = 0.05f + rollT * 0.08f;
                shown = Util.RandI(0, Items.Enchants.Count - 1);
                Snd.Play("tick", 1.4f);
            }
            var e = Items.Enchants[shown];
            Text.Draw(e.Name, cx, y, Pal.OnPaper(Pal.Hex(e.Color)), 1, Align.Center);
            rollT += dt;
            if (rollT >= 1.8f)
            {
                bool rare = result.Rarity is "Epic" or "Legendary" or "Mythic";
                Snd.Play(rare ? "catch_legend" : "levelup");
                S.Toast($"Your {rod.Name} is now {result.Name}! {result.Desc}", Pal.Hex(result.Color), "relic");
            }
        }
        else if (cur != null)
        {
            Text.Draw(cur.Name.ToUpper(), cx, y, Pal.OnPaper(Pal.Hex(cur.Color)), 1, Align.Center); y += 11;
            Text.Draw(cur.Rarity.ToUpper(), cx, y, Pal.InkLight, 1, Align.Center); y += 12;
            y += Text.DrawWrapped(cur.Desc, left.X + 8, y, (int)left.Width - 16, Pal.Ink);
        }
        else { Text.Draw("Not enchanted yet", cx, y, Pal.InkLight, 1, Align.Center); }
        int relics = S.P.Item("relic");
        Ui.Icon(Art.Icons["relic"], left.X + 8, left.Bottom() - 38);
        Text.Draw($"Enchantment Stones: {relics}", left.X + 22, left.Bottom() - 36, relics > 0 ? Pal.Ink : Pal.Red);
        string btn = cur == null ? "Enchant (uses 1 stone)" : "Re-roll (uses 1 stone)";
        if (Ui.Button(new Rectangle(left.X + 8, left.Bottom() - 22, left.Width - 16, 15), btn, relics > 0 && !rolling, false, Pal.Accent,
            relics == 0 ? "You need an Enchantment Stone. Find them in sunken treasure chests and late quests, or buy one from the Moon Merchant or Orla." : "The new enchantment replaces the old one."))
        {
            result = S.RollEnchant();
            rollT = 0; tickT = 0;
            Snd.Play("charm");
        }

        // ---- right: every enchantment
        var right = new Rectangle(left.Right() + 10, r.Y + 32, r.Right() - left.Right() - 24, r.Height - 40);
        Text.Draw("POSSIBLE ENCHANTMENTS", right.X, right.Y, Pal.InkLight);
        var list = new Rectangle(right.X, right.Y + 12, right.Width, right.Height - 12);
        float ch = Items.Enchants.Count * 21;
        float off = Ui.BeginScroll("enchants", list, ch);
        float ly = list.Y - off;
        foreach (var e in Items.Enchants)
        {
            bool mine = cur == e && !rolling;
            if (mine) Ui.RRect(new Rectangle(list.X, ly, list.Width - 4, 20), Pal.Select);
            Raylib.DrawRectangle((int)list.X + 3, (int)ly + 4, 4, 4, Pal.Hex(e.Color));
            Text.Draw(e.Name, list.X + 11, ly + 2, Pal.Ink);
            Text.Draw(e.Rarity.ToUpper(), list.Right() - 8, ly + 2, Pal.Rarity(e.Rarity), 1, Align.Right);
            Text.Draw(Text.Fit(e.Desc, (int)list.Width - 16), list.X + 11, ly + 11, Pal.InkLight);
            ly += 21;
        }
        Ui.EndScroll("enchants", list, ch);
    }
}

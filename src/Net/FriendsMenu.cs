using System.Numerics;
using Raylib_cs;

namespace Driftwood;

/// <summary>A room code as a row of big keys. Empty ones wait for a letter.</summary>
public static class CodeKeys
{
    public static string Add(string code, string text)
    {
        foreach (char ch in text.ToUpperInvariant()) if (code.Length < RelayLink.CodeLength && RelayLink.Letters.Contains(ch)) { code += ch; Snd.Play("click"); }
        return code;
    }

    /// <summary>Letters, backspace and paste.</summary>
    public static void Typing(ref string code, ref string error)
    {
        bool paste = Raylib.IsKeyDown(KeyboardKey.LeftSuper) || Raylib.IsKeyDown(KeyboardKey.RightSuper) || Raylib.IsKeyDown(KeyboardKey.LeftControl) || Raylib.IsKeyDown(KeyboardKey.RightControl);
        if (paste && Raylib.IsKeyPressed(KeyboardKey.V)) code = Add("", (Raylib.GetClipboardText_() ?? "").Trim());
        else if (!paste) code = Add(code, Input.Typed);
        if (Input.Repeat(KeyboardKey.Backspace) && code.Length > 0) { code = code[..^1]; error = null; }
    }

    public static void Draw(string s, float cx, float y, float t, bool typing)
    {
        const int W = 30, H = 32;
        float x = cx - (RelayLink.CodeLength * (W + 6) - 6) / 2f;
        for (int i = 0; i < RelayLink.CodeLength; i++)
        {
            var k = new Rectangle((int)(x + i * (W + 6)), y, W, H);
            bool here = typing && i == s.Length;
            Ui.Soft(k.Inflate(1), here && t % 1 < 0.55f ? Pal.Accent : Pal.Outline);
            Ui.Soft(k, i < s.Length ? Pal.PaperLight : Pal.PaperDark);
            if (i < s.Length) Text.Draw(s[i].ToString(), k.CX() + 1, k.Y + 9, Pal.Ink, 2, Align.Center);
        }
    }
}

/// <summary>The room you're in: its code, who is here, and a quick way to them. Joining happens on the title screen.</summary>
public class FriendsMenu : Menu
{
    float copied;
    public FriendsMenu(Session s) : base(s) { }

    static Rectangle Frame_ => Ui.Center(330, 200);
    public static Rectangle OpenTile => new(Frame_.CX() - 60, Frame_.Y + 112, 120, 18);

    protected override void Draw(float dt)
    {
        var r = Ui.Panel(Frame_);
        Ui.Title(r, "FRIENDS");
        copied = Math.Max(0, copied - dt);
        if (Ui.CloseButton(r)) { Close(); return; }
        if (Esc()) { S.Menu = new PauseMenu(S); Snd.Play("close"); return; }
        if (S.Online) { Room(r); return; }
        if (S.Net == Session.Link.Connecting)
        {
            for (int i = 0; i < 3; i++) Raylib.DrawCircle((int)r.CX() - 14 + i * 14, (int)(r.CY() + MathF.Sin(T * 6 - i) * 5), 4, Pal.Accent);
            if (Ui.Button(new Rectangle(r.CX() - 40, r.Bottom() - 28, 80, 15), "Cancel")) S.LeaveRoom();
            return;
        }
        Pics.Icon("lantern", r.CX(), r.Y + 58 + MathF.Sin(T * 2), 2);
        Text.Draw("Invite up to 3 friends into your sea", r.CX(), r.Y + 88, Pal.Ink, 1, Align.Center);
        if (Ui.Button(OpenTile, "Open a room", true, false, Pal.Accent)) S.OpenRoom();
        Text.Draw(S.NetError ?? "To join someone else, pick Friends on the title screen.", r.CX(), r.Bottom() - 34, S.NetError != null ? Pal.Red : Pal.InkLight, 1, Align.Center);
    }

    void Room(Rectangle r)
    {
        CodeKeys.Draw(S.RoomCode, r.CX() - 34, r.Y + 36, T, false);
        if (Ui.Button(new Rectangle(r.CX() + 66, r.Y + 44, 60, 16), copied > 0 ? "Copied!" : "Copy")) { Raylib.SetClipboardText(S.RoomCode); copied = 1.5f; }
        // everyone's card: you first
        float w = 72, x = r.CX() - (4 * (w + 4) - 4) / 2;
        Card(new Rectangle(x, r.Y + 78, w, 84), S.P.Name, S.Pl.Look, S.P.Level, null, 0, Pal.Gold);
        int i = 1;
        foreach (var f in S.Here.OrderBy(f => f.Id).ToList())
        {
            var c = new Rectangle(x + i++ * (w + 4), r.Y + 78, w, 84);
            Card(c, f.Name, f.Hello.Look, f.Hello.Level, f.Hello.BestFish, f.Hello.BestKg, Hud.FriendColor(f));
            var (to, why) = S.WayTo(f);
            if (Ui.Button(new Rectangle(c.X + 4, c.Y + 67, w - 8, 13), "Meet up", to != null, false, Pal.Accent, "Land at the pier nearest to them")) { Close(); S.TakeFerry(to); return; }
            if (to == null && Input.Hover(new Rectangle(c.X + 4, c.Y + 67, w - 8, 13))) Ui.Tooltip(why);
        }
        for (; i < 4; i++)
        {
            var e = new Rectangle(x + i * (w + 4), r.Y + 78, w, 84);
            Ui.Panel(e, Style.Inset, false);
            Text.Draw(new string('.', 1 + (int)(T * 2 + i) % 3), e.CX(), e.CY() - 4, Pal.InkLight, 2, Align.Center);
        }
        if (Ui.Button(new Rectangle(r.CX() - 42, r.Bottom() - 26, 84, 15), "Leave")) { S.LeaveRoom(); Snd.Play("close"); }
        if (S.Net == Session.Link.Lost) Text.Draw("Reconnecting...", r.Right() - 12, r.Bottom() - 20, Pal.Red, 1, Align.Right);
    }

    static void Card(Rectangle c, string name, Look look, int level, string fish, float kg, Color col)
    {
        Ui.Panel(c, Style.Inset, false);
        Raylib.DrawRectangle((int)c.X + 2, (int)c.Y + 2, (int)c.Width - 4, 2, col);
        Pics.Head(look, c.CX(), c.Y + 21, 2);
        Text.Draw(Text.Fit(name, (int)c.Width - 6), c.CX(), c.Y + 38, Pal.Ink, 1, Align.Center);
        // a little badge, so a big hat can't cover the level
        float lw = Text.Width(level.ToString()) + 15;
        Ui.Soft(new Rectangle(c.X + 3, c.Y + 6, lw, 11), Pal.PaperLight);
        Pics.Icon("star", c.X + 9, c.Y + 11); Text.Draw(level.ToString(), c.X + 15, c.Y + 8, Pal.Ink);
        if (fish == null) return;
        Pics.Fish(fish, c.X + 16, c.Y + 56); Text.Draw(Util.Kg(kg), c.Right() - 4, c.Y + 53, Pal.InkLight, 1, Align.Right);
    }
}

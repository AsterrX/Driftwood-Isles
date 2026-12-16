using System.Numerics;
using Raylib_cs;

namespace Driftwood;

/// <summary>Open a room, join one with a code, and see who is here.</summary>
public class FriendsMenu : Menu
{
    string code = "";
    bool joining;
    float copied;
    public FriendsMenu(Session s) : base(s) { }

    static Rectangle Frame_ => Ui.Center(330, 190);
    public static Rectangle OpenTile => new(Frame_.X + 45, Frame_.Y + 62, 110, 76);
    public static Rectangle JoinTile => new(Frame_.X + 175, Frame_.Y + 62, 110, 76);

    protected override void Draw(float dt)
    {
        var r = Ui.Panel(Frame_);
        Ui.Title(r, "FRIENDS");
        copied = Math.Max(0, copied - dt);
        if (Ui.CloseButton(r)) { Close(); return; }
        if (Esc()) { if (joining && S.Net == Session.Link.Off) { joining = false; S.NetError = null; return; } S.Menu = new PauseMenu(S); Snd.Play("close"); return; }
        if (S.Online) { Room(r); return; }
        if (S.Net == Session.Link.Connecting)
        {
            for (int i = 0; i < 3; i++) Raylib.DrawCircle((int)r.CX() - 14 + i * 14, (int)(r.CY() + MathF.Sin(T * 6 - i) * 5), 4, Pal.Accent);
            if (Ui.Button(new Rectangle(r.CX() - 40, r.Bottom() - 28, 80, 15), "Cancel")) S.LeaveRoom();
            return;
        }
        if (joining) { Typing(r); return; }
        if (Big_(OpenTile, "Open a room", "door", Pal.Hex("a8d0a0"))) S.OpenRoom();
        if (Big_(JoinTile, "Join a friend", "heart", Pal.Hex("f0d8a0"))) { joining = true; code = ""; S.NetError = null; Snd.Play("open"); }
        Text.Draw(S.NetError ?? "Up to 4 players. Your things stay yours.", r.CX(), r.Bottom() - 30, S.NetError != null ? Pal.Red : Pal.InkLight, 1, Align.Center);
    }

    static bool Big_(Rectangle r, string label, string icon, Color c)
    {
        bool h = Input.Hover(r);
        Ui.RRect(r.Inflate(1), Pal.Outline);
        Ui.RRect(r, h ? Pal.Mix(c, Color.White, 0.35f) : c);
        Pics.Icon(icon, r.CX(), r.Y + 30 - (h ? 2 : 0), 3);
        Text.Draw(label, r.CX(), r.Bottom() - 18, Pal.Ink, 1, Align.Center);
        return Input.Clicked(r);
    }

    /// <summary>The code as a row of big keys. Empty ones wait for a letter.</summary>
    void Keys(string s, float cx, float y, bool typing)
    {
        const int W = 30, H = 32;
        float x = cx - (RelayLink.CodeLength * (W + 6) - 6) / 2f;
        for (int i = 0; i < RelayLink.CodeLength; i++)
        {
            var k = new Rectangle((int)(x + i * (W + 6)), y, W, H);
            bool here = typing && i == s.Length;
            Ui.RRect(k.Inflate(1), here && T % 1 < 0.55f ? Pal.Accent : Pal.Outline);
            Ui.RRect(k, i < s.Length ? Pal.PaperLight : Pal.PaperDark);
            if (i < s.Length) Text.Draw(s[i].ToString(), k.CX(), k.Y + 8, Pal.Ink, 2, Align.Center);
        }
    }

    public void Type(string text) { foreach (char ch in text.ToUpperInvariant()) if (code.Length < RelayLink.CodeLength && RelayLink.Letters.Contains(ch)) { code += ch; Snd.Play("click"); } }

    void Typing(Rectangle r)
    {
        bool paste = Raylib.IsKeyDown(KeyboardKey.LeftSuper) || Raylib.IsKeyDown(KeyboardKey.RightSuper) || Raylib.IsKeyDown(KeyboardKey.LeftControl) || Raylib.IsKeyDown(KeyboardKey.RightControl);
        if (paste && Raylib.IsKeyPressed(KeyboardKey.V)) { code = ""; Type((Raylib.GetClipboardText_() ?? "").Trim()); }
        else if (!paste) Type(Input.Typed);
        if (Input.Repeat(KeyboardKey.Backspace) && code.Length > 0) { code = code[..^1]; S.NetError = null; }
        Text.Draw("Your friend's code", r.CX(), r.Y + 46, Pal.Ink, 1, Align.Center);
        Keys(code, r.CX(), r.Y + 66, true);
        if (S.NetError != null) Text.Draw(S.NetError, r.CX(), r.Y + 112, Pal.Red, 1, Align.Center);
        if (Ui.Button(new Rectangle(r.CX() - 92, r.Bottom() - 32, 84, 16), "Back")) { joining = false; S.NetError = null; }
        bool ready = code.Length == RelayLink.CodeLength;
        if (Ui.Button(new Rectangle(r.CX() + 8, r.Bottom() - 32, 84, 16), "Join!", ready, false, Pal.Accent) || (ready && Input.Pressed(KeyboardKey.Enter))) S.JoinRoom(code);
    }

    void Room(Rectangle r)
    {
        joining = false;
        Keys(S.RoomCode, r.CX() - 34, r.Y + 36, false);
        if (Ui.Button(new Rectangle(r.CX() + 66, r.Y + 44, 60, 16), copied > 0 ? "Copied!" : "Copy")) { Raylib.SetClipboardText(S.RoomCode); copied = 1.5f; }
        // everyone's card: you first
        float w = 72, x = r.CX() - (4 * (w + 4) - 4) / 2;
        Card(new Rectangle(x, r.Y + 78, w, 74), S.P.Name, S.Pl.Look, S.P.Level, null, 0, Pal.Gold);
        int i = 1;
        foreach (var f in S.Here.OrderBy(f => f.Id)) Card(new Rectangle(x + i++ * (w + 4), r.Y + 78, w, 74), f.Name, f.Hello.Look, f.Hello.Level, f.Hello.BestFish, f.Hello.BestKg, Hud.FriendColor(f));
        for (; i < 4; i++)
        {
            var e = new Rectangle(x + i * (w + 4), r.Y + 78, w, 74);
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
        Pics.Head(look, c.CX(), c.Y + 18, 2);
        Text.Draw(Text.Fit(name, (int)c.Width - 6), c.CX(), c.Y + 33, Pal.Ink, 1, Align.Center);
        Pics.Icon("star", c.CX() - 8, c.Y + 48); Text.Draw(level.ToString(), c.CX(), c.Y + 45, Pal.InkLight);
        if (fish == null) return;
        Pics.Fish(fish, c.X + 16, c.Y + 63); Text.Draw(Util.Kg(kg), c.Right() - 4, c.Y + 60, Pal.InkLight, 1, Align.Right);
    }
}

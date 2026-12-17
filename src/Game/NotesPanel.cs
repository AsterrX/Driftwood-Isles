using Raylib_cs;

namespace Driftwood;

/// <summary>The "What's new" window, shared by the title screen and the ESC menu.</summary>
public static class NotesPanel
{
    static int sel;
    public static void Reset() { sel = 0; Ui.ResetScroll("notes"); }

    /// <summary>Draws the window. Returns true when the player closes it.</summary>
    public static bool Draw()
    {
        var r = Ui.Panel(Ui.Center(400, 250));
        Ui.Title(r, "WHAT'S NEW");
        for (int i = 0; i < PatchNotes.All.Length; i++)
        {
            var b = new Rectangle(r.X + 10, r.Y + 34 + i * 19, 58, 15);
            if (Ui.Button(b, PatchNotes.Short(PatchNotes.All[i].Version), true, i == sel)) { sel = i; Ui.ResetScroll("notes"); }
        }
        var p = PatchNotes.All[sel];
        float x = r.X + 78, w = r.Right() - 16 - x;
        Text.Draw(p.Name, x, r.Y + 35, Pal.Ink);
        Text.Draw(p.Date, x + w, r.Y + 35, Pal.InkLight, 1, Align.Right);
        var view = new Rectangle(x, r.Y + 49, w, r.Height - 59);
        int tw = (int)w - 30;
        float total = p.Lines.Sum(l => Height(l, tw));
        if (Input.Pressed(KeyboardKey.Down, KeyboardKey.S)) scrollBy = 40;
        if (Input.Pressed(KeyboardKey.Up, KeyboardKey.W)) scrollBy = -40;
        float off = Ui.BeginScroll("notes", view, total);
        float y = view.Y - off;
        foreach (var l in p.Lines)
        {
            float h = Height(l, tw);
            if (y + h > view.Y && y < view.Bottom())
            {
                Ui.RRect(new Rectangle(x, y, w - 2, h - 3), Pal.PaperDark);
                Pics.Icon(l.Icon, x + 12, y + (h - 3) / 2);
                Text.Draw(l.Title, x + 25, y + 4, Pal.Ink);
                Text.DrawWrapped(l.Text, x + 25, y + 15, tw, Pal.InkLight);
            }
            y += h;
        }
        Ui.EndScroll("notes", view, total);
        if (scrollBy != 0) { Ui.ScrollTo("notes", off + scrollBy); scrollBy = 0; }
        return Ui.CloseButton(r) || Input.Pressed(KeyboardKey.Escape);
    }
    static float scrollBy;

    static float Height(PatchLine l, int w) => 20 + Text.Wrap(l.Text, w).Count * Text.LineH;
}

public class NotesMenu : Menu
{
    public NotesMenu(Session s) : base(s) { NotesPanel.Reset(); }
    protected override void Draw(float dt)
    {
        if (NotesPanel.Draw()) { S.Menu = new PauseMenu(S); Snd.Play("close"); }
    }
}

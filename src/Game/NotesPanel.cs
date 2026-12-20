using Raylib_cs;

namespace Driftwood;

/// <summary>
/// The "What's new" window, shared by the title screen and the ESC menu.
/// Short on purpose: only the newest update, one icon and a few words per change.
/// </summary>
public static class NotesPanel
{
    const int Cols = 2, TileH = 22, MaxTiles = 10;

    public static void Reset() { }

    /// <summary>Draws the window. Returns true when the player closes it.</summary>
    public static bool Draw()
    {
        var p = PatchNotes.All[0];
        var lines = p.Lines.Take(MaxTiles).ToArray();
        int rows = (lines.Length + Cols - 1) / Cols;
        var r = Ui.Panel(Ui.Center(300, 82 + rows * (TileH + 3)));
        Ui.Title(r, "WHAT'S NEW");
        Text.Draw($"v{PatchNotes.Short(p.Version)}  {p.Name}", r.CX(), r.Y + 32, Pal.InkLight, 1, Align.Center);

        float x0 = r.X + 10, y0 = r.Y + 48, tw = (r.Width - 20 - 4 * (Cols - 1)) / Cols;
        for (int i = 0; i < lines.Length; i++)
        {
            var l = lines[i];
            var t = new Rectangle(x0 + i % Cols * (tw + 4), y0 + i / Cols * (TileH + 3), tw, TileH);
            Ui.RRect(t, Pal.PaperDark);
            Pics.Icon(l.Icon, t.X + 11, t.CY());
            Text.Draw(Text.Fit(l.Title, (int)tw - 26), t.X + 22, t.CY() - 4, Pal.Ink);
        }

        var ok = new Rectangle(r.CX() - 30, r.Bottom() - 24, 60, 15);
        bool done = Ui.Button(ok, "Nice!");
        return done || Ui.CloseButton(r) || Input.Pressed(KeyboardKey.Escape) || Input.Pressed(KeyboardKey.Enter);
    }
}

public class NotesMenu : Menu
{
    public NotesMenu(Session s) : base(s) { NotesPanel.Reset(); }
    protected override void Draw(float dt)
    {
        if (NotesPanel.Draw()) { S.Menu = new PauseMenu(S); Snd.Play("close"); }
    }
}

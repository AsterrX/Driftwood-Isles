using System.Numerics;
using Raylib_cs;

namespace Driftwood;

public interface IScreen
{
    void Frame(float dt);
}

/// <summary>The title screen draws a live, slowly panning view of the islands.</summary>
public sealed class TitleScreen : IScreen
{
    readonly Session demo;
    float t;
    bool settings, notes;
    static readonly string[] Parade = { "lily_perch", "moonlit_koi", "glass_jelly", "pearl_clownfish", "aurora_salmon", "phoenix_koi", "starfall_koi" };

    public TitleScreen()
    {
        var p = new Profile { Clock = 17.6f, Weather = "clear" };
        p.Flags.Add("intro");
        demo = new Session(p, -1, Game.W, demo: true);
        Snd.SetTrack("title");
        if (PatchNotes.ShouldShow()) { notes = true; NotesPanel.Reset(); }
    }

    public void Frame(float dt)
    {
        t += dt;
        demo.Time += dt;
        demo.CamX = 97 * 16 - Game.VW / 2 + MathF.Sin(t * 0.045f) * 260;
        demo.CamY = 111 * 16 - Game.VH / 2 + MathF.Sin(t * 0.033f) * 140;
        demo.Pl.X = -999;
        foreach (var n in demo.W.Npcs) if (n.NightOnly) n.Visible = false;
        Snd.Ambient("waves", 0.6f);
        Snd.Ambient("birds", 0.3f);
        Render.DrawScene(demo, Game.Settings.Fancy);
        Render.Composite(demo, Game.Settings.Fancy);
        Raylib.DrawRectangle(0, 0, Game.VW, Game.VH, new Color(20, 14, 40, 70));
        // logo
        int bob = (int)(MathF.Sin(t * 1.4f) * 2);
        string title = "DRIFTWOOD ISLES";
        Text.Draw(title, Game.VW / 2 + 2, 36 + bob + 3, Pal.A(Pal.Outline, 160), 3, Align.Center);
        Text.DrawOutlined(title, Game.VW / 2, 36 + bob, Pal.Hex("ffecb4"), Pal.Outline, 3, Align.Center);
        Text.DrawOutlined("a cozy fishing adventure", Game.VW / 2, 66 + bob, Pal.White, Pal.Outline, 1, Align.Center);
        for (int i = 0; i < Parade.Length; i++)
        {
            float x = Game.VW / 2 - Parade.Length * 22 + i * 44 + 4;
            float y = 82 + MathF.Sin(t * 2 + i) * 3;
            FishArt.Draw(Parade[i], null, new Rectangle((int)x - 6, (int)y - 4, 48, 32));
        }
        if (settings)
        {
            var r = Ui.Panel(Ui.Center(340, 242));
            Ui.Title(r, "SETTINGS");
            if (Ui.CloseButton(r) || (Input.Pressed(KeyboardKey.Escape) && !SettingsPanel.Listening)) { settings = false; Game.Settings.Save(); Snd.Play("close"); }
            SettingsPanel.Draw(new Rectangle(r.X + 12, r.Y + 34, r.Width - 24, r.Height - 40));
            return;
        }
        if (notes)
        {
            Ui.Dim(90);
            if (NotesPanel.Draw()) { notes = false; Snd.Play("close"); }
            return;
        }
        float by = 128;
        if (Ui.Button(new Rectangle(Game.VW / 2 - 60, by, 120, 16), "Play", true, false, Pal.Accent) || Input.Pressed(KeyboardKey.Enter, KeyboardKey.Space))
        { Snd.Play("open"); Game.Screen = new SelectScreen(); return; }
        if (Ui.Button(new Rectangle(Game.VW / 2 - 60, by + 21, 120, 16), "Settings")) { settings = true; }
        if (Ui.Button(new Rectangle(Game.VW / 2 - 60, by + 42, 120, 16), "What's new")) { notes = true; NotesPanel.Reset(); }
        if (Ui.Button(new Rectangle(Game.VW / 2 - 60, by + 63, 120, 16), "Quit")) Game.Running = false;
        Text.Draw("v" + PatchNotes.Short(PatchNotes.Current), Game.VW - 4, Game.VH - 10, Pal.A(Pal.White, 120), 1, Align.Right);
    }
}

public sealed class SelectScreen : IScreen
{
    readonly Profile[] slots = new Profile[3];
    int confirmDelete = -1;
    float t;

    public SelectScreen()
    {
        for (int i = 0; i < 3; i++) slots[i] = Profile.Load(i);
    }

    public void Frame(float dt)
    {
        t += dt;
        Raylib.BeginTextureMode(Render.Final);
        Raylib.ClearBackground(Pal.Hex("2b3a5a"));
        // soft waves backdrop
        for (int y = 0; y < Game.VH; y += 6)
            for (int x = 0; x < Game.VW; x += 24)
                if (Util.Hash01(x / 24, y / 6, 2) > 0.7f)
                    Raylib.DrawRectangle(x + (int)(MathF.Sin(t + y) * 4), y, 6, 1, new Color(70, 100, 150, 255));
        Text.DrawOutlined("CHOOSE YOUR ANGLER", Game.VW / 2, 14, Pal.Hex("ffecb4"), Pal.Outline, 2, Align.Center);
        int cw = 140, gap = 12;
        float x0 = (Game.VW - (3 * cw + 2 * gap)) / 2f;
        for (int i = 0; i < 3; i++)
        {
            var r = Ui.Panel(new Rectangle(x0 + i * (cw + gap), 40, cw, 188));
            var p = slots[i];
            Text.Draw($"SLOT {i + 1}", r.CX(), r.Y + 7, Pal.InkLight, 1, Align.Center);
            if (p == null)
            {
                Raylib.DrawRectangle((int)r.CX() - 24, (int)r.Y + 32, 48, 48, Pal.PaperDark);
                Text.Draw("?", r.CX(), r.Y + 44, Pal.InkLight, 3, Align.Center);
                Text.Draw("Empty slot", r.CX(), r.Y + 92, Pal.InkLight, 1, Align.Center);
                if (Ui.Button(new Rectangle(r.X + 14, r.Bottom() - 24, cw - 28, 15), "New angler", true, false, Pal.Accent))
                { Snd.Play("open"); Game.Screen = new CreatorScreen(i); return; }
                continue;
            }
            int frame = 1 + (int)(t * 7) % 4;
            Ui.RRect(new Rectangle(r.CX() - 26, r.Y + 20, 52, 52), Pal.PaperDark);
            People.DrawIn(p.Look, Dir.Down, frame, new Rectangle(r.CX() - 24, r.Y + 21, 48, 50), 25);
            float y = r.Y + 78;
            Text.Draw(Text.Fit(p.Name, cw - 10), r.CX(), y, Pal.Ink, 1, Align.Center); y += 13;
            Text.Draw($"Level {p.Level}", r.CX(), y, Pal.InkLight, 1, Align.Center); y += 12;
            Ui.Icon(Art.Icons["coin"], r.X + 12, y - 2); Text.Draw(Util.Coins(p.Coins) + " gold", r.X + 27, y, Pal.Ink); y += 12;
            Ui.Icon(Art.Icons["clock"], r.X + 12, y - 2); Text.Draw("Played " + Util.PlayTime(p.PlayTime), r.X + 27, y, Pal.Ink); y += 12;
            Ui.Icon(Art.Icons["book"], r.X + 12, y - 2); Text.Draw($"{p.Journal.Count} species", r.X + 27, y, Pal.Ink); y += 12;
            Ui.Icon(Art.Icons["map"], r.X + 12, y - 2); Text.Draw(Text.Fit(p.LastIsland, cw - 34), r.X + 27, y, Pal.Ink);
            if (Ui.Button(new Rectangle(r.X + 10, r.Bottom() - 24, cw - 46, 15), "Play", true, false, Pal.Accent))
            {
                Game.Settings.LastSlot = i; Game.Settings.Save();
                Game.StartSession(p, i);
                return;
            }
            if (Ui.Button(new Rectangle(r.Right() - 32, r.Bottom() - 24, 22, 15), "X", true, false, Pal.Warn, "Delete this angler")) confirmDelete = i;
        }
        if (Ui.Button(new Rectangle(10, Game.VH - 24, 60, 15), "Back") || (Input.Pressed(KeyboardKey.Escape) && confirmDelete < 0))
        { Game.Screen = new TitleScreen(); }
        if (confirmDelete >= 0)
        {
            Ui.Dim(150);
            var r = Ui.Panel(new Rectangle(Game.VW / 2 - 110, 90, 220, 70));
            Text.Draw($"Delete {slots[confirmDelete].Name}?", r.CX(), r.Y + 10, Pal.Ink, 1, Align.Center);
            Text.Draw("This can't be undone!", r.CX(), r.Y + 22, Pal.Red, 1, Align.Center);
            if (Ui.Button(new Rectangle(r.X + 20, r.Bottom() - 24, 80, 15), "Delete", true, false, Pal.Warn))
            { Profile.Delete(confirmDelete); slots[confirmDelete] = null; confirmDelete = -1; Snd.Play("thud"); }
            else if (Ui.Button(new Rectangle(r.Right() - 100, r.Bottom() - 24, 80, 15), "Keep") || Input.Pressed(KeyboardKey.Escape)) confirmDelete = -1;
        }
    }
}

public sealed class CreatorScreen : IScreen
{
    readonly int slot;
    readonly Look look = new();
    string name;
    float t;
    static readonly string[] Names = { "Marina", "Finn", "Coral", "Rowan", "Juniper", "Basil", "Willow", "Pebble", "Sunny", "Kai", "Maple", "Bramble" };

    public CreatorScreen(int slot)
    {
        this.slot = slot;
        name = Util.Pick(Names);
        LookEditor.Randomize(look, null);
        look.Hat = "straw"; look.HatColor = "f2cf6b";
    }

    public void Frame(float dt)
    {
        t += dt;
        Raylib.BeginTextureMode(Render.Final);
        Raylib.ClearBackground(Pal.Hex("2b3a5a"));
        var r = Ui.Panel(Ui.Center(400, 258));
        Ui.Title(r, "NEW ANGLER");
        // name field
        Text.Draw("Name", r.X + 12, r.Y + 36, Pal.Ink);
        var nf = new Rectangle(r.X + 50, r.Y + 32, 150, 15);
        Ui.RRect(nf.Inflate(1), Pal.Outline);
        Ui.RRect(nf, Pal.PaperLight);
        foreach (char c in Input.Typed) if (name.Length < 12 && (char.IsLetterOrDigit(c) || c == ' ' || c == '-' || c == '\'')) name += c;
        if (Input.Repeat(KeyboardKey.Backspace) && name.Length > 0) name = name[..^1];
        Text.Draw(name + (((int)(t * 2)) % 2 == 0 ? "_" : ""), nf.X + 4, nf.Y + 4, Pal.Ink);
        if (Ui.Button(new Rectangle(nf.Right() + 6, nf.Y + 1, 56, 13), "Random")) name = Util.Pick(Names);
        LookEditor.Draw(new Rectangle(r.X + 12, r.Y + 56, r.Width - 24, 140), look, null, dt);
        bool ok = name.Trim().Length > 0;
        if (Ui.Button(new Rectangle(r.Right() - 100, r.Bottom() - 22, 88, 15), "Start!", ok, false, Pal.Accent) || (ok && Input.Pressed(KeyboardKey.Enter)))
        {
            var p = new Profile { Name = name.Trim(), Look = look };
            p.Save(slot);
            Game.Settings.LastSlot = slot; Game.Settings.Save();
            Snd.Play("quest");
            Game.StartSession(p, slot);
            return;
        }
        if (Ui.Button(new Rectangle(r.X + 12, r.Bottom() - 22, 60, 15), "Back") || Input.Pressed(KeyboardKey.Escape)) Game.Screen = new SelectScreen();
        Text.Draw("Tip: change your look any time at the mirror by your cottage.", r.CX(), r.Bottom() - 34, Pal.InkLight, 1, Align.Center);
    }
}

public sealed class PlayScreen : IScreen
{
    public readonly Session S;
    public PlayScreen(Session s) { S = s; }

    public void Frame(float dt)
    {
        S.Update(dt);
        bool fancy = Game.Settings.Fancy;
        S.BeginView();
        Render.DrawScene(S, fancy);
        Render.Composite(S, fancy);
        Hud.DrawWorldLabels(S);
        S.EndView();
        Hud.Draw(S);
        S.Fish.DrawUi(S.Time);
        if (S.Menu != null)
        {
            if (S.Menu.DimWorld) Ui.Dim(110);
            S.Menu.Frame(dt);
        }
        if (S.TravelDark > 0) Raylib.DrawRectangle(0, 0, Game.VW, Game.VH, new Color(8, 6, 12, (int)(255 * S.TravelDark)));
        if (S.Fade > 0) Raylib.DrawRectangle(0, 0, Game.VW, Game.VH, new Color(20, 16, 30, (int)(255 * Math.Min(1, S.Fade))));
        if (S.WantsQuit) { S.LeaveRoom(wait: true); S.Save(); Game.Running = false; }
        if (S.WantsTitle) { S.LeaveRoom(); S.Save(); Game.Screen = new TitleScreen(); }
    }
}

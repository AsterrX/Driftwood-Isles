using System.Numerics;
using Raylib_cs;

namespace Driftwood;

public interface IScreen
{
    void Frame(float dt);
}

/// <summary>An evening at the pier, and a driftwood signpost to choose from.</summary>
public sealed class TitleScreen : IScreen
{
    float t;
    bool settings, notes;
    int sel = -1;
    readonly float[] nudge = new float[6];

    public TitleScreen()
    {
        Snd.SetTrack("title");
        if (PatchNotes.ShouldShow()) { notes = true; NotesPanel.Reset(); }
    }

    public void Frame(float dt)
    {
        t += dt;
        bool window = settings || notes;
        Harbour.Draw(dt, 0, window ? 90 : 0);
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
            if (NotesPanel.Draw()) { notes = false; Snd.Play("close"); }
            return;
        }
        Logo.Draw(Game.VW * 0.05f, 18, t, 31);
        if (UpdateCard()) return;
        Signpost(dt);
        if (Cloud.News != null) { Text.DrawOutlined(Cloud.News, Game.VW / 2, Game.VH - 26, Pal.Hex("ffe0a0"), Pal.Outline, 1, Align.Center); if (Input.Click) Cloud.News = null; }
        Text.DrawOutlined("v" + PatchNotes.Short(PatchNotes.Current), 5, Game.VH - 12, Pal.A(Pal.White, 170), Pal.A(Pal.Outline, 120));
    }

    /// <summary>
    /// A new version is out: a card at the bottom left to update in place. Returns true while it's busy (the signpost waits).
    /// </summary>
    bool UpdateCard()
    {
        string st = Updater.State;
        if (st is not ("found" or "downloading" or "installing" or "failed")) return false;
        var r = new Rectangle(10, Game.VH - 66, 200, 50);
        Ui.Panel(r, Style.Inset, false);
        Pics.Icon("up", r.X + 14, r.Y + 14);
        bool busy = st is "downloading" or "installing";
        if (st == "found")
        {
            Text.Draw($"Version {PatchNotes.Short(Updater.Latest)} is out!", r.X + 26, r.Y + 8, Pal.Ink);
            if (Ui.Button(new Rectangle(r.X + 8, r.Bottom() - 20, 84, 14), Updater.CanInstall ? "Update now" : "Get it")) { if (Updater.CanInstall) Updater.Start(); else Updater.OpenPage(); Snd.Play("click"); }
            if (Ui.Button(new Rectangle(r.X + 96, r.Bottom() - 20, 46, 14), "Later")) Updater.Later(false);
            if (Ui.Button(new Rectangle(r.X + 146, r.Bottom() - 20, 46, 14), "Skip")) Updater.Later(true);
        }
        else if (st == "downloading")
        {
            Text.Draw($"Downloading {PatchNotes.Short(Updater.Latest)}...  {Updater.Progress * 100:0}%", r.X + 26, r.Y + 8, Pal.Ink);
            Ui.Bar(new Rectangle(r.X + 8, r.Bottom() - 18, r.Width - 16, 8), Updater.Progress, Pal.Green);
        }
        else if (st == "installing") Text.Draw("Installing. See you in a moment!", r.X + 26, r.Y + 8, Pal.Ink);
        else
        {
            Text.DrawWrapped(Updater.Error ?? "Couldn't update.", r.X + 26, r.Y + 5, (int)r.Width - 32, Pal.Red, Text.LineH, 2);
            if (Ui.Button(new Rectangle(r.X + 8, r.Bottom() - 20, 84, 14), "Try again")) Updater.Start();
            if (Ui.Button(new Rectangle(r.X + 96, r.Bottom() - 20, 96, 14), "Website")) Updater.OpenPage();
        }
        return busy;
    }

    /// <summary>Boards nailed to an old mast. The first one is freshly painted.</summary>
    void Signpost(float dt)
    {
        var items = new (string text, string icon, Action go)[]
        {
            ("Set sail", "boat", () => Game.Screen = new SelectScreen()),
            ("Friends", "heart", () => Game.Screen = new FriendsScreen()),
            (Account.SignedIn ? Account.Name : "Account", "key", () => Game.Screen = new AccountScreen()),
            ("Settings", "gear", () => settings = true),
            ("What's new", "quest", () => { notes = true; NotesPanel.Reset(); }),
            ("Quit", "door", () => Game.Running = false),
        };
        int px = (int)(Game.VW * 0.79f), top = Math.Max(36, Game.VH / 2 - 92);
        Color o = Pal.Outline, wood = Pal.Hex("8a6448");
        Raylib.DrawRectangle(px - 6, top - 12, 12, Game.VH, o);
        Raylib.DrawRectangle(px - 5, top - 11, 10, Game.VH, wood);
        Raylib.DrawRectangle(px - 5, top - 11, 3, Game.VH, Pal.Hex("a88460")); Raylib.DrawRectangle(px + 3, top - 11, 2, Game.VH, Pal.Hex("65463a"));
        for (int y = top; y < Game.VH; y += 17) Raylib.DrawRectangle(px - 1 + y / 17 % 3, y, 1, 7, Pal.Hex("65463a"));
        // a gull's favourite spot
        var gull = Art.Icons.TryGetValue("gull", out var g) ? g : default;
        Raylib.DrawRectangle(px - 8, top - 15, 16, 4, o); Raylib.DrawRectangle(px - 7, top - 14, 14, 2, Pal.Rope);
        if (gull.Id != 0) Raylib.DrawTexture(gull, px - gull.Width / 2, top - 14 - gull.Height, Color.White);
        if (Input.DownK || Input.Pressed(KeyboardKey.Down)) sel = (sel + 1) % items.Length;
        else if (Input.Up || Input.Pressed(KeyboardKey.Up)) sel = (sel + items.Length * 2 - 1) % items.Length;
        for (int i = 0; i < items.Length; i++)
        {
            bool left = i % 2 == 0, first = i == 0, small = i > 2;
            int h = first ? 25 : small ? 17 : 20, w = first ? 136 : small ? 98 : 116;
            int y = top + new[] { 0, 33, 60, 87, 110, 133 }[i];
            var hit = new Rectangle(left ? px - w + 34 : px - 34, y, w, h);
            bool hover = Input.Hover(hit);
            if (hover) sel = i;
            bool on = sel == i;
            nudge[i] += ((on ? 1 : 0) - nudge[i]) * Math.Min(1, dt * 14);
            int dx = (int)MathF.Round(nudge[i] * 5) * (left ? -1 : 1);
            Plank(new Rectangle(hit.X + dx, y, w, h), left, first ? Pal.Hex("f0b95c") : Pal.Hex(i % 3 == 1 ? "c9a077" : "bd9068"), on);
            int size = first ? 2 : 1, tx = (int)hit.X + dx + (left ? 14 : 8) + 14;
            var ink = first ? Pal.Hex("4d2c1c") : on ? Pal.Hex("3a2118") : Pal.Hex("573423");
            Pics.Icon(items[i].icon, tx - 8 + (first ? 2 : 0), y + h / 2);
            Text.Draw(Text.Fit(items[i].text, w - 46, size), tx + (first ? 6 : 2), y + (h - 7 * size) / 2, ink, size, Align.Left, Pal.A(Color.White, 70));
            if (Input.Clicked(hit) || on && Input.Ok && t > 0.2f) { Snd.Play("open"); items[i].go(); return; }
        }
    }

    static void Plank(Rectangle r, bool left, Color c, bool on)
    {
        int x = (int)r.X, y = (int)r.Y, w = (int)r.Width, h = (int)r.Height;
        if (on) c = Pal.Mix(c, Color.White, 0.25f);
        void Shape(int grow, int dy, Color col)
        {
            for (int j = -grow; j < h + grow; j++)
            {
                int tip = Math.Abs(j - h / 2) * 10 / (h / 2 + 1), notch = Util.Hash01(j / 3, w, 4) < 0.4f ? 1 : 0;
                int a = left ? tip : notch, b = left ? notch : tip;
                Raylib.DrawRectangle(x + a - grow, y + j + dy, w - a - b + grow * 2, 1, col);
            }
        }
        Shape(1, 2, new Color(20, 16, 34, 90)); Shape(1, 0, Pal.Outline); Shape(0, 0, c);
        Raylib.DrawRectangle(x + (left ? 10 : 2), y, w - 12, 1, Pal.Mix(c, Color.White, 0.4f)); Raylib.DrawRectangle(x + (left ? 10 : 2), y + h - 2, w - 12, 2, Pal.Shade(c, 0.78f));
        for (int i = 0; i < 5; i++)
        {
            int gx = x + 12 + (int)(Util.Hash01(i, w + h, 1) * (w - 46)), gy = y + 3 + (int)(Util.Hash01(i, w + h, 2) * (h - 7));
            Raylib.DrawRectangle(gx, gy, 8 + i * 3, 1, Pal.Shade(c, 0.9f));
        }
        int nx = left ? x + w - 8 : x + 6;
        foreach (int ny in new[] { y + 4, y + h - 6 }) { Raylib.DrawRectangle(nx, ny, 2, 2, Pal.Hex("4c4452")); Raylib.DrawPixel(nx, ny, Pal.Hex("a8a4b4")); }
    }
}

/// <summary>Your three anglers as photos pegged to a line.</summary>
public sealed class SelectScreen : IScreen
{
    readonly Profile[] slots = new Profile[3];
    int confirmDelete = -1;
    float t;

    bool loaded;

    public void Frame(float dt)
    {
        t += dt;
        Harbour.Draw(dt, 1, 40);
        const int W = 136, H = 182, Gap = 14;
        float x0 = (Game.VW - (3 * W + 2 * Gap)) / 2f, y0 = (Game.VH - H) / 2f + 8;
        if (Cloud.Fetching && t < 8)
        {
            Text.DrawOutlined("Fetching your anglers...", Game.VW / 2, Game.VH / 2 - 4, Pal.Hex("fff0c8"), Pal.Outline, 1, Align.Center);
            for (int i = 0; i < 3; i++) Raylib.DrawCircle(Game.VW / 2 - 14 + i * 14, (int)(Game.VH / 2 + 20 + MathF.Sin(t * 6 - i) * 4), 3, Pal.Rope);
            return;
        }
        if (!loaded) { loaded = true; t = 0; for (int i = 0; i < 3; i++) slots[i] = Profile.Load(i); }
        Line(y0 - 6);
        Text.DrawOutlined("Who's sailing?", Game.VW / 2, y0 - 34, Pal.Hex("fff0c8"), Pal.Outline, 2, Align.Center);
        bool busy = false;
        for (int i = 0; i < 3; i++)
        {
            var p = slots[i];
            float drop = MathF.Pow(Math.Max(0, 1 - t * 3 + i * 0.35f), 2) * 60;
            var r = new Rectangle((int)(x0 + i * (W + Gap) + MathF.Round(MathF.Sin(t * 1.1f + i * 1.9f) * 1.2f)), (int)(y0 + Sag(i) - drop), W, H);
            bool over = confirmDelete < 0 && Input.Hover(r);
            if (over) r.Y += 2;
            Card(r);
            for (int d = -1; d <= 1; d += 2) Peg(r.CX() + d * 42, r.Y);
            var photo = new Rectangle(r.X + 10, r.Y + 12, Harbour.SnapW, Harbour.SnapH);
            Raylib.DrawRectangleRec(photo.Inflate(1), Pal.PaperDark);
            if (p == null)
            {
                Raylib.DrawRectangleRec(photo, Pal.Hex("e9dcc0"));
                for (int k = 0; k < 4; k++) Raylib.DrawRectangle((int)photo.X + 14 + k * 24, (int)photo.CY() + (int)(MathF.Sin(t * 1.6f + k) * 2), 14, 1, Pal.Hex("cdb98f"));
                Text.Draw("Room for", r.CX(), r.Y + 94, Pal.InkLight, 1, Align.Center);
                Text.Draw("one more", r.CX(), r.Y + 105, Pal.InkLight, 1, Align.Center);
                if (Ui.Button(new Rectangle(r.X + 14, r.Bottom() - 26, W - 28, 17), "New angler", confirmDelete < 0, false, Pal.Accent)) { Snd.Play("open"); Game.Screen = new CreatorScreen(i); return; }
                continue;
            }
            if (Harbour.Snap(i, p, ref busy) is Texture2D tex)
            {
                if (busy) { Harbour.Draw(0, 1, 40); }       // the photo used the screen: paint the scene again
                Raylib.DrawTexturePro(tex, new Rectangle(0, 0, tex.Width, -tex.Height), photo, Vector2.Zero, 0, Color.White);
            }
            if (busy) return;
            Ui.Frame(photo, Pal.A(Color.White, 60));
            // a stamp with the level
            var st = new Rectangle(photo.Right() - 24, photo.Y + 4, 20, 22);
            Raylib.DrawRectangleRec(st.Inflate(1), Pal.White); for (int k = 0; k < 11; k += 2) { Raylib.DrawRectangle((int)st.X - 1 + k * 2, (int)st.Y - 2, 2, 1, Pal.White); Raylib.DrawRectangle((int)st.X - 1 + k * 2, (int)st.Bottom() + 1, 2, 1, Pal.White); }
            Raylib.DrawRectangleRec(st, Pal.Hull); Pics.Icon("star", st.CX(), st.Y + 7); Text.Draw(p.Level.ToString(), st.CX() + 1, st.Y + 13, Pal.White, 1, Align.Center);
            float y = photo.Bottom() + 7;
            int ns = Text.Width(p.Name, 2) <= W - 16 ? 2 : 1;
            Text.Draw(Text.Fit(p.Name, W - 12, ns), r.CX(), y + (ns == 1 ? 4 : 0), Pal.Ink, ns, Align.Center); y += 20;
            Text.Draw(Text.Fit(p.LastIsland, W - 16), r.CX(), y, Pal.Hull, 1, Align.Center); y += 14;
            void Stat(string icon, string text, float x) { Pics.Icon(icon, x, y + 4); Text.Draw(text, x + 9, y + 1, Pal.Ink); }
            Stat("coin", Short(p.Coins), r.X + 18); Stat("book", p.Journal.Count.ToString(), r.CX() + 14); y += 14;
            Stat("clock", Util.PlayTime(p.PlayTime), r.X + 18);
            if (Ui.Button(new Rectangle(r.X + 12, r.Bottom() - 26, W - 48, 17), "Play", confirmDelete < 0, false, Pal.Accent))
            {
                Game.Settings.LastSlot = i; Game.Settings.Save();
                Game.StartSession(p, i);
                return;
            }
            if (Ui.Button(new Rectangle(r.Right() - 32, r.Bottom() - 26, 20, 17), "×", confirmDelete < 0, false, Pal.Warn, "Say goodbye to this angler")) confirmDelete = i;
        }
        if (Ui.Button(new Rectangle(10, Game.VH - 26, 60, 16), "Back", confirmDelete < 0) || (Input.Pressed(KeyboardKey.Escape) && confirmDelete < 0)) { Snd.Play("close"); Game.Screen = new TitleScreen(); }
        if (confirmDelete >= 0)
        {
            Ui.Dim(150);
            var r = Ui.Panel(Ui.Center(220, 76));
            Text.Draw($"Delete {slots[confirmDelete].Name}?", r.CX(), r.Y + 12, Pal.Ink, 1, Align.Center);
            Text.Draw("This can't be undone!", r.CX(), r.Y + 26, Pal.Red, 1, Align.Center);
            if (Ui.Button(new Rectangle(r.X + 20, r.Bottom() - 26, 80, 16), "Delete", true, false, Pal.Warn)) { Profile.Delete(confirmDelete); Cloud.Forgot(confirmDelete); slots[confirmDelete] = null; confirmDelete = -1; Harbour.Reset(); Snd.Play("thud"); }
            else if (Ui.Button(new Rectangle(r.Right() - 100, r.Bottom() - 26, 80, 16), "Keep") || Input.Pressed(KeyboardKey.Escape)) confirmDelete = -1;
        }
    }

    public static string Short(long n) => n >= 10_000_000 ? $"{n / 1_000_000}M" : n >= 100_000 ? $"{n / 1000}k" : Util.Coins(n);

    float Sag(int i) => i == 1 ? 7 : 0;

    void Line(float y)
    {
        for (int x = 0; x < Game.VW; x++)
        {
            float k = (x - Game.VW / 2f) / (Game.VW / 2f);
            int yy = (int)(y + 10 * (1 - k * k) - 1);
            Raylib.DrawRectangle(x, yy - 1, 1, 4, Pal.Outline);
            Raylib.DrawRectangle(x, yy, 1, 2, (x + yy) / 2 % 3 == 0 ? Pal.RopeDark : Pal.Rope);
        }
    }

    public static void Card(Rectangle r)
    {
        Ui.RRect(new Rectangle(r.X + 2, r.Y + 4, r.Width, r.Height), new Color(16, 20, 40, 90));
        Ui.RRect(r.Inflate(1), Pal.Outline); Ui.RRect(r, Pal.PaperLight);
        Raylib.DrawRectangle((int)r.X + 1, (int)r.Bottom() - 2, (int)r.Width - 2, 2, Pal.PaperDark);
    }

    static void Peg(float x, float y)
    {
        Raylib.DrawRectangle((int)x - 3, (int)y - 8, 6, 15, Pal.Outline);
        Raylib.DrawRectangle((int)x - 2, (int)y - 7, 4, 13, Pal.Hex("d9a96c")); Raylib.DrawRectangle((int)x - 2, (int)y - 7, 1, 13, Pal.Hex("f2cf96"));
        Raylib.DrawRectangle((int)x - 2, (int)y - 1, 4, 1, Pal.Hex("8a6a4c"));
    }
}

/// <summary>Playing together, straight from the title: pick an angler, then open a room or type a friend's code.</summary>
public sealed class FriendsScreen : IScreen
{
    readonly Profile[] slots = new Profile[3];
    int who;
    string code = "", error;
    Session going;
    float t;

    public FriendsScreen()
    {
        for (int i = 0; i < 3; i++) slots[i] = Profile.Load(i);
        who = Game.Settings.LastSlot is >= 0 and < 3 and var l && slots[l] != null ? l : Array.FindIndex(slots, s => s != null);
    }

    static Rectangle Box => Ui.Center(372, 216);
    public static Rectangle OpenSpot => new(Box.X + 24, Box.Y + 172, 120, 18);
    public static Rectangle JoinSpot => new(Box.X + 202, Box.Y + 172, 120, 18);
    public bool Connecting => going != null;
    public string Error => error;
    public void Type(string text) => code = CodeKeys.Add(code, text);

    public void Frame(float dt)
    {
        t += dt;
        Harbour.Draw(dt, 0.5f, 70);
        var r = Ui.Panel(Box);
        Ui.Title(r, "FRIENDS");
        if (going != null) { Wait(r, dt); return; }
        if (Ui.CloseButton(r) || Input.Pressed(KeyboardKey.Escape)) { Snd.Play("close"); Game.Screen = new TitleScreen(); return; }
        Text.Draw("Up to 4 friends in one sea. What you catch, earn and own is always yours.", r.CX(), r.Y + 31, Pal.InkLight, 1, Align.Center);
        for (int i = 0; i < 3; i++)
        {
            var c = new Rectangle(r.X + 24 + i * 109, r.Y + 46, 105, 40);
            var p = slots[i];
            bool on = p != null && who == i, hover = Input.Hover(c);
            Ui.Soft(c.Inflate(on ? 2 : 1), on ? Pal.Hull : Pal.Outline);
            Ui.Soft(c, on ? Pal.Select : hover ? Pal.White : p == null ? Pal.PaperDark : Pal.PaperLight);
            if (p == null) Text.Draw("New angler", c.CX(), c.CY() - 4, Pal.InkLight, 1, Align.Center);
            else
            {
                Pics.Head(p.Look, c.X + 20, c.CY() + 1, 2);
                Text.Draw(Text.Fit(p.Name, 62), c.X + 40, c.Y + 9, Pal.Ink);
                Pics.Icon("star", c.X + 45, c.Y + 26); Text.Draw(p.Level.ToString(), c.X + 54, c.Y + 23, Pal.InkLight);
            }
            if (!Input.Clicked(c)) continue;
            Snd.Play("click");
            if (p == null) { Game.Screen = new CreatorScreen(i, friends: true); return; }
            who = i;
        }
        bool ready = who >= 0;
        var a = new Rectangle(r.X + 12, r.Y + 96, 144, 106); var b = new Rectangle(r.X + 164, r.Y + 96, 196, 106);
        Ui.Panel(a, Style.Inset, false); Ui.Panel(b, Style.Inset, false);
        Text.Draw("Be the host", a.CX(), a.Y + 8, Pal.Ink, 1, Align.Center);
        Pics.Icon("lantern", a.CX(), a.Y + 42 + MathF.Sin(t * 2), 2);
        if (Ui.Button(OpenSpot, "Open a room", ready, false, Pal.Accent)) { Go(s => s.OpenRoom()); return; }
        Text.Draw("Join with a code", b.CX(), b.Y + 8, Pal.Ink, 1, Align.Center);
        CodeKeys.Typing(ref code, ref error);
        CodeKeys.Draw(code, b.CX(), b.Y + 24, t, true);
        bool full = ready && code.Length == RelayLink.CodeLength;
        if (Ui.Button(JoinSpot, "Join", full, false, Pal.Accent) || full && Input.Pressed(KeyboardKey.Enter)) { Go(s => s.JoinRoom(code)); return; }
        if (error != null) { var e = new Rectangle(r.CX() - 110, r.Bottom() - 6, 220, 15); Ui.Soft(e.Inflate(1), Pal.Outline); Ui.Soft(e, Pal.Warn); Text.Draw(error, e.CX(), e.Y + 4, Pal.Ink, 1, Align.Center); }
    }

    void Go(Action<Session> start)
    {
        error = null;
        Game.Settings.LastSlot = who; Game.Settings.Save();
        going = new Session(Profile.Load(who), who, Game.W);
        start(going);
    }

    void Wait(Rectangle r, float dt)
    {
        going.NetTick(dt);
        if (going.Online)
        {
            if (going.IsHost) going.Menu ??= new FriendsMenu(going);
            Game.Play(going);
            return;
        }
        if (going.Net == Session.Link.Off) { error = going.NetError ?? "Can't connect. Are you online?"; going = null; return; }
        for (int i = 0; i < 3; i++) Raylib.DrawCircle((int)r.CX() - 16 + i * 16, (int)(r.CY() + MathF.Sin(t * 6 - i) * 6), 4, i == 1 ? Pal.Accent : Pal.HullLight);
        Text.Draw("Rowing over...", r.CX(), r.CY() + 22, Pal.InkLight, 1, Align.Center);
        if (Ui.Button(new Rectangle(r.CX() - 40, r.Bottom() - 30, 80, 16), "Cancel") || Input.Pressed(KeyboardKey.Escape)) { going.LeaveRoom(); going = null; }
    }
}

public sealed class CreatorScreen : IScreen
{
    readonly int slot;
    readonly Look look = new();
    internal Look Look => look;
    string name;
    float t;
    static readonly string[] Names = { "Marina", "Finn", "Coral", "Rowan", "Juniper", "Basil", "Willow", "Pebble", "Sunny", "Kai", "Maple", "Bramble" };

    readonly bool friends;

    public CreatorScreen(int slot, bool friends = false)
    {
        this.slot = slot; this.friends = friends;
        name = Util.Pick(Names);
        LookEditor.Randomize(look, null);
        look.Hat = "straw"; look.HatColor = "f2cf6b";
    }

    public void Frame(float dt)
    {
        t += dt;
        Harbour.Draw(dt, 1, 40);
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
        if (Ui.Button(new Rectangle(r.Right() - 100, r.Bottom() - 22, 88, 15), friends ? "Done" : "Start!", ok, false, Pal.Accent) || (ok && Input.Pressed(KeyboardKey.Enter)))
        {
            var p = new Profile { Name = name.Trim(), Look = look };
            p.Save(slot);
            Game.Settings.LastSlot = slot; Game.Settings.Save();
            Snd.Play("quest");
            if (friends) Game.Screen = new FriendsScreen(); else Game.StartSession(p, slot);
            return;
        }
        if (Ui.Button(new Rectangle(r.X + 12, r.Bottom() - 22, 60, 15), "Back") || Input.Pressed(KeyboardKey.Escape)) Game.Screen = friends ? new FriendsScreen() : new SelectScreen();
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
        if (S.WantsTitle) { S.LeaveRoom(); S.Save(); Cloud.Playing(-1); Cloud.Pull(); Harbour.Reset(); Game.Screen = new TitleScreen(); }
    }
}

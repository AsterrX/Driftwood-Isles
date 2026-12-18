using Raylib_cs;

namespace Driftwood;

/// <summary>Create an account or sign in, and look after it. It's the first thing a new player sees, and always optional.</summary>
public sealed class AccountScreen : IScreen
{
    readonly bool welcome;
    bool join, again, changing;
    int field;
    readonly string[] text = { "", "", "" };
    string error, note;
    bool busy;
    float t;
    List<int> guests;

    public AccountScreen(bool welcome = false)
    {
        this.welcome = welcome; join = !Game.Settings.HadAccount;
        if (Account.SignedIn) guests = Cloud.Guests();
    }

    static Rectangle Box => Ui.Center(330, 214);
    public static Rectangle GoSpot => new(Box.CX() - 70, Box.Bottom() - 48, 140, 19);

    /// <summary>For the tester: fills in the fields.</summary>
    public void Fill(bool create, string name, string password) { join = create; text[0] = name; text[1] = text[2] = password; error = null; }
    public bool Busy => busy;
    public string Error => error;

    void Leave() { Snd.Play("close"); Game.Screen = new TitleScreen(); }

    public void Frame(float dt)
    {
        t += dt;
        Harbour.Draw(dt, 0.5f, 60);
        var r = Ui.Panel(Box);
        Ui.Title(r, changing ? "PASSWORD" : Account.SignedIn ? "ACCOUNT" : welcome ? "WELCOME ABOARD" : "ACCOUNT");
        if (!busy && (!welcome && Ui.CloseButton(r) || Input.Pressed(KeyboardKey.Escape)))
        {
            if (changing) { Reset(); return; }
            Leave(); return;
        }
        if (busy)
        {
            for (int i = 0; i < 3; i++) Raylib.DrawCircle((int)r.CX() - 16 + i * 16, (int)(r.CY() + MathF.Sin(t * 6 - i) * 6), 4, i == 1 ? Pal.Accent : Pal.HullLight);
            return;
        }
        if (changing) { Change(r); return; }
        if (Account.SignedIn && !again) { Mine(r); return; }
        SignIn(r);
    }

    void Reset() { changing = again = false; text[0] = text[1] = text[2] = ""; field = 0; error = null; }

    // ------------------------------------------------------------------ the form
    void Field(Rectangle r, int i, string label, bool secret, int max)
    {
        bool on = field == i;
        Text.Draw(label, r.X, r.Y - 11, Pal.InkLight);
        Ui.Soft(r.Inflate(1), on ? Pal.Hull : Pal.Outline);
        Ui.Soft(r, on ? Pal.PaperLight : Pal.PaperDark);
        string shown = secret ? new string('•', text[i].Length) : text[i];
        if (secret) for (int k = 0; k < shown.Length && k < 30; k++) Raylib.DrawRectangle((int)r.X + 7 + k * 6, (int)r.CY() - 1, 3, 3, Pal.Ink);
        else Text.Draw(shown, r.X + 6, r.Y + 5, Pal.Ink);
        if (on && t % 1 < 0.55f) Raylib.DrawRectangle((int)r.X + 6 + (secret ? Math.Min(30, shown.Length) * 6 : Text.Width(shown)), (int)r.Y + 4, 1, 9, Pal.Ink);
        if (Input.Clicked(r)) { field = i; Snd.Play("click"); }
        if (!on) return;
        foreach (char c in Input.Typed) if (text[i].Length < max && (secret ? c >= ' ' : char.IsAsciiLetterOrDigit(c) || c is '.' or '_' or '-')) { text[i] += c; error = null; }
        if (Input.Repeat(KeyboardKey.Backspace) && text[i].Length > 0) { text[i] = text[i][..^1]; error = null; }
    }

    void Tabbing(int fields)
    {
        if (field >= fields) field = 0;
        if (Input.Pressed(KeyboardKey.Tab, KeyboardKey.Down)) field = (field + 1) % fields;
        if (Input.Pressed(KeyboardKey.Up)) field = (field + fields - 1) % fields;
    }

    void SignIn(Rectangle r)
    {
        Text.Draw(welcome ? "An account keeps your anglers safe, on every computer." : "Play your anglers on any computer, Mac or Windows.", r.CX(), r.Y + 32, Pal.InkLight, 1, Align.Center);
        int tab = Ui.Tabs(new Rectangle(r.CX() - 76, r.Y + 47, 160, 15), new[] { "New account", "I have one" }, join ? 0 : 1);
        if (tab == 0 != join) { join = tab == 0; error = null; }
        float w = 190, x = r.CX() - w / 2, y = r.Y + 82;
        int fields = join ? 3 : 2;
        Tabbing(fields);
        if (join)
        {
            Field(new Rectangle(x - 50, y, 130, 17), 0, "Name", false, 16);
            Text.DrawWrapped("Pick a nickname, not your real name.", x + 92, y - 3, 150, Pal.InkLight);
            Field(new Rectangle(x - 50, y + 32, 140, 17), 1, "Password", true, 64);
            Field(new Rectangle(x + 100, y + 32, 140, 17), 2, "Same password again", true, 64);
            Text.Draw("No email needed. Write the password down: nobody can look it up.", r.CX(), y + 56, Pal.InkLight, 1, Align.Center);
        }
        else
        {
            Field(new Rectangle(x, y, w, 17), 0, "Name", false, 16);
            Field(new Rectangle(x, y + 32, w, 17), 1, "Password", true, 64);
        }
        bool ready = Account.GoodName(text[0]) && text[1].Length >= Account.MinPassword && (!join || text[2] == text[1]);
        if (error != null) Text.Draw(error, r.CX(), r.Bottom() - 62, Pal.Red, 1, Align.Center);
        else if (join && text[0].Length > 0 && !Account.GoodName(text[0])) Text.Draw("Names are 3-16 letters, numbers, . - or _", r.CX(), r.Bottom() - 62, Pal.InkLight, 1, Align.Center);
        else if (text[1].Length is > 0 and < Account.MinPassword) Text.Draw($"The password needs {Account.MinPassword} characters or more.", r.CX(), r.Bottom() - 62, Pal.InkLight, 1, Align.Center);
        else if (join && text[2].Length > 0 && text[2] != text[1]) Text.Draw("The passwords aren't the same yet.", r.CX(), r.Bottom() - 62, Pal.InkLight, 1, Align.Center);
        if (Ui.Button(GoSpot, join ? "Create account" : "Sign in", ready, false, Pal.Accent) || ready && Input.Pressed(KeyboardKey.Enter))
        {
            busy = true; error = null;
            Account.SignIn(text[0], text[1], join, e =>
            {
                busy = false; error = e;
                if (e != null) { Snd.Play("error"); return; }
                Snd.Play("quest");
                Game.Settings.HadAccount = true; Game.Settings.Save();
                Reset(); guests = Cloud.Guests();
                Harbour.Reset();
                // nothing to bring along: straight on
                if (welcome && guests.Count == 0) Game.Screen = new TitleScreen();
            });
            return;
        }
        if (Ui.Button(new Rectangle(r.CX() - 70, r.Bottom() - 24, 140, 14), "Play without an account")) Leave();
    }

    // ------------------------------------------------------------------ signed in
    void Mine(Rectangle r)
    {
        float y = r.Y + 40;
        Pics.Icon(Account.Admin ? "star" : "anchor", r.CX(), y + 4, 2);
        Text.Draw(Account.Name, r.CX(), y + 20, Pal.Ink, 2, Align.Center);
        var (say, col) = Account.Expired ? ("Sign in again to keep saving online", Pal.Red) : Account.Busy || Cloud.Fetching ? ("Looking at the harbour book...", Pal.InkLight)
            : Cloud.Offline ? ("No connection. Your anglers are saved here and go online later.", Pal.Red) : Cloud.Synced ? ("Your anglers are safe online", Pal.Hex("3f8a52")) : ("", Pal.InkLight);
        Text.Draw(say, r.CX(), y + 41, col, 1, Align.Center);
        y += 60;
        if (note != null) Text.Draw(note, r.CX(), y + 6, Pal.Hex("3f8a52"), 1, Align.Center);
        else if (guests is { Count: > 0 })
        {
            var b = new Rectangle(r.X + 16, y - 4, r.Width - 32, 44);
            Ui.Panel(b, Style.Inset, false);
            Text.Draw(guests.Count == 1 ? "There's an angler on this computer too." : $"There are {guests.Count} anglers on this computer too.", b.CX(), b.Y + 7, Pal.Ink, 1, Align.Center);
            if (Ui.Button(new Rectangle(b.CX() - 85, b.Y + 22, 170, 16), "Bring them into my account", true, false, Pal.Accent))
            {
                int n = Cloud.BringGuests();
                note = n == 0 ? "All three places are taken already." : n < guests.Count ? $"{n} came along. There was no room for the rest." : n == 1 ? "Welcome aboard!" : "Welcome aboard, everyone!";
                Snd.Play(n > 0 ? "quest" : "error");
            }
        }
        float by = r.Bottom() - 48;
        if (Ui.Button(new Rectangle(r.CX() - 70, by, 140, 19), Account.Expired ? "Sign in again" : "Set sail", true, false, Pal.Accent))
        {
            if (Account.Expired) { again = true; join = false; text[0] = Account.Name; field = 1; }
            else { Snd.Play("open"); Game.Screen = new SelectScreen(); }
            return;
        }
        if (Ui.Button(new Rectangle(r.CX() - 100, r.Bottom() - 24, 96, 14), "New password")) { Reset(); changing = true; }
        if (Ui.Button(new Rectangle(r.CX() + 4, r.Bottom() - 24, 96, 14), "Sign out")) { Account.SignOut(); Harbour.Reset(); guests = null; note = null; Reset(); join = false; }
    }

    void Change(Rectangle r)
    {
        Tabbing(3);
        float x = r.CX() - 95;
        Field(new Rectangle(x, r.Y + 46, 190, 17), 0, "Old password", true, 64);
        Field(new Rectangle(x, r.Y + 80, 190, 17), 1, "New password", true, 64);
        Field(new Rectangle(x, r.Y + 114, 190, 17), 2, "New password again", true, 64);
        bool ready = text[0].Length > 0 && text[1].Length >= Account.MinPassword && text[1] == text[2];
        Text.Draw(error ?? "Your other computers will have to sign in again.", r.CX(), r.Y + 140, error != null ? Pal.Red : Pal.InkLight, 1, Align.Center);
        if (Ui.Button(GoSpot, "Change it", ready, false, Pal.Accent) || ready && Input.Pressed(KeyboardKey.Enter))
        {
            busy = true;
            Account.ChangePassword(text[0], text[1], e => { busy = false; if (e == null) { Reset(); note = "Your password is changed."; Snd.Play("quest"); } else { error = e; Snd.Play("error"); } });
        }
        if (Ui.Button(new Rectangle(r.CX() - 70, r.Bottom() - 24, 140, 14), "Back")) Reset();
    }
}

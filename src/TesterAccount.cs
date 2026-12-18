using Raylib_cs;

namespace Driftwood;

/// <summary>Accounts and online saves against a local server: cd relay, npm run dev (with the test admin in .dev.vars).</summary>
public static partial class Tester
{
    static bool Until(float seconds, Func<bool> done)
    {
        var w = System.Diagnostics.Stopwatch.StartNew();
        while (w.Elapsed.TotalSeconds < seconds) { Frames(1); if (done()) return true; Thread.Sleep(5); }
        return false;
    }

    static void Accounts()
    {
        Session.ShowReveals = false;
        string root = Paths.Data, name = "Kai" + Guid.NewGuid().ToString("N")[..6];
        foreach (var c in new[] { "old", "mac", "pc", "boss" }) if (Directory.Exists(Path.Combine(root, c))) Directory.Delete(Path.Combine(root, c), true);
        void Computer(string c) { Cloud.Playing(-1); Paths.Data = Path.Combine(root, c); Paths.Ensure(); Account.Load(); Cloud.Forget(); Game.Screen = new TitleScreen(); Frames(2); }
        void Sync() { Cloud.Pull(); Until(8, () => !Cloud.Fetching && !Account.Busy); Account.Finish(4000); Frames(3); Account.Finish(4000); Frames(2); }

        Try("sealed saves", () =>
        {
            Computer("old");
            File.WriteAllText(Path.Combine(Paths.GuestSaves, "slot0.json"), new Profile { Name = "Oldie", Coins = 777, Level = 9 }.ToText());
            Profile.SealOld();
            var p = Profile.Load(0);
            Check(p is { Name: "Oldie", Coins: 777 }, "a save from before comes along");
            Check(!File.Exists(Path.Combine(Paths.GuestSaves, "slot0.json")) && File.Exists(Path.Combine(Paths.GuestSaves, "before_3.0", "slot0.json")), "and the original is kept aside");
            var bytes = File.ReadAllBytes(Profile.PathFor(0));
            Check(!System.Text.Encoding.Latin1.GetString(bytes).Contains("Oldie"), "nobody can read it");
            bytes[^3] ^= 1; File.WriteAllBytes(Profile.PathFor(0), bytes);
            Check(Profile.Load(0) == null && File.Exists(Profile.PathFor(0) + ".broken"), "or change it");
            File.WriteAllText(Path.Combine(Paths.GuestSaves, "slot1.json"), new Profile { Coins = 999999 }.ToText());
            Check(Profile.Load(1) == null, "a home-made text save isn't accepted");
        });

        Try("join", () =>
        {
            Computer("mac");
            new Profile { Name = "Marina", Level = 5, Coins = 1234, PlayTime = 900, LastIsland = "Willowmere" }.Save(0);
            var s = new AccountScreen(true); Game.Screen = s; Frames(5);
            s.Fill(true, name, "seashell"); Frames(3); Shot("a_join"); Click(Centre(AccountScreen.GoSpot)); Input.SimMouse = null;
            Check(Until(15, () => Account.SignedIn && !s.Busy), "an account is made: " + s.Error); Frames(5); Shot("a_joined");
            Check(Cloud.BringGuests() == 1 && Profile.Load(0)?.Name == "Marina", "the angler from before comes along"); Sync();
            Check(Cloud.Synced && !Cloud.Offline, "and is online");
        });
        Try("second computer", () =>
        {
            Computer("pc");
            var s = new AccountScreen(); Game.Screen = s; Frames(3);
            s.Fill(false, name, "wrong-one"); Frames(2); Click(Centre(AccountScreen.GoSpot)); Input.SimMouse = null;
            Check(Until(15, () => !s.Busy) && s.Error != null && !Account.SignedIn, "a wrong password: " + s.Error); Shot("a_wrong");
            s.Fill(false, name.ToUpper(), "seashell"); Frames(2); Click(Centre(AccountScreen.GoSpot)); Input.SimMouse = null;
            Check(Until(15, () => Account.SignedIn && !s.Busy), "signed in on another computer: " + s.Error);
            var p = Profile.Load(0);
            Check(p is { Name: "Marina", Coins: 1234, Level: 5 }, "and Marina is here");
            p.Coins = 5000; p.PlayTime = 2000; p.Save(0); Sync();
        });
        Try("back on the first", () =>
        {
            Computer("mac"); Sync();
            Check(Profile.Load(0).Coins == 5000, "what was earned there is here too");
            // both play on without seeing each other
            var p = Profile.Load(0); p.Coins = 6000; p.PlayTime = 2500; p.Save(0);
            Computer("pc"); var q = Profile.Load(0); q.Coins = 9000; q.PlayTime = 4000; q.Save(0); Sync();
            Computer("mac"); Sync();
            Check(Profile.Load(0).Coins == 9000, "both changed: the one that played longer stays");
            Check(Directory.Exists(Path.Combine(Paths.Saves, "backup")) && Directory.GetFiles(Path.Combine(Paths.Saves, "backup")).Length == 1, "the other is in the backup folder");
            Profile.Delete(0); Cloud.Forgot(0); Sync();
            Computer("pc"); Sync();
            Check(Profile.Load(0) == null, "deleted here is deleted there");
        });
        Try("offline", () =>
        {
            Computer("pc");
            string home = Environment.GetEnvironmentVariable("DI_RELAY");
            Environment.SetEnvironmentVariable("DI_RELAY", "ws://127.0.0.1:1");
            new Profile { Name = "Finn", PlayTime = 60 }.Save(1); Sync();
            Check(Cloud.Offline && Profile.Load(1)?.Name == "Finn", "no connection: you still have your anglers");
            Environment.SetEnvironmentVariable("DI_RELAY", home); Sync();
            Check(!Cloud.Offline, "and they go online later");
            Computer("mac"); Sync(); Check(Profile.Load(1)?.Name == "Finn", "Finn arrived");
            bool done = false; string err = "x"; Account.ChangePassword("seashell", "new-shell", e => { err = e; done = true; }); Until(15, () => done); Check(err == null, "new password " + err);
            Computer("pc"); Sync(); Check(Account.Expired && Profile.Load(1) != null, "the other computer has to sign in again, and can still play");
            Game.Screen = new AccountScreen(); Frames(4); Shot("a_expired");
            Account.SignOut(); Frames(2); Check(!Account.SignedIn && Profile.Load(1) == null, "signed out: the account's anglers are put away");
        });
        Try("admin", () =>
        {
            Computer("boss");
            var s = new AccountScreen(); Game.Screen = s; Frames(3);
            s.Fill(false, "Mr.Pickle", "test-admin-pw"); Frames(2); Click(Centre(AccountScreen.GoSpot)); Input.SimMouse = null;
            Check(Until(15, () => Account.SignedIn && !s.Busy) && Account.Admin, "the admin signs in: " + s.Error);
            for (int i = 0; i < 3; i++) Profile.Delete(i);
            var p = new Profile { Name = "Pickle", Coins = 55 }; p.Flags.Add("intro"); p.Save(0);
            Game.StartSession(Profile.Load(0), 0); var S = ((PlayScreen)Game.Screen).S; Frames(20);
            S.Open(new PauseMenu(S)); Frames(3); Shot("a_pause"); S.Menu = null;
            var m = new AdminMenu(S); S.Open(m);
            string log = "";
            for (int t = 0; t < 6; t++)
            {
                m.SetTab(t); S.Menu = m; Frames(4); Shot("a_admin" + t);
                // press every button once
                for (int k = 0; k < 32; k++)
                {
                    if (S.Menu != m) { S.Result = null; S.Open(m); m.SetTab(t); Frames(2); }
                    var b = Ui.Center(440, 236); float w = (b.Width - 24 - 15) / 4;
                    float top = t == 4 ? 76 : t == 5 ? 86 : 60;
                    var at = new System.Numerics.Vector2(b.X + 12 + k % 4 * (w + 5) + w / 2, b.Y + top + k / 4 * 20 + 8);
                    if (at.Y > b.Bottom() - 26) break;
                    Click(at); Frames(2);
                    if (S.P.Level < 1 || float.IsNaN(S.Pl.X)) log += $"tab {t} button {k}; ";
                }
            }
            Input.SimMouse = null; AdminMenu.Fast = AdminMenu.Easy = AdminMenu.Lucky = false; Game.Settings.ShowFps = false;
            Check(log == "" && S.P.Coins != 55, $"every button works ({S.P.Rods.Count} rods, level {S.P.Level}, {S.P.Visited.Count} islands) {log}");
            S.Menu = null; Frames(30); Shot("a_after");
            S.Open(m); Frames(2); var bb = Ui.Center(440, 236); Click(new(bb.Right() - 67, bb.Bottom() - 16)); Frames(5);
            S = ((PlayScreen)Game.Screen).S; Check(S.P.Coins == 55 && S.P.Rods.Count == 1 && S.P.Visited.Count <= 1, "and can all be undone");
            Account.SignOut(); Paths.Data = root;
        });
    }
}

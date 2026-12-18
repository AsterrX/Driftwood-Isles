using System.Diagnostics;
using System.Numerics;
using Raylib_cs;

namespace Driftwood;

/// <summary>
/// Two copies of the game playing together through a real relay (DI_QUICK=6). Both run this at once:
/// DI_ROLE is "host" or "guest", DI_MEET is a folder they use to wait for each other. See tools/test_friends.sh.
/// </summary>
public static partial class Tester
{
    static string role, meet;
    static Session N;

    /// <summary>Plays in real time, since the network doesn't speed up for tests.</summary>
    static bool Play(float seconds, Func<bool> until = null)
    {
        var w = Stopwatch.StartNew();
        double last = 0;
        while (w.Elapsed.TotalSeconds < seconds)
        {
            double now = w.Elapsed.TotalSeconds;
            Game.Step((float)Math.Min(0.1, now - last)); last = now;
            if (until != null && until()) return true;
            Thread.Sleep(Math.Max(0, 14 - (int)((w.Elapsed.TotalSeconds - now) * 1000)));
        }
        return until == null;
    }

    static void Meet(string step)
    {
        File.WriteAllText(Path.Combine(meet, $"{role}.{step}"), "");
        string other = Path.Combine(meet, $"{(role == "host" ? "guest" : "host")}.{step}");
        if (!Play(40, () => File.Exists(other))) { Check(false, $"the other one got to '{step}'"); throw new Exception("lost each other at " + step); }
    }

    static void Put(float x, float y, Dir face = Dir.Down)
    {
        N.Menu = null; N.Result = null; N.Fish.Cancel(); N.P.InBoat = false; N.Boat.Occupied = false;
        N.Pl.X = x; N.Pl.Y = y; N.Pl.Face = face; N.CamX = x - Game.VW / 2; N.CamY = y - Game.VH / 2;
    }

    static void Hold(KeyboardKey k, float seconds) { Input.SimDown.Add(k); Play(seconds); Input.SimDown.Remove(k); }

    static void FriendsTest()
    {
        role = Environment.GetEnvironmentVariable("DI_ROLE"); meet = Environment.GetEnvironmentVariable("DI_MEET");
        bool host = role == "host";
        var p = new Profile { Name = host ? "Robin" : "Wren", Level = host ? 6 : 3, Clock = host ? 15 : 8, Coins = 5000 };
        p.Flags.Add("intro"); p.Stats["h_move"] = 500;
        if (!host) p.Look = new Look { Hat = "none", Hair = "long", HairColor = "c86a3a", Shirt = "e86050", Pants = "3a3a5a" };
        Game.StartSession(p, 1);
        N = ((PlayScreen)Game.Screen).S;
        if (role == "noise") { Noise(); return; }
        Friend F() => N.Here.FirstOrDefault();
        Session Fp() => F().Puppet;
        Play(0.3f);
        Put(Tester.Sq.X + (host ? 0 : 40), Tester.Sq.Y);
        Console.WriteLine($"  islands {N.W.T.Aggregate(17, (a, b) => a * 31 + b):x} {N.W.Props.Aggregate(17, (a, b) => ((a * 31 + (int)MathF.Round(b.X)) * 31 + (int)MathF.Round(b.Y)) * 31 + b.Kind.Sum(c => c)):x}");

        // ---- rooms, through the real menu
        if (host)
        {
            N.Open(new FriendsMenu(N)); Play(0.2f);
            Shot("n_menu");
            Click(Centre(FriendsMenu.OpenTile)); Input.SimMouse = null;
            Check(Play(10, () => N.Online), "a room opens");
            Play(0.3f); Shot("n_room");
            File.WriteAllText(Path.Combine(meet, "code.tmp"), N.RoomCode); File.Move(Path.Combine(meet, "code.tmp"), Path.Combine(meet, "code"));
        }
        else
        {
            Play(40, () => File.Exists(Path.Combine(meet, "code")));
            string code = File.ReadAllText(Path.Combine(meet, "code"));
            // joining happens on the title screen
            N.Save();
            var f = new FriendsScreen(); Game.Screen = f; Play(0.3f); Shot("n_title");
            f.Type("22222"); Play(0.2f); Click(Centre(FriendsScreen.JoinSpot)); Input.SimMouse = null;
            Check(Play(10, () => f.Error != null) && Game.Screen == f, "a wrong code says so: " + f.Error);
            Shot("n_wrong");
            for (int i = 0; i < 5; i++) { Key(KeyboardKey.Backspace); Play(0.1f); }
            f.Type(code); Play(0.2f); Key(KeyboardKey.Enter);
            Check(Play(10, () => Game.Screen is PlayScreen), "the right code gets you in");
            N = ((PlayScreen)Game.Screen).S; N.Menu = null;
            Check(N.Online && N.P.Name == "Wren", "with the angler you picked");
        }
        Check(Play(60, () => N.Here.Count() == 1), "we can see each other");
        Check(F().Name == (host ? "Wren" : "Robin") && F().Hello.Level == (host ? 3 : 6) && Fp().Pl.Look.Hair == (host ? "long" : "short"), "with the right name, level and looks");
        Check(N.IsHost == host, "the one who opened the room is the host");
        if (!host) N.Open(new FriendsMenu(N));
        Play(0.5f); Shot("n_room2"); N.Menu = null;
        Meet("together");

        // ---- time and weather
        if (!host) Check(Play(6, () => MathF.Abs(N.P.Clock - 15) < 0.6f) && N.P.Day == 1, $"the guest gets the host's time ({N.P.Clock:0.0})");
        Meet("time");
        if (!host) { N.SetWeather("rain", 4); N.P.AddItem(Items.Consumables.First(i => i.Kind == "charm" && i.Weather == "fog").Id, 1); N.UseItem(Items.Consumables.First(i => i.Kind == "charm" && i.Weather == "fog").Id); }
        Check(Play(6, () => N.P.Weather == "fog"), "a weather charm changes the sky for both");
        Play(2.5f); Check(N.P.Weather == "fog", "and it stays");
        Meet("weather");
        N.SetWeather("clear", 9);
        if (!host) { N.Menu = null; N.RestUntil(7); }
        Check(Play(6, () => N.P.Clock is >= 7 and < 8), "a rest at the campfire is for everybody"); Play(2.5f);
        Check(N.P.Day == 2 && N.P.Clock is >= 7 and < 8, $"and it's the same morning (day {N.P.Day}, {N.P.Clock:0.0})");
        Meet("rest");

        // ---- walking
        Put(Tester.Sq.X + (host ? 0 : 60), Tester.Sq.Y); Meet("walk0");
        if (host) { float x0 = N.Pl.X; Hold(KeyboardKey.D, 1.2f); Meet("walk"); }
        else
        {
            var xs = new List<float>(); bool moved = false;
            Play(1.5f, () => { xs.Add(Fp().Pl.X); moved |= Fp().Pl.Moving; return false; });
            float jump = xs.Zip(xs.Skip(1), (a, b) => MathF.Abs(b - a)).Max();
            Check(moved && xs[^1] - xs[0] > 60, $"a friend walks ({xs[^1] - xs[0]:0}px)"); Check(jump < 12, $"smoothly (biggest step {jump:0.0}px)");
            Meet("walk");
        }
        Play(0.6f); Meet("walked");
        Check(MathF.Abs(F().Puppet.Pl.Y - Tester.Sq.Y) < 3 && !Fp().Pl.Moving, "and stops where they stopped");

        // ---- feelings, bonks, fireworks, ball
        if (host) N.Feel("laugh"); else Check(Play(3, () => Fp().Emote == "laugh" && Fp().EmoteT > 0), "feelings show"); Play(0.2f); if (!host) Shot("n_feel");
        Meet("feel");
        Put(Tester.Sq.X + (host ? 0 : 14), Tester.Sq.Y, host ? Dir.Right : Dir.Left); Play(0.7f); Meet("bonk0");
        if (host)
        {
            var bat = new FishItem { Uid = N.P.NextUid++, Fid = "manta_ray", W = 60, Value = 80 }; N.P.Bag.Add(bat); N.AddToHotbar("fish:" + bat.Uid, true, true);
            N.SelectSlot(N.P.Hotbar.IndexOf("fish:" + bat.Uid)); Play(0.5f); Meet("bonk1"); Key(KeyboardKey.Space); Play(0.3f); Shot("n_bonk");
        }
        else { float x = N.Pl.X; Meet("bonk1"); Check(Fp().HeldFish?.Fid == "manta_ray", "you see the fish they hold"); Shot("n_held"); Check(Play(3, () => N.Emote == "wow" && N.Pl.X > x + 5), "and feel it when they swing it"); }
        Meet("bonked");
        N.SelectSlot(N.P.Hotbar.FindIndex(h => h.StartsWith("rod:")));
        if (!host) { N.P.AddItem("firework", 1); N.UseItem("firework"); } else Check(Play(3, () => N.Rockets.Count > 0), "fireworks fly for everyone");
        Play(1.5f); Meet("rocket");
        var ball = N.W.Balls[0]; ball.Reset(); Put(ball.X + (host ? -40 : 50), ball.Y + 30); Play(1.5f); Meet("ball0");
        float bx = ball.X;
        if (!host) ball.Kick(N, new Vector2(1, 0), 90, 60, true);
        Check(Play(3, () => ball.X > bx + 15), "a kicked ball moves for both"); Play(3); Meet("ball");
        File.WriteAllText(Path.Combine(meet, role + ".ballx"), $"{ball.X:0.0} {ball.Y:0.0}"); Meet("ball2");
        var there = File.ReadAllText(Path.Combine(meet, (host ? "guest" : "host") + ".ballx")).Split(' ').Select(float.Parse).ToArray();
        Check(Vector2.Distance(new(there[0], there[1]), new(ball.X, ball.Y)) < 6, $"and ends up in the same place (here {ball.X:0},{ball.Y:0}, there {there[0]:0},{there[1]:0})");

        // ---- villagers walk the same way
        Put(Tester.Sq.X + (host ? 0 : 30), Tester.Sq.Y + 4); Play(8); Meet("npc0");
        File.WriteAllText(Path.Combine(meet, role + ".npc"), string.Join(' ', N.W.Npcs.Select(n => $"{n.X:0} {n.Y:0}"))); Meet("npc1");
        var na = File.ReadAllText(Path.Combine(meet, "host.npc")).Split(' ').Select(float.Parse).ToArray(); var nb = File.ReadAllText(Path.Combine(meet, "guest.npc")).Split(' ').Select(float.Parse).ToArray();
        float worst = Enumerable.Range(0, na.Length / 2).Max(i => Vector2.Distance(new(na[i * 2], na[i * 2 + 1]), new(nb[i * 2], nb[i * 2 + 1])));
        Check(worst < 24, $"villagers are in the same places (at most {worst:0}px apart)");

        // ---- fishing side by side
        Put(Tester.Deck.X, Tester.Deck.Y + (host ? 0 : -26), Dir.Right); Play(0.7f); Meet("fish0");
        Check(N.Company, "fishing together is luckier");
        if (host)
        {
            Input.SimPressed.Add(KeyboardKey.Space); Input.SimDown.Add(KeyboardKey.Space); Play(0.5f); Input.SimDown.Clear(); Input.SimReleased.Add(KeyboardKey.Space); Play(1.2f); Meet("cast");
            N.OnCatch(new CatchResult { Item = new FishItem { Fid = "moonlit_koi", W = 6.42f, Value = 140, Mut = "Shiny" }, Zone = "pond" }); N.Fish.Cancel(); Play(0.5f); N.Result = null;
        }
        else
        {
            var seen = new HashSet<string>(); Play(2.4f, () => { seen.Add(Fp().Fish.State); return seen.Contains("wait"); });
            Check(seen.Contains("charge") && seen.Contains("cast") && seen.Contains("wait"), "you see them cast (" + string.Join(", ", seen) + ")"); Play(0.4f); Shot("n_fishing"); Meet("cast");
            Check(Play(3, () => N.Toasts.Any(t => t.Text.Contains("Shiny Moonlit Koi"))), "and hear about a special catch"); Shot("n_catch");
        }
        Meet("caught");

        // ---- derby
        if (!host) N.StartDerby(true);
        Check(Play(3, () => N.DerbyOn), "a derby starts for both");
        N.OnCatch(new CatchResult { Item = new FishItem { Fid = "barred_grouper", W = host ? 20 : 45, Value = 50 }, Zone = "ocean" }); N.Result = null;
        Check(Play(3, () => MathF.Abs(F().DerbyKg - (host ? 45 : 20)) < 0.1f), $"with everyone's haul on the board ({F().DerbyKg})"); Shot("n_derby");
        Meet("derby"); N.DerbyT = 0.2f; Check(Play(5, () => N.Banner == (host ? "WREN WINS!" : "YOU WIN!")), "and a winner: " + N.Banner);
        Meet("derby2"); Play(1);

        // ---- race
        bool asked = false; var c = N.Courses[0]; var start = c.Gates[0]; var back = Vector2.Normalize(c.Gates[0] - c.Gates[1]); var side = new Vector2(-back.Y, back.X);
        N.P.Boat = N.Boat.Id = host ? "skiff" : "sailboat"; if (!N.P.Boats.Contains(N.P.Boat)) N.P.Boats.Add(N.P.Boat);
        var at = start + back * 50 + side * (host ? 12 : -12);
        N.Boat.X = at.X; N.Boat.Y = at.Y; N.Boat.Vx = N.Boat.Vy = 0; N.Boat.Heading = MathF.Atan2(-back.Y, -back.X); N.P.InBoat = N.Boat.Occupied = true; N.Pl.X = at.X; N.Pl.Y = at.Y;
        Play(1); Check(Fp().InBoat && Fp().Boat.Id == (host ? "sailboat" : "skiff"), "you see their boat"); Meet("race0");
        if (host) Play(6, () => { Steer(N, start); if (N.RaceHere != null) { if (!asked) { asked = true; Shot("n_race_ask"); } Key(KeyboardKey.E); } return N.LineT > 0; });
        Check(Play(6, () => N.LineT > 0), "boats at the start line up together"); Input.SimDown.Clear(); Play(0.4f); Shot("n_lineup");
        Check(Play(4, () => N.Race != null), "and go at the same time");
        bool shot = false, win = false;
        Play(40, () => { if (N.Race == null) return true; Steer(N, c.Gates[N.Race.Next % c.Gates.Count]); if (!shot && N.Race.Next == 4) { shot = true; Shot("n_race"); Console.WriteLine($"  at gate 4: place {N.Placing()}"); } return false; });
        Input.SimDown.Clear();
        Check(N.Record("race_willow") > 0, $"{N.P.Boat} finishes ({N.Record("race_willow"):0.0}s): {N.Banner}"); Shot("n_finish");
        Check(N.Banner == (host ? "1st!" : "2nd!"), "in the right place");
        Meet("raced");

        // ---- a legend, pulled in together
        Session.ShowReveals = true; var lg = Session.Legends[0]; N.Race = null; N.Result = null; N.Fish.Cancel();
        N.Boat.X = lg.X + (host ? -60 : 70); N.Boat.Y = lg.Y + (host ? 10 : 40); N.Boat.Vx = N.Boat.Vy = 0; N.P.InBoat = N.Boat.Occupied = true; N.Pl.X = N.Boat.X; N.Pl.Y = N.Boat.Y; N.Pl.Face = host ? Dir.Right : Dir.Left; Play(1); Meet("boss0");
        if (host)
        {
            if (!N.P.Rods.Contains("leviathan")) N.P.Rods.Add("leviathan"); N.AddToHotbar("rod:leviathan", true, true); N.Fish.Aim = new(1, 0); N.Fish.DebugBoss(lg, new(lg.X, lg.Y));
            Play(6, () => !N.Fish.Rising); N.Fish.Loss = 0; N.Fish.Gain = 0; N.Fish.SnapAt = -1; float p0 = N.Fish.Progress; Meet("boss1");
            Check(Play(12, () => N.Fish.Progress > p0 + 0.1f), $"a friend's pulls move the fight ({p0:0.00} to {N.Fish.Progress:0.00})"); Shot("n_boss_host"); Meet("boss2");
            N.Fish.Phase = 2; N.Fish.Gain = 5; Play(8, () => { N.Fish.Progress = 1; N.Fish.BarX = Math.Clamp(N.Fish.FishX - N.Fish.BarW / 2, 0, 1 - N.Fish.BarW); return N.Fish.State == "haul"; });
            Check(Play(6, () => N.Result != null) && N.LegendBeaten(lg.Id), "and it's landed"); N.Result = null; Meet("boss3");
        }
        else
        {
            Check(Play(5, () => F().Boss == lg && Fp().Fish.Rising), "you see it rise on their hook"); Play(2, () => Fp().Fish.RiseT > 1.8f); Shot("n_boss_rise"); Meet("boss1");
            Check(Play(3, () => N.Helping == F()), "and you can grab the line"); long c0 = N.P.Coins; int good = 0;
            Play(12, () => { if (N.BeatNow > 0.94f) { Key(KeyboardKey.E); if (N.MyHeaves > good) { good = N.MyHeaves; if (good == 3) Shot("n_boss_help"); } } return good >= 5; });
            Check(good >= 5, $"pulling on the beat works ({good})"); Meet("boss2");
            Check(Play(14, () => N.P.Coins > c0), $"helpers get a share (+{N.P.Coins - c0}c)"); Check(!N.LegendBeaten(lg.Id), "but it's still theirs to beat"); Shot("n_boss_share"); Meet("boss3");
        }
        Session.ShowReveals = false;

        // ---- map and a dropped connection
        N.Open(new MapMenu(N)); Play(0.3f); Shot("n_map"); N.Menu = null;
        Put(Tester.Sq.X + (host ? 0 : 40), Tester.Sq.Y); Play(0.5f); Meet("drop0");
        if (!host) { N.DropForTest(); Check(Play(10, () => N.Net == Session.Link.On && N.Here.Count() == 1), "a lost connection comes back by itself"); }
        else Play(3);
        Meet("drop1"); Play(1); Check(N.Here.Count() == 1 && N.Friends.Count == 1, "and nobody is there twice");
        Meet("drop2");

        // ---- the host leaves
        if (host) { N.LeaveRoom(); Play(1); Check(!N.Online && !N.Here.Any(), "leaving works"); }
        else { Check(Play(6, () => N.Friends.Count == 0) && N.Online && N.IsHost, "the room goes on, and the guest takes over as host"); N.LeaveRoom(wait: true); }
        Console.WriteLine(fails == 0 ? "FRIENDS OK" : $"FRIENDS {fails} FAILURES");
    }

    /// <summary>Three strangers send nonsense (relay/test/noise.js); the game has to shrug it off.</summary>
    static void Noise()
    {
        Put(Tester.Sq.X, Tester.Sq.Y);
        N.OpenRoom();
        if (!Play(10, () => N.Online)) { Check(false, "a room opens"); return; }
        File.WriteAllText(Path.Combine(meet, "code.tmp"), N.RoomCode); File.Move(Path.Combine(meet, "code.tmp"), Path.Combine(meet, "code"));
        Check(Play(20, () => N.Here.Count() == 3), "four can play");
        Play(1.5f); Shot("n_four");
        N.Open(new FriendsMenu(N)); Play(0.5f); Shot("n_full"); N.Menu = null;
        File.WriteAllText(Path.Combine(meet, "go"), "");
        Play(12); Shot("n_noise");
        N.Open(new MapMenu(N)); Play(1); N.Menu = null;
        Check(N.Online && float.IsFinite(N.Pl.X + N.Pl.Y + N.P.Clock) && N.P.Clock is >= 0 and <= 24 && N.P.Coins == 5000, "nonsense from strangers does no harm");
        N.LeaveRoom(wait: true);
        Console.WriteLine(fails == 0 ? "FRIENDS OK" : $"FRIENDS {fails} FAILURES");
    }

    static Vector2 Centre(Rectangle r) => new(r.X + r.Width / 2, r.Y + r.Height / 2);
}

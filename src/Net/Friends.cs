using System.Numerics;
using System.Text;
using System.Text.Json;
using Raylib_cs;

namespace Driftwood;

/// <summary>What everybody tells the others about themselves when they meet.</summary>
public sealed class Hello
{
    public string Name { get; set; } = "Friend";
    public Look Look { get; set; } = new();
    public int Level { get; set; } = 1;
    public int Species { get; set; }
    public string BestFish { get; set; }
    public float BestKg { get; set; }
    public Dictionary<string, float> Records { get; set; } = new();
}

/// <summary>Where a friend was and what they were doing at one moment.</summary>
public struct Moment
{
    public double T;             // their clock, in seconds
    public float X, Y, Lift, BoatX, BoatY, Heading, Power, AimX, AimY, BobX, BobY;
    public Dir Face;
    public int Lean;             // walking diagonally: -1 left, 1 right
    public bool Moving, Swimming, InBoat, Boosting;
    public string Boat, Fishing, Hand;
    public int Gate;             // next race gate, 0 = not racing
}

/// <summary>
/// Someone else in the room. Their character is a puppet: a Session that never runs by itself and only gets
/// moved around, so all the normal drawing (rods, boats, held fish) works for them too.
/// </summary>
public sealed class Friend
{
    public readonly int Id;
    public readonly Session Puppet;
    public Hello Hello;
    public string Name => Hello?.Name ?? "...";
    public bool Ready => Hello != null && moments.Count > 0;
    public int Gate;
    public Legend Boss;            // the giant on their hook right now
    public float BossProgress;
    public double BossAt, HeaveAt = -99;
    public int HeaveTo;
    public float DerbyKg;
    public double LastHeard;
    readonly List<Moment> moments = new();
    double offset = double.MaxValue;
    const double Delay = 0.18;       // shown a little in the past, so there's always somewhere to move to

    public Friend(int id, World w) { Id = id; Puppet = new Session(w); }

    public void Meet(Hello h)
    {
        Hello = h;
        Puppet.P.Name = h.Name; Puppet.P.Level = h.Level;
        Puppet.Pl.Look = Puppet.P.Look = h.Look;
    }

    public void Add(Moment m, double now)
    {
        if (moments.Count > 0 && m.T <= moments[^1].T) return;
        // their clock against ours: the fastest message is the most honest one, and slow drift is followed
        double o = now - m.T;
        offset = o < offset || o > offset + 5 ? o : offset + 0.0005;
        moments.Add(m);
        if (moments.Count > 40) moments.RemoveAt(0);
    }

    static float Mix(float a, float b, float k) => a + (b - a) * k;

    public void Update(Session s, float dt, double now)
    {
        if (moments.Count == 0) return;
        double t = now - offset - Delay;
        while (moments.Count > 2 && moments[1].T <= t) moments.RemoveAt(0);
        var a = moments[0];
        var b = moments.Count > 1 ? moments[1] : a;
        if (b.T <= t) a = b;
        float k = b.T > a.T ? Math.Clamp((float)((t - a.T) / (b.T - a.T)), 0, 1) : 1;
        // standing still isn't sent, so a long gap means they only just started moving
        if (b.T - a.T > 0.25) k = Math.Clamp((float)((t - (b.T - 0.1)) / 0.1), 0, 1);
        if (MathF.Abs(b.X - a.X) + MathF.Abs(b.Y - a.Y) > 90) k = k < 1 ? 0 : 1;      // through a cave mouth
        var p = Puppet;
        var P = p.P;
        float px = p.Boat.X, py = p.Boat.Y;
        p.Time = s.Time;
        p.CamX = s.CamX; p.CamY = s.CamY;
        p.Pl.X = Mix(a.X, b.X, k); p.Pl.Y = Mix(a.Y, b.Y, k); p.Pl.Lift = Mix(a.Lift, b.Lift, k);
        bool far = MathF.Abs(b.BoatX - a.BoatX) + MathF.Abs(b.BoatY - a.BoatY) > 120;
        float bk = far ? (k < 1 ? 0 : 1) : k;
        p.Boat.X = Mix(a.BoatX, b.BoatX, bk); p.Boat.Y = Mix(a.BoatY, b.BoatY, bk);
        float turn = MathF.IEEERemainder(b.Heading - a.Heading, MathF.PI * 2);
        p.Boat.Heading = MathF.IEEERemainder(a.Heading + turn * k, MathF.PI * 2);
        var c = k < 0.5f ? a : b;
        p.Pl.Face = c.Face; p.Pl.Lean = c.Lean; p.Pl.Swimming = c.Swimming;
        p.Pl.Moving = c.Moving && b.T > t - 0.5;
        p.Pl.Anim = p.Pl.Moving ? p.Pl.Anim + dt * 9.5f : 0;
        P.InBoat = p.Boat.Occupied = c.InBoat;
        P.Boat = p.Boat.Id = c.Boat;
        p.Boat.Boosting = c.Boosting;
        if (dt > 0 && !far)
        {
            float ease = Math.Min(1, dt * 10);
            p.Boat.Vx += ((p.Boat.X - px) / dt - p.Boat.Vx) * ease; p.Boat.Vy += ((p.Boat.Y - py) / dt - p.Boat.Vy) * ease;
        }
        else if (far) { p.Boat.Vx = p.Boat.Vy = 0; p.Boat.Wake.Clear(); }
        if (c.InBoat && p.Boat.Speed > 12) p.Boat.Row += dt * (c.Boat == "kayak" ? 6.5f : 4.6f) * (c.Boosting ? 1.5f : 1);
        p.Boat.UpdateWake(dt);
        p.SetHand(c.Hand);
        p.Fish.Act(c, dt);
        p.EmoteT = Math.Max(0, p.EmoteT - dt);
        p.SwingT = Math.Max(0, p.SwingT - dt);
        if (p.EmoteT > 0.9f && !c.InBoat && !c.Swimming && p.Emote is "laugh" or "music" or "wow" or "heart" && p.EmoteT > 0.9f) p.Pl.Lift += MathF.Abs(MathF.Sin(p.EmoteT * 8)) * 4;
        Gate = c.Gate;
    }
}

/// <summary>Playing together. Everyone runs their own game; this keeps the shared parts of it the same.</summary>
public sealed partial class Session
{
    // ------------------------------------------------------------------ puppets
    public readonly bool IsPuppet;

    /// <summary>A puppet for a friend: something to draw, with no game of its own.</summary>
    public Session(World w)
    {
        IsPuppet = true;
        P = new Profile(); Slot = -1; W = w;
        Pl.Look = P.Look;
        Fish = new Fishing(this);
        Boat.X = Boat.Y = -9999;
    }

    string hand;
    public void SetHand(string h)
    {
        if (h == hand) return;
        hand = h;
        P.HotbarSel = 0; P.Hotbar[0] = ""; P.Bag.Clear();
        var q = (h ?? "").Split(':');
        if (q[0] == "rod" && q.Length == 2 && Items.RodById.ContainsKey(q[1])) { P.Rod = q[1]; P.Hotbar[0] = h; }
        else if (q[0] == "fish" && q.Length == 4 && FishData.ById.ContainsKey(q[1]))
        {
            P.Bag.Add(new FishItem { Uid = 1, Fid = q[1], W = Num(q[2], 0, 100000), Mut = Mutation(q[3]) });
            P.Hotbar[0] = "fish:1";
        }
    }

    static string Mutation(string m) => !string.IsNullOrEmpty(m) && Items.Mutations.ContainsKey(m) ? m : null;

    // ------------------------------------------------------------------ the room
    public enum Link { Off, Connecting, On, Lost }
    public Link Net;
    public string RoomCode, NetError;
    public readonly Dictionary<int, Friend> Friends = new();
    public IEnumerable<Friend> Here => Friends.Values.Where(f => f.Ready);
    public bool Online => Net is Link.On or Link.Lost;
    public int MyId;
    /// <summary>The one who has been here longest decides about the time, the weather and the villagers.</summary>
    public bool IsHost => !Online || Friends.Keys.All(id => id > MyId);
    public bool NpcsFollow => Online && !IsHost && netNow - npcNews < 4;

    RelayLink link;
    string netKey, lastState, lastHello, lastWorld;
    bool hosting, synced;
    int tries;
    double netNow, sendAt, stateAt, helloAt, worldAt, pingAt, retryAt, lostAt, npcAt, npcNews = -99, worldDeaf;
    readonly StringBuilder post = new();

    public void OpenRoom() { hosting = true; tries = 0; netKey = Guid.NewGuid().ToString("N"); RoomCode = RelayLink.NewCode(); Connect("host"); }
    public void JoinRoom(string code) { hosting = false; netKey = Guid.NewGuid().ToString("N"); RoomCode = code; Connect("join"); }

    void Connect(string how)
    {
        NetError = null;
        if (RelayLink.Address == "") { NetError = "Online play isn't switched on yet."; return; }
        link?.Leave();
        link = new RelayLink(RoomCode, how, netKey);
        if (Net != Link.Lost) Net = Link.Connecting;
    }

    public void LeaveRoom(string why = null, bool wait = false)
    {
        if (wait) link?.LeaveAndWait(); else link?.Leave();
        link = null;
        Net = Link.Off; NetError = why; synced = false; MyId = 0;
        Friends.Clear();
        post.Clear(); lastState = lastHello = lastWorld = null;
        LineT = 0; LineCourse = null;
        foreach (var n in W.Npcs) n.Unfollow();
    }

    /// <summary>The pier to land at to meet a friend, or why you can't yet.</summary>
    public (Dock to, string why) WayTo(Friend f)
    {
        if (Fish.Busy || Race != null || Pl.Swimming) return (null, "Finish what you're doing first");
        var at = f.Puppet.InBoat ? new Vector2(f.Puppet.Boat.X, f.Puppet.Boat.Y) : new Vector2(f.Puppet.Pl.X, f.Puppet.Pl.Y);
        if (World.InCaves(at.Y)) return (null, "They're down in a cave");
        var dock = W.Docks.MinBy(d => Vector2.DistanceSquared(d.PostPos, at));
        if (dock.Region != "willow" && !(P.Visited.Contains(dock.Region) && IsOpen(dock.Region))) return (null, $"You haven't found {World.RegionNames[dock.Region]} yet");
        return (dock, null);
    }

    /// <summary>Connects before the game itself has started, from the title screen.</summary>
    public void NetTick(float dt) => UpdateNet(dt);

    /// <summary>Once per drawn frame, also while a menu is open.</summary>
    void UpdateNet(float dt)
    {
        netNow = Raylib.GetTime();
        if (link == null) return;
        while (link.Inbox.TryDequeue(out var text))
        {
            try { Receive(text); } catch { /* never let someone else's message break the game */ }
            if (link == null) return;
        }
        if (Net == Link.On && link.Silence > 12) { link.Leave(); Lose(); return; }
        if (link.Closed) { HungUp(); return; }
        if (Net == Link.Lost && netNow - lostAt > 40) { Toast("Lost the connection.", Pal.Red, "x"); LeaveRoom("Lost the connection."); return; }
        foreach (var f in Friends.Values) f.Update(this, dt, netNow);
        if (Net != Link.On) return;

        if (netNow >= pingAt) { pingAt = netNow + 4; link.Send("ping"); }
        if (netNow < sendAt) return;
        sendAt = netNow + 0.1;
        if (Friends.Count == 0) { post.Clear(); return; }      // nobody to tell
        TellState(); TellHello(); TellBoss();
        if (IsHost) { TellWorld(); TellNpcs(); }
        // everything from the last tenth of a second goes out as one message
        if (post.Length > 0) { link.Send(post.ToString()); post.Clear(); }
    }

    /// <summary>Pulls the plug without saying goodbye, for the tester.</summary>
    public void DropForTest() => link.Cut();

    void Lose()
    {
        if (Net != Link.Lost) { Net = Link.Lost; lostAt = netNow; }
        retryAt = netNow + 0.5;
        Connect("back");
    }

    void HungUp()
    {
        int why = link.Reason;
        if (Net == Link.Connecting)
        {
            if (why == RelayLink.Taken && hosting && tries++ < 5) { RoomCode = RelayLink.NewCode(); Connect("host"); return; }
            LeaveRoom(why switch
            {
                RelayLink.NoRoom => "There's no room with that code.",
                RelayLink.Full => "That room is full.",
                RelayLink.Version => "You need the same version of the game.",
                _ => "Can't connect. Are you online?",
            });
            Snd.Play("error");
            return;
        }
        if (why is RelayLink.Version or RelayLink.Full or RelayLink.TooMuch) { LeaveRoom("Lost the connection."); Toast("Lost the connection.", Pal.Red, "x"); return; }
        if (Net == Link.On) { Lose(); return; }
        if (netNow >= retryAt) { retryAt = netNow + 2; Connect("back"); }
    }

    // ------------------------------------------------------------------ talking
    static string F(float v) => MathF.Round(v, 1).ToString();
    static float Num(string s, float lo, float hi) => float.TryParse(s, out var v) && float.IsFinite(v) ? Math.Clamp(v, lo, hi) : lo;
    const float FarX = World.W * 16, FarY = World.H * 16;

    void Tell(string line) { if (Net == Link.On && Friends.Count > 0) post.Append(post.Length > 0 ? "\n" : "").Append(line); }

    void TellState()
    {
        var held = HeldFish;
        string inHand = RodSelected ? "rod:" + Rod.Id : held != null ? $"fish:{held.Fid}:{held.W:0.##}:{held.Mut}" : "";
        int flags = (Pl.Moving ? 1 : 0) | (Pl.Swimming ? 2 : 0) | (InBoat ? 4 : 0) | (Boat.Boosting ? 8 : 0) | (Pl.Lean > 0 ? 16 : Pl.Lean < 0 ? 32 : 0);   // older copies ignore the lean bits
        var bob = Fish.State == "cast" ? Fish.CastTo : Fish.Bob;
        string now = string.Join('|', F(Pl.X), F(Pl.Y), F(Pl.Lift), (int)Pl.Face, flags, F(Boat.X), F(Boat.Y), MathF.Round(Boat.Heading, 2), Boat.Id,
            Fish.State, MathF.Round(Fish.Power, 2), MathF.Round(Fish.Aim.X, 2), MathF.Round(Fish.Aim.Y, 2), F(bob.X), F(bob.Y), inHand, Race?.Next ?? 0);
        if (now == lastState && netNow < stateAt) return;
        lastState = now; stateAt = netNow + 2;
        Tell($"s|{netNow:0.000}|{now}");
    }

    Hello Me()
    {
        var best = P.Journal.Where(j => FishData.ById.TryGetValue(j.Key, out var f) && !f.Junk).OrderByDescending(j => j.Value.Best).FirstOrDefault();
        return new Hello { Name = P.Name, Look = Pl.Look, Level = P.Level, Species = Species, BestFish = best.Key, BestKg = best.Value?.Best ?? 0, Records = P.Records };
    }

    void TellHello()
    {
        if (netNow < helloAt) return;
        helloAt = netNow + 3;
        string me = JsonSerializer.Serialize(Me());
        if (me == lastHello) return;
        lastHello = me;
        Tell("h|" + me);
    }

    void TellWorld()
    {
        string sky = P.Weather;
        if (netNow < worldAt && sky == lastWorld) return;
        worldAt = netNow + 2; lastWorld = sky;
        Tell($"w|{P.Clock:0.0000}|{sky}");
    }

    void TellNpcs()
    {
        if (netNow < npcAt) return;
        npcAt = netNow + 0.25;
        var line = new StringBuilder("n");
        for (int i = 0; i < W.Npcs.Count; i++)
        {
            var n = W.Npcs[i];
            string at = $"{F(n.X)},{F(n.Y)},{(int)n.Face}";
            if (n.Told == at) continue;
            n.Told = at;
            line.Append('|').Append(i).Append(',').Append(at);
        }
        Tell(line.ToString());
    }

    /// <summary>Somebody new needs everything from the start.</summary>
    void TellAll()
    {
        lastState = lastHello = lastWorld = null; helloAt = worldAt = npcAt = 0;
        foreach (var n in W.Npcs) n.Told = null;
        if (IsHost) foreach (var b in W.Balls) TellBall(b);
        if (DerbyOn && derbyFree) Tell($"D|{DerbyT:0.0}|{DerbyKg:0.0}");
    }

    public void TellBall(Ball b) => Tell($"k|{W.Balls.IndexOf(b)}|{F(b.X)}|{F(b.Y)}|{F(b.Z)}|{F(b.Vx)}|{F(b.Vy)}|{F(b.Vz)}|{b.Juggle}");

    // ------------------------------------------------------------------ listening
    void Receive(string text)
    {
        if (text.StartsWith('!'))
        {
            using var d = JsonDocument.Parse(text[1..]);
            var r = d.RootElement;
            if (r.TryGetProperty("you", out var you))
            {
                bool again = Net == Link.Lost;
                MyId = you.GetInt32(); Net = Link.On; synced = false; NetError = null;
                var all = r.GetProperty("all").EnumerateArray().Select(e => e.GetInt32()).ToHashSet();
                foreach (int id in Friends.Keys.Where(id => !all.Contains(id)).ToList()) Friends.Remove(id);
                foreach (int id in all) if (!Friends.ContainsKey(id)) Friends[id] = new Friend(id, W);
                TellAll();
                if (!again) Snd.Play("quest");
            }
            else if (r.TryGetProperty("in", out var came)) { Friends[came.GetInt32()] = new Friend(came.GetInt32(), W); TellAll(); }
            else if (r.TryGetProperty("out", out var left) && Friends.Remove(left.GetInt32(), out var gone) && gone.Hello != null)
            {
                Snd.Play("close");
                Toast($"{gone.Name} left", Pal.Paper, "door");
                if (IsHost) foreach (var n in W.Npcs) n.Unfollow();
            }
            return;
        }
        int colon = text.IndexOf(':');
        if (colon < 1 || !int.TryParse(text[..colon], out int from) || !Friends.TryGetValue(from, out var who)) return;
        who.LastHeard = netNow;
        bool boss = Friends.Keys.All(id => id >= from) && from < MyId;
        foreach (var line in text[(colon + 1)..].Split('\n'))
            try { Hear(who, boss, line); } catch { /* skip what doesn't make sense */ }
    }

    void Hear(Friend who, bool boss, string line)
    {
        if (line.StartsWith("h|"))
        {
            var h = JsonSerializer.Deserialize<Hello>(line[2..]);
            if (h == null) return;
            bool first = who.Hello == null;
            who.Meet(Tidy(h));
            if (first) { Snd.Play("levelup"); Toast($"{who.Name} is here!", Pal.Gold, "heart"); }
            return;
        }
        var q = line.Split('|');
        var pup = who.Puppet;
        Vector2 At() => new(pup.Pl.X, pup.Pl.Y);
        switch (q[0])
        {
            case "s":
            {
                int flags = int.Parse(q[6]);
                who.Add(new Moment
                {
                    T = double.Parse(q[1]), X = Num(q[2], 0, FarX), Y = Num(q[3], 0, FarY), Lift = Num(q[4], 0, 30), Face = (Dir)Math.Clamp(int.Parse(q[5]), 0, 3),
                    Moving = (flags & 1) != 0, Swimming = (flags & 2) != 0, InBoat = (flags & 4) != 0, Boosting = (flags & 8) != 0, Lean = (flags & 16) != 0 ? 1 : (flags & 32) != 0 ? -1 : 0,
                    BoatX = Num(q[7], 0, FarX), BoatY = Num(q[8], 0, FarY), Heading = Num(q[9], -7, 7), Boat = Items.BoatById.ContainsKey(q[10]) ? q[10] : "rowboat",
                    Fishing = q[11] is "charge" or "cast" or "wait" or "bite" or "reel" ? q[11] : "idle", Power = Num(q[12], 0, 1), AimX = Num(q[13], -1, 1), AimY = Num(q[14], -1, 1),
                    BobX = Num(q[15], 0, FarX), BobY = Num(q[16], 0, FarY), Hand = q[17], Gate = (int)Num(q[18], 0, 50),
                }, netNow);
                break;
            }
            case "e":
                if (!Art.Icons.ContainsKey(q[1])) break;
                pup.Emote = q[1]; pup.EmoteT = 2.2f;
                if (OnScreen(At())) { Snd.Play("pop", 1 + Math.Max(0, Array.IndexOf(Emotes, q[1])) * 0.04f); if (q[1] == "heart") Hearts(pup.Pl.X, pup.Pl.Y - 18, 3); NpcsAnswer(q[1], At()); }
                break;
            case "b":      // swinging a fish, maybe at somebody
                pup.SwingT = 0.28f;
                if (OnScreen(At())) Snd.PlayVar("whoosh", 0.1f, 0.5f);
                if (int.Parse(q[1]) == MyId) GetBonked(At());
                else if (Friends.TryGetValue(int.Parse(q[1]), out var hit) && OnScreen(At())) { Burst(hit.Puppet.Body.X, hit.Puppet.Body.Y - 14, Color.White, 8, 60); Snd.PlayVar("bonk", 0.12f); }
                break;
            case "f":
                if (Rockets.Count < 24) Rockets.Add(new Rocket { X = Num(q[1], 0, FarX), Y = Num(q[2], 0, FarY), C = Pal.HSV(Num(q[3], 0, 1), 0.6f, 1) });
                if (OnScreen(At())) Snd.PlayVar("launch", 0.08f);
                break;
            case "c": FriendCaught(who, q[1], Num(q[2], 0, 100000), Mutation(q[3]), Num(q[4], 0, 1e6f)); break;
            case "k":
            {
                var b = W.Balls[int.Parse(q[1])];
                bool kick = Num(q[7], -500, 500) > 5;
                b.X = Num(q[2], 0, FarX); b.Y = Num(q[3], 0, FarY); b.Z = Num(q[4], 0, 400); b.Vx = Num(q[5], -400, 400); b.Vy = Num(q[6], -400, 400); b.Vz = Num(q[7], -400, 400);
                b.Juggle = (int)Num(q[8], 0, 9999); b.Mine = false; b.Idle = 0;
                if (!kick || !OnScreen(new(b.X, b.Y))) break;
                Snd.PlayVar("kick", 0.1f, 0.7f);
                if (b.Juggle >= 2) FloatAt(b.Juggle.ToString(), b.X, b.Y - b.Z - 12, Pal.White);
                break;
            }
            case "d": if (!DerbyOn) { Toast($"{who.Name}: Derby!", Pal.Gold, "clock"); StartDerby(true, false); } foreach (var f in Friends.Values) f.DerbyKg = 0; break;
            case "D": who.DerbyKg = Num(q[2], 0, 1e6f); if (!DerbyOn && Num(q[1], 0, 180) > 20) { StartDerby(true, false); DerbyT = Num(q[1], 0, 180); } break;
            case "B": HearBoss(who, q); break;
            case "H": HearHeave(who, q); break;
            case "V": HearBossWon(who, q); break;
            case "r": if (Courses.FirstOrDefault(c => c.Id == q[1]) is Course rc) LineUp(rc, false); break;
            case "R": if (Courses.FirstOrDefault(c => c.Id == q[1]) is Course fc) FriendFinished(who, fc, Num(q[2], 1, 999)); break;
            case "z": Toast($"{who.Name} had a rest", Pal.Paper, "moon"); RestUntil(Num(q[1], 0, 24), false); worldDeaf = netNow + 1.5; break;
            case "W": if (WeatherWeights.ContainsKey(q[1])) { SetWeather(q[1], 4); worldDeaf = netNow + 1.5; Snd.Play("charm"); } break;
            case "w":
            {
                if (!boss || netNow < worldDeaf) break;
                float clock = Num(q[1], 0, 24), diff = MathF.IEEERemainder(clock - P.Clock, 24);
                if (!synced) { P.Clock = clock % 24; synced = true; }
                else if (MathF.Abs(diff) > 0.02f) { P.Clock += diff; if (P.Clock >= 24) { P.Clock -= 24; P.Day++; } else if (P.Clock < 0) { P.Clock += 24; P.Day--; } }
                if (WeatherWeights.ContainsKey(q[2]) && q[2] != P.Weather) SetWeather(q[2], 4);
                break;
            }
            case "n":
                if (!boss) break;
                npcNews = netNow;
                foreach (var part in q.Skip(1))
                {
                    var v = part.Split(',');
                    int i = int.Parse(v[0]);
                    if (i >= 0 && i < W.Npcs.Count) W.Npcs[i].Follow(Num(v[1], 0, FarX), Num(v[2], 0, FarY), (Dir)Math.Clamp(int.Parse(v[3]), 0, 3));
                }
                break;
        }
    }

    /// <summary>Makes sure nothing strange gets in through somebody's introduction.</summary>
    static Hello Tidy(Hello h)
    {
        string Col(string c, string or) => c != null && c.Length == 6 && c.All(Uri.IsHexDigit) ? c : or;
        var d = new Look(); var l = h.Look ?? new Look();
        string name = new string((h.Name ?? "").Where(c => c < 127 && (char.IsLetterOrDigit(c) || c is ' ' or '-' or '\'')).Take(12).ToArray()).Trim();
        return new Hello
        {
            Name = name == "" ? "Friend" : name, Level = Math.Clamp(h.Level, 1, 999), Species = Math.Clamp(h.Species, 0, 999),
            BestFish = h.BestFish != null && FishData.ById.ContainsKey(h.BestFish) ? h.BestFish : null, BestKg = float.IsFinite(h.BestKg) ? Math.Clamp(h.BestKg, 0, 100000) : 0,
            Records = (h.Records ?? new()).Where(r => r.Key.Length < 30 && float.IsFinite(r.Value)).Take(20).ToDictionary(r => r.Key, r => r.Value),
            Look = new Look
            {
                Hat = Items.Hats.Any(x => x.Id == l.Hat) ? l.Hat : d.Hat, Hair = Items.HairStyles.Contains(l.Hair) ? l.Hair : d.Hair,
                HatColor = Col(l.HatColor, d.HatColor), HairColor = Col(l.HairColor, d.HairColor), Skin = Col(l.Skin, d.Skin), Shirt = Col(l.Shirt, d.Shirt), Pants = Col(l.Pants, d.Pants),
                Outfit = Items.Outfits.Any(x => x.Id == l.Outfit) ? l.Outfit : d.Outfit, Extra = Items.Extras.Contains(l.Extra) ? l.Extra : d.Extra,
            },
        };
    }

    bool OnScreen(Vector2 p) => p.X > CamX - 40 && p.Y > CamY - 40 && p.X < CamX + Game.VW + 40 && p.Y < CamY + Game.VH + 60;

    /// <summary>The closest player to a spot: you or a friend.</summary>
    public (Vector2 at, bool boat) Nearest(float x, float y)
    {
        var best = (new Vector2(Pl.X, Pl.Y), InBoat);
        if (!Online) return best;
        float d = Vector2.DistanceSquared(best.Item1, new(x, y));
        foreach (var f in Here)
        {
            var at = new Vector2(f.Puppet.Pl.X, f.Puppet.Pl.Y);
            float d2 = Vector2.DistanceSquared(at, new(x, y));
            if (d2 < d) { d = d2; best = (at, f.Puppet.InBoat); }
        }
        return best;
    }

    // ------------------------------------------------------------------ being together
    /// <summary>Fishing next to a friend is a little luckier.</summary>
    public bool Company => Online && Here.Any(f => Vector2.DistanceSquared(new(f.Puppet.Pl.X, f.Puppet.Pl.Y), new(Pl.X, Pl.Y)) < 130 * 130);
    public const float CompanyLuck = 0.10f;

    void GetBonked(Vector2 by)
    {
        var d = new Vector2(Pl.X, Pl.Y) - by;
        if (d.Length() > 80) return;
        Snd.PlayVar("bonk", 0.12f);
        Shake = Math.Max(Shake, 0.18f);
        Burst(Body.X, Body.Y - 14, Color.White, 8, 60);
        Feel("wow");
        if (InBoat || Fish.Busy || Busy || Pl.Swimming) return;
        d = d.Length() < 1 ? Player.Vec(Pl.Face) : Vector2.Normalize(d);
        for (int i = 0; i < 12; i++) if (!W.Collides(Pl.Feet(Pl.X + d.X, Pl.Y + d.Y))) { Pl.X += d.X; Pl.Y += d.Y; }
    }

    void FriendCaught(Friend who, string fid, float kg, string mut, float derby)
    {
        if (!FishData.ById.TryGetValue(fid, out var f)) return;
        who.DerbyKg = derby;
        var at = who.Puppet.Body;
        var col = Pal.Rarity(f.Rarity);
        bool special = mut != null || f.Rarity is not ("Common" or "Uncommon");
        if (OnScreen(at)) { FloatAt($"{f.Name}  {Util.Kg(kg)}", at.X, at.Y - 42, col); Burst(at.X, at.Y - 14, col, special ? 18 : 6, 60); Snd.Play(special ? "catch_rare" : "pop"); }
        if (special) Toast($"{who.Name}: {(mut != null ? mut + " " : "")}{f.Name}  {Util.Kg(kg)}", col, "fish");
    }

    // ---- racing side by side
    public float LineT;                // counts down to GO
    public Course LineCourse;
    readonly List<(string who, float time)> finished = new();

    /// <summary>Friends waiting in their boats near the start of a race.</summary>
    bool FriendsAtStart(Course c) => Online && Here.Any(f => f.Puppet.InBoat && f.Gate == 0 && Vector2.Distance(new(f.Puppet.Boat.X, f.Puppet.Boat.Y), c.Gates[0]) < 150);

    /// <summary>3, 2, 1... everyone in a boat near the start flags goes at the same moment.</summary>
    void LineUp(Course c, bool mine)
    {
        if (LineT > 0 || Race != null || !InBoat || Vector2.Distance(new(Boat.X, Boat.Y), c.Gates[0]) > 170) return;
        LineT = 3; LineCourse = c;
        Snd.Play("bell");
        if (mine) Tell("r|" + c.Id);
    }

    void UpdateLineUp(float dt)
    {
        if (LineT <= 0) return;
        int before = (int)MathF.Ceiling(LineT);
        LineT -= dt;
        if (!InBoat) { LineT = 0; LineCourse = null; return; }
        Boat.Vx *= MathF.Exp(-4 * dt); Boat.Vy *= MathF.Exp(-4 * dt);
        if (LineT > 0) { if ((int)MathF.Ceiling(LineT) != before) Snd.Play("click"); return; }
        LineT = 0; finished.Clear();
        StartRace(LineCourse);
        LineCourse = null;
        Boat.Wind = 1;
    }

    /// <summary>Your place in the race right now, and how many are in it.</summary>
    public (int place, int of) Placing()
    {
        if (Race == null || !Online) return (1, 1);
        var gate = Race.Course.Gates[Race.Next % Race.Course.Gates.Count];
        int place = 1, of = 1;
        foreach (var f in Here)
        {
            if (f.Gate == 0) continue;
            of++;
            float mine = Vector2.Distance(new(Boat.X, Boat.Y), gate), theirs = Vector2.Distance(new(f.Puppet.Boat.X, f.Puppet.Boat.Y), gate);
            if (f.Gate > Race.Next || (f.Gate == Race.Next && theirs < mine)) place++;
        }
        return (place + finished.Count, of + finished.Count);
    }

    static string Nth(int n) => n switch { 1 => "1st", 2 => "2nd", 3 => "3rd", _ => n + "th" };

    void TellFinish(Course c, float t)
    {
        if (!Online || Friends.Count == 0) return;
        Tell($"R|{c.Id}|{t:0.00}");
        if (finished.Count > 0 || Here.Any(f => f.Gate > 0)) { Banner = Nth(1 + finished.Count(f => f.time < t)) + "!"; BannerT = 3.2f; }
        finished.Clear();
    }

    void FriendFinished(Friend who, Course c, float t)
    {
        if (Race?.Course == c) finished.Add((who.Name, t));
        Toast($"{who.Name}: {t:0.0}s", Pal.Gold, "flag");
        if (OnScreen(who.Puppet.Body)) Burst(who.Puppet.Boat.X, who.Puppet.Boat.Y - 12, Pal.Gold, 16, 70);
    }

    // ---- derby: everyone fishes at once, the heaviest bag wins
    double derbyVerdict;
    void TellDerbyEnd() { if (Online && Friends.Count > 0) derbyVerdict = netNow + 1.5; }

    void UpdateDerbyVerdict()
    {
        if (derbyVerdict <= 0 || netNow < derbyVerdict) return;
        derbyVerdict = 0;
        var best = Here.OrderByDescending(f => f.DerbyKg).FirstOrDefault();
        if (best == null) return;
        Banner = DerbyKg <= 0 && best.DerbyKg <= 0 ? "NO FISH!" : DerbyKg >= best.DerbyKg ? "YOU WIN!" : best.Name.ToUpper() + " WINS!";
        BannerT = 3.2f;
    }
}

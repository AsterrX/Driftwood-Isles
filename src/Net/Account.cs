using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Driftwood;

/// <summary>
/// An account is a name and a password: no email, nothing personal. It keeps your three characters online, so you find
/// them on any computer. The server side is relay/src/accounts.js.
/// </summary>
public static class Account
{
    public static string Name { get; private set; }
    public static bool Admin { get; private set; }
    static string token;
    public static bool SignedIn => token != null;
    /// <summary>The server doesn't know this computer any more: you have to sign in again. Playing goes on meanwhile.</summary>
    public static bool Expired;
    public static bool Busy => waiting > 0;

    sealed record Kept(string Name, string Token, bool Admin);
    static string File_ => Path.Combine(Paths.Data, "account.dat");

    public static void Load()
    {
        Name = token = null; Admin = false;
        try { if (File.Exists(File_)) { var k = JsonSerializer.Deserialize<Kept>(Vault.Open(File.ReadAllBytes(File_))); (Name, token, Admin) = (k.Name, k.Token, k.Admin); } } catch { }
    }

    static void Remember(string name, string tok, bool admin)
    {
        (Name, token, Admin, Expired) = (name, tok, admin, false);
        try { Vault.Write(File_, JsonSerializer.Serialize(new Kept(name, tok, admin))); } catch { }
    }

    // ------------------------------------------------------------------ talking to the server
    public readonly record struct Reply(int Status, JsonElement Body)
    {
        public bool Ok => Status == 200;
        public string Error => Body.ValueKind == JsonValueKind.Object && Body.TryGetProperty("error", out var e) ? e.GetString() : null;
    }

    static string Server => RelayLink.Address.Replace("wss://", "https://").Replace("ws://", "http://").TrimEnd('/');
    static readonly HttpClient http = new() { Timeout = TimeSpan.FromSeconds(12) };
    static readonly List<(Task<Reply> job, Action<Reply> then, bool quiet)> jobs = new();
    static int waiting;

    /// <summary>Asks in the background. The answer is handled by Update, on the game's own thread. Status 0 = no connection.</summary>
    public static Task Ask(HttpMethod how, string path, object body, Action<Reply> then, bool quiet = false)
    {
        string auth = token == null ? null : $"Bearer {Name}:{token}";
        string text = body == null ? null : JsonSerializer.Serialize(body);
        var job = Task.Run(async () =>
        {
            try
            {
                using var q = new HttpRequestMessage(how, Server + "/api" + path);
                if (auth != null) q.Headers.TryAddWithoutValidation("Authorization", auth);
                if (text != null) q.Content = new StringContent(text, Encoding.UTF8, "application/json");
                using var r = await http.SendAsync(q);
                using var d = JsonDocument.Parse(await r.Content.ReadAsStringAsync());
                return new Reply((int)r.StatusCode, d.RootElement.Clone());
            }
            catch { return new Reply(0, default); }
        });
        jobs.Add((job, then, quiet));
        if (!quiet) waiting++;
        return job;
    }

    public static void Update()
    {
        for (int i = 0; i < jobs.Count; i++)
        {
            var (job, then, quiet) = jobs[i];
            if (!job.IsCompleted) continue;
            jobs.RemoveAt(i--);
            if (!quiet) waiting--;
            then(job.Result);
        }
    }

    /// <summary>Waits for what is still on its way, for when the game closes.</summary>
    public static void Finish(int ms)
    {
        try { Task.WaitAll(jobs.Select(j => (Task)j.job).ToArray(), ms); } catch { }
        Update();
    }

    // ------------------------------------------------------------------ in and out
    public static bool GoodName(string n) => n.Length is >= 3 and <= 16 && n.All(c => char.IsAsciiLetterOrDigit(c) || c is '.' or '_' or '-');
    public const int MinPassword = 6;

    /// <summary>The password never leaves this computer: what's sent is this slow, one-way mix of it.</summary>
    static string Stretch(string name, string password) =>
        Convert.ToHexStringLower(Rfc2898DeriveBytes.Pbkdf2(password, Encoding.UTF8.GetBytes("driftwood-isles:" + name.ToLowerInvariant()), 210000, HashAlgorithmName.SHA256, 32));

    static string Say(Reply r, bool joining) => r.Error switch
    {
        "taken" => "That name is taken. Try another!",
        "wrong" => "The name or the password isn't right.",
        "locked" => "Too many tries. Wait 15 minutes.",
        "slow" => "Too many tries from here. Wait a bit.",
        "name" => "Names are 3-16 letters, numbers, . - or _",
        _ => r.Status == 0 ? "Can't reach the harbour. Are you online?" : "Something went wrong. Try again later.",
    };

    /// <summary>Joins or signs in. done gets null when it worked, or what to tell the player.</summary>
    public static void SignIn(string name, string password, bool join, Action<string> done)
    {
        waiting++;
        var mix = Task.Run(() => { Stretching = Stretch(name, password); return new Reply(200, default); });
        jobs.Add((mix, _ => Ask(HttpMethod.Post, join ? "/join" : "/enter", new { name, key = Stretching }, r =>
        {
            Stretching = null;
            if (!r.Ok) { done(Say(r, join)); return; }
            Remember(r.Body.GetProperty("name").GetString(), r.Body.GetProperty("token").GetString(), r.Body.GetProperty("admin").GetBoolean());
            Cloud.Forget();
            Cloud.Pull(() => done(null));
        }), false));
    }
    static string Stretching;

    public static void ChangePassword(string old, string next, Action<string> done)
    {
        waiting++;
        string a = null, b = null, name = Name;
        var mix = Task.Run(() => { a = Stretch(name, old); b = Stretch(name, next); return new Reply(200, default); });
        jobs.Add((mix, _ => Ask(HttpMethod.Post, "/password", new { key = a, next = b }, r =>
        {
            if (r.Ok) Remember(Name, r.Body.GetProperty("token").GetString(), Admin);
            done(r.Ok ? null : r.Error == "wrong" ? "That isn't your old password." : r.Error == "token" ? "Sign in again first." : Say(r, false));
        }), false));
    }

    /// <summary>Signs out. This account's characters stay sealed in their own folder, and online.</summary>
    public static void SignOut()
    {
        if (!SignedIn) return;
        Ask(HttpMethod.Post, "/leave", new { }, _ => { }, true);
        Name = token = null; Admin = false; Expired = false;
        try { File.Delete(File_); } catch { }
        Cloud.Forget();
    }
}

/// <summary>
/// Keeps the characters on this computer and the ones online the same. Nothing is ever lost: when both sides changed,
/// the one that played longer stays and the other is kept in a "backup" folder.
/// </summary>
public static class Cloud
{
    sealed class Mark { public int Rev { get; set; } public long Played { get; set; } public bool Gone { get; set; } }
    static Mark[] marks;
    static readonly bool[] sending = new bool[3];
    static double nextPush;
    public static bool Offline { get; private set; }
    public static bool Synced { get; private set; }
    /// <summary>True while an account's characters are being fetched, before you can choose one.</summary>
    public static bool Fetching { get; private set; }
    public static string News;       // something worth telling the player once
    static int playing = -1;         // a character in play must not be swapped under the player's feet

    static string MarksFile => Path.Combine(Paths.Saves, "cloud.dat");
    public static void Forget() { marks = null; Synced = false; }

    static Mark[] Marks()
    {
        if (marks != null) return marks;
        try { if (File.Exists(MarksFile)) marks = JsonSerializer.Deserialize<Mark[]>(Vault.Open(File.ReadAllBytes(MarksFile))); } catch { }
        return marks is { Length: 3 } ? marks : marks = new Mark[] { new(), new(), new() };
    }
    static void Keep() { try { Vault.Write(MarksFile, JsonSerializer.Serialize(marks)); } catch { } }

    public static void Playing(int slot) { playing = slot; nextPush = Raylib_cs.Raylib.GetTime() + 150; }

    /// <summary>Fetches what's online and sends what isn't yet.</summary>
    public static void Pull(Action then = null)
    {
        if (!Account.SignedIn) { then?.Invoke(); return; }
        Fetching = true;
        string who = Account.Name;
        Account.Ask(HttpMethod.Get, "/saves", null, r =>
        {
            Fetching = false;
            if (Account.Name != who) return;
            Offline = r.Status == 0;
            if (r.Error == "token") Account.Expired = true;
            if (r.Ok)
            {
                Synced = true; Account.Expired = false;
                foreach (var s in r.Body.GetProperty("slots").EnumerateArray())
                    try { Match(s.GetProperty("slot").GetInt32(), s.GetProperty("rev").GetInt32(), s.GetProperty("data").GetString()); } catch { News = "One of your anglers couldn't be fetched."; }
                Harbour.Reset();
            }
            then?.Invoke();
        });
    }

    static bool Changed(int slot, Profile mine) => mine != null ? mine.LastPlayed.Ticks != Marks()[slot].Played : Marks()[slot].Gone;

    /// <summary>One character: what's here against what's online.</summary>
    static void Match(int slot, int rev, string data)
    {
        var m = Marks()[slot];
        var mine = Profile.Load(slot);
        bool changed = Changed(slot, mine);
        if (slot == playing) return;                                // sorted out when they're back at the title
        if (rev == m.Rev && (changed || mine != null || data == null)) { if (changed) Push(slot); return; }
        var theirs = data == null ? null : Profile.FromText(Vault.Unpack(Convert.FromBase64String(data)));
        if (changed && mine != null && (theirs == null || mine.PlayTime >= theirs.PlayTime))
        {
            // ours is further along: keep theirs somewhere safe and send ours
            if (theirs != null && theirs.LastPlayed != mine.LastPlayed) Backup(slot, theirs);
            m.Rev = rev; Keep(); Push(slot);
            return;
        }
        if (changed && mine != null) { Backup(slot, mine); News = $"{mine.Name} was further along on another computer. The older one is in the backup folder."; }
        if (theirs == null) Profile.Delete(slot);
        else Vault.Write(Profile.PathFor(slot), theirs.ToText());
        (m.Rev, m.Played, m.Gone) = (rev, theirs?.LastPlayed.Ticks ?? 0, false);
        Keep();
    }

    static void Backup(int slot, Profile p) => Vault.Write(Path.Combine(Paths.Saves, "backup", $"slot{slot}_{p.LastPlayed:yyyyMMdd_HHmmss}.dat"), p.ToText());

    static Task Push(int slot)
    {
        if (!Account.SignedIn || sending[slot]) return Task.CompletedTask;
        var m = Marks()[slot];
        var mine = Profile.Load(slot);
        if (!Changed(slot, mine)) return Task.CompletedTask;
        sending[slot] = true;
        string who = Account.Name;
        return Account.Ask(HttpMethod.Put, "/saves/" + slot, new { rev = m.Rev, data = mine == null ? null : Convert.ToBase64String(Vault.Pack(mine.ToText())) }, r =>
        {
            sending[slot] = false;
            if (Account.Name != who) return;
            Offline = r.Status == 0;
            if (r.Error == "token") Account.Expired = true;
            if (r.Ok) { (m.Rev, m.Played, m.Gone) = (r.Body.GetProperty("rev").GetInt32(), mine?.LastPlayed.Ticks ?? 0, false); Keep(); Synced = true; }
            else if (r.Error == "newer" && slot != playing) try { Match(slot, r.Body.GetProperty("rev").GetInt32(), r.Body.GetProperty("data").GetString()); } catch { }
        }, true);
    }

    /// <summary>A character was deleted on purpose: the copy online has to go too.</summary>
    public static void Forgot(int slot)
    {
        if (!Account.SignedIn) return;
        Marks()[slot].Gone = true; Keep();
        Push(slot);
    }

    /// <summary>After every save. While playing it goes online every few minutes; now = right away.</summary>
    public static void Saved(int slot, bool now)
    {
        if (!Account.SignedIn || slot < 0 || !now && Raylib_cs.Raylib.GetTime() < nextPush) return;
        nextPush = Raylib_cs.Raylib.GetTime() + 150;
        Push(slot);
    }

    // ------------------------------------------------------------------ characters from before the account
    public static List<int> Guests() => Enumerable.Range(0, 3).Where(i => File.Exists(Profile.PathFor(i, Paths.GuestSaves)) && Profile.Load(i, Paths.GuestSaves) != null).ToList();

    /// <summary>Copies this computer's own characters into the account's empty places. Returns how many fitted.</summary>
    public static int BringGuests()
    {
        int n = 0;
        Directory.CreateDirectory(Paths.Saves);
        foreach (int g in Guests())
        {
            int free = Enumerable.Range(0, 3).FirstOrDefault(i => !File.Exists(Profile.PathFor(i)), -1);
            if (free < 0) break;
            File.Copy(Profile.PathFor(g, Paths.GuestSaves), Profile.PathFor(free));
            Push(free); n++;
        }
        Harbour.Reset();
        return n;
    }
}

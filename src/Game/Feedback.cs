using System.Net.Http;
using System.Text.Json;
using Raylib_cs;

namespace Driftwood;

/// <summary>
/// Notes from players to the harbour master. Each one is sorted into a kind as it's typed (the player can change it),
/// sent to the relay (relay/src/feedback.js), and kept on this computer until the relay has it, so nothing is lost offline.
/// </summary>
public static class Feedback
{
    public static readonly string[] Kinds = { "bug", "balance", "idea", "looks", "other" };
    public static readonly string[] Names = { "Bug", "Balance", "Idea", "Looks & sound", "Other" };
    public const int Max = 600, Min = 4;

    // what each kind sounds like (the relay has the same list, in relay/src/sort.js)
    static readonly Dictionary<string, string[]> Words = new()
    {
        ["bug"] = new[] { "bug", "crash", "stuck", "broken", "glitch", "error", "freez", "frozen", "doesn't work", "does not work", "not working", "can't", "cannot", "won't", "fall through", "missing", "lag", "disappear", "wrong" },
        ["balance"] = new[] { "chance", "luck", "odds", "too easy", "too hard", "too quick", "too fast", "too slow", "too rare", "too common", "rare", "overpowered", " op ", "expensive", "cheap", "price", "grind", "drop rate", "coins" },
        ["idea"] = new[] { "add ", "would be cool", "would be nice", "suggest", "idea", "please make", "feature", "could you", "wish", "maybe", "new " },
        ["looks"] = new[] { "look", "ugly", "pretty", "sprite", "animation", "animat", "sound", "music", "art", "colour", "color", "font", "menu", "weird" },
    };

    /// <summary>The kind a note sounds most like; "other" when nothing fits. Earlier kinds win a tie.</summary>
    public static string Sort(string text)
    {
        string t = " " + text.ToLowerInvariant() + " ";
        string best = "other"; int most = 0;
        foreach (var (kind, words) in Words)
        {
            int n = words.Count(w => t.Contains(w));
            if (n > most) (most, best) = (n, kind);
        }
        return best;
    }

    public sealed record Note(string text, string kind, string who, string version, string os, string place, int level);

    static string File_ => Path.Combine(Paths.Data, "feedback-outbox.json");
    static List<Note> outbox;
    static bool sending;
    public static int Waiting => Load().Count;

    static List<Note> Load()
    {
        if (outbox != null) return outbox;
        try { outbox = File.Exists(File_) ? JsonSerializer.Deserialize<List<Note>>(File.ReadAllText(File_)) ?? new() : new(); }
        catch { outbox = new(); }
        return outbox;
    }

    static void Keep() { try { File.WriteAllText(File_, JsonSerializer.Serialize(outbox)); } catch { } }

    /// <summary>Puts a note in the outbox and starts sending. done(true) when the relay has it, done(false) when it'll try later.</summary>
    public static void Send(Session s, string text, string kind, Action<bool> done = null)
    {
        string os = OperatingSystem.IsMacOS() ? "mac" : OperatingSystem.IsWindows() ? "windows" : "linux";
        Load().Add(new Note(text.Trim(), kind, Account.Name ?? s?.P.Name ?? "", PatchNotes.Current, os, s?.P.LastIsland ?? "", s?.P.Level ?? 0));
        Keep();
        Flush(done);
    }

    /// <summary>Sends whatever is waiting, oldest first. Called when a note is written and when the pause menu opens.</summary>
    public static void Flush(Action<bool> done = null)
    {
        if (sending || Load().Count == 0) { done?.Invoke(false); return; }
        sending = true;
        var note = outbox[0];
        Account.Ask(HttpMethod.Post, "/feedback", note, r =>
        {
            sending = false;
            // 400 means the relay will never take it: drop it rather than retry forever
            if (r.Ok || r.Status == 400) { outbox.Remove(note); Keep(); }
            if (r.Ok && outbox.Count > 0) { Flush(done); return; }
            done?.Invoke(r.Ok);
        }, quiet: true);
    }
}

/// <summary>The pause menu's "Send feedback": one box to type in, and the kind it'll go under.</summary>
public class FeedbackMenu : Menu
{
    string text = "", kind = "other", sent;
    bool picked, busy;
    float pop;

    public FeedbackMenu(Session s) : base(s) { Feedback.Flush(); }
    public string Kind => kind;
    public string Sent => sent;

    protected override void Draw(float dt)
    {
        var r = Ui.Panel(Ui.Center(300, 196));
        Ui.Title(r, "TELL US");
        if (Ui.CloseButton(r) || Esc()) { S.Menu = new PauseMenu(S); Snd.Play("close"); return; }
        pop = Math.Max(0, pop - dt * 4);

        if (sent != null)
        {
            Text.Draw(sent, r.CX(), r.Y + 80, Pal.Ink, 2, Align.Center);
            Text.Draw("Thank you!", r.CX(), r.Y + 104, Pal.InkLight, 1, Align.Center);
            if (Ui.Button(new Rectangle(r.CX() - 45, r.Bottom() - 30, 90, 16), "Back", true, false, Pal.Accent) || Input.Pressed(KeyboardKey.Enter)) S.Menu = new PauseMenu(S);
            return;
        }

        // the box
        var box = new Rectangle(r.X + 14, r.Y + 32, r.Width - 28, 92);
        Ui.Soft(box.Inflate(1), Pal.Hull);
        Ui.Soft(box, Pal.PaperLight);
        foreach (char c in Input.Typed) if (text.Length < Feedback.Max) text += c;
        if (Input.Repeat(KeyboardKey.Backspace) && text.Length > 0) text = text[..^1];
        if (Input.Pressed(KeyboardKey.Enter) && (Input.Down(KeyboardKey.LeftShift, KeyboardKey.RightShift)) && text.Length < Feedback.Max) text += "\n";
        var lines = Text.Wrap(text, (int)box.Width - 12);
        int first = Math.Max(0, lines.Count - 8);
        for (int i = first; i < lines.Count; i++) Text.Draw(lines[i], box.X + 6, box.Y + 5 + (i - first) * 11, Pal.Ink);
        if (text.Length == 0) Text.Draw("A bug, an idea, anything...", box.X + 6, box.Y + 5, Pal.InkLight);
        else if (T % 1 < 0.55f) Raylib.DrawRectangle((int)box.X + 6 + Text.Width(lines[^1]), (int)box.Y + 4 + (lines.Count - 1 - first) * 11, 1, 9, Pal.Ink);
        Text.Draw($"{text.Length}/{Feedback.Max}", box.Right() - 3, box.Bottom() + 3, text.Length > Feedback.Max - 40 ? Pal.Warn : Pal.InkLight, 1, Align.Right);

        // the kind follows what's typed, until the player picks one
        if (!picked) { string k = Feedback.Sort(text); if (k != kind) { kind = k; pop = 1; } }
        float cx = r.X + 14, cy = box.Bottom() + 16;
        for (int i = 0; i < Feedback.Kinds.Length; i++)
        {
            int w = Text.Width(Feedback.Names[i]) + 12;
            bool on = Feedback.Kinds[i] == kind;
            var chip = new Rectangle(cx, cy - (on ? pop * 2 : 0), w, 14);
            if (Ui.Button(chip, Feedback.Names[i], true, on)) { kind = Feedback.Kinds[i]; picked = true; }
            cx += w + 4;
        }

        bool ready = text.Trim().Length >= Feedback.Min && !busy;
        if (Ui.Button(new Rectangle(r.CX() - 45, r.Bottom() - 28, 90, 16), busy ? "Sending..." : "Send", ready, false, Pal.Accent) || ready && Input.Pressed(KeyboardKey.Enter) && !Input.Down(KeyboardKey.LeftShift, KeyboardKey.RightShift))
        {
            busy = true;
            Feedback.Send(S, text, kind, ok => { busy = false; sent = ok ? "Sent!" : "Saved"; Snd.Play(ok ? "coin" : "click"); if (!ok) S.Toast("No connection: it'll send next time you're online.", Pal.InkLight, "book"); });
        }
    }
}

/// <summary>The harbour master's inbox: what players wrote, by kind. Only the admin account can read it.</summary>
public static class Inbox
{
    sealed record Item(int Id, long At, string Kind, string Text, string Who, string Version, string Os, string Place, int Level, bool Done);

    static List<Item> items;
    public static int Count => items?.Count ?? -1;
    public static string Status => status;
    static Dictionary<string, int> counts = new();
    static string status;
    static int kind = -1;
    static bool loading, showDone;

    public static void Refresh()
    {
        if (loading) return;
        loading = true; status = "Fetching...";
        Account.Ask(HttpMethod.Get, "/feedback", null, r =>
        {
            loading = false;
            if (!r.Ok) { status = r.Status == 0 ? "Can't reach the relay." : r.Status == 403 ? "Only the admin can read these." : "Couldn't read the inbox (" + r.Status + ")."; return; }
            status = null;
            items = r.Body.GetProperty("notes").EnumerateArray().Select(n => new Item(
                n.GetProperty("id").GetInt32(), n.GetProperty("at").GetInt64(), n.GetProperty("kind").GetString(), n.GetProperty("text").GetString(),
                Str(n, "who"), Str(n, "version"), Str(n, "os"), Str(n, "place"), n.TryGetProperty("level", out var l) && l.ValueKind == JsonValueKind.Number ? l.GetInt32() : 0,
                n.GetProperty("done").GetInt32() == 1)).ToList();
            counts = r.Body.GetProperty("counts").EnumerateObject().ToDictionary(p => p.Name, p => p.Value.GetInt32());
        }, quiet: true);
    }

    static string Str(JsonElement e, string k) => e.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : "";

    public static void Draw(Rectangle area)
    {
        if (items == null && !loading && status == null) Refresh();
        // kinds along the top, with how many are open
        float x = area.X;
        for (int i = -1; i < Feedback.Kinds.Length; i++)
        {
            string label = i < 0 ? "All" : $"{Feedback.Names[i]} {counts.GetValueOrDefault(Feedback.Kinds[i])}";
            int w = Text.Width(label) + 10;
            if (Ui.Button(new Rectangle(x, area.Y, w, 13), label, true, kind == i)) kind = i;
            x += w + 3;
        }
        if (Ui.Button(new Rectangle(area.Right() - 44, area.Y, 44, 13), "Refresh", !loading)) Refresh();
        if (Ui.Button(new Rectangle(area.Right() - 104, area.Y, 56, 13), showDone ? "Hide done" : "Show done", true, showDone)) showDone = !showDone;

        var list = new Rectangle(area.X, area.Y + 18, area.Width - 6, area.Height - 22);
        if (status != null || items == null) { Text.Draw(status ?? "", list.CX(), list.Y + 50, Pal.InkLight, 1, Align.Center); return; }
        var shown = items.Where(n => (showDone || !n.Done) && (kind < 0 || n.Kind == Feedback.Kinds[kind])).ToList();
        if (shown.Count == 0) { Text.Draw("Nothing here. Calm seas!", list.CX(), list.Y + 50, Pal.InkLight, 1, Align.Center); return; }

        var wrapped = shown.Select(n => Text.Wrap(n.Text, (int)list.Width - 60)).ToList();
        float h = wrapped.Sum(w => 14 + w.Count * 10 + 4);
        float off = Ui.BeginScroll("inbox", list, h), y = list.Y - off;
        Item tick = null;
        for (int i = 0; i < shown.Count; i++)
        {
            var n = shown[i]; int hh = 14 + wrapped[i].Count * 10;
            if (y + hh > list.Y && y < list.Bottom())
            {
                Ui.Soft(new Rectangle(list.X, y, list.Width, hh), n.Done ? Pal.PaperDark : Pal.PaperLight);
                int k = Array.IndexOf(Feedback.Kinds, n.Kind);
                string when = DateTimeOffset.FromUnixTimeMilliseconds(n.At).LocalDateTime.ToString("d MMM HH:mm");
                Text.Draw($"{(k >= 0 ? Feedback.Names[k] : n.Kind)}  -  {(n.Who == "" ? "anon" : n.Who)}  -  v{n.Version} {n.Os}  -  {n.Place} lv{n.Level}  -  {when}", list.X + 4, y + 3, Pal.InkLight);
                for (int j = 0; j < wrapped[i].Count; j++) Text.Draw(wrapped[i][j], list.X + 4, y + 14 + j * 10, Pal.Ink);
                if (Ui.Button(new Rectangle(list.Right() - 50, y + 2, 46, 11), n.Done ? "Reopen" : "Done", Input.Hover(list))) tick = n;
            }
            y += hh + 4;
        }
        Ui.EndScroll("inbox", list, h);
        if (tick != null)
        {
            items[items.IndexOf(tick)] = tick with { Done = !tick.Done };
            if (counts.ContainsKey(tick.Kind)) counts[tick.Kind] += tick.Done ? 1 : -1;
            Account.Ask(HttpMethod.Post, "/feedback/done", new { id = tick.Id, done = !tick.Done }, r => { if (!r.Ok) status = "Couldn't tick it off (" + r.Status + ")."; }, quiet: true);
        }
    }
}

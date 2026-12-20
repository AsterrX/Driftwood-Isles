using System.Numerics;
using Raylib_cs;

namespace Driftwood;

public abstract class Menu
{
    protected readonly Session S;
    protected float T;
    public virtual bool PausesTime => true;
    public virtual bool DimWorld => true;

    protected Menu(Session s) { S = s; }

    public void Frame(float dt)
    {
        T += dt;
        Draw(dt);
    }

    protected abstract void Draw(float dt);

    public void Close()
    {
        if (S != null && S.Menu == this) S.Menu = null;
        Snd.Play("close");
    }

    protected static Rectangle Big => Ui.Center(452, 250);

    protected bool Esc() => Input.Pressed(KeyboardKey.Escape);
}

// =====================================================================================
public class DialogueMenu : Menu
{
    readonly string npc, title;
    readonly string[] lines;
    readonly Action then;
    int i;
    float chars, blipT;
    public override bool DimWorld => false;

    public DialogueMenu(Session s, string npcKey, string[] lines, string title = null, Action then = null) : base(s)
    {
        npc = npcKey; this.lines = lines.Where(l => !string.IsNullOrEmpty(l)).ToArray(); this.title = title; this.then = then;
        if (this.lines.Length == 0) this.lines = new[] { "..." };
    }

    public static float Pitch(string npc) => npc switch
    {
        "tobias" => 0.7f, "pip" => 1.3f, "marla" => 1.1f, "fen" => 0.85f, "nalu" => 1.2f, "yuki" => 1.35f,
        "cinder" => 0.75f, "orla" => 1.0f, "hana" => 1.25f, "taro" => 1.45f, "willa" => 0.9f, "bones" => 0.55f, "thalia" => 1.12f, "atlas" => 0.65f, "moon" => 0.6f, "gnomeking" => 1.7f, _ => 1f,
    };

    protected override void Draw(float dt)
    {
        string line = lines[i];
        int before = (int)chars;
        chars += dt * 60;
        blipT -= dt;
        if ((int)chars > before && (int)chars <= line.Length && blipT <= 0 && npc != null && line[Math.Min(line.Length - 1, (int)chars - 1)] != ' ')
        {
            Snd.Play("blip", Pitch(npc) + Util.Rand(-0.05f, 0.05f));
            blipT = 0.06f;
        }
        DialogueBox.Draw(npc, title ?? (npc != null ? Npcs.Name(npc) : ""), line, chars, T);
        if (Input.Ok || (Input.Click && !Input.ClickConsumed))
        {
            Input.ClickConsumed = true;
            if (chars < line.Length) chars = line.Length;
            else
            {
                i++; chars = 0;
                Snd.Play("click");
                if (i >= lines.Length) { Close(); then?.Invoke(); }
            }
        }
        else if (Esc()) { Close(); then?.Invoke(); }
    }
}

public static class DialogueBox
{
    public static Rectangle Box => new((Game.VW - Math.Min(560, Game.VW - 16)) / 2, Game.VH - 72, Math.Min(560, Game.VW - 16), 64);

    public static void Draw(string npc, string title, string line, float chars, float t, bool arrow = true)
    {
        var r = Ui.Panel(Box);
        float x = r.X + 9;
        if (npc != null)
        {
            var pr = new Rectangle(r.X + 6, r.Y + 7, 50, 50);
            Ui.RRect(pr, Pal.PaperDark);
            var look = People.NpcLooks.TryGetValue(npc, out var lk) ? lk : new Look();
            Raylib.DrawTexturePro(People.Sheet(look), new Rectangle(0, People.HeadY(look), 24, 24), new Rectangle(pr.X + 1, pr.Y + 1, 48, 48), Vector2.Zero, 0, Color.White);
            x = r.X + 64;
        }
        if (!string.IsNullOrEmpty(title))
        {
            var tr = new Rectangle(r.X + 6, r.Y - 12, Text.Width(title) + 12, 13);
            Ui.RRect(tr.Inflate(1), Pal.Outline);
            Ui.RRect(tr, Pal.Hull);
            Text.Draw(title, tr.X + 6, tr.Y + 3, Pal.PaperLight);
        }
        string shown = line.Substring(0, Math.Min(line.Length, (int)chars));
        var wrapped = Text.Wrap(line, (int)(r.Right() - x - 12));
        // draw progressively using the full wrap so words don't jump
        int left = shown.Length;
        for (int k = 0; k < wrapped.Count && k < 5; k++)
        {
            string ln = wrapped[k];
            string part = left >= ln.Length ? ln : ln.Substring(0, Math.Max(0, left));
            Text.Draw(part, x, r.Y + 8 + k * 11, Pal.Ink);
            left -= ln.Length + 1;
            if (left <= 0) break;
        }
        if (arrow && chars >= line.Length && ((int)(t * 3)) % 2 == 0)
            Raylib.DrawTriangle(new Vector2(r.Right() - 14, r.Bottom() - 11), new Vector2(r.Right() - 11, r.Bottom() - 7), new Vector2(r.Right() - 8, r.Bottom() - 11), Pal.Ink);
    }
}

// =====================================================================================
public class ChoiceMenu : Menu
{
    readonly string q;
    readonly (string label, Action act)[] opts;

    public ChoiceMenu(Session s, string question, (string, Action)[] options) : base(s) { q = question; opts = options; }

    protected override void Draw(float dt)
    {
        int w = 200, h = 30 + opts.Length * 17;
        var r = Ui.Panel(new Rectangle((Game.VW - w) / 2, (Game.VH - h) / 2, w, h));
        Text.Draw(q, r.CX(), r.Y + 8, Pal.Ink, 1, Align.Center);
        for (int i = 0; i < opts.Length; i++)
        {
            if (Ui.Button(new Rectangle(r.X + 14, r.Y + 24 + i * 17, w - 28, 13), opts[i].label))
            {
                Close();
                opts[i].act?.Invoke();
                return;
            }
            if (Input.Pressed(KeyboardKey.One + i)) { Close(); opts[i].act?.Invoke(); return; }
        }
        if (Esc()) Close();
    }
}

// =====================================================================================
public class NpcMenu : Menu
{
    sealed class Choice { public string Icon, Caption, Tip; public Action Act; public Color? Col; public Action<float, float> Draw; public string Mark; }

    readonly Npc npc;
    readonly Queue<string> queue = new();
    string line;            // what they're saying
    float chars, blipT;
    List<Choice> choices;
    QuestDef offer, done;   // the quest card on show: one being offered, or one just finished
    public override bool DimWorld => false;

    static readonly Dictionary<string, string[]> Greet = new()
    {
        ["tobias"] = new[] { "Ahoy, {0}! Good day for fishing.", "Back again, {0}? The sea's calling." },
        ["pip"] = new[] { "Welcome to Pip's Tackle! Need anything, {0}?", "Hiya {0}! Fresh bait, shiny rods!" },
        ["marla"] = new[] { "Got something fresh for me, {0}?", "Hello, love! What've you caught?" },
        ["fen"] = new[] { "Oh, it's you, {0}. Mind the mud.", "The marsh is quiet today..." },
        ["nalu"] = new[] { "Aloha, {0}! The reef is beautiful today.", "Hey {0}! Want to see what I've got?" },
        ["yuki"] = new[] { "Brr! Hello, {0}. Come warm up.", "Oh, {0}! Watch your step on the ice." },
        ["cinder"] = new[] { "Hot day, {0}. Every day's a hot day here.", "What brings you to the volcano, {0}?" },
        ["orla"] = new[] { "Welcome to Starfall Atoll, {0}.", "The stars are bright tonight, {0}." },
        ["hana"] = new[] { "Welcome to the teahouse, {0}. Shoes off, please.", "The water's just boiled, {0}!" },
        ["taro"] = new[] { "{0}! You're just in time for... something!", "Got any matches, {0}?" },
        ["willa"] = new[] { "Mind the cauldron, {0}.", "Ah, {0}. The cards said you'd come. Well, the crow did." },
        ["bones"] = new[] { "Arr, {0}. Forgive me for not getting up. No knees.", "Ahoy, {0}! Still breathing, I see. Show-off." },
        ["thalia"] = new[] { "Walk softly, {0}. The city is still waking.", "The tide told me you were near, {0}." },
        ["atlas"] = new[] { "*glub* Sorry. Hello, {0}!", "Dry land, {0}. Can't get used to it." },
        ["olive"] = new[] { "Morning, {0}! The tea's picked fresh today.", "{0}! Mind the seedlings, would you?" },
        ["rusty"] = new[] { "One angler's boot is my treasure, {0}.", "Got any old cans, {0}? The rustier the better." },
        ["vera"] = new[] { "Welcome to the Shell Casino, {0}!", "{0}, darling! Feeling lucky tonight?" },
        ["dot"] = new[] { "Step right up, {0}! Five games a day!", "{0}! The crabs are feeling cheeky today." },
        ["momo"] = new[] { "The lanterns have a new song, {0}.", "Welcome, {0}. Quick hands, quiet mind." },
        ["coco"] = new[] { "Thirsty, {0}? Everything's squeezed this morning.", "{0}! Sit, sip, then fish." },
        ["greta"] = new[] { "Is it big, {0}? I only smoke the big ones.", "Come in out of the cold, {0}. Smells good, doesn't it?" },
        ["edda"] = new[] { "You climbed all this way, {0}? Good legs!", "Quiet up here, {0}. Just us and the wind." },
        ["robin"] = new[] { "A visitor! Hello, {0}. Is it still Tuesday?", "{0}! You found me. Nobody finds me." },
        ["moon"] = new[] { "Shhh... come closer. Rare wares, only by moonlight." },
        ["gnomeking"] = new[] { "Halt! Who dares approach the Gnome King?" },
    };

    public NpcMenu(Session s, Npc n) : base(s)
    {
        npc = n;
        S.QuestEvent("talk", n.Key);
        var g = Greet.TryGetValue(n.Key, out var arr) ? arr : new[] { "Hello!" };
        line = string.Format(Util.Pick(g), S.P.Name);
        foreach (var id in S.P.Quests.Keys.ToList())
        {
            var q = Quests.ById[id];
            if (q.Objectives.Any(o => o.Type == "talk") && S.QuestComplete(q)) { S.CompleteQuest(id); done = q; }
        }
        if (n.Key == "gnomeking") GnomeKing();
        BuildChoices();
    }

    public void SkipLines() { queue.Clear(); chars = 999; offer = done = null; BuildChoices(); }

    void Say(string l) { line = l; chars = 0; }

    void GnomeKing()
    {
        int count = S.P.Flags.Count(f => f.StartsWith("g_"));
        if (S.P.Flag("gnome_reward")) line = "My gnomes are home. You have my eternal gratitude. Mostly.";
        else if (count < 6) line = $"My six gnomes ran off to the six big islands! You've found {count}.";
        else
        {
            line = "ALL my gnomes are back! As promised: a rod and a hat fit for a gnome!";
            S.P.SetFlag("gnome_reward");
            S.GiveReward("rod:gnome");
            S.GiveReward("hat:gnome");
            Snd.Play("chest");
            S.Toast("Gnome Rod + Gnome Hat!", Pal.Gold, "gnome");
        }
    }

    void BuildChoices()
    {
        choices = new();
        var k = npc.Key;
        Action<float, float> Pic(QuestDef q) => (x, y) => Pics.Objective(q.Objectives[0], x, y);
        foreach (var q in Quests.All.Where(q => q.Giver == k && S.P.Quests.ContainsKey(q.Id) && S.QuestComplete(q) && q.Objectives.All(o => o.Type != "talk")))
            choices.Add(new() { Draw = Pic(q), Caption = "Done!", Tip = q.Title, Act = () => TurnIn(q), Col = Pal.Accent, Mark = "check" });
        foreach (var q in Quests.All.Where(q => q.Giver == k && S.QuestAvailable(q)))
            choices.Add(new() { Draw = Pic(q), Caption = q.Main ? "Story" : "Help", Tip = q.Title, Act = () => { offer = q; Say(Quests.Pitch[q.Id]); }, Col = Pal.Select, Mark = "excl" });
        string shop = k is "pip" or "nalu" or "yuki" or "cinder" or "orla" or "moon" or "marla" or "tobias" or "fen" or "hana" or "willa" or "bones" or "thalia" or "olive" or "coco" ? k : null;
        if (shop != null) choices.Add(new() { Icon = k switch { "tobias" => "boat", "marla" or "olive" => "tea", "coco" => "smoothie", _ => "rod" }, Caption = k == "tobias" ? "Boats" : "Shop", Act = () => { Close(); S.Open(new ShopMenu(S, shop, npc.Name)); } });
        if (k is "marla" or "nalu" or "yuki" or "cinder" or "orla" or "hana" or "willa" or "thalia")
            choices.Add(new() { Icon = "coin", Caption = "Sell", Tip = "Sell your fish", Act = () => { Close(); S.Open(new SellMenu(S, npc.Name)); } });
        if (k == "rusty") choices.Add(new() { Icon = "boot", Caption = "Sell junk", Tip = "Pays half as much again for junk", Act = () => { Close(); S.Open(new SellMenu(S, npc.Name, f => FishData.ById[f.Fid].Junk, 1.5f, "Boots, cans, rings and rope: +50%.")); } });
        if (k == "greta") choices.Add(new() { Icon = "fish", Caption = "Sell big", Tip = "Pays more for fish over 30 kg", Act = () => { Close(); S.Open(new SellMenu(S, npc.Name, f => f.W >= 30 && !FishData.ById[f.Fid].Junk, 1.2f, "For the smokehouse: 30 kg or more, +20%.")); } });
        if (k == "edda") choices.Add(new() { Draw = (x, y) => Pics.Rod("skyline", x, y), Caption = "Rod", Tip = "This year's rod", Act = () => { Close(); S.Open(new NicheMenu(S, "skyline")); } });
        if (k == "vera") choices.Add(new() { Icon = "coin", Caption = "Play", Tip = "Roulette, blackjack and poker", Act = () => { Close(); S.Open(new CasinoMenu(S)); }, Col = Pal.Select });
        if (k is "dot" or "momo") choices.Add(new() { Icon = "ticket", Caption = "Play", Tip = "Games of skill. Win tickets!", Act = () => { Close(); S.Open(new ArcadeMenu(S, k)); }, Col = Pal.Select });
        if (k == "tobias")
        {
            int ready = S.P.Bounties.Count(b => b.Have >= b.Need);
            choices.Add(new() { Icon = "quest", Caption = "Orders", Tip = "Small catches wanted, good pay", Act = () => { Close(); S.Open(new RequestsMenu(S)); }, Mark = ready > 0 ? "check" : null });
            if (S.P.QuestsDone.Contains("fishing_derby") && !S.DerbyOn)
                choices.Add(new() { Icon = "clock", Caption = "Derby", Tip = $"3 minutes! {string.Join(" / ", Session.DerbyMedals)} kg for bronze, silver, gold", Act = () => { Close(); S.StartDerby(true); } });
        }
        if (Npcs.Chatter.ContainsKey(k)) choices.Add(new() { Icon = "dots", Caption = "Chat", Act = () => Say(Util.Pick(Npcs.Chatter[k])) });
        choices.Add(new() { Icon = "door", Caption = "Bye", Act = Close });
    }

    void TurnIn(QuestDef q)
    {
        S.CompleteQuest(q.Id);
        done = q;
        Say(q.Done[0]);
        npc.Feel("heart", 2, true);
        if (q.Id == "starfall") queue.Enqueue("And look, out west... the sea is drawing back. There's a CITY down there!");
        if (q.Id == "mother_tides") { queue.Enqueue("~ THE END ~   You sailed every sea and lit every lantern. Thank you for fishing."); queue.Enqueue("...There's still plenty out there, though. Off you go, legend."); }
    }

    protected override void Draw(float dt)
    {
        int before = (int)chars;
        chars += dt * 70;
        blipT -= dt;
        if ((int)chars > before && (int)chars <= line.Length && blipT <= 0 && line[Math.Min(line.Length - 1, (int)chars - 1)] != ' ')
        {
            Snd.Play("blip", DialogueMenu.Pitch(npc.Key) + Util.Rand(-0.05f, 0.05f));
            blipT = 0.06f;
        }
        if (done != null) { DoneCard(); return; }
        if (offer != null) { OfferCard(); return; }
        // face and words on the left, things to do on the right
        const int TW = 42;
        int tiles = choices.Count * (TW + 5), tw = Math.Max(150, Math.Min(230, Game.VW - 40 - tiles - 50));
        bool stacked = 60 + 150 + tiles > Game.VW - 12;
        var r = Ui.Panel(stacked ? new Rectangle(Game.VW / 2 - Math.Max(tiles + 12, 330) / 2, Game.VH - 110, Math.Max(tiles + 12, 330), 104) : new Rectangle((Game.VW - (62 + tw + tiles)) / 2, Game.VH - 64, 62 + tw + tiles, 58));
        Face(r);
        Words(r.X + 56, r.Y + 18, stacked ? (int)r.Width - 66 : tw - 8);
        float x = stacked ? r.CX() - tiles / 2f + 2 : r.Right() - tiles - 1, y = stacked ? r.Bottom() - 49 : r.Y + 6;
        for (int i = 0; i < choices.Count; i++)
        {
            var c = choices[i];
            var br = new Rectangle(x + i * (TW + 5), y, TW, 43);
            bool hit = Ui.Tile(br, c.Icon, (i + 1).ToString(), c.Tip, c.Caption, c.Col, true, c.Draw);
            if (c.Mark != null) Pics.Icon(c.Mark, br.Right() - 3, br.Y + 2 + (int)(MathF.Sin(T * 5) * 1.5f));
            if (hit || Input.Pressed(KeyboardKey.One + i)) { if (!hit) Snd.Play("click"); c.Act(); return; }
        }
        if (Esc()) Close();
    }

    void Face(Rectangle r)
    {
        var pr = new Rectangle(r.X + 6, r.Y + 7, 44, 44);
        Ui.RRect(pr, Pal.PaperDark);
        var look = People.NpcLooks.TryGetValue(npc.Key, out var lk) ? lk : new Look();
        bool talking = chars < line.Length && (int)(T * 9) % 2 == 0;
        Raylib.DrawTexturePro(People.Sheet(look), new Rectangle(1, People.HeadY(look), 21, 20), new Rectangle(pr.X + 1, pr.Y + (talking ? 1 : 2), 42, 40), Vector2.Zero, 0, Color.White);
    }

    void Words(float x, float y, int width)
    {
        Text.Draw(npc.Name, x, y - 11, Pal.Hex("b07818"));
        int left = Math.Min(line.Length, (int)chars);
        foreach (var ln in Text.Wrap(line, width).Take(3))
        {
            if (left <= 0) break;
            Text.Draw(left >= ln.Length ? ln : ln[..left], x, y, Pal.Ink);
            y += 11; left -= ln.Length + 1;
        }
    }

    Rectangle Card(QuestDef q, string head)
    {
        var r = Ui.Panel(new Rectangle(Game.VW / 2 - 150, Game.VH - 142, 300, 136));
        Face(r);
        Words(r.X + 56, r.Y + 18, 232);
        Ui.Rect(r.X + 8, r.Y + 56, r.Width - 16, 1, Pal.PaperDark);
        // what they want ...
        if (head == "offer")
        {
            float w = q.Objectives.Sum(o => 34 + (o.Count > 1 ? o.Count <= 6 ? o.Count * 8 : 46 : 0)), x = r.CX() - w / 2;
            foreach (var o in q.Objectives)
            {
                Pics.Objective(o, x + 14, r.Y + 70);
                if (Input.Hover(new Rectangle(x, r.Y + 60, 30, 20))) Ui.Tooltip(Quests.ObjectiveText(o));
                x += 31 + Pics.Progress(o, 0, x + 31, r.Y + 71, Pal.Ink) + 3;
            }
        }
        else Text.Draw(q.Title, r.CX(), r.Y + 66, Pal.Hex("4a9a4a"), 1, Align.Center);
        return r;
    }

    void Pay(QuestDef q, Rectangle r, float y)
    {
        var items = q.Items.Concat(offer != null ? q.StartItems : Array.Empty<string>()).ToList();
        float w = (q.Coins > 0 ? 19 + Text.Width(q.Coins.ToString()) : 0) + (q.Xp > 0 ? 19 + Text.Width(q.Xp.ToString()) : 0) + items.Sum(i => 24);
        Ui.RRect(new Rectangle(r.CX() - w / 2 - 8, y - 9, w + 16, 18), Pal.PaperDark);
        Pics.Rewards(q.Coins, q.Xp, items, r.CX() - w / 2, y, Pal.Ink);
    }

    void OfferCard()
    {
        var q = offer;
        var r = Card(q, "offer");
        Pay(q, r, r.Y + 94);
        bool yes = Ui.Button(new Rectangle(r.CX() - 84, r.Bottom() - 24, 80, 17), "Sure!", true, false, Pal.Accent) || Input.Pressed(KeyboardKey.One, KeyboardKey.Enter) || chars > line.Length && Input.Pressed(KeyboardKey.E, KeyboardKey.Space);
        bool no = Ui.Button(new Rectangle(r.CX() + 4, r.Bottom() - 24, 80, 17), "Later") || Input.Pressed(KeyboardKey.Two) || Esc();
        if (yes) { S.AcceptQuest(q.Id, true); Snd.Play("quest_new"); npc.Feel("smile", 2, true); offer = null; Close(); }
        else if (no) { offer = null; Say(Util.Pick(new[] { "No rush.", "Another time, then.", "I'll be here." })); BuildChoices(); }
        else if (Input.Ok) chars = 999;
    }

    void DoneCard()
    {
        var r = Card(done, "done");
        Pay(done, r, r.Y + 92 + (int)(MathF.Abs(MathF.Sin(Math.Min(T * 5, 3.14f))) * -4));
        bool ok = Ui.Button(new Rectangle(r.CX() - 40, r.Bottom() - 24, 80, 17), "Thanks!", true, false, Pal.Accent) || Input.Ok || Esc();
        if (!ok) return;
        if (chars < line.Length) { chars = 999; return; }
        Snd.Play("click");
        if (queue.Count > 0) { Say(queue.Dequeue()); return; }
        done = null;
        BuildChoices();
        Say(choices.Any(c => c.Mark == "excl") ? "One more thing..." : "Safe waters!");
    }
}

// =====================================================================================
public class PauseMenu : Menu
{
    public PauseMenu(Session s) : base(s) { Feedback.Flush(); }

    protected override void Draw(float dt)
    {
        int w = 170, h = Account.Admin ? 219 : 202;
        var r = Ui.Panel(new Rectangle((Game.VW - w) / 2, (Game.VH - h) / 2, w, h));
        Text.Draw("Drop anchor", r.CX(), r.Y + 8, Pal.Ink, 2, Align.Center);
        Text.Draw($"{S.P.Name}  -  {Util.PlayTime(S.P.PlayTime)}", r.CX(), r.Y + 27, Pal.InkLight, 1, Align.Center);
        var items = new (string, Action)[]
        {
            ("Resume", Close),
            (S.Online ? "Friends" : "Invite friends", () => S.Menu = new FriendsMenu(S)),
            ("Guide", () => S.Menu = new GuideMenu(S)),
            ("What's new", () => S.Menu = new NotesMenu(S)),
            ("Settings", () => S.Menu = new SettingsMenu(S)),
            ("Send feedback", () => S.Menu = new FeedbackMenu(S)),
            ("Save game", () => { S.Save(); S.Toast("Game saved!", Pal.Green, "check"); Close(); }),
            ("Save & main menu", () => { S.Save(); S.WantsTitle = true; Close(); }),
            ("Save & quit game", () => { S.Save(); S.WantsQuit = true; }),
        }.ToList();
        if (Account.Admin) items.Insert(1, ("Harbour master (F1)", () => S.Menu = new AdminMenu(S)));
        for (int i = 0; i < items.Count; i++)
            if (Ui.Button(new Rectangle(r.X + 18, r.Y + 40 + i * 17, w - 36, 13), items[i].Item1)) { items[i].Item2(); return; }
        if (Esc()) Close();
    }
}

// =====================================================================================
public class SettingsMenu : Menu
{
    public SettingsMenu(Session s) : base(s) { }

    protected override void Draw(float dt)
    {
        var r = Ui.Panel(Ui.Center(340, 242));
        Ui.Title(r, "SETTINGS");
        if (Ui.CloseButton(r) || (Esc() && !SettingsPanel.Listening)) { Game.Settings.Save(); S.Menu = new PauseMenu(S); Snd.Play("close"); return; }
        SettingsPanel.Draw(new Rectangle(r.X + 12, r.Y + 34, r.Width - 24, r.Height - 40));
    }
}

public static class SettingsPanel
{
    static int tab;
    static string waiting;     // which binding is listening for a key
    static string message;
    static readonly string[] Tabs = { "Sound", "Display", "Graphics", "Controls" };
    public static void SetTab(int t) => tab = t;

    public static void Draw(Rectangle r)
    {
        var s = Game.Settings;
        int nt = Ui.Tabs(new Rectangle(r.X, r.Y, r.Width, 12), Tabs, tab);
        if (nt != tab) { tab = nt; waiting = null; message = null; }
        float y = r.Y + 22;
        if (tab == 0)
        {
            s.Master = Ui.Slider(new Rectangle(r.X, y, r.Width, 10), s.Master, "Master"); y += 18;
            s.Music = Ui.Slider(new Rectangle(r.X, y, r.Width, 10), s.Music, "Music"); y += 18;
            s.Sfx = Ui.Slider(new Rectangle(r.X, y, r.Width, 10), s.Sfx, "Effects"); y += 18;
            s.Ambience = Ui.Slider(new Rectangle(r.X, y, r.Width, 10), s.Ambience, "Ambience"); y += 18;
            s.UiVol = Ui.Slider(new Rectangle(r.X, y, r.Width, 10), s.UiVol, "Menu sounds");
        }
        else if (tab == 1)
        {
            bool fs = Ui.Toggle(new Rectangle(r.X, y, r.Width, 12), s.Fullscreen, "Fullscreen (F11)");
            if (fs != s.Fullscreen) { s.Fullscreen = fs; Game.ApplyFullscreen(); }
            y += 18;
            // window size (fullscreen always uses the screen's own)
            var sizes = Game.FittingSizes();
            int si = sizes.FindIndex(z => z.w == s.WinW && z.h == s.WinH);
            string size = s.Fullscreen ? $"{Raylib.GetScreenWidth()} x {Raylib.GetScreenHeight()}" : s.WinW == 0 ? "Auto" : $"{s.WinW} x {s.WinH}";
            int d = Ui.Cycle(new Rectangle(r.X, y, r.Width, 12), "Resolution", size, 130, !s.Fullscreen);
            if (d != 0)
            {
                si = s.WinW == 0 ? -1 : si;
                si = (si + 1 + d + sizes.Count + 1) % (sizes.Count + 1) - 1;
                (s.WinW, s.WinH) = si < 0 ? (0, 0) : sizes[si];
                Game.ApplyWindowSize();
            }
            y += 18;
            d = Ui.Cycle(new Rectangle(r.X, y, r.Width, 12), "Camera", new[] { "Close", "Far", "Very far" }[Math.Clamp(s.ViewZoom, 0, 2)], 130);
            if (d != 0) s.ViewZoom = (s.ViewZoom + d + 3) % 3;
            y += 18;
            bool vs = Ui.Toggle(new Rectangle(r.X, y, r.Width, 12), s.VSync, "VSync");
            if (vs != s.VSync) { s.VSync = vs; Game.ApplyFrameRate(); }
            y += 18;
            int[] caps = { 0, 30, 60, 75, 90, 120, 144, 165, 240, -1 };
            int ci = Math.Max(0, Array.IndexOf(caps, s.FpsCap));
            d = Ui.Cycle(new Rectangle(r.X, y, r.Width, 12), "Frame rate", s.FpsCap == 0 ? $"Display ({Game.RefreshRate})" : s.FpsCap < 0 ? "No limit" : $"{s.FpsCap} FPS", 130);
            if (d != 0) { s.FpsCap = caps[(ci + d + caps.Length) % caps.Length]; Game.ApplyFrameRate(); }
            y += 18;
            s.ScreenShake = Ui.Toggle(new Rectangle(r.X, y, r.Width, 12), s.ScreenShake, "Screen shake");
            y += 18;
            s.ShowFps = Ui.Toggle(new Rectangle(r.X, y, r.Width, 12), s.ShowFps, "Show FPS");
        }
        else if (tab == 2) Looks(r, y);
        else Controls(r, y);
    }

    static void Looks(Rectangle r, float y)
    {
        var s = Game.Settings;
        Rectangle Row() { var q = new Rectangle(r.X, y, r.Width, 12); y += 18; return q; }
        int p = s.Preset, d = Ui.Cycle(Row(), "Quality", p < 0 ? "Custom" : SettingsData.Presets[p], 130);
        if (d != 0) s.UsePreset(p < 0 ? 2 : (p + d + 4) % 4);
        bool Opt(bool on, string label, string a = "ON", string b = "OFF")
        {
            bool v = Ui.Toggle(Row(), on, label, a, b);
            // switching anything on from Low needs the shaders back
            if (v != on && v && !s.Fancy) { s.UsePreset(0); s.Fancy = true; }
            return v;
        }
        bool f = s.Fancy;
        var v1 = Opt(f && s.WaterFull, "Water", "DETAILED", "SIMPLE"); var v2 = Opt(f && s.Shadows, "Shadows"); var v3 = Opt(f && s.Reflections, "Reflections");
        var v4 = Opt(f && s.Bloom, "Glow"); var v5 = Opt(f && s.SkyFx, "Clouds and sunbeams"); var v6 = Opt(f && s.Grade, "Colour mood");
        if (s.Fancy) (s.WaterFull, s.Shadows, s.Reflections, s.Bloom, s.SkyFx, s.Grade) = (v1, v2, v3, v4, v5, v6);
        d = Ui.Cycle(Row(), "Leaves, snow and sparks", new[] { "Few", "Normal", "Lots" }[Math.Clamp(s.Particles, 0, 2)], 130);
        if (d != 0) s.Particles = (s.Particles + d + 3) % 3;
        y += 2;
        float b = Ui.Slider(Row(), Math.Clamp((s.Brightness - 0.7f) / 0.6f, 0, 1), "Brightness");
        if (MathF.Abs(b - 0.5f) < 0.03f) b = 0.5f;
        s.Brightness = 0.7f + b * 0.6f;
    }

    public static bool Listening => waiting != null;

    static void Controls(Rectangle r, float y)
    {
        var s = Game.Settings;
        Text.DrawWrapped("Click a key to change it. BACKSPACE clears it.", r.X, y, (int)r.Width, Pal.InkLight);
        y += 18;
        var rows = new (string id, string label, Func<int> get, Action<int> set)[]
        {
            ("bag", "Open Bag", () => s.KeyBag, v => s.KeyBag = v),
            ("bestiary", "Open Bestiary", () => s.KeyBestiary, v => s.KeyBestiary = v),
            ("map", "Open Map", () => s.KeyMap, v => s.KeyMap = v),
            ("quests", "Open Quests", () => s.KeyQuests, v => s.KeyQuests = v),
        };
        foreach (var (id, label, get, set) in rows)
        {
            Text.Draw(label, r.X, y + 2, Pal.Ink);
            bool listening = waiting == id;
            string name = listening ? "PRESS A KEY..." : get() > 0 ? Input.KeyName(get()) : "(none)";
            if (Ui.Button(new Rectangle(r.Right() - 110, y, 110, 13), name, true, listening)) { waiting = listening ? null : id; message = null; }
            if (listening)
            {
                int k = Raylib.GetKeyPressed();
                if (Input.Typed.Contains('§')) k = Input.SectionKey;
                if (k == (int)KeyboardKey.Escape) { waiting = null; }
                else if (k == (int)KeyboardKey.Backspace || k == (int)KeyboardKey.Delete) { set(0); waiting = null; Snd.Play("click"); }
                else if (k > 0)
                {
                    if (Input.Reserved.Contains(k)) { message = $"{Input.KeyName(k)} is already used by the game."; Snd.Play("error"); }
                    else
                    {
                        // a key can only open one menu
                        foreach (var (_, _, g2, s2) in rows) if (g2() == k) s2(0);
                        set(k); waiting = null; message = null;
                        Snd.Play("equip");
                        s.Save();
                    }
                }
            }
            y += 18;
        }
        y += 4;
        if (message != null) Text.Draw(message, r.X, y, Pal.Red);
        else Text.Draw("Everything else is in the Guide.", r.X, y, Pal.InkLight);
    }
}

// =====================================================================================
public class GuideMenu : Menu
{
    int tab;
    public GuideMenu(Session s) : base(s) { }
    public void SetTab(int t) => tab = t;

    protected override void Draw(float dt)
    {
        var r = Ui.Panel(Big);
        Ui.Title(r, "GUIDE");
        if (Ui.CloseButton(r) || Esc()) { S.Menu = new PauseMenu(S); Snd.Play("close"); return; }
        int nt = Ui.Tabs(new Rectangle(r.X + 8, r.Y + 30, r.Width - 16, 12), Guide.Tabs, tab);
        if (nt != tab) { tab = nt; Ui.ResetScroll("guide"); }
        var area = new Rectangle(r.X + 10, r.Y + 48, r.Width - 26, r.Height - 54);
        GuideContent.Draw(area, Guide.Tabs[tab], S, T);
    }
}

// =====================================================================================
public static class LookEditor
{
    static float rot;

    public static void Draw(Rectangle r, Look look, IList<string> extraHats, float dt)
    {
        rot += dt;
        // preview
        var pv = new Rectangle(r.X, r.Y, 96, 112);
        Ui.Panel(pv, Style.Inset, false);
        int dir = ((int)(rot / 1.2f)) % 4;
        int[] order = { 0, 2, 1, 3 };
        int frame = 1 + (int)(rot * 7) % 4;
        People.DrawIn(look, (Dir)order[dir], frame, new Rectangle(pv.CX() - 30, pv.Y + 2, 60, 90));
        if (Ui.Button(new Rectangle(pv.X + 8, pv.Bottom() - 16, 80, 12), "Randomize")) Randomize(look, extraHats);

        float x = r.X + 106, y = r.Y + 2, w = r.Width - 106;
        var hats = Items.Hats.Where(h => h.Unlock == "" || (extraHats?.Contains(h.Id) ?? false)).Select(h => h.Id).ToList();
        look.Hat = Cycle(x, y, w, "Hat", hats, look.Hat, id => Items.HatById[id].Name); y += 15;
        bool fixedColor = look.Hat == "none" || Pal.Lum(People.FixedHatColor(look.Hat, new Color(1, 2, 3, 255))) > 0.02f;
        if (!fixedColor) { look.HatColor = Swatches(x, y, w, "Hat colour", Items.ClothColors.Concat(new[] { "f2cf6b" }).ToArray(), look.HatColor); y += 15; }
        else { Text.Draw("Hat colour", x, y + 2, Pal.InkLight); Text.Draw("(fixed)", x + 72, y + 2, Pal.InkLight); y += 15; }
        look.Hair = Cycle(x, y, w, "Hair", Items.HairStyles.ToList(), look.Hair, s => char.ToUpper(s[0]) + s[1..]); y += 15;
        look.HairColor = Swatches(x, y, w, "Hair colour", Items.HairColors, look.HairColor); y += 15;
        look.Skin = Swatches(x, y, w, "Skin", Items.SkinTones, look.Skin); y += 15;
        look.Shirt = Swatches(x, y, w, "Shirt", Items.ClothColors, look.Shirt); y += 15;
        look.Pants = Swatches(x, y, w, "Pants", Items.ClothColors.Concat(new[] { "4a5a8c" }).ToArray(), look.Pants); y += 15;
        look.Outfit = Cycle(x, y, w, "Clothes", Items.Outfits.Where(o => o.Unlock == "" || (extraHats?.Contains("o:" + o.Id) ?? false)).Select(o => o.Id).ToList(), look.Outfit, id => Items.OutfitById[id].Name); y += 15;
        look.Extra = Cycle(x, y, w, "Face", Items.Extras.ToList(), look.Extra, s => char.ToUpper(s[0]) + s[1..]); y += 15;
        // body type
        look.Build = Cycle(x, y, w, "Build", Look.Builds.ToList(), look.Build ?? "regular", Name); y += 15;
        look.Height = Cycle(x, y, w, "Height", Look.Heights.ToList(), look.Height ?? "regular", Name);
    }

    static string Name(string s) => char.ToUpper(s[0]) + s[1..];



    static string Cycle(float x, float y, float w, string label, List<string> opts, string cur, Func<string, string> name)
    {
        Text.Draw(label, x, y + 2, Pal.Ink);
        int i = Math.Max(0, opts.IndexOf(cur));
        if (Ui.Button(new Rectangle(x + 72, y, 14, 12), "<")) i = (i - 1 + opts.Count) % opts.Count;
        Text.Draw(name(opts[i]), x + 72 + 14 + (w - 72 - 28) / 2, y + 2, Pal.Ink, 1, Align.Center);
        if (Ui.Button(new Rectangle(x + w - 14, y, 14, 12), ">")) i = (i + 1) % opts.Count;
        return opts[i];
    }

    static string Swatches(float x, float y, float w, string label, string[] cols, string cur)
    {
        Text.Draw(label, x, y + 2, Pal.Ink);
        float sx = x + 72;
        foreach (var c in cols)
        {
            var sr = new Rectangle(sx, y, 11, 11);
            bool sel = c == cur;
            Ui.RRect(sr.Inflate(1), Pal.Outline);
            Ui.RRect(sr, Pal.Hex(c));
            if (sel) Ui.Frame(sr.Inflate(2), Pal.Hull);
            if (Ui.Area(sr, false)) cur = c;
            sx += 14;
            if (sx > x + w - 10) break;
        }
        return cur;
    }

    public static void Randomize(Look l, IList<string> extraHats)
    {
        var hats = Items.Hats.Where(h => h.Unlock == "" || (extraHats?.Contains(h.Id) ?? false)).ToList();
        l.Hat = Util.Pick(hats).Id;
        l.HatColor = Util.Pick(Items.ClothColors.Concat(new[] { "f2cf6b" }).ToList());
        l.Outfit = Util.Pick(Items.Outfits.Where(o => o.Unlock == "" || (extraHats?.Contains("o:" + o.Id) ?? false)).ToList()).Id;
        l.Extra = Util.Chance(0.55) ? "none" : Util.Pick(Items.Extras);
        l.Hair = Util.Pick(Items.HairStyles);
        l.HairColor = Util.Pick(Items.HairColors);
        l.Skin = Util.Pick(Items.SkinTones);
        l.Shirt = Util.Pick(Items.ClothColors);
        l.Pants = Util.Pick(Items.ClothColors.Concat(new[] { "4a5a8c" }).ToList());
        l.Build = Util.Chance(0.5) ? "regular" : Util.Pick(Look.Builds);
        l.Height = Util.Chance(0.5) ? "regular" : Util.Pick(Look.Heights);
    }
}

public class LookMenu : Menu
{
    readonly Look original;
    public LookMenu(Session s) : base(s) { original = s.Pl.Look.Clone(); }

    protected override void Draw(float dt)
    {
        var r = Ui.Panel(Ui.Center(400, 252));
        Ui.Title(r, "WARDROBE MIRROR");
        if (Ui.CloseButton(r) || Esc()) { S.Pl.Look = original; S.P.Look = original; Close(); return; }
        LookEditor.Draw(new Rectangle(r.X + 12, r.Y + 32, r.Width - 24, 160), S.Pl.Look, S.P.Hats, dt);
        S.P.Look = S.Pl.Look;
        if (Ui.Button(new Rectangle(r.Right() - 92, r.Bottom() - 20, 80, 13), "Done", true, true)) { Snd.Play("sparkle"); Close(); }
        if (Ui.Button(new Rectangle(r.Right() - 180, r.Bottom() - 20, 80, 13), "Undo")) { S.Pl.Look = original.Clone(); S.P.Look = S.Pl.Look; }
    }
}

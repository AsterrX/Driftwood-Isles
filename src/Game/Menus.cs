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

    protected static Rectangle Big => new(14, 10, Game.VW - 28, Game.VH - 20);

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
        "cinder" => 0.75f, "orla" => 1.0f, "moon" => 0.6f, "gnomeking" => 1.7f, _ => 1f,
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
    public static Rectangle Box => new(8, Game.VH - 72, Game.VW - 16, 64);

    public static void Draw(string npc, string title, string line, float chars, float t, bool arrow = true)
    {
        var r = Ui.Panel(Box);
        float x = r.X + 9;
        if (npc != null)
        {
            var pr = new Rectangle(r.X + 6, r.Y + 7, 50, 50);
            Ui.RRect(pr, Pal.PaperDark);
            var look = People.NpcLooks.TryGetValue(npc, out var lk) ? lk : new Look();
            Raylib.DrawTexturePro(People.Sheet(look), new Rectangle(0, 0, 16, 16), new Rectangle(pr.X + 1, pr.Y + 1, 48, 48), Vector2.Zero, 0, Color.White);
            x = r.X + 64;
        }
        if (!string.IsNullOrEmpty(title))
        {
            var tr = new Rectangle(r.X + 6, r.Y - 12, Text.Width(title) + 12, 13);
            Ui.RRect(tr.Inflate(1), Pal.Outline);
            Ui.RRect(tr, Pal.WoodDark);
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
    readonly Npc npc;
    readonly Queue<string> queue = new();
    string line;
    float chars, blipT;
    Action afterLines;
    List<(string label, Action act, Color? col)> choices;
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
        ["moon"] = new[] { "Shhh... come closer. Rare wares, only by moonlight." },
        ["gnomeking"] = new[] { "Halt! Who dares approach the Gnome King?" },
    };

    public NpcMenu(Session s, Npc n) : base(s)
    {
        npc = n;
        // talk objectives
        S.QuestEvent("talk", n.Key);
        foreach (var id in S.P.Quests.Keys.ToList())
        {
            var q = Quests.ById[id];
            if (q.Objectives.Any(o => o.Type == "talk") && S.QuestComplete(q))
            {
                var rewards = S.CompleteQuest(id);
                queue.Enqueue($"(Quest complete: {q.Title}! {string.Join(", ", rewards)})");
            }
        }
        if (n.Key == "gnomeking") { GnomeKing(); return; }
        var g = Greet.TryGetValue(n.Key, out var arr) ? arr : new[] { "Hello!" };
        queue.Enqueue(string.Format(Util.Pick(g), S.P.Name));
        Next();
    }

    public void SkipLines() { queue.Clear(); afterLines = null; line = null; BuildChoices(); }

    void GnomeKing()
    {
        int count = S.P.Flags.Count(f => f.StartsWith("g_"));
        if (S.P.Flag("gnome_reward")) queue.Enqueue("My loyal gnomes are home. You have my eternal gratitude, angler. Mostly.");
        else if (count < 6)
        {
            queue.Enqueue("My six garden gnomes have wandered off to the six big islands! Shameful!");
            queue.Enqueue($"You've found {count} of them. Find all six and you shall be rewarded handsomely.");
        }
        else
        {
            queue.Enqueue("You found ALL my gnomes! They're back in my garden, giggling away.");
            queue.Enqueue("As promised: the legendary Gnome Rod, and a hat fit for a gnome!");
            S.P.SetFlag("gnome_reward");
            S.GiveReward("rod:gnome");
            S.GiveReward("hat:gnome");
            Snd.Play("chest");
            S.Toast("You got the Gnome Rod and the Gnome Hat!", Pal.Gold, "gnome");
        }
        Next();
    }

    void Next()
    {
        if (queue.Count > 0) { line = queue.Dequeue(); chars = 0; choices = null; }
        else
        {
            line = null;
            if (afterLines != null) { var a = afterLines; afterLines = null; a(); }
            else BuildChoices();
        }
    }

    void Say(IEnumerable<string> lines, Action after = null)
    {
        foreach (var l in lines) if (!string.IsNullOrEmpty(l)) queue.Enqueue(l);
        afterLines = after;
        Next();
    }

    void BuildChoices()
    {
        choices = new();
        var k = npc.Key;
        foreach (var q in Quests.All.Where(q => q.Giver == k && S.P.Quests.ContainsKey(q.Id) && S.QuestComplete(q) && q.Objectives.All(o => o.Type != "talk")))
            choices.Add(("Turn in: " + q.Title, () => TurnIn(q), Pal.Accent));
        foreach (var q in Quests.All.Where(q => q.Giver == k && S.QuestAvailable(q)))
            choices.Add(((q.Main ? "* " : "! ") + q.Title, () => Offer(q), Pal.Select));
        foreach (var q in Quests.All.Where(q => q.Giver == k && S.P.Quests.ContainsKey(q.Id) && !S.QuestComplete(q)))
            choices.Add(("About: " + q.Title, () => Say(new[] { q.Summary }), null));
        string shop = k switch { "pip" => "pip", "nalu" => "nalu", "yuki" => "yuki", "cinder" => "cinder", "orla" => "orla", "moon" => "moon", "marla" => "marla", "tobias" => "tobias", _ => null };
        if (shop != null) choices.Add((k == "tobias" ? "Boats" : "Shop", () => { Close(); S.Open(new ShopMenu(S, shop, npc.Name)); }, null));
        if (k is "marla" or "nalu" or "yuki" or "cinder" or "orla")
            choices.Add(("Sell fish", () => { Close(); S.Open(new SellMenu(S, npc.Name)); }, null));
        if (k == "tobias")
        {
            int ready = S.P.Bounties.Count(b => b.Have >= b.Need);
            choices.Add((ready > 0 ? $"Requests ({ready} ready!)" : "Requests", () => { Close(); S.Open(new RequestsMenu(S)); }, ready > 0 ? Pal.Accent : null));
        }
        if (Npcs.Chatter.ContainsKey(k)) choices.Add(("Chat", () => Say(new[] { Util.Pick(Npcs.Chatter[k]) }), null));
        choices.Add(("Bye", Close, null));
    }

    void Offer(QuestDef q)
    {
        Say(q.Offer, () =>
        {
            choices = new()
            {
                ("Accept quest", () => { S.AcceptQuest(q.Id); Say(new[] { "Wonderful! " + q.Summary }); }, Pal.Accent),
                ("Not right now", () => { line = null; BuildChoices(); }, null),
            };
        });
    }

    void TurnIn(QuestDef q)
    {
        var rewards = S.CompleteQuest(q.Id);
        var lines = q.Done.ToList();
        lines.Add("Rewards: " + string.Join(", ", rewards) + ".");
        if (q.Id == "starfall")
            lines.Add("~ THE END ~  ...but the isles are still full of fish. Thank you for playing! Keep fishing, legend.");
        Say(lines);
    }

    protected override void Draw(float dt)
    {
        if (line != null)
        {
            int before = (int)chars;
            chars += dt * 60;
            blipT -= dt;
            if ((int)chars > before && (int)chars <= line.Length && blipT <= 0 && line[Math.Min(line.Length - 1, (int)chars - 1)] != ' ')
            {
                Snd.Play("blip", DialogueMenu.Pitch(npc.Key) + Util.Rand(-0.05f, 0.05f));
                blipT = 0.06f;
            }
            DialogueBox.Draw(npc.Key, npc.Name, line, chars, T);
            if (Input.Ok || (Input.Click && !Input.ClickConsumed))
            {
                Input.ClickConsumed = true;
                if (chars < line.Length) chars = line.Length;
                else { Snd.Play("click"); Next(); }
            }
            else if (Esc()) Close();
            return;
        }
        if (choices == null) BuildChoices();
        DialogueBox.Draw(npc.Key, npc.Name, "What would you like to do?", 999, T, false);
        int w = 168;
        int h = choices.Count * 16 + 8;
        var r = Ui.Panel(new Rectangle(Game.VW - w - 10, DialogueBox.Box.Y - h - 6, w, h));
        for (int i = 0; i < choices.Count; i++)
        {
            var (label, act, col) = choices[i];
            var br = new Rectangle(r.X + 5, r.Y + 5 + i * 16, w - 10, 13);
            bool key = Input.Pressed(KeyboardKey.One + i);
            if (Ui.Button(br, $"{i + 1}. {label}", true, false, col) || key)
            {
                if (key) Snd.Play("click");
                act();
                return;
            }
        }
        if (Esc()) Close();
    }
}

// =====================================================================================
public class PauseMenu : Menu
{
    public PauseMenu(Session s) : base(s) { }

    protected override void Draw(float dt)
    {
        int w = 170, h = 150;
        var r = Ui.Panel(new Rectangle((Game.VW - w) / 2, (Game.VH - h) / 2, w, h));
        Text.Draw("PAUSED", r.CX(), r.Y + 8, Pal.Ink, 2, Align.Center);
        Text.Draw($"{S.P.Name}  -  {Util.PlayTime(S.P.PlayTime)}", r.CX(), r.Y + 27, Pal.InkLight, 1, Align.Center);
        var items = new (string, Action)[]
        {
            ("Resume", Close),
            ("Guide", () => S.Menu = new GuideMenu(S)),
            ("Settings", () => S.Menu = new SettingsMenu(S)),
            ("Save game", () => { S.Save(); S.Toast("Game saved!", Pal.Green, "check"); Close(); }),
            ("Characters & title", () => { S.Save(); S.WantsTitle = true; Close(); }),
            ("Save & quit", () => { S.Save(); S.WantsQuit = true; }),
        };
        for (int i = 0; i < items.Length; i++)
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
        var r = Ui.Panel(new Rectangle(70, 14, Game.VW - 140, Game.VH - 28));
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
    static readonly string[] Tabs = { "Sound", "Graphics", "Controls" };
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
            bool fancy = Ui.Toggle(new Rectangle(r.X, y, r.Width, 12), s.Fancy, "Shaders (water, light, fog)", "FANCY", "SIMPLE");
            if (fancy != s.Fancy) s.Fancy = fancy;
            y += 18;
            bool fs = Ui.Toggle(new Rectangle(r.X, y, r.Width, 12), s.Fullscreen, "Fullscreen (F11)");
            if (fs != s.Fullscreen) { s.Fullscreen = fs; Game.ApplyFullscreen(); }
            y += 18;
            s.ScreenShake = Ui.Toggle(new Rectangle(r.X, y, r.Width, 12), s.ScreenShake, "Screen shake");
            y += 18;
            s.ShowFps = Ui.Toggle(new Rectangle(r.X, y, r.Width, 12), s.ShowFps, "Show FPS");
        }
        else Controls(r, y);
    }

    public static bool Listening => waiting != null;

    static void Controls(Rectangle r, float y)
    {
        var s = Game.Settings;
        Text.DrawWrapped("Extra quick keys for the Bag, Bestiary, Map and Quests (they're also in your hotbar). Click, then press a key (BACKSPACE = none).", r.X, y, (int)r.Width, Pal.InkLight);
        y += 26;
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
        else Text.Draw("Movement, E, Q, SPACE, ESC and 1-9, 0 can't be rebound.", r.X, y, Pal.InkLight);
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
        GuideContent.Draw(area, Guide.Tabs[tab], S?.P);
    }
}

public static class GuideContent
{
    public static void Draw(Rectangle area, string tab, Profile p)
    {
        float contentH = Measure(area, tab, p);
        float off = Ui.BeginScroll("guide", area, contentH);
        DrawInner(area, tab, p, area.Y - off);
        Ui.EndScroll("guide", area, contentH);
    }

    static float Measure(Rectangle area, string tab, Profile p) => DrawInner(area, tab, p, -10000, true) + 10000 - area.Y;

    static float DrawInner(Rectangle area, string tab, Profile p, float y, bool measure = false)
    {
        int w = (int)area.Width - 4;
        float x = area.X;
        void Line(string s, Color c) { if (!measure) Text.Draw(s, x, y, c); y += 11; }
        void Para(string s, Color c) { foreach (var l in Text.Wrap(s, w)) { if (!measure) Text.Draw(l, x, y, c); y += 11; } }
        switch (tab)
        {
            case "Rods":
                Para("Rods have five stats. CONTROL: size of your catch bar. LUCK: rarer fish. LURE: faster bites. RESILIENCE: fish escape slower. MAX KG: the heaviest fish it can hold.", Pal.Ink);
                y += 4;
                foreach (var r in Items.Rods)
                {
                    bool owned = p != null && p.Rods.Contains(r.Id);
                    bool hide = r.Secret && !owned;
                    if (!measure) Raylib.DrawRectangle((int)x, (int)y + 3, 10, 2, hide ? Pal.InkLight : Pal.Hex(r.Color));
                    if (!measure) Text.Draw(hide ? "??? (secret rod)" : r.Name, x + 14, y, hide ? Pal.InkLight : Pal.Ink);
                    if (!measure && !hide) Text.Draw(r.MaxKg >= 99999 ? "ANY KG" : $"{r.MaxKg:0} KG", x + w, y, Pal.InkLight, 1, Align.Right);
                    y += 11;
                    if (hide) { Para("Hint: " + r.SecretHint, Pal.InkLight); }
                    else
                    {
                        Para($"Control {r.Control:0.00}  Luck +{r.Luck * 100:0}%  Lure x{r.Lure:0.00}  Resil {r.Resil * 100:0}%", Pal.InkLight);
                        if (r.Ability != null) Para($"Ability - {r.Ability}: {r.AbilityDesc}", Pal.Hex("8a5aa0"));
                        Para("Get it: " + (r.Secret ? "secret!" : Items.ShopName(r.Shop)) + (r.Price > 0 ? $" for {r.Price}c" : ""), Pal.InkLight);
                    }
                    y += 4;
                }
                break;
            case "Bait":
                Para("Bait is used up each time you catch something. Press Q to switch. Better bait = rarer fish.", Pal.Ink);
                y += 4;
                foreach (var b in Items.Baits)
                {
                    bool found = p != null && (p.Baits.ContainsKey(b.Id) || p.Flags.Contains("seen_" + b.Id));
                    bool hide = b.Secret && !found;
                    if (!measure) Raylib.DrawCircle((int)x + 4, (int)y + 4, 3, hide ? Pal.InkLight : Pal.Hex(b.Color));
                    if (!measure) Text.Draw(hide ? "??? (secret bait)" : b.Name, x + 12, y, hide ? Pal.InkLight : Pal.Ink);
                    y += 11;
                    Para(hide ? "Hint: " + b.SecretHint : b.Desc + "  (" + (b.Secret ? "secret" : Items.ShopName(b.Shop)) + (b.Price > 0 ? $", {b.Price}c for {b.Qty}" : "") + ")", Pal.InkLight);
                    y += 2;
                }
                y += 6;
                Line("ITEMS", Pal.Ink);
                foreach (var it in Items.Consumables.Where(i => i.Kind != "key"))
                {
                    Line(it.Name + (it.Price > 0 ? $"  ({it.Price}c, {Items.ShopName(it.Shop)})" : ""), Pal.Ink);
                    Para(it.Desc, Pal.InkLight);
                }
                y += 4;
                Para("BAGS: upgrade your bag at Pip's Tackle to carry more fish (20 > 35 > 60 > 100 > 150).", Pal.Ink);
                break;
            case "Enchants":
                Para(Guide.Enchanting, Pal.Ink);
                y += 4;
                foreach (var e in Items.Enchants)
                {
                    if (!measure) { Raylib.DrawRectangle((int)x + 1, (int)y + 2, 5, 5, Pal.Hex(e.Color)); Text.Draw(e.Name, x + 10, y, Pal.Ink); Text.Draw(e.Rarity.ToUpper(), x + w, y, Pal.Rarity(e.Rarity), 1, Align.Right); }
                    y += 11;
                    Para(e.Desc, Pal.InkLight);
                    y += 2;
                }
                break;
            case "Isles":
                foreach (var (name, desc, fish) in Guide.Islands)
                {
                    Line(name.ToUpper(), Pal.Ink);
                    Para(desc, Pal.InkLight);
                    Para("Fish: " + fish, Pal.Hex("3a7aa8"));
                    y += 5;
                }
                Para("Zones by weight: Lily Pond & Shallows are small fish. The Open Sea, Deep Blue and Abyss hold huge fish. Check the MAX KG on your rod!", Pal.Ink);
                break;
            default:
                Para(Guide.Pages[tab], Pal.Ink);
                break;
        }
        return y;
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
        var sheet = People.Sheet(look);
        int frame = ((int)(rot * 5)) % 3;
        Raylib.DrawTexturePro(sheet, new Rectangle(frame * 16, order[dir] * 16, 16, 16), new Rectangle(pv.X + 8, pv.Y + 12, 80, 80), Vector2.Zero, 0, Color.White);
        if (Ui.Button(new Rectangle(pv.X + 8, pv.Bottom() - 16, 80, 12), "Randomize")) Randomize(look, extraHats);

        float x = r.X + 106, y = r.Y + 2, w = r.Width - 106;
        var hats = Items.Hats.Where(h => h.Unlock == "" || (extraHats?.Contains(h.Id) ?? false)).Select(h => h.Id).ToList();
        look.Hat = Cycle(x, y, w, "Hat", hats, look.Hat, id => Items.HatById[id].Name); y += 16;
        bool fixedColor = look.Hat is "captain" or "frog" or "gnome" or "crown" or "none";
        if (!fixedColor) { look.HatColor = Swatches(x, y, w, "Hat colour", Items.ClothColors.Concat(new[] { "f2cf6b" }).ToArray(), look.HatColor); y += 16; }
        else { Text.Draw("Hat colour", x, y + 2, Pal.InkLight); Text.Draw("(fixed)", x + 72, y + 2, Pal.InkLight); y += 16; }
        look.Hair = Cycle(x, y, w, "Hair", Items.HairStyles.ToList(), look.Hair, s => char.ToUpper(s[0]) + s[1..]); y += 16;
        look.HairColor = Swatches(x, y, w, "Hair colour", Items.HairColors, look.HairColor); y += 16;
        look.Skin = Swatches(x, y, w, "Skin", Items.SkinTones, look.Skin); y += 16;
        look.Shirt = Swatches(x, y, w, "Shirt", Items.ClothColors, look.Shirt); y += 16;
        look.Pants = Swatches(x, y, w, "Pants", Items.ClothColors.Concat(new[] { "4a5a8c" }).ToArray(), look.Pants);
    }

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
            if (sel) Ui.Frame(sr.Inflate(2), Pal.WoodDark);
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
        l.Hair = Util.Pick(Items.HairStyles);
        l.HairColor = Util.Pick(Items.HairColors);
        l.Skin = Util.Pick(Items.SkinTones);
        l.Shirt = Util.Pick(Items.ClothColors);
        l.Pants = Util.Pick(Items.ClothColors.Concat(new[] { "4a5a8c" }).ToList());
    }
}

public class LookMenu : Menu
{
    readonly Look original;
    public LookMenu(Session s) : base(s) { original = s.Pl.Look.Clone(); }

    protected override void Draw(float dt)
    {
        var r = Ui.Panel(new Rectangle(40, 22, Game.VW - 80, Game.VH - 44));
        Ui.Title(r, "WARDROBE MIRROR");
        if (Ui.CloseButton(r) || Esc()) { S.Pl.Look = original; S.P.Look = original; Close(); return; }
        LookEditor.Draw(new Rectangle(r.X + 12, r.Y + 34, r.Width - 24, 140), S.Pl.Look, S.P.Hats, dt);
        S.P.Look = S.Pl.Look;
        if (Ui.Button(new Rectangle(r.Right() - 92, r.Bottom() - 20, 80, 13), "Done", true, true)) { Snd.Play("sparkle"); Close(); }
        if (Ui.Button(new Rectangle(r.Right() - 180, r.Bottom() - 20, 80, 13), "Undo")) { S.Pl.Look = original.Clone(); S.P.Look = S.Pl.Look; }
    }
}

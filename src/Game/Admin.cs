using System.Numerics;
using Raylib_cs;

namespace Driftwood;

/// <summary>
/// The harbour master's desk: try anything in the game without playing up to it. It only opens for the account the
/// server calls an admin. "Undo everything" puts the character back as it was when the desk was first opened.
/// </summary>
public class AdminMenu : Menu
{
    /// <summary>Switches that last until the game closes.</summary>
    public static bool Fast, Easy, Lucky;

    static int tab;
    static (int slot, string text)? before;
    static readonly string[] Tabs = { "Me", "Gear", "World", "Sail to", "Story", "Giants", "Inbox" };
    public void SetTab(int t) => tab = t;

    public AdminMenu(Session s) : base(s)
    {
        if (before?.slot != s.Slot) { s.Save(); before = (s.Slot, s.P.ToText()); }
    }

    Rectangle area; int n, step; const int Cols = 4;
    bool Do(string label, string tip = null, bool on = false, bool enabled = true)
    {
        float w = (area.Width - (Cols - 1) * 5) / Cols;
        var r = new Rectangle(area.X + n % Cols * (w + 5), area.Y + n / Cols * step, w, step - 4);
        n++;
        return Ui.Button(r, label, enabled, on, null, tip);
    }
    void Gap() => n = (n + Cols - 1) / Cols * Cols;

    protected override void Draw(float dt)
    {
        var r = Ui.Panel(Ui.Center(440, 236));
        Ui.Title(r, "HARBOUR MASTER");
        if (Ui.CloseButton(r) || Esc()) { Close(); return; }
        tab = Ui.Tabs(new Rectangle(r.X + 12, r.Y + 34, r.Width - 24, 15), Tabs, tab);
        area = new Rectangle(r.X + 12, r.Y + 60, r.Width - 24, r.Height - 70); n = 0; step = tab == 1 ? 15 : 20;
        var P = S.P;
        switch (tab)
        {
            case 0: Me(P); break;
            case 1: Gear(P); break;
            case 2: World_(P); break;
            case 3: Sail(P); break;
            case 4: Story(P); break;
            case 5: Giants(P); break;
            default: Inbox.Draw(new Rectangle(area.X, area.Y - 4, area.Width, area.Height - 12)); break;
        }
        Text.Draw($"Level {P.Level}   {Util.Coins(P.Coins)}c   day {P.Day}   {(int)P.Clock}:{(int)(P.Clock % 1 * 60):00}   {P.Weather}", r.X + 14, r.Bottom() - 18, Pal.InkLight);
        if (before?.slot == S.Slot && Ui.Button(new Rectangle(r.Right() - 122, r.Bottom() - 24, 110, 15), "Undo everything", true, false, Pal.Warn, "Back to how this angler was when you first opened this desk"))
        {
            S.LeaveRoom();
            Profile.FromText(before.Value.text).Save(S.Slot);
            Game.StartSession(Profile.Load(S.Slot), S.Slot);
        }
    }

    void Me(Profile P)
    {
        foreach (int c in new[] { 100, 1000, 10_000, 1_000_000 }) if (Do($"+{Util.Coins(c)}c")) { P.Coins += c; Snd.Play("coin"); }
        if (Do("No coins")) P.Coins = 0;
        if (Do("+1 level")) S.AddXp(FishData.XpToNext(P.Level) - P.Xp);
        if (Do("+5 levels")) for (int i = 0; i < 5; i++) S.AddXp(FishData.XpToNext(P.Level) - P.Xp);
        if (Do("Level 30")) for (int i = 0; i < 40 && P.Level < 30; i++) S.AddXp(FishData.XpToNext(P.Level) - P.Xp);
        Gap();
        if (Do("Run fast", "Walk and sail three times as fast", Fast)) Fast = !Fast;
        if (Do("Easy reeling", "Every fish comes in by itself", Easy)) Easy = !Easy;
        if (Do("Super luck", "Rare fish all the time", Lucky)) Lucky = !Lucky;
        if (Do("Show FPS", null, Game.Settings.ShowFps)) Game.Settings.ShowFps = !Game.Settings.ShowFps;
        Gap();
        if (Do("Fill the bag", "With fish from everywhere"))
        {
            var all = FishData.All.Where(f => !f.Junk && f.Rarity != "Secret").ToList();
            while (P.Bag.Count < S.BagCap) { var f = Util.Pick(all); P.Bag.Add(new FishItem { Uid = P.NextUid++, Fid = f.Id, W = MathF.Round(Util.Rand(f.WMin, f.WMax), 2), Value = f.Value, Day = P.Day }); }
        }
        if (Do("Empty the bag")) { P.Bag.Clear(); S.ValidateHotbar(); }
        if (Do("Whole bestiary", "Marks every fish as caught")) foreach (var f in FishData.All) if (!P.Journal.ContainsKey(f.Id)) P.Journal[f.Id] = new JournalEntry { Count = 1, Best = f.WMax };
        if (Do("No bestiary")) { P.Journal.Clear(); P.Claimed.Clear(); }
        if (Do("All boosts", "Tea, coffee, juice and brews for 4 hours")) P.LuckHours = P.CoffeeHours = P.JuiceHours = P.GiantHours = P.GoldHours = 4;
        if (Do("New day", "Fresh finds, chests and tickets")) { P.Day++; P.Clock = 7; S.RefreshGeodes(); }
    }

    void Gear(Profile P)
    {
        if (Do("Every rod")) foreach (var d in Items.Rods) if (!P.Rods.Contains(d.Id)) P.Rods.Add(d.Id);
        if (Do("50 of every bait")) { foreach (var b in Items.Baits) P.Baits[b.Id] = Math.Max(50, P.Baits.GetValueOrDefault(b.Id)); P.Bait ??= "worm"; }
        if (Do("5 of every item")) foreach (var i in Items.Consumables) if (i.Kind != "key") P.Items[i.Id] = Math.Max(5, P.Item(i.Id));
        if (Do("Every boat")) foreach (var b in Items.Boats) if (!P.Boats.Contains(b.Id)) P.Boats.Add(b.Id);
        if (Do("Every hat")) foreach (var h in Items.Hats) if (!P.Hats.Contains(h.Id)) P.Hats.Add(h.Id);
        if (Do("Every outfit")) foreach (var o in Items.Outfits) if (!P.Hats.Contains("o:" + o.Id)) P.Hats.Add("o:" + o.Id);
        if (Do("Biggest bag")) P.BagLevel = Items.BagSizes.Length - 1;
        if (Do("All perks")) foreach (var p in Perks.All) P.Perks[p.Id] = Perks.Max;
        Gap();
        foreach (var d in Items.Rods.Take(32))
            if (Do(d.Name, "Hold this rod", P.Rod == d.Id)) { if (!P.Rods.Contains(d.Id)) P.Rods.Add(d.Id); S.AddToHotbar("rod:" + d.Id, true, true); }
    }

    void World_(Profile P)
    {
        foreach (var (name, h) in new[] { ("Dawn", 5.5f), ("Morning", 9f), ("Noon", 12f), ("Golden hour", 17.8f), ("Sunset", 19.2f), ("Night", 22f), ("Midnight", 0.5f) }) if (Do(name)) P.Clock = h;
        Gap();
        foreach (var w in Session.WeatherWeights.Keys) if (Do(char.ToUpper(w[0]) + w[1..], null, P.Weather == w)) { if (w == "starfall" && !S.IsNight) P.Clock = 22; S.SetWeather(w, 6); }
        Gap();
        if (Do("Uncover the chart")) foreach (var i in World.IslandById.Keys) S.UncoverIsland(i);
        if (Do("Forget the chart")) S.ForgetChart();
        if (Do("Fill every chest")) { foreach (var f in P.Flags.Where(f => f.StartsWith("chest_")).ToList()) P.Flags.Remove(f); foreach (var k in P.Stats.Keys.Where(k => k.StartsWith("chest_")).ToList()) P.Stats.Remove(k); S.ApplyWorldFlags(); }
    }

    void Sail(Profile P)
    {
        foreach (var d in S.W.Docks)
            if (Do(World.RegionNames[d.Region], "Land at this pier. Opens the island if it was closed."))
            {
                if (d.Region != "willow" && !P.Visited.Contains(d.Region)) P.Visited.Add(d.Region);
                S.UncoverIsland(d.Region);
                Close(); S.TakeFerry(d); return;
            }
        Gap();
        if (Do("Open every island")) { foreach (var q in World.Seals) if (!P.Visited.Contains(q.Id)) P.Visited.Add(q.Id); Snd.Play("quest"); }
        if (Do("Close them again", "Back to what the story has opened")) P.Visited.RemoveAll(v => v != "willow");
    }

    void Story(Profile P)
    {
        var q = P.TrackedQuest != null && Quests.ById.TryGetValue(P.TrackedQuest, out var t) ? t : null;
        Text.Draw(q != null ? $"Following: {q.Title}" : "No quest is being followed.", area.X, area.Y, Pal.Ink);
        Text.Draw($"{P.QuestsDone.Count} of {Quests.All.Count} quests done", area.Right(), area.Y, Pal.InkLight, 1, Align.Right);
        area.Y += 16;
        if (Do("Finish this quest", "Counts every goal as done. Then talk to whoever gave it.", false, q != null))
            Finish(P, q);
        if (Do("Finish & hand in", "And gives the rewards right away", false, q != null)) { Finish(P, q); S.CompleteQuest(q.Id); Next(P); }
        if (Do("Next chapter", "Skips one story quest", false, Quests.All.Any(x => x.Main && !P.QuestsDone.Contains(x.Id))))
        {
            var m = Quests.All.First(x => x.Main && !P.QuestsDone.Contains(x.Id));
            Skip(P, m); Next(P);
        }
        if (Do("Whole story", "Every story quest, with its rewards")) { foreach (var m in Quests.All.Where(x => x.Main && !P.QuestsDone.Contains(x.Id)).ToList()) Skip(P, m); Next(P); }
        if (Do("Take every quest")) foreach (var m in Quests.All.Where(S.QuestAvailable).ToList()) S.AcceptQuest(m.Id, true);
        if (Do("Start over", "Forgets every quest")) { P.QuestsDone.Clear(); P.Quests.Clear(); P.TrackedQuest = null; S.AcceptQuest("first_cast", true); S.ApplyWorldFlags(); }
    }

    void Skip(Profile P, QuestDef m) { if (!P.Quests.ContainsKey(m.Id)) P.Quests[m.Id] = new int[m.Objectives.Length]; Finish(P, m); S.CompleteQuest(m.Id); }
    static void Finish(Profile P, QuestDef q)
    {
        if (!P.Quests.TryGetValue(q.Id, out var a)) return;
        for (int i = 0; i < a.Length; i++)
        {
            var o = q.Objectives[i]; a[i] = o.Count;
            if (o.Type == "have_item") P.Items[o.Target] = Math.Max(o.Count, P.Item(o.Target));
            if (o.Type == "deliver") for (int k = 0; k < o.Count; k++) P.Bag.Add(new FishItem { Uid = P.NextUid++, Fid = o.Target, W = FishData.ById[o.Target].WMin, Value = 1, Day = P.Day });
        }
    }
    void Next(Profile P)
    {
        var next = Quests.All.FirstOrDefault(x => x.Main && S.QuestAvailable(x));
        if (next != null) S.AcceptQuest(next.Id, true);
        S.ApplyWorldFlags();
    }

    void Giants(Profile P)
    {
        Text.DrawWrapped("Takes you there in your boat. Cast right beside the shadow. A rod that's strong enough comes along.", area.X, area.Y, (int)area.Width, Pal.InkLight);
        area.Y += 26;
        foreach (var l in Session.Legends)
            if (Do(l.Fish.Name.Length > 17 ? l.Fish.Name.Replace("The ", "").Split(" the ")[0] : l.Fish.Name, $"{l.Near}, {l.Fish.WMax:0} kg{(S.LegendBeaten(l.Id) ? ", beaten" : "")}"))
            {
                if (!P.Visited.Contains(l.Seas)) P.Visited.Add(l.Seas);
                if (l.Needs != null && !P.QuestsDone.Contains(l.Needs)) P.QuestsDone.Add(l.Needs);
                P.Stats.Remove("rest_" + l.Id);
                var rod = Items.Rods.Where(x => x.MaxKg >= l.Fish.WMax).MinBy(x => x.MaxKg);
                if (S.Rod.MaxKg < l.Fish.WMax && rod != null) { if (!P.Rods.Contains(rod.Id)) P.Rods.Add(rod.Id); S.AddToHotbar("rod:" + rod.Id, true, true); }
                Close(); S.JumpTo(l.X + 4, l.Y + 72); return;
            }
        Gap();
        if (Do("Let them rest", "Forgets which ones you've beaten")) P.Flags.RemoveAll(f => f.StartsWith("legend_"));
    }
}

public sealed partial class Session
{
    /// <summary>Puts the player somewhere at sea, in their boat.</summary>
    public void JumpTo(float x, float y)
    {
        Fish.Cancel();
        P.InBoat = Boat.Occupied = true;
        Boat.X = Pl.X = x; Boat.Y = Pl.Y = y; Boat.Vx = Boat.Vy = 0; Boat.Heading = -MathF.PI / 2; Boat.Wake.Clear();
        CamX = x - Game.VW / 2f; CamY = y - Game.VH / 2f; camLead = Vector2.Zero;
        ClampCamera(); RememberPositions(); Parts.Clear(); Fade = 1;
    }

    // ------------------------------------------------------------------ records in the family
    List<(string name, Look look, Dictionary<string, float> records)> family;

    /// <summary>The best anyone has done at something: you, your other characters, and friends in the room. Less is better for races.</summary>
    public List<(string name, Look look, float v)> Best(string key, bool less)
    {
        family ??= Enumerable.Range(0, 3).Where(i => i != Slot && Slot >= 0).Select(i => Profile.Load(i)).Where(p => p != null).Select(p => (p.Name, p.Look, p.Records)).ToList();
        var all = family.Concat(Here.Select(f => (f.Name, f.Hello.Look, f.Hello.Records))).Append((P.Name, Pl.Look, P.Records))
            .Where(p => p.Item3 != null && p.Item3.TryGetValue(key, out float v) && v > 0).Select(p => (p.Item1, p.Item2, p.Item3[key]));
        return (less ? all.OrderBy(p => p.Item3) : all.OrderByDescending(p => p.Item3)).ToList();
    }
}

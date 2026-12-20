using System.Numerics;
using Raylib_cs;

namespace Driftwood;

public sealed class Toast
{
    public string Text;
    public Color Color;
    public float T;
    public string Icon;
}

public sealed class FloatText
{
    public string Text;
    public float X, Y, T;
    public Color Color;
}

public sealed class Hotspot
{
    public float X, Y, Ttl;
    public string Zone;
}

public sealed class Particle
{
    public float X, Y, Vx, Vy, Life, Max, G;
    public Color C;
    public int Size = 1;
    public string Kind;
}

/// <summary>One play session for one character: all gameplay state and rules.</summary>
public sealed partial class Session
{
    public readonly Profile P;
    public readonly int Slot;
    public readonly World W;
    public readonly Player Pl = new();
    public readonly Boat Boat = new();
    public readonly Fishing Fish;
    public Menu Menu;
    public CatchResult Result;
    public float ResultT;
    public float Time;
    public float CamX, CamY;
    public readonly List<Toast> Toasts = new();
    public readonly List<FloatText> Floats = new();
    public readonly List<Hotspot> Hotspots = new();
    public readonly List<Particle> Parts = new();
    public string Banner;
    public float BannerT;
    public Entity Target;
    public float Fade;
    public bool WantsQuit, WantsTitle;
    string lastRegion;
    float hotspotTimer = 3, autosave = 60, footT;
    public float Shake;
    public bool InBoat => P.InBoat;
    /// <summary>Where the player's feet are drawn: on the ground, in the air, or on the boat's bench.</summary>
    /// <summary>How far above the feet the top of the head is.</summary>
    public float Head => InBoat ? 23 : Pl.Swimming ? 18 : 33;
    public Vector2 Body => InBoat ? Boat.Seat(Time) : new Vector2(Pl.X, Pl.Y - Pl.Lift);

    public static readonly Dictionary<string, double> WeatherWeights = new() { ["clear"] = 48, ["cloudy"] = 24, ["rain"] = 20, ["fog"] = 6, ["starfall"] = 2 };
    public const float DayLength = 720f;

    /// <summary>Where a new character begins: on Willowmere's square.</summary>
    public static readonly Vector2 Start = World.Spot("willow", -1.5f, 6.4f);

    public Session(Profile p, int slot, World w, bool demo = false)
    {
        bool moved = false;
        P = p; Slot = slot; W = w;
        Pl.Look = p.Look;
        Fish = new Fishing(this);
        var dock = W.Docks[0];
        if (P.MapVersion < 3)
        {
            // the islands changed in map versions 2 and 3: start old saves safely in Willowmere
            P.MapVersion = 3;
            // older versions let anyone sail anywhere: islands reached without their part of the story close again
            foreach (var (isle, story) in new[] { ("coral", "reef_song"), ("frost", "frozen_glow"), ("ember", "ember_heart"), ("starfall", "the_lighthouse") })
                if (!P.QuestsDone.Contains(story) && !P.QuestsDone.Contains(World.SealById[isle].Opens)) P.Visited.Remove(isle);
            P.X = -1; P.InBoat = false;
        }
        if (P.MapVersion < 4)
        {
            // map version 4: every island grew and moved. Start at home, keep the chart of every place you've been,
            // swap an open treasure map for a fresh one, and time the races again on the new courses
            P.MapVersion = 4;
            P.X = -1; P.InBoat = false;
            if (P.Dig.Count > 0) P.Dig.Clear();
            foreach (var k in P.Records.Keys.Where(k => k.StartsWith("race_")).ToList())
            {
                var isle = k[5..]; float old = P.Records[k];
                P.Stats["medal_" + isle] = OldMedal(isle, old, P.Ghosts.GetValueOrDefault(isle)); P.Records.Remove(k);
            }
            P.Ghosts.Clear();
            moved = true;
        }
        LoadExplored();
        if (moved) foreach (var v in P.Visited) UncoverIsland(v);
        if (P.X < 0)
        {
            (P.X, P.Y) = (Start.X, Start.Y);
            P.BoatX = dock.Moor.X; P.BoatY = dock.Moor.Y; P.BoatVertical = dock.MoorVertical;
        }
        Pl.X = P.X; Pl.Y = P.Y;
        if (!P.InBoat && W.Collides(Pl.Feet(Pl.X, Pl.Y), true)) { Pl.X = Start.X; Pl.Y = Start.Y; }
        Boat.X = P.BoatX; Boat.Y = P.BoatY; Boat.Vertical = P.BoatVertical; Boat.Id = P.Boat;
        Boat.Occupied = P.InBoat;
        if (W.BoatBlocked(Boat.Hull(Boat.X, Boat.Y))) Unstick();
        if (P.InBoat) { Pl.X = Boat.X; Pl.Y = Boat.Y; }
        if (P.Bounties.Count < 3) for (int i = P.Bounties.Count; i < 3; i++) P.Bounties.Add(NewBounty());
        if (P.Quests.ContainsKey("fishing_derby") && !QuestComplete(Quests.ById["fishing_derby"])) P.Quests.Remove("fishing_derby");
        ValidateHotbar();
        SyncUnlocks();
        ApplyWorldFlags();
        LayCourses();
        PlaceLegends();
        StartWalking();
        foreach (var b in W.Balls) b.Reset();
        CamX = Pl.X - Game.VW / 2f; CamY = Pl.Y - Game.VH / 2f;
        lastRegion = W.RegionAt((int)(Pl.X / 16), (int)(Pl.Y / 16));
        if (!P.Flag("intro") && !demo)
        {
            P.SetFlag("intro");
            AcceptQuest("first_cast", silent: true);
            Menu = new DialogueMenu(this, "tobias", new[]
            {
                $"Welcome to Driftwood Isles, {P.Name}! I'm Old Tobias. Catch three fish, then find me on the dock.",
                "Stuck? There's a picture GUIDE. Press ESC to open it.",
            });
        }
    }

    public void ApplyWorldFlags()
    {
        foreach (var p in W.Props)
        {
            if (p.Kind == "chest") p.Tex = Art.T[ChestEmpty(p.Key) ? "chest_open" : p.Key == "driftwood" ? "mound" : "chest"];
            if (p.Kind == "altar")
            {
                p.LightList.Clear();
                if (AltarAwake) p.LightList.Add(new LightSpec { Dx = 13, Dy = 4, R = 40, C = new Color(170, 140, 255, 255) });
            }
            if (p.Kind == "gnome") p.Hidden = P.Flag(p.Key);
            if (p.Kind == "lighthouse")
            {
                bool lit = P.Flag("lighthouse_lit");
                p.Tex = Art.T[lit ? "lighthouse_lit" : "lighthouse"];
                p.LightList.Clear();
                if (lit) p.LightList.Add(new LightSpec { Dx = 17, Dy = 20, R = 70, C = new Color(255, 240, 180, 255) });
            }
        }
        ApplyQuestObjects();
        RefreshGeodes();
    }

    // ------------------------------------------------------------------ helpers
    public RodDef Rod => Items.RodById[P.Rod];
    public BaitDef Bait => P.Bait != null && P.Baits.TryGetValue(P.Bait, out var n) && n > 0 ? Items.BaitById[P.Bait] : null;
    public int BagCap => Items.BagSizes[P.BagLevel];
    public bool IsNight => P.Clock >= 20 || P.Clock < 6;
    public string Region => W.RegionAt((int)(Pl.X / 16), (int)(Pl.Y / 16));

    public void Toast(string text, Color? c = null, string icon = null)
    {
        Toasts.Add(new Toast { Text = text, Color = c ?? Pal.White, T = 3.4f, Icon = icon });
        if (Toasts.Count > 5) Toasts.RemoveAt(0);
    }

    public void FloatAt(string text, float x, float y, Color c) => Floats.Add(new FloatText { Text = text, X = x, Y = y, Color = c, T = 1.3f });

    public void Earn(long n, bool sound = true)
    {
        P.Coins += n;
        P.AddStat("earned", n);
        if (sound) Snd.Play("coin");
        FloatAt($"+{n}c", Pl.X, Pl.Y - 30, Pal.Gold);
    }

    public bool Spend(long n)
    {
        if (P.Coins < n) { Snd.Play("error"); Toast("Not enough coins!", Pal.Red); return false; }
        P.Coins -= n;
        Snd.Play("buy");
        return true;
    }

    public void SetWeather(string w, float hours = 0)
    {
        P.Weather = w;
        P.WeatherLeft = hours > 0 ? hours : Util.Rand(3, 7);
    }

    public void AddXp(int n)
    {
        P.Xp += n;
        while (P.Xp >= FishData.XpToNext(P.Level))
        {
            P.Xp -= FishData.XpToNext(P.Level);
            P.Level++;
            OnLevelUp();
        }
    }

    public void Burst(float x, float y, Color c, int n, float speed = 50)
    {
        for (int i = 0; i < n; i++)
        {
            float a = Util.Rand(0, MathF.PI * 2), s = Util.Rand(speed * 0.3f, speed);
            Parts.Add(new Particle { X = x, Y = y, Vx = MathF.Cos(a) * s, Vy = MathF.Sin(a) * s - 20, Life = Util.Rand(0.5f, 1f), Max = 1, G = 60, C = c, Kind = "spark" });
        }
    }

    static string Many(string name, int n) => n < 2 || name[^1] is 's' or 'p' or 'i' || name.EndsWith("Moss") || name.EndsWith("Bait") || name.EndsWith("Tea") || name.EndsWith("Coffee") || name.EndsWith("Squid") ? name
        : name.EndsWith("Fly") ? name[..^1] + "ies" : name + "s";

    /// <summary>Gives a reward string like "bait:worm:10", "rod:collector", "hat:frog", "item:luck_tea:2".</summary>
    public string GiveReward(string r)
    {
        var parts = r.Split(':');
        switch (parts[0])
        {
            case "bait":
            {
                int n = int.Parse(parts[2]);
                P.Baits[parts[1]] = (P.Baits.TryGetValue(parts[1], out var c) ? c : 0) + n;
                P.Bait ??= parts[1];
                return $"+{n} {Many(Items.BaitById[parts[1]].Name, n)}";
            }
            case "item":
            {
                int n = int.Parse(parts[2]);
                P.AddItem(parts[1], n);
                if (Items.ItemById[parts[1]].Kind != "key") AutoHotbar("item:" + parts[1]);
                return $"+{n} {Many(Items.ItemById[parts[1]].Name, n)}";
            }
            case "rod":
                if (!P.Rods.Contains(parts[1])) P.Rods.Add(parts[1]);
                AutoHotbar("rod:" + parts[1]);
                return $"New rod: {Items.RodById[parts[1]].Name}!";
            case "hat":
                if (!P.Hats.Contains(parts[1])) P.Hats.Add(parts[1]);
                return $"New hat: {Items.HatById[parts[1]].Name}! (Change it at your mirror)";
            case "outfit":
                if (!P.Hats.Contains("o:" + parts[1])) P.Hats.Add("o:" + parts[1]);
                return $"New outfit: {Items.OutfitById[parts[1]].Name}! (Wear it at your mirror)";
            case "bag":
                if (P.BagLevel < Items.BagSizes.Length - 1) P.BagLevel++;
                return $"Bigger bag! Holds {BagCap} fish.";
            case "boat":
                if (!P.Boats.Contains(parts[1])) P.Boats.Add(parts[1]);
                return $"New boat: {Items.BoatById[parts[1]].Name}!";
        }
        return r;
    }

    // ------------------------------------------------------------------ quests
    public bool QuestAvailable(QuestDef q) =>
        !P.Quests.ContainsKey(q.Id) && !P.QuestsDone.Contains(q.Id) && q.Requires.All(P.QuestsDone.Contains) && ShardsFound >= q.Shards;

    public void AcceptQuest(string id, bool silent = false)
    {
        var q = Quests.ById[id];
        if (P.Quests.ContainsKey(id) || P.QuestsDone.Contains(id)) return;
        P.Quests[id] = new int[q.Objectives.Length];
        if (q.Main || P.TrackedQuest == null) P.TrackedQuest = id;
        if (!silent) { Snd.Play("quest_new"); Toast("New quest: " + q.Title, Pal.Gold, "quest"); }
        foreach (var it in q.StartItems) Toast(GiveReward(it), Pal.Gold, "relic");
        foreach (var o in q.Objectives) if (o.Type == "legend") P.Stats.Remove("rest_" + o.Target);   // it comes back for the occasion
        if (q.Objectives.Any(o => o.Type == "derby")) StartDerby();
        ApplyQuestObjects();
        RefreshQuest(id);
    }

    public int ObjProgress(QuestDef q, int i)
    {
        var o = q.Objectives[i];
        if (o.Type == "have_item") return Math.Min(P.Item(o.Target), o.Count);
        if (o.Type == "deliver") return Math.Min(BagCount(o.Target), o.Count);
        if (o.Type == "find") return Math.Min(FoundCount(o.Target), o.Count);
        if (o.Type == "derby" && DerbyOn) return Math.Min((int)DerbyKg, o.Count);
        return P.Quests.TryGetValue(q.Id, out var arr) ? Math.Min(arr[i], o.Count) : 0;
    }

    public bool QuestComplete(QuestDef q)
    {
        for (int i = 0; i < q.Objectives.Length; i++) if (ObjProgress(q, i) < q.Objectives[i].Count) return false;
        return true;
    }

    void RefreshQuest(string id)
    {
        var q = Quests.ById[id];
        if (QuestComplete(q) && !P.Flag("ready_" + id))
        {
            P.SetFlag("ready_" + id);
            if (q.Objectives.All(o => o.Type != "talk"))
                Snd.Play("quest_new");
        }
    }

    public void QuestEvent(string type, string target = null, int amount = 1, string zone = null, bool night = false, float kg = 0, string mut = null, string rarity = null)
    {
        foreach (var kv in P.Quests.ToList())
        {
            var q = Quests.ById[kv.Key];
            for (int i = 0; i < q.Objectives.Length; i++)
            {
                var o = q.Objectives[i];
                bool hit = o.Type switch
                {
                    "catch_any" => type == "catch",
                    "catch_species" => type == "catch" && target == o.Target,
                    "catch_zone" => type == "catch" && zone == o.Target,
                    "catch_night_zone" => type == "catch" && zone == o.Target && night,
                    "catch_heavy" => type == "catch" && kg >= o.Count,
                    "sell_coins" => type == "sell",
                    "buy_rod" => type == "buy_rod",
                    "talk" => type == "talk" && target == o.Target,
                    "enchant" => type == "enchant",
                    "dig" => type == "dig", "firework" => type == "firework", "legend" => type == "legend" && target == o.Target,
                    "catch_mutation" => type == "catch" && mut != null,
                    "catch_rarity" => type == "catch" && rarity != null && Array.IndexOf(FishData.Rarities, rarity) >= Array.IndexOf(FishData.Rarities, o.Target),
                    _ => false,
                };
                if (!hit) continue;
                if (o.Type == "catch_heavy") kv.Value[i] = o.Count;
                else if (o.Type == "sell_coins") kv.Value[i] += amount;
                else kv.Value[i] += 1;
            }
            RefreshQuest(kv.Key);
        }
    }

    /// <summary>Completes a quest and gives its rewards. Returns reward lines.</summary>
    public List<string> CompleteQuest(string id)
    {
        var q = Quests.ById[id];
        var lines = new List<string>();
        if (q.Objectives.Any(o => o.Type == "have_item")) foreach (var o in q.Objectives.Where(o => o.Type == "have_item")) P.AddItem(o.Target, -o.Count);
        foreach (var o in q.Objectives.Where(o => o.Type == "deliver"))
            foreach (var f in P.Bag.Where(f => f.Fid == o.Target).OrderBy(f => f.Fav).ThenBy(f => f.Value).Take(o.Count).ToList()) P.Bag.Remove(f);
        ValidateHotbar();
        P.Quests.Remove(id);
        bool altarWasAwake = AltarAwake;
        P.QuestsDone.Add(id);
        if (AltarAwake && !altarWasAwake)
        {
            ApplyWorldFlags();
            Toast("The old altar begins to hum...", Pal.Hex("c8b0ff"), "relic");
        }
        if (q.Coins > 0) { P.Coins += q.Coins; lines.Add($"+{q.Coins} coins"); }
        if (q.Xp > 0) lines.Add($"+{q.Xp} XP");
        foreach (var it in q.Items) lines.Add(GiveReward(it));
        AddXp(q.Xp);
        Snd.Play("quest");
        ;
        Burst(Pl.X, Pl.Y - 12, Pal.Gold, 20);
        if (P.TrackedQuest == id) P.TrackedQuest = P.Quests.Keys.FirstOrDefault(k => Quests.ById[k].Main) ?? P.Quests.Keys.FirstOrDefault();
        if (id == "the_lighthouse")
        {
            P.SetFlag("lighthouse_lit");
            ApplyWorldFlags();
            Snd.Play("bell");
        }
        if (id == "starfall") P.SetFlag("ending");
        if (id == "mother_tides") { P.SetFlag("true_ending"); Snd.Play("bell"); }
        QueueReveals(id);
        return lines;
    }

    /// <summary>What the HUD tracker shows.</summary>
    public (string title, string line, bool ready) Tracker()
    {
        string id = P.TrackedQuest;
        if (id != null && P.Quests.ContainsKey(id))
        {
            var q = Quests.ById[id];
            if (QuestComplete(q)) return (q.Title, $"Return to {Npcs.Name(q.Giver)}", true);
            for (int i = 0; i < q.Objectives.Length; i++)
            {
                var o = q.Objectives[i];
                int have = ObjProgress(q, i);
                if (have < o.Count)
                {
                    string prog = o.Count > 1 && o.Type != "catch_heavy" ? $" ({have}/{o.Count})" : "";
                    return (q.Title, Quests.ObjectiveText(o) + prog, false);
                }
            }
        }
        var next = Quests.All.FirstOrDefault(q => q.Main && QuestAvailable(q));
        if (next != null) return ("Next", $"Talk to {Npcs.Name(next.Giver)}", false);
        return (null, null, false);
    }

    // ------------------------------------------------------------------ bounties
    public Bounty NewBounty()
    {
        var zones = new List<string> { "pond", "coast", "ocean" };
        if (P.Visited.Contains("marsh")) zones.Add("marsh");
        if (P.Visited.Contains("coral")) zones.Add("reef");
        if (P.Visited.Contains("lantern")) zones.Add("lotus");
        if (P.Visited.Contains("frost") && Rod.MaxKg >= 30) zones.Add("frost");
        if (P.Visited.Contains("hollow")) zones.Add("ghost");
        if (P.Visited.Contains("ember") && P.Rods.Any(r => Items.RodById[r].Heatproof)) zones.Add("lava");
        if (P.Visited.Contains("thalassa")) zones.Add("ruins");
        if (zones.Count > 5) zones.RemoveRange(0, zones.Count - 5);     // ask for what's at your level
        var allowed = new HashSet<string> { "Common", "Uncommon" };
        if (P.Level >= 4) allowed.Add("Rare");
        if (P.Level >= 15) allowed.Add("Epic");
        var taken = P.Bounties.Select(b => b.Fid).ToHashSet();
        var cands = zones.SelectMany(z => FishData.ByZone[z]).Where(f => allowed.Contains(f.Rarity) && !taken.Contains(f.Id)
            && f.Weather == "" && f.WMin < Math.Max(8, Rod.MaxKg * 0.6f)).ToList();
        if (cands.Count == 0) cands = FishData.ByZone["pond"];
        var fdef = Util.Pick(cands);
        int need = fdef.Rarity switch { "Common" => Util.RandI(2, 4), "Uncommon" => Util.RandI(1, 2), _ => 1 };
        return new Bounty { Fid = fdef.Id, Need = need, Reward = (int)(fdef.Value * need * 2.2f + 25), Xp = FishData.RarityXp[fdef.Rarity] * need * 2 };
    }

    // ------------------------------------------------------------------ bestiary
    public int Species => P.Journal.Count;

    public bool ZoneComplete(string zone) => FishData.ByZone[zone].All(f => P.Journal.ContainsKey(f.Id));

    public float MasteryLuck(string zone) => zone != null && FishData.ByZone.ContainsKey(zone) && ZoneComplete(zone) ? 0.25f : 0f;

    public bool RewardReady(Reward r) => !P.Claimed.Contains(r.Id) && (r.Zone != null ? ZoneComplete(r.Zone) : Species >= r.Species);

    public void ClaimReward(Reward r)
    {
        if (!RewardReady(r)) return;
        P.Claimed.Add(r.Id);
        P.Coins += r.Coins;
        string txt = GiveReward(r.Item);
        Snd.Play("chest");
        Toast($"{r.Title}: +{r.Coins}c, {txt}", Pal.Gold, "trophy");
    }

    public int RewardsReady => Items.BestiaryRewards.Count(RewardReady);

    // ------------------------------------------------------------------ catching
    public void OnCatch(CatchResult c)
    {
        var f = FishData.ById[c.Item.Fid];
        bool isNew = !P.Journal.ContainsKey(f.Id);
        int speciesBefore = Species;
        bool zoneWasDone = !f.Junk && ZoneComplete(f.Zone);
        if (isNew) P.Journal[f.Id] = new JournalEntry { Count = 1, Best = c.Item.W };
        else
        {
            var j = P.Journal[f.Id];
            j.Count++;
            if (c.Item.W > j.Best) { j.Best = c.Item.W; c.Record = true; }
        }
        if (c.Item.Mut != null && !P.Journal[f.Id].Muts.Contains(c.Item.Mut)) P.Journal[f.Id].Muts.Add(c.Item.Mut);
        c.New = isNew;
        int xp = (int)(FishData.RarityXp[f.Rarity] * (c.Item.Mut != null ? 1.5f : 1f) * (isNew ? 2 : 1) * (Rod.Id == "collector" && isNew ? 1.5f : 1) * (Enchant?.Xp ?? 1f));
        c.Xp = xp;
        c.Item.Uid = P.NextUid++;
        c.Item.Day = P.Day;
        if (P.Bag.Count < BagCap) { P.Bag.Add(c.Item); c.Kept = true; }
        else { c.Kept = false; }
        Streak = f.Junk ? Streak : Streak + 1;
        if (Rod.Ability == "Full Bloom" && Streak > 1 && !f.Junk) c.Note2 = $"In bloom: {Streak} in a row, +{Math.Min(10, Streak - 1) * 6}%";
        if (Rod.Ability == "Echo" && !f.Junk && f.Zone != "legend" && P.Bag.Count < BagCap && Util.Chance(0.2))
        {
            P.Bag.Add(new FishItem { Uid = P.NextUid++, Fid = c.Item.Fid, W = c.Item.W, Mut = c.Item.Mut, Value = c.Item.Value, Day = P.Day });
            c.Note2 = "An echo! You caught it twice."; Snd.Play("sparkle");
            Toast("Echo! The Phantom Rod caught it twice.", Pal.Hex("a0e0e0"), "sparkle"); Burst(Pl.X, Pl.Y - 20, Pal.Hex("a0f0f0"), 16, 50);
        }
        if (Rod.Ability == "Spore Cloud") Spores = true;
        if (Rod.Ability == "Lucky Seven" && !f.Junk && f.Zone != "legend")
        {
            P.AddStat("sevens"); long left = 7 - P.Stat("sevens") % 7;
            if (left == 7) { c.Item.Value *= 3; c.Note2 = "LUCKY SEVEN! Worth triple."; Snd.Play("tada", 1.2f, 0.6f); Burst(Pl.X, Pl.Y - 20, Pal.Hex("ff70c0"), 24, 80); }
            else if (left <= 2) c.Note2 = left == 1 ? "The next one is worth triple!" : "Two more until the jackpot...";
        }
        FishUpCrate(c, f);
        // bait is consumed on a catch
        var b = Bait;
        if (b != null)
        {
            P.Baits[b.Id]--;
            if (P.Baits[b.Id] <= 0)
            {
                P.Baits.Remove(b.Id);
                P.Bait = P.Baits.Keys.FirstOrDefault();
                Toast($"Out of {b.Name}!", Pal.Paper, "worm");
            }
        }
        foreach (var bt in P.Bounties)
            if (bt.Fid == f.Id && bt.Have < bt.Need)
            {
                bt.Have++;
                if (bt.Have == bt.Need) Toast("Order ready for Tobias!", Pal.Green, "check");
            }
        QuestEvent("catch", f.Id, 1, c.Zone, IsNight, c.Item.W, c.Item.Mut, f.Rarity);
        DerbyCatch(c.Item.W);
        if (f.Id == "treasure_chest" && AltarAwake && Util.Chance(0.35)) { GiveReward("item:relic:1"); c.Note2 = "There's an Enchantment Stone inside!"; }
        P.AddStat("caught");
        if (!f.Junk && Array.IndexOf(FishData.Rarities, f.Rarity) >= 2) P.AddStat("rares");
        if (!f.Junk) PractiseRod();
        // the Stormcaller: 20 good catches out in thunderstorms (they only come on some rainy days)
        if (Stormy && !f.Junk && f.Rarity != "Common" && !P.Rods.Contains("storm"))
        {
            P.AddStat("storm_catches");
            long n = P.Stat("storm_catches");
            if (n >= StormNeed) { GiveReward("rod:storm"); Lightning = 1; Snd.Play("thunder"); Snd.Play("chest"); Toast("Lightning strikes your bag. It left you a ROD!", Pal.Gold, "rod"); }
            else if (n % 5 == 0 || n == 1) Toast($"The storm is watching... {n}/{StormNeed}", Pal.Paper, "rain");
        }
        if (f.Zone == "legend") LegendWon(c);
        Tell($"c|{c.Item.Fid}|{c.Item.W:0.##}|{c.Item.Mut}|{(DerbyOn ? DerbyKg : 0):0.0}");
        if (Rod.Ability == "Gnome Gift" && Util.Chance(0.15))
        {
            int tip = Util.RandI(10, 40) + (int)(c.Item.Value * 0.3f);
            P.Coins += tip;
            c.Note2 = $"A gnome tipped you {tip}c!";
            Snd.Play("gnome");
        }
        Result = c;
        ResultT = 0;
        bool epicTier = f.Rarity is "Legendary" or "Mythic" or "Exotic" or "Secret";
        if (f.Zone == "legend") { }     // it has had its own fanfare
        else Snd.Play(epicTier ? "catch_legend" : f.Rarity is "Rare" or "Epic" || c.Item.Mut != null ? "catch_rare" : "catch");
        if (epicTier) { Shake = 0.4f; Burst(Pl.X, Pl.Y - 14, Pal.Rarity(f.Rarity), 30, 80); }
        if (f.Rarity is "Mythic" or "Exotic" or "Secret")
        {
            Banner = $"{f.Rarity.ToUpper()} CATCH!";
            BannerT = 3.2f;
            Shake = 0.7f;
            Burst(Pl.X, Pl.Y - 14, Color.White, 40, 120);
        }
        AddXp(xp);
        if (!f.Junk && !zoneWasDone && ZoneComplete(f.Zone))
            Toast($"{FishData.ZoneById[f.Zone].Name} complete!", Pal.Gold, "trophy");
        foreach (var r in Items.BestiaryRewards)
            if (r.Species > 0 && speciesBefore < r.Species && Species >= r.Species)
                Toast($"{r.Species} species!", Pal.Gold, "trophy");
    }

    public string OpenBottle(FishItem it)
    {
        P.Bag.Remove(it);
        var r = new Random(it.Uid * 31 + 7);
        int roll = r.Next(11);
        Snd.Play("page");
        switch (roll)
        {
            case 8 or 9 or 10: GiveReward("item:treasure_map:1"); return "Inside: a torn TREASURE MAP! Use it from your bag to see where to dig.";
            case 0: GiveReward("bait:mystery:3"); return "Inside: a pouch of strange bait! (+3 Mystery Bait)";
            case 1: P.Coins += 150; return "Inside: a note and 150 coins. 'For whoever finds this. Buy yourself a nice rod!'";
            case 2: return "'Six little red hats, all hiding from their king. Look behind things. They always hide behind things.'";
            case 3: return "'Day 41 at sea. I swear I heard quacking, far from any shore. It only answers after dark, and only if you keep talking.'";
            case 4: return "'The fish in the trench only listen to the strongest rods. Bring 3000 kilos of courage.'";
            case 5: GiveReward("item:luck_tea:1"); return "Inside: a tea bag! (+1 Lucky Tea) 'Brewed for luck.'";
            case 6: return "'Behind the pines of Frostpine, something golden is buried. Worms love gold.'";
            default: P.Coins += 60; return "Inside: a drawing of a smiling fish and 60 coins.";
        }
    }

    // ------------------------------------------------------------------ save
    public void Save()
    {
        if (Slot < 0) return;
        P.X = Pl.X; P.Y = Pl.Y;
        P.BoatX = Boat.X; P.BoatY = Boat.Y; P.BoatVertical = Boat.Vertical;
        P.Look = Pl.Look;
        SaveExplored();
        var reg = Region;
        if (World.RegionNames.TryGetValue(reg ?? "", out var nm)) P.LastIsland = nm;
        try { P.Save(Slot); Cloud.Saved(Slot, false); } catch { }
    }
}

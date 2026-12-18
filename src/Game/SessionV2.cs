using System.Numerics;
using Raylib_cs;

namespace Driftwood;

/// <summary>Hotbar, items, enchanting, the fishing derby and interactive quest objects.</summary>
public sealed partial class Session
{
    // ------------------------------------------------------------------ hotbar
    public string SelEntry => P.Hotbar[P.HotbarSel] ?? "";
    public bool RodSelected => SelEntry.StartsWith("rod:");

    public FishItem HeldFish
    {
        get
        {
            var e = SelEntry;
            if (!e.StartsWith("fish:") || !int.TryParse(e[5..], out int uid)) return null;
            return P.Bag.FirstOrDefault(f => f.Uid == uid);
        }
    }

    public void ValidateHotbar()
    {
        for (int i = 0; i < P.Hotbar.Count; i++)
        {
            var e = P.Hotbar[i] ?? "";
            bool ok = e == ""
                || (e.StartsWith("rod:") && P.Rods.Contains(e[4..]))
                || (e.StartsWith("fish:") && int.TryParse(e[5..], out int uid) && P.Bag.Any(f => f.Uid == uid))
                || (e.StartsWith("item:") && P.Item(e[5..]) > 0)
                || e is "menu:bag" or "menu:bestiary" or "menu:map" or "menu:quests";
            if (!ok) P.Hotbar[i] = "";
        }
        if (!P.Hotbar.Any(h => h.StartsWith("rod:")))
        {
            int empty = P.Hotbar.IndexOf("");
            P.Hotbar[empty >= 0 ? empty : 0] = "rod:" + P.Rod;
        }
        if (RodSelected) P.Rod = SelEntry[4..];
    }

    public void SelectSlot(int i)
    {
        if (i < 0 || i >= P.Hotbar.Count) return;
        if (Fish.State == "reel") return;
        if (P.Hotbar[i].StartsWith("menu:")) { OpenMenuEntry(P.Hotbar[i]); return; }   // menus open, selection stays
        if (Fish.Busy) Fish.Cancel();
        P.HotbarSel = i;
        var e = SelEntry;
        if (e.StartsWith("rod:")) P.Rod = e[4..];
        Snd.Play("equip", 1f + i * 0.03f);
    }

    public void OpenMenuEntry(string e)
    {
        if (Fish.Busy) Fish.Cancel();
        Open(e switch { "menu:bag" => new BagMenu(this), "menu:bestiary" => new BestiaryMenu(this), "menu:map" => new MapMenu(this), _ => new QuestMenu(this) });
    }

    /// <summary>Puts an entry in the hotbar (first empty slot, or the selected non-rod slot) and selects it.</summary>
    public bool AddToHotbar(string entry, bool select = true, bool quiet = false)
    {
        int idx = P.Hotbar.IndexOf(entry);
        if (idx < 0) idx = P.Hotbar.IndexOf("");
        if (idx < 0)
        {
            // no room: a new rod takes the place of the one you were using
            if (entry.StartsWith("rod:") && select && P.Hotbar.IndexOf("rod:" + P.Rod) is >= 0 and var old) { P.Hotbar[old] = entry; SelectSlot(old); return true; }
            if (quiet) return false;
            idx = P.HotbarSel;
            if (P.Hotbar[idx].StartsWith("rod:") && P.Hotbar.Count(h => h.StartsWith("rod:")) == 1) idx = P.Hotbar.Count - 1;
        }
        P.Hotbar[idx] = entry;
        if (select) SelectSlot(idx);
        if (!quiet) Snd.Play("equip");
        return true;
    }

    /// <summary>Takes an entry out of the hotbar (you still own it). One rod always has to stay.</summary>
    public bool RemoveFromHotbar(string entry)
    {
        int idx = string.IsNullOrEmpty(entry) ? -1 : P.Hotbar.IndexOf(entry);
        if (idx < 0) return false;
        if (!CanRemoveFromHotbar(entry)) { Snd.Play("error"); Toast("Keep at least one rod in your hotbar!", Pal.Red, "rod"); return false; }
        if (Fish.Busy && idx == P.HotbarSel) Fish.Cancel();
        P.Hotbar[idx] = "";
        if (entry == "rod:" + P.Rod)
        {
            // the equipped rod was put away: pick up another one
            int other = P.Hotbar.FindIndex(h => h.StartsWith("rod:"));
            if (idx == P.HotbarSel) P.HotbarSel = other;
            P.Rod = P.Hotbar[other][4..];
        }
        Snd.Play("close");
        return true;
    }

    public bool CanRemoveFromHotbar(string entry) => !entry.StartsWith("rod:") || P.Hotbar.Count(h => h.StartsWith("rod:")) > 1;

    /// <summary>Swaps two hotbar slots. The selected item stays selected, wherever it ends up.</summary>
    public void SwapHotbar(int a, int b)
    {
        if (a == b || a < 0 || b < 0 || a >= P.Hotbar.Count || b >= P.Hotbar.Count) return;
        (P.Hotbar[a], P.Hotbar[b]) = (P.Hotbar[b], P.Hotbar[a]);
        if (P.HotbarSel == a) P.HotbarSel = b;
        else if (P.HotbarSel == b) P.HotbarSel = a;
        Snd.Play("equip", 1f + b * 0.03f);
    }

    public void AutoHotbar(string entry)
    {
        if (P.Hotbar.Contains(entry)) return;
        int idx = P.Hotbar.IndexOf("");
        if (idx >= 0) P.Hotbar[idx] = entry;
    }

    /// <summary>SPACE with a non-rod slot selected.</summary>
    public void UseSelected()
    {
        var e = SelEntry;
        if (e == "") return;   // empty hand: nothing happens
        var held = HeldFish;
        if (held != null)
        {
            Learn("bonk");
            Bonk(held);
            return;
        }
        if (e.StartsWith("item:") && UseItem(e[5..])) Learn("use");
    }

    public bool UseItem(string id)
    {
        var it = Items.ItemById[id];
        if (P.Item(id) <= 0) return false;
        switch (it.Kind)
        {
            case "charm":
                if (it.Weather == "starfall" && !IsNight) { Snd.Play("error"); Toast("Stars only fall at night!", Pal.Red); return false; }
                if (P.Weather == it.Weather) { Snd.Play("error"); Toast("The weather is already like that!", Pal.Red); return false; }
                SetWeather(it.Weather, 4);
                Tell("W|" + it.Weather);
                Snd.Play("charm");
                Burst(Pl.X, Pl.Y - 20, Pal.Hex("c8c0ff"), 24, 60);
                Feel("wow");
                break;
            case "potion":
                if (id == "luck_tea") { P.LuckHours += it.Hours; Toast("Lucky Tea: +50% luck!", Pal.Gold, "tea"); }
                else if (id == "giant_brew") { P.GiantHours += it.Hours; Toast("Giant's Brew: fish are 40% heavier!", Pal.Gold, "brew"); }
                else if (id == "gold_brew") { P.GoldHours += it.Hours; Toast("Midas Brew: fish are worth 25% more!", Pal.Gold, "goldbrew"); }
                else if (id == "smoothie") { P.JuiceHours += it.Hours; Toast("Sunrise Smoothie: bites 25% faster!", Pal.Gold, "smoothie"); }
                else { P.CoffeeHours += it.Hours; Toast("Sea Salt Coffee: zoom!", Pal.Gold, "coffee"); }
                Snd.Play("drink");
                break;
            case "crate":
                Open(new CrateMenu(this, id[6..]));
                break;
            case "fun":
                if (!LaunchFirework()) return false;
                QuestEvent("firework");
                break;
            case "map":
                Open(new TreasureMenu(this));
                return false;
            case "relic":
                if (NearAltar()) { TouchAltar(); return false; }
                Snd.Play("error");
                Toast("Take it to the altar in Willowmere.", Pal.Paper, "relic");
                return false;
            default:
                Toast(it.Desc, Pal.Paper, it.Icon);
                return false;
        }
        P.AddItem(id, -1);
        ValidateHotbar();
        return true;
    }

    // ------------------------------------------------------------------ enchanting
    public EnchantDef Enchant => P.Enchants.TryGetValue(P.Rod, out var e) && Items.EnchantById.TryGetValue(e, out var d) ? d : null;
    public float MaxKg => Rod.MaxKg * (Enchant?.MaxKgMult ?? 1f) * (1 + Perk("muscle")) * (1 + RodStars * 0.06f);

    // Enchanting is a mid-to-late game thing: the altar sleeps until 3 of the 4 Lens Shards are found.
    public const int AltarShards = 3;
    static readonly string[] ShardQuests = { "marsh_light", "reef_song", "frozen_glow", "ember_heart" };
    public int ShardsFound => ShardQuests.Count(P.QuestsDone.Contains);
    /// <summary>Saves that enchanted a rod (or started the enchanting quest) before this rule keep their altar.</summary>
    public bool AltarAwake => ShardsFound >= AltarShards || P.Enchants.Count > 0 || P.Quests.ContainsKey("rod_whisperer") || P.QuestsDone.Contains("rod_whisperer");

    void TouchAltar()
    {
        if (!AltarAwake)
            Open(new DialogueMenu(this, null, new[]
            {
                "An ancient altar, cold and silent. Four hollows are carved into it, each shaped like a shard of glass.",
                $"It seems to be asleep. Maybe the light of the Lens Shards could wake it... ({ShardsFound}/{AltarShards} shards found)",
            }, "Sleeping Altar"));
        else if (P.Item("relic") > 0) Open(new EnchantMenu(this));
        else
            Open(new DialogueMenu(this, null, new[]
            {
                "The Enchanting Altar is awake. Its crystal hums softly.",
                "Bring an Enchantment Stone here to give your equipped rod a random enchantment.",
                "Stones come from late quests, sunken treasure chests, Orla, and a strange merchant who sells by moonlight.",
            }, "Enchanting Altar"));
    }

    public bool NearAltar()
    {
        var a = W.Props.FirstOrDefault(p => p.Kind == "altar");
        return a != null && Vector2.Distance(new Vector2(a.X, a.Y), new Vector2(Pl.X, Pl.Y)) < 46 && !InBoat;
    }

    public EnchantDef RollEnchant()
    {
        P.AddItem("relic", -1);
        var cur = Enchant;
        var pool = Items.Enchants.Where(e => e != cur).ToList();
        var e = Util.Weighted(pool, pool.Select(x => x.Weight).ToList());
        P.Enchants[P.Rod] = e.Id;
        P.AddStat("enchants");
        QuestEvent("enchant");
        ValidateHotbar();
        return e;
    }

    // ------------------------------------------------------------------ derby
    public float DerbyT, DerbyKg;
    public bool DerbyOn => DerbyT > 0;
    const float DerbyLength = 180;

    /// <summary>Kilos for bronze, silver and gold once the derby is open to everyone.</summary>
    public static readonly int[] DerbyMedals = { 12, 40, 120 };
    bool derbyFree;
    public float DerbyGoal => !derbyFree ? DerbyMedals[0] : DerbyMedals.FirstOrDefault(m => DerbyKg < m, DerbyMedals[2]);
    public static int DerbyMedal(float kg) => DerbyMedals.Count(m => kg >= m);

    public void StartDerby(bool free = false, bool tell = true)
    {
        if (free && tell) { Tell("d"); foreach (var f in Friends.Values) f.DerbyKg = 0; }
        derbyFree = free;
        DerbyT = DerbyLength;
        DerbyKg = 0;
        Snd.Play("bell");
        Toast("GO!", Pal.Gold, "clock");
    }

    void UpdateDerby(float dt)
    {
        if (!DerbyOn) return;
        if (!derbyFree && !P.Quests.ContainsKey("fishing_derby")) { DerbyT = 0; return; }
        DerbyT -= dt;
        if (derbyFree && DerbyT <= 0) { EndDerby(); return; }
        if (DerbyT <= 0)
        {
            DerbyT = 0;
            P.Quests.Remove("fishing_derby");
            P.Flags.Remove("ready_fishing_derby");
            Snd.Play("escape");
            Toast($"{DerbyKg:0.0} kg... so close!", Pal.Red, "clock");
        }
    }

    /// <summary>Time's up: a medal for the haul, and its prize the first time (a smaller one after that).</summary>
    void EndDerby()
    {
        DerbyT = 0;
        TellDerbyEnd();
        int had = DerbyMedal(Record("derby")), got = DerbyMedal(DerbyKg);
        bool best = DerbyKg > Record("derby");
        if (best) SetRecord("derby", MathF.Round(DerbyKg * 10) / 10);
        int coins = got == 0 ? 0 : got > had ? new[] { 0, 200, 900, 4000 }[got] : 60 * got;
        Snd.Play(got > 0 ? "tada" : "whistle");
        if (coins > 0) { Earn(coins); AddXp(40 * got); }
        Toast($"{DerbyKg:0.0} kg" + (got > 0 ? "   " + new[] { "", "Bronze!", "Silver!", "Gold!" }[got] : ""), Pal.Gold, got > 0 ? "trophy" : "clock");
    }

    void DerbyCatch(float kg)
    {
        if (DerbyOn && derbyFree) { DerbyKg += kg; FloatAt($"+{kg:0.0} kg", Pl.X, Pl.Y - 46, Pal.Gold); return; }
        if (!DerbyOn || !P.Quests.TryGetValue("fishing_derby", out var arr)) return;
        DerbyKg += kg;
        int goal = Quests.ById["fishing_derby"].Objectives[0].Count;
        FloatAt($"Derby: {DerbyKg:0.0}/{goal} kg", Pl.X, Pl.Y - 46, Pal.Gold);
        if (DerbyKg >= goal)
        {
            arr[0] = goal;
            DerbyT = 0;
            Snd.Play("quest");
            RefreshQuest("fishing_derby");
            SetRecord("derby", Math.Max(Record("derby"), MathF.Round(DerbyKg * 10) / 10));
        }
    }

    // ------------------------------------------------------------------ quest objects
    public int FoundCount(string group) => P.Flags.Count(f => f.StartsWith("found_" + group));
    public int BagCount(string fid) => P.Bag.Count(f => f.Fid == fid);

    void InteractQuestObject(Prop p)
    {
        string group = p.Key.Split('#')[0], flag = "found_" + p.Key;
        var h = Hunt.All[group];
        if (P.Flag(flag)) { Toast(h.Already, Pal.Paper); return; }
        if (!P.Quests.ContainsKey(h.Quest)) { Open(new DialogueMenu(this, null, new[] { h.Idle }, h.Title)); return; }
        if (h.Night && !IsNight) { Snd.Play("error"); Toast(h.NightMsg, Pal.Paper, "moon"); return; }
        int n = FoundCount(group), need = Quests.ById[h.Quest].Objectives.First(o => o.Type == "find").Count;
        P.SetFlag(flag);
        ApplyWorldFlags();
        Snd.Play(h.Sound);
        Burst(p.X, p.Y - 10, Pal.Hex(h.Color), 18);
        Toast(h.Found[Math.Min(n, h.Found.Length - 1)] + (need > 1 ? $" ({n + 1}/{need})" : ""), Pal.Gold, h.Icon);
        RefreshQuest(h.Quest);
    }

    public void ApplyQuestObjects()
    {
        foreach (var p in W.Props)
        {
            if (p.Kind != "questobj") continue;
            string group = p.Key.Split('#')[0];
            bool found = P.Flag("found_" + p.Key);
            switch (group)
            {
                case "necklace":
                    p.Hidden = found || !P.Quests.ContainsKey("lost_necklace");
                    break;
                case "marsh_lamp":
                    p.Tex = Art.T[found ? "lamp_on" : "lamp_off"];
                    p.LightList.Clear();
                    if (found) p.LightList.Add(new LightSpec { Dx = 5, Dy = 4, R = 44, C = new Color(120, 255, 190, 255) });
                    break;
                case "log_page":
                    p.Hidden = found || !P.Quests.ContainsKey("last_voyage");
                    break;
                case "spirit_lantern":
                    p.LightList.Clear();
                    if (found) p.LightList.Add(new LightSpec { Dx = 9, Dy = 12, R = 56, C = new Color(255, 176, 96, 255), Flicker = true });
                    break;
                case "tide_rune":
                    p.Tex = Art.T[found ? "tide_rune_on" : "tide_rune"];
                    p.LightList.Clear();
                    if (found) p.LightList.Add(new LightSpec { Dx = 8, Dy = 8, R = 46, C = new Color(112, 230, 255, 255) });
                    break;
                case "star_stone":
                    p.Tex = Art.T[found ? "star_stone_on" : "star_stone"];
                    p.LightList.Clear();
                    if (found) p.LightList.Add(new LightSpec { Dx = 7, Dy = 6, R = 30, C = new Color(200, 190, 255, 255) });
                    break;
            }
        }
    }
}

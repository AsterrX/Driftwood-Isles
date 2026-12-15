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
            if (quiet) return false;
            idx = P.HotbarSel;
            if (P.Hotbar[idx].StartsWith("rod:") && P.Hotbar.Count(h => h.StartsWith("rod:")) == 1) idx = P.Hotbar.Count - 1;
        }
        P.Hotbar[idx] = entry;
        if (select) SelectSlot(idx);
        if (!quiet) Toast($"Added to hotbar slot {idx + 1}.", Pal.Paper, "check");
        return true;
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
            var f = FishData.ById[held.Fid];
            FloatAt($"{(held.Mut != null ? held.Mut + " " : "")}{f.Name}!", Pl.X, Pl.Y - 44, Pal.Rarity(f.Rarity));
            Burst(Pl.X, Pl.Y - 30, Pal.Rarity(f.Rarity), 10, 40);
            Snd.Play("sparkle");
            return;
        }
        if (e.StartsWith("item:")) UseItem(e[5..]);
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
                Snd.Play("charm");
                Burst(Pl.X, Pl.Y - 20, Pal.Hex("c8c0ff"), 24, 60);
                Toast(it.Name + " used!", Pal.Gold, it.Icon);
                break;
            case "potion":
                if (id == "luck_tea") { P.LuckHours += it.Hours; Toast("Lucky Tea: +50% luck!", Pal.Gold, "tea"); }
                else { P.CoffeeHours += it.Hours; Toast("Sea Salt Coffee: zoom!", Pal.Gold, "coffee"); }
                Snd.Play("drink");
                break;
            case "relic":
                if (NearAltar()) { Open(new EnchantMenu(this)); return false; }
                Snd.Play("error");
                Toast("Hold the relic near the Enchanting Altar (north of the Lily Pond) and press E.", Pal.Paper, "relic");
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
    public float MaxKg => Rod.MaxKg * (Enchant?.MaxKgMult ?? 1f);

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

    void StartDerby()
    {
        DerbyT = DerbyLength;
        DerbyKg = 0;
        Snd.Play("bell");
        Toast("The Fishing Derby has begun! 3 minutes!", Pal.Gold, "clock");
    }

    void UpdateDerby(float dt)
    {
        if (!DerbyOn) return;
        if (!P.Quests.ContainsKey("fishing_derby")) { DerbyT = 0; return; }
        DerbyT -= dt;
        if (DerbyT <= 0)
        {
            DerbyT = 0;
            P.Quests.Remove("fishing_derby");
            P.Flags.Remove("ready_fishing_derby");
            Snd.Play("escape");
            Toast($"Time's up! You caught {DerbyKg:0.0} kg. Talk to Tobias to try again!", Pal.Red, "clock");
        }
    }

    void DerbyCatch(float kg)
    {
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
            Toast("Derby goal reached! Return to Old Tobias.", Pal.Green, "trophy");
        }
    }

    // ------------------------------------------------------------------ quest objects
    public int FoundCount(string group) => P.Flags.Count(f => f.StartsWith("found_" + group));
    public int BagCount(string fid) => P.Bag.Count(f => f.Fid == fid);

    void InteractQuestObject(Prop p)
    {
        string group = p.Key.Split('#')[0];
        string qid = group switch { "necklace" => "lost_necklace", "marsh_lamp" => "marsh_lights", "star_stone" => "stargazing", _ => null };
        string flag = "found_" + p.Key;
        if (P.Flag(flag))
        {
            Toast(group switch { "marsh_lamp" => "This lamp is already glowing.", "star_stone" => "You've already read this stone.", _ => "Nothing more here." }, Pal.Paper);
            return;
        }
        if (qid == null || !P.Quests.ContainsKey(qid))
        {
            Open(new DialogueMenu(this, null, group switch
            {
                "marsh_lamp" => new[] { "An old, cold marsh lamp. Someone in the marsh might know how to light it." },
                "star_stone" => new[] { "An ancient stone carved with stars. The carvings are too faint to read." },
                _ => new[] { "Something sparkles in the sand." },
            }, group switch { "marsh_lamp" => "Marsh Lamp", "star_stone" => "Star Stone", _ => "Sparkle" }));
            return;
        }
        if (group is "marsh_lamp" or "star_stone" && !IsNight)
        {
            Snd.Play("error");
            Toast(group == "marsh_lamp" ? "The wisp-light only catches at night." : "The constellation only glows at night.", Pal.Paper, "moon");
            return;
        }
        P.SetFlag(flag);
        ApplyWorldFlags();
        Snd.Play(group == "necklace" ? "chest" : "sparkle");
        Burst(p.X, p.Y - 10, group == "marsh_lamp" ? Pal.Hex("a0ffd0") : Pal.Gold, 18);
        int n = FoundCount(group), need = Quests.ById[qid].Objectives[0].Count;
        Toast(group switch
        {
            "necklace" => "You found Nalu's pearl necklace!",
            "marsh_lamp" => $"The lamp glows with wisp-light! ({n}/{need})",
            _ => $"Constellation: {(n == 1 ? "The Koi" : n == 2 ? "The Whale" : "The Crown")} ({n}/{need})",
        }, Pal.Gold, group == "necklace" ? "sparkle" : group == "marsh_lamp" ? "excl" : "star");
        RefreshQuest(qid);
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
                case "star_stone":
                    p.Tex = Art.T[found ? "star_stone_on" : "star_stone"];
                    p.LightList.Clear();
                    if (found) p.LightList.Add(new LightSpec { Dx = 7, Dy = 6, R = 30, C = new Color(200, 190, 255, 255) });
                    break;
            }
        }
    }
}

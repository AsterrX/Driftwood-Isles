using System.Text.Json;

namespace Driftwood;

public class FishItem
{
    public int Uid { get; set; }
    public string Fid { get; set; }
    public float W { get; set; }
    public string Mut { get; set; }
    public int Value { get; set; }
    public bool Fav { get; set; }
    public int Day { get; set; }
}

public class JournalEntry
{
    public int Count { get; set; }
    public float Best { get; set; }
    public List<string> Muts { get; set; } = new();
}

public class Bounty
{
    public string Fid { get; set; }
    public int Need { get; set; }
    public int Have { get; set; }
    public int Reward { get; set; }
    public int Xp { get; set; }
}

/// <summary>Everything saved for one character slot.</summary>
public class Profile
{
    public int Version { get; set; } = 1;
    public int MapVersion { get; set; } = 3;
    public string Name { get; set; } = "Angler";
    public Look Look { get; set; } = new();
    public double PlayTime { get; set; }
    public long Coins { get; set; } = 40;
    public int Level { get; set; } = 1;
    public int Xp { get; set; }
    public List<string> Rods { get; set; } = new() { "willow" };
    public string Rod { get; set; } = "willow";
    public Dictionary<string, int> Baits { get; set; } = new() { ["worm"] = 10 };
    public string Bait { get; set; } = "worm";
    public Dictionary<string, int> Items { get; set; } = new();
    public List<FishItem> Bag { get; set; } = new();
    public int BagLevel { get; set; }
    public int NextUid { get; set; } = 1;
    public List<string> Hotbar { get; set; } = new() { "rod:willow", "", "", "", "", "", "menu:bag", "menu:bestiary", "menu:map", "menu:quests" };
    public int HotbarSel { get; set; }
    public Dictionary<string, string> Enchants { get; set; } = new();
    public Dictionary<string, JournalEntry> Journal { get; set; } = new();
    public List<string> Boats { get; set; } = new() { "rowboat" };
    public string Boat { get; set; } = "rowboat";
    public float BoatX { get; set; } = -1;
    public float BoatY { get; set; } = -1;
    public bool BoatVertical { get; set; }
    public bool InBoat { get; set; }
    public float X { get; set; } = -1;
    public float Y { get; set; } = -1;
    public float Clock { get; set; } = 7.5f;
    public int Day { get; set; } = 1;
    public string Weather { get; set; } = "clear";
    public float WeatherLeft { get; set; } = 5;
    public Dictionary<string, int[]> Quests { get; set; } = new();
    public List<string> QuestsDone { get; set; } = new();
    public List<string> Flags { get; set; } = new() { "menus_in_hotbar" };
    public List<string> Hats { get; set; } = new();
    public List<string> Claimed { get; set; } = new();
    public List<Bounty> Bounties { get; set; } = new();
    public int BountiesDone { get; set; }
    public Dictionary<string, long> Stats { get; set; } = new();
    public float LuckHours { get; set; }
    public float CoffeeHours { get; set; }
    public float GiantHours { get; set; }
    public float GoldHours { get; set; }
    public float FedHours { get; set; }
    public float FedLuck { get; set; }
    public Dictionary<string, int> Perks { get; set; } = new();
    public Dictionary<string, float> Records { get; set; } = new();     // personal bests
    public Dictionary<string, string> Ghosts { get; set; } = new();     // best laps
    public List<string> Visited { get; set; } = new();
    public List<int> Dig { get; set; } = new();        // where the open treasure map leads: x and y in tiles
    public long SoldTotal { get; set; }
    public string LastIsland { get; set; } = "Willowmere";
    public string TrackedQuest { get; set; }
    public DateTime Created { get; set; } = DateTime.Now;
    public DateTime LastPlayed { get; set; } = DateTime.Now;

    public bool Flag(string f) => Flags.Contains(f);
    public void SetFlag(string f) { if (!Flags.Contains(f)) Flags.Add(f); }
    public int Item(string id) => Items.TryGetValue(id, out var n) ? n : 0;
    public void AddItem(string id, int n) { Items[id] = Item(id) + n; if (Items[id] <= 0) Items.Remove(id); }
    public long Stat(string k) => Stats.TryGetValue(k, out var v) ? v : 0;
    public void AddStat(string k, long n = 1) => Stats[k] = Stat(k) + n;

    static readonly JsonSerializerOptions Opts = new() { WriteIndented = false };

    public static string PathFor(int slot) => System.IO.Path.Combine(Paths.Saves, $"slot{slot}.json");

    public void Save(int slot)
    {
        LastPlayed = DateTime.Now;
        string p = PathFor(slot), tmp = p + ".tmp";
        File.WriteAllText(tmp, JsonSerializer.Serialize(this, Opts));
        File.Move(tmp, p, true);
    }

    public static Profile Load(int slot)
    {
        try
        {
            string p = PathFor(slot);
            if (!File.Exists(p)) return null;
            var pr = JsonSerializer.Deserialize<Profile>(File.ReadAllText(p), Opts);
            pr?.Sanitize();
            return pr;
        }
        catch { return null; }
    }

    public static void Delete(int slot)
    {
        try { File.Delete(PathFor(slot)); } catch { }
    }

    void Sanitize()
    {
        Rods = Rods.Where(Driftwood.Items.RodById.ContainsKey).ToList();
        if (Rods.Count == 0) Rods.Add("willow");
        if (!Rods.Contains(Rod)) Rod = Rods[0];
        Baits = Baits.Where(kv => Driftwood.Items.BaitById.ContainsKey(kv.Key) && kv.Value > 0).ToDictionary(kv => kv.Key, kv => kv.Value);
        if (Bait != null && !Baits.ContainsKey(Bait)) Bait = null;
        Bag = Bag.Where(f => FishData.ById.ContainsKey(f.Fid)).ToList();
        Journal = Journal.Where(kv => FishData.ById.ContainsKey(kv.Key)).ToDictionary(kv => kv.Key, kv => kv.Value);
        Bounties = Bounties.Where(b => FishData.ById.ContainsKey(b.Fid)).ToList();
        Quests = Quests.Where(kv => Driftwood.Quests.ById.ContainsKey(kv.Key)).ToDictionary(kv => kv.Key, kv => kv.Value);
        if (!Driftwood.Items.BoatById.ContainsKey(Boat)) Boat = "rowboat";
        Look ??= new Look();
        Perks = (Perks ?? new()).Where(kv => Driftwood.Perks.All.Any(p => p.Id == kv.Key)).ToDictionary(kv => kv.Key, kv => Math.Clamp(kv.Value, 0, Driftwood.Perks.Max));
        Records ??= new(); Ghosts ??= new(); Dig ??= new();
        BagLevel = Math.Clamp(BagLevel, 0, Driftwood.Items.BagSizes.Length - 1);
        Hotbar ??= new();
        while (Hotbar.Count < 10) Hotbar.Add("");
        if (Hotbar.Count > 10) Hotbar = Hotbar.Take(10).ToList();
        for (int i = 0; i < 10; i++) Hotbar[i] ??= "";
        if (!Hotbar.Any(h => h.StartsWith("rod:"))) Hotbar[0] = "rod:" + Rod;
        if (!Flags.Contains("menus_in_hotbar"))
        {
            // older saves: put the four menus into the hotbar once (last free slots first)
            Flags.Add("menus_in_hotbar");
            var menus = new[] { "menu:bag", "menu:bestiary", "menu:map", "menu:quests" };
            int slot = 6;
            foreach (var m in menus)
            {
                if (Hotbar.Contains(m)) continue;
                int idx = Hotbar[slot] == "" ? slot : Hotbar.FindLastIndex(h => h == "");
                if (idx >= 0) Hotbar[idx] = m;
                slot = Math.Min(9, slot + 1);
            }
        }
        HotbarSel = Math.Clamp(HotbarSel, 0, 9);
        if (Hotbar[HotbarSel].StartsWith("menu:")) HotbarSel = Hotbar.FindIndex(h => h.StartsWith("rod:"));
        Enchants = (Enchants ?? new()).Where(kv => Driftwood.Items.EnchantById.ContainsKey(kv.Value)).ToDictionary(kv => kv.Key, kv => kv.Value);
    }
}

namespace Driftwood;

public enum LineStyle { Solid, Dashed, Dotted, Thick, Glow, Rainbow, Candy, Sparkle, Bubbles, Embers, Ice, Gold, Duck, Moon }

public sealed class RodDef
{
    public string Id, Name, Desc, Shop, Ability, AbilityDesc, SecretHint;
    public int Price;
    public float Control, Luck, Lure, Resil, MaxKg;
    public bool Heatproof, Secret;
    public string Color, LineA, LineB, Bobber;
    public LineStyle Line;
}

public sealed class BaitDef
{
    public string Id, Name, Desc, Shop, Color, Zone, SecretHint;
    public int Price, Qty;
    public float Luck, Lure, Mutation, NightLuck;
    public bool Secret;
}

public sealed class ItemDef
{
    public string Id, Name, Desc, Kind, Shop, Weather, Icon;
    public int Price;
    public float Hours;
}

public sealed class BoatDef
{
    public string Id, Name, Desc, Shop, Color;
    public int Price;
    public float Speed;
    public bool Secret;
}

public sealed class EnchantDef
{
    public string Id, Name, Rarity, Desc, Color;
    public double Weight;
    public float Luck, Lure = 1, Resil, Control, MaxKgMult = 1, Mutation = 1, Value = 1, Weight_ = 1, Xp = 1, Reel = 1;
    public float NightLuck, DeepLuck, DeepLure = 1;
}

public sealed class HatDef
{
    public string Id, Name, Unlock;
}

public sealed class Reward
{
    public string Id, Title, Desc;
    public int Coins;
    public string Item; // "bait:glow:5", "rod:collector", "hat:frog", "item:luck_tea:2", "bag:1"
    public string Zone; // zone page reward
    public int Species; // milestone reward
}

public static class Items
{
    public static readonly List<RodDef> Rods = new()
    {
        new() { Id = "willow", Name = "Willow Twig", Price = 0, Shop = "start", Control = 0.24f, Luck = 0, Lure = 1.0f, Resil = 0, MaxKg = 8,
            Color = "a8784a", LineA = "ececdc", Line = LineStyle.Solid, Bobber = "e64640",
            Desc = "A bendy stick and some string. Every legend starts somewhere." },
        new() { Id = "bamboo", Name = "Bamboo Rod", Price = 250, Shop = "pip", Control = 0.27f, Luck = 0.1f, Lure = 1.15f, Resil = 0.1f, MaxKg = 20,
            Color = "c8c060", LineA = "c8f0a0", Line = LineStyle.Solid, Bobber = "e6a030",
            Desc = "Light and reliable. A real angler's first rod." },
        new() { Id = "clover", Name = "Clover Rod", Price = 1000, Shop = "pip", Control = 0.26f, Luck = 0.5f, Lure = 1.1f, Resil = 0.1f, MaxKg = 30,
            Color = "5ab85a", LineA = "90e080", LineB = "3a9a3a", Line = LineStyle.Dotted, Bobber = "5ab85a",
            Ability = "Lucky", AbilityDesc = "+50% luck for rarer fish.", Desc = "Four leaves, five times the luck. (Roughly.)" },
        new() { Id = "swift", Name = "Swiftcast Rod", Price = 1800, Shop = "pip", Control = 0.29f, Luck = 0.25f, Lure = 1.6f, Resil = 0.2f, MaxKg = 50,
            Color = "5ab0e0", LineA = "a0e0ff", LineB = "3a80c0", Line = LineStyle.Dashed, Bobber = "40a0e0",
            Ability = "Quick Lure", AbilityDesc = "Fish bite 60% faster.", Desc = "Fish can't resist how fast it lands." },
        new() { Id = "steady", Name = "Steady Oak Rod", Price = 3500, Shop = "pip", Control = 0.37f, Luck = 0.25f, Lure = 1.2f, Resil = 0.45f, MaxKg = 120,
            Color = "8a5a3a", LineA = "e8d0a0", LineB = "a07850", Line = LineStyle.Thick, Bobber = "a06030",
            Ability = "Steady Grip", AbilityDesc = "Huge catch bar. Fish escape slower.", Desc = "Built like a tree. Hard for fish to escape." },
        new() { Id = "coral", Name = "Coral Rod", Price = 3000, Shop = "nalu", Control = 0.30f, Luck = 0.4f, Lure = 1.3f, Resil = 0.2f, MaxKg = 70,
            Color = "ff7aa0", LineA = "ffb0c8", LineB = "ffffff", Line = LineStyle.Bubbles, Bobber = "ff7aa0",
            Ability = "Coral Bloom", AbilityDesc = "+75% chance of mutations.", Desc = "Grown, not carved, from living coral." },
        new() { Id = "frostbite", Name = "Frostbite Rod", Price = 4500, Shop = "yuki", Control = 0.31f, Luck = 0.35f, Lure = 1.25f, Resil = 0.3f, MaxKg = 200,
            Color = "90d8f8", LineA = "c8f0ff", LineB = "ffffff", Line = LineStyle.Ice, Bobber = "90d8f8",
            Ability = "Freeze", AbilityDesc = "Hooked fish are slowed for the first 3 seconds.", Desc = "Carved from ice that never melts." },
        new() { Id = "magma", Name = "Magma Rod", Price = 8000, Shop = "cinder", Control = 0.31f, Luck = 0.4f, Lure = 1.3f, Resil = 0.35f, MaxKg = 450, Heatproof = true,
            Color = "ff6a2a", LineA = "ffb040", LineB = "ff4a1a", Line = LineStyle.Embers, Bobber = "ff6a2a",
            Ability = "Heatproof", AbilityDesc = "Can fish in lava!", Desc = "Forged in the caldera. Glows when it's happy." },
        new() { Id = "moon", Name = "Moon Rod", Price = 12000, Shop = "moon", Control = 0.33f, Luck = 0.6f, Lure = 1.3f, Resil = 0.3f, MaxKg = 600,
            Color = "c8c8e8", LineA = "e8e8ff", LineB = "a0a0d0", Line = LineStyle.Moon, Bobber = "c8c8e8",
            Ability = "Night Lure", AbilityDesc = "At night: bites 50% faster and +50% luck.", Desc = "Sold only by moonlight." },
        new() { Id = "abyss", Name = "Abyss Rod", Price = 22000, Shop = "orla", Control = 0.33f, Luck = 0.5f, Lure = 1.35f, Resil = 0.45f, MaxKg = 4000,
            Color = "5a3aa0", LineA = "a080ff", LineB = "40208a", Line = LineStyle.Glow, Bobber = "8060e0",
            Ability = "Pressure Proof", AbilityDesc = "Deep & abyss fish bite 50% faster. Holds 4000 kg.", Desc = "Tested at the bottom of the trench." },
        new() { Id = "starlight", Name = "Starlight Rod", Price = 0, Shop = "story", Control = 0.40f, Luck = 1.1f, Lure = 1.7f, Resil = 0.55f, MaxKg = 99999, Heatproof = true,
            Color = "c8a0ff", LineA = "ffffff", Line = LineStyle.Rainbow, Bobber = "ffe080",
            Ability = "Moonblessed", AbilityDesc = "Luck doubles at night. Heatproof. Unbreakable line.", Desc = "Woven from the fallen star itself." },
        // ----- secret rods -----
        new() { Id = "driftwood", Name = "Driftwood Rod", Price = 0, Shop = "secret", Secret = true, Control = 0.28f, Luck = 0.3f, Lure = 1.2f, Resil = 0.2f, MaxKg = 60,
            Color = "b09070", LineA = "d8c0a0", LineB = "8a6a4a", Line = LineStyle.Dotted, Bobber = "b09070",
            Ability = "Treasure Sense", AbilityDesc = "Junk becomes treasure far more often.", Desc = "Washed up long ago. Smells like adventure.",
            SecretHint = "Some treasures sleep under roots, where nobody looks down." },
        new() { Id = "gnome", Name = "Gnome Rod", Price = 0, Shop = "secret", Secret = true, Control = 0.30f, Luck = 0.45f, Lure = 1.3f, Resil = 0.25f, MaxKg = 150,
            Color = "e04a4a", LineA = "ffffff", LineB = "e04a4a", Line = LineStyle.Candy, Bobber = "e04a4a",
            Ability = "Gnome Gift", AbilityDesc = "15% chance a gnome tips you bonus coins.", Desc = "Tiny, red-capped and absolutely magical.",
            SecretHint = "The little folk hide from everyone. Their king misses them." },
        new() { Id = "duck", Name = "Rubber Duck Rod", Price = 0, Shop = "secret", Secret = true, Control = 0.30f, Luck = 0.3f, Lure = 1.2f, Resil = 0.2f, MaxKg = 40,
            Color = "ffd830", LineA = "fff080", Line = LineStyle.Duck, Bobber = "ffd830",
            Ability = "Auto-Hook", AbilityDesc = "Bites hook themselves. Quack!", Desc = "Squeaks every time you cast.",
            SecretHint = "Far from every map, something listens. It only answers after dark." },
        new() { Id = "collector", Name = "Collector's Rod", Price = 0, Shop = "secret", Secret = true, Control = 0.35f, Luck = 0.8f, Lure = 1.5f, Resil = 0.4f, MaxKg = 2000,
            Color = "ffd050", LineA = "ffe890", LineB = "c89020", Line = LineStyle.Gold, Bobber = "ffd050",
            Ability = "Collector", AbilityDesc = "Species you haven't caught yet are twice as likely.", Desc = "Awarded to true fish scholars.",
            SecretHint = "Only a true scholar of fish will ever hold it." },
    };

    public static readonly List<BaitDef> Baits = new()
    {
        new() { Id = "worm", Name = "Wiggly Worm", Price = 20, Qty = 10, Shop = "pip", Luck = 0, Lure = 1.25f, Color = "e08a9a", Desc = "Fish bite 25% faster." },
        new() { Id = "shrimp", Name = "Shrimp", Price = 45, Qty = 5, Shop = "pip", Luck = 0.3f, Lure = 1.05f, Color = "ff9a6a", Desc = "+30% luck for rarer fish." },
        new() { Id = "glow", Name = "Glowworm", Price = 90, Qty = 5, Shop = "pip", Luck = 0.45f, Lure = 1.3f, Color = "d0ff70", Desc = "+45% luck and faster bites." },
        new() { Id = "golden", Name = "Golden Fly", Price = 300, Qty = 3, Shop = "pip", Luck = 1.2f, Lure = 1.15f, Color = "ffd040", Desc = "+120% luck. The good stuff." },
        new() { Id = "reef", Name = "Reef Squid", Price = 120, Qty = 5, Shop = "nalu", Luck = 0.5f, Lure = 1.2f, Mutation = 0.5f, Color = "ff9ad0", Desc = "+50% luck and +50% mutations." },
        new() { Id = "frostgrub", Name = "Frost Grub", Price = 140, Qty = 5, Shop = "yuki", Luck = 0.4f, Lure = 1.6f, Color = "c0f0ff", Desc = "Fish bite 60% faster. +40% luck." },
        new() { Id = "magmagrub", Name = "Magma Grub", Price = 260, Qty = 5, Shop = "cinder", Luck = 0.8f, Lure = 1.3f, Color = "ff7a2a", Desc = "+80% luck. Toasty." },
        new() { Id = "moonbait", Name = "Moon Bait", Price = 400, Qty = 5, Shop = "moon", Luck = 0.3f, Lure = 1.2f, NightLuck = 1.5f, Color = "e8e8ff", Desc = "At night: +180% luck." },
        new() { Id = "cattreat", Name = "Cat Treat", Price = 0, Qty = 10, Shop = "secret", Secret = true, Luck = 0.6f, Lure = 1.4f, Color = "ffb070",
            Desc = "+60% luck, faster bites. Whiskery fish love it.", SecretHint = "A furry friend remembers kindness." },
        new() { Id = "goldworm", Name = "Golden Worm", Price = 0, Qty = 5, Shop = "secret", Secret = true, Luck = 2.0f, Lure = 1.3f, Mutation = 1.0f, Color = "fff060",
            Desc = "+200% luck and double mutations!", SecretHint = "Worms love gold. Gold loves the cold." },
        new() { Id = "mystery", Name = "Mystery Bait", Price = 0, Qty = 3, Shop = "secret", Secret = true, Luck = 0.9f, Lure = 1.5f, Mutation = 0.8f, Color = "b080ff",
            Desc = "Nobody knows what's in it. Fish adore it.", SecretHint = "Some message bottles hold more than notes." },
    };

    public static readonly List<ItemDef> Consumables = new()
    {
        new() { Id = "rain_charm", Name = "Rain Charm", Kind = "charm", Price = 350, Shop = "pip", Weather = "rain", Icon = "rain", Desc = "Summons a cozy rain. Fish bite faster!" },
        new() { Id = "sun_charm", Name = "Sun Charm", Kind = "charm", Price = 150, Shop = "pip", Weather = "clear", Icon = "sun", Desc = "Clears the sky right away." },
        new() { Id = "fog_charm", Name = "Mist Charm", Kind = "charm", Price = 1500, Shop = "orla", Weather = "fog", Icon = "fog", Desc = "Rolls in thick fog. Something ancient stirs..." },
        new() { Id = "star_charm", Name = "Starfall Charm", Kind = "charm", Price = 2500, Shop = "moon", Weather = "starfall", Icon = "star", Desc = "Calls a shower of falling stars." },
        new() { Id = "luck_tea", Name = "Lucky Tea", Kind = "potion", Price = 200, Shop = "marla", Hours = 3, Icon = "tea", Desc = "+50% luck for 3 in-game hours." },
        new() { Id = "coffee", Name = "Sea Salt Coffee", Kind = "potion", Price = 120, Shop = "marla", Hours = 3, Icon = "coffee", Desc = "Walk 30% faster and fish bite 20% faster for 3 hours." },
        new() { Id = "firework", Name = "Firework", Kind = "fun", Price = 60, Shop = "pip,nalu,orla", Icon = "rocket", Desc = "Whoosh... BANG! Best at night, with friends." },
        new() { Id = "shard", Name = "Lens Shard", Kind = "key", Price = 0, Icon = "shard", Desc = "A glowing piece of the lighthouse lens." },
        new() { Id = "relic", Name = "Enchantment Stone", Kind = "relic", Price = 4000, Shop = "moon,orla", Icon = "relic", Desc = "Use it at the Enchanting Altar in Willowmere to give your rod a random enchantment." },
    };

    public static readonly List<BoatDef> Boats = new()
    {
        new() { Id = "rowboat", Name = "Rowboat", Price = 0, Speed = 125, Shop = "start", Color = "a8784a", Desc = "Your trusty little rowboat." },
        new() { Id = "kayak", Name = "Sea Kayak", Price = 700, Speed = 145, Shop = "tobias", Color = "e8603a", Desc = "Light, nippy and great for exploring." },
        new() { Id = "sailboat", Name = "Sailboat", Price = 2500, Speed = 175, Shop = "tobias", Color = "f0f0e8", Desc = "Catches the wind. Much faster!" },
        new() { Id = "skiff", Name = "Motor Skiff", Price = 7000, Speed = 215, Shop = "tobias", Color = "f0f0e8", Desc = "Putt-putt-putt! A little cabin and a big motor." },
        new() { Id = "icebreaker", Name = "Icebreaker", Price = 9500, Speed = 200, Shop = "yuki", Color = "c83a3a", Desc = "Built for northern seas. Cozy cabin, hot cocoa included." },
        new() { Id = "swan", Name = "Swan Boat", Price = 6000, Speed = 195, Shop = "moon", Color = "ffffff", Desc = "Graceful, fast and extremely fancy." },
        new() { Id = "gondola", Name = "Starlight Gondola", Price = 18000, Speed = 240, Shop = "orla", Color = "2a2440", Desc = "Glides like a whisper of starlight. The fastest boat on the isles." },
        new() { Id = "duckboat", Name = "Duck Boat", Price = 0, Speed = 210, Shop = "secret", Secret = true, Color = "ffd830", Desc = "QUACK. (Somebody must really like you.)" },
    };

    public static readonly List<EnchantDef> Enchants = new()
    {
        new() { Id = "lucky", Name = "Lucky", Rarity = "Common", Weight = 20, Color = "78c86e", Luck = 0.4f, Desc = "+40% luck." },
        new() { Id = "swift", Name = "Swift", Rarity = "Common", Weight = 20, Color = "6eb4e6", Lure = 1.3f, Desc = "Fish bite 30% faster." },
        new() { Id = "steady", Name = "Steady", Rarity = "Common", Weight = 18, Color = "c8a070", Resil = 0.3f, Control = 0.03f, Desc = "Bigger catch bar, fish escape 30% slower." },
        new() { Id = "strong", Name = "Strong", Rarity = "Uncommon", Weight = 12, Color = "e08050", MaxKgMult = 1.6f, Desc = "Holds 60% heavier fish." },
        new() { Id = "hasty", Name = "Hasty", Rarity = "Uncommon", Weight = 12, Color = "f0c050", Reel = 1.3f, Desc = "Reel 30% faster." },
        new() { Id = "glimmer", Name = "Glimmering", Rarity = "Uncommon", Weight = 10, Color = "fff08c", Mutation = 2f, Desc = "Mutations are twice as likely." },
        new() { Id = "clever", Name = "Clever", Rarity = "Rare", Weight = 7, Color = "a0c8ff", Xp = 1.5f, Desc = "+50% XP from catches." },
        new() { Id = "abyssal", Name = "Abyssal", Rarity = "Rare", Weight = 6, Color = "8060e0", DeepLuck = 0.8f, DeepLure = 1.4f, Desc = "Deep Blue & Abyss: +80% luck, 40% faster bites." },
        new() { Id = "nocturnal", Name = "Nocturnal", Rarity = "Rare", Weight = 6, Color = "6a6ad0", NightLuck = 1.0f, Desc = "+100% luck at night." },
        new() { Id = "quality", Name = "Quality", Rarity = "Epic", Weight = 4, Color = "ffcd50", Value = 1.35f, Desc = "Fish are worth 35% more." },
        new() { Id = "heavy", Name = "Heavy", Rarity = "Epic", Weight = 3.5, Color = "b07040", Weight_ = 1.4f, Value = 1.15f, Desc = "Fish weigh 40% more (and sell a bit higher)." },
        new() { Id = "blessed", Name = "Blessed", Rarity = "Legendary", Weight = 2, Color = "fff4c0", Luck = 0.7f, Mutation = 1.5f, Desc = "+70% luck and +50% mutations." },
        new() { Id = "divine", Name = "Divine", Rarity = "Mythic", Weight = 0.6, Color = "ff78c8", Luck = 1.5f, Lure = 1.3f, MaxKgMult = 1.3f, Desc = "+150% luck, 30% faster bites, holds 30% more." },
    };
    public static readonly Dictionary<string, EnchantDef> EnchantById = Enchants.ToDictionary(e => e.Id);

    public static readonly int[] BagSizes = { 20, 35, 60, 100, 150, 220 };
    public static readonly int[] BagPrices = { 0, 400, 1800, 6000, 15000, 35000 };

    public static readonly List<HatDef> Hats = new()
    {
        new() { Id = "straw", Name = "Straw Hat", Unlock = "" },
        new() { Id = "beanie", Name = "Beanie", Unlock = "" },
        new() { Id = "cap", Name = "Cap", Unlock = "" },
        new() { Id = "bucket", Name = "Bucket Hat", Unlock = "" },
        new() { Id = "bandana", Name = "Bandana", Unlock = "" },
        new() { Id = "none", Name = "No Hat", Unlock = "" },
        new() { Id = "captain", Name = "Captain Hat", Unlock = "Finish Tobias's 5 requests." },
        new() { Id = "frog", Name = "Frog Hat", Unlock = "Discover 25 species." },
        new() { Id = "gnome", Name = "Gnome Hat", Unlock = "Find all 6 gnomes." },
        new() { Id = "crown", Name = "Starfall Crown", Unlock = "Complete the Starfall Pool page." },
    };

    public static readonly string[] HairStyles = { "short", "long", "bun", "spiky" };

    public static readonly string[] SkinTones = { "f6cfa8", "eab48a", "c98a62", "9a6444", "6e4630", "f4dcc8" };
    public static readonly string[] HairColors = { "7a4a2a", "2a1e1a", "c98a3a", "e8c878", "b04a30", "e8e8e8", "5a7ac0", "e080b0" };
    public static readonly string[] ClothColors = { "4fae9b", "e06050", "5a7ac0", "f0c05a", "8a5ab0", "6ab85a", "f4f0e8", "3a3a4a", "ff9ab0", "e8803a" };

    public static readonly List<Reward> BestiaryRewards = new()
    {
        new() { Id = "z_pond", Zone = "pond", Title = "Lily Pond Complete", Coins = 300, Item = "bait:glow:5" },
        new() { Id = "z_coast", Zone = "coast", Title = "Shallows Complete", Coins = 500, Item = "bait:shrimp:10" },
        new() { Id = "z_reef", Zone = "reef", Title = "Coral Lagoon Complete", Coins = 900, Item = "bait:reef:10" },
        new() { Id = "z_marsh", Zone = "marsh", Title = "Mossy Marsh Complete", Coins = 900, Item = "item:luck_tea:3" },
        new() { Id = "z_cavern", Zone = "cavern", Title = "Echo Cavern Complete", Coins = 1200, Item = "bait:glow:15" },
        new() { Id = "z_ocean", Zone = "ocean", Title = "Open Sea Complete", Coins = 1500, Item = "bait:golden:5" },
        new() { Id = "z_frost", Zone = "frost", Title = "Frostpine Complete", Coins = 2000, Item = "bait:frostgrub:10" },
        new() { Id = "z_crystal", Zone = "crystal", Title = "Crystal Grotto Complete", Coins = 4000, Item = "item:relic:2" },
        new() { Id = "z_deep", Zone = "deep", Title = "Deep Blue Complete", Coins = 3000, Item = "item:fog_charm:1" },
        new() { Id = "z_lava", Zone = "lava", Title = "Ember Caldera Complete", Coins = 5000, Item = "bait:magmagrub:10" },
        new() { Id = "z_abyss", Zone = "abyss", Title = "Abyss Trench Complete", Coins = 8000, Item = "item:star_charm:2" },
        new() { Id = "z_starfall", Zone = "starfall", Title = "Starfall Pool Complete", Coins = 12000, Item = "hat:crown" },
        new() { Id = "m10", Species = 10, Title = "10 Species", Coins = 250, Item = "bait:worm:20" },
        new() { Id = "m25", Species = 25, Title = "25 Species", Coins = 800, Item = "hat:frog" },
        new() { Id = "m40", Species = 40, Title = "40 Species", Coins = 2000, Item = "bag:free" },
        new() { Id = "m50", Species = 50, Title = "50 Species", Coins = 3000, Item = "item:relic:1" },
        new() { Id = "m55", Species = 55, Title = "55 Species", Coins = 5000, Item = "bait:golden:10" },
        new() { Id = "m70", Species = 70, Title = "70 Species", Coins = 10000, Item = "rod:collector" },
        new() { Id = "m90", Species = 90, Title = "90 Species", Coins = 20000, Item = "item:relic:3" },
        new() { Id = "m110", Species = 110, Title = "110 Species", Coins = 40000, Item = "item:relic:5" },
        new() { Id = "mall", Species = FishData.All.Count, Title = "Every Species!", Coins = 100000, Item = "item:star_charm:5" },
    };

    public static readonly Dictionary<string, RodDef> RodById = Rods.ToDictionary(r => r.Id);
    public static readonly Dictionary<string, BaitDef> BaitById = Baits.ToDictionary(r => r.Id);
    public static readonly Dictionary<string, ItemDef> ItemById = Consumables.ToDictionary(r => r.Id);
    public static readonly Dictionary<string, BoatDef> BoatById = Boats.ToDictionary(r => r.Id);
    public static readonly Dictionary<string, HatDef> HatById = Hats.ToDictionary(r => r.Id);

    public static readonly Dictionary<string, (float mult, double weight, string color)> Mutations = new()
    {
        ["Albino"] = (1.5f, 30, "f0f0f0"),
        ["Shiny"] = (1.8f, 28, "fff08c"),
        ["Giant"] = (2.0f, 20, "78c8ff"),
        ["Golden"] = (3.0f, 12, "ffc83c"),
        ["Frosty"] = (1.7f, 0, "aae6ff"),
        ["Scorched"] = (1.7f, 0, "ff6e3c"),
        ["Abyssal"] = (2.2f, 0, "8060e0"),
        ["Starry"] = (2.5f, 0, "c8c0ff"),
        ["Rainbow"] = (5.0f, 3, "ff78c8"),
        ["Celestial"] = (8.0f, 0.4, "fff4b0"),
    };

    public static bool InShop(string shops, string shop) => shops != null && shops.Split(',').Contains(shop);

    public static string ShopName(string shop) => shop != null && shop.Contains(',') ? string.Join(" / ", shop.Split(',').Select(ShopName1)) : ShopName1(shop);

    static string ShopName1(string shop) => shop switch
    {
        "pip" => "Pip's Tackle (Willowmere)",
        "nalu" => "Nalu (Coral Cay)",
        "yuki" => "Yuki (Frostpine)",
        "cinder" => "Cinder (Ember Rock)",
        "orla" => "Orla (Starfall Atoll)",
        "moon" => "Moon Merchant (night, Starfall Atoll)",
        "marla" => "Marla (Willowmere)",
        "tobias" => "Old Tobias (Willow Dock)",
        "story" => "Story reward",
        "start" => "You start with it",
        _ => "???",
    };
}

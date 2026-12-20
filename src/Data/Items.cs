namespace Driftwood;

public enum LineStyle { Solid, Dashed, Dotted, Thick, Glow, Rainbow, Candy, Sparkle, Bubbles, Embers, Ice, Gold, Duck, Moon, Leaf, Petals, Spark, Ghost, Rope, Gear, Wave, Prism }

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

/// <summary>Something to wear besides hats: a set of clothes, or something on the face.</summary>
public sealed class OutfitDef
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
        new() { Id = "clover", Name = "Clover Rod", Price = 1400, Shop = "pip", Control = 0.26f, Luck = 0.5f, Lure = 1.1f, Resil = 0.1f, MaxKg = 30,
            Color = "5ab85a", LineA = "90e080", LineB = "3a9a3a", Line = LineStyle.Dotted, Bobber = "5ab85a",
            Ability = "Lucky", AbilityDesc = "+50% luck for rarer fish.", Desc = "Four leaves, five times the luck. (Roughly.)" },
        new() { Id = "mosswood", Name = "Mosswood Rod", Price = 900, Shop = "fen", Control = 0.29f, Luck = 0.15f, Lure = 1.2f, Resil = 0.2f, MaxKg = 36,
            Color = "6a8a4a", LineA = "b8e088", LineB = "5a7a3a", Line = LineStyle.Leaf, Bobber = "8ac05a",
            Ability = "Rain Dance", AbilityDesc = "In the rain: bites 60% faster and +50% luck.", Desc = "Still growing. Water it now and then." },
        new() { Id = "swift", Name = "Swiftcast Rod", Price = 2600, Shop = "pip", Control = 0.29f, Luck = 0.25f, Lure = 1.6f, Resil = 0.2f, MaxKg = 50,
            Color = "5ab0e0", LineA = "a0e0ff", LineB = "3a80c0", Line = LineStyle.Dashed, Bobber = "40a0e0",
            Ability = "Quick Lure", AbilityDesc = "Fish bite 60% faster.", Desc = "Fish can't resist how fast it lands." },
        new() { Id = "steady", Name = "Steady Oak Rod", Price = 8000, Shop = "pip", Control = 0.37f, Luck = 0.25f, Lure = 1.2f, Resil = 0.45f, MaxKg = 120,
            Color = "8a5a3a", LineA = "e8d0a0", LineB = "a07850", Line = LineStyle.Thick, Bobber = "a06030",
            Ability = "Steady Grip", AbilityDesc = "Huge catch bar. Fish escape slower.", Desc = "Built like a tree. Hard for fish to escape." },
        new() { Id = "coral", Name = "Coral Rod", Price = 4500, Shop = "nalu", Control = 0.30f, Luck = 0.4f, Lure = 1.3f, Resil = 0.2f, MaxKg = 70,
            Color = "ff7aa0", LineA = "ffb0c8", LineB = "ffffff", Line = LineStyle.Bubbles, Bobber = "ff7aa0",
            Ability = "Coral Bloom", AbilityDesc = "+75% chance of mutations.", Desc = "Grown, not carved, from living coral." },
        new() { Id = "sakura", Name = "Sakura Rod", Price = 9500, Shop = "hana", Control = 0.32f, Luck = 0.45f, Lure = 1.3f, Resil = 0.25f, MaxKg = 120,
            Color = "c87898", LineA = "ffd0e0", LineB = "ff8ab8", Line = LineStyle.Petals, Bobber = "ff9ac0",
            Ability = "Full Bloom", AbilityDesc = "Every catch in a row is worth 6% more, up to +60%.", Desc = "It flowers when you do well." },
        new() { Id = "festival", Name = "Festival Rod", Price = 0, Shop = "quest", Control = 0.33f, Luck = 0.4f, Lure = 1.35f, Resil = 0.25f, MaxKg = 150,
            Color = "e04a6a", LineA = "ffe070", LineB = "e04a8a", Line = LineStyle.Candy, Bobber = "ffc040",
            Ability = "Opening Act", AbilityDesc = "A perfect cast brings a bite right away.", Desc = "Taro built it out of leftover rockets. It's fine. Probably." },
        new() { Id = "frostbite", Name = "Frostbite Rod", Price = 15000, Shop = "yuki", Control = 0.31f, Luck = 0.35f, Lure = 1.25f, Resil = 0.3f, MaxKg = 200,
            Color = "90d8f8", LineA = "c8f0ff", LineB = "ffffff", Line = LineStyle.Ice, Bobber = "90d8f8",
            Ability = "Freeze", AbilityDesc = "Hooked fish are slowed for the first 3 seconds.", Desc = "Carved from ice that never melts." },
        new() { Id = "phantom", Name = "Phantom Rod", Price = 26000, Shop = "willa", Control = 0.32f, Luck = 0.5f, Lure = 1.3f, Resil = 0.3f, MaxKg = 290,
            Color = "8ab8a8", LineA = "c0ffe8", LineB = "50c0a0", Line = LineStyle.Ghost, Bobber = "a0f0d0",
            Ability = "Echo", AbilityDesc = "20% chance a catch comes twice.", Desc = "You can see your hand through the handle." },
        new() { Id = "harpoon", Name = "Harpooner", Price = 52000, Shop = "bones", Control = 0.30f, Luck = 0.3f, Lure = 1.2f, Resil = 0.5f, MaxKg = 950,
            Color = "8a7a6a", LineA = "e0d0b0", LineB = "8a6a4a", Line = LineStyle.Rope, Bobber = "c0c0c8",
            Ability = "Whaler", AbilityDesc = "Fish over 50 kg are reeled in 45% faster.", Desc = "Took six crew to lift it. Then there were no crew." },
        new() { Id = "magma", Name = "Magma Rod", Price = 38000, Shop = "cinder", Control = 0.31f, Luck = 0.4f, Lure = 1.3f, Resil = 0.35f, MaxKg = 450, Heatproof = true,
            Color = "ff6a2a", LineA = "ffb040", LineB = "ff4a1a", Line = LineStyle.Embers, Bobber = "ff6a2a",
            Ability = "Heatproof", AbilityDesc = "Can fish in lava!", Desc = "Forged in the caldera. Glows when it's happy." },
        new() { Id = "clockwork", Name = "Clockwork Rod", Price = 80000, Shop = "cinder", Control = 0.32f, Luck = 0.45f, Lure = 1.4f, Resil = 0.35f, MaxKg = 700, Heatproof = true,
            Color = "d0a050", LineA = "ffe0a0", LineB = "a07030", Line = LineStyle.Gear, Bobber = "e0b060",
            Ability = "Wind-Up", AbilityDesc = "The catch bar helps itself along. Works in lava.", Desc = "Tick. Tick. Tick. Fish." },
        new() { Id = "moon", Name = "Moon Rod", Price = 70000, Shop = "moon", Control = 0.33f, Luck = 0.6f, Lure = 1.3f, Resil = 0.3f, MaxKg = 600,
            Color = "c8c8e8", LineA = "e8e8ff", LineB = "a0a0d0", Line = LineStyle.Moon, Bobber = "c8c8e8",
            Ability = "Night Lure", AbilityDesc = "At night: bites 50% faster and +50% luck.", Desc = "Sold only by moonlight." },
        new() { Id = "abyss", Name = "Abyss Rod", Price = 120000, Shop = "orla", Control = 0.33f, Luck = 0.5f, Lure = 1.35f, Resil = 0.45f, MaxKg = 4000,
            Color = "5a3aa0", LineA = "a080ff", LineB = "40208a", Line = LineStyle.Glow, Bobber = "8060e0",
            Ability = "Pressure Proof", AbilityDesc = "Deep & abyss fish bite 50% faster. Holds 4000 kg.", Desc = "Tested at the bottom of the trench." },
        new() { Id = "tidecaller", Name = "Tidecaller", Price = 285000, Shop = "thalia", Control = 0.36f, Luck = 0.8f, Lure = 1.5f, Resil = 0.5f, MaxKg = 9000,
            Color = "3ab0c0", LineA = "c0fff8", LineB = "2a80b0", Line = LineStyle.Wave, Bobber = "ffe080",
            Ability = "High Tide", AbilityDesc = "Once half reeled in, a fish can't slip back below a third.", Desc = "The sea does half the work." },
        new() { Id = "starlight", Name = "Starlight Rod", Price = 0, Shop = "story", Control = 0.40f, Luck = 1.1f, Lure = 1.7f, Resil = 0.55f, MaxKg = 99999, Heatproof = true,
            Color = "c8a0ff", LineA = "ffffff", Line = LineStyle.Rainbow, Bobber = "ffe080",
            Ability = "Moonblessed", AbilityDesc = "Luck doubles at night. Heatproof. Unbreakable line.", Desc = "Woven from the fallen star itself." },
        // ----- rods for sale, if you can find where -----
        new() { Id = "cascade", Name = "Cascade Rod", Price = 1800, Shop = "hidden", Control = 0.30f, Luck = 0.3f, Lure = 1.35f, Resil = 0.2f, MaxKg = 48,
            Color = "4a9ad0", LineA = "e0f8ff", LineB = "70c0e8", Line = LineStyle.Wave, Bobber = "70c8f0",
            Ability = "White Water", AbilityDesc = "In ponds, springs and marshes fish bite 50% faster.", Desc = "Smooth as a river stone, and always a little wet.",
            SecretHint = "Willowmere's water keeps a secret. Go where it falls." },
        new() { Id = "spore", Name = "Sporecap Rod", Price = 3400, Shop = "hidden", Control = 0.30f, Luck = 0.35f, Lure = 1.3f, Resil = 0.2f, MaxKg = 60,
            Color = "9a70c8", LineA = "d0ffb0", LineB = "a070d0", Line = LineStyle.Sparkle, Bobber = "c070e0",
            Ability = "Spore Cloud", AbilityDesc = "After a catch, the next bite comes twice as fast.", Desc = "It sneezes. Fish come to see who sneezed.",
            SecretHint = "One mushroom in the marsh is hollow, and somebody left the light on." },
        new() { Id = "castaway", Name = "Castaway Rod", Price = 12000, Shop = "hidden", Control = 0.33f, Luck = 0.35f, Lure = 1.3f, Resil = 0.35f, MaxKg = 190,
            Color = "c89a5a", LineA = "f0e0b0", LineB = "b07a40", Line = LineStyle.Rope, Bobber = "e05a40",
            Ability = "Beachcomber", AbilityDesc = "Bait crates come up twice as often.", Desc = "A mast, a sail and a lot of patience.",
            SecretHint = "Between home and the haunted reach lies an island on nobody's route." },
        new() { Id = "skyline", Name = "Skyline Rod", Price = 34000, Shop = "hidden", Control = 0.34f, Luck = 0.55f, Lure = 1.4f, Resil = 0.35f, MaxKg = 420,
            Color = "a8d0f0", LineA = "ffffff", LineB = "90c0f0", Line = LineStyle.Ice, Bobber = "ffffff",
            Ability = "Thin Air", AbilityDesc = "Casts 40% further, and perfect casts give +80% luck.", Desc = "Light as a cloud. Edda carved it above them.",
            SecretHint = "Somebody lives at the very top of Frostpine." },
        new() { Id = "obsidian", Name = "Obsidian Rod", Price = 90000, Shop = "hidden", Control = 0.35f, Luck = 0.6f, Lure = 1.4f, Resil = 0.45f, MaxKg = 2600, Heatproof = true,
            Color = "4a3a50", LineA = "ff9050", LineB = "ff4a2a", Line = LineStyle.Embers, Bobber = "ff5a2a",
            Ability = "Volcanic Glass", AbilityDesc = "Works in lava, and lava fish are worth 50% more.", Desc = "So sharp that the light cuts itself on it.",
            SecretHint = "Fire falls on Ember Rock too. Look beside it." },
        new() { Id = "arcade", Name = "Jackpot Rod", Price = 0, Shop = "arcade", Control = 0.33f, Luck = 0.6f, Lure = 1.35f, Resil = 0.3f, MaxKg = 260,
            Color = "e05ab0", LineA = "70f0f0", LineB = "ff70c0", Line = LineStyle.Candy, Bobber = "70f0f0",
            Ability = "Lucky Seven", AbilityDesc = "Every seventh catch is worth triple.", Desc = "Plays a little tune when you win. It's very loud." },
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
        new() { Id = "prism", Name = "Prism Rod", Price = 0, Shop = "secret", Secret = true, Control = 0.32f, Luck = 0.5f, Lure = 1.3f, Resil = 0.3f, MaxKg = 320,
            Color = "a0b8ff", LineA = "ffffff", LineB = "ffa0e0", Line = LineStyle.Prism, Bobber = "b0c8ff",
            Ability = "Refraction", AbilityDesc = "Mutations are 2.5x as likely, and rainbows far more so.", Desc = "Grown one crystal at a time.",
            SecretHint = "Knock, knock, knock. Twenty stones that glitter inside." },
        new() { Id = "storm", Name = "Stormcaller", Price = 0, Shop = "secret", Secret = true, Control = 0.34f, Luck = 0.6f, Lure = 1.45f, Resil = 0.35f, MaxKg = 1200,
            Color = "5a6a9a", LineA = "ffffa0", LineB = "80a0ff", Line = LineStyle.Spark, Bobber = "ffe850",
            Ability = "Thunderstruck", AbilityDesc = "In the rain: luck doubles, and lightning stuns what you hook.", Desc = "Hums before the rain does.",
            SecretHint = "When the sky roars, stay out and keep catching." },
        new() { Id = "leviathan", Name = "Leviathan Rod", Price = 0, Shop = "secret", Secret = true, Control = 0.42f, Luck = 1.3f, Lure = 1.7f, Resil = 0.6f, MaxKg = 99999, Heatproof = true,
            Color = "2a8ab0", LineA = "a0fff0", LineB = "ffe070", Line = LineStyle.Wave, Bobber = "ffe070",
            Ability = "Sea's Own", AbilityDesc = "Every fish is 30% heavier and worth 20% more.", Desc = "A gift from something very large.",
            SecretHint = "Eight great shadows circle the isles. Best them all." },
    };

    public static readonly List<BaitDef> Baits = new()
    {
        new() { Id = "worm", Name = "Wiggly Worm", Price = 20, Qty = 10, Shop = "pip", Luck = 0, Lure = 1.25f, Color = "e08a9a", Desc = "Fish bite 25% faster." },
        new() { Id = "shrimp", Name = "Shrimp", Price = 45, Qty = 5, Shop = "pip", Luck = 0.3f, Lure = 1.05f, Color = "ff9a6a", Desc = "+30% luck for rarer fish." },
        new() { Id = "glow", Name = "Glowworm", Price = 90, Qty = 5, Shop = "pip", Luck = 0.45f, Lure = 1.3f, Color = "d0ff70", Desc = "+45% luck and faster bites." },
        new() { Id = "golden", Name = "Golden Fly", Price = 300, Qty = 3, Shop = "pip", Luck = 1.2f, Lure = 1.15f, Color = "ffd040", Desc = "+120% luck. The good stuff." },
        new() { Id = "reef", Name = "Reef Squid", Price = 120, Qty = 5, Shop = "nalu", Luck = 0.5f, Lure = 1.2f, Mutation = 0.5f, Color = "ff9ad0", Desc = "+50% luck and +50% mutations." },
        new() { Id = "mochi", Name = "Sakura Mochi", Price = 130, Qty = 5, Shop = "hana", Luck = 0.6f, Lure = 1.35f, Color = "ffb8d0", Desc = "+60% luck and faster bites. Try not to eat it." },
        new() { Id = "frostgrub", Name = "Frost Grub", Price = 140, Qty = 5, Shop = "yuki", Luck = 0.4f, Lure = 1.6f, Color = "c0f0ff", Desc = "Fish bite 60% faster. +40% luck." },
        new() { Id = "gravemoss", Name = "Grave Moss", Price = 200, Qty = 5, Shop = "willa", Luck = 0.5f, Lure = 1.2f, Mutation = 1.2f, Color = "80d0a8", Desc = "+50% luck and more than double the mutations." },
        new() { Id = "magmagrub", Name = "Magma Grub", Price = 260, Qty = 5, Shop = "cinder", Luck = 0.8f, Lure = 1.3f, Color = "ff7a2a", Desc = "+80% luck. Toasty." },
        new() { Id = "moonbait", Name = "Moon Bait", Price = 400, Qty = 5, Shop = "moon", Luck = 0.3f, Lure = 1.2f, NightLuck = 1.5f, Color = "e8e8ff", Desc = "At night: +180% luck." },
        new() { Id = "pearl", Name = "Singing Pearl", Price = 650, Qty = 5, Shop = "thalia", Luck = 1.6f, Lure = 1.5f, Color = "e8f8ff", Desc = "+160% luck and 50% faster bites. They come to listen." },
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
        new() { Id = "star_charm", Name = "Starfall Charm", Kind = "charm", Price = 3500, Shop = "moon", Weather = "starfall", Icon = "star", Desc = "Calls a shower of falling stars." },
        new() { Id = "luck_tea", Name = "Lucky Tea", Kind = "potion", Price = 200, Shop = "marla,hana,olive", Hours = 3, Icon = "tea", Desc = "+50% luck for 3 in-game hours." },
        new() { Id = "coffee", Name = "Sea Salt Coffee", Kind = "potion", Price = 120, Shop = "marla,coco", Hours = 3, Icon = "coffee", Desc = "Walk 30% faster and fish bite 20% faster for 3 hours." },
        new() { Id = "giant_brew", Name = "Giant's Brew", Kind = "potion", Price = 900, Shop = "willa", Hours = 3, Icon = "brew", Desc = "Fish are 40% heavier for 3 hours. Mind your line!" },
        new() { Id = "gold_brew", Name = "Midas Brew", Kind = "potion", Price = 1400, Shop = "willa", Hours = 3, Icon = "goldbrew", Desc = "Fish are worth 25% more for 3 hours." },
        new() { Id = "treasure_map", Name = "Treasure Map", Kind = "map", Price = 0, Icon = "treasure", Desc = "An X on a torn map. Use it to see where to dig." },
        new() { Id = "smoothie", Name = "Sunrise Smoothie", Kind = "potion", Price = 260, Shop = "coco", Hours = 4, Icon = "smoothie", Desc = "Fish bite 25% faster for 4 hours. Comes with a tiny umbrella." },
        new() { Id = "crate_wood", Name = "Wooden Bait Crate", Kind = "crate", Price = 0, Icon = "crate_wood", Desc = "Everyday bait, and plenty of it. Open it from your hotbar." },
        new() { Id = "crate_iron", Name = "Iron Bait Crate", Kind = "crate", Price = 0, Icon = "crate_iron", Desc = "Good bait from the islands you know." },
        new() { Id = "crate_gold", Name = "Golden Bait Crate", Kind = "crate", Price = 0, Icon = "crate_gold", Desc = "The best bait money can buy. Sometimes a charm as well." },
        new() { Id = "crate_star", Name = "Starlit Bait Crate", Kind = "crate", Price = 0, Icon = "crate_star", Desc = "Rare bait, and something special every time." },
        new() { Id = "firework", Name = "Firework", Kind = "fun", Price = 60, Shop = "pip,nalu,hana,orla", Icon = "rocket", Desc = "Whoosh... BANG! Best at night, with friends." },
        new() { Id = "shard", Name = "Lens Shard", Kind = "key", Price = 0, Icon = "shard", Desc = "A glowing piece of the lighthouse lens." },
        new() { Id = "relic", Name = "Enchantment Stone", Kind = "relic", Price = 5000, Shop = "moon,orla,willa", Icon = "relic", Desc = "Use it at the Enchanting Altar in Willowmere to give your rod a random enchantment." },
    };

    public static readonly List<BoatDef> Boats = new()
    {
        new() { Id = "rowboat", Name = "Rowboat", Price = 0, Speed = 125, Shop = "start", Color = "a8784a", Desc = "Your trusty little rowboat." },
        new() { Id = "kayak", Name = "Sea Kayak", Price = 800, Speed = 145, Shop = "tobias", Color = "e8603a", Desc = "Light, nippy and great for exploring." },
        new() { Id = "sailboat", Name = "Sailboat", Price = 3600, Speed = 175, Shop = "tobias", Color = "f0f0e8", Desc = "Catches the wind. Much faster!" },
        new() { Id = "skiff", Name = "Motor Skiff", Price = 15000, Speed = 215, Shop = "tobias", Color = "f0f0e8", Desc = "Putt-putt-putt! A little cabin and a big motor." },
        new() { Id = "icebreaker", Name = "Icebreaker", Price = 24000, Speed = 200, Shop = "yuki", Color = "c83a3a", Desc = "Built for northern seas. Cozy cabin, hot cocoa included." },
        new() { Id = "swan", Name = "Swan Boat", Price = 18000, Speed = 195, Shop = "moon", Color = "ffffff", Desc = "Graceful, fast and extremely fancy." },
        new() { Id = "gondola", Name = "Starlight Gondola", Price = 85000, Speed = 240, Shop = "orla", Color = "2a2440", Desc = "Glides like a whisper of starlight. The fastest boat on the isles." },
        new() { Id = "dragonboat", Name = "Dragon Boat", Price = 0, Speed = 225, Shop = "level", Color = "d83a3a", Desc = "Carved for the festival races. Roars. (That's you. You have to roar.)" },
        new() { Id = "ghostship", Name = "The Last Laugh", Price = 0, Speed = 232, Shop = "quest", Color = "5a7a78", Desc = "Captain Bones' old ship. It barely touches the water." },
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
    public static readonly int[] BagPrices = { 0, 400, 2000, 8000, 26000, 75000 };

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
        new() { Id = "kasa", Name = "Reed Kasa", Unlock = "Complete the Lotus Springs page." },
        new() { Id = "witch", Name = "Witch Hat", Unlock = "Finish Willa's request on Hollow Reach." },
        new() { Id = "pirate", Name = "Pirate Hat", Unlock = "Dig up 5 treasure maps." },
        new() { Id = "shark", Name = "Shark Cap", Unlock = "Reach level 16." },
        new() { Id = "flame", Name = "Flame Hair", Unlock = "Complete the Ember Caldera page." },
        new() { Id = "diver", Name = "Diving Helmet", Unlock = "Reach level 24." },
        new() { Id = "laurel", Name = "Golden Laurel", Unlock = "Complete the Sunken City page." },
        new() { Id = "cat", Name = "Cat Ears", Unlock = "Win it at an arcade." },
        new() { Id = "halo", Name = "Halo", Unlock = "Beat all the sea legends." },
    };

    public static readonly string[] HairStyles = { "short", "long", "bun", "spiky", "ponytail", "braids", "curly", "mohawk", "bald" };
    public static readonly string[] Extras = { "none", "glasses", "shades", "freckles", "beard", "mustache", "patch" };

    public static readonly List<OutfitDef> Outfits = new()
    {
        new() { Id = "plain", Name = "T-Shirt", Unlock = "" },
        new() { Id = "overalls", Name = "Overalls", Unlock = "" },
        new() { Id = "stripes", Name = "Sailor Stripes", Unlock = "" },
        new() { Id = "hoodie", Name = "Hoodie", Unlock = "" },
        new() { Id = "vest", Name = "Angler Vest", Unlock = "Reach level 5." },
        new() { Id = "flowers", Name = "Island Shirt", Unlock = "Reach Coral Cay." },
        new() { Id = "kimono", Name = "Festival Kimono", Unlock = "Finish Hana's request on Lantern Isle." },
        new() { Id = "coat", Name = "Captain's Coat", Unlock = "Reach level 12." },
        new() { Id = "diver", Name = "Diving Suit", Unlock = "Finish Atlas's request in Old Thalassa." },
        new() { Id = "robe", Name = "Star Robe", Unlock = "Reach level 20." },
        new() { Id = "knight", Name = "Tide Knight", Unlock = "Beat 3 sea legends." },
        new() { Id = "starry", Name = "Starlit Shirt", Unlock = "Reach level 30." },
    };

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
        new() { Id = "z_lotus", Zone = "lotus", Title = "Lotus Springs Complete", Coins = 1800, Item = "hat:kasa" },
        new() { Id = "z_ghost", Zone = "ghost", Title = "Ghostlight Pools Complete", Coins = 3500, Item = "bait:gravemoss:15" },
        new() { Id = "z_crystal", Zone = "crystal", Title = "Crystal Grotto Complete", Coins = 4000, Item = "item:relic:2" },
        new() { Id = "z_deep", Zone = "deep", Title = "Deep Blue Complete", Coins = 3000, Item = "item:fog_charm:1" },
        new() { Id = "z_lava", Zone = "lava", Title = "Ember Caldera Complete", Coins = 5000, Item = "hat:flame" },
        new() { Id = "z_abyss", Zone = "abyss", Title = "Abyss Trench Complete", Coins = 8000, Item = "item:star_charm:2" },
        new() { Id = "z_starfall", Zone = "starfall", Title = "Starfall Pool Complete", Coins = 12000, Item = "hat:crown" },
        new() { Id = "z_ruins", Zone = "ruins", Title = "Sunken City Complete", Coins = 16000, Item = "hat:laurel" },
        new() { Id = "z_legend", Zone = "legend", Title = "All Sea Legends", Coins = 25000, Item = "rod:leviathan" },
        new() { Id = "m10", Species = 10, Title = "10 Species", Coins = 250, Item = "bait:worm:20" },
        new() { Id = "m25", Species = 25, Title = "25 Species", Coins = 800, Item = "hat:frog" },
        new() { Id = "m40", Species = 40, Title = "40 Species", Coins = 2000, Item = "bag:free" },
        new() { Id = "m50", Species = 50, Title = "50 Species", Coins = 3000, Item = "item:relic:1" },
        new() { Id = "m55", Species = 55, Title = "55 Species", Coins = 5000, Item = "bait:golden:10" },
        new() { Id = "m70", Species = 70, Title = "70 Species", Coins = 10000, Item = "rod:collector" },
        new() { Id = "m90", Species = 90, Title = "90 Species", Coins = 20000, Item = "item:relic:3" },
        new() { Id = "m110", Species = 110, Title = "110 Species", Coins = 40000, Item = "item:relic:5" },
        new() { Id = "m150", Species = 150, Title = "150 Species", Coins = 60000, Item = "item:relic:6" },
        new() { Id = "mall", Species = FishData.All.Count, Title = "Every Species!", Coins = 100000, Item = "item:star_charm:5" },
    };

    public static readonly Dictionary<string, RodDef> RodById = Rods.ToDictionary(r => r.Id);
    public static readonly Dictionary<string, BaitDef> BaitById = Baits.ToDictionary(r => r.Id);
    public static readonly Dictionary<string, ItemDef> ItemById = Consumables.ToDictionary(r => r.Id);
    public static readonly Dictionary<string, BoatDef> BoatById = Boats.ToDictionary(r => r.Id);
    public static readonly Dictionary<string, HatDef> HatById = Hats.ToDictionary(r => r.Id);
    public static readonly Dictionary<string, OutfitDef> OutfitById = Outfits.ToDictionary(r => r.Id);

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
        ["Blossom"] = (1.8f, 0, "ffb0d0"),
        ["Ghostly"] = (2.0f, 0, "90f0d0"),
        ["Ancient"] = (2.6f, 0, "e0c070"),
        ["Rainbow"] = (5.0f, 3, "ff78c8"),
        ["Celestial"] = (8.0f, 0.4, "fff4b0"),
    };

    /// <summary>
    /// What to save up for: the cheapest rod in a shop that holds more than anything you own.
    /// (Side-grades like the Clover Rod and secret rods never count.)
    /// </summary>
    public static RodDef NextRod(Profile p)
    {
        float top = p.Rods.Where(RodById.ContainsKey).Select(r => RodById[r].MaxKg).DefaultIfEmpty(0).Max();
        return Rods.Where(r => r.Price > 0 && !r.Secret && r.Shop is not ("quest" or "story" or "arcade" or "secret" or "level") && !p.Rods.Contains(r.Id) && r.MaxKg > top)
            .OrderBy(r => r.Price).FirstOrDefault();
    }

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
        "fen" => "Fen (Mossy Marsh)",
        "hana" => "Hana (Lantern Isle)",
        "willa" => "Willa (Hollow Reach)",
        "bones" => "Captain Bones (Hollow Reach)",
        "thalia" => "Thalia (Old Thalassa)",
        "olive" => "Olive (Willowmere farm)",
        "coco" => "Coco (Coral Cay)",
        "arcade" => "Arcade prize (Coral Cay, Lantern Isle)",
        "hidden" => "Hidden somewhere on the isles",
        "quest" => "Quest reward",
        "story" => "Story reward",
        "level" => "Reach level 25",
        "start" => "You start with it",
        _ => "???",
    };
}

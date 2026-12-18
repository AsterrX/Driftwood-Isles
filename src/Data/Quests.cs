namespace Driftwood;

public sealed class Objective
{
    public string Type;   // deliver, find, enchant, catch_mutation, catch_rarity, derby, catch_any, catch_species, catch_zone, catch_night_zone, catch_heavy, sell_coins, buy_rod, talk, have_item
    public string Target;
    public int Count = 1;
}

public sealed class QuestDef
{
    public string Id, Giver, Title, Summary;
    public string[] Offer, Done, Requires = Array.Empty<string>();
    public Objective[] Objectives;
    public int Coins, Xp;
    public string[] Items = Array.Empty<string>();
    public string[] StartItems = Array.Empty<string>();
    public bool Main;
    public int Shards;   // only offered once this many Lens Shards are found
}

public static partial class Quests
{
    public static readonly List<QuestDef> All = new()
    {
        // ======================= MAIN STORY =======================
        new() { Id = "first_cast", Giver = "tobias", Main = true, Title = "A New Angler",
            Summary = "Catch 3 fish anywhere. Hold SPACE near water to cast!",
            Offer = new[] {
                "Ahoy there! You must be the new angler everyone's talking about. Welcome to Driftwood Isles!",
                "See that dark tower far to the north-west? The Starfall Lighthouse. It went dark long ago, and the isles have felt a bit gloomy ever since.",
                "Folks say only a true angler could ever light it again. Let's start small, eh? Catch me 3 fish." },
            Done = new[] { "Ha! A natural! Keep that up and you'll be a legend in no time." },
            Objectives = new[] { new Objective { Type = "catch_any", Count = 3 } },
            Coins = 60, Xp = 20, Items = new[] { "bait:worm:10" } },

        new() { Id = "gear_up", Giver = "pip", Main = true, Title = "Gear Up", Requires = new[] { "first_cast" },
            Summary = "Buy any new rod from Pip's Tackle.",
            Offer = new[] {
                "Hiya! Tobias says you're the new angler. Cute twig! It won't hold much, though.",
                "Every rod has a MAX WEIGHT. Hook a fish heavier than that and SNAP! There goes your line.",
                "Sell some fish to Marla, then come buy a real rod from me. The Bamboo Rod is a great start." },
            Done = new[] { "Now THAT is a rod. Take some shrimp too, rare fish love them." },
            Objectives = new[] { new Objective { Type = "buy_rod", Count = 1 } },
            Coins = 50, Xp = 30, Items = new[] { "bait:shrimp:5" } },

        new() { Id = "market_day", Giver = "marla", Main = true, Title = "Market Day", Requires = new[] { "first_cast" },
            Summary = "Sell fish worth 150 coins at any fish buyer.",
            Offer = new[] {
                "Fresh fish? Lovely! I buy anything that swims. And most things that don't.",
                "Sell me fish worth 150 coins and I'll throw in a little something extra." },
            Done = new[] { "Pleasure doing business! Here, a cup of my famous Lucky Tea." },
            Objectives = new[] { new Objective { Type = "sell_coins", Count = 150 } },
            Coins = 100, Xp = 30, Items = new[] { "item:luck_tea:1" } },

        new() { Id = "set_sail", Giver = "tobias", Main = true, Title = "Set Sail", Requires = new[] { "gear_up" },
            Summary = "Take your rowboat to Mossy Marsh (south-west) and talk to Fen.",
            Offer = new[] {
                "A proper rod! Now you're ready to see the world.",
                "Your rowboat is tied up at the end of this dock. Walk up to it and press E to climb in. Press E next to any shore or dock to hop out.",
                "Sail south-west to Mossy Marsh. My old friend Fen lives there. Tell 'em Tobias sent you!" },
            Done = new[] { "" },
            Objectives = new[] { new Objective { Type = "talk", Target = "fen" } },
            Coins = 150, Xp = 50 },

        new() { Id = "marsh_light", Giver = "fen", Main = true, Title = "The Marsh Shard", Requires = new[] { "set_sail" },
            Summary = "Catch a Wisp Fish in the Mossy Marsh pools. They only bite at night.",
            Offer = new[] {
                "Tobias sent you? Then I'll tell you a secret. It's about the lighthouse.",
                "The lighthouse lens shattered into four glowing shards. One of them fell into my marsh.",
                "I'm sure a Wisp Fish swallowed it! They only come out at night. Catch one for me?" },
            Done = new[] {
                "A Lens Shard! Three more: Coral Cay, Frostpine, Ember Rock. Then see the keeper on Starfall Atoll." },
            Objectives = new[] { new Objective { Type = "catch_species", Target = "wisp_fish" } },
            Coins = 300, Xp = 120, Items = new[] { "item:shard:1" } },

        new() { Id = "reef_song", Giver = "nalu", Main = true, Title = "The Reef Shard", Requires = new[] { "set_sail" },
            Summary = "On Coral Cay: catch a Pearl Clownfish and a Rainbow Parrotfish.",
            Offer = new[] {
                "Aloha, traveller! Welcome to Coral Cay, the warmest island around.",
                "A glowing shard sank into our lagoon years ago. The Pearl Clownfish keep it safe in their anemone...",
                "...and the Rainbow Parrotfish nibble around it. Catch one of each and I bet the shard turns up!" },
            Done = new[] { "Look! It was tangled in the anemone the whole time. Here, it's yours!" },
            Objectives = new[] {
                new Objective { Type = "catch_species", Target = "pearl_clownfish" },
                new Objective { Type = "catch_species", Target = "rainbow_parrotfish" } },
            Coins = 500, Xp = 160, Items = new[] { "item:shard:1" } },

        new() { Id = "frozen_glow", Giver = "yuki", Main = true, Title = "The Frozen Shard", Requires = new[] { "set_sail" },
            Summary = "On Frostpine: catch an Aurora Salmon at night. Needs a rod that holds 15 kg+.",
            Offer = new[] {
                "Oh! A visitor. Welcome to Frostpine. Mind the ice.",
                "A shard fell through the ice of our lake. On some nights it lights up the whole sky.",
                "The Aurora Salmon swim right through that light. Catch one at night and the shard may come with it." },
            Done = new[] { "It was frozen to its scales! Here. It's warmer than it looks." },
            Objectives = new[] { new Objective { Type = "catch_species", Target = "aurora_salmon" } },
            Coins = 800, Xp = 200, Items = new[] { "item:shard:1" } },

        new() { Id = "ember_heart", Giver = "cinder", Main = true, Title = "The Ember Shard", Requires = new[] { "set_sail" },
            Summary = "On Ember Rock: catch an Obsidian Crab from the lava. Needs a heat-proof rod.",
            Offer = new[] {
                "Lava fishing? Not with that rod, friend. Your line would melt in a second.",
                "A shard fell into the caldera. The Obsidian Crabs carry it around like a treasure.",
                "I forge Magma Rods. Buy one, catch an Obsidian Crab, and the shard is yours." },
            Done = new[] { "Ha! The crab let go of it. Here, careful, it's still hot." },
            Objectives = new[] { new Objective { Type = "catch_species", Target = "obsidian_crab" } },
            Coins = 1200, Xp = 260, Items = new[] { "item:shard:1" } },

        new() { Id = "the_lighthouse", Giver = "orla", Main = true, Title = "Light the Lighthouse", Requires = new[] { "set_sail" },
            Summary = "Bring all 4 Lens Shards to Orla on Starfall Atoll.",
            Offer = new[] {
                "A visitor! Nobody has sailed to Starfall Atoll in years.",
                "I'm Orla, keeper of this old lighthouse. Without its lens, it's just a sad, dark tower.",
                "If you find all four Lens Shards, bring them to me and we'll light it together." },
            Done = new[] {
                "One... two... three... FOUR! They fit perfectly!",
                "Look! The lighthouse shines again! Its light reaches every island!" },
            Objectives = new[] { new Objective { Type = "have_item", Target = "shard", Count = 4 } },
            Coins = 3000, Xp = 500 },

        new() { Id = "starfall", Giver = "orla", Main = true, Title = "The Starfall Koi", Requires = new[] { "the_lighthouse" },
            Summary = "Catch the legendary Starfall Koi in the Starfall Pool at night.",
            Offer = new[] {
                "Do you see that? The pool is glowing again. That means...",
                "The Starfall Koi has returned! It only rises at night, and it is very, very rare.",
                "Catch it, and every angler on these isles will remember your name." },
            Done = new[] {
                "You did it! The Starfall Koi! I never thought I'd see one in my lifetime.",
                "Take this rod. It was made from the very star that fell here. You've earned it, legend." },
            Objectives = new[] { new Objective { Type = "catch_species", Target = "starfall_koi" } },
            Coins = 10000, Xp = 1500, Items = new[] { "rod:starlight" } },

        // ======================= SIDE QUESTS =======================
        new() { Id = "pond_life", Giver = "pip", Title = "Pond Life", Requires = new[] { "gear_up" },
            Summary = "Catch 5 fish from the Lily Pond in Willowmere.",
            Offer = new[] { "The Lily Pond is full of cute little fish. Catch 5 of them and I'll give you some Glowworms!" },
            Done = new[] { "Wonderful! Glowworms make rare fish bite more often." },
            Objectives = new[] { new Objective { Type = "catch_zone", Target = "pond", Count = 5 } },
            Coins = 80, Xp = 60, Items = new[] { "bait:glow:5" } },

        new() { Id = "big_one", Giver = "marla", Title = "The Big One", Requires = new[] { "market_day" },
            Summary = "Catch any fish heavier than 10 kg.",
            Offer = new[] { "My customers want a BIG fish. Bring me something over 10 kilos. You'll need a strong rod!" },
            Done = new[] { "Now that's a whopper! The whole village will talk about it." },
            Objectives = new[] { new Objective { Type = "catch_heavy", Count = 10 } },
            Coins = 400, Xp = 100 },

        new() { Id = "odd_request", Giver = "marla", Title = "An Odd Request", Requires = new[] { "big_one" },
            Summary = "Fish up 3 Old Boots. (Don't ask.)",
            Offer = new[] { "Okay, this is strange. A collector wants old boots. Three of them. Fish some up for me?" },
            Done = new[] { "Three soggy boots! Thank you, I think. He paid with this odd bait..." },
            Objectives = new[] { new Objective { Type = "catch_species", Target = "old_boot", Count = 3 } },
            Coins = 250, Xp = 80, Items = new[] { "bait:mystery:3" } },

        new() { Id = "night_crawlers", Giver = "fen", Title = "Night Crawlers", Requires = new[] { "marsh_light" },
            Summary = "Catch 3 fish in the Mossy Marsh at night.",
            Offer = new[] { "The marsh comes alive at night. Catch 3 fish here after dark and I'll share my tea." },
            Done = new[] { "Spooky and fun, right? Here's some Lucky Tea." },
            Objectives = new[] { new Objective { Type = "catch_night_zone", Target = "marsh", Count = 3 } },
            Coins = 300, Xp = 120, Items = new[] { "item:luck_tea:2" } },

        new() { Id = "reef_census", Giver = "nalu", Title = "Reef Census", Requires = new[] { "reef_song" },
            Summary = "Catch 6 fish in the Coral Lagoon.",
            Offer = new[] { "I'm counting the reef fish this year. Help me out? Catch 6 from the lagoon." },
            Done = new[] { "Thanks! The reef is healthy and happy. Have some Reef Squid." },
            Objectives = new[] { new Objective { Type = "catch_zone", Target = "reef", Count = 6 } },
            Coins = 800, Xp = 160, Items = new[] { "bait:reef:5" } },

        new() { Id = "ice_fisher", Giver = "yuki", Title = "Ice Fisher", Requires = new[] { "frozen_glow" },
            Summary = "Catch 5 fish in Frostpine Lake.",
            Offer = new[] { "Ice fishing is the best fishing. Catch 5 from the lake and I'll share my Frost Grubs." },
            Done = new[] { "You're a natural ice fisher! Here you go." },
            Objectives = new[] { new Objective { Type = "catch_zone", Target = "frost", Count = 5 } },
            Coins = 600, Xp = 180, Items = new[] { "bait:frostgrub:10" } },

        new() { Id = "hot_streak", Giver = "cinder", Title = "Hot Streak", Requires = new[] { "ember_heart" },
            Summary = "Catch 3 fish from the Ember Caldera lava.",
            Offer = new[] { "Now that you've got a Magma Rod, show me what you can do. 3 lava fish!" },
            Done = new[] { "Sizzling! You're a proper lava angler now." },
            Objectives = new[] { new Objective { Type = "catch_zone", Target = "lava", Count = 3 } },
            Coins = 2000, Xp = 300 },

        new() { Id = "deep_thoughts", Giver = "orla", Title = "Deep Thoughts", Requires = new[] { "the_lighthouse" },
            Summary = "Catch 3 fish in the Abyss Trench (east sea). Needs a very strong rod.",
            Offer = new[] { "The lighthouse light reaches the Abyss Trench now. Strange things live down there. Catch 3 for me?" },
            Done = new[] { "Incredible. You've seen the bottom of the world!" },
            Objectives = new[] { new Objective { Type = "catch_zone", Target = "abyss", Count = 3 } },
            Coins = 6000, Xp = 600 },
    };

    public static readonly List<QuestDef> Interactive = new()
    {
        new() { Id = "rod_whisperer", Giver = "pip", Title = "Rod Whisperer", Requires = new[] { "gear_up" }, Shards = 3,
            Summary = "Use the Enchantment Stone at the Enchanting Altar (north of the Lily Pond, Willowmere).",
            Offer = new[] {
                "Did you feel that? Ever since you found those Lens Shards, the old altar behind the Lily Pond has been humming!",
                "It's awake again, and that means rods can be ENCHANTED. Bring an Enchantment Stone to the altar and press E.",
                "Here, take my only stone. Each one gives your equipped rod a random enchantment. Some are VERY rare!" },
            Done = new[] { "Ooh, I can feel the magic from here! Stones turn up in sunken treasure chests, and a merchant on Starfall Atoll sells them at night." },
            Objectives = new[] { new Objective { Type = "enchant", Count = 1 } },
            StartItems = new[] { "item:relic:1" }, Coins = 150, Xp = 80 },

        new() { Id = "special_delivery", Giver = "marla", Title = "Special Delivery", Requires = new[] { "market_day" },
            Summary = "Bring Marla 2 Lily Perch and 1 Sunny Snapper (they must be in your bag).",
            Offer = new[] { "Big order today! The inn wants 2 Lily Perch and a Sunny Snapper.", "Catch them, keep them in your bag, and bring them to me. I'll pay double!" },
            Done = new[] { "Perfect, still fresh! Here's your pay, plus a little extra." },
            Objectives = new[] {
                new Objective { Type = "deliver", Target = "lily_perch", Count = 2 },
                new Objective { Type = "deliver", Target = "sunny_snapper", Count = 1 } },
            Coins = 300, Xp = 90, Items = new[] { "item:coffee:2" } },

        new() { Id = "fishing_derby", Giver = "tobias", Title = "The Fishing Derby", Requires = new[] { "gear_up" },
            Summary = "Catch 12 kg of fish in total within 3 minutes! Talk to Tobias to try again if time runs out.",
            Offer = new[] { "It's derby season! Every year we see who can haul in the most fish, fast.", "You'll have 3 minutes to catch 12 kilos of fish in total. Ready... set..." },
            Done = new[] { "HA! What a haul! You're the derby champion this year!" },
            Objectives = new[] { new Objective { Type = "derby", Count = 12 } },
            Coins = 600, Xp = 200, Items = new[] { "bait:golden:3" } },

        new() { Id = "lost_necklace", Giver = "nalu", Title = "The Lost Necklace", Requires = new[] { "set_sail" },
            Summary = "Find Nalu's pearl necklace. It washed up somewhere on Coral Cay's beaches.",
            Offer = new[] { "Oh no, oh no... My grandma's pearl necklace! A wave took it this morning.", "It must have washed up somewhere on the beach. It sparkles! Could you look for it?" },
            Done = new[] { "You found it! Thank you! Take this, it was buried with the necklace's box." },
            Objectives = new[] { new Objective { Type = "find", Target = "necklace", Count = 1 } },
            Coins = 400, Xp = 120, Items = new[] { "bait:reef:5" } },

        new() { Id = "marsh_lights", Giver = "fen", Title = "Lights in the Marsh", Requires = new[] { "marsh_light" },
            Summary = "At night, light the 3 old marsh lamps around Mossy Marsh.",
            Offer = new[] { "The old marsh lamps went out years ago. Travellers get lost in the dark.", "Light all three at night for me? They glow with wisp-light once they're lit." },
            Done = new[] { "Look at that glow! The marsh feels safe again. Thank you, friend." },
            Objectives = new[] { new Objective { Type = "find", Target = "marsh_lamp", Count = 3 } },
            Coins = 500, Xp = 150, Items = new[] { "bait:glow:10" } },

        new() { Id = "frozen_treasure", Giver = "yuki", Title = "Frozen Treasure", Requires = new[] { "frozen_glow" },
            Summary = "Catch any fish with a mutation (Shiny, Golden, Frosty...).",
            Offer = new[] { "I collect special fish. The ones that shimmer and glow!", "Catch any mutated fish and show me. Mutations are rare, so bring good bait!" },
            Done = new[] { "Ooh, look at it shine! Here, an Enchantment Stone I found frozen in the ice." },
            Objectives = new[] { new Objective { Type = "catch_mutation", Count = 1 } },
            Coins = 700, Xp = 200, Items = new[] { "item:relic:1" } },

        new() { Id = "fuel_forge", Giver = "cinder", Title = "Fuel the Forge", Requires = new[] { "ember_heart" },
            Summary = "Bring Cinder 3 Ember Guppies (in your bag) to fuel the forge.",
            Offer = new[] { "My forge is cooling down. Ember Guppies burn hotter than coal.", "Bring me three, and I'll forge you something nice." },
            Done = new[] { "Sizzling! The forge roars again. Here, take these." },
            Objectives = new[] { new Objective { Type = "deliver", Target = "ember_guppy", Count = 3 } },
            Coins = 1800, Xp = 250, Items = new[] { "item:relic:2" } },

        new() { Id = "stargazing", Giver = "orla", Title = "Stargazing", Requires = new[] { "the_lighthouse" },
            Summary = "At night, read the 3 constellation stones around Starfall Atoll.",
            Offer = new[] { "Three ancient stones stand on this atoll. At night, their constellations glow.", "Read all three and tell me what you see. It's a very old map of the sky." },
            Done = new[] { "The Koi, the Whale and the Crown... the old star map! Take this charm, star-reader." },
            Objectives = new[] { new Objective { Type = "find", Target = "star_stone", Count = 3 } },
            Coins = 2500, Xp = 300, Items = new[] { "item:star_charm:1", "item:relic:1" } },

        new() { Id = "rare_hunt", Giver = "orla", Title = "The Rare Hunt", Requires = new[] { "stargazing" },
            Summary = "Catch a Mythic, Exotic or Secret fish anywhere.",
            Offer = new[] { "You've seen the stars. Now find something even rarer.", "Catch a Mythic fish, or something rarer still. Few anglers ever do." },
            Done = new[] { "Unbelievable... You truly are a legend of the isles." },
            Objectives = new[] { new Objective { Type = "catch_rarity", Target = "Mythic", Count = 1 } },
            Coins = 25000, Xp = 2000, Items = new[] { "item:relic:3" } },
    };

    public static readonly Dictionary<string, QuestDef> ById;

    static Quests()
    {
        All.AddRange(Interactive);
        Listed = All.Concat(Voyage).Select(q => q.Id).ToArray();
        AddVoyage();
        ById = All.ToDictionary(q => q.Id);
    }

    /// <summary>The quest in one breath: what its giver says when offering it.</summary>
    public static readonly Dictionary<string, string> Pitch = new()
    {
        ["first_cast"] = "New here? Catch me three fish and we'll talk.",
        ["gear_up"] = "Cute twig! Fetch yourself a real rod.",
        ["market_day"] = "I buy anything that swims. Sell me some!",
        ["set_sail"] = "Take the rowboat to my friend Fen, south-west of here.",
        ["marsh_light"] = "A wisp fish swallowed a piece of the lighthouse. It bites at night.",
        ["reef_song"] = "These two guard a glowing shard in our lagoon.",
        ["frozen_glow"] = "The aurora salmon sleep beside a shard. They rise at night.",
        ["ember_heart"] = "The crabs in the lava carry a shard. You'll need a heat-proof rod.",
        ["the_lighthouse"] = "Bring me all four shards and we'll light it again.",
        ["starfall"] = "The Starfall Koi is back! It only rises at night.",
        ["pond_life"] = "The Lily Pond is full of cuties. Catch five!",
        ["big_one"] = "My customers want a BIG one.",
        ["odd_request"] = "Don't ask. I need old boots.",
        ["night_crawlers"] = "The marsh wakes up after dark.",
        ["reef_census"] = "Help me count the reef fish?",
        ["ice_fisher"] = "Ice fishing is the best fishing.",
        ["hot_streak"] = "Show me what that rod can do!",
        ["deep_thoughts"] = "Something stirs in the trench, far east.",
        ["rod_whisperer"] = "The old altar is humming! Take my stone to it.",
        ["special_delivery"] = "The inn is hungry. Bring these in your bag!",
        ["fishing_derby"] = "Three minutes, as many kilos as you can. Ready?",
        ["lost_necklace"] = "Grandma's necklace washed up on our beach somewhere!",
        ["marsh_lights"] = "Light the three old lamps for me, at night.",
        ["frozen_treasure"] = "I collect fish that shimmer. Find me one!",
        ["fuel_forge"] = "My forge is going cold. These burn hotter than coal.",
        ["stargazing"] = "Three stones glow at night. Read them all.",
        ["rare_hunt"] = "Now find something truly rare.",
    };

    public static string ObjectiveText(Objective o)
    {
        switch (o.Type)
        {
            case "catch_any": return $"Catch {o.Count} fish";
            case "catch_species":
                var f = FishData.ById[o.Target];
                return o.Count > 1 ? $"Catch {o.Count}x {f.Name}" : $"Catch a {f.Name}";
            case "catch_zone": return $"Catch {o.Count} fish in {FishData.ZoneById[o.Target].Name}";
            case "catch_night_zone": return $"Catch {o.Count} at night in {FishData.ZoneById[o.Target].Name}";
            case "catch_heavy": return $"Catch a fish over {o.Count} kg";
            case "sell_coins": return $"Sell fish worth {o.Count}c";
            case "buy_rod": return "Buy a new rod";
            case "talk": return $"Talk to {Npcs.Name(o.Target)}";
            case "have_item": return $"Bring {o.Count} Lens Shards";
            case "deliver": return $"Bring {o.Count}x {FishData.ById[o.Target].Name}";
            case "find": return FindText(o.Target, o.Count);
            case "legend": return $"Win against {FishData.ById[o.Target].Name}";
            case "dig": return "Dig up a treasure";
            case "firework": return $"Launch {o.Count} fireworks";
            case "enchant": return "Enchant your rod at the altar";
            case "catch_mutation": return "Catch a mutated fish";
            case "catch_rarity": return $"Catch a {o.Target} (or rarer) fish";
            case "derby": return $"Catch {o.Count} kg of fish in 3 minutes";
        }
        return o.Type;
    }
}

public static class Npcs
{
    public static string Name(string key) => key switch
    {
        "tobias" => "Old Tobias",
        "pip" => "Pip",
        "marla" => "Marla",
        "fen" => "Fen",
        "nalu" => "Nalu",
        "yuki" => "Yuki",
        "cinder" => "Cinder",
        "orla" => "Orla",
        "moon" => "Moon Merchant",
        "hana" => "Hana", "taro" => "Taro", "willa" => "Willa", "bones" => "Captain Bones", "thalia" => "Thalia", "atlas" => "Atlas",
        "gnomeking" => "Gnome King",
        "nib" => "Nib", "wren" => "Wren", "bram" => "Bram", "moss" => "Moss", "kiki" => "Kiki", "sven" => "Sven", "ash" => "Ash", "lumi" => "Lumi",
        "olive" => "Olive", "rusty" => "Rusty", "dot" => "Dot", "vera" => "Vera", "momo" => "Momo", "coco" => "Coco", "greta" => "Greta", "edda" => "Edda", "robin" => "Robin",
        _ => key,
    };

    /// <summary>What villagers call out when you stop by. Short, so it fits in a bubble.</summary>
    public static readonly Dictionary<string, string[]> Hellos = new()
    {
        ["nib"] = new[] { "Race you to the dock!", "I saw a HUGE fish!", "Biscuit likes me best.", "Kick the ball!" },
        ["wren"] = new[] { "Hold still... got it!", "What a light today.", "I only paint ponds." },
        ["bram"] = new[] { "Mind the hens.", "Nice breeze, eh?", "There's a cave up the hill." },
        ["moss"] = new[] { "Frogs everywhere!", "The knoll has a fine view.", "Cattails make good tea." },
        ["kiki"] = new[] { "Catch me if you can!", "The crabs are fast!", "Goal!" },
        ["sven"] = new[] { "The penguins want your fish.", "Brr. Cocoa?", "The grotto glows blue." },
        ["ash"] = new[] { "Geodes! Knock thrice.", "Hot rocks, cool loot.", "Careful near the fall." },
        ["lumi"] = new[] { "Make a wish!", "Look, the Koi star.", "Fireworks would be nice." },
    };

    public static readonly Dictionary<string, string[]> Chatter = new()
    {
        ["tobias"] = new[] {
            "Rarer fish bite at night, in the rain, and far out at sea.",
            "See those sparkly bubbles in the water? Hotspots! Cast there for better luck.",
            "A perfect cast (stop the bar right at the top) gives a little luck boost.",
            "Your rowboat can take you anywhere. Even if your rod can't handle what lives there yet!" },
        ["pip"] = new[] {
            "Check a rod's MAX KG before you go after big fish!",
            "Bait gets used up when you catch something. Press Q to switch bait.",
            "Charms change the weather. Rain makes fish hungry!" },
        ["marla"] = new[] {
            "Mutated fish are worth a lot more. Golden ones triple the price!",
            "Heavier fish sell for more. Bigger is better!",
            "Favourite a fish in your bag so you never sell it by accident." },
        ["fen"] = new[] {
            "Shh... you'll scare the loaches.",
            "The Bogfather only comes out at night. He's as big as a rowboat!",
            "Marsh fish are slippery. A steady rod helps." },
        ["nalu"] = new[] {
            "The reef fish love the sunshine. Most of them bite by day.",
            "Coral Rods make mutations bloom like flowers.",
            "My cousin swears the open sea quacks at night. Too much coconut water, if you ask me." },
        ["yuki"] = new[] {
            "The lake never fully freezes. The fish like it that way.",
            "Crystal Sturgeon are huge. You'll need a strong rod.",
            "My grandpa lost something shiny up here once. He never did say where." },
        ["cinder"] = new[] {
            "Lava fish sell for a fortune. Worth the burns!",
            "Phoenix Koi rise from the caldera only once in a while.",
            "Magma Grubs are the best bait for lava. Toasty." },
        ["orla"] = new[] {
            "On foggy nights, something ancient stirs in the Abyss Trench.",
            "A merchant only appears here when the moon is out.",
            "The lighthouse light makes sailing at night much easier." },
        ["moon"] = new[] { "Shhh... I only sell under the moon. Browse quietly." },
        ["gnomeking"] = new[] { "Hm? You can see me? How rude. I mean... hello." },
        ["hana"] = new[] {
            "The springs are warm all year. The turtles insist on it.",
            "The Thunder Catfish only bites in the rain. Bring an umbrella.",
            "Keep a streak going with a Sakura Rod and watch it bloom." },
        ["taro"] = new[] {
            "I counted. We have nine hundred fireworks. It's not enough.",
            "Ryu circles the isle. He's shy, but he LOVES rockets.",
            "Two sticks of dango a day. That's the secret." },
        ["willa"] = new[] {
            "Giant's Brew makes your fish heavier. Check your rod first, dear.",
            "The graves are empty, mostly. Everyone's at work.",
            "Headless Seahorse? Harmless. It just wants directions." },
        ["bones"] = new[] {
            "A sailor without a ship is just a fellow with wet socks.",
            "Harpooner's the rod for big game. Fifty kilos and up.",
            "I'd offer you a drink, but it goes right through me." },
        ["thalia"] = new[] {
            "We had streets of pearl once. The crabs kept them very clean.",
            "The Siren Ray sings at night. Don't hum along.",
            "The sea took the city, and the sea gave it back. She's like that." },
        ["atlas"] = new[] {
            "The trench? Been there. Dark. Wet. Ten out of ten.",
            "Something down here has a heartbeat. I can feel it in my boots.",
            "Never trust a clean diving suit." },
        ["olive"] = new[] {
            "My tea grows in the mill's shadow. That's what makes it lucky.",
            "Bram looks after the hens. The hens look after Bram.",
            "There's a spring up in the hills. Follow the water down, I always say." },
        ["rusty"] = new[] {
            "Boots, cans, old rope: I pay half as much again as anyone else.",
            "One mushroom out west has a door in it. I'm not joking.",
            "Nothing's junk. It's just lost." },
        ["vera"] = new[] {
            "Roulette, blackjack or poker, sweetheart? The cards don't care either way.",
            "Single zero on my wheel. I run an honest house.",
            "Stop while you're smiling. That's the only system that works." },
        ["dot"] = new[] {
            "Five games a day win tickets. After that it's just for glory.",
            "The crabs agreed to this. We have a contract.",
            "It's all in the hands here. No luck, no tricks." },
        ["momo"] = new[] {
            "Watch the lanterns closely. They like to be remembered.",
            "Nobody has ever beaten my grandmother's score.",
            "Save your tickets! The top shelf is worth it." },
        ["coco"] = new[] {
            "Mango, papaya, a pinch of sea salt. Don't tell anyone.",
            "The tiny umbrella is the most important part.",
            "Nalu drinks six of these a day. Six!" },
        ["greta"] = new[] {
            "Big fish, low smoke, two days. Thirty kilos or more and I'll pay extra.",
            "The smoke keeps the bears away. And the neighbours.",
            "My sister Edda lives at the top of that mountain. She says it's quiet." },
        ["edda"] = new[] {
            "You walked up here? Good. Sit down, the view is free.",
            "From here you can see weather before it happens.",
            "I carve one rod a year. This year's is a light one." },
        ["robin"] = new[] {
            "Rescue? No, no. I live here now. On purpose. Mostly.",
            "Day 412. Built a better hut. Day 413. Still better.",
            "There's nothing behind the hut. Why would you ask that?" },
    };
}

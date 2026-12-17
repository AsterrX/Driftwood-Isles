namespace Driftwood;

/// <summary>The grand voyage: the chapters between the old islands, and everyone who lives on the new ones.</summary>
public static partial class Quests
{
    static Objective Do(string type, string target = null, int count = 1) => new() { Type = type, Target = target, Count = count };

    static readonly List<QuestDef> Voyage = new()
    {
        // ======================= STORY =======================
        new() { Id = "paper_lights", Giver = "hana", Main = true, Title = "The Paper Lights", Requires = new[] { "reef_song" },
            Summary = "On Lantern Isle: light the 4 spirit lanterns and catch 2 Lantern Carp in the Lotus Springs.",
            Offer = new[] { "The spirit lanterns went dark when the lighthouse did. Light all four, and bring the springs back to life!" },
            Done = new[] { "Look at them glow! Their warmth is drifting north... listen, the ice around Frostpine is cracking!" },
            Objectives = new[] { Do("find", "spirit_lantern", 4), Do("catch_species", "lantern_carp", 2) },
            Coins = 700, Xp = 200, Items = new[] { "bait:mochi:5" } },

        new() { Id = "last_voyage", Giver = "bones", Main = true, Title = "The Last Voyage", Requires = new[] { "frozen_glow" },
            Summary = "On Hollow Reach: find the 4 torn pages of the ship's log, and catch a Phantom Pike.",
            Offer = new[] { "My crew can't rest until the log is whole. Four pages, blown all over this rock. And mind the pike: it ate my pen." },
            Done = new[] { "So that's how it ended... Thank you. We know the way through the ash now, and so do you. Ember Rock lies south-east." },
            Objectives = new[] { Do("find", "log_page", 4), Do("catch_species", "phantom_pike") },
            Coins = 1400, Xp = 300, Items = new[] { "item:relic:1" } },

        new() { Id = "sunken_song", Giver = "thalia", Main = true, Title = "The Sunken Song", Requires = new[] { "starfall" },
            Summary = "In Old Thalassa: wake the 4 tide runes, and catch an Oracle Angelfish and a Titan Lobster.",
            Offer = new[] { "You lit the tower, and my city heard it. Wake the four tide runes, so she can hear us too." },
            Done = new[] { "Listen... do you hear that? That isn't the wind. The Mother of Tides is awake." },
            Objectives = new[] { Do("find", "tide_rune", 4), Do("catch_species", "oracle_angelfish"), Do("catch_species", "titan_lobster") },
            Coins = 15000, Xp = 2500, Items = new[] { "bait:pearl:5" } },

        new() { Id = "mother_tides", Giver = "thalia", Main = true, Title = "Mother of Tides", Requires = new[] { "sunken_song" },
            Summary = "A vast shadow circles Old Thalassa. Cast beside it, and win.",
            Offer = new[] { "She circles the city now, waiting to see who called. Cast beside her shadow. Show her what an angler is." },
            Done = new[] { "She let you win, you know. Or perhaps not. Either way, the sea knows your name now." },
            Objectives = new[] { Do("legend", "mother_of_tides") },
            Coins = 50000, Xp = 6000, Items = new[] { "item:relic:5" } },

        // ======================= THE NEW ISLANDERS =======================
        new() { Id = "old_mossback", Giver = "fen", Title = "The Island That Swims", Requires = new[] { "marsh_light" },
            Summary = "A huge shadow circles in the sea near Mossy Marsh. Cast beside it and win the fight!",
            Offer = new[] { "That shadow out by the marsh? That's no reef. That's Old Mossback. Bring a rod that holds 25 kilos. And patience." },
            Done = new[] { "You beat Old Mossback?! There are eight like that, one for every sea. Sea Legends, we call them." },
            Objectives = new[] { Do("legend", "old_mossback") },
            Coins = 500, Xp = 200, Items = new[] { "item:treasure_map:1" } },

        new() { Id = "x_marks", Giver = "tobias", Title = "X Marks the Spot", Requires = new[] { "marsh_light" },
            Summary = "Use the treasure map from your bag, find the X, and dig there with E.",
            Offer = new[] { "Found this old map in my boot. My digging days are over, but yours aren't! Use it and look for the X." },
            Done = new[] { "Ha! The old fool who drew it could really hide things. (It was me.)" },
            Objectives = new[] { Do("dig") }, StartItems = new[] { "item:treasure_map:1" },
            Coins = 150, Xp = 120, Items = new[] { "item:coffee:1" } },

        new() { Id = "grand_opening", Giver = "taro", Title = "The Grand Opening", Requires = new[] { "paper_lights" },
            Summary = "Launch 3 fireworks and catch 4 fish in the Lotus Springs at night.",
            Offer = new[] { "The lanterns are lit, so the festival is ON! I need rockets in the sky and fish on the grill. Here, take these!" },
            Done = new[] { "BEST. FESTIVAL. EVER. I built you something out of the leftover rockets. It's fine. Probably." },
            Objectives = new[] { Do("firework", null, 3), Do("catch_night_zone", "lotus", 4) }, StartItems = new[] { "item:firework:5" },
            Coins = 900, Xp = 260, Items = new[] { "rod:festival" } },

        new() { Id = "tea_ceremony", Giver = "hana", Title = "The Tea Ceremony", Requires = new[] { "paper_lights" },
            Summary = "Bring Hana a Maiko Koi and 2 Paper Goldfish (in your bag).",
            Offer = new[] { "A proper tea ceremony needs proper guests. A Maiko Koi and two Paper Goldfish, please. They're only visiting!" },
            Done = new[] { "Everyone behaved beautifully. Take this kimono, you've earned a seat at the table." },
            Objectives = new[] { Do("deliver", "maiko_koi"), Do("deliver", "paper_goldfish", 2) },
            Coins = 1100, Xp = 240, Items = new[] { "outfit:kimono" } },

        new() { Id = "witches_brew", Giver = "willa", Title = "Witch's Brew", Requires = new[] { "frozen_glow" },
            Summary = "Bring Willa 2 Pumpkin Puffers and a Wisp Jelly (in your bag). The jelly only bites at night.",
            Offer = new[] { "Double, double... I've run out of puffers. Two of those, one wisp jelly, and don't ask what it's for." },
            Done = new[] { "Perfect. It's soup. It was always going to be soup. Here, you look good in black." },
            Objectives = new[] { Do("deliver", "pumpkin_puffer", 2), Do("deliver", "wisp_jelly") },
            Coins = 1500, Xp = 300, Items = new[] { "hat:witch", "item:giant_brew:2" } },

        new() { Id = "old_rivals", Giver = "bones", Title = "Old Rivals", Requires = new[] { "last_voyage" },
            Summary = "The Drowned Captain circles Hollow Reach. Cast beside his shadow and win. Needs a rod that holds 270 kg.",
            Offer = new[] { "The one who sank us still circles out there, wearing MY hat. Go and fetch him. Keep the hat." },
            Done = new[] { "Three hundred years I've waited to see that face. Take my ship. I shan't be needing her." },
            Objectives = new[] { Do("legend", "the_drowned_captain") },
            Coins = 5000, Xp = 800, Items = new[] { "boat:ghostship" } },

        new() { Id = "the_choir", Giver = "thalia", Title = "The Choir", Requires = new[] { "starfall" },
            Summary = "Catch 8 fish in the Sunken City.",
            Offer = new[] { "The fish here used to sing for the temple. Catch eight, so I can teach them the words again." },
            Done = new[] { "A little flat, but full of heart. These pearls will sing for you, too." },
            Objectives = new[] { Do("catch_zone", "ruins", 8) },
            Coins = 9000, Xp = 1200, Items = new[] { "bait:pearl:10" } },

        new() { Id = "deep_diver", Giver = "atlas", Title = "The Weight of the World", Requires = new[] { "starfall" },
            Summary = "Catch a fish heavier than 1000 kg.",
            Offer = new[] { "I've measured every fish in this city. Not one over a ton! Find me one, anywhere, and I'll retire happy." },
            Done = new[] { "A THOUSAND KILOS! I felt the splash from here. Have my old suit. I'm done with the deep." },
            Objectives = new[] { Do("catch_heavy", null, 1000) },
            Coins = 12000, Xp = 1500, Items = new[] { "outfit:diver" } },
    };

    static void AddVoyage()
    {
        void Needs(string id, params string[] before) => All.First(q => q.Id == id).Requires = before;
        Needs("reef_song", "marsh_light"); Needs("frozen_glow", "paper_lights"); Needs("ember_heart", "last_voyage"); Needs("the_lighthouse", "ember_heart");
        All.First(q => q.Id == "marsh_light").Done = new[] { "A Lens Shard! Three more like it lie behind the wild seas. Hear that? The currents around Coral Cay just calmed down." };
        All.First(q => q.Id == "reef_song").Done = new[] { "Look! It was tangled in the anemone the whole time. Take it! And go see Hana on Lantern Isle, north of here." };
        All.First(q => q.Id == "frozen_glow").Done = new[] { "It was frozen to its scales! West of here the ghost fog is thinning. Captain Bones knows those waters... knew them." };
        All.First(q => q.Id == "ember_heart").Done = new[] { "Ha! The crab let go of it. That's four! Orla keeps the lighthouse on Starfall Atoll, far in the north-west." };
        All.AddRange(Voyage);
        // in the order you'd meet them
        var order = new[] { "first_cast", "gear_up", "market_day", "set_sail", "marsh_light", "reef_song", "paper_lights", "frozen_glow", "last_voyage", "ember_heart", "the_lighthouse", "starfall", "sunken_song", "mother_tides" };
        All.Sort((a, b) => Rank(a).CompareTo(Rank(b)));
        int Rank(QuestDef q) { int i = Array.IndexOf(order, q.Id); return i >= 0 ? i : 100 + Array.IndexOf(Listed, q.Id); }
        foreach (var (id, line) in new[]
        {
            ("marsh_light", "A wisp fish swallowed a piece of the lighthouse. It bites at night."),
            ("paper_lights", "Light my four spirit lanterns, and bring the springs back to life!"),
            ("last_voyage", "Four pages of my log, blown all over this rock. Find them?"),
            ("sunken_song", "Wake the four tide runes, so she can hear us."),
            ("mother_tides", "She circles the city. Cast beside her shadow."),
            ("old_mossback", "See that big shadow near the marsh? Cast right beside it."),
            ("x_marks", "An old treasure map! Use it, find the X, dig."),
            ("grand_opening", "Rockets in the sky, fish on the grill. Help me!"),
            ("tea_ceremony", "I'm missing a few very well-dressed guests."),
            ("witches_brew", "Puffers and a jelly. Don't ask what it's for."),
            ("old_rivals", "He's wearing MY hat. Go and fetch him."),
            ("the_choir", "Catch eight singers for my choir."),
            ("deep_diver", "Find me a fish that weighs a ton. A real ton!"),
        }) Pitch[id] = line;
    }
    static string[] Listed;

    public static string FindText(string group, int n) => group switch
    {
        "necklace" => "Find the pearl necklace", "marsh_lamp" => $"Light {n} marsh lamps at night", "star_stone" => $"Read {n} star stones at night",
        "spirit_lantern" => $"Light {n} spirit lanterns", "log_page" => $"Find {n} torn log pages", "tide_rune" => $"Wake {n} tide runes", _ => "Find it",
    };
}

/// <summary>Things you look for in quests: what they're called, and what they say.</summary>
public sealed record Hunt(string Quest, string Title, string Idle, string Already, string[] Found, string Icon, string Color, bool Night, string NightMsg, string Sound)
{
    public static readonly Dictionary<string, Hunt> All = new()
    {
        ["necklace"] = new("lost_necklace", "Sparkle", "Something sparkles in the sand.", "Nothing more here.", new[] { "You found Nalu's pearl necklace!" }, "sparkle", "ffd24a", false, null, "chest"),
        ["marsh_lamp"] = new("marsh_lights", "Marsh Lamp", "An old, cold marsh lamp. Someone in the marsh might know how to light it.", "This lamp is already glowing.", new[] { "The lamp glows with wisp-light!" }, "excl", "a0ffd0", true, "The wisp-light only catches at night.", "sparkle"),
        ["star_stone"] = new("stargazing", "Star Stone", "An ancient stone carved with stars. The carvings are too faint to read.", "You've already read this stone.", new[] { "Constellation: The Koi", "Constellation: The Whale", "Constellation: The Crown" }, "star", "ffd24a", true, "The constellation only glows at night.", "sparkle"),
        ["spirit_lantern"] = new("paper_lights", "Spirit Lantern", "A stone lantern, cold and dark. Hana at the teahouse might know its story.", "It burns warm and bright.", new[] { "The lantern wakes up!" }, "fire", "ffb060", false, null, "sparkle"),
        ["log_page"] = new("last_voyage", "Torn Page", "A soggy page in old handwriting. It belongs to somebody here.", "Nothing more here.", new[] { "'Day 1. Fair wind, full hold.'", "'Day 9. Fog. The captain is laughing.'", "'Day 12. Something circles the ship.'", "'Day 13. He has taken the hat.'" }, "quest", "e8e0c8", false, null, "page"),
        ["tide_rune"] = new("sunken_song", "Tide Rune", "Waves carved in marble. They feel warm, as if they were waiting for someone.", "The rune hums softly.", new[] { "The rune sings one clear note!" }, "music", "80f0ff", false, null, "sparkle"),
    };
}

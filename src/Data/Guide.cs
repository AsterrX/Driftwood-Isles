namespace Driftwood;

public static class Guide
{
    public static readonly string[] Tabs = { "Basics", "Fishing", "Rods", "Bait", "Enchants", "Isles", "Weather", "Mutations", "Boats", "Bestiary" };

    public static readonly Dictionary<string, string> Pages = new()
    {
        ["Basics"] =
            "Welcome to Driftwood Isles! Catch fish, sell them, upgrade your gear and explore six islands.\n\n" +
            "MOVE: WASD or arrow keys.\nINTERACT: E (talk, read, board boats, pet the cat).\n" +
            "HOTBAR: keys 1-9 and 0 (or the mouse wheel) pick a slot. SPACE uses it: cast with a rod, show off a fish, or use an item like a potion or charm. Add rods, fish and items to the hotbar from your Bag. Right-click a slot to empty it.\n" +
            "MENUS: your Bag, Bestiary, Map and Quests live in the hotbar too (slots 7, 8, 9 and 0 by default) and you can move or remove them like any item. They also have quick keys you can change in Settings > Controls (default: § Bag, B Bestiary, comma Map, J Quests).\n" +
            "Q switches bait. ESC opens the menu.\n\n" +
            "Follow the golden star quests in your quest log. They guide you through the whole story: relight the Starfall Lighthouse!\n\n" +
            "Your game saves automatically every minute and whenever you quit.",
        ["Fishing"] =
            "1. Equip your rod (hotbar slot 1) and face the water.\n" +
            "2. HOLD SPACE (or hold the mouse to aim) to charge a cast, then RELEASE. Stop at the very top for a PERFECT cast and a little luck.\n" +
            "3. Wait for a bite. When '!' appears, press SPACE quickly!\n" +
            "4. Reel minigame: HOLD SPACE/mouse to push the green bar right, let go to drift left. Keep the fish inside the bar until the progress fills.\n\n" +
            "MAX WEIGHT: every rod can only hold fish up to its max kg. Heavier fish will SNAP your line. Upgrade your rod to catch the big ones.\n\n" +
            "HOTSPOTS: sparkling bubbles in the water. Casting into one gives +50% luck and faster bites.\n\n" +
            "You can also fish from your boat!\n\n" +
            "RARITIES: Common, Uncommon, Rare, Epic, Legendary, Mythic... and beyond: EXOTIC and SECRET. These are incredibly rare, fight hard, need very strong rods, and are worth a fortune.",
        ["Weather"] =
            "A full day lasts about 12 minutes. Night is from 20:00 to 6:00.\n\n" +
            "Some fish only bite during the DAY, others only at NIGHT. Your bestiary shows hints for fish you haven't caught.\n\n" +
            "CLEAR: normal fishing.\nCLOUDY: cozy and calm.\nRAIN: fish bite 30% faster. The Storm Swordfish only bites in rain.\n" +
            "FOG: spooky. Something ancient wakes in the Abyss Trench.\nSTARFALL: a rare night of falling stars. Starfall fish go wild.\n\n" +
            "Rest by the campfire in Willowmere to skip to morning, evening or midnight. Charms change the weather instantly.",
        ["Mutations"] =
            "Sometimes a fish is special! Mutations make fish worth a lot more.\n\n" +
            "ALBINO x1.5   SHINY x1.8   GIANT x2 (and much heavier)\nGOLDEN x3   RAINBOW x5 (very rare!)\n\n" +
            "Zone mutations:\nFROSTY x1.7 (Frostpine)   SCORCHED x1.7 (Ember Caldera)\nABYSSAL x2.2 (Abyss Trench)   STARRY x2.5 (Starfall Pool)\n\n" +
            "Luck, the Coral Rod, Reef Squid and the Golden Worm all make mutations more likely.",
        ["Boats"] =
            "Your ROWBOAT waits at the end of Willow Dock. Walk next to it and press E to climb in.\n\n" +
            "Sail with WASD. Press E next to any shore or dock to hop out. Your boat stays where you left it, and you can call it back from any dock.\n\n" +
            "You can visit ANY island right away... but the fish there may be too heavy for your rod!\n\n" +
            "BOATS (fastest last): Rowboat, Sea Kayak, Sailboat & Motor Skiff (Old Tobias), Icebreaker (Yuki), Swan Boat (the moonlit merchant), Starlight Gondola (Orla)... and one very secret boat.\nPick your boat in the Bag (Boats tab).\n\n" +
            "SWIMMING: you can swim in shallow water (light blue), ponds and marsh pools. Deep water, icy lakes and lava need a boat... or common sense. You can't fish while swimming, but some secrets can only be reached by a swimmer!",
        ["Bestiary"] =
            "Every species you catch is recorded in your Bestiary (hotbar 4 or TAB).\n\n" +
            "COMPLETE A PAGE (every fish in a zone) to claim a reward and get +25% luck in that zone forever.\n\n" +
            "MILESTONES: discover 10, 25, 40, 55, 70 and every species for big rewards, including hats and a secret rod.\n\n" +
            "Undiscovered fish show hints: when they bite, the weather they like, and where they live.",
    };

    public const string Enchanting =
        "Rods can be ENCHANTED at the Enchanting Altar, just north-east of the Lily Pond in Willowmere.\n\n" +
        "1. Get an Enchant Relic (quests, treasure chests, the Moon Merchant at night or Orla).\n" +
        "2. Equip the rod you want to enchant.\n3. Press E at the altar and enchant!\n\n" +
        "Each rod keeps its own enchantment. Enchanting again replaces it with a new random one. Rarer enchantments are much stronger:";

    public static readonly (string name, string desc, string fish)[] Islands =
    {
        ("Willowmere", "Your cozy home village. Shops, the fish market, the Lily Pond and Willow Dock.", "Lily Pond, Sunlit Shallows. Start here!"),
        ("Mossy Marsh", "A misty swamp to the south-west, full of murky pools and willow trees.", "Mossy Marsh pools. Recommended: 25 kg+ rod."),
        ("Coral Cay", "A tropical island to the south with a bright coral lagoon.", "Coral Lagoon. Recommended: 70 kg+ rod."),
        ("Frostpine", "A snowy island in the north with a half-frozen lake.", "Frostpine Lake. Recommended: 200 kg+ rod."),
        ("Ember Rock", "A volcano island in the east with a caldera of molten lava.", "Ember Caldera. Needs a HEAT-PROOF rod (450 kg)."),
        ("Starfall Atoll", "A ring of sand far to the north-west. Home of the dark lighthouse.", "Starfall Pool. Recommended: 800 kg+ rod."),
        ("Open sea", "Water between islands. Darker water is deeper.", "Open Sea (300 kg), The Deep Blue (500 kg)."),
        ("Abyss Trench", "A bottomless dark trench in the far east sea.", "Abyss Trench. Recommended: 3000 kg+ rod."),
    };
}

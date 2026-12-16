namespace Driftwood;

public sealed class ZoneDef
{
    public string Id, Name, Island, Desc;
    public int RecommendKg;
    public bool NeedsHeat;
}

public sealed class FishDef
{
    public string Id, Name, Zone, Rarity, Time, Weather, Shape, Pattern, Extras, Desc;
    public int Value, Speed;
    public float WMin, WMax;
    public string[] Colors;
    public bool Junk => Zone == "junk";
}

public static class FishData
{
    public static readonly string[] Rarities = { "Common", "Uncommon", "Rare", "Epic", "Legendary", "Mythic", "Exotic", "Secret" };

    public static readonly Dictionary<string, double> RarityWeight = new()
    {
        ["Common"] = 60, ["Uncommon"] = 26, ["Rare"] = 10, ["Epic"] = 3.4, ["Legendary"] = 0.75, ["Mythic"] = 0.09, ["Exotic"] = 0.02, ["Secret"] = 0.004,
    };

    public static readonly Dictionary<string, double> RarityLuck = new()
    {
        ["Common"] = -0.35, ["Uncommon"] = 0.3, ["Rare"] = 0.8, ["Epic"] = 1.2, ["Legendary"] = 1.6, ["Mythic"] = 2.0, ["Exotic"] = 2.4, ["Secret"] = 2.8,
    };

    public static readonly Dictionary<string, int> RarityXp = new()
    {
        ["Common"] = 6, ["Uncommon"] = 14, ["Rare"] = 35, ["Epic"] = 80, ["Legendary"] = 200, ["Mythic"] = 600, ["Exotic"] = 1500, ["Secret"] = 4000, ["Junk"] = 2,
    };

    public static readonly List<ZoneDef> Zones = new()
    {
        new() { Id = "pond", Name = "Lily Pond", Island = "Willowmere", RecommendKg = 8, Desc = "A calm freshwater pond in Willowmere village." },
        new() { Id = "coast", Name = "Sunlit Shallows", Island = "Every shore", RecommendKg = 10, Desc = "Light, shallow water along every island's shore." },
        new() { Id = "reef", Name = "Coral Lagoon", Island = "Coral Cay", RecommendKg = 70, Desc = "Bright tropical water around Coral Cay." },
        new() { Id = "marsh", Name = "Mossy Marsh", Island = "Mossy Marsh", RecommendKg = 25, Desc = "Murky pools hidden in the southern marsh." },
        new() { Id = "cavern", Name = "Echo Cavern", Island = "Under Willowmere", RecommendKg = 40, Desc = "A still, glowing lake under the highlands." },
        new() { Id = "ocean", Name = "Open Sea", Island = "Between islands", RecommendKg = 300, Desc = "Blue water between the islands. Big fish!" },
        new() { Id = "frost", Name = "Frostpine Lake", Island = "Frostpine", RecommendKg = 200, Desc = "An icy lake on the northern isle." },
        new() { Id = "crystal", Name = "Crystal Grotto", Island = "Under Frostpine", RecommendKg = 350, Desc = "Water so clear the fish seem to float in the air." },
        new() { Id = "deep", Name = "The Deep Blue", Island = "Far from shore", RecommendKg = 500, Desc = "Dark water far from any island." },
        new() { Id = "lava", Name = "Ember Caldera", Island = "Ember Rock", RecommendKg = 450, NeedsHeat = true, Desc = "Molten rock. Needs a heat-proof rod!" },
        new() { Id = "abyss", Name = "Abyss Trench", Island = "East sea", RecommendKg = 3000, Desc = "A bottomless trench in the eastern sea." },
        new() { Id = "starfall", Name = "Starfall Pool", Island = "Starfall Atoll", RecommendKg = 800, Desc = "A glittering lagoon where a star once fell." },
    };

    public static readonly Dictionary<string, ZoneDef> ZoneById = Zones.ToDictionary(z => z.Id);

    // name, zone, rarity, value, minKg, maxKg, time, weather, shape, colors, pattern, speed, extras, description
    static readonly object[][] Raw =
    {
        // ---------------- Lily Pond ----------------
        new object[] { "Pond Minnow", "pond", "Common", 4, 0.05, 0.25, "any", "", "slim", "9fb4a0,e4ecd6,7d9a84", "none", 2, "", "Tiny and curious. Always first to the bait." },
        new object[] { "Sunfish Bream", "pond", "Common", 7, 0.1, 0.7, "day", "", "round", "e0a840,f8e0a0,4a8ab0", "none", 3, "", "Shines like a little sun under the lilies." },
        new object[] { "Lily Perch", "pond", "Common", 10, 0.2, 1.4, "any", "", "fish", "d9b44a,f3e3a0,b8603a", "stripes", 3, "", "Naps beneath lily pads on sunny days." },
        new object[] { "Tadpole Darter", "pond", "Uncommon", 18, 0.01, 0.05, "day", "", "slim", "6a6a4a,a8a880,4a4a30", "none", 7, "", "Zips around so fast it leaves ripples." },
        new object[] { "Mud Carp", "pond", "Uncommon", 24, 1.0, 7.0, "any", "", "round", "8a7a52,c8b98a,6b5a3a", "none", 3, "whiskers", "Slow, heavy and very stubborn." },
        new object[] { "Petal Guppy", "pond", "Uncommon", 30, 0.03, 0.12, "day", "", "slim", "ff9ac1,ffd6e6,ff6fa0", "spots", 6, "", "Its tail looks like a cherry blossom." },
        new object[] { "Moonlit Koi", "pond", "Rare", 85, 2.0, 9.0, "night", "", "fish", "f4f1ea,ffffff,e85a4a", "spots", 5, "", "Only surfaces when the moon is out." },
        new object[] { "Old Whiskers", "pond", "Epic", 240, 8.0, 26.0, "night", "", "round", "6a6a5a,a8a890,4a4a3a", "spots", 6, "whiskers", "The pond's grumpy old catfish. Legend says he's 90." },
        new object[] { "Emperor Koi", "pond", "Legendary", 950, 6.0, 18.0, "day", "", "fish", "ffb52e,fff0c0,ff6a1a", "spots", 8, "", "So regal, the frogs bow when it swims past." },
        // ---------------- Sunlit Shallows ----------------
        new object[] { "Sand Smelt", "coast", "Common", 5, 0.05, 0.3, "any", "", "slim", "c9c3a8,f0ecd8,a89f80", "none", 2, "", "Blends in perfectly with the sandy bottom." },
        new object[] { "Beach Goby", "coast", "Common", 6, 0.02, 0.15, "any", "", "slim", "b08a60,e8d0a8,806040", "spots", 3, "", "Lives in a little burrow with a shrimp roommate." },
        new object[] { "Sunny Snapper", "coast", "Common", 12, 0.5, 3.0, "day", "", "fish", "ef7a5a,ffd0b0,d04a3a", "none", 3, "", "Loves warm water and warmer afternoons." },
        new object[] { "Tide Crab", "coast", "Uncommon", 28, 0.3, 2.0, "any", "", "crab", "e0603a,f6b08a,a8402a", "none", 4, "", "Walks sideways, bites forwards." },
        new object[] { "Seabreeze Bass", "coast", "Uncommon", 32, 1.0, 6.0, "any", "", "fish", "6a9a6a,d8e8c0,4a7a4a", "stripes", 4, "", "A sturdy, dependable fish." },
        new object[] { "Silver Mullet", "coast", "Uncommon", 26, 0.5, 4.0, "day", "", "slim", "b0b8c0,eef0f4,8890a0", "none", 5, "", "Jumps out of the water just to show off." },
        new object[] { "Glass Jelly", "coast", "Rare", 110, 0.2, 1.5, "night", "", "jelly", "a8e0ff,e8f8ff,7ac0f0", "none", 5, "", "Glows softly under the stars." },
        new object[] { "Spiny Puffer", "coast", "Epic", 300, 0.5, 3.0, "any", "", "round", "e8d070,fff4c0,b09040", "spots", 7, "spines", "Puffs up when it's embarrassed." },
        new object[] { "Golden Seahorse", "coast", "Legendary", 1100, 0.05, 0.3, "any", "", "seahorse", "ffc838,fff0a0,e08a10", "none", 8, "", "Tiny, shy and worth a fortune." },
        // ---------------- Coral Lagoon ----------------
        new object[] { "Neon Cardinal", "reef", "Common", 12, 0.02, 0.1, "any", "", "slim", "3ad0f0,ff5a5a,2a80c0", "none", 4, "", "Wears a neon stripe like a tiny racecar." },
        new object[] { "Coral Wrasse", "reef", "Common", 15, 0.2, 1.5, "day", "", "fish", "6ae0a0,ffe080,ff7ab0", "stripes", 4, "", "Cleans the reef. Very tidy." },
        new object[] { "Blue Tang", "reef", "Common", 18, 0.3, 1.2, "any", "", "round", "3a6ad8,6aa0f0,ffd040", "none", 4, "", "Forgets where it was going. Often." },
        new object[] { "Pearl Clownfish", "reef", "Uncommon", 45, 0.1, 0.5, "day", "", "round", "ff8a2a,fffaf0,2b2135", "bands", 6, "", "Keeps a tiny pearl in its home anemone." },
        new object[] { "Moray Eel", "reef", "Uncommon", 55, 2.0, 20.0, "any", "", "long", "7a8a3a,c8d070,4a5a20", "spots", 5, "", "Peeks out of the rocks, grinning." },
        new object[] { "Rainbow Parrotfish", "reef", "Rare", 160, 2.0, 12.0, "day", "", "fish", "5ad0c0,f0a0d0,f0d050", "stripes", 6, "", "Its scales hold every colour of the reef." },
        new object[] { "Lionfish", "reef", "Rare", 180, 0.5, 2.5, "any", "", "fish", "f0e0d0,ffffff,c03a2a", "bands", 6, "spines", "Beautiful, proud and a little bit spiky." },
        new object[] { "Spotted Stingray", "reef", "Epic", 480, 5.0, 60.0, "any", "", "flat", "4a5a8a,e8e8f0,f0f0ff", "spots", 7, "", "Glides over the sand like a magic carpet." },
        new object[] { "Coral Dragon", "reef", "Legendary", 1500, 4.0, 14.0, "any", "", "long", "ff5a7a,ffd0d8,ffb03a", "stripes", 8, "", "A shy sea dragon wearing coral like a crown." },
        // ---------------- Mossy Marsh ----------------
        new object[] { "Bog Loach", "marsh", "Common", 9, 0.05, 0.4, "any", "", "long", "7a6a3a,b8a870,5a4a2a", "spots", 3, "", "Wiggly and slippery. Hard to hold." },
        new object[] { "Fen Eel", "marsh", "Common", 11, 0.2, 1.5, "night", "", "long", "4a5a4a,8a9a7a,2a3a2a", "none", 4, "", "Slides through the reeds without a sound." },
        new object[] { "Mossy Bullhead", "marsh", "Common", 14, 0.3, 2.0, "any", "", "round", "5a7a3a,a8b878,3a5a2a", "spots", 3, "whiskers", "Grows actual moss on its back." },
        new object[] { "Mudskipper", "marsh", "Uncommon", 36, 0.05, 0.3, "day", "", "slim", "8a8a5a,c8c898,5a6a3a", "spots", 6, "", "Would honestly rather be on land." },
        new object[] { "Reed Pike", "marsh", "Uncommon", 40, 1.0, 8.0, "any", "", "long", "6a8a4a,c8d8a0,3a5a2a", "bands", 5, "", "Waits in the reeds with endless patience." },
        new object[] { "Swamp Gar", "marsh", "Uncommon", 48, 2.0, 14.0, "any", "", "long", "6a7a4a,c8d0a0,4a5a2a", "spots", 5, "", "Long snout, long patience." },
        new object[] { "Wisp Fish", "marsh", "Rare", 170, 0.1, 1.0, "night", "", "slim", "a0ffd0,e8fff0,60e0a0", "glow", 7, "", "Mistaken for a will-o'-the-wisp by travellers." },
        new object[] { "Ancient Bowfin", "marsh", "Epic", 430, 3.0, 15.0, "any", "", "long", "4a5a3a,8a9a6a,2a3a1a", "bands", 7, "", "A living fossil with a grumpy face." },
        new object[] { "The Bogfather", "marsh", "Legendary", 2100, 40.0, 150.0, "night", "", "round", "3a4a2a,7a8a5a,1a2a10", "spots", 9, "whiskers", "Runs the marsh. Everyone owes him a favour." },
        // ---------------- Open Sea ----------------
        new object[] { "Silver Herring", "ocean", "Common", 9, 0.2, 0.8, "any", "", "slim", "b8c8d8,eef4fa,8aa0b8", "none", 3, "", "Travels in shimmering schools." },
        new object[] { "Bluefin Mackerel", "ocean", "Common", 15, 0.5, 2.5, "any", "", "fish", "3a6aa8,d8e4f0,2a4a80", "stripes", 4, "", "Fast, fresh and full of energy." },
        new object[] { "Flying Fish", "ocean", "Common", 14, 0.2, 1.0, "day", "", "slim", "4a8ad0,e0f0ff,a0d0ff", "none", 6, "fins", "Has never once landed where it meant to." },
        new object[] { "Moon Squid", "ocean", "Uncommon", 42, 0.5, 4.0, "night", "", "squid", "c8a0e0,f0e0ff,a070c0", "spots", 5, "", "Changes colour with the phases of the moon." },
        new object[] { "Barred Grouper", "ocean", "Uncommon", 46, 3.0, 22.0, "any", "", "round", "8a6a4a,d8c0a0,5a4030", "bands", 4, "", "A big, lazy fish with a big, lazy smile." },
        new object[] { "Sailfin Tuna", "ocean", "Rare", 150, 20.0, 90.0, "day", "", "fish", "2a4a7a,c8d8e8,f0c040", "none", 7, "", "Its golden fin cuts the waves like a sail." },
        new object[] { "Golden Mahi", "ocean", "Rare", 170, 5.0, 25.0, "day", "", "fish", "40b890,f0e060,3a90d0", "spots", 7, "", "Glitters green and gold in the sunlight." },
        new object[] { "Manta Ray", "ocean", "Epic", 400, 40.0, 300.0, "any", "", "flat", "3a3a5a,e8e8f0,2a2a40", "none", 6, "", "Glides through the water like a kite." },
        new object[] { "Oarfish", "ocean", "Epic", 520, 30.0, 200.0, "any", "", "long", "d0d8e0,f4f8ff,e04a4a", "none", 7, "fins", "The ribbon-like king of herrings." },
        new object[] { "Storm Swordfish", "ocean", "Legendary", 1600, 40.0, 200.0, "any", "rain", "fish", "4a5aa8,c8d0f0,2a3070", "stripes", 9, "sword", "Only bites during a rainstorm." },
        // ---------------- The Deep Blue ----------------
        new object[] { "Lanternfish", "deep", "Common", 18, 0.05, 0.3, "any", "", "slim", "3a4a6a,6a7aa0,ffe070", "glow", 4, "", "Carries its own little nightlight." },
        new object[] { "Hatchetfish", "deep", "Common", 20, 0.05, 0.2, "any", "", "round", "a0a8b8,e0e8f0,6070a0", "glow", 4, "", "Shaped like a tiny silver axe." },
        new object[] { "Gulper Eel", "deep", "Uncommon", 55, 1.0, 8.0, "any", "", "long", "2a2a3a,5a5a7a,8a4a8a", "none", 5, "", "Mostly mouth. Slightly rude." },
        new object[] { "Vampire Squid", "deep", "Uncommon", 70, 0.5, 3.0, "night", "", "squid", "7a1a2a,c04a5a,2a0a10", "glow", 6, "", "Not actually a vampire. Probably." },
        new object[] { "Abyss Angler", "deep", "Rare", 190, 3.0, 20.0, "any", "", "round", "4a3a4a,7a6a7a,ffe070", "none", 6, "lure", "Lures snacks with a glowing bulb." },
        new object[] { "Coelacanth", "deep", "Epic", 560, 30.0, 90.0, "any", "", "fish", "3a4a7a,8a9ab0,f0f0f0", "spots", 7, "", "Thought extinct for 66 million years. Surprise!" },
        new object[] { "Ghost Shark", "deep", "Epic", 600, 60.0, 400.0, "any", "", "fish", "c8d0d8,f0f4f8,98a0b0", "none", 7, "", "Pale as moonlight. Rarely seen, never heard." },
        new object[] { "Kraken Hatchling", "deep", "Legendary", 2300, 10.0, 60.0, "night", "", "squid", "a03a4a,f0a0a0,701a2a", "spots", 9, "", "A baby... for now." },
        // ---------------- Abyss Trench ----------------
        new object[] { "Abyssal Prawn", "abyss", "Common", 40, 0.05, 0.4, "any", "", "crab", "e04a3a,ff9a8a,a02a1a", "none", 4, "", "Glows red where there is no red light at all." },
        new object[] { "Black Swallower", "abyss", "Common", 48, 0.1, 1.0, "any", "", "slim", "1a1a24,3a3a4a,5a5a7a", "none", 5, "", "Can swallow fish twice its size. Rude." },
        new object[] { "Fangtooth", "abyss", "Uncommon", 110, 0.5, 4.0, "any", "", "round", "3a2a2a,6a4a4a,f0f0f0", "none", 6, "", "All teeth, no manners." },
        new object[] { "Barreleye", "abyss", "Rare", 380, 0.5, 3.0, "any", "", "fish", "3a4a5a,6a7a8a,60ff90", "none", 7, "eyes", "Has a see-through head. Very nosy." },
        new object[] { "Giant Isopod", "abyss", "Rare", 420, 1.0, 8.0, "any", "", "crab", "b0a8c0,d8d0e8,7a7090", "bands", 6, "", "A roly-poly the size of a pillow." },
        new object[] { "Colossal Squid", "abyss", "Epic", 1400, 200.0, 700.0, "any", "", "squid", "c04a4a,f0a0a0,601a1a", "spots", 8, "", "Its eyes are as big as dinner plates." },
        new object[] { "Trench Wyrm", "abyss", "Legendary", 5200, 300.0, 1500.0, "night", "", "long", "2a1a4a,6a4ab0,a0f0ff", "glow", 9, "", "A glowing serpent from the bottom of the world." },
        new object[] { "Elder Leviathan", "abyss", "Mythic", 18000, 900.0, 3000.0, "any", "fog", "long", "2a6a7a,a0e0d0,f0d070", "stripes", 10, "", "Older than the islands. Rises only in thick fog." },
        // ---------------- Frostpine Lake ----------------
        new object[] { "Ice Minnow", "frost", "Common", 14, 0.05, 0.3, "any", "", "slim", "c0e8f8,ffffff,88c0e0", "none", 3, "", "Practically see-through. Brrr." },
        new object[] { "Frost Trout", "frost", "Common", 22, 0.5, 3.0, "any", "", "fish", "8ab0c8,e8f0f8,e88aa0", "spots", 4, "", "Its pink speckles never freeze." },
        new object[] { "Arctic Grayling", "frost", "Common", 26, 0.5, 2.5, "day", "", "fish", "8a90a8,d0d8e8,b070c0", "spots", 4, "fins", "Shows off a sail-like fin when it's happy." },
        new object[] { "Polar Cod", "frost", "Uncommon", 48, 1.0, 8.0, "any", "", "fish", "a0a890,e8e8d8,707860", "spots", 5, "", "Keeps the whole lake's gossip going." },
        new object[] { "Snowflake Char", "frost", "Uncommon", 58, 1.0, 6.0, "any", "", "fish", "d8e0f0,ffffff,5a7ab0", "spots", 5, "", "No two have the same spots." },
        new object[] { "Yeti Crab", "frost", "Rare", 190, 0.5, 3.0, "any", "", "crab", "f0f0f0,ffffff,c0c8d8", "none", 6, "", "Fluffy claws. Very huggable. Do not hug." },
        new object[] { "Aurora Salmon", "frost", "Rare", 210, 3.0, 15.0, "night", "", "fish", "6ad8b0,e0fff0,a06af0", "stripes", 6, "", "Wears the northern lights on its scales." },
        new object[] { "Glacier Pike", "frost", "Epic", 500, 5.0, 30.0, "any", "", "long", "7aa0c0,d8e8f8,3a5a80", "bands", 7, "", "Cold-hearted and quick as an icicle." },
        new object[] { "Crystal Sturgeon", "frost", "Legendary", 2600, 30.0, 180.0, "any", "", "fish", "b8f0ff,ffffff,78c8f0", "spots", 9, "", "Its scales ring like tiny bells." },
        // ---------------- Ember Caldera ----------------
        new object[] { "Ember Guppy", "lava", "Common", 40, 0.05, 0.3, "any", "", "slim", "ff8a2a,ffd070,e04a1a", "glow", 4, "", "Warm to the touch. Very warm." },
        new object[] { "Ash Tetra", "lava", "Common", 45, 0.05, 0.2, "any", "", "slim", "5a5058,9a9098,ff7a2a", "none", 5, "", "Grey on the outside, glowing on the inside." },
        new object[] { "Cinder Eel", "lava", "Uncommon", 95, 1.0, 6.0, "any", "", "long", "3a2a2a,ff6a2a,ffb040", "stripes", 6, "", "Leaves a trail of sparks." },
        new object[] { "Pumice Puffer", "lava", "Uncommon", 110, 0.5, 3.0, "any", "", "round", "a09088,d0c8c0,ff8a3a", "spots", 5, "spines", "So light it floats on lava." },
        new object[] { "Obsidian Crab", "lava", "Rare", 270, 1.0, 6.0, "any", "", "crab", "2a2030,5a4a6a,ff6a2a", "none", 6, "", "Its shell is volcanic glass." },
        new object[] { "Magma Ray", "lava", "Epic", 720, 10.0, 80.0, "any", "", "flat", "c03a1a,ffa040,601a10", "spots", 8, "", "Surfs on rivers of molten rock." },
        new object[] { "Phoenix Koi", "lava", "Legendary", 4200, 3.0, 12.0, "any", "", "fish", "ffd040,fff0a0,ff4a1a", "spots", 9, "", "Reborn from the caldera every hundred years." },
        new object[] { "Molten Serpent", "lava", "Mythic", 16000, 100.0, 420.0, "night", "", "long", "ff4a1a,ffd040,2a1010", "bands", 10, "", "The heart of the volcano, given scales." },
        // ---------------- Starfall Pool ----------------
        new object[] { "Stardust Minnow", "starfall", "Common", 60, 0.05, 0.3, "any", "", "slim", "c8c0ff,ffffff,ffe080", "glow", 4, "", "Sparkles like it swam through a galaxy." },
        new object[] { "Comet Tetra", "starfall", "Uncommon", 140, 0.1, 0.6, "night", "", "slim", "60a0ff,e0f0ff,ffffff", "stripes", 6, "", "Leaves a glowing tail behind it." },
        new object[] { "Moonbeam Ray", "starfall", "Rare", 420, 5.0, 40.0, "any", "", "flat", "d8d8f0,ffffff,a0a0e0", "glow", 7, "", "Made of moonlight, or so they say." },
        new object[] { "Nebula Jelly", "starfall", "Rare", 460, 0.5, 4.0, "night", "", "jelly", "b080f0,f0d0ff,60d0f0", "none", 6, "", "A whole nebula drifting in a bubble." },
        new object[] { "Celestial Carp", "starfall", "Epic", 1100, 4.0, 25.0, "any", "", "fish", "f0f0ff,ffffff,6a6af0", "spots", 8, "", "Swims in slow circles, like a planet." },
        new object[] { "Starfall Koi", "starfall", "Legendary", 6000, 5.0, 20.0, "night", "", "fish", "ffffff,fff4c0,60c0ff", "glow", 9, "", "Born from the star that fell into the lagoon." },
        new object[] { "Astral Leviathan", "starfall", "Mythic", 22000, 400.0, 1200.0, "night", "starfall", "long", "1a1a4a,6060d0,ffe080", "glow", 10, "", "A constellation that learned to swim." },
        // ================= v2: bigger, rarer, cooler =================
        new object[] { "Bubble-Eye Goldfish", "pond", "Uncommon", 34, 0.1, 0.5, "any", "", "round", "ff9a3a,ffe0b0,ff7a20", "none", 4, "eyes", "Its eye bubbles wobble when it swims." },
        new object[] { "Axolotl", "pond", "Rare", 140, 0.05, 0.3, "night", "", "slim", "ffb0c8,ffe0ea,ff7aa0", "none", 5, "gills", "Smiles at everything. Even you." },
        new object[] { "Jade Dragon Koi", "pond", "Exotic", 6500, 4.0, 15.0, "any", "", "fish", "5ad09a,d8ffe8,ffd050", "glow", 10, "fins", "Carved from living jade, or so the old tales say." },
        new object[] { "Flounder", "coast", "Common", 8, 0.3, 2.0, "any", "", "flat", "b09a70,e8dcc0,806a48", "spots", 3, "", "Both eyes on one side. Fashion!" },
        new object[] { "Sea Bunny", "coast", "Rare", 130, 0.01, 0.05, "day", "", "round", "fff8f0,ffffff,3a3030", "spots", 4, "ears", "A sea slug that looks exactly like a fluffy bunny." },
        new object[] { "Leafy Sea Dragon", "coast", "Mythic", 7000, 0.1, 0.4, "any", "", "seahorse", "e8c050,f8e8a0,7ab04a", "none", 10, "fins", "Dressed in seaweed leaves. Invisible, until it isn't." },
        new object[] { "Mandarinfish", "reef", "Uncommon", 60, 0.05, 0.2, "day", "", "round", "3a6ae0,ff9a3a,ff5a30", "stripes", 6, "", "Painted like a tiny festival." },
        new object[] { "Eagle Ray", "reef", "Rare", 240, 5.0, 40.0, "any", "", "flat", "2a3a5a,e8eef8,ffffff", "spots", 6, "", "Spotted wings, graceful glide." },
        new object[] { "Reef Shark", "reef", "Epic", 620, 20.0, 90.0, "any", "", "shark", "7a8a9a,e8ecf0,5a6a7a", "none", 7, "", "Patrols the coral like a lifeguard." },
        new object[] { "Neon Manta", "reef", "Mythic", 12000, 200.0, 900.0, "night", "", "flat", "2a1a5a,40f0e0,ff60d0", "glow", 10, "", "Lights up the lagoon like a lantern kite." },
        new object[] { "Prism Seadragon", "reef", "Exotic", 26000, 5.0, 25.0, "any", "", "long", "ff80c0,80f0ff,fff080", "stripes", 10, "fins", "Splits sunlight into every colour at once." },
        new object[] { "Piranha", "marsh", "Uncommon", 45, 0.3, 2.5, "any", "", "round", "8a8a9a,e04a3a,5a5a6a", "none", 6, "", "All bark and lots of bite." },
        new object[] { "Electric Eel", "marsh", "Epic", 520, 5.0, 20.0, "night", "", "long", "3a4a3a,e8e060,60f0ff", "glow", 8, "", "Gives a little zap. Hold your bait carefully." },
        new object[] { "Arapaima", "marsh", "Legendary", 2600, 60.0, 200.0, "day", "", "fish", "4a6a5a,c86a4a,a03a2a", "spots", 9, "", "A living legend of the swamp, scales like armour." },
        new object[] { "Will-o-Serpent", "marsh", "Exotic", 24000, 30.0, 120.0, "night", "", "long", "1a3a2a,a0ffd0,ffffff", "glow", 10, "", "A ghostly serpent wrapped in floating lights." },
        new object[] { "Ocean Sunfish", "ocean", "Rare", 260, 100.0, 1000.0, "day", "", "mola", "a8b0b8,e0e4e8,7a8088", "spots", 5, "", "Big, flat and permanently surprised." },
        new object[] { "Hammerhead Shark", "ocean", "Epic", 780, 80.0, 400.0, "any", "", "shark", "6a7888,e0e4ea,4a5868", "none", 8, "hammer", "Sees the world in wide-screen." },
        new object[] { "Sawfish", "ocean", "Epic", 690, 60.0, 300.0, "any", "", "shark", "8a7a5a,e0d8c0,6a5a3a", "none", 7, "saw", "Its nose is a chainsaw. Respect it." },
        new object[] { "Great White Shark", "ocean", "Legendary", 3600, 300.0, 1100.0, "any", "", "shark", "5a6878,f4f4f4,3a4858", "none", 9, "", "The queen of the open sea." },
        new object[] { "Whale Shark", "ocean", "Mythic", 14000, 2000.0, 9000.0, "day", "", "whale", "3a5a8a,e0e8f0,f0f8ff", "spots", 9, "", "The gentlest giant of all, covered in stars." },
        new object[] { "Aurora Manta", "ocean", "Exotic", 32000, 600.0, 2000.0, "night", "", "flat", "1a2a5a,7af0c0,c080ff", "glow", 10, "", "Seen only when the sea reflects the northern lights." },
        new object[] { "Blobfish", "deep", "Rare", 230, 1.0, 6.0, "any", "", "round", "f0b0b0,ffd0d0,d08080", "none", 4, "nose", "Looks grumpy. Is grumpy." },
        new object[] { "Goblin Shark", "deep", "Legendary", 3200, 100.0, 600.0, "night", "", "shark", "e0a0a0,f8d8d8,a06060", "none", 9, "sword", "A pink shark with a very long nose and no manners." },
        new object[] { "Phantom Manta", "deep", "Exotic", 30000, 500.0, 2400.0, "any", "", "flat", "1a1a2a,6a6a9a,c0c0ff", "glow", 10, "", "A shadow with wings, gone before you blink." },
        new object[] { "Megalodon", "deep", "Secret", 120000, 8000.0, 30000.0, "any", "", "shark", "4a4a5a,c8c8d0,2a2a3a", "none", 10, "", "It was never extinct. It was waiting." },
        new object[] { "Dragonfish", "abyss", "Uncommon", 160, 0.2, 2.0, "any", "", "long", "1a1a2a,3a3a5a,ff60a0", "glow", 6, "", "A tiny dragon with a glowing whisker." },
        new object[] { "Abyssal Queen", "abyss", "Exotic", 40000, 200.0, 900.0, "night", "", "round", "2a1a3a,6a3a8a,fff060", "glow", 10, "lure", "The anglerfish all other anglerfish bow to." },
        new object[] { "Ancient Kraken", "abyss", "Secret", 160000, 10000.0, 40000.0, "night", "", "squid", "6a1a2a,e06070,2a0a10", "spots", 10, "", "The sea's oldest secret. Its eye is the size of a boat." },
        new object[] { "Narwhal", "frost", "Mythic", 15000, 800.0, 1600.0, "any", "", "whale", "b8c8d8,f0f4f8,7a8898", "spots", 9, "tusk", "The unicorn of the frozen sea." },
        new object[] { "Frostbound Leviathan", "frost", "Exotic", 34000, 1000.0, 3000.0, "night", "", "long", "a0e0ff,ffffff,4080c0", "glow", 10, "fins", "It sleeps beneath the ice and dreams of snow." },
        new object[] { "Lava Lamprey", "lava", "Uncommon", 120, 0.5, 4.0, "any", "", "long", "3a2020,ff8030,ffd060", "stripes", 6, "", "Latches onto rocks. Very hot rocks." },
        new object[] { "Ashfin Shark", "lava", "Epic", 1100, 100.0, 500.0, "night", "", "shark", "3a3438,ff6a2a,ffb040", "spots", 8, "", "Swims through magma like it's bathwater." },
        new object[] { "Infernal Leviathan", "lava", "Exotic", 45000, 1500.0, 5000.0, "night", "", "long", "2a0a0a,ff3a10,ffd040", "glow", 10, "fins", "Born where the volcano's heart beats." },
        new object[] { "Meteor Koi", "starfall", "Rare", 520, 3.0, 12.0, "any", "", "fish", "ff9050,fff0c0,ff5030", "glow", 7, "", "Fell from the sky and decided to stay." },
        new object[] { "Galaxy Manta", "starfall", "Mythic", 20000, 300.0, 1200.0, "night", "", "flat", "1a1050,a080ff,ffffff", "glow", 10, "", "Carries a whole galaxy on its back." },
        new object[] { "Starborn Whale", "starfall", "Secret", 200000, 20000.0, 60000.0, "night", "", "whale", "1a1a4a,8080ff,fff4b0", "glow", 10, "", "A whale made of starlight. Only the luckiest ever see it." },
        // ---------------- Echo Cavern ----------------
        new object[] { "Pale Cavefish", "cavern", "Common", 16, 0.05, 0.4, "any", "", "slim", "f0dcd8,fff4f0,d8a8a8", "none", 3, "", "Never needed eyes. Finds you by the sound of your boots." },
        new object[] { "Pebble Loach", "cavern", "Common", 18, 0.1, 0.6, "any", "", "slim", "8a7a70,c0b0a0,5a4a44", "spots", 3, "whiskers", "Looks exactly like a pebble until it yawns." },
        new object[] { "Drip Snail", "cavern", "Uncommon", 38, 0.05, 0.3, "any", "", "crab", "5ac0b0,b8ffe8,3a7a7a", "bands", 4, "", "Counts the drips from the ceiling. Currently at four million." },
        new object[] { "Glowcap Goby", "cavern", "Uncommon", 44, 0.1, 0.9, "any", "", "round", "3a8a80,a8ffe0,50e0c0", "glow", 4, "", "Eats glowing mushrooms, so now it glows too." },
        new object[] { "Echo Bass", "cavern", "Rare", 135, 2.0, 12.0, "any", "", "fish", "5a6a8a,b0c0e0,8a9ac0", "stripes", 5, "", "Splash once and you'll hear it all night." },
        new object[] { "Lantern Salamander", "cavern", "Rare", 150, 0.2, 1.8, "night", "", "slim", "e8904a,ffe0a0,c85a2a", "glow", 6, "", "Carries its own light and charges for directions." },
        new object[] { "Stalactite Gar", "cavern", "Epic", 360, 5.0, 28.0, "any", "", "long", "a89a90,e0d4c8,6a5c54", "bands", 7, "", "Hangs from the ceiling and waits for the tide." },
        new object[] { "Hollow King", "cavern", "Legendary", 1500, 10.0, 38.0, "any", "", "fish", "2a5a6a,80f0d8,ffe080", "glow", 8, "fins", "Rules a kingdom nobody has ever seen. Including him." },
        new object[] { "Old Echo", "cavern", "Mythic", 7500, 30.0, 110.0, "night", "", "whale", "3a4a5a,90d8d0,c8fff0", "glow", 9, "", "The cavern's voice. It only sings to those who sit still." },
        // ---------------- Crystal Grotto ----------------
        new object[] { "Prism Minnow", "crystal", "Common", 34, 0.05, 0.3, "any", "", "slim", "a0c8ff,ffffff,ffa0e0", "glow", 4, "", "Throws tiny rainbows on the walls." },
        new object[] { "Quartz Crab", "crystal", "Common", 38, 0.4, 2.5, "any", "", "crab", "d8e0f8,ffffff,9aa8d8", "none", 4, "", "Half crab, half chandelier." },
        new object[] { "Icicle Pipefish", "crystal", "Uncommon", 80, 0.1, 1.0, "any", "", "long", "b8e0ff,f0faff,80b0e8", "bands", 5, "", "Clinks when it turns around." },
        new object[] { "Sapphire Discus", "crystal", "Uncommon", 88, 0.5, 4.0, "any", "", "round", "3a6ae0,a8c8ff,2040a0", "glow", 5, "", "Cut and polished by the current." },
        new object[] { "Mirror Trout", "crystal", "Rare", 250, 3.0, 24.0, "any", "", "fish", "d0e0f0,ffffff,a0b8d8", "none", 7, "", "You'll see a fisher in it. A handsome one." },
        new object[] { "Opal Ray", "crystal", "Rare", 280, 8.0, 60.0, "any", "", "flat", "e0c8f8,fff0ff,a0e0f0", "glow", 7, "", "Every wingbeat is a different colour." },
        new object[] { "Geode Grouper", "crystal", "Epic", 680, 30.0, 180.0, "any", "", "round", "6a5e70,b88cff,e8d8ff", "spots", 8, "", "Rough outside, sparkling inside." },
        new object[] { "Diamondback Sturgeon", "crystal", "Legendary", 3000, 60.0, 330.0, "any", "", "fish", "c8f0ff,ffffff,7ab0f0", "bands", 9, "fins", "The jeweller in Willowmere wept when she saw one." },
        new object[] { "Grotto Wyrm", "crystal", "Mythic", 13500, 200.0, 900.0, "any", "", "long", "4a5ad0,c0d8ff,ff9af0", "glow", 9, "fins", "Sleeps in a ring around the whole mountain." },
        new object[] { "Heart of the Mountain", "crystal", "Exotic", 30000, 100.0, 400.0, "any", "", "round", "ff6ab0,ffe0f4,a0e8ff", "glow", 10, "", "Is it a fish? Is it a gem? It's looking at you, so: fish." },
        // ---------------- Oddities ----------------
        new object[] { "Old Boot", "junk", "Junk", 2, 0.3, 1.2, "any", "", "boot", "7a5034,a8744a,4a3020", "none", 3, "", "Someone lost a very soggy boot." },
        new object[] { "Tin Can", "junk", "Junk", 1, 0.05, 0.2, "any", "", "can", "a8b0b8,d8e0e8,d05040", "none", 3, "", "Recycle me!" },
        new object[] { "Seaweed Clump", "junk", "Junk", 3, 0.1, 0.6, "any", "", "weed", "4a9a4a,7ac06a,2a6a3a", "none", 3, "", "Slimy, but chefs pay a little for it." },
        new object[] { "Message Bottle", "junk", "Junk", 25, 0.3, 0.6, "any", "", "bottle", "8ad0b0,d8fff0,f4e4c1", "none", 3, "", "There's a note inside. Open it from your bag!" },
        new object[] { "Lost Ring", "junk", "Junk", 220, 0.01, 0.02, "any", "", "ring", "ffd050,fff0a0,60c0ff", "none", 3, "", "A sparkly ring. Someone must miss it." },
        new object[] { "Treasure Chest", "junk", "Junk", 450, 5.0, 15.0, "any", "", "chest", "9a6a3a,ffd050,5a3a20", "none", 3, "", "Heavy, rattly and full of coins!" },
        new object[] { "Rubber Duck", "junk", "Junk", 77, 0.1, 0.1, "any", "", "duck", "ffd830,fff4a0,ff8a20", "none", 3, "", "Quack. (It seems to be looking at you.)" },
    };

    public static readonly List<FishDef> All = new();
    public static readonly Dictionary<string, FishDef> ById = new();
    public static readonly Dictionary<string, List<FishDef>> ByZone = new();
    public static readonly List<FishDef> Junk = new();

    static FishData()
    {
        foreach (var z in Zones) ByZone[z.Id] = new List<FishDef>();
        foreach (var r in Raw)
        {
            var f = new FishDef
            {
                Name = (string)r[0], Zone = (string)r[1], Rarity = (string)r[2], Value = (int)r[3],
                WMin = (float)(double)r[4], WMax = (float)(double)r[5], Time = (string)r[6], Weather = (string)r[7],
                Shape = (string)r[8], Colors = ((string)r[9]).Split(','), Pattern = (string)r[10], Speed = (int)r[11],
                Extras = (string)r[12], Desc = (string)r[13],
            };
            f.Id = Slug(f.Name);
            All.Add(f);
            ById[f.Id] = f;
            if (f.Junk) Junk.Add(f);
            else ByZone[f.Zone].Add(f);
        }
        foreach (var z in ByZone.Values)
        {
            var sorted = z.OrderBy(x => Array.IndexOf(Rarities, x.Rarity)).ToList();
            z.Clear(); z.AddRange(sorted);
        }
    }

    public static string Slug(string s) => s.ToLowerInvariant().Replace("'", "").Replace("-", "").Replace(" ", "_");

    public static int XpToNext(int level) => (int)(40 * Math.Pow(level, 1.6));
}

namespace Driftwood;

/// <summary>Guide tabs and island captions. The pictures are drawn in Game/GuideContent.cs.</summary>
public static class Guide
{
    public static readonly string[] Tabs = { "Basics", "Fishing", "Rods", "Bait", "Enchants", "Isles", "Voyage", "Sky", "Mutations", "Boats", "Fun" };

    // tile = the spot on the compact island layout (see World.MoveFor) the picture is taken at
    public static readonly (string name, string desc, string fish, int tx, int ty)[] Islands =
    {
        ("Willowmere", "Your home village: shops, fish market and dock.", "Start here! Any rod", 79, 82),
        ("Mossy Marsh", "A misty swamp under green hills, south-west.", "Rod: 25 kg+", 25, 115),
        ("Coral Cay", "Palms, a goal and a beach ball, in the south.", "Rod: 70 kg+", 107, 121),
        ("Lantern Isle", "Blossoms, red gates and warm springs.", "Rod: 120 kg+", 0, 0),
        ("Frostpine", "Snowy peaks, a frozen lake and an ice cave.", "Rod: 200 kg+", 117, 26),
        ("Hollow Reach", "A foggy graveyard of ships. Boo.", "Rod: 290 kg+", 0, 0),
        ("Ember Rock", "Volcano in the east. Fish in the lava!", "Rod: HEATPROOF, 450 kg", 167, 95),
        ("Starfall Atoll", "Home of the dark lighthouse, far north-west.", "Rod: 800 kg+", 33, 23),
        ("Open Sea", "Darker water is deeper, with bigger fish.", "Rod: 300 to 500 kg+", 0, 0),
        ("Abyss Trench", "A bottomless hole in the far east sea.", "Rod: 3000 kg+", 0, 0),
        ("Old Thalassa", "A marble city from the bottom of the sea.", "Rod: 4000 kg+", 0, 0),
    };
}

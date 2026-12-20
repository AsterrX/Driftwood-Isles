namespace Driftwood;

public record PatchLine(string Icon, string Title, string Text);
public record Patch(string Version, string Date, string Name, PatchLine[] Lines);

/// <summary>
/// What changed in every version, newest first. Players see the newest entry the first time they open an update.
/// EVERY RELEASE NEEDS AN ENTRY HERE: tools/build_installers.sh stops if the version in the .csproj has none.
/// </summary>
public static class PatchNotes
{
    static PatchLine L(string icon, string title, string text) => new(icon, title, text);

    public static readonly Patch[] All =
    {
        new("3.4.1", "20 Dec 2026", "Smoother Steps", new[]
        {
            L("boot", "Diagonals that stick", "Stop walking diagonally and you keep facing that way, instead of snapping straight."),
            L("shirt", "Tidier faces", "Walking at an angle, the whole face turns together, glasses and all, and long hair stays hair from behind."),
            L("rod", "Rod at your side", "Walking diagonally, you carry the rod on the side you're heading."),
            L("sparkle", "Floating rods follow", "Magic rods trail just behind you as you walk, and slip behind you when they're on the far side."),
        }),
        new("3.4.0", "20 Dec 2026", "Updates Itself", new[]
        {
            L("up", "Updates itself", "When a new version is out, the title screen asks. Say yes and the game downloads it, installs it and opens again."),
            L("boot", "Diagonal walking", "Walk up-left, down-right and the rest: your angler turns to face the way you're going, and casts that way too."),
            L("rod", "Rod in hand", "You hold the rod by its grip now, and the wind-up swings where you can see it."),
        }),
        new("3.3.1", "20 Dec 2026", "Less Reading", new[]
        {
            L("book", "A shorter Guide", "Six tabs instead of twelve, with a few words under each picture."),
            L("quest", "Quicker news", "This window now shows just the newest update, one line per change."),
        }),
        new("3.3.0", "20 Dec 2026", "Menacing", new[]
        {
            L("trophy", "Legend showcases", "Land a legend and it slams onto the screen, its name in lights, to a fanfare of its own."),
            L("moon", "A shadow appears", "The first time you meet each Sea Legend, time stops while it introduces itself."),
            L("quest", "Daily challenges", "Three new challenges every day on your Quests page. Each one pays, and all three earn Golden Flies."),
            L("rod", "Your next rod", "Beside your coins: the next rod to save for and how close you are. Hover for where it's sold."),
            L("wave", "Richer seas", "Open Sea fish sell for twice as much, and Deep Blue fish for 75% more."),
            L("coin", "Cheaper big rods", "The Clockwork, Obsidian, Abyss and Tidecaller rods cost about a quarter less."),
            L("fish", "A '!' for every rarity", "The '!' when something bites takes the colour of what's on the line. Two of them means it's epic or better."),
            L("sparkle", "Rare catches shine", "The rarer the fish, the bigger the moment: rings, light and a gleam across its card."),
            L("snow", "Smoother mountain paths", "The paths on Frostpine's mountain now wrap round its sides in one piece."),
        }),
        new("3.2.1", "20 Dec 2026", "Rod on Your Back", new[]
        {
            L("rod", "Slung on your back", "Pick something else on your hotbar and your rod goes across your back like a sword, instead of vanishing."),
            L("sparkle", "Floating rods", "Magic rods like the Phantom, Moon, Starlight and Leviathan float along beside you when you put them away."),
            L("star", "A better grip", "A bigger wind-up over your shoulder when you charge a cast, and the bobber clips to the rod while you walk."),
        }),
        new("3.2.0", "20 Dec 2026", "Fair Winds", new[]
        {
            L("hat", "Body types", "Pick slim, regular or broad, and short, regular or tall. Change it any time at the mirror."),
            L("clover", "Luck works", "Luck really brings rarer fish now. Stack your luck and epics and legendaries turn up much more often."),
            L("trophy", "Stormcaller earned", "The Stormcaller rod takes 20 good catches in storms, not one lucky bolt."),
            L("star", "Phantom echo", "When the Phantom Rod catches a fish twice, you'll see it happen."),
            L("snow", "Off the mountain", "On Frostpine's low path, hold S to hop down onto the snow."),
            L("rod", "Rods held better", "Your angler carries the rod at their side, with the bobber swinging as you walk."),
            L("sparkle", "Brighter fireworks", "Fireworks burst bigger and shine in the night sky."),
            L("book", "Send feedback", "Found a bug or have an idea? Tell us from the pause menu."),
        }),
        new("3.1.1", "18 Dec 2026", "Round the Back", new[]
        {
            L("snow", "Easier mountain bends", "At a bend on Frostpine's mountain, press W to step round the back and S to come out in front, going up or coming down. A hint shows which key to press."),
            L("anchor", "Captain Tobias", "Tobias has put his fishing rod away. He has boats to sell."),
        }),
        new("3.1.0", "18 Dec 2026", "High Rollers", new[]
        {
            L("coin", "The Shell Casino", "Lucky Vera opens her doors on Coral Cay, north of the square. Play roulette, blackjack and Casino Hold'em poker for coins. Bets go from 10 to 5,000."),
            L("snow", "A taller mountain", "Frostpine's mountain is now twice as tall and slimmer, with a path cut into the rock. Keep walking and you go round the back on your own, with no need to hold W."),
            L("ferry", "Sled down", "A sled waits by Edda at the summit. Hop on and you're at the foot of the mountain in a second."),
            L("fish", "Swim anywhere", "Swim out into the open sea. Only lava and the Starfall lake stop you. Boats are still much faster, and in your boat you can press E far from shore to jump in."),
            L("map", "Zoom the map", "Scroll the mouse wheel over the Sea Chart to zoom toward the cursor. A slider shows the zoom as a percentage, and + and - work too."),
            L("gear", "Fullscreen fixed", "On Mac, fullscreen no longer changes your computer's screen resolution."),
            L("door", "Save & main menu", "The pause menu can save and take you back to the title screen, or save and quit."),
        }),
        new("3.0.0", "18 Dec 2026", "Homeport", new[]
        {
            L("key", "Accounts", "Make an account and your anglers follow you to any computer, Mac or Windows. You can still play as a guest."),
            L("wifi", "Friends from the title", "Pick an angler, then open a room or type a friend's code. Rooms show a Meet up button that takes you to your friends."),
            L("map", "A bigger sea", "The islands are larger and further apart. The Sea Chart only shows where you've been, and fog hides the rest."),
            L("snow", "Frostpine mountain", "Walk round and round the mountain to reach the top. At a bend, hold W to go round the back."),
            L("rod", "Hidden rods", "Five rods are tucked away around the isles: one behind a waterfall, one at the top of a mountain. Rod prices now climb with the islands."),
            L("crate_gold", "Bait crates", "Fish them up or find them on the shore, from wooden to starlit."),
            L("bag", "Quick-buy baskets", "Grab bait and drinks by the handful from baskets next to the shops."),
            L("clock", "Things grow back", "Chests, crates and finds return after a while."),
            L("ticket", "Two arcades", "On Coral Cay and Lantern Isle. Games of skill, with tickets and a prize rod."),
            L("ferry", "The ferry", "Sail back to any island you've visited, and your boat comes along."),
            L("heart", "Sea giants together", "Heave with a friend who has a giant on the line. Each of you earns your own win. Giants now burst out of the water when you land them."),
            L("shirt", "New look", "Cooler anglers, better boat seats, curved paths, tidier piers, shadows that follow the light, and a cosy new font and menus."),
            L("flag", "Quieter races", "Races start only when you press E at the flag, so they no longer get in your way at the docks."),
            L("lantern", "Livelier towns", "Townsfolk hammer, sweep, water plants, read and fish, and there are more traders."),
        }),
        new("2.0.0", "17 Dec 2026", "The Grand Voyage", new[]
        {
            L("lock", "Sail your way up", "Walls of weather close the later seas. Finish an island's golden star quest and the next one opens. If you sailed ahead before, those islands close again, but you keep all your coins, rods and fish."),
            L("map", "Three new islands", "Lantern Isle, Hollow Reach and Old Thalassa. The old islands have new landmarks too."),
            L("trophy", "Sea Legends", "Eight giants circle the isles as huge shadows. Cast beside one to fight it over three rounds and win its prize."),
            L("rod", "10 new rods", "Each has its own line, bobber and ability. Rods now earn stars as you use them."),
            L("fish", "47 new fish", "Plus new mutations, and every fish has been redrawn."),
            L("quest", "A longer story", "12 new quests, all the way to the Mother of Tides."),
            L("treasure", "Treasure maps", "Look at the sketch, find the X and dig."),
            L("star", "Better rewards", "Every level pays coins, and many add gear, outfits or even a boat. Treasure chests fit their island now, so there's no more easy fortune at Starfall."),
            L("boat", "Two new boats", "And races round all nine islands."),
            L("sparkle", "New graphics", "Water, reflections, shadows, sunsets, sunbeams and storms. Pick Low to Ultra in Settings > Graphics."),
            L("shirt", "Sharper characters", "Everybody is drawn with more detail."),
            L("wifi", "Playing with friends", "Everyone in a room needs version 2.0."),
            L("book", "What's new", "These notes! Find them on the title screen or in the ESC menu."),
        }),
        new("1.3.0", "16 Dec 2026", "Play with Friends", new[]
        {
            L("wifi", "Rooms", "Up to 4 players share the same islands. Press ESC, choose Play with friends and send the 5-letter code."),
            L("bag", "Keep what's yours", "Everybody has their own character, coins, bag and quests."),
            L("flag", "Race each other", "Meet at a race start in your boats for a 3-2-1 start."),
            L("trophy", "Group derby", "See who lands the most."),
            L("clover", "Better together", "Fishing close to a friend makes you both a little luckier."),
        }),
        new("1.2.0", "16 Dec 2026", "Living Isles", new[]
        {
            L("map", "New landscape", "Hills, cliffs and stairs, and three caves with their own fish, treasure and geodes."),
            L("boat", "Better boats", "Real momentum, wakes, and a burst of wind when you hold SHIFT."),
            L("flag", "Boat races", "With medals and the ghost of your best lap."),
            L("star", "Skills", "Each level gives you a point to spend. Press P."),
            L("bag_up", "Bigger bags", "Upgrade from inside your bag."),
            L("heart", "Livelier islands", "People walk, chat, fish, sleep and play. Dolphins and whales turn up too."),
            L("ball", "Just for fun", "A beach ball, feelings (press T), fireworks, cooking and a records board."),
            L("sun", "Screen settings", "Resolution, camera distance, vsync and frame rate."),
        }),
        new("1.1.0", "15 Dec 2026", "Hello, Windows", new[]
        {
            L("check", "Windows and Mac installers", "The first version for Windows."),
            L("boat", "Call your boat", "From anywhere: Bag > Boats > Call boat here."),
            L("hand", "Drag hotbar slots", "Move or swap them, and unequip things from your Bag."),
            L("book", "A picture guide", "Press ESC and open Guide."),
            L("relic", "Enchanting comes later", "Find 3 Lens Shards to wake the altar, then use Enchantment Stones."),
        }),
    };

    /// <summary>The running game's version, like "2.0.0".</summary>
    public static string Current => typeof(Game).Assembly.GetName().Version.ToString(3);
    /// <summary>"2.0.0" reads better as "2.0".</summary>
    public static string Short(string v) => v.EndsWith(".0") && v.Count(c => c == '.') == 2 ? v[..^2] : v;

    /// <summary>True once after an update. A brand new player has nothing to compare with, so they aren't interrupted.</summary>
    public static bool ShouldShow()
    {
        var s = Game.Settings;
        if (s.SeenNotes == Current) return false;
        bool played = s.SeenNotes != "" || Enumerable.Range(0, 3).Any(i => Profile.Load(i) != null);
        s.SeenNotes = Current; s.Save();
        return played && All[0].Version == Current;
    }
}

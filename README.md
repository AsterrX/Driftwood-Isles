# Driftwood Isles

A cozy 2D pixel-art fishing adventure for macOS and Windows, written in **C# (.NET) with raylib**.

## Download

Click the file for your computer to download the installer (all versions are on the [releases page](https://github.com/AsterrX/Driftwood-Isles/releases)):

| Computer | File | Needs |
|---|---|---|
| Windows | [**DriftwoodIsles-1.3.0-Windows-Setup.exe**](https://github.com/AsterrX/Driftwood-Isles/releases/download/v1.3.0/DriftwoodIsles-1.3.0-Windows-Setup.exe) | 64-bit Windows 10 or newer |
| Mac with an M chip | [**DriftwoodIsles-1.3.0-Mac-AppleSilicon.dmg**](https://github.com/AsterrX/Driftwood-Isles/releases/download/v1.3.0/DriftwoodIsles-1.3.0-Mac-AppleSilicon.dmg) | macOS 14 or newer |
| Mac with an Intel chip | [**DriftwoodIsles-1.3.0-Mac-Intel.dmg**](https://github.com/AsterrX/Driftwood-Isles/releases/download/v1.3.0/DriftwoodIsles-1.3.0-Mac-Intel.dmg) | macOS 14 or newer |

- **Windows:** run the setup file. If a blue "Windows protected your PC" box appears, click **More info**, then **Run anyway**.
- **Mac:** open the `.dmg` and drag the game onto **Applications**. The first time you open it, macOS will say it can't check the app. Click **Done**, go to **System Settings > Privacy & Security**, scroll down and click **Open Anyway**.

Those warnings appear because the game isn't signed with a paid developer certificate.

Your characters are saved in `~/Library/Application Support/DriftwoodIsles/` on a Mac and in `%APPDATA%\DriftwoodIsles\` on Windows. Updating or uninstalling keeps them.

New to the game? Press **ESC** and open the **Guide**. It has pictures of everything.

### Controls

| Key | Action |
|---|---|
| WASD / arrow keys | Walk, or sail your boat |
| SPACE or the mouse (hold) | Charge a cast, release to throw. The mouse aims where you point. |
| SPACE | Hook a bite, then hold to reel |
| E | Talk, interact, board your boat or hop out of it |
| 1 to 9, 0 / mouse wheel | Choose a hotbar slot. SPACE uses it: cast with a rod, show off a fish, use a potion, charm, relic or firework. With a fish in hand, it bonks whoever is nearby |
| § (Mac) or I (Windows) / B / , / J | Quick-open Bag / Bestiary / Map / Quests (they're also hotbar slots 7, 8, 9, 0). Rebind them in Settings > Controls |
| Drag a hotbar slot | Move it, or swap it with another slot |
| Right-click a hotbar slot | Unequip it (the Bag has an Unequip button too) |
| Q | Switch bait |
| SHIFT | Sail faster while your boat has wind |
| P | Skills (or click your level badge) |
| T | Show a feeling, then 1 to 8 to choose |
| ESC | Menu: Guide, Settings, Save, Characters, Quit |
| F11 | Fullscreen |

## Play with friends

2 to 4 players can share the same islands over the internet. Press **ESC**, choose **Play with friends**, and one of you opens a room. Send the 5-letter code to the others and they can join, from a Mac or a PC.

- Everybody keeps their own character, coins, bag and quests.
- You see each other walk, sail, fish and show off catches. Time, weather and villagers are shared.
- Fishing close to a friend makes you both a little luckier.
- Sail to a race start together for a 3-2-1 start, or start a derby and see who lands the most.
- If someone loses the connection, they get their place back. If the one who opened the room leaves, the others keep playing.

Everyone needs the same version of the game.

## What's in the game

- **Hills, cliffs and caves:** every big island has high ground with stairs. Echo Cavern, Crystal Grotto and the Magma Tunnels have their own fish, treasure and geodes to crack open.
- **A living village:** people walk, fish, chat, sleep and play. Animals, dolphins and whales turn up too.
- **Boat races** round all six big islands, with medals and the ghost of your best lap.
- **Silly fun:** a beach ball and goals, feelings, fireworks, bonking people with fish, a repeatable fishing derby and a records board.
- **Skills:** each level gives a point for one of six skills. Cook fish at a campfire for a lucky meal.
- **Shows more than it tells:** keys appear as pictures when you need them, and disappear once you know them.
- **6 islands plus 2 secret islets:** Willowmere, Mossy Marsh, Coral Cay, Frostpine, Ember Rock and Starfall Atoll. There is also the Abyss Trench far out at sea.
- **8 boats**, from the Rowboat to the Starlight Gondola (plus a secret one). The islands are far apart, so faster boats matter. You can sail anywhere from the start, and **call your boat** from anywhere in the Bag's Boats tab. Your rod's **max weight** is what holds you back, because heavy fish snap weak lines.
- **141 species** across 12 zones, plus 7 oddities. Rarities go Common → Mythic, then **Exotic** and **Secret**: sharks, mantas, a whale shark, a narwhal, a megalodon and more. There are 10 mutations, including the rare Celestial.
- **Enchanting (mid to late game):** find 3 Lens Shards to wake the altar in Willowmere, then use Enchantment Stones to give a rod one of 13 enchantments, from Lucky to Divine.
- **Swimming** in shallow water, ponds and marsh pools. A secret sandbar can only be reached by swimming.
- **15 rods**, each with its own line style and bobber. Many have special abilities: Freeze, Heatproof, Auto-Hook, Coral Bloom, Night Lure, Moonblessed, Treasure Sense, Gnome Gift and Collector.
- **11 baits**, plus charms that change the weather, Lucky Tea, and coffee. Upgrade your bag from inside the bag.
- **Interactive quests:** deliveries, a lost necklace, lighting marsh lamps at night, reading star stones, a timed Fishing Derby and more.
- **A storyline:** relight the Starfall Lighthouse by finding 4 Lens Shards, then catch the Starfall Koi. There are also side quests on every island and repeatable requests from Old Tobias.
- **Bestiary** with a reward for each completed page (plus 25% luck in that zone) and milestone rewards.
- **Inventory bag:** look at each fish, favourite it, or **hold it up** to show off its size.
- **3 character slots** with a character creator. Each slot shows its play time, gold and level.
- **Secrets:** gnomes, hidden chests, secret rods and baits, message bottles and more. They're well hidden, and they aren't on the map.
- **Music and sound:** original cozy acoustic and 8-bit music (a track for each island, plus night, sailing and title tracks), ambient sounds, and over 40 sound effects. Every volume can be adjusted.
- **Graphics:** shader water, lighting, glow, vignette and fog. Settings has a **Simple** mode, resolution, camera distance, vsync and frame rate. The game runs at the same speed at any frame rate.

## Building

Requirements: the .NET 11 SDK (`brew install dotnet`). `dotnet run` works on Windows too. The scripts need a Mac.

```bash
dotnet run -c Release                 # run from source
./tools/build_app.sh                  # build the .app, install it to ~/Applications and add a Desktop shortcut
./tools/build_installers.sh           # build the Windows and Mac installers (also needs: brew install makensis)
dotnet run -c Release -- --shots DIR  # automated visual test and gameplay playtest
```

### The relay

Rooms go through a small relay in `relay/`, a [Cloudflare Worker](https://developers.cloudflare.com/workers/) that fits in the free plan. It only passes messages on: no accounts, nothing stored, and players never see each other's IP address.

```bash
cd relay && npm install
npm run dev                            # a relay on your own computer, at ws://127.0.0.1:8787
npm run deploy                         # put it online (asks you to sign in to Cloudflare)
```

The game uses the address in `src/Net/Relay.cs`. Set `DI_RELAY` to try another one. `tools/test_friends.sh PROGRAM OUTDIR` plays the game with several players against the local relay.

## Project layout

```
src/Core      pixel canvas, crisp bitmap font, input, immediate-mode UI
src/Data      fish, rods, bait, items, quests, guide text
src/Art       procedural pixel art (characters, fish, tiles, buildings, icons)
src/Audio     synthesizer, music composer, sound effects, mixer
src/World     island generation, docks, collisions, zones, baked terrain
src/Game      session logic, fishing, rendering and shaders, HUD, menus
src/Net       playing with friends
src/Screens   title, character select, creator, gameplay
```

## Credits

- Font: **Silkscreen** by Jason Kottke (SIL Open Font License, see `assets/fonts/OFL.txt`).
- Everything else, including all art, music and sound, is original and generated in code. The music is inspired by the cozy feel of games like Fisch, but every melody is newly composed.
- Uses [raylib](https://www.raylib.com) through [Raylib-cs](https://github.com/ChrisDill/Raylib-cs) (zlib license).

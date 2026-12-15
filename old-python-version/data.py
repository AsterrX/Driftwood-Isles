"""All game content: zones, fish, rods, bait, charms and mutations."""

ZONES = {
    "pond":  {"name": "Lily Pond",       "desc": "A calm freshwater pond on Willowmere."},
    "coast": {"name": "Sunlit Shallows", "desc": "Light-blue water close to any shore."},
    "ocean": {"name": "Open Sea",        "desc": "Medium-blue water. Bridges reach it."},
    "deep":  {"name": "The Deep Blue",   "desc": "Dark water past the end of the Old Pier."},
    "marsh": {"name": "Mossy Marsh",     "desc": "Murky pools on the southern marsh."},
    "frost": {"name": "Frostpine Lake",  "desc": "An icy lake on the northern isle."},
    "lava":  {"name": "Ember Caldera",   "desc": "Molten rock. Needs a heat-proof rod!"},
}
ZONE_ORDER = ["pond", "coast", "ocean", "deep", "marsh", "frost", "lava"]

# Rarity weights and rewards
RARITY_WEIGHT = {"Common": 60, "Uncommon": 26, "Rare": 10, "Epic": 3.5, "Legendary": 0.8, "Mythic": 0.1}
RARITY_LUCK = {"Common": -0.35, "Uncommon": 0.3, "Rare": 0.8, "Epic": 1.2, "Legendary": 1.6, "Mythic": 2.0}
RARITY_XP = {"Common": 6, "Uncommon": 14, "Rare": 35, "Epic": 80, "Legendary": 200, "Mythic": 600, "Junk": 2}

# name, zone, rarity, value, min kg, max kg, time, weather, shape, (body, belly, fin), pattern, speed(1-10), extras, description
_FISH = [
    # ---------------- Lily Pond ----------------
    ("Pond Minnow", "pond", "Common", 4, 0.05, 0.25, "any", None, "slim", ("#9fb4a0", "#e4ecd6", "#7d9a84"), "none", 2, "", "Tiny and curious. Always first to the bait."),
    ("Lily Perch", "pond", "Common", 10, 0.2, 1.4, "day", None, "fish", ("#d9b44a", "#f3e3a0", "#b8603a"), "stripes", 3, "", "Naps beneath lily pads on sunny days."),
    ("Mud Carp", "pond", "Uncommon", 24, 1.0, 7.0, "any", None, "round", ("#8a7a52", "#c8b98a", "#6b5a3a"), "none", 3, "whiskers", "Slow, heavy and very stubborn."),
    ("Petal Guppy", "pond", "Uncommon", 30, 0.03, 0.12, "day", None, "slim", ("#ff9ac1", "#ffd6e6", "#ff6fa0"), "spots", 6, "", "Its tail looks like a cherry blossom."),
    ("Moonlit Koi", "pond", "Rare", 85, 2.0, 9.0, "night", None, "fish", ("#f4f1ea", "#ffffff", "#e85a4a"), "spots", 5, "", "Only surfaces when the moon is out."),
    ("Old Whiskers", "pond", "Epic", 240, 8.0, 26.0, "night", None, "round", ("#6a6a5a", "#a8a890", "#4a4a3a"), "spots", 6, "whiskers", "The pond's grumpy old catfish. Legend says he's 90."),
    ("Emperor Koi", "pond", "Legendary", 950, 6.0, 18.0, "day", None, "fish", ("#ffb52e", "#fff0c0", "#ff6a1a"), "spots", 8, "", "So regal, the frogs bow when it swims past."),
    # ---------------- Sunlit Shallows ----------------
    ("Sand Smelt", "coast", "Common", 5, 0.05, 0.3, "any", None, "slim", ("#c9c3a8", "#f0ecd8", "#a89f80"), "none", 2, "", "Blends in perfectly with the sandy bottom."),
    ("Sunny Snapper", "coast", "Common", 12, 0.5, 3.0, "day", None, "fish", ("#ef7a5a", "#ffd0b0", "#d04a3a"), "none", 3, "", "Loves warm water and warmer afternoons."),
    ("Tide Crab", "coast", "Uncommon", 28, 0.3, 2.0, "any", None, "crab", ("#e0603a", "#f6b08a", "#a8402a"), "none", 4, "", "Walks sideways, bites forwards."),
    ("Reef Bass", "coast", "Uncommon", 32, 1.0, 6.0, "any", None, "fish", ("#6a9a6a", "#d8e8c0", "#4a7a4a"), "stripes", 4, "", "A sturdy, dependable fish."),
    ("Pearl Clownfish", "coast", "Rare", 95, 0.1, 0.5, "day", None, "round", ("#ff8a2a", "#fffaf0", "#2b2135"), "bands", 6, "", "Keeps a tiny pearl in its home anemone."),
    ("Glass Jelly", "coast", "Rare", 110, 0.2, 1.5, "night", None, "jelly", ("#a8e0ff", "#e8f8ff", "#7ac0f0"), "none", 5, "", "Glows softly under the stars."),
    ("Spiny Puffer", "coast", "Epic", 300, 0.5, 3.0, "any", None, "round", ("#e8d070", "#fff4c0", "#b09040"), "spots", 7, "spines", "Puffs up when it's embarrassed."),
    ("Coral Dragon", "coast", "Legendary", 1300, 4.0, 14.0, "any", None, "long", ("#ff5a7a", "#ffd0d8", "#ffb03a"), "stripes", 8, "", "A shy sea dragon wearing coral like a crown."),
    # ---------------- Open Sea ----------------
    ("Silver Herring", "ocean", "Common", 9, 0.2, 0.8, "any", None, "slim", ("#b8c8d8", "#eef4fa", "#8aa0b8"), "none", 3, "", "Travels in shimmering schools."),
    ("Bluefin Mackerel", "ocean", "Common", 15, 0.5, 2.5, "any", None, "fish", ("#3a6aa8", "#d8e4f0", "#2a4a80"), "stripes", 4, "", "Fast, fresh and full of energy."),
    ("Moon Squid", "ocean", "Uncommon", 42, 0.5, 4.0, "night", None, "squid", ("#c8a0e0", "#f0e0ff", "#a070c0"), "spots", 5, "", "Changes colour with the phases of the moon."),
    ("Barred Grouper", "ocean", "Uncommon", 46, 3.0, 22.0, "any", None, "round", ("#8a6a4a", "#d8c0a0", "#5a4030"), "bands", 4, "", "A big, lazy fish with a big, lazy smile."),
    ("Sailfin Tuna", "ocean", "Rare", 150, 20.0, 90.0, "day", None, "fish", ("#2a4a7a", "#c8d8e8", "#f0c040"), "none", 7, "", "Its golden fin cuts the waves like a sail."),
    ("Manta Ray", "ocean", "Epic", 400, 40.0, 300.0, "any", None, "flat", ("#3a3a5a", "#e8e8f0", "#2a2a40"), "none", 6, "", "Glides through the water like a kite."),
    ("Storm Swordfish", "ocean", "Legendary", 1600, 40.0, 200.0, "any", "rain", "fish", ("#4a5aa8", "#c8d0f0", "#2a3070"), "stripes", 9, "sword", "Only bites during a rainstorm."),
    # ---------------- The Deep Blue ----------------
    ("Lanternfish", "deep", "Common", 18, 0.05, 0.3, "any", None, "slim", ("#3a4a6a", "#6a7aa0", "#ffe070"), "glow", 4, "", "Carries its own little nightlight."),
    ("Gulper Eel", "deep", "Uncommon", 55, 1.0, 8.0, "any", None, "long", ("#2a2a3a", "#5a5a7a", "#8a4a8a"), "none", 5, "", "Mostly mouth. Slightly rude."),
    ("Abyss Angler", "deep", "Rare", 190, 3.0, 20.0, "any", None, "round", ("#4a3a4a", "#7a6a7a", "#ffe070"), "none", 6, "lure", "Lures snacks with a glowing bulb."),
    ("Ghost Shark", "deep", "Epic", 540, 60.0, 400.0, "any", None, "fish", ("#c8d0d8", "#f0f4f8", "#98a0b0"), "none", 7, "", "Pale as moonlight. Rarely seen, never heard."),
    ("Kraken Hatchling", "deep", "Legendary", 2300, 10.0, 60.0, "night", None, "squid", ("#a03a4a", "#f0a0a0", "#701a2a"), "spots", 9, "", "A baby... for now."),
    ("Elder Leviathan", "deep", "Mythic", 9500, 800.0, 3000.0, "any", "fog", "long", ("#2a6a7a", "#a0e0d0", "#f0d070"), "stripes", 10, "", "Older than the islands. Rises only in thick fog."),
    # ---------------- Mossy Marsh ----------------
    ("Bog Loach", "marsh", "Common", 9, 0.05, 0.4, "any", None, "long", ("#7a6a3a", "#b8a870", "#5a4a2a"), "spots", 3, "", "Wiggly and slippery. Hard to hold."),
    ("Mossy Bullhead", "marsh", "Common", 14, 0.3, 2.0, "any", None, "round", ("#5a7a3a", "#a8b878", "#3a5a2a"), "spots", 3, "whiskers", "Grows actual moss on its back."),
    ("Mudskipper", "marsh", "Uncommon", 36, 0.05, 0.3, "day", None, "slim", ("#8a8a5a", "#c8c898", "#5a6a3a"), "spots", 6, "", "Would honestly rather be on land."),
    ("Swamp Gar", "marsh", "Uncommon", 42, 2.0, 12.0, "any", None, "long", ("#6a7a4a", "#c8d0a0", "#4a5a2a"), "spots", 5, "", "Long snout, long patience."),
    ("Wisp Fish", "marsh", "Rare", 170, 0.1, 1.0, "night", None, "slim", ("#a0ffd0", "#e8fff0", "#60e0a0"), "glow", 7, "", "Mistaken for a will-o'-the-wisp by travellers."),
    ("Ancient Bowfin", "marsh", "Epic", 430, 3.0, 15.0, "any", None, "long", ("#4a5a3a", "#8a9a6a", "#2a3a1a"), "bands", 7, "", "A living fossil with a grumpy face."),
    ("The Bogfather", "marsh", "Legendary", 2100, 40.0, 150.0, "night", None, "round", ("#3a4a2a", "#7a8a5a", "#1a2a10"), "spots", 9, "whiskers", "Runs the marsh. Everyone owes him a favour."),
    # ---------------- Frostpine Lake ----------------
    ("Ice Minnow", "frost", "Common", 14, 0.05, 0.3, "any", None, "slim", ("#c0e8f8", "#ffffff", "#88c0e0"), "none", 3, "", "Practically see-through. Brrr."),
    ("Frost Trout", "frost", "Common", 22, 0.5, 3.0, "any", None, "fish", ("#8ab0c8", "#e8f0f8", "#e88aa0"), "spots", 4, "", "Its pink speckles never freeze."),
    ("Snowflake Char", "frost", "Uncommon", 58, 1.0, 6.0, "any", None, "fish", ("#d8e0f0", "#ffffff", "#5a7ab0"), "spots", 5, "", "No two have the same spots."),
    ("Aurora Salmon", "frost", "Rare", 210, 3.0, 15.0, "night", None, "fish", ("#6ad8b0", "#e0fff0", "#a06af0"), "stripes", 6, "", "Wears the northern lights on its scales."),
    ("Glacier Pike", "frost", "Epic", 500, 5.0, 30.0, "any", None, "long", ("#7aa0c0", "#d8e8f8", "#3a5a80"), "bands", 7, "", "Cold-hearted and quick as an icicle."),
    ("Crystal Sturgeon", "frost", "Legendary", 2600, 30.0, 180.0, "any", None, "fish", ("#b8f0ff", "#ffffff", "#78c8f0"), "spots", 9, "", "Its scales ring like tiny bells."),
    # ---------------- Ember Caldera ----------------
    ("Ember Guppy", "lava", "Common", 40, 0.05, 0.3, "any", None, "slim", ("#ff8a2a", "#ffd070", "#e04a1a"), "glow", 4, "", "Warm to the touch. Very warm."),
    ("Cinder Eel", "lava", "Uncommon", 95, 1.0, 6.0, "any", None, "long", ("#3a2a2a", "#ff6a2a", "#ffb040"), "stripes", 6, "", "Leaves a trail of sparks."),
    ("Obsidian Crab", "lava", "Rare", 270, 1.0, 6.0, "any", None, "crab", ("#2a2030", "#5a4a6a", "#ff6a2a"), "none", 6, "", "Its shell is volcanic glass."),
    ("Magma Ray", "lava", "Epic", 720, 10.0, 80.0, "any", None, "flat", ("#c03a1a", "#ffa040", "#601a10"), "spots", 8, "", "Surfs on rivers of molten rock."),
    ("Phoenix Koi", "lava", "Legendary", 4200, 3.0, 12.0, "any", None, "fish", ("#ffd040", "#fff0a0", "#ff4a1a"), "spots", 9, "", "Reborn from the caldera every hundred years."),
    ("Molten Serpent", "lava", "Mythic", 16000, 100.0, 900.0, "night", None, "long", ("#ff4a1a", "#ffd040", "#2a1010"), "bands", 10, "", "The heart of the volcano, given scales."),
]

# Oddities you can fish up almost anywhere
_JUNK = [
    ("Old Boot", 2, 0.3, 1.2, "boot", ("#7a5034", "#a8744a", "#4a3020"), "Someone lost a very soggy boot."),
    ("Tin Can", 1, 0.05, 0.2, "can", ("#a8b0b8", "#d8e0e8", "#d05040"), "Recycle me!"),
    ("Seaweed Clump", 3, 0.1, 0.6, "weed", ("#4a9a4a", "#7ac06a", "#2a6a3a"), "Slimy, but chefs pay a little for it."),
    ("Message Bottle", 25, 0.3, 0.6, "bottle", ("#8ad0b0", "#d8fff0", "#f4e4c1"), "The note says: 'Wish you were here.'"),
    ("Treasure Chest", 450, 5.0, 15.0, "chest", ("#9a6a3a", "#ffd050", "#5a3a20"), "Heavy, rattly and full of coins!"),
]


def _slug(name):
    return name.lower().replace("'", "").replace(" ", "_")


FISH = {}
FISH_BY_ZONE = {z: [] for z in ZONE_ORDER}
for (name, zone, rarity, value, wmin, wmax, time, weather, shape, cols, pattern,
     speed, extras, desc) in _FISH:
    fid = _slug(name)
    FISH[fid] = dict(id=fid, name=name, zone=zone, rarity=rarity, value=value,
                     wmin=wmin, wmax=wmax, time=time, weather=weather, shape=shape,
                     colors=cols, pattern=pattern, speed=speed, extras=extras,
                     desc=desc, junk=False)
    FISH_BY_ZONE[zone].append(fid)

JUNK_IDS = []
for (name, value, wmin, wmax, shape, cols, desc) in _JUNK:
    fid = _slug(name)
    FISH[fid] = dict(id=fid, name=name, zone="any", rarity="Junk", value=value,
                     wmin=wmin, wmax=wmax, time="any", weather=None, shape=shape,
                     colors=cols, pattern="none", speed=3, extras="", desc=desc,
                     junk=True)
    JUNK_IDS.append(fid)

FISH_ORDER = [fid for z in ZONE_ORDER for fid in FISH_BY_ZONE[z]] + JUNK_IDS

# ---------------- Rods ----------------
# control = catch bar width, luck = better rarities, lure = faster bites,
# resilience = progress lost slower, lava = can fish in lava
RODS = [
    dict(id="willow", name="Willow Twig", price=0, level=1, control=0.24, luck=0.0, lure=1.0, resil=0.0, lava=False,
         color="#a8784a", desc="A bendy stick and some string. It's a start!"),
    dict(id="bamboo", name="Bamboo Rod", price=250, level=1, control=0.27, luck=0.1, lure=1.15, resil=0.1, lava=False,
         color="#c8c060", desc="Light and reliable. A real fisher's first rod."),
    dict(id="clover", name="Clover Rod", price=1100, level=3, control=0.26, luck=0.5, lure=1.1, resil=0.1, lava=False,
         color="#5ab85a", desc="Four leaves, five times the luck. (Roughly.)"),
    dict(id="swift", name="Swiftcast Rod", price=2200, level=5, control=0.29, luck=0.25, lure=1.6, resil=0.2, lava=False,
         color="#5ab0e0", desc="Fish can't resist how fast it lands."),
    dict(id="steady", name="Steady Oak Rod", price=3800, level=6, control=0.37, luck=0.25, lure=1.2, resil=0.45, lava=False,
         color="#8a5a3a", desc="Wide catch bar. Hard for fish to escape."),
    dict(id="magma", name="Magma Rod", price=7500, level=8, control=0.31, luck=0.4, lure=1.3, resil=0.35, lava=True,
         color="#ff6a2a", desc="Forged in the caldera. Can fish in lava!"),
    dict(id="starlight", name="Starlight Rod", price=20000, level=12, control=0.40, luck=1.1, lure=1.7, resil=0.55, lava=True,
         color="#c8a0ff", desc="Woven from a fallen star. The very best."),
]
ROD_BY_ID = {r["id"]: r for r in RODS}

# ---------------- Bait ----------------
BAITS = [
    dict(id="worm", name="Wiggly Worm", price=20, qty=10, level=1, luck=0.0, lure=1.25, color="#e08a9a",
         desc="Fish bite 25% faster."),
    dict(id="shrimp", name="Shrimp", price=45, qty=5, level=2, luck=0.3, lure=1.05, color="#ff9a6a",
         desc="+30% luck for rarer fish."),
    dict(id="glow", name="Glowworm", price=90, qty=5, level=4, luck=0.45, lure=1.3, color="#d0ff70",
         desc="+45% luck and faster bites."),
    dict(id="golden", name="Golden Fly", price=300, qty=3, level=7, luck=1.2, lure=1.15, color="#ffd040",
         desc="+120% luck. The good stuff."),
]
BAIT_BY_ID = {b["id"]: b for b in BAITS}

# ---------------- Charms (instant weather) & bag upgrades ----------------
CHARMS = [
    dict(id="rain", name="Rain Charm", price=350, level=3, weather="rain",
         desc="Summons a cozy rain. Fish bite faster!"),
    dict(id="sun", name="Sun Charm", price=150, level=1, weather="clear",
         desc="Clears the sky right away."),
    dict(id="fog", name="Mist Charm", price=1500, level=8, weather="fog",
         desc="Rolls in thick fog. Something stirs in the deep..."),
]
BAGS = [20, 35, 60, 100]
BAG_PRICES = [0, 400, 1800, 6000]

# ---------------- Mutations ----------------
MUTATIONS = {
    "Albino":   dict(mult=1.5, weight=30, color=(240, 240, 240)),
    "Shiny":    dict(mult=1.8, weight=28, color=(255, 240, 140)),
    "Giant":    dict(mult=2.0, weight=20, color=(120, 200, 255)),
    "Golden":   dict(mult=3.0, weight=12, color=(255, 200, 60)),
    "Frosty":   dict(mult=1.7, weight=0, color=(170, 230, 255)),
    "Scorched": dict(mult=1.7, weight=0, color=(255, 110, 60)),
    "Rainbow":  dict(mult=5.0, weight=3, color=(255, 120, 200)),
}

GATES = {"marsh": 2, "frost": 4, "ember": 7}
REGION_NAMES = {"willow": "Willowmere", "marsh": "Mossy Marsh", "frost": "Frostpine",
                "ember": "Ember Rock", "pier": "The Old Pier", "dock": "Willow Dock",
                "bridge": "Driftwood Bridge"}


def xp_to_next(level):
    return int(40 * level ** 1.6)

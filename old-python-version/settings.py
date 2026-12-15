"""Global settings and small shared helpers for Driftwood Isles."""
import os

TITLE = "Driftwood Isles"

# Internal (pixel) resolution. The window is scaled up by an integer factor.
VW, VH = 400, 225
TILE = 16
FPS = 60

MAP_W, MAP_H = 100, 76

DAY_LENGTH = 720.0      # real seconds for one in-game day (12 minutes)
START_HOUR = 7.5
PLAYER_SPEED = 74.0

BASE_DIR = os.path.dirname(os.path.abspath(__file__))
ASSETS = os.path.join(BASE_DIR, "assets")
SPRITE_DIR = os.path.join(ASSETS, "sprites")
AUDIO_DIR = os.path.join(ASSETS, "audio")
FONT_DIR = os.path.join(ASSETS, "fonts")
SAVE_PATH = os.path.join(BASE_DIR, "save.json")


def hexc(h):
    h = h.lstrip("#")
    if len(h) == 3:
        h = "".join(c * 2 for c in h)
    return (int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16))


def shade(c, f):
    return tuple(max(0, min(255, int(v * f))) for v in c[:3])


def mix(a, b, t):
    t = max(0.0, min(1.0, t))
    return tuple(int(a[i] + (b[i] - a[i]) * t) for i in range(3))


def clamp(v, lo, hi):
    return lo if v < lo else hi if v > hi else v


# Cozy UI palette
OUTLINE = (43, 33, 53)
INK = (74, 48, 38)
INK_LIGHT = (128, 92, 70)
PAPER = (244, 228, 193)
PAPER_DARK = (222, 198, 152)
WOOD = (155, 101, 62)
WOOD_DARK = (98, 62, 40)
WHITE = (255, 250, 240)
GOLD = (255, 205, 80)
GREEN = (120, 200, 110)
RED = (224, 96, 80)
SKY = (120, 190, 230)

RARITIES = ["Common", "Uncommon", "Rare", "Epic", "Legendary", "Mythic"]
RARITY_COLOR = {
    "Common": (150, 150, 140),
    "Uncommon": (96, 184, 92),
    "Rare": (70, 150, 230),
    "Epic": (176, 100, 226),
    "Legendary": (250, 176, 40),
    "Mythic": (255, 80, 130),
    "Junk": (140, 120, 100),
}

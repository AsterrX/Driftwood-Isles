"""Procedural pixel-art generation.

Every sprite is drawn here in code, then saved to assets/sprites/*.png the first
time the game runs. If a PNG already exists it is loaded instead, so you can open
the files in any pixel editor, repaint them, and the game will use your version.
(Delete a PNG to get the generated original back.)
"""
import colorsys
import math
import os
import random

import pygame

from settings import (SPRITE_DIR, OUTLINE, PAPER, hexc, shade, mix)
from data import FISH, FISH_ORDER

SRCALPHA = pygame.SRCALPHA


# --------------------------------------------------------------------------- utils
def new(w, h):
    return pygame.Surface((w, h), SRCALPHA)


def from_strings(rows, pal):
    h, w = len(rows), len(rows[0])
    s = new(w, h)
    for y, row in enumerate(rows):
        if len(row) != w:
            raise ValueError("sprite row %d has length %d, expected %d: %r" % (y, len(row), w, row))
        for x, ch in enumerate(row):
            if ch != "." and ch != " ":
                s.set_at((x, y), pal[ch])
    return s


def add_outline(surf, color=OUTLINE):
    w, h = surf.get_size()
    out = surf.copy()
    for y in range(h):
        for x in range(w):
            if surf.get_at((x, y))[3] == 0:
                for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                    nx, ny = x + dx, y + dy
                    if 0 <= nx < w and 0 <= ny < h and surf.get_at((nx, ny))[3] > 40:
                        out.set_at((x, y), color)
                        break
    return out


def cached(name, builder):
    path = os.path.join(SPRITE_DIR, name + ".png")
    if os.path.exists(path):
        try:
            return pygame.image.load(path).convert_alpha()
        except Exception:
            pass
    surf = builder()
    os.makedirs(SPRITE_DIR, exist_ok=True)
    pygame.image.save(surf, path)
    return surf.convert_alpha()


def slice_sheet(sheet, fw, fh):
    frames = []
    for y in range(0, sheet.get_height(), fh):
        row = []
        for x in range(0, sheet.get_width(), fw):
            row.append(sheet.subsurface((x, y, fw, fh)).copy())
        frames.append(row)
    return frames


# --------------------------------------------------------------------------- people
_HAT = [
    "................",
    ".....kkkkkk.....",
    "....khhhhhhk....",
    "...khhhhhhhhk...",
    "..kHHHHHHHHHHk..",
    ".khhhhhhhhhhhhk.",
]
_DOWN = _HAT + [
    "..kkwwwwwwwwkk..",
    "...kwsssssswk...",
    "...ksesssseSk...",
    "...kscsssscSk...",
    "....kkSSSSkk....",
    "...krrrrrrrRk...",
    "..ksrrrrrrrRsk..",
    "...kkppppppPkk..",
]
_UP = _HAT + [
    "..kkwwwwwwwwkk..",
    "...kwwwwwwwwk...",
    "...kwwwwwwwWk...",
    "...kWwwwwwwWk...",
    "....kkSSSSkk....",
    "...krrrrrrrRk...",
    "..ksrrrrrrrRsk..",
    "...kkppppppPkk..",
]
_RIGHT = [
    "................",
    "......kkkkk.....",
    ".....khhhhhk....",
    "....khhhhhhhk...",
    "...kHHHHHHHHk...",
    "..khhhhhhhhhhhk.",
    "...kkwwwwwwkk...",
    "....kwwwsssk....",
    "....kwwssesk....",
    "....kwSsscsk....",
    ".....kkSSSk.....",
    "....krrrrrRk....",
    "....krrsrrRk....",
    "....kkpppPkk....",
]
_LEGS_FRONT = [
    ["....kpPk.kpPk...", "....kbbk.kbbk..."],
    ["....kpPk.kpPk...", "....kbbk..kk...."],
    ["....kpPk.kpPk...", ".....kk..kbbk..."],
]
_LEGS_SIDE = [
    [".....kpPpPk.....", ".....kbbkbbk...."],
    ["....kpPk.kpPk...", "...kbbk...kbbk.."],
    [".....kpPpPk.....", "......kbbbk....."],
]

PEOPLE = {
    "player": dict(h="#f2cf6b", H="#c4673d", w="#7a4a2a", W="#5c3620", s="#f6cfa8", S="#d9a27e",
                   c="#f29a8a", r="#4fae9b", R="#3a8577", p="#4a5a8c", P="#384470", b="#6b4430"),
    "pip": dict(h="#6fb35a", H="#3f7a3a", w="#c98a3a", W="#a06a2a", s="#f6cfa8", S="#d9a27e",
                c="#f29a8a", r="#f0c05a", R="#c9973a", p="#6b4a3a", P="#523828", b="#4a3020"),
    "marla": dict(h="#e0604a", H="#b04030", w="#3a2a2a", W="#2a1a1a", s="#e8b890", S="#c8946c",
                  c="#e88a7a", r="#f4f0e8", R="#c8c0b0", p="#3a6aa8", P="#2a4a80", b="#4a3020"),
    "tobias": dict(h="#2f3e66", H="#f0f0f0", w="#e8e8e8", W="#c0c0c8", s="#e8b890", S="#c8946c",
                   c="#e8a08a", r="#3a4a78", R="#2a3458", p="#5a4a3a", P="#3a2e24", b="#2a2020"),
    "yuki": dict(h="#f4f8fc", H="#9cc8e8", w="#4a3a5a", W="#2a2040", s="#f6d8c0", S="#dab49a",
                 c="#f4a0a8", r="#8ab4d8", R="#6a90b8", p="#4a4a6a", P="#33334a", b="#f0f0f0"),
    "cinder": dict(h="#5a4a52", H="#ff7a2a", w="#2a2020", W="#1a1010", s="#d8a07a", S="#b07a58",
                   c="#d87a6a", r="#a04a2a", R="#7a3420", p="#3a3030", P="#2a2020", b="#1a1414"),
    "fen": dict(h="#7a8a4a", H="#5a6a3a", w="#9a9a8a", W="#7a7a6a", s="#e8c098", S="#c89a78",
                c="#e89a8a", r="#8a7a4a", R="#6a5a3a", p="#4a5a3a", P="#36422a", b="#3a2a1a"),
}


def build_person(colors):
    pal = {k: hexc(v) for k, v in colors.items()}
    pal["k"] = OUTLINE
    pal["e"] = (40, 30, 50)
    sheet = new(48, 64)
    dirs = [(_DOWN, _LEGS_FRONT, False), (_UP, _LEGS_FRONT, False),
            (_RIGHT, _LEGS_SIDE, False), (_RIGHT, _LEGS_SIDE, True)]
    for row, (top, legs, flip) in enumerate(dirs):
        for f in range(3):
            spr = from_strings(top + legs[f], pal)
            if flip:
                spr = pygame.transform.flip(spr, True, False)
            sheet.blit(spr, (f * 16, row * 16))
    return sheet


def load_person(name):
    sheet = cached("person_" + name, lambda: build_person(PEOPLE[name]))
    return slice_sheet(sheet, 16, 16)  # [dir][frame]


# --------------------------------------------------------------------------- fish
def draw_fish(f):
    W, H = 24, 16
    body, belly, fin = [hexc(c) for c in f["colors"]]
    rng = random.Random(f["id"])
    shape = f["shape"]
    px = {}
    body_px = set()
    alpha_body = 255

    def put(x, y, c):
        if 1 <= x < W - 1 and 1 <= y < H - 1:
            px[(x, y)] = c

    eye = None
    cx, cy = 12, 8
    if shape in ("fish", "slim", "round"):
        cx, cy = 13, 8
        rx, ry = {"fish": (7.0, 3.6), "slim": (7.0, 2.4), "round": (5.6, 4.7)}[shape]
        left = int(cx - rx)
        tl = 4 if shape != "round" else 3
        for i in range(tl + 1):
            x = left - i + 1
            spread = 0.5 + i * (0.85 if shape != "slim" else 0.6)
            for y in range(int(round(cy - spread)), int(round(cy + spread)) + 1):
                put(x, y, fin)
        hgt = 2 if shape != "slim" else 1
        for i in range(-3, 2):
            top = int(cy - ry) - hgt + (1 if i in (-3, 1) else 0)
            for y in range(top, int(cy - ry) + 1):
                put(cx + i, y, fin)
        for y in range(H):
            for x in range(W):
                dx = (x + 0.5 - cx) / rx
                dy = (y + 0.5 - cy) / ry
                if dx * dx + dy * dy <= 1.0:
                    put(x, y, belly if (y + 0.5 - cy) > ry * 0.25 else body)
                    body_px.add((x, y))
        put(cx - 1, int(cy) + 1, fin)
        put(cx - 2, int(cy) + 1, fin)
        eye = (int(cx + rx * 0.55), int(cy - ry * 0.3))
        if "spines" in f["extras"]:
            for a in range(0, 360, 30):
                ax = cx + math.cos(math.radians(a)) * (rx + 1.2)
                ay = cy + math.sin(math.radians(a)) * (ry + 1.2)
                put(int(ax), int(ay), fin)
        if "whiskers" in f["extras"]:
            mx, my = int(cx + rx), int(cy + 1)
            for i in range(3):
                put(mx + i, my + i // 2, OUTLINE)
                put(mx + i - 1, my + 1 + i // 2, OUTLINE)
        if "sword" in f["extras"]:
            for x in range(int(cx + rx), W - 1):
                put(x, int(cy - 1), belly)
        if "lure" in f["extras"]:
            top = int(cy - ry)
            put(cx + 2, top - 1, OUTLINE)
            put(cx + 3, top - 2, OUTLINE)
            put(cx + 4, top - 2, OUTLINE)
            put(cx + 5, top - 1, fin)
            put(cx + 6, top - 1, fin)
            put(cx + 5, top, fin)
    elif shape == "long":
        for x in range(2, 22):
            t = (x - 2) / 19.0
            yc = 8 + math.sin(x * 0.55) * 1.6 * (1 - t)
            th = 0.7 + 1.5 * min(1.0, t * 2.2)
            for y in range(H):
                d = y + 0.5 - yc
                if abs(d) <= th:
                    put(x, y, belly if d > th * 0.3 else body)
                    body_px.add((x, y))
            if x % 2 == 0 and 4 < x < 18:
                put(x, int(yc - th) - 1, fin)
        eye = (19, 7)
    elif shape == "flat":
        rx, ry = 8.5, 6.0
        for x in range(1, 6):
            put(x, int(cy), fin)
        for y in range(H):
            for x in range(W):
                dx = abs(x + 0.5 - cx - 1) / rx
                dy = abs(y + 0.5 - cy) / ry
                if dx + dy <= 1.0:
                    put(x, y, belly if abs(y + 0.5 - cy) < 1.2 and x > cx else body)
                    body_px.add((x, y))
        put(cx + 4, int(cy) - 2, (20, 16, 28))
        put(cx + 4, int(cy) + 2, (20, 16, 28))
    elif shape == "jelly":
        alpha_body = 215
        for y in range(H):
            for x in range(W):
                dx = (x + 0.5 - 12) / 6.5
                dy = (y + 0.5 - 8) / 5.5
                if dx * dx + dy * dy <= 1.0 and y <= 8:
                    put(x, y, belly if y >= 7 else body)
                    body_px.add((x, y))
        for tx in (7, 10, 12, 14, 17):
            for y in range(9, 15):
                put(tx + int(round(math.sin(y * 0.9 + tx) * 0.8)), y, fin)
        put(9, 5, (255, 255, 255))
    elif shape == "squid":
        for y in range(H):
            for x in range(W):
                dx = (x + 0.5 - 15) / 6.0
                dy = (y + 0.5 - 7.5) / 3.2
                if dx * dx + dy * dy <= 1.0:
                    put(x, y, belly if y >= 9 else body)
                    body_px.add((x, y))
        for (x, y) in ((21, 5), (22, 4), (21, 9), (22, 10), (21, 6), (21, 8)):
            put(x, y, fin)
        for i, ty in enumerate((6, 7, 8, 9)):
            for x in range(2, 10):
                put(x, ty + int(round(math.sin(x * 0.8 + i) * 0.7)), fin if i % 2 else body)
        eye = (11, 7)
    elif shape == "crab":
        for y in range(H):
            for x in range(W):
                dx = (x + 0.5 - 12) / 6.5
                dy = (y + 0.5 - 9) / 3.6
                if dx * dx + dy * dy <= 1.0:
                    put(x, y, belly if y >= 10 else body)
                    body_px.add((x, y))
        for (x, y) in ((9, 4), (9, 5), (15, 4), (15, 5)):
            put(x, y, fin)
        put(9, 3, (20, 16, 28))
        put(15, 3, (20, 16, 28))
        for ccx in (3.5, 20.5):
            for y in range(H):
                for x in range(W):
                    if (x + 0.5 - ccx) ** 2 + (y + 0.5 - 5.5) ** 2 <= 5.0:
                        put(x, y, body)
            put(int(ccx), 3, (0, 0, 0, 0))
        for lx in (6, 8, 16, 18):
            put(lx, 12, fin)
            put(lx + (-1 if lx < 12 else 1), 13, fin)
        px = {k: v for k, v in px.items() if len(v) == 3 or v[3] != 0}
    elif shape == "boot":
        for y in range(2, 12):
            for x in range(10, 16):
                put(x, y, body)
        for y in range(9, 13):
            for x in range(4, 16):
                put(x, y, body)
        for x in range(4, 16):
            put(x, 13, fin)
        for y in (4, 6, 8):
            put(12, y, belly)
            put(13, y, belly)
    elif shape == "can":
        for y in range(3, 14):
            for x in range(7, 17):
                put(x, y, fin if 6 <= y <= 10 else body)
        for x in range(7, 17):
            put(x, 3, belly)
        put(9, 4, (255, 255, 255))
    elif shape == "weed":
        for i, bx in enumerate((7, 9, 11, 13, 15)):
            for y in range(2 + (i % 2) * 2, 15):
                put(bx + int(round(math.sin(y * 0.6 + i) * 1.2)), y, body if i % 2 else belly)
        for i in range(4):
            put(8 + i * 2, 6 + i, fin)
    elif shape == "bottle":
        alpha_body = 210
        for y in range(6, 12):
            for x in range(4, 17):
                put(x, y, body)
                body_px.add((x, y))
        for y in range(7, 11):
            for x in range(17, 20):
                put(x, y, body)
            put(20, y, hexc("#9a6a3a"))
        for y in range(7, 11):
            for x in range(7, 14):
                put(x, y, fin)
        put(6, 7, (255, 255, 255))
    elif shape == "chest":
        for y in range(7, 14):
            for x in range(4, 20):
                put(x, y, body)
        for y in range(3, 7):
            for x in range(4, 20):
                put(x, y, shade(body, 1.2))
        for y in range(3, 14):
            put(4, y, belly)
            put(19, y, belly)
        for x in range(4, 20):
            put(x, 7, belly)
        for (x, y) in ((11, 7), (12, 7), (11, 8), (12, 8), (11, 9), (12, 9)):
            put(x, y, belly)
        put(12, 8, OUTLINE)

    # patterns
    pat = f["pattern"]
    if pat == "stripes":
        sc = mix(body, fin, 0.65)
        for (x, y) in body_px:
            if x % 3 == 0 and px.get((x, y)) == body:
                px[(x, y)] = sc
    elif pat == "bands":
        for (x, y) in body_px:
            if (cx - 3 <= x <= cx - 2) or (cx + 2 <= x <= cx + 3):
                px[(x, y)] = belly if f["shape"] != "round" or belly != body else fin
    elif pat == "spots":
        cand = sorted(p for p in body_px if px.get(p) in (body, belly))
        rng.shuffle(cand)
        for p in cand[: max(3, len(cand) // 9)]:
            px[p] = fin
    elif pat == "glow":
        cand = sorted(body_px)
        rng.shuffle(cand)
        for p in cand[:5]:
            px[p] = shade(fin, 1.2)

    # top highlight
    for (x, y) in list(body_px):
        if (x, y - 1) not in body_px and px.get((x, y)) == body:
            px[(x, y)] = shade(body, 1.18)

    s = new(W, H)
    for (x, y), c in px.items():
        if len(c) == 4:
            continue
        a = alpha_body if (x, y) in body_px else 255
        s.set_at((x, y), (c[0], c[1], c[2], a))
    s = add_outline(s, mix(OUTLINE, shade(body, 0.4), 0.3))
    if eye:
        ex, ey = eye
        s.set_at((ex, ey), (20, 16, 28))
        s.set_at((ex - 1, ey), (255, 255, 255))
    return s


def build_fish_sheet():
    sheet = new(24 * len(FISH_ORDER), 16)
    for i, fid in enumerate(FISH_ORDER):
        sheet.blit(draw_fish(FISH[fid]), (i * 24, 0))
    return sheet


_MUT_CACHE = {}


def mutate_sprite(base, mut):
    key = (id(base), mut)
    if key in _MUT_CACHE:
        return _MUT_CACHE[key]
    if mut in (None, "Shiny", "Giant"):
        _MUT_CACHE[key] = base
        return base
    s = base.copy()
    w, h = s.get_size()
    rng = random.Random(7)
    for y in range(h):
        for x in range(w):
            r, g, b, a = s.get_at((x, y))
            if a == 0:
                continue
            lum = (0.3 * r + 0.59 * g + 0.11 * b) / 255.0
            if lum < 0.2:
                continue
            c = (r, g, b)
            if mut == "Albino":
                c = mix((255, 246, 240), c, 0.22)
            elif mut == "Golden":
                c = mix((150, 90, 10), (255, 228, 110), min(1.0, lum * 1.35))
            elif mut == "Rainbow":
                rr, gg, bb = colorsys.hsv_to_rgb((x / 18.0) % 1.0, 0.55, 0.55 + 0.45 * lum)
                c = (int(rr * 255), int(gg * 255), int(bb * 255))
            elif mut == "Frosty":
                c = mix(c, (190, 235, 255), 0.55)
                if rng.random() < 0.08:
                    c = (255, 255, 255)
            elif mut == "Scorched":
                c = mix(c, (70, 30, 24), 0.45)
                if rng.random() < 0.1:
                    c = (255, 130, 50)
            s.set_at((x, y), (c[0], c[1], c[2], a))
    _MUT_CACHE[key] = s
    return s


# --------------------------------------------------------------------------- tiles
TILE_TYPES = ["sand", "grass", "snow", "ice", "rock", "mud", "path", "plank_h", "plank_v"]


def _speckle(s, rng, colors, n):
    for _ in range(n):
        s.set_at((rng.randrange(16), rng.randrange(16)), rng.choice(colors))


def build_tiles():
    rng = random.Random(42)
    sheet = new(16 * 4, 16 * len(TILE_TYPES))
    for row, name in enumerate(TILE_TYPES):
        for v in range(4):
            s = pygame.Surface((16, 16))
            if name == "grass":
                s.fill(hexc("#8bc06a"))
                _speckle(s, rng, [hexc("#7cb35e"), hexc("#9ccd7a")], 22)
                for _ in range(2 + v % 2):
                    x, y = rng.randrange(1, 14), rng.randrange(2, 15)
                    c = hexc("#6fa356")
                    s.set_at((x, y), c)
                    s.set_at((x + 2, y), c)
                    s.set_at((x + 1, y + 1), c)
            elif name == "sand":
                s.fill(hexc("#f0d9a0"))
                _speckle(s, rng, [hexc("#e4c88a"), hexc("#f8e8bc")], 26)
                if v == 3:
                    s.set_at((rng.randrange(3, 13), rng.randrange(3, 13)), hexc("#c8a878"))
            elif name == "snow":
                s.fill(hexc("#eef4fa"))
                _speckle(s, rng, [hexc("#dce8f2"), hexc("#ffffff"), hexc("#d2e0ee")], 20)
            elif name == "ice":
                s.fill(hexc("#bfe3f2"))
                for i in range(3):
                    s.set_at((3 + i + v * 2, 4 + i), hexc("#e8f8ff"))
                x, y = rng.randrange(2, 12), rng.randrange(6, 14)
                for i in range(4):
                    s.set_at((min(15, x + i), y + (i % 2)), hexc("#9ccbe0"))
            elif name == "rock":
                s.fill(hexc("#5e4e56"))
                _speckle(s, rng, [hexc("#6e5e66"), hexc("#4e4048"), hexc("#685860")], 30)
                if v == 2:
                    s.set_at((rng.randrange(2, 14), rng.randrange(2, 14)), hexc("#b0503a"))
            elif name == "mud":
                s.fill(hexc("#6f7c48"))
                _speckle(s, rng, [hexc("#5f6c3e"), hexc("#808e58"), hexc("#7a6a40")], 28)
            elif name == "path":
                s.fill(hexc("#d8b88a"))
                _speckle(s, rng, [hexc("#c8a476"), hexc("#e6cca0")], 24)
                for _ in range(2):
                    x, y = rng.randrange(1, 14), rng.randrange(1, 14)
                    s.set_at((x, y), hexc("#b8946a"))
                    s.set_at((x + 1, y), hexc("#a8845a"))
            elif name in ("plank_h", "plank_v"):
                s.fill(hexc("#b9844f"))
                for b in range(3):
                    tone = [hexc("#b9844f"), hexc("#c48f58"), hexc("#ad7a48")][(b + v) % 3]
                    pygame.draw.rect(s, tone, (0, b * 5 + 1, 16, 4))
                    pygame.draw.line(s, hexc("#7d522f"), (0, b * 5), (15, b * 5))
                    for _ in range(2):
                        s.set_at((rng.randrange(16), b * 5 + 2 + rng.randrange(2)), hexc("#a06c3e"))
                    s.set_at((1, b * 5 + 2), hexc("#5a3a22"))
                    s.set_at((14, b * 5 + 2), hexc("#5a3a22"))
                pygame.draw.line(s, hexc("#7d522f"), (0, 15), (15, 15))
                if name == "plank_v":
                    s = pygame.transform.rotate(s, 90)
            sheet.blit(s, (v * 16, row * 16))
    return sheet


def load_tiles():
    sheet = cached("tiles", build_tiles)
    rows = slice_sheet(sheet, 16, 16)
    return {name: [f.convert() for f in rows[i]] for i, name in enumerate(TILE_TYPES)}


# --------------------------------------------------------------------------- trees
def _canopy(w, h, circles, base, dark, light, seed, accents=None):
    rng = random.Random(seed)
    s = new(w, h)
    for y in range(h):
        for x in range(w):
            best = None
            for (cx, cy, r) in circles:
                d = (x + 0.5 - cx) ** 2 + (y + 0.5 - cy) ** 2
                if d <= r * r:
                    lx = (x + 0.5 - (cx - r * 0.35)) ** 2 + (y + 0.5 - (cy - r * 0.4)) ** 2
                    v = math.sqrt(lx) / r
                    best = v if best is None else min(best, v)
            if best is not None:
                n = rng.random() * 0.25
                c = light if best + n < 0.55 else base if best + n < 1.05 else dark
                s.set_at((x, y), c)
    if accents:
        cols, count = accents
        pts = [(x, y) for y in range(h) for x in range(w) if s.get_at((x, y))[3]]
        rng.shuffle(pts)
        for (x, y) in pts[:count]:
            s.set_at((x, y), rng.choice(cols))
    return s


def _trunk(s, x, y, w, h, col="#7a5034"):
    c = hexc(col)
    pygame.draw.rect(s, c, (x, y, w, h))
    pygame.draw.line(s, shade(c, 0.75), (x + w - 1, y), (x + w - 1, y + h - 1))
    pygame.draw.line(s, shade(c, 0.75), (x - 1, y + h - 1), (x + w, y + h - 1))


def build_tree(kind):
    if kind in ("oak", "blossom", "apple"):
        s = new(26, 34)
        _trunk(s, 11, 20, 4, 12)
        if kind == "blossom":
            base, dark, light = hexc("#f3a6c0"), hexc("#d77fa0"), hexc("#ffd0e0")
            acc = ([hexc("#ffffff"), hexc("#ffe0ec")], 14)
        else:
            base, dark, light = hexc("#5d9e4f"), hexc("#467a3f"), hexc("#7cbf63")
            acc = ([hexc("#e8504a"), hexc("#ff7a5a")], 7) if kind == "apple" else None
        can = _canopy(26, 26, [(13, 11, 9), (7, 15, 6.5), (19, 15, 6.5)], base, dark, light, kind, acc)
        s.blit(can, (0, 0))
        return add_outline(s)
    if kind in ("pine", "snowpine"):
        s = new(22, 36)
        _trunk(s, 9, 27, 4, 8, "#6a4430")
        base, dark = hexc("#3f7a5a"), hexc("#2f5e46")
        tiers = [(3, 12, 6), (9, 19, 8), (15, 28, 10)]
        for (top, bot, half) in tiers:
            for y in range(top, bot):
                t = (y - top) / max(1, bot - top - 1)
                hw = int(1 + half * t)
                for x in range(11 - hw, 11 + hw):
                    c = dark if x >= 11 + hw // 3 else base
                    if kind == "snowpine" and (y - top) < 2 + (abs(x - 11) < hw - 1):
                        c = hexc("#f4f8fc")
                    s.set_at((x, y), c)
        return add_outline(s)
    if kind == "dead":
        s = new(22, 30)
        c = hexc("#3e3236")
        pygame.draw.line(s, c, (11, 28), (11, 8), 3)
        pygame.draw.line(s, c, (11, 16), (4, 9), 2)
        pygame.draw.line(s, c, (11, 13), (18, 6), 2)
        pygame.draw.line(s, c, (5, 10), (3, 5), 1)
        pygame.draw.line(s, c, (17, 7), (19, 3), 1)
        pygame.draw.line(s, c, (11, 9), (12, 3), 1)
        for (x, y) in ((4, 9), (18, 6), (12, 4)):
            s.set_at((x, y), hexc("#ff7a3a"))
        return add_outline(s)
    if kind == "willow":
        s = new(28, 34)
        _trunk(s, 12, 20, 4, 12, "#5a4a34")
        base, dark, light = hexc("#7a9a4a"), hexc("#5a7a3a"), hexc("#9aba62")
        can = _canopy(28, 24, [(14, 10, 9), (8, 13, 6), (20, 13, 6)], base, dark, light, "willow")
        s.blit(can, (0, 0))
        for x in range(4, 25, 3):
            ln = 5 + (x * 7) % 6
            for y in range(16, 16 + ln):
                if 0 <= y < 34:
                    s.set_at((x, y), dark if (x // 3) % 2 else base)
        return add_outline(s)
    raise ValueError(kind)


def build_boulder(col):
    s = new(16, 13)
    base = hexc(col)
    for y in range(13):
        for x in range(16):
            dx, dy = (x + 0.5 - 8) / 6.5, (y + 0.5 - 7.5) / 4.8
            if dx * dx + dy * dy <= 1:
                c = shade(base, 1.2) if (dx + dy) < -0.5 else shade(base, 0.8) if (dx + dy) > 0.6 else base
                s.set_at((x, y), c)
    return add_outline(s)


# --------------------------------------------------------------------------- buildings
def _rect(s, c, r):
    pygame.draw.rect(s, hexc(c) if isinstance(c, str) else c, r)


def _window(s, x, y, w=9, h=8):
    _rect(s, "#5a3a24", (x - 1, y - 1, w + 2, h + 2))
    _rect(s, "#ffe39a", (x, y, w, h))
    _rect(s, "#fff4c8", (x, y, w // 2, h // 2))
    pygame.draw.line(s, hexc("#5a3a24"), (x + w // 2, y), (x + w // 2, y + h - 1))
    pygame.draw.line(s, hexc("#5a3a24"), (x, y + h // 2), (x + w - 1, y + h // 2))


def _house(roof, roof_dark, wall, wall_dark, snow=False, chimney=True, sign=False):
    w, h = 58, 56
    s = new(w, h)
    _rect(s, wall, (6, 26, 46, 28))
    for y in range(29, 54, 4):
        pygame.draw.line(s, hexc(wall_dark), (6, y), (51, y))
    _rect(s, "#6b4430", (24, 38, 10, 16))
    _rect(s, "#7d5238", (25, 39, 8, 15))
    s.set_at((31, 46), hexc("#ffd050"))
    _window(s, 11, 33)
    _window(s, 38, 33)
    if chimney:
        _rect(s, "#8a7a7a", (40, 6, 6, 12))
        _rect(s, "#6a5a5a", (39, 5, 8, 3))
    pygame.draw.polygon(s, hexc(roof), [(1, 28), (10, 7), (48, 7), (57, 28)])
    for i, y in enumerate(range(11, 28, 4)):
        inset = int(10 - (y - 7) * 9 / 21)
        pygame.draw.line(s, hexc(roof_dark), (inset + 1, y), (w - inset - 2, y))
        for x in range(inset + 3 + (i % 2) * 3, w - inset - 3, 6):
            s.set_at((x, y - 1), hexc(roof_dark))
    if snow:
        pygame.draw.polygon(s, hexc("#f4f8fc"), [(9, 9), (10, 7), (48, 7), (49, 9)])
        for x in range(4, 54, 3):
            yy = 27 if x % 2 else 26
            pygame.draw.line(s, hexc("#f4f8fc"), (x, 25), (x, yy))
    if sign:
        _rect(s, "#5a3a24", (17, 13, 24, 11))
        _rect(s, PAPER, (18, 14, 22, 9))
        fish = [(22, 18), (23, 17), (24, 17), (25, 17), (26, 17), (27, 18), (26, 19), (25, 19), (24, 19),
                (23, 19), (28, 17), (28, 19), (29, 16), (29, 20)]
        for p in fish:
            s.set_at(p, hexc("#3a8ab8"))
        for x in range(31, 37):
            s.set_at((x, 18), hexc("#9a6a3a"))
        s.set_at((34, 17), hexc("#9a6a3a"))
    return add_outline(s)


def build_shop():
    s = _house("#c8574a", "#9a3e36", "#c8955a", "#a87440", chimney=False, sign=True)
    # crates by the door
    out = new(66, 56)
    out.blit(s, (0, 0))
    c = new(10, 9)
    _rect(c, "#b9844f", (0, 0, 10, 9))
    pygame.draw.line(c, hexc("#7d522f"), (0, 4), (9, 4))
    pygame.draw.line(c, hexc("#7d522f"), (0, 0), (9, 8))
    out.blit(add_outline_pad(c), (55, 44))
    return out


def add_outline_pad(s):
    w, h = s.get_size()
    p = new(w + 2, h + 2)
    p.blit(s, (1, 1))
    return add_outline(p)


def build_cottage():
    return _house("#5a7ac0", "#3e5a96", "#e8d0a8", "#c8ac80")


def build_hut():
    return _house("#7a8aa8", "#5a6a88", "#9a7a5a", "#7a5a3a", snow=True)


def build_forge():
    return _house("#4a3a3a", "#2e2424", "#7a6a6a", "#5a4a4a")


def build_stall():
    w, h = 54, 44
    s = new(w, h)
    for x in (5, 46):
        _rect(s, "#7a5034", (x, 12, 3, 30))
    _rect(s, "#b9844f", (3, 28, 48, 10))
    _rect(s, "#9a6a3e", (3, 36, 48, 4))
    pygame.draw.line(s, hexc("#7d522f"), (3, 28), (50, 28))
    # fish on the counter
    for i, col in enumerate(("#5a9ad0", "#e8805a", "#b8c8d8", "#e0c050")):
        fx = 8 + i * 11
        _rect(s, col, (fx, 24, 7, 4))
        s.set_at((fx - 1, 25), hexc(col))
        s.set_at((fx - 2, 24), hexc(col))
        s.set_at((fx - 2, 27), hexc(col))
        s.set_at((fx + 5, 25), OUTLINE)
    # striped awning
    for i in range(9):
        col = "#e8604a" if i % 2 == 0 else "#fff4e0"
        pygame.draw.polygon(s, hexc(col), [(2 + i * 6, 4), (8 + i * 6, 4), (8 + i * 6, 15), (2 + i * 6, 15)])
        pygame.draw.polygon(s, hexc(col), [(2 + i * 6, 15), (8 + i * 6, 15), (5 + i * 6, 18)])
    pygame.draw.line(s, hexc("#9a3e36"), (2, 4), (55, 4))
    return add_outline(s)


# --------------------------------------------------------------------------- props
def build_lantern():
    s = new(10, 24)
    _rect(s, "#5a3a24", (4, 8, 2, 15))
    _rect(s, "#4a3020", (3, 21, 4, 2))
    _rect(s, "#3a2a2a", (2, 2, 6, 7))
    _rect(s, "#ffe080", (3, 3, 4, 5))
    _rect(s, "#fff4c0", (3, 3, 2, 2))
    _rect(s, "#3a2a2a", (1, 1, 8, 2))
    return add_outline(s)


def build_sign():
    s = new(16, 16)
    _rect(s, "#7a5034", (7, 9, 2, 6))
    _rect(s, "#b9844f", (1, 2, 14, 8))
    pygame.draw.line(s, hexc("#8a5a34"), (3, 5), (12, 5))
    pygame.draw.line(s, hexc("#8a5a34"), (3, 7), (10, 7))
    return add_outline(s)


def build_campfire():
    sheet = new(48, 16)
    for f in range(3):
        s = new(16, 16)
        for (x, y) in ((2, 12), (13, 12), (4, 14), (11, 14), (7, 15), (2, 10), (13, 10)):
            pygame.draw.circle(s, hexc("#8a8a90"), (x, y), 1)
        pygame.draw.line(s, hexc("#7a5034"), (3, 13), (12, 10), 2)
        pygame.draw.line(s, hexc("#6a4430"), (3, 10), (12, 13), 2)
        hs = [6, 7, 6][f]
        sway = [0, 1, -1][f]
        pygame.draw.polygon(s, hexc("#ff7a2a"), [(4, 12), (11, 12), (8 + sway, 12 - hs - 2)])
        pygame.draw.polygon(s, hexc("#ffc040"), [(6, 12), (10, 12), (8 - sway, 12 - hs + 1)])
        s.set_at((8, 11), hexc("#fff4c0"))
        sheet.blit(s, (f * 16, 0))
    return sheet


def build_gate(vertical_bridge, open_):
    if vertical_bridge:   # fence spans horizontally across a north-south bridge
        s = new(34, 22)
        for x in (1, 30):
            _rect(s, "#6b4430", (x, 2, 3, 19))
            _rect(s, "#8a5a3a", (x, 2, 3, 2))
        if not open_:
            for y in (7, 13):
                _rect(s, "#b9844f", (4, y, 26, 3))
            for x in range(7, 30, 5):
                _rect(s, "#a87444", (x, 5, 2, 13))
            _lock(s, 14, 8)
        return add_outline(s)
    s = new(12, 40)     # fence spans vertically across an east-west bridge
    for y in (1, 34):
        _rect(s, "#6b4430", (4, y, 4, 5))
        _rect(s, "#8a5a3a", (4, y, 4, 2))
    if not open_:
        for x in (3, 7):
            _rect(s, "#b9844f", (x, 4, 2, 31))
        for y in range(8, 34, 5):
            _rect(s, "#a87444", (2, y, 8, 2))
        _lock(s, 3, 15)
    return add_outline(s)


def _lock(s, x, y):
    pygame.draw.rect(s, hexc("#c8c8d0"), (x + 1, y, 4, 3), 1)
    _rect(s, "#ffd050", (x, y + 2, 6, 5))
    s.set_at((x + 3, y + 4), OUTLINE)


def build_barrel():
    s = new(12, 14)
    _rect(s, "#a8703e", (1, 1, 10, 12))
    _rect(s, "#c48a50", (2, 1, 3, 12))
    for y in (3, 9):
        pygame.draw.line(s, hexc("#5a5a60"), (1, y), (10, y))
    _rect(s, "#7a5034", (2, 0, 8, 2))
    return add_outline_pad(s)


def build_cat():
    sheet = new(32, 14)
    orange, dark, light = hexc("#f0a050"), hexc("#c87830"), hexc("#fcd8a0")
    for f in range(2):
        s = new(16, 14)
        ry = 3.3 + 0.5 * f
        for y in range(14):
            for x in range(16):
                if ((x + 0.5 - 9.5) / 5.3) ** 2 + ((y + 0.5 - 9.8) / ry) ** 2 <= 1:
                    s.set_at((x, y), light if y >= 11 else orange)
                if (x + 0.5 - 4.5) ** 2 + (y + 0.5 - 8.5) ** 2 <= 9.5:
                    s.set_at((x, y), orange)
        for (x, y) in ((2, 5), (2, 4), (3, 5), (6, 5), (6, 4), (5, 5)):
            s.set_at((x, y), orange)
        s.set_at((2, 5), hexc("#ff9aa0"))
        s.set_at((6, 5), hexc("#ff9aa0"))
        for sx in (9, 12):
            for y in range(int(9.8 - ry) + 1, int(9.8 - ry) + 3):
                s.set_at((sx, y), dark)
        for x in range(9, 15):
            s.set_at((x, 13), dark)
        s.set_at((15, 12), dark)
        s.set_at((15, 11), dark)
        s = add_outline(s)
        for (x, y) in ((3, 8), (6, 8)):
            s.set_at((x, y), OUTLINE)
        s.set_at((4, 9), hexc("#e86a7a"))
        sheet.blit(s, (f * 16, 0))
    return sheet


def build_bobber():
    return from_strings([
        "..k...",
        ".kwk..",
        "kwwwk.",
        "krrrk.",
        ".krk..",
        "..k...",
    ], {"k": OUTLINE, "w": (255, 250, 240), "r": (230, 70, 60)})


# --------------------------------------------------------------------------- icons
def build_icons():
    """One sheet of 12x12 icons in a fixed order (see ICON_NAMES)."""
    sheet = new(12 * len(ICON_NAMES), 12)
    for i, name in enumerate(ICON_NAMES):
        s = new(12, 12)
        if name == "coin":
            pygame.draw.circle(s, hexc("#e8a830"), (6, 6), 4)
            pygame.draw.circle(s, hexc("#ffd050"), (6, 6), 3)
            pygame.draw.line(s, hexc("#e8a830"), (6, 4), (6, 8))
            s.set_at((4, 4), hexc("#fff4c0"))
        elif name == "star":
            pts = []
            for k in range(10):
                r = 5 if k % 2 == 0 else 2.2
                a = -math.pi / 2 + k * math.pi / 5
                pts.append((6 + math.cos(a) * r, 6 + math.sin(a) * r))
            pygame.draw.polygon(s, hexc("#ffd050"), pts)
        elif name == "sun":
            for k in range(8):
                a = k * math.pi / 4
                s.set_at((int(6 + math.cos(a) * 5), int(6 + math.sin(a) * 5)), hexc("#ffb030"))
            pygame.draw.circle(s, hexc("#ffd050"), (6, 6), 3)
        elif name == "moon":
            pygame.draw.circle(s, hexc("#f4ecc8"), (6, 6), 4)
            pygame.draw.circle(s, (0, 0, 0, 0), (8, 5), 3)
        elif name in ("cloud", "rain"):
            for (x, y, r) in ((4, 6, 2), (7, 5, 3), (9, 7, 2)):
                pygame.draw.circle(s, hexc("#e8eef4") if name == "cloud" else hexc("#a8b4c4"), (x, y), r)
            pygame.draw.rect(s, hexc("#e8eef4") if name == "cloud" else hexc("#a8b4c4"), (3, 6, 8, 3))
            if name == "rain":
                for x in (4, 7, 10):
                    s.set_at((x - 1, 10), hexc("#5aa8e8"))
                    s.set_at((x - 2, 11), hexc("#5aa8e8"))
        elif name == "fog":
            for y, x0 in ((3, 1), (6, 3), (9, 0)):
                pygame.draw.line(s, hexc("#d8dce4"), (x0, y), (x0 + 9, y))
        elif name == "bag":
            pygame.draw.circle(s, hexc("#b9844f"), (6, 7), 4)
            _rect(s, "#9a6a3e", (4, 2, 4, 3))
            pygame.draw.line(s, hexc("#5a3a24"), (4, 4), (8, 4))
        elif name == "worm":
            for x in range(2, 10):
                y = 6 + int(round(math.sin(x * 1.1) * 1.5))
                s.set_at((x, y), hexc("#e08a9a"))
                s.set_at((x, y + 1), hexc("#c86a7a"))
        elif name == "rod":
            pygame.draw.line(s, hexc("#a8784a"), (2, 10), (10, 2))
            pygame.draw.line(s, hexc("#e8e8e8"), (10, 2), (10, 8))
            pygame.draw.circle(s, hexc("#8a8a90"), (4, 8), 1)
        elif name == "lock":
            pygame.draw.rect(s, hexc("#c8c8d0"), (4, 2, 4, 5), 1)
            _rect(s, "#ffd050", (3, 5, 6, 5))
        elif name == "heart":
            s.blit(from_strings([".rr.rr.", "rrrrrrr", "rrrrrrr", ".rrrrr.", "..rrr..", "...r..."],
                                {"r": hexc("#ff6a8a")}), (2, 3))
        elif name == "book":
            _rect(s, "#5a7ac0", (2, 2, 8, 9))
            _rect(s, "#f4e4c1", (3, 3, 6, 7))
            pygame.draw.line(s, hexc("#5a7ac0"), (6, 3), (6, 9))
        elif name == "fish":
            pygame.draw.ellipse(s, hexc("#5a9ad0"), (3, 4, 7, 4))
            pygame.draw.polygon(s, hexc("#5a9ad0"), [(1, 3), (4, 6), (1, 9)])
            s.set_at((8, 5), OUTLINE)
        s = add_outline(s)
        sheet.blit(s, (i * 12, 0))
    return sheet


ICON_NAMES = ["coin", "star", "sun", "moon", "cloud", "rain", "fog", "bag", "worm", "rod", "lock", "heart",
              "book", "fish"]


# --------------------------------------------------------------------------- lights
_LIGHTS = {}


def light(radius, color=(255, 220, 160)):
    key = (radius, color)
    if key not in _LIGHTS:
        s = pygame.Surface((radius * 2, radius * 2))
        s.fill((0, 0, 0))
        steps = max(6, radius // 2)
        for i in range(steps, 0, -1):
            t = i / steps
            k = (1 - t) ** 1.6
            c = tuple(int(v * k) for v in color)
            pygame.draw.circle(s, c, (radius, radius), int(radius * t))
        _LIGHTS[key] = s
    return _LIGHTS[key]


# --------------------------------------------------------------------------- loader
class Art:
    def __init__(self):
        self.people = {name: load_person(name) for name in PEOPLE}
        self.tiles = load_tiles()
        fish_sheet = cached("fish", build_fish_sheet)
        self.fish = {fid: fish_sheet.subsurface((i * 24, 0, 24, 16)).copy()
                     for i, fid in enumerate(FISH_ORDER)}
        self.fish_dark = {}
        for fid, s in self.fish.items():
            d = s.copy()
            d.fill((40, 34, 52, 255), special_flags=pygame.BLEND_RGBA_MIN)
            self.fish_dark[fid] = d
        self.trees = {k: cached("tree_" + k, lambda k=k: build_tree(k))
                      for k in ("oak", "blossom", "apple", "pine", "snowpine", "dead", "willow")}
        self.boulders = {k: cached("boulder_" + k, lambda c=c: build_boulder(c))
                         for k, c in (("grey", "#9a9aa4"), ("snow", "#c8d4e0"), ("dark", "#4a3e44"),
                                      ("moss", "#7a8a5a"))}
        self.buildings = {
            "shop": cached("building_shop", build_shop),
            "cottage": cached("building_cottage", build_cottage),
            "hut": cached("building_hut", build_hut),
            "forge": cached("building_forge", build_forge),
            "stall": cached("building_stall", build_stall),
        }
        self.lantern = cached("lantern", build_lantern)
        self.sign = cached("sign", build_sign)
        self.campfire = slice_sheet(cached("campfire", build_campfire), 16, 16)[0]
        self.gates = {
            (True, False): cached("gate_ns_closed", lambda: build_gate(True, False)),
            (True, True): cached("gate_ns_open", lambda: build_gate(True, True)),
            (False, False): cached("gate_ew_closed", lambda: build_gate(False, False)),
            (False, True): cached("gate_ew_open", lambda: build_gate(False, True)),
        }
        self.barrel = cached("barrel", build_barrel)
        self.cat = slice_sheet(cached("cat", build_cat), 16, 14)[0]
        self.bobber = cached("bobber", build_bobber)
        icon_sheet = cached("icons", build_icons)
        self.icons = {name: icon_sheet.subsurface((i * 12, 0, 12, 12)).copy()
                      for i, name in enumerate(ICON_NAMES)}

    def fish_sprite(self, fid, mutation=None):
        return mutate_sprite(self.fish[fid], mutation)

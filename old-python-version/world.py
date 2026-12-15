"""The archipelago: map generation, ground rendering, water effects, collisions."""
import math
import random
from collections import deque

import pygame

from settings import TILE, MAP_W, MAP_H, VW, VH, hexc, shade, mix
from data import GATES
from entities import Prop, Gate, NPC, DIR_DOWN, DIR_LEFT, DIR_RIGHT, DIR_UP

TAU = math.pi * 2

(T_WATER, T_POND, T_FROSTW, T_MARSHW, T_LAVA,
 T_SAND, T_GRASS, T_SNOW, T_ICE, T_ROCK, T_MUD, T_PATH, T_PLANK_H, T_PLANK_V) = range(14)
WATERS = {T_WATER, T_POND, T_FROSTW, T_MARSHW, T_LAVA}
PLANKS = {T_PLANK_H, T_PLANK_V}
TILE_NAME = {T_SAND: "sand", T_GRASS: "grass", T_SNOW: "snow", T_ICE: "ice", T_ROCK: "rock",
             T_MUD: "mud", T_PATH: "path", T_PLANK_H: "plank_h", T_PLANK_V: "plank_v"}

DEPTH_COLS = [(0, hexc("#86dade")), (2, hexc("#62c3d6")), (4, hexc("#4aa8cd")), (8, hexc("#3887bd")),
              (12, hexc("#2c69a2")), (18, hexc("#23558c"))]
FLAT_WATER = {T_POND: hexc("#5fb3a6"), T_FROSTW: hexc("#7ec6e2"), T_MARSHW: hexc("#55806a"),
              T_LAVA: hexc("#ff7a2a")}

SIGN_TEXT = {
    "welcome": ["Willowmere Village", "SPACE / click: cast & reel.  E: talk.",
                "TAB: journal   I: bag   M: map   Q: bait"],
    "pond": ["Lily Pond", "Freshwater fish live here.", "Some only bite at night!"],
    "pier": ["The Old Pier", "The water past the end is dark and very deep.",
             "Big, rare fish lurk down there..."],
    "dock": ["Willow Dock", "Old Tobias posts fishing requests here."],
    "marsh": ["South: Mossy Marsh", "Bridge opens at level %d." % GATES["marsh"]],
    "frost": ["North-East: Frostpine", "Bridge opens at level %d." % GATES["frost"]],
    "ember": ["East: Ember Rock", "Bridge opens at level %d." % GATES["ember"],
              "Bring a heat-proof rod!"],
}


def depth_color(d):
    for (d0, c0), (d1, c1) in zip(DEPTH_COLS, DEPTH_COLS[1:]):
        if d <= d1:
            return mix(c0, c1, (d - d0) / float(d1 - d0))
    return DEPTH_COLS[-1][1]


class World:
    def __init__(self, art, seed=2024):
        self.art = art
        self.w, self.h = MAP_W, MAP_H
        self.rng = random.Random(seed)
        self.tiles = [[T_WATER] * self.w for _ in range(self.h)]
        self.region = [[None] * self.w for _ in range(self.h)]
        self.reserved = set()
        self.props = []
        self.npcs = []
        self.gates = []
        self.solid_grid = {}
        self._gen_land()
        self._gen_paths_and_bridges()
        self._compute_depth()
        self._place_village()
        self._place_outer()
        self._place_nature()
        for p in self.props:
            self._add_solid(p)
        self._render_ground()
        self._prepare_fx()

    # ------------------------------------------------------------------ helpers
    def inb(self, x, y):
        return 0 <= x < self.w and 0 <= y < self.h

    def blob(self, cx, cy, rx, ry, tile, region=None, amp=0.12, only=None, seed=0):
        r = random.Random(seed)
        ph = [r.uniform(0, TAU) for _ in range(3)]
        for y in range(max(0, int(cy - ry * 1.3) - 1), min(self.h, int(cy + ry * 1.3) + 2)):
            for x in range(max(0, int(cx - rx * 1.3) - 1), min(self.w, int(cx + rx * 1.3) + 2)):
                dx, dy = (x + 0.5 - cx) / rx, (y + 0.5 - cy) / ry
                a, d = math.atan2(dy, dx), math.hypot(dx, dy)
                lim = 1 + amp * (0.5 * math.sin(3 * a + ph[0]) + 0.3 * math.sin(5 * a + ph[1])
                                 + 0.2 * math.sin(8 * a + ph[2]))
                if d <= lim and (only is None or self.tiles[y][x] in only):
                    self.tiles[y][x] = tile
                    if region:
                        self.region[y][x] = region

    def fill(self, x0, y0, x1, y1, tile, only=None, region=None):
        for y in range(y0, y1 + 1):
            for x in range(x0, x1 + 1):
                if self.inb(x, y) and (only is None or self.tiles[y][x] in only):
                    self.tiles[y][x] = tile
                    if region:
                        self.region[y][x] = region
                    self.reserved.add((x, y))

    def is_land(self, x, y):
        return self.inb(x, y) and self.tiles[y][x] not in WATERS and self.tiles[y][x] not in PLANKS

    def walkable_tile(self, x, y):
        return self.inb(x, y) and self.tiles[y][x] not in WATERS

    # ------------------------------------------------------------------ generation
    def _gen_land(self):
        self.blob(34, 38, 15, 11, T_GRASS, "willow", amp=0.10, seed=1)
        self.blob(72, 14, 16, 9, T_SNOW, "frost", amp=0.12, seed=2)
        self.blob(78, 55, 14, 10, T_ROCK, "ember", amp=0.14, seed=3)
        self.blob(14, 64, 12, 7.5, T_MUD, "marsh", amp=0.14, seed=4)
        # sandy rim around Willowmere
        rim = []
        for y in range(self.h):
            for x in range(self.w):
                if self.tiles[y][x] == T_GRASS:
                    if any(self.inb(x + dx, y + dy) and self.tiles[y + dy][x + dx] == T_WATER
                           for dx in (-1, 0, 1) for dy in (-1, 0, 1)):
                        rim.append((x, y))
        for (x, y) in rim:
            self.tiles[y][x] = T_SAND
        # inland waters
        self.blob(27, 33, 4.2, 2.8, T_POND, amp=0.1, only={T_GRASS}, seed=5)
        self.blob(73, 13, 7.4, 4.5, T_ICE, amp=0.08, only={T_SNOW}, seed=6)
        self.blob(73, 13, 5.2, 3.0, T_FROSTW, amp=0.1, only={T_ICE}, seed=7)
        self.blob(81, 55, 5.0, 3.4, T_LAVA, amp=0.15, only={T_ROCK}, seed=8)
        self.blob(76, 60, 2.4, 1.6, T_LAVA, amp=0.1, only={T_ROCK}, seed=9)
        for i, (cx, cy, rx, ry) in enumerate([(9, 62, 2.6, 1.8), (15, 67, 3.0, 1.9), (18, 61.5, 2.0, 1.4),
                                              (7, 67.5, 1.8, 1.3), (12.5, 59.8, 1.6, 1.2)]):
            self.blob(cx, cy, rx, ry, T_MARSHW, amp=0.15, only={T_MUD}, seed=20 + i)

    def bridge(self, pts, region, width=2):
        cells = []
        first_water = None
        for (ax, ay), (bx, by) in zip(pts, pts[1:]):
            horiz = ay == by
            if horiz:
                step = 1 if bx > ax else -1
                rng_ = range(ax, bx + step, step)
            else:
                step = 1 if by > ay else -1
                rng_ = range(ay, by + step, step)
            for v in rng_:
                was_water = False
                for k in range(width):
                    x, y = (v, ay + k) if horiz else (ax + k, v)
                    if self.tiles[y][x] == T_WATER or self.tiles[y][x] in PLANKS:
                        if self.tiles[y][x] == T_WATER:
                            was_water = True
                        self.tiles[y][x] = T_PLANK_H if horiz else T_PLANK_V
                        self.region[y][x] = region
                cell = (v, ay) if horiz else (ax, v)
                cells.append((cell, horiz))
                if was_water and first_water is None:
                    first_water = len(cells) - 1
        return cells, first_water

    def _gen_paths_and_bridges(self):
        land = {T_GRASS, T_SAND}
        self.fill(20, 40, 47, 41, T_PATH, land)          # main street
        self.fill(40, 28, 41, 39, T_PATH, land)          # to Frostpine bridge
        self.fill(36, 42, 37, 49, T_PATH, land)          # to the dock
        self.fill(22, 42, 23, 45, T_PATH, land)          # to the marsh bridge
        self.fill(46, 42, 47, 44, T_PATH, land)          # to Ember bridge
        self.fill(19, 38, 21, 39, T_PATH, land)          # to the Old Pier
        self.fill(20, 38, 21, 41, T_PATH, land)

        self.bridge_info = {}
        self.bridge_info["marsh"] = self.bridge([(22, 42), (22, 62)], "bridge")
        self.bridge_info["frost"] = self.bridge([(40, 28), (64, 28), (63, 28), (63, 18)], "bridge")
        self.bridge_info["ember"] = self.bridge([(46, 43), (70, 43), (69, 43), (69, 50)], "bridge")
        self.bridge([(21, 38), (5, 38)], "pier")
        self.fill(2, 36, 6, 41, T_PLANK_H, {T_WATER}, "pier")
        self.bridge([(36, 46), (36, 54)], "dock")
        self.fill(34, 53, 39, 55, T_PLANK_H, {T_WATER}, "dock")
        # keep bridge ends free from trees
        for key, (cells, fw) in self.bridge_info.items():
            for (c, horiz) in cells:
                for k in range(-2, 4):
                    for j in range(-1, 3):
                        x, y = (c[0] + j, c[1] + k) if not horiz else (c[0] + k, c[1] + j)
                        self.reserved.add((x, y))

    def _compute_depth(self):
        INF = 999
        self.depth = [[INF] * self.w for _ in range(self.h)]
        q = deque()
        for y in range(self.h):
            for x in range(self.w):
                if self.tiles[y][x] != T_WATER and self.tiles[y][x] not in PLANKS:
                    self.depth[y][x] = 0
                    q.append((x, y))
        while q:
            x, y = q.popleft()
            d = self.depth[y][x] + 1
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                nx, ny = x + dx, y + dy
                if self.inb(nx, ny) and self.depth[ny][nx] > d:
                    self.depth[ny][nx] = d
                    q.append((nx, ny))

    # ------------------------------------------------------------------ zones
    def zone_at_px(self, px, py):
        tx, ty = int(px // TILE), int(py // TILE)
        if not self.inb(tx, ty):
            return None
        t = self.tiles[ty][tx]
        if t == T_POND:
            return "pond"
        if t == T_FROSTW:
            return "frost"
        if t == T_MARSHW:
            return "marsh"
        if t == T_LAVA:
            return "lava"
        if t == T_WATER:
            d = self.depth[ty][tx]
            return "coast" if d <= 3 else "ocean" if d <= 12 else "deep"
        return None

    def region_at_px(self, px, py):
        tx, ty = int(px // TILE), int(py // TILE)
        if not self.inb(tx, ty):
            return None
        return self.region[ty][tx]

    # ------------------------------------------------------------------ placement
    def _reserve_rect(self, r, margin=1):
        for ty in range(r.top // TILE - margin, (r.bottom - 1) // TILE + margin + 1):
            for tx in range(r.left // TILE - margin, (r.right - 1) // TILE + margin + 1):
                self.reserved.add((tx, ty))

    def _free_spot(self, tx, ty, ok=None):
        """Nearest walkable land tile to (tx, ty)."""
        ok = ok or self.is_land
        for r in range(0, 8):
            for dy in range(-r, r + 1):
                for dx in range(-r, r + 1):
                    if max(abs(dx), abs(dy)) != r:
                        continue
                    x, y = tx + dx, ty + dy
                    if ok(x, y) and (x, y) not in self._occupied:
                        return x, y
        return tx, ty

    def add_building(self, kind, x, y, lights, solid_off, interact=None, prompt=""):
        img = self.art.buildings[kind]
        sx, sy, sw, sh = solid_off
        solid = pygame.Rect(x + sx, y + sy, sw, sh)
        p = Prop(img, x, y, sort_y=solid.bottom, solid=solid, kind="building",
                 lights=[(lx, ly, r, c, True) for (lx, ly, r, c) in lights], interact=interact, prompt=prompt)
        self.props.append(p)
        self._reserve_rect(solid, 1)
        self._reserve_rect(pygame.Rect(solid.x, solid.bottom, solid.w, 24), 0)
        return p

    def add_lantern(self, fx, fy):
        img = self.art.lantern
        p = Prop(img, fx - 5, fy - 23, sort_y=fy, solid=pygame.Rect(fx - 2, fy - 3, 4, 3), kind="lantern",
                 lights=[(5, 5, 46, (255, 210, 140), True)])
        self.props.append(p)
        self.reserved.add((int(fx // TILE), int(fy // TILE)))
        return p

    def add_sign(self, fx, fy, key):
        p = Prop(self.art.sign, fx - 8, fy - 15, sort_y=fy, solid=pygame.Rect(fx - 3, fy - 3, 6, 3),
                 kind="sign", interact="sign", prompt="Read sign", data={"key": key})
        self.props.append(p)
        self.reserved.add((int(fx // TILE), int(fy // TILE)))
        return p

    def add_barrel(self, fx, fy):
        p = Prop(self.art.barrel, fx - 7, fy - 15, sort_y=fy, solid=pygame.Rect(fx - 6, fy - 5, 12, 5))
        self.props.append(p)
        self.reserved.add((int(fx // TILE), int(fy // TILE)))

    def add_npc(self, key, name, fx, fy, lines, action=None, face=DIR_DOWN):
        npc = NPC(key, name, fx, fy, self.art.people[key], lines, action, face)
        self.npcs.append(npc)
        tx, ty = int(fx // TILE), int(fy // TILE)
        for dx in (-1, 0, 1):
            for dy in (-1, 0, 1):
                self.reserved.add((tx + dx, ty + dy))
        return npc

    def _place_village(self):
        self._occupied = set()
        warm = (255, 200, 120)
        # Pip's Tackle shop
        self.add_building("shop", 672, 585, [(15, 37, 30, warm), (42, 37, 30, warm)], (6, 26, 46, 28))
        self.props.append(Prop(self.art.barrel, 727 - 1, 625, solid=pygame.Rect(727, 629, 11, 10)))
        self.add_npc("pip", "Pip", 716, 652, [
            "Welcome to Pip's Tackle! Best rods on the isles.",
            "Rods, bait, weather charms, bigger bags... take a look!"], "shop")
        # Player cottage + campfire + cat
        self.add_building("cottage", 446, 584, [(15, 37, 30, warm), (42, 37, 30, warm)], (6, 26, 46, 28))
        fire = Prop(None, 512, 676, sort_y=690, solid=pygame.Rect(514, 684, 12, 6), kind="campfire",
                    frames=self.art.campfire, fps=7, interact="campfire", prompt="Rest by the fire",
                    lights=[(8, 8, 80, (255, 190, 110), False)])
        self.props.append(fire)
        self._reserve_rect(fire.solid, 1)
        cat = Prop(None, 418, 628, sort_y=640, kind="cat", frames=self.art.cat, fps=1.2, interact="cat",
                   prompt="Pet Biscuit")
        self.props.append(cat)
        self.reserved.add((26, 39))
        # Fish market stall
        self.add_building("stall", 604, 676, [], (3, 26, 48, 14))
        self.add_npc("marla", "Marla", 670, 712, [
            "Fresh catch? I'll buy anything that swims!",
            "...and most things that don't."], "market", face=DIR_LEFT)
        self.add_barrel(590, 718)
        # Dock + Tobias
        self.add_npc("tobias", "Old Tobias", 590, 872, [
            "Ahoy there, young angler! Old Tobias at your service.",
            "Folks around here need fish. I keep a list of requests."], "bounty", face=DIR_DOWN)
        self.add_lantern(630, 862)
        self.add_barrel(552, 866)
        self.add_sign(611, 755, "dock")
        # lanterns & signs on the main street
        self.add_lantern(392, 636)
        self.add_lantern(600, 636)
        self.add_lantern(768, 694)
        self.add_lantern(330, 622)
        self.add_sign(566, 636, "welcome")
        self.add_sign(360, 600, "pond")
        self.add_sign(312, 636, "pier")
        self.add_sign(345, 720, "marsh")
        self.add_sign(676, 470, "frost")
        self.add_sign(778, 732, "ember")
        # Old Pier end
        self.add_lantern(42, 590)
        self.add_barrel(70, 650)
        # gates
        for key, along_x in (("marsh", False), ("frost", True), ("ember", True)):
            cells, fw = self.bridge_info[key]
            (cx, cy), horiz = cells[min(len(cells) - 1, (fw or 0) + 1)]
            g = Gate(self.art, key, GATES[key], cx, cy, horiz)
            self.gates.append(g)
            self.props.append(g)

    def _place_outer(self):
        warm = (255, 200, 120)
        # Frostpine
        self.add_building("hut", 944, 160, [(15, 37, 30, warm), (42, 37, 30, warm)], (6, 26, 46, 28))
        x, y = self._free_spot(64, 15)
        self.add_npc("yuki", "Yuki", x * 16 + 8, y * 16 + 12, [
            "Oh! A visitor. Welcome to Frostpine.",
            "The lake never fully freezes. The fish like it that way.",
            "Aurora Salmon only rise when the night sky is dancing."])
        self.add_lantern(1010, 232)
        # Ember Rock
        self.add_building("forge", 1110, 802, [(15, 37, 30, (255, 150, 80)), (42, 37, 30, (255, 150, 80))],
                          (6, 26, 46, 28))
        x, y = self._free_spot(72, 56)
        self.add_npc("cinder", "Cinder", x * 16 + 8, y * 16 + 12, [
            "Lava fishing? You'll need a Magma Rod, friend.",
            "Pip sells them back in Willowmere. Pricey, but worth it.",
            "Fish from the caldera sell for a fortune."])
        # Mossy Marsh
        x, y = self._free_spot(20, 64)
        self.add_npc("fen", "Fen", x * 16 + 8, y * 16 + 12, [
            "Shh... you'll scare the loaches.",
            "The Bogfather only comes out at night. Big as a rowboat!",
            "Marsh fish are slippery. A steady rod helps."])
        self.add_lantern(*self._px(*self._free_spot(17, 60)))
        self.add_lantern(*self._px(*self._free_spot(66, 22)))
        self.add_lantern(*self._px(*self._free_spot(74, 50)))

    def _px(self, tx, ty):
        return tx * 16 + 8, ty * 16 + 12

    def _place_nature(self):
        rng = random.Random(77)
        trees = set()
        for y in range(2, self.h - 2):
            for x in range(2, self.w - 2):
                t = self.tiles[y][x]
                if (x, y) in self.reserved:
                    continue
                near_water = any(not self.is_land(x + dx, y + dy) or self.tiles[y + dy][x + dx] == T_PATH
                                 for dx in (-2, -1, 0, 1, 2) for dy in (-2, -1, 0, 1))
                if near_water:
                    continue
                if any((x + dx, y + dy) in trees for dx in (-1, 0, 1) for dy in (-1, 0, 1)):
                    continue
                r = rng.random()
                kind = None
                if t == T_GRASS and r < 0.10:
                    kind = rng.choice(["oak", "oak", "blossom", "apple", "blossom"])
                elif t == T_SNOW and r < 0.12:
                    kind = "snowpine"
                elif t == T_ROCK and r < 0.04:
                    kind = "dead"
                elif t == T_MUD and r < 0.07:
                    kind = "willow"
                if kind:
                    img = self.art.trees[kind]
                    w, h = img.get_size()
                    p = Prop(img, x * 16 + 8 - w // 2, y * 16 + 15 - h, sort_y=y * 16 + 14,
                             solid=pygame.Rect(x * 16 + 4, y * 16 + 9, 8, 6), kind="tree")
                    self.props.append(p)
                    trees.add((x, y))
                    continue
                boulder = None
                if r > 0.985:
                    boulder = {T_GRASS: "grey", T_SAND: "grey", T_SNOW: "snow", T_ROCK: "dark",
                               T_MUD: "moss"}.get(t)
                elif t == T_ROCK and r > 0.95:
                    boulder = "dark"
                if boulder:
                    img = self.art.boulders[boulder]
                    p = Prop(img, x * 16, y * 16 + 3, sort_y=y * 16 + 14,
                             solid=pygame.Rect(x * 16 + 2, y * 16 + 7, 12, 7), kind="boulder")
                    self.props.append(p)
                    trees.add((x, y))

    def _add_solid(self, p):
        if p.solid is None or isinstance(p, Gate):
            return
        r = p.solid
        for ty in range(r.top // TILE, (r.bottom - 1) // TILE + 1):
            for tx in range(r.left // TILE, (r.right - 1) // TILE + 1):
                self.solid_grid.setdefault((tx, ty), []).append(r)

    # ------------------------------------------------------------------ collision
    def collides(self, rect):
        for ty in range(rect.top // TILE, (rect.bottom - 1) // TILE + 1):
            for tx in range(rect.left // TILE, (rect.right - 1) // TILE + 1):
                if not self.walkable_tile(tx, ty):
                    return True
                for r in self.solid_grid.get((tx, ty), ()):
                    if rect.colliderect(r):
                        return True
        for g in self.gates:
            if not g.open and rect.colliderect(g.solid):
                return True
        for n in self.npcs:
            if rect.colliderect(n.solid):
                return True
        return False

    # ------------------------------------------------------------------ ground render
    def _render_ground(self):
        tiles = self.art.tiles
        rng = random.Random(99)
        g = pygame.Surface((self.w * TILE, self.h * TILE))
        for y in range(self.h):
            for x in range(self.w):
                t = self.tiles[y][x]
                r = pygame.Rect(x * TILE, y * TILE, TILE, TILE)
                if t == T_WATER:
                    g.fill(depth_color(self.depth[y][x]), r)
                elif t in FLAT_WATER:
                    g.fill(FLAT_WATER[t], r)
                    if t == T_LAVA:
                        for _ in range(5):
                            g.set_at((r.x + rng.randrange(16), r.y + rng.randrange(16)), hexc("#d8501a"))
                    elif t == T_MARSHW:
                        for _ in range(3):
                            g.set_at((r.x + rng.randrange(16), r.y + rng.randrange(16)), hexc("#4a7058"))
                else:
                    g.blit(tiles[TILE_NAME[t]][rng.randrange(4)], r)
        # shorelines
        for y in range(self.h):
            for x in range(self.w):
                t = self.tiles[y][x]
                if t in WATERS:
                    base = g.get_at((x * TILE + 8, y * TILE + 8))
                    light = mix(base, (255, 255, 255), 0.28 if t != T_LAVA else 0.4)
                    for dx, dy in ((0, -1), (0, 1), (-1, 0), (1, 0)):
                        if self.is_land(x + dx, y + dy):
                            self._edge(g, x, y, dx, dy, light, 2)
                elif t not in PLANKS:
                    base = g.get_at((x * TILE + 8, y * TILE + 8))
                    for dx, dy in ((0, -1), (0, 1), (-1, 0), (1, 0)):
                        nx, ny = x + dx, y + dy
                        if self.inb(nx, ny) and self.tiles[ny][nx] in WATERS:
                            dark = shade(base, 0.82) if self.tiles[ny][nx] != T_LAVA else hexc("#3a2a2a")
                            self._edge(g, x, y, dx, dy, dark, 2)
                elif t in PLANKS:
                    horiz = t == T_PLANK_H
                    for dx, dy in (((0, -1), (0, 1)) if horiz else ((-1, 0), (1, 0))):
                        nx, ny = x + dx, y + dy
                        if self.inb(nx, ny) and self.tiles[ny][nx] in WATERS:
                            self._edge(g, x, y, dx, dy, hexc("#6b4430"), 2)
                            if (x + y) % 3 == 0:
                                px = x * TILE + (2 if horiz else (0 if dx < 0 else 13))
                                py = y * TILE + (0 if dy < 0 else 13) if horiz else y * TILE + 2
                                g.fill(hexc("#4a3020"), (px, py, 3, 3))
        # decorations
        flowers = [hexc("#ff8fb0"), hexc("#fff27a"), hexc("#ffffff"), hexc("#b49cff"), hexc("#ff9a5a")]
        for y in range(self.h):
            for x in range(self.w):
                t = self.tiles[y][x]
                X, Y = x * TILE, y * TILE
                r = rng.random()
                if t == T_GRASS and r < 0.16 and (x, y) not in self._occupied:
                    c = rng.choice(flowers)
                    fx, fy = X + rng.randrange(2, 13), Y + rng.randrange(2, 13)
                    for (ox, oy) in ((0, -1), (-1, 0), (1, 0), (0, 1)):
                        g.set_at((fx + ox, fy + oy), c)
                    g.set_at((fx, fy), hexc("#ffd050"))
                elif t == T_GRASS and r < 0.30:
                    fx, fy = X + rng.randrange(2, 12), Y + rng.randrange(4, 13)
                    for i in range(3):
                        g.set_at((fx + i * 2, fy - (i % 2)), hexc("#5f9448"))
                        g.set_at((fx + i * 2, fy - 1 - (i % 2)), hexc("#6fa356"))
                elif t == T_SAND and r < 0.05:
                    fx, fy = X + rng.randrange(3, 12), Y + rng.randrange(3, 12)
                    g.set_at((fx, fy), hexc("#ffb0a0"))
                    g.set_at((fx + 1, fy), hexc("#ffd0c0"))
                elif t == T_POND and r < 0.2:
                    self._lily(g, X + rng.randrange(2, 9), Y + rng.randrange(2, 10), rng)
                elif t == T_MUD and r < 0.25:
                    near = any(self.inb(x + dx, y + dy) and self.tiles[y + dy][x + dx] == T_MARSHW
                               for dx in (-1, 0, 1) for dy in (-1, 0, 1))
                    if near:
                        for i in range(3):
                            bx = X + rng.randrange(2, 14)
                            hgt = rng.randrange(4, 8)
                            pygame.draw.line(g, hexc("#4a6a30"), (bx, Y + 14), (bx, Y + 14 - hgt))
                            g.fill(hexc("#7a5034"), (bx, Y + 13 - hgt, 1, 3))
                elif t == T_ROCK and r < 0.06:
                    fx, fy = X + rng.randrange(2, 12), Y + rng.randrange(2, 12)
                    pygame.draw.line(g, hexc("#c0502a"), (fx, fy), (fx + 3, fy + 1))
                elif t == T_SNOW and r < 0.1:
                    g.set_at((X + rng.randrange(16), Y + rng.randrange(16)), hexc("#b8d0e8"))
        self.ground = g.convert()

    def _edge(self, g, x, y, dx, dy, color, w):
        X, Y = x * TILE, y * TILE
        if dy == -1:
            g.fill(color, (X, Y, TILE, w))
        elif dy == 1:
            g.fill(color, (X, Y + TILE - w, TILE, w))
        elif dx == -1:
            g.fill(color, (X, Y, w, TILE))
        else:
            g.fill(color, (X + TILE - w, Y, w, TILE))

    def _lily(self, g, x, y, rng):
        pygame.draw.ellipse(g, hexc("#5aa04a"), (x, y, 7, 5))
        pygame.draw.ellipse(g, hexc("#4a8a3e"), (x, y, 7, 5), 1)
        g.set_at((x + 3, y + 2), hexc("#5fb3a6"))
        g.set_at((x + 4, y + 2), hexc("#5fb3a6"))
        if rng.random() < 0.35:
            g.set_at((x + 2, y + 1), hexc("#ffb0d0"))
            g.set_at((x + 1, y + 1), hexc("#ff8ab8"))

    # ------------------------------------------------------------------ fx
    def _prepare_fx(self):
        rng = random.Random(5)
        self.hash = [[rng.random() for _ in range(self.w)] for _ in range(self.h)]
        self.shore = [[0] * self.w for _ in range(self.h)]
        for y in range(self.h):
            for x in range(self.w):
                if self.tiles[y][x] in WATERS:
                    m = 0
                    for bit, (dx, dy) in ((1, (0, -1)), (2, (0, 1)), (4, (-1, 0)), (8, (1, 0))):
                        if self.is_land(x + dx, y + dy):
                            m |= bit
                    self.shore[y][x] = m
        self.sparkles = []
        for a in (70, 130, 190):
            s = pygame.Surface((3, 1), pygame.SRCALPHA)
            s.fill((255, 255, 255, a))
            self.sparkles.append(s)
        # hotspot candidates: water tiles reachable from shore / bridges
        self.hotspot_spots = []
        for y in range(1, self.h - 1):
            for x in range(1, self.w - 1):
                if self.tiles[y][x] in WATERS and self.tiles[y][x] != T_LAVA:
                    near = False
                    for dy in range(-4, 5):
                        for dx in range(-4, 5):
                            if abs(dx) + abs(dy) >= 2 and self.walkable_tile(x + dx, y + dy):
                                near = True
                                break
                        if near:
                            break
                    if near:
                        self.hotspot_spots.append((x, y))

    def draw_water_fx(self, surf, cx, cy, t):
        x0, y0 = int(cx // TILE), int(cy // TILE)
        for ty in range(max(0, y0), min(self.h, y0 + VH // TILE + 2)):
            row = self.tiles[ty]
            for tx in range(max(0, x0), min(self.w, x0 + VW // TILE + 2)):
                tt = row[tx]
                if tt not in WATERS:
                    continue
                h = self.hash[ty][tx]
                X, Y = tx * TILE - cx, ty * TILE - cy
                if tt == T_LAVA:
                    ph = (t * 0.5 + h * 10) % 1.0
                    if h < 0.45:
                        bx, by = X + int(h * 97) % 12 + 2, Y + int(h * 53) % 10 + 3
                        rad = int(ph * 3)
                        pygame.draw.circle(surf, (255, 200, 90) if ph < 0.7 else (255, 150, 60), (bx, by), rad)
                    if h > 0.8:
                        surf.fill((255, 230, 140), (X + int(h * 31) % 12, Y + int(h * 71) % 12, 2, 1))
                else:
                    if h < 0.55:
                        ph = (t * 0.35 + h * 7) % 1.0
                        a = math.sin(ph * math.pi)
                        idx = 2 if a > 0.8 else 1 if a > 0.45 else 0 if a > 0.15 else -1
                        if idx >= 0:
                            sx = X + int(h * 97) % 11 + int(ph * 3)
                            sy = Y + int(h * 53) % 12 + 2
                            surf.blit(self.sparkles[idx], (sx, sy))
                    m = self.shore[ty][tx]
                    if m:
                        off = int(2.5 + 1.5 * math.sin(t * 1.8 + tx * 0.7 + ty * 0.5))
                        c = (235, 250, 252) if tt != T_MARSHW else (170, 200, 170)
                        if m & 1:
                            surf.fill(c, (X + 1, Y + off, 14, 1))
                        if m & 2:
                            surf.fill(c, (X + 1, Y + 15 - off, 14, 1))
                        if m & 4:
                            surf.fill(c, (X + off, Y + 1, 1, 14))
                        if m & 8:
                            surf.fill(c, (X + 15 - off, Y + 1, 1, 14))

    def visible_props(self, cx, cy):
        view = pygame.Rect(cx - 48, cy - 48, VW + 96, VH + 96)
        out = []
        for p in self.props:
            if view.collidepoint(p.x, p.y) or view.collidepoint(p.x + p.w, p.y + p.h):
                out.append(p)
        for n in self.npcs:
            if view.collidepoint(n.x, n.y):
                out.append(n)
        return out

    # ------------------------------------------------------------------ map image
    def minimap(self):
        cols = {T_SAND: hexc("#f0d9a0"), T_GRASS: hexc("#8bc06a"), T_SNOW: hexc("#eef4fa"), T_ICE: hexc("#bfe3f2"),
                T_ROCK: hexc("#5e4e56"), T_MUD: hexc("#6f7c48"), T_PATH: hexc("#d8b88a"),
                T_PLANK_H: hexc("#9a6a3e"), T_PLANK_V: hexc("#9a6a3e")}
        s = pygame.Surface((self.w, self.h))
        for y in range(self.h):
            for x in range(self.w):
                t = self.tiles[y][x]
                if t == T_WATER:
                    c = depth_color(self.depth[y][x])
                elif t in FLAT_WATER:
                    c = FLAT_WATER[t]
                else:
                    c = cols[t]
                s.set_at((x, y), c)
        for p in self.props:
            if p.kind == "tree":
                s.set_at((int(p.ipos[0] // TILE), int(p.sort_y // TILE)), hexc("#467a3f"))
            elif p.kind == "building":
                r = p.solid
                s.fill(hexc("#b5524a"), (r.x // TILE, r.y // TILE, max(1, r.w // TILE), max(1, r.h // TILE)))
        return s

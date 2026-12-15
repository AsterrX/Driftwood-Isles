"""Driftwood Isles - a small, cozy pixel fishing game.

Run with:  python3 main.py
"""
import json
import math
import os
import random
import sys

os.environ.setdefault("PYGAME_HIDE_SUPPORT_PROMPT", "1")
import pygame

from settings import (TITLE, VW, VH, TILE, FPS, DAY_LENGTH, START_HOUR, SAVE_PATH, OUTLINE, INK, INK_LIGHT,
                      WHITE, GOLD, RED, RARITY_COLOR, clamp, mix, hexc)
from data import (FISH, FISH_BY_ZONE, ZONES, ROD_BY_ID, BAIT_BY_ID, BAITS, BAGS, RARITY_XP, GATES,
                  REGION_NAMES, xp_to_next)
import art as artmod
import audio as audiomod
import ui
import menus
from world import World, SIGN_TEXT, T_LAVA
from entities import Player, DIR_VEC
from fishing import Fishing

WEATHER_WEIGHTS = {"clear": 50, "cloudy": 25, "rain": 20, "fog": 5}
AMBIENT_KEYS = [(0, (66, 74, 138)), (4.5, (72, 80, 145)), (6.0, (190, 150, 170)), (7.3, (255, 228, 205)),
                (9, (255, 255, 255)), (17, (255, 250, 240)), (18.7, (255, 190, 150)), (20.0, (140, 120, 175)),
                (21.5, (78, 84, 148)), (24, (66, 74, 138))]
UNLOCK_TEXT = {"marsh": "The bridge to Mossy Marsh is open!", "frost": "The bridge to Frostpine is open!",
               "ember": "The bridge to Ember Rock is open!"}


def ambient_at(hour):
    for (h0, c0), (h1, c1) in zip(AMBIENT_KEYS, AMBIENT_KEYS[1:]):
        if h0 <= hour <= h1:
            return mix(c0, c1, (hour - h0) / (h1 - h0))
    return AMBIENT_KEYS[0][1]


class Game:
    def __init__(self):
        try:
            pygame.mixer.pre_init(22050, -16, 1, 512)
        except Exception:
            pass
        pygame.init()
        flags = pygame.SCALED | pygame.RESIZABLE
        self.screen = pygame.display.set_mode((VW, VH), flags)
        pygame.display.set_caption(TITLE)
        ui.init_fonts()
        self.loading("Painting pixels...")
        self.art = artmod.Art()
        try:
            pygame.display.set_icon(pygame.transform.scale(self.art.fish["moonlit_koi"], (48, 32)))
        except Exception:
            pass
        self.loading("Building the islands...")
        self.world = World(self.art)
        self.minimap = self.world.minimap()
        audiomod.ensure_audio(self.loading)
        self.audio = audiomod.Audio()
        self.clock_obj = pygame.time.Clock()
        self.state = "title"
        self.title_sel = 0
        self.title_rects = []
        self.time = 0.0
        self.running = True
        self.new_game_state()
        self.has_save = os.path.exists(SAVE_PATH)
        self.build_overlays()
        self.audio.start_music()

    # ------------------------------------------------------------------ setup
    def loading(self, msg):
        for e in pygame.event.get():
            if e.type == pygame.QUIT:
                pygame.quit()
                sys.exit()
        self.screen.fill(hexc("#2b3a5a"))
        ui.text(self.screen, TITLE, (VW // 2, VH // 2 - 30), WHITE, font="t", align="center")
        ui.text(self.screen, msg, (VW // 2, VH // 2 + 14), (180, 200, 230), align="center")
        ui.text(self.screen, "(first launch builds the art & music - just a moment)", (VW // 2, VH // 2 + 28),
                (120, 140, 170), align="center")
        pygame.display.flip()

    def build_overlays(self):
        rng = random.Random(3)
        self.fog_img = pygame.Surface((VW * 2, VH), pygame.SRCALPHA)
        for _ in range(26):
            w, h = rng.randint(80, 200), rng.randint(30, 70)
            x, y = rng.randint(0, VW * 2 - w), rng.randint(-20, VH - h + 20)
            for i in range(4):
                pygame.draw.ellipse(self.fog_img, (235, 240, 245, 22), (x + i * 6, y + i * 4, w - i * 12, h - i * 8))
        # make it tile horizontally
        self.fog_img.blit(self.fog_img, (VW, 0), (0, 0, VW, VH))
        self.cloud_img = pygame.Surface((640, 480), pygame.SRCALPHA)
        for _ in range(9):
            w, h = rng.randint(90, 180), rng.randint(50, 90)
            x, y = rng.randint(0, 640 - w), rng.randint(0, 480 - h)
            for (ox, oy, sw, sh) in ((0, 10, w, h - 20), (w // 4, 0, w // 2, h), (w // 8, 5, w * 3 // 4, h - 10)):
                pygame.draw.ellipse(self.cloud_img, (20, 30, 50, 30), (x + ox, y + oy, sw, sh))
        self.dark = pygame.Surface((VW, VH))

    def new_game_state(self):
        self.player = Player(33 * TILE + 8, 41 * TILE + 8, self.art.people["player"])
        self.coins = 40
        self.level = 1
        self.xp = 0
        self.rods_owned = ["willow"]
        self.rod_id = "willow"
        self.baits = {"worm": 10}
        self.bait_sel = "worm"
        self.bag = []
        self.bag_level = 0
        self.journal = {}
        self.stats = {"caught": 0, "earned": 0, "pets": 0}
        self.clock = START_HOUR
        self.day = 1
        self.weather = "clear"
        self.weather_left = 5.0
        self.talked = set()
        self.bounties = []
        for _ in range(3):
            self.bounties.append(self.new_bounty())
        self.reset_runtime()

    def reset_runtime(self):
        self.fishing = Fishing(self)
        self.menu = None
        self.result = None
        self.result_t = 0.0
        self.toasts = []
        self.float_texts = []
        self.banner = None
        self.banner_t = 0.0
        self.last_region = None
        self.hotspots = []
        self.hotspot_timer = 4.0
        self.rain = [[random.uniform(0, VW), random.uniform(0, VH)] for _ in range(110)]
        self.flakes = [[random.uniform(0, VW), random.uniform(0, VH), random.uniform(0, 6)] for _ in range(70)]
        self.embers = [[random.uniform(0, VW), random.uniform(0, VH), random.uniform(0, 6)] for _ in range(40)]
        self.splashes = []
        self.flies = []
        self.butterflies = []
        self.hearts = []
        self.interact_target = None
        self.fade = 0.0
        self.autosave_t = 60.0
        self.cam_x = self.player.x - VW / 2
        self.cam_y = self.player.y - VH / 2
        self.update_gates(announce=False)

    # ------------------------------------------------------------------ save / load
    def save(self):
        data = dict(version=1, coins=self.coins, level=self.level, xp=self.xp, rods_owned=self.rods_owned,
                    rod_id=self.rod_id, baits=self.baits, bait_sel=self.bait_sel, bag=self.bag,
                    bag_level=self.bag_level, journal=self.journal, stats=self.stats, clock=self.clock,
                    day=self.day, weather=self.weather, weather_left=self.weather_left,
                    talked=sorted(self.talked), bounties=self.bounties,
                    pos=[self.player.x, self.player.y])
        tmp = SAVE_PATH + ".tmp"
        with open(tmp, "w") as f:
            json.dump(data, f)
        os.replace(tmp, SAVE_PATH)
        self.has_save = True

    def save_and_toast(self):
        try:
            self.save()
            self.toast("Game saved.", GOLD)
        except Exception as ex:
            self.toast("Could not save: %s" % ex, RED)

    def load(self):
        try:
            with open(SAVE_PATH) as f:
                d = json.load(f)
        except Exception:
            return False
        self.new_game_state()
        self.coins = d.get("coins", self.coins)
        self.level = d.get("level", 1)
        self.xp = d.get("xp", 0)
        self.rods_owned = [r for r in d.get("rods_owned", ["willow"]) if r in ROD_BY_ID] or ["willow"]
        self.rod_id = d.get("rod_id", "willow") if d.get("rod_id") in self.rods_owned else "willow"
        self.baits = {k: v for k, v in d.get("baits", {}).items() if k in BAIT_BY_ID}
        self.bait_sel = d.get("bait_sel") if d.get("bait_sel") in self.baits else None
        self.bag = [c for c in d.get("bag", []) if c.get("fid") in FISH]
        self.bag_level = d.get("bag_level", 0)
        self.journal = {k: v for k, v in d.get("journal", {}).items() if k in FISH}
        self.stats.update(d.get("stats", {}))
        self.clock = d.get("clock", START_HOUR)
        self.day = d.get("day", 1)
        self.weather = d.get("weather", "clear")
        self.weather_left = d.get("weather_left", 4.0)
        self.talked = set(d.get("talked", []))
        bs = [b for b in d.get("bounties", []) if b.get("fid") in FISH]
        self.bounties = bs + [self.new_bounty() for _ in range(3 - len(bs))]
        pos = d.get("pos")
        if pos and not self.world.collides(self.player.rect_at(pos[0], pos[1])):
            self.player.x, self.player.y = pos
        self.reset_runtime()
        return True

    def quit(self):
        if self.state == "play":
            try:
                self.save()
            except Exception:
                pass
        self.running = False

    # ------------------------------------------------------------------ helpers
    def rod(self):
        return ROD_BY_ID[self.rod_id]

    def current_bait(self):
        if self.bait_sel and self.baits.get(self.bait_sel, 0) > 0:
            return BAIT_BY_ID[self.bait_sel]
        return None

    def bag_cap(self):
        return BAGS[self.bag_level]

    def is_night(self):
        return self.clock >= 20 or self.clock < 6

    def toast(self, msg, color=WHITE):
        self.toasts.append([msg, color, 3.2])
        if len(self.toasts) > 6:
            self.toasts.pop(0)

    def float_text(self, txt, x, y, color=WHITE):
        self.float_texts.append([txt, x, y, color, 1.2])

    def earn(self, n):
        self.coins += n
        self.stats["earned"] = self.stats.get("earned", 0) + n
        self.audio.play("coin")
        self.float_text("+%dc" % n, self.player.x, self.player.y - 22, GOLD)

    def set_weather(self, w, hours=None):
        self.weather = w
        self.weather_left = hours if hours else random.uniform(3, 7)

    def unlocked_zones(self):
        z = ["pond", "coast", "ocean", "deep"]
        if self.level >= GATES["marsh"]:
            z.append("marsh")
        if self.level >= GATES["frost"]:
            z.append("frost")
        if self.level >= GATES["ember"] and any(ROD_BY_ID[r]["lava"] for r in self.rods_owned):
            z.append("lava")
        return z

    def new_bounty(self):
        allowed = {"Common", "Uncommon"} | ({"Rare"} if self.level >= 3 else set())
        taken = {b["fid"] for b in getattr(self, "bounties", [])}
        cands = [fid for z in self.unlocked_zones() for fid in FISH_BY_ZONE[z]
                 if FISH[fid]["rarity"] in allowed and fid not in taken and FISH[fid]["weather"] is None]
        fid = random.choice(cands)
        f = FISH[fid]
        need = {"Common": random.randint(2, 4), "Uncommon": random.randint(1, 2), "Rare": 1}[f["rarity"]]
        reward = int(f["value"] * need * 2.2 + 20)
        return dict(fid=fid, need=need, have=0, reward=reward, xp=RARITY_XP[f["rarity"]] * need * 2)

    def mastery_luck(self, zone):
        if not zone:
            return 0.0
        fids = FISH_BY_ZONE.get(zone, [])
        return 0.25 if fids and all(f in self.journal for f in fids) else 0.0

    def add_xp(self, n):
        self.xp += n
        while self.xp >= xp_to_next(self.level):
            self.xp -= xp_to_next(self.level)
            self.level += 1
            self.audio.play("levelup")
            self.toast("LEVEL UP! You are now level %d." % self.level, GOLD)
            self.float_text("LEVEL UP!", self.player.x, self.player.y - 34, GOLD)
            self.update_gates(announce=True)

    def update_gates(self, announce):
        for g in self.world.gates:
            should = self.level >= g.level
            if should and not g.open and announce:
                self.toast(UNLOCK_TEXT[g.region], (150, 230, 150))
            g.set_open(should)

    def hotspot_at(self, x, y):
        for h in self.hotspots:
            if (h["x"] - x) ** 2 + (h["y"] - y) ** 2 < 24 ** 2:
                return h
        return None

    # ------------------------------------------------------------------ catching
    def on_catch(self, c):
        f = FISH[c["fid"]]
        res = dict(c)
        j = self.journal.get(c["fid"])
        zone_before = self.mastery_luck(f["zone"]) if not f["junk"] else 0
        if j is None:
            res["new"] = True
            self.journal[c["fid"]] = {"count": 1, "best": c["w"]}
        else:
            j["count"] += 1
            if c["w"] > j["best"]:
                j["best"] = c["w"]
                res["record"] = True
        xp = RARITY_XP[f["rarity"]] * (1.5 if c["mut"] else 1)
        xp = int(xp * (2 if res.get("new") else 1))
        if len(self.bag) < self.bag_cap():
            self.bag.append(dict(c))
            res["note"] = "+%d XP" % xp + ("   (first catch bonus!)" if res.get("new") else "")
        else:
            res["note"] = "Bag full! Released it. Sell fish at Marla's."
            res["bad"] = True
        b = self.current_bait()
        if b:
            self.baits[b["id"]] -= 1
            if self.baits[b["id"]] <= 0:
                del self.baits[b["id"]]
                self.bait_sel = next(iter(self.baits), None)
                self.toast("Out of %s!" % b["name"])
        for bt in self.bounties:
            if bt["fid"] == c["fid"] and bt["have"] < bt["need"]:
                bt["have"] += 1
                if bt["have"] == bt["need"]:
                    self.toast("Request ready! Visit Old Tobias.", (150, 230, 150))
        self.stats["caught"] = self.stats.get("caught", 0) + 1
        self.result = res
        self.result_t = 0.0
        self.audio.play("catch")
        self.add_xp(xp)
        if not f["junk"] and not zone_before and self.mastery_luck(f["zone"]):
            self.toast("%s journal complete! +25%% luck there." % ZONES[f["zone"]]["name"], GOLD)

    # ------------------------------------------------------------------ interaction
    def find_interact(self):
        p = self.player
        dx, dy = DIR_VEC[p.dir]
        fx, fy = p.x + dx * 9, p.y - 4 + dy * 9
        best, bd = None, 20 ** 2
        cands = [n for n in self.world.npcs] + [q for q in self.world.props if q.interact]
        for o in cands:
            ox, oy = o.ipos
            d = (ox - fx) ** 2 + (oy - fy) ** 2
            if d < bd:
                best, bd = o, d
        return best

    def interact(self, o):
        self.audio.play("open")
        if o.kind == "npc":
            frames = o.frames
            lines = list(o.lines)
            if o.key in self.talked and o.action:
                lines = [lines[0]]
            elif o.key in self.talked:
                o.talk_index = (o.talk_index + 1) % len(lines)
                lines = [lines[o.talk_index]]
            self.talked.add(o.key)
            then = None
            if o.action == "shop":
                then = lambda: self.open_menu(menus.Shop(self))
            elif o.action == "market":
                then = lambda: self.open_menu(menus.FishList(self, True))
            elif o.action == "bounty":
                ready = sum(1 for b in self.bounties if b["have"] >= b["need"])
                if ready:
                    lines = ["Well done! You've got %d request%s ready." % (ready, "s" if ready > 1 else "")]
                then = lambda: self.open_menu(menus.Bounties(self))
            self.menu = menus.Dialogue(self, o.name, lines, then, frames)
        elif o.kind == "sign":
            t = SIGN_TEXT[o.data["key"]]
            self.menu = menus.Dialogue(self, t[0], [" ".join(t[1:])])
        elif o.kind == "cat":
            self.audio.play("meow")
            self.stats["pets"] = self.stats.get("pets", 0) + 1
            for i in range(3):
                self.hearts.append([o.x + 8 + random.uniform(-6, 6), o.y + 2, 1.2 + i * 0.25])
            if self.stats["pets"] == 1:
                self.toast("Biscuit the cat purrs happily.")
        elif o.kind == "campfire":
            self.menu = menus.Choice(self, "Rest by the warm fire?", [
                ("Rest until morning", lambda: self.rest_until(7.0)),
                ("Rest until evening", lambda: self.rest_until(19.5)),
                ("Rest until midnight", lambda: self.rest_until(0.0)),
                ("Not now", None)])
        elif o.kind == "gate":
            self.menu = menus.Dialogue(self, "Bridge Gate", [
                "A sturdy wooden gate. A note says: 'Open to anglers of level %d and up.'" % o.level,
                "You are level %d. Catch more fish to level up!" % self.level])

    def rest_until(self, hour):
        if hour <= self.clock:
            self.day += 1
        self.clock = hour
        self.fade = 1.0
        self.audio.play("levelup")
        self.hotspots = []

    def open_menu(self, m):
        self.menu = m
        self.audio.play("open")

    # ------------------------------------------------------------------ events
    def handle_event(self, e):
        if e.type == pygame.QUIT:
            self.quit()
            return
        if e.type == pygame.KEYDOWN and e.key == pygame.K_F11:
            pygame.display.toggle_fullscreen()
            return
        if self.state == "title":
            self.title_event(e)
            return
        if self.result is not None:
            if (e.type == pygame.KEYDOWN and e.key in (pygame.K_SPACE, pygame.K_e, pygame.K_RETURN,
                                                         pygame.K_ESCAPE)) or \
                    (e.type == pygame.MOUSEBUTTONDOWN and e.button == 1):
                if self.result_t > 0.35:
                    self.result = None
                    self.audio.play("ui")
            return
        if self.menu is not None:
            self.menu.event(e)
            return
        fs = self.fishing
        if e.type == pygame.KEYDOWN:
            k = e.key
            if k == pygame.K_ESCAPE:
                if fs.busy and fs.state != "reel":
                    fs.cancel()
                else:
                    self.open_menu(menus.Pause(self))
            elif k == pygame.K_SPACE:
                fs.press()
            elif k == pygame.K_e and not fs.busy:
                if self.interact_target is not None:
                    self.interact(self.interact_target)
            elif fs.busy:
                return
            elif k == pygame.K_TAB:
                self.open_menu(menus.Journal(self))
            elif k == pygame.K_i:
                self.open_menu(menus.FishList(self, False))
            elif k == pygame.K_m:
                self.open_menu(menus.MapView(self))
            elif k == pygame.K_q:
                opts = [None] + [b["id"] for b in BAITS if self.baits.get(b["id"], 0) > 0]
                i = opts.index(self.bait_sel) if self.bait_sel in opts else 0
                self.bait_sel = opts[(i + 1) % len(opts)]
                self.audio.play("ui")
                b = self.current_bait()
                self.toast("Bait: " + (b["name"] if b else "none"))
        elif e.type == pygame.KEYUP and e.key == pygame.K_SPACE:
            fs.release()
        elif e.type == pygame.MOUSEBUTTONDOWN and e.button == 1:
            if fs.state == "idle":
                fs.press(aim_world=(e.pos[0] + int(self.cam_x), e.pos[1] + int(self.cam_y)))
            else:
                fs.press()
        elif e.type == pygame.MOUSEBUTTONUP and e.button == 1:
            fs.release()

    def title_event(self, e):
        opts = self.title_options()
        if e.type == pygame.KEYDOWN:
            if e.key in menus.UP:
                self.title_sel = (self.title_sel - 1) % len(opts)
                self.audio.play("ui")
            elif e.key in menus.DOWN:
                self.title_sel = (self.title_sel + 1) % len(opts)
                self.audio.play("ui")
            elif e.key in menus.OK:
                self.title_pick(opts[self.title_sel])
        elif e.type == pygame.MOUSEMOTION:
            for i, r in enumerate(self.title_rects):
                if r.collidepoint(e.pos):
                    self.title_sel = i
        elif e.type == pygame.MOUSEBUTTONDOWN and e.button == 1:
            for i, r in enumerate(self.title_rects):
                if r.collidepoint(e.pos):
                    self.title_pick(opts[i])

    def title_options(self):
        if self.has_save:
            return ["Continue", "New Game", "Quit"]
        return ["Start Fishing", "Quit"]

    def title_pick(self, opt):
        self.audio.play("open")
        if opt == "Continue":
            if not self.load():
                self.new_game_state()
            self.start_play()
        elif opt in ("New Game", "Start Fishing"):
            if opt == "New Game" and not getattr(self, "confirm_new", False):
                self.confirm_new = True
                self.toast("This erases your save! Pick New Game again to confirm.", RED)
                return
            self.new_game_state()
            self.start_play()
            self.menu = menus.Dialogue(self, "Welcome!", [
                "Welcome to Driftwood Isles! Your little cottage is right here in Willowmere.",
                "Walk to the water and hold SPACE (or the mouse) to charge a cast. Release to throw!",
                "When you see '!', press SPACE to hook. Then hold to keep the bar on the fish.",
                "Sell fish to Marla, buy gear from Pip, and check Old Tobias's requests on the dock.",
                "Rarer fish bite at night, in the rain, in deep water... Fill your journal. Have fun!"])
        elif opt == "Quit":
            self.running = False

    def start_play(self):
        self.state = "play"
        self.last_region = None
        self.cam_x = self.player.x - VW / 2
        self.cam_y = self.player.y - VH / 2
        self.save()

    # ------------------------------------------------------------------ update
    def update(self, dt):
        self.time += dt
        if self.state == "title":
            self.cam_x = 34 * TILE - VW / 2 + math.sin(self.time * 0.05) * 160
            self.cam_y = 38 * TILE - VH / 2 + math.sin(self.time * 0.037) * 90
            self.update_ambient(dt)
            for t in self.toasts:
                t[2] -= dt
            self.toasts = [t for t in self.toasts if t[2] > 0]
            return
        keys = pygame.key.get_pressed()
        mouse = pygame.mouse.get_pressed()
        # time & weather
        self.clock += dt * 24.0 / DAY_LENGTH
        if self.clock >= 24:
            self.clock -= 24
            self.day += 1
        self.weather_left -= dt * 24.0 / DAY_LENGTH
        if self.weather_left <= 0:
            old = self.weather
            self.set_weather(random.choices(list(WEATHER_WEIGHTS), list(WEATHER_WEIGHTS.values()))[0])
            if self.weather != old:
                self.toast({"clear": "The sky clears up.", "cloudy": "Clouds roll in.",
                            "rain": "It's starting to rain. Fish are biting!",
                            "fog": "A thick fog rolls over the sea..."}[self.weather])
        self.fade = max(0.0, self.fade - dt * 0.8)
        # player
        move = (0, 0)
        if self.menu is None and self.result is None:
            mx = (keys[pygame.K_d] or keys[pygame.K_RIGHT]) - (keys[pygame.K_a] or keys[pygame.K_LEFT])
            my = (keys[pygame.K_s] or keys[pygame.K_DOWN]) - (keys[pygame.K_w] or keys[pygame.K_UP])
            if (mx or my) and self.fishing.state in ("wait", "bite"):
                self.fishing.cancel("Reeled in.")
            if not self.fishing.busy:
                move = (mx, my)
        self.player.update(dt, move, self.world, self.level)
        for n in self.world.npcs:
            n.update(self.player)
        holding = keys[pygame.K_SPACE] or mouse[0]
        self.fishing.update(dt, holding and self.menu is None)
        self.interact_target = self.find_interact() if not self.fishing.busy else None
        if self.menu:
            self.menu.update(dt)
        if self.result is not None:
            self.result_t += dt
        # camera
        tx = clamp(self.player.x - VW / 2, 0, self.world.w * TILE - VW)
        ty = clamp(self.player.y - 8 - VH / 2, 0, self.world.h * TILE - VH)
        k = min(1.0, dt * 7)
        self.cam_x += (tx - self.cam_x) * k
        self.cam_y += (ty - self.cam_y) * k
        # region banner
        reg = self.world.region_at_px(self.player.x, self.player.y)
        if reg and reg != self.last_region:
            if self.last_region is not None or reg:
                self.banner = REGION_NAMES.get(reg)
                self.banner_t = 3.0
            self.last_region = reg
        self.banner_t = max(0.0, self.banner_t - dt)
        # hotspots
        self.hotspot_timer -= dt
        if self.hotspot_timer <= 0:
            self.hotspot_timer = random.uniform(12, 25)
            if len(self.hotspots) < 6:
                tx_, ty_ = random.choice(self.world.hotspot_spots)
                x, y = tx_ * TILE + 8, ty_ * TILE + 8
                self.hotspots.append(dict(x=x, y=y, ttl=random.uniform(70, 130), zone=self.world.zone_at_px(x, y)))
        for h in self.hotspots:
            h["ttl"] -= dt
        self.hotspots = [h for h in self.hotspots if h["ttl"] > 0 or
                         (self.fishing.busy and self.fishing.hotspot is h)]
        # messages
        for t in self.toasts:
            t[2] -= dt
        self.toasts = [t for t in self.toasts if t[2] > 0]
        for f in self.float_texts:
            f[2] -= dt * 14
            f[4] -= dt
        self.float_texts = [f for f in self.float_texts if f[4] > 0]
        for h in self.hearts:
            h[1] -= dt * 12
            h[2] -= dt
        self.hearts = [h for h in self.hearts if h[2] > 0]
        self.update_ambient(dt)
        self.update_gates(announce=False)
        # autosave
        self.autosave_t -= dt
        if self.autosave_t <= 0:
            self.autosave_t = 60.0
            try:
                self.save()
            except Exception:
                pass

    def update_ambient(self, dt):
        cx, cy = self.cam_x, self.cam_y
        if self.weather == "rain":
            for d in self.rain:
                d[0] -= 70 * dt
                d[1] += 260 * dt
                if d[1] > VH:
                    d[1] -= VH + 10
                    d[0] = random.uniform(0, VW + 60)
                    if random.random() < 0.5:
                        sx, sy = random.uniform(0, VW), random.uniform(0, VH)
                        tile = self.world.zone_at_px(sx + cx, sy + cy)
                        if tile and tile != "lava":
                            self.splashes.append([sx + cx, sy + cy, 0.0])
                if d[0] < -10:
                    d[0] += VW + 20
        for s in self.splashes:
            s[2] += dt
        self.splashes = [s for s in self.splashes if s[2] < 0.5]
        for f in self.flakes:
            f[1] += 18 * dt
            f[0] += math.sin(self.time + f[2]) * 8 * dt
            if f[1] > VH:
                f[1] = -2
                f[0] = random.uniform(0, VW)
        for e in self.embers:
            e[1] -= 22 * dt
            e[0] += math.sin(self.time * 2 + e[2]) * 10 * dt
            if e[1] < 0:
                e[1] = VH + 2
                e[0] = random.uniform(0, VW)
        # fireflies (night) and butterflies (day) live near the camera
        night = self.is_night()
        target_flies = 18 if night else 0
        while len(self.flies) < target_flies:
            self.flies.append([cx + random.uniform(0, VW), cy + random.uniform(0, VH), random.uniform(0, 6)])
        if len(self.flies) > target_flies:
            self.flies = self.flies[:target_flies]
        for f in self.flies:
            f[0] += math.sin(self.time * 0.7 + f[2] * 3) * 12 * dt
            f[1] += math.cos(self.time * 0.5 + f[2] * 2) * 10 * dt
            if not (cx - 40 < f[0] < cx + VW + 40 and cy - 40 < f[1] < cy + VH + 40):
                f[0], f[1] = cx + random.uniform(0, VW), cy + random.uniform(0, VH)
        target_b = 5 if (not night and self.weather in ("clear", "cloudy")) else 0
        while len(self.butterflies) < target_b:
            self.butterflies.append([cx + random.uniform(0, VW), cy + random.uniform(0, VH), random.uniform(0, 6),
                                     random.choice([(255, 240, 120), (255, 170, 200), (200, 220, 255),
                                                    (255, 255, 255)])])
        if len(self.butterflies) > target_b:
            self.butterflies = self.butterflies[:target_b]
        for b in self.butterflies:
            b[0] += math.sin(self.time * 0.9 + b[2]) * 22 * dt
            b[1] += math.cos(self.time * 0.6 + b[2] * 1.7) * 14 * dt
            if not (cx - 40 < b[0] < cx + VW + 40 and cy - 40 < b[1] < cy + VH + 40):
                b[0], b[1] = cx + random.uniform(0, VW), cy + random.uniform(0, VH)

    # ------------------------------------------------------------------ drawing
    def ambient(self):
        a = ambient_at(self.clock)
        if self.weather == "rain":
            a = (a[0] * 0.78, a[1] * 0.8, a[2] * 0.9)
        elif self.weather == "cloudy":
            a = (a[0] * 0.92, a[1] * 0.92, a[2] * 0.95)
        elif self.weather == "fog":
            a = (a[0] * 0.9, a[1] * 0.9, a[2] * 0.93)
        return tuple(int(v) for v in a)

    def draw_world(self, surf):
        cx, cy = int(self.cam_x), int(self.cam_y)
        t = self.time
        surf.blit(self.world.ground, (0, 0), (cx, cy, VW, VH))
        self.world.draw_water_fx(surf, cx, cy, t)
        for s in self.splashes:
            rad = int(1 + s[2] * 8)
            pygame.draw.ellipse(surf, (200, 225, 240), (s[0] - cx - rad, s[1] - cy - rad // 2, rad * 2, rad), 1)
        # hotspots
        for h in self.hotspots:
            hx, hy = h["x"] - cx, h["y"] - cy
            if -20 < hx < VW + 20 and -20 < hy < VH + 20:
                ph = (t * 0.8) % 1.0
                rad = int(4 + ph * 10)
                pygame.draw.ellipse(surf, (255, 250, 220), (hx - rad, hy - rad // 2, rad * 2, rad), 1)
                for i in range(4):
                    a = t * 1.5 + i * 1.57
                    bx = hx + math.cos(a) * 6
                    by = hy - ((t * 12 + i * 5) % 12)
                    surf.fill((240, 250, 255), (int(bx), int(by), 2, 2))
                if int(t * 4 + h["x"]) % 3 == 0:
                    surf.fill(GOLD, (int(hx + math.sin(t * 3) * 8), int(hy - 3), 1, 1))
        # y-sorted objects
        objs = self.world.visible_props(cx, cy)
        objs.append(self.player)
        objs.sort(key=lambda o: o.sort_y)
        for o in objs:
            o.draw(surf, cx, cy, t)
        self.fishing.draw_world(surf, cx, cy, t)
        for b in self.butterflies:
            flap = int(t * 10 + b[2] * 5) % 2
            x, y = int(b[0] - cx), int(b[1] - cy)
            surf.fill(b[3], (x - 2, y - flap, 2, 2))
            surf.fill(b[3], (x + 1, y - flap, 2, 2))
            surf.fill(OUTLINE, (x, y, 1, 2))
        # weather
        if self.weather in ("cloudy", "rain"):
            ox = int(-cx * 1.0 + t * 8) % 640
            oy = int(-cy * 1.0 + t * 3) % 480
            for ix in (-640, 0, 640):
                for iy in (-480, 0, 480):
                    if -640 < ox + ix < VW and -480 < oy + iy < VH:
                        surf.blit(self.cloud_img, (ox + ix, oy + iy))
        reg_here = self.world.region_at_px(cx + VW / 2, cy + VH / 2)
        near_frost = reg_here == "frost" or (cx + VW / 2 > 55 * TILE and cy + VH / 2 < 25 * TILE)
        near_ember = reg_here == "ember" or (cx + VW / 2 > 64 * TILE and cy + VH / 2 > 44 * TILE)
        if near_frost:
            for f in self.flakes:
                surf.fill((250, 252, 255), (int(f[0]), int(f[1]), 1 + (int(f[2]) % 2), 1 + (int(f[2]) % 2)))
        if near_ember:
            for e in self.embers:
                c = (255, 170, 60) if int(e[2] * 10) % 2 else (255, 110, 40)
                surf.fill(c, (int(e[0]), int(e[1]), 1, 1))
        if self.weather == "rain":
            for d in self.rain:
                pygame.draw.line(surf, (170, 200, 235), (d[0], d[1]), (d[0] - 2, d[1] + 6))
        # lighting
        amb = self.ambient()
        dark_amount = clamp((765 - sum(amb)) / 420.0, 0.0, 1.0)
        if dark_amount > 0.02:
            self.dark.fill(amb)
            lv = round(dark_amount * 6) / 6.0
            for o in objs:
                for (lx, ly, r, col, _) in getattr(o, "lights", []):
                    flick = 1 if o.kind != "campfire" else (2 if int(t * 7) % 2 else 0)
                    self.blit_light(o.x + lx - cx, o.y + ly - cy, r + flick, col, lv)
            self.blit_light(self.player.x - cx, self.player.y - 8 - cy, 34, (150, 150, 170), lv)
            self.lava_lights(cx, cy, lv)
            for f in self.flies:
                self.blit_light(f[0] - cx, f[1] - cy, 5, (110, 150, 70), lv)
            surf.blit(self.dark, (0, 0), special_flags=pygame.BLEND_MULT)
        for f in self.flies:
            if math.sin(t * 2 + f[2] * 5) > -0.3:
                surf.fill((230, 255, 160), (int(f[0] - cx), int(f[1] - cy), 1, 1))
        if self.weather == "fog":
            ox = int(-cx * 0.5 - t * 6) % VW
            surf.blit(self.fog_img, (ox - VW, 0))
            surf.blit(self.fog_img, (ox, 0), (0, 0, VW, VH))
        # floating things
        for h in self.hearts:
            surf.blit(self.art.icons["heart"], (int(h[0] - cx) - 6, int(h[1] - cy) - 6))
        for f in self.float_texts:
            ui.text(surf, f[0], (int(f[1] - cx), int(f[2] - cy)), f[3], align="center", shadow=OUTLINE,
                    alpha=int(255 * min(1.0, f[4] * 2)))
        self.fishing.draw_overlay(surf, cx, cy, t)
        tgt = self.interact_target
        if tgt is not None and self.menu is None and self.state == "play":
            ix, iy = tgt.ipos
            top = (tgt.y - 22) if tgt.kind == "npc" else (tgt.y - 6 if tgt.kind != "gate" else tgt.y - 4)
            bob = int(math.sin(t * 5) * 1.5)
            ui.bubble(surf, int(ix - cx), int(top - cy) + bob, "E")
        if self.state == "play":
            for n in self.world.npcs:
                if (n.x - self.player.x) ** 2 + (n.y - self.player.y) ** 2 < 50 ** 2:
                    ui.text(surf, n.name, (int(n.x - cx), int(n.y - cy) - (26 if tgt is not n else 42)),
                            WHITE, align="center", shadow=OUTLINE)

    def blit_light(self, x, y, r, col, lv):
        c = tuple(int(v * lv) for v in col)
        img = artmod.light(int(r), c)
        if -r < x < VW + r and -r < y < VH + r:
            self.dark.blit(img, (int(x - r), int(y - r)), special_flags=pygame.BLEND_ADD)

    def lava_lights(self, cx, cy, lv):
        for (lx, ly, r) in ((81 * TILE, 55 * TILE, 110), (76 * TILE, 60 * TILE, 60)):
            self.blit_light(lx - cx, ly - cy, r, (255, 120, 50), lv)

    def draw(self):
        s = self.screen
        self.draw_world(s)
        if self.state == "title":
            self.draw_title(s)
            ui.draw_toasts(s, self)
            return
        ui.draw_hud(s, self)
        ui.draw_prompt(s, self)
        ui.draw_region_banner(s, self)
        self.fishing.draw_ui(s, self.time)
        ui.draw_toasts(s, self)
        if self.result is not None:
            ui.draw_result(s, self)
        if self.menu is not None:
            if not isinstance(self.menu, (menus.Dialogue,)):
                s.fill((150, 140, 165), special_flags=pygame.BLEND_MULT)
            self.menu.draw(s)
        if self.fade > 0:
            f = pygame.Surface((VW, VH))
            f.fill((20, 16, 30))
            f.set_alpha(int(255 * min(1.0, self.fade * 1.4)))
            s.blit(f, (0, 0))

    def draw_title(self, s):
        s.fill((170, 165, 195), special_flags=pygame.BLEND_MULT)
        bob = int(math.sin(self.time * 1.5) * 2)
        ui.text(s, TITLE, (VW // 2 + 2, 34 + bob + 2), OUTLINE, font="t", align="center")
        ui.text(s, TITLE, (VW // 2, 34 + bob), (255, 236, 180), font="t", align="center")
        ui.text(s, "a cozy little fishing game", (VW // 2, 72 + bob), WHITE, align="center", shadow=OUTLINE)
        for i, fid in enumerate(("lily_perch", "moonlit_koi", "glass_jelly", "aurora_salmon", "phoenix_koi")):
            x = VW // 2 - 110 + i * 50
            y = 94 + int(math.sin(self.time * 2 + i) * 3)
            s.blit(pygame.transform.scale(self.art.fish[fid], (36, 24)), (x - 6, y))
        opts = self.title_options()
        self.title_rects = []
        for i, o in enumerate(opts):
            y = 132 + i * 18
            r = pygame.Rect(VW // 2 - 60, y, 120, 15)
            self.title_rects.append(r)
            if i == self.title_sel:
                ui.panel(s, r, shadow=False)
                ui.text(s, o, (VW // 2, y + 3), INK, align="center")
            else:
                ui.text(s, o, (VW // 2, y + 3), WHITE, align="center", shadow=OUTLINE)
        ui.text(s, "WASD move  -  SPACE fish  -  E talk  -  F11 fullscreen", (VW // 2, VH - 14), (220, 220, 235),
                align="center", shadow=OUTLINE)

    # ------------------------------------------------------------------ loop
    def run(self):
        while self.running:
            dt = min(0.05, self.clock_obj.tick(FPS) / 1000.0)
            for e in pygame.event.get():
                self.handle_event(e)
            self.update(dt)
            self.draw()
            pygame.display.flip()
        pygame.quit()


if __name__ == "__main__":
    Game().run()

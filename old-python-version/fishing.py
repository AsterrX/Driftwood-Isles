"""Casting, waiting for a bite and the reel minigame."""
import math
import random

import pygame

from settings import TILE, VW, VH, OUTLINE, WHITE, GOLD, PAPER, INK, RARITY_COLOR, clamp, mix
from data import (FISH, FISH_BY_ZONE, JUNK_IDS, RARITY_WEIGHT, RARITY_LUCK, MUTATIONS, ZONES)
from entities import DIR_VEC
from world import WATERS, PLANKS, T_LAVA
import ui


def roll_catch(game, zone, luck):
    rng = random
    night = game.is_night()
    if zone != "lava" and rng.random() < 0.09 / (1 + luck):
        weights = {"old_boot": 30, "tin_can": 30, "seaweed_clump": 30, "message_bottle": 8,
                   "treasure_chest": 2 * (1 + luck)}
        fid = rng.choices(list(weights), list(weights.values()))[0]
    else:
        pool = []
        for fid in FISH_BY_ZONE[zone]:
            f = FISH[fid]
            if f["time"] == "day" and night:
                continue
            if f["time"] == "night" and not night:
                continue
            if f["weather"] and f["weather"] != game.weather:
                continue
            pool.append(fid)
        w = [RARITY_WEIGHT[FISH[f]["rarity"]] * max(0.15, 1 + luck * RARITY_LUCK[FISH[f]["rarity"]]) for f in pool]
        fid = rng.choices(pool, w)[0]
    f = FISH[fid]
    wn = rng.random() ** 2.2
    weight = f["wmin"] + (f["wmax"] - f["wmin"]) * wn
    mut = None
    if not f["junk"] and rng.random() < 0.05 * (1 + luck * 0.6):
        table = {k: v["weight"] for k, v in MUTATIONS.items()}
        if zone == "frost":
            table["Frosty"] = 35
        if zone == "lava":
            table["Scorched"] = 35
        mut = rng.choices(list(table), list(table.values()))[0]
        if mut == "Giant":
            weight *= 2.5
            wn = 1.5
    mult = MUTATIONS[mut]["mult"] if mut else 1.0
    value = max(1, int(round(f["value"] * (0.75 + 0.6 * wn) * mult)))
    return dict(fid=fid, w=round(weight, 2), mut=mut, value=value, locked=False)


class Fishing:
    def __init__(self, game):
        self.g = game
        self.state = "idle"
        self.t = 0.0
        self.power = 0.0
        self.bob = None              # bobber world position
        self.zone = None
        self.catch = None
        self.nibble = 0.0
        self.ripples = []
        self.splashes = []
        self.zone_label = 0.0
        self.aim = (0, 1)
        self.perfect = False
        self.hotspot = None

    # ------------------------------------------------------------------ helpers
    @property
    def busy(self):
        return self.state != "idle"

    def rod(self):
        return self.g.rod()

    def tip(self):
        p = self.g.player
        hx, hy = p.hand_pos()
        dx, dy = self.aim
        return hx + dx * 9, hy - 9 + dy * 4

    def cancel(self, msg=None):
        if msg:
            self.g.toast(msg)
        self.state = "idle"
        self.bob = None

    # ------------------------------------------------------------------ input
    def press(self, aim_world=None):
        """Main action button pressed."""
        s = self.state
        if s == "idle":
            p = self.g.player
            if aim_world:
                dx, dy = aim_world[0] - p.x, aim_world[1] - (p.y - 6)
                l = math.hypot(dx, dy) or 1
                self.aim = (dx / l, dy / l)
                p.face_towards(*aim_world)
            else:
                self.aim = DIR_VEC[p.dir]
            self.state = "charge"
            self.t = 0.0
            self.power = 0.0
        elif s == "wait":
            self.cancel()
            self.g.audio.play("ui")
        elif s == "bite":
            self.start_reel()

    def release(self):
        if self.state == "charge":
            self.cast()

    # ------------------------------------------------------------------ states
    def cast(self):
        p = self.g.player
        self.perfect = self.power > 0.92
        dist = 18 + self.power * 74
        sx, sy = self.tip()
        tx = clamp(p.x + self.aim[0] * dist, 4, self.g.world.w * TILE - 4)
        ty = clamp(p.y - 4 + self.aim[1] * dist, 4, self.g.world.h * TILE - 4)
        self.cast_from = (sx, sy)
        self.cast_to = (tx, ty)
        self.state = "cast"
        self.t = 0.0
        self.g.audio.play("cast")
        if self.perfect:
            self.g.float_text("Perfect!", p.x, p.y - 26, GOLD)

    def land(self):
        w = self.g.world
        x, y = self.cast_to
        tx, ty = int(x // TILE), int(y // TILE)
        tile = w.tiles[ty][tx]
        self.bob = [x, y]
        if tile not in WATERS:
            self.g.audio.play("thud")
            self.cancel("Missed the water!")
            return
        if tile == T_LAVA and not self.rod()["lava"]:
            self.g.audio.play("escape")
            self.splash(x, y, (255, 140, 60))
            self.cancel("Your line burned up! You need a heat-proof rod.")
            return
        self.zone = w.zone_at_px(x, y)
        self.hotspot = self.g.hotspot_at(x, y)
        self.g.audio.play("splash")
        self.splash(x, y, (255, 160, 80) if tile == T_LAVA else (235, 250, 255))
        self.state = "wait"
        self.new_wait()
        self.zone_label = 2.2

    def lure_mult(self):
        g = self.g
        m = self.rod()["lure"]
        b = g.current_bait()
        if b:
            m *= b["lure"]
        if g.weather == "rain":
            m *= 1.3
        if self.hotspot:
            m *= 1.6
        if self.perfect:
            m *= 1.15
        return m

    def luck(self):
        g = self.g
        l = self.rod()["luck"]
        b = g.current_bait()
        if b:
            l += b["luck"]
        if self.hotspot:
            l += 0.5
        if self.perfect:
            l += 0.15
        l += g.mastery_luck(self.zone)
        return l

    def new_wait(self):
        self.t = random.uniform(3.5, 9.5) / self.lure_mult()
        self.nibble_t = random.uniform(0.6, 1.6)
        self.nibble = 0.0

    def start_reel(self):
        self.state = "reel"
        self.g.audio.play("ui")
        f = FISH[self.catch["fid"]]
        rod = self.rod()
        sp = f["speed"]
        rare_pen = {"Legendary": 0.03, "Mythic": 0.05}.get(f["rarity"], 0.0)
        self.bar_w = clamp(rod["control"] - rare_pen, 0.12, 0.6)
        self.bar_x = 0.5 - self.bar_w / 2
        self.bar_v = 0.0
        self.fish_x = random.uniform(0.3, 0.7)
        self.fish_target = self.fish_x
        self.fish_speed = 0.18 + sp * 0.075
        self.fish_retarget = 0.0
        self.progress = 0.3
        self.tick_t = 0.0
        wn = 0.0
        if f["wmax"] > f["wmin"]:
            wn = clamp((self.catch["w"] - f["wmin"]) / (f["wmax"] - f["wmin"]), 0, 1.5)
        self.gain = 0.30 * (1.12 - 0.22 * wn)
        self.loss = 0.20 * (1 - rod["resil"]) * (1 + sp * 0.05)
        self.shake = 0.0

    def splash(self, x, y, col):
        for _ in range(10):
            a = random.uniform(math.pi, math.pi * 2)
            s = random.uniform(20, 55)
            self.splashes.append([x, y, math.cos(a) * s, math.sin(a) * s, 0.5, col])
        self.ripples.append([x, y, 0.0])

    def update(self, dt, holding):
        g = self.g
        self.zone_label = max(0.0, self.zone_label - dt)
        for s in self.splashes:
            s[0] += s[2] * dt
            s[1] += s[3] * dt
            s[3] += 140 * dt
            s[4] -= dt
        self.splashes = [s for s in self.splashes if s[4] > 0]
        for r in self.ripples:
            r[2] += dt
        self.ripples = [r for r in self.ripples if r[2] < 1.2]

        if self.state == "charge":
            self.t += dt
            ph = (self.t * 1.1) % 2.0
            self.power = ph if ph <= 1 else 2 - ph
        elif self.state == "cast":
            self.t += dt
            if self.t >= 0.45:
                self.land()
        elif self.state == "wait":
            self.t -= dt
            self.nibble = max(0.0, self.nibble - dt)
            self.nibble_t -= dt
            if self.nibble_t <= 0 and self.t > 0.8:
                self.nibble_t = random.uniform(0.8, 2.2)
                if random.random() < 0.55:
                    self.nibble = 0.18
                    g.audio.play("nibble")
                    self.ripples.append([self.bob[0], self.bob[1], 0.3])
            if self.bob and random.random() < dt * 0.8:
                self.ripples.append([self.bob[0], self.bob[1], 0.0])
            if self.t <= 0:
                self.catch = roll_catch(g, self.zone, self.luck())
                self.state = "bite"
                self.t = 1.15
                g.audio.play("bite")
                self.splash(self.bob[0], self.bob[1], (235, 250, 255))
        elif self.state == "bite":
            self.t -= dt
            if self.t <= 0:
                g.audio.play("escape")
                g.toast("Too slow... it got away!")
                self.state = "wait"
                self.new_wait()
        elif self.state == "reel":
            self.update_reel(dt, holding)

    def update_reel(self, dt, holding):
        acc = 2.6
        self.bar_v += (acc if holding else -acc) * dt
        self.bar_v = clamp(self.bar_v, -1.3, 1.3)
        self.bar_x += self.bar_v * dt
        if self.bar_x < 0:
            self.bar_x = 0
            self.bar_v = -self.bar_v * 0.25 if self.bar_v < 0 else self.bar_v
        if self.bar_x > 1 - self.bar_w:
            self.bar_x = 1 - self.bar_w
            self.bar_v = -self.bar_v * 0.25 if self.bar_v > 0 else self.bar_v
        f = FISH[self.catch["fid"]]
        sp = f["speed"]
        self.fish_retarget -= dt
        if self.fish_retarget <= 0:
            jump = 0.15 + sp * 0.06
            self.fish_target = clamp(self.fish_x + random.uniform(-jump, jump) * 2, 0.03, 0.97)
            self.fish_retarget = random.uniform(0.35, 1.5) * (1.3 - sp * 0.07)
        d = self.fish_target - self.fish_x
        step = self.fish_speed * dt * (1.6 if abs(d) > 0.3 else 1.0)
        self.fish_x += clamp(d, -step, step) + math.sin(self.g.time * (3 + sp)) * 0.0015 * sp
        self.fish_x = clamp(self.fish_x, 0.02, 0.98)
        inside = self.bar_x <= self.fish_x <= self.bar_x + self.bar_w
        if inside:
            self.progress += self.gain * dt
            self.tick_t -= dt
            if self.tick_t <= 0:
                self.tick_t = 0.13
                self.g.audio.play("tick")
            self.shake = max(0.0, self.shake - dt * 3)
        else:
            self.progress -= self.loss * dt
            self.shake = 1.0
        if self.progress >= 1:
            self.state = "idle"
            self.bob = None
            self.g.on_catch(self.catch)
        elif self.progress <= 0:
            self.g.audio.play("escape")
            self.cancel("The fish got away!")

    # ------------------------------------------------------------------ drawing
    def draw_world(self, surf, cx, cy, t):
        p = self.g.player
        for r in self.ripples:
            rad = int(2 + r[2] * 9)
            col = mix((255, 255, 255), (120, 180, 210), r[2] / 1.2)
            pygame.draw.ellipse(surf, col, (r[0] - cx - rad, r[1] - cy - rad // 2, rad * 2, rad), 1)
        for s in self.splashes:
            surf.fill(s[5], (int(s[0] - cx), int(s[1] - cy), 1, 1))
        if self.state == "idle":
            return
        # rod
        hx, hy = p.hand_pos()
        tx, ty = self.tip()
        bend = 0
        if self.state == "reel":
            bend = 3 + int(2 * math.sin(t * 20))
        elif self.state == "charge":
            back = self.power * 5
            tx -= self.aim[0] * back
            ty -= 4 + back
        col = pygame.Color(self.rod()["color"])
        pygame.draw.line(surf, OUTLINE, (hx - cx, hy - cy + 1), (tx - cx, ty - cy + bend + 1), 2)
        pygame.draw.line(surf, col, (hx - cx, hy - cy), (tx - cx, ty - cy + bend), 1)
        # line + bobber
        if self.state == "cast":
            u = min(1.0, self.t / 0.45)
            sx, sy = self.cast_from
            ex, ey = self.cast_to
            bx = sx + (ex - sx) * u
            by = sy + (ey - sy) * u - math.sin(u * math.pi) * 26
            self._line(surf, (tx - cx, ty - cy), (bx - cx, by - cy), 0)
            surf.blit(self.g.art.bobber, (int(bx - cx) - 3, int(by - cy) - 3))
        elif self.bob:
            bx, by = self.bob
            dip = 0
            if self.state == "wait":
                dip = 1 if math.sin(t * 3) > 0 else 0
                if self.nibble > 0:
                    dip = 2
            elif self.state == "bite":
                dip = 3
            elif self.state == "reel":
                bx += math.sin(t * 13) * 2
                dip = 2
            sag = 6 if self.state == "wait" else 1
            self._line(surf, (tx - cx, ty - cy + bend), (bx - cx, by - cy), sag)
            img = self.g.art.bobber
            if dip >= 3:
                surf.blit(img, (int(bx - cx) - 3, int(by - cy) - 1), (0, 0, 6, 3))
            else:
                surf.blit(img, (int(bx - cx) - 3, int(by - cy) - 3 + dip))

    def _line(self, surf, a, b, sag):
        pts = []
        for i in range(9):
            u = i / 8
            x = a[0] + (b[0] - a[0]) * u
            y = a[1] + (b[1] - a[1]) * u + math.sin(u * math.pi) * sag
            pts.append((x, y))
        pygame.draw.lines(surf, (236, 236, 226), False, pts, 1)

    def draw_overlay(self, surf, cx, cy, t):
        """Things drawn on top of the lighting (bubbles, bars)."""
        p = self.g.player
        px, py = int(p.x - cx), int(p.y - cy)
        if self.state == "charge":
            w = 26
            x, y = px - w // 2, py - 30
            pygame.draw.rect(surf, OUTLINE, (x - 1, y - 1, w + 2, 6))
            pygame.draw.rect(surf, (60, 50, 70), (x, y, w, 4))
            col = GOLD if self.power > 0.92 else mix((120, 200, 110), (240, 200, 80), self.power)
            pygame.draw.rect(surf, col, (x, y, int(w * self.power), 4))
            surf.fill(WHITE, (x + int(w * 0.92), y, 1, 4))
        elif self.state == "bite":
            bounce = int(abs(math.sin(t * 14)) * 3)
            ui.bubble(surf, px, py - 24 - bounce, "!", (230, 70, 60))
        if self.zone_label > 0 and self.bob and self.zone:
            a = min(1.0, self.zone_label)
            name = ZONES[self.zone]["name"]
            if self.hotspot:
                name += "  * hotspot! *"
            ui.text(surf, name, (int(self.bob[0] - cx), int(self.bob[1] - cy) - 16), WHITE,
                    align="center", shadow=OUTLINE, alpha=int(255 * a))

    def draw_ui(self, surf, t):
        if self.state != "reel":
            return
        W = 210
        x0 = (VW - W) // 2
        y0 = VH - 52
        sx = int(math.sin(t * 50) * self.shake * 1.5)
        ui.panel(surf, pygame.Rect(x0 - 8 + sx, y0 - 14, W + 16, 46))
        ui.text(surf, "HOLD SPACE / CLICK TO REEL", (VW // 2 + sx, y0 - 10), INK, align="center")
        track = pygame.Rect(x0 + sx, y0, W, 14)
        pygame.draw.rect(surf, OUTLINE, track.inflate(2, 2))
        pygame.draw.rect(surf, (52, 120, 170), track)
        for i in range(0, W, 12):
            surf.fill((70, 140, 190), (track.x + i + int(t * 20) % 12, track.y + 6, 5, 1))
        bx = track.x + int(self.bar_x * W)
        bw = int(self.bar_w * W)
        inside = self.bar_x <= self.fish_x <= self.bar_x + self.bar_w
        barcol = (140, 230, 140) if inside else (220, 230, 220)
        bar = pygame.Surface((bw, 14), pygame.SRCALPHA)
        bar.fill(barcol + (120,))
        surf.blit(bar, (bx, track.y))
        pygame.draw.rect(surf, WHITE, (bx, track.y, bw, 14), 1)
        fid = self.catch["fid"]
        icon = self.g.art.fish_dark[fid]
        fx = track.x + int(self.fish_x * W)
        surf.blit(icon, (fx - 12, track.y - 1))
        # progress bar
        pr = pygame.Rect(x0 + sx, y0 + 19, W, 6)
        pygame.draw.rect(surf, OUTLINE, pr.inflate(2, 2))
        pygame.draw.rect(surf, (60, 50, 70), pr)
        col = mix((230, 90, 70), (120, 210, 110), self.progress)
        pygame.draw.rect(surf, col, (pr.x, pr.y, int(W * clamp(self.progress, 0, 1)), 6))

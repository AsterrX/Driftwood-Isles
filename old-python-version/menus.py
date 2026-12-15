"""Menus: dialogue, shop, market, bag, journal, bounties, map and pause."""
import math

import pygame

from settings import (VW, VH, OUTLINE, INK, INK_LIGHT, PAPER, PAPER_DARK, WOOD_DARK, WHITE, GOLD, RED,
                      GREEN, RARITY_COLOR, mix)
from data import (FISH, FISH_BY_ZONE, ZONES, ZONE_ORDER, JUNK_IDS, RODS, ROD_BY_ID, BAITS, CHARMS, BAGS,
                  BAG_PRICES, RARITY_XP)
import ui

UP = (pygame.K_UP, pygame.K_w)
DOWN = (pygame.K_DOWN, pygame.K_s)
LEFT = (pygame.K_LEFT, pygame.K_a)
RIGHT = (pygame.K_RIGHT, pygame.K_d)
OK = (pygame.K_RETURN, pygame.K_SPACE, pygame.K_e, pygame.K_KP_ENTER)
BACK = (pygame.K_ESCAPE, pygame.K_BACKSPACE)


class Menu:
    close_keys = ()

    def __init__(self, g):
        self.g = g
        self.t = 0.0

    def close(self):
        self.g.menu = None
        self.g.audio.play("ui")

    def update(self, dt):
        self.t += dt

    def event(self, e):
        if e.type == pygame.KEYDOWN and (e.key in BACK or e.key in self.close_keys):
            self.close()

    def draw(self, surf):
        pass


# --------------------------------------------------------------------------- dialogue
class Dialogue(Menu):
    def __init__(self, g, name, lines, then=None, frames=None):
        super().__init__(g)
        self.name = name
        self.lines = lines
        self.i = 0
        self.chars = 0.0
        self.then = then
        self.frames = frames

    def update(self, dt):
        super().update(dt)
        self.chars += dt * 55

    def advance(self):
        line = self.lines[self.i]
        if self.chars < len(line):
            self.chars = len(line)
            return
        self.i += 1
        self.chars = 0
        self.g.audio.play("ui")
        if self.i >= len(self.lines):
            self.g.menu = None
            if self.then:
                self.then()

    def event(self, e):
        if e.type == pygame.KEYDOWN:
            if e.key in OK:
                self.advance()
            elif e.key in BACK:
                self.close()
        elif e.type == pygame.MOUSEBUTTONDOWN and e.button == 1:
            self.advance()

    def draw(self, surf):
        r = ui.panel(surf, (8, VH - 62, VW - 16, 54))
        x = r.x + 8
        if self.frames:
            pygame.draw.rect(surf, PAPER_DARK, (r.x + 6, r.y + 8, 38, 38), border_radius=3)
            surf.blit(pygame.transform.scale(self.frames[0][0], (32, 32)), (r.x + 9, r.y + 10))
            x = r.x + 52
        ui.panel(surf, (r.x + 6, r.y - 12, ui.text_w(self.name) + 12, 13), fill=WOOD_DARK, border=OUTLINE,
                 shadow=False)
        ui.text(surf, self.name, (r.x + 12, r.y - 12), GOLD)
        line = self.lines[self.i][: int(self.chars)]
        for k, ln in enumerate(ui.wrap(line, r.right - x - 10)):
            ui.text(surf, ln, (x, r.y + 8 + k * 11), INK)
        if self.chars >= len(self.lines[self.i]) and int(self.t * 3) % 2 == 0:
            pygame.draw.polygon(surf, INK, [(r.right - 14, r.bottom - 11), (r.right - 8, r.bottom - 11),
                                            (r.right - 11, r.bottom - 7)])


class Choice(Menu):
    def __init__(self, g, question, options):
        super().__init__(g)
        self.q = question
        self.options = options   # [(label, fn)]
        self.sel = 0
        self.rects = []

    def pick(self):
        label, fn = self.options[self.sel]
        self.g.menu = None
        self.g.audio.play("ui")
        if fn:
            fn()

    def event(self, e):
        super().event(e)
        if e.type == pygame.KEYDOWN:
            if e.key in UP:
                self.sel = (self.sel - 1) % len(self.options)
            elif e.key in DOWN:
                self.sel = (self.sel + 1) % len(self.options)
            elif e.key in OK:
                self.pick()
        elif e.type == pygame.MOUSEMOTION:
            for i, r in enumerate(self.rects):
                if r.collidepoint(e.pos):
                    self.sel = i
        elif e.type == pygame.MOUSEBUTTONDOWN and e.button == 1:
            for i, r in enumerate(self.rects):
                if r.collidepoint(e.pos):
                    self.sel = i
                    self.pick()

    def draw(self, surf):
        w = 180
        h = 26 + len(self.options) * 14
        r = ui.panel(surf, ((VW - w) // 2, (VH - h) // 2, w, h))
        ui.text(surf, self.q, (VW // 2, r.y + 6), INK, align="center")
        self.rects = []
        for i, (label, _) in enumerate(self.options):
            rr = pygame.Rect(r.x + 10, r.y + 20 + i * 14, w - 20, 13)
            self.rects.append(rr)
            if i == self.sel:
                pygame.draw.rect(surf, PAPER_DARK, rr, border_radius=2)
                ui.text(surf, ">", (rr.x + 3, rr.y + 1), INK)
            ui.text(surf, label, (rr.x + 12, rr.y + 1), INK)


# --------------------------------------------------------------------------- list helper
class ListMenu(Menu):
    rows_visible = 8
    row_h = 14

    def __init__(self, g):
        super().__init__(g)
        self.sel = 0
        self.scroll = 0
        self.row_rects = []

    def items(self):
        return []

    def activate(self, i):
        pass

    def fix_scroll(self):
        n = len(self.items())
        self.sel = max(0, min(self.sel, n - 1))
        if self.sel < self.scroll:
            self.scroll = self.sel
        if self.sel >= self.scroll + self.rows_visible:
            self.scroll = self.sel - self.rows_visible + 1
        self.scroll = max(0, min(self.scroll, max(0, n - self.rows_visible)))

    def event(self, e):
        super().event(e)
        n = len(self.items())
        if e.type == pygame.KEYDOWN:
            if e.key in UP and n:
                self.sel = (self.sel - 1) % n
                self.g.audio.play("ui")
            elif e.key in DOWN and n:
                self.sel = (self.sel + 1) % n
                self.g.audio.play("ui")
            elif e.key in OK and n:
                self.activate(self.sel)
        elif e.type == pygame.MOUSEMOTION:
            for i, r in self.row_rects:
                if r.collidepoint(e.pos):
                    self.sel = i
        elif e.type == pygame.MOUSEBUTTONDOWN:
            if e.button == 1:
                for i, r in self.row_rects:
                    if r.collidepoint(e.pos):
                        self.sel = i
                        self.activate(i)
            elif e.button == 4:
                self.scroll = max(0, self.scroll - 1)
            elif e.button == 5:
                self.scroll = min(max(0, n - self.rows_visible), self.scroll + 1)
                return
        self.fix_scroll()

    def draw_rows(self, surf, x, y, w, draw_row):
        self.row_rects = []
        items = self.items()
        for k in range(self.rows_visible):
            i = self.scroll + k
            if i >= len(items):
                break
            r = pygame.Rect(x, y + k * self.row_h, w, self.row_h - 1)
            self.row_rects.append((i, r))
            if i == self.sel:
                pygame.draw.rect(surf, PAPER_DARK, r, border_radius=2)
                pygame.draw.rect(surf, INK_LIGHT, r, 1, border_radius=2)
            draw_row(surf, r, items[i], i == self.sel)
        if len(items) > self.rows_visible:
            th = self.rows_visible * self.row_h
            hgt = max(8, th * self.rows_visible // len(items))
            top = y + (th - hgt) * self.scroll // max(1, len(items) - self.rows_visible)
            pygame.draw.rect(surf, PAPER_DARK, (x + w + 2, y, 3, th))
            pygame.draw.rect(surf, INK_LIGHT, (x + w + 2, top, 3, hgt))


def stat_bar(surf, label, x, y, frac, col):
    ui.text(surf, label, (x, y), INK_LIGHT)
    ui.bar(surf, (x + 48, y + 3, 60, 4), frac, col)


# --------------------------------------------------------------------------- shop
class Shop(ListMenu):
    TABS = ["Rods", "Bait", "Charms", "Bags"]

    def __init__(self, g):
        super().__init__(g)
        self.tab = 0
        self.tab_rects = []

    def items(self):
        t = self.TABS[self.tab]
        if t == "Rods":
            return [("rod", r) for r in RODS]
        if t == "Bait":
            return [("bait", b) for b in BAITS]
        if t == "Charms":
            return [("charm", c) for c in CHARMS]
        return [("bag", i) for i in range(1, len(BAGS))]

    def event(self, e):
        if e.type == pygame.KEYDOWN and (e.key in LEFT or e.key in RIGHT or e.key == pygame.K_TAB):
            self.tab = (self.tab + (-1 if e.key in LEFT else 1)) % len(self.TABS)
            self.sel = self.scroll = 0
            self.g.audio.play("ui")
            return
        if e.type == pygame.MOUSEBUTTONDOWN and e.button == 1:
            for i, r in enumerate(self.tab_rects):
                if r.collidepoint(e.pos):
                    self.tab = i
                    self.sel = self.scroll = 0
                    self.g.audio.play("ui")
                    return
        super().event(e)

    def deny(self, msg):
        self.g.audio.play("thud")
        self.g.toast(msg, RED)

    def pay(self, price):
        if self.g.coins < price:
            self.deny("Not enough coins!")
            return False
        self.g.coins -= price
        self.g.audio.play("coin")
        return True

    def activate(self, i):
        g = self.g
        kind, it = self.items()[i]
        if kind == "rod":
            if it["id"] in g.rods_owned:
                g.rod_id = it["id"]
                g.audio.play("ui")
                g.toast("Equipped " + it["name"])
            elif g.level < it["level"]:
                self.deny("Reach level %d first." % it["level"])
            elif self.pay(it["price"]):
                g.rods_owned.append(it["id"])
                g.rod_id = it["id"]
                g.toast("Bought " + it["name"] + "!", GOLD)
        elif kind == "bait":
            if g.level < it["level"]:
                self.deny("Reach level %d first." % it["level"])
            elif self.pay(it["price"]):
                g.baits[it["id"]] = g.baits.get(it["id"], 0) + it["qty"]
                if g.bait_sel is None:
                    g.bait_sel = it["id"]
                g.toast("+%d %s" % (it["qty"], it["name"]), GOLD)
        elif kind == "charm":
            if g.level < it["level"]:
                self.deny("Reach level %d first." % it["level"])
            elif g.weather == it["weather"]:
                self.deny("The weather is already like that!")
            elif self.pay(it["price"]):
                g.set_weather(it["weather"], hours=4)
                g.toast(it["name"] + " used!", GOLD)
        elif kind == "bag":
            if it <= g.bag_level:
                self.deny("You already have this bag.")
            elif it > g.bag_level + 1:
                self.deny("Buy the smaller bag first.")
            elif self.pay(BAG_PRICES[it]):
                g.bag_level = it
                g.toast("Your bag now holds %d fish!" % BAGS[it], GOLD)

    def draw(self, surf):
        g = self.g
        r = ui.panel(surf, (14, 14, VW - 28, VH - 28))
        ui.text(surf, "PIP'S TACKLE", (r.x + 10, r.y + 6), INK, font="b")
        surf.blit(g.art.icons["coin"], (r.right - 70, r.y + 8))
        ui.text(surf, "{:,}".format(g.coins), (r.right - 56, r.y + 9), INK)
        self.tab_rects = []
        x = r.x + 10
        for i, name in enumerate(self.TABS):
            w = ui.text_w(name) + 12
            tr = pygame.Rect(x, r.y + 26, w, 13)
            self.tab_rects.append(tr)
            pygame.draw.rect(surf, WOOD_DARK if i == self.tab else PAPER_DARK, tr, border_radius=3)
            ui.text(surf, name, (tr.x + 6, tr.y + 1), GOLD if i == self.tab else INK)
            x += w + 4

        lx, ly, lw = r.x + 8, r.y + 44, 170
        self.draw_rows(surf, lx, ly, lw, self.draw_item)
        # details
        items = self.items()
        if not items:
            return
        kind, it = items[self.sel]
        dx, dy, dw = r.x + 188, r.y + 44, r.right - r.x - 196
        pygame.draw.rect(surf, PAPER_DARK, (dx - 4, dy - 2, dw + 4, 128), border_radius=3)
        if kind == "bag":
            name, desc = "Bigger Bag", "Carry %d fish instead of %d." % (BAGS[it], BAGS[it - 1])
        else:
            name, desc = it["name"], it["desc"]
        ui.text(surf, name, (dx, dy), INK)
        yy = dy + 13
        for ln in ui.wrap(desc, dw - 4):
            ui.text(surf, ln, (dx, yy), INK_LIGHT)
            yy += 10
        yy += 4
        if kind == "rod":
            stat_bar(surf, "Control", dx, yy, it["control"] / 0.42, GREEN)
            stat_bar(surf, "Luck", dx, yy + 11, it["luck"] / 1.2, GOLD)
            stat_bar(surf, "Lure", dx, yy + 22, (it["lure"] - 0.8) / 1.0, (120, 190, 240))
            stat_bar(surf, "Resil.", dx, yy + 33, it["resil"] / 0.6, (220, 140, 220))
            if it["lava"]:
                ui.text(surf, "Heat-proof: can fish lava!", (dx, yy + 45), (220, 90, 40))
        elif kind == "bait":
            ui.text(surf, "You have: %d" % g.baits.get(it["id"], 0), (dx, yy), INK)
            ui.text(surf, "Pack of %d" % it["qty"], (dx, yy + 11), INK)
        hint_y = r.bottom - 16
        ui.text(surf, "A/D TABS  W/S SELECT  E BUY  ESC CLOSE", (r.x + 10, hint_y), INK_LIGHT)

    def draw_item(self, surf, r, item, selected):
        g = self.g
        kind, it = item
        right, rcol = "", INK
        if kind == "rod":
            name = it["name"]
            pygame.draw.line(surf, pygame.Color(it["color"]), (r.x + 3, r.bottom - 3), (r.x + 10, r.y + 2), 2)
            if it["id"] == g.rod_id:
                right, rcol = "EQUIPPED", (70, 150, 70)
            elif it["id"] in g.rods_owned:
                right, rcol = "OWNED", INK_LIGHT
            elif g.level < it["level"]:
                right, rcol = "LV %d" % it["level"], RED
            else:
                right = "%dc" % it["price"]
        elif kind == "bait":
            name = it["name"]
            pygame.draw.circle(surf, pygame.Color(it["color"]), (r.x + 7, r.centery), 3)
            right = ("LV %d" % it["level"]) if g.level < it["level"] else "%dc" % it["price"]
            rcol = RED if g.level < it["level"] else INK
        elif kind == "charm":
            name = it["name"]
            ic = {"rain": "rain", "clear": "sun", "fog": "fog"}[it["weather"]]
            surf.blit(g.art.icons[ic], (r.x + 1, r.y))
            right = ("LV %d" % it["level"]) if g.level < it["level"] else "%dc" % it["price"]
            rcol = RED if g.level < it["level"] else INK
        else:
            name = "Bag of %d" % BAGS[it]
            surf.blit(g.art.icons["bag"], (r.x + 1, r.y))
            if it <= g.bag_level:
                right, rcol = "OWNED", INK_LIGHT
            else:
                right = "%dc" % BAG_PRICES[it]
        ui.text(surf, name, (r.x + 16, r.y + 1), INK)
        ui.text(surf, right, (r.right - 4, r.y + 1), rcol, align="right")


# --------------------------------------------------------------------------- bag / market
class FishList(ListMenu):
    rows_visible = 8
    row_h = 17

    def __init__(self, g, selling):
        super().__init__(g)
        self.selling = selling

    def items(self):
        return sorted(self.g.bag, key=lambda c: -c["value"])

    def activate(self, i):
        if not self.selling:
            self.toggle_lock(i)
            return
        c = self.items()[i]
        if c["locked"]:
            self.g.audio.play("thud")
            self.g.toast("That one is favourited. Press F to unlock.", RED)
            return
        self.g.bag.remove(c)
        self.g.earn(c["value"])
        self.fix_scroll()

    def toggle_lock(self, i):
        c = self.items()[i]
        c["locked"] = not c["locked"]
        self.g.audio.play("ui")

    def sell_all(self):
        sold = [c for c in self.g.bag if not c["locked"]]
        if not sold:
            self.g.audio.play("thud")
            return
        total = sum(c["value"] for c in sold)
        self.g.bag = [c for c in self.g.bag if c["locked"]]
        self.g.earn(total)
        self.g.toast("Sold %d fish for %dc!" % (len(sold), total), GOLD)
        self.sel = self.scroll = 0

    def event(self, e):
        if e.type == pygame.KEYDOWN:
            if e.key == pygame.K_f and self.items():
                self.toggle_lock(self.sel)
                return
            if e.key == pygame.K_x and self.selling:
                self.sell_all()
                return
            if e.key == pygame.K_i and not self.selling:
                self.close()
                return
        if e.type == pygame.MOUSEBUTTONDOWN and e.button == 1 and self.selling and self.sell_rect.collidepoint(e.pos):
            self.sell_all()
            return
        super().event(e)

    def draw(self, surf):
        g = self.g
        r = ui.panel(surf, (24, 12, VW - 48, VH - 24))
        title = "MARLA'S FISH MARKET" if self.selling else "YOUR BAG"
        ui.text(surf, title, (r.x + 10, r.y + 6), INK, font="b")
        ui.text(surf, "%d / %d" % (len(g.bag), g.bag_cap()), (r.right - 10, r.y + 4), INK, align="right")
        total = sum(c["value"] for c in g.bag)
        ui.text(surf, "WORTH %dc" % total, (r.right - 10, r.y + 14), INK_LIGHT, align="right")
        self.sell_rect = pygame.Rect(0, 0, 0, 0)
        if not g.bag:
            ui.text(surf, "Nothing here yet. Go catch something!", (VW // 2, VH // 2 - 4), INK_LIGHT,
                    align="center")
        else:
            self.draw_rows(surf, r.x + 8, r.y + 28, r.w - 22, self.draw_item)
        if self.selling:
            self.sell_rect = pygame.Rect(r.right - 92, r.bottom - 18, 84, 13)
            pygame.draw.rect(surf, (90, 160, 90), self.sell_rect, border_radius=3)
            ui.text(surf, "SELL ALL (X)", (self.sell_rect.centerx, self.sell_rect.y + 1), WHITE, align="center")
            ui.text(surf, "E SELL ONE  F FAVOURITE  ESC CLOSE", (r.x + 10, r.bottom - 16), INK_LIGHT)
        else:
            ui.text(surf, "F / E FAVOURITE (WON'T BE SOLD)  ESC CLOSE", (r.x + 10, r.bottom - 16), INK_LIGHT)

    def draw_item(self, surf, r, c, selected):
        f = FISH[c["fid"]]
        surf.blit(self.g.art.fish_sprite(c["fid"], c["mut"]), (r.x + 2, r.y))
        name = (c["mut"] + " " if c["mut"] else "") + f["name"]
        ui.text(surf, name, (r.x + 30, r.y + 2), RARITY_COLOR.get(f["rarity"], INK))
        ui.text(surf, ui.fmt_weight(c["w"]), (r.x + 190, r.y + 2), INK_LIGHT)
        ui.text(surf, "%dc" % c["value"], (r.right - 18, r.y + 2), INK, align="right")
        if c["locked"]:
            surf.blit(self.g.art.icons["star"], (r.right - 15, r.y + 1))


# --------------------------------------------------------------------------- journal
class Journal(Menu):
    close_keys = (pygame.K_TAB,)

    def __init__(self, g):
        super().__init__(g)
        self.pages = ZONE_ORDER + ["junk"]
        self.page = 0
        self.sel = 0
        self.cells = []

    def fids(self):
        p = self.pages[self.page]
        return JUNK_IDS if p == "junk" else FISH_BY_ZONE[p]

    def event(self, e):
        super().event(e)
        n = len(self.fids())
        if e.type == pygame.KEYDOWN:
            if e.key in (pygame.K_q, pygame.K_PAGEUP):
                self.page = (self.page - 1) % len(self.pages)
                self.sel = 0
                self.g.audio.play("open")
            elif e.key in (pygame.K_r, pygame.K_PAGEDOWN):
                self.page = (self.page + 1) % len(self.pages)
                self.sel = 0
                self.g.audio.play("open")
            elif e.key in LEFT:
                if self.sel % 4 == 0:
                    self.page = (self.page - 1) % len(self.pages)
                    self.sel = 0
                    self.g.audio.play("open")
                else:
                    self.sel -= 1
            elif e.key in RIGHT:
                if self.sel % 4 == 3 or self.sel == n - 1:
                    self.page = (self.page + 1) % len(self.pages)
                    self.sel = 0
                    self.g.audio.play("open")
                else:
                    self.sel += 1
            elif e.key in UP:
                self.sel = max(0, self.sel - 4)
            elif e.key in DOWN:
                self.sel = min(n - 1, self.sel + 4)
        elif e.type == pygame.MOUSEBUTTONDOWN and e.button == 1:
            for i, r in enumerate(self.cells):
                if r.collidepoint(e.pos):
                    self.sel = i
            if self.prev_r.collidepoint(e.pos):
                self.page = (self.page - 1) % len(self.pages)
                self.sel = 0
            if self.next_r.collidepoint(e.pos):
                self.page = (self.page + 1) % len(self.pages)
                self.sel = 0

    def draw(self, surf):
        g = self.g
        r = ui.panel(surf, (14, 10, VW - 28, VH - 20), fill=(246, 234, 204))
        pygame.draw.line(surf, PAPER_DARK, (r.x + 6, r.y + 24), (r.right - 6, r.y + 24))
        p = self.pages[self.page]
        title = "ODDITIES" if p == "junk" else ZONES[p]["name"].upper()
        fids = self.fids()
        caught = sum(1 for f in fids if f in g.journal)
        surf.blit(g.art.icons["book"], (r.x + 8, r.y + 7))
        ui.text(surf, title, (r.x + 24, r.y + 5), INK, font="b")
        ui.text(surf, "%d/%d FOUND" % (caught, len(fids)), (r.right - 30, r.y + 5), INK, align="right")
        total = sum(1 for f in FISH if f in g.journal)
        ui.text(surf, "TOTAL %d/%d" % (total, len(FISH)), (r.right - 30, r.y + 14), INK_LIGHT, align="right")
        if p != "junk" and caught == len(fids):
            surf.blit(g.art.icons["star"], (r.right - 26, r.y + 6))
        self.prev_r = pygame.Rect(r.x + 4, r.bottom - 16, 30, 12)
        self.next_r = pygame.Rect(r.right - 34, r.bottom - 16, 30, 12)
        ui.text(surf, "< Q", (self.prev_r.x + 4, self.prev_r.y), INK_LIGHT)
        ui.text(surf, "R >", (self.next_r.right - 4, self.next_r.y), INK_LIGHT, align="right")
        # dots for pages
        for i in range(len(self.pages)):
            c = INK if i == self.page else PAPER_DARK
            pygame.draw.circle(surf, c, (VW // 2 - len(self.pages) * 4 + i * 8 + 4, r.bottom - 10), 2)
        # grid
        self.cells = []
        cw, ch = 86, 46
        gx = r.x + (r.w - cw * 4 - 12) // 2
        gy = r.y + 30
        for i, fid in enumerate(fids):
            cx, cy = gx + (i % 4) * (cw + 4), gy + (i // 4) * (ch + 4)
            cell = pygame.Rect(cx, cy, cw, ch)
            self.cells.append(cell)
            f = FISH[fid]
            known = fid in g.journal
            rc = RARITY_COLOR.get(f["rarity"], INK)
            pygame.draw.rect(surf, PAPER if known else PAPER_DARK, cell, border_radius=3)
            pygame.draw.rect(surf, INK if i == self.sel else mix(PAPER_DARK, INK, 0.3), cell,
                             2 if i == self.sel else 1, border_radius=3)
            pygame.draw.rect(surf, rc, (cell.x + 3, cell.y + 3, 3, 3))
            spr = g.art.fish[fid] if known else g.art.fish_dark[fid]
            surf.blit(pygame.transform.scale(spr, (48, 32)), (cell.centerx - 24, cell.y + 2))
            ui.text(surf, f["name"] if known else "???", (cell.centerx, cell.bottom - 12),
                    INK if known else INK_LIGHT, align="center")
        # details
        if fids:
            self.sel = min(self.sel, len(fids) - 1)
            fid = fids[self.sel]
            f = FISH[fid]
            known = fid in g.journal
            dy = gy + ((len(fids) - 1) // 4 + 1) * (ch + 4) + 2
            rc = RARITY_COLOR.get(f["rarity"], INK)
            ui.text(surf, (f["name"] if known else "???") + "  -  " + f["rarity"].upper(), (r.x + 12, dy), rc,
                    shadow=None)
            if known:
                j = g.journal[fid]
                ui.text(surf, f["desc"], (r.x + 12, dy + 11), INK_LIGHT)
                ui.text(surf, "CAUGHT %d   BEST %s" % (j["count"], ui.fmt_weight(j["best"])),
                        (r.x + 12, dy + 22), INK)
            else:
                hints = []
                if f["time"] == "night":
                    hints.append("bites at night")
                elif f["time"] == "day":
                    hints.append("bites during the day")
                if f["weather"]:
                    hints.append("only in %s weather" % f["weather"])
                if p == "junk":
                    hints.append("found almost anywhere")
                ui.text(surf, "Hint: " + (", ".join(hints) if hints else "keep fishing here!"),
                        (r.x + 12, dy + 11), INK_LIGHT)
            if p != "junk":
                mast = "Complete this page for +25% luck here." if caught < len(fids) else \
                    "Page complete! +25% luck in this zone."
                ui.text(surf, mast, (r.x + 12, dy + 33), (150, 110, 40))


# --------------------------------------------------------------------------- bounties
class Bounties(ListMenu):
    rows_visible = 3
    row_h = 40

    def items(self):
        return self.g.bounties

    def activate(self, i):
        g = self.g
        b = g.bounties[i]
        if b["have"] >= b["need"]:
            g.earn(b["reward"])
            g.add_xp(b["xp"])
            g.toast("Request complete! +%dc +%dxp" % (b["reward"], b["xp"]), GOLD)
            g.bounties[i] = g.new_bounty()
            g.stats["bounties"] = g.stats.get("bounties", 0) + 1
        else:
            g.audio.play("thud")
            g.toast("Not done yet - catch %d more." % (b["need"] - b["have"]), RED)

    def event(self, e):
        if e.type == pygame.KEYDOWN and e.key == pygame.K_r and self.g.bounties:
            if self.g.coins >= 25:
                self.g.coins -= 25
                self.g.bounties[self.sel] = self.g.new_bounty()
                self.g.audio.play("coin")
            else:
                self.g.audio.play("thud")
            return
        super().event(e)

    def draw(self, surf):
        r = ui.panel(surf, (40, 18, VW - 80, VH - 36))
        ui.text(surf, "TOBIAS'S REQUESTS", (r.x + 10, r.y + 6), INK, font="b")
        self.draw_rows(surf, r.x + 8, r.y + 28, r.w - 16, self.draw_item)
        ui.text(surf, "E CLAIM   R NEW REQUEST (25c)   ESC CLOSE", (r.x + 10, r.bottom - 15), INK_LIGHT)

    def draw_item(self, surf, r, b, selected):
        g = self.g
        f = FISH[b["fid"]]
        known = b["fid"] in g.journal
        spr = g.art.fish[b["fid"]] if known else g.art.fish_dark[b["fid"]]
        surf.blit(pygame.transform.scale(spr, (48, 32)), (r.x + 2, r.y + 3))
        name = f["name"] if known else "??? (" + ZONES[f["zone"]]["name"] + ")"
        ui.text(surf, "Catch %dx %s" % (b["need"], name), (r.x + 56, r.y + 4), INK)
        zone = ZONES[f["zone"]]["name"]
        tm = {"night": " - at night", "day": " - by day"}.get(f["time"], "")
        ui.text(surf, zone + tm, (r.x + 56, r.y + 14), INK_LIGHT)
        done = b["have"] >= b["need"]
        ui.bar(surf, (r.x + 56, r.y + 27, 90, 5), b["have"] / float(b["need"]), GREEN if done else (120, 190, 240))
        ui.text(surf, "%d/%d" % (min(b["have"], b["need"]), b["need"]), (r.x + 152, r.y + 24), INK)
        surf.blit(g.art.icons["coin"], (r.right - 62, r.y + 4))
        ui.text(surf, "%d" % b["reward"], (r.right - 48, r.y + 5), INK)
        ui.text(surf, "+%d XP" % b["xp"], (r.right - 48, r.y + 15), INK_LIGHT)
        if done:
            ui.text(surf, "READY!", (r.right - 8, r.y + 26), (70, 150, 70), align="right")


# --------------------------------------------------------------------------- map
class MapView(Menu):
    close_keys = (pygame.K_m,)

    def __init__(self, g):
        super().__init__(g)
        self.img = pygame.transform.scale(g.minimap, (g.world.w * 2, g.world.h * 2))

    def draw(self, surf):
        g = self.g
        w, h = self.img.get_size()
        r = ui.panel(surf, ((VW - w) // 2 - 6, (VH - h) // 2 - 10, w + 12, h + 20))
        x0, y0 = r.x + 6, r.y + 14
        ui.text(surf, "DRIFTWOOD ISLES", (r.centerx, r.y + 2), INK, align="center")
        surf.blit(self.img, (x0, y0))
        labels = [("Willowmere", 34, 30), ("Frostpine", 72, 2), ("Ember Rock", 78, 66),
                  ("Mossy Marsh", 14, 72), ("Old Pier", 6, 33)]
        for name, tx, ty in labels:
            ui.text(surf, name, (x0 + tx * 2, y0 + ty * 2), WHITE, align="center", shadow=OUTLINE)
        for key, lvl in (("marsh", 2), ("frost", 4), ("ember", 7)):
            pass
        for gt in g.world.gates:
            if not gt.open:
                gx, gy = gt.solid.center
                surf.blit(g.art.icons["lock"], (x0 + gx // 8 - 6, y0 + gy // 8 - 6))
        for hs in g.hotspots:
            pygame.draw.circle(surf, GOLD, (x0 + int(hs["x"] / 8), y0 + int(hs["y"] / 8)), 2)
        for n in g.world.npcs:
            pygame.draw.rect(surf, (230, 80, 90), (x0 + int(n.x / 8) - 1, y0 + int(n.y / 8) - 1, 3, 3))
        if int(self.t * 3) % 2 == 0:
            px, py = x0 + int(g.player.x / 8), y0 + int(g.player.y / 8)
            pygame.draw.circle(surf, OUTLINE, (px, py), 3)
            pygame.draw.circle(surf, WHITE, (px, py), 2)
        ui.text(surf, "WHITE: YOU  RED: PEOPLE  GOLD: HOTSPOTS", (r.centerx, r.bottom - 11), INK_LIGHT,
                align="center")


# --------------------------------------------------------------------------- pause
CONTROLS = [
    ("WASD / ARROWS", "Walk"),
    ("SPACE / CLICK", "Hold to charge, release to cast"),
    ("SPACE", "Hook a bite, hold to reel"),
    ("E", "Talk, read, interact"),
    ("Q", "Switch bait"),
    ("I", "Open your bag"),
    ("TAB", "Fish journal"),
    ("M", "Map"),
    ("F11", "Fullscreen"),
]


class Pause(Choice):
    def __init__(self, g):
        opts = [("Resume", None), ("Controls", self.show_controls), ("Save game", g.save_and_toast),
                ("Music & sound: " + ("OFF" if g.audio.muted else "ON"), self.toggle_sound),
                ("Save & quit", g.quit)]
        super().__init__(g, "PAUSED", opts)

    def show_controls(self):
        self.g.menu = Controls(self.g)

    def toggle_sound(self):
        self.g.audio.toggle_mute()
        self.g.menu = Pause(self.g)
        self.g.menu.sel = 3


class Controls(Menu):
    def event(self, e):
        if e.type == pygame.KEYDOWN or (e.type == pygame.MOUSEBUTTONDOWN and e.button == 1):
            self.g.menu = Pause(self.g)

    def draw(self, surf):
        r = ui.panel(surf, (60, 20, VW - 120, VH - 40))
        ui.text(surf, "CONTROLS", (r.centerx, r.y + 6), INK, font="b", align="center")
        for i, (k, v) in enumerate(CONTROLS):
            ui.text(surf, k, (r.x + 12, r.y + 30 + i * 14), INK)
            ui.text(surf, v, (r.x + 110, r.y + 30 + i * 14), INK_LIGHT)

"""Text, panels and the heads-up display."""
import math
import os

import pygame

from settings import (VW, VH, FONT_DIR, OUTLINE, INK, INK_LIGHT, PAPER, PAPER_DARK, WOOD, WOOD_DARK,
                      WHITE, GOLD, RARITY_COLOR, mix)
from data import xp_to_next, REGION_NAMES

FONTS = {}
_cache = {}


def init_fonts():
    FONTS["s"] = pygame.font.Font(os.path.join(FONT_DIR, "Silkscreen.ttf"), 8)
    FONTS["b"] = pygame.font.Font(os.path.join(FONT_DIR, "Silkscreen.ttf"), 16)
    FONTS["t"] = pygame.font.Font(os.path.join(FONT_DIR, "PixelifySans.ttf"), 32)


def render(txt, color, font="s"):
    key = (txt, tuple(color), font)
    s = _cache.get(key)
    if s is None:
        if len(_cache) > 800:
            _cache.clear()
        s = FONTS[font].render(txt, False, color)
        _cache[key] = s
    return s


def text_w(txt, font="s"):
    return FONTS[font].size(txt)[0]


def text(surf, txt, pos, color=INK, font="s", align="left", shadow=None, alpha=255):
    txt = str(txt)
    s = render(txt, color, font)
    x, y = pos
    if align == "center":
        x -= s.get_width() // 2
    elif align == "right":
        x -= s.get_width()
    if shadow is not None:
        sh = render(txt, shadow, font)
        if alpha < 255:
            sh = sh.copy()
            sh.set_alpha(alpha)
        surf.blit(sh, (x + 1, y + 1))
    if alpha < 255:
        s = s.copy()
        s.set_alpha(alpha)
    surf.blit(s, (x, y))
    return s.get_width()


def wrap(txt, width, font="s"):
    lines = []
    for para in txt.split("\n"):
        cur = ""
        for word in para.split(" "):
            test = word if not cur else cur + " " + word
            if text_w(test, font) <= width:
                cur = test
            else:
                if cur:
                    lines.append(cur)
                cur = word
        lines.append(cur)
    return lines


def panel(surf, rect, fill=PAPER, border=WOOD_DARK, shadow=True):
    r = pygame.Rect(rect)
    if shadow:
        surf.fill((165, 160, 185), r.move(2, 3), special_flags=pygame.BLEND_MULT)
    pygame.draw.rect(surf, OUTLINE, r.inflate(2, 2), border_radius=4)
    pygame.draw.rect(surf, border, r, border_radius=3)
    pygame.draw.rect(surf, fill, r.inflate(-4, -4), border_radius=2)
    pygame.draw.line(surf, mix(fill, WHITE, 0.4), (r.x + 3, r.y + 2), (r.right - 4, r.y + 2))
    return r


def bubble(surf, x, y, txt, color=INK):
    w = max(9, text_w(txt) + 6)
    r = pygame.Rect(x - w // 2, y - 6, w, 12)
    pygame.draw.rect(surf, OUTLINE, r.inflate(2, 2), border_radius=3)
    pygame.draw.rect(surf, WHITE, r, border_radius=2)
    pygame.draw.polygon(surf, OUTLINE, [(x - 3, r.bottom), (x + 3, r.bottom), (x, r.bottom + 4)])
    pygame.draw.polygon(surf, WHITE, [(x - 2, r.bottom - 1), (x + 2, r.bottom - 1), (x, r.bottom + 2)])
    text(surf, txt, (x, r.y + 0), color, align="center")


def bar(surf, rect, frac, col, back=(60, 50, 70)):
    r = pygame.Rect(rect)
    pygame.draw.rect(surf, OUTLINE, r.inflate(2, 2))
    pygame.draw.rect(surf, back, r)
    if frac > 0:
        pygame.draw.rect(surf, col, (r.x, r.y, max(1, int(r.w * min(1.0, frac))), r.h))


def keycap(surf, label, x, y):
    w = text_w(label) + 6
    pygame.draw.rect(surf, OUTLINE, (x - 1, y - 1, w + 2, 12), border_radius=2)
    pygame.draw.rect(surf, PAPER, (x, y, w, 10), border_radius=2)
    pygame.draw.line(surf, PAPER_DARK, (x + 1, y + 9), (x + w - 2, y + 9))
    text(surf, label, (x + 3, y - 1), INK)
    return w + 3


def hint(surf, parts, x, y, color=WHITE):
    """Draws e.g. [("E", "Talk to Pip")] as key caps + text."""
    for key, label in parts:
        x += keycap(surf, key, x, y)
        x += text(surf, label, (x + 1, y - 1), color, shadow=OUTLINE) + 9
    return x


def fmt_weight(w):
    if w >= 100:
        return "%d kg" % round(w)
    if w >= 10:
        return "%.1f kg" % w
    return "%.2f kg" % w


# --------------------------------------------------------------------------- HUD
def draw_hud(surf, g):
    icons = g.art.icons
    # money & level
    panel(surf, (4, 4, 98, 29))
    surf.blit(icons["coin"], (7, 6))
    text(surf, "{:,}".format(g.coins), (21, 6), INK)
    text(surf, "LV %d" % g.level, (8, 18), INK)
    need = xp_to_next(g.level)
    bar(surf, (38, 21, 58, 4), g.xp / float(need), (120, 200, 230))
    # clock & weather
    h = int(g.clock)
    m = int((g.clock - h) * 60) // 10 * 10
    panel(surf, (VW - 84, 4, 80, 29))
    surf.blit(icons["moon" if g.is_night() else "sun"], (VW - 81, 6))
    text(surf, "%02d:%02d" % (h, m), (VW - 67, 6), INK)
    wicon = {"clear": None, "cloudy": "cloud", "rain": "rain", "fog": "fog"}[g.weather]
    if wicon:
        surf.blit(icons[wicon], (VW - 20, 6))
    text(surf, "DAY %d  %s" % (g.day, g.weather.upper()), (VW - 80, 18), INK_LIGHT)
    # rod & bait
    rod = g.rod()
    bait = g.current_bait()
    bw = 132
    panel(surf, (VW - bw - 4, VH - 31, bw, 27))
    surf.blit(icons["rod"], (VW - bw - 1, VH - 30))
    text(surf, rod["name"], (VW - bw + 13, VH - 29), INK)
    surf.blit(icons["worm"], (VW - bw - 1, VH - 19))
    if bait:
        text(surf, "%s x%d" % (bait["name"], g.baits.get(bait["id"], 0)), (VW - bw + 13, VH - 18), INK)
    else:
        text(surf, "No bait", (VW - bw + 13, VH - 18), INK_LIGHT)
    keycap(surf, "Q", VW - 18, VH - 17)
    # bag count
    full = len(g.bag) >= g.bag_cap()
    panel(surf, (4, VH - 20, 52, 16))
    surf.blit(icons["bag"], (6, VH - 19))
    text(surf, "%d/%d" % (len(g.bag), g.bag_cap()), (20, VH - 18), (200, 60, 50) if full else INK)


def draw_prompt(surf, g):
    parts = []
    if g.menu is None and not g.fishing.busy and g.result is None:
        target = g.interact_target
        if target is not None:
            parts.append(("E", target.prompt))
        else:
            parts.append(("SPACE", "Cast"))
    elif g.fishing.state == "wait":
        parts.append(("SPACE", "Reel in"))
    elif g.fishing.state == "bite":
        parts.append(("SPACE", "HOOK IT!"))
    elif g.fishing.state == "charge":
        parts.append(("RELEASE", "to cast"))
    if parts:
        hint(surf, parts, 62, VH - 16)


def draw_region_banner(surf, g):
    if g.banner_t <= 0 or not g.banner:
        return
    t = g.banner_t
    a = min(1.0, t / 0.5, (3.0 - t) / 0.5) if t < 3.0 else 0
    a = max(0.0, min(1.0, a))
    alpha = int(255 * a)
    y = 40
    w = text_w(g.banner, "b") + 30
    s = pygame.Surface((w, 26), pygame.SRCALPHA)
    pygame.draw.rect(s, (40, 30, 50, 150), (0, 0, w, 26), border_radius=6)
    s.set_alpha(alpha)
    surf.blit(s, (VW // 2 - w // 2, y))
    text(surf, "~ " + g.banner + " ~", (VW // 2, y + 3), WHITE, font="b", align="center", alpha=alpha)


def draw_toasts(surf, g):
    shown = g.toasts[-3:]
    y = VH - 38 - 15 * (len(shown) - 1)
    for tst in shown:
        msg, col, t = tst
        a = min(1.0, t / 0.4)
        w = text_w(msg) + 12
        s = pygame.Surface((w, 13), pygame.SRCALPHA)
        pygame.draw.rect(s, (40, 30, 50, 190), (0, 0, w, 13), border_radius=3)
        s.set_alpha(int(255 * a))
        x = VW // 2 - w // 2
        surf.blit(s, (x, y))
        text(surf, msg, (x + 6, y + 1), col, alpha=int(255 * a))
        y += 15


def draw_result(surf, g):
    r = g.result
    if not r:
        return
    from data import FISH
    f = FISH[r["fid"]]
    W, H = 200, 116
    x, y = (VW - W) // 2, (VH - H) // 2 - 18
    t = g.result_t
    pop = min(1.0, t / 0.18)
    y += int((1 - pop) * 20)
    panel(surf, (x, y, W, H))
    rc = RARITY_COLOR.get(f["rarity"], INK)
    pygame.draw.rect(surf, rc, (x + 4, y + 4, W - 8, 3))
    text(surf, "YOU CAUGHT", (VW // 2, y + 9), INK_LIGHT, align="center")
    # glow behind the fish
    cx, cy = VW // 2, y + 46
    for i, rad in enumerate((28, 22, 16)):
        pygame.draw.circle(surf, mix(PAPER, rc, 0.15 + i * 0.12), (cx, cy), rad)
    spr = g.art.fish_sprite(r["fid"], r["mut"])
    scale = 3 if r["mut"] != "Giant" else 4
    big = pygame.transform.scale(spr, (24 * scale, 16 * scale))
    bob = int(math.sin(t * 4) * 2)
    surf.blit(big, (cx - 12 * scale, cy - 8 * scale + bob))
    if r["mut"] == "Shiny" or r["mut"] == "Rainbow" or r["mut"] == "Golden":
        for i in range(5):
            a = t * 2 + i * 1.3
            sx = cx + int(math.cos(a) * 26)
            sy = cy + int(math.sin(a * 1.3) * 16)
            surf.fill(WHITE, (sx, sy, 1, 3))
            surf.fill(WHITE, (sx - 1, sy + 1, 3, 1))
    name = f["name"]
    if r["mut"]:
        name = r["mut"] + " " + name
    text(surf, name, (VW // 2, y + 72), rc, font="s", align="center", shadow=OUTLINE)
    info = "%s  |  %s  |  %dc" % (f["rarity"].upper(), fmt_weight(r["w"]), r["value"])
    text(surf, info, (VW // 2, y + 84), INK, align="center")
    sub = r.get("note", "")
    text(surf, sub, (VW // 2, y + 95), (200, 70, 60) if r.get("bad") else INK_LIGHT, align="center")
    if r.get("new"):
        pygame.draw.rect(surf, OUTLINE, (x + W - 40, y - 5, 38, 13), border_radius=3)
        pygame.draw.rect(surf, (230, 80, 90), (x + W - 39, y - 4, 36, 11), border_radius=3)
        text(surf, "NEW!", (x + W - 21, y - 4), WHITE, align="center")
    if r.get("record"):
        text(surf, "* NEW RECORD *", (x + 8, y + 9), GOLD, shadow=OUTLINE)
    if t > 0.5 and int(t * 2) % 2 == 0:
        text(surf, "SPACE", (x + W - 8, y + H - 13), INK_LIGHT, align="right")

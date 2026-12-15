"""Player, NPCs and world props."""
import math

import pygame

from settings import PLAYER_SPEED

DIR_DOWN, DIR_UP, DIR_RIGHT, DIR_LEFT = 0, 1, 2, 3
DIR_VEC = {DIR_DOWN: (0, 1), DIR_UP: (0, -1), DIR_RIGHT: (1, 0), DIR_LEFT: (-1, 0)}


class Prop:
    """Anything drawn in the world with y-sorting (trees, houses, lanterns...)."""

    def __init__(self, img, x, y, sort_y=None, solid=None, lights=None, kind="prop",
                 interact=None, prompt="", ipos=None, frames=None, fps=6, data=None):
        self.img = img
        self.frames = frames
        self.fps = fps
        self.x, self.y = x, y                       # top-left draw position (world px)
        w, h = (frames[0] if frames else img).get_size()
        self.w, self.h = w, h
        self.sort_y = sort_y if sort_y is not None else y + h
        self.solid = solid                          # pygame.Rect or None
        self.lights = lights or []                  # (dx, dy, radius, color)
        self.kind = kind
        self.interact = interact                    # string action id
        self.prompt = prompt
        self.ipos = ipos or (x + w / 2, self.sort_y)
        self.data = data or {}

    def image(self, t):
        if self.frames:
            return self.frames[int(t * self.fps) % len(self.frames)]
        return self.img

    def draw(self, surf, cx, cy, t):
        surf.blit(self.image(t), (int(self.x - cx), int(self.y - cy)))


class Gate(Prop):
    def __init__(self, art, region, level, tx, ty, along_x):
        self.region = region
        self.level = level
        self.along_x = along_x                    # bridge runs east-west
        self.art = art
        if along_x:
            img = art.gates[(False, False)]
            x, y = tx * 16 + 2, ty * 16 - 5
            solid = pygame.Rect(tx * 16, ty * 16, 16, 32)
            sort_y = ty * 16 + 32
        else:
            img = art.gates[(True, False)]
            x, y = tx * 16 - 1, ty * 16 - 6
            solid = pygame.Rect(tx * 16, ty * 16, 32, 16)
            sort_y = ty * 16 + 16
        super().__init__(img, x, y, sort_y=sort_y, solid=solid, kind="gate", interact="gate",
                         prompt="Look at gate", ipos=(solid.centerx, solid.centery))
        self.open = False

    def set_open(self, open_):
        self.open = open_
        self.img = self.art.gates[(not self.along_x, open_)]
        self.interact = None if open_ else "gate"


class NPC:
    def __init__(self, key, name, x, y, frames, lines, action=None, face=DIR_DOWN):
        self.key = key
        self.name = name
        self.x, self.y = x, y
        self.frames = frames
        self.lines = lines
        self.action = action
        self.dir = face
        self.home_dir = face
        self.sort_y = y
        self.solid = pygame.Rect(int(x) - 5, int(y) - 4, 10, 5)
        self.kind = "npc"
        self.interact = "npc"
        self.prompt = "Talk to " + name
        self.ipos = (x, y - 4)
        self.lights = []
        self.talk_index = 0

    def update(self, player):
        dx, dy = player.x - self.x, player.y - self.y
        if dx * dx + dy * dy < 40 * 40:
            if abs(dx) > abs(dy):
                self.dir = DIR_RIGHT if dx > 0 else DIR_LEFT
            else:
                self.dir = DIR_DOWN if dy > 0 else DIR_UP
        else:
            self.dir = self.home_dir

    def draw(self, surf, cx, cy, t):
        bob = 1 if (t * 1.2 + self.x * 0.01) % 2 < 0.25 else 0
        surf.blit(self.frames[self.dir][0], (int(self.x - 8 - cx), int(self.y - 15 - cy + bob)))


class Player:
    def __init__(self, x, y, frames):
        self.x, self.y = float(x), float(y)
        self.frames = frames
        self.dir = DIR_DOWN
        self.anim = 0.0
        self.moving = False
        self.sort_y = y
        self.kind = "player"

    def rect_at(self, x, y):
        return pygame.Rect(int(x) - 5, int(y) - 4, 10, 5)

    def update(self, dt, move, world, level):
        dx, dy = move
        self.moving = False
        if dx or dy:
            l = math.hypot(dx, dy)
            vx, vy = dx / l * PLAYER_SPEED * dt, dy / l * PLAYER_SPEED * dt
            if dx:
                self.dir = DIR_RIGHT if dx > 0 else DIR_LEFT
            elif dy:
                self.dir = DIR_DOWN if dy > 0 else DIR_UP
            nx = self.x + vx
            if not world.collides(self.rect_at(nx, self.y)):
                self.x = nx
                self.moving = True
            ny = self.y + vy
            if not world.collides(self.rect_at(self.x, ny)):
                self.y = ny
                self.moving = True
        if self.moving:
            self.anim += dt * 7
        else:
            self.anim = 0
        self.sort_y = self.y

    def face_towards(self, wx, wy):
        dx, dy = wx - self.x, wy - self.y
        if abs(dx) > abs(dy):
            self.dir = DIR_RIGHT if dx > 0 else DIR_LEFT
        else:
            self.dir = DIR_DOWN if dy > 0 else DIR_UP

    def frame_index(self):
        return 0 if not self.moving else 1 + int(self.anim) % 2

    def hand_pos(self):
        ox = {DIR_DOWN: 4, DIR_UP: -4, DIR_RIGHT: 3, DIR_LEFT: -3}[self.dir]
        return self.x + ox, self.y - 4

    def draw(self, surf, cx, cy, t):
        f = self.frame_index()
        bob = -1 if f else 0
        surf.blit(self.frames[self.dir][f], (int(self.x - 8 - cx), int(self.y - 15 - cy + bob)))

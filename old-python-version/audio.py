"""Tiny synthesizer: builds all music and sound effects as WAV files on first run.

Files are written to assets/audio/. Replace any .wav there with your own sound and
the game will use it instead.
"""
import math
import os
import random
import wave
from array import array

import pygame

from settings import AUDIO_DIR

SR = 22050
TAU = math.pi * 2


def _write(path, samples, peak=0.85):
    m = max(1e-6, max(abs(s) for s in samples))
    g = peak / m
    data = array("h", (int(max(-1.0, min(1.0, s * g)) * 32767) for s in samples))
    with wave.open(path, "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes(data.tobytes())


def _buf(sec):
    return [0.0] * int(SR * sec)


def _midi(n):
    return 440.0 * 2 ** ((n - 69) / 12.0)


def _pluck(buf, start, freq, dur, amp, decay=4.0, harm=(1.0, 0.35, 0.12), attack=0.004, wrap=False):
    n0 = int(start * SR)
    n = int(dur * SR)
    L = len(buf)
    for i in range(n):
        t = i / SR
        env = (min(1.0, t / attack)) * math.exp(-decay * t)
        if env < 0.0005:
            break
        v = 0.0
        for k, h in enumerate(harm):
            v += h * math.sin(TAU * freq * (k + 1) * t)
        idx = n0 + i
        if wrap:
            idx %= L
        elif idx >= L:
            break
        buf[idx] += v * env * amp


def _noise(buf, start, dur, amp, decay=10.0, lp=0.3, rng=None):
    rng = rng or random.Random(1)
    n0 = int(start * SR)
    y = 0.0
    for i in range(int(dur * SR)):
        t = i / SR
        y += lp * ((rng.random() * 2 - 1) - y)
        if n0 + i < len(buf):
            buf[n0 + i] += y * amp * math.exp(-decay * t) * min(1.0, t / 0.003)


# --------------------------------------------------------------------------- sfx
def sfx_splash():
    b = _buf(0.5)
    _noise(b, 0, 0.5, 1.0, decay=9, lp=0.25)
    for i in range(int(0.2 * SR)):
        t = i / SR
        f = 220 - 500 * t
        b[i] += 0.5 * math.sin(TAU * f * t) * math.exp(-14 * t)
    return b


def sfx_cast():
    b = _buf(0.35)
    rng = random.Random(3)
    y = 0.0
    for i in range(len(b)):
        t = i / SR
        lp = 0.05 + 0.4 * math.sin(math.pi * t / 0.35)
        y += lp * ((rng.random() * 2 - 1) - y)
        b[i] = y * math.sin(math.pi * t / 0.35) ** 2
    return b


def sfx_bite():
    b = _buf(0.3)
    _pluck(b, 0.0, 784, 0.12, 0.8, decay=12)
    _pluck(b, 0.08, 1175, 0.2, 0.9, decay=10)
    return b


def sfx_nibble():
    b = _buf(0.08)
    _pluck(b, 0, 520, 0.08, 0.5, decay=40)
    return b


def sfx_tick():
    b = _buf(0.04)
    _noise(b, 0, 0.04, 0.6, decay=120, lp=0.9)
    return b


def sfx_catch():
    b = _buf(1.0)
    for i, n in enumerate((72, 76, 79, 84)):
        _pluck(b, i * 0.08, _midi(n), 0.7, 0.6, decay=5)
    _pluck(b, 0.32, _midi(88), 0.6, 0.35, decay=6)
    return b


def sfx_escape():
    b = _buf(0.7)
    for i, n in enumerate((67, 63, 60)):
        _pluck(b, i * 0.14, _midi(n), 0.4, 0.6, decay=7)
    return b


def sfx_coin():
    b = _buf(0.4)
    _pluck(b, 0, 988, 0.08, 0.6, decay=20, harm=(1, 0.0, 0.25))
    _pluck(b, 0.07, 1319, 0.3, 0.7, decay=9, harm=(1, 0.0, 0.25))
    return b


def sfx_ui():
    b = _buf(0.06)
    _pluck(b, 0, 700, 0.06, 0.5, decay=50)
    return b


def sfx_open():
    b = _buf(0.18)
    _pluck(b, 0, 523, 0.1, 0.5, decay=20)
    _pluck(b, 0.06, 784, 0.12, 0.5, decay=18)
    return b


def sfx_levelup():
    b = _buf(1.4)
    for i, n in enumerate((60, 64, 67, 72, 76, 79, 84)):
        _pluck(b, i * 0.07, _midi(n), 0.9, 0.5, decay=4)
    for i in range(6):
        _pluck(b, 0.5 + i * 0.09, _midi(96 + (i % 3) * 3), 0.2, 0.15, decay=12)
    return b


def sfx_meow():
    b = _buf(0.45)
    ph = 0.0
    for i in range(len(b)):
        t = i / SR
        f = 520 + 380 * math.sin(math.pi * min(1.0, t / 0.4)) + 12 * math.sin(TAU * 7 * t)
        ph += TAU * f / SR
        env = math.sin(math.pi * min(1.0, t / 0.45)) ** 0.7
        b[i] = (math.sin(ph) + 0.4 * math.sin(2 * ph) + 0.2 * math.sin(3 * ph)) * env * 0.5
    return b


def sfx_thud():
    b = _buf(0.2)
    for i in range(len(b)):
        t = i / SR
        b[i] = math.sin(TAU * (120 - 200 * t) * t) * math.exp(-25 * t)
    _noise(b, 0, 0.1, 0.3, decay=40, lp=0.2)
    return b


# --------------------------------------------------------------------------- music
def music_loop():
    """A gentle lo-fi loop: soft keys, kalimba melody, round bass, shaker."""
    bpm = 78.0
    beat = 60.0 / bpm
    bar = beat * 4
    bars = 8
    total = bar * bars
    b = _buf(total)
    # Fmaj7 | Em7 | Dm7 | Cmaj7 | Fmaj7 | Em7 | Dm7 | G6
    chords = [(53, 57, 60, 64), (52, 55, 59, 62), (50, 53, 57, 60), (48, 52, 55, 59),
              (53, 57, 60, 64), (52, 55, 59, 62), (50, 53, 57, 60), (43, 47, 50, 52)]
    roots = [41, 40, 38, 36, 41, 40, 38, 43]
    rng = random.Random(11)
    penta = [72, 74, 76, 79, 81, 84, 86]
    for i, ch in enumerate(chords):
        t0 = i * bar
        for k, n in enumerate(ch):    # soft strummed keys, twice per bar
            _pluck(b, t0 + k * 0.03, _midi(n + 12), 2.4, 0.16, decay=1.3, harm=(1, 0.25, 0.05), attack=0.02, wrap=True)
            _pluck(b, t0 + beat * 2.5 + k * 0.03, _midi(n + 12), 1.6, 0.10, decay=1.8, harm=(1, 0.25, 0.05), attack=0.02, wrap=True)
        _pluck(b, t0, _midi(roots[i]), 2.0, 0.34, decay=1.4, harm=(1, 0.15), attack=0.03, wrap=True)
        _pluck(b, t0 + beat * 2, _midi(roots[i] + 7), 1.2, 0.22, decay=2.0, harm=(1, 0.15), attack=0.03, wrap=True)
        idx = rng.randrange(2, 5)
        for e in range(8):           # kalimba melody on eighth notes
            if rng.random() < (0.42 if e % 2 else 0.25):
                continue
            idx = max(0, min(len(penta) - 1, idx + rng.choice((-2, -1, -1, 0, 1, 1, 2))))
            _pluck(b, t0 + e * beat / 2, _midi(penta[idx]), 1.0, 0.13, decay=3.2,
                   harm=(1, 0.0, 0.18, 0.0, 0.05), attack=0.003, wrap=True)
        for e in range(4):           # shaker on the off-beats
            n0 = int((t0 + e * beat + beat / 2) * SR)
            for j in range(int(0.05 * SR)):
                t = j / SR
                b[(n0 + j) % len(b)] += (rng.random() * 2 - 1) * 0.025 * math.exp(-60 * t)
    # circular echo so the loop stays seamless
    d = int(beat * 0.75 * SR)
    for _ in range(2):
        L = len(b)
        out = b[:]
        for i in range(L):
            out[i] += 0.28 * b[(i - d) % L]
        b = out
    # gentle low-pass (two passes, circular)
    for _ in range(2):
        y = b[-1]
        for i in range(len(b)):
            y += 0.45 * (b[i] - y)
            b[i] = y
    return b


def ambience_waves():
    total = 12.0
    rng = random.Random(5)
    n = int(total * SR)
    b = [0.0] * n
    y1 = y2 = 0.0
    for i in range(n):
        t = i / SR
        x = rng.random() * 2 - 1
        y1 += 0.02 * (x - y1)
        y2 += 0.08 * (x - y2)
        swell = 0.55 + 0.45 * math.sin(TAU * t / 6.0) ** 2
        b[i] = (y1 * 2.5 + y2 * 0.4) * swell
    fade = int(1.0 * SR)    # cross-fade the ends so it loops smoothly
    for i in range(fade):
        a = i / fade
        b[i] = b[i] * a + b[n - fade + i] * (1 - a)
    return b[: n - fade]


SFX = {
    "splash": sfx_splash, "cast": sfx_cast, "bite": sfx_bite, "nibble": sfx_nibble,
    "tick": sfx_tick, "catch": sfx_catch, "escape": sfx_escape, "coin": sfx_coin,
    "ui": sfx_ui, "open": sfx_open, "levelup": sfx_levelup, "meow": sfx_meow, "thud": sfx_thud,
}
SFX_VOL = {"splash": 0.5, "cast": 0.35, "bite": 0.5, "nibble": 0.25, "tick": 0.25, "catch": 0.55,
           "escape": 0.45, "coin": 0.4, "ui": 0.3, "open": 0.35, "levelup": 0.55, "meow": 0.4, "thud": 0.4}


def ensure_audio(progress=None):
    """Generate any missing WAV files. Calls progress(text) between steps."""
    os.makedirs(AUDIO_DIR, exist_ok=True)
    jobs = [(name + ".wav", fn) for name, fn in SFX.items()]
    jobs += [("music.wav", music_loop), ("waves.wav", ambience_waves)]
    for fname, fn in jobs:
        path = os.path.join(AUDIO_DIR, fname)
        if not os.path.exists(path):
            if progress:
                progress("Composing " + fname[:-4] + "...")
            _write(path, fn(), peak=0.8 if fname == "music.wav" else 0.85)


class Audio:
    def __init__(self):
        self.ok = pygame.mixer.get_init() is not None
        self.sounds = {}
        self.muted = False
        self.waves = None
        if not self.ok:
            return
        for name in SFX:
            try:
                s = pygame.mixer.Sound(os.path.join(AUDIO_DIR, name + ".wav"))
                s.set_volume(SFX_VOL[name])
                self.sounds[name] = s
            except Exception:
                pass
        try:
            self.waves = pygame.mixer.Sound(os.path.join(AUDIO_DIR, "waves.wav"))
            self.waves.set_volume(0.18)
        except Exception:
            self.waves = None

    def play(self, name):
        if self.ok and not self.muted and name in self.sounds:
            self.sounds[name].play()

    def start_music(self):
        if not self.ok:
            return
        try:
            pygame.mixer.music.load(os.path.join(AUDIO_DIR, "music.wav"))
            pygame.mixer.music.set_volume(0.0 if self.muted else 0.32)
            pygame.mixer.music.play(-1)
        except Exception:
            pass
        if self.waves:
            self.waves.play(-1)

    def toggle_mute(self):
        self.muted = not self.muted
        if self.ok:
            pygame.mixer.music.set_volume(0.0 if self.muted else 0.32)
            if self.waves:
                self.waves.set_volume(0.0 if self.muted else 0.18)
        return self.muted

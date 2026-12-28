"""Compose and render the punk rock score: theme (menus), tension (scenes), triumph (endings).

    python3 tools/voice/score.py         (numpy, scipy and ffmpeg)

Everything is synthesised here from the notes below; there are no samples. The guitars are
plucked-string models played through a modelled valve amp and speaker, once for each ear. The
races themselves have no music: engines, radio and crowd only.
"""
import subprocess
import tempfile
import wave
from pathlib import Path

import numpy as np
from scipy.signal import butter, fftconvolve, lfilter, sosfilt

SR = 44100
OUT = Path(__file__).resolve().parents[2] / "public" / "music"
rng = np.random.default_rng(5)
NOTE = {n: i for i, n in enumerate("C Db D Eb E F Gb G Ab A Bb B".split())}
hz = lambda name: 440 * 2 ** ((NOTE[name[:-1]] + 12 * (int(name[-1]) + 1) - 69) / 12)


def low(x, f, order=2):
    return sosfilt(butter(order, min(f, SR * 0.45), fs=SR, output="sos"), x)


def high(x, f):
    return sosfilt(butter(2, f, "high", fs=SR, output="sos"), x)


def env(n, a, r):
    t = np.arange(n) / SR
    d = n / SR
    return np.clip(t / a, 0, 1) * np.clip((d - t) / r, 0, 1)


# ---------------------------------------------------------------- the band
def string(f, d, ring, bright, seed):
    """A plucked string: a burst of noise going round a delay line that dulls it a little each turn."""
    n = int(d * SR)
    r = np.random.default_rng(seed)
    turn = SR / f - 0.5
    k = int(turn)
    part = turn - k
    pick = low(r.uniform(-1, 1, k + 2), bright, 1)
    pick = pick - np.roll(pick, max(1, int(k * 0.13)))        # picked near the bridge
    x = np.zeros(n)
    x[:min(n, k + 2)] = pick[:n]
    loss = 0.001 ** (1 / (f * ring))
    back = np.zeros(k + 3)
    back[0] = 1
    back[k:k + 3] -= loss * np.convolve([0.5, 0.5], [1 - part, part])
    return lfilter([1], back, x)


def amp(x, drive, top=4600):
    """Tight low end into two valve stages, then a 4x12 speaker with its bark around 2.4 kHz."""
    x = high(x, 130)
    x = np.tanh(x * drive + 0.12) - np.tanh(0.12)
    x = np.tanh(low(high(x, 90), 6500) * 2.2)
    x = high(low(x, top, 4), 85)
    return x + 0.55 * high(low(x, 3200), 1700)


CACHE = {}


def guitar(root, beats, beat, mute=False, notes=(0, 7, 12), side=0, drive=26, bend=0.0):
    """One guitar playing a power chord (or any notes, in semitones above the root)."""
    key = (root, beats, beat, mute, notes, side, drive)
    if key not in CACHE:
        d = beats * beat + 0.03
        x = np.zeros(int(d * SR))
        for i, up in enumerate(notes):
            f = hz(root) * 2 ** ((up + (0.05 if side else -0.04) * (i + 1) / 2) / 12)
            late = int((0.0035 * i + 0.004 * side) * SR)       # the strum
            y = string(f, d, 0.28 if mute else 5.5, 1900 if mute else 7000, 11 + i * 7 + side * 131)
            x[late:] += y[: len(x) - late] / (np.abs(y).max() + 1e-9)
        x = amp(x, drive * (0.6 if mute else 1), 3300 if mute else 4800)
        t = np.arange(len(x)) / SR
        x *= np.clip((d - t) / 0.02, 0, 1) * np.clip(t / 0.001, 0, 1)
        CACHE[key] = x / np.abs(x).max()
    return CACHE[key]


def bass(note, beats, beat):
    key = ("bass", note, beats, beat)
    if key not in CACHE:
        d = beats * beat + 0.01
        x = string(hz(note), d, 3.5, 3200, 5)
        x = x / np.abs(x).max()
        t = np.arange(len(x)) / SR
        x = low(x, 420) * 1.5 + 0.35 * low(high(np.tanh(x * 9), 500), 2600) + 0.35 * np.sin(2 * np.pi * hz(note) * t) * np.exp(-t * 3)
        x *= np.clip((d - t) / 0.015, 0, 1)
        CACHE[key] = x / np.abs(x).max()
    return CACHE[key]


def kick():
    t = np.arange(int(0.3 * SR)) / SR
    x = np.sin(2 * np.pi * (50 * t + 110 / 34 * (1 - np.exp(-t * 34)))) * np.exp(-t * 11)
    return np.tanh(x * 2.4) * 0.8 + high(rng.normal(0, 1, len(t)), 2500) * np.exp(-t * 320) * 0.5


def snare(v=1.0):
    t = np.arange(int(0.34 * SR)) / SR
    wires = high(low(rng.normal(0, 1, len(t)), 9500), 1400) * (np.exp(-t * 22) + 0.22 * np.exp(-t * 9) * (t < 0.2))
    shell = np.sin(2 * np.pi * (188 * t + 60 / 60 * (1 - np.exp(-t * 60)))) * np.exp(-t * 24) + 0.5 * np.sin(2 * np.pi * 331 * t) * np.exp(-t * 34)
    return np.tanh((wires * 0.8 + shell * 1.1) * 1.8) * v


def tom(f, v=1.0):
    t = np.arange(int(0.5 * SR)) / SR
    return np.tanh((np.sin(2 * np.pi * (f * t + f * 0.6 / 20 * (1 - np.exp(-t * 20)))) * np.exp(-t * 8) + low(rng.normal(0, 1, len(t)), 3000) * np.exp(-t * 60) * 0.5) * 1.7) * v


def metal(d, decay, floor):
    t = np.arange(int(d * SR)) / SR
    x = sum(np.sign(np.sin(2 * np.pi * f * t)) for f in (3170, 4210, 5330, 6470, 7390, 8830)) * 0.12 + rng.normal(0, 1, len(t)) * 0.8
    return high(x, floor) * np.exp(-t * decay) * np.clip((d - t) / 0.02, 0, 1)


class Band:
    """Places the players in the room: drums and bass in the middle, a guitar in each ear."""
    def __init__(self, song, beat):
        self.s, self.beat = song, beat

    def put(self, at, x, gain, pan=0.0, send=0.12):
        self.s.add(at * self.beat, np.stack([x * min(1, 1 - pan), x * min(1, 1 + pan)], 1) * gain, send)

    def chord(self, at, root, beats, mute=False, gain=0.34, notes=(0, 7, 12)):
        for side, pan in ((0, -0.85), (1, 0.85)):
            self.put(at + rng.normal(0, 0.004) + 0.004, guitar(root, beats, self.beat, mute, notes, side), gain * (0.85 if mute else 1), pan, 0.08)

    def lead(self, at, note, beats, gain=0.24):
        x = guitar(note, beats, self.beat, False, (0,), 0, 40)
        y = guitar(note, beats, self.beat, False, (-12,), 1, 34)
        self.put(at, x, gain, 0.12, 0.5)
        self.put(at + 0.02, y, gain * 0.6, -0.2, 0.4)

    def bass(self, at, note, beats, gain=0.42):
        self.put(at, bass(note, beats, self.beat), gain, 0, 0.02)

    def beat_bar(self, at, style, fill=False, crash=False):
        if crash:
            self.put(at, metal(2.2, 2.3, 3600), 0.3, -0.3, 0.3)
        for k in range(8):
            b = k / 2
            if fill and b >= 2.5:
                continue
            if style == "punk":            # the skank beat: kick on the beat, snare between
                self.put(at + b, kick() if k % 2 == 0 else snare(), 0.62 if k % 2 == 0 else 0.44, 0, 0.1)
            elif style == "drive":
                if k in (0, 3, 4):
                    self.put(at + b, kick(), 0.62, 0, 0.08)
                if k in (2, 6):
                    self.put(at + b, snare(), 0.5, 0, 0.2)
            elif style == "half":
                if k in (0, 5):
                    self.put(at + b, kick(), 0.6, 0, 0.1)
                if k == 4:
                    self.put(at + b, snare(), 0.5, 0, 0.35)
            self.put(at + b, metal(0.4, 9 if style == "punk" else 26, 6500), 0.1 if k % 2 else 0.14, 0.35, 0.05)
        if fill:
            for i in range(6):
                self.put(at + 2.5 + i / 4, tom((190, 190, 140, 140, 100, 100)[i]) if i % 2 else snare(0.7), 0.5, (0.4, 0.2, 0, 0, -0.3, -0.4)[i], 0.2)


class Song:
    def __init__(self, seconds):
        self.length = int(seconds * SR)
        self.dry = np.zeros((self.length + SR * 8, 2))
        self.wet = np.zeros_like(self.dry)

    def add(self, at, x, send=0.3):
        i = max(0, int(at * SR))
        x = x[: len(self.dry) - i]
        self.dry[i:i + len(x)] += x
        self.wet[i:i + len(x)] += x * send

    def render(self, name, loop, rate="112k"):
        n = int(0.9 * SR)
        t = np.arange(n) / SR
        room = np.stack([low(rng.normal(size=n), 6500) * np.exp(-t * 7) * np.clip(t / 0.006, 0, 1) for _ in (0, 1)], 1)
        room /= np.sqrt((room ** 2).sum(0))
        mix = self.dry + np.stack([fftconvolve(self.wet[:, c], room[:, c])[: len(self.wet)] for c in (0, 1)], 1) * 0.7
        if loop:            # the tail rings on over the start, so the loop has no seam
            tail = mix[self.length:]
            mix = mix[: self.length].copy()
            mix[: len(tail)] += tail[: self.length]
        mix = np.stack([high(mix[:, c], 32) for c in (0, 1)], 1)
        mix = np.tanh(mix / np.abs(mix).max() * 2.1) * 0.9
        OUT.mkdir(parents=True, exist_ok=True)
        with tempfile.NamedTemporaryFile(suffix=".wav") as f:
            with wave.open(f.name, "wb") as w:
                w.setnchannels(2); w.setsampwidth(2); w.setframerate(SR)
                w.writeframes((mix * 32000).astype(np.int16).tobytes())
            subprocess.run(["ffmpeg", "-y", "-loglevel", "error", "-i", f.name, "-af", "loudnorm=I=-16:TP=-1.5", "-ar", str(SR), "-b:a", rate, str(OUT / f"{name}.mp3")], check=True)
        print(name, round(len(mix) / SR, 1), "s")


TUNE = [("A4", 0, 1.5), ("D5", 1.5, 1), ("E5", 2.5, 1.5), ("F5", 4, 2.5), ("D5", 6.5, 1.5), ("C5", 8, 1.5), ("A4", 9.5, 1), ("C5", 10.5, 1.5), ("G4", 12, 3),
        ("A4", 16, 1.5), ("D5", 17.5, 1), ("F5", 18.5, 1.5), ("G5", 20, 2.5), ("F5", 22.5, 1.5), ("Bb4", 24, 2), ("D5", 26, 2), ("Db5", 28, 2), ("E5", 30, 2)]


def theme():
    """The league's old tune, twice as fast and far too loud."""
    beat = 60 / 176
    s = Song(beat * 4 * 32)
    p = Band(s, beat)
    chords = ["D3", "Bb2", "F2", "C3", "D3", "Bb2", "G2", "A2"]
    lows = lambda c: c[:-1] + str(int(c[-1]) - 1)
    for i in range(4):                                         # riff, drums kick the door in on the third bar
        at = i * 4
        for o, note, d in ((0, "D3", 1), (1, "D3", .5), (1.5, "F3", .5), (2, "G3", 1), (3, "F3", .5), (3.5, "C3", .5)):
            p.chord(at + o, note, d)
            if i > 1:
                p.bass(at + o, lows(note), d)
        if i > 1:
            p.beat_bar(at, "drive", fill=i == 3, crash=i == 2)
        else:
            for k in range(4):
                p.put(at + k, metal(0.12, 40, 6500), 0.2, 0.3)
    for r, start in enumerate((4, 12, 24)):                    # verse, chorus, last chorus
        for i, root in enumerate(chords):
            at = (start + i) * 4
            if r == 0:
                for k in range(8):
                    p.chord(at + k / 2, root, 0.5, mute=k not in (0, 6))
            else:
                p.chord(at, root, 1.5)
                p.chord(at + 1.5, root, 1.5)
                p.chord(at + 3, root, 1)
            for k in range(8):
                p.bass(at + k / 2, lows(root), 0.5)
            p.beat_bar(at, "drive" if r == 0 else "punk", fill=i == 7, crash=i % 4 == 0 and (r > 0 or i == 0))
        if r > 0:
            for note, o, d in TUNE:
                p.lead(start * 4 + o, note, d)
                if r == 2 and d >= 1.5:
                    p.lead(start * 4 + o, note, d, 0.12)
    for i in range(4):                                         # breakdown: bass and toms, then everyone
        at = (20 + i) * 4
        for k in range(8):
            p.bass(at + k / 2, ("D2", "D2", "Bb1", "A1")[i], 0.5, 0.5)
            p.put(at + k / 2, tom((100, 100, 140, 100, 100, 140, 100, 190)[k]), 0.36, (-0.3, -0.3, 0, -0.3, -0.3, 0, -0.3, 0.4)[k], 0.25)
        if i > 1:
            for k in range(8):
                p.chord(at + k / 2, ("Bb2", "A2")[i - 2], 0.5, mute=True, gain=0.2 + 0.02 * k)
                p.put(at + k / 2, snare(0.3 + 0.08 * k), 0.4)
    s.render("theme", True, "128k")


def tension():
    """Under the talking: a muted guitar that keeps threatening to start."""
    beat = 60 / 112
    s = Song(beat * 4 * 16)
    p = Band(s, beat)
    for i in range(16):
        at = i * 4
        root = ("D3", "D3", "Bb2", "C3")[i // 2 % 4]
        for k in range(8):
            if i % 4 != 3 or k < 5:
                p.chord(at + k / 2, root, 0.5, mute=True, gain=0.26 if k in (0, 3, 6) else 0.17)
        for k in range(0, 8, 2):
            p.bass(at + k / 2, root[:-1] + str(int(root[-1]) - 1), 1, 0.36)
        p.put(at, kick(), 0.5, 0, 0.3)
        p.put(at + 1.5, tom(85), 0.3, -0.3, 0.4)
        p.put(at + 2.5, kick(), 0.36, 0, 0.3)
        if i % 4 == 3:
            for k in range(4):
                p.put(at + 2.5 + k * 0.375, tom((140, 120, 100, 80)[k]), 0.32, 0.3 - k * 0.2, 0.4)
        if i % 4 == 2:
            for note, o, d in (("F4", 0, 1), ("E4", 1, 1.5), ("D4", 2.5, 1.5)):
                p.lead(at + o, note, d, 0.1)
        for k in range(4):
            p.put(at + k, metal(0.1, 50, 7000), 0.1, 0.3, 0.2)
    s.render("tension", True, "96k")


def triumph():
    beat = 60 / 184
    s = Song(beat * 4 * 17 + 3)
    p = Band(s, beat)
    chords = ["D3", "G2", "B2", "A2", "G2", "A2", "D3", "D3"]
    tune = [("A4", 0, 1), ("D5", 1, 1), ("Gb5", 2, 2), ("G5", 4, 1.5), ("Gb5", 5.5, 0.5), ("D5", 6, 2), ("D5", 8, 1), ("Gb5", 9, 1), ("A5", 10, 2), ("E5", 12, 4), ("B4", 16, 1), ("D5", 17, 1), ("G5", 18, 2), ("Gb5", 20, 1), ("E5", 21, 1), ("Db5", 22, 2), ("D5", 24, 6)]
    for r in range(2):
        for i, root in enumerate(chords):
            at = (r * 8 + i) * 4
            for o, d in ((0, 1.5), (1.5, 1.5), (3, 1)):
                p.chord(at + o, root, d)
            for k in range(8):
                p.bass(at + k / 2, root[:-1] + str(int(root[-1]) - 1), 0.5)
            p.beat_bar(at, "punk", fill=i == 7, crash=i % 4 == 0)
        for note, o, d in tune:
            p.lead(r * 32 + o, note, d)
    p.chord(64, "D3", 8)                                       # one last chord, left to ring
    p.bass(64, "D2", 6)
    p.put(64, kick(), 0.7)
    p.put(64, snare(), 0.5, 0, 0.4)
    p.put(64, metal(3, 1.5, 3400), 0.4, -0.2, 0.4)
    s.render("triumph", False, "128k")


if __name__ == "__main__":
    theme()
    tension()
    triumph()

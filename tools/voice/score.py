"""Compose and render the score: theme (menus), tension (scenes), triumph (endings).

    python3 tools/voice/score.py         (numpy, scipy and ffmpeg)

Everything is synthesised here from the notes below; there are no samples. The races
themselves have no music: engines, radio and crowd only.
"""
import subprocess
import tempfile
import wave
from pathlib import Path

import numpy as np
from scipy.signal import butter, fftconvolve, sosfilt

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


def strings(f, d, bright=1500):
    n = int(d * SR)
    t = np.arange(n) / SR
    out = np.zeros((n, 2))
    for i, cents in enumerate((-11, -5, 0, 6, 12)):
        ff = f * 2 ** (cents / 1200) * (1 + 0.0022 * np.sin(2 * np.pi * (4.6 + i * 0.21) * t + i) * np.clip(t - 0.4, 0, 1))
        ph = np.cumsum(ff) / SR + rng.random()
        saw = 2 * (ph % 1) - 1
        pan = 0.5 + (i - 2) * 0.17
        out += np.stack([saw * np.sqrt(1 - pan), saw * np.sqrt(pan)], 1)
    out = np.stack([low(out[:, c], bright, 3) for c in (0, 1)], 1)
    return out * env(n, min(0.9, d * 0.3), min(1.2, d * 0.35))[:, None] * 0.11


def piano(f, d, v=1.0):
    n = int((d + 2.2) * SR)
    t = np.arange(n) / SR
    x = sum(np.sin(2 * np.pi * f * k * np.sqrt(1 + 0.0004 * k * k) * t) * (0.62 ** k) * np.exp(-t * (0.9 + 0.55 * k)) for k in range(1, 9))
    x += low(rng.normal(size=n), 1800) * np.exp(-t * 90) * 0.5
    x *= np.clip(t / 0.004, 0, 1) * 0.42 * v
    return np.stack([x * 0.92, x * 0.8], 1)


def pulse(f, d, cut, v=1.0):
    n = int(d * SR)
    t = np.arange(n) / SR
    saw = (2 * ((f * t) % 1) - 1) + (2 * ((f * 1.006 * t) % 1) - 1)
    x = low(saw, cut, 3) * np.exp(-t * 7) * np.clip(t / 0.004, 0, 1) + np.sin(2 * np.pi * f / 2 * t) * np.exp(-t * 5) * 0.8
    return np.repeat((x * 0.2 * v)[:, None], 2, 1)


def drum(v=1.0, f0=95, f1=42, d=0.9):
    n = int(d * SR)
    t = np.arange(n) / SR
    x = np.sin(2 * np.pi * np.cumsum(f1 + (f0 - f1) * np.exp(-t * 24)) / SR) * np.exp(-t * 5.5)
    x += low(rng.normal(size=n), 900) * np.exp(-t * 34) * 0.9
    return np.repeat((x * 0.75 * v)[:, None], 2, 1)


def tick(v=1.0):
    n = int(0.09 * SR)
    t = np.arange(n) / SR
    x = high(rng.normal(size=n), 6500) * np.exp(-t * 70) * 0.13 * v
    p = rng.uniform(0.3, 0.7)
    return np.stack([x * (1 - p) * 1.6, x * p * 1.6], 1)


def horn(f, d, v=1.0):
    n = int(d * SR)
    t = np.arange(n) / SR
    swell = env(n, 0.12, 0.5)
    x = sum(np.sin(2 * np.pi * f * k * t + 0.02 * np.sin(2 * np.pi * 5 * t)) * np.exp(-k * (0.75 - 0.35 * swell)) for k in range(1, 12))
    return np.repeat((x * swell * 0.24 * v)[:, None], 2, 1)


class Song:
    def __init__(self, seconds):
        self.length = int(seconds * SR)
        self.dry = np.zeros((self.length + SR * 8, 2))
        self.wet = np.zeros_like(self.dry)

    def add(self, at, x, send=0.3):
        i = int(at * SR)
        x = x[: len(self.dry) - i]
        self.dry[i:i + len(x)] += x
        self.wet[i:i + len(x)] += x * send

    def render(self, name, loop, rate="112k"):
        n = int(3.4 * SR)
        t = np.arange(n) / SR
        room = np.stack([low(rng.normal(size=n), 5200) * np.exp(-t * 2.0) * np.clip(t / 0.02, 0, 1) for _ in (0, 1)], 1)
        room /= np.sqrt((room ** 2).sum(0))
        mix = self.dry + np.stack([fftconvolve(self.wet[:, c], room[:, c])[: len(self.wet)] for c in (0, 1)], 1) * 0.55
        if loop:            # the tail rings on over the start, so the loop has no seam
            tail = mix[self.length:]
            mix = mix[: self.length].copy()
            mix[: len(tail)] += tail[: self.length]
        mix = np.stack([high(mix[:, c], 32) for c in (0, 1)], 1)
        mix = np.tanh(mix / np.abs(mix).max() * 1.5) * 0.86
        OUT.mkdir(parents=True, exist_ok=True)
        with tempfile.NamedTemporaryFile(suffix=".wav") as f:
            with wave.open(f.name, "wb") as w:
                w.setnchannels(2); w.setsampwidth(2); w.setframerate(SR)
                w.writeframes((mix * 32000).astype(np.int16).tobytes())
            subprocess.run(["ffmpeg", "-y", "-loglevel", "error", "-i", f.name, "-af", "loudnorm=I=-18:TP=-2", "-ar", str(SR), "-b:a", rate, str(OUT / f"{name}.mp3")], check=True)
        print(name, round(len(mix) / SR, 1), "s")


def theme():
    beat = 60 / 88
    bar = beat * 4
    chords = [("D2", "D3 A3 F4"), ("Bb1", "D3 Bb3 F4"), ("F2", "C3 A3 F4"), ("C2", "C3 G3 E4"), ("D2", "D3 A3 F4"), ("Bb1", "D3 Bb3 G4"), ("G1", "D3 Bb3 G4"), ("A1", "E3 A3 Db4")]
    tune = [("A4", 0, 1.5), ("D5", 1.5, 1), ("E5", 2.5, 1.5), ("F5", 4, 2.5), ("D5", 6.5, 1.5), ("C5", 8, 1.5), ("A4", 9.5, 1), ("C5", 10.5, 1.5), ("G4", 12, 3),
            ("A4", 16, 1.5), ("D5", 17.5, 1), ("F5", 18.5, 1.5), ("G5", 20, 2.5), ("F5", 22.5, 1.5), ("Bb4", 24, 2), ("D5", 26, 2), ("Db5", 28, 2), ("E5", 30, 2)]
    s = Song(bar * 24)
    for r in range(3):
        base = r * bar * 8
        for i, (root, notes) in enumerate(chords):
            at = base + i * bar
            s.add(at, strings(hz(root), bar * 1.12, 420) * 1.7, 0.3)
            for note in notes.split():
                s.add(at, strings(hz(note), bar * 1.12, 900 + 500 * r) * (0.75 + 0.2 * r), 0.55)
            if r > 0:
                for k in range(8):
                    s.add(at + k * beat / 2, pulse(hz(root), beat * 0.5, 380 + 260 * r + (k % 4) * 60, 0.9 if k % 4 else 1.25), 0.12)
                s.add(at, drum(0.75 + 0.2 * (r > 1)), 0.4)
                s.add(at + beat * 2.5, drum(0.5), 0.4)
            if r > 1:
                for k in range(16):
                    s.add(at + k * beat / 4, tick(1 if k % 4 == 2 else 0.45), 0.25)
        for note, at, d in tune:
            s.add(base + at * beat, piano(hz(note), d * beat, 0.8), 0.6)
            if r == 2:
                s.add(base + at * beat, horn(hz(note) / 2, d * beat * 1.05, 0.55), 0.5)
    s.render("theme", True)


def tension():
    beat = 60 / 72
    bar = beat * 4
    s = Song(bar * 16)
    for i in range(16):
        at = i * bar
        root = ["D1", "D1", "Bb1", "C2"][i // 2 % 4]
        s.add(at, strings(hz(root) * 2, bar * 1.15, 300) * 2.0, 0.35)
        s.add(at, strings(hz(["A3", "A3", "F3", "G3"][i // 2 % 4]), bar * 1.15, 700) * 0.7, 0.6)
        s.add(at, strings(hz(["D4", "E4", "D4", "E4"][i // 2 % 4]), bar * 1.15, 650) * 0.5, 0.7)
        s.add(at, drum(0.55, 70, 34, 1.4), 0.6)
        if i % 2:
            s.add(at + beat * 3.5, drum(0.35, 70, 34, 1.2), 0.6)
        for k in range(8):
            s.add(at + k * beat / 2, tick(0.55 if k % 2 else 0.9), 0.5)
        if i % 4 == 2:
            for note, o in (("F4", 0), ("E4", 1), ("D4", 2.5)):
                s.add(at + o * beat, piano(hz(note), beat, 0.5), 0.9)
    s.render("tension", True, "96k")


def triumph():
    beat = 60 / 88
    bar = beat * 4
    chords = [("D2", "D3 A3 Gb4"), ("G2", "D3 B3 G4"), ("B1", "D3 B3 Gb4"), ("A1", "E3 A3 Db4"), ("G1", "D3 B3 G4"), ("A1", "E3 A3 E4"), ("D2", "D3 A3 Gb4"), ("D2", "D3 A3 D4")]
    tune = [("A4", 0, 1), ("D5", 1, 1), ("Gb5", 2, 2), ("G5", 4, 1.5), ("Gb5", 5.5, 0.5), ("D5", 6, 2), ("D5", 8, 1), ("Gb5", 9, 1), ("A5", 10, 2), ("E5", 12, 4), ("B4", 16, 1), ("D5", 17, 1), ("G5", 18, 2), ("Gb5", 20, 1), ("E5", 21, 1), ("Db5", 22, 2), ("D5", 24, 6)]
    s = Song(bar * 8 + 2)
    for i, (root, notes) in enumerate(chords):
        at = i * bar
        s.add(at, strings(hz(root), bar * 1.15, 460) * 1.8, 0.3)
        for note in notes.split():
            s.add(at, strings(hz(note), bar * 1.15, 1700) * 0.95, 0.6)
        s.add(at, drum(1.0), 0.5)
        if i < 7:
            s.add(at + beat * 2, drum(0.7), 0.5)
            for k in range(8):
                s.add(at + k * beat / 2, pulse(hz(root), beat * 0.5, 800, 1.0), 0.15)
    for note, at, d in tune:
        s.add(at * beat, horn(hz(note) / 2, d * beat * 1.05, 1.0), 0.6)
        s.add(at * beat, piano(hz(note), d * beat, 0.7), 0.6)
    s.render("triumph", False)


if __name__ == "__main__":
    theme()
    tension()
    triumph()

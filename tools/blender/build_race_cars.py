"""Sculpt the four race cars and the traffic.

    pip install bpy numpy scipy scikit-image pillow
    python3 tools/blender/build_race_cars.py [car_apex_gp ...]

A car body is described by a handful of curves along its length (bonnet, shoulder, roof, width)
and the things cut into it (arches, intakes, lamps). They are combined as a signed distance
field, so every panel flows into the next, then meshed; surface normals come from the field
itself, which is what keeps the reflections clean. Glass, lamps, shut lines, grilles and
stripes are painted into one sheet per car (public/textures/cars/<id>.png), projected from the
side, top, front and rear. The game mixes in the player's colour (src/game/effects/carPaint.js).

Wheels are kept from the existing models. Metres; +X left, +Y up, +Z forward.
"""
import math
import sys
from pathlib import Path

import bpy  # first: provides bmesh and mathutils
import bmesh
import numpy as np
from mathutils import Matrix, Vector
from PIL import Image, ImageDraw, ImageFilter, ImageFont
from scipy.interpolate import PchipInterpolator
from skimage.measure import marching_cubes

ROOT = Path(__file__).resolve().parents[2]
MODELS = ROOT / "public" / "models" / "blender"
SHEETS = ROOT / "public" / "textures" / "cars"
V = np.array
CLEAN = False                                               # the Unity game wants no race numbers or fake slots


def curve(points):
    z, y = zip(*sorted(points))
    f = PchipInterpolator(z, y)
    lo, hi = z[0], z[-1]
    return lambda q: f(np.clip(np.asarray(q, dtype=np.float64), lo, hi))


def smax(a, b, k):
    h = np.clip(0.5 + 0.5 * (a - b) / k, 0, 1)
    return b + (a - b) * h + k * h * (1 - h)


def smin(a, b, k):
    return -smax(-a, -b, k)


def bump(t, w):
    return np.exp(-(t / w) ** 2)


def step(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def rbox(x, y, z, c, h, r):
    """Rounded box around c with half sizes h."""
    q = [np.abs(v - ci) - hi + r for v, ci, hi in zip((x, y, z), c, h)]
    out = np.sqrt(sum(np.maximum(v, 0) ** 2 for v in q))
    return out + np.minimum(np.maximum(np.maximum(q[0], q[1]), q[2]), 0) - r


# ---------------------------------------------------------------------------------- the cars
# Curves are lists of (z, value). `cuts` are intakes taken out of the body: centre, half size,
# radius and an optional lean (metres of z per metre of y).
CARS = {
    "car_apex_gp": dict(            # mid-engined supercar
        wheelbase=2.66, track=0.795, radius=0.345, length=4.52, width=1.93,
        top=[(-2.26, 0.80), (-1.9, 0.86), (-1.3, 0.90), (-0.4, 0.88), (0.6, 0.83), (1.1, 0.745), (1.6, 0.655), (2.05, 0.56), (2.26, 0.47)],
        shoulder=[(-2.26, 0.80), (-1.75, 0.90), (-1.33, 0.925), (-0.7, 0.85), (0.1, 0.775), (0.8, 0.765), (1.33, 0.79), (1.75, 0.70), (2.1, 0.58), (2.26, 0.49)],
        half=[(-2.26, 0.86), (-1.7, 0.945), (-1.3, 0.955), (-0.6, 0.915), (0.2, 0.885), (0.9, 0.915), (1.35, 0.945), (1.8, 0.92), (2.26, 0.86)],
        roof=[(-1.75, 0.80), (-1.35, 0.955), (-0.8, 1.09), (-0.3, 1.155), (0.1, 1.165), (0.45, 1.11), (0.85, 0.955), (1.3, 0.72)],
        cabin=[(-1.75, 0.52), (-1.0, 0.70), (-0.2, 0.775), (0.4, 0.765), (0.9, 0.71), (1.3, 0.62)],
        base=0.80, tumble=0.55, nose=0.30, tail=0.16, rake=0.20, floor=0.125, tuck=0.075,
        cuts=[((0.93, 0.62, -0.72), (0.17, 0.155, 0.27), 0.07, -0.35), ((0.63, 0.33, 2.24), (0.20, 0.075, 0.17), 0.05, 0), ((0, 0.27, 2.3), (0.36, 0.055, 0.16), 0.045, 0)],
        vents=[(0.40, 1.42, 0.13, 0.15)], wing=dict(z=-1.97, y=1.2, half=0.76, chord=0.30), stripe=None, lamps="blade", tail_lamp="blade", hatch=False),
    "car_vector_gp": dict(          # hot hatch
        wheelbase=2.56, track=0.795, radius=0.33, length=4.11, width=1.91,
        top=[(-2.05, 0.90), (-1.2, 0.93), (0.4, 0.93), (0.95, 0.90), (1.5, 0.825), (1.85, 0.74), (2.05, 0.66)],
        shoulder=[(-2.05, 0.88), (-1.28, 0.955), (-0.4, 0.915), (0.6, 0.885), (1.28, 0.875), (1.7, 0.80), (2.05, 0.68)],
        half=[(-2.05, 0.86), (-1.6, 0.925), (-1.28, 0.95), (-0.6, 0.905), (0.3, 0.90), (1.0, 0.92), (1.3, 0.945), (1.7, 0.915), (2.05, 0.85)],
        roof=[(-2.04, 0.93), (-1.95, 1.14), (-1.80, 1.31), (-1.5, 1.37), (-1.0, 1.41), (-0.4, 1.42), (0.1, 1.395), (0.45, 1.285), (0.8, 1.10), (1.15, 0.88)],
        cabin=[(-2.04, 0.74), (-1.5, 0.77), (-0.4, 0.795), (0.4, 0.785), (0.8, 0.755), (1.15, 0.68)],
        base=0.90, tumble=0.36, nose=0.20, tail=0.07, rake=0.09, floor=0.15, tuck=0.06,
        cuts=[((0, 0.40, 2.08), (0.50, 0.115, 0.13), 0.045, 0), ((0.72, 0.36, 2.0), (0.10, 0.10, 0.15), 0.04, 0)],
        vents=[], wing=dict(z=-1.86, y=1.40, half=0.62, chord=0.26, roof=True), stripe=None, lamps="hatch", tail_lamp="hatch", hatch=True),
    "car_emberline_gp": dict(       # muscle car
        wheelbase=2.84, track=0.8, radius=0.355, length=4.82, width=1.96,
        top=[(-2.41, 0.93), (-2.0, 0.965), (-1.4, 0.955), (0.2, 0.94), (0.75, 0.93), (1.5, 0.895), (2.1, 0.835), (2.41, 0.76)],
        shoulder=[(-2.41, 0.93), (-1.9, 0.975), (-1.42, 0.99), (-0.7, 0.935), (0.2, 0.89), (0.9, 0.885), (1.42, 0.90), (2.0, 0.85), (2.41, 0.765)],
        half=[(-2.41, 0.88), (-1.9, 0.95), (-1.42, 0.975), (-0.7, 0.925), (0.2, 0.915), (1.0, 0.94), (1.42, 0.965), (2.0, 0.945), (2.41, 0.90)],
        roof=[(-2.05, 0.93), (-1.6, 1.09), (-1.1, 1.245), (-0.6, 1.315), (-0.15, 1.33), (0.2, 1.29), (0.6, 1.13), (1.0, 0.91)],
        cabin=[(-2.05, 0.60), (-1.3, 0.735), (-0.5, 0.79), (0.2, 0.785), (0.6, 0.76), (1.0, 0.69)],
        base=0.91, tumble=0.42, nose=0.15, tail=0.08, rake=-0.05, floor=0.155, tuck=0.06,
        cuts=[((0, 0.60, 2.42), (0.70, 0.095, 0.13), 0.035, 0), ((0, 0.33, 2.42), (0.60, 0.07, 0.13), 0.04, 0), ((0.955, 0.58, 0.72), (0.05, 0.09, 0.085), 0.03, -0.5)],
        vents=[(0.30, 1.15, 0.10, 0.16)], wing=None, stripe="twin", lamps="muscle", tail_lamp="triple", hatch=False, scoop=True, lip=True),
    "car_northstar_gp": dict(       # prototype hypercar
        wheelbase=2.7, track=0.815, radius=0.35, length=4.56, width=2.0,
        top=[(-2.28, 0.70), (-1.7, 0.78), (-1.0, 0.81), (0.0, 0.78), (0.7, 0.70), (1.2, 0.60), (1.7, 0.52), (2.28, 0.40)],
        shoulder=[(-2.28, 0.74), (-1.8, 0.86), (-1.35, 0.905), (-0.8, 0.80), (-0.2, 0.64), (0.5, 0.62), (1.0, 0.72), (1.35, 0.775), (1.75, 0.68), (2.1, 0.52), (2.28, 0.42)],
        half=[(-2.28, 0.93), (-1.7, 0.985), (-1.35, 0.99), (-0.7, 0.93), (0.0, 0.86), (0.7, 0.90), (1.35, 0.98), (1.8, 0.965), (2.28, 0.92)],
        roof=[(-2.0, 0.71), (-1.4, 0.865), (-0.8, 0.965), (-0.2, 1.01), (0.25, 1.005), (0.65, 0.93), (1.05, 0.78), (1.5, 0.56)],
        cabin=[(-2.0, 0.20), (-1.2, 0.42), (-0.4, 0.62), (0.3, 0.66), (0.8, 0.60), (1.5, 0.42)],
        base=0.66, tumble=0.62, nose=0.36, tail=0.12, rake=0.26, floor=0.10, tuck=0.11,
        cuts=[((0.90, 0.52, -0.55), (0.20, 0.17, 0.34), 0.08, -0.3), ((0.60, 0.27, 2.2), (0.25, 0.065, 0.22), 0.045, 0)],
        vents=[(0.52, 1.35, 0.15, 0.20), (0.0, 1.55, 0.18, 0.10)], wing=dict(z=-1.99, y=1.25, half=0.91, chord=0.34), stripe="spine", lamps="slits", tail_lamp="line", hatch=False, fin=True),
}
TRAFFIC = {
    "traffic_sedan": dict(
        wheelbase=2.78, track=0.775, radius=0.33, length=4.72, width=1.86, tris=5200,
        top=[(-2.36, 0.93), (-1.8, 1.0), (-1.2, 0.985), (0.4, 0.95), (0.95, 0.93), (1.6, 0.85), (2.1, 0.76), (2.36, 0.66)],
        shoulder=[(-2.36, 0.92), (-1.4, 0.985), (0, 0.935), (1.39, 0.885), (2.0, 0.79), (2.36, 0.67)],
        half=[(-2.36, 0.83), (-1.4, 0.92), (0, 0.905), (1.4, 0.92), (2.36, 0.82)],
        roof=[(-1.95, 0.96), (-1.45, 1.17), (-0.9, 1.38), (-0.3, 1.44), (0.1, 1.425), (0.5, 1.29), (1.1, 0.92)],
        cabin=[(-1.95, 0.64), (-1.0, 0.76), (0.2, 0.78), (1.1, 0.69)],
        base=0.93, tumble=0.38, nose=0.2, tail=0.1, rake=0.07, floor=0.17, tuck=0.05, cuts=[((0, 0.42, 2.38), (0.42, 0.09, 0.09), 0.04, 0)], vents=[], wing=None, stripe=None, lamps="hatch", tail_lamp="hatch", hatch=False),
    "traffic_hatch": dict(
        wheelbase=2.52, track=0.755, radius=0.31, length=4.0, width=1.8, tris=5200,
        top=[(-2.0, 0.93), (0.5, 0.96), (1.0, 0.93), (1.6, 0.84), (2.0, 0.70)],
        shoulder=[(-2.0, 0.92), (-1.26, 0.97), (0.3, 0.93), (1.26, 0.89), (2.0, 0.71)],
        half=[(-2.0, 0.81), (-1.26, 0.89), (0, 0.875), (1.26, 0.89), (2.0, 0.80)],
        roof=[(-1.98, 0.95), (-1.82, 1.2), (-1.5, 1.43), (-0.6, 1.50), (0.1, 1.48), (0.5, 1.35), (1.15, 0.92)],
        cabin=[(-1.98, 0.68), (-0.6, 0.76), (0.4, 0.755), (1.15, 0.66)],
        base=0.93, tumble=0.3, nose=0.2, tail=0.07, rake=0.06, floor=0.17, tuck=0.045, cuts=[((0, 0.42, 2.02), (0.38, 0.08, 0.09), 0.04, 0)], vents=[], wing=None, stripe=None, lamps="hatch", tail_lamp="hatch", hatch=True),
    "traffic_van": dict(
        wheelbase=3.2, track=0.80, radius=0.34, length=5.1, width=1.98, tris=4600,
        top=[(-2.55, 1.18), (1.3, 1.18), (1.7, 1.12), (2.2, 0.98), (2.55, 0.80)],
        shoulder=[(-2.55, 1.18), (1.3, 1.15), (1.8, 1.05), (2.55, 0.80)],
        half=[(-2.55, 0.945), (-1.6, 0.97), (1.6, 0.965), (2.55, 0.88)],
        roof=[(-2.53, 1.95), (-2.4, 2.08), (0.4, 2.12), (0.85, 2.03), (1.35, 1.62), (1.95, 1.05)],
        cabin=[(-2.53, 0.92), (0.5, 0.925), (1.3, 0.87), (1.95, 0.78)],
        base=1.15, tumble=0.09, nose=0.17, tail=0.02, rake=0.05, floor=0.2, tuck=0.03, cuts=[((0, 0.56, 2.56), (0.48, 0.09, 0.09), 0.04, 0)], vents=[], wing=None, stripe=None, lamps="van", tail_lamp="van", hatch=True, van=True),
}


class Body:
    def __init__(self, spec):
        self.s = spec
        for key in ("top", "shoulder", "half", "roof", "cabin"):
            setattr(self, key, curve(spec[key]))
        self.axles = (spec["wheelbase"] / 2, -spec["wheelbase"] / 2)

    def lower(self, x, y, z):
        s = self.s
        half = self.half(z)
        for za in self.axles:                                        # arches swell over the tyres
            half = half + 0.012 * bump(z - za, 0.38) * step(0.2, 0.55, y)
        waist = 0.60 if s["base"] < 1 else 0.75
        side = half - s["tuck"] * np.clip((waist - y) / 0.42, 0, 1.3) ** 2 - 0.10 * np.clip((y - waist) / 0.42, 0, 1.6) ** 2
        # A crease along the flank, and a scooped lower door.
        side = side + 0.012 * bump(y - (waist + 0.06 + 0.02 * z), 0.05) - 0.03 * bump(y - 0.40, 0.11) * step(1.0, 0.55, np.abs(z + 0.05))
        u = x / np.maximum(half, 0.1)
        lid = self.top(z) + (self.shoulder(z) - self.top(z)) * step(0.38, 0.86, u) - 0.035 * u ** 4
        d = smax(x - side, y - lid, 0.10)
        front = s["length"] / 2 - s["nose"] * u ** 2.6 - s["rake"] * np.clip(y - 0.42, -0.25, 0.6) - 0.35 * np.clip(0.30 - y, 0, 0.2)
        rear = -s["length"] / 2 + s["tail"] * u ** 3 + 0.12 * np.clip(0.5 - y, 0, 0.4) + (0.05 * np.clip(y - 0.7, 0, 1) if s["base"] < 1 else 0)
        d = smax(d, z - front, 0.085)
        d = smax(d, rear - z, 0.05)
        # The underside sweeps up at the back into the diffuser.
        floor = s["floor"] + 0.15 * step(-s["length"] / 2 + 0.62, -s["length"] / 2 + 0.02, z)
        return smax(d, floor - y, 0.03)

    def upper(self, x, y, z):
        s = self.s
        base = s["base"]
        side = self.cabin(z) - s["tumble"] * np.clip(y - base, -0.2, 2) - 0.06 * np.clip(y - base, 0, 2) ** 2
        lid = self.roof(z) - 0.055 * (x / 0.7) ** 2
        z0, z1 = s["roof"][0][0], s["roof"][-1][0]
        d = smax(x - side, (y - lid) * 0.86, 0.075 if not s.get("van") else 0.06)
        d = np.maximum(d, (base - 0.16) - y)              # it sits on the body, and ends inside it
        return np.maximum(d, np.maximum(z - max(z0, z1), min(z0, z1) - z))

    def __call__(self, p):
        s = self.s
        x, y, z = np.abs(p[..., 0]), p[..., 1], p[..., 2]
        d = smin(self.lower(x, y, z), self.upper(x, y, z), 0.03)
        if s.get("scoop"):
            d = smin(d, rbox(x, y, z, (0, 0.90, 1.28), (0.24, 0.075, 0.42), 0.05) + 0.02 * np.clip(1.6 - z, 0, 1), 0.05)
        if s.get("fin"):
            d = smin(d, rbox(x, y, z, (0, 0.88, -1.35), (0.016, 0.16, 0.72), 0.014), 0.03)
        if s.get("lip"):
            d = smin(d, rbox(x, y + 0.22 * (z + 2.3), z, (0, 0.975, -2.3), (0.80, 0.022, 0.12), 0.018), 0.03)
        for c, h, r, lean in s["cuts"]:
            zz = z - lean * (y - c[1])
            d = smax(d, -rbox(x, y, zz, c, h, r), 0.018)
        for za in self.axles:
            r = np.hypot(y - s["radius"], z - za)
            arch = smax(r - (s["radius"] + 0.05), (s["track"] - 0.20) - x, 0.02)
            d = smax(d, -arch, 0.012)
            # A rolled lip round the opening.
            d = d - 0.007 * bump(r - (s["radius"] + 0.075), 0.018) * step(s["track"], s["track"] + 0.08, x)
        # Door mirrors.
        mz = s["roof"][-1][0] - (0.42 if s["base"] < 1 else 0.5)
        my = s["base"] + (0.10 if not s.get("van") else 0.16)
        mx = float(self.half(V(mz))) + 0.02
        shell = np.sqrt(((x - mx) / 0.095) ** 2 + ((y - my) / 0.06) ** 2 + ((z - mz) / 0.075) ** 2)
        shell = smax((shell - 1) * 0.06, (mz - 0.035) - z, 0.01)
        a, b = V([mx - 0.24, my - 0.075, mz + 0.03]), V([mx - 0.04, my - 0.02, mz + 0.01])
        q = np.stack([x, y, z], -1) - a
        t = np.clip((q @ (b - a)) / ((b - a) @ (b - a)), 0, 1)
        d = np.minimum(d, smin(shell, np.linalg.norm(q - t[..., None] * (b - a), axis=-1) - 0.014, 0.02))
        return d

    def normal(self, p, e=0.004):
        n = np.stack([self(p + V(o) * e) - self(p - V(o) * e) for o in ((1, 0, 0), (0, 1, 0), (0, 0, 1))], -1)
        return n / np.maximum(np.linalg.norm(n, axis=-1, keepdims=True), 1e-9)


# ---------------------------------------------------------------------------------- the sheet
class Sheet:
    """One image with four views of the car. Channels: red = body colour, green = glass and
    lenses (mirror smooth), blue = shade of everything that is not body colour.
    A second image holds what glows: headlamps in green, tail lamps in red."""
    SIZE, SS = 2048, 2

    def __init__(self, spec):
        self.s = spec
        self.tall = max(y for _, y in spec["roof"]) + 0.12
        self.px = 2048 / max(spec["length"] + 0.16, 2.26 + 2 * self.tall)      # pixels a metre
        self.zc, self.xc = (spec["length"] + 0.16) / 2, 1.12
        self.paint = Image.new("RGB", (self.SIZE * self.SS,) * 2, (255, 0, 0))
        self.glow = Image.new("RGB", (self.SIZE, self.SIZE), 0)
        self.d, self.g = ImageDraw.Draw(self.paint), ImageDraw.Draw(self.glow)

    def at(self, view, a, b):
        """Pixel (in sheet pixels) of a point: side (z, y), top (z, x), front/rear (x, y)."""
        k, t = self.px, self.tall
        if view == "side":
            return ((a + self.zc) * k, (t - b) * k)
        if view == "top":
            return ((a + self.zc) * k, (t + self.xc - b) * k)
        off = 0 if view == "front" else 1.0
        u = (-a if view == "rear" else a) + self.xc
        if off:
            u += 2 * self.xc
        return (u * k * 0.9, (t + 2 * self.xc + (t - b)) * k * 1.0) if (4 * self.xc * k * 0.9 <= 2048) else (u * 2048 / (4 * self.xc), (t + 2 * self.xc + (t - b)) * k)

    def shape(self, view, pts, colour, glow=None, mirror=False, soft=0):
        for m in ((1, -1) if mirror else (1,)):
            q = [self.at(view, *((a, b * m) if view == "top" else (a * m, b) if view != "side" else (a, b))) for a, b in pts]
            if colour is not None:
                self.d.polygon([(u * self.SS, v * self.SS) for u, v in q], fill=colour)
            if glow is not None:
                self.g.polygon(q, fill=glow)

    def line(self, view, pts, width=0.007, colour=(0, 0, 10), mirror=False, smooth=True):
        if smooth and len(pts) > 2:
            t = np.linspace(0, 1, len(pts))
            f = PchipInterpolator(t, V(pts))
            pts = [tuple(v) for v in f(np.linspace(0, 1, 40))]
        for m in ((1, -1) if mirror else (1,)):
            q = [self.at(view, *((a, b * m) if view == "top" else (a * m, b) if view != "side" else (a, b))) for a, b in pts]
            self.d.line([(u * self.SS, v * self.SS) for u, v in q], fill=colour, width=max(2, round(width * self.px * self.SS)), joint="curve")

    def dot(self, view, a, b, r, colour, glow=None, mirror=False):
        for m in ((1, -1) if mirror else (1,)):
            u, v = self.at(view, *((a, b * m) if view == "top" else (a * m, b)))
            k = r * self.px
            if colour is not None:
                self.d.ellipse([(u - k) * self.SS, (v - k) * self.SS, (u + k) * self.SS, (v + k) * self.SS], fill=colour)
            if glow is not None:
                self.g.ellipse([u - k, v - k, u + k, v + k], fill=glow)

    def mesh(self, view, box, pitch=0.022):
        """A honeycomb-ish grille inside a box (a0, b0, a1, b1)."""
        a0, b0, a1, b1 = box
        self.shape(view, [(a0, b0), (a1, b0), (a1, b1), (a0, b1)], (0, 0, 8))
        for i in range(int((b1 - b0) / pitch) + 1):
            b = b0 + i * pitch
            self.line(view, [(a0, b), (a1, b)], 0.0045, (0, 0, 40), smooth=False)
        for i in range(int((a1 - a0) / (pitch * 1.6)) + 1):
            a = a0 + i * pitch * 1.6
            self.line(view, [(a, b0), (a, b1)], 0.0035, (0, 0, 32), smooth=False)

    def save(self, name):
        SHEETS.mkdir(parents=True, exist_ok=True)
        flat = self.paint.resize((self.SIZE, self.SIZE), Image.LANCZOS)
        flat.save(SHEETS / f"{name}.png", optimize=False, compress_level=9)
        self.glow.filter(ImageFilter.GaussianBlur(0.8)).resize((1024, 1024), Image.LANCZOS).save(SHEETS / f"{name}_glow.png", compress_level=9)


GLASS, FRIT, BLACK, TRIM, LENS = (0, 255, 6), (0, 200, 0), (0, 0, 6), (0, 0, 22), (0, 255, 30)


def inset(pts, d):
    """Shrinks a convex-ish outline toward its centre by about d metres."""
    c = np.mean(V(pts), 0)
    return [tuple(c + (V(p) - c) * (1 - d / max(np.linalg.norm(V(p) - c), 0.05))) for p in pts]


def rounded(pts, r=0.05, n=6):
    """Rounds the corners of an outline."""
    out = []
    m = len(pts)
    for i in range(m):
        p, a, b = V(pts[i], float), V(pts[i - 1], float), V(pts[(i + 1) % m], float)
        ra = min(r, np.linalg.norm(a - p) * 0.45)
        rb = min(r, np.linalg.norm(b - p) * 0.45)
        s, e = p + (a - p) / np.linalg.norm(a - p) * ra, p + (b - p) / np.linalg.norm(b - p) * rb
        for t in np.linspace(0, 1, n):
            out.append(tuple((1 - t) ** 2 * s + 2 * t * (1 - t) * p + t * t * e))
    return out


def paint_sheet(name, s, body):
    k = Sheet(s)
    L = s["length"] / 2
    van = s.get("van")
    roof, cabin = body.roof, body.cabin
    base = s["base"]
    # Where the cabin rises out of the bonnet and sinks into the tail.
    along = np.linspace(min(z for z, _ in s["roof"]), max(z for z, _ in s["roof"]), 400)
    out = along[roof(along) > body.top(along) + 0.012]
    zf, zr = float(out.max()), float(out.min())
    ridge = max(y for _, y in s["roof"])
    roof_front = max(z for z, y in s["roof"] if y > ridge - (0.06 if not van else 0.1))
    roof_rear = min(z for z, y in s["roof"] if y > ridge - (0.075 if not van else 0.06))
    drop = 0.075                                             # roof rail above the side glass
    low = base + 0.045

    # Livery first, so everything else sits on it. White is the shade channel at full.
    if s["stripe"] in ("twin", "thin"):
        wide = 0.24 if s["stripe"] == "twin" else 0.07
        for x0 in (0.07 if s["stripe"] == "twin" else 0.20,):
            for view, a0, a1 in (("top", -L - 0.1, L + 0.1),):
                k.shape(view, [(a0, x0), (a1, x0), (a1, x0 + wide), (a0, x0 + wide)], (0, 60, 225), mirror=True)
            for view in ("front", "rear"):
                k.shape(view, [(x0, 0), (x0 + wide, 0), (x0 + wide, 1.5), (x0, 1.5)], (0, 60, 225), mirror=True)
    if s["stripe"] == "spine":
        k.shape("top", [(-L - 0.1, 0), (-L - 0.1, 0.10), (0.2, 0.15), (L + 0.1, 0.05), (L + 0.1, 0)], (0, 60, 14), mirror=True)
        k.shape("side", [(-L, 0.30), (L * 0.2, 0.22), (L * 0.95, 0.30), (L * 0.95, 0.10), (-L, 0.10)], (0, 40, 14))
    if name == "car_apex_gp":
        k.shape("side", [(-L, 0.33), (-0.9, 0.20), (1.0, 0.20), (L, 0.33), (L, 0), (-L, 0)], (0, 40, 12))
        k.shape("top", [(roof_rear - 0.15, 0), (roof_front + 0.02, 0), (roof_front + 0.02, 0.62), (roof_rear - 0.15, 0.56)], (0, 120, 10), mirror=True)      # carbon roof
    if name == "car_vector_gp":
        k.shape("top", [(roof_rear - 0.35, 0), (roof_front + 0.05, 0), (roof_front + 0.05, 0.8), (roof_rear - 0.35, 0.8)], (0, 150, 8), mirror=True)        # black roof
        k.shape("side", [(-L, 0.27), (L, 0.27), (L, 0), (-L, 0)], (0, 20, 16))

    # Side glass: the outline of the cabin, set in from the roof and pillars.
    def top_edge(z):
        return float(roof(V(z))) - drop - (0.03 if van else 0)
    front_foot = zf - (0.20 if not van else 0.36)
    back_foot = zr + (0.30 if not s["hatch"] else 0.46)
    if van:
        back_foot = 0.25
    seen = [z for z in np.linspace(back_foot, front_foot, 200) if top_edge(z) > low + 0.016]
    if CLEAN and seen:
        back_foot, front_foot = max(back_foot, seen[0]), min(front_foot, seen[-1])
    zz = np.linspace(back_foot, front_foot, 26)
    upper = [(z, max(low + 0.006, top_edge(z))) for z in zz]
    dlo = [(back_foot, low)] + [p for p in upper if p[1] > low + 0.02] + [(front_foot, low)]
    # The daylight opening ends where the roof meets the waist.
    k.shape("side", dlo, FRIT)
    glass = inset(dlo, 0.022)
    k.shape("side", glass, GLASS)
    b_pillar = -0.32 if not van else 0.25
    if s["hatch"] and not van:
        k.shape("side", [(b_pillar - 0.03, low), (b_pillar + 0.03, low), (b_pillar + 0.0, ridge), (b_pillar - 0.06, ridge)], FRIT)
        k.shape("side", [(-1.10, low), (-1.06, low), (-1.14, ridge), (-1.18, ridge)], FRIT)
    elif not van:
        k.shape("side", [(b_pillar - 0.28, low), (b_pillar - 0.235, low), (b_pillar - 0.27, ridge), (b_pillar - 0.315, ridge)], FRIT)
    k.line("side", [(back_foot, low - 0.004), (front_foot, low - 0.004)], 0.010, (0, 120, 60), smooth=False)

    # Windscreen and rear window, seen from above, and from the front and back.
    wb = float(cabin(V(zf - 0.12))) - 0.06
    wt = max(0.2, float(cabin(V(roof_front))) - s["tumble"] * (ridge - base) - 0.075)
    screen = rounded([(zf - 0.02, 0), (zf - 0.05, wb * 0.7), (zf - 0.14, wb), (roof_front + 0.05, wt), (roof_front + 0.02, 0)], 0.04)
    k.shape("top", screen, FRIT, mirror=True)
    k.shape("top", [(z - 0.0, x) for z, x in inset(screen, 0.02)] + [(roof_front + 0.045, 0), (zf - 0.045, 0)], GLASS, mirror=True)
    for view in ("front",):
        y0, y1 = float(roof(V(zf - 0.1))) - 0.0, ridge - 0.05
        shape = rounded([(-wb, y0), (wb, y0), (wt, y1), (-wt, y1)], 0.06)
        k.shape(view, shape, FRIT)
        k.shape(view, inset(shape, 0.03), GLASS)
    if not van:
        bb = max(0.16, float(cabin(V(zr + 0.2))) - 0.07)
        bt = max(0.15, float(cabin(V(roof_rear))) - s["tumble"] * (ridge - base) - 0.085)
        back_low = zr + (0.10 if not s["hatch"] else 0.035)
        shape = rounded([(back_low, 0), (back_low, bb * 0.92), (back_low + 0.08, bb), (roof_rear - 0.05, bt), (roof_rear - 0.02, 0)], 0.04)
        if s.get("fin") or name == "car_apex_gp":            # engine cover: louvres instead of glass
            k.shape("top", shape, (0, 90, 8), mirror=True)
            for i in range(7):
                z = back_low + 0.06 + i * (roof_rear - back_low - 0.1) / 7
                w = np.interp(z, [back_low, roof_rear], [bb, bt]) * 0.86
                k.line("top", [(z, 0.03), (z + 0.03, w)], 0.022, (0, 0, 30), mirror=True, smooth=False)
        else:
            k.shape("top", shape, FRIT, mirror=True)
            k.shape("top", [(z, x) for z, x in inset(shape, 0.02)], GLASS, mirror=True)
        y0, y1 = float(roof(V(zr + 0.05))) + 0.06, ridge - 0.09
        if s["hatch"]:
            shape = rounded([(-bb, y0), (bb, y0), (bt, y1), (-bt, y1)], 0.06)
            k.shape("rear", shape, FRIT)
            k.shape("rear", inset(shape, 0.03), GLASS)
    else:
        for m in (1, -1):
            shape = rounded([(m * 0.06, 1.35), (m * 0.78, 1.35), (m * 0.74, 1.88), (m * 0.06, 1.88)], 0.05)
            k.shape("rear", shape, FRIT)
            k.shape("rear", inset(shape, 0.03), GLASS)
        k.line("rear", [(0, 0.35), (0, 2.02)], 0.008, smooth=False)
        k.line("side", [(-0.2, 0.42), (-0.2, 1.96)], 0.008, smooth=False)
        k.line("side", [(-1.35, 0.42), (-1.35, 1.96)], 0.008, smooth=False)
        k.line("side", [(-2.4, 1.25), (-0.2, 1.25)], 0.014, (0, 0, 40), smooth=False)

    # Shut lines.
    ax_f, ax_r = s["wheelbase"] / 2, -s["wheelbase"] / 2
    sill = 0.27
    dz0 = min(front_foot + 0.05, ax_f - s["radius"] - 0.13)
    dz1 = (b_pillar - (0.28 if not s["hatch"] else 0.0)) if not van else 0.22
    k.line("side", [(dz0 - 0.03, low), (dz0 + 0.02, 0.62), (dz0 - 0.03, sill)], 0.007)
    k.line("side", [(dz1, low), (dz1 + 0.02, 0.62), (dz1 + 0.05, sill)], 0.007)
    k.line("side", [(dz0 - 0.03, sill), (dz1 + 0.05, sill)], 0.007, smooth=False)
    if s["hatch"] and not van:
        k.line("side", [(-1.02, low), (-0.98, 0.62), (-0.90, sill)], 0.006)
    hy = low - 0.10
    k.shape("side", rounded([(dz1 + 0.07, hy), (dz1 + 0.25, hy + 0.004), (dz1 + 0.25, hy + 0.028), (dz1 + 0.07, hy + 0.024)], 0.012), (90, 40, 10))
    k.dot("side", ax_r + 0.02, low - 0.075 if not van else 1.0, 0.062, None)
    u, v = k.at("side", ax_r - 0.05, min(low - 0.06, s["radius"] * 2 + 0.17))
    r = 0.06 * k.px
    k.d.ellipse([(u - r) * k.SS, (v - r) * k.SS, (u + r) * k.SS, (v + r) * k.SS], outline=(0, 0, 10), width=round(0.006 * k.px * k.SS))
    hood_z = zf + 0.03
    hw = float(body.half(V(hood_z))) * 0.80
    nose_z = L - s["nose"] * 0.5 - 0.10
    k.line("top", [(hood_z, 0), (hood_z - 0.02, hw * 0.8), (hood_z + 0.12, hw), (nose_z - 0.25, hw * 0.93), (nose_z, hw * 0.6), (nose_z + 0.05, 0)], 0.007, mirror=True)
    if not s["hatch"]:
        tw = float(body.half(V(-L + 0.3))) * 0.74
        k.line("top", [(zr + 0.0, 0), (zr + 0.03, tw * 0.9), (-L + 0.12, tw), (-L + 0.04, 0)], 0.007, mirror=True)
    for x, z, hx, hz in s["vents"]:
        mir = x > 0
        shape = rounded([(z - hz, x - hx), (z + hz, x - hx * 0.8), (z + hz * 0.8, x + hx), (z - hz, x + hx)], 0.03)
        k.shape("top", shape, BLACK, mirror=mir)
        for i in range(4):
            q = z - hz + (i + 0.6) * hz / 2.1
            k.line("top", [(q, x - hx * 0.85), (q - 0.015, x + hx * 0.85)], 0.012, (0, 60, 45), mirror=mir, smooth=False)
    # Wipers and the black cowl under the windscreen.
    k.line("top", [(zf - 0.07, 0.02), (zf - 0.12, wb * 0.75)], 0.013, BLACK, smooth=False)
    k.line("top", [(zf - 0.06, -wb * 0.6), (zf - 0.12, 0.10)], 0.013, BLACK, smooth=False)

    # Everything below the bumpers and inside the arches is unpainted (see make_mesh); the
    # intakes get mesh, and the lamps light up.
    for c, h, r, lean in s["cuts"]:
        if abs(c[2]) > L - 0.45:
            x0, x1 = c[0] - h[0], c[0] + h[0]
            for m in ((1, -1) if c[0] > 0.01 else (1,)):
                a = sorted((x0 * m, x1 * m))
                k.mesh("front", (a[0], c[1] - h[1], a[1], c[1] + h[1]))
        else:
            k.shape("side", rounded([(c[2] - h[2] + lean * -h[1], c[1] - h[1]), (c[2] + h[2] + lean * -h[1], c[1] - h[1]), (c[2] + h[2] + lean * h[1], c[1] + h[1]), (c[2] - h[2] + lean * h[1], c[1] + h[1])], r), BLACK)

    f_half = float(body.half(V(L - 0.2)))
    white, soft_white = (0, 255, 0), (0, 150, 0)
    style = s["lamps"]

    def lamp(front, top=None, side=None, cells=(), drl=()):
        """A lens on the front, optionally wrapping onto the wing, with projector cells and a DRL."""
        for view, pts in (("front", front), ("top", top), ("side", side)):
            if pts:
                k.shape(view, rounded(pts, 0.03), LENS, mirror=view != "side")
        for view, a, b, r in cells:
            k.dot(view, a, b, r * 1.35, (0, 200, 70), mirror=True)
            k.dot(view, a, b, r, (0, 255, 200), white, mirror=True)
        for view, pts, w in drl:
            q = V(pts)
            n = V([[-(b - a)[1], (b - a)[0]] for a, b in zip(q[:-1], q[1:])])
            n = n / np.linalg.norm(n, axis=1, keepdims=True)
            n = np.vstack([n, n[-1:]])
            k.shape(view, [tuple(p) for p in q + n * w / 2] + [tuple(p) for p in (q - n * w / 2)[::-1]], (0, 255, 230), white, mirror=view != "side")

    if style == "blade":
        lamp([(0.48, 0.55), (0.90, 0.63), (0.90, 0.70), (0.52, 0.62)], [(1.72, 0.90), (1.55, 0.80), (1.98, 0.52), (2.12, 0.50), (2.02, 0.74)], None,
             [("top", 1.86, 0.66, 0.032), ("top", 1.77, 0.745, 0.028)], [("top", [(2.08, 0.53), (1.97, 0.72), (1.72, 0.865)], 0.018), ("front", [(0.50, 0.565), (0.88, 0.645)], 0.018)])
    elif style == "slits":
        lamp([(0.52, 0.42), (0.95, 0.52), (0.95, 0.60), (0.55, 0.50)], [(1.62, 0.93), (1.50, 0.86), (1.92, 0.58), (2.06, 0.58), (1.98, 0.80)], None, [("top", 1.80, 0.72, 0.026), ("top", 1.72, 0.78, 0.024), ("top", 1.88, 0.665, 0.026)],
             [("top", [(2.02, 0.60), (1.94, 0.79), (1.64, 0.905)], 0.014), ("front", [(0.54, 0.445), (0.93, 0.535)], 0.014)])
    elif style == "muscle":
        lamp([(0.60, 0.515), (0.895, 0.53), (0.895, 0.70), (0.60, 0.685)], None, [(2.18, 0.56), (2.42, 0.53), (2.42, 0.70), (2.24, 0.70)],
             [("front", 0.675, 0.60, 0.047), ("front", 0.80, 0.61, 0.047)], [("front", [(0.615, 0.53), (0.615, 0.67)], 0.013), ("front", [(0.88, 0.545), (0.88, 0.685)], 0.013)])
    elif style == "hatch":
        q = L
        top = float(body.top(V(L - 0.12)))
        lamp([(0.44, top - 0.115), (f_half + 0.05, top - 0.10), (f_half + 0.05, top + 0.02), (0.48, top - 0.02)], None, [(q - 0.62, top + 0.035), (q - 0.05, top - 0.09), (q + 0.05, top - 0.09), (q + 0.05, top + 0.02), (q - 0.35, top + 0.06)],
             [("front", 0.60, top - 0.055, 0.032), ("front", 0.71, top - 0.045, 0.030)], [("front", [(0.46, top - 0.108), (f_half, top - 0.09)], 0.015), ("side", [(q - 0.55, top + 0.03), (q - 0.2, top - 0.055), (q, top - 0.082)], 0.013)])
    elif style in ("round", "slant", "bar", "box"):               # the Unity game's extra cars: set by the height of the nose
        top = float(body.top(V(L - 0.12)))
        if style == "round":
            for x, r in ((0.72, 0.088), (0.50, 0.062)):
                k.dot("front", x, top - 0.13, r * 1.18, (0, 0, 190), mirror=True)
                k.dot("front", x, top - 0.13, r, LENS, mirror=True)
                k.dot("front", x, top - 0.13, r * 0.66, (0, 255, 200), white, mirror=True)
        elif style == "slant":
            lamp([(0.42, top - 0.135), (f_half + 0.05, top - 0.045), (f_half + 0.05, top + 0.05), (0.50, top - 0.055)], None, [(L - 0.75, top + 0.075), (L - 0.05, top - 0.05), (L + 0.05, top - 0.05), (L + 0.05, top + 0.04), (L - 0.4, top + 0.10)],
                 [("front", 0.60, top - 0.070, 0.028), ("front", 0.71, top - 0.040, 0.028)], [("front", [(0.44, top - 0.130), (0.58, top - 0.108), (f_half, top - 0.035)], 0.016)])
        elif style == "bar":
            lamp([(0.0, top - 0.10), (f_half + 0.05, top - 0.085), (f_half + 0.05, top - 0.02), (0.0, top - 0.045)], None, [(L - 0.5, top + 0.02), (L + 0.05, top - 0.08), (L + 0.05, top - 0.02), (L - 0.35, top + 0.05)],
                 [("front", 0.66, top - 0.056, 0.022), ("front", 0.75, top - 0.052, 0.022)], [("front", [(-0.02, top - 0.088), (f_half, top - 0.072)], 0.013)])
        else:
            lamp([(0.46, top - 0.20), (0.80, top - 0.19), (0.80, top - 0.06), (0.46, top - 0.06)], None, None, [("front", 0.555, top - 0.128, 0.046), ("front", 0.705, top - 0.125, 0.046)], [])
    else:
        lamp([(0.55, 0.68), (0.90, 0.70), (0.88, 0.90), (0.62, 0.86)], None, [(2.2, 0.72), (2.6, 0.70), (2.6, 0.88), (2.28, 0.94)], [("front", 0.72, 0.77, 0.05)], [("front", [(0.58, 0.69), (0.88, 0.71)], 0.016)])

    red, dull = (255, 0, 0), (110, 0, 0)
    tail = s["tail_lamp"]
    lens = (0, 235, 14)

    def rear_lamp(pts, side=None, lit=()):
        k.shape("rear", rounded(pts, 0.025), lens, mirror=True)
        if side:
            k.shape("side", rounded(side, 0.02), lens)
        for view, p in lit:
            k.shape(view, rounded(p, 0.01), (0, 255, 60), red, mirror=view != "side")

    if tail == "blade":
        rear_lamp([(0.0, 0.70), (0.86, 0.73), (0.88, 0.79), (0.0, 0.76)], [(-L - 0.05, 0.71), (-L + 0.26, 0.78), (-L + 0.22, 0.81), (-L - 0.05, 0.79)], [("rear", [(0.30, 0.722), (0.86, 0.745), (0.86, 0.765), (0.30, 0.742)]), ("side", [(-L - 0.05, 0.74), (-L + 0.22, 0.79), (-L + 0.2, 0.80), (-L - 0.05, 0.762)])])
    elif tail == "line":
        rear_lamp([(0.0, 0.62), (0.90, 0.645), (0.90, 0.69), (0.0, 0.66)], None, [("rear", [(0.0, 0.634), (0.89, 0.66), (0.89, 0.676), (0.0, 0.648)])])
    elif tail == "triple":
        rear_lamp([(0.32, 0.69), (0.88, 0.69), (0.88, 0.86), (0.32, 0.86)], None, [("rear", [(0.35 + i * 0.175, 0.71), (0.49 + i * 0.175, 0.71), (0.49 + i * 0.175, 0.84), (0.35 + i * 0.175, 0.84)]) for i in range(3)])
        k.shape("rear", [(-0.31, 0.70), (0.31, 0.70), (0.31, 0.85), (-0.31, 0.85)], BLACK)
    elif tail in ("rings", "strip", "blocks"):
        y = float(body.top(V(-L + 0.1))) - 0.15
        if tail == "rings":
            for x, r in ((0.74, 0.078), (0.53, 0.066)):
                k.dot("rear", x, y, r * 1.12, (0, 0, 20), mirror=True)
                k.dot("rear", x, y, r, lens, mirror=True)
                k.dot("rear", x, y, r * 0.78, (0, 255, 60), red, mirror=True)
                k.dot("rear", x, y, r * 0.40, lens, mirror=True)
        elif tail == "strip":
            rear_lamp([(0.0, y + 0.01), (0.93, y + 0.02), (0.93, y + 0.09), (0.0, y + 0.075)], [(-L - 0.05, y + 0.02), (-L + 0.32, y + 0.06), (-L + 0.28, y + 0.09), (-L - 0.05, y + 0.09)],
                      [("rear", [(0.0, y + 0.03), (0.92, y + 0.042), (0.92, y + 0.064), (0.0, y + 0.052)]), ("side", [(-L - 0.05, y + 0.042), (-L + 0.27, y + 0.068), (-L + 0.26, y + 0.08), (-L - 0.05, y + 0.064)])])
        else:
            rear_lamp([(0.44, y - 0.07), (0.86, y - 0.07), (0.86, y + 0.07), (0.44, y + 0.07)], None, [("rear", [(0.58, y - 0.055), (0.72, y - 0.055), (0.72, y + 0.055), (0.58, y + 0.055)]), ("rear", [(0.74, y - 0.055), (0.845, y - 0.055), (0.845, y + 0.055), (0.74, y + 0.055)])])
    elif tail == "van":
        rear_lamp([(0.82, 0.85), (0.96, 0.85), (0.94, 1.32), (0.82, 1.32)], [(-L - 0.05, 0.85), (-L + 0.1, 0.85), (-L + 0.1, 1.32), (-L - 0.05, 1.32)], [("rear", [(0.84, 0.88), (0.95, 0.88), (0.94, 1.08), (0.84, 1.08)])])
    else:
        y = float(body.top(V(-L + 0.1))) - 0.13
        rear_lamp([(0.40, y - 0.045), (0.90, y - 0.03), (0.90, y + 0.09), (0.46, y + 0.06)], [(-L - 0.05, y - 0.03), (-L + 0.30, y + 0.03), (-L + 0.26, y + 0.09), (-L - 0.05, y + 0.09)],
                  [("rear", [(0.43, y - 0.02), (0.89, y - 0.005), (0.89, y + 0.02), (0.45, y + 0.003)]), ("rear", [(0.62, y + 0.03), (0.89, y + 0.045), (0.89, y + 0.07), (0.64, y + 0.052)]), ("side", [(-L - 0.05, y), (-L + 0.25, y + 0.045), (-L + 0.24, y + 0.065), (-L - 0.05, y + 0.025)])])
    # The lower rear: a black diffuser panel, and mesh between the lamps of the mid-engined cars.
    py = 0.50 if not van else 0.62
    race = name.startswith("car_")
    if race:
        k.shape("rear", rounded([(-0.92, 0.0), (0.92, 0.0), (0.86, 0.36), (0.60, 0.43), (-0.60, 0.43), (-0.86, 0.36)], 0.05), (0, 60, 12))
        k.line("rear", [(-0.86, 0.36), (-0.60, 0.43), (0.60, 0.43), (0.86, 0.36)], 0.008, (0, 0, 60), smooth=False)
        for x in () if CLEAN else (0.70, 0.86):
            k.line("rear", [(x, 0.47), (x + 0.02, 0.60)], 0.02, (0, 0, 8), mirror=True, smooth=False)
        if name in ("car_apex_gp", "car_northstar_gp"):
            y = 0.55 if name == "car_northstar_gp" else 0.625
            k.mesh("rear", (-0.62, y, 0.62, y + 0.065))
            py = 0.36
    else:
        k.shape("rear", [(-0.95, 0.0), (0.95, 0.0), (0.92, 0.36), (-0.92, 0.36)], (0, 0, 24))
        k.shape("front", [(-0.95, 0.0), (0.95, 0.0), (0.92, 0.30), (-0.92, 0.30)], (0, 0, 24))
    k.shape("rear", rounded([(-0.27, py - 0.06), (0.27, py - 0.06), (0.27, py + 0.06), (-0.27, py + 0.06)], 0.012), (0, 0, 215))
    k.shape("rear", [(-0.255, py - 0.045), (0.255, py - 0.045), (0.255, py + 0.045), (-0.255, py + 0.045)], (0, 0, 235))
    face = next((f for f in ("/usr/share/fonts/truetype/liberation/LiberationSans-Bold.ttf", "/System/Library/Fonts/Supplemental/Arial Bold.ttf") if Path(f).exists()), None)
    if face:
        u, v = k.at("rear", 0, py)
        k.d.text((u * k.SS, v * k.SS), {"car_apex_gp": "TRL 01", "car_vector_gp": "TRL 24", "car_emberline_gp": "TRL 88", "car_northstar_gp": "TRL 5"}.get(name, "MRD 417"), font=ImageFont.truetype(face, int(0.085 * k.px * k.SS)), fill=(0, 0, 12), anchor="mm")
        number = {"car_apex_gp": "1", "car_vector_gp": "24", "car_emberline_gp": "88", "car_northstar_gp": "5"}.get(name)
        if number and not CLEAN:                                            # race number on the bonnet, read from the front
            size = int(0.40 * k.px * k.SS)
            tile = Image.new("L", (size * 2, size * 2), 0)
            ImageDraw.Draw(tile).text((size, size), number, font=ImageFont.truetype(face.replace("-Bold", "-BoldItalic"), int(size * 0.95)), fill=255, anchor="mm")
            tile = tile.rotate(90)
            u, v = k.at("top", (hood_z + nose_z) / 2 + 0.02, 0)
            if not s["vents"] or s["vents"][0][0] > 0.2:
                k.paint.paste((0, 60, 240) if s["stripe"] != "twin" else (0, 60, 10), (int(u * k.SS) - size, int(v * k.SS) - size), tile)
    k.save(name)
    return k


# ---------------------------------------------------------------------------------- meshes
def surface(name, colour, rough, metal, emit=None):
    m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    m.use_nodes = True
    b = m.node_tree.nodes["Principled BSDF"]
    b.inputs["Base Color"].default_value = (*colour, 1)
    b.inputs["Roughness"].default_value = rough
    b.inputs["Metallic"].default_value = metal
    return m


def to_blender(p):
    return Vector((p[0], -p[2], p[1]))


def body_mesh(name, s, field, sheet):
    step_size = 0.0125 if not s.get("van") else 0.018
    L, H = s["length"] / 2 + 0.06, sheet.tall
    low, high = V([-1.18, 0.04, -L]), V([1.18, H, L])
    axes = [np.arange(a, b, step_size) for a, b in zip(low, high)]
    grid = np.stack(np.meshgrid(*axes, indexing="ij"), -1).astype(np.float32)
    values = np.concatenate([field(part) for part in np.array_split(grid, 40)], 0)
    verts, faces, _, _ = marching_cubes(values, 0, spacing=(step_size,) * 3)
    verts = verts + low
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata([to_blender(v) for v in verts], [], faces[:, ::-1].tolist())
    node = bpy.data.objects.new(name, mesh)
    bpy.context.scene.collection.objects.link(node)
    bpy.context.view_layer.objects.active = node
    node.select_set(True)
    dec = node.modifiers.new("d", "DECIMATE")
    dec.ratio = s.get("tris", 17000) / len(faces)
    bpy.ops.object.modifier_apply(modifier="d")
    mesh = node.data
    p = V([(v.co.x, v.co.z, -v.co.y) for v in mesh.vertices])
    # Settle every corner exactly onto the surface, then take the true normal there.
    for _ in range(2):
        p = p - field.normal(p) * field(p)[:, None] * 0.9
    n = field.normal(p, 0.006)
    # Shade in the creases: how much room there is just off the surface.
    room = np.clip(field(p + n * 0.09) / 0.09, 0, 1) * 0.6 + np.clip(field(p + n * 0.25) / 0.25, 0, 1) * 0.4
    for v, q in zip(mesh.vertices, p):
        v.co = to_blender(q)
    mesh.update()
    if sum(f.normal.dot(to_blender(n[f.vertices[0]])) for f in mesh.polygons) < 0:
        mesh.flip_normals()
        mesh.update()
    uv = mesh.uv_layers.new(name="Sheet")
    ao = mesh.uv_layers.new(name="Shade")
    size = Sheet.SIZE
    mesh.materials.append(surface("CarBody", (0.8, 0.8, 0.8), 0.3, 0.4))
    mesh.materials.append(surface("Aero_Carbon", (0.012, 0.013, 0.015), 0.55, 0.2))
    for f in mesh.polygons:
        c = f.center
        q = V([c.x, c.z, -c.y])
        fn = f.normal
        m = V([fn.x, fn.z, -fn.y])
        r = [np.hypot(q[1] - s["radius"], q[2] - za) for za in field.axles]
        inside = min(r) < s["radius"] + 0.052 and abs(q[0]) > s["track"] - 0.24 and m[1] < 0.3 and abs(q[0]) < float(field.half(V(q[2]))) - 0.012
        f.use_smooth = True
        cut = any(float(rbox(np.abs(q[0]), q[1], q[2] - lean * (q[1] - c[1]), c, V(h) - (0, 0, 0), r)) < 0.004 and abs(m[2 if abs(c[2]) > s["length"] / 2 - 0.45 else 0]) < 0.93 for c, h, r, lean in s["cuts"])
        if inside or cut or (m[1] < -0.55 and q[1] < 0.45) or (q[1] < s["floor"] + 0.012 and m[1] < 0.2):
            f.material_index = 1
        if abs(m[2]) > 0.72 or (abs(m[2]) > 0.55 and abs(q[2]) > s["length"] / 2 - 0.3 and abs(m[1]) < 0.6):
            view = "front" if m[2] > 0 else "rear"
        elif m[1] > 0.56:
            view = "top"
        else:
            view = "side"
        for li in f.loop_indices:
            i = mesh.loops[li].vertex_index
            x, y, z = p[i]
            a, b = {"side": (z, y), "top": (z, x), "front": (x, y), "rear": (x, y)}[view]
            u, v = sheet.at(view, a, b)
            uv.data[li].uv = (u / size, 1 - v / size)
            ao.data[li].uv = (room[i], 1)
    mesh.normals_split_custom_set_from_vertices([to_blender(q) for q in n])
    print(name, len(mesh.polygons), "body triangles")
    return node


class Parts:
    """Hard-edged pieces: wing, splitter, skirts, diffuser, exhausts, driver-side details."""

    def __init__(self):
        self.bm = bmesh.new()
        self.mats = []

    def slot(self, m):
        if m not in self.mats:
            self.mats.append(m)
        return self.mats.index(m)

    def add(self, geom, material, smooth=False):
        i = self.slot(material)
        for f in {f for v in geom for f in v.link_faces}:
            f.material_index = i
            f.smooth = smooth

    def box(self, c, size, material, turn=0, bevel=0.008):
        m = Matrix.Translation(to_blender(c)) @ Matrix.Rotation(turn, 4, "X") @ Matrix.Diagonal((size[0], size[2], size[1], 1))
        geom = bmesh.ops.create_cube(self.bm, size=1, matrix=m)["verts"]
        self.add(geom, material)
        if bevel:
            edges = list({e for v in geom for e in v.link_edges})
            made = bmesh.ops.bevel(self.bm, geom=edges, offset=bevel, segments=1, affect="EDGES")
            for f in made["faces"]:
                f.material_index = self.slot(material)

    def tube(self, c, r, depth, material, inner=None):
        m = Matrix.Translation(to_blender(c)) @ Matrix.Rotation(math.pi / 2, 4, "X")
        self.add(bmesh.ops.create_cone(self.bm, cap_ends=False, segments=18, radius1=r, radius2=r, depth=depth, matrix=m)["verts"], material, True)
        self.add(bmesh.ops.create_circle(self.bm, cap_ends=True, segments=18, radius=r * 0.98, matrix=m)["verts"], inner or material)

    def plate(self, outline, y, thick, material):
        """A flat plan shape [(x, z)] mirrored across the car."""
        pts = outline + [(-x, z) for x, z in reversed(outline)]
        up = [self.bm.verts.new(to_blender((x, y + thick / 2, z))) for x, z in pts]
        down = [self.bm.verts.new(to_blender((x, y - thick / 2, z))) for x, z in pts]
        faces = [self.bm.faces.new(up), self.bm.faces.new(down[::-1])]
        for i in range(len(pts)):
            j = (i + 1) % len(pts)
            faces.append(self.bm.faces.new((up[i], down[i], down[j], up[j])))
        for f in faces:
            f.material_index = self.slot(material)

    def foil(self, z, y, half, chord, material, angle=0.12, thick=0.13):
        """An upside-down aerofoil across the car."""
        section = []
        for t in np.linspace(0, 1, 9):
            section.append((t, -thick * 0.9 * math.sin(math.pi * t ** 0.7)))
        for t in np.linspace(1, 0, 6)[1:-1]:
            section.append((t, thick * 0.12 * math.sin(math.pi * t)))
        rings = []
        for x in np.linspace(-half, half, 13):
            drop = 0.035 * (abs(x) / half) ** 2
            ring = []
            for t, h in section:
                zz, yy = (0.5 - t) * chord, h * chord * 0.55
                ring.append(self.bm.verts.new(to_blender((x, y - drop + yy * math.cos(angle) - zz * math.sin(angle), z + zz * math.cos(angle) + yy * math.sin(angle)))))
            rings.append(ring)
        slot = self.slot(material)
        for a, b in zip(rings[:-1], rings[1:]):
            for i in range(len(a)):
                j = (i + 1) % len(a)
                f = self.bm.faces.new((a[i], a[j], b[j], b[i]))
                f.material_index, f.smooth = slot, True
        for ring in (rings[0], rings[-1]):
            self.bm.faces.new(ring).material_index = slot

    def done(self, name):
        mesh = bpy.data.meshes.new(name)
        bmesh.ops.recalc_face_normals(self.bm, faces=self.bm.faces)
        self.bm.to_mesh(mesh)
        for m in self.mats:
            mesh.materials.append(m)
        node = bpy.data.objects.new(name, mesh)
        bpy.context.scene.collection.objects.link(node)
        print(name, len(mesh.polygons), "faces")
        return node


def dress(name, s, field):
    p = Parts()
    carbon = surface("Aero_Carbon", (0.012, 0.013, 0.015), 0.55, 0.2)
    chrome = surface("Chrome", (0.75, 0.75, 0.77), 0.18, 1.0)
    dark = surface("Trim_Black", (0.01, 0.01, 0.011), 0.6, 0.0)
    L, race = s["length"] / 2, name.startswith("car_")
    half = lambda z: float(field.half(V(z)))
    if race:
        lip = [(0.0, L + 0.045), (half(L) * 0.55, L + 0.02), (half(L - .1) * 0.92, L - s["nose"] * 0.62), (half(L - .3) + 0.01, L - s["nose"] - 0.14), (half(L - .3) + 0.01, L - s["nose"] - 0.28), (0.0, L - 0.5)]
        p.plate(lip, s["floor"] + 0.012, 0.018, carbon)
        z0, z1 = field.axles[0] - s["radius"] - 0.07, field.axles[1] + s["radius"] + 0.07
        for m in (1, -1):
            p.box((m * (half(0) - s["tuck"] * 0.8), s["floor"] + 0.025, (z0 + z1) / 2), (0.07, 0.035, z0 - z1), carbon)
            for i in range(3):
                p.box((m * (0.14 + i * 0.17), s["floor"] + 0.075, -L + 0.17), (0.014, 0.12, 0.34), carbon, 0, 0)
    r = 0.045 if race else 0.028
    for m in (1, -1):
        p.tube((m * (0.36 if race else 0.5), 0.33 if race else 0.24, -L + 0.035), r, 0.16, chrome, dark)
    w = s["wing"]
    if w and w.get("roof"):
        p.foil(w["z"], w["y"], w["half"], w["chord"], carbon, 0.10, 0.10)
    elif w:
        p.foil(w["z"], w["y"], w["half"], w["chord"], carbon)
        for m in (1, -1):
            p.box((m * w["half"], w["y"] - 0.045, w["z"]), (0.012, 0.17, w["chord"] * 1.08), carbon, 0, 0.003)
            deck = float(field.top(V(w["z"] + 0.12)))
            p.box((m * w["half"] * 0.52, (deck + w["y"]) / 2 - 0.02, w["z"] + 0.06), (0.014, w["y"] - deck + 0.03, 0.15), carbon, 0.22, 0.003)
    return p.done(name + "_Aero")


def build(name, s):
    path = MODELS / f"{name}.glb"
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=str(path))
    root = next(o for o in bpy.data.objects if o.parent is None and o.type in ("EMPTY", "MESH"))
    keep = set()
    for o in bpy.data.objects:
        if o.name.startswith("WheelPivot_") or (o.parent and o.parent.name.startswith("WheelPivot_")):
            keep.add(o)
    for o in [o for o in bpy.data.objects if o is not root and o not in keep]:
        bpy.data.objects.remove(o)
    field = Body(s)
    sheet = paint_sheet(name, s, field)
    for node in (body_mesh("Body", s, field, sheet), dress(name, s, field)):
        node.parent = root
        node.matrix_parent_inverse = root.matrix_world.inverted()
    bpy.ops.export_scene.gltf(filepath=str(path), export_format="GLB", export_yup=True, export_apply=False)
    print("wrote", path.name, path.stat().st_size // 1024, "KB")


if __name__ == "__main__":
    wanted = sys.argv[1:] or [*CARS, *TRAFFIC]
    for name in wanted:
        build(name, {**CARS, **TRAFFIC}[name])

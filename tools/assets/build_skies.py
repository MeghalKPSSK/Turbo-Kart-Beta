"""Derives the sunset, night and storm skies from the CC0 day sky photograph.

    python3 tools/assets/build_skies.py

The clouds are the real ones from public/sky/day_4k.jpg (Poly Haven, CC0): they are lifted off
the blue as a mask and relit over a new sky gradient. Each sky is written twice, like the
others: <name>_4k.jpg is what the player sees, <name>_1k.hdr lights the scene.
"""
from pathlib import Path

import cv2
import numpy as np

SKY = Path(__file__).resolve().parents[2] / "public" / "sky"


def smooth(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def ramp(t, stops):
    keys = [s[0] for s in stops]
    return np.stack([np.interp(t, keys, [s[1][c] for s in stops]) for c in range(3)], -1).astype(np.float32)


def write_hdr(path, rgb):
    peak = np.maximum(rgb.max(-1), 1e-9)
    exponent = np.ceil(np.log2(peak))
    scale = 256.0 / np.exp2(exponent)
    out = np.zeros(rgb.shape[:2] + (4,), np.uint8)
    out[..., :3] = np.clip(rgb * scale[..., None], 0, 255)
    out[..., 3] = np.clip(exponent + 128, 0, 255)
    with open(path, "wb") as f:
        f.write(b"#?RADIANCE\nFORMAT=32-bit_rle_rgbe\n\n-Y %d +X %d\n" % rgb.shape[:2])
        f.write(out.tobytes())


def tonemap(x):
    x = np.clip(x, 0, None)
    x = 1 - np.exp(-x * 1.15)
    return np.clip(x, 0, 1) ** (1 / 2.2)


day = cv2.cvtColor(cv2.imread(str(SKY / "day_4k.jpg")), cv2.COLOR_BGR2RGB).astype(np.float32) / 255
H, W = day.shape[:2]
r, g, b = day[..., 0], day[..., 1], day[..., 2]
lat = (0.5 - (np.arange(H) + 0.5) / H)[:, None] * np.pi
lon = ((np.arange(W) + 0.5) / W - 0.5)[None, :] * 2 * np.pi
elev = np.broadcast_to(np.sin(lat), (H, W)).astype(np.float32)
direction = np.stack([np.cos(lat) * np.cos(lon), np.broadcast_to(np.sin(lat), (H, W)), np.cos(lat) * np.sin(lon)], -1).astype(np.float32)
# Clouds are where the photograph is white rather than blue.
cloud = smooth(0.45, 0.9, r / np.maximum(b, 1e-3)) * smooth(0.25, 0.6, r)
light = smooth(0.3, 1.0, (r + g + b) / 3)
rng = np.random.default_rng(7)


def build(name, sun_az, sun_el, sky_stops, cloud_dark, cloud_lit, sun_colour, sun_power, glow, stars=0.0, cover=None, haze=(0.0, (0, 0, 0))):
    sun = np.array([np.cos(sun_el) * np.cos(sun_az), np.sin(sun_el), np.cos(sun_el) * np.sin(sun_az)], np.float32)
    facing = np.clip((direction * sun).sum(-1), -1, 1)
    up = np.clip(elev, 0, 1)
    sky = ramp(up, sky_stops)
    side = (facing * 0.5 + 0.5)[..., None]
    sky *= 0.62 + 0.55 * side                                     # brighter toward the sun
    sky += np.array(sun_colour, np.float32) * (glow * np.power(side, 14) + glow * 1.6 * np.power(side, 90)) * np.exp(-up * 3.2)[..., None]
    if stars:
        field = np.zeros((H, W), np.float32)
        n = 5200
        field[rng.integers(0, H // 2, n), rng.integers(0, W, n)] = rng.random(n) ** 3
        field = cv2.GaussianBlur(field, (0, 0), 0.75) * 5
        sky += (field * smooth(0.08, 0.4, up) * stars)[..., None]
    c = cloud if cover is None else cover
    warm = np.power(np.clip(side, 0, 1), 3)
    lit = np.array(cloud_dark, np.float32) * (1 - warm) + np.array(cloud_lit, np.float32) * warm
    body = lit * (0.35 + 0.9 * light[..., None])
    out = sky * (1 - c[..., None] * 0.92) + body * c[..., None] * 0.92
    h = np.exp(-np.abs(elev) * 9)[..., None] * haze[0]
    out = out * (1 - h) + np.array(haze[1], np.float32) * h
    # Below the horizon: a dim mirror of the sky, hidden by the ground and the haze.
    mirror = out[::-1].copy()
    mirror = cv2.GaussianBlur(mirror, (0, 0), 18) * 0.55
    below = smooth(0.0, -0.03, elev)[..., None]
    out = out * (1 - below) + mirror * below
    disc = smooth(0.99955, 0.9998, facing)[..., None] * (1 - c[..., None] * 0.7)
    seen = tonemap(out + disc * np.array(sun_colour, np.float32) * (6 if sun_power > 2 else 1.4 if sun_power else 0))
    seen += rng.normal(0, 0.5 / 255, seen.shape).astype(np.float32)          # dither: no banding
    cv2.imwrite(str(SKY / f"{name}_4k.jpg"), cv2.cvtColor((np.clip(seen, 0, 1) * 255).astype(np.uint8), cv2.COLOR_RGB2BGR), [cv2.IMWRITE_JPEG_QUALITY, 86])
    small = cv2.resize(out, (512, 256), interpolation=cv2.INTER_AREA)
    ds = cv2.resize(direction, (512, 256), interpolation=cv2.INTER_AREA)
    f = np.clip((ds * sun).sum(-1), -1, 1)
    small = small + (smooth(0.9975, 0.9995, f) * sun_power)[..., None] * np.array(sun_colour, np.float32)
    write_hdr(SKY / f"{name}_1k.hdr", small.astype(np.float32))
    print(name, small.mean(axis=(0, 1)))


# A low sun through broken cloud.
build("sunset", 0.35, 0.16,
      [(0.0, (1.15, 0.5, 0.2)), (0.07, (0.95, 0.44, 0.26)), (0.2, (0.5, 0.36, 0.38)), (0.45, (0.17, 0.23, 0.4)), (1.0, (0.06, 0.11, 0.25))],
      (0.3, 0.24, 0.32), (1.5, 0.66, 0.34), (1.0, 0.56, 0.24), 60, 1.5, haze=(0.35, (0.95, 0.5, 0.28)))
# City night: a deep blue sky with the glow of the streets along the horizon.
build("night", 2.2, 0.6,
      [(0.0, (0.15, 0.1, 0.085)), (0.06, (0.085, 0.07, 0.085)), (0.2, (0.03, 0.038, 0.07)), (0.5, (0.012, 0.018, 0.042)), (1.0, (0.006, 0.01, 0.026))],
      (0.035, 0.035, 0.05), (0.09, 0.095, 0.13), (0.6, 0.7, 1.0), 2.0, 0.03, stars=0.5, haze=(0.3, (0.16, 0.1, 0.08)))
# Storm: the whole sky is cloud, dark overhead with a pale band low down.
thick = cv2.GaussianBlur(np.roll(day.mean(-1), W // 5, 1), (0, 0), 26)
detail = cv2.GaussianBlur(day.mean(-1), (0, 0), 5)
lumps = np.clip(0.55 + (thick - thick.mean()) * 1.3 + (detail - thick) * 0.55, 0.2, 1.2)
light = lumps.astype(np.float32)
build("storm", -0.8, 0.7,
      [(0.0, (0.42, 0.46, 0.5)), (0.12, (0.25, 0.285, 0.33)), (0.5, (0.12, 0.14, 0.175)), (1.0, (0.08, 0.1, 0.13))],
      (0.15, 0.175, 0.215), (0.2, 0.225, 0.265), (0.8, 0.85, 0.9), 0.0, 0.05,
      cover=np.full((H, W), 0.8, np.float32) * smooth(-0.02, 0.16, elev), haze=(0.6, (0.4, 0.44, 0.48)))

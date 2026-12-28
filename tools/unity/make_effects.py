"""Textures for the effects pass: sea waves, road decals, and relief for the building fronts."""
from pathlib import Path
import numpy as np, cv2
R = Path(__file__).resolve().parents[2] / 'UnityGame/Assets/Game/Resources/Textures'; rng = np.random.default_rng(5)
def normal(h, k):                                  # height to an OpenGL normal map, wrapping round
    x = np.roll(h, -1, 1) - np.roll(h, 1, 1); y = np.roll(h, -1, 0) - np.roll(h, 1, 0); n = np.dstack([-x * k, y * k, np.ones_like(h)]); n /= np.linalg.norm(n, axis=2, keepdims=True); return ((n * .5 + .5) * 255).astype(np.uint8)[..., ::-1]
# waves: a sum of travelling swells, tileable
S = 512; yy, xx = np.mgrid[0:S, 0:S] / S * 2 * np.pi; h = np.zeros((S, S))
for _ in range(90): a = rng.normal(.5, .55); f = rng.integers(2, 26); u, v = int(round(f * np.cos(a))), int(round(f * np.sin(a))); h += np.sin(u * xx + v * yy + rng.uniform(0, 6.28)) / (f ** 1.15)
h = h - .25 * np.abs(h); cv2.imwrite(str(R / 'waves_nor_gl.png'), normal(h, 9))
# decals: four by two, dark on white, to be multiplied onto the road
C = 512; A = np.full((C * 2, C * 4), 1., np.float32)
def noise(s, o=4):
    out = np.zeros((C, C), np.float32); t = 0; a = 1
    for i in range(o): k = max(2, int(s / 2 ** i)); out += a * cv2.resize(rng.random((C // k + 3, C // k + 3)).astype(np.float32), (C, C), interpolation=cv2.INTER_CUBIC); t += a; a *= .55
    return out / t
y, x = np.mgrid[0:C, 0:C] / C * 2 - 1; r = np.hypot(x, y); edge = np.clip((1 - np.maximum(np.abs(x), np.abs(y))) * 6, 0, 1)
def cracks(n, wide):
    m = np.zeros((C, C), np.uint8)
    for _ in range(n):
        p = np.array([rng.uniform(60, C - 60), rng.uniform(60, C - 60)]); a = rng.uniform(0, 6.28); w = wide
        for _ in range(rng.integers(20, 60)):
            q = p + 13 * np.array([np.cos(a), np.sin(a)]); cv2.line(m, tuple(int(v * 8) for v in p), tuple(int(v * 8) for v in q), 255, max(1, int(w)), cv2.LINE_AA, 3); p = q; a += rng.normal(0, .5); w = max(1, w * .985)
            if not (20 < p[0] < C - 20 and 20 < p[1] < C - 20): break
    return cv2.GaussianBlur(m, (0, 0), .8).astype(np.float32) / 255
def put(i, dark): A[(i // 4) * C:(i // 4 + 1) * C, (i % 4) * C:(i % 4 + 1) * C] = 1 - np.clip(dark, 0, 1) * edge
put(0, cracks(7, 5) * .75); put(1, cracks(15, 3) * .7 + np.clip(noise(120) - .55, 0, 1) * .7)
put(2, np.clip((.75 - r + (noise(90) - .5) * .8) * 3, 0, 1) * (.45 + .2 * noise(30)))                                       # oil
sq = np.clip((.72 - np.maximum(np.abs(x), np.abs(y) * 1.4) + (noise(40) - .5) * .06) * 30, 0, 1); rim = np.clip(sq * (1 - np.clip((.69 - np.maximum(np.abs(x), np.abs(y) * 1.4)) * 30, 0, 1)), 0, 1); put(3, sq * (.3 + .12 * noise(6)) + rim * .45)      # a mended patch
tr = np.zeros((C, C), np.float32)
for c in (-.42, .42): tr += np.exp(-((x - c - .12 * np.sin(y * 1.7)) / .085) ** 4) * (.5 + .4 * noise(20)) * np.clip((1 - np.abs(y)) * 2.2, 0, 1)
put(4, tr * .8)                                                                                                             # tyre marks
hole = np.clip((.5 - r) * 60, 0, 1); grid = ((np.sin(x * 60) > .2) & (np.sin(y * 60) > .2)); put(5, hole * (.45 + .25 * grid) + np.exp(-((r - .5) / .02) ** 2) * .5 + np.exp(-((r - .6) / .12) ** 2) * .12)     # manhole
put(6, np.clip((noise(150, 5) - .5) * 3.2, 0, 1) * np.clip((1 - r) * 2, 0, 1) * .5); put(7, np.clip((.85 - np.abs(x) + (noise(60) - .5) * .5) * 3, 0, 1) * np.clip(noise(90) * 1.6 - .5, 0, 1) * .45)
cv2.imwrite(str(R / 'road_decals.png'), (A * 255).astype(np.uint8))
# building fronts: glass sits back in the wall, sills and bands stand out
for p in sorted(R.glob('f_*.png')):
    if any(k in p.stem for k in ('glow', '_h', 'nor')): continue
    im = cv2.imread(str(p), cv2.IMREAD_UNCHANGED); lum = cv2.cvtColor(im[..., :3], cv2.COLOR_BGR2GRAY).astype(np.float32) / 255; glass = (im[..., 3] > 150).astype(np.float32) if im.shape[2] == 4 else np.zeros_like(lum); k = im.shape[0] / 2048
    glass = cv2.morphologyEx(glass, cv2.MORPH_OPEN, np.ones((3, 3))); wall = 1 - cv2.GaussianBlur(glass, (0, 0), 1.1); fine = lum - cv2.GaussianBlur(lum, (0, 0), 6); hgt = np.clip(wall * .82 + fine * .5 * wall, 0, 1); print(p.stem, im.shape, 'glass', round(float(glass.mean()), 2))
    cv2.imwrite(str(R / f'{p.stem}_h.png'), (hgt * 255).astype(np.uint8)); cv2.imwrite(str(R / f'{p.stem}_nor_gl.png'), normal(cv2.GaussianBlur(hgt, (0, 0), .7), 2.2))

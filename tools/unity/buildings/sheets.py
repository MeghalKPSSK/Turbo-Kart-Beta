"""Corrugated sheet, clay roof tiles, roller shutter and painted boards: near white so one picture takes any colour, each with its bumps. All repeat without a seam."""
import numpy as np, pathlib; from PIL import Image; from scipy.ndimage import gaussian_filter, zoom
OUT = pathlib.Path(__file__).resolve().parents[3] / 'UnityGame/Assets/Game/Resources/Textures'; S = 1024; y, x = np.mgrid[0:S, 0:S] / S
def noise(f, seed, o=5, stretch=1):
    r = np.random.default_rng(seed); s = np.zeros((S, S))
    for i in range(o): a, b = f * 2 ** i, max(1, f * 2 ** i // stretch); k = np.pad(r.normal(0, 1, (b, a)), 3, mode='wrap'); z = zoom(k, (S / b, S / a), order=3, grid_mode=True, mode='grid-wrap'); q0, q1 = round(3 * S / b), round(3 * S / a); s += z[q0:q0 + S, q1:q1 + S] * .55 ** i
    return s / s.std()
def save(n, a, h, k): Image.fromarray(a.clip(0, 255).astype(np.uint8)).save(OUT / f'{n}_diff.jpg', quality=93); gx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) / 2; gy = (np.roll(h, -1, 0) - np.roll(h, 1, 0)) / 2; v = np.stack([-gx * k, gy * k, np.ones_like(h)], -1); v /= np.linalg.norm(v, axis=-1, keepdims=True); Image.fromarray(((v * .5 + .5) * 255).astype(np.uint8)).save(OUT / f'{n}_nor_gl.jpg', quality=95)
rgb = lambda g, c=(1, 1, 1): g[..., None] * np.array(c)
def weather(a, rust, k): r = np.clip(rust, 0, 1)[..., None] * k; return a * (1 - r) + np.array([128, 70, 38]) * (.7 + .25 * noise(40, 9, 3)[..., None]).clip(.3, 1.3) * r
# Corrugated: 12 ribs to the picture, sheets joined once across it, runs of rust from the joint and the bolts.
t = x * 12 % 1; rib = np.clip(np.sin(2 * np.pi * t) * 1.9, -1, 1) * .5 + .5; lap = np.exp(-((y - .5) / .006) ** 2); under = np.exp(-np.clip((y - .5) % 1, 0, 1) * 9); g = 205 * (.66 + .34 * gaussian_filter(rib, (0, 3), mode='wrap')) * (1 + .035 * noise(3, 1) + .05 * noise(24, 2, 3, 8)) * (1 - .45 * lap); bolt = np.zeros((S, S))
for i in range(0, 12, 2): bolt += np.exp(-(((x - (i + .25) / 12) * S / 5) ** 2 + ((y - .515) * S / 5) ** 2))
a = weather(rgb(g), (noise(16, 3, 4, 8) * .7 + noise(5, 4, 3) * .6 - 1.1) * 1.1 * (.3 + under) + under * .18, .75) * (1 - .35 * bolt[..., None]); save('corrugated', a, gaussian_filter(rib, 1.5, mode='wrap') * 9 + lap * 2 + bolt * 3, 1.0)
# Clay tiles: 8 across, 7 up, every row over the one below, no two the same red.
c, r = 8, 7; row = np.floor(y * r).astype(int); v = y * r % 1; u = x * c % 1; col = np.floor(x * c).astype(int); arch = np.sqrt(np.clip(1 - ((u - .5) / .5) ** 2, 0, 1)); tone = np.random.default_rng(4).uniform(.84, 1.08, (r, c))[row, col]; hue = np.random.default_rng(5).uniform(-1, 1, (r, c))[row, col]; lip = np.clip((v - .86) / .1, 0, 1); shade = (.45 + .55 * arch ** .7) * (1 - .62 * np.clip(1 - v / .12, 0, 1)); a = rgb(208 * tone * shade * (1 + .06 * noise(30, 6, 3)), (1, 1, 1)); a[..., 0] *= 1 + .02 * hue; a[..., 2] *= 1 - .04 * hue; m = np.clip(noise(5, 7) - .9, 0, 1)[..., None] * .5; a = a * (1 - m) + np.array([110, 120, 84]) * m; save('rooftile', a, (arch * 14 + v * 10) * (1 - lip * .1), .9)
# Roller shutter: 20 slats, a bar at the foot, scuffs low down.
t = y * 20 % 1; slat = np.sqrt(np.clip(1 - (t * 2 - 1) ** 2, 0, 1)); g = 200 * (.52 + .48 * slat) * (1 + .04 * noise(4, 11) + .05 * noise(40, 12, 3, 1)); a = weather(rgb(g), noise(10, 13, 4, 6) * .6 - .95, .6); save('shutter', a, slat * 8, 1.0)
# Painted boards, one above another.
t = y * 9 % 1; n = np.floor(y * 9).astype(int); tone = np.random.default_rng(8).uniform(.9, 1.05, 9)[n]; gap = np.clip(1 - np.minimum(t, 1 - t) / .035, 0, 1); g = 212 * tone * (1 - .7 * gap) * (1 + .05 * noise(2, 14, 5, 1) + .04 * zoom(np.random.default_rng(3).normal(0, 1, (256, 8)), (4, 128), order=1)); a = rgb(g, (1, .99, .97)); save('boards', a, (1 - gap) * 5 + t * 5, 1.0)

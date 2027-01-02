"""Bark, forest floor, rock, cut wood and the mud road, made to repeat without a seam, each with its bumps."""
import os, numpy as np; from PIL import Image; from scipy.ndimage import gaussian_filter, zoom
H = os.path.dirname(os.path.abspath(__file__)); OUT = H + '/../../../UnityGame/Assets/Game/Resources/Textures/'; A = np.asarray(Image.open(H + '/forest_ground.png').convert('RGB')).astype(float); h = A.shape[0] // 2; rng = np.random.default_rng(6)
def take(r, c, S): q = A[r * h + 6:r * h + h - 6, c * h + 6:c * h + h - 6]; return np.asarray(Image.fromarray(q.astype(np.uint8)).resize((S, S), 3)).astype(float)
def even(a, k=.9): S = a.shape[0]; return np.clip(a - k * (gaussian_filter(a, (S / 7, S / 7, 0), mode='reflect') - a.mean((0, 1))), 0, 255)
def tile(a, b=.22):
    """Each edge melts into the picture shifted half way, along a ragged line that follows what is lighter."""
    for ax in (0, 1):
        S = a.shape[ax]; r = np.roll(a, S // 2, ax); x = np.abs(np.arange(S) / (S - 1) * 2 - 1); x = x[:, None] if ax == 0 else x[None]; n = gaussian_filter(rng.normal(0, 1, a.shape[:2]), 9, mode='wrap'); n /= n.std(); m = np.clip((x - (1 - b) + n * .05) / .10 + .5, 0, 1); m = m[..., None]; a = a * (1 - m) + r * m
    return a
def bump(height, k): gy, gx = np.gradient(height); gx = (np.roll(height, -1, 1) - np.roll(height, 1, 1)) / 2; gy = (np.roll(height, -1, 0) - np.roll(height, 1, 0)) / 2; n = np.stack([-gx * k, gy * k, np.ones_like(height)], -1); n /= np.linalg.norm(n, axis=-1, keepdims=True); return Image.fromarray(((n * .5 + .5) * 255).round().astype(np.uint8))
lum = lambda a: a @ [.3, .59, .11] / 255
def save(n, a, height=None, k=5., alpha=None): Image.fromarray((a if alpha is None else np.dstack([a, alpha])).clip(0, 255).astype(np.uint8)).save(OUT + n + ('.png' if alpha is not None else '.jpg'), **({} if alpha is not None else dict(quality=92))); height is not None and bump(height, k).save(OUT + n + '_nor_gl.jpg', quality=93); print(n, a.shape)
for n, c in (('forest_bark_oak', 0), ('forest_bark_pine', 1)): a = tile(even(take(0, c, 1024))); save(n, a, gaussian_filter(lum(a), 1.2, mode='wrap') + .7 * gaussian_filter(lum(a), 5, mode='wrap'), 9)
floor = tile(even(take(1, 1, 1024))); save('forest_floor', floor, gaussian_filter(lum(floor), 1, mode='wrap'), 5)
S = 1024; y, x = np.mgrid[0:S, 0:S] / S
def noise(f, seed, o=5):
    r = np.random.default_rng(seed); s = np.zeros((S, S))
    for i in range(o): k = r.normal(0, 1, (f * 2 ** i, f * 2 ** i)); k = np.pad(k, 3, mode='wrap'); z = zoom(k, S / (f * 2 ** i), order=3, mode='grid-wrap', grid_mode=True); q = 3 * S // (f * 2 ** i); s += z[q:q + S, q:q + S] / 2 ** i
    return s / s.std()
n1 = noise(4, 1); rock = np.stack([118 + 16 * n1, 115 + 15 * n1, 108 + 14 * n1], -1) * (1 + .07 * noise(32, 2, 3)[..., None]); moss = np.clip(noise(3, 3) - .5, 0, 1)[..., None] * .7; rock = rock * (1 - moss) + np.array([72, 88, 40]) * moss * (1 + .2 * noise(64, 4, 2)[..., None]); save('forest_rock', rock, n1 * .05 + .02 * noise(24, 5, 4), 14)
r = np.hypot(x - .5, y - .5) * 2; ring = np.sin(r * 95 + noise(3, 7) * .9) * .5 + .5; wood = np.array([196, 158, 108]) * (.74 + .26 * ring[..., None]) * (1 - .25 * np.clip(r - .2, 0, 1)[..., None]); wood[r > .93] = (70, 52, 38); save('forest_wood', wood)
# The mud road: across the picture is across the road (8.6 m), up it is 8.6 m of its length. Drawn from small repeats so that a leaf is the size of a leaf; two of them, one turned, mixed so the repeat never shows.
S = 2048; y, x = np.mgrid[0:S, 0:S] / S
def small(c, n): q = tile(even(take(1, c, S // n), 1.)); return np.tile(q, (n, n, 1)), np.tile(np.rot90(q, 1, (0, 1)), (n, n, 1))
m1, m2 = small(0, 4); nn = noise(8, 11); nl = noise(3, 12, 3); k = np.clip(noise(4, 41, 3) * 1.6 + .5, 0, 1)[..., None]; mud = m1 * k + m2 * (1 - k); mud = mud.mean((0, 1)) + (mud - mud.mean((0, 1))) * .8; mud *= (1 + .10 * nl + .06 * noise(2, 43, 3))[..., None]; f1, f2 = small(1, 4); litter = f1 * k + f2 * (1 - k)
u = (x - .5) * 2; way = .03 * np.sin(2 * np.pi * y) + .012 * np.sin(6 * np.pi * y + 1); g = lambda c, w: np.exp(-((u - way - c) / w) ** 2); rut = np.clip(g(-.36, .105) + g(.36, .105), 0, 1); rut2 = g(-.20, .06) * .5 + g(.53, .06) * .6; lip = g(-.52, .05) + g(.52, .05) + g(-.21, .05) + g(.21, .05); hump = np.exp(-(u / .15) ** 2); edge = np.clip((np.abs(u - way) - .66) * 5, 0, 1)
tread = np.zeros((S, S))
for c, w in ((-.36, .085), (.36, .085), (-.21, .05), (.54, .05)): q = (u - way - c) / w; on = np.clip((1 - np.abs(q)) * 6, 0, 1); tread += on * (.5 + .5 * np.sign(np.sin(2 * np.pi * (y * 46 + np.abs(q) * 1.6)))) * np.clip(.8 + .5 * nl, 0, 1)
high = .55 * lum(mud) + .10 * nn - .95 * rut - .35 * rut2 + .40 * lip * (1 + .4 * nn) + .30 * hump + .22 * tread; wetness = np.clip(rut * 1.1 + rut2 * .5 + .35 * nl - .35 - .5 * hump, 0, 1); pool = np.clip((rut * 1.25 + .55 * noise(4, 21, 3) - 1.25) * 3.2, 0, 1); pool = gaussian_filter(pool, 4, mode='wrap'); dark = 1 - .42 * wetness - .18 * np.clip(-high + .2, 0, 1) - .10 * tread * (1 - pool)
a = mud * np.array([1.02, .95, .86]) * dark[..., None]
# Where no tyre goes: moss along the middle and the sides, and what has fallen on it.
quiet = np.clip(np.maximum(hump * 1.35, edge * 1.05) - .42 + .34 * nl + .12 * nn, 0, 1) * (1 - np.clip(rut * 1.6, 0, 1)); fallen = np.clip(quiet * 1.5 - .15 + .3 * noise(6, 51, 3), 0, 1)[..., None] * np.clip(quiet * 2, 0, 1)[..., None]; a = a * (1 - .85 * fallen) + litter * np.array([1.02, .96, .8]) * .85 * fallen
green = (np.clip(quiet * 1.9 - .30 + .30 * noise(10, 52, 4), 0, 1) * .78)[..., None]; fuzz = 1 + .22 * noise(128, 53, 3)[..., None]; a = a * (1 - green) + np.array([66, 74, 36]) * (.55 + lum(litter)[..., None] * 1.5) * fuzz * green; high = high + .10 * green[..., 0] * fuzz[..., 0]
a = a * (1 - .55 * pool[..., None]) + np.array([46, 40, 32]) * .55 * pool[..., None]; flat = high * (1 - pool) + high[pool > .6].mean() * pool
save('forest_mud', a, gaussian_filter(flat, 1.4, mode='wrap'), 22, alpha=(30 + 120 * wetness + 105 * pool).clip(0, 255))
# Sawn timber for the rails.
S = 512; yy = np.arange(S) / S; lines = zoom(np.pad(np.random.default_rng(5).normal(0, 1, (64, 4)), 3, mode='wrap'), (8, 128), order=3)[24:536, 384:896]; lines /= lines.std(); nn = noise(6, 31, 4); grain = lines * .6 + np.repeat(np.random.default_rng(6).normal(0, 1, (S, 1)), S, 1) * .35 + nn * .25; t = np.array([178, 142, 104]) * (1 + .11 * grain[..., None]); save('timber_diff', t, gaussian_filter(grain, .6, mode='wrap') * .05, 16); os.replace(OUT + 'timber_diff_nor_gl.jpg', OUT + 'timber_nor_gl.jpg')

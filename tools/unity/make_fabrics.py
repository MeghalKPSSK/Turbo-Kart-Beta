"""Cloth, leather and skin for the cabin and the people: normal maps, and denim's colour. All tile, all drawn here."""
import numpy as np; from pathlib import Path; from PIL import Image; from scipy.ndimage import gaussian_filter as G
OUT = Path(__file__).resolve().parents[2] / 'UnityGame/Assets/Game/Resources/Textures'; N = 512; g = np.random.default_rng(3); y, x = np.mgrid[0:N, 0:N] / N * 2 * np.pi
def nor(h, k): dx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) * k; dy = (np.roll(h, -1, 0) - np.roll(h, 1, 0)) * k; z = np.ones_like(h); l = np.sqrt(dx**2 + dy**2 + 1); return Image.fromarray((np.stack([-dx / l, dy / l, z / l], -1) * 127.5 + 127.5).astype(np.uint8))
def noise(s): n = G(g.standard_normal((N, N)), s, mode='wrap'); return (n - n.min()) / np.ptp(n)
# Leather: cells with creases between them.
p = g.random((900, 2)); q = np.concatenate([p + [i, j] for i in (-1, 0, 1) for j in (-1, 0, 1)]); from scipy.spatial import cKDTree; d, _ = cKDTree(q).query(np.stack(np.mgrid[0:N, 0:N], -1) / N, k=2); h = G(np.clip((d[..., 1] - d[..., 0]) * 60, 0, 1), 1, mode='wrap') + .3 * noise(6); nor(h, 2.2).save(OUT / 'leather_nor_gl.png')
# Sweatshirt: fine fleece rows. Rib: strong lengthways cords.
h = .5 + .5 * np.sin(y * 64) * (.6 + .4 * np.sin(x * 64 + np.pi * (np.floor(y / 2 / np.pi * 64) % 2))) + noise(1) * .8; nor(h, 1.1).save(OUT / 'knit_nor_gl.png')
# Denim: a diagonal twill, dark yarn over white.
t = np.sin((x + y) * 56 + noise(3) * 1.5); h = t * .5 + noise(.8) * .7; nor(h, .9).save(OUT / 'denim_nor_gl.png'); c = np.clip(.62 + .16 * t + .30 * (noise(1.0) - .5) + .35 * (noise(60) - .5) + .25 * (noise(18) - .5), 0, 1); Image.fromarray((np.stack([c * .92 + .04, c * .96 + .02, c], -1) * 255).astype(np.uint8)).save(OUT / 'denim_diff.png')
# Skin: pores and fine lines.
h = -G(noise(1.2), .6, mode='wrap') * 1.2 + noise(3) * .8 + .25 * np.sin(y * 26 + noise(12) * 9) ; nor(h, 1.6).save(OUT / 'skin_nor_gl.png'); r = noise(26) * .5 + noise(7) * .3 + noise(2) * .2; r = (r - r.mean()); Image.fromarray((np.clip(np.stack([.93 + r * .35, .90 + r * .7, .88 + r * .7], -1), 0, 1) * 255).astype(np.uint8)).save(OUT / 'skin_diff.png')
# Carbon weave.
u, v = np.mgrid[0:N, 0:N] // 32; w = ((u + v) % 4 < 2); f = np.where(w, np.sin(np.linspace(0, 32 * np.pi, N))[:, None] ** 2, np.sin(np.linspace(0, 32 * np.pi, N))[None] ** 2); f = f * .5 + .5; Image.fromarray((np.stack([(.30 + .42 * w * f + .14 * ~w * f)] * 3, -1) * 255).astype(np.uint8)).save(OUT / 'weave_diff.png'); nor(f * np.where(w, 1, .8), .8).save(OUT / 'weave_nor_gl.png')

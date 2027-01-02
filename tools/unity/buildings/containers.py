"""Eight shipping containers, side and door end each, with their ribs, rust and the names of companies that do not exist."""
from PIL import Image, ImageDraw, ImageFont, ImageFilter; import numpy as np, pathlib
R = pathlib.Path(__file__).resolve().parents[3] / 'UnityGame/Assets/Game/Resources'; f = lambda n, s: ImageFont.truetype(str(R / f'Fonts/{n}.ttf'), s); S = 2048; rng = np.random.default_rng(5); W, H, A = 1024, 512, 716
L = [('VLIFT', (22, 40, 88), (235, 238, 242)), ('HARBOUR LINE', (150, 32, 24), (245, 232, 214)), ('KESTREL', (196, 92, 18), (30, 22, 18)), ('BLUEFIN', (24, 104, 128), (240, 244, 240)), ('SUNDAR SHIPPING', (36, 92, 58), (238, 226, 176)), ('NAVE', (188, 186, 178), (190, 28, 60)), ('ORBIT', (210, 160, 24), (24, 26, 34)), ('REBEL FREIGHT', (74, 34, 110), (255, 214, 40))]
col = np.zeros((S, S, 3), np.float32); hi = np.zeros((S, S), np.float32)
def noise(h, w, k): a = rng.random((h // k + 3, w // k + 3)).astype(np.float32); return np.asarray(Image.fromarray(a).resize((w + k, h + k), 3))[:h, :w]
for i, (name, base, ink) in enumerate(L):
    x0, y0 = i % 2 * W, i // 2 * H; im = Image.new('RGB', (W, H), base); d = ImageDraw.Draw(im); size = 190
    while f('anton', size).getlength(name) * .62 > 560: size -= 4
    t = Image.new('L', (1600, 300)); ImageDraw.Draw(t).text((800, 150), name, font=f('anton', size), fill=255, anchor='mm'); b = t.getbbox(); t = t.crop(b); t = t.resize((int(t.width * .62), int(t.height * 1.02))); im.paste(Image.new('RGB', t.size, ink), (A // 2 - t.width // 2, 200 - t.height // 2), t)
    d.text((A - 30, 42), f'PVDU {rng.integers(100000, 999999)} {rng.integers(0, 9)}', font=f('special-elite', 26), fill=ink, anchor='rm'); d.rectangle([40, 400, 40 + 190, 412], fill=ink)
    d.text((A + 232, 60), f'PVDU', font=f('special-elite', 24), fill=ink, anchor='mm'); [d.text((A + 232, 92 + k * 22), f'{t_} {rng.integers(2000, 30480)} KG', font=f('special-elite', 15), fill=ink, anchor='mm') for k, t_ in enumerate(('MAX', 'TARE', 'NET'))]
    c = np.asarray(im, np.float32).copy(); h = np.zeros((H, W), np.float32); xs = np.arange(A); rib = np.clip(np.abs((xs / A * 30) % 1 - .5) * 6 - 1, -.5, .5); h[:, :A] = rib; h[:22] = .9; h[-26:] = .9; h[:, :14] = .9; h[:, A - 14:A] = .9
    h[:, A:] = 0; wide = W - A; mid = A + wide // 2; h[:, A:A + 16] = .9; h[:, -16:] = .9
    for k in range(5): y = 50 + k * 86; h[y:y + 50, A + 24:mid - 8] = .35; h[y:y + 50, mid + 8:-24] = .35
    h[:, mid - 3:mid + 3] = -1.2
    for bx in (A + 60, mid - 44, mid + 40, W - 64): h[20:-20, bx:bx + 9] = 1.5; c[20:-20, bx:bx + 9] = c[20:-20, bx:bx + 9] * .45 + 70; h[300:312, bx - 2:bx + 46] = 1.8; c[300:312, bx - 2:bx + 46] = 120
    n1, n2, n3 = noise(H, W, 70), noise(H, W, 9), noise(H, W, 24); streak = np.repeat(noise(8, W, 5)[:1], H, 0); edge = np.maximum(h > .85, 0) * .16; low = np.linspace(0, 1, H)[:, None] ** 3 * .22; top = np.exp(-np.linspace(0, 1, H)[:, None] * 5) * np.clip(streak - .62, 0, 1) * 1.6
    rust = np.clip((n1 * .45 + n2 * .35 + n3 * .3 + edge + low + top - .85) * 5, 0, 1)[..., None]; c *= (.80 + .28 * n1 + .1 * n3)[..., None]; c *= (1 - .22 * (h < -.3))[..., None]; c = c * (1 - rust) + np.stack([96 + 60 * n2, 46 + 34 * n2, 22 + 16 * n2], -1) * rust; c *= (1 - .25 * np.clip(streak - .6, 0, 1) * 2)[..., None]
    col[y0:y0 + H, x0:x0 + W] = c; hi[y0:y0 + H, x0:x0 + W] = h + n2 * .05 - rust[..., 0] * .12
hi = np.asarray(Image.fromarray(hi).filter(ImageFilter.GaussianBlur(1.2))) if False else hi; gx = np.gradient(hi, axis=1) * 1.6; gy = np.gradient(hi, axis=0) * 1.6; n = np.stack([-gx, gy, np.ones_like(gx)], -1); n /= np.linalg.norm(n, axis=-1, keepdims=True)
Image.fromarray(col.clip(0, 255).astype(np.uint8)).save(R / 'Textures/containers_diff.jpg', quality=92); Image.fromarray(((n * .5 + .5) * 255).astype(np.uint8)).save(R / 'Textures/containers_nor_gl.jpg', quality=93); Image.fromarray(col.clip(0, 255).astype(np.uint8)).resize((1000, 1000)).save('/tmp/cont.png')

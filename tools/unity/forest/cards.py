"""The grass cards: one sheet, four clumps across, four kinds down (young, plain, dry, trampled). Painted blade by blade; colour is a multiplier round one half, so the ground map still decides the green."""
import numpy as np; from PIL import Image, ImageDraw, ImageFilter
S, K = 256, 4; r = np.random.default_rng(11); sheet = Image.new('RGBA', (S * 4, S * 4), (128, 128, 96, 0))
kinds = [dict(n=70, h=(.45, .80), w=(5, 9), lean=.16, c=[(118, 150, 84), (140, 170, 96)], root=.45), dict(n=95, h=(.55, .97), w=(4, 8), lean=.24, c=[(112, 130, 86), (142, 150, 104)], root=.40), dict(n=80, h=(.55, .98), w=(3, 6), lean=.34, c=[(168, 150, 92), (196, 170, 112), (132, 132, 86)], root=.5), dict(n=85, h=(.18, .45), w=(4, 8), lean=.95, c=[(138, 130, 84), (158, 142, 96), (112, 118, 74)], root=.5)]
for row, k in enumerate(kinds):
    for col in range(4):
        im = Image.new('RGBA', (S * K, S * K), (0, 0, 0, 0)); d = ImageDraw.Draw(im); W = S * K
        for b in range(k['n']):
            x = W * (.5 + (r.random() - .5) * .78); tall = r.uniform(*k['h']) * W * (1 - .45 * abs(x / W - .5) * 2); w = r.uniform(*k['w']) * K * .55; lean = (r.normal() * k['lean'] + (x / W - .5) * .5) * tall; curl = r.normal() * .12 * tall; c = np.array(k['c'][r.integers(len(k['c']))], float) * r.uniform(.82, 1.15); n = 14; L, R, C = [], [], []
            for i in range(n + 1):
                t = i / n; px = x + lean * t * t + curl * np.sin(t * 3); py = W - 2 - tall * (t - .18 * t * t * (1 if k['lean'] < .5 else 1.6)); hw = w * (1 - t ** 1.7) * .5 + .4 * K * (1 - t); L.append((px - hw, py)); R.append((px + hw, py)); C.append(t)
            for i in range(n): t = C[i]; q = c * (k['root'] + (1.28 - k['root']) * t ** .8); d.polygon([L[i], R[i], R[i + 1], L[i + 1]], fill=tuple(int(v) for v in np.clip(q, 0, 255)) + (255,))
            if row == 2 and b % 7 == 0:      # seed heads
                for e in range(7): ex, ey = L[-1][0] + r.normal() * 1.3 * K, L[-1][1] + e * 2.2 * K; d.ellipse([ex - 1.6 * K, ey - 2.2 * K, ex + 1.6 * K, ey + 2.2 * K], fill=(205, 180, 120, 255))
        a = np.asarray(im.resize((S, S), 1)).astype(float); rgb, al = a[..., :3], a[..., 3:]; m = al[..., 0] > 200
        from scipy.ndimage import distance_transform_edt as edt; i = edt(~m, return_distances=False, return_indices=True); rgb = np.where(m[..., None], rgb, rgb[tuple(i)]); sheet.paste(Image.fromarray(np.dstack([rgb, al]).clip(0, 255).astype(np.uint8)), (col * S, row * S))
sheet.save('UnityGame/Assets/Game/Resources/Textures/grass_cards.png'); b = Image.new('RGB', sheet.size, (60, 70, 40)); b.paste(sheet, mask=sheet.split()[3]); b.save('/tmp/ns/cards.jpg')

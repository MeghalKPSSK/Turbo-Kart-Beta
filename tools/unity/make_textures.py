"""Paints the city's building fronts, shop fronts, signs and road markings for the Unity game.
   python3 tools/unity/make_textures.py"""
from pathlib import Path
import numpy as np, shutil, random
from PIL import Image, ImageDraw, ImageFilter, ImageFont, ImageEnhance
ROOT = Path(__file__).resolve().parents[2]; SRC = ROOT / 'public/textures'; OUT = ROOT / 'UnityGame/Assets/Game/Resources/Textures'; OUT.mkdir(parents=True, exist_ok=True)
for n in ['asphalt', 'pavement', 'concrete', 'grass', 'brick', 'plaster']:
    for m in ['diff', 'nor_gl']: shutil.copy(SRC / f'{n}_{m}.jpg', OUT / f'{n}_{m}.jpg')
for f in (SRC / 'cars').glob('*.png'): shutil.copy(f, OUT / f.name)
shutil.copy(ROOT / 'public/sky/sunset_4k.jpg', OUT / 'sky_sunset.jpg'); shutil.copy(ROOT / 'public/sky/night_4k.jpg', OUT / 'sky_night.jpg')
FONT = next(iter(Path('/usr/share/fonts').rglob('*Bold.ttf')))
WARM = [(255, 214, 150), (255, 226, 180), (255, 196, 120), (230, 238, 255), (255, 240, 214)]
def facade(name, wall, tint, seed, style, lit=.24, S=2048, N=8):
    """8 bays x 8 floors. Alpha of the colour sheet is smoothness, so glass shines and walls do not."""
    r = random.Random(seed); c = S // N; w = Image.open(SRC / f'{wall}_diff.jpg').convert('RGB').resize((c * 2, c * 2)) if wall else None
    im = Image.new('RGB', (S, S), tint)
    if w:
        for x in range(0, S, c * 2):
            for y in range(0, S, c * 2): im.paste(w, (x, y))
        im = Image.fromarray((np.asarray(im, np.float32) * np.array(tint) / 255).clip(0, 255).astype(np.uint8))
    sm = Image.new('L', (S, S), 40 if style != 'glass' else 150); em = Image.new('RGB', (S // 2, S // 2)); d, a, e = ImageDraw.Draw(im), ImageDraw.Draw(sm), ImageDraw.Draw(em)
    sh = Image.new('L', (S, S), 0); s = ImageDraw.Draw(sh)
    for row in range(N):
        y = row * c
        for col in range(N):
            x = col * c
            fx, fy, fw, fh = {'old': (.27, .18, .46, .62), 'flat': (.16, .2, .68, .52), 'office': (.05, .2, .9, .56), 'glass': (.025, .03, .95, .94)}[style]
            X, Y, W, H = int(x + c * fx), int(y + c * fy), int(c * fw), int(c * fh)
            if style != 'glass':
                fr = {'old': (214, 204, 186), 'flat': (52, 54, 58), 'office': (70, 74, 80)}[style]
                s.rectangle([X - 6, Y - 4, X + W + 16, Y + H + 22], fill=120)
                d.rectangle([X - 9, Y - 9, X + W + 9, Y + H + 9], fill=fr)
                if style == 'old': d.rectangle([X - 20, Y - 26, X + W + 20, Y - 9], fill=(196, 186, 168)); d.rectangle([X - 18, Y + H + 9, X + W + 18, Y + H + 21], fill=(222, 214, 198))
            on = r.random() < lit; top, bot = ((62, 78, 96), (22, 28, 36)) if style != 'glass' else ((74, 98, 118), (30, 42, 54))
            j = r.uniform(.8, 1.2)
            for k in range(0, H, 4):
                t = k / H; d.rectangle([X, Y + k, X + W, Y + k + 4], fill=tuple(int((p * (1 - t) + q * t) * j) for p, q in zip(top, bot)))
            if r.random() < .55 and style != 'glass': d.rectangle([X, Y, X + W, Y + int(H * r.uniform(.15, .6))], fill=r.choice([(196, 188, 172), (150, 146, 140), (118, 100, 82)]))
            if on:
                col_ = r.choice(WARM); k = r.uniform(.35, 1); e.rectangle([X // 2, Y // 2, (X + W) // 2, (Y + H) // 2], fill=tuple(int(v * k) for v in col_))
                if r.random() < .6: e.rectangle([X // 2, Y // 2, (X + W) // 2, (Y + int(H * r.uniform(.2, .5))) // 2], fill=tuple(int(v * k * .4) for v in col_))
                d.rectangle([X, Y, X + W, Y + H], fill=tuple(int(v * .55) for v in col_))
            a.rectangle([X, Y, X + W, Y + H], fill=236)
            bar = (24, 26, 30) if style != 'old' else (226, 220, 206); n = {'old': 2, 'flat': 2, 'office': 4, 'glass': 2}[style]
            for k in range(1, n): d.rectangle([X + W * k // n - 3, Y, X + W * k // n + 3, Y + H], fill=bar)
            if style in ('old', 'glass'): d.rectangle([X, Y + H // 2 - 3, X + W, Y + H // 2 + 3], fill=bar)
            if style in ('old', 'flat') and r.random() < .16:
                ax, ay = X + W // 2 - 34, Y + H - 34; s.rectangle([ax, ay, ax + 78, ay + 66], fill=150); d.rectangle([ax, ay, ax + 68, ay + 44], fill=(168, 168, 164)); [d.line([ax + 5, ay + q, ax + 63, ay + q], fill=(96, 96, 96), width=2) for q in range(6, 40, 6)]
        if style in ('old', 'office') : d.rectangle([0, y + c - 16, S, y + c - 6], fill=(206, 198, 182) if style == 'old' else (92, 96, 102)); s.rectangle([0, y + c - 6, S, y + c + 8], fill=110)
    sh = sh.filter(ImageFilter.GaussianBlur(7)); arr = np.asarray(im, np.float32); lay = np.asarray(sh, np.float32)[..., None] / 255
    glass = (np.asarray(sm) > 200)[..., None]; arr = np.where(glass, arr, arr * (1 - .75 * lay))
    rain = np.clip(np.random.default_rng(seed).normal(0, 1, (1, S // 8)), -1, 1).repeat(8, 1)[..., None]; arr *= 1 - .05 * np.abs(rain) * (1 - glass)
    Image.merge('RGBA', [*Image.fromarray(arr.clip(0, 255).astype(np.uint8)).split(), sm]).save(OUT / f'{name}.png'); em.save(OUT / f'{name}_glow.jpg', quality=88)
facade('f_brick', 'brick', (232, 214, 204), 1, 'old'); facade('f_brown', 'brick', (170, 142, 124), 2, 'flat'); facade('f_stone', 'plaster', (226, 214, 190), 3, 'old'); facade('f_plaster', 'plaster', (196, 174, 146), 4, 'flat')
facade('f_office', 'concrete', (178, 180, 182), 5, 'office', .3); facade('f_glass', None, (40, 48, 56), 6, 'glass', .2)
# Shop fronts: eight per sheet, 14 m wide in all for two storeys of street level each 4.6 m tall.
NAMES = ['RIVET & CO', 'NIGHTJAR BAR', 'HALO COFFEE', 'ORBIT PHONES', 'KESTREL TOOLS', 'VOLT ARCADE', 'SALT GRILL', 'ZENITH TYRES', 'NOVA DINER', 'QUILL BOOKS', 'EMBER PIZZA', 'FOUNDRY GYM', 'LARK LAUNDRY', 'PIXEL PAWN', 'COPPER JEWEL', 'DOCKSIDE FISH']
for sheet in range(2):
    r = random.Random(40 + sheet); W, H = 4096, 512; im = Image.new('RGB', (W, H), (60, 58, 56)); sm = Image.new('L', (W, H), 60); em = Image.new('RGB', (W, H)); d, a, e = ImageDraw.Draw(im), ImageDraw.Draw(sm), ImageDraw.Draw(em)
    for i in range(8):
        x = i * 512; wall = r.choice([(74, 60, 52), (48, 52, 58), (96, 90, 82), (40, 58, 54), (92, 44, 38), (120, 108, 88)]); d.rectangle([x, 0, x + 511, H], fill=wall); lit = r.random() < .75; glow = r.choice(WARM)
        for wx, ww in ((26, 288), (396, 90)):
            y0 = 168; inside = tuple(int(v * (.5 if lit else .12)) for v in glow); d.rectangle([x + wx - 8, y0 - 8, x + wx + ww + 8, 470], fill=(20, 20, 22)); d.rectangle([x + wx, y0, x + wx + ww, 462], fill=inside); a.rectangle([x + wx, y0, x + wx + ww, 462], fill=235)
            if lit: e.rectangle([x + wx, y0, x + wx + ww, 462], fill=tuple(int(v * .62) for v in glow))
            for k in range(5 if ww > 100 else 1):
                bx = x + wx + 14 + k * 54; bh = r.randint(50, 150); q = tuple(r.randint(20, 90) for _ in range(3)); d.rectangle([bx, 462 - bh, bx + 40, 462], fill=q); e.rectangle([bx, 462 - bh, bx + 40, 462], fill=tuple(v // 4 for v in q) if lit else (0, 0, 0))
            d.line([x + wx + ww // 2, y0, x + wx + ww // 2, 462], fill=(20, 20, 22), width=6)
        d.rectangle([x + 330, 150, x + 384, 490], fill=tuple(int(v * .6) for v in wall))
        sc = r.choice([(255, 90, 60), (90, 210, 255), (255, 200, 80), (255, 90, 190), (120, 255, 170), (240, 240, 240)]); bg = r.choice([(18, 18, 20), (30, 34, 44), (52, 20, 18)]); d.rectangle([x + 14, 44, x + 498, 132], fill=bg)
        t = NAMES[(sheet * 8 + i) % 16]; f = ImageFont.truetype(str(FONT), 58)
        while f.getlength(t) > 450: f = ImageFont.truetype(str(FONT), f.size - 3)
        for q in (d, e): q.text((x + 256, 88), t, fill=sc, font=f, anchor='mm')
        d.rectangle([x, 488, x + 511, H], fill=(46, 44, 42)); d.rectangle([x, 0, x + 511, 26], fill=(150, 144, 134)); d.rectangle([x + 505, 0, x + 511, H], fill=(28, 28, 28))
        if r.random() < .5:
            q = r.choice([(150, 36, 30), (30, 74, 60), (34, 52, 96)])
            for k in range(0, 484, 44): d.polygon([(x + 14 + k, 134), (x + 14 + k + 44, 134), (x + 14 + k + 44, 180), (x + 14 + k, 180)], fill=q if (k // 44) % 2 else (222, 214, 200)); e.rectangle([x + 14 + k, 134, x + 58 + k, 180], fill=(0, 0, 0))
    Image.merge('RGBA', [*im.split(), sm]).save(OUT / f'shops{sheet}.png'); em.save(OUT / f'shops{sheet}_glow.jpg', quality=88)
print(sorted(p.name for p in OUT.iterdir())[:8], sum(p.stat().st_size for p in OUT.iterdir()) // 1024, 'KB')

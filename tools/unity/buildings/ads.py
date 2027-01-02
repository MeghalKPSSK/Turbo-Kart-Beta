"""The city's big signs. Left half: four wide boards for the rooftops. Right half: sixteen tall ones that climb a corner. All invented: the names come from the game's own story and shops."""
from PIL import Image, ImageDraw, ImageFont, ImageFilter, ImageChops; import numpy as np, pathlib, random
ROOT = pathlib.Path(__file__).resolve().parents[3] / 'UnityGame/Assets/Game/Resources'; S = 2048; im = Image.new('RGB', (S, S), (12, 12, 14)); glow = Image.new('RGB', (S, S)); f = lambda n, s: ImageFont.truetype(str(ROOT / f'Fonts/{n}.ttf'), s); rng = random.Random(4)
def fit(n, t, wide, big): 
    while f(n, big).getlength(t) > wide: big -= 2
    return f(n, big)
def halftone(d, box, c, step=14):
    for y in range(box[1], box[3], step):
        for x in range(box[0] + (y // step % 2) * step // 2, box[2], step): r = step * .48 * (y - box[1]) / (box[3] - box[1]); d.ellipse([x - r, y - r, x + r, y + r], fill=c)
def car(d, x, y, k, c, lamp):
    p = [(0, 60), (8, 44), (70, 32), (120, 8), (190, 4), (250, 30), (300, 38), (306, 60)]; d.polygon([(x + a * k, y + b * k) for a, b in p], fill=c); d.polygon([(x + a * k, y + b * k) for a, b in [(92, 30), (126, 12), (186, 9), (226, 30)]], fill=(14, 16, 24)); d.line([(x + 20 * k, y + 46 * k), (x + 296 * k, y + 44 * k)], fill=tuple(min(255, v + 60) for v in c), width=max(2, int(3 * k)))
    for a in (58, 244): d.ellipse([x + (a - 24) * k, y + 38 * k, x + (a + 24) * k, y + 86 * k], fill=(8, 8, 9)); d.ellipse([x + (a - 14) * k, y + 48 * k, x + (a + 14) * k, y + 76 * k], fill=(150, 152, 160))
    d.polygon([(x + 2 * k, y + 50 * k), (x + 26 * k, y + 44 * k), (x + 24 * k, y + 50 * k)], fill=lamp)
W = [dict(bg=(255, 224, 20), ink=(14, 12, 16), big='NEVER LIFT', small='FRIDAY NIGHT / HARBOUR ROAD / BRING A FAST CAR', c=(110, 30, 200)), dict(bg=(226, 232, 238), ink=(12, 30, 70), big='VARDHAN MOTORS', small='the city moves with us', c=(20, 60, 140)), dict(bg=(240, 24, 110), ink=(255, 244, 220), big='ZENITH TYRES', small='GRIP IS A PERSONALITY', c=(20, 20, 24)), dict(bg=(10, 14, 30), ink=(90, 225, 255), big='MERIDIAN 750', small='low. loud. late for nothing.', c=(200, 205, 212))]
for i, a in enumerate(W):
    t = Image.new('RGB', (1024, 512), a['bg']); d = ImageDraw.Draw(t); dark = tuple(int(v * .82) for v in a['bg']); halftone(d, (0, 120, 1024, 512), dark, 18); d.polygon([(0, 512), (0, 430), (1024, 360), (1024, 512)], fill=tuple(int(v * .25) for v in a['bg'])); car(d, 330, 262, 2.1, a['c'], (255, 240, 180)); d.text((44, 24), a['big'], font=fit('anton', a['big'], 930, 190), fill=a['ink']); d.text((48, 462), a['small'], font=fit('permanent-marker', a['small'], 760, 40), fill=(255, 250, 235), anchor='lm')
    im.paste(t, (0, 2048 - 512 * (i + 1))); glow.paste(t.point(lambda v: int(v * .7)), (0, 2048 - 512 * (i + 1)))
T = ['NIGHTJAR', 'HOTEL SAFFRON', 'ARCADE', 'CHAI', 'NOODLES', 'KARAOKE', 'TYRES', '24 HOURS', 'CINEMA', 'DHABA', 'RECORDS', 'BOXING', 'PIZZA', 'GARAGE', 'PHARMACY', 'JEWELS']; C = [(255, 40, 120), (60, 200, 255), (255, 190, 40), (90, 255, 130), (190, 90, 255), (255, 80, 40)]
for i, w in enumerate(T):
    t = Image.new('RGB', (128, 1024), (16, 14, 20)); g = Image.new('RGB', (128, 1024)); c = C[(i * 5 + i // 6) % 6]; e = C[(i * 5 + 2 + i // 6) % 6]; solid = i % 3 == 0
    for q in (t, g):
        d = ImageDraw.Draw(q)
        if solid: d.rectangle([0, 0, 128, 1024], fill=tuple(int(v * (.55 if q is t else .35)) for v in c))
        d.rectangle([7, 7, 120, 1016], outline=e, width=5); n = len(w); step = min(118, 960 / n); y0 = 512 - step * n / 2
        for k, ch in enumerate(w): d.text((64, y0 + step * (k + .5)), ch, font=f('anton', int(min(96, step * .86))), fill=(255, 246, 230) if solid else c, anchor='mm')
    g = ImageChops.add(g, g.filter(ImageFilter.GaussianBlur(9)).point(lambda v: int(v * .6))); x = 1024 + (i % 8) * 128; y = 0 if i < 8 else 1024; im.paste(t, (x, y)); glow.paste(g, (x, y))
a = np.asarray(im, np.float32); n = np.random.default_rng(2).normal(0, 1, (S // 4, S // 4)); n = np.asarray(Image.fromarray(n.astype(np.float32)).resize((S, S), 3)); a *= (1 - .05 * np.clip(n, -1, 2))[..., None]; im = Image.fromarray(a.clip(0, 255).astype(np.uint8)); im.putalpha(Image.new('L', (S, S), 90)); im.save(ROOT / 'Textures/ads.png'); glow.save(ROOT / 'Textures/ads_glow.jpg', quality=90); im.convert('RGB').resize((1000, 1000)).save('/tmp/ads.png')

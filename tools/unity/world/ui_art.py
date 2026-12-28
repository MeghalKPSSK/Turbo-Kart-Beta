"""Torn paper, tape and stickers for the HUD, the menu and the map.   python3 tools/unity/world/ui_art.py
Icons: Tabler Icons (MIT, fonts/tabler-LICENSE.txt)."""
import math, random, shutil, sys
from pathlib import Path
import numpy as np
from PIL import Image, ImageChops, ImageDraw, ImageFilter, ImageFont
HERE = Path(__file__).parent; sys.argv = sys.argv[:1]; sys.path.insert(0, str(HERE.parent / 'intro')); import punk as p
OUT = HERE.parents[2] / 'UnityGame/Assets/Game/Resources/UI'; (OUT / 'icons').mkdir(parents=True, exist_ok=True); FONTS = OUT.parent / 'Fonts'; FONTS.mkdir(exist_ok=True)
for f in ('anton', 'permanent-marker', 'special-elite'): shutil.copy(HERE.parent / f'intro/fonts/{f}.ttf', FONTS / f'{f}.ttf')
INK, PAPER, ACID, PINK = (18, 16, 22), (238, 231, 214), (244, 236, 48), (255, 46, 128)
def save(im, n):   # paper is trimmed to its torn edge, so it can be stretched
    if n in ('panel', 'paper', 'pink', 'yellow', 'black', 'tape', 'tile'): im = im.crop(im.getchannel('A').point(lambda v: 255 * (v > 100)).getbbox())
    im.save(OUT / f'{n}.png')
save(p.torn(560, 360, INK, 7, 3), 'panel'); save(p.torn(560, 360, PAPER, 8, 9), 'paper'); save(p.torn(420, 84, PINK, 6, 5), 'pink'); save(p.torn(420, 84, ACID, 6, 12), 'yellow'); save(p.torn(420, 84, INK, 6, 21), 'black'); save(p.torn(150, 150, ACID, 7, 31), 'tile')
t = p.torn(300, 58, (226, 214, 170), 3, 14); a = np.asarray(t).astype(float).copy(); a[..., :3] *= (.93 + .07 * np.sin(np.arange(t.width) * .9))[None, :, None]; a[..., 3] *= .86; save(Image.fromarray(a.clip(0, 255).astype(np.uint8)), 'tape')
# The round window of the mini map: a torn hole in black card.
S = 700; r = random.Random(4); ring = lambda rad, j: [(S / 2 + (rad + r.uniform(-j, j)) * math.cos(i / 150 * 2 * math.pi), S / 2 + (rad + r.uniform(-j, j)) * math.sin(i / 150 * 2 * math.pi)) for i in range(150)]
def disc(rad, j): m = Image.new('L', (S * 2, S * 2)); ImageDraw.Draw(m).polygon([(x * 2, y * 2) for x, y in ring(rad, j)], fill=255); return m.resize((S, S), Image.LANCZOS)
hole = disc(286, 5); outer = disc(338, 7); g = p.noise(S, S, 3) * .5 + p.noise(S, S, 40) * .5; base = np.zeros((S, S, 3)) + INK; base *= (.8 + .5 * g)[..., None]; white = np.asarray(ImageChops.subtract(disc(300, 6), hole)) / 255.; edge = np.asarray(ImageChops.subtract(outer, disc(331, 7))) / 255.; k = np.clip(white + edge, 0, 1)[..., None]; base = base * (1 - k) + np.array((248, 244, 234)) * k
rim = Image.fromarray(base.clip(0, 255).astype(np.uint8)).convert('RGBA'); rim.putalpha(ImageChops.subtract(outer, hole)); save(rim, 'rim'); m = Image.new('RGBA', (S, S), (255, 255, 255, 0)); m.putalpha(hole); save(m, 'hole')
# A slanted bar with rough ends, for revs, nitro and stats.
b = Image.new('L', (160, 160)); ImageDraw.Draw(b).polygon([(52, 6), (150, 10), (108, 154), (10, 150)], fill=255); b = ImageChops.multiply(b.filter(ImageFilter.GaussianBlur(1)), Image.fromarray(((p.noise(160, 160, 4) > .13) * 255).astype(np.uint8))); q = Image.new('RGBA', b.size, (255, 255, 255, 0)); q.putalpha(b.filter(ImageFilter.GaussianBlur(.6))); save(q, 'bar')
w = Image.new('L', (900, 60)); d = ImageDraw.Draw(w); rr = random.Random(2)
for i in range(9): y = 12 + i * 4.5; d.line([(rr.uniform(4, 40), y + rr.uniform(-2, 2)), (rr.uniform(840, 896), y + rr.uniform(-2, 2))], fill=255, width=6)
w = ImageChops.multiply(w, Image.fromarray(((p.noise(900, 60, 4) > .22) * 255).astype(np.uint8))); q = Image.new('RGBA', w.size, (255, 255, 255, 0)); q.putalpha(w.filter(ImageFilter.GaussianBlur(.8))); save(q, 'stroke')
def arrow(name, col):
    B = 384; shape = [(192, 30), (330, 330), (192, 262), (54, 330)]; o = Image.new('L', (B, B)); dd = ImageDraw.Draw(o); dd.polygon(shape, fill=255); dd.line(shape + shape[:2], fill=255, width=44, joint='curve'); i = Image.new('L', (B, B)); ImageDraw.Draw(i).polygon(shape, fill=255); im = Image.new('RGBA', (B, B), (*INK, 0)); im.putalpha(o); im.paste(Image.new('RGBA', (B, B), (*col, 255)), (0, 0), i); im.resize((128, 128), Image.LANCZOS).save(OUT / f'{name}.png')
arrow('you', PINK)
FULL, LINE = HERE / 'fonts/tabler-icons-filled.ttf', HERE / 'fonts/tabler-icons.ttf'; W = (255, 255, 255)
ICONS = dict(street=(FULL, 0xf67a, ACID, INK), circuit=(FULL, 0xff03, (45, 211, 190), INK), drag=(FULL, 0xf707, (255, 138, 30), INK), offroad=(FULL, 0x1000a, (190, 130, 70), INK), boss=(FULL, 0x10462, PINK, INK), hospital=(FULL, 0x101ce, W, (222, 26, 36)), school=(FULL, 0x101cc, (88, 164, 255), INK),
    university=(LINE, 0xeff2, (150, 120, 255), INK), ground=(LINE, 0xee06, (90, 205, 100), INK), police=(FULL, 0xf69f, (40, 96, 235), W), fire=(LINE, 0xebe8, (226, 40, 32), W), garage=(FULL, 0x10442, W, INK), cars=(FULL, 0x1004c, W, INK), bikes=(FULL, 0x100f8, W, INK), fuel=(FULL, 0x100fa, (255, 200, 40), INK),
    mall=(FULL, 0xfc3f, (255, 150, 200), INK), safe=(FULL, 0x102b3, W, (20, 140, 70)), photo=(FULL, 0xfa37, (176, 92, 240), W), port=(LINE, 0xeb76, (60, 140, 170), W), pin=(FULL, 0xf680, PINK, W), ramp=(FULL, 0, ACID, INK))
for i, (name, (font, code, bg, fg)) in enumerate(ICONS.items()):
    B = 256; r = random.Random(40 + i); turn = r.uniform(-.12, .12); blob = lambda rad, j: [(B / 2 + rad * f * math.cos(a), B / 2 + rad * f * math.sin(a)) for a in np.linspace(0, 2 * math.pi, 40, endpoint=False) for f in [((abs(math.cos(a - turn)) ** 5 + abs(math.sin(a - turn)) ** 5) ** (-1 / 5)) * (1 + r.uniform(-j, j))]]
    im = Image.new('RGBA', (B, B), (0, 0, 0, 0)); sh = Image.new('L', (B, B)); ImageDraw.Draw(sh).polygon([(x + 5, y + 9) for x, y in blob(98, .02)], fill=150); im.paste(Image.new('RGBA', (B, B), (0, 0, 0, 255)), (0, 0), sh.filter(ImageFilter.GaussianBlur(4))); d = ImageDraw.Draw(im); d.polygon(blob(100, .025), fill=(*INK, 255)); d.polygon(blob(91, .02), fill=(250, 246, 236, 255)); d.polygon(blob(83, .02), fill=(*bg, 255))
    if name == 'hospital': d.rectangle([B / 2 - 17, B / 2 - 52, B / 2 + 17, B / 2 + 52], fill=(*fg, 255)); d.rectangle([B / 2 - 52, B / 2 - 17, B / 2 + 52, B / 2 + 17], fill=(*fg, 255))
    elif name == 'ramp': d.polygon([(60, 176), (120, 160), (164, 124), (192, 76), (192, 176)], fill=(*fg, 255))
    else: d.text((B / 2, B / 2), chr(code), font=ImageFont.truetype(str(font), 122), fill=(*fg, 255), anchor='mm', stroke_width=3 if font == LINE else 0, stroke_fill=(*fg, 255))
    im.resize((128, 128), Image.LANCZOS).save(OUT / 'icons' / f'{name}.png')
sheet = Image.new('RGB', (1400, 760), (84, 112, 90)); x = y = 10
for f in sorted((OUT / 'icons').glob('*.png')): i = Image.open(f); sheet.paste(i, (x, y), i); x += 136; (x, y) = (10, y + 136) if x > 1260 else (x, y)
for n, (x, y, k) in dict(panel=(10, 300, .5), paper=(330, 300, .5), pink=(650, 300, .7), yellow=(650, 380, .7), black=(650, 460, .7), tape=(650, 540, .8), tile=(1000, 300, .7), rim=(1000, 420, .45), bar=(1180, 300, .6), stroke=(10, 540, .6), you=(1320, 420, .5)).items(): i = Image.open(OUT / f'{n}.png'); i = i.resize((int(i.width * k), int(i.height * k))); sheet.paste(i, (x, y), i)
sheet.save('/tmp/map/ui.jpg', quality=90)

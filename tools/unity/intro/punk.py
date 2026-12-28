"""The studio intros in punk collage: Lunara Studios, then The Phoenix Dragon Games.
   python3 tools/unity/intro/punk.py OUTDIR [--still t,t,..]      Everything, music included, is made here."""
import sys, math, random, subprocess, wave, functools
from pathlib import Path
import numpy as np, cv2
from PIL import Image, ImageDraw, ImageFont, ImageFilter, ImageChops
HERE = Path(__file__).parent; W, H, FPS, STEP = 1920, 1080, 24, 12; SR = 48000; BEAT = 60 / 190; END = 35 * BEAT; CUT = 16 * BEAT
F = lambda n, s: ImageFont.truetype(str(HERE / 'fonts' / f'{n}.ttf'), s)
INK, PAPER, ACID, PINK, RED, ORANGE = (14, 13, 15), (236, 229, 212), (240, 236, 40), (255, 42, 120), (222, 30, 28), (255, 132, 20)
R = random.Random(77); NP = np.random.default_rng(5)
noise = lambda w, h, s: cv2.resize(NP.random((max(2, h // s), max(2, w // s))).astype(np.float32), (w, h), interpolation=cv2.INTER_CUBIC)
GRAIN = [NP.normal(0, 1, (H, W)).astype(np.float32) for _ in range(4)]

# ---------------------------------------------------------------------------------------------- cut-outs
def torn(w, h, col, rough=9, seed=0, print_=0):
    """A torn bit of paper with a white ripped edge, creases and copier dirt."""
    r = random.Random(seed); m = 26; pts = []
    for (x0, y0), (x1, y1) in zip([(0, 0), (w, 0), (w, h), (0, h)], [(w, 0), (w, h), (0, h), (0, 0)]):
        n = max(4, int(math.hypot(x1 - x0, y1 - y0) / 13)); pts += [(m + x0 + (x1 - x0) * i / n + r.uniform(-rough, rough) * .6, m + y0 + (y1 - y0) * i / n + r.uniform(-rough, rough) * .6) for i in range(n)]
    big = Image.new('L', (w + 2 * m, h + 2 * m)); ImageDraw.Draw(big).polygon(pts, fill=255); inner = Image.new('L', big.size); ImageDraw.Draw(inner).polygon([(x + (w / 2 + m - x) * .012 + r.uniform(-4, 4), y + (h / 2 + m - y) * .03 + r.uniform(-4, 4)) for x, y in pts], fill=255)
    g = noise(*big.size, 3) * .5 + noise(*big.size, 40) * .5; base = np.zeros((*g.shape, 3), np.float32) + (250, 246, 236); c = np.zeros_like(base) + col; k = np.asarray(inner)[..., None] / 255.; base = base * (1 - k) + c * k; base *= (.86 + .24 * g)[..., None]
    if print_: yy, xx = np.mgrid[0:g.shape[0], 0:g.shape[1]]; dots = ((np.sin((xx + yy) * .42) * np.sin((xx - yy) * .42)) > print_ - g * .5)[..., None] * k; base = base * (1 - .22 * dots)
    crease = Image.new('L', big.size, 0); d = ImageDraw.Draw(crease)
    for _ in range(3): a = (r.uniform(0, big.width), r.uniform(0, big.height)); d.line([a, (a[0] + r.uniform(-w, w), a[1] + r.uniform(-h, h))], fill=70, width=2)
    base *= 1 - np.asarray(crease)[..., None] / 255. * .5; return Image.merge('RGBA', [*Image.fromarray(base.clip(0, 255).astype(np.uint8)).split(), big])
def put(c, im, x, y, rot=0, sc=1, shadow=.6, lift=12):
    """Pastes a cut-out centred on x, y with the hard-edged shadow of something stuck on by hand."""
    if sc != 1: im = im.resize((max(1, int(im.width * sc)), max(1, int(im.height * sc))), Image.BILINEAR)
    if rot: im = im.rotate(rot, Image.BICUBIC, expand=True)
    x, y = int(x - im.width / 2), int(y - im.height / 2)
    if shadow: s = Image.new('RGBA', im.size, (0, 0, 0, 0)); s.putalpha(im.getchannel('A').filter(ImageFilter.BoxBlur(3)).point(lambda v: int(v * shadow))); c.paste(Image.new('RGB', im.size), (x + lift, y + lift), s.getchannel('A'))
    c.paste(im.convert('RGB'), (x, y), im.getchannel('A'))
def ransom(ch, seed, size=215):
    r = random.Random(seed); bg, fg = r.choice([(PAPER, INK), (INK, PAPER), (ACID, INK), (PINK, INK), (PAPER, RED), (RED, PAPER), (INK, ACID)]) if seed % 7 else (PINK, INK); f = F(r.choice(['anton', 'alfa-slab-one', 'bowlby-one', 'special-elite', 'stardos-stencil', 'rubik-wet-paint']), size); b = f.getbbox(ch); w, h = b[2] - b[0] + 56, b[3] - b[1] + 58
    im = torn(w, h, bg, 11, seed, .55 if r.random() < .6 else 0); t = Image.new('L', im.size); ImageDraw.Draw(t).text((26 + 28 - b[0], 26 + 28 - b[1]), ch, font=f, fill=255); worn = Image.fromarray(((noise(*im.size, 5) * .6 + noise(*im.size, 2) * .4 > .2) * 255).astype(np.uint8)); im.paste(Image.new('RGB', im.size, fg), (0, 0), ImageChops.multiply(t, worn)); return im
def strip(text, font, size, bg, fg, seed, pad=(46, 22), tape=False):
    f = F(font, size); b = f.getbbox(text); w, h = b[2] - b[0] + pad[0] * 2, b[3] - b[1] + pad[1] * 2; im = torn(w, h, bg, 4 if tape else 9, seed); t = Image.new('L', im.size); ImageDraw.Draw(t).text((26 + pad[0] - b[0], 26 + pad[1] - b[1]), text, font=f, fill=255); worn = Image.fromarray(((noise(*im.size, 3) > .16) * 255).astype(np.uint8)); im.paste(Image.new('RGB', im.size, fg), (0, 0), ImageChops.multiply(t, worn))
    if tape: a = np.asarray(im).copy(); a[..., :3] = (a[..., :3] * (.93 + .07 * np.sin(np.arange(im.width) * .9))[None, :, None]).astype(np.uint8); im = Image.fromarray(a)
    return im
def scrawl(text, size, col, seed, font='permanent-marker', rot=0):
    f = F(font, size); b = f.getbbox(text); im = Image.new('RGBA', (b[2] - b[0] + 40, b[3] - b[1] + 40), (*col, 0)); t = Image.new('L', im.size); ImageDraw.Draw(t).text((20 - b[0], 20 - b[1]), text, font=f, fill=255); t = ImageChops.multiply(t, Image.fromarray(((noise(*im.size, 3) > .12) * 255).astype(np.uint8))); im.putalpha(t); return im.rotate(rot, Image.BICUBIC, expand=True)

# ---------------------------------------------------------------------------------------------- walls
@functools.lru_cache(None)
def wall(kind):
    g = noise(W, H, 2) * .35 + noise(W, H, 60) * .4 + noise(W, H, 260) * .5
    if kind == 'black':
        a = np.zeros((H, W, 3), np.float32) + (22, 21, 30); a *= (.5 + g)[..., None]; im = Image.fromarray(a.clip(0, 255).astype(np.uint8)); d = ImageDraw.Draw(im, 'RGBA')
        for i in range(34):     # old flyers scraped off a club wall
            p = torn(R.randint(180, 420), R.randint(120, 360), (R.randint(34, 58),) * 3, 14, 300 + i); p.putalpha(p.getchannel('A').point(lambda v: v * 95 // 255)); p = p.rotate(R.uniform(-25, 25), expand=True); im.paste(p.convert('RGB'), (R.randint(-100, W), R.randint(-100, H)), p.getchannel('A'))
        for i in range(26): t = scrawl(R.choice(['NO GODS', 'LOUD', 'X X X', 'FASTER', '1 2 3 4', 'NO BRAKES', 'RUN', 'LIVE!', 'NOISE']), R.randint(30, 74), (92, 90, 100), 400 + i, R.choice(['permanent-marker', 'rock-salt']), R.uniform(-24, 24)); t.putalpha(t.getchannel('A').point(lambda v: v // 3)); im.paste(t.convert('RGB'), (R.randint(-40, W - 100), R.randint(0, H - 60)), t.getchannel('A'))
        return im
    a = np.zeros((H, W, 3), np.float32); yy, xx = np.mgrid[0:H, 0:W].astype(np.float32); ang = np.arctan2(yy - 470, xx - W / 2) + (g - .6) * .05; ray = (np.sin(ang * 11 + kind) > 0)[..., None]; a[:] = np.where(ray, np.array(RED, np.float32), np.array((150, 12, 20), np.float32)); d = np.hypot(xx - W / 2, yy - 470); size = np.clip((d - 330) / 900, 0, .95); cell = 15; dots = (np.hypot((xx + yy * .5) % cell - cell / 2, (yy - xx * .5) % cell - cell / 2) < size * cell * .74)[..., None]; a = np.where(dots, 12, a) * (.72 + .5 * g)[..., None]
    return Image.fromarray(a.clip(0, 255).astype(np.uint8))
@functools.lru_cache(None)
def moon():
    """The Lunara crescent as a stencil: where the paint lands, how early, and its mist and drips."""
    S = 700; m = np.zeros((S, S), np.float32); cv2.circle(m, (350, 330), 205, 1, -1, cv2.LINE_AA); cv2.circle(m, (258, 270), 196, 0, -1, cv2.LINE_AA); yy, xx = np.mgrid[0:S, 0:S].astype(np.float32); when = np.clip((yy - 120 + (xx - 350) * .1) / 440, 0, 1)
    edge = cv2.GaussianBlur(m, (0, 0), 1.2); mist = cv2.GaussianBlur(m, (0, 0), 34) ** 1.1; spots = (NP.random((S, S)) < mist * .5).astype(np.float32); spots = cv2.GaussianBlur(spots, (0, 0), .8) * 1.6; paint = np.clip(edge * (.82 + .3 * noise(S, S, 9)) + spots * .8 + mist * .28, 0, 1); return paint, when
DRIPS = [(R.randint(300, 540), R.uniform(.4, 1), R.randint(4, 8)) for _ in range(7)]
def spray(c, t, x, y):
    paint, when = moon(); k = np.clip((t - .25 * BEAT) / (3.4 * BEAT), 0, 1) * 1.15; a = paint * np.clip((k - when) / .1, 0, 1); a = a.copy(); mask = moon()[0]
    for dx, l, w in DRIPS:
        col = np.where(mask[:560, dx] > .75)[0]
        if len(col): y0 = col[-1] - 6; n = int(max(0, t - 2.6 * BEAT) * 170 * l); n = min(n, int(150 * l)); cv2.line(a, (dx, y0), (dx, min(699, y0 + n)), .95, w, cv2.LINE_AA) if n > 4 else None
    c.paste(Image.new('RGB', (700, 700), ACID), (int(x - 350), int(y - 330)), Image.fromarray((np.clip(a, 0, 1) * 255).astype(np.uint8)))
    if k < 1.12: yy = y - 210 + 440 * min(1, k) ; p = np.zeros((300, 300), np.float32); cv2.circle(p, (150, 150), 70, .55, -1); p = cv2.GaussianBlur(p, (0, 0), 30) + (NP.random((300, 300)) < .02) * .5; c.paste(Image.new('RGB', (300, 300), (250, 248, 150)), (int(x - 150 + math.sin(t * 31) * 120), int(yy - 150)), Image.fromarray((p.clip(0, 1) * 255).astype(np.uint8)))

# ---------------------------------------------------------------------------------------------- phoenix
@functools.lru_cache(None)
def phoenix():
    im = Image.open(HERE / 'pd.png').convert('RGBA'); a = np.asarray(im).astype(np.float32).copy(); mx, mn = a[..., :3].max(2), a[..., :3].min(2); a[..., 3] *= ~((mn > 200) & (mx - mn < 60)); al = cv2.GaussianBlur(cv2.morphologyEx(a[..., 3], cv2.MORPH_CLOSE, np.ones((3, 3))), (0, 0), .7); S = 1.18
    def cut(box, sc=S, border=11):
        x0, y0, x1, y1 = box; p = a[y0:y1, x0:x1, :3]; q = al[y0:y1, x0:x1]; size = (int((x1 - x0) * sc), int((y1 - y0) * sc)); p = cv2.resize(p, size, interpolation=cv2.INTER_CUBIC); q = cv2.resize(q, size, interpolation=cv2.INTER_CUBIC); b = border + 6; p = cv2.copyMakeBorder(p, b, b, b, b, cv2.BORDER_REPLICATE); q = cv2.copyMakeBorder(q, b, b, b, b, cv2.BORDER_CONSTANT)
        lum = p.mean(2) / 255; yy, xx = np.mgrid[0:p.shape[0], 0:p.shape[1]]; dot = np.hypot((xx + yy) % 9 - 4.5, (xx - yy) % 9 - 4.5) < np.clip((.52 - lum) * 13, 0, 6); post = np.floor(p / 42) * 42 * 1.18 + 16; post = np.where(dot[..., None], post * .28, post)      # photocopied: few tones and a dot screen
        k = (q > 128).astype(np.uint8); out = cv2.GaussianBlur(cv2.dilate(k, cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (border * 2 + 1,) * 2)) * 255, (0, 0), .9); m = (q / 255.)[..., None].clip(0, 1); rgb = post * m + np.array(PAPER) * (1 - m); return Image.fromarray(np.dstack([rgb, out]).clip(0, 255).astype(np.uint8), 'RGBA')
    top = cut((400, 80, 624, 200), 1.25, 9); al[:204, 392:640] = 0; return cut((190, 185, 850, 746)), top
@functools.lru_cache(None)
def letters(which): return [ransom(ch, 21 + i * 3 + (100 if which else 0), 225) for i, ch in enumerate('LUNARA')]
@functools.lru_cache(None)
def bits():
    return dict(studios=strip('STUDIOS', 'special-elite', 92, (196, 194, 186), INK, 51, tape=True), presents=scrawl('presents...', 104, PINK, 52, rot=5), the=strip('THE', 'stardos-stencil', 78, ACID, INK, 53), phoenix=strip('PHOENIX', 'anton', 178, INK, PAPER, 54, (50, 30)), dragon=strip('DRAGON', 'alfa-slab-one', 142, PAPER, RED, 55, (46, 32)), games=strip('G A M E S', 'special-elite', 84, PINK, INK, 56, tape=True))
def slam(t, at, big=2.4, dur=.13):
    """Size of something thrown at the wall: None before, large, then a small overshoot."""
    k = (t - at) / dur; return None if k < 0 else big + (1 - big) * min(1, k) ** .5 if k < 1 else 1 - .05 * math.exp(-(k - 1) * 1.4) * math.cos((k - 1) * 5)
KICK = [4, 8, 10, 12, 16, 20, 22, 24, 26, 28, 30]
def frame(t, n):
    q = int(t * STEP); r = random.Random(q); jig = lambda a: r.uniform(-a, a); hit = max([math.exp(-(t / BEAT - b) * 2.6) for b in KICK if t / BEAT >= b] + [0]); b = t / BEAT; B = bits()
    if b < 16.0:
        c = wall('black').copy(); d = ImageDraw.Draw(c)
        for i in range(16):      # hand-drawn stars, redrawn every other frame
            s = random.Random(900 + i); x, y, z = s.uniform(60, W - 60), s.uniform(40, 640), s.uniform(9, 26)
            if b > s.uniform(1, 5) and abs(x - W / 2) > 250:
                for k in range(3): an = k * math.pi / 3 + jig(.25); d.line([x - math.cos(an) * z, y - math.sin(an) * z, x + math.cos(an) * z, y + math.sin(an) * z], fill=PAPER if i % 3 else ACID, width=4)
        if b >= 4: k = min(1, (b - 4) * 3); pts = [(150 + (W - 300) * i / 40 * k, 740 + math.sin(i * .7) * 14 + (40 if s else -120) + random.Random(i * 7 + s + q % 2).uniform(-16, 16)) for s, rg in ((0, range(41)), (1, range(40, -1, -1))) for i in rg]; d.polygon(pts, fill=(255, 42, 120))
        spray(c, t, W / 2 + jig(1.5), 285 + jig(1.5)); L = letters(0); xs = [420, 636, 852, 1068, 1284, 1500]
        for i, im in enumerate(L):
            s = slam(t, (4 + i * .5) * BEAT)
            if s: put(c, im, xs[i] + jig(3), 706 + (-1) ** i * 15 + jig(3), random.Random(i + 60).uniform(-9, 9) + jig(1.3), s)
        s = slam(t, 8 * BEAT, 1.7)
        if s: put(c, B['studios'], 1010 + jig(2), 896 + jig(2), -3 + jig(.6), s)
        if b >= 10: im = B['presents']; k = min(1, (b - 10) / 1.3); im = im.crop((0, 0, int(im.width * k) + 1, im.height)); put(c, im, 1385 - (B['presents'].width - im.width) / 2 + jig(2), 1000 + jig(2), shadow=.9, lift=5)
        if b > 14.6:             # the wall is ripped away
            k = ((b - 14.6) / 1.4) ** 1.5; e = [(-40, -40)] + [(int(W * 1.16 * k + math.sin(i * 1.9) * 34 + random.Random(i).uniform(-26, 26) - i * 7), i * 36 - 20) for i in range(33)] + [(-40, H + 40)]; m = Image.new('L', (W, H)); ImageDraw.Draw(m).polygon(e, fill=255); w2 = Image.new('L', (W, H)); ImageDraw.Draw(w2).polygon([(x + 38 + random.Random(i + 50).randint(-10, 10) if 0 < i < len(e) - 1 else x, y) for i, (x, y) in enumerate(e)], fill=255); c.paste(PAPER, (0, 0), w2); c.paste(wall(q % 3), (0, 0), m)
    else:
        u = b - 16; c = wall(q % 3).copy(); d = ImageDraw.Draw(c); bird, crown = phoenix()
        for i in range(22):      # paper flames licking up from below, two drawings alternating
            s = random.Random(i * 5 + q % 3); x = i * 96 - 40; hgt = s.uniform(120, 330) * min(1, u / 1.5); d.polygon([(x - 80, H + 10), (x - 30 + s.uniform(-20, 20), H - hgt * .5), (x + s.uniform(-30, 30), H - hgt), (x + 40 + s.uniform(-20, 20), H - hgt * .45), (x + 90, H + 10)], fill=[ORANGE, ACID, INK][i % 3])
        s = slam(t, 16 * BEAT, 3.2, .16); s *= 1 + .05 * hit; bx, by = W / 2 + jig(3), 392 + jig(3); half = bird.width // 2; flap = math.sin(u * math.pi) * 5.5     # the wings beat once every two beats
        for side in (0, 1):
            wing = bird.crop((0, 0, half - 74, bird.height)) if side == 0 else bird.crop((half + 74, 0, bird.width, bird.height)); fr = Image.new('RGBA', bird.size, (*PAPER, 0)); fr.paste(wing, (0 if side == 0 else half + 74, 0)); fr = fr.rotate(-flap if side == 0 else flap, Image.BICUBIC, center=(half + (-74 if side == 0 else 74), bird.height * .5)); put(c, fr, bx, by, jig(.8), s, .55, 14)
        body = Image.new('RGBA', bird.size, (*PAPER, 0)); body.paste(bird.crop((half - 96, 0, half + 96, bird.height)), (half - 96, 0)); low = bird.crop((half - 190, int(bird.height * .55), half + 190, bird.height)); body.paste(low, (half - 190, int(bird.height * .55)), low.getchannel('A')); put(c, body, bx, by, 0, s, 0)
        if u >= 4: k = min(1, (u - 4) / .7); y = -120 + (88 + 120) * k ** 2 if k < 1 else 88 - abs(math.sin((u - 4.7) * 3)) * 26 * math.exp(-(u - 4.7) * 1.6); put(c, crown, bx + 6, y, 11 + (1 - k) * 200 + jig(1), 1)
        for key, at, x, y, rot in (('phoenix', 6, 585, 862, -4), ('dragon', 8, 1300, 866, 3), ('games', 10, 985, 1000, -2), ('the', 12, 330, 706, 8)):
            z = slam(t, (16 + at) * BEAT, 2.6)
            if z: put(c, B[key], x + jig(3), y + jig(3), rot + jig(.8), z)
        if u >= 14 and u < 14.35: c = ImageChops.invert(c)
    a = np.asarray(c).astype(np.float32)
    if hit > .05: dx, dy = jig(26) * hit, jig(20) * hit; z = 1 + .035 * hit; a = cv2.warpAffine(a, np.float32([[z, 0, W / 2 * (1 - z) + dx], [0, z, H / 2 * (1 - z) + dy]]), (W, H), borderMode=cv2.BORDER_REFLECT)
    s = int(2 + 9 * hit); a[..., 0] = np.roll(a[..., 0], s, 1); a[..., 2] = np.roll(a[..., 2], -s, 1); a += GRAIN[q % 4][..., None] * 9
    if q % 9 < 2: y = r.randint(0, H - 60); h = r.randint(8, 34); a[y:y + h] = np.roll(a[y:y + h], r.choice([-34, 28, 46]), 1)      # a badly fed copier
    fade = min(1, t / .12) * (1 if t < END - .28 else max(0, (END - t) / .06 if t > END - .06 else 1)); return (a * fade).clip(0, 255).astype(np.uint8)

# ---------------------------------------------------------------------------------------------- the noise
def track():
    n = int(END * SR); out = np.zeros((n, 2)); T = lambda d: np.arange(int(d * SR)) / SR; rng = np.random.default_rng(3); at = lambda b: int(b * BEAT * SR)
    def add(x, b, g=1, pan=0): i = at(b); x = x[:n - i]; out[i:i + len(x), 0] += x * g * (1 - max(0, pan)); out[i:i + len(x), 1] += x * g * (1 + min(0, pan))
    def fir(x, lo, hi, k=511): m = np.arange(k) - k // 2; h = (np.sinc(2 * hi / SR * m) * 2 * hi / SR - np.sinc(2 * lo / SR * m) * 2 * lo / SR) * np.hamming(k); return np.convolve(x, h, 'same')
    def chord(root, beats, det, mute=False):
        t = T(beats * BEAT + .03); x = sum(((t * f * (1 + det * .0017 * (i + 1)) + i * .3) % 1 * 2 - 1) * a for i, (f, a) in enumerate([(root, 1), (root * 1.4983, .8), (root * 2, .7), (root * 2.9966, .25)])); x += rng.normal(0, .5, len(t)) * np.exp(-t * 60); env = np.exp(-t * (13 if mute else 1.1)) * np.minimum(1, t * 900) * np.minimum(1, (t[-1] - t) * 90); x = np.tanh(fir(x * env, 95, 3200) * 7); return fir(x, 85, 4300) * (.4 + .6 * env)
    E, G, A, D, C = 82.41, 98, 110, 146.83 / 1, 130.81
    riff = [(4, E, 2), (6, G, 1.5), (7.5, A, .5), (8, E, 2), (10, D / 1, 1), (11, C, 1), (12, A, 1), (13, G, 1), (14, E, .5), (14.5, E, .5), (15, G, .5), (15.5, A, .5), (16, E, 2), (18, E, 1), (19, G, 1), (20, A, 2), (22, C, 1), (23, D, 1), (24, E, 2), (26, G, 1), (27, A, 1), (28, D, 1), (29, C, 1), (30, E, 5)]
    for b, f, l in riff:
        for pan, det in ((-.75, 1), (.75, -1.4)): add(chord(f, l, det), b, .3, pan)
        t = T(l * BEAT); add(np.tanh(np.sin(2 * np.pi * f / 2 * t) * 1.5 + ((t * f / 2) % 1 * 2 - 1) * .7) * np.exp(-t * .8) * np.minimum(1, (t[-1] - t) * 80), b, .3)
    def kick(b): t = T(.26); add(np.tanh(np.sin(2 * np.pi * (48 * t + 90 / 28 * (1 - np.exp(-t * 28)))) * 2.2) * np.exp(-t * 13) + rng.normal(0, .4, len(t)) * np.exp(-t * 260), b, .75)
    def snare(b, g=1): t = T(.24); add(np.tanh((fir(rng.normal(0, 1, len(t)), 900, 9000, 201) * 2.4 * np.exp(-t * 19) + np.sin(2 * np.pi * 196 * t) * np.exp(-t * 26)) * 1.5), b, .5 * g)
    def hat(b, g=.13): t = T(.07); add(fir(rng.normal(0, 1, len(t)), 6500, 15000, 151) * np.exp(-t * 55), b, g * 3, .35)
    def crash(b): t = T(1.9); add(fir(rng.normal(0, 1, len(t)), 3500, 14000, 151) * np.exp(-t * 2.6), b, .42, -.3)
    for b in range(4): t = T(.05); add(np.sin(2 * np.pi * 2300 * t) * np.exp(-t * 90), b, .5)                  # one, two, three, four
    b = 4.
    while b < 30:
        if not 14 <= b < 16: kick(b); snare(b + .5); hat(b); hat(b + .5)
        b += 1
    for i in range(8): snare(14 + i * .25, .6 + i * .06)
    for b in (4, 8, 12, 16, 20, 24, 28, 30): crash(b)
    kick(30); snare(30)
    t = T(3.4 * BEAT); add(fir(rng.normal(0, 1, len(t)), 2500, 12000, 151) * (.55 + .45 * np.sin(t * 31)) * np.minimum(1, t * 20) * np.minimum(1, (t[-1] - t) * 14), .3, .2)       # the spray can
    for i in range(5): u = T(.03); add(np.sin(2 * np.pi * 3400 * u) * np.exp(-u * 160), .02 + i * .07, .2, .4)
    t = T(1.4 * BEAT); add(fir(rng.normal(0, 1, len(t)), 800, 7000, 151) * (rng.random(len(t) // 400 + 1).repeat(400)[:len(t)] ** 2) * (t / t[-1]), 14.6, .9)      # paper tearing
    t = T(5 * BEAT); add(np.tanh(np.sin(2 * np.pi * (988 + 6 * np.sin(t * 34)) * t) * 1.2) * np.clip(t * 1.1, 0, 1) ** 2, 30, .12)      # feedback
    t = T(END); out += (np.sin(2 * np.pi * 100 * t) * .012 + rng.normal(0, .004, len(t)))[:n, None]; out = np.tanh(out * 1.05); cutoff = int(.05 * SR); out[-cutoff:] *= np.linspace(1, 0, cutoff)[:, None]; return (out / np.abs(out).max() * .92 * 32767).astype(np.int16)
if __name__ == '__main__':
    out = Path(sys.argv[1]); out.mkdir(parents=True, exist_ok=True)
    if len(sys.argv) > 2:
        for t in sys.argv[3].split(','): Image.fromarray(frame(float(t) * BEAT, 0)).resize((960, 540)).save(out / f's{t}.jpg', quality=88)
        sys.exit()
    w = wave.open(str(out / 'a.wav'), 'wb'); w.setnchannels(2); w.setsampwidth(2); w.setframerate(SR); w.writeframes(track().tobytes()); w.close()
    p = subprocess.Popen(['ffmpeg', '-y', '-loglevel', 'error', '-f', 'rawvideo', '-pix_fmt', 'rgb24', '-s', f'{W}x{H}', '-r', str(STEP), '-i', '-', '-i', str(out / 'a.wav'), '-r', str(FPS), '-c:v', 'libx264', '-preset', 'medium', '-crf', '26', '-pix_fmt', 'yuv420p', '-af', 'volume=-1.5dB', '-c:a', 'aac', '-b:a', '192k', '-shortest', '-movflags', '+faststart', str(out / 'studio-intros-punk.mp4')], stdin=subprocess.PIPE)
    for i in range(int(END * STEP)): p.stdin.write(frame(i / STEP, i).tobytes())
    p.stdin.close(); p.wait(); print('done')

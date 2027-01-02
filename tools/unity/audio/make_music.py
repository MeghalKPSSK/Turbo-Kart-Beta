"""The game's music, written and played here from nothing: driving electro-rock with dhol and sitar, for a city like Port Vardhan.
Every race and chase piece comes as layers of exactly the same length, so the game can bring them in and out while they play."""
import numpy as np, pathlib, subprocess, wave, functools, sys; from scipy.signal import butter, sosfilt, fftconvolve, lfilter
SR = 44100; OUT = pathlib.Path(__file__).resolve().parents[3] / 'UnityGame/Assets/Game/Resources/Music'; rng = np.random.default_rng(7); hz = lambda n: 440 * 2 ** ((n - 69) / 12)
def filt(x, f, kind='low', o=2): return sosfilt(butter(o, np.clip(np.array(f) / (SR / 2), 1e-4, .99), kind, output='sos'), x, axis=0)
T = lambda d: np.arange(int(d * SR)) / SR
def drive(x, k): return np.tanh(x * k) / np.tanh(k)
# ---------------------------------------------------------------- drums
@functools.lru_cache(None)
def kick(k=1): t = T(.42); p = 2 * np.pi * np.cumsum(47 + 190 * np.exp(-t * 42) + 30 * np.exp(-t * 9)) / SR; return drive(np.sin(p) * np.exp(-t * 7.5) * 1.3, 1.8) + filt(rng.normal(0, 1, len(t)), 3200, 'high') * np.exp(-t * 320) * .35
@functools.lru_cache(None)
def snare(): t = T(.34); n = rng.normal(0, 1, len(t)); return drive(.75 * np.sin(2 * np.pi * (188 * t + 1.6 * (1 - np.exp(-t * 40)))) * np.exp(-t * 19) + .8 * filt(n, [1100, 9000], 'band') * np.exp(-t * 15) + .25 * filt(n, 6000, 'high') * np.exp(-t * 9), 1.7)
@functools.lru_cache(None)
def clap(): t = T(.3); n = filt(rng.normal(0, 1, len(t)), [900, 5200], 'band'); e = sum(np.exp(-np.clip(t - d, 0, 9) * 95) * (t >= d) for d in (0, .011, .023)) * .6 + np.exp(-t * 16) * .5; return n * e * 1.3
@functools.lru_cache(None)
def hat(o=0): t = T(.34 if o else .07); m = sum(np.sign(np.sin(2 * np.pi * f * t)) for f in (3120, 4273, 5401, 6133, 7211, 8317)) / 6; return filt(m * .6 + rng.normal(0, .5, len(t)), 7200, 'high') * np.exp(-t * (11 if o else 70)) * .8
@functools.lru_cache(None)
def crash(): t = T(2.4); return filt(rng.normal(0, 1, len(t)) + sum(np.sin(2 * np.pi * f * t + f) for f in (2870, 4130, 5310, 6720)) * .2, 3200, 'high') * np.exp(-t * 1.9) * .6
@functools.lru_cache(None)
def dhol(hi): t = T(.38); f = 205 if hi else 78; b = np.sin(2 * np.pi * np.cumsum(f * (1 + (.10 if hi else .55) * np.exp(-t * (60 if hi else 15)))) / SR); o = np.sin(2 * np.pi * f * 1.59 * t) * .4 + np.sin(2 * np.pi * f * 2.14 * t) * .28; s = filt(rng.normal(0, 1, len(t)), 1700 if hi else 700, 'high' if hi else 'low'); return drive((b + o * np.exp(-t * 20)) * np.exp(-t * (17 if hi else 9)) + s * np.exp(-t * 130) * (.8 if hi else .5), 1.4)
@functools.lru_cache(None)
def tom(n): t = T(.45); return drive(np.sin(2 * np.pi * np.cumsum(hz(n) * (1 + .5 * np.exp(-t * 22))) / SR) * np.exp(-t * 8), 1.5)
# ---------------------------------------------------------------- strings and synths
@functools.lru_cache(None)
def pluck(n, d, bright=.5, buzz=0., seed=0):
    f = hz(n); N = int(round(SR / f)); r = np.random.default_rng(seed + n); e = r.uniform(-1, 1, N); e = filt(e, 900 + 9000 * bright); x = np.zeros(int(d * SR)); x[:N] = e; g = .996 if n < 50 else .993; a = np.zeros(N + 2); a[0] = 1; a[N] = -g * .5; a[N + 1] = -g * .5; y = lfilter([1], a, x); y /= np.abs(y).max() + 1e-9
    if buzz: t = T(d)[:len(y)]; y = y + buzz * filt(np.maximum(y - .12, 0) ** .6 - np.maximum(-y - .3, 0), 1400, 'high') * np.exp(-t * 2)
    return y
def cab(x): return filt(filt(x, 85, 'high'), 4300, 'low', 4) + .35 * filt(x, [1500, 3000], 'band')
@functools.lru_cache(None)
def chug(n, d, mute, seed): y = sum(pluck(n + i, d, .55, 0, seed * 31) * a for i, a in ((0, 1), (7, .8), (12, .5))); t = T(d)[:len(y)]; y = y * np.exp(-t * (15 if mute else 1.1)); y *= np.minimum(1, (d - t) / .012).clip(0, 1); return cab(drive(filt(y, 130, 'high') * 3, 7)) * .7
@functools.lru_cache(None)
def saw(n, d, voices=5, spread=.12): t = T(d); r = np.random.default_rng(n); return sum(2 * ((t * hz(n + spread * (i - voices // 2) / max(1, voices // 2)) + r.random()) % 1) - 1 for i in range(voices)) / voices ** .6
@functools.lru_cache(None)
def stab(n, d, f0=900, f1=5200, dec=9): t = T(d); x = saw(n, d); lo = filt(x, f0, 'low', 2); hi = filt(x, f1, 'low', 2); e = np.exp(-t * dec); return (lo * (1 - e) + hi * e) * np.minimum(1, t / .003) * np.minimum(1, (d - t) / .01) * (.35 + .65 * np.exp(-t * 4))
@functools.lru_cache(None)
def bass(n, d, grit=3.): t = T(d); p = 2 * np.pi * hz(n) * t; x = .9 * np.sin(p) + .55 * (2 * ((hz(n) * t) % 1) - 1) + .35 * np.sin(p * 2 + 2.2 * np.sin(p) * np.exp(-t * 6)); e = np.minimum(1, t / .004) * np.minimum(1, (d - t) / .012) * (.6 + .4 * np.exp(-t * 7)); return filt(drive(x * e, grit), 2600) * .8
@functools.lru_cache(None)
def sub(n, d): t = T(d); return np.sin(2 * np.pi * hz(n) * t) * np.minimum(1, t / .01) * np.minimum(1, (d - t) / .02)
@functools.lru_cache(None)
def lead(n, d, fr=None): t = T(d); g = hz(n) * 2 ** (((fr or n) - n) / 12 * np.exp(-t * 26)); v = 1 + .007 * np.sin(2 * np.pi * 5.6 * t) * np.clip(t * 4 - .6, 0, 1); p = np.cumsum(g * v) / SR; x = sum(2 * ((p * k + o) % 1) - 1 for k, o in ((1, 0), (1.006, .3), (.994, .7), (.5, .2))) / 3; return filt(drive(x, 2.2), 5200) * np.minimum(1, t / .006) * np.minimum(1, (d - t) / .03).clip(0, 1) * .6
@functools.lru_cache(None)
def sitar(n, d): t = T(d); return filt(pluck(n, d, .9, 1.3) + .35 * pluck(n + 12, d, .9, .8, 5), 180, 'high') * np.exp(-t * 1.5)[:int(d * SR)] * np.minimum(1, (d - t) / .02).clip(0, 1) * .8
@functools.lru_cache(None)
def pad(ns, d): t = T(d); x = np.stack([sum(saw(n, d, 5, .1 + .03 * s) for n in ns) for s in (0, 1)], 1); return filt(x, 1500) * (np.minimum(1, t / .35) * np.minimum(1, (d - t) / .3).clip(0, 1))[:, None] * .22
@functools.lru_cache(None)
def room(sec, tone): t = T(sec); return filt(np.random.default_rng(3).normal(0, 1, (len(t), 2)), tone) * np.exp(-t * 6.9 / sec)[:, None] * .05

class Song:
    def __init__(s, bpm, bars): s.b = 60 / bpm; s.bars = bars; s.n = int(round(bars * 4 * s.b * SR)); s.l = {}
    def put(s, layer, at, x, vol=1, pan=0):
        """at is in beats. What rings past the end comes back at the start, so the loop has no seam."""
        if layer not in s.l: s.l[layer] = np.zeros((s.n, 2))
        if x.ndim == 1: x = np.stack([x * np.cos((pan + 1) * np.pi / 4), x * np.sin((pan + 1) * np.pi / 4)], 1) * 1.3
        i = int(round(at * s.b * SR)) % s.n; x = x[:s.n] * vol; m = min(len(x), s.n - i); s.l[layer][i:i + m] += x[:m]
        if m < len(x): s.l[layer][:len(x) - m] += x[m:]
    def wet(s, layer, send, sec=1.6, tone=5000): x = s.l[layer]; y = np.concatenate([x, x]); w = np.stack([fftconvolve(y[:, c], room(sec, tone)[:, c])[s.n:2 * s.n] for c in (0, 1)], 1); s.l[layer] = x + send * w
    def echoes(s, layer, beats, fb=.42, mix=.4, n=5):
        x = s.l[layer]; k = int(round(beats * s.b * SR)); y = sum(np.roll(x[:, ::-1] if i % 2 else x, k * i, 0) * mix * fb ** (i - 1) for i in range(1, n)); s.l[layer] = x + filt(y, 4200)
    def pump(s, layer, beats, deep=.6):
        e = np.ones(s.n)
        for b in beats: i = int(b * s.b * SR) % s.n; k = np.arange(int(.9 * s.b * SR)); g = 1 - deep * np.exp(-k / (SR * .09)); m = min(len(k), s.n - i); e[i:i + m] = np.minimum(e[i:i + m], g[:m])
        s.l[layer] *= e[:, None]
    def save(s, name, parts, loud=None):
        mix = sum(s.l.values()); top = np.sqrt((mix ** 2).mean()) / .17
        for part, layers in parts.items():
            x = sum(s.l[k] for k in layers if k in s.l) / top; x = filt(x, 28, 'high'); x = x * .9 + .75 * filt(x, 2200, 'high', 1) + .5 * filt(x, 7000, 'high', 1); x = np.tanh(x * 1.05) * .93; f = f'/tmp/{name}_{part}.wav'
            with wave.open(f, 'wb') as w: w.setparams((2, 2, SR, 0, 'NONE', '')); w.writeframes((x.clip(-1, 1) * 32767).astype('<i2').tobytes())
            o = OUT / (f'{name}_{part}.ogg' if part else f'{name}.ogg'); subprocess.run(['ffmpeg', '-v', 'error', '-y', '-i', f, '-c:a', 'libvorbis', '-q:a', '6', str(o)], check=True); print(o.name, round(s.n / SR, 2), 's', round(20 * np.log10(np.sqrt((x ** 2).mean()) + 1e-9), 1), 'dB')

D2, D3, D4, D5 = 38, 50, 62, 74
def race(name, bpm, roots, riff, tune, dh, swing=0):
    """roots: a bar each, 8 bars. riff: sixteenths of a bar as (step, interval, muted). tune: lead line as (beat, length, note)."""
    s = Song(bpm, 32); kicks = []
    for bar in range(32):
        q = bar * 4; r = roots[bar % 8]; sec = bar // 8; brk = bar in (15, 31); drop = sec == 2 and bar < 20
        # Layer one: what never stops.
        ks = ([0, 1.5, 2, 3.25] if not drop else [0, 2]) if not brk else [0, 1, 2, 2.5, 3, 3.25, 3.5, 3.75]
        for k in ks: s.put('kick', q + k, kick(), 1.35); kicks.append(q + k)
        for k in (1, 3): s.put('snare', q + k, snare(), .95); s.put('snare', q + k, clap(), .5, .1)
        if brk: [s.put('snare', q + 2 + i * .25, snare(), .22 + .06 * i, -.2 + .05 * i) for i in range(8)]
        for i in range(16): s.put('hat', q + i * .25 + (swing if i % 2 else 0), hat(), (.20, .07, .14, .09)[i % 4] * rng.uniform(.85, 1.1), .25)
        for i in range(4): s.put('hat', q + i + .5, hat(1), .12, -.25)
        if bar % 8 == 0: s.put('hat', q, crash(), .34, -.1)
        for st, iv, m in riff: s.put('bass', q + st * .25, bass(r - 12 + iv, s.b * (.24 if m else .46)), .95)
        # Layer two: guitars, dhol and the pulse of the synths.
        for st, iv, m in riff:
            for side in (-1, 1): s.put('gtr', q + st * .25 + .004 * side, chug(r + iv, s.b * (.25 if m else .9), m, 1 + side), .27, side * .8)
        for st, hi, v in dh: s.put('dhol', q + st * .25 + rng.uniform(-.006, .006), dhol(hi), v * .6, .35 if hi else -.3)
        ch = (0, 7, 12, 15, 19, 15, 12, 7); [s.put('arp', q + i * .25, stab(r + 12 + ch[i % 8] + (1 if r in (39, 46) and ch[i % 8] == 15 else 0), s.b * .3, 500, 4200, 14), .13 + .04 * (i % 4 == 0), .5 * np.sin(i)) for i in range(16)]
        # Layer three: only for whoever is in front, or on the last stretch.
        s.put('pad', q, pad((r + 12, r + 19, r + 24, r + 27 if r not in (39, 46) else r + 28), s.b * 4), .55)
    for rep in range(2):
        for b, d, n, *fr in tune: s.put('lead', rep * 64 + b, lead(n, s.b * d, fr[0] if fr else None), .40, -.08); s.put('sitar', rep * 64 + 32 + b, sitar(n, s.b * max(d, .5) + .25), .5, .12); s.put('lead', rep * 64 + 32 + b, lead(n + 12, s.b * d * .9), .13, .2)
    for l in ('bass', 'pad', 'arp'): s.pump(l, kicks, .5)
    s.echoes('lead', .75); s.echoes('arp', .75, .5, .45); s.echoes('sitar', .5, .35, .3); s.wet('snare', .5); s.wet('dhol', .7); s.wet('lead', 1.1, 2.2); s.wet('sitar', 1.2, 2.2); s.wet('pad', .8, 2.4); s.wet('gtr', .22)
    s.save(name, { '1': ('kick', 'snare', 'hat', 'bass'), '2': ('gtr', 'dhol', 'arp'), '3': ('pad', 'lead', 'sitar') })
def chase():
    """No tune and no rest: for when they are behind you."""
    s = Song(164, 16); roots = [38, 38, 39, 38, 38, 38, 41, 39]; kicks = []
    for bar in range(16):
        q = bar * 4; r = roots[bar % 8]
        for k in (0, .75, 1.5, 2, 2.75, 3.5) if bar % 4 < 3 else (0, .5, 1, 1.5, 2, 2.5, 3, 3.5): s.put('kick', q + k, kick(), .9); kicks.append(q + k)
        for k in (1, 3): s.put('snare', q + k, snare(), .6)
        for i in range(16): s.put('hat', q + i * .25, hat(), (.17, .1, .13, .1)[i % 4], .2); s.put('bass', q + i * .25, bass(r - 12 + (12 if i % 8 == 6 else 0), s.b * .22, 4.5), .55)
        for st, hi, v in ((0, 0, 1), (3, 1, .7), (4, 1, .5), (6, 0, .9), (8, 0, .8), (10, 1, .8), (11, 1, .6), (12, 0, .9), (14, 1, .9), (15, 1, .7)): s.put('dhol', q + st * .25, dhol(hi), v * .62, .35 if hi else -.35)
        for i in range(16):
            for side in (-1, 1): s.put('gtr', q + i * .25, chug(r + (1 if i in (6, 7, 14) else 0), s.b * .25, i % 8 not in (0, 6), 2 + side), .30, side * .85)
        for i in range(8): s.put('siren', q + i * .5, stab(r + 24 + (0, 1, 0, 6)[i % 4], s.b * .45, 700, 5200, 8), .17, .6 * (-1) ** i)
        if bar % 4 == 0: s.put('hat', q, crash(), .3)
        s.put('pad', q, pad((r + 12, r + 18, r + 24, r + 25), s.b * 4), .7)
    for l in ('bass', 'pad', 'siren'): s.pump(l, kicks, .45)
    s.echoes('siren', .75); s.wet('dhol', .7); s.wet('snare', .4); s.wet('siren', 1, 2.2); s.wet('pad', .8, 2.4); s.save('chase', { '1': ('kick', 'hat', 'bass', 'dhol', 'snare'), '2': ('gtr', 'siren', 'pad') })
def cruise():
    """The city at golden hour: slow, wide, a sitar a long way off."""
    s = Song(92, 24); ch = [(50, (62, 65, 69, 72)), (46, (58, 62, 65, 69)), (48, (60, 64, 67, 71)), (43, (55, 62, 65, 70))]; kicks = []
    for bar in range(24):
        q = bar * 4; r, c = ch[bar // 2 % 4]; full = bar >= 4
        s.put('pad', q, pad(c, s.b * 4.1), 1.25)
        for i, st in enumerate((0, 1.5, 2.5)): s.put('sub', q + st, bass(r - 12 + (7 if i == 2 else 0), s.b * 1.0, 1.4), .55)
        if full:
            for k in (0, 2.25): s.put('kick', q + k, kick(), .6); kicks.append(q + k)
            for k in (1, 3): s.put('snare', q + k, clap(), .34, .05)
            for i in range(8): s.put('hat', q + i * .5 + (.06 if i % 2 else 0), hat(), .10 + .05 * (i % 2), .3)
            for st, hi, v in ((0, 0, .8), (1.75, 1, .4), (2.5, 1, .6), (3.25, 0, .5), (3.5, 1, .4)): s.put('dhol', q + st, dhol(hi), v * .3, .4)
        for i in range(8): s.put('arp', q + i * .5, pluck(c[(i * 3) % 4] + 12, 1.1, .35, 0, 3), .11, .6 * np.sin(i * 1.3))
    for b, d, n in ((16, 1.5, 74), (17.5, .5, 77), (18, 1, 76), (19, 1, 74), (20, 3, 69), (24, 1, 70), (25, .5, 72), (25.5, .5, 70), (26, 2, 69), (29, .5, 67), (29.5, .5, 69), (30, 2, 65), (40, 1, 74), (41, .5, 76), (41.5, .5, 77), (42, 1.5, 79), (43.5, .5, 77), (44, 3, 76), (48, 1, 77), (49, 1, 76), (50, 2, 74), (53, .5, 72), (53.5, .5, 70), (54, 2, 69), (72, 1.5, 81), (73.5, .5, 79), (74, 1, 77), (75, 1, 76), (76, 3, 74), (80, 1, 72), (81, 1, 74), (82, 3, 69), (88, 2, 70), (90, 2, 67)): s.put('sitar', b, sitar(n, s.b * d + .6), .34, -.15)
    for l in ('pad', 'sub'): s.pump(l, kicks, .35)
    s.echoes('sitar', .75, .5, .45); s.echoes('arp', .75, .5, .4); s.wet('sitar', 1.8, 3); s.wet('pad', .8, 3); s.wet('arp', 1.2, 2.4); s.wet('snare', .8); s.save('cruise', { '': ('pad', 'sub', 'kick', 'snare', 'hat', 'dhol', 'arp', 'sitar') })
if __name__ == '__main__':
    OUT.mkdir(exist_ok=True); D = ((0, 0, 1), (3, 1, .6), (4, 1, .8), (6, 0, .7), (8, 0, .9), (10, 1, .7), (11, 1, .5), (12, 1, .9), (14, 0, .8), (15, 1, .5))
    race('race_a', 148, [38, 38, 46 - 12 + 0, 36, 38, 38, 39, 36], [(0, 0, 0), (2, 0, 1), (3, 0, 1), (4, 0, 1), (6, 3, 0), (8, 0, 1), (9, 0, 1), (10, 5, 0), (12, 0, 1), (13, 0, 1), (14, 3, 1), (15, 1, 1)],
        [(0, 1.5, 74), (1.5, .5, 75, 74), (2, 1, 74), (3, .5, 72), (3.5, .5, 70), (4, 2.5, 69, 70), (7, 1, 67), (8, 1.5, 70), (9.5, .5, 72), (10, 1, 74, 72), (11, 1, 70), (12, 3, 67, 69), (16, 1.5, 74), (17.5, .5, 75), (18, .5, 77, 75), (18.5, .5, 75), (19, 1, 74), (20, 2, 77, 74), (22, 1, 79), (23, 1, 77), (24, 2, 75, 77), (26, 1, 74), (27, 1, 72), (28, 3.5, 74, 72)], D)
    race('race_b', 156, [38, 41, 36, 34, 38, 41, 43, 45 - 0], [(0, 0, 0), (3, 0, 0), (6, 0, 0), (8, 0, 1), (9, 0, 1), (10, 0, 0), (12, 0, 1), (13, 0, 1), (14, 0, 0)],
        [(0, 1, 69), (1, .5, 72), (1.5, .5, 74), (2, 2, 77, 74), (4, 1.5, 76), (5.5, .5, 74), (6, 2, 72, 74), (8, 1, 74), (9, .5, 76), (9.5, .5, 77), (10, 2, 79, 77), (12, 1, 77), (13, 1, 74), (14, 2, 70, 72), (16, 1, 69), (17, .5, 72), (17.5, .5, 74), (18, 2, 77, 74), (20, 1, 81, 79), (21, 1, 79), (22, 2, 77), (24, 2, 74, 77), (26, 2, 79), (28, 3.5, 81, 79)], D, .01)
    chase(); cruise()

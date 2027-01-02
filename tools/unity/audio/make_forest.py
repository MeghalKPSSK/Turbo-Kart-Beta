"""The woods: leaves moving, and birds answering each other. Made from nothing, like the other sounds."""
import sys, os; sys.argv = sys.argv[:1]; import numpy as np, scipy.signal as S, scipy.io.wavfile as W
R = 44100; L = 38; g = np.random.default_rng(41); n = L * R; t = np.arange(n) / R; OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../../UnityGame/Assets/Game/Resources/Sounds/forest.wav')
band = lambda x, lo, hi: S.sosfilt(S.butter(2, [lo, hi], 'band', fs=R, output='sos'), x); slow = lambda f: np.interp(t, np.linspace(0, L, int(L * f) + 2), np.r_[(q := g.uniform(.25, 1, int(L * f) + 1)), q[0]])
air = band(g.standard_normal(n), 180, 900) * slow(.25) * .35 + band(g.standard_normal(n), 2200, 7500) * slow(.5) ** 2 * .30; birds = np.zeros((2, n))
def sing(at, f, far, side):
    """One bird's phrase: a few notes that slide, repeated."""
    k = g.integers(2, 6); note = [(f * g.uniform(.8, 1.25), f * g.uniform(.8, 1.35), g.uniform(.05, .17), g.uniform(.03, .11)) for _ in range(k)]; p = at
    for _ in range(g.integers(1, 4)):
        for a, b, d, gap in note:
            m = int(d * R); i = int(p * R) % n; q = np.arange(m) / m; ph = 2 * np.pi * np.cumsum(a + (b - a) * q + 90 * np.sin(2 * np.pi * 38 * q * d)) / R; y = (np.sin(ph) + .22 * np.sin(2 * ph)) * np.sin(np.pi * q) ** .8 * far
            for c, v in ((0, 1 - side), (1, side)): birds[c][(i + np.arange(m)) % n] += y * v
            p += d + gap
        p += g.uniform(.15, .5)
for _ in range(46): sing(g.uniform(0, L), g.choice([2300, 3100, 4200, 5200]) * g.uniform(.9, 1.1), g.uniform(.08, .8) ** 1.6, g.uniform(.15, .85))
for at in (6.2, 23.5):        # a woodpecker, a long way in
    for i in range(14): j = int((at + i * .062) * R); m = 900; birds[:, j:j + m] += .22 * np.sin(2 * np.pi * 760 * np.arange(m) / R) * np.exp(-np.arange(m) / 130)
ir = g.standard_normal(int(1.5 * R)) * np.exp(-np.arange(int(1.5 * R)) / (.34 * R)); ir = band(ir, 500, 5000); wet = np.stack([np.fft.irfft(np.fft.rfft(b) * np.fft.rfft(ir, n), n) for b in birds]); wet /= np.abs(wet).max(); birds /= np.abs(birds).max(); x = birds * .5 + wet * .42 + air / np.abs(air).max() * .30
w = np.linspace(0, 1, R); x[:, :R] = x[:, :R] * np.sqrt(w) + x[:, -R:] * np.sqrt(1 - w); x = x[:, :-R]; x = x / np.abs(x).max() * .8; W.write(OUT, R, (x.T * 32000).astype(np.int16)); print('forest.wav', x.shape[1] / R, 's')

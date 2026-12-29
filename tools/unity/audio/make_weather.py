"""Rain, thunder and the siren, made the same way as the rest (make_sounds.py)."""
import re, pathlib; src = pathlib.Path(__file__).with_name('make_sounds.py').read_text(); exec(compile(src[:src.index('# ---- things being hit')], 'make_sounds.py', 'exec'))
s = 7.0; drops = grains(s, 900, 1800, 9000, .0018, 1e9); x = high(noise(s), 900) * .22 + band(noise(s), 250, 1400) * .10 + drops * 1.6; x *= 1 + .12 * low(noise(s), .8) / np.abs(low(noise(s), .8)).max(); save('rain', loop(x), rms=-22, clean=True)
for k, (s, f) in enumerate(((5.5, 120), (7.0, 85))):
    t = T(s); roll = np.zeros_like(t)
    for a in np.sort(g.uniform(.05, s * .6, 11)): i = int(a * R); q = t[:len(t) - i]; roll[i:] += g.uniform(.3, 1) * np.exp(-q / g.uniform(.25, .9)) * np.minimum(q / .02, 1)
    crack = high(noise(s), 700) * np.exp(-t / .07) * (1.1 if k == 0 else .25); x = low(noise(s), f, 3) * roll * 9 + band(noise(s), 40, 320) * roll * 1.1 + crack; save(f'thunder{k + 1}', x * np.exp(-t / (s * .42)), rms=-17)
# Two tones that chase each other; the second clip is the fast one for when they are close.
def horn(f): p = 2 * np.pi * np.cumsum(f) / R; return np.tanh(2.2 * (np.sin(p) + .5 * np.sin(2 * p) + .33 * np.sin(3 * p + .4) + .16 * np.sin(5 * p)))
for name, period, n in (('siren', 4.0, 2), ('siren_fast', .36, 10)): t = T(period * n); w = .5 - .5 * np.cos(2 * np.pi * t / period); x = band(horn(620 + 780 * w ** .8), 350, 5200); save(name, loop(x, .05), rms=-15, clean=True)
t = T(.55); x = band(noise(.55), 500, 3200) * np.exp(-((t - .27) / .30) ** 6) * .5 + band(np.sign(np.sin(2 * np.pi * 1350 * t)), 600, 3000) * ((t < .05) | (t > .50)) * .5; save('radio', x, rms=-21)

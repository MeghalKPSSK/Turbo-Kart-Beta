"""Real tyre squeal and breaking glass, cut, levelled and looped like the rest (recorded.py holds the first lot and the helpers' twins).
   python3 recorded2.py <bugged-racing checkout> <minetest_game checkout>"""
import sys, subprocess, numpy as np, wave; from pathlib import Path
B, M = [Path(p) for p in sys.argv[1:3]]; OUT = Path(__file__).resolve().parents[3] / 'UnityGame/Assets/Game/Resources/Sounds'; R = 44100
get = lambda p: np.frombuffer(subprocess.run(['ffmpeg', '-v', 'error', '-i', str(p), '-ac', '1', '-ar', str(R), '-f', 'f32le', '-'], capture_output=True, check=True).stdout, '<f4').astype(float)
def save(n, a, db):
    a = a - a.mean(); a = a * 10 ** ((db - 20 * np.log10(a.std() + 1e-9)) / 20); a = np.tanh(a / .92) * .92; w = wave.open(str(OUT / f'{n}.wav'), 'wb'); w.setnchannels(1); w.setsampwidth(2); w.setframerate(R); w.writeframes((a * 32767).astype('<i2').tobytes()); w.close(); print(n, round(len(a) / R, 2), 's')
def loop(a, fade=.35): n = int(fade * R); t = np.linspace(0, np.pi / 2, n); o = a[n:].copy(); o[-n:] = a[-n:] * np.cos(t) + a[:n] * np.sin(t); return o
def cut(a, most=2.2): k = np.flatnonzero(np.abs(a) > .03 * np.abs(a).max()); a = a[max(0, k[0] - 40):][:int(most * R)].copy(); n = min(len(a), int(.25 * R)); a[-n:] *= np.linspace(1, 0, n) ** 2; return a
s = get(B / 'assets/tires_squal_loop.wav'); e = np.sqrt(np.convolve(s ** 2, np.ones(R // 3) / (R // 3), 'same') + 1e-9); save('squeal', loop(s * (np.median(e) / np.clip(e, np.median(e) * .5, np.median(e) * 2)) ** .7), float(sys.argv[3]))
for i, n in ((1, 'glass'), (2, 'glass2'), (3, 'glass3')): save(n, cut(get(M / f'mods/default/sounds/default_break_glass.{i}.ogg')), float(sys.argv[4]))

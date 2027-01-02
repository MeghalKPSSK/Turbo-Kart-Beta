"""The recorded sounds: real rain, thunder, wind, sea, town, birds, night and metal, cut to length and joined end to end. Sources and credits: CREDITS below, written to audio/recorded/CREDITS.md.
   python3 recorded.py <blanket checkout> <stuntrally3 checkout> <minetest lightning checkout>"""
import sys, subprocess, numpy as np, wave; from pathlib import Path
B, S, L = [Path(p) for p in sys.argv[1:4]]; OUT = Path(__file__).resolve().parents[3] / 'UnityGame/Assets/Game/Resources/Sounds'; R = 44100
def get(p, ch=2): a = np.frombuffer(subprocess.run(['ffmpeg', '-v', 'error', '-i', str(p), '-ac', str(ch), '-ar', str(R), '-f', 'f32le', '-'], capture_output=True, check=True).stdout, '<f4').reshape(-1, ch).astype(float); return a
def level(a, db): return a * 10 ** ((db - 20 * np.log10(np.sqrt((a ** 2).mean()) + 1e-9)) / 20)
def even(a, win=1.5):
    """Takes the slow ups and downs out of a loop, so nobody hears it come round."""
    k = int(win * R); e = np.sqrt(np.convolve((a ** 2).mean(1), np.ones(k) / k, 'same') + 1e-9); return a * (np.median(e) / np.clip(e, np.median(e) * .5, np.median(e) * 2))[:, None] ** .8
def loop(a, fade=1.2): n = int(fade * R); t = np.linspace(0, np.pi / 2, n)[:, None]; out = a[n:].copy(); out[-n:] = a[-n:] * np.cos(t) + a[:n] * np.sin(t); return out
def save(name, a, db=None, peak=.92):
    a = level(a, db) if db is not None else a; top = np.abs(a).max(); a = np.tanh(a / peak * 1.0) * peak if top > peak else a; w = wave.open(str(OUT / f'{name}.wav'), 'wb'); w.setnchannels(a.shape[1]); w.setsampwidth(2); w.setframerate(R); w.writeframes((np.clip(a, -1, 1) * 32767).astype('<i2').tobytes()); w.close(); print(name, '%.1f s' % (len(a) / R), a.shape[1], 'ch', (OUT / f'{name}.wav').stat().st_size // 1024, 'KB')
def tail(a, s=.25): n = int(s * R); a = a.copy(); a[-n:] *= np.linspace(1, 0, n)[:, None] ** 2; return a
def mix(*l): n = max(int(t * R) + len(a) for a, t, g in l); o = np.zeros((n, l[0][0].shape[1])); [o.__setitem__(slice(int(t * R), int(t * R) + len(a)), o[int(t * R):int(t * R) + len(a)] + a * g) for a, t, g in l]; return o
A = S / 'data/sounds/ambient'; C = S / 'data/sounds/crash'; b = lambda n: B / f'data/resources/sounds/{n}.ogg'; hit = lambda n: level(get(C / f'{n}.wav', 1), -14)
save('rain', loop(even(get(A / 'heavy-rain2-2norm.ogg'))), -21); save('rain_heavy', loop(even(get(A / 'heavy-rain-wind1-loud.ogg'))), -19)
save('thunder1', tail(get(L / 'sounds/lightning_thunder.1.ogg'), 1), -15); save('thunder2', tail(get(L / 'sounds/lightning_thunder.2.ogg')[:R * 14], 3), -17); save('thunder3', tail(get(L / 'sounds/lightning_thunder.3.ogg'), .6), -15)
save('wind', loop(even(get(b('wind')), 3)), -22); save('sea', loop(get(b('waves'))[R * 40:R * 72], 2), -24); save('city', loop(even(get(b('city')))), -25); save('country', loop(get(b('birds'))[R * 20:R * 62], 2), -32); save('night', loop(even(get(b('summer-night'), 1))[R * 4:R * 30], 2), -28)
save('crash1', tail(mix((hit('03'), 0, 1), (hit('05'), .012, .5)), .1), -15); save('crash2', tail(mix((hit('08'), 0, 1), (hit('06'), .01, .8), (hit('04'), .09, .4)), .2), -13); save('crash3', tail(mix((hit('10'), 0, 1), (hit('11'), .015, 1), (hit('12'), .05, .8), (hit('09'), .16, .5), (level(get(C / 'scrap.wav', 1)[:int(R * 1.1)], -20), .12, .7)), .5), -12)
save('scrape', loop(get(C / 'scrap.wav', 1), .5), -17); save('mud', loop(even(get(S / 'data/sounds/fluids/mud_cont.wav', 1), .4), .4), -20)
(Path(__file__).parent / 'recorded/CREDITS.md').write_text("""# Recorded sounds in the game

Cut, levelled and looped by tools/unity/audio/recorded.py.

| In the game | Recording | By | Licence |
|---|---|---|---|
| rain | [Heavy rain](https://freesound.org/people/lebaston100/sounds/243628/) | lebaston100 | CC BY 4.0 |
| rain_heavy | [Heavy rain](https://freesound.org/people/cdrk/sounds/264598/) | cdrk | CC BY 4.0 |
| thunder1 | [Thunder](https://freesound.org/people/hantorio/sounds/121945/) | hantorio | CC BY-SA |
| thunder2 | [Thunder](https://freesound.org/people/juskiddink/sounds/101948/) | juskiddink | CC BY-SA |
| thunder3 | [Thunder](https://freesound.org/people/IllusiaProductions/sounds/249950/) | IllusiaProductions | CC BY-SA |
| wind | [Wind](https://freesound.org/people/felix.blume/sounds/217506/) | felix.blume | CC0 |
| sea | [Waves](https://freesound.org/people/Luftrum/sounds/48412/) | Luftrum | CC BY |
| city | [City](https://freesound.org/people/gezortenplotz/sounds/44796/) | gezortenplotz | CC BY |
| country | [Birds](https://freesound.org/people/kvgarlic/sounds/156826/) | kvgarlic | CC0 |
| night | [Crickets](https://soundbible.com/2083-Crickets-Chirping-At-Night.html) | Lisa Redfern | public domain |
| crash1, crash2, crash3, scrape | [metal hits](https://freesound.org/people/Halleck/sounds/121668/), cut by CryHam for Stunt Rally | Halleck, CryHam | CC BY 4.0 |
| mud | [Water spigot onto mud](https://freesound.org/people/JustinBW/sounds/70207/) | JustinBW | CC BY 4.0 |

Collected by way of [Blanket](https://github.com/rafaelmardojai/blanket), [Stunt Rally 3](https://github.com/stuntrally/stuntrally3) and [minetest-mods/lightning](https://github.com/minetest-mods/lightning).
The three thunder recordings stay under CC BY-SA in their cut form too.
""")

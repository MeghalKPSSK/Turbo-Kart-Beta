"""Speaks every line in Script.cs (Kokoro, open weights, run here) into Resources/Voice/<hash>.ogg. Only makes what is missing; drops what is no longer said."""
import re, subprocess, pathlib, wave, numpy as np, sherpa_onnx as so, sys
R = pathlib.Path(__file__).resolve().parents[3]; S = (R / 'UnityGame/Assets/Game/Scripts/Script.cs').read_text(); O = R / 'UnityGame/Assets/Game/Resources/Voice'; K = '/home/claude/tts/kokoro-en-v0_19/'
#        speaker, speed, pitch, effect
CAST = { 'ARJUN': (5, .96, .97, ''), 'VIKRAM': (9, .9, .9, ''), 'DEV': (6, 1.1, 1.05, ''), 'MEERA': (3, .88, .94, ''), 'KAVYA': (7, 1.02, 1, 'radio'), 'DELL': (10, 1.14, 1.03, 'radio'), 'RAJAN': (9, .86, .96, 'old'), 'PIP': (6, 1.22, 1.13, ''), 'SANA': (1, 1, 1, ''), 'MARCO': (5, 1, .86, ''), 'YUKI': (4, .98, 1.08, ''), 'PRINCE': (10, .9, .92, ''),
  'TOMAS': (9, .88, .84, ''), 'LENA': (8, .93, .95, ''), 'ADRIAN': (10, 1.1, 1.08, ''), 'GHOST': (5, .8, .8, 'mask'), 'SALIM': (9, .84, 1.04, ''), 'RIA': (2, .98, 1, ''), 'VOICE': (9, .86, .78, 'mask'), 'MESSAGE': None }
FX = { '': '', 'radio': 'highpass=f=320,lowpass=f=3400,acompressor=threshold=-20dB:ratio=5,volume=1.5,', 'old': 'highpass=f=250,lowpass=f=3000,aecho=.8:.6:60:.25,', 'mask': 'lowpass=f=2400,aecho=.8:.7:18:.45,' }
def key(s):
    h = 2166136261
    for c in s: h = ((h ^ ord(c)) * 16777619) & 0xffffffff
    return f'{h:08x}'
lines = {}
for l in re.sub(r'public (?:const string|static readonly string\[\])? ?\w+ = ', '\n', S).replace('@"', '\n').replace('", "', '\n').replace('{ "', '\n').split('\n'):
    m = re.match(r'\s*"?([A-Z]+): (.+?)(?:"\s*[;}].*)?$', l.strip())
    if m and m[1] in CAST: lines[key(m[1] + ':' + m[2].strip())] = (m[1], m[2].strip())
for f in O.glob('*.ogg'):
    if f.stem not in lines: f.unlink()
t = so.OfflineTts(so.OfflineTtsConfig(model=so.OfflineTtsModelConfig(kokoro=so.OfflineTtsKokoroModelConfig(model=K + 'model.onnx', voices=K + 'voices.bin', tokens=K + 'tokens.txt', data_dir=K + 'espeak-ng-data'), num_threads=4))); n = 0
for k, (w, s) in lines.items():
    out = O / f'{k}.ogg'
    if out.exists() or not CAST[w] or not re.search('[a-z]{2}', s, re.I): continue
    sid, sp, pi, fx = CAST[w]; a = t.generate(re.sub(r'\bVLIFT\b', 'V Lift', s.replace('Amma', 'Ummah').replace('Appa', 'Uppah').replace('Bhai', 'Bye')).replace('...', ', '), sid=sid, speed=sp / pi); x = np.array(a.samples)
    with wave.open('/tmp/v.wav', 'wb') as f: f.setparams((1, 2, a.sample_rate, 0, 'NONE', '')); f.writeframes((np.clip(x, -1, 1) * 32767).astype('<i2').tobytes())
    subprocess.run(['ffmpeg', '-v', 'error', '-y', '-i', '/tmp/v.wav', '-af', f'asetrate={int(a.sample_rate * pi)},aresample=32000,{FX[fx]}loudnorm=I=-16:TP=-1.5,apad=pad_dur=0.6', '-ar', '32000', '-ac', '1', '-c:a', 'libvorbis', '-q:a', '4', str(out)], check=True); n += 1
    if n % 20 == 0: print(n, flush=True)
print(len(lines), 'lines,', n, 'new,', sum(f.stat().st_size for f in O.glob('*.ogg')) // 1024, 'KB')

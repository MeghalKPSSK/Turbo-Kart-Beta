"""Makes Meshy's textured bodies small enough to keep with the project: the picture becomes a grey JPEG, which is all skin.py reads."""
import sys, io, json, struct; from pathlib import Path; from PIL import Image; H = Path(__file__).resolve().parent / 'models'
for f in sorted(H.glob('*_tex.glb')):
    b = f.read_bytes(); ln = struct.unpack('<I', b[12:16])[0]; g = json.loads(b[20:20 + ln]); data = b[28 + ln:]; im = g['images'][0]
    if im.get('mimeType') == 'image/jpeg': continue
    k = im['bufferView']; out = b''
    for i, v in enumerate(g['bufferViews']):
        o = v.get('byteOffset', 0); q = data[o:o + v['byteLength']]
        if i == k: s = io.BytesIO(); Image.open(io.BytesIO(q)).convert('L').save(s, 'JPEG', quality=93); q = s.getvalue()
        out += b'\0' * (-len(out) % 4); v['byteOffset'] = len(out); v['byteLength'] = len(q); out += q
    out += b'\0' * (-len(out) % 4); im['mimeType'] = 'image/jpeg'; g['buffers'][0]['byteLength'] = len(out); h = json.dumps(g, separators=(',', ':')).encode(); h += b' ' * (-len(h) % 4); f.write_bytes(struct.pack('<4sII', b'glTF', 2, 28 + len(h) + len(out)) + struct.pack('<I4s', len(h), b'JSON') + h + struct.pack('<I4s', len(out), b'BIN\0') + out); print(f.name, len(b) >> 20, '->', f.stat().st_size >> 20, 'MB')

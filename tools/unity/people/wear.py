"""What of Arjun's and Dev's painted sheets is jacket (red), trousers (green) and skin (blue), so that the garage can dye them.
   python3 wear.py      writes Resources/Textures/hero_arjun_wear.png and hero_dev_wear.png and prints the middle brightness of each"""
import json, numpy as np; from PIL import Image; from pathlib import Path; from scipy.ndimage import gaussian_filter, binary_opening, binary_dilation; from raster import raster
R = Path(__file__).resolve().parents[3] / 'UnityGame/Assets/Game/Resources'; S = 1024; lin = lambda c: np.where(c < .04045, c / 12.92, ((c + .055) / 1.055) ** 2.4)
def body(n):
    d = open(R / f'Models/{n}.bytes', 'rb').read(); c = d.index(b'\n'); h = json.loads(d[:c]); p = h['parts'][0]; o = c + 1; q = np.frombuffer(d, '<f4', p['verts'] * 10, o).reshape(-1, 10); o += p['verts'] * 40
    wide = np.frombuffer(d, '<u4', p['indices'], o) if p['verts'] * 40 + p['indices'] * 4 + c + 1 <= len(d) else None; return h, q, wide.reshape(-1, 3)
for model, sheet in (('stand_arjun', 'hero_arjun'), ('hero_dev', 'hero_dev')):
    h, q, t = body(model); uv = q[:, 6:8] * [1, -1] + [0, 1]; P = np.nan_to_num(raster(uv, t, np.concatenate([q[:, :3], np.ones((len(q), 1))], 1).astype(np.float32), S), nan=0.); on = P[..., 3] > .5; x, y = np.abs(P[..., 0]), P[..., 1]
    c = np.asarray(Image.open(R / f'Textures/{sheet}.png').convert('RGB').resize((S, S), 1)).astype(float); top, low = c.max(-1), c.min(-1); sat = (top - low) / (top + 1); warm = (c[..., 0] - c[..., 2] > 22) & (c[..., 0] >= c[..., 1]) & (top > 60); dev = sheet == 'hero_dev';
    hip = 1.068; neck = 1.585 if not dev else 1.56; hands = x > (.18 if not dev else .435); skin = on & warm & (y > 1.45); bright = (low > 95) | (sat > .45) & (top > 90) & (not dev); plum = (c[..., 2] > c[..., 1] * 1.6) & (top > 45)
    jacket = on & ~skin & ~bright & (y > hip) & (y < neck) if not dev else on & ~skin & (plum & (low < 90) | (y > hip) & (y < neck) & (low < 90)); jeans = on & ~skin & ~bright & ~jacket & (y < hip) & (y > .36) & (low < 90) & ~(hands & (y > .78))
    if not dev: jacket &= ~(hands & (y < 1.02))
    else: jacket &= ~hands
    k = np.stack([gaussian_filter(m.astype(np.float32), .8) for m in (jacket, jeans, skin)], -1); k = np.where(on[..., None], k, 0); g = (binary_dilation(on, iterations=6) & ~on)[..., None]; spread = np.stack([gaussian_filter(k[..., i], 2) for i in range(3)], -1); k = np.where(g, np.clip(spread * 2, 0, 1), k)
    Image.fromarray((k * 255).clip(0, 255).astype(np.uint8)).save(R / f'Textures/{sheet}_wear.png', optimize=True); l = lin(c / 255) @ [.3, .59, .11]; print(sheet, 'jacket %.4f' % np.median(l[jacket]), 'trousers %.4f' % np.median(l[jeans]), [int(m.sum()) for m in (jacket, jeans, skin)])

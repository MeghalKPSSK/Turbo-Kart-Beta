"""Pictures of the game's own trees for forests: the model seen from the side, splatted into a cut-out."""
import json; from pathlib import Path; import numpy as np, cv2
R = Path(__file__).resolve().parents[3] / 'UnityGame/Assets/Game/Resources'; rng = np.random.default_rng(1); S = 1024; info = {}
for k in ('forest_pine', 'forest_oak', 'forest_beech'):
    d = (R / f'Models/{k}.bytes').read_bytes(); cut = d.index(b'\n'); h = json.loads(d[:cut]); at = cut + 1; pts, cols = [], []
    for p in h['parts']:
        f = np.frombuffer(d, '<f4', p['verts'] * 10, at).reshape(-1, 10); at += f.nbytes; ix = np.frombuffer(d, '<i4', p['indices'], at).reshape(-1, 3); at += ix.nbytes; s = 0
        for q in range(0, len(p['subs']), 2):
            m = h['materials'][p['subs'][q]]; t = ix[s // 3:(s + p['subs'][q + 1]) // 3]; s += p['subs'][q + 1]; tex = cv2.imread(str(next(p for p in (R / f"Textures/{m['map']}.png", R / f"Textures/{m['map']}.jpg") if p.exists())), cv2.IMREAD_UNCHANGED); tex = tex if tex.shape[2] == 4 else np.dstack([tex, np.full(tex.shape[:2], 255, np.uint8)])
            A, B, C = f[t[:, 0]], f[t[:, 1]], f[t[:, 2]]; ar = np.linalg.norm(np.cross(B[:, :3] - A[:, :3], C[:, :3] - A[:, :3]), axis=1) / 2; n = 9_000_000 if 'leaves' in m['map'] else 1_500_000; pick = rng.choice(len(t), n, p=ar / ar.sum()); u, v = rng.random((2, n)); fl = u + v > 1; u[fl], v[fl] = 1 - u[fl], 1 - v[fl]
            P = A[pick] + u[:, None] * (B[pick] - A[pick]) + v[:, None] * (C[pick] - A[pick]); H, W = tex.shape[:2]; c = tex[((1 - P[:, 7]) % 1 * (H - 1)).astype(int), (P[:, 6] % 1 * (W - 1)).astype(int)].astype(np.float32); ok = c[:, 3] > 100
            shade = .62 + .5 * np.clip(P[:, 1] / f[:, 1].max(), 0, 1); pts.append(P[ok, :3]); cols.append((c[:, :3] * shade[:, None])[ok])
    P, c = np.concatenate(pts), np.concatenate(cols); half = max(np.abs(P[:, 0]).max(), P[:, 1].max() / 2); top = 2 * half; x = ((P[:, 0] / half + 1) / 2 * (S - 1)).astype(int); y = ((1 - P[:, 1] / top) * (S - 1)).clip(0, S - 1).astype(int); o = np.argsort(P[:, 2]); im = np.zeros((S, S, 4), np.float32); im[y[o], x[o], :3] = c[o]; im[y[o], x[o], 3] = 255
    solid = im[..., 3] > 0; w = cv2.GaussianBlur(solid.astype(np.float32), (0, 0), 6); fillc = cv2.GaussianBlur(im[..., :3], (0, 0), 6) / np.maximum(w, .01)[..., None]; im[~solid, :3] = fillc[~solid]; cv2.imwrite(str(R / f'Textures/card_{k}.png'), im.clip(0, 255).astype(np.uint8)); info[k] = round(float(top), 2)
print(info)

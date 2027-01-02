"""Arjun on his feet, for the garage and the safe house: the riding figure's body in a resting pose, browner skin, and no skin paint left on the tips of his hair.
   python3 -W ignore stand.py      writes Resources/Models/stand_arjun.bytes and Textures/hero_arjun*.png"""
import numpy as np, json, scipy.sparse as sp; from scipy.sparse.csgraph import connected_components; from hero import *; from raster import raster
def turn(a, b):
    a, b = unit(a), unit(b); x = np.cross(a, b); c = a @ b; K = np.array([[0, -x[2], x[1]], [x[2], 0, -x[0]], [-x[1], x[0], 0]]); return np.eye(3) + K + K @ K / (1 + c)
def pose(v, n, W, J):
    """Arms down with a little bend, head a touch to the side; every other joint as it was."""
    M = {b: np.eye(4) for b in BONES}
    def at(R, p): m = np.eye(4); m[:3, :3] = R; m[:3, 3] = p - R @ p; return m
    for s, k in (('_L', -1), ('_R', 1)):
        up, fo, tw, ha, fi = (J[b + s] for b in ('Upper', 'Fore', 'Twist', 'Hand', 'Fist')); A = at(turn(fo - up, [k * .20, -1, -.03]), up); f2 = A[:3, :3] @ fo + A[:3, 3]; B = at(turn(A[:3, :3] @ (ha - fo), [k * .03, -1, .30]), f2) @ A
        M['Upper' + s] = A; M['Fore' + s] = M['Twist' + s] = B; M['Hand' + s] = B; M['Shoulder' + s] = np.eye(4)
    a = np.radians(7); M['Head'] = at(np.array([[np.cos(a), 0, np.sin(a)], [0, 1, 0], [-np.sin(a), 0, np.cos(a)]]), J['Head']); T = np.einsum('vb,bij->vij', W, np.stack([M[b] for b in BONES])); return np.einsum('vij,vj->vi', T[:, :3, :3], v) + T[:, :3, 3], unit_all(np.einsum('vij,vj->vi', T[:, :3, :3], n))
def unit_all(a): return a / (np.linalg.norm(a, axis=1, keepdims=True) + 1e-12)
def paint(base, v, uv, t, W):
    S = base.shape[0]; c = base.astype(np.float32); px = (np.clip(uv, 0, .9999) * S).astype(int); vc = c[px[:, 1], px[:, 0]]; warm = lambda q: (q[..., 0] - q[..., 2] > 22) & (q[..., 0] >= q[..., 1]) & (q.max(-1) > 95)
    head = W[:, BONES.index('Head')] > .5; skin = warm(vc) & head & (v[:, 1] > 1.57); _, own = np.unique(np.round(v * 2e4).astype(np.int64), axis=0, return_inverse=True); own = own.ravel(); N = own.max() + 1; sk = np.zeros(N, bool); sk[own[skin]] = True
    e = own[np.concatenate([t[:, [0, 1]], t[:, [1, 2]], t[:, [2, 0]]])]; e = e[sk[e[:, 0]] & sk[e[:, 1]]]; _, lab = connected_components(sp.coo_matrix((np.ones(len(e)), (e[:, 0], e[:, 1])), (N, N)), False); size = np.bincount(lab[sk], minlength=lab.max() + 1)
    # ears are big pieces of their own; the specks are the tips of locks. Anything standing off the forehead goes too.
    small = sk[own] & (size[lab[own]] < 260); eye = np.array(EYES['arjun']); front = skin & (v[:, 1] > eye[1] + .022) & (v[:, 2] > 0); r = np.linalg.norm((v - [0, eye[1] + .01, -.02]) * [1, 1, .92], axis=1); 
    brow = front & (np.abs(v[:, 0]) < .055); base_r = np.percentile(r[brow], 30) if brow.sum() > 20 else 9; off = front & (r > base_r + .010); flag = (small | off).astype(np.float32); print('   specks', int(small.sum()), 'standing off', int(off.sum()), 'pieces', np.sort(size)[::-1][:8])
    P = raster(uv, t, np.concatenate([flag[:, None], W[:, BONES.index('Head')][:, None], v[:, 1:2]], 1), S); hair = ~warm(c) & (P[..., 1] > .5) & (P[..., 2] > 1.74) & (c.max(-1) < 90); dark = np.median(c[hair], 0); g = np.random.default_rng(3).normal(0, 1, (S // 4, S // 4)); g = np.asarray(Image.fromarray(g.astype(np.float32)).resize((S, S), 1)); m = np.nan_to_num(P[..., 0]) > .35; m &= (c.max(-1) > 70); c[m] = (dark * (1 + .18 * g[..., None]))[m]
    w = np.clip((c[..., 0] - c[..., 2] - 10) / 22, 0, 1) * np.clip((c.max(-1) - 50) / 40, 0, 1) * np.clip((c[..., 1] - c[..., 2] + 4) / 8, 0, 1) * (np.nan_to_num(P[..., 1]) + np.nan_to_num((P[..., 2] > 1.45)) > .3); from scipy.ndimage import gaussian_filter; w = gaussian_filter(w.astype(np.float32), 1.5)[..., None]; c = c * (1 - w) + w * 255 * (c / 255) ** 1.18 * [.83, .70, .60]; return np.clip(c, 0, 255).astype(np.uint8)
if __name__ == '__main__':
    v, n, uv, t, W, J = body('arjun'); g = glb.load(f'{HERE}/heroes/arjun.glb'); base = np.asarray(g[4]); img = paint(base, v, uv, t, W); rough = np.asarray(g[5].resize((2048, 2048), 1))[..., 1]; small = np.asarray(Image.fromarray(img).resize((2048, 2048), 1)); Image.fromarray(np.dstack([small, np.clip((255 - rough.astype(float)) * .92, 20, 170).astype(np.uint8)])).save(f'{RES}/Textures/hero_arjun.png'); g[6].resize((1024, 1024), 1).save(f'{RES}/Textures/hero_arjun_nor_gl.png')
    V, N, U, T, W2 = thin(v, n, uv, t, W, 52000); V, N = pose(V, N, W2, J); V[:, 1] -= V[:, 1].min(); q = np.concatenate([V, N, U * [1, -1] + [0, 1], np.ones((len(V), 2))], 1).astype('<f4'); h = dict(parts=[dict(name='Body', wheel='', pivot=[0, 0, 0], verts=len(V), indices=int(T.size), subs=[0, int(T.size)], skin=False)], materials=[dict(name='Hero', map='hero_arjun', color=[1, 1, 1, 1], metal=0, rough=.6, cut=False)], bones=[]); f = f'{RES}/Models/stand_arjun.bytes'; open(f, 'wb').write((json.dumps(h) + '\n').encode() + q.tobytes() + T.astype('<i4').tobytes()); print(os.path.getsize(f) // 1024, 'KB'); np.savez('/tmp/heroes/stand.npz', v=V, n=N, uv=U, t=T)

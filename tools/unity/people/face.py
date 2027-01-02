"""Arjun's face put right. Meshy hung a lock of hair over his right eye, ran the brows together and left curls skin-coloured.
His right half becomes the mirror of the good left half, the lock is lifted clear of the brow, and whatever stands off the skin is hair."""
import numpy as np; from scipy.spatial import cKDTree; from raster import raster
Y0, Y1, WIDE = 1.664, 1.752, .066
def terms(x, y): x = np.abs(x) / .05; y = (y - 1.715) / .04; return np.stack([1 + 0 * x, x * x, x ** 4, y, y * y, y * x * x], -1)
def skin_plane(v, n):
    """The bare forehead and temples as one smooth sheet: the low side of everything that faces ahead there."""
    m = (v[:, 0] < .012) & (v[:, 0] > -.058) & (v[:, 1] > 1.700) & (v[:, 1] < 1.752) & (v[:, 2] > .015) & (n[:, 2] > .35); p = v[m]; A = terms(p[:, 0], p[:, 1]); z = p[:, 2]; w = np.ones(len(p))
    for _ in range(60): k = np.linalg.lstsq(A * w[:, None], z * w, rcond=None)[0]; r = z - A @ k; w = np.where(r > .0015, .05, np.where(r < -.004, .25, 1.))
    print('   forehead fits', np.round(np.std(r[np.abs(r) < .003]) * 1000, 2), 'mm on', int((np.abs(r) < .003).sum()), 'of', len(p)); return k
def split(v, t): return v[t].mean(1)
def shape(v, n, uv, t, W):
    """Returns the mended figure and, for every corner, whether it is hair standing on the face (1), bare face (2) or neither (0)."""
    k = skin_plane(v, n); F = lambda p: terms(p[:, 0], p[:, 1]) @ k; x, y, z = v.T; zone = (np.abs(x) < WIDE) & (y > Y0) & (y < Y1) & (z > .012); brow = y > 1.700
    # Below the brows the good half itself says where the skin is: its front-most surface as a height map, turned over for the other side.
    c = v[t].mean(1); g = np.cross(v[t[:, 1]] - v[t[:, 0]], v[t[:, 2]] - v[t[:, 0]]); q = np.where((c[:, 0] < .004) & (c[:, 0] > -WIDE - .01) & (c[:, 1] > Y0 - .02) & (c[:, 1] < 1.712) & (c[:, 2] > 0))[0]; H = np.full((140, 180), np.nan); st = .0005; x0, y0 = -WIDE - .01, Y0 - .02
    for m in q:
        A, B, C = v[t[m]]; D = (B[0] - A[0]) * (C[1] - A[1]) - (C[0] - A[0]) * (B[1] - A[1])
        if abs(D) < 1e-12: continue
        i0, i1 = (int((f(A[0], B[0], C[0]) - x0) / st) for f in (min, max)); j0, j1 = (int((f(A[1], B[1], C[1]) - y0) / st) for f in (min, max)); X, Y = np.meshgrid(x0 + st * np.arange(max(0, i0), min(180, i1 + 2)), y0 + st * np.arange(max(0, j0), min(140, j1 + 2)))
        w1 = ((X - A[0]) * (C[1] - A[1]) - (C[0] - A[0]) * (Y - A[1])) / D; w2 = ((B[0] - A[0]) * (Y - A[1]) - (X - A[0]) * (B[1] - A[1])) / D; ok = (w1 > -.02) & (w2 > -.02) & (w1 + w2 < 1.02); Z = np.where(ok, A[2] + w1 * (B[2] - A[2]) + w2 * (C[2] - A[2]), np.nan); s = np.s_[max(0, j0):max(0, j0) + X.shape[0], max(0, i0):max(0, i0) + X.shape[1]]; H[s] = np.fmax(H[s], Z)
    ref = H[np.clip(((y - y0) / st).round().astype(int), 0, 139), np.clip(((-np.abs(x) - x0) / st).round().astype(int), 0, 179)]; f = F(v); b = np.clip((y - 1.698) / .006, 0, 1); f = np.where(np.isfinite(ref), f * b + np.nan_to_num(ref) * (1 - b), f); lift = z - f; near = np.where(((np.abs(x) < .034) & (y < 1.745)) | ((np.abs(x) < .053) & (y < 1.712)), .006, .0032); near = np.where(y < 1.698, np.where(x < .002, .1, .005), near); inner = np.abs(x) < np.where(y < 1.698, .056, WIDE); kind = np.zeros(len(v), np.int8); kind[zone & inner & (lift <= near) & (n[:, 2] > -.2)] = 2; kind[zone & (lift > near)] = 1
    right = x > 0; gone = right & (kind == 2) & (y < 1.742); keep = ~gone[t].all(1); t1 = t[keep]
    # The lock: as long as it was, but ending above the brow.
    lock = right & (kind == 1) & (x < .058); v2 = v.copy(); a, b_ = Y0 - .004, 1.765; v2[lock, 1] = np.where(y[lock] < b_, 1.7165 + (y[lock] - a) * (b_ - 1.7165) / (b_ - a), y[lock])
    L = lambda p: np.linalg.norm(p[t1] - p[t1[:, [1, 2, 0]]], axis=2).max(1); t1 = t1[L(v2) < 1.8 * L(v) + .001]
    # The good half, turned over.
    g = (kind == 2) & (x <= .0006) & (y < 1.750); near2 = (x < .012) & (x > -.068) & (y > Y0 - .012) & (y < 1.752) & (z > .004) & (kind != 1); tg = t[g[t].any(1) & near2[t].all(1)]; u = np.unique(tg); at = np.full(len(v), -1); at[u] = np.arange(len(u)) + len(v); nv = v[u] * [-1, 1, 1]; nn = n[u] * [-1, 1, 1]; old = right & (kind == 2); O = cKDTree(v[old][:, :2]); d, i = O.query(nv[:, :2], 4); oz = v[old][i, 2].mean(1); e = np.clip((nv[:, 1] - Y0) / .010, 0, 1); e = np.minimum(e, np.clip((.056 - nv[:, 0]) / .006, 0, 1)); e[d[:, 0] > .003] = 1; nv[:, 2] = nv[:, 2] * e + oz * (1 - e) + .0005 * e
    # And at the nose's ridge both halves meet.
    return np.concatenate([v2, nv]), np.concatenate([n, nn]), np.concatenate([uv, uv[u]]), np.concatenate([t1, at[tg][:, [0, 2, 1]]]), np.concatenate([W, W[u][:, MIRROR]]), np.concatenate([kind, np.full(len(u), 2, np.int8)]), k
from hero import BONES; MIRROR = [BONES.index(b[:-2] + ('_R' if b.endswith('_L') else '_L') if b[-2] == '_' else b) for b in BONES]
def skinny(c): return (c[..., 0] > 78) & (c[..., 0] - c[..., 2] > 16) & (c[..., 0] >= c[..., 1])
def paint(base, v, uv, t, W, kind, heads):
    """base: uint8 picture. Changes only what belongs to the head."""
    S = base.shape[0]; keep = W[:, heads].sum(1) > .3; T = t[keep[t].all(1)]; P = raster(uv, T, np.concatenate([v, (kind == 1)[:, None], (kind == 2)[:, None]], 1), S); I = np.where(np.isfinite(P[..., 0])); x, y, z, hair, bare = P[I].T; c = base[I].astype(np.float32); dark = np.array([25, 22, 31.]); rng = np.random.default_rng(4); grain = 1 - .12 * rng.random((len(x), 1))
    good = (bare > .9) & skinny(c) & (np.abs(x) < .03) & (y > 1.716) & (x < 0); tone = np.median(c[good], 0); print('   skin', tone.round(), len(x), 'texels')
    k = (hair > .35) & skinny(c); c[k] = (dark * grain[k])                                             # strands are hair, every one
    k = (bare > .5) & (y > 1.7165) & (np.abs(x) < .050) & ~skinny(c); c[k] = tone                       # no stray hair printed on bare skin
    a = np.clip((.0125 - np.abs(x)) / .005, 0, 1)[:, None] * ((bare > .5) & (y > 1.695))[:, None]; c = c * (1 - a) + tone * a   # two brows
    k = skinny(c) & (((np.abs(x) > .060) & (y > 1.60) & (y < 1.657) & (z < .02)) | (y > 1.750) | ((np.abs(x) > .050) & (y > 1.712))); c[k] = dark * grain[k]
    s = np.clip((c[:, 0] - c[:, 2] - 14) / 26, 0, 1) * np.clip((c[:, 0] - 60) / 60, 0, 1) * (1 - np.clip((c[:, 2] - c[:, 1]) / 20, 0, 1)); s = s[:, None]; c = c * (1 - s) + c * np.array([.80, .68, .60]) * s   # the brown of the drawing
    out = base.copy(); out[I] = np.clip(c, 0, 255).astype(np.uint8); return out

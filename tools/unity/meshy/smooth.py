"""Takes the lumps of a scan out of sheet metal: finds the narrow gaps between panels, fills them, and evens out the shading, keeping real creases."""
import numpy as np, wrap; from scipy.sparse import csr_matrix, diags
V = np.array
def graph(v, t):
    e = np.concatenate([t[:, [0, 1]], t[:, [1, 2]], t[:, [2, 0]]]); A = csr_matrix((np.ones(2 * len(e)), (np.r_[e[:, 0], e[:, 1]], np.r_[e[:, 1], e[:, 0]])), (len(v),) * 2); A.data[:] = 1; return A
def normals(v, t): f = np.cross(v[t[:, 1]] - v[t[:, 0]], v[t[:, 2]] - v[t[:, 0]]); n = np.zeros_like(v); [np.add.at(n, t[:, k], f) for k in range(3)]; return wrap.unit(n)
def sheetmetal(v, t, reach=.013, deep=.0010, centre=True):
    """Returns (smoothed corners, even shading, how much of a gap each corner lies in 0..1)."""
    A = graph(v, t).tocoo(); i, j = A.row, A.col; n = len(v); ln = np.linalg.norm(v[i] - v[j], axis=1); h = np.median(ln); rings = int(np.clip(round(reach / h), 1, 5)); deg = np.maximum(np.bincount(i, minlength=n), 1)[:, None]; mean = lambda q: np.stack([np.bincount(i, q[j, k], n) for k in range(q.shape[1])], 1) / deg; N0 = normals(v, t); S = v.copy(); m = N0.copy(); seam = np.abs(v[:, 0]) < 1e-4
    for _ in range(int(np.clip((.022 / h) ** 2, 4, 40))): S = .4 * S + .6 * mean(S); S[seam, 0] = 0
    for _ in range(int(np.clip((.016 / h) ** 2, 4, 30))): m = .4 * m + .6 * mean(m)
    m = wrap.unit(m); hgt = ((v - S) * m).sum(1); top = hgt.copy()
    for _ in range(rings): q = top.copy(); np.maximum.at(q, i, top[j]); top = q
    for _ in range(rings): q = top.copy(); np.minimum.at(q, i, top[j]); top = q
    gap = np.clip(top - hgt, 0, None); gap[seam] = 0; line = np.clip((gap - deep) / (deep * 1.3), 0, 1); w = v + m * gap[:, None] * (gap < .03)[:, None]; near = np.clip(gap / deep, 0, 1)
    for _ in range(rings + 1): near = np.maximum(near, .8 * np.bincount(i, near[j], n) / deg[:, 0])
    for _ in range(4): w = w + (mean(w) - w) * (.7 * near)[:, None]; w[seam, 0] = 0
    # shading: each corner agrees with neighbours that already face nearly the same way
    b = normals(w, t)
    for r in range(26):
        c = (b[i] * b[j]).sum(1); k = np.exp(-np.clip(1 - c, 0, 2) / (.030 if r < 12 else .012)); q = np.stack([np.bincount(i, b[j, x] * k, n) for x in range(3)], 1) + b * .5; b = wrap.unit(q); b[seam, 0] *= .0 if False else 1
    b[seam & (np.abs(b[:, 0]) < .5), 0] = 0; return w, wrap.unit(b), line
def calm(v, t, n, rounds=10, tight=.010):
    """Evens the shading among neighbours that already agree; gaps and creases stay."""
    A = graph(v, t).tocoo(); i, j = A.row, A.col; b = n.copy()
    for _ in range(rounds): c = (b[i] * b[j]).sum(1); k = np.exp(-np.clip(1 - c, 0, 2) / tight); b = wrap.unit(np.stack([np.bincount(i, b[j, x] * k, len(v)) for x in range(3)], 1) + b * .5)
    return b
def sample(pos, nor, v, t, val, n):
    """A per-corner value of the full body at spots near its surface."""
    from scipy.spatial import cKDTree
    fv, ft, own = v, t, np.arange(len(t)); z = np.zeros_like(v)
    for _ in range(10):
        if np.linalg.norm(fv[ft] - fv[np.roll(ft, 1, 1)], axis=2).max() <= .012: break
        fv, z, ft, o = wrap.refine(fv, z, ft, None, .012); own = own[o]
    c, f = fv[ft].mean(1), wrap.faces(fv, ft); d, j = cKDTree(c).query(pos, k=8, workers=-1); sc = d + .03 * np.clip(.7 - (f[j] * nor[:, None]).sum(2), 0, 2); j = own[j[np.arange(len(j)), sc.argmin(1)]]; A, B, C = (v[t[j, k]] for k in range(3)); e0, e1, e2 = B - A, C - A, pos - A; d00, d01, d11, d20, d21 = (e0 * e0).sum(1), (e0 * e1).sum(1), (e1 * e1).sum(1), (e2 * e0).sum(1), (e2 * e1).sum(1); de = np.maximum(d00 * d11 - d01 * d01, 1e-16); b = np.clip((d11 * d20 - d01 * d21) / de, 0, 1); g = np.clip((d00 * d21 - d01 * d20) / de, 0, 1); k = np.maximum(b + g, 1); b, g = (b / k)[:, None], (g / k)[:, None]; return val[t[j, 0]] * (1 - b - g) + val[t[j, 1]] * b + val[t[j, 2]] * g

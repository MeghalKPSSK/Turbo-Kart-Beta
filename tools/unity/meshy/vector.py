"""Turns the borders between materials into drawn lines: straights, corners and clean curves, and cuts the body exactly along them."""
import numpy as np; from scipy import ndimage as N; from scipy.spatial import cKDTree; from scipy.sparse import coo_matrix; from scipy.sparse.csgraph import connected_components; from skimage.measure import find_contours; from shapely.geometry import Polygon; from shapely import contains_xy
import wrap; V = np.array; VW = ('side', 'top', 'front', 'rear')
def bez(P, u): u = u[:, None]; return (1 - u) ** 3 * P[0] + 3 * u * (1 - u) ** 2 * P[1] + 3 * u * u * (1 - u) * P[2] + u ** 3 * P[3]
def curve(p, tol):
    """The fewest clean strokes through these points (a straight one whenever it fits)."""
    a, b = p[0], p[-1]; d = b - a; L = np.linalg.norm(d)
    if len(p) < 3 or L < 1e-9 and len(p) < 6: return [V([a, b])]
    if L > 1e-9:
        off = np.abs((p - a) @ V([-d[1], d[0]])) / L
        if off.max() < tol * (.55 if L < .25 else .8): return [V([a, b])]
    s = np.r_[0, np.cumsum(np.linalg.norm(np.diff(p, axis=0), axis=1))]; u = s / s[-1]
    for _ in range(4):
        B = np.stack([(1 - u) ** 3, 3 * u * (1 - u) ** 2, 3 * u * u * (1 - u), u ** 3], 1); R = p - B[:, [0]] * a - B[:, [3]] * b; c = np.linalg.lstsq(B[:, 1:3], R, rcond=None)[0]; P = V([a, c[0], c[1], b]); q = bez(P, u); uu = np.linspace(0, 1, 200); u = uu[cKDTree(bez(P, uu)).query(p)[1]]; u = np.maximum.accumulate(u)
    err = np.linalg.norm(bez(P, uu)[cKDTree(bez(P, uu)).query(p)[1]] - p, axis=1)
    bulge_ = cKDTree(p).query(bez(P, uu))[0].max()
    if err.max() < tol and bulge_ < tol * 1.3 + .004: m = max(3, int(np.ceil(s[-1] / .035)) + 1); return [bez(P, np.linspace(0, 1, m))]
    i = int(np.clip(err.argmax(), 2, len(p) - 3)); return curve(p[:i + 1], tol) + curve(p[i:], tol) if len(p) > 5 else [p]
def stroke(c, tol, arm=.030, sharp=38):
    """A closed outline as clean strokes, keeping its real corners."""
    c = c[:-1] if np.allclose(c[0], c[-1]) else c; L = np.linalg.norm(c - np.roll(c, 1, 0), axis=1).sum(); n = max(24, int(L / .004)); s = np.r_[0, np.cumsum(np.linalg.norm(np.diff(np.r_[c, c[:1]], axis=0), axis=1))]; g = np.linspace(0, s[-1], n, endpoint=False); cc = np.r_[c, c[:1]]; p = np.stack([np.interp(g, s, cc[:, j]) for j in (0, 1)], 1); h = s[-1] / n; p = N.gaussian_filter1d(p, .006 / h, axis=0, mode='wrap'); k = int(np.clip(min(arm, L / 9) / h, 2, n // 5))
    def side_(sg): q = np.stack([np.roll(p, -sg * j, 0) for j in range(1, k + 1)]).mean(0) - p; return wrap.unit(q)
    turn = np.degrees(np.arccos(np.clip((-side_(-1) * side_(1)).sum(1), -1, 1))); m = (turn >= N.maximum_filter1d(turn, 2 * k + 1, mode='wrap')) & (turn > sharp); i = np.flatnonzero(m); i = i[np.r_[True, np.diff(i) > k // 2]] if len(i) else i
    if len(i) < 2: i = V(sorted({0, n // 3, 2 * n // 3})) if len(i) == 0 else V([i[0], (i[0] + n // 2) % n]); i.sort()
    # corners move out to where their two straights would meet
    out = []
    for a, b in zip(i, np.r_[i[1:], i[0] + n]): out += [q[:-1] for q in curve(p[np.arange(a, b + 1) % n], tol)]
    return np.concatenate(out)
def groups(t, lab, pairs): i, j = pairs; k = lab[i] == lab[j]; return connected_components(coo_matrix((np.ones(k.sum()), (i[k], j[k])), (len(t), len(t))), directed=False)
def tidy(v, t, lab, pairs, keep):
    """Specks take the colour around them."""
    area = np.linalg.norm(np.cross(v[t[:, 1]] - v[t[:, 0]], v[t[:, 2]] - v[t[:, 0]]), axis=1) / 2; i, j = pairs
    for _ in range(3):
        n, g = groups(t, lab, pairs); A = np.bincount(g, area, n); cl = np.zeros(n, int); cl[g] = lab; small = A < np.where(cl >= 4, .0007, .0045); small[np.unique(g[keep])] = False; m = lab[i] != lab[j]
        if not small.any(): break
        W = np.zeros((n, 6)); np.add.at(W, (g[i[m]], lab[j[m]]), 1); np.add.at(W, (g[j[m]], lab[i[m]]), 1); to = W.argmax(1); ch = small[g] & (W.sum(1)[g] > 0); lab = np.where(ch, to[g], lab)
    return lab
def sharpen(s, hv, ht, lab, pairs, views, hard):
    """s: a Skin whose .mat holds the class. Recuts every border that can be seen from one side."""
    c, f = hv[ht].mean(1), wrap.faces(hv, ht); area = np.linalg.norm(np.cross(hv[ht[:, 1]] - hv[ht[:, 0]], hv[ht[:, 2]] - hv[ht[:, 0]]), axis=1) / 2; n, g = groups(ht, lab, pairs); cl = np.zeros(n, int); cl[g] = lab; face = np.stack([f[:, w.ax[2]] * w.sg * np.where(w.seen(c), 1, 0) for w in views.values()], 1); face[:, 1] *= 1.02; best = face.argmax(1); jobs = []; free = ~hard
    for a in range(n):
        if cl[a] == 0: continue
        m = (g == a) & free; A = area[m].sum()
        if A < 2e-4: continue
        S = V([(area[m] * np.clip(face[m, k], 0, 1)).sum() for k in range(4)]); k = S.argmax()
        if S[k] > .62 * S.sum() or cl[a] >= 4 and S[k] > .45 * S.sum(): jobs.append((cl[a], A, VW[k], m, m, False))
        else: jobs += [(cl[a], A, VW[k], m, m & (best == k), True) for k in range(4) if S[k] > .12 * S.sum()]
    jobs.sort(key=lambda j: (j[0] >= 4, -j[1])); tree = cKDTree(c); cell = .004; done = 0
    for L, A, nm, m, mine, part in jobs:
        w = views[nm]; ia, ib = w.ax[:2]; p = c[m][:, [ia, ib]]; tol = .004 if L >= 4 else .008; lo = p.min(0) - .05; sh = tuple(((p.max(0) + .05 - lo) / cell).astype(int) + 2); M = np.zeros(sh, bool); ok = face[m][:, VW.index(nm)] > .05; ij = ((p[ok] - lo) / cell).astype(int); M[ij[:, 0], ij[:, 1]] = True
        mid_ = ib == 0 or ia == 0; pad = 12; M = np.pad(M, pad); M = N.binary_closing(M, iterations=3)
        if mid_:   # half a shape: reflect it so the middle line is no border
            ax_ = 0 if ia == 0 else 1; z = int(round((0 - lo[ax_]) / cell)) + pad; M_ = np.moveaxis(M, ax_, 0); z = max(z, 0); q = min(z, M_.shape[0] - z); M_[z - q:z] = M_[z:z + q][::-1]; M = np.moveaxis(M_, 0, ax_)
        F = N.gaussian_filter(M.astype(float), .0045 / cell if L >= 4 else .007 / cell); ring = []
        for r in find_contours(F, .5):
            if len(r) < 12: continue
            q = (r - pad + .5) * cell + lo
            if abs(Polygon(q).area) < (.0004 if L >= 4 else .0014): continue
            ring.append(stroke(q, tol))
        if not ring: continue
        bad = [q for q in ring if not Polygon(q).is_valid]
        if bad: print('   crossing outline', nm, L, [len(q) for q in bad])
        poly = Polygon()
        for q in ring: poly = poly.symmetric_difference(Polygon(q).buffer(0))
        own = cKDTree(c[mine]); near = lambda x, nn, R=.09: (nn[:, w.ax[2]] * w.sg > -.3) & (own.query(x, distance_upper_bound=R)[0] < R)
        for q in ring: s.cut(nm, q, near)
        x, nn = s.mid(), s.face(); zone = near(x, nn, .05) & w.seen(x, .015); inside = contains_xy(poly.buffer(1e-5), x[:, ia], x[:, ib])
        if part: d = nn[:, [u.ax[2] for u in views.values()]] * V([u.sg for u in views.values()]); zone &= d[:, VW.index(nm)] >= d.max(1) - .03
        back = zone & ~inside & (s.mat == L); s.mat[zone & inside & (own.query(x)[0] < .045)] = L
        if back.any(): other = (lab != L) & (lab < 4); ot = cKDTree(c[other]); s.mat[back] = lab[other][ot.query(x[back])[1]]
        done += len(ring)
    return done

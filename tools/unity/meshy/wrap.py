"""Lays a design sheet onto its body: each drawing is nudged until its lines sit on the body's own creases, every patch of skin is given one
material with borders that prefer real edges, and those borders are then cut into the body as smooth lines."""
import numpy as np, maxflow; from scipy import ndimage as N; from scipy.spatial import cKDTree; from scipy.sparse import coo_matrix, csr_matrix, diags; from scipy.optimize import minimize
V = np.array; AX = dict(side=(2, 1, 0, 1), top=(2, 0, 1, 1), front=(0, 1, 2, 1), rear=(0, 1, 2, -1)); CELL = .005; PAD = .12
def unit(f): return f / np.maximum(np.linalg.norm(f, axis=-1, keepdims=True), 1e-12)
def faces(v, t): return unit(np.cross(v[t[:, 1]] - v[t[:, 0]], v[t[:, 2]] - v[t[:, 0]]))
class View:
    """One flat look at the (half) body, and the drawing that belongs to it. Everything in metres: p = (a, b), a from the nose back or out from the middle, b up or out."""
    def __init__(s, name, v, t, skip, L, H, W):
        s.name = name; s.size = V(dict(side=(L, H), top=(L, W), front=(W, H), rear=(W, H))[name]); s.L = L; s.sg = AX[name][3]; s.ax = AX[name]; c, f = v[t].mean(1), faces(v, t); s.shape = tuple(((s.size + 2 * PAD) / CELL).astype(int) + 2); p = s.at(c); s.best = np.full(s.shape, -1, int); z = c[:, s.ax[2]] * s.sg; z = np.where(skip, -99, z); ij = s.ij(p); q = np.lexsort((z, ij[:, 1], ij[:, 0])); s.best[ij[q, 0], ij[q, 1]] = q; s.best[(s.best >= 0) & skip[s.best]] = -1
        hole = s.best < 0; d, i = N.distance_transform_edt(hole, return_indices=True); s.best = np.where(d < 2.5, s.best[tuple(i)], -1); s.z = np.where(s.best >= 0, z[s.best], -99)
        pad_ = np.pad(s.z, 1, constant_values=-99); pb = np.pad(s.best, 1, constant_values=-1); Zs = np.stack([pad_[1 + a:pad_.shape[0] - 1 + a, 1 + b:pad_.shape[1] - 1 + b] for a in (-1, 0, 1) for b in (-1, 0, 1)]); Bs = np.stack([pb[1 + a:pb.shape[0] - 1 + a, 1 + b:pb.shape[1] - 1 + b] for a in (-1, 0, 1) for b in (-1, 0, 1)]); m = Zs.argmax(0); up = np.take_along_axis(Zs, m[None], 0)[0]; near = (Zs > up - .03).sum(0) >= 3; k = (up - s.z > .025) & near; s.best = np.where(k, np.take_along_axis(Bs, m[None], 0)[0], s.best); s.z = np.where(k, up, s.z); s.n = np.where((s.best >= 0)[..., None], f[s.best], 0.)
    def at(s, q): a, b = s.ax[:2]; return np.stack([s.L / 2 - q[:, 2] if a == 2 else q[:, 0], q[:, 1] if b == 1 else q[:, 0]], 1)
    def ij(s, p): return np.clip(((p + PAD) / CELL).astype(int), 0, V(s.shape) - 1)
    def seen(s, q, slack=.03): i = s.ij(s.at(q)); return q[:, s.ax[2]] * s.sg > s.z[i[:, 0], i[:, 1]] - slack
    def creases(s):
        n = N.gaussian_filter(s.n, (1.2, 1.2, 0)); g = np.zeros(s.shape); ga, gb = np.zeros(s.shape), np.zeros(s.shape)
        for k in range(3): a, b = np.gradient(n[..., k]); ga += a * a; gb += b * b; g += a * a + b * b
        z = np.where(s.z < -50, s.z[s.z > -50].min() - .3, s.z); a, b = np.gradient(N.gaussian_filter(z, 1)); jump = np.hypot(a, b) > .018; g = np.sqrt(g); return g, ga >= gb, jump
    def fit(s, k, c, pins=None):
        """k: the drawing's classes, c: the drawing. Finds the smooth nudge that puts its lines on the creases."""
        hh, ww = k.shape; half = s.name in ('front', 'rear'); big = N.zoom(c, (hh / c.shape[0], ww / c.shape[1]), order=1)[:hh, :ww]; line = (N.grey_closing(big, size=(13, 13)) - big > 22) | (k != N.maximum_filter(k, 3)); line &= N.maximum_filter(k, 9) != 4; gy, gx = np.gradient(N.gaussian_filter(line.astype(float), 2)); y, x = np.nonzero(line); rng = np.random.default_rng(1); o = rng.permutation(len(y))[:14000]; y, x = y[o], x[o]
        p = s.pix2m(x, y, k.shape); J = N.gaussian_filter(line.astype(float), 1); jxx, jyy, jxy = (N.gaussian_filter(q, 4)[y, x] for q in (gx * gx, gy * gy, gx * gy)); steep = jxx >= jyy; sure = np.abs(jxx - jyy) / (jxx + jyy + 1e-9); g, along, jump = s.creases(); top_ = g >= N.maximum_filter(g, 3) * .97; strong = (g > max(.12, np.quantile(g[s.best >= 0], .88))) & top_ | jump
        T = []
        for w in (along, ~along): e = strong & N.binary_dilation(w & strong, iterations=1); T.append(N.distance_transform_edt(~e) * CELL)
        grid = V([max(3, int(round(x / .34)) + 1) for x in s.size]); u = np.clip(p / s.size, 0, 1) * (grid - 1); i = np.minimum(u.astype(int), grid - 2); f = u - i; rows, cols, w_ = [], [], []
        for da in (0, 1):
            for db in (0, 1): rows.append(np.arange(len(p))); cols.append((i[:, 0] + da) * grid[1] + i[:, 1] + db); w_.append((f[:, 0] if da else 1 - f[:, 0]) * (f[:, 1] if db else 1 - f[:, 1]))
        def spread(q):
            u = np.clip(q / s.size, 0, 1) * (grid - 1); i = np.minimum(u.astype(int), grid - 2); f = u - i; r_, c_, w = [], [], []
            for da in (0, 1):
                for db in (0, 1): r_.append(np.arange(len(q))); c_.append((i[:, 0] + da) * grid[1] + i[:, 1] + db); w.append((f[:, 0] if da else 1 - f[:, 0]) * (f[:, 1] if db else 1 - f[:, 1]))
            return csr_matrix((np.concatenate(w), (np.concatenate(r_), np.concatenate(c_))), (len(q), grid.prod()))
        if pins is not None: Bp, Dp = spread(pins[0]), pins[1] - pins[0]
        B = csr_matrix((np.concatenate(w_), (np.concatenate(rows), np.concatenate(cols))), (len(p), grid.prod())); idx = np.arange(grid.prod()).reshape(grid); E = np.concatenate([np.stack([idx[1:].ravel(), idx[:-1].ravel()], 1), np.stack([idx[:, 1:].ravel(), idx[:, :-1].ravel()], 1)]); d = np.zeros(2 * grid.prod()); s.grid = grid
        for tau, lam in ((.16, 14), (.10, 6), (.06, 3), (.035, 1.5)):
            R = [np.minimum(N.gaussian_filter(q, 2), tau) for q in T]; G = [np.gradient(r, CELL) for r in R]
            def loss(d):
                D = d.reshape(-1, 2); q = p + B @ D; x_ = ((q + PAD) / CELL - .5).T; val, ga = 0, np.zeros_like(q)
                for w, m in ((0, steep), (1, ~steep)):
                    wt = np.where(m, .5 + .5 * sure, .5 - .5 * sure); r = N.map_coordinates(R[w], x_, order=1, mode='nearest'); val += (wt * r).sum(); ga += np.stack([wt * N.map_coordinates(G[w][j], x_, order=1, mode='nearest') for j in (0, 1)], 1)
                S = D[E[:, 0]] - D[E[:, 1]]; val = val / len(p) + lam * (S ** 2).sum() / len(E) + .15 * (D ** 2).sum() / len(D); g_ = B.T @ ga / len(p) + .3 * D / len(D); [np.add.at(g_, E[:, j], sg * 2 * lam * S / len(E)) for j, sg in ((0, 1), (1, -1))]
                if pins is not None: e_ = Bp @ D - Dp; val += 12 * (e_ ** 2).sum() / len(e_); g_ += Bp.T @ e_ * 24 / len(e_)
                return val, g_.ravel()
            d = minimize(loss, d, jac=True, method='L-BFGS-B', options=dict(maxiter=200)).x
        px = s.size[0] / ww * (2 if half else 1); edge = k != N.maximum_filter(k, 3); s.sure = np.clip(N.distance_transform_edt(~edge) * px / .045, .22, 1); near_lamp = N.distance_transform_edt(~np.isin(k, (4, 5))) * px < .05; s.sure[near_lamp] = 1; q_ = int(.030 / px) | 1; slim = (k == 0) & ~N.grey_opening((k == 0).astype(np.uint8), size=(2 * q_ + 1, 2 * q_ + 1)).astype(bool); s.sure[slim & N.binary_dilation(k == 3, iterations=2 * q_)] = 1.6
        s.d = d.reshape(*grid, 2); s.k = k; before = np.minimum(np.where(steep, N.map_coordinates(T[0], ((p + PAD) / CELL - .5).T, order=1), N.map_coordinates(T[1], ((p + PAD) / CELL - .5).T, order=1)), .1).mean(); q = p + B @ d.reshape(-1, 2); after = np.minimum(np.where(steep, N.map_coordinates(T[0], ((q + PAD) / CELL - .5).T, order=1), N.map_coordinates(T[1], ((q + PAD) / CELL - .5).T, order=1)), .1).mean(); return before, after, np.abs(s.d).max()
    def pix2m(s, x, y, shape):
        hh, ww = shape
        if s.name == 'side': return np.stack([x / ww * s.size[0], (1 - y / hh) * s.size[1]], 1)
        if s.name == 'top': return np.stack([x / ww * s.size[0], np.abs(1 - 2 * y / hh) * s.size[1]], 1)
        return np.stack([np.abs(2 * x / ww - 1) * s.size[0], (1 - y / hh) * s.size[1]], 1)
    def nudge(s, p): u = np.clip(p / s.size, 0, 1) * (s.grid - 1); return np.stack([N.map_coordinates(s.d[..., j], u.T, order=1, mode='nearest') for j in (0, 1)], 1)
    def read(s, q):
        """The drawing's class under points of the body."""
        p = s.at(q); r = p.copy()
        for _ in range(5): r = p - s.nudge(r)
        hh, ww = s.k.shape; u = r / s.size; x, y = (u[:, 0], 1 - u[:, 1]) if s.name == 'side' else (u[:, 0], .5 - u[:, 1] / 2) if s.name == 'top' else (.5 + u[:, 0] / 2, 1 - u[:, 1]); i = np.clip((y * hh).astype(int), 0, hh - 1), np.clip((x * ww).astype(int), 0, ww - 1); return s.k[i], s.sure[i]
def paint(v, t, views, fixed, K=6, stiff=1.6):
    """One class for every face of the full-detail body. fixed: -1, or a class that is already certain."""
    F = len(t); c, f = v[t].mean(1), faces(v, t); cost = np.zeros((F, K)); tot = np.zeros(F); u = (views['side'].L / 2 - c[:, 2]) / views['side'].L
    for nm, w in views.items():
        a, b, d, sg = w.ax; n = f[:, d] * sg; n = n * (1.1 * (u < .34) if nm == 'front' else 1.1 * (u > .66) if nm == 'rear' else .95 if nm == 'top' else 1); W = np.clip(n - .18, 0, 1) ** 1.6 * w.seen(c); k, ok = w.read(c); W = W * ok; lamp = np.isin(k, (4, 5)); W = W * np.where(lamp, 3 if nm in ('front', 'rear') else .7, 1); cost[np.arange(F), k] -= W; tot += W
    area = np.linalg.norm(np.cross(v[t[:, 1]] - v[t[:, 0]], v[t[:, 2]] - v[t[:, 0]]), axis=1) / 2; ar = (area / 5e-5)[:, None]; cost += tot[:, None]; cost[:, 1] += .02; cost = (cost + 1e-3) * ar; k = fixed >= 0; cost[k] = 4 * ar[k]; cost[k, fixed[k]] = 0
    e = np.sort(np.concatenate([t[:, [0, 1]], t[:, [1, 2]], t[:, [2, 0]]]), 1); own = np.tile(np.arange(F), 3); key = e[:, 0].astype(np.int64) * len(v) + e[:, 1]; o = np.argsort(key, kind='stable'); m = key[o][1:] == key[o][:-1]; i, j = own[o][:-1][m], own[o][1:][m]; ed = e[o][:-1][m]; ln = np.linalg.norm(v[ed[:, 0]] - v[ed[:, 1]], axis=1); turn = 1 - (f[i] * f[j]).sum(1); w = stiff * ln / .01 * (.06 + .94 * np.exp(-turn / .035))
    lab = cost.argmin(1); E = lambda l: cost[np.arange(F), l].sum() + (w * (l[i] != l[j])).sum(); best = E(lab)
    for _ in range(3):
        old = best
        for a in range(K):
            g = maxflow.Graph[float](F, len(i)); g.add_nodes(F); d0, d1 = cost[np.arange(F), lab].copy(), cost[:, a].copy(); A, Bc, C = w * (lab[i] != lab[j]), w * (lab[i] != a), w * (lab[j] != a)   # E(0,0) E(0,1) E(1,0); E(1,1)=0
            d1 = d1 + np.bincount(i, C - A, F); d1 = d1 + np.bincount(j, -C, F); g.add_edges(i, j, np.maximum(Bc + C - A, 0), np.zeros(len(i))); d0[lab == a] = 1e6; lo = np.minimum(d0, d1); g.add_grid_tedges(np.arange(F), d1 - lo, d0 - lo); g.maxflow(); new = np.where(g.get_grid_segments(np.arange(F)), a, lab)
            alt = np.where(g.get_grid_segments(np.arange(F)), lab, a); new = min((new, alt), key=E); q = E(new)
            if q < best: lab, best = new, q
        if old - best < 1e-3 * abs(old): break
    return lab, (i, j)
def fields(v, t, lab, K, soft=.007):
    """Per corner of the fine body and class: above 0 inside, below 0 outside, with the border rounded off over `soft` metres."""
    n = len(v); e = np.concatenate([t[:, [0, 1]], t[:, [1, 2]], t[:, [2, 0]]]); A = csr_matrix((np.ones(2 * len(e)), (np.r_[e[:, 0], e[:, 1]], np.r_[e[:, 1], e[:, 0]])), (n, n)); A.data[:] = 1; A = A + diags(np.ones(n)); P = diags(1 / np.asarray(A.sum(1)).ravel()) @ A; h = np.median(np.linalg.norm(v[e[:, 0]] - v[e[:, 1]], axis=1)); rounds = int(np.clip((soft / h) ** 2 * 2, 3, 25)); X = np.zeros((n, K)); deg = np.bincount(t.ravel(), minlength=n)
    for k in range(3): np.add.at(X, (t[:, k], lab), 1)
    X /= np.maximum(deg, 1)[:, None]
    Y = X
    for r in range(rounds * 3):
        Y = P @ Y
        if r == rounds - 1: S = Y
    w = np.clip((S[:, 4:].sum(1) * 6), 0, 1)
    for _ in range(3): w = P @ w
    return Y * (1 - w[:, None]) + S * w[:, None]
def even(v, t, h=.011):
    """The same surface with no edge longer than h."""
    n = np.zeros_like(v)
    for _ in range(12):
        if np.linalg.norm(v[t] - v[np.roll(t, 1, 1)], axis=2).max() <= h: break
        v, n, t, _ = refine(v, n, t, None, h)
    return v, t
def refine(v, n, t, flag, h=None):
    """Halves every flagged edge (or every edge over h); neighbours always agree."""
    e = np.sort(np.stack([t[:, [0, 1]], t[:, [1, 2]], t[:, [2, 0]]], 1), 2); key = e[..., 0].astype(np.int64) * len(v) + e[..., 1]; u, inv = np.unique(key, return_inverse=True); inv = inv.reshape(-1, 3); m = np.zeros(len(u), bool); a, b = u // len(v), u % len(v)
    if h: m = np.linalg.norm(v[a] - v[b], axis=1) > h
    else: m[inv[flag].ravel()] = True
    new = np.full(len(u), -1); new[m] = len(v) + np.arange(m.sum()); v2 = np.concatenate([v, (v[a[m]] + v[b[m]]) / 2]); n2 = np.concatenate([n, unit(n[a[m]] + n[b[m]])]); M = new[inv]; c = (M >= 0).sum(1); out = [t[c == 0]]; own = [np.flatnonzero(c == 0)]; q = np.flatnonzero(c == 3); T, X = t[q], M[q]; out += [np.stack([T[:, 0], X[:, 0], X[:, 2]], 1), np.stack([X[:, 0], T[:, 1], X[:, 1]], 1), np.stack([X[:, 2], X[:, 1], T[:, 2]], 1), X]; own += [q] * 4
    for r in range(3):
        R = lambda x: np.roll(x, -r, 1); q = np.flatnonzero((c == 1) & (M[:, r] >= 0)); T, X = R(t[q]), R(M[q]); out += [np.stack([T[:, 0], X[:, 0], T[:, 2]], 1), np.stack([X[:, 0], T[:, 1], T[:, 2]], 1)]; own += [q] * 2; q = np.flatnonzero((c == 2) & (M[:, r] < 0)); T, X = R(t[q]), R(M[q]); out += [np.stack([X[:, 1], T[:, 2], X[:, 2]], 1), np.stack([T[:, 0], T[:, 1], X[:, 1]], 1), np.stack([T[:, 0], X[:, 1], X[:, 2]], 1)]; own += [q] * 3
    return v2, n2, np.concatenate(out), np.concatenate(own)
def borders(v, n, t, hv, ht, lab, K, fine=(4, 5), soft=.004, step=.024):
    """Cuts the class borders into the light body (v, n, t). Returns it with a class a face."""
    X = fields(hv, ht, lab, K); tree = cKDTree(hv); hn = np.zeros_like(hv); f = np.cross(hv[ht[:, 1]] - hv[ht[:, 0]], hv[ht[:, 2]] - hv[ht[:, 0]]); [np.add.at(hn, ht[:, k], f) for k in range(3)]; hn = unit(hn)
    def look(q, m):
        d, i = tree.query(q, k=6 if soft < .005 else 24); w = np.exp(-(d / soft) ** 2) + 1e-9; w = w * np.clip((hn[i] * m[:, None]).sum(2), .02, 1); w /= w.sum(1, keepdims=True); return (X[i] * w[..., None]).sum(1)
    for lvl in range(3):
        D = look(v, n); k = D.argmax(1); mixed = (k[t].max(1) != k[t].min(1)); c = v[t].mean(1); cd = look(c, unit(n[t].mean(1))).argmax(1); mixed |= cd != k[t[:, 0]]; lamp = np.isin(k[t], fine).any(1) | np.isin(cd, fine); long_ = np.linalg.norm(v[t] - v[np.roll(t, 1, 1)], axis=2).max(1); v, n, t, _ = refine(v, n, t, mixed & (lamp & (long_ > .010) | (lvl < 2) & (long_ > step)))
    D = look(v, n); cls = np.full(len(t), -1); from car import split_own
    for L in np.argsort(-np.bincount(lab, minlength=K)):
        if not (lab == L).any(): continue
        d = D[:, L] - np.delete(D, L, 1).max(1); d[np.abs(d) < .06] = 0; d = np.where(d == 0, 0., d); res = split_own(v, n, t, d); nv, nn, nt, nd = res[:4]; own = res[4] if len(res) > 4 else None; add = len(nv) - len(v)
        if add > 0: a = cKDTree(v); nD = look(nv[len(v):], nn[len(v):]); D = np.concatenate([D, nD])
        cls = cls[own] if own is not None else cls; v, n, t = nv, nn, nt; s_ = nd[t].sum(1); cls[(cls < 0) & (s_ > 0)] = L
    m = cls < 0
    if m.any(): cls[m] = look(v[t[m]].mean(1), unit(n[t[m]].mean(1))).argmax(1)
    return v, n, t, cls

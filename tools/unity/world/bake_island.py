"""Bakes the island the game drives on: land carved for its roads, the roads with their heights, bridges and junctions,
every building, tree and place. Run paint_map.py first."""
import json, math
from pathlib import Path
import numpy as np, cv2
from scipy.spatial import cKDTree
from scipy.ndimage import map_coordinates
from roads import KINDS, smooth
HERE = Path(__file__).parent; OUT = HERE.parents[2] / 'UnityGame/Assets/Game/Resources/World'; world = json.loads((OUT / 'world.json').read_text())
M, W, H = world['metresPerPixel'], world['width'], world['height']; CX, CY = world['cityX'], world['cityY']; F = dict(np.load(HERE / 'fields.npz')); rng = np.random.default_rng(12)
G = lambda p: np.stack([(np.asarray(p, float)[..., 0] - CX) * M, (CY - np.asarray(p, float)[..., 1]) * M], -1)      # map pixels to metres: x east, z north
field = lambda n, x, z: map_coordinates(F[n], [CY - np.asarray(z) / M - .5, CX + np.asarray(x) / M - .5], order=1, mode='nearest')
# ---- the city that stands already
RX, RZ, BX, BZ = [22, 15, 15, 22, 15, 15, 22, 15, 22], [22, 15, 22, 15, 15, 22, 15, 22], [91, 77, 105, 84, 126, 84, 98, 77], [84, 112, 77, 98, 84, 119, 84]
def lay(r, b): a = [0.]; [a.append(a[-1] + r[i] / 2 + b[i] + r[i + 1] / 2) for i in range(len(b))]; return np.array(a) - a[-1] / 2
rx, rz = lay(RX, BX), lay(RZ, BZ); EX, EZ = rx[-1], rz[-1]
hills = lambda x, z: 4.2 * np.sin(x / 165 + 1) * np.cos(z / 190) + 2.4 * np.sin((x + z * .6) / 118) + 1.4 * np.cos((x - z) / 74) + 9      # the city sits nine metres above the sea
outside = lambda x, z: np.hypot(np.maximum(np.abs(x) - EX, 0), np.maximum(np.abs(z) - EZ, 0))
cityness = lambda x, z: (lambda t: t * t * (3 - 2 * t))(np.clip((230 - outside(x, z)) / 156, 0, 1))
# ---- roads
WIDTH = {'Highways': 17, 'City roads': 13, 'Coastal roads': 11, 'Mountain roads': 11, 'Off-road trails': 7.5, 'Race circuits': 15}; ORDER = ['Off-road trails', 'City roads', 'Coastal roads', 'Mountain roads', 'Highways', 'Race circuits']; STEP = 8.
def even(p, step=STEP): d = np.r_[0, np.cumsum(np.linalg.norm(np.diff(p, axis=0), axis=1))]; n = max(2, int(round(d[-1] / step)) + 1); s = np.linspace(0, d[-1], n); return np.stack([np.interp(s, d, p[:, k]) for k in (0, 1)], 1)
pieces, taken, gates = [], set(), []
def gate(end, away, kind, name):
    """Brings a road that ran into the city to the end of one of its streets instead."""
    x, z = end; best = None
    for side, line, wide in (('N', rx, RX), ('S', rx, RX), ('E', rz, RZ), ('W', rz, RZ)):
        for i in range(1, len(line) - 1):
            if (side, i) in taken: continue
            s = 1 if side in 'NE' else -1; at = np.array([line[i], s * (EZ + 11)]) if side in 'NS' else np.array([s * (EX + 11), line[i]]); out = np.array([0, s]) if side in 'NS' else np.array([s, 0]); d = np.hypot(*(at + out * 90 - end)) + 60 * (1 - np.dot((end - at) / (np.hypot(*(end - at)) + 1e-6), out)) - (12 if wide[i] > 20 else 0)
            if best is None or d < best[0]: best = (d, side, i, at, out, wide[i])
    _, side, i, at, out, w = best; taken.add((side, i)); a = at + out * 72; L = np.hypot(*(end - a)) * .5; t = np.linspace(0, 1, 40)[:, None]; b0, b1, b2, b3 = a, a + out * L, end + away * L, end; curve = (1 - t) ** 3 * b0 + 3 * t * (1 - t) ** 2 * b1 + 3 * t * t * (1 - t) * b2 + t ** 3 * b3
    gates.append((side, i, len(pieces))); pieces.append([kind, 'gate ' + name, even(np.vstack([at, curve])), min(WIDTH[kind], w)])
for kind, group in KINDS.items():
    for name, pts in group.items():
        p = even(G(smooth(pts, 40))); clear = outside(p[:, 0], p[:, 1]) > 150; loop = np.allclose(p[0], p[-1]); near = outside(p[:, 0], p[:, 1]) < 76
        if not near.any(): pieces.append([kind, name, p, WIDTH[kind]]); continue
        runs = np.split(np.arange(len(p)), np.where(np.diff(clear.astype(int)) != 0)[0] + 1)
        for r in runs:
            if not clear[r[0]] or len(r) < 6: continue
            q = p[r]
            if r[0] > 0: gate(q[0], (q[0] - q[2]) / np.hypot(*(q[0] - q[2])), kind, name)
            if r[-1] < len(p) - 1: gate(q[-1], (q[-1] - q[-3]) / np.hypot(*(q[-1] - q[-3])), kind, name)
            pieces.append([kind, name, q, WIDTH[kind]])
for i, q in enumerate(pieces):
    for end in (0, -1):
        if end == 0 and q[1].startswith('gate'): continue
        rest = [(k, o[2]) for k, o in enumerate(pieces) if k != i]; e = q[2][end]; d, at = min(((np.hypot(*(o - e).T).min(), o[np.hypot(*(o - e).T).argmin()]) for _, o in rest), key=lambda t: t[0])
        if 9 < d < 75: q[2] = even(np.vstack([at[None], q[2]] if end == 0 else [q[2], at[None]]))
starts = np.r_[0, np.cumsum([len(q[2]) for q in pieces])]; P = np.vstack([q[2] for q in pieces]); N = len(P); rid = np.repeat(np.arange(len(pieces)), np.diff(starts)); wid = np.array([q[3] for q in pieces], float)[rid]; kinds = [q[0] for q in pieces]; tree = cKDTree(P)
land = field('height', P[:, 0], P[:, 1]); c = cityness(P[:, 0], P[:, 1]); wet = field('water', P[:, 0], P[:, 1]) > .5
base = np.where(wet, np.array([9 if k == 'Highways' else 5 for k in kinds])[rid], np.maximum(land, 4.)); base = base * (1 - c) + hills(P[:, 0], P[:, 1]) * c; h = base.copy()
sig = {'Highways': 9, 'Race circuits': 9, 'Off-road trails': 3}
def blur(v, s): k = np.exp(-np.arange(-3 * s, 3 * s + 1) ** 2 / (2. * s * s)); k /= k.sum(); return np.convolve(np.pad(v, 3 * s, mode='edge'), k, 'valid')
seg = [slice(starts[i], starts[i + 1]) for i in range(len(pieces))]
for i, s in enumerate(seg): h[s] = blur(h[s], sig.get(kinds[i], 5))
near = [np.array(q) for q in tree.query_ball_point(P, 26)]; cross = [q[(rid[q] != rid[k]) | (np.abs(q - k) > 12)] for k, q in enumerate(near)]; meets = np.array([len(q) > 0 for q in cross]); allnear = [near[k] for k in np.where(meets)[0]]; mi = np.where(meets)[0]
from scipy.sparse import coo_matrix
from scipy.sparse.csgraph import dijkstra
import time; clock = time.time(); tell = lambda *a: print(f'{time.time() - clock:5.0f}s', *a, flush=True)
steep = np.array([.13 if k in ('Mountain roads', 'Off-road trails') else .10 for k in kinds]); e1 = np.concatenate([np.arange(s.start, s.stop - 1) for s in seg]); far = np.array([(k, o) for k in range(N) for o in cross[k] if o > k]); ea = np.r_[e1, far[:, 0]]; eb = np.r_[e1 + 1, far[:, 1]]; ew = np.r_[steep[rid[e1]] * STEP, np.maximum(np.hypot(*(P[far[:, 0]] - P[far[:, 1]]).T), .3) * .035]
def level(v):
    """The nearest heights to these that are nowhere too steep, along the roads or across a junction."""
    out = []
    for sgn in (1, -1):
        q = v * sgn; q = q - q.min() + 1; g = coo_matrix((np.r_[ew, ew, q], (np.r_[ea, eb, np.full(N, N)], np.r_[eb, ea, np.arange(N)])), (N + 1, N + 1)).tocsr(); out.append((dijkstra(g, indices=N)[:N] + (v * sgn).min() - 1) * sgn)
    return (out[0] + out[1]) / 2
h = level(h)
for it in range(30):
    h[mi] = .5 * h[mi] + .5 * np.array([h[q].mean() for q in allnear])
    for s in seg: v = h[s]; v[1:-1] = v[1:-1] * .4 + .3 * (v[:-2] + v[2:])
h = np.maximum(level(h), 2.6); pin = np.clip((230 - outside(P[:, 0], P[:, 1])) / 120, 0, 1); pin = pin * pin * (3 - 2 * pin); h = h * (1 - pin) + hills(P[:, 0], P[:, 1]) * pin; 
def crest(v, r, turns=400):                                # humps are rounded off until a car at full speed stays down
    lim = {'Highways': .0021, 'Race circuits': .0021}.get(kinds[r], .0048) * STEP * STEP; v = v.copy()
    for _ in range(turns):
        c = v[:-2] - 2 * v[1:-1] + v[2:]; over = c < -lim
        if not over.any(): break
        v[1:-1][over] += (c[over] + lim) * .5
    return v
for _ in range(6):
    for i, s in enumerate(seg): h[s] = crest(h[s], i)
    h[mi] = .5 * h[mi] + .5 * np.array([h[q].mean() for q in allnear])
for i, s in enumerate(seg): h[s] = crest(h[s], i)
tell('levelled')
grade = max(np.abs(np.diff(h[s])).max() / STEP for s in seg)
# ---- junctions: where two roads touch, the closest pair of points of each meeting
join = []
for i in range(len(pieces)):
    a = np.arange(starts[i], starts[i + 1]); near2 = tree.query_ball_point(P[a], 16); found = {}
    for k, q in zip(a, near2):
        for o in q:
            j = rid[o]
            if j > i or (j == i and kinds[i] == 'Race circuits' and k == a[0] and o == a[-1]): found.setdefault(j, []).append((k, o, np.hypot(*(P[k] - P[o]))))
    for j, l in found.items():
        l.sort(); groups = [[l[0]]]
        for e in l[1:]: groups[-1].append(e) if e[0] - groups[-1][-1][0] < 12 else groups.append([e])
        for g in groups: join.append(min(g, key=lambda e: e[2])[:2])
for i in range(len(pieces)):                               # a dead end a few steps short of another road still joins it
    for k in (starts[i], starts[i + 1] - 1):
        if any(k in j for j in join): continue
        d, o = tree.query(P[k], 60, distance_upper_bound=60); o = [q for q, dd in zip(o, d) if np.isfinite(dd) and rid[q] != i]
        if o: join.append((k, o[0]))
comp = np.arange(len(pieces))
def root(a):
    while comp[a] != a: a = comp[a]
    return a
for a, b in join: comp[root(rid[a])] = root(rid[b])
for _, _, r in gates: comp[root(r)] = root(gates[0][2])
worst = max(((np.abs(np.diff(h[s])).max() / STEP, pieces[i][1], P[s][np.abs(np.diff(h[s])).argmax()].round()) for i, s in enumerate(seg)), key=lambda e: e[0]); print([(pieces[rid[a]][1], pieces[rid[b]][1], round(np.hypot(*(P[a] - P[b])), 1), round(h[a] - h[b], 1)) for a, b in join if np.hypot(*(P[a] - P[b])) > 12 or abs(h[a] - h[b]) > .5]); print('worst', worst, 'height gap at joins', round(max(abs(h[a] - h[b]) for a, b in join), 2)); print('pieces', len(pieces), 'points', N, 'km', round(N * STEP / 1000), 'joins', len(join), 'gates', len(gates), 'steepest', round(grade, 3), 'separate nets', len({root(a) for a in range(len(pieces))}), [pieces[a][1] for a in range(len(pieces)) if root(a) != root(gates[0][2])])
# ---- places: beside the nearest road, on ground levelled for them
RAD = dict(hospital=62, school=62, university=62, ground=72, mall=46, port=40, police=30, fire=30, garage=24, cars=30, bikes=24, fuel=26, safe=20, photo=12); sites = []; pads = []; tell('joins')
for p in world['places']:
    if p['kind'] == 'area': continue
    q = G([p['x'], p['y']]); d, o = tree.query(q, 400)
    if p['kind'] in ('street', 'circuit', 'drag', 'offroad', 'boss'):
        want = {'circuit': 'Race circuits', 'offroad': 'Off-road trails'}.get(p['kind']); o = [k for k in o if (want is None and outside(*P[k]) > 90) or kinds[rid[k]] == want] or list(o); k = o[0]; a = P[min(k + 1, starts[rid[k] + 1] - 1)] - P[max(k - 1, starts[rid[k]])]; sites.append((p, P[k], h[k], math.atan2(a[0], a[1]), wid[k], k)); continue
    r = RAD[p['kind']]; best = None
    for k in o[::3]:
        if outside(*P[k]) < 150 or kinds[rid[k]] in ('Race circuits',): continue
        a = P[min(k + 1, starts[rid[k] + 1] - 1)] - P[max(k - 1, starts[rid[k]])]; a = a / np.hypot(*a)
        for s in (1, -1):
            n = np.array([a[1], -a[0]]) * s; at = P[k] + n * (wid[k] / 2 + r + 1); dd, _ = tree.query(at)
            if dd < r - 2 or any(np.hypot(*(at - b[0])) < r + b[2] + 4 for b in pads): continue
            low = field('water', *(at[:, None] + r * np.array([[0, 1, -1, 0, 0], [0, 0, 0, 1, -1]]))).max(); cost = np.hypot(*(at - q)) + 900 * low * (p['kind'] != 'port') + 6 * abs(field('height', *at[:, None])[0] - h[k])
            if best is None or cost < best[0]: best = (cost, at, k, math.atan2(-n[0], -n[1]))
    if best is None: print('no room for', p['name']); continue
    _, at, k, face = best; pads.append((at, h[k], r)); sites.append((p, at, h[k], face, r, k))
# ---- the land, every ten metres
GS = 10.; x0, z0 = -CX * M, (CY - H) * M; nx, nz = int(W * M / GS) + 1, int(H * M / GS) + 1; X, Z = np.meshgrid(x0 + np.arange(nx) * GS, z0 + np.arange(nz) * GS); T = field('height', X.ravel(), Z.ravel()).reshape(X.shape); C = cityness(X, Z); T = T * (1 - C) + hills(X, Z) * C
Wt = field('water', X.ravel(), Z.ravel()).reshape(X.shape); s01 = lambda t: (lambda q: q * q * (3 - 2 * q))(np.clip(t, 0, 1))
for at, y, r in pads:
    D = np.hypot(X - at[0], Z - at[1]); t = s01((D - r - 6) / (18 + 2.2 * np.abs(T - y))); T = (y - .05) * (1 - t) + T * t
fine = np.vstack([np.vstack([P[s][:-1] + (P[s][1:] - P[s][:-1]) * f for f in (0, .5)] + [P[s][-1:]]) for s in seg]); fh = np.concatenate([np.concatenate([h[s][:-1] + (h[s][1:] - h[s][:-1]) * f for f in (0, .5)] + [h[s][-1:]]) for s in seg]); fw = np.concatenate([np.full(2 * (s.stop - s.start) - 1, wid[s.start]) for s in seg])
D, I = cKDTree(fine).query(np.stack([X.ravel(), Z.ravel()], 1), 8, distance_upper_bound=420); ok = np.isfinite(D); I = np.where(ok, I, 0); edge = np.maximum(np.where(ok, D, 1e6) - fw[I] / 2, 0); w = 1 / (edge + 1.5) ** 3; y = (w * fh[I]).sum(1) / w.sum(1); gap = edge.min(1).reshape(X.shape); y = y.reshape(X.shape)
t = s01((gap - 15) / (22 + 7 * np.abs(T - y)));  # long, gentle banks
carve = (gap < 400) & ~((Wt > .3) & (T < 1.2)); T = np.where(carve, (y - .2) * (1 - t) + T * t, T)
from scipy.ndimage import grey_erosion
pinned = (gap < 17) | (C > .02); held = T.copy()              # loose rock slides: no slope steeper than about forty degrees, except where a road holds it up
for _ in range(260):
    low = np.minimum(grey_erosion(T, footprint=np.array([[0, 1, 0], [1, 1, 1], [0, 1, 0]])) + GS * .85, grey_erosion(T, size=3) + GS * 1.2); N_ = np.where(pinned, held, np.minimum(T, low))
    if np.abs(N_ - T).max() < .05: break
    T = N_
gy_, gx_ = np.gradient(T, GS); steep_ = np.hypot(gx_, gy_) > .5; soft = cv2.GaussianBlur(T.astype(np.float32), (0, 0), 1.3); T = np.where(steep_ & ~pinned & (gap > 40), soft, T)
def ground(x, z): return map_coordinates(T, [(np.asarray(z) - z0) / GS, (np.asarray(x) - x0) / GS], order=1, mode='nearest')
# ---- what each stretch of road needs: 1 paint, 2 bridge, 4 and 8 a rail on the left and right, 16 kerbs
flag = np.zeros(N, np.uint8); dirv = np.zeros((N, 2))
for s in seg: q = P[s]; d = np.gradient(q, axis=0); dirv[s] = d / np.linalg.norm(d, axis=1)[:, None]
for k in range(N):
    q = near[k]; q = q[(rid[q] != rid[k]) | (np.abs(q - k) > 12)]; free = len(q) == 0 or (np.hypot(*(P[q] - P[k]).T) > (wid[q] + wid[k]) / 2 + 3).all()
    if free: flag[k] |= 1
right = np.stack([dirv[:, 1], -dirv[:, 0]], 1); drop = {4: -1, 8: 1}
bridge = ground(P[:, 0], P[:, 1]) < h - 2.2; flag[bridge] |= 2
for bit, s in drop.items():
    e = P + right * (wid / 2 + 13)[:, None] * s; e2 = P + right * (wid / 2 + 30)[:, None] * s; low = (ground(e[:, 0], e[:, 1]) < h - 2) | (ground(e2[:, 0], e2[:, 1]) < h - 4.5) | (ground(e2[:, 0], e2[:, 1]) < .4) | bridge; low = np.convolve(low, np.ones(5), 'same') > 0; flag[low & ((flag & 1) > 0)] |= bit
# ---- buildings: a row along every street in town, then the ground behind
ZONES = [('metro', (22, 36), (17, 24), 52, 0), ('palm', (11, 17), (10, 14), 38, -3), ('harbor', (24, 42), (18, 30), 66, -33), ('fort', (22, 36), (18, 26), 60, 0), ('village', (10, 14), (9, 12), 32, -20), ('raven', (20, 34), (14, 18), 100, 5)]
tell('land'); B = []; taken2 = {}; CELL = 40.
def look(n, x, z): i, j = int(CX + x / M), int(CY - z / M); return RAW[n][j, i] if 0 <= i < W and 0 <= j < H else 0
RAW = {n: F[n] for n in F}; pxy = np.array([a for a, _, _ in pads]); pr = np.array([r for *_, r in pads])
def free(x, z, r, deep=0):
    if math.hypot(max(abs(x) - EX, 0), max(abs(z) - EZ, 0)) < 72 + r or look('water', x, z) > .02 or look('inland', x, z) * M < r + 8: return False
    d, o = tree.query([x, z], 6)
    if (d - wid[o] / 2 < (deep / 2 + 5.6 if deep else r * .72 + 5.5)).any(): return False
    if (np.hypot(pxy[:, 0] - x, pxy[:, 1] - z) < r + pr + 2).any(): return False
    i, j = int(x // CELL), int(z // CELL); return all(math.hypot(x - q[0], z - q[1]) > (r + q[2]) * (.7 if deep else .86) for a in (-1, 0, 1) for b in (-1, 0, 1) for q in taken2.get((i + a, j + b), ()))
def put(zone, x, z, turn, w, d, front):
    r = math.hypot(w, d) / 2
    if not free(x, z, r, d if front else 0): return False
    core = max(0, 1 - math.hypot(x / 1500, z / 1500)); u = rng.random()
    if zone == 'metro': f = 3 + rng.integers(4) + int(core * core * rng.integers(4, 20)); kind = 0; H_ = 4.6 + f * 3.5
    elif zone == 'palm': kind, H_ = (1, 3.4 + 3 * rng.integers(1, 3)) if u < .86 else (0, 4.6 + 3.5 * rng.integers(2, 5))
    elif zone == 'harbor': kind, H_ = (2, rng.uniform(9, 14)) if u < .55 else (3, 0)
    elif zone == 'fort': kind, H_ = 0, 4.6 + 3.5 * rng.integers(3, 9)
    elif zone == 'village': kind, H_ = 1, 3.4 + 3 * rng.integers(1, 3)
    else: kind, H_ = 4, 4 + 3.6 * rng.integers(2, 5)
    B.append((x, z, turn, w, d, H_, kind, rng.integers(256))); taken2.setdefault((int(x // CELL), int(z // CELL)), []).append((x, z, r)); return True
for zone, ws, ds, pitch, turn in ZONES:
    for i, s in enumerate(seg):
        if kinds[i] in ('Off-road trails', 'Race circuits'): continue
        inz = field(zone, P[s, 0], P[s, 1]) > .5
        for side in (1, -1):
            at = 0.; L = (s.stop - s.start - 1) * STEP
            while at < L - 12:
                w = rng.uniform(*ws); d = rng.uniform(*ds); k = min(int((at + w / 2) / STEP), s.stop - s.start - 1)
                if inz[k]: g = s.start + k; n = right[g] * side; q = P[g] + n * (wid[g] / 2 + 6.5 + d / 2); put(zone, q[0], q[1], math.atan2(-n[0], -n[1]), w, d, True)
                at += w + (1.5 if zone in ('metro', 'fort') else 7)
    ys, xs = np.where(F[zone] > .55)
    if not len(ys): continue
    a = math.radians(turn); lo, hi = G([xs.min(), ys.max()]), G([xs.max(), ys.min()]); mid = (lo + hi) / 2; R = np.hypot(*(hi - lo)) / 2
    for u in np.arange(-R, R, pitch):
        for v in np.arange(-R, R, pitch * .8):
            x, z = mid[0] + u * math.cos(a) + v * math.sin(a), mid[1] - u * math.sin(a) + v * math.cos(a)
            if lo[0] < x < hi[0] and lo[1] < z < hi[1] and look(zone, x, z) > .55 and rng.random() < .9: put(zone, x, z, a + math.pi / 2 * rng.integers(4), rng.uniform(*ws), rng.uniform(*ds), False)
tell('houses', len(B)); B = np.array(B); by = np.min([ground(B[:, 0] + ox * B[:, 3] / 2, B[:, 1] + oz * B[:, 3] / 2) for ox in (-1, 0, 1) for oz in (-1, 0, 1)], 0); bt = np.max([ground(B[:, 0] + ox * B[:, 3] / 2, B[:, 1] + oz * B[:, 3] / 2) for ox in (-1, 0, 1) for oz in (-1, 0, 1)], 0); keep = bt - by < 9; B, by, bt = B[keep], by[keep], bt[keep]; btree = cKDTree(B[:, :2])
tell('kept', len(B))
town = np.max([field(z, P[:, 0], P[:, 1]) for z in ('metro', 'palm', 'fort', 'village', 'harbor')], 0) > .5; flag[town & np.isin(np.array(kinds)[rid], ['Highways', 'City roads', 'Coastal roads', 'Mountain roads'])] |= 16
# ---- trees: woods, a few in the open, rows in the suburbs, none on the snow or in the dunes
g = 15.; tx, tz = np.meshgrid(np.arange(x0, x0 + W * M, g), np.arange(z0, z0 + H * M, g)); tx = (tx + rng.uniform(-6, 6, tx.shape)).ravel(); tz = (tz + rng.uniform(-6, 6, tz.shape)).ravel()
wood = field('wood', tx, tz); inl = field('inland', tx, tz) * M; th = ground(tx, tz); u = rng.random(len(tx)); sub = np.maximum(field('palm', tx, tz), field('raven', tx, tz)); paved = np.maximum(field('metro', tx, tz), field('harbor', tx, tz))
ok = (inl > 25) & (th > 2) & (th < 290) & (outside(tx, tz) > 90) & (u < np.where(wood > .5, .8, np.where(sub > .5, .16, np.where(paved > .5, .02, .05))) * (1 - field('desert', tx, tz) * .97)); tx, tz, th, wood = tx[ok], tz[ok], th[ok], wood[ok]
d, o = tree.query(np.stack([tx, tz], 1)); ok = d - wid[o] / 2 > 7; d, o = btree.query(np.stack([tx, tz], 1)); ok &= d > np.hypot(B[o, 3], B[o, 4]) / 2 + 3
for a, _, r in pads: ok &= np.hypot(tx - a[0], tz - a[1]) > r + 3
tx, tz, th = tx[ok], tz[ok], th[ok]; kind = np.where(th > 90, 1, rng.integers(0, 3, len(tx)))
k = np.arange(0, N, 3); k = k[((flag[k] & 17) == 17) & (outside(P[k, 0], P[k, 1]) > 95) & (field('harbor', P[k, 0], P[k, 1]) < .5)]; row = np.vstack([P[k] + right[k] * (wid[k] / 2 + 4.6)[:, None] * s for s in (1, -1)]); d, _ = tree.query(row); row = row[d > 9]   # a tree every so often along the pavements
tx, tz, th, kind = np.r_[tx, row[:, 0]], np.r_[tz, row[:, 1]], np.r_[th, ground(row[:, 0], row[:, 1]) + .2], np.r_[kind, rng.choice([0, 2], len(row))]; tell('trees', len(tx))
# ---- out
class J(json.JSONEncoder):
    def default(s, o): return o.item() if hasattr(o, 'item') else super().default(o)
f3 = lambda v: round(float(v), 2)
head = dict(width=nx, height=nz, x0=f3(x0), z0=f3(z0), step=GS, points=N, joins=len(join), buildings=len(B), trees=len(tx),
            roads=[dict(kind=ORDER.index(q[0]), name=q[1], start=starts[i], count=starts[i + 1] - starts[i], width=float(q[3])) for i, q in enumerate(pieces)],
            gates=[dict(side='NSEW'.index(s), line=i, road=r) for s, i, r in gates], sites=[dict(kind=p['kind'], name=p['name'], x=f3(a[0]), y=f3(y), z=f3(a[1]), turn=f3(math.degrees(t)), size=f3(r), road=k) for p, a, y, t, r, k in sites])
blob = [np.clip((T + 60) * 100, 0, 65535).astype('<u2').tobytes()]
if N % 1 == 0 and (nx * nz) % 2: blob.append(b'\0\0')
blob += [np.stack([P[:, 0], h, P[:, 1]], 1).astype('<f4').tobytes(), np.array(join, '<i4').tobytes(), np.stack([B[:, 0], B[:, 1], B[:, 2], B[:, 3], B[:, 4], B[:, 5], B[:, 6], B[:, 7], by, bt], 1).astype('<f4').tobytes(), np.stack([tx, th, tz, kind + rng.random(len(tx)) * .99], 1).astype('<f4').tobytes(), flag.tobytes()]
(OUT / 'island.bytes').write_bytes(json.dumps(head, cls=J).encode() + b'\n' + b''.join(blob))
for p, a, *_ in sites: p['x'], p['y'] = f3(CX + a[0] / M), f3(CY - a[1] / M)
(OUT / 'world.json').write_text(json.dumps(world)); print('buildings', len(B), {k: int((B[:, 6] == k).sum()) for k in range(5)}, 'trees', len(tx), 'sites', len(sites), 'bridge m', int(bridge.sum() * STEP), 'grid', nx, nz, 'MB', round((OUT / 'island.bytes').stat().st_size / 1e6, 1), 'top', round(T.max()), 'road top', round(h.max()))
np.savez_compressed('/tmp/map/bake.npz', T=T, P=P, h=h, rid=rid, flag=flag, B=B, tx=tx, tz=tz, x0=x0, z0=z0, wid=wid)
# ---- a look at it from above
img = np.zeros((nz, nx, 3), np.uint8); gy, gx = np.gradient(T, GS); lit = np.clip(.75 + (gx * -.6 + gy * .6) * 1.2, .3, 1.3); img[:] = (np.stack([70 + T * .3, 110 + T * .25, 80 + T * .35], -1) * lit[..., None]).clip(0, 255); img[T < 0] = (120, 70, 30); px = lambda a: np.round((a - [x0, z0]) / GS).astype(int)
for x, z in px(np.stack([tx, tz], 1))[::1]: img[min(z, nz - 1), min(x, nx - 1)] = (40, 70, 30)
for q in B: cv2.fillPoly(img, [np.round((np.array([[q[0], q[1]]]) + np.array([(a * q[3] / 2 * math.cos(q[2]) + b * q[4] / 2 * math.sin(q[2]), -a * q[3] / 2 * math.sin(q[2]) + b * q[4] / 2 * math.cos(q[2])) for a, b in ((-1, -1), (1, -1), (1, 1), (-1, 1))]) - [x0, z0]) / GS).astype(np.int32)], [(200, 200, 205), (90, 140, 210), (150, 150, 120), (60, 80, 200), (80, 110, 170)][int(q[6])])
for i, s in enumerate(seg):
    for a, b, fl in zip(px(P[s])[:-1], px(P[s])[1:], flag[s]): cv2.line(img, tuple(int(v) for v in a), tuple(int(v) for v in b), (60, 60, 255) if fl & 2 else (60, 200, 255) if kinds[i] == 'Highways' else (255, 255, 255) if kinds[i] != 'Off-road trails' else (100, 160, 210), 1)
for a, b in join: cv2.circle(img, tuple(int(v) for v in px(P[a])), 3, (255, 0, 255), 1)
cv2.rectangle(img, tuple(int(v) for v in px(np.array([-EX, -EZ]))), tuple(int(v) for v in px(np.array([EX, EZ]))), (0, 255, 255), 1); cv2.imwrite('/tmp/map/bake.png', img[::-1])

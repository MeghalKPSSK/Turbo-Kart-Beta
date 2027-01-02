"""Turns a Meshy motorbike body (no wheels) into a game bike: lined up on the game's own wheels, every part given its real material along real edges.
   python3 bike.py nightjar [tris]     needs models/b_<name>.glb and bikes/<name>.py (the marks, read off the flat pictures that `bike.py <name> look` draws)"""
import sys, importlib.util; from car import *; import wrap, maxflow
MATS = dict(VehiclePaint=((.5, .05, .04), .25, .22), Paint_Second=((.80, .79, .82), .1, .28), Trim_Black=((.014, .014, .016), .1, .5), Seat_Vinyl=((.016, .016, .018), 0, .78), Lamp_Head=((1, 1, 1), 0, .2), Lamp_Tail=((.6, .01, .01), 0, .3), Engine_Cast=((.055, .055, .062), .85, .42), Frame_Alloy=((.34, .35, .37), 1, .32), Fork_Gold=((.68, .46, .12), 1, .25), Chrome=((.75, .75, .77), 1, .14), Pipe_Steel=((.42, .36, .31), 1, .25), Arm=((.10, .10, .115), .9, .38), Brake_Disc=((.52, .52, .54), 1, .28), Brake_Caliper=((.55, .03, .02), .1, .35), Screen_Glass=((.018, .02, .026), .1, .06))
NAMES = list(MATS); COL.update(MATS); I = {n: i for i, n in enumerate(NAMES)}
def align(name):
    v, t = raw(str(HERE / f'models/b_{name}.glb')); v = np.stack([-v[:, 1], v[:, 2], -v[:, 0]], 1); f = np.cross(v[t[:, 1]] - v[t[:, 0]], v[t[:, 2]] - v[t[:, 0]]); return v, t[:, ::-1] if (f * v[t[:, 0]]).sum() < 0 else t
def marks(name): s = importlib.util.spec_from_file_location('m', HERE / f'bikes/{name}.py'); m = importlib.util.module_from_spec(s); s.loader.exec_module(m); return m
class At:
    """Spots on the raw body, asked about in the numbers of the flat pictures."""
    def __init__(s, c, f): s.x, s.y, s.z = np.abs(c[:, 0]), c[:, 1], c[:, 2]; s.nx, s.ny, s.nz = f[:, 0] * np.sign(c[:, 0]), f[:, 1], f[:, 2]; s.c = np.stack([s.x, s.y, s.z], 1)
    def side(s, *p): return contains_xy(Polygon(p), s.z, s.y)
    def top(s, *p): return contains_xy(Polygon(p), s.z, s.x)
    def front(s, *p): return contains_xy(Polygon(p), s.x, s.y)
    def rod(s, a, b, r, flat=False):
        """Within r of the line a-b; flat: seen from the side only, a and b are (z, y)."""
        c = s.c[:, [2, 1]] if flat else s.c; a, b = V(a, float), V(b, float); u = np.clip(((c - a) @ (b - a)) / ((b - a) @ (b - a)), 0, 1); return np.linalg.norm(c - a - u[:, None] * (b - a), axis=1) < r
def settle(v, t, want, stiff):
    """Borders move to the nearest real edge: a graph cut over the faces."""
    K = len(NAMES); F = len(t); f = wrap.faces(v, t); area = np.linalg.norm(np.cross(v[t[:, 1]] - v[t[:, 0]], v[t[:, 2]] - v[t[:, 0]]), axis=1) / 2; e = np.sort(np.concatenate([t[:, [0, 1]], t[:, [1, 2]], t[:, [2, 0]]]), 1); own = np.tile(np.arange(F), 3); key = e[:, 0].astype(np.int64) * len(v) + e[:, 1]; o = np.argsort(key, kind='stable'); m = key[o][1:] == key[o][:-1]; i, j = own[o][:-1][m], own[o][1:][m]; ed = e[o][:-1][m]; ln = np.linalg.norm(v[ed[:, 0]] - v[ed[:, 1]], axis=1); turn = 1 - (f[i] * f[j]).sum(1)
    bend = ((v[t[j]].mean(1) - v[t[i]].mean(1)) * f[i]).sum(1) < 0; w = stiff * ln / .01 * (.10 + .90 * np.exp(-np.maximum(turn - .14, 0) / np.where(bend, .09, .05)))
    cost = np.ones((F, K)) * (area / 5e-5)[:, None]; cost[np.arange(F), want] = 0; lab = want.copy(); E = lambda l: cost[np.arange(F), l].sum() + (w * (l[i] != l[j])).sum(); best = E(lab)
    for _ in range(3):
        old_ = best
        for a in np.unique(want):
            g = maxflow.Graph[float](F, len(i)); g.add_nodes(F); d0, d1 = cost[np.arange(F), lab].copy(), cost[:, a].copy(); A_, B_, C_ = w * (lab[i] != lab[j]), w * (lab[i] != a), w * (lab[j] != a); d1 = d1 + np.bincount(i, C_ - A_, F) + np.bincount(j, -C_, F); g.add_edges(i, j, np.maximum(B_ + C_ - A_, 0), np.zeros(len(i))); d0[lab == a] = 1e6; lo = np.minimum(d0, d1); g.add_grid_tedges(np.arange(F), d1 - lo, d0 - lo); g.maxflow(); s = g.get_grid_segments(np.arange(F)); new = min((np.where(s, a, lab), np.where(s, lab, a)), key=E); q = E(new)
            if q < best: lab, best = new, q
        if old_ - best < 1e-3 * old_: break
    return lab
def place(v, M):
    """From the numbers of the pictures to the game: axles where the wheels are."""
    (z0, y0), (z1, y1) = M.AXLES; wb, r0, r1 = M.WHEELS; k = np.hypot(wb, r0 - r1) / np.hypot(z0 - z1, y0 - y1); a = np.arctan2(r0 - r1, wb) - np.arctan2(y0 - y1, z0 - z1); z, y = v[:, 2] - z1, v[:, 1] - y1; q = np.empty_like(v); q[:, 0] = v[:, 0] * k; q[:, 2] = (z * np.cos(a) - y * np.sin(a)) * k - wb / 2; q[:, 1] = (z * np.sin(a) + y * np.cos(a)) * k + r1; return q, k
def shell(v, n, t, lab, hv, ht, tris):
    lv, lt = thin(v, t, tris); lv[np.abs(lv[:, 0]) < 2e-3, 0] = 0; ok = np.linalg.norm(np.cross(lv[lt[:, 1]] - lv[lt[:, 0]], lv[lt[:, 2]] - lv[lt[:, 0]]), axis=1) > 1e-11; lv, ln, lt = corners(lv, lt[ok], 34); cv, cn, _ = corners(hv, ht, 30); ln = borrow(lv, ln, cv, cn, cKDTree(cv)); e = (lv[:, 0] == 0) & (np.abs(ln[:, 0]) < .5); ln[e, 0] = 0; ln /= np.maximum(np.linalg.norm(ln, axis=1, keepdims=True), 1e-9); u, l_ = np.unique(lab, return_inverse=True); r = wrap.borders(lv, ln, lt, hv, ht, l_, len(u), [i for i, x in enumerate(u) if x % len(NAMES) in (4, 5)], .008, .012); return (*r[:3], u[r[3]])
def weld(ps):
    """Loose pieces (v, t) of one material, as the book wants them."""
    at, V_, N_, T_ = 0, [], [], []
    for v, t, sharp in ps: a, n, q = corners(V(v, float), V(t, int), sharp); V_.append(a); N_.append(n); T_.append(q + at); at += len(a)
    v = cat(V_); return v, cat(N_), cat(T_), np.zeros((len(v), 2)), np.full(len(v), .9)
def ring(x, half, r0, r1, N=72, K=5, hole=None, a0=0, a1=2 * np.pi):
    """A flat ring (or a slice of one) round the axle, with cells left out where hole(ring, step) says so."""
    full = a1 - a0 > 6.28; an = np.linspace(a0, a1, N + 1); rr = np.linspace(r0, r1, K + 1); P = V([[x + sx * half, r * np.sin(a), r * np.cos(a)] for sx in (-1, 1) for r in rr for a in an]); at = lambda s, k, j: s * (K + 1) * (N + 1) + k * (N + 1) + j; T = []; keep = np.ones((K, N), bool)
    for k in range(K):
        for j in range(N): keep[k, j] = not (hole and hole(k, j))
    for k in range(K):
        for j in range(N):
            if not keep[k, j]: continue
            for s in (0, 1): q = [at(s, k, j), at(s, k, j + 1), at(s, k + 1, j + 1), at(s, k + 1, j)]; q = q if s == 0 else q[::-1]; T += [(q[0], q[2], q[1]), (q[0], q[3], q[2])]
            for dk, dj, e in ((-1, 0, (k, j, k, j + 1)), (1, 0, (k + 1, j + 1, k + 1, j)), (0, -1, (k + 1, j, k, j)), (0, 1, (k, j + 1, k + 1, j + 1))):
                kk, jj = k + dk, (j + dj) % N if full else j + dj
                if 0 <= kk < K and 0 <= jj < N and keep[kk, jj]: continue
                a, b, c, d = at(0, e[0], e[1]), at(0, e[2], e[3]), at(1, e[2], e[3]), at(1, e[0], e[1]); T += [(a, b, c), (a, c, d)]
    return P, V(T), 40
def arm(x, half, r0, r1, a, w0, w1):
    c, s = np.cos(a), np.sin(a); P = [[x + sx * half, r * s + d * c, r * c - d * s] for sx in (-1, 1) for r, d in ((r0, -w0), (r0, w0), (r1, w1), (r1, -w1))]; return P, [(0, 2, 1), (0, 3, 2), (4, 5, 6), (4, 6, 7), (0, 1, 5), (0, 5, 4), (1, 2, 6), (1, 6, 5), (2, 3, 7), (2, 7, 6), (3, 0, 4), (3, 4, 7)], 20
def out(p):
    """Turns a closed piece the right way out."""
    v, t, k = V(p[0], float), V(p[1], int), p[2]; c = v.mean(0); f = np.cross(v[t[:, 1]] - v[t[:, 0]], v[t[:, 2]] - v[t[:, 0]]); return v, t if (f * (v[t[:, 0]] - c)).sum() > 0 else t[:, ::-1], k
def brakes(front, light=False):
    """What turns with the wheel: drilled discs on gold carriers in front; one disc and the chain wheel behind."""
    drill = None if light else lambda k, j: k in (1, 3) and (j + (k == 3) * 2) % 4 == 0; N = 28 if light else 72; K = 1 if light else 5; d = {'Brake_Disc': [], 'Fork_Gold': [], 'Trim_Black': []}
    for sx in (-1, 1):
        if front: x, a, b, n_ = sx * .083, .098, .158, 6
        elif sx > 0: x, a, b, n_ = .100, .070, .112, 5
        else: d['Pipe_Steel'] = [out(ring(-.100, .0035, .082, .112, 24 if light else 84, 1 if light else 2, None if light else lambda k, j: k == 1 and j % 2 == 0))] + [out(arm(-.100, .003, .030, .086, i * 2 * np.pi / 5, .014, .010)) for i in range(5)]; continue
        d['Brake_Disc'].append(out(ring(x, .0027, a, b, N, K, drill))); d['Fork_Gold'] += [out(arm(x, .0035, .030, a + .006, i * 2 * np.pi / n_ + .2, .011, .007)) for i in range(n_)] + [out(ring(x, .006, .018, .040, 20, 1))]
    return {k: weld(p) for k, p in d.items() if p}
def calipers(wb, r0, r1, a0=2.05, a1=2.75, light=False):
    """Fixed to the bike: an angle of 0 points forward, a quarter turn is up."""
    l = []
    for z, r, x, lo, hi, s, e in ((wb / 2, r0, .083, .096, .168, a0, a1), (wb / 2, r0, -.083, .096, .168, a0, a1), (-wb / 2, r1, .100, .070, .120, .35, 1.0)):
        for h_, lo_, hi_, s_, e_ in ((.023, lo, hi, s, e), (.029, lo + .012, hi - .016, s + .10, e - .10)): p = out(ring(x, h_, lo_, hi_, 8, 2, None, s_, e_)); l.append((p[0] + (0, r, z), p[1], 30))
    return weld(l)
def kit(name, M, lv, ln, lt, cl, off):
    """The swappable parts made for the old body, moved to where they belong on this one; the exhaust it came with becomes the stock one."""
    k = Book(); d = {}
    for i in np.unique(cl[off]): q = lt[off & (cl == i)]; mv, mn, mt = mirror(lv, ln, q); d[NAMES[i]] = (cat([lv, mv]), cat([ln, mn]), cat([q, mt + len(lv)]), np.zeros((2 * len(lv), 2)), np.full(2 * len(lv), .8))
    for nm, wheel, piv, ps in old_kit('bike_' + name):
        if nm == 'exh_stock': continue
        mv = V(next((m for p, m in M.KIT.items() if nm.startswith(p)), (0, 0, 0)), float); k.add(nm, {json.dumps(m_): (v_ + mv, n_, t_, uv, sh_) for m_, v_, n_, t_, uv, sh_ in ps})
    k.add('exh_stock', d); k.save('kit_bike_' + name)
def loose(name, M, lv, ln, lt, cl, parts):
    """A new body's own exhaust, screen and mudguard become the factory parts; the rest of the old kit moves with the seat and the bars."""
    k = Book(); g, s, _ = seats(M, None); ds = np.array([0, s[0] - M.OLD[0], s[1] - M.OLD[1]]); had = set(parts)
    for nm, off in parts.items():
        d = {}
        for i in np.unique(cl[off]): q = lt[off & (cl == i)]; mv, mn, mt = mirror(lv, ln, q); d[NAMES[i]] = (cat([lv, mv]), cat([ln, mn]), cat([q, mt + len(lv)]), np.zeros((2 * len(lv), 2)), np.full(2 * len(lv), .8))
        k.add(nm, d)
    for nm, wheel, piv, ps in old_kit('bike_' + name):
        if nm in had or nm.startswith('screen') and 'screen_stock' not in had or nm.startswith('exh') and 'exh_stock' not in had or nm.startswith('fender') and hasattr(M, 'FENDER'): continue
        mv = ds if nm.startswith('tail') else V((0, 0, 0), float); k.add(nm, {json.dumps(m_): (v_ + mv, n_, t_, uv, sh_) for m_, v_, n_, t_, uv, sh_ in ps})
    k.save('kit_bike_' + name)
def seats(M, hv):
    """Where hands, seat and feet go on this machine, in the game's metres."""
    at = lambda p: place(np.array([[0, p[1], p[0]]], float), M)[0][0, 1:]; return at(M.GRIP), at(M.SEAT), at(M.PEG)
def build(name, tris=17000):
    M = marks(name); rv, rt = align(name); print(name, len(rt), 'faces'); rv = M.shape(rv) if hasattr(M, 'shape') else rv; v, n, t = half(rv, rt, 1); hv, ht = thin(v, t, 190000); hv[np.abs(hv[:, 0]) < 1e-3, 0] = 0
    def told():
        c, f = hv[ht].mean(1), wrap.faces(hv, ht); want = np.full(len(ht), I[M.REST]); a = At(c, f)
        for m, w in M.rules(a): want[w] = I[m]
        for k_ in ('exh_stock', 'screen_stock', 'fender_stock'):
            if hasattr(M, k_): want[getattr(M, k_)(a)] += 100
        return want, a
    for _ in range(4):        # small triangles wherever two materials meet, so the line between them can be smooth
        want, a = told(); hi, lo = np.full(len(hv), -1), np.full(len(hv), 999); [(np.maximum.at(hi, ht[:, q], want), np.minimum.at(lo, ht[:, q], want)) for q in range(3)]; near = (hi != lo)[ht].any(1); near &= np.linalg.norm(hv[ht] - hv[np.roll(ht, 1, 1)], axis=2).max(1) > .006
        if not near.any(): break
        hv, _, ht, _ = wrap.refine(hv, np.ones_like(hv), ht, near)
    want, a = told(); want %= 100; print('  fine faces', len(ht))
    lab = settle(hv, ht, want, getattr(M, 'STIFF', 3.2)); hv, k = place(hv, M); v, _ = place(v, M); print('  scale %.3f' % k, 'moved %.1f%% of the faces' % ((lab != want).mean() * 100)); exh = M.exhaust(a) & np.isin(lab, [I['Pipe_Steel'], I['Trim_Black']]) if hasattr(M, 'exhaust') else np.zeros(len(ht), bool)
    lc = cKDTree(hv[ht].mean(1)); hf = wrap.faces(hv, ht); wb, r0, r1 = M.WHEELS
    for id_, n_, light in ((f'bike_{name}', tris, False),) + (((f'traffic_bike_{name}', getattr(M, 'LIGHT', 6500), True),) if name == 'nightjar' else ()):
        if light:   # no cut borders far away: every face takes the nearest material
            lv, lt = thin(v, t, n_); lv[np.abs(lv[:, 0]) < 2e-3, 0] = 0; ok = np.linalg.norm(np.cross(lv[lt[:, 1]] - lv[lt[:, 0]], lv[lt[:, 2]] - lv[lt[:, 0]]), axis=1) > 1e-11; lv, ln, lt = corners(lv, lt[ok], 40); q_, i_ = lc.query(lv[lt].mean(1), k=5); u_ = wrap.faces(lv, lt); cl = lab[i_[np.arange(len(i_)), (q_ + .01 * (1 - (hf[i_] * u_[:, None]).sum(2))).argmin(1)]]
        else:       # the parts that come off are classes of their own, so they part along a clean line
            SPLIT = [k_ for k_ in ('exh_stock', 'screen_stock', 'fender_stock') if hasattr(M, k_) and hasattr(M, 'GRIP')]; lab2 = lab.copy()
            for j_, k_ in enumerate(SPLIT): w_ = getattr(M, k_)(a) & (lab2 < len(NAMES)); lab2[w_] += len(NAMES) * (j_ + 1)
            lv, ln, lt, cl = shell(v, n, t, lab2, hv, ht, n_); part, cl = cl // len(NAMES), cl % len(NAMES)
        b = Book(); d = {}; off = np.zeros(len(lt), bool)
        if not light and exh.any(): off = exh[lc.query(lv[lt].mean(1))[1]] & np.isin(cl, (I['Pipe_Steel'], I['Trim_Black'])); kit(name, M, lv, ln, lt, cl, off)
        if not light and hasattr(M, 'GRIP'):
            own = {k_: part == j_ + 1 for j_, k_ in enumerate(SPLIT)}; loose(name, M, lv, ln, lt, cl, own); off = np.any(list(own.values()), 0) if own else off
            g, s_, p_ = seats(M, hv); w_ = (np.hypot(hv[:, 2] - g[1], hv[:, 1] - g[0]) < .035) & (hv[:, 0] > .2); print('  SEAT', name, 'grip y z', g.round(3), 'x', hv[w_, 0].min().round(3) if w_.any() else '-', 'widest', hv[(np.abs(hv[:, 1] - g[0]) < .12) & (np.abs(hv[:, 2] - g[1]) < .2), 0].max().round(3), 'seat', s_.round(3), 'peg', p_.round(3))
        for i, nm in enumerate(NAMES):
            q = lt[(cl == i) & ~off]
            if not len(q): continue
            sh = np.clip(.58 + lv[:, 1] * .6, .58, 1); mv, mn, mt = mirror(lv, ln, q); d[nm] = (cat([lv, mv]), cat([ln, mn]), cat([q, mt + len(lv)]), np.zeros((2 * len(lv), 2)), np.tile(sh, 2))
        d['Brake_Caliper'] = calipers(wb, r0, r1, *getattr(M, 'CALIPER', ()))
        b.add('Body', d); print('  ', id_, {k_: 2 * int((cl == i).sum()) for i, k_ in enumerate(NAMES) if (cl == i).any()})
        for ni, wheel, piv, ps in old_wheels(id_):
            front = piv[2] > 0; w_ = {json.dumps(m_): (v_, n__, t_, uv, sh_) for m_, v_, n__, t_, uv, sh_ in ps if m_['name'] in ('Tyre_Rubber', 'Wheel_Alloy', 'Chrome')}; w_.update(brakes(front, light)); b.add(ni, w_, (0, 0, 0), wheel); b.parts[-1]['pivot'] = [float(x) for x in piv]
        b.save(id_)
    np.savez_compressed(f'/tmp/bikes/{name}_lab.npz', v=hv, t=ht, lab=lab)
if __name__ == '__main__':
    if 'look' in sys.argv: v, t = align(sys.argv[1]); [picture(v, t, f'/tmp/bikes/{sys.argv[1]}_{s}.png', s, scale=700) for s in ('side', 'front', 'rear', 'top')]
    else: build(sys.argv[1], *map(int, sys.argv[2:3]))

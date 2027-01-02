"""Any car of the fleet: the Meshy body, wearing its own design sheet, in panels.   python3 fleetcar.py car_meridian [...]"""
import sys; from car import *; import car as K, seg, wrap, vector, skin, pipes, panes, smooth; from fleet import CARS; from scipy import ndimage as N; from PIL import Image
VW = dict(side=0, top=1, front=2, rear=3)
def donor(base):
    p = HERE / f'wheels/deck_{base}.json'
    if not p.exists():
        q = cat([cat([v[np.unique(t)] + pv for _, v, _, t, *_ in ps]) for nm, w, pv, ps in old(base)[1] if nm == 'Body']); tail = q[:, 2].min(); m = (np.abs(q[:, 0]) < .45) & (q[:, 2] > tail + .15) & (q[:, 2] < tail + .35); K.old_wheels(base); K.old_kit(base); p.write_text(json.dumps(dict(deck=float(q[m, 1].max()), roof=float(q[:, 1].max()), tail=float(tail))))
    K.old_wheels(base); K.old_kit(base); return json.loads(p.read_text())
def maps(sheet, kit):
    """The four views as class pictures, tidied: lamps told from tail lights, specks gone."""
    out = {}
    for v, c in seg.views(sheet).items():
        k = seg.classes(c, v, kit); H, W = k.shape
        for cl, least in ((2, .0006), (4, .00004), (3, .004), (1, .002), (0, .0005)):
            l, q = N.label(k == cl); A = N.sum(k == cl, l, range(1, q + 1)); small = np.flatnonzero(A < least * H * W) + 1
            if len(small): m = np.isin(l, small); i = N.distance_transform_edt(m, return_distances=False, return_indices=True); k[m] = k[tuple(x[m] for x in i)]
        y, x = np.mgrid[0:H, 0:W]; u, h = x / W, 1 - y / H
        if v == 'rear':    # slits in a dark tail panel are its lights; the panel itself is no window
            l, q = N.label(k == 0); A = N.sum(k == 0, l, range(1, q + 1)); O = N.find_objects(l)
            for i, o in enumerate(O):
                if A[i] < .015 * H * W and .30 < 1 - (o[0].start + o[0].stop) / 2 / H < .72: z = N.binary_dilation(l == i + 1, iterations=2); edge = z & (l != i + 1); k[l == i + 1] = 4 if (k[edge] != 0).mean() > .8 and (k[edge] == 0).mean() < .05 else 0
        lv = np.percentile(c, 90); big = np.asarray(Image.fromarray(c.astype(np.uint8)).resize((W, H), Image.LANCZOS)).astype(float)
        # the picture's background, reached from its edges, takes the colour of the car next to it
        l, q = N.label(~N.binary_dilation(big < 150, iterations=2)); rim = np.unique(np.r_[l[0], l[-1], l[:, 0], l[:, -1]]); A = N.sum(l > 0, l, range(q + 1)); out_ = np.isin(l, [x for x in rim if x and A[x] < .25 * H * W]); near_ = N.binary_dilation(out_, iterations=9); k[near_ & (k == 4)] = 0
        if out_.any(): k = fill(k, N.binary_dilation(out_, iterations=5))
        l, q = N.label(k == 2); A = N.sum(k == 2, l, range(1, q + 1))
        for i, o in enumerate(N.find_objects(l)):
            cu, cy = (o[1].start + o[1].stop) / 2 / W, (o[0].start + o[0].stop) / 2 / H
            if A[i] > .05 * H * W and (v == 'top' and .35 < cu < .65 and abs(cy - .5) < .1 or v == 'front' and cy < .42): k[l == i + 1] = 3
        hot = ~near_ & (big > lv + 9) & N.binary_dilation(k >= 2, iterations=14) & ((v in ('front', 'rear')) & (h < .78) | (v in ('side', 'top')) & ((u < .24) | (u > .84)))
        hot = N.binary_closing(np.pad(hot, 20), np.ones((3, 25)))[20:-20, 20:-20]; l, q = N.label(N.binary_dilation(hot, iterations=2)); A = N.sum(hot, l, range(1, q + 1)); O = N.find_objects(l)
        for i, o in enumerate(O):
            long_ = max(o[1].stop - o[1].start, o[0].stop - o[0].start)
            if long_ > .035 * W and A[i] > 90: k[N.binary_dilation(l == i + 1, iterations=2)] = 4
        l, q = N.label(k == 3)
        for i, o in enumerate(N.find_objects(l)):
            m = l == i + 1; near = N.binary_dilation(m[o], iterations=3) & ~m[o]; cu = (o[1].start + o[1].stop) / 2 / W
            if (k[o][near] == 4).mean() > .02 or v == 'side' and cu > .88 or v == 'top' and (cu < .27 or cu > .93): k[m] = 2
        thin_ = (k == 2) & ~N.binary_opening(k == 2, np.ones((11, 11))) & ~N.binary_dilation(k == 4, iterations=14); k = fill(k, thin_) if thin_.any() else k
        t = k.copy(); t[(k == 4) & ((v == 'rear') | ((v in ('side', 'top')) & (u > .5)))] = 5; out[v] = (t, c)
    return out
# the black posts between side windows, on the side drawing (share of its length, share of its height from the top)
slim = lambda a, b, w=.0045: [(a - w, 0), (a + w, 0), (b + w, .5), (b - w, .5)]
POSTS = dict(regent=[[(.597, 0), (.614, 0), (.603, .40), (.573, .40)], [(.727, .05), (.745, .05), (.766, .40), (.744, .40)]], norden=[[(.610, 0), (.637, 0), (.627, .45), (.587, .45)], [(.732, 0), (.746, 0), (.746, .45), (.732, .45)]],
    bastion=[[(.598, 0), (.619, 0), (.612, .45), (.578, .45)], [(.722, .05), (.745, .05), (.770, .45), (.737, .45)]], pip=[[(.682, 0), (.727, 0), (.736, .47), (.670, .47)]], kitsune=[slim(.677, .696)], rebelgtr=[slim(.667, .652)], halcyon=[slim(.668, .650)], emberline=[slim(.660, .682)], vector=[slim(.650, .638)], tempest=[slim(.637, .647)], apex=[slim(.661, .651)], northstar=[slim(.612, .612)])
def fill(k, mask): i = N.distance_transform_edt(mask, return_distances=False, return_indices=True); q = k.copy(); q[mask] = k[tuple(x[mask] for x in i)]; return q
def build(id_):
    C = CARS[id_]; base = id_ if (HERE / f'wheels/deck_{id_}.json').exists() or id_ not in ('car_meridian', 'car_rebel_gtr') else 'car_northstar_gp'; D = donor(base); L = C['length']; M = maps(C['sheet'], False)
    k_ = M['side'][0]; y_, x_ = np.mgrid[0:k_.shape[0], 0:k_.shape[1]]
    for o_ in POSTS.get(C['sheet'], []): k_[(k_ == 3) & contains_xy(Polygon(o_), (x_ + .5) / k_.shape[1], (y_ + .5) / k_.shape[0])] = 2
    hv, ht = symmetric(str(HERE / f"models/{C['sheet']}.glb"), L); hv, hn, ht = half(hv, ht, 1); hv = crisp(hv, ht, 10, .22, pin=hv[:, 0] == 0); lv_, lt_ = hv, ht; hv, ht = wrap.even(hv, ht); H, W = hv[:, 1].max(), hv[:, 0].max(); lv_[:, 1] -= hv[:, 1].min(); hv[:, 1] -= hv[:, 1].min(); Z = lambda u: L / 2 - np.asarray(u) * L
    if C.get('metres'): C['mirror'] = (*[(L / 2 - a) / L for a in C['mirror'][:2]], C['mirror'][2] / W, C['mirror'][3] / H, C['mirror'][4] / W)
    side = (lambda P: list(P)) if C.get('metres') else (lambda P: [(float(Z(u)), h * H) for u, h in P]); top = lambda P: [(float(Z(u)), w * W) for u, w in P]
    # the arches, from the darkest patches of the side view
    k, c = M['side']; a = N.binary_opening(N.median_filter(c, 3) < 52, iterations=2); a[int(c.shape[0] * .76):] = False; l, q = N.label(a); o = [x for x in N.find_objects(l) if (x[1].stop - x[1].start) > .10 * c.shape[1] and (x[0].stop - x[0].start) > .10 * c.shape[0]]; o = sorted(o, key=lambda x: x[1].start); o = [o[0], o[-1]]; A = []
    for x in o:    # a circle through the top of each dark opening
        m_ = l == l[x][a[x]][0] if False else None; cols = np.arange(x[1].start, x[1].stop); lab_ = np.bincount(l[x][l[x] > 0]).argmax(); tp = np.array([np.argmax(l[:, i_] == lab_) for i_ in cols]); q_ = np.c_[L / 2 - cols / c.shape[1] * L, (1 - tp / c.shape[0]) * H]; q_ = q_[q_[:, 1] > .30 * H]; w_ = np.ones(len(q_))
        for _ in range(15): S_ = np.c_[2 * q_, np.ones(len(q_))] * w_[:, None]; sol = np.linalg.lstsq(S_, (q_ ** 2).sum(1) * w_, rcond=None)[0]; r = float(np.sqrt(max(sol[2] + sol[0] ** 2 + sol[1] ** 2, 1e-6))); w_ = 1 / (1 + (np.abs(np.hypot(*(q_ - sol[:2]).T) - r) / .015) ** 2)
        if r > max(.112 * L, .50): sol[1], r = sol[1] + r - .092 * L, .092 * L    # too little of the rim was drawn to trust its curve
        A.append((float(sol[0]), float(sol[1]), r))
    assert A[0][0] - A[1][0] > L * .45 and all(.28 < a_[2] < .56 for a_ in A), f'arches misread {A}'
    m0, m1, wb_, hb, wg = C['mirror']; isM = lambda c, n: (c[:, 2] < Z(m0) + .03) & (c[:, 2] > Z(m1) - .03) & ((c[:, 0] > wb_ * W + .012) & (c[:, 1] > (hb - .12) * H) | (c[:, 0] > wg * W) & (c[:, 1] > hb * H))
    # the drawing, laid on the full-detail body
    k_, c_ = M['side']; yy, xx = np.mgrid[0:k_.shape[0], 0:k_.shape[1]]; am = np.zeros(k_.shape, bool)
    for z, y, r in A: am |= (np.hypot(xx / k_.shape[1] * L - (L / 2 - z), (1 - yy / k_.shape[0]) * H - y) < r * 1.10) & ((1 - yy / k_.shape[0]) * H > y - r * .3)
    M['side'] = (fill(k_, am), c_)
    hc, hf = hv[ht].mean(1), wrap.faces(hv, ht); hw_ = contains_xy(Polygon(side(C['wing'])), hc[:, 2], hc[:, 1]) if 'wing' in C else np.zeros(len(ht), bool); hm = isM(hc, None); fixed = np.full(len(ht), -1); views = {}
    views['side'] = wrap.View('side', hv, ht, hm | hw_, L, H, W)
    # the arches as the body really has them: openings in its flank, a circle fitted to their rims
    vs = views['side']; drawn, A, lips = A, [], []
    for z, y, r in drawn:
        ga = (np.arange(vs.shape[0]) + .5) * wrap.CELL - wrap.PAD; gb = (np.arange(vs.shape[1]) + .5) * wrap.CELL - wrap.PAD; gz = L / 2 - ga; ring_ = (np.abs(gz[:, None] - z) < r * 1.5) & (gb[None] > y + r * .75) & (gb[None] < y + r * 1.5) & (vs.z > 0); edge_ = float(np.quantile(vs.z[ring_], .9)); deep = (vs.z < edge_ - .11) & (np.abs(gz[:, None] - z) < r * 1.35) & (gb[None] > .02) & (gb[None] < y + r * 1.35); deep = N.binary_opening(deep, iterations=3); l, q = N.label(deep); big_ = l == 1 + np.argmax(N.sum(deep, l, range(1, q + 1))); big_ = N.binary_fill_holes(big_)
        pts_ = []
        for j in np.flatnonzero((gb > y - r * .25) & (gb < y + r * 1.3)):
            i = np.flatnonzero(big_[:, j])
            if len(i) > 4: pts_ += [(gz[i[0]], gb[j]), (gz[i[-1]], gb[j])]
        for i in np.flatnonzero(np.abs(gz - z) < r * .8):
            j = np.flatnonzero(big_[i])
            if len(j) > 4: pts_.append((gz[i], gb[j[-1]]))
        # Meshy always sets the wheels a little further forward than they were drawn: look for the rim around there
        ze = z + (.085 if z > 0 else .165); q = V(pts_); q = q[np.abs(np.hypot(q[:, 0] - ze, q[:, 1] - y) - r) < .11]; w_ = np.ones(len(q))
        for _ in range(12): S = np.c_[2 * q, np.ones(len(q))] * w_[:, None]; sol = np.linalg.lstsq(S, (q ** 2).sum(1) * w_, rcond=None)[0]; rr_ = np.sqrt(sol[2] + sol[0] ** 2 + sol[1] ** 2); w_ = 1 / (1 + (np.abs(np.hypot(*(q - sol[:2]).T) - rr_) / .012) ** 2)
        ok_ = len(q) > 20 and abs(sol[0] - ze) < .10 and .85 < rr_ / r < 1.14; z2, y2, r2 = (float(sol[0]), float(sol[1]), float(rr_)) if ok_ else (ze, y, r * .96); A.append((z2, y2, r2)); d_ = np.hypot(hc[:, 2] - z2, hc[:, 1] - y2); m = (d_ > r2 * .98) & (d_ < r2 * 1.10) & (hc[:, 1] > y2) & (hf[:, 0] > .3) & ~hm; an = np.digitize(np.arctan2(hc[m, 1] - y2, hc[m, 2] - z2), np.linspace(.35, np.pi - .35, 13)); lips.append(float(np.median([hc[m, 0][an == j].max() for j in range(1, 13) if (an == j).any()]))); print(f'  arch: drawn {z:.2f} r {r:.2f}, body {z2:.2f} r {r2:.2f}, lip at {lips[-1]:.3f}', '' if ok_ else f'KEPT DRAWN, body said {sol[:2]} {rr_}')
    # the arches pin the drawing down; the panel lines, read off the drawing, move with it
    an_ = np.linspace(-.3, np.pi + .3, 30); P0, P1 = [], []
    for (z, y, r), (z2, y2, r2) in zip(drawn, A): P0 += [(L / 2 - z + np.cos(a_) * r * k_, y + np.sin(a_) * r * k_) for a_ in an_ for k_ in (1, 1.15)]; P1 += [(L / 2 - z2 + np.cos(a_) * r2 * k_, y2 + np.sin(a_) * r2 * k_) for a_ in an_ for k_ in (1, 1.15)]
    for e_ in (0., L): P0 += [(e_, h_) for h_ in np.linspace(.1, H * .8, 20)]; P1 += [(e_, h_) for h_ in np.linspace(.1, H * .8, 20)]
    wy = W * .8; ends = [(e_, w_) for e_ in (0., L) for w_ in np.linspace(0, W * .8, 5)]; pins = dict(side=(V(P0), V(P1)), top=(V([(L / 2 - z, wy * q) for (z, y, r) in drawn for q in (.9, 1, 1.1)] + ends), V([(L / 2 - z, wy * q) for (z, y, r) in A for q in (.9, 1, 1.1)] + ends)))
    for nm, (k_, c_) in M.items(): views[nm] = q = views.get(nm) or wrap.View(nm, hv, ht, hm | hw_, L, H, W); r_ = q.fit(k_, c_, pins[nm] if nm in pins else None); print(f'  {nm}: lines off by {r_[0] * 100:.1f} cm, now {r_[1] * 100:.1f} cm (largest nudge {r_[2] * 100:.0f} cm)')
    def moved(nm, P, k_):
        if C.get('metres'): return V([(L / 2 - a, b) for a, b in Polygon(P).segmentize(.06).exterior.coords[:-1]])
        P = Polygon(P).segmentize(.06 / k_[0]).exterior.coords[:-1]; q = V(P) * k_; return q + views[nm].nudge(q)
    side = lambda P: [(float(L / 2 - a), float(b)) for a, b in moved('side', P, (L, H))]; top = lambda P: [(float(L / 2 - a), float(b) if w_[1] > -.05 else -.12) for (a, b), w_ in zip(moved('top', P, (L, W)), Polygon(P).segmentize(.06 if C.get('metres') else .06 / L).exterior.coords[:-1])]
    R = float(np.clip(np.mean([a[2] for a in A]) * .905, .30, .44)); lift = R + .012 - np.mean([a[1] for a in A]); lift = float(np.clip(lift, -.02, .14)); fore = -(A[0][0] + A[1][0]) / 2; wb = A[0][0] - A[1][0]
    for z, y, r in A:
        dz, dy = z - hc[:, 2], y - hc[:, 1]; rr = np.hypot(dz, dy); fixed[(rr < r * 1.12) & (hc[:, 1] < y + r * 1.05) & ((hf[:, 2] * dz + hf[:, 1] * dy) / np.maximum(rr, 1e-6) > .5) & (np.abs(hf[:, 0]) < .8)] = 2; fixed[(rr < r * .93) & (hc[:, 0] < W * .86)] = 2
    fixed[(hf[:, 1] < -.75) & (hc[:, 1] < .25)] = 2; fixed[hw_] = 1 if C['sheet'] == 'kitsune' else 2; fixed[hm] = np.where(hc[hm, 1] < (hb - .015) * H, 2, np.where(hf[hm, 2] < -.75, 3, 0))
    for nm, poly, cl_ in C.get('lamps', []): a_, b_ = wrap.AX[nm][:2]; fixed[contains_xy(Polygon(poly), hc[:, a_], hc[:, b_]) & (hf[:, wrap.AX[nm][2]] * wrap.AX[nm][3] > .1) & (np.abs(hc[:, 2]) > L * .38)] = cl_
    lab, pairs = wrap.paint(hv, ht, views, fixed); lab = vector.tidy(hv, ht, lab, pairs, hm | hw_)
    raw = hv.copy(); glass_ = panes.sweep(hv, ht, lab, hc, hf, L, hm | hw_); rn = smooth.calm(raw, ht, smooth.normals(raw, ht), 26, .014); gp = np.unique(ht[lab == 3]); rn[gp] = panes.glaze(hv[gp], rn[gp], glass_, .5); lv_ = hv[:len(lv_)].copy()
    v, t = thin(lv_, lt_, C.get('tris', 15000)); v[np.abs(v[:, 0]) < 2e-3, 0] = 0; fv, ft = thin(lv_, lt_, 2600); cv, cn, ct = corners(lv_, lt_, 30); k = np.linalg.norm(np.cross(v[t[:, 1]] - v[t[:, 0]], v[t[:, 2]] - v[t[:, 0]]), axis=1) > 1e-10; t = t[k]; v, n, t = corners(v, t, 32); n = panes.glaze(v, borrow(v, n, cv, cn, cKDTree(cv)), glass_); e = (v[:, 0] == 0) & (np.abs(n[:, 0]) < .5); n[e, 0] = 0; n /= np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-9)
    s = Skin(v, n, t); s.mats = list(SW)
    # panels
    P = s.mark; g = .0035; P('side', side(C['front']), None, 'front_stock', edge=g); P('side', side(C['rear']), None, 'rear_stock', edge=g); hz = [z_ for z_, w in top(C['hood']) if w <= 0]; hz = [max(hz), min(hz)]; low = .36 * H; P('top', top(C['hood']), lambda c, n: (c[:, 1] > low) & (n[:, 1] > -.3), 'hood_', edge=g)
    if 'boot' in C: bt = C.get('boot_top', 9) * H; P('top', top(C['boot']), lambda c, n: (c[:, 1] > .50 * H) & (c[:, 1] < bt) & (n[:, 1] > -.3), 'Boot', edge=g)
    if 'hatch' in C: P('rear', [(w * W, h * H) for w, h in C['hatch']], lambda c, n: (c[:, 2] < Z(.84)) & (n[:, 2] < .1), 'Boot', edge=g)
    P('side', side(C['door']), lambda c, n: c[:, 0] > .60 * W, 'Door', edge=g); P('side', side(C['skirt']), lambda c, n: c[:, 0] > .45 * W, 'skirt_stock', edge=g)
    if 'wing' in C: P('side', side(C['wing']), None, 'wing_stock')
    zs = [float(Z(m0)) + .03, float(Z(m1)) - .03]; P('side', [(zs[0], (hb - .12) * H), (zs[0], 2), (zs[1], 2), (zs[1], (hb - .12) * H)], isM, 'Mirror'); [s.cut('side', [(-9, y), (9, y), (9, y + 9), (-9, y + 9)], None) for y in (.055, .115, .195)]
    win = s.part == (s.parts.index('wing_stock') if 'wing_stock' in s.parts else -1); paint_u = []
    wingname = 'wing_stock' in s.parts; src = skin.source(HERE / f"models/{C['sheet']}_tex.glb", L); skin.sheet(s, src, hv, ht, lab, lambda nm: s.mat == SWI[nm] if nm in SWI else np.zeros(len(s.t), bool), C.get('px', 2048), RES / f'Textures/{id_}.png', RES / f'Textures/{id_}_glow.png', low=C.get('low', 0.), drawn=C.get('lamps') if C.get('exact') else None, shape=(hv, ht, rn), line=(lambda p, n_: contains_xy(Polygon(C['two']), p[:, 2], p[:, 1]) & ((p[:, 2] > 1.5) | (p[:, 0] > .62) | (p[:, 2] < -1.75))) if 'two' in C else None); win = s.part == (s.parts.index('wing_stock') if wingname else -1)
    im_ = np.asarray(Image.open(RES / f'Textures/{id_}.png')).astype(int)[::-1]; dt = N.distance_transform_edt((im_[..., 0] > 250) & (im_[..., 2] < 8)); q = np.unravel_index(dt.argmax(), dt.shape); plain = V([(q[1] + .5) / im_.shape[1], (q[0] + .5) / im_.shape[0]]); group = np.zeros(len(s.t), int); sp_ = np.asarray(Image.open(RES / f'Textures/{id_}_shape.png')).copy(); cy_, cx_ = sp_.shape[0] - 1 - q[0], q[1]; sp_[max(cy_ - 14, 0):cy_ + 15, max(cx_ - 14, 0):cx_ + 15] = 128; Image.fromarray(sp_).save(RES / f'Textures/{id_}_shape.png', optimize=True)
    up_ = V([0, lift, fore]); body = s.v; s.v = s.v + up_; shade = lambda v: np.clip(.62 + (v[:, 1] - .10) * 1.6, .62, 1)
    def piece(part, both=True, warp=None, all=None, skin=None):
        k = s.part == s.parts.index(part); acc = {}
        for gr in np.unique(group[k]):
            q = s.t[k & (group == gr)]; vv = warp(s.v.copy()) if warp else s.v; uv = s.uv; mm = skin or 'CarBody'
            if skin: uv = np.where(np.abs(s.n[:, [1]]) > .6, vv[:, [0, 2]], np.where(np.abs(s.n[:, [0]]) > .6, vv[:, [2, 1]], vv[:, [0, 1]]))
            i, j = np.unique(q, return_inverse=True); q = j.reshape(-1, 3); lst = [(vv[i], s.n[i], q)] + ([mirror(vv[i], s.n[i], q)] if both else []); V_, N_, T_ = join(lst); new = (V_, N_, T_, cat([uv[i]] * len(lst)), shade(V_)); acc[mm] = new if mm not in acc else tuple(cat([a, b + (len(acc[mm][0]) if z == 2 else 0)]) for z, (a, b) in enumerate(zip(acc[mm], new)))
        return acc
    pts = lambda part: s.v[np.unique(s.t[s.part == s.parts.index(part)])]; car = Book(); COL['CarBody'] = ((.8, .8, .8), .4, .3); car.add('Body', piece('Body')); car.mats[car.mat('CarBody')]['map'] = 'cut'
    for nm in ('Door', 'Mirror'): q = pts(nm); h = V([q[:, 0].mean(), q[:, 1].mean(), q[:, 2].max() - .03]); p = piece(nm, False); car.add(nm + '_R', p, h); car.add(nm + '_L', {m: (*mirror(v, n, t), uv, sh_) for m, (v, n, t, uv, sh_) in p.items()}, h * (-1, 1, 1))
    q = pts('Boot'); car.add('Boot', piece('Boot'), (0, float(q[:, 1].mean()), float(q[:, 2].mean()))); hq, bq = pts('hood_'), q; z_hi, z_lo = hz[0] + fore, hz[-1] + fore
    # dark frame, an engine, beams: nothing of it may show through the skin
    sk_ = cKDTree(hv[ht].mean(1) + up_); skn = wrap.faces(hv, ht); skc = hv[ht].mean(1) + up_
    def under(p, deep=.014): q = p * (np.where(p[:, :1] < 0, -1, 1), 1, 1) if False else np.c_[np.abs(p[:, 0]), p[:, 1:]]; d, j = sk_.query(q, k=5); return (((q[:, None] - skc[j]) * skn[j]).sum(2) < -deep).all(1)
    def hidden(d_):
        out_ = {}
        for m_, a_ in d_.items():
            v_, n_, t_ = a_[:3]; ok = under(v_); k_ = ok[t_].all(1) & under(v_[t_].mean(1))
            if k_.any(): out_[m_] = (v_, n_, t_[k_], *a_[3:])
        return out_
    _add = car.add; car.add = lambda nm, d_, *a_: _add(nm, hidden(d_) if nm == 'Frame' else d_, *a_) if nm != 'Frame' or hidden(d_) else None
    fw, fn = fv + up_, normals(fv, ft); cc = fv[ft].mean(1); uu = (L / 2 - cc[:, 2]) / L; w = ~isM(cc, None) & (cc[:, 1] > .10) & ~((np.abs(cc[:, 2]) > L * .33) & (cc[:, 1] < .24)) & (cc[:, 2] < L / 2 - .24) & (cc[:, 2] > -L / 2 + .20) & (cc[:, 0] < W * .84)
    if 'wing' in C: w &= ~contains_xy(Polygon(side(C['wing'])).buffer(.04), cc[:, 2], cc[:, 1])
    hx = float(hq[:, 0].max()); lid = bulge(fw[:, 2], z_lo - .10, z_hi + .08, .10) * (fv[:, 0] < hx) * (fv[:, 1] > .40 * H); deck = bulge(fw[:, 2], bq[:, 2].min() - .08, bq[:, 2].max() + .06, .10) * (fv[:, 0] < float(bq[:, 0].max())) * (fv[:, 1] > .5 * H) if 'boot' in C else 0 * lid; mx = np.maximum(lid, deck)[:, None]; mid = C.get('mid')
    iv = (fw - fn * .050) * (1 - mx) + (fw - V([0, 1, 0]) * ((.26 if mid else .40) * lid + (.36 if mid else .22) * deck)[:, None]) * mx; iv[:, 0] = np.maximum(iv[:, 0], 0); fr = join([(iv, fn, ft[w]), mirror(iv, fn, ft[w])]); car.add('Frame', dict(Trim_Black=(*fr, np.zeros((len(fr[0]), 2)), np.full(len(fr[0]), .4))))
    hy = lambda x, z: float(near(s, 'hood_', x, z)); ez = float(bq[:, 2].mean()) + .12 if mid else z_lo + (z_hi - z_lo) * .48; ey = (float(near(s, 'Boot', 0, ez)) if mid else hy(0, ez)) - .30; car.add('Frame', packed(engine((0, ey, ez), .85 if mid else min(1, (z_hi - z_lo) / 1.0))))
    zf, zr = L / 2 + fore, -L / 2 + fore; bm = lift + .32; car.add('Frame', packed(dict(Trim_Black=join([box((0, bm, zf - .36), (W * .55, .05, .022)), box((.42, bm, zf - .52), (.035, .045, .18)), box((-.42, bm, zf - .52), (.035, .045, .18)), box((0, bm + .02, zr + .28), (W * .52, .05, .022)), box((0, bm - .04, zf - .48), (.34, .15, .025))]))))
    # wheels
    for (ni, wheel, piv, ps) in K.old_wheels(base):
        front = piv[2] > 0; old_r = max(np.abs(v[:, 1]).max() for _, v, *_ in ps); sgn = float(np.sign(piv[0])); hw = max((v[:, 0] * sgn).max() for _, v, *_ in ps); wide = 1.12 if mid and not front else 1.0; tr = lips[0 if front else 1] - .012 - hw * wide; C.setdefault('tr', []).append(tr)
        car.add(ni, {json.dumps(m_): (v * (wide, R / old_r, R / old_r), n, t, uv, sh_) for m_, v, n, t, uv, sh_ in ps}, (0, 0, 0), wheel); car.parts[-1]['pivot'] = [float(np.sign(piv[0]) * tr), R, float(np.sign(piv[2]) * wb / 2)]
    car.save(id_); track = float(np.mean(C.pop('tr'))); nowing = ~win; roof = float(s.v[np.unique(s.t[nowing])][:, 1].max())
    # ---------------- what can be bolted on
    k = Book(); tail = s.v[np.unique(s.t[nowing])]; m = (np.abs(tail[:, 0]) < .45) & (tail[:, 2] > zr + .15) & (tail[:, 2] < zr + .35); dy, dz = float(tail[m, 1].max()) - D['deck'], zr - D['tail']; okit = K.old_kit(base)
    def fetch(names, move, keep=lambda m, c: True, sx=1.):
        for nm, _, _, ps in okit:
            if nm in names:
                for m_, v, n, t, uv, sh_ in ps:
                    if keep(m_, len(t)): u_, j = np.unique(t, return_inverse=True); k.add(nm, {json.dumps(m_): (v[u_] * (sx, 1, 1) + V(move), n[u_], j.reshape(-1, 3), uv[u_], sh_[u_])})
    def front(e):
        def f(v): w = np.clip((v[:, 2] - (zf - .78)) / .5, 0, 1) * np.clip((.06 * H + lift - v[:, 1]) / .02, 0, 1); v[:, 2] += e * w; v[:, 0] *= 1 + e * .35 * w; v[:, 1] -= e * .12 * w; return v
        return f
    def rear(e):
        def f(v): w = np.clip((zr + .48 - v[:, 2]) / .35, 0, 1) * np.clip((.17 * H + lift - v[:, 1]) / .12, 0, 1); v[:, 2] -= e * w; return v
        return f
    k.add('front_stock', piece('front_stock')); k.mats[k.mat('CarBody')]['map'] = 'cut'; k.add('front_street', piece('front_stock', warp=front(.045))); k.add('front_race', piece('front_stock', warp=front(.10))); fq = pts('front_stock'); fx = float(fq[:, 0].max()); bl = []
    for m_ in (1, -1): bl += [box((m_ * (fx - .03), .26 * H + lift * .5, zf - .47), (.055, .004, .12)), box((m_ * (fx - .04), .19 * H + lift * .5, zf - .43), (.060, .004, .12)), box((m_ * fx * .80, .07 * H + lift, zf - .13), (.004, .055, .07))]
    k.add('front_race', packed(dict(Kit_Carbon=join(bl)))); k.add('front_street', packed(dict(Kit_Carbon=join(bl[1:2] + bl[4:5])))); k.add('rear_stock', piece('rear_stock')); k.add('rear_street', piece('rear_stock', warp=rear(.05))); k.add('rear_race', piece('rear_stock', warp=rear(.12))); k.add('rear_race', packed(dict(Kit_Carbon=join([box((x, .07 * H + lift, zr + .12), (.004, .065, .13)) for x in (-.62, -.38, -.12, .12, .38, .62)]))))
    sq = pts('skirt_stock'); sx, sz, sl = float(sq[:, 0].max()), float(sq[:, 2].mean()), float(np.ptp(sq[:, 2])) / 2; sy = float(sq[:, 1].min()); k.add('skirt_stock', piece('skirt_stock')); k.add('skirt_street', piece('skirt_stock')); k.add('skirt_street', packed(dict(Kit_Carbon=join([box((m_ * (sx - .035), sy + .004, sz), (.065, .007, sl * .88)) for m_ in (1, -1)])))); k.add('skirt_blade', piece('skirt_stock')); k.add('skirt_blade', packed(dict(Kit_Carbon=join([box((m_ * (sx - .015), sy + .002, sz), (.095, .007, sl * .92)) for m_ in (1, -1)] + [box((m_ * (sx + .075), sy + .042, sz + d), (.005, .045, w_)) for m_ in (1, -1) for d, w_ in ((-sl * .78, .14), (sl * .80, .10))]))))
    k.add('hood_', piece('hood_')); k.add('hood_carbon', packed(dict(Kit_Carbon=box((0, hy(0, ez) - .08 if not mid else .45, z_lo + .3), (.002, .002, .002)))))
    from scipy.interpolate import griddata; q = s.v[np.unique(s.t[(s.part == s.parts.index('hood_')) & (s.face()[:, 1] > .5)])]; q = cat([q, q * (-1, 1, 1)]); T = lambda z: z_lo + (np.asarray(z) - 1.115) / .88 * (z_hi - z_lo); ss = lambda u: np.clip(u, 0, 1) ** 2 * (3 - 2 * np.clip(u, 0, 1)); wall = lambda x, w, e=.035: ss((w - np.abs(x)) / e); pu = plain
    def patch(half_, a_, b_, lift_, M_=(41, 61)):
        x, z = np.meshgrid(np.linspace(-half_, half_, M_[0]), np.linspace(a_, b_, M_[1]), indexing='ij'); zz = T(z); y = griddata(q[:, [0, 2]], q[:, 1], (x, zz), 'linear'); y = np.where(np.isnan(y), griddata(q[:, [0, 2]], q[:, 1], (x, zz), 'nearest'), y); y = N.gaussian_filter(y, 2); v = np.stack([x, y + lift_(x, z), zz], -1).reshape(-1, 3); i = np.arange(M_[0] * M_[1]).reshape(M_); a, b, c_, d = i[:-1, :-1].ravel(), i[1:, :-1].ravel(), i[1:, 1:].ravel(), i[:-1, 1:].ravel(); t = cat([np.stack([a, c_, b], 1), np.stack([a, d, c_], 1)]); f = np.cross(v[t[:, 1]] - v[t[:, 0]], v[t[:, 2]] - v[t[:, 0]]); t = t if f[:, 1].mean() > 0 else t[:, ::-1]; v, n, t = corners(v, t, 35); return {'CarBody': (v, n, t, np.tile(pu, (len(v), 1)), np.ones(len(v)))}
    hq_ = lambda x, z: hy(x, float(T(z))); k.add('hood_vent', patch(.150, 1.20, 1.76, lambda x, z: -.006 + .026 * wall(x, .145) * ss((z - 1.21) / .08) * ss((1.75 - z) / .05))); k.add('hood_vent', packed(dict(Trim_Black=join([box((0, hq_(0, z) + .021, float(T(z))), (.095, .003, .020)) for z in np.linspace(1.33, 1.62, 6)]), Kit_Carbon=join([box((0, hq_(0, z) + .031, float(T(z)) - .022), (.100, .0025, .015)) for z in np.linspace(1.33, 1.62, 6)]))))
    k.add('hood_scoop', patch(.165, 1.13, 1.56, lambda x, z: -.008 + .098 * wall(x, .155, .05) * ss((z - 1.13) / .32))); k.add('hood_scoop', packed(dict(Trim_Black=box((0, hq_(0, 1.55) + .036, float(T(1.558))), (.112, .032, .004)), Kit_Carbon=box((0, hq_(0, 1.55) + .078, float(T(1.56))), (.122, .006, .012)))))
    rw = lambda x: ss((.065 - np.abs(np.abs(x) - .085)) / .03); k.add('hood_ram', patch(.160, 1.13, 1.74, lambda x, z: -.007 + .066 * rw(x) * ss((z - 1.13) / .30))); k.add('hood_ram', packed(dict(Trim_Black=join([box((m_ * .085, hq_(.08, 1.73) + .026, float(T(1.738))), (.045, .024, .004)) for m_ in (1, -1)]))))
    k.add('hood_cowl', patch(.20, 1.12, 1.95, lambda x, z: -.006 + .070 * wall(x, .195, .07) * np.clip((1.95 - z) / .80, 0, 1) ** 1.3 * ss((z - 1.12) / .05))); oh = [v[np.unique(t)] for nm, _, _, ps in okit if nm == 'hood_blower' for m_, v, n, t, *_ in ps if len(t) < 1200]
    if oh: oc = cat(oh); fetch(['hood_blower'], (0, hy(0, float(T(1.5))) - float(oc[:, 1].min()) - .035, float(T(1.5)) - float((oc[:, 2].min() + oc[:, 2].max()) / 2)), lambda m_, c_: c_ < 1200)
    if 'wing_stock' in s.parts: k.add('wing_stock', piece('wing_stock'))
    else: k.add('wing_stock', packed(dict(Kit_Carbon=box((0, .5, zr + .6), (.002, .002, .002)))))
    fetch([f'wing_{x}' for x in ('lip', 'duck', 'gt', 'swan', 'drag')], (0, dy, dz)); fetch(['roof_scoop', 'roof_fins', 'roof_rack'], (0, roof - D['roof'] + .006, 0)); k.add('exh_stock', packed(dict(Kit_Carbon=box((0, .4, zr + .5), (.002, .002, .002))))); zs_ = sq[:, 2]; z1_, z0_ = float(zs_.max()), float(max(zs_.min(), A[1][0] + fore + R * 1.12)); low_ = sq[sq[:, 1] < sy + .16]; X_, hy_ = pipes.sets(views['rear'], lift, fore, H, (float(np.quantile(low_[:, 0], .97)), sy, z0_, z0_ + (z1_ - z0_) * .55), A, C.get('exh_y')); [k.add(nm, packed(d_)) for nm, d_ in X_.items()]
    rq = s.v[np.unique(s.t[s.part != s.parts.index('Mirror')])]; best = None
    for h in np.linspace(.24, .62, 20):
        y = h * H + lift; m = (np.abs(rq[:, 0]) < .27) & (np.abs(rq[:, 1] - y) < .06) & (rq[:, 2] < zr + .6)
        if m.sum() > 8: z = np.sort(rq[m, 2]); z0 = z[:max(3, len(z) // 3)].mean(); sp = np.ptp(z[:len(z) * 2 // 3 + 1]); scr = sp * 2 + (z0 - zr) * .6 + abs(h - .40) * .3; best = (scr, y, z0) if best is None or scr < best[0] else best
    k.bones = [dict(name='Tip', at=[.42, hy_ + lift, float(-views['rear'].z[int((.42 + wrap.PAD) / wrap.CELL), int((hy_ + wrap.PAD) / wrap.CELL)]) + fore - .02]), dict(name='Plate', at=[0, best[1], best[2] - .012]), dict(name='Glow', at=[1, .12, zf])]; k.save('kit_' + id_); spec = dict(wheelbase=round(wb, 3), track=round(track, 3), radius=round(R, 3), length=L, width=round(float(max(lips)) * 2 + .02, 2), roof=round(roof, 2)); (HERE / f'wheels/spec_{id_}.json').write_text(json.dumps(spec)); print(id_, spec, 'lift', round(lift, 3)); return s
if __name__ == '__main__': [build(a) for a in (sys.argv[1:] or CARS)]

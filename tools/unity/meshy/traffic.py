"""Everyday traffic: a Meshy body in one piece, its design sheet printed on, wheels from the game's own set, and a small copy for far away.   python3 traffic.py [sedan ...]"""
import sys; from car import *; import car as K, skin, wrap, fleetcar, smooth; from scipy import ndimage as N; from scipy.ndimage import map_coordinates; from PIL import Image
# boxes are (left, top, right, bottom) as shares of the drawing; glass and lamps exist only inside them
CAR = dict(glass=dict(side=[(.30, 0, .91, .42)], top=[(.20, .08, .46, .92), (.74, .08, .98, .92)], front=[(.1, 0, .9, .38)], rear=[(.1, 0, .9, .38)]), lamps=dict(side=[(0, .3, .16, .9), (.88, .3, 1, .8)], top=[(0, 0, .2, 1)], front=[(0, .35, 1, .8)], rear=[(0, .33, 1, .62)]))
FLEET = dict(
    sedan=dict(CAR, length=4.72, plain=[(.45, .38, .80, .55)]), hatch=dict(CAR, length=4.05, plain=[(.30, .55, .74, .93), (.45, .40, .82, .55)]), estate=dict(CAR, length=4.80, plain=[(.30, .55, .72, .93), (.45, .40, .76, .55)]), suv=dict(CAR, length=4.68, plain=[(.45, .38, .80, .55)], clean=False),
    pickup=dict(length=5.35, plain=[(.43, .36, .70, .5)], clean=False, glass=dict(side=[(.30, 0, .72, .42)], top=[(.2, .08, .44, .92)], front=[(.1, 0, .9, .38)], rear=[(.2, .05, .8, .27)]), lamps=dict(side=[(0, .35, .14, .7), (.93, .3, 1, .75)], top=[(0, 0, .2, 1)], front=[(0, .35, 1, .62)], rear=[(0, .3, .2, .75), (.8, .3, 1, .75)])),
    van=dict(length=5.70, clean=False, flat=True, glass=dict(side=[(.18, .15, .40, .43)], top=[(.08, .1, .28, .9)], front=[(.1, .12, .9, .48)]), lamps=dict(side=[(0, .45, .12, .85), (.955, .45, 1, .85)], front=[(0, .45, 1, .72)], rear=[(0, .42, .18, .8), (.82, .42, 1, .8)])),
    lorry=dict(old='truck', length=7.40, flat=True, open=True, rear=(-2.03, .17, .50), trim=lambda c, H, L: (c[:, 2] < L / 2 - .25 * L) & (c[:, 1] < .262 * H), glass=dict(side=[(.04, .2, .20, .56)], front=[(.1, .18, .9, .55)]), lamps=dict(side=[(0, .7, .06, 1)], front=[(0, .74, 1, .95)], rear=[(0, .82, 1, 1)]), two=lambda p, H, L: (p[:, 2] < L / 2 - .262 * L) & (p[:, 1] > .26 * H)),
    bus=dict(length=11.0, flat=True, glass=dict(side=[(.02, .14, .985, .64), (.07, .14, .205, .97), (.555, .14, .685, .97)], front=[(.06, .05, .94, .70)], rear=[(.08, .06, .92, .56)]), lamps=dict(side=[(0, .68, .05, .95)], front=[(0, .62, 1, .95)], rear=[(0, .52, .2, .92), (.8, .52, 1, .92)]), two=lambda p, H, L: (p[:, 1] > .30 * H) & (p[:, 1] < .56 * H)))
BAR = lambda x0, x1, y0=0, y1=1: [(x0, y0), (x1, y0), (x1, y1), (x0, y1)]
# the black posts between side windows, as outlines on the side drawing
POSTS = dict(
    sedan=[[(.573, 0), (.604, 0), (.602, .38), (.549, .38)], BAR(.706, .724, 0, .38)],
    hatch=[[(.599, 0), (.631, 0), (.631, .42), (.575, .42)], BAR(.753, .773, 0, .42)],
    estate=[[(.554, 0), (.578, 0), (.569, .42), (.527, .42)], BAR(.687, .704, 0, .42), [(.709, .06), (.733, .06), (.774, .42), (.750, .42)]],
    suv=[[(.567, 0), (.596, 0), (.592, .42), (.544, .42)], BAR(.718, .735, 0, .42), [(.732, .06), (.751, .06), (.803, .42), (.772, .42)]],
    pickup=[[(.512, 0), (.542, 0), (.542, .42), (.499, .42)]],
    van=[[(.289, .15), (.303, .15), (.288, .52), (.274, .52)]],
    bus=[BAR(*q, .1, .66) for q in ((.196, .221), (.331, .344), (.451, .466), (.540, .563), (.667, .692), (.788, .802), (.894, .907))] + [BAR(.130, .150, .1, 1), BAR(.607, .627, .1, 1), BAR(.196, .208, .6, 1), BAR(.555, .563, .6, 1), BAR(.02, .99, .1, .245), BAR(.207, .556, .595, .66), BAR(.680, .99, .595, .66)])
# the gaps round the doors, as lines on the side drawing
SEAMS = dict(
    sedan=[[(.335, .365), (.320, .40), (.314, .50), (.312, .62), (.316, .90), (.320, .915)], [(.575, .345), (.568, .45), (.565, .60), (.566, .90)], [(.320, .915), (.66, .895), (.695, .87), (.715, .72), (.75, .58), (.778, .47), (.785, .40), (.778, .345)]],
    hatch=[[(.345, .375), (.331, .41), (.328, .50), (.332, .70), (.338, .88), (.344, .917)], [(.600, .36), (.597, .60), (.598, .89)], [(.344, .917), (.69, .893), (.715, .86), (.735, .72), (.77, .60), (.82, .44), (.836, .33), (.834, .28)]],
    estate=[[(.325, .39), (.312, .46), (.310, .60), (.312, .85), (.317, .905)], [(.550, .375), (.541, .47), (.539, .65), (.541, .89)], [(.317, .905), (.65, .888), (.675, .85), (.70, .72), (.74, .57), (.768, .43), (.765, .365)]],
    suv=[[(.335, .39), (.331, .50), (.330, .65), (.333, .80)], [(.569, .365), (.562, .50), (.560, .80)], [(.785, .345), (.795, .40), (.796, .47), (.790, .56)]],
    pickup=[[(.330, .33), (.318, .42), (.313, .55), (.313, .75), (.325, .838)], [(.520, .345), (.5195, .835)], [(.325, .838), (.645, .83), (.668, .80), (.675, .68), (.688, .50), (.700, .34), (.698, .10)]],
    van=[[(.219, .36), (.219, .66)], [(.395, .16), (.393, .35), (.389, .64), (.372, .69), (.370, .79)], [(.418, .04), (.412, .5), (.410, .79)], [(.664, .04), (.664, .79)]])
def views_of(sheet, C):
    """The drawing's classes, kept to what each box allows."""
    M = fleetcar.maps(sheet, False); out = {}
    for v, (k, c) in M.items():
        H, W = k.shape; k = k.copy(); y, x = np.mgrid[0:H, 0:W]; x = x / W; y = y / H; inside = lambda l: np.any([(x >= a) & (x <= c_) & (y >= b) & (y <= d) for a, b, c_, d in l], 0) if l else np.zeros(k.shape, bool); gl, la = inside(C['glass'].get(v, [])), inside(C['lamps'].get(v, [])); dark = (k == 2) | (k == 3); k[dark] = 2; k[dark & gl] = 3; k[(k == 2) & inside(C.get('plain', []) if v == 'side' else [])] = 0; 
        if v == 'side':
            for o in POSTS.get(sheet[2:], []): k[(k == 3) & contains_xy(Polygon(o), x, y)] = 2
        k[np.isin(k, (4, 5)) & ~la] = 0; k[np.isin(k, (4, 5)) & la] = 5 if v == 'rear' else 4; k[(k == 4) & (v == 'side') & (x > .5)] = 5
        out[v] = (k, c)
    return out
def arches(vs, L, H, tall):
    """Two round holes in the flank, found by trying circles on the body itself."""
    ga = (np.arange(vs.shape[0]) + .5) * wrap.CELL - wrap.PAD; gz = L / 2 - ga; out = []; an = np.linspace(.35, np.pi - .35, 40); Z = np.where(vs.z < -50, 0, vs.z); at = lambda z, y: map_coordinates(Z, [(L / 2 - z + wrap.PAD) / wrap.CELL - .5, (y + wrap.PAD) / wrap.CELL - .5], order=1, mode='nearest')
    for lo, hi in ((.06, .38), (.60, .92)):
        best = (-9,)
        for stage in range(2):
            if stage == 0: zs, ys, rs = np.arange(lo, hi, .006) * L, np.arange(-.02, .40, .03), np.arange(.30, .62, .02)
            else: zs, ys, rs = L / 2 - best[1] + np.arange(-.04, .041, .01), best[2] + np.arange(-.04, .041, .01), best[3] + np.arange(-.03, .031, .01)
            for u in zs:
                z = L / 2 - u
                for y in ys:
                    for r in rs:
                        if y - .02 < -.03: continue
                        q = at(z + np.cos(an) * (r + .025), y + np.sin(an) * (r + .025)) - at(z + np.cos(an) * (r - .035), y + np.sin(an) * (r - .035)); s = (q > .07).mean() - abs(q[q > .07].std()) * .1 if (q > .07).any() else -1
                        if s > best[0]: best = (s, z, float(y), float(r))
        out.append(best)
    return out
class Pane:
    """One smooth sheet of glass through the spots given: x over (z, y) for the flank, z over (x, y) for the ends."""
    def __init__(s, p, nm):
        s.nm = nm; s.a = 0 if nm == 'side' else 2; s.u = 2 if nm == 'side' else 0; s.m = V([p[:, s.u].mean() if nm == 'side' else 0, p[:, 1].mean()]); w = np.ones(len(p)); M = s.terms(p)[0]; s.few = s.nm == 'side' and np.ptp(p[:, 2]) < .7; M = M[:, :6] if s.few else M
        for sig in (.08, .08, .05, .03, .02, .015, .01, .008, .006, .006): s.c = np.linalg.lstsq(M * w[:, None], p[:, s.a] * w, rcond=None)[0]; r = np.abs(M @ s.c - p[:, s.a]); w = 1 / (1 + (r / sig) ** 2)
        if s.few: s.c = np.r_[s.c, 0, 0]
    def terms(s, p):
        u, y = p[:, s.u] - s.m[0], p[:, 1] - s.m[1]; o = np.ones(len(p)); z = 0 * o
        if s.nm == 'side': return np.stack([o, u, y, u * u, u * y, y * y, u ** 3, u * u * y], 1), np.stack([z, o, z, 2 * u, y, z, 3 * u * u, 2 * u * y], 1), np.stack([z, z, o, z, u, 2 * y, z, u * u], 1)
        q = u * u; return np.stack([o, y, q, y * y, q * y, q * q], 1), np.stack([z, z, 2 * u, z, 2 * u * y, 4 * u * q], 1), np.stack([z, o, z, 2 * y, q, z], 1)
    def onto(s, p): q = p.copy(); q[:, s.a] = s.terms(p)[0] @ s.c; return q
    def normal(s, p): _, du, dy = s.terms(p); n = np.zeros((len(p), 3)); sg = -1 if s.nm == 'rear' else 1; n[:, s.a] = sg; n[:, s.u] = -sg * (du @ s.c); n[:, 1] = -sg * (dy @ s.c); n[:, s.u] += getattr(s, 'turn', 0); return wrap.unit(n)
def glaze(v, n, G, least=.70):
    for g in G.values(): d, _ = g.tree.query(v); q = g.normal(v); m = (d < .010) & ((q * n).sum(1) > least); n[m] = q[m]
    return n
class Drawing:
    """Brightness of the drawing at spots on the body, from whichever view looks at them most squarely."""
    def __init__(s, views, pics): s.w = views; s.p = pics
    def __call__(s, pos, nor):
        g = np.full(len(pos), .8); best = np.full(len(pos), .12)
        for nm, w in s.w.items():
            n = nor[:, w.ax[2]] * w.sg * dict(side=1, top=.97, front=1.02, rear=1.02)[nm]; ok = (n > best) & w.seen(pos, .05)
            if not ok.any(): continue
            p = w.at(pos[ok]); r = p.copy()
            for _ in range(5): r = p - w.nudge(r)
            u = r / w.size; x, y = (u[:, 0], 1 - u[:, 1]) if nm == 'side' else (u[:, 0], .5 - u[:, 1] / 2) if nm == 'top' else (.5 + u[:, 0] / 2, 1 - u[:, 1]); c = s.p[nm]; h, l = c.shape; g[ok] = map_coordinates(c, [np.clip(y, 0, 1) * h - .5, np.clip(x, 0, 1) * l - .5], order=1, mode='nearest') / 255; best[ok] = n[ok]
        return g
def sheet(s, draw, hv, ht, lab, px, path, glow, two, H, L, pad=5, A=(), clean=True, gaps=None):
    skin.unwrap(s, px, pad); y, x, i, pos, nor = skin.spots(s, px); ang = nor; g = draw(pos, nor); c, f = hv[ht].mean(1), wrap.faces(hv, ht); d, j = cKDTree(c).query(pos, k=5, workers=-1); near = j[np.arange(len(j)), (d + .03 * np.clip(.6 - (f[j] * nor[:, None]).sum(2), 0, 2)).argmin(1)]; Fs = lambda r: smooth.sample(pos, nor, hv, ht, np.pad(wrap.fields(hv, ht, lab, 6, soft=r), ((0, 0), (0, 0))), None); S = Fs(.010); soft = lambda a, lo=.38, hi=.62: np.clip((a - lo) / (hi - lo), 0, 1)
    X = Fs(.03); led, tail = (np.clip((X[:, k_] - .04) / .04, 0, 1) * np.clip((g - lo_) / .05, 0, 1) for k_, lo_ in ((4, .87), (5, .80))); glass = np.clip((X[:, 3] - .58) / .10, 0, 1); hole = np.zeros(len(pos))
    for _, z_, y_, r_ in A: rr = np.hypot(pos[:, 2] - z_, pos[:, 1] - y_); flank = nor[:, 0] > .3; hole = np.maximum(hole, np.clip((r_ * 1.01 - rr) / .003 + .5, 0, 1) * (pos[:, 1] < y_ + r_ * 1.1)); m = flank & (rr < r_ + .07) & (rr > r_); g[m] = np.maximum(g[m], .78)
    hv_, ht_, gv, rn, seams, vs = gaps; line = 1 - .8 * np.clip(smooth.sample(pos, nor, hv_, ht_, gv, None)[:, 0], 0, 1)
    if seams:
        from shapely import points, distance; from shapely.geometry import LineString; fl = nor[:, 0] > .35; p_ = vs.at(pos[fl]); r_ = p_.copy()
        for _ in range(5): r_ = p_ - vs.nudge(r_)
        e_ = np.full(fl.sum(), 9.)
        for q in seams: e_ = np.minimum(e_, distance(LineString(np.c_[q[:, 0] * L, (1 - q[:, 1]) * H]), points(r_[:, 0], r_[:, 1])))
        line[fl] = np.minimum(line[fl], np.clip((e_ - .0028) / .0025, .05, 1))
    body = S[:, 0] + S[:, 1]; ring = np.any([(np.hypot(pos[:, 2] - z_, pos[:, 1] - y_) < r_ + .07) & (nor[:, 0] > .3) & (S[:, 2] > .2) & (pos[:, 1] > y_) for _, z_, y_, r_ in A], 0) if len(A) and clean else np.zeros(len(pos), bool); body = np.where(ring, 1, body); paint = soft(body) * line * (1 - hole); lamp = np.maximum(led, tail); paint *= 1 - lamp; glass = glass * (1 - lamp) * (1 - paint); dark = np.clip(g * .42, .05, .22); second = two(pos, H, L) & (paint > .5) if two else np.zeros(len(pos), bool)
    R, G = paint, glass; B = np.where(second, 1, (1 - paint) * (1 - glass) * (1 - lamp) * dark + led * .92 + tail * .47); im, gl = np.zeros((px, px, 3)), np.zeros((px, px, 3)); use = np.zeros((px, px), bool); use[y, x] = True; im[y, x] = np.stack([R, G, B], 1); gl[y, x] = np.stack([tail, led, 0 * led], 1); k = N.distance_transform_edt(~use, return_distances=False, return_indices=True); im, gl = im[tuple(k)], gl[tuple(k)]
    nn = wrap.unit(smooth.sample(pos, nor, hv_, ht_, rn, None)); sh_ = np.zeros((px, px, 3)); sh_[..., 0] = 1; sh_[y, x] = nn; sh_ = sh_[tuple(k)] * .5 + .5
    for a, p in ((im, path), (gl, glow), (sh_, str(path).replace('.png', '_shape.png'))): Image.fromarray((np.clip(a[::-1], 0, 1) * 255).astype(np.uint8)).save(p, optimize=True)
def build(n):
    C = FLEET[n]; id_ = 'traffic_' + C.get('old', n); K.old_wheels(id_); L = C['length']; M = views_of('t_' + n, C); tall = n in ('lorry', 'bus')
    hv, ht = symmetric(str(HERE / f'models/t_{n}.glb'), L); hv, hn, ht = half(hv, ht, 1); hv[:, 1] -= hv[:, 1].min(); lv_, lt_ = hv, ht; hv, ht = wrap.even(hv, ht, .014 if not tall else .024); H, W = hv[:, 1].max(), hv[:, 0].max(); hc, hf = hv[ht].mean(1), wrap.faces(hv, ht); none = np.zeros(len(ht), bool); views = {nm: wrap.View(nm, hv, ht, none, L, H, W) for nm in M}
    A = arches(views['side'], L, H, tall); print(n, f'{W*2:.2f} wide {H:.2f} high', *[f'arch z {a[1]:.2f} y {a[2]:.2f} r {a[3]:.2f} sure {a[0]:.2f};' for a in A])
    if 'rear' in C: A[1] = (1., *C['rear'])
    for nm, (k, c) in M.items(): r_ = views[nm].fit(k, c); print(f'  {nm}: lines off by {r_[0]*100:.1f} cm, now {r_[1]*100:.1f} (largest nudge {r_[2]*100:.0f})')
    fixed = np.full(len(ht), -1)
    for _, z, y, r in A: rr = np.hypot(hc[:, 2] - z, hc[:, 1] - y); fixed[(rr < r * .99)] = 2
    if 'trim' in C: fixed[C['trim'](hc, H, L)] = 2
    fixed[(hf[:, 1] < -.75) & (hc[:, 1] < .5 * H) & (np.abs(hf[:, 0]) < .5)] = 2; lab, _ = wrap.paint(hv, ht, views, fixed); pics = {nm: N.zoom(c, 3, order=3).clip(0, 255) for nm, (k, c) in M.items()}; draw = Drawing(views, pics)
    R = float(np.mean([a[3] for a in A]) * .90); lift = R + .012 - float(np.mean([a[2] for a in A])); fore = -(A[0][1] + A[1][1]) / 2; wb = A[0][1] - A[1][1]; lips = []
    for _, z, y, r in A: d_ = np.hypot(hc[:, 2] - z, hc[:, 1] - y); m = (d_ > r * 1.0) & (d_ < r * 1.12) & (hc[:, 1] > y) & (hf[:, 0] > .3); an = np.digitize(np.arctan2(hc[m, 1] - y, hc[m, 2] - z), np.linspace(.5, np.pi - .5, 11)); lips.append(float(np.median([hc[m, 0][an == j].max() for j in range(1, 11) if (an == j).any()])))
    cv, cn, ct = corners(lv_, lt_, 30); tree = cKDTree(cv); up = V([0, lift, fore])
    n_lv = len(lv_); raw = hv.copy(); met, shade_, gaps = smooth.sheetmetal(hv, ht, .016 if tall else .013, .0008); trimmy = np.zeros(len(hv), bool); trimmy[ht[lab == 2].ravel()] = True; hv = met
    # every window becomes one clean curve: real glass does not follow the lumps of a scan
    from scipy.sparse.csgraph import connected_components as cc_; from scipy.sparse import coo_matrix
    X3 = wrap.fields(hv, ht, lab, 6, soft=.02)[:, 3]; G_ = {}; lc = lab == 3
    for nm, m in (('side', lc & (np.abs(hf[:, 0]) > .6)), ('front', lc & (hf[:, 2] > .25) & (np.abs(hf[:, 0]) <= .6) & (hc[:, 2] > -.05 * L) & (hf[:, 1] > -.1)), ('rear', lc & (hf[:, 2] < -.05) & (np.abs(hf[:, 0]) <= .6) & (hc[:, 2] < 0))):
        if m.sum() < 150: continue
        q_ = ht[m]; _, own = cc_(coo_matrix((np.ones(2 * len(q_)), (np.r_[q_[:, 0], q_[:, 1]], np.r_[q_[:, 1], q_[:, 2]])), (len(hv),) * 2), False); own = own[q_[:, 0]]; n_in = np.bincount(own); idx = np.flatnonzero(m); w0 = 0
        for o_ in np.argsort(-n_in):
            if n_in[o_] < max(120, (.04 if nm == 'side' else .5) * n_in.max()): break
            i_ = np.unique(ht[idx[own == o_]]); core = i_[X3[i_] > .75]; core = core if len(core) > 60 else i_; g_ = G_[f'{nm}{w0}'] = Pane(hv[core], nm); old_ = hv[i_]; new = g_.onto(old_); off = np.abs(new - old_).max(1); new -= g_.normal(new) * (.009 if nm == 'side' else .005); hv[i_] = old_ + (new - old_) * np.clip((X3[i_] - .45) / .25, 0, 1)[:, None] * (off < (.05 if nm == 'side' else .09))[:, None]; g_.tree = cKDTree(hv[i_]); g_.turn = ((w0 % 3) - 1) * .012 if nm == 'side' else 0; w0 += 1
        print(f'  {nm}: {w0} windows')
    # the posts between windows lie in the same sweep as the glass
    sg_ = [g for k_, g in G_.items() if k_.startswith('side')]
    if len(sg_) > 1 and n in POSTS:
        al = np.unique(ht[lc & (np.abs(hf[:, 0]) > .6)]); al = al[X3[al] > .75]; whole = Pane(hv[al], 'side'); lo_, hi_ = np.quantile(hv[al, 1], [.0, 1]); z0_, z1_ = np.quantile(hv[al, 2], [.0, 1]); p_ = np.unique(ht[(lab == 2) & (np.abs(hf[:, 0]) > .5) & (hc[:, 1] > lo_) & (hc[:, 1] < hi_) & (hc[:, 2] > z0_) & (hc[:, 2] < z1_)]); new = whole.onto(hv[p_]); ok_ = np.abs(new - hv[p_]).max(1) < .03; p_, new = p_[ok_], new[ok_]; hv[p_] = new + whole.normal(new) * .004; whole.tree = cKDTree(hv[p_]); whole.turn = 0; G_['post'] = whole
    lv_ = hv[:n_lv].copy(); cv, cn = lv_, shade_[:n_lv]; tree = cKDTree(cv); rn = smooth.calm(raw, ht, smooth.normals(raw, ht)); gp = np.unique(ht[np.isin(lab, (2, 3))]); rn[gp] = glaze(hv[gp], rn[gp], G_, .5); rn[np.abs(raw[:, 0]) < 1e-3, 0] *= .0 if False else 1; gline = (hv, ht, gaps[:, None], rn, None if n not in SEAMS else [V(q) for q in SEAMS[n]], views['side'])
    if C.get('open'):   # the back mudguard came as a closed disc: open it so the wheel shows
        _, z_, y_, r_ = A[1]; q_ = lv_[lt_].mean(1); nq = wrap.faces(lv_, lt_); lt_ = lt_[~((np.hypot(q_[:, 2] - z_, q_[:, 1] - y_) < r_ * .93) & (q_[:, 0] > .45 * W) & (np.abs(nq[:, 0]) > .5))]
    def shell(tris, px, sharp, name, pad):
        v, t = thin(lv_, lt_, tris); v[np.abs(v[:, 0]) < 3e-3, 0] = 0; k = np.linalg.norm(np.cross(v[t[:, 1]] - v[t[:, 0]], v[t[:, 2]] - v[t[:, 0]]), axis=1) > 1e-10; v, n_, t = corners(v, t[k], sharp); own_ = n_.copy(); n_ = borrow(v, n_, cv, cn, tree)
        if C.get('flat'):   # big flat panels keep their own flat shading
            fx = np.cross(v[t[:, 1]] - v[t[:, 0]], v[t[:, 2]] - v[t[:, 0]]); ar = np.linalg.norm(fx, axis=1) / 2; fx = wrap.unit(fx); o_ = np.argsort(ar); big, bn = np.zeros(len(v)), own_.copy()
            for q in range(3): big[t[o_, q]] = np.maximum(big[t[o_, q]], ar[o_])
            for q in range(3): m_ = ar >= big[t[:, q]] * .999; bn[t[m_, q]] = fx[m_]
            m_ = (big > .012) & ((bn * own_).sum(1) > .75); n_[m_] = bn[m_]
        e = (v[:, 0] == 0) & (np.abs(n_[:, 0]) < .5); n_[e, 0] = 0; n_ /= np.maximum(np.linalg.norm(n_, axis=1, keepdims=True), 1e-9); n_ = glaze(v, n_, G_); s = Skin(v, n_, t); sheet(s, draw, hv, ht, lab, px, RES / f'Textures/{name}.png', RES / f'Textures/{name}_glow.png', C.get('two'), H, L, pad, A, C.get('clean', True), gline)
        s.v = s.v + up; m = mirror(s.v, s.n, s.t); sh = np.clip(.62 + (s.v[:, 1] - .10) * 1.6, .62, 1); return tuple(cat([p, r + (len(s.v) if j == 2 else 0)]) for j, (p, r) in enumerate(zip((s.v, s.n, s.t, s.uv, sh), (*m, s.uv, sh))))
    COL['CarBody'] = ((.8, .8, .8), .4, .3); b = Book(); b.add('Body', {'CarBody': shell(C.get('tris', 7500), 2048 if tall else 1024 * 2, 32, id_, 5)}); b.mats[b.mat('CarBody')]['map'] = 'cut'; far = shell(1500, 512, 50, 'far_' + id_, 3); wh = []
    for ni, wheel, piv, ps in K.old_wheels(id_):
        front = piv[2] > 0; old_r = max(np.abs(v[:, 1]).max() for _, v, *_ in ps); sg = float(np.sign(piv[0])); hw = max((v[:, 0] * sg).max() for _, v, *_ in ps); tr = lips[0 if front else 1] - .015 - hw; b.add(ni, {json.dumps(m_): (v * (1, R / old_r, R / old_r), n_, t, uv, sh_) for m_, v, n_, t, uv, sh_ in ps}, (0, 0, 0), wheel); b.parts[-1]['pivot'] = [sg * tr, R, float(np.sign(piv[2]) * wb / 2)]; wh.append((sg, sg * (tr + hw), float(np.sign(piv[2]) * wb / 2)))
    for nm, cl, sg_ in (('BlinkF', 4, 1), ('BlinkR', 5, -1)):   # where the indicators sit: the outer end of each lamp
        m = (lab == cl) & (hc[:, 2] * sg_ > .3 * L); 
        if m.sum() < 20: m = (hc[:, 2] * sg_ > .46 * L) & (np.abs(hc[:, 1] - .45 * H) < .1)
        x_ = float(np.quantile(hc[m, 0], .7)); q = m & (np.abs(hc[:, 0] - x_) < .06); b.bones.append(dict(name=nm, at=[x_, float(np.median(hc[q, 1])) + lift, float((np.quantile(hc[q, 2] * sg_, .8)) * sg_) + fore]))
    b.bones.append(dict(name='Roof', at=[0, float(hv[(np.abs(hv[:, 0]) < .3) & (np.abs(hv[:, 2] + .4) < .2)][:, 1].max()) + lift, -.4 + fore]))
    b.save(id_); d = {'CarBody': far}
    for sg, o, z in wh:
        for key, p in (('Trim_Black', rod(V([o - sg * .24, R, z]), V([o, R, z]), R, 14)), ('Kit_Steel', rod(V([o - sg * .05, R, z]), V([o + sg * .006, R, z]), R * .66, 12))): p = (*p, np.zeros((len(p[0]), 2)), np.ones(len(p[0]))); d[key] = p if key not in d else tuple(cat([x_, y_ + (len(d[key][0]) if j == 2 else 0)]) for j, (x_, y_) in enumerate(zip(d[key], p)))
    f = Book(); f.add('Far', d); f.mats[f.mat('CarBody')]['map'] = 'cut'; f.save('far_' + id_); print(n, f'wheels r {R:.2f} base {wb:.2f} lift {lift:.2f} track {[round(x,2) for x in lips]}')
if __name__ == '__main__': [build(x) for x in (sys.argv[1:] or FLEET)]

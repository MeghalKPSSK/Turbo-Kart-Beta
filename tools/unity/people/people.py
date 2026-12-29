"""The driver (one, for every cabin) and the riders (one for each bike) in street clothes.
   python3 tools/unity/people/people.py [driver bike_vector ...] [--look]        needs MakeHuman's data, see body.py
Writes Resources/Models/driver.bytes and rider_<bike>.bytes. Unity axes: +Z forward, +X right."""
import sys, json, os, time; HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE)
import bpy, numpy as np; from body import *; import dress; from driver import *
from skimage.measure import marching_cubes
OUT = os.path.join(HERE, '../../../UnityGame/Assets/Game/Resources/Models'); FLIP = np.array([-1., 1, 1])
def quads(F): return np.array([t for f in F for t in ((f[0], f[1], f[2]), (f[0], f[2], f[3]))] if len(F[0]) == 4 else F, np.int32)
def tri_normals(v, T): n = np.zeros_like(v); a = np.cross(v[T[:, 1]] - v[T[:, 0]], v[T[:, 2]] - v[T[:, 0]]); [np.add.at(n, T[:, k], a) for k in range(3)]; return n / (np.linalg.norm(n, axis=1, keepdims=True) + 1e-12)
def thin(v, T, extra, ratio):
    """Fewer triangles, keeping what each corner carries: every new vertex takes it from the nearest old one."""
    bpy.ops.wm.read_factory_settings(use_empty=True); me = bpy.data.meshes.new('m'); me.from_pydata(v.tolist(), [], T.tolist()); o = bpy.data.objects.new('m', me); bpy.context.scene.collection.objects.link(o); m = o.modifiers.new('d', 'DECIMATE'); m.ratio = ratio; m.use_collapse_triangulate = True
    e = o.evaluated_get(bpy.context.evaluated_depsgraph_get()).data; nv = np.empty(len(e.vertices) * 3, np.float32); e.vertices.foreach_get('co', nv); nv = nv.reshape(-1, 3).astype(float); nt = np.empty(len(e.loops), np.int32); e.loops.foreach_get('vertex_index', nt); from scipy.spatial import cKDTree; return nv, nt.reshape(-1, 3), extra[cKDTree(v).query(nv)[1]]
class Pack:
    def __init__(self): self.parts, self.mats, self.blob, self.bones = [], [], b'', []
    def add(self, name, material, v, T, uv=None, shade=None, weights=None, colour=(1, 1, 1), normals=None):
        n = tri_normals(v, T) if normals is None else normals; v, n = v * FLIP, n * FLIP       # the game turns every triangle over as it loads
        a = np.zeros((len(v), 2)) if uv is None else uv; b = np.ones((len(v), 2)) if shade is None else np.stack([shade, np.ones(len(v))], 1); q = np.concatenate([v, n, a, b], 1).astype('<f4')
        if material not in [m['name'] for m in self.mats]: self.mats.append(dict(name=material, map='', color=[*colour, 1], metal=0, rough=.8, cut=False))
        self.parts.append(dict(name=name, wheel='', pivot=[0, 0, 0], verts=len(v), indices=int(T.size), subs=[[m['name'] for m in self.mats].index(material), int(T.size)], skin=weights is not None)); self.blob += q.tobytes() + T.astype('<i4').tobytes()
        if weights is not None:
            top = np.argsort(-weights, 1)[:, :4]; w = np.take_along_axis(weights, top, 1); w /= w.sum(1, keepdims=True); self.blob += np.concatenate([top, w], 1).astype('<f4').tobytes()
        print('  ', name, len(v), 'verts', len(T), 'tris')
    def save(self, name): open(f'{OUT}/{name}.bytes', 'wb').write((json.dumps(dict(parts=self.parts, materials=self.mats, bones=self.bones)) + '\n').encode() + self.blob); print(name, os.path.getsize(f'{OUT}/{name}.bytes') // 1024, 'KB')

# ---------------------------------------------------------------- skin: only what shows
def hands(h):
    """Both hands and the lower forearms, finely divided, with colour painted corner by corner: knuckles, creases, nails, veins."""
    F = [[q[0] for q in f] for f in h.group['body']]; ids = [h.names.index(b) for S in 'LR' for b in h.under(f'lowerarm02.{S}')]; near = h.W[:, ids].sum(1) > .35; F = [f for f in F if len(f) == 4 and all(near[i] for i in f)]; used = np.unique(F); at = {i: k for k, i in enumerate(used)}; F = [tuple(at[i] for i in f) for f in F]; rest, W = h.v[used], h.W[used]
    rest, W, F = dress.subdivide(rest, W, F); rest = dress.relax(rest, F, 1); return rest, W, F
def paint_hands(h, v, F):
    """The picture that goes on them: each hand unrolled as its back and its palm. Returns uv per vertex and paints hand.png + hand_nor_gl.png once."""
    uv = np.zeros((len(v), 2)); n = tri_normals(v, quads(F)); S = v[:, 0] > 0; out = {}
    for left in (True, False):
        s = 'L' if left else 'R'; m = S == left; w = h.head[f'wrist.{s}']; d = h.tail[f'finger3-3.{s}'] - w; L = np.linalg.norm(d); d /= L; a = h.head[f'finger2-1.{s}'] - h.head[f'finger5-1.{s}']; a -= d * (a @ d); a /= np.linalg.norm(a); p = np.cross(a, d) * (1 if left else -1); q = v[m] - w; back = (n[m] @ p) * 1.0; uv[m] = np.stack([(q @ a) / .32 + .5, (q @ d) / .36 + .36], 1); out[s] = (w, d, a, p)
    return uv, out
def skin_tint(h, v, n):
    """How each corner of the skin differs from plain: r tint, darkness, shine - baked into a strip of the shade channel."""
    shade = np.ones(len(v)); red = np.zeros(len(v)); nail = np.zeros(len(v))
    for S in 'LR':
        for f in range(1, 6):
            for j in (1, 2, 3):
                b = f'finger{f}-{j}.{S}'; p = h.head[b]; r = np.linalg.norm(v - p, axis=1); red += np.exp(-(r / .010) ** 2) * (.7 if j > 1 else .9)
            a, t = h.head[f'finger{f}-3.{S}'], h.tail[f'finger{f}-3.{S}']; L = np.linalg.norm(t - a); d = (t - a) / L; x = (v - a) @ d / L; red += np.exp(-((v - t) ** 2).sum(1) / .009 ** 2) * .6
            m = (x > -.1) & (np.linalg.norm(v - a - np.outer(x * L, d), axis=1) < .013) & (np.linalg.norm(v - (a + t) / 2, axis=1) < .03); ax = h.plane.get(f'finger{f}-3.{S}'); 
            if ax is None: continue
            up = np.cross(ax, d); up /= np.linalg.norm(up); pal = np.cross(h.head[f'finger2-1.{S}'] - h.head[f'finger5-1.{S}'], h.head[f'finger3-1.{S}'] - h.head[f'wrist.{S}']) * (1 if S == 'L' else -1)
            if f > 1 and up @ pal > 0: up = -up
            side = np.cross(d, up); lat = (v - a) @ side; wide = np.abs(lat[m]).max() if m.any() else .008; k = m & (x > .42) & (x < 1.12) & (n @ up > .55) & (np.abs(lat) < wide * .78); nail[k] = 1
    return red, nail
def person(h, sit, name, garments_from=None):
    P = Pack(); F = [[q[0] for q in f] for f in h.group['body']]; seq = np.linspace(0, 1, 9); top, bot = dress.Cloth(h, 'top'), dress.Cloth(h, 'bottom'); steps = {'top': [], 'bottom': []}; skin = []
    for k in seq: sit(h, k); skin.append(h.skin()[:13380]); steps['top'].append(top.pose(h)); steps['bottom'].append(bot.pose(h))
    hip = h.head['upperleg01.L'][1]; t0 = time.time(); jeans = dress.simulate(bot, steps['bottom'], skin, F, settle=14); low = h.W[:13380, [h.names.index(b) for b in h.names if b.startswith(('pelvis', 'upperleg', 'root', 'spine05'))]].sum(1)
    T = quads([f for f in F if len(f) == 4]); fat = [s + tri_normals(s, T) * (low * .020)[:, None] for s in skin]; y = top.v[:, 1]; pins = np.where(top.rim & (y < hip + .05) & ~top.arm, 0, top.rim * 1.0); shirt = dress.simulate(top, steps['top'], fat, F, pins=pins, settle=16); print(name, 'clothes', round(time.time() - t0), 's'); sit(h, 1.); return P, top, bot, shirt, jeans
def cuffs(cloth, v, inward=.0):
    """Ribbed bands at the wrists, waist and neck: turned from the hem's own loop."""
    out = []
    for loop in dress.loops(cloth.F, len(v)):
        c = v[loop].mean(0); d = np.linalg.svd(v[loop] - c)[2][2]; inside = (v.mean(0) - c); near = v[np.argsort(((v - c) ** 2).sum(1))[:len(loop) * 6]].mean(0) - c
        if near @ d > 0: d = -d       # d points out of the garment
        u = np.cross(d, [0, 0, 1.] if abs(d[2]) < .9 else [1., 0, 0]); u /= np.linalg.norm(u); w = np.cross(d, u); q = v[loop] - c; a = np.arctan2(q @ w, q @ u); r = np.hypot(q @ u, q @ w); o = np.argsort(a); n = 96; t = np.linspace(-np.pi, np.pi, n, endpoint=False); R = np.interp(t, a[o], r[o], period=2 * np.pi); out.append((c, d, u, w, t, R, loop))
    return out
def band(c, d, u, w, t, R, long, shrink, thick=.0035, ribs=48):
    prof = [(-.012, .000), (-.004, .004), (long * .15, .004), (long * .5, .0045), (long * .9, .004), (long, .001), (long * .96, -.004), (long * .3, -.005)]; n = len(t); v = []
    for x, o in prof:
        k = np.clip((x + .012) / (long * .5), 0, 1); r = R * (1 - k) + (R * shrink + (R.mean() * shrink - R * shrink) * .5) * k; r = r + o + .0009 * np.cos(ribs * t) * (o > 0); v.append(c + np.outer(np.cos(t) * r, u) + np.outer(np.sin(t) * r, w) + d * x)
    v = np.concatenate(v); m = len(prof); F = [(i * n + j, i * n + (j + 1) % n, (i + 1) * n + (j + 1) % n, (i + 1) * n + j) for i in range(m - 1) for j in range(n)]; T = quads(F); nn = tri_normals(v, T); mid = v - c; mid -= np.outer(mid @ d, d)
    if (nn[2 * n:4 * n] * mid[2 * n:4 * n]).sum() < 0: T = T[:, ::-1]
    return v, T
def solid(f, lo, hi, step):
    """A smooth mesh round f < 0."""
    ax = [np.arange(a, b, step) for a, b in zip(lo, hi)]; g = np.stack(np.meshgrid(*ax, indexing='ij'), -1); v, t, _, _ = marching_cubes(f(g), 0, spacing=(step,) * 3); v = v + lo
    def grad(p, e=.002): return np.stack([f(p + np.eye(3)[k] * e) - f(p - np.eye(3)[k] * e) for k in range(3)], -1)
    n = grad(v); n /= np.linalg.norm(n, axis=1, keepdims=True) + 1e-9; w = np.cross(v[t[:, 1]] - v[t[:, 0]], v[t[:, 2]] - v[t[:, 0]]); 
    if (w * n[t[:, 0]]).sum() < 0: t = t[:, ::-1]
    return v, t.astype(np.int32), n
def cap(p, a, b, ra, rb): d = b - a; t = np.clip((p - a) @ d / (d @ d), 0, 1); return np.linalg.norm(p - a - t[..., None] * d, axis=-1) - (ra + (rb - ra) * t)
def smin(a, b, k): x = np.clip(.5 + .5 * (b - a) / k, 0, 1); return b + (a - b) * x - k * x * (1 - x)
def shoes(P, h):
    for S, m in (('L', 1), ('R', -1)):
        G, T = h.G[f'foot.{S}'], h.T[f'foot.{S}']; heel, toe, an = h.head[f'foot.{S}'].copy(), h.tail[f'toe1-1.{S}' if f'toe1-1.{S}' in h.tail else f'foot.{S}'].copy(), h.head[f'foot.{S}']; i = h.own(*[b for b in h.under(f'foot.{S}')]); r = h.v[i]; y0 = r[:, 1].min(); z0, z1 = r[:, 2].min(), r[:, 2].max(); x0 = np.median(r[:, 0]); L = z1 - z0; bend = np.median(r[r[:, 2] > z1 - .05][:, 0]) - np.median(r[r[:, 2] < z0 + .06][:, 0]); X = lambda q: np.median(r[r[:, 2] < z0 + .06][:, 0]) + bend * q
        A = lambda q, y: np.array([X(q), y0 + y, z0 + L * q])
        def upper(p): d = cap(p, A(.14, .045), A(.45, .040), .040, .043); d = smin(d, cap(p, A(.45, .036), A(.90, .028), .042, .036), .03); d = smin(d, cap(p, A(.14, .05), A(.17, .115), .040, .043), .03); d = smin(d, cap(p, A(.35, .06), A(.62, .038), .030, .032), .02); return np.maximum(d, y0 + .004 - p[..., 1])
        def sole(p): q = p.copy(); q[..., 1] = y0 + .03; d = smin(cap(q, A(.12, .03), A(.5, .03), .046, .044), cap(q, A(.5, .03), A(.93, .03), .046, .041), .03); y = p[..., 1] - y0; lift = .012 * np.clip((p[..., 2] - z0) / L - .75, 0, 1) * 3; return np.maximum(d, np.abs(y - .008 - lift) - .016)
        lo, hi = np.array([x0 - .09, y0 - .03, z0 - .06]), np.array([x0 + .09, y0 + .19, z1 + .06])
        for nm, f, mat, col in (('Shoe', upper, 'Shoe_Upper', (.03, .03, .035)), ('Sole', sole, 'Shoe_Sole', (.75, .74, .7))): v, t, n = solid(f, lo, hi, .006); P.add(f'{nm}_{S}', mat, v @ G.T + T, t, uv=v[:, [2, 0]], colour=col, normals=n @ G.T)
def arm_bones(h, P):
    for S in 'LR': 
        for b, n in ((f'upperarm01.{S}', 'Upper'), (f'lowerarm01.{S}', 'Fore'), (f'lowerarm02.{S}', 'Twist'), (f'wrist.{S}', 'Hand')): P.bones.append(dict(name=f'{n}_{S}', at=[round(float(x), 5) for x in h.at(b) * FLIP]))
    P.bones.append(dict(name='Body', at=[0, 0, 0]))
def arm_weights(h, W):
    o = np.zeros((len(W), 9)); ix = {b: i for i, b in enumerate(h.names)}
    for k, S in enumerate('LR'):
        hand = h.under(f'wrist.{S}'); o[:, k * 4] = W[:, [ix[f'upperarm01.{S}'], ix[f'upperarm02.{S}']]].sum(1); o[:, k * 4 + 1] = W[:, ix[f'lowerarm01.{S}']]; o[:, k * 4 + 2] = W[:, ix[f'lowerarm02.{S}']]; o[:, k * 4 + 3] = W[:, [ix[b] for b in hand]].sum(1)
    o[:, 8] = np.clip(1 - o.sum(1), 0, 1); return o
def finish(P, h, top, bot, shirt, jeans, skinned, ratio, lap=None):
    aw = (lambda W: arm_weights(h, W)) if skinned else (lambda W: None); T = quads(top.F); X = np.concatenate([top.uv, top.W], 1); v, t, x = thin(shirt, T, X, ratio); P.add('Top', 'Top_Cloth', v, t, uv=x[:, :2], weights=aw(x[:, 2:]), colour=(.055, .055, .062))
    for c, d, u, w, a, R, loop in cuffs(top, shirt):
        arm = top.arm[loop].mean() > .5; long, shrink = (.055, .90) if arm else (.06, .95) if c[1] < shirt[:, 1].mean() else (.035, .97); b, bt = band(c, d, u, w, a, R, long, shrink); P.add('Band', 'Top_Rib', b, bt, uv=np.stack([np.tile(a / 6.2832 * R.mean() * 6.2832, len(b) // len(a)), (b - c) @ d], 1), weights=aw(np.repeat(top.W[loop].mean(0)[None], len(b), 0)), colour=(.05, .05, .056))
    T = quads(bot.F); v, t, x = thin(jeans, T, np.concatenate([bot.uv, bot.W], 1), ratio); P.add('Jeans', 'Jeans_Cloth', v, t, uv=x[:, :2], colour=(.055, .085, .15), weights=aw(x[:, 2:]) if skinned else None); shoes(P, h)
    rest, W, F = hands(h); G = np.stack([h.G[b] for b in h.names]); Tr = np.stack([h.T[b] for b in h.names]); hv = np.einsum('nb,bij,nj->ni', W, G, rest) + W @ Tr; ht = quads(F); red, nail = skin_tint(h, rest, tri_normals(rest, ht)); uv, _ = paint_hands(h, rest, F); shade = np.clip(red, 0, 1) * .5; P.add('Hands', 'Skin', hv, ht, uv=uv, shade=np.where(nail > 0, .9, shade), weights=aw(W), colour=(.42, .235, .15))
def driver():
    h = Human(); hold = {S: closed(h, S, BAR) for S in 'LR'}; fingers = {b: h.R[b].copy() for b in h.order if b.startswith('finger')}
    def sit(h, k):
        h.reset(); [h.R.__setitem__(b, R) for b, R in fingers.items()]; h.solve(); bend(h, ['root'], -np.radians(16) * k); bend(h, ['spine03', 'spine02', 'spine01'], np.radians(9) * k); bend(h, ['neck01', 'head'], np.radians(7) * k); h.root = h.root - (h.at('eye.L') * [0, 1, 1] - [0, 0, -.075 * -1]); h.solve(); t = np.array([0, np.cos(TILT), np.sin(TILT)])
        for S, m in (('L', 1), ('R', -1)):
            arm(h, S, m, HUB + np.array([m * RIM, 0, 0]) + (1 - k) * np.array([m * .25, -.25, -.25]), t, np.array([-m, 0, -.12]), (m * .55, -1, -.25), hold=hold[S]); hip = h.at(f'upperleg01.{S}'); leg(h, S, np.array([m * .17, hip[1] - .13 * k - .75 * (1 - k), hip[2] + .80 * k]), (m * .25 * k, .9 * k + .05, 1), (m * .12, -.55 + .75 * k, 1))
    P, top, bot, shirt, jeans = person(h, sit, 'driver'); arm_bones(h, P); finish(P, h, top, bot, shirt, jeans, True, .55); P.save('driver')
def rider(name):
    s = json.load(open(f'{HERE}/bikes.json'))[name]; h = Human(); K = .97; GR = .0185 / K; hold = {S: closed(h, S, GR) for S in 'LR'}; fingers = {b: h.R[b].copy() for b in h.order if b.startswith('finger')}
    lean, chin, back = dict(tuck=(1.12, .80, -.05), half=(.86, .62, -.03), sit=(.30, .16, .0), low=(.34, .22, .10))[s['style']]; g0, g1 = (np.array(g) / K for g in s['grip']); peg = np.array(s['peg']) / K; seat = np.array([0, s['seat'][0], s['seat'][1]]) / K
    def sit(h, k):
        h.reset(); [h.R.__setitem__(b, R) for b, R in fingers.items()]; h.solve(); a = lean * k; bend(h, ['root'], a * .55); bend(h, ['spine04', 'spine03', 'spine02', 'spine01'], a * .45); bend(h, ['neck01', 'neck02', 'head'], -chin * k)
        low = h.at('upperleg01.L') * [0, 1, 1]; h.root = h.root + (seat + [0, .105 / K, back / K] - low); h.solve()
        for S, m in (('L', 1), ('R', -1)):
            M = np.array([m, 1, 1]); bar = (g1 - g0) * M; bar /= np.linalg.norm(bar); at = (g0 * .42 + g1 * .58) * M; w = at + (1 - k) * (np.array([m * .30, -.45, -.10]))
            sh = h.at(f'upperarm01.{S}'); to = at - sh; to /= np.linalg.norm(to); palm = np.cross(bar, np.cross([0, 0, 1.], bar)); palm = np.array([0, -1., .25]) if s['style'] in ('sit', 'low') else np.array([0, -1., .05]); arm(h, S, m, w, -bar, palm, (m * .75, -.35, -.55), hold=hold[S])
            if s['style'] == 'low': an, toe, pole = np.array([m * .235, .335, .30]) / K + [0, .10, -.05], (m * .1, .30, 1), (m * .28, .9, .5)
            else: an, toe, pole = np.array([m * .20, peg[0], peg[1]]) + [0, .095, -.10], (m * .12, -.42, 1), (m * .42, .25, 1)
            hip = h.at(f'upperleg01.{S}'); leg(h, S, an * k + (1 - k) * (hip + [m * .10, -.80, .05]), pole, np.array(toe) * k + (1 - k) * np.array([m * .1, -.5, 1]))
    P, top, bot, shirt, jeans = person(h, sit, name); finish(P, h, top, bot, shirt, jeans, False, .38); helmet(P, h)
    # The body between collar and helmet.
    F = [[q[0] for q in f] for f in h.group['body']]; ok = h.W[:, [h.names.index(b) for b in h.names if b.startswith('neck0')]].sum(1) > .3; F = [f for f in F if len(f) == 4 and all(ok[i] for i in f)]; u = np.unique(F); at = {i: k for k, i in enumerate(u)}; P.add('Neck', 'Skin', h.skin(u), quads([tuple(at[i] for i in f) for f in F]), shade=np.zeros(len(u)), colour=(.42, .235, .15))
    Q = Pack(); Q.mats, Q.parts = P.mats, P.parts; Q.bones = [eyes(h, K * s['scale'])]; Q.blob = resize(P, K * s['scale']); Q.save('rider_' + name)
def eyes(h, k): e = (h.at('eye.L') + h.at('eye.R')) / 2 * k; return dict(name='Eye', at=[0, round(float(e[1]), 4), round(float(e[2]), 4)])
def resize(P, k):
    out, at = b'', 0
    for p in P.parts: n = p['verts'] * 40; q = np.frombuffer(P.blob[at:at + n], '<f4').reshape(-1, 10).copy(); q[:, :3] *= k; out += q.tobytes() + P.blob[at + n:at + n + p['indices'] * 4]; at += n + p['indices'] * 4
    return out
def helmet(P, h):
    G, T = h.G['head'], h.T['head']; e = (h.head['eye.L'] + h.head['eye.R']) / 2; c = np.array([0, e[1] + .035, e[2] - .085]); E = lambda p, o, r: (np.sqrt((((p - c - o) / r) ** 2).sum(-1)) - 1) * min(r)
    def shell(p):
        d = E(p, np.array([0, .012, 0]), np.array([.128, .135, .152])); chinb = cap(p, c + [-.045, -.105, .085], c + [.045, -.105, .085], .050, .050); d = smin(d, chinb, .07); d = smin(d, cap(p, c + [-.08, -.085, .01], c + [.08, -.085, .01], .045, .045), .05); low = c[1] - .150 - p[..., 1] - .25 * (p[..., 2] - c[2]) * 0; d = np.maximum(d, low)
        hole = np.maximum(np.abs(p[..., 1] - c[1] + .018) - .043 + .10 * np.clip(-(p[..., 2] - c[2] - .02), 0, 1), c[2] + .02 - p[..., 2]); d = -smin(-d, hole, .008) if False else np.maximum(d, -np.maximum(hole, -(d + .006)) ); return np.maximum(d, -cap(p, c + [0, -.02, -.01], c + [0, -.25, -.0], .098, .085))
    def visor(p): d = E(p, np.array([0, .010, .002]), np.array([.127, .134, .1525])); return np.maximum(np.maximum(d, np.abs(p[..., 1] - c[1] + .018) - .050), c[2] + .012 - p[..., 2])
    for nm, f, m, col in (('Helmet', shell, 'Helmet_Shell', (.018, .018, .02)), ('Visor', visor, 'Helmet_Visor', (.01, .01, .012))): v, t, n = solid(f, c - [.18, .20, .20], c + [.18, .19, .20], .0055); P.add(nm, m, v @ G.T + T, t, uv=v[:, [0, 1]], colour=col, normals=n @ G.T)
if __name__ == '__main__':
    for a in [x for x in sys.argv[1:] if x[0] != '-'] or ['driver', *json.load(open(f'{HERE}/bikes.json'))]: driver() if a == 'driver' else rider(a)

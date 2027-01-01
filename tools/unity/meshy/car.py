"""Turns a Meshy body into a car the game can take apart: panels cut on exact lines, paint/glass/lamps told apart, a dark frame with an engine behind it.
   python3 car.py <id>      needs cars/<id>.py (the marks) and the body's glb; writes car_, kit_ and the paint sheet into Resources."""
import sys, json, math, importlib.util; from pathlib import Path
HERE = Path(__file__).resolve().parent; sys.path.insert(0, str(HERE)); from load import *; import shapely; from shapely.geometry import Polygon; from shapely import contains_xy; from scipy.spatial import cKDTree
RES = HERE.parents[2] / 'UnityGame/Assets/Game/Resources'; A = dict(side=(2, 1), top=(2, 0), front=(0, 1), rear=(0, 1))
V = np.array; cat = np.concatenate
def thin(v, t, n_):
    """Fewer triangles where the surface is flat; shading still comes from the full model."""
    me = bpy.data.meshes.new('m'); me.from_pydata(v.tolist(), [], t.tolist()); o = bpy.data.objects.new('m', me); bpy.context.scene.collection.objects.link(o); m = o.modifiers.new('d', 'DECIMATE'); m.ratio = min(1, n_ / len(t)); e = o.evaluated_get(bpy.context.evaluated_depsgraph_get()).data; e.calc_loop_triangles()
    q = np.empty(len(e.vertices) * 3); e.vertices.foreach_get('co', q); k = np.empty(len(e.loop_triangles) * 3, int); e.loop_triangles.foreach_get('vertices', k); bpy.data.objects.remove(o); bpy.data.meshes.remove(me); return q.reshape(-1, 3), k.reshape(-1, 3)
def borrow(v, n, hv, hn, tree):
    """Each corner takes the full model's shading from the nearest spot facing the same way."""
    d, i = tree.query(v, k=8); c = (hn[i] * n[:, None]).sum(2); w = np.clip(c - .86, 0, 1) / (d + 1e-4); s = (hn[i] * w[..., None]).sum(1); l = np.linalg.norm(s, axis=1); ok = l > 1e-6; r = n.copy(); r[ok] = s[ok] / l[ok, None]; return r
class Skin:
    def __init__(s, v, n, t): s.v, s.n, s.t = v, n, t; s.part = np.zeros(len(t), int); s.mat = np.zeros(len(t), int); s.parts, s.mats = ['Body'], ['paint']
    def id(s, l, name):
        if name not in l: l.append(name)
        return l.index(name)
    def mid(s): return s.v[s.t].mean(1)
    def face(s): f = np.cross(s.v[s.t[:, 1]] - s.v[s.t[:, 0]], s.v[s.t[:, 2]] - s.v[s.t[:, 0]]); return f / np.maximum(np.linalg.norm(f, axis=1, keepdims=True), 1e-12)
    def cut(s, view, poly, where):
        """Splits triangles along the outline seen in that view."""
        a, b = A[view]; P = V(poly, float); N = len(P)
        for i in range(N):
            p, q = P[i], P[(i + 1) % N]; e = q - p; L = np.linalg.norm(e)
            if L < 1e-6: continue
            e /= L; w = V([-e[1], e[0]]); X = s.v[:, [a, b]] - p; d = X @ w; u = X @ e; T = s.t; dt, ut = d[T], u[T]; hit = (dt.min(1) < -1e-6) & (dt.max(1) > 1e-6) & (ut.max(1) > -.004) & (ut.min(1) < L + .004)
            # where the triangle really meets the line
            if where is not None and hit.any(): k = np.flatnonzero(hit); hit[k] &= where(s.v[T[k]].mean(1), s.face()[k])
            if not hit.any(): continue
            k = np.flatnonzero(hit); nv, nn, nt, _ = split(s.v, s.n, T[k], np.where(np.abs(d) < 1e-6, 0, d)); own = s.owner(nt, k, T); s.v, s.n = nv, nn; s.t = cat([T[~hit], nt]); s.part = cat([s.part[~hit], s.part[own]]); s.mat = cat([s.mat[~hit], s.mat[own]])
    def owner(s, nt, k, T):
        """Which old triangle each new one came from (split keeps uncut ones first, then the cut ones in order)."""
        return s._own
    def mark(s, view, poly, where=None, part=None, mat=None, edge=0, over=None):
        s.cut(view, poly, where); a, b = A[view]; c = s.mid(); g = Polygon(poly).buffer(0); m = contains_xy(g, c[:, a], c[:, b])
        if where is not None: m &= where(c, s.face())
        if part: s.part[m] = s.id(s.parts, part)
        if mat: s.mat[m if over is None else m & (s.mat == s.mats.index(over))] = s.id(s.mats, mat)
        if edge:    # the shut line: a thin dark band just inside the outline
            g2 = g.buffer(-edge, join_style=2); ring = list(g2.exterior.coords)[:-1]; s.cut(view, ring, where); c = s.mid(); m = contains_xy(g, c[:, a], c[:, b]) & ~contains_xy(g2, c[:, a], c[:, b])
            if where is not None: m &= where(c, s.face())
            s.mat[m & ((s.mat == 0) | (s.mat == SWI['paint2']))] = s.id(s.mats, 'gap')
import load
def split_own(v, n, t, d):
    v, n, d = list(v), list(n), list(d); S = np.sign(V(d))[t]; seen = {}; out = []; own = []
    def at(a, b):
        k = (min(a, b), max(a, b))
        if k not in seen: a, b = k; q = d[a] / (d[a] - d[b]); v.append(v[a] + (v[b] - v[a]) * q); m = n[a] + (n[b] - n[a]) * q; n.append(m / max(np.linalg.norm(m), 1e-9)); d.append(0.); seen[k] = len(v) - 1
        return seen[k]
    for j, tri in enumerate(t):
        for r in range(3):
            a, b, c = np.roll(tri, -r); sa, sb, sc = S[j][r], S[j][(r + 1) % 3], S[j][(r + 2) % 3]
            if sa == 0 and sb * sc < 0: m = at(b, c); out += [(a, b, m), (a, m, c)]; own += [j] * 2; break
            if sa != 0 and sb != sa and sc != sa and sb != 0 and sc != 0: p, q = at(a, b), at(a, c); out += [(a, p, q), (p, b, c), (p, c, q)]; own += [j] * 3; break
        else: out.append(tuple(tri)); own.append(j)
    return V(v), V(n), V(out), V(d), V(own)
def _cut_split(s):
    def f(v, n, t, d): r = split_own(v, n, t, d); return r
    return f
def patched_cut(s, view, poly, where):
    a, b = A[view]; P = V(poly, float); N = len(P)
    for i in range(N):
        p, q = P[i], P[(i + 1) % N]; e = q - p; L = np.linalg.norm(e)
        if L < 1e-6: continue
        e = e / L; w = V([-e[1], e[0]]); X = s.v[:, [a, b]] - p; d = X @ w; d[np.abs(d) < 1e-6] = 0; u = X @ e; T = s.t; dt, ut = d[T], u[T]; hit = (dt.min(1) < 0) & (dt.max(1) > 0) & (ut.max(1) > -.002) & (ut.min(1) < L + .002)
        if where is not None and hit.any(): k = np.flatnonzero(hit); hit[k] &= where(s.v[T[k]].mean(1), s.face()[k])
        k = np.flatnonzero(hit)
        if not len(k): continue
        s.v, s.n, nt, _, own = split_own(s.v, s.n, T[k], d); s.t = cat([T[~hit], nt]); s.part = cat([s.part[~hit], s.part[k][own]]); s.mat = cat([s.mat[~hit], s.mat[k][own]])
Skin.cut = patched_cut
# ---- the paint sheet: eight plain swatches, so every panel keeps a perfectly sharp edge
SW = dict(paint=((255, 0, 0), (0, 0, 0)), glass=((0, 255, 0), (0, 0, 0)), trim=((0, 0, 52), (0, 0, 0)), gap=((0, 0, 12), (0, 0, 0)), lens=((0, 255, 46), (0, 0, 0)), led=((0, 0, 235), (0, 255, 0)), tail=((0, 255, 60), (150, 0, 0)), tailled=((0, 0, 120), (255, 0, 0)), paint2=((255, 0, 255), (0, 0, 0)))
def sheets(id_):
    from PIL import Image; a, b = Image.new('RGB', (512, 384)), Image.new('RGB', (512, 384))
    for i, (c, g) in enumerate(SW.values()): r = (i % 4 * 128, i // 4 * 128, i % 4 * 128 + 128, i // 4 * 128 + 128); a.paste(c, r); b.paste(g, r)
    a.save(RES / f'Textures/{id_}.png'); b.save(RES / f'Textures/{id_}_glow.png')
SWUV = {k: (((i % 4) + .5) / 4, 1 - ((i // 4) + .5) / 3) for i, k in enumerate(SW)}
COL = dict(CarBody=((.8, .8, .8), .4, .3), Kit_Carbon=((.02, .02, .022), 0, .8), Trim_Black=((.012, .012, .013), 0, .6), Kit_Steel=((.62, .62, .64), 0, .8), Kit_Burnt=((.42, .30, .42), 0, .8), Kit_Red=((.62, .03, .03), .2, .4), Kit_Light=((1, .95, .85), 0, .8), Kit_Bolt=((.35, .35, .37), 0, .8), Kit_Dish=((.75, .76, .78), 0, .8))
class Book:
    """The game's own model file. Axes are the game's; the loader turns every triangle over, so they go in turned."""
    def __init__(s): s.parts, s.mats, s.blob, s.bones = [], [], b'', []
    def mat(s, n):
        if n.startswith('{'):
            d = json.loads(n); l = [m['name'] for m in s.mats]
            if d['name'] not in l: s.mats.append(d); return len(l)
            return l.index(d['name'])
        if n not in [m['name'] for m in s.mats]: c, me, r = COL.get(n, ((.5, .5, .5), 0, .8)); s.mats.append(dict(name=n, map='', color=[*c, 1], metal=me, rough=r, cut=False))
        return [m['name'] for m in s.mats].index(n)
    def add(s, name, pieces, pivot=(0, 0, 0), wheel=''):
        """pieces: {material: (v, n, t, uv, shade)}"""
        vs, ts, subs, at = [], [], [], 0
        for m, (v, n, t, uv, sh) in pieces.items():
            if not len(t): continue
            u, i = np.unique(t, return_inverse=True); q = np.zeros((len(u), 10), '<f4'); q[:, :3] = v[u] - V(pivot); q[:, 3:6] = n[u]; q[:, 6:8] = uv[u]; q[:, 8] = sh[u]; q[:, 9] = 1; vs.append(q); ts.append(i.reshape(-1, 3)[:, [0, 2, 1]].astype('<i4') + at); subs += [s.mat(m), int(t.size)]; at += len(u)
        if not vs: return
        q, t = cat(vs), cat(ts); s.parts.append(dict(name=name, wheel=wheel, pivot=[float(x) for x in pivot], verts=len(q), indices=int(t.size), subs=subs, skin=False)); s.blob += q.tobytes() + t.tobytes()
    def save(s, name): d = (json.dumps(dict(parts=s.parts, materials=s.mats, bones=s.bones)) + '\n').encode() + s.blob; open(RES / f'Models/{name}.bytes', 'wb').write(d); print(name, len(d) // 1024, 'KB', sum(p['indices'] for p in s.parts) // 3, 'triangles')
def old(name):
    """Reads a model the game already has, back into {part: [(material, v, n, t, uv, shade)]}, plus pivots."""
    d = open(RES / f'Models/{name}.bytes', 'rb').read(); c = d.index(b'\n'); h = json.loads(d[:c]); at = c + 1; out = []
    for p in h['parts']:
        q = np.frombuffer(d, '<f4', p['verts'] * 10, at).reshape(-1, 10).astype(float); at += p['verts'] * 40; t = np.frombuffer(d, '<i4', p['indices'], at).reshape(-1, 3); at += p['indices'] * 4; at += p['verts'] * 32 if p.get('skin') else 0; k = 0; ps = []
        for j in range(0, len(p['subs']), 2): c_ = p['subs'][j + 1] // 3; ps.append((h['materials'][p['subs'][j]], q[:, :3], q[:, 3:6], t[k:k + c_][:, [0, 2, 1]], q[:, 6:8], q[:, 8])); k += c_
        out.append((p['name'], p['wheel'], V(p['pivot'], float), ps))
    return h, out
def mirror(v, n, t): return v * (-1, 1, 1), n * (-1, 1, 1), t[:, ::-1]
# ---------------------------------------------------------------- bits of machinery
def box(c, h): x, y, z = np.meshgrid([-1, 1], [-1, 1], [-1, 1], indexing='ij'); P = V([x.ravel(), y.ravel(), z.ravel()]).T * h + c; q = Polygon; F = [(0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)]; return flat(P, V([t for f in F for t in ((f[0], f[1], f[2]), (f[0], f[2], f[3]))]), V(c, float))
def flat(P, t, mid):
    v = P[t].reshape(-1, 3); t = np.arange(len(v)).reshape(-1, 3); n = np.cross(v[t[:, 1]] - v[t[:, 0]], v[t[:, 2]] - v[t[:, 0]]); bad = (n * (v[t].mean(1) - mid)).sum(1) < 0; t[bad] = t[bad][:, ::-1]; n[bad] *= -1; n /= np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-9); return v, np.repeat(n, 3, 0), t
def rod(a, b, r, N=12, r2=None):
    a, b = V(a, float), V(b, float); d = (b - a) / np.linalg.norm(b - a); u = np.cross(d, [0, 1, 0] if abs(d[1]) < .9 else [1, 0, 0]); u /= np.linalg.norm(u); w = np.cross(d, u); k = np.arange(N + 1) * 2 * np.pi / N; c = np.cos(k)[:, None] * u + np.sin(k)[:, None] * w; r2 = r if r2 is None else r2
    v = cat([a + c * r, b + c * r2]); n = cat([c, c]); t = V([q for i in range(N) for q in ((i, i + 1, N + 1 + i), (i + 1, N + 2 + i, N + 1 + i))]); f = np.cross(v[t[0, 1]] - v[t[0, 0]], v[t[0, 2]] - v[t[0, 0]]); t = t if f @ n[t[0, 0]] > 0 else t[:, ::-1]
    for e, s, rr in ((a, -1, r), (b, 1, r2)):
        if rr < 1e-4: continue
        q = cat([[e], e + c * rr]); tt = V([(0, i + 1, i + 2) for i in range(N)]); f = np.cross(q[1] - q[0], q[2] - q[0]); tt = tt if f @ d * s > 0 else tt[:, ::-1]; t = cat([t, tt + len(v)]); v = cat([v, q]); n = cat([n, np.tile(d * s, (len(q), 1))])
    return v, n, t
def join(l):
    at, vs, ns, ts = 0, [], [], []
    for v, n, t in l: vs.append(v); ns.append(n); ts.append(t + at); at += len(v)
    return cat(vs), cat(ns), cat(ts)
def engine(c, k=1.):
    """A V engine seen from above: block, two ribbed covers, a plenum with runners, belts and pipes."""
    x, y, z = c; S, B, R = [], [box((x, y - .10 * k, z), (.24 * k, .14 * k, .34 * k))], []
    for m in (1, -1):
        R.append(box((x + m * .19 * k, y + .05 * k, z), (.075 * k, .035 * k, .30 * k))); S += [box((x + m * .19 * k, y + .09 * k, z + i * .055 * k), (.060 * k, .008 * k, .010 * k)) for i in range(-4, 5)]
        S += [rod((x + m * .05 * k, y + .15 * k, z + i * .115 * k), (x + m * .15 * k, y + .05 * k, z + i * .115 * k), .024 * k, 10) for i in range(-2, 3)]; B += [rod((x + m * .30 * k, y - .02 * k, z + i * .12 * k), (x + m * .25 * k, y - .20 * k, z + i * .12 * k), .020 * k, 8) for i in range(-2, 3)]
    S.append(rod((x, y + .165 * k, z - .30 * k), (x, y + .165 * k, z + .30 * k), .055 * k, 16)); S += [rod((x + a * k, y + b * k, z + .345 * k), (x + a * k, y + b * k, z + .375 * k), r * k, 18) for a, b, r in ((0, -.08, .075), (.13, .03, .045), (-.13, .03, .045), (0, .07, .035))]
    return dict(Trim_Black=join(B), Kit_Red=join(R), Kit_Steel=join(S))
def packed(d, scale=1.): return {m: (v, n, t, v[:, [0, 2]] * scale + v[:, [1]] * .5, np.full(len(v), .55)) for m, (v, n, t) in d.items()}
bulge = lambda u, a, b, s=.06: np.clip((u - a) / s, 0, 1) ** 2 * (3 - 2 * np.clip((u - a) / s, 0, 1)) * np.clip((b - u) / s, 0, 1) ** 2 * (3 - 2 * np.clip((b - u) / s, 0, 1))
ring = lambda x, y, r, N=20: [(x + r * math.cos(i * 2 * math.pi / N), y + r * math.sin(i * 2 * math.pi / N)) for i in range(N)]
def build(id_, base=None):
    sp = importlib.util.spec_from_file_location(id_, HERE / f'cars/{id_}.py'); C = importlib.util.module_from_spec(sp); sp.loader.exec_module(C); base = base or id_
    hv, ht = symmetric(str(HERE / 'models' / C.GLB), C.LENGTH); hv, hn, ht = half(hv, ht, 1); hv = crisp(hv, ht, 10, .22, pin=hv[:, 0] == 0); v, t = thin(hv, ht, C.TRIS); v[np.abs(v[:, 0]) < 2e-3, 0] = 0; rv, rt = thin(hv, ht, 2600); cv, cn, ct = corners(hv, ht, 30); v, n, t = corners(v, t, 32); n = borrow(v, n, cv, cn, cKDTree(cv)); edge = (v[:, 0] == 0) & (np.abs(n[:, 0]) < .5); n[edge, 0] = 0; n /= np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-9)
    s = Skin(v, n, t); s.mats = list(SW); frame_v, frame_t = rv, rt; C.marks(s, ring); [s.cut('side', [(-9, y), (9, y), (9, y + 9), (-9, y + 9)], None) for y in (.055, .07, .115, .195)]; c = s.mid(); f = s.face()
    for z, y, r in C.WELLS:    # inside the arches: everything that looks at the wheel
        rg = [(z + a - 0, y + b) for a, b in ring(0, 0, r, 48)]; s.cut('side', rg, lambda c, n: c[:, 0] > .3); c = s.mid(); f = s.face(); dz, dy = z - c[:, 2], y - c[:, 1]; R = np.hypot(dz, dy); k = (R < r) | (R < r + .05) & ((f[:, 2] * dz + f[:, 1] * dy) / np.maximum(R, 1e-6) > .55); s.mat[k] = SWI['trim']
    c = s.mid(); f = s.face()
    s.mat[(f[:, 1] < -.8) & (c[:, 1] < .2)] = SWI['trim']; up = V([0, C.LIFT, C.FORE]); s.v = s.v + up; names = {}
    shade = lambda v: np.clip(.62 + (v[:, 1] - .10) * 1.6, .62, 1)
    def piece(part, both=True, warp=None, all=None):
        """One part as {material: arrays}; both sides of the car unless told otherwise."""
        k = s.part == s.parts.index(part); out = {}
        for i, m in enumerate(s.mats):
            q = s.t[k & (s.mat == i)]
            if not len(q): continue
            vv = warp(s.v.copy(), m) if warp else s.v; mm = all(m) if all else m; g = {'carbon': 'Kit_Carbon', 'steel': 'Kit_Steel'}.get(mm, 'CarBody'); uv = np.tile(SWUV[mm], (len(vv), 1)) if g == 'CarBody' else np.where(np.abs(s.n[:, [1]]) > .6, vv[:, [0, 2]], np.where(np.abs(s.n[:, [0]]) > .6, vv[:, [2, 1]], vv[:, [0, 1]]))
            l = [(vv, s.n, q)] + ([mirror(vv, s.n, q)] if both else []); V_, N_, T_ = join(l); uv = cat([uv] * len(l)); sh = shade(V_); new = (V_, N_, T_, uv, sh); out[g] = new if g not in out else tuple(cat([a, b + (len(out[g][0]) if j == 2 else 0)]) for j, (a, b) in enumerate(zip(out[g], new)))
        return out
    def add(b, name, p, *extra):
        b.add(name, p)
        for e in extra: b.add(name, e)
    car = Book(); add(car, 'Body', piece('Body'))
    for nm, hinge in (('Door', None), ('Mirror', None)):
        p = piece(nm, False); q = cat([v[np.unique(t)] for v, _, t, *_ in p.values()]); h = V([q[:, 0].mean(), q[:, 1].mean(), q[:, 2].max() - .03]); car.add(nm + '_R', p, h); car.add(nm + '_L', {m: (*mirror(v, n, t), uv, sh) for m, (v, n, t, uv, sh) in p.items()}, h * (-1, 1, 1))
    b = piece('Boot'); q = cat([v[np.unique(t)] for v, _, t, *_ in b.values()]); car.add('Boot', b, (0, float(q[:, 1].mean()), float(q[:, 2].mean())))
    # the dark frame behind the panels
    fv, fn = frame_v + up, normals(frame_v, frame_t); c = fv[frame_t].mean(1); w = (c[:, 1] < .80 + C.LIFT + .25) & ~((c[:, 2] < -1.70) & (c[:, 1] > .74 + C.LIFT)) & (c[:, 0] < .93) & (c[:, 1] > .10 + C.LIFT) & ~((np.abs(c[:, 2]) > 1.45) & (c[:, 1] < .27 + C.LIFT)) & (c[:, 2] < 2.02 + C.FORE); hood = bulge(fv[:, 2], .93 + C.FORE, 2.12 + C.FORE, .10) * (fv[:, 0] < .64) * (fv[:, 1] > .40 + C.LIFT); deck = bulge(fv[:, 2], -2.08 + C.FORE, -.70 + C.FORE, .10) * (fv[:, 0] < .47) * (fv[:, 1] > .62 + C.LIFT); lid = np.maximum(hood, deck)[:, None]; iv = (fv - fn * .045) * (1 - lid) + (fv - V([0, 1, 0]) * (.26 * hood + .36 * deck)[:, None]) * lid; iv[:, 0] = np.maximum(iv[:, 0], 0)
    fr = join([(iv, fn, frame_t[w]), mirror(iv, fn, frame_t[w])]); uv = np.zeros((len(fr[0]), 2)); car.add('Frame', dict(Trim_Black=(*fr, uv, np.full(len(uv), .4)))); deck_y = float(q[:, 1].max()); car.add('Frame', packed(engine((0, float(near(s, 'Boot', 0, -1.30 + C.FORE)) - .30, -1.22 + C.FORE), .85)))
    beam = dict(Kit_Steel=join([box((0, .40, 1.93 + C.FORE), (.62, .05, .022)), box((.42, .40, 1.75 + C.FORE), (.035, .045, .18)), box((-.42, .40, 1.75 + C.FORE), (.035, .045, .18)), box((0, .42, -2.0 + C.FORE), (.60, .05, .022))]), Trim_Black=join([box((0, .36, 1.80 + C.FORE), (.36, .16, .025))])); car.add('Frame', packed(beam))
    # wheels: the ones it had
    for nm, wheel, piv, ps in old_wheels(base): x, z = np.sign(piv[0]) * C.TRACK, np.sign(piv[2]) * C.BASE / 2; car.add(nm, {json.dumps(m): (v, n, t, uv, sh) for m, v, n, t, uv, sh in ps}, (0, 0, 0), wheel); car.parts[-1]['pivot'] = [float(x), C.RADIUS, float(z)]
    car.save(id_); sheets(id_); kit(id_, base, C, s, piece); return s
def old_wheels(id_):
    p = HERE / f'wheels/{id_}.npz'
    if not p.exists():
        p.parent.mkdir(exist_ok=True); l = [x for x in old(id_)[1] if x[1]]; np.savez_compressed(p, a=np.array(l, dtype=object))
    return list(np.load(p, allow_pickle=True)['a'])
def old_kit(id_):
    p = HERE / f'wheels/kit_{id_}.npz'
    if not p.exists(): h, l = old('kit_' + id_); np.savez_compressed(p, a=np.array(l, dtype=object))
    return list(np.load(p, allow_pickle=True)['a'])
SWI = {k: i for i, k in enumerate(SW)}
def kit(id_, base, C, s, piece):
    k = Book(); old_ = old_kit(base); z0, zr, lift = C.FORE, C.FORE, C.LIFT; spl = lambda v: np.clip((v[:, 2] - (1.50 + z0)) / .5, 0, 1); dif = lambda v: np.clip((-1.80 + zr - v[:, 2]) / .35, 0, 1)
    def fetch(names, to, move, keep=lambda n, tris: True):
        for nm, _, _, ps in old_:
            if nm in names:
                for m, v, n, t, uv, sh in ps:
                    if keep(m, len(t)): k.add(to(nm), {json.dumps(m): (v + V(move), n, t, uv, sh)})
    low = lambda v: np.clip((.075 + lift - v[:, 1]) / .02, 0, 1)
    def front(e):
        def f(v, m): w = spl(v) * low(v); v[:, 2] += e * w; v[:, 0] *= 1 + e * .35 * w; v[:, 1] -= e * .12 * w; return v
        return f
    def rear(e):
        def f(v, m): w = dif(v) * np.clip((.20 + lift - v[:, 1]) / .12, 0, 1); v[:, 2] -= e * w; v[:, 1] += e * .25 * w * (v[:, 1] > .12 + lift); return v
        return f
    def skirt(e):
        def f(v, m): w = np.clip((.12 + lift - v[:, 1]) / .05, 0, 1); v[:, 0] += e * w; v[:, 1] -= e * .2 * w; return v
        return f
    k.add('front_stock', piece('front_stock')); k.add('front_street', piece('front_stock', warp=front(.045))); k.add('front_race', piece('front_stock', warp=front(.11), all=lambda m: 'carbon' if m == 'trim' else m))
    blade = []
    for m in (1, -1): blade += [box((m * .985, .30 + lift, 1.80 + z0), (.050, .004, .12)), box((m * .975, .225 + lift, 1.84 + z0), (.055, .004, .12)), box((m * .80, .09 + lift, 2.17 + z0), (.004, .055, .07))]
    k.add('front_race', packed(dict(Kit_Carbon=join(blade)))); k.add('front_street', packed(dict(Kit_Carbon=join(blade[1:2] + blade[4:5]))))
    k.add('rear_stock', piece('rear_stock')); k.add('rear_street', piece('rear_stock', warp=rear(.05))); k.add('rear_race', piece('rear_stock', warp=rear(.14))); k.add('rear_race', packed(dict(Kit_Carbon=join([box((x, .085 + lift, -2.16 + zr), (.004, .065, .13)) for x in (-.62, -.38, -.12, .12, .38, .62)]))))
    k.add('skirt_stock', piece('skirt_stock')); sx = float(s.v[np.unique(s.t[s.part == s.parts.index('skirt_stock')])][:, 0].max()); k.add('skirt_street', piece('skirt_stock')); k.add('skirt_street', packed(dict(Kit_Carbon=join([box((m * (sx - .03), .045 + lift, -.13 + z0), (.065, .007, .80)) for m in (1, -1)])))); k.add('skirt_blade', piece('skirt_stock')); k.add('skirt_blade', packed(dict(Kit_Carbon=join([box((m * (sx - .01), .040 + lift, -.13 + z0), (.10, .007, .84)) for m in (1, -1)] + [box((m * (sx + .085), .080 + lift, z + z0), (.005, .045, w)) for m in (1, -1) for z, w in ((-.82, .15), (.60, .11))]))))
    # bonnets: the real one, reshaped
    def rise(h):
        def f(v, m): v[:, 1] += h(v[:, 0], v[:, 2] - z0); return v
        return f
    k.add('hood_', piece('hood_')); k.add('hood_carbon', packed(dict(Kit_Carbon=box((0, .45 + lift, 1.5 + z0), (.002, .002, .002)))))    # the game gives the bonnet a carbon skin
    from scipy.interpolate import griddata; q = s.v[np.unique(s.t[(s.part == s.parts.index('hood_')) & (s.face()[:, 1] > .5)])]; q = cat([q, q * (-1, 1, 1)])
    def patch(half, z0_, z1_, lift_, mat='paint', N=(41, 61)):
        """A raised shape grown out of the bonnet: lift_(x, z) above it, sinking in at the rim."""
        x, z = np.meshgrid(np.linspace(-half, half, N[0]), np.linspace(z0_, z1_, N[1]), indexing='ij'); y = griddata(q[:, [0, 2]], q[:, 1], (x, z + z0), 'linear'); y = np.where(np.isnan(y), griddata(q[:, [0, 2]], q[:, 1], (x, z + z0), 'nearest'), y); v = np.stack([x, y + lift_(x, z), z + z0], -1).reshape(-1, 3); i = np.arange(N[0] * N[1]).reshape(N); a, b, c, d = i[:-1, :-1].ravel(), i[1:, :-1].ravel(), i[1:, 1:].ravel(), i[:-1, 1:].ravel(); t = cat([np.stack([a, c, b], 1), np.stack([a, d, c], 1)]); f = np.cross(v[t[:, 1]] - v[t[:, 0]], v[t[:, 2]] - v[t[:, 0]]); t = t if f[:, 1].mean() > 0 else t[:, ::-1]; v, n, t = corners(v, t, 35); return {'CarBody': (v, n, t, np.tile(SWUV[mat], (len(v), 1)), np.ones(len(v)))}
    hy = lambda x, z: float(near(s, 'hood_', x, z + z0)); ss = lambda u: np.clip(u, 0, 1) ** 2 * (3 - 2 * np.clip(u, 0, 1)); wall = lambda x, w, e=.035: ss((w - np.abs(x)) / e)
    k.add('hood_vent', patch(.150, 1.16, 1.76, lambda x, z: -.006 + .026 * wall(x, .145) * ss((z - 1.17) / .08) * ss((1.75 - z) / .05))); k.add('hood_vent', packed(dict(Trim_Black=join([box((0, hy(0, z) + .021, z + z0), (.095, .003, .020)) for z in np.linspace(1.30, 1.62, 6)]), Kit_Carbon=join([box((0, hy(0, z) + .031, z + z0 - .022), (.100, .0025, .015)) for z in np.linspace(1.30, 1.62, 6)]))))
    k.add('hood_scoop', patch(.165, 1.00, 1.56, lambda x, z: -.008 + .098 * wall(x, .155, .05) * ss((z - 1.0) / .42))); k.add('hood_scoop', packed(dict(Trim_Black=join([box((0, hy(0, 1.55) + .036, 1.548 + z0), (.112, .032, .004))]), Kit_Carbon=join([box((0, hy(0, 1.55) + .078, 1.556 + z0), (.122, .006, .012))]))))
    rw = lambda x: ss((.065 - np.abs(np.abs(x) - .085)) / .03); k.add('hood_ram', patch(.160, 1.02, 1.74, lambda x, z: -.007 + .066 * rw(x) * ss((z - 1.02) / .35))); k.add('hood_ram', packed(dict(Trim_Black=join([box((m * .085, hy(.08, 1.73) + .026, 1.728 + z0), (.045, .024, .004)) for m in (1, -1)]))))
    k.add('hood_cowl', patch(.165, 1.06, 1.95, lambda x, z: -.006 + .070 * wall(x, .160, .06) * np.clip((1.95 - z) / .80, 0, 1) ** 1.3 * ss((z - 1.06) / .05)))
    oy = hy(0, 1.45) - .66
    fetch(['hood_blower'], lambda n: n, (0, oy - .01, 0), lambda m, c: c < 1200)
    k.add('wing_stock', piece('wing_stock')); fetch([f'wing_{x}' for x in ('lip', 'duck', 'gt', 'swan', 'drag')], lambda n: n, C.WING); fetch(['roof_scoop', 'roof_fins', 'roof_rack'], lambda n: n, (0, C.ROOF - 1.01 - .0, .0)); k.add('exh_stock', piece('exh_stock')); fetch([f'exh_{x}' for x in ('single', 'quad', 'centre', 'titan')], lambda n: n, C.EXH); fetch(['exh_side'], lambda n: n, (0, .02, 0))
    k.bones = [dict(name='Tip', at=list(C.TIP)), dict(name='Plate', at=list(C.PLATE)), dict(name='Glow', at=[1.0, .12, 2.28])]; k.save('kit_' + id_)
def near(s, part, x, z):
    q = s.v[np.unique(s.t[s.part == s.parts.index(part)])]; return q[np.argmin((np.abs(q[:, 0]) - abs(x)) ** 2 + (q[:, 2] - z) ** 2), 1]
if __name__ == '__main__':
    for a in sys.argv[1:]: build(a)

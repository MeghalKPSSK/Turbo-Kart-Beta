"""The forest's own trees and what lies under them, grown from a few rules. Writes Resources/Models/forest_*.bytes and the far-off pictures card_forest_*.png
   python3 trees.py [look]"""
import os, sys, json, numpy as np; H = os.path.dirname(os.path.abspath(__file__)); RES = H + '/../../../UnityGame/Assets/Game/Resources/'
U = lambda a: np.asarray(a, float) / (np.linalg.norm(a) + 1e-12)
class Mesh:
    def __init__(s): s.v, s.n, s.uv, s.sh, s.t = [], [], [], [], {}; s.k = 0
    def put(s, mat, v, n, uv, t, shade=None): v = np.asarray(v, float); s.v.append(v); s.n.append(np.asarray(n, float)); s.uv.append(np.asarray(uv, float)); s.sh.append(np.ones(len(v)) if shade is None else np.asarray(shade, float)); s.t.setdefault(mat, []).append(np.asarray(t, int) + s.k); s.k += len(v)
    def tube(s, mat, pts, rad, sides, per=1.3, flare=0, seed=0, shade=1.):
        """A limb through these points. flare spreads the foot of it into roots."""
        pts = np.asarray(pts, float); rad = np.asarray(rad, float); m = len(pts); d = np.gradient(pts, axis=0); d /= np.linalg.norm(d, axis=1, keepdims=True); u = np.cross(d[0], [0, 0, 1.] if abs(d[0][2]) < .9 else [1., 0, 0]); u = U(u); V, N, T = [], [], []; a = np.linspace(0, 2 * np.pi, sides + 1); run = np.r_[0, np.cumsum(np.linalg.norm(np.diff(pts, axis=0), axis=1))]; around = max(1, round(2 * np.pi * rad.max() / per))
        for i in range(m):
            u = U(u - d[i] * (u @ d[i])); w = np.cross(d[i], u); r = np.full(sides + 1, rad[i])
            if flare: h = max(0, 1 - run[i] / flare); r = r * (1 + .55 * h ** 2 + 1.5 * h ** 3 * np.clip(np.cos(5 * a + seed) * .6 + np.cos(3 * a + seed * 2) * .4, 0, 1))
            ring = np.outer(np.cos(a), u) + np.outer(np.sin(a), w); V.append(pts[i] + ring * r[:, None]); N.append(ring); T.append(np.stack([a / (2 * np.pi) * around, np.full(sides + 1, run[i] / per)], 1))
        tri = [(i * (sides + 1) + j, i * (sides + 1) + j + 1, (i + 1) * (sides + 1) + j + 1) for i in range(m - 1) for j in range(sides)] + [(i * (sides + 1) + j, (i + 1) * (sides + 1) + j + 1, (i + 1) * (sides + 1) + j) for i in range(m - 1) for j in range(sides)]; s.put(mat, np.concatenate(V), np.concatenate(N), np.concatenate(T), tri, np.full(m * (sides + 1), shade))
    def card(s, mat, foot, tip, side, wide, core, shade, droop=0., flip=False):
        """A spray of leaves from its stem to its tip, folded along the middle, lit as part of the whole crown round `core`."""
        foot, tip, side = np.asarray(foot, float), np.asarray(tip, float), U(side); up = U(np.cross(tip - foot, side)); L = np.linalg.norm(tip - foot); mid = (foot + tip) / 2 + up * L * .10; end = tip - np.array([0, droop, 0]); f = .16 * wide
        V = [foot - side * wide / 2 - up * f, foot, foot + side * wide / 2 - up * f, mid - side * wide / 2 - up * f, mid, mid + side * wide / 2 - up * f, end - side * wide / 2 - up * f, end, end + side * wide / 2 - up * f]; q = [0, .5, 1] if not flip else [1, .5, 0]; uv = [(x, y) for y in (0, .5, 1) for x in q]; N = [U(U(p - core) + [0, .35, 0]) for p in map(np.asarray, V)]; t = []
        for r in range(2):
            for c in range(2): a = r * 3 + c; t += [(a, a + 1, a + 4), (a, a + 4, a + 3)]
        s.put(mat, V, N, uv, t, np.full(9, shade))
    def quad(s, mat, foot, side, up, wide, tall, n, shade): foot, side, up = map(lambda q: np.asarray(q, float), (foot, side, up)); s.put(mat, [foot - side * wide / 2, foot + side * wide / 2, foot + side * wide / 2 + up * tall, foot - side * wide / 2 + up * tall], [n] * 4, [(0, 0), (1, 0), (1, 1), (0, 1)], [(0, 1, 2), (0, 2, 3)], [shade * .55, shade * .55, shade, shade])
    def save(s, name, mats):
        v, n, uv, sh = map(np.concatenate, (s.v, s.n, s.uv, s.sh)); q = np.concatenate([v, n, uv, sh[:, None], np.ones((len(v), 1))], 1).astype('<f4'); keys = list(s.t); T = [np.concatenate(s.t[k]) for k in keys]; subs = []; [subs.extend([i, int(t.size)]) for i, t in enumerate(T)]; T = np.concatenate(T).astype('<i4'); M = [dict(name=k, map=mats[k][0], color=[*mats[k][1], 1], metal=0, rough=.9, cut='leaves' in mats[k][0]) for k in keys]
        open(f'{RES}Models/{name}.bytes', 'wb').write((json.dumps(dict(parts=[dict(name=name, wheel='', pivot=[0, 0, 0], verts=len(v), indices=int(T.size), subs=subs, skin=False)], materials=M, bones=[])) + '\n').encode() + q.tobytes() + T.tobytes()); print(name, len(T) // 3, 'triangles', v.min(0).round(2), v.max(0).round(2)); return v
MATS = dict(Oak_Bark=('forest_bark_oak', (1, 1, 1)), Pine_Bark=('forest_bark_pine', (1, 1, 1)), Beech_Bark=('forest_bark_oak', (1.0, 1.0, .96)), Oak_Leaves=('forest_oak_leaves', (1, 1, 1)), Beech_Leaves=('forest_oak_leaves', (1.12, 1.1, .8)), Pine_Leaves=('forest_pine_leaves', (1, 1, 1)), Fern=('forest_fern_leaves', (1, 1, 1)), Grass=('forest_grass_leaves', (1, 1, 1)), Rock=('forest_rock', (1, 1, 1)), Cut_Wood=('forest_wood', (1, 1, 1)))
def wander(rng, a, d, L, n, bend, lift=0.):
    """A limb's line: starts along d and strays."""
    p = [np.asarray(a, float)]; d = U(d)
    for _ in range(n): d = U(d + rng.normal(0, bend, 3) + [0, lift, 0]); p.append(p[-1] + d * L / n)
    return np.array(p)
def oak(full, tall=13.5, r0=.40, name='oak', seed=3):
    """Limbs rise from the fork and bend out to points spread evenly through a round crown, so it fills from every side."""
    rng = np.random.default_rng(seed); m = Mesh(); broad = name == 'oak'; bark, leaf = ('Oak_Bark', 'Oak_Leaves') if broad else ('Beech_Bark', 'Beech_Leaves'); fork = tall * (.30 if broad else .34); trunk = wander(rng, (0, -.35, 0), (0, 1, 0), fork + .35, 7 if full else 3, .04); m.tube(bark, trunk, np.linspace(r0, r0 * .74, len(trunk)), 14 if full else 6, flare=1.5, seed=seed); foot = trunk[-1]; rad = np.array([tall * (.40 if broad else .23), tall * (.31 if broad else .34), tall * (.40 if broad else .23)]); mid = np.array([foot[0] * .5, tall - rad[1] - .5, foot[2] * .5]); n1 = 11 if broad else 10; N = 46 if broad else 34; i = np.arange(N) + .5; th = np.arccos(1 - 1.62 * i / N); ph = np.pi * (1 + 5 ** .5) * i; P = np.stack([np.cos(ph) * np.sin(th), np.cos(th), np.sin(ph) * np.sin(th)], 1) * rng.uniform(.62, .92, (N, 1)); P = np.concatenate([P, rng.normal(0, .26, (N // 3, 3))]); P = mid + P * rad * (1 + .10 * np.sin(3 * np.arctan2(P[:, 2:3], P[:, :1]) + seed)); hub = P[np.linspace(0, N - 1, n1).astype(int)]; hub = mid + (hub - mid) * .62 - [0, .35, 0]
    def curve(a, b, n, sag): t = np.linspace(0, 1, n)[:, None]; c = (a + b) / 2 + np.array([0, sag, 0]) - (b - a) * [.18, 0, .18]; q = (1 - t) ** 2 * a + 2 * t * (1 - t) * c + t * t * b; q[1:-1] += rng.normal(0, .06, (n - 2, 3)); return q
    for h in hub: m.tube(bark, curve(foot - [0, rng.uniform(.1, .9) * (.5 if broad else 1.6), 0], h, 6 if full else 3, -.25), np.linspace(r0 * .42, r0 * .14, 6 if full else 3), 7 if full else 4, shade=.85)
    if full:
        for p in P: h = hub[np.argmin(np.linalg.norm(hub - p, axis=1))]; m.tube(bark, curve(h, p, 4, .1), np.linspace(r0 * .13, r0 * .03, 4), 4, shade=.7)
    size = (2.25 if broad else 1.55) * (1 if full else 1.7); Q = P if full else P[::2]
    for p in Q:
        for _ in range(7 if full else 3): out = U((p - mid) / rad); d = U(out * .9 + rng.normal(0, .62, 3) + [0, .12, 0]); side = U(np.cross(d, rng.normal(0, 1, 3))); q = size * rng.uniform(.8, 1.2); f = p - d * q * .35 + rng.normal(0, .25, 3); e = np.linalg.norm((f + d * q * .6 - mid) / rad); lit = .34 + .66 * np.clip(e, 0, 1.05) ** 1.5; lit *= .82 + .18 * np.clip((p[1] - mid[1]) / rad[1] + .4, 0, 1); m.card(leaf, f, f + d * q, side, q, mid - [0, .8, 0], lit, .10 * q, rng.random() < .5)
    return m
def pine(full, tall=19., r0=.27, seed=5):
    rng = np.random.default_rng(seed); m = Mesh(); trunk = wander(rng, (0, -.35, 0), (0, 1, 0), tall + .1, 12 if full else 4, .012); trunk[:, 1] = np.linspace(-.35, tall - .25, len(trunk)); m.tube('Pine_Bark', trunk, np.linspace(r0, .03, len(trunk)) ** 1., 12 if full else 6, flare=1.1, seed=seed); at = lambda y: np.array([np.interp(y, trunk[:, 1], trunk[:, 0]), y, np.interp(y, trunk[:, 1], trunk[:, 2])]); y = tall * .27; k = 0
    if full:
        for i in range(9): a = rng.uniform(0, 6.28); h = rng.uniform(tall * .10, tall * .30); b = wander(rng, at(h), (np.cos(a), .05, np.sin(a)), rng.uniform(.5, 1.3), 3, .12); m.tube('Pine_Bark', b, np.linspace(.03, .008, len(b)), 4, shade=.7)      # dead stubs low down
    while y < tall - .5:
        t = (y - tall * .27) / (tall * .73); reach = 3.1 * (1 - t) ** .75 * (.72 + .28 * min(1, t * 6)) + .35; n = (6 if t < .7 else 5) if full else 4
        for i in range(n):
            a = k * 1.3 + i * 2 * np.pi / n + rng.normal(0, .2); L = reach * rng.uniform(.8, 1.12); d = U([np.cos(a), .28 - .5 * (1 - t), np.sin(a)]); b = wander(rng, at(min(tall - .3, y + rng.normal(0, .12))), d, L, 3, .07, .03)
            if full: m.tube('Pine_Bark', b, np.linspace(.045 * (1 - t) + .012, .008, len(b)), 4, shade=.75)
            core = np.array([0, y - 1.5, 0]); side = U(np.cross(d, [0, 1, 0])); parts = ((.30, .0), (.62, .55), (.62, -.55), (1., 0)) if full else ((.72, 0),)
            for f, sw in parts: p = b[0] + (b[-1] - b[0]) * f; q = (1.25 if full else 1.9) * (.55 + .45 * (1 - t)) * (1.25 if L > 2 else 1) * (1 if full else max(.7, L / 1.7)); dd = U(d + side * sw + rng.normal(0, .08, 3) - [0, .10, 0]); m.card('Pine_Leaves', p - dd * q * .45, p + dd * q * .55, np.cross(dd, [0, 1, 0]) + rng.normal(0, .22, 3), q * 1.05, core, .40 + .60 * f * (.75 + .25 * t), .10 * q, rng.random() < .5)
        y += (.62 if full else 1.15) * (.75 + .5 * (1 - t)); k += 1
    top = at(tall - .9)
    for i in range(3): a = i * 2.1; m.card('Pine_Leaves', top, top + [0, 1.3, 0], (np.cos(a), 0, np.sin(a)), .9, top - [0, 2, 0], 1)
    return m
def plants():
    rng = np.random.default_rng(2); m = Mesh()
    for i in range(4): a = i * np.pi / 4 + .2; d = np.array([np.cos(a), 0, np.sin(a)]); m.quad('Fern', (0, -.05, 0), d, U([rng.normal(0, .12), 1, rng.normal(0, .12)]), 1.35, 1.0, (0, 1, 0), 1)
    m.save('forest_fern', MATS); m = Mesh()
    for i in range(3): a = i * np.pi / 3; m.quad('Grass', (0, -.05, 0), (np.cos(a), 0, np.sin(a)), (0, 1, 0), 1., .75, (0, 1, 0), 1)
    m.save('forest_tuft', MATS); m = Mesh(); core = np.array([0, .3, 0])          # a young oak or a bush
    for i in range(22): a = rng.uniform(0, 6.28); e = U([np.cos(a), rng.uniform(.1, 1.1), np.sin(a)]); f = e * rng.uniform(.1, .55) + [0, .35, 0]; m.card('Oak_Leaves', f, f + e * 1.0, np.cross(e, rng.normal(0, 1, 3)), .95, core, .5 + .5 * rng.random(), .1)
    for i in range(4): a = i * 1.6; m.tube('Oak_Bark', wander(rng, (0, -.1, 0), (np.cos(a) * .4, 1, np.sin(a) * .4), .9, 3, .1), np.linspace(.03, .01, 4), 4)
    m.save('forest_bush', MATS)
def solid(name, mat, seed, size, rough, sub=3):
    import bpy; bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=sub, radius=1); me = bpy.context.object.data; v = np.array([x.co[:] for x in me.vertices])[:, [0, 2, 1]]; t = np.array([p.vertices[:] for p in me.polygons]); rng = np.random.default_rng(seed); r = np.ones(len(v))
    for _ in range(14): d = U(rng.normal(0, 1, 3)); h = rng.uniform(.62, .92); r = np.minimum(r, h / np.maximum(v @ d, 1e-3))            # struck flat here and there
    for f, a in ((3.1, rough), (7.3, rough * .4)): k = rng.normal(0, f, (5, 3)); r += a * np.mean([np.sin(v @ q + i) for i, q in enumerate(k)], 0)
    v = v * r[:, None] * size; g = np.cross(v[t[:, 1]] - v[t[:, 0]], v[t[:, 2]] - v[t[:, 0]]); n = np.zeros_like(v); [np.add.at(n, t[:, i], g) for i in range(3)]; n /= np.linalg.norm(n, axis=1, keepdims=True); n *= np.sign((n * v).sum(1).mean()); m = Mesh(); m.put(mat, v + [0, size[1] * .35, 0], n, np.stack([v[:, 0] + v[:, 2] * .6, v[:, 1] + v[:, 2] * .5], 1) * .7, t, .55 + .45 * np.clip((v[:, 1] / size[1] + .6), 0, 1)); m.save(name, MATS)
def lying():
    rng = np.random.default_rng(8); m = Mesh(); L = 5.2; p = np.stack([np.linspace(-L / 2, L / 2, 9), .24 + rng.normal(0, .015, 9), rng.normal(0, .03, 9)], 1); r = np.linspace(.30, .22, 9); m.tube('Oak_Bark', p, r, 12)
    for e, s in ((0, -1), (8, 1)): a = np.linspace(0, 2 * np.pi, 13); ring = np.stack([np.zeros(13), np.cos(a), np.sin(a)], 1); V = np.concatenate([[p[e]], p[e] + ring * r[e]]); m.put('Cut_Wood', V, [(s, 0, 0)] * 14, np.concatenate([[(.5, .5)], .5 + ring[:, 1:] * .48]), [(0, i, i + 1) for i in range(1, 13)])
    for i in range(4): x = rng.uniform(-2, 2); a = rng.uniform(.2, 2.9); b = wander(rng, (x, .3, 0), (.2, np.sin(a), np.cos(a)), rng.uniform(.3, .9), 3, .12); m.tube('Oak_Bark', b, np.linspace(.06, .02, 4), 5)
    m.save('forest_log', MATS); m = Mesh(); p = np.array([(0, -.2, 0), (0, .1, 0), (0, .3, 0), (.02, .55, 0)]); m.tube('Oak_Bark', p, [.36, .33, .31, .30], 14, flare=.7, seed=4); a = np.linspace(0, 2 * np.pi, 15); ring = np.stack([np.cos(a), np.zeros(15), np.sin(a)], 1); m.put('Cut_Wood', np.concatenate([[p[-1]], p[-1] + ring * .305]), [(0, 1, 0)] * 16, np.concatenate([[(.5, .5)], .5 + ring[:, [0, 2]] * .48]), [(0, i, i + 1) for i in range(1, 15)]); m.save('forest_stump', MATS)
if __name__ == '__main__':
    for full in (True, False): s = '' if full else '_far'; pine(full).save('forest_pine' + s, MATS); oak(full).save('forest_oak' + s, MATS); oak(full, 11.5, .17, 'beech', 11).save('forest_beech' + s, MATS)
    plants(); solid('forest_rock', 'Rock', 3, np.array([.95, .62, .8]), .10); lying()

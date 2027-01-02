"""The people of Port Vardhan: six townsfolk from the MakeHuman base body (CC0), dressed, thinned to a couple of thousand triangles and packed for the game.
Nothing is posed here. Each corner says how far it belongs to a leg, a knee, an arm and an elbow, and which of the wearer's colours it takes; the crowd shader does the walking."""
import sys, os, json; HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE)
import bpy, numpy as np; from scipy.spatial import cKDTree; from body import *; from people import quads, tri_normals, thin, OUT
SKIN, TOP, LEGS, HAIR, SHOE, EXTRA = range(6)
M = lambda race, sex, age: ((f'macrodetails/{race}-{sex}-{age}', 1), (f'macrodetails/universal-{sex}-{age}-averagemuscle-averageweight', 1))
WHO = dict(tee=(M('african', 'male', 'young'), 'short', 'tee'), hood=(M('asian', 'male', 'young'), 'short', 'hood'), kurta=(M('caucasian', 'male', 'old'), 'short', 'kurta'), anarkali=(M('asian', 'female', 'young'), 'long', 'dress'), denim=(M('african', 'female', 'young'), 'pony', 'tee'), worker=(M('caucasian', 'male', 'young'), 'hat', 'worker'))
def relaxed(v, T, k): 
    from scipy.sparse import coo_matrix; i = np.concatenate([T[:, a] for a in (0, 1, 2)]); j = np.concatenate([T[:, a] for a in (1, 2, 0)]); A = coo_matrix((np.ones(len(i) * 2), (np.concatenate([i, j]), np.concatenate([j, i]))), (len(v),) * 2).tocsr(); d = np.asarray(A.sum(1)).ravel(); 
    for _ in range(k): v = v * .5 + (A @ v) / np.maximum(d, 1)[:, None] * .5
    return v
def box(c, h, n=1): s = np.array([(x, y, z) for x in (-1, 1) for y in (-1, 1) for z in (-1, 1)], float); return s * h + c, np.array([(0, 1, 3), (0, 3, 2), (4, 6, 7), (4, 7, 5), (0, 4, 5), (0, 5, 1), (2, 3, 7), (2, 7, 6), (0, 2, 6), (0, 6, 4), (1, 5, 7), (1, 7, 3)])
def tube(rings):  # rings: lists of points, top to bottom
    n = len(rings[0]); v = np.concatenate(rings); T = []
    for r in range(len(rings) - 1):
        for k in range(n): a, b, c, d = r * n + k, r * n + (k + 1) % n, (r + 1) * n + (k + 1) % n, (r + 1) * n + k; T += [(a, b, c), (a, c, d)]
    return v, np.array(T)
def make(name):
    targets, hair, wear = WHO[name]; h = Human(targets)
    for S, s in (('L', 1), ('R', -1)):
        d = h.tail[f'upperarm02.{S}'] - h.head[f'upperarm01.{S}']; now = np.arctan2(abs(d[0]), -d[1]); h.turn(f'upperarm01.{S}', rot((0, 0, 1), -s * (now - .13)))
        d = h.at(f'lowerarm02.{S}', True) - h.at(f'lowerarm01.{S}'); now = np.arctan2(s * d[0], -d[1]); h.turn(f'lowerarm01.{S}', rot((0, 0, 1), -s * (now - .03)))
    F = [[q[0] for q in f] for f in h.group['body']]; T = quads([f for f in F if len(f) == 4]); nb = T.max() + 1; v = h.skin()[:nb]; W = h.W[:nb]; n = tri_normals(v, T); w = lambda b: W[:, [h.names.index(q) for q in h.under(b)]].sum(1)
    low = v[:, 1].min(); tall = v[:, 1].max() - low; v[:, 1] -= low; y = v[:, 1]; J = lambda b, tail=False: h.at(b, tail) - np.array([0, low, 0]); hip, knee, ankle, neck, elbow, wrist = J('upperleg01.L')[1], J('lowerleg01.L')[1], J('foot.L')[1], J('neck01')[1], J('lowerarm01.L')[1], J('wrist.L')[1]
    legL, legR, kn, shL, shR, el = w('upperleg01.L'), w('upperleg01.R'), w('lowerleg01.L') + w('lowerleg01.R'), w('upperarm01.L'), w('upperarm01.R'), w('lowerarm01.L') + w('lowerarm01.R'); arm = np.maximum(shL, shR); hand = w('wrist.L') + w('wrist.R'); foot = w('foot.L') + w('foot.R'); headw = w('neck02'); leg = legL + legR
    P = np.full(nb, SKIN); waist = hip + .10; c = J('head'); eye = (J('eye.L') + J('eye.R')) / 2; body = arm < .5
    P[body & (headw < .35) & (y < neck + .035) & (y >= waist)] = TOP; P[body & (y < waist)] = LEGS; sleeve = (el < .5) if wear in ('tee',) else (hand < .5); P[(arm >= .5) & sleeve] = TOP; P[foot > .5] = SHOE
    if wear in ('dress', 'worker', 'kurta'): P[body & (y < waist) & (y >= hip - .04)] = TOP
    grow = np.zeros(nb); grow[P == TOP] = .020 if wear != 'tee' else .013; grow[P == LEGS] = .016; grow[P == SHOE] = .012
    if wear == 'hood': grow[P == TOP] = .030
    for k in (legL, legR): pass
    loose = np.clip((knee + .15 - y) / .3, 0, 1) * (P == LEGS) * (.012 if wear != 'dress' else 0); up = y - c[1]; back = eye[2] - v[:, 2]
    scalp = (headw > .6) & (np.abs(v[:, 0]) < .2) & ((y > eye[1] + .055 * tall / 1.75) | ((back > .085) & (y > eye[1] - .065)) | ((back > .07) & (y > eye[1] - .005))); ears = (np.abs(v[:, 0]) > .068) & (y < eye[1] + .03) & (back < .125); scalp &= ~ears | (hair in ('long', 'pony')); P[scalp] = HAIR; grow[scalp] = .016 if hair != 'long' else .026
    for q in (J('eye.L'), J('eye.R')): P[(np.linalg.norm(v - q, axis=1) < .0185)] = HAIR
    brow = (np.abs(y - eye[1] - .024) < .005) & (np.abs(np.abs(v[:, 0]) - .032) < .018) & (v[:, 2] > eye[2] + .005); P[brow] = HAIR
    flat = relaxed(v, T, 26); shoe = relaxed(v, T, 70); flat[P == SHOE] = shoe[P == SHOE]; g = flat - v; g = g * np.where(P == SHOE, .8, 1)[:, None]; flat = v + g; cover = np.isin(P, (TOP, LEGS, SHOE, HAIR)) & (np.linalg.norm(v - eye, axis=1) > .07); out = np.where(cover[:, None], flat * (P != HAIR)[:, None] + v * (P == HAIR)[:, None], v) + n * (grow + loose)[:, None]
    u = np.stack([legL - legR, kn, shL - shR, P + .9 * np.clip(el, 0, 1)], 1); parts = [(out, T, u)]
    def add(pv, pt, pal, f): parts.append((pv, pt, np.array([f(p) + (pal,) for p in pv])))
    def skirt(top, bottom, r0, r1, pal):
        a = np.linspace(0, 2 * np.pi, 25)[:-1]; mid = v[(np.abs(y - hip) < .04) & body]; cz = mid[:, 2].mean(); rx, rz = np.ptp(mid[:, 0]) / 2, np.ptp(mid[:, 2]) / 2; rings = []
        for k in np.linspace(0, 1, 8): g = r0 + (r1 - r0) * k ** 1.3; rings.append(np.stack([np.cos(a) * (rx + g) * (1 + .05 * k * np.cos(a * 8)), np.full(24, top + (bottom - top) * k), cz + np.sin(a) * (rz + g) * (1 + .05 * k * np.cos(a * 8))], 1))
        pv, pt = tube(rings); pt = pt if tri_normals(pv, pt)[0] @ (pv[0] - [0, pv[0][1], cz]) > 0 else pt[:, ::-1]; add(pv, pt, pal, lambda p: (float(np.clip(p[0] / .12, -1, 1) * np.clip((hip - p[1]) / .25, 0, 1) * .75), float(np.clip((knee - p[1]) / .3, 0, .4)), 0.))
    if wear == 'dress': skirt(waist + .03, knee - .18, .012, .13, TOP)
    if wear == 'kurta': skirt(hip + .03, knee + .04, .018, .05, TOP)
    if wear == 'dress':      # the scarf over one shoulder
        pv = [];
        for k in np.linspace(0, 1, 9): p = np.array([.10 - .02 * k, neck - .02 - .62 * k * k - .05 * k, v[(np.abs(y - (neck - .1)) < .03) & body][:, 2].max() + .035 + .03 * np.sin(k * 3)]); pv += [p + [-.035, 0, 0], p + [.035, 0, .004]]
        pt = [t for k in range(8) for t in ((2 * k, 2 * k + 1, 2 * k + 3), (2 * k, 2 * k + 3, 2 * k + 2))]; add(np.array(pv), np.array(pt), EXTRA, lambda p: (0., 0., 0.))
    if hair in ('long', 'pony'):
        bk = v[(headw > .6) & (np.abs(y - eye[1]) < .02)][:, 2].min(); a = np.linspace(np.pi * 1.0, 2 * np.pi, 9) if hair == 'long' else np.linspace(0, 2 * np.pi, 9); rings = []
        for k in np.linspace(0, 1, 6): r = (.088 * (1 - .25 * k), .075) if hair == 'long' else (.034 * (1 - .7 * k ** 2) + .004, .034 * (1 - .7 * k ** 2) + .004); rings.append(np.stack([np.cos(a) * r[0], np.full(9, eye[1] + .03 - (.34 if hair == 'long' else .28) * k), bk + (.045 if hair == 'long' else -.035) - (.02 if hair == 'long' else .03) * np.sin(k * 2.5) + np.sin(a) * r[1]], 1))
        m = 9; pv = np.concatenate(rings); pt = np.array([t for r in range(5) for k in range(m - 1) for t in ((r * m + k, r * m + k + 1, (r + 1) * m + k + 1), (r * m + k, (r + 1) * m + k + 1, (r + 1) * m + k))]); add(pv, pt, HAIR, lambda p: (0., 0., 0.))
    if wear == 'hood': pv, pt = box(np.array([0, neck - .22, v[(np.abs(y - (neck - .2)) < .03) & body][:, 2].min() - .075]), (.14, .2, .07)); add(pv, pt, EXTRA, lambda p: (0., 0., 0.))
    if hair == 'hat':
        a = np.linspace(0, 2 * np.pi, 15)[:-1]; top = y.max(); z = (v[headw > .6][:, 2].max() + v[headw > .6][:, 2].min()) / 2 - .005; rings = [np.stack([np.cos(a) * r, np.full(14, top - d), z + np.sin(a) * r * 1.22 + f], 1) for r, d, f in ((.012, -.035, 0), (.055, -.026, 0), (.09, .01, 0), (.103, .065, 0), (.104, .078, .0), (.122, .08, .018), (.122, .085, .018))]; pv, pt = tube(rings); add(pv, pt, EXTRA, lambda p: (0., 0., 0.))
    return parts, tall, dict(hip=[0, hip, h.at('upperleg01.L')[2]], knee=[0, knee, h.at('lowerleg01.L')[2]], shoulder=[abs(h.at('upperarm01.L')[0]), J('upperarm01.L')[1], h.at('upperarm01.L')[2]], elbow=[0, elbow, h.at('lowerarm01.L')[2]], top=[0, tall, 0])
def pack(name, parts, tris, file, joints):
    V, N, U, I, at = [], [], [], [], 0
    (v0, T0, u0), rest = parts[0], parts[1:]; n0 = tri_normals(v0, T0); p0 = np.floor(u0[:, 3] + 1e-4).astype(int); p = np.sort(p0[T0], 1); mine = np.where(p[:, 1] == p[:, 2], p[:, 2], p[:, 1]); tree = cKDTree(v0)
    for pal in range(6):        # each garment thinned by itself, so its hems stay clean
        t = T0[mine == pal]
        if not len(t): continue
        used, inv = np.unique(t, return_inverse=True); v, T, u = thin(v0[used], inv.reshape(-1, 3), u0[used], tris / len(T0) * (1.8 if pal in (SKIN, HAIR) and tris > 1000 else .8)); n = n0[tree.query(v)[1]]; u = u.copy(); u[:, 3] = pal + np.clip(u[:, 3] % 1, 0, .9); V.append(v); N.append(n); U.append(u); I.append(T + at); at += len(v)
    for v, T, u in rest: V.append(v); N.append(tri_normals(v, T)); U.append(u); I.append(T + at); at += len(v)
    V, N, U, I = map(np.concatenate, (V, N, U, I)); flip = np.array([-1, 1, 1]); blob = np.concatenate([V * flip, N * flip, U], 1).astype('<f4').tobytes() + I.astype('<i4').tobytes()
    head = dict(parts=[dict(name='person', wheel='', pivot=[0, 0, 0], verts=len(V), indices=int(I.size), subs=[0, int(I.size)], skin=False)], materials=[dict(name='Crowd', map='', color=[1, 1, 1, 1], metal=0, rough=.8, cut=False)], bones=[dict(name=k, at=[round(float(q), 4) for q in p]) for k, p in joints.items()]); open(f'{OUT}/{file}.bytes', 'wb').write((json.dumps(head) + '\n').encode() + blob); print(file, len(V), 'verts', len(I), 'tris'); return V, N, U, I
if __name__ == '__main__':
    shown = []; JS = []
    for name in WHO: parts, tall, joints = make(name); JS.append(joints); print(name, round(tall, 2), 'm'); shown.append(pack(name, parts, 2300, f'crowd_{name}', joints)); pack(name, parts, 480, f'crowd_{name}_far', joints)
    np.savez('/tmp/crowd.npz', J=np.array([[v for v in joints_[k]] for joints_ in JS for k in ('hip', 'knee', 'shoulder', 'elbow')]).reshape(-1, 4, 3), **{f'{k}{i}': a for i, s in enumerate(shown) for k, a in zip('VNUI', s)})

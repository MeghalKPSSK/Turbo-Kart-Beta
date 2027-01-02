"""The bikes in the traffic, all from the Nightjar's good body: each is pulled to its own wheelbase, seat and bars (where its rider already sits), then given what makes it a different machine.
   python3 street_bikes.py"""
import json, numpy as np; from pathlib import Path
R = Path(__file__).resolve().parents[3] / 'UnityGame/Assets/Game/Resources/Models'; K = 1.07; SRC = Path(__file__).parent / 'wheels/street'; SRC.mkdir(parents=True, exist_ok=True)
SEAT = dict(nightjar=((.265, .806, .428), (.3645, .806, .377), (.765, -.29)), magpie=((.2154, .9114, .2974), (.3396, .8898, .2407), (.80, -.32)), driftwood=((.288, 1.1748, .2968), (.40, 1.1668, .2468), (.86, -.26)), goliath=((.2772, 1.0235, .3925), (.385, 1.0155, .3425), (.70, -.34)), wasp=((.2154, .9069, .2740), (.3396, .8853, .2173), (.80, -.28)))
def load(p):
    d = open(p, 'rb').read(); c = d.index(b'\n'); h = json.loads(d[:c]); at = c + 1; P = []
    for p in h['parts']: n, i = p['verts'], p['indices']; q = np.frombuffer(d, '<f4', n * 10, at).reshape(n, 10).copy(); at += n * 40; t = np.frombuffer(d, '<i4', i, at).copy(); at += i * 4; P.append([p, q, t])
    return h, P
ease = lambda a, b, x: (lambda t: t * t * (3 - 2 * t))(np.clip((x - a) / (b - a), 0, 1))
def box(x0, x1, y0, y1, z0, z1, bevel=.02):
    """A case with chamfered edges, flat shaded; corners in the file's 10 numbers a corner."""
    c = np.array([(x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2]); h = np.array([x1 - x0, y1 - y0, z1 - z0]) / 2; V, T = [], []
    def face(p):
        p = np.array(p); n = np.cross(p[1] - p[0], p[2] - p[0]); n /= np.linalg.norm(n); p = p if n @ (p.mean(0)) > 0 else p[::-1]; n = n if n @ p.mean(0) > 0 else -n; b = len(V); V.extend([[*(q + c), *n, 0, 0, .9, 0] for q in p]); T.extend(x for k in range(1, len(p) - 1) for x in (b, b + k + 1, b + k))
    g = h - bevel
    for a in range(3):
        u, w = (a + 1) % 3, (a + 2) % 3
        for s in (-1, 1):
            f = []
            for i, j in ((-1, -1), (1, -1), (1, 1), (-1, 1)): q = np.zeros(3); q[a] = s * h[a]; q[u] = i * g[u]; q[w] = j * g[w]; f.append(q)
            face(f)
        for s1 in (-1, 1):
            for s2 in (-1, 1):
                f = []
                for (au, aw), e in (((h, g), -1), ((h, g), 1), ((g, h), 1), ((g, h), -1)): q = np.zeros(3); q[u] = s1 * au[u]; q[w] = s2 * aw[w]; q[a] = e * g[a]; f.append(q)
                face(f)
    for s in np.array(np.meshgrid([-1, 1], [-1, 1], [-1, 1])).T.reshape(-1, 3): f = [s * np.where(np.arange(3) == k, h, g) for k in range(3)]; face(f)
    return np.array(V, np.float32), np.array(T, np.int32)
def screen(y, z, w, tall):
    V, T = [], []; N, M = 10, 5
    for i in range(N + 1):
        for j in range(M + 1): a = (i / N - .5) * 1.9; u = j / M; r = w * (1 - .35 * u); V.append([np.sin(a) * r, y + tall * u, z + (np.cos(a) - 1) * r * 1.1 - u * tall * .55, np.sin(a), .4, np.cos(a), 0, 0, .9, 0])
    for i in range(N):
        for j in range(M): p = i * (M + 1) + j; q = p + M + 1; T += [p, q, p + 1, p + 1, q, q + 1, p, p + 1, q, p + 1, q + 1, q]
    return np.array(V, np.float32), np.array(T, np.int32)
H, N = load(R / 'traffic_bike_nightjar.bytes'); wf, wr = [np.array(p[0]['pivot']) for p in N[1:3]]; n0, n1, ns = [np.array(x) * K for x in SEAT['nightjar']]; grip0 = (n0 + n1) / 2
EXTRA = dict(
    magpie=[('Trim_Black', box(-.19, .19, .93, 1.25, -.98, -.58, .03)), ('Lamp_Tail', box(-.10, .10, 1.0, 1.03, -.99, -.97, .004))],
    driftwood=[('Screen_Glass', screen(1.10, .62, .24, .34)), ('Frame_Alloy', box(-.39, -.17, .55, .88, -.85, -.42, .025)), ('Frame_Alloy', box(.17, .39, .55, .88, -.85, -.42, .025)), ('Trim_Black', box(-.17, .17, .90, .93, -.90, -.52, .01))],
    goliath=[('Screen_Glass', screen(1.0, .66, .21, .22)), ('Seat_Vinyl', box(-.13, .13, .78, .98, -.72, -.66, .03)), ('Trim_Black', box(-.36, -.17, .42, .70, -.95, -.50, .05)), ('Trim_Black', box(.17, .36, .42, .70, -.95, -.50, .05))],
    wasp=[('Screen_Glass', screen(.93, .60, .15, .15))])
HUES = dict(magpie=(.10, .11, .13), driftwood=(.07, .07, .075), goliath=(.55, .53, .50), wasp=(.02, .02, .025)); FORK = dict(magpie=(.20, .20, .22), driftwood=(.62, .63, .66), goliath=(.72, .73, .76), wasp=(.70, .30, .04))
for name, extra in EXTRA.items():
    keep = SRC / f'{name}.bytes'
    if not keep.exists(): keep.write_bytes((R / f'traffic_bike_{name}.bytes').read_bytes())
    h, O = load(keep); of, or_ = [np.array(p[0]['pivot']) for p in O[1:3]]; rider = next(p for p in O if p[0]['name'] == 'Rider'); g0, g1, s = [np.array(x) * K for x in SEAT[name]]; grip = (g0 + g1) / 2; k = (of[2] - or_[2]) / (wf[2] - wr[2])
    def bend(p):
        """Body to this bike's measure: length by the wheelbase, then the seat and the bars drawn to where the rider has them."""
        q = p.copy(); q[:, 2] *= k; t = ease(-.25, .36, q[:, 2])[:, None]; up = ease(.50, .76, p[:, 1])[:, None]; ds = np.array([0, s[0] - ns[0], s[1] - ns[1] * k]); dg = np.array([0, grip[1] - grip0[1], grip[2] - grip0[2] * k]); front = ease(.44, .60, q[:, 2])[:, None]; dg_ = dg * (1 - front * np.array([0, .55, .75])); return q + up * (ds * (1 - t) + dg_ * t)
    parts = []; mats = [dict(m) for m in H['materials']]; names = [m['name'] for m in mats]
    for m in mats:
        if m['name'] == 'Paint_Second': m['color'] = [*HUES[name], 1]
        if m['name'] == 'Fork_Gold': m['color'] = [*FORK[name], 1]
    def mat(m):
        if m['name'] not in names: mats.append(m); names.append(m['name'])
        return names.index(m['name'])
    p, q, t = N[0]; q = q.copy(); e = 1e-3; J = []; b0 = bend(q[:, :3].astype(float))
    for a in range(3): d = np.zeros(3); d[a] = e; J.append((bend(q[:, :3] + d) - b0) / e)
    J = np.stack(J, 2); nn = np.einsum('nij,nj->ni', np.linalg.inv(J).transpose(0, 2, 1), q[:, 3:6]); q[:, :3] = b0; q[:, 3:6] = nn / np.maximum(np.linalg.norm(nn, axis=1, keepdims=True), 1e-9); subs, ix, at = list(p['subs']), [t], len(q); Q = [q]
    for m, (v, i) in extra: v = v.copy(); subs += [mat(dict(name=m, map='', color=[.10, .12, .14, .35] if m == 'Screen_Glass' else [.1, .1, .1, 1], metal=0, rough=.1, cut=False)), len(i)]; Q.append(v); ix.append(i + at); at += len(v)
    parts.append([dict(p, subs=subs), np.concatenate(Q), np.concatenate(ix)])
    for (p, q, t), piv in zip(N[1:3], (of, or_)): r = piv[1] / p['pivot'][1]; q = q.copy(); q[:, :3] *= (1, r, r); parts.append([dict(p, pivot=[float(x) for x in piv]), q, t])
    p, q, t = rider; rs = list(p['subs']); rs[::2] = [mat(h['materials'][i]) for i in rs[::2]]; parts.append([dict(p, subs=rs), q, t]); blob = b''
    for p, q, t in parts: p['verts'], p['indices'] = len(q), len(t); blob += q.astype('<f4').tobytes() + t.astype('<i4').tobytes()
    (R / f'traffic_bike_{name}.bytes').write_bytes((json.dumps(dict(H, parts=[p[0] for p in parts], materials=mats)) + '\n').encode() + blob); print(name, 'wheelbase x%.3f' % k, 'seat %+.3f' % (s[0] - ns[0]), 'bars %+.3f' % (grip[1] - grip0[1]), sum(len(p[2]) // 3 for p in parts), 'tris')

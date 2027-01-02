"""The people in the streets, from Meshy's textured bodies (pictures: pictures/*.jpg, drawn with ChatGPT): arms let down, thinned for near and far, every corner told how it walks.
   python3 -W ignore folk.py ravi [meena ...]      reads folk/<name>.glb, writes Models/crowd_<kind>.bytes (+ _far) and Textures/folk_<kind>.png (alpha: the cloth that may be dyed)"""
import sys, os, json, numpy as np, glb; from PIL import Image; from hero import heat, smooth, thin, BONES, RES, HERE, unit; from raster import raster; from scipy.ndimage import gaussian_filter
KIND = dict(ravi='tee', arun='hood', suresh='kurta', meena='anarkali', leena='denim', jagan='worker'); TALL = dict(ravi=1.76, arun=1.74, suresh=1.70, meena=1.62, leena=1.64, jagan=1.78)
DYE = dict(ravi=(.50, .84), arun=(.47, .86), suresh=(.52, .84), meena=(.27, .84), leena=(.47, .84))
def joints(v, h):
    """Found on the body itself: fingertips are what reaches furthest out, the rest follows from a person's proportions."""
    J = {}; mid = lambda y, side, x1: v[(np.abs(v[:, 1] - y) < .012 * h) & (v[:, 0] * side > .008 * h) & (np.abs(v[:, 0]) < x1 * h)].mean(0)
    for s, k in (('_L', -1), ('_R', 1)):
        far = v[v[:, 0] * k > (v[:, 0] * k).max() - .03 * h]; tip = far[far[:, 1].argsort()[:max(8, len(far) // 3)]].mean(0); top = np.array([k * .102 * h, .808 * h, 0]); near = v[(np.abs(v[:, 1] - top[1]) < .01 * h) & (np.abs(v[:, 0] - top[0]) < .02 * h)]; top[2] = near[:, 2].mean(); d = unit(tip - top); L = np.linalg.norm(tip - top)
        J['Upper' + s] = top; J['Shoulder' + s] = np.array([k * .025 * h, .815 * h, top[2]]); J['Fore' + s] = top + d * L * .405; J['Hand' + s] = top + d * L * .76; J['Twist' + s] = (J['Fore' + s] + J['Hand' + s]) / 2; J['Fist' + s] = top + d * L * .9
        hip, knee, foot = mid(.50 * h, k, .13), mid(.285 * h, k, .25), mid(.055 * h, k, .3); J['Thigh' + s] = np.array([k * .05 * h, .525 * h, hip[2]]); J['Shin' + s] = knee; J['Foot' + s] = foot; J['Toe' + s] = foot + [0, -.04 * h, .07 * h]
    z = (J['Thigh_L'][2] + J['Thigh_R'][2]) / 2; zc = (J['Upper_L'][2] + J['Upper_R'][2]) / 2
    for b, y, q in (('Hips', .54, z), ('Spine', .60, z), ('Chest', .69, (z + zc) / 2), ('Neck', .84, zc), ('Head', .88, zc + .01)): J[b] = np.array([0, y * h, q])
    return J
def reach(v, t, J):
    """For a long dress, hollow inside: every spot goes with the bones it is nearest to."""
    end = dict(Hips=J['Spine'], Spine=J['Chest'], Chest=J['Neck'], Neck=J['Head'], Head=J['Head'] + [0, .2, 0])
    for s in ('_L', '_R'): end.update({'Shoulder' + s: J['Upper' + s], 'Upper' + s: J['Fore' + s], 'Fore' + s: J['Twist' + s], 'Twist' + s: J['Hand' + s], 'Hand' + s: J['Fist' + s], 'Thigh' + s: J['Shin' + s], 'Shin' + s: J['Foot' + s], 'Foot' + s: J['Toe' + s]})
    wide = dict(Hips=.13, Spine=.13, Chest=.13, Neck=.05, Head=.09, Shoulder=.05, Upper=.045, Fore=.04, Twist=.035, Hand=.04, Thigh=.075, Shin=.05, Foot=.05); D = []
    for b in BONES: a, e = J[b], end[b]; d = e - a; u = np.clip(((v - a) @ d) / (d @ d), 0, 1); D.append(np.linalg.norm(v - a - u[:, None] * d, axis=1) / wide[b.split('_')[0]])
    W = 1 / (np.stack(D, 1) + .05) ** 5; return W / W.sum(1, keepdims=True)
def turn(a): c, s = np.cos(a), np.sin(a); return np.array([[c, -s, 0], [s, c, 0], [0, 0, 1]])
def build(name):
    kind = KIND[name]; g = glb.load(f'{HERE}/folk/{name}.glb'); v, n, uv, t = g[:4]; v = (v - [0, v[:, 1].min(), 0]) * [-1, 1, 1]; h = TALL[name]; v *= h / v[:, 1].max(); v[:, 0] -= np.median(v[v[:, 1] > .9 * h][:, 0]); n = n * [-1, 1, 1]; J = joints(v, h)
    if name == 'meena':
        for s_, k_ in (('_L', -1), ('_R', 1)): J['Shin' + s_] = (J['Thigh' + s_] + J['Foot' + s_]) / 2
    print(name, len(t), 'triangles'); W = smooth(v, t, reach(v, t, J), 12) if name == 'meena' else smooth(v, t, heat(v, t, J)); W[W < .02] = 0; W /= np.maximum(W.sum(1, keepdims=True), 1e-9); w = lambda *b: W[:, [BONES.index(q) for q in b]].sum(1)
    rest = v.copy()
    for s, k in (('_L', -1), ('_R', 1)):      # the arms come down to the sides
        d = J['Hand' + s] - J['Upper' + s]; now = np.arctan2(d[0] * k, -d[1]); a = -k * (now - .15); R = turn(a); q = w('Upper' + s, 'Fore' + s, 'Twist' + s, 'Hand' + s)[:, None]; c = J['Upper' + s]; v = v * (1 - q) + ((v - c) @ R.T + c) * q; n = n * (1 - q) + (n @ R.T) * q
        for b in ('Fore', 'Twist', 'Hand', 'Fist'): J[b + s] = R @ (J[b + s] - c) + c
    n /= np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-9); U8 = np.asarray(g[4].resize((1024, 1024), 1)).astype(float); mask = np.zeros((1024, 1024))
    from scipy.ndimage import distance_transform_edt, binary_erosion; big = np.asarray(g[4].resize((2048, 2048), 1)); O = np.isfinite(raster(uv, t, v[:, :1], 2048)[..., 0]); O = binary_erosion(O, iterations=2); ix = distance_transform_edt(~O, return_distances=False, return_indices=True); big = big[ix[0], ix[1]]; U8 = big.reshape(1024, 2, 1024, 2, 3).mean((1, 3))      # colours run on past the edge of every patch, so no seam shows
    if name in DYE:        # the shirt: what has its colour, where a shirt is
        lo, hi = DYE[name]; P = raster(uv, t, np.c_[rest, w('Hand_L', 'Hand_R', 'Head', 'Neck')], 1024); on = np.isfinite(P[..., 0]); y = P[..., 1] / h; core = on & (y > .60) & (y < .74) & (np.abs(P[..., 0]) < .07 * h) & (np.abs(P[..., 3]) < .2); lab = lambda c: np.stack([c.sum(-1) / 3 * .35, (c[..., 0] - c[..., 1]), (c[..., 2] - c[..., 1])], -1); q = lab(U8); mid = np.median(q[core], 0); far = np.linalg.norm(q - mid, axis=-1); near = np.percentile(far[core], 90); m = on & (y > lo) & (y < hi) & (P[..., 3] < .5) & (far < near * 1.5 + 16); mask = gaussian_filter(np.where(on, m, 0).astype(float), .8); tone = U8[m].mean(0); print('   cloth', tone.round(), '%.2f of the sheet' % m.mean())
        grey = np.clip(U8.mean(-1) / tone.mean(), .15, 1.7); np.save(f'/tmp/folk/{name}_m.npy', m)
    else: tone = np.array([128.] * 3)
    Image.fromarray(np.dstack([U8, mask * 255]).round().clip(0, 255).astype(np.uint8)).save(f'{RES}/Textures/folk_{kind}.png')
    X = np.c_[w('Thigh_L', 'Shin_L', 'Foot_L') - w('Thigh_R', 'Shin_R', 'Foot_R'), w('Shin_L', 'Foot_L', 'Shin_R', 'Foot_R'), w('Upper_L', 'Fore_L', 'Twist_L', 'Hand_L') - w('Upper_R', 'Fore_R', 'Twist_R', 'Hand_R'), w('Fore_L', 'Twist_L', 'Hand_L', 'Fore_R', 'Twist_R', 'Hand_R')]
    a = lambda b: J[b + '_L']; pos = lambda p, x=0: [float(x), float(p[1]), float(p[2])]; bones = dict(hip=pos(a('Thigh')), knee=pos(a('Shin')), shoulder=pos(a('Upper'), abs(a('Upper')[0])), elbow=pos(a('Fore')), top=[0, h, 0], tone=[float(tone.mean() / 255), 0, 0])
    for file, tris in ((f'crowd_{kind}', 6500), (f'crowd_{kind}_far', 1900)):
        V, N, U, T, K = thin(v, n, uv, t, X, tris); K = np.clip(K, -1, 1); g_ = np.cross(V[T[:, 1]] - V[T[:, 0]], V[T[:, 2]] - V[T[:, 0]]); T = T[:, ::-1] if (g_ * N[T[:, 0]]).sum() > 0 else T; lo = 2 if 'far' in file else 0
        q = np.c_[V, N, K[:, 0], K[:, 1], K[:, 2], 6 + .9 * np.clip(K[:, 3], 0, 1)].astype('<f4'); u = np.c_[V, N, U * [1, -1] + [0, 1], np.ones((len(V), 2))].astype('<f4'); e = np.zeros(3, '<i4'); part = lambda nm, i: dict(name=nm, wheel='', pivot=[0, 0, 0], verts=len(V), indices=int(i.size), subs=[0, int(i.size)], skin=False)
        head = dict(parts=[part('person', T), part('sheet', e)], materials=[dict(name='Crowd', map='', color=[1, 1, 1, 1], metal=0, rough=.8, cut=False)], bones=[dict(name=k_, at=[round(x, 4) for x in p]) for k_, p in bones.items()]); open(f'{RES}/Models/{file}.bytes', 'wb').write((json.dumps(head) + '\n').encode() + q.tobytes() + T.astype('<i4').tobytes() + u.tobytes() + e.tobytes()); print('  ', file, len(V), 'corners', len(T), 'triangles')
        if not 'far' in file: np.savez(f'/tmp/folk/{name}.npz', V=V, N=N, U=U, T=T, K=K)
if __name__ == '__main__':
    os.makedirs('/tmp/folk', exist_ok=True)
    for x in sys.argv[1:]: build(x)

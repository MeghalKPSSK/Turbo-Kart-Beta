"""Arjun and Vikram: from Meshy's textured bodies to figures with a skeleton, ready to ride.
   python3 -W ignore hero.py arjun [vikram]      reads heroes/<n>.glb, writes Resources/Models/hero_<n>.bytes (+ _far) and Textures/hero_<n>*.png
Game axes: +X right, +Y up, +Z ahead. The sheet's figure stands with his arms 45 degrees out and his fists closed."""
import sys, os, json, numpy as np, glb; from PIL import Image; from scipy.spatial import cKDTree
HERE = os.path.dirname(os.path.abspath(__file__)); RES = os.path.join(HERE, '../../../UnityGame/Assets/Game/Resources'); TMP = '/tmp/heroes'
TALL = dict(arjun=1.83, vikram=1.86)
# Where the joints are, on the right side, in metres for the figure at its full height.
JOINTS = dict(
    arjun=dict(Hips=(0, .99, -.02), Spine=(0, 1.10, -.02), Chest=(0, 1.26, -.03), Neck=(0, 1.53, -.05), Head=(0, 1.61, -.02), Shoulder=(.04, 1.47, -.04), Upper=(.180, 1.465, -.050), Fore=(.318, 1.268, -.055), Hand=(.452, 1.075, -.020), Fist=(.490, 1.005, .012), Thigh=(.095, .965, -.015), Shin=(.160, .545, -.010), Foot=(.222, .105, -.060), Toe=(.245, .030, .060)),
    vikram=dict(Hips=(0, .99, -.02), Spine=(0, 1.10, -.02), Chest=(0, 1.26, -.03), Neck=(0, 1.55, -.05), Head=(0, 1.63, -.02), Shoulder=(.04, 1.48, -.04), Upper=(.190, 1.475, -.050), Fore=(.335, 1.268, -.055), Hand=(.475, 1.075, -.020), Fist=(.515, 1.005, .012), Thigh=(.095, .965, -.015), Shin=(.160, .560, -.010), Foot=(.222, .110, -.060), Toe=(.245, .030, .060)))
STRETCH = 1.10      # the drawn arms are a little short to reach a handlebar
MID = ['Hips', 'Spine', 'Chest', 'Neck', 'Head']; SIDE = ['Shoulder', 'Upper', 'Fore', 'Twist', 'Hand', 'Thigh', 'Shin', 'Foot']; BONES = MID + [b + s for s in ('_L', '_R') for b in SIDE]
def unit(a): a = np.asarray(a, float); return a / (np.linalg.norm(a) + 1e-12)
def joints(name):
    J = {k: np.array(p, float) for k, p in JOINTS[name].items()}; out = {b: J[b] for b in MID}
    for s, k in (('_L', -1), ('_R', 1)):
        for b in SIDE + ['Fist', 'Toe']: out[b + s] = (J['Fore'] * .45 + J['Hand'] * .55 if b == 'Twist' else J[b]) * [k, 1, 1]
    return out
def heat(v, t, J):
    """Blender's bone heat on a closed stand-in for the body; the real surface then takes it from the nearest point."""
    import bpy; bpy.ops.wm.read_factory_settings(use_empty=True); C = bpy.context; me = bpy.data.meshes.new('b'); q = v[:, [0, 2, 1]] * [1, -1, 1]; me.from_pydata(q.tolist(), [], t.tolist()); o = bpy.data.objects.new('b', me); C.collection.objects.link(o); C.view_layer.objects.active = o; o.select_set(True)
    m = o.modifiers.new('r', 'REMESH'); m.mode = 'VOXEL'; m.voxel_size = .011; bpy.ops.object.modifier_apply(modifier='r'); m = o.modifiers.new('s', 'SMOOTH'); m.iterations = 3; bpy.ops.object.modifier_apply(modifier='s'); a = bpy.data.objects.new('a', bpy.data.armatures.new('a')); C.collection.objects.link(a); C.view_layer.objects.active = a; bpy.ops.object.mode_set(mode='EDIT')
    f = lambda p: (p[0], -p[2], p[1]); end = dict(Hips=J['Spine'], Spine=J['Chest'], Chest=J['Neck'], Neck=J['Head'], Head=J['Head'] + [0, .2, 0])
    for s in ('_L', '_R'): end.update({'Shoulder' + s: J['Upper' + s], 'Upper' + s: J['Fore' + s], 'Fore' + s: J['Twist' + s], 'Twist' + s: J['Hand' + s], 'Hand' + s: J['Fist' + s], 'Thigh' + s: J['Shin' + s], 'Shin' + s: J['Foot' + s], 'Foot' + s: J['Toe' + s]})
    for b in BONES: e = a.data.edit_bones.new(b); e.head = f(J[b]); e.tail = f(end[b])
    bpy.ops.object.mode_set(mode='OBJECT'); bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); a.select_set(True); C.view_layer.objects.active = a; bpy.ops.object.parent_set(type='ARMATURE_AUTO'); n = len(o.data.vertices); W = np.zeros((n, len(BONES))); ix = {g.index: BONES.index(g.name) for g in o.vertex_groups}
    for x in o.data.vertices:
        for g in x.groups: W[x.index, ix[g.group]] = g.weight
    p = np.empty(n * 3); o.data.vertices.foreach_get('co', p); p = p.reshape(-1, 3)[:, [0, 2, 1]] * [1, 1, -1]; print('   bone heat on', n, 'points,', int((W.sum(1) < .01).sum()), 'without'); ok = W.sum(1) > .01; d, i = cKDTree(p[ok]).query(v, 6); w = 1 / (d + .002) ** 2; w /= w.sum(1, keepdims=True); return (W[ok][i] * w[..., None]).sum(1)
def smooth(v, t, W, rounds=3):
    import scipy.sparse as sp; k = np.round(v * 2e4).astype(np.int64); _, at = np.unique(k, axis=0, return_inverse=True); at = at.ravel(); n = at.max() + 1; e = at[np.concatenate([t[:, [0, 1]], t[:, [1, 2]], t[:, [2, 0]]])]; M = sp.coo_matrix((np.ones(len(e) * 2), (np.r_[e[:, 0], e[:, 1]], np.r_[e[:, 1], e[:, 0]])), (n, n)).tocsr(); M.data[:] = 1; D = np.maximum(np.asarray(M.sum(1)).ravel(), 1); w = np.zeros((n, W.shape[1])); np.add.at(w, at, W); w /= np.maximum(np.bincount(at, minlength=n), 1)[:, None]
    for _ in range(rounds): w = .5 * w + .5 * (M @ w) / D[:, None]
    return w[at]
def body(name):
    """The full figure with its weights, kept for next time."""
    f = f'{TMP}/{name}.npz'
    if os.path.exists(f) and os.path.getmtime(f) > max(os.path.getmtime(f'{HERE}/heroes/{name}.glb'), os.path.getmtime(__file__)): z = np.load(f); return z['v'], z['n'], z['uv'], z['t'], z['W'], joints_out(z)
    v, n, uv, t = glb.load(f'{HERE}/heroes/{name}.glb', False); v = (v - [0, v[:, 1].min(), 0]) * [-1, 1, 1]; v *= TALL[name] / v[:, 1].max(); n = n * [-1, 1, 1]; J = joints(name); W = smooth(v, t, heat(v, t, J)); W[W < .02] = 0; W /= W.sum(1, keepdims=True)
    # Longer arms: everything beyond the shoulder moves out along the arm.
    for s in ('_L', '_R'):
        a = J['Upper' + s].copy(); d = unit(J['Hand' + s] - a); arm = W[:, [BONES.index(b + s) for b in ('Upper', 'Fore', 'Twist')]].sum(1); hand = W[:, BONES.index('Hand' + s)]; L = (J['Hand' + s] - a) @ d; x = np.clip((v - a) @ d, 0, L); v = v + np.outer((arm + hand) * x * (STRETCH - 1), d)
        for b in ('Fore', 'Twist', 'Hand', 'Fist'): J[b + s] = J[b + s] + d * min((J[b + s] - a) @ d, L) * (STRETCH - 1)
    np.savez(f, v=v, n=n, uv=uv, t=t, W=W, jn=np.array(list(J)), jp=np.stack(list(J.values()))); return v, n, uv, t, W, J
def joints_out(z): return {str(k): p for k, p in zip(z['jn'], z['jp'])}
def thin(v, n, uv, t, W, tris):
    """Fewer triangles; the picture's seams and the face keep theirs longest."""
    import bpy; bpy.ops.wm.read_factory_settings(use_empty=True); C = bpy.context; me = bpy.data.meshes.new('b'); key = np.round(v * 1e5).astype(np.int64); _, first, at = np.unique(key, axis=0, return_index=True, return_inverse=True); at = at.ravel(); T = at[t]; ok = (T[:, 0] != T[:, 1]) & (T[:, 1] != T[:, 2]) & (T[:, 0] != T[:, 2]); T, src = T[ok], t[ok]; me.from_pydata(v[first].tolist(), [], T.tolist())
    l = me.uv_layers.new(name='uv'); l.data.foreach_set('uv', uv[src].reshape(-1)); o = bpy.data.objects.new('b', me); C.collection.objects.link(o); C.view_layer.objects.active = o
    m = o.modifiers.new('d', 'DECIMATE'); m.ratio = tris / len(T); m.use_collapse_triangulate = True; e = o.evaluated_get(C.evaluated_depsgraph_get()).data; e.calc_loop_triangles(); nv = np.empty(len(e.vertices) * 3); e.vertices.foreach_get('co', nv); nv = nv.reshape(-1, 3); nl = np.empty(len(e.loops), int); e.loops.foreach_get('vertex_index', nl); nu = np.empty(len(e.loops) * 2); e.uv_layers[0].data.foreach_get('uv', nu); nu = nu.reshape(-1, 2); lt = np.empty(len(e.loop_triangles) * 3, int); e.loop_triangles.foreach_get('loops', lt)
    k = np.concatenate([nl[:, None], np.round(nu * 16384).astype(int)], 1); _, f, r = np.unique(k, axis=0, return_index=True, return_inverse=True); r = r.ravel(); V, U, T2 = nv[nl[f]], nu[f], r[lt].reshape(-1, 3); i = cKDTree(v).query(V, 4); w = 1 / (i[0] + 1e-4); w /= w.sum(1, keepdims=True); N = (n[i[1]] * w[..., None]).sum(1); N /= np.linalg.norm(N, axis=1, keepdims=True); W2 = (W[i[1]] * w[..., None]).sum(1); print('   thinned to', len(T2), 'triangles,', len(V), 'corners'); return V, N, U, T2.astype(np.int32), W2
def four(W): o = np.argsort(-W, 1)[:, :4]; w = np.take_along_axis(W, o, 1); return o, w / w.sum(1, keepdims=True)
def suit(base, v, uv, t, W):
    """Dev's leathers: the same cut as Arjun's, in the Nightjar's purple and white."""
    from raster import raster; S = base.shape[0]; P = raster(uv, t, np.concatenate([v, W[:, [BONES.index(b + s) for b in ('Upper', 'Shoulder') for s in ('_L', '_R')]].sum(1)[:, None], W[:, [BONES.index(b + s) for b in ('Fore', 'Twist') for s in ('_L', '_R')]].sum(1)[:, None], W[:, [BONES.index('Hand_L'), BONES.index('Hand_R'), BONES.index('Head')]].sum(1)[:, None]], 1), S); I = np.where(np.isfinite(P[..., 0])); x, y, z, up, fore, hand = P[I].T; a = np.abs(x); c = base[I].astype(np.float32); lum = c.mean(1); leather = (c.max(1) - c.min(1) < 26) & (lum < 105) & (hand < .5); shade = np.clip(lum / np.median(lum[leather]), .55, 2.0)[:, None]; print('   leather', np.median(lum[leather]))
    torso = (up < .5) & (fore < .5) & (y > 1.0); purple, white, k = np.array([66, 26, 150.]), np.array([196, 194, 200.]), np.zeros(len(x), int)
    k[torso & (y > 1.30 + a * .55)] = 1; k[torso & (y <= 1.30 + a * .55) & (y > 1.215 + a * .55)] = 2; k[(up >= .5)] = 1; k[(fore > .5) & (y > 1.14)] = 2; k[torso & (a > .115) & (y > 1.03) & (y <= 1.215 + a * .55)] = 1; leg = y < .95; k[leg & (y > .30) & (x * x > 0) & (a > .165 + .06 * np.clip((.75 - y) / .35, 0, 1)) & (y > .62)] = 1; k[leg & (y > .46) & (y < .60) & (z > .02)] = 2
    for i, col in ((1, purple), (2, white)): m = leather & (k == i); c[m] = col * (shade[m] if i == 1 else np.clip(.62 + .38 * shade[m], .6, 1.25))
    pipe = (c[:, 2] > c[:, 1] + 45) & (c[:, 0] > c[:, 1] + 25) & (lum > 95) & (hand < .5) & ~(leather & (k == 1)); c[pipe] = np.array([225, 224, 230.]); out = base.copy(); out[I] = np.clip(c, 0, 255).astype(np.uint8); return out
def slim(v, t, n, tris):
    import bpy; bpy.ops.wm.read_factory_settings(use_empty=True); C = bpy.context; me = bpy.data.meshes.new('b'); me.from_pydata(v.tolist(), [], t.tolist()); o = bpy.data.objects.new('b', me); C.collection.objects.link(o); m = o.modifiers.new('d', 'DECIMATE'); m.ratio = min(1, tris / len(t)); m.use_collapse_triangulate = True; e = o.evaluated_get(C.evaluated_depsgraph_get()).data; V = np.empty(len(e.vertices) * 3); e.vertices.foreach_get('co', V); V = V.reshape(-1, 3); T = np.empty(len(e.loops), np.int32); e.loops.foreach_get('vertex_index', T); return V, T.reshape(-1, 3), n[cKDTree(v).query(V)[1]]
def lid(eye):
    """The riders' full-face helmet, round these eyes: [(name, points, triangles, directions)]"""
    from body import Human; import people; h = Human(); h.reset(); P = people.Pack(); got = []; P.add = lambda nm, m, v, t, **k: got.append((nm, v, t, k['normals'])); people.helmet(P, h); e = (h.head['eye.L'] + h.head['eye.R']) / 2; return [(nm, ((v - e) * 1.03 * [1, 1, 1] + eye), t, n) for nm, v, t, n in got]
EYES = dict(arjun=(0, 1.693, .068), vikram=(0, 1.715, .070), dev=(0, 1.693, .068))
def write(name, v, n, uv, t, W, J, hat):
    """Same file as every model: parts, then the joints."""
    parts, blob = [], b''; mats = [dict(name='Hero', map='hero_' + name.replace('_far', ''), color=[1, 1, 1, 1], metal=0, rough=.6, cut=False), dict(name='Helmet_Shell', map='', color=[.07, .012, .30, 1], metal=0, rough=.3, cut=False), dict(name='Helmet_Visor', map='', color=[.01, .01, .012, 1], metal=0, rough=.05, cut=False)]
    def add(nm, m, v, n, uv, t, W):
        nonlocal blob; u, at = np.unique(t, return_inverse=True); v, n, uv, W, t = v[u], n[u], uv[u], W[u], at.reshape(-1, 3); q = np.concatenate([v, n, uv * [1, -1] + [0, 1], np.ones((len(v), 2))], 1).astype('<f4'); o, w = four(W); blob += q.tobytes() + t.astype('<i4').tobytes() + np.concatenate([o, w], 1).astype('<f4').tobytes(); parts.append(dict(name=nm, wheel='', pivot=[0, 0, 0], verts=len(v), indices=int(t.size), subs=[m, int(t.size)], skin=True)); print('     ', nm, len(v), 'corners', len(t), 'triangles')
    head = W[:, BONES.index('Head')][t].min(1) > .5; add('Body', 0, v, n, uv, t[~head], W)
    if not hat: add('Head', 0, v, n, uv, t[head], W)
    if hat: 
        H = np.zeros((1, len(BONES))); H[0, BONES.index('Head')] = 1
        for nm, p, T, N in lid(np.array(EYES[name])):
            p, T, N = slim(p, T, N, (900 if nm == 'Helmet' else 300) if 'far' in name else (7000 if nm == 'Helmet' else 1600)); add(nm, 1 if nm == 'Helmet' else 2, p, N, p[:, [0, 1]] * 1., T[:, [0, 2, 1]] if handed(p, T, N) else T, np.repeat(H, len(p), 0))
    bones = [dict(name=b, at=[round(float(x), 5) for x in J[b]]) for b in BONES + ['Fist_L', 'Fist_R', 'Toe_L', 'Toe_R']] + [dict(name='Eye', at=list(map(float, EYES[name])))]; f = f'{RES}/Models/hero_{name}.bytes'; open(f, 'wb').write((json.dumps(dict(parts=parts, materials=mats, bones=bones)) + '\n').encode() + blob); print('  ', f.split('/')[-1], os.path.getsize(f) // 1024, 'KB')
def handed(v, t, n): g = np.cross(v[t[:, 1]] - v[t[:, 0]], v[t[:, 2]] - v[t[:, 0]]); return (g * n[t[:, 0]]).sum() > 0      # the body came mirrored, so its triangles turn the other way; the helmet's must too
def build(name):
    src = 'arjun' if name == 'dev' else name; v, n, uv, t, W, J = body(src); g = glb.load(f'{HERE}/heroes/{src}.glb'); base = np.asarray(g[4].resize((4096, 4096), 1) if g[4].size[0] != 4096 else g[4]); rough = np.asarray(g[5].resize((2048, 2048), 1))[..., 1]; bump = g[6].resize((2048, 2048), 1)
    if name == 'dev': base = suit(base, v, uv, t, W)
    img = np.asarray(Image.fromarray(base).resize((2048, 2048), 1)); smooth = np.clip((255 - rough.astype(float)) * .92, 20, 170).astype(np.uint8); Image.fromarray(np.dstack([img, smooth])).save(f'{RES}/Textures/hero_{name}.png'); bump.save(f'{RES}/Textures/hero_{name}_nor_gl.png')
    V, N, U, T, W2 = thin(v, n, uv, t, W, 26000); print('   handed', handed(V, T, N), handed(v, t, n)); write(name, V, N, U, T, W2, J, name == 'dev'); V, N, U, T, W2 = thin(v, n, uv, t, W, 5000); write_far(name, V, N, U, T, W2, J)
def write_far(name, *a): EYES[name + '_far'] = EYES[name]; write(name + '_far', *a, name == 'dev')
if __name__ == '__main__':
    for a in sys.argv[1:]: build(a)

"""Street clothes for the person in body.py: cut from the body's own shape, hung loose, then dropped on to the pose by Blender's cloth solver so the folds are real."""
import bpy, numpy as np
from body import *
TOP = ('spine', 'clavicle', 'shoulder', 'upperarm', 'lowerarm', 'breast', 'neck0'); BOTTOM = ('pelvis', 'upperleg', 'lowerleg', 'spine05', 'spine04', 'root')
def subdivide(v, W, F):
    e, nv, nw, nf = {}, list(v), list(W), []
    def mid(a, b):
        k = (min(a, b), max(a, b))
        if k not in e: e[k] = len(nv); nv.append((v[a] + v[b]) / 2); nw.append((W[a] + W[b]) / 2)
        return e[k]
    for f in F:
        c = len(nv); nv.append(v[list(f)].mean(0)); nw.append(W[list(f)].mean(0)); n = len(f)
        for i in range(n): nf.append((f[i], mid(f[i], f[(i + 1) % n]), c, mid(f[i - 1], f[i])))
    return np.array(nv), np.array(nw), nf
def normals(v, F):
    n = np.zeros_like(v); f = np.array(F); a = np.cross(v[f[:, 2]] - v[f[:, 0]], v[f[:, 3]] - v[f[:, 1]])
    for k in range(4): np.add.at(n, f[:, k], a)
    return n / (np.linalg.norm(n, axis=1, keepdims=True) + 1e-12)
def relax(v, F, rounds, keep=None):
    n = len(v); E = np.unique(np.sort(np.concatenate([np.array(F)[:, [i, (i + 1) % 4]] for i in range(4)]), 1), axis=0); d = np.bincount(E.ravel(), minlength=n)[:, None]; ec = np.bincount(E.ravel(), minlength=n)
    for _ in range(rounds):
        s = np.zeros_like(v); np.add.at(s, E[:, 0], v[E[:, 1]]); np.add.at(s, E[:, 1], v[E[:, 0]]); m = s / np.maximum(d, 1); v = v * .5 + m * .5 if keep is None else np.where(keep[:, None], v, v * .5 + m * .5)
    return v
def edge(F, n):
    c = {}
    for f in F:
        for i in range(4): k = tuple(sorted((f[i], f[(i + 1) % 4]))); c[k] = c.get(k, 0) + 1
    m = np.zeros(n, bool); m[[i for k, x in c.items() if x == 1 for i in k]] = True; return m
def loops(F, n):
    c = {}
    for f in F:
        for i in range(4): k = tuple(sorted((f[i], f[(i + 1) % 4]))); c[k] = c.get(k, 0) + 1
    near = {}
    for (a, b), x in c.items():
        if x == 1: near.setdefault(a, []).append(b); near.setdefault(b, []).append(a)
    out, seen = [], set()
    for a in near:
        if a in seen: continue
        q, l = [a], []
        while q:
            i = q.pop()
            if i in seen: continue
            seen.add(i); l.append(i); q += near[i]
        out.append(np.array(l))
    return out
class Cloth:
    """One garment at rest: vertices, weights, faces."""
    def __init__(self, h, kind, fine=2):
        F = [[q[0] for q in f] for f in h.group['helper-tights']]; W, v = h.W, h.v; bone = {b: i for i, b in enumerate(h.names)}; y = v[:, 1]; hip = h.head['upperleg01.L'][1]; wrist = h.head['wrist.L']; along = lambda p: np.abs((p[..., 0])) 
        if kind == 'top':
            arm = np.zeros(len(v)); 
            for s in 'LR':
                a, b = h.head[f'upperarm01.{s}'], h.head[f'wrist.{s}']; d = (b - a) / np.linalg.norm(b - a); w = W[:, [bone[x] for x in h.under(f'upperarm01.{s}')]].sum(1); t = (v - a) @ d / np.linalg.norm(b - a); arm = np.where(w > .5, t, arm)
            ok = (y > hip - .055) & (arm < 1.0) & (y < h.head['neck01'][1] + .035)
        else:
            foot = h.head['foot.L'][1]; arms = W[:, [bone[x] for s in 'LR' for x in h.under(f'clavicle.{s}')]].sum(1); ok = (y < hip + .06) & (y > foot - .0) & (arms < .3)
        keep = [f for f in F if len(f) == 4 and all(ok[i] for i in f)]; used = np.unique(keep); at = {i: k for k, i in enumerate(used)}; F = [tuple(at[i] for i in f) for f in keep]; v, W = v[used], W[used]
        # Each vertex carries its place on the pattern (uv) along with its weights; seams are few and lie under the arm and inside the leg.
        uv = np.zeros((len(h.v), 2)); 
        for f in h.group['helper-tights']:
            for i, t in f: uv[i] = h.vt[t]
        X = np.concatenate([W, uv[used]], 1)
        for _ in range(fine): v, X, F = subdivide(v, X, F)
        W, self.uv = X[:, :-2], X[:, -2:]
        self.kind, self.F, self.W = kind, F, W; self.rim = edge(F, len(v)); n = normals(v, F); out = np.full(len(v), .016 if kind == 'top' else .011)
        armw = W[:, [bone[x] for s in 'LR' for x in h.under(f'upperarm01.{s}')]].sum(1); self.arm = armw > .5
        if kind == 'top': out = out + .006 * armw + .014 * np.clip((hip + .12 - v[:, 1]) / .15, 0, 1) * (1 - armw)
        else: out = out + .018 * np.clip((h.head['lowerleg01.L'][1] - v[:, 1]) / .4, 0, 1)
        v = v + n * out[:, None]
        for loop in loops(F, len(v)):      # cut the hems straight
            c = v[loop].mean(0); d = np.linalg.svd(v[loop] - c)[2][2]; v[loop] -= np.outer((v[loop] - c) @ d, d)
        v = relax(v, F, 14 * fine, self.rim); self.v = v; self.n = len(v)
    def pose(self, h):
        G = np.stack([h.G[b] for b in h.names]); T = np.stack([h.T[b] for b in h.names]); return np.einsum('nb,bij,nj->ni', self.W, G, self.v) + self.W @ T
B = lambda v: np.stack([v[:, 0], -v[:, 2], v[:, 1]], 1); U = lambda v: np.stack([v[:, 0], v[:, 2], -v[:, 1]], 1)
def put(name, v, F, faces=None):
    me = bpy.data.meshes.new(name); me.from_pydata(B(v).tolist(), [], [list(map(int, f)) for f in F]); o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o); return o
def keys(o, shapes, every):
    o.shape_key_add(name='0')
    for i, v in enumerate(shapes[1:], 1):
        k = o.shape_key_add(name=str(i)); k.data.foreach_set('co', B(v).astype(np.float32).ravel()); k.value = 0
        for f, x in (((i - 1) * every + 1, 0), (i * every + 1, 1), ((i + 1) * every + 1, 0 if i < len(shapes) - 1 else 1)): k.value = x; k.keyframe_insert('value', frame=f)
        for fc in o.data.shape_keys.animation_data.action.layers[0].strips[0].channelbags[0].fcurves:
            for q in fc.keyframe_points: q.interpolation = 'LINEAR'
def simulate(cloth, steps, body, Fbody, extra=(), every=3, settle=22, pins=None, stiff=1.0):
    """steps: the garment's posed rest shape at each stage; body the same for the skin. extra: things to rest on (seat): (v, F)."""
    bpy.ops.wm.read_factory_settings(use_empty=True); s = bpy.context.scene; s.gravity = (0, 0, -9.81); s.render.fps = 60
    c = put('body', body[0], Fbody); keys(c, body, every); m = c.modifiers.new('hit', 'COLLISION'); c.collision.thickness_outer = .004; c.collision.thickness_inner = .02; c.collision.cloth_friction = 12
    for i, (v, F) in enumerate(extra): e = put(f'x{i}', v, F); e.modifiers.new('hit', 'COLLISION'); e.collision.thickness_outer = .004
    o = put('cloth', steps[0], cloth.F); keys(o, steps, every); g = o.vertex_groups.new(name='pin'); p = cloth.rim if pins is None else pins
    for w in np.unique(np.round(p.astype(float), 2)):
        if w > 0: g.add([int(i) for i in np.where(np.abs(p - w) < .006)[0]], float(w), 'REPLACE')
    m = o.modifiers.new('cloth', 'CLOTH'); q = m.settings; q.quality = 7; q.mass = .35; q.tension_stiffness = q.compression_stiffness = 22 * stiff; q.shear_stiffness = 8 * stiff; q.bending_stiffness = 1.1 * stiff; q.tension_damping = q.compression_damping = 12; q.air_damping = 3; q.vertex_group_mass = 'pin'; q.pin_stiffness = 1.5
    k = m.collision_settings; k.collision_quality = 3; k.distance_min = .004; k.use_self_collision = False; end = (len(steps) - 1) * every + settle; m.point_cache.frame_end = end; s.frame_end = end
    for f in range(1, end + 1): s.frame_set(f)
    e = o.evaluated_get(bpy.context.evaluated_depsgraph_get()); a = np.empty(len(e.data.vertices) * 3, np.float32); e.data.vertices.foreach_get('co', a); return U(a.reshape(-1, 3).astype(float))

"""How a rider sits and moves. Worked out here where it can be looked at; Scripts/Rider.cs is the same sums in the game.
   python3 -W ignore ride.py out.jpg arjun bike_nightjar [state ...]        states: rest cruise tuck left right brake lift"""
import sys, json, os, numpy as np; from hero import *
def turn(x=0, y=0, z=0):
    """Unity's Euler: z, then x, then y."""
    x, y, z = np.radians([x, y, z]); c, s = np.cos, np.sin; X = np.array([[1, 0, 0], [0, c(x), -s(x)], [0, s(x), c(x)]]); Y = np.array([[c(y), 0, s(y)], [0, 1, 0], [-s(y), 0, c(y)]]); Z = np.array([[c(z), -s(z), 0], [s(z), c(z), 0], [0, 0, 1]]); return Y @ X @ Z
def look(f, u): f = unit(f); r = unit(np.cross(u, f)); return np.stack([r, np.cross(f, r), f], 1)
def between(a0, b0, a1, b1): return look(a1, b1) @ look(a0, b0).T       # carries direction a0 (with b0 beside it) onto a1 (with b1 beside it)
def two(a, c, l1, l2, pole):
    """The middle joint of a limb from a to c that bends towards pole. Also gives back where the end really gets to."""
    d = c - a; far = min(np.linalg.norm(d), (l1 + l2) * .997); d = unit(d); pole = unit(pole - d * (pole @ d)); x = (l1 * l1 + far * far - l2 * l2) / (2 * l1 * far); return a + d * l1 * x + pole * l1 * np.sqrt(max(0, 1 - x * x)), a + d * far, pole
STYLE = dict(tuck=(46, 1.0, -.05), half=(30, 1.0, -.03), sit=(10, .6, .0), low=(8, .4, .06))       # lean of the back at a cruise, how far he can lie down, how far back he sits
def pose(J, bike, tuck=0., brake=0., hang=0., bank=0., rise=0., steer=0.):
    """tuck, brake 0..1, hang -1..1 (+ right), bank degrees as the bike has it, rise metres off the seat, steer degrees. Returns bone -> (place, turn)."""
    g0, g1 = (np.array(g, float) * bike['scale'] for g in bike['grip']); peg = np.array(bike['peg']) * bike['scale']; seat = np.array(bike['seat']) * bike['scale']; lean, deep, back = STYLE[bike['style']]; a = abs(hang); P, R = {}, {}
    down = tuck * deep; pitch = lean + (62 - lean) * max(down, .30 * a * deep) - 16 * brake; R['Hips'] = turn(pitch * .50, hang * 9, -hang * 7); P['Hips'] = np.array([hang * .125, seat[0] + .115 + rise - .018 * a, seat[1] + back - .05 * down + .06 * brake + .03 * a + rise * .25])
    R['Spine'] = turn(pitch * .72, hang * 7, -hang * 11); R['Chest'] = turn(pitch * .95, hang * 5, -hang * 15)
    for b, p in (('Spine', 'Hips'), ('Chest', 'Spine')): P[b] = P[p] + R[p] @ (J[b] - J[p])
    hold = {}; level = -bank * .62
    for s, k in (('_L', -1), ('_R', 1)):
        M = np.array([k, 1, 1]); bar = (g0 * .45 + g1 * .55) * M; along = (g0 - g1) * M; pin = np.array([0, bar[1], .30]); Q = turn(0, steer * .8, 0); hold[s] = (pin + Q @ (bar - pin), unit(Q @ along))
    def arms():
        short = 0
        for s, k in (('_L', -1), ('_R', 1)):
            bar, along = hold[s]; P['Shoulder' + s] = P['Chest'] + R['Chest'] @ (J['Shoulder' + s] - J['Chest']); free = R['Chest'] @ (J['Upper' + s] - J['Shoulder' + s]); to = unit(bar - P['Shoulder' + s] - free); want = unit(unit(free) + .32 * to); R['Shoulder' + s] = between(free, R['Chest'] @ [0, 0, 1], want, R['Chest'] @ [0, 0, 1]) @ R['Chest']; A = P['Upper' + s] = P['Shoulder' + s] + np.linalg.norm(free) * want
            arm0 = unit(J['Fist' + s] - J['Hand' + s]); thumb0 = unit(np.array([0, 0, 1.]) - arm0 * arm0[2]); f = bar - (A + [k * .10, -.16, -.02]); f = unit(f - along * (f @ along)); H = between(arm0, thumb0, f, along); wrist = bar - H @ (J['Fist' + s] - J['Hand' + s]); l1, l2 = np.linalg.norm(J['Fore' + s] - J['Upper' + s]), np.linalg.norm(J['Hand' + s] - J['Fore' + s]); inside = max(0, hang * k)
            e, w, pole = two(A, wrist, l1, l2, np.array([k * (.85 + .5 * inside + .25 * down), -.75 + .25 * down, -.35])); short = max(short, np.linalg.norm(wrist - w)); u0 = unit(J['Fore' + s] - J['Upper' + s]); f0 = unit(J['Hand' + s] - J['Fore' + s]); back0 = np.array([0, 0, -1.])
            R['Upper' + s] = between(u0, back0, e - A, pole); F = between(f0, back0, w - e, pole); P['Fore' + s] = e; line = unit(w - e); q = H @ F.T; t = np.degrees(np.arctan2((q - q.T)[[2, 0, 1], [1, 2, 0]] @ line * .5, (np.trace(q) - 1) / 2)); t = np.clip(t, -110, 110)
            def spin(d): d = np.radians(d); K = np.array([[0, -line[2], line[1]], [line[2], 0, -line[0]], [-line[1], line[0], 0]]); return np.eye(3) + np.sin(d) * K + (1 - np.cos(d)) * K @ K
            R['Fore' + s] = spin(t * .25) @ F; R['Twist' + s] = spin(t * .7) @ F; P['Twist' + s] = e + line * np.linalg.norm(J['Twist' + s] - J['Fore' + s]); P['Hand' + s] = w; R['Hand' + s] = H
        return short
    for _ in range(5):          # a bar out of reach brings the shoulders down to it
        short = arms()
        if short < .004: break
        pitch += min(12, short * 95); P['Hips'][2] += short * .25; R['Hips'] = turn(pitch * .50, hang * 9, -hang * 7); R['Spine'] = turn(pitch * .72, hang * 7, -hang * 11); R['Chest'] = turn(pitch * .95, hang * 5, -hang * 15)
        for b, p in (('Spine', 'Hips'), ('Chest', 'Spine')): P[b] = P[p] + R[p] @ (J[b] - J[p])
    R['Head'] = turn(min(pitch * .28, 16) + 4 * brake, hang * 20 + steer * .5, level * 1.); R['Neck'] = turn(pitch * .66, hang * 11, (-hang * 15 + level) / 2)
    for b, p in (('Neck', 'Chest'), ('Head', 'Neck')): P[b] = P[p] + R[p] @ (J[b] - J[p])
    for s, k in (('_L', -1), ('_R', 1)):
        A = P['Thigh' + s] = P['Hips'] + R['Hips'] @ (J['Thigh' + s] - J['Hips']); inside, outside = max(0, hang * k), max(0, -hang * k); low = bike['style'] == 'low'; foot = np.array([k * (.205 if not low else .24), peg[0], peg[1]]); toe0 = unit((J['Toe' + s] - J['Foot' + s]) * [1, 0, 1]); ball = J['Toe' + s] * [1, 0, 1] + [0, .012, -.035]
        toe = turn((-8 if low else 24) + 8 * inside, k * (8 + 20 * inside), 0) @ [0, 0, 1]; F = between(toe0, [0, 1, 0], toe, turn(0, 0, -k * 10 * inside) @ [0, 1, 0]); ankle = foot + [0, .012, 0] + F @ (J['Foot' + s] - ball); l1, l2 = np.linalg.norm(J['Shin' + s] - J['Thigh' + s]), np.linalg.norm(J['Foot' + s] - J['Shin' + s])
        kn, an, pole = two(A, ankle, l1, l2, np.array([k * (.30 + 1.35 * inside - .10 * outside), .55 - .75 * inside, 1.])); front = np.array([0, 0, 1.]); R['Thigh' + s] = between(J['Shin' + s] - J['Thigh' + s], front, kn - A, pole); P['Shin' + s] = kn; R['Shin' + s] = between(J['Foot' + s] - J['Shin' + s], front, an - kn, pole); P['Foot' + s] = an; R['Foot' + s] = F
    return {b: (P[b], R[b]) for b in BONES}
def wear(v, n, W, J, at):
    G = np.stack([at[b][1] for b in BONES]); T = np.stack([at[b][0] - at[b][1] @ J[b] for b in BONES]); V = np.einsum('nb,bij,nj->ni', W, G, v) + W @ T; N = np.einsum('nb,bij,nj->ni', W, G, n); return V, N / np.linalg.norm(N, axis=1, keepdims=True)
STATES = dict(rest=dict(), cruise=dict(tuck=.25), tuck=dict(tuck=1), right=dict(tuck=.3, hang=1, bank=-46), left=dict(tuck=.3, hang=-1, bank=46), brake=dict(brake=1), lift=dict(tuck=.3, rise=.12))
if __name__ == '__main__':
    import bpy, math; from mathutils import Vector, Matrix; out, who, bike = sys.argv[1:4]; states = sys.argv[4:] or ['cruise', 'tuck', 'right', 'brake']; sys.argv = sys.argv[:1]; sys.path.insert(0, HERE + '/../meshy')
    d = open(f'{RES}/Models/hero_{who}.bytes', 'rb').read(); c = d.index(b'\n'); h = json.loads(d[:c]); at = c + 1; J = {b['name']: np.array(b['at']) for b in h['bones']}; vs, ns, us, ts, ws, mi = [], [], [], [], [], []; k0 = 0; B = json.load(open(HERE + '/bikes.json'))[bike]; im = f'{RES}/Textures/hero_{who}.png'
    for p in h['parts']:
        k, i = p['verts'], p['indices']; q = np.frombuffer(d, '<f4', k * 10, at).reshape(k, 10); at += k * 40; T = np.frombuffer(d, '<i4', i, at).reshape(-1, 3); at += i * 4; w = np.frombuffer(d, '<f4', k * 8, at).reshape(k, 8); at += k * 32; w2 = np.zeros((k, len(BONES))); [np.add.at(w2, (np.arange(k), w[:, x].astype(int)), w[:, 4 + x]) for x in range(4)]; vs.append(q[:, :3]); ns.append(q[:, 3:6]); us.append(q[:, 6:8]); ts.append(T + k0); ws.append(w2); mi += [p['subs'][0]] * len(T); k0 += k
    v, n, uv, t, W = map(np.concatenate, (vs, ns, us, ts, ws))
    RESM = RES + '/Models'
    def read(name):
        d = open(f'{RESM}/{name}.bytes', 'rb').read(); c = d.index(b'\n'); h = json.loads(d[:c]); at = c + 1
        for p in h['parts']:
            k, i = p['verts'], p['indices']; q = np.frombuffer(d, '<f4', k * 10, at).reshape(k, 10); at += k * 40; T = np.frombuffer(d, '<i4', i, at).reshape(-1, 3)[:, [0, 2, 1]]; at += i * 4; m = np.repeat([h['materials'][x]['name'] for x in p['subs'][::2]], np.array(p['subs'][1::2]) // 3); yield p['name'], q[:, :3] + np.array(p['pivot']), q[:, 3:6], T, m, {x['name']: x for x in h['materials']}
    bpy.ops.wm.read_factory_settings(use_empty=True); s = bpy.context.scene; mats = {}; g = lambda p: np.stack([p[:, 0], -p[:, 2], p[:, 1]], 1)
    def mat(k):
        if k['name'] in mats: return mats[k['name']]
        m = bpy.data.materials.new(k['name']); m.use_nodes = True; b = m.node_tree.nodes['Principled BSDF']; b.inputs['Base Color'].default_value = (.07, .01, .30, 1) if k['name'] == 'VehiclePaint' else tuple(k['color']); b.inputs['Metallic'].default_value = k['metal']; b.inputs['Roughness'].default_value = k['rough']; mats[k['name']] = m; return m
    lean = bpy.data.objects.new('lean', None); s.collection.objects.link(lean)
    for nm in (bike, 'kit_' + bike):
        for name, V, N, T, m, K in read(nm):
            if nm[0] == 'k' and name not in ('exh_stock', 'fender_stock'): continue
            ok = (T[:, 0] != T[:, 1]) & (T[:, 1] != T[:, 2]) & (T[:, 0] != T[:, 2]); u1 = np.unique(np.sort(T, 1), axis=0, return_index=True)[1]; k1 = np.zeros(len(T), bool); k1[u1] = True; T, m = T[ok & k1], m[ok & k1]; me = bpy.data.meshes.new(name); me.from_pydata(g(V).tolist(), [], T.tolist()); u = list(dict.fromkeys(m)); [me.materials.append(mat(K[x])) for x in u]; me.polygons.foreach_set('material_index', [u.index(x) for x in m]); me.polygons.foreach_set('use_smooth', [True] * len(T)); o = bpy.data.objects.new(name, me); s.collection.objects.link(o); o.parent = lean
    me = bpy.data.meshes.new('man'); me.from_pydata(g(v).tolist(), [], t[:, [0, 2, 1]].tolist()); l = me.uv_layers.new(name='uv'); l.data.foreach_set('uv', uv[t[:, [0, 2, 1]].ravel()].ravel()); m = bpy.data.materials.new('man'); m.use_nodes = True; x = m.node_tree.nodes.new('ShaderNodeTexImage'); x.image = bpy.data.images.load(im); x.image.alpha_mode = 'CHANNEL_PACKED'; b = m.node_tree.nodes['Principled BSDF']; m.node_tree.links.new(x.outputs[0], b.inputs['Base Color']); b.inputs['Roughness'].default_value = .55; me.materials.append(m); me.materials.append(mat(dict(name='lid', color=[.07, .012, .30, 1], metal=0, rough=.2))); me.materials.append(mat(dict(name='vis', color=[.01, .01, .012, 1], metal=0, rough=.05))); me.polygons.foreach_set('material_index', mi); me.polygons.foreach_set('use_smooth', [True] * len(t)); man = bpy.data.objects.new('man', me); s.collection.objects.link(man); man.parent = lean
    bpy.ops.mesh.primitive_plane_add(size=40); w = bpy.data.worlds.new('w'); s.world = w; w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (.62, .65, .72, 1); w.node_tree.nodes['Background'].inputs[1].default_value = .8
    def area(at, sz, pw): l = bpy.data.lights.new('L', 'AREA'); l.shape = 'RECTANGLE'; l.size, l.size_y = sz; l.energy = pw; o = bpy.data.objects.new('L', l); s.collection.objects.link(o); o.location = at; o.rotation_euler = (Vector((0, 0, .6)) - Vector(at)).to_track_quat('-Z', 'Y').to_euler()
    area((-3, -2, 3.2), (1, 4), 260); area((3, 1, 2.5), (1, 4), 200); area((0, 0, 4), (2, 3), 130); c = bpy.data.objects.new('c', bpy.data.cameras.new('c')); s.collection.objects.link(c); s.camera = c; c.data.lens = 70; s.render.engine = 'CYCLES'; s.cycles.samples = 8; s.cycles.use_denoising = True; s.render.resolution_x, s.render.resolution_y = 720, 640; views = [(1, -.55, .12), (.05, -1, .10)] + ([(-.35, 1, .25)] if len(states) < 4 else []); O = Image.new('RGB', (720 * len(states), 640 * len(views)))
    for i, st in enumerate(states):
        q = STATES[st]; at = pose(J, B, **q); V, N = wear(v, n, W, J, at); me.vertices.foreach_set('co', g(V).ravel()); me.update(); lean.rotation_euler = (0, math.radians(-q.get('bank', 0)), 0)
        print(st, 'hands', np.linalg.norm(at['Hand_R'][0] + at['Hand_R'][1] @ (J['Fist_R'] - J['Hand_R']) - (np.array(B['grip'][0]) * .45 + np.array(B['grip'][1]) * .55) * B['scale']).round(3), np.linalg.norm(at['Hand_L'][0] + at['Hand_L'][1] @ (J['Fist_L'] - J['Hand_L']) - (np.array(B['grip'][0]) * .45 + np.array(B['grip'][1]) * .55) * B['scale'] * [-1, 1, 1]).round(3), 'eyes', (at['Head'][0] + at['Head'][1] @ [0, .09, .09]).round(3))
        for r, d in enumerate(views): d = Vector(d).normalized(); c.location = Vector((0, 0, .78)) + d * 5.3; c.rotation_euler = (-d).to_track_quat('-Z', 'Y').to_euler(); s.render.filepath = TMP + '/s.png'; bpy.ops.render.render(write_still=True); O.paste(Image.open(TMP + '/s.png').convert('RGB'), (720 * i, 640 * r))
    O.save(out, quality=90)

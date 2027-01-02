"""python3 bikeshow.py out.jpg bike_nightjar [paint=r,g,b] [rider]   a studio look at a bike as the game has it"""
import sys, math; from car import *; from mathutils import Vector; from PIL import Image
out, id_ = sys.argv[1:3]; paint = next((tuple(map(float, a[6:].split(','))) for a in sys.argv if a.startswith('paint=')), (.13, .02, .40)); big = 'close' in sys.argv
def read(name):
    d = open(RES / f'Models/{name}.bytes', 'rb').read(); c = d.index(b'\n'); h = json.loads(d[:c]); at = c + 1
    for p in h['parts']:
        n, i = p['verts'], p['indices']; q = np.frombuffer(d, '<f4', n * 10, at).reshape(n, 10); at += n * 40; t = np.frombuffer(d, '<i4', i, at).reshape(-1, 3)[:, [0, 2, 1]]; at += i * 4; m = np.repeat([h['materials'][k]['name'] for k in p['subs'][::2]], V(p['subs'][1::2]) // 3); yield p['name'], q[:, :3] + V(p['pivot']), q[:, 3:6], t, m, {k['name']: k for k in h['materials']}
bpy.ops.wm.read_factory_settings(use_empty=True); s = bpy.context.scene; mats = {}
def mat(k):
    if k['name'] in mats: return mats[k['name']]
    m = bpy.data.materials.new(k['name']); m.use_nodes = True; b = m.node_tree.nodes['Principled BSDF']; c = (*paint, 1) if k['name'] == 'VehiclePaint' else tuple(k['color']); b.inputs['Base Color'].default_value = c; b.inputs['Metallic'].default_value = k['metal']; b.inputs['Roughness'].default_value = k['rough']
    if k['name'] in ('VehiclePaint', 'Paint_Second'): b.inputs['Coat Weight'].default_value = 1; b.inputs['Coat Roughness'].default_value = .05
    if k['name'] == 'Lamp_Head': b.inputs['Emission Color'].default_value = (1, 1, 1, 1); b.inputs['Emission Strength'].default_value = 3
    if k['name'] == 'Lamp_Tail': b.inputs['Emission Color'].default_value = (1, .02, .02, 1); b.inputs['Emission Strength'].default_value = 2
    mats[k['name']] = m; return m
for nm in [id_] + (['rider_' + id_] if 'rider' in sys.argv else []) + [a for a in sys.argv if a.startswith('kit_')]:
    for name, v, n, t, m, K_ in read(nm):
        if nm.startswith('kit_') and name not in sys.argv: continue
        ok = (t[:, 0] != t[:, 1]) & (t[:, 1] != t[:, 2]) & (t[:, 0] != t[:, 2]); _, u1 = np.unique(np.sort(t, 1), axis=0, return_index=True); k1 = np.zeros(len(t), bool); k1[u1] = True; t, m = t[ok & k1], m[ok & k1]; own = np.unique(t, return_inverse=True); v, n, t = v[own[0]], n[own[0]], own[1].reshape(-1, 3); n = np.where(np.linalg.norm(n, axis=1, keepdims=True) > .5, n, (0, 1, 0))
        g = lambda p: np.stack([p[:, 0], -p[:, 2], p[:, 1]], 1); me = bpy.data.meshes.new(name); me.from_pydata(g(v).tolist(), [], t.tolist()); u = list(dict.fromkeys(m)); [me.materials.append(mat(K_[k])) for k in u]; me.polygons.foreach_set('material_index', [u.index(k) for k in m]); me.polygons.foreach_set('use_smooth', [True] * len(t)); (None if nm.startswith('rider') else me.normals_split_custom_set_from_vertices(g(n).tolist())); s.collection.objects.link(bpy.data.objects.new(name, me))
bpy.ops.mesh.primitive_plane_add(size=40); pl = bpy.context.object; m = bpy.data.materials.new('f'); m.use_nodes = True; m.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = (.35, .35, .37, 1); m.node_tree.nodes['Principled BSDF'].inputs['Roughness'].default_value = .5; pl.data.materials.append(m)
w = bpy.data.worlds.new('w'); s.world = w; w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (.55, .57, .62, 1); w.node_tree.nodes['Background'].inputs[1].default_value = .7
def area(at, sz, pw): l = bpy.data.lights.new('L', 'AREA'); l.shape = 'RECTANGLE'; l.size, l.size_y = sz; l.energy = pw; o = bpy.data.objects.new('L', l); s.collection.objects.link(o); o.location = at; o.rotation_euler = (Vector((0, 0, .6)) - Vector(at)).to_track_quat('-Z', 'Y').to_euler()
area((-3, -2, 3.2), (1, 4), 220); area((3, 1, 2.5), (1, 4), 160); area((0, 0, 4), (2, 3), 120); c = bpy.data.objects.new('c', bpy.data.cameras.new('c')); s.collection.objects.link(c); s.camera = c; c.data.lens = 70; s.render.engine = 'CYCLES'; s.cycles.samples = 28; s.cycles.use_denoising = True; s.render.resolution_x, s.render.resolution_y = 1000, 680; s.view_settings.view_transform = 'AgX'; ims = []
hi = .82 if 'rider' in sys.argv else .55; far = 5.2 if 'rider' in sys.argv else 4.4
for d in ((-1, -1, .22), (1, 1, .28), (-1, 0, .02), (1, -.55, .15)): d = Vector(d).normalized(); at = Vector((0, 0, hi)) + d * far; c.location = at; c.rotation_euler = (-d).to_track_quat('-Z', 'Y').to_euler(); s.render.filepath = '/tmp/bikes/s.png'; bpy.ops.render.render(write_still=True); ims.append(Image.open('/tmp/bikes/s.png').convert('RGB'))
o = Image.new('RGB', (2000, 1360)); [o.paste(q, ((i % 2) * 1000, i // 2 * 680)) for i, q in enumerate(ims)]; o.save(out, quality=92)

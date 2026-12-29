"""The twelve driveable cars for the Unity game: clean paint, black-lined intakes with vanes in them, no race numbers.
   python3 tools/unity/rebuild_cars.py [car_apex_gp ...]"""
import sys; from pathlib import Path
HERE = Path(__file__).resolve().parent; ARGS, sys.argv = sys.argv[1:], sys.argv[:1]; sys.path[:0] = [str(HERE), str(HERE.parent / 'blender'), str(HERE / 'people')]
import bpy, numpy as np; from mathutils import Vector; from PIL import Image; import build_race_cars as cars, build_more_cars as more, build_traffic as T, export_models as ex, parts; from build_cabins import SPEC
V = np.array; cars.CLEAN = True; cars.SHEETS = Path('/tmp/tv/sheets'); T.COL.update({'Aero_Carbon': ((.012, .013, .015), .55, .2)})
def vanes(s, f):
    """What an intake really has in it: a dark duct, slats across the mouth and a rim."""
    k = T.Kit()
    for c, h, r, lean in s['cuts']:
        if abs(c[2]) > s['length'] / 2 - .45: continue
        y0, y1 = c[1] - h[1] + .02, c[1] + h[1] - .02; n = max(2, int((y1 - y0) / .062))
        for y in np.linspace(y0, y1, n + 2)[1:-1]:
            z0, z1 = c[2] - h[2] + lean * (y - c[1]) + .012, c[2] + h[2] + lean * (y - c[1]) - .012; zs = np.linspace(z0, z1, 7); xs = V([float(f.half(V(z))) - .050 for z in zs])
            for m in (1, -1):
                import bmesh; bm = bmesh.new(); A = [bm.verts.new(cars.to_blender((m * x, y + .010, z))) for x, z in zip(xs, zs)] + [bm.verts.new(cars.to_blender((m * (x - .07), y - .004, z))) for x, z in zip(xs[::-1], zs[::-1])]; B = [bm.verts.new((v.co.x, v.co.y, v.co.z - .008)) for v in A]; bm.faces.new(A); bm.faces.new(B[::-1]); q = len(A); [bm.faces.new((A[i], B[i], B[(i + 1) % q], A[(i + 1) % q])) for i in range(q)]; k.keep(bm, 'Aero_Carbon', .002, 1)
    return k
def build(name):
    s = SPEC[name]; gp = name in cars.CARS; donor = name if gp else s['donor']; bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.gltf(filepath=str(cars.MODELS / f'{donor}.glb')); root = next(o for o in bpy.data.objects if o.parent is None and o.type in ('EMPTY', 'MESH')); pivots = [o for o in bpy.data.objects if o.name.startswith('WheelPivot_')]; keep = {root, *pivots, *(o for o in bpy.data.objects if o.parent in pivots)}
    for o in [o for o in bpy.data.objects if o not in keep]: bpy.data.objects.remove(o)
    if not gp:
        for o in pivots: at = o.matrix_world.translation; o.scale = o.scale * (s['radius'] / cars.CARS[donor]['radius']); o.location = root.matrix_world.inverted() @ Vector((s['track'] * (1 if at.x > 0 else -1), s['wheelbase'] / 2 * (1 if at.y > 0 else -1), s['radius']))
    f = cars.Body(s); sheet = cars.paint_sheet(name, s, f); nodes = [cars.body_mesh('Body', s, f, sheet), cars.dress(name, s, f)]; k = vanes(s, f)
    if k.l: nodes.append(k.join('Vanes'))
    for o in nodes: o.parent = root; o.matrix_parent_inverse = root.matrix_world.inverted()
    out = f'/tmp/tv/glb/{name}.glb'; bpy.ops.export_scene.gltf(filepath=out, export_format='GLB', export_yup=True, export_apply=False); ex.export(out, name)
    for t in (name, name + '_glow'): size = Image.open(T.RES / f'Textures/{t}.png').size; Image.open(cars.SHEETS / f'{t}.png').resize(size, Image.LANCZOS).save(T.RES / f'Textures/{t}.png')
for n in ARGS or SPEC: build(n)

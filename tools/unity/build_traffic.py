"""Everyday vehicles: cars sculpted like the hero cars but plain, on ordinary wheels; a city bus and a box truck built panel by panel;
and motorbikes with someone on them, thinned from the player's own.
   python3 tools/unity/build_traffic.py [traffic_sedan ... traffic_bus traffic_bike_magpie ...] [--look]"""
import sys, math, json; from pathlib import Path
HERE = Path(__file__).resolve().parent; ROOT = HERE.parents[1]; sys.path[:0] = [str(HERE), str(HERE.parent / 'blender')]
import bpy, bmesh, numpy as np; from mathutils import Matrix, Vector; from PIL import Image
import build_race_cars as cars; import export_models as ex
from build_race_cars import surface, to_blender
RES = ROOT / 'UnityGame/Assets/Game/Resources'; cars.SHEETS = Path('/tmp/tv/sheets'); V = np.array
COL = {'VehiclePaint': ((.7, .7, .7), .3, .3), 'Glass': ((.012, .016, .02), .04, .55), 'Trim_Black': ((.014, .014, .015), .62, 0), 'Grey_Plastic': ((.075, .078, .082), .6, 0), 'Box_White': ((.74, .75, .75), .42, 0), 'Chrome': ((.72, .72, .74), .16, 1),
       'Lamp_Head': ((.95, .95, .92), .1, 0), 'Lamp_Tail': ((.55, .012, .008), .25, 0), 'Amber': ((.85, .30, .02), .3, 0), 'Plate': ((.85, .84, .78), .5, 0), 'Tyre_Rubber': ((.018, .018, .019), .88, 0), 'Wheel_Alloy': ((.42, .43, .45), .35, .85), 'Wheel_Cover': ((.40, .41, .43), .4, .5),
       'Wheel_Dark': ((.02, .02, .022), .6, .3), 'Sign_Lit': ((1, .52, .08), .5, 0), 'Aero_Carbon': ((.012, .013, .015), .7, 0), 'Steel': ((.33, .34, .35), .42, .8), 'Ink': ((.05, .055, .075), .5, 0), 'Pink': ((.82, .05, .22), .45, 0)}
def mat(n): c, r, m = COL[n]; return surface(n, c, r, m)
class Kit:
    """Car axes: +X left, +Y up, +Z forward."""
    def __init__(self): self.l = []
    def keep(self, bm, m, bevel=0., seg=2, angle=.6):
        me = bpy.data.meshes.new('p'); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.to_mesh(me); bm.free(); me.materials.append(mat(m)); o = bpy.data.objects.new('p', me); bpy.context.scene.collection.objects.link(o)
        for f in me.polygons: f.use_smooth = True
        if bevel: q = o.modifiers.new('b', 'BEVEL'); q.width = bevel; q.segments = seg; q.limit_method = 'ANGLE'; q.angle_limit = .5; q.harden_normals = False; q.use_clamp_overlap = True
        w = o.modifiers.new('s', 'EDGE_SPLIT'); w.split_angle = angle if not bevel else .9
        if bevel: w = o.modifiers.new('w', 'WEIGHTED_NORMAL'); w.keep_sharp = True
        e = bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get())); o.modifiers.clear(); o.data = e; self.l.append(o); return o
    def prism(self, pts, x0, x1, m, bevel=0., seg=2):
        """A side view [(z, y)] pushed across from x0 to x1."""
        bm = bmesh.new(); a, b = ([bm.verts.new(to_blender((x, y, z))) for z, y in pts] for x in (x0, x1)); bm.faces.new(a); bm.faces.new(b[::-1]); n = len(pts)
        for i in range(n): bm.faces.new((a[i], b[i], b[(i + 1) % n], a[(i + 1) % n]))
        return self.keep(bm, m, bevel, seg)
    def box(self, lo, hi, m, bevel=0., seg=2, both=False):
        for s in ((1, -1) if both else (1,)): x = sorted((lo[0] * s, hi[0] * s)); self.prism([(lo[2], lo[1]), (hi[2], lo[1]), (hi[2], hi[1]), (lo[2], hi[1])], x[0], x[1], m, bevel, seg)
    def lathe(self, prof, at, m, seg=28, axis='x', flip=1, cap=True, arc=None):
        arc = not cap if arc is None else arc
        """[(along, radius)] turned about an axis through `at`."""
        bm = bmesh.new(); rings = []
        for t, r in prof:
            ring = []
            for i in range(seg):
                a = 2 * math.pi * i / seg if not arc else -.12 + (math.pi + .24) * i / (seg - 1); c, s = r * math.cos(a), r * math.sin(a); p = {'x': (t * flip, s, c), 'y': (c, t, s), 'z': (c, s, t * flip)}[axis]; ring.append(bm.verts.new(to_blender((at[0] + p[0], at[1] + p[1], at[2] + p[2]))))
            rings.append(ring)
        for a, b in zip(rings[:-1], rings[1:]):
            for i in range(seg if not arc else seg - 1): bm.faces.new((a[i], a[(i + 1) % seg], b[(i + 1) % seg], b[i]))
        if cap: [bm.faces.new(r) for r in (rings[0], rings[-1])]
        return self.keep(bm, m, 0, angle=.7)
    def rod(self, a, b, r, m, seg=8):
        a, b = to_blender(a), to_blender(b); d = b - a; bm = bmesh.new(); bmesh.ops.create_cone(bm, cap_ends=True, segments=seg, radius1=r, radius2=r, depth=d.length, matrix=Matrix.Translation((a + b) / 2) @ d.to_track_quat('Z', 'Y').to_matrix().to_4x4()); return self.keep(bm, m, 0, angle=.9)
    def text(self, words, at, high, face, m, font='anton', out=.004):
        """Lettering on a face: left (+x), right (-x), front or rear."""
        c = bpy.data.curves.new('t', 'FONT'); c.body = words; c.align_x = 'CENTER'; c.align_y = 'CENTER'; c.size = high * 1.25; c.resolution_u = 2; c.extrude = out / 2; f = HERE / f'intro/fonts/{font}.ttf'; c.font = bpy.data.fonts.load(str(f), check_existing=True); o = bpy.data.objects.new('t', c); bpy.context.scene.collection.objects.link(o)
        X, N = {'left': ((0, 1, 0), (1, 0, 0)), 'right': ((0, -1, 0), (-1, 0, 0)), 'rear': ((-1, 0, 0), (0, 1, 0)), 'front': ((1, 0, 0), (0, -1, 0))}[face]; R = Matrix((X, (0, 0, 1), N)).transposed().to_4x4(); me = bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get())); bpy.data.objects.remove(o)
        me.transform(Matrix.Translation(to_blender(at)) @ R); me.materials.clear(); me.materials.append(mat(m)); o = bpy.data.objects.new('t', me); bpy.context.scene.collection.objects.link(o); self.l.append(o)
    def join(self, name):
        bpy.ops.object.select_all(action='DESELECT')
        for o in self.l: o.select_set(True)
        bpy.context.view_layer.objects.active = self.l[0]; bpy.ops.object.join(); o = bpy.context.view_layer.objects.active; o.name = name; self.l = []; return o

# ------------------------------------------------------------------ wheels
def wheel(k, kind, r, w, side):
    """Lying along x, outer face to `side`."""
    big = kind == 'truck'; rim = r * (.60 if big else .655); h = w / 2; F = side; O = (0, 0, 0)
    k.lathe([(-h * .72, rim), (-h * .93, rim + .02), (-h, rim + (r - rim) * .5), (-h * .92, r - .030), (-h * .78, r - .007), (-h * .5, r), (-h * .46, r - .007), (-h * .40, r - .007), (-h * .36, r), (-.012, r), (-.008, r - .007), (.008, r - .007), (.012, r), (h * .36, r), (h * .40, r - .007), (h * .46, r - .007), (h * .5, r), (h * .78, r - .007), (h * .92, r - .030), (h, rim + (r - rim) * .5), (h * .93, rim + .02), (h * .72, rim)], O, 'Tyre_Rubber', 36, flip=F)
    if big:
        k.lathe([(h * .80, rim + .012), (h * .86, rim), (h * .78, rim - .03), (-h * .1, rim * .84), (-h * .16, rim * .55), (h * .05, rim * .47), (h * .08, .01)], O, 'Wheel_Cover', 32, flip=F); k.lathe([(-.02, rim * .24), (h * .72, rim * .24), (h * .82, rim * .17), (h * .82, .01)], O, 'Steel', 16, flip=F)
        for i in range(10): a = i * math.pi / 5; k.lathe([(-.02, .018), (h * .20, .018), (h * .24, .010)], (0, math.sin(a) * rim * .38, math.cos(a) * rim * .38), 'Chrome', 6, flip=F)
        for i in range(8): a = (i + .5) * math.pi / 4; k.lathe([(-h * .3, .038), (-h * .075, .038)], (0, math.sin(a) * rim * .69, math.cos(a) * rim * .69), 'Trim_Black', 10, flip=F)
        return
    k.lathe([(-h * .7, rim), (h * .74, rim + .006), (h * .80, rim + .004), (h * .76, rim - .014), (h * .40, rim - .026), (h * .34, .01)], O, 'Wheel_Dark', 32, flip=F); m = 'Wheel_Alloy' if kind == 'alloy' else 'Wheel_Cover'
    k.lathe([(h * .58, rim - .020), (h * .79, rim - .002), (h * .84, rim - .010), (h * .80, rim - .032), (h * .56, rim - .036)], O, m, 32, flip=F); k.lathe([(h * .4, .062), (h * .66, .062), (h * .76, .046), (h * .78, .01)], O, m, 20, flip=F)
    n = {'alloy': 5, 'cover': 9, 'multi': 14}[kind]; m = 'Wheel_Alloy' if kind == 'multi' else m
    for i in range(n):
        for off in ((-.10, .10) if kind == 'alloy' else (0,)):
            a = i * 2 * math.pi / n + off; wide = {'alloy': .015, 'cover': .024, 'multi': .010}[kind]; bm = bmesh.new(); vs = []
            for q, x0, x1, ww in ((.045, h * .40, h * .68, wide * .9), (rim - .022, h * .52, h * .78, wide * 1.15)):
                for x, s in ((x0, -1), (x0, 1), (x1, 1), (x1, -1)): vs.append(bm.verts.new(to_blender((F * x, math.sin(a) * q + math.cos(a) * s * ww, math.cos(a) * q - math.sin(a) * s * ww))))
            for f in ((0, 1, 2, 3), (7, 6, 5, 4), (0, 4, 5, 1), (1, 5, 6, 2), (2, 6, 7, 3), (3, 7, 4, 0)): bm.faces.new([vs[j] for j in f])
            k.keep(bm, m, .004, 1)
def wheels(k, root, kind, r, w, track, axles, dual=False):
    for tag, z in zip(('Front', 'Rear'), axles):
        for s, S in ((1, 'L'), (-1, 'R')):
            wheel(k, kind, r, w, s)
            if dual and tag == 'Rear': n = len(k.l); wheel(k, kind, r, w, s); [setattr(o, 'location', Vector((-s * (w + .03), 0, 0))) for o in k.l[n:]]; bpy.context.view_layer.update()
            o = k.join(f'WheelMesh_Wheel_{tag}_{S}'); p = bpy.data.objects.new(f'WheelPivot_Wheel_{tag}_{S}', None); bpy.context.scene.collection.objects.link(p); p.parent = root; p.location = to_blender((s * track, r, z)); o.parent = p; o.location = (0, 0, 0)

# ------------------------------------------------------------------ cars
CARS = {
    'traffic_sedan': dict(wheel=('cover', .205), wheelbase=2.80, track=.785, radius=.33, length=4.74, width=1.86, tris=9500,
        top=[(-2.37, .97), (-1.85, 1.02), (-1.25, 1.0), (.4, .965), (.95, .945), (1.6, .885), (2.1, .81), (2.37, .72)], shoulder=[(-2.37, .96), (-1.4, 1.005), (0, .95), (1.40, .92), (2.0, .84), (2.37, .73)], half=[(-2.37, .84), (-1.8, .90), (-1.4, .92), (0, .905), (1.4, .92), (1.95, .895), (2.37, .82)],
        roof=[(-1.98, .99), (-1.5, 1.19), (-.95, 1.395), (-.35, 1.455), (.1, 1.44), (.5, 1.30), (1.12, .94)], cabin=[(-1.98, .64), (-1.0, .76), (.2, .78), (1.12, .69)],
        base=.945, tumble=.36, nose=.17, tail=.08, rake=.05, floor=.17, tuck=.045, cuts=[((0, .60, 2.39), (.40, .075, .10), .03, 0), ((0, .33, 2.39), (.52, .055, .10), .03, 0)], vents=[], wing=None, stripe=None, lamps='slant', tail_lamp='blocks', hatch=False),
    'traffic_hatch': dict(wheel=('cover', .19), wheelbase=2.52, track=.755, radius=.31, length=4.0, width=1.78, tris=9000,
        top=[(-2.0, .96), (.5, .97), (1.0, .945), (1.6, .87), (2.0, .77)], shoulder=[(-2.0, .95), (-1.26, .985), (.3, .945), (1.26, .905), (2.0, .775)], half=[(-2.0, .80), (-1.6, .865), (-1.26, .885), (0, .87), (1.26, .885), (1.65, .86), (2.0, .79)],
        roof=[(-1.98, .98), (-1.86, 1.22), (-1.6, 1.43), (-.7, 1.505), (.1, 1.49), (.5, 1.36), (1.18, .94)], cabin=[(-1.98, .69), (-.6, .76), (.4, .755), (1.18, .66)],
        base=.94, tumble=.27, nose=.17, tail=.05, rake=.05, floor=.17, tuck=.04, cuts=[((0, .62, 2.02), (.30, .05, .09), .025, 0), ((0, .36, 2.02), (.46, .075, .09), .03, 0)], vents=[], wing=None, stripe=None, lamps='hatch', tail_lamp='blocks', hatch=True),
    'traffic_estate': dict(wheel=('multi', .21), wheelbase=2.84, track=.79, radius=.335, length=4.80, width=1.87, tris=9500,
        top=[(-2.40, .99), (-1.25, 1.01), (.4, .97), (.95, .945), (1.6, .88), (2.1, .80), (2.40, .71)], shoulder=[(-2.40, .98), (-1.42, 1.01), (0, .955), (1.42, .915), (2.0, .835), (2.40, .72)], half=[(-2.40, .85), (-1.9, .905), (-1.42, .925), (0, .91), (1.42, .925), (1.95, .90), (2.40, .82)],
        roof=[(-2.38, 1.0), (-2.22, 1.22), (-1.95, 1.42), (-1.0, 1.485), (-.3, 1.485), (.15, 1.455), (.55, 1.30), (1.15, .94)], cabin=[(-2.38, .72), (-1.5, .775), (.2, .785), (1.15, .69)],
        base=.95, tumble=.33, nose=.18, tail=.05, rake=.06, floor=.18, tuck=.045, cuts=[((0, .58, 2.42), (.36, .11, .10), .035, 0), ((.66, .34, 2.34), (.15, .06, .12), .03, 0)], vents=[], wing=None, stripe=None, lamps='slant', tail_lamp='strip', hatch=True, rails=True),
    'traffic_suv': dict(wheel=('alloy', .235), wheelbase=2.76, track=.805, radius=.365, length=4.62, width=1.92, tris=9500,
        top=[(-2.31, 1.08), (-1.4, 1.11), (.5, 1.09), (1.05, 1.065), (1.6, 1.01), (2.05, .945), (2.31, .86)], shoulder=[(-2.31, 1.07), (-1.38, 1.12), (0, 1.06), (1.38, 1.035), (2.0, .955), (2.31, .87)], half=[(-2.31, .86), (-1.8, .925), (-1.38, .95), (0, .925), (1.38, .95), (1.9, .925), (2.31, .85)],
        roof=[(-2.29, 1.09), (-2.14, 1.33), (-1.9, 1.56), (-1.2, 1.655), (-.4, 1.68), (.1, 1.655), (.52, 1.50), (1.18, 1.06)], cabin=[(-2.29, .74), (-1.4, .80), (.1, .81), (1.18, .71)],
        base=1.06, tumble=.27, nose=.15, tail=.05, rake=.02, floor=.23, tuck=.04, cuts=[((0, .72, 2.33), (.44, .10, .09), .035, 0), ((0, .42, 2.33), (.60, .06, .09), .03, 0)], vents=[], wing=None, stripe=None, lamps='bar', tail_lamp='blocks', hatch=True, rails=True, clad=True),
    'traffic_pickup': dict(wheel=('alloy', .25), wheelbase=3.20, track=.82, radius=.385, length=5.32, width=1.94, tris=10000,
        top=[(-2.66, 1.13), (-1.0, 1.14), (.7, 1.14), (1.2, 1.12), (1.9, 1.07), (2.4, 1.0), (2.66, .92)], shoulder=[(-2.66, 1.13), (0, 1.13), (1.6, 1.09), (2.3, 1.01), (2.66, .93)], half=[(-2.66, .925), (-1.6, .955), (0, .94), (1.6, .955), (2.25, .935), (2.66, .88)],
        roof=[(-.78, 1.10), (-.66, 1.42), (-.50, 1.68), (-.1, 1.755), (.35, 1.755), (.72, 1.70), (1.05, 1.50), (1.62, 1.10)], cabin=[(-.78, .80), (0, .82), (1.0, .82), (1.62, .74)],
        base=1.10, tumble=.24, nose=.12, tail=.02, rake=.0, floor=.28, tuck=.035, cuts=[((0, .76, 2.67), (.50, .12, .09), .03, 0), ((0, .44, 2.67), (.55, .06, .09), .03, 0)], vents=[], wing=None, stripe=None, lamps='box', tail_lamp='blocks', hatch=False, bed=(-2.56, -.86), clad=True),
    'traffic_van': dict(wheel=('cover', .22), wheelbase=3.2, track=.815, radius=.345, length=5.16, width=1.98, tris=8500,
        top=[(-2.58, 1.18), (1.3, 1.18), (1.7, 1.13), (2.2, 1.01), (2.58, .86)], shoulder=[(-2.58, 1.18), (1.3, 1.15), (1.8, 1.06), (2.58, .86)], half=[(-2.58, .945), (-1.6, .97), (1.6, .965), (2.2, .94), (2.58, .87)],
        roof=[(-2.56, 1.95), (-2.45, 2.10), (.3, 2.14), (.8, 2.06), (1.35, 1.64), (1.98, 1.08)], cabin=[(-2.56, .92), (.5, .925), (1.3, .87), (1.98, .78)],
        base=1.15, tumble=.09, nose=.13, tail=.02, rake=.04, floor=.2, tuck=.03, cuts=[((0, .70, 2.60), (.46, .07, .09), .03, 0), ((0, .44, 2.60), (.55, .07, .09), .03, 0)], vents=[], wing=None, stripe=None, lamps='van', tail_lamp='van', hatch=True, van=True, clad=True),
}
class Body(cars.Body):
    def __call__(self, p):
        d = super().__call__(p); b = self.s.get('bed')
        if b: x, y, z = np.abs(p[..., 0]), p[..., 1], p[..., 2]; d = cars.smax(d, -cars.rbox(x, y, z, (0, 1.35, (b[0] + b[1]) / 2), (.80, .68, (b[1] - b[0]) / 2), .04), .015)
        return d
def car(name):
    s = CARS[name]; bpy.ops.wm.read_factory_settings(use_empty=True); root = bpy.data.objects.new('Vehicle_' + name, None); bpy.context.scene.collection.objects.link(root); f = Body(s); sheet = cars.paint_sheet(name, s, f); L = s['length'] / 2; hw = lambda z: float(f.half(V(z)))
    if s.get('bed'): z0, z1 = s['bed']; sheet.shape('top', [(z0 - .02, 0), (z1 + .02, 0), (z1 + .02, .81), (z0 - .02, .81)], (0, 0, 20), mirror=True); g = [(-.62, 1.20), (.62, 1.20), (.54, 1.64), (-.54, 1.64)]; sheet.shape('rear', g, cars.FRIT); sheet.shape('rear', cars.inset(g, .03), cars.GLASS); [sheet.line('top', [(z0, x), (z1, x)], .012, (0, 0, 40), mirror=True, smooth=False) for x in np.arange(.06, .8, .12)]
    if s.get('clad'):        # bare plastic along the sills and round the arches
        sheet.shape('side', [(-L - .1, 0), (L + .1, 0), (L + .1, s['floor'] + .16), (-L - .1, s['floor'] + .16)], (0, 20, 22))
        for za in f.axles: sheet.dot('side', za, s['radius'], s['radius'] + .115, (0, 20, 22))
        for v in ('front', 'rear'): sheet.shape(v, [(-1.1, 0), (1.1, 0), (1.1, s['floor'] + .17), (-1.1, s['floor'] + .17)], (0, 20, 22))
    sheet.save(name)
    for t, size in ((name, 1024), (name + '_glow', 512)): Image.open(cars.SHEETS / f'{t}.png').resize((size, size), Image.LANCZOS).save(RES / 'Textures' / f'{t}.png')
    node = cars.body_mesh('Body', s, f, sheet); node.parent = root; k = Kit(); ridge = max(y for _, y in s['roof'])
    for m in (1, -1): k.lathe([(-.09, .030), (.05, .030), (.05, .024), (-.03, .022)], (m * .52, s['floor'] + .05, -L + .05), 'Steel', 12, 'z', -1)
    if s.get('rails'):
        z1, z0 = .15, min(z for z, y in s['roof'] if y > ridge - .12) + .1; x = float(f.cabin(V(-.6))) - s['tumble'] * (ridge - s['base']) - .06; pts = np.linspace(z0, z1, 8)
        for m in (1, -1): [k.rod((m * x, float(f.roof(V(a))) - .055 * (x / .7) ** 2 + .035, a), (m * x, float(f.roof(V(b))) - .055 * (x / .7) ** 2 + .035, b), .013, 'Chrome', 6) for a, b in zip(pts[:-1], pts[1:])]; [k.box((x - .012, float(f.roof(V(z))) - .09, z - .04), (x + .012, float(f.roof(V(z))) - .01, z + .04), 'Trim_Black', both=m > 0) for z in (z0, z1)]
    if not s.get('van') and not s.get('bed'): z = (-1.35 if s['hatch'] else -1.05); y = float(f.roof(V(z))); k.prism([(z - .09, y - .02), (z + .10, y - .02), (z - .06, y + .055), (z - .085, y + .055)], -.018, .018, 'Trim_Black', .006)
    if s.get('bed'): z0, z1 = s['bed']; k.box((-.80, .66, z1 - .03), (.80, 1.125, z1 + .01), 'Trim_Black', .006); [k.rod((m * .62, 1.12, z1 - .10), (m * .58, 1.70, z1 + .16), .03, 'Trim_Black', 10) for m in (1, -1)]; k.rod((-.58, 1.70, z1 + .16), (.58, 1.70, z1 + .16), .03, 'Trim_Black', 10); k.box((-.80, .40, -L - .07), (.80, .56, -L + .06), 'Chrome', .02); k.box((-.70, .64, -2.1), (-.10, .98, -1.5), 'Grey_Plastic', .03); k.box((.12, .64, -1.75), (.66, .90, -1.1), 'Steel', .02)
    if s.get('van'):
        for z in (-1.9, -.9, .1): k.box((-.62, 2.12, z - .02), (.62, 2.20, z + .02), 'Trim_Black', .008)
        k.box((.50, 2.18, -2.2), (.54, 2.22, .35), 'Steel', both=True); k.box((-.10, 2.20, -2.3), (-.06, 2.26, .5), 'Steel'); k.box((-.42, 2.20, -2.3), (-.38, 2.26, .5), 'Steel'); [k.rod((-.40, 2.23, z), (-.08, 2.23, z), .012, 'Steel', 6) for z in np.arange(-2.2, .5, .3)]        # a ladder on the roof
    o = k.join(name + '_Trim'); o.parent = root; kind, w = s['wheel']; wheels(k, root, kind, s['radius'], w, s['track'], f.axles); return root

# ------------------------------------------------------------------ the bus
def lamps(k, L, x, y, w=.26, h=.13, tail=(.98, .30, .16)):
    for m in (1, -1): c = m * x; k.box((c - w / 2 - .02, y - h / 2 - .02, L - .05), (c + w / 2 + .02, y + h / 2 + .02, L + .012), 'Trim_Black', .015); k.box((c - w / 2, y - h / 2, L), (c + w / 2, y + h / 2, L + .024), 'Glass', .012); [k.lathe([(0, .044), (.035, .044), (.042, .01)], (c + q * w * .24, y, L - .005), 'Lamp_Head', 14, 'z') for q in (-1, 1)]
def bus(name):
    bpy.ops.wm.read_factory_settings(use_empty=True); root = bpy.data.objects.new('Vehicle_' + name, None); bpy.context.scene.collection.objects.link(root); k = Kit(); L, W, H, fl = 5.45, 1.25, 3.02, .32; ax = (2.75, -2.85); r = .485
    # Lower sides between the wheels, then the waist, pillars and roof, so the glass sits in a real frame.
    def side(m):
        x = lambda a, b: tuple(sorted((m * a, m * b)))
        arch = lambda z: [(z + (r + .10) * math.cos(a), r + (r + .10) * math.sin(a)) for a in np.linspace(0, math.pi, 13)]
        low = [(-L + .06, fl)]; [low.extend([(p[0], max(p[1], fl)) for p in arch(z)[::-1]]) for z in (ax[1], ax[0])]; low += [(L + .0, fl), (L + .015, .8), (L + .015, 1.16), (-L + .02, 1.16), (-L + .02, .6)]; k.prism(low, *x(W - .05, W), 'VehiclePaint', .012); k.prism([(z, y) for z, y in low if True], *x(W - .30, W - .05), 'Trim_Black')
        k.box((x(W - .06, W - .012)[0], 1.14, -L + .10), (x(W - .06, W - .012)[1], 2.56, L - .12), 'Glass'); k.box((x(W - .05, W)[0], 1.13, -L + .02), (x(W - .05, W)[1], 1.20, L - .06), 'Trim_Black', .006); k.box((x(W - .05, W)[0], 2.46, -L + .06), (x(W - .05, W)[1], 2.72, L - .06), 'VehiclePaint', .012)
        for z in np.arange(-4.2, 4.3, 1.42): k.box((x(W - .05, W - .004)[0], 1.18, z - .028), (x(W - .05, W - .004)[1], 2.48, z + .028), 'Trim_Black', .004); k.box((x(W - .05, W - .006)[0], 2.12, z + .03), (x(W - .05, W - .006)[1], 2.145, z + 1.36), 'Trim_Black')
        k.box((x(W - .05, W)[0], 1.18, -L + .02), (x(W - .05, W)[1], 2.48, -L + .62), 'VehiclePaint', .012); k.box((x(W - .05, W - .002)[0], 1.18, L - .20), (x(W - .05, W - .002)[1], 2.48, L - .08), 'Trim_Black', .006)
        for z in ax: k.lathe([(0, r + .135), (.014, r + .125), (.014, r + .095), (0, r + .09)], (m * (W - .002), r, z), 'Trim_Black', 30, 'x', m, False)
        k.box((x(W - .01, W + .012)[0], .74, -2.2), (x(W - .01, W + .012)[1], .80, 2.1), 'Trim_Black', .006)
        for z in (-4.4, -1.2, .6, 1.6, 4.6): k.box((x(W - .01, W + .010)[0], .60, z - .06), (x(W - .01, W + .010)[1], .635, z + .06), 'Amber', .004)
        k.box((x(W - .01, W + .006)[0], .86, -L + .5), (x(W - .01, W + .006)[1], 1.10, -L + 1.5), 'Trim_Black', .01); [k.box((x(W, W + .012)[0], .89 + i * .045, -L + .55), (x(W, W + .012)[1], .905 + i * .045, -L + 1.45), 'Grey_Plastic') for i in range(5)]
    side(1); side(-1)
    for z0, z1 in ((3.55, 4.95), (-.95, .45)):         # the doors, kerb side
        k.box((-W - .006, fl + .03, z0), (-W + .03, 2.50, z1), 'Trim_Black', .008); mid = (z0 + z1) / 2
        for a, b in ((z0 + .05, mid - .02), (mid + .02, z1 - .05)): k.box((-W - .012, fl + .12, a + .04), (-W, 2.42, b - .04), 'Glass', .004); k.rod((-W - .03, .95, (a + b) / 2), (-W - .03, 1.7, (a + b) / 2), .012, 'Chrome', 6)
    # Roof, floor, nose and tail.
    k.prism([(-L + .04, 2.70), (L - .10, 2.70), (L - .16, 2.90), (L - .42, H), (-L + .30, H), (-L + .06, 2.88)], -W + .015, W - .015, 'VehiclePaint', .11, 4); k.box((-W + .06, fl + .02, -L + .08), (W - .06, fl + .10, L - .12), 'Trim_Black')
    k.prism([(L - .16, fl), (L - .02, fl + .03), (L + .03, .55), (L + .03, 1.10), (L - .16, 1.14)], -W, W, 'VehiclePaint', .06, 3); k.prism([(L - .14, 1.10), (L + .012, 1.10), (L - .075, 2.42), (L - .20, 2.42)], -W + .035, W - .035, 'Glass', .05, 3); k.prism([(L - .24, 2.40), (L - .055, 2.40), (L - .10, 2.76), (L - .24, 2.76)], -W + .02, W - .02, 'Trim_Black', .05, 3)
    k.box((-.86, 2.47, L - .10), (.86, 2.70, L - .062), 'Ink', .01); k.text('7  HARBOR YARD', (0, 2.585, L - .055), .145, 'front', 'Sign_Lit', 'anton', .006); k.box((-W + .03, fl - .02, L - .10), (W - .03, .56, L + .07), 'Grey_Plastic', .05, 3); k.box((-.62, .70, L + .02), (.62, .98, L + .038), 'Trim_Black', .015); [k.box((-.58, .73 + i * .055, L + .03), (.58, .745 + i * .055, L + .046), 'Grey_Plastic') for i in range(5)]
    lamps(k, L + .02, .93, .82, .34, .15); k.box((-.26, .42, L + .068), (.26, .53, L + .078), 'Plate', .004); k.rod((.05, 1.16, L + .03), (.55, 1.95, L - .02), .012, 'Trim_Black', 6); k.rod((-.75, 1.16, L + .03), (-.25, 1.95, L - .02), .012, 'Trim_Black', 6)
    for m in (1, -1): k.rod((m * (W - .10), 2.62, L - .12), (m * (W + .16), 2.52, L + .22), .018, 'Trim_Black', 8); k.box((W + .08, 2.02, L + .18), (W + .26, 2.50, L + .25), 'Trim_Black', .03, both=m > 0)
    k.prism([(-L + .14, fl), (-L, fl + .10), (-L - .01, 1.9), (-L + .06, 2.76), (-L + .14, 2.76)], -W, W, 'VehiclePaint', .05, 3); k.box((-.86, 1.62, -L - .022), (.86, 2.38, -L + .1), 'Glass', .03); k.box((-.90, .72, -L - .022), (.90, 1.34, -L + .02), 'Trim_Black', .02); [k.box((-.84, .77 + i * .06, -L - .034), (.84, .795 + i * .06, -L - .01), 'Grey_Plastic') for i in range(9)]; k.box((-W + .04, fl - .02, -L - .07), (W - .04, .58, -L + .08), 'Grey_Plastic', .05, 3)
    for m in (1, -1): [k.lathe([(0, .075), (.03, .075), (.045, .05), (.045, .01)], (m * 1.06, y, -L - .015), c, 18, 'z', -1) for y, c in ((1.02, 'Lamp_Tail'), (.84, 'Amber'), (1.20, 'Lamp_Tail'))]
    k.box((-.26, .60, -L - .035), (.26, .71, -L - .01), 'Plate', .004); k.text('7', (0, 2.55, -L - .0), .17, 'rear', 'Sign_Lit')
    k.box((-.80, H - .02, -3.6), (.80, H + .17, -1.6), 'Box_White', .06, 3); k.box((-.55, H - .02, .6), (.55, H + .07, 1.5), 'Box_White', .03); [k.box((-.70, H + .165, -3.4 + i * .2), (.70, H + .18, -3.32 + i * .2), 'Trim_Black') for i in range(9)]
    k.text('M E T R O   L I N E', (W + .002, .965, -.1), .20, 'left', 'Box_White', 'anton'); k.text('M E T R O   L I N E', (-W - .002, .965, -2.2), .20, 'right', 'Box_White', 'anton')
    o = k.join('Body'); o.parent = root; wheels(k, root, 'truck', r, .29, W - .165, ax); return root
# ------------------------------------------------------------------ the truck
def truck(name):
    bpy.ops.wm.read_factory_settings(use_empty=True); root = bpy.data.objects.new('Vehicle_' + name, None); bpy.context.scene.collection.objects.link(root); k = Kit(); F, B, W = 3.62, -3.62, 1.12; ax = (2.42, -2.05); r = .45; cb = 1.62       # cab nose, tail, cab half width, back of cab
    # Cab: a side view with the door and arch, glass set into it.
    arch = [(ax[0] + (r + .10) * math.cos(a), r + (r + .10) * math.sin(a)) for a in np.linspace(.0, math.pi, 13)]; low = [(cb, .55)] + [(z, max(y, .46)) for z, y in arch[::-1]] + [(F - .06, .46), (F, .62), (F - .01, 1.24), (F - .10, 1.42), (F - .46, 2.22), (F - .62, 2.36), (F - .95, 2.42), (cb + .10, 2.42), (cb, 2.34)]
    k.prism(low, -W, W, 'VehiclePaint', .075, 4)
    k.prism([(F - .085, 1.45), (F - .055, 1.45), (F - .405, 2.21), (F - .44, 2.21)], -W + .13, W - .13, 'Glass', .012); k.prism([(F - .10, 1.41), (F - .055, 1.41), (F - .41, 2.245), (F - .46, 2.245)], -W + .095, W - .095, 'Trim_Black', .01)
    for m in (1, -1):
        x = lambda a, b: tuple(sorted((m * a, m * b))); g = [(cb + .30, 1.46), (F - .30, 1.46), (F - .62, 2.20), (cb + .30, 2.20)]; k.prism(g, *x(W - .02, W + .006), 'Trim_Black', .004); c = V(g).mean(0); k.prism([tuple(c + (V(p) - c) * .945) for p in g], *x(W - .02, W + .012), 'Glass', .003)
        for z, y0, y1 in ((cb + .22, .62, 2.28), (F - .22, 1.02, 1.62)): k.box((x(W - .01, W + .0025)[0], y0, z - .005), (x(W - .01, W + .0025)[1], y1, z + .005), 'Trim_Black')
        k.box((x(W, W + .03)[0], 1.30, cb + .34), (x(W, W + .03)[1], 1.345, cb + .54), 'Trim_Black', .008); k.box((x(W - .12, W + .02)[0], .48, cb + .02), (x(W - .12, W + .02)[1], .60, cb + .34), 'Grey_Plastic', .02); k.lathe([(0, r + .125), (.02, r + .115), (.02, r + .09), (0, r + .085)], (m * (W - .012), r, ax[0]), 'Grey_Plastic', 30, 'x', m, False)
        k.rod((m * (W - .04), 2.18, F - .52), (m * (W + .22), 2.14, F - .30), .014, 'Trim_Black', 8); k.box((x(W + .10, W + .30)[0], 1.62, F - .33), (x(W + .10, W + .30)[1], 2.12, F - .25), 'Trim_Black', .025)
        k.box((x(W - .16, W - .02)[0], 2.42, F - .80), (x(W - .16, W - .02)[1], 2.45, F - .72), 'Amber', .006)
    k.box((-.80, .98, F - .03), (.80, 1.22, F + .012), 'Trim_Black', .02); [k.box((-.76, 1.01 + i * .05, F), (.76, 1.025 + i * .05, F + .022), 'Chrome') for i in range(4)]; k.box((-W + .01, .40, F - .22), (W - .01, .74, F + .09), 'Grey_Plastic', .05, 3); lamps(k, F + .075, .84, .60, .34, .14); k.box((-.26, .50, F + .085), (.26, .61, F + .098), 'Plate', .004); [k.rod((-.70 + i * .75, 1.42, F - .055), (-.15 + i * .75, 1.72, F - .20), .011, 'Trim_Black', 6) for i in range(2)]
    # Chassis, tank, guards and the box.
    for x in (.36, -.36): k.box((x - .045, .62, B + .05), (x + .045, .84, F - .9), 'Trim_Black')
    for z in (-3.2, -1.2, -.2, .8): k.box((-.36, .66, z - .05), (.36, .80, z + .05), 'Trim_Black')
    k.lathe([(-.14, .20), (.14, .20)], (0, r, ax[1]), 'Trim_Black', 14); k.rod((-1.0, r, ax[1]), (1.0, r, ax[1]), .07, 'Trim_Black', 10); k.lathe([(-.46, .02), (-.46, .235), (.46, .235), (.46, .02)], (.80, .62, .68), 'Steel', 22, 'z'); [k.lathe([(z - .02, .243), (z + .02, .243)], (.80, .62, .68), 'Trim_Black', 22, 'z') for z in (-.24, .24)]; k.box((-1.02, .44, .30), (-.52, .84, 1.05), 'Grey_Plastic', .03)
    bw, y0, y1, z0, z1 = 1.19, .96, 3.20, B + .02, cb - .14; k.box((-bw, y0, z0), (bw, y1, z1), 'Box_White', .02); k.prism([(z1, 2.45), (F - .75, 2.45), (F - 1.05, 2.82), (cb + .1, 3.12), (z1, 3.12)], -.92, .92, 'VehiclePaint', .09, 4)
    for x in (-1, 1):
        for z in (z0 + .025, z1 - .025): k.box((bw - .055, y0 - .01, z - .035), (bw + .012, y1 + .01, z + .035), 'Steel', .008, both=x > 0)
        for y in (y0 + .025, y1 - .025): k.box((bw - .055, y - .04, z0), (bw + .012, y + .04, z1), 'Steel', .008, both=x > 0)
        for z in np.arange(z0 + .62, z1 - .3, .62): k.box((bw - .01, y0 + .06, z - .006), (bw + .004, y1 - .06, z + .006), 'Steel', both=x > 0)
        for i in range(2): k.box((bw - .10, .50 + i * .19, -1.42), (bw - .07, .60 + i * .19, .12), 'Steel', .006, both=x > 0)
        for z in (B + .4, -1.0, .4, 1.2): k.box((x * bw - .008 if x > 0 else x * bw - .012, y0 + .0, z - .05), (x * bw + .012 if x > 0 else x * bw + .008, y0 + .035, z + .05), 'Amber')
        k.box((x * .99 - .16, .28, ax[1] - .66), (x * .99 + .16, .82, ax[1] - .645), 'Trim_Black'); k.lathe([(-.17, r + .09), (.17, r + .09)], (x * .98, r, ax[1]), 'Trim_Black', 20) if False else None
    k.box((-bw + .06, y0 + .06, z0 - .012), (-.012, y1 - .08, z0 + .02), 'Box_White', .008); k.box((.012, y0 + .06, z0 - .012), (bw - .06, y1 - .08, z0 + .02), 'Box_White', .008); [k.rod((m * .22, y0 + .04, z0 - .03), (m * .22, y1 - .06, z0 - .03), .014, 'Steel', 8) for m in (1, -1)]; [k.box((m * .22 - .10, 1.75, z0 - .045), (m * .22 + .10, 1.79, z0 - .02), 'Steel') for m in (1, -1)]; [k.box((bw - .11, y, z0 - .02), (bw - .02, y + .10, z0), 'Steel', both=True) for y in (1.2, 2.0, 2.8)]
    k.box((-1.08, .50, B - .02), (1.08, .62, B + .10), 'Steel', .01); [k.box((m * .86 - .19, .68, B - .01), (m * .86 + .19, .82, B + .05), 'Trim_Black', .01) for m in (1, -1)]; [k.box((m * .82 - .13, .695, B - .025), (m * .82 + .09, .805, B), 'Lamp_Tail', .006) for m in (1, -1)]; [k.box((m * .99 - .055, .695, B - .025), (m * .99 + .055, .805, B), 'Amber', .006) for m in (1, -1)]; k.box((-.26, .69, B - .012), (.26, .80, B + .01), 'Plate', .004)
    for m, face in ((1, 'left'), (-1, 'right')): x = sorted((m * (bw - .01), m * (bw + .0055))); k.box((x[0], 1.35, z0 + .3), (x[1], 1.52, z1 - .3), 'Pink'); k.text('RIVET & CO', (m * (bw + .004), 2.33, (z0 + z1) / 2), .72, face, 'Ink', 'anton'); k.text('WE MOVE ANYTHING', (m * (bw + .004), 1.74, (z0 + z1) / 2), .20, face, 'Pink', 'anton')
    k.text('RIVET & CO', (0, 2.5, z0 - .016), .30, 'rear', 'Ink', 'anton'); o = k.join('Body'); o.parent = root; wheels(k, root, 'truck', r, .235, .985, ax, True); return root

# ------------------------------------------------------------------ people on bikes
def read(name):
    d = (RES / f'Models/{name}.bytes').read_bytes(); c = d.index(b'\n'); h = json.loads(d[:c]); at = c + 1; out = []
    for p in h['parts']:
        v = np.frombuffer(d, '<f4', p['verts'] * 10, at).reshape(-1, 10); at += p['verts'] * 40; i = np.frombuffer(d, '<i4', p['indices'], at); at += p['indices'] * 4; at += p['verts'] * 32 if p.get('skin') else 0; s = 0
        for m, n in zip(p['subs'][::2], p['subs'][1::2]): out.append((p['name'], p['wheel'], p['pivot'], h['materials'][m], v, i[s:s + n].reshape(-1, 3))); s += n
    return out
def thin(v, t, goal):
    """Fewer triangles; each corner that is left keeps the look of the nearest one it came from."""
    from scipy.spatial import cKDTree
    p, inv = np.unique(np.round(v[:, :3], 4), axis=0, return_inverse=True); q = inv.reshape(-1)[t]; q = q[(q[:, 0] != q[:, 1]) & (q[:, 1] != q[:, 2]) & (q[:, 0] != q[:, 2])]; bpy.ops.wm.read_factory_settings(use_empty=True); me = bpy.data.meshes.new('m'); me.from_pydata(p.tolist(), [], q.tolist()); me.validate(); o = bpy.data.objects.new('m', me); bpy.context.scene.collection.objects.link(o)
    if len(q) > goal: m = o.modifiers.new('d', 'DECIMATE'); m.ratio = goal / len(q)
    e = o.evaluated_get(bpy.context.evaluated_depsgraph_get()).data; e.calc_loop_triangles(); w = np.empty(len(e.vertices) * 3, np.float32); e.vertices.foreach_get('co', w); w = w.reshape(-1, 3); f = np.empty(len(e.loop_triangles) * 3, np.int32); e.loop_triangles.foreach_get('vertices', f); f = f.reshape(-1, 3)
    # Match on place and on which way the new face looks, so hard edges stay hard.
    n = np.cross(w[f[:, 1]] - w[f[:, 0]], w[f[:, 2]] - w[f[:, 0]]); n /= np.linalg.norm(n, axis=1, keepdims=True) + 1e-12; on = v[:, 3:6]; a = v[t]; g = np.cross(a[:, 1, :3] - a[:, 0, :3], a[:, 2, :3] - a[:, 0, :3]); s = np.sign((g * a[:, :, 3:6].sum(1)).sum(1).sum()) or 1; n *= s
    tree = cKDTree(np.concatenate([v[:, :3], on * .012], 1)); _, k = tree.query(np.concatenate([w[f.reshape(-1)], np.repeat(n, 3, 0) * .012], 1)); full = np.concatenate([w[f.reshape(-1)], v[k, 3:]], 1).astype(np.float32); u, i = np.unique(np.round(full, 4), axis=0, return_inverse=True); return u, i.reshape(-1, 3)
def biker(name):
    src = name.replace('traffic_', ''); parts, mats, blob = [], [], b''
    for whose, share in ((src, None), ('rider_' + src, None)):
        l = read(whose); wheel = lambda q: q[1] != ''; total = sum(len(q[5]) for q in l if not wheel(q)); goal = 11000 if whose == src else 9500; groups = {}
        for q in l: groups.setdefault((q[0] if q[1] else ('Rider' if whose != src else 'Body'), q[1], tuple(q[2])), []).append(q)
        for (nm, wh, pv), items in groups.items():
            vs, ids, subs, at = [], [], [], 0
            for q in items:
                n = len(q[5]); v, t = thin(q[4], q[5], max(24, int(n * (goal / total if not wh else 1500 / sum(len(z[5]) for z in items)) * (2.2 if q[3]['name'] in ('Skin',) else 1)))); 
                if q[3]['name'] not in [m['name'] for m in mats]: mats.append(q[3])
                vs.append(v); ids.append(t.reshape(-1) + at); at += len(v); subs += [[m['name'] for m in mats].index(q[3]['name']), int(t.size)]
            v, i = np.concatenate(vs), np.concatenate(ids); parts.append(dict(name=nm, wheel=wh, pivot=list(pv), verts=len(v), subs=subs, indices=int(i.size))); blob += v.astype('<f4').tobytes() + i.astype('<i4').tobytes()
    (RES / f'Models/{name}.bytes').write_bytes((json.dumps(dict(parts=parts, materials=mats)) + '\n').encode() + blob); print(name, sum(p['indices'] // 3 for p in parts), 'tris')
if __name__ == '__main__':
    names = [a for a in sys.argv[1:] if not a.startswith('-')] or [*CARS, 'traffic_bus', 'traffic_truck', *('traffic_bike_' + b for b in ('magpie', 'driftwood', 'goliath', 'nightjar', 'wasp'))]
    for n in names:
        if 'bike' in n: biker(n); continue
        (car if n in CARS else bus if 'bus' in n else truck)(n); bpy.ops.export_scene.gltf(filepath=f'/tmp/tv/glb/{n}.glb', export_format='GLB', export_yup=True, export_apply=False); ex.export(f'/tmp/tv/glb/{n}.glb', n)

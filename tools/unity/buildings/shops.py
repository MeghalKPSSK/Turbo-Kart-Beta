"""Sixteen shop fronts, built as real little rooms in Blender and photographed straight on: one picture by day, one of their own lights alone for the night.
Each is 7 m wide and 4.6 m tall. A camera square to the front keeps every line of the front true, while the room behind keeps its depth."""
import bpy, math, random, pathlib, sys; from mathutils import Vector
ROOT = pathlib.Path(__file__).resolve().parents[3]; F = ROOT / 'UnityGame/Assets/Game/Resources/Fonts'; TMP = pathlib.Path('/tmp/shops'); W, H, D = 7.0, 4.6, 5.0
SHOPS = [  # name, kind, sign colour, board, wall, room
 ('RIVET & CO', 'tailor', (1, .25, .12), (.02, .02, .03), (.10, .06, .05), (.55, .48, .38)), ('NIGHTJAR BAR', 'bar', (.2, .7, 1), (.01, .02, .05), (.03, .05, .06), (.30, .16, .09)), ('HALO COFFEE', 'cafe', (1, .85, .55), (.05, .10, .08), (.07, .13, .11), (.60, .46, .30)), ('ORBIT PHONES', 'phones', (1, .95, .9), (.5, .06, .02), (.55, .54, .52), (.85, .86, .9)),
 ('KESTREL TOOLS', 'tools', (1, .75, .05), (.03, .03, .03), (.35, .06, .03), (.5, .5, .46)), ('VOLT ARCADE', 'arcade', (1, .1, .6), (.02, .01, .04), (.04, .03, .07), (.12, .06, .22)), ('SALT GRILL', 'cafe', (.95, .9, .8), (.02, .10, .18), (.55, .5, .42), (.5, .32, .2)), ('ZENITH TYRES', 'tyres', (1, .8, .05), (.02, .02, .02), (.12, .12, .13), (.55, .56, .56)),
 ('NOVA DINER', 'diner', (1, .85, .3), (.30, .02, .03), (.5, .05, .06), (.7, .62, .5)), ('QUILL BOOKS', 'books', (.95, .8, .45), (.03, .07, .04), (.04, .10, .06), (.42, .27, .15)), ('EMBER PIZZA', 'cafe', (1, .35, .08), (.03, .02, .02), (.20, .05, .03), (.6, .34, .18)), ('FOUNDRY GYM', 'gym', (.95, .95, .95), (.02, .02, .02), (.16, .16, .17), (.42, .43, .46)),
 ('LARK LAUNDRY', 'laundry', (.95, .97, 1), (.02, .20, .42), (.10, .28, .42), (.72, .80, .84)), ('PIXEL PAWN', 'phones', (.3, 1, .5), (.03, .03, .05), (.22, .18, .10), (.5, .46, .36)), ('COPPER JEWEL', 'jewel', (1, .7, .35), (.05, .02, .02), (.30, .22, .16), (.55, .40, .30)), ('DOCKSIDE FISH', 'fish', (.95, .97, 1), (.03, .14, .28), (.60, .62, .62), (.70, .82, .86))]
mats = {}
def mat(c, rough=.5, metal=0, emit=0, key=''):
    k = (tuple(c), rough, metal, emit, key)
    if k in mats: return mats[k]
    m = bpy.data.materials.new('m'); m.use_nodes = True; b = m.node_tree.nodes['Principled BSDF']; b.inputs['Base Color'].default_value = (*c, 1); b.inputs['Roughness'].default_value = rough; b.inputs['Metallic'].default_value = metal
    if emit: b.inputs['Emission Color'].default_value = (*c, 1); b.inputs['Emission Strength'].default_value = emit
    if key == 'worn':
        n = m.node_tree.nodes; t = n.new('ShaderNodeTexNoise'); t.inputs['Scale'].default_value = 3; t.inputs['Detail'].default_value = 9; r = n.new('ShaderNodeMapRange'); r.inputs['To Min'].default_value = .55; r.inputs['To Max'].default_value = 1.3; x = n.new('ShaderNodeVectorMath'); x.operation = 'SCALE'; x.inputs[0].default_value = c; l = m.node_tree.links; l.new(t.outputs['Fac'], r.inputs['Value']); l.new(r.outputs[0], x.inputs['Scale']); l.new(x.outputs[0], b.inputs['Base Color'])
    if key == 'wood':
        n = m.node_tree.nodes; t = n.new('ShaderNodeTexWave'); t.inputs['Scale'].default_value = 2.5; t.inputs['Distortion'].default_value = 6; t.inputs['Detail'].default_value = 4; r = n.new('ShaderNodeMapRange'); r.inputs['To Min'].default_value = .6; r.inputs['To Max'].default_value = 1.15; x = n.new('ShaderNodeVectorMath'); x.operation = 'SCALE'; x.inputs[0].default_value = c; l = m.node_tree.links; l.new(t.outputs['Fac'], r.inputs['Value']); l.new(r.outputs[0], x.inputs['Scale']); l.new(x.outputs[0], b.inputs['Base Color'])
    mats[k] = m; return m
def box(x0, x1, y0, y1, z0, z1, m, bev=.008):
    v = [(x, y, z) for x in (x0, x1) for y in (y0, y1) for z in (z0, z1)]; me = bpy.data.meshes.new('b'); me.from_pydata(v, [], [(0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)]); o = bpy.data.objects.new('b', me); bpy.context.collection.objects.link(o); me.materials.append(m)
    if bev and min(x1 - x0, y1 - y0, z1 - z0) > bev * 3: q = o.modifiers.new('b', 'BEVEL'); q.width = bev; q.segments = 1
    return o
def cyl(x, y, z0, z1, r, m, r2=None, turn=None, n=20):
    bpy.ops.mesh.primitive_cone_add(vertices=n, radius1=r, radius2=r if r2 is None else r2, depth=z1 - z0, location=(x, y, (z0 + z1) / 2), rotation=turn or (0, 0, 0)); o = bpy.context.object; o.data.materials.append(m); bpy.ops.object.shade_smooth_by_angle(angle=.7); return o
def ring(x, y, z, R, r, m, turn=(0, 0, 0)): bpy.ops.mesh.primitive_torus_add(location=(x, y, z), rotation=turn, major_radius=R, minor_radius=r, major_segments=28, minor_segments=10); o = bpy.context.object; o.data.materials.append(m); bpy.ops.object.shade_smooth(); return o
def ball(x, y, z, r, m, sq=(1, 1, 1)): bpy.ops.mesh.primitive_uv_sphere_add(radius=r, location=(x, y, z), segments=20, ring_count=12); o = bpy.context.object; o.scale = sq; o.data.materials.append(m); bpy.ops.object.shade_smooth(); return o
def text(s, font, x, y, z, size, m, wide=None, deep=.04, turn=0):
    c = bpy.data.curves.new('t', 'FONT'); c.body = s; c.font = bpy.data.fonts.load(str(F / font), check_existing=True); c.size = size; c.extrude = deep if size > .25 else 0; c.bevel_depth = .004 if size > .25 and 'elite' not in font else 0; c.align_x = 'CENTER'; c.align_y = 'CENTER'; o = bpy.data.objects.new('t', c); bpy.context.collection.objects.link(o); o.rotation_euler = (math.pi / 2, turn, 0); o.location = (x, y, z); c.materials.append(m); bpy.context.view_layer.update()
    if wide and o.dimensions.x > wide: k = wide / o.dimensions.x; o.scale = (k, k, k)
    return o
def light(x, y, z, power, c, size=.5, name='in'): l = bpy.data.lights.new(name, 'AREA'); l.energy = power; l.color = c; l.size = size; o = bpy.data.objects.new(name, l); o.location = (x, y, z); bpy.context.collection.objects.link(o); return o
def person(x, y, r, turn=0):
    skin = mat(r.choice([(.42, .24, .15), (.28, .15, .09), (.55, .34, .22)]), .6); top = mat(tuple(r.uniform(.03, .5) for _ in range(3)), .8); leg = mat(r.choice([(.03, .04, .08), (.10, .09, .08), (.02, .02, .02)]), .8)
    for s in (-1, 1): cyl(x + s * .085, y, .05, .9, .06, leg, .085); cyl(x + s * .215, y, .88, 1.40, .034, top, .052); ball(x + s * .215, y, .85, .04, skin); ball(x + s * .19, y, 1.39, .07, top)
    cyl(x, y, .86, 1.43, .15, top, .19).scale = (1, .62, 1); ball(x, y, 1.42, .17, top, (1, .6, .45)); cyl(x, y, 1.42, 1.55, .05, skin); ball(x, y, 1.66, .105, skin, (.9, 1, 1.15)); ball(x, y + .015, 1.70, .112, mat((.015, .012, .01), .7), (.95, 1, 1.05))
def shelves(x0, x1, y, zs, r, things, wood): 
    for s in (x0, x1): box(s - .02, s + .02, y - .34, y, 0, zs[-1] + .5, wood)
    for z in zs: box(x0, x1, y - .34, y, z - .03, z, wood); things(x0 + .05, x1 - .05, y - .2, z)
def bottles(r):
    def f(a, b, y, z):
        while a < b: m = mat(r.choice([(.03, .16, .05), (.35, .13, .02), (.55, .5, .4), (.05, .1, .25), (.4, .03, .03)]), .12); h = r.uniform(.2, .3); cyl(a, y, z, z + h * .68, .037, m); cyl(a, y, z + h * .68, z + h, .03, m, .013); a += r.uniform(.085, .13)
    return f
def boxes(r, hi=.34, tones=None):
    def f(a, b, y, z):
        while a < b - .1: w = r.uniform(.12, .34); h = r.uniform(.1, hi); box(a, min(b, a + w), y - r.uniform(.05, .12), y + .12, z, z + h, mat(r.choice(tones) if tones else tuple(r.uniform(.04, .7) for _ in range(3)), .6)); a += w + r.uniform(.01, .09)
    return f
def books(r):
    def f(a, b, y, z):
        while a < b: w = r.uniform(.022, .055); h = r.uniform(.2, .31); box(a, a + w, y - .1, y + .1, z, z + h, mat(r.choice([(.25, .04, .03), (.04, .10, .18), (.06, .14, .07), (.45, .33, .16), (.6, .55, .45), (.08, .06, .05), (.5, .2, .04)]), .7), 0); a += w + .002
    return f
def plant(x, y, r, s=1):
    cyl(x, y, 0, .38 * s, .17 * s, mat((.55, .26, .14), .8), .22 * s); g = mat((.05, .20, .05), .5)
    for k in range(16): a = r.uniform(0, 6.3); o = ball(x + math.cos(a) * .2 * s, y + math.sin(a) * .2 * s, (.55 + r.uniform(0, .6)) * s, .15 * s, g, (.35, .9, 1.5)); o.rotation_euler = (r.uniform(-.7, .7), r.uniform(-.7, .7), a)
def table(x, y, top, leg): cyl(x, y, .72, .76, .36, top); cyl(x, y, 0, .72, .035, leg); cyl(x, y, 0, .02, .22, leg)
def chair(x, y, m, leg, back=1): box(x - .2, x + .2, y - .2, y + .2, .43, .47, m); box(x - .2, x + .2, y + back * .18, y + back * .18 + .03, .5, .9, m); [cyl(x + a * .17, y + b * .17, 0, .44, .014, leg) for a in (-1, 1) for b in (-1, 1)]
def pendant(x, y, z, shade, power=45): cyl(x, y, z + .2, 3.4, .008, mat((.02, .02, .02))); cyl(x, y, z, z + .2, .2, shade, .05); ball(x, y, z + .02, .06, mat((1, .75, .45), .5, 0, 18)); light(x, y, z - .04, power, (1, .72, .42), .2)
def fill(kind, r, wallc):
    wood = mat((.30, .17, .09), .5, 0, 0, 'wood'); pale = mat((.55, .40, .24), .5, 0, 0, 'wood'); black = mat((.02, .02, .022), .4); steel = mat((.6, .61, .63), .28, 1); white = mat((.8, .8, .78), .4)
    if kind in ('cafe', 'diner', 'bar'):
        top = pale if kind == 'cafe' else black if kind == 'bar' else mat((.75, .05, .05), .25); box(.9, 4.4, 3.2, 3.8, 0, 1.05, wood if kind != 'diner' else white); box(.8, 4.5, 3.1, 3.85, 1.05, 1.11, top); shelves(1.0, 4.3, 4.95, (1.5, 1.95, 2.4), r, bottles(r) if kind != 'cafe' else boxes(r, .22), wood); light(2.6, 4.5, 2.85, 45 if kind == 'bar' else 25, (1, .6, .3), 1.5)
        if kind == 'cafe': box(1.2, 1.9, 3.3, 3.7, 1.11, 1.55, steel); box(2.4, 3.6, 3.2, 3.6, 1.11, 1.45, mat((.5, .6, .6), .1)); text('MENU', 'permanent-marker.ttf', 5.5, 4.9, 2.6, .34, white); box(4.85, 6.3, 4.93, 4.98, 1.3, 2.85, black); [box(5.0, 5.0 + r.uniform(.6, 1.1), 4.9, 4.93, z, z + .03, white) for z in (2.2, 2.05, 1.9, 1.75, 1.6, 1.45)]
        for k in range(4): x = 1.3 + k * .85; cyl(x, 2.75, .70, .76, .17, top); cyl(x, 2.75, 0, .7, .025, steel); cyl(x, 2.75, 0, .02, .18, steel)
        for x, y in ((1.2, 1.1), (2.75, 1.3), (4.2, 1.0)): table(x, y, top, black); chair(x - .55, y, wood, black, r.choice((-1, 1))); chair(x + .55, y, wood, black, r.choice((-1, 1))); cyl(x + .1, y, .76, .85, .035, white)
        for x in (1.2, 2.7, 4.2): pendant(x, 1.5, 2.25, mat(r.choice([(.02, .02, .02), (.5, .2, .05), (.06, .2, .16)]), .35), 50 if kind != 'bar' else 30)
        person(2.0, 4.1, r); person(3.6, 2.3, r); plant(5.9, 1.2, r, 1.1)
    elif kind in ('phones', 'jewel'):
        for x in (1.5, 3.5, 5.3): box(x - .62, x + .62, 1.6, 2.4, .86, .92, pale); box(x - .58, x + .58, 1.65, 2.35, 0, .86, white); [(box(x - .45 + k * .3, x - .30 + k * .3, 1.8, 1.83, .95, 1.22, black), box(x - .44 + k * .3, x - .31 + k * .3, 1.793, 1.80, .965, 1.205, mat(r.choice([(.1, .5, 1), (1, .4, .1), (.5, .1, .9), (.1, .9, .5)]), .4, 0, 3), 0)) if kind == 'phones' else ring(x - .4 + k * .27, 1.8, 1.02, .05, .012, mat((1, .65, .2), .15, 1), (1.3, 0, 0)) for k in range(4)]
        shelves(.9, 6.1, 4.95, (.6, 1.1, 1.6, 2.1), r, boxes(r, .28), white)
        if kind == 'phones': box(2.0, 5.0, 4.5, 4.56, 2.35, 3.2, black); box(2.06, 4.94, 4.485, 4.5, 2.4, 3.15, mat((.10, .35, .9), .4, 0, 2.5), 0); text('NEW', 'anton.ttf', 3.5, 4.47, 2.78, .6, mat((1, 1, 1), .5, 0, 4))
        else: [cyl(.9 + k * .6, .55, .55, .95, .10, mat((.04, .02, .05), .8), .07) for k in range(6)]; [ring(.9 + k * .6, .5, .85, .085, .012, mat((1, .68, .25), .12, 1), (1.2, 0, 0)) for k in range(6)]
        for x in (1.4, 3.5, 5.6): box(x - .6, x + .6, 1.7, 1.8, 3.3, 3.34, mat((1, .97, .92), .5, 0, 9)); light(x, 1.9, 3.2, 70, (1, .95, .88), .8)
        person(4.5, 3.3, r)
    elif kind == 'tools':
        box(.5, 6.4, 4.92, 4.97, .8, 3.1, mat((.45, .30, .16), .8)); [box(x, x + r.uniform(.05, .28), 4.84, 4.92, z, z + r.uniform(.2, .45), mat(r.choice([(.8, .1, .02), (.9, .6, .02), (.05, .2, .5), (.3, .3, .32), (.03, .03, .03)]), .4)) for z in (1.0, 1.55, 2.1, 2.6) for x in [.7 + .44 * k for k in range(13)]]
        for y, x0 in ((2.0, .8), (3.5, 1.2)): shelves(x0, x0 + 3.6, y, (.15, .65, 1.15), r, boxes(r, .4, [(.8, .1, .02), (.9, .6, .02), (.05, .2, .5), (.3, .3, .32), (.5, .36, .2)]), steel)
        for x in (1.5, 3.5, 5.5): box(x - .6, x + .6, 2.4, 2.5, 3.3, 3.34, mat((.95, 1, 1), .5, 0, 9)); light(x, 2.4, 3.2, 75, (.93, .97, 1), .8)
        person(5.3, 3.2, r); [cyl(5.4 + k * .28, 1.2, 0, .32, .12, mat(c, .4)) for k, c in enumerate([(.7, .05, .04), (.05, .2, .6), (.9, .85, .8)])]
    elif kind == 'arcade':
        for k in range(5):
            x = .95 + k * .86; y = 2.0 + (k % 2) * .25; c = r.choice([(1, .1, .5), (.1, .6, 1), (.3, 1, .4), (1, .5, .05), (.6, .15, 1)]); b = mat(tuple(v * .12 + .01 for v in c), .35); box(x - .34, x + .34, y, y + .8, 0, 1.0, b); box(x - .34, x + .34, y + .25, y + .8, 1.0, 1.95, b); box(x - .27, x + .27, y + .235, y + .25, 1.1, 1.58, mat(c, .4, 0, 5), 0); box(x - .32, x + .32, y + .2, y + .25, 1.68, 1.9, mat(tuple(min(1, v + .4) for v in c), .4, 0, 4), 0); light(x, y - .1, 1.4, 14, c, .4); box(x - .3, x + .3, y - .12, y + .1, .95, 1.0, black); ball(x - .12, y - .03, 1.06, .03, mat((1, .05, .05), .2)); 
            for q in range(5): box(x - .2 + q * .08, x - .15 + q * .08, y + .225, y + .235, 1.2 + r.uniform(0, .25), 1.26 + r.uniform(0, .25), mat((1, 1, 1), .5, 0, 6), 0)
        for z, c in ((3.1, (1, .1, .6)), (2.75, (.1, .5, 1))): box(.5, 6.5, 4.9, 4.94, z, z + .05, mat(c, .4, 0, 14), 0); light(3.5, 4.4, z, 45, c, 3)
        person(2.7, 1.3, r); person(4.6, 3.6, r)
    elif kind == 'tyres':
        rub = mat((.018, .018, .02), .75)
        for k in range(4):
            for z in range(r.randint(3, 6)): ring(1.05 + k * .85, 1.5 + (k % 2) * .5, .13 + z * .235, .25, .115, rub)
        for k in range(7): x = .95 + k * .8; ring(x, 4.7, 2.5, .27, .10, rub, (math.pi / 2, 0, 0)); cyl(x, 4.7, 2.44, 2.56, .2, steel, .2, (math.pi / 2, 0, 0)); [box(x - .17, x + .17, 4.58, 4.62, 2.485, 2.515, mat((.9, .9, .9), .2, 1)).__setattr__('rotation_euler', (0, 0, 0)) for _ in (0,)]
        box(1.0, 4.6, 3.3, 3.8, 0, 1.0, mat((.75, .55, .02), .4)); [box(x - .6, x + .6, 2.4, 2.5, 3.3, 3.34, mat((.95, 1, 1), .5, 0, 9)) for x in (1.5, 3.5, 5.5)]; [light(x, 2.4, 3.2, 80, (.95, .98, 1), .8) for x in (1.5, 3.5, 5.5)]; person(3.0, 4.1, r); person(5.4, 2.6, r)
    elif kind == 'books':
        shelves(.5, 6.5, 4.95, (.2, .6, 1.0, 1.4, 1.8, 2.2, 2.6), r, books(r), wood); shelves(.5, 2.3, 3.0, (.2, .6, 1.0, 1.4), r, books(r), wood); shelves(3.0, 4.8, 3.2, (.2, .6, 1.0, 1.4), r, books(r), wood); box(.7, 4.6, .5, 1.1, .5, .56, wood)
        for k in range(9): box(.85 + k * .42, 1.12 + k * .42, .75, .78, .56, .94, mat(tuple(r.uniform(.05, .6) for _ in range(3)), .5)).rotation_euler = (0, 0, 0)
        [pendant(x, 2.0, 2.4, mat((.10, .25, .16), .3), 60) for x in (1.4, 3.3, 5.2)]; person(5.3, 2.4, r); light(3.5, 4.0, 3.2, 50, (1, .75, .5), 2)
    elif kind == 'gym':
        rub = mat((.02, .02, .02), .6); box(.5, 6.5, 4.94, 4.97, .3, 2.6, mat((.75, .8, .82), .03, 1)); 
        for x in (1.2, 2.5, 3.8): box(x - .33, x + .33, 1.4, 2.9, .1, .25, rub); [box(x + s * .33 - .03, x + s * .33 + .03, 1.45, 1.55, .2, 1.35, steel) for s in (-1, 1)]; box(x - .33, x + .33, 1.4, 1.48, 1.3, 1.55, rub); box(x - .2, x + .2, 1.49, 1.5, 1.34, 1.5, mat((.1, .8, 1), .4, 0, 3), 0)
        for z in (.5, .85): box(4.6, 6.3, 4.0, 4.4, z, z + .04, steel); [(ball(4.75 + k * .24, 4.1, z + .11, .075, rub), ) for k in range(7)]
        person(2.5, 2.3, r); person(5.4, 2.6, r); [box(x - .6, x + .6, 2.4, 2.5, 3.3, 3.34, mat((1, 1, 1), .5, 0, 9)) for x in (1.5, 3.5, 5.5)]; [light(x, 2.4, 3.2, 70, (.95, .98, 1), .8) for x in (1.5, 3.5, 5.5)]
    elif kind == 'laundry':
        for row in (0, 1):
            for k in range(8): x = .85 + k * .76; z = .05 + row * .95; box(x - .35, x + .35, 3.3, 4.0, z, z + .9, white); ring(x, 3.29, z + .42, .22, .035, steel, (math.pi / 2, 0, 0)); cyl(x, 3.31, z + .41, z + .43, .2, mat((.03, .05, .08), .05), .2, (math.pi / 2, 0, 0)); box(x - .3, x + .3, 3.285, 3.3, z + .75, z + .85, mat((.1, .25, .4), .4))
        for x in (1.3, 3.0, 4.4): box(x - .6, x + .6, 1.5, 1.9, .42, .47, mat((.9, .55, .05), .4)); [cyl(x + s * .5, 1.7, 0, .42, .02, steel) for s in (-1, 1)]
        person(2.2, 2.6, r); [box(x - .6, x + .6, 2.0, 2.1, 3.3, 3.34, mat((.95, 1, 1), .5, 0, 9)) for x in (1.5, 3.5, 5.5)]; [light(x, 2.0, 3.2, 75, (.93, .98, 1), .8) for x in (1.5, 3.5, 5.5)]; plant(5.9, 1.3, r)
    elif kind == 'fish':
        box(.8, 4.7, 1.3, 2.3, 0, .8, white); o = box(.8, 4.7, 1.3, 2.3, .8, .9, mat((.75, .85, .9), .25, 0, 0, 'worn'))
        for k in range(26): q = ball(1 + (k % 13) * .28, 1.5 + (k // 13) * .4, .95, .13, mat(r.choice([(.55, .6, .65), (.7, .35, .28), (.3, .36, .42), (.75, .7, .6)]), .2, .3), (.42, 1.25, .35)); q.rotation_euler = (0, 0, r.uniform(-.3, .3))
        box(.5, 6.5, 4.95, 4.98, .9, 2.2, mat((.06, .25, .42), .2)); [box(.5 + k * .3, .515 + k * .3, 4.93, 4.95, .9, 2.2, white, 0) for k in range(21)]; person(2.0, 2.9, r); person(3.7, 2.9, r); [pendant(x, 1.8, 2.3, mat((.75, .8, .82), .2, 1), 60) for x in (1.4, 2.8, 4.2)]; light(3.5, 3.6, 3.2, 60, (.95, .98, 1), 2)
    else:
        for x in (1.1, 2.2, 3.3): b = mat(tuple(r.uniform(.03, .5) for _ in range(3)), .8); ball(x, .9, 1.35, .19, b, (1, .65, 1.7)); cyl(x, .9, .62, 1.1, .26, b, .17); cyl(x, .9, 0, .62, .02, steel); cyl(x, .9, 0, .03, .2, black); cyl(x, .9, 1.62, 1.72, .045, pale)
        shelves(.5, 6.5, 4.95, (.4, .85, 1.3, 1.75, 2.2), r, boxes(r, .26, [(.5, .06, .05), (.06, .14, .35), (.55, .45, .3), (.05, .22, .14), (.6, .3, .05), (.03, .03, .04)]), wood); box(3.9, 4.0, 2, 3.6, 1.55, 1.58, steel); [box(3.75, 4.15, 2.05 + k * .11, 2.11 + k * .11, .75, 1.52, mat(tuple(r.uniform(.03, .5) for _ in range(3)), .8)) for k in range(13)]
        [pendant(x, 1.8, 2.5, black, 60) for x in (1.4, 3.3, 5.2)]; person(4.8, 3.4, r); light(3.5, 3.6, 3.2, 55, (1, .8, .6), 2)
def shop(i):
    name, kind, glow, board, wall, inner = SHOPS[i]; r = random.Random(100 + i); mats.clear(); bpy.ops.wm.read_factory_settings(use_empty=True); s = bpy.context.scene
    frame = mat(r.choice([(.02, .02, .022), (.05, .035, .025), (.10, .10, .11), (.03, .06, .05)]), .35, .4); face = mat(wall, .55, 0, 0, 'worn'); rm = mat(inner, .8, 0, 0, 'worn')
    box(-.5, 7.5, .1, D + .1, -.1, 0, mat((.28, .2, .14) if kind in ('cafe', 'bar', 'books', 'jewel', 'tailor') else (.35, .35, .35), .25, 0, 0, 'wood' if kind in ('cafe', 'bar', 'books', 'tailor') else 'worn')); box(-.5, 7.5, D, D + .1, 0, 3.5, rm); box(.28, .33, .1, D, 0, 3.5, rm); box(6.67, 6.72, .1, D, 0, 3.5, rm); box(-.5, 7.5, .1, D + .1, 3.5, 3.6, mat((.5, .5, .48), .9))
    # the front itself: stall riser, piers, transom, frames, door
    box(0, .42, -.02, .22, 0, H, face); box(6.58, 7, -.02, .22, 0, H, face); box(.42, 4.72, 0, .2, 0, .46, face); [box(.55 + k * 1.02, 1.45 + k * 1.02, -.02, .02, .09, .37, face) for k in range(4)]; box(.42, 6.58, -.02, .2, 3.16, H, face); box(0, 7, -.16, .1, H - .2, H - .08, face); box(0, 7, -.10, .1, H - .08, H, face); box(.42, 6.58, -.05, .0, 3.1, 3.2, frame)
    for x in (.42, 1.9, 4.66): box(x, x + .065, .04, .14, .46, 3.12, frame)
    box(.42, 4.72, .04, .14, .44, .52, frame); box(.42, 6.58, .04, .14, 2.62, 2.68, frame); box(4.72, 4.95, 0, .2, 0, 3.16, face)
    for x in (4.95, 6.02): box(x, x + .09, .10, .18, 0, 2.62, frame)
    box(4.95, 6.11, .10, .18, .02, .24, frame); box(4.95, 6.11, .10, .18, 2.5, 2.62, frame); box(5.9, 5.93, .03, .06, .95, 1.5, mat((.8, .7, .45), .2, 1)); box(6.11, 6.58, 0, .2, 0, 3.16, face)
    g = mat((.8, .9, .9), .02, 0, 0, 'glass'); g.node_tree.nodes['Principled BSDF'].inputs['Alpha'].default_value = .05; box(.45, 4.7, .085, .095, .5, 3.14, g, 0); box(5.0, 6.05, .135, .145, .2, 3.14, g, 0)
    # sign, small things on the glass
    b = mat(board, .4); font = ['anton.ttf', 'permanent-marker.ttf', 'anton.ttf', 'special-elite.ttf'][r.randint(0, 3)]; box(.5, 6.5, -.09, 0, 3.34, 4.24, b, .015); box(.46, 6.54, -.1, -.02, 3.30, 3.345, frame); box(.46, 6.54, -.1, -.02, 4.235, 4.28, frame); text(name, font, 3.5, -.13, 3.78, .78, mat(glow, .4, 0, 1.6, 'sign'), 5.2)
    paper = mat((.85, .8, .68), .9); [box(x, x + w, .06, .075, z, z + h, mat(c, .9), 0) for x, z, w, h, c in ((4.05, .7, .42, .58, (.8, .05, .25)), (4.15, 1.35, .3, .4, (.85, .8, .1)), (5.3, 1.6, .5, .26, (.8, .8, .78)))]; [box(x + .05, x + w - .05, .055, .06, z + h * k, z + h * k + h * t, paper if c[0] < .82 else mat((.03, .03, .03), .9), 0) for x, z, w, h, c in ((4.05, .7, .42, .58, (.8,)), (4.15, 1.35, .3, .4, (.85,))) for k, t in ((.66, .2), (.45, .05), (.33, .05), (.12, .1))]; text('OPEN', 'anton.ttf', 5.55, .05, 1.73, .22, mat((.6, .02, .05), .5))
    for x in (1.6, 3.5, 5.4): cyl(x, -.22, 4.33, 4.43, .05, frame); light(x, -.3, 4.34, 7, (1, .8, .55), .15, 'in').rotation_euler = (.35, 0, 0)
    fill(kind, r, inner)
    cam = bpy.data.cameras.new('c'); o = bpy.data.objects.new('c', cam); s.collection.objects.link(o); s.camera = o; o.location = (3.5, -11, 1.9); o.rotation_euler = (math.pi / 2, 0, 0); cam.sensor_fit = 'HORIZONTAL'; cam.angle = 2 * math.atan(3.5 / 11); cam.shift_y = (H / 2 - 1.9) / 7
    s.render.engine = 'CYCLES'; s.cycles.samples = 26; s.cycles.use_denoising = True; s.cycles.max_bounces = 5; s.render.resolution_x = 1024; s.render.resolution_y = 1024; s.render.pixel_aspect_x = 1; s.render.pixel_aspect_y = 1; s.view_settings.view_transform = 'Standard'; s.render.image_settings.file_format = 'PNG'
    s.render.resolution_y = round(1024 * H / W); wd = bpy.data.worlds.new('w'); s.world = wd; wd.use_nodes = True; bg = wd.node_tree.nodes['Background']; bg.inputs[0].default_value = (.75, .85, 1, 1)
    for day in (1, 0):
        bg.inputs[1].default_value = .85 * day; s.view_settings.exposure = -.15 if day else -.5; s.render.filepath = str(TMP / f'{i:02}_{"day" if day else "night"}.png'); bpy.ops.render.render(write_still=True)
if __name__ == '__main__':
    TMP.mkdir(exist_ok=True); [shop(int(a)) for a in (sys.argv[1:] or range(16))]

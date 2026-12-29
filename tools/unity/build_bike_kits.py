"""The bikes again, with everything that can be swapped as its own piece (exhaust, screen, mudguards, tail, seat hump, guards) and nobody on them:
the rider now comes from people/people.py.   python3 tools/unity/build_bike_kits.py [bike_vector ...]"""
import sys; from pathlib import Path
HERE = Path(__file__).resolve().parent; sys.path.insert(0, str(HERE)); sys.argv, ARGS = sys.argv[:1], sys.argv[1:]
import bpy, numpy as np, build_bikes as b, export_models as ex; from build_bikes import *
def parts(k, m, s):
    """What can be bolted on, by name."""
    st, zf, zr, sy = s['style'], s['wb'] / 2, -s['wb'] / 2, s['seat'][0]; box = lambda f, lo, hi, tris, mat, cell=.006: k.solid(f, lo, hi, cell, tris, mat); out = {}
    burnt, kc = surface('Kit_Burnt', (.42, .30, .42), .25, .9), m['carbon']
    def tin(a, b_, size, body, cap=m['black']): k.sweep([a, tuple(V(a) * .86 + V(b_) * .14), tuple(V(a) * .1 + V(b_) * .9), b_], [(size[0] * .55, size[1] * .55), size, size, (size[0] * .9, size[1] * .9)], body, 20, per=4); k.sweep([tuple(V(a) * .04 + V(b_) * .96), tuple(V(a) * -.03 + V(b_) * 1.03)], (size[0] * .62, size[1] * .62), cap, 16)
    kind = s['pipe']
    if kind:
        A = {'low': (-.155, .285, -.37), 'side': (-.155, .280, -.36), 'high': (-.188, .585, -.16), 'twin': (-.185, .225, -.20)}[kind]; second = (-.188, .305, -.30) if kind == 'twin' else None
        plug = (lambda: k.sweep([second, tuple(V(second) + [0, .01, -.05])], .03, m['black'], 14)) if second else (lambda: None)
        tin(A, tuple(V(A) + [-.030, .075, -.22]), (.054, .054), m['steel']); plug(); out['exh_stub'] = k.join('exh_stub')
        tin(A, tuple(V(A) + [-.045, .26 if kind != 'high' else .16, -.60]), (.036, .036), m['chrome'], m['chrome']); plug(); out['exh_long'] = k.join('exh_long')
        tin(A, tuple(V(A) + [-.045, .17 if kind != 'high' else .12, -.42]), (.050, .050), burnt, burnt); plug(); out['exh_titan'] = k.join('exh_titan')
        if st in ('sport', 'endurance', 'small', 'naked'):     # up and out under the tail, one each side
            k.sweep([A, (-.12, .42, -.40), (-.085, .62, -.42), (-.085, .73, -.50)], .024, m['steel'], 14); k.sweep([(-.085, .73, -.50), (.085, .735, -.50)], .022, m['steel'], 14)
            for x in (-1, 1): tin((x * .085, sy - .105, -.50), (x * .085, sy + .035, -.90), (.040, .034), kc, m['chrome'])
            out['exh_gp'] = k.join('exh_gp')
    # Screens.
    if st in ('sport', 'endurance', 'small', 'electric'):
        o = {'sport': 0, 'endurance': .015, 'small': -.045, 'electric': .01}[st]
        def screen(t, back=0.): 
            a = panel([(.625, 1.0 + o), (.50, 1.115 + o + t * .5), (.36, 1.195 + o + t), (.265 - back, 1.205 + o + t), (.27 - back, 1.19 + o + t), (.38, 1.03 + o), (.52, .97 + o)], [(.18, .150), (.40, .165), (.55, .120), (.64, .055)], .045, [(.95, 1), (1.08, .86), (1.40, .62)]); c = panel([(.60, .93 + o), (.49, 1.10 + o + t * .5), (.355, 1.185 + o + t), (.05, 1.45), (.05, .90)], [(0, .144), (.25, .144), (.40, .159), (.55, .114), (.64, .049)], .045, [(.95, 1), (1.08, .86), (1.40, .62)]); return lambda x, y, z: np.maximum(a(x, y, z), -c(x, y, z))
        box(screen(.11, .03), (-.18, .92, .16), (.18, 1.45, .68), 5000, m['glass'], .005); out['screen_tall'] = k.join('screen_tall'); box(screen(-.045), (-.18, .90, .22), (.18, 1.30, .68), 5000, m['paint'], .005); out['screen_race'] = k.join('screen_race')
    else:
        hz, hy = {'naked': (.52, 1.035), 'cafe': (.50, 1.06), 'scrambler': (.56, 1.02), 'cruiser': (.60, 1.0)}[st]
        def fly(h, w): a = panel([(hz + .06, hy - .02), (hz - .01, hy + h * .55), (hz - .10, hy + h), (hz - .115, hy + h), (hz - .03, hy + h * .5), (hz + .035, hy - .03)], [(hz - .12, w), (hz + .07, w * .72)], .03); return a
        box(fly(.16, .125), (-.17, hy - .06, hz - .16), (.17, hy + .22, hz + .10), 3000, m['glass'], .005); out['screen_fly'] = k.join('screen_fly')
        box(fly(.42, .205), (-.24, hy - .06, hz - .18), (.24, hy + .48, hz + .10), 4000, m['glass'], .006); k.sweep([(.08, hy - .10, hz - .06), (.09, hy + .16, hz - .055)], .006, m['black'], 8, mirror=True); out['screen_tall'] = k.join('screen_tall')
    # Mudguards.
    def guard(z0, y0, r, a0, a1, half, mat, t=.0045):
        def f(x, y, z): rad, ang = np.hypot(y - y0, z - z0), np.arctan2(z - z0, y - y0); bow = r - .55 * np.maximum(np.abs(x) - half * .45, 0) ** 1.35; d = np.maximum(np.abs(rad - bow) - t, np.abs(x) - half); return np.maximum(d, np.maximum(a0 - ang, ang - a1) * r)
        k.solid(f, (-half - .02, y0 - r - .03, z0 - r - .03), (half + .02, y0 + r + .03, z0 + r + .03), .006, 3500, mat)
    guard(zf, s['rf'], s['rf'] + .024, -.85, .42, s['tf'] / 2 + .012, kc); out['fender_race'] = k.join('fender_race')
    # The tail: a race hump over the pillion seat, or bags.
    hump = panel([(-.40, sy + .02), (-.43, sy + .10), (-.52, sy + .165), (-.68, sy + .16), (-.80, sy + .11), (-.78, sy + .06), (-.60, sy + .03)], [(-.82, .055), (-.62, .105), (-.40, .118)], .045); box(hump, (-.15, sy - .02, -.85), (.15, sy + .20, -.36), 6000, m['paint']); out['tail_hump'] = k.join('tail_hump')
    bag = lambda x, y, z: smax(rbox(np.abs(x), y, z, (.215, sy - .16, -.60), (.075, .125, .185), .045), -np.maximum(np.abs(np.hypot(y - sy + .13, z + .6) - .30) - .003, .27 - np.abs(x)), .004); box(bag, (-.32, sy - .32, -.82), (.32, sy + .0, -.38), 7000, m['seat'], .008); [k.sweep([(-.20, sy - .02, z), (0, sy + .075, z), (.20, sy - .02, z)], (.004, .018), m['black'], box=True, up=(0, 0, 1)) for z in (-.52, -.68)]; out['tail_bags'] = k.join('tail_bags')
    # Crash bars and sliders.
    k.sweep([(.06, .74, .16), (.235, .66, .24), (.275, .50, .20), (.235, .33, .14), (.07, .26, .12)], .0125, m['black'], 12, mirror=True); out['guard_bars'] = k.join('guard_bars')
    for x in (-1, 1): k.lathe([(-.05, .0001), (-.05, .016), (.03, .018), (.05, .026), (.075, .022), (.082, .0001)] if x > 0 else [(.05, .0001), (.05, .016), (-.03, .018), (-.05, .026), (-.075, .022), (-.082, .0001)], m['black'], at=(x * .205, .50, .13), seg=20)
    out['guard_bobbins'] = k.join('guard_bobbins'); return out
def build(name):
    s = BIKES[name]; bpy.ops.wm.read_factory_settings(use_empty=True); m = materials(); k = Kit(); head, grip, peg = chassis(k, m, s); engine(k, m, s); body = list(k.nodes); k.nodes = []; bits = {}
    pipes(k, m, s); n = {'low': 2, 'side': 2, 'high': 3, 'twin': 4, None: 0}[s['pipe']]; body += k.nodes[:len(k.nodes) - n]; k.nodes = k.nodes[len(k.nodes) - n:]
    if k.nodes: bits['exh_stock'] = k.join('exh_stock')
    k.nodes = []; bodywork(k, m, s, head); zf, zr = s['wb'] / 2, -s['wb'] / 2; group = {'screen_stock': [], 'fender_stock': []}
    for o in k.nodes:
        P = V([(v.co.x, v.co.z, -v.co.y) for v in (o.matrix_world @ v.co for v in o.data.vertices)]) if False else V([(-0 + q.x, q.z, -q.y) for q in (o.matrix_world @ v.co for v in o.data.vertices)]); lo, hi = P.min(0), P.max(0); mid = (lo + hi) / 2; mat = o.data.materials[0].name
        if mat == 'Screen_Glass' and hi[1] > 1.08 and np.ptp(P[:, 1]) > .10: group['screen_stock'].append(o)
        elif abs(mid[2] - zf) < .14 and hi[1] < s['rf'] * 2 + .16 and lo[1] > .12 and np.ptp(P[:, 0]) < .30 and np.ptp(P[:, 2]) > .2 and lo[2] > zf - s['rf'] - .14: group['fender_stock'].append(o)
        else: body.append(o)
    for g, l in group.items():
        k.nodes = l
        if l: bits[g] = k.join(g)
    k.nodes = []; bits.update(parts(k, m, s)); k.nodes = body; main = k.join('Body'); root = bpy.data.objects.new('Vehicle_' + name, None); bpy.context.scene.collection.objects.link(root); kids = [main]
    for tag, z, r, w in (('Front', zf, s['rf'], s['tf']), ('Rear', zr, s['rr'], s['tr'])): wheel(k, m, r, w, tag == 'Front', s.get('knobbly', False)); node = k.join(f'WheelMesh_Wheel_{tag}'); pivot = bpy.data.objects.new(f'WheelPivot_Wheel_{tag}', None); bpy.context.scene.collection.objects.link(pivot); pivot.location = to_blender((0, r, z)); node.parent = pivot; kids.append(pivot)
    for o in [*kids, *bits.values()]: o.parent = root
    root.scale = (SCALE,) * 3; bpy.context.view_layer.update()
    for what, names in (('kit_' + name, set(bits)), (name, None)):
        bpy.ops.object.select_all(action='DESELECT')
        for o in bpy.data.objects: o.select_set((o.name in names or o is root) if names else o.name not in bits)
        bpy.ops.export_scene.gltf(filepath=f'/tmp/{what}.glb', export_format='GLB', export_yup=True, export_apply=False, use_selection=True)
    ex.export(f'/tmp/kit_{name}.glb', 'kit_' + name); ex.export(f'/tmp/{name}.glb', name)
if __name__ == '__main__':
    for a in ARGS or BIKES: build(a)

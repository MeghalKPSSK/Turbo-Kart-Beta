"""Bolt-on parts for every car, shaped against that car's own bodywork, plus one set of rims and the bikes' parts.
   python3 tools/unity/build_kits.py [car_apex_gp ... rims bikes]     writes Resources/Models/kit_<id>.bytes and rims.bytes
A part is called <slot>_<name>; the garage shows one per slot. Material Kit_Paint takes the car's colour, Kit_Carbon is bare."""
import sys, math, time; from pathlib import Path
HERE = Path(__file__).resolve().parent; sys.path[:0] = [str(HERE), str(HERE.parent / 'blender'), str(HERE / 'people')]
import bpy, bmesh, numpy as np, build_race_cars as cars
from build_race_cars import smin, smax, rbox, step, Parts, surface, to_blender, bump
from build_cabins import SPEC, SIZE, mesh, split_uv, ball, cars_cap
from people import Pack, tri_normals
V = np.array; PAINT, CARBON, BLACK, STEEL, BURNT, LIGHT = 'Kit_Paint', 'Kit_Carbon', 'Trim_Black', 'Kit_Steel', 'Kit_Burnt', 'Kit_Light'
COL = {PAINT: (.8, .3, .1), CARBON: (.02, .02, .022), BLACK: (.012, .012, .013), STEEL: (.62, .62, .64), BURNT: (.42, .30, .42), LIGHT: (1, .95, .85), 'Kit_Alloy': (.55, .56, .58), 'Kit_Dish': (.75, .76, .78), 'Kit_Bolt': (.35, .35, .36), 'Screen_Glass': (.02, .025, .03)}
def shut(p, name, P, sm=.6):
    """Hands a Parts mesh (blender's axes) to the pack, one entry per material, corners split where edges are sharp."""
    node = p.done(name); me = node.data; m = node.modifiers.new('e', 'EDGE_SPLIT'); m.split_angle = sm; e = node.evaluated_get(bpy.context.evaluated_depsgraph_get()).data; e.calc_loop_triangles(); v = V([(q.co.x, q.co.z, -q.co.y) for q in e.vertices]); t = V([q.vertices[:] for q in e.loop_triangles], np.int32); k = V([q.material_index for q in e.loop_triangles])
    for i, mat in enumerate(me.materials):
        if (k == i).any(): tt = t[k == i]; u, inv = np.unique(tt, return_inverse=True); q, t2 = v[u], inv.reshape(-1, 3).astype(np.int32); n = tri_normals(q, t2); q, t2, n, uv, _ = split_uv(q, t2, n); P.add(name, mat.name, q, t2, uv=uv, colour=COL[mat.name], normals=n)
def field_part(P, name, mat, f, lo, hi, st, tris): v, t, n = mesh(f, lo, hi, st, tris); v, t, n, uv, _ = split_uv(v, t, n); P.add(name, mat, v, t, uv=uv, colour=COL[mat], normals=n)
M = lambda n: surface(n, COL[n], .3, .2)
def smooth_foil(p, z, y, half, chord, mat, angle=.12, thick=.13): p.foil(z, y, half, chord, M(mat), angle, thick)
def kit(name):
    t0 = time.time(); s = SPEC[name]; b = cars.Body(s); P = Pack(); L = s['length'] / 2; hw = lambda z: float(b.half(V(z))); top = lambda z: float(b.top(V(z))); rad, tr = s['radius'], s['track']; fl = s['floor']; w = s['wing']; W = max(h for _, h in s['half'])
    fresh = lambda: (bpy.ops.wm.read_factory_settings(use_empty=True), Parts())[1]
    along = np.linspace(min(z for z, _ in s['roof']), max(z for z, _ in s['roof']), 400); out = along[b.roof(along) > b.top(along) + .012]; zf, zr = float(out.max()), float(out.min()); ridge = max(y for _, y in s['roof']); rtop = max(z for z, y in s['roof'] if y > ridge - .02); rrear = min(z for z, y in s['roof'] if y > ridge - .06)
    nose = [(0.0, L + .045), (hw(L) * .55, L + .02), (hw(L - .1) * .92, L - s['nose'] * .62), (hw(L - .3) + .01, L - s['nose'] - .14), (hw(L - .3) + .01, L - s['nose'] - .28), (0.0, L - .5)]; grow = lambda k: [(x * (1 + k * .25) + (k * .1 if x else 0), z + k * (1 if z > L - .45 else 0)) for x, z in nose]
    z0, z1 = b.axles[0] - rad - .07, b.axles[1] + rad + .07; sill = hw(0) - s['tuck'] * .8
    # ---- front
    p = fresh(); p.plate(nose, fl + .012, .018, M(CARBON)); shut(p, 'front_stock', P)
    p = fresh(); p.plate(grow(.055), fl + .002, .016, M(CARBON)); p.plate(grow(-.02), fl + .034, .05, M(PAINT)); shut(p, 'front_street', P)
    p = fresh(); p.plate(grow(.11), fl - .012, .014, M(CARBON)); p.plate(grow(.0), fl + .025, .05, M(CARBON))
    for m in (1, -1):
        p.box((m * .34, fl + .11, L + .055), (.010, .23, .010), M(STEEL), .22, 0); 
        for i, y in enumerate((fl + .20, fl + .33)): x = hw(L - .24) - .01; p.box((m * (x + .035), y, L - s['nose'] - .02 - i * .03), (.11, .010, .20 - i * .03), M(CARBON), .30, .003)
        p.box((m * (hw(L - .3) + .055), fl + .045, L - s['nose'] - .12), (.012, .115, .26), M(CARBON), 0, .003)
    shut(p, 'front_race', P)
    # ---- skirts
    p = fresh(); q = fresh()
    p = fresh(); [p.box((m * sill, fl + .025, (z0 + z1) / 2), (.07, .035, z0 - z1), M(CARBON)) for m in (1, -1)]; shut(p, 'skirt_stock', P)
    p = fresh(); [(p.box((m * (sill + .015), fl + .045, (z0 + z1) / 2), (.10, .085, z0 - z1), M(PAINT), 0, .02), p.box((m * (sill + .045), fl + .004, (z0 + z1) / 2), (.10, .014, z0 - z1 + .02), M(CARBON), 0, .003)) for m in (1, -1)]; shut(p, 'skirt_street', P)
    p = fresh()
    for m in (1, -1): p.box((m * (sill + .065), fl - .006, (z0 + z1) / 2), (.17, .012, z0 - z1 + .03), M(CARBON), 0, .003); p.box((m * (sill + .142), fl + .028, z1 + .20), (.010, .075, .36), M(CARBON), 0, .003); p.box((m * (sill + .142), fl + .018, z0 - .14), (.010, .05, .24), M(CARBON), 0, .003); p.box((m * sill, fl + .03, (z0 + z1) / 2), (.07, .05, z0 - z1), M(BLACK))
    shut(p, 'skirt_blade', P)
    # ---- rear
    fins = lambda p, n, wide, h, l, back, mat=CARBON: [p.box((x, fl + h / 2 + .012, -L + l / 2 - back), (.012, h, l), M(mat), 0, 0) for x in np.linspace(-wide, wide, n)]
    p = fresh(); fins(p, 6, .48, .12, .34, .0); shut(p, 'rear_stock', P)
    p = fresh(); tail = [(0, -L + .30), (hw(-L + .3) * .86, -L + .30), (hw(-L + .1) * .90, -L + .05), (hw(-L) * .72, -L - .035), (0, -L - .05)]; p.plate(tail[::-1], fl + .06, .05, M(PAINT)); p.plate([(x * 1.02, z - .02 if z < -L + .2 else z) for x, z in tail[::-1]], fl + .028, .014, M(CARBON)); fins(p, 4, .34, .09, .22, .045); shut(p, 'rear_street', P)
    p = fresh(); tail = [(0, -L + .42), (.62, -L + .42), (.70, -L + .02), (.66, -L - .10), (0, -L - .12)]; p.plate(tail[::-1], fl + .045, .014, M(CARBON)); fins(p, 7, .62, .19, .50, .115); [p.box((m * .66, fl + .10, -L + .10), (.012, .22, .42), M(CARBON), 0, .003) for m in (1, -1)]; shut(p, 'rear_race', P)
    # ---- wings. wing_none is simply nothing.
    deckz = -L + .20; roofed = bool(w and w.get('roof')); deck = top(deckz) if not s['hatch'] else ridge; span = min(.80, hw(-L + .3) - .10)
    if w:
        p = fresh()
        if roofed: p.foil(w['z'], w['y'], w['half'], w['chord'], M(CARBON), .10, .10)
        else:
            p.foil(w['z'], w['y'], w['half'], w['chord'], M(CARBON))
            for m in (1, -1): p.box((m * w['half'], w['y'] - .045, w['z']), (.012, .17, w['chord'] * 1.08), M(CARBON), 0, .003); d = top(w['z'] + .12); p.box((m * w['half'] * .52, (d + w['y']) / 2 - .02, w['z'] + .06), (.014, w['y'] - d + .03, .15), M(CARBON), .22, .003)
        shut(p, 'wing_stock', P)
    if s['hatch']:
        ze = zr + .08; ye = float(b.roof(ze + .12)) 
        base_y, base_z, wide = ridge - .015, max(zr + .06, rrear - .16), float(b.cabin(rrear)) - .06
    else: base_y, base_z, wide = top(-L + .10), -L + .10, span
    p = fresh(); p.foil(base_z - .02, base_y + (.055 if not s['hatch'] else .03), wide, .20, M(PAINT), .34 if not s['hatch'] else .16, .16); shut(p, 'wing_lip', P)
    lo, hi = V([-wide - .06, base_y - .12, base_z - .22]), V([wide + .06, base_y + .20, base_z + .34])
    if not s['hatch']:
        def duck(p): x, y, z = np.abs(p[..., 0]), p[..., 1], p[..., 2]; u = np.clip((-L + .34 - z) / .34, 0, 1.25); crest = b.top(z) + .135 * u ** 1.7 - .03 * (x / wide) ** 4; q = np.maximum(np.maximum(y - crest, b.top(z) - .05 - y), np.maximum(-L - .005 + .10 * (x / wide) ** 3 + .35 * (y - base_y) * 0 - z, z + L - .34)); q = smax(q, x - wide - .03, .05); return smax(q, (-L + .02 - .55 * (y - base_y)) - z, .02)
        field_part(P, 'wing_duck', PAINT, duck, lo, hi, .010, 5000)
    def gt(nm, y, half, chord, swan, mat=CARBON, ang=.14, zz=None):
        p = fresh(); z = zz if zz else (base_z + .02 if not s['hatch'] else base_z - .02); p.foil(z, y, half, chord, M(mat), ang, .14)
        for m in (1, -1):
            p.box((m * half, y - .03, z), (.010, .21, chord * 1.15), M(CARBON), 0, .003); foot = base_y - .03; x = m * half * .42
            if swan: p.box((x, (foot + y + .07) / 2, z + chord * .78), (.014, y + .07 - foot, .085), M(BLACK), -.18, .003); p.box((x, y + .062, z + chord * .32), (.014, .03, chord * .95), M(BLACK), .05, .003)
            else: p.box((x, (foot + y) / 2 - .01, z + .02), (.014, y - foot + .02, .13), M(BLACK), .20, .003)
        shut(p, nm, P)
    gt('wing_gt', base_y + (.24 if not s['hatch'] else .17), min(W - .10, .84), .27, False); gt('wing_swan', base_y + (.34 if not s['hatch'] else .22), min(W - .04, .92), .33, True)
    p = fresh(); y = base_y + .20; z = base_z - .02; p.box((0, y, z), (wide * 1.92, .014, .42), M(PAINT), -.10, .004); [(p.box((m * wide * .95, y - .035, z), (.010, .13, .46), M(PAINT), -.10, .003), p.box((m * wide * .5, (base_y + y) / 2 - .02, z + .05), (.016, y - base_y + .02, .10), M(BLACK), .1, .003)) for m in (1, -1)]; shut(p, 'wing_drag', P)
    # ---- bonnet
    h0, h1 = max(zf + .05, 0), L - .34; mid = h0 + (h1 - h0) * .46; hx = .60 if W > .9 else .54; lid = lambda x, z: b.lower(np.abs(x), 0 * x + 5, z) if False else None; surf = lambda p: b(p)
    region = lambda p, x1, za, zb, r=.05: np.maximum(np.abs(p[..., 0]) - x1, np.maximum(za - p[..., 2], p[..., 2] - zb))
    lo, hi = V([-.66, .30, h0 - .06]), V([.66, max(top(h0), top(h1)) + .30, h1 + .08])
    skin = lambda p, up, dn=.004: np.maximum(surf(p) - up, -(surf(p) + dn)); above = lambda p: b.top(p[..., 2]) - .10 - p[..., 1]
    taper = lambda p, za, zb, x0, x1: np.abs(p[..., 0]) - (x0 + (x1 - x0) * np.clip((p[..., 2] - za) / (zb - za), 0, 1))
    # The carbon bonnet is a sheet laid on the real one, point by point.
    nx, nz = 57, 61; gx, gz = np.meshgrid(np.linspace(-1, 1, nx), np.linspace(0, 1, nz), indexing='ij'); zz = h0 + (h1 - h0) * gz - .10 * gx ** 4 * (gz - .15); xx = gx * (hx + (hx * .84 - hx) * gz); q = np.stack([xx, np.full(xx.shape, top(h0) + .5), zz], -1)
    for _ in range(90): q[..., 1] -= np.clip(surf(q), -.05, .05) * .8
    n = b.normal(q.reshape(-1, 3), .006); v = q.reshape(-1, 3) + n * .0035; k = np.arange(nx * nz).reshape(nx, nz); a, c, d, e = k[:-1, :-1].ravel(), k[1:, :-1].ravel(), k[1:, 1:].ravel(), k[:-1, 1:].ravel(); t = np.concatenate([np.stack([a, d, c], 1), np.stack([a, e, d], 1)]); P.add('hood_carbon', CARBON, v, t.astype(np.int32), uv=v[:, [0, 2]], colour=COL[CARBON], normals=n)
    def vents(p):
        q = np.maximum(np.maximum(skin(p, .010), above(p)), smax(taper(p, mid - .22, mid + .16, .40, .34), np.maximum(mid - .22 - p[..., 2], p[..., 2] - mid - .16), .05)); q = smax(q, .06 - np.abs(p[..., 0]), .02)
        for i in range(4): z = mid - .15 + i * .085; zz = p[..., 2] - z + .15 * np.abs(p[..., 0]); q = np.maximum(q, -np.maximum(np.maximum(np.abs(zz) - .024, np.abs(np.abs(p[..., 0]) - .215) - .115), -(surf(p) + .006 - (zz + .024) * .5 * 0)))
        return q
    field_part(P, 'hood_vent', PAINT, vents, lo, hi, .0065, 9000)
    def scoop(p, x0=0., wide=.19, high=.085, za=None, zb=None, mouth=.012, two=False):
        za, zb = za or mid - .32, zb or mid + .20; x = np.abs(p[..., 0]) - x0 if two else np.abs(p[..., 0]); u = np.clip((p[..., 2] - za) / (zb - za), -.2, 1.2); hgt = high * step(-.05, .75, u); q = smax(surf(p) - hgt - .004, np.abs(x) - wide * (.62 + .38 * step(0, .8, u)), .035); q = np.maximum(np.maximum(q, za - p[..., 2]), p[..., 2] - zb - .06 * (surf(p) / high) * 0); q = np.maximum(q, above(p)); hole = np.maximum(np.maximum(np.maximum(surf(p) - hgt + mouth, .012 - surf(p)), np.abs(x) - wide + mouth + .006), zb - .26 - p[..., 2]); return smax(q, -hole, .006)
    field_part(P, 'hood_scoop', PAINT, scoop, lo, hi, .0075, 6000); field_part(P, 'hood_ram', PAINT, lambda p: scoop(p, .44 if s.get('scoop') else .27, .105, .060, mid - .30, mid + .18, .009, True), lo, hi, .0075, 8000)
    def cowl(p): u = np.clip((p[..., 2] - h0) / (mid + .28 - h0), -.1, 1.1); hgt = .115 * (1 - step(.05, 1, u)); q = smax(surf(p) - hgt - .004, np.abs(p[..., 0]) - .30 + .06 * u, .04); q = np.maximum(np.maximum(np.maximum(q, h0 + .02 - p[..., 2]), p[..., 2] - mid - .28), above(p)); return smax(q, -np.maximum(np.maximum(surf(p) - hgt + .014, .014 - surf(p)), np.maximum(np.abs(p[..., 0]) - .27, p[..., 2] - h0 - .16)), .006)
    field_part(P, 'hood_cowl', PAINT, cowl, lo, hi, .0075, 6000)
    # An engine that no longer fits: blower case, belt drive and a three-hole intake through the bonnet.
    y = top(mid) - .02; p = fresh(); p.box((0, y + .10, mid - .02), (.26, .17, .44), M(STEEL), 0, .02); [p.box((x, y + .10, mid - .02), (.012, .185, .43), M(STEEL), 0, .002) for x in np.linspace(-.12, .12, 7)]; p.box((0, y + .20, mid - .05), (.20, .04, .34), M(BLACK), 0, .008); p.box((0, y + .285, mid - .03), (.34, .13, .30), M(CARBON), 0, .03); [p.tube((x, y + .285, mid + .125), .046, .03, M(STEEL), M(BLACK)) for x in (-.105, 0, .105)]; [p.tube((0, yy, mid + .235), r, .06, M(STEEL), M(BLACK)) for yy, r in ((y + .13, .065), (y + .01, .05))]; p.box((0, y + .07, mid + .235), (.10, .14, .045), M(BLACK), 0, .01); p.box((0, y + .005, mid), (.36, .03, .56), M(BLACK), 0, .01); shut(p, 'hood_blower', P)
    # ---- arches
    def arch(out_, r1, soft):
        def f(p):
            x = np.abs(p[..., 0]); d = surf(p); q = np.full(d.shape, 9., np.float32)
            for za in b.axles: r = np.hypot(p[..., 1] - rad, p[..., 2] - za); fall = step(r1 + .02, .02, r - rad - .045) if soft else 1; a = np.maximum(np.maximum(rad + .040 - r, r - rad - r1 - .045), .5 * tr - x); a = np.maximum(a, np.maximum(d - out_ * fall - .004, -(d + .012))); a = np.maximum(a, x - (hw(za) + out_ + .004)); a = np.maximum(a, (fl + .03) - p[..., 1]); q = np.minimum(q, a)
            return q
        return f
    lo, hi = V([-W - .10, fl, b.axles[1] - rad - .22]), V([W + .10, rad * 2 + .22, b.axles[0] + rad + .22])
    field_part(P, 'arch_flare', PAINT, arch(.030, .105, True), lo, hi, .0105, 14000); field_part(P, 'arch_bolt', BLACK, arch(.052, .070, False), lo, hi, .0105, 14000)
    p = fresh()
    for za in b.axles:
        for a in np.radians(np.arange(18, 170, 19)):
            yy, zz = rad + (rad + .100) * math.sin(a), za + (rad + .100) * math.cos(a); x = hw(za) - .10
            while float(surf(V([[x, yy, zz]]))[0]) < .052 and x < W + .1: x += .003
            if yy > fl + .08: [p.add(bmesh.ops.create_icosphere(p.bm, subdivisions=1, radius=.0095, matrix=__import__('mathutils').Matrix.Translation(to_blender((m * x, yy, zz))))['verts'], M('Kit_Bolt'), True) for m in (1, -1)]
    shut(p, 'arch_bolt', P)
    # ---- roof
    rz = rtop - .10; ry = lambda z: float(b.roof(V(z)))
    def rscoop(p): x = np.abs(p[..., 0]); u = np.clip((p[..., 2] - rz + .34) / .40, -.1, 1); h = .075 * step(0, .8, u); d = p[..., 1] - b.roof(p[..., 2]) + .055 * (x / .7) ** 2; q = smax(d - h, x - .10 - .07 * u, .03); q = np.maximum(np.maximum(q, -d - .03), np.maximum(rz - .36 - p[..., 2], p[..., 2] - rz - .08)); return smax(q, -np.maximum(np.maximum(d - h + .011, .010 - d), np.maximum(x - .15, rz - .12 - p[..., 2])), .005)
    field_part(P, 'roof_scoop', PAINT, rscoop, V([-.24, ry(rz) - .10, rz - .40]), V([.24, ridge + .14, rz + .12]), .0065, 4000)
    p = fresh(); zz = rrear + .05; [p.box((x, ry(zz) + .012, zz - .3 * abs(x) * .3), (.008, .045, .10), M(CARBON), 0, .002) for x in np.linspace(-.42, .42, 7) * min(1, float(b.cabin(zz)) / .75)]; shut(p, 'roof_fins', P)
    p = fresh(); half = max(.34, float(b.cabin(rz)) - s['tumble'] * (ridge - s['base']) - .10); zs = (rz - .02, max(rrear + .10, rz - .85)); y = ridge + .085
    for z in zs: p.box((0, y, z), (half * 2, .022, .035), M(BLACK), 0, .006)
    for m in (1, -1): p.box((m * half * .97, y + .01, sum(zs) / 2), (.024, .024, zs[0] - zs[1] + .10), M(BLACK), 0, .006); [p.box((m * half * .97, (y + ry(z)) / 2 - .03, z), (.03, y - ry(z) + .06, .04), M(BLACK), 0, .004) for z in zs]
    p.box((0, y + .055, zs[0] + .05), (half * 1.7, .062, .05), M(BLACK), 0, .012); [p.box((x, y + .055, zs[0] + .077), (.075, .045, .008), M(LIGHT), 0, .004) for x in np.linspace(-half * .72, half * .72, 7)]; shut(p, 'roof_rack', P)
    # ---- exhausts
    def tips(nm, spots, r, mat, long=.16, shape=None):
        p = fresh()
        for x, y in spots:
            for m in ((1, -1) if x else (1,)): p.tube((m * x, y, -L + .035 - (long - .16) / 2), r, long, M(mat), M(BLACK)); p.tube((m * x, y, -L - long / 2 + .115 - (long - .16) / 2 - .06 + .0), r * 1.10, .022, M(mat), M(BLACK))
        shut(p, nm, P)
    ey = fl + .20 if fl < .16 else fl + .15; tips('exh_stock', [(.36, .33)], .045, STEEL); tips('exh_single', [(.42, ey - .02)], .066, STEEL, .22); tips('exh_quad', [(.36, ey), (.48, ey)], .042, BLACK, .17); tips('exh_centre', [(.065, ey + .06)], .052, STEEL, .20); tips('exh_titan', [(.40, ey + .02)], .058, BURNT, .30)
    p = fresh()
    for m in (1, -1):
        x = m * (sill + .055); zz = np.linspace(z0 - .05, z1 + .10, 2); mtx = lambda c, r, d: p.tube(c, r, d, M(STEEL), M(BLACK)); mtx((x, fl + .035, (zz[0] + zz[1]) / 2), .042, abs(zz[0] - zz[1])); p.tube((x, fl + .035, zz[1] - .04), .050, .12, M(BURNT), M(BLACK)); [p.box((x + m * .043, fl + .037, z), (.004, .045, .09), M(BLACK), 0, 0) for z in np.linspace(zz[1] + .15, zz[0] - .12, 9)]
    shut(p, 'exh_side', P)
    py = .36 if name in ('car_apex_gp', 'car_northstar_gp') else .50; zz = np.linspace(-L - .2, -L + .5, 1400); d = np.maximum.reduce([b(np.stack([np.full(1400, x), np.full(1400, py + y), zz], -1)) for x in (0., .25) for y in (-.04, .04)]); pz = min(float(zz[np.argmax(b(np.stack([np.full(1400, x), np.full(1400, py + y), zz], -1)) < 0)]) for x in (0., .25) for y in (-.04, 0, .04)) - .006
    P.bones = [dict(name='Tip', at=[.40, round(ey, 3), round(-L - .06, 3)]), dict(name='Plate', at=[0, py, round(pz, 4)]), dict(name='Glow', at=[round(W, 3), round(fl, 3), round(L, 3)])]; P.save('kit_' + name); print(f'{name} {time.time() - t0:.0f}s')
def rims():
    """Eight designs for a rim of outer radius 1 and half width .5 (x runs across the car, +x is the face). The game scales them to the tyre."""
    P = Pack(); R = 1.; a_ = np.linspace(0, 2 * np.pi, 96, endpoint=False)
    def lathe(nm, mat, prof, n=72):
        a = np.linspace(0, 2 * np.pi, n + 1); prof = V(prof, float); v = V([[x, r * math.cos(q), r * math.sin(q)] for x, r in prof for q in a]); m = n + 1; t = V([q for i in range(len(prof) - 1) for j in range(n) for q in ((i * m + j, i * m + j + 1, (i + 1) * m + j + 1), (i * m + j, (i + 1) * m + j + 1, (i + 1) * m + j))], np.int32); d = np.gradient(prof, axis=0); nr = np.stack([-d[:, 1], d[:, 0]], 1) * -1; nr /= np.linalg.norm(nr, axis=1, keepdims=True); nn = V([[x, r * math.cos(q), r * math.sin(q)] for x, r in nr for q in a]); f = tri_normals(v, t)
        if (f * nn).sum() < 0: t = t[:, ::-1]
        P.add(nm, mat, v, t, uv=v[:, [1, 2]], colour=COL[mat], normals=nn)
    def spokes(nm, f, tris=9000, mat='Kit_Alloy'): v, t, n = mesh(f, (-.10, -1.02, -1.02), (.62, 1.02, 1.02), .017, tris); v, t, n, uv, _ = split_uv(v, t, n); P.add(nm, mat, v, t, uv=uv, colour=COL[mat], normals=n)
    def polar(p): return np.hypot(p[..., 1], p[..., 2]), np.arctan2(p[..., 2], p[..., 1]), p[..., 0]
    def fold(a, n): w = 2 * np.pi / n; return (a + w / 2) % w - w / 2
    hub = lambda r, x, face: np.maximum(r - .20, np.maximum(-.02 - x, x - face))
    def star(n, width, face, deep, split=0, bend=0., taper=.4):
        def f(p):
            r, a, x = polar(p); g = face - deep * np.clip(r, 0, 1) ** 1.5 * 0 - deep * (1 - np.clip(r, 0, 1)) ** 1.2; b = fold(a + bend * r, n); off = np.abs(b * r); off = np.abs(off - split * (.35 + r * .65)) if split else off; wd = width * (1 - taper * r); q = smax(off - wd, np.abs(x - g + .055) - .055, .03); q = np.maximum(q, np.maximum(r - .97, .10 - r)); q = smin(q, hub(r, x, face - deep + .01), .04); q = np.maximum(q, .055 - r)
            for i in range(5): t = 2 * np.pi * i / 5; q = np.maximum(q, -np.maximum(np.hypot(p[..., 1] - .125 * np.cos(t), p[..., 2] - .125 * np.sin(t)) - .02, face - deep - .02 - x))
            return q
        return f
    lip = lambda nm, face, dish: lathe(nm, 'Kit_Dish' if dish else 'Kit_Alloy', [(-.5, .93), (-.5, 1.0), (-.44, 1.0), (-.38, .95), (.30, .95), (.40, .985), (.5, 1.0), (.505, .965), (face, .93), (face - .10, .915), (-.45, .905), (-.5, .93)])
    for nm, f, face, dish in (('rim_five', star(5, .15, .42, .16), .40, False), ('rim_split', star(5, .062, .43, .12, .105), .40, False), ('rim_ten', star(10, .055, .44, .10), .42, False), ('rim_blade', star(7, .075, .44, .14, 0, .55), .42, False), ('rim_dish', star(6, .11, .10, .06), .10, True), ('rim_mono', star(3, .16, .42, .14, .0, .0, .1), .40, False)): spokes(nm, f); lip(nm, face, dish)
    def mesh_(p): r, a, x = polar(p); g = .30 - .04 * (1 - r); q = 9.; [None for _ in ()]; b1, b2 = fold(a + .62 * r, 16), fold(a - .62 * r, 16); q = np.minimum(np.abs(b1 * r) - .020, np.abs(b2 * r) - .020); q = np.maximum(np.maximum(q, np.abs(x - g + .03) - .035), np.maximum(r - .97, .12 - r)); return np.maximum(smin(q, hub(r, x, .31), .02), .05 - r)
    spokes('rim_mesh', mesh_, 16000); lip('rim_mesh', .28, True)
    def turbo(p): r, a, x = polar(p); g = .47 + .02 * np.cos(r * 3); b = fold(a + .25 * r, 18); q = np.maximum(np.abs(x - g + .02) - .02, r - .98); slot = np.maximum(np.abs(b * r) - .055 * r, np.maximum(.50 - r, r - .86)); q = smax(q, -slot, .02); return np.maximum(smin(q, hub(r, x, .50), .03), .04 - r)
    spokes('rim_turbo', turbo, 12000); lip('rim_turbo', .45, False); P.save('rims')
if __name__ == '__main__':
    for a in sys.argv[1:] or ['rims', *SPEC]: rims() if a == 'rims' else kit(a)

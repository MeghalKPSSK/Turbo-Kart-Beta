"""Bolt-on parts for every car, shaped against that car's own bodywork, plus one set of rims and the bikes' parts.
   python3 tools/unity/build_kits.py [car_apex_gp ... rims bikes]     writes Resources/Models/kit_<id>.bytes and rims.bytes
A part is called <slot>_<name>; the garage shows one per slot. Material Kit_Paint takes the car's colour, Kit_Carbon is bare."""
import sys, math, time; from pathlib import Path
HERE = Path(__file__).resolve().parent; sys.path[:0] = [str(HERE), str(HERE.parent / 'blender'), str(HERE / 'people')]
import bpy, bmesh, numpy as np, build_race_cars as cars
from build_race_cars import smin, smax, rbox, step, Parts, surface, to_blender, bump
from build_cabins import SPEC, SIZE, mesh, split_uv, ball, cars_cap
from people import Pack, tri_normals
import parts
V = np.array; PAINT, CARBON, BLACK, STEEL, BURNT, LIGHT = 'Kit_Paint', 'Kit_Carbon', 'Trim_Black', 'Kit_Steel', 'Kit_Burnt', 'Kit_Light'
COL = {PAINT: (.8, .3, .1), CARBON: (.02, .02, .022), BLACK: (.012, .012, .013), STEEL: (.62, .62, .64), BURNT: (.42, .30, .42), LIGHT: (1, .95, .85), 'Kit_Red': (.62, .03, .03), 'Kit_Alloy': (.55, .56, .58), 'Kit_Dish': (.75, .76, .78), 'Kit_Bolt': (.35, .35, .36), 'Screen_Glass': (.02, .025, .03)}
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
    # ---- everything that has to grow out of the body
    S = parts.Shape(s, b); roofed = bool(w and w.get('roof')); deckz = -L + .20; span = min(.80, hw(-L + .3) - .10)
    if s['hatch']: base_y, base_z, wide = ridge - .015, max(zr + .06, rrear - .16), float(b.cabin(rrear)) - .06
    else: base_y, base_z, wide = top(-L + .10), -L + .10, span
    parts.bonnets(P, S, COL); parts.arches(P, S, COL); parts.wings(P, S, COL, s['hatch'], top(deckz), ridge, base_y, base_z, wide, W, w); parts.aero(P, S, COL, tr)
    # ---- roof
    rz = rtop - .10; ry = lambda z: float(b.roof(V(z)))
    def rscoop(p): x = np.abs(p[..., 0]); u = np.clip((p[..., 2] - rz + .34) / .40, -.1, 1); h = .075 * step(0, .8, u); d = p[..., 1] - b.roof(p[..., 2]) + .055 * (x / .7) ** 2; q = smax(d - h, x - .10 - .07 * u, .03); q = np.maximum(np.maximum(q, -d - .03), np.maximum(rz - .36 - p[..., 2], p[..., 2] - rz - .08)); return smax(q, -np.maximum(np.maximum(d - h + .011, .010 - d), np.maximum(x - .15, rz - .12 - p[..., 2])), .005)
    field_part(P, 'roof_scoop', PAINT, rscoop, V([-.24, ry(rz) - .10, rz - .40]), V([.24, ridge + .14, rz + .12]), .0065, 4000)
    p = fresh(); zz = rrear + .05; [p.box((x, ry(zz) + .012, zz - .3 * abs(x) * .3), (.008, .045, .10), M(CARBON), 0, .002) for x in np.linspace(-.42, .42, 7) * min(1, float(b.cabin(zz)) / .75)]; shut(p, 'roof_fins', P)
    p = fresh(); half = max(.34, float(b.cabin(rz)) - s['tumble'] * (ridge - s['base']) - .10); zs = (rz - .02, max(rrear + .10, rz - .85)); y = ridge + .085
    for z in zs: p.box((0, y, z), (half * 2, .022, .035), M(BLACK), 0, .006)
    for m in (1, -1): p.box((m * half * .97, y + .01, sum(zs) / 2), (.024, .024, zs[0] - zs[1] + .10), M(BLACK), 0, .006); [p.box((m * half * .97, (y + ry(z)) / 2 - .03, z), (.03, y - ry(z) + .06, .04), M(BLACK), 0, .004) for z in zs]
    p.box((0, y + .055, zs[0] + .05), (half * 1.7, .062, .05), M(BLACK), 0, .012); [p.box((x, y + .055, zs[0] + .077), (.075, .045, .008), M(LIGHT), 0, .004) for x in np.linspace(-half * .72, half * .72, 7)]; shut(p, 'roof_rack', P)
    ey = fl + .20 if fl < .16 else fl + .15; parts.pipes(P, S, COL, ey)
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

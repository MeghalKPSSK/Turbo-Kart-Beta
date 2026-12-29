"""Bolt-on parts that belong to the car: bonnets are whole panels pushed out of the real one, flares grow out of the arch, wings have a section.
Used by build_kits.py. Car axes: +X left, +Y up, +Z forward."""
import math, bpy, numpy as np; from scipy.spatial import cKDTree
import build_race_cars as cars, build_traffic as T; from build_traffic import Kit; from build_race_cars import to_blender
V = np.array; PAINT, CARBON, BLACK, STEEL, BURNT, LIGHT = 'Kit_Paint', 'Kit_Carbon', 'Trim_Black', 'Kit_Steel', 'Kit_Burnt', 'Kit_Light'
T.COL.update({'Kit_Red': ((.62, .03, .03), .3, .2), PAINT: ((.8, .3, .1), .3, .2), CARBON: ((.02, .02, .022), .3, .2), STEEL: ((.62, .62, .64), .3, 1), BURNT: ((.42, .30, .42), .3, 1), LIGHT: ((1, .95, .85), .3, 0), 'Kit_Alloy': ((.55, .56, .58), .3, 1), 'Kit_Bolt': ((.35, .35, .36), .3, 1)})
ss = lambda a, b, x: (lambda t: t * t * (3 - 2 * t))(np.clip((np.asarray(x, float) - a) / (b - a), 0, 1))
def give(k, name, P, col):
    """Everything in the kit as entries of the pack, keeping each corner's own normal."""
    for o in k.l:
        me = o.data; me.calc_loop_triangles(); n = len(me.loops); co = np.empty(len(me.vertices) * 3); me.vertices.foreach_get('co', co); vi = np.empty(n, np.int32); me.loops.foreach_get('vertex_index', vi); M = np.array(o.matrix_world); co = (co.reshape(-1, 3) @ M[:3, :3].T + M[:3, 3])[vi]; nr = np.empty(n * 3, np.float32); me.corner_normals.foreach_get('vector', nr); nr = nr.reshape(-1, 3)
        ax = lambda a: np.stack([a[:, 0], a[:, 2], -a[:, 1]], 1); tri = np.empty(len(me.loop_triangles) * 3, np.int32); me.loop_triangles.foreach_get('loops', tri); q, inv = np.unique(np.round(np.concatenate([ax(co), ax(nr)], 1), 4), axis=0, return_inverse=True); t = inv.reshape(-1)[tri].reshape(-1, 3).astype(np.int32); v, nn = q[:, :3], q[:, 3:]; a = np.abs(nn); uv = np.where((a[:, 1:2] >= a[:, 0:1]) & (a[:, 1:2] >= a[:, 2:3]), v[:, [0, 2]], np.where(a[:, 0:1] >= a[:, 2:3], v[:, [2, 1]], v[:, [0, 1]])); m = me.materials[0].name.split('.')[0]; P.add(name, m, v, t, uv=uv, colour=col.get(m, T.COL[m][0]), normals=nn)
    k.l = []
def sheet(P, name, mat, g, col, goal=0, flip=None, thick=0):
    """A grid of points [a, b, 3] as a skin with smooth normals, thinned where it is flat."""
    na, nb = g.shape[:2]; du, dv = np.gradient(g, axis=0), np.gradient(g, axis=1); n = np.cross(du, dv); n /= np.linalg.norm(n, axis=2, keepdims=True) + 1e-12; k = np.arange(na * nb).reshape(na, nb); a, b, c, d = k[:-1, :-1].ravel(), k[1:, :-1].ravel(), k[1:, 1:].ravel(), k[:-1, 1:].ravel(); t = np.concatenate([np.stack([a, b, c], 1), np.stack([a, c, d], 1)]).astype(np.int32)
    up = flip if flip is not None else V([0, 1., 0]); s = np.sign((n.reshape(-1, 3) @ up).sum()) or 1; n = n * s; t = t if s > 0 else t[:, ::-1]; v = np.concatenate([g.reshape(-1, 3), n.reshape(-1, 3), np.zeros((na * nb, 4))], 1).astype(np.float32)
    if goal and len(t) > goal: v, t = T.thin(v, t, goal)
    P.add(name, mat, v[:, :3].astype(float), t.astype(np.int32), uv=v[:, [0, 2]].astype(float), colour=col[mat], normals=v[:, 3:6].astype(float))
class Shape:
    def __init__(self, s, field):
        self.s, self.f = s, field; L = self.L = s['length'] / 2; b = field; along = np.linspace(min(z for z, _ in s['roof']), max(z for z, _ in s['roof']), 400); out = along[b.roof(along) > b.top(along) + .012]; self.zf, self.zr = float(out.max()), float(out.min()); self.hw = lambda z: float(b.half(V(float(z)))); self.h0 = self.zf + .035; self.w = self.hw(self.h0) * .80; self.n0 = L - s['nose'] * .5 - .10
    def lid(self, x, z):
        """Height of the bodywork from above."""
        x, z = np.broadcast_arrays(np.asarray(x, float), np.asarray(z, float)); y = np.full(x.shape, float(max(q for _, q in self.s['top'])) + .45)
        for _ in range(70): y = y - np.clip(self.f(np.stack([x, y, z], -1)), -.05, .05) * .85
        return y
    def onto(self, p, n=26):
        for _ in range(n): p = p - self.f.normal(p, .006) * np.clip(self.f(p), -.06, .06)[..., None] * .8
        return p
def bonnets(P, S, col):
    h0, n0, W = S.h0, S.n0, S.w; na, nb = 111, 121; u = np.linspace(-1, 1, na)[:, None]; v = np.linspace(0, 1, nb)[None]; a = np.abs(u); zb = h0 + np.interp(a, [0, .5, .8, .93, 1], [0, -.006, -.012, .03, .11]) + .008; zn = n0 + np.interp(a, [0, .35, .6, .8, .93, 1], [.040, .022, -.012, -.075, -.16, -.25]) - .008
    X = u * W * (1 - .07 * v) * .985; Z = zb + (zn - zb) * v; X, Z = np.broadcast_arrays(X, Z); Y = S.lid(X, Z); base = np.stack([X, Y, Z], -1); N = S.f.normal(base.reshape(-1, 3), .012).reshape(base.shape); edge = np.minimum(np.minimum((1 - a) * W, v * (n0 - h0)), (1 - v) * (n0 - h0)); rim = -.006 + .0105 * ss(0, .014, edge); L = n0 - h0; ax = np.abs(X); keep = ss(.01, .10, edge); t = (Z - h0) / L
    def panel(name, H, mat=PAINT, goal=5200): sheet(P, name, mat, base + N * rim[..., None] + np.stack([0 * X, H * keep, 0 * X], -1), col, goal)
    at = lambda H, x, z: S.lid(x, z) + H(np.abs(x), (np.asarray(z) - h0) / L) + .0045
    def slab(k, H, x0, x1, z0, z1, lift, mat, n=9, r=.02):      # a patch laid on the finished panel, corners rounded
        g = np.linspace(-1, 1, n); c, e = np.meshgrid(g, g, indexing='ij'); R = np.maximum(np.abs(c), np.abs(e)); sh = 1 - .10 * np.clip(np.abs(c) + np.abs(e) - 1.4, 0, 1) / .6; x = (x0 + x1) / 2 + c * sh * (x1 - x0) / 2; z = (z0 + z1) / 2 + e * sh * (z1 - z0) / 2; sheet(P, k, mat, np.stack([x, at(H, x, z) + lift * (R < .99) - .004 * (R >= .99), z], -1), col)
    # Carbon: the same panel in bare weave with a faint spine.
    spine = lambda x, q: .013 * (1 - ss(.12, .26, x + .10 * q)) * ss(0, .10, q) * (1 - ss(.72, 1, q)); panel('hood_carbon', spine(ax, t), CARBON)
    # Vented: a raised dome with a pair of louvred openings in it.
    dome = lambda x, q: .026 * (1 - ss(W * .52, W * .74, x + .06 * q)) * ss(0, .16, q) * (1 - ss(.60, .95, q)) + .009 * (1 - ss(.02, .045, x)) * ss(.05, .2, q) * (1 - ss(.55, .85, q)); panel('hood_vent', dome(ax, t)); k = Kit(); x0, x1, z0, z1 = W * .20, W * .50, h0 + L * .30, h0 + L * .62
    for m in (1, -1):
        slab('hood_vent', dome, *sorted((m * x0, m * x1)), z0, z1, .002, BLACK)
        for i in range(4):
            z = z0 + (i + .62) * (z1 - z0) / 4; xs = np.linspace(x0 + .012, x1 - .012, 7); y = at(dome, xs, xs * 0 + z); g = np.stack([np.stack([m * xs, y + dy, xs * 0 + z + dz], -1) for dy, dz in ((.002, .016), (.013, .004), (.021, -.013), (.018, -.017), (.004, -.004))]); sheet(P, 'hood_vent', PAINT, g, col)
    def mouth(name, H, xs, z, top, facing=1):       # the dark opening under a lip, seen from ahead (or from the screen)
        yb = S.lid(xs, xs * 0 + z); g = np.stack([np.stack([xs, yb + (top - .010) * q + .004, xs * 0 + z], -1) for q in (0, .5, 1)]); sheet(P, name, BLACK, g, col, flip=V([0, 0, float(facing)]))
    # Scoop: a teardrop that opens forwards.
    def drop(zm, back, wide, high, x0=0.):
        def H(x, q): z = h0 + q * L; r = np.clip((zm - z) / back, 0, 1); w = wide * (1 - .42 * r ** 1.3); side = 1 - ss(.72, 1.06, np.abs(x - x0) / np.maximum(w, .01)); return high * side * (1 - r ** 1.15) ** 1.1 * (1 - ss(zm, zm + .016, z)) + .010 * (1 - ss(wide, wide + .10, np.abs(x - x0))) * ss(zm + .22, zm, z) * ss(h0, h0 + .1, z)
        return H
    zm = h0 + L * .62; H = drop(zm, L * .55, .20, .088); panel('hood_scoop', H(ax, t), goal=7000); xs = np.linspace(-.150, .150, 13); mouth('hood_scoop', H, xs, zm + .013, .080)
    H2 = drop(zm - .02, L * .48, .105, .062, W * .40); panel('hood_ram', H2(ax, t), goal=7500); [mouth('hood_ram', H2, m * W * .40 + np.linspace(-.080, .080, 9), zm - .007, .055) for m in (1, -1)]
    # Cowl: rises to the windscreen, open at the back.
    cw = lambda x, q: .095 * (1 - ss(.24, .36, x + .10 * q)) * (1 - ss(-.05, .80, q)) * ss(.018, .034, q * L); panel('hood_cowl', cw(ax, t), goal=6500); xs = np.linspace(-.235, .235, 13); mouth('hood_cowl', cw, xs, h0 + .030, .082, -1)
    # Blower: ribbed case, pulleys and belt, and a hat with three red butterflies, all standing in a hole in the bonnet.
    zc = h0 + L * .42; y = float(S.lid(0., zc)); k = Kit(); panel('hood_blower', .012 * (1 - ss(.20, .26, np.maximum(ax, np.abs(Z - zc) - .08))) * 1.); k.box((-.165, y - .03, zc - .25), (.165, y + .022, zc + .25), BLACK, .012)
    case = lambda g: [(math.cos(q) * (.135 + g) * (1 if math.sin(q) > 0 else 1.0), y + .105 + math.sin(q) * (.078 + g)) for q in np.linspace(0, 2 * math.pi, 25)[:-1]]
    def bar(pts, z0, z1, m, bevel=.004):            # an outline [(x, y)] pushed along the car
        import bmesh; bm = bmesh.new(); A, B = ([bm.verts.new(to_blender((x, yy, z))) for x, yy in pts] for z in (z0, z1)); bm.faces.new(A); bm.faces.new(B[::-1]); n = len(pts); [bm.faces.new((A[i], B[i], B[(i + 1) % n], A[(i + 1) % n])) for i in range(n)]; k.keep(bm, m, bevel, 2)
    bar(case(0), zc - .20, zc + .20, STEEL); [bar(case(.007), z - .006, z + .006, STEEL, .002) for z in np.linspace(zc - .17, zc + .17, 9)]; bar(case(.012), zc + .20, zc + .222, STEEL); bar(case(.012), zc - .222, zc - .20, STEEL)
    for yy, r in ((y + .115, .062), (y + .005, .046)): k.lathe([(0, r), (.006, r + .006), (.012, r), (.040, r), (.046, r + .006), (.052, r), (.052, r * .5), (.040, r * .45), (.040, .008)], (0, yy, zc + .222), STEEL, 26, 'z')
    k.prism([(zc + .238, y - .01), (zc + .262, y - .01), (zc + .262, y + .13), (zc + .238, y + .13)], .054, .060, BLACK); k.prism([(zc + .238, y - .01), (zc + .262, y - .01), (zc + .262, y + .13), (zc + .238, y + .13)], -.060, -.054, BLACK)
    k.box((-.105, y + .175, zc - .16), (.105, y + .205, zc + .13), BLACK, .008); k.prism([(zc - .19, y + .20), (zc + .165, y + .20), (zc + .195, y + .235), (zc + .175, y + .325), (zc + .12, y + .345), (zc - .10, y + .30), (zc - .20, y + .235)], -.155, .155, CARBON, .022, 3)
    for x in (-.096, 0, .096): k.lathe([(0, .043), (.012, .045), (.016, .040), (.006, .036), (.004, .001)], (x, y + .275, zc + .176), STEEL, 22, 'z'); k.lathe([(0, .034), (.003, .034), (.003, .001)], (x, y + .275, zc + .183), 'Kit_Red', 20, 'z')
    give(k, 'hood_blower', P, col)
def arches(P, S, col):
    s, f = S.s, S.f; rad, fl = s['radius'], s['floor']; r0 = rad + .052; th = np.linspace(-.10, math.pi + .10, 61)
    def ring(name, mat, out, wide, prof, wheel, m):
        za = f.axles[wheel]; rows = []; lipx = None; R = np.array([p[0] for p in prof]); O = np.array([p[1] for p in prof]); A, Q = np.meshgrid(th, r0 + R * wide, indexing='ij'); p = np.stack([np.full(A.shape, S.hw(za) + .02), rad + np.sin(A) * Q, za + np.cos(A) * Q], -1); p[..., 1] = np.maximum(p[..., 1], fl + .01); q = S.onto(p.reshape(-1, 3)).reshape(p.shape); q[..., 0] = np.maximum(q[..., 0], s['track'] - .02)
        n = f.normal(q.reshape(-1, 3), .02).reshape(q.shape); n = n + V([.9, 0, 0]); n /= np.linalg.norm(n, axis=2, keepdims=True); ends = (ss(-.10, .22, A) * (1 - ss(math.pi - .22, math.pi + .10, A))) * .55 + .45; g = q + n * (O * out * ends)[..., None]; g[:, -2:, 1:] = p[:, -2:, 1:]; g[:, -1, 0] = g[:, -3, 0] - .10; g[:, -2, 0] = g[:, -3, 0] - .006; g[..., 0] *= m; sheet(P, name, mat, g, col, flip=V([float(m), .2, 0])); return q, n, A
    for m in (1, -1):
        for w in (0, 1):
            ring('arch_flare', PAINT, .034, .150, [(1.0, -.12), (.86, .10), (.66, .42), (.44, .78), (.22, 1.0), (.06, 1.06), (.0, 1.0), (-.02, .9), (-.02, .9)], w, m); ring('arch_bolt', BLACK, .050, .095, [(1.03, -.10), (1.0, .34), (.9, .42), (.62, .72), (.34, .96), (.10, 1.06), (.0, 1.0), (-.03, .9), (-.03, .9)], w, m)
    k = Kit()
    for za in f.axles:
        a = np.linspace(.22, math.pi - .22, 9); q = np.stack([a * 0 + S.hw(za) + .02, rad + np.sin(a) * (r0 + .074), za + np.cos(a) * (r0 + .074)], -1); q = S.onto(q); n = f.normal(q, .02) + V([.9, 0, 0]); n /= np.linalg.norm(n, axis=1, keepdims=True); q = q + n * .026
        for p in q: [k.lathe([(-.006, .009), (.005, .009), (.008, .006), (.008, .001)], (p[0] * m, p[1], p[2]), 'Kit_Bolt', 6, 'x', m) for m in (1, -1)]
    give(k, 'arch_bolt', P, col)
def foil(k, z, y, half, chord, mat, angle=.14, thick=.13, droop=.0, sweep=0.):
    """An upside-down wing with a real section."""
    import bmesh; t = (1 - np.cos(np.linspace(0, math.pi, 13))) / 2; th = 5 * thick * (.2969 * np.sqrt(t) - .126 * t - .3516 * t**2 + .2843 * t**3 - .1015 * t**4); camb = -.32 * t * (1 - t) * .55; pts = [(a, c + h) for a, c, h in zip(t, camb, th)] + [(a, c - h) for a, c, h in list(zip(t, camb, th))[::-1][1:-1]]; bm = bmesh.new(); rows = []
    for x in np.linspace(-half, half, 21):
        u = abs(x) / half; row = []
        for a, h in pts: zz, yy = (.5 - a) * chord, h * chord; row.append(bm.verts.new(to_blender((x, y - droop * u ** 2.2 + yy * math.cos(angle) - zz * math.sin(angle), z - sweep * u ** 2 + zz * math.cos(angle) + yy * math.sin(angle)))))
        rows.append(row)
    n = len(pts); [bm.faces.new((a[i], a[(i + 1) % n], b[(i + 1) % n], b[i])) for a, b in zip(rows[:-1], rows[1:]) for i in range(n)]; [bm.faces.new(r) for r in (rows[0], rows[-1])]; k.keep(bm, mat, 0, angle=.9)
def wings(P, S, col, hatch, deck, ridge, base_y, base_z, wide, W, stock):
    L = S.L; s = S.s
    def tail(name, high, mat, reach, back):         # grown out of the boot lid
        xs = np.linspace(-1, 1, 61); w = wide + (.02 if hatch else -.02); z1 = base_z + .015 if hatch else -L + .022; q = np.linspace(0, 1, 13); X, Q = np.meshgrid(xs * w, q, indexing='ij'); end = 1 - ss(.80, 1.0, np.abs(X) / w); bow = .055 * (np.abs(X) / w) ** 2.4 if hatch else (s['tail'] + .01) * (np.abs(X) / S.hw(-L + .1)) ** 3; Z = z1 + reach * (1 - Q) + bow; Y = np.maximum(S.lid(X, Z), S.f.top(Z) - .055 * (np.abs(X) / w) ** 4 - .015) if not hatch else S.f.roof(Z) - .055 * (X / .7) ** 2
        crest = Y + .0045 - .012 * (1 - end) + high * end * Q ** 2.1; g = np.stack([X, crest, Z - back * Q ** 3 * end], -1); lip = g[:, -1]; under = np.stack([lip[:, 0], lip[:, 1] - .010, lip[:, 2] - .001], -1); foot = np.stack([lip[:, 0], np.minimum(Y[:, -1] - .015, lip[:, 1] - .011), z1 + bow[:, 0] + .012], -1); sheet(P, name, mat, g, col, 2600); sheet(P, name, mat, np.stack([lip, under, foot], 1), col, flip=V([0, 0, -1.]))
    tail('wing_lip', .034, PAINT, .17, .03); 
    if not hatch: tail('wing_duck', .105, PAINT, .34, .075)
    def plate(k, x, y, z, c, up, dn, mat): k.prism([(z + c * .60, y - dn * .35), (z + c * .50, y + up * .55), (z + c * .20, y + up), (z - c * .62, y + up), (z - c * .70, y + up * .6), (z - c * .62, y - dn), (z + c * .05, y - dn)], x - .005, x + .005, mat, .004)
    def stand(k, x, foot, y, z, c, swan):
        if swan: k.prism([(z + c * .95, foot), (z + c * .55, foot), (z + c * .62, y + .035), (z + c * .40, y + .070), (z - c * .02, y + .028), (z - c * .05, y + .050), (z + c * .38, y + .100), (z + c * .74, y + .075)], x - .0065, x + .0065, BLACK, .004)
        else: k.prism([(z + c * .62, foot), (z + c * .05, foot), (z - c * .16, y - .012), (z + c * .22, y - .012)], x - .0065, x + .0065, BLACK, .004)
        k.box((x - .03, foot - .004, z + c * .02), (x + .03, foot + .008, z + c * .98 if swan else z + c * .66), BLACK, .004)
    def big(name, up, half, c, swan, mat=CARBON, ang=.15, two=False):
        k = Kit(); y, z = base_y + up, base_z + (-.02 if not hatch else -.03); foil(k, z, y, half, c, mat, ang, .12, .018, .03); 
        if two: foil(k, z - c * .62, y + .058, half, c * .36, mat, ang + .42, .11, .018, .03)
        for m in (1, -1):
            plate(k, m * half, y - .012, z - (.10 if two else .03), c * (1.05 if two else .95), .105, .105, CARBON); x = m * half * .46; zz = z + (c * .35 if swan else c * .15); foot = (float(S.lid(x, min(zz + .05, 0))) if not hatch else float(S.f.roof(V(zz + .05))) - .055 * (x / .7) ** 2); stand(k, x, foot, y, z, c, swan)
        give(k, name, P, col)
    big('wing_gt', .235 if not hatch else .17, min(W - .10, .84), .27, False); big('wing_swan', .315 if not hatch else .22, min(W - .04, .91), .32, True, two=True)
    k = Kit(); y, z = base_y + .20, base_z - .03; k.prism([(z + .22, y - .045), (z + .215, y - .025), (z - .21, y + .040), (z - .235, y + .055), (z - .235, y + .040), (z - .20, y + .022)], -wide, wide, PAINT, .004); [(k.prism([(z + .24, y - .10), (z + .24, y - .01), (z - .20, y + .085), (z - .25, y + .085), (z - .25, y - .05)], m * wide - .005, m * wide + .005, PAINT, .004), k.rod((m * wide * .5, base_y - .02, z + .10), (m * wide * .5, y - .02, z + .09), .011, STEEL, 10), k.rod((m * wide * .5, base_y - .02, z + .12), (m * wide * .5, y + .02, z - .10), .009, STEEL, 10)) for m in (1, -1)]; give(k, 'wing_drag', P, col)
    if stock:
        k = Kit(); w = stock; foil(k, w['z'], w['y'], w['half'], w['chord'], CARBON, .10 if w.get('roof') else .13, .11 if w.get('roof') else .12, .012, .02)
        if not w.get('roof'): [(plate(k, m * w['half'], w['y'] - .02, w['z'], w['chord'] * .9, .075, .085, CARBON), stand(k, m * w['half'] * .52, float(S.lid(m * w['half'] * .52, w['z'] + .12)), w['y'], w['z'], w['chord'], False)) for m in (1, -1)]
        give(k, 'wing_stock', P, col)
def aero(P, S, col, tr):
    """Splitters, skirts and diffusers cut to the car's own outline."""
    s, f, L = S.s, S.f, S.L; fl = s['floor']; hw = S.hw; u = np.linspace(0, 1, 15); nose = lambda g, back=.36: [(float(a * (hw(L - .08) * .985 + g)), float(L - s['nose'] * a ** 2.6 - s['rake'] * -.12 + g * (1 - .4 * a) - .01)) for a in u] + [(hw(L - .30) + g * .9 - .004, L - s['nose'] - .16), (hw(L - back) + g * .6 - .012, L - s['nose'] - back)]
    def slab(k, pts, y, th, mat, bevel=.004):
        import bmesh; full = pts + [(-x, z) for x, z in pts[::-1] if x > 1e-6]; bm = bmesh.new(); A, B = ([bm.verts.new(to_blender((x, yy, z))) for x, z in full] for yy in (y, y + th)); bm.faces.new(A); bm.faces.new(B[::-1]); n = len(full); [bm.faces.new((A[i], B[i], B[(i + 1) % n], A[(i + 1) % n])) for i in range(n)]; k.keep(bm, mat, bevel, 2)
    def side(k, pts, y, th, mat, bevel=.004):
        import bmesh
        for m in (1, -1): bm = bmesh.new(); A, B = ([bm.verts.new(to_blender((m * x, yy, z))) for x, z in pts] for yy in (y, y + th)); bm.faces.new(A); bm.faces.new(B[::-1]); n = len(pts); [bm.faces.new((A[i], B[i], B[(i + 1) % n], A[(i + 1) % n])) for i in range(n)]; k.keep(bm, mat, bevel, 2)
    k = Kit(); slab(k, nose(.016), fl + .004, .016, CARBON); give(k, 'front_stock', P, col)
    k = Kit(); slab(k, nose(.046), fl - .010, .012, CARBON); slab(k, nose(.022), fl + .004, .040, PAINT, .012); [k.prism([(L - s['nose'] - .20, fl), (L - s['nose'] - .06, fl), (L - s['nose'] - .10, fl + .085), (L - s['nose'] - .20, fl + .10)], m * (hw(L - .3) + .020) - .005, m * (hw(L - .3) + .020) + .005, CARBON, .003) for m in (1, -1)]; give(k, 'front_street', P, col)
    k = Kit(); slab(k, nose(.095), fl - .018, .014, CARBON); slab(k, nose(.018), fl + .000, .034, CARBON, .008); [k.rod((m * .30, fl - .005, L + .055), (m * .27, fl + .20, L - .02), .0065, STEEL, 8) for m in (1, -1)]; zz = L - s['nose'] - .02
    for m in (1, -1):
        k.prism([(zz - .17, fl - .02), (zz + .10, fl - .02), (zz + .06, fl + .05), (zz - .17, fl + .115)], m * (hw(L - .25) + .062) - .005, m * (hw(L - .25) + .062) + .005, CARBON, .003)
        for y, c in ((fl + .175, .24), (fl + .305, .19)):      # dive planes, following the corner of the bumper
            zs = np.linspace(zz + .08, zz + .08 - c, 9); q = S.onto(np.stack([zs * 0 + hw(L - .2) + .03, y + (zs[0] - zs) * .30, zs], -1)); out = q + np.stack([np.sin(np.linspace(.15, math.pi * .62, 9)) * .072, zs * 0 + .012, zs * 0 + .01], -1); g = np.stack([q - V([.02, 0, 0]), (q + out) / 2 - V([0, .004, 0]), out], 1); g[..., 0] *= m; sheet(P, 'front_race', CARBON, g, col); sheet(P, 'front_race', CARBON, g - V([0, .006, 0]), col, flip=V([0, -1., 0])); e = np.stack([out - V([0, .006, 0]), out + V([0, .016, 0])], 1); e[..., 0] *= m; sheet(P, 'front_race', CARBON, e, col, flip=V([float(m), 0, 0]))
    give(k, 'front_race', P, col); z0, z1 = f.axles[0] - s['radius'] - .085, f.axles[1] + s['radius'] + .085; zs = np.linspace(z0, z1, 13); sill = V([hw(z) - s['tuck'] * .75 for z in zs]); line = lambda g, taper=0.: [(float(x + g * (1 - taper * abs(2 * i / 12 - 1) ** 3)), float(z)) for i, (x, z) in enumerate(zip(sill, zs))] + [(float(sill.min() - .12), float(z1)), (float(sill.min() - .12), float(z0))]
    k = Kit(); side(k, line(.014), fl + .006, .020, CARBON); give(k, 'skirt_stock', P, col); k = Kit(); side(k, line(.050, .5), fl - .008, .012, CARBON); side(k, line(.026, .3), fl + .004, .060, PAINT, .016); give(k, 'skirt_street', P, col)
    k = Kit(); side(k, line(.098, .35), fl - .014, .012, CARBON); side(k, line(.012), fl - .002, .040, CARBON, .008); [k.prism([(z1 + .02, fl - .012), (z1 + .40, fl - .012), (z1 + .14, fl + .080), (z1 + .03, fl + .105)], m * (sill[-1] + .062) - .005, m * (sill[-1] + .062) + .005, CARBON, .003) for m in (1, -1)]; [k.rod((m * (sill[6] + .070), fl - .004, z), (m * (sill[6] + .0), fl + .11, z), .005, STEEL, 6) for z in (z0 - .30, z1 + .52) for m in (1, -1)]; give(k, 'skirt_blade', P, col)
    # Diffusers: a ramp under the tail with curved strakes hanging from it.
    def ramp(name, half, long, rise, n, tail, fences):
        k = Kit(); q = np.linspace(0, 1, 11); z = -L + long - q * (long + tail); y = fl + .012 + rise * q ** 1.7; prof = list(zip(z, y)) + list(zip(z[::-1], y[::-1] + .012)); k.prism(prof, -half, half, CARBON); low = lambda a: np.interp(a, [0, .25, .8, 1], [fl + .006, fl + .000, fl + .012, fl + .055 + rise * .2])
        for x in np.linspace(-half, half, n): edge = fences and abs(abs(x) - half) < 1e-6; k.prism([(float(a), float(b)) for a, b in zip(z[1:], y[1:] + .004)] + [(float(a), float(low(c)) - (.018 if edge else 0)) for a, c in list(zip(z[1:], q[1:]))[::-1]], x - .0045, x + .0045, CARBON, .002)
        give(k, name, P, col)
    ramp('rear_stock', .46, .34, .085, 5, .005, False); ramp('rear_street', .60, .46, .125, 6, .035, True); ramp('rear_race', .68, .62, .165, 8, .115, True)
    pts = [(hw(-L + .10) * .93 * a, -L - .012 + s['tail'] * a ** 3 + (.0 if a < .9 else .03)) for a in u] + [(hw(-L + .35) - .01, -L + .33), (hw(-L + .35) - .10, -L + .33)]; k = Kit(); slab(k, [(x + (.018 if x > 0 else 0), z - .020) for x, z in pts], fl + .135, .034, PAINT, .010); give(k, 'rear_street', P, col)
def pipes(P, S, col, ey):
    L, s = S.L, S.s; fl = s['floor']
    def tips(name, spots, r, mat, long, slash=0.):
        k = Kit()
        for x, y in spots:
            for m in ((1, -1) if x else (1,)): k.lathe([(-.16, r * .92), (0, r * .94), (long - .012, r), (long - .003, r * 1.045), (long + .003, r * 1.02), (long + .001, r * .90), (long - .05, r * .84), (long - .10, r * .80)], (m * x, y, -L + .035), mat, 30, 'z', -1, False, False); k.lathe([(long - .095, r * .82), (long - .095, .001)], (m * x, y, -L + .035), BLACK, 24, 'z', -1, False, False)
        give(k, name, P, col)
    tips('exh_stock', [(.36, .33)], .045, STEEL, .085); tips('exh_single', [(.42, ey - .02)], .068, STEEL, .13); tips('exh_quad', [(.33, ey), (.45, ey)], .046, STEEL, .10); tips('exh_centre', [(.066, ey + .06)], .054, STEEL, .12); tips('exh_titan', [(.40, ey + .02)], .060, BURNT, .20)
    k = Kit(); z0, z1 = S.f.axles[0] - s['radius'] - .10, S.f.axles[1] + s['radius'] + .14; x = S.hw(0) - s['tuck'] * .75 + .030
    for m in (1, -1):
        for y, r in ((fl + .045, .036),): k.lathe([(0, r * .8), (.03, r), (z0 - z1 - .16, r), (z0 - z1 - .10, r * 1.18), (z0 - z1 - .004, r * 1.22), (z0 - z1, r * 1.16), (z0 - z1 - .05, r * 1.02)], (m * x, y, z0), STEEL, 22, 'z', -1, False, False); k.lathe([(z0 - z1 - .05, r * 1.04), (z0 - z1 - .05, .001)], (m * x, y, z0), BLACK, 20, 'z', -1, False, False); k.lathe([(z0 - z1 - .10, r * 1.19), (z0 - z1 - .02, r * 1.24)], (m * x, y, z0), BURNT, 22, 'z', -1, False, False)
        n = 7
        for i in range(n): z = z0 - .10 - i * (z0 - z1 - .34) / (n - 1); k.lathe([(-.014, .0375), (-.012, .0415), (.012, .0415), (.014, .0375)], (m * x, fl + .045, z), BLACK, 18, 'z', 1, False, False)
    give(k, 'exh_side', P, col)

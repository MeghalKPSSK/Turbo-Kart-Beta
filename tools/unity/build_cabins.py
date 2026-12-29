"""The inside of every car: dash, pillars, roof lining, doors, console and seats, carved from the car's own shape so it all fits.
   python3 tools/unity/build_cabins.py [car_apex_gp ...]     writes Resources/Models/cabin_<id>.bytes and wheel.bytes"""
import sys, os, time; from pathlib import Path
HERE = Path(__file__).resolve().parent; sys.path[:0] = [str(HERE), str(HERE.parent / 'blender'), str(HERE / 'people')]
import bpy, numpy as np, build_race_cars as cars, build_more_cars as more
from build_race_cars import smin, smax, rbox, Body
from people import Pack, tri_normals
from skimage.measure import marching_cubes
SPEC = {**{k: v for k, v in cars.CARS.items() if k.startswith('car_')}, **more.MORE}
SIZE = dict(car_apex_gp=(1.93, 1.17), car_vector_gp=(1.91, 1.42), car_emberline_gp=(1.96, 1.33), car_northstar_gp=(2, 1.01), car_kitsune=(1.92, 1.31), car_regent=(1.93, 1.42), car_bastion=(2.02, 1.72), car_brigand=(1.9, 1.3), car_pip=(1.74, 1.4), car_tempest=(2, 1.09), car_halcyon=(1.95, 1.26), car_norden=(1.88, 1.44))
def eye(name): w, r = SIZE[name]; return np.array([.36 * w / 1.93, r - .235, -.16])
def poly(a, b, pts):
    """Signed distance to a closed outline in the plane."""
    P = np.asarray(pts, float); d = np.full(a.shape, 1e9, np.float32); inside = np.zeros(a.shape, bool)
    for i in range(len(P)):
        (x0, y0), (x1, y1) = P[i - 1], P[i]; ex, ey = x1 - x0, y1 - y0; wx, wy = a - x0, b - y0; t = np.clip((wx * ex + wy * ey) / (ex * ex + ey * ey + 1e-12), 0, 1); d = np.minimum(d, (wx - ex * t) ** 2 + (wy - ey * t) ** 2); cross = ((y0 <= b) != (y1 <= b)); 
        with np.errstate(divide='ignore', invalid='ignore'): inside ^= cross & (a < (b - y0) / (y1 - y0 + 1e-12) * ex + x0)
    return np.where(inside, -1, 1) * np.sqrt(d)
def windows(s, body):
    """The same outlines the glass is painted with (paint_sheet)."""
    roof, base = body.roof, s['base']; along = np.linspace(min(z for z, _ in s['roof']), max(z for z, _ in s['roof']), 400); out = along[roof(along) > body.top(along) + .012]; zf, zr = float(out.max()), float(out.min()); ridge = max(y for _, y in s['roof']); rf = max(z for z, y in s['roof'] if y > ridge - .06); rr = min(z for z, y in s['roof'] if y > ridge - .075); low = base + .045
    a, b = zr + (.30 if not s['hatch'] else .46), zf - .20; zz = np.linspace(a, b, 26); side = cars.inset([(a, low)] + [(z, y) for z, y in ((z, max(low + .006, float(roof(z)) - .075)) for z in zz) if y > low + .02] + [(b, low)], .016)
    wb = float(body.cabin(zf - .12)) - .06; wt = max(.2, float(body.cabin(rf)) - s['tumble'] * (ridge - base) - .075); half = [(zf - .02, 0), (zf - .05, wb * .7), (zf - .14, wb + .03), (rf - .05, wt + .05), (rf - .10, 0)]; front = half + [(z, -x) for z, x in half[::-1]]
    bb = max(.16, float(body.cabin(zr + .2)) - .07); bt = max(.15, float(body.cabin(rr)) - s['tumble'] * (ridge - base) - .085); bl = zr + (.10 if not s['hatch'] else .035); half = [(bl, 0), (bl, bb * .92), (bl + .08, bb), (rr - .05, bt), (rr - .02, 0)]; back = half + [(z, -x) for z, x in half[::-1]]; return side, front, back, zf, zr, ridge, rf
class Cabin:
    def __init__(self, name):
        self.s = s = SPEC[name]; self.body = Body(s); self.e = eye(name); self.side, self.front, self.back, self.zf, self.zr, self.ridge, self.rf = windows(s, self.body); self.floor = s['floor'] + .07; self.belt = s['base'] - .02
    def frame(self, p):
        """Windscreen pillars, roof rails, the header over the screen and the pillars behind: padded tubes that follow the cabin's corner."""
        s, b = self.s, self.body; ax = np.abs(p[..., 0]); q = np.stack([ax, p[..., 1], p[..., 2]], -1); lo = self.belt + .02
        def corner(z): y = float(b.roof(z)) - .050; return np.array([max(.12, float(b.cabin(z)) - s['tumble'] * max(0, y - s['base']) - .06 * max(0, y - s['base']) ** 2 - .040), max(y, lo), z])
        front = [z for z in np.linspace(self.rf - .02, self.zf, 14) if float(b.roof(z)) - .045 > lo]; back = [z for z in np.linspace(self.zr + .06, self.rf - .02, 11)]; out = np.full(ax.shape, 9., np.float32)
        for zs, ra, rb in ((front, .026, .034), (back, .034, .026)):
            P = [corner(z) for z in zs]
            for i, (a, c) in enumerate(zip(P[:-1], P[1:])): t = i / (len(P) - 1); out = np.minimum(out, cars_cap(q, a, c, ra + (rb - ra) * t, ra + (rb - ra) * (t + 1 / (len(P) - 1))))
        a = corner(self.rf - .05); m = np.array([0, float(b.roof(self.rf - .05)) - .040, self.rf - .02]); out = smin(out, cars_cap(q, m, a, .026, .026), .02); vis = rbox(np.abs(ax - .33), p[..., 1], p[..., 2] - .25 * (p[..., 1] - m[1]), (0, m[1] - .028, m[2] - .02), (.20, .006, .055), .006); return np.minimum(out, vis)
    def shell(self, p, d=None):
        """Roof lining, pillars and doors: a skin just inside the car's, open where the glass is."""
        d = self.body(p) if d is None else d; x, y, z = p[..., 0], p[..., 1], p[..., 2]; e = self.e; thick = .017 + .030 * cars.step(self.belt + .05, self.belt - .12, y); q = np.abs(d + .026 + thick) - thick
        holes = np.minimum(np.maximum(poly(z, y, self.side), .22 - np.abs(x)), np.minimum(np.maximum(poly(z, x, self.front), self.belt - .05 - y), np.maximum(poly(z, x, self.back), self.belt - .10 - y))); q = smax(q, -holes, .022)
        # The rail along the bottom of the side glass, and the arm rest.
        ax = np.abs(x); wall = self.body.cabin(z) - .055; q = smin(q, rbox(ax, y, z, (0, self.belt - .30, .02), (0, .030, .30), .02) if False else np.maximum(np.maximum(wall - .035 - ax, np.abs(y - self.belt + .27) - .030), np.abs(z - e[2] - .22) - .34), .035)
        q = smax(q, np.where((y > self.floor + .15) & (y < self.belt + .03), self.body.cabin(z) - .050 - .10 * np.clip(self.belt - y - .22, 0, .4) - ax, -1), .02)     # room for the elbows
        q = smin(q, self.frame(p), .012)
        return np.maximum(np.maximum(q, self.floor - y), np.maximum(z - self.zf - .02, self.zr - .02 - z))
    def dash(self, p, d=None):
        d = self.body(p) if d is None else d; x, y, z = p[..., 0], p[..., 1], p[..., 2]; e = self.e; face = e[2] + .70; top = min(e[1] - .245, max(self.belt + .08, e[1] - .31)) + .028 * np.exp(-((z - face - .10) / .12) ** 2); a = y - top; lean = face + .10 * np.clip((top - y) / .12, 0, 1.1) - .16 * cars.step(e[1] - .42, e[1] - .75, y); q = smax(a, lean - z, .045)
        q = smax(q, e[1] - .62 - y, .05); q = smin(q, np.maximum(rbox(x, y, z, (0, e[1] - .60, face + .17), (.15, .30, .16), .05), 0 * x - 1), .06)
        # A cowl over the dials, a groove across, and round vents.
        c = rbox(x, y, z, (e[0], e[1] - .213, face + .045), (.165, .040, .105), .038); q = smin(q, c, .035); q = smax(q, -rbox(x, y, z, (e[0], e[1] - .228, face - .055), (.138, .042, .062), .012), .006); q = smax(q, -np.maximum(np.abs(y - e[1] + .345) - .0035, z - face - .13), .004)
        for vx in (e[0] + .235, e[0] - .235, -.10 - .0, -e[0] - .235): r = np.hypot(x - vx, y - e[1] + .300); q = smax(q, -np.maximum(np.abs(r - .024) - .010, np.abs(z - face - .02) - .05), .004)
        q = smin(q, rbox(x, y, z + .25 * (y - e[1] + .32), (-.005, e[1] - .30, face - .004), (.118, .062, .016), .014), .008)       # the screen
        # Everything ahead of the glass, under the bonnet, is closed off in black.
        ahead = np.maximum(d + .010, self.zf - .10 - z); q = np.minimum(np.maximum(q, d + .022), ahead); return q
    def console(self, p):
        x, y, z = p[..., 0], p[..., 1], p[..., 2]; e = self.e; t = self.floor; h = np.clip(e[1] - .60, t + .12, t + .42); q = rbox(x, y, z, (0, (t + h) / 2, e[2] + .22), (.095, (h - t) / 2, .52), .035); q = smin(q, rbox(x, y, z, (0, h + .025, e[2] - .10), (.085, .045, .17), .03), .03); q = smax(q, -rbox(x, y, z, (-.0, h + .02, e[2] + .20), (.035, .035, .045), .03), .008); return q
    def seat(self, p, m):
        x, y, z = p[..., 0] - m * self.e[0], p[..., 1], p[..., 2]; e = self.e; h = e[1] - .72; h = max(h, self.floor + .06); a = np.abs(x); q = rbox(a, y - .10 * np.clip(z - e[2] - .10, 0, 1), z, (0, h - .03, e[2] + .10), (.235, .065, .25), .05); q = smin(q, rbox(a, y, z, (.215, h + .02, e[2] + .06), (.035, .065, .22), .03), .03)
        zb = z + .30 * (y - h); w = .235 - .06 * cars.step(h + .42, h + .62, y); b = rbox(a, y, zb, (0, h + .30, e[2] - .17), (.0, .34, .055), .05); b = np.maximum(np.maximum(np.abs(y - h - .29) - .35, np.abs(zb - e[2] + .17) - .055), a - w); b = smax(b, a - w, .05) ; b = b - .0; b = smin(b, np.maximum(rbox(a, y, zb, (.205, h + .22, e[2] - .115), (.032, .24, .055), .03), 0 * a - 1), .035); b = smin(b, rbox(a, y, zb, (0, h + .70, e[2] - .165), (.125, .075, .05), .045), .03); b = smax(b, -np.maximum(np.abs(a - .075) - .035, np.maximum(np.abs(y - h - .585) - .016, 0 * a - 1)), .012)
        return smin(q, b, .03)
def mesh(f, lo, hi, step, ratio, clean=2):
    ax = [np.arange(a, b, step, dtype=np.float32) for a, b in zip(lo, hi)]; g = np.stack(np.meshgrid(*ax, indexing='ij'), -1); val = np.concatenate([f(q) for q in np.array_split(g, 12)], 0).astype(np.float32); v, t, _, _ = marching_cubes(val, 0, spacing=(step,) * 3); v = v + np.array(lo)
    bpy.ops.wm.read_factory_settings(use_empty=True); me = bpy.data.meshes.new('m'); me.from_pydata(v.tolist(), [], t.tolist()); o = bpy.data.objects.new('m', me); bpy.context.scene.collection.objects.link(o); m = o.modifiers.new('d', 'DECIMATE'); m.ratio = min(1, ratio / len(t)); e = o.evaluated_get(bpy.context.evaluated_depsgraph_get()).data; v = np.empty(len(e.vertices) * 3, np.float32); e.vertices.foreach_get('co', v); v = v.reshape(-1, 3).astype(float); e.calc_loop_triangles(); t = np.empty(len(e.loop_triangles) * 3, np.int32); e.loop_triangles.foreach_get('vertices', t); t = t.reshape(-1, 3)
    def grad(p, h=.004): return np.stack([f(p + np.eye(3)[k] * h) - f(p - np.eye(3)[k] * h) for k in range(3)], -1)
    n = grad(v); n /= np.linalg.norm(n, axis=1, keepdims=True) + 1e-9
    for _ in range(clean):
        w = tri_normals(v, t); w = w * np.sign((w * n).sum(1, keepdims=True).sum() + 1e-9); ok = np.abs((w * n).sum(1)) > .93; v = v - n * np.clip(f(v), -.003, .003)[:, None] * .7 * ok[:, None]; n = grad(v); n /= np.linalg.norm(n, axis=1, keepdims=True) + 1e-9
    n = grad(v); n /= np.linalg.norm(n, axis=1, keepdims=True) + 1e-9; w = np.cross(v[t[:, 1]] - v[t[:, 0]], v[t[:, 2]] - v[t[:, 0]]); 
    if (w * n[t[:, 0]]).sum() < 0: t = t[:, ::-1]
    # Where the field's normal and the triangle's disagree (thin edges), trust the triangles.
    tn = tri_normals(v, t); bad = (tn * n).sum(1) < .75; n[bad] = tn[bad]; return v, t.astype(np.int32), n
def cut(v, t, n, y):
    """Parts triangles along the plane at height y."""
    v, n, out, made = list(v), list(n), [], {}
    def on(a, b):
        k = (min(a, b), max(a, b))
        if k not in made: u = (y - v[a][1]) / (v[b][1] - v[a][1]); made[k] = len(v); v.append(v[a] + (v[b] - v[a]) * u); m = n[a] + (n[b] - n[a]) * u; n.append(m / (np.linalg.norm(m) + 1e-9))
        return made[k]
    for q in t.tolist():
        up = [v[i][1] >= y for i in q]; c = sum(up)
        if c in (0, 3): out.append(q); continue
        k = up.index(c == 1); a, b, d = q[k], q[(k + 1) % 3], q[(k + 2) % 3]; e, f = on(a, b), on(a, d); out += [[a, e, f], [e, b, d], [e, d, f]]
    return np.array(v), np.array(out, np.int32), np.array(n)
def boxuv(v, n): a = np.abs(n); k = a.argmax(1); return np.where((k == 0)[:, None], v[:, [2, 1]], np.where((k == 1)[:, None], v[:, [0, 2]], v[:, [0, 1]]))
def split_uv(v, t, n):
    """Box mapping with the seams cut: corners are parted wherever neighbouring triangles use different sides of the box."""
    k = np.abs(n[t].sum(1)).argmax(1); key = t * 3 + k[:, None]; u, inv = np.unique(key, return_inverse=True); i, side = u // 3, u % 3; q = v[i]; uv = np.where((side == 0)[:, None], q[:, [2, 1]], np.where((side == 1)[:, None], q[:, [0, 2]], q[:, [0, 1]])); return q, inv.reshape(-1, 3).astype(np.int32), n[i], uv, i
def build(name):
    t0 = time.time(); c = Cabin(name); s = c.s; e = c.e; P = Pack(); W = max(h for _, h in s['half']) + .02
    whole = lambda q: np.minimum(np.minimum(c.shell(q), c.dash(q)), np.minimum(c.console(q), np.minimum(c.seat(q, 1), c.seat(q, -1))))
    def room(v, n): o = np.ones(len(v)); 
    def put(nm, mat, f, lo, hi, step, tris, col, part=None):
        v, t, n = mesh(f, lo, hi, step, tris)
        if part: v, t, n = cut(v, t, n, part[2])
        o = np.zeros(len(v)); 
        for h, w in ((.03, .2), (.08, .25), (.2, .3), (.42, .25)): o += w * np.clip(whole(v + n * h) / h, 0, 1)
        for nm, mat, t, col in ((nm, mat, t, col),) if not part else ((nm, mat, t[v[t].mean(1)[:, 1] >= part[2]], col), (part[0], part[1], t[v[t].mean(1)[:, 1] < part[2]], part[3])): q, tt, m, uv, i = split_uv(v, t, n); P.add(nm, mat, q, tt, uv=uv, shade=np.clip(o[i] * 1.15, .06, 1), colour=col, normals=m)
    z0, z1 = c.zr - .05, c.zf + .06
    put('Lining', 'Cabin_Lining', c.shell, (-W, c.floor - .02, z0), (W, c.ridge + .05, z1), .0095, 34000, (.30, .30, .31), part=('Doors', 'Cabin_Leather', c.belt + .012, (.075, .072, .078)))
    put('Dash', 'Cabin_Soft', c.dash, (-W, c.e[1] - .72, e[2] + .50), (W, e[1] - .10, c.zf + .05), .0085, 26000, (.055, .055, .06)); put('Cowl', 'Cabin_Soft', lambda q: np.maximum(np.maximum(c.body(q) + .010, c.zf - q[..., 2]), .42 - q[..., 1]), (-W, .40, c.zf - .02), (W, e[1], s['length'] / 2), .024, 3500, (.02, .02, .022))
    put('Console', 'Cabin_Leather', c.console, (-.14, c.floor - .02, e[2] - .36), (.14, e[1] - .40, e[2] + .80), .009, 5000, (.075, .072, .078)); put('Seat', 'Cabin_Leather', lambda q: np.minimum(c.seat(q, -1), c.seat(q, 1)), (-e[0] - .30, c.floor - .02, e[2] - .62), (e[0] + .30, e[1] + .12, e[2] + .40), .0125, 12000, (.075, .072, .078))
    h = float(np.clip(e[1] - .60, c.floor + .12, c.floor + .42)); lev = lambda q: smin(smin(cars_cap(q, (0, h, e[2] + .36), (0, h + .115, e[2] + .335), .0065, .0065), ball(q, (0, h + .13, e[2] + .332), .023), .012), np.maximum(cars_cap(q, (0, h - .02, e[2] + .36), (0, h + .035, e[2] + .355), .05, .012), -1 + 0 * q[..., 0]), .01); put('Lever', 'Cabin_Metal', lev, (-.07, h - .05, e[2] + .28), (.07, h + .17, e[2] + .43), .005, 2500, (.5, .5, .52))
    mz = s['roof'][-1][0] - (.42 if s['base'] < 1 else .5); P.bones = [dict(name='Lever', at=[0, round(h + .13, 4), round(float(e[2]) + .332, 4)]), dict(name='Door', at=[round(float(c.body.half(mz)) + .02, 4), round(s['base'] + .10, 4), round(mz - .037, 4)])]; P.save('cabin_' + name); print(f'{name} {time.time() - t0:.0f}s')
def ball(p, c, r): return np.linalg.norm(p - np.array(c), axis=-1) - r
def cars_cap(p, a, b, ra, rb): a, b = np.array(a, float), np.array(b, float); d = b - a; t = np.clip((p - a) @ d / (d @ d), 0, 1); return np.linalg.norm(p - a - t[..., None] * d, axis=-1) - (ra + (rb - ra) * t)
def wheel():
    """A sports wheel: thick where the thumbs rest, flat at the bottom, three spokes and a pad. Its middle is the origin; the driver looks along +Z."""
    R, r = .172, .0155
    def rim(p): x, y, z = p[..., 0], p[..., 1], p[..., 2]; a = np.arctan2(y, np.abs(x)); q = np.hypot(np.hypot(x, y) - R, z) - r - .0035 * np.exp(-((a - .52) / .16) ** 2); return q
    def spokes(p):
        x, y, z = np.abs(p[..., 0]), p[..., 1], p[..., 2]; zz = z + .028 * (1 - np.clip(np.hypot(x, y) / R, 0, 1)) * -1; a = np.maximum(np.maximum(np.abs(y - .006 + .10 * (x - .05) * 0) - (.022 - .055 * np.clip(x - .06, 0, .1)), np.abs(zz) - .0055), np.maximum(x - R, .03 - x)); b = np.maximum(np.maximum(x - (.024 - .04 * np.clip(-y - .06, 0, .1)), np.abs(zz) - .0055), np.maximum(-y - R, y + .03)); return np.minimum(smax(a, a, .004), b) - .002
    def pad(p): x, y, z = np.abs(p[..., 0]), p[..., 1], p[..., 2]; d = np.sqrt((x / .060) ** 2 + ((y + .004) / .050) ** 2); return smax((d - 1) * .05, np.abs(z - .018) - .020 + .010 * d ** 2, .012)
    P = Pack()
    for nm, m, f, st, tr, col in (('Rim', 'Cabin_Grip', rim, .004, 14000, (.035, .035, .038)), ('Spokes', 'Cabin_Metal', spokes, .0035, 5000, (.16, .16, .17)), ('Pad', 'Cabin_Soft', pad, .004, 3000, (.05, .05, .055))):
        v, t, n = mesh(f, (-.20, -.20, -.05), (.20, .20, .06), st, tr)
        if nm == 'Rim': a = np.arctan2(v[:, 1], v[:, 0]); b = np.arctan2(v[:, 2], np.hypot(v[:, 0], v[:, 1]) - R); k = np.round((a[t] - a[t[:, :1]]) / 6.2832); uv = np.stack([a * R, b * r], 1); far = (np.abs(k).max(1) > 0) | (np.ptp(b[t], 1) > 3); P.add(nm, m, v, t[~far], uv=uv, colour=col, normals=n); P.add(nm, m, v, t[far], uv=uv * [1, 0], colour=col, normals=n)
        else: q, t, n, uv, i = split_uv(v, t, n); P.add(nm, m, q, t, uv=uv, colour=col, normals=n)
    P.save('wheel')
if __name__ == '__main__':
    for a in sys.argv[1:] or ['wheel', *SPEC]: wheel() if a == 'wheel' else build(a)

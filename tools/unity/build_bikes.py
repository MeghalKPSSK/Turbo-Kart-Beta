"""The Unity game's motorcycles, sculpted like the cars: every panel is a signed distance field.

    python3 tools/unity/build_bikes.py [bike_vector ...] [--look]

A panel is a side view (a closed outline in z, y) given a width along its length, rounded over
and, for fairings, hollowed out so the engine shows. Lamps and stripes are cut from the same
surface, so they follow it exactly. Frame, forks, wheels and pipes are swept tubes. The rider is
the racer figure, seated with inverse kinematics. Metres; +X left, +Y up, +Z forward.
"""
import math
import sys
from pathlib import Path

import bpy
import bmesh
import numpy as np
from mathutils import Matrix, Vector
from skimage.measure import marching_cubes

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE.parent / "blender"))
from build_race_cars import V, curve, rbox, smax, smin, step, surface, to_blender  # noqa: E402

OUT = HERE / "models"
SCALE = 1.07
FIELD_H = 0.003


# ---------------------------------------------------------------------------------- fields
def smooth(points, rounds=2):
    """Chaikin's corner cutting on a closed outline. Repeat a point to keep its corner tighter."""
    p = V(points, dtype=np.float64)
    for _ in range(rounds):
        q = np.roll(p, -1, 0)
        p = np.stack([p * 0.75 + q * 0.25, p * 0.25 + q * 0.75], 1).reshape(-1, 2)
    keep = np.linalg.norm(p - np.roll(p, 1, 0), axis=1) > 1e-4
    return p[keep]


def outline(poly, a, b):
    """Signed distance to a closed polygon."""
    d = np.full(np.broadcast(a, b).shape, 1e9)
    inside = np.zeros(d.shape, bool)
    for (x0, y0), (x1, y1) in zip(poly, np.roll(poly, -1, 0)):
        ex, ey = x1 - x0, y1 - y0
        wx, wy = a - x0, b - y0
        t = np.clip((wx * ex + wy * ey) / max(ex * ex + ey * ey, 1e-12), 0, 1)
        d = np.minimum(d, (wx - ex * t) ** 2 + (wy - ey * t) ** 2)
        cross = (y0 > b) != (y1 > b)
        inside ^= cross & (a < (x1 - x0) * (b - y0) / (y1 - y0 if abs(y1 - y0) > 1e-12 else 1e-12) + x0)
    return np.where(inside, -1, 1) * np.sqrt(d)


def panel(poly, width, k=0.04, tall=None, shell=0.0, crown=0.0, rounds=2, cut=(), gap=0.0):
    """poly: side view [(z, y)]. width: [(z, half width)]. tall: [(y, share of that width)]."""
    pts, w = smooth(poly, rounds), curve(width)
    share = curve(tall) if tall else (lambda y: 1.0)

    def field(x, y, z):
        half = np.maximum(w(z) * share(y), 0.004)
        ax = np.abs(x)
        side = outline(pts, z, y) + crown * (ax / np.maximum(half, 0.02)) ** 2
        d = smax(side, (ax - half) * 0.92, k)
        if shell:
            d = np.maximum(d, -(d + shell))
        if gap:
            d = smax(d, gap - ax, 0.01)
        for c in cut:
            d = smax(d, -c(x, y, z), 0.008)
        return d
    return field


wheel_gap = lambda z0, y0, r: (lambda x, y, z: np.hypot(y - y0, z - z0) - r)
hole = lambda poly, rounds=2: (lambda x, y, z, p=smooth(poly, rounds): outline(p, z, y))
ball = lambda c, r: (lambda x, y, z: (np.sqrt(sum(((v - ci) / ri) ** 2 for v, ci, ri in zip((np.abs(x), y, z), c, r))) - 1) * min(r))
union = lambda k, *f: (lambda x, y, z: __import__("functools").reduce(lambda a, b: smin(a, b, k), [g(x, y, z) for g in f]))


def inlay(field, poly, view="side", lift=0.0016, depth=0.004, rounds=1, both=True, low=None):
    """A lamp or stripe: the skin of `field` inside an outline drawn on the side or front view."""
    pts = smooth(poly, rounds)

    def made(x, y, z):
        d = field(x, y, z)
        a, b = (z, y) if view == "side" else (np.abs(x) if both else x, y)
        d = np.maximum(np.maximum(d - lift, -(d + depth)), outline(pts, a, b))
        if low is not None:
            d = np.maximum(d, low - z)
        return d
    return made


# ---------------------------------------------------------------------------------- meshes
class Kit:
    def __init__(self):
        self.nodes = []

    def solid(self, field, low, high, cell, tris, material):
        tris = int(tris * 0.52)
        axes = [np.arange(a, b + cell, cell) for a, b in zip(low, high)]
        grid = np.meshgrid(*axes, indexing="ij")
        values = np.concatenate([field(*(g[i:i + 16] for g in grid)) for i in range(0, len(axes[0]), 16)], 0)
        if values.min() > 0:
            print("  empty panel", material.name)
            return
        verts, faces, _, _ = marching_cubes(np.pad(values, 1, constant_values=1.0), 0, spacing=(cell,) * 3)
        verts = verts + V(low) - cell
        mesh = bpy.data.meshes.new("p")
        mesh.from_pydata([to_blender(v) for v in verts], [], faces[:, ::-1].tolist())
        node = bpy.data.objects.new("p", mesh)
        bpy.context.scene.collection.objects.link(node)
        bpy.context.view_layer.objects.active = node
        node.select_set(True)
        if len(faces) > tris:
            dec = node.modifiers.new("d", "DECIMATE")
            dec.ratio = tris / len(faces)
            bpy.ops.object.modifier_apply(modifier="d")
        mesh = node.data
        p = V([(v.co.x, v.co.z, -v.co.y) for v in mesh.vertices])

        def normal(q, e):
            g = np.stack([field(*(q + V(o) * e).T) - field(*(q - V(o) * e).T) for o in ((1, 0, 0), (0, 1, 0), (0, 0, 1))], -1)
            return g / np.maximum(np.linalg.norm(g, axis=-1, keepdims=True), 1e-9)
        n = normal(p, FIELD_H)
        p = p - n * np.clip(field(*p.T), -cell, cell)[:, None] * 0.8
        n = normal(p, FIELD_H)
        for v, q in zip(mesh.vertices, p):
            v.co = to_blender(q)
        mesh.update()
        if sum(f.normal.dot(to_blender(n[f.vertices[0]])) for f in mesh.polygons) < 0:
            mesh.flip_normals()
        for f in mesh.polygons:
            f.use_smooth = True
        mesh.materials.append(material)
        mesh.normals_split_custom_set_from_vertices([to_blender(q) for q in n])
        node.select_set(False)
        self.nodes.append(node)

    def _done(self, bm, material, sharp=38):
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        for f in bm.faces:
            f.smooth = True
        for e in bm.edges:
            if len(e.link_faces) == 2 and e.calc_face_angle(0) > math.radians(sharp):
                e.smooth = False
        mesh = bpy.data.meshes.new("p")
        bm.to_mesh(mesh)
        bm.free()
        mesh.materials.append(material)
        node = bpy.data.objects.new("p", mesh)
        bpy.context.scene.collection.objects.link(node)
        self.nodes.append(node)
        return node

    def sweep(self, path, size, material, sides=12, box=False, per=6, mirror=False, up=(0, 1, 0)):
        """A tube along a path. size: radius, or (half width, half height), or one of those per point."""
        if mirror:
            self.sweep([(-x, y, z) for x, y, z in path], size, material, sides, box, per, False, up)
        pts, sizes = V(path, dtype=float), size if isinstance(size, list) else [size] * len(path)
        sizes = V([(s, s) if np.isscalar(s) else s for s in sizes], dtype=float)
        if len(pts) > 2 and per > 1:                                # Catmull-Rom through the points
            P, S = np.vstack([2 * pts[0] - pts[1], pts, 2 * pts[-1] - pts[-2]]), np.vstack([sizes[0], sizes, sizes[-1]])
            out, wide = [], []
            for i in range(1, len(P) - 2):
                for t in np.linspace(0, 1, per, endpoint=False):
                    a, b, c, d = P[i - 1:i + 3]
                    out.append(0.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3))
                    wide.append(S[i] * (1 - t) + S[i + 1] * t)
            pts, sizes = V([*out, P[-2]]), V([*wide, S[-2]])
        bm, rings = bmesh.new(), []
        if box:
            r = 0.72
            loop = [(1, r), (r, 1), (-r, 1), (-1, r), (-1, -r), (-r, -1), (r, -1), (1, -r)]
        else:
            loop = [(math.cos(a), math.sin(a)) for a in np.linspace(0, 2 * math.pi, sides, endpoint=False)]
        for i, p in enumerate(pts):
            t = pts[min(i + 1, len(pts) - 1)] - pts[max(i - 1, 0)]
            t /= np.linalg.norm(t)
            s = np.cross(V(up, dtype=float), t)
            if np.linalg.norm(s) < 0.05:
                s = np.cross(V([0, 0, 1.0]), t)
            s /= np.linalg.norm(s)
            q = np.cross(t, s)
            rings.append([bm.verts.new(to_blender(p + s * a * sizes[i][0] + q * b * sizes[i][1])) for a, b in loop])
        for a, b in zip(rings[:-1], rings[1:]):
            for i in range(len(a)):
                j = (i + 1) % len(a)
                bm.faces.new((a[i], a[j], b[j], b[i]))
        bm.faces.new(rings[0]); bm.faces.new(rings[-1])
        return self._done(bm, material)

    def lathe(self, profile, material, at=(0, 0, 0), seg=40, closed=True, sharp=30):
        """Spun about the axle (X). profile: [(x, radius)]."""
        bm = bmesh.new()
        rings = [[bm.verts.new(to_blender((at[0] + x, at[1] + r * math.cos(a), at[2] + r * math.sin(a)))) for x, r in profile] for a in np.linspace(0, 2 * math.pi, seg, endpoint=False)]
        n = len(profile)
        for a, b in zip(rings, rings[1:] + rings[:1]):
            for i in range(n if closed else n - 1):
                j = (i + 1) % n
                bm.faces.new((a[i], a[j], b[j], b[i]))
        return self._done(bm, material, sharp)

    def box(self, c, half, material, turn=0.0, bevel=0.006, yaw=0.0, mirror=False):
        if mirror:
            self.box((-c[0], c[1], c[2]), half, material, turn, bevel, -yaw)
        bm = bmesh.new()
        m = Matrix.Translation(to_blender(c)) @ Matrix.Rotation(yaw, 4, "Z") @ Matrix.Rotation(turn, 4, "X") @ Matrix.Diagonal((half[0] * 2, half[2] * 2, half[1] * 2, 1))
        bmesh.ops.create_cube(bm, size=1, matrix=m)
        if bevel:
            bmesh.ops.bevel(bm, geom=list(bm.edges), offset=bevel, segments=2, affect="EDGES")
        return self._done(bm, material)

    def join(self, name):
        bpy.ops.object.select_all(action="DESELECT")
        for o in self.nodes:
            o.select_set(True)
        bpy.context.view_layer.objects.active = self.nodes[0]
        bpy.ops.object.join()
        node = bpy.context.view_layer.objects.active
        node.name = node.data.name = name
        self.nodes = []
        return node


def materials():
    m = surface
    return dict(
        paint=m("VehiclePaint", (0.5, 0.05, 0.04), 0.22, 0.25), second=m("Paint_Second", (0.02, 0.022, 0.026), 0.3, 0.2), carbon=m("Aero_Carbon", (0.012, 0.013, 0.015), 0.4, 0.2),
        black=m("Trim_Black", (0.012, 0.012, 0.013), 0.6, 0.0), seat=m("Seat_Vinyl", (0.016, 0.016, 0.018), 0.75, 0.0), alloy=m("Frame_Alloy", (0.42, 0.43, 0.45), 0.3, 1.0),
        dark=m("Engine_Cast", (0.05, 0.05, 0.055), 0.45, 0.8), chrome=m("Chrome", (0.75, 0.75, 0.77), 0.14, 1.0), gold=m("Fork_Gold", (0.68, 0.46, 0.12), 0.25, 1.0), steel=m("Pipe_Steel", (0.42, 0.36, 0.31), 0.25, 1.0),
        tyre=m("Tyre_Rubber", (0.012, 0.012, 0.012), 0.85, 0.0), rim=m("Wheel_Alloy", (0.03, 0.03, 0.034), 0.3, 0.7), disc=m("Brake_Disc", (0.5, 0.5, 0.5), 0.3, 1.0), caliper=m("Brake_Caliper", (0.55, 0.03, 0.02), 0.35, 0.1),
        glass=m("Screen_Glass", (0.02, 0.025, 0.03), 0.06, 0.1), lamp=m("Lamp_Head", (1, 1, 1), 0.2, 0.0), tail=m("Lamp_Tail", (0.6, 0.01, 0.01), 0.3, 0.0), plate=m("Plate", (0.8, 0.8, 0.78), 0.5, 0.0), dash=m("Dash", (0.03, 0.05, 0.07), 0.15, 0.0))


# ---------------------------------------------------------------------------------- the machines
# wb wheelbase, rf/rr wheel radii, tf/tr tyre widths, rake degrees. Style picks the bodywork below.
BIKES = {
    "bike_vector": dict(style="sport", wb=1.42, rf=0.300, rr=0.318, tf=0.120, tr=0.195, rake=24, engine="four", pipe="low", seat=(0.845, -0.30), bars="clip", rider="tuck"),
    "bike_solstice": dict(style="endurance", wb=1.45, rf=0.300, rr=0.318, tf=0.120, tr=0.190, rake=24, engine="four", pipe="low", seat=(0.845, -0.32), bars="clip", rider="half"),
    "bike_wasp": dict(style="small", wb=1.36, rf=0.295, rr=0.305, tf=0.105, tr=0.150, rake=25, engine="twin", pipe="side", seat=(0.80, -0.28), bars="clip", rider="half"),
    "bike_phantasm": dict(style="electric", wb=1.47, rf=0.305, rr=0.325, tf=0.125, tr=0.205, rake=23, engine="pack", pipe=None, seat=(0.83, -0.32), bars="clip", rider="tuck"),
    "bike_nightjar": dict(style="naked", wb=1.41, rf=0.300, rr=0.316, tf=0.120, tr=0.185, rake=24, engine="four", pipe="side", seat=(0.835, -0.27), bars="wide", rider="sit"),
    "bike_magpie": dict(style="cafe", wb=1.43, rf=0.305, rr=0.312, tf=0.112, tr=0.165, rake=26, engine="vee", pipe="twin", seat=(0.80, -0.32), bars="clip", rider="half"),
    "bike_driftwood": dict(style="scrambler", wb=1.46, rf=0.335, rr=0.325, tf=0.112, tr=0.160, rake=27, engine="twin", pipe="high", seat=(0.86, -0.26), bars="high", rider="sit", knobbly=True),
    "bike_goliath": dict(style="cruiser", wb=1.66, rf=0.320, rr=0.330, tf=0.135, tr=0.240, rake=30, engine="vee", pipe="twin", seat=(0.70, -0.34), bars="wide", rider="low"),
}


def wheel(k, m, r, w, front, knobbly=False):
    """At the origin, axle along X."""
    h, rim = w / 2, r - (0.078 if not knobbly else 0.095)
    tyre = [(-h * 0.80, rim), (-h * 0.98, rim + 0.022), (-h, rim + 0.036)]
    for a in np.linspace(-1, 1, 13):
        x = a * h
        tyre.append((x, r - (1 - math.sqrt(max(0, 1 - (abs(a) * 0.965) ** 2.2))) * (0.040 + w * 0.05)))
    tyre += [(h, rim + 0.036), (h * 0.98, rim + 0.022), (h * 0.80, rim)]
    k.lathe(tyre, m["tyre"], seg=56, sharp=50)
    if knobbly:
        for i in range(28):
            a = i / 28 * 2 * math.pi
            for x, shift, wide in ((0.0, 0, 0.26), (-0.62, 0.5, 0.2), (0.62, 0.5, 0.2)):
                b = a + shift * 2 * math.pi / 28
                rr = r - (0.0 if x == 0 else 0.013) + 0.002
                k.box((x * h, rr * math.cos(b), rr * math.sin(b)), (h * wide, 0.009, 0.019), m["tyre"], turn=-b, bevel=0.003)
    b = h * 0.80
    k.lathe([(-b, rim + 0.008), (-b - 0.004, rim - 0.004), (-b + 0.006, rim - 0.014), (-b * 0.5, rim - 0.026), (b * 0.5, rim - 0.026), (b - 0.006, rim - 0.014), (b + 0.004, rim - 0.004), (b, rim + 0.008), (b - 0.012, rim + 0.004), (-b + 0.012, rim + 0.004)], m["rim"], seg=56)
    k.lathe([(-0.050, 0.0125), (-0.050, 0.034), (-0.030, 0.046), (0.030, 0.046), (0.050, 0.034), (0.050, 0.0125)], m["rim"], seg=24)
    for i in range(5):                                              # five spokes, each splitting in two
        a = i / 5 * 2 * math.pi
        at = lambda rad, turn=0.0: (0, rad * math.cos(a + turn), rad * math.sin(a + turn))
        mid = 0.045 + (rim - 0.07) * 0.42
        k.sweep([at(0.038), at(mid)], [(0.019, 0.021), (0.013, 0.014)], m["rim"], box=True, up=(1, 0, 0))
        for s in (1, -1):
            k.sweep([at(mid - 0.012), at(rim - 0.018, s * 0.235)], [(0.012, 0.012), (0.012, 0.0085)], m["rim"], box=True, up=(1, 0, 0))
    ring = lambda x, r0, r1, t: k.lathe([(x - t, r0), (x - t, r1), (x + t, r1), (x + t, r0)], m["disc"], seg=48)
    if front:
        for s in (1, -1):
            ring(s * 0.066, 0.108, 0.158, 0.0025)
            k.lathe([(s * 0.066 - 0.003, 0.040), (s * 0.066 - 0.003, 0.112), (s * 0.066 + 0.003, 0.112), (s * 0.066 + 0.003, 0.040)], m["gold"], seg=10)
    else:
        ring(-0.070, 0.055, 0.112, 0.0025)
        k.lathe([(0.082, 0.040), (0.082, 0.098), (0.088, 0.103), (0.094, 0.098), (0.094, 0.040)], m["steel"], seg=44)
    k.sweep([(-0.105, 0, 0), (0.105, 0, 0)], 0.0125, m["chrome"], 10)


def chassis(k, m, s):
    zf, zr = s["wb"] / 2, -s["wb"] / 2
    rake = math.radians(s["rake"])
    up = V([0, math.cos(rake), -math.sin(rake)])
    long = 0.735 if s["style"] != "scrambler" else 0.80
    leg = 0.105 if s["style"] != "cruiser" else 0.125
    foot = V([0, s["rf"], zf - 0.035])
    head = foot + up * long
    usd = s["style"] not in ("cafe", "cruiser")
    for x in (leg, -leg):                                           # forks
        a = lambda t: tuple(V([x, 0, 0]) + foot + up * t)
        k.sweep([a(-0.03), a(0.12)], [(0.027, 0.032), (0.025, 0.028)], m["dark"] if usd else m["alloy"], 14)
        k.sweep([a(0.10), a(0.40)], 0.0205 if usd else 0.026, m["chrome"] if usd else m["alloy"], 16)
        k.sweep([a(0.31), a(long + 0.03)], 0.0275 if usd else 0.0205, m["gold"] if usd else m["chrome"], 18)
        k.sweep([a(long + 0.03), a(long + 0.045)], 0.017, m["caliper"], 14)
        k.box((x * 0.86, s["rf"] + 0.065, zf - 0.155), (0.022, 0.046, 0.030), m["caliper"], turn=-0.5)
    for t, hz in ((0.44, 0.045), (long - 0.03, 0.040)):
        c = foot + up * t
        k.box((0, c[1], c[2] - 0.018), (leg + 0.032, 0.014, hz), m["alloy"] if t > 0.5 else m["dark"], turn=rake)
    k.sweep([tuple(foot + up * 0.44 + V([0, 0, -0.05])), tuple(head + V([0, 0, -0.045]))], 0.03, m["dark"], 14)
    # Bars, grips, levers.
    kind = s["bars"]
    if kind == "clip":
        g0, g1 = head + V([leg, -0.035, -0.01]), head + V([0.335, -0.075, -0.115])
        k.sweep([tuple(g0), tuple(g1)], 0.0115, m["black"], 10, mirror=True)
        grip = (g0 + (g1 - g0) * 0.48, g1 + (g1 - g0) * 0.02)
    else:
        rise, wide = (0.115, 0.40) if kind == "high" else (0.055, 0.385)
        pts = [(0, 0.03, 0.01), (0.09, 0.035, 0.01), (0.17, rise, -0.005), (wide * 0.72, rise + 0.012, -0.035), (wide, rise + 0.004, -0.085)]
        pts = [tuple(head + V(p)) for p in pts]
        k.sweep(pts, 0.0125, m["black"], 12, mirror=True)
        grip = (V(pts[3]), V(pts[4]))
    k.sweep([tuple(grip[0]), tuple(grip[1])], 0.0185, m["black"], 14, mirror=True)
    along = (grip[1] - grip[0]) / np.linalg.norm(grip[1] - grip[0])
    lever = grip[0] - along * 0.03
    k.box(tuple(lever), (0.022, 0.018, 0.022), m["dark"], mirror=True)
    k.sweep([tuple(lever + V([0.01, -0.005, 0.035])), tuple(lever + along * 0.07 + V([0, -0.008, 0.055])), tuple(lever + along * 0.165 + V([0, -0.01, 0.05]))], [(0.007, 0.004), (0.006, 0.004), (0.005, 0.004)], m["alloy"], 8, mirror=True)
    if kind != "clip" or s["style"] == "cafe":
        end = grip[1]
        k.sweep([tuple(end), tuple(end + V([0.028, 0.02, -0.005])), tuple(end + V([0.035, 0.072, -0.02]))], 0.0055, m["black"], 8, mirror=True)
        for sx in (1, -1):
            c = (sx * (end[0] + 0.035), end[1] + 0.085, end[2] - 0.022)
            k.lathe([(-0.043, 0.0001), (-0.041, 0.012), (0.041, 0.012), (0.043, 0.0001)], m["black"], at=c, seg=20)
    # Frame.
    pivot = V([0.13, 0.385, -0.235])
    neck = V([0.045, head[1] - 0.06, head[2] - 0.055])
    if s["style"] in ("cafe", "scrambler", "cruiser"):              # tubes round the engine
        k.sweep([tuple(neck), (0.10, 0.62, 0.30), (0.12, 0.30, 0.24), (0.13, 0.205, 0.08), (0.13, 0.215, -0.14), tuple(pivot)], 0.0165, m["black"], 12, mirror=True)
        k.sweep([tuple(neck), (0.07, s["seat"][0] - 0.06, -0.02), tuple(pivot + V([-0.02, 0.12, 0.02])), tuple(pivot)], 0.0175, m["black"], 12, mirror=True)
    else:                                                           # twin spar
        k.sweep([tuple(neck), (0.135, 0.755, 0.17), (0.160, 0.645, -0.05), (0.150, 0.50, -0.205), tuple(pivot + V([0.012, -0.05, 0]))], [(0.020, 0.052), (0.019, 0.058), (0.019, 0.055), (0.021, 0.048), (0.022, 0.040)], m["alloy"], box=True, mirror=True, up=(1, 0, 0) if False else (0, 1, 0))
    tail_y = s["seat"][0]
    k.sweep([(0.075, tail_y - 0.15, -0.16), (0.07, tail_y - 0.045, -0.45), (0.045, tail_y + (0.03 if s["style"] not in ("cruiser", "cafe") else -0.02), -0.70)], 0.0125, m["black"], 10, mirror=True)
    # Swinging arm, shock, chain, pegs.
    axle = V([0.125 if s["tr"] < 0.2 else 0.145, s["rr"], zr])
    k.sweep([tuple(pivot), (axle[0] + 0.01, (pivot[1] + axle[1]) / 2 + 0.045, (pivot[2] + zr) / 2), tuple(axle)], [(0.018, 0.042), (0.017, 0.040), (0.015, 0.026)], m["alloy"] if s["style"] not in ("cruiser", "electric") else m["dark"], box=True, mirror=True)
    k.sweep([(-0.13, 0.385, -0.235), (0.13, 0.385, -0.235)], 0.026, m["dark"], 14)
    k.sweep([(axle[0] - 0.01, s["rr"], zr), (axle[0] + 0.028, s["rr"], zr)], 0.022, m["chrome"], 6, mirror=True)
    if s["style"] in ("cafe", "scrambler", "cruiser"):
        a, b = V([0.155, s["rr"] + 0.03, zr + 0.04]), V([0.115, tail_y - 0.10, zr + 0.17 if s["style"] != "cruiser" else zr + 0.26])
        for i in range(9):
            c = a + (b - a) * (0.18 + i * 0.075)
            k.sweep([tuple(c - (b - a) * 0.013), tuple(c + (b - a) * 0.013)], 0.027, m["chrome"], 12, mirror=True)
        k.sweep([tuple(a), tuple(b)], 0.017, m["gold"], 12, mirror=True)
    else:
        a, b = V([0, 0.40, -0.31]), V([0, 0.66, -0.24])
        k.sweep([tuple(a), tuple(b)], 0.019, m["gold"], 12)
        for i in range(8):
            c = a + (b - a) * (0.2 + i * 0.085)
            k.sweep([tuple(c - (b - a) * 0.016), tuple(c + (b - a) * 0.016)], 0.033, m["caliper"], 14)
    for y0, y1 in ((0.385 + 0.034, s["rr"] + 0.098), (0.385 - 0.034, s["rr"] - 0.098)):
        k.sweep([(0.088, y0, -0.225), (0.088, y1, zr)], (0.006, 0.009), m["steel"], box=True)
    peg = {"low": (0.50, 0.26), "sit": (0.36, -0.16), "tuck": (0.415, -0.30), "half": (0.40, -0.27)}[s["rider"]]
    k.sweep([(0.135, peg[0], peg[1]), (0.225, peg[0], peg[1])] if s["rider"] != "low" else [(0.13, 0.33, 0.30), (0.25, 0.33, 0.33)], 0.011, m["black"], 10, mirror=True)
    if s["rider"] != "low":
        k.sweep([tuple(pivot + V([0.015, 0.02, 0])), (0.150, peg[0], peg[1])], [(0.007, 0.03), (0.007, 0.022)], m["alloy"], box=True, mirror=True)
    k.box((-0.112, s["rr"] + 0.075, zr + 0.085), (0.018, 0.030, 0.026), m["caliper"], turn=0.7)
    return head, grip, peg


def engine(k, m, s):
    kind, cruiser = s["engine"], s["style"] == "cruiser"
    dz = 0.02 if not cruiser else 0.05
    if kind == "pack":                                              # batteries in a finned case, motor behind
        core = lambda x, y, z: smin(rbox(x, y, z, (0, 0.47, 0.06), (0.135, 0.185, 0.20), 0.035) + 0.0035 * np.sign(np.sin(y * 150)), np.maximum(np.hypot(y - 0.37, z + 0.17) - 0.105, np.abs(x) - 0.155), 0.02)
        k.solid(core, (-0.18, 0.2, -0.32), (0.18, 0.72, 0.32), 0.006, 9000, m["dark"])
        k.lathe([(0.150, 0.02), (0.166, 0.03), (0.168, 0.075), (0.155, 0.09)], m["alloy"], at=(0, 0.37, -0.17), seg=32, closed=False)
        return
    case = lambda x, y, z: smin(rbox(x, y, z - dz, (0, 0.335, -0.06), (0.135, 0.095, 0.185), 0.05), smin(rbox(x, y, z - dz, (0, 0.235, -0.02), (0.10, 0.05, 0.13), 0.03), np.maximum(np.hypot(y - 0.355, z + 0.02 - dz) - 0.098, np.abs(x + 0.02) - 0.165), 0.02), 0.03)
    k.solid(case, (-0.21, 0.16, -0.30 + dz), (0.21, 0.50, 0.20 + dz), 0.006, 9000, m["dark"])
    for sx, y, z, r in ((-1, 0.355, -0.02, 0.080), (1, 0.350, 0.0, 0.066), (1, 0.385, -0.215, 0.036)):   # clutch, generator and sprocket covers
        x0 = 0.142 if sx > 0 else 0.183
        prof = [(sx * (x0 - 0.01), r + 0.012), (sx * (x0 + 0.004), r + 0.010), (sx * (x0 + 0.010), r * 0.86), (sx * (x0 + 0.010), r * 0.60), (sx * (x0 + 0.004), r * 0.55), (sx * (x0 + 0.004), 0.001)]
        k.lathe(prof, m["alloy"] if s["style"] in ("cafe", "cruiser", "scrambler") else m["dark"], at=(0, y, z + dz), seg=32, closed=False)
        for i in range(7):
            a = i / 7 * 2 * math.pi
            k.sweep([(sx * x0, y + (r + 0.004) * math.cos(a), z + dz + (r + 0.004) * math.sin(a)), (sx * (x0 + 0.010), y + (r + 0.004) * math.cos(a), z + dz + (r + 0.004) * math.sin(a))], 0.0045, m["chrome"], 6)

    def cylinder(lean, base, tall, half, fins):
        c, sn = math.cos(lean), math.sin(lean)

        def f(x, y, z):
            u, v = (y - base[0]) * c + (z - base[1] - dz) * sn, -(y - base[0]) * sn + (z - base[1] - dz) * c      # up the bore, across it
            barrel = rbox(x, u, v, (0, tall * 0.33, 0), (half, tall * 0.36, 0.070), 0.022)
            if fins:
                barrel = barrel - 0.013 * (np.sin(u * 2 * math.pi / 0.0235) > 0.1) * step(0.0, 0.03, u) + 0.004
            top = rbox(x, u, v, (0, tall * 0.80, 0), (half + 0.010, tall * 0.17, 0.082), 0.03)
            return smin(barrel, top, 0.008)
        return f
    if kind == "vee":
        for lean, base in ((0.42, (0.40, 0.055)), (-0.36, (0.40, -0.10))):
            f = cylinder(lean, base, 0.30, 0.080, True)
            k.solid(f, (-0.12, 0.36, -0.36 + dz), (0.12, 0.76, 0.34 + dz), 0.005, 11000, m["alloy"] if cruiser else m["dark"])
            for sx in (1, -1):
                q = V([sx * 0.095, base[0] + 0.24 * math.cos(lean), base[1] + dz + 0.24 * math.sin(lean)])
                k.box(tuple(q), (0.006, 0.034, 0.046), m["chrome"], turn=-lean, bevel=0.004)
    else:
        half = 0.175 if kind == "four" else 0.115
        k.solid(cylinder(0.42, (0.40, 0.03), 0.30, half, kind == "twin"), (-half - 0.03, 0.36, -0.10), (half + 0.03, 0.76, 0.32), 0.006, 9000, m["dark"])
        # Radiator, with its fins.
        k.box((0, 0.545, 0.305), (0.165, 0.125, 0.016), m["black"], turn=0.18)
        for i in range(11):
            k.box((0, 0.445 + i * 0.020, 0.325 - (i - 5) * 0.0036), (0.150, 0.0022, 0.003), m["alloy"], turn=0.18, bevel=0)


def pipes(k, m, s):
    kind = s["pipe"]
    if not kind:
        return
    four = s["engine"] == "four"
    ports = (-0.13, -0.045, 0.045, 0.13) if four else (-0.055, 0.055)
    can = lambda a, b, size, body: (k.sweep([a, tuple(V(a) * 0.86 + V(b) * 0.14), tuple(V(a) * 0.1 + V(b) * 0.9), b], [(size[0] * 0.55, size[1] * 0.55), size, size, (size[0] * 0.9, size[1] * 0.9)], body, 20, per=4),
                                    k.sweep([tuple(V(a) * 0.04 + V(b) * 0.96), tuple(V(a) * -0.03 + V(b) * 1.03)], (size[0] * 0.62, size[1] * 0.62), m["black"], 16))
    if s["engine"] == "vee":
        dz = 0.05 if s["style"] == "cruiser" else 0.02
        zr = -s["wb"] / 2
        k.sweep([(-0.05, 0.60, 0.24 + dz), (-0.11, 0.54, 0.32 + dz), (-0.165, 0.34, 0.27 + dz), (-0.185, 0.235, 0.10), (-0.185, 0.225, -0.20)], 0.0235, m["chrome"], 16)
        k.sweep([(-0.06, 0.60, -0.17 + dz), (-0.13, 0.55, -0.10 + dz), (-0.185, 0.42, -0.06), (-0.190, 0.315, -0.15), (-0.188, 0.305, -0.30)], 0.0235, m["chrome"], 16)
        can((-0.185, 0.225, -0.20), (-0.195, 0.255 if s["style"] == "cruiser" else 0.30, zr - 0.10), (0.041, 0.041), m["chrome"])
        can((-0.188, 0.305, -0.30), (-0.198, 0.345 if s["style"] == "cruiser" else 0.40, zr - 0.02), (0.041, 0.041), m["chrome"])
        return
    if kind == "high":
        for x in ports:
            k.sweep([(x, 0.575, 0.21), (x - 0.03, 0.545, 0.30), (-0.135, 0.47, 0.26), (-0.178, 0.50, 0.08), (-0.185, 0.575, -0.14 - x * 0.3)], 0.0195, m["steel"], 14)
        can((-0.188, 0.585, -0.16), (-0.185, 0.72, -0.70), (0.046, 0.052), m["black"])
        k.sweep([(-0.236, 0.62, -0.25), (-0.236, 0.695, -0.55)], (0.004, 0.030), m["alloy"], box=True, up=(1, 0, 0))
        return
    for x in ports:
        k.sweep([(x, 0.575, 0.21), (x, 0.535, 0.29), (x * 0.95, 0.36, 0.275), (x * 0.6, 0.205, 0.17), (x * 0.25 - 0.03, 0.175, -0.02), (-0.055, 0.185, -0.17)], 0.0185, m["steel"], 14)
    k.sweep([(-0.055, 0.185, -0.15), (-0.085, 0.205, -0.27), (-0.150, 0.275, -0.36)], 0.027, m["steel"], 16)
    if kind == "low":
        can((-0.155, 0.285, -0.37), (-0.200, 0.455, -0.80), (0.047, 0.062), m["carbon"])
    else:
        can((-0.155, 0.280, -0.36), (-0.185, 0.385, -0.66), (0.050, 0.056), m["alloy"])


def bodywork(k, m, s, head):
    st = s["style"]
    zf, zr, sy = s["wb"] / 2, -s["wb"] / 2, s["seat"][0]
    arc = wheel_gap(zf, s["rf"], s["rf"] + 0.062)
    box = lambda f, lo, hi, tris, mat, cell=0.007: k.solid(f, lo, hi, cell, tris, mat)

    def guard(z0, y0, r, a0, a1, half, mat, t=0.0045, tris=4000):       # mudguard: a slice of a rounded ring
        def f(x, y, z):
            rad, ang = np.hypot(y - y0, z - z0), np.arctan2(z - z0, y - y0)
            bow = r - 0.55 * np.maximum(np.abs(x) - half * 0.45, 0) ** 1.35
            d = np.maximum(np.abs(rad - bow) - t, (np.abs(x) - half))
            return np.maximum(d, np.maximum(a0 - ang, ang - a1) * r)
        k.solid(f, (-half - 0.02, y0 - r - 0.03, z0 - r - 0.03), (half + 0.02, y0 + r + 0.03, z0 + r + 0.03), 0.006, tris, mat)

    if st in ("sport", "endurance", "small", "electric"):
        d = {"sport": 0, "endurance": 0.015, "small": -0.02, "electric": 0.01}[st]
        # The nose and flanks are one sheet, wide at the shoulders, pulled in at the belly.
        skin = [(0.815, 0.800 + d), (0.79, 0.865 + d), (0.66, 0.985 + d), (0.52, 1.065 + d), (0.42, 1.075 + d), (0.36, 1.00 + d), (0.24, 0.905), (0.10, 0.80), (0.02, 0.62), (-0.10, 0.52), (-0.24, 0.40), (-0.30, 0.24), (-0.22, 0.165), (0.10, 0.150), (0.28, 0.20), (0.36, 0.36), (0.42, 0.55), (0.52, 0.70), (0.70, 0.765 + d)]
        if st == "small":
            skin = [(0.76, 0.775), (0.74, 0.845), (0.62, 0.955), (0.50, 1.02), (0.40, 1.03), (0.34, 0.95), (0.22, 0.86), (0.08, 0.76), (0.03, 0.60), (0.04, 0.44), (0.14, 0.33), (0.26, 0.33), (0.36, 0.42), (0.42, 0.55), (0.50, 0.68), (0.66, 0.74)]
        wide = [(-0.30, 0.150), (-0.05, 0.205), (0.15, 0.228), (0.32, 0.232), (0.48, 0.205), (0.62, 0.150), (0.74, 0.085), (0.82, 0.035)]
        tall = [(0.14, 0.42), (0.24, 0.72), (0.38, 0.90), (0.60, 1.0), (0.85, 1.0), (1.0, 0.86), (1.1, 0.66)]
        vents = {"sport": [[(0.20, 0.72), (0.27, 0.66), (0.22, 0.50), (0.10, 0.42), (0.02, 0.44), (0.10, 0.56)], [(0.02, 0.40), (0.10, 0.37), (0.06, 0.28), (-0.10, 0.25), (-0.14, 0.30)]],
                 "endurance": [[(0.22, 0.70), (0.28, 0.62), (0.20, 0.42), (0.04, 0.34), (-0.04, 0.38), (0.08, 0.56)]], "small": [[(0.22, 0.66), (0.28, 0.58), (0.20, 0.47), (0.12, 0.50)]],
                 "electric": [[(0.26, 0.60), (0.30, 0.55), (-0.06, 0.29), (-0.14, 0.30)], [(0.26, 0.50), (0.28, 0.44), (0.08, 0.26), (0.00, 0.26)]]}[st]
        solid = panel(skin, wide, 0.050, tall, 0, 0.02, 2)
        mouth = lambda x, y, z: rbox(x, y, z, (0, 0.815 + d, 0.82), (0.045, 0.022, 0.12), 0.015)
        cockpit = panel([(0.60, 0.92 + d), (0.50, 1.20), (0.20, 1.20), (0.05, 0.50), (0.10, 0.10), (-0.4, 0.05), (-0.45, 0.55), (0.18, 0.88), (0.40, 0.80)], [(-0.5, 0.135), (0.1, 0.19), (0.3, 0.205), (0.5, 0.155), (0.6, 0.10)], 0.03)
        fairing = lambda x, y, z: smax(smax(smax(np.maximum(solid(x, y, z), -(solid(x, y, z) + 0.007)), -arc(x, y, z), 0.008), -mouth(x, y, z), 0.006), -np.minimum.reduce([hole(v)(x, y, z) for v in vents]), 0.006)
        # Open at the back, for the rider's knees and the tank.
        back = hole([(0.44, 1.15), (0.40, 0.99 + d), (0.27, 0.86), (0.20, 0.80), (-0.05, 0.80), (-0.05, 1.15)], 1)
        body = lambda x, y, z: smax(fairing(x, y, z), -np.maximum(back(x, y, z), np.abs(x) - 0.30), 0.008)
        lo, hi = (-0.25, 0.13, -0.32), (0.25, 1.12, 0.84)
        box(body, lo, hi, 26000, m["paint"], 0.0062)
        if st != "small":                                             # the belly in black, over the paint
            box(inlay(lambda x, y, z: smax(smax(solid(x, y, z), -arc(x, y, z), 0.008), -np.minimum.reduce([hole(v)(x, y, z) for v in vents]), 0.006), [(0.40, 0.10), (0.33, 0.33), (0.10, 0.22), (-0.16, 0.33), (-0.36, 0.42), (-0.4, 0.1)]), (-0.25, 0.12, -0.33), (0.25, 0.46, 0.42), 8000, m["second"], 0.005)
        stripe = {"sport": [(0.70, 0.80), (0.42, 0.86), (0.28, 0.70), (0.31, 0.54), (0.33, 0.50), (0.35, 0.68), (0.46, 0.80), (0.72, 0.775)], "endurance": [(0.62, 0.93), (0.34, 0.86), (0.31, 0.78), (0.62, 0.86)],
                  "small": [(0.62, 0.86), (0.30, 0.62), (0.32, 0.55), (0.64, 0.80)], "electric": [(0.74, 0.86), (0.30, 0.74), (0.02, 0.60), (0.02, 0.585), (0.30, 0.715), (0.74, 0.845)]}[st]
        box(inlay(body, stripe, lift=0.0014), (-0.25, 0.46, -0.02), (0.25, 0.98, 0.78), 7000, m["plate"] if st != "electric" else m["lamp"], 0.0045)
        lamp = {"sport": [(0.055, 0.845), (0.155, 0.905), (0.165, 0.930), (0.060, 0.872)], "endurance": [(0.040, 0.86), (0.120, 0.88), (0.130, 0.955), (0.050, 0.945)],
                "small": [(0.030, 0.80), (0.130, 0.86), (0.125, 0.895), (0.030, 0.845)], "electric": [(0.0, 0.862), (0.17, 0.915), (0.17, 0.926), (0.0, 0.878)]}[st]
        front = [(x, y + (d if st != "small" else 0.0) + (0.0 if st != "endurance" else 0.0)) for x, y in lamp]
        frame = [(x + (0.012 if x > 0.09 else -0.012), y + (0.012 if i > 1 else -0.012)) for i, (x, y) in enumerate(front)]
        box(inlay(solid, frame, "front", 0.0014, low=0.45), (-0.2, 0.75, 0.45), (0.2, 1.02, 0.84), 4000, m["glass"], 0.004)
        box(inlay(solid, front, "front", 0.0028, low=0.45), (-0.2, 0.75, 0.45), (0.2, 1.02, 0.84), 4000, m["lamp"], 0.0035)
        t = 0.055 if st == "endurance" else -0.015 if st == "small" else 0.0
        o = d if st != "small" else -0.045
        screen = panel([(0.625, 1.000 + o), (0.50, 1.115 + o + t * 0.5), (0.36, 1.195 + o + t), (0.265, 1.205 + o + t), (0.27, 1.190 + o + t), (0.38, 1.03 + o), (0.52, 0.97 + o)], [(0.25, 0.150), (0.40, 0.165), (0.55, 0.120), (0.64, 0.055)], 0.045, [(0.95, 1.0), (1.08, 0.86), (1.28, 0.62)])
        inner = panel([(0.60, 0.93 + o), (0.49, 1.100 + o + t * 0.5), (0.355, 1.185 + o + t), (0.10, 1.35), (0.10, 0.90)], [(0.0, 0.144), (0.25, 0.144), (0.40, 0.159), (0.55, 0.114), (0.64, 0.049)], 0.045, [(0.95, 1.0), (1.08, 0.86), (1.28, 0.62)])
        box(lambda x, y, z: np.maximum(screen(x, y, z), -inner(x, y, z)), (-0.18, 0.92, 0.22), (0.18, 1.32, 0.68), 5000, m["glass"], 0.005)
        k.box((0, 1.035 + o, 0.40), (0.062, 0.036, 0.008), m["dash"], turn=-0.7)
        guard(zf, s["rf"], s["rf"] + 0.022, -1.45, 0.75, s["tf"] / 2 + 0.014, m["paint"])
    elif st == "naked":
        shroud = panel([(0.34, 0.86), (0.30, 0.93), (0.12, 0.90), (0.06, 0.74), (0.16, 0.60), (0.30, 0.52), (0.36, 0.56)], [(0.05, 0.165), (0.2, 0.200), (0.36, 0.185)], 0.025, None, 0, 0.0, 1, gap=0.150)
        box(shroud, (-0.22, 0.48, 0.02), (0.22, 0.96, 0.40), 7000, m["paint"], 0.006)
        face = panel([(0.70, 0.86), (0.66, 0.965), (0.55, 1.03), (0.48, 1.02), (0.52, 0.93), (0.56, 0.82), (0.66, 0.79)], [(0.45, 0.115), (0.60, 0.100), (0.71, 0.045)], 0.04, [(0.78, 0.6), (0.9, 1.0), (1.04, 0.62)])
        box(face, (-0.15, 0.76, 0.44), (0.15, 1.06, 0.73), 7000, m["paint"], 0.005)
        box(inlay(face, [(0.0, 0.84), (0.050, 0.86), (0.085, 0.93), (0.075, 0.95), (0.035, 0.895), (0.0, 0.885)], "front", 0.0014, low=0.5), (-0.15, 0.80, 0.5), (0.15, 1.0, 0.73), 3000, m["glass"], 0.0035)
        box(inlay(face, [(0.010, 0.852), (0.044, 0.868), (0.072, 0.930), (0.064, 0.932), (0.036, 0.882), (0.010, 0.872)], "front", 0.0028, low=0.5), (-0.15, 0.80, 0.5), (0.15, 1.0, 0.73), 3000, m["lamp"], 0.003)
        k.box((0, 1.045, 0.475), (0.060, 0.034, 0.008), m["dash"], turn=-0.6)
        keel = panel([(0.30, 0.30), (0.26, 0.20), (0.10, 0.145), (-0.16, 0.150), (-0.24, 0.20), (-0.06, 0.24), (0.18, 0.29)], [(-0.24, 0.08), (0.05, 0.135), (0.3, 0.10)], 0.03, None, 0.006)
        box(keel, (-0.17, 0.12, -0.27), (0.17, 0.33, 0.33), 4000, m["second"], 0.006)
        guard(zf, s["rf"], s["rf"] + 0.022, -1.2, 0.65, s["tf"] / 2 + 0.012, m["second"])
    else:
        lz, ly, lr = {"cafe": (0.60, 0.875, 0.092), "scrambler": (0.62, 0.935, 0.088), "cruiser": (0.66, 0.90, 0.100)}[st]
        bowl = lambda x, y, z: np.maximum(np.sqrt(x ** 2 + (y - ly) ** 2 + ((z - lz + 0.035) * 0.92) ** 2) - lr, z - lz)
        box(bowl, (-0.12, ly - 0.12, lz - 0.17), (0.12, ly + 0.12, lz + 0.02), 3000, m["paint"] if st == "cafe" else m["black"], 0.006)
        ring = lambda r0, r1, z0, z1, mat: box(lambda x, y, z: np.maximum(np.maximum(np.hypot(x, y - ly) - r1, r0 - np.hypot(x, y - ly)), np.abs(z - (z0 + z1) / 2) - (z1 - z0) / 2), (-0.12, ly - 0.12, z0 - 0.01), (0.12, ly + 0.12, z1 + 0.01), 2500, mat, 0.004)
        ring(lr - 0.012, lr + 0.002, lz - 0.006, lz + 0.010, m["chrome"])
        ring(-1, lr - 0.013, lz - 0.006, lz + 0.003, m["lamp"])
        k.sweep([(lr - 0.01, ly, lz - 0.045), (0.10, ly + 0.01, lz - 0.11)], (0.005, 0.016), m["black"], box=True, mirror=True)
        k.lathe([(-0.036, 0.0001), (-0.036, 0.034), (0.030, 0.036), (0.034, 0.0001)], m["chrome"], at=(0, ly + lr + 0.05, lz - 0.10), seg=24)
        if st == "cafe":
            cowl = panel([(0.66, 0.80), (0.655, 0.95), (0.60, 1.03), (0.50, 1.08), (0.44, 1.06), (0.46, 0.93), (0.52, 0.80), (0.60, 0.76)], [(0.42, 0.170), (0.55, 0.155), (0.67, 0.105)], 0.05, [(0.74, 0.55), (0.88, 1.0), (1.1, 0.70)], 0)
            shut = lambda x, y, z: np.minimum(np.hypot(x, y - ly) - (lr + 0.004), panel([(0.60, 0.70), (0.625, 0.94), (0.58, 1.01), (0.49, 1.063), (0.30, 1.12), (0.30, 0.70)], [(0.3, 0.163), (0.42, 0.163), (0.55, 0.148), (0.67, 0.098)], 0.05, [(0.74, 0.55), (0.88, 1.0), (1.1, 0.70)])(x, y, z))
            box(lambda x, y, z: smax(cowl(x, y, z), -shut(x, y, z), 0.004), (-0.19, 0.72, 0.40), (0.19, 1.10, 0.69), 8000, m["paint"], 0.005)
            box(panel([(0.56, 1.045), (0.50, 1.13), (0.43, 1.175), (0.425, 1.165), (0.48, 1.06), (0.52, 1.035)], [(0.42, 0.110), (0.57, 0.075)], 0.03), (-0.13, 1.02, 0.40), (0.13, 1.19, 0.58), 2500, m["glass"], 0.005)
        half = s["tf"] / 2 + 0.014
        if st == "scrambler":
            guard(zf, s["rf"], s["rf"] + 0.10, -0.95, 0.85, 0.062, m["paint"])
            k.sweep([(0.095, 0.62, zf - 0.17), (0.045, s["rf"] * 2 + 0.095, zf - 0.07)], (0.004, 0.012), m["black"], box=True, mirror=True)
        else:
            guard(zf, s["rf"], s["rf"] + 0.028, -1.35 if st == "cruiser" else -1.1, 0.70, half, m["paint"])
            k.sweep([(half - 0.004, s["rf"] * 2 - 0.06, zf - 0.02), (0.105, s["rf"] + 0.10, zf - 0.075)], (0.004, 0.010), m["chrome"], box=True, mirror=True)

    # ------------------------------------------------------------------------- tank, seat, tail
    if st in ("sport", "endurance", "small", "naked", "electric"):
        r = {"small": -0.045, "naked": 0.0}.get(st, 0.0)
        tank = panel([(0.31, 0.93 + r), (0.27, 1.005 + r), (0.16, 1.040 + r), (0.02, 1.025 + r), (-0.12, 0.945 + r), (-0.185, 0.865 + r), (-0.19, 0.79), (-0.05, 0.75), (0.22, 0.79)], [(-0.19, 0.068), (-0.08, 0.110), (0.04, 0.158), (0.18, 0.170), (0.32, 0.105)], 0.075, [(0.74, 0.92), (0.88, 1.0), (1.05, 0.80)], 0, 0.012,
                     cut=[lambda x, y, z: ball((0.215, 0.845 + r, -0.10), (0.085, 0.085, 0.16))(x, y, z)])
        box(tank, (-0.19, 0.72, -0.21), (0.19, 1.07, 0.34), 12000, m["paint"], 0.006)
        box(inlay(tank, [(0.30, 0.84), (0.10, 0.83), (-0.16, 0.78), (-0.20, 0.72), (0.32, 0.72)]), (-0.19, 0.73, -0.21), (0.19, 0.86, 0.33), 4000, m["second"], 0.005)
        k.lathe([(-0.008, 0.0001), (-0.008, 0.036), (0.004, 0.036), (0.006, 0.030), (0.006, 0.0001)], m["chrome"], seg=28)
        cap = k.nodes[-1]
        cap.matrix_world = Matrix.Translation(to_blender((0, 1.035 + r, 0.13))) @ Matrix.Rotation(-math.pi / 2, 4, "Y") @ cap.matrix_world
        seat = panel([(-0.10, sy + 0.055), (-0.17, sy + 0.012), (-0.34, sy), (-0.43, sy + 0.035), (-0.46, sy + 0.08), (-0.50, sy + 0.05), (-0.46, sy - 0.05), (-0.16, sy - 0.06), (-0.08, sy - 0.01)], [(-0.5, 0.115), (-0.35, 0.135), (-0.20, 0.100), (-0.08, 0.070)], 0.030, None, 0, 0.012)
        box(seat, (-0.16, sy - 0.08, -0.53), (0.16, sy + 0.10, -0.05), 5000, m["seat"], 0.006)
        up = 0.05 if st != "electric" else 0.07
        tail = panel([(-0.40, sy - 0.02), (-0.46, sy + 0.10), (-0.56, sy + 0.150), (-0.72, sy + 0.175 + up * 0.4), (-0.90, sy + 0.165 + up), (-0.915, sy + 0.140 + up), (-0.76, sy + 0.075 + up * 0.5), (-0.58, sy + 0.01), (-0.36, sy - 0.10), (-0.24, sy - 0.10), (-0.26, sy - 0.05)], [(-0.92, 0.038), (-0.75, 0.070), (-0.56, 0.115), (-0.40, 0.142), (-0.24, 0.125)], 0.035, None, 0, 0.012,
                     cut=[lambda x, y, z: np.maximum(np.abs(x) - 0.028, np.maximum(np.abs(y - (sy + 0.135 + up * 0.6)) - 0.018, z + 0.80))])
        box(tail, (-0.16, sy - 0.12, -0.94), (0.16, sy + 0.25, -0.20), 12000, m["paint"], 0.006)
        box(inlay(tail, [(-0.88, sy + 0.20 + up), (-0.60, sy + 0.075), (-0.34, sy - 0.03), (-0.34, sy - 0.055), (-0.60, sy + 0.045), (-0.80, sy + 0.12 + up)]), (-0.16, sy - 0.08, -0.93), (0.16, sy + 0.25, -0.30), 5000, m["second"], 0.005)
        box(inlay(tail, [(0.0, sy + 0.135 + up), (0.06, sy + 0.135 + up), (0.06, sy + 0.172 + up), (0.0, sy + 0.172 + up)], "front", 0.003, depth=0.012), (-0.07, sy + 0.12 + up, -0.94), (0.07, sy + 0.19 + up, -0.86), 2000, m["tail"], 0.004)
        k.sweep([(0, sy + 0.05, -0.74), (0, sy - 0.10, -0.86), (0, sy - 0.17, -0.89)], (0.012, 0.007), m["black"], box=True)
        k.box((0, sy - 0.195, -0.905), (0.075, 0.048, 0.003), m["plate"], turn=0.35, bevel=0.002)
        guard(zr, s["rr"], s["rr"] + 0.022, -0.55, 0.85, s["tr"] / 2 + 0.006, m["carbon"], tris=3000)
    elif st == "cafe":
        tank = panel([(0.33, 0.86), (0.30, 0.945), (0.16, 0.975), (-0.08, 0.945), (-0.20, 0.86), (-0.20, 0.79), (0.10, 0.775), (0.30, 0.80)], [(-0.21, 0.080), (-0.08, 0.120), (0.08, 0.150), (0.24, 0.135), (0.34, 0.080)], 0.07, None, 0, 0.012, cut=[lambda x, y, z: ball((0.205, 0.855, -0.08), (0.085, 0.075, 0.15))(x, y, z)])
        box(tank, (-0.18, 0.75, -0.23), (0.18, 1.0, 0.36), 11000, m["paint"], 0.006)
        box(inlay(tank, [(-0.02, 0.0), (0.02, 0.0), (0.02, 2.0), (-0.02, 2.0)], "front", 0.0014, both=False, rounds=0), (-0.05, 0.86, -0.23), (0.05, 1.0, 0.36), 2500, m["plate"], 0.004)
        seat = panel([(-0.16, sy + 0.05), (-0.26, sy + 0.01), (-0.44, sy + 0.012), (-0.50, sy + 0.05), (-0.52, sy + 0.01), (-0.48, sy - 0.05), (-0.18, sy - 0.045)], [(-0.52, 0.115), (-0.30, 0.125), (-0.15, 0.085)], 0.03)
        box(seat, (-0.15, sy - 0.07, -0.54), (0.15, sy + 0.08, -0.12), 4000, m["seat"], 0.006)
        hump = panel([(-0.47, sy - 0.03), (-0.50, sy + 0.085), (-0.60, sy + 0.115), (-0.74, sy + 0.06), (-0.80, sy + 0.0), (-0.76, sy - 0.03), (-0.60, sy - 0.05)], [(-0.80, 0.065), (-0.65, 0.115), (-0.46, 0.125)], 0.045)
        box(hump, (-0.15, sy - 0.07, -0.83), (0.15, sy + 0.14, -0.44), 7000, m["paint"], 0.006)
        box(inlay(hump, [(0.0, sy + 0.005), (0.045, sy + 0.005), (0.045, sy + 0.035), (0.0, sy + 0.035)], "front", 0.004, depth=0.01), (-0.06, sy - 0.01, -0.83), (0.06, sy + 0.05, -0.70), 1500, m["tail"], 0.004)
        guard(zr, s["rr"], s["rr"] + 0.028, -0.85, 0.35, s["tr"] / 2 + 0.010, m["black"])
        k.box((0, 0.56, zr - 0.20), (0.075, 0.048, 0.003), m["plate"], turn=0.3, bevel=0.002)
    else:
        low = st == "cruiser"
        h = 0.86 if low else 0.955
        tank = panel([(0.36, h - 0.06), (0.30, h + 0.015), (0.14, h + 0.02), (-0.06, h - 0.03), (-0.20, h - 0.12), (-0.20, h - 0.16), (0.08, h - 0.19), (0.34, h - 0.13)], [(-0.21, 0.060), (-0.05, 0.120 + 0.02 * low), (0.12, 0.158 + 0.02 * low), (0.28, 0.125), (0.37, 0.060)], 0.085, None, 0, 0.012)
        box(tank, (-0.21, h - 0.22, -0.23), (0.21, h + 0.05, 0.39), 11000, m["paint"], 0.006)
        box(inlay(tank, [(0.27, h - 0.045), (0.02, h - 0.065), (-0.12, h - 0.115), (0.04, h - 0.135), (0.26, h - 0.105)]), (-0.21, h - 0.16, -0.16), (0.21, h - 0.02, 0.32), 4000, m["second"] if not low else m["chrome"], 0.005)
        if low:
            seat = panel([(-0.12, sy + 0.06), (-0.22, sy + 0.005), (-0.40, sy), (-0.52, sy + 0.075), (-0.60, sy + 0.10), (-0.80, sy + 0.10), (-0.82, sy + 0.06), (-0.55, sy + 0.0), (-0.45, sy - 0.07), (-0.16, sy - 0.05)], [(-0.82, 0.090), (-0.60, 0.115), (-0.36, 0.170), (-0.12, 0.080)], 0.035)
            box(seat, (-0.20, sy - 0.09, -0.85), (0.20, sy + 0.13, -0.08), 6000, m["seat"], 0.007)
            guard(zr, s["rr"], s["rr"] + 0.045, -1.35, 0.75, s["tr"] / 2 + 0.022, m["paint"], 0.006, 7000)
            k.box((0, 0.61, zr - 0.335), (0.050, 0.016, 0.012), m["tail"], turn=0.5)
            k.box((0, 0.48, zr - 0.40), (0.075, 0.048, 0.003), m["plate"], turn=0.2, bevel=0.002)
        else:
            seat = panel([(-0.10, sy + 0.04), (-0.20, sy + 0.015), (-0.55, sy + 0.02), (-0.74, sy + 0.05), (-0.77, sy + 0.02), (-0.70, sy - 0.025), (-0.14, sy - 0.04)], [(-0.77, 0.095), (-0.45, 0.130), (-0.12, 0.080)], 0.030)
            box(seat, (-0.16, sy - 0.06, -0.80), (0.16, sy + 0.08, -0.07), 5000, m["seat"], 0.006)
            guard(zr, s["rr"], s["rr"] + 0.13, -0.75, 0.15, 0.075, m["paint"])
            k.box((0, sy - 0.015, -0.815), (0.045, 0.018, 0.014), m["tail"], turn=0.2)
            k.box((0, sy - 0.17, zr - 0.29), (0.075, 0.048, 0.003), m["plate"], turn=0.4, bevel=0.002)
            side = panel([(-0.06, 0.76), (-0.04, 0.62), (-0.14, 0.54), (-0.27, 0.62), (-0.30, 0.75)], [(-0.3, 0.125), (0.0, 0.135)], 0.02, gap=0.105)
            box(side, (-0.15, 0.52, -0.32), (0.15, 0.78, -0.02), 3000, m["paint"], 0.006)


# ---------------------------------------------------------------------------------- the rider
def rider(s, grip, peg):
    before = set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=str(HERE.parents[1] / "public/models/kit/rider.glb"))
    new = [o for o in bpy.data.objects if o not in before]
    rig = next(o for o in new if o.type == "ARMATURE")
    for o in new:
        if o.type == "ARMATURE":
            o.animation_data_clear()
    size = 0.97
    hips, lean, tilt, chin = {"tuck": ((0, 0.165, -0.07), 1.22, 0.72, 1.02), "half": ((0, 0.165, -0.03), 0.95, 0.52, 0.76), "sit": ((0, 0.160, 0.0), 0.30, 0.15, 0.22), "low": ((0, 0.150, 0.0), 0.10, -0.10, 0.04)}[s["rider"]]
    seat = V([0, s["seat"][0], s["seat"][1]]) + V(hips) * 0.72
    bones = rig.pose.bones
    for b in bones:
        b.rotation_mode = "QUATERNION"
    rig.scale = (size,) * 3
    bpy.context.view_layer.update()

    def aim(name, direction, pole):
        """Turns a bone so that it points along `direction`, keeping its front toward `pole`."""
        b = bones[name]
        rest = (rig.matrix_world @ b.bone.matrix_local).to_3x3().normalized()
        y0 = rest @ Vector((0, 1, 0))
        front0 = Vector((0, -1, 0)); front0 = (front0 - y0 * front0.dot(y0)).normalized()
        y1 = Vector(direction).normalized(); f1 = Vector(pole); f1 = (f1 - y1 * f1.dot(y1)).normalized()
        A, B = Matrix((y0, front0, y0.cross(front0))).transposed(), Matrix((y1, f1, y1.cross(f1))).transposed()
        world = (B @ A.inverted() @ rest).to_4x4()
        world.translation = (rig.matrix_world @ b.matrix).translation
        b.matrix = rig.matrix_world.inverted() @ world
        bpy.context.view_layer.update()
    flat = lambda a: (0, -math.sin(a), math.cos(a))                 # leaning forward by a, in Blender's axes (forward is -Y)
    nose = lambda a: (0, -math.cos(a), -math.sin(a))
    at = lambda name: (rig.matrix_world @ bones[name].matrix).translation
    tip = lambda name: rig.matrix_world @ bones[name].tail
    rig.location = Vector(to_blender(seat)) - (at("Hips") - rig.location)
    bpy.context.view_layer.update()
    for name, a in (("Hips", tilt), ("Spine", (tilt + lean) / 2), ("Chest", lean), ("Neck", lean * 0.75), ("Head", lean - chin)):
        aim(name, flat(a), nose(a))

    def reach(upper, lower, end, target, pole):
        a, b = at(upper), at(lower)
        l1, l2 = (b - a).length, (at(end) - b).length
        t = Vector(target) - a
        dist = min(t.length, (l1 + l2) * 0.995)
        t.normalize()
        p = Vector(pole); p = (p - t * p.dot(t)).normalized()
        cosine = (l1 * l1 + dist * dist - l2 * l2) / (2 * l1 * dist)
        elbow = a + t * (l1 * cosine) + p * (l1 * math.sqrt(max(0, 1 - cosine * cosine)))
        return elbow
    for side, m in (("L", 1), ("R", -1)):
        g = V([m, 1, 1]) * (grip[0] * 0.45 + grip[1] * 0.55)
        wrist = Vector(to_blender(g + V([0, 0.035, -0.075])))
        elbow = reach(f"UpperArm_{side}", f"ForeArm_{side}", f"Hand_{side}", wrist, (m * 0.8, 0.35, -0.75))
        aim(f"UpperArm_{side}", elbow - at(f"UpperArm_{side}"), (0, -1, 0.3))
        aim(f"ForeArm_{side}", wrist - at(f"ForeArm_{side}"), (0, -0.6, 1))
        aim(f"Hand_{side}", Vector(to_blender(g + V([0, -0.012, 0.03]))) - at(f"Hand_{side}"), (0, -0.4, 1))
        f = V([m * 0.185, peg[0], peg[1]]) if s["rider"] != "low" else V([m * 0.215, 0.335, 0.32])
        ankle = Vector(to_blender(f + (V([0, 0.105, -0.085]) if s["rider"] != "low" else V([0, 0.105, -0.06]))))
        knee = reach(f"Thigh_{side}", f"Shin_{side}", f"Foot_{side}", ankle, (m * 0.35, -1, 0.35))
        aim(f"Thigh_{side}", knee - at(f"Thigh_{side}"), (0, -0.3, 1) if s["rider"] != "low" else (0, -0.3, 1))
        aim(f"Shin_{side}", ankle - at(f"Shin_{side}"), (0, -1, 0.2))
        aim(f"Foot_{side}", Vector(to_blender(f + V([0, 0.012, 0.075]))) - at(f"Foot_{side}"), (0, -0.2, 1))
    # Leathers in the bike's colour: chest, shoulders, arms, knees and shins.
    paint, white = surface("VehiclePaint", (0.5, 0.05, 0.04), 0.22, 0.25), surface("Plate", (0.8, 0.8, 0.78), 0.5, 0.0)
    for o in [o for o in new if o.type == "MESH" and o.vertex_groups]:
        me = o.data
        suit = next((i for i, x in enumerate(me.materials) if x and "Suit" in x.name), None)
        if suit is None:
            continue
        me.materials.append(paint); me.materials.append(white)
        names = {g.index: g.name for g in o.vertex_groups}
        rest = {b.name: (b.head_local, b.tail_local) for b in rig.data.bones}
        for f in me.polygons:
            if f.material_index != suit:
                continue
            v = me.vertices[f.vertices[0]]
            if not v.groups:
                continue
            bone = names[max(v.groups, key=lambda g: g.weight).group]
            a, b = rest[bone]
            t = (f.center - a).dot(b - a) / max((b - a).length_squared, 1e-9)
            c = None
            if bone == "Chest" or (bone == "Spine" and t > 0.75):
                c = 1
            elif bone.startswith("UpperArm"):
                c = 1 if t < 0.66 else None
            elif bone.startswith("ForeArm"):
                c = 1 if 0.35 < t < 0.80 else None
            elif bone.startswith("Shin"):
                c = 1 if 0.22 < t < 0.55 else None
            elif bone.startswith("Thigh"):
                c = 1 if 0.62 < t < 0.86 else None
            if c:
                f.material_index = len(me.materials) - 3 + c
    deps = bpy.context.evaluated_depsgraph_get()
    parts = []
    for o in [o for o in new if o.type == "MESH" and o.vertex_groups]:
        me = bpy.data.meshes.new_from_object(o.evaluated_get(deps), preserve_all_data_layers=True, depsgraph=deps)
        node = bpy.data.objects.new("r", me); node.matrix_world = o.matrix_world.copy()
        bpy.context.scene.collection.objects.link(node); parts.append(node)
    for o in new:
        bpy.data.objects.remove(o)
    bpy.ops.object.select_all(action="DESELECT")
    for o in parts:
        o.select_set(True)
    bpy.context.view_layer.objects.active = parts[0]
    if len(parts) > 1:
        bpy.ops.object.join()
    node = bpy.context.view_layer.objects.active
    node.name = "Rider"
    return node


def build(name, s):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    m = materials()
    root = bpy.data.objects.new(f"Vehicle_{name}", None)
    bpy.context.scene.collection.objects.link(root)
    k = Kit()
    head, grip, peg = chassis(k, m, s)
    engine(k, m, s)
    pipes(k, m, s)
    bodywork(k, m, s, head)
    body = k.join("Body")
    man = rider(s, grip, peg)
    kids = [body, man]
    for tag, z, r, w in (("Front", s["wb"] / 2, s["rf"], s["tf"]), ("Rear", -s["wb"] / 2, s["rr"], s["tr"])):
        wheel(k, m, r, w, tag == "Front", s.get("knobbly", False))
        node = k.join(f"WheelMesh_Wheel_{tag}")
        pivot = bpy.data.objects.new(f"WheelPivot_Wheel_{tag}", None)
        bpy.context.scene.collection.objects.link(pivot)
        pivot.location = to_blender((0, r, z))
        node.parent = pivot
        kids.append(pivot)
    for o in kids:
        o.parent = root
    root.scale = (SCALE,) * 3
    bpy.context.view_layer.update()
    OUT.mkdir(exist_ok=True)
    bpy.ops.export_scene.gltf(filepath=str(OUT / f"{name}.glb"), export_format="GLB", export_yup=True, export_apply=False)
    print("BUILT", name, {o.name: len(o.data.polygons) for o in bpy.data.objects if o.type == "MESH"})


if __name__ == "__main__":
    for each in [a for a in sys.argv[1:] if a in BIKES] or list(BIKES):
        build(each, BIKES[each])

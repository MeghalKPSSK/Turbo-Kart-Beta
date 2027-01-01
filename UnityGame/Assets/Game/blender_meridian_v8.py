#!/usr/bin/env python3
"""Meridian 750 v8 - rear redesign, guide lines removed, separate named parts: papaya clearcoat, sculpted teardrop headlights, shaped glasshouse pillars, balanced sharp+smooth surfacing, studio EEVEE.
Creased loft (support loops + crease_edge weights), shade-by-angle split normals,
recessed ribbon panel gaps, crisp crease highlight/shadow pairs, small bevels,
flat-shaded aero/trim, blended intake, crisp glasshouse, airfoil rear wing,
lathe-profile tyres. Exporter now writes LOOP (split) normals deduped by
(vertex, normal) so creases survive into Unity .bytes (v4 exported vertex
normals, which smoothed every crease away).
Real 750S dims (m): L4.543 W1.930 H1.196 WB2.670. Blender: X width, Y length(front+), Z up.
Hand-shaped cross-section stations (not generic slab loft), boolean wheel-arch cutouts,
shaped glasshouse, sculpted fenders/door/intake/haunch via per-station profiles.
Exports Never Lift Rebels .bytes + .blend + preview.
"""
# SHARP_TREATMENT (apply to every car/bike/bus, not just Meridian):
#  - pointed tapered nose: tip station <=55% of axle width, front track < rear track
#  - NO clay smoothing: subdiv 0-1 max, crease_edge=1.0, support loops f<=0.07,
#    shade-by-angle <=28deg, split (loop) normals on export
#  - flat crisp panels + small bevels (<=4mm), recessed panel gaps, crease
#    highlight/shadow ribbon pairs, angular stations (no catmull overshoot at nose)
import bpy, math, os, json, struct, shutil
from mathutils import Vector

HOME = os.path.expanduser("~")
PROJ = os.path.join(HOME, "Coding/Turbo-Kart-Beta/UnityGame")
MODELS = os.path.join(PROJ, "Assets/Game/Resources/Models")
OUT_BYTES = os.path.join(MODELS, "car_meridian.bytes")
BLEND_OUT = os.path.join(PROJ, "Assets/Game/meridian_750_v8.blend")
PREVIEW = os.path.join(PROJ, "Assets/Game/meridian_v8_preview.png")
SIDE = os.path.join(PROJ, "Assets/Game/meridian_v8_side.png")
REAR = os.path.join(PROJ, "Assets/Game/meridian_v8_rear.png")
REF = os.path.join(PROJ, "Assets/Game/reference_750s.jpg")
LOG = os.path.join(PROJ, "Assets/Game/meridian_v8_log.txt")
loglines = []
def log(*a):
    s = " ".join(str(x) for x in a); loglines.append(s); print(s)
    try: open(LOG, "w").write("\n".join(loglines))
    except Exception: pass

L, W, H, WB = 4.543, 1.930, 1.196, 2.670
FRONT_AXLE, REAR_AXLE = 1.252, 1.252 - WB   # 1.252 / -1.418 (front overhang 1.020, rear 0.854)
log("dims L W H WB", L, W, H, WB, "axles", FRONT_AXLE, REAR_AXLE)

bpy.ops.object.select_all(action='SELECT'); bpy.ops.object.delete()
for coll in (bpy.data.meshes, bpy.data.materials, bpy.data.cameras, bpy.data.lights, bpy.data.curves):
    for item in list(coll):
        if item.users == 0: coll.remove(item)
scene = bpy.context.scene
scene.unit_settings.system = 'METRIC'; scene.unit_settings.length_unit = 'METERS'

def make_mat(name, color, metal=0.0, rough=0.4, coat=0.0, alpha=1.0, emission=None):
    m = bpy.data.materials.new(name); m.use_nodes = True
    b = m.node_tree.nodes["Principled BSDF"]
    b.inputs["Base Color"].default_value = (*color, 1)
    b.inputs["Metallic"].default_value = metal; b.inputs["Roughness"].default_value = rough
    if "Coat Weight" in b.inputs: b.inputs["Coat Weight"].default_value = coat
    if "Coat Roughness" in b.inputs: b.inputs["Coat Roughness"].default_value = 0.05
    if alpha < 1:
        b.inputs["Alpha"].default_value = alpha
        if hasattr(m, "surface_render_method"): m.surface_render_method = 'DITHERED'
    if emission:
        b.inputs["Emission Color"].default_value = (*emission, 1)
        b.inputs["Emission Strength"].default_value = 2.0
    return m

PAPAYA = make_mat("PapayaPaint", (0.72, 0.065, 0.001), metal=0.05, rough=0.115, coat=1.0)
PAPAYA.node_tree.nodes["Principled BSDF"].inputs["Coat Roughness"].default_value = 0.028
if "Specular IOR Level" in PAPAYA.node_tree.nodes["Principled BSDF"].inputs: PAPAYA.node_tree.nodes["Principled BSDF"].inputs["Specular IOR Level"].default_value = 0.65
CARBON = make_mat("Carbon", (0.012, 0.013, 0.016), metal=0.25, rough=0.26, coat=0.85)
BLACK  = make_mat("TrimBlack", (0.008, 0.008, 0.01), rough=0.6)
GLASS  = make_mat("Glass", (0.006, 0.012, 0.022), metal=0.35, rough=0.028, alpha=0.92)
GLASSLIGHT = make_mat("GlassLight", (0.05, 0.09, 0.13), metal=0.4, rough=0.04, alpha=0.82)
CHROME = make_mat("Chrome", (0.75, 0.77, 0.8), metal=1.0, rough=0.16)
ALLOY  = make_mat("AlloyDark", (0.16, 0.17, 0.19), metal=1.0, rough=0.22)
TYRE   = make_mat("Tyre", (0.013, 0.013, 0.015), rough=0.9)
DISC   = make_mat("BrakeDisc", (0.45, 0.45, 0.47), metal=1.0, rough=0.35)
CALIP  = make_mat("Caliper", (1.0, 0.35, 0.0), rough=0.35, coat=0.8)
HEADL  = make_mat("Headlight", (0.10, 0.16, 0.24), metal=0.6, rough=0.05, emission=(0.20, 0.38, 0.65))
TAILL  = make_mat("Taillight", (0.5, 0.01, 0.01), rough=0.15, emission=(1.0, 0.02, 0.02))
LEATHER= make_mat("Leather", (0.04, 0.025, 0.02), rough=0.62)
ALCANT = make_mat("Alcantara", (0.025, 0.025, 0.03), rough=0.95)
BP     = make_mat("Blueprint", (0.05, 0.25, 0.7), rough=0.8, emission=(0.05, 0.2, 0.6))

# procedural carbon weave (checker -> bump/roughness variation)
try:
    _nt = CARBON.node_tree; _bs = _nt.nodes["Principled BSDF"]
    _tc = _nt.nodes.new('ShaderNodeTexCoord'); _mp = _nt.nodes.new('ShaderNodeMapping')
    _mp.inputs["Scale"].default_value = (90, 90, 90)
    _ck = _nt.nodes.new('ShaderNodeTexChecker'); _ck.inputs["Color1"].default_value=(0.008,0.008,0.010,1); _ck.inputs["Color2"].default_value=(0.045,0.048,0.055,1); _ck.inputs["Scale"].default_value=5.0
    _bp = _nt.nodes.new('ShaderNodeBump'); _bp.inputs["Strength"].default_value=0.18; _bp.inputs["Distance"].default_value=0.002
    _nt.links.new(_tc.outputs["Object"], _mp.inputs["Vector"]); _nt.links.new(_mp.outputs["Vector"], _ck.inputs["Vector"])
    _nt.links.new(_ck.outputs["Color"], _bs.inputs["Base Color"]); _nt.links.new(_ck.outputs["Color"], _bp.inputs["Height"]); _nt.links.new(_bp.outputs["Normal"], _bs.inputs["Normal"])
except Exception as e: print("carbon weave", e)
EXPORT_MAT = {
    "PapayaPaint": ("CarBody", "paint"), "Carbon": ("Aero_Carbon", "trim"),
    "TrimBlack": ("Trim_Black", "trim"), "Glass": ("CarBody", "glass"), "GlassLight": ("CarBody", "glass"),
    "Chrome": ("Chrome", "trim"), "AlloyDark": ("Wheel_Alloy", "trim"),
    "Tyre": ("Tyre_Rubber", "trim"), "BrakeDisc": ("Brake_Disc", "trim"),
    "Caliper": ("Brake_Caliper", "trim"), "Headlight": ("CarBody", "light"),
    "Taillight": ("CarBody", "tail"), "Leather": ("Trim_Black", "trim"),
    "Alcantara": ("Trim_Black", "trim"),
}

def shade_angle(obj, deg=42):
    """Smooth shading with sharp split normals above deg (crisp panels/creases)."""
    if not hasattr(obj.data, "polygons"): return obj
    bpy.context.view_layer.objects.active = obj
    for o in bpy.context.selected_objects: o.select_set(False)
    obj.select_set(True)
    try:
        bpy.ops.object.shade_smooth_by_angle(angle=math.radians(deg))
    except Exception as e:
        log("shade_smooth_by_angle fallback", obj.name, repr(e))
        for p in obj.data.polygons: p.use_smooth = True
    return obj

def finish(obj, mat, part="Body", bevel=0.0, subdiv=0, smooth=True, angle=42):
    if mat: obj.data.materials.append(mat)
    obj["part"] = part
    if bevel > 0:
        mod = obj.modifiers.new("bev", 'BEVEL'); mod.width = bevel; mod.segments = 2
        mod.limit_method = 'ANGLE'; mod.angle_limit = math.radians(35)
    if subdiv > 0:
        mod = obj.modifiers.new("sub", 'SUBSURF'); mod.levels = subdiv; mod.render_levels = subdiv
    if hasattr(obj.data, "polygons"):
        if smooth: shade_angle(obj, angle)
        else:
            for p in obj.data.polygons: p.use_smooth = False
    return obj

def box(name, loc, dims, mat, part="Body", rot=(0,0,0), bevel=0.008, smooth=False):
    """Flat/crisp-shaded panel with a small bevel (aero, trim, interior)."""
    bpy.ops.mesh.primitive_cube_add(location=loc, rotation=rot)
    o = bpy.context.object; o.name = name; o.dimensions = dims
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    return finish(o, mat, part, bevel, smooth=smooth)

def cyl(name, loc, radius, depth, mat, part="Body", rot=(0,0,0), verts=32):
    bpy.ops.mesh.primitive_cylinder_add(vertices=verts, radius=radius, depth=depth, location=loc, rotation=rot)
    o = bpy.context.object; o.name = name
    return finish(o, mat, part)

def sphere(name, loc, scale, mat, part="Body", rot=(0,0,0)):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=32, ring_count=18, location=loc, rotation=rot)
    o = bpy.context.object; o.name = name; o.scale = scale
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    return finish(o, mat, part)

def torus(name, loc, major, minor, mat, part="Body", rot=(0,0,0)):
    bpy.ops.mesh.primitive_torus_add(major_segments=40, minor_segments=12,
        major_radius=major, minor_radius=minor, location=loc, rotation=rot)
    o = bpy.context.object; o.name = name
    return finish(o, mat, part)

def mesh_obj(name, verts, faces, mat, part="Body", subdiv=0, bevel=0.0,
             smooth=True, angle=42, solid=False):
    me = bpy.data.meshes.new(name); me.from_pydata(verts, [], faces); me.update()
    if solid:  # closed prism/lathe: make winding/normals consistently outward
        import bmesh
        bm = bmesh.new(); bm.from_mesh(me)
        bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces))
        bm.to_mesh(me); bm.free(); me.update()
    o = bpy.data.objects.new(name, me); scene.collection.objects.link(o)
    bpy.context.view_layer.objects.active = o; o.select_set(True)
    return finish(o, mat, part, bevel=bevel, subdiv=subdiv, smooth=smooth, angle=angle)

def ribbon(name, pts, width, mat, part="Body", axis='x', thick=0.004):
    """Crisp flat panel-gap / crease strip (closed prism) following pts.
    axis = thickness axis; width spreads perpendicular in the other plane."""
    ai = {'x':0,'y':1,'z':2}[axis]; ui, vi = [i for i in range(3) if i != ai]
    verts, faces = [], []
    for i, p in enumerate(pts):
        q = pts[min(i+1, len(pts)-1)]; r = pts[max(i-1, 0)]
        tu, tv = q[ui]-r[ui], q[vi]-r[vi]; ln = math.hypot(tu, tv) or 1.0
        nu, nv = -tv/ln*width/2, tu/ln*width/2
        for da, du, dv in [(thick/2,nu,nv),(thick/2,-nu,-nv),(-thick/2,-nu,-nv),(-thick/2,nu,nv)]:
            v = list(p); v[ai] += da; v[ui] += du; v[vi] += dv; verts.append(tuple(v))
    for i in range(len(pts)-1):
        a, b = i*4, (i+1)*4
        for k in range(4):
            j = (k+1) % 4; faces.append((a+k, a+j, b+j, b+k))
    faces.append((0,1,2,3)); n = len(verts)-4; faces.append((n,n+3,n+2,n+1))
    return mesh_obj(name, verts, faces, mat, part, smooth=False, solid=True)

def extrude_side(name, prof_yz, x_center, thickness, mat, part="Body", bevel=0.006):
    """Side-profile (y,z) prism extruded across X: blades, skirts, endplates."""
    n = len(prof_yz)
    verts = [(x_center-thickness/2, y, z) for y, z in prof_yz] + \
            [(x_center+thickness/2, y, z) for y, z in prof_yz]
    faces = [tuple(range(n-1,-1,-1)), tuple(range(n, 2*n))]
    for i in range(n):
        j = (i+1) % n; faces.append((i, j, n+j, n+i))
    return mesh_obj(name, verts, faces, mat, part, bevel=bevel, smooth=False, solid=True)

def extrude_top(name, prof_xy, z_center, thickness, mat, part="Body", bevel=0.006):
    """Top-profile (x,y) prism extruded in Z: splitter, canards."""
    n = len(prof_xy)
    verts = [(x, y, z_center-thickness/2) for x, y in prof_xy] + \
            [(x, y, z_center+thickness/2) for x, y in prof_xy]
    faces = [tuple(range(n-1,-1,-1)), tuple(range(n, 2*n))]
    for i in range(n):
        j = (i+1) % n; faces.append((i, j, n+j, n+i))
    return mesh_obj(name, verts, faces, mat, part, bevel=bevel, smooth=False, solid=True)

def tube(name, pts, radius, mat, part="Body"):
    """Polyline tube (panel gaps, pillars, creases) via bevelled curve converted to mesh."""
    cu = bpy.data.curves.new(name, 'CURVE'); cu.dimensions = '3D'
    cu.bevel_depth = radius; cu.bevel_resolution = 3
    sp = cu.splines.new('POLY'); sp.points.add(len(pts)-1)
    for p, co in zip(sp.points, pts): p.co = (*co, 1)
    o = bpy.data.objects.new(name, cu); scene.collection.objects.link(o)
    bpy.context.view_layer.objects.active = o; o.select_set(True)
    bpy.ops.object.convert(target='MESH')
    o = bpy.context.object; o.name = name
    return finish(o, mat, part)

def catmull(p0, p1, p2, p3, t):
    t2, t3 = t*t, t*t*t
    return tuple(0.5*((2*p1[i]) + (-p0[i]+p2[i])*t + (2*p0[i]-5*p1[i]+4*p2[i]-p3[i])*t2
                      + (-p0[i]+3*p1[i]-3*p2[i]+p3[i])*t3) for i in range(len(p1)))

# ---------- blueprint / reference setup (hidden in render, visible in .blend) ----------
def bp_plane(name, loc, rot, size):
    bpy.ops.mesh.primitive_plane_add(location=loc, rotation=rot)
    o = bpy.context.object; o.name = name; o.dimensions = size
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    o["part"] = "__noexport__"; o.hide_render = True
    if os.path.exists(REF):
        m = bpy.data.materials.new(name+"Mat"); m.use_nodes = True
        bsdf = m.node_tree.nodes["Principled BSDF"]
        tex = m.node_tree.nodes.new('ShaderNodeTexImage')
        try:
            tex.image = bpy.data.images.load(REF)
            m.node_tree.links.new(tex.outputs["Color"], bsdf.inputs["Base Color"])
        except Exception as e: log("ref load fail", repr(e))
        o.data.materials.append(m)
    return o
# side reference wall (left), top reference floor offset, front reference wall
bp_plane("Blueprint_Side_Ref", (-1.85, 0, 0.62), (math.radians(90), 0, math.radians(90)), (L, 1.55, 0))
bp_plane("Blueprint_Top_Ref", (0, 0, -0.02), (0, 0, 0), (W+0.5, L+0.4, 0))
bp_plane("Blueprint_Front_Ref", (0, 3.05, 0.62), (math.radians(90), 0, 0), (W+0.5, 1.55, 0))
# dimension lines
for nm, pts in [
    ("Dim_Length_4543", [(-1.25, -L/2, 0.02), (-1.25, L/2, 0.02)]),
    ("Dim_Wheelbase_2670", [(-1.18, REAR_AXLE, 0.02), (-1.18, FRONT_AXLE, 0.02)]),
    ("Dim_Width_1930", [(-W/2, 2.62, 0.02), (W/2, 2.62, 0.02)]),
    ("Dim_Height_1196", [(1.22, 0.6, 0), (1.22, 0.6, H)]),
]:
    t = tube(nm, pts, 0.006, BP, part="__noexport__"); t.hide_render = True
log("blueprints set, ref exists:", os.path.exists(REF))

# ---------- body: hand-shaped stations ----------
# profile pts (x,z) top-centre -> bottom-centre, 13 pts:
# 0 topC 1 top 2 innerShoulder 3 fenderTop 4 fenderOuter 5 widest 6 sideUpper
# 7 sideMid(door/intake) 8 sideLower 9 sillOuter 10 sillUnder 11 under 12 botC
ST = [
 ( 2.30,  [(0,.285),(.07,.29),(.13,.30),(.18,.315),(.22,.32),(.25,.29),(.255,.255),(.25,.215),(.24,.175),(.22,.14),(.18,.115),(.10,.10),(0,.10)]),  # pointed tip
 ( 2.272, [(0,.30),(.12,.305),(.22,.315),(.31,.335),(.38,.345),(.43,.315),(.44,.27),(.43,.22),(.415,.175),(.39,.14),(.32,.115),(.18,.10),(0,.10)]),
 ( 2.15,  [(0,.36),(.17,.365),(.32,.385),(.45,.43),(.55,.455),(.615,.42),(.63,.355),(.615,.275),(.59,.21),(.55,.155),(.45,.12),(.25,.10),(0,.10)]),
 ( 1.95,  [(0,.455),(.20,.46),(.38,.485),(.55,.545),(.68,.58),(.755,.53),(.77,.435),(.75,.33),(.725,.235),(.68,.17),(.56,.13),(.30,.105),(0,.105)]),
 ( 1.70,  [(0,.545),(.23,.545),(.43,.57),(.62,.65),(.78,.70),(.865,.635),(.875,.50),(.85,.36),(.83,.245),(.79,.17),(.65,.13),(.34,.11),(0,.11)]),
 ( 1.45,  [(0,.62),(.26,.62),(.47,.64),(.68,.73),(.845,.775),(.93,.69),(.93,.525),(.90,.365),(.88,.25),(.835,.17),(.67,.125),(.36,.11),(0,.11)]),
 ( 1.252, [(0,.65),(.28,.65),(.50,.675),(.72,.77),(.89,.815),(.955,.72),(.95,.53),(.92,.36),(.90,.24),(.85,.165),(.68,.12),(.37,.105),(0,.105)]),  # front axle fender peak
 ( 1.00,  [(0,.69),(.28,.69),(.50,.71),(.70,.78),(.86,.805),(.94,.72),(.93,.54),(.895,.37),(.88,.25),(.83,.17),(.67,.12),(.37,.105),(0,.105)]),
 ( 0.70,  [(0,.76),(.28,.755),(.50,.76),(.68,.80),(.83,.815),(.905,.74),(.895,.56),(.855,.39),(.855,.26),(.815,.175),(.66,.125),(.37,.11),(0,.11)]),
 ( 0.35,  [(0,.80),(.28,.795),(.50,.79),(.67,.815),(.815,.825),(.88,.75),(.87,.57),(.815,.405),(.835,.27),(.80,.18),(.65,.13),(.37,.115),(0,.115)]),  # door concave
 ( 0.00,  [(0,.815),(.28,.81),(.50,.805),(.67,.83),(.82,.845),(.885,.77),(.87,.59),(.795,.425),(.825,.28),(.795,.185),(.65,.135),(.37,.12),(0,.12)]),
 (-0.45,  [(0,.85),(.28,.845),(.50,.84),(.68,.865),(.845,.885),(.915,.81),(.895,.64),(.785,.47),(.825,.30),(.80,.195),(.65,.14),(.37,.125),(0,.125)]),  # intake scoop deepest
 (-0.85,  [(0,.895),(.28,.89),(.51,.885),(.70,.91),(.875,.93),(.95,.855),(.93,.68),(.855,.50),(.865,.32),(.83,.21),(.67,.15),(.38,.135),(0,.135)]),
 (-1.20,  [(0,.915),(.28,.91),(.52,.905),(.72,.935),(.90,.955),(.962,.88),(.945,.70),(.89,.52),(.885,.34),(.85,.22),(.69,.16),(.39,.145),(0,.145)]),
 (-1.418, [(0,.92),(.28,.915),(.52,.91),(.72,.945),(.905,.965),(.965,.89),(.95,.71),(.90,.53),(.89,.35),(.855,.23),(.70,.17),(.40,.155),(0,.155)]),  # rear axle haunch peak
 (-1.70,  [(0,.91),(.28,.905),(.52,.90),(.71,.93),(.89,.945),(.95,.875),(.935,.70),(.89,.53),(.885,.36),(.85,.24),(.70,.18),(.40,.165),(0,.165)]),
 (-2.00,  [(0,.895),(.28,.89),(.52,.885),(.70,.905),(.865,.915),(.92,.845),(.91,.68),(.87,.52),(.865,.37),(.83,.26),(.69,.20),(.40,.19),(0,.19)]),
 (-2.20,  [(0,.875),(.27,.87),(.50,.865),(.67,.88),(.82,.885),(.875,.82),(.865,.66),(.835,.51),(.83,.38),(.80,.28),(.67,.23),(.39,.215),(0,.215)]),
 (-2.272, [(0,.85),(.25,.845),(.46,.84),(.62,.85),(.76,.85),(.815,.79),(.81,.64),(.79,.50),(.79,.39),(.765,.30),(.64,.26),(.37,.245),(0,.245)]),
]
def interp_stations(st, per=3):
    out = []; ext = [st[0]] + st + [st[-1]]
    for i in range(len(st)-1):
        for s in range(per):
            t = s/per
            y = catmull((ext[i][0],), (ext[i+1][0],), (ext[i+2][0],), (ext[i+3][0],), t)[0]
            prof = [catmull(ext[i][1][k], ext[i+1][1][k], ext[i+2][1][k], ext[i+3][1][k], t)
                    for k in range(len(st[0][1]))]
            out.append((y, prof))
    out.append(st[-1]); return out

def expand_profile(prof, creases, f=0.06):
    """Insert tight support points either side of crease profile points so
    subdivision holds a crisp shoulder/sill/beltline instead of melting it."""
    out, new_crease = [], []
    for k, p in enumerate(prof):
        if k in creases and 0 < k < len(prof)-1:
            a, b = prof[k-1], prof[k+1]
            out.append((p[0]+(a[0]-p[0])*f, p[1]+(a[1]-p[1])*f))
            new_crease.append(len(out)); out.append(p)
            out.append((p[0]+(b[0]-p[0])*f, p[1]+(b[1]-p[1])*f))
        else:
            out.append(p)
    return out, new_crease

def loft_profiles(name, stations, mat, part="Body", subdiv=1, creases=()):
    _, crease_idx = expand_profile(stations[0][1], creases)
    stations = [(y, expand_profile(prof, creases)[0]) for y, prof in stations]
    rings = []
    for y, prof in stations:
        ring = [(x, y, z) for x, z in prof]
        ring += [(-x, y, z) for x, z in reversed(prof[1:-1])]
        rings.append(ring)
    verts = [v for r in rings for v in r]; n = len(rings[0]); faces = []
    for a in range(len(rings)-1):
        for i in range(n):
            j = (i+1) % n
            faces.append((a*n+i, a*n+j, (a+1)*n+j, (a+1)*n+i))
    for ri, flip in [(0, True), (len(rings)-1, False)]:
        cen = tuple(sum(v[k] for v in rings[ri])/n for k in range(3))
        ci = len(verts); verts.append(cen)
        for i in range(n):
            j = (i+1) % n
            faces.append((ci, ri*n+j, ri*n+i) if flip else (ci, ri*n+i, ri*n+j))
    obj = mesh_obj(name, verts, faces, mat, part, subdiv=subdiv)
    if crease_idx:  # crease weights on longitudinal crease edges (subdiv holds them)
        m = len(stations[0][1])
        ring_crease = set(crease_idx) | {m + (m-2-k) for k in crease_idx if 0 < k < m-1}
        me = obj.data
        try:
            attr = me.attributes.new("crease_edge", 'FLOAT', 'EDGE')
            for ei, e in enumerate(me.edges):
                a, b = e.vertices
                if abs(a-b) == n and (a % n) in ring_crease:
                    attr.data[ei].value = 1.0
            log(name, "crease edges weighted at profile", crease_idx)
        except Exception as ex:
            log(name, "crease attr failed (support loops still apply)", repr(ex))
    return obj

body = loft_profiles("BodyShell", interp_stations(ST, 3), PAPAYA, subdiv=1,
                     creases=(1, 2, 3, 4, 5, 6, 9))  # angular, no clay subdiv
log("body stations done")

# real wheel-arch cutouts (boolean), then dark inner tubs + arch lips
FR, RR = 0.355, 0.375   # tyre radii front/rear
for axle, r in [(FRONT_AXLE, FR+0.055), (REAR_AXLE, RR+0.055)]:
    for _sx in (-1, 1):  # side-only cutters: full-width tunnel cut a hole in the hood
        bpy.ops.mesh.primitive_cylinder_add(vertices=48, radius=r, depth=0.36,
            location=(_sx*0.87, axle, r-0.055), rotation=(0, math.radians(90), 0))
        cutter = bpy.context.object; cutter.name = "ArchCutter"
        mod = body.modifiers.new("arch", 'BOOLEAN'); mod.operation = 'DIFFERENCE'
        try: mod.solver = 'EXACT'
        except Exception: pass
        mod.object = cutter
        bpy.context.view_layer.objects.active = body
        for mname in [m.name for m in body.modifiers]:
            try: bpy.ops.object.modifier_apply(modifier=mname)
            except Exception as e: log("modifier apply fail", mname, repr(e))
        bpy.data.objects.remove(cutter, do_unlink=True)
log("arch cutouts done")
shade_angle(body, 34)
_bev = body.modifiers.new("bevSharp", 'BEVEL'); _bev.width = 0.0035; _bev.segments = 2
_bev.limit_method = 'ANGLE'; _bev.angle_limit = math.radians(50)
try:
    _wn = body.modifiers.new("wn", 'WEIGHTED_NORMAL'); _wn.keep_sharp = True
except Exception as e: log("weighted normal", repr(e))
for sx in (-1, 1):
    for axle, r, lab in [(FRONT_AXLE, FR, "F"), (REAR_AXLE, RR, "R")]:
        _tx = 0.66 if lab=="F" else 0.72; _lx = 0.952 if lab=="F" else 0.962
        cyl(f"ArchTub{sx}{lab}", (sx*_tx, axle, r), r+0.045, 0.08, BLACK,
            rot=(0, math.radians(90), 0), verts=40)

# ---------- shaped glasshouse ----------
# profile: topC, roof, roofEdge, glassUpper, glassMid, beltline, lower, botC
GST = [
 ( 1.08, [(0,.815),(.20,.81),(.38,.795),(.50,.78),(.555,.765),(.57,.75),(.50,.735),(0,.73)]),
 ( 0.82, [(0,.98),(.24,.975),(.43,.945),(.545,.885),(.585,.825),(.59,.775),(.52,.745),(0,.735)]),
 ( 0.45, [(0,1.135),(.26,1.13),(.45,1.09),(.555,1.005),(.59,.90),(.595,.80),(.53,.75),(0,.74)]),
 ( 0.05, [(0,H),(.27,1.19),(.46,1.145),(.56,1.045),(.595,.925),(.60,.815),(.535,.76),(0,.75)]),
 (-0.35, [(0,1.185),(.27,1.18),(.455,1.135),(.555,1.035),(.59,.925),(.60,.825),(.54,.77),(0,.76)]),
 (-0.75, [(0,1.10),(.26,1.095),(.44,1.055),(.54,.975),(.58,.885),(.595,.83),(.54,.78),(0,.77)]),
 (-1.12, [(0,.985),(.24,.98),(.41,.955),(.52,.905),(.565,.855),(.58,.83),(.53,.795),(0,.785)]),
 (-1.38, [(0,.93),(.22,.925),(.38,.91),(.48,.885),(.53,.855),(.545,.84),(.50,.82),(0,.81)]),
]
glass = loft_profiles("Glasshouse", interp_stations(GST, 3), GLASS, part="Glasshouse", subdiv=1,
                      creases=(2, 5))  # roof edge, beltline
bpy.context.view_layer.objects.active = glass
for mname in [m.name for m in glass.modifiers]:
    try: bpy.ops.object.modifier_apply(modifier=mname)
    except Exception as e: log("glass modifier apply fail", mname, repr(e))
shade_angle(glass, 32)
_gbev = glass.modifiers.new("bevSharp", 'BEVEL'); _gbev.width = 0.003; _gbev.segments = 2
_gbev.limit_method = 'ANGLE'; _gbev.angle_limit = math.radians(45)
for s in (-1, 1):
    tube(f"APillar{s}", [(s*0.565, 1.02, 0.785), (s*0.565, 0.72, 0.94), (s*0.53, 0.42, 1.075)], 0.010, BLACK)
    ribbon(f"CPillar{s}", [(s*0.545, -0.52, 1.03), (s*0.585, -0.90, 0.905), (s*0.58, -1.22, 0.845)],
           0.055, BLACK, axis='x', thick=0.006)
    ribbon(f"BPillar{s}", [(s*0.596, -0.18, 0.83), (s*0.588, -0.20, 0.97), (s*0.543, -0.22, 1.09)],
           0.024, BLACK, axis='x', thick=0.006)
for s in (-1, 1):
    ribbon(f"APillarWide{s}", [(s*0.575, 1.04, 0.79), (s*0.575, 0.74, 0.95), (s*0.535, 0.40, 1.09)], 0.045, BLACK, axis='x', thick=0.010)
    ribbon(f"RoofRail{s}", [(s*0.535, 0.40, 1.09), (s*0.525, -0.10, 1.13), (s*0.535, -0.55, 1.05), (s*0.575, -1.05, 0.90)], 0.040, BLACK, axis='x', thick=0.010)
    extrude_side(f"SideGlass{s}", [(0.88,0.825),(0.60,0.985),(0.34,1.06),(-0.14,1.075),(-0.16,0.845)], s*0.592, 0.008, GLASSLIGHT, bevel=0.004)
    extrude_side(f"QuarterGlass{s}", [(-0.24,0.855),(-0.26,1.06),(-0.58,1.005),(-0.90,0.895),(-0.72,0.855)], s*0.588, 0.008, GLASSLIGHT, bevel=0.004)
ribbon("WindshieldHeader", [(-0.50,0.42,1.085),(-0.25,0.40,1.12),(0,0.39,1.13),(0.25,0.40,1.12),(0.50,0.42,1.085)], 0.045, BLACK, axis='y', thick=0.010)
log("glasshouse done")

# interior (visible through glass): tub, seats, dash, wheel
box("CockpitTub", (0, 0.0, 0.74), (1.02, 1.15, 0.16), ALCANT, bevel=0.025)
for s in (-1, 1):
    box(f"SeatBase{s}", (s*0.32, -0.05, 0.76), (0.50, 0.52, 0.14), LEATHER, bevel=0.025)
    box(f"SeatBack{s}", (s*0.32, -0.34, 0.87), (0.50, 0.13, 0.40), LEATHER, rot=(math.radians(16),0,0), bevel=0.025)
box("Dash", (0, 0.58, 0.88), (1.10, 0.28, 0.18), ALCANT, bevel=0.025)
box("Console", (0, 0.12, 0.80), (0.24, 0.75, 0.15), CARBON, bevel=0.015)
torus("SteeringWheel", (-0.32, 0.42, 0.95), 0.175, 0.026, ALCANT, rot=(math.radians(70),0,0))
box("SteeringHub", (-0.32, 0.40, 0.94), (0.15, 0.06, 0.11), CARBON, bevel=0.03)

# ---------- panel surfacing: crisp gaps, creases, blended intake ----------
for s in (-1, 1):
    # side intake blended into door/haunch: recessed flat teardrop mouth,
    # deeper inner throat, papaya blade wedge over the top, lower lip wedge
    extrude_side(f"IntakeScoop{s}",
                 [(-0.02,0.585),(-0.30,0.675),(-0.62,0.695),(-0.90,0.635),(-1.02,0.53),
                  (-0.92,0.425),(-0.60,0.365),(-0.30,0.40),(-0.08,0.485)],
                 s*0.828, 0.055, BLACK, bevel=0.014)
    extrude_side(f"IntakeThroat{s}",
                 [(-0.38,0.62),(-0.68,0.635),(-0.90,0.575),(-0.95,0.50),(-0.82,0.44),
                  (-0.55,0.425),(-0.40,0.50)],
                 s*0.842, 0.030, CARBON, bevel=0.010)
    extrude_side(f"IntakeBlade{s}",
                 [(0.08,0.595),(-0.32,0.72),(-0.78,0.73),(-1.10,0.655),(-1.04,0.60),
                  (-0.72,0.66),(-0.30,0.645),(0.04,0.555)],
                 s*0.872, 0.058, PAPAYA, bevel=0.009)
    extrude_side(f"IntakeLowerLip{s}",
                 [(-0.04,0.475),(-0.45,0.375),(-0.92,0.405),(-0.98,0.45),(-0.50,0.43),
                  (-0.10,0.52)],
                 s*0.848, 0.040, PAPAYA, bevel=0.007)
    # crisp tapered carbon skirt (was a rounded bar)
    extrude_side(f"SideSkirt{s}",
                 [(0.62,0.215),(0.52,0.125),(-0.55,0.125),(-0.76,0.22),(-0.68,0.27),
                  (0.52,0.27)],
                 s*0.792, 0.075, CARBON, part="car_meridian_Aero", bevel=0.008)
    # mirrors: stalk, flat-bevelled cap, glass
    tube(f"MirrorStalk{s}", [(s*0.84, 0.76, 0.83), (s*0.93, 0.74, 0.905)], 0.011, CARBON)
    box(f"Mirror{s}", (s*0.95, 0.725, 0.92), (0.065, 0.095, 0.048), PAPAYA,
        rot=(0, 0, s*math.radians(-6)), bevel=0.018)
    box(f"MirrorGlass{s}", (s*0.958, 0.672, 0.92), (0.068, 0.012, 0.045), GLASS, bevel=0.008)


# ---------- separate panel skins: bonnet + doors (own objects/parts) ----------
def grid_skin(name, rows, back, mat):
    """rows: list of point rows (outer surface); back: offset to inner surface."""
    nr, nc = len(rows), len(rows[0]); verts = []
    for row in rows: verts += list(row)
    for row in rows: verts += [(x+back[0], y+back[1], z+back[2]) for x, y, z in row]
    faces = []
    for r in range(nr-1):
        for c in range(nc-1):
            a = r*nc+c; faces.append((a, a+1, a+nc+1, a+nc))
            b = a+nr*nc; faces.append((b, b+nc, b+nc+1, b+1))
    edge = [(0,c) for c in range(nc)] + [(r,nc-1) for r in range(1,nr)] + \
           [(nr-1,c) for c in range(nc-2,-1,-1)] + [(r,0) for r in range(nr-2,0,-1)]
    for (r1,c1),(r2,c2) in zip(edge, edge[1:]+edge[:1]):
        a, b = r1*nc+c1, r2*nc+c2; faces.append((a, b, b+nr*nc, a+nr*nc))
    return mesh_obj(name, verts, faces, mat, "Body", bevel=0.004, smooth=True, angle=36, solid=True)

# bonnet skin following the hood crown, hinge at rear edge (y=1.05)
_bon = [(2.08, 0.40, [0.425,0.445,0.485]), (1.72, 0.50, [0.552,0.562,0.605]),
        (1.38, 0.535, [0.640,0.642,0.675]), (1.06, 0.525, [0.692,0.692,0.715])]
grid_skin("BonnetSkin", [[(-hw, y, z[2]), (-hw/2, y, z[1]), (0, y, z[0]),
                          (hw/2, y, z[1]), (hw, y, z[2])] for y, hw, z in _bon],
          (0, 0, -0.022), PAPAYA)
# door skins following the flank, hinge at front edge (y=0.70); intake sits over rear
_door_y = [0.70, 0.35, 0.0, -0.32]
_door_z = [0.25, 0.42, 0.58, 0.72, 0.805]
_door_x = [[0.862,0.868,0.908,0.912,0.852], [0.848,0.828,0.878,0.892,0.828],
           [0.838,0.808,0.883,0.898,0.838], [0.838,0.798,0.878,0.908,0.858]]
for s in (-1, 1):
    grid_skin(f"DoorSkin{s}", [[(s*(_door_x[i][j]+0.007), _door_y[i], _door_z[j])
                                for j in range(len(_door_z))] for i in range(len(_door_y))],
              (-s*0.022, 0, 0), PAPAYA)

# ---------- front ----------
extrude_top("FrontSplitter", [(-0.62,1.98),(-0.52,2.22),(-0.20,2.36),(0,2.40),(0.20,2.36),
                              (0.52,2.22),(0.62,1.98)], 0.078, 0.026, CARBON,
            part="car_meridian_Aero", bevel=0.007)
box("FrontIntake", (0, 2.285, 0.185), (0.50, 0.07, 0.11), BLACK, bevel=0.010)
for _fx in (-0.20, -0.10, 0.0, 0.10, 0.20):
    box(f"FrontIntakeFin{_fx}", (_fx, 2.275, 0.19), (0.014, 0.03, 0.105), CARBON, bevel=0.003)
for s in (-1, 1):
    box(f"FrontSideIntake{s}", (s*0.47, 2.13, 0.26), (0.22, 0.08, 0.18), BLACK,
        rot=(0, 0, s*math.radians(-14)), bevel=0.012)
    # crisp teardrop eye-socket wedge wrapping the fender crest (side profile)
    # sculpted teardrop socket: subdivided side-profile teardrop wrapping fender crest
    _sock = extrude_side(f"HeadlightSocket{s}", [(2.16,0.42),(2.08,0.50),(1.92,0.565),(1.74,0.625),(1.62,0.63),(1.70,0.565),(1.88,0.49),(2.04,0.415)], s*0.66, 0.26, BLACK, bevel=0.010)
    _lens = extrude_side(f"HeadlightLens{s}", [(2.10,0.445),(2.02,0.505),(1.90,0.555),(1.76,0.605),(1.70,0.59),(1.86,0.51),(2.00,0.44)], s*0.685, 0.22, HEADL, bevel=0.008)
    for _o in (_sock,_lens):
        _m=_o.modifiers.new("sub",'SUBSURF'); _m.levels=1; _m.render_levels=1; shade_angle(_o,38)
    for _pi, (_py,_pz,_pr) in enumerate([(2.00,0.49,0.030),(1.89,0.535,0.036),(1.79,0.57,0.026)]):
        cyl(f"ProjectorEye{s}_{_pi}", (s*0.795, _py, _pz), _pr, 0.018, CHROME, rot=(0,math.radians(90),0), verts=24)
    tube(f"LedBlade{s}", [(s*0.80, 2.12, 0.455), (s*0.815, 1.96, 0.525), (s*0.80, 1.80, 0.59), (s*0.75, 1.66, 0.63)], 0.008, HEADL)
extrude_top("NoseBlade", [(-0.30,2.16),(-0.10,2.33),(0,2.375),(0.10,2.33),(0.30,2.16),(0.16,2.10),(-0.16,2.10)], 0.145, 0.018, CARBON, part="car_meridian_Aero", bevel=0.003)

# papaya bumper band wrapping the nose (centre + angled corners)
box("FrontBumperBand", (0, 2.255, 0.335), (0.86, 0.07, 0.13), PAPAYA, bevel=0.018)
for s in (-1, 1):
    box(f"FrontBumperCorner{s}", (s*0.545, 2.175, 0.345), (0.34, 0.07, 0.13), PAPAYA,
        rot=(0, 0, s*math.radians(-32)), bevel=0.018)
# engine deck vents behind glasshouse
for i in range(4):
    box(f"DeckVent{i}", (0, -1.02-i*0.15, 0.935-i*0.006), (0.68, 0.07, 0.018), BLACK, bevel=0.005)


# ---------- rear (v8, reference-led) ----------
# Reference: body-colour integrated ducktail wing, recessed black mesh fascia,
# thin full-width tail bar wrapping the corners, centre exhausts in the mesh,
# wide haunches, black diffuser tucked under an orange bumper wrap.
# decklid panel flowing from glasshouse into the wing
extrude_top("Decklid", [(-0.52,-1.30),(-0.66,-1.62),(-0.72,-1.95),(-0.70,-2.14),
                        (0.70,-2.14),(0.72,-1.95),(0.66,-1.62),(0.52,-1.30)],
            0.918, 0.030, PAPAYA, bevel=0.010)
# recessed mesh fascia: centre panel + angled corner wraps (not a flat slab)
box("RearMesh", (0, -2.235, 0.615), (1.18, 0.055, 0.30), CARBON, bevel=0.020)
for s in (-1, 1):
    box(f"RearMeshWrap{s}", (s*0.695, -2.175, 0.615), (0.42, 0.055, 0.30), CARBON,
        rot=(0, 0, s*math.radians(38)), bevel=0.020)
    # rear haunch vent behind the wheel, black teardrop in the orange flank
    extrude_side(f"RearHaunchVent{s}",
                 [(-1.78,0.62),(-1.98,0.66),(-2.12,0.60),(-2.10,0.47),(-1.92,0.44),(-1.80,0.50)],
                 s*0.905, 0.045, BLACK, bevel=0.012)
    # small red reflector low in the bumper corner
    box(f"RearReflector{s}", (s*0.68, -2.245, 0.375), (0.30, 0.03, 0.028), TAILL,
        rot=(0, 0, s*math.radians(18)), bevel=0.008)
# mesh texture hint: fine dark cross-bars recessed in the fascia (subtle, not slats)
for i in range(9):
    box(f"RearMeshBar{i}", (-0.48+i*0.12, -2.266, 0.615), (0.012, 0.012, 0.26), BLACK, bevel=0.003)
# thin full-width tail bar + corner wraps
box("TailBar", (0, -2.262, 0.795), (1.34, 0.035, 0.026), TAILL, bevel=0.008)
for s in (-1, 1):
    box(f"TailBarWrap{s}", (s*0.745, -2.205, 0.795), (0.30, 0.035, 0.026), TAILL,
        rot=(0, 0, s*math.radians(42)), bevel=0.008)
# quad centre exhausts, paired, seated in the mesh
for sx, r in [(-0.255, 0.047), (-0.105, 0.055), (0.105, 0.055), (0.255, 0.047)]:
    cyl(f"Exhaust{sx}", (sx, -2.27, 0.665), r, 0.13, CHROME, rot=(math.radians(90),0,0), verts=28)
    cyl(f"ExhaustHole{sx}", (sx, -2.338, 0.665), r*0.76, 0.012, BLACK, rot=(math.radians(90),0,0), verts=28)
    torus(f"ExhaustLip{sx}", (sx, -2.335, 0.665), r*0.92, 0.008, CHROME, rot=(math.radians(90),0,0))
# orange bumper wrap under the mesh, diffuser tucked beneath it
box("RearBumperWrap", (0, -2.225, 0.365), (1.46, 0.09, 0.17), PAPAYA, bevel=0.025)
for s in (-1, 1):
    box(f"RearBumperCorner{s}", (s*0.79, -2.14, 0.375), (0.36, 0.09, 0.19), PAPAYA,
        rot=(0, 0, s*math.radians(40)), bevel=0.025)
box("Diffuser", (0, -2.13, 0.185), (1.34, 0.26, 0.10), CARBON,
    rot=(math.radians(10),0,0), bevel=0.012)
for i in range(5):
    box(f"DiffuserFin{i}", (-0.48+i*0.24, -2.16, 0.165), (0.016, 0.24, 0.13), CARBON,
        rot=(math.radians(10),0,0), bevel=0.003)
# integrated ducktail wing: wide, low, body-colour, short blended pylons,
# black under-blade, small endplates (reference active wing, not a GT wing)
def airfoil_wing(name, cx, cy, cz, span, mat, part="Body"):
    prof = [(0.165,0.0),(0.11,0.024),(0.02,0.032),(-0.08,0.024),(-0.165,0.004),
            (-0.10,-0.011),(0.0,-0.016),(0.10,-0.011)]  # (y,z), LE front
    pitch = math.radians(11); cp, sp = math.cos(pitch), math.sin(pitch)
    stations = [(-0.5,0.82,-0.035,-0.012),(-0.25,0.96,-0.01,0.004),(0.0,1.0,0.0,0.008),
                (0.25,0.96,-0.01,0.004),(0.5,0.82,-0.035,-0.012)]  # x/span, chord, sweep, dihedral
    verts, faces = [], []
    for fx, chord, sweep, dih in stations:
        for py, pz in prof:
            y, z = py*chord, pz*chord
            verts.append((cx+fx*span, cy+sweep + y*cp - z*sp, cz+dih + y*sp + z*cp))
    n = len(prof)
    for a in range(len(stations)-1):
        for i in range(n):
            j = (i+1) % n; faces.append((a*n+i, a*n+j, (a+1)*n+j, (a+1)*n+i))
    faces.append(tuple(range(n-1,-1,-1)))
    faces.append(tuple(range((len(stations)-1)*n, len(stations)*n)))
    return mesh_obj(name, verts, faces, mat, part, bevel=0.004, smooth=True, angle=30, solid=True)
for s in (-1, 1):
    extrude_side(f"WingPylon{s}", [(-1.86,0.90),(-2.04,0.90),(-2.12,0.955),(-1.94,0.965)],
                 s*0.42, 0.045, PAPAYA, bevel=0.010)
airfoil_wing("RearWing", 0, -2.04, 0.962, 1.62, PAPAYA)
airfoil_wing("WingUnderBlade", 0, -2.05, 0.938, 1.50, CARBON)
box("WingGurney", (0, -2.205, 0.978), (1.42, 0.010, 0.022), CARBON,
    rot=(math.radians(-18),0,0), bevel=0.003)
for s in (-1, 1):
    extrude_side(f"WingEndplate{s}",
                 [(-1.92,0.945),(-1.96,0.985),(-2.10,0.995),(-2.22,0.965),(-2.20,0.925),
                  (-2.02,0.918)],
                 s*0.812, 0.016, CARBON, bevel=0.005)

# ---------- wheels ----------
def build_wheel(name, cx, cy, r, width):
    part = f"WheelMesh_{name}"; side = 1 if cx > 0 else -1
    # lathe tyre: flat sidewalls + squared shoulders (was a blobby torus)
    prof = [(-0.50,0.60),(-0.50,0.86),(-0.42,0.965),(-0.24,1.0),(0.24,1.0),
            (0.42,0.965),(0.50,0.86),(0.50,0.60)]  # (x/width, radius/r)
    seg, verts, faces = 56, [], []
    for fx, fr in prof:
        for i in range(seg):
            a = 2*math.pi*i/seg
            verts.append((cx+fx*width, cy+math.cos(a)*fr*r, r+math.sin(a)*fr*r))
    for a_ in range(len(prof)-1):
        for i in range(seg):
            j = (i+1) % seg
            faces.append((a_*seg+i, a_*seg+j, (a_+1)*seg+j, (a_+1)*seg+i))
    mesh_obj(name+"_Tyre", verts, faces, TYRE, part, smooth=True, angle=28, solid=True)
    cyl(name+"_Barrel", (cx-side*0.03, cy, r), r*0.62, width*0.72, BLACK, part=part, rot=(0, math.radians(90), 0), verts=36)
    cyl(name+"_Disc", (cx-side*0.045, cy, r), r*0.52, 0.03, DISC, part=part, rot=(0, math.radians(90), 0), verts=36)
    box(name+"_Caliper", (cx-side*0.045, cy-0.15, r+0.09), (0.065, 0.12, 0.20), CALIP, part=part, bevel=0.012)
    xo = cx + side*(width/2 - 0.015)
    torus(name+"_RimLip", (xo, cy, r), r*0.635, 0.016, ALLOY, part=part, rot=(0, math.radians(90), 0))
    for i in range(5):
        for off in (-0.10, 0.10):
            a = 2*math.pi*i/5 + off
            dy, dz = math.sin(a)*r*0.36, math.cos(a)*r*0.36
            box(f"{name}_Spoke{i}_{off}", (xo, cy+dy, r+dz), (0.034, 0.030, r*0.68), ALLOY,
                part=part, rot=(-a, 0, 0), bevel=0.006)
    cyl(name+"_Hub", (xo, cy, r), 0.058, 0.055, ALLOY, part=part, rot=(0, math.radians(90), 0), verts=20)
    cyl(name+"_CentreLock", (xo+side*0.032, cy, r), 0.030, 0.028, CALIP, part=part, rot=(0, math.radians(90), 0), verts=6)

build_wheel("Wheel_Front_L", -0.755, FRONT_AXLE, FR, 0.25)
build_wheel("Wheel_Front_R",  0.755, FRONT_AXLE, FR, 0.25)
build_wheel("Wheel_Rear_L",  -0.84, REAR_AXLE, RR, 0.32)
build_wheel("Wheel_Rear_R",   0.84, REAR_AXLE, RR, 0.32)
log("model built, objects:", len(bpy.data.objects))

# ---------- ground / lights / cameras ----------
bpy.ops.mesh.primitive_plane_add(size=30, location=(0,0,0))
ground = bpy.context.object; ground.name = "Ground"
ground.data.materials.append(make_mat("GroundMat", (0.018,0.020,0.026), rough=0.16, metal=0.25, coat=0.7))
ground["part"] = "__noexport__"
def add_light(name, typ, loc, energy, rot=(0,0,0), color=(1,1,1)):
    ld = bpy.data.lights.new(name, typ); ld.energy = energy; ld.color = color
    o = bpy.data.objects.new(name, ld); o.location = loc; o.rotation_euler = rot
    scene.collection.objects.link(o); return o
add_light("Sun", 'SUN', (4, 3, 8), 4.2, rot=(math.radians(52), 0, math.radians(35)), color=(1, 0.92, 0.82))
add_light("Fill", 'AREA', (-6, 4, 4), 1400, rot=(math.radians(65), 0, math.radians(-50)), color=(0.75, 0.85, 1))
add_light("Rim", 'AREA', (0, -7, 4), 1800, rot=(math.radians(70), 0, math.radians(180)), color=(1, 0.8, 0.6))
world = bpy.data.worlds.new("World"); scene.world = world; world.use_nodes = True
world.node_tree.nodes["Background"].inputs[0].default_value = (0.015, 0.020, 0.032, 1)
world.node_tree.nodes["Background"].inputs[1].default_value = 0.85
# overhead softbox strip for clearcoat highlight roll-off
_sb = box("SoftboxStrip", (0, 0.4, 4.2), (1.4, 5.5, 0.05), make_mat("Softbox", (1,1,1), emission=(1,0.96,0.90)), part="__noexport__")
_sb.hide_render = True; _sb.hide_viewport = True
add_light("TopSoft", 'AREA', (0, 0.4, 4.0), 900, rot=(0,0,0), color=(1,0.96,0.90))
add_light("FrontFill", 'AREA', (-3, 7, 2.2), 900, rot=(math.radians(75),0,math.radians(-18)), color=(0.9,0.95,1))
cam_data = bpy.data.cameras.new("Cam"); cam_data.lens = 58
cam = bpy.data.objects.new("Cam", cam_data); scene.collection.objects.link(cam)
scene.camera = cam
scene.render.engine = 'BLENDER_EEVEE'
try: scene.view_settings.view_transform = 'AgX'; scene.view_settings.look = 'Medium High Contrast'; scene.view_settings.exposure = 0.0
except Exception: pass
scene.render.resolution_x, scene.render.resolution_y = 1600, 900
try: scene.eevee.taa_render_samples = 128
except Exception as e: log("eevee samples", repr(e))

def render_at(loc, target, path):
    cam.location = loc
    cam.rotation_euler = (Vector(target) - Vector(loc)).to_track_quat('-Z', 'Y').to_euler()
    scene.render.filepath = path
    bpy.ops.render.render(write_still=True)
    log("render saved", path)

bpy.ops.wm.save_as_mainfile(filepath=BLEND_OUT)
log("blend saved", BLEND_OUT)

# ---------- export .bytes ----------
MATS = [
 ("CarBody",[0.8,0.8,0.8,1],0.4,0.3),("Trim_Black",[0.01,0.01,0.011,1],0,0.6),
 ("Chrome",[0.75,0.75,0.77,1],1,0.18),("Lamp_Head",[0.9,0.95,1,1],0.2,0.1),
 ("Lamp_Tail",[0.6,0.02,0.02,1],0.2,0.2),("Tyre_Rubber",[0.02,0.02,0.022,1],0,0.82),
 ("Wheel_Alloy",[0.62,0.64,0.66,1],1,0.22),("Brake_Disc",[0.45,0.45,0.46,1],1,0.35),
 ("Brake_Caliper",[0.75,0.05,0.03,1],0.3,0.4),("Aero_Carbon",[0.012,0.013,0.015,1],0.2,0.55),
 ("Kit_Paint",[0.8,0.8,0.8,1],0.4,0.3),("Kit_Carbon",[0.02,0.02,0.02,1],0.3,0.3),
 ("Kit_Steel",[0.6,0.6,0.62,1],1,0.3),("Kit_Burnt",[0.35,0.3,0.55,1],1,0.25),
 ("Cabin_Lining",[0.05,0.05,0.06,1],0,0.9),("Cabin_Soft",[0.08,0.08,0.09,1],0,0.8),
 ("Cabin_Leather",[0.12,0.07,0.05,1],0,0.6),("Cabin_Grip",[0.03,0.03,0.03,1],0,0.7),
 ("Cabin_Metal",[0.5,0.5,0.52,1],1,0.35),
]
MID = {m[0]: i for i, m in enumerate(MATS)}
UV = {"paint":(0.10,0.90),"glass":(0.10,0.55),"trim":(0.55,0.55),"light":(0.55,0.90),"tail":(0.85,0.90)}
WHEEL_PIVOTS = {
 "WheelMesh_Wheel_Front_L": (-0.755, FR, FRONT_AXLE), "WheelMesh_Wheel_Front_R": (0.755, FR, FRONT_AXLE),
 "WheelMesh_Wheel_Rear_L":  (-0.84, RR, REAR_AXLE),   "WheelMesh_Wheel_Rear_R":  (0.84, RR, REAR_AXLE),
}
# Separate named parts with hinge pivots (Unity coords x, height, length).
# *_Aero parts are the factory pieces Garage.Fit swaps for kit_* stock parts,
# so kit_car_meridian stock options are re-synced to this exact geometry below
# (damage shedding then removes the real v8 bumper/wing/exhaust, not a slab).
PART_PIVOTS = {
 "Body": (0, 0, 0), "Bonnet": (0, 0.70, 1.06),
 "Door_L": (-0.87, 0.55, 0.70), "Door_R": (0.87, 0.55, 0.70),
 "FrontBumper_Aero": (0, 0.32, 1.95), "RearBumper_Aero": (0, 0.50, -1.95),
 "Exhausts_Aero": (0, 0.665, -2.05), "RearWing_Aero": (0, 0.92, -1.86),
 "SideSkirts_Aero": (0, 0.18, 0.0), "Glasshouse": (0, 0.80, 0.0),
}
PART_PIVOTS.update(WHEEL_PIVOTS)
def part_of(obj):
    n = obj.name
    if obj.get("part", "").startswith("WheelMesh_"): return obj["part"]
    if n.startswith("Bonnet"): return "Bonnet"
    if n.startswith(("DoorSkin", "Intake", "Mirror")):
        return "Door_L" if n.endswith("-1") or "Mirror-1" in n or n.endswith("Glass-1") else "Door_R"
    if n.startswith(("FrontSplitter", "FrontIntake", "FrontSideIntake", "NoseBlade", "FrontBumper")):
        return "FrontBumper_Aero"
    if n.startswith("Exhaust"): return "Exhausts_Aero"
    if n.startswith(("TailBar", "RearMesh", "RearHaunchVent", "RearReflector",
                     "RearBumper", "Diffuser")): return "RearBumper_Aero"
    if n.startswith(("RearWing", "Wing", "Decklid")): return "RearWing_Aero"
    if n.startswith("SideSkirt"): return "SideSkirts_Aero"
    if n.startswith(("Glasshouse", "APillar", "CPillar", "BPillar", "RoofRail",
                     "SideGlass", "QuarterGlass", "WindshieldHeader")): return "Glasshouse"
    return "Body"
dg = bpy.context.evaluated_depsgraph_get()
order = list(PART_PIVOTS.keys())
parts = {p: {"v": [], "subs": {}} for p in order}
for obj in bpy.data.objects:
    if obj.type != 'MESH': continue
    if obj.get("part", "") == "__noexport__": continue
    pname = part_of(obj)
    obj["part"] = pname  # .blend objects carry their export part too
    ev = obj.evaluated_get(dg); me = ev.to_mesh(); me.calc_loop_triangles()
    mat_name = obj.data.materials[0].name if obj.data.materials else "TrimBlack"
    bytes_mat, uvkey = EXPORT_MAT.get(mat_name, ("Trim_Black", "trim"))
    pivot = PART_PIVOTS[pname]; P = parts[pname]; mw = obj.matrix_world
    loop_base = {}
    try: corner_n = me.corner_normals
    except Exception: corner_n = None
    for tri in me.loop_triangles:
        idxs = []
        for li in tri.loops:
            vk = me.loops[li].vertex_index
            ln = corner_n[li].vector if corner_n is not None else me.loops[li].normal
            key = (vk, round(ln.x,3), round(ln.y,3), round(ln.z,3), uvkey)
            if key in loop_base: idxs.append(loop_base[key]); continue
            v = me.vertices[vk]; w = mw @ v.co
            pos = (w.x - pivot[0], w.z - pivot[1], w.y - pivot[2])
            n = mw.to_3x3() @ Vector(ln); n.normalize()
            loop_base[key] = len(P["v"])
            P["v"].append((pos, (n.x, n.z, n.y), UV[uvkey]))
            idxs.append(loop_base[key])
        P["subs"].setdefault(bytes_mat, []).extend(idxs)
    ev.to_mesh_clear()

backup = os.path.join(PROJ, "Assets/Game/car_meridian_v7_backup.bytes")
if os.path.exists(OUT_BYTES) and not os.path.exists(backup):
    shutil.copy(OUT_BYTES, backup); log("v7 backup saved", backup)
header = {"parts": [], "materials": [{"name": m[0], "color": m[1], "metal": m[2], "rough": m[3],
                                     "map": "", "cut": False} for m in MATS]}
blob = b""
for pname in order:
    P = parts[pname]; subs, indices = [], []
    for mat, idx in P["subs"].items():
        subs += [MID[mat], len(idx)]; indices += idx
    wheel = "WheelPivot_" + pname.split("WheelMesh_")[1] if pname.startswith("WheelMesh_") else ""
    header["parts"].append({"name": pname, "wheel": wheel,
                            "pivot": list(PART_PIVOTS[pname]),
                            "verts": len(P["v"]), "subs": subs, "indices": len(indices)})
    for pos, nor, uv in P["v"]:
        blob += struct.pack("<10f", pos[0], pos[1], pos[2], nor[0], nor[1], nor[2], uv[0], uv[1], uv[0], uv[1])
    blob += struct.pack("<%di" % len(indices), *indices)
    log("part", pname, "pivot", PART_PIVOTS[pname], "verts", len(P["v"]), "tris", len(indices)//3)
with open(OUT_BYTES, "wb") as f:
    f.write(json.dumps(header).encode() + b"\n" + blob)
log("bytes written", OUT_BYTES, os.path.getsize(OUT_BYTES))

# --- sync kit stock parts to v8 factory geometry (other kit options kept) ---
KIT_BYTES = os.path.join(MODELS, "kit_car_meridian.bytes")
KIT_SYNC = {"front_stock": "FrontBumper_Aero", "rear_stock": "RearBumper_Aero",
            "wing_stock": "RearWing_Aero", "skirt_stock": "SideSkirts_Aero",
            "exh_stock": "Exhausts_Aero"}
KIT_MAT = {"CarBody": "Kit_Paint", "Aero_Carbon": "Kit_Carbon", "Chrome": "Kit_Steel"}
try:
    raw = open(KIT_BYTES, "rb").read(); cut = raw.index(b"\n")
    khead = json.loads(raw[:cut]); at = cut + 1; kept = {}
    for p in khead["parts"]:
        kept[p["name"]] = raw[at:at + p["verts"]*40 + p["indices"]*4]
        at += p["verts"]*40 + p["indices"]*4
    kbackup = os.path.join(PROJ, "Assets/Game/kit_car_meridian_v7_backup.bytes")
    if not os.path.exists(kbackup): shutil.copy(KIT_BYTES, kbackup)
    kblob = b""
    for p in khead["parts"]:
        if p["name"] not in KIT_SYNC:
            kblob += kept[p["name"]]; continue
        src = KIT_SYNC[p["name"]]; P = parts[src]; piv = PART_PIVOTS[src]
        subs, indices = [], []
        for mat, idx in P["subs"].items():
            subs += [MID[KIT_MAT.get(mat, mat)], len(idx)]; indices += idx
        p["verts"] = len(P["v"]); p["indices"] = len(indices); p["subs"] = subs
        p["pivot"] = [0, 0, 0]; p["wheel"] = ""
        for pos, nor, uv in P["v"]:  # kit verts are car-space; paint UV -> trim zone
            kblob += struct.pack("<10f", pos[0]+piv[0], pos[1]+piv[1], pos[2]+piv[2],
                                 nor[0], nor[1], nor[2], 0.55, 0.55, 0.55, 0.55)
        kblob += struct.pack("<%di" % len(indices), *indices)
        log("kit sync", p["name"], "<-", src, "verts", p["verts"])
    with open(KIT_BYTES, "wb") as f:
        f.write(json.dumps(khead).encode() + b"\n" + kblob)
    log("kit bytes written", KIT_BYTES, os.path.getsize(KIT_BYTES))
except Exception as e:
    log("kit sync FAILED", repr(e))

try:
    render_at((-4.4, 5.6, 1.25), (0, 0.25, 0.42), PREVIEW)
    render_at((-9.2, 0.1, 0.85), (0, 0.05, 0.48), SIDE)
    render_at((-4.6, -5.8, 1.35), (0, -0.3, 0.45), REAR)
except Exception as e:
    log("render failed", repr(e))
bpy.ops.wm.save_as_mainfile(filepath=BLEND_OUT)
print("MERIDIAN_V8_DONE", os.path.getsize(OUT_BYTES))

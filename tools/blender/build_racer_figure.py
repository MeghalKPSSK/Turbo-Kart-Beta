"""Build the racer: a person in leathers, gloves, boots and a full-face helmet, on a skeleton.
Used for everyone who appears in the story scenes (src/game/systems/director.js).

    pip install bpy numpy scikit-image     then     python3 tools/blender/build_racer_figure.py

The body is sculpted as a signed distance field (tapered limbs blended into each other, with
seams, pads and creases pressed into the surface), so there are no joints to see, then
meshed, weighted to the skeleton and exported to public/models/kit/racer.glb.
Working axes: +Y up, +Z forward, +X the figure's left, metres.
"""
from pathlib import Path

import bpy  # first: provides mathutils
import numpy as np
from mathutils import Vector
from skimage.measure import marching_cubes

OUT = Path(__file__).resolve().parents[2] / "public" / "models" / "kit" / "racer.glb"
V = np.array

# joint positions of the left side; the right mirrors in x
J = {
    "hips": V([0, 0.955, 0]), "spine": V([0, 1.09, -0.005]), "chest": V([0, 1.26, -0.012]), "neck": V([0, 1.475, -0.02]), "head": V([0, 1.565, 0.0]), "top": V([0, 1.8, 0.0]),
    "shoulder": V([0.182, 1.418, -0.018]), "elbow": V([0.262, 1.15, -0.035]), "wrist": V([0.288, 0.915, 0.03]), "tips": V([0.292, 0.75, 0.055]),
    "thigh": V([0.092, 0.92, 0]), "knee": V([0.118, 0.5, 0.012]), "ankle": V([0.128, 0.095, -0.022]), "toe": V([0.152, 0.035, 0.15]),
}
mirror = lambda p: p * V([-1, 1, 1])


def round_cone(p, a, b, ra, rb, squash=(1, 1, 1)):
    q = (p - a) / V(squash)
    ba = (b - a) / V(squash)
    h = np.clip((q @ ba) / (ba @ ba), 0, 1)
    return np.linalg.norm(q - h[..., None] * ba, axis=-1) - (ra + (rb - ra) * h)


def ellipsoid(p, c, r):
    q = (p - c) / V(r)
    k = np.linalg.norm(q, axis=-1)
    return (k - 1) * min(r)


def blend(a, b, k):
    h = np.clip(0.5 + 0.5 * (b - a) / k, 0, 1)
    return b + (a - b) * h - k * h * (1 - h)


def noise(p, f, seed):
    rng = np.random.default_rng(seed)
    out = 0
    for _ in range(7):
        d = rng.normal(size=3)
        d /= np.linalg.norm(d)
        out = out + np.sin((p @ d) * f * rng.uniform(0.7, 1.4) + rng.uniform(0, 6.28))
    return out / 7


def limb_t(p, a, b):
    ba = b - a
    return np.clip(((p - a) @ ba) / (ba @ ba), -0.2, 1.2)


def body(p):
    m = p.copy()
    m[..., 0] = np.abs(m[..., 0])
    # torso
    d = ellipsoid(p, V([0, 0.965, -0.012]), (0.162, 0.125, 0.122))
    d = blend(d, ellipsoid(p, V([0, 1.09, -0.004]), (0.139, 0.15, 0.103)), 0.07)
    d = blend(d, ellipsoid(p, V([0, 1.275, -0.014]), (0.168, 0.185, 0.122)), 0.07)
    d = blend(d, ellipsoid(m, V([0.082, 1.325, 0.05]), (0.092, 0.075, 0.066)), 0.05)       # chest
    d = blend(d, ellipsoid(m, V([0.075, 0.93, -0.068]), (0.085, 0.09, 0.075)), 0.05)       # seat
    d = blend(d, round_cone(m, V([0.045, 1.445, -0.03]), J["shoulder"], 0.058, 0.066), 0.05)   # trapezius
    d = blend(d, round_cone(p, V([0, 1.40, -0.02]), V([0, 1.53, -0.008]), 0.068, 0.06), 0.035)
    d = blend(d, ellipsoid(p, V([0, 1.335, -0.115]), (0.085, 0.13, 0.05)), 0.05)           # aero hump
    # arms
    arm = ellipsoid(m, J["shoulder"] + V([0.012, -0.004, 0]), (0.069, 0.074, 0.07))
    arm = blend(arm, round_cone(m, J["shoulder"], J["elbow"], 0.058, 0.046), 0.03)
    arm = blend(arm, ellipsoid(m, J["shoulder"] * 0.5 + J["elbow"] * 0.5 + V([0.004, 0, 0.014]), (0.05, 0.095, 0.05)), 0.03)
    fore = round_cone(m, J["elbow"], J["wrist"], 0.0475, 0.0345)
    fore = blend(fore, ellipsoid(m, J["elbow"] * 0.7 + J["wrist"] * 0.3, (0.05, 0.085, 0.05)), 0.02)
    arm = blend(arm, fore, 0.012)
    d = blend(d, arm, 0.034)
    # glove: gauntlet cuff, palm, four curled fingers and a thumb
    cuff = round_cone(m, J["wrist"] + V([-0.004, 0.075, -0.018]), J["wrist"] + V([0, 0.0, 0]), 0.05, 0.041)
    hand = ellipsoid(m, J["wrist"] + V([0.004, -0.055, 0.012]), (0.026, 0.056, 0.044))
    for i in range(4):
        z = 0.043 - i * 0.021
        a = J["wrist"] + V([0.006, -0.092 + abs(i - 1.3) * 0.004, z + 0.004])
        b = a + V([-0.004, -0.04, 0.007])
        c = b + V([-0.024, -0.026, 0.004])
        hand = blend(hand, np.minimum(round_cone(m, a, b, 0.0125, 0.0115), round_cone(m, b, c, 0.0115, 0.0098)), 0.007)
    t0 = J["wrist"] + V([-0.006, -0.032, 0.046])
    hand = blend(hand, np.minimum(round_cone(m, t0, t0 + V([-0.008, -0.032, 0.02]), 0.0155, 0.013), round_cone(m, t0 + V([-0.008, -0.032, 0.02]), t0 + V([-0.014, -0.062, 0.014]), 0.013, 0.0108)), 0.012)
    knuckle = ellipsoid(m, J["wrist"] + V([0.028, -0.072, 0.014]), (0.013, 0.022, 0.036))
    hand = blend(hand, knuckle, 0.006)
    d = blend(d, np.minimum(cuff, blend(cuff, hand, 0.02)), 0.004)
    # legs
    leg = round_cone(m, J["thigh"], J["knee"], 0.097, 0.063)
    leg = blend(leg, ellipsoid(m, J["thigh"] * 0.62 + J["knee"] * 0.38 + V([0.006, 0, 0.022]), (0.083, 0.17, 0.085)), 0.04)
    shin = round_cone(m, J["knee"], J["ankle"], 0.06, 0.044)
    shin = blend(shin, ellipsoid(m, J["knee"] * 0.68 + J["ankle"] * 0.32 + V([0.0, 0, -0.026]), (0.059, 0.115, 0.06)), 0.03)
    leg = blend(leg, shin, 0.02)
    d = blend(d, leg, 0.045)
    # boots
    boot = round_cone(m, V([0.123, 0.32, -0.012]), J["ankle"] + V([0, 0.02, 0]), 0.066, 0.052)
    foot = ellipsoid(m, V([0.139, 0.052, 0.066]), (0.05, 0.05, 0.135))
    foot = blend(foot, ellipsoid(m, V([0.128, 0.055, -0.035]), (0.044, 0.056, 0.058)), 0.03)
    boot = blend(boot, foot, 0.045)
    boot = np.maximum(boot, 0.004 - p[..., 1])
    sole = np.maximum(foot - 0.005, np.abs(p[..., 1] - 0.014) - 0.012)
    d = np.minimum(d, np.minimum(boot, sole))
    # protectors standing out of the suit: shoulders, elbows, knees, shins
    pads = [(J["shoulder"] + V([0.052, 0.012, 0]), (0.03, 0.05, 0.05)), (J["elbow"] + V([0.026, 0.0, -0.03]), (0.03, 0.055, 0.032)),
            (J["knee"] + V([0.008, 0.01, 0.052]), (0.046, 0.066, 0.03)), (J["knee"] * 0.6 + J["ankle"] * 0.4 + V([0.0, 0, 0.038]), (0.034, 0.1, 0.026))]
    for c, r in pads:
        d = blend(d, ellipsoid(m, c, r), 0.007)
    # creases: folds across the inside of joints and at the waist, faint ones everywhere
    fold = 0
    for c, reach, axis, f in ((J["elbow"], 0.085, V([0.15, 1, 0.3]), 190), (J["knee"] + V([0, 0, -0.04]), 0.11, V([0, 1, 0.25]), 150), (V([0.05, 1.05, 0.03]), 0.12, V([0.25, 1, 0]), 135),
                              (J["shoulder"] + V([-0.05, -0.06, 0.03]), 0.09, V([1, 0.75, 0]), 150), (J["thigh"] + V([-0.01, 0.0, 0.06]), 0.1, V([0.6, 1, 0]), 130)):
        w = np.exp(-(np.linalg.norm(m - c, axis=-1) / reach) ** 2)
        fold = fold + w * np.sin((m @ (axis / np.linalg.norm(axis))) * f + 2.2 * noise(m, 28, 3))
    hard = np.clip((0.33 - p[..., 1]) / 0.03, 0, 1) + np.clip((0.03 - np.abs(d - 0)) * 0, 0, 1)
    d = d + (0.0021 * fold + 0.0012 * noise(p, 60, 11)) * (1 - np.clip(hard, 0, 1))
    # seams
    x, y, z = p[..., 0], p[..., 1], p[..., 2]
    groove = lambda t, w=0.0032, deep=0.0026: deep * np.exp(-(t / w) ** 2)
    suit = np.clip((y - 0.34) / 0.02, 0, 1)
    d = d + groove(x) * (z > 0) * (y > 0.98) * (y < 1.5)                          # zip
    d = d + groove(y - 1.045 - 0.02 * np.cos(x * 9)) * (np.abs(x) < 0.17) * suit   # waist
    d = d + groove(y - 1.345 + 0.35 * np.abs(x) - 0.02) * (np.abs(x) < 0.17) * (z > 0)
    d = d + groove(m[..., 0] - 0.125 - 0.02 * np.sin(y * 9)) * (y > 1.06) * (y < 1.34) * (m[..., 0] < 0.17)
    d = d - 0.0035 * np.exp(-((y - 1.522) / 0.011) ** 2) * (np.abs(x) < 0.1)       # collar
    d = d - 0.003 * np.exp(-((y - 0.327) / 0.008) ** 2) * (m[..., 0] < 0.24)       # boot top
    return d


MATS = {}


def material(name):
    if name in MATS:
        return MATS[name]
    # The game paints the suit and the helmet itself, panel by panel (see racerPaint.js).
    look = {"Racer_Suit": ((0.05, 0.05, 0.055), 0.5, 0.0), "Racer_Helmet": ((0.8, 0.1, 0.05), 0.14, 0.05), "Racer_Visor": ((0.004, 0.005, 0.008), 0.035, 0.35)}[name]
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    b = m.node_tree.nodes["Principled BSDF"]
    b.inputs["Base Color"].default_value = (*look[0], 1)
    b.inputs["Roughness"].default_value = look[1]
    b.inputs["Metallic"].default_value = look[2]
    if name != "Racer_Suit":
        b.inputs["Coat Weight"].default_value = 1
        b.inputs["Coat Roughness"].default_value = 0.03
    MATS[name] = m
    return m


def mesh_field(field, low, high, step):
    axes = [np.arange(a, b, step) for a, b in zip(low, high)]
    grid = np.stack(np.meshgrid(*axes, indexing="ij"), -1)
    values = np.concatenate([field(part) for part in np.array_split(grid, 24)], 0)
    verts, faces, _, _ = marching_cubes(values, 0, spacing=(step,) * 3)
    return verts + V(low), faces[:, ::-1]


def to_object(name, verts, faces, look, ratio):
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata([(x, -z, y) for x, y, z in verts], [], faces.tolist())      # to Blender's Z-up
    node = bpy.data.objects.new(name, mesh)
    bpy.context.scene.collection.objects.link(node)
    bpy.context.view_layer.objects.active = node
    node.select_set(True)
    smooth = node.modifiers.new("s", "SMOOTH")
    smooth.iterations, smooth.factor = 2, 0.4
    dec = node.modifiers.new("d", "DECIMATE")
    dec.ratio = ratio
    for mod in list(node.modifiers):
        bpy.ops.object.modifier_apply(modifier=mod.name)
    mesh = node.data
    if sum(p.normal.dot(p.center - Vector((0, 0, 1.0))) for p in mesh.polygons) < 0:
        mesh.flip_normals()
    mesh.materials.append(material(look))
    # The rest position of every point travels in two UV sets, so the shader can draw the
    # panels of the suit exactly, however the body moves. (The exporter flips V.)
    first, second = mesh.uv_layers.new(name="RestXY"), mesh.uv_layers.new(name="RestZ")
    for poly in mesh.polygons:
        poly.use_smooth = True
        for loop in poly.loop_indices:
            co = mesh.vertices[mesh.loops[loop].vertex_index].co
            first.data[loop].uv = (co.x, 1 - co.z)
            second.data[loop].uv = (-co.y, 1)
    print(name, len(mesh.polygons), "triangles")
    return node


# ------------------------------------------------------------------ helmet
HC = V([0, 1.665, 0.005])


def shell(p):
    q = p - HC
    x, y, z = q[..., 0], q[..., 1], q[..., 2]
    d = ellipsoid(q, V([0, 0.018, -0.012]), (0.122, 0.134, 0.146))
    chin = ellipsoid(q, V([0, -0.07, 0.052]), (0.096, 0.066, 0.108))              # chin bar
    d = blend(d, chin, 0.045)
    d = blend(d, ellipsoid(q, V([0, -0.045, -0.055]), (0.105, 0.085, 0.09)), 0.04)
    d = np.maximum(d, -(y + 0.122 + 0.02 * np.clip(-z * 6, -1, 1)))               # open neck
    d = np.maximum(d, -(ellipsoid(q, V([0, -0.15, -0.01]), (0.088, 0.09, 0.1))))
    # visor recess: a band across the front
    band = np.maximum(np.abs(y - 0.012 - 0.18 * np.abs(x)) - (0.044 - 0.1 * np.abs(x)), 0.012 - z)
    d = np.maximum(d, -np.maximum(band, -(d + 0.0075)))
    # rear spoiler, chin vent, brow vents
    d = blend(d, ellipsoid(q, V([0, 0.075, -0.13]), (0.07, 0.018, 0.05)), 0.02)
    d = np.maximum(d, -(np.maximum(np.maximum(np.abs(y + 0.072) - 0.011, np.abs(x) - 0.034), 0.12 - z) + 0.0))
    for side in (-1, 1):
        d = np.maximum(d, -np.maximum(np.maximum(np.abs(y - 0.088 + 0.12 * np.abs(x)) - 0.0065, np.abs(x - side * 0.048) - 0.019), 0.05 - z))
        d = d + 0.003 * np.exp(-((x - side * (0.052 + 0.1 * np.abs(y - 0.06))) / 0.004) ** 2) * (y > 0.06)
    return d


def visor(p):
    q = p - HC
    x, y, z = q[..., 0], q[..., 1], q[..., 2]
    d = blend(ellipsoid(q, V([0, 0.018, -0.012]), (0.122, 0.134, 0.146)), ellipsoid(q, V([0, -0.07, 0.052]), (0.096, 0.066, 0.108)), 0.045)
    band = np.maximum(np.abs(y - 0.012 - 0.18 * np.abs(x)) - (0.0445 - 0.1 * np.abs(x)), 0.002 - z)
    return np.maximum(np.maximum(d + 0.0015, -(d + 0.012)), band)


# ------------------------------------------------------------------ skeleton
def rig():
    data = bpy.data.armatures.new("Racer")
    node = bpy.data.objects.new("Racer", data)
    bpy.context.scene.collection.objects.link(node)
    bpy.context.view_layer.objects.active = node
    bpy.ops.object.mode_set(mode="EDIT")
    z_up = lambda p: Vector((p[0], -p[2], p[1]))
    made = {}

    def bone(name, a, b, parent=None):
        e = data.edit_bones.new(name)
        e.head, e.tail = z_up(a), z_up(b)
        e.parent = made.get(parent)
        made[name] = e

    bone("Hips", J["hips"], J["spine"])
    bone("Spine", J["spine"], J["chest"], "Hips")
    bone("Chest", J["chest"], J["neck"], "Spine")
    bone("Neck", J["neck"], J["head"], "Chest")
    bone("Head", J["head"], J["top"], "Neck")
    for s, f in (("L", lambda p: p), ("R", mirror)):
        bone(f"UpperArm_{s}", f(J["shoulder"]), f(J["elbow"]), "Chest")
        bone(f"ForeArm_{s}", f(J["elbow"]), f(J["wrist"]), f"UpperArm_{s}")
        bone(f"Hand_{s}", f(J["wrist"]), f(J["tips"]), f"ForeArm_{s}")
        bone(f"Thigh_{s}", f(J["thigh"]), f(J["knee"]), "Hips")
        bone(f"Shin_{s}", f(J["knee"]), f(J["ankle"]), f"Thigh_{s}")
        bone(f"Foot_{s}", f(J["ankle"]), f(J["toe"]), f"Shin_{s}")
    bpy.ops.object.mode_set(mode="OBJECT")
    return node


def weigh(node, armature):
    """Weights by distance to each bone, measured in limb radii, with soft joints."""
    p = np.array([(v.co.x, v.co.z, -v.co.y) for v in node.data.vertices])
    side = np.where(p[:, 0] >= 0, 1.0, -1.0)
    m = p * np.stack([side, np.ones(len(p)), np.ones(len(p))], 1)
    seg = {"Hips": ("hips", "spine", 0.15), "Spine": ("spine", "chest", 0.14), "Chest": ("chest", "neck", 0.15), "Neck": ("neck", "head", 0.06),
           "UpperArm": ("shoulder", "elbow", 0.058), "ForeArm": ("elbow", "wrist", 0.045), "Hand": ("wrist", "tips", 0.045),
           "Thigh": ("thigh", "knee", 0.09), "Shin": ("knee", "ankle", 0.058), "Foot": ("ankle", "toe", 0.05)}
    score = {}
    for name, (a, b, r) in seg.items():
        score[name] = np.exp(-5.5 * np.clip(round_cone(m, J[a], J[b], 0, 0) / r, 0, 9) ** 1.25)
    arm = np.clip((m[:, 0] - 0.15) / 0.055, 0, 1) * np.clip((m[:, 0] - 0.205) / 0.03 + (m[:, 1] > 1.2), 0, 1)
    for name in ("UpperArm", "ForeArm", "Hand"):
        score[name] *= arm
    for name in ("Hips", "Spine", "Chest"):
        score[name] *= 1 - 0.97 * arm
    leg = np.clip((0.985 - m[:, 1]) / 0.11, 0, 1)
    for name in ("Thigh", "Shin", "Foot"):
        score[name] *= leg * (1 - arm)
    score["Hips"] *= 1 - 0.96 * np.clip((0.9 - m[:, 1]) / 0.1, 0, 1)
    total = sum(score.values()) + 1e-9
    groups = {}
    for name, w in score.items():
        w = w / total
        for i in np.flatnonzero(w > 0.012):
            full = name if name in ("Hips", "Spine", "Chest", "Neck") else f"{name}_{'L' if side[i] > 0 else 'R'}"
            if full not in groups:
                groups[full] = node.vertex_groups.new(name=full)
            groups[full].add([int(i)], float(w[i]), "REPLACE")
    bind(node, armature)


def bind(node, armature):
    node.parent = armature
    node.modifiers.new("Armature", "ARMATURE").object = armature


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    verts, faces = mesh_field(body, (-0.42, -0.02, -0.26), (0.42, 1.62, 0.28), 0.0052)
    figure = to_object("RacerBody", verts, faces, "Racer_Suit", 0.13)
    verts, faces = mesh_field(shell, (-0.15, 1.5, -0.2), (0.15, 1.85, 0.21), 0.0026)
    helmet = to_object("RacerHelmet", verts, faces, "Racer_Helmet", 0.13)
    verts, faces = mesh_field(visor, (-0.15, 1.55, -0.02), (0.15, 1.8, 0.21), 0.0024)
    glass = to_object("RacerVisor", verts, faces, "Racer_Visor", 0.16)
    armature = rig()
    weigh(figure, armature)
    for node in (helmet, glass):
        node.vertex_groups.new(name="Head").add(range(len(node.data.vertices)), 1.0, "REPLACE")
        bind(node, armature)
    OUT.parent.mkdir(parents=True, exist_ok=True)
    bpy.ops.export_scene.gltf(filepath=str(OUT), export_format="GLB", export_yup=True, export_skins=True, export_animations=False)
    print("wrote", OUT, OUT.stat().st_size // 1024, "KB")


if __name__ == "__main__":
    main()

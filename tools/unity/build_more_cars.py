"""The Unity game's extra cars, sculpted exactly like the first four (tools/blender/build_race_cars.py).

    python3 tools/unity/build_more_cars.py [car_kitsune ...] [--look]

Writes tools/unity/models/<id>.glb and the paint sheet into the game's textures; then run
export_models.py. --look also renders a picture of each to /tmp/cars.
"""
import sys
from pathlib import Path

import bpy
from mathutils import Vector

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE.parent / "blender"))
import build_race_cars as cars  # noqa: E402

OUT = HERE / "models"
DONORS = cars.MODELS

MORE = {
    "car_kitsune": dict(            # wide coupe off the mountain roads: long bonnet, big wing
        donor="car_vector_gp", wheelbase=2.62, track=0.805, radius=0.338, length=4.50, width=1.92,
        top=[(-2.25, 0.93), (-1.7, 0.96), (-1.2, 0.945), (0.3, 0.915), (0.9, 0.89), (1.6, 0.805), (2.0, 0.715), (2.25, 0.60)],
        shoulder=[(-2.25, 0.92), (-1.7, 0.985), (-1.31, 0.995), (-0.6, 0.915), (0.3, 0.87), (0.9, 0.865), (1.31, 0.885), (1.8, 0.78), (2.25, 0.62)],
        half=[(-2.25, 0.87), (-1.7, 0.955), (-1.31, 0.975), (-0.6, 0.895), (0.3, 0.885), (0.95, 0.925), (1.31, 0.965), (1.8, 0.93), (2.25, 0.85)],
        roof=[(-2.0, 0.93), (-1.5, 1.105), (-1.0, 1.24), (-0.5, 1.30), (0.0, 1.305), (0.35, 1.25), (0.75, 1.06), (1.12, 0.87)],
        cabin=[(-2.0, 0.56), (-1.2, 0.72), (-0.4, 0.775), (0.35, 0.77), (0.75, 0.74), (1.12, 0.67)],
        base=0.89, tumble=0.42, nose=0.24, tail=0.10, rake=0.10, floor=0.125, tuck=0.065,
        cuts=[((0, 0.36, 2.26), (0.44, 0.115, 0.15), 0.05, 0), ((0.72, 0.32, 2.14), (0.12, 0.08, 0.16), 0.04, 0)],
        vents=[(0.34, 1.25, 0.12, 0.16)], wing=dict(z=-1.98, y=1.27, half=0.80, chord=0.27), stripe=None, lamps="slant", tail_lamp="rings", hatch=False),
    "car_regent": dict(             # super saloon
        donor="car_emberline_gp", wheelbase=2.92, track=0.815, radius=0.36, length=4.95, width=1.93,
        top=[(-2.475, 0.98), (-1.9, 1.03), (-1.3, 1.01), (0.4, 0.97), (1.0, 0.945), (1.7, 0.87), (2.2, 0.79), (2.475, 0.70)],
        shoulder=[(-2.475, 0.97), (-1.9, 1.03), (-1.46, 1.03), (0, 0.95), (0.9, 0.915), (1.46, 0.915), (2.1, 0.83), (2.475, 0.71)],
        half=[(-2.475, 0.86), (-1.9, 0.945), (-1.46, 0.965), (-0.6, 0.92), (0.4, 0.915), (1.46, 0.955), (2.1, 0.925), (2.475, 0.85)],
        roof=[(-2.1, 0.99), (-1.6, 1.17), (-1.0, 1.36), (-0.4, 1.42), (0.05, 1.415), (0.5, 1.29), (0.85, 1.12), (1.22, 0.93)],
        cabin=[(-2.1, 0.62), (-1.1, 0.75), (-0.2, 0.795), (0.5, 0.78), (1.22, 0.68)],
        base=0.95, tumble=0.38, nose=0.18, tail=0.09, rake=0.06, floor=0.15, tuck=0.055,
        cuts=[((0, 0.52, 2.49), (0.36, 0.13, 0.12), 0.05, 0), ((0.66, 0.34, 2.42), (0.18, 0.085, 0.15), 0.04, 0)],
        vents=[], wing=None, lip=False, stripe=None, lamps="slant", tail_lamp="strip", hatch=False),
    "car_bastion": dict(            # performance four-by-four
        donor="car_apex_gp", wheelbase=2.96, track=0.83, radius=0.395, length=4.88, width=2.02,
        top=[(-2.44, 1.10), (-1.5, 1.13), (0.6, 1.13), (1.1, 1.11), (1.7, 1.05), (2.2, 0.98), (2.44, 0.90)],
        shoulder=[(-2.44, 1.10), (-1.48, 1.14), (0, 1.09), (1.0, 1.07), (1.48, 1.07), (2.1, 0.99), (2.44, 0.90)],
        half=[(-2.44, 0.90), (-1.9, 0.98), (-1.48, 1.005), (-0.6, 0.955), (0.5, 0.955), (1.48, 1.00), (2.1, 0.975), (2.44, 0.91)],
        roof=[(-2.42, 1.12), (-2.25, 1.38), (-2.0, 1.60), (-1.5, 1.68), (-0.5, 1.72), (0.1, 1.70), (0.55, 1.54), (0.95, 1.31), (1.3, 1.09)],
        cabin=[(-2.42, 0.78), (-1.5, 0.83), (-0.3, 0.845), (0.55, 0.83), (1.3, 0.73)],
        base=1.09, tumble=0.28, nose=0.16, tail=0.06, rake=0.02, floor=0.25, tuck=0.05,
        cuts=[((0, 0.70, 2.46), (0.42, 0.15, 0.11), 0.05, 0), ((0.70, 0.46, 2.40), (0.17, 0.085, 0.15), 0.04, 0)],
        vents=[], wing=dict(z=-2.16, y=1.70, half=0.64, chord=0.26, roof=True), stripe=None, lamps="bar", tail_lamp="strip", hatch=True),
    "car_brigand": dict(            # the seventies, with stripes on
        donor="car_emberline_gp", wheelbase=2.76, track=0.785, radius=0.35, length=4.78, width=1.90,
        top=[(-2.39, 0.95), (-1.9, 0.985), (-1.3, 0.96), (0.2, 0.92), (0.8, 0.915), (1.6, 0.895), (2.2, 0.865), (2.39, 0.84)],
        shoulder=[(-2.39, 0.94), (-1.9, 0.99), (-1.38, 1.015), (-0.7, 0.93), (0.2, 0.88), (0.9, 0.88), (1.38, 0.90), (2.1, 0.87), (2.39, 0.84)],
        half=[(-2.39, 0.85), (-1.9, 0.925), (-1.38, 0.955), (-0.6, 0.90), (0.2, 0.89), (1.38, 0.925), (2.1, 0.905), (2.39, 0.87)],
        roof=[(-2.2, 0.96), (-1.7, 1.09), (-1.15, 1.23), (-0.65, 1.295), (-0.2, 1.305), (0.1, 1.27), (0.42, 1.10), (0.76, 0.90)],
        cabin=[(-2.2, 0.60), (-1.3, 0.71), (-0.5, 0.765), (0.2, 0.765), (0.76, 0.70)],
        base=0.90, tumble=0.40, nose=0.05, tail=0.05, rake=-0.10, floor=0.17, tuck=0.075,
        cuts=[((0, 0.68, 2.40), (0.78, 0.10, 0.11), 0.03, 0), ((0, 0.36, 2.42), (0.45, 0.05, 0.10), 0.03, 0)],
        vents=[], wing=None, stripe="twin", lamps="round", tail_lamp="blocks", hatch=False, scoop=True, lip=True),
    "car_pip": dict(                # small, square and furious
        donor="car_vector_gp", wheelbase=2.42, track=0.725, radius=0.302, length=3.74, width=1.74,
        top=[(-1.87, 0.92), (-1.2, 0.935), (0.4, 0.925), (0.85, 0.905), (1.4, 0.86), (1.87, 0.79)],
        shoulder=[(-1.87, 0.91), (-1.21, 0.95), (0, 0.90), (0.8, 0.88), (1.21, 0.885), (1.87, 0.79)],
        half=[(-1.87, 0.78), (-1.5, 0.84), (-1.21, 0.88), (-0.6, 0.82), (0.5, 0.82), (1.21, 0.88), (1.6, 0.84), (1.87, 0.78)],
        roof=[(-1.86, 0.93), (-1.76, 1.12), (-1.58, 1.31), (-1.2, 1.38), (-0.4, 1.40), (0.05, 1.385), (0.36, 1.23), (0.76, 0.91)],
        cabin=[(-1.86, 0.69), (-1.0, 0.72), (0, 0.72), (0.76, 0.64)],
        base=0.90, tumble=0.27, nose=0.08, tail=0.05, rake=-0.02, floor=0.15, tuck=0.045,
        cuts=[((0, 0.62, 1.88), (0.62, 0.085, 0.09), 0.03, 0), ((0, 0.34, 1.88), (0.46, 0.07, 0.11), 0.03, 0)],
        vents=[], wing=dict(z=-1.70, y=1.385, half=0.55, chord=0.22, roof=True), stripe="thin", lamps="round", tail_lamp="blocks", hatch=True),
    "car_tempest": dict(            # a wedge: poster on the wall, 1986
        donor="car_northstar_gp", wheelbase=2.56, track=0.815, radius=0.345, length=4.36, width=2.0,
        top=[(-2.18, 0.90), (-1.7, 0.915), (-1.0, 0.90), (-0.2, 0.84), (0.5, 0.76), (1.1, 0.665), (1.7, 0.55), (2.18, 0.43)],
        shoulder=[(-2.18, 0.90), (-1.7, 0.935), (-1.28, 0.95), (-0.6, 0.86), (0.1, 0.785), (0.8, 0.79), (1.28, 0.815), (1.68, 0.71), (2.18, 0.46)],
        half=[(-2.18, 0.92), (-1.7, 0.98), (-1.28, 0.99), (-0.6, 0.90), (0.2, 0.86), (0.9, 0.915), (1.28, 0.965), (1.8, 0.93), (2.18, 0.87)],
        roof=[(-1.6, 0.89), (-1.1, 0.985), (-0.6, 1.065), (-0.25, 1.09), (0.05, 1.075), (0.5, 0.93), (1.05, 0.70)],
        cabin=[(-1.6, 0.54), (-0.8, 0.70), (-0.1, 0.745), (0.5, 0.72), (1.05, 0.63)],
        base=0.80, tumble=0.62, nose=0.13, tail=0.07, rake=0.30, floor=0.115, tuck=0.10,
        cuts=[((0.93, 0.60, -0.68), (0.16, 0.13, 0.36), 0.03, -0.45), ((0, 0.27, 2.2), (0.55, 0.05, 0.16), 0.03, 0)],
        vents=[(0.0, 1.45, 0.24, 0.10)], wing=dict(z=-1.93, y=1.23, half=0.86, chord=0.33), stripe=None, lamps="slits", tail_lamp="strip", hatch=False),
    "car_halcyon": dict(            # grand tourer: all bonnet and hips
        donor="car_apex_gp", wheelbase=2.80, track=0.81, radius=0.36, length=4.70, width=1.95,
        top=[(-2.35, 0.86), (-1.8, 0.93), (-1.2, 0.93), (0.1, 0.89), (0.7, 0.88), (1.4, 0.825), (1.95, 0.72), (2.35, 0.55)],
        shoulder=[(-2.35, 0.86), (-1.8, 0.955), (-1.40, 0.985), (-0.7, 0.89), (0.1, 0.835), (0.9, 0.85), (1.40, 0.885), (1.9, 0.775), (2.35, 0.57)],
        half=[(-2.35, 0.82), (-1.8, 0.945), (-1.40, 0.975), (-0.6, 0.895), (0.2, 0.875), (1.0, 0.92), (1.40, 0.955), (1.9, 0.915), (2.35, 0.80)],
        roof=[(-2.15, 0.88), (-1.6, 1.05), (-1.1, 1.185), (-0.65, 1.25), (-0.25, 1.26), (0.1, 1.205), (0.5, 1.02), (0.85, 0.84)],
        cabin=[(-2.15, 0.44), (-1.4, 0.64), (-0.6, 0.755), (0.1, 0.755), (0.5, 0.73), (0.85, 0.67)],
        base=0.86, tumble=0.48, nose=0.34, tail=0.17, rake=0.12, floor=0.13, tuck=0.075,
        cuts=[((0, 0.36, 2.34), (0.46, 0.10, 0.20), 0.07, 0), ((0.955, 0.60, 0.80), (0.05, 0.07, 0.10), 0.03, -0.5)],
        vents=[(0.36, 1.05, 0.08, 0.17)], wing=None, stripe=None, lamps="slant", tail_lamp="strip", hatch=False),
    "car_norden": dict(             # rally saloon, box arches and a scoop
        donor="car_vector_gp", wheelbase=2.58, track=0.80, radius=0.335, length=4.40, width=1.88,
        top=[(-2.20, 1.00), (-1.7, 1.02), (-1.2, 1.0), (0.4, 0.955), (0.95, 0.935), (1.6, 0.875), (2.0, 0.80), (2.20, 0.73)],
        shoulder=[(-2.20, 0.99), (-1.7, 1.02), (-1.29, 1.02), (-0.5, 0.94), (0.4, 0.91), (1.29, 0.925), (1.8, 0.85), (2.20, 0.74)],
        half=[(-2.20, 0.84), (-1.7, 0.94), (-1.29, 0.97), (-0.8, 0.885), (0.7, 0.885), (1.29, 0.965), (1.75, 0.93), (2.20, 0.84)],
        roof=[(-1.75, 1.00), (-1.4, 1.19), (-0.95, 1.38), (-0.4, 1.44), (0.05, 1.43), (0.42, 1.28), (0.95, 0.93)],
        cabin=[(-1.75, 0.66), (-0.9, 0.75), (0, 0.77), (0.95, 0.68)],
        base=0.94, tumble=0.36, nose=0.13, tail=0.07, rake=0.03, floor=0.17, tuck=0.05,
        cuts=[((0, 0.60, 2.21), (0.34, 0.08, 0.10), 0.03, 0), ((0, 0.36, 2.22), (0.58, 0.10, 0.12), 0.04, 0)],
        vents=[], wing=dict(z=-1.93, y=1.34, half=0.74, chord=0.24), stripe=None, lamps="box", tail_lamp="blocks", hatch=False, scoop=True),
}


def build(name, s):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    donor = {**cars.CARS}[s["donor"]]
    bpy.ops.import_scene.gltf(filepath=str(DONORS / f"{s['donor']}.glb"))
    root = next(o for o in bpy.data.objects if o.parent is None)
    pivots = [o for o in bpy.data.objects if o.name.startswith("WheelPivot_")]
    keep = {root, *pivots, *(o for o in bpy.data.objects if o.parent in pivots)}
    for o in [o for o in bpy.data.objects if o not in keep]:
        bpy.data.objects.remove(o)
    for o in pivots:                                            # the donor's wheels, sized and set for this car
        at = o.matrix_world.translation
        o.scale = o.scale * (s["radius"] / donor["radius"])
        world = Vector((s["track"] * (1 if at.x > 0 else -1), s["wheelbase"] / 2 * (1 if at.y > 0 else -1), s["radius"]))
        o.location = root.matrix_world.inverted() @ world
    root.name = f"Vehicle_{name}"
    field = cars.Body(s)
    sheet = cars.paint_sheet(name, s, field)
    for node in (cars.body_mesh("Body", s, field, sheet), cars.dress(name, s, field)):
        node.parent = root
        node.matrix_parent_inverse = root.matrix_world.inverted()
    OUT.mkdir(exist_ok=True)
    bpy.ops.export_scene.gltf(filepath=str(OUT / f"{name}.glb"), export_format="GLB", export_yup=True, export_apply=False)


def look(name, paint=(0.05, 0.16, 0.5)):
    """A quick picture with the paint sheet applied, front and rear three-quarter."""
    import math
    scene = bpy.context.scene
    for m in bpy.data.materials:
        if m.name.startswith("CarBody"):
            nt = m.node_tree
            tex, sep, mix = nt.nodes.new("ShaderNodeTexImage"), nt.nodes.new("ShaderNodeSeparateColor"), nt.nodes.new("ShaderNodeMix")
            tex.image = bpy.data.images.load(str(cars.SHEETS / f"{name}.png")); tex.image.colorspace_settings.name = "Non-Color"
            uv = nt.nodes.new("ShaderNodeUVMap"); uv.uv_map = "Sheet"
            mix.data_type = "RGBA"
            nt.links.new(uv.outputs[0], tex.inputs[0]); nt.links.new(tex.outputs[0], sep.inputs[0]); nt.links.new(sep.outputs[0], mix.inputs["Factor"])
            nt.links.new(sep.outputs[2], mix.inputs["A"]); mix.inputs["B"].default_value = (*paint, 1)
            b = nt.nodes["Principled BSDF"]; nt.links.new(mix.outputs["Result"], b.inputs["Base Color"]); b.inputs["Coat Weight"].default_value = 1
    world = bpy.data.worlds.new("w"); scene.world = world; world.use_nodes = True
    sky = world.node_tree.nodes.new("ShaderNodeTexEnvironment"); sky.image = bpy.data.images.load(str(HERE.parents[1] / "public/sky/day_1k.hdr")); world.node_tree.links.new(sky.outputs[0], world.node_tree.nodes["Background"].inputs[0])
    bpy.ops.mesh.primitive_plane_add(size=60); g = bpy.data.materials.new("g"); g.use_nodes = True; g.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (0.12, 0.12, 0.13, 1); bpy.context.object.data.materials.append(g)
    cam = bpy.data.objects.new("c", bpy.data.cameras.new("c")); scene.collection.objects.link(cam); scene.camera = cam; cam.data.lens = 50
    scene.render.engine = "CYCLES"; scene.cycles.samples = 14; scene.cycles.use_denoising = True; scene.render.resolution_x, scene.render.resolution_y = 560, 300
    Path("/tmp/cars").mkdir(exist_ok=True)
    for tag, at in (("f", (4.4, -6.0, 1.7)), ("r", (4.4, 6.0, 1.9))):
        cam.location = at; cam.rotation_euler = (Vector((0, 0, 0.55)) - Vector(at)).to_track_quat("-Z", "Y").to_euler()
        scene.render.filepath = f"/tmp/cars/{name}_{tag}.png"; bpy.ops.render.render(write_still=True)


if __name__ == "__main__":
    names = [a for a in sys.argv[1:] if a in MORE] or list(MORE)
    for each in names:
        build(each, MORE[each])
        if "--look" in sys.argv:
            look(each)

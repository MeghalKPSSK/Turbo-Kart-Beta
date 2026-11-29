"""Turn the scanned Poly Haven rocks, shrubs and grass into small game-ready props.

    /Applications/Blender.app/Contents/MacOS/Blender -b --python tools/blender/build_nature_props.py

Input:  assets/polyhaven/<scan>/ (fetched by tools/assets/fetch_polyhaven.py; all CC0)
Output: public/models/nature/prop_<name>.glb

Each scan is joined into one mesh, reduced to its triangle budget (foliage first loses whole
leaves, the rest grow to keep the plant as full), stood on its base at the origin, and its
textures shrunk. The game scatters thousands of copies along the scenic roads
(src/game/effects/roadDressing.js, scatterProps).
"""

from __future__ import annotations

import sys
from pathlib import Path

import bpy

TOOLS = Path(__file__).resolve().parent
if str(TOOLS) not in sys.path:
    sys.path.insert(0, str(TOOLS))

from build_city_assets import decimate, thin_and_enlarge, triangles  # noqa: E402

ROOT = Path(__file__).resolve().parents[2]
SOURCES = ROOT / "assets" / "polyhaven"
OUTPUT_DIR = ROOT / "public" / "models" / "nature"

# game name -> scan, kind, triangle budget, texture size, and for plants how much each kept leaf
# grows. Plants are leaf cards: merging triangles would shred them, so whole leaves are
# dropped instead and the ones kept are enlarged to keep the plant as full.
PROPS = {
    "rock_moss": ("rock_moss_set_01", "rock", 2400, 512, None),
    "rock_round": ("rock_09", "rock", 900, 512, None),
    "rock_slab": ("rock_07", "rock", 900, 512, None),
    "boulder_dry": ("namaqualand_boulder_03", "rock", 1400, 512, None),
    "stones": ("stone_01", "rock", 700, 512, None),
    "stump": ("tree_stump_01", "rock", 800, 512, None),
    "fern": ("fern_02", "plant", 6300, 512, 1.0),
    # shrub_02, shrub_04 and nettle_plant were tried and dropped: sparse, spindly plants that
    # do not read as bushes from the road.
}


def build(name, scan, kind, budget, texture, thinning):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=str(SOURCES / scan / f"{scan}.gltf"))
    meshes = [obj for obj in bpy.context.scene.objects if obj.type == "MESH"]
    bpy.ops.object.select_all(action="DESELECT")
    for obj in meshes:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = meshes[0]
    # Scans often hang from scaled or turned empties: bake those in before joining.
    bpy.ops.object.parent_clear(type="CLEAR_KEEP_TRANSFORM")
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    bpy.ops.object.join()
    prop = bpy.context.view_layer.objects.active
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    before = triangles(prop)
    if thinning:
        if before > budget:
            thin_and_enlarge(prop, budget / before, thinning, seed=7)
    else:
        decimate(prop, budget)
    # Stand it on its base, centred on the origin.
    xs = [v.co.x for v in prop.data.vertices]
    ys = [v.co.y for v in prop.data.vertices]
    zs = [v.co.z for v in prop.data.vertices]
    shift = ((min(xs) + max(xs)) / 2, (min(ys) + max(ys)) / 2, min(zs))
    for vertex in prop.data.vertices:
        vertex.co.x -= shift[0]
        vertex.co.y -= shift[1]
        vertex.co.z -= shift[2]
    for polygon in prop.data.polygons:
        polygon.use_smooth = True
    for image in bpy.data.images:
        if image.size[0] > texture:
            image.scale(texture, texture)
    for material in bpy.data.materials:
        material.name = f"Prop_{kind.capitalize()}"
        nodes = material.node_tree.nodes if material.use_nodes else []
        principled = next((n for n in nodes if n.type == "BSDF_PRINCIPLED"), None)
        if not principled:
            continue
        # Colour (and the leaf cut-outs) always; the normal map only on rocks, where it shows.
        drop = ["Roughness", "Metallic"] + (["Normal"] if kind == "plant" else [])
        for socket_name in drop:
            socket = principled.inputs.get(socket_name)
            for link in list(socket.links) if socket else []:
                material.node_tree.links.remove(link)
        principled.inputs["Roughness"].default_value = 0.9 if kind == "rock" else 0.75
        principled.inputs["Metallic"].default_value = 0.0
    prop.name = f"Prop_{name}"
    OUTPUT_DIR.mkdir(parents=True, exist_ok=True)
    path = OUTPUT_DIR / f"prop_{name}.glb"
    bpy.ops.export_scene.gltf(filepath=str(path), export_format="GLB", export_image_format="AUTO", use_selection=False)
    size = [round(max(c) - min(c), 2) for c in (xs, ys, zs)]
    print(f"prop {name}: {before:,} -> {triangles(prop):,} triangles, size {size} m, {path.stat().st_size:,} bytes")


def main():
    arguments = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    for name, entry in PROPS.items():
        if arguments and name not in arguments:
            continue
        build(name, *entry)


if __name__ == "__main__":
    main()

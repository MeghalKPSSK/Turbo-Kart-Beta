"""Drop the old jointed rider (the RiderRig node) from the bike models: the game now seats the
racer figure (build_racer_figure.py) on every bike. Plain GLB surgery, nothing else changes.

    python3 tools/blender/strip_old_riders.py        (safe to run again)
"""
import json
import struct
from pathlib import Path

MODELS = Path(__file__).resolve().parents[2] / "public" / "models" / "blender"


def strip(path):
    data = path.read_bytes()
    size = struct.unpack("<I", data[12:16])[0]
    doc = json.loads(data[20:20 + size])
    blob = data[28 + size:]
    drop = set()

    def gather(index):
        drop.add(index)
        for child in doc["nodes"][index].get("children", []):
            gather(child)

    for index, node in enumerate(doc["nodes"]):
        if node.get("name") == "RiderRig":
            gather(index)
    if not drop:
        return print(path.name, "already clean")
    keep = [i for i in range(len(doc["nodes"])) if i not in drop]
    renumber = lambda used: {old: new for new, old in enumerate(sorted(used))}
    nodes = renumber(keep)
    meshes = renumber({doc["nodes"][i]["mesh"] for i in keep if "mesh" in doc["nodes"][i]})
    out = []
    for i in keep:
        node = dict(doc["nodes"][i])
        if "mesh" in node:
            node["mesh"] = meshes[node["mesh"]]
        if "children" in node:
            node["children"] = [nodes[c] for c in node["children"] if c in nodes]
        out.append(node)
    doc["nodes"] = out
    for scene in doc["scenes"]:
        scene["nodes"] = [nodes[n] for n in scene["nodes"] if n in nodes]
    doc["meshes"] = [doc["meshes"][old] for old in sorted(meshes)]
    prims = [p for m in doc["meshes"] for p in m["primitives"]]
    accessors = renumber({a for p in prims for a in [*p["attributes"].values(), p["indices"]]})
    materials = renumber({p["material"] for p in prims if "material" in p})
    for p in prims:
        p["attributes"] = {k: accessors[v] for k, v in p["attributes"].items()}
        p["indices"] = accessors[p["indices"]]
        if "material" in p:
            p["material"] = materials[p["material"]]
    doc["accessors"] = [doc["accessors"][old] for old in sorted(accessors)]
    doc["materials"] = [doc["materials"][old] for old in sorted(materials)]
    views = renumber({a["bufferView"] for a in doc["accessors"]} | {i["bufferView"] for i in doc.get("images", []) if "bufferView" in i})
    packed, kept = b"", []
    for old in sorted(views):
        view = dict(doc["bufferViews"][old])
        start = view.get("byteOffset", 0)
        packed += b"\0" * (-len(packed) % 4)
        view["byteOffset"] = len(packed)
        packed += blob[start:start + view["byteLength"]]
        kept.append(view)
    doc["bufferViews"] = kept
    for item in [*doc["accessors"], *doc.get("images", [])]:
        if "bufferView" in item:
            item["bufferView"] = views[item["bufferView"]]
    packed += b"\0" * (-len(packed) % 4)
    doc["buffers"] = [{"byteLength": len(packed)}]
    text = json.dumps(doc, separators=(",", ":")).encode()
    text += b" " * (-len(text) % 4)
    path.write_bytes(struct.pack("<4sII", b"glTF", 2, 28 + len(text) + len(packed)) + struct.pack("<I4s", len(text), b"JSON") + text + struct.pack("<I4s", len(packed), b"BIN\0") + packed)
    print(f"{path.name}: {len(data) // 1024} -> {path.stat().st_size // 1024} KB")


if __name__ == "__main__":
    for model in sorted(MODELS.glob("bike_*.glb")):
        strip(model)

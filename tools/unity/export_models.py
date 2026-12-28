"""Writes the Blender-made models into the Unity game's own mesh files (Resources/Models/*.bytes).
A file is one JSON header line and then raw arrays, already in Unity's axes: +Z forward, +X right.
   python3 tools/unity/export_models.py"""
import bpy, json, sys, os, numpy as np
from pathlib import Path
ROOT = Path(__file__).resolve().parents[2]; OUT = ROOT / 'UnityGame/Assets/Game/Resources'
(OUT / 'Models').mkdir(parents=True, exist_ok=True); (OUT / 'Textures').mkdir(parents=True, exist_ok=True)
images = {}
def material(m):
    d = {'name': m.name.split('.')[0], 'color': [1, 1, 1, 1], 'metal': 0, 'rough': .6, 'map': '', 'cut': False}
    b = next((n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'), None) if m.node_tree else None
    if b:
        d['color'] = [round(x, 4) for x in b.inputs['Base Color'].default_value]; d['metal'] = round(b.inputs['Metallic'].default_value, 3); d['rough'] = round(b.inputs['Roughness'].default_value, 3)
        img = next((n.image for n in m.node_tree.nodes if n.type == 'TEX_IMAGE' and n.image and any(l.to_socket.name in ('Base Color', 'Color', 'A', 'B', 'Color1') or l.to_node == b for o in n.outputs if o.name == 'Color' for l in o.links)), None)
        if img:
            d['cut'] = bool(b.inputs['Alpha'].is_linked); key = img.name.split('.')[0].replace(' ', '_'); d['map'] = key; images[key] = img; d['color'] = [1, 1, 1, 1]
    return d
def export(src, name):
    images.clear(); bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.gltf(filepath=str(src))
    deps = bpy.context.evaluated_depsgraph_get(); parts, blob, mats = [], b'', []
    for o in bpy.data.objects:
        if o.type != 'MESH' or not o.data.materials or o.name.startswith('Icosphere'): continue
        wheel = o.parent.name if o.parent and o.parent.name.startswith('WheelPivot_') else ''
        pivot = np.array(o.parent.matrix_world.translation) if wheel else np.zeros(3)
        me = o.evaluated_get(deps).to_mesh(); me.calc_loop_triangles(); n = len(me.loops)
        vi = np.empty(n, np.int32); me.loops.foreach_get('vertex_index', vi); co = np.empty(len(me.vertices) * 3, np.float32); me.vertices.foreach_get('co', co)
        M = np.array(o.matrix_world); p = co.reshape(-1, 3)[vi] @ M[:3, :3].T + M[:3, 3] - pivot
        nr = np.empty(n * 3, np.float32); me.corner_normals.foreach_get('vector', nr); nr = nr.reshape(-1, 3) @ np.linalg.inv(M[:3, :3]); nr /= np.linalg.norm(nr, axis=1, keepdims=True) + 1e-9
        def uv(k):
            a = np.zeros(n * 2, np.float32)
            if len(me.uv_layers) > k: me.uv_layers[k].data.foreach_get('uv', a)
            return a.reshape(-1, 2)
        ax = lambda v: np.stack([-v[:, 0], v[:, 2], -v[:, 1]], 1)
        full = np.concatenate([ax(p), ax(nr), uv(0), uv(1)], 1).astype(np.float32)
        q, inv = np.unique(np.round(full, 4), axis=0, return_inverse=True); inv = inv.reshape(-1)
        tri = np.empty(len(me.loop_triangles) * 3, np.int32); me.loop_triangles.foreach_get('loops', tri); tri = inv[tri].reshape(-1, 3)
        mi = np.empty(len(me.loop_triangles), np.int32); me.loop_triangles.foreach_get('material_index', mi); subs = []; order = []
        for k in sorted(set(mi)):
            t = tri[mi == k]; m = material(o.data.materials[k]); 
            if m not in mats: mats.append(m)
            subs.append([mats.index(m), int(t.size)]); order.append(t.reshape(-1))
        ix = np.concatenate(order).astype(np.int32); parts.append({'name': o.name, 'wheel': wheel, 'pivot': [round(float(x), 4) for x in ax(pivot[None])[0]], 'verts': len(q), 'subs': [x for s in subs for x in s], 'indices': int(ix.size)})
        blob += q.astype('<f4').tobytes() + ix.astype('<i4').tobytes()
    for k, im in images.items():
        im.filepath_raw = str(OUT / 'Textures' / f'{k}.png'); im.file_format = 'PNG'
        if max(im.size) > 1024: s = 1024 / max(im.size); im.scale(int(im.size[0] * s), int(im.size[1] * s))
        im.save()
    (OUT / 'Models' / f'{name}.bytes').write_bytes((json.dumps({'parts': parts, 'materials': mats}) + '\n').encode() + blob)
    print(name, len(parts), sum(p['indices'] // 3 for p in parts), 'tris', [m['name'] + ('*' if m['map'] else '') for m in mats])
B, N, M = ROOT / 'public/models/blender', ROOT / 'public/models/nature', Path(__file__).parent / 'models'
if __name__ == '__main__':
    wanted = sys.argv[1:]
    for f in sorted(B.glob('car_*.glb')) + sorted(M.glob('*.glb')) + sorted(B.glob('traffic_*.glb')) + sorted(N.glob('tree_*.glb')):
        if not wanted or f.stem in wanted: export(f, f.stem)

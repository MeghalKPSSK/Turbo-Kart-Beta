"""Reads one plain .glb: positions, normals, texture places, triangles and its pictures."""
import json, struct, numpy as np, io; from PIL import Image; Image.MAX_IMAGE_PIXELS = None
def load(path, pictures=True):
    d = open(path, 'rb').read(); n = struct.unpack('<I', d[12:16])[0]; j = json.loads(d[20:20 + n]); b = d[28 + n:]
    def acc(i):
        a = j['accessors'][i]; v = j['bufferViews'][a['bufferView']]; t = {5126: '<f4', 5125: '<u4', 5123: '<u2'}[a['componentType']]; k = {'SCALAR': 1, 'VEC2': 2, 'VEC3': 3}[a['type']]; o = v.get('byteOffset', 0) + a.get('byteOffset', 0)
        return np.frombuffer(b, t, a['count'] * k, o).reshape(-1, k)
    p = j['meshes'][0]['primitives'][0]; A = p['attributes']; out = [acc(A['POSITION']).astype(float), acc(A['NORMAL']).astype(float), acc(A['TEXCOORD_0']).astype(float), acc(p['indices']).reshape(-1, 3).astype(np.int32)]
    def pic(t): i = j['images'][j['textures'][t['index']]['source']]; v = j['bufferViews'][i['bufferView']]; o = v.get('byteOffset', 0); return Image.open(io.BytesIO(b[o:o + v['byteLength']])).convert('RGB')
    if pictures: m = j['materials'][0]; q = m['pbrMetallicRoughness']; out += [pic(q['baseColorTexture']), pic(q['metallicRoughnessTexture']), pic(m['normalTexture'])]
    return out

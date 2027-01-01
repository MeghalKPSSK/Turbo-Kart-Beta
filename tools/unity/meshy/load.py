"""A Meshy body in the game's own axes (x right, y up, z forward, metres), perfectly symmetrical, and flat pictures of it to mark panels on."""
import bpy, numpy as np, math
def raw(path):
    bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.gltf(filepath=path); o = next(x for x in bpy.data.objects if x.type == 'MESH'); me = o.data; me.calc_loop_triangles()
    v = np.empty(len(me.vertices) * 3); me.vertices.foreach_get('co', v); v = v.reshape(-1, 3) @ np.array(o.matrix_world)[:3, :3].T; t = np.empty(len(me.loop_triangles) * 3, int); me.loop_triangles.foreach_get('vertices', t); return v, t.reshape(-1, 3)
def normals(v, t):
    f = np.cross(v[t[:, 1]] - v[t[:, 0]], v[t[:, 2]] - v[t[:, 0]]); n = np.zeros_like(v); [np.add.at(n, t[:, k], f) for k in range(3)]; return n / np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-12)
def split(v, n, t, d):
    """Cuts every triangle that d (signed distance per vertex) crosses; the same edge always gives the same point."""
    v, n, d = list(v), list(n), list(d); s = np.sign(np.round(np.array(d), 6)); S = s[t]; cross = (S.min(1) < 0) & (S.max(1) > 0); keep = [t[~cross]]; seen = {}; out = []
    def at(a, b):
        k = (min(a, b), max(a, b))
        if k not in seen:
            a, b = k; q = d[a] / (d[a] - d[b]); v.append(v[a] + (v[b] - v[a]) * q); m = n[a] + (n[b] - n[a]) * q; n.append(m / max(np.linalg.norm(m), 1e-9)); d.append(0.); seen[k] = len(v) - 1
        return seen[k]
    for tri in t[cross]:
        for r in range(3):
            a, b, c = np.roll(tri, -r); sa, sb, sc = s[a], s[b], s[c]
            if sa == 0 and sb * sc < 0: m = at(b, c); out += [(a, b, m), (a, m, c)]; break
            if sa != 0 and sb != sa and sc != sa and sb == sc: p, q = at(a, b), at(a, c); out += [(a, p, q), (p, b, c), (p, c, q)]; break
    return np.array(v), np.array(n), np.concatenate(keep + ([np.array(out)] if out else [])), np.array(d)
def symmetric(path, length, nose=-1):
    v, t = raw(path); k = length / (v[:, 0].max() - v[:, 0].min()); v = (v - (v.max(0) + v.min(0)) / 2) * k; v = np.stack([v[:, 1] * -nose * -1, v[:, 2], v[:, 0] * nose], 1); f = np.cross(v[t[:, 1]] - v[t[:, 0]], v[t[:, 2]] - v[t[:, 0]]); vol = (f * v[t[:, 0]]).sum()
    if vol < 0: t = t[:, ::-1]
    v[:, 1] -= v[:, 1].min(); return v, t
def half(v, t, side=1):
    n = normals(v, t); v, n, t, d = split(v, n, t, v[:, 0] * side); k = d[t].sum(1) > 0; t = t[k]; u, i = np.unique(t, return_inverse=True); v, n = v[u], n[u]; t = i.reshape(-1, 3)
    if side < 0: v, n, t = v * (-1, 1, 1), n * (-1, 1, 1), t[:, ::-1]
    v[np.abs(v[:, 0]) < 1e-5, 0] = 0; return v, n, t
def picture(v, t, path, view, scale=420, n=None, colour=None, grid=.1, size=None):
    """view: side (from +x), top, front, rear. Flat, lit from the camera, with a grid in metres."""
    from PIL import Image, ImageDraw
    A = dict(side=(2, 1, 0, 1), left=(2, 1, 0, -1), top=(2, 0, 1, 1), bottom=(2, 0, 1, -1), front=(0, 1, 2, 1), rear=(0, 1, 2, -1))[view]; a, b, c, sg = A; P = v[:, [a, b]].copy(); z = v[:, c] * sg; n = normals(v, t) if n is None else n
    lo = P.min(0) - .08; hi = P.max(0) + .08; W, H = ((hi - lo) * scale).astype(int) + 1; q = (P - lo) * scale; im = np.full((H, W, 3), 60.); zb = np.full((H, W), -1e9); tri = q[t]; tz = z[t]
    nn = n * (1, 1, 1); L = np.zeros(3); L[c] = sg; lit = np.clip(nn @ L, 0, 1); e = np.zeros(3); e[b] = .6; e[a] = .5; e[c] = sg * .6; e /= np.linalg.norm(e); sh = 40 + 120 * lit ** 1.5 + 90 * np.clip(nn @ e, 0, 1) ** 8; ts = sh[t]
    lo_ = np.floor(tri.min(1)).astype(int); hi_ = np.ceil(tri.max(1)).astype(int)
    for i in range(len(t)):
        x0, y0 = lo_[i]; x1, y1 = hi_[i]; p = tri[i]; den = (p[1, 1] - p[2, 1]) * (p[0, 0] - p[2, 0]) + (p[2, 0] - p[1, 0]) * (p[0, 1] - p[2, 1])
        if abs(den) < 1e-9: continue
        X, Y = np.meshgrid(np.arange(max(x0, 0), min(x1, W - 1) + 1), np.arange(max(y0, 0), min(y1, H - 1) + 1)); w0 = ((p[1, 1] - p[2, 1]) * (X - p[2, 0]) + (p[2, 0] - p[1, 0]) * (Y - p[2, 1])) / den; w1 = ((p[2, 1] - p[0, 1]) * (X - p[2, 0]) + (p[0, 0] - p[2, 0]) * (Y - p[2, 1])) / den; w2 = 1 - w0 - w1; k = (w0 >= -1e-4) & (w1 >= -1e-4) & (w2 >= -1e-4)
        if not k.any(): continue
        zz = w0 * tz[i, 0] + w1 * tz[i, 1] + w2 * tz[i, 2]; xx, yy = X[k], Y[k]; zk = zz[k]; g = zk > zb[yy, xx]; xx, yy = xx[g], yy[g]; zb[yy, xx] = zk[g]; s = (w0[k] * ts[i, 0] + w1[k] * ts[i, 1] + w2[k] * ts[i, 2])[g]; im[yy, xx] = s[:, None] * (1 if colour is None else colour[i])
    o = Image.fromarray(np.clip(im[::-1], 0, 255).astype(np.uint8)); d = ImageDraw.Draw(o)
    for g in np.arange(math.ceil(lo[0] / grid), hi[0] / grid): x = (g * grid - lo[0]) * scale; d.line([(x, 0), (x, H)], fill=(255, 210, 0) if round(g) % 5 == 0 else (90, 130, 170), width=1); d.text((x + 2, 1), f'{g * grid:.1f}', fill=(255, 255, 0))
    for g in np.arange(math.ceil(lo[1] / grid), hi[1] / grid): y = H - (g * grid - lo[1]) * scale; d.line([(0, y), (W, y)], fill=(255, 210, 0) if round(g) % 5 == 0 else (90, 130, 170), width=1); d.text((2, y - 11), f'{g * grid:.1f}', fill=(255, 255, 0))
    o.save(path); return o
def crisp(v, t, rounds=14, sharp=.28, steps=12, pin=None):
    """Flattens panels and pulls the creases between them tight: each face leans towards the neighbours that already face its way, then corners follow."""
    from scipy.sparse import csr_matrix, coo_matrix
    F = len(t); e = np.sort(np.concatenate([t[:, [0, 1]], t[:, [1, 2]], t[:, [2, 0]]]), 1); own = np.tile(np.arange(F), 3); inc = csr_matrix((np.ones(3 * F), (np.repeat(np.arange(F), 3), t.ravel())), (F, len(v))); near = (inc @ inc.T).tocoo(); i, j = near.row, near.col; k = i != j; i, j = i[k], j[k]
    def faces(v): f = np.cross(v[t[:, 1]] - v[t[:, 0]], v[t[:, 2]] - v[t[:, 0]]); a = np.linalg.norm(f, axis=1); return f / np.maximum(a, 1e-14)[:, None], a
    for _ in range(2):
        n, a = faces(v); c = v[t].mean(1); d = np.linalg.norm(c[i] - c[j], axis=1); sc = d.mean(); wd = np.exp(-d * d / (2 * sc * sc)) * a[j]
        for _ in range(rounds): w = wd * np.exp(-((n[i] - n[j]) ** 2).sum(1) / (2 * sharp * sharp)); m = np.stack([np.bincount(i, w * n[j, q], F) for q in range(3)], 1) + n * a[:, None] * .5; n = m / np.maximum(np.linalg.norm(m, axis=1, keepdims=True), 1e-14)
        deg = np.maximum(np.bincount(t.ravel(), minlength=len(v)), 1)
        for _ in range(steps):
            c = v[t].mean(1); g = np.zeros_like(v)
            for q in range(3): h = ((c - v[t[:, q]]) * n).sum(1)[:, None] * n; g += np.stack([np.bincount(t[:, q], h[:, r], len(v)) for r in range(3)], 1)
            g /= deg[:, None]
            if pin is not None: g[pin, 0] = 0
            v = v + g
    return v
def corners(v, t, angle=24):
    """Shading with real edges: a corner is shared only by faces that lean less than `angle` apart. Returns unwelded corners v, n, t."""
    f = np.cross(v[t[:, 1]] - v[t[:, 0]], v[t[:, 2]] - v[t[:, 0]]); a = np.linalg.norm(f, axis=1); u = f / np.maximum(a, 1e-14)[:, None]; from scipy.sparse import csr_matrix; F = len(t); rows = np.arange(3 * F); inc = csr_matrix((np.ones(3 * F), (t.ravel(), np.repeat(np.arange(F), 3))), (len(v), F)); M = inc[t.ravel()].tocoo(); own = M.row // 3; ok = (u[own] * u[M.col]).sum(1) > math.cos(math.radians(angle)); w = a[M.col] * ok; n = np.stack([np.bincount(M.row, w * u[M.col, q], 3 * F) for q in range(3)], 1); n /= np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-14)
    key = np.round(np.concatenate([t.ravel()[:, None], n * 200], 1)).astype(np.int64); _, first, inv = np.unique(key, axis=0, return_index=True, return_inverse=True); return v[t.ravel()[first]], n[first], inv.reshape(-1, 3)

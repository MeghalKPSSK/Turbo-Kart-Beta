"""Meshy's own texture, carried over to the light, panelled body: one sheet that says where there is paint, second colour, glass, dark trim and light."""
import bpy, numpy as np, xatlas, wrap; from scipy import ndimage as N; from scipy.spatial import cKDTree; from PIL import Image
V = np.array
def source(path, length):
    """The textured body (right half) in the game's axes: corners, triangles, a texture place per triangle corner, the picture."""
    bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.gltf(filepath=str(path)); o = next(x for x in bpy.data.objects if x.type == 'MESH'); me = o.data; me.calc_loop_triangles(); v = np.empty(len(me.vertices) * 3); me.vertices.foreach_get('co', v); v = v.reshape(-1, 3) @ V(o.matrix_world)[:3, :3].T
    t = np.empty(len(me.loop_triangles) * 3, int); me.loop_triangles.foreach_get('vertices', t); l = np.empty(len(t), int); me.loop_triangles.foreach_get('loops', l); uv = np.empty(len(me.loops) * 2); me.uv_layers[0].data.foreach_get('uv', uv); uv = uv.reshape(-1, 2)[l].reshape(-1, 3, 2); t = t.reshape(-1, 3); im = bpy.data.images[0]; W, H = im.size; a = np.empty(W * H * 4, np.float32); im.pixels.foreach_get(a); a = a.reshape(H, W, 4)[..., :3].mean(2)
    k = length / np.ptp(v[:, 0]); v = (v - (v.max(0) + v.min(0)) / 2) * k; v = np.stack([-v[:, 1], v[:, 2], -v[:, 0]], 1); f = np.cross(v[t[:, 1]] - v[t[:, 0]], v[t[:, 2]] - v[t[:, 0]])
    if (f * v[t[:, 0]]).sum() < 0: t, uv = t[:, ::-1], uv[:, ::-1]
    v[:, 1] -= v[:, 1].min(); keep = v[t][:, :, 0].max(1) > -.01; return v, t[keep], uv[keep], a
def unwrap(s, px, pad=5):
    """Lays the panels flat. Every corner of s gets its own place on the sheet (s.uv)."""
    key = np.c_[np.round(s.v * 2e5).astype(np.int64)]; _, first, inv = np.unique(key, axis=0, return_index=True, return_inverse=True); t = inv.ravel()[s.t]; good = (t[:, 0] != t[:, 1]) & (t[:, 1] != t[:, 2]) & (t[:, 0] != t[:, 2]); s.t, s.part, s.mat, t = s.t[good], s.part[good], s.mat[good], t[good]; out, place, at = [], None, 0
    a = xatlas.Atlas()
    for p in np.unique(s.part): q = t[s.part == p]; u, i = np.unique(q, return_inverse=True); a.add_mesh(s.v[first][u].astype(np.float32), i.reshape(-1, 3).astype(np.uint32))
    co = xatlas.ChartOptions(); co.max_iterations = 2; co.normal_deviation_weight = 1.2; co.max_cost = 4.0; po = xatlas.PackOptions(); po.resolution = px; po.padding = pad; po.bilinear = True; po.bruteForce = False; a.generate(co, po); print('  sheet', a.width, a.height, 'charts', a.chart_count, 'fill %.2f' % (a.utilization if np.isscalar(a.utilization) else a.utilization[0]))
    uv = np.zeros((len(s.t), 3, 2))
    for m, p in enumerate(np.unique(s.part)): vm, ix, q = a[m]; uv[s.part == p] = q[ix]
    sc = max(a.width, a.height) / px; uv = uv / sc if uv.max() <= 1.0001 and sc < 1 else uv
    k = np.c_[s.t.ravel(), np.round(uv.reshape(-1, 2) * 65536)].astype(np.int64); _, first, inv = np.unique(k, axis=0, return_index=True, return_inverse=True); own = s.t.ravel()[first]; s.uv = uv.reshape(-1, 2)[first]; s.v, s.n = s.v[own], s.n[own]; s.t = inv.reshape(-1, 3)
def spots(s, px):
    """For every texel in use: where it lies on the body, which way that faces, and its triangle."""
    P = s.uv[s.t] * px - .5; tri = np.full((px, px), -1, np.int32); ba = np.zeros((px, px, 2), np.float32); lo = np.maximum(np.floor(P.min(1)).astype(int) , 0); hi = np.minimum(np.ceil(P.max(1)).astype(int), px - 1)
    for i in range(len(P)):
        p = P[i]; d = (p[1, 1] - p[2, 1]) * (p[0, 0] - p[2, 0]) + (p[2, 0] - p[1, 0]) * (p[0, 1] - p[2, 1])
        if abs(d) < 1e-9: continue
        x, y = np.meshgrid(np.arange(lo[i, 0], hi[i, 0] + 1), np.arange(lo[i, 1], hi[i, 1] + 1)); a = ((p[1, 1] - p[2, 1]) * (x - p[2, 0]) + (p[2, 0] - p[1, 0]) * (y - p[2, 1])) / d; b = ((p[2, 1] - p[0, 1]) * (x - p[2, 0]) + (p[0, 0] - p[2, 0]) * (y - p[2, 1])) / d; k = (a >= -.02) & (b >= -.02) & (a + b <= 1.02); tri[y[k], x[k]] = i; ba[y[k], x[k], 0] = a[k]; ba[y[k], x[k], 1] = b[k]
    y, x = np.nonzero(tri >= 0); i = tri[y, x]; a, b = ba[y, x].T; w = np.stack([a, b, 1 - a - b], 1)[..., None]; q = s.t[i]; return y, x, i, (s.v[q] * w).sum(1), wrap.unit((s.n[q] * w).sum(1))
def grey(pos, nor, src):
    """Meshy's brightness at those spots."""
    v, t, uv, pic = src; fv, ft, own = v, t, np.arange(len(t)); n = np.zeros_like(v)
    for _ in range(10):
        if np.linalg.norm(fv[ft] - fv[np.roll(ft, 1, 1)], axis=2).max() <= .012: break
        fv, n, ft, o = wrap.refine(fv, n, ft, None, .012); own = own[o]
    c, f = fv[ft].mean(1), wrap.faces(fv, ft); tree = cKDTree(c); d, j = tree.query(pos, k=6, workers=-1); sc = d + .03 * np.clip(.7 - (f[j] * nor[:, None]).sum(2), 0, 2); j = own[j[np.arange(len(j)), sc.argmin(1)]]; A, B, C = (v[t[j, k]] for k in range(3)); e0, e1, e2 = B - A, C - A, pos - A; d00, d01, d11, d20, d21 = (e0 * e0).sum(1), (e0 * e1).sum(1), (e1 * e1).sum(1), (e2 * e0).sum(1), (e2 * e1).sum(1); de = np.maximum(d00 * d11 - d01 * d01, 1e-16); b = np.clip((d11 * d20 - d01 * d21) / de, 0, 1); g = np.clip((d00 * d21 - d01 * d20) / de, 0, 1); k = np.maximum(b + g, 1); b, g = b / k, g / k
    q = uv[j, 0] * (1 - b - g)[:, None] + uv[j, 1] * b[:, None] + uv[j, 2] * g[:, None]; H, W = pic.shape; return N.map_coordinates(pic, [q[:, 1] * H - .5, q[:, 0] * W - .5], order=1, mode='nearest')
def spread(hv, ht, lab, K, far):
    """How much of each material lies within about `far` metres of every corner."""
    return wrap.fields(hv, ht, lab, K, soft=far)
def sheet(s, src, hv, ht, lab, kinds, px, path, glow, lo=.52, hi=.70, line=None, low=0., drawn=None, shape=None):
    """kinds: per triangle, None or a fixed material name. Writes the sheet and its glow."""
    unwrap(s, px); y, x, i, pos, nor = spots(s, px); g = grey(pos, nor, src); c, f = hv[ht].mean(1), wrap.faces(hv, ht); d, j = cKDTree(c).query(pos, k=5, workers=-1); sc = d + .03 * np.clip(.6 - (f[j] * nor[:, None]).sum(2), 0, 2); near = j[np.arange(len(j)), sc.argmin(1)]; X = spread(hv, ht, lab, 6, .030)[ht].mean(1)[near]; S = spread(hv, ht, lab, 6, .008)[ht].mean(1)[near]
    # what the texture itself says, kept only where it forms a solid shape: no hairlines, no highlights along dark edges
    fg = grey(c, f, src); F2 = lambda m, r: wrap.fields(hv, ht, m.astype(int), 2, soft=r)[:, 1]; face = lambda q: q[ht].mean(1); bright = fg > (lo + hi) / 2; wide = face(F2(bright, .010)) > .86; solid = face(F2(~bright, .006)) > .80; reachP, reachD = face(F2(wide, .022))[near], face(F2(solid, .013))[near]
    step = np.clip((g - lo) / (hi - lo), 0, 1); okP = np.clip((reachP - .04) / .05, 0, 1); okD = np.clip((reachD - .04) / .05, 0, 1); paint = np.maximum(step, 1 - okD) * okP; two = (S[:, 1] > .5) & (g < .68) & (g > .30); paint = np.where(two, 1, paint); glass = (S[:, 3] > .40) * (1 - paint)
    paint = paint * np.maximum(np.clip((X[:, 0] + X[:, 1] - .01) / .03, 0, 1), np.clip((reachP - .45) / .2, 0, 1)); led = np.clip((S[:, 4] - .40) / .2, 0, 1); tail = np.clip((S[:, 5] - .40) / .2, 0, 1)
    for a, k, lo_ in ((led, 4, .44), (tail, 5, .36)):   # the drawn strip inside that patch, where the texture shows one
        near_ = np.clip((X[:, k] - .05) / .05, 0, 1) * (reachP < .5); b = near_ * np.clip((g - lo_) / .10, 0, 1)
        if b.sum() > .30 * a.sum() and a.sum() > 0: a[:] = b
    size = pos[:, 1] / hv[:, 1].max(); tail *= (size > .34); led *= (reachP < .5) * (size > low); tail *= (reachP < .5)
    if drawn:   # lamps given as exact outlines (view, outline in metres, 4 head or 5 tail) instead of read from the texture
        from shapely import points, distance, contains_xy; from shapely.geometry import Polygon; ends = np.abs(pos[:, 2]) > hv[:, 2].max() * .74; led, tail = np.zeros(len(pos)), np.zeros(len(pos))
        for view, out, k in drawn:
            o = Polygon(out); q = np.abs(pos[:, 0]), pos[:, 1]; on = ends & (pos[:, 2] * (1 if view == 'front' else -1) > 0) & (nor[:, 2] * (1 if view == 'front' else -1) > .1); e = distance(o.exterior, points(*q)) * np.where(contains_xy(o, *q), 1, -1); a = led if k == 4 else tail; a[:] = np.maximum(a, on * np.clip(.5 + e / .004, 0, 1)); rim = on & (e > -.012) & (e < .002); paint[rim] = 0; glass[rim] = 0
    lamp = np.maximum(led, tail); paint = paint * (1 - lamp); glass = glass * (1 - lamp); dark = np.clip(g * .45, .05, .42); R = paint; G = glass; B = np.where(two, paint, 0) * 1. + (1 - paint) * (1 - glass) * dark; B = B * (1 - lamp) + led * .92 + tail * .47; gr, gg = tail, led
    for nm, (r_, g_, b_, t_, l_) in dict(gap=(0, 0, .05, 0, 0), trim=(0, 0, .20, 0, 0), mirror=(0, 1, 0, 0, 0)).items():
        m = kinds(nm)[i]; R[m], G[m], B[m], gr[m], gg[m] = r_, g_, b_, t_, l_
    if line is not None: m = line(pos, nor) & (R > .5); B[m] = 1
    im, gl = np.zeros((px, px, 3)), np.zeros((px, px, 3)); use = np.zeros((px, px), bool); use[y, x] = True; im[y, x] = np.stack([R, G, B], 1); gl[y, x] = np.stack([gr, gg, 0 * gg], 1); k = N.distance_transform_edt(~use, return_distances=False, return_indices=True); im, gl = im[tuple(k)], gl[tuple(k)]; 
    if shape is not None:   # which way the full model faces at every spot
        import smooth; nn = wrap.unit(smooth.sample(pos, nor, *shape, None)); sh = np.zeros((px, px, 3)); sh[y, x] = nn; sh = sh[tuple(k)] * .5 + .5; Image.fromarray((np.clip(sh[::-1], 0, 1) * 255).round().astype(np.uint8)).save(str(path).replace('.png', '_shape.png'), optimize=True)
    [Image.fromarray((np.clip(a[::-1], 0, 1) * 255).astype(np.uint8)).save(p, optimize=True) for a, p in ((im, path), (gl, glow))]; return s

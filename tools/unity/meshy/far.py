"""The same car for when it is a speck up the road: Meshy's one-piece shape, lightly cut down, with a small copy of the finished paintwork.   python3 far.py [car ...]"""
import sys; from car import *; import skin, wrap; from fleet import CARS; from PIL import Image; from scipy import ndimage as N
def make(id_, px=512, tris=3200):
    C = CARS[id_]; _, parts = old(id_); _, kit = old('kit_' + id_); V_, T_, U_, at, wh = [], [], [], 0, []
    for l, want in ((parts, lambda n: n != 'Frame'), (kit, lambda n: n in ('front_stock', 'rear_stock', 'skirt_stock', 'hood_', 'wing_stock'))):
        for nm, w, pv, ps in l:
            if not want(nm): continue
            for m, v, n, t, uv, sh in ps:
                if w: wh.append((m['name'], v, n, t, pv)); continue
                if m['name'] != 'CarBody': continue
                u, i = np.unique(t, return_inverse=True); V_.append(v[u] + pv); T_.append(i.reshape(-1, 3) + at); U_.append(uv[u]); at += len(u)
    fv, ft, fu = cat(V_), cat(T_), cat(U_); k = fv[ft][:, :, 0].max(1) > -.01; ft = ft[k]; sheet_, glow = (np.asarray(Image.open(RES / f'Textures/{id_}{x}.png')).astype(np.float32)[::-1] / 255 for x in ('', '_glow'))
    hv, ht = symmetric(str(HERE / f"models/{C['sheet']}.glb"), C['length']); hv, _, ht = half(hv, ht, 1); hv[:, 1] -= hv[:, 1].min(); up = V([0, fv[:, 1].min(), (fv[:, 2].max() + fv[:, 2].min()) / 2 - (hv[:, 2].max() + hv[:, 2].min()) / 2]); v, t = thin(hv, ht, tris); v[np.abs(v[:, 0]) < 3e-3, 0] = 0; cv, cn, ct = corners(hv, ht, 30); v, n, t = corners(v, t, 50); n = borrow(v, n, cv, cn, cKDTree(cv)); s = Skin(v + up, n, t); skin.unwrap(s, px, 3); y, x, i, pos, nor = skin.spots(s, px)
    # one look-up, five channels
    out = np.zeros((px, px, 5)); use = np.zeros((px, px), bool); use[y, x] = True; uvt = fu[ft]
    for c in range(5): out[y, x, c] = skin.grey(pos, nor, (fv, ft, uvt, sheet_[..., c] if c < 3 else glow[..., c - 3]))
    q = N.distance_transform_edt(~use, return_distances=False, return_indices=True); out = out[tuple(q)][::-1]; im = lambda a, nm: Image.fromarray((np.clip(a, 0, 1) * 255).astype(np.uint8)).save(RES / f'Textures/far_{id_}{nm}.png', optimize=True); im(out[..., :3], ''); im(np.dstack([out[..., 3:], 0 * out[..., :1]]), '_glow')
    b = Book(); COL['CarBody'] = ((.8, .8, .8), .4, .3); a = (s.v, s.n, s.t, s.uv, np.ones(len(s.v))); m = mirror(s.v, s.n, s.t); d = {'CarBody': tuple(cat([p, r + (len(s.v) if j == 2 else 0)]) for j, (p, r) in enumerate(zip(a, (*m, s.uv, np.ones(len(s.v))))))}
    # a wheel is a tyre and a bright disc
    for nm, pv in sorted({(0, tuple(p)) for _, _, _, _, p in wh}):
        q = cat([v_[np.unique(t_)] for _, v_, _, t_, p in wh if tuple(p) == pv]); R = np.abs(q[:, 1]).max(); sg = np.sign(pv[0]); o = (q[:, 0] * sg).max(); c = V(pv)
        for key, p in (('Trim_Black', rod(c + V([sg * (o - .26), 0, 0]), c + V([sg * (o - .012), 0, 0]), R, 18)), ('Kit_Steel', rod(c + V([sg * (o - .05), 0, 0]), c + V([sg * (o - .004), 0, 0]), R * .70, 14))): p = (*p, np.zeros((len(p[0]), 2)), np.ones(len(p[0]))); d[key] = p if key not in d else tuple(cat([x_, y_ + (len(d[key][0]) if j == 2 else 0)]) for j, (x_, y_) in enumerate(zip(d[key], p)))
    b.add('Far', d); b.mats[b.mat('CarBody')]['map'] = 'cut'; b.save('far_' + id_)
if __name__ == '__main__': [make(x) for x in (sys.argv[1:] or CARS)]

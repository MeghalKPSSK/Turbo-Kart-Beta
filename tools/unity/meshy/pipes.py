"""Exhausts made to measure: every set sits in a carbon surround that is let into that car's own rear panel."""
import numpy as np; from load import corners; V = np.array
def lathe(prof, c, n=30, cut=0.):
    """prof: (radius, how far in front of the lip). Turned round the car's length axis at c = (x, y, z of the lip). cut: slants the lip."""
    a = np.arange(n) * 2 * np.pi / n; P = []
    for r, d in prof: y = np.sin(a) * r; P.append(np.stack([c[0] + np.cos(a) * r, c[1] + y, c[2] + d + cut * (y / max(p[0] for p in prof) + 1) * .5 * np.exp(-d / .03)], 1))
    v = np.concatenate(P); t = []
    for k in range(len(prof) - 1):
        for i in range(n): j = (i + 1) % n; A, B, C_, D = k * n + i, k * n + j, (k + 1) * n + j, (k + 1) * n + i; t += [(A, B, C_), (A, C_, D)]
    t = V(t); f = np.linalg.norm(np.cross(v[t[:, 1]] - v[t[:, 0]], v[t[:, 2]] - v[t[:, 0]]), axis=1) > 1e-9; return corners(v, t[f], 40)
def tip(c, r, cut=0., long_=.17):
    """A rolled-lip pipe: bright shell, dark throat."""
    shell = [(r * .90, long_), (r * .97, .07), (r, .02), (r, .004), (r * .985, 0), (r * .95, -.002), (r * .91, .001), (r * .88, .008), (r * .84, .05), (r * .80, .10)]; return lathe(shell, c, cut=cut), lathe([(r * .80, .095), (r * .45, .10), (1e-4, .10)], c, cut=cut)
def plate(x0, x1, y0, y1, z, deep, r=.03, n=7):
    """A rounded surround with a softened edge, facing back."""
    r = min(r, (x1 - x0) / 2 - .002, (y1 - y0) / 2 - .002); ring = [(x + np.cos(a) * r, y + np.sin(a) * r) for x, y, s in ((x1 - r, y1 - r, 0), (x0 + r, y1 - r, 1), (x0 + r, y0 + r, 2), (x1 - r, y0 + r, 3)) for a in np.linspace(s, s + 1, n) * np.pi / 2]; q = V(ring); m = q.mean(0); N = len(q); lay = [(1, z + deep), (1, z + .006), ('b', z)]; v = []
    for k, zz in lay: p = q if k == 1 else m + (q - m) * (1 - .012 / np.maximum(np.linalg.norm(q - m, axis=1, keepdims=True), 1e-6)); v.append(np.c_[p, np.full(N, zz)])
    v = np.concatenate(v + [np.r_[m, z][None]]); t = [x for k in range(2) for i in range(N) for x in ((k * N + i, k * N + (i + 1) % N, (k + 1) * N + (i + 1) % N), (k * N + i, (k + 1) * N + (i + 1) % N, (k + 1) * N + i))] + [(2 * N + i, 2 * N + (i + 1) % N, 3 * N) for i in range(N)]; return corners(v, V(t), 30)
def outward(p, mid):
    v, n, t = p; f = np.cross(v[t[:, 1]] - v[t[:, 0]], v[t[:, 2]] - v[t[:, 0]]); return (v, n, t) if ((f * (v[t].mean(1) - mid)).sum() > 0) else (v, -n, t[:, ::-1])
def sets(rear, lift, fore, H, sill, arch, want=None):
    """rear: the wrap.View of the tail. Returns {kit name: {material: (v, n, t)}} and the height used."""
    import wrap; cell = wrap.CELL
    def tail(x0, x1, y0, y1, q=.12):   # how far back the body reaches in that window
        i0, i1 = [int((max(a, 0) + wrap.PAD) / cell) for a in (x0, x1)]; j0, j1 = [int((a + wrap.PAD) / cell) for a in (y0, y1)]; z = rear.z[i0:i1 + 1, j0:j1 + 1]; z = z[z > -50]; return -float(np.quantile(z, 1 - q)) if len(z) else None
    def dark(x, y): a, b = np.meshgrid(np.linspace(x - .09, x + .09, 9), np.linspace(y - .06, y + .06, 7)); k, _ = rear.read(np.c_[a.ravel(), b.ravel(), np.zeros(a.size)]); return (k == 2).mean()
    if want is None: ys = np.arange(.13, .36, .01) * H; want = float(ys[np.argmax([dark(.42, y) + .5 * dark(.30, y) + .3 * dark(.08, y) - 1.2 * abs(y / H - .20) for y in ys])])
    from car import join; out = {}; y = want
    def group(xs, r, cut=0., burnt=False, mx=.038, my=.030):
        shells, throats, pl = [], [], []
        for sgn in ((1, -1) if min(xs) > .02 or len(xs) == 2 and xs[0] > 0 else (1,)):
            lo, hi = min(xs) - r - mx, max(xs) + r + mx
            if min(xs) - r - mx < .02: lo = None
            z = tail(0 if lo is None else lo, hi, y - r - my, y + r + my); zz = z + fore
            if lo is None and sgn > 0: pl.append(outward(plate(-hi, hi, y + lift - r - my, y + lift + r + my, zz - .006, .09), V([0, y + lift, zz + .04])))
            elif lo is not None: a, b = sorted((sgn * lo, sgn * hi)); pl.append(outward(plate(a, b, y + lift - r - my, y + lift + r + my, zz - .006, .09), V([(a + b) / 2, y + lift, zz + .04])))
            for x in xs: s, d = tip((sgn * x, y + lift, zz - .056), r, cut); shells.append(s); throats.append(d)
        fix = lambda l: join([(v, n, t) if (n * (v - V([v[:, 0].mean(), v[:, 1].mean(), 0])) * (1, 1, 0)).sum() > 0 else (v, -n, t[:, ::-1]) for v, n, t in l]); th = join([(v, n, t) if n[:, 2].mean() < 0 else (v, -n, t[:, ::-1]) for v, n, t in throats]); return {'Kit_Burnt' if burnt else 'Kit_Steel': fix(shells), 'Trim_Black': th, 'Kit_Carbon': join(pl)}
    out['exh_single'] = group([.42], .078); out['exh_quad'] = group([.345, .495], .046); out['exh_centre'] = group([.076], .052, mx=.045); out['exh_titan'] = group([.42], .064, cut=.030, burnt=True)
    x, y0, z0, z1 = sill; sh, th = [], []
    for sgn in (1, -1):
        for dy in (.0, .062): s, d = tip((sgn * (x + .022), y0 + .045 + dy, z0 + .03 * (dy > 0)), .028, .015, long_=(z1 - z0) * .8); sh.append(s); th.append(d)
    fx = lambda l: join([(v, n, t) if (n * (v - V([v[:, 0].mean(), v[:, 1].mean(), 0])) * (1, 1, 0)).sum() > 0 else (v, -n, t[:, ::-1]) for v, n, t in l]); pl = []
    for sgn in (1, -1):
        from car import box; pl.append(box((sgn * (x + .004), y0 + .078, (z0 + z1) / 2 + .03), (.010, .075, (z1 - z0) * .46)))
    out['exh_side'] = dict(Kit_Steel=fx(sh), Trim_Black=join([(v, n, t) if n[:, 2].mean() < 0 else (v, -n, t[:, ::-1]) for v, n, t in th]), Kit_Carbon=join(pl)); return out, y

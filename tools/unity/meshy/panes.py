"""Window glass as one clean curve per window."""
import numpy as np, wrap; from scipy.spatial import cKDTree
V = np.array
class Pane:
    """One smooth sheet of glass through the spots given: x over (z, y) for the flank, z over (x, y) for the ends."""
    def __init__(s, p, nm):
        s.nm = nm; s.a = 0 if nm == 'side' else 2; s.u = 2 if nm == 'side' else 0; s.m = V([p[:, s.u].mean() if nm == 'side' else 0, p[:, 1].mean()]); w = np.ones(len(p)); M = s.terms(p)[0]; s.few = s.nm == 'side' and np.ptp(p[:, 2]) < .7; M = M[:, :6] if s.few else M
        for sig in (.08, .08, .05, .03, .02, .015, .01, .008, .006, .006): s.c = np.linalg.lstsq(M * w[:, None], p[:, s.a] * w, rcond=None)[0]; r = np.abs(M @ s.c - p[:, s.a]); w = 1 / (1 + (r / sig) ** 2)
        if s.few: s.c = np.r_[s.c, 0, 0]
    def terms(s, p):
        u, y = p[:, s.u] - s.m[0], p[:, 1] - s.m[1]; o = np.ones(len(p)); z = 0 * o
        if s.nm == 'side': return np.stack([o, u, y, u * u, u * y, y * y, u ** 3, u * u * y], 1), np.stack([z, o, z, 2 * u, y, z, 3 * u * u, 2 * u * y], 1), np.stack([z, z, o, z, u, 2 * y, z, u * u], 1)
        q = u * u; return np.stack([o, y, q, y * y, q * y, q * q], 1), np.stack([z, z, 2 * u, z, 2 * u * y, 4 * u * q], 1), np.stack([z, o, z, 2 * y, q, z], 1)
    def onto(s, p): q = p.copy(); q[:, s.a] = s.terms(p)[0] @ s.c; return q
    def normal(s, p): _, du, dy = s.terms(p); n = np.zeros((len(p), 3)); sg = -1 if s.nm == 'rear' else 1; n[:, s.a] = sg; n[:, s.u] = -sg * (du @ s.c); n[:, 1] = -sg * (dy @ s.c); n[:, s.u] += getattr(s, 'turn', 0); return wrap.unit(n)
def glaze(v, n, G, least=.70):
    for g in G.values(): d, _ = g.tree.query(v); q = g.normal(v); m = (d < .010) & ((q * n).sum(1) > least); n[m] = q[m]
    return n
def sweep(hv, ht, lab, hc, hf, L, skip, sink=.004):
    # every window becomes one clean curve: real glass does not follow the lumps of a scan
    from scipy.sparse.csgraph import connected_components as cc_; from scipy.sparse import coo_matrix
    X3 = wrap.fields(hv, ht, lab, 6, soft=.02)[:, 3]; G_ = {}; lc = (lab == 3) & ~skip
    for nm, m in (('side', lc & (np.abs(hf[:, 0]) > .5)), ('front', lc & (hf[:, 2] > .25) & (np.abs(hf[:, 0]) <= .6) & (hc[:, 2] > -.05 * L) & (hf[:, 1] > -.1)), ('rear', lc & (hf[:, 2] < -.05) & (np.abs(hf[:, 0]) <= .6) & (hc[:, 2] < 0))):
        if m.sum() < 150: continue
        q_ = ht[m]; _, own = cc_(coo_matrix((np.ones(2 * len(q_)), (np.r_[q_[:, 0], q_[:, 1]], np.r_[q_[:, 1], q_[:, 2]])), (len(hv),) * 2), False); own = own[q_[:, 0]]; n_in = np.bincount(own); idx = np.flatnonzero(m); w0 = 0
        for o_ in np.argsort(-n_in):
            if n_in[o_] < max(120, (.04 if nm == 'side' else .5) * n_in.max()): break
            i_ = np.unique(ht[idx[own == o_]]); core = i_[X3[i_] > .75]; core = core if len(core) > 60 else i_; g_ = G_[f'{nm}{w0}'] = Pane(hv[core], nm); old_ = hv[i_]; new = g_.onto(old_); off = np.abs(new - old_).max(1); new -= g_.normal(new) * sink; hv[i_] = old_ + (new - old_) * np.clip((X3[i_] - .45) / .25, 0, 1)[:, None] * (off < (.05 if nm == 'side' else .09))[:, None]; g_.tree = cKDTree(hv[i_]); g_.turn = ((w0 % 3) - 1) * .012 if nm == 'side' else 0; w0 += 1
        print(f'  {nm}: {w0} windows')
    return G_

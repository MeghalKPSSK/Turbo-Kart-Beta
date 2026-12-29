"""A person: the MakeHuman base mesh (CC0, github.com/makehumancommunity/makehuman), its skeleton and weights, posed with plain numpy.
Set MH to a checkout's makehuman/data. Axes as in the file: decimetres there, metres here; +Y up, +Z the way the person faces, +X their left."""
import json, os, numpy as np
MH = os.environ.get('MH', '/tmp/mh/makehuman/makehuman/data')
def rot(axis, a):
    x, y, z = np.asarray(axis, float) / np.linalg.norm(axis); c, s = np.cos(a), np.sin(a); C = 1 - c
    return np.array([[c + x*x*C, x*y*C - z*s, x*z*C + y*s], [y*x*C + z*s, c + y*y*C, y*z*C - x*s], [z*x*C - y*s, z*y*C + x*s, c + z*z*C]])
def frame(y, f):
    """Orthonormal columns: y first, then f made square to it, then the third."""
    y = np.asarray(y, float); y = y / np.linalg.norm(y); f = np.asarray(f, float); f = f - y * (f @ y); f /= np.linalg.norm(f); return np.stack([y, f, np.cross(y, f)], 1)
class Human:
    def __init__(self, targets=(('macrodetails/caucasian-male-young', 1), ('macrodetails/universal-male-young-averagemuscle-averageweight', 1))):
        v, vt, self.faces, self.group = [], [], [], {}; g = ''
        for l in open(f'{MH}/3dobjs/base.obj'):
            p = l.split()
            if not p: continue
            if p[0] == 'v': v.append([float(x) for x in p[1:4]])
            elif p[0] == 'vt': vt.append([float(x) for x in p[1:3]])
            elif p[0] == 'g': g = p[1]
            elif p[0] == 'f': self.group.setdefault(g, []).append([tuple(int(i or 0) - 1 for i in (q.split('/') + ['0'])[:2]) for q in p[1:]])
        self.v = np.array(v); self.vt = np.array(vt)
        for t, w in targets:
            for l in open(f'{MH}/targets/{t}.target'):
                p = l.split()
                if len(p) == 4 and p[0][0] != '#': self.v[int(p[0])] += w * np.array([float(x) for x in p[1:]])
        s = json.load(open(f'{MH}/rigs/default.mhskel')); self.v *= .1; J = {k: self.v[i].mean(0) for k, i in s['joints'].items()}
        self.parent = {b: d['parent'] for b, d in s['bones'].items()}; self.head = {b: J[d['head']] for b, d in s['bones'].items()}; self.tail = {b: J[d['tail']] for b, d in s['bones'].items()}
        self.plane = {}
        for b, d in s['bones'].items():
            q = s['planes'].get(d['rotation_plane'])
            if q: a = [J[x] for x in q]; n = np.cross(a[1] - a[0], a[2] - a[1]); self.plane[b] = n / (np.linalg.norm(n) + 1e-12)
        self.order = []
        def walk(b):
            if b in self.order: return
            if self.parent[b]: walk(self.parent[b])
            self.order.append(b)
        for b in self.parent: walk(b)
        w = json.load(open(f'{MH}/rigs/default_weights.mhw'))['weights']; self.names = list(self.order); self.W = np.zeros((len(self.v), len(self.names)), np.float32)
        for b, l in w.items():
            for i, x in l: self.W[i, self.names.index(b)] = x
        self.W /= np.maximum(self.W.sum(1, keepdims=True), 1e-9); self.reset()
    def reset(self): self.R = {b: np.eye(3) for b in self.order}; self.root = np.zeros(3); self.solve()
    def solve(self):
        self.G, self.T = {}, {}
        for b in self.order:
            p = self.parent[b]; G, t = (self.G[p], self.T[p]) if p else (np.eye(3), self.root); h = self.head[b]; self.G[b] = G @ self.R[b]; self.T[b] = G @ h + t - self.G[b] @ h
    def at(self, b, tail=False): return self.G[b] @ (self.tail[b] if tail else self.head[b]) + self.T[b]
    def turn(self, b, R):
        """Turns a bone, and all that hangs from it, by R in the world as it stands."""
        P = self.G[self.parent[b]] if self.parent[b] else np.eye(3); self.R[b] = P.T @ R @ P @ self.R[b]; self.solve()
    def aim(self, b, to, front0, front1, end=None):
        """Points bone b (or the line from it to bone `end`) along `to`; front0 is a direction at rest that should then face front1."""
        y0 = (self.head[end] if end else self.tail[b]) - self.head[b]; want = frame(to, front1) @ frame(y0, front0).T; self.turn(b, want @ self.G[b].T)
    def skin(self, idx=None):
        G = np.stack([self.G[b] for b in self.names]); T = np.stack([self.T[b] for b in self.names]); W = self.W if idx is None else self.W[idx]; v = self.v if idx is None else self.v[idx]
        return np.einsum('nb,bij,nj->ni', W, G, v) + W @ T
    def own(self, *bones): return np.where(sum(self.W[:, self.names.index(b)] for b in bones) > .5)[0]
    def under(self, b): return [q for q in self.order if self._has(q, b)]
    def _has(self, q, b):
        while q:
            if q == b: return True
            q = self.parent[q]
        return False
    def grip(self, side, r, across=.0, deep=.0, pad=.0005, thumb=True):
        """Closes the hand round a bar of radius r lying across the palm. Returns the bar: a point on it and its direction (little finger to index)."""
        S = '.' + side; kn = [self.at(f'finger{k}-1{S}') for k in (2, 3, 4, 5)]; w = self.at(f'wrist{S}'); reach = np.mean(kn, 0) - w; reach /= np.linalg.norm(reach); axis = kn[0] - kn[3]; axis /= np.linalg.norm(axis)
        palm = np.cross(axis, reach) * (1 if side == 'L' else -1); body = self.own(*[f'metacarpal{k}{S}' for k in range(1, 5)], f'wrist{S}', *[f'finger{k}-1{S}' for k in (2, 3, 4, 5)]); p = self.skin(body)
        tips = self.at(f'finger3-3{S}', True); 
        if (tips - np.mean(kn, 0)) @ palm < 0: palm = -palm
        axis = axis - reach * (axis @ reach) * .6; axis /= np.linalg.norm(axis); mid = (kn[0] + kn[3]) / 2 + reach * (.012 + across); near = p[(np.abs((p - mid) @ reach) < .02) & (np.abs((p - mid) @ axis) < .035)]; depth = ((near - mid) @ palm).max(); c = mid + palm * (depth + r - .004 + deep)
        def gap(i): q = self.skin(i) - c; q = q - np.outer(q @ axis, axis); return np.linalg.norm(q, axis=1).min() - r
        for f in (2, 3, 4, 5):
            for j in (1, 2, 3):
                b = f'finger{f}-{j}{S}'; bend = np.cross(palm, axis) * 0 + axis * (-1 if np.dot(np.cross(axis, reach), palm) < 0 else 1); i = self.own(*[f'finger{f}-{n}{S}' for n in range(j, 4)][:1]) ; i = i if len(i) else self.own(*[f'finger{f}-{n}{S}' for n in range(j, 4)]); most = np.radians((92, 105, 62)[j - 1]); a = 0
                while a < most and gap(i) > pad: d = np.radians(2); self.turn(b, rot(bend, d)); a += d
                if a: self.turn(b, rot(bend, -np.radians(1)))
        if thumb:
            b1, b2, b3 = (f'finger1-{n}{S}' for n in (1, 2, 3)); 
            # The thumb swings round to the other side of the bar, then closes on it.
            t = self.at(b3, True) - self.at(b1); t /= np.linalg.norm(t); goal = c - reach * (r + .012) + axis * .045 + palm * .004 - self.at(b1); goal /= np.linalg.norm(goal); ax = np.cross(t, goal); ang = np.arcsin(np.clip(np.linalg.norm(ax), 0, 1))
            for k in range(20):
                if gap(self.own(b2, b3)) < pad: break
                self.turn(b1, rot(ax, ang / 20))
            for b in (b2, b3):
                h = self.at(b); to = c + axis * ((h - c) @ axis) - h; t = self.at(b, True) - h; ax = np.cross(t, to); a = 0
                while a < np.radians(48) and gap(self.own(b)) > pad: self.turn(b, rot(ax, np.radians(2))); a += np.radians(2)
        return c, axis, reach, palm

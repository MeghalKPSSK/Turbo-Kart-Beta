"""What the new bodies have in common. Numbers are those of the flat pictures: z forward, y up, x out."""
import numpy as np
def leg(a, top, foot, x, r=.05):
    """The fork leg from its clamp to the axle: gold, then polished, then black."""
    p, q = np.array(top), np.array(foot); u = (q - p) / np.linalg.norm(q - p); d = np.stack([a.z, a.y], -1) - p; s = d @ u; o = np.abs(d @ np.array([-u[1], u[0]])); on = (o < r) & (np.abs(a.x - x) < r * 1.15) & (s > -.02) & (s < np.linalg.norm(q - p) + .06); return on, s / np.linalg.norm(q - p)
def fork(a, top, foot, x, r=.05, upper='Fork_Gold', cut=(.34, .66)):
    on, s = leg(a, top, foot, x, r); yield upper, on & (s < cut[0]); yield 'Chrome', on & (s >= cut[0]) & (s < cut[1]); yield 'Trim_Black', on & (s >= cut[1]); yield 'Trim_Black', on & (np.abs(s - cut[0]) < .03)

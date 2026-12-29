"""The person at the wheel, for the cabin view. Everything is measured from the driver's eye."""
import sys, numpy as np; from body import *
HUB, RIM, BAR, TILT = np.array([0, -.285, .50]), .172, .0155, np.radians(20)
def two(a, l1, l2, to, pole):
    d = to - a; L = min(np.linalg.norm(d), (l1 + l2) * .995); d = d / np.linalg.norm(d); p = pole - d * (pole @ d); p /= np.linalg.norm(p); x = (l1**2 + L**2 - l2**2) / (2 * l1 * L); return a + d * l1 * x + p * l1 * np.sqrt(max(0, 1 - x * x))
def arm(h, S, k, point, along, palm, pole, part=1, hold=None):
    """Brings the hand (already closed: hold = its bar in the hand's own frame) to a bar at `point`, lying `along`, with the palm facing `palm`."""
    c, ax, re, pa, G0, T0 = hold; to = frame(along, palm) @ frame(ax, pa).T; H = to @ G0; wrist = point + to @ (G0 @ h.head[f'wrist.{S}'] + T0 - c)
    a = h.at(f'upperarm01.{S}'); e = h.head[f'lowerarm01.{S}']; l1 = np.linalg.norm(e - h.head[f'upperarm01.{S}']); l2 = np.linalg.norm(h.head[f'wrist.{S}'] - e); el = two(a, l1, l2, wrist, np.asarray(pole, float))
    bend = lambda: None; f0 = np.array([0, 0, 1.]); out = np.cross(el - a, wrist - el); n0 = np.cross(h.head[f'lowerarm01.{S}'] - h.head[f'upperarm01.{S}'], h.head[f'wrist.{S}'] - h.head[f'lowerarm01.{S}']); 
    h.aim(f'upperarm01.{S}', el - a, n0, out, end=f'lowerarm01.{S}'); h.aim(f'lowerarm01.{S}', wrist - el, n0, out, end=f'wrist.{S}')
    # The forearm turns with the hand: some of it near the elbow, more near the wrist.
    d = (wrist - el) / np.linalg.norm(wrist - el); R = H @ h.G[f'wrist.{S}'].T; q = R @ np.eye(3); u = np.cross(d, [0, 1, 0]); u /= np.linalg.norm(u); w = q @ u; w -= d * (w @ d); ang = np.arctan2(np.cross(u, w) @ d, u @ w)
    h.turn(f'lowerarm01.{S}', rot(d, ang * .35)); h.turn(f'lowerarm02.{S}', rot(d, ang * .45)); h.turn(f'wrist.{S}', H @ h.G[f'wrist.{S}'].T)
def closed(h, S, r, across=-.028, deep=.005): c, ax, re, pa = h.grip(S, r, across, deep); return c, ax, re, pa, h.G[f'wrist.{S}'].copy(), h.T[f'wrist.{S}'].copy()
def leg(h, S, ankle, pole, toe):
    a = h.at(f'upperleg01.{S}'); k = h.head[f'lowerleg01.{S}']; l1 = np.linalg.norm(k - h.head[f'upperleg01.{S}']); l2 = np.linalg.norm(h.head[f'foot.{S}'] - k); kn = two(a, l1, l2, ankle, np.asarray(pole, float)); f = np.array([0, 0, 1.])
    h.aim(f'upperleg01.{S}', kn - a, f, pole, end=f'lowerleg01.{S}'); h.aim(f'lowerleg01.{S}', ankle - kn, f, pole, end=f'foot.{S}'); b = f'foot.{S}'; t = np.asarray(toe, float); h.aim(b, t, np.array([0, 1., 0]), np.array([0, 1., 0]) if abs(t[1]) < .8 else np.array([0, 0, -1.]))
def bend(h, bones, a, axis=(1, 0, 0)):
    for b in bones: h.turn(b, rot(axis, a / len(bones)))

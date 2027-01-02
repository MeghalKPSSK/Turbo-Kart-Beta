"""Cuts the four plants out of forest_leaves.png: blue away, colour bled outwards so the edges never glow."""
import os, numpy as np; from PIL import Image; from scipy.ndimage import distance_transform_edt, gaussian_filter
H = os.path.dirname(os.path.abspath(__file__)); OUT = H + '/../../../UnityGame/Assets/Game/Resources/Textures/'
a = np.asarray(Image.open(H + '/forest_leaves.png').convert('RGB')).astype(float); S = a.shape[0]; h = S // 2
for n, (r, c) in dict(oak_leaves=(0, 0), pine_leaves=(0, 1), fern_leaves=(1, 0), grass_leaves=(1, 1)).items():
    q = a[r * h:r * h + h, c * h:c * h + h]; blue = q[..., 2] - np.maximum(q[..., 0], q[..., 1]); al = np.clip(1 - (blue - 10) / 70, 0, 1); al[:5] = al[-4:] = 0; al[:, :5] = al[:, -5:] = 0; rgb = q.copy(); rgb[..., 2] = np.minimum(rgb[..., 2], np.maximum(rgb[..., 0], rgb[..., 1]) * .62 + 4)
    ys, xs = np.where(al > .5); y0, y1, x0, x1 = ys.min(), ys.max() + 1, xs.min(), xs.max() + 1; print(n, (x0, y0, x1, y1), round(al.mean(), 3)); rgb, al = rgb[y0:y1, x0:x1], al[y0:y1, x0:x1]; _, (iy, ix) = distance_transform_edt(al < .85, return_indices=True); rgb = rgb[iy, ix]; W = max(rgb.shape[:2]); im = Image.fromarray(np.dstack([rgb, al * 255]).clip(0, 255).astype(np.uint8)).resize((1024, 1024), 1); im.save(OUT + f'forest_{n}.png')

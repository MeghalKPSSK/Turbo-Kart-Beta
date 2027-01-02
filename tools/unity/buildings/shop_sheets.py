"""Puts the photographed shop fronts side by side, eight to a sheet, with where the glass is in the alpha and their own light in a second picture."""
from PIL import Image, ImageDraw; import pathlib
R = pathlib.Path(__file__).resolve().parents[3] / 'UnityGame/Assets/Game/Resources/Textures'; N = 1024
for sheet in range(2):
    im = Image.new('RGB', (N * 8, N)); gl = Image.new('RGB', (N * 8, N)); a = Image.new('L', (N * 8, N), 70); d = ImageDraw.Draw(a)
    for k in range(8):
        i = sheet * 8 + k; im.paste(Image.open(f'/tmp/shops/{i:02}_day.png').convert('RGB').resize((N, N), 3), (k * N, 0)); gl.paste(Image.open(f'/tmp/shops/{i:02}_night.png').convert('RGB').resize((N, N), 3), (k * N, 0))
        for x0, x1, z0, z1 in ((.49, 1.9, .52, 2.62), (1.97, 4.66, .52, 2.62), (.49, 1.9, 2.68, 3.1), (1.97, 4.66, 2.68, 3.1), (5.04, 6.02, .24, 2.5), (5.0, 6.05, 2.62, 3.1)): d.rectangle([k * N + x0 / 7 * N, (4.6 - z1) / 4.6 * N, k * N + x1 / 7 * N, (4.6 - z0) / 4.6 * N], fill=225)
    im.putalpha(a); im.save(R / f'shops{sheet}.png'); gl.save(R / f'shops{sheet}_glow.jpg', quality=90)

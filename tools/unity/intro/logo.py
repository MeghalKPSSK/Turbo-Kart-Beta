"""The game's logo, NEVER LIFT: REBELS, from the same scraps as the studio intros.   python3 tools/unity/intro/logo.py"""
import sys; from pathlib import Path; from PIL import Image, ImageFilter, ImageDraw
sys.argv = sys.argv[:1]; sys.path.insert(0, str(Path(__file__).parent)); import punk as p
OUT = Path(__file__).resolve().parents[3] / 'UnityGame/Assets/Game/Resources/Title'; OUT.mkdir(parents=True, exist_ok=True)
c = Image.new('RGBA', (1800, 1000), (0, 0, 0, 0))
def lay(im, x, y, rot=0, sc=1):
    im = im.convert('RGBA'); im = im.resize((int(im.width * sc), int(im.height * sc)), Image.LANCZOS).rotate(rot, Image.BICUBIC, expand=True)
    dark = Image.new('RGBA', im.size, (0, 0, 0, 0)); dark.putalpha(im.getchannel('A').point(lambda a: int(a * .6))); pad = Image.new('RGBA', c.size, (0, 0, 0, 0)); pad.paste(dark, (int(x - im.width / 2 + 9), int(y - im.height / 2 + 14)), dark); c.alpha_composite(pad.filter(ImageFilter.GaussianBlur(9)))
    pad = Image.new('RGBA', c.size, (0, 0, 0, 0)); pad.paste(im, (int(x - im.width / 2), int(y - im.height / 2)), im); c.alpha_composite(pad)
def word(text, y, size, step, seed, x0=900):
    for i, ch in enumerate(text): lay(p.ransom(ch, seed + i * 5, size), x0 + (i - (len(text) - 1) / 2) * step, y + (-12, 9, -5, 13, -8)[i % 5], (3, -4, 2, -3, 5)[i % 5])
word('NEVER', 230, 290, 262, 31); word('LIFT', 520, 330, 292, 64)
lay(p.strip('REBELS', 'permanent-marker', 190, (255, 46, 136), (16, 14, 20), 5), 900, 800, 3)
box = c.getbbox(); c = c.crop(box); c.save(OUT / 'logo.png'); print(c.size); bg = Image.new('RGBA', c.size, (70, 110, 160, 255)); bg.alpha_composite(c); bg.convert('RGB').resize((900, 900 * c.height // c.width)).save('/tmp/logo.jpg')

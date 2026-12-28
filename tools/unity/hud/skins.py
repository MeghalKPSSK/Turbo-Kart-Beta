"""The ten looks of the speedometer and mini map: draws their pictures, writes skins.json for the game, and a sheet of all ten.
Angles run clockwise from straight down. Every layer of a gauge has the gauge's full size, so layers simply stack."""
import json, math, shutil, subprocess
from pathlib import Path
import cairocffi as C, numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont
ROOT = Path(__file__).resolve().parents[3] / 'UnityGame/Assets/Game/Resources'; OUT = ROOT / 'UI/hud'; OUT.mkdir(parents=True, exist_ok=True); FONTS = ROOT / 'Fonts'
hx = lambda h, a=1: (*[int(h[i:i + 2], 16) / 255 for i in (1, 3, 5)], a)
class Art:
    """A picture in gauge units, drawn at twice the size."""
    def __init__(s, w, h=None): s.w, s.h = w, h or w; s.f = C.ImageSurface(C.FORMAT_ARGB32, s.w * 2, s.h * 2); s.c = C.Context(s.f); s.c.scale(2, 2); s.x, s.y = s.w / 2, s.h / 2
    def at(s, t, r): t = math.radians(t); return s.x - r * math.sin(t), s.y + r * math.cos(t)
    def disc(s, r, *stops, light=None):
        g = C.RadialGradient(s.x, s.y, 0, s.x, s.y, r) if not light else C.LinearGradient(s.x - r * .5, s.y - r, s.x + r * .5, s.y + r)
        for k, col in enumerate(stops): g.add_color_stop_rgba(k / max(1, len(stops) - 1), *col)
        s.c.arc(s.x, s.y, r, 0, 7); s.c.set_source(g); s.c.fill(); return s
    def ring(s, r, w, col, a=0, b=360, cap=False): s.c.new_path(); s.c.set_line_cap(C.LINE_CAP_ROUND if cap else C.LINE_CAP_BUTT); s.c.set_line_width(w); s.c.arc(s.x, s.y, r, math.radians(a + 90), math.radians(b + 90)); s.c.set_source_rgba(*col); s.c.stroke(); return s
    def metal(s, r, w, dark, bright): 
        for k in range(180): v = (.5 + .5 * math.cos(math.radians(k * 2 * 2 - 100))) ** 2; s.ring(r, w, tuple(a + (b - a) * v for a, b in zip(dark, bright)), k * 2, k * 2 + 2.6)
        return s
    def ticks(s, r, long, w, col, start, sweep, n):
        s.c.set_line_width(w); s.c.set_line_cap(C.LINE_CAP_BUTT); s.c.set_source_rgba(*col)
        for k in range(n + 1): t = start + sweep * k / n; s.c.move_to(*s.at(t, r)); s.c.line_to(*s.at(t, r - long)); s.c.stroke()
        return s
    def needle(s, tip, tail, w, col, hub=None, hubr=0):
        s.c.move_to(s.x - w / 2, s.y - tail); s.c.line_to(s.x - w * .18, s.y + tip); s.c.line_to(s.x + w * .18, s.y + tip); s.c.line_to(s.x + w / 2, s.y - tail); s.c.close_path(); s.c.set_source_rgba(*col); s.c.fill()
        if hub: s.disc(hubr, tuple(min(1, v * 1.7) for v in hub[:3]) + (1,), hub, light=1).ring(hubr, 1, (0, 0, 0, .5))
        return s
    def box(s, x, y, w, h, r, col, line=0): 
        s.c.new_path(); [s.c.arc(cx, cy, r, math.radians(a), math.radians(a + 90)) for cx, cy, a in ((x + w - r, y + r, -90), (x + w - r, y + h - r, 0), (x + r, y + h - r, 90), (x + r, y + r, 180))]; s.c.close_path(); s.c.set_source_rgba(*col)
        if line: s.c.set_line_width(line); s.c.stroke()
        else: s.c.fill()
        return s
    def steps(s, r, w, sweep, n, colour, gap=.25):
        for k in range(n): s.ring(r, w, colour(k / (n - 1)), sweep * k / n, sweep * (k + 1 - gap) / n)
        return s
    def im(s): a = np.frombuffer(s.f.get_data(), np.uint8).reshape(s.h * 2, s.w * 2, 4).astype(float); al = a[..., 3:]; rgb = np.where(al > 0, a[..., 2::-1] * 255 / np.maximum(al, 1), 0); return Image.fromarray(np.concatenate([rgb, al], 2).clip(0, 255).astype(np.uint8), 'RGBA')
    def save(s, n, glow=0):
        i = s.im()
        if glow:
            a = np.asarray(i).astype(float) / 255; p = a.copy(); p[..., :3] *= p[..., 3:]; q = np.asarray(Image.fromarray((p * 255).astype(np.uint8), 'RGBA').filter(ImageFilter.GaussianBlur(glow * 2))).astype(float) / 255 * 1.5; o = p + q.clip(0, 1) * (1 - p[..., 3:]); i = Image.fromarray(np.concatenate([(o[..., :3] / np.maximum(o[..., 3:], .004)), o[..., 3:]], 2).__mul__(255).clip(0, 255).astype(np.uint8), 'RGBA')
        i.save(OUT / f'{n}.png'); return n
def weave(art, clip):
    c = art.c; c.save(); clip(c); c.clip(); c.set_source_rgba(.06, .06, .065, 1); c.paint(); q = 5
    for i in range(int(art.w / q) + 1):
        for j in range(int(art.h / q) + 1): v = .19 if (i + j) % 4 < 2 else .09; v += .03 * ((i - j) % 2); c.rectangle(i * q, j * q, q - .4, q - .4); c.set_source_rgba(v, v, v * 1.06, 1); c.fill()
    c.restore(); return art
INK, W = hx('#0b0d11'), (1, 1, 1, 1); S = []; ST, SW = 45, 270
def text(what, font, size, color, x, y, align='mm'): return dict(what=what, font=font, size=size, color=color, x=x, y=y, align=dict(mm=4, lm=3, rm=5)[align])
def arc(art, what, start, sweep, n=0): return dict(art=art, what=what, start=start, sweep=sweep, steps=n, bar=False)
def bar(art, what, lo, hi, n=0): return dict(art=art, what=what, start=lo, sweep=hi, steps=n, bar=True)
def dial(what, r, font, size, color): return dict(what=what, r=r, font=font, size=size, color=color, start=ST, sweep=SW)
def frame(n, round_, r, draw, size=400): a = Art(size); draw(a); a.save(n); h = Art(size); (h.disc(r, W, W) if round_ else h.box(197 - r, 197 - r, 2 * r + 6, 2 * r + 6, 12, W)); h.save(n + '_hole'); return dict(frame=n, hole=n + '_hole', round=bool(round_), r=r)
def skin(id, name, w, h, face, fills=(), needles=(), dials=(), texts=(), map=None, plan='#ffffff', label=('inter-bold', 20, '#ffffff'), plate='#0b0d11'): S.append(dict(id=id, name=name, w=w, h=h, face=face, fills=list(fills), needles=list(needles), dials=list(dials), texts=list(texts), map=dict(map, tint=plan), labelFont=label[0], labelSize=label[1], labelColor=label[2], plate=plate))
red = hx('#ff3b30'); rev = lambda lo, hi, at=.78: lambda t: hx(hi) if t > at else hx(lo)
G = 360
# 1 Classic: the dial every car has.
a = Art(G).disc(172, hx('#1c2027'), hx('#14171c'), hx('#090b0e')).metal(172, 9, hx('#4b5058'), hx('#f2f4f6')).ring(166, 2, (0, 0, 0, .7)); a.ticks(158, 9, 1.6, (1, 1, 1, .75), ST, SW, 45).ticks(158, 17, 3.2, W, ST, SW, 9).ring(163, 4, red, ST + SW * .83, ST + SW).box(149, 246, 62, 34, 5, hx('#050608')).box(149, 246, 62, 34, 5, (1, 1, 1, .18), 1); a.ring(148, 5, (1, 1, 1, .1), -34, 34); a.save('classic')
Art(G).ring(148, 5, hx('#41b6ff'), 0, 68).save('classic_nitro'); Art(G).needle(146, 26, 11, hx('#ff5a1f'), hx('#23272e'), 17).save('classic_needle')
skin('classic', 'Classic', G, G, 'classic', [arc('classic_nitro', 'nitro', -34, 68)], [dict(art='classic_needle', what='speed', start=ST, sweep=SW)], [dial('speed', 122, 'inter-bold', 21, '#ffffff')], [text('unit', 'inter-medium', 17, '#aab2bd', 180, 228), text('speed', 'inter-bold', 27, '#ffffff', 180, 263), text('gear', 'inter-bold', 25, '#ffb43a', 180, 298)], frame('map_classic', 1, 152, lambda a: a.metal(156, 9, hx('#4b5058'), hx('#f2f4f6')).ring(151, 2, (0, 0, 0, .6))))
# 2 Modern: one thin line and a big number.
Art(G).disc(166, (.03, .04, .05, .62), (.03, .04, .05, .5), (.03, .04, .05, .28)).ring(158, 5, (1, 1, 1, .17), ST, ST + SW, True).ring(145, 3, (1, 1, 1, .12), ST, ST + SW, True).save('modern'); Art(G).ring(158, 5, W, 0, SW * .8).ring(158, 5, red, SW * .8, SW).save('modern_rev'); Art(G).ring(145, 3, hx('#37d0ff'), 0, SW).save('modern_nitro')
skin('modern', 'Modern', G, G, 'modern', [arc('modern_rev', 'rev', ST, SW), arc('modern_nitro', 'nitro', ST, SW)], texts=[text('speed', 'inter-bold', 98, '#ffffff', 180, 172), text('unit', 'inter-medium', 19, '#b9c2cc', 180, 238), text('gear', 'inter-bold', 40, '#ffffff', 180, 296)], map=frame('map_modern', 1, 154, lambda a: a.ring(155, 3, (1, 1, 1, .95))))
# 3 Simple: only what you need.
Art(G, 170).box(0, 0, 0.1, .1, .01, (0, 0, 0, 0)).box(20, 134, 320, 6, 3, (1, 1, 1, .25)).box(20, 148, 320, 4, 2, (1, 1, 1, .18)).save('simple'); Art(G, 170).box(20, 134, 320, 6, 3, W).save('simple_rev'); Art(G, 170).box(20, 148, 320, 4, 2, hx('#ffd23d')).save('simple_nitro')
skin('simple', 'Simple', G, 170, 'simple', [bar('simple_rev', 'rev', 20 / 360, 340 / 360), bar('simple_nitro', 'nitro', 20 / 360, 340 / 360)], texts=[text('speed', 'inter-bold', 112, '#ffffff', 262, 72, 'rm'), text('unit', 'inter-medium', 22, '#ffffff', 276, 100, 'lm'), text('gear', 'inter-bold', 44, '#ffd23d', 276, 52, 'lm')], map=frame('map_simple', 0, 148, lambda a: a.box(50, 50, 300, 300, 13, (0, 0, 0, .7), 3)))
# 4 Sport: the rev counter comes first.
a = Art(G).disc(174, hx('#17181b'), hx('#0c0d0f'), hx('#050506')).ring(172, 5, hx('#b3121b')).ring(152, 15, (.75, .04, .07, .85), ST + SW * .8125, ST + SW); a.ticks(160, 9, 2, (1, 1, 1, .8), ST, SW, 40).ticks(160, 20, 4, W, ST, SW, 8).disc(70, hx('#1b1c20'), hx('#101114')).ring(70, 2, (1, 1, 1, .2)).ring(152, 6, (1, 1, 1, .1), -32, 32); a.save('sport'); Art(G).ring(152, 6, hx('#ff2d3a'), 0, 64).save('sport_nitro')
a = Art(G); a.c.move_to(175, 250); a.c.line_to(178.6, 332); a.c.line_to(181.4, 332); a.c.line_to(185, 250); a.c.close_path(); a.c.set_source_rgba(*hx('#ff2d3a')); a.c.fill(); a.save('sport_needle')
skin('sport', 'Sport', G, G, 'sport', [arc('sport_nitro', 'nitro', -32, 64)], [dict(art='sport_needle', what='rev', start=ST, sweep=SW)], [dial('rev', 122, 'inter-black-italic', 27, '#ffffff')], [text('speed', 'inter-black-italic', 58, '#ffffff', 178, 172), text('unit', 'inter-medium', 15, '#ff5a63', 180, 212), text('gear', 'inter-black-italic', 44, '#ffd23d', 180, 284)], frame('map_sport', 1, 150, lambda a: a.ring(157, 14, hx('#0c0d0f')).ring(164, 3, hx('#b3121b')).ring(150, 1.5, (1, 1, 1, .5)).ticks(163, 11, 2.5, W, 0, 360, 24)))
# 5 Digital: a green screen from the eighties.
def lcd(on):
    a = Art(420, 220); g = hx('#5dff7a') if on else hx('#5dff7a', .09)
    for k in range(20): t = k / 19; hgt = 18 + 34 * t ** 1.6; a.box(26 + k * 18.6, 64 - hgt, 14, hgt, 1.5, hx('#ff4d3d', 1 if on else .1) if t > .8 else g)
    return a
a = Art(420, 220).box(2, 2, 416, 216, 16, hx('#23262a')).box(10, 10, 400, 200, 9, hx('#07130b')); a.c.set_source_surface(lcd(False).f, 0, 0) if False else None; a.save('digital'); i = Image.open(OUT / 'digital.png'); i.alpha_composite(lcd(False).im())
def seven(on, S_=1):
    d = {0: 'abcdef', 1: 'bc', 2: 'abged', 3: 'abgcd', 4: 'fgbc', 5: 'afgcd', 6: 'afgedc', 7: 'abc', 8: 'abcdefg', 9: 'abcdfg'}[on]; a = Art(60, 100); w = 9; a.c.transform(C.Matrix(1, 0, -.1, 1, 8, 0)); 
    H = lambda x, y: [(x, y), (x + w / 2, y - w / 2), (x + 30 - w / 2, y - w / 2), (x + 30, y), (x + 30 - w / 2, y + w / 2), (x + w / 2, y + w / 2)]; V = lambda x, y: [(x, y), (x + w / 2, y + w / 2), (x + w / 2, y + 38 - w / 2), (x, y + 38), (x - w / 2, y + 38 - w / 2), (x - w / 2, y + w / 2)]
    for q, p in dict(a=H(13, 10), g=H(13, 50), d=H(13, 90), f=V(12, 11), b=V(44, 11), e=V(12, 51), c=V(44, 51)).items():
        if q in d: a.c.move_to(*p[0]); [a.c.line_to(*u) for u in p[1:]]; a.c.close_path(); a.c.set_source_rgba(1, 1, 1, 1); a.c.fill()
    return a
for n in range(10): seven(n).save(f'seg{n}')
gh = seven(8).im().resize((144, 240)); gh.putalpha(gh.getchannel('A').point(lambda v: v * .07)); gh = Image.merge('RGBA', (*[Image.new('L', gh.size, v) for v in (93, 255, 122)], gh.getchannel('A')))
for k in range(3): i.alpha_composite(gh, (188 + k * 150, 150))
i.save(OUT / 'digital.png'); lcd(True).save('digital_rev', 2); a = Art(420, 220); [a.box(26 + k * 18.6, 198, 14, 7, 1, hx('#5dff7a')) for k in range(20)]; a.save('digital_nitro')
skin('digital', 'Digital', 420, 220, 'digital', [bar('digital_rev', 'rev', 26 / 420, 398 / 420, 20), bar('digital_nitro', 'nitro', 26 / 420, 398 / 420, 20)], texts=[text('speed', 'seg', 120, '#5dff7a', 317, 135, 'rm'), text('unit', 'inter-bold', 20, '#5dff7a', 366, 172), text('gear', 'inter-bold', 54, '#5dff7a', 52, 124), text('GEAR', 'inter-medium', 13, '#3fae55', 52, 172)], map=frame('map_digital', 0, 146, lambda a: a.box(44, 44, 312, 312, 14, hx('#23262a'), 13).box(53, 53, 294, 294, 6, hx('#5dff7a', .6), 1.5)), plan='#5dff7a', label=('inter-bold', 19, '#5dff7a'), plate='#07130b')
# 6 Neon: tubes of light.
cy, mg = hx('#22e4ff'), hx('#ff2bd6'); Art(G).disc(160, (.02, .02, .06, .6), (.02, .02, .06, .45), (.02, .02, .06, .0)).ring(152, 12, (.13, .5, .6, .22), ST, ST + SW).ring(134, 4, (1, .17, .84, .22), ST, ST + SW).save('neon'); Art(G).steps(152, 12, SW, 36, lambda t: mg if t > .78 else cy, .28).save('neon_rev', 5); Art(G).ring(134, 4, mg, 0, SW).save('neon_nitro', 4)
skin('neon', 'Neon', G, G, 'neon', [arc('neon_rev', 'rev', ST, SW, 36), arc('neon_nitro', 'nitro', ST, SW)], texts=[text('speed', 'inter-black-italic', 92, '#ffffff', 176, 174), text('unit', 'inter-black-italic', 20, '#22e4ff', 180, 236), text('gear', 'inter-black-italic', 50, '#ff2bd6', 178, 292)], map=None or (lambda: (Art(400).ring(155, 4, cy).save('map_neon', 7), Art(400).disc(153, W, W).save('map_neon_hole'), dict(frame='map_neon', hole='map_neon_hole', round=True, r=153))[-1])(), plan='#8fefff', label=('inter-black-italic', 21, '#22e4ff'))
# 7 Carbon: woven and yellow.
circle = lambda r, c0=180: lambda c: c.arc(c0, c0, r, 0, 7)
a = weave(Art(G), circle(172)); a.disc(172, (0, 0, 0, 0), (0, 0, 0, 0), (0, 0, 0, .55)).ring(172, 4, hx('#ffc400')).ticks(160, 8, 2, (1, 1, 1, .7), ST, SW, 45).ticks(160, 18, 4, hx('#ffc400'), ST, SW, 9).ring(143, 5, (1, 1, 1, .12), -34, 34); a.save('carbon'); Art(G).ring(143, 5, hx('#ffc400'), 0, 68).save('carbon_nitro'); Art(G).needle(140, 30, 12, W, hx('#141414'), 24).save('carbon_needle')
def carbonmap(a): weave(a, lambda c: (c.set_fill_rule(C.FILL_RULE_EVEN_ODD), c.rectangle(36, 36, 328, 328), c.rectangle(54, 54, 292, 292))); a.box(36, 36, 328, 328, 3, hx('#ffc400'), 3).box(54, 54, 292, 292, 2, (0, 0, 0, .8), 2)
skin('carbon', 'Carbon', G, G, 'carbon', [arc('carbon_nitro', 'nitro', -34, 68)], [dict(art='carbon_needle', what='speed', start=ST, sweep=SW)], [dial('speed', 121, 'inter-black-italic', 21, '#ffffff')], [text('speed', 'inter-black-italic', 40, '#ffc400', 178, 256), text('unit', 'inter-bold', 14, '#ffffff', 180, 226), text('gear', 'inter-black-italic', 34, '#ffffff', 178, 296)], frame('map_carbon', 0, 147, carbonmap), label=('inter-black-italic', 20, '#ffc400'))
# 8 Luxury: ivory and gold.
gold, brown = hx('#b98a3e'), hx('#2b2118'); a = Art(G).disc(172, hx('#fbf6ea'), hx('#f4ecd9'), hx('#ddd0b4')).metal(172, 11, hx('#7c5a22'), hx('#fbe7b4')).ring(165, 1.5, (0, 0, 0, .3)); a.ticks(155, 7, 1, brown, ST, SW, 45).ticks(155, 15, 2, brown, ST, SW, 9).ring(155, 1, brown, ST, ST + SW).ring(142, 3, (.5, .4, .2, .22), -32, 32); a.save('luxury'); Art(G).ring(142, 3, gold, 0, 64).save('luxury_nitro'); Art(G).needle(140, 34, 6, brown, gold, 12).save('luxury_needle')
skin('luxury', 'Luxury', G, G, 'luxury', [arc('luxury_nitro', 'nitro', -32, 64)], [dict(art='luxury_needle', what='speed', start=ST, sweep=SW)], [dial('speed', 121, 'inter-medium', 20, '#2b2118')], [text('unit', 'inter-medium', 15, '#8a6a33', 180, 226), text('speed', 'inter-medium', 32, '#2b2118', 180, 252), text('gear', 'inter-bold', 25, '#b98a3e', 180, 288)], frame('map_luxury', 1, 150, lambda a: a.metal(156, 11, hx('#7c5a22'), hx('#fbe7b4')).ring(150, 1.5, (0, 0, 0, .4))), plan='#fff3dc', label=('inter-medium', 20, '#f7e3b2'))
# 9 Race: the screen on a race car's wheel.
led = lambda t: hx('#27e05a') if t < .45 else hx('#ff2f2f') if t < .8 else hx('#3b7bff'); a = Art(440, 230).box(2, 2, 436, 226, 20, hx('#1a1c20')).box(2, 2, 436, 226, 20, (1, 1, 1, .15), 2).box(14, 50, 412, 166, 7, hx('#05070a')); [a.disc(0.1, (0, 0, 0, 0), (0, 0, 0, 0))]; b = Art(440, 230)
for k in range(15): x = 38 + k * 26; a.c.arc(x, 27, 9, 0, 7); a.c.set_source_rgba(.13, .14, .16, 1); a.c.fill(); b.c.arc(x, 27, 9, 0, 7); b.c.set_source_rgba(*led(k / 14)); b.c.fill()
for x in (158, 282): a.box(x, 60, 1.5, 118, .7, (1, 1, 1, .2))
a.box(28, 190, 384, 14, 3, (1, 1, 1, .1)).save('race'); b.save('race_rev', 3); Art(440, 230).box(28, 190, 384, 14, 3, hx('#ffd400')).save('race_nitro')
skin('race', 'Race', 440, 230, 'race', [bar('race_rev', 'rev', 25 / 440, 415 / 440, 15), bar('race_nitro', 'nitro', 28 / 440, 412 / 440)], texts=[text('gear', 'inter-bold', 108, '#ffd400', 220, 118), text('speed', 'inter-bold', 52, '#ffffff', 86, 112), text('unit', 'inter-medium', 16, '#8c96a3', 86, 156), text('rpm', 'inter-bold', 38, '#ffffff', 352, 112), text('RPM', 'inter-medium', 16, '#8c96a3', 352, 156)], map=frame('map_race', 0, 146, lambda a: a.box(45, 45, 310, 310, 16, hx('#1a1c20'), 14).box(38, 38, 324, 324, 20, (1, 1, 1, .15), 1.5)), label=('inter-bold', 19, '#ffd400'))
S.append(dict(id='rebel', name='Rebel', w=490, h=250, face='', fills=[], needles=[], dials=[], texts=[], map=dict(frame='', hole='', round=True, r=165, tint='#ffffff'), labelFont='anton', labelSize=26, labelColor='#121016', plate='#121016'))
(ROOT / 'UI/hud/skins.json').write_text(json.dumps(dict(skins=S), indent=1)); a = Art(64); a.box(2, 2, 60, 60, 10, W); a.save('plate')
for src, n in (('Inter-Bold', 'inter-bold'), ('Inter-Medium', 'inter-medium'), ('Inter-BlackItalic', 'inter-black-italic')): shutil.copy(f'/usr/share/fonts/opentype/inter/{src}.otf', FONTS / f'{n}.otf')

# ---- the sheet: put together exactly as Hud.cs does it, from the same file
def show(k, speed=183, rpm=.74, nitro=.66, gear=5):
    im = Image.new('RGBA', (k['w'] * 2, k['h'] * 2)); L = lambda n: Image.open(OUT / f'{n}.png').convert('RGBA'); im.alpha_composite(L(k['face'])); val = dict(rev=rpm, nitro=nitro, speed=speed / 360)
    for f in k['fills']:
        v = val[f['what']]; v = round(v * f['steps']) / f['steps'] if f['steps'] else v; q = L(f['art']); m = Image.new('L', q.size); d = ImageDraw.Draw(m)
        if f['bar']: d.rectangle([0, 0, q.width * (f['start'] + (f['sweep'] - f['start']) * v), q.height], fill=255)
        else: d.pieslice([-200, -200, q.width + 200, q.height + 200], 90, 90 + f['sweep'] * v, fill=255)
        e = Image.new('RGBA', q.size); e.paste(q, (0, 0), m); im.alpha_composite(e if f['bar'] else e.rotate(-f['start'], Image.BICUBIC))
    d = ImageDraw.Draw(im); F = lambda n, z: ImageFont.truetype(str(next(FONTS.glob(n + '.*tf'))), z * 2)
    for g in k['dials']:
        n = 9 if g['what'] == 'speed' else 8
        for j in range(n + 1): t = math.radians(g['start'] + g['sweep'] * j / n); d.text((k['w'] - 2 * g['r'] * math.sin(t), k['h'] + 2 * g['r'] * math.cos(t)), str(j * (40 if n == 9 else 1)), font=F(g['font'], g['size']), fill=g['color'], anchor='mm')
    for n in k['needles']: im.alpha_composite(L(n['art']).rotate(-(n['start'] + n['sweep'] * val[n['what']]), Image.BICUBIC))
    d = ImageDraw.Draw(im)
    for t in k['texts']:
        s = dict(speed=str(speed), unit='KM/H', gear=str(gear), rpm=f'{int(rpm * 8000 / 10) * 10}').get(t['what'], t['what'])
        if t['font'] == 'seg':
            for j, ch in enumerate(s[::-1]): z = t['size'] * 2; q = L('seg' + ch).resize((int(z * .6), z)); q = Image.merge('RGBA', (*[Image.new('L', q.size, int(t['color'][c:c + 2], 16)) for c in (1, 3, 5)], q.getchannel('A'))); im.alpha_composite(q, (int(t['x'] * 2 - (j + 1) * z * .625), int(t['y'] * 2 - z / 2)))
        else: d.text((t['x'] * 2, t['y'] * 2), s, font=F(t['font'], t['size']), fill=t['color'], anchor={3: 'lm', 4: 'mm', 5: 'rm'}[t['align']])
    return im
def plan(size, road='#cdd2d8', wide='#facd5a', block='#262b33'):
    p = Image.new('RGBA', (900, 900), block); d = ImageDraw.Draw(p)
    for x, w, big in ((70, 30, 0), (260, 30, 0), (450, 46, 1), (640, 30, 0), (830, 30, 0)): d.rectangle([x - w, 0, x + w, 900], fill=wide if big else road)
    for y, w, big in ((60, 46, 1), (300, 30, 0), (520, 30, 0), (780, 46, 1)): d.rectangle([0, y - w, 900, y + w], fill=wide if big else road)
    return p.rotate(22, Image.BICUBIC).crop((150, 150, 750, 750)).resize((size, size))
def chart(k):
    m = k['map']; L = lambda n: Image.open(OUT / f'{n}.png').convert('RGBA'); im = Image.new('RGBA', (800, 800)); c = [int(m['tint'][q:q + 2], 16) / 255 for q in (1, 3, 5)]; p = plan(800); p = Image.merge('RGBA', (*[ch.point(lambda v, z=z: int(v * z)) for ch, z in zip(p.split(), c)], L(m['hole']).getchannel('A'))); im.alpha_composite(p); I = lambda n, x, y, z: im.alpha_composite(Image.open(ROOT / f'UI/{n}.png').convert('RGBA').resize((z, z)), (x - z // 2, y - z // 2))
    I('icons/hospital', 270, 250, 72); I('icons/school', 560, 500, 72); I('icons/pin', 590, 270, 84); I('you', 400, 400, 84); im.alpha_composite(L(m['frame'])); return im
if __name__ == '__main__':
    CW, CH = 960, 470; sheet = Image.new('RGB', (CW * 2 + 30, (CH + 10) * 5 + 10), '#0e1014'); bg = Image.open('/tmp/shots/unity-day-street.jpg').convert('RGB'); s = 1920 / bg.width; bg = bg.resize((1920, int(bg.height * s))); y0 = 380
    big = ImageFont.truetype(str(FONTS / 'inter-bold.otf'), 34)
    for n, k in enumerate(S):
        c = bg.crop((480, y0, 480 + CW, y0 + CH)).convert('RGBA')
        if k['id'] == 'rebel':
            h = Image.open('/tmp/shots/hud-design.jpg').convert('RGB'); c.paste(h.crop((0, 670, 400, 1080)), (10, 55)); c.paste(h.crop((1412, 670, 1920, 1080)), (450, 55))
        else:
            c.alpha_composite(chart(k).resize((400, 400), Image.LANCZOS), (4, 26)); g = show(k).resize((k['w'], k['h']), Image.LANCZOS); c.alpha_composite(g, (CW - 30 - k['w'] - (380 - k['w'] if k['w'] < 380 else 0) // 2, 45 + (380 - k['h']) // 2)); d = ImageDraw.Draw(c); f = ImageFont.truetype(str(next(FONTS.glob(k['labelFont'] + '.*tf'))), k['labelSize']); lw = f.getlength('METRO CENTRAL'); d.rounded_rectangle([204 - lw / 2 - 14, 400, 204 + lw / 2 + 14, 434], 6, fill=k['plate']); d.text((204, 417), 'METRO CENTRAL', font=f, fill=k['labelColor'], anchor='mm')
        d = ImageDraw.Draw(c); t = f"{n + 1}  {k['name']}"; d.rounded_rectangle([CW / 2 - 100, 10, CW / 2 + 100, 60], 8, fill='#0e1014'); d.text((CW / 2, 35), t, font=big, fill='#ffffff', anchor='mm'); sheet.paste(c.convert('RGB'), (10 + (n % 2) * (CW + 10), 10 + n // 2 * (CH + 10)))
    sheet.save('/tmp/shots/hud-styles.jpg', quality=90)

"""The island's road plan, traced from the design map (pixels of its 1672 x 941 picture)."""
import numpy as np
P = lambda s: [tuple(float(v) for v in p.split(',')) for p in s.split()]
WEST, EAST = 245, 1505                      # the main island's ends in the picture
HIGHWAY = {
 'sunset': P('700,270 685,276 550,276 425,272 332,250 317,230 321,208 345,192 350,165 350,142 375,132 410,145 480,165 507,168'),
 'summit': P('507,168 530,143 580,125 602,108 612,76 640,60 680,45 720,36 775,40 830,33 870,30 900,40 925,55 940,80 935,100 915,122 900,134 896,168 880,190 840,208 790,217 760,232 742,252 700,270'),
 'west': P('507,168 512,190 540,215 552,236 548,275 560,300 600,326 650,350 680,355 735,355 788,355 850,355 872,350'),
 'ring': P('700,270 680,300 670,345 678,375 710,405 750,425 800,428 860,425 905,410 940,375'),
 'ring east': P('872,350 872,300 855,270 820,258 780,255 742,252'),
 'forest coast': P('905,130 960,132 980,112 986,95 1010,78 1050,70 1085,49 1110,48 1165,65 1190,90 1230,118 1260,140 1277,165 1272,190 1285,225 1302,254 1330,282'),
 'lake': P('760,232 830,240 900,235 960,238 1000,253 1060,255 1110,245 1150,220 1180,214 1215,228 1245,260 1275,280 1330,282 1370,290 1400,315 1407,345 1392,368 1360,395 1320,420 1270,435 1210,425 1120,410 1080,395 1040,375 940,374 872,350'),
 'velocity': P('872,326 1010,327 1060,303 1150,299 1230,284 1293,297 1316,322 1320,360 1392,368'),
 'ravenwood': P('595,322 525,338 460,342 440,360 400,375 383,395 390,420 420,455 440,475 470,505 500,530 540,540 600,538 640,533 660,535 700,550 740,575 788,586 860,590'),
 'fortress road': P('860,590 940,592 1000,605 1060,622 1130,640 1200,660 1230,690 1260,730 1290,758 1330,768'),
 'spine': P('788,355 788,440 788,520 788,586 788,640'),
 'uni link': P('640,533 680,505 715,465 718,440 735,420'),
 'dust': P('788,478 860,478 910,478 950,485 1040,493 1080,500 1110,514 1145,512 1180,490 1220,482 1300,485 1340,468 1370,458 1352,425 1340,408'),
}
CITY = {
 'grid v1': P('735,268 735,420'), 'grid v2': P('760,240 760,425'), 'grid v3': P('820,258 820,545'), 'grid v4': P('850,270 850,425'), 'grid v0': P('705,290 705,395'),
 'grid h1': P('690,300 872,300'), 'grid h2': P('672,326 872,326'), 'grid h3': P('680,385 900,385'), 'south': P('945,485 900,525 860,545 788,545 720,540 700,550'), 'east block': P('945,375 945,485'), 'mid block': P('905,410 912,478'),
 'palm main': P('310,605 380,602 460,606 560,610 610,612 655,622'), 'palm west': P('300,650 298,615 310,605'), 'palm beach': P('300,650 370,650 450,658 480,680 545,682 600,670 650,632 700,615 788,608'),
 'palm north': P('388,548 460,557 560,560 590,570 592,590 640,600 655,622'), 'palm v1': P('460,557 455,606 450,658'), 'palm v2': P('540,560 542,610 545,682'), 'palm point': P('510,682 512,720 535,745 560,750 585,725 580,672'),
 'harbor h1': P('700,615 720,650 700,690 760,735 830,790'), 'harbor h2': P('740,640 800,640 890,625'), 'harbor h3': P('745,670 810,715 880,765'), 'harbor v1': P('830,608 830,725'), 'harbor v2': P('880,612 885,690 860,735'),
 'pit road': P('1230,284 1227,293 1230,300'), 'pit road south': P('1200,388 1203,400 1210,425'),
 'campus': P('420,455 530,455 540,500 580,508 640,485 655,455 640,430 590,428 530,428 530,455'),
}
COAST = {'west point': P('383,395 330,412 335,432 385,468 393,500 388,548 380,602'), 'cliffs': P('430,270 430,240 415,210 425,195 410,170 410,145')}
MOUNTAIN = {'skyline': P('602,120 650,128 700,130 740,145 775,170 830,175 860,150 900,134'), 'village': P('612,122 615,150 650,175 700,175 716,150 700,130'), 'descent': P('775,170 785,195 790,217')}
DIRT = {
 'forest trail': P('896,168 925,185 912,172 945,145 975,130 1040,115 1100,100 1160,110 1166,135 1200,162 1195,185 1272,190'), 'lake trail': P('925,185 945,215 985,232 1000,253'), 'ridge trail': P('1195,185 1140,196 1110,245'),
 'dunes west': P('1000,605 990,560 992,520 1030,505 1040,530 1075,550 1080,585 1050,602 1060,622'), 'dunes mid': P('1080,585 1130,605 1175,605 1180,570 1160,535 1145,512'), 'dunes south': P('1205,660 1220,640 1255,635 1270,615 1320,612 1345,603 1368,590 1400,580 1398,540 1360,512 1320,500 1300,485'), 'dunes east': P('1370,458 1390,490 1410,500 1412,520 1398,540'),
}
CIRCUIT = {'velocity circuit': P('1090,350 1105,320 1160,310 1230,300 1275,312 1286,340 1262,372 1200,388 1135,392 1100,380 1090,350'), 'fortress ring': P('1330,768 1322,752 1345,735 1395,725 1440,722 1485,745 1490,790 1455,820 1400,830 1360,825 1330,795 1330,768')}
KINDS = {'Highways': HIGHWAY, 'City roads': CITY, 'Coastal roads': COAST, 'Mountain roads': MOUNTAIN, 'Off-road trails': DIRT, 'Race circuits': CIRCUIT}

def smooth(pts, per=12):
    p = np.array(pts, float)
    if len(p) < 3: return np.linspace(p[0], p[-1], per + 1)
    loop = np.allclose(p[0], p[-1]); q = np.vstack([p[-2] if loop else 2 * p[0] - p[1], p, p[1] if loop else 2 * p[-1] - p[-2]]); out = []
    for i in range(1, len(q) - 2):
        a, b, c, d = q[i - 1:i + 3]
        for t in np.linspace(0, 1, per, endpoint=False): out.append(.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3))
    return np.array([*out, p[-1]])
length = lambda pts: np.linalg.norm(np.diff(smooth(pts), axis=0), axis=1).sum()

if __name__ == '__main__':
    import cv2, sys
    im = cv2.imread(sys.argv[1]); H, W = im.shape[:2]
    for km in (26, 13, 9):
        k = km / (EAST - WEST); t = {n: sum(length(p) for p in g.values()) * k for n, g in KINDS.items()}
        print(km, 'km wide:', {n: round(v, 1) for n, v in t.items()}, 'total', round(sum(t.values())), 'km; end to end at 200 km/h', round(km / 200 * 60, 1), 'min; summit', round(length(HIGHWAY['summit']) * k, 1))
    # land: what is not the picture's blue-green sea
    hsv = cv2.cvtColor(im, cv2.COLOR_BGR2HSV); sea = ((hsv[..., 0] > 88) & (hsv[..., 0] < 122) & (hsv[..., 1] > 110) & (hsv[..., 2] < 200)).astype(np.uint8); land = 1 - sea; land[:, :215] = 0; land[:70, 1290:] = 0; land[860:, 1540:] = 0; land[:12] = 0; land[875:, :1000] = 0; land[60:165, 1590:] = 0
    land = cv2.morphologyEx(cv2.morphologyEx(land, cv2.MORPH_CLOSE, np.ones((9, 9))), cv2.MORPH_OPEN, np.ones((5, 5))); n, lab, st, _ = cv2.connectedComponentsWithStats(land); keep = np.isin(lab, [i for i in range(1, n) if st[i, 4] > 1500]).astype(np.uint8)
    holes, lab, st, _ = cv2.connectedComponentsWithStats(1 - keep); 
    for i in range(1, holes):
        if st[i, 4] < 900: keep[lab == i] = 1
    print('land', round(keep.sum() * (26 / (EAST - WEST)) ** 2), 'km2 at 26 km')
    S = 2; img = np.zeros((H * S, W * S, 3), np.uint8); img[:] = (74, 48, 18); m = cv2.resize(keep * 255, (W * S, H * S), interpolation=cv2.INTER_CUBIC) > 127; base = cv2.resize(cv2.GaussianBlur(im, (0, 0), 5), (W * S, H * S)); img[m] = (base[m] * .55 + 18).astype(np.uint8)
    cs, _ = cv2.findContours(m.astype(np.uint8), cv2.RETR_EXTERNAL, cv2.CHAIN_APPROX_NONE); cv2.drawContours(img, cs, -1, (150, 200, 220), 3, cv2.LINE_AA)
    look = {'Off-road trails': ((90, 170, 225), 4), 'City roads': ((190, 190, 190), 4), 'Coastal roads': ((240, 240, 240), 6), 'Mountain roads': ((190, 90, 255), 6), 'Highways': ((60, 170, 255), 9), 'Race circuits': ((200, 215, 60), 9)}
    for n, (c, w) in look.items():
        for p in KINDS[n].values(): q = [np.round(smooth(p) * S * 16).astype(np.int32)]; cv2.polylines(img, q, False, (20, 20, 20), w + 5, cv2.LINE_AA, 4); cv2.polylines(img, q, False, c, w, cv2.LINE_AA, 4)
    from PIL import Image, ImageDraw, ImageFont
    pic = Image.fromarray(img[..., ::-1]); d = ImageDraw.Draw(pic); f = lambda s: ImageFont.truetype(str(__import__('pathlib').Path(__file__).parents[1] / 'intro/fonts/anton.ttf'), s)
    for t, x, y in (('GOLDEN HOUR CLIFFS', 405, 222), ('VARDHAN PEAK', 770, 95), ('MONSOON FOREST', 1060, 165), ('NEON DOWNTOWN', 790, 312), ('RAJAN VARDHAN CIRCUIT', 1188, 345), ('MEERA HILL UNIVERSITY', 545, 405), ('OLD TOWN', 430, 625), ('THE HARBOUR', 790, 690), ('INDUSTRIAL EAST', 1230, 552), ('THE ISLAND', 1410, 775)):
        b = d.textbbox((0, 0), t, font=f(34)); w = b[2] - b[0]; d.rectangle([x * S - w / 2 - 14, y * S - 26, x * S + w / 2 + 14, y * S + 26], fill=(16, 14, 20)); d.text((x * S, y * S), t, font=f(34), fill=(255, 255, 255), anchor='mm')
    x, y = 60, 560
    d.text((x, y - 90), 'NEVER LIFT: REBELS', font=f(54), fill=(255, 46, 136)); d.text((x, y - 20), 'ROAD PLAN', font=f(34), fill=(255, 255, 255))
    for i, (n, (c, w)) in enumerate(reversed(look.items())): yy = y + 60 + i * 52; d.line([x, yy, x + 60, yy], fill=c[::-1], width=w + 2); d.text((x + 80, yy), n, font=f(28), fill=(255, 255, 255), anchor='lm')
    pic.save(sys.argv[2], quality=90)

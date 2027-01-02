"""Paints the island from the road plan: the picture for the map screen, the lie of the land for later, and
world.json with every road and place.      python3 tools/unity/world/paint_map.py"""
import json, math, random
from pathlib import Path
import cv2, numpy as np
from roads import KINDS, WEST, EAST, smooth, P
HERE = Path(__file__).parent; OUT = HERE.parents[2] / 'UnityGame/Assets/Game/Resources/World'; OUT.mkdir(parents=True, exist_ok=True)
W, H = 1672, 941; S = 4096 / W; BW, BH = 4096, int(H * S); METRES = 13000 / (EAST - WEST)
rng = np.random.default_rng(8); rnd = random.Random(8)
im = cv2.imread(str(HERE / 'design.png'))

# ------------------------------------------------------------------ land, from the design's sea colour
hsv = cv2.cvtColor(im, cv2.COLOR_BGR2HSV); sea = (hsv[..., 0] > 88) & (hsv[..., 0] < 122) & (hsv[..., 1] > 110) & (hsv[..., 2] < 200); land = (~sea).astype(np.uint8)
for y0, y1, x0, x1 in ((0, 941, 0, 215), (0, 70, 1290, W), (860, 941, 1540, W), (0, 12, 0, W), (875, 941, 0, 1000), (60, 165, 1590, W)): land[y0:y1, x0:x1] = 0
land = cv2.morphologyEx(cv2.morphologyEx(land, cv2.MORPH_CLOSE, np.ones((9, 9))), cv2.MORPH_OPEN, np.ones((5, 5))); n, lab, st, _ = cv2.connectedComponentsWithStats(land); land = np.isin(lab, [i for i in range(1, n) if st[i, 4] > 1500]).astype(np.uint8)
n, lab, st, _ = cv2.connectedComponentsWithStats(1 - land)
for i in range(1, n):
    if st[i, 4] < 200000: land[lab == i] = 1
poly = lambda *a: np.array(P(' '.join(a)), np.float32)
LAKES = [smooth(P('940,262 975,262 1000,285 1030,272 1062,262 1050,280 1020,300 985,312 958,296 940,262')), smooth(P('1070,425 1100,432 1118,445 1100,462 1072,466 1058,445 1070,425')), smooth(P('1065,205 1085,202 1108,212 1100,222 1072,220 1065,205'))]
up = lambda a, k=cv2.INTER_CUBIC: cv2.resize(a.astype(np.float32), (BW, BH), interpolation=k)
L = cv2.GaussianBlur(up(cv2.GaussianBlur(land.astype(np.float32), (0, 0), 1.3)), (0, 0), 2.2)
def noise(s, o=4):
    out = np.zeros((BH, BW), np.float32); a = 1; t = 0
    for i in range(o): k = max(2, int(s / 2 ** i)); out += a * cv2.resize(rng.random((BH // k + 3, BW // k + 3)).astype(np.float32), (BW, BH), interpolation=cv2.INTER_CUBIC); t += a; a *= .55
    return out / t
L = L + (noise(26, 3) - .5) * .28 * ((L > .1) & (L < .9)); mask = (L > .5).astype(np.uint8)
lake = np.zeros((BH, BW), np.uint8)
for p in LAKES: cv2.fillPoly(lake, [np.round(p * S).astype(np.int32)], 1)
mask[lake > 0] = 0
inland = cv2.distanceTransform(mask, cv2.DIST_L2, 5) / S; off = cv2.distanceTransform(1 - mask, cv2.DIST_L2, 5) / S       # design pixels to the shore, both ways
yy, xx = np.mgrid[0:BH, 0:BW].astype(np.float32) / S
def area(points, soft=10): m = np.zeros((BH, BW), np.float32); cv2.fillPoly(m, [np.round(poly(points) * S).astype(np.int32)], 1.); return cv2.GaussianBlur(cv2.resize(m, (BW // 4, BH // 4)), (0, 0), soft * S / 4) if False else cv2.resize(cv2.GaussianBlur(cv2.resize(m, (BW // 4, BH // 4), interpolation=cv2.INTER_AREA), (0, 0), max(.5, soft * S / 4)), (BW, BH))
METRO = '665,245 880,245 965,325 1060,308 1078,385 1000,402 962,492 905,560 700,560 690,420 655,340'; PALM = '238,615 300,588 385,538 560,543 662,600 645,640 592,690 560,755 515,735 470,690 300,662 240,652'
HARBOR = '655,612 985,612 985,840 655,840'; FORT = '1345,732 1440,720 1488,745 1492,792 1452,822 1395,832 1355,822 1332,770'; VELO = '1062,298 1300,284 1322,330 1300,390 1200,408 1100,404 1062,370'; RAVEN = '430,440 660,420 668,490 580,515 480,510'; VILLAGE = '615,122 712,128 718,168 650,176 616,152'
metro, palm, harbor, fort, velo, raven, village = (area(a, s) for a, s in ((METRO, 9), (PALM, 7), (HARBOR, 3), (FORT, 4), (VELO, 5), (RAVEN, 8), (VILLAGE, 5)))
sand = ((hsv[..., 0] > 8) & (hsv[..., 0] < 24) & (hsv[..., 2] > 110)).astype(np.float32); sand[:455] = 0; sand[:, :980] = 0; sand[700:] = 0; desert = np.clip(up(cv2.GaussianBlur(sand, (0, 0), 13)) * 1.9 - .35, 0, 1)

# ------------------------------------------------------------------ the lie of the land, metres
peak = lambda x, y, r, h: h * np.exp(-(((xx - x) ** 2 + (yy - y) ** 2) / r ** 2))
ridge = 1 - np.abs(noise(230, 5) * 2 - 1); hills = noise(300, 4)
height = 6 + 46 * (1 - np.exp(-inland / 55)) * hills + peak(770, 66, 78, 430) * (.62 + .55 * ridge) + peak(850, 100, 80, 120) * ridge + peak(660, 75, 70, 110) * ridge + peak(1110, 120, 130, 110) * ridge + peak(380, 190, 70, 70) * ridge + peak(1260, 560, 150, 60) * ridge + peak(1410, 775, 60, 90) + peak(1100, 820, 60, 60) * ridge
flat = np.clip(metro + palm + harbor * 1.2 + velo + raven * .7, 0, 1); height = height * (1 - flat * .82) + 7 * flat; height = height * np.clip(inland / 7, 0, 1) ** .7 - np.clip(off, 0, 60) * .8 * (mask == 0)
cv2.imwrite(str(HERE / 'height.png'), np.clip((cv2.resize(height, (2048, BH // 2), interpolation=cv2.INTER_AREA) + 60) * 90, 0, 65535).astype(np.uint16))
gx, gy = cv2.Sobel(cv2.GaussianBlur(height, (0, 0), 1.6), cv2.CV_32F, 1, 0) / 8, cv2.Sobel(cv2.GaussianBlur(height, (0, 0), 1.6), cv2.CV_32F, 0, 1) / 8
light = np.clip(1 + (-gx * .8 - gy * .6) * .30, .45, 1.6)

# ------------------------------------------------------------------ paint (BGR)
c3 = lambda r, g, b: np.array([b, g, r], np.float32)
def mix(a, b, t): return a + (b - a) * t[..., None]
grain = noise(5, 2); mid = noise(60, 4); fine = noise(14, 3)
img = mix(np.broadcast_to(c3(96, 128, 62), (BH, BW, 3)).astype(np.float32).copy(), c3(130, 146, 78), np.clip(mid * 2 - .6, 0, 1))
wood = np.clip((noise(120, 4) * .6 + noise(22, 3) * .4 - .46) * 9, 0, 1) * np.clip(1 - flat * 1.4, 0, 1) * (1 - desert) * np.clip(inland / 9 - .6, 0, 1)
trees = np.clip((fine + grain - .78) * 5, 0, 1); img = mix(img, c3(38, 66, 38), wood * .92); img = mix(img, c3(74, 106, 54), wood * trees * .75)
img = mix(img, c3(206, 164, 104), desert); img = mix(img, c3(176, 128, 78), desert * np.clip((noise(40, 3) + np.sin(xx * .35 + yy * .2 + mid * 14) * .12 - .5) * 4, 0, 1) * .7)
rock = np.clip((height - 150) / 90 + (ridge - .6), 0, 1) * (height > 105); img = mix(img, c3(112, 108, 104), rock); img = mix(img, c3(240, 244, 250), np.clip((height - 265) / 55 + (ridge - .72) * 1.6, 0, 1) * (height > 200))
img = mix(img, c3(116, 116, 118), np.clip(metro * .95 + harbor * 1.1 + velo * .55 + fort * .65 + village * .5, 0, 1)); img = mix(img, c3(150, 142, 122), palm * .75)
beach = np.clip(1.25 - inland / 5.5, 0, 1) * (1 - np.clip(harbor * 2, 0, 1)) * np.clip(noise(70, 2) * 3 - .55, .25, 1); img = mix(img, c3(228, 206, 156), beach)
bare = mix(np.where(mask[..., None] > 0, mix(img, c3(104, 122, 74), np.clip(metro * .75 + fort * .5 + palm * .55, 0, 1) * (.55 + .45 * mid)), c3(150, 140, 108)[None, None]), c3(40, 70, 74), np.clip((off - 3) / 14, 0, 1)) * (.9 + .2 * grain[..., None])      # the ground itself, for driving on: no roads, houses or shadows
cv2.imwrite(str(OUT / 'ground.jpg'), np.clip(bare, 0, 255).astype(np.uint8), [cv2.IMWRITE_JPEG_QUALITY, 88])
z = lambda a: cv2.resize(a.astype(np.float32), (W, H), interpolation=cv2.INTER_AREA); np.savez_compressed(HERE / 'fields.npz', height=z(height), wood=z(wood), metro=z(metro), palm=z(palm), harbor=z(harbor), fort=z(fort), velo=z(velo), raven=z(raven), village=z(village), desert=z(desert), water=z(mask == 0), inland=z(inland))
img *= light[..., None] * (.93 + .14 * grain[..., None])
deep = np.clip(off / 34, 0, 1) ** .6; water = mix(np.broadcast_to(c3(70, 176, 180), (BH, BW, 3)).astype(np.float32).copy(), c3(14, 62, 92), deep); water = mix(water, c3(8, 40, 66), np.clip(off / 170, 0, 1)); water *= (.94 + .12 * noise(9, 3))[..., None]; foam = np.clip(1 - np.abs(off - 1.6 - 1.6 * mid) / .9, 0, 1) * (lake == 0); water = mix(water, c3(235, 246, 246), foam * .75)
img = np.where(mask[..., None] > 0, img, water)

# ------------------------------------------------------------------ roads as a mask, then buildings between them
line = lambda p: [np.round(np.asarray(p) * S * 16).astype(np.int32)]
near = np.full((BH, BW), 255, np.uint8)
for g in KINDS.values():
    for p in g.values(): cv2.polylines(near, line(smooth(p)), False, 0, 9, cv2.LINE_8, 4)
gap = cv2.distanceTransform(near, cv2.DIST_L2, 3)
small = near.copy()
def streets(region, step, turn, col=(120, 122, 126)):               # the little streets nobody races on
    a = math.radians(turn); c, s = math.cos(a), math.sin(a); m = (region > .55) & (mask > 0) & (inland > 3); u, v = (xx * c + yy * s) % step, (-xx * s + yy * c) % (step * 1.35); lines = m & ((u < .75) | (v < .75)); img[lines] = img[lines] * .25 + np.array(col, np.float32) * .75; small[lines] = 0
streets(metro, 13, 0); streets(palm, 14, 3); streets(fort, 13, 0); streets(village, 10, 20); streets(raven * 1.2, 24, -5)
gap2 = cv2.distanceTransform(small, cv2.DIST_L2, 3)
sheet = np.clip(img, 0, 255).astype(np.uint8)
def blocks(region, pitch, lo, hi, tall, tones, turn=0, fill=.8):
    ys, xs = np.where(region[::8, ::8] > .6); 
    if not len(ys): return
    a = math.radians(turn); c, s = math.cos(a), math.sin(a); x0, x1, y0, y1 = xs.min() * 8, xs.max() * 8, ys.min() * 8, ys.max() * 8; spots = []
    for y in np.arange(y0 - 300, y1 + 300, pitch * S):
        for x in np.arange(x0 - 300, x1 + 300, pitch * S):
            px, py = int(((x - x0) * c - (y - y0) * s) + x0 + rnd.uniform(-2, 2)), int(((x - x0) * s + (y - y0) * c) + y0 + rnd.uniform(-2, 2))
            if not (8 < px < BW - 8 and 8 < py < BH - 8) or region[py, px] < .6 or mask[py, px] == 0 or inland[py, px] < 3 or rnd.random() > fill: continue
            r = min(gap2[py, px] * 1.0, hi * S); 
            if r > lo * S: spots.append((px, py, r))
    for px, py, r in spots:
        w, h = r * rnd.uniform(.72, .98), r * rnd.uniform(.72, .98); q = np.array([(-w, -h), (w, -h), (w, h), (-w, h)]) @ np.array([[c, s], [-s, c]]); q = q * .72 + (px, py); t = tall * rnd.uniform(.4, 1.3) * S; tone = np.array(rnd.choice(tones), float) * rnd.uniform(.85, 1.1)
        shadow = np.concatenate([q, q + (t * .8, t * .5)]); hull = cv2.convexHull(shadow.astype(np.float32)).astype(np.int32); box = cv2.boundingRect(hull); X, Y, ww, hh = box; X, Y = max(X, 0), max(Y, 0); view = sheet[Y:Y + hh, X:X + ww]; m = np.zeros(view.shape[:2], np.uint8); cv2.fillPoly(m, [hull - (X, Y)], 255); view[m > 0] = (view[m > 0] * .5).astype(np.uint8)
        cv2.fillPoly(sheet, [np.round(q * 16).astype(np.int32)], tone[::-1].tolist(), cv2.LINE_AA, 4); cv2.polylines(sheet, [np.round(q * 16).astype(np.int32)], True, (tone[::-1] * .62).tolist(), 1, cv2.LINE_AA, 4)
grey = [(176, 178, 182), (150, 156, 164), (120, 132, 146), (196, 190, 178), (98, 108, 122)]
blocks(metro, 7, .9, 3.6, 5.5, grey); core = np.clip(1.25 - np.hypot((xx - 788) / 85, (yy - 335) / 95), 0, 1); blocks(np.where(core > .35, 1, 0).astype(np.float32), 11, 1.4, 5, 13, [(92, 120, 150), (70, 92, 122), (150, 160, 170), (60, 70, 90)])
blocks(palm, 6.5, .8, 2.6, 2, [(214, 196, 170), (206, 172, 146), (196, 120, 92), (224, 220, 210)], 3); blocks(harbor, 9, 1.2, 4.2, 3, [(150, 152, 156), (176, 90, 66), (72, 112, 150), (190, 170, 90), (120, 124, 128)], 33); blocks(fort, 8, 1, 4, 4, [(110, 104, 100), (90, 88, 90)]); blocks(village, 5, .7, 2.2, 2, [(168, 84, 62), (206, 196, 180)], 20); blocks(raven * 1.1, 13, 1.2, 4.5, 3, [(168, 96, 74), (190, 176, 150)], -5, .5)

LOOK = {'Off-road trails': (3.0, 1.0, (120, 166, 206), (70, 100, 130)), 'City roads': (3.4, 1.6, (128, 126, 124), (74, 70, 68)), 'Coastal roads': (5, 2, (150, 148, 146), (225, 232, 236)), 'Mountain roads': (5, 2, (140, 138, 136), (225, 232, 236)), 'Highways': (8.5, 3, (92, 88, 86), (222, 232, 238)), 'Race circuits': (11, 3, (60, 56, 56), (60, 50, 220))}
for k, (w, e, col, rim) in LOOK.items():
    for p in KINDS[k].values(): cv2.polylines(sheet, line(smooth(p)), False, rim, int(w + e + .5), cv2.LINE_AA, 4)
    for p in KINDS[k].values(): cv2.polylines(sheet, line(smooth(p)), False, col, int(w), cv2.LINE_AA, 4)
for p in KINDS['Highways'].values(): cv2.polylines(sheet, line(smooth(p)), False, (70, 200, 240), 1, cv2.LINE_AA, 4)
def ground(x, y, w, h, turn=0, track=True):                         # a sports ground
    q = lambda a, b: np.round(cv2.boxPoints(((x * S, y * S), (a * S, b * S), turn)) * 16).astype(np.int32)
    if track: cv2.ellipse(sheet, (int(x * S), int(y * S)), (int(w * .78 * S), int(h * .92 * S)), turn, 0, 360, (62, 84, 190), -1, cv2.LINE_AA)
    cv2.fillPoly(sheet, [q(w, h)], (60, 150, 72), cv2.LINE_AA, 4); cv2.polylines(sheet, [q(w * .9, h * .86)], True, (235, 245, 240), 1, cv2.LINE_AA, 4); cv2.circle(sheet, (int(x * S), int(y * S)), int(h * .17 * S), (235, 245, 240), 1, cv2.LINE_AA)
for g in ((608, 455, 34, 17, 0), (560, 625, 16, 9, 3), (935, 440, 20, 11, 0), (668, 162, 10, 6, 20)): ground(*g)
cv2.imwrite(str(OUT / 'island.jpg'), sheet, [cv2.IMWRITE_JPEG_QUALITY, 90]); cv2.imwrite('/tmp/map/island_small.jpg', cv2.resize(sheet, (1672, 941), interpolation=cv2.INTER_AREA)); cv2.imwrite('/tmp/map/island_metro.jpg', sheet[int(225 * S):int(720 * S), int(640 * S):int(1160 * S)])

# ------------------------------------------------------------------ places
PLACES = [l.split('|') for l in '''area|Neon Downtown|788|326
area|Vardhan Peak|768|92
area|Monsoon Forest|1060|160
area|Golden Hour Cliffs|390|222
area|Old Town|420|628
area|The Harbour|790|700
area|Industrial East|1235|560
area|Rajan Vardhan Circuit|1188|348
area|Meera Hill|540|440
area|The Island|1412|778
boss|Island Gate|1330|768
boss|Summit Pass|830|33
boss|The Docks|830|725
boss|Old Town Point|560|750
circuit|Rajan Vardhan Circuit|1105|320
circuit|Island Circuit|1455|820
street|Neon Mile|680|300
street|Metro Pillars Run|788|478
street|Old Town Slashes|560|610
street|Dockside Dash|760|735
street|Lakeside Sprint|1110|245
street|Golden Hour Dash|425|272
drag|Industrial Strip|1220|482
drag|Causeway Drag|1245|710
offroad|Forest Trail|1100|100
offroad|Dune Rally|1175|605
offroad|Ridge Trail|1140|196
hospital|Port Vardhan General|705|330
hospital|Old Town Hospital|592|590
hospital|Circuit Medical Centre|1020|350
hospital|Peak Rescue Post|700|130
school|Downtown High School|850|400
school|Old Town School|400|575
school|Harbour Primary School|890|640
university|Meera Hill University|500|480
ground|Meera Hill Stadium|608|455
ground|Downtown Ground|935|440
ground|Old Town Ground|560|632
ground|Village Green|668|162
police|Port Vardhan Police HQ|830|290
police|Old Town Police|455|580
police|East Highway Patrol|1352|425
police|Harbour Police|710|655
fire|Downtown Fire Station|760|400
fire|Old Town Fire Station|520|590
garage|Vardhan Garage|735|385
garage|Old Town Garage|350|625
garage|Industrial Garage|1398|500
garage|Forest Garage|1050|240
cars|Ria's Cars|872|300
cars|Island Motors|1460|745
bikes|Nightjar Bikes|940|374
bikes|Coast Bikes|335|432
fuel|Westway Fuel|550|276
fuel|Lake Fuel|1060|255
fuel|Industrial Fuel|1110|514
fuel|South Highway Fuel|1000|605
fuel|Old Town Fuel|640|640
mall|Neon Mall|905|345
mall|Old Town Market|450|658
safe|Meera's safe house|330|412
safe|Factory safe house|1035|640
safe|Dev's safe house|720|540
photo|Sunset Lighthouse|375|105
photo|Peak Viewpoint|935|80
photo|Forest Lookout|1215|108
photo|The Neon Tower|768|300
port|Port Vardhan Docks|800|770
port|Old Town Pier|430|712'''.split('\n')]
data = dict(width=W, height=H, metresPerPixel=round(METRES, 4), cityX=788, cityY=350, places=[dict(kind=k, name=n, x=float(x), y=float(y)) for k, n, x, y in PLACES],
            roads=[dict(kind=k, name=n, points=[round(float(v), 1) for q in smooth(p, 5) for v in q]) for k, g in KINDS.items() for n, p in g.items()])
(OUT / 'world.json').write_text(json.dumps(data)); print(len(PLACES), 'places', len(data['roads']), 'roads', sheet.shape)

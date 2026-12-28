"""Build the trackside kit: grandstand and crowd, start gantry, light tower, marshal post,
tyre wall, tents, cones, boards and flags.

    blender -b --python tools/blender/build_circuit_kit.py        (or: python3 with the bpy module)

Writes public/models/kit/circuit_kit.glb (one root node per piece, named Kit_*) and the board
artwork public/textures/boards.jpg. The game places the pieces (src/game/effects/trackside.js).
Metres, Blender axes: +X along the road, +Y away from it, +Z up; the front of a piece is y = 0.
"""
import math
import random
from pathlib import Path

import bpy  # first: the bpy module provides bmesh and mathutils
import bmesh
from mathutils import Matrix, Vector
from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / "public" / "models" / "kit" / "circuit_kit.glb"
BOARDS = ROOT / "public" / "textures" / "boards.jpg"
random.seed(4)

# ------------------------------------------------------------------ board artwork: 4 x 4 cells
# Invented names only: no real brands.
CELL = (512, 128)
ADS = [("ZENITH TYRES", "#111111", "#ffd21f"), ("VOLT ENERGY", "#0b2b16", "#c8ff2e"), ("NOVA", "#ffffff", "#e0123f"), ("MERIDIAN LEAGUE", "#e83e2d", "#ffffff"),
       ("ORBIT TELECOM", "#1c2bd6", "#ffffff"), ("HALO AUDIO", "#0c0c10", "#ff7a1a"), ("KESTREL FUEL", "#ffffff", "#0b6b3a"), ("AURA LUBRICANTS", "#00262a", "#31f0ff"),
       ("IRONWORKS", "#262b30", "#f1f1f1"), ("SALTGATE PORT", "#0e4a63", "#ffffff"), ("TURBO ROAD LEAGUE", "#0f0f12", "#ff5a3c"), ("PIXEL INSURANCE", "#f4c20d", "#111111")]


def font(size):
    for name in ("/usr/share/fonts/truetype/liberation/LiberationSans-BoldItalic.ttf", "/usr/share/fonts/truetype/dejavu/DejaVuSans-BoldOblique.ttf", "/Library/Fonts/Arial Bold Italic.ttf", "/System/Library/Fonts/Supplemental/Arial Bold Italic.ttf"):
        if Path(name).exists():
            return ImageFont.truetype(name, size)
    return ImageFont.load_default()


def draw_boards():
    sheet = Image.new("RGB", (CELL[0] * 4, CELL[1] * 4), "#111111")
    d = ImageDraw.Draw(sheet)
    for i, (text, back, ink) in enumerate(ADS):
        x, y = (i % 4) * CELL[0], (i // 4) * CELL[1]
        d.rectangle([x, y, x + CELL[0], y + CELL[1]], fill=back)
        size = 100
        while d.textlength(text, font=font(size)) > CELL[0] - 70:
            size -= 2
        d.text((x + CELL[0] / 2, y + CELL[1] / 2), text, font=font(size), fill=ink, anchor="mm")
        d.rectangle([x, y + CELL[1] - 9, x + CELL[0], y + CELL[1]], fill=ink)
    y = 3 * CELL[1]
    for k in range(3):                       # corner arrows, pointing right
        x0 = k * 170
        d.rectangle([x0, y, x0 + 170, y + 128], fill="#d9201a")
        for s in (0, 80):
            d.polygon([(x0 + 14 + s, y + 12), (x0 + 46 + s, y + 12), (x0 + 84 + s, y + 64), (x0 + 46 + s, y + 116), (x0 + 14 + s, y + 116), (x0 + 52 + s, y + 64)], fill="#ffffff")
    for k, text in enumerate(("150", "100", "50")):
        x0 = 512 + k * 170
        d.rectangle([x0, y, x0 + 170, y + 128], fill="#f7f7f2")
        d.rectangle([x0 + 5, y + 5, x0 + 165, y + 123], outline="#d9201a", width=9)
        d.text((x0 + 85, y + 64), text, font=font(72), fill="#111111", anchor="mm")
    for k in range(16):                      # chequers
        for j in range(4):
            d.rectangle([1024 + k * 32, y + j * 32, 1056 + k * 32, y + j * 32 + 32], fill="#f2f2f2" if (k + j) % 2 else "#0d0d0d")
    d.rectangle([1536, y, 2048, y + 128], fill="#0a0c10")
    d.text((1792, y + 64), "MERIDIAN LEAGUE", font=font(52), fill="#ff5a3c", anchor="mm")
    BOARDS.parent.mkdir(parents=True, exist_ok=True)
    sheet.save(BOARDS, quality=90)


# ------------------------------------------------------------------ materials
MATS = {}


def mat(name, colour=(0.5, 0.5, 0.5), rough=0.6, metal=0.0, emit=None, vertex=False):
    if name in MATS:
        return MATS[name]
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    b = m.node_tree.nodes["Principled BSDF"]
    b.inputs["Base Color"].default_value = (*colour, 1)
    b.inputs["Roughness"].default_value = rough
    b.inputs["Metallic"].default_value = metal
    if emit:
        b.inputs["Emission Color"].default_value = (*emit[0], 1)
        b.inputs["Emission Strength"].default_value = emit[1]
    if vertex:
        v = m.node_tree.nodes.new("ShaderNodeVertexColor")
        v.layer_name = "Col"
        m.node_tree.links.new(v.outputs["Color"], b.inputs["Base Color"])
    MATS[name] = m
    return m


class Piece:
    """Collects geometry per material and turns into one node with one mesh."""

    def __init__(self, name):
        self.name = name
        self.bm = bmesh.new()
        self.uv = self.bm.loops.layers.uv.new("UVMap")
        self.col = self.bm.loops.layers.color.new("Col")
        self.mats = []

    def _finish(self, faces, material, colour=None, uv=None):
        if material not in self.mats:
            self.mats.append(material)
        index = self.mats.index(material)
        for f in faces:
            f.material_index = index
            for i, loop in enumerate(f.loops):
                loop[self.col] = (*(colour or (1, 1, 1)), 1)
                if uv and len(f.loops) == 4:
                    u0, v0, u1, v1 = uv
                    loop[self.uv].uv = [(u0, v0), (u1, v0), (u1, v1), (u0, v1)][i]
        return faces

    def box(self, centre, size, material, colour=None, turn=None):
        m = Matrix.Translation(centre) @ (turn or Matrix.Identity(4)) @ Matrix.Diagonal((*size, 1))
        made = bmesh.ops.create_cube(self.bm, size=1, matrix=m)
        return self._finish({f for v in made["verts"] for f in v.link_faces}, material, colour)

    def bar(self, a, b, radius, material, sides=6, colour=None):
        a, b = Vector(a), Vector(b)
        axis = b - a
        m = Matrix.Translation((a + b) / 2) @ axis.to_track_quat("Z", "Y").to_matrix().to_4x4()
        made = bmesh.ops.create_cone(self.bm, cap_ends=True, segments=sides, radius1=radius, radius2=radius, depth=axis.length, matrix=m)
        faces = {f for v in made["verts"] for f in v.link_faces}
        for f in faces:
            f.smooth = len(f.verts) == 4
        return self._finish(faces, material, colour)

    def cone(self, base, r1, r2, h, material, sides=14, colour=None):
        made = bmesh.ops.create_cone(self.bm, cap_ends=True, segments=sides, radius1=r1, radius2=r2, depth=h, matrix=Matrix.Translation(Vector(base) + Vector((0, 0, h / 2))))
        faces = {f for v in made["verts"] for f in v.link_faces}
        for f in faces:
            f.smooth = len(f.verts) == 4
        return self._finish(faces, material, colour)

    def ball(self, centre, radius, material, colour=None, squash=(1, 1, 1), detail=1):
        made = bmesh.ops.create_icosphere(self.bm, subdivisions=detail, radius=radius, matrix=Matrix.Translation(centre) @ Matrix.Diagonal((*squash, 1)))
        faces = {f for v in made["verts"] for f in v.link_faces}
        for f in faces:
            f.smooth = True
        return self._finish(faces, material, colour)

    def quad(self, corners, material, uv=(0, 0, 1, 1), colour=None):
        f = self.bm.faces.new([self.bm.verts.new(c) for c in corners])
        return self._finish([f], material, colour, uv)

    def truss(self, a, b, width, material, step=1.0):
        """A square lattice girder between two points."""
        a, b = Vector(a), Vector(b)
        axis = (b - a).normalized()
        side = axis.cross(Vector((0, 0, 1)) if abs(axis.z) < 0.9 else Vector((1, 0, 0))).normalized() * width / 2
        up = axis.cross(side).normalized() * width / 2
        rails = [side + up, side - up, -side - up, -side + up]
        for r in rails:
            self.bar(a + r, b + r, 0.035, material, 5)
        n = max(1, round((b - a).length / step))
        for i in range(n):
            p, q = a.lerp(b, i / n), a.lerp(b, (i + 1) / n)
            for k in range(4):
                self.bar(p + rails[k], q + rails[(k + 1) % 4], 0.018, material, 4)

    def person(self, at, seated=True, facing=-1, cheer=0.25):
        x, y, z = at
        s = random.uniform(0.94, 1.06)
        shirt = random.choice([(0.7, 0.07, 0.06), (0.05, 0.16, 0.55), (0.8, 0.8, 0.78), (0.06, 0.06, 0.07), (0.85, 0.55, 0.05), (0.07, 0.35, 0.18), (0.32, 0.34, 0.38), (0.5, 0.1, 0.32), (0.1, 0.42, 0.55)])
        skin = random.choice([(0.55, 0.34, 0.23), (0.35, 0.19, 0.11), (0.68, 0.46, 0.34), (0.2, 0.11, 0.07)])
        legs = random.choice([(0.06, 0.08, 0.14), (0.04, 0.04, 0.045), (0.22, 0.2, 0.16)])
        crowd = mat("Kit_Crowd", vertex=True, rough=0.85)
        hip = 0.45 if seated else 0.9
        self.ball((x, y, z + (hip + 0.32) * s), 0.25 * s, crowd, shirt, (0.92, 0.62, 1.35))
        self.ball((x + random.uniform(-.02, .02), y + facing * 0.03, z + (hip + 0.8) * s), 0.125 * s, crowd, skin, (0.9, 1, 1.15))
        self.ball((x, y - facing * 0.025, z + (hip + 0.86) * s), 0.13 * s, crowd, random.choice([(0.03, 0.02, 0.015), (0.12, 0.06, 0.03), (0.3, 0.2, 0.1), shirt]), (0.95, 1, 0.9))
        if seated:
            self.box((x, y + facing * 0.24, z + 0.45 * s), (0.34, 0.5, 0.15), crowd, legs)
            self.box((x, y + facing * 0.46, z + 0.2 * s), (0.3, 0.13, 0.44), crowd, legs)
        else:
            for side in (-0.09, 0.09):
                self.bar((x + side, y, z), (x + side * 0.9, y, z + 0.92 * s), 0.075, crowd, 5, legs)
        for side in (-1, 1):
            shoulder = Vector((x + side * 0.23, y, z + (hip + 0.55) * s))
            if random.random() < cheer:
                hand = shoulder + Vector((side * random.uniform(0.02, 0.2), facing * 0.1, 0.52))
            else:
                hand = shoulder + Vector((-side * 0.06, facing * 0.26, -0.34))
            self.bar(shoulder, hand, 0.052, crowd, 5, shirt)

    def done(self):
        mesh = bpy.data.meshes.new(self.name)
        self.bm.normal_update()
        self.bm.to_mesh(mesh)
        self.bm.free()
        for m in self.mats:
            mesh.materials.append(m)
        node = bpy.data.objects.new(self.name, mesh)
        bpy.context.scene.collection.objects.link(node)
        print(f"{self.name}: {sum(len(p.vertices) - 2 for p in mesh.polygons)} triangles")


def cell(i, half=False):
    """UV rectangle of a board cell (4 x 4 sheet, first row on top)."""
    u, v = (i % 4) / 4, 1 - (i // 4 + 1) / 4
    return (u + 0.001, v + 0.003, u + 0.249, v + 0.247)


def sign(k, group):
    """The little square signs on the last row: group 0 arrows, 1 distances."""
    u0 = (group * 512 + k * 170) / 2048
    return (u0 + 0.001, 0.003, u0 + 170 / 2048 - 0.001, 0.247)


# ------------------------------------------------------------------ pieces
def build():
    steel = mat("Kit_Steel", (0.42, 0.44, 0.47), 0.42, 0.85)
    dark = mat("Kit_DarkSteel", (0.045, 0.05, 0.058), 0.45, 0.6)
    concrete = mat("Kit_Concrete", (0.36, 0.355, 0.34), 0.9)
    white = mat("Kit_White", (0.72, 0.73, 0.74), 0.5)
    red = mat("Kit_Red", (0.62, 0.035, 0.025), 0.5)
    orange = mat("Kit_Orange", (0.85, 0.17, 0.02), 0.55)
    rubber = mat("Kit_Rubber", (0.012, 0.012, 0.013), 0.85)
    glass = mat("Kit_Glass", (0.02, 0.03, 0.04), 0.06, 0.2)
    lamp = mat("Kit_Lamp", (0.9, 0.9, 0.9), 0.3, 0, ((1.0, 0.95, 0.86), 1.0))
    board = mat("Kit_Board", (1, 1, 1), 0.55)
    screen = mat("Kit_Screen", (0.05, 0.05, 0.05), 0.3)
    redlamp = mat("Kit_StartLamp", (0.2, 0.01, 0.01), 0.3, 0, ((1.0, 0.03, 0.02), 1.0))
    fabric = mat("Kit_Fabric", (0.75, 0.75, 0.74), 0.9)
    seat = [mat("Kit_SeatRed", (0.45, 0.03, 0.025), 0.55), mat("Kit_SeatGrey", (0.16, 0.17, 0.19), 0.55)]

    # Grandstand: 24 m of ten rows under a cantilevered roof.
    p = Piece("Kit_Grandstand")
    rows, length, rise, tread = 10, 24.0, 0.42, 0.82
    base = 1.7
    p.box((0, 0.1, base / 2), (length, 0.2, base + 0.9), concrete)
    for i in range(int(length / 8)):
        x0 = -length / 2 + i * 8
        a = [3, 0, 10][i % 3]
        p.quad([(x0 + 0.1, -0.02, 0.35), (x0 + 7.9, -0.02, 0.35), (x0 + 7.9, -0.02, 2.2), (x0 + 0.1, -0.02, 2.2)], board, cell(a))
    for r in range(rows):
        y, z = 0.9 + r * tread, base + r * rise
        p.box((0, y + tread / 2, z - 0.1), (length, tread, 0.2), concrete)
        p.box((0, y + tread + 0.02, z + rise / 2 - 0.1), (length, 0.08, rise), concrete)
        for k in range(46):
            x = -length / 2 + 0.4 + k * (length - 0.8) / 45
            if k in (15, 16, 30, 31):
                continue
            p.box((x, y + 0.42, z + 0.36), (0.42, 0.4, 0.06), seat[(k // 8 + r) % 2 == 0 and 1 or 0])
            p.box((x, y + 0.63, z + 0.58), (0.42, 0.05, 0.4), seat[(k // 8 + r) % 2 == 0 and 1 or 0])
            if random.random() < 0.7:
                p.person((x, y + 0.5, z - 0.02), seated=random.random() < 0.82)
    back = 0.9 + rows * tread
    top = base + rows * rise
    p.box((0, back + 0.15, (top + 1.4) / 2 + 0.6), (length, 0.12, top + 0.4), dark)
    for x in [-length / 2 + 0.3 + i * (length - 0.6) / 4 for i in range(5)]:
        p.bar((x, back + 0.4, -3), (x, back + 0.4, top + 4.2), 0.16, steel, 8)
        p.bar((x, 1.2, -3), (x, 1.2, base), 0.14, steel, 8)
        p.truss((x, back + 0.4, top + 4.0), (x, 0.4, top + 3.3), 0.5, steel, 0.9)
        p.bar((x, back + 0.4, top + 1.2), (x, back - 3.2, top + 3.6), 0.07, steel, 6)
    p.box((0, back / 2 + 0.2, top + 4.0), (length + 1.2, back + 1.8, 0.1), white, turn=Matrix.Rotation(0.085, 4, "X"))
    p.box((0, -0.62, top + 3.62), (length + 1.2, 0.12, 0.7), red)
    for x in range(-10, 11, 4):
        p.box((x, 0.7, top + 3.4), (0.7, 0.28, 0.08), lamp)
    for z in (0.55, 0.95):
        p.bar((-length / 2, 0.62, base + z), (length / 2, 0.62, base + z), 0.025, steel, 5)
    p.done()

    # Standing crowd behind a rail: 10 m.
    p = Piece("Kit_Crowd")
    for i in range(34):
        p.person((random.uniform(-4.8, 4.8), 0.5 + random.random() ** 1.4 * 2.0, 0), seated=False, cheer=0.35)
    for z in (0.55, 1.05):
        p.bar((-5, 0, z), (5, 0, z), 0.028, steel, 5)
    for i in range(6):
        p.bar((-5 + i * 2, 0, 0), (-5 + i * 2, 0, 1.08), 0.03, steel, 5)
    p.done()

    # Start gantry: spans the whole road (32 m between the legs), centred on x across the road.
    p = Piece("Kit_Gantry")
    for x in (-16.6, 16.6):
        for dx in (-0.55, 0.55):
            p.truss((x + dx, 0, -1.5), (x + dx, 0, 9.4), 0.7, dark, 0.9)
        p.box((x, 0, 0.5), (2.4, 1.5, 1.6), concrete)
    p.truss((-17.4, 0, 8.7), (17.4, 0, 8.7), 1.2, dark, 1.2)
    p.box((0, -0.75, 8.2), (27, 0.16, 2.0), screen)
    p.quad([(-13.4, -0.84, 7.3), (-4.6, -0.84, 7.3), (-4.6, -0.84, 9.1), (-13.4, -0.84, 9.1)], board, cell(0))
    p.quad([(-4.4, -0.84, 7.3), (4.4, -0.84, 7.3), (4.4, -0.84, 9.1), (-4.4, -0.84, 9.1)], board, cell(10))
    p.quad([(4.6, -0.84, 7.3), (13.4, -0.84, 7.3), (13.4, -0.84, 9.1), (4.6, -0.84, 9.1)], board, cell(1))
    p.quad([(-13.4, -0.84, 9.12), (13.4, -0.84, 9.12), (13.4, -0.84, 9.5), (-13.4, -0.84, 9.5)], board, (0.501, 0.13, 0.749, 0.247))
    p.box((0, -0.8, 6.55), (5.6, 0.3, 0.95), dark)
    for i in range(5):
        for z in (6.35, 6.76):
            p.bar((-2.2 + i * 1.1, -0.96, z), (-2.2 + i * 1.1, -1.02, z), 0.17, redlamp, 14)
            p.box((-2.2 + i * 1.1, -1.04, z + 0.2), (0.42, 0.2, 0.03), dark)
    p.done()

    # Floodlight tower.
    p = Piece("Kit_LightTower")
    p.box((0, 0, 0.2), (1.5, 1.5, 1.4), concrete)
    p.cone((0, 0, 0.8), 0.26, 0.13, 17, steel, 10)
    p.box((0, -0.1, 18), (3.6, 0.16, 0.14), dark)
    p.box((0, -0.1, 18.9), (3.6, 0.16, 0.14), dark)
    for x in (-1.45, -0.5, 0.5, 1.45):
        for z in (18.1, 19.0):
            t = Matrix.Rotation(-0.6, 4, "X")
            p.box((x, -0.34, z + 0.1), (0.78, 0.22, 0.6), dark, turn=t)
            p.box((x, -0.455, z + 0.03), (0.68, 0.03, 0.5), lamp, turn=t)
    p.done()

    # Marshal post with a marshal holding a flag.
    p = Piece("Kit_MarshalPost")
    p.box((0, 1.0, 0.75), (2.4, 1.8, 0.14), steel)
    for x in (-1.1, 1.1):
        for y in (0.2, 1.8):
            p.bar((x, y, -1.5), (x, y, 3.0), 0.05, steel, 6)
    p.box((0, 1.0, 3.05), (2.8, 2.2, 0.08), orange)
    p.box((0, 0.12, 1.25), (2.3, 0.04, 0.9), orange)
    p.person((0.3, 0.8, 0.82), seated=False, cheer=0)
    p.bar((-0.35, 0.5, 1.6), (-0.8, 0.1, 2.5), 0.02, white, 5)
    p.quad([(-0.8, 0.1, 2.5), (-1.6, 0.0, 2.35), (-1.45, 0.0, 1.8), (-0.62, 0.22, 2.0)], mat("Kit_FlagYellow", (0.9, 0.62, 0.02), 0.8))
    p.done()

    # Tyre wall, 4 m, three high, belted.
    p = Piece("Kit_TyreWall")
    for i in range(6):
        for j in range(3):
            c = (-1.68 + i * 0.67, 0.35, 0.02 + j * 0.27)
            p.cone(c, 0.33, 0.33, 0.12, rubber, 12)
            p.cone((c[0], c[1], c[2] + 0.12), 0.33, 0.27, 0.13, rubber, 12)
    p.box((0, -0.0, 0.5), (4.02, 0.03, 0.42), red)
    for i in range(0, 6, 2):
        p.box((-1.68 + i * 0.67, -0.018, 0.5), (0.67, 0.012, 0.42), white)
    p.done()

    # Team tent and a paddock truck behind the start.
    p = Piece("Kit_Tent")
    for x in (-3, 3):
        for y in (0, 5):
            p.bar((x, y, -1), (x, y, 2.6), 0.05, steel, 6)
    peak = (0, 2.5, 4.3)
    ring = [(-3.2, -0.2, 2.6), (3.2, -0.2, 2.6), (3.2, 5.2, 2.6), (-3.2, 5.2, 2.6)]
    for i in range(4):
        f = p.bm.faces.new([p.bm.verts.new(ring[i]), p.bm.verts.new(ring[(i + 1) % 4]), p.bm.verts.new(peak)])
        p._finish([f], fabric if i % 2 else red)
        a, b = ring[i], ring[(i + 1) % 4]
        p.quad([(a[0], a[1], 2.15), (b[0], b[1], 2.15), b, a], white)
    p.box((0, 4.2, 0.9), (4, 0.5, 0.9), dark)
    p.done()

    # Corner arrow board, distance boards, cone, flag.
    for k, name in enumerate(("Kit_ArrowRight",)):
        p = Piece(name)
        for i in range(3):
            x = -2.0 + i * 1.35
            p.quad([(x, 0, 0.5), (x + 1.3, 0, 0.5), (x + 1.3, 0, 1.6), (x, 0, 1.6)], board, sign(0, 0))
        p.box((0, 0.05, 1.05), (4.1, 0.06, 1.16), dark)
        for x in (-1.6, 1.6):
            p.bar((x, 0.1, -0.8), (x, 0.1, 1.5), 0.05, steel, 6)
        p.done()
    p = Piece("Kit_ArrowLeft")
    for i in range(3):
        x = -2.0 + i * 1.35
        u0, v0, u1, v1 = sign(0, 0)
        p.quad([(x, 0, 0.5), (x + 1.3, 0, 0.5), (x + 1.3, 0, 1.6), (x, 0, 1.6)], board, (u1, v0, u0, v1))
    p.box((0, 0.05, 1.05), (4.1, 0.06, 1.16), dark)
    for x in (-1.6, 1.6):
        p.bar((x, 0.1, -0.8), (x, 0.1, 1.5), 0.05, steel, 6)
    p.done()
    for k, d in enumerate((150, 100, 50)):
        p = Piece(f"Kit_Brake{d}")
        p.quad([(-0.6, 0, 1.1), (0.6, 0, 1.1), (0.6, 0, 2.0), (-0.6, 0, 2.0)], board, sign(k, 1))
        p.box((0, 0.04, 1.55), (1.26, 0.05, 0.96), dark)
        p.bar((0, 0.08, -0.8), (0, 0.08, 1.9), 0.045, steel, 6)
        p.done()
    p = Piece("Kit_Cone")
    p.box((0, 0, 0.02), (0.42, 0.42, 0.04), orange)
    p.cone((0, 0, 0.04), 0.15, 0.03, 0.62, orange, 12)
    p.cone((0, 0, 0.25), 0.107, 0.083, 0.13, white, 12)
    p.done()
    p = Piece("Kit_Flag")
    p.bar((0, 0, -0.5), (0, 0, 6.2), 0.04, white, 6)
    n = 8
    for i in range(n):
        a, b = i / n, (i + 1) / n
        w = lambda t: math.sin(t * 7) * 0.16 * t
        p.quad([(0.05 + a * 1.1, w(a), 2.4 + a * 0.2), (0.05 + b * 1.1, w(b), 2.4 + b * 0.2), (0.05 + b * 1.1, w(b), 6.1), (0.05 + a * 1.1, w(a), 6.1)], fabric)
    p.done()


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    draw_boards()
    build()
    OUT.parent.mkdir(parents=True, exist_ok=True)
    bpy.ops.export_scene.gltf(filepath=str(OUT), export_format="GLB", export_yup=True, export_apply=True, export_vertex_color="MATERIAL", export_materials="EXPORT")
    print("wrote", OUT, OUT.stat().st_size // 1024, "KB")


if __name__ == "__main__":
    main()

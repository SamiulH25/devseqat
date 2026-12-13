"""The settlement screen's 3D models (Skarlands so far), built on the camp's tools and written to Data/meshes/town.bin.

    blender -b -P tools/blender/town_models.py                       # build and write the pack
    blender -b -P tools/blender/town_models.py -- --sheet out.png    # also render a contact sheet

Run inside a live Blender (exec) it builds the pack and leaves the open scenes alone. Same axes, slots and baking as
camp_models.py: x right, y up, z toward the camera, metres, standing on y = 0. A building's door faces +z.
Parts named `<name>_lit` are its lit windows and doorway, placed only at night.
"""
import gzip
import math, os, sys, importlib

try:
    HERE = os.path.dirname(os.path.abspath(__file__))
except NameError:               # exec'd in a live Blender: the caller sets HERE
    pass
if HERE not in sys.path:
    sys.path.insert(0, HERE)
import camp_models as cm
importlib.reload(cm)
from camp_models import (V, Model, CANVAS, LINING, WOOD, DARKWOOD, ENDGRAIN, IRON, STEEL, STONE, LEATHER, SACK, CLOTH, LEAF,
                         BARK, CHAR, FLAME, RED)
from mathutils import Vector, Matrix

rng = cm.rng


class Model(cm.Model):
    """The camp's model, with every box face wound to point outward: the camp's box winds half of them inward, and the game
    would light a board's top as its underside."""

    def box(self, c, h, slot, tone=1.0, rot=None, bevel=0.012):
        before = set(self.bm.faces)
        super().box(c, h, slot, tone, rot, bevel)
        c = Vector(c)
        for f in set(self.bm.faces) - before:
            f.normal_update()
            if f.normal.dot(f.calc_center_median() - c) < 0:
                f.normal_flip()


cm.Model = Model  # so the camp's barrels, sacks and crates built here are wound the same way


def tone(k=0.12):
    return 1 + k * (rng.random() * 2 - 1)


# ---------------------------------------------------------------- parts of a Skar house

def logs(m, a, b, height, r=0.16, gap=(), ends=True):
    """A wall of notched logs from a to b (ground points). `gap` = [(t0, t1, y0, y1)] openings along it."""
    a, b = Vector(a), Vector(b)
    d = b - a
    length = d.length
    d.normalize()
    y = r
    row = 0
    while y < height:
        cuts = sorted((t0, t1) for t0, t1, y0, y1 in gap if y0 - r < y < y1 + r)
        t = 0.0
        spans = []
        for t0, t1 in cuts:
            if t0 > t:
                spans.append((t, t0))
            t = max(t, t1)
        if t < 1:
            spans.append((t, 1.0))
        for t0, t1 in spans:
            e0 = a + d * (length * t0 - (0.22 if ends and t0 == 0 else 0))
            e1 = a + d * (length * t1 + (0.22 if ends and t1 == 1 else 0))
            m.tube(e0 + V(0, y, 0), e1 + V(0, y, 0), r * 1.04, r * 0.98, BARK if row % 5 == 4 else WOOD, tone(0.16) * (0.82 if y < 0.4 else 1),
                   segs=7, cap_slot=ENDGRAIN, smooth=True, wob=0.10)
        y += r * 1.86
        row += 1


def shingles(m, x0, x1, eave, ridge, half, sag=0.14, rows=9, width=0.34, slot=DARKWOOD, ridge_beam=True):
    """A roof with its ridge along x: two slopes of overlapping shingles, sagging a little in the middle."""
    mid = (x0 + x1) / 2
    span = (x1 - x0) / 2

    def top(x):
        return ridge - sag * (1 - ((x - mid) / span) ** 2)

    for s in (-1, 1):
        for i in range(rows):
            v0, v1 = i / rows, (i + 1.35) / rows
            x = x0 + (width / 2 if i % 2 else 0)
            while x < x1 - 0.01:
                w = min(width, x1 - x)
                a, b = x + 0.012, x + w - 0.012

                def P(px, v, lift):
                    y = eave + (top(px) - eave) * v
                    return V(px, y + lift, s * half * (1 - v))

                t = tone(0.2) * (0.86 + 0.18 * v0)
                low = P(a, v0, 0.075), P(b, v0, 0.075)
                high = P(b, min(1, v1), 0.01), P(a, min(1, v1), 0.01)
                m.face([low[0], low[1], high[0], high[1]][::s], slot, t)
                m.face([P(a, v0, 0.0), P(b, v0, 0.0), low[1], low[0]], slot, t * 0.6)
                x += w
        # the boards under, so no sky shows between the rows
        m.grid(lambda u, v, s=s: V(x0 + (x1 - x0) * u, eave + (top(x0 + (x1 - x0) * u) - eave) * v - 0.02, s * half * (1 - v)), 8, 3,
               DARKWOOD, 0.55, False)
        for k in (0.0,):
            m.tube(V(x0, eave - 0.02, s * half), V(x1, eave - 0.02, s * half), 0.075, 0.075, WOOD, segs=6, cap_slot=ENDGRAIN)
    if ridge_beam:
        n = 10
        for i in range(n):
            a, b = x0 + (x1 - x0) * i / n, x0 + (x1 - x0) * (i + 1) / n
            m.tube(V(a, top(a) + 0.09, 0), V(b, top(b) + 0.09, 0), 0.11, 0.11, DARKWOOD, segs=7)
    return top


def sweep(m, pts, r0, r1, slot, t=1.0, segs=7):
    n = len(pts) - 1
    for i in range(n):
        ra, rb = r0 + (r1 - r0) * i / n, r0 + (r1 - r0) * (i + 1) / n
        m.tube(pts[i], pts[i + 1], ra, rb, slot, t, segs=segs, caps=i in (0, n - 1))


def dragon(m, base, out, size=1.0):
    """A carved dragon head on a rising neck: `out` is the way it looks along the ground."""
    base, o = Vector(base), Vector(out).normalized()
    up = V(0, 1, 0)
    side = o.cross(up)
    pts = [base + (o * x + up * y) * size for x, y in ((0, 0), (0.22, 0.28), (0.30, 0.62), (0.24, 0.92), (0.34, 1.12))]
    sweep(m, pts, 0.10 * size, 0.075 * size, DARKWOOD, 1.1)
    h = pts[-1]
    nose = h + (o * 0.42 + up * -0.02) * size
    m.tube(h, nose, 0.11 * size, 0.055 * size, DARKWOOD, 1.25, segs=6)                        # upper jaw
    m.tube(h + up * -0.07 * size, h + (o * 0.30 + up * -0.22) * size, 0.07 * size, 0.03 * size, DARKWOOD, 0.9, segs=5)
    m.tube(nose, nose + (o * 0.06 + up * 0.14) * size, 0.045 * size, 0.01 * size, DARKWOOD, 1.2, segs=5)     # curled snout
    for s in (-1, 1):
        eye = h + (o * 0.10 + up * 0.05) * size + side * s * 0.095 * size
        m.box(eye, (0.025 * size, 0.025 * size, 0.025 * size), ENDGRAIN, 1.5)
        sweep(m, [h + side * s * 0.06 * size, h + (o * -0.18 + up * 0.16) * size + side * s * 0.11 * size,
                  h + (o * -0.40 + up * 0.16) * size + side * s * 0.13 * size], 0.045 * size, 0.008 * size, ENDGRAIN, 1.1, segs=5)
    for i in range(1, 4):                                                                      # mane notches
        p = pts[i]
        m.tube(p - o * 0.06 * size, p + (o * -0.24 + up * 0.10) * size, 0.045 * size, 0.006 * size, DARKWOOD, 0.95, segs=4)


def gable(m, x, eave, ridge, half, face, heads=True, size=1.0):
    """The end of a roof at x, facing `face` (+-1): upright boards, crossed bargeboards ending in dragon heads."""
    n = max(5, int(half * 2 / 0.26))
    for i in range(n):
        z0, z1 = -half + 2 * half * i / n, -half + 2 * half * (i + 1) / n - 0.015
        y0 = eave + (ridge - eave) * (1 - abs(z0) / half)
        y1 = eave + (ridge - eave) * (1 - abs(z1) / half)
        m.face([V(x, eave - 0.05, z0), V(x, eave - 0.05, z1), V(x, y1, z1), V(x, y0, z0)][::-face], WOOD, tone(0.18) * 0.92)
    xo = x + face * 0.12
    for s in (-1, 1):
        foot = V(xo, eave - 0.12, s * (half + 0.10))
        over = V(xo, ridge + 0.34, -s * 0.28)
        d = over - foot
        m.box(foot.lerp(over, 0.5), (0.055, d.length / 2, 0.10), DARKWOOD, 1.15,
              rot=V(0, 1, 0).rotation_difference(d.normalized()).to_matrix())
        for k in (0.2, 0.42, 0.64):                                                             # carved studs
            p = foot.lerp(over, k)
            m.box(p + V(face * 0.065, 0, 0), (0.02, 0.05, 0.05), ENDGRAIN, 1.2)
        if heads:
            dragon(m, over - d.normalized() * 0.1, (0, 0, -s), 0.62 * size)


def shield(m, c, r, n, a=CLOTH, b=SACK):
    """A round shield painted in quarters on a wall."""
    c, n = Vector(c), Vector(n).normalized()
    u = n.cross(V(0, 1, 0)).normalized()
    v = u.cross(n).normalized()
    seg = 16
    P = lambda i, k, h: c + (u * math.cos(i / seg * math.tau) + v * math.sin(i / seg * math.tau)) * k + n * h
    for i in range(seg):
        m.face([P(i, 0.08, 0.06), P(i, r * 0.86, 0.045), P(i + 1, r * 0.86, 0.045), P(i + 1, 0.08, 0.06)], a if (i * 4 // seg) % 2 else b, 1.1)
        m.face([P(i, r * 0.86, 0.06), P(i, r, 0.04), P(i + 1, r, 0.04), P(i + 1, r * 0.86, 0.06)], IRON)
        m.face([P(i, r, 0.04), P(i, r, 0.0), P(i + 1, r, 0.0), P(i + 1, r, 0.04)], DARKWOOD)
        m.face([P(i, 0.08, 0.06), P(i + 1, 0.08, 0.06), c + n * 0.13], STEEL)


def carved_post(m, p, h, r=0.14):
    p = Vector(p)
    m.tube(p, p + V(0, h, 0), r, r * 0.9, DARKWOOD, segs=8, cap_slot=ENDGRAIN)
    y = 0.35
    while y < h - 0.3:
        m.lathe(p + V(0, y, 0), [(r * 1.02, 0), (r * 1.28, 0.05), (r * 1.02, 0.1)], ENDGRAIN, 0.9, segs=8, smooth=False)
        y += 0.52
    m.box(p + V(0, h + 0.06, 0), (r * 1.4, 0.07, r * 1.4), WOOD)


def door(m, z, w, h, open_dark=True):
    """A doorway in a front wall at depth z: dark within, a planked leaf stood half open, carved posts and a lintel."""
    m.face([V(-w / 2, 0, z - 0.12), V(w / 2, 0, z - 0.12), V(w / 2, h, z - 0.12), V(-w / 2, h, z - 0.12)], LINING, 1.0)
    n = 4
    for i in range(n):
        a = -w / 2 + i * (w / 2) / n
        m.box((a + w / 4 / n, h / 2, z + 0.04), (w / 4 / n - 0.008, h / 2 - 0.04, 0.04), WOOD, tone(0.14))
    for y in (h * 0.22, h * 0.74):
        m.box((-w / 4, y, z + 0.09), (w / 4, 0.035, 0.02), IRON)
    for s in (-1, 1):
        carved_post(m, (s * (w / 2 + 0.16), 0, z + 0.14), h + 0.1)
    m.box((0, h + 0.22, z + 0.14), (w / 2 + 0.38, 0.13, 0.12), DARKWOOD, 1.1)
    m.box((0, 0.05, z + 0.34), (w / 2 + 0.3, 0.05, 0.28), STONE, 0.9)


def window(m, x, y, z, w=0.5, h=0.42):
    m.face([V(x - w / 2, y - h / 2, z - 0.1), V(x + w / 2, y - h / 2, z - 0.1), V(x + w / 2, y + h / 2, z - 0.1), V(x - w / 2, y + h / 2, z - 0.1)],
           LINING, 1.1)
    for dy in (-h / 2 - 0.05, h / 2 + 0.05):
        m.box((x, y + dy, z + 0.17), (w / 2 + 0.09, 0.05, 0.05), DARKWOOD)
    for dx in (-w / 2 - 0.04, 0, w / 2 + 0.04):
        m.box((x + dx, y, z + 0.17), (0.035 if dx else 0.022, h / 2, 0.04), DARKWOOD)
    for s in (-1, 1):                                                                            # shutters thrown back
        m.box((x + s * (w / 2 + 0.24), y, z + 0.2), (0.14, h / 2 + 0.02, 0.025), WOOD, tone(0.1))
        m.box((x + s * (w / 2 + 0.24), y, z + 0.235), (0.14, 0.028, 0.012), IRON)


def glow_quad(m, x, y, z, w, h):
    m.face([V(x - w / 2, y - h / 2, z), V(x + w / 2, y - h / 2, z), V(x + w / 2, y + h / 2, z), V(x - w / 2, y + h / 2, z)], FLAME, 1.0)


# ---------------------------------------------------------------- buildings

HALL_WINDOWS = (-3.3, -2.0, 2.0, 3.3)


def longhall():
    """The mead hall: long, low eaves, a gabled porch over the door, shields along the wall, a smoke hole."""
    m = Model()
    hw, hd, wall, ridge = 4.4, 2.1, 2.2, 4.5
    gaps = [(0.5 - 0.7 / (2 * hw), 0.5 + 0.7 / (2 * hw), 0, 1.9)]
    gaps += [(0.5 + (x - 0.25) / (2 * hw), 0.5 + (x + 0.25) / (2 * hw), 1.0, 1.42) for x in HALL_WINDOWS]
    logs(m, (-hw, 0, hd), (hw, 0, hd), wall, gap=gaps)
    logs(m, (-hw, 0, -hd), (hw, 0, -hd), wall)
    for s in (-1, 1):
        logs(m, (s * hw, 0, -hd), (s * hw, 0, hd), wall)
        gable(m, s * (hw + 0.32), wall, ridge, hd + 0.42, s)
    shingles(m, -hw - 0.34, hw + 0.34, wall - 0.04, ridge, hd + 0.45, sag=0.2, rows=10)
    door(m, hd, 1.4, 1.9)
    for x in HALL_WINDOWS:
        window(m, x, 1.21, hd)
    # the porch: a small roof running out to you, its own gable
    sub = Model()
    shingles(sub, -1.0, 1.0, 2.35, 3.55, 1.15, sag=0.03, rows=5, width=0.28)
    gable(sub, 1.02, 2.35, 3.55, 1.15, 1, size=0.9)
    merge(m, sub, Matrix.Translation((0, 0, hd + 0.35)) @ Matrix.Rotation(-math.pi / 2, 4, 'Y'))
    for s in (-1, 1):
        carved_post(m, (s * 1.0, 0, hd + 1.3), 2.32, 0.12)
    for i, x in enumerate((-4.0, -2.65, -1.4, 1.4, 2.65, 4.0)):
        shield(m, (x, 1.9, hd + 0.24), 0.34, (0, 0, 1), CLOTH if i % 2 else RED)
    # the smoke hole's little roof
    m.box((-1.4, ridge - 0.02, 0), (0.45, 0.22, 0.42), DARKWOOD, 0.8)
    for s in (-1, 1):
        m.box((-1.4, ridge + 0.34, s * 0.24), (0.55, 0.04, 0.32), WOOD, 0.9, rot=Matrix.Rotation(-s * 0.55, 3, 'X'))
    # a bench and a cask by the door
    m.box((2.65, 0.42, hd + 0.75), (0.9, 0.05, 0.2), WOOD)
    for dx in (-0.75, 0.75):
        m.box((2.65 + dx, 0.2, hd + 0.75), (0.05, 0.2, 0.17), DARKWOOD)
    cm.barrel(m, (-2.7, 0, hd + 0.62))
    cm.barrel(m, (-3.3, 0, hd + 0.52), 0.7, 0.22)
    return m


def longhall_lit():
    m = Model()
    for x in HALL_WINDOWS:
        glow_quad(m, x, 1.21, 2.06, 0.46, 0.38)
    glow_quad(m, 0.36, 0.95, 2.03, 0.66, 1.86)
    return m


def merge(m, other, mat):
    """Another model's faces into m, moved by mat."""
    for f in other.bm.faces:
        m.face([mat @ v.co for v in f.verts], f[other.slot], f[other.tone], bool(f[other.smooth]))
    other.bm.free()


def house_body(m, hw, hd, wall, ridge, shield_over=False):
    """A cottage with its gable to you."""
    gaps = [(0.5 - 0.5 / (2 * hw), 0.5 + 0.5 / (2 * hw), 0, 1.6)]
    logs(m, (-hw, 0, hd), (hw, 0, hd), wall, r=0.14, gap=gaps)
    logs(m, (-hw, 0, -hd), (hw, 0, -hd), wall, r=0.14)
    for s in (-1, 1):
        logs(m, (s * hw, 0, -hd), (s * hw, 0, hd), wall, r=0.14)
    sub = Model()
    shingles(sub, -hd - 0.3, hd + 0.3, wall - 0.05, ridge, hw + 0.34, sag=0.08, rows=8, width=0.3)
    gable(sub, hd + 0.16, wall, ridge - 0.04, hw + 0.2, 1, size=0.85)
    gable(sub, -hd - 0.16, wall, ridge - 0.04, hw + 0.2, -1, heads=False)
    merge(m, sub, Matrix.Rotation(-math.pi / 2, 4, 'Y'))
    door(m, hd, 1.0, 1.6)
    if shield_over:
        shield(m, (0, wall + 0.55, hd + 0.28), 0.36, (0, 0, 1))


def house():
    m = Model()
    house_body(m, 1.7, 1.9, 1.95, 3.6)
    for k in range(7):                                                       # split wood stacked by the wall
        m.log(V(1.95, 0.12 + 0.2 * (k // 3), -0.4 + 0.26 * (k % 3)), V(2.5, 0.12 + 0.2 * (k // 3), -0.4 + 0.26 * (k % 3)), 0.11, tone(0.15))
    return m


def house_lit():
    m = Model()
    glow_quad(m, 0.26, 0.8, 1.86, 0.46, 1.56)
    return m


def barracks():
    m = Model()
    house_body(m, 2.5, 2.0, 2.2, 4.1, shield_over=True)
    for s in (-1, 1):
        shield(m, (s * 1.55, 1.35, 2.17), 0.4, (0, 0, 1), RED, SACK)
        for i in range(3):                                                    # spears leant by the door
            x = s * (0.98 + 0.16 * i)
            cm.spear(m, (x, 0.02, 2.62), (x + 0.04 * s, 2.15 + 0.1 * i, 2.22), tone(0.2))
    return m


def barracks_lit():
    m = Model()
    glow_quad(m, 0.26, 0.8, 1.96, 0.46, 1.56)
    return m


def greathall():
    """The jarl's hall: a raised floor, a tall main roof, a clerestory with a second roof, a deep porch and steps."""
    m = Model()
    hw, hd, base, wall = 4.2, 2.6, 0.9, 2.4
    for x in range(-4, 5):                                                   # the stone footing
        for z in (hd + 0.05,):
            m.rock((x * 1.02, 0.28, z), 0.55, STONE, tone(0.1), 0.85, seed=x + 9)
            m.rock((x * 1.02 + 0.5, 0.62, z - 0.05), 0.42, STONE, tone(0.1), 0.7, seed=x + 40)
    m.box((0, base / 2, 0), (hw + 0.1, base / 2, hd - 0.1), STONE, 0.7)
    body = Model()
    gaps = [(0.5 - 0.8 / (2 * hw), 0.5 + 0.8 / (2 * hw), 0, 2.1)]
    gaps += [(0.5 + (x - 0.25) / (2 * hw), 0.5 + (x + 0.25) / (2 * hw), 1.1, 1.52) for x in (-2.7, 2.7)]
    logs(body, (-hw, 0, hd), (hw, 0, hd), wall, gap=gaps)
    logs(body, (-hw, 0, -hd), (hw, 0, -hd), wall)
    for s in (-1, 1):
        logs(body, (s * hw, 0, -hd), (s * hw, 0, hd), wall)
        gable(body, s * (hw + 0.34), wall, 4.4, hd + 0.5, s, size=1.2)
    shingles(body, -hw - 0.36, hw + 0.36, wall - 0.04, 4.4, hd + 0.55, sag=0.18, rows=10)
    door(body, hd, 1.6, 2.1)
    for x in (-2.7, 2.7):
        window(body, x, 1.31, hd)
    for i, x in enumerate((-3.6, -1.8, 1.8, 3.6)):
        shield(body, (x, 1.75, hd + 0.24), 0.42, (0, 0, 1), RED if i % 2 else CLOTH)
    # the upper storey and its roof
    up = 2.7
    for z in (-1.15, 1.15):
        logs(body, (-up, 3.5, z), (up, 3.5, z), 1.3)
    for s in (-1, 1):
        logs(body, (s * up, 3.5, -1.15), (s * up, 3.5, 1.15), 1.3)
        gable(body, s * (up + 0.28), 4.8, 6.5, 1.55, s, size=1.35)
    shingles(body, -up - 0.3, up + 0.3, 4.76, 6.5, 1.6, sag=0.14, rows=7)
    # the porch
    sub = Model()
    shingles(sub, -1.3, 1.3, 2.75, 4.3, 1.45, sag=0.03, rows=6, width=0.3)
    gable(sub, 1.32, 2.75, 4.3, 1.45, 1, size=1.2)
    merge(body, sub, Matrix.Translation((0, 0, hd + 0.5)) @ Matrix.Rotation(-math.pi / 2, 4, 'Y'))
    for s in (-1, 1):
        carved_post(body, (s * 1.3, 0, hd + 1.7), 2.72, 0.17)
    body.box((0, -0.08, hd + 1.0), (1.7, 0.08, 1.0), WOOD, 0.85)
    merge(m, body, Matrix.Translation((0, base, 0)))
    for i in range(5):                                                       # the steps
        y = base - (i + 1) * base / 5
        m.box((0, y + 0.05, hd + 2.05 + i * 0.3), (1.25 + i * 0.1, 0.06, 0.18), WOOD, tone(0.1))
        m.box((0, y / 2, hd + 2.0 + i * 0.3), (1.2 + i * 0.1, y / 2 + 0.001, 0.12), DARKWOOD, 0.8)
    return m


def greathall_lit():
    m = Model()
    for x in (-2.7, 2.7):
        glow_quad(m, x, 2.21, 2.56, 0.46, 0.38)
    glow_quad(m, 0.42, 1.95, 2.52, 0.76, 2.06)
    return m


def stake(m, x, z, h, r):
    t = tone(0.2)
    m.tube(V(x, 0, z), V(x, h, z), r, r * 0.92, BARK if rng.random() < 0.3 else WOOD, t, segs=7, caps=False, smooth=True, wob=0.14)
    m.tube(V(x, h, z), V(x, h + r * 2.4, z), r * 0.92, 0.015, ENDGRAIN, t * 0.85, segs=7, caps=False, smooth=False)


def palisade():
    """Four metres of sharpened trunks with a binding rail."""
    m = Model()
    x = -2.0
    while x < 2.0:
        stake(m, x + 0.15, rng.random() * 0.06, 2.7 + rng.random() * 0.45, 0.16)
        x += 0.31
    for y in (0.8, 2.1):
        m.log(V(-2.0, y, 0.19), V(2.0, y, 0.19), 0.08, 0.8, segs=7)
    return m


def watchtower():
    m = Model()
    top = 5.0
    for sx in (-1, 1):
        for sz in (-1, 1):
            m.tube(V(sx * 1.35, 0, sz * 1.35), V(sx * 0.95, top, sz * 0.95), 0.17, 0.13, WOOD, tone(), segs=8, cap_slot=ENDGRAIN)
    for sz in (-1, 1):
        for y0, y1 in ((0.4, 2.4), (2.6, 4.5)):
            for s in (-1, 1):
                m.tube(V(-s * (1.35 - 0.4 * y0 / top), y0, sz * (1.35 - 0.4 * y0 / top)),
                       V(s * (1.35 - 0.4 * y1 / top), y1, sz * (1.35 - 0.4 * y1 / top)), 0.07, 0.07, DARKWOOD, segs=6)
    m.box((0, top, 0), (1.4, 0.09, 1.4), DARKWOOD)
    for i in range(11):
        x = -1.35 + i * 0.27
        for z in (-1.35, 1.35):
            m.box((x, top + 0.55, z), (0.11, 0.45, 0.04), WOOD, tone(0.18))
            m.box((z, top + 0.55, x), (0.04, 0.45, 0.11), WOOD, tone(0.18))
    for sx in (-1, 1):
        for sz in (-1, 1):
            m.tube(V(sx * 1.25, top, sz * 1.25), V(sx * 1.25, top + 2.1, sz * 1.25), 0.1, 0.1, DARKWOOD, segs=6)
    shingles(m, -1.65, 1.65, top + 2.0, top + 3.3, 1.65, sag=0.05, rows=6, width=0.3)
    for s in (-1, 1):
        gable(m, s * 1.67, top + 2.0, top + 3.3, 1.65, s, size=0.7)
    shield(m, (0, top + 0.55, 1.42), 0.42, (0, 0, 1))
    for x in (-0.14, 0.14):                                                  # the ladder
        m.tube(V(x + 0.55, 0, 1.9), V(x + 0.55, top, 1.1), 0.035, 0.035, DARKWOOD, segs=5)
    for k in range(1, 15):
        y = top * k / 15
        m.tube(V(0.41, y, 1.9 - 0.8 * k / 15), V(0.69, y, 1.9 - 0.8 * k / 15), 0.025, 0.025, WOOD, segs=5)
    return m


def gate():
    """The way through the palisade: two great posts, a walk over them under a small roof, the leaves stood open."""
    m = Model()
    for s in (-1, 1):
        carved_post(m, (s * 2.1, 0, 0), 4.2, 0.3)
        for i in range(6):                                                   # a leaf swung inward
            m.box((s * (1.82 - 0.04 * i), 1.55, -0.2 - i * 0.27), (0.06, 1.5, 0.125), WOOD, tone(0.16))
        for y in (0.6, 2.5):
            m.box((s * 1.66, y, -0.9), (0.02, 0.07, 0.85), IRON)
    m.box((0, 3.55, 0), (2.65, 0.16, 0.45), DARKWOOD)
    for i in range(19):
        m.box((-2.34 + i * 0.26, 4.05, 0.42), (0.1, 0.36, 0.035), WOOD, tone(0.18))
    for s in (-1, 1):
        m.tube(V(s * 2.4, 3.6, 0), V(s * 2.4, 5.2, 0), 0.1, 0.1, DARKWOOD, segs=6)
    shingles(m, -2.8, 2.8, 5.1, 6.1, 0.95, sag=0.1, rows=5, width=0.3)
    for s in (-1, 1):
        gable(m, s * 2.82, 5.1, 6.1, 0.95, s, size=0.8)
    for s in (-1, 0, 1):
        shield(m, (s * 1.2, 3.5, 0.49), 0.34, (0, 0, 1), CLOTH if s else RED)
    return m


# ---------------------------------------------------------------- things in the street

def stall(kind):
    m = Model()
    for sx in (-1, 1):
        for sz, h in ((0.7, 2.0), (-0.7, 2.5)):
            m.tube(V(sx * 1.25, 0, sz), V(sx * 1.25, h, sz), 0.06, 0.05, WOOD, segs=7, cap_slot=ENDGRAIN)
    n = 8
    for i in range(n):                                                       # the striped awning, sagging
        x0, x1 = -1.4 + 2.8 * i / n, -1.4 + 2.8 * (i + 1) / n
        slot = CLOTH if i % 2 else CANVAS

        def roof(u, v, x0=x0, x1=x1):
            return V(x0 + (x1 - x0) * u, 2.55 - 0.55 * v - 0.11 * math.sin(v * math.pi), -0.8 + 1.65 * v)
        m.grid(roof, 2, 5, slot, 1.0)
        m.face([roof(0, 1), roof(1, 1), roof(0.5, 1) + V(0, -0.24, 0.02)], slot, 0.9)
    m.box((0, 0.86, 0.5), (1.25, 0.05, 0.36), ENDGRAIN, 0.9)
    for i in range(9):
        m.box((-1.1 + i * 0.275, 0.42, 0.78), (0.128, 0.4, 0.025), WOOD, tone(0.2))
    if kind == 0:                                                            # barrels of salt fish, a hanging row
        for k in range(7):
            x = -0.9 + k * 0.3
            m.rope(V(x, 2.0, 0.55), V(x, 1.75, 0.55))
            m.lathe(V(x, 1.3, 0.55), [(0.005, 0), (0.05, 0.1), (0.075, 0.28), (0.02, 0.45), (0.05, 0.5)], STEEL, tone(0.2), segs=6)
        for x in (-0.7, 0.1, 0.8):
            m.lathe(V(x, 0.9, 0.5), [(0.2, 0), (0.28, 0.12), (0.26, 0.14)], DARKWOOD, segs=10)
            for k in range(8):
                m.lathe(V(x + 0.12 * math.cos(k), 1.02, 0.5 + 0.12 * math.sin(k)), [(0.0, 0), (0.05, 0.03), (0.0, 0.07)], STEEL, tone(0.25), segs=5)
    elif kind == 1:                                                          # furs and hides
        for k, x in enumerate((-0.8, -0.1, 0.65)):
            m.grid(lambda u, v, x=x: V(x - 0.3 + 0.6 * u, 0.93 + 0.06 * math.sin(u * 7) * math.sin(v * 5), 0.15 + 0.75 * v - 0.0), 4, 4,
                   LEATHER if k != 1 else SACK, tone(0.15))
        for k in range(3):
            x = -0.8 + k * 0.8
            m.grid(lambda u, v, x=x: V(x - 0.26 + 0.52 * u + 0.06 * math.sin(v * 6) * (u - 0.5), 2.15 - 0.85 * v, -0.4), 4, 5,
                   BARK if k % 2 else SACK, tone(0.15))
    else:                                                                    # iron work: axes, pots, blades
        for k in range(4):
            x = -0.9 + k * 0.55
            m.tube(V(x, 0.93, 0.3), V(x + 0.05, 0.93, 0.85), 0.022, 0.022, ENDGRAIN, segs=5)
            m.box((x + 0.09, 0.94, 0.82), (0.11, 0.015, 0.07), STEEL)
        for x in (-0.5, 0.5):
            m.lathe(V(x, 1.35, 0.35), [(0.02, 0), (0.17, 0.06), (0.19, 0.2), (0.13, 0.27), (0.14, 0.3)], IRON, segs=10)
            m.rope(V(x, 1.65, 0.35), V(x, 2.1, 0.35))
    cm.sack(m, (-1.55, 0, 0.55), 0.55, 0.24)
    cm.crate(m, (1.6, 0.22, 0.4), 0.44, 0.4)
    return m


def well():
    m = Model()
    for ring, y in ((14, 0.14), (14, 0.40), (14, 0.66)):
        for i in range(ring):
            a = (i + (y > 0.3) * 0.5 + (y > 0.6) * 0.25) / ring * math.tau
            m.box((math.cos(a) * 0.78, y, math.sin(a) * 0.78), (0.17, 0.12, 0.12), STONE, tone(0.18), rot=Matrix.Rotation(-a + math.pi / 2, 3, 'Y'))
    m.lathe(V(0, 0.02, 0), [(0.0, 0.5), (0.66, 0.5)], LINING, segs=14)
    for s in (-1, 1):
        m.tube(V(s * 0.9, 0, 0), V(s * 0.9, 2.2, 0), 0.08, 0.07, DARKWOOD, segs=7, cap_slot=ENDGRAIN)
    m.log(V(-0.95, 1.7, 0), V(0.95, 1.7, 0), 0.07)
    m.rope(V(0.1, 1.65, 0), V(0.1, 1.05, 0))
    m.lathe(V(0.1, 0.8, 0), [(0.13, 0), (0.16, 0.26)], WOOD, segs=10)
    shingles(m, -1.15, 1.15, 2.05, 2.75, 0.85, sag=0.03, rows=4, width=0.26)
    return m


def runestone():
    m = Model()
    prof = [(-0.55, 0), (0.55, 0), (0.62, 0.9), (0.45, 1.85), (0.05, 2.15), (-0.4, 1.8), (-0.6, 0.9)]
    for z, flip in ((0.17, 1), (-0.17, -1)):
        m.face([V(x * (1 if flip > 0 else 0.96), y, z) for x, y in prof][::flip], STONE, 1.05)
    for (x0, y0), (x1, y1) in zip(prof, prof[1:] + prof[:1]):
        m.face([V(x0, y0, 0.17), V(x1, y1, 0.17), V(x1 * 0.96, y1, -0.17), V(x0 * 0.96, y0, -0.17)], STONE, 0.85)
    for i in range(26):                                                      # the red serpent band
        a = i / 26 * math.tau * 0.92 - 1.2
        p = V(math.cos(a) * 0.34, 1.1 + math.sin(a) * 0.6, 0.18)
        m.box(p, (0.055, 0.03, 0.012), RED, 1.1, rot=Matrix.Rotation(a + math.pi / 2, 3, 'Z'))
    for i in range(14):
        m.box((-0.17 + 0.085 * (i % 5), 0.75 + 0.22 * (i // 5), 0.18), (0.012, 0.07, 0.008), LINING, 2.0, rot=Matrix.Rotation(0.5 * (i % 3 - 1), 3, 'Z'))
    for i in range(7):
        a = i / 7 * math.tau
        m.rock((math.cos(a) * 0.68, 0.05, math.sin(a) * 0.35), 0.2, seed=i)
    return m


def brazier():
    m = Model()
    for i in range(3):
        a = i * math.tau / 3
        m.tube(V(math.cos(a) * 0.36, 0, math.sin(a) * 0.36), V(-math.cos(a) * 0.1, 0.95, -math.sin(a) * 0.1), 0.025, 0.025, IRON, segs=5)
    m.lathe(V(0, 0.9, 0), [(0.1, 0), (0.27, 0.08), (0.33, 0.24), (0.29, 0.25), (0.22, 0.12)], IRON, segs=12)
    for i in range(7):
        a = i / 7 * math.tau
        m.rock((math.cos(a) * 0.13, 1.1, math.sin(a) * 0.13), 0.09, CHAR, seed=i)
    return m


def dummy():
    m = Model()
    m.tube(V(0, 0, 0), V(0, 1.85, 0), 0.07, 0.06, WOOD, segs=7, cap_slot=ENDGRAIN)
    m.log(V(-0.6, 1.42, 0), V(0.6, 1.42, 0), 0.055)
    m.lathe(V(0, 0.75, 0), [(0.0, 0), (0.22, 0.05), (0.27, 0.45), (0.2, 0.75), (0.0, 0.8)], SACK, segs=10, wob=0.15)
    m.lathe(V(0, 1.62, 0), [(0.0, 0), (0.15, 0.08), (0.14, 0.24), (0.0, 0.31)], SACK, 1.1, segs=9)
    for y in (0.95, 1.3):
        m.lathe(V(0, y, 0), [(0.265, 0), (0.275, 0.05)], LEATHER, segs=10)
    shield(m, (0.48, 1.2, 0.1), 0.3, (0, 0, 1), RED, SACK)
    for k in range(4):
        a = k * math.tau / 4
        m.box((math.cos(a) * 0.3, 0.05, math.sin(a) * 0.3), (0.3, 0.05, 0.06), DARKWOOD, rot=Matrix.Rotation(-a, 3, 'Y'))
    return m


def archery_butt():
    m = Model()
    for s in (-1, 1):
        m.tube(V(s * 0.55, 0, 0.35), V(0, 1.75, 0), 0.045, 0.04, WOOD, segs=6)
    m.tube(V(0, 0, -0.55), V(0, 1.75, 0), 0.045, 0.04, WOOD, segs=6)
    c, n = V(0, 1.05, 0.3), V(0, 0.2, 1).normalized()
    u, v = V(1, 0, 0), n.cross(V(1, 0, 0)).normalized()
    for k, (r, slot) in enumerate(((0.56, SACK), (0.42, RED), (0.27, SACK), (0.12, RED))):
        m.face([c + (u * math.cos(i / 18 * math.tau) + v * math.sin(i / 18 * math.tau)) * r + n * 0.012 * k for i in range(18)], slot, 1.1)
    for i in range(4):
        p = c + u * (rng.random() - 0.5) * 0.6 + v * (rng.random() - 0.5) * 0.6
        m.tube(p, p + n * 0.45 + V(0, 0.03, 0), 0.012, 0.012, ENDGRAIN, segs=4)
        m.face([p + n * 0.45, p + n * 0.36 + V(0, 0.09, 0), p + n * 0.3], CLOTH, 1.2)
    return m


def anvil():
    m = Model()
    m.lathe(V(0, 0, 0), [(0.28, 0), (0.25, 0.45)], BARK, segs=9, smooth=False)
    m.face([V(math.cos(i / 9 * math.tau) * 0.25, 0.45, math.sin(i / 9 * math.tau) * 0.25) for i in range(9)], ENDGRAIN, 1.0)
    m.box((0, 0.52, 0), (0.17, 0.07, 0.11), IRON)
    m.box((0, 0.64, 0), (0.28, 0.06, 0.13), IRON, 1.15)
    m.tube(V(0.27, 0.65, 0), V(0.52, 0.66, 0), 0.07, 0.01, IRON, 1.15, segs=7)
    m.tube(V(-0.12, 0.71, 0.02), V(0.2, 0.74, 0.22), 0.02, 0.02, ENDGRAIN, segs=5)
    m.box((-0.14, 0.73, 0.0), (0.05, 0.045, 0.09), STEEL)
    return m


def planks():
    """A boardwalk, four metres long, running away from you."""
    m = Model()
    z = -2.0
    while z < 2.0:
        w = 0.19 + rng.random() * 0.06
        m.box((rng.random() * 0.08 - 0.04, 0.025, z + w / 2), (1.15 + rng.random() * 0.1, 0.025, w / 2 - 0.014), WOOD, tone(0.22))
        z += w
    for x in (-0.9, 0.9):
        m.box((x, 0.008, 0), (0.07, 0.008, 2.0), DARKWOOD, 0.7)
    return m


# ---------------------------------------------------------------- the village

def turf_roof(m, x0, x1, eave, ridge, half, seed=0):
    """A ridge along x under turf: two lumpy sods of slope, a ragged fringe over the eaves, grass along the top."""
    span = x1 - x0

    def P(u, v, s):
        x = x0 + span * u
        lump = 0.07 * math.sin(u * 23 + seed + v * 7) * math.sin(v * 17 + u * 5)
        sag = 0.12 * (1 - (2 * u - 1) ** 2)
        return V(x, eave + (ridge - sag - eave) * v ** 0.9 + 0.16 + lump, s * half * (1 - v))

    for s in (-1, 1):
        nu, nv = max(8, int(span / 0.35)), 7
        for i in range(nu):
            for j in range(nv):
                q = [P(i / nu, j / nv, s), P((i + 1) / nu, j / nv, s), P((i + 1) / nu, (j + 1) / nv, s), P(i / nu, (j + 1) / nv, s)]
                m.face(q[::s], LEAF, tone(0.2) * (0.85 + 0.25 * j / nv))
        m.grid(lambda u, v, s=s: V(x0 + span * u, eave + (ridge - 0.12 * (1 - (2 * u - 1) ** 2) - eave) * v - 0.02, s * half * (1 - v)),
               6, 3, DARKWOOD, 0.5, False)
        m.tube(V(x0, eave + 0.06, s * (half + 0.02)), V(x1, eave + 0.06, s * (half + 0.02)), 0.1, 0.1, BARK, segs=7, cap_slot=ENDGRAIN)
        x = x0
        while x < x1:                                                            # the fringe
            m.face([V(x, eave + 0.2, s * (half + 0.03)), V(x + 0.13, eave + 0.19, s * (half + 0.03)),
                    V(x + 0.07, eave - 0.02 - rng.random() * 0.14, s * (half + 0.13))], LEAF, tone(0.25) * 0.9)
            x += 0.11
    x = x0 + 0.15
    while x < x1 - 0.1:                                                          # grass on the ridge
        u = (x - x0) / span
        top = P(u, 1, 1)
        for k in range(3):
            lean = (rng.random() - 0.5) * 0.3
            m.face([top + V(-0.03, -0.04, 0), top + V(0.03, -0.04, 0), top + V(lean, 0.14 + rng.random() * 0.2, lean)], LEAF, tone(0.3) * 1.15)
        x += 0.14


def turf_house_body(m, hw, hd, wall, ridge):
    """A low house with its long side to you, stone footing, log walls, turf roof."""
    gaps = [(0.5 - 0.55 / (2 * hw), 0.5 + 0.55 / (2 * hw), 0, 1.55), (0.78 - 0.25 / (2 * hw), 0.78 + 0.25 / (2 * hw), 0.8, 1.2)]
    logs(m, (-hw, 0, hd), (hw, 0, hd), wall, r=0.14, gap=gaps)
    logs(m, (-hw, 0, -hd), (hw, 0, -hd), wall, r=0.14)
    for s in (-1, 1):
        logs(m, (s * hw, 0, -hd), (s * hw, 0, hd), wall, r=0.14)
        gable(m, s * (hw + 0.18), wall, ridge, hd + 0.22, s, heads=False)
    k = int(hw * 2 / 0.42)
    for i in range(k + 1):
        x = -hw + i * 2 * hw / k
        if abs(x) > 0.75:
            m.rock((x, 0.1, hd + 0.16), 0.24, STONE, tone(0.15), 0.7, seed=i + 3)
    turf_roof(m, -hw - 0.3, hw + 0.3, wall - 0.08, ridge, hd + 0.42, seed=int(hw * 10))
    door(m, hd, 1.1, 1.55)
    window(m, (0.78 - 0.5) * 2 * hw, 1.0, hd, 0.5, 0.4)


def turfhouse():
    m = Model()
    turf_house_body(m, 2.2, 1.5, 1.6, 3.0)
    cm.barrel(m, (-1.6, 0, 1.85), 0.7, 0.22)
    for k in range(9):
        m.log(V(2.45, 0.12 + 0.2 * (k // 3), -0.3 + 0.26 * (k % 3)), V(3.0, 0.12 + 0.2 * (k // 3), -0.3 + 0.26 * (k % 3)), 0.11, tone(0.15))
    return m


def turfhouse_lit():
    m = Model()
    glow_quad(m, 0.28, 0.8, 1.46, 0.5, 1.5)
    glow_quad(m, 1.232, 1.0, 1.46, 0.46, 0.36)
    return m


def turfhall():
    """The elders' house: longer and taller, a carved porch, shields, a bench for the old ones."""
    m = Model()
    turf_house_body(m, 3.6, 1.8, 2.0, 3.9)
    sub = Model()
    turf_roof(sub, -0.8, 0.8, 2.1, 3.1, 0.95, seed=5)
    gable(sub, 0.82, 2.1, 3.15, 0.95, 1, size=0.85)
    merge(m, sub, Matrix.Translation((0, 0, 2.25)) @ Matrix.Rotation(-math.pi / 2, 4, 'Y'))
    for s in (-1, 1):
        carved_post(m, (s * 0.85, 0, 3.0), 2.05, 0.11)
        dragon(m, (s * 3.8, 3.85, 0), (s, 0, 0), 0.75)
        shield(m, (s * 1.45, 1.3, 2.0), 0.34, (0, 0, 1), RED if s < 0 else CLOTH)
    m.box((-2.5, 0.42, 2.45), (0.8, 0.05, 0.2), WOOD)
    for dx in (-0.65, 0.65):
        m.box((-2.5 + dx, 0.2, 2.45), (0.05, 0.2, 0.17), DARKWOOD)
    return m


def turfhall_lit():
    m = Model()
    glow_quad(m, 0.28, 0.8, 1.76, 0.5, 1.5)
    glow_quad(m, 2.016, 1.0, 1.76, 0.46, 0.36)
    return m


def straw(m, c, r, n, h, lean=0.3, t=1.0):
    c = Vector(c)
    for i in range(n):
        a, d = rng.random() * math.tau, math.sqrt(rng.random()) * r
        p = c + V(math.cos(a) * d, 0, math.sin(a) * d)
        side = V(math.cos(a + 1.6), 0, math.sin(a + 1.6)) * 0.016
        tip = p + V((rng.random() - 0.5) * lean, h * (0.7 + 0.5 * rng.random()), (rng.random() - 0.5) * lean)
        m.face([p - side, p + side, tip], ENDGRAIN, tone(0.2) * t)
        m.face([tip + side * 1.8, tip - side * 1.8, tip + V(0, 0.09, 0)], SACK, tone(0.15) * t)


def haystack():
    m = Model()
    m.lathe(V(0, 0, 0), [(0.95, 0), (1.08, 0.35), (0.98, 0.95), (0.68, 1.45), (0.28, 1.82), (0.0, 1.95)], ENDGRAIN, 0.95, segs=16, wob=0.12)
    for i in range(260):                                                         # loose ends lying down its sides
        a, y = rng.random() * math.tau, rng.random() * 1.7
        r = 1.1 * (1 - (y / 2.0) ** 2) + 0.03
        p = V(math.cos(a) * r, y + 0.15, math.sin(a) * r)
        side = V(-math.sin(a), 0, math.cos(a)) * 0.025
        m.face([p - side, p + side, p + V(math.cos(a) * 0.12, -0.22 - rng.random() * 0.15, math.sin(a) * 0.12)], SACK if i % 3 == 0 else ENDGRAIN, tone(0.25))
    m.tube(V(0, 1.8, 0), V(0.05, 2.4, 0), 0.04, 0.03, DARKWOOD, segs=5)
    return m


def barn():
    """An open-fronted barn: posts, plank back and sides, a turf roof, hay and sacks inside."""
    m = Model()
    for x in (-2.4, 0, 2.4):
        carved_post(m, (x, 0, 1.3), 2.0, 0.12)
    for i in range(18):
        x = -2.4 + i * 0.282
        m.box((x + 0.14, 1.05, -1.3), (0.13, 1.05, 0.05), WOOD, tone(0.22))
    for s in (-1, 1):
        for i in range(9):
            m.box((s * 2.4, 1.05, -1.2 + i * 0.29), (0.05, 1.05, 0.135), WOOD, tone(0.22))
        gable(m, s * 2.55, 2.05, 3.2, 1.7, s, heads=False)
    m.box((0, 2.1, 1.3), (2.6, 0.1, 0.1), DARKWOOD)
    turf_roof(m, -2.75, 2.75, 1.98, 3.2, 1.85, seed=2)
    for x, y, z in ((-1.7, 0.28, -0.5), (-0.9, 0.28, -0.7), (-1.35, 0.8, -0.65), (1.6, 0.28, -0.6)):
        m.box((x, y, z), (0.4, 0.27, 0.42), ENDGRAIN, tone(0.15), bevel=0.09)
    straw(m, (-0.4, 0, 0.1), 0.7, 90, 0.2, 0.5)
    cm.sack(m, (1.0, 0, -0.1), 0.6, 0.26)
    cm.barrel(m, (2.0, 0, 0.5), 0.75, 0.24)
    m.tube(V(0.3, 0, 0.9), V(0.55, 1.7, 0.4), 0.025, 0.025, ENDGRAIN, segs=5)    # a pitchfork
    for k in (-0.09, 0, 0.09):
        m.tube(V(0.55 + k, 1.7, 0.4), V(0.6 + k * 1.6, 2.05, 0.3), 0.012, 0.006, IRON, segs=4)
    return m


def wattle():
    """Three metres of woven hurdle along x."""
    m = Model()
    posts = [-1.5 + i * 0.5 for i in range(7)]
    for x in posts:
        m.tube(V(x, 0, 0), V(x, 0.95 + rng.random() * 0.1, 0), 0.04, 0.032, WOOD, tone(), segs=6, cap_slot=ENDGRAIN)
    for k in range(7):
        y = 0.14 + k * 0.11
        for i in range(6):
            z0 = 0.05 * (1 if (i + k) % 2 else -1)
            m.tube(V(posts[i], y + rng.random() * 0.02, z0), V(posts[i + 1], y + rng.random() * 0.02, -z0), 0.026, 0.026,
                   BARK if k % 3 else ENDGRAIN, tone(0.2), segs=4, caps=False)
    return m


def dryrack():
    """Split fish hung to dry."""
    m = Model()
    for x in (-1.3, 1.3):
        for z in (-0.45, 0.45):
            m.tube(V(x, 0, z), V(x, 1.75, 0), 0.05, 0.04, WOOD, segs=6)
    for y, z in ((1.7, 0), (1.15, 0.17), (1.15, -0.17)):
        m.log(V(-1.45, y, z), V(1.45, y, z), 0.035, segs=6)
        x = -1.15
        while x < 1.2:
            for s in (-1, 1):
                m.face([V(x, y, z), V(x + s * 0.07, y - 0.34, z + 0.01), V(x + s * 0.015, y - 0.44, z), V(x, y - 0.08, z)], STEEL if rng.random() < 0.5 else SACK, tone(0.2) * 0.8)
            x += 0.17
    return m


def sheep(graze):
    m = Model()
    for i, (x, y, z, r) in enumerate(((-0.2, 0.52, 0, 0.26), (0.05, 0.55, 0, 0.29), (0.25, 0.52, 0, 0.24), (-0.38, 0.5, 0, 0.18),
                                       (0.0, 0.62, 0.1, 0.2), (0.0, 0.62, -0.1, 0.2))):
        m.rock((x, y, z), r, SACK, 1.15 + 0.05 * (i % 2), 0.95, seed=i + 11)
    head = V(0.52, 0.28, 0) if graze else V(0.5, 0.74, 0)
    m.tube(V(0.3, 0.55, 0), head, 0.11, 0.09, SACK, 1.05, segs=7)
    nose = head + (V(0.12, -0.16, 0) if graze else V(0.22, -0.07, 0))
    m.tube(head + V(-0.02, 0.01, 0), nose, 0.095, 0.05, CHAR, 1.5, segs=7)
    for s in (-1, 1):
        m.tube(head + V(0, 0.05, s * 0.07), head + V(-0.05, 0.02, s * 0.18), 0.035, 0.012, CHAR, 1.5, segs=4)
        for x in (-0.28, 0.2):
            m.tube(V(x, 0.34, s * 0.13), V(x, 0.0, s * 0.14), 0.042, 0.03, CHAR, 1.4, segs=5)
    m.rock((-0.52, 0.56, 0), 0.08, SACK, 1.1, 1.0, seed=2)
    return m


def hen(peck):
    m = Model()
    m.rock((0, 0.2, 0), 0.13, LEATHER, 1.25, 0.9, seed=4)
    m.face([V(-0.08, 0.24, 0), V(-0.24, 0.38, 0), V(-0.13, 0.17, 0)], LEATHER, 0.8)
    head = V(0.17, 0.12, 0) if peck else V(0.12, 0.36, 0)
    m.tube(V(0.07, 0.23, 0), head, 0.055, 0.04, LEATHER, 1.35, segs=6)
    m.rock(head, 0.05, LEATHER, 1.4, 1.0, seed=5)
    m.face([head + V(0.03, 0, 0.02), head + V(0.03, 0, -0.02), head + V(0.1, -0.03, 0)], ENDGRAIN, 1.3)
    m.face([head + V(-0.02, 0.04, 0), head + V(0.04, 0.045, 0), head + V(0.01, 0.095, 0)], RED, 1.2)
    for s in (-1, 1):
        m.tube(V(0, 0.12, s * 0.05), V(0.01, 0, s * 0.055), 0.012, 0.012, ENDGRAIN, segs=4)
    return m


def crops():
    """A strip of barley, four metres by two, in drilled rows."""
    m = Model()
    for r in range(5):
        z = -0.8 + r * 0.4
        m.box((0, 0.02, z), (2.0, 0.025, 0.11), BARK, 0.7)
        x = -1.95
        while x < 1.95:
            straw(m, (x, 0.02, z + (rng.random() - 0.5) * 0.08), 0.07, 4, 0.5, 0.16)
            x += 0.2
    return m


MODELS = {
    "turfhouse": (turfhouse, True), "turfhouse_lit": (turfhouse_lit, False), "turfhall": (turfhall, True), "turfhall_lit": (turfhall_lit, False),
    "haystack": (haystack, True), "barn": (barn, True), "wattle": (wattle, True), "dryrack": (dryrack, True), "crops": (crops, False),
    "sheep": (lambda: sheep(False), True), "sheep_graze": (lambda: sheep(True), True), "hen": (lambda: hen(False), True), "hen_peck": (lambda: hen(True), True),
    "longhall": (longhall, True), "longhall_lit": (longhall_lit, False), "house": (house, True), "house_lit": (house_lit, False),
    "barracks": (barracks, True), "barracks_lit": (barracks_lit, False), "greathall": (greathall, True), "greathall_lit": (greathall_lit, False),
    "palisade": (palisade, True), "watchtower": (watchtower, True), "gate": (gate, True),
    "stall_fish": (lambda: stall(0), True), "stall_furs": (lambda: stall(1), True), "stall_iron": (lambda: stall(2), True),
    "well": (well, True), "runestone": (runestone, True), "brazier": (brazier, True), "dummy": (dummy, True),
    "butt": (archery_butt, True), "anvil": (anvil, True), "planks": (planks, True),
}


# The other peoples' models, each a file run in this one's namespace and adding to MODELS.
for _f in ("town_azure.py", "town_vespra.py", "town_qadir.py", "town_naryn.py", "town_brinemere.py", "town_tarn.py", "town_orders.py"):
    exec(compile(open(os.path.join(HERE, _f), encoding="utf-8").read(), _f, "exec"))


def build():
    parts = {}
    for name, (fn, ao) in MODELS.items():
        rng.seed(sum(map(ord, name)))
        parts[name] = cm.bake(fn(), ao)
    return parts


def main():
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    root = os.path.dirname(os.path.dirname(HERE))
    parts = build()
    pack = os.path.join(root, "Data", "meshes", "town.bin")
    cm.write_pack(pack, parts)
    raw = open(pack, "rb").read()
    open(pack, "wb").write(gzip.compress(raw, 9, mtime=0))  # 82 MB of floats packs to a seventh; Mesh3D.ReadParts unzips it
    for name, tris in parts.items():
        print(f"town part {name}: {len(tris) // 3} tris")
    print("town total", sum(len(t) for t in parts.values()) // 3)
    if "--sheet" in args:
        cm.sheet(parts, args[args.index("--sheet") + 1])


if __name__ == "__main__":
    main()

"""Towers, battlements and gates for place_models.py: a tower is a `shaft` (radius 1 about the z axis, 0..T, stretched by the game to the
tower's height) under a `head` (a crown and its cap, standing on z = 0, stretched evenly). Round towers are twelve-sided and smooth-shaded,
square ones four; `shape` is "round" or "square" (the model's half side is 1). The wall's battlement is a tile, one merlon and one embrasure
long, laid end to end along a curtain.
"""
import math, random
from mathutils import Vector, Matrix
from world_kit import Soup, V, clamp, lerp, mix, fbm, occlude, normalize, UP
from arch_kit import *

T0 = 5.0                  # a shaft's modelled height (the game stretches it)
BRASS = (1.15, 0.92, 0.5)


def obox(s, c, yaw, size, slot, col=1.0, skip="", bands=1):
    """A box about c turned `yaw` about z: size (along the turned x, along its y, tall); standing on c's z."""
    t = Soup()
    box(t, (-size[0] / 2, -size[1] / 2, 0), (size[0] / 2, size[1] / 2, size[2]), slot, col, skip, bands)
    s.append(t, Matrix.Translation(Vector(c)) @ Matrix.Rotation(yaw, 4, 'Z'))


def sides_of(shape):
    return 12 if shape == "round" else 4


def rim(shape):
    """(sides, rotation, vertex radius for a half side / radius of 1) of a shape's rings."""
    return (12, math.pi / 12, 1.0) if shape == "round" else (4, math.pi / 4, math.sqrt(2))


def apothem(shape):
    return math.cos(math.pi / 12) if shape == "round" else 1.0


def slit(s, ang, z, r_at, w=0.1, h=0.42, frame=MASON):
    """An arrow slit on the face of a ring-shaped wall at azimuth `ang`, height z, whose wall stands at radius r_at (to the facet)."""
    n = V(math.cos(ang), math.sin(ang), 0)
    t = V(-n.y, n.x, 0)
    c = n * r_at + V(0, 0, z)
    rect(s, c + n * 0.006, t, Z, w + 0.08, h + 0.08, n, frame, 1.12)
    rect(s, c + n * 0.014, t, Z, w, h, n, GLASS, 1.0)


# ---------------------------------------------------------------- shafts

def shaft(shape, seed=0, T=T0, slits=((0.0, 0.62), (math.pi / 2, 0.42), (-math.pi / 2, 0.42), (math.pi, 0.62))):
    """A tower's body: a flared foot, the wall a little narrower toward the top, two string courses, arrow slits."""
    rng = random.Random(seed)
    s = Soup()
    n, rot, vr = rim(shape)
    m = mottle(seed, 0.09, 2.4, low=0.12, low_h=0.8)
    prof = [(1.12 * vr, 0.25), (1.04 * vr, 0.6), (1.0 * vr, 1.0), (0.965 * vr, T)]     # lathe takes the vertex radius: a square's is sqrt(2) times its half side
    lathe(s, prof, n, MASON, m, rot=rot, smooth=0.9 if shape == "round" else 0.0)
    # string courses: a band standing proud of the wall
    ap = apothem(shape)
    for zc, wd in ((T * 0.56, 0.085), (T * 0.9, 0.1)):
        r_w = lerp(1.0, 0.965, (zc - 1.0) / (T - 1.0))
        lathe(s, [(r_w * 1.04 * vr, zc), (r_w * 1.04 * vr, zc + wd)], n, STONE, 1.08, rot=rot, smooth=0.9 if shape == "round" else 0.0, close_top=False)
    for ang, fz in slits:
        z = T * (0.3 + fz * 0.5)
        r_w = lerp(1.0, 0.965, (z - 1.0) / (T - 1.0))
        slit(s, ang, z, r_w * ap if shape == "round" else r_w, 0.1, 0.46)
    return s


# ---------------------------------------------------------------- heads

def merlon_ring(s, shape, r_out, z0, mh, thick, count, swallow=False, col=1.0, tag_slot=MASON):
    """The battlement round a tower's top: a low wall with merlons (`mh` tall) on radius r_out (a half side if square); a swallowtail's notch is a dark wedge."""
    def merlon(c, yaw, mw):
        obox(s, c, yaw, (mw, thick, mh), tag_slot, col, skip="-z")
        if swallow:
            t = Soup()
            t.tri(V(-mw / 2, -thick / 2, mh), V(mw / 2, -thick / 2, mh), V(0, -thick / 2, mh - 0.1), col=0.35, slot=tag_slot, n=V(0, -1, 0))
            t.tri(V(-mw / 2, thick / 2, mh), V(mw / 2, thick / 2, mh), V(0, thick / 2, mh - 0.1), col=0.35, slot=tag_slot, n=V(0, 1, 0))
            s.append(t, Matrix.Translation(Vector(c)) @ Matrix.Rotation(yaw, 4, 'Z'))
    if shape == "round":
        step = math.tau / count
        for i in range(count):
            a = (i + 0.5) * step
            c = V(math.cos(a), math.sin(a), 0) * (r_out - thick / 2) + V(0, 0, z0)
            merlon(c, a + math.pi / 2, 2 * (r_out - thick / 2) * math.tan(step / 2) * 0.58)
        lathe(s, [(r_out, z0), (r_out, z0 + mh * 0.38)], 12, tag_slot, col, rot=math.pi / 12, smooth=0.5, close_top=False)
        lathe(s, [(r_out - thick, z0 + mh * 0.38), (r_out, z0 + mh * 0.38)], 12, STONE, 1.08, rot=math.pi / 12, smooth=0.0, close_top=False)
    else:
        per = 3
        mw = (2 * r_out) / (per * 2 - 1)
        for sd in range(4):
            a = sd * math.pi / 2
            nrm = V(math.cos(a), math.sin(a), 0)
            tan = V(-nrm.y, nrm.x, 0)
            for i in range(per):
                u = -r_out + mw / 2 + i * 2 * mw
                merlon(nrm * (r_out - thick / 2) + tan * u + V(0, 0, z0), a + math.pi / 2, mw)
            obox(s, nrm * (r_out - thick / 2) + V(0, 0, z0), a + math.pi / 2, (2 * r_out, thick, mh * 0.38), tag_slot, col, skip="-z+x-x")


def corbels(s, shape, r_in, r_out, z0, z1, col=1.0):
    """The flared crown under a parapet: a band that widens from the shaft's top (r_in) to the gallery (r_out), with a row of corbel blocks."""
    n, rot, vr = rim(shape)
    lathe(s, [(r_in * vr, z0), (r_out * vr, z1)], n, MASON, col, rot=rot, smooth=0.5 if shape == "round" else 0.0, close_top=False)
    lathe(s, [(r_out * vr, z1), (r_out * vr, z1 + 0.04)], n, STONE, 1.1, rot=rot, smooth=0.0, close_top=False)


def floor_disc(s, shape, r, z, col=0.9):
    n, rot, vr = rim(shape)
    lathe(s, [(0.001, z), (r * vr, z)], n, MASON, col, rot=rot, smooth=0.0, close_top=False)


def head(shape, cap, seed=0):
    """A tower's crown and cap on z = 0, the shaft's top at radius 0.965 (a half side of 0.965 if square)."""
    rng = random.Random(seed)
    s = Soup()
    n, rot, vr = rim(shape)
    m = mottle(seed, 0.09, 2.4)
    roundish = shape == "round"
    corbels(s, shape, 0.965, 1.16, -0.02, 0.17, m)
    if cap in ("cone", "pyramid"):
        # a gallery under a conical roof: a wall with small windows, the roof flaring out over it
        zg = 0.62
        lathe(s, [(1.16 * vr, 0.2), (1.16 * vr, zg)], n, MASON, m, rot=rot, smooth=0.6 if roundish else 0.0, close_top=False)
        nwin = 6 if roundish else 4
        for k in range(nwin):
            ang = k * math.tau / nwin
            nn = V(math.cos(ang), math.sin(ang), 0)
            tt = V(-nn.y, nn.x, 0)
            rc = 1.16 * (apothem(shape) if roundish else 1.0)
            rect(s, nn * rc + V(0, 0, 0.42) + nn * 0.01, tt, Z, 0.17, 0.22, nn, GLASS, 1.0)
        base = 1.38 if cap == "cone" else 1.3
        ht = 2.7 if cap == "cone" else 1.9
        prof = [(base * vr, zg), (base * 0.9 * vr, zg + ht * 0.17), (base * 0.62 * vr, zg + ht * 0.5), (base * 0.26 * vr, zg + ht * 0.82), (0.0, zg + ht)]
        # the soffit under the eave
        lathe(s, [(1.16 * vr, zg), (base * vr, zg)], n, CAP, 0.55, rot=rot, smooth=0.0, close_top=False)
        # rows of slates: each band a shade of its own
        tones = [1.0, 0.93, 1.04, 0.96]
        for k in range(len(prof) - 1):
            seg = [prof[k], prof[k + 1]]
            lathe(s, seg, n, CAP, (lambda p, nn, t=tones[k], mm=mottle(seed + k, 0.1, 2.0): mm(p, nn) * t), rot=rot, smooth=0.55 if roundish else 0.0, close_top=False)
        top = zg + ht
        lathe(s, [(0.06, top - 0.02), (0.075, top + 0.1), (0.05, top + 0.17), (0.0, top + 0.3)], 6, FIX, BRASS, close_top=False)
    elif cap == "merlons" or cap == "swallow":
        z0 = 0.17
        floor_disc(s, shape, 1.16, z0, 0.9)
        merlon_ring(s, shape, 1.16, z0, 0.42, 0.2, 12 if roundish else 0, swallow=(cap == "swallow"), col=m)
        obox(s, V(0, 0, z0), 0, (0.5, 0.5, 0.16), MASON, m, skip="-z")      # a hatch on the platform
    elif cap == "dome":
        zg = 0.5
        lathe(s, [(1.16 * vr, 0.2), (1.16 * vr, zg)], n, MASON, m, rot=rot, smooth=0.6 if roundish else 0.0, close_top=False)
        lathe(s, [(1.16 * vr, zg), (1.22 * vr, zg), (1.22 * vr, zg + 0.06)], n, STONE, 1.1, rot=rot, smooth=0.0, close_top=False)
        R = 1.2
        prof = [(R * vr * math.cos(a), zg + 0.06 + R * 0.95 * math.sin(a)) for a in (0, 0.38, 0.78, 1.15, 1.45, math.pi / 2)]
        prof[-1] = (0.0, prof[-1][1])
        lathe(s, prof, n, CAP, mottle(seed, 0.08, 2.0), rot=rot, smooth=0.9)
        top = prof[-1][1]
        lathe(s, [(0.07, top - 0.02), (0.09, top + 0.12), (0.05, top + 0.22), (0.0, top + 0.42)], 6, FIX, BRASS, close_top=False)
    elif cap == "onion":
        zg = 0.5
        lathe(s, [(1.16 * vr, 0.2), (1.16 * vr, zg)], n, MASON, m, rot=rot, smooth=0.6 if roundish else 0.0, close_top=False)
        R = 1.05
        prof = [(0.8, 0.0), (1.12, 0.3), (1.2, 0.62), (1.0, 0.98), (0.55, 1.35), (0.2, 1.75), (0.0, 2.15)]
        prof = [(r * vr, zg + z * 1.0) for r, z in prof]
        lathe(s, prof, n, CAP, mottle(seed, 0.08, 2.0), rot=rot, smooth=0.9)
        top = prof[-1][1]
        lathe(s, [(0.05, top - 0.05), (0.07, top + 0.1), (0.04, top + 0.2), (0.0, top + 0.5)], 6, FIX, BRASS, close_top=False)
    bake(s, reach=0.35, floor=0.55)
    for sl in (MASON, CAP, STONE):
        normalize(s, slots=(sl,), target=1.0)
    return s


def finish_shaft(s):
    bake(s, reach=0.4, floor=0.5)
    for sl in (MASON, STONE):
        normalize(s, slots=(sl,), target=1.0)
    return s


# ---------------------------------------------------------------- battlements, gates

def wall_tile(seed=0, swallow=False):
    """One period (0.75 long) of a curtain's top, on the wall's centre line (the wall is 0.5 thick, its top at z = 0): a parapet on the outer edge
    (+y) with a merlon and an embrasure, corbels under it, a kerb on the inner edge. The wall's body (a plain box) is the game's."""
    s = Soup()
    m = mottle(seed, 0.09, 2.4)
    L = 0.75
    for k in (-1, 1):                                  # corbels: blocks that step out under the parapet
        box(s, (k * 0.2 - 0.07, 0.25, -0.16), (k * 0.2 + 0.07, 0.33, 0.0), STONE, 1.05, skip="+z-z-y")
        s.quad(V(k * 0.2 - 0.07, 0.33, 0.0), V(k * 0.2 + 0.07, 0.33, 0.0), V(k * 0.2 + 0.07, 0.25, -0.16), V(k * 0.2 - 0.07, 0.25, -0.16), col=0.9, slot=STONE, n=V(0, 1, -0.7).normalized())
    box(s, (-L / 2, 0.11, 0.0), (L / 2, 0.33, 0.17), MASON, m, skip="-z-x+x", bands=1)       # the low wall, overhanging the face a little
    mw = 0.34
    box(s, (-mw / 2, 0.11, 0.17), (mw / 2, 0.33, 0.4), MASON, m, skip="-z")                  # the merlon
    box(s, (-mw / 2 - 0.02, 0.09, 0.4), (mw / 2 + 0.02, 0.35, 0.45), STONE, 1.12, skip="-z")
    if swallow:
        box(s, (-0.04, 0.11, 0.45), (0.04, 0.33, 0.56), MASON, m, skip="-z")
    box(s, (-L / 2, -0.25, 0.0), (L / 2, -0.15, 0.07), MASON, m, skip="-z-x+x")              # the kerb of the walk
    bake(s, reach=0.3, floor=0.55)
    for sl in (MASON, STONE):
        normalize(s, slots=(sl,), target=1.0)
    return s


def gate_block(seed=0):
    """A gatehouse block 2.1 wide (x), 1.6 deep (y, the front +y), 2.86 tall, a pointed archway in each face, a battlement on top; the flanking
    towers are the game's `Tower`s."""
    rng = random.Random(seed)
    s = Soup()
    w, d, h = 2.1, 1.6, 2.86
    m = mottle(seed, 0.09, 2.2, low=0.12, low_h=1.0)
    box(s, (-w / 2, -d / 2, -0.4), (w / 2, d / 2, h), MASON, m, skip="-z+z", bands=3)
    # the two faces' archways: a dark pointed recess with a portcullis grid, a stone surround
    for sg in (1, -1):
        F = Face(V(0, sg, 0), V(0, sg * d / 2, 0), w / 2)
        aw, ah = 0.95, 1.25
        pts = [F.at(-aw / 2 - 0.1, 0, 0.012), F.at(aw / 2 + 0.1, 0, 0.012), F.at(aw / 2 + 0.1, ah, 0.012), F.at(0, ah + 0.5, 0.012), F.at(-aw / 2 - 0.1, ah, 0.012)]
        poly(s, pts, F.n, STONE, 1.1)
        pts = [F.at(-aw / 2, 0, 0.022), F.at(aw / 2, 0, 0.022), F.at(aw / 2, ah, 0.022), F.at(0, ah + 0.42, 0.022), F.at(-aw / 2, ah, 0.022)]
        poly(s, pts, F.n, FIX, (0.12, 0.10, 0.09))
        for k in range(-2, 3):
            F.rect(s, k * aw * 0.2 - 0.015, k * aw * 0.2 + 0.015, 0.3, ah + 0.1 - abs(k) * 0.12, 0.03, WOOD, 0.9)
        for zz in (0.55, 0.95):
            F.rect(s, -aw * 0.45, aw * 0.45, zz - 0.015, zz + 0.015, 0.03, WOOD, 0.9)
    # a corbelled battlement all round
    for sg in (1, -1):
        y_in, y_out = sg * (d / 2 - 0.16), sg * (d / 2 + 0.02)
        ylo, yhi = min(y_in, y_out), max(y_in, y_out)
        for k in range(5):                              # the corbels under it
            u = -0.85 + k * 0.425
            fy = sg * d / 2
            box(s, (u - 0.07, min(fy, fy + sg * 0.1), h - 0.16), (u + 0.07, max(fy, fy + sg * 0.1), h), STONE, 1.05, skip="+z-z")
        box(s, (-w / 2 - 0.02, ylo, h), (w / 2 + 0.02, yhi, h + 0.16), MASON, m, skip="-z")
        for k in range(4):
            u = -w / 2 + 0.25 + k * (w - 0.5) / 3
            box(s, (u - 0.17, ylo, h + 0.16), (u + 0.17, yhi, h + 0.42), MASON, m, skip="-z")
            box(s, (u - 0.19, ylo - 0.02, h + 0.42), (u + 0.19, yhi + 0.02, h + 0.47), STONE, 1.12, skip="-z")
    for sx in (-1, 1):
        box(s, (sx * (w / 2 - 0.1) - 0.1, -d / 2 + 0.05, h), (sx * (w / 2 - 0.1) + 0.1, d / 2 - 0.05, h + 0.16), MASON, m, skip="-z")
    bake(s, reach=0.4, floor=0.5)
    for sl in (MASON, STONE):
        normalize(s, slots=(sl,), target=1.0)
    return s

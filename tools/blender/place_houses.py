"""The houses of the map's peoples (place_models.py packs them): one generator for each `HouseKind` of Architecture.cs. Each returns
(soup, n_body, z_eave, meta): the walls first (n_body vertices), then everything above the eaves, which the game stretches on its own.
Sizes are in the game's units (a town house 1-2 wide, a village house 2-3); the door faces +y.
"""
import math, random
from mathutils import Vector, Matrix
from world_kit import Soup, V, clamp, lerp, mix, fbm, occlude, normalize, UP
from arch_kit import *


def plank_col(seed, base=1.0):
    return mottle(seed, 0.1, 3.0, base=base, streak=0.18)


# ---------------------------------------------------------------- dormers and chimneys

def dormer(s, x, sg, yc, hd, z, rise, dw=0.3, dh=0.18, dr=0.13, at=0.55, wall_col=1.0, roof_col=1.0):
    """A little gabled dormer on the `sg` side of a roof whose ridge (along x) is at yc, half-depth hd, eaves at z: its front wall stands `at` of
    the way up the slope; the roof planes run back into the main roof, where they hide."""
    slope = rise / hd
    yf = yc + sg * hd * at
    zs = z + rise * (1 - at)
    ze_ = zs + dh
    zr_ = ze_ + dr
    yb = yf - sg * ((dh + dr) / slope) - sg * 0.04
    n = V(0, sg, 0)
    s.quad(V(x - dw / 2, yf, zs - 0.05), V(x + dw / 2, yf, zs - 0.05), V(x + dw / 2, yf, ze_), V(x - dw / 2, yf, ze_), col=wall_col, slot=WALL, n=n)
    s.tri(V(x - dw / 2, yf, ze_), V(x + dw / 2, yf, ze_), V(x, yf, zr_), col=wall_col, slot=WALL, n=n)
    ycheek = yf - sg * (dh / slope)
    for sx in (-1, 1):
        s.tri(V(x + sx * dw / 2, yf, zs - 0.01), V(x + sx * dw / 2, yf, ze_), V(x + sx * dw / 2, ycheek, ze_), col=wall_col * 0.95, slot=WALL, n=V(sx, 0, 0))
        ex = x + sx * (dw / 2 + 0.035)
        nn = V(sx * dr, 0, dw / 2 + 0.035).normalized()
        s.quad(V(ex, yf + sg * 0.04, ze_ - 0.012), V(ex, yb, ze_ - 0.012), V(x, yb, zr_), V(x, yf + sg * 0.04, zr_), col=roof_col, slot=ROOF, n=nn)
    F = Face(V(0, sg, 0), V(0, yf, 0), dw / 2)
    window(s, F, sg * x, zs + dh * 0.5 - 0.005, dw * 0.5, dh * 0.72, frame=WOOD, shutter=None, sill=False, cross=False)


def chimney_part(seed, kind):
    """A chimney stack standing on z = 0 about 1 tall and 1 across (the game scales it): 0 stone with a stepped cap, 1 brick with two pots, 2 slim."""
    s = Soup()
    m = mottle(seed, 0.12, 3.0)
    if kind == 0:
        box(s, (-0.5, -0.4, 0), (0.5, 0.4, 0.86), STONE, m, skip="-z", bands=2)
        box(s, (-0.6, -0.5, 0.86), (0.6, 0.5, 1.0), STONE, dim(m, 1.1), skip="-z")
        box(s, (-0.35, -0.25, 1.0), (0.35, 0.25, 1.04), STONE, dim(m, 0.5), skip="-z")
    elif kind == 1:
        box(s, (-0.42, -0.42, 0), (0.42, 0.42, 0.8), STONE, m, skip="-z", bands=2)
        box(s, (-0.52, -0.52, 0.8), (0.52, 0.52, 0.9), STONE, dim(m, 1.1), skip="-z")
        for sx in (-0.2, 0.2):
            lathe(s, [(0.14, 0.9), (0.14, 1.04), (0.17, 1.1)], 5, ROOF, dim(m, 1.0), cx=sx)
    else:
        box(s, (-0.34, -0.34, 0), (0.34, 0.34, 1.0), STONE, m, skip="-z", bands=2)
        box(s, (-0.42, -0.42, 1.0), (0.42, 0.42, 1.08), STONE, dim(m, 1.1), skip="-z")
    bake(s, reach=0.35, floor=0.55)
    return s


# ---------------------------------------------------------------- shared pieces

def plinth(s, w, d, pl, seed, slot=STONE, grow=0.012):
    box(s, (-w / 2 - grow, -d / 2 - grow, 0), (w / 2 + grow, d / 2 + grow, pl), slot, mottle(seed, 0.12, 3.0), skip="-z")


def gable_timber(s, sx, w, d, h, rise, seed, col=1.0):
    """Framing on a gable-end triangle (x = sx * w/2): a tie beam, a king post and two braces."""
    F = Face(V(sx, 0, 0), V(sx * w / 2, 0, 0), d / 2)
    hd = d / 2
    F.rect(s, -hd, hd, h, h + 0.05, 0.012, WOOD, col)
    F.rect(s, -0.025, 0.025, h + 0.05, h + rise * 0.95, 0.012, WOOD, col)
    for sg in (-1, 1):
        F.strip(s, sg * hd * 0.82, h + 0.05, sg * 0.03, h + rise * 0.62, 0.035, 0.013, WOOD, col)


def roof_tone(seed, amp=0.1):
    return mottle(seed + 3, amp, 2.0)


# ---------------------------------------------------------------- Timber

def timber(seed, w, d, h, pitch=0.8, sides=False, dorm=True):
    """A half-timbered house: a stone plinth, plastered panels between dark posts, the upper floor jettied out over the street, a steep roof with a dormer."""
    rng = random.Random(seed)
    s = Soup()
    pl, jet = 0.10, 0.07
    zf = pl + (h - pl) * 0.47
    wal = mottle(seed, 0.08, 1.8, low=0.14, low_h=0.4)
    wd = plank_col(seed + 2)
    plinth(s, w, d, pl, seed + 1)
    box(s, (-w / 2, -d / 2, pl), (w / 2, d / 2, zf), WALL, wal, skip="-z+z", bands=2)
    box(s, (-w / 2, -d / 2 - jet, zf), (w / 2, d / 2 + jet, h), WALL, wal, skip="+z", bands=2)
    nb = max(2, round(w / 0.5))
    us = [-w / 2 + w * i / nb for i in range(nb + 1)]
    door_bay = nb // 2
    for front in (True, False):
        sg = 1 if front else -1
        Fg = Face(V(0, sg, 0), V(0, sg * d / 2, 0), w / 2)
        Fu = Face(V(0, sg, 0), V(0, sg * (d / 2 + jet), 0), w / 2)
        for F, z0, z1 in ((Fg, pl, zf), (Fu, zf, h)):
            F.rect(s, -w / 2, w / 2, z0, z0 + 0.045, 0.012, WOOD, wd)
            F.rect(s, -w / 2, w / 2, z1 - 0.05, z1, 0.012, WOOD, wd)
            for i, u in enumerate(us):
                wid = 0.03 if 0 < i < nb else 0.04
                uu = u if sg > 0 else -u
                F.rect(s, uu - wid, uu + wid, z0 + 0.045, z1 - 0.05, 0.012, WOOD, wd)
        for i in range(nb):
            uc = (us[i] + us[i + 1]) / 2
            uf = uc if sg > 0 else -uc
            bw = us[i + 1] - us[i]
            if front and i == door_bay:
                door(s, Fg, uf, min(bw * 0.55, 0.3), (zf - pl) * 0.78, hood=ROOF if h > 1.3 else None, base=pl)
            elif i % 2 == 1 or not front:
                window(s, Fg, uf, pl + (zf - pl) * 0.58, min(bw * 0.42, 0.2), (zf - pl) * 0.42, shutter=DOOR, sill=True, cross=False, rng=rng)
            else:
                Fg.strip(s, uf - bw * 0.4, pl + 0.05, uf + bw * 0.4, zf - 0.06, 0.03, 0.013, WOOD, wd)
            window(s, Fu, uf, zf + (h - zf) * 0.52, min(bw * 0.42, 0.2), (h - zf) * 0.44, shutter=DOOR if i % 2 == 0 else None, sill=False, cross=False, rng=rng)
    if sides:
        for sx in (-1, 1):
            F = Face(V(sx, 0, 0), V(sx * w / 2, 0, 0), d / 2)
            window(s, F, 0, zf + (h - zf) * 0.5, 0.18, (h - zf) * 0.42, shutter=DOOR, sill=False, cross=False, rng=rng)
            window(s, F, d * 0.24, pl + (zf - pl) * 0.55, 0.16, (zf - pl) * 0.4, shutter=None, sill=True, cross=False, rng=rng)
    n_body = len(s.P)
    rise = (d + 2 * jet) * pitch
    gable_roof(s, -w / 2, w / 2, -d / 2 - jet, d / 2 + jet, h, rise, oe=0.10, og=0.05, col=roof_tone(seed), ends_col=wal, rows=4, rng=rng, board_col=wd)
    for sx in (-1, 1):
        gable_timber(s, sx * 1.0, w + 0.1, d + 2 * jet, h, rise, seed, wd)
    if dorm and h > 1.3 and w > 1.3:
        dormer(s, rng.choice((-1, 1)) * w * 0.2, 1, 0.0, d / 2 + jet, h, rise, dw=0.36, dh=0.22, dr=0.15, wall_col=1.0, roof_col=roof_tone(seed + 4, 0.05))
    return s, n_body, h, dict(rise=rise, pitch=pitch)


# ---------------------------------------------------------------- Stone

def stone(seed, w, d, h, pitch=0.55, sides=False):
    """A stone house: rubble walls on a battered plinth, quoined corners, small deep windows under lintels, a slate roof with coped gables."""
    rng = random.Random(seed)
    s = Soup()
    pl = 0.12
    m = mottle(seed, 0.10, 2.6, low=0.16, low_h=0.5)
    box(s, (-w / 2 - 0.03, -d / 2 - 0.03, 0), (w / 2 + 0.03, d / 2 + 0.03, pl), MASON, dim(m, 1.05), skip="-z")
    box(s, (-w / 2, -d / 2, pl), (w / 2, d / 2, h), MASON, m, skip="-z+z", bands=2)
    for front in (True, False):
        sg = 1 if front else -1
        F = Face(V(0, sg, 0), V(0, sg * d / 2, 0), w / 2)
        for ci in (-1, 1):                        # quoins: long and short stones up each corner
            for k in range(3):
                z0 = pl + 0.04 + k * (h - pl - 0.06) / 3
                lw = 0.11 if k % 2 == 0 else 0.07
                u0 = ci * (w / 2) - ci * lw
                F.rect(s, min(u0, ci * w / 2), max(u0, ci * w / 2), z0, z0 + (h - pl - 0.06) / 3 - 0.02, 0.008, STONE, 1.1)
        if front:
            door(s, F, -w * 0.2, 0.24, (h - pl) * 0.66, slot=WOOD, frame=STONE, arch=True, base=pl, col=plank_col(seed))
            nw = 2 if w > 1.7 else 1
            for k in range(nw):
                window(s, F, w * (0.18 + 0.24 * k), pl + (h - pl) * 0.55, 0.15, 0.2, frame=STONE, shutter=None, sill=True, cross=True, lintel=STONE, rng=rng)
        else:
            window(s, F, w * 0.15, pl + (h - pl) * 0.55, 0.15, 0.2, frame=STONE, shutter=None, sill=True, cross=True, lintel=STONE, rng=rng)
    if sides:
        for sx in (-1, 1):
            F = Face(V(sx, 0, 0), V(sx * w / 2, 0, 0), d / 2)
            window(s, F, d * 0.2 * sx, pl + (h - pl) * 0.55, 0.13, 0.18, frame=STONE, shutter=None, sill=True, cross=True, lintel=STONE, rng=rng)
    n_body = len(s.P)
    rise = d * pitch
    gable_roof(s, -w / 2, w / 2, -d / 2, d / 2, h, rise, oe=0.09, og=0.015, col=roof_tone(seed, 0.12), ends=MASON, ends_col=m, rows=4, rng=rng, boards=STONE, board_w=0.07, board_col=1.15)
    return s, n_body, h, dict(rise=rise, pitch=pitch)


# ---------------------------------------------------------------- Stucco

def stucco(seed, w, d, h, pitch=0.38, sides=False):
    """A plastered city house: a stone base, a cornice, tall arched windows with shutters, a balcony over the door, a hipped tile roof."""
    rng = random.Random(seed)
    s = Soup()
    pl = 0.13
    wal = mottle(seed, 0.07, 1.6, low=0.1, low_h=0.5)
    plinth(s, w, d, pl, seed + 1, grow=0.015)
    box(s, (-w / 2, -d / 2, pl), (w / 2, d / 2, h), WALL, wal, skip="-z+z", bands=2)
    box(s, (-w / 2 - 0.04, -d / 2 - 0.04, h - 0.08), (w / 2 + 0.04, d / 2 + 0.04, h), WALL, 1.08, skip="-z+z")      # the cornice
    zf = pl + (h - pl) * 0.5
    two = h > 1.45
    nb = 2 if w < 1.9 else 3
    for front in (True, False):
        sg = 1 if front else -1
        F = Face(V(0, sg, 0), V(0, sg * d / 2, 0), w / 2)
        F.rect(s, -w / 2, w / 2, zf - 0.02, zf + 0.02, 0.012, STONE, 1.1) if two else None      # a string course
        for i in range(nb):
            u = (-w / 2 + w * (i + 0.5) / nb) * (1 if front else -1)
            uf = u
            if front and i == nb // 2:
                door(s, F, uf, 0.3, (zf if two else h) * 0.55 - pl, slot=DOOR, frame=STONE, arch=True, base=pl, hood=None)
            else:
                window(s, F, uf, pl + ((zf if two else h) - pl) * 0.6, 0.15, 0.3 if not two else 0.26, frame=STONE, shutter=DOOR, sill=True, cross=True, arch=True, rng=rng)
            if two:
                window(s, F, uf, zf + (h - zf) * 0.45, 0.15, 0.27, frame=STONE, shutter=DOOR, sill=False, cross=True, arch=True, rng=rng)
        if front and two:                         # a little balcony over the door
            ub = 0.0
            a, b = F.at(-0.26, zf - 0.02, 0.0), F.at(0.26, zf - 0.02, 0.0)
            o = F.n * 0.16
            s.quad(a + Z * 0.0, b + Z * 0.0, b + o, a + o, col=1.05, slot=STONE, n=Z)
            s.quad(a + o, b + o, b + o - Z * 0.05, a + o - Z * 0.05, col=0.9, slot=STONE, n=F.n)
            for k in range(5):
                uu = -0.24 + k * 0.12
                F.rect(s, uu - 0.012, uu + 0.012, zf, zf + 0.12, 0.15, WOOD, 0.9)
            F.rect(s, -0.26, 0.26, zf + 0.12, zf + 0.14, 0.15, WOOD, 0.95)
    if sides:
        for sx in (-1, 1):
            F = Face(V(sx, 0, 0), V(sx * w / 2, 0, 0), d / 2)
            window(s, F, 0, pl + ((zf if two else h) - pl) * 0.6, 0.14, 0.26, frame=STONE, shutter=DOOR, sill=True, cross=True, arch=True, rng=rng)
            if two:
                window(s, F, 0, zf + (h - zf) * 0.45, 0.14, 0.25, frame=STONE, shutter=DOOR, sill=False, cross=True, arch=True, rng=rng)
    n_body = len(s.P)
    rise = min(w, d) * pitch
    hip_roof(s, -w / 2 - 0.04, w / 2 + 0.04, -d / 2 - 0.04, d / 2 + 0.04, h, rise, oe=0.1, col=roof_tone(seed, 0.12), rows=4, rng=rng)
    return s, n_body, h, dict(rise=rise, pitch=pitch)


# ---------------------------------------------------------------- Tall

def tall(seed, w, d, h, pitch=0.85, gable="stepped", sides=False):
    """A narrow canal house: three floors of tall windows, a hoist beam, and its gable (stepped, bell-necked or plain) on the street."""
    rng = random.Random(seed)
    s = Soup()
    pl = 0.12
    wal = mottle(seed, 0.07, 1.8, low=0.1, low_h=0.6)
    plinth(s, w, d, pl, seed + 1)
    box(s, (-w / 2, -d / 2, pl), (w / 2, d / 2, h), WALL, wal, skip="-z+z", bands=3)
    floors = 3 if h > 2.2 else 2
    fz = [pl + (h - pl) * k / floors for k in range(floors + 1)]
    cols = 2 if w > 1.05 else 1
    for front in (True, False):
        sg = 1 if front else -1
        F = Face(V(0, sg, 0), V(0, sg * d / 2, 0), w / 2)
        for k in range(1, floors):
            F.rect(s, -w / 2, w / 2, fz[k] - 0.02, fz[k] + 0.02, 0.012, STONE, 1.12)
        for fl in range(floors):
            for c in range(cols):
                u = (-w / 2 + w * (c + 0.5) / cols) * (1 if front else -1)
                zc = fz[fl] + (fz[fl + 1] - fz[fl]) * (0.52 if fl else 0.56)
                if front and fl == 0 and c == 0:
                    door(s, F, u, 0.24, (fz[1] - pl) * 0.7, slot=DOOR, frame=STONE, arch=False, base=pl, hood=None)
                else:
                    window(s, F, u, zc, min(0.2, w / cols * 0.4), (fz[fl + 1] - fz[fl]) * 0.52, frame=WOOD if fl else STONE, shutter=DOOR if (fl + c) % 2 == 0 else None, sill=True, cross=True, rng=rng)
    if sides:
        for sx in (-1, 1):
            F = Face(V(sx, 0, 0), V(sx * w / 2, 0, 0), d / 2)
            for fl in range(floors):
                window(s, F, 0, fz[fl] + (fz[fl + 1] - fz[fl]) * 0.52, 0.14, (fz[fl + 1] - fz[fl]) * 0.45, frame=WOOD, shutter=None, sill=False, cross=False, rng=rng)
    n_body = len(s.P)
    rise = w * pitch
    # the roof: ridge along y (front to back), built on swapped axes then turned a quarter
    r = Soup()
    gable_roof(r, -d / 2, d / 2, -w / 2, w / 2, h, rise, oe=0.07, og=0.0, col=roof_tone(seed, 0.1), ends_open=True, rows=4, rng=rng, boards=None, thick=0.04)
    rot90(r)           # x -> y: the ridge now runs along y; the front is +y
    s.append(r)
    fy = d / 2                      # the front gable: a stepped or bell-necked parapet on the front plane, a plain triangle behind
    hw = w / 2
    s.tri(V(-hw, -d / 2, h), V(hw, -d / 2, h), V(0, -d / 2, h + rise), col=wal, slot=WALL, n=V(0, -1, 0))
    if gable == "stepped":
        n_st = 3
        sw = hw / (n_st + 0.5)
        for side in (-1, 1):
            for k in range(n_st):
                u0, u1 = hw - (k + 1) * sw, hw - k * sw
                zt = h + rise * (k + 1) / (n_st + 0.5) + 0.04
                lo, hi_ = (u0, u1) if side > 0 else (-u1, -u0)
                s.quad(V(lo, fy, h - 0.0), V(hi_, fy, h), V(hi_, fy, zt), V(lo, fy, zt), col=wal, slot=WALL, n=V(0, 1, 0))
                s.quad(V(lo, fy - 0.07, zt), V(hi_, fy - 0.07, zt), V(hi_, fy, zt), V(lo, fy, zt), col=1.12, slot=STONE, n=Z)
        s.quad(V(-sw, fy, h), V(sw, fy, h), V(sw, fy, h + rise + 0.04), V(-sw, fy, h + rise + 0.04), col=wal, slot=WALL, n=V(0, 1, 0))
        s.quad(V(-sw, fy - 0.07, h + rise + 0.04), V(sw, fy - 0.07, h + rise + 0.04), V(sw, fy, h + rise + 0.04), V(-sw, fy, h + rise + 0.04), col=1.12, slot=STONE, n=Z)
    elif gable == "bell":
        prof = [(0, 1.1), (0.16, 1.04), (0.26, 0.9), (0.42, 0.78), (0.7, 0.7), (0.78, 0.5), (0.9, 0.3), (1.0, 0.12), (1.0, 0.0)]
        pts = [V(-p[0] * hw, fy, h + p[1] * rise) for p in reversed(prof)] + [V(p[0] * hw, fy, h + p[1] * rise) for p in prof[1:]]
        pts = [V(-hw, fy, h)] + [p for p in pts] + [V(hw, fy, h)]
        poly_base = V(0, fy, h)
        for i in range(len(pts) - 1):
            s.tri(poly_base, pts[i], pts[i + 1], col=wal, slot=WALL, n=V(0, 1, 0))
        for i in range(len(pts) - 2):                                  # a coping along the curve
            a, b = pts[i + 1], pts[i + 2]
            s.quad(a - V(0, 0.07, 0), b - V(0, 0.07, 0), b, a, col=1.12, slot=STONE, n=Z)
        s.tri(V(-0.04, fy, h + rise * 1.1), V(0.04, fy, h + rise * 1.1), V(0, fy, h + rise * 1.1 + 0.16), col=1.12, slot=STONE, n=V(0, 1, 0))
    else:               # plain: a triangle with a coping and a finial
        s.tri(V(-hw, fy, h), V(hw, fy, h), V(0, fy, h + rise), col=wal, slot=WALL, n=V(0, 1, 0))
        for sgn in (-1, 1):
            a, b = V(sgn * hw, fy, h), V(0, fy, h + rise)
            s.quad(a - V(0, 0.07, 0), b - V(0, 0.07, 0), b, a, col=1.12, slot=STONE, n=V(0, 0.3, 1).normalized())
    # the hoist beam and a hook, in the gable
    F = Face(V(0, 1, 0), V(0, fy, 0), hw)
    window(s, F, 0, h + rise * 0.28, 0.16, 0.22, frame=WOOD, shutter=DOOR, sill=False, cross=False, rng=rng)
    box(s, (-0.03, fy, h + rise * 0.42), (0.03, fy + 0.18, h + rise * 0.46), WOOD, 0.9, skip="-z")
    return s, n_body, h, dict(rise=rise, pitch=pitch, tags=[gable])


# ---------------------------------------------------------------- Cube

def cube(seed, w, d, h, upper=True, dome=False, awning=False, sides=False):
    """A flat-roofed block of whitewash or adobe: a parapet, beam-ends under it, an arched door and small shuttered windows, maybe a room on the roof."""
    rng = random.Random(seed)
    s = Soup()
    pl = 0.07
    wal = mottle(seed, 0.07, 1.5, low=0.12, low_h=0.35)
    plinth(s, w, d, pl, seed + 1, grow=0.01)
    box(s, (-w / 2, -d / 2, pl), (w / 2, d / 2, h), WALL, wal, skip="-z+z", bands=2)
    nb = 2 if w > 1.3 else 1
    for front in (True, False):
        sg = 1 if front else -1
        F = Face(V(0, sg, 0), V(0, sg * d / 2, 0), w / 2)
        if front:
            door(s, F, -w * 0.18 if nb > 1 else 0.0, 0.26, (h - pl) * 0.62, slot=DOOR, frame=WALL, arch=True, base=pl, step=True)
            window(s, F, w * 0.24 if nb > 1 else w * 0.3, pl + (h - pl) * 0.62, 0.15, 0.17, frame=WALL, shutter=DOOR, sill=True, cross=False, arch=False, rng=rng)
        else:
            window(s, F, 0.0, pl + (h - pl) * 0.62, 0.15, 0.17, frame=WALL, shutter=DOOR, sill=True, cross=False, rng=rng)
        if front:                               # the roof beams stand out of the wall under the parapet
            for k in range(5 if w > 1.5 else 3):
                u = -w / 2 + w * (k + 0.5) / (5 if w > 1.5 else 3)
                box(s, (u - 0.03, d / 2, h - 0.12), (u + 0.03, d / 2 + 0.09, h - 0.06), WOOD, 0.95, skip="-y-z")
    if sides:
        for sx in (-1, 1):
            F = Face(V(sx, 0, 0), V(sx * w / 2, 0, 0), d / 2)
            window(s, F, d * 0.15, pl + (h - pl) * 0.62, 0.14, 0.16, frame=WALL, shutter=DOOR, sill=True, cross=False, rng=rng)
    n_body = len(s.P)
    # above the walls: the parapet, a room on the roof, perhaps a dome or an awning (all measured from the eaves, z = h)
    zp = h
    pw = 0.07
    box(s, (-w / 2 - 0.02, -d / 2 - 0.02, zp), (w / 2 + 0.02, -d / 2 + pw, zp + 0.11), WALL, 1.05, skip="-z")
    box(s, (-w / 2 - 0.02, d / 2 - pw, zp), (w / 2 + 0.02, d / 2 + 0.02, zp + 0.11), WALL, 1.05, skip="-z")
    box(s, (-w / 2 - 0.02, -d / 2 + pw, zp), (-w / 2 + pw, d / 2 - pw, zp + 0.11), WALL, 1.05, skip="-z")
    box(s, (w / 2 - pw, -d / 2 + pw, zp), (w / 2 + 0.02, d / 2 - pw, zp + 0.11), WALL, 1.05, skip="-z")
    s.quad(V(-w / 2 + pw, -d / 2 + pw, zp), V(w / 2 - pw, -d / 2 + pw, zp), V(w / 2 - pw, d / 2 - pw, zp), V(-w / 2 + pw, d / 2 - pw, zp), col=0.95, slot=WALL, n=Z)
    rise = 0.0
    if upper and w > 1.3:
        uw, ud, uh = w * 0.42, d * 0.55, 0.38
        ux, uy = rng.choice((-1, 1)) * w * 0.2, -d * 0.1
        box(s, (ux - uw / 2, uy - ud / 2, zp + 0.11), (ux + uw / 2, uy + ud / 2, zp + 0.11 + uh), WALL, wal, skip="-z", bands=1)
        F = Face(V(0, 1, 0), V(0, uy + ud / 2, 0), uw / 2)
        window(s, F, ux, zp + 0.11 + uh * 0.55, 0.12, 0.15, frame=WALL, shutter=DOOR, sill=False, cross=False, rng=rng)
        box(s, (ux - uw / 2 - 0.02, uy - ud / 2 - 0.02, zp + 0.11 + uh), (ux + uw / 2 + 0.02, uy + ud / 2 + 0.02, zp + 0.11 + uh + 0.04), WALL, 1.1, skip="-z")
    if dome:
        r_ = min(w, d) * 0.26
        lathe(s, [(r_ * math.cos(a), zp + 0.11 + r_ * 0.95 * math.sin(a)) for a in (0, 0.4, 0.8, 1.2, 1.45, math.pi / 2)][:-1] + [(0.0, zp + 0.11 + r_ * 0.95)], 8, WALL, 1.08, smooth=0.9)
    if awning:
        for sx in (-1, 1):
            box(s, (sx * w * 0.4 - 0.02, d / 2 + 0.28, zp - h + 0.0), (sx * w * 0.4 + 0.02, d / 2 + 0.32, zp - 0.2), WOOD, 0.9, skip="-z")
        s.quad(V(-w * 0.43, d / 2, zp - 0.12), V(w * 0.43, d / 2, zp - 0.12), V(w * 0.43, d / 2 + 0.34, zp - 0.2), V(-w * 0.43, d / 2 + 0.34, zp - 0.2), col=0.95, slot=ROOF, n=V(0, 0.3, 1).normalized())
    return s, n_body, h, dict(rise=0.0, pitch=0.0)


# ---------------------------------------------------------------- Cabin

def cabin(seed, w, d, h, pitch=0.95, sides=False):
    """A log cabin: courses of round logs notched at the corners, a steep plank roof with long eaves, a stone chimney."""
    rng = random.Random(seed)
    s = Soup()
    pl = 0.06
    nlog = max(4, int(round((h - pl) / 0.17)))
    lh = (h - pl) / nlog
    base = mottle(seed, 0.12, 3.0, streak=0.12)

    def logs(p, n):
        k = int(clamp((p.z - pl) / lh, 0, nlog - 1))
        return base(p, n) * (1.07 if k % 2 == 0 else 0.93)
    plinth(s, w, d, pl, seed + 1, grow=0.02)
    box(s, (-w / 2, -d / 2, pl), (w / 2, d / 2, h), WOOD, logs, skip="-z+z", bands=nlog)
    for k in range(nlog):          # log ends standing out at the corners, courses alternating
        z0 = pl + k * lh
        for cx in (-1, 1):
            for cy in (-1, 1):
                ex = V(cx * (w / 2 + 0.07), cy * (d / 2 - 0.06), z0 + lh / 2) if k % 2 == 0 else V(cx * (w / 2 - 0.06), cy * (d / 2 + 0.07), z0 + lh / 2)
                nrm = V(cx, 0, 0) if k % 2 == 0 else V(0, cy, 0)
                tan = V(0, 1, 0) if k % 2 == 0 else V(1, 0, 0)
                rect(s, ex, tan, Z, 0.12, lh * 0.9, nrm, WOOD, 1.2)
    F = Face(V(0, 1, 0), V(0, d / 2, 0), w / 2)
    door(s, F, -w * 0.2, 0.22, (h - pl) * 0.7, slot=DOOR, frame=WOOD, base=pl, step=True, hood=ROOF if w > 1.4 else None)
    window(s, F, w * 0.22, pl + (h - pl) * 0.58, 0.15, 0.18, frame=WOOD, shutter=DOOR, sill=True, cross=True, rng=rng)
    B = Face(V(0, -1, 0), V(0, -d / 2, 0), w / 2)
    window(s, B, 0.0, pl + (h - pl) * 0.58, 0.15, 0.18, frame=WOOD, shutter=DOOR, sill=True, cross=True, rng=rng)
    if sides:
        for sx in (-1, 1):
            Fs = Face(V(sx, 0, 0), V(sx * w / 2, 0, 0), d / 2)
            window(s, Fs, 0.0, pl + (h - pl) * 0.58, 0.14, 0.17, frame=WOOD, shutter=DOOR, sill=True, cross=False, rng=rng)
    n_body = len(s.P)
    rise = d * pitch
    gable_roof(s, -w / 2, w / 2, -d / 2, d / 2, h, rise, oe=0.14, og=0.12, col=mottle(seed + 3, 0.1, 2.4, streak=0.2), ends=WOOD, ends_col=logs, rows=5, lip=0.012, rng=rng, board_col=1.1, board_w=0.07)
    return s, n_body, h, dict(rise=rise, pitch=pitch)


# ---------------------------------------------------------------- Hall

def hall(seed, w, d, h, pitch=0.6, sides=False):
    """A long hall: upright planks, a thick turf roof, the gable beams crossed and carried up into horns."""
    rng = random.Random(seed)
    s = Soup()
    pl = 0.07
    plank = mottle(seed, 0.1, 3.0, streak=0.3)
    plinth(s, w, d, pl, seed + 1, grow=0.02)
    box(s, (-w / 2, -d / 2, pl), (w / 2, d / 2, h), WOOD, plank, skip="-z+z", bands=2)
    for front in (True, False):
        sg = 1 if front else -1
        F = Face(V(0, sg, 0), V(0, sg * d / 2, 0), w / 2)
        n = int(w / 0.22)
        for k in range(n):                       # plank joints
            u = -w / 2 + w * (k + 0.5) / n
            F.rect(s, u - 0.004, u + 0.004, pl, h, 0.006, WOOD, 0.6)
        for k in (-1, 1):                          # the posts that carry the roof
            F.rect(s, k * w / 2 - 0.05 + (0.05 if k < 0 else 0), k * w / 2 + 0.05 - (0.05 if k > 0 else 0), pl, h, 0.012, WOOD, 0.8)
        if front:
            door(s, F, w * 0.12, 0.26, (h - pl) * 0.8, slot=WOOD, frame=WOOD, base=pl, step=True, col=0.7, fcol=1.1)
            window(s, F, -w * 0.25, pl + (h - pl) * 0.62, 0.1, 0.12, frame=WOOD, shutter=None, sill=False, cross=False, rng=rng)
    n_body = len(s.P)
    rise = d * pitch * 1.2
    # the turf: a thick roof, its edge a dark rim of earth, its top lumpy
    gable_roof(s, -w / 2, w / 2, -d / 2, d / 2, h, rise, oe=0.13, og=0.05, col=mottle(seed + 3, 0.16, 3.0), ends=WOOD, ends_col=plank, rows=3, lip=0.02, thick=0.1, rng=rng, ridge_col=1.0, boards=None)
    for sx in (-1, 1):                         # crossed gable beams with horn ends
        xe = sx * (w / 2 + 0.07)
        for sg in (-1, 1):
            a = V(xe, sg * (d / 2 + 0.1), h - 0.02)
            b = V(xe, -sg * 0.0, h + rise + 0.06)
            bb = V(xe, -sg * (-0.02), h + rise + 0.2)
            nrm = V(sx, 0, 0)
            side = V(0, 0, 1).cross(nrm) * 0.03
            s.quad(a - side, a + side, bb + side, bb - side, col=0.9, slot=WOOD, n=nrm)
    return s, n_body, h, dict(rise=rise, pitch=pitch)


# ---------------------------------------------------------------- Chalet

def chalet(seed, w, d, h, pitch=0.42, sides=False):
    """A mountain chalet: white stone below, dark timber above with a gallery round the front, a wide low roof of shingles."""
    rng = random.Random(seed)
    s = Soup()
    pl = 0.07
    zs = h * 0.46
    m = mottle(seed, 0.08, 2.0, low=0.12, low_h=0.5)
    wd = plank_col(seed + 2)
    plinth(s, w, d, pl, seed + 1, grow=0.015)
    box(s, (-w / 2, -d / 2, pl), (w / 2, d / 2, zs), MASON, m, skip="-z+z", bands=1)
    box(s, (-w / 2 - 0.02, -d / 2 - 0.02, zs), (w / 2 + 0.02, d / 2 + 0.02, h), WOOD, wd, skip="-z+z", bands=2)
    for front in (True, False):
        sg = 1 if front else -1
        Fg = Face(V(0, sg, 0), V(0, sg * d / 2, 0), w / 2)
        Fu = Face(V(0, sg, 0), V(0, sg * (d / 2 + 0.02), 0), w / 2)
        if front:
            door(s, Fg, -w * 0.18, 0.24, (zs - pl) * 0.8, slot=WOOD, frame=STONE, base=pl, step=True, col=0.7)
            window(s, Fg, w * 0.2, pl + (zs - pl) * 0.55, 0.14, 0.17, frame=WOOD, shutter=None, sill=True, cross=True, rng=rng)
        for c in range(2):
            u = (-w * 0.2 + c * w * 0.4) * (1 if front else -1)
            window(s, Fu, u, zs + (h - zs) * 0.5, 0.15, (h - zs) * 0.5, frame=WOOD, shutter=DOOR, sill=False, cross=False, rng=rng)
        for k in range(1, 5):                   # vertical boarding
            u = -w / 2 + w * k / 5
            Fu.rect(s, u - 0.004, u + 0.004, zs, h, 0.006, WOOD, 0.62)
    # the gallery on the front: a deck, a rail and posts
    gz = zs + 0.02
    box(s, (-w / 2 - 0.02, d / 2, gz - 0.05), (w / 2 + 0.02, d / 2 + 0.18, gz), WOOD, wd, skip="-z")
    for k in range(9):
        u = -w / 2 + w * k / 8
        box(s, (u - 0.012, d / 2 + 0.16, gz), (u + 0.012, d / 2 + 0.18, gz + 0.13), WOOD, 0.85, skip="-z")
    box(s, (-w / 2, d / 2 + 0.15, gz + 0.13), (w / 2, d / 2 + 0.19, gz + 0.16), WOOD, 1.0, skip="-z")
    n_body = len(s.P)
    rise = d * pitch
    gable_roof(s, -w / 2, w / 2, -d / 2, d / 2, h, rise, oe=0.26, og=0.16, col=mottle(seed + 3, 0.1, 2.6, streak=0.12), ends=WOOD, ends_col=wd, rows=5, lip=0.012, rng=rng, board_col=wd)
    return s, n_body, h, dict(rise=rise, pitch=pitch)


# ---------------------------------------------------------------- the sizes the game's lots come in

# kind -> (generator, [(w, d, h, options)])
HOUSES = {
    "Timber": (timber, [(1.15, 1.05, 1.3, {}), (1.5, 1.2, 1.45, {}), (1.9, 1.3, 1.65, {}), (2.3, 1.75, 1.25, {"sides": True}), (2.8, 2.0, 1.4, {"sides": True})]),
    "Stone": (stone, [(1.1, 1.0, 1.15, {}), (1.5, 1.15, 1.25, {}), (1.9, 1.3, 1.4, {}), (2.4, 1.8, 1.25, {"sides": True}), (2.8, 2.0, 1.4, {"sides": True})]),
    "Stucco": (stucco, [(1.4, 1.2, 1.4, {}), (1.8, 1.35, 1.65, {}), (2.2, 1.5, 1.9, {}), (2.5, 2.0, 1.4, {"sides": True}), (2.8, 2.2, 1.55, {"sides": True})]),
    "Tall": (tall, [(1.0, 1.1, 2.1, {"gable": "stepped"}), (1.25, 1.25, 2.4, {"gable": "stepped"}), (1.5, 1.35, 2.7, {"gable": "stepped"}),
                    (1.0, 1.1, 2.1, {"gable": "bell"}), (1.25, 1.25, 2.4, {"gable": "bell"}), (1.5, 1.35, 2.7, {"gable": "bell"}),
                    (1.1, 1.2, 2.2, {"gable": "plain"}), (1.4, 1.3, 2.6, {"gable": "plain"})]),
    "Cube": (cube, [(1.2, 1.1, 1.0, {"upper": False}), (1.5, 1.3, 1.4, {"upper": True}), (1.9, 1.4, 1.7, {"upper": True, "dome": True}),
                    (2.1, 1.9, 1.15, {"upper": True, "sides": True}), (2.3, 2.1, 1.4, {"upper": True, "awning": True, "sides": True})]),
    "Cabin": (cabin, [(1.2, 1.1, 1.05, {}), (1.6, 1.3, 1.15, {}), (2.4, 1.8, 1.2, {"sides": True}), (2.8, 2.0, 1.35, {"sides": True})]),
    "Hall": (hall, [(1.8, 1.2, 0.95, {}), (2.4, 1.3, 0.95, {}), (3.5, 1.8, 0.95, {"sides": True}), (4.0, 2.0, 1.0, {"sides": True})]),
    "Chalet": (chalet, [(1.5, 1.25, 1.45, {}), (1.9, 1.4, 1.6, {}), (2.4, 2.0, 1.5, {"sides": True}), (2.8, 2.2, 1.6, {"sides": True})]),
}

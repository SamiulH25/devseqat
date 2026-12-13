"""Architecture for the map's Blender models (place_models.py): walls, roofs, windows, doors, chimneys, turned shapes, all laid as a Soup
(world_kit.py) that carries a slot at every vertex.

Authored in Blender's axes (x right, y toward the front, z up), metres, standing on z = 0 with the origin at the middle of the footprint. A
house's FRONT (its door) faces +y, which is -d in the game (World.Kit.cs `Dwelling`). The game colours a vertex by its SLOT: every slot but FIX
takes the people's colour (the style's wall, roof, wood, stone ...) times the grey the model carries (baked occlusion, mottling), so one house
serves every people. Keep the slots in step with `PlaceKit3D.cs`.
"""
import math, random
from mathutils import Vector, Matrix
from world_kit import Soup, V, clamp, lerp, mix, fbm, occlude, normalize, UP

# slot ids: what the game colours each by (PlaceKit3D.cs)
FIX, WALL, ROOF, WOOD, STONE, DOOR, GLASS, CAP, MASON = range(9)

X, Y, Z = V(1, 0, 0), V(0, 1, 0), V(0, 0, 1)


def mottle(seed, amp=0.07, scale=1.4, low=0.0, low_h=0.5, base=1.0, streak=0.0, tint=None):
    """A grey (or tinted) colour function: `base`, mottled by `amp`, streaked down the wall by `streak`, dirtied toward the ground by `low`."""
    rr = random.Random(seed)
    off = V(rr.random() * 80, rr.random() * 80, rr.random() * 80)

    def f(p, n):
        k = base * (1 + amp * fbm(p * scale + off))
        if streak:
            k *= 1 + streak * fbm(V(p.x * 5, p.y * 5, p.z * 0.6) + off)
        if low:
            k *= 1 - low * clamp(1 - p.z / low_h) ** 1.4
        return (k * tint[0], k * tint[1], k * tint[2]) if tint else k
    return f


def dim(col, k):
    """`col` (a grey or a function) times k."""
    return (lambda p, n: (col(p, n) if callable(col) else col) * k)


# ---------------------------------------------------------------- planar shapes

def rect(s, c, u, v, w, h, n, slot, col=1.0):
    """A flat rectangle about c: w along unit u, h along unit v, lit as facing n."""
    c = Vector(c)
    s.quad(c - u * (w / 2) - v * (h / 2), c + u * (w / 2) - v * (h / 2), c + u * (w / 2) + v * (h / 2), c - u * (w / 2) + v * (h / 2), col=col, slot=slot, n=n)


def poly(s, pts, n, slot, col=1.0):
    """A convex polygon fanned from its first point."""
    for i in range(1, len(pts) - 1):
        s.tri(pts[0], pts[i], pts[i + 1], col=col, slot=slot, n=n)


def box(s, lo, hi, slot, col=1.0, skip="", bands=1):
    """An axis-aligned box lo..hi (corner tuples); `skip` names faces to leave out ('-z' ...); `bands` splits the four sides into rows so the
    baked occlusion has vertices to land on."""
    x0, y0, z0 = lo
    x1, y1, z1 = hi
    zs = [lerp(z0, z1, i / bands) for i in range(bands + 1)]
    sides = {"+y": ((x1, y1), (x0, y1), V(0, 1, 0)), "-y": ((x0, y0), (x1, y0), V(0, -1, 0)),
             "+x": ((x1, y0), (x1, y1), V(1, 0, 0)), "-x": ((x0, y1), (x0, y0), V(-1, 0, 0))}
    for name, (a, b, n) in sides.items():
        if name in skip:
            continue
        for i in range(bands):
            s.quad(V(a[0], a[1], zs[i]), V(b[0], b[1], zs[i]), V(b[0], b[1], zs[i + 1]), V(a[0], a[1], zs[i + 1]), col=col, slot=slot, n=n)
    if "+z" not in skip:
        s.quad(V(x0, y0, z1), V(x1, y0, z1), V(x1, y1, z1), V(x0, y1, z1), col=col, slot=slot, n=Z)
    if "-z" not in skip:
        s.quad(V(x0, y1, z0), V(x1, y1, z0), V(x1, y0, z0), V(x0, y0, z0), col=col, slot=slot, n=-Z)


def prism_h(s, ring, z0, z1, slot, col=1.0, top=True, bands=1, smooth=0.0):
    """A vertical prism over a polygon `ring` ((x, y) points, anticlockwise from above): walls from z0 to z1, a lid if `top`. `smooth` blends
    the side normals toward the radial direction (a round tower out of eight sides)."""
    zs = [lerp(z0, z1, i / bands) for i in range(bands + 1)]
    cx = sum(p[0] for p in ring) / len(ring)
    cy = sum(p[1] for p in ring) / len(ring)
    n_ = len(ring)
    for k in range(n_):
        a, b = ring[k], ring[(k + 1) % n_]
        e = V(b[0] - a[0], b[1] - a[1], 0)
        nrm = V(e.y, -e.x, 0).normalized()
        na = nb = nrm
        if smooth:
            na = nrm.lerp(V(a[0] - cx, a[1] - cy, 0).normalized(), smooth).normalized()
            nb = nrm.lerp(V(b[0] - cx, b[1] - cy, 0).normalized(), smooth).normalized()
        for i in range(bands):
            s.tri(V(a[0], a[1], zs[i]), V(b[0], b[1], zs[i]), V(b[0], b[1], zs[i + 1]), col=col, slot=slot, na=na, nb=nb, nc=nb)
            s.tri(V(a[0], a[1], zs[i]), V(b[0], b[1], zs[i + 1]), V(a[0], a[1], zs[i + 1]), col=col, slot=slot, na=na, nb=nb, nc=na)
    if top:
        for k in range(1, n_ - 1):
            s.tri(V(ring[0][0], ring[0][1], z1), V(ring[k][0], ring[k][1], z1), V(ring[k + 1][0], ring[k + 1][1], z1), col=col, slot=slot, n=Z)


def ngon(n, r, rot=0.0, cx=0.0, cy=0.0):
    return [(cx + math.cos(rot + i * math.tau / n) * r, cy + math.sin(rot + i * math.tau / n) * r) for i in range(n)]


def lathe(s, prof, sides, slot, col=1.0, rot=0.0, smooth=0.9, cx=0.0, cy=0.0, close_top=True):
    """A shape turned on a lathe: `prof` = [(radius, z)] from the bottom up (a last radius of 0 closes on a point); `smooth` rounds the shading."""
    rings = []
    for r, z in prof:
        rings.append([V(cx + math.cos(rot + i * math.tau / sides) * r, cy + math.sin(rot + i * math.tau / sides) * r, z) for i in range(sides)])
    for k in range(len(prof) - 1):
        (ra, za), (rb, zb) = prof[k], prof[k + 1]
        slope = (ra - rb) / max(zb - za, 1e-4)
        for i in range(sides):
            j = (i + 1) % sides
            a0 = rot + i * math.tau / sides
            a1 = rot + j * math.tau / sides
            am = (a0 + a1) / 2
            nf = V(math.cos(am), math.sin(am), slope).normalized()
            n0 = nf.lerp(V(math.cos(a0), math.sin(a0), slope).normalized(), smooth).normalized()
            n1 = nf.lerp(V(math.cos(a1), math.sin(a1), slope).normalized(), smooth).normalized()
            p00, p10, p11, p01 = rings[k][i], rings[k][j], rings[k + 1][j], rings[k + 1][i]
            if rb < 1e-4:
                s.tri(p00, p10, p11, col=col, slot=slot, na=n0, nb=n1, nc=n1)
            else:
                s.tri(p00, p10, p11, col=col, slot=slot, na=n0, nb=n1, nc=n1)
                s.tri(p00, p11, p01, col=col, slot=slot, na=n0, nb=n1, nc=n0)
    if close_top and prof[-1][0] > 1e-4:
        top = V(cx, cy, prof[-1][1])
        for i in range(sides):
            s.tri(top, rings[-1][i], rings[-1][(i + 1) % sides], col=col, slot=slot, n=Z)


# ---------------------------------------------------------------- roofs

def strips(s, e0, e1, r0, r1, n, slot, col=1.0, rows=3, lip=0.014, rng=None, step_col=0.72):
    """A roof plane from the eave edge e0-e1 up to the ridge edge r0-r1, laid in `rows` bands of tiles, each band's foot proud of the one below
    by `lip` (the steps face downslope and catch the shade)."""
    e0, e1, r0, r1 = Vector(e0), Vector(e1), Vector(r0), Vector(r1)
    n = Vector(n).normalized()
    down = (e0 - r0).normalized()
    tones = [1.0 + (rng.uniform(-0.05, 0.05) if rng else 0.0) for _ in range(rows)]
    for i in range(rows):
        t0, t1 = i / rows, (i + 1) / rows
        a, b = e0.lerp(r0, t0), e1.lerp(r1, t0)
        c, d = e1.lerp(r1, t1), e0.lerp(r0, t1)
        up_ = n * lip if i > 0 else V(0, 0, 0)
        tone = tones[i]
        cf = (lambda p, q, t=tone: (col(p, q) if callable(col) else col) * t)
        s.quad(a + up_, b + up_, c, d, col=cf, slot=slot, n=n)
        if i > 0:
            sc = (lambda p, q: (col(p, q) if callable(col) else col) * step_col)
            s.quad(a, b, b + up_, a + up_, col=sc, slot=slot, n=down)


def gable_roof(s, x0, x1, y0, y1, z, rise, oe=0.10, og=0.04, slot=ROOF, col=1.0, ends=WALL, ends_col=1.0, rows=3, lip=0.014, thick=0.05,
               ridge=True, boards=WOOD, board_w=0.055, board_col=1.0, rng=None, ends_open=False, soffit=True, ridge_col=1.12):
    """A gable roof, ridge along x, over the walls x0..x1, y0..y1 whose tops are at z; it rises `rise`, hangs `oe` past the eaves and `og` past the
    gable walls. The gable triangles are `ends`; the verges carry boards."""
    yc, hd = (y0 + y1) / 2, (y1 - y0) / 2
    slope = rise / hd
    zr = z + rise
    X0, X1 = x0 - og, x1 + og
    ze = z - slope * oe
    for sg in (-1, 1):
        ye = yc + sg * (hd + oe)
        n = V(0, sg * slope, 1).normalized()
        down = V(0, sg, -slope).normalized()
        strips(s, V(X0, ye, ze), V(X1, ye, ze), V(X0, yc, zr), V(X1, yc, zr), n, slot, col, rows, lip, rng)
        # the fascia at the eave edge, and the soffit under the overhang
        if thick:
            s.quad(V(X0, ye, ze), V(X1, ye, ze), V(X1, ye, ze) - n * thick, V(X0, ye, ze) - n * thick, col=dim(col, 0.7), slot=slot, n=down)
        if soffit and oe > 0.01:
            s.quad(V(X0, yc + sg * hd, z), V(X1, yc + sg * hd, z), V(X1, ye, ze - thick), V(X0, ye, ze - thick), col=0.8, slot=boards if boards == WOOD else slot, n=-Z)
        if boards is not None and board_w:
            for xe, nx in ((X0, -1), (X1, 1)):
                a, b = V(xe + nx * 0.004, ye, ze), V(xe + nx * 0.004, yc, zr)
                s.quad(a, b, b - n * board_w, a - n * board_w, col=board_col, slot=boards, n=V(nx, 0, 0))
    if ridge:
        s.quad(V(X0 - 0.01, yc - 0.05, zr + 0.045), V(X1 + 0.01, yc - 0.05, zr + 0.045), V(X1 + 0.01, yc + 0.05, zr + 0.045), V(X0 - 0.01, yc + 0.05, zr + 0.045), col=ridge_col, slot=slot, n=Z)
        for sg in (-1, 1):
            s.quad(V(X0 - 0.01, yc + sg * 0.05, zr + 0.045), V(X1 + 0.01, yc + sg * 0.05, zr + 0.045), V(X1 + 0.01, yc + sg * 0.1, zr - 0.02), V(X0 - 0.01, yc + sg * 0.1, zr - 0.02), col=ridge_col * 0.9, slot=slot, n=V(0, sg, 1.2).normalized())
    if not ends_open:
        for xe, nx in ((x0, -1), (x1, 1)):
            s.tri(V(xe, y0, z), V(xe, y1, z), V(xe, yc, zr), col=ends_col, slot=ends, n=V(nx, 0, 0))


def hip_roof(s, x0, x1, y0, y1, z, rise, oe=0.12, slot=ROOF, col=1.0, rows=3, lip=0.014, thick=0.05, rng=None, ridge_col=1.12, ridge_len=None):
    """A hipped roof over x0..x1, y0..y1 (tops at z): four planes up to a ridge along x (a point on a square)."""
    xc, yc = (x0 + x1) / 2, (y0 + y1) / 2
    hw, hd = (x1 - x0) / 2, (y1 - y0) / 2
    zr = z + rise
    rl = max(0.0, hw - hd) if ridge_len is None else ridge_len
    slope = rise / hd
    ze = z - slope * oe
    XW, YD = hw + oe, hd + oe
    for sg in (-1, 1):                          # the long sides
        n = V(0, sg * slope, 1).normalized()
        down = V(0, sg, -slope).normalized()
        strips(s, V(xc - XW, yc + sg * YD, ze), V(xc + XW, yc + sg * YD, ze), V(xc - rl, yc, zr), V(xc + rl, yc, zr), n, slot, col, rows, lip, rng)
        s.quad(V(xc - XW, yc + sg * YD, ze), V(xc + XW, yc + sg * YD, ze), V(xc + XW, yc + sg * YD, ze) - n * thick, V(xc - XW, yc + sg * YD, ze) - n * thick, col=dim(col, 0.7), slot=slot, n=down)
    for sg in (-1, 1):                          # the hip ends
        n = V(sg * (zr - ze), 0, XW - rl).normalized()
        strips(s, V(xc + sg * XW, yc - YD, ze), V(xc + sg * XW, yc + YD, ze), V(xc + sg * rl, yc, zr), V(xc + sg * rl, yc, zr), n, slot, col, rows, lip, rng)
    # the soffit all round
    s.quad(V(x0, y0, z), V(x1, y0, z), V(xc + XW, yc - YD, ze - thick), V(xc - XW, yc - YD, ze - thick), col=0.8, slot=WOOD, n=-Z)
    s.quad(V(x1, y1, z), V(x0, y1, z), V(xc - XW, yc + YD, ze - thick), V(xc + XW, yc + YD, ze - thick), col=0.8, slot=WOOD, n=-Z)
    if rl > 0.02:
        s.quad(V(xc - rl, yc - 0.045, zr + 0.04), V(xc + rl, yc - 0.045, zr + 0.04), V(xc + rl, yc + 0.045, zr + 0.04), V(xc - rl, yc + 0.045, zr + 0.04), col=ridge_col, slot=slot, n=Z)


# ---------------------------------------------------------------- walls and openings

class Face:
    """A wall: outward normal n, `along` its left-to-right, origin at the middle of its foot, half its length."""

    def __init__(self, n, origin, half):
        self.n = Vector(n)
        self.along = self.n.cross(Z)
        self.o = Vector(origin)
        self.half = half

    def at(self, u, z, out=0.0):
        return self.o + self.along * u + Z * z + self.n * out

    def rect(self, s, u0, u1, z0, z1, out, slot, col=1.0):
        a, b = self.at(u0, z0, out), self.at(u1, z0, out)
        s.quad(a, b, self.at(u1, z1, out), self.at(u0, z1, out), col=col, slot=slot, n=self.n)

    def strip(self, s, ua, za, ub, zb, wid, out, slot, col=1.0):
        """A slanted board from (ua, za) to (ub, zb), `wid` wide, lying on the wall."""
        a, b = self.at(ua, za, out), self.at(ub, zb, out)
        d = (b - a)
        side = d.cross(self.n).normalized() * (wid / 2)
        s.quad(a - side, a + side, b + side, b - side, col=col, slot=slot, n=self.n)


def front_face(w, d):
    return Face(Y, V(0, d / 2, 0), w / 2)


def back_face(w, d):
    return Face(-Y, V(0, -d / 2, 0), w / 2)


def right_face(w, d):
    return Face(X, V(w / 2, 0, 0), d / 2)


def left_face(w, d):
    return Face(-X, V(-w / 2, 0, 0), d / 2)


def window(s, F, u, z, w, h, frame=WOOD, shutter=None, sill=True, cross=True, arch=False, lintel=None, gcol=1.0, fcol=1.0, rng=None):
    """A window on wall F at (u, z): a frame, dark glass (lamplit at night), a cross of bars, shutters (slot `shutter`), a sill, a lintel."""
    fw = 0.028
    F.rect(s, u - w / 2 - fw, u + w / 2 + fw, z - h / 2 - fw, z + h / 2 + fw + (0.0 if arch else 0.0), 0.010, frame, fcol)
    if arch:
        r = w / 2 + fw
        pts = [F.at(u + math.cos(a) * r, z + h / 2 + math.sin(a) * r * 0.9, 0.010) for a in (0, math.pi / 4, math.pi / 2, 3 * math.pi / 4, math.pi)]
        poly(s, pts, F.n, frame, fcol)
        pts = [F.at(u + math.cos(a) * w / 2, z + h / 2 + math.sin(a) * w / 2 * 0.9, 0.018) for a in (0, math.pi / 4, math.pi / 2, 3 * math.pi / 4, math.pi)]
        poly(s, pts, F.n, GLASS, gcol)
    F.rect(s, u - w / 2, u + w / 2, z - h / 2, z + h / 2, 0.018, GLASS, gcol)
    if cross and w > 0.13:
        F.rect(s, u - 0.008, u + 0.008, z - h / 2, z + h / 2 + (w / 2 * 0.9 if arch else 0), 0.024, frame, dim(fcol, 0.9))
        F.rect(s, u - w / 2, u + w / 2, z - 0.008 + h * 0.08, z + 0.008 + h * 0.08, 0.024, frame, dim(fcol, 0.9))
    if shutter is not None:
        sw = w * 0.5
        for sg in (-1, 1):
            F.rect(s, u + sg * (w / 2 + fw), u + sg * (w / 2 + fw + sw), z - h / 2 - fw, z + h / 2 + fw, 0.014, shutter, 0.95 + (rng.uniform(-0.06, 0.06) if rng else 0))
    if sill:
        sl = w + 0.1
        a = F.at(u - sl / 2, z - h / 2 - fw, 0.0)
        b = F.at(u + sl / 2, z - h / 2 - fw, 0.0)
        s.quad(a, b, b + F.n * 0.05 - Z * 0.03, a + F.n * 0.05 - Z * 0.03, col=1.05, slot=STONE, n=Z)
        s.quad(a + F.n * 0.05 - Z * 0.03, b + F.n * 0.05 - Z * 0.03, b + F.n * 0.05 - Z * 0.07, a + F.n * 0.05 - Z * 0.07, col=0.9, slot=STONE, n=F.n)
    if lintel is not None:
        F.rect(s, u - w / 2 - 0.05, u + w / 2 + 0.05, z + h / 2 + fw, z + h / 2 + fw + 0.06, 0.016, lintel, 1.05)


def door(s, F, u, w, h, slot=DOOR, frame=STONE, arch=False, step=True, hood=None, col=1.0, fcol=1.0, planks=True, base=0.0):
    """A door on wall F at u: a frame, leaf, step, an optional hood (a little pent roof on brackets, slot `hood`)."""
    z0 = base
    F.rect(s, u - w / 2 - 0.05, u + w / 2 + 0.05, z0, z0 + h + 0.05, 0.010, frame, fcol)
    if arch:
        r = w / 2 + 0.05
        poly(s, [F.at(u + math.cos(a) * r, z0 + h + 0.05 + math.sin(a) * r * 0.8, 0.010) for a in (0, math.pi / 3, 2 * math.pi / 3, math.pi)], F.n, frame, fcol)
        poly(s, [F.at(u + math.cos(a) * w / 2, z0 + h + math.sin(a) * w / 2 * 0.8, 0.02) for a in (0, math.pi / 3, 2 * math.pi / 3, math.pi)], F.n, slot, dim(col, 0.92))
    F.rect(s, u - w / 2, u + w / 2, z0, z0 + h, 0.02, slot, col)
    if planks:
        for k in (-1, 1):
            F.rect(s, u + k * w * 0.17 - 0.006, u + k * w * 0.17 + 0.006, z0 + 0.02, z0 + h - 0.02, 0.026, slot, dim(col, 0.78))
    if step:
        a, b = F.at(u - w / 2 - 0.08, 0, 0.0), F.at(u + w / 2 + 0.08, 0, 0.0)
        o = F.n * 0.10
        s.quad(a + Z * 0.05, b + Z * 0.05, b + o + Z * 0.05, a + o + Z * 0.05, col=1.0, slot=STONE, n=Z)
        s.quad(a + o + Z * 0.05, b + o + Z * 0.05, b + o, a + o, col=0.85, slot=STONE, n=F.n)
    if hood is not None:
        hw = w / 2 + 0.14
        top = z0 + h + 0.16
        a, b = F.at(u - hw, top, 0.0), F.at(u + hw, top, 0.0)
        o = F.n * 0.2
        s.quad(a - Z * 0.04, b - Z * 0.04, b + o - Z * 0.12, a + o - Z * 0.12, col=1.0, slot=hood, n=(Z * 0.8 + F.n * 0.5).normalized())
        for sg in (-1, 1):
            s.tri(F.at(u + sg * hw, top - 0.04, 0.0), F.at(u + sg * hw, top - 0.12, 0.2), F.at(u + sg * hw, top - 0.2, 0.0), col=0.8, slot=WOOD, n=F.along * sg)


def timber_bay(s, F, u0, u1, z0, z1, rng, braces=True, post=0.045, slot=WOOD, col=1.0, out=0.012, cross_prob=0.35):
    """Half-timbering on a wall panel u0..u1, z0..z1: posts at both ends, rails top and bottom, maybe a brace or two."""
    F.rect(s, u0, u0 + post, z0, z1, out, slot, col)
    F.rect(s, u1 - post, u1, z0, z1, out, slot, col)
    F.rect(s, u0, u1, z0, z0 + post, out, slot, col)
    F.rect(s, u0, u1, z1 - post, z1, out, slot, col)
    if braces and (u1 - u0) > 0.2 and rng.random() < 0.8:
        if rng.random() < cross_prob:
            F.strip(s, u0 + post, z0 + post, u1 - post, z1 - post, post * 0.8, out, slot, col)
            F.strip(s, u0 + post, z1 - post, u1 - post, z0 + post, post * 0.8, out, slot, col)
        elif rng.random() < 0.5:
            F.strip(s, u0 + post, z0 + post, u1 - post, z1 - post, post * 0.9, out, slot, col)
        else:
            F.strip(s, u0 + post, z1 - post, u1 - post, z0 + post, post * 0.9, out, slot, col)


# ---------------------------------------------------------------- the bake

def bake(s, reach=0.5, floor=0.5, **kw):
    occlude(s, reach=reach, floor=floor, **kw)


def split(s, n_body, z_eave):
    """Cut a soup made body-first into (body, roof) at vertex n_body; the roof is moved down so its origin is the eaves."""
    body, roof = Soup(), Soup()
    for i, (p, n, c, sl) in enumerate(zip(s.P, s.N, s.C, s.S)):
        if i < n_body:
            body.add(p, n, c, sl)
        else:
            roof.add(p - V(0, 0, z_eave), n, c, sl)
    return body, roof


def rot90(s, k=1):
    """Turn a soup a quarter about z (k times)."""
    m = Matrix.Rotation(k * math.pi / 2, 3, 'Z')
    s.P = [m @ p for p in s.P]
    s.N = [(m @ n).normalized() for n in s.N]
    return s

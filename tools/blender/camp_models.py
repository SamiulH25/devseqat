"""The camp's 3D models, built in Blender and written as an IMSH pack the game reads (Data/meshes/camp.bin).

    blender -b -P tools/blender/camp_models.py                 # build and write the pack
    blender -b -P tools/blender/camp_models.py -- --sheet out.png   # also render a contact sheet of every model

Run inside a live Blender (exec) it builds the models into a scene IF_camp and leaves the other scenes alone.
Models are authored in the game's axes (x right, y up, z toward the camera) at metres, standing on y = 0.
Colour comes from the material SLOT (the game picks the colour, so one tent serves every banner); the vertex colour is a
grey of baked ambient occlusion times a little tone variation per plank, stone or leaf clump.
Keep SLOTS in step with CampStage.Scene.cs.
"""
import bpy, bmesh, math, random, struct, sys, os
from mathutils import Vector, Matrix, noise
from mathutils.bvhtree import BVHTree

CANVAS, LINING, WOOD, DARKWOOD, ENDGRAIN, IRON, STEEL, STONE, LEATHER, SACK, CLOTH, LEAF, BARK, CHAR, FLAME, RED = range(16)
SLOT_PREVIEW = [(.62, .55, .40), (.09, .07, .07), (.23, .12, .05), (.10, .055, .03), (.45, .28, .14), (.09, .10, .12), (.5, .55, .62), (.22, .21, .20),
                (.22, .075, .03), (.48, .39, .21), (.03, .09, .35), (.045, .13, .025), (.075, .045, .025), (.02, .015, .013), (1, .35, .03), (.42, .02, .015)]

rng = random.Random(7)


def V(x, y, z):
    return Vector((x, y, z))


class Model:
    """Faces in game axes, each with a slot and a tone."""

    def __init__(self):
        self.bm = bmesh.new()
        self.slot = self.bm.faces.layers.int.new("slot")
        self.tone = self.bm.faces.layers.float.new("tone")
        self.smooth = self.bm.faces.layers.int.new("smooth")

    def face(self, pts, slot, tone=1.0, smooth=False):
        vs = [self.bm.verts.new(p) for p in pts]
        f = self.bm.faces.new(vs)
        f[self.slot], f[self.tone], f[self.smooth] = slot, tone, int(smooth)
        return f

    def grid(self, fn, nu, nv, slot, tone=1.0, smooth=True):
        """A surface fn(u, v) for u, v in 0..1, shared vertices so it shades smoothly."""
        vs = [[self.bm.verts.new(fn(i / nu, j / nv)) for i in range(nu + 1)] for j in range(nv + 1)]
        for j in range(nv):
            for i in range(nu):
                q = [vs[j][i], vs[j][i + 1], vs[j + 1][i + 1], vs[j + 1][i]]
                uniq = []
                for v in q:
                    if all((v.co - o.co).length > 1e-5 for o in uniq):
                        uniq.append(v)
                if len(uniq) < 3:
                    continue
                f = self.bm.faces.new(uniq)
                t = tone(i, j) if callable(tone) else tone
                f[self.slot], f[self.tone], f[self.smooth] = slot, t, int(smooth)

    def box(self, c, h, slot, tone=1.0, rot=None, bevel=0.012):
        """A box with its edges taken off, so they catch the light."""
        r = rot or Matrix.Identity(3)
        c = Vector(c)
        b = min(bevel, h[0] * 0.45, h[1] * 0.45, h[2] * 0.45)

        def P(sx, sy, sz, axis):
            p = [sx * (h[0] - (0 if axis == 0 else b)), sy * (h[1] - (0 if axis == 1 else b)), sz * (h[2] - (0 if axis == 2 else b))]
            return c + r @ Vector(p)

        def quad(pts):
            self.face(pts, slot, tone)

        for s in (-1, 1):
            quad([P(s, -1, -1, 0), P(s, 1, -1, 0), P(s, 1, 1, 0), P(s, -1, 1, 0)])
            quad([P(-1, s, -1, 1), P(1, s, -1, 1), P(1, s, 1, 1), P(-1, s, 1, 1)])
            quad([P(-1, -1, s, 2), P(1, -1, s, 2), P(1, 1, s, 2), P(-1, 1, s, 2)])
        for sa in (-1, 1):
            for sb in (-1, 1):
                quad([P(sa, sb, -1, 0), P(sa, sb, 1, 0), P(sa, sb, 1, 1), P(sa, sb, -1, 1)])
                quad([P(sa, -1, sb, 0), P(sa, 1, sb, 0), P(sa, 1, sb, 2), P(sa, -1, sb, 2)])
                quad([P(-1, sa, sb, 1), P(1, sa, sb, 1), P(1, sa, sb, 2), P(-1, sa, sb, 2)])
        for sx in (-1, 1):
            for sy in (-1, 1):
                for sz in (-1, 1):
                    self.face([P(sx, sy, sz, 0), P(sx, sy, sz, 1), P(sx, sy, sz, 2)], slot, tone)

    def tube(self, a, b, r0, r1, slot, tone=1.0, segs=8, caps=True, cap_slot=None, smooth=True, wob=0.0):
        a, b = Vector(a), Vector(b)
        d = (b - a).normalized()
        side = d.cross(V(0, 0, 1) if abs(d.z) < 0.9 else V(1, 0, 0)).normalized()
        up = d.cross(side)
        w = [1 + wob * (rng.random() - 0.5) for _ in range(segs)]

        def ring(p, r, i):
            an = i * math.tau / segs
            return p + (side * math.cos(an) + up * math.sin(an)) * r * w[i % segs]

        self.grid(lambda u, v: ring(a.lerp(b, v), r0 + (r1 - r0) * v, round(u * segs) % segs), segs, 1, slot, tone, smooth)
        if caps:
            cs = slot if cap_slot is None else cap_slot
            for p, r in ((a, r0), (b, r1)):
                if r > 1e-4:
                    self.face([ring(p, r, i) for i in range(segs)], cs, tone)

    def lathe(self, base, prof, slot, tone=1.0, segs=12, smooth=True, wob=0.0):
        """prof = [(radius, height), ...] turned about y."""
        base = Vector(base)
        w = [1 + wob * (rng.random() - 0.5) for _ in range(segs)]
        n = len(prof) - 1

        def P(u, v):
            i = round(u * segs) % segs
            r, y = prof[round(v * n)]
            an = i * math.tau / segs
            return base + V(math.cos(an) * r * w[i], y, math.sin(an) * r * w[i])

        self.grid(P, segs, n, slot, tone, smooth)

    def rock(self, c, r, slot=STONE, tone=1.0, squash=0.7, seed=0):
        tmp = bmesh.new()
        bmesh.ops.create_icosphere(tmp, subdivisions=2, radius=1)
        c = Vector(c)
        yaw = Matrix.Rotation(rng.random() * 6.3, 3, 'Y')
        pts = {}
        for v in tmp.verts:
            k = 1 + 0.42 * noise.noise(v.co * 1.7 + V(seed * 3.1, seed, 0))
            p = v.co * r * k
            p.y *= squash
            pts[v.index] = c + yaw @ p
        t = tone * (0.85 + 0.3 * rng.random())
        for f in tmp.faces:
            self.face([pts[v.index] for v in f.verts], slot, t)
        tmp.free()

    def log(self, a, b, r, tone=1.0, segs=9):
        """A felled length of timber: knotted bark with pale cut ends and a ring."""
        a, b = Vector(a), Vector(b)
        d = (b - a).normalized()
        self.tube(a, b, r, r * 0.92, BARK, tone, segs=segs, caps=False, smooth=False, wob=0.22)
        for p, s, rr in ((a, -1, r), (b, 1, r * 0.92)):
            self.tube(p - d * s * 0.01, p + d * s * 0.004, rr * 0.86, rr * 0.86, ENDGRAIN, tone, segs=segs)
            self.tube(p + d * s * 0.004, p + d * s * 0.008, rr * 0.4, rr * 0.4, WOOD, tone, segs=segs)

    def rope(self, a, b, r=0.012, tone=0.9):
        self.tube(a, b, r, r, SACK, tone, segs=4, caps=False)

    def peg(self, p):
        self.tube(Vector(p) + V(0, -0.02, 0), Vector(p) + V(0, 0.16, 0), 0.025, 0.035, DARKWOOD, segs=5)


# ---------------------------------------------------------------- the models

def tent_ridge(surgeon=False):
    m = Model()
    hw, hh, hd = 1.25, 1.75, 1.55

    def ridge(z):  # the ridge sags a little between its poles
        return hh - 0.09 * (1 - (z / hd) ** 2)

    for s in (-1, 1):
        def wall(u, v, s=s):
            z = -hd + 2 * hd * u
            y = ridge(z) * v
            x = s * hw * (1 - v)
            sag = math.sin(v * math.pi) * (0.10 + 0.025 * math.sin(u * math.pi * 6))
            hem = 0.05 * math.sin(u * math.pi * 7) * (1 - v) ** 4
            return V(x - s * sag * 0.85, max(0.0, y - sag * 0.35 + abs(hem)), z)
        m.grid(wall, 14, 8, CANVAS, lambda i, j, s=s: (0.93 if (i // 2) % 2 else 1.03) * (0.9 if j == 0 else 1.0))
        # the hem band
        m.grid(lambda u, v, s=s: V(s * (hw - 0.045 * v + 0.012), 0.02 + 0.11 * v, -hd + 2 * hd * u), 14, 1, CLOTH, 0.9)
    # the back wall
    m.grid(lambda u, v: V((-1 + 2 * u) * hw * (1 - v), ridge(-hd) * v, -hd + 0.03), 8, 5, CANVAS, 0.88, False)
    # the dark inside, set back
    m.face([V(-hw * 0.8, 0.0, hd - 0.55), V(hw * 0.8, 0.0, hd - 0.55), V(0, ridge(hd) * 0.82, hd - 0.55)], LINING, 1.0)
    m.face([V(-hw * 0.9, 0.012, -hd + 0.1), V(hw * 0.9, 0.012, -hd + 0.1), V(hw * 0.9, 0.012, hd - 0.1), V(-hw * 0.9, 0.012, hd - 0.1)], LINING, 1.4)
    # a bedroll inside the door
    m.tube(V(-0.45, 0.1, hd - 0.42), V(0.1, 0.1, hd - 0.38), 0.1, 0.1, SACK, 0.8, segs=8)
    # the door flaps, drawn back and tied
    for s in (-1, 1):
        def flap(u, v, s=s):
            top = V(0, ridge(hd), hd + 0.02)
            edge = V(s * hw, 0, hd + 0.02)
            mid = V(s * hw * 0.58, 0.55, hd + 0.30)          # where it is tied back
            foot = V(s * hw * 0.34, 0.02, hd + 0.12)
            a = top.lerp(edge, v)
            if v < 0.68:
                b = top.lerp(mid, v / 0.68) + V(0, -0.14 * math.sin(v / 0.68 * math.pi), 0)
            else:
                b = mid.lerp(foot, (v - 0.68) / 0.32)
            p = a.lerp(b, u)
            p.z += 0.07 * math.sin(u * math.pi * 3) * v
            return p
        m.grid(flap, 6, 9, CANVAS, lambda i, j: 0.97 if i % 2 else 1.07)
        m.tube(V(s * hw * 0.52, 0.53, hd + 0.32), V(s * hw * 0.66, 0.56, hd + 0.26), 0.035, 0.035, LEATHER, segs=6)
    # poles, ridge beam, finials, guys
    m.tube(V(0, ridge(0) + 0.015, -hd - 0.12), V(0, ridge(0) + 0.015, hd + 0.12), 0.035, 0.035, DARKWOOD, segs=6)
    for z in (-hd - 0.02, hd + 0.05):
        m.tube(V(0, 0, z), V(0, hh + 0.22, z), 0.045, 0.035, WOOD, segs=7)
        m.lathe(V(0, hh + 0.2, z), [(0.02, 0), (0.07, 0.05), (0.05, 0.1), (0.0, 0.15)], ENDGRAIN, segs=8)
    for z, dz in ((hd + 0.05, 0.75), (-hd, -0.7)):
        for s in (-1, 1):
            m.rope(V(0, hh + 0.1, z), V(s * 0.75, 0.05, z + dz))
            m.peg(V(s * 0.75, 0, z + dz))
    for s in (-1, 1):
        for z in (-0.9, 0.1, 1.1):
            m.rope(V(s * hw * 0.55, ridge(z) * 0.45, z), V(s * (hw + 0.42), 0.03, z))
            m.peg(V(s * (hw + 0.42), 0, z))
    # a pennon cloth over the door
    m.face([V(-0.17, hh - 0.2, hd + 0.075), V(0.17, hh - 0.2, hd + 0.075), V(0, hh - 0.52, hd + 0.075)], CLOTH, 1.1)
    if surgeon:
        c = V(0.55, 0.95, 0.35)
        n = V(hh, hw, 0).normalized()           # out of the right-hand wall
        up = V(-hw, hh, 0).normalized()
        along = V(0, 0, 1)
        def cross(c, up, along, n):
            for a, b in ((0.30, 0.09), (0.09, 0.30)):
                m.face([c + n * 0.02 + up * y + along * z for y, z in ((-a, -b), (a, -b), (a, b), (-a, b))], RED, 1.0)
        cross(c, up, along, n)
        board = V(0.0, hh + 0.5, hd + 0.05)     # and a board over the door, to be read from the front
        m.box(board, (0.24, 0.24, 0.025), SACK, 1.25)
        cross(board + V(0, 0, 0.012), V(0, 0.66, 0), V(0.66, 0, 0), V(0, 0, 1))
    return m


def tent_round():
    m = Model()
    r, wall, top, segs = 1.7, 1.25, 2.95, 24
    door = math.pi / 2          # toward the camera

    def ang(u):
        return door + 0.30 + u * (math.tau - 0.60)

    def side(u, v):
        a = ang(u)
        k = r * (1.02 - 0.04 * v) * (1 + 0.025 * math.sin(u * math.pi * 24) * (1 - v * 0.6))
        return V(math.cos(a) * k, wall * v, math.sin(a) * k)

    m.grid(side, 40, 3, CANVAS, lambda i, j: 1.05 if (i // 4) % 2 else 0.88)
    m.grid(lambda u, v: V(math.cos(ang(u)) * r * 1.03, 0.02 + 0.12 * v, math.sin(ang(u)) * r * 1.03), 40, 1, CLOTH, 0.85)

    def roof(u, v):
        a = u * math.tau
        k = (r + 0.18) * (1 - v) + 0.07 * v
        sag = math.sin(v * math.pi) * (0.12 + 0.05 * math.cos(u * math.tau * 12))
        return V(math.cos(a) * k, wall - 0.03 + (top - wall) * v - sag, math.sin(a) * k)

    m.grid(roof, segs, 6, CANVAS, lambda i, j: 1.08 if (i // 2) % 2 else 0.9)
    for i in range(segs):          # the scalloped valance, banner cloth and canvas by turns
        a0, a1 = i / segs * math.tau, (i + 1) / segs * math.tau
        am = (a0 + a1) / 2
        e = r + 0.2
        P = lambda a, y, k=e: V(math.cos(a) * k, y, math.sin(a) * k)
        m.face([P(a0, wall - 0.01), P(a1, wall - 0.01), P(a1, wall - 0.17), P(am, wall - 0.30, e + 0.01), P(a0, wall - 0.17)], CLOTH if i % 2 else CANVAS, 1.0)
    # dark doorway and the two door cloths
    m.face([V(-0.52, 0, r * 0.66), V(0.52, 0, r * 0.66), V(0.46, wall, r * 0.72), V(-0.46, wall, r * 0.72)], LINING)
    for s in (-1, 1):
        a = door - s * 0.30
        post = V(math.cos(a) * r, 0, math.sin(a) * r)
        m.grid(lambda u, v, s=s, post=post: V(post.x - s * 0.26 * u * (0.35 + 0.65 * abs(v - 0.45) * 2),
                                              wall * v, post.z + 0.14 * math.sin(u * math.pi) + 0.1 * u), 5, 6, CANVAS, lambda i, j: 1.0 if i % 2 else 1.1)
        m.tube(post, post + V(0, wall + 0.05, 0), 0.05, 0.04, DARKWOOD, segs=6)
        m.tube(V(post.x - s * 0.16, wall * 0.45, post.z + 0.17), V(post.x + s * 0.03, wall * 0.47, post.z + 0.12), 0.03, 0.03, LEATHER, segs=5)
    m.tube(V(0, top - 0.05, 0), V(0, top + 0.62, 0), 0.04, 0.03, DARKWOOD, segs=7)
    m.lathe(V(0, top + 0.6, 0), [(0.02, 0), (0.1, 0.07), (0.06, 0.14), (0.0, 0.24)], ENDGRAIN, 1.2, segs=8)
    m.face([V(0.03, top + 0.55, 0), V(0.68, top + 0.46, 0.05), V(0.45, top + 0.38, 0.03), V(0.68, top + 0.27, 0.05), V(0.03, top + 0.24, 0)], CLOTH, 1.15)
    for i in range(8):
        a = i / 8 * math.tau + 0.2
        if math.sin(a) > 0.85:
            continue
        o = V(math.cos(a), 0, math.sin(a))
        m.rope(o * (r + 0.18) + V(0, wall - 0.05, 0), o * (r + 0.85) + V(0, 0.03, 0))
        m.peg(o * (r + 0.85))
    return m


def wheel(m, c, r=0.46):
    """A spoked wheel in the x-y plane."""
    n = 14
    pt = lambda i, k: c + V(math.cos(i / n * math.tau) * k, math.sin(i / n * math.tau) * k, 0)
    for i in range(n):
        m.tube(pt(i, r - 0.055), pt(i + 1, r - 0.055), 0.048, 0.048, DARKWOOD, segs=6, caps=False)
        m.tube(pt(i, r), pt(i + 1, r), 0.022, 0.022, IRON, segs=5, caps=False)
    for i in range(8):
        a = i / 8 * math.tau
        m.tube(c, c + V(math.cos(a), math.sin(a), 0) * (r - 0.08), 0.032, 0.024, WOOD, segs=5)
    m.tube(c + V(0, 0, -0.09), c + V(0, 0, 0.09), 0.095, 0.095, DARKWOOD, segs=9)
    m.tube(c + V(0, 0, 0.09), c + V(0, 0, 0.12), 0.045, 0.045, IRON, segs=7)


def wagon():
    m = Model()
    for i in range(6):          # bed planks
        z = -0.55 + i * 0.22
        m.box((0, 0.66, z), (1.15, 0.035, 0.104), WOOD, 0.85 + 0.3 * rng.random())
    for s in (-1, 1):
        for j in range(3):      # side boards
            m.box((0, 0.76 + j * 0.13, s * 0.66), (1.17, 0.058, 0.03), WOOD, 0.85 + 0.3 * rng.random())
        for x in (-1.1, -0.38, 0.38, 1.1):
            m.box((x, 0.89, s * 0.70), (0.04, 0.24, 0.025), DARKWOOD)
        m.box((0, 0.58, s * 0.52), (1.2, 0.06, 0.06), DARKWOOD)
    for x in (-1.16, 1.16):
        for j in range(3):
            m.box((x, 0.76 + j * 0.13, 0), (0.03, 0.058, 0.66), WOOD, 0.85 + 0.3 * rng.random())

    def tilt(u, v):             # the canvas over its hoops
        x = -1.08 + 1.78 * u
        a = v * math.pi
        belly = 1 - 0.07 * math.sin(u * math.pi * 3) ** 2
        return V(x, 1.08 + math.sin(a) * 0.82 * belly, math.cos(a) * 0.68 * (belly if math.sin(a) > 0.2 else 1))

    m.grid(tilt, 15, 12, CANVAS, lambda i, j: 0.94 if (i // 5) % 2 else 1.05)
    for x in (-1.1, -0.5, 0.1, 0.72):
        for k in range(10):
            a0, a1 = k / 10 * math.pi, (k + 1) / 10 * math.pi
            P = lambda a: V(x, 1.08 + math.sin(a) * 0.835, math.cos(a) * 0.695)
            m.tube(P(a0), P(a1), 0.028, 0.028, DARKWOOD, segs=5, caps=False)
    m.face([V(-1.06, 1.08 + math.sin(k / 12 * math.pi) * 0.79, math.cos(k / 12 * math.pi) * 0.64) for k in range(13)], LINING)
    # load behind the tilt
    m.lathe(V(0.93, 0.7, 0.2), [(0, 0), (0.2, 0.02), (0.22, 0.2), (0.1, 0.36), (0.05, 0.4), (0.09, 0.47), (0, 0.48)], SACK, segs=9, wob=0.12)
    m.lathe(V(0.9, 0.7, -0.28), [(0, 0), (0.19, 0.0), (0.23, 0.22), (0.19, 0.44), (0, 0.44)], WOOD, segs=10)
    for x in (-0.72, 0.72):
        for s in (-1, 1):
            wheel(m, V(x, 0.47, s * 0.82), 0.47 if x < 0 else 0.44)
        m.tube(V(x, 0.46, -0.8), V(x, 0.46, 0.8), 0.04, 0.04, IRON, segs=6)
    for s in (-1, 1):           # shafts resting on the ground
        m.tube(V(1.1, 0.55, s * 0.34), V(2.35, 0.05, s * 0.4), 0.045, 0.035, WOOD, segs=6)
    return m


def spear(m, foot, head, shaft_tone=1.0):
    foot, head = Vector(foot), Vector(head)
    d = (head - foot).normalized()
    side = d.cross(V(0, 0, 1)).normalized()
    fwd = d.cross(side).normalized()
    m.tube(foot, head, 0.022, 0.019, ENDGRAIN, shaft_tone, segs=6)
    m.tube(head - d * 0.04, head + d * 0.05, 0.028, 0.022, IRON, segs=6)
    base, tip, mid = head + d * 0.05, head + d * 0.38, head + d * 0.15
    for s in (-1, 1):
        for t in (-1, 1):
            m.face([base, mid + side * 0.062 * s, mid + fwd * 0.016 * t], STEEL, 1.0)
            m.face([mid + side * 0.062 * s, tip, mid + fwd * 0.016 * t], STEEL, 1.0)
    m.face([head - d * 0.10 + side * 0.01, head - d * 0.02 + side * 0.15, head - d * 0.20 + side * 0.11], CLOTH, 1.1)


def round_shield(m, c, r, n):
    c, n = Vector(c), Vector(n).normalized()
    a = n.cross(V(0, 1, 0)).normalized()
    b = a.cross(n).normalized()
    seg = 18
    P = lambda i, k, h: c + (a * math.cos(i / seg * math.tau) + b * math.sin(i / seg * math.tau)) * k + n * h
    for i in range(seg):
        m.face([P(i, 0.1, 0.075), P(i, r * 0.92, 0.035), P(i + 1, r * 0.92, 0.035), P(i + 1, 0.1, 0.075)], CLOTH if (i * 6 // seg) % 2 else SACK, 1.05)
        m.face([P(i, r * 0.92, 0.05), P(i, r, 0.03), P(i + 1, r, 0.03), P(i + 1, r * 0.92, 0.05)], IRON)
        m.face([P(i, r, 0.03), P(i, r, -0.01), P(i + 1, r, -0.01), P(i + 1, r, 0.03)], DARKWOOD)
        m.face([P(i, 0.1, 0.075), P(i + 1, 0.1, 0.075), c + n * 0.15], STEEL)
    m.face([P(i, r, -0.01) for i in range(seg)], WOOD)


def rack():
    m = Model()
    for s in (-1, 1):           # two trestle ends
        for z in (-0.3, 0.3):
            m.tube(V(s * 0.85, 0, z), V(s * 0.85, 1.22, z * 0.1), 0.045, 0.038, WOOD, segs=7)
        m.box((s * 0.85, 0.45, 0), (0.035, 0.03, 0.2), DARKWOOD)
    m.tube(V(-1.0, 1.12, 0), V(1.0, 1.12, 0), 0.042, 0.042, DARKWOOD, segs=7)
    for i, x in enumerate((-0.66, -0.44, -0.2, 0.04, 0.27)):
        spear(m, (x, 0.01, 0.36), (x + 0.02, 1.86 + 0.12 * (i % 3), -0.24), 0.85 + 0.3 * rng.random())
    round_shield(m, (0.52, 0.4, 0.34), 0.38, (0.1, 0.3, 1))
    round_shield(m, (-0.6, 0.34, 0.46), 0.32, (-0.25, 0.4, 1))
    return m


def barrel(m, p, h=0.9, r=0.27):
    p = Vector(p)
    prof = lambda k: r * (0.86 + 0.20 * math.sin(k * math.pi))
    seg = 14
    for i in range(seg):        # staves, each its own tone
        a0, a1 = i / seg * math.tau, (i + 0.96) / seg * math.tau
        t = 0.82 + 0.35 * rng.random()
        m.grid(lambda u, v, a0=a0, a1=a1: p + V(math.cos(a0 + (a1 - a0) * u) * prof(v), h * v, math.sin(a0 + (a1 - a0) * u) * prof(v)), 1, 6, WOOD, t)
    for k in (0.07, 0.27, 0.73, 0.93):
        m.lathe(p, [(prof(k - 0.03) + 0.008, h * (k - 0.03)), (prof(k) + 0.014, h * k), (prof(k + 0.03) + 0.008, h * (k + 0.03))], IRON, segs=seg)
    m.lathe(p + V(0, h - 0.04, 0), [(prof(1) * 0.9, 0), (0.0, 0.0)], ENDGRAIN, 0.8, segs=seg, smooth=False)
    m.lathe(p + V(0, h - 0.04, 0), [(prof(1), 0.045), (prof(1) * 0.88, 0.045), (prof(1) * 0.9, 0)], DARKWOOD, segs=seg, smooth=False)


def crate(m, c, s, yaw=0.0):
    c = Vector(c)
    r = Matrix.Rotation(yaw, 3, 'Y')
    for i in range(4):
        m.box(c + V(0, -s + s * 0.5 * i + s * 0.25, 0), (s * 0.92, s * 0.235, s * 0.92), WOOD, 0.8 + 0.35 * rng.random(), r)
    for sx in (-1, 1):
        for sz in (-1, 1):
            m.box(c + r @ V(sx * s * 0.9, 0, sz * s * 0.9), (s * 0.13, s * 1.04, s * 0.13), DARKWOOD, 1.0, r)
    for sy in (-1, 1):
        for sz in (-1, 1):
            m.box(c + r @ V(0, sy * s * 0.92, sz * s * 0.92), (s * 0.9, s * 0.1, s * 0.1), DARKWOOD, 1.0, r)
            m.box(c + r @ V(sz * s * 0.92, sy * s * 0.92, 0), (s * 0.1, s * 0.1, s * 0.9), DARKWOOD, 1.0, r)


def stores():
    m = Model()
    barrel(m, (-0.55, 0, 0.05))
    barrel(m, (0.02, 0, -0.22), 0.82, 0.25)
    crate(m, (0.66, 0.29, 0.02), 0.29, 0.35)
    crate(m, (0.62, 0.77, 0.0), 0.19, -0.2)
    return m


def sack(m, p, h, r, lean=0.0):
    p = Vector(p)
    prof = [(0, 0), (r * 0.88, 0.015), (r * 1.08, h * 0.2), (r * 0.98, h * 0.45), (r * 0.7, h * 0.65), (r * 0.26, h * 0.76), (r * 0.30, h * 0.80), (r * 0.52, h * 0.94), (r * 0.3, h * 0.92), (0, h * 0.86)]
    m.lathe(p, prof, SACK, 0.9 + 0.2 * rng.random(), segs=11, wob=0.16)
    m.lathe(p + V(0, h * 0.74, 0), [(r * 0.30, 0), (r * 0.33, h * 0.025), (r * 0.30, h * 0.05)], LEATHER, segs=9)


def sacks():
    m = Model()
    sack(m, (-0.34, 0, 0.1), 0.62, 0.25)
    sack(m, (0.3, 0, 0.16), 0.5, 0.23)
    sack(m, (0.0, 0, -0.2), 0.76, 0.27)
    for i in range(7):          # turnips spilled
        m.rock(V(0.55 + 0.25 * rng.random(), 0.05, 0.18 + 0.3 * rng.random()), 0.055, LEATHER, 1.35, 0.9, i)
    return m


def cauldron():
    m = Model()
    apex = V(0, 1.55, 0)
    for i in range(3):
        a = i * math.tau / 3 + 0.5
        m.tube(V(math.cos(a) * 0.7, 0, math.sin(a) * 0.7), apex + V(math.cos(a + math.pi) * 0.08, 0.16, math.sin(a + math.pi) * 0.08), 0.038, 0.03, DARKWOOD, segs=6)
    m.lathe(apex + V(0, -0.04, 0), [(0.075, 0), (0.095, 0.04), (0.075, 0.08)], LEATHER, segs=8)
    m.lathe(V(0, 0.36, 0), [(0, 0), (0.2, 0.03), (0.31, 0.16), (0.30, 0.3), (0.25, 0.38), (0.29, 0.43), (0.26, 0.44), (0.23, 0.39)], IRON, segs=14)
    m.lathe(V(0, 0.71, 0), [(0.235, 0), (0, 0.01)], ENDGRAIN, 0.75, segs=14)          # stew
    for s in (-1, 1):
        m.tube(V(s * 0.27, 0.79, 0), V(0, 1.05, 0), 0.014, 0.014, IRON, segs=5)
    for k in range(7):          # the chain
        y = 1.05 + k * 0.07
        m.tube(V(0.012 * (k % 2), y, 0.012 * (1 - k % 2)), V(0.012 * (k % 2), y + 0.075, 0.012 * (1 - k % 2)), 0.012, 0.012, IRON, segs=4)
    for i in range(9):
        a = i * math.tau / 9
        m.rock(V(math.cos(a) * 0.38, 0.06, math.sin(a) * 0.38), 0.11, seed=i)
    for i in range(4):
        a = i * math.tau / 4 + 0.4
        m.log(V(math.cos(a) * 0.3, 0.06, math.sin(a) * 0.3), V(-math.cos(a) * 0.04, 0.17, -math.sin(a) * 0.04), 0.055)
    m.lathe(V(0, 0.015, 0), [(0.3, 0), (0.18, 0.04), (0, 0.06)], CHAR, segs=10)
    return m


def campfire():
    m = Model()
    for i in range(12):
        a = i / 12 * math.tau + rng.random() * 0.2
        m.rock(V(math.cos(a) * 0.62, 0.07, math.sin(a) * 0.62), 0.13 + 0.05 * rng.random(), STONE, 1.0, 0.75, i)
    m.lathe(V(0, 0.012, 0), [(0.56, 0), (0.36, 0.05), (0.14, 0.09), (0, 0.1)], CHAR, segs=14, wob=0.3)
    for i in range(6):
        a = i / 6 * math.tau + 0.3
        foot = V(math.cos(a) * 0.55, 0.07, math.sin(a) * 0.55)
        tip = V(math.cos(a + 0.35) * 0.05, 0.42 + 0.08 * (i % 3), math.sin(a + 0.35) * 0.05)
        mid = foot.lerp(tip, 0.55)
        m.log(foot, mid, 0.07, 0.9)
        m.tube(mid, tip, 0.062, 0.04, CHAR, 1.3, segs=7, smooth=False, wob=0.3)
    return m


def flame():
    """One tongue, a metre tall; the game scales and sways several."""
    m = Model()
    prof = [(0.0, 0), (0.19, 0.1), (0.24, 0.24), (0.19, 0.42), (0.12, 0.60), (0.07, 0.76), (0.03, 0.9), (0.0, 1.0)]
    n = len(prof) - 1

    def P(u, v):
        j = round(v * n)
        r, y = prof[j]
        a = round(u * 7) % 7 / 7 * math.tau + y * 2.2
        return V(math.cos(a) * r + 0.06 * math.sin(y * 5.5) * y, y, math.sin(a) * r)

    m.grid(P, 7, n, FLAME, 1.0, False)
    return m


def logseat():
    m = Model()
    m.log(V(-0.95, 0.21, 0), V(0.95, 0.21, 0.03), 0.22, 1.0, 11)
    m.tube(V(-0.3, 0.38, 0.0), V(-0.36, 0.56, 0.1), 0.05, 0.035, BARK, segs=6)
    # a saddle thrown over it
    def seat(u, v):
        x = 0.05 + 0.62 * u
        a = (v - 0.5) * 2.5
        horn = 0.12 * (abs(u - 0.5) * 2) ** 3 * max(0.0, math.cos(a))
        r = 0.245
        return V(x, 0.215 + math.cos(a) * r + horn, math.sin(a) * r)
    m.grid(seat, 8, 8, LEATHER, lambda i, j: 0.8 if j in (0, 7) else 1.1)
    for s in (-1, 1):
        m.rope(V(0.36, 0.34, s * 0.23), V(0.36, 0.1, s * 0.25), 0.016)
        m.tube(V(0.32, 0.08, s * 0.25), V(0.40, 0.08, s * 0.25), 0.045, 0.045, IRON, segs=7)
    return m


def woodpile():
    m = Model()
    for row, (n, y) in enumerate(((5, 0.09), (4, 0.25), (3, 0.41))):
        for i in range(n):
            x = (i - (n - 1) / 2) * 0.185
            m.log(V(x, y, -0.42 + rng.random() * 0.1), V(x + rng.random() * 0.04, y, 0.34 + rng.random() * 0.1), 0.087, 0.85 + 0.3 * rng.random(), 8)
    m.log(V(0.82, 0.0, 0.1), V(0.82, 0.34, 0.1), 0.2, 1.0, 11)          # chopping block
    m.tube(V(0.82, 0.34, 0.1), V(1.12, 0.66, 0.22), 0.025, 0.028, ENDGRAIN, segs=6)
    m.face([V(0.80, 0.32, 0.1), V(0.76, 0.46, 0.1), V(0.93, 0.50, 0.1), V(0.89, 0.34, 0.1)], STEEL)
    return m


def table():
    m = Model()
    for i in range(4):
        m.box((0, 0.74, -0.27 + i * 0.18), (0.72, 0.03, 0.086), WOOD, 0.85 + 0.3 * rng.random())
    for s in (-1, 1):
        m.tube(V(s * 0.55, 0, 0.3), V(s * 0.55, 0.71, -0.22), 0.04, 0.04, DARKWOOD, segs=6)
        m.tube(V(s * 0.55, 0, -0.3), V(s * 0.55, 0.71, 0.22), 0.04, 0.04, DARKWOOD, segs=6)
    m.lathe(V(-0.35, 0.77, 0.05), [(0.07, 0), (0.08, 0.14), (0.075, 0.15), (0, 0.13)], ENDGRAIN, segs=9)
    m.lathe(V(0.4, 0.77, -0.08), [(0.06, 0), (0.115, 0.08), (0.07, 0.19), (0.05, 0.26), (0.065, 0.28), (0, 0.27)], LEATHER, 1.2, segs=10)
    m.rock(V(0.05, 0.82, 0.08), 0.12, ENDGRAIN, 1.1, 0.6, 3)
    m.face([V(-0.22, 0.772, -0.2), V(0.2, 0.772, -0.24), V(0.24, 0.772, 0.0), V(-0.18, 0.772, 0.04)], SACK, 1.35)          # a map
    for s in (-1, 1):          # stools
        c = V(s * 0.98, 0, 0.25)
        m.lathe(c + V(0, 0.42, 0), [(0, 0), (0.21, 0), (0.22, 0.07), (0, 0.075)], ENDGRAIN, segs=11, smooth=False)
        for i in range(3):
            a = i * math.tau / 3
            m.tube(c + V(math.cos(a) * 0.2, 0, math.sin(a) * 0.2), c + V(math.cos(a) * 0.11, 0.43, math.sin(a) * 0.11), 0.03, 0.03, DARKWOOD, segs=5)
    return m


def pallet():
    m = Model()
    for s in (-1, 1):
        m.tube(V(s * 0.34, 0.14, -0.8), V(s * 0.34, 0.14, 0.8), 0.03, 0.03, DARKWOOD, segs=6)
        for z in (-0.68, 0.68):
            m.tube(V(s * 0.34, 0, z), V(s * 0.34, 0.14, z), 0.03, 0.03, DARKWOOD, segs=5)
    m.grid(lambda u, v: V(-0.33 + 0.66 * u, 0.17 - 0.03 * math.sin(u * math.pi), -0.74 + 1.48 * v), 5, 6, SACK, 0.85)

    def blanket(u, v):          # over a lying man
        x = -0.36 + 0.72 * u
        z = -0.28 + 1.0 * v
        body = 0.19 * max(0.0, math.cos((u - 0.5) * 3.0)) * (1.0 - 0.35 * v)
        return V(x, 0.17 + body + 0.012 * math.sin(v * 17 + u * 6), z)

    m.grid(blanket, 8, 9, CLOTH, lambda i, j: 0.85 if j % 3 == 0 else 1.0)
    m.rock(V(0, 0.29, -0.52), 0.135, LEATHER, 1.7, 0.95, 5)          # the head on its pillow
    m.grid(lambda u, v: V(-0.22 + 0.44 * u, 0.17 + 0.09 * math.sin(u * math.pi) * math.sin(v * math.pi), -0.78 + 0.3 * v), 5, 4, SACK, 1.3)
    return m


def banner_stand():
    """A heap of stones that holds a company's standard."""
    m = Model()
    for i in range(7):
        a = i / 7 * math.tau
        m.rock(V(math.cos(a) * 0.2, 0.07, math.sin(a) * 0.2), 0.13, STONE, 0.95, 0.75, i + 20)
    m.rock(V(0.02, 0.17, 0.02), 0.13, STONE, 1.05, 0.7, 31)
    return m


def lantern():
    m = Model()
    m.tube(V(0, 0, 0), V(0, 1.75, 0), 0.045, 0.035, DARKWOOD, segs=7)
    m.tube(V(0, 1.68, 0), V(0.34, 1.7, 0), 0.025, 0.02, IRON, segs=5)
    c = V(0.33, 1.45, 0)
    m.tube(c + V(0, 0.13, 0), V(0.33, 1.7, 0), 0.008, 0.008, IRON, segs=4)
    m.lathe(c + V(0, 0.09, 0), [(0.115, 0), (0.02, 0.07)], IRON, segs=8, smooth=False)
    m.lathe(c + V(0, -0.12, 0), [(0, 0), (0.09, 0.01), (0.09, 0.03)], IRON, segs=8, smooth=False)
    for i in range(6):
        a = i / 6 * math.tau
        o = V(math.cos(a) * 0.085, 0, math.sin(a) * 0.085)
        m.tube(c + o + V(0, -0.1, 0), c + o + V(0, 0.1, 0), 0.008, 0.008, IRON, segs=4)
    m.lathe(c + V(0, -0.08, 0), [(0, 0), (0.055, 0.04), (0.05, 0.1), (0, 0.15)], FLAME, segs=7)
    return m


def memorial():
    m = Model()
    hw, h, d = 0.42, 1.5, 0.11
    outline = [V(-hw * 1.06, 0, 0), V(hw * 1.06, 0, 0), V(hw, h - hw, 0)]
    outline += [V(math.cos(a) * hw, h - hw + math.sin(a) * hw, 0) for a in (i / 10 * math.pi for i in range(1, 10))]
    outline += [V(-hw, h - hw, 0)]
    m.face([p + V(0, 0, d) for p in outline], STONE, 1.12)
    m.face([p + V(0, 0, -d) for p in reversed(outline)], STONE, 0.9)
    for i in range(len(outline)):
        a, b = outline[i], outline[(i + 1) % len(outline)]
        m.face([a + V(0, 0, d), a + V(0, 0, -d), b + V(0, 0, -d), b + V(0, 0, d)], STONE, 0.98)
    z = d + 0.006          # a sword cut in the head of it and lines for the names
    cut = lambda x0, y0, x1, y1: m.face([V(x0, y0, z), V(x1, y0, z), V(x1, y1, z), V(x0, y1, z)], STONE, 0.45)
    cut(-0.022, 0.98, 0.022, 1.36)
    cut(-0.13, 1.23, 0.13, 1.27)
    for i in range(5):
        w = 0.28 - 0.06 * rng.random()
        cut(-w, 0.82 - i * 0.12, w, 0.855 - i * 0.12)
    for i in range(11):
        m.rock(V(-0.58 + i * 0.116, 0.07, 0.2 + 0.06 * (i % 2)), 0.12, STONE, 0.9, 0.7, i + 40)
    for i in range(5):          # candles
        x, hh = (i - 2) * 0.17, 0.13 + 0.05 * (i % 2)
        m.tube(V(x, 0.0, 0.42), V(x, hh, 0.42), 0.032, 0.03, SACK, 1.5, segs=7)          # lit by the game, one for each of the dead
    return m


def pine():
    m = Model()
    m.tube(V(0, 0, 0), V(0, 1.4, 0), 0.2, 0.13, BARK, segs=7, smooth=False, wob=0.25)
    for k, (y, r, hh) in enumerate(((0.9, 1.45, 1.35), (1.7, 1.18, 1.3), (2.5, 0.92, 1.2), (3.3, 0.66, 1.1), (4.0, 0.4, 0.95))):
        n = 11
        ph = rng.random() * 6
        rim = []
        for i in range(n * 2):
            a = ph + i / (n * 2) * math.tau
            rr = r * (1.0 if i % 2 == 0 else 0.68) * (0.9 + 0.2 * rng.random())
            rim.append(V(math.cos(a) * rr, y - (0.14 if i % 2 == 0 else 0), math.sin(a) * rr))
        top, under = V(0, y + hh, 0), V(0, y + 0.22, 0)
        for i in range(n * 2):
            a, b = rim[i], rim[(i + 1) % (n * 2)]
            m.face([a, b, top], LEAF, 0.86 + 0.28 * rng.random() + k * 0.03)
            m.face([b, a, under], LEAF, 0.55)
    return m


def clump(m, c, r, seed):
    tmp = bmesh.new()
    bmesh.ops.create_icosphere(tmp, subdivisions=3, radius=1)
    c = Vector(c)
    pts = {v.index: c + v.co * r * (1 + 0.4 * noise.noise(v.co * 3.1 + V(seed, seed * 2.3, 0))) for v in tmp.verts}
    t = 0.85 + 0.3 * rng.random()
    for f in tmp.faces:
        m.face([pts[v.index] for v in f.verts], LEAF, t * (0.92 + 0.16 * rng.random()))
    tmp.free()


def oak():
    m = Model()
    m.tube(V(0, 0, 0), V(0.05, 1.5, 0), 0.27, 0.17, BARK, segs=8, smooth=False, wob=0.3)
    for x, y, z in ((-0.8, 2.1, 0.1), (0.85, 2.25, -0.15), (0.1, 2.5, 0.2)):
        m.tube(V(0.03, 1.25, 0), V(x, y, z), 0.12, 0.06, BARK, segs=6, smooth=False, wob=0.2)
    for i, (x, y, z, r) in enumerate(((-0.95, 2.45, 0.1, 0.8), (0.95, 2.55, -0.1, 0.85), (0.05, 3.2, 0.0, 1.0), (0.1, 2.4, 0.55, 0.75), (-0.2, 2.5, -0.6, 0.8))):
        clump(m, (x, y, z), r, i * 3.7)
    return m


def bush():
    m = Model()
    for i, (x, y, z, r) in enumerate(((-0.3, 0.24, 0.0, 0.34), (0.25, 0.3, 0.05, 0.4), (0.02, 0.42, -0.15, 0.34))):
        clump(m, (x, y, z), r, i * 5.1)
    return m


def rocks():
    m = Model()
    m.rock(V(0, 0.2, 0), 0.4, STONE, 1.0, 0.65, 11)
    m.rock(V(0.45, 0.1, 0.18), 0.2, STONE, 0.9, 0.7, 12)
    m.rock(V(-0.38, 0.07, 0.28), 0.13, STONE, 1.1, 0.7, 13)
    return m


def tuft():
    m = Model()
    for i in range(11):
        a, r = rng.random() * math.tau, rng.random() * 0.16
        base = V(math.cos(a) * r, 0, math.sin(a) * r)
        lean = V((rng.random() - 0.5) * 0.18, 0.16 + 0.16 * rng.random(), (rng.random() - 0.5) * 0.18)
        side = V(math.cos(a + 1.57), 0, math.sin(a + 1.57)) * 0.026
        m.face([base - side, base + side, base + lean], LEAF, 0.9 + 0.35 * rng.random())
    return m


MODELS = {
    "tent_ridge": (tent_ridge, True), "tent_round": (tent_round, True), "tent_surgeon": (lambda: tent_ridge(True), True),
    "wagon": (wagon, True), "rack": (rack, True), "stores": (stores, True), "sacks": (sacks, True), "cauldron": (cauldron, True),
    "campfire": (campfire, True), "flame": (flame, False), "logseat": (logseat, True), "woodpile": (woodpile, True), "table": (table, True),
    "pallet": (pallet, True), "banner_stand": (banner_stand, True), "lantern": (lantern, True), "memorial": (memorial, True),
    "pine": (pine, True), "oak": (oak, True), "bush": (bush, True), "rocks": (rocks, True), "tuft": (tuft, False),
}


# ---------------------------------------------------------------- bake and write

def hemisphere(n):
    out = []
    for i in range(n):
        z = math.sqrt((i + 0.5) / n)
        a = i * 2.39996
        r = math.sqrt(1 - z * z)
        out.append(V(math.cos(a) * r, math.sin(a) * r, z))
    return out


RAYS = hemisphere(32)


def bake(m, ao_on):
    """The triangles as (pos, normal, slot, grey), occlusion cast against the model and the ground it stands on."""
    bm = m.bm
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
    bm.normal_update()
    verts = [v.co.copy() for v in bm.verts]
    bm.verts.index_update()
    polys = [[v.index for v in f.verts] for f in bm.faces]
    g = len(verts)
    verts += [V(-9, -0.004, -9), V(9, -0.004, -9), V(9, -0.004, 9), V(-9, -0.004, 9)]
    polys.append([g, g + 1, g + 2, g + 3])
    tree = BVHTree.FromPolygons(verts, polys)
    cache = {}

    def occ(p, n):
        key = (tuple(round(c, 3) for c in p), tuple(round(c, 1) for c in n))
        if key not in cache:
            rot = V(0, 0, 1).rotation_difference(n).to_matrix()
            hit = 0.0
            for r in RAYS:
                d = rot @ r
                loc, _, _, dist = tree.ray_cast(p + n * 0.012, d, 0.7)
                if loc is not None:
                    hit += 1 - 0.5 * dist / 0.7
            cache[key] = max(0.0, 1 - hit / len(RAYS))
        return cache[key]

    centre = sum((v.co for v in bm.verts), V(0, 0, 0)) / max(1, len(bm.verts))
    tris = []
    for tri in bm.calc_loop_triangles():
        f = tri[0].face
        slot, tone, smooth = f[m.slot], f[m.tone], f[m.smooth]
        for loop in tri:
            v = loop.vert
            n = f.normal.copy()
            if smooth:
                n = Vector((0, 0, 0))
                for lf in v.link_faces:
                    if lf[m.smooth] and lf.normal.dot(f.normal) > 0.5:
                        n += lf.normal
                n = n.normalized() if n.length > 1e-6 else f.normal.copy()
            if n.length < 1e-6:
                n = V(0, 1, 0)
            # Surfaces are two sided in the game: point the normal out of the model so it is lit from outside.
            probe = v.co + n * 0.015
            back = v.co - n * 0.015
            if slot in (CANVAS, CLOTH, SACK, LEATHER, LEAF, LINING, RED) and n.dot(v.co - V(centre.x, centre.y * 0.5, centre.z)) < 0:
                n = -n
            grey = tone
            if ao_on and slot != FLAME:
                grey *= 0.42 + 0.58 * occ(v.co.lerp(f.calc_center_median(), 0.06), n)
            tris.append((v.co.copy(), n.copy(), slot, grey))
    return tris


def write_pack(path, parts):
    with open(path, "wb") as f:
        f.write(b"IMSH")
        f.write(struct.pack("<II", 1, len(parts)))
        for name, tris in parts.items():
            f.write(struct.pack("<H", len(name)))
            f.write(name.encode())
            f.write(struct.pack("<I", len(tris)))
            for p, n, slot, grey in tris:
                g = max(0, min(255, int(round(grey * 200))))          # 200 = a tone of 1, so tones above it survive
                f.write(struct.pack("<8f4B", p.x, p.y, p.z, n.x, n.y, n.z, slot, 0.0, g, g, g, 255))


def to_blender(parts, scene):
    """Lay every model out in a Blender scene (z up) with preview materials, for looking at."""
    mats = []
    for i, c in enumerate(SLOT_PREVIEW):
        mat = bpy.data.materials.get(f"IFC_{i}") or bpy.data.materials.new(f"IFC_{i}")
        mat.use_nodes = True
        nt = mat.node_tree
        bsdf = next(n for n in nt.nodes if n.type == "BSDF_PRINCIPLED")
        attr = next((n for n in nt.nodes if n.type == "ATTRIBUTE"), None) or nt.nodes.new("ShaderNodeAttribute")
        attr.attribute_name = "ao"
        mix = next((n for n in nt.nodes if n.type == "VECT_MATH"), None) or nt.nodes.new("ShaderNodeVectorMath")
        mix.operation = "MULTIPLY"
        mix.inputs[0].default_value = c
        nt.links.new(attr.outputs["Color"], mix.inputs[1])
        nt.links.new(mix.outputs[0], bsdf.inputs["Base Color"])
        bsdf.inputs["Roughness"].default_value = 0.85
        if i == FLAME:
            nt.links.new(mix.outputs[0], bsdf.inputs["Emission Color"])
            bsdf.inputs["Emission Strength"].default_value = 4
        mats.append(mat)
    for k, (name, tris) in enumerate(parts.items()):
        old = bpy.data.objects.get("ifc_" + name)
        if old:
            bpy.data.objects.remove(old, do_unlink=True)
        me = bpy.data.meshes.new("ifc_" + name)
        co = [(p.x, -p.z, p.y) for p, _, _, _ in tris]
        me.from_pydata(co, [], [(i, i + 1, i + 2) for i in range(0, len(co), 3)])
        for mat in mats:
            me.materials.append(mat)
        col = me.color_attributes.new("ao", "FLOAT_COLOR", "POINT")
        for i, (_, _, _, grey) in enumerate(tris):
            col.data[i].color = (grey, grey, grey, 1)
        for i, poly in enumerate(me.polygons):
            poly.material_index = tris[i * 3][2]
        ob = bpy.data.objects.new("ifc_" + name, me)
        ob.location = ((k % 6) * 4.5, -(k // 6) * 6.0, 0)
        scene.collection.objects.link(ob)


def sheet(parts, path):
    """A render of every model from a little above, a sun and a warm fill."""
    scene = bpy.data.scenes.new("IF_camp_sheet")
    to_blender(parts, scene)
    world = bpy.data.worlds.new("IFC_world")
    world.use_nodes = True
    next(n for n in world.node_tree.nodes if n.type == "BACKGROUND").inputs[0].default_value = (0.25, 0.3, 0.4, 1)
    scene.world = world
    ground = bpy.data.meshes.new("g")
    ground.from_pydata([(-20, -40, -0.01), (45, -40, -0.01), (45, 20, -0.01), (-20, 20, -0.01)], [], [(0, 1, 2, 3)])
    gm = bpy.data.materials.new("IFC_ground")
    gm.use_nodes = True
    next(n for n in gm.node_tree.nodes if n.type == "BSDF_PRINCIPLED").inputs["Base Color"].default_value = (0.08, 0.1, 0.045, 1)
    ground.materials.append(gm)
    scene.collection.objects.link(bpy.data.objects.new("g", ground))
    sun = bpy.data.lights.new("s", "SUN")
    sun.energy = 3.5
    sun.color = (1, 0.93, 0.82)
    so = bpy.data.objects.new("s", sun)
    so.rotation_euler = (math.radians(48), math.radians(-28), 0)
    scene.collection.objects.link(so)
    cam = bpy.data.cameras.new("c")
    cam.type = "ORTHO"
    cam.ortho_scale = 28
    co = bpy.data.objects.new("c", cam)
    el = math.radians(26)
    target = Vector((11.25, -9.0, 1.2))
    co.location = target + Vector((0, -math.cos(el), math.sin(el))) * 60
    co.rotation_euler = (math.radians(90) - el, 0, 0)
    scene.collection.objects.link(co)
    scene.camera = co
    scene.render.resolution_x, scene.render.resolution_y = 1920, 1280
    scene.render.filepath = os.path.abspath(path)
    bpy.ops.render.render(write_still=True, scene=scene.name)


def build():
    parts = {}
    for name, (fn, ao) in MODELS.items():
        rng.seed(sum(map(ord, name)))
        parts[name] = bake(fn(), ao)
    return parts


if __name__ == "__main__":
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    root = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
    parts = build()
    write_pack(os.path.join(root, "Data", "meshes", "camp.bin"), parts)
    for name, tris in parts.items():
        print(f"camp part {name}: {len(tris) // 3} tris")
    print("camp total", sum(len(t) for t in parts.values()) // 3)
    if "--sheet" in args:
        sheet(parts, args[args.index("--sheet") + 1])

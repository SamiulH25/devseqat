"""Armour built over the unit pack's own torso, helm and shield shapes, written as Data/meshes/kit.bin.

    blender -b -P tools/blender/kit.py [-- --sheet out.png]

Starting from the game's parts keeps every piece fitted to the rig. The slot is the unit material id (see war_assets.py).
Torso parts are in foot-height space (chest 0.80..1.41), helms round the head's centre, shields round the grip; +z is front.
"""
import bpy, math, os, random, struct, sys
from mathutils import Vector, noise
from mathutils.bvhtree import BVHTree

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
sys.path.insert(0, os.path.join(ROOT, "tools", "blender"))

CLOTH, CLOTHDARK, TRIM, STEEL, MAIL, BRASS, LEATHER, WOOD, SKIN, HAIR, DARK = 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 13
rng = random.Random(7)
BONE = (0.88, 0.81, 0.64)             # slot 0 with its own colour: horn must not take the man's hair colour


def V(x, y, z):
    return Vector((x, y, z))


def read_pack(path):
    parts = {}
    b = open(path, "rb").read()
    o = 12
    for _ in range(struct.unpack_from("<I", b, 8)[0]):
        n = struct.unpack_from("<H", b, o)[0]
        name = b[o + 2:o + 2 + n].decode()
        c = struct.unpack_from("<I", b, o + 2 + n)[0]
        o += 6 + n
        tris = []
        for i in range(0, c, 3):
            v = [struct.unpack_from("<8f4B", b, o + (i + k) * 36) for k in range(3)]
            tris.append([[Vector(x[0:3]) for x in v], int(round(v[0][6])), [x[8] / 255 for x in v], [Vector(x[3:6]) for x in v]])
        parts[name] = tris
        o += c * 36
    return parts


BASE = None


LINEN, DRAB, SLATE = (0.74, 0.68, 0.54), (0.47, 0.45, 0.38), (0.37, 0.39, 0.40)
MADDER, WOAD, MOSS = (0.56, 0.24, 0.19), (0.27, 0.36, 0.52), (0.35, 0.41, 0.24)


def shade(g, k):
    return tuple(c * k for c in g) if isinstance(g, tuple) else g * k


class Part:
    """Triangles in game axes: [points, slot, greys, normals]."""

    def __init__(self, *bases):
        self.t = [[list(p), s, list(g), list(n)] for b in bases for p, s, g, n in BASE[b]]
        self.hull = BVHTree.FromPolygons([p for t in self.t for p in t[0]], [(i * 3, i * 3 + 1, i * 3 + 2) for i in range(len(self.t))]) if self.t else None

    def tri(self, a, b, c, slot, grey=0.86, out=None):
        n = (b - a).cross(c - a).normalized()
        if out is not None and n.dot(out) < 0:
            b, c, n = c, b, -n
        self.t.append([[a, b, c], slot, [grey] * 3, [n] * 3])

    def poly(self, pts, slot, grey=0.86, out=None):
        for i in range(1, len(pts) - 1):
            self.tri(pts[0], pts[i], pts[i + 1], slot, grey, out)

    def sheet(self, pts, slot, grey=0.86, out=V(0, 0, 1)):
        """A piece of cloth or plank seen from both sides."""
        self.poly(pts, slot, grey, out)
        self.poly(pts, slot, shade(grey, 0.72), -out)

    def slab(self, pts, depth, slot, grey=0.86, out=V(0, 0, 1)):
        front = [p + out * depth for p in pts]
        self.poly(front, slot, grey, out)
        self.poly(pts, slot, shade(grey, 0.7), -out)
        mid = sum(front, V(0, 0, 0)) / len(front)
        for i in range(len(pts)):
            j = (i + 1) % len(pts)
            side = (front[i] + front[j]) / 2 - mid
            self.poly([pts[i], pts[j], front[j], front[i]], slot, shade(grey, 0.8), side)

    def dye(self, colour, *slots):
        """Faded cloth of its own colour, in place of the side's: the shading of the shape is kept."""
        for t in self.t:
            if t[1] in slots:
                t[1], t[2] = 0, [shade(colour, min(1.15, g if not isinstance(g, tuple) else 1) * 1.08) for g in t[2]]

    def on(self, x, y, front=True, lift=0.008):
        """The point of the base shape's skin at (x, y), seen from the front or the back."""
        s = 1 if front else -1
        hit = self.hull.ray_cast(V(x, y, 2 * s), V(0, 0, -s))[0]
        return (hit if hit else V(x, y, 0.15 * s)) + V(0, 0, lift * s)

    def patch(self, x, y, w, h, slot, grey=0.86, front=True, stitch=True):
        w, h = (w * 1.2, h * 1.2) if stitch else (w, h)               # mends must read at a dozen pixels
        """A ragged piece sewn on, following the surface, with dark stitches along two edges."""
        j = lambda: (rng.random() - 0.5) * w * 0.35
        grid = [[self.on(x + w * (i / 2 - 0.5) + j(), y + h * (k / 2 - 0.5) + j(), front, 0.012) for i in range(3)] for k in range(3)]
        out = V(0, 0, 1 if front else -1)
        for k in range(2):
            for i in range(2):
                self.poly([grid[k][i], grid[k][i + 1], grid[k + 1][i + 1], grid[k + 1][i]], slot, grey, out)
        if stitch:
            for a, b in ((grid[2][0], grid[2][2]), (grid[0][0], grid[2][0])):
                for t in (0.15, 0.5, 0.85):
                    c = a.lerp(b, t) + out * 0.006
                    self.poly([c + V(-0.007, -0.011, 0), c + V(0.007, -0.011, 0), c + V(0.007, 0.011, 0), c + V(-0.007, 0.011, 0)], DARK, 0.8, out)

    def rust(self, scale, share, slot, grey, only=None):
        """Blotches: whole facets turn to rust or grime where the noise runs high."""
        for t in self.t:
            if only is not None and t[1] != only:
                continue
            mid = (t[0][0] + t[0][1] + t[0][2]) / 3
            if noise.noise(mid * scale + V(3.1, 1.7, 5.3)) > share:
                t[1], t[2] = slot, [grey] * 3

    def hem(self, y, rx, rz, lo, hi, n, slot, grey=0.8, skip=0.15):
        """A torn skirt edge: tongues of different lengths hanging round an ellipse."""
        for i in range(n):
            if rng.random() < skip:
                continue
            a0, a1 = i * math.tau / n, (i + 1.04) * math.tau / n
            p = lambda a, h, k: V(math.sin(a) * rx * k, h, math.cos(a) * rz * k)
            low = y - (lo + rng.random() * (hi - lo))
            am = a0 + (a1 - a0) * (0.2 + 0.6 * rng.random())
            out = p((a0 + a1) / 2, 0, 1)
            self.sheet([p(a0, y, 1), p(a1, y, 1), p(am, low, 1.1)], slot, shade(grey, 0.85 + 0.3 * rng.random()), out)


# ---------- tattered outlaw kit ----------

def chest_patched_gambeson():
    """A faded quilted coat, mended in whatever cloth came to hand."""
    p = Part("chest_tunic")
    p.dye(DRAB, CLOTH, CLOTHDARK)
    for x in (-0.12, -0.04, 0.05, 0.13):                              # the quilting seams
        for k in range(6):
            y0, y1 = 0.84 + k * 0.08, 0.915 + k * 0.08
            a, b = p.on(x, y0, True, 0.006), p.on(x, y1, True, 0.006)
            p.poly([a + V(-0.004, 0, 0), a + V(0.004, 0, 0), b + V(0.004, 0, 0), b + V(-0.004, 0, 0)], 0, shade(DRAB, 0.6), V(0, 0, 1))
    p.patch(-0.09, 1.21, 0.12, 0.11, 0, MADDER)
    p.patch(0.08, 0.95, 0.11, 0.13, 0, LINEN)
    p.patch(0.11, 1.25, 0.07, 0.08, DARK, 0.6, stitch=False)          # a hole through to the dark inside
    p.patch(-0.02, 1.08, 0.13, 0.11, 0, MOSS, front=False)
    p.patch(0.09, 1.24, 0.11, 0.11, 0, LINEN, front=False)
    return p

def chest_patched_leather():
    """A worn jerkin laced with rope, an old blue patch on it."""
    p = Part("chest_leather")
    p.dye((0.50, 0.36, 0.24), 7, 11, 12)
    p.patch(0.08, 1.17, 0.11, 0.13, 0, WOAD)
    p.patch(-0.10, 0.93, 0.10, 0.09, 0, LINEN)
    p.patch(-0.06, 1.18, 0.14, 0.12, 0, MOSS, front=False)
    for i in range(9):                                               # a rope baldric in place of the buckled strap
        a, b = i / 9, (i + 1) / 9
        q = lambda t: p.on(-0.17 + 0.33 * t, 1.30 - 0.42 * t, True, 0.02)
        p.sheet([q(a) + V(0, 0.016, 0), q(b) + V(0, 0.016, 0), q(b) - V(0, 0.016, 0), q(a) - V(0, 0.016, 0)], 0, shade(LINEN, 1.0 if i % 2 else 0.8))
    return p

def chest_rusty_mail():
    """Old mail, dull and holed, the shirt showing through the tears."""
    p = Part("chest_mail")
    for t in p.t:
        t[2] = [g * 0.8 for g in t[2]]
    for x, y, w, front in ((0.09, 1.17, 0.10, True), (-0.08, 0.92, 0.08, True), (-0.05, 1.22, 0.11, False)):
        p.patch(x, y, w * 1.2, w * 1.2, DARK, 0.7, front, stitch=False)
        p.patch(x, y - w * 0.1, w * 0.65, w * 0.7, 0, LINEN, front, stitch=False)
    return p

def chest_torn_tabard():
    """A stolen surcoat, ripped and hanging off one shoulder, over a stained coat."""
    p = Part("chest_tunic")
    p.dye(DRAB, CLOTH, CLOTHDARK)
    for front in (True, False):
        out = V(0, 0, 1 if front else -1)
        rows = [(1.34, -0.04, 0.14), (1.20, -0.13, 0.14), (1.04, -0.125, 0.12), (0.88, -0.14, 0.13), (0.70, -0.15, 0.10)]
        pts = []
        for y, a, b in rows:
            line = [a + (b - a) * i / 3 for i in range(4)]
            pts.append([p.on(x, y, front, 0.02) if y > 0.84 else V(x, y, (0.285 if front else -0.27)) for x in line])
        for k in range(len(rows) - 1):
            for i in range(3):
                p.sheet([pts[k][i], pts[k][i + 1], pts[k + 1][i + 1], pts[k + 1][i]], CLOTH, 1.0 if (i + k) % 3 else 0.7, out)
        for i, drop in enumerate((0.11, 0.02, 0.16)):                # the ragged foot
            a, b = pts[-1][i], pts[-1][i + 1]
            p.sheet([a, b, a.lerp(b, 0.3) - V(0, drop, 0)], CLOTH, 0.8, out)
    p.patch(0.02, 1.05, 0.09, 0.11, DARK, 0.9, stitch=False)
    return p


def chest_odd_plate():
    """One dented breastplate, too big and strapped on askew, over a leather coat."""
    p = Part("chest_leather")
    p.dye((0.50, 0.36, 0.24), 7, 11, 12)
    ring = [(-0.15, 1.27), (-0.06, 1.34), (0.08, 1.32), (0.13, 1.22), (0.12, 1.02), (0.02, 0.96), (-0.12, 1.01), (-0.17, 1.14)]
    rim = [p.on(x, y, True, 0.022) for x, y in ring]
    mid = p.on(-0.03, 1.16, True, 0.062)
    dent = p.on(0.04, 1.10, True, 0.024)
    for i in range(len(rim)):
        a, b = rim[i], rim[(i + 1) % len(rim)]
        m = dent if 3 <= i <= 4 else mid
        p.tri(a, b, m, STEEL, 0.62 + 0.3 * ((i * 5) % 7) / 7, V(0, 0, 1))
    p.tri(mid, rim[3], dent, STEEL, 0.5, V(0, 0, 1))
    p.tri(mid, dent, rim[5], STEEL, 0.95, V(0, 0, 1))
    for a, b in (((-0.15, 1.27), (0.05, 1.39)), ((0.12, 1.04), (0.19, 0.98))):
        q, r = p.on(*a, True, 0.03), p.on(*b, True, 0.03)
        side = V(0.018, -0.018, 0)
        p.sheet([q - side, r - side, r + side, q + side], DARK, 0.9)
    return p


def skirt_rags():
    """The skirt under all of it: faded, patched and torn at the foot."""
    p = Part("skirt_tunic")
    p.dye(SLATE, CLOTH, CLOTHDARK)
    p.patch(0.07, 0.66, 0.11, 0.12, 0, LINEN)
    p.patch(-0.09, 0.57, 0.09, 0.08, 0, MADDER)
    p.patch(-0.04, 0.68, 0.11, 0.10, 0, MOSS, front=False)
    p.hem(0.50, 0.288, 0.236, 0.03, 0.17, 14, 0, SLATE)
    return p

def skirt_rags_mail():
    p = Part("skirt_mail")
    for t in p.t:
        t[2] = [g * 0.8 for g in t[2]]
    low = min(v.y for t in p.t for v in t[0])
    p.hem(low + 0.03, 0.288, 0.236, 0.03, 0.17, 18, MAIL, 0.7, skip=0.25)
    return p

def shld_rag_cloak():
    """A ragged cloak off the shoulders, longer on one side."""
    p = Part()
    cols, rows = 6, 5
    drop = [0.62, 0.80, 0.55, 0.70, 0.48, 0.66, 0.40]
    def at(i, k):
        u, v = i / cols, k / rows
        y = 1.38 - v * drop[i]
        spread = 0.20 + 0.07 * v
        return V((u - 0.5) * 2 * spread, y, -0.17 - 0.09 * v - 0.025 * math.sin(i * 2.4) * v + 0.07 * abs(u - 0.5) * (1 - v) * 2)
    for k in range(rows):
        for i in range(cols):
            if (i, k) in ((2, 3), (4, 2)):
                continue                                              # moth and sword holes
            p.sheet([at(i, k), at(i + 1, k), at(i + 1, k + 1), at(i, k + 1)], 0, shade(MOSS, 0.85 + 0.25 * ((i * 3 + k) % 4) / 3), V(0, 0, -1))
    for i in range(cols):
        a, b = at(i, rows), at(i + 1, rows)
        p.sheet([a, b, a.lerp(b, 0.5) - V(0, 0.05 + 0.08 * rng.random(), 0)], 0, shade(MOSS, 0.8), V(0, 0, -1))
    for sx in (-1, 1):                                                # knotted over the collarbones
        p.sheet([V(sx * 0.21, 1.39, -0.15), V(sx * 0.17, 1.40, 0.02), V(sx * 0.05, 1.31, 0.19), V(sx * 0.11, 1.27, 0.18), V(sx * 0.23, 1.33, 0.0)], 0, MOSS, V(0, 0.4, 1))
    return p


def helm_sack_hood():
    """A feed sack pulled over the head, eye holes cut in it and a cord round the neck."""
    p = Part("helm_hood")
    for t in p.t:
        t[1], t[2] = 0, [shade(LINEN, min(1.0, g * 1.1)) for g in t[2]]
    face = [V(-0.13, 0.11, 0.17), V(0.13, 0.11, 0.17), V(0.15, -0.05, 0.19), V(0.10, -0.19, 0.16), V(-0.11, -0.18, 0.16), V(-0.15, -0.04, 0.19)]
    p.poly(face, 0, shade(LINEN, 1.1), V(0, 0, 1))
    for x in (-0.058, 0.058):
        c = V(x, 0.015 + (0.012 if x > 0 else 0), 0.197)
        p.poly([c + V(-0.034, 0, 0), c + V(0, -0.026, 0), c + V(0.034, 0.004, 0), c + V(0, 0.024, 0)], DARK, 0.2, V(0, 0, 1))
    for i in range(10):
        a, b = i * math.tau / 10, (i + 1) * math.tau / 10
        q = lambda t, y: V(math.sin(t) * 0.17, y + 0.012 * math.cos(t), math.cos(t) * 0.185)
        p.sheet([q(a, -0.16), q(b, -0.16), q(b, -0.19), q(a, -0.19)], DARK, 0.9, q(a, 0))
    for x, y in ((-0.11, 0.22), (0.12, 0.20)):                        # the sack's corners stick up like ears
        p.sheet([V(x - 0.045, y - 0.06, 0.02), V(x + 0.045, y - 0.06, 0.02), V(x * 1.35, y + 0.06, -0.01)], 0, shade(LINEN, 0.9))
    return p


def helm_dented_pot():
    """A kettle hat that has stopped several blows."""
    p = Part("helm_kettle")
    for t in p.t:
        for i, v in enumerate(t[0]):
            d = (v - V(0.17, 0.19, 0.12)).length
            if d < 0.19:
                v = v - V(0.55, 0.75, 0.35) * (0.19 - d) * 0.6
            if v.x < -0.19 and v.z > 0:
                v = v - V(0, (-0.19 - v.x) * 0.9, 0)                  # the brim bent down on one side
            t[0][i] = v
        a, b, c = t[0]
        n = (b - a).cross(c - a)
        if n.length > 1e-9:
            t[3] = [n.normalized()] * 3
    for sx in (-1, 1):
        p.sheet([V(sx * 0.15, 0.03, 0.05), V(sx * 0.165, 0.03, 0.01), V(sx * 0.07, -0.20, 0.12), V(sx * 0.05, -0.19, 0.14)], LEATHER, 0.8, V(sx, 0, 0.4))
    return p


def helm_half_visor():
    """A looted visor with one cheek gone, riveted to an iron cap."""
    p = Part("helm_spangen")
    plate = [V(-0.165, 0.055, 0.12), V(-0.02, 0.065, 0.205), V(0.035, 0.06, 0.20), V(0.015, -0.02, 0.215), V(-0.01, -0.07, 0.21),
             V(0.005, -0.15, 0.19), V(-0.09, -0.17, 0.17), V(-0.17, -0.07, 0.11)]
    p.slab(plate, 0.012, STEEL, 0.72)
    p.poly([v + V(0, 0, 0.016) for v in (V(-0.13, 0.025, 0.17), V(-0.035, 0.03, 0.202), V(-0.035, 0.004, 0.204), V(-0.13, 0.0, 0.172))], DARK, 0.2, V(0, 0, 1))
    for v in (plate[0], plate[2], plate[6]):
        c = v + V(0.006, -0.008, 0.02)
        p.poly([c + V(-0.012, 0, 0), c + V(0, -0.012, 0), c + V(0.012, 0, 0), c + V(0, 0.012, 0)], BRASS, 0.8, V(0, 0, 1))
    return p


def shield_plank():
    """Barn boards nailed to a batten: uneven, split, one short."""
    p = Part()
    boards = [(-0.30, -0.19, -0.22, 0.24), (-0.18, -0.07, -0.31, 0.29), (-0.06, 0.05, -0.33, 0.33), (0.065, 0.17, -0.28, 0.17), (0.18, 0.28, -0.20, 0.25)]
    for k, (a, b, lo, hi) in enumerate(boards):
        z = 0.012 + (0.014 if k % 2 else 0)
        mx = (a + b) / 2
        top = [V(a, hi - 0.03 * (k % 3), z), V(mx, hi + 0.015, z), V(b, hi - 0.02 * ((k + 1) % 3), z)]
        bottom = [V(b, lo + 0.02, z), V(mx - 0.02, lo - 0.02, z), V(a, lo + 0.03, z)]
        p.slab(top[::-1] + bottom[::-1], 0.028, WOOD, 0.62 + 0.32 * ((k * 3) % 5) / 5)
    for y in (0.11, -0.13):
        p.slab([V(-0.31, y - 0.028, 0.058), V(0.29, y - 0.05, 0.058), V(0.29, y + 0.006, 0.058), V(-0.31, y + 0.028, 0.058)], 0.014, STEEL, 0.55)
        for x in (-0.25, -0.12, 0.0, 0.12, 0.23):
            c = V(x, y - 0.012 - x * 0.02, 0.076)
            p.poly([c + V(-0.014, 0, 0), c + V(0, -0.014, 0), c + V(0.014, 0, 0), c + V(0, 0.014, 0)], DARK, 0.9, V(0, 0, 1))
    p.sheet([V(-0.04, 0.34, 0.056), V(-0.015, 0.34, 0.056), V(-0.035, 0.18, 0.056), V(0.01, 0.04, 0.056), V(-0.055, 0.19, 0.056)], DARK, 0.4)
    return p


def shield_cracked_kite():
    """A knight's shield with a corner cut away and a crack to the boss."""
    p = Part("shield_kite")
    p.t = [t for t in p.t if not (sum(v.x for v in t[0]) / 3 > 0.06 and sum(v.y for v in t[0]) / 3 > 0.2)]
    front = Part("shield_kite")
    line = [(0.04, 0.40), (0.09, 0.26), (0.02, 0.15), (0.07, 0.03), (-0.01, -0.09), (0.03, -0.2)]
    for (x0, y0), (x1, y1) in zip(line, line[1:]):
        a, b = front.on(x0, y0, True, 0.012), front.on(x1, y1, True, 0.012)
        w = V(0.017, 0.006, 0)
        p.poly([a - w, b - w, b + w, a + w], DARK, 0.25, V(0, 0, 1))
    p.sheet([V(0.04, 0.40, 0.02), V(0.10, 0.27, 0.03), V(0.14, 0.30, 0.02), V(0.17, 0.21, 0.02), V(0.20, 0.22, 0.015), V(0.09, 0.22, 0.02)], WOOD, 0.95)
    return p


# ---------- Skarlands ----------

def horn(p, pts, radii, slot, grey=0.9, segs=5):
    """A tapering curved tooth, tusk, tine or lock of hair along the points. Slot 0 is bone-coloured."""
    rings = []
    for k, (c, r) in enumerate(zip(pts, radii)):
        d = (pts[min(k + 1, len(pts) - 1)] - pts[max(k - 1, 0)]).normalized()
        a = d.orthogonal().normalized()
        b = d.cross(a)
        rings.append([c + (a * math.cos(i * math.tau / segs) + b * math.sin(i * math.tau / segs)) * r for i in range(segs)])
    for k in range(len(pts) - 1):
        for i in range(segs):
            j = (i + 1) % segs
            q = [rings[k][i], rings[k][j], rings[k + 1][j], rings[k + 1][i]]
            tone = 0.85 + 0.15 * k / len(pts)
            colour = shade(grey, tone) if isinstance(grey, tuple) else shade(BONE, tone * grey) if slot == 0 else tone * grey
            p.poly(q, slot, colour, sum(q, V(0, 0, 0)) / 4 - (pts[k] + pts[k + 1]) / 2)


def skull(p, c, r):
    for sx in (-1, 1):
        p.poly([c + V(0, r, 0.4 * r), c + V(sx * r, 0.2 * r, 0), c + V(sx * 0.5 * r, -r, 0.3 * r), c + V(0, -r * 1.2, 0.5 * r)], 0, tuple(c_ * (1.0 if sx > 0 else 0.85) for c_ in BONE), V(sx * 0.4, 0, 1))
        e = c + V(sx * 0.38 * r, 0.05 * r, 0.55 * r)
        p.poly([e + V(-0.22 * r, 0, 0), e + V(0, -0.25 * r, 0), e + V(0.22 * r, 0, 0), e + V(0, 0.25 * r, 0)], DARK, 0.3, V(0, 0, 1))


def ease(a, b, x):
    t = max(0.0, min(1.0, (x - a) / (b - a)))
    return t * t * (3 - 2 * t)


def reshape(p, fn):
    for t in p.t:
        t[0] = [fn(v) for v in t[0]]
        a, b, c = t[0]
        n = (b - a).cross(c - a)
        if n.length > 1e-9:
            t[3] = [n.normalized()] * 3
    p.hull = BVHTree.FromPolygons([v for t in p.t for v in t[0]], [(i * 3, i * 3 + 1, i * 3 + 2) for i in range(len(p.t))])


def chest_war_paint():
    """A great bare chest: broad shoulders and heavy muscle, half of it dyed in the side's woad and clawed with soot."""
    p = Part("chest_tunic")
    for t in p.t:
        t[1], t[2] = SKIN, [0.95] * 3
    wide = lambda y: ease(0.96, 1.24, y) * (1 - ease(1.37, 1.42, y))
    reshape(p, lambda v: V(v.x * (1 + 0.34 * wide(v.y)), v.y, v.z * (1 + 0.14 * wide(v.y))))
    for sx in (-1, 1):                                                # slabs of the breast and the neck muscles
        rim = [(0.01, 1.28), (0.12, 1.31), (0.20, 1.25), (0.17, 1.17), (0.07, 1.15), (0.01, 1.18)]
        pts = [p.on(sx * x, y, True, 0.004) for x, y in rim]
        mid = p.on(sx * 0.10, 1.23, True, 0.045)
        for i in range(len(pts)):
            p.tri(pts[i], pts[(i + 1) % len(pts)], mid, CLOTH if sx < 0 else SKIN, 1.0 if i < 3 else 0.72, V(0, 0, 1))
        for row, y in enumerate((1.09, 1.02, 0.95)):
            p.patch(sx * 0.043, y, 0.062, 0.050, SKIN, 0.86 - row * 0.03, True, stitch=False)
        p.poly([V(sx * 0.07, 1.43, -0.01), V(sx * 0.23, 1.35, -0.02), V(sx * 0.10, 1.32, 0.14)], SKIN, 0.8, V(sx * 0.4, 0.6, 0.7))
        p.poly([V(sx * 0.07, 1.43, -0.01), V(sx * 0.23, 1.35, -0.02), V(sx * 0.10, 1.32, -0.14)], SKIN, 0.7, V(sx * 0.4, 0.6, -0.7))
    p.hull = BVHTree.FromPolygons([v for t in p.t for v in t[0]], [(i * 3, i * 3 + 1, i * 3 + 2) for i in range(len(p.t))])
    for t in p.t:                                                     # woad down one side
        m = sum(t[0], V(0, 0, 0)) / 3
        if t[1] == SKIN and m.x + (m.y - 1.1) * 0.35 < -0.07:
            t[1], t[2] = CLOTH, [0.9] * 3

    def stripe(a, b, w, slot, grey, front=True):
        for i in range(6):
            q = lambda t: p.on(a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t, front, 0.012)
            side = V(-(b[1] - a[1]), b[0] - a[0], 0).normalized() * w * math.sin(math.pi * (i + 0.7) / 7)
            u, v = i / 6, (i + 1) / 6
            p.poly([q(u) - side, q(v) - side, q(v) + side, q(u) + side], slot, grey, V(0, 0, 1 if front else -1))

    for k in (0, 1, 2):                                               # three claws dragged across the ribs
        stripe((0.17 - k * 0.012, 1.25 - k * 0.07), (0.01, 1.08 - k * 0.07), 0.017, DARK, 0.9)
    stripe((-0.17, 1.31), (0.15, 0.90), 0.030, LEATHER, 0.75)          # a broad baldric
    stripe((-0.16, 1.28), (0.16, 0.94), 0.030, LEATHER, 0.65, False)
    stripe((0.0, 1.30), (0.0, 0.92), 0.012, DARK, 0.8, False)
    for sx in (-1, 1):
        stripe((sx * 0.03, 1.22), (sx * 0.17, 1.30), 0.020, DARK, 0.85, False)
    return p

def bare_arm(name, band_at, thick):
    """A heavy arm: thickened about its own length, painted bands and a ring."""
    p = Part(name)
    ys = [v.y for t in p.t for v in t[0]]
    lo, hi = min(ys), max(ys)
    cx = sum(v.x for t in p.t for v in t[0]) / (len(p.t) * 3)
    cz = sum(v.z for t in p.t for v in t[0]) / (len(p.t) * 3)
    for t in p.t:
        t[1], t[2] = SKIN, [0.95] * 3
    reshape(p, lambda v: V(cx + (v.x - cx) * thick, v.y, cz + (v.z - cz) * thick))
    for t in p.t:
        at = (sum(v.y for v in t[0]) / 3 - lo) / (hi - lo)
        if abs(at - band_at) < 0.06:
            t[1], t[2] = BRASS, [0.8] * 3
        elif abs(at - band_at - 0.18) < 0.05 or abs(at - band_at + 0.18) < 0.05:
            t[1], t[2] = CLOTH, [0.9] * 3
    return p

def uarm_bare():
    return bare_arm("uarm_cloth", 0.55, 1.5)

def farm_bare():
    p = bare_arm("farm_cloth", 0.7, 1.35)
    for t in p.t:
        if t[1] == BRASS:
            t[1], t[2] = LEATHER, [0.85] * 3                          # a wrist guard of hide
    return p

def belt_trophy():
    """A broad belt hung with skulls, teeth and pelts."""
    p = Part("belt_leather")
    for x in (-0.11, 0.105):
        skull(p, V(x, 0.78, 0.235), 0.045)
    for x in (-0.05, -0.02, 0.01, 0.045):
        horn(p, [V(x, 0.815, 0.215), V(x + 0.006, 0.75, 0.225)], [0.014, 0.002], 0, 1.0, 4)
    for sx in (-1, 1):
        p.sheet([V(sx * 0.17, 0.83, 0.13), V(sx * 0.24, 0.82, -0.02), V(sx * 0.31, 0.56, 0.0), V(sx * 0.27, 0.62, 0.07), V(sx * 0.24, 0.55, 0.15)], HAIR, 0.55, V(sx, 0, 0.3))
    return p


def skirt_pelt():
    """A kilt of hide with a fur edge."""
    p = Part("skirt_tunic")
    for t in p.t:
        t[1], t[2] = LEATHER, [g * 0.8 for g in t[2]]
    p.rust(10, 0.1, 12, 0.9)
    p.hem(0.52, 0.285, 0.232, 0.04, 0.11, 16, 12, 0.9, skip=0)
    return p


def shld_bear_mantle():
    """A bear's hide over the shoulders, its head riding the left one."""
    p = Part("shld_fur_mantle")
    for t in p.t:
        t[1] = 12
    c = V(-0.27, 1.40, 0.07)
    horn(p, [c + V(0.02, 0.0, -0.09), c, c + V(-0.01, -0.025, 0.09), c + V(-0.01, -0.05, 0.15)], [0.085, 0.092, 0.05, 0.026], 12, 0.95, 7)
    for sx in (-1, 1):
        horn(p, [c + V(sx * 0.055, 0.06, -0.02), c + V(sx * 0.08, 0.13, -0.03)], [0.032, 0.008], 11, 0.9)
        e = c + V(sx * 0.036, 0.035, 0.072)
        p.poly([e + V(-0.012, 0, 0), e + V(0, -0.011, 0), e + V(0.012, 0, 0), e + V(0, 0.011, 0)], DARK, 0.2, V(0, 0, 1))
        horn(p, [c + V(sx * 0.022, -0.055, 0.14), c + V(sx * 0.024, -0.11, 0.145)], [0.012, 0.001], 0, 1.0, 4)
    horn(p, [c + V(-0.01, -0.045, 0.158), c + V(-0.01, -0.045, 0.172)], [0.018, 0.008], DARK, 0.6)
    for x, y in ((0.14, 1.12), (-0.20, 1.10)):                        # paws knotted on the breast
        for i in (-1, 0, 1):
            horn(p, [V(x + i * 0.02, y, 0.215), V(x + i * 0.026, y - 0.05, 0.22)], [0.009, 0.001], 0, 0.95, 4)
    return p


def tufts(p, at, away, n, length, width, slot, grey=0.9, jitter=0.05):
    """A ragged mass of locks starting round a point and flung one way."""
    for i in range(n):
        o = at + V(rng.uniform(-1, 1), rng.uniform(-1, 1), rng.uniform(-1, 1)) * jitter
        d = (away + V(rng.uniform(-1, 1), rng.uniform(-1, 1), rng.uniform(-1, 1)) * 0.45).normalized() * length * rng.uniform(0.6, 1.2)
        horn(p, [o, o + d * 0.55 + V(0, -length * 0.1, 0), o + d + V(0, -length * 0.35, 0)], [width, width * 0.7, 0.002], slot, grey * rng.uniform(0.8, 1.1), 3)


def shld_pelt():
    """A shaggy wolf hide slung over one shoulder and down the back."""
    p = Part()
    for i in range(5):
        a = i / 4
        c = V(0.30 - 0.10 * a, 1.37 + 0.03 * math.sin(a * 3), 0.10 - 0.22 * a)
        tufts(p, c, V(0.8, 0.3, 0), 6, 0.13, 0.045, 12 if i % 2 else 11, 1.0, 0.045)
        tufts(p, V(0.14 - 0.30 * a, 1.35, -0.17), V(0, -0.7, -0.6), 5, 0.20, 0.05, 11 if i % 2 else 12, 0.95, 0.05)
    p.slab([V(0.20, 1.39, -0.17), V(-0.19, 1.34, -0.17), V(-0.14, 1.03, -0.18), V(0.02, 0.96, -0.19), V(0.17, 1.05, -0.18)], 0.025, 12, 0.85, V(0, 0, -1))
    return p


def beard(p, braids=True):
    tufts(p, V(0, -0.095, 0.12), V(0, -1, 0.35), 14, 0.13, 0.034, HAIR, 1.0, 0.035)
    for sx in (-1, 1):
        tufts(p, V(sx * 0.09, -0.06, 0.07), V(sx * 0.3, -1, 0.2), 5, 0.10, 0.03, HAIR, 0.9, 0.02)
        horn(p, [V(sx * 0.01, -0.052, 0.162), V(sx * 0.07, -0.07, 0.165), V(sx * 0.095, -0.15, 0.15)], [0.022, 0.018, 0.003], HAIR, 1.05, 4)
        if braids:
            horn(p, [V(sx * 0.035, -0.15, 0.15), V(sx * 0.05, -0.25, 0.17), V(sx * 0.052, -0.33, 0.18)], [0.028, 0.019, 0.004], HAIR, 0.95, 5)
            horn(p, [V(sx * 0.048, -0.235, 0.169), V(sx * 0.05, -0.26, 0.172)], [0.027, 0.027], BRASS, 0.8, 5)


def helm_mane():
    """No helm at all: a wild mane flung back, and a braided beard."""
    p = Part()
    for i in range(16):
        a = -2.4 + 4.8 * i / 15                                        # round the back from ear to ear
        c = V(math.sin(a) * 0.13, 0.12 - 0.02 * abs(a), -math.cos(a) * 0.11)
        tufts(p, c, V(math.sin(a), 0.1, -math.cos(a) - 0.2), 3, 0.19, 0.042, HAIR, 1.0, 0.025)
    for i in range(14):                                                # a crest of it swept up and back
        z = 0.12 - 0.017 * i
        tufts(p, V(0, 0.17 - 0.02 * ease(0.0, 0.12, abs(z)), z), V(0, 0.8, -0.6), 2, 0.14, 0.038, HAIR, 1.05, 0.03)
    beard(p)
    return p


def cap(p):
    """A rough iron skull-cap bound in hide, with a nose guard: nothing a knight would wear."""
    rings = [(0.050, 0.178), (0.105, 0.172), (0.165, 0.140), (0.215, 0.080), (0.232, 0.0)]
    n = 10
    at = lambda i, y, r: V(math.sin(i * math.tau / n) * r, y, math.cos(i * math.tau / n) * r * 1.06 - 0.008)
    for (y0, r0), (y1, r1) in zip(rings, rings[1:]):
        for i in range(n):
            q = [at(i, y0, r0), at(i + 1, y0, r0), at(i + 1, y1, r1), at(i, y1, r1)]
            p.poly(q, STEEL, 0.36 + 0.16 * ((i * 3) % 4) / 4, sum(q, V(0, 0, 0)) / 4 - V(0, 0.05, 0))
    for i in range(n):
        q = [at(i, 0.035, 0.188), at(i + 1, 0.035, 0.188), at(i + 1, 0.085, 0.184), at(i, 0.085, 0.184)]
        p.poly(q, LEATHER, 0.8, sum(q, V(0, 0, 0)) / 4)
    p.slab([V(-0.022, 0.06, 0.19), V(0.022, 0.06, 0.19), V(0.012, -0.045, 0.19), V(-0.012, -0.045, 0.19)], 0.014, STEEL, 0.42)
    for sx in (-1, 1):                                                 # hide cheek flaps
        p.sheet([V(sx * 0.18, 0.05, 0.03), V(sx * 0.175, 0.04, -0.10), V(sx * 0.14, -0.09, -0.05), V(sx * 0.155, -0.12, 0.05)], LEATHER, 0.7, V(sx, 0, 0))


def helm_boar():
    """The cap with a boar's tusks swept up from the cheeks and a bristle crest."""
    p = Part()
    cap(p)
    for sx in (-1, 1):
        horn(p, [V(sx * 0.16, -0.06, 0.08), V(sx * 0.28, -0.09, 0.17), V(sx * 0.36, 0.02, 0.21), V(sx * 0.33, 0.17, 0.21)], [0.055, 0.046, 0.028, 0.003], 0, 1.0, 6)
    for i in range(11):
        z = 0.16 - 0.034 * i
        y = 0.232 * math.sqrt(max(0.05, 1 - (z / 0.2) ** 2))
        horn(p, [V(0, y - 0.02, z), V(0, y + 0.08, z - 0.035), V(0, y + 0.13, z - 0.09)], [0.026, 0.017, 0.002], 12, 0.9, 4)
    beard(p, braids=False)
    return p


def helm_antler():
    """The cap crowned with a stag's antlers, pale and wide."""
    p = Part()
    cap(p)
    for sx in (-1, 1):
        beam = [V(sx * 0.13, 0.15, 0.0), V(sx * 0.27, 0.27, -0.02), V(sx * 0.35, 0.44, -0.01), V(sx * 0.31, 0.62, 0.05)]
        horn(p, beam, [0.048, 0.040, 0.029, 0.004], 0, 0.95, 6)
        horn(p, [beam[1], V(sx * 0.42, 0.33, 0.08), V(sx * 0.46, 0.47, 0.12)], [0.032, 0.021, 0.003], 0, 0.9)
        horn(p, [beam[2], V(sx * 0.49, 0.50, -0.04), V(sx * 0.52, 0.62, -0.02)], [0.026, 0.017, 0.003], 0, 0.9)
        horn(p, [V(sx * 0.15, 0.17, 0.05), V(sx * 0.20, 0.24, 0.21)], [0.028, 0.003], 0, 0.9)
    beard(p)
    return p

def shield_war_round():
    """A great round shield: painted quarters, an iron rim and a spiked boss."""
    p = Part()
    n, r = 20, 0.36
    z = lambda rr: 0.07 - 0.06 * (rr / r) ** 2
    at = lambda i, rr, up=0.0: V(math.cos(i * math.tau / n) * rr, math.sin(i * math.tau / n) * rr, z(rr) + up)
    for i in range(n):
        slot = TRIM if (i * 4 // n) % 2 == 0 else WOOD
        for a, b in ((0.0, 0.17), (0.17, r - 0.035)):
            pts = [at(i, a), at(i, b), at(i + 1, b), at(i + 1, a)] if a else [at(i, 0), at(i, b), at(i + 1, b)]
            p.poly(pts, slot, 0.95 if i % 2 else 0.82, V(0, 0, 1))
        p.poly([at(i, r - 0.035, 0.012), at(i, r, 0.01), at(i + 1, r, 0.01), at(i + 1, r - 0.035, 0.012)], STEEL, 0.75, V(0, 0, 1))
        p.poly([at(i, r, -0.02), at(0, 0, -0.1), at(i + 1, r, -0.02)], WOOD, 0.55, V(0, 0, -1))
        p.tri(at(i, 0.09, 0.012), at(i + 1, 0.09, 0.012), V(0, 0, 0.125), STEEL, 0.95 if i % 2 else 0.7, V(0, 0, 1))
    horn(p, [V(0, 0, 0.12), V(0, 0, 0.20)], [0.028, 0.002], STEEL, 0.9, 6)
    return p


# ---------- Qadir: the Collegium's glass and brass ----------
# Dark and ivory with brass at the edges; glass is smoked and used sparingly; the side's colour only as sash and hem.

GLASS, SMOKE, NIGHT, IVORY = (0.52, 0.80, 0.82), (0.17, 0.33, 0.40), (0.17, 0.18, 0.31), (0.91, 0.86, 0.72)


def disc(p, c, r, slot, grey, out, bulge=0.012, n=10, rim=None):
    """A lens, mirror or boss: facets of two tones round a raised middle, with an optional rim."""
    a = out.orthogonal().normalized()
    b = out.cross(a).normalized()
    at = lambda i, k=1.0: c + (a * math.cos(i * math.tau / n) + b * math.sin(i * math.tau / n)) * r * k
    for i in range(n):
        p.tri(at(i), at(i + 1), c + out * bulge, slot, shade(grey, 1.12 if i % 3 == 0 else 0.92 if i % 3 == 1 else 0.78), out)
        if rim:
            p.poly([at(i) + out * 0.004, at(i, 1.22), at(i + 1, 1.22), at(i + 1) + out * 0.004], rim, 0.85, out)


def band(p, y0, y1, rx0, rz0, rx1, rz1, slot, grey, n=14, z=0.0):
    """A ring of facets between two ellipses."""
    for i in range(n):
        a0, a1 = i * math.tau / n, (i + 1) * math.tau / n
        q = [V(math.sin(a0) * rx0, y0, math.cos(a0) * rz0 + z), V(math.sin(a1) * rx0, y0, math.cos(a1) * rz0 + z),
             V(math.sin(a1) * rx1, y1, math.cos(a1) * rz1 + z), V(math.sin(a0) * rx1, y1, math.cos(a0) * rz1 + z)]
        p.poly(q, slot, shade(grey, 1.0 if i % 2 else 0.88), sum(q, V(0, 0, 0)) / 4 - V(0, (y0 + y1) / 2, z))


def long_skirt(p, colour, edge):
    """A coat skirt to the shin, split down the front, edged and lined."""
    rows = [(0.84, 0.195, 0.150), (0.64, 0.245, 0.195), (0.46, 0.290, 0.235), (0.30, 0.325, 0.265)]
    n = 16
    at = lambda i, y, rx, rz: V(math.sin(i * math.tau / n) * rx, y, math.cos(i * math.tau / n) * rz)
    for r, ((y0, ax, az), (y1, bx, bz)) in enumerate(zip(rows, rows[1:])):
        for i in range(n):
            q = [at(i, y0, ax, az), at(i + 1, y0, ax, az), at(i + 1, y1, bx, bz), at(i, y1, bx, bz)]
            out = sum(q, V(0, 0, 0)) / 4 - V(0, (y0 + y1) / 2, 0)
            if i in (0, n - 1) and r > 0:                                # the split shows the under-robe
                p.sheet([v * 0.985 for v in q], 0, shade(IVORY, 0.8), out)
            else:
                p.sheet(q, 0, shade(colour, 1.1 if i % 2 else 0.88), out)
    band(p, 0.30, 0.355, 0.330, 0.270, 0.322, 0.261, edge[0], edge[1], n)


def sash(p, y=0.88):
    band(p, y - 0.045, y + 0.035, 0.212, 0.168, 0.205, 0.160, CLOTH, 1.0)
    for dx, low in ((0.05, 0.52), (0.10, 0.60)):
        p.sheet([V(dx - 0.028, y - 0.04, 0.19), V(dx + 0.028, y - 0.04, 0.19), V(dx + 0.034, low, 0.27), V(dx - 0.022, low, 0.27)], CLOTH, 0.9)


def chest_glass_lamellar():
    """Smoked glass scales in rows, each row lipped with brass, an ivory collar and a lens on the breast."""
    p = Part("chest_lamellar")
    for t in p.t:
        m = sum(t[0], V(0, 0, 0)) / 3
        t[1], t[2] = 0, [shade(SMOKE, 1.2 if m.y > 1.15 else 1.0 if m.y > 0.98 else 0.84)] * 3
    for y in (0.99, 1.09):                                            # clean brass lips between the rows
        for front in (True, False):
            for k in range(8):
                a, b = p.on(-0.16 + k * 0.04, y, front, 0.008), p.on(-0.12 + k * 0.04, y, front, 0.008)
                p.poly([a + V(0, -0.011, 0), b + V(0, -0.011, 0), b + V(0, 0.011, 0), a + V(0, 0.011, 0)], BRASS, 0.85, V(0, 0, 1 if front else -1))
    band(p, 1.33, 1.40, 0.15, 0.135, 0.115, 0.105, 0, IVORY)
    disc(p, p.on(0, 1.20, True, 0.014), 0.058, 0, GLASS, V(0, 0, 1), 0.032, 10, rim=BRASS)
    return p


def shld_glass():
    p = Part("shld_lamellar")
    for t in p.t:
        m = sum(t[0], V(0, 0, 0)) / 3
        t[1], t[2] = 0, [shade(SMOKE, 1.4 if m.y > 1.27 else 1.05)] * 3
    return p


def skirt_glass():
    p = Part()
    long_skirt(p, NIGHT, (BRASS, 0.9))
    sash(p)
    return p


def skirt_scholar():
    p = Part()
    long_skirt(p, NIGHT, (CLOTH, 0.95))
    return p


def pot(p, c, r=0.048):
    horn(p, [c + V(0, -r, 0), c, c + V(0, r * 0.8, 0), c + V(0, r * 1.4, 0)], [r * 0.55, r, r * 0.35, r * 0.4], LEATHER, 1.2, 6)
    horn(p, [c + V(0, r * 1.4, 0), c + V(0.008, r * 2.1, 0)], [r * 0.28, 0.002], BRASS, 1.0, 4)


def chest_fire_coat():
    """A night-blue coat, an ivory scarf at the throat and a bandolier hung with clay fire pots."""
    p = Part("chest_tunic")
    p.dye(NIGHT, CLOTH, CLOTHDARK)
    band(p, 1.31, 1.41, 0.17, 0.15, 0.11, 0.10, 0, IVORY)
    p.sheet([p.on(-0.07, 1.31, True, 0.02), p.on(0.07, 1.31, True, 0.02), p.on(0.0, 1.14, True, 0.025)], 0, IVORY)
    for i in range(8):
        t0, t1 = i / 8, (i + 1) / 8
        q = lambda t, front: p.on(-0.17 + 0.32 * t, 1.30 - 0.40 * t, front, 0.02)
        for front in (True, False):
            p.sheet([q(t0, front) + V(0, 0.028, 0), q(t1, front) + V(0, 0.028, 0), q(t1, front) - V(0, 0.028, 0), q(t0, front) - V(0, 0.028, 0)], LEATHER, 0.7, V(0, 0, 1 if front else -1))
    for t in (0.22, 0.50, 0.78):
        at = p.on(-0.17 + 0.32 * t, 1.30 - 0.40 * t, True, 0.062)
        pot(p, at, 0.044)
    for y in (1.0, 1.08):
        disc(p, p.on(0.11, y, True, 0.014), 0.018, BRASS, 0.9, V(0, 0, 1), 0.008, 6)
    sash(p)
    return p


def chest_siphon_coat():
    """The fire coat with a brass tank on the back, its hose over the shoulder and a long nozzle at the hip."""
    p = chest_fire_coat()
    c = V(0, 0, -0.285)
    horn(p, [c + V(0, 0.86, 0), c + V(0, 0.93, 0), c + V(0, 1.34, 0), c + V(0, 1.43, 0)], [0.05, 0.135, 0.135, 0.04], BRASS, 0.9, 10)
    for y in (1.00, 1.24):
        horn(p, [c + V(0, y, 0), c + V(0, y + 0.035, 0)], [0.146, 0.146], DARK, 0.9, 10)
    disc(p, c + V(0, 1.13, -0.14), 0.05, 0, GLASS, V(0, 0, -1), 0.02, 8, rim=BRASS)
    horn(p, [c + V(0.02, 1.43, 0), V(0.15, 1.52, -0.18), V(0.23, 1.43, 0.02), V(0.23, 1.12, 0.18), V(0.17, 0.97, 0.25)], [0.030] * 5, DARK, 0.9, 6)
    horn(p, [V(0.20, 0.99, 0.24), V(-0.02, 0.93, 0.31), V(-0.24, 0.89, 0.36)], [0.040, 0.030, 0.026], BRASS, 1.0, 8)
    horn(p, [V(-0.24, 0.89, 0.36), V(-0.30, 0.88, 0.37)], [0.044, 0.050], BRASS, 0.8, 8)
    return p


def uarm_scholar():
    p = Part("uarm_cloth")
    p.dye(NIGHT, CLOTH, CLOTHDARK)
    return p


def farm_scholar():
    """A night sleeve closed in a brass vambrace."""
    p = Part("farm_cloth")
    p.dye(NIGHT, CLOTH, CLOTHDARK)
    ys = [v.y for t in p.t for v in t[0]]
    lo, hi = min(ys), max(ys)
    for t in p.t:
        at = (sum(v.y for v in t[0]) / 3 - lo) / (hi - lo)
        if 0.45 < at < 0.85 and t[1] != SKIN:
            t[1], t[2] = BRASS, [0.75] * 3
    return p


def dome(p, rings, slot, grey, n=12):
    at = lambda i, y, r: V(math.sin(i * math.tau / n) * r, y, math.cos(i * math.tau / n) * r * 1.06 - 0.008)
    for (y0, r0), (y1, r1) in zip(rings, rings[1:]):
        for i in range(n):
            q = [at(i, y0, r0), at(i + 1, y0, r0), at(i + 1, y1, r1), at(i, y1, r1)]
            p.poly(q, slot, shade(grey, 0.82 + 0.3 * ((i * 3) % 4) / 4), sum(q, V(0, 0, 0)) / 4 - V(0, 0.05, 0))


def goggles(p):
    for sx in (-1, 1):
        disc(p, V(sx * 0.055, 0.015, 0.180), 0.030, 0, GLASS, V(sx * 0.2, 0, 1).normalized(), 0.014, 8, rim=BRASS)


def helm_lens():
    """A tall onion-pointed helm of steel banded in brass, mail falling to the shoulders, small lenses."""
    p = Part()
    dome(p, [(0.05, 0.188), (0.12, 0.196), (0.20, 0.160), (0.27, 0.080), (0.34, 0.030), (0.44, 0.006)], STEEL, 1.0)
    band(p, 0.045, 0.095, 0.196, 0.208, 0.196, 0.208, BRASS, 0.9, 12, -0.008)
    disc(p, V(0, 0.15, 0.198), 0.028, 0, GLASS, V(0, 0.2, 1).normalized(), 0.012, 8, rim=BRASS)
    for i in range(14):
        a0, a1 = i * math.tau / 14, (i + 1) * math.tau / 14
        am = (a0 + a1) / 2
        if abs(math.atan2(math.sin(am), math.cos(am))) < 0.8:
            continue
        at = lambda a, y, r: V(math.sin(a) * r, y, math.cos(a) * r - 0.008)
        p.sheet([at(a0, 0.05, 0.19), at(a1, 0.05, 0.19), at(a1, -0.21, 0.23), at(a0, -0.21, 0.23)], MAIL, 0.95 if i % 2 else 0.75, at(am, 0, 1))
    goggles(p)
    return p


def helm_turban():
    """An ivory turban wound in leaning rolls round a cap in the side's colour, its tail down the back."""
    p = Part()
    wraps = [(0.055, 0.205, 0.0, 0.020), (0.105, 0.225, 0.55, -0.025), (0.155, 0.205, 2.2, 0.025), (0.200, 0.160, 3.9, -0.018)]
    for y, r, phase, tilt in wraps:
        n = 14
        pts = lambda i, dy, k: V(math.sin(i * math.tau / n) * r * k, y + dy + tilt * math.sin(i * math.tau / n + phase), math.cos(i * math.tau / n) * r * k * 1.04 - 0.01)
        for i in range(n):
            for (dy0, k0), (dy1, k1), tone in (((-0.035, 0.86), (0.0, 1.06), 0.86), ((0.0, 1.06), (0.04, 0.84), 1.06)):
                q = [pts(i, dy0, k0), pts(i + 1, dy0, k0), pts(i + 1, dy1, k1), pts(i, dy1, k1)]
                p.poly(q, 0, shade(IVORY, tone), sum(q, V(0, 0, 0)) / 4 - V(0, y, 0))
    dome(p, [(0.215, 0.135), (0.265, 0.085), (0.29, 0.01)], CLOTH, 1.0)
    p.sheet([V(-0.10, 0.05, -0.19), V(0.03, 0.05, -0.21), V(0.0, -0.28, -0.24), V(-0.12, -0.24, -0.22)], 0, shade(IVORY, 0.92), V(0, 0, -1))
    return p


def helm_glass_visor():
    """The turban with a brass pin and goggles."""
    p = helm_turban()
    disc(p, V(0, 0.13, 0.232), 0.030, 0, GLASS, V(0, 0, 1), 0.016, 8, rim=BRASS)
    p.sheet([V(0, 0.15, 0.215), V(-0.022, 0.25, 0.19), V(0.0, 0.34, 0.16), V(0.018, 0.25, 0.19)], BRASS, 1.0)
    goggles(p)
    return p


def shield_mirror():
    """A polished silver round that throws the sun into a man's eyes."""
    p = Part()
    n, r = 18, 0.31
    at = lambda i, k, z: V(math.cos(i * math.tau / n) * r * k, math.sin(i * math.tau / n) * r * k, z)
    for i in range(n):
        tone = (0.97, 0.99, 1.0) if i % 6 < 2 else (0.74, 0.80, 0.86) if i % 6 < 4 else (0.56, 0.64, 0.74)
        p.tri(V(0, 0, 0.085), at(i, 0.55, 0.062), at(i + 1, 0.55, 0.062), 0, tone, V(0, 0, 1))
        p.poly([at(i, 0.55, 0.062), at(i, 0.88, 0.028), at(i + 1, 0.88, 0.028), at(i + 1, 0.55, 0.062)], 0, shade(tone, 0.9), V(0, 0, 1))
        p.poly([at(i, 0.88, 0.036), at(i, 1.0, 0.012), at(i + 1, 1.0, 0.012), at(i + 1, 0.88, 0.036)], BRASS, 0.9 if i % 2 else 0.7, V(0, 0, 1))
        p.poly([at(i, 1.0, 0.0), V(0, 0, -0.03), at(i + 1, 1.0, 0.0)], LEATHER, 0.6, V(0, 0, -1))
    disc(p, V(0, 0, 0.09), 0.055, 0, GLASS, V(0, 0, 1), 0.03, 8, rim=BRASS)
    return p


# ---------- Brevon, Vespra, Naryn, Brinemere, Tarn ----------

WHITE, GOLD, SILVER, FELT, CORK = (0.90, 0.87, 0.78), (0.93, 0.72, 0.24), (0.80, 0.84, 0.90), (0.42, 0.33, 0.24), (0.72, 0.55, 0.32)


def draped(p, rows, slot_of, front=True, lift=0.022, cols=4, hang=0.285):
    """A cloth panel hung down the body: rows of (height, left, right); slot_of(row, col) -> (slot, grey)."""
    pts = []
    for y, a, b in rows:
        line = [a + (b - a) * i / cols for i in range(cols + 1)]
        pts.append([p.on(x, y, front, lift) if y > 0.84 else V(x, y, hang if front else -hang + 0.015) for x in line])
    out = V(0, 0, 1 if front else -1)
    for r in range(len(rows) - 1):
        for c in range(cols):
            slot, grey = slot_of(r, c)
            p.sheet([pts[r][c], pts[r][c + 1], pts[r + 1][c + 1], pts[r + 1][c]], slot, grey, out)


SURCOAT_ROWS = [(1.32, -0.13, 0.13), (1.18, -0.14, 0.14), (1.02, -0.125, 0.125), (0.88, -0.14, 0.14), (0.72, -0.16, 0.16), (0.56, -0.17, 0.17)]


def chest_quartered_surcoat():
    """Mail under a surcoat quartered in the side's colour and white, with flat boards on the shoulders."""
    p = Part("chest_mail")
    for front in (True, False):
        draped(p, SURCOAT_ROWS, lambda r, c: (CLOTH, 1.0) if (r < 3) == (c < 2) else (0, WHITE), front)
    for sx in (-1, 1):
        q = [V(sx * 0.19, 1.34, -0.075), V(sx * 0.19, 1.34, 0.075), V(sx * 0.245, 1.55, 0.065), V(sx * 0.245, 1.55, -0.065)]
        p.slab(q, 0.016, CLOTH, 1.0, V(sx, -0.25, 0).normalized())
        m = sum(q, V(0, 0, 0)) / 4 + V(sx * 0.02, 0, 0)
        disc(p, m, 0.036, 0, GOLD, V(sx, -0.25, 0).normalized(), 0.012, 6)
    return p


def fleur(p, base, h, colour):
    """A lily in flat gold: a tall middle leaf and two curled side leaves over a band."""
    for sx in (-1, 0, 1):
        tip = base + V(sx * h * 0.62, h * (1.0 if sx == 0 else 0.68), 0)
        belly = base + V(sx * h * 0.20, h * (0.55 if sx == 0 else 0.62), 0)
        w = V(h * 0.15, 0, 0)
        p.sheet([base, belly - w, tip, belly + w], 0, colour)
    p.sheet([base + V(-h * 0.35, 0.0, 0.004), base + V(h * 0.35, 0.0, 0.004), base + V(h * 0.35, h * 0.14, 0.004), base + V(-h * 0.35, h * 0.14, 0.004)], 0, shade(colour, 0.85))


def helm_lily_great():
    p = Part("helm_greathelm")
    top = max(v.y for t in p.t for v in t[0])
    fleur(p, V(0, top - 0.015, 0.0), 0.21, GOLD)
    return p


def shield_notched():
    """A tall heater with a notch for the lance, quartered, a lily on it."""
    p = Part()
    rim = [(-0.24, 0.30), (0.07, 0.30), (0.10, 0.20), (0.17, 0.20), (0.24, 0.27), (0.24, 0.02), (0.17, -0.22), (0.0, -0.42), (-0.17, -0.22), (-0.24, 0.02)]
    mid = V(0, 0.0, 0.085)
    for i in range(len(rim)):
        (x0, y0), (x1, y1) = rim[i], rim[(i + 1) % len(rim)]
        a, b = V(x0, y0, 0.03), V(x1, y1, 0.03)
        mx, my = (x0 + x1) / 2, (y0 + y1) / 2
        quarter = (mx < 0) == (my > -0.02)
        p.tri(a, b, mid, CLOTH if quarter else 0, 1.0 if quarter else WHITE, V(0, 0, 1))
        p.poly([a, a * 1.08, b * 1.08, b], STEEL, 0.8, V(0, 0, 1))
        p.tri(b, a, V(0, 0, -0.02), WOOD, 0.6, V(0, 0, -1))
    fleur(p, V(0, -0.12, 0.092), 0.22, GOLD)
    return p


def chest_half_plate():
    """A bright breastplate over a doublet, with great slashed puffs at the shoulders."""
    p = Part("chest_plate")
    for sx in (-1, 1):
        c = V(sx * 0.255, 1.30, 0.0)
        for i in range(8):
            a0, a1 = i * math.tau / 8, (i + 1) * math.tau / 8
            at = lambda a, y, r: c + V(math.cos(a) * r * 0.9, y, math.sin(a) * r)
            slot, grey = (CLOTH, 1.0) if i % 2 else (0, WHITE)
            for (y0, r0), (y1, r1) in (((0.09, 0.045), (0.03, 0.108)), ((0.03, 0.108), (-0.06, 0.098)), ((-0.06, 0.098), (-0.11, 0.055))):
                q = [at(a0, y0, r0), at(a1, y0, r0), at(a1, y1, r1), at(a0, y1, r1)]
                p.poly(q, slot, grey, sum(q, V(0, 0, 0)) / 4 - c)
    disc(p, p.on(0, 1.19, True, 0.012), 0.045, BRASS, 0.85, V(0, 0, 1), 0.02, 8)
    return p


def helm_burgonet():
    """An open helm with a peak, cheek plates and a tall comb."""
    p = Part()
    dome(p, [(0.05, 0.188), (0.12, 0.178), (0.19, 0.13), (0.235, 0.06), (0.245, 0.0)], STEEL, 0.9)
    comb = [(0.17, 0.12), (0.12, 0.23), (0.03, 0.31), (-0.08, 0.31), (-0.17, 0.23), (-0.21, 0.10)]
    for (z0, y0), (z1, y1) in zip(comb, comb[1:]):
        p.sheet([V(0, y0 - 0.09, z0 * 0.8), V(0, y1 - 0.09, z1 * 0.8), V(0, y1, z1), V(0, y0, z0)], STEEL, 1.05, V(1, 0, 0))
    p.slab([V(-0.17, 0.055, 0.12), V(0.17, 0.055, 0.12), V(0.09, 0.045, 0.275), V(-0.09, 0.045, 0.275)], 0.014, STEEL, 0.8, V(0, 1, -0.1).normalized())
    for sx in (-1, 1):
        p.slab([V(sx * 0.18, 0.05, 0.08), V(sx * 0.18, 0.05, -0.03), V(sx * 0.15, -0.13, 0.04), V(sx * 0.13, -0.12, 0.13)], 0.012, STEEL, 0.75, V(sx, 0, 0.2).normalized())
        disc(p, V(sx * 0.19, 0.04, 0.03), 0.022, BRASS, 0.9, V(sx, 0, 0), 0.01, 6)
    for i in range(3):
        horn(p, [V(0.02 * i, 0.25, -0.12), V(0.02 * i, 0.40, -0.19), V(0.02 * i, 0.38, -0.31)], [0.02, 0.045, 0.004], CLOTH if i != 1 else 0, 1.0, 5)
    return p


def helm_feather_cap():
    """A flat slashed cap with a sweep of feathers: the sergeant's pride."""
    p = Part()
    n = 10
    at = lambda i, y, r: V(math.sin(i * math.tau / n) * r + 0.025, y, math.cos(i * math.tau / n) * r)
    for i in range(n):
        for (y0, r0), (y1, r1) in (((0.075, 0.17), (0.13, 0.27)), ((0.13, 0.27), (0.20, 0.17)), ((0.20, 0.17), (0.215, 0.01))):
            q = [at(i, y0, r0), at(i + 1, y0, r0), at(i + 1, y1, r1), at(i, y1, r1)]
            p.poly(q, CLOTH if i % 2 or r1 < 0.2 else 0, 1.0 if i % 2 or r1 < 0.2 else WHITE, sum(q, V(0, 0, 0)) / 4 - V(0, 0.1, 0))
    for k, (dx, colour) in enumerate(((0.0, WHITE), (0.05, GOLD), (-0.05, WHITE))):
        pts = [V(0.18 + dx, 0.14, 0.02), V(0.26 + dx, 0.30, -0.05), V(0.24 + dx, 0.38 - k * 0.04, -0.19), V(0.17 + dx, 0.33, -0.32)]
        for a, b, w0, w1 in zip(pts, pts[1:], (0.01, 0.05, 0.04), (0.05, 0.04, 0.002)):
            p.sheet([a + V(0, w0, 0), b + V(0, w1, 0), b - V(0, w1, 0), a - V(0, w0, 0)], 0, colour, V(1, 0, 0))
    return p


def shield_engraved():
    """A polished round of steel with gilt rings and the side's colour at the heart."""
    p = Part()
    n, r = 18, 0.30
    at = lambda i, k, z: V(math.cos(i * math.tau / n) * r * k, math.sin(i * math.tau / n) * r * k, z)
    rings = [(0.0, 0.10, CLOTH, 1.0), (0.30, 0.085, BRASS, 0.95), (0.38, 0.08, STEEL, 1.05), (0.68, 0.055, BRASS, 0.85), (0.76, 0.048, STEEL, 0.85), (0.94, 0.028, BRASS, 0.9), (1.0, 0.012, None, 0)]
    for (k0, z0, slot, grey), (k1, z1, _, _) in zip(rings, rings[1:]):
        for i in range(n):
            q = [at(i, k0, z0), at(i, k1, z1), at(i + 1, k1, z1), at(i + 1, k0, z0)] if k0 else [at(i, 0, z0), at(i, k1, z1), at(i + 1, k1, z1)]
            p.poly(q, slot, grey * (1.0 if i % 3 else 0.85), V(0, 0, 1))
    for i in range(n):
        p.poly([at(i, 1.0, 0.0), V(0, 0, -0.03), at(i + 1, 1.0, 0.0)], LEATHER, 0.6, V(0, 0, -1))
    horn(p, [V(0, 0, 0.10), V(0, 0, 0.17)], [0.030, 0.003], BRASS, 0.9, 6)
    return p


def helm_wolf_fur():
    """An iron peak in a deep wolf-fur brim, ears pricked, felt down the neck."""
    p = Part()
    dome(p, [(0.07, 0.185), (0.15, 0.15), (0.23, 0.07), (0.30, 0.015)], STEEL, 0.85)
    horn(p, [V(0, 0.29, -0.008), V(0, 0.37, -0.008)], [0.018, 0.003], BRASS, 0.9, 5)
    for i in range(20):
        a = i * math.tau / 20
        c = V(math.sin(a) * 0.19, 0.065, math.cos(a) * 0.20 - 0.008)
        tufts(p, c, V(math.sin(a), -0.05, math.cos(a)), 2, 0.075, 0.034, 12 if i % 3 else 11, 1.0, 0.012)
    for sx in (-1, 1):
        p.sheet([V(sx * 0.07, 0.17, 0.12), V(sx * 0.17, 0.14, 0.06), V(sx * 0.17, 0.30, 0.09)], 11, 1.0, V(0, 0, 1))
        p.sheet([V(sx * 0.19, 0.05, 0.05), V(sx * 0.19, 0.05, -0.12), V(sx * 0.24, -0.20, -0.10), V(sx * 0.20, -0.16, 0.07)], 0, FELT, V(sx, 0, 0))
    p.sheet([V(-0.19, 0.05, -0.12), V(0.19, 0.05, -0.12), V(0.24, -0.21, -0.15), V(-0.24, -0.21, -0.15)], 0, shade(FELT, 0.85), V(0, 0, -1))
    return p


def chest_silk_lamellar():
    """Lamellar over silk, a broad sash, the bow case at one hip and the quiver at the other."""
    p = Part("chest_lamellar")
    for x0, x1, y0, y1 in ((-0.17, 0.0, 0.95, 0.86), (0.0, 0.17, 0.86, 0.95)):
        a, b = p.on(x0, y0, True, 0.02), p.on(x1, y1, True, 0.02)
        p.sheet([a + V(0, 0.045, 0), b + V(0, 0.045, 0), b - V(0, 0.045, 0), a - V(0, 0.045, 0)], CLOTH, 1.0)
    draped(p, [(0.86, -0.05, 0.04), (0.62, -0.075, 0.02), (0.50, -0.08, 0.0)], lambda r, c: (CLOTH, 0.9), True, 0.03, 2)
    case = [V(-0.27, 0.92, -0.02), V(-0.21, 0.94, 0.10), V(-0.31, 0.60, 0.16), V(-0.40, 0.50, 0.04), V(-0.34, 0.62, -0.08)]
    p.slab(case, 0.04, LEATHER, 0.8, V(-1, 0.2, 0).normalized())
    disc(p, V(-0.35, 0.68, 0.045), 0.05, BRASS, 0.85, V(-1, 0.1, 0).normalized(), 0.012, 8)
    horn(p, [V(-0.28, 0.90, 0.05), V(-0.30, 1.02, 0.02), V(-0.33, 1.16, -0.07)], [0.024, 0.018, 0.006], WOOD, 1.1, 5)
    horn(p, [V(0.27, 0.55, -0.04), V(0.27, 0.92, -0.14)], [0.045, 0.072], LEATHER, 0.65, 7)
    for i, (dx, dz) in enumerate(((0, 0), (0.035, -0.02), (-0.03, -0.025), (0.01, -0.045))):
        end = V(0.27 + dx, 1.10, -0.205 + dz)
        horn(p, [V(0.27 + dx * 0.4, 0.88, -0.13), end], [0.008, 0.008], WOOD, 1.2, 4)
        p.sheet([end + V(-0.022, 0.03, 0), end + V(0, 0.075, 0), end + V(0.022, 0.03, 0), end + V(0, -0.02, 0)], 0 if i % 2 else CLOTH, WHITE if i % 2 else 1.0)
    return p


def chest_tug_lamellar():
    """The guard's lamellar with a horsehair standard rising from the back."""
    p = chest_silk_lamellar()
    horn(p, [V(0.07, 1.0, -0.22), V(0.09, 2.05, -0.30)], [0.015, 0.012], WOOD, 1.0, 5)
    top = V(0.09, 2.03, -0.30)
    for i in range(18):
        a = i * math.tau / 18
        o = top + V(math.cos(a) * 0.035, 0, math.sin(a) * 0.035)
        horn(p, [o, o + V(math.cos(a) * 0.07, -0.13, math.sin(a) * 0.07), o + V(math.cos(a) * 0.085, -0.30, math.sin(a) * 0.085)], [0.018, 0.016, 0.002], 12 if i % 3 else CLOTH, 1.0, 3)
    disc(p, V(0.09, 2.06, -0.285), 0.05, BRASS, 0.9, V(0, 0, 1), 0.015, 8)
    horn(p, [V(0.09, 2.08, -0.30), V(0.09, 2.18, -0.31)], [0.022, 0.002], BRASS, 0.9, 5)
    return p


def helm_veil_pot():
    """A broad brimmed pot with a veil of mail hung round the face."""
    p = Part("helm_kettle")
    n = 14
    for i in range(n):
        a0, a1 = i * math.tau / n, (i + 1) * math.tau / n
        am = (a0 + a1) / 2
        if abs(math.atan2(math.sin(am), math.cos(am))) < 0.75:
            continue                                                   # the face is open
        at = lambda a, y, r: V(math.sin(a) * r, y, math.cos(a) * r)
        q = [at(a0, 0.05, 0.19), at(a1, 0.05, 0.19), at(a1, -0.20, 0.215), at(a0, -0.20, 0.215)]
        p.sheet(q, MAIL, 0.95 if i % 2 else 0.8, at(am, 0, 1))
        p.sheet([q[3], q[2], at(am, -0.25, 0.22)], MAIL, 0.8, at(am, 0, 1))
    return p


def chest_boarding_jack():
    """A jack stuffed with cork in great squares, a coil of line over the shoulder and a grapnel at the hip."""
    p = Part("chest_buffcoat")
    for row, y in enumerate((1.22, 1.11, 1.00)):
        for col, x in enumerate((-0.095, 0.0, 0.095)):
            for front in (True, False):
                q = [p.on(x + dx, y + dy, front, 0.016) for dx, dy in ((-0.038, -0.045), (0.038, -0.045), (0.038, 0.045), (-0.038, 0.045))]
                p.slab(q, 0.022, 0, shade(CORK, 1.0 if (row + col) % 2 else 0.82), V(0, 0, 1 if front else -1))
    for loop, (r, z) in enumerate(((0.21, 0.0), (0.225, 0.02), (0.20, -0.02))):
        n = 18
        pts = [V(math.sin(i * math.tau / n) * r * 0.95 + 0.04, 1.13 + math.sin(i * math.tau / n) * r * 0.9, math.cos(i * math.tau / n) * 0.215 + z) for i in range(n + 1)]
        for a, b in zip(pts, pts[1:]):
            w = V(0.014, -0.014, 0)
            p.sheet([a + w, b + w, b - w, a - w], 0, shade((0.78, 0.68, 0.46), 1.0 - loop * 0.13), V(0, 0, 1 if (a.z + b.z) > 0 else -1))
    hub = V(-0.27, 0.74, 0.12)
    horn(p, [hub + V(0, 0.16, 0), hub], [0.014, 0.018], STEEL, 0.9, 5)
    for dx, dz in ((0.09, 0), (-0.09, 0), (0, 0.09)):
        horn(p, [hub, hub + V(dx * 0.7, -0.07, dz * 0.7), hub + V(dx, 0.02, dz)], [0.017, 0.015, 0.002], STEEL, 0.9, 5)
    return p


def shield_ship_pavise():
    """The tall pavise with a cog under sail painted on it."""
    p = Part("shield_pavise")
    face = Part("shield_pavise")
    z = max(v.z for t in face.t for v in t[0]) + 0.006
    flat = lambda pts, slot, grey, dz=0.0: p.poly([V(x, y, z + dz) for x, y in pts], slot, grey, V(0, 0, 1))
    flat([(-0.17, -0.30), (0.17, -0.30), (0.17, 0.30), (-0.17, 0.30)], CLOTH, 0.95)
    flat([(-0.13, -0.06), (0.13, -0.04), (0.09, -0.16), (-0.08, -0.16)], 0, (0.46, 0.28, 0.14), 0.004)
    flat([(-0.012, -0.05), (0.012, -0.05), (0.012, 0.25), (-0.012, 0.25)], 0, (0.46, 0.28, 0.14), 0.006)
    flat([(-0.11, 0.0), (0.11, 0.0), (0.09, 0.18), (-0.09, 0.18)], 0, WHITE, 0.008)
    flat([(0.012, 0.25), (0.11, 0.22), (0.012, 0.19)], 0, GOLD, 0.008)
    for k in range(5):
        x = -0.15 + k * 0.06
        flat([(x, -0.23), (x + 0.03, -0.19), (x + 0.06, -0.23), (x + 0.03, -0.215)], 0, WHITE, 0.004)
    return p


def no_bars(p, keep):
    """The pack's Tarn pieces were made with crosses of steel bars: drop every steel face `keep` refuses."""
    p.t = [t for t in p.t if t[1] != STEEL or keep(t[0])]
    return p


def sun(p, c, r, rays=8):
    for i in range(rays):
        a = i * math.tau / rays
        w = V(-math.sin(a), math.cos(a), 0) * r * 0.2
        base = c + V(math.cos(a), math.sin(a), 0) * r * 0.5
        p.poly([base - w, c + V(math.cos(a), math.sin(a), 0) * r, base + w], 0, GOLD, V(0, 0, 1))
    disc(p, c + V(0, 0, 0.004), r * 0.42, 0, GOLD, V(0, 0, 1), 0.012, 10)


def tarn_kite():
    return no_bars(Part("shield_tarn_kite"), lambda v: False)


def shield_tarn_kite():
    p = tarn_kite()
    z = max(v.z for t in p.t for v in t[0]) + 0.006
    sun(p, V(0, 0.07, z), 0.15)
    return p


def chest_plate_tarn():
    p = no_bars(Part("chest_plate_tarn"), lambda v: not all(q.z > 0.178 and abs(q.x) < 0.095 for q in v))
    sun(p, p.on(0, 1.17, True, 0.016), 0.10)
    return p


def helm_austere_greathelm():
    return no_bars(Part("helm_austere_greathelm"), lambda v: False)


def chest_tarn_habit():
    """The habit's trim cross taken off, a small sun on the breast."""
    p = Part("chest_tarn_habit")
    p.t = [t for t in p.t if t[1] != TRIM]
    c = p.on(0, 1.15, True, 0.018)
    for i in range(8):
        a = (i + 0.5) * math.tau / 8
        side = V(-math.sin(a), math.cos(a), 0) * 0.024
        base = c + V(math.cos(a) * 0.045, math.sin(a) * 0.045, 0)
        p.poly([base - side, c + V(math.cos(a) * 0.085, math.sin(a) * 0.085, 0), base + side], TRIM, 1.0, V(0, 0, 1))
    disc(p, c + V(0, 0, 0.004), 0.058, TRIM, 1.0, V(0, 0, 1), 0.01, 12)
    return p


def helm_sun_slit():
    """A closed helm with a gilt sun on the brow, clear of the eye slit (a sun round the slit read as a cross)."""
    p = Part("helm_greathelm")
    p = no_bars(p, lambda v: True)
    p.t = [t for t in p.t if not (t[1] == BRASS and all(q.z > 0.195 for q in t[0]))]   # the great helm's own brass cross
    z = max(v.z for t in p.t for v in t[0] if abs(v.x) < 0.05 and abs(v.y) < 0.08) + 0.012
    c = V(0, 0.145, z)
    for i in range(12):
        a = (i + 0.5) * math.tau / 12
        side = V(-math.sin(a), math.cos(a), 0) * 0.018
        base = c + V(math.cos(a) * 0.05, math.sin(a) * 0.05, 0)
        p.poly([base - side, c + V(math.cos(a) * 0.095, math.sin(a) * 0.095, 0), base + side], 0, GOLD, V(0, 0, 1))
    disc(p, c, 0.058, 0, GOLD, V(0, 0, 1), 0.012, 12)
    return p


def emblem_star():
    """The Tarn sun as worn on a breast: mostly disc, no point straight up or across."""
    p = Part()
    for i in range(8):
        a = (i + 0.5) * math.tau / 8
        side = V(-math.sin(a), math.cos(a), 0) * 0.05
        base = V(math.cos(a) * 0.10, math.sin(a) * 0.10, 0)
        p.poly([base - side, V(math.cos(a) * 0.19, math.sin(a) * 0.19, 0), base + side], TRIM, 1.0, V(0, 0, 1))
    disc(p, V(0, 0, 0.006), 0.125, TRIM, 1.0, V(0, 0, 1), 0.01, 12)
    return p


def chest_scapular():
    """Plate under a long grey scapular, a chain of office across it and a lantern at the hip."""
    p = Part("chest_grey_plate")
    grey = (0.52, 0.53, 0.55)
    for front in (True, False):
        draped(p, [(1.33, -0.085, 0.085), (1.18, -0.095, 0.095), (1.02, -0.09, 0.09), (0.88, -0.10, 0.10), (0.68, -0.11, 0.11), (0.46, -0.12, 0.12)],
               lambda r, c: (0, grey) if 0 < c < 3 else (TRIM, 0.9), front)
    disc(p, p.on(0, 1.17, True, 0.032), 0.045, 0, GOLD, V(0, 0, 1), 0.016, 10)
    chain = [(-0.17, 1.34), (-0.11, 1.28), (-0.05, 1.255), (0.0, 1.248), (0.05, 1.255), (0.11, 1.28), (0.17, 1.34)]
    for x, y in chain:
        disc(p, p.on(x, y, True, 0.034), 0.017, 0, GOLD, V(0, 0, 1), 0.006, 6)
    c = V(0.27, 0.70, 0.13)
    horn(p, [c + V(-0.02, 0.17, -0.03), c + V(0, 0.09, 0)], [0.007, 0.007], DARK, 0.9, 4)
    horn(p, [c + V(0, 0.09, 0), c + V(0, 0.055, 0), c + V(0, 0.05, 0)], [0.004, 0.05, 0.05], BRASS, 0.8, 6)
    for i in range(6):
        a, b = i * math.tau / 6, (i + 1) * math.tau / 6
        q = lambda t, y: c + V(math.cos(t) * 0.042, y, math.sin(t) * 0.042)
        p.poly([q(a, -0.05), q(b, -0.05), q(b, 0.05), q(a, 0.05)], 0, (1.0, 0.86, 0.40), q((a + b) / 2, 0) - c)
        horn(p, [q(a, -0.055), q(a, 0.055)], [0.006, 0.006], DARK, 0.9, 3)
    horn(p, [c + V(0, -0.05, 0), c + V(0, -0.075, 0)], [0.05, 0.035], BRASS, 0.8, 6)
    return p


def shield_sun_kite():
    """The order's kite with a great gilt sun for a boss."""
    p = tarn_kite()
    z = max(v.z for t in p.t for v in t[0]) + 0.006
    for i in range(16):
        a = i * math.tau / 16
        long = 0.21 if i % 2 == 0 else 0.14
        w = V(-math.sin(a), math.cos(a), 0) * 0.025
        base = V(math.cos(a) * 0.075, 0.07 + math.sin(a) * 0.075, z - 0.004)
        p.poly([base - w, V(math.cos(a) * long, 0.07 + math.sin(a) * long, z - 0.01), base + w], 0, GOLD, V(0, 0, 1))
    disc(p, V(0, 0.07, z), 0.088, 0, GOLD, V(0, 0, 1), 0.04, 12)
    return p


# ---------- the war boar and the war bear, remodelled: bulk, hump, a head that means harm ----------
# Beast slots: 11 coat, 12 its darker parts, 13 near black, 9 pale snout. These replace the pack's parts for wild ones too.

COAT, MANE, PALE = 11, 12, 9


def hulled(p):
    p.hull = BVHTree.FromPolygons([v for t in p.t for v in t[0]], [(i * 3, i * 3 + 1, i * 3 + 2) for i in range(len(p.t))])
    return p


def loft(p, stations, slot=COAT, n=12, grey=0.86, belly=None, back=None, caps=True):
    """A body along z through ellipses (z, centre height, half width, reach above, reach below), facets mottled like hide."""
    def ring(s):
        z, cy, rx, up, down = s
        return [V(math.sin(i * math.tau / n) * rx, cy + math.cos(i * math.tau / n) * (up if math.cos(i * math.tau / n) > 0 else down), z) for i in range(n)]
    rings = [ring(s) for s in stations]
    for k in range(len(rings) - 1):
        for i in range(n):
            j = (i + 1) % n
            q = [rings[k][i], rings[k][j], rings[k + 1][j], rings[k + 1][i]]
            high = math.cos((i + 0.5) * math.tau / n)
            use = back if back is not None and high > 0.8 else belly if belly is not None and high < -0.6 else slot
            mid = sum(q, V(0, 0, 0)) / 4
            out = mid - V(0, (stations[k][1] + stations[k + 1][1]) / 2, mid.z)
            p.poly(q, use, grey * (0.9 + 0.2 * rng.random()), out)
    if caps:
        for r, s, d in ((rings[0], stations[0], -1), (rings[-1], stations[-1], 1)):
            for i in range(n):
                p.tri(V(0, s[1], s[0] + d * 0.03), r[i], r[(i + 1) % n], slot, grey * 0.9, V(0, 0, d))


def spikes(p, roots, length, width, slot, lean=V(0, 0, -0.6)):
    """Bristles or shag: flat blades standing off the hide, leaning back."""
    for at, out in roots:
        tip = at + (out + lean).normalized() * length * (0.7 + 0.6 * rng.random())
        for side in (V(width, 0, 0), V(0, 0, width)):
            p.sheet([at - side, at + side, tip], slot, 0.8 + 0.25 * rng.random(), side.cross(out) if side.cross(out).length > 0 else out)


def boar_hide():
    p = Part()
    loft(p, [(-0.68, 0.06, 0.13, 0.17, 0.13), (-0.52, 0.05, 0.27, 0.29, 0.23), (-0.22, 0.03, 0.30, 0.32, 0.26),
             (0.08, 0.05, 0.37, 0.46, 0.30), (0.34, 0.08, 0.39, 0.52, 0.31), (0.52, 0.06, 0.31, 0.40, 0.26), (0.66, 0.02, 0.23, 0.26, 0.20)], belly=MANE)
    return hulled(p)


def boar_body():
    p = boar_hide()
    roots = []
    for i in range(34):                                                  # the crest: tallest over the shoulders, bare under the saddle
        z = 0.62 - i * 0.037
        if -0.30 < z < 0.17:
            continue
        for x in (-0.045, 0.045):
            top = p.hull.ray_cast(V(x, 2, z), V(0, -1, 0))[0]
            if top:
                roots.append((top - V(0, 0.04, 0), V(x * 3, 1, 0)))
    spikes(p, [r for r in roots if r[0].z > 0], 0.34, 0.042, DARK)
    spikes(p, [r for r in roots if r[0].z <= 0], 0.14, 0.026, DARK)
    horn(p, [V(0, 0.14, -0.66), V(0, 0.10, -0.79), V(0, -0.04, -0.83)], [0.035, 0.022, 0.014], COAT, 0.8, 5)
    spikes(p, [(V(0, -0.04, -0.83), V(0, -1, 0))] * 4, 0.12, 0.022, DARK)
    return p


def boar_skull():
    p = Part()
    loft(p, [(-0.16, 0.02, 0.27, 0.32, 0.26), (0.06, 0.02, 0.26, 0.28, 0.25), (0.24, -0.04, 0.19, 0.20, 0.19),
             (0.46, -0.12, 0.13, 0.13, 0.12), (0.60, -0.15, 0.12, 0.12, 0.11)], n=10)
    return hulled(p)


def boar_head():
    p = boar_skull()
    loft(p, [(0.60, -0.15, 0.145, 0.14, 0.13), (0.68, -0.15, 0.14, 0.135, 0.125)], slot=PALE, n=10, grey=0.8)
    for side in (-1, 1):
        disc(p, V(side * 0.052, -0.14, 0.712), 0.032, DARK, 0.5, V(0, 0, 1), -0.008, 6)
        # tusks: out from the jaw and curling up past the snout
        horn(p, [V(side * 0.10, -0.23, 0.40), V(side * 0.21, -0.25, 0.54), V(side * 0.29, -0.14, 0.60), V(side * 0.27, 0.04, 0.58), V(side * 0.20, 0.12, 0.54)],
             [0.056, 0.050, 0.038, 0.022, 0.003], 0, 1.0, 6)
        horn(p, [V(side * 0.12, -0.14, 0.50), V(side * 0.19, -0.08, 0.56), V(side * 0.18, 0.0, 0.57)], [0.028, 0.018, 0.002], 0, 0.92, 5)
        ear = [V(side * 0.13, 0.24, 0.0), V(side * 0.25, 0.20, -0.04), V(side * 0.30, 0.46, -0.14)]
        p.sheet(ear, MANE, 0.9, V(side * 0.3, 0.2, 1))
        disc(p, V(side * 0.175, 0.10, 0.25), 0.030, 3, 1.0, V(side * 0.8, 0.2, 0.6).normalized(), 0.012, 6)   # a small hot eye
        horn(p, [V(side * 0.07, 0.17, 0.30), V(side * 0.18, 0.18, 0.22), V(side * 0.24, 0.13, 0.12)], [0.030, 0.045, 0.030], MANE, 0.75, 5)
    spikes(p, [(V(x, 0.28 - z * 0.25, z), V(x * 3, 1, 0)) for z in (-0.12, -0.05, 0.02, 0.09, 0.16) for x in (-0.04, 0.04)], 0.18, 0.028, DARK)
    spikes(p, [(V(s * 0.22, -0.14, z), V(s, -0.6, 0)) for s in (-1, 1) for z in (-0.06, 0.04, 0.14)], 0.14, 0.030, MANE)
    return p


def bear_hide():
    p = Part()
    loft(p, [(-0.72, 0.07, 0.20, 0.24, 0.20), (-0.52, 0.07, 0.37, 0.38, 0.30), (-0.20, 0.03, 0.34, 0.33, 0.28), (0.05, 0.04, 0.38, 0.38, 0.31),
             (0.28, 0.09, 0.45, 0.55, 0.36), (0.50, 0.08, 0.37, 0.39, 0.31), (0.68, 0.06, 0.23, 0.22, 0.22)], belly=MANE)
    return hulled(p)


def bear_body():
    p = bear_hide()
    def roots(z0, z1, angles, step):
        got = []
        z = z0
        while z <= z1:
            for a in angles:
                d = V(math.sin(a), math.cos(a), 0)
                hit = p.hull.ray_cast(V(0, 0.05, z) + d * 2, -d)[0]
                if hit:
                    got.append((hit - d * 0.03, d))
            z += step
        return got
    spikes(p, roots(0.16, 0.66, [-0.6, -0.2, 0.2, 0.6], 0.09), 0.17, 0.045, MANE)           # the shag on the hump
    spikes(p, roots(-0.62, 0.60, [-2.5, 2.5], 0.16), 0.09, 0.045, COAT)          # and under the belly
    spikes(p, roots(-0.70, -0.46, [-0.4, 0.0, 0.4], 0.08), 0.12, 0.040, MANE)
    return p


def bear_skull():
    p = Part()
    loft(p, [(-0.18, 0.0, 0.28, 0.27, 0.26), (0.04, 0.02, 0.31, 0.28, 0.23), (0.22, 0.0, 0.26, 0.22, 0.20),
             (0.34, -0.05, 0.15, 0.13, 0.13), (0.56, -0.07, 0.12, 0.095, 0.08)], n=10)
    return hulled(p)


def bear_head():
    p = bear_skull()
    disc(p, V(0, -0.04, 0.595), 0.062, DARK, 0.6, V(0, 0, 1), 0.03, 8)
    loft(p, [(0.10, -0.20, 0.15, 0.06, 0.07), (0.34, -0.23, 0.11, 0.045, 0.055), (0.50, -0.24, 0.08, 0.035, 0.04)], slot=COAT, n=8, grey=0.7)   # the open jaw
    p.sheet([V(-0.09, -0.17, 0.30), V(0.09, -0.17, 0.30), V(0.075, -0.18, 0.52), V(-0.075, -0.18, 0.52)], DARK, 0.4, V(0, 1, 0))
    for side in (-1, 1):
        for z, long in ((0.50, 0.085), (0.40, 0.05)):
            horn(p, [V(side * 0.075, -0.13, z), V(side * 0.08, -0.13 - long, z + 0.01)], [0.022, 0.002], 0, 1.0, 4)
        horn(p, [V(side * 0.065, -0.21, 0.48), V(side * 0.07, -0.15, 0.50)], [0.018, 0.002], 0, 0.95, 4)
        c = V(side * 0.23, 0.31, 0.04)
        disc(p, c, 0.105, COAT, 0.85, V(side * 0.2, 0.2, 1).normalized(), 0.01, 8)
        disc(p, c - V(0, 0, 0.01), 0.105, COAT, 0.75, V(0, 0, -1), 0.04, 8)
        disc(p, c + V(0, 0, 0.012), 0.055, DARK, 0.6, V(side * 0.2, 0.2, 1).normalized(), 0.004, 8)
        disc(p, V(side * 0.15, 0.085, 0.27), 0.028, 3, 1.0, V(side * 0.6, 0.2, 0.8).normalized(), 0.012, 6)
        horn(p, [V(side * 0.04, 0.13, 0.31), V(side * 0.15, 0.17, 0.23), V(side * 0.24, 0.11, 0.14)], [0.028, 0.048, 0.030], MANE, 0.7, 5)
    spikes(p, [(V(s * 0.27, y, z), V(s, y, 0)) for s in (-1, 1) for y in (-0.12, 0.02) for z in (-0.12, 0.0, 0.10)], 0.14, 0.045, MANE)
    return p


def limb(p, rings, slot=COAT, n=8, grey=0.86):
    """A unit-length bone along y: (y, half width x, half depth z, z offset)."""
    def at(r, i):
        y, rx, rz, z = r
        return V(math.sin(i * math.tau / n) * rx, y, z + math.cos(i * math.tau / n) * rz)
    for a, b in zip(rings, rings[1:]):
        for i in range(n):
            q = [at(a, i), at(a, i + 1), at(b, i + 1), at(b, i)]
            mid = sum(q, V(0, 0, 0)) / 4
            p.poly(q, slot, grey * (0.9 + 0.2 * rng.random()), mid - V(0, mid.y, (a[3] + b[3]) / 2))
    for r, d in ((rings[0], -1), (rings[-1], 1)):
        for i in range(n):
            p.tri(V(0, r[0], r[3]), at(r, i), at(r, i + 1), slot, grey * 0.8, V(0, d, 0))


# Three bones a leg: a heavy haunch, a lean darker shank with a knob at each joint, and the foot.

def bear_thigh():
    p = Part()
    limb(p, [(-0.14, 0.10, 0.17, 0.0), (0.14, 0.20, 0.27, 0.0), (0.55, 0.16, 0.20, 0.0), (0.88, 0.11, 0.13, 0.0), (1.02, 0.13, 0.15, 0.0), (1.12, 0.08, 0.09, 0.0)])
    spikes(p, [(V(s * 0.08, 0.62, -0.16), V(s * 0.3, 0, -1)) for s in (-1, 1)], 0.18, 0.05, MANE, V(0, 0.8, 0))
    return p


def bear_shin():
    p = Part()
    limb(p, [(-0.08, 0.11, 0.13, 0.0), (0.18, 0.095, 0.11, 0.0), (0.60, 0.09, 0.10, 0.0), (0.92, 0.12, 0.13, 0.0), (1.08, 0.08, 0.09, 0.0)], MANE)
    return p


def bear_foot():
    p = Part()
    limb(p, [(-0.08, 0.10, 0.11, 0.0), (0.45, 0.095, 0.11, 0.01)], COAT)
    limb(p, [(0.42, 0.13, 0.14, 0.03), (0.74, 0.17, 0.23, 0.08), (1.04, 0.17, 0.24, 0.09)], MANE)       # the paw
    for x in (-0.11, -0.037, 0.037, 0.11):
        horn(p, [V(x, 0.76, 0.29), V(x * 1.08, 0.94, 0.39), V(x * 1.1, 1.06, 0.42)], [0.032, 0.020, 0.002], 0, 1.0, 4)
    return p


def boar_thigh():
    p = Part()
    limb(p, [(-0.14, 0.09, 0.15, 0.0), (0.16, 0.16, 0.23, 0.0), (0.58, 0.11, 0.15, 0.0), (0.90, 0.075, 0.085, 0.0), (1.02, 0.09, 0.10, 0.0), (1.12, 0.05, 0.06, 0.0)])
    return p


def boar_leg():
    p = Part()
    limb(p, [(-0.08, 0.075, 0.085, 0.0), (0.20, 0.055, 0.065, 0.0), (0.65, 0.050, 0.058, 0.0), (0.94, 0.075, 0.08, 0.0), (1.08, 0.045, 0.05, 0.0)], MANE)
    return p


def boar_foot():
    p = Part()
    limb(p, [(-0.08, 0.052, 0.058, 0.0), (0.60, 0.048, 0.055, 0.01)], MANE)
    for side in (-1, 1):                                                  # the cloven hoof
        horn(p, [V(side * 0.040, 0.52, 0.01), V(side * 0.062, 0.82, 0.05), V(side * 0.062, 1.03, 0.11)], [0.048, 0.062, 0.034], DARK, 0.8, 5)
        horn(p, [V(side * 0.045, 0.40, -0.05), V(side * 0.055, 0.60, -0.10)], [0.022, 0.003], DARK, 0.9, 4)     # dew claw
    return p


# ---------- Qadir's great pack beast: a slow horned hill of hide with a crewed platform ----------

def great_body():
    p = Part()
    loft(p, [(-0.86, 0.10, 0.22, 0.26, 0.24), (-0.62, 0.08, 0.42, 0.42, 0.36), (-0.20, 0.04, 0.46, 0.42, 0.40),
             (0.22, 0.08, 0.50, 0.50, 0.40), (0.48, 0.12, 0.46, 0.56, 0.36), (0.70, 0.08, 0.30, 0.34, 0.28)], belly=MANE)
    horn(p, [V(0, 0.18, -0.84), V(0, 0.06, -1.04), V(0, -0.26, -1.10)], [0.07, 0.045, 0.03], COAT, 0.8, 6)
    spikes(p, [(V(0, -0.26, -1.10), V(0, -1, 0))] * 5, 0.20, 0.035, MANE)
    spikes(p, [(V(s * 0.34, -0.24, z), V(s * 0.4, -1, 0)) for s in (-1, 1) for z in (-0.4, -0.2, 0.0, 0.2, 0.4)], 0.18, 0.05, MANE)
    return p


def great_head():
    p = Part()
    loft(p, [(-0.14, 0.02, 0.26, 0.28, 0.26), (0.14, 0.02, 0.27, 0.26, 0.24), (0.38, -0.08, 0.19, 0.18, 0.19), (0.56, -0.16, 0.17, 0.15, 0.15)], n=10)
    for side in (-1, 1):
        horn(p, [V(side * 0.20, 0.16, 0.10), V(side * 0.52, 0.14, 0.14), V(side * 0.70, 0.34, 0.26), V(side * 0.64, 0.58, 0.34)],
             [0.11, 0.085, 0.05, 0.004], 0, 0.95, 6)
        disc(p, V(side * 0.25, 0.05, 0.22), 0.032, 3, 1.0, V(side * 0.9, 0.1, 0.4).normalized(), 0.012, 6)
        disc(p, V(side * 0.07, -0.15, 0.592), 0.040, DARK, 0.5, V(0, 0, 1), -0.008, 6)
        p.sheet([V(side * 0.25, 0.08, -0.02), V(side * 0.42, 0.0, -0.08), V(side * 0.30, -0.10, -0.02)], MANE, 0.9, V(side * 0.4, 0.2, 1))
        p.slab([V(side * 0.02, 0.30, -0.04), V(side * 0.20, 0.25, -0.04), V(side * 0.15, 0.02, 0.38), V(side * 0.02, 0.04, 0.40)], 0.02, BRASS, 0.9, V(0, 0.8, 0.6).normalized())
    return p


def great_thigh():
    p = Part()
    limb(p, [(-0.14, 0.13, 0.18, 0.0), (0.16, 0.21, 0.25, 0.0), (0.62, 0.16, 0.17, 0.0), (1.0, 0.15, 0.16, 0.0), (1.12, 0.10, 0.10, 0.0)])
    return p


def great_shin():
    p = Part()
    limb(p, [(-0.08, 0.14, 0.15, 0.0), (0.30, 0.12, 0.13, 0.0), (0.90, 0.13, 0.14, 0.0), (1.08, 0.10, 0.10, 0.0)])
    return p


def great_foot():
    p = Part()
    limb(p, [(-0.08, 0.12, 0.13, 0.0), (0.60, 0.13, 0.14, 0.01), (1.02, 0.19, 0.20, 0.03)], MANE)
    for x in (-0.09, 0.0, 0.09):
        horn(p, [V(x, 0.84, 0.19), V(x * 1.1, 1.02, 0.25)], [0.045, 0.030], 0, 0.8, 5)
    return p


def howdah():
    """The platform behind the driver, in the great beast's own axes (its middle at the origin)."""
    p = Part()
    floor, z0, z1, w = 0.62, -0.74, -0.14, 0.42
    for y, half, front, back in ((floor - 0.07, w, z0, z1),):
        p.slab([V(-half, y, front), V(half, y, front), V(half, y, back), V(-half, y, back)], 0.07, WOOD, 0.9, V(0, 1, 0))
    p.slab([V(-w * 0.6, 0.38, z0 + 0.05), V(w * 0.6, 0.38, z0 + 0.05), V(w * 0.6, 0.38, z1 - 0.05), V(-w * 0.6, 0.38, z1 - 0.05)], 0.17, WOOD, 0.65, V(0, 1, 0))
    for side in (-1, 1):
        x = side * w
        p.slab([V(x, floor, z0), V(x, floor, z1), V(x, floor + 0.17, z1), V(x, floor + 0.17, z0)], 0.03, WOOD, 0.8, V(side, 0, 0))
        p.slab([V(x * 1.07, floor + 0.17, z0), V(x * 1.07, floor + 0.17, z1), V(x * 1.07, floor + 0.21, z1), V(x * 1.07, floor + 0.21, z0)], 0.03, BRASS, 0.9, V(side, 0, 0))
        p.sheet([V(x * 1.12, floor, z0), V(x * 1.12, floor, z1), V(x * 1.28, 0.14, z1), V(x * 1.28, 0.14, z0)], CLOTH, 0.85, V(side, 0.2, 0))
        p.sheet([V(x * 1.28, 0.16, z0), V(x * 1.28, 0.16, z1), V(x * 1.30, 0.08, z1), V(x * 1.30, 0.08, z0)], TRIM, 0.9, V(side, 0.2, 0))
        for z in (z0, z1):
            horn(p, [V(x, floor, z), V(x, floor + 0.34, z)], [0.032, 0.028], WOOD, 0.7, 5)
            disc(p, V(x, floor + 0.37, z), 0.045, BRASS, 1.0, V(0, 1, 0), 0.04, 8)
    for z in (z0, z1):
        p.slab([V(-w, floor, z), V(w, floor, z), V(w, floor + 0.17, z), V(-w, floor + 0.17, z)], 0.03, WOOD, 0.75, V(0, 0, 1 if z == z1 else -1))
    for z in (z0 + 0.16, -0.02 + z1):
        p.slab([V(-0.50, -0.30, z), V(-0.47, -0.30, z), V(-0.47, floor, z), V(-0.50, floor, z)], 0.05, LEATHER, 0.8)
        p.slab([V(0.47, -0.30, z), V(0.50, -0.30, z), V(0.50, floor, z), V(0.47, floor, z)], 0.05, LEATHER, 0.8)
    return p


# ---------- three-part legs for horses, wargs and the rest (the pack's own two-part ones read as stilts) ----------

def horse_shank():
    p = Part()
    limb(p, [(-0.08, 0.075, 0.085, 0.0), (0.10, 0.052, 0.062, 0.0), (0.75, 0.044, 0.052, 0.0), (0.96, 0.066, 0.072, 0.0), (1.08, 0.040, 0.044, 0.0)], COAT, 8, 0.80)
    return p


def horse_foot():
    p = Part()
    limb(p, [(-0.08, 0.050, 0.055, 0.0), (0.48, 0.043, 0.050, 0.0)], COAT, 8, 0.76)
    limb(p, [(0.42, 0.058, 0.064, 0.005), (0.66, 0.068, 0.078, 0.015), (1.04, 0.090, 0.104, 0.030)], DARK, 8, 0.9)       # the hoof
    return p


def quad_shank():
    p = Part()
    limb(p, [(-0.08, 0.062, 0.072, 0.0), (0.18, 0.044, 0.052, 0.0), (0.80, 0.038, 0.044, 0.0), (0.96, 0.052, 0.056, 0.0), (1.08, 0.032, 0.036, 0.0)], COAT)
    return p


def quad_foot():
    p = Part()
    limb(p, [(-0.08, 0.044, 0.048, 0.0), (0.52, 0.040, 0.046, 0.01)], COAT)
    limb(p, [(0.46, 0.054, 0.062, 0.02), (0.80, 0.068, 0.105, 0.045), (1.04, 0.068, 0.110, 0.050)], MANE)                # the paw
    for x in (-0.04, 0.0, 0.04):
        horn(p, [V(x, 0.86, 0.145), V(x * 1.1, 1.04, 0.19)], [0.016, 0.002], DARK, 0.7, 4)
    return p


# ---------- the golem: quarried blocks held together by nothing you can see; moss on the high faces, a light in the head ----------

def rock(p, c, hx, hy, hz, slot=COAT, grey=0.86, jag=0.22, moss=False):
    """A rough-hewn block: eight corners knocked about, each face split so it catches the light unevenly."""
    at = {(i, j, k): c + V(i * hx * (1 - jag * rng.random()), j * hy * (1 - jag * rng.random()), k * hz * (1 - jag * rng.random()))
          for i in (-1, 1) for j in (-1, 1) for k in (-1, 1)}
    for axis in range(3):
        for side in (-1, 1):
            loop = [(-1, -1), (1, -1), (1, 1), (-1, 1)]
            q = [at[tuple([side if a == axis else (u if a == (axis + 1) % 3 else v) for a in range(3)])] for u, v in loop]
            out = V(*[side if a == axis else 0 for a in range(3)])
            use = MANE if moss and axis == 1 and side == 1 else slot
            mid = sum(q, V(0, 0, 0)) / 4 + out * (0.12 * min(hx, hy, hz))
            for i in range(4):
                p.tri(q[i], q[(i + 1) % 4], mid, use, grey * (0.84 + 0.3 * rng.random()), out)


def golem_body():
    p = Part()
    rock(p, V(0, 0.08, 0.0), 0.24, 0.14, 0.18, grey=0.76)                       # hips
    rock(p, V(0, 0.28, 0.0), 0.15, 0.10, 0.11, DARK, 0.9)                       # the gap at the waist
    rock(p, V(0, 0.58, 0.02), 0.40, 0.24, 0.26)                                 # chest
    rock(p, V(0, 0.54, 0.27), 0.17, 0.17, 0.05, grey=1.0)                       # breast slab
    for sd in (-1, 1):
        rock(p, V(sd * 0.42, 0.76, -0.03), 0.20, 0.17, 0.21, moss=True)         # shoulder boulders
        rock(p, V(sd * 0.19, 0.84, -0.14), 0.15, 0.10, 0.14, grey=0.8, moss=True)
    rock(p, V(0, 0.80, -0.20), 0.20, 0.17, 0.13, grey=0.72, moss=True)          # hump
    return p


def golem_head():
    p = Part()
    rock(p, V(0, 0.05, 0.06), 0.15, 0.13, 0.14, jag=0.15)
    rock(p, V(0, 0.15, 0.10), 0.17, 0.045, 0.13, grey=0.7, moss=True)           # brow
    rock(p, V(0, 0.07, 0.19), 0.095, 0.022, 0.016, DARK)
    for x in (-0.045, 0.045):
        rock(p, V(x, 0.07, 0.21), 0.024, 0.017, 0.012, TRIM, 1.2, 0.05)         # the light
    rock(p, V(0, -0.07, 0.13), 0.11, 0.05, 0.08, grey=0.76)                     # jaw
    return p


def golem_arm():
    p = Part()
    rock(p, V(0, 0.28, 0), 0.12, 0.34, 0.13)
    rock(p, V(0, 0.80, 0), 0.10, 0.22, 0.10, grey=0.76)
    rock(p, V(0, 1.02, 0), 0.07, 0.08, 0.07, DARK)
    return p


def golem_fist():
    p = Part()
    rock(p, V(0, 0.28, 0), 0.12, 0.30, 0.12, grey=0.8)
    rock(p, V(0, 0.80, 0.02), 0.21, 0.30, 0.20, moss=False)                     # a fist like a gatepost
    for x in (-0.12, 0.0, 0.12):
        rock(p, V(x, 1.04, 0.10), 0.056, 0.09, 0.09, grey=0.72)
    return p


def golem_shin():
    p = Part()
    rock(p, V(0, 0.34, 0), 0.13, 0.38, 0.14, grey=0.8)
    rock(p, V(0, 0.90, 0.05), 0.19, 0.16, 0.22)                                 # foot
    return p


BEASTS = [golem_body, golem_head, golem_arm, golem_fist, golem_shin, horse_shank, horse_foot, quad_shank, quad_foot, great_body, great_head, great_thigh, great_shin, great_foot, howdah, boar_body, boar_head, boar_thigh, boar_leg, boar_foot, bear_body, bear_head, bear_thigh, bear_shin, bear_foot]


# ---------- tack for the ridden boar and bear (drawn over the beast's own body and head, in their space) ----------

def skin(p, z, a, lift, cy):
    """The beast's skin at station z, angle a from the top (about a spine at height cy)."""
    d = V(math.sin(a), math.cos(a), 0)
    hit = p.hull.ray_cast(V(0, cy, z) + d * 2, -d)[0]
    return (hit if hit else V(0, cy, z) + d * 0.2) + d * lift


def wrap(out, base, z0, z1, a0, a1, lift, cy, slot, grey, n=10, rows=2):
    """A piece of leather or cloth lying on the skin."""
    for i in range(n):
        for j in range(rows):
            q = [skin(base, z0 + (z1 - z0) * (j + dj) / rows, a0 + (a1 - a0) * (i + di) / n, lift, cy) for di, dj in ((0, 0), (1, 0), (1, 1), (0, 1))]
            mid = a0 + (a1 - a0) * (i + 0.5) / n
            out.poly(q, slot, shade(grey, 1.0 if (i + j) % 2 else 0.9), V(math.sin(mid), math.cos(mid), 0))


def stud(out, base, z, a, lift, cy, r, slot, tall=0.0):
    d = V(math.sin(a), math.cos(a), 0)
    c = skin(base, z, a, lift, cy)
    if tall:
        horn(out, [c, c + d * tall], [r, 0.002], slot, 1.0, 4)
    else:
        disc(out, c, r, slot, 1.0, d, r * 0.6, 6)


def body_tack(base, cy, girth_z, breast_z):
    p = Part()
    wrap(p, base, -0.30, 0.20, -1.9, 1.9, 0.020, cy, CLOTH, 1.0, 14, 3)          # saddle cloth in the side's colour
    for side in (-1, 1):
        wrap(p, base, -0.30, 0.20, side * 1.72, side * 1.92, 0.030, cy, TRIM, 0.95, 1, 3)
        for i in range(6):
            z = -0.28 + i * 0.09
            c = skin(base, z, side * 1.9, 0.03, cy)
            p.sheet([c + V(0, 0, -0.03), c + V(0, 0, 0.03), c + V(side * 0.015, -0.10, 0)], TRIM, 0.9, V(side, 0, 0))
    wrap(p, base, -0.20, 0.10, -0.85, 0.85, 0.055, cy, LEATHER, 1.0, 6, 2)       # the seat
    for z, high in ((0.12, 0.14), (-0.23, 0.17)):                                # pommel and cantle
        top = skin(base, z, 0, 0.05, cy).y
        horn(p, [V(-0.13, top - 0.05, z), V(-0.07, top + high * 0.6, z), V(0.07, top + high * 0.6, z), V(0.13, top - 0.05, z)], [0.028, 0.034, 0.034, 0.028], LEATHER, 0.8, 5)
    roll_y = skin(base, -0.36, 0, 0.07, cy).y
    horn(p, [V(-0.24, roll_y - 0.04, -0.36), V(0, roll_y + 0.02, -0.36), V(0.24, roll_y - 0.04, -0.36)], [0.065, 0.08, 0.065], 0, FELT, 7)
    for z in (girth_z, breast_z):
        wrap(p, base, z - 0.035, z + 0.035, -math.pi, math.pi, 0.028, cy, LEATHER, 0.85, 18, 1)
    for i in range(-3, 4):
        stud(p, base, breast_z, i * 0.55, 0.04, cy, 0.034, BRASS)
    return p


def head_tack(base, cy, noseband_z, brow_z):
    p = Part()
    for z in (noseband_z, brow_z):
        wrap(p, base, z - 0.025, z + 0.025, -math.pi, math.pi, 0.016, cy, LEATHER, 0.8, 14, 1)
    for side in (-1, 1):
        wrap(p, base, brow_z, noseband_z, side * 1.35, side * 1.6, 0.018, cy, LEATHER, 0.8, 1, 4)
        stud(p, base, noseband_z, side * 1.45, 0.025, cy, 0.04, BRASS)
    return p


def head_guard(base, cy, z0, z1):
    p = Part()
    wrap(p, base, z0, z1, -0.8, 0.8, 0.032, cy, STEEL, 1.0, 5, 4)
    for side in (-1, 1):
        wrap(p, base, z0, z1, side * 0.80, side * 0.95, 0.040, cy, BRASS, 0.9, 1, 4)
    for i in range(3):
        stud(p, base, z0 + (z1 - z0) * (0.2 + i * 0.3), 0, 0.035, cy, 0.035, STEEL, tall=0.11 - i * 0.015)
    return p


def tack_boar():
    return body_tack(boar_hide(), 0.06, 0.02, 0.38)


def tack_boar_head():
    return head_tack(boar_skull(), -0.04, 0.38, 0.12)


def guard_boar():
    return head_guard(boar_skull(), -0.03, 0.18, 0.52)


def tack_bear():
    return body_tack(bear_hide(), 0.07, -0.02, 0.44)


def tack_bear_head():
    base = bear_skull()
    p = head_tack(base, -0.03, 0.42, 0.20)
    wrap(p, base, -0.12, -0.02, -math.pi, math.pi, 0.03, 0.0, LEATHER, 0.7, 16, 1)   # a spiked war collar
    for i in range(-4, 5):
        stud(p, base, -0.07, i * 0.5, 0.035, 0.0, 0.030, STEEL, tall=0.11)
    return p


def guard_bear():
    return head_guard(bear_skull(), -0.03, 0.08, 0.42)


TACK = [tack_boar, tack_boar_head, guard_boar, tack_bear, tack_bear_head, guard_bear]


PEOPLES = [chest_quartered_surcoat, helm_lily_great, shield_notched, chest_half_plate, helm_burgonet, helm_feather_cap, shield_engraved,
           helm_wolf_fur, chest_silk_lamellar, chest_tug_lamellar, helm_veil_pot, chest_boarding_jack, shield_ship_pavise,
           helm_sun_slit, chest_scapular, shield_sun_kite, shield_tarn_kite, chest_plate_tarn, helm_austere_greathelm, emblem_star, chest_tarn_habit]


PARTS = [*BEASTS, *TACK, *PEOPLES, skirt_scholar, uarm_scholar, farm_scholar, chest_glass_lamellar, shld_glass, skirt_glass, chest_fire_coat, chest_siphon_coat, helm_lens, helm_turban, helm_glass_visor, shield_mirror, shld_pelt, helm_mane, skirt_pelt, chest_war_paint, uarm_bare, farm_bare, belt_trophy, shld_bear_mantle, helm_boar, helm_antler, shield_war_round,
         skirt_rags, skirt_rags_mail, chest_patched_gambeson, chest_patched_leather, chest_rusty_mail, chest_torn_tabard, chest_odd_plate, shld_rag_cloak,
         helm_sack_hood, helm_dented_pot, helm_half_visor, shield_plank, shield_cracked_kite]


def write(path, parts):
    with open(path, "wb") as f:
        f.write(b"IMSH" + struct.pack("<II", 1, len(parts)))
        for name, part in parts.items():
            f.write(struct.pack("<H", len(name)) + name.encode() + struct.pack("<I", len(part.t) * 3))
            for pts, slot, greys, normals in part.t:
                for v, grey, n in zip(pts, greys, normals):
                    rgb = grey if isinstance(grey, tuple) else (grey,) * 3
                    f.write(struct.pack("<8f4B", v.x, v.y, v.z, n.x, n.y, n.z, slot, 0.0, *[int(round(max(0, min(1, c)) * 255)) for c in rgb], 255))


COLOURS = {0: (.6, .55, .45), CLOTH: (.20, .17, .13), CLOTHDARK: (.10, .085, .07), TRIM: (.25, .03, .03), STEEL: (.36, .39, .43), MAIL: (.20, .22, .24),
           BRASS: (.7, .4, .06), LEATHER: (.22, .09, .035), WOOD: (.30, .17, .07), SKIN: (.55, .32, .2), HAIR: (.34, .24, .11), 11: (.25, .16, .09), 12: (.12, .08, .05), DARK: (.02, .02, .025)}


def preview(parts, path):
    """Every part on one picture, from the front and a little to one side."""
    scene = bpy.data.scenes.get("IF_kit") or bpy.data.scenes.new("IF_kit")
    for ob in list(scene.collection.objects):
        bpy.data.objects.remove(ob, do_unlink=True)
    cols = 6
    for k, (name, part) in enumerate(parts.items()):
        me = bpy.data.meshes.new(name)
        verts = [(v.x, -v.z, v.y) for t in part.t for v in t[0]]
        me.from_pydata(verts, [], [(i, i + 1, i + 2) for i in range(0, len(verts), 3)])
        slots = sorted({t[1] for t in part.t})
        for s in slots:
            mat = bpy.data.materials.get(f"IFK_{s}") or bpy.data.materials.new(f"IFK_{s}")
            mat.diffuse_color = (*COLOURS[s], 1)
            me.materials.append(mat)
        for i, poly in enumerate(me.polygons):
            poly.material_index = slots.index(part.t[i][1])
        ob = bpy.data.objects.new(name, me)
        mid = sum(v[2] for v in verts) / len(verts)
        ob.location = ((k % cols) * 0.85, 0, -(k // cols) * 1.0 - mid)
        ob.rotation_euler = (0, 0, math.radians(160 if name.startswith("shld_rag") else -18))
        scene.collection.objects.link(ob)
    cam = bpy.data.objects.new("IF_kit_cam", bpy.data.cameras.new("IF_kit_cam"))
    cam.data.type, cam.data.ortho_scale = "ORTHO", cols * 0.87
    cam.location, cam.rotation_euler = ((cols - 1) * 0.425, -10, -(len(parts) - 1) // cols * 0.5), (math.radians(90), 0, 0)
    scene.collection.objects.link(cam)
    scene.camera = cam
    scene.render.engine = "BLENDER_WORKBENCH"
    scene.display.shading.light, scene.display.shading.color_type = "STUDIO", "MATERIAL"
    scene.render.resolution_x, scene.render.resolution_y = 1500, 250 * ((len(parts) + cols - 1) // cols)
    scene.render.film_transparent = False
    scene.render.filepath = path
    bpy.ops.render.render(write_still=True, scene=scene.name)


if __name__ == "__main__":
    BASE = read_pack(os.path.join(ROOT, "Data", "meshes", "units3d.bin"))
    built = {}
    for fn in PARTS:
        built[fn.__name__] = fn()
        print(f"kit part {fn.__name__}: {len(built[fn.__name__].t)} tris")
    write(os.path.join(ROOT, "Data", "meshes", "kit.bin"), built)
    if "--sheet" in sys.argv:
        preview(built, sys.argv[sys.argv.index("--sheet") + 1])

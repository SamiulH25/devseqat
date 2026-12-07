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
        self.poly(pts, slot, grey * 0.7, -out)
        mid = sum(front, V(0, 0, 0)) / len(front)
        for i in range(len(pts)):
            j = (i + 1) % len(pts)
            side = (front[i] + front[j]) / 2 - mid
            self.poly([pts[i], pts[j], front[j], front[i]], slot, grey * 0.8, side)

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
            shade = (0.85 + 0.15 * k / len(pts)) * grey
            p.poly(q, slot, tuple(c * shade for c in BONE) if slot == 0 else shade, sum(q, V(0, 0, 0)) / 4 - (pts[k] + pts[k + 1]) / 2)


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

GLASS, DEEP, OCHRE, INDIGO = (0.55, 0.86, 0.86), (0.20, 0.52, 0.62), (0.80, 0.62, 0.28), (0.22, 0.24, 0.50)


def disc(p, c, r, slot, grey, out, bulge=0.012, n=10, rim=None):
    """A lens, mirror or boss: facets of two tones round a raised middle, with an optional rim."""
    a = out.orthogonal().normalized()
    b = out.cross(a).normalized()
    at = lambda i, k=1.0: c + (a * math.cos(i * math.tau / n) + b * math.sin(i * math.tau / n)) * r * k
    for i in range(n):
        p.tri(at(i), at(i + 1), c + out * bulge, slot, shade(grey, 1.12 if i % 3 == 0 else 0.92 if i % 3 == 1 else 0.78), out)
        if rim:
            p.poly([at(i) + out * 0.004, at(i, 1.22), at(i + 1, 1.22), at(i + 1) + out * 0.004], rim, 0.85, out)


def tiles(base, a, b):
    """The plates of a lamellar part turned to glass, two tones in a checker, brass between."""
    p = Part(base)
    for t in p.t:
        m = sum(t[0], V(0, 0, 0)) / 3
        row, col = int(m.y / 0.075), int((math.atan2(m.x, m.z) + 4) / 0.42)
        t[1], t[2] = 0, [shade(a if (row + col) % 2 else b, 1.0)] * 3
        if abs(m.y / 0.075 - row - 0.5) > 0.40:
            t[1], t[2] = BRASS, [0.8] * 3
    return p


def chest_glass_lamellar():
    p = tiles("chest_lamellar", GLASS, DEEP)
    disc(p, p.on(0, 1.21, True, 0.012), 0.062, 0, GLASS, V(0, 0, 1), 0.035, rim=BRASS)
    for sx in (-1, 1):                                                # a sash in the side's colour
        a, b = p.on(sx * 0.14, 0.93, True, 0.016), p.on(0, 0.88, True, 0.018)
        p.sheet([a + V(0, 0.035, 0), b + V(0, 0.035, 0), b - V(0, 0.035, 0), a - V(0, 0.035, 0)], CLOTH, 1.0)
    return p


def shld_glass():
    return tiles("shld_lamellar", DEEP, GLASS)


def skirt_glass():
    p = tiles("skirt_lamellar", GLASS, DEEP)
    p.hem(0.52, 0.285, 0.232, 0.06, 0.065, 18, CLOTH, 0.9, skip=0)
    return p


def satchel(p, x, y, z):
    """A hip bag with the necks of two pots standing out of it."""
    p.slab([V(x - 0.065, y - 0.09, z), V(x + 0.065, y - 0.09, z), V(x + 0.075, y + 0.04, z), V(x - 0.075, y + 0.04, z)], 0.07, LEATHER, 0.75)
    for dx in (-0.032, 0.034):
        horn(p, [V(x + dx, y + 0.03, z + 0.035), V(x + dx, y + 0.075, z + 0.035), V(x + dx, y + 0.115, z + 0.035)], [0.034, 0.018, 0.022], LEATHER, 1.15, 6)
        horn(p, [V(x + dx, y + 0.115, z + 0.035), V(x + dx + 0.008, y + 0.145, z + 0.04)], [0.012, 0.002], TRIM, 1.0, 4)


def chest_fire_coat():
    """A thick quilted coat the colour of sand, a scorched hide apron over it and fire pots at the hip."""
    p = Part("chest_tunic")
    p.dye(OCHRE, CLOTH, CLOTHDARK)
    for y in (0.99, 1.08, 1.17, 1.26):
        for k in range(8):
            x0, x1 = -0.16 + k * 0.04, -0.12 + k * 0.04
            for front in (True, False):
                a, b = p.on(x0, y, front, 0.006), p.on(x1, y, front, 0.006)
                p.poly([a + V(0, -0.006, 0), b + V(0, -0.006, 0), b + V(0, 0.006, 0), a + V(0, 0.006, 0)], 0, shade(OCHRE, 0.62), V(0, 0, 1 if front else -1))
    bib = [p.on(x, y, True, 0.018) for x, y in ((-0.09, 1.27), (0.09, 1.27), (0.13, 1.0), (-0.13, 1.0))]
    p.slab(bib, 0.01, LEATHER, 0.55)
    p.slab([V(-0.13, 1.0, 0.19), V(0.13, 1.0, 0.19), V(0.16, 0.58, 0.28), V(-0.16, 0.58, 0.28)], 0.012, LEATHER, 0.5)
    for sx in (-1, 1):
        a, b = p.on(sx * 0.08, 1.27, True, 0.03), p.on(sx * 0.12, 1.36, True, 0.02)
        p.sheet([a + V(0.014, 0, 0), b + V(0.014, 0, 0), b - V(0.014, 0, 0), a - V(0.014, 0, 0)], DARK, 0.9)
    satchel(p, -0.21, 0.82, 0.12)
    return p


def chest_siphon_coat():
    """The fire coat with the siphon crew's brass tank on the back and its pipe over the shoulder."""
    p = chest_fire_coat()
    for x in (-0.085, 0.085):
        horn(p, [V(x, 0.92, -0.255), V(x, 0.96, -0.265), V(x, 1.34, -0.265), V(x, 1.39, -0.255)], [0.040, 0.082, 0.082, 0.030], BRASS, 0.85, 8)
        for y in (1.03, 1.26):
            horn(p, [V(x, y, -0.265), V(x, y + 0.03, -0.265)], [0.090, 0.090], DARK, 0.8, 8)
    horn(p, [V(0.085, 1.39, -0.255), V(0.15, 1.48, -0.15), V(0.20, 1.42, 0.05), V(0.17, 1.14, 0.21), V(0.02, 0.98, 0.25)], [0.026, 0.026, 0.026, 0.026, 0.026], DARK, 0.9, 6)
    horn(p, [V(0.05, 1.0, 0.245), V(-0.14, 0.90, 0.31)], [0.036, 0.048], BRASS, 0.9, 8)
    return p


def dome(p, rings, slot, grey, n=10):
    at = lambda i, y, r: V(math.sin(i * math.tau / n) * r, y, math.cos(i * math.tau / n) * r * 1.06 - 0.008)
    for (y0, r0), (y1, r1) in zip(rings, rings[1:]):
        for i in range(n):
            q = [at(i, y0, r0), at(i + 1, y0, r0), at(i + 1, y1, r1), at(i, y1, r1)]
            p.poly(q, slot, shade(grey, 0.82 + 0.3 * ((i * 3) % 4) / 4), sum(q, V(0, 0, 0)) / 4 - V(0, 0.05, 0))


def helm_lens():
    """A tall brass cap with a neck cloth and two great lenses over the eyes."""
    p = Part()
    dome(p, [(0.045, 0.19), (0.11, 0.182), (0.19, 0.13), (0.25, 0.055), (0.29, 0.018)], BRASS, 0.85)
    horn(p, [V(0, 0.28, -0.008), V(0, 0.34, -0.008)], [0.022, 0.018], BRASS, 0.9, 8)
    disc(p, V(0, 0.365, -0.008), 0.032, 0, GLASS, V(0, 0, 1), 0.02, 8)
    for sx in (-1, 1):
        disc(p, V(sx * 0.063, 0.02, 0.182), 0.046, 0, GLASS, V(sx * 0.18, 0, 1).normalized(), 0.02, 10, rim=BRASS)
        p.sheet([V(sx * 0.18, 0.06, 0.07), V(sx * 0.19, 0.05, -0.10), V(sx * 0.21, -0.19, -0.09), V(sx * 0.17, -0.15, 0.08)], CLOTH, 0.95, V(sx, 0, 0))
    p.sheet([V(-0.19, 0.05, -0.10), V(0.19, 0.05, -0.10), V(0.21, -0.19, -0.13), V(-0.21, -0.19, -0.13)], CLOTH, 0.9, V(0, 0, -1))
    p.sheet([V(-0.02, 0.025, 0.2), V(0.02, 0.025, 0.2), V(0.02, 0.008, 0.2), V(-0.02, 0.008, 0.2)], BRASS, 0.7)
    return p


def helm_glass_visor():
    """The turban with a band of smoked glass drawn across the eyes."""
    p = Part("helm_turban")
    for k in range(6):
        a0, a1 = -1.0 + k / 3, -1.0 + (k + 1) / 3
        q = lambda a, y: V(math.sin(a) * 0.175, y, math.cos(a) * 0.185)
        p.poly([q(a0, -0.01), q(a1, -0.01), q(a1, 0.05), q(a0, 0.05)], 0, shade(GLASS if k % 2 else DEEP, 1.05), q((a0 + a1) / 2, 0))
        p.poly([q(a0, 0.05), q(a1, 0.05), q(a1, 0.068), q(a0, 0.068)], BRASS, 0.85, q((a0 + a1) / 2, 0))
    disc(p, V(0, 0.15, 0.2), 0.034, 0, GLASS, V(0, 0, 1), 0.022, 8, rim=BRASS)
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


PARTS = [chest_glass_lamellar, shld_glass, skirt_glass, chest_fire_coat, chest_siphon_coat, helm_lens, helm_glass_visor, shield_mirror, shld_pelt, helm_mane, skirt_pelt, chest_war_paint, uarm_bare, farm_bare, belt_trophy, shld_bear_mantle, helm_boar, helm_antler, shield_war_round,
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

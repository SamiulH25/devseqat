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
        self.poly(pts, slot, grey * 0.72, -out)

    def slab(self, pts, depth, slot, grey=0.86, out=V(0, 0, 1)):
        front = [p + out * depth for p in pts]
        self.poly(front, slot, grey, out)
        self.poly(pts, slot, grey * 0.7, -out)
        mid = sum(front, V(0, 0, 0)) / len(front)
        for i in range(len(pts)):
            j = (i + 1) % len(pts)
            side = (front[i] + front[j]) / 2 - mid
            self.poly([pts[i], pts[j], front[j], front[i]], slot, grey * 0.8, side)

    def on(self, x, y, front=True, lift=0.008):
        """The point of the base shape's skin at (x, y), seen from the front or the back."""
        s = 1 if front else -1
        hit = self.hull.ray_cast(V(x, y, 2 * s), V(0, 0, -s))[0]
        return (hit if hit else V(x, y, 0.15 * s)) + V(0, 0, lift * s)

    def patch(self, x, y, w, h, slot, grey=0.86, front=True, stitch=True):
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
            self.sheet([p(a0, y, 1), p(a1, y, 1), p(am, low, 1.1)], slot, grey * (0.85 + 0.3 * rng.random()), out)


# ---------- tattered outlaw kit ----------

def chest_patched_gambeson():
    p = Part("chest_tunic")
    p.rust(11, 0.28, CLOTHDARK, 0.62, only=CLOTH)
    p.patch(-0.09, 1.20, 0.13, 0.12, LEATHER, 0.95)
    p.patch(0.08, 0.96, 0.11, 0.14, CLOTHDARK, 0.9)
    p.patch(0.10, 1.25, 0.08, 0.09, SKIN, 0.35)                      # a burst seam with the straw showing
    p.patch(-0.02, 1.08, 0.12, 0.10, HAIR, 0.95, front=False)
    p.patch(0.09, 1.24, 0.12, 0.12, LEATHER, 0.8, front=False)
    return p


def chest_patched_leather():
    p = Part("chest_leather")
    p.rust(14, 0.26, LEATHER, 0.55, only=7)
    p.patch(0.07, 1.16, 0.12, 0.15, CLOTHDARK, 0.9)
    p.patch(-0.10, 0.93, 0.10, 0.09, HAIR, 1.0)
    p.patch(-0.06, 1.18, 0.14, 0.12, CLOTH, 0.7, front=False)
    for i in range(9):                                               # a rope baldric in place of the buckled strap
        a, b = i / 9, (i + 1) / 9
        q = lambda t: p.on(-0.17 + 0.33 * t, 1.30 - 0.42 * t, True, 0.02)
        p.sheet([q(a) + V(0, 0.016, 0), q(b) + V(0, 0.016, 0), q(b) - V(0, 0.016, 0), q(a) - V(0, 0.016, 0)], HAIR, 0.9 if i % 2 else 0.7)
    return p


def chest_rusty_mail():
    p = Part("chest_mail")
    p.rust(9, 0.16, LEATHER, 1.0)
    for x, y, w, front in ((0.09, 1.17, 0.10, True), (-0.08, 0.90, 0.08, True), (-0.05, 1.22, 0.11, False)):
        p.patch(x, y, w * 1.25, w * 1.25, DARK, 0.9, front, stitch=False)  # holes torn in the rings
        p.patch(x, y - w * 0.2, w * 0.5, w * 0.6, CLOTHDARK, 0.9, front, stitch=False)
    return p


def chest_torn_tabard():
    """A stolen surcoat, ripped and hanging off one shoulder, over a stained coat."""
    p = Part("chest_tunic")
    for t in p.t:
        if t[1] == CLOTH:
            t[1], t[2] = LEATHER, [g * 0.8 for g in t[2]]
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
    ring = [(-0.15, 1.27), (-0.06, 1.34), (0.08, 1.32), (0.13, 1.22), (0.12, 1.02), (0.02, 0.96), (-0.12, 1.01), (-0.17, 1.14)]
    rim = [p.on(x, y, True, 0.022) for x, y in ring]
    mid = p.on(-0.03, 1.16, True, 0.062)
    dent = p.on(0.04, 1.10, True, 0.024)
    for i in range(len(rim)):
        a, b = rim[i], rim[(i + 1) % len(rim)]
        m = dent if 3 <= i <= 4 else mid
        p.tri(a, b, m, LEATHER if i == 5 else STEEL, 0.62 + 0.3 * ((i * 5) % 7) / 7, V(0, 0, 1))
    p.tri(mid, rim[3], dent, STEEL, 0.5, V(0, 0, 1))
    p.tri(mid, dent, rim[5], STEEL, 0.95, V(0, 0, 1))
    for a, b in (((-0.15, 1.27), (0.05, 1.39)), ((0.12, 1.04), (0.19, 0.98))):
        q, r = p.on(*a, True, 0.03), p.on(*b, True, 0.03)
        side = V(0.018, -0.018, 0)
        p.sheet([q - side, r - side, r + side, q + side], DARK, 0.9)
    return p


def skirt_rags():
    """The skirt under all of it: stained, patched and torn at the foot."""
    p = Part("skirt_tunic")
    for t in p.t:
        t[1], t[2] = CLOTHDARK, [g * 0.85 for g in t[2]]
    p.rust(10, 0.12, LEATHER, 0.7)
    p.hem(0.50, 0.288, 0.236, 0.03, 0.17, 14, CLOTHDARK)
    return p


def skirt_rags_mail():
    p = Part("skirt_mail")
    p.rust(9, 0.16, LEATHER, 1.0)
    low = min(v.y for t in p.t for v in t[0])
    p.hem(low + 0.03, 0.288, 0.236, 0.03, 0.17, 18, MAIL, 0.75, skip=0.25)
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
            p.sheet([at(i, k), at(i + 1, k), at(i + 1, k + 1), at(i, k + 1)], CLOTHDARK, 0.62 + 0.24 * ((i * 3 + k) % 4) / 3, V(0, 0, -1))
    for i in range(cols):
        a, b = at(i, rows), at(i + 1, rows)
        p.sheet([a, b, a.lerp(b, 0.5) - V(0, 0.05 + 0.08 * rng.random(), 0)], CLOTHDARK, 0.6, V(0, 0, -1))
    for sx in (-1, 1):                                                # knotted over the collarbones
        p.sheet([V(sx * 0.21, 1.39, -0.15), V(sx * 0.17, 1.40, 0.02), V(sx * 0.05, 1.31, 0.19), V(sx * 0.11, 1.27, 0.18), V(sx * 0.23, 1.33, 0.0)], CLOTHDARK, 0.8, V(0, 0.4, 1))
    return p


def helm_sack_hood():
    """A feed sack pulled over the head, eye holes cut in it and a cord round the neck."""
    p = Part("helm_hood")
    for t in p.t:
        t[1], t[2] = HAIR if t[1] == CLOTH else LEATHER, [min(1, g * 1.15) for g in t[2]]
    p.rust(13, 0.2, LEATHER, 1.0)
    face = [V(-0.13, 0.11, 0.17), V(0.13, 0.11, 0.17), V(0.15, -0.05, 0.19), V(0.10, -0.19, 0.16), V(-0.11, -0.18, 0.16), V(-0.15, -0.04, 0.19)]
    p.poly(face, HAIR, 0.92, V(0, 0, 1))
    for x in (-0.058, 0.058):
        c = V(x, 0.015 + (0.012 if x > 0 else 0), 0.197)
        p.poly([c + V(-0.034, 0, 0), c + V(0, -0.026, 0), c + V(0.034, 0.004, 0), c + V(0, 0.024, 0)], DARK, 0.2, V(0, 0, 1))
    for i in range(10):
        a, b = i * math.tau / 10, (i + 1) * math.tau / 10
        q = lambda t, y: V(math.sin(t) * 0.17, y + 0.012 * math.cos(t), math.cos(t) * 0.185)
        p.sheet([q(a, -0.16), q(b, -0.16), q(b, -0.19), q(a, -0.19)], DARK, 0.9, q(a, 0))
    for x, y in ((-0.11, 0.22), (0.12, 0.20)):                        # the sack's corners stick up like ears
        p.sheet([V(x - 0.045, y - 0.06, 0.02), V(x + 0.045, y - 0.06, 0.02), V(x * 1.35, y + 0.06, -0.01)], HAIR, 0.85)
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
    p.rust(12, 0.12, LEATHER, 1.0)
    for sx in (-1, 1):
        p.sheet([V(sx * 0.15, 0.03, 0.05), V(sx * 0.165, 0.03, 0.01), V(sx * 0.07, -0.20, 0.12), V(sx * 0.05, -0.19, 0.14)], HAIR, 0.8, V(sx, 0, 0.4))
    return p


def helm_half_visor():
    """A looted visor with one cheek gone, riveted to an iron cap."""
    p = Part("helm_spangen")
    p.rust(14, 0.18, LEATHER, 0.95)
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
    p.rust(9, 0.2, WOOD, 0.7)
    front = Part("shield_kite")
    line = [(0.04, 0.40), (0.09, 0.26), (0.02, 0.15), (0.07, 0.03), (-0.01, -0.09), (0.03, -0.2)]
    for (x0, y0), (x1, y1) in zip(line, line[1:]):
        a, b = front.on(x0, y0, True, 0.012), front.on(x1, y1, True, 0.012)
        w = V(0.017, 0.006, 0)
        p.poly([a - w, b - w, b + w, a + w], DARK, 0.25, V(0, 0, 1))
    p.sheet([V(0.04, 0.40, 0.02), V(0.10, 0.27, 0.03), V(0.14, 0.30, 0.02), V(0.17, 0.21, 0.02), V(0.20, 0.22, 0.015), V(0.09, 0.22, 0.02)], WOOD, 0.95)
    return p


PARTS = [skirt_rags, skirt_rags_mail, chest_patched_gambeson, chest_patched_leather, chest_rusty_mail, chest_torn_tabard, chest_odd_plate, shld_rag_cloak,
         helm_sack_hood, helm_dented_pot, helm_half_visor, shield_plank, shield_cracked_kite]


def write(path, parts):
    with open(path, "wb") as f:
        f.write(b"IMSH" + struct.pack("<II", 1, len(parts)))
        for name, part in parts.items():
            f.write(struct.pack("<H", len(name)) + name.encode() + struct.pack("<I", len(part.t) * 3))
            for pts, slot, greys, normals in part.t:
                for v, grey, n in zip(pts, greys, normals):
                    g = int(round(max(0, min(1, grey)) * 255))
                    f.write(struct.pack("<8f4B", v.x, v.y, v.z, n.x, n.y, n.z, slot, 0.0, g, g, g, 255))


COLOURS = {0: (.5, .5, .5), CLOTH: (.20, .17, .13), CLOTHDARK: (.10, .085, .07), TRIM: (.25, .03, .03), STEEL: (.36, .39, .43), MAIL: (.20, .22, .24),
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

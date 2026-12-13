"""Shared tools for the map's Blender models (flora_models.py, place_models.py): a triangle soup that carries a normal, a colour and
a slot at every vertex; shapes (lumps, limbs, tiers); baked occlusion; a preview scene; the IMSH writer.

Authored in Blender's axes (x right, y away, z up), metres, standing on z = 0 with the origin at the foot; written in the game's axes
(x, z, -y). The game colours a vertex by its SLOT: LEAF, LEAF2, STONE and STRAW take the world's colour times the grey the model
carries (baked occlusion and a gradient), so one oak serves every wood; FIX and BARK carry their own colour. Bytes are colour x 200,
so a tone above 1 survives (camp_models.py does the same). Keep the slots in step with `WorldKit3D.cs`.
"""
import bpy, bmesh, math, random, struct, os, gzip
from mathutils import Vector, Matrix, noise
from mathutils.bvhtree import BVHTree

FIX, BARK, LEAF, LEAF2, STONE, STRAW = range(6)
UP = Vector((0, 0, 1))


def V(x, y, z):
    return Vector((x, y, z))


def clamp(x, a=0.0, b=1.0):
    return a if x < a else b if x > b else x


def lerp(a, b, t):
    return a + (b - a) * t


def mix(c0, c1, t):
    return tuple(lerp(a, b, t) for a, b in zip(c0, c1))


def srgb(r, g, b):
    """A game colour (bytes) as 0..1 tones."""
    return (r / 255.0, g / 255.0, b / 255.0)


def fbm(p, octaves=3):
    s, a, f = 0.0, 1.0, 1.0
    for _ in range(octaves):
        s += a * noise.noise(p * f)
        a *= 0.5
        f *= 2.0
    return s * 0.65


_ICO = {}


_BALL = []


def ball():
    """A unit cube-sphere: 24 quads (48 triangles), 26 points, rounder to look at than the icosahedron's 20 faces."""
    if not _BALL:
        bm = bmesh.new()
        bmesh.ops.create_cube(bm, size=2.0)
        bmesh.ops.subdivide_edges(bm, edges=bm.edges[:], cuts=1, use_grid_fill=True)
        bm.verts.index_update()
        for v in bm.verts:
            v.co.normalize()
        _BALL.append(([v.co.copy() for v in bm.verts], [tuple(v.index for v in f.verts) for f in bm.faces]))
        bm.free()
    return _BALL[0]


def ico(detail=0):
    """A unit icosphere: 20 faces at detail 0, 80 at 1, 320 at 2."""
    if detail not in _ICO:
        bm = bmesh.new()
        bmesh.ops.create_icosphere(bm, subdivisions=detail + 1, radius=1.0)
        bm.verts.index_update()
        _ICO[detail] = ([v.co.copy() for v in bm.verts], [tuple(v.index for v in f.verts) for f in bm.faces])
        bm.free()
    return _ICO[detail]


class Soup:
    """Triangles with a normal, a colour (r, g, b) and a slot at every vertex, three to a triangle."""

    def __init__(self):
        self.P, self.N, self.C, self.S = [], [], [], []

    def tris(self):
        return len(self.P) // 3

    def add(self, p, n, c, s):
        self.P.append(Vector(p))
        self.N.append(Vector(n))
        self.C.append(c)
        self.S.append(s)

    def mesh(self, verts, faces, col=1.0, slot=LEAF, normals=None, flat=0.0, outward=None, keep=None):
        """An indexed mesh. `col(p, n)` / `slot(p, n)` may be functions; a colour is a grey or (r, g, b). `normals` per vertex, else smooth
        ones; `flat` blends the face normal in (0 smooth .. 1 faceted); `outward` is a point the faces are wound away from."""
        faces3 = []
        for f in faces:
            for k in range(1, len(f) - 1):
                faces3.append((f[0], f[k], f[k + 1]))
        if keep is not None:    # keep(centroid, face normal) False drops a face (hidden inside another lump)
            faces3 = [t for t in faces3 if keep((verts[t[0]] + verts[t[1]] + verts[t[2]]) / 3,
                                                (verts[t[1]] - verts[t[0]]).cross(verts[t[2]] - verts[t[0]]).normalized())]
        if outward is not None:
            o = Vector(outward)
            faces3 = [(a, c, b) if (verts[b] - verts[a]).cross(verts[c] - verts[a]).dot((verts[a] + verts[b] + verts[c]) / 3 - o) < 0 else (a, b, c)
                      for a, b, c in faces3]
        if normals is None:
            acc = [Vector((0, 0, 0)) for _ in verts]
            for a, b, c in faces3:
                n = (verts[b] - verts[a]).cross(verts[c] - verts[a])
                for i in (a, b, c):
                    acc[i] += n
            normals = [n.normalized() if n.length > 1e-12 else UP.copy() for n in acc]
        for a, b, c in faces3:
            fn = (verts[b] - verts[a]).cross(verts[c] - verts[a])
            fn = fn.normalized() if fn.length > 1e-12 else UP.copy()
            for i in (a, b, c):
                n = normals[i].lerp(fn, flat) if flat else normals[i].copy()
                n = n.normalized() if n.length > 1e-9 else fn
                p = verts[i]
                cc = col(p, n) if callable(col) else col
                if not isinstance(cc, tuple):
                    cc = (cc, cc, cc)
                self.add(p, n, cc, slot(p, n) if callable(slot) else slot)

    def tri(self, a, b, c, col=1.0, slot=LEAF, n=None, na=None, nb=None, nc=None):
        """One triangle; its normal is the face's unless given (`n` for all three, or one for each)."""
        a, b, c = Vector(a), Vector(b), Vector(c)
        fn = (b - a).cross(c - a)
        fn = fn.normalized() if fn.length > 1e-12 else UP.copy()
        ns = (na or n or fn, nb or n or fn, nc or n or fn)
        for p, q in zip((a, b, c), ns):
            cc = col(p, q) if callable(col) else col
            if not isinstance(cc, tuple):
                cc = (cc, cc, cc)
            self.add(p, Vector(q).normalized(), cc, slot(p, q) if callable(slot) else slot)

    def quad(self, a, b, c, d, **kw):
        self.tri(a, b, c, **kw)
        self.tri(a, c, d, **kw)

    def append(self, other, matrix=None):
        m3 = matrix.to_3x3() if matrix is not None else None
        for p, n, c, s in zip(other.P, other.N, other.C, other.S):
            self.add(matrix @ p if matrix is not None else p, (m3 @ n).normalized() if m3 is not None else n, c, s)

    def bounds(self):
        lo = V(min(p.x for p in self.P), min(p.y for p in self.P), min(p.z for p in self.P))
        hi = V(max(p.x for p in self.P), max(p.y for p in self.P), max(p.z for p in self.P))
        return lo, hi


# ---------------------------------------------------------------- shapes

def lump(soup, c, r, rng, detail=0, amp=0.3, flat=0.6, col=1.0, slot=LEAF, soft=0.78, crown=None, keep=None, base="ico"):
    """A rounded cluster: an icosphere (or cube-sphere, `base="ball"`) pushed about by noise, flatter underneath. `soft` rounds its shading
    (1 = a smooth ball); `crown` = (centre, k) blends in a normal pointing out of the whole crown, so lumps share one light; `keep` drops faces."""
    verts, faces = ball() if base == "ball" else ico(detail)
    c = Vector(c)
    rx, ry, rz = r if isinstance(r, (tuple, list)) else (r, r, r)
    off = V(rng.random() * 90, rng.random() * 90, rng.random() * 90)
    spin = Matrix.Rotation(rng.random() * math.tau, 3, V(rng.random() - 0.5, rng.random() - 0.5, rng.random() - 0.5).normalized())
    P, N = [], []
    for u in verts:
        u = spin @ u        # a turned icosphere, so no two lumps show the same polygon
        k = 1 + amp * noise.noise(u * 1.7 + off) + 0.10 * (rng.random() - 0.5)
        z = u.z * rz * k * (flat if u.z < 0 else 1.0)
        P.append(c + V(u.x * rx * k, u.y * ry * k, z))
        n = V(u.x / rx, u.y / ry, u.z / rz).normalized()
        if crown is not None:
            n = n.lerp((P[-1] - Vector(crown[0])).normalized(), crown[1])
        N.append(n.normalized())
    soup.mesh(P, faces, col=col, slot=slot, normals=N, flat=1 - soft, keep=keep)
    return P


def inside_others(lumps, i, k=0.82, under=0.62):
    """A face test for lump `i` of `lumps` [(centre, radii, ...)]: True when the face shows: outside every other lump, and (a face turned
    down) not sitting over another lump, where nothing sees it."""
    others = [(Vector(l[0]), l[1] if isinstance(l[1], (tuple, list)) else (l[1], l[1], l[1])) for j, l in enumerate(lumps) if j != i]

    def show(p, n):
        for c, r in others:
            d = p - c
            if (d.x / r[0]) ** 2 + (d.y / r[1]) ** 2 + (d.z / r[2]) ** 2 < k * k:
                return False
            if n.z < -0.25 and (d.x / r[0]) ** 2 + (d.y / r[1]) ** 2 < under * under and d.z > -0.15 * r[2]:
                return False
        return True
    return show


def limb(soup, pts, radii, rng, sides=6, col=None, slot=BARK, rough=0.07, cap=True, flat=0.15, twist=0.0):
    """A tube swept along `pts`, radius `radii[i]` at each; smooth, a little rough, capped at the far end."""
    pts = [Vector(p) for p in pts]
    n = len(pts)
    rings, side = [], None
    for i, p in enumerate(pts):
        t = (pts[min(i + 1, n - 1)] - pts[max(i - 1, 0)]).normalized()
        if side is None:
            side = t.cross(V(0, 1, 0) if abs(t.y) < 0.9 else V(1, 0, 0)).normalized()
        else:
            side = (side - t * side.dot(t)).normalized()
        up = t.cross(side)
        ring = []
        for j in range(sides):
            a = (j + 0.5 * (i % 2) * twist) * math.tau / sides
            k = 1 + rough * (rng.random() - 0.5) * 2
            ring.append(p + (side * math.cos(a) + up * math.sin(a)) * radii[i] * k)
        rings.append(ring)
    verts, faces, normals = [], [], []
    for i, ring in enumerate(rings):
        for v in ring:
            verts.append(v)
            normals.append((v - pts[i]).normalized())
    for i in range(n - 1):
        for j in range(sides):
            a, b = i * sides + j, i * sides + (j + 1) % sides
            faces.append((a, b, b + sides, a + sides))
    if cap and radii[-1] > 1e-4:
        verts.append(pts[-1])
        normals.append((pts[-1] - pts[-2]).normalized())
        ci = len(verts) - 1
        base = (n - 1) * sides
        for j in range(sides):
            faces.append((base + j, base + (j + 1) % sides, ci))
    soup.mesh(verts, faces, col=col if col is not None else 1.0, slot=slot, normals=normals, flat=flat)


def blade(soup, base, tip, width, rng, col, slot=LEAF, bend=0.35, segs=2, up_normal=True):
    """A grass blade or leaf strip: tapering from `width` at `base` to a point at `tip`, bending over; lit as facing up."""
    base, tip = Vector(base), Vector(tip)
    d = tip - base
    side = d.cross(UP)
    side = side.normalized() if side.length > 1e-6 else V(1, 0, 0)
    mid_pts = []
    for i in range(segs + 1):
        t = i / segs
        p = base + d * t
        p = p + V(d.x, d.y, 0).normalized() * (bend * d.length * t * t) if (d.x or d.y) else p
        p.z -= bend * d.length * 0.5 * t * t
        mid_pts.append(p)
    for i in range(segs):
        w0, w1 = width * (1 - i / segs), width * (1 - (i + 1) / segs)
        a, b = mid_pts[i], mid_pts[i + 1]
        n = UP if up_normal else (b - a).cross(side).normalized()
        if i == segs - 1:
            soup.tri(a - side * w0, a + side * w0, b, col=col, slot=slot, n=n)
        else:
            soup.quad(a - side * w0, a + side * w0, b + side * w1, b - side * w1, col=col, slot=slot, n=n)


# ---------------------------------------------------------------- occlusion

def _hemisphere(n):
    out = []
    for i in range(n):
        z = math.sqrt((i + 0.5) / n)
        a = i * 2.39996
        r = math.sqrt(max(0.0, 1 - z * z))
        out.append(V(math.cos(a) * r, math.sin(a) * r, z))
    return out


RAYS = _hemisphere(24)


def occlude(soup, reach=0.9, floor=0.55, ground=True, power=1.0, slots=None):
    """Multiply every vertex colour by how open it is to the sky (rays into its hemisphere against the whole model and the ground).
    `floor` = the darkest an occluded vertex gets; `slots` limits it to those slots."""
    verts = list(soup.P)
    polys = [(i, i + 1, i + 2) for i in range(0, len(verts), 3)]
    if ground:
        g = len(verts)
        verts += [V(-40, -40, -0.004), V(40, -40, -0.004), V(40, 40, -0.004), V(-40, 40, -0.004)]
        polys += [(g, g + 1, g + 2), (g, g + 2, g + 3)]
    tree = BVHTree.FromPolygons(verts, polys)
    cache = {}
    for i, (p, n) in enumerate(zip(soup.P, soup.N)):
        if slots is not None and soup.S[i] not in slots:
            continue
        key = (round(p.x, 3), round(p.y, 3), round(p.z, 3), round(n.x, 1), round(n.y, 1), round(n.z, 1))
        if key not in cache:
            rot = UP.rotation_difference(n).to_matrix()
            hit = 0.0
            for r in RAYS:
                loc, _, _, dist = tree.ray_cast(p + n * 0.02, rot @ r, reach)
                if loc is not None:
                    hit += 1 - 0.5 * dist / reach
            cache[key] = max(0.0, 1 - hit / len(RAYS))
        k = floor + (1 - floor) * cache[key] ** power
        soup.C[i] = tuple(c * k for c in soup.C[i])


# ---------------------------------------------------------------- writing and looking

def to_game(v):
    return (v.x, v.z, -v.y)


def write_pack(path, parts, gz=False):
    """Parts (name -> Soup) as an IMSH v1 pack: per vertex position, normal, slot, 0, colour x 200 (the same as camp_models.write_pack)."""
    raw = bytearray(b"IMSH" + struct.pack("<II", 1, len(parts)))
    for name, soup in parts.items():
        nb = name.encode()
        raw += struct.pack("<H", len(nb)) + nb + struct.pack("<I", len(soup.P))
        for p, n, c, s in zip(soup.P, soup.N, soup.C, soup.S):
            gp, gn = to_game(p), to_game(n)
            raw += struct.pack("<8f4B", gp[0], gp[1], gp[2], gn[0], gn[1], gn[2], float(s), 0.0,
                               *[max(0, min(255, int(round(k * 200)))) for k in c], 255)
    open(path, "wb").write(gzip.compress(bytes(raw), 9, mtime=0) if gz else bytes(raw))


def _lin(c):
    return c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4


SLOT_PREVIEW = {LEAF: srgb(70, 112, 48), LEAF2: srgb(112, 144, 58), STONE: srgb(132, 128, 122), STRAW: srgb(204, 182, 112)}


def normalize(soup, slots=(LEAF, LEAF2), target=1.0):
    """Scale the colours of `slots` so their mean grey is `target`: baked occlusion then costs a model its shade, not its brightness."""
    idx = [i for i, s in enumerate(soup.S) if s in slots]
    if not idx:
        return
    mean = sum(sum(soup.C[i]) / 3 for i in idx) / len(idx)
    for i in idx:
        soup.C[i] = tuple(c * target / mean for c in soup.C[i])


def fit(soup, height=None, width=None):
    """Scale a whole soup, about the foot, so it is `height` tall (or `width` across its larger side)."""
    lo, hi = soup.bounds()
    k = height / hi.z if height else width / max(hi.x - lo.x, hi.y - lo.y)
    soup.P = [V(p.x * k, p.y * k, p.z * k) for p in soup.P]


def to_blender(parts, scene, per_row=8, gap=9.0, tints=None, prefix="w_"):
    """Lay each part out in `scene` (a row of `per_row`, `gap` metres apart) with its vertex colours and custom normals, to look at."""
    mat = bpy.data.materials.get("IFW_vcol") or bpy.data.materials.new("IFW_vcol")
    mat.use_nodes = True
    nt = mat.node_tree
    bsdf = next(n for n in nt.nodes if n.type == "BSDF_PRINCIPLED")
    attr = next((n for n in nt.nodes if n.type == "ATTRIBUTE"), None) or nt.nodes.new("ShaderNodeAttribute")
    attr.attribute_name = "col"
    nt.links.new(attr.outputs["Color"], bsdf.inputs["Base Color"])
    bsdf.inputs["Roughness"].default_value = 0.9
    made = []
    for k, (name, soup) in enumerate(parts.items()):
        old = bpy.data.objects.get(prefix + name)
        if old:
            bpy.data.objects.remove(old, do_unlink=True)
        me = bpy.data.meshes.new(prefix + name)
        co = [tuple(p) for p in soup.P]
        me.from_pydata(co, [], [(i, i + 1, i + 2) for i in range(0, len(co), 3)])
        me.materials.append(mat)
        for poly in me.polygons:
            poly.use_smooth = True      # custom normals only show on smooth faces
        try:
            me.normals_split_custom_set([tuple(n) for n in soup.N])
        except Exception:
            pass
        col = me.color_attributes.new("col", "FLOAT_COLOR", "POINT")
        for i, (c, s) in enumerate(zip(soup.C, soup.S)):
            t = (tints or SLOT_PREVIEW).get(s)
            rgb = tuple(c[j] * t[j] for j in range(3)) if t else tuple(min(1.0, k) for k in c)
            col.data[i].color = (_lin(rgb[0]), _lin(rgb[1]), _lin(rgb[2]), 1)
        ob = bpy.data.objects.new(prefix + name, me)
        ob.location = ((k % per_row) * gap, -(k // per_row) * gap, 0)
        scene.collection.objects.link(ob)
        made.append(ob)
    return made


def stage(name="IF_world"):
    """A preview scene: a green ground, a warm sun, a sky; made once and made current."""
    scene = bpy.data.scenes.get(name) or bpy.data.scenes.new(name)
    if not scene.world:
        w = bpy.data.worlds.new(name + "_sky")
        w.use_nodes = True
        bg = next(n for n in w.node_tree.nodes if n.type == "BACKGROUND")
        bg.inputs[0].default_value = (0.42, 0.52, 0.66, 1)
        bg.inputs[1].default_value = 1.1
        scene.world = w
    if not bpy.data.objects.get(name + "_sun"):
        sun = bpy.data.lights.new(name + "_sun", "SUN")
        sun.energy = 3.2
        sun.color = (1.0, 0.92, 0.80)
        so = bpy.data.objects.new(name + "_sun", sun)
        so.rotation_euler = (math.radians(52), math.radians(8), math.radians(-35))
        scene.collection.objects.link(so)
    if not bpy.data.objects.get(name + "_ground"):
        me = bpy.data.meshes.new(name + "_ground")
        me.from_pydata([(-200, -200, -0.01), (200, -200, -0.01), (200, 200, -0.01), (-200, 200, -0.01)], [], [(0, 1, 2, 3)])
        gm = bpy.data.materials.get("IFW_ground") or bpy.data.materials.new("IFW_ground")
        gm.use_nodes = True
        next(n for n in gm.node_tree.nodes if n.type == "BSDF_PRINCIPLED").inputs["Base Color"].default_value = (0.13, 0.19, 0.06, 1)
        me.materials.append(gm)
        scene.collection.objects.link(bpy.data.objects.new(name + "_ground", me))
    for eng in ("BLENDER_EEVEE", "BLENDER_EEVEE_NEXT", "BLENDER_WORKBENCH"):
        try:
            scene.render.engine = eng
            break
        except TypeError:
            continue
    try:
        bpy.context.window.scene = scene
    except Exception:
        pass
    return scene


def clear(scene, prefix="w_"):
    for ob in list(scene.collection.objects):
        if ob.name.startswith(prefix):
            bpy.data.objects.remove(ob, do_unlink=True)

"""Brevon hero models: the whole roster of docs/pre-demo/TROOP_DESIGN.md, for the owner to audit.

Run inside Blender (live through the MCP, or `blender -b -P tools/blender/hero_brevon.py -- <outdir>`).
Builds its own scene "Brevon Heroes" and touches no other. `render_all(outdir)` writes one PNG a unit and a gear sheet.

Z is up, a figure faces -Y, so its right hand is at -X. Chunky proportions on purpose: big heads, thick limbs.
These are audit models, not yet game parts.
"""
import math, os, random, sys
import bpy, bmesh
from mathutils import Vector, Matrix, Euler

SCENE = "Brevon Heroes"
V = lambda x, y, z: Vector((x, y, z))
rng = random.Random(11)


# ---------------------------------------------------------------- scene and materials

def lin(hexcol):
    f = lambda c: c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4
    return tuple(f(int(hexcol[i:i + 2], 16) / 255) for i in (0, 2, 4)) + (1.0,)


#          name        colour    metal  rough  bump(scale, strength, kind)
PALETTE = {
    "blue":      ("24539c", 0.0, 0.80, (90, 0.12, "noise")),
    "bluedeep":  ("173561", 0.0, 0.80, (90, 0.12, "noise")),
    "white":     ("e6e0cd", 0.0, 0.80, (90, 0.10, "noise")),
    "linen":     ("b3a27e", 0.0, 0.92, (70, 0.25, "noise")),
    "drab":      ("6f6350", 0.0, 0.92, (70, 0.25, "noise")),
    "steel":     ("b9c0c8", 0.85, 0.34, (40, 0.03, "noise")),
    "steeldark": ("737a84", 0.85, 0.42, (40, 0.05, "noise")),
    "polish":    ("dde3ea", 0.90, 0.22, None),
    "mail":      ("8c929b", 0.70, 0.50, (62, 0.85, "voronoi")),
    "gold":      ("e8b33c", 0.90, 0.28, (30, 0.03, "noise")),
    "golddeep":  ("b07c1f", 0.90, 0.38, None),
    "leather":   ("6b3f22", 0.0, 0.65, (55, 0.18, "noise")),
    "leatherdk": ("3a2315", 0.0, 0.65, (55, 0.18, "noise")),
    "wood":      ("8a5c31", 0.0, 0.70, (24, 0.20, "noise")),
    "skin":      ("dba37c", 0.0, 0.62, None),
    "lip":       ("a8654f", 0.0, 0.60, None),
    "eye":       ("1b1512", 0.0, 0.30, None),
    "hair":      ("5a3a1f", 0.0, 0.75, (60, 0.35, "noise")),
    "black":     ("0d0d10", 0.0, 0.90, None),
    "red":       ("b3221a", 0.0, 0.70, (90, 0.10, "noise")),
    "bay":       ("7a4326", 0.0, 0.72, (35, 0.08, "noise")),
    "chestnut":  ("96522a", 0.0, 0.72, (35, 0.08, "noise")),
    "dapple":    ("b9b5ae", 0.0, 0.72, (14, 0.10, "noise")),
    "blackcoat": ("2b2522", 0.0, 0.65, (35, 0.08, "noise")),
    "white_h":   ("e4ded2", 0.0, 0.70, (35, 0.08, "noise")),
    "mane":      ("241811", 0.0, 0.80, (60, 0.35, "noise")),
    "hoof":      ("2a211b", 0.0, 0.50, None),
    "slate":     ("2e63a8", 0.1, 0.55, (40, 0.15, "noise")),
    "slate2":    ("224a82", 0.1, 0.55, (40, 0.15, "noise")),
    "plinth":    ("3a3d44", 0.0, 0.85, (18, 0.20, "noise")),
}


def mat(name):
    key = "BH_" + name
    m = bpy.data.materials.get(key)
    if m:
        return m
    m = bpy.data.materials.new(key)
    m.use_nodes = True
    nt = m.node_tree
    b = next(n for n in nt.nodes if n.type == "BSDF_PRINCIPLED")
    if name in ("aura", "glow"):
        b.inputs["Base Color"].default_value = lin("ffd46a")
        b.inputs["Emission Color"].default_value = lin("ffc23a")
        b.inputs["Emission Strength"].default_value = 2.6 if name == "glow" else 1.7
        if name == "aura":
            b.inputs["Alpha"].default_value = 0.42
            m.surface_render_method = "BLENDED"
        return m
    colour, metal, rough, bump = PALETTE[name]
    b.inputs["Base Color"].default_value = lin(colour)
    b.inputs["Metallic"].default_value = metal
    b.inputs["Roughness"].default_value = rough
    if bump:
        scale, strength, kind = bump
        co = nt.nodes.new("ShaderNodeTexCoord")
        tex = nt.nodes.new("ShaderNodeTexVoronoi" if kind == "voronoi" else "ShaderNodeTexNoise")
        tex.inputs["Scale"].default_value = scale
        bp = nt.nodes.new("ShaderNodeBump")
        bp.inputs["Strength"].default_value = strength
        bp.inputs["Distance"].default_value = 0.012 if kind == "voronoi" else 0.006
        nt.links.new(co.outputs["Object"], tex.inputs["Vector"])
        nt.links.new(tex.outputs[0], bp.inputs["Height"])
        nt.links.new(bp.outputs["Normal"], b.inputs["Normal"])
    return m


CUR = None  # the collection being built into


def mesh(verts, faces, mats, face_mat=None, bevel=0.0, solid=0.0, smooth=40, name="p"):
    mats = [mats] if isinstance(mats, str) else mats
    me = bpy.data.meshes.new("BH_" + name)
    me.from_pydata([tuple(v) for v in verts], [], faces)
    for m in mats:
        me.materials.append(mat(m))
    if face_mat:
        for p, i in zip(me.polygons, face_mat):
            p.material_index = i
    bm = bmesh.new()
    bm.from_mesh(me)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(me)
    bm.free()
    for p in me.polygons:
        p.use_smooth = True
    me.set_sharp_from_angle(angle=math.radians(smooth))
    o = bpy.data.objects.new("BH_" + name, me)
    CUR.objects.link(o)
    if solid:
        s = o.modifiers.new("solid", "SOLIDIFY")
        s.thickness, s.offset = solid, 0
    if bevel:
        b = o.modifiers.new("bevel", "BEVEL")
        b.width, b.segments, b.limit_method = bevel, 2, "ANGLE"
        b.angle_limit = math.radians(35)
    return o


def loft(rings, m, cap0=True, cap1=True, closed=True, **kw):
    n = len(rings[0])
    verts = [v for r in rings for v in r]
    faces = []
    for i in range(len(rings) - 1):
        for k in range(n if closed else n - 1):
            j = (k + 1) % n
            faces.append((i * n + k, i * n + j, (i + 1) * n + j, (i + 1) * n + k))
    if cap0:
        faces.append(tuple(range(n))[::-1])
    if cap1:
        faces.append(tuple((len(rings) - 1) * n + k for k in range(n)))
    return mesh(verts, faces, m, **kw)


def ell(c, u, v, ru, rv, n=20, power=1.0):
    """A ring of points; power < 1 squares it off."""
    out = []
    for k in range(n):
        a = k * math.tau / n
        ca, sa = math.cos(a), math.sin(a)
        ca, sa = math.copysign(abs(ca) ** power, ca), math.copysign(abs(sa) ** power, sa)
        out.append(c + u * (ca * ru) + v * (sa * rv))
    return out


def column(stations, m, power=0.8, n=24, **kw):
    """A vertical loft: stations of (z, half width, half depth, y centre, x centre)."""
    rings = []
    for s in stations:
        z, rx, ry = s[:3]
        cy = s[3] if len(s) > 3 else 0.0
        cx = s[4] if len(s) > 4 else 0.0
        rings.append(ell(V(cx, cy, z), V(1, 0, 0), V(0, 1, 0), rx, ry, n, power))
    return loft(rings, m, **kw)


def tube(pts, radii, m, n=14, power=1.0, flat=1.0, **kw):
    """A limb or shaft through points, with a radius at each."""
    pts = [Vector(p) for p in pts]
    radii = radii if isinstance(radii, (list, tuple)) else [radii] * len(pts)
    rings, u = [], None
    for i, p in enumerate(pts):
        t = (pts[min(i + 1, len(pts) - 1)] - pts[max(i - 1, 0)]).normalized()
        if u is None:
            u = t.cross(V(0, 0, 1) if abs(t.z) < 0.9 else V(0, 1, 0)).normalized()
        else:
            u = (u - t * u.dot(t)).normalized()
        rings.append(ell(p, u, t.cross(u).normalized(), radii[i], radii[i] * flat, n, power))
    return loft(rings, m, **kw)


def lathe(profile, m, c=V(0, 0, 0), n=32, sx=1.0, sy=1.0, a0=0.0, a1=math.tau, **kw):
    """Turn (radius, height) pairs round Z. Angle 0 is the front (-Y)."""
    full = abs(a1 - a0 - math.tau) < 1e-6
    steps = n if full else n + 1
    rings = []
    for r, z in profile:
        r = max(r, 0.0015)
        ring = []
        for k in range(steps):
            a = a0 + (a1 - a0) * k / n
            ring.append(c + V(math.sin(a) * r * sx, -math.cos(a) * r * sy, z))
        rings.append(ring)
    return loft(rings, m, cap0=False, cap1=False, closed=full, **kw)


def ball(c, rx, ry, rz, m, n=20, rings=12, **kw):
    prof = [(math.sin(math.pi * i / rings), -math.cos(math.pi * i / rings) * rz) for i in range(rings + 1)]
    out = [ell(Vector(c) + V(0, 0, z), V(1, 0, 0), V(0, 1, 0), max(r, 0.02) * rx, max(r, 0.02) * ry, n) for r, z in prof]
    return loft(out, m, **kw)


def box(c, size, m, rot=(0, 0, 0), bevel=0.012, **kw):
    hx, hy, hz = (s / 2 for s in size)
    M = Euler(rot).to_matrix()
    verts = [Vector(c) + M @ V(x, y, z) for z in (-hz, hz) for y in (-hy, hy) for x in (-hx, hx)]
    faces = [(0, 2, 3, 1), (4, 5, 7, 6), (0, 1, 5, 4), (2, 6, 7, 3), (0, 4, 6, 2), (1, 3, 7, 5)]
    return mesh(verts, faces, m, bevel=min(bevel, min(size) * 0.4), **kw)


def slab(outline, thick, m, at=V(0, 0, 0), u=V(1, 0, 0), w=V(0, 0, 1), bevel=0.004, **kw):
    """A flat shape cut from (u, w) points and given a thickness."""
    nrm = u.cross(w).normalized()
    n = len(outline)
    verts = [at + u * a + w * b + nrm * s for s in (-thick / 2, thick / 2) for a, b in outline]
    faces = [tuple(range(n))[::-1], tuple(range(n, 2 * n))]
    faces += [(k, (k + 1) % n, (k + 1) % n + n, k + n) for k in range(n)]
    return mesh(verts, faces, m, bevel=bevel, **kw)


def place(objs, at, direction=V(0, 0, 1), face=V(0, -1, 0)):
    """Move parts built at the origin (length along +Z, face -Y) to a hand."""
    z = Vector(direction).normalized()
    y = -(Vector(face) - z * Vector(face).dot(z)).normalized()
    x = y.cross(z)
    M = Matrix.Translation(Vector(at)) @ Matrix((x, y, z)).transposed().to_4x4()
    for o in objs:
        o.matrix_world = M @ o.matrix_world
    return objs


def gather(fn, *a, **kw):
    before = set(CUR.objects)
    fn(*a, **kw)
    return [o for o in CUR.objects if o not in before]


def move(objs, by):
    """Shift parts. By matrix_world, which holds before the scene is ever evaluated (`location` does not)."""
    for o in objs:
        o.matrix_world = Matrix.Translation(by) @ o.matrix_world


def bell_shape(c, h, m, thick=0.012, face=V(0, -1, 0)):
    """Brevon's badge: a bell in relief."""
    w = V(0, 0, 1)
    u = w.cross(-face).normalized() if abs(face.z) < 0.9 else V(1, 0, 0)
    pts = [(-0.50, -0.28), (0.50, -0.28), (0.34, -0.12), (0.29, 0.24), (0.15, 0.40), (0.0, 0.45), (-0.15, 0.40), (-0.29, 0.24), (-0.34, -0.12)]
    slab([(a * h, b * h) for a, b in pts], thick, m, c, u, w)
    ball(c + V(0, 0, -0.38 * h), 0.12 * h, 0.04, 0.10 * h, m, 10, 6)
    ball(c + V(0, 0, 0.50 * h), 0.09 * h, 0.03, 0.08 * h, m, 10, 6)


# ---------------------------------------------------------------- weapons (grip at the origin, tip up +Z)

def shaft(z0, z1, r=0.022, m="wood"):
    tube([V(0, 0, z0), V(0, 0, (z0 + z1) / 2), V(0, 0, z1)], r, m, n=10, bevel=0.003)


def leaf(z0, length, width, m="steel", thick=0.028):
    zs = [0, 0.12, 0.32, 0.62, 0.85, 1.0]
    ws = [0.35, 0.80, 1.0, 0.66, 0.30, 0.01]
    rings = [[V(width * w, 0, z0 + length * z), V(0, -thick * w * 0.6 - 0.001, z0 + length * z), V(-width * w, 0, z0 + length * z), V(0, thick * w * 0.6 + 0.001, z0 + length * z)] for z, w in zip(zs, ws)]
    loft(rings, m, smooth=15)


def levy_spear():
    shaft(-1.02, 1.02)
    tube([V(0, 0, 0.98), V(0, 0, 1.10)], [0.03, 0.022], "steeldark")
    leaf(1.08, 0.24, 0.045, "steeldark")
    for z in (-0.04, 0.04):
        tube([V(0, 0, z - 0.03), V(0, 0, z + 0.03)], 0.027, "leatherdk")


def winged_spear(fine=True):
    shaft(-1.02, 1.00)
    tube([V(0, 0, 0.94), V(0, 0, 1.12)], [0.036, 0.024], "steel", bevel=0.003)
    leaf(1.10, 0.36, 0.062)
    for s in (-1, 1):
        slab([(0, 0.99), (s * 0.11, 1.05), (s * 0.115, 1.09), (s * 0.06, 1.065), (0, 1.055)], 0.022, "steel")
    for z in (-0.95, 0.93):
        tube([V(0, 0, z - 0.025), V(0, 0, z + 0.025)], 0.031, "gold" if fine else "steeldark")
    tube([V(0, 0, -0.12), V(0, 0, 0.12)], 0.027, "bluedeep")


def falchion(heavy=False):
    k = 1.15 if heavy else 1.0
    tube([V(0, 0, -0.09), V(0, 0, 0.07)], 0.025, "leatherdk")
    for i in range(4):
        tube([V(0, 0, -0.07 + i * 0.038), V(0, 0, -0.055 + i * 0.038)], 0.029, "leather")
    ball(V(0, 0, -0.115), 0.038, 0.030, 0.038, "gold" if heavy else "steel")
    box(V(0, 0, 0.085), (0.19 * k, 0.045, 0.032), "gold" if heavy else "steeldark")
    pts = [(-0.028, 0.09), (0.028, 0.09), (0.040, 0.36), (0.078, 0.56), (0.094, 0.66), (0.036, 0.74), (-0.020, 0.78), (-0.042, 0.64), (-0.032, 0.30)]
    slab([(a * k, 0.09 + (b - 0.09) * k) for a, b in pts], 0.022, "steel", bevel=0.008)
    slab([(-0.008, 0.14), (0.008, 0.14), (0.004, 0.52 * k), (-0.014, 0.52 * k)], 0.028, "steeldark")


def crossbow(heavy=False):
    """Stock along +Z (the way the bolt flies), the bow across X."""
    k = 1.22 if heavy else 1.0
    slab([(-0.034, -0.34), (0.034, -0.34), (0.026, -0.12), (0.032, 0.34 * k), (-0.032, 0.34 * k), (-0.026, -0.12)], 0.062, "wood", bevel=0.012)
    bow_m = "steel" if heavy else "leatherdk"
    tips = [V(s * 0.30 * k, 0, 0.19 * k) for s in (-1, 1)]
    pts = [tips[0], V(-0.18 * k, -0.005, 0.30 * k), V(0, -0.01, 0.35 * k), V(0.18 * k, -0.005, 0.30 * k), tips[1]]
    tube(pts, [0.013, 0.024 * k, 0.032 * k, 0.024 * k, 0.013], bow_m, flat=0.65)
    nock = V(0, -0.034, 0.02)
    for t in tips:
        tube([t, nock], 0.0045, "linen", n=6)
    tube([V(0, -0.045, 0.0), V(0, -0.045, 0.46 * k)], 0.009, "wood", n=8)
    leaf_pts = [V(0, -0.045, 0.46 * k), V(0, -0.045, 0.53 * k)]
    tube(leaf_pts, [0.019, 0.002], "steeldark", n=6)
    ring = [V(math.sin(a) * 0.075, 0, 0.40 * k + (1 - math.cos(a)) * 0.055) for a in (math.radians(d) for d in range(-90, 271, 30))]
    tube(ring, 0.011, "steeldark", n=8)
    box(V(0, 0.045, -0.05), (0.016, 0.03, 0.17), "steeldark")
    for z in (0.30 * k, 0.05):
        box(V(0, 0, z), (0.08, 0.075, 0.025), "gold" if heavy else "steeldark")


def flag(pts_fn, m_fn, cols=14, rows=8, wave=0.035):
    """A cloth flying to -X: pts_fn(u, v) -> (x, z); m_fn(u, v) -> material index into the list."""
    verts, faces, fm = [], [], []
    for j in range(rows + 1):
        for i in range(cols + 1):
            u, v = i / cols, j / rows
            x, z = pts_fn(u, v)
            verts.append(V(x, math.sin(u * 7.0 + v * 1.5) * wave * u, z))
    names, idx = [], {}
    for j in range(rows):
        for i in range(cols):
            a = j * (cols + 1) + i
            faces.append((a, a + 1, a + cols + 2, a + cols + 1))
            name = m_fn((i + 0.5) / cols, (j + 0.5) / rows)
            if name not in idx:
                idx[name] = len(names)
                names.append(name)
            fm.append(idx[name])
    mesh(verts, faces, names, fm, solid=0.008, smooth=60)


def lance(kind="plain"):
    gilt = kind == "oriflamme"
    body = "gold" if gilt else ("white" if kind == "knight" else "wood")
    tube([V(0, 0, -0.95), V(0, 0, -0.55), V(0, 0, -0.20), V(0, 0, 0.18), V(0, 0, 0.5), V(0, 0, 1.75)], [0.02, 0.032, 0.026, 0.045, 0.030, 0.018], body, n=12)
    lathe([(0.026, 0.10), (0.095, 0.15), (0.07, 0.19), (0.03, 0.22)], "gold" if gilt or kind == "knight" else "steeldark")
    if kind == "knight":
        for z in (0.45, 0.75, 1.05, 1.35):
            tube([V(0, 0, z), V(0, 0, z + 0.12)], 0.031 - (z - 0.45) * 0.008, "blue")
    leaf(1.74, 0.27, 0.05, "gold" if gilt else "steel")
    tube([V(0, 0, -0.07), V(0, 0, 0.07)], 0.036, "leatherdk")
    if kind == "pennant" or kind == "knight":
        flag(lambda u, v: (-0.02 - u * 0.52, 1.46 + v * 0.26 + u * (0.5 - v) * 0.20 if u < 0.62 else 1.46 + v * 0.26 + u * (0.5 - v) * 0.20 + (u - 0.62) * (v - 0.5) * 0.55),
             lambda u, v: "blue" if v > 0.5 else "white")
    if gilt:
        def shape(u, v):
            tails = abs(math.sin(v * math.pi * 3))
            length = 0.58 + (0.34 * tails if u > 0 else 0)
            return (-0.02 - u * length, 1.05 + v * 0.64 - u * 0.10)
        flag(shape, lambda u, v: "gold" if v > 0.9 or v < 0.1 or u < 0.07 else ("gold" if abs(u - 0.38) / 0.2 + abs(v - 0.5) / 0.28 < 1 else "red"), 22, 18, 0.06)
        ball(V(0, 0, 2.05), 0.032, 0.032, 0.045, "glow")


# ---------------------------------------------------------------- shields (centred, face -Y)

def wall_shield(w=0.27, h=0.84, rim="steel", band=True, emblem="gold", field="blue"):
    """Brevon's wall shield: flat head and foot so a rank of them closes up."""
    cols, rows = 14, 20
    front, back, fm, faces = [], [], [], []
    curve = lambda x: x * x * 0.9
    for j in range(rows + 1):
        z = -h / 2 + h * j / rows
        for i in range(cols + 1):
            x = -w + 2 * w * i / cols
            front.append(V(x, curve(x) - 0.035, z))
            back.append(V(x, curve(x) - 0.002, z))
    n = len(front)
    names = [field, "white", "wood"]
    for j in range(rows):
        for i in range(cols):
            a = j * (cols + 1) + i
            q = (a, a + 1, a + cols + 2, a + cols + 1)
            faces.append(q)
            fm.append(1 if band and 7 <= j <= 9 else 0)
            faces.append(tuple(k + n for k in q[::-1]))
            fm.append(2)
    edge = [i for i in range(cols + 1)] + [j * (cols + 1) + cols for j in range(1, rows + 1)] + [rows * (cols + 1) + i for i in range(cols - 1, -1, -1)] + [j * (cols + 1) for j in range(rows - 1, 0, -1)]
    for k, a in enumerate(edge):
        b = edge[(k + 1) % len(edge)]
        faces.append((a, b, b + n, a + n))
        fm.append(2)
    mesh(front + back, faces, names, fm, smooth=50)
    loop = [front[a] + V(0, -0.004, 0) for a in edge]
    tube(loop + loop[:2], 0.017, rim, n=8, cap0=False, cap1=False)
    for a in edge[::5]:
        ball(front[a] + V(0, -0.022, 0), 0.011, 0.011, 0.011, rim, 8, 6)
    if emblem:
        bell_shape(V(0, -0.050, h * 0.20), h * 0.23, emblem)


def rider_shield(rim="steel", emblem="gold", split=False):
    cols, rows = 12, 14
    def half(t):  # half width, top (t=1) to point (t=0)
        return 0.22 * (1.0 if t > 0.62 else math.sin(t / 0.62 * math.pi / 2) ** 0.8 + 0.001)
    front, faces, fm = [], [], []
    for j in range(rows + 1):
        t = j / rows
        for i in range(cols + 1):
            x = half(t) * (-1 + 2 * i / cols)
            front.append(V(x, x * x * 1.3 - 0.03, -0.30 + 0.58 * t))
    for j in range(rows):
        for i in range(cols):
            a = j * (cols + 1) + i
            faces.append((a, a + 1, a + cols + 2, a + cols + 1))
            fm.append(1 if split and (i < cols / 2) != (j >= rows * 0.55) else 0)
    mesh(front, faces, ["blue", "white"], fm, solid=0.026, smooth=50)
    edge = [i for i in range(cols + 1)] + [j * (cols + 1) + cols for j in range(1, rows + 1)] + [rows * (cols + 1) + i for i in range(cols - 1, -1, -1)] + [j * (cols + 1) for j in range(rows - 1, 0, -1)]
    loop = [front[a] + V(0, -0.012, 0) for a in edge]
    tube(loop + loop[:2], 0.015, rim, n=8, cap0=False, cap1=False)
    if emblem:
        bell_shape(V(0, -0.055, 0.07), 0.17, emblem)


def pavise(big=False):
    """A crossbowman's cover, painted as a blue slate roof."""
    w, h = (0.34, 1.12) if big else (0.28, 0.84)
    base = -h / 2
    outline = [(-w, base), (w, base), (w, h / 2 - 0.20), (0, h / 2 + 0.02), (-w, h / 2 - 0.20)]
    slab(outline, 0.045, "wood", bevel=0.012)
    row_h, tile = 0.105, w * 2 / 5
    top = h / 2 - 0.10
    r = 0
    z = base + 0.03
    while z < top:
        shift = tile / 2 if r % 2 else 0
        for i in range(-3, 4):
            cx = i * tile + shift
            limit = w - 0.02 if z < h / 2 - 0.24 else (w - 0.02) * max(0, (h / 2 - 0.02 - z) / 0.22)
            lo, hi = max(cx - tile * 0.47, -limit), min(cx + tile * 0.47, limit)
            if hi - lo < 0.03:
                continue
            mid, rad = (lo + hi) / 2, (hi - lo) / 2
            pts = [(lo, z + row_h), (lo, z + 0.035), (mid - rad * 0.6, z + 0.008), (mid, z), (mid + rad * 0.6, z + 0.008), (hi, z + 0.035), (hi, z + row_h)]
            slab(pts, 0.014, "slate" if (r + i) % 3 else "slate2", at=V(0, -0.030 - r % 2 * 0.002, 0))
        z += row_h * 0.86
        r += 1
    rim = [V(a, -0.030, b) for a, b in outline]
    tube(rim + rim[:2], 0.020, "steeldark" if not big else "steel", n=8, cap0=False, cap1=False)
    ball(V(0, -0.058, h * 0.12), 0.095, 0.03, 0.095, "white", 20, 10)
    bell_shape(V(0, -0.092, h * 0.12), 0.115, "gold")


# ---------------------------------------------------------------- heads and helms (head centre at origin)

def head(hair=True, beard=None):
    ball(V(0, 0, 0), 0.150, 0.150, 0.165, "skin", 28, 18)
    ball(V(0, -0.025, -0.075), 0.115, 0.115, 0.085, "skin", 24, 12)
    for s in (-1, 1):
        ball(V(s * 0.054, -0.140, 0.004), 0.021, 0.012, 0.024, "eye", 12, 8)
        ball(V(s * 0.047, -0.153, 0.013), 0.006, 0.004, 0.006, "white", 8, 6)
        box(V(s * 0.056, -0.146, 0.043), (0.062, 0.018, 0.017), "hair", rot=(0, s * 0.14, 0))
        ball(V(s * 0.150, 0.0, -0.01), 0.024, 0.030, 0.042, "skin", 12, 8)
    tube([V(0, -0.146, 0.012), V(0, -0.175, -0.033)], [0.015, 0.027], "skin", n=12)
    ball(V(0, -0.175, -0.036), 0.027, 0.022, 0.021, "skin", 12, 8)
    box(V(0, -0.141, -0.079), (0.058, 0.012, 0.012), "lip")
    if hair:
        ball(V(0, 0.035, 0.040), 0.163, 0.150, 0.150, "hair", 28, 14)
    if beard == "short":
        lathe([(0.02, -0.165), (0.095, -0.150), (0.135, -0.095), (0.140, -0.055)], "hair", a0=-1.35, a1=1.35, n=18, sy=1.08, solid=0.02)
    if beard in ("short", "moustache"):
        for s in (-1, 1):
            tube([V(0, -0.160, -0.062), V(s * 0.042, -0.152, -0.070), V(s * 0.072, -0.130, -0.095)], [0.017, 0.016, 0.004], "hair", n=8)


def coif(m="mail"):
    """Cloth or mail round the face and down over the shoulders."""
    lathe([(0.168, -0.12), (0.172, 0.0), (0.162, 0.08), (0.12, 0.14), (0.0, 0.17)], m, a0=0.95, a1=math.tau - 0.95, c=V(0, 0.005, 0.01), solid=0.012)
    lathe([(0.30, -0.27), (0.235, -0.215), (0.150, -0.150), (0.130, -0.115), (0.152, -0.075)], m, sy=0.80, solid=0.014)
    ball(V(0, 0.02, 0.095), 0.165, 0.158, 0.095, m)


def hood():
    lathe([(0.175, -0.12), (0.185, 0.0), (0.175, 0.09), (0.125, 0.165), (0.0, 0.19)], "blue", a0=0.80, a1=math.tau - 0.80, c=V(0, 0.01, 0.015), solid=0.018)
    tube([V(0, 0.10, 0.13), V(0, 0.22, 0.07), V(0, 0.25, -0.08), V(0, 0.235, -0.20)], [0.095, 0.055, 0.028, 0.006], "blue")
    lathe([(0.31, -0.29), (0.255, -0.225), (0.165, -0.150), (0.145, -0.105)], "blue", sy=0.82, solid=0.020)
    for k in range(18):
        a = k * math.tau / 18
        slab([(-0.045, 0.012), (0.045, 0.012), (0, -0.055)], 0.012, "bluedeep", at=V(math.sin(a) * 0.30, -math.cos(a) * 0.246, -0.29),
             u=V(math.cos(a), math.sin(a), 0), w=V(0, 0, 1))


def bell_helm(brim=0.225, band="blue", knob=True, m="steel", guard=None):
    """The faction's shape: a bell, flaring at the brim."""
    z = 0.050
    prof = [(brim, z - 0.012), (brim - 0.008, z + 0.006), (0.196, z + 0.040), (0.178, z + 0.080), (0.168, z + 0.135), (0.142, z + 0.185), (0.098, z + 0.220), (0.045, z + 0.238), (0.0, z + 0.242)]
    lathe(prof, m, n=40)
    lathe([(0.150, z + 0.004), (brim - 0.004, z - 0.014)], "steeldark", n=40)
    lathe([(brim, z - 0.014), (brim + 0.010, z - 0.004), (brim - 0.006, z + 0.008)], "gold" if band == "gold" else m, n=40)
    if band:
        lathe([(0.193, z + 0.046), (0.185, z + 0.082)] if brim < 0.26 else [(0.200, z + 0.050), (0.186, z + 0.086)], band, n=40, sx=1.025, sy=1.025)
        for k in range(10):
            a = k * math.tau / 10
            ball(V(math.sin(a) * 0.196, -math.cos(a) * 0.196, z + 0.062), 0.010, 0.010, 0.010, "gold" if band != "gold" else "steel", 8, 6)
    if knob:
        lathe([(0.030, z + 0.235), (0.022, z + 0.255), (0.036, z + 0.275), (0.028, z + 0.300), (0.0, z + 0.308)], "gold", n=16)
    if guard == "cheeks":
        for s in (-1, 1):
            lathe([(0.150, -0.130), (0.178, -0.040), (0.185, 0.055)], m, a0=s * 0.75 - 0.32, a1=s * 0.75 + 0.32, n=8, solid=0.016)
        lathe([(0.20, -0.14), (0.17, -0.06), (0.182, 0.055)], m, a0=1.35, a1=math.tau - 1.35, n=24, solid=0.012)
    if guard == "bevor":
        lathe([(0.215, -0.20), (0.170, -0.14), (0.180, -0.075), (0.178, -0.045)], m, a0=-2.0, a1=2.0, n=28, solid=0.016)
        lathe([(0.20, -0.14), (0.17, -0.06), (0.182, 0.055)], m, a0=1.9, a1=math.tau - 1.9, n=24, solid=0.012)
        tube([V(0, -0.188, -0.15), V(0, -0.188, -0.05)], 0.008, "steeldark", n=8)


def great_helm(gilt=False, crest=False, visor_lines=True):
    """A closed bell from chin to crown."""
    m = "gold" if gilt else "polish"
    trim = "polish" if gilt else "gold"
    lathe([(0.235, -0.215), (0.205, -0.175), (0.188, -0.10), (0.186, -0.012)], m, n=40)
    lathe([(0.180, -0.014), (0.180, 0.026)], "black", n=40)
    lathe([(0.188, 0.024), (0.186, 0.095), (0.165, 0.160), (0.118, 0.205), (0.055, 0.230), (0.0, 0.236)], m, n=40)
    for z, r in ((-0.016, 0.192), (0.028, 0.192), (-0.205, 0.232)):
        lathe([(r - 0.004, z - 0.010), (r + 0.006, z), (r - 0.004, z + 0.010)], trim, n=40)
    tube([V(0, -0.205, -0.17), V(0, -0.196, -0.06), V(0, -0.200, 0.03), V(0, -0.188, 0.11), V(0, -0.13, 0.195), V(0, 0, 0.242)], [0.012, 0.014, 0.018, 0.012, 0.011, 0.008], trim, n=8)
    if visor_lines:
        for s in (-1, 1):
            for i in range(3):
                a = s * (0.22 + i * 0.17)
                box(V(math.sin(a) * 0.192, -math.cos(a) * 0.192, -0.085), (0.014, 0.012, 0.062), "black", rot=(0, 0, a))
    lathe([(0.030, 0.230), (0.022, 0.250), (0.036, 0.270), (0.026, 0.295), (0.0, 0.302)], trim, n=16)
    if gilt:
        for s in (-1, 1):
            box(V(s * 0.062, -0.186, 0.006), (0.050, 0.008, 0.012), "glow")
    if crest:
        ys = [(-0.155, 0.20), (-0.185, 0.33), (-0.115, 0.43), (0.015, 0.475), (0.150, 0.445), (0.255, 0.355), (0.315, 0.215), (0.325, 0.060), (0.255, 0.135), (0.180, 0.165), (0.080, 0.230), (-0.050, 0.245)]
        slab(ys, 0.055, "red", u=V(0, 1, 0), w=V(0, 0, 1), bevel=0.018)
        for y0, z0, y1, z1 in ((-0.10, 0.25, -0.13, 0.38), (-0.01, 0.26, -0.01, 0.44), (0.09, 0.25, 0.12, 0.42), (0.16, 0.20, 0.25, 0.32), (0.22, 0.17, 0.29, 0.20)):
            for s in (-1, 1):
                tube([V(s * 0.031, y0, z0), V(s * 0.031, y1, z1)], [0.008, 0.002], "gold", n=6)
        tube([V(0, -0.15, 0.20), V(0, -0.02, 0.24), V(0, 0.12, 0.21), V(0, 0.21, 0.14)], 0.024, "gold", n=10)


HELMS = {
    "hood": lambda: hood(),
    "hedge": lambda: bell_helm(0.215, band=None, knob=False, m="steeldark"),
    "bell": lambda: bell_helm(0.230),
    "bell_bevor": lambda: bell_helm(0.230, guard="bevor"),
    "wide": lambda: bell_helm(0.300, band="blue", knob=False, m="steeldark"),
    "wide_fine": lambda: bell_helm(0.315),
    "bell_cheeks": lambda: bell_helm(0.235, guard="cheeks"),
    "squire": lambda: bell_helm(0.225, band="gold", m="polish", guard="cheeks"),
    "sunsteel": lambda: great_helm(),
    "oriflamme": lambda: great_helm(gilt=True, crest=True),
}


# ---------------------------------------------------------------- bodies

TORSO = [(0.82, 0.165, 0.125), (0.94, 0.170, 0.128), (1.05, 0.190, 0.140), (1.20, 0.235, 0.162), (1.32, 0.248, 0.155), (1.41, 0.215, 0.130), (1.48, 0.095, 0.085)]


def torso_r(z, grow):
    if z <= TORSO[0][0]:
        return TORSO[0][1] + grow, TORSO[0][2] + grow
    for (z0, x0, y0), (z1, x1, y1) in zip(TORSO, TORSO[1:]):
        if z <= z1:
            t = (z - z0) / (z1 - z0)
            return x0 + (x1 - x0) * t + grow, y0 + (y1 - y0) * t + grow
    return TORSO[-1][1] + grow, TORSO[-1][2] + grow


def torso(m, grow=0.0, base=0.0):
    column([(z + base, rx + grow, ry + grow) for z, rx, ry in TORSO], m)


def panel(rows, colour_fn, front=True, grow=0.0, base=0.0, cols=10, hang=0.19):
    """A cloth fall (surcoat or tabard) lying on the body and hanging below the belt."""
    verts, faces, fm, names, idx = [], [], [], [], {}
    s = -1 if front else 1
    for z, half in rows:
        rx, ry = torso_r(z, grow + 0.016)
        for i in range(cols + 1):
            x = -half + 2 * half * i / cols
            if z >= 0.92:
                y = s * ry * max(0.0, 1 - abs(x / rx) ** 2.5) ** 0.4
            else:
                y = s * (hang + grow + (0.92 - z) * 0.16) * (1 - (x / 0.55) ** 2)
            verts.append(V(x, y, z + base))
    for j in range(len(rows) - 1):
        for i in range(cols):
            a = j * (cols + 1) + i
            faces.append((a, a + 1, a + cols + 2, a + cols + 1))
            name = colour_fn((i + 0.5) / cols, (rows[j][0] + rows[j + 1][0]) / 2)
            if name not in idx:
                idx[name] = len(names)
                names.append(name)
            fm.append(idx[name])
    mesh(verts, faces, names, fm, solid=0.014, smooth=60)


SURCOAT = [(1.40, 0.125), (1.32, 0.150), (1.22, 0.160), (1.12, 0.150), (1.02, 0.135), (0.94, 0.135), (0.84, 0.150), (0.72, 0.165), (0.60, 0.178), (0.50, 0.185)]


def surcoat(style="band", grow=0.0, base=0.0, long=True):
    rows = SURCOAT if long else SURCOAT[:8]
    def colour(u, z):
        if z < rows[-1][0] + 0.07:
            return "gold" if style == "royal" else "white"
        if style == "band":
            return "white" if 1.09 < z < 1.18 else "blue"
        if style == "quarter":
            return "blue" if (u < 0.5) == (z > 1.05) else "white"
        if style == "royal":
            return "gold" if u < 0.09 or u > 0.91 else "blue"
        return "blue"
    for front in (True, False):
        panel(rows, colour, front, grow, base)
    if style in ("quarter", "royal"):
        bell_shape(V(0, -torso_r(1.22, grow)[1] - 0.045, 1.22 + base), 0.15 if style == "royal" else 0.12, "gold")


def belt(base=0.0, grow=0.02, m="leatherdk", buckle="gold"):
    rx, ry = torso_r(0.95, grow)
    column([(0.925 + base, rx + 0.012, ry + 0.016), (0.985 + base, rx + 0.012, ry + 0.016)], m, cap0=False, cap1=False, solid=0.012)
    box(V(0.02, -ry - 0.032, 0.955 + base), (0.075, 0.022, 0.065), buckle)
    box(V(0.02, -ry - 0.046, 0.955 + base), (0.034, 0.012, 0.026), m)
    tube([V(0.07, -ry - 0.028, 0.93 + base), V(0.09, -ry - 0.05, 0.78 + base)], [0.020, 0.016], m, flat=0.4)


def skirt(m, z0=0.56, flare=0.07, base=0.0, trim=None):
    st = [(0.96, 0.180, 0.138), (0.80, 0.215, 0.165), (z0, 0.215 + flare, 0.168 + flare * 0.7)]
    column([(z + base, a, b) for z, a, b in st], m, cap0=False, cap1=False, solid=0.016, n=32)
    if trim:
        column([(z0 - 0.004 + base, 0.222 + flare, 0.175 + flare * 0.7), (z0 + 0.045 + base, 0.212 + flare * 0.9, 0.167 + flare * 0.63)], trim, cap0=False, cap1=False, solid=0.012, n=32)


def quilting(base=0.0, m="bluedeep", z1=1.36):
    for k in range(-3, 4):
        for front in (-1, 1):
            pts = []
            for z in (0.62, 0.76, 0.90, 1.02, 1.14, 1.26, z1):
                rx, ry = torso_r(z, 0.026) if z >= 0.9 else (0.215 + (0.9 - z) * 0.2 + 0.016, 0.165 + (0.9 - z) * 0.14 + 0.016)
                x = k * 0.062 * rx / 0.215
                pts.append(V(x, front * ry * max(0.0, 1 - abs(x / rx) ** 2.5) ** 0.4, z + base))
            tube(pts, 0.007, m, n=6)


def hand(at, m, cuff=None, fwd=V(0, -1, 0)):
    at = Vector(at)
    ball(at, 0.058, 0.060, 0.055, m, 16, 10)
    ball(at + V(0, -0.035, 0.030), 0.024, 0.036, 0.022, m, 10, 8)
    if cuff:
        ball(at + V(0, 0.015, 0.0), 0.064, 0.062, 0.060, cuff, 16, 10)


def arm(shoulder, elbow, wrist, style, side):
    s, e, w = Vector(shoulder), Vector(elbow), Vector(wrist)
    mid1, mid2 = s.lerp(e, 0.5), e.lerp(w, 0.45)
    fore_end = e.lerp(w, 0.88)
    upper = {"linen": "linen", "gambeson": "blue", "mail": "mail", "plate": "polish", "gilt": "polish", "coat": "mail"}[style]
    ball(s, 0.095, 0.092, 0.092, upper)
    tube([s, mid1, e], [0.092, 0.086, 0.070], upper)
    tube([e, mid2, fore_end], [0.074, 0.074, 0.052], upper)
    if style == "gambeson":
        for t in (0.3, 0.62):
            p = s.lerp(e, t)
            tube([p, p + (e - s).normalized() * 0.018], 0.093 - t * 0.016, "bluedeep")
        tube([e.lerp(w, 0.62), fore_end], [0.066, 0.060], "leather")
    if style in ("plate", "gilt", "coat"):
        trim = "gold" if style == "gilt" else "steeldark"
        if style == "coat":
            tube([e.lerp(w, 0.2), fore_end], [0.083, 0.062], "steel", bevel=0.004)
        else:
            tube([e.lerp(w, 0.25), fore_end], [0.083, 0.064], "polish", bevel=0.004)
            tube([s.lerp(e, 0.25), s.lerp(e, 0.75)], [0.098, 0.082], "polish", bevel=0.004)
        ball(e, 0.080, 0.080, 0.080, "polish" if style != "coat" else "steel")
        ball(e + V(side * 0.07, 0.01, 0), 0.028, 0.045, 0.045, trim)
        p = e.lerp(w, 0.80)
        tube([p, p + (w - e).normalized() * 0.03], 0.072, trim)
    if style == "linen":
        tube([e.lerp(w, 0.75), fore_end], [0.062, 0.060], "drab")
    glove = {"linen": "skin", "gambeson": "leather", "mail": "leather", "coat": "leatherdk", "plate": "steel", "gilt": "steel"}[style]
    hand(w, glove, cuff="gold" if style == "gilt" else None)


def pauldron(at, side, m="steel", trim="steeldark", size=1.0):
    at = Vector(at)
    tilt = Matrix.Translation(at) @ Euler((0, side * 0.55, 0)).to_matrix().to_4x4()
    parts = []
    for i, (r, dz) in enumerate(((0.130, 0.015), (0.125, -0.035), (0.115, -0.080))):
        prof = [(r, dz), (r * 0.93, dz + 0.045), (r * 0.66, dz + 0.078), (r * 0.3, dz + 0.093), (0.0, dz + 0.097)] if i == 0 else [(r, dz), (r * 0.93, dz + 0.055)]
        parts.append(lathe([(a * size, b * size) for a, b in prof], m, solid=0.012, sy=1.05))
        parts.append(lathe([((r + 0.004) * size, (dz - 0.006) * size), ((r + 0.004) * size, (dz + 0.010) * size)], trim, solid=0.010, sy=1.05))
    for o in parts:
        o.matrix_world = tilt @ o.matrix_world


def leg(hip, knee, ankle, style, side, spur=False):
    h, k, a = Vector(hip), Vector(knee), Vector(ankle)
    thigh = {"linen": "drab", "gambeson": "drab", "mail": "mail", "plate": "polish", "gilt": "polish", "coat": "mail"}[style]
    tube([h, h.lerp(k, 0.45), k], [0.112, 0.103, 0.078], thigh)
    tube([k, k.lerp(a, 0.35), a], [0.082, 0.084, 0.056], thigh)
    if style in ("plate", "gilt"):
        trim = "gold" if style == "gilt" else "steeldark"
        tube([k.lerp(a, 0.12), k.lerp(a, 0.4), a], [0.093, 0.095, 0.068], "polish", bevel=0.004)
        tube([h.lerp(k, 0.25), h.lerp(k, 0.85)], [0.116, 0.094], "polish", bevel=0.004)
    if style in ("plate", "gilt", "coat"):
        trim = "gold" if style == "gilt" else "steeldark"
        ball(k + V(0, -0.03, 0), 0.085, 0.080, 0.082, "polish" if style != "coat" else "steel")
        ball(k + V(side * 0.075, -0.02, 0), 0.025, 0.050, 0.050, trim)
    boot = "polish" if style in ("plate", "gilt") else "leather"
    sole = "steeldark" if style in ("plate", "gilt") else "leatherdk"
    tube([a + (k - a) * (0.55 if boot == "leather" else 0.12), a + V(0, 0, -0.03)], [0.092 if boot == "leather" else 0.072, 0.072], boot)
    if boot == "leather":
        p = a + (k - a) * 0.55
        tube([p, p + (k - a).normalized() * 0.04], 0.102, sole)
    foot = a + V(0, -0.055, -0.052)
    box(foot, (0.135, 0.245, 0.085), boot, bevel=0.038)
    box(foot + V(0, 0, -0.045), (0.142, 0.252, 0.028), sole, bevel=0.010)
    if style == "gilt":
        box(foot + V(0, -0.10, 0.012), (0.12, 0.035, 0.050), "gold", bevel=0.014)
    if spur:
        m = "gold" if style != "linen" else "steel"
        tube([a + V(0, 0.07, -0.04), a + V(0, 0.15, -0.035)], 0.010, m, n=8)
        for i in range(8):
            ang = i * math.tau / 8
            tube([a + V(0, 0.155, -0.035), a + V(0, 0.155 + math.cos(ang) * 0.038, -0.035 + math.sin(ang) * 0.038)], [0.011, 0.001], m, n=6)


def cape(base=0.0, m="blue", length=0.95, trim="gold", back=0.20):
    verts, faces, fm = [], [], []
    cols, rows = 14, 12
    for j in range(rows + 1):
        t = j / rows
        z = 1.42 - length * t
        half = 0.20 + 0.18 * t
        for i in range(cols + 1):
            u = -1 + 2 * i / cols
            y = back * (0.55 + 0.45 * min(1, t * 3)) + t * t * 0.20 - (u * u) * 0.07 + math.sin(u * 8.5) * 0.028 * t
            verts.append(V(u * half, y, z + base))
    for j in range(rows):
        for i in range(cols):
            a = j * (cols + 1) + i
            faces.append((a, a + 1, a + cols + 2, a + cols + 1))
            fm.append(1 if j == rows - 1 or i in (0, cols - 1) else 0)
    mesh(verts, faces, [m, trim], fm, solid=0.016, smooth=60)


def body(kit, base=0.0, mounted=False):
    """Torso and what covers it. `base` lifts it into the saddle."""
    z = lambda a: a + base
    short = mounted
    if kit == "smock":
        torso("linen", 0.005, base)
        skirt("linen", 0.58, 0.05, base, trim="drab")
        belt(base, 0.015, "leather", "steeldark")
        box(V(-0.10, -0.150, z(1.20)), (0.085, 0.012, 0.095), "drab", rot=(0, 0.25, 0))
        box(V(0.19, -0.07, z(0.86)), (0.10, 0.085, 0.13), "leather", bevel=0.03)
    if kit == "gambeson":
        torso("blue", 0.012, base)
        skirt("blue", 0.56 if not short else 0.72, 0.06, base, trim="white")
        quilting(base)
        belt(base, 0.03)
    if kit in ("mail", "mail_long", "mail_heavy", "coat"):
        torso("mail", 0.010, base)
        skirt("mail", {"mail": 0.55, "mail_long": 0.44, "mail_heavy": 0.52, "coat": 0.52}[kit] if not short else 0.70, 0.07, base, trim="steeldark")
        if kit == "coat":
            torso("bluedeep", 0.028, base)
            for row, zz in enumerate((1.00, 1.09, 1.18, 1.27)):
                rx, ry = torso_r(zz, 0.042)
                for i in range(18):
                    a = (i + 0.5 * (row % 2)) * math.tau / 18
                    ball(V(math.sin(a) * rx * 0.99, -math.cos(a) * ry * 0.99, z(zz)), 0.013, 0.013, 0.013, "gold", 8, 6)
            bell_shape(V(0, -torso_r(1.2, 0.05)[1], z(1.19)), 0.12, "gold")
        else:
            surcoat("quarter" if kit == "mail_heavy" else "band", 0.012, base, long=not short)
        belt(base, 0.04 if kit != "coat" else 0.045)
    if kit in ("plate", "plate_gilt", "plate_royal"):
        gilt = kit != "plate"
        torso("polish", 0.022, base)
        skirt("mail", 0.68, 0.03, base)
        for i, (zz, rr) in enumerate(((0.93, 0.205), (0.875, 0.222), (0.82, 0.238))):
            column([(z(zz - 0.04), rr + 0.016, rr * 0.80 + 0.012), (z(zz + 0.03), rr, rr * 0.80)], "polish", cap0=False, cap1=False, solid=0.014)
            column([(z(zz - 0.046), rr + 0.021, rr * 0.80 + 0.017), (z(zz - 0.030), rr + 0.018, rr * 0.80 + 0.014)], "gold" if gilt else "steeldark", cap0=False, cap1=False, solid=0.012)
        tube([V(0, -torso_r(1.0, 0.025)[1], z(1.0)), V(0, -torso_r(1.2, 0.03)[1], z(1.2)), V(0, -torso_r(1.36, 0.025)[1], z(1.36))], 0.012, "gold" if gilt else "steeldark", n=8)
        column([(z(1.40), 0.19, 0.14), (z(1.47), 0.115, 0.105), (z(1.50), 0.10, 0.095)], "gold" if gilt else "steel", cap0=False, cap1=False, solid=0.016)
        if kit == "plate":
            bell_shape(V(0, -torso_r(1.2, 0.055)[1], z(1.20)), 0.13, "gold")
        else:
            panel([(0.94, 0.12), (0.84, 0.14), (0.72, 0.155), (0.60, 0.165)] if short else [(0.94, 0.12), (0.84, 0.14), (0.70, 0.155), (0.54, 0.17)],
                  lambda u, zz: "gold" if u < 0.1 or u > 0.9 or zz < 0.66 else "blue", True, 0.05, base)
            bell_shape(V(0, -torso_r(1.2, 0.06)[1], z(1.20)), 0.17, "gold")
        belt(base, 0.045, "leatherdk", "gold")


def plinth(rx, ry, cy=0.0):
    lathe([(1.0, -0.085), (0.985, -0.012), (0.95, 0.0), (0.0, 0.0)], "plinth", c=V(0, cy, -0.004), sx=rx, sy=ry, n=56)
    lathe([(1.004, -0.055), (1.004, -0.040)], "gold", c=V(0, cy, -0.004), sx=rx, sy=ry, n=56)


# ---------------------------------------------------------------- foot soldiers

SOLE = 0.10  # ankle height


def foot_soldier(spec):
    style, helm = spec["style"], spec["helm"]
    stance = spec.get("stance", 0.145)
    for s in (-1, 1):
        step = -0.07 if s > 0 else 0.05
        leg(V(s * 0.105, 0, 0.84), V(s * (stance - 0.01), step * 0.5 - 0.015, 0.47), V(s * (stance + 0.015), step, SOLE), style, s)
    body(spec["body"])
    column([(1.45, 0.075, 0.072), (1.55, 0.070, 0.068)], "skin")
    hp = V(0, -0.012, 1.635)
    move(gather(head, hair=helm != "hood", beard=spec.get("beard")), hp)
    if spec.get("coif"):
        move(gather(coif, spec["coif"]), hp)
    move(gather(HELMS[helm]), hp)
    sh = {s: V(s * 0.285, 0.0, 1.345) for s in (-1, 1)}
    pose = spec["pose"]
    if pose in ("spear", "levy"):
        arm(sh[-1], V(-0.395, 0.0, 1.095), V(-0.410, -0.215, 1.075), style, -1)
        place(gather(levy_spear if pose == "levy" else winged_spear), V(-0.425, -0.250, 1.07), V(-0.015, -0.03, 1))
    if pose == "levy":
        arm(sh[1], V(0.385, 0.0, 1.10), V(0.385, -0.10, 0.88), style, 1)
        c = V(0.385, -0.115, 0.755)  # the parish handbell
        tube([c + V(0, 0, 0.060), c + V(0, 0, 0.155)], 0.016, "wood")
        lathe([(0.088, -0.065), (0.070, -0.045), (0.052, 0.020), (0.040, 0.052), (0.0, 0.062)], "golddeep", c=c, solid=0.008)
        ball(c + V(0, 0, -0.065), 0.020, 0.020, 0.024, "steeldark")
    if pose == "spear":
        arm(sh[1], V(0.390, -0.04, 1.11), V(0.245, -0.235, 1.07), style, 1)
        place(gather(wall_shield, **spec["shield"]), V(0.175, -0.365, 0.90), V(0.0, 0.03, 1), V(0.18, -1, 0))
    if pose == "sword":
        arm(sh[-1], V(-0.420, 0.01, 1.11), V(-0.470, -0.225, 1.10), style, -1)
        place(gather(falchion, spec.get("heavy", False)), V(-0.475, -0.260, 1.10), V(-0.22, -0.28, 0.93), V(0.5, -1, 0))
        arm(sh[1], V(0.390, -0.04, 1.11), V(0.245, -0.235, 1.07), style, 1)
        place(gather(wall_shield, **spec["shield"]), V(0.175, -0.365, 0.90), V(0.0, 0.03, 1), V(0.18, -1, 0))
    if pose == "crossbow":
        arm(sh[-1], V(-0.385, -0.02, 1.08), V(-0.175, -0.255, 1.025), style, -1)
        arm(sh[1], V(0.375, -0.14, 1.11), V(0.130, -0.395, 1.145), style, 1)
        place(gather(crossbow, False), V(-0.030, -0.345, 1.115), V(0.72, -0.62, 0.30), V(0, -0.3, 1))
        place(gather(pavise, False), V(0.02, 0.285, 1.06), V(0.06, 0.12, 1), V(0, 1, 0))
        quiver(V(-0.245, -0.03, 0.80))
    if pose == "arbalest":
        arm(sh[-1], V(-0.400, -0.02, 1.08), V(-0.330, -0.250, 0.975), style, -1)
        place(gather(crossbow, True), V(-0.350, -0.285, 0.985), V(-0.22, -0.62, 0.66), V(0.1, -0.6, -0.55) * -1)
        arm(sh[1], V(0.420, -0.05, 1.16), V(0.500, -0.215, 1.17), style, 1)
        place(gather(pavise, True), V(0.570, -0.235, 0.575), V(0.0, 0.05, 1), V(0.12, -1, 0))
        quiver(V(-0.255, 0.0, 0.80))
    if spec.get("pauldrons"):
        for s in (-1, 1):
            pauldron(sh[s] + V(s * 0.025, 0, 0.02), s, spec["pauldrons"])
    plinth(0.74, 0.62, -0.08)


def quiver(at):
    tube([at + V(0, 0.02, -0.18), at + V(-0.015, 0, 0.13)], [0.062, 0.078], "leather")
    tube([at + V(-0.015, 0, 0.10), at + V(-0.017, 0, 0.14)], 0.086, "leatherdk")
    for i in range(6):
        p = at + V(-0.015 + rng.uniform(-0.04, 0.04), rng.uniform(-0.04, 0.04), 0.12)
        tube([p, p + V(-0.015, 0, 0.12)], 0.007, "wood", n=6)
        for r in (0, math.pi / 2):
            slab([(0, 0.0), (0.024, 0.01), (0.020, 0.07), (0, 0.06)], 0.003, "white" if i % 2 else "blue", at=p + V(-0.012, 0, 0.07),
                 u=V(math.cos(r), math.sin(r), 0), w=V(0, 0, 1), bevel=0)


# ---------------------------------------------------------------- horse and rider

#        y      z centre  half width  half height
BARREL = [(-0.70, 1.12, 0.10, 0.14), (-0.62, 1.11, 0.215, 0.265), (-0.42, 1.10, 0.285, 0.335), (-0.15, 1.07, 0.270, 0.300),
          (0.15, 1.08, 0.265, 0.290), (0.44, 1.14, 0.305, 0.325), (0.66, 1.15, 0.250, 0.275), (0.77, 1.14, 0.110, 0.150)]
NECK = [(V(0, -0.46, 1.18), 0.185, 0.250), (V(0, -0.66, 1.36), 0.150, 0.215), (V(0, -0.80, 1.57), 0.118, 0.172), (V(0, -0.87, 1.75), 0.098, 0.135), (V(0, -0.89, 1.84), 0.085, 0.105)]
HEAD = [(V(0, -0.83, 1.88), 0.090, 0.095), (V(0, -0.93, 1.83), 0.125, 0.145), (V(0, -1.05, 1.72), 0.100, 0.115), (V(0, -1.17, 1.59), 0.068, 0.078), (V(0, -1.25, 1.52), 0.074, 0.074), (V(0, -1.285, 1.49), 0.040, 0.040)]


def horse_loft(path, m, grow=0.0, n=24, **kw):
    rings = []
    for i, (c, rx, rz) in enumerate(path):
        t = (path[min(i + 1, len(path) - 1)][0] - path[max(i - 1, 0)][0]).normalized()
        u = V(1, 0, 0)
        rings.append(ell(c, u, t.cross(u).normalized(), rx + grow, rz + grow, n, 0.9))
    return loft(rings, m, **kw)


def drape(stations, hem, colour_fn, grow=0.045, ys=None, folds=0.022):
    """Cloth or armour thrown over the barrel: down each side to `hem(y)`."""
    cols = 26
    verts, faces, fm, names, idx = [], [], [], [], {}
    for y, zc, rx, rz in stations:
        h = hem(y)
        for i in range(cols + 1):
            t = i / cols
            q = abs(t * 2 - 1)  # 0 on the spine, 1 at the hem
            side = -1 if t < 0.5 else 1
            if q < 0.55:
                a = q / 0.55 * math.pi / 2
                x, z = math.sin(a) * (rx + grow), zc + math.cos(a) * (rz + grow)
            else:
                d = (q - 0.55) / 0.45
                x, z = rx + grow + d * 0.045 + math.sin(y * 22) * folds * d, zc + (h - zc) * d
            verts.append(V(side * x, y, z))
    for j in range(len(stations) - 1):
        for i in range(cols):
            a = j * (cols + 1) + i
            faces.append((a, a + 1, a + cols + 2, a + cols + 1))
            q = abs((i + 0.5) / cols * 2 - 1)
            name = colour_fn((stations[j][0] + stations[j + 1][0]) / 2, q, j, i)
            if name not in idx:
                idx[name] = len(names)
                names.append(name)
            fm.append(idx[name])
    mesh(verts, faces, names, fm, solid=0.016, smooth=55)


def resample(steps=5):
    out = []
    for a, b in zip(BARREL, BARREL[1:]):
        for k in range(steps):
            t = k / steps
            out.append(tuple(a[i] + (b[i] - a[i]) * t for i in range(4)))
    return out + [BARREL[-1]]


def horse(coat, tack, mane="mane"):
    rings = [ell(V(0, y, z), V(1, 0, 0), V(0, 0, 1), rx, rz, 28, 0.92) for y, z, rx, rz in BARREL]
    loft(rings, coat)
    horse_loft(NECK, coat)
    horse_loft(HEAD, coat)
    for s in (-1, 1):
        ball(V(s * 0.108, -0.975, 1.815), 0.022, 0.030, 0.026, "eye")
        tube([V(s * 0.070, -0.87, 1.93), V(s * 0.100, -0.85, 2.03), V(s * 0.112, -0.845, 2.10)], [0.048, 0.034, 0.003], coat, flat=0.6)
        ball(V(s * 0.052, -1.262, 1.535), 0.016, 0.020, 0.018, "black")
        # fore leg
        tube([V(s * 0.19, -0.45, 1.02), V(s * 0.195, -0.47, 0.72), V(s * 0.19, -0.49 - (0.10 if s < 0 else 0), 0.53)], [0.135, 0.085, 0.066], coat)
        k = V(s * 0.19, -0.49 - (0.10 if s < 0 else 0), 0.53)
        f = V(s * 0.19, -0.48 - (0.10 if s < 0 else 0), 0.17)
        ball(k, 0.074, 0.078, 0.078, coat)
        tube([k, f], [0.058, 0.050], coat)
        hoof(f, coat)
        # hind leg
        back = 0.08 if s > 0 else -0.02
        tube([V(s * 0.19, 0.50, 1.10), V(s * 0.205, 0.45, 0.82), V(s * 0.195, 0.68 + back, 0.55)], [0.175, 0.115, 0.068], coat)
        h = V(s * 0.195, 0.68 + back, 0.55)
        f2 = V(s * 0.195, 0.61 + back, 0.17)
        ball(h, 0.073, 0.082, 0.078, coat)
        tube([h, f2], [0.062, 0.052], coat)
        hoof(f2, coat)
    top = [V(0, -0.40, 1.46), V(0, -0.58, 1.63), V(0, -0.70, 1.79), V(0, -0.78, 1.93), V(0, -0.86, 1.98)]
    tube(top, [0.035, 0.055, 0.058, 0.050, 0.028], mane, flat=1.4)
    for i in range(14):
        t = i / 14 * (len(top) - 1)
        a, b = top[int(t)], top[min(int(t) + 1, len(top) - 1)]
        p = a.lerp(b, t - int(t))
        tube([p, p + V(0.075 + rng.random() * 0.02, 0.035, -0.05), p + V(0.115, 0.075, -0.15 - rng.random() * 0.06)], [0.038, 0.028, 0.004], mane, n=8, flat=0.55)
    tube([V(0, -0.90, 1.99), V(0.01, -1.00, 1.93), V(0.03, -1.06, 1.84)], [0.045, 0.032, 0.005], mane, n=8)
    tube([V(0, 0.74, 1.25), V(0, 0.92, 1.16), V(0, 1.00, 0.88), V(0, 0.97, 0.55), V(0, 0.99, 0.38)], [0.055, 0.105, 0.130, 0.085, 0.010], mane, flat=0.75)
    bridle("gold" if tack in ("caparison", "royal", "squire") else "steeldark", coat, tack)
    saddle(tack)
    barding(tack)


def hoof(fetlock, coat):
    ball(fetlock, 0.060, 0.065, 0.058, coat)
    p = fetlock + V(0, -0.025, -0.075)
    tube([fetlock, p], [0.052, 0.060], coat)
    lathe([(0.098, -0.095), (0.088, -0.045), (0.066, 0.0), (0.0, 0.005)], "hoof", c=p + V(0, -0.01, 0.0), sy=1.1)
    lathe([(0.095, -0.095), (0.0, -0.094)], "hoof", c=p + V(0, -0.01, 0.0), sy=1.1)


def band_around(i, m, w=0.022, grow=0.012):
    c, rx, rz = HEAD[i]
    t = (HEAD[i + 1][0] - HEAD[i - 1][0]).normalized()
    u = V(1, 0, 0)
    pts = ell(c, u, t.cross(u).normalized(), rx + grow, rz + grow, 28, 0.9)
    tube(pts + pts[:2], w, m, n=8, flat=0.55, cap0=False, cap1=False)


def bridle(metal, coat, tack):
    band_around(1, "leatherdk")
    band_around(3, "leatherdk")
    for s in (-1, 1):
        tube([V(s * 0.138, -0.94, 1.83), V(s * 0.095, -1.17, 1.60)], 0.016, "leatherdk", n=8, flat=0.5)
        ball(V(s * 0.096, -1.18, 1.585), 0.020, 0.034, 0.034, metal)
        tube([V(s * 0.095, -1.18, 1.58), V(s * 0.19, -0.80, 1.44), V(s * 0.16, -0.34, 1.60)], 0.012, "leatherdk", n=8)


def saddle(tack):
    full = tack in ("caparison", "royal")
    if not full:
        cloth = {"plain": "drab", "blanket": "blue", "war": "blue", "squire": "blue"}[tack]
        hemz = {"plain": 0.96, "blanket": 0.88, "war": 0.80, "squire": 0.84}[tack]
        st = [s for s in resample() if -0.28 <= s[0] <= 0.38]
        drape(st, lambda y: hemz, lambda y, q, j, i: ("gold" if tack == "squire" else "white") if q > 0.90 or j == 0 or j == len(st) - 2 else cloth, 0.022, folds=0.008)
    lift = 0.04 if full else 0.0
    column([(1.37 + lift, 0.17, 0.22, 0.04), (1.43 + lift, 0.18, 0.24, 0.04), (1.47 + lift, 0.12, 0.19, 0.04)], "leather")
    tube([V(-0.14, 0.24, 1.46 + lift), V(0, 0.27, 1.62 + lift), V(0.14, 0.24, 1.46 + lift)], 0.040, "leatherdk")
    tube([V(-0.09, -0.18, 1.45 + lift), V(0, -0.21, 1.57 + lift), V(0.09, -0.18, 1.45 + lift)], 0.038, "leatherdk")
    if not full:
        girth = ell(V(0, -0.10, 1.07), V(1, 0, 0), V(0, 0, 1), 0.312, 0.345, 32, 0.92)
        tube(girth + girth[:2], 0.020, "leatherdk", n=8, flat=2.2, cap0=False, cap1=False)
    for s in (-1, 1):
        x = 0.40 if full else 0.355
        tube([V(s * 0.17, -0.03, 1.40 + lift), V(s * x, -0.12, 0.84)], 0.013, "leatherdk", n=8, flat=0.5)
        ring = [V(s * x + s * 0.02, -0.12 + math.sin(a) * 0.075, 0.755 + math.cos(a) * 0.085) for a in (i * math.tau / 12 for i in range(14))]
        tube(ring, 0.014, "gold" if tack in ("royal", "caparison", "squire") else "steeldark", n=8)


def strap(pts, m, studs=None, w=0.022):
    tube(pts, w, m, n=8, flat=0.5)
    if studs:
        for p in pts[1:-1]:
            ball(p + V(0, -0.02, 0), 0.026, 0.020, 0.026, studs, 10, 8)


def barding(tack):
    if tack in ("blanket", "war", "squire"):
        metal = "gold" if tack == "squire" else "steel"
        strap([V(-0.30, -0.30, 1.30), V(-0.285, -0.55, 1.08), V(-0.16, -0.70, 0.99), V(0, -0.735, 0.97), V(0.16, -0.70, 0.99), V(0.285, -0.55, 1.08), V(0.30, -0.30, 1.30)], "leather", metal)
    if tack == "war":
        # a mail trapper over chest and quarters, plates down the neck and face
        front = [s for s in resample() if s[0] <= -0.30]
        drape(front, lambda y: 0.82, lambda y, q, j, i: "blue" if q > 0.88 else "mail", 0.035)
        rear = [s for s in resample() if s[0] >= 0.40]
        drape(rear, lambda y: 0.84, lambda y, q, j, i: "blue" if q > 0.88 else "mail", 0.035)
        neck_plates("steel", "steeldark")
        chanfron("steel", "steeldark", spike=False)
    if tack == "squire":
        neck_plates("polish", "gold")
        chanfron("polish", "gold", spike=False)
    if tack in ("caparison", "royal"):
        royal = tack == "royal"
        scallop = lambda y: 0.52 + abs(math.sin(y * 13.0)) * -0.075 + 0.05
        def colour(y, q, j, i):
            if q > 0.935:
                return "gold"
            if royal:
                return "red" if 0.84 < q <= 0.90 else "blue"
            return "white" if 0.80 < q <= 0.90 else "blue"
        st = [s for s in resample(8) if -0.68 <= s[0] <= 0.76]
        drape(st, scallop, colour, 0.050)
        for s in (-1, 1):
            for y in ((-0.45, 0.45) if royal else (0.45,)):
                bell_shape(V(s * 0.395, y, 0.93), 0.19, "gold", face=V(s, 0, 0))
        neck = [(c, rx, rz) for c, rx, rz in NECK[:4]]
        horse_loft(neck, "blue", 0.028, cap0=False, cap1=False, solid=0.012)
        neck_plates("polish" if not royal else "gold", "gold" if not royal else "polish")
        chanfron("polish" if not royal else "gold", "gold" if not royal else "polish", spike=True, plume=royal)
        for s in (-1, 1):
            ball(V(s * 0.25, -0.63, 1.12), 0.055, 0.055, 0.055, "gold")


def neck_plates(m, trim):
    for i in range(5):
        t = i / 5 * 3
        k = int(t)
        a, b = NECK[k], NECK[k + 1]
        f = t - k
        c, rx, rz = a[0].lerp(b[0], f), a[1] + (b[1] - a[1]) * f, a[2] + (b[2] - a[2]) * f
        d = (b[0] - a[0]).normalized()
        u = V(1, 0, 0)
        w = d.cross(u).normalized()
        if w.z < 0:
            w = -w
        def arc(p, g):
            return [p + u * math.sin(q) * (rx + g) + w * math.cos(q) * (rz + g) for q in (math.radians(x) for x in range(-100, 101, 20))]
        loft([arc(c - d * 0.04, 0.055), arc(c + d * 0.095, 0.042)], m, cap0=False, cap1=False, closed=False, solid=0.016)
        loft([arc(c - d * 0.048, 0.062), arc(c - d * 0.020, 0.060)], trim, cap0=False, cap1=False, closed=False, solid=0.012)


def chanfron(m, trim, spike=True, plume=False):
    rows = []
    for i in range(0, 5):
        c, rx, rz = HEAD[i]
        t = (HEAD[min(i + 1, 5)][0] - HEAD[max(i - 1, 0)][0]).normalized()
        u = V(1, 0, 0)
        w = t.cross(u).normalized()
        if w.z < 0:
            w = -w
        half = (50, 62, 58, 52, 45)[i]
        rows.append([c + u * math.sin(q) * (rx + 0.022) + w * math.cos(q) * (rz + 0.024) for q in (math.radians(-half + k * half / 4) for k in range(9))])
    loft(rows, m, cap0=False, cap1=False, closed=False, solid=0.016)
    tube([r[4] + V(0, -0.008, 0.008) for r in rows], 0.014, trim, n=8)
    for k in (0, 8):
        tube([r[k] for r in rows], 0.012, trim, n=8)
    if spike:
        p = rows[1][4]
        tube([p, p + V(0, -0.12, 0.09)], [0.030, 0.003], trim, n=10)
    if plume:
        base = V(0, -0.87, 2.02)
        for dx in (-0.035, 0, 0.035):
            tube([base, base + V(dx, 0.01, 0.17), base + V(dx * 2.2, 0.11, 0.27), base + V(dx * 3, 0.26, 0.22)], [0.020, 0.052, 0.045, 0.006], "red", n=10)


def rider(spec):
    style, helm = spec["style"], spec["helm"]
    full = spec["tack"] in ("caparison", "royal")
    base = 0.64 + (0.04 if full else 0.0)
    for s in (-1, 1):
        x = 0.46 if full else 0.415
        leg(V(s * 0.12, 0.04, 0.84 + base), V(s * 0.375 if not full else s * 0.43, -0.24, 0.62 + base * 0.8), V(s * x, -0.10, 0.815), style, s, spur=True)
    body(spec["body"], base, mounted=True)
    column([(1.45 + base, 0.075, 0.072), (1.55 + base, 0.070, 0.068)], "skin")
    hp = V(0, -0.012, 1.635 + base)
    move(gather(head, hair=True, beard=spec.get("beard")), hp)
    if spec.get("coif"):
        move(gather(coif, spec["coif"]), hp)
    move(gather(HELMS[helm]), hp)
    sh = {s: V(s * 0.285, 0.0, 1.345 + base) for s in (-1, 1)}
    arm(sh[-1], V(-0.430, -0.02, 1.10 + base), V(-0.470, -0.250, 1.12 + base), style, -1)
    place(gather(lance, spec["lance"]), V(-0.482, -0.285, 1.12 + base), V(-0.03, -0.12, 1), V(0, -1, 0))
    arm(sh[1], V(0.420, -0.04, 1.11 + base), V(0.320, -0.285, 1.08 + base), style, 1)
    place(gather(rider_shield, **spec["shield"]), V(0.465, -0.19, 1.07 + base), V(0.02, -0.10, 1), V(1, -0.45, 0))
    if spec.get("cape"):
        cape(base, spec["cape"], length=0.82, trim="gold", back=0.24)
    if spec.get("pauldrons"):
        gilt = spec["pauldrons"] == "gilt"
        for s in (-1, 1):
            pauldron(sh[s] + V(s * 0.025, 0, 0.025), s, "polish" if gilt else spec["pauldrons"], "gold" if gilt else "steeldark", 1.12 if gilt else 1.0)


def aura():
    """Tier V: the knight burns gold."""
    for k, (r0, turns, phase, z0, z1) in enumerate(((0.95, 1.05, 0.0, 0.06, 2.15), (0.82, 0.9, 2.2, 0.30, 2.55), (0.70, 0.8, 4.3, 0.12, 1.80))):
        pts, radii = [], []
        for i in range(49):
            t = i / 48
            a = phase + t * turns * math.tau
            r = r0 * (1.0 - 0.28 * t)
            pts.append(V(math.sin(a) * r, math.cos(a) * r * 1.35 - 0.1, z0 + (z1 - z0) * t))
            radii.append(0.002 + math.sin(t * math.pi) ** 1.5 * 0.034)
        tube(pts, radii, "aura", n=10, flat=0.3)
    for i in range(34):
        a, r = rng.random() * math.tau, rng.uniform(0.6, 1.1)
        z = rng.uniform(0.1, 2.7)
        s = rng.uniform(0.010, 0.028)
        tube([V(math.sin(a) * r, math.cos(a) * r * 1.2 - 0.1, z + d) for d in (-s * 2.4, 0, s * 2.4)], [0.001, s * 0.6, 0.001], "glow", n=4)
    lathe([(1.0, 0.004), (0.93, 0.008)], "glow", c=V(0, -0.1, 0), sx=0.74, sy=1.36, n=64)
    light = bpy.data.lights.new("BH_aura", "POINT")
    light.energy, light.color = 28, (1.0, 0.72, 0.28)
    o = bpy.data.objects.new("BH_aura", light)
    o.matrix_world = Matrix.Translation((0.0, -0.75, 0.35))
    CUR.objects.link(o)


def mounted_unit(spec):
    horse(spec["coat"], spec["tack"], {"white_h": "white", "dapple": "drab"}.get(spec["coat"], "mane"))
    rider(spec)
    plinth(0.82, 1.45, -0.12)
    if spec.get("aura"):
        aura()


# ---------------------------------------------------------------- the roster

SH_PLAIN = {"w": 0.23, "h": 0.70, "rim": "steeldark", "band": True, "emblem": None}
SH_BLADE = {"w": 0.23, "h": 0.70, "rim": "steeldark", "band": False, "emblem": "white"}
SH_WALL = {"w": 0.28, "h": 0.92, "rim": "steel", "band": True, "emblem": "gold"}
SH_STONE = {"w": 0.28, "h": 0.92, "rim": "gold", "band": True, "emblem": "gold", "field": "bluedeep"}

UNITS = [
    # id, name, tier, group, spec
    ("levy", "Bellcall Levy", "I", "foot", dict(style="linen", body="smock", helm="hood", pose="levy", beard=None)),
    ("hedge_spear", "Hedge Spearman", "II", "foot", dict(style="gambeson", body="gambeson", helm="hedge", pose="spear", shield=SH_PLAIN, beard="moustache")),
    ("bulwark_spear", "Bulwark Spearman", "III", "foot", dict(style="mail", body="mail", helm="bell", coif="mail", pose="spear", shield=SH_WALL, beard="short")),
    ("shire_blade", "Shire Blade", "II", "foot", dict(style="gambeson", body="gambeson", helm="hedge", pose="sword", shield=SH_BLADE, beard=None)),
    ("stonewall_blade", "Stonewall Blade", "III", "foot", dict(style="coat", body="mail_heavy", helm="bell_bevor", coif="mail", pose="sword", heavy=True, shield=SH_STONE, pauldrons="steel")),
    ("belfry_crossbow", "Belfry Crossbow", "II", "foot", dict(style="gambeson", body="gambeson", helm="wide", pose="crossbow", beard="moustache")),
    ("rampart_arbalest", "Rampart Arbalest", "III", "foot", dict(style="coat", body="coat", helm="wide_fine", coif="mail", pose="arbalest", beard="short", pauldrons="steel")),
    ("spur_rider", "Spur Rider", "II", "sergeant", dict(style="gambeson", body="gambeson", helm="hedge", coat="chestnut", tack="plain", lance="plain", shield=dict(rim="steeldark", emblem=None, split=True))),
    ("ironspur", "Ironspur Sergeant", "III", "sergeant", dict(style="mail", body="mail_long", helm="bell", coif="mail", coat="bay", tack="blanket", lance="pennant", shield=dict(rim="steel", emblem="gold"), beard="short")),
    ("warspur", "Warspur Lancer", "IV", "sergeant", dict(style="coat", body="coat", helm="bell_cheeks", coif="mail", coat="blackcoat", tack="war", lance="pennant", shield=dict(rim="steel", emblem="gold", split=True), pauldrons="steel", beard="moustache")),
    ("gilded_squire", "Gilded Squire", "III", "noble", dict(style="plate", body="plate", helm="squire", coat="dapple", tack="squire", lance="pennant", shield=dict(rim="gold", emblem="gold"), pauldrons="polish")),
    ("sunsteel", "Sunsteel Knight", "IV", "noble", dict(style="gilt", body="plate_gilt", helm="sunsteel", coat="white_h", tack="caparison", lance="knight", shield=dict(rim="gold", emblem="gold", split=True), pauldrons="gilt", cape="blue")),
    ("oriflamme", "Oriflamme Knight", "V", "noble", dict(style="gilt", body="plate_royal", helm="oriflamme", coat="white_h", tack="royal", lance="oriflamme", shield=dict(rim="gold", emblem="gold"), pauldrons="gilt", cape="red", aura=True)),
]

GEAR = [
    # name, builder, rotation about Y for the layout, row
    ("Levy Hood", HELMS["hood"], 0), ("Hedge Bell", HELMS["hedge"], 0), ("Bell Helm", HELMS["bell"], 0), ("Stonewall Bell", HELMS["bell_bevor"], 0),
    ("Belfry Brim", HELMS["wide_fine"], 0), ("Warspur Bell", HELMS["bell_cheeks"], 0), ("Squire Bell", HELMS["squire"], 0), ("Sunsteel Helm", HELMS["sunsteel"], 0), ("Oriflamme Helm", HELMS["oriflamme"], 0),
    ("Levy Spear", levy_spear, 1), ("Winged Spear", winged_spear, 1), ("Falchion", falchion, 1), ("Heavy Falchion", lambda: falchion(True), 1),
    ("Crossbow", crossbow, 1), ("Arbalest", lambda: crossbow(True), 1), ("Lance", lambda: lance("pennant"), 1), ("Knight's Lance", lambda: lance("knight"), 1), ("Oriflamme", lambda: lance("oriflamme"), 1),
    ("Hedge Shield", lambda: wall_shield(**SH_PLAIN), 2), ("Blade Shield", lambda: wall_shield(**SH_BLADE), 2), ("Bulwark Wall", lambda: wall_shield(**SH_WALL), 2), ("Stonewall Wall", lambda: wall_shield(**SH_STONE), 2),
    ("Rider Shield", lambda: rider_shield(split=True, emblem=None, rim="steeldark"), 2), ("Knight Shield", lambda: rider_shield(rim="gold"), 2), ("Pavise", pavise, 2), ("Great Pavise", lambda: pavise(True), 2),
]


def spot(i):
    group = UNITS[i][3]
    k = [u for u in UNITS if u[3] == group].index(UNITS[i])
    if group == "foot":
        return V((k - 3) * 1.75, 0, 0)
    if group == "sergeant":
        return V((k - 1) * 2.6 - 4.2, 4.5, 0)
    return V((k - 1) * 2.6 + 4.2, 4.5, 0)


def new_scene():
    for o in [o for o in bpy.data.objects if o.name.startswith("BH_")]:
        bpy.data.objects.remove(o, do_unlink=True)
    for coll in [c for c in bpy.data.collections if c.name.startswith("BH_")]:
        bpy.data.collections.remove(coll)
    for group in (bpy.data.meshes, bpy.data.materials, bpy.data.lights, bpy.data.cameras):
        for d in [d for d in group if d.name.startswith("BH_") and d.users == 0]:
            group.remove(d)
    scene = bpy.data.scenes.get(SCENE) or bpy.data.scenes.new(SCENE)
    return scene


def collection(scene, name):
    global CUR
    CUR = bpy.data.collections.new("BH_" + name)
    scene.collection.children.link(CUR)
    return CUR


def build():
    scene = new_scene()
    if bpy.context.window:
        bpy.context.window.scene = scene  # so the owner sees it, and can orbit it
    rng.seed(11)
    for i, (uid, name, tier, group, spec) in enumerate(UNITS):
        c = collection(scene, uid)
        (foot_soldier if group == "foot" else mounted_unit)(dict(spec))
        bpy.context.view_layer.update()
        for o in c.objects:
            o.matrix_world = Matrix.Translation(spot(i)) @ o.matrix_world
    # the gear, hung on a wall of its own well behind
    c = collection(scene, "gear")
    counts = {}
    for name, fn, row in GEAR:
        k = counts.get(row, 0)
        counts[row] = k + 1
        objs = gather(fn)
        if row == 0:
            at, turn = V((k - 4) * 0.74, 0, 4.15), Euler((0, 0, 0.45))
        elif row == 1:
            at, turn = V((k - 4) * 0.74, 0, 2.05 if k < 7 else 2.05), Euler((0, 0, 0 if k not in (4, 5) else 0))
            if k in (2, 3):
                at.z -= 0.30
            if k in (4, 5):
                turn = Euler((0, 0, 0))
        else:
            at, turn = V((k - 3.5) * 0.80, 0, 0.0), Euler((0, 0, 0.30))
        M = Matrix.Translation(at + V(0, 22, 0.75)) @ turn.to_matrix().to_4x4()
        bpy.context.view_layer.update()
        for o in objs:
            o.matrix_world = M @ o.matrix_world
    lights(scene)
    return scene


def lights(scene):
    global CUR
    CUR = collection(scene, "lights")
    for name, energy, colour, rot in (("key", 3.2, (1.0, 0.95, 0.88), (50, 0, -38)), ("fill", 1.1, (0.75, 0.84, 1.0), (68, 0, 55)), ("rim", 3.0, (0.85, 0.90, 1.0), (55, 0, 158))):
        l = bpy.data.lights.new("BH_" + name, "SUN")
        l.energy, l.color, l.angle = energy, colour, math.radians(8)
        o = bpy.data.objects.new("BH_" + name, l)
        o.rotation_euler = tuple(math.radians(a) for a in rot)
        CUR.objects.link(o)
    cam = bpy.data.cameras.new("BH_cam")
    cam.type = "ORTHO"
    o = bpy.data.objects.new("BH_cam", cam)
    CUR.objects.link(o)
    scene.camera = o
    w = bpy.data.worlds.get("BH_world") or bpy.data.worlds.new("BH_world")
    w.use_nodes = True
    nt = w.node_tree
    nt.nodes.clear()
    co = nt.nodes.new("ShaderNodeTexCoord")
    sep = nt.nodes.new("ShaderNodeSeparateXYZ")
    ramp = nt.nodes.new("ShaderNodeValToRGB")
    mr = nt.nodes.new("ShaderNodeMapRange")
    mr.inputs["From Min"].default_value, mr.inputs["From Max"].default_value = -1.0, 1.0
    e = ramp.color_ramp.elements
    e[0].position, e[0].color = 0.30, (0.05, 0.045, 0.04, 1)
    e[1].position, e[1].color = 0.95, (0.75, 0.82, 0.95, 1)
    mid = ramp.color_ramp.elements.new(0.52)
    mid.color = (0.34, 0.35, 0.38, 1)
    bg = nt.nodes.new("ShaderNodeBackground")
    bg.inputs["Strength"].default_value = 0.95
    out = nt.nodes.new("ShaderNodeOutputWorld")
    nt.links.new(co.outputs["Generated"], sep.inputs[0])
    nt.links.new(sep.outputs["Z"], mr.inputs["Value"])
    nt.links.new(mr.outputs[0], ramp.inputs[0])
    nt.links.new(ramp.outputs[0], bg.inputs[0])
    nt.links.new(bg.outputs[0], out.inputs[0])
    scene.world = w
    scene.render.engine = "BLENDER_EEVEE"
    scene.render.film_transparent = True
    scene.view_settings.view_transform = "Standard"
    scene.render.image_settings.file_format = "PNG"
    scene.render.image_settings.color_mode = "RGBA"


# ---------------------------------------------------------------- renders

def shoot(scene, coll_names, path, size, azimuth=-32, elevation=9, margin=1.06, frame=None):
    for c in scene.collection.children:
        c.hide_render = c.name not in coll_names and c.name.split(".")[0] != "BH_lights"
    bpy.context.view_layer.update()
    a, e = math.radians(azimuth), math.radians(elevation)
    to_eye = V(math.sin(a) * math.cos(e), -math.cos(a) * math.cos(e), math.sin(e))
    right = V(math.cos(a), math.sin(a), 0)
    up = to_eye.cross(right).normalized()
    pts = []
    for name in coll_names:
        for o in bpy.data.collections[name].objects:
            if o.type == "MESH":
                pts += [o.matrix_world @ Vector(c) for c in o.bound_box]
    xs, ys, ds = [p.dot(right) for p in pts], [p.dot(up) for p in pts], [p.dot(to_eye) for p in pts]
    cx, cy, cd = (min(xs) + max(xs)) / 2, (min(ys) + max(ys)) / 2, (min(ds) + max(ds)) / 2
    w, h = (max(xs) - min(xs)) * margin, (max(ys) - min(ys)) * margin
    if frame:
        w, h = frame
    cam = scene.camera
    aspect = size[0] / size[1]
    cam.data.ortho_scale = max(w, h * aspect) if aspect >= 1 else max(h, w / aspect)
    centre = right * cx + up * cy + to_eye * cd
    cam.location = centre + to_eye * 20
    cam.rotation_euler = to_eye.to_track_quat("Z", "Y").to_euler()
    scene.render.resolution_x, scene.render.resolution_y = size
    scene.render.filepath = path
    bpy.ops.render.render(write_still=True, scene=scene.name)


def render_units(outdir, only=None, scale=1.0, azimuth=-32, suffix=""):
    scene = bpy.data.scenes[SCENE]
    os.makedirs(outdir, exist_ok=True)
    for uid, name, tier, group, spec in UNITS:
        if only and uid not in only:
            continue
        foot = group == "foot"
        size = (int(800 * scale), int(1080 * scale)) if foot else (int(1000 * scale), int(1250 * scale))
        shoot(scene, ["BH_" + uid], os.path.join(outdir, uid + suffix + ".png"), size, azimuth if foot else azimuth - 16,
              frame=(2.18, 2.94) if foot else (3.36, 4.20))
    for c in scene.collection.children:
        c.hide_render = False


def render_gear(outdir, scale=1.0):
    scene = bpy.data.scenes[SCENE]
    shoot(scene, ["BH_gear"], os.path.join(outdir, "gear.png"), (int(2400 * scale), int(2000 * scale)), azimuth=0, elevation=0)
    for c in scene.collection.children:
        c.hide_render = False


if __name__ in ("__main__", "hero"):
    build()
    print("built", len(UNITS), "units,", len(GEAR), "pieces of gear")
    if "--" in sys.argv:
        out = sys.argv[sys.argv.index("--") + 1]
        render_units(out)
        render_gear(out)

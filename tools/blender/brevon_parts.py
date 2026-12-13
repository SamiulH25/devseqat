"""SUPERSEDED by tools/gltf/blockbench/export_brevon_kits.js, which now writes Data/meshes/brevon.bin: running this
would overwrite it with the old models, which the game no longer reads.

Brevon's troop models, cut into the parts the game poses (docs/pre-demo/TROOP_DESIGN.md). Run inside Blender:

    exec(open(".../tools/blender/brevon_parts.py").read()); build_pack()

writes Data/meshes/brevon.bin: for each kit `kit_<kit>_<slot>` (the closest men), `..__far` (most of the field) and
`..__tiny` (the far distance and shadows), each built coarser, never decimated. A troop wears one with `"kit"` in its look
(Data/troops.json).

The models carry no colours. Every face names a material slot the game fills (Mesh3D.cs `UnitMatTable`): team colours,
trim, steel, mail, gold, leather, wood, and an accent each kit sets in code. Arms are laid on the surcoat, shield and
war banner by the game (Puppet3D.Banners.cs).

Parts are authored with the man standing straight, facing -Y, right hand at -X, then moved into each part's own frame
(`Frames`; the numbers are Puppet3D's). Shape helpers come from remodel_stonewall_blade.py and hero_brevon.py.
"""
import math, os, struct
import bpy
from mathutils import Vector, Matrix

HERE = os.path.dirname(os.path.abspath(globals().get("__file__", bpy.path.abspath("//"))))
OUT = os.path.join(HERE, "..", "..", "Data", "meshes", "brevon.bin")
V = lambda x, y, z: Vector((x, y, z))

G = {"__name__": "lib", "__file__": os.path.join(HERE, "remodel_stonewall_blade.py")}
exec(compile(open(G["__file__"]).read(), G["__file__"], "exec"), G)
H = G["H"]
H["PALETTE"].update({
    "m_mail": ("8b929d", 0.7, 0.45, None),
    "m_gold": ("e6b23c", 0.9, 0.28, None),
    "m_red": ("a8231f", 0.0, 0.75, None),
})
interp = G["interp"]
smooth_path = G["smooth_path"]

# material -> (slot the game colours, shade). Slot 0 is the vertex's own colour: only holes and slits use it.
SLOTS = {
    "m_blue": (1, 255), "blue": (1, 255), "m_navy": (2, 255), "bluedeep": (2, 255), "m_white": (14, 255), "white": (14, 255),
    "m_steel": (4, 255), "steel": (4, 255), "polish": (4, 255), "m_blade": (4, 255), "m_steeldk": (4, 175), "steeldark": (4, 175),
    "m_mail": (5, 255), "m_ringdk": (5, 190),
    "m_gold": (6, 255), "gold": (6, 255), "glow": (6, 255),
    "m_leather": (7, 255), "leather": (7, 255), "m_leatherdk": (7, 150), "leatherdk": (7, 150), "m_sole": (7, 80),
    "m_wood": (8, 255), "wood": (8, 255),
    "m_red": (13, 255), "red": (13, 255),
    "black": (0, (24, 20, 18)),
}

# ---------------------------------------------------------------- two levels of detail

LEVELS = {
    "near": dict(tube=(8, 5), tube_tol=0.006, min_tube=0.0075, rings=12, points=18, mail=(16, 9), lathe=16, ball=(8, 6), min_ball=0.015,
                 shield=(10, 8), cloth=(8, 10)),
    "far": dict(tube=(5, 3), tube_tol=0.020, min_tube=0.0160, rings=5, points=8, mail=(8, 3), lathe=8, ball=(6, 4), min_ball=0.040,
                shield=(3, 2), cloth=(3, 4)),
    "tiny": dict(tube=(3, 3), tube_tol=0.060, min_tube=0.0300, rings=3, points=5, mail=(5, 2), lathe=5, ball=(4, 3), min_ball=0.070,
                 shield=(2, 1), cloth=(1, 2)),
}
L = LEVELS["near"]

RAW = {n: H[n] for n in ("tube", "loft", "lathe", "ball", "box", "slab")}
mesh = G["mesh"]


def keep(points, tol):
    """Indices that hold a line's shape to within tol (Douglas-Peucker)."""
    kept = {0, len(points) - 1}

    def split(i, j):
        a, ab = points[i], points[j] - points[i]
        best, far = None, tol
        for k in range(i + 1, j):
            t = max(0.0, min(1.0, (points[k] - a).dot(ab) / ab.length_squared)) if ab.length_squared > 1e-10 else 0.0
            d = (points[k] - a - ab * t).length
            if d > far:
                best, far = k, d
        if best is not None:
            kept.add(best)
            split(i, best)
            split(best, j)
    split(0, len(points) - 1)
    return sorted(kept)


def spread(seq, most):
    seq = list(seq)
    return seq if len(seq) <= most else [seq[round(i * (len(seq) - 1) / (most - 1))] for i in range(most)]


def tube(pts, radii, m, n=14, **kw):
    listed = isinstance(radii, (list, tuple))
    thick = max(radii if listed else [radii])
    if thick < L["min_tube"]:
        return
    kw.pop("bevel", None)
    pts = [Vector(p) for p in pts]
    rs = list(radii) if listed and len(radii) == len(pts) else None
    at = keep([Vector((p.x, p.y, p.z, rs[i] if rs else 0.0)) for i, p in enumerate(pts)], L["tube_tol"])
    return RAW["tube"]([pts[i] for i in at], [rs[i] for i in at] if rs else radii, m, n=L["tube"][0] if thick > 0.03 else L["tube"][1], **kw)


def loft(rings, m, **kw):
    kw.pop("bevel", None)
    rings = spread(rings, L["rings"])
    n, most = len(rings[0]), L["points"]
    if n > most:
        picks = [round(i * n / most) for i in range(most)] if kw.get("closed", True) else [round(i * (n - 1) / (most - 1)) for i in range(most)]
        rings = [[r[i] for i in picks] for r in rings]
    return RAW["loft"](rings, m, **kw)


def lathe(profile, m, *a, **kw):
    kw["n"] = L["lathe"]
    kw.pop("bevel", None)
    return RAW["lathe"](spread(profile, L["rings"]), m, *a, **kw)


def ball(c, rx, ry, rz, m, n=20, rings=12, **kw):
    if max(rx, ry, rz) < L["min_ball"]:
        return
    return RAW["ball"](c, rx, ry, rz, m, *L["ball"], **kw)


def box(c, size, m, rot=(0, 0, 0), bevel=0.012, **kw):
    return RAW["box"](c, size, m, rot=rot, bevel=0.0, **kw)


def slab(outline, thick, m, *a, bevel=0.004, **kw):
    return RAW["slab"](outline, thick, m, *a, bevel=0.0, **kw)


def mail(surface, rows, around=1.0, dag=0.0, m_under="m_ringdk"):
    """Mail as a plain skin a hair proud of its surface: the game's shader draws the rings."""
    n, j_n = L["mail"]

    def proud(u, t):
        p = surface(u, t)
        c = (surface(u + 0.5 * around, t) + p) / 2
        return p + (p - c).normalized() * 0.006
    RAW["loft"]([[proud(k / n * around, j / j_n) for k in range(n if around >= 1 else n + 1)] for j in range(j_n + 1)], "m_mail",
                cap0=False, cap1=False, closed=around >= 1)


G.update(tube=tube, loft=loft, lathe=lathe, ball=ball, box=box, slab=slab, mail=mail, rivet=lambda *a, **k: None, BODY=Matrix())
H.update(tube=tube, lathe=lathe, ball=ball, box=box, slab=slab)


def skin(surface, m, rows=None):
    """A smooth plate over a limb surface."""
    n, j_n = L["mail"][0], rows or L["mail"][1]
    RAW["loft"]([[surface(k / n, j / j_n) for k in range(n)] for j in range(j_n + 1)], m, cap0=False, cap1=False)


def limb(points, radii):
    return G["limb_surface"]([Vector(p) for p in points], radii)


def around(z, rx, ry, power=1.0, n=None):
    n = n or L["points"]
    out = []
    for k in range(n):
        a = k * math.tau / n
        s, c = math.sin(a), math.cos(a)
        out.append(V(math.copysign(abs(s) ** power, s) * rx, -math.copysign(abs(c) ** power, c) * ry, z))
    return out


def hoop(z, rx, ry, r, m, power=1.0):
    loop = around(z, rx, ry, power, 24)
    tube(loop + loop[:2], r, m, n=8, cap0=False, cap1=False)


def panel(front, z0, z1, half, colour, hem=(), grow=0.0, y_of=None):
    """A cloth hanging front or back: half(z) its half width, colour(z) its material, hem rows from the foot."""
    cols, rows = L["cloth"]
    heights = sorted({z0 + (z1 - z0) * j / rows for j in range(rows + 1)} | {z for z in (1.12, 1.235) if z0 < z < z1}
                     | {z0 + 0.025 * (i + 1) for i in range(len(hem))})
    verts, faces, fm, names = [], [], [], []
    for z in heights:
        for i in range(cols + 1):
            x = half(z) * (-1 + 2 * i / cols)
            verts.append(y_of(x, z, front) if y_of else G["surcoat_point"](x, z, front, grow))
    for j in range(len(heights) - 1):
        z = (heights[j] + heights[j + 1]) / 2
        band = int((z - z0) / 0.025)
        m = hem[band] if band < len(hem) else colour(z)
        if m not in names:
            names.append(m)
        for i in range(cols):
            a = j * (cols + 1) + i
            faces.append((a, a + 1, a + cols + 2, a + cols + 1))
            fm.append(names.index(m))
    mesh(verts, faces, names, fm, solid=0.010, smooth=70)


# ---------------------------------------------------------------- Stonewall Blade

SURCOAT_HALF = lambda z: interp(G["SURCOAT_EDGE"], z)[0]
BANDED = lambda z: "m_white" if 1.12 < z < 1.235 else "m_blue"


def sw_chest():
    mail(lambda u, t: G["torso_point"](u * math.tau, 1.47 - t * 0.57), 0)
    panel(True, 0.93, 1.43, SURCOAT_HALF, BANDED)
    panel(False, 0.93, 1.44, SURCOAT_HALF, BANDED)


def sw_skirt():
    G["skirt"]()
    for front, z0 in ((True, 0.635), (False, 0.67)):
        panel(front, z0, 0.95, SURCOAT_HALF, lambda z: "m_blue", hem=("m_navy", "m_navy", "m_white"))


def sw_belt():
    G["belt"]()
    G["pouch"]()
    G["scabbard"]()


def sw_collar():
    G["aventail"](Matrix.Translation((0, 0, 1.620)))


def sw_helm():
    G["helmet"]()
    ball(V(0, -0.01, -0.03), 0.145, 0.145, 0.13, "black")


def sw_uarm():
    s = limb([(0, 0, 0.015), (0, 0, -0.15), (0, 0, -0.315)], [0.080, 0.070, 0.056])
    mail(s, 0)
    ball(V(0, 0, 0), 0.074, 0.074, 0.074, "m_mail")
    G["band"](s, 0.46, 0.60, 0.007, "m_leather")


def sw_farm():
    s = limb([(0, 0, 0.012), (0, 0, -0.12), (0, 0, -0.245)], [0.058, 0.055, 0.038])
    mail(s, 0)
    ball(V(0, 0, 0), 0.056, 0.056, 0.056, "m_mail")
    G["band"](s, 0.34, 0.48, 0.007, "m_leather")
    G["gauntlet_cuff"](V(0, 0, -0.232), V(0, 0, 1))
    G["hand"](V(0, 0, -0.295), V(0, -1, 0), V(1, 0, 0))


def sw_thigh():
    mail(limb([(0, 0, 0.025), (0, 0, -0.20), (0, 0, -0.425)], [0.092, 0.079, 0.060]), 0)


def sw_shin():
    s = limb([(0, 0, 0.012), (0, 0.008, -0.12), (0, 0, -0.230)], [0.062, 0.057, 0.047])
    mail(s, 0)
    ball(V(0, 0, 0), 0.060, 0.060, 0.060, "m_mail")
    G["band"](s, 0.08, 0.20, 0.007, "m_leather", buckle=True)
    G["boot"](V(0, 0, -0.31), V(0, 0, 0), 0.0)


def sw_weapon():
    for o in H["gather"](G["falchion"], V(0, 0, 0), V(0, 0, 1)):
        o.matrix_world = Matrix.Rotation(math.radians(-90), 4, "Z") @ o.matrix_world  # the belly toward the cut


# The wall shield's face: Puppet3D.Banners.cs lays arms on exactly this curve (WallBow, WallFace).
SH_W, SH_LOW, SH_HIGH, SH_BOW, SH_DEPTH = 0.272, -0.505, 0.415, 0.35, 0.070


def sh_at(a, b, lift=0.0):
    return V(a, a * a * SH_BOW - SH_DEPTH - lift, b)


def sw_shield():
    cols, rows = L["shield"]
    heights = [SH_LOW + (SH_HIGH - SH_LOW) * j / rows for j in range(rows + 1)]
    front, back = [], []
    for b in heights:
        for i in range(cols + 1):
            a = SH_W * (-1 + 2 * i / cols)
            front.append(sh_at(a, b, 0.010))
            back.append(sh_at(a, b, -0.022))
    n = len(front)
    faces, fm = [], []
    for j in range(rows):
        for i in range(cols):
            q = (j * (cols + 1) + i, j * (cols + 1) + i + 1, (j + 1) * (cols + 1) + i + 1, (j + 1) * (cols + 1) + i)
            faces += [q, tuple(k + n for k in q[::-1])]
            fm += [0, 1]
    edge = list(range(cols + 1)) + [j * (cols + 1) + cols for j in range(1, rows + 1)] + [rows * (cols + 1) + i for i in range(cols - 1, -1, -1)] + [j * (cols + 1) for j in range(rows - 1, 0, -1)]
    for k, a in enumerate(edge):
        b = edge[(k + 1) % len(edge)]
        faces.append((a, b, b + n, a + n))
        fm.append(1)
    mesh(front + back, faces, ["m_blue", "m_wood"], fm, smooth=50)
    loop = [(front[a] + back[a]) / 2 for a in edge]
    RAW["tube"](loop + loop[:2], 0.022, "m_steel", n=L["tube"][0], power=0.65, cap0=False, cap1=False)
    across = [sh_at(-0.25 + i * 0.5 / 6, SH_LOW + 0.014, 0.018) for i in range(7)]
    RAW["tube"](across, 0.026, "m_steeldk", n=L["tube"][0], power=0.55)
    for z in (0.12, -0.08):
        tube([sh_at(-0.14, z, -0.026), V(-0.02, 0.040, z), sh_at(0.12, z + 0.03, -0.026)], 0.018, "m_leatherdk", n=8)


# ---------------------------------------------------------------- Oriflamme Knight

def or_chest():
    stations = (0.93, 1.00, 1.08, 1.20, 1.31, 1.40, 1.47)
    loft([[G["torso_point"](k * math.tau / L["points"], z, 0.012) for k in range(L["points"])] for z in stations], "polish", cap1=False)
    hoop(0.945, 0.176, 0.138, 0.012, "gold", 0.85)
    hoop(1.462, 0.138, 0.120, 0.011, "gold", 0.85)
    for side in (-1, 1):  # gold edge down the side of the breastplate
        tube([G["torso_point"](side * 1.25, z, 0.016) for z in stations[:-1]], 0.009, "gold", n=6)
    half = lambda z: interp([(0.93, 0.100), (1.10, 0.112), (1.30, 0.108), (1.40, 0.075)], z)[0]
    for front in (True, False):
        panel(front, 0.93, 1.40, half, lambda z: "m_blue", grow=0.014)
        for side in (-1, 1):
            tube([G["surcoat_point"](side * half(z), z, front, 0.020) for z in (0.93, 1.04, 1.16, 1.28, 1.40)], 0.008, "gold", n=6)
        tube([G["surcoat_point"](x * 0.075, 1.40, front, 0.020) for x in (-1, 0, 1)], 0.009, "gold", n=6)


def or_collar():
    for z0, z1, r0, r1 in ((1.395, 1.455, 0.172, 0.140), (1.450, 1.520, 0.128, 0.105)):
        loft([around(z0, r0, r0 * 0.86), around((z0 + z1) / 2, (r0 + r1) / 2 + 0.006, (r0 + r1) * 0.43 + 0.006), around(z1, r1, r1 * 0.9)], "polish", cap0=False, cap1=False)
        hoop(z0, r0 + 0.002, r0 * 0.86 + 0.002, 0.009, "gold")


def or_pad(out):
    """A pauldron about the shoulder joint: a dome and three lames stepping down the arm. out: -1 right, +1 left."""
    ball(V(out * 0.018, 0, 0.028), 0.100, 0.112, 0.080, "polish")
    steps = max(4, L["points"] // 2)
    for i in range(3):
        base_x, base_z, r = out * (0.045 + 0.030 * i), 0.012 - 0.040 * i, 0.108 - 0.012 * i
        verts, faces = [], []
        for u in (0.0, 0.5, 1.0):
            for k in range(steps + 1):
                a = math.radians(-105 + 210 * k / steps)
                verts.append(V(base_x + out * u * 0.045, math.sin(a) * r, base_z - u * 0.040 + math.cos(a) * r * 0.80))
        for j in range(2):
            for k in range(steps):
                a = j * (steps + 1) + k
                faces.append((a, a + 1, a + steps + 2, a + steps + 1))
        mesh(verts, faces, "polish", solid=0.009, smooth=60)
        tube(verts[-(steps + 1):], 0.008, "gold", n=6)
    # a gilded bell on the crown of it
    ball(V(out * 0.040, 0, 0.108), 0.022, 0.022, 0.022, "gold")


def or_skirt():
    for i in range(4):
        top, rx, ry = 0.945 - i * 0.062, 0.180 + i * 0.020, 0.142 + i * 0.019
        loft([around(top, rx, ry, 0.9), around(top - 0.040, rx + 0.016, ry + 0.016, 0.9), around(top - 0.078, rx + 0.026, ry + 0.025, 0.9)], "polish", cap0=False, cap1=False)
        hoop(top - 0.078, rx + 0.028, ry + 0.027, 0.0085, "gold", 0.9)
    half = lambda z: interp([(0.55, 0.122), (0.95, 0.100)], z)[0]

    def hang(x, z, front):
        d = (0.95 - z)
        y = 0.168 + d * 0.38 - (x * x) * 1.1 + math.sin(x * 55 + d * 4) * d * 0.030
        return V(x, -y if front else y, z)
    for front in (True, False):
        panel(front, 0.55, 0.95, half, lambda z: "m_blue", hem=("m_gold", "m_white"), y_of=hang)


def or_belt():
    ring = lambda z, g: around(z, 0.188 + g, 0.158 + g, 0.85)
    loft([ring(0.918, 0.0), ring(0.922, 0.012), ring(0.968, 0.012), ring(0.972, 0.0)], "gold", cap0=False, cap1=False)
    ball(V(0, -0.180, 0.945), 0.034, 0.016, 0.034, "polish")
    top, end = V(0.215, 0.030, 0.925), V(0.350, 0.290, 0.330)
    d = (end - top).normalized()
    tube([top, (top + end) / 2, end], [0.030, 0.027, 0.018], "bluedeep", n=12, flat=0.55)
    tube([top - d * 0.01, top + d * 0.07], 0.036, "gold", n=12, flat=0.55)
    tube([end - d * 0.08, end + d * 0.01], [0.026, 0.016], "gold", n=12, flat=0.55)


def or_helm():
    H["great_helm"](gilt=True, crest=True)


def or_uarm():
    skin(limb([(0, 0, 0.0), (0, 0, -0.15), (0, 0, -0.285)], [0.068, 0.064, 0.050]), "polish")
    ball(V(0, 0, 0), 0.066, 0.066, 0.066, "m_mail")
    hoop(-0.10, 0.071, 0.071, 0.0085, "gold")
    ball(V(0, 0, -0.305), 0.060, 0.064, 0.060, "polish")  # couter
    for side in (-1, 1):
        ball(V(side * 0.062, 0, -0.305), 0.012, 0.040, 0.040, "gold")


def or_farm():
    skin(limb([(0, 0, -0.025), (0, 0, -0.11), (0, 0, -0.235)], [0.052, 0.058, 0.038]), "polish")
    ball(V(0, 0, 0), 0.048, 0.048, 0.048, "m_mail")
    tube([V(0, 0, -0.262), V(0, 0, -0.215), V(0, 0, -0.165)], [0.040, 0.052, 0.068], "polish", n=20, cap0=False, cap1=False)
    hoop(-0.165, 0.070, 0.070, 0.009, "gold")
    for o in H["gather"](G["hand"], V(0, 0, -0.295), V(0, -1, 0), V(1, 0, 0)):  # a gauntlet of steel
        o.data.materials.clear()
        o.data.materials.append(H["mat"]("polish"))
        for p in o.data.polygons:
            p.material_index = 0


def or_thigh():
    skin(limb([(0, 0, 0.02), (0, 0, -0.18), (0, 0, -0.385)], [0.090, 0.082, 0.062]), "polish")
    tube([V(0, -0.095, -0.01), V(0, -0.090, -0.19), V(0, -0.067, -0.36)], 0.009, "gold", n=6)
    ball(V(0, -0.016, -0.410), 0.068, 0.078, 0.064, "polish")  # poleyn
    for side in (-1, 1):
        ball(V(side * 0.070, -0.010, -0.410), 0.014, 0.045, 0.045, "gold")


def or_shin():
    skin(limb([(0, 0, -0.025), (0, 0.016, -0.13), (0, 0, -0.345)], [0.058, 0.062, 0.043]), "polish")
    ball(V(0, 0, 0), 0.052, 0.052, 0.052, "m_mail")
    hoop(-0.325, 0.052, 0.052, 0.0085, "gold")
    #         forward  half width  height
    last = [(-0.075, 0.022, 0.060), (-0.055, 0.048, 0.095), (0.000, 0.056, 0.112), (0.055, 0.060, 0.082),
            (0.120, 0.052, 0.058), (0.185, 0.030, 0.038), (0.245, 0.003, 0.016)]
    rings = []
    n = L["points"]
    for s, w, h in last:
        ring = []
        for i in range(n):
            t = i * math.tau / n
            ct, st = math.cos(t), math.sin(t)
            z = h / 2 + math.copysign(abs(st) ** (0.45 if st < 0 else 0.9), st) * h / 2
            ring.append(V(math.copysign(abs(ct) ** 0.8, ct) * w, -s, -0.410 + z))
        rings.append(ring)
    loft(rings, "polish")
    for s, w, h in last[2:5]:  # the lames of the sabaton
        tube([V(math.cos(t) * w * 1.04, -s, -0.410 + h * 0.5 + math.sin(t) * h * 0.54) for t in (i * math.pi / 8 for i in range(9))], 0.0080, "gold", n=6)
    tube([V(0, 0.070, -0.355), V(0, 0.130, -0.350)], 0.009, "gold", n=6)  # spur
    ball(V(0, 0.142, -0.350), 0.018, 0.018, 0.018, "gold")


def or_weapon():
    """The war lance: grip 0.48 along it (Puppet3D holds it there), the war banner flying to +X."""
    colours = ("m_white", "gold")
    tube([V(0, 0, -0.74), V(0, 0, 0.30), V(0, 0, 0.40)], [0.020, 0.036, 0.026], "m_white", n=12)
    tube([V(0, 0, 0.40), V(0, 0, 0.56)], 0.024, "leatherdk", n=12)
    z, i = 0.74, 0
    while z < 2.40:
        top = min(z + 0.28, 2.42)
        tube([V(0, 0, z), V(0, 0, top)], [0.034 - (z - 0.74) * 0.007, 0.034 - (top - 0.74) * 0.007], colours[i % 2], n=12)
        z, i = top, i + 1
    lathe([(0.112, 0.560), (0.104, 0.580), (0.072, 0.620), (0.058, 0.690), (0.040, 0.730), (0.022, 0.745)], "gold")  # vamplate: a bell
    ball(V(0, 0, -0.76), 0.032, 0.032, 0.032, "gold")
    # head
    zs, ws = [2.40, 2.45, 2.53, 2.66, 2.76], [0.020, 0.050, 0.044, 0.022, 0.001]
    loft([[V(w, 0, z), V(0, -w * 0.32, z), V(-w, 0, z), V(0, w * 0.32, z)] for z, w in zip(zs, ws)], "polish", smooth=15)
    tube([V(0, 0, 2.38), V(0, 0, 2.43)], 0.032, "gold", n=12)
    # the war banner: red, bordered gold, three tongues
    cols, rows = (14, 9) if L["rings"] > 6 else (6, 6)
    verts, faces, fm = [], [], []
    for j in range(rows + 1):
        v = j / rows
        for k in range(cols + 1):
            u = k / cols
            tongues = abs(math.sin(v * math.pi * 3))
            x = 0.020 + u * (0.56 + 0.26 * tongues * u ** 3)
            verts.append(V(x, math.sin(u * 7.0 + v * 1.5) * 0.026 * u, 1.74 + v * 0.60 - u * 0.09))
    for j in range(rows):
        for k in range(cols):
            a = j * (cols + 1) + k
            faces.append((a, a + 1, a + cols + 2, a + cols + 1))
            fm.append(1 if j == 0 or j == rows - 1 or k == 0 else 0)
    mesh(verts, faces, ["m_red", "m_gold"], fm, solid=0.007, smooth=60)


def or_shield():
    """A knight's heater, flat-faced so his arms lie true on it (Puppet3D.Banners.cs, HeaterFace)."""
    outline = [(-0.235, 0.315), (0.235, 0.315), (0.235, 0.030), (0.145, -0.190), (0.0, -0.340), (-0.145, -0.190), (-0.235, 0.030)]
    slab(outline, 0.030, "m_blue", at=V(0, -0.050, 0))
    rim = [V(a, -0.056, b) for a, b in outline]
    RAW["tube"](rim + rim[:2], 0.018, "gold", n=L["tube"][0], power=0.7, cap0=False, cap1=False)
    tube([V(-0.13, -0.025, 0.10), V(0, 0.030, 0.06), V(0.12, -0.025, 0.12)], 0.018, "leatherdk", n=8)


# ---------------------------------------------------------------- frames and the pack

def frame(rows, shift=(0, 0, 0)):
    return Matrix(rows), Vector(shift)


UNIT = Matrix(((-1, 0, 0), (0, 0, 1), (0, -1, 0)))  # authored -> the game's right, up, forward


class Frames:
    # the trunk: Puppet3D draws it scaled (TorsoScaleX/Y/Z) and lifted 0.16
    torso = (Matrix.Diagonal((1 / 0.84, 1 / 0.96, 1 / 0.88)) @ UNIT, Vector((0, -0.16 / 0.96, 0)))
    head = (Matrix.Diagonal((1 / 0.88,) * 3) @ UNIT, Vector((0, 0, 0)))  # about the middle of the head, HeadScale
    pad = (UNIT, Vector((0, 0, 0)))  # about the shoulder joint
    shield = (Matrix.Diagonal((1 / 1.12, 1 / 1.12, 1)) @ UNIT, Vector((0, 0, 0)))
    weapon = (UNIT, Vector((0, 0, 0)))  # grip at the origin, tip up

    @staticmethod
    def bone(length, radial):
        """A limb authored hanging from its joint down -Z: the game stretches y 0..1 from joint to joint."""
        return (Matrix(((1 / radial, 0, 0), (0, 0, -1 / length), (0, -1 / radial, 0))), Vector((0, 0, 0)))


UARM, FARM, THIGH, SHIN = Frames.bone(0.305, 0.85), Frames.bone(0.295, 0.85), Frames.bone(0.41, 0.86), Frames.bone(0.41, 0.86)

KITS = {
    "brevon_stonewall": dict(
        chest=(sw_chest, Frames.torso), skirt=(sw_skirt, Frames.torso), belt=(sw_belt, Frames.torso), collar=(sw_collar, Frames.torso),
        helm=(sw_helm, Frames.head), uarm=(sw_uarm, UARM), farm=(sw_farm, FARM), thigh=(sw_thigh, THIGH), shin=(sw_shin, SHIN),
        weapon=(sw_weapon, Frames.weapon), shield=(sw_shield, Frames.shield)),
    "brevon_oriflamme": dict(
        chest=(or_chest, Frames.torso), skirt=(or_skirt, Frames.torso), belt=(or_belt, Frames.torso), collar=(or_collar, Frames.torso),
        pad_l=(lambda: or_pad(1), Frames.pad), pad_r=(lambda: or_pad(-1), Frames.pad),
        helm=(or_helm, Frames.head), uarm=(or_uarm, UARM), farm=(or_farm, FARM), thigh=(or_thigh, THIGH), shin=(or_shin, SHIN),
        weapon=(or_weapon, Frames.weapon), shield=(or_shield, Frames.shield)),
}


def triangles(objs, fr):
    A, t = fr
    N = A.inverted().transposed()
    bpy.context.view_layer.update()
    dg = bpy.context.evaluated_depsgraph_get()
    out, count = bytearray(), 0
    for o in objs:
        e = o.evaluated_get(dg)
        me = e.to_mesh()
        me.calc_loop_triangles()
        M = o.matrix_world
        NM = M.to_3x3().inverted_safe().transposed()
        normals = me.corner_normals
        for tri in me.loop_triangles:
            name = me.materials[tri.material_index].name
            key = (name[3:] if name.startswith("BH_") else name).split(".")[0]
            slot, shade = SLOTS[key]  # a missing one is a colour baked into the model: refuse it
            rgb = shade if isinstance(shade, tuple) else (shade,) * 3
            for k, v in enumerate(tri.vertices):
                p = A @ (M @ me.vertices[v].co) + t
                n = (N @ (NM @ Vector(normals[tri.loops[k]].vector))).normalized()
                out += struct.pack("<8f4B", p.x, p.y, p.z, n.x, n.y, n.z, slot, 0.0, *rgb, 0)
                count += 1
        e.to_mesh_clear()
    return out, count


def build_pack(path=OUT, only=None):
    global L
    scene = bpy.data.scenes.get("Brevon Parts") or bpy.data.scenes.new("Brevon Parts")
    if bpy.context.window:
        bpy.context.window.scene = scene
    for c in [c for c in bpy.data.collections if c.name.startswith("BP_")]:
        for o in list(c.objects):
            bpy.data.objects.remove(o, do_unlink=True)
        bpy.data.collections.remove(c)
    parts = []
    for level in LEVELS:
        L = LEVELS[level]
        for kit, slots in KITS.items():
            total = 0
            for slot, (build, fr) in slots.items():
                name = f"kit_{kit}_{slot}" + ("" if level == "near" else "__" + level)
                c = bpy.data.collections.new("BP_" + name)
                scene.collection.children.link(c)
                H["CUR"] = c
                build()
                objs = [o for o in c.objects if o.type == "MESH"]
                for o in objs:
                    for md in list(o.modifiers):
                        if md.type == "BEVEL":
                            o.modifiers.remove(md)
                data, count = triangles(objs, fr)
                parts.append((name, data, count))
                total += count // 3
            print(level, kit, total, "triangles")
    with open(path, "wb") as f:
        f.write(b"IMSH" + struct.pack("<II", 1, len(parts)))
        for name, data, count in parts:
            f.write(struct.pack("<H", len(name)) + name.encode() + struct.pack("<I", count) + data)
    # leave nothing lying on top of each other in the user's Blender
    for c in [c for c in bpy.data.collections if c.name.startswith("BP_")]:
        for o in list(c.objects):
            bpy.data.objects.remove(o, do_unlink=True)
        bpy.data.collections.remove(c)
    print("wrote", os.path.normpath(path), len(parts), "parts")

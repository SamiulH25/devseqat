"""The Brevon Stonewall Blade (tier III sword), to docs/pre-demo/TROOP_DESIGN.md: bell helm, deep blue and white,
mail, no gold, tall flat-bottomed wall shield, broad heavy falchion.

Proportions and pose are the game's mailed swordsman's (measured off a dump of what it draws; see remaster.py).
Run inside Blender:

    build()                    makes the scene "Remodel"
    render(outdir, [azimuths]) one PNG an angle, `remodel_<azimuth>.png`

Uses the shape helpers of hero_brevon.py. World: Z up, the field's front is -Y; the man's right hand is at -X.
His body is turned 40 degrees (left shoulder leading), as the game poses him.
"""
import math, os, random
import bpy
from mathutils import Vector, Matrix, Euler

HERE = os.path.dirname(os.path.abspath(__file__))
H = {"__name__": "lib"}
exec(compile(open(os.path.join(HERE, "hero_brevon.py")).read(), "hero_brevon.py", "exec"), H)
mesh, loft, ell, tube, lathe, ball, box, slab, gather = (H[n] for n in ("mesh", "loft", "ell", "tube", "lathe", "ball", "box", "slab", "gather"))
V = lambda x, y, z: Vector((x, y, z))
SCENE = "Remodel"
rng = random.Random(5)

H["PALETTE"].update({
    "m_steel": ("b4bcc9", 0.85, 0.30, (45, 0.04, "noise")),
    "m_blade": ("dde4ee", 0.80, 0.34, None),
    "m_steeldk": ("78808d", 0.85, 0.42, (45, 0.05, "noise")),
    "m_ring": ("949aa5", 0.80, 0.38, None),
    "m_ringdk": ("2c2f36", 0.50, 0.65, None),
    "m_blue": ("26468f", 0.0, 0.80, (260, 0.30, "noise")),
    "m_navy": ("15244f", 0.0, 0.72, (260, 0.25, "noise")),
    "m_white": ("e8e6de", 0.0, 0.80, (260, 0.30, "noise")),
    "m_leather": ("7a5030", 0.0, 0.56, (120, 0.40, "noise")),
    "m_leatherdk": ("47301d", 0.0, 0.55, (120, 0.40, "noise")),
    "m_sole": ("2b211b", 0.0, 0.75, None),
    "m_wood": ("6e4a2a", 0.0, 0.65, (30, 0.30, "noise")),
})

Z = V(0, 0, 1)
YAW = math.radians(-40)  # the body's turn
HEAD_YAW = math.radians(-27)
BODY = Matrix.Translation((0.0, -0.01, 0.0)) @ Matrix.Rotation(YAW, 4, "Z")


def turned(M, fn, *a, **kw):
    objs = gather(fn, *a, **kw)
    for o in objs:
        o.matrix_world = M @ o.matrix_world
    return objs


def interp(table, t):
    """Piecewise linear: table of (t, v...) rising in t."""
    if t <= table[0][0]:
        return table[0][1:]
    for a, b in zip(table, table[1:]):
        if t <= b[0]:
            k = (t - a[0]) / (b[0] - a[0])
            return tuple(a[i] + (b[i] - a[i]) * k for i in range(1, len(a)))
    return table[-1][1:]


def smooth_path(pts, steps=8):
    """Catmull-Rom through the points."""
    pts = [Vector(p) for p in pts]
    out = []
    for i in range(len(pts) - 1):
        p0, p1, p2, p3 = pts[max(i - 1, 0)], pts[i], pts[i + 1], pts[min(i + 2, len(pts) - 1)]
        for k in range(steps):
            t = k / steps
            out.append(0.5 * ((2 * p1) + (-p0 + p2) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t * t + (-p0 + 3 * p1 - 3 * p2 + p3) * t ** 3))
    return out + [pts[-1]]


def rivet(p, r=0.007, m="m_steel"):
    ball(p, r, r, r, m, 8, 6)


# ---------------------------------------------------------------- mail, ring by ring

def ring_mesh(major=0.0092, minor=0.0021):
    me = bpy.data.meshes.get("BH_mailring")
    if me:
        return me
    n, k = 12, 6
    verts, faces = [], []
    for i in range(n):
        a = i * math.tau / n
        for j in range(k):
            b = j * math.tau / k
            r = major + math.cos(b) * minor
            verts.append((math.cos(a) * r, math.sin(a) * r, math.sin(b) * minor))
    for i in range(n):
        for j in range(k):
            a, b = i * k + j, ((i + 1) % n) * k + j
            c, d = ((i + 1) % n) * k + (j + 1) % k, i * k + (j + 1) % k
            faces.append((a, b, c, d))
    me = bpy.data.meshes.new("BH_mailring")
    me.from_pydata(verts, [], faces)
    me.materials.append(H["mat"]("m_ring"))
    for p in me.polygons:
        p.use_smooth = True
    return me


def mail(surface, rows, around=1.0, dag=0.0, m_under="m_ringdk"):
    """Mail over a surface: surface(u, t) with u the way round (0..1) and t down it (0..1). Every ring is real."""
    n = 36
    loft([[surface(k / n * around, j / 14) for k in range(n if around >= 1 else n + 1)] for j in range(15)], m_under,
         cap0=False, cap1=False, closed=around >= 1)
    me = ring_mesh()
    pitch = 0.0150
    samples = [[surface(k / 60 * around, j / 20) for k in range(61)] for j in range(21)]
    length = sum((samples[j + 1][15] - samples[j][15]).length for j in range(20))
    count_rows = rows or int(length / (pitch * 0.78))
    for r in range(count_rows + 1):
        t = r / count_rows
        girth = sum((surface((k + 1) / 40 * around, t) - surface(k / 40 * around, t)).length for k in range(40))
        cols = max(6, int(girth / pitch))
        for c in range(cols):
            u = (c + 0.5 * (r % 2)) / cols * around
            p = surface(u, t)
            e = 0.004
            du = surface(min(u + e, 1.0) if around < 1 else u + e, t) - surface(u - e if u > e or around >= 1 else u, t)
            dt = surface(u, min(t + e, 1)) - surface(u, max(t - e, 0))
            if du.length < 1e-7 or dt.length < 1e-7:
                continue
            tu, tv = du.normalized(), dt.normalized()
            nrm = tu.cross(tv).normalized()
            if nrm.dot(p - surface(u + 0.5 * around, t)) < 0:
                nrm = -nrm
            tv = nrm.cross(tu).normalized()
            lean = 0.50 if r % 2 else -0.50
            z = (nrm * math.cos(lean) + tv * math.sin(lean)).normalized()
            x = (tu - z * tu.dot(z)).normalized()
            y = z.cross(x)
            M = Matrix((x, y, z)).transposed().to_4x4()
            drop = tv * (dag * (1 if c % 4 in (1, 2) else 0)) if r == count_rows else V(0, 0, 0)
            M.translation = p + nrm * 0.004 + drop
            o = bpy.data.objects.new("BH_ring", me)
            o.matrix_world = M
            H["CUR"].objects.link(o)


def limb_surface(pts, radii):
    """A tube through `pts` as a surface for mail: radii at evenly spaced stations."""
    path = smooth_path(pts, 14)
    rad = [(i / (len(radii) - 1), r) for i, r in enumerate(radii)]
    frames, u = [], None
    for i, p in enumerate(path):
        t = (path[min(i + 1, len(path) - 1)] - path[max(i - 1, 0)]).normalized()
        if u is None:
            u = t.cross(V(0, 1, 0) if abs(t.y) < 0.9 else V(1, 0, 0)).normalized()
        else:
            u = (u - t * u.dot(t)).normalized()
        frames.append((p, u, t.cross(u).normalized()))

    def surface(a, t):
        x = max(0.0, min(1.0, t)) * (len(frames) - 1)
        i = min(int(x), len(frames) - 2)
        k = x - i
        p = frames[i][0].lerp(frames[i + 1][0], k)
        u = frames[i][1].lerp(frames[i + 1][1], k).normalized()
        w = frames[i][2].lerp(frames[i + 1][2], k).normalized()
        r = interp(rad, t)[0]
        return p + u * (math.cos(a * math.tau) * r) + w * (math.sin(a * math.tau) * r)
    return surface


def band(surface, t0, t1, grow, m, buckle=False, stitch=False):
    """A leather strap or hem round a mailed limb."""
    centre = lambda t: sum((surface(k / 16, t) for k in range(16)), V(0, 0, 0)) / 16
    def ring(t, g):
        c = centre(t)
        return [surface(k / 36, t) + (surface(k / 36, t) - c).normalized() * g for k in range(36)]
    loft([ring(t0, grow), ring(t0, grow + 0.006), ring(t1, grow + 0.006), ring(t1, grow)], m, cap0=False, cap1=False)
    for t in (t0, t1):
        loop = ring(t, grow + 0.006)
        tube(loop + loop[:2], 0.0035, "m_leatherdk" if m != "m_leatherdk" else "m_leather", n=6, cap0=False, cap1=False)
    if buckle:
        mid = (t0 + t1) / 2
        c = centre(mid)
        loop = ring(mid, grow + 0.012)
        p = min(loop, key=lambda q: q.y)
        nrm = (p - c).normalized()
        side = nrm.cross(Z).normalized()
        up = side.cross(nrm).normalized()
        frame = [p + side * a + up * b for a, b in ((-0.018, -0.016), (0.018, -0.016), (0.018, 0.016), (-0.018, 0.016), (-0.018, -0.016))]
        tube(frame, 0.0042, "m_steel", n=6)
        tube([p - side * 0.018, p + side * 0.026 + nrm * 0.006], 0.003, "m_steel", n=6)


# ---------------------------------------------------------------- the bell helm (origin at the middle of the head)

#       z       radius: Brevon's shape, a church bell flaring at the lip
BELL = [(-0.062, 0.268), (-0.050, 0.252), (-0.027, 0.219), (0.004, 0.197), (0.050, 0.186), (0.105, 0.179), (0.160, 0.163),
        (0.205, 0.131), (0.235, 0.086), (0.250, 0.036), (0.253, 0.002)]


def bell_r(z):
    return interp(BELL, z)[0]


def on_bell(z, a, lift=0.0):
    """A point on the helm: a the angle from the front."""
    r = bell_r(z) + lift
    return V(math.sin(a) * r, -math.cos(a) * r * 1.03, z)


def hoop(z, thick, m="m_steel", lift=0.0):
    tube([on_bell(z, i * math.tau / 72, lift) for i in range(74)], thick, m, n=8, cap0=False, cap1=False)


def helmet():
    n = 72
    profile = smooth_path([V(r, 0, z) for z, r in BELL], 5)
    loft([[V(math.sin(k * math.tau / n) * p.x, -math.cos(k * math.tau / n) * p.x * 1.03, p.z) for k in range(n)] for p in profile], "m_steel", cap0=False)
    # the underside of the lip
    loft([[V(math.sin(k * math.tau / n) * r, -math.cos(k * math.tau / n) * r * 1.03, z) for k in range(n)] for z, r in ((-0.062, 0.268), (-0.040, 0.176))],
         "m_steeldk", cap0=False, cap1=False)
    # mouldings, as on a cast bell
    hoop(-0.060, 0.0095)
    hoop(-0.037, 0.0042, lift=0.002)
    hoop(0.178, 0.0042, lift=0.001)
    hoop(0.192, 0.0026, lift=0.001)
    # a blue band round the waist, riveted
    loft([[on_bell(z, k * math.tau / n, 0.0045) for k in range(n)] for z in (0.046, 0.060, 0.074, 0.088)], "m_blue", cap0=False, cap1=False)
    hoop(0.045, 0.0050, lift=0.003)
    hoop(0.090, 0.0050, lift=0.003)
    for k in range(14):
        rivet(on_bell(0.067, (k + 0.5) * math.tau / 14, 0.007), 0.0085)
    # a comb over the crown, and the hanger a bell hangs by
    for a in (0.0, math.pi):
        tube([on_bell(z, a, 0.001) for z in (0.095, 0.130, 0.165, 0.200, 0.232, 0.250)], 0.0070, "m_steel", n=8)
    tube([V(0, -0.0, 0.246), V(0, 0, 0.266)], [0.030, 0.018], "m_steel", n=20, bevel=0.003)
    tube([V(0, math.cos(t) * 0.030, 0.262 + math.sin(t) * 0.036) for t in (i * math.pi / 14 for i in range(15))], 0.0095, "m_steel", n=10)
    # eye slits through the flare, framed, with the bar between them
    for side in (-1, 1):
        angles = [side * (0.105 + 0.56 * i / 12) for i in range(13)]
        tube([on_bell(-0.004, a, 0.002) for a in angles], [0.006] + [0.0112] * 11 + [0.006], "black", n=10, flat=0.7)
        for z in (0.0105, -0.0185):
            tube([on_bell(z, a, 0.005) for a in angles], 0.0044, "m_steel", n=8)
        for a in (angles[0], angles[-1]):
            tube([on_bell(z, a, 0.005) for z in (-0.0185, -0.004, 0.0105)], 0.0044, "m_steel", n=8)
    tube([on_bell(z, 0.0, 0.004) for z in (0.044, 0.024, 0.004, -0.018, -0.040, -0.056)], [0.010, 0.012, 0.013, 0.012, 0.010, 0.008], "m_steel", n=10, flat=0.65)
    for z in (0.028, -0.032):
        rivet(on_bell(z, 0.0, 0.014), 0.0075, "m_steeldk")


def aventail(M):
    """The mail curtain from the helm over the shoulders."""
    table = [(0.0, -0.042, 0.166, 0.172), (0.30, -0.140, 0.178, 0.180), (0.65, -0.205, 0.220, 0.200), (1.0, -0.285, 0.272, 0.215)]

    def surface(u, t):
        z, rx, ry = interp(table, t)
        a = u * math.tau
        dip = max(0.0, math.cos(a)) ** 3 * 0.045 * t - max(0.0, -math.cos(a)) ** 3 * 0.02 * t
        return M @ V(math.sin(a) * rx, -math.cos(a) * ry, z - dip)
    mail(surface, 0, dag=0.012)


# ---------------------------------------------------------------- the body

TORSO = [(0.88, 0.160, 0.122), (0.97, 0.158, 0.120), (1.08, 0.178, 0.134), (1.20, 0.208, 0.153), (1.31, 0.220, 0.150), (1.40, 0.196, 0.130), (1.48, 0.110, 0.095)]


def torso_point(a, z, grow=0.0):
    rx, ry = interp(TORSO, z)
    ca, sa = math.cos(a), math.sin(a)
    return V(math.copysign(abs(sa) ** 0.85, sa) * (rx + grow), -math.copysign(abs(ca) ** 0.85, ca) * (ry + grow), z)


def surcoat_point(x, z, front, grow=0.0):
    """On the cloth: x across (m), z up. Folds gather at the belt and open out below it."""
    s = -1 if front else 1
    if z >= 0.95:
        rx, ry = interp(TORSO, z)
        rx, ry = rx + 0.020, ry + 0.020
        y = ry * max(0.0, 1 - abs(x / (rx * 1.04)) ** 2.4) ** 0.42
        fold = math.sin(x * 62 + (0.7 if front else 2.0)) * 0.0085 * max(0.0, 1 - (z - 0.95) / 0.17)
    else:
        d = 0.95 - z
        y = (0.150 + d * 0.30) * max(0.0, 1 - (x / 0.50) ** 2)
        fold = math.sin(x * 58 + (0.7 if front else 2.0) + d * 3) * (0.007 + d * 0.065)
    return V(x, s * (y + fold + grow), z)


SURCOAT_EDGE = [(0.62, 0.150), (0.75, 0.138), (0.90, 0.118), (0.98, 0.110), (1.10, 0.128), (1.24, 0.136), (1.34, 0.120), (1.42, 0.100)]


def surcoat(front):
    cols, rows = 32, 56
    z0, z1 = (0.635, 1.43) if front else (0.67, 1.44)
    verts, faces, fm = [], [], []
    names = ["m_white", "m_blue", "m_navy"]
    for j in range(rows + 1):
        z = z0 + (z1 - z0) * j / rows
        half = interp(SURCOAT_EDGE, z)[0]
        for i in range(cols + 1):
            verts.append(surcoat_point(-half + 2 * half * i / cols, z, front))
    for j in range(rows):
        z = z0 + (z1 - z0) * (j + 0.5) / rows
        for i in range(cols):
            a = j * (cols + 1) + i
            faces.append((a, a + 1, a + cols + 2, a + cols + 1))
            if j < 3:
                fm.append(2)
            else:
                fm.append(0 if j in (3, 4) or 1.12 < z < 1.235 else 1)
    mesh(verts, faces, names, fm, solid=0.010, smooth=70)
    # rolled hems down the sides and round the neck
    for side in (-1, 1):
        pts = [surcoat_point(side * interp(SURCOAT_EDGE, z)[0], z, front, 0.004) for z in (z0 + (z1 - z0) * k / 30 for k in range(31))]
        tube(pts, 0.0058, "m_navy", n=8)
    tube([surcoat_point(x / 100, z1 - 0.045 * (1 - (x / 10) ** 2), front, 0.008) for x in range(-10, 11)], 0.0062, "m_white", n=8)
    tube([surcoat_point(x * interp(SURCOAT_EDGE, z0)[0] / 20, z0, front, 0.004) for x in range(-20, 21)], 0.0060, "m_navy", n=8)


def side_lacing():
    for side in (-1, 1):
        zs = [1.01 + i * 0.045 for i in range(7)]
        for z0, z1 in zip(zs, zs[1:]):
            half0, half1 = interp(SURCOAT_EDGE, z0)[0], interp(SURCOAT_EDGE, z1)[0]
            for a, b in ((surcoat_point(side * half0, z0, True, 0.008), surcoat_point(side * half1, z1, False, 0.008)),
                         (surcoat_point(side * half0, z0, False, 0.008), surcoat_point(side * half1, z1, True, 0.008))):
                za, zb = a.z, b.z
                mid = torso_point(side * math.pi / 2, (za + zb) / 2, 0.016)
                tube(smooth_path([a, mid, b], 6), 0.0033, "m_leather", n=6)
            for front in (True, False):
                rivet(surcoat_point(side * half0 * 0.97, z0, front, 0.010), 0.0065, "m_steel")


def belt():
    n = 64
    def ring(z, g):
        out = []
        for k in range(n):
            a = k * math.tau / n
            p = torso_point(a, z, 0.036 + g)
            out.append(V(p.x, p.y * 1.06, z + math.sin(a) * 0.008))
        return out
    loft([ring(0.922, -0.012), ring(0.920, 0.0), ring(0.928, 0.007), ring(0.968, 0.007), ring(0.976, 0.0), ring(0.974, -0.012)], "m_leather", cap0=False, cap1=False)
    for z in (0.929, 0.967):
        loop = ring(z, 0.0085)
        tube(loop + loop[:2], 0.0022, "m_leatherdk", n=6, cap0=False, cap1=False)
    for k in range(3, n, 4):
        p = ring(0.948, 0.010)[k]
        if not (p.y < -0.12 and abs(p.x) < 0.09):
            rivet(p, 0.0075, "m_steel")
    # buckle: a frame, a tongue, and the loose end hanging
    y = -0.208
    frame = [V(-0.040, y, 0.918), V(0.028, y - 0.006, 0.915), V(0.038, y - 0.008, 0.948), V(0.028, y - 0.006, 0.981), V(-0.040, y, 0.978), V(-0.048, y + 0.002, 0.948), V(-0.040, y, 0.918)]
    tube(frame, 0.0075, "m_steel", n=10)
    tube([V(-0.044, y - 0.004, 0.948), V(0.040, y - 0.016, 0.950)], 0.0048, "m_steel", n=8)
    strap = smooth_path([V(0.040, -0.200, 0.948), V(0.085, -0.208, 0.925), V(0.098, -0.222, 0.84), V(0.102, -0.236, 0.76)], 8)
    tube(strap, 0.021, "m_leather", n=10, flat=0.28, power=0.5)
    for i in (12, 16, 20):
        rivet(strap[i] + V(0, -0.009, 0), 0.0045, "m_leatherdk")
    slab([(-0.022, 0.0), (0.022, 0.0), (0.020, -0.030), (0.0, -0.052), (-0.020, -0.030)], 0.014, "m_steel", at=strap[-1])


def pouch():
    c = V(0.195, -0.075, 0.862)
    M = Matrix.Translation(c) @ Matrix.Rotation(math.radians(55), 4, "Z")

    def parts():
        rings = []
        for z, w, d in ((-0.070, 0.036, 0.020), (-0.058, 0.052, 0.034), (-0.020, 0.058, 0.040), (0.030, 0.052, 0.032), (0.048, 0.046, 0.024)):
            rings.append(ell(V(0, 0, z), V(1, 0, 0), V(0, 1, 0), w, d, 28, 0.6))
        loft(rings, "m_leather")
        flap = [(-0.058, 0.055), (0.058, 0.055), (0.060, -0.002), (0.040, -0.022), (0.0, -0.032), (-0.040, -0.022), (-0.060, -0.002)]
        slab(flap, 0.012, "m_leatherdk", at=V(0, -0.044, 0))
        tube([V(a, -0.052, b) for a, b in flap[2:]], 0.0025, "m_leather", n=6)
        ball(V(0, -0.054, -0.014), 0.010, 0.007, 0.010, "m_steel", 10, 8)
        for s in (-1, 1):
            tube([V(s * 0.028, -0.040, 0.05), V(s * 0.028, -0.030, 0.095), V(s * 0.028, 0.0, 0.095)], 0.010, "m_leatherdk", n=8, flat=0.35)
    turned(M, parts)


def scabbard():
    """The sword's sheath on the left hip."""
    top, end = V(0.200, 0.020, 0.925), V(0.335, 0.285, 0.330)
    d = (end - top).normalized()
    length = (end - top).length
    tube([top, top + d * length * 0.55, end], [0.040, 0.047, 0.026], "m_leatherdk", n=20, flat=0.40)
    tube([top - d * 0.004, top + d * 0.060], 0.045, "m_steel", n=16, flat=0.42, bevel=0.003)
    tube([top + d * 0.13, top + d * 0.15], 0.048, "m_steel", n=16, flat=0.40)
    tube([end - d * 0.075, end + d * 0.004], [0.035, 0.028], "m_steel", n=16, flat=0.42)
    ball(end + d * 0.012, 0.011, 0.011, 0.013, "m_steel")
    tube([top + d * 0.14, V(0.17, -0.02, 0.94)], 0.009, "m_leather", n=8, flat=0.4)


def skirt():
    table = [(0.0, 0.945, 0.176, 0.138, 0.000), (0.30, 0.840, 0.196, 0.160, 0.008), (0.65, 0.720, 0.222, 0.188, 0.020), (1.0, 0.590, 0.248, 0.215, 0.034)]

    def surface(u, t):
        z, rx, ry, cx = interp(table, t)
        a = u * math.tau
        wave = 1 + math.sin(a * 9) * 0.035 * t
        return BODY @ V(cx + math.sin(a) * rx * wave, -math.cos(a) * ry * wave, z)
    mail(surface, 0, dag=0.018)


# ---------------------------------------------------------------- arms and hands

def hand(at, axis, back):
    """A leather glove closed round a grip that runs along `axis`; `back` points out from the back of the hand."""
    z = Vector(axis).normalized()
    x = (Vector(back) - z * Vector(back).dot(z)).normalized()
    y = z.cross(x)
    p = lambda a, b, c: Vector(at) + x * a + y * b + z * c
    # palm and heel
    rings = []
    for c, w, d in ((-0.046, 0.020, 0.028), (-0.025, 0.026, 0.040), (0.015, 0.027, 0.043), (0.040, 0.022, 0.036)):
        rings.append(ell(p(0.036, 0.0, c), x, y, w, d, 16, 0.75))
    loft(rings, "m_leather", bevel=0.004)
    # four fingers curling round, each with its knuckle
    for i in range(4):
        c = 0.034 - i * 0.0235
        path, radii = [], []
        for k in range(12):
            a = math.radians(-8 + k * 20)
            r = 0.040 - k * 0.0006
            path.append(p(math.cos(a) * r * 0.95, math.sin(a) * r, c - k * 0.0006))
            radii.append(0.0118 - k * 0.00035 + (0.0016 if k in (2, 6) else 0.0))
        tube(path, radii, "m_leather", n=10)
        ball(path[-1], 0.0085, 0.0085, 0.0085, "m_leather", 8, 6)
        tube([path[2] + x * 0.011, path[4] + x * 0.006], 0.0022, "m_leatherdk", n=6)
    thumb = [p(0.030, -0.030, -0.012), p(0.004, -0.044, 0.014), p(-0.028, -0.032, 0.032), p(-0.038, -0.006, 0.036)]
    tube(smooth_path(thumb, 5), [0.017 - i * 0.00055 for i in range(16)], "m_leather", n=10)


def gauntlet_cuff(wrist, toward_elbow):
    d = Vector(toward_elbow).normalized()
    pts = [wrist - d * 0.012, wrist + d * 0.030, wrist + d * 0.075]
    tube(pts, [0.040, 0.050, 0.064], "m_leather", n=24, cap0=False, cap1=False)
    for t, r in ((0.0, 0.0405), (0.075, 0.065), (0.060, 0.060)):
        M = d.to_track_quat("Z", "Y").to_matrix()
        loop = [wrist + d * t + M @ V(math.cos(a) * r, math.sin(a) * r, 0) for a in (i * math.tau / 28 for i in range(30))]
        tube(loop, 0.0048 if t != 0.060 else 0.0022, "m_leatherdk", n=6, cap0=False, cap1=False)
    M = d.to_track_quat("Z", "Y").to_matrix()
    for i in range(8):
        a = i * math.tau / 8
        rivet(wrist + d * 0.046 + M @ V(math.cos(a) * 0.0555, math.sin(a) * 0.0555, 0), 0.0055, "m_steel")


def arm(shoulder, elbow, wrist, grip_at, grip_axis, back):
    s, e, w = Vector(shoulder), Vector(elbow), Vector(wrist)
    surface = limb_surface([s, s.lerp(e, 0.55) + (e - s.lerp(w, 0.5)).normalized() * 0.008, e, e.lerp(w, 0.45), w], [0.082, 0.073, 0.058, 0.057, 0.037])
    mail(surface, 0)
    ball(s, 0.074, 0.074, 0.074, "m_ringdk")
    band(surface, 0.30, 0.37, 0.006, "m_leather", buckle=True)
    band(surface, 0.64, 0.675, 0.006, "m_leather", buckle=True)
    gauntlet_cuff(w, e - w)
    tube([w, Vector(grip_at) + Vector(back).normalized() * 0.034], [0.034, 0.024], "m_leather", n=14)
    hand(grip_at, grip_axis, back)


# ---------------------------------------------------------------- legs and boots

def boot(ankle, knee, heading):
    a, k = Vector(ankle), Vector(knee)
    up = (k - a).normalized()
    top = a + up * 0.255
    # the shaft, creased at the ankle
    path, radii = [], []
    for i in range(21):
        t = i / 20
        path.append(a.lerp(top, t) + V(0, 0, -0.025 * (1 - t)))
        r = interp([(0, 0.058), (0.18, 0.048), (0.45, 0.060), (0.75, 0.072), (1.0, 0.070)], t)[0]
        radii.append(r + (math.sin(t * 52) * 0.0035 if 0.10 < t < 0.34 else 0.0))
    tube(path, radii, "m_leather", n=28)
    # turned-down cuff
    tube([top - up * 0.030, top, top + up * 0.020], [0.084, 0.080, 0.075], "m_leather", n=28, cap0=False, cap1=False, solid=0.008)
    q = up.to_track_quat("Z", "Y").to_matrix()
    for t, r in ((-0.030, 0.086), (0.020, 0.077), (-0.018, 0.0855)):
        loop = [top + up * t + q @ V(math.cos(x) * r, math.sin(x) * r, 0) for x in (i * math.tau / 32 for i in range(34))]
        tube(loop, 0.0042 if t != -0.018 else 0.0018, "m_leatherdk", n=6, cap0=False, cap1=False)
    # the foot, built heel to toe
    f = V(math.sin(heading), -math.cos(heading), 0)
    side = f.cross(Z).normalized()
    ground = V(a.x, a.y, a.z - 0.100)
    #      along    half width  height
    last = [(-0.070, 0.020, 0.050), (-0.060, 0.044, 0.078), (-0.020, 0.055, 0.115), (0.025, 0.056, 0.100), (0.075, 0.062, 0.074),
            (0.125, 0.060, 0.060), (0.165, 0.045, 0.047), (0.192, 0.022, 0.034), (0.200, 0.004, 0.024)]
    rings = []
    for s, w, h in last:
        ring = []
        for i in range(28):
            t = i * math.tau / 28
            ct, st = math.cos(t), math.sin(t)
            x = math.copysign(abs(ct) ** 0.8, ct) * w
            z = h / 2 + math.copysign(abs(st) ** (0.45 if st < 0 else 0.9), st) * h / 2
            ring.append(ground + f * s + side * x + V(0, 0, z + max(0.0, s - 0.12) * 0.12))
        rings.append(ring)
    loft(rings, "m_leather")
    outline = [(w + 0.006, s) for s, w, h in last] + [(-w - 0.006, s) for s, w, h in last[::-1]]
    sole = [ground + f * s + side * w + V(0, 0, max(0.0, s - 0.12) * 0.12) for w, s in outline]
    n = len(sole)
    mesh([p + V(0, 0, -0.010) for p in sole] + [p + V(0, 0, 0.012) for p in sole],
         [tuple(range(n))[::-1], tuple(range(n, 2 * n))] + [(i, (i + 1) % n, (i + 1) % n + n, i + n) for i in range(n)], "m_sole", bevel=0.004)
    tube([p + V(0, 0, 0.016) for p in sole] + [sole[0] + V(0, 0, 0.016)], 0.0028, "m_leatherdk", n=6)
    heel = ground + f * -0.040 + V(0, 0, -0.018)
    box(heel, (0.098, 0.062, 0.020), "m_sole", rot=(0, 0, heading), bevel=0.007)
    # strap over the instep with its buckle
    arc = [ground + f * 0.040 + side * (math.cos(t) * 0.064) + V(0, 0, 0.018 + math.sin(t) * 0.082) for t in (i * math.pi / 16 for i in range(17))]
    tube(arc, 0.011, "m_leatherdk", n=8, flat=0.35, power=0.5)
    p = arc[4]
    out = (side * math.cos(math.pi / 4) + Z * math.sin(math.pi / 4)).normalized()
    t1 = (arc[5] - arc[3]).normalized()
    t2 = out.cross(t1).normalized()
    c = p + out * 0.008
    tube([c + t1 * a_ + t2 * b_ for a_, b_ in ((-0.012, -0.015), (0.012, -0.015), (0.012, 0.015), (-0.012, 0.015), (-0.012, -0.015))], 0.0035, "m_steel", n=6)
    # the seam up the outside of the shaft
    tube([path[i] + side * (radii[i] + 0.001) for i in range(2, 20)], 0.0022, "m_leatherdk", n=6)


def leg(hip, knee, ankle, heading):
    h, k, a = Vector(hip), Vector(knee), Vector(ankle)
    shin = a + (k - a).normalized() * 0.185
    surface = limb_surface([h, h.lerp(k, 0.5), k, k.lerp(shin, 0.5) + V(0, 0.008, 0), shin], [0.094, 0.083, 0.061, 0.056, 0.046])
    mail(surface, 0)
    band(surface, 0.64, 0.675, 0.006, "m_leather", buckle=True)
    boot(a, k, heading)


# ---------------------------------------------------------------- falchion and wall shield

#          along   spine    edge   half thickness
BLADE = [(0.066, -0.024, 0.026, 0.0115), (0.180, -0.024, 0.031, 0.0105), (0.330, -0.025, 0.043, 0.0098), (0.470, -0.027, 0.065, 0.0092),
         (0.590, -0.028, 0.087, 0.0084), (0.665, -0.022, 0.086, 0.0072), (0.725, -0.004, 0.062, 0.0054), (0.772, 0.020, 0.029, 0.0016)]


def falchion(grip, tip):
    d = (Vector(tip) - Vector(grip)).normalized()
    face = V(0.10, -0.80, 0.60)
    face = (face - d * face.dot(d)).normalized()
    edge = d.cross(face).normalized()
    if edge.z > 0:  # belly downward
        edge, face = -edge, -face
    at = lambda s, e=0.0, f=0.0: Vector(grip) + d * s + edge * e + face * f
    rings = []
    for s, back, front, t in BLADE:
        w = front - back
        bevel, spine, mid = front - min(0.020, w * 0.4), back + min(0.008, w * 0.25), back + w * 0.42
        profile = [(back, t * 0.8), (spine, t), (mid, t), (bevel, t * 0.62), (front, 0), (bevel, -t * 0.62), (mid, -t), (spine, -t), (back, -t * 0.8)]
        rings.append([at(s, e, f) for e, f in profile])
    loft(rings, "m_blade", smooth=28)
    for f in (-1, 1):
        groove = [at(s, interp(BLADE, s)[0] + 0.017, f * interp(BLADE, s)[2]) for s in (0.095, 0.20, 0.33, 0.47, 0.58)]
        tube(groove, [0.003, 0.0055, 0.0055, 0.005, 0.0015], "m_steeldk", n=8, flat=0.5)
    # a stout cross, curling down to guard the knuckles
    tube([at(0.056, -0.088), at(0.052, 0.0), at(0.056, 0.085)], [0.0125, 0.019, 0.0125], "m_steel", n=14, flat=0.75, bevel=0.002)
    tube(smooth_path([at(0.056, 0.082), at(0.034, 0.103), at(0.002, 0.103), at(-0.022, 0.088)], 6), 0.0092, "m_steel", n=10)
    ball(at(0.057, -0.094), 0.016, 0.016, 0.016, "m_steel")
    box(at(0.066), (0.040, 0.034, 0.030), "m_steeldk", bevel=0.007)
    # grip wrapped in cord
    tube([at(-0.068), at(-0.01), at(0.048)], [0.0180, 0.0215, 0.0185], "m_leatherdk", n=16)
    helix = [at(-0.062 + i / 180 * 0.106, math.cos(i / 180 * math.tau * 9) * 0.0212, math.sin(i / 180 * math.tau * 9) * 0.0212) for i in range(181)]
    tube(helix, 0.0038, "m_leather", n=6)
    # the pommel is a little bell
    tube([at(-0.064), at(-0.080), at(-0.102), at(-0.118), at(-0.124)], [0.019, 0.024, 0.027, 0.036, 0.040], "m_steel", n=28, bevel=0.003)
    ball(at(-0.132), 0.013, 0.013, 0.013, "m_steeldk")


def bell_badge(c, h, m="m_white"):
    """Brevon's bell in relief, facing -Y, about h tall."""
    prof = [(0.52, -0.34), (0.50, -0.29), (0.40, -0.23), (0.31, -0.08), (0.28, 0.15), (0.22, 0.28), (0.11, 0.36), (0.002, 0.38)]
    lathe([(r * h, z * h) for r, z in prof], m, c=c, n=40, sy=0.22)
    for z, r, thick in ((-0.30, 0.51, 0.035), (-0.17, 0.375, 0.016), (0.20, 0.275, 0.016)):
        tube([c + V(math.sin(a) * r * h, -math.cos(a) * r * h * 0.23, z * h) for a in (-1.6 + i * 3.2 / 24 for i in range(25))], thick * h, m, n=8)
    ball(c + V(0, -0.05 * h, -0.45 * h), 0.11 * h, 0.07 * h, 0.11 * h, m, 16, 10)
    tube([c + V(math.cos(t) * 0.11 * h, -0.03 * h, (0.40 + math.sin(t) * 0.13) * h) for t in (i * math.pi / 12 for i in range(13))], 0.032 * h, m, n=8)


SH_W, SH_LOW, SH_HIGH = 0.272, -0.505, 0.415
SH_BAND = (0.035, 0.150)


def shield_point(a, b, lift=0.0):
    """a across, b up, on the curved face (which looks toward -Y before it is turned)."""
    return V(a, a * a * 0.90 - 0.050 - lift, b)


def shield():
    """The wall shield: tall, flat at head and foot, so a rank of them closes up."""
    cols = 40
    heights = sorted({round(SH_LOW + (SH_HIGH - SH_LOW) * j / 46, 4) for j in range(47)} | {SH_LOW + 0.012, SH_LOW + 0.030, SH_HIGH - 0.030, SH_HIGH - 0.012, *SH_BAND})
    rows = len(heights) - 1
    half = lambda b: SH_W - max(0.0, 0.030 - min(b - SH_LOW, SH_HIGH - b)) * 0.9  # corners taken off
    front, back = [], []
    for b in heights:
        for i in range(cols + 1):
            a = half(b) * (-1 + 2 * i / cols)
            front.append(shield_point(a, b, 0.012))
            back.append(shield_point(a, b, -0.020))
    faces, fm = [], []
    n = len(front)
    for j in range(rows):
        painted = 1 if SH_BAND[0] <= (heights[j] + heights[j + 1]) / 2 < SH_BAND[1] else 0
        for i in range(cols):
            q = (j * (cols + 1) + i, j * (cols + 1) + i + 1, (j + 1) * (cols + 1) + i + 1, (j + 1) * (cols + 1) + i)
            faces.append(q)
            fm.append(painted)
            faces.append(tuple(k + n for k in q[::-1]))
            fm.append(2)
    edge = list(range(cols + 1)) + [j * (cols + 1) + cols for j in range(1, rows + 1)] + [rows * (cols + 1) + i for i in range(cols - 1, -1, -1)] + [j * (cols + 1) for j in range(rows - 1, 0, -1)]
    for k, a in enumerate(edge):
        b = edge[(k + 1) % len(edge)]
        faces.append((a, b, b + n, a + n))
        fm.append(2)
    mesh(front + back, faces, ["m_blue", "m_white", "m_wood"], fm, smooth=50)
    # iron rim, bound on with rivets
    loop = [(front[a] + back[a]) / 2 for a in edge]
    tube(loop + loop[:2], 0.022, "m_steel", n=14, power=0.65, cap0=False, cap1=False)
    walked = 0.0
    for p, q in zip(loop, loop[1:] + loop[:1]):
        walked += (q - p).length
        if walked > 0.095:
            walked = 0.0
            rivet(q + V(0, -0.022, 0), 0.0092)
    across = lambda b, lift, reach=SH_W - 0.012: [shield_point(reach * (-1 + i / 12), b, lift) for i in range(25)]
    # iron shoe along the foot, where it stands on the ground
    tube(across(SH_LOW + 0.012, 0.018, SH_W - 0.022), 0.025, "m_steeldk", n=12, power=0.55, bevel=0.004)
    for i in range(6):
        rivet(shield_point(-0.21 + i * 0.084, SH_LOW + 0.012, 0.042), 0.010)
    # iron straps edging the white band, and one low down
    for b in (SH_BAND[0], SH_BAND[1], -0.285):
        tube(across(b, 0.015), 0.0095, "m_steeldk", n=8, flat=0.6)
        for i in range(7):
            rivet(shield_point(-0.222 + i * 0.074, b, 0.022), 0.0068)
    bell_badge(shield_point(0.0, 0.285, 0.014), 0.185)
    # the planks show as seams below the band
    for a in (-0.136, 0.0, 0.136):
        for lo, hi in ((SH_LOW + 0.045, -0.298), (-0.272, SH_BAND[0] - 0.014)):
            tube([shield_point(a, lo + (hi - lo) * i / 6, 0.012) for i in range(7)], 0.0024, "m_navy", n=6)
    # behind: two enarmes
    for z in (0.12, -0.08):
        tube(smooth_path([shield_point(-0.14, z, -0.022), V(-0.02, 0.060, z), shield_point(0.12, z + 0.03, -0.022)], 8), 0.018, "m_leatherdk", n=8, flat=0.3)
    for a, z in ((-0.14, 0.12), (0.12, 0.15), (-0.14, -0.08), (0.12, -0.05)):
        rivet(shield_point(a, z, -0.028), 0.011, "m_steeldk")


# ---------------------------------------------------------------- the man

def man():
    # hips and chest under the cloth
    def under(a, t):
        return BODY @ torso_point(a * math.tau, 1.47 - t * 0.57)
    mail(under, 0)
    turned(BODY, surcoat, True)
    turned(BODY, surcoat, False)
    turned(BODY, side_lacing)
    skirt()
    turned(BODY, belt)
    turned(BODY, pouch)
    turned(BODY, scabbard)
    # head
    head_at = Matrix.Translation((-0.028, -0.030, 1.628)) @ Matrix.Rotation(HEAD_YAW, 4, "Z")
    tube([V(-0.01, -0.02, 1.43), V(-0.025, -0.028, 1.58)], 0.068, "m_ringdk")
    turned(head_at, ball, V(0, -0.01, -0.01), 0.150, 0.150, 0.150, "black")
    turned(head_at, helmet)
    aventail(head_at)
    # legs: left leading, right back
    leg(V(0.105, -0.075, 0.865), V(0.178, -0.158, 0.470), V(0.188, -0.185, 0.085), math.radians(-6))
    leg(V(-0.065, 0.045, 0.865), V(-0.125, 0.050, 0.465), V(-0.168, 0.150, 0.065), math.radians(-14))
    # sword arm (right)
    grip, tip = V(-0.412, -0.118, 1.068), V(-0.865, -0.495, 1.690)
    axis = (tip - grip).normalized()
    arm(V(-0.178, 0.098, 1.350), V(-0.345, 0.150, 1.090), V(-0.425, -0.045, 1.055), grip, axis, V(-0.65, 0.55, -0.3))
    falchion(grip, tip)
    # shield arm (left)
    arm(V(0.155, -0.135, 1.350), V(0.198, -0.272, 1.095), V(0.045, -0.335, 1.110), V(-0.025, -0.355, 1.115), V(0.1, 0.1, 1.0), V(0.2, 0.9, -0.1))
    M = Matrix.Translation((-0.020, -0.440, 1.000)) @ Matrix.Rotation(math.radians(14), 4, "Z")
    turned(M, shield)


def build():
    for o in [o for o in bpy.data.objects if o.name.startswith("BH_") and any(c.name.startswith("BH_rm") for c in o.users_collection)]:
        bpy.data.objects.remove(o, do_unlink=True)
    for c in [c for c in bpy.data.collections if c.name.startswith("BH_rm")]:
        bpy.data.collections.remove(c)
    old = bpy.data.scenes.get(SCENE)
    scene = old or bpy.data.scenes.new(SCENE)
    for o in list(scene.collection.objects):
        bpy.data.objects.remove(o, do_unlink=True)
    for m in [m for m in bpy.data.materials if m.name.startswith("BH_m_") and m.users == 0]:
        bpy.data.materials.remove(m)
    for me in [me for me in bpy.data.meshes if me.name.startswith("BH_") and me.users == 0]:
        bpy.data.meshes.remove(me)
    if bpy.context.window:
        bpy.context.window.scene = scene
    rng.seed(5)
    c = bpy.data.collections.new("BH_rm_man")
    scene.collection.children.link(c)
    H["CUR"] = c
    man()
    # the same lights as the remaster sheets
    L = bpy.data.collections.new("BH_rm_lights")
    scene.collection.children.link(L)
    for name, energy, colour, rot in (("key", 3.4, (1.0, 0.95, 0.87), (50, 0, -38)), ("fill", 1.2, (0.74, 0.83, 1.0), (68, 0, 60)), ("rim", 3.2, (0.85, 0.90, 1.0), (55, 0, 155))):
        l = bpy.data.lights.new("BH_rm_" + name, "SUN")
        l.energy, l.color, l.angle = energy, colour, math.radians(10)
        o = bpy.data.objects.new("BH_rm_" + name, l)
        o.rotation_euler = tuple(math.radians(a) for a in rot)
        L.objects.link(o)
    cam = bpy.data.cameras.new("BH_rm_cam")
    cam.type = "ORTHO"
    o = bpy.data.objects.new("BH_rm_cam", cam)
    L.objects.link(o)
    scene.camera = o
    world = bpy.data.worlds.get("RM_world") or bpy.data.worlds.get("BH_world")
    scene.world = world
    scene.render.engine = "BLENDER_EEVEE"
    scene.render.film_transparent = True
    scene.view_settings.view_transform = "Standard"
    scene.render.image_settings.file_format = "PNG"
    scene.render.image_settings.color_mode = "RGBA"
    meshes = {o.data for o in c.objects}
    print("parts", len(c.objects), "unique triangles", sum(len(p.vertices) - 2 for m in meshes for p in m.polygons))


def render(outdir, azimuths=(-28,), size=(1000, 1200), frame=None, tag="remodel"):
    scene = bpy.data.scenes[SCENE]
    os.makedirs(outdir, exist_ok=True)
    for az in azimuths:
        a, e = math.radians(az), math.radians(9)
        to_eye = V(math.sin(a) * math.cos(e), -math.cos(a) * math.cos(e), math.sin(e))
        right = V(math.cos(a), math.sin(a), 0)
        up = to_eye.cross(right).normalized()
        if frame:
            centre, scale = Vector(frame[0]), frame[1]
        else:
            pts = [o.matrix_world @ Vector(c) for o in bpy.data.collections["BH_rm_man"].objects for c in o.bound_box]
            xs, ys, ds = [p.dot(right) for p in pts], [p.dot(up) for p in pts], [p.dot(to_eye) for p in pts]
            centre = right * (min(xs) + max(xs)) / 2 + up * (min(ys) + max(ys)) / 2 + to_eye * (min(ds) + max(ds)) / 2
            scale = max((max(ys) - min(ys)) * 1.06, (max(xs) - min(xs)) * 1.08 * size[1] / size[0])
        cam = scene.camera
        cam.data.ortho_scale = scale
        cam.location = centre + to_eye * 20
        cam.rotation_euler = to_eye.to_track_quat("Z", "Y").to_euler()
        scene.render.resolution_x, scene.render.resolution_y = size
        scene.render.filepath = os.path.join(outdir, f"{tag}_{az}.png")
        bpy.ops.render.render(write_still=True, scene=scene.name)

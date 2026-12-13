"""The map's and the battlefield's flora, built in Blender with world_kit.py and written to Data/meshes/flora.bin (IMSH v1).

    blender -b -P tools/blender/flora_models.py                    # build and write the pack
    blender -b -P tools/blender/flora_models.py -- --sheet out.png # also render a contact sheet

Run inside a live Blender (exec; set HERE to this folder first) `build()` returns the parts and leaves the open scenes alone.
Each kind has a few variants named `<kind>_<n>` (oak_0, spruce_2 ...); the game picks one by the plant's seed, turns it, stretches it
a little and colours its LEAF/LEAF2/STONE/STRAW slots (WorldKit3D.cs). Standing on z = 0, a tree about as tall as the code-built one
it replaces (an oak 5-6 m, a spruce 7.5 m, a birch 6 m) so the map's scale does not move. Triangle budgets are the point: the 4x map
holds 195k plants, so a tree is a few hundred triangles and small cover a few dozen.
"""
import math, os, sys, random, importlib

try:
    HERE = os.path.dirname(os.path.abspath(__file__))
except NameError:               # exec'd in a live Blender: the caller sets HERE
    pass
if HERE not in sys.path:
    sys.path.insert(0, HERE)
import world_kit as wk
importlib.reload(wk)
from world_kit import *


def bark_col(lo, hi, z1, moss=0.0, streak=4.0):
    """Bark: `lo` at the foot to `hi` at height z1, streaked along the trunk, mossy at the foot."""
    def f(p, n):
        k = 0.8 + 0.4 * (0.5 + 0.5 * fbm(V(p.x * streak, p.y * streak, p.z * 0.8)))
        c = mix(lo, hi, clamp((p.z + 0.2) / z1))
        if moss:
            c = mix(c, (0.20, 0.26, 0.10), moss * clamp(1 - p.z / 0.6))
        return tuple(x * k for x in c)
    return f


def tree_leaf(rng, zlo, zhi, centre, dark=0.6, bright=1.1, accent=0.1):
    """Leaf grey and slot for a crown spanning zlo..zhi: dark beneath, lit on top, patched, with lighter growth on sunlit faces."""
    off = V(rng.random() * 50, rng.random() * 50, rng.random() * 50)

    def grey(p, n):
        t = clamp((p.z - zlo) / (zhi - zlo))
        return lerp(dark, bright, t ** 0.9) * (1 + 0.12 * fbm(p * 0.8 + off))

    def slot(p, n):
        return LEAF2 if n.z > 0.45 and p.z > zlo + (zhi - zlo) * 0.4 and fbm(p * 1.3 + off) > accent else LEAF
    return grey, slot


def crown(s, lumps, rng, grey, slot, centre, k=0.45, amp=0.28, flat=0.8, soft=0.92):
    """Lay a crown's lumps [(centre, radii, base)] (base "ball", 48 triangles, or "ico", 20), each a little lighter or darker than the rest,
    the faces hidden inside the others left out."""
    for i, l in enumerate(lumps):
        c, r = l[0], l[1]
        base = l[2] if len(l) > 2 else "ball"
        tone = rng.uniform(0.93, 1.06)
        lump(s, c, r, rng, amp=amp, flat=flat, col=lambda p, n, t=tone: grey(p, n) * t, slot=slot, soft=soft, crown=(centre, k),
             keep=inside_others(lumps, i), base=base)


# ---------------------------------------------------------------- broadleaves

def oak(seed, wide=1.0, tall=1.0):
    """A spreading oak: a stout trunk with buttresses, three or four limbs, a crown of a dozen lobes with a ragged edge."""
    rng = random.Random(seed)
    s = Soup()
    trunk_h = rng.uniform(1.45, 1.95) * tall
    lean = V(rng.uniform(-0.3, 0.3), rng.uniform(-0.3, 0.3), 0)
    fork = lean + V(0, 0, trunk_h)
    bark = bark_col((0.28, 0.21, 0.15), (0.44, 0.34, 0.24), 2.6, moss=0.8)
    limb(s, [V(0, 0, -0.25), V(0, 0, 0.2), lean * 0.5 + V(0, 0, trunk_h * 0.6), fork], [0.52, 0.34, 0.27, 0.25], rng, sides=5, col=bark, rough=0.1)
    for k in range(4):                     # buttress fins
        a = rng.random() * math.tau
        d = V(math.cos(a), math.sin(a), 0)
        w = d.cross(UP) * 0.13
        s.tri(d * 0.22 + V(0, 0, 0.7), d * 1.0 + V(0, 0, -0.02) + w, d * 1.0 + V(0, 0, -0.02) - w, col=bark, slot=BARK, n=(d + UP * 0.8).normalized())
    nl = rng.choice((3, 4))
    a0 = rng.random() * math.tau
    ends = []
    for k in range(nl):
        a = a0 + k * math.tau / nl + rng.uniform(-0.35, 0.35)
        d = V(math.cos(a), math.sin(a), 0)
        E = fork + d * rng.uniform(1.25, 1.85) * wide + V(0, 0, rng.uniform(0.9, 1.7) * tall)
        mid = fork.lerp(E, 0.5) + V(0, 0, 0.2) - d * 0.1
        limb(s, [fork + V(0, 0, -0.1), mid, E], [0.21, 0.14, 0.07], rng, sides=3, col=bark, rough=0.12)
        ends.append((a, E))
    lumps = [(fork + V(rng.uniform(-.3, .3), rng.uniform(-.3, .3), 2.3 * tall), (1.45 * wide, 1.45 * wide, 1.05 * tall), "ball")]
    for k, (a, E) in enumerate(ends):
        lumps.append((E + V(0, 0, 0.45), (rng.uniform(1.2, 1.55) * wide, rng.uniform(1.2, 1.55) * wide, rng.uniform(0.95, 1.2)), "ball" if k < 2 else "ico"))
        a2 = a + math.tau / nl * 0.5 + rng.uniform(-0.2, 0.2)
        lumps.append((fork + V(math.cos(a2), math.sin(a2), 0) * rng.uniform(1.7, 2.3) * wide + V(0, 0, rng.uniform(0.7, 1.1)), (0.95 * wide, 0.95 * wide, 0.78), "ico"))
    for _ in range(2):
        a = rng.random() * math.tau
        r = rng.uniform(0.5, 0.8)
        lumps.append((fork + V(math.cos(a), math.sin(a), 0) * rng.uniform(2.1, 2.9) * wide + V(0, 0, rng.uniform(0.9, 2.1)), (r, r, rng.uniform(0.45, 0.65)), "ico"))
    zlo = min(l[0].z - l[1][2] for l in lumps)
    zhi = max(l[0].z + l[1][2] for l in lumps)
    grey, slot = tree_leaf(rng, zlo, zhi, fork)
    crown(s, lumps, rng, grey, slot, fork + V(0, 0, 1.3))
    occlude(s, reach=1.2, floor=0.55)
    normalize(s)
    return s


# ---------------------------------------------------------------- conifers

def tier(s, zi, hi, Ri, n, rng, grey, tip_slot, droop=0.42):
    """One skirt of a spruce: a star of boughs, tips hanging, notches between, dark beneath."""
    ph = rng.random() * math.tau
    A = V(0, 0, zi + hi)
    tips, notches = [], []
    for j in range(n):
        a = ph + j * math.tau / n + rng.uniform(-0.12, 0.12)
        rho = Ri * rng.uniform(0.86, 1.12)
        tips.append(V(math.cos(a) * rho, math.sin(a) * rho, zi - droop * Ri * 0.35 * rng.uniform(0.7, 1.2)))
        b = a + math.pi / n
        notches.append(V(math.cos(b) * Ri * 0.56, math.sin(b) * Ri * 0.56, zi + hi * 0.16 + rng.uniform(-0.05, 0.05)))
    faces = []
    for j in range(n):
        faces.append((0, 1 + j, 1 + n + j))
        faces.append((0, 1 + n + j, 1 + (j + 1) % n))
    s.mesh([A] + tips + notches, faces, col=lambda p, nn: grey(p, Ri, zi), slot=tip_slot, flat=0.5)
    U = V(0, 0, zi + hi * 0.22)
    faces2 = []
    for j in range(n):
        faces2.append((0, 1 + n + j, 1 + j))
        faces2.append((0, 1 + (j + 1) % n, 1 + n + j))
    s.mesh([U] + tips + notches, faces2, col=0.42, slot=LEAF, flat=0.4)


def spruce(seed, H=7.4, R=2.0, tiers=7, tips=8):
    """A spruce: a tall cone of drooping skirts, lighter at the tips."""
    rng = random.Random(seed)
    s = Soup()
    bark = bark_col((0.20, 0.15, 0.11), (0.32, 0.24, 0.17), 2.0)
    limb(s, [V(0, 0, -0.25), V(0, 0, 0.9), V(0, 0, 1.8)], [0.30, 0.22, 0.14], rng, sides=5, col=bark)
    off = V(rng.random() * 50, rng.random() * 50, rng.random() * 50)
    z_first, z_last = 0.85, H - 2.2

    def tip_slot(p, nn):
        return LEAF2 if math.hypot(p.x, p.y) > 0.75 and nn.z > 0.1 and fbm(p * 0.9 + off) > -0.08 else LEAF
    for i in range(tiers):
        t = i / (tiers - 1)
        zi = lerp(z_first, z_last, t ** 1.05)
        Ri = R * (1 - 0.9 * t ** 1.05) * rng.uniform(0.94, 1.06) + 0.18
        hi = lerp(1.9, 1.3, t)
        n = tips if t < 0.65 else max(5, tips - 2)

        def grey(p, R_, z0, t=t):
            r = clamp(math.hypot(p.x, p.y) / R_)
            return (0.50 + 0.6 * r ** 1.1) * (0.9 + 0.2 * t) * (1 + 0.12 * fbm(p * 1.1 + off))
        tier(s, zi, hi, Ri, n, rng, grey, tip_slot)
    occlude(s, reach=1.0, floor=0.55)
    normalize(s)
    return s


def pine(seed, H=7.4):
    """A Scots pine: a bare, leaning, orange-barked trunk under a few flat clouds of needles."""
    rng = random.Random(seed)
    s = Soup()
    lean = V(rng.uniform(-0.5, 0.5), rng.uniform(-0.5, 0.5), 0)
    pts = [V(0, 0, -0.25), lean * 0.1 + V(0.1, 0, 1.3), lean * 0.35 + V(-0.05, 0.1, 3.0), lean * 0.7 + V(0.15, 0, 4.8), lean + V(0.05, 0.05, H * 0.8)]
    radii = [0.34, 0.26, 0.2, 0.15, 0.1]

    def bark(p, n):
        k = 0.8 + 0.4 * (0.5 + 0.5 * fbm(V(p.x * 4, p.y * 4, p.z * 0.8)))
        c = mix((0.27, 0.20, 0.15), (0.62, 0.34, 0.20), clamp((p.z - 2.2) / 3.2))
        return tuple(x * k for x in c)
    limb(s, pts, radii, rng, sides=5, col=bark, rough=0.1)
    T = pts[-1]
    pads = [(T + V(0, 0, 0.5), (1.75, 1.75, 0.72), "ball"), (T + V(0, 0, 1.35), (0.95, 0.95, 0.5), "ico")]
    a0 = rng.random() * math.tau
    for k in range(3):
        a = a0 + k * math.tau / 3 + rng.uniform(-0.3, 0.3)
        d = V(math.cos(a), math.sin(a), 0)
        r = rng.uniform(1.15, 1.4)
        c = T + d * rng.uniform(1.3, 1.7) + V(0, 0, -rng.uniform(0.2, 1.6))
        pads.append((c, (r, r, rng.uniform(0.55, 0.65)), "ico"))
        limb(s, [T + V(0, 0, -rng.uniform(0.4, 1.4)), c * 0.5 + T * 0.5 + V(0, 0, -0.1), c + V(0, 0, -0.25)], [0.1, 0.07, 0.05], rng, sides=4, col=bark)
    zlo = min(l[0].z - l[1][2] for l in pads)
    zhi = max(l[0].z + l[1][2] for l in pads)
    grey, slot = tree_leaf(rng, zlo, zhi, T, dark=0.55, bright=1.1)
    crown(s, pads, rng, grey, slot, T + V(0, 0, 0.3), k=0.3, amp=0.3, flat=0.55)
    occlude(s, reach=1.1, floor=0.55)
    normalize(s)
    return s


def birch(seed, H=6.0):
    """A silver birch: a slim white trunk barred with black, a light crown of small lobes that hang at the edge."""
    rng = random.Random(seed)
    s = Soup()
    lean = V(rng.uniform(-0.3, 0.3), rng.uniform(-0.3, 0.3), 0)
    n = 7
    pts = [lean * (i / (n - 1)) ** 1.6 + V(0.12 * math.sin(i * 0.9 + seed), 0.1 * math.cos(i * 0.7), (H * 0.72) * i / (n - 1)) for i in range(n)]
    pts[0] = V(0, 0, -0.2)
    radii = [lerp(0.20, 0.07, i / (n - 1)) for i in range(n)]
    marks = [rng.random() < 0.38 for _ in range(n)]

    def bark(p, nn):
        i = clamp(p.z / (H * 0.72)) * (n - 1)
        dark = marks[min(n - 1, int(i + 0.5))] and fbm(V(p.x * 6, p.y * 6, p.z * 3)) > -0.15
        base = (0.11, 0.10, 0.09) if dark else (0.80, 0.78, 0.72)
        return mix(base, (0.34, 0.30, 0.24), clamp(1 - p.z / 0.35) * 0.6)
    limb(s, pts, radii, rng, sides=5, col=bark, rough=0.06, flat=0.3)
    T = pts[-1]
    lumps = [(T + V(0.05, 0, 0.9), (0.85, 0.85, 1.25), "ball"), (T + V(0.55, 0.2, 0.1), (0.7, 0.7, 0.8), "ball"), (T + V(-0.5, -0.3, 0.0), (0.72, 0.72, 0.85), "ball"),
             (T + V(0.1, -0.6, -0.5), (0.62, 0.62, 0.7), "ico"), (T + V(-0.2, 0.55, -0.4), (0.6, 0.6, 0.72), "ico"), (T + V(0.0, 0.0, 1.85), (0.55, 0.55, 0.7), "ico")]
    a = rng.random() * math.tau
    lumps.append((T + V(math.cos(a), math.sin(a), 0) * 0.85 + V(0, 0, -rng.uniform(0.7, 1.3)), (0.5, 0.5, 0.65), "ico"))
    for l in lumps[1:3]:
        c = l[0]
        limb(s, [T + V(0, 0, -0.5), (T + c) * 0.5 + V(0, 0, -0.3), c + V(0, 0, -0.2)], [0.05, 0.035, 0.02], rng, sides=3, col=bark, cap=False)
    zlo = min(l[0].z - l[1][2] for l in lumps)
    zhi = max(l[0].z + l[1][2] for l in lumps)
    grey, slot = tree_leaf(rng, zlo, zhi, T, dark=0.72, bright=1.12, accent=0.0)
    crown(s, lumps, rng, grey, slot, T + V(0, 0, 0.5), k=0.4)
    occlude(s, reach=1.0, floor=0.62)
    normalize(s)
    return s



# ---------------------------------------------------------------- dead trees, palms

def dead(seed, H=4.6):
    """A dead tree: a silvered, twisted trunk and a few bare limbs that fork and end in points."""
    rng = random.Random(seed)
    s = Soup()

    def wood(p, n):
        k = 0.8 + 0.4 * (0.5 + 0.5 * fbm(V(p.x * 5, p.y * 5, p.z * 1.4)))
        return tuple(x * k for x in mix((0.30, 0.27, 0.23), (0.52, 0.48, 0.42), clamp(p.z / H)))
    lean = V(rng.uniform(-0.5, 0.5), rng.uniform(-0.5, 0.5), 0)
    pts = [V(0, 0, -0.25), V(0.08, -0.05, H * 0.3), lean * 0.5 + V(-0.1, 0.1, H * 0.62), lean + V(0, 0.05, H)]
    limb(s, pts, [0.42, 0.28, 0.17, 0.03], rng, sides=5, col=wood, rough=0.16, cap=False)
    for k in range(rng.choice((4, 5))):
        t = 0.38 + 0.5 * k / 4 + rng.uniform(-0.05, 0.05)
        base = pts[0].lerp(pts[-1], t) + V(0, 0, 0)
        a = rng.random() * math.tau + k * 2.4
        d = V(math.cos(a), math.sin(a), 0)
        L = (1.5 - 0.7 * t) * rng.uniform(0.8, 1.2) * (H / 4.6)
        mid = base + d * L * 0.5 + V(0, 0, L * 0.3)
        end = base + d * L + V(0, 0, L * rng.uniform(0.35, 0.8))
        limb(s, [base, mid, end], [0.1, 0.06, 0.01], rng, sides=3, col=wood, rough=0.15, cap=False)
        if rng.random() < 0.7:
            fb = base.lerp(end, 0.55)
            a2 = a + rng.choice((-1, 1)) * rng.uniform(0.6, 1.1)
            d2 = V(math.cos(a2), math.sin(a2), 0)
            limb(s, [fb, fb + d2 * L * 0.38 + V(0, 0, L * 0.3)], [0.045, 0.01], rng, sides=3, col=wood, rough=0.1, cap=False)
    occlude(s, reach=0.8, floor=0.6, slots=(BARK,))
    return s


def palm(seed, H=5.0):
    """A date palm: a leaning, ringed trunk and a crown of arching fronds, their leaflets hanging in a jagged fringe."""
    rng = random.Random(seed)
    s = Soup()
    a = rng.random() * math.tau
    lean = V(math.cos(a), math.sin(a), 0) * rng.uniform(0.5, 0.9)
    n = 6
    pts = [lean * (i / (n - 1)) ** 2 + V(0, 0, H * i / (n - 1)) for i in range(n)]
    pts[0] = V(0, 0, -0.25)
    radii = [lerp(0.24, 0.15, i / (n - 1)) for i in range(n)]

    def bark(p, nn):
        ring = int(p.z / 0.42)
        k = 0.74 if ring % 2 else 1.0
        return tuple(x * k * (0.9 + 0.2 * (0.5 + 0.5 * fbm(V(p.x * 6, p.y * 6, p.z * 2)))) for x in (0.52, 0.42, 0.30))
    limb(s, pts, radii, rng, sides=5, col=bark, rough=0.05, flat=0.2)
    T = pts[-1]
    nf = 9
    a0 = rng.random() * math.tau
    for i in range(nf):
        a = a0 + i * math.tau / nf + rng.uniform(-0.15, 0.15)
        d = V(math.cos(a), math.sin(a), 0)
        side = d.cross(UP)
        L = rng.uniform(1.9, 2.5) * (1.0 if i % 2 else 0.85)
        lift = rng.uniform(0.2, 0.6) if i % 3 else 1.1
        cl = [T + V(0, 0, 0.1), T + d * L * 0.4 + V(0, 0, lift), T + d * L * 0.75 + V(0, 0, lift * 0.6), T + d * L + V(0, 0, -0.45 - 0.3 * (i % 2))]
        for j in range(3):
            w0, w1 = 0.30 * (1 - j / 3) + 0.04, 0.30 * (1 - (j + 1) / 3) + 0.04
            p0, p1 = cl[j], cl[j + 1]
            lo = (0.62 + 0.5 * j / 3)
            sd = (p1 - p0).cross(side).normalized()
            nn = (V(0, 0, 1) * 0.8 + d * 0.3).normalized()
            for sg in (-1, 1):
                q0 = p0 + side * sg * w0 * 0.1
                e0 = p0 + side * sg * (w0 + 0.22) + V(0, 0, -0.18 - 0.12 * j)
                e1 = p1 + side * sg * (w1 + 0.22) + V(0, 0, -0.2 - 0.12 * j)
                q1 = p1 + side * sg * w1 * 0.1
                s.quad(q0, e0, e1, q1, col=lambda p, nv, lo=lo: lo * (1 + 0.1 * fbm(p * 1.5)), slot=LEAF, n=nn)
    occlude(s, reach=1.0, floor=0.6, slots=(LEAF, BARK))
    normalize(s, slots=(LEAF,))
    return s


# ---------------------------------------------------------------- small cover

def bush(seed, kind=0):
    """A shrub: a few leafy lobes squat on the ground; kind 1 carries berries."""
    rng = random.Random(seed)
    s = Soup()
    specs = {
        0: [(V(0, 0, 0.34), (0.95, 0.85, 0.62), "ball"), (V(0.75, 0.2, 0.2), (0.55, 0.5, 0.4), "ico")],
        1: [(V(0, 0, 0.46), (0.8, 0.8, 0.7), "ball"), (V(-0.62, 0.3, 0.2), (0.5, 0.5, 0.38), "ico"), (V(0.5, -0.45, 0.18), (0.5, 0.5, 0.34), "ico")],
        2: [(V(-0.42, 0, 0.26), (0.7, 0.6, 0.5), "ico"), (V(0.38, 0.1, 0.3), (0.78, 0.66, 0.56), "ico"), (V(0.0, -0.5, 0.18), (0.5, 0.45, 0.34), "ico")],
    }[kind]
    zhi = max(c.z + r[2] for c, r, _ in specs)
    off = V(rng.random() * 40, rng.random() * 40, 0)

    def grey(p, n):
        return lerp(0.6, 1.1, clamp(p.z / zhi) ** 0.9) * (1 + 0.14 * fbm(p * 2 + off))

    def slot(p, n):
        return LEAF2 if n.z > 0.5 and fbm(p * 2.2 + off) > 0.05 else LEAF
    crown(s, specs, rng, grey, slot, V(0, 0, 0.3), k=0.35, amp=0.25, flat=0.6, soft=0.9)
    if kind == 1:
        for _ in range(7):
            a = rng.random() * math.tau
            c = V(math.cos(a) * 0.55, math.sin(a) * 0.55, rng.uniform(0.35, 0.8))
            c = c * 0.9 + V(0, 0, 0.05)
            n = c.normalized()
            r = 0.05
            s.tri(c + n * r, c + n.cross(UP).normalized() * r, c + UP.cross(n).cross(n).normalized() * r, col=(0.55, 0.12, 0.10), slot=FIX, n=n)
    occlude(s, reach=0.7, floor=0.6)
    normalize(s)
    return s


def tuft(seed, count=7, h=0.95, spread=0.5):
    """A tussock: blades arching out of one root, darker at the foot, lighter at the tip."""
    rng = random.Random(seed)
    s = Soup()
    for i in range(count):
        a = i * math.tau / count + rng.uniform(-0.3, 0.3)
        d = V(math.cos(a), math.sin(a), 0)
        base = d * rng.uniform(0, spread * 0.25)
        ht = h * rng.uniform(0.65, 1.15)
        tip = base + d * rng.uniform(0.35, 0.8) * ht + V(0, 0, ht * 0.85)
        mid = base.lerp(tip, 0.5) + V(0, 0, 0.08 * ht) - d * 0.05
        w = 0.085 * rng.uniform(0.8, 1.2)
        side = d.cross(UP).normalized()
        nn = (UP * 0.75 + d * 0.35).normalized()
        grey = lambda p, n, ht=ht: lerp(0.5, 1.15, clamp(p.z / ht))
        slot = lambda p, n, ht=ht: LEAF2 if p.z > ht * 0.62 else LEAF
        s.quad(base - side * w, base + side * w, mid + side * w * 0.8, mid - side * w * 0.8, col=grey, slot=slot, n=nn)
        s.tri(mid - side * w * 0.8, mid + side * w * 0.8, tip, col=grey, slot=slot, n=nn)
    normalize(s)
    return s


def heather(seed, mats=3):
    """Heather: low flat mats of bloom."""
    rng = random.Random(seed)
    s = Soup()
    lumps = []
    for i in range(mats):
        a = rng.random() * math.tau
        r = rng.uniform(0.6, 0.95)
        lumps.append((V(math.cos(a), math.sin(a), 0) * (0.0 if i == 0 else rng.uniform(0.5, 0.9)) + V(0, 0, 0.07), (r, r, 0.26), "ico"))
    off = V(rng.random() * 40, rng.random() * 40, 0)
    crown(s, lumps, rng, lambda p, n: lerp(0.62, 1.1, clamp(p.z / 0.3)) * (1 + 0.2 * fbm(p * 3 + off)), lambda p, n: LEAF2 if n.z > 0.6 and fbm(p * 3 + off) > 0.1 else LEAF,
          V(0, 0, 0), k=0.2, amp=0.3, flat=0.4, soft=0.9)
    occlude(s, reach=0.5, floor=0.65)
    normalize(s)
    return s


def rock(seed, detail=1, size=0.9, cuts=3, squash=0.62, moss=False):
    """A boulder: an icosphere pushed out of true and sliced flat on a few sides, so it has edges; moss on top if asked."""
    rng = random.Random(seed)
    s = Soup()
    verts, faces = ico(detail)
    off = V(rng.random() * 60, rng.random() * 60, rng.random() * 60)
    spin = Matrix.Rotation(rng.random() * math.tau, 3, V(rng.random() - 0.5, rng.random() - 0.5, rng.random() - 0.5).normalized())
    P = []
    for u in verts:
        u = spin @ u
        k = 1 + 0.34 * noise.noise(u * 1.4 + off)
        P.append(V(u.x * size * k, u.y * size * k * rng.uniform(0.9, 1.1), u.z * size * k * squash))
    for _ in range(cuts):
        nrm = V(rng.uniform(-1, 1), rng.uniform(-1, 1), rng.uniform(0.0, 1.1)).normalized()
        d = size * rng.uniform(0.55, 0.78) * (1 if nrm.z < 0.5 else squash * 1.1)
        P = [p - nrm * max(0.0, p.dot(nrm) - d) for p in P]
    zmax = max(p.z for p in P)
    P = [V(p.x, p.y, p.z + zmax * 0.5 * 0.9) for p in P]      # sits in the ground a little
    zmax = max(p.z for p in P)
    off2 = V(rng.random() * 30, rng.random() * 30, 0)

    def grey(p, n):
        return lerp(0.7, 1.12, clamp(p.z / zmax)) * (0.95 + 0.1 * fbm(p * 3 + off2)) * (1.08 if n.z > 0.5 else 0.94)

    def slot(p, n):
        return LEAF if moss and n.z > 0.62 and p.z > zmax * 0.35 else STONE
    s.mesh(P, faces, col=grey, slot=slot, flat=0.85, outward=V(0, 0, zmax * 0.4))
    occlude(s, reach=0.7, floor=0.62)
    normalize(s, slots=(STONE,))
    return s

# ---------------------------------------------------------------- the pack

def build():
    parts = {}
    for i, (w, t) in enumerate(((1.0, 1.0), (1.12, 0.94), (0.92, 1.08), (1.05, 1.0))):
        parts[f"oak_{i}"] = oak(101 + i * 7, w, t)
    for i in range(3):
        parts[f"spruce_{i}"] = spruce(201 + i * 5, H=7.0 + i * 0.5, R=1.9 + 0.15 * i, tiers=6 + i, tips=7 + i % 2)
    for i in range(2):
        parts[f"pine_{i}"] = pine(301 + i * 11, H=7.2 + i * 0.5)
    for i in range(2):
        parts[f"birch_{i}"] = birch(401 + i * 13, H=5.8 + i * 0.4)
    for i in range(3):
        parts[f"dead_{i}"] = dead(501 + i * 17, H=4.0 + i * 0.5)
    for i in range(2):
        parts[f"palm_{i}"] = palm(601 + i * 19, H=4.6 + i * 0.7)
    for i in range(3):
        parts[f"bush_{i}"] = bush(701 + i * 23, i)
    for i, (n, h, sp) in enumerate(((7, 0.95, 0.5), (6, 0.8, 0.45), (8, 1.1, 0.55))):
        parts[f"tuft_{i}"] = tuft(801 + i * 29, n, h, sp)
    for i in range(2):
        parts[f"heather_{i}"] = heather(901 + i * 31, 2 + i)
    for i, (d, sz, cuts, moss) in enumerate(((1, 0.95, 3, True), (1, 0.8, 4, False), (0, 0.7, 3, True), (0, 0.55, 3, False), (1, 1.15, 4, False))):
        parts[f"rock_{i}"] = rock(1001 + i * 37, d, sz, cuts, moss=moss)
    return parts


def main():
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    root = os.path.dirname(os.path.dirname(HERE))
    parts = build()
    write_pack(os.path.join(root, "Data", "meshes", "flora.bin"), parts)
    for name, soup in parts.items():
        print(f"flora {name}: {soup.tris()} tris")
    print("flora total", sum(p.tris() for p in parts.values()))


if __name__ == "__main__":
    main()

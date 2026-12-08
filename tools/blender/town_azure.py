"""The Azure (Brevon) settlement models: pale limestone, timber frames over plaster, steep slate. Run by town_models.py (into its
namespace). Same footprints as the Skar ones, so one layout serves both. ROOF takes each placed piece's roof colour; CANVAS is
the plaster."""

ROOF = 16
if len(cm.SLOT_PREVIEW) <= ROOF:
    cm.SLOT_PREVIEW.append((.05, .09, .22))


# ---------------------------------------------------------------- masonry, frames, roofs

def ashlar(m, c, h, slot=STONE, t=1.0, rot=None):
    """A plain six-faced block wound outward: a quarter of a bevelled box's triangles, for the hundreds a wall takes."""
    r = rot or Matrix.Identity(3)
    c = Vector(c)
    P = lambda x, y, z: c + r @ V(x * h[0], y * h[1], z * h[2])
    for q in (((-1, -1, 1), (1, -1, 1), (1, 1, 1), (-1, 1, 1)), ((1, -1, -1), (-1, -1, -1), (-1, 1, -1), (1, 1, -1)),
              ((-1, 1, 1), (1, 1, 1), (1, 1, -1), (-1, 1, -1)), ((-1, -1, -1), (1, -1, -1), (1, -1, 1), (-1, -1, 1)),
              ((1, -1, 1), (1, -1, -1), (1, 1, -1), (1, 1, 1)), ((-1, -1, -1), (-1, -1, 1), (-1, 1, 1), (-1, 1, -1))):
        m.face([P(*v) for v in q], slot, t)


def masonry(m, x0, x1, y0, y1, z, thick=0.22, course=0.32, block=0.62, gaps=(), slot=STONE):
    """Dressed blocks in courses on a face at depth z (its front is z + thick / 2). gaps = [(x0, x1, y0, y1)] openings."""
    y = y0
    row = 0
    while y < y1 - 0.01:
        h = min(course, y1 - y)
        x = x0
        w = block * (0.5 if row % 2 else 1.0)
        while x < x1 - 0.01:
            e = min(x1, x + w)
            spans = [(x, e)]
            for gx0, gx1, gy0, gy1 in gaps:
                if y + h > gy0 + 0.02 and y < gy1 - 0.02:
                    spans = [q for a, b in spans for q in ((a, min(b, gx0)), (max(a, gx1), b)) if q[1] - q[0] > 0.03]
            for a, b in spans:
                ashlar(m, ((a + b) / 2, y + h / 2, z), ((b - a) / 2 - 0.012, h / 2 - 0.012, thick / 2), slot, tone(0.13))
            x = e
            w = block * (0.85 + 0.3 * rng.random())
        y += h
        row += 1


def walls(m, hw, hd, y0, y1, gaps=(), slot=STONE, thick=0.2):
    """Four stone walls of a house; `gaps` open the front only."""
    masonry(m, -hw, hw, y0, y1, hd, thick, gaps=gaps, slot=slot)
    masonry(m, -hw, hw, y0, y1, -hd, thick, slot=slot)
    for s in (-1, 1):
        sub = Model()
        masonry(sub, -hd, hd, y0, y1, 0, thick, slot=slot)
        merge(m, sub, Matrix.Translation((s * hw, 0, 0)) @ Matrix.Rotation(math.pi / 2, 4, 'Y'))


def beam(m, a, b, w=0.07, d=0.05):
    a, b = Vector(a), Vector(b)
    v = b - a
    m.box(a.lerp(b, 0.5), (w, v.length / 2, d), DARKWOOD, tone(0.1), rot=V(0, 1, 0).rotation_difference(v.normalized()).to_matrix())


def plaster(m, x0, x1, y0, y1, z):
    m.face([V(x0, y0, z), V(x1, y0, z), V(x1, y1, z), V(x0, y1, z)], CANVAS, 1.08)


def framed(m, x0, x1, y0, y1, z, bays, brace=True):
    """A plaster panel with its timber frame, `bays` bays wide, on a face looking +z."""
    plaster(m, x0, x1, y0, y1, z)
    w = (x1 - x0) / bays
    for y in (y0, (y0 + y1) / 2, y1):
        beam(m, (x0, y, z + 0.03), (x1, y, z + 0.03))
    for i in range(bays + 1):
        beam(m, (x0 + i * w, y0, z + 0.04), (x0 + i * w, y1, z + 0.04))
    if brace:
        for i in range(bays):
            a, b = x0 + i * w, x0 + (i + 1) * w
            if i % 2 == 0:
                beam(m, (a, y0, z + 0.035), (b, (y0 + y1) / 2, z + 0.035), 0.05, 0.03)
            else:
                beam(m, (b, y0, z + 0.035), (a, (y0 + y1) / 2, z + 0.035), 0.05, 0.03)


def framed_box(m, hw, hd, y0, y1, bays=3):
    """A framed upper storey, all four faces."""
    for yaw, half, depth in ((0, hw, hd), (math.pi, hw, hd), (math.pi / 2, hd, hw), (-math.pi / 2, hd, hw)):
        sub = Model()
        framed(sub, -half, half, y0, y1, 0, bays)
        merge(m, sub, Matrix.Rotation(yaw, 4, 'Y') @ Matrix.Translation((0, 0, depth)))


def slates(m, x0, x1, eave, ridge, half, rows=12, slot=ROOF, width=0.26):
    shingles(m, x0, x1, eave, ridge, half, sag=0.02, rows=rows, width=width, slot=slot, ridge_beam=False)
    m.tube(V(x0 - 0.05, ridge + 0.08, 0), V(x1 + 0.05, ridge + 0.08, 0), 0.07, 0.07, IRON, segs=6)


def stone_gable(m, x, eave, ridge, half, face, slot=STONE):
    """A gable end in courses, narrowing to the ridge."""
    y = eave
    while y < ridge - 0.1:
        h = min(0.3, ridge - y)
        w = half * (1 - (y + h / 2 - eave) / (ridge - eave))
        z = -w
        while z < w - 0.02:
            e = min(w, z + 0.5 + 0.2 * rng.random())
            ashlar(m, (x, y + h / 2, (z + e) / 2), (0.08, h / 2 - 0.012, (e - z) / 2 - 0.012), slot, tone(0.13))
            z = e
        y += h


def arch_door(m, x, z, w, h):
    """A round-headed door of planks in a ring of voussoirs, its front at z."""
    r = w / 2
    spring = h - r
    pts = [V(x - r, 0, z - 0.06), V(x + r, 0, z - 0.06)] + [V(x + r * math.cos(i / 10 * math.pi), spring + r * math.sin(i / 10 * math.pi), z - 0.06) for i in range(11)]
    m.face(pts, LINING, 1.0)
    for i in range(6):
        a = x - r + (i + 0.5) * w / 6
        top = spring + math.sqrt(max(0, r * r - (a - x) ** 2))
        m.box((a, top / 2, z - 0.03), (w / 12 - 0.008, top / 2 - 0.01, 0.025), WOOD, tone(0.16))
    for y in (h * 0.2, h * 0.62):
        m.box((x, y, z + 0.005), (r * 0.9, 0.03, 0.012), IRON)
    for s in (-1, 1):
        y = 0
        while y < spring - 0.01:
            m.box((x + s * (r + 0.1), y + 0.14, z + 0.04), (0.11, 0.132, 0.1), STONE, 1.15 * tone(0.1))
            y += 0.28
    for i in range(9):
        a = (i + 0.5) / 9 * math.pi
        m.box((x + (r + 0.1) * math.cos(a), spring + (r + 0.1) * math.sin(a), z + 0.04), (0.11, (r + 0.1) * math.pi / 18 - 0.008, 0.1), STONE,
              1.15 * tone(0.1), rot=Matrix.Rotation(a, 3, 'Z'))


def cross_window(m, x, y, z, w=0.5, h=0.65, shutters=False):
    """A stone-framed window with a mullion and transom, its front at z."""
    m.face([V(x - w / 2, y - h / 2, z - 0.02), V(x + w / 2, y - h / 2, z - 0.02), V(x + w / 2, y + h / 2, z - 0.02), V(x - w / 2, y + h / 2, z - 0.02)], LINING, 1.15)
    for dy in (-h / 2 - 0.045, h / 2 + 0.045):
        m.box((x, y + dy, z + 0.02), (w / 2 + 0.1, 0.045, 0.06), STONE, 1.25)
    for dx in (-w / 2 - 0.035, w / 2 + 0.035):
        m.box((x + dx, y, z + 0.01), (0.035, h / 2, 0.04), STONE, 1.2)
    m.box((x, y, z + 0.005), (0.022, h / 2, 0.02), STONE, 1.2)
    m.box((x, y + h * 0.12, z + 0.005), (w / 2, 0.02, 0.02), STONE, 1.2)
    if shutters:
        for s in (-1, 1):
            m.box((x + s * (w / 2 + 0.22), y, z + 0.03), (0.13, h / 2, 0.02), CLOTH, 0.9)


def chimney(m, x, z, y0, y1):
    masonry(m, x - 0.25, x + 0.25, y0, y1, z, 0.46, 0.22, 0.28)
    m.box((x, y1 + 0.05, z), (0.31, 0.05, 0.29), STONE, 1.25)
    for dx in (-0.1, 0.12):
        m.lathe(V(x + dx, y1 + 0.1, z), [(0.08, 0), (0.065, 0.2)], RED, 0.8, segs=8, smooth=False)


def dormer(m, x, y, z, w=0.7):
    """A little gabled window standing out of a front slope, its face at z."""
    plaster(m, x - w / 2, x + w / 2, y, y + 0.55, z)
    cross_window(m, x, y + 0.28, z + 0.02, w * 0.55, 0.38)
    for s in (-1, 1):
        m.face([V(x + s * (w / 2 + 0.1), y + 0.5, z + 0.08), V(x, y + 0.95, z + 0.08), V(x, y + 0.95, z - 0.7), V(x + s * (w / 2 + 0.1), y + 0.5, z - 0.7)][::s], ROOF, tone(0.1))
        beam(m, (x + s * (w / 2 + 0.1), y + 0.5, z + 0.09), (x, y + 0.96, z + 0.09), 0.04, 0.03)
        m.face([V(x + s * w / 2, y, z), V(x + s * w / 2, y + 0.55, z), V(x + s * w / 2, y + 0.55, z - 0.5)], CANVAS, 0.9)
    m.face([V(x - w / 2, y + 0.55, z), V(x + w / 2, y + 0.55, z), V(x, y + 0.9, z)], CANVAS, 1.0)


def cone(m, c, r, h, segs=18, rings=7):
    """A pepper-pot roof: rings of slates, each its own tone, a lead finial."""
    c = Vector(c)
    P = lambda i, k, lift: c + V(math.cos(i / segs * math.tau) * r * (1 - k / rings) * (1 + lift), h * k / rings, math.sin(i / segs * math.tau) * r * (1 - k / rings) * (1 + lift))
    for k in range(rings):
        for i in range(segs):
            j = i + (0.5 if k % 2 else 0)
            m.face([P(j, k, 0.07), P(j, k + 1, 0), P(j + 1, k + 1, 0), P(j + 1, k, 0.07)], ROOF, tone(0.2))
    m.tube(c + V(0, h - 0.05, 0), c + V(0, h + 0.45, 0), 0.04, 0.015, IRON, segs=6)
    m.rock(c + V(0, h + 0.2, 0), 0.09, STEEL, 1.0, 1.0, seed=1)
    m.face([c + V(0, h + 0.45, 0), c + V(0.34, h + 0.37, 0), c + V(0, h + 0.28, 0)], CLOTH, 1.2)


def drum(m, c, r, y0, y1, segs=18, slits=True):
    """A round tower of coursed stone."""
    c = Vector(c)
    P = lambda i, y, k=1.0: c + V(math.cos(i / segs * math.tau) * r * k, y, math.sin(i / segs * math.tau) * r * k)
    y = y0
    row = 0
    while y < y1 - 0.01:
        h = min(0.32, y1 - y)
        for i in range(segs):
            j = i + (0.5 if row % 2 else 0)
            m.face([P(j, y), P(j, y + h - 0.015), P(j + 1, y + h - 0.015), P(j + 1, y)], STONE, tone(0.14))
            m.face([P(j, y + h - 0.015), P(j, y + h, 0.985), P(j + 1, y + h, 0.985), P(j + 1, y + h - 0.015)], STONE, 0.7)
        y += h
        row += 1
    if slits:
        front = math.pi / 2
        for k, yy in enumerate((y0 + (y1 - y0) * 0.35, y0 + (y1 - y0) * 0.7)):
            a = front + (0.35 if k else -0.25)
            at = c + V(math.cos(a) * (r + 0.01), yy, math.sin(a) * (r + 0.01))
            rot = Matrix.Rotation(math.pi / 2 - a, 3, 'Y')
            m.box(at, (0.045, 0.28, 0.02), LINING, 1.0, rot=rot)
            m.box(at, (0.14, 0.04, 0.022), LINING, 1.0, rot=rot)


def merlons(m, c, r, y, n=10):
    c = Vector(c)
    for i in range(n):
        a = (i + 0.5) / n * math.tau
        m.box(c + V(math.cos(a) * r, y + 0.25, math.sin(a) * r), (r * math.pi / n * 0.6, 0.25, 0.12), STONE, tone(0.12), rot=Matrix.Rotation(math.pi / 2 - a, 3, 'Y'))
    m.lathe(c + V(0, y - 0.16, 0), [(r - 0.06, 0), (r + 0.12, 0.12), (r + 0.12, 0.18)], STONE, 1.15, segs=18, smooth=False)


def heater(m, c, r, a=CLOTH, b=SACK):
    """A flat-topped shield with a bend across it, facing +z."""
    c = Vector(c)
    pts = [(-r, r), (r, r), (r, 0), (r * 0.65, -r * 0.7), (0, -r * 1.15), (-r * 0.65, -r * 0.7), (-r, 0)]
    m.face([c + V(x, y, 0.05) for x, y in pts], a, 1.15)
    m.face([c + V(x, y, 0.06) for x, y in ((-r, r), (-r * 0.45, r), (r * 0.8, -r * 0.35), (r * 0.55, -r * 0.75), (-r, r * 0.55))], b, 1.1)
    for (x0, y0), (x1, y1) in zip(pts, pts[1:] + pts[:1]):
        m.tube(c + V(x0, y0, 0.05), c + V(x1, y1, 0.05), 0.025, 0.025, IRON, segs=4)


# ---------------------------------------------------------------- town and castle

def az_house():
    """A townhouse gable-on: stone below, a jettied framed storey, a steep slate roof."""
    m = Model()
    hw, hd = 1.65, 1.8
    walls(m, hw, hd, 0, 1.75, gaps=[(-0.45, 0.45, 0, 1.55), (0.8, 1.3, 0.7, 1.35)])
    arch_door(m, 0, hd + 0.1, 0.9, 1.55)
    cross_window(m, 1.05, 1.02, hd + 0.08, 0.42, 0.55)
    framed_box(m, hw + 0.14, hd + 0.14, 1.82, 3.1, 3)
    for i in range(7):
        m.box((-1.7 + i * 0.57, 1.76, hd + 0.1), (0.07, 0.07, 0.16), DARKWOOD)
    for x in (-0.75, 0.75):
        cross_window(m, x, 2.5, hd + 0.2, 0.45, 0.6, shutters=True)
    sub = Model()
    slates(sub, -hd - 0.35, hd + 0.35, 3.05, 4.9, hw + 0.42, rows=11)
    merge(m, sub, Matrix.Rotation(-math.pi / 2, 4, 'Y'))
    for s in (-1, 1):
        sub = Model()
        sub.face([V(-hw - 0.14, 3.1, 0), V(hw + 0.14, 3.1, 0), V(0, 4.8, 0)], CANVAS, 1.08)
        beam(sub, (0, 3.1, 0.03), (0, 4.75, 0.03))
        beam(sub, (-0.9, 3.7, 0.03), (0.9, 3.7, 0.03))
        for t in (-1, 1):
            beam(sub, (t * (hw + 0.4), 3.05, 0.28), (0, 4.95, 0.28), 0.09, 0.05)
        cross_window(sub, 0, 3.4, 0.03, 0.34, 0.36)
        merge(m, sub, Matrix.Rotation(0 if s > 0 else math.pi, 4, 'Y') @ Matrix.Translation((0, 0, hd + 0.15)))
    chimney(m, -0.95, -0.7, 3.4, 5.0)
    return m


def az_house_lit():
    m = Model()
    glow_quad(m, 1.05, 1.02, 1.89, 0.4, 0.52)
    for x in (-0.75, 0.75):
        glow_quad(m, x, 2.5, 2.0, 0.42, 0.56)
    return m


def az_tavern():
    """The auberge: dressed stone below, framed above, a long slate roof with dormers, the sign of the vine."""
    m = Model()
    hw, hd = 4.3, 2.0
    low = [-3.1, -1.8, 1.8, 3.1]
    walls(m, hw, hd, 0, 2.0, gaps=[(-0.7, 0.7, 0, 1.85)] + [(x - 0.35, x + 0.35, 0.7, 1.55) for x in low])
    arch_door(m, 0, hd + 0.1, 1.35, 1.85)
    for x in low:
        cross_window(m, x, 1.12, hd + 0.08, 0.6, 0.72)
    framed_box(m, hw + 0.1, hd + 0.1, 2.06, 3.2, 7)
    for x in (-2.75, -0.95, 0.95, 2.75):
        cross_window(m, x, 2.65, hd + 0.16, 0.5, 0.55, shutters=True)
    slates(m, -hw - 0.1, hw + 0.1, 3.15, 5.0, hd + 0.5, rows=11)
    for s in (-1, 1):
        stone_gable(m, s * (hw + 0.1), 3.2, 4.95, hd + 0.1, s)
    for x in (-2.4, 0, 2.4):
        dormer(m, x, 3.5, 2.1)
    chimney(m, -3.7, -0.4, 3.6, 5.5)
    chimney(m, 3.7, -0.4, 3.6, 5.5)
    # the sign on its iron arm
    m.tube(V(1.05, 2.35, hd + 0.1), V(1.05, 2.35, hd + 1.1), 0.03, 0.03, IRON, segs=6)
    for z in (hd + 0.55, hd + 1.0):
        m.rope(V(1.05, 2.35, z), V(1.05, 2.12, z))
    m.box((1.05, 1.82, hd + 0.78), (0.04, 0.3, 0.34), DARKWOOD)
    for s in (-1, 1):
        for i, (dy, dz) in enumerate(((0.08, -0.1), (0.08, 0.02), (0.08, 0.14), (-0.04, -0.04), (-0.04, 0.08), (-0.16, 0.02))):
            m.rock((1.05 + s * 0.06, 1.84 + dy, hd + 0.76 + dz), 0.065, ROOF, 1.5, 1.0, seed=i)
        m.face([V(1.05 + s * 0.05, 1.98, hd + 0.76), V(1.05 + s * 0.05, 2.1, hd + 0.66), V(1.05 + s * 0.05, 2.08, hd + 0.88)], LEAF, 1.6)
    cm.barrel(m, (-3.9, 0, hd + 0.5))
    cm.barrel(m, (-3.25, 0, hd + 0.45), 0.75, 0.23)
    m.box((2.5, 0.42, hd + 0.6), (0.8, 0.05, 0.2), WOOD)
    for dx in (-0.65, 0.65):
        m.box((2.5 + dx, 0.2, hd + 0.6), (0.05, 0.2, 0.17), DARKWOOD)
    return m


def az_tavern_lit():
    m = Model()
    for x in (-3.1, -1.8, 1.8, 3.1):
        glow_quad(m, x, 1.12, 2.09, 0.57, 0.68)
    for x in (-2.75, 2.75):
        glow_quad(m, x, 2.65, 2.17, 0.47, 0.52)
    glow_quad(m, 0.3, 0.9, 2.08, 0.5, 1.7)
    return m


def az_barracks():
    """The little castle gate: two round towers under pepper-pots, a gate with its portcullis between."""
    m = Model()
    for s in (-1, 1):
        drum(m, (s * 2.1, 0, 0.6), 1.05, 0, 3.7)
        cone(m, (s * 2.1, 3.65, 0.6), 1.35, 2.0)
        heater(m, (s * 2.1, 2.2, 1.66), 0.3)
    masonry(m, -1.2, 1.2, 0, 3.1, 1.0, 0.3, gaps=[(-0.7, 0.7, 0, 2.0)])
    masonry(m, -1.2, 1.2, 0, 3.1, -0.8, 0.3)
    arch_door(m, 0, 1.16, 1.4, 2.0)
    for i in range(6):
        m.tube(V(-0.55 + i * 0.22, 1.35, 1.2), V(-0.55 + i * 0.22, 1.9, 1.2), 0.018, 0.018, IRON, segs=5)
    m.box((0, 1.4, 1.2), (0.6, 0.025, 0.02), IRON)
    for x in (-0.9, -0.3, 0.3, 0.9):
        m.box((x, 3.33, 1.0), (0.19, 0.23, 0.16), STONE, tone(0.12))
    slates(m, -1.15, 1.15, 3.05, 4.3, 0.9, rows=6)
    for s in (-1, 1):
        for i in range(3):
            cm.spear(m, (s * (0.95 + 0.14 * i), 0.02, 1.75), (s * (1.0 + 0.14 * i), 2.1 + 0.08 * i, 1.45), tone(0.2))
    return m


def az_barracks_lit():
    m = Model()
    glow_quad(m, 0, 0.85, 1.12, 0.9, 1.5)
    return m


def az_keep():
    """The chateau: a lodging of pale stone under a steep dormered roof, a round tower at each end, a stair to the door."""
    m = Model()
    hw, hd, base = 3.6, 2.4, 0.9
    for i in range(-4, 5):
        m.rock((i * 1.0, 0.3, hd), 0.55, STONE, tone(0.1), 0.85, seed=i + 9)
    m.box((0, base / 2, 0), (hw, base / 2, hd - 0.1), STONE, 0.75)
    wins = [-2.4, -1.3, 1.3, 2.4]
    body = Model()
    walls(body, hw, hd, 0, 3.9, gaps=[(-0.75, 0.75, 0, 2.0)] + [(x - 0.3, x + 0.3, y - 0.4, y + 0.4) for x in wins for y in (1.2, 2.9)] + [(-0.3, 0.3, 2.5, 3.3)])
    arch_door(body, 0, hd + 0.1, 1.5, 2.0)
    for x in wins:
        for y in (1.2, 2.9):
            cross_window(body, x, y, hd + 0.08, 0.52, 0.72)
    cross_window(body, 0, 2.9, hd + 0.08, 0.52, 0.72)
    body.box((0, 3.95, 0), (hw + 0.1, 0.08, hd + 0.2), STONE, 1.2)
    slates(body, -hw, hw, 3.95, 6.4, hd + 0.35, rows=14)
    for s in (-1, 1):
        stone_gable(body, s * hw, 4.0, 6.3, hd, s)
        drum(body, (s * 4.0, 0, 1.5), 1.2, -base, 5.0)
        merlons(body, (s * 4.0, 0, 1.5), 1.2, 4.9, 11)
        cone(body, (s * 4.0, 5.35, 1.5), 1.25, 2.7)
        heater(body, (s * 0.95, 2.2, hd + 0.14), 0.26)
    for x in (-1.9, 0, 1.9):
        dormer(body, x, 4.35, hd - 0.2, 0.8)
    for x in (-2.8, 2.8):
        chimney(body, x, -0.6, 5.0, 6.9)
    merge(m, body, Matrix.Translation((0, base, 0)))
    for i in range(5):
        y = base - (i + 1) * base / 5
        m.box((0, y / 2 + 0.05, hd + 0.35 + i * 0.32), (1.1 + i * 0.12, y / 2 + 0.05, 0.18), STONE, 1.15 * tone(0.08))
    return m


def az_keep_lit():
    m = Model()
    for x in (-2.4, -1.3, 1.3, 2.4):
        for y in (2.1, 3.8):
            if y > 3 or abs(x) > 2:
                glow_quad(m, x, y, 2.49, 0.5, 0.68)
    glow_quad(m, 0, 3.8, 2.49, 0.5, 0.68)
    glow_quad(m, 0, 1.7, 2.45, 0.9, 1.5)
    return m


def az_wall():
    """Four metres of curtain wall with its crenels."""
    m = Model()
    masonry(m, -2.0, 2.0, 0, 2.7, 0, 0.5, 0.34, 0.66)
    m.box((0, 2.75, 0), (2.0, 0.06, 0.33), STONE, 1.2)
    for x in (-1.6, -0.55, 0.5, 1.55):
        m.box((x, 3.1, 0.12), (0.32, 0.3, 0.14), STONE, tone(0.12))
        m.box((x, 3.43, 0.12), (0.36, 0.04, 0.18), STONE, 1.25)
    return m


def az_tower():
    """A round wall tower: an open crenelled top at five metres where a man stands, a cone on posts over him."""
    m = Model()
    drum(m, (0, 0, 0), 1.45, 0, 5.0, segs=22)
    merlons(m, (0, 0, 0), 1.45, 4.95, 11)
    m.lathe(V(0, 4.98, 0), [(0.0, 0), (1.45, 0)], WOOD, 0.8, segs=18, smooth=False)
    for k in range(6):
        a = k * math.tau / 6
        m.tube(V(math.cos(a) * 1.25, 5.0, math.sin(a) * 1.25), V(math.cos(a) * 1.25, 7.1, math.sin(a) * 1.25), 0.07, 0.07, DARKWOOD, segs=6)
    cone(m, (0, 7.05, 0), 1.75, 2.3)
    return m


def az_gate():
    m = Model()
    for s in (-1, 1):
        drum(m, (s * 2.55, 0, 0), 0.8, 0, 4.4, segs=14)
        cone(m, (s * 2.55, 4.35, 0), 1.05, 1.8, 14)
        for i in range(6):
            m.box((s * (1.82 - 0.04 * i), 1.35, -0.3 - i * 0.27), (0.06, 1.3, 0.125), WOOD, tone(0.16))
        for y in (0.6, 2.2):
            m.box((s * 1.66, y, -1.0), (0.02, 0.07, 0.85), IRON)
    masonry(m, -1.8, 1.8, 2.9, 4.0, 0, 0.6)
    for i in range(11):
        a = (i + 0.5) / 11 * math.pi
        m.box((1.75 * math.cos(a), 2.1 + 0.8 * math.sin(a), 0.32), (0.13, 0.22, 0.08), STONE, 1.2 * tone(0.1), rot=Matrix.Rotation(a - math.pi / 2, 3, 'Z'))
    for x in (-1.35, -0.45, 0.45, 1.35):
        m.box((x, 4.25, 0.14), (0.28, 0.25, 0.16), STONE, tone(0.12))
    heater(m, (0, 3.5, 0.32), 0.38)
    return m


def az_church():
    """The cathedral's west front, to stand behind the roofs: two towers with spires, the nave's gable and its rose."""
    m = Model()
    for s in (-1, 1):
        x = s * 2.6
        masonry(m, x - 1.1, x + 1.1, 0, 9.0, 1.0, 0.3, 0.45, 0.8)
        for d in (-1, 1):
            sub = Model()
            masonry(sub, -1.0, 1.0, 0, 9.0, 0, 0.3, 0.45, 0.8)
            merge(m, sub, Matrix.Translation((x + d * 1.1, 0, 0)) @ Matrix.Rotation(math.pi / 2, 4, 'Y'))
        for y in (3.6, 6.4):
            for dx in (-0.4, 0.4):
                m.box((x + dx, y, 1.17), (0.2, 0.8, 0.02), LINING, 1.0)
                m.lathe(V(x + dx, y + 0.78, 1.17), [(0.2, 0), (0.02, 0.32)], LINING, 1.0, segs=8, smooth=False)
        m.box((x, 9.05, 0), (1.32, 0.1, 1.32), STONE, 1.25)
        for cx in (-1, 1):
            for cz in (-1, 1):
                m.lathe(V(x + cx * 1.1, 9.1, cz * 1.0), [(0.2, 0), (0.02, 1.1)], STONE, 1.2, segs=6, smooth=False)
        cone(m, (x, 9.15, 0), 1.2, 4.4, 8, 8)
    masonry(m, -1.5, 1.5, 0, 6.2, 0.6, 0.3, 0.45, 0.8)
    stone_gable(m, 0, 6.2, 8.4, 0.01, 1)
    y = 6.2
    while y < 8.3:
        w = 1.55 * (1 - (y - 6.2) / 2.2)
        m.box((0, y + 0.15, 0.6), (w, 0.15, 0.15), STONE, tone(0.12))
        y += 0.3
    c = V(0, 4.9, 0.78)
    for k, (r, slot) in enumerate(((0.95, STONE), (0.8, LINING))):
        m.face([c + V(math.cos(i / 24 * math.tau) * r, math.sin(i / 24 * math.tau) * r, 0.01 * k) for i in range(24)], slot, 1.2 if k == 0 else 1.0)
    for i in range(8):
        a = i / 8 * math.tau
        beam_to = c + V(math.cos(a) * 0.8, math.sin(a) * 0.8, 0.04)
        m.tube(c + V(0, 0, 0.04), beam_to, 0.035, 0.035, STONE, 1.2, segs=4)
    arch_door(m, 0, 0.78, 1.8, 2.9)
    sub = Model()
    slates(sub, -3.0, 0.3, 6.2, 8.4, 1.7, rows=8, width=0.4)
    merge(m, sub, Matrix.Translation((0, 0, -0.2)) @ Matrix.Rotation(-math.pi / 2, 4, 'Y'))
    return m


def az_well():
    m = Model()
    drum(m, (0, 0, 0), 0.8, 0, 0.7, segs=14, slits=False)
    m.lathe(V(0, 0.7, 0), [(0.62, 0), (0.88, 0), (0.88, 0.1), (0.62, 0.1)], STONE, 1.2, segs=14, smooth=False)
    m.lathe(V(0, 0.02, 0), [(0.0, 0.5), (0.65, 0.5)], LINING, segs=14)
    pts = [V(0.75 * math.cos(math.pi - i / 12 * math.pi), 0.75 + 1.45 * math.sin(i / 12 * math.pi), 0) for i in range(13)]
    sweep(m, pts, 0.035, 0.035, IRON)
    m.rope(V(0, 2.15, 0), V(0, 1.15, 0))
    m.lathe(V(0, 0.9, 0), [(0.13, 0), (0.16, 0.26)], WOOD, segs=10)
    return m


def az_cross():
    """A wayside cross on three steps."""
    m = Model()
    for i, r in enumerate((0.75, 0.55, 0.38)):
        m.box((0, 0.1 + i * 0.2, 0), (r, 0.1, r * 0.8), STONE, tone(0.1), bevel=0.03)
    m.box((0, 1.45, 0), (0.11, 0.86, 0.09), STONE, 1.2, bevel=0.03)
    m.box((0, 1.98, 0), (0.42, 0.1, 0.08), STONE, 1.2, bevel=0.03)
    for i in range(16):
        a = i / 16 * math.tau
        m.box((math.cos(a) * 0.27, 1.98 + math.sin(a) * 0.27, 0), (0.055, 0.035, 0.05), STONE, 1.1, rot=Matrix.Rotation(a + math.pi / 2, 3, 'Z'))
    return m


def az_paving():
    """Four metres of cobbled street between kerbs."""
    m = Model()
    z = -2.0
    row = 0
    while z < 2.0:
        x = -1.5 + (0.14 if row % 2 else 0)
        while x < 1.45:
            w = 0.24 + rng.random() * 0.12
            ashlar(m, (x + w / 2, 0.012, z + 0.13), (w / 2 - 0.022, 0.022 + rng.random() * 0.012, 0.112), STONE, tone(0.22) * 0.92)
            x += w
        z += 0.27
        row += 1
    for s in (-1, 1):
        for i in range(5):
            m.box((s * 1.66, 0.045, -1.6 + i * 0.8), (0.14, 0.05, 0.39), STONE, 1.15 * tone(0.1), bevel=0.02)
    return m


# ---------------------------------------------------------------- the village

def thatch(m, x0, x1, eave, ridge, half):
    shingles(m, x0, x1, eave, ridge, half, sag=0.12, rows=8, width=0.14, slot=ENDGRAIN, ridge_beam=False)
    for s in (-1, 1):
        x = x0
        while x < x1:
            m.face([V(x, eave + 0.08, s * (half + 0.02)), V(x + 0.09, eave + 0.07, s * (half + 0.02)),
                    V(x + 0.04, eave - 0.1 - rng.random() * 0.1, s * (half + 0.09))][::s], SACK, tone(0.2))
            x += 0.08
    m.tube(V(x0, ridge - 0.02, 0), V(x1, ridge - 0.02, 0), 0.16, 0.16, SACK, 0.9, segs=8, wob=0.15)


def cottage_body(m, hw, hd, wall, ridge, bays):
    masonry(m, -hw, hw, 0, 0.4, hd, 0.24, 0.2, 0.4, gaps=[(-0.5, 0.5, 0, 1)])
    framed_box(m, hw, hd, 0.4, wall, bays)
    for s in (-1, 1):
        m.face([V(s * hw, wall, -hd), V(s * hw, wall, hd), V(s * hw, ridge - 0.08, 0)], CANVAS, 1.05)
        beam(m, (s * (hw + 0.03), wall, 0), (s * (hw + 0.03), ridge - 0.15, 0))
    arch_door(m, 0, hd + 0.1, 0.95, 1.55)
    cross_window(m, hw * 0.58, 1.05, hd + 0.08, 0.45, 0.45, shutters=True)
    thatch(m, -hw - 0.3, hw + 0.3, wall - 0.05, ridge, hd + 0.45)


def az_cottage():
    m = Model()
    cottage_body(m, 2.2, 1.45, 1.75, 3.2, 5)
    chimney(m, -1.5, -0.3, 2.2, 3.55)
    cm.barrel(m, (-1.6, 0, 1.8), 0.7, 0.22)
    return m


def az_cottage_lit():
    m = Model()
    glow_quad(m, 1.276, 1.05, 1.55, 0.42, 0.42)
    return m


def az_moot():
    """The reeve's house: a framed upper floor, a thatched roof, a bellcote and a bench for the old ones."""
    m = Model()
    hw, hd = 3.5, 1.75
    walls(m, hw, hd, 0, 1.6, gaps=[(-0.65, 0.65, 0, 1.55), (1.8, 2.5, 0.55, 1.25), (-2.5, -1.8, 0.55, 1.25)])
    arch_door(m, 0, hd + 0.1, 1.2, 1.55)
    for x in (-2.15, 2.15):
        cross_window(m, x, 0.9, hd + 0.08, 0.62, 0.62)
    framed_box(m, hw + 0.1, hd + 0.1, 1.66, 2.75, 8)
    for x in (-2.4, -0.8, 0.8, 2.4):
        cross_window(m, x, 2.2, hd + 0.16, 0.46, 0.5, shutters=True)
    thatch(m, -hw - 0.35, hw + 0.35, 2.7, 4.5, hd + 0.55)
    for s in (-1, 1):
        m.face([V(s * (hw + 0.1), 2.75, -hd), V(s * (hw + 0.1), 2.75, hd), V(s * (hw + 0.1), 4.4, 0)], CANVAS, 1.05)
        m.tube(V(s * 0.35, 4.4, 0), V(s * 0.35, 5.1, 0), 0.05, 0.05, DARKWOOD, segs=6)
    cone(m, (0, 5.05, 0), 0.6, 0.8, 8, 4)
    m.lathe(V(0, 4.62, 0), [(0.17, 0), (0.12, 0.2), (0.06, 0.28)], IRON, 1.3, segs=10)
    heater(m, (0, 2.2, hd + 0.18), 0.28)
    m.box((-2.6, 0.42, hd + 0.5), (0.8, 0.05, 0.2), WOOD)
    for dx in (-0.65, 0.65):
        m.box((-2.6 + dx, 0.2, hd + 0.5), (0.05, 0.2, 0.17), DARKWOOD)
    return m


def az_moot_lit():
    m = Model()
    for x in (-2.15, 2.15):
        glow_quad(m, x, 0.9, 1.84, 0.6, 0.6)
    for x in (-2.4, 2.4):
        glow_quad(m, x, 2.2, 1.92, 0.43, 0.46)
    return m


def az_barn():
    m = Model()
    for x in (-2.4, 0, 2.4):
        m.box((x, 0.2, 1.3), (0.22, 0.2, 0.22), STONE, 1.1)
        m.box((x, 1.2, 1.3), (0.11, 0.82, 0.11), WOOD, tone())
        for s in (-1, 1):
            beam(m, (x, 1.55, 1.3), (x + s * 0.5, 2.05, 1.3), 0.05, 0.05)
    framed(m, -2.4, 2.4, 0, 2.05, -1.3, 6)
    for s in (-1, 1):
        sub = Model()
        framed(sub, -1.3, 1.3, 0, 2.05, 0, 3)
        merge(m, sub, Matrix.Translation((s * 2.4, 0, 0)) @ Matrix.Rotation(math.pi / 2, 4, 'Y'))
        m.face([V(s * 2.4, 2.05, -1.3), V(s * 2.4, 2.05, 1.3), V(s * 2.4, 3.35, 0)], CANVAS, 1.0)
    m.box((0, 2.1, 1.3), (2.55, 0.09, 0.09), DARKWOOD)
    thatch(m, -2.75, 2.75, 1.98, 3.45, 1.85)
    for x, y, z in ((-1.7, 0.28, -0.5), (-0.9, 0.28, -0.7), (-1.35, 0.8, -0.65), (1.6, 0.28, -0.6)):
        m.box((x, y, z), (0.4, 0.27, 0.42), ENDGRAIN, tone(0.15), bevel=0.09)
    straw(m, (-0.4, 0, 0.1), 0.7, 90, 0.2, 0.5)
    cm.sack(m, (1.0, 0, -0.1), 0.6, 0.26)
    cm.barrel(m, (2.0, 0, 0.5), 0.75, 0.24)
    return m


def az_vines():
    """Two rows of staked vines, four metres long."""
    m = Model()
    for z in (-0.55, 0.55):
        for k in range(6):
            x = -1.75 + k * 0.7
            m.tube(V(x, 0, z), V(x, 1.05, z), 0.03, 0.025, WOOD, segs=5)
            for i in range(7):
                m.rock((x + (rng.random() - 0.5) * 0.55, 0.45 + rng.random() * 0.55, z + (rng.random() - 0.5) * 0.22), 0.13, LEAF, tone(0.3) * 1.25, 0.8, seed=i + k)
            if k % 2:
                m.rock((x + 0.12, 0.5, z + 0.16), 0.07, ROOF, 1.2, 1.2, seed=k)
        for y in (0.55, 0.95):
            m.rope(V(-1.8, y, z), V(1.8, y, z))
    return m


MODELS.update({
    "az_house": (az_house, True), "az_house_lit": (az_house_lit, False), "az_tavern": (az_tavern, True), "az_tavern_lit": (az_tavern_lit, False),
    "az_barracks": (az_barracks, True), "az_barracks_lit": (az_barracks_lit, False), "az_keep": (az_keep, True), "az_keep_lit": (az_keep_lit, False),
    "az_wall": (az_wall, True), "az_tower": (az_tower, True), "az_gate": (az_gate, True), "az_church": (az_church, True),
    "az_well": (az_well, True), "az_cross": (az_cross, True), "az_paving": (az_paving, True),
    "az_cottage": (az_cottage, True), "az_cottage_lit": (az_cottage_lit, False), "az_moot": (az_moot, True), "az_moot_lit": (az_moot_lit, False),
    "az_barn": (az_barn, True), "az_vines": (az_vines, False),
})

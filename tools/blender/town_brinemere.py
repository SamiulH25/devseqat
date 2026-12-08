"""The Brinemere settlement models: lagoon brick, stepped gables with white niches, green copper, canals, cranes and masts; in
the fen villages, reed thatch on stilts. Run by town_models.py after the others, whose helpers it uses. LEATHER and RED mixed are the brick; ROOF is
the green of copper (and of canal water); STONE at a high tone is the whitewashed trim."""

TRIM = 1.65  # STONE at this tone: whitewash


def brick_face(m, x0, x1, y0, y1, z=0.0, gaps=(), thick=0.18, course=0.2, long=0.42):
    y, row = y0, 0
    while y < y1 - 0.01:
        h = min(course, y1 - y)
        x, w = x0, long * (0.5 if row % 2 else 1.0)
        while x < x1 - 0.01:
            e = min(x1, x + w)
            spans = [(x, e)]
            for gx0, gx1, gy0, gy1 in gaps:
                if y + h > gy0 + 0.02 and y < gy1 - 0.02:
                    spans = [q for a, b in spans for q in ((a, min(b, gx0)), (max(a, gx1), b)) if q[1] - q[0] > 0.03]
            for a, b in spans:
                slot, t = (LEATHER, 1.08) if rng.random() < 0.6 else (RED, 0.68)  # mottled, as kiln brick is
                ashlar(m, ((a + b) / 2, y + h / 2, z), ((b - a) / 2 - 0.01, h / 2 - 0.01, thick / 2), slot, t * tone(0.14))
            x, w = e, long * (0.85 + 0.3 * rng.random())
        y += h
        row += 1


def brick_box(m, hw, hd, y0, y1, gaps=()):
    for yaw, half, depth in ((0, hw, hd), (math.pi, hw, hd), (math.pi / 2, hd, hw), (-math.pi / 2, hd, hw)):
        sub = Model()
        brick_face(sub, -half, half, y0, y1, 0, gaps if yaw == 0 else ())
        merge(m, sub, Matrix.Rotation(yaw, 4, 'Y') @ Matrix.Translation((0, 0, depth)))


def string_course(m, x0, x1, y, z):
    m.box(((x0 + x1) / 2, y, z), ((x1 - x0) / 2, 0.05, 0.07), STONE, TRIM)


def stepped_gable(m, hw, base, top, z, steps=4):
    """A crow-stepped gable on a face at z, each step capped white, blind niches up its middle."""
    h = (top - base) / steps
    for i in range(steps):
        w = hw * (1 - i / (steps + 0.35))
        y = base + i * h
        brick_face(m, -w, w, y, y + h, z)
        for s in (-1, 1):
            edge = hw * (1 - (i + 1) / (steps + 0.35)) if i < steps - 1 else 0
            m.box((s * (w + edge) / 2, y + h + 0.03, z), ((w - edge) / 2 + 0.04, 0.04, 0.14), STONE, TRIM)
    for k, x in enumerate((-0.45, 0, 0.45)):
        if abs(x) < hw * 0.5:
            h2 = (top - base) * (0.5 if x == 0 else 0.34)
            y = base + 0.2
            m.box((x, y + h2 / 2, z + 0.1), (0.1, h2 / 2, 0.012), STONE, TRIM)
            m.lathe(V(x, y + h2, z + 0.1), [(0.1, 0), (0.01, 0.16)], STONE, TRIM, segs=6, smooth=False)
    m.tube(V(0, top, z), V(0, top + 0.45, z), 0.03, 0.012, IRON, segs=6)


def white_window(m, x, y, z, w=0.5, h=0.72):
    """A white-framed window of many panes with a green shutter either side."""
    m.face([V(x - w / 2, y - h / 2, z + 0.01), V(x + w / 2, y - h / 2, z + 0.01), V(x + w / 2, y + h / 2, z + 0.01), V(x - w / 2, y + h / 2, z + 0.01)], LINING, 1.3)
    for dx in (-w / 2, 0, w / 2):
        m.box((x + dx, y, z + 0.03), (0.032, h / 2 + 0.03, 0.025), STONE, TRIM)
    for k in range(4):
        m.box((x, y - h / 2 + k * h / 3, z + 0.035), (w / 2 + 0.03, 0.025, 0.025), STONE, TRIM)
    m.box((x, y - h / 2 - 0.06, z + 0.05), (w / 2 + 0.1, 0.04, 0.08), STONE, TRIM)
    for s in (-1, 1):
        m.box((x + s * (w / 2 + 0.16), y, z + 0.03), (0.11, h / 2, 0.02), ROOF, 0.85)


def water_door(m, x, z, w, h):
    """A green-painted round-headed door in a white surround."""
    r = w / 2
    spring = h - r
    arc = [V(x + r * math.cos(i / 10 * math.pi), spring + r * math.sin(i / 10 * math.pi), z + 0.01) for i in range(11)]
    m.face([V(x - r, 0, z + 0.01), V(x + r, 0, z + 0.01)] + arc, ROOF, 0.7)
    m.box((x, spring / 2, z + 0.03), (0.014, spring / 2, 0.012), IRON, 1.0)
    for k in (0.25, 0.65):
        m.box((x, h * k, z + 0.035), (r * 0.9, 0.03, 0.012), IRON, 1.1)
    arch_ring(m, x, spring, z + 0.05, r, 0.12, 0.12, 11)
    for s in (-1, 1):
        m.box((x + s * (r + 0.06), spring / 2, z + 0.05), (0.06, spring / 2, 0.07), STONE, TRIM)


def copper_roof(m, hw, hd, y, rise):
    """A steep roof running along x in sheets of green copper with raised seams."""
    for s in (-1, 1):
        a, b, c, d = V(-hw, y, s * hd), V(hw, y, s * hd), V(hw, y + rise, 0), V(-hw, y + rise, 0)
        n = max(2, int(hw * 2 / 0.36))
        for i in range(n):
            q = [a.lerp(b, i / n), a.lerp(b, (i + 1) / n), d.lerp(c, (i + 1) / n), d.lerp(c, i / n)]
            m.face(q if s > 0 else q[::-1], ROOF, 1.1 * tone(0.14))
            m.tube(a.lerp(b, i / n) + V(0, 0.02, 0), d.lerp(c, i / n) + V(0, 0.02, 0), 0.025, 0.025, ROOF, 0.7, segs=4)
    m.tube(V(-hw - 0.05, y + rise + 0.03, 0), V(hw + 0.05, y + rise + 0.03, 0), 0.07, 0.07, ROOF, 0.75, segs=6)


def spire(m, c, r, h, segs=8):
    """A copper spire with a bulb and a ship for its vane."""
    c = Vector(c)
    prof = [(r * 1.15, 0), (r * 0.8, h * 0.16), (r * 0.98, h * 0.3), (r * 0.4, h * 0.44), (r * 0.34, h * 0.52), (0.04, h)]
    m.lathe(c, prof, ROOF, 1.1, segs=segs, smooth=False)
    for i in range(segs):
        a = i / segs * math.tau
        sweep(m, [c + V(math.cos(a) * q, y, math.sin(a) * q) for q, y in prof], 0.025, 0.012, ROOF, 0.7, segs=4)
    top = c + V(0, h, 0)
    m.tube(top, top + V(0, 0.65, 0), 0.025, 0.012, IRON, segs=5)
    m.rock(top + V(0, 0.12, 0), 0.09, SACK, 1.4, 1.0, seed=3)
    y = top.y + 0.45
    m.face([V(c.x - 0.28, y, c.z), V(c.x + 0.3, y, c.z), V(c.x + 0.18, y - 0.12, c.z), V(c.x - 0.18, y - 0.12, c.z)], SACK, 1.3)
    m.face([V(c.x - 0.02, y + 0.02, c.z), V(c.x + 0.24, y + 0.06, c.z), V(c.x - 0.02, y + 0.34, c.z)], SACK, 1.4)


def hoist(m, y, z):
    """The loading beam under a gable, its pulley and a bale on the rope."""
    m.box((0, y, z + 0.4), (0.07, 0.08, 0.42), DARKWOOD, 1.3)
    m.rock((0, y - 0.14, z + 0.74), 0.09, IRON, 1.2, 1.0, seed=6)
    m.rope(V(0, y - 0.14, z + 0.76), V(0, y - 1.05, z + 0.76))
    cm.sack(m, (0, y - 1.5, z + 0.76), 0.45, 0.2)


def mast(m, x, z, h, y0=0.0, sail=True):
    m.tube(V(x, y0, z), V(x, y0 + h, z), 0.09, 0.04, DARKWOOD, 1.3, segs=8)
    yard = y0 + h * 0.72
    m.tube(V(x - h * 0.18, yard, z + 0.08), V(x + h * 0.18, yard, z + 0.08), 0.035, 0.035, DARKWOOD, 1.2, segs=6)
    if sail:
        m.tube(V(x - h * 0.16, yard - 0.1, z + 0.1), V(x + h * 0.16, yard - 0.1, z + 0.1), 0.1, 0.1, CANVAS, 1.0, segs=8)
    for s in (-1, 1):
        m.rope(V(x, y0 + h * 0.95, z), V(x + s * h * 0.24, y0, z))
    m.face([V(x, y0 + h, z), V(x + 0.5, y0 + h - 0.12, z), V(x, y0 + h - 0.26, z)], CLOTH, 1.2)
    m.face([V(x, y0 + h - 0.26, z), V(x + 0.5, y0 + h - 0.12, z), V(x, y0 + h, z)], CLOTH, 1.0)


def anchor(m, x, y, z, s=1.0):
    m.tube(V(x, y, z), V(x, y + 0.8 * s, z), 0.035 * s, 0.035 * s, IRON, 1.3, segs=6)
    m.tube(V(x - 0.18 * s, y + 0.66 * s, z), V(x + 0.18 * s, y + 0.66 * s, z), 0.025 * s, 0.025 * s, IRON, 1.3, segs=5)
    sweep(m, [V(x + math.sin(a) * 0.3 * s, y + 0.3 * s - math.cos(a) * 0.3 * s, z) for a in (-1.35 + i * 0.3 for i in range(10))], 0.035 * s, 0.035 * s, IRON, 1.3, segs=5)


def pavise(m, x, z):
    m.box((x, 0.55, z), (0.24, 0.5, 0.035), CLOTH, 1.0, bevel=0.03)
    m.box((x, 0.55, z + 0.045), (0.05, 0.5, 0.012), STONE, TRIM)
    m.rock((x, 0.62, z + 0.06), 0.08, SACK, 1.35, 1.0, seed=1)


# ---------------------------------------------------------------- town and castle

def br_house():
    """A narrow merchant's house, gable to the street: three floors of windows, a hoist at the top."""
    m = Model()
    hw, hd = 1.6, 1.8
    brick_box(m, hw, hd, 0, 2.9, gaps=[(-1.15, -0.25, 0, 1.7)])
    water_door(m, -0.7, hd + 0.09, 0.9, 1.7)
    white_window(m, 0.7, 1.05, hd + 0.09, 0.62, 0.85)
    for x in (-0.65, 0.65):
        white_window(m, x, 2.3, hd + 0.09, 0.46, 0.7)
    string_course(m, -hw, hw, 1.78, hd + 0.1)
    string_course(m, -hw, hw, 2.9, hd + 0.1)
    stepped_gable(m, hw, 2.95, 4.9, hd + 0.02)
    sub = Model()
    stepped_gable(sub, hw, 2.95, 4.9, 0)
    merge(m, sub, Matrix.Translation((0, 0, -hd)) @ Matrix.Rotation(math.pi, 4, 'Y'))
    sub = Model()
    copper_roof(sub, hd - 0.06, hw + 0.1, 2.9, 1.6)
    merge(m, sub, Matrix.Rotation(math.pi / 2, 4, 'Y'))
    white_window(m, 0, 3.45, hd + 0.12, 0.34, 0.5)
    hoist(m, 4.2, hd)
    return m


def br_house_lit():
    m = Model()
    glow_quad(m, 0.7, 1.05, 1.925, 0.54, 0.76)
    for x in (-0.65, 0.65):
        glow_quad(m, x, 2.3, 1.925, 0.4, 0.62)
    return m


def br_brewhouse():
    """The brewhouse: a long brick front, a great stepped gable over its door, the copper's chimney and the sign of the cog."""
    m = Model()
    hw, hd = 4.3, 2.0
    brick_box(m, hw, hd - 0.1, 0, 2.9, gaps=[(-0.75, 0.75, 0, 2.05)])
    water_door(m, 0, hd - 0.01, 1.4, 2.05)
    for x in (-3.4, -2.1, 2.1, 3.4):
        white_window(m, x, 1.05, hd - 0.01, 0.7, 0.85)
        white_window(m, x, 2.3, hd - 0.01, 0.5, 0.62)
    string_course(m, -hw, hw, 1.75, hd)
    string_course(m, -hw, hw, 2.9, hd)
    copper_roof(m, hw, hd + 0.2, 2.9, 1.7)
    stepped_gable(m, 1.5, 2.95, 5.2, hd + 0.05, 5)
    hoist(m, 4.4, hd + 0.05)
    for s in (-1, 1):
        sub = Model()
        stepped_gable(sub, hd, 2.9, 4.8, 0)
        merge(m, sub, Matrix.Translation((s * hw, 0, -0.05)) @ Matrix.Rotation(s * math.pi / 2, 4, 'Y'))
    chimney(m, -2.9, -0.8, 3.6, 5.6)
    # the sign of the cog
    m.tube(V(1.15, 2.2, hd), V(1.15, 2.2, hd + 1.05), 0.03, 0.03, IRON, segs=6)
    for z in (hd + 0.55, hd + 0.95):
        m.rope(V(1.15, 2.2, z), V(1.15, 2.0, z))
    for x in (1.1, 1.2):
        m.face([V(x, 1.75, hd + 0.4), V(x, 1.75, hd + 1.1), V(x, 1.5, hd + 0.95), V(x, 1.5, hd + 0.55)][::1 if x > 1.15 else -1], DARKWOOD, 1.4)
        m.face([V(x, 1.78, hd + 0.6), V(x, 1.78, hd + 0.95), V(x, 2.0, hd + 0.75)][::-1 if x > 1.15 else 1], CANVAS, 1.2)
    m.lathe(V(-1.6, 0, hd + 0.55), [(0.42, 0), (0.5, 0.35), (0.44, 0.75), (0.2, 0.92), (0.12, 1.1)], ROOF, 1.2, segs=14, smooth=False)
    for x, z in ((-3.9, hd + 0.5), (-3.25, hd + 0.55), (3.7, hd + 0.5)):
        cm.barrel(m, (x, 0, z), 0.75, 0.25)
    m.box((2.6, 0.45, hd + 0.55), (0.75, 0.05, 0.22), WOOD)
    for dx in (-0.6, 0.6):
        m.box((2.6 + dx, 0.2, hd + 0.55), (0.05, 0.2, 0.18), DARKWOOD)
    return m


def br_brewhouse_lit():
    m = Model()
    for x in (-3.4, -2.1, 2.1, 3.4):
        glow_quad(m, x, 1.05, 2.01, 0.62, 0.76)
    for x in (-3.4, 3.4):
        glow_quad(m, x, 2.3, 2.01, 0.44, 0.54)
    glow_quad(m, 0.25, 0.9, 2.04, 0.45, 1.6)
    return m


def br_arsenal():
    """The Arsenal: a brick hall with a wide door, a copper turret, anchors, pavises and pikes stacked outside."""
    m = Model()
    hw, hd = 2.3, 1.5
    brick_box(m, hw, hd, 0, 3.0, gaps=[(-0.95, 0.95, 0, 2.3)])
    water_door(m, 0, hd + 0.09, 1.85, 2.3)
    for x in (-1.65, 1.65):
        white_window(m, x, 2.25, hd + 0.09, 0.4, 0.6)
    string_course(m, -hw, hw, 3.0, hd + 0.1)
    for s in (-1, 1):
        sub = Model()
        stepped_gable(sub, hd, 3.0, 4.7, 0)
        merge(m, sub, Matrix.Translation((s * hw, 0, 0)) @ Matrix.Rotation(s * math.pi / 2, 4, 'Y'))
    copper_roof(m, hw - 0.05, hd + 0.15, 3.0, 1.35)
    sub = Model()
    brick_box(sub, 0.62, 0.62, 0, 4.9)
    white_window(sub, 0, 4.2, 0.71, 0.32, 0.55)
    string_course(sub, -0.7, 0.7, 4.9, 0.68)
    spire(sub, (0, 4.95, 0), 0.68, 2.0)
    merge(m, sub, Matrix.Translation((-2.15, 0, 0.5)))
    anchor(m, 1.65, 0.12, hd + 0.45, 1.3)
    for x in (-1.45, -2.0):
        pavise(m, x, hd + 0.75)
    for i in range(4):
        cm.spear(m, (0.9 + 0.13 * i, 0.02, hd + 0.9), (0.95 + 0.13 * i, 2.6 + 0.06 * i, hd + 0.45), tone(0.2))
    cm.barrel(m, (2.45, 0, hd + 0.4), 0.7, 0.23)
    return m


def br_arsenal_lit():
    m = Model()
    glow_quad(m, 0, 0.95, 1.63, 1.3, 1.7)
    return m


def br_burg():
    """The Doge's burg: brick on a white plinth, a clock tower with its copper spire between two stepped gables."""
    m = Model()
    hw, hd, base = 4.0, 2.3, 0.9
    m.box((0, base / 2, 0), (hw + 0.15, base / 2, hd + 0.05), STONE, 1.0)
    masonry(m, -hw - 0.15, hw + 0.15, 0, base, hd + 0.05, 0.2, 0.3, 0.7)
    b = Model()
    brick_box(b, hw, hd - 0.1, 0, 3.6, gaps=[(-0.9, 0.9, 0, 2.3)])
    water_door(b, 0, hd - 0.01, 1.75, 2.3)
    for x in (-3.35, -2.3, 2.3, 3.35):
        white_window(b, x, 1.15, hd - 0.01, 0.5, 1.0)
        white_window(b, x, 2.7, hd - 0.01, 0.5, 0.85)
    for x in (-1.35, 1.35):
        white_window(b, x, 2.7, hd - 0.01, 0.4, 0.85)
    for y in (1.95, 3.6):
        string_course(b, -hw, hw, y, hd)
    copper_roof(b, hw, hd + 0.1, 3.6, 1.7)
    for s in (-1, 1):
        sub = Model()
        stepped_gable(sub, 1.15, 3.6, 5.7, 0)
        white_window(sub, 0, 4.2, 0.12, 0.4, 0.6)
        merge(b, sub, Matrix.Translation((s * 2.8, 0, hd - 0.02)))
    tower = Model()
    brick_box(tower, 1.05, 1.05, 3.6, 6.4)
    c = V(0, 5.5, 1.16)
    for k, (r, slot, t) in enumerate(((0.62, STONE, TRIM), (0.5, LINING, 1.4))):
        tower.face([c + V(math.cos(i / 20 * math.tau) * r, math.sin(i / 20 * math.tau) * r, 0.012 * k) for i in range(20)], slot, t)
    tower.tube(c + V(0, 0, 0.04), c + V(0, 0.38, 0.04), 0.03, 0.015, SACK, 1.4, segs=4)
    tower.tube(c + V(0, 0, 0.04), c + V(0.27, -0.06, 0.04), 0.035, 0.018, SACK, 1.4, segs=4)
    string_course(tower, -1.15, 1.15, 6.4, 1.1)
    tower.box((0, 6.45, 0), (1.2, 0.07, 1.2), STONE, TRIM)
    spire(tower, (0, 6.5, 0), 1.0, 2.9)
    merge(b, tower, Matrix.Translation((0, 0, 0.35)))
    for s in (-1, 1):
        turret = Model()
        brick_box(turret, 0.45, 0.45, -base, 4.4)
        turret.box((0, 4.45, 0), (0.58, 0.06, 0.58), STONE, TRIM)
        spire(turret, (0, 4.5, 0), 0.5, 1.6)
        merge(b, turret, Matrix.Translation((s * 4.0, 0, hd - 0.2)))
    merge(m, b, Matrix.Translation((0, base, 0)))
    for i in range(5):
        y = base - (i + 1) * base / 5
        m.box((0, y / 2 + 0.05, hd + 0.35 + i * 0.32), (1.2 + i * 0.14, y / 2 + 0.05, 0.18), STONE, 1.4 * tone(0.08))
    for s in (-1, 1):
        anchor(m, s * 2.2, 0.05, hd + 0.5, 1.1)
    return m


def br_burg_lit():
    m = Model()
    for x in (-3.35, -2.3, 2.3, 3.35):
        glow_quad(m, x, 2.05, 2.305, 0.42, 0.9)
    for x in (-3.35, -1.35, 1.35, 3.35):
        glow_quad(m, x, 3.6, 2.305, 0.34, 0.75)
    glow_quad(m, 0, 2.0, 2.33, 1.2, 1.9)
    return m


def br_wall():
    """Four metres of brick sea wall: a white coping and square merlons."""
    m = Model()
    masonry(m, -2.0, 2.0, 0, 0.55, 0, 0.58, 0.28, 0.66)
    brick_face(m, -2.0, 2.0, 0.55, 2.7, 0.0, thick=0.5)
    string_course(m, -2.0, 2.0, 2.74, 0.22)
    m.box((0, 2.74, 0), (2.0, 0.05, 0.3), STONE, TRIM)
    for x in (-1.5, -0.5, 0.5, 1.5):
        brick_face(m, x - 0.28, x + 0.28, 2.79, 3.35, 0.12, thick=0.24)
        m.box((x, 3.38, 0.12), (0.32, 0.035, 0.17), STONE, TRIM)
    m.tube(V(0, 1.4, 0.26), V(0, 1.4, 0.42), 0.02, 0.02, IRON, segs=5)
    sweep(m, [V(math.cos(i / 10 * math.tau) * 0.13, 1.28 + math.sin(i / 10 * math.tau) * 0.13, 0.43) for i in range(11)], 0.025, 0.025, IRON, 1.2, segs=4)
    return m


def br_tower():
    m = Model()
    brick_box(m, 1.15, 1.15, 0, 4.9)
    for y in (1.9, 3.5):
        white_window(m, 0, y, 1.24, 0.34, 0.6)
    m.box((0, 4.96, 0), (1.38, 0.08, 1.38), STONE, TRIM)
    for x in (-0.85, 0, 0.85):
        for z in (-1.2, 1.2):
            m.box((x, 5.25, z), (0.26, 0.24, 0.1), LEATHER, 1.05)
    for sx in (-1, 1):
        for sz in (-1, 1):
            m.box((sx * 1.0, 6.0, sz * 1.0), (0.07, 1.0, 0.07), DARKWOOD)
    spire(m, (0, 7.0, 0), 1.3, 1.9)
    return m


def br_watergate():
    m = Model()
    for s in (-1, 1):
        sub = Model()
        brick_box(sub, 0.7, 0.7, 0, 4.2)
        white_window(sub, 0, 3.1, 0.79, 0.34, 0.55)
        sub.box((0, 4.25, 0), (0.86, 0.07, 0.86), STONE, TRIM)
        spire(sub, (0, 4.3, 0), 0.8, 1.9)
        merge(m, sub, Matrix.Translation((s * 2.55, 0, 0)))
        for i in range(6):
            m.box((s * (1.82 - 0.04 * i), 1.35, -0.3 - i * 0.27), (0.06, 1.3, 0.125), ROOF, 0.75 * tone(0.16))
    brick_face(m, -1.8, 1.8, 3.0, 3.75, 0.0, thick=0.6)
    arch_ring(m, 0, 1.2, 0.34, 1.72, 0.12, 0.2, 17)
    sub = Model()
    stepped_gable(sub, 1.5, 3.75, 5.2, 0)
    merge(m, sub, Matrix.Translation((0, 0, 0.15)))
    anchor(m, 0, 3.8, 0.4, 0.9)
    for i in range(11):
        m.tube(V(-1.5 + i * 0.3, 2.45 - 0.0, 0), V(-1.5 + i * 0.3, 3.0, 0), 0.022, 0.022, IRON, segs=5)
    return m


def br_harbour():
    """Behind the roofs: the brick church with its tall spire, two quay cranes and the masts of the fleet."""
    m = Model()
    c = Model()
    brick_box(c, 1.2, 1.2, 0, 7.4)
    for y in (3.0, 5.6):
        for x in (-0.45, 0.45):
            white_window(c, x, y, 1.29, 0.32, 1.3)
    c.box((0, 7.45, 0), (1.45, 0.08, 1.45), STONE, TRIM)
    spire(c, (0, 7.5, 0), 1.35, 4.6)
    brick_box(c, 1.9, 0.9, 0, 3.6)
    merge(m, c, Matrix.Translation((-3.0, 0, 0)))
    for x, h in ((0.8, 5.2), (3.0, 4.4)):
        m.lathe(V(x, 0, 0), [(0.7, 0), (0.55, h)], DARKWOOD, 1.2, segs=8, smooth=False)
        m.lathe(V(x, h, 0), [(0.75, 0), (0.05, 0.9)], ROOF, 1.0, segs=8, smooth=False)
        m.tube(V(x, h - 0.3, 0.3), V(x + 1.5, h + 1.1, 0.9), 0.11, 0.07, WOOD, segs=8)
        m.rope(V(x + 1.5, h + 1.1, 0.9), V(x + 1.5, h - 1.6, 0.9))
        m.box((x + 1.5, h - 1.85, 0.9), (0.28, 0.28, 0.28), WOOD, 1.0, bevel=0.03)
    for x, h, z in ((5.0, 7.5, -0.8), (6.4, 6.2, 0.2), (-6.0, 6.0, 0.4)):
        mast(m, x, z, h)
    return m


def br_cistern():
    """The wellhead of the square: a carved white drum under an iron crown."""
    m = Model()
    m.lathe(V(0, 0, 0), [(0.95, 0), (0.95, 0.14), (0.68, 0.18), (0.62, 0.7), (0.78, 0.82), (0.78, 0.92), (0.55, 0.92)], STONE, TRIM, segs=8, smooth=False)
    m.lathe(V(0, 0.72, 0), [(0.56, 0), (0.0, 0)], ROOF, 0.6, segs=8, smooth=False)
    for i in range(8):
        a = (i + 0.5) / 8 * math.tau
        m.rock((math.cos(a) * 0.65, 0.45, math.sin(a) * 0.65), 0.08, STONE, 1.2, 1.0, seed=i)
    for k in range(2):
        rot = Matrix.Rotation(k * math.pi / 2, 3, 'Y')
        sweep(m, [rot @ V(math.cos(math.pi - i / 12 * math.pi) * 0.72, 0.9 + math.sin(i / 12 * math.pi) * 1.15, 0) for i in range(13)], 0.03, 0.03, IRON, 1.3, segs=5)
    m.rope(V(0, 2.0, 0), V(0, 1.15, 0))
    m.lathe(V(0, 0.92, 0), [(0.13, 0), (0.16, 0.26)], WOOD, segs=10)
    return m


def br_column():
    """The League's column: a gilt ship on a white shaft, lanterns round its foot."""
    m = Model()
    for i, r in enumerate((0.65, 0.48)):
        m.box((0, 0.1 + i * 0.2, 0), (r, 0.1, r), STONE, 1.3 * tone(0.08), bevel=0.03)
    m.lathe(V(0, 0.4, 0), [(0.24, 0), (0.17, 0.1), (0.13, 2.1), (0.27, 2.28), (0.27, 2.4)], STONE, TRIM, segs=12, smooth=False)
    hull = [(-0.55, 3.05), (0.55, 3.05), (0.36, 2.82), (-0.36, 2.82)]
    for z, flip in ((0.14, 1), (-0.14, -1)):
        m.face([V(x, y, z) for x, y in hull][::-flip], SACK, 1.4)
    for (x0, y0), (x1, y1) in zip(hull, hull[1:] + hull[:1]):
        m.face([V(x0, y0, 0.14), V(x1, y1, 0.14), V(x1, y1, -0.14), V(x0, y0, -0.14)], SACK, 1.2)
    m.tube(V(0, 3.0, 0), V(0, 3.9, 0), 0.025, 0.018, SACK, 1.3, segs=6)
    sail = [V(-0.38, 3.2, 0.03), V(0.38, 3.2, 0.03), V(0.32, 3.7, 0.03), V(-0.32, 3.7, 0.03)]
    m.face(sail, CLOTH, 1.15)
    m.face(sail[::-1], CLOTH, 0.95)
    return m


def br_quay():
    """Four metres of the quay: pale flags between two narrow canals with stone lips and mooring posts."""
    m = Model()
    for row in range(7):
        x = -1.15
        while x < 1.1:
            w = min(1.15 - x, 0.45 + rng.random() * 0.3)
            ashlar(m, (x + w / 2, 0.012, -1.714 + row * 0.571), (w / 2 - 0.015, 0.022, 0.27), STONE, 1.15 * tone(0.14))
            x += w
    for s in (-1, 1):
        m.box((s * 1.55, 0.008, 0), (0.28, 0.006, 2.0), ROOF, 0.55)
        for i in range(5):
            m.box((s * 1.55 + (rng.random() - 0.5) * 0.2, 0.016, -1.7 + i * 0.85), (0.12, 0.002, 0.02), ROOF, 1.25)
        for x in (1.22, 1.9):
            for i in range(4):
                ashlar(m, (s * x, 0.04, -1.5 + i * 1.0), (0.07, 0.05, 0.49), STONE, TRIM * tone(0.06))
        m.lathe(V(s * 1.2, 0.05, 0.4), [(0.1, 0), (0.08, 0.45), (0.11, 0.52), (0.03, 0.6)], DARKWOOD, 1.4, segs=8, smooth=False)
    return m


def br_mast():
    """A ship's mast seen over the quays."""
    m = Model()
    mast(m, 0, 0, 5.0)
    return m


# ---------------------------------------------------------------- the fen village

def stilts(m, hw, hd, y):
    for x in (-hw + 0.15, 0, hw - 0.15):
        for z in (-hd + 0.15, hd - 0.1):
            m.tube(V(x, 0, z), V(x, y, z), 0.09, 0.08, DARKWOOD, 1.3, segs=8)
    n = int(hw * 2 / 0.28)
    for i in range(n):
        m.box((-hw + (i + 0.5) * hw * 2 / n, y, 0), (hw / n - 0.01, 0.06, hd), WOOD, tone(0.18))


def planked(m, hw, hd, y0, y1):
    for yaw, half, depth in ((0, hw, hd), (math.pi, hw, hd), (math.pi / 2, hd, hw), (-math.pi / 2, hd, hw)):
        sub = Model()
        n = int(half * 2 / 0.26)
        for i in range(n):
            ashlar(sub, (-half + (i + 0.5) * half * 2 / n, (y0 + y1) / 2, 0), (half / n - 0.008, (y1 - y0) / 2, 0.04), WOOD, tone(0.22))
        merge(m, sub, Matrix.Rotation(yaw, 4, 'Y') @ Matrix.Translation((0, 0, depth)))


def br_stilthouse():
    """A fen house: plank walls on stilts under thick reed, a ladder to its door, nets on the wall."""
    m = Model()
    hw, hd, y = 1.9, 1.2, 0.55
    stilts(m, hw + 0.25, hd + 0.3, y)
    planked(m, hw, hd, y, 2.2)
    sub = Model()
    water_door(sub, -0.3, hd + 0.05, 0.8, 1.45)
    white_window(sub, 1.05, 0.85, hd + 0.05, 0.4, 0.45)
    merge(m, sub, Matrix.Translation((0, y, 0)))
    thatch(m, -hw - 0.3, hw + 0.3, 2.15, 3.55, hd + 0.4)
    for s in (-1, 1):
        m.face([V(s * hw, 2.2, -hd), V(s * hw, 2.2, hd), V(s * hw, 3.45, 0)][::s], WOOD, 0.9)
    for s in (-1, 1):
        m.tube(V(-0.3 + s * 0.3, 0, hd + 0.85), V(-0.3 + s * 0.3, y, hd + 0.35), 0.035, 0.035, WOOD, segs=5)
    for k in range(3):
        m.box((-0.3, 0.12 + k * 0.18, hd + 0.75 - k * 0.15), (0.3, 0.025, 0.06), WOOD)
    for k in range(7):
        m.rope(V(-1.75 + k * 0.14, 2.0, hd + 0.07), V(-1.45 + k * 0.14, 1.05, hd + 0.09))
        m.rope(V(-0.9 - k * 0.14, 2.0, hd + 0.08), V(-1.2 - k * 0.14, 1.05, hd + 0.1))
    cm.barrel(m, (1.55, y + 0.05, hd + 0.2), 0.45, 0.17)
    return m


def br_stilthouse_lit():
    m = Model()
    glow_quad(m, 1.05, 1.4, 1.31, 0.34, 0.38)
    return m


def br_reevehall():
    """The reeve's house: brick below, a stepped gable in the middle and a copper bellcote."""
    m = Model()
    hw, hd = 3.4, 1.75
    brick_box(m, hw, hd - 0.1, 0, 2.5, gaps=[(-0.65, 0.65, 0, 1.75)])
    water_door(m, 0, hd - 0.01, 1.2, 1.75)
    for x in (-2.5, -1.4, 1.4, 2.5):
        white_window(m, x, 1.15, hd - 0.01, 0.46, 0.9)
    string_course(m, -hw, hw, 2.5, hd)
    thatch(m, -hw - 0.3, hw + 0.3, 2.45, 4.1, hd + 0.35)
    stepped_gable(m, 1.15, 2.55, 4.5, hd + 0.05)
    white_window(m, 0, 3.15, hd + 0.17, 0.36, 0.55)
    for s in (-1, 1):
        sub = Model()
        stepped_gable(sub, hd, 2.5, 4.3, 0)
        merge(m, sub, Matrix.Translation((s * hw, 0, -0.05)) @ Matrix.Rotation(s * math.pi / 2, 4, 'Y'))
    sub = Model()
    for s in (-1, 1):
        sub.box((s * 0.28, 4.3, 0), (0.05, 0.45, 0.05), DARKWOOD)
    sub.lathe(V(0, 4.25, 0), [(0.18, 0), (0.12, 0.22), (0.05, 0.3)], SACK, 1.3, segs=10)
    spire(sub, (0, 4.75, 0), 0.4, 0.9)
    merge(m, sub, Matrix.Translation((-1.9, 0, 0)))
    for s in (-1, 1):
        m.box((s * 2.0, 0.42, hd + 0.4), (0.65, 0.05, 0.18), WOOD)
        for dx in (-0.5, 0.5):
            m.box((s * 2.0 + dx, 0.2, hd + 0.4), (0.05, 0.2, 0.15), DARKWOOD)
    return m


def br_reevehall_lit():
    m = Model()
    for x in (-2.5, -1.4, 1.4, 2.5):
        glow_quad(m, x, 1.15, 1.765, 0.4, 0.82)
    return m


def br_boatshed():
    """The boat shed: a reed roof on posts over an upturned boat, with fish baskets and casks."""
    m = Model()
    for x in (-2.4, 0, 2.4):
        for z in (-1.25, 1.2):
            m.box((x, 1.0, z), (0.09, 1.0, 0.09), WOOD, tone())
    thatch(m, -2.7, 2.7, 1.95, 3.3, 1.7)
    planked(m, 2.4, 1.25, 0, 0.5)
    # the boat, keel up on two blocks
    n = 12
    for i in range(n):
        a, b = i / n, (i + 1) / n
        for s in (-1, 1):
            wa, wb = math.sin(math.pi * (0.06 + 0.88 * a)) * 0.55, math.sin(math.pi * (0.06 + 0.88 * b)) * 0.55
            xa, xb = -1.9 + 3.0 * a, -1.9 + 3.0 * b
            q = [V(xa, 0.62, 0.3 + s * wa), V(xb, 0.62, 0.3 + s * wb), V(xb, 1.12, 0.3), V(xa, 1.12, 0.3)]
            m.face(q if s > 0 else q[::-1], WOOD, 0.85 + 0.2 * (i % 2))
            m.tube(q[0], q[1], 0.035, 0.035, ROOF, 0.9, segs=4)
    m.tube(V(-1.9, 1.14, 0.3), V(1.1, 1.14, 0.3), 0.05, 0.05, DARKWOOD, 1.3, segs=6)
    for x in (1.5, 2.0):
        m.lathe(V(x, 0.5, 0.2), [(0.18, 0), (0.27, 0.4), (0.24, 0.42)], SACK, 0.9, segs=10, smooth=False)
        for i in range(5):
            m.rock((x + (rng.random() - 0.5) * 0.25, 0.94, 0.2 + (rng.random() - 0.5) * 0.25), 0.08, STEEL, 1.0, 0.45, seed=i)
    cm.barrel(m, (1.6, 0.5, -0.7), 0.7, 0.23)
    return m


def br_nets():
    """Nets drying on poles, floats along their heads."""
    m = Model()
    for x in (-1.9, 0, 1.9):
        m.tube(V(x, 0, 0), V(x, 1.75, 0), 0.05, 0.04, WOOD, segs=6)
    m.tube(V(-2.0, 1.7, 0), V(2.0, 1.7, 0), 0.03, 0.03, WOOD, segs=5)
    for k in range(26):
        x = -1.9 + k * 0.146
        m.rope(V(x, 1.68, 0.02), V(x + 0.55, 0.45 + 0.1 * math.sin(k), 0.1))
        m.rope(V(x + 0.55, 1.68, 0.03), V(x, 0.45 + 0.1 * math.cos(k), 0.11))
    for k in range(13):
        m.rock((-1.8 + k * 0.3, 1.7, 0.08), 0.07, CLOTH if k % 3 else SACK, 1.2, 1.0, seed=k)
    return m


MODELS.update({
    "br_house": (br_house, True), "br_house_lit": (br_house_lit, False), "br_brewhouse": (br_brewhouse, True), "br_brewhouse_lit": (br_brewhouse_lit, False),
    "br_arsenal": (br_arsenal, True), "br_arsenal_lit": (br_arsenal_lit, False), "br_burg": (br_burg, True), "br_burg_lit": (br_burg_lit, False),
    "br_wall": (br_wall, True), "br_tower": (br_tower, True), "br_watergate": (br_watergate, True), "br_harbour": (br_harbour, True),
    "br_cistern": (br_cistern, True), "br_column": (br_column, True), "br_quay": (br_quay, False), "br_mast": (br_mast, False),
    "br_stilthouse": (br_stilthouse, True), "br_stilthouse_lit": (br_stilthouse_lit, False), "br_reevehall": (br_reevehall, True), "br_reevehall_lit": (br_reevehall_lit, False),
    "br_boatshed": (br_boatshed, True), "br_nets": (br_nets, False),
})

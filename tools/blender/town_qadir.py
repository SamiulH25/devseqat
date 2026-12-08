"""The Qadir settlement models. The Collegium has no temples: scholar-engineers' work. Pale cut stone and tan sandstone, flat
roofs, plain round arches and columns; slit observatory domes with telescopes, clock dials, gears, water wheels, glass and brass.
No minarets, onion domes or horseshoe arches: it read as a mosque town. Run by town_models.py after the others, whose helpers it
uses. CANVAS is the lime wash; ROOF is the blue glass."""

SAND = ENDGRAIN  # tan sandstone
BRASS = SACK     # at a high tone it reads as brass


def cube(m, hw, hd, y0, y1, slot=CANVAS, t=1.08, parapet=0.2):
    """A flat-roofed block: four rendered faces, a roof floor, a plinth and a cornice."""
    for yaw, half, depth in ((0, hw, hd), (math.pi, hw, hd), (math.pi / 2, hd, hw), (-math.pi / 2, hd, hw)):
        sub = Model()
        sub.face([V(-half, y0, 0), V(half, y0, 0), V(half, y1, 0), V(-half, y1, 0)], slot, t)
        sub.box((0, y0 + 0.14, 0.015), (half + 0.02, 0.14, 0.03), SAND, 1.05)
        sub.box((0, y1 - 0.04, 0.05), (half + 0.08, 0.05, 0.08), SAND, 1.35)
        if parapet:
            sub.box((0, y1 + parapet / 2, -0.09), (half, parapet / 2, 0.09), slot, t * 1.02)
            sub.box((0, y1 + parapet + 0.02, -0.08), (half + 0.04, 0.03, 0.13), SAND, 1.3)
        merge(m, sub, Matrix.Rotation(yaw, 4, 'Y') @ Matrix.Translation((0, 0, depth)))
    m.face([V(-hw, y1, hd), V(hw, y1, hd), V(hw, y1, -hd), V(-hw, y1, -hd)], SAND, 0.9)


def round_head(x, y, z, r, n=10):
    return [V(x + r * math.cos(i / n * math.pi), y + r * math.sin(i / n * math.pi), z) for i in range(n + 1)]


def qd_window(m, x, y, z, w=0.46, h=0.8):
    """A tall round-headed window glazed in small panes, on a sill."""
    r = w / 2
    top = y + h / 2 - r
    m.face([V(x - r, y - h / 2, z + 0.01), V(x + r, y - h / 2, z + 0.01)] + round_head(x, top, z + 0.01, r), ROOF, 0.8)
    for dx in (-r / 3, r / 3):
        m.box((x + dx, (y - h / 2 + top) / 2 + 0.05, z + 0.02), (0.01, (top - y + h / 2) / 2 + 0.03, 0.008), BRASS, 1.2)
    for k in range(3):
        m.box((x, y - h / 2 + (k + 1) * (top - y + h / 2) / 3, z + 0.02), (r, 0.01, 0.008), BRASS, 1.2)
    arch_ring(m, x, top, z + 0.03, r, 0.07, 0.08, 7, SAND)
    m.box((x, y - h / 2 - 0.04, z + 0.05), (r + 0.12, 0.045, 0.08), SAND, 1.4)
    for s in (-1, 1):
        m.box((x + s * (r + 0.04), (y - h / 2 + top) / 2, z + 0.03), (0.04, (top - y + h / 2) / 2, 0.035), SAND, 1.35)


def qd_door(m, x, z, w, h, y0=0.0):
    """A round-headed door of dark planks bound in brass."""
    r = w / 2
    spring = y0 + h - r
    m.face([V(x - r, y0, z + 0.01), V(x + r, y0, z + 0.01)] + round_head(x, spring, z + 0.01, r), LINING, 1.0)
    for i in range(6):
        a = x - r + (i + 0.5) * w / 6
        top = spring + math.sqrt(max(0, r * r - (a - x) ** 2))
        m.box((a, (y0 + top) / 2, z + 0.025), (w / 12 - 0.008, (top - y0) / 2 - 0.015, 0.015), DARKWOOD, 1.4 * tone(0.15))
    for k in (0.2, 0.55):
        m.box((x, y0 + h * k, z + 0.05), (r * 0.92, 0.035, 0.012), BRASS, 1.25)
    arch_ring(m, x, spring, z + 0.05, r, 0.12, 0.14, 11, SAND)
    for s in (-1, 1):
        m.box((x + s * (r + 0.07), (y0 + spring) / 2, z + 0.05), (0.07, (spring - y0) / 2, 0.07), SAND, 1.3)


def band(m, x0, x1, y, z, h=0.16):
    """A riveted brass band."""
    m.box(((x0 + x1) / 2, y, z), ((x1 - x0) / 2, h / 2, 0.025), BRASS, 1.15)
    n = max(1, int((x1 - x0) / 0.3))
    for i in range(n):
        m.rock((x0 + (i + 0.5) * (x1 - x0) / n, y, z + 0.035), h * 0.2, IRON, 1.4, 1.0, seed=i)


def column(m, x, z, h, r=0.13, y0=0.0):
    m.lathe(V(x, y0, z), [(r * 1.6, 0), (r * 1.6, 0.1), (r * 1.1, 0.16), (r * 0.85, h - 0.18), (r * 1.5, h - 0.08), (r * 1.5, h)], CANVAS, 1.15, segs=10, smooth=False)


def ring(m, c, r, rot=None, w=0.03, slot=BRASS, n=20):
    rot = rot or Matrix.Identity(3)
    c = Vector(c)
    sweep(m, [c + rot @ V(math.cos(i / n * math.tau) * r, math.sin(i / n * math.tau) * r, 0) for i in range(n + 1)], w, w, slot, 1.3)


def armillary(m, c, r=0.5):
    c = Vector(c)
    for k, rot in ((1.0, Matrix.Identity(3)), (0.9, Matrix.Rotation(math.pi / 2, 3, 'Y')), (0.8, Matrix.Rotation(math.pi / 2 - 0.45, 3, 'X'))):
        ring(m, c, r * k, rot, r * 0.055)
    m.tube(c + V(-r, -r, 0) * 0.8, c + V(r, r, 0) * 0.8, 0.02, 0.02, IRON, segs=5)
    m.rock(c, r * 0.22, ROOF, 1.3, 1.0, seed=3)


def gear(m, c, r, teeth=12, d=0.1, slot=BRASS):
    """A spoked cog facing +z."""
    c = Vector(c)
    ring(m, c, r * 0.82, None, d / 2, slot, 24)
    for i in range(teeth):
        a = i / teeth * math.tau
        m.box(c + V(math.cos(a), math.sin(a), 0) * r * 0.96, (r * 0.13, r * 0.11, d / 2), slot, 1.2, rot=Matrix.Rotation(a, 3, 'Z'))
    for i in range(3):
        a = i / 3 * math.pi
        m.box(c, (r * 0.8, r * 0.07, d / 3), slot, 1.05, rot=Matrix.Rotation(a, 3, 'Z'))
    m.rock(c + V(0, 0, d / 2), r * 0.18, IRON, 1.3, 1.0, seed=5)


def dial(m, c, r):
    """A clock face: brass rim, pale plate, twelve marks and two hands."""
    c = Vector(c)
    for k, (rr, slot, t) in enumerate(((r, BRASS, 1.25), (r * 0.82, CANVAS, 1.2))):
        m.face([c + V(math.cos(i / 24 * math.tau) * rr, math.sin(i / 24 * math.tau) * rr, 0.012 * k) for i in range(24)], slot, t)
    for i in range(12):
        a = i / 12 * math.tau
        m.box(c + V(math.cos(a) * r * 0.68, math.sin(a) * r * 0.68, 0.02), (r * 0.07, r * 0.022, 0.008), IRON, 1.0, rot=Matrix.Rotation(a, 3, 'Z'))
    m.tube(c + V(0, 0, 0.04), c + V(-r * 0.22, r * 0.45, 0.04), r * 0.035, r * 0.02, IRON, segs=4)
    m.tube(c + V(0, 0, 0.045), c + V(r * 0.6, r * 0.12, 0.045), r * 0.028, r * 0.012, IRON, segs=4)
    ring(m, c + V(0, 0, 0.02), r, None, r * 0.05, BRASS, 24)


def observatory(m, c, r, drum=0.5, segs=16, aim=0.75):
    """A hemisphere of steel plates on brass ribs, its slit open and the telescope looking out."""
    c = Vector(c)
    m.lathe(c, [(r * 1.02, 0), (r * 1.02, drum)], CANVAS, 1.08, segs=segs, smooth=False)
    m.lathe(c + V(0, drum, 0), [(r * 1.14, -0.05), (r * 1.14, 0.06), (r, 0.06)], BRASS, 1.2, segs=segs, smooth=False)
    base = c + V(0, drum + 0.05, 0)
    rows = 5
    slit = segs // 4 - 1  # the plates just right of dead ahead

    def P(i, k, out=1.0):
        a, e = i / segs * math.tau, k / rows * math.pi / 2
        return base + V(math.cos(a) * math.cos(e), math.sin(e), math.sin(a) * math.cos(e)) * r * out

    for i in range(segs):
        for k in range(rows):
            open_ = i == slit and k > 0
            q = [P(i + 1, k), P(i, k), P(i, k + 1), P(i + 1, k + 1)]
            if open_:
                q = [P(i + 1, k, 0.86), P(i, k, 0.86), P(i, k + 1, 0.86), P(i + 1, k + 1, 0.86)]
            m.face(q[:3] if k == rows - 1 else q, LINING if open_ else STEEL, 1.0 if open_ else 0.9 * tone(0.1))
        sweep(m, [P(i, k, 1.015) for k in range(rows + 1)], 0.022 if i not in (slit, slit + 1) else 0.05, 0.022, BRASS, 1.2)
    a = (slit + 0.5) / segs * math.tau
    look = V(math.cos(a) * math.cos(aim), math.sin(aim), math.sin(a) * math.cos(aim))
    mid = base + V(0, r * 0.15, 0)
    m.tube(mid, mid + look * r * 1.65, r * 0.1, r * 0.13, BRASS, 1.35, segs=8)
    for k in (1.15, 1.62):
        m.tube(mid + look * r * k, mid + look * r * (k + 0.07), r * 0.17, r * 0.17, IRON, segs=8)


def merlons_plain(m, hw, hd, y, step=0.8, slot=SAND):
    for yaw, half, depth in ((0, hw, hd), (math.pi, hw, hd), (math.pi / 2, hd, hw), (-math.pi / 2, hd, hw)):
        sub = Model()
        n = max(2, int(half * 2 / step))
        for i in range(n):
            x = -half + (i + 0.5) * half * 2 / n
            sub.box((x, 0.2, 0), (half / n * 0.62, 0.2, 0.11), slot, 1.1 * tone(0.08))
            sub.box((x, 0.43, 0), (half / n * 0.72, 0.035, 0.15), slot, 1.35)
        merge(m, sub, Matrix.Rotation(yaw, 4, 'Y') @ Matrix.Translation((0, y, depth - 0.08)))


def glass_vault(m, hw, hd, y, h):
    """A pitched roof of blue glass in brass frames."""
    for s in (-1, 1):
        q = [V(-hw, y, s * hd), V(hw, y, s * hd), V(hw, y + h, 0), V(-hw, y + h, 0)]
        m.face(q if s > 0 else q[::-1], ROOF, 1.15 if s > 0 else 0.85)
        n = max(2, int(hw * 2 / 0.45))
        for i in range(n + 1):
            x = -hw + i * hw * 2 / n
            m.tube(V(x, y + 0.02, s * (hd + 0.01)), V(x, y + h + 0.02, 0), 0.025, 0.025, BRASS, 1.2, segs=4)
        m.tube(V(-hw, y + h / 2 + 0.02, s * hd / 2), V(hw, y + h / 2 + 0.02, s * hd / 2), 0.02, 0.02, BRASS, 1.1, segs=4)
    for s in (-1, 1):
        m.face([V(s * hw, y, -hd), V(s * hw, y, hd), V(s * hw, y + h, 0)][::-s], ROOF, 1.0)
    m.tube(V(-hw - 0.05, y + h + 0.03, 0), V(hw + 0.05, y + h + 0.03, 0), 0.06, 0.06, BRASS, 1.3, segs=6)


def tank(m, x, y, z, r=0.4, h=0.7):
    """A brass water tank on legs with its pipe."""
    for a in range(4):
        q = a * math.pi / 2 + 0.78
        m.tube(V(x + math.cos(q) * r * 0.8, y, z + math.sin(q) * r * 0.8), V(x + math.cos(q) * r * 0.8, y + 0.3, z + math.sin(q) * r * 0.8), 0.035, 0.035, IRON, segs=5)
    m.lathe(V(x, y + 0.3, z), [(r, 0), (r, h), (r * 0.7, h + 0.12), (0.02, h + 0.2)], BRASS, 1.0, segs=12, smooth=False)
    for k in (0.08, h - 0.08):
        ring(m, (x, y + 0.3 + k, z), r * 1.01, Matrix.Rotation(math.pi / 2, 3, 'X'), 0.025, IRON, 16)


def flue(m, x, z, y0, y1, r=0.22):
    """A furnace chimney of brick with an iron crown."""
    m.lathe(V(x, y0, z), [(r * 1.25, 0), (r, y1 - y0)], SAND, 0.85, segs=8, smooth=False)
    for k in (0.35, 0.7, 0.98):
        ring(m, (x, y0 + (y1 - y0) * k, z), r * (1.25 - 0.25 * k) + 0.01, Matrix.Rotation(math.pi / 2, 3, 'X'), 0.03, IRON, 12)


def banner_long(m, x, y, z, w=0.45, h=1.3):
    """The college's hanging: a plain field with a brass ring and star."""
    m.tube(V(x - w / 2 - 0.08, y, z + 0.05), V(x + w / 2 + 0.08, y, z + 0.05), 0.025, 0.025, BRASS, 1.2, segs=6)
    m.box((x, y - h / 2, z + 0.06), (w / 2, h / 2, 0.012), CLOTH, 1.05)
    c = V(x, y - h * 0.4, z + 0.085)
    ring(m, c, w * 0.27, None, 0.018, BRASS, 14)
    for a in (0, math.pi / 4, math.pi / 2, math.pi * 0.75):
        m.box(c, (w * 0.36, 0.014, 0.006), BRASS, 1.35, rot=Matrix.Rotation(a, 3, 'Z'))


def jar(m, x, z, s=1.0, slot=SAND):
    m.lathe(V(x, 0, z), [(0.08 * s, 0), (0.2 * s, 0.2 * s), (0.18 * s, 0.4 * s), (0.07 * s, 0.52 * s), (0.1 * s, 0.6 * s)], slot, 0.95, segs=10)


def flask(m, x, y, z, s=1.0):
    m.lathe(V(x, y, z), [(0.04 * s, 0), (0.2 * s, 0.1 * s), (0.2 * s, 0.22 * s), (0.06 * s, 0.34 * s), (0.06 * s, 0.52 * s), (0.09 * s, 0.54 * s)], ROOF, 1.35, segs=10)


# ---------------------------------------------------------------- town and castle

def qd_house():
    """A white house with glazed windows, a roof tank and its pipe, and a small glass skylight."""
    m = Model()
    hw, hd = 1.65, 1.8
    cube(m, hw, hd, 0, 2.9)
    qd_door(m, -0.6, hd, 0.9, 1.75)
    qd_window(m, 0.8, 1.15, hd, 0.5, 0.85)
    for x in (-0.7, 0.75):
        qd_window(m, x, 2.3, hd, 0.46, 0.75)
    band(m, -hw, hw, 1.82, hd + 0.02, 0.09)
    sub = Model()
    cube(sub, 0.75, 0.75, 2.9, 3.75, parapet=0.12)
    qd_window(sub, 0, 3.35, 0.75, 0.34, 0.5)
    merge(m, sub, Matrix.Translation((-0.65, 0, -0.7)))
    tank(m, 0.85, 2.9, -0.7, 0.45, 0.65)
    m.tube(V(1.35, 3.3, -0.4), V(1.72, 3.1, 0.2), 0.04, 0.04, IRON, segs=6)
    m.tube(V(1.72, 3.1, 0.2), V(1.72, 0.2, 0.2), 0.04, 0.04, IRON, segs=6)
    jar(m, 1.3, hd + 0.3, 0.9)
    return m


def qd_house_lit():
    m = Model()
    glow_quad(m, 0.8, 1.08, 1.835, 0.44, 0.66)
    for x in (-0.7, 0.75):
        glow_quad(m, x, 2.25, 1.835, 0.4, 0.6)
    return m


def qd_inn():
    """The inn: a long stone front with tall windows, a glass-roofed hall above, a still's chimney and the sign of the flask."""
    m = Model()
    hw, hd = 4.3, 2.0
    cube(m, hw, hd, 0, 2.9, parapet=0.22)
    qd_door(m, 0, hd, 1.4, 2.2)
    for x in (-3.4, -2.2, 2.2, 3.4):
        qd_window(m, x, 1.35, hd, 0.7, 1.4)
    band(m, -hw, hw, 2.4, hd + 0.02)
    sub = Model()
    cube(sub, 2.6, 1.15, 2.9, 3.35, parapet=0.0)
    glass_vault(sub, 2.6, 1.15, 3.35, 0.95)
    merge(m, sub, Matrix.Translation((-0.5, 0, -0.3)))
    flue(m, 3.2, -0.9, 2.9, 5.2, 0.28)
    tank(m, -3.6, 2.9, -0.6, 0.45, 0.7)
    m.tube(V(-3.15, 3.4, -0.6), V(-2.9, 3.4, -0.4), 0.05, 0.05, BRASS, 1.2, segs=6)
    gear(m, (0, 2.62, hd + 0.08), 0.36, 12)
    m.tube(V(1.05, 2.25, hd), V(1.05, 2.25, hd + 1.0), 0.03, 0.03, IRON, segs=6)
    m.rope(V(1.05, 2.25, hd + 0.75), V(1.05, 2.05, hd + 0.75))
    flask(m, 1.05, 1.5, hd + 0.75, 1.1)
    for x, s in ((3.9, 1.2), (3.45, 0.9), (-4.0, 1.3)):
        jar(m, x, hd + 0.45, s)
    cm.barrel(m, (-2.9, 0, hd + 0.45), 0.7, 0.23)
    m.box((2.8, 0.5, hd + 0.55), (0.65, 0.04, 0.25), WOOD)
    m.box((2.8, 0.25, hd + 0.55), (0.06, 0.25, 0.06), DARKWOOD)
    for i, x in enumerate((2.45, 2.8, 3.1)):
        flask(m, x, 0.54, hd + 0.55, 0.45 + 0.1 * (i % 2))
    return m


def qd_inn_lit():
    m = Model()
    for x in (-3.4, -2.2, 2.2, 3.4):
        glow_quad(m, x, 1.25, 2.035, 0.62, 1.1)
    glow_quad(m, 0, 0.95, 2.06, 0.9, 1.5)
    for x in (-2.0, -0.5, 1.0):
        glow_quad(m, x, 3.13, 0.87, 0.9, 0.3)
    return m


def qd_arsenal():
    """The engineers' arsenal: battered stone, a great cog over the gate, a furnace chimney and a lifting jib."""
    m = Model()
    hw, hd = 2.4, 1.5
    walls(m, hw, hd, 0, 3.1, [(-0.75, 0.75, 0, 2.0)], SAND)
    qd_door(m, 0, hd + 0.1, 1.45, 2.05)
    for s in (-1, 1):
        for k in (-1, 1):
            m.face([V(s * 2.4 + k * 0.28, 0, 2.15), V(s * 2.4 + k * 0.2, 3.1, 1.65), V(s * 2.4 - k * 0.2, 3.1, 1.65), V(s * 2.4 - k * 0.28, 0, 2.15)][::k], SAND, 1.15)
        m.face([V(s * 2.4 + 0.28, 0, 2.15), V(s * 2.4 - 0.28, 0, 2.15), V(s * 2.4 - 0.2, 3.1, 1.65), V(s * 2.4 + 0.2, 3.1, 1.65)][::-1], SAND, 1.25)
        qd_window(m, s * 1.55, 1.9, hd + 0.11, 0.4, 0.7)
        banner_long(m, s * 1.55, 1.35, hd + 0.13, 0.5, 1.0)
    m.box((0, 3.15, 0), (hw + 0.2, 0.09, hd + 0.2), SAND, 1.35)
    merlons_plain(m, hw + 0.1, hd + 0.1, 3.24, 0.8)
    gear(m, (0, 2.62, hd + 0.2), 0.56, 14, 0.14)
    gear(m, (0.7, 2.98, hd + 0.17), 0.27, 9, 0.1, IRON)
    flue(m, -1.5, -0.6, 3.2, 5.6, 0.3)
    m.tube(V(1.5, 3.2, -0.3), V(1.5, 4.9, -0.3), 0.1, 0.08, DARKWOOD, 1.3, segs=8)
    m.tube(V(1.5, 4.8, -0.3), V(3.2, 5.1, 0.9), 0.07, 0.05, DARKWOOD, 1.4, segs=6)
    m.tube(V(1.5, 4.0, -0.3), V(2.5, 4.97, 0.4), 0.035, 0.035, IRON, segs=5)
    m.rope(V(3.15, 5.1, 0.88), V(3.15, 3.4, 0.88))
    m.box((3.15, 3.2, 0.88), (0.2, 0.2, 0.2), WOOD, tone(0.1), bevel=0.02)
    tank(m, 2.85, 0, hd + 0.3, 0.36, 0.8)
    for i in range(3):
        cm.spear(m, (-1.0 - 0.14 * i, 0.02, hd + 0.85), (-1.05 - 0.14 * i, 2.1 + 0.08 * i, hd + 0.5), tone(0.2))
    return m


def qd_arsenal_lit():
    m = Model()
    glow_quad(m, 0, 0.85, 1.63, 0.9, 1.5)
    return m


def qd_collegium():
    """The Collegium: a colonnade and pediment with the great clock, the observatory over the hall, armillary spheres on its wings."""
    m = Model()
    hw, hd, base = 4.0, 2.3, 0.9
    m.box((0, base / 2, 0), (hw + 0.2, base / 2, hd + 0.05), SAND, 0.85)
    masonry(m, -hw - 0.2, hw + 0.2, 0, base, hd + 0.05, 0.2, 0.3, 0.7, slot=SAND)
    b = Model()
    cube(b, hw - 0.3, hd - 0.4, 0, 3.3, parapet=0.25)
    qd_door(b, 0, hd - 0.4, 1.7, 2.5)
    for x in (-3.0, -2.0, 2.0, 3.0):
        qd_window(b, x, 1.15, hd - 0.4, 0.55, 1.3)
        qd_window(b, x, 2.55, hd - 0.4, 0.4, 0.6)
    for x in (-1.65, -1.05, 1.05, 1.65):
        column(b, x, hd + 0.15, 3.0, 0.15)
    b.box((0, 3.13, hd - 0.1), (2.0, 0.14, 0.45), CANVAS, 1.15)
    band(b, -2.0, 2.0, 3.13, hd + 0.36, 0.14)
    tri = [V(-2.15, 3.27, hd + 0.35), V(2.15, 3.27, hd + 0.35), V(0, 4.55, hd + 0.35)]
    b.face(tri, CANVAS, 1.12)
    for s in (-1, 1):
        beam_a, beam_b = V(s * 2.25, 3.28, hd + 0.4), V(0, 4.66, hd + 0.4)
        b.tube(beam_a, beam_b, 0.1, 0.1, SAND, 1.35, segs=6)
        b.face([V(s * 2.15, 3.27, hd + 0.35), V(0, 4.55, hd + 0.35), V(0, 4.55, hd - 0.5), V(s * 2.15, 3.27, hd - 0.5)][::s], SAND, 1.0)
    dial(b, (0, 3.78, hd + 0.4), 0.52)
    for s in (-1, 1):
        wing = Model()
        cube(wing, 0.75, 0.75, -base, 4.3, SAND, 1.12, 0.2)
        qd_window(wing, 0, 3.3, 0.75, 0.45, 0.85)
        qd_window(wing, 0, 1.6, 0.75, 0.45, 0.85)
        band(wing, -0.75, 0.75, 4.0, 0.77)
        wing.lathe(V(0, 4.3, 0), [(0.35, 0), (0.12, 0.2), (0.1, 0.55)], BRASS, 1.1, segs=8, smooth=False)
        armillary(wing, (0, 5.4, 0), 0.62)
        banner_long(wing, 0, 2.7, 0.76, 0.55, 0.65)
        merge(b, wing, Matrix.Translation((s * 3.7, 0, 1.2)))
    observatory(b, (0, 3.3, -0.5), 1.75, 1.35)
    merge(m, b, Matrix.Translation((0, base, 0)))
    for i in range(5):
        y = base - (i + 1) * base / 5
        m.box((0, y / 2 + 0.05, hd + 0.45 + i * 0.32), (1.9 + i * 0.12, y / 2 + 0.05, 0.18), SAND, 1.3 * tone(0.08))
    return m


def qd_collegium_lit():
    m = Model()
    for x in (-3.0, -2.0, 2.0, 3.0):
        glow_quad(m, x, 1.95, 1.935, 0.48, 1.05)
        glow_quad(m, x, 3.4, 1.935, 0.34, 0.44)
    for x in (-3.7, 3.7):
        for y in (2.4, 4.1):
            glow_quad(m, x, y, 1.985, 0.38, 0.65)
    glow_quad(m, 0, 2.0, 1.96, 1.1, 1.9)
    return m


def qd_wall():
    """Smooth stone with a battered foot, a buttress and a brass lamp."""
    m = Model()
    masonry(m, -2.0, 2.0, 0, 2.7, 0, 0.5, 0.34, 0.75, slot=SAND)
    m.face([V(-2.0, 0, 0.55), V(2.0, 0, 0.55), V(2.0, 0.8, 0.26), V(-2.0, 0.8, 0.26)], SAND, 0.95)
    m.box((0, 2.76, 0), (2.0, 0.07, 0.34), SAND, 1.35)
    for x in (-1.5, -0.5, 0.5, 1.5):
        m.box((x, 3.05, 0.1), (0.3, 0.22, 0.13), SAND, 1.1 * tone(0.08))
        m.box((x, 3.3, 0.1), (0.35, 0.035, 0.17), SAND, 1.35)
    m.box((0, 1.4, 0.34), (0.16, 1.4, 0.1), SAND, 1.2)
    m.tube(V(0, 2.2, 0.42), V(0, 2.2, 0.68), 0.025, 0.025, IRON, segs=5)
    m.lathe(V(0, 1.9, 0.68), [(0.07, 0), (0.12, 0.1), (0.1, 0.22), (0.02, 0.28)], BRASS, 1.3, segs=8, smooth=False)
    return m


def qd_tower():
    """A signal tower: a man on its roof at five metres, a shade on iron posts and the signal mirror."""
    m = Model()
    cube(m, 1.2, 1.2, 0, 4.9, SAND, 1.08, 0.15)
    merlons_plain(m, 1.22, 1.22, 5.0, 0.8)
    qd_window(m, 0, 2.0, 1.2, 0.4, 0.75)
    qd_window(m, 0, 3.6, 1.2, 0.4, 0.75)
    band(m, -1.2, 1.2, 4.45, 1.22)
    for sx in (-1, 1):
        for sz in (-1, 1):
            m.tube(V(sx * 0.95, 5.0, sz * 0.95), V(sx * 0.95, 7.0, sz * 0.95), 0.045, 0.045, IRON, segs=6)
    top = V(0, 7.55, 0)
    q = [V(-1.3, 7.0, 1.3), V(1.3, 7.0, 1.3), V(1.3, 7.0, -1.3), V(-1.3, 7.0, -1.3)]
    for i in range(4):
        m.face([q[i], q[(i + 1) % 4], top], STEEL, 0.9 if i % 2 else 1.0)
        m.tube(q[i], top, 0.035, 0.035, BRASS, 1.2, segs=5)
    m.tube(top, top + V(0, 0.45, 0), 0.04, 0.04, IRON, segs=6)
    c = top + V(0, 0.8, 0)
    m.face([c + V(math.cos(i / 16 * math.tau) * 0.4, math.sin(i / 16 * math.tau) * 0.4, 0) for i in range(16)], STEEL, 1.35)
    m.face([c + V(math.cos(-i / 16 * math.tau) * 0.4, math.sin(-i / 16 * math.tau) * 0.4, -0.01) for i in range(16)], BRASS, 0.9)
    ring(m, c, 0.42, None, 0.045)
    return m


def qd_gate():
    """Two stone towers, an iron-bound gate and the counterweight gearing over the arch."""
    m = Model()
    for s in (-1, 1):
        sub = Model()
        cube(sub, 0.72, 0.72, 0, 4.3, SAND, 1.1, 0.15)
        merlons_plain(sub, 0.74, 0.74, 4.4, 0.6)
        band(sub, -0.72, 0.72, 3.85, 0.74)
        banner_long(sub, 0, 3.1, 0.74, 0.55, 1.6)
        merge(m, sub, Matrix.Translation((s * 2.55, 0, 0)))
        for i in range(6):
            m.box((s * (1.82 - 0.04 * i), 1.35, -0.3 - i * 0.27), (0.06, 1.3, 0.125), WOOD, tone(0.16))
        gear(m, (s * 1.55, 3.55, 0.4), 0.42, 11)
        m.rope(V(s * 1.55, 3.2, 0.4), V(s * 1.55, 2.0, 0.4))
        m.box((s * 1.55, 1.85, 0.4), (0.14, 0.2, 0.14), IRON, 1.2, bevel=0.03)
    masonry(m, -1.83, 1.83, 3.05, 3.9, 0, 0.6, 0.28, 0.55, slot=SAND)
    arch_ring(m, 0, 1.25, 0.34, 1.68, 0.14, 0.2, 17, SAND)
    gear(m, (0, 3.55, 0.42), 0.66, 16, 0.14, IRON)
    m.box((0, 3.97, 0), (1.85, 0.07, 0.36), SAND, 1.35)
    return m


def qd_observatory():
    """Behind the roofs: the star tower, the water-bearing arches and the glassworks chimneys."""
    m = Model()
    t = Model()
    t.lathe(V(0, 0, 0), [(1.75, 0), (1.5, 6.6), (1.72, 6.8), (1.72, 7.1)], CANVAS, 1.08, segs=12, smooth=False)
    for y in (2.2, 4.4):
        ring(t, (0, y, 0), 1.76 - 0.25 * y / 6.6, Matrix.Rotation(math.pi / 2, 3, 'X'), 0.07, BRASS, 24)
        qd_window(t, 0, y + 1.0, 1.66 - 0.25 * y / 6.6, 0.5, 1.0)
    dial(t, (0, 5.9, 1.56), 0.6)
    observatory(t, (0, 7.1, 0), 1.65, 0.5)
    merge(m, t, Matrix.Translation((-2.8, 0, 0)))
    for i in range(4):
        x = -0.4 + i * 1.7
        m.box((x - 0.55, 2.1, 0), (0.22, 2.1, 0.35), SAND, 1.05)
        arch_ring(m, x + 0.3, 3.3, 0.02, 0.62, 0.62, 0.25, 11, SAND)
    m.box((2.45, 4.35, 0), (3.2, 0.16, 0.42), SAND, 1.3)
    m.box((2.45, 4.54, 0), (3.2, 0.04, 0.24), ROOF, 1.3)
    flue(m, 3.2, -1.4, 0, 8.4, 0.4)
    flue(m, 4.7, -1.1, 0, 6.8, 0.32)
    return m


def qd_noria():
    """The water wheel: pots on its rim lifting from a trough, the spill running into a brass gauge."""
    m = Model()
    m.box((0, 0.18, 0), (0.95, 0.18, 0.5), SAND, 1.2, bevel=0.04)
    m.box((0, 0.37, 0), (0.8, 0.012, 0.36), ROOF, 1.35)
    c = V(0, 1.3, 0)
    for z in (-0.16, 0.16):
        ring(m, c + V(0, 0, z), 0.95, None, 0.045, WOOD, 24)
        for i in range(4):
            m.box(c + V(0, 0, z), (0.95, 0.03, 0.025), WOOD, 1.15, rot=Matrix.Rotation(i * math.pi / 4, 3, 'Z'))
    for i in range(10):
        a = i / 10 * math.tau
        at = c + V(math.cos(a), math.sin(a), 0) * 0.98
        m.tube(at + V(0, 0, -0.2), at + V(0, 0, 0.2), 0.1, 0.07, SAND, 0.95, segs=8)
    m.tube(c + V(0, 0, -0.5), c + V(0, 0, 0.5), 0.07, 0.07, IRON, segs=8)
    for z in (-0.44, 0.44):
        for s in (-1, 1):
            m.tube(V(s * 0.55, 0.3, z), V(0, 1.32, z), 0.055, 0.045, DARKWOOD, 1.4, segs=6)
    gear(m, (0, 1.3, 0.55), 0.3, 10, 0.08)
    tank(m, 1.35, 0, 0.1, 0.28, 0.65)
    return m


def qd_astrolabe():
    """The masters' instrument: brass rings on a stone drum."""
    m = Model()
    m.lathe(V(0, 0, 0), [(0.7, 0), (0.7, 0.16), (0.46, 0.2), (0.4, 1.0), (0.52, 1.1), (0.52, 1.18)], SAND, 1.3, segs=8, smooth=False)
    ring(m, (0, 0.62, 0), 0.45, Matrix.Rotation(math.pi / 2, 3, 'X'), 0.05)
    m.tube(V(0, 1.18, 0), V(0, 1.3, 0), 0.08, 0.08, BRASS, 1.2, segs=8)
    armillary(m, (0, 1.9, 0), 0.62)
    return m


def qd_paving():
    """Four metres of cut flags with brass survey lines set in them."""
    m = Model()
    for row in range(5):
        for col in range(3):
            x, z = -1.0 + col * 1.0, -1.6 + row * 0.8
            ashlar(m, (x, 0.012, z), (0.485, 0.022, 0.385), SAND, 1.12 * tone(0.12))
    for x in (-0.5, 0.5):
        m.box((x, 0.036, 0), (0.016, 0.003, 2.0), BRASS, 1.2)
    for s in (-1, 1):
        for i in range(5):
            ashlar(m, (s * 1.62, 0.035, -1.6 + i * 0.8), (0.12, 0.045, 0.39), CANVAS, 1.1 * tone(0.08))
    return m


# ---------------------------------------------------------------- the village and the green things

def qd_palm():
    m = Model()
    pts = [V(0.45 * (k / 9) ** 2, 4.0 * k / 9, 0) for k in range(10)]
    for k in range(9):
        r = 0.17 - 0.008 * k
        m.tube(pts[k], pts[k + 1], r * 1.16, r * 0.9, BARK, 1.3 * tone(0.25), segs=7)
    crown = pts[-1]
    for i in range(11):
        a = i / 11 * math.tau + rng.random() * 0.3
        out = V(math.cos(a), 0, math.sin(a))
        side = V(-math.sin(a), 0, math.cos(a))
        reach, rise = 1.5 + rng.random() * 0.6, 0.35 + (i % 3) * 0.28
        spine = [crown + out * reach * k / 7 + V(0, rise * 2.2 * k / 7 - (rise + 0.9) * (k / 7) ** 2 * 1.5, 0) for k in range(8)]
        for k in range(7):
            w0, w1 = 0.34 * math.sin(math.pi * (k + 0.5) / 8.5), 0.34 * math.sin(math.pi * (k + 1.5) / 8.5)
            for s in (-1, 1):
                q = [spine[k], spine[k] + side * s * w0 - V(0, w0 * 0.5, 0), spine[k + 1] + side * s * w1 * 0.25 + out * 0.08, spine[k + 1]]
                t = tone(0.25) * 1.2
                m.face(q, LEAF, t)
                m.face(q[::-1], LEAF, t * 0.75)
    for i in range(6):
        a = i / 6 * math.tau
        m.rock(crown + V(math.cos(a) * 0.16, -0.2, math.sin(a) * 0.16), 0.11, WOOD, 1.2, 1.3, seed=i)
    return m


def qd_cottage():
    """A tan stone house: flat roof, a canvas shade by the door and a roof tank."""
    m = Model()
    hw, hd = 2.2, 1.45
    cube(m, hw, hd, 0, 2.15, SAND, 1.12, 0.18)
    qd_door(m, 0.45, hd, 0.85, 1.65)
    qd_window(m, 1.55, 1.2, hd, 0.4, 0.65)
    for x in (-2.05, -0.55):
        m.tube(V(x, 0, hd + 0.95), V(x, 1.65, hd + 0.95), 0.045, 0.04, WOOD, segs=6)
    for i in range(6):
        a, b = -2.12 + i * 0.28, -2.12 + (i + 1) * 0.28
        q = [V(a, 1.65, hd + 1.0), V(b, 1.65, hd + 1.0), V(b, 1.95, hd), V(a, 1.95, hd)]
        m.face(q, CLOTH if i % 2 else CANVAS, 1.05)
        m.face(q[::-1], CLOTH, 0.65)
    jar(m, -1.6, hd + 0.4, 1.1)
    jar(m, -1.15, hd + 0.5, 0.8)
    tank(m, -1.1, 2.15, -0.4, 0.45, 0.6)
    m.tube(V(-1.55, 2.5, -0.4), V(-2.28, 2.3, 0.2), 0.04, 0.04, IRON, segs=6)
    m.tube(V(-2.28, 2.3, 0.2), V(-2.28, 0.2, 0.2), 0.04, 0.04, IRON, segs=6)
    return m


def qd_cottage_lit():
    m = Model()
    glow_quad(m, 1.55, 1.14, 1.49, 0.34, 0.52)
    return m


def qd_lyceum():
    """The village college: a colonnade, a sundial on the front and a small observatory above."""
    m = Model()
    hw, hd = 3.5, 1.75
    sub = Model()
    cube(sub, hw, 1.2, 0, 2.45, parapet=0.0)
    merge(m, sub, Matrix.Translation((0, 0, -0.55)))
    qd_door(m, 0, 0.65, 1.0, 1.7)
    for x in (-2.4, 2.4):
        qd_window(m, x, 1.15, 0.65, 0.6, 1.1)
    for x in (-3.3, -1.98, -0.66, 0.66, 1.98, 3.3):
        column(m, x, hd - 0.12, 2.42, 0.12)
    cube(m, hw, hd, 2.42, 2.95, parapet=0.18)
    band(m, -hw, hw, 2.68, hd + 0.03, 0.14)
    observatory(m, (-1.2, 2.95, -0.2), 0.95, 0.35)
    c = V(1.9, 3.5, hd - 0.2)
    m.box((c.x, 3.3, c.z - 0.06), (0.5, 0.35, 0.05), CANVAS, 1.15)
    m.face([V(c.x + math.cos(math.pi + i / 12 * math.pi) * 0.42, 3.55 + math.sin(math.pi + i / 12 * math.pi) * 0.42, c.z) for i in range(13)], BRASS, 1.15)
    m.tube(V(c.x, 3.55, c.z), V(c.x + 0.12, 3.25, c.z + 0.3), 0.025, 0.012, IRON, segs=4)
    for s in (-1, 1):
        m.box((s * 1.6, 0.2, hd - 0.7), (0.65, 0.2, 0.3), SAND, 1.2)
        m.box((s * 1.6, 0.42, hd - 0.7), (0.65, 0.03, 0.3), CLOTH, 1.0)
    return m


def qd_lyceum_lit():
    m = Model()
    glow_quad(m, 0, 0.8, 0.675, 0.7, 1.3)
    for x in (-2.4, 2.4):
        glow_quad(m, x, 1.08, 0.675, 0.52, 0.9)
    return m


def qd_store():
    """An open store: stone piers, a canvas roof, jars, sacks and a spare cog."""
    m = Model()
    for x in (-2.4, 0, 2.4):
        column(m, x, 1.2, 2.1, 0.14)
    masonry(m, -2.5, 2.5, 0, 2.1, -1.3, 0.24, 0.24, 0.5, slot=SAND)
    for s in (-1, 1):
        sub = Model()
        masonry(sub, -1.3, 1.3, 0, 2.1, 0, 0.24, 0.24, 0.5, slot=SAND)
        merge(m, sub, Matrix.Translation((s * 2.4, 0, 0)) @ Matrix.Rotation(math.pi / 2, 4, 'Y'))
    for i in range(14):
        a, b = -2.7 + i * 5.4 / 14, -2.7 + (i + 1) * 5.4 / 14
        q = [V(a, 2.14, 1.8), V(b, 2.14, 1.8), V(b, 2.45, -1.55), V(a, 2.45, -1.55)]
        m.face(q, CLOTH if i % 2 else CANVAS, 1.05)
        m.face(q[::-1], CLOTH, 0.65)
    for x in (-2.7, 0, 2.7):
        m.tube(V(x, 2.2, 1.7), V(x, 2.46, -1.5), 0.05, 0.05, WOOD, segs=6)
    for x, z, s in ((-1.8, -0.6, 1.5), (-1.2, -0.3, 1.2), (-0.6, -0.8, 1.35), (1.9, -0.7, 1.4)):
        jar(m, x, z, s)
    cm.sack(m, (0.6, 0, -0.4), 0.6, 0.26)
    cm.sack(m, (1.05, 0, -0.1), 0.5, 0.22)
    gear(m, (1.1, 1.2, -1.1), 0.5, 12, 0.1, IRON)
    return m


def qd_dyes():
    """A dyer's frame of hung cloths over his vats."""
    m = Model()
    for x in (-1.8, 0, 1.8):
        m.tube(V(x, 0, 0), V(x, 1.9, 0), 0.05, 0.04, WOOD, segs=6)
    m.tube(V(-1.95, 1.85, 0), V(1.95, 1.85, 0), 0.035, 0.035, WOOD, segs=6)
    for i, (x, slot, t, h) in enumerate(((-1.35, CLOTH, 1.1, 1.3), (-0.55, SACK, 1.35, 1.0), (0.5, RED, 1.15, 1.4), (1.3, ROOF, 1.2, 1.15))):
        n = 5
        for k in range(n):
            a, b = x - 0.35 + k * 0.7 / n, x - 0.35 + (k + 1) * 0.7 / n
            za, zb = 0.06 * math.sin(k * 1.9 + i), 0.06 * math.sin((k + 1) * 1.9 + i)
            q = [V(a, 1.85 - h, za), V(b, 1.85 - h, zb), V(b, 1.85, 0), V(a, 1.85, 0)]
            m.face(q, slot, t * (1.0 if k % 2 else 0.9))
            m.face(q[::-1], slot, t * 0.75)
    for x, slot in ((-1.0, CLOTH), (0.9, RED)):
        m.lathe(V(x, 0, 0.7), [(0.32, 0), (0.36, 0.34), (0.3, 0.34)], SAND, 0.9, segs=10, smooth=False)
        m.lathe(V(x, 0, 0.7), [(0.3, 0.3), (0.0, 0.3)], slot, 0.9, segs=10, smooth=False)
    return m


MODELS.update({
    "qd_house": (qd_house, True), "qd_house_lit": (qd_house_lit, False), "qd_inn": (qd_inn, True), "qd_inn_lit": (qd_inn_lit, False),
    "qd_arsenal": (qd_arsenal, True), "qd_arsenal_lit": (qd_arsenal_lit, False), "qd_collegium": (qd_collegium, True), "qd_collegium_lit": (qd_collegium_lit, False),
    "qd_wall": (qd_wall, True), "qd_tower": (qd_tower, True), "qd_gate": (qd_gate, True), "qd_observatory": (qd_observatory, True),
    "qd_noria": (qd_noria, True), "qd_astrolabe": (qd_astrolabe, True), "qd_paving": (qd_paving, True), "qd_palm": (qd_palm, False),
    "qd_cottage": (qd_cottage, True), "qd_cottage_lit": (qd_cottage_lit, False), "qd_lyceum": (qd_lyceum, True), "qd_lyceum_lit": (qd_lyceum_lit, False),
    "qd_store": (qd_store, True), "qd_dyes": (qd_dyes, False),
})

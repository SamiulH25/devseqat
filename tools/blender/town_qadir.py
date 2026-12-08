"""The Qadir settlement models: white lime and tan sandstone, flat roofs with stepped merlons, horseshoe arches, tiled domes,
beam ends, wooden lattices, palms. Run by town_models.py after the others, whose helpers it uses. CANVAS is the lime wash;
ROOF is the turquoise tile."""

SAND = ENDGRAIN  # tan sandstone and mud brick
TURN = 0.5       # how far a horseshoe turns back in below its spring, radians


def shoe(x, y, z, r, n=14):
    """The head of a horseshoe arch, right to left."""
    return [V(x + r * math.cos(a), y + r * math.sin(a), z) for a in (-TURN + i / n * (math.pi + 2 * TURN) for i in range(n + 1))]


def shoe_ring(m, x, y, z, r, d=0.12, w=0.11, n=13, bands=True):
    """Voussoirs round a horseshoe, banded red and pale."""
    for i in range(n):
        a = -TURN + (i + 0.5) / n * (math.pi + 2 * TURN)
        red = bands and i % 2
        m.box((x + (r + w / 2) * math.cos(a), y + (r + w / 2) * math.sin(a), z), (w / 2, (r + w / 2) * (math.pi + 2 * TURN) / n / 2, d / 2),
              RED if red else SAND, (0.85 if red else 1.3) * tone(0.08), rot=Matrix.Rotation(a, 3, 'Z'))


def shoe_door(m, x, z, w, h, ring=True, y0=0.0, leaf=True):
    """A horseshoe doorway: its front at z, `w` the head's width, `h` to the crown, standing on y0."""
    r = w / 2
    spring = y0 + h - r
    jamb = r * math.cos(TURN)
    low = spring - r * math.sin(TURN)
    pts = [V(x - jamb, y0, z + 0.01), V(x + jamb, y0, z + 0.01)] + shoe(x, spring, z + 0.01, r)
    m.face(pts, LINING if leaf else CANVAS, 1.0 if leaf else 0.55)
    if leaf:
        for i in range(6):
            a = x - jamb + (i + 0.5) * jamb / 3
            top = spring + math.sqrt(max(0, r * r - (a - x) ** 2))
            m.box((a, (y0 + top) / 2, z + 0.025), (jamb / 6 - 0.008, (top - y0) / 2 - 0.02, 0.015), DARKWOOD, 1.4 * tone(0.15))
        for k in range(3):
            for a in (-0.5, 0, 0.5):
                m.rock((x + a * jamb, y0 + 0.35 + k * (spring - y0 - 0.3) / 2, z + 0.05), 0.03, SACK, 1.3, 1.0, seed=k)
    if ring:
        shoe_ring(m, x, spring, z + 0.05, r)
        for s in (-1, 1):
            m.box((x + s * (jamb + 0.07), (y0 + low) / 2, z + 0.05), (0.07, (low - y0) / 2, 0.07), SAND, 1.3)
            m.box((x + s * (jamb + 0.09), low, z + 0.06), (0.11, 0.045, 0.09), SAND, 1.4)


def lattice(m, x, y, z, w=0.5, h=0.62):
    """A wooden screen of crossed laths in a frame, under a little hood."""
    m.face([V(x - w / 2, y - h / 2, z + 0.005), V(x + w / 2, y - h / 2, z + 0.005), V(x + w / 2, y + h / 2, z + 0.005), V(x - w / 2, y + h / 2, z + 0.005)], LINING, 1.2)
    n = 5
    for i in range(1, n):
        m.box((x - w / 2 + i * w / n, y, z + 0.02), (0.012, h / 2, 0.012), WOOD, 1.2)
        m.box((x, y - h / 2 + i * h / n, z + 0.025), (w / 2, 0.012, 0.012), WOOD, 1.1)
    for s in (-1, 1):
        m.box((x + s * (w / 2 + 0.03), y, z + 0.03), (0.035, h / 2 + 0.06, 0.04), DARKWOOD, 1.3)
        m.box((x, y + s * (h / 2 + 0.03), z + 0.03), (w / 2 + 0.06, 0.035, 0.04), DARKWOOD, 1.3)
    m.box((x, y + h / 2 + 0.14, z + 0.12), (w / 2 + 0.14, 0.04, 0.16), ROOF, 1.0)


def tile_band(m, x0, x1, y, z, h=0.22):
    """A course of coloured tile: turquoise with pale diamonds between two lips."""
    m.box(((x0 + x1) / 2, y, z), ((x1 - x0) / 2, h / 2, 0.03), ROOF, 1.0)
    for s in (-1, 1):
        m.box(((x0 + x1) / 2, y + s * (h / 2 + 0.02), z + 0.01), ((x1 - x0) / 2, 0.025, 0.04), SAND, 1.35)
    n = max(1, int((x1 - x0) / (h * 1.1)))
    for i in range(n):
        x = x0 + (i + 0.5) * (x1 - x0) / n
        m.face([V(x - h * 0.34, y, z + 0.032), V(x, y - h * 0.4, z + 0.032), V(x + h * 0.34, y, z + 0.032), V(x, y + h * 0.4, z + 0.032)], CANVAS, 1.15)


def stepped(m, x, y, z, w=0.42, d=0.22, slot=CANVAS):
    """A stepped merlon standing on y."""
    for i, k in enumerate((1.0, 0.66, 0.32)):
        m.box((x, y + 0.09 + i * 0.17, z), (w / 2 * k, 0.087, d / 2), slot, 1.1 * tone(0.08))


def crenels(m, hw, hd, y, step=0.66, slot=CANVAS):
    for yaw, half, depth in ((0, hw, hd), (math.pi, hw, hd), (math.pi / 2, hd, hw), (-math.pi / 2, hd, hw)):
        sub = Model()
        n = max(2, int(half * 2 / step))
        for i in range(n):
            stepped(sub, -half + (i + 0.5) * half * 2 / n, 0, 0, half * 2 / n * 0.7, slot=slot)
        merge(m, sub, Matrix.Rotation(yaw, 4, 'Y') @ Matrix.Translation((0, y, depth - 0.08)))


def cube(m, hw, hd, y0, y1, slot=CANVAS, t=1.08, parapet=0.28):
    """A flat-roofed block: four rendered faces, a roof floor and a low parapet."""
    for yaw, half, depth in ((0, hw, hd), (math.pi, hw, hd), (math.pi / 2, hd, hw), (-math.pi / 2, hd, hw)):
        sub = Model()
        sub.face([V(-half, y0, 0), V(half, y0, 0), V(half, y1, 0), V(-half, y1, 0)], slot, t)
        sub.box((0, y1 + parapet / 2, -0.09), (half, parapet / 2, 0.09), slot, t * 1.02)
        sub.box((0, y1 + parapet + 0.025, -0.08), (half + 0.04, 0.035, 0.13), SAND, 1.3)
        sub.box((0, y0 + 0.14, 0.015), (half + 0.02, 0.14, 0.03), SAND, 1.05)
        merge(m, sub, Matrix.Rotation(yaw, 4, 'Y') @ Matrix.Translation((0, 0, depth)))
    m.face([V(-hw, y1, hd), V(hw, y1, hd), V(hw, y1, -hd), V(-hw, y1, -hd)], SAND, 0.9)


def beam_ends(m, x0, x1, y, z, n):
    for i in range(n):
        x = x0 + (i + 0.5) * (x1 - x0) / n
        m.tube(V(x, y, z - 0.05), V(x, y, z + 0.3), 0.055, 0.045, DARKWOOD, 1.5, segs=6)


def dome(m, c, r, h=None, drum=0.5, slot=ROOF, segs=14):
    """A pointed dome on its drum, ribbed, with a gilt finial."""
    c = Vector(c)
    h = h or r * 1.15
    m.lathe(c, [(r * 1.02, 0), (r * 1.02, drum)], CANVAS, 1.05, segs=segs, smooth=False)
    m.lathe(c + V(0, drum, 0), [(r * 1.12, -0.04), (r * 1.12, 0.07)], SAND, 1.35, segs=segs, smooth=False)
    prof = [(1.0, 0.06), (1.07, 0.24), (1.02, 0.44), (0.86, 0.65), (0.6, 0.83), (0.28, 0.96), (0.03, 1.1)]
    m.lathe(c + V(0, drum, 0), [(r * a, h * b) for a, b in prof], slot, 1.05, segs=segs, smooth=False)
    for i in range(segs):
        a = i / segs * math.tau
        sweep(m, [c + V(math.cos(a) * r * k * 1.015, drum + h * y, math.sin(a) * r * k * 1.015) for k, y in prof], 0.022, 0.022, SAND, 1.2)
    top = c + V(0, drum + h * 1.08, 0)
    m.tube(top, top + V(0, 0.6, 0), 0.03, 0.012, SACK, 1.3, segs=6)
    for y, s in ((0.14, 0.11), (0.32, 0.08), (0.46, 0.055)):
        m.rock(top + V(0, y, 0), s, SACK, 1.4, 1.0, seed=1)


def awning(m, x, y, z, w, d, drop=0.4, slot=CLOTH):
    """A striped cloth out from a wall on two poles; its inner edge at height y."""
    n = max(2, int(w / 0.28))
    for i in range(n):
        a, b = x - w / 2 + i * w / n, x - w / 2 + (i + 1) * w / n
        s, t = (slot, 1.05) if i % 2 == 0 else (CANVAS, 1.1)
        q = [V(a, y - drop, z + d), V(b, y - drop, z + d), V(b, y, z), V(a, y, z)]
        m.face(q, s, t)
        m.face(q[::-1], s, t * 0.7)
        m.face([V(a, y - drop - 0.16, z + d), V((a + b) / 2, y - drop - 0.22, z + d), V(b, y - drop - 0.16, z + d), V(b, y - drop, z + d), V(a, y - drop, z + d)], s, t * 0.9)
    for s in (-1, 1):
        m.tube(V(x + s * (w / 2 - 0.05), 0, z + d - 0.04), V(x + s * (w / 2 - 0.05), y - drop, z + d - 0.04), 0.035, 0.03, WOOD, segs=6)


def rug(m, x, y, z, w=0.55, h=1.2):
    """A carpet hung from a pole: field, border and three medallions."""
    m.tube(V(x - w / 2 - 0.08, y, z + 0.05), V(x + w / 2 + 0.08, y, z + 0.05), 0.025, 0.025, WOOD, segs=6)
    m.box((x, y - h / 2, z + 0.06), (w / 2, h / 2, 0.012), RED, 1.1)
    m.box((x, y - h / 2, z + 0.075), (w / 2 - 0.08, h / 2 - 0.1, 0.004), CLOTH, 1.0)
    for k in range(3):
        cy = y - h * (0.25 + 0.25 * k)
        m.face([V(x - w * 0.2, cy, z + 0.082), V(x, cy - h * 0.08, z + 0.082), V(x + w * 0.2, cy, z + 0.082), V(x, cy + h * 0.08, z + 0.082)], SACK, 1.3)
    for i in range(8):
        m.box((x - w / 2 + (i + 0.5) * w / 8, y - h - 0.06, z + 0.06), (0.012, 0.06, 0.008), SACK, 1.2)


def arcade_shoe(m, x0, x1, z, bays, h):
    """Horseshoe arches on slim columns with a wall over them to height h."""
    w = (x1 - x0) / bays
    r = w / 2 - 0.16
    spring = h - r - 0.3
    low = spring - r * math.sin(TURN)
    for i in range(bays + 1):
        m.lathe(V(x0 + i * w, 0, z), [(0.14, 0), (0.14, 0.12), (0.07, 0.18), (0.065, low - 0.14), (0.15, low - 0.02), (0.15, low)], SAND, 1.4, segs=10, smooth=False)
    for i in range(bays):
        cx = x0 + (i + 0.5) * w
        arc = shoe(cx, spring, z + 0.07, r, 16)
        pts = [V(cx + w / 2, low, z + 0.07)] + arc + [V(cx - w / 2, low, z + 0.07)]
        for p, q in zip(pts, pts[1:]):
            m.face([q, p, V(p.x, h, p.z), V(q.x, h, q.z)], CANVAS, 1.08)
        shoe_ring(m, cx, spring, z + 0.1, r, 0.09, 0.11)
    m.box(((x0 + x1) / 2, h + 0.05, z), ((x1 - x0) / 2 + 0.1, 0.07, 0.16), SAND, 1.35)


def jar(m, x, z, s=1.0, slot=SAND):
    m.lathe(V(x, 0, z), [(0.08 * s, 0), (0.2 * s, 0.2 * s), (0.18 * s, 0.4 * s), (0.07 * s, 0.52 * s), (0.1 * s, 0.6 * s)], slot, 0.95, segs=10)


def ashlar_walls(m, hw, hd, y0, y1, gaps=()):
    walls(m, hw, hd, y0, y1, gaps, SAND)


# ---------------------------------------------------------------- town and castle

def qd_house():
    """A white house: a flat roof behind a parapet, a horseshoe door, lattices, beam ends and a roof room."""
    m = Model()
    hw, hd = 1.65, 1.8
    cube(m, hw, hd, 0, 2.9)
    shoe_door(m, -0.6, hd, 0.95, 1.8)
    lattice(m, 0.8, 1.15, hd, 0.5, 0.55)
    lattice(m, -0.7, 2.35, hd, 0.44, 0.5)
    lattice(m, 0.75, 2.3, hd, 0.7, 0.6)
    beam_ends(m, -hw, hw, 2.72, hd, 6)
    sub = Model()
    cube(sub, 0.75, 0.75, 2.9, 3.85, parapet=0.18)
    lattice(sub, 0, 3.4, 0.75, 0.34, 0.4)
    merge(m, sub, Matrix.Translation((-0.6, 0, -0.7)))
    dome(m, (0.85, 2.9, -0.7), 0.55, drum=0.35)
    jar(m, 1.35, hd + 0.3, 0.9)
    return m


def qd_house_lit():
    m = Model()
    glow_quad(m, 0.8, 1.15, 1.84, 0.46, 0.5)
    glow_quad(m, -0.7, 2.35, 1.84, 0.4, 0.46)
    glow_quad(m, 0.75, 2.3, 1.84, 0.66, 0.56)
    return m


def qd_caravanserai():
    """The caravanserai: a long white front, a tall tiled portal in the middle, rows of lattices, awnings and carpets."""
    m = Model()
    hw, hd = 4.3, 2.0
    cube(m, hw, hd, 0, 3.0)
    sub = Model()
    cube(sub, 1.25, 0.2, 0, 3.9, parapet=0.2)
    shoe_door(sub, 0, 0.2, 1.7, 2.75)
    tile_band(sub, -1.15, 1.15, 3.35, 0.22, 0.34)
    for x in (-0.84, 0, 0.84):
        stepped(sub, x, 4.1, 0.05, 0.5)
    merge(m, sub, Matrix.Translation((0, 0, hd)))
    for x in (-3.4, -2.2, 2.2, 3.4):
        lattice(m, x, 2.2, hd, 0.5, 0.62)
    for s in (-1, 1):
        awning(m, s * 2.8, 1.75, hd, 2.5, 0.9)
        shoe_door(m, s * 2.8, hd, 1.1, 1.45, leaf=True)
        tile_band(m, min(s * 1.3, s * 4.3), max(s * 1.3, s * 4.3), 2.82, hd + 0.03)
        for x in (1.75, 2.75, 3.75):
            stepped(m, s * x, 3.3, hd - 0.1, 0.5)
    rug(m, -1.45, 2.4, hd + 0.4, 0.5, 1.25)
    dome(m, (-2.7, 3.0, -0.6), 0.9)
    jar(m, 3.9, hd + 0.45, 1.2)
    jar(m, 3.45, hd + 0.6, 0.9)
    jar(m, -4.0, hd + 0.45, 1.3)
    cm.barrel(m, (1.55, 0, hd + 0.5), 0.6, 0.22)
    return m


def qd_caravanserai_lit():
    m = Model()
    for x in (-3.4, -2.2, 2.2, 3.4):
        glow_quad(m, x, 2.2, 2.045, 0.46, 0.58)
    glow_quad(m, 0, 1.0, 2.43, 0.9, 1.6)
    return m


def qd_ribat():
    """The ribat: tan stone, a round bastion at each front corner, stepped merlons and a horseshoe gate."""
    m = Model()
    hw, hd = 2.2, 1.4
    ashlar_walls(m, hw, hd, 0, 3.0, gaps=[(-0.75, 0.75, 0, 2.05)])
    shoe_door(m, 0, hd + 0.1, 1.45, 2.15)
    crenels(m, hw + 0.1, hd + 0.1, 3.0, 0.7, SAND)
    tile_band(m, -1.5, 1.5, 2.55, hd + 0.13)
    for s in (-1, 1):
        c = (s * 2.25, 0, 1.25)
        m.lathe(V(*c), [(0.85, 0), (0.7, 3.6), (0.82, 3.72), (0.82, 3.9)], SAND, 1.1, segs=12, smooth=False)
        for y in (0.9, 1.8, 2.7):
            for k in range(5):
                a = math.pi / 2 + (k - 2) * 0.42 + s * 0.2
                r = 0.85 - 0.15 * y / 3.6
                m.tube(V(c[0] + math.cos(a) * r, y, c[2] + math.sin(a) * r), V(c[0] + math.cos(a) * (r + 0.28), y, c[2] + math.sin(a) * (r + 0.28)), 0.045, 0.035, DARKWOOD, 1.5, segs=5)
        for k in range(8):
            a = k / 8 * math.tau
            sub = Model()
            stepped(sub, 0, 0, 0, 0.42, 0.18, SAND)
            merge(m, sub, Matrix.Translation((c[0] + math.cos(a) * 0.68, 3.9, c[2] + math.sin(a) * 0.68)) @ Matrix.Rotation(math.pi / 2 - a, 4, 'Y'))
        rug(m, s * 1.12, 2.25, hd + 0.14, 0.4, 1.1)
        for i in range(3):
            cm.spear(m, (s * (1.0 + 0.14 * i), 0.02, hd + 0.85), (s * (1.05 + 0.14 * i), 2.1 + 0.08 * i, hd + 0.5), tone(0.2))
    return m


def qd_ribat_lit():
    m = Model()
    glow_quad(m, 0, 0.85, 1.53, 0.9, 1.5)
    return m


def qd_kasbah():
    """The citadel: a battered sandstone base, white halls with tiled bands, a great portal, two towers and the dome."""
    m = Model()
    hw, hd, base = 4.0, 2.3, 0.9
    m.box((0, base / 2, 0), (hw + 0.2, base / 2, hd + 0.05), SAND, 0.85)
    masonry(m, -hw - 0.2, hw + 0.2, 0, base, hd + 0.05, 0.2, 0.3, 0.7, slot=SAND)
    b = Model()
    cube(b, hw - 0.7, hd, 0, 3.4)
    crenels(b, hw - 0.7, hd, 3.68, 0.62)
    portal = Model()
    cube(portal, 1.5, 0.25, 0, 4.4, parapet=0.2)
    shoe_door(portal, 0, 0.25, 2.1, 3.15)
    tile_band(portal, -1.4, 1.4, 3.75, 0.27, 0.42)
    for x in (-1.08, -0.36, 0.36, 1.08):
        stepped(portal, x, 4.6, 0.08, 0.45)
    merge(b, portal, Matrix.Translation((0, 0, hd + 0.05)))
    for x in (-2.7, -2.0, 2.0, 2.7):
        shoe_door(b, x, hd, 0.5, 1.35, y0=0.6, leaf=True)
        lattice(b, x, 2.65, hd, 0.4, 0.55)
    for s in (-1, 1):
        tile_band(b, min(s * 1.55, s * 3.25), max(s * 1.55, s * 3.25), 3.2, hd + 0.03, 0.2)
        tower = Model()
        cube(tower, 0.85, 0.85, -base, 5.2, SAND, 1.12, 0.2)
        crenels(tower, 0.85, 0.85, 5.4, 0.55, SAND)
        beam_ends(tower, -0.8, 0.8, 3.9, 0.85, 4)
        tile_band(tower, -0.85, 0.85, 4.65, 0.87, 0.28)
        lattice(tower, 0, 2.7, 0.85, 0.4, 0.6)
        rug(tower, 0, 2.0, 0.86, 0.55, 1.5)
        merge(b, tower, Matrix.Translation((s * 3.9, 0, 1.4)))
    dome(b, (0, 3.4, -0.5), 1.8, 2.1, 1.3, segs=16)
    for s in (-1, 1):
        dome(b, (s * 2.4, 3.4, -0.9), 0.75, drum=0.45)
    merge(m, b, Matrix.Translation((0, base, 0)))
    for i in range(5):
        y = base - (i + 1) * base / 5
        m.box((0, y / 2 + 0.05, hd + 0.55 + i * 0.32), (1.4 + i * 0.14, y / 2 + 0.05, 0.18), SAND, 1.3 * tone(0.08))
    return m


def qd_kasbah_lit():
    m = Model()
    for x in (-2.7, -2.0, 2.0, 2.7):
        glow_quad(m, x, 3.55, 2.345, 0.36, 0.5)
    for x in (-3.9, 3.9):
        glow_quad(m, x, 3.6, 2.295, 0.36, 0.55)
    glow_quad(m, 0, 2.1, 2.63, 1.2, 2.0)
    return m


def qd_wall():
    m = Model()
    masonry(m, -2.0, 2.0, 0, 2.7, 0, 0.5, 0.3, 0.6, slot=SAND)
    m.box((0, 2.75, 0), (2.0, 0.06, 0.33), SAND, 1.3)
    for x in (-1.5, -0.5, 0.5, 1.5):
        stepped(m, x, 2.8, 0.1, 0.62, 0.24, SAND)
    for x in (-1.0, 0.0, 1.0):
        m.tube(V(x, 2.2, 0.2), V(x, 2.2, 0.55), 0.055, 0.045, DARKWOOD, 1.5, segs=6)
    return m


def qd_tower():
    """A square wall tower, a man on its roof at five metres under a cloth shade."""
    m = Model()
    cube(m, 1.2, 1.2, 0, 4.9, SAND, 1.08, 0.15)
    crenels(m, 1.22, 1.22, 5.0, 0.7, SAND)
    for y in (1.6, 2.9, 4.2):
        beam_ends(m, -1.1, 1.1, y, 1.2, 4)
    lattice(m, 0, 3.55, 1.2, 0.4, 0.55)
    for sx in (-1, 1):
        for sz in (-1, 1):
            m.tube(V(sx * 0.95, 5.0, sz * 0.95), V(sx * 0.95, 7.0, sz * 0.95), 0.06, 0.05, DARKWOOD, 1.4, segs=6)
    top = V(0, 7.75, 0)
    q = [V(-1.25, 6.95, 1.25), V(1.25, 6.95, 1.25), V(1.25, 6.95, -1.25), V(-1.25, 6.95, -1.25)]
    for i in range(4):
        m.face([q[i], q[(i + 1) % 4], top], CLOTH if i % 2 == 0 else CANVAS, 1.05)
        m.face([q[(i + 1) % 4], q[i], top], CLOTH, 0.6)
    m.rock(top + V(0, 0.08, 0), 0.1, SACK, 1.4, 1.0, seed=2)
    return m


def qd_gate():
    m = Model()
    for s in (-1, 1):
        sub = Model()
        cube(sub, 0.72, 0.72, 0, 4.3, SAND, 1.1, 0.15)
        crenels(sub, 0.74, 0.74, 4.4, 0.55, SAND)
        tile_band(sub, -0.72, 0.72, 3.7, 0.74, 0.26)
        rug(sub, 0, 3.0, 0.74, 0.5, 1.5)
        merge(m, sub, Matrix.Translation((s * 2.55, 0, 0)))
        for i in range(6):
            m.box((s * (1.82 - 0.04 * i), 1.35, -0.3 - i * 0.27), (0.06, 1.3, 0.125), WOOD, tone(0.16))
    masonry(m, -1.83, 1.83, 3.05, 3.9, 0, 0.6, 0.28, 0.55, slot=SAND)
    shoe_ring(m, 0, 1.85, 0.34, 1.68, 0.14, 0.24, 21)
    tile_band(m, -1.8, 1.8, 3.97, 0.28, 0.2)
    for x in (-1.35, -0.45, 0.45, 1.35):
        stepped(m, x, 4.1, 0.1, 0.55, 0.26, SAND)
    return m


def qd_observatory():
    """The great observatory: its star-tower, the hall's dome and a slender minaret."""
    m = Model()
    t = Model()
    t.lathe(V(0, 0, 0), [(1.4, 0), (1.15, 7.6), (1.4, 7.85), (1.4, 8.2)], SAND, 1.1, segs=8, smooth=False)
    for y in (2.4, 4.6, 6.6):
        r = 1.4 - 0.25 * y / 7.6
        t.lathe(V(0, y, 0), [(r + 0.05, 0), (r + 0.04, 0.3)], ROOF, 1.0, segs=8, smooth=False)
    dome(t, (0, 8.2, 0), 1.05, 1.2, 0.5, segs=10)
    for k, rot in enumerate((Matrix.Identity(3), Matrix.Rotation(math.pi / 2, 3, 'X'), Matrix.Rotation(1.0, 3, 'Z'))):
        sweep(t, [V(0, 11.35, 0) + rot @ V(math.cos(i / 16 * math.tau) * 0.55, math.sin(i / 16 * math.tau) * 0.55, 0) for i in range(17)], 0.035, 0.035, SACK, 1.3)
    merge(m, t, Matrix.Translation((-2.6, 0, 0)))
    hall = Model()
    cube(hall, 2.2, 1.6, 0, 3.8)
    shoe_door(hall, 0, 1.6, 1.8, 2.8)
    tile_band(hall, -2.2, 2.2, 3.35, 1.62, 0.36)
    crenels(hall, 2.2, 1.6, 4.08, 0.7)
    dome(hall, (0, 3.8, 0), 1.6, 1.9, 1.0, segs=16)
    merge(m, hall, Matrix.Translation((0.9, 0, 0)))
    m.lathe(V(4.2, 0, 0), [(0.5, 0), (0.38, 7.0), (0.62, 7.3), (0.62, 7.5), (0.3, 7.55), (0.28, 8.7)], CANVAS, 1.08, segs=10, smooth=False)
    for y in (2.8, 5.0):
        m.lathe(V(4.2, y, 0), [(0.49, 0), (0.48, 0.26)], ROOF, 1.0, segs=10, smooth=False)
    dome(m, (4.2, 8.7, 0), 0.34, 0.5, 0.1, segs=8)
    return m


def qd_pool():
    """A tiled basin with a low jet: the public water."""
    m = Model()
    m.lathe(V(0, 0, 0), [(1.0, 0), (1.0, 0.42), (1.06, 0.5), (0.82, 0.5), (0.8, 0.3)], SAND, 1.35, segs=8, smooth=False)
    m.lathe(V(0, 0, 0), [(1.012, 0.1), (1.012, 0.36)], ROOF, 1.1, segs=8, smooth=False)
    m.lathe(V(0, 0, 0), [(0.81, 0.42), (0.0, 0.42)], ROOF, 1.25, segs=8, smooth=False)
    m.lathe(V(0, 0.4, 0), [(0.12, 0), (0.07, 0.35), (0.26, 0.5), (0.27, 0.56), (0.06, 0.56), (0.05, 0.72)], SAND, 1.4, segs=8, smooth=False)
    for i in range(6):
        a = i * math.tau / 6
        pts = [V(math.cos(a) * 0.5 * k / 5, 1.12 + 0.3 * k / 5 - 0.95 * (k / 5) ** 2, math.sin(a) * 0.5 * k / 5) for k in range(6)]
        sweep(m, pts, 0.014, 0.014, STEEL)
    jar(m, 1.25, 0.3, 0.9)
    return m


def qd_astrolabe():
    """The masters' instrument: brass rings on a stone drum."""
    m = Model()
    m.lathe(V(0, 0, 0), [(0.7, 0), (0.7, 0.16), (0.46, 0.2), (0.4, 1.0), (0.52, 1.1), (0.52, 1.18)], SAND, 1.3, segs=8, smooth=False)
    m.lathe(V(0, 0, 0), [(0.44, 0.5), (0.43, 0.7)], ROOF, 1.1, segs=8, smooth=False)
    c = V(0, 1.85, 0)
    for r, rot in ((0.62, Matrix.Identity(3)), (0.56, Matrix.Rotation(math.pi / 2, 3, 'Y')), (0.5, Matrix.Rotation(math.pi / 2 - 0.4, 3, 'X'))):
        sweep(m, [c + rot @ V(math.cos(i / 20 * math.tau) * r, math.sin(i / 20 * math.tau) * r, 0) for i in range(21)], 0.03, 0.03, SACK, 1.25)
    m.tube(c + V(-0.5, -0.5, 0), c + V(0.5, 0.5, 0), 0.02, 0.02, IRON, segs=5)
    m.rock(c, 0.14, ROOF, 1.2, 1.0, seed=3)
    m.tube(V(0, 1.18, 0), V(0, 1.25, 0), 0.08, 0.08, SACK, 1.2, segs=8)
    return m


def qd_paving():
    """Four metres of pale flags set with turquoise stars between kerbs."""
    m = Model()
    for row in range(7):
        for col in range(5):
            x, z = -1.2 + col * 0.6, -1.714 + row * 0.571
            ashlar(m, (x, 0.012, z), (0.286, 0.022, 0.272), SAND, 1.12 * tone(0.12))
    for row in range(6):
        for col in range(4):
            x, z = -0.9 + col * 0.6, -1.43 + row * 0.571
            if (row + col) % 2 == 0:
                for a in (0, math.pi / 4):
                    ashlar(m, (x, 0.016, z), (0.07, 0.022, 0.07), ROOF, 0.95, rot=Matrix.Rotation(a, 3, 'Y'))
    for s in (-1, 1):
        for i in range(5):
            ashlar(m, (s * 1.62, 0.035, -1.6 + i * 0.8), (0.12, 0.045, 0.39), SAND, 1.4 * tone(0.08))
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


def qd_mudhouse():
    """A mud-brick house: tan walls, a flat roof with beam ends, and a palm-leaf shade by the door."""
    m = Model()
    hw, hd = 2.2, 1.45
    cube(m, hw, hd, 0, 2.15, SAND, 1.12, 0.22)
    shoe_door(m, 0.45, hd, 0.9, 1.65, ring=False)
    lattice(m, 1.55, 1.2, hd, 0.4, 0.44)
    beam_ends(m, -hw, hw, 1.97, hd, 8)
    for x in (-2.05, -0.55):
        m.tube(V(x, 0, hd + 0.95), V(x, 1.7, hd + 0.95), 0.05, 0.04, BARK, 1.4, segs=6)
    for z in (hd, hd + 0.95):
        m.tube(V(-2.15, 1.72 + (hd + 0.95 - z) * 0.15, z), V(-0.45, 1.72 + (hd + 0.95 - z) * 0.15, z), 0.04, 0.04, BARK, 1.3, segs=6)
    for i in range(18):
        x = -2.12 + i * 0.095
        m.face([V(x, 1.76, hd + 1.1), V(x + 0.085, 1.76, hd + 1.1), V(x + 0.085, 1.9, hd), V(x, 1.9, hd)], BARK if i % 3 else SACK, tone(0.3) * 1.3)
    jar(m, -1.6, hd + 0.4, 1.1)
    jar(m, -1.15, hd + 0.5, 0.8)
    dome(m, (-1.1, 2.15, -0.4), 0.6, drum=0.25, slot=CANVAS)
    return m


def qd_mudhouse_lit():
    m = Model()
    glow_quad(m, 1.55, 1.2, 1.495, 0.36, 0.4)
    return m


def qd_council():
    """The council house: five horseshoe arches before a shaded room, a tiled band and a dome."""
    m = Model()
    hw, hd = 3.5, 1.75
    sub = Model()
    cube(sub, hw, 1.2, 0, 2.45, parapet=0.0)
    merge(m, sub, Matrix.Translation((0, 0, -0.55)))
    shoe_door(m, 0, 0.65, 1.0, 1.7)
    arcade_shoe(m, -hw, hw, hd - 0.1, 5, 2.45)
    cube(m, hw, hd, 2.55, 3.0, parapet=0.2)
    tile_band(m, -hw, hw, 2.8, hd + 0.03, 0.24)
    for x in (-2.9, -1.75, 1.75, 2.9):
        stepped(m, x, 3.2, hd - 0.1, 0.55)
    dome(m, (0, 3.0, 0), 1.15, drum=0.55)
    for s in (-1, 1):
        rug(m, s * 2.8, 1.6, -0.1 + 0.8, 0.5, 1.0)
        m.box((s * 1.6, 0.2, hd - 0.7), (0.65, 0.2, 0.3), SAND, 1.2)
        m.box((s * 1.6, 0.42, hd - 0.7), (0.65, 0.03, 0.3), RED, 1.0)
    return m


def qd_council_lit():
    m = Model()
    glow_quad(m, 0, 0.8, 0.69, 0.7, 1.3)
    for x in (-2.1, 2.1):
        glow_quad(m, x, 1.1, 0.67, 0.5, 0.7)
    return m


def qd_store():
    """An open store: mud piers, a palm-leaf roof, oil jars, sacks and bales."""
    m = Model()
    for x in (-2.4, 0, 2.4):
        m.box((x, 1.05, 1.2), (0.18, 1.05, 0.18), SAND, 1.15 * tone(0.08))
    masonry(m, -2.5, 2.5, 0, 2.1, -1.3, 0.24, 0.24, 0.5, slot=SAND)
    for s in (-1, 1):
        sub = Model()
        masonry(sub, -1.3, 1.3, 0, 2.1, 0, 0.24, 0.24, 0.5, slot=SAND)
        merge(m, sub, Matrix.Translation((s * 2.4, 0, 0)) @ Matrix.Rotation(math.pi / 2, 4, 'Y'))
    for x in (-2.4, -1.2, 0, 1.2, 2.4):
        m.tube(V(x, 2.2, -1.5), V(x, 2.15, 1.7), 0.07, 0.06, BARK, 1.3, segs=6)
    for i in range(46):
        x = -2.75 + i * 0.12
        t = tone(0.3) * 1.2
        q = [V(x, 2.22, 1.75 + rng.random() * 0.2), V(x + 0.11, 2.22, 1.75 + rng.random() * 0.2), V(x + 0.11, 2.32, -1.55), V(x, 2.32, -1.55)]
        m.face(q, BARK if i % 3 else SACK, t)
        m.face(q[::-1], BARK, t * 0.7)
    for x, z, s in ((-1.8, -0.6, 1.5), (-1.2, -0.3, 1.2), (-0.6, -0.8, 1.35), (1.9, -0.7, 1.4)):
        jar(m, x, z, s)
    cm.sack(m, (0.6, 0, -0.4), 0.6, 0.26)
    cm.sack(m, (1.05, 0, -0.1), 0.5, 0.22)
    rug(m, 1.1, 1.8, -1.15, 0.6, 1.1)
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
    "qd_house": (qd_house, True), "qd_house_lit": (qd_house_lit, False), "qd_caravanserai": (qd_caravanserai, True), "qd_caravanserai_lit": (qd_caravanserai_lit, False),
    "qd_ribat": (qd_ribat, True), "qd_ribat_lit": (qd_ribat_lit, False), "qd_kasbah": (qd_kasbah, True), "qd_kasbah_lit": (qd_kasbah_lit, False),
    "qd_wall": (qd_wall, True), "qd_tower": (qd_tower, True), "qd_gate": (qd_gate, True), "qd_observatory": (qd_observatory, True),
    "qd_pool": (qd_pool, True), "qd_astrolabe": (qd_astrolabe, True), "qd_paving": (qd_paving, True), "qd_palm": (qd_palm, False),
    "qd_mudhouse": (qd_mudhouse, True), "qd_mudhouse_lit": (qd_mudhouse_lit, False), "qd_council": (qd_council, True), "qd_council_lit": (qd_council_lit, False),
    "qd_store": (qd_store, True), "qd_dyes": (qd_dyes, False),
})

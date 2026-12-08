"""The Naryn settlement models: a camp that can move. Painted felt gers on lattice walls, carts, horse-tail standards, the
sacred wolf, and the ovoo with its sky ribbons. Run by town_models.py after the others, whose helpers it uses. CANVAS is the
felt; ROOF is the painted red of doors, frames and bands; CLOTH is the banner colour."""

GOLD = SACK  # at a high tone


def drum_wall(m, c, r, y0, y1, slot, t, segs=24):
    m.lathe(Vector(c), [(r, y0), (r, y1)], slot, t, segs=segs, smooth=False)


def circle(m, c, r, w, slot, t=1.0, n=24):
    c = Vector(c)
    sweep(m, [c + V(math.cos(i / n * math.tau) * r, 0, math.sin(i / n * math.tau) * r) for i in range(n + 1)], w, w, slot, t, segs=5)


def hooked(m, c, r, y, h=0.2, n=30):
    """The ornament band: a painted ring with a pale hook motif round it."""
    drum_wall(m, c, r, y - h / 2, y + h / 2, ROOF, 1.0, n)
    for i in range(n):
        a = (i + 0.5) / n * math.tau
        rot = Matrix.Rotation(math.pi / 2 - a, 3, 'Y')
        at = Vector(c) + V(math.cos(a) * (r + 0.012), y, math.sin(a) * (r + 0.012))
        m.box(at, (h * 0.28, h * 0.09, 0.008), CANVAS, 1.25, rot=rot)
        m.box(at + V(0, h * 0.2 * (1 if i % 2 else -1), 0), (h * 0.09, h * 0.18, 0.009), CANVAS, 1.25, rot=rot)


def ger_door(m, z, w, h, y0=0.0):
    """A painted wooden door in its frame, a felt flap rolled above it; its front at z."""
    m.box((0, y0 + h / 2, z - 0.05), (w / 2 + 0.1, h / 2 + 0.05, 0.1), ROOF, 0.85)
    for s in (-1, 1):
        x = s * w / 4
        m.box((x, y0 + h / 2 - 0.02, z + 0.055), (w / 4 - 0.025, h / 2 - 0.08, 0.02), ROOF, 1.15)
        for ky in (0.28, 0.7):
            for a in (0, math.pi / 4):
                m.box((x, y0 + h * ky, z + 0.08), (w * 0.09, w * 0.09, 0.006), GOLD, 1.35, rot=Matrix.Rotation(a, 3, 'Z'))
    m.box((0, y0 + h + 0.02, z + 0.06), (w / 2 + 0.14, 0.05, 0.06), GOLD, 1.2)
    m.box((0, y0 + 0.04, z + 0.08), (w / 2 + 0.12, 0.045, 0.12), DARKWOOD, 1.3)
    m.tube(V(-w / 2, y0 + h + 0.16, z + 0.02), V(w / 2, y0 + h + 0.16, z + 0.02), 0.09, 0.09, CANVAS, 0.9, segs=8)


def ger(m, r=1.7, wall=1.45, rise=0.95, at=(0, 0, 0), door=True, flue=True, door_w=0.9, y0=0.0, band=True):
    """A felt ger: lattice walls under felt, roped, a low roof on its poles up to the crown ring."""
    g = Model()
    segs = max(18, int(r * 14))
    drum_wall(g, (0, 0, 0), r, 0, wall, CANVAS, 1.08, segs)
    for k in (0.28, 0.62):
        circle(g, (0, wall * k, 0), r + 0.015, 0.018, LEATHER, 1.1, segs)
    if band:
        hooked(g, (0, 0, 0), r + 0.012, wall - 0.14, 0.2, segs)
    crown = r * 0.26
    prof = [(r + 0.14, wall - 0.04), (r * 0.82, wall + rise * 0.36), (r * 0.52, wall + rise * 0.74), (crown, wall + rise)]
    g.lathe(V(0, 0, 0), prof, CANVAS, 0.98, segs=segs, smooth=False)
    n = int(segs * 0.75)
    for i in range(n):
        a = i / n * math.tau
        sweep(g, [V(math.cos(a) * (q + 0.012), y + 0.012, math.sin(a) * (q + 0.012)) for q, y in prof], 0.012, 0.012, LEATHER, 0.9, segs=4)
    circle(g, (0, wall - 0.04, 0), r + 0.14, 0.03, ROOF, 1.0, segs)
    g.lathe(V(0, wall + rise, 0), [(crown, 0), (crown * 0.9, 0.13), (crown * 0.15, 0.24)], DARKWOOD, 1.4, segs=12, smooth=False)
    circle(g, (0, wall + rise + 0.02, 0), crown + 0.03, 0.045, ROOF, 1.1, 16)
    if flue:
        g.tube(V(crown * 0.4, wall + rise, -crown * 0.4), V(crown * 0.4, wall + rise + 0.55, -crown * 0.4), 0.07, 0.07, IRON, segs=8)
    if door:
        ger_door(g, r + 0.03, door_w, min(wall - 0.05, 1.35))
    merge(m, g, Matrix.Translation(Vector(at) + V(0, y0, 0)))


def tug(m, x, z, h=3.2, y0=0.0, slot=DARKWOOD):
    """A horse-tail standard: a pole, a disc, the hanging tail and a point."""
    m.tube(V(x, y0, z), V(x, y0 + h, z), 0.04, 0.03, WOOD, segs=6)
    top = y0 + h
    m.lathe(V(x, top - 0.12, z), [(0.04, 0), (0.17, 0.06), (0.05, 0.12)], GOLD, 1.35, segs=10, smooth=False)
    for i in range(18):
        a = i / 18 * math.tau
        out = V(math.cos(a), 0, math.sin(a))
        p = [V(x, top - 0.08, z) + out * 0.13, V(x, top - 0.45, z) + out * 0.2, V(x, top - 0.75 - 0.18 * rng.random(), z) + out * 0.15]
        sweep(m, p, 0.035, 0.012, slot, 1.3 * tone(0.3), segs=4)
    for dx in (-0.07, 0, 0.07):
        m.tube(V(x, top, z), V(x + dx, top + 0.34 - abs(dx), z), 0.018, 0.006, STEEL, segs=4)


def lattice_rail(m, x0, x1, z, h=0.9):
    """A lattice fence: crossed laths under a rail."""
    n = int((x1 - x0) / 0.3)
    w = (x1 - x0) / n
    for i in range(n):
        a, b = x0 + i * w, x0 + (i + 1) * w
        m.tube(V(a, 0.05, z), V(b, h, z), 0.022, 0.022, WOOD, tone(0.2) * 1.2, segs=4)
        m.tube(V(b, 0.05, z + 0.03), V(a, h, z + 0.03), 0.022, 0.022, WOOD, tone(0.2) * 1.2, segs=4)
    m.tube(V(x0, h, z), V(x1, h, z), 0.04, 0.04, ROOF, segs=6)


def wheel(m, x, y, z, r=0.5):
    n = 16
    sweep(m, [V(x + math.cos(i / n * math.tau) * r, y + math.sin(i / n * math.tau) * r, z) for i in range(n + 1)], 0.05, 0.05, DARKWOOD, 1.4, segs=5)
    for i in range(4):
        m.box((x, y, z), (r, 0.025, 0.025), WOOD, 1.2, rot=Matrix.Rotation(i * math.pi / 4, 3, 'Z'))
    m.rock((x, y, z + 0.03), 0.09, IRON, 1.3, 1.0, seed=2)


def felt_roof(m, x0, x1, y, z0, z1, drop=0.35, scallop=True):
    """A slope of felt from z0 (high) to z1 (low), with a scalloped red edge."""
    q = [V(x0, y - drop, z1), V(x1, y - drop, z1), V(x1, y, z0), V(x0, y, z0)]
    m.face(q, CANVAS, 1.05)
    m.face(q[::-1], CANVAS, 0.6)
    if scallop:
        n = int((x1 - x0) / 0.3)
        w = (x1 - x0) / n
        for i in range(n):
            a = x0 + i * w
            m.face([V(a, y - drop - 0.1, z1), V(a + w / 2, y - drop - 0.24, z1), V(a + w, y - drop - 0.1, z1), V(a + w, y - drop, z1), V(a, y - drop, z1)], ROOF if i % 2 else CLOTH, 1.05)


def wolf_head(m, x, y, z, s=1.0):
    """The Sky's hound, carved and gilt, looking at you."""
    m.rock((x, y, z), 0.2 * s, GOLD, 1.3, 1.0, seed=7)
    m.box((x, y - 0.07 * s, z + 0.2 * s), (0.08 * s, 0.07 * s, 0.14 * s), GOLD, 1.2, bevel=0.025)
    m.rock((x, y - 0.06 * s, z + 0.35 * s), 0.04 * s, IRON, 1.2, 1.0, seed=1)
    for side in (-1, 1):
        base = [V(x + side * 0.05 * s, y + 0.15 * s, z), V(x + side * 0.19 * s, y + 0.1 * s, z)]
        tip = V(x + side * 0.17 * s, y + 0.38 * s, z - 0.02)
        m.face([base[0], base[1], tip][::side], GOLD, 1.35)
        m.face([base[0], base[1], tip][::-side], GOLD, 1.0)
        m.rock((x + side * 0.08 * s, y + 0.03 * s, z + 0.17 * s), 0.028 * s, IRON, 1.0, 1.0, seed=3)


def deck(m, hw, hd, y):
    """A timber platform on posts with a painted skirt."""
    for x in (-hw + 0.15, -hw / 3, hw / 3, hw - 0.15):
        for z in (-hd + 0.15, hd - 0.15):
            m.tube(V(x, 0, z), V(x, y, z), 0.1, 0.09, DARKWOOD, 1.2, segs=8)
    n = int(hw * 2 / 0.3)
    for i in range(n):
        m.box((-hw + (i + 0.5) * hw * 2 / n, y, 0), (hw / n - 0.01, 0.07, hd), WOOD, tone(0.18))
    m.box((0, y - 0.17, hd - 0.02), (hw, 0.1, 0.03), ROOF, 1.0)
    for i in range(int(hw * 2 / 0.42)):
        x = -hw + 0.21 + i * 0.42
        m.box((x, y - 0.17, hd + 0.015), (0.07, 0.07, 0.006), GOLD, 1.3, rot=Matrix.Rotation(math.pi / 4, 3, 'Z'))


# ---------------------------------------------------------------- town and castle

def nm_ger():
    m = Model()
    ger(m, 1.7, 1.45, 0.95)
    cm.barrel(m, (1.35, 0, 1.3), 0.55, 0.2)
    cm.sack(m, (-1.35, 0, 1.25), 0.45, 0.22)
    return m


def nm_ger_lit():
    m = Model()
    for s in (-1, 1):
        glow_quad(m, s * 0.012, 0.65, 1.83, 0.016, 1.1)
    glow_quad(m, 0, 1.55, 1.9, 0.7, 0.05)
    return m


def nm_feast():
    """The feast tent: two great gers joined by a long open awning over the benches."""
    m = Model()
    ger(m, 1.9, 1.7, 1.15, at=(-2.5, 0, -0.35), door=False)
    ger(m, 1.9, 1.7, 1.15, at=(2.5, 0, -0.35), door=False, flue=False)
    ger(m, 1.5, 1.9, 1.0, at=(0, 0, -0.9), door=True, flue=True, door_w=1.2)
    felt_roof(m, -2.9, 2.9, 2.35, 0.55, 2.05, 0.35)
    for x in (-2.85, -0.95, 0.95, 2.85):
        m.tube(V(x, 0, 2.0), V(x, 2.0, 2.0), 0.065, 0.05, ROOF, 1.1, segs=8)
        m.lathe(V(x, 1.98, 2.0), [(0.05, 0), (0.1, 0.05), (0.02, 0.2)], GOLD, 1.3, segs=8, smooth=False)
    for s in (-1, 1):
        m.box((s * 1.9, 0.42, 1.45), (0.8, 0.05, 0.32), ROOF, 0.85)
        for dx in (-0.65, 0.65):
            m.box((s * 1.9 + dx, 0.2, 1.45), (0.06, 0.2, 0.26), DARKWOOD, 1.2)
        for dx in (-0.45, 0.1, 0.5):
            m.lathe(V(s * 1.9 + dx, 0.47, 1.45), [(0.09, 0), (0.13, 0.05), (0.11, 0.06)], GOLD, 1.2, segs=10, smooth=False)
        cm.barrel(m, (s * 3.9, 0, 1.9), 0.75, 0.25)
        # a skin of mare's milk on its frame
        for dx in (-0.25, 0.25):
            m.tube(V(s * 3.2 + dx, 0, 2.3), V(s * 3.2, 1.2, 2.3), 0.03, 0.03, WOOD, segs=5)
        m.lathe(V(s * 3.2, 0.35, 2.3), [(0.04, 0), (0.2, 0.2), (0.17, 0.5), (0.05, 0.72)], LEATHER, 1.2, segs=10)
    tug(m, -0.95, 2.15, 3.3)
    tug(m, 0.95, 2.15, 3.3)
    return m


def nm_feast_lit():
    m = Model()
    for x in (-2.5, 2.5):
        glow_quad(m, x, 0.85, 1.58, 0.5, 0.9)
    glow_quad(m, 0, 0.8, 0.72, 1.0, 1.3)
    return m


def nm_warcamp():
    """The war camp: a captain's ger, a drum on its stand, lances, shields on a rail."""
    m = Model()
    ger(m, 1.85, 1.6, 1.05, at=(-0.7, 0, -0.2), door_w=1.1)
    ger(m, 1.1, 1.15, 0.65, at=(1.9, 0, -0.6), door=True, flue=False, door_w=0.7)
    tug(m, 1.15, 1.7, 3.8)
    tug(m, -2.45, 1.4, 3.4)
    # the war drum
    for s in (-1, 1):
        m.tube(V(2.3 + s * 0.45, 0, 1.45), V(2.3 + s * 0.3, 0.75, 1.45), 0.05, 0.045, DARKWOOD, 1.3, segs=6)
    d = Model()
    d.lathe(V(0, 0, 0), [(0.42, -0.3), (0.5, 0), (0.42, 0.3)], ROOF, 1.0, segs=16, smooth=False)
    for y in (-0.3, 0.3):
        d.lathe(V(0, y, 0), [(0.43, 0), (0.0, 0)] if y > 0 else [(0.0, 0), (0.43, 0)], CANVAS, 1.25, segs=16, smooth=False)
        circle(d, (0, y, 0), 0.43, 0.035, GOLD, 1.2, 16)
    merge(m, d, Matrix.Translation((2.3, 1.15, 1.45)) @ Matrix.Rotation(math.pi / 2 - 0.2, 4, 'X'))
    lattice_rail(m, -2.2, -1.3, 1.95, 0.85)
    for x in (-2.0, -1.5):
        m.lathe(V(x, 0.45, 2.0), [(0.24, 0), (0.0, 0.1)], LEATHER, 1.1, segs=14, smooth=False)
        m.rock((x, 0.55, 2.05), 0.05, GOLD, 1.3, 1.0, seed=4)
    for i in range(4):
        cm.spear(m, (0.7 + 0.14 * i, 0.02, 2.1), (0.75 + 0.14 * i, 2.3 + 0.08 * i, 1.75), tone(0.2))
    return m


def nm_warcamp_lit():
    m = Model()
    glow_quad(m, -0.7, 0.7, 1.77, 0.03, 1.1)
    return m


def nm_ordu():
    """The khan's ordu: the golden-crowned great ger on its platform, smaller ones at its sides, standards and the wolf."""
    m = Model()
    base = 0.9
    deck(m, 3.0, 2.4, base)
    ger(m, 2.35, 2.2, 1.6, door=True, flue=True, door_w=1.4, y0=base)
    hooked(m, (0, 0, 0), 2.4, base + 0.35, 0.22, 36)
    m.lathe(V(0, base + 3.95, 0), [(0.4, 0), (0.28, 0.2), (0.1, 0.3), (0.2, 0.45), (0.03, 0.85)], GOLD, 1.35, segs=12, smooth=False)
    wolf_head(m, 0, base + 2.5, 2.52, 1.4)
    for s in (-1, 1):
        ger(m, 1.15, 1.35, 0.8, at=(s * 3.75, 0, 0.4), door=True, flue=False, door_w=0.75)
        tug(m, s * 1.75, 2.35, 3.6, base)
        tug(m, s * 2.8, 2.2, 3.0, base, slot=CANVAS)
        # a porch rail either side of the stair
        sub = Model()
        lattice_rail(sub, 1.35, 2.95, 0, 0.7)
        merge(m, sub, Matrix.Translation((0 if s > 0 else -4.3, base, 2.35)))
    for i in range(5):
        y = base - (i + 1) * base / 5
        m.box((0, y / 2 + 0.05, 2.55 + i * 0.3), (1.1 + i * 0.12, y / 2 + 0.05, 0.16), WOOD, 1.15 * tone(0.1))
    return m


def nm_ordu_lit():
    m = Model()
    for s in (-1, 1):
        glow_quad(m, s * 0.012, 1.6, 2.49, 0.02, 1.15)
        glow_quad(m, s * 3.75, 0.65, 1.62, 0.03, 1.0)
    glow_quad(m, 0, 2.35, 2.44, 1.2, 0.06)
    return m


def nm_laager():
    """Four metres of the wagon ring: a cart on its side wheels between lattice rails, a shield hung on it."""
    m = Model()
    m.box((-0.55, 0.85, 0), (1.15, 0.3, 0.35), WOOD, 0.95)
    for k in range(7):
        m.box((-1.55 + k * 0.33, 0.85, 0.36), (0.14, 0.29, 0.015), WOOD, tone(0.2) * 1.1)
    m.box((-0.55, 1.17, 0), (1.18, 0.04, 0.38), ROOF, 1.0)
    felt_roof(m, -1.65, 0.55, 1.75, -0.1, 0.45, 0.5, False)
    for x in (-1.25, 0.15):
        wheel(m, x, 0.52, 0.45, 0.5)
    m.lathe(V(-0.55, 0.85, 0.4), [(0.26, 0), (0.0, 0.1)], LEATHER, 1.1, segs=14, smooth=False)
    lattice_rail(m, 0.7, 2.0, 0.1, 1.35)
    for x in (0.7, 2.0):
        m.tube(V(x, 0, 0.1), V(x, 1.65, 0.1), 0.07, 0.04, DARKWOOD, 1.3, segs=6)
    return m


def nm_tower():
    """A lashed timber lookout: a man at five metres under a felt shade."""
    m = Model()
    feet = [V(sx * 1.25, 0, sz * 1.25) for sx, sz in ((-1, 1), (1, 1), (1, -1), (-1, -1))]
    tops = [V(f.x * 0.68, 4.9, f.z * 0.68) for f in feet]
    for f, t in zip(feet, tops):
        m.tube(f, t, 0.13, 0.09, WOOD, 1.0, segs=8)
    for i in range(4):
        j = (i + 1) % 4
        for k0, k1 in ((0.05, 0.5), (0.5, 0.95)):
            m.tube(feet[i].lerp(tops[i], k0), feet[j].lerp(tops[j], k1), 0.045, 0.045, DARKWOOD, 1.3, segs=5)
            m.tube(feet[j].lerp(tops[j], k0), feet[i].lerp(tops[i], k1), 0.045, 0.045, DARKWOOD, 1.3, segs=5)
    deck_ = Model()
    for i in range(8):
        deck_.box((-1.05 + i * 0.3, 4.92, 0), (0.14, 0.08, 1.2), WOOD, tone(0.18))
    merge(m, deck_, Matrix.Identity(4))
    for s in (-1, 1):
        sub = Model()
        lattice_rail(sub, -1.15, 1.15, 0, 0.75)
        merge(m, sub, Matrix.Translation((0, 5.0, s * 1.15)))
    for t in tops:
        m.tube(V(t.x * 1.15, 4.9, t.z * 1.15), V(t.x * 1.15, 7.0, t.z * 1.15), 0.05, 0.045, DARKWOOD, 1.3, segs=6)
    m.lathe(V(0, 6.95, 0), [(1.6, 0), (0.8, 0.45), (0.12, 0.65)], CANVAS, 1.0, segs=14, smooth=False)
    circle(m, (0, 6.95, 0), 1.6, 0.04, ROOF, 1.0, 14)
    tug(m, 0, 0, 0.9, 7.55)
    return m


def nm_gate():
    """A gate of great posts and a painted beam, the wolf over the way, hides drawn back."""
    m = Model()
    for s in (-1, 1):
        m.tube(V(s * 2.5, 0, 0), V(s * 2.35, 3.9, 0), 0.22, 0.17, ROOF, 0.9, segs=10)
        for y in (0.4, 1.9, 3.2):
            circle(m, (s * (2.5 - y * 0.038), y, 0), 0.23, 0.04, GOLD, 1.2, 12)
        tug(m, s * 2.35, 0, 1.4, 3.9)
        for i in range(5):
            m.box((s * (2.1 - 0.05 * i), 1.2, -0.3 - i * 0.3), (0.05, 1.15, 0.14), LEATHER, tone(0.25) * 1.1)
        lattice_rail(m, min(s * 2.6, s * 3.2), max(s * 2.6, s * 3.2), 0, 1.4)
    m.box((0, 3.55, 0), (2.8, 0.16, 0.18), ROOF, 1.1)
    m.box((0, 3.9, 0), (2.4, 0.09, 0.14), WOOD, 1.0)
    for i in range(11):
        x = -2.0 + i * 0.4
        m.box((x, 3.55, 0.19), (0.08, 0.08, 0.006), GOLD, 1.3, rot=Matrix.Rotation(math.pi / 4, 3, 'Z'))
        m.face([V(x - 0.14, 3.38, 0.1), V(x, 2.95, 0.1), V(x + 0.14, 3.38, 0.1)], CLOTH if i % 2 else CANVAS, 1.1)
    wolf_head(m, 0, 4.25, 0.1, 1.4)
    return m


def nm_wellsweep():
    """The well sweep: a long beam on a forked post, a stone at one end and the skin bucket at the other."""
    m = Model()
    for i in range(12):
        a = i / 12 * math.tau
        m.rock((math.cos(a) * 0.6, 0.2, math.sin(a) * 0.6), 0.24, STONE, tone(0.15) * 1.1, 0.9, seed=i)
    m.lathe(V(0, 0.2, 0), [(0.5, 0), (0.0, 0)], LINING, 1.0, segs=12, smooth=False)
    m.tube(V(1.35, 0, 0), V(1.35, 2.1, 0), 0.12, 0.09, DARKWOOD, 1.3, segs=8)
    for s in (-1, 1):
        m.tube(V(1.35, 1.9, 0), V(1.35 + s * 0.12, 2.4, 0), 0.06, 0.04, DARKWOOD, 1.3, segs=6)
    m.tube(V(-0.1, 3.0, 0), V(2.3, 1.75, 0), 0.07, 0.09, WOOD, segs=8)
    m.rock((2.35, 1.65, 0), 0.24, STONE, 1.0, 0.9, seed=5)
    m.rope(V(0, 2.95, 0), V(0, 0.95, 0))
    m.lathe(V(0, 0.65, 0), [(0.1, 0), (0.17, 0.14), (0.13, 0.32)], LEATHER, 1.2, segs=10)
    m.box((-1.15, 0.2, 0.2), (0.45, 0.2, 0.22), DARKWOOD, 1.2, bevel=0.04)
    m.box((-1.15, 0.38, 0.2), (0.38, 0.02, 0.16), STEEL, 0.8)
    return m


def nm_wolfstone():
    """The standing stone of a banner: a wolf upon it, tails and sky ribbons round."""
    m = Model()
    m.rock((0, 0.3, 0), 0.65, STONE, 0.95, 0.7, seed=11)
    m.box((0, 1.15, 0), (0.28, 0.75, 0.2), STONE, 1.05, bevel=0.1)
    wolf_head(m, 0, 2.15, 0, 1.5)
    for a in range(3):
        circle(m, (0, 1.1 + a * 0.22, 0), 0.34, 0.025, CLOTH if a % 2 else STEEL, 1.2, 14)
    for s in (-1, 1):
        tug(m, s * 0.75, -0.1, 2.5)
        m.face([V(s * 0.75, 1.9, -0.1), V(s * 0.3, 1.45, 0.25), V(s * 0.36, 1.3, 0.25)][::s], CLOTH, 1.2)
        m.face([V(s * 0.75, 1.9, -0.1), V(s * 0.3, 1.45, 0.25), V(s * 0.36, 1.3, 0.25)][::-s], CLOTH, 0.9)
    return m


def nm_path():
    """Four metres of the trodden way: two wheel ruts, pebbles, and posts with ribbons at its edges."""
    m = Model()
    for x in (-0.65, 0.65):
        for i in range(10):
            ashlar(m, (x + (rng.random() - 0.5) * 0.08, 0.004, -1.8 + i * 0.4), (0.12, 0.006, 0.21), BARK, 1.1 * tone(0.2))
    for i in range(28):
        m.rock(((rng.random() - 0.5) * 2.8, 0.0, (rng.random() - 0.5) * 4), 0.03 + rng.random() * 0.04, STONE, tone(0.25), 0.6, seed=i)
    for s in (-1, 1):
        m.tube(V(s * 1.65, 0, -1.2), V(s * 1.65, 0.65, -1.2), 0.05, 0.04, DARKWOOD, 1.3, segs=6)
        m.face([V(s * 1.65, 0.62, -1.2), V(s * 1.95, 0.45, -1.0), V(s * 1.9, 0.34, -1.0)], CLOTH, 1.2)
        m.face([V(s * 1.65, 0.62, -1.2), V(s * 1.9, 0.34, -1.0), V(s * 1.95, 0.45, -1.0)], CLOTH, 1.0)
    return m


def nm_ovoo():
    """The ovoo on its rise: a great cairn, the sky pole and lines of ribbons running down from it."""
    m = Model()
    m.rock((0, -0.6, 0), 4.2, LEAF, 0.85, 0.45, seed=21)
    for k, (n, r, y) in enumerate(((14, 1.7, 1.3), (11, 1.2, 1.9), (8, 0.75, 2.45), (4, 0.35, 2.95))):
        for i in range(n):
            a = (i + 0.5 * k) / n * math.tau
            m.rock((math.cos(a) * r, y, math.sin(a) * r), 0.48 - k * 0.05, STONE, tone(0.2) * 1.15, 0.85, seed=i + k * 20)
    m.tube(V(0, 3.0, 0), V(0, 7.2, 0), 0.11, 0.06, DARKWOOD, 1.3, segs=8)
    tug(m, 0, 0, 0.9, 7.0)
    for e in range(6):
        a = e / 6 * math.tau + 0.2
        end = V(math.cos(a) * 3.6, 1.2, math.sin(a) * 3.6)
        top = V(0, 6.6, 0)
        m.rope(top, end)
        for i in range(1, 12):
            p = top.lerp(end, i / 12)
            q = top.lerp(end, (i + 0.6) / 12)
            slot = (CLOTH, STEEL, ROOF, GOLD)[i % 4]
            tri = [p, q, p.lerp(q, 0.5) - V(0, 0.42, 0)]
            m.face(tri, slot, 1.2)
            m.face(tri[::-1], slot, 1.0)
    return m


# ---------------------------------------------------------------- the camp of a clan (the village)

def nm_smallger():
    m = Model()
    sub = Model()
    ger(sub, 1.5, 1.25, 0.8, door_w=0.8)
    merge(m, sub, Matrix.Translation((0.4, 0, 0)))
    wheel(m, -1.5, 0.45, 0.85, 0.45)
    m.box((-1.7, 0.6, 0.55), (0.55, 0.18, 0.3), WOOD, 1.0)
    wheel(m, -2.1, 0.45, 0.85, 0.45)
    cm.sack(m, (-1.55, 0.78, 0.55), 0.35, 0.18)
    return m


def nm_smallger_lit():
    m = Model()
    glow_quad(m, 0.4, 0.6, 1.63, 0.03, 0.95)
    return m


def nm_elders():
    """The elders' ger: wide, its door under a felt porch, the white tails of peace before it."""
    m = Model()
    ger(m, 2.2, 1.7, 1.2, at=(0, 0, -0.45), door_w=1.1)
    ger(m, 1.1, 1.2, 0.7, at=(-2.75, 0, -0.8), door=True, flue=False, door_w=0.65)
    ger(m, 1.1, 1.2, 0.7, at=(2.75, 0, -0.8), door=True, flue=False, door_w=0.65)
    felt_roof(m, -1.5, 1.5, 2.1, 1.6, 2.7, 0.3)
    for x in (-1.45, 1.45):
        m.tube(V(x, 0, 2.65), V(x, 1.8, 2.65), 0.06, 0.05, ROOF, 1.1, segs=8)
        tug(m, x * 1.45, 2.45, 2.9, slot=CANVAS)
    for s in (-1, 1):
        m.box((s * 1.0, 0.03, 2.2), (0.5, 0.02, 0.45), ROOF, 0.9)
        m.box((s * 1.0, 0.055, 2.2), (0.36, 0.012, 0.32), CLOTH, 1.0)
    return m


def nm_elders_lit():
    m = Model()
    glow_quad(m, 0, 0.75, 1.84, 0.04, 1.2)
    for s in (-1, 1):
        glow_quad(m, s * 2.75, 0.6, 0.37, 0.03, 0.9)
    return m


def nm_shelter():
    """The saddle shelter: a felt roof on poles, saddles on a rail, fodder and the loaded cart."""
    m = Model()
    for x in (-2.4, 0, 2.4):
        m.tube(V(x, 0, 1.2), V(x, 1.85, 1.2), 0.08, 0.07, WOOD, segs=8)
        m.tube(V(x, 0, -1.2), V(x, 2.3, -1.2), 0.08, 0.07, WOOD, segs=8)
    felt_roof(m, -2.65, 2.65, 2.4, -1.35, 1.45, 0.5)
    lattice_rail(m, -2.4, 2.4, -1.25, 1.2)
    m.tube(V(-2.3, 0.85, -0.2), V(0.2, 0.85, -0.2), 0.07, 0.07, DARKWOOD, 1.3, segs=8)
    for x in (-2.25, 0.15):
        m.tube(V(x, 0, -0.2), V(x, 0.85, -0.2), 0.06, 0.06, DARKWOOD, 1.2, segs=6)
    for i, x in enumerate((-1.85, -1.05, -0.3)):
        m.rock((x, 0.99, -0.2), 0.26, LEATHER, 1.2, 0.6, seed=i)
        for s in (-1, 1):
            m.box((x + s * 0.2, 1.1, -0.2), (0.04, 0.11, 0.12), ROOF, 1.0, bevel=0.02)
            m.box((x, 0.75, -0.2 + s * 0.22), (0.17, 0.2, 0.015), CLOTH, 0.9)
    straw(m, (1.3, 0, -0.1), 0.8, 110, 0.25, 0.65)
    m.box((1.7, 0.28, -0.6), (0.4, 0.27, 0.38), ENDGRAIN, tone(0.15), bevel=0.09)
    cm.sack(m, (0.75, 0, 0.5), 0.55, 0.25)
    cm.barrel(m, (2.0, 0, 0.5), 0.7, 0.23)
    return m


def nm_meatrack():
    """Meat and hides drying on a frame."""
    m = Model()
    for x in (-1.8, 0, 1.8):
        for s in (-1, 1):
            m.tube(V(x, 0, s * 0.35), V(x, 1.75, 0), 0.04, 0.035, WOOD, segs=5)
    m.tube(V(-1.95, 1.7, 0), V(1.95, 1.7, 0), 0.035, 0.035, WOOD, segs=6)
    for i in range(14):
        x = -1.65 + i * 0.12
        h = 0.3 + rng.random() * 0.35
        m.box((x, 1.68 - h / 2, 0), (0.035, h / 2, 0.012), ROOF, 0.65 * tone(0.3), bevel=0.01)
    pts = [(0.25, 1.68), (1.6, 1.68), (1.45, 1.2), (1.75, 0.65), (1.3, 0.75), (0.95, 0.5), (0.55, 0.75), (0.15, 0.6), (0.4, 1.2)]
    q = [V(x, y, 0.02) for x, y in pts]
    m.face(q[::-1], LEATHER, 1.3)
    m.face(q, LEATHER, 1.0)
    return m


def nm_picket():
    """A horse picket: two posts, the line between, hung with bridles and a nose bag."""
    m = Model()
    for x in (-1.5, 1.5):
        m.tube(V(x, 0, 0), V(x, 1.5, 0), 0.09, 0.07, DARKWOOD, 1.3, segs=8)
        m.lathe(V(x, 1.48, 0), [(0.1, 0), (0.02, 0.18)], ROOF, 1.1, segs=8, smooth=False)
    m.rope(V(-1.5, 1.35, 0), V(1.5, 1.35, 0))
    for i, x in enumerate((-0.9, -0.1, 0.8)):
        sweep(m, [V(x + math.sin(k / 12 * math.tau) * 0.16, 1.15 - math.cos(k / 12 * math.tau) * 0.22, 0) for k in range(13)], 0.022, 0.022, LEATHER, 1.1, segs=4)
        m.face([V(x - 0.03, 0.92, 0.01), V(x + 0.03, 0.92, 0.01), V(x + 0.02, 0.6, 0.01)], CLOTH, 1.2)
    m.box((0.2, 0.18, 0.55), (0.8, 0.16, 0.24), WOOD, 0.95, bevel=0.04)
    m.box((0.2, 0.34, 0.55), (0.72, 0.02, 0.18), SACK, 1.1)
    return m


def nm_farger():
    """A plain small ger for the camp spreading to the skyline."""
    m = Model()
    ger(m, 1.5, 1.25, 0.85, flue=False, door_w=0.7)
    return m


def nm_grass():
    """A clump of feather grass."""
    m = Model()
    for i in range(70):
        a, r = rng.random() * math.tau, rng.random() * 0.7
        base = V(math.cos(a) * r, 0, math.sin(a) * r)
        lean = V((rng.random() - 0.5) * 0.35, 0.45 + rng.random() * 0.55, (rng.random() - 0.5) * 0.35)
        side = V(0.02, 0, 0)
        q = [base - side, base + side, base + lean]
        m.face(q, SACK, tone(0.3))
        m.face(q[::-1], SACK, tone(0.3) * 0.85)
    return m


MODELS.update({
    "nm_ger": (nm_ger, True), "nm_ger_lit": (nm_ger_lit, False), "nm_feast": (nm_feast, True), "nm_feast_lit": (nm_feast_lit, False),
    "nm_warcamp": (nm_warcamp, True), "nm_warcamp_lit": (nm_warcamp_lit, False), "nm_ordu": (nm_ordu, True), "nm_ordu_lit": (nm_ordu_lit, False),
    "nm_laager": (nm_laager, True), "nm_tower": (nm_tower, True), "nm_gate": (nm_gate, True), "nm_ovoo": (nm_ovoo, True),
    "nm_wellsweep": (nm_wellsweep, True), "nm_wolfstone": (nm_wolfstone, True), "nm_path": (nm_path, False),
    "nm_smallger": (nm_smallger, True), "nm_smallger_lit": (nm_smallger_lit, False), "nm_elders": (nm_elders, True), "nm_elders_lit": (nm_elders_lit, False),
    "nm_shelter": (nm_shelter, True), "nm_meatrack": (nm_meatrack, False), "nm_picket": (nm_picket, True),
    "nm_farger": (nm_farger, False), "nm_grass": (nm_grass, False),
})

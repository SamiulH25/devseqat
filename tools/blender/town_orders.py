"""The knight orders' chapter houses, one a order, standing in their capital's street (run by town_models.py, in its
namespace). About 7 x 5 m, door on +z. The game gives each its own roof, plaster and cloth colours (`ChapterLooks` in
MapScreen.Town3D.Layout.cs); the order is read from the silhouette: flames, wolf heads, spread wings, a great shell."""


def _ground_steps(m, hw, hd, t):
    for i in range(3):
        m.box((0, 0.06 + i * 0.11, hd + 0.75 - i * 0.24), (1.5 - i * 0.12, 0.06, 0.24), STONE, t)


def _gable_roof(m, hw, hd, eave, ridge, rows=11):
    """A steep roof with its gable to you."""
    sub = Model()
    slates(sub, -hd - 0.35, hd + 0.35, eave, ridge, hw + 0.4, rows=rows)
    merge(m, sub, Matrix.Rotation(-math.pi / 2, 4, 'Y'))


def _gable_wall(m, hw, z, eave, ridge, slot, t):
    m.face([V(-hw, eave, z), V(hw, eave, z), V(0, ridge - 0.12, z)], slot, t)


def _cloth(m, x, y, z, w, h, t=1.1):
    """A hanging banner with a forked foot."""
    m.tube(V(x - w / 2 - 0.08, y, z), V(x + w / 2 + 0.08, y, z), 0.035, 0.035, IRON, segs=6)
    m.face([V(x - w / 2, y, z), V(x + w / 2, y, z), V(x + w / 2, y - h, z), V(x, y - h * 0.78, z), V(x - w / 2, y - h, z)], CLOTH, t)


def _flame(m, c, r, h):
    """A tongue of fire in three licks."""
    c = Vector(c)
    for dx, k, slot, t in ((0, 1.0, FLAME, 1.0), (-r * 0.6, 0.66, RED, 1.25), (r * 0.6, 0.72, RED, 1.15)):
        m.lathe(c + V(dx, 0, 0), [(r * 0.45 * k, 0), (r * k, h * 0.28 * k), (r * 0.5 * k, h * 0.62 * k), (0.01, h * k)], slot, t, segs=7, smooth=False)


def _flame_badge(m, x, y, z, s):
    """The Pyre's flame, flat on a wall: red outside, bright within."""
    def shape(k, dz, slot, t):
        pts = [(0, 1.25), (0.3, 0.6), (0.62, 0.78), (0.6, -0.05), (0.3, -0.6), (-0.3, -0.6), (-0.62, -0.05), (-0.45, 0.55), (-0.2, 0.3)]
        m.face([V(x + px * s * k, y + py * s * k - (1 - k) * s * 0.4, z + dz) for px, py in pts], slot, t)
    shape(1.0, 0.0, RED, 1.3)
    shape(0.55, 0.015, FLAME, 1.0)


def ch_pyre():
    """The Pyre: a black stone hall, buttressed, braziers burning at the door, flames along the ridge."""
    m = Model()
    hw, hd, eave, ridge, k = 2.9, 2.1, 3.3, 6.4, 0.42
    walls(m, hw, hd, 0, eave, gaps=[(-0.75, 0.75, 0, 2.5)], slot=STONE)
    for f in list(m.bm.faces):
        f[m.tone] *= k
    arch_door(m, 0, hd + 0.12, 1.5, 2.5)
    for x in (-hw, -1.55, 1.55, hw):
        for y0, y1, d in ((0, 1.7, 0.42), (1.7, 2.8, 0.26)):
            m.box((x, (y0 + y1) / 2, hd + d / 2), (0.24, (y1 - y0) / 2, d / 2 + 0.1), STONE, k * 1.25)
    for x in (-2.2, 2.2):
        m.box((x, 1.9, hd + 0.11), (0.14, 0.62, 0.02), FLAME, 0.8)
    _gable_roof(m, hw, hd, eave, ridge)
    _gable_wall(m, hw, hd + 0.2, eave, ridge, STONE, k)
    for s in (-1, 1):
        m.tube(V(s * (hw + 0.35), eave - 0.1, hd + 0.3), V(0, ridge + 0.1, hd + 0.3), 0.09, 0.09, IRON, segs=6)
    _flame_badge(m, 0, 4.35, hd + 0.3, 0.72)
    for z in (hd + 0.25, 0.2, -hd - 0.25):
        m.lathe(V(0, ridge, z), [(0.2, 0), (0.26, 0.2), (0.1, 0.3)], IRON, 1.0, segs=8, smooth=False)
        _flame(m, (0, ridge + 0.28, z), 0.22, 1.0)
    for s in (-1, 1):
        x = s * 2.0
        m.box((x, 0.45, hd + 1.05), (0.24, 0.45, 0.24), STONE, k * 1.4)
        m.lathe(V(x, 0.9, hd + 1.05), [(0.16, 0), (0.42, 0.28), (0.46, 0.4)], IRON, 1.0, segs=10, smooth=False)
        _flame(m, (x, 1.22, hd + 1.05), 0.32, 1.1)
    _cloth(m, -1.55, 3.2, hd + 0.56, 0.6, 1.7)
    _cloth(m, 1.55, 3.2, hd + 0.56, 0.6, 1.7)
    _ground_steps(m, hw, hd, k * 1.6)
    return m


def _wolf_head(m, c, s, slot, t):
    """A wolf's head carved in the round, muzzle forward."""
    c = Vector(c)
    m.box(c, (0.3 * s, 0.26 * s, 0.24 * s), slot, t, bevel=0.08 * s)
    m.box(c + V(0, -0.08 * s, 0.34 * s), (0.17 * s, 0.13 * s, 0.22 * s), slot, t * 1.08, bevel=0.05 * s)
    m.box(c + V(0, -0.05 * s, 0.57 * s), (0.07 * s, 0.06 * s, 0.04 * s), LINING, 1.0)
    for d in (-1, 1):
        m.lathe(c + V(d * 0.2 * s, 0.2 * s, -0.05 * s), [(0.13 * s, 0), (0.01, 0.4 * s)], slot, t * 0.9, segs=4, smooth=False)
        m.box(c + V(d * 0.15 * s, 0.06 * s, 0.25 * s), (0.06 * s, 0.035 * s, 0.02 * s), FLAME, 0.9)
        m.lathe(c + V(d * 0.1 * s, -0.34 * s, 0.46 * s), [(0.01, 0), (0.04 * s, 0.16 * s)], SACK, 1.4, segs=4, smooth=False)


def _pelt(m, x, y, z, w, h):
    pts = [(-0.5, 0), (-0.2, 0.08), (0, -0.02), (0.2, 0.08), (0.5, 0), (0.34, -0.3), (0.52, -0.62), (0.22, -0.7), (0.3, -1.0),
           (0, -0.82), (-0.3, -1.0), (-0.22, -0.7), (-0.52, -0.62), (-0.34, -0.3)]
    m.face([V(x + px * w, y + py * h, z) for px, py in pts], SACK, 1.45)


def ch_wolf():
    """The Wolfsworn: a long timber lodge, great wolf heads at the gable and door, white pelts, crossed tusks on the ridge."""
    m = Model()
    hw, hd, eave, ridge = 3.0, 2.1, 2.5, 6.2
    y = 0.17
    while y < eave:
        for z in (hd, -hd):
            m.tube(V(-hw - 0.3, y, z), V(hw + 0.3, y, z), 0.17, 0.17, DARKWOOD if int(y * 3) % 2 else WOOD, tone(0.1), segs=8, cap_slot=ENDGRAIN)
        for x in (-hw, hw):
            m.tube(V(x, y + 0.16, -hd - 0.3), V(x, y + 0.16, hd + 0.3), 0.17, 0.17, DARKWOOD, tone(0.1), segs=8, cap_slot=ENDGRAIN)
        y += 0.32
    door(m, hd + 0.18, 1.5, 2.2)
    _gable_roof(m, hw, hd, eave, ridge)
    _gable_wall(m, hw, hd + 0.2, eave, ridge, DARKWOOD, 0.95)
    for x in (-1.8, -0.9, 0.9, 1.8):
        h = (ridge - eave - 0.4) * (1 - abs(x) / (hw + 0.2))
        m.box((x, eave + h / 2, hd + 0.23), (0.07, h / 2, 0.03), WOOD, tone(0.1))
    for s in (-1, 1):
        base = V(s * (hw + 0.4), eave - 0.15, hd + 0.38)
        m.tube(base, V(0, ridge + 0.05, hd + 0.38), 0.13, 0.13, WOOD, segs=6)
        sweep(m, [V(0, ridge - 0.05, hd + 0.4), V(s * 0.55, ridge + 0.75, hd + 0.4), V(s * 0.6, ridge + 1.3, hd + 0.4),
                  V(s * 0.3, ridge + 1.75, hd + 0.4)], 0.16, 0.02, SACK, 1.4)
        _pelt(m, s * 2.0, 2.45, hd + 0.34, 1.15, 1.85)
        x = s * 1.12
        m.tube(V(x, 0, hd + 0.55), V(x, 2.0, hd + 0.55), 0.17, 0.15, DARKWOOD, segs=8)
        _wolf_head(m, (x, 2.3, hd + 0.6), 1.0, STONE, 0.95)
    _wolf_head(m, (0, 3.85, hd + 0.5), 1.9, STONE, 1.3)
    _cloth(m, 0, 2.95, hd + 0.5, 0.75, 0.5)
    _ground_steps(m, hw, hd, 0.8)
    return m


def _wing(m, x, y, z, s, span, rise):
    """A spread wing of long feathers, root at (x, y), going out to the s side."""
    for i in range(8):
        k = i / 7
        root = V(x + s * span * 0.62 * k, y + rise * k * 0.8, z + 0.02 * i)
        tip = root + V(s * (0.25 + span * 0.55 * k), -1.25 + 1.45 * k * k + rise * 0.2 * k, 0)
        side = V(-(tip - root).y, (tip - root).x, 0).normalized() * 0.15
        m.face([root + side, root.lerp(tip, 0.75) + side * 0.8, tip, root.lerp(tip, 0.7) - side, root - side], SACK, 1.35 + 0.15 * (i % 2))
    m.tube(V(x, y, z + 0.2), V(x + s * span * 0.62, y + rise * 0.8, z + 0.2), 0.14, 0.07, SACK, 1.55, segs=7)


def ch_wing():
    """The Far Wing: a pale timber hall on a stone foot, wings spread over the door, a lookout tower with a roost."""
    m = Model()
    hw, hd, eave, ridge = 2.7, 1.9, 3.0, 4.9
    walls(m, hw, hd, 0, 1.0, gaps=[(-0.65, 0.65, 0, 1.0)], slot=STONE)
    framed_box(m, hw, hd, 1.0, eave, 4)
    arch_door(m, 0, hd + 0.12, 1.3, 2.2)
    for x in (-1.8, 1.8):
        cross_window(m, x, 2.0, hd + 0.1, 0.55, 0.75, shutters=True)
    _gable_roof(m, hw, hd, eave, ridge, rows=8)
    _gable_wall(m, hw, hd + 0.2, eave, ridge, CANVAS, 1.1)
    for s in (-1, 1):
        _wing(m, s * 0.15, 3.35, hd + 0.55, s, 4.2, 1.9)
    m.rock(V(0, 3.45, hd + 0.75), 0.34, SACK, 1.6, 1.15, seed=3)
    m.rock(V(0, 3.86, hd + 0.86), 0.19, SACK, 1.65, 1.0, seed=4)
    m.lathe(V(0, 3.8, hd + 1.04), [(0.07, 0), (0.01, -0.3)], FLAME, 0.9, segs=5, smooth=False)
    # The tower: four posts, a platform, a little roof and a long pennant.
    tx, tz = -2.3, -1.3
    for dx in (-0.6, 0.6):
        for dz in (-0.6, 0.6):
            m.tube(V(tx + dx, 0, tz + dz), V(tx + dx * 0.85, 7.3, tz + dz * 0.85), 0.11, 0.1, DARKWOOD, segs=6)
    for y in (4.6, 5.9):
        m.box((tx, y, tz + 0.58), (0.62, 0.05, 0.04), WOOD)
    m.box((tx, 6.15, tz), (0.95, 0.08, 0.95), WOOD)
    for dx in (-0.9, 0.9):
        m.box((tx + dx, 6.55, tz), (0.04, 0.04, 0.95), WOOD)
    m.box((tx, 6.55, tz + 0.9), (0.95, 0.04, 0.04), WOOD)
    cone(m, (tx, 7.3, tz), 1.2, 1.5, 8, 5)
    m.tube(V(tx, 8.7, tz), V(tx, 9.8, tz), 0.04, 0.03, IRON, segs=5)
    m.face([V(tx, 9.8, tz), V(tx + 2.2, 9.45, tz), V(tx + 1.5, 9.35, tz), V(tx + 2.0, 9.05, tz), V(tx, 9.2, tz)], CLOTH, 1.2)
    _ground_steps(m, hw, hd, 1.1)
    return m


def _shell(m, x, y, z, r, pearl=True):
    """A scallop: fanned ribs of pale stone, a pearl at the hinge."""
    n = 9
    for i in range(n):
        a0, a1 = math.pi * i / n, math.pi * (i + 1) / n
        am = (a0 + a1) / 2
        hinge = V(x, y, z)
        P = lambda a, k, dz: V(x + math.cos(a) * r * k, y + math.sin(a) * r * k, z + dz)
        m.face([hinge, P(a0, 1.0, 0), P(am, 1.14, 0.16)], STONE, 1.75)
        m.face([hinge, P(am, 1.14, 0.16), P(a1, 1.0, 0)], STONE, 1.3)
    for s in (-1, 1):
        m.box((x + s * r * 0.22, y - 0.06, z + 0.06), (r * 0.2, 0.09, 0.07), STONE, 1.6)
    if pearl:
        m.rock(V(x, y + r * 0.16, z + 0.3), r * 0.2, SACK, 1.9, 1.0, seed=2)


def ch_pearl():
    """The Pearl Company: a white stone house with an arcade, a great shell over it, domed turrets set with pearls."""
    m = Model()
    hw, hd, eave = 2.7, 1.9, 3.3
    walls(m, hw, hd, 0, eave, gaps=[(-0.7, 0.7, 0, 2.4)], slot=STONE)
    for f in list(m.bm.faces):
        f[m.tone] *= 1.55
    arch_door(m, 0, hd + 0.12, 1.4, 2.4)
    for x in (-1.75, 1.75):
        cross_window(m, x, 1.85, hd + 0.11, 0.55, 1.0)
    m.box((0, eave + 0.1, 0), (hw + 0.15, 0.14, hd + 0.15), STONE, 1.7)
    _gable_roof(m, hw - 0.35, hd - 0.3, eave + 0.2, 4.7, rows=6)
    _shell(m, 0, eave + 0.2, hd + 0.2, 1.75)
    for s in (-1, 1):
        x = s * (hw + 0.15)
        sub = Model()
        drum(sub, (x, 0, hd - 0.1), 0.6, 0, 4.3, segs=14, slits=True)
        for f in sub.bm.faces:
            if f[sub.slot] == STONE:
                f[sub.tone] *= 1.55
        merge(m, sub, Matrix.Identity(4))
        m.lathe(V(x, 4.3, hd - 0.1), [(0.74, 0), (0.7, 0.15), (0.62, 0.55), (0.38, 0.92), (0.08, 1.15)], ROOF, 1.1, segs=14)
        m.rock(V(x, 5.62, hd - 0.1), 0.2, SACK, 1.9, 1.0, seed=5)
        _cloth(m, x, 3.3, hd + 0.56, 0.55, 1.5)
    _ground_steps(m, hw, hd, 1.5)
    return m


def _ch_lit(*quads):
    def build():
        m = Model()
        for q in quads:
            glow_quad(m, *q)
        return m
    return build


MODELS.update({
    "ch_pyre": (ch_pyre, True), "ch_pyre_lit": (_ch_lit((-2.2, 1.9, 2.25, 0.3, 1.2), (2.2, 1.9, 2.25, 0.3, 1.2)), False),
    "ch_wolf": (ch_wolf, True), "ch_wolf_lit": (_ch_lit((0, 1.1, 2.34, 1.1, 1.9)), False),
    "ch_wing": (ch_wing, True), "ch_wing_lit": (_ch_lit((-1.8, 2.0, 2.04, 0.5, 0.7), (1.8, 2.0, 2.04, 0.5, 0.7)), False),
    "ch_pearl": (ch_pearl, True), "ch_pearl_lit": (_ch_lit((-1.75, 1.85, 2.04, 0.5, 0.95), (1.75, 1.85, 2.04, 0.5, 0.95)), False),
})

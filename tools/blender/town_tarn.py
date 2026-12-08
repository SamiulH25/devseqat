"""The Tarn settlement models: the Chapter's grey dressed stone under dark slate, buttresses, narrow lancets, bells and the
ashen sun. Austere: no gold. Run by town_models.py after the others, whose helpers it uses. STONE is the grey; ROOF is slate."""

PALE = 1.35  # STONE at this tone: the dressed quoins and copings


def lancet(m, x, y, z, w=0.28, h=0.9):
    """A narrow pointed window in a pale surround; y is its middle."""
    r = w / 2
    top = y + h / 2 - r
    pts = [V(x - r, y - h / 2, z + 0.01), V(x + r, y - h / 2, z + 0.01), V(x + r, top, z + 0.01), V(x, top + r * 1.7, z + 0.01), V(x - r, top, z + 0.01)]
    m.face(pts, LINING, 1.15)
    for s in (-1, 1):
        m.box((x + s * (r + 0.05), (y - h / 2 + top) / 2, z + 0.03), (0.05, (top - y + h / 2) / 2, 0.05), STONE, PALE)
        m.tube(V(x + s * (r + 0.06), top, z + 0.05), V(x, top + r * 1.7 + 0.08, z + 0.05), 0.05, 0.05, STONE, PALE, segs=5)
    m.box((x, y - h / 2 - 0.04, z + 0.05), (r + 0.13, 0.04, 0.08), STONE, PALE)
    m.box((x, (y - h / 2 + top) / 2, z + 0.02), (0.012, (top - y + h / 2) / 2, 0.01), IRON, 1.0)


def porch(m, x, z, w, h):
    """A pointed doorway of dark iron-bound oak."""
    r = w / 2
    spring = h - r * 1.1
    pts = [V(x - r, 0, z + 0.01), V(x + r, 0, z + 0.01), V(x + r, spring, z + 0.01), V(x + r * 0.55, spring + r * 0.75, z + 0.01), V(x, h, z + 0.01),
           V(x - r * 0.55, spring + r * 0.75, z + 0.01), V(x - r, spring, z + 0.01)]
    m.face(pts, DARKWOOD, 1.1)
    for i in range(1, 6):
        a = x - r + i * w / 6
        m.box((a, spring / 2, z + 0.025), (0.008, spring / 2, 0.01), LINING, 1.0)
    for k in (0.2, 0.55):
        m.box((x, h * k, z + 0.04), (r * 0.9, 0.035, 0.012), IRON, 1.2)
    for a, b in zip(pts[1:], pts[2:]):
        m.tube(a + V(0.0, 0, 0.05), b + V(0, 0, 0.05), 0.09, 0.09, STONE, PALE, segs=6)
    m.tube(pts[-1] + V(0, 0, 0.05), pts[0] + V(0, 0, 0.05), 0.09, 0.09, STONE, PALE, segs=6)


def buttress(m, x, z, h, w=0.34, d=0.45):
    """A stepped buttress standing out from a face at z."""
    for k, (top, depth) in enumerate(((0.45, 1.0), (0.78, 0.68), (1.0, 0.38))):
        y0 = h * (0 if k == 0 else (0.45, 0.78)[k - 1])
        y1 = h * top
        ashlar(m, (x, (y0 + y1) / 2, z + d * depth / 2), (w / 2, (y1 - y0) / 2, d * depth / 2), STONE, 1.05)
        m.face([V(x - w / 2 - 0.02, y1, z + d * depth + 0.02), V(x + w / 2 + 0.02, y1, z + d * depth + 0.02), V(x + w / 2 + 0.02, y1 + 0.18, z), V(x - w / 2 - 0.02, y1 + 0.18, z)], STONE, PALE)


def quoins(m, hw, hd, y0, y1):
    y, k = y0, 0
    while y < y1 - 0.05:
        w = 0.42 if k % 2 else 0.28
        for s in (-1, 1):
            ashlar(m, (s * (hw - w / 2 + 0.06), y + 0.14, hd + 0.07), (w / 2, 0.13, 0.05), STONE, PALE * tone(0.06))
        y += 0.3
        k += 1


def grey_box(m, hw, hd, y0, y1, gaps=()):
    walls(m, hw, hd, y0, y1, gaps)
    quoins(m, hw, hd, y0, y1)
    m.box((0, y1 + 0.03, 0), (hw + 0.14, 0.07, hd + 0.14), STONE, PALE)


def slate(m, hw, hd, y, rise, rows=11):
    """A steep slate roof along x with stone gables and a cross-less ridge."""
    slates(m, -hw, hw, y, y + rise, hd + 0.2, rows=rows)
    for s in (-1, 1):
        stone_gable(m, s * (hw - 0.02), y, y + rise - 0.05, hd, s)
        m.tube(V(s * (hw + 0.05), y + 0.05, hd + 0.15), V(s * (hw + 0.05), y + rise + 0.08, 0), 0.07, 0.07, STONE, PALE, segs=5)
        m.tube(V(s * (hw + 0.05), y + 0.05, -hd - 0.15), V(s * (hw + 0.05), y + rise + 0.08, 0), 0.07, 0.07, STONE, PALE, segs=5)


def sun(m, c, r, slot=STEEL, t=1.0):
    """The ashen sun: a pale disc with eight long rays and eight short."""
    c = Vector(c)
    m.face([c + V(math.cos(i / 20 * math.tau) * r * 0.45, math.sin(i / 20 * math.tau) * r * 0.45, 0.02) for i in range(20)], slot, t)
    for i in range(16):
        a = i / 16 * math.tau
        reach = r if i % 2 == 0 else r * 0.72
        side = V(-math.sin(a), math.cos(a), 0) * r * 0.09
        out = V(math.cos(a), math.sin(a), 0)
        m.face([c + out * r * 0.5 - side, c + out * reach, c + out * r * 0.5 + side], slot, t)


def long_banner(m, x, y, z, w=0.5, h=1.7):
    m.tube(V(x - w / 2 - 0.08, y, z + 0.06), V(x + w / 2 + 0.08, y, z + 0.06), 0.025, 0.025, IRON, 1.2, segs=6)
    m.face([V(x - w / 2, y - h + 0.2, z + 0.07), V(x, y - h, z + 0.07), V(x + w / 2, y - h + 0.2, z + 0.07), V(x + w / 2, y, z + 0.07), V(x - w / 2, y, z + 0.07)], CLOTH, 1.05)
    sun(m, (x, y - h * 0.35, z + 0.08), w * 0.42, CANVAS, 1.25)


def bellcote(m, c, hw, h=1.0, rise=0.8):
    """An open bell stage and its steep cap."""
    c = Vector(c)
    for sx in (-1, 1):
        for sz in (-1, 1):
            m.box(c + V(sx * (hw - 0.1), h / 2, sz * (hw - 0.1)), (0.1, h / 2, 0.1), STONE, 1.1)
    m.box(c + V(0, h + 0.06, 0), (hw + 0.08, 0.07, hw + 0.08), STONE, PALE)
    m.lathe(c + V(0, h * 0.3, 0), [(hw * 0.52, 0), (hw * 0.38, hw * 0.2), (hw * 0.28, hw * 0.62), (0.03, hw * 0.75)], IRON, 1.5, segs=10)
    cone(m, c + V(0, h + 0.12, 0), hw * 1.35, rise, segs=8, rings=6)


def snow_logs(m, x, z, n=4):
    for k in range(n):
        for i in range(n - k):
            m.tube(V(x - 0.5, 0.11 + k * 0.19, z - 0.3 + i * 0.22 + k * 0.11), V(x + 0.5, 0.11 + k * 0.19, z - 0.3 + i * 0.22 + k * 0.11), 0.105, 0.105, WOOD, tone(0.2), segs=7)


# ---------------------------------------------------------------- town and castle

def tn_house():
    m = Model()
    hw, hd = 1.6, 1.75
    grey_box(m, hw, hd, 0, 2.8, gaps=[(-0.5, 0.5, 0, 1.7)])
    porch(m, 0, hd + 0.09, 0.9, 1.7)
    for x in (-1.0, 1.0):
        lancet(m, x, 1.15, hd + 0.1, 0.26, 0.75)
    for x in (-0.65, 0.65):
        lancet(m, x, 2.2, hd + 0.1, 0.3, 0.7)
    sub = Model()
    slate(sub, hd, hw, 2.85, 2.0)
    merge(m, sub, Matrix.Rotation(-math.pi / 2, 4, 'Y'))
    lancet(m, 0, 3.55, hd + 0.1, 0.26, 0.6)
    chimney(m, -0.9, -0.6, 3.3, 5.0)
    return m


def tn_house_lit():
    m = Model()
    for x in (-1.0, 1.0):
        glow_quad(m, x, 1.1, 1.875, 0.22, 0.62)
    for x in (-0.65, 0.65):
        glow_quad(m, x, 2.15, 1.875, 0.26, 0.58)
    return m


def tn_hospice():
    """The pilgrims' hospice: an arcade along the front, a floor of lancets above, the sign of the sun."""
    m = Model()
    hw, hd = 4.25, 2.0
    sub = Model()
    walls(sub, hw, 1.4, 0, 2.15)
    merge(m, sub, Matrix.Translation((0, 0, -0.55)))
    porch(m, 0, 0.97, 1.2, 1.85)
    for x in (-3.0, -1.6, 1.6, 3.0):
        lancet(m, x, 1.1, 0.95, 0.34, 0.9)
    w = hw * 2 / 5
    for i in range(6):
        x = -hw + i * w
        ashlar(m, (x, 0.7, hd - 0.15), (0.17, 0.7, 0.17), STONE, 1.1)
        ashlar(m, (x, 1.45, hd - 0.15), (0.24, 0.07, 0.23), STONE, PALE)
    for i in range(5):
        cx = -hw + (i + 0.5) * w
        arch_ring(m, cx, 1.45, hd - 0.12, w / 2 - 0.2, 0.3, 0.18, 11)
    masonry(m, -hw, hw, 2.2, 2.5, hd - 0.15, 0.3, 0.3, 0.6)
    sub = Model()
    grey_box(sub, hw, hd - 0.1, 2.5, 3.6)
    merge(m, sub, Matrix.Identity(4))
    for x in (-3.4, -1.7, 0, 1.7, 3.4):
        lancet(m, x, 3.05, hd - 0.02, 0.32, 0.72)
    slate(m, hw, hd, 3.65, 1.7)
    for x in (-2.1, 2.1):
        dormer(m, x, 3.95, 1.75, 0.65)
    chimney(m, -3.3, -0.5, 4.2, 5.9)
    chimney(m, 3.3, -0.5, 4.2, 5.9)
    m.tube(V(1.7, 2.45, hd), V(1.7, 2.45, hd + 0.95), 0.03, 0.03, IRON, segs=6)
    m.rope(V(1.7, 2.45, hd + 0.7), V(1.7, 2.2, hd + 0.7))
    s = Model()
    s.box((0, 0, 0), (0.34, 0.34, 0.025), DARKWOOD, 1.4, bevel=0.03)
    sun(s, (0, 0, 0.03), 0.3, CANVAS, 1.3)
    merge(m, s, Matrix.Translation((1.7, 1.86, hd + 0.7)) @ Matrix.Rotation(math.pi / 2, 4, 'Y'))
    for x in (-3.6, 3.7):
        cm.barrel(m, (x, 0, hd + 0.45), 0.75, 0.24)
    for s_ in (-1, 1):
        m.box((s_ * 1.7, 0.4, 1.3), (0.6, 0.05, 0.18), WOOD)
        for dx in (-0.45, 0.45):
            m.box((s_ * 1.7 + dx, 0.19, 1.3), (0.05, 0.19, 0.15), DARKWOOD)
    return m


def tn_hospice_lit():
    m = Model()
    for x in (-3.0, -1.6, 1.6, 3.0):
        glow_quad(m, x, 1.05, 0.975, 0.3, 0.75)
    for x in (-3.4, -1.7, 1.7, 3.4):
        glow_quad(m, x, 3.0, 2.005, 0.28, 0.6)
    glow_quad(m, 0, 0.85, 0.995, 0.7, 1.4)
    return m


def tn_chapterhall():
    """The knights' hall: buttressed, lancets between, the brothers' shields over the door."""
    m = Model()
    hw, hd = 2.4, 1.45
    grey_box(m, hw, hd, 0, 3.1, gaps=[(-0.75, 0.75, 0, 2.15)])
    porch(m, 0, hd + 0.09, 1.4, 2.15)
    for s in (-1, 1):
        lancet(m, s * 1.55, 1.75, hd + 0.1, 0.34, 1.35)
        buttress(m, s * 0.98, hd + 0.08, 2.7, 0.3, 0.42)
        buttress(m, s * 2.2, hd + 0.08, 2.7, 0.36, 0.5)
    slate(m, hw, hd, 3.15, 1.75)
    sun(m, (0, 2.7, hd + 0.14), 0.42, CANVAS, 1.25)
    sub = Model()
    walls(sub, 0.45, 0.45, 0, 1.2)
    bellcote(sub, (0, 1.2, 0), 0.45, 0.7, 0.7)
    merge(m, sub, Matrix.Translation((-1.5, 3.9, 0)))
    for s in (-1, 1):
        heater(m, (s * 1.55, 2.75, hd + 0.12), 0.24, CLOTH, CANVAS)
        for i in range(3):
            cm.spear(m, (s * (1.4 + 0.13 * i), 0.02, hd + 0.95), (s * (1.45 + 0.13 * i), 2.2 + 0.07 * i, hd + 0.55), tone(0.2))
    return m


def tn_chapterhall_lit():
    m = Model()
    for x in (-1.55, 1.55):
        glow_quad(m, x, 1.7, 1.575, 0.3, 1.2)
    glow_quad(m, 0, 0.9, 1.585, 0.8, 1.6)
    return m


def tn_commandery():
    """The commandery: a buttressed hall on its rock, the great gable with the sun, the bell tower and a round stair turret."""
    m = Model()
    hw, hd, base = 4.0, 2.2, 0.9
    for i in range(-4, 5):
        m.rock((i * 1.0, 0.3, hd), 0.58, STONE, tone(0.12) * 0.9, 0.85, seed=i + 31)
    m.box((0, base / 2, 0), (hw, base / 2, hd - 0.1), STONE, 0.7)
    b = Model()
    grey_box(b, hw - 0.4, hd, 0, 3.8, gaps=[(-0.85, 0.85, 0, 2.45)])
    porch(b, 0, hd + 0.09, 1.65, 2.45)
    for s in (-1, 1):
        for x in (1.75, 2.7):
            lancet(b, s * x, 2.0, hd + 0.1, 0.36, 1.7)
        for x in (1.2, 2.22, 3.3):
            buttress(b, s * x, hd + 0.08, 3.4, 0.28, 0.45)
    slate(b, hw - 0.4, hd, 3.85, 2.1)
    gable = Model()
    stone_y = 3.85
    while stone_y < 6.05:
        w = 1.7 * (1 - (stone_y - 3.85) / 2.35)
        masonry(gable, -w, w, stone_y, stone_y + 0.28, 0, 0.3, 0.28, 0.55)
        stone_y += 0.28
    for s in (-1, 1):
        gable.tube(V(s * 1.8, 3.85, 0.1), V(0, 6.3, 0.1), 0.11, 0.11, STONE, PALE, segs=6)
    c = V(0, 4.7, 0.17)
    gable.face([c + V(math.cos(i / 24 * math.tau) * 0.68, math.sin(i / 24 * math.tau) * 0.68, 0) for i in range(24)], LINING, 1.2)
    sweep(gable, [c + V(math.cos(i / 24 * math.tau) * 0.7, math.sin(i / 24 * math.tau) * 0.7, 0.03) for i in range(25)], 0.08, 0.08, STONE, PALE)
    sun(gable, c + V(0, 0, 0.02), 0.62, STEEL, 1.1)
    merge(b, gable, Matrix.Translation((0, 0, hd + 0.05)))
    tower = Model()
    grey_box(tower, 0.95, 0.95, 0, 6.4)
    for y in (2.2, 4.4):
        lancet(tower, 0, y, 1.05, 0.34, 1.0)
    long_banner(tower, 0, 3.7, 1.1, 0.7, 1.5)
    bellcote(tower, (0, 6.5, 0), 0.95, 1.3, 1.9)
    merge(b, tower, Matrix.Translation((-3.8, -base, 1.0)))
    turret = Model()
    drum(turret, (0, 0, 0), 0.85, 0, 6.0, segs=14)
    merlons(turret, (0, 0, 0), 0.85, 5.9, 8)
    cone(turret, (0, 6.35, 0), 0.9, 1.9, 14)
    long_banner(turret, 0, 4.4, 0.85, 0.55, 1.5)
    merge(b, turret, Matrix.Translation((3.9, -base, 1.1)))
    merge(m, b, Matrix.Translation((0, base, 0)))
    for i in range(5):
        y = base - (i + 1) * base / 5
        m.box((0, y / 2 + 0.05, hd + 0.4 + i * 0.32), (1.15 + i * 0.12, y / 2 + 0.05, 0.18), STONE, 1.2 * tone(0.08))
    return m


def tn_commandery_lit():
    m = Model()
    for s in (-1, 1):
        for x in (1.75, 2.7):
            glow_quad(m, s * x, 2.85, 2.325, 0.3, 1.5)
    glow_quad(m, 0, 2.0, 2.325, 1.0, 1.9)
    glow_quad(m, 0, 5.6, 2.5, 0.5, 0.5)
    return m


def tn_wall():
    """Four metres of pass wall: tall, on a battered foot, with corbelled merlons."""
    m = Model()
    masonry(m, -2.0, 2.0, 0, 2.8, 0, 0.55, 0.35, 0.7)
    m.face([V(-2.0, 0, 0.62), V(2.0, 0, 0.62), V(2.0, 0.9, 0.28), V(-2.0, 0.9, 0.28)], STONE, 0.9)
    for i in range(9):
        m.box((-1.75 + i * 0.44, 2.78, 0.34), (0.08, 0.11, 0.12), STONE, 0.95)
    m.box((0, 2.95, 0.12), (2.0, 0.07, 0.36), STONE, PALE)
    for x in (-1.5, -0.5, 0.5, 1.5):
        m.box((x, 3.32, 0.28), (0.3, 0.3, 0.13), STONE, tone(0.1))
        m.box((x, 3.66, 0.28), (0.34, 0.04, 0.17), STONE, PALE)
        m.box((x, 3.32, 0.42), (0.035, 0.17, 0.01), LINING, 1.0)
    return m


def tn_tower():
    m = Model()
    grey_box(m, 1.15, 1.15, 0, 4.85)
    for y in (1.8, 3.5):
        lancet(m, 0, y, 1.25, 0.26, 0.8)
    for s in (-1, 1):
        buttress(m, s * 0.85, 1.22, 3.2, 0.3, 0.35)
    for x in (-0.95, 0, 0.95):
        for z in (-1.15, 1.15):
            m.box((x, 5.18, z), (0.24, 0.25, 0.1), STONE, tone(0.1))
    for sx in (-1, 1):
        for sz in (-1, 1):
            m.box((sx * 1.05, 6.0, sz * 1.05), (0.09, 1.05, 0.09), DARKWOOD, 1.2)
    cone(m, (0, 7.0, 0), 1.75, 2.1, segs=4 * 3, rings=7)
    return m


def tn_passgate():
    """The gate of the pass: two square towers, a pointed arch and the sun over the way."""
    m = Model()
    for s in (-1, 1):
        sub = Model()
        grey_box(sub, 0.75, 0.75, 0, 4.7)
        for x in (-0.5, 0.5):
            for z in (-0.75, 0.75):
                sub.box((x, 5.05, z), (0.22, 0.27, 0.09), STONE, tone(0.1))
        long_banner(sub, 0, 3.8, 0.85, 0.55, 2.1)
        merge(m, sub, Matrix.Translation((s * 2.6, 0, 0)))
        for i in range(6):
            m.box((s * (1.82 - 0.04 * i), 1.35, -0.3 - i * 0.27), (0.06, 1.3, 0.125), DARKWOOD, 1.3 * tone(0.16))
    masonry(m, -1.85, 1.85, 3.15, 4.1, 0, 0.65)
    for s in (-1, 1):
        sweep(m, [V(s * 1.8 * (1 - k / 8), 1.9 + 1.25 * math.sin(k / 8 * math.pi / 2), 0.36) for k in range(9)], 0.14, 0.14, STONE, PALE)
    m.box((0, 4.18, 0), (1.85, 0.08, 0.42), STONE, PALE)
    for x in (-1.35, -0.45, 0.45, 1.35):
        m.box((x, 4.52, 0.22), (0.27, 0.27, 0.12), STONE, tone(0.1))
    sun(m, (0, 3.68, 0.36), 0.42, STEEL, 1.15)
    return m


def tn_chapterhouse():
    """Behind the roofs: the great chapter house, its bell tower, and the crags of the pass."""
    m = Model()
    for x, y, z, r in ((-6.5, 0.5, -2.0, 3.0), (-4.2, 0.2, -2.6, 2.2), (5.8, 0.6, -2.2, 3.4), (3.6, 0.2, -2.8, 2.0)):
        m.rock((x, y, z), r, STONE, 0.85, 1.35, seed=int(x * 7) % 90)
    nave = Model()
    grey_box(nave, 2.6, 1.5, 0, 5.0)
    for x in (-1.7, -0.6, 0.6, 1.7):
        lancet(nave, x, 3.0, 1.6, 0.42, 2.4)
    for x in (-2.35, -1.15, 0, 1.15, 2.35):
        buttress(nave, x, 1.58, 4.6, 0.3, 0.6)
    slate(nave, 2.6, 1.5, 5.05, 2.0)
    merge(m, nave, Matrix.Translation((0.8, 0, 0)))
    t = Model()
    grey_box(t, 1.15, 1.15, 0, 9.0)
    for y in (3.0, 6.4):
        for x in (-0.4, 0.4):
            lancet(t, x, y, 1.25, 0.34, 1.7)
    bellcote(t, (0, 9.1, 0), 1.15, 1.7, 3.6)
    merge(m, t, Matrix.Translation((-2.6, 0, 0)))
    return m


def tn_well():
    """A covered well: a stone drum, four posts and a slate cap with a small bell."""
    m = Model()
    drum(m, (0, 0, 0), 0.8, 0, 0.75, segs=12, slits=False)
    m.lathe(V(0, 0.75, 0), [(0.62, 0), (0.88, 0), (0.88, 0.1), (0.62, 0.1)], STONE, PALE, segs=12, smooth=False)
    m.lathe(V(0, 0.55, 0), [(0.65, 0), (0.0, 0)], LINING, 1.0, segs=12, smooth=False)
    for sx in (-1, 1):
        for sz in (-1, 1):
            m.box((sx * 0.6, 1.4, sz * 0.6), (0.055, 0.65, 0.055), DARKWOOD, 1.3)
    cone(m, (0, 2.05, 0), 1.0, 0.95, 8, 5)
    m.rope(V(0, 2.1, 0), V(0, 1.15, 0))
    m.lathe(V(0, 0.92, 0), [(0.13, 0), (0.16, 0.26)], WOOD, segs=10)
    return m


def tn_sunpillar():
    """The ashen sun on its pillar, candles at the foot."""
    m = Model()
    for i, r in enumerate((0.75, 0.55)):
        m.box((0, 0.11 + i * 0.22, 0), (r, 0.11, r * 0.8), STONE, tone(0.1), bevel=0.03)
    m.box((0, 1.3, 0), (0.17, 0.88, 0.15), STONE, 1.1, bevel=0.05)
    m.box((0, 2.22, 0), (0.28, 0.06, 0.2), STONE, PALE)
    d = Model()
    d.face([V(math.cos(i / 20 * math.tau) * 0.34, math.sin(i / 20 * math.tau) * 0.34, 0) for i in range(20)], STONE, 0.9)
    sun(d, (0, 0, 0), 0.58, STEEL, 1.15)
    merge(m, d, Matrix.Translation((0, 2.82, 0.03)))
    for x in (-0.4, -0.22, 0.28, 0.45):
        m.tube(V(x, 0.44, 0.35), V(x, 0.44 + 0.12 + rng.random() * 0.12, 0.35), 0.035, 0.032, CANVAS, 1.2, segs=6)
    return m


def tn_flags():
    """Four metres of great grey slabs, worn, between low kerbs."""
    m = Model()
    for row in range(5):
        x = -1.45
        while x < 1.4:
            w = min(1.45 - x, 0.7 + rng.random() * 0.5)
            ashlar(m, (x + w / 2, 0.012, -1.6 + row * 0.8), (w / 2 - 0.018, 0.022 + rng.random() * 0.008, 0.38), STONE, 0.9 * tone(0.18))
            x += w
    for s in (-1, 1):
        for i in range(4):
            ashlar(m, (s * 1.64, 0.05, -1.5 + i * 1.0), (0.14, 0.06, 0.49), STONE, PALE * tone(0.08))
    return m


# ---------------------------------------------------------------- the pass village

def tn_croft():
    """A low stone croft under slate, its winter wood against the wall."""
    m = Model()
    hw, hd = 2.1, 1.35
    walls(m, hw, hd, 0, 1.75, gaps=[(-0.1, 0.9, 0, 1.5)])
    quoins(m, hw, hd, 0, 1.75)
    porch(m, 0.4, hd + 0.09, 0.85, 1.5)
    lancet(m, 1.5, 1.0, hd + 0.1, 0.28, 0.6)
    slate(m, hw, hd, 1.75, 1.4, rows=8)
    chimney(m, -1.4, -0.3, 2.2, 3.5)
    snow_logs(m, -1.2, hd + 0.5)
    return m


def tn_croft_lit():
    m = Model()
    glow_quad(m, 1.5, 0.95, 1.475, 0.24, 0.5)
    return m


def tn_priory():
    """The village priory: a long buttressed house, lancets and a bellcote at its crown."""
    m = Model()
    hw, hd = 3.4, 1.65
    grey_box(m, hw, hd, 0, 2.7, gaps=[(-0.65, 0.65, 0, 1.95)])
    porch(m, 0, hd + 0.09, 1.2, 1.95)
    for s in (-1, 1):
        for x in (1.45, 2.5):
            lancet(m, s * x, 1.45, hd + 0.1, 0.34, 1.2)
        for x in (0.95, 1.98, 3.15):
            buttress(m, s * x, hd + 0.08, 2.35, 0.26, 0.4)
    slate(m, hw, hd, 2.75, 1.7)
    sun(m, (0, 2.35, hd + 0.14), 0.34, CANVAS, 1.25)
    sub = Model()
    walls(sub, 0.42, 0.42, 0, 1.0)
    bellcote(sub, (0, 1.0, 0), 0.42, 0.65, 0.8)
    merge(m, sub, Matrix.Translation((0, 3.7, 0)))
    return m


def tn_priory_lit():
    m = Model()
    for s in (-1, 1):
        for x in (1.45, 2.5):
            glow_quad(m, s * x, 1.4, 1.775, 0.3, 1.0)
    glow_quad(m, 0, 0.85, 1.785, 0.7, 1.4)
    return m


def tn_stonebarn():
    """An open stone barn: piers, slate, fodder, sacks and the winter's wood."""
    m = Model()
    for x in (-2.4, 0, 2.4):
        ashlar(m, (x, 1.0, 1.2), (0.2, 1.0, 0.2), STONE, 1.05)
    masonry(m, -2.5, 2.5, 0, 2.05, -1.3, 0.28, 0.3, 0.6)
    for s in (-1, 1):
        sub = Model()
        masonry(sub, -1.3, 1.3, 0, 2.05, 0, 0.28, 0.3, 0.6)
        merge(m, sub, Matrix.Translation((s * 2.4, 0, 0)) @ Matrix.Rotation(math.pi / 2, 4, 'Y'))
    m.box((0, 2.08, 1.2), (2.6, 0.09, 0.1), DARKWOOD, 1.2)
    slates(m, -2.7, 2.7, 2.05, 3.3, 1.7, rows=8)
    for s in (-1, 1):
        stone_gable(m, s * 2.4, 2.05, 3.2, 1.3, s)
    for x, y, z in ((-1.7, 0.28, -0.5), (-0.9, 0.28, -0.7), (-1.35, 0.8, -0.65)):
        m.box((x, y, z), (0.4, 0.27, 0.42), ENDGRAIN, tone(0.15), bevel=0.09)
    snow_logs(m, 1.5, -0.5)
    cm.sack(m, (0.4, 0, -0.3), 0.6, 0.26)
    cm.barrel(m, (2.0, 0, 0.5), 0.7, 0.23)
    return m


def tn_hives():
    """The brothers' straw bee skeps on a bench."""
    m = Model()
    m.box((0, 0.45, 0), (1.8, 0.05, 0.32), WOOD)
    for x in (-1.6, 0, 1.6):
        m.box((x, 0.2, 0), (0.07, 0.2, 0.28), STONE, 1.0)
    for x in (-1.3, -0.45, 0.45, 1.3):
        m.lathe(V(x, 0.5, 0), [(0.3, 0), (0.33, 0.2), (0.27, 0.4), (0.14, 0.52), (0.03, 0.57)], SACK, 1.1, segs=12, smooth=False)
        for k in (0.1, 0.22, 0.34):
            sweep(m, [V(x + math.cos(i / 12 * math.tau) * (0.34 - k * 0.15), 0.5 + k, math.sin(i / 12 * math.tau) * (0.34 - k * 0.15)) for i in range(13)], 0.018, 0.018, ENDGRAIN, 0.9, segs=4)
        m.box((x, 0.56, 0.32), (0.06, 0.045, 0.02), LINING, 1.0)
    return m


MODELS.update({
    "tn_house": (tn_house, True), "tn_house_lit": (tn_house_lit, False), "tn_hospice": (tn_hospice, True), "tn_hospice_lit": (tn_hospice_lit, False),
    "tn_chapterhall": (tn_chapterhall, True), "tn_chapterhall_lit": (tn_chapterhall_lit, False), "tn_commandery": (tn_commandery, True), "tn_commandery_lit": (tn_commandery_lit, False),
    "tn_wall": (tn_wall, True), "tn_tower": (tn_tower, True), "tn_passgate": (tn_passgate, True), "tn_chapterhouse": (tn_chapterhouse, True),
    "tn_well": (tn_well, True), "tn_sunpillar": (tn_sunpillar, True), "tn_flags": (tn_flags, False),
    "tn_croft": (tn_croft, True), "tn_croft_lit": (tn_croft_lit, False), "tn_priory": (tn_priory, True), "tn_priory_lit": (tn_priory_lit, False),
    "tn_stonebarn": (tn_stonebarn, True), "tn_hives": (tn_hives, True),
})

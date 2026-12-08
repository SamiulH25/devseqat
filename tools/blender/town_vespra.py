"""The Vespra settlement models: ochre stucco, brick with swallowtail battlements, low terracotta roofs, arcades and bell towers.
Run by town_models.py after town_azure.py, whose helpers it uses. CANVAS is the stucco; ROOF is terracotta tile."""

BRICK = WOOD  # a browner red than the tiles, so walls and roofs read apart


def tiles(m, a, b, c, d):
    """A roof plane of pantiles: eave a to b, ridge c (over b) and d (over a). Ribs run up the slope."""
    a, b, c, d = Vector(a), Vector(b), Vector(c), Vector(d)
    m.face([a, b, c, d], ROOF, 0.72)
    n = max(2, int((b - a).length / 0.24))
    up = V(0, 0.045, 0)
    for i in range(n):
        s, t = (i + 0.15) / n, (i + 0.85) / n
        e0, e1, r0, r1 = a.lerp(b, s), a.lerp(b, t), d.lerp(c, s), d.lerp(c, t)
        mid, top = e0.lerp(e1, 0.5) + up * 2, r0.lerp(r1, 0.5) + up * 2
        k = tone(0.24)
        m.face([e0 + up, mid, top, r0 + up], ROOF, 1.12 * k)
        m.face([mid, e1 + up, r1 + up, top], ROOF, 0.92 * k)
        m.face([e0 + up, e1 + up, mid], ROOF, 0.6)
    m.tube(d + up, c + up, 0.07, 0.07, ROOF, 0.8, segs=6)


def hip(m, hw, hd, y, h):
    """A low hipped roof over a hw x hd body (halves), eaves at y, with a shadow board under them."""
    ex, ez = hw + 0.35, hd + 0.35
    ridge = max(0.05, ex - ez)
    A, B, C, D = V(-ex, y, ez), V(ex, y, ez), V(ex, y, -ez), V(-ex, y, -ez)
    R, L = V(ridge, y + h, 0), V(-ridge, y + h, 0)
    tiles(m, A, B, R, L)
    tiles(m, C, D, L, R)
    tiles(m, B, C, R, R)
    tiles(m, D, A, L, L)
    m.box((0, y - 0.06, 0), (ex - 0.06, 0.05, ez - 0.06), DARKWOOD, 0.8)


def stucco(m, hw, hd, y0, y1):
    """A rendered body with stone quoins up its corners."""
    for yaw, half, depth in ((0, hw, hd), (math.pi, hw, hd), (math.pi / 2, hd, hw), (-math.pi / 2, hd, hw)):
        sub = Model()
        plaster(sub, -half, half, y0, y1, 0)
        y, k = y0, 0
        while y < y1 - 0.05:
            w = 0.34 if k % 2 else 0.22
            for s in (-1, 1):
                ashlar(sub, (s * (half - w / 2), y + 0.12, 0.015), (w / 2, 0.11, 0.025), STONE, 1.3 * tone(0.08))
            y += 0.25
            k += 1
        merge(m, sub, Matrix.Rotation(yaw, 4, 'Y') @ Matrix.Translation((0, 0, depth)))


def arch_ring(m, x, y, z, r, d=0.12, w=0.1, n=9, slot=STONE):
    for i in range(n):
        a = (i + 0.5) / n * math.pi
        m.box((x + (r + w / 2) * math.cos(a), y + (r + w / 2) * math.sin(a), z), (w / 2, (r + w / 2) * math.pi / n / 2, d / 2), slot,
              1.25 * tone(0.1), rot=Matrix.Rotation(a, 3, 'Z'))


def half_disc(x, y, z, r, n=10):
    return [V(x + r * math.cos(i / n * math.pi), y + r * math.sin(i / n * math.pi), z) for i in range(n + 1)]


def arched(m, x, y, z, w=0.46, h=0.7, shutters=False):
    """A round-headed window on a sill, its front at z; y is the middle of the straight part."""
    r = w / 2
    top = y + h / 2 - r
    m.face([V(x - r, y - h / 2, z + 0.005), V(x + r, y - h / 2, z + 0.005)] + half_disc(x, top, z + 0.005, r), LINING, 1.15)
    arch_ring(m, x, top, z + 0.03, r, 0.07, 0.08, 7)
    m.box((x, y - h / 2 - 0.04, z + 0.05), (r + 0.13, 0.045, 0.08), STONE, 1.3)
    m.box((x, (y - h / 2 + top + r) / 2, z + 0.02), (0.018, (top + r - y + h / 2) / 2, 0.015), STONE, 1.25)
    if shutters:
        for s in (-1, 1):
            cx = x + s * (r + 0.2)
            m.box((cx, y - r / 2, z + 0.03), (0.12, (h - r) / 2, 0.02), CLOTH, 0.85)
            for k in range(4):
                m.box((cx, y - h / 2 + 0.1 + k * (h - r - 0.14) / 3, z + 0.055), (0.1, 0.015, 0.008), CLOTH, 0.55)


def arcade(m, x0, x1, z, bays, h, depth=0.28):
    """A loggia front: stone columns, round arches and the stucco spandrels over them, up to height h."""
    w = (x1 - x0) / bays
    r = w / 2 - 0.13
    spring = h - r - 0.16
    for i in range(bays + 1):
        x = x0 + i * w
        m.lathe(V(x, 0, z), [(0.19, 0), (0.19, 0.14), (0.11, 0.2), (0.095, spring - 0.16), (0.17, spring - 0.02), (0.17, spring)], STONE, 1.3, segs=10, smooth=False)
    for i in range(bays):
        cx = x0 + (i + 0.5) * w
        pts = half_disc(cx, spring, z + 0.06, r + 0.02, 12)
        for p, q in zip(pts, pts[1:]):
            m.face([q, p, V(p.x, h, p.z), V(q.x, h, q.z)], CANVAS, 1.05)
        for a, b in ((cx - w / 2, cx - r - 0.02), (cx + r + 0.02, cx + w / 2)):
            plaster(m, a, b, spring, h, z + 0.06)
        arch_ring(m, cx, spring, z + 0.09, r, depth * 0.4, 0.12, 11)
    m.box(((x0 + x1) / 2, h + 0.05, z), ((x1 - x0) / 2 + 0.1, 0.07, depth / 2 + 0.04), STONE, 1.25)


def swallow(m, x, y, z, w=0.42, h=0.55, d=0.2, slot=BRICK):
    """A swallowtail merlon standing on y."""
    r = w / 2
    pts = [(-r, 0), (r, 0), (r, h), (r * 0.45, h), (0, h * 0.58), (-r * 0.45, h), (-r, h)]
    k = 1.15 * tone(0.12)
    front = [V(x + a, y + b, z + d / 2) for a, b in pts]
    back = [V(x + a, y + b, z - d / 2) for a, b in pts]
    m.face(front, slot, k)
    m.face(back[::-1], slot, k)
    for i in range(len(pts)):
        j = (i + 1) % len(pts)
        m.face([front[j], front[i], back[i], back[j]], slot, k * 0.85)


def battlement(m, hw, hd, y, step=0.72):
    """A corbelled stone course round a square top and swallowtails on all four sides."""
    m.box((0, y - 0.1, 0), (hw + 0.14, 0.1, hd + 0.14), STONE, 1.2)
    for yaw, half, depth in ((0, hw, hd), (math.pi, hw, hd), (math.pi / 2, hd, hw), (-math.pi / 2, hd, hw)):
        sub = Model()
        n = max(2, int(half * 2 / step))
        for i in range(n):
            swallow(sub, -half + (i + 0.5) * half * 2 / n, 0, 0, half * 2 / n * 0.6)
        merge(m, sub, Matrix.Rotation(yaw, 4, 'Y') @ Matrix.Translation((0, y, depth + 0.02)))


def brick(m, x0, x1, y0, y1, z, thick=0.2, gaps=()):
    masonry(m, x0, x1, y0, y1, z, thick, 0.22, 0.5, gaps, BRICK)


def brick_walls(m, hw, hd, y0, y1, gaps=()):
    walls(m, hw, hd, y0, y1, gaps, BRICK)


def pyramid(m, c, r, h):
    c = Vector(c)
    q = [c + V(-r, 0, r), c + V(r, 0, r), c + V(r, 0, -r), c + V(-r, 0, -r)]
    top = c + V(0, h, 0)
    for i in range(4):
        tiles(m, q[i], q[(i + 1) % 4], top, top)
    m.tube(top, top + V(0, 0.55, 0), 0.04, 0.015, IRON, segs=6)
    m.rock(top + V(0, 0.2, 0), 0.11, SACK, 1.3, 1.0, seed=2)


def bell_stage(m, c, hw, y, h=1.5):
    """An open belfry: corner piers, an arch a side and a bell."""
    c = Vector(c)
    for sx in (-1, 1):
        for sz in (-1, 1):
            m.box(c + V(sx * (hw - 0.14), y + h / 2, sz * (hw - 0.14)), (0.14, h / 2, 0.14), BRICK, 1.15 * tone(0.1))
    for yaw in range(4):
        sub = Model()
        arch_ring(sub, 0, y + h * 0.55, 0, hw - 0.36, 0.2, 0.14, 9)
        plaster(sub, -hw, hw, y + h - 0.12, y + h, 0)
        merge(m, sub, Matrix.Translation(c) @ Matrix.Rotation(yaw * math.pi / 2, 4, 'Y') @ Matrix.Translation((0, 0, hw - 0.1)))
    m.lathe(c + V(0, y + h * 0.38, 0), [(0.28, 0), (0.2, 0.1), (0.15, 0.34), (0.05, 0.42)], IRON, 1.4, segs=10)
    m.box(c + V(0, y + h + 0.08, 0), (hw + 0.1, 0.09, hw + 0.1), STONE, 1.25)


def banner_drop(m, x, y, z, w=0.45, h=1.3):
    """A long red hanging with a gilt band and a forked foot."""
    m.tube(V(x - w / 2 - 0.08, y, z + 0.06), V(x + w / 2 + 0.08, y, z + 0.06), 0.025, 0.025, IRON, segs=6)
    m.face([V(x - w / 2, y - h, z + 0.07), V(x, y - h + 0.22, z + 0.07), V(x + w / 2, y - h, z + 0.07), V(x + w / 2, y, z + 0.07), V(x - w / 2, y, z + 0.07)], CLOTH, 1.1)
    m.box((x, y - 0.35, z + 0.08), (w / 2, 0.05, 0.004), SACK, 1.35)


def pot(m, x, z, s=1.0):
    m.lathe(V(x, 0, z), [(0.1 * s, 0), (0.22 * s, 0.22 * s), (0.19 * s, 0.42 * s), (0.08 * s, 0.55 * s), (0.11 * s, 0.62 * s)], ROOF, 1.1, segs=10)


# ---------------------------------------------------------------- town and castle

def vp_house():
    """A tall stucco townhouse under a low hipped roof, with an iron balcony."""
    m = Model()
    hw, hd = 1.65, 1.8
    stucco(m, hw, hd, 0, 3.55)
    arch_door(m, -0.55, hd + 0.04, 0.9, 1.7)
    arched(m, 0.8, 1.05, hd, 0.46, 0.75)
    for x in (-0.75, 0.75):
        arched(m, x, 2.6, hd, 0.46, 0.85, shutters=True)
    m.box((0, 1.9, hd), (hw + 0.04, 0.05, 0.05), STONE, 1.25)
    m.box((0.75, 2.12, hd + 0.2), (0.55, 0.045, 0.22), STONE, 1.2)
    for i in range(7):
        m.tube(V(0.27 + i * 0.16, 2.14, hd + 0.39), V(0.27 + i * 0.16, 2.46, hd + 0.39), 0.014, 0.014, IRON, segs=4)
    m.box((0.75, 2.47, hd + 0.39), (0.52, 0.02, 0.02), IRON)
    for i, x in enumerate((0.4, 1.1)):
        m.rock((x, 2.28, hd + 0.2), 0.14, LEAF, 1.4, 0.8, seed=i)
    hip(m, hw, hd, 3.55, 1.05)
    chimney(m, -0.9, -0.8, 3.7, 4.75)
    return m


def vp_house_lit():
    m = Model()
    glow_quad(m, 0.8, 0.98, 1.82, 0.4, 0.55)
    for x in (-0.75, 0.75):
        glow_quad(m, x, 2.5, 1.82, 0.4, 0.62)
    return m


def vp_tavern():
    """The osteria: an arcade of five arches, the room behind it, arched windows above and a long tiled roof."""
    m = Model()
    hw, hd = 4.3, 2.0
    sub = Model()
    stucco(sub, hw, 1.45, 0, 2.05)
    merge(m, sub, Matrix.Translation((0, 0, -0.55)))
    arch_door(m, 0, 0.94, 1.2, 1.7)
    for x in (-3.1, -1.65, 1.65, 3.1):
        arched(m, x, 0.95, 0.9, 0.6, 0.8)
    arcade(m, -hw, hw, hd - 0.1, 5, 2.05)
    sub = Model()
    stucco(sub, hw, hd, 2.18, 3.55)
    merge(m, sub, Matrix.Identity(4))
    for x in (-3.3, -1.65, 0, 1.65, 3.3):
        arched(m, x, 2.75, hd, 0.46, 0.85, shutters=True)
    hip(m, hw, hd, 3.55, 1.3)
    chimney(m, -2.9, -0.7, 3.7, 4.9)
    chimney(m, 2.9, -0.7, 3.7, 4.9)
    banner_drop(m, -4.0, 3.2, hd, 0.42, 1.2)
    # the sign: a wine flask on its arm
    m.tube(V(0.85, 2.0, hd), V(0.85, 2.0, hd + 1.0), 0.03, 0.03, IRON, segs=6)
    m.rope(V(0.85, 2.0, hd + 0.75), V(0.85, 1.8, hd + 0.75))
    m.lathe(V(0.85, 1.3, hd + 0.75), [(0.06, 0), (0.22, 0.14), (0.2, 0.3), (0.06, 0.4), (0.06, 0.5)], LEAF, 1.5, segs=10)
    for x, s in ((-3.7, 1.1), (-3.2, 0.85), (3.8, 1.0)):
        pot(m, x, hd + 0.45, s)
    cm.barrel(m, (3.0, 0, hd + 0.4), 0.75, 0.24)
    m.box((-2.0, 0.55, hd - 0.7), (0.6, 0.05, 0.28), WOOD)
    m.box((-2.0, 0.27, hd - 0.7), (0.07, 0.27, 0.07), DARKWOOD)
    return m


def vp_tavern_lit():
    m = Model()
    for x in (-3.1, -1.65, 1.65, 3.1):
        glow_quad(m, x, 0.9, 0.93, 0.54, 0.65)
    for x in (-3.3, 0, 3.3):
        glow_quad(m, x, 2.65, 2.02, 0.4, 0.62)
    glow_quad(m, 0, 0.8, 0.93, 0.7, 1.3)
    return m


def vp_barracks():
    """A brick hall of arms with swallowtail battlements and a slender tower at one corner."""
    m = Model()
    hw, hd = 2.4, 1.5
    masonry(m, -hw, hw, 0, 0.9, hd + 0.04, 0.26, 0.3, 0.6, [(-0.75, 0.75, 0, 2.0)])
    brick_walls(m, hw, hd, 0.9, 3.3, gaps=[(-0.75, 0.75, 0, 2.0)])
    for s in (-1, 1):
        sub = Model()
        masonry(sub, -hd, hd, 0, 0.9, 0, 0.26, 0.3, 0.6)
        merge(m, sub, Matrix.Translation((s * hw, 0, 0)) @ Matrix.Rotation(math.pi / 2, 4, 'Y'))
    arch_door(m, 0, hd + 0.14, 1.4, 2.0)
    for x in (-1.55, 1.55):
        arched(m, x, 2.4, hd + 0.11, 0.42, 0.7)
        banner_drop(m, x, 1.9, hd + 0.14, 0.4, 1.1)
    battlement(m, hw, hd, 3.5)
    sub = Model()
    brick_walls(sub, 0.7, 0.7, 0, 5.4)
    arched(sub, 0, 4.4, 0.82, 0.34, 0.6)
    battlement(sub, 0.72, 0.72, 5.6, 0.6)
    merge(m, sub, Matrix.Translation((-2.0, 0, -0.9)))
    for s in (-1, 1):
        for i in range(3):
            cm.spear(m, (s * (1.0 + 0.14 * i), 0.02, hd + 0.75), (s * (1.05 + 0.14 * i), 2.1 + 0.08 * i, hd + 0.4), tone(0.2))
    return m


def vp_barracks_lit():
    m = Model()
    glow_quad(m, 0, 0.85, 1.67, 0.9, 1.5)
    return m


def vp_keep():
    """The palace of the Compact: brick over a stone plinth, two rows of arched windows, swallowtails and the great tower."""
    m = Model()
    hw, hd, base = 4.0, 2.3, 0.9
    m.box((0, base / 2, 0), (hw + 0.15, base / 2, hd + 0.05), STONE, 0.8)
    masonry(m, -hw - 0.15, hw + 0.15, 0, base, hd + 0.05, 0.2, 0.3, 0.7)
    body = Model()
    wins = (-3.1, -1.9, 1.9, 3.1)
    brick_walls(body, hw, hd, 0, 3.8, gaps=[(-0.85, 0.85, 0, 2.2)])
    arch_door(body, 0, hd + 0.11, 1.6, 2.2)
    for x in wins:
        arched(body, x, 1.2, hd + 0.11, 0.55, 0.95)
        arched(body, x, 2.8, hd + 0.11, 0.55, 0.95)
    body.box((0, 2.07, hd + 0.1), (hw + 0.06, 0.06, 0.06), STONE, 1.3)
    battlement(body, hw, hd, 4.0)
    for x in (-2.5, 2.5):
        banner_drop(body, x, 3.5, hd + 0.14, 0.5, 2.0)
    tower = Model()
    brick_walls(tower, 1.15, 1.15, 3.8, 6.6)
    face = Model()
    c = V(0, 5.5, 0)
    for k, (r, slot, t) in enumerate(((0.6, STONE, 1.3), (0.46, CANVAS, 1.15))):
        face.face([c + V(math.cos(i / 20 * math.tau) * r, math.sin(i / 20 * math.tau) * r, 0.01 * k) for i in range(20)], slot, t)
    face.tube(c + V(0, 0, 0.03), c + V(0, 0.36, 0.03), 0.025, 0.012, IRON, segs=4)
    face.tube(c + V(0, 0, 0.03), c + V(0.25, -0.08, 0.03), 0.03, 0.015, IRON, segs=4)
    merge(tower, face, Matrix.Translation((0, 0, 1.28)))
    battlement(tower, 1.18, 1.18, 6.8, 0.7)
    bell_stage(tower, (0, 0, 0), 0.8, 6.8, 1.3)
    pyramid(tower, (0, 8.25, 0), 1.0, 1.2)
    merge(body, tower, Matrix.Translation((0, 0, 0.5)))
    merge(m, body, Matrix.Translation((0, base, 0)))
    for i in range(5):
        y = base - (i + 1) * base / 5
        m.box((0, y / 2 + 0.05, hd + 0.35 + i * 0.32), (1.2 + i * 0.14, y / 2 + 0.05, 0.18), STONE, 1.25 * tone(0.08))
    for s in (-1, 1):
        pot(m, s * 2.3, hd + 0.6, 1.2)
        m.rock((s * 2.3, 0.95, hd + 0.6), 0.24, LEAF, 1.3, 1.2, seed=3 + s)
    return m


def vp_keep_lit():
    m = Model()
    for x in (-3.1, -1.9, 1.9, 3.1):
        glow_quad(m, x, 2.0, 2.43, 0.48, 0.7)
        if abs(x) > 2:
            glow_quad(m, x, 3.6, 2.43, 0.48, 0.7)
    glow_quad(m, 0, 1.75, 2.45, 1.0, 1.55)
    return m


def vp_wall():
    m = Model()
    masonry(m, -2.0, 2.0, 0, 0.7, 0, 0.56, 0.34, 0.66)
    brick(m, -2.0, 2.0, 0.7, 2.7, 0, 0.5)
    m.box((0, 2.75, 0), (2.0, 0.06, 0.33), STONE, 1.2)
    for x in (-1.5, -0.5, 0.5, 1.5):
        swallow(m, x, 2.8, 0.12, 0.55, 0.65, 0.24)
    return m


def vp_tower():
    """A square brick wall tower: a man stands at five metres under a tiled roof on posts."""
    m = Model()
    brick_walls(m, 1.15, 1.15, 0, 4.8)
    for y in (1.8, 3.4):
        m.box((0, y, 1.26), (0.06, 0.3, 0.02), LINING, 1.0)
    battlement(m, 1.18, 1.18, 5.0, 0.75)
    for sx in (-1, 1):
        for sz in (-1, 1):
            m.box((sx * 0.95, 5.9, sz * 0.95), (0.08, 1.05, 0.08), DARKWOOD)
    pyramid(m, (0, 6.9, 0), 1.55, 1.1)
    return m


def vp_gate():
    m = Model()
    for s in (-1, 1):
        sub = Model()
        brick_walls(sub, 0.7, 0.7, 0, 4.4)
        battlement(sub, 0.72, 0.72, 4.6, 0.6)
        banner_drop(sub, 0, 3.4, 0.82, 0.4, 1.4)
        merge(m, sub, Matrix.Translation((s * 2.55, 0, 0)))
        for i in range(6):
            m.box((s * (1.82 - 0.04 * i), 1.35, -0.3 - i * 0.27), (0.06, 1.3, 0.125), WOOD, tone(0.16))
    brick(m, -1.85, 1.85, 2.9, 3.9, 0, 0.6)
    arch_ring(m, 0, 1.2, 0.34, 1.72, 0.12, 0.2, 17)
    for x in (-1.35, -0.45, 0.45, 1.35):
        swallow(m, x, 3.9, 0.12, 0.5, 0.6, 0.24)
    heater(m, (0, 3.4, 0.32), 0.34, CLOTH, SACK)
    return m


def vp_campanile():
    """The cathedral's dome and bell tower, to stand behind the roofs."""
    m = Model()
    sub = Model()
    brick_walls(sub, 1.1, 1.1, 0, 9.0)
    for y in (3.0, 5.4, 7.6):
        arched(sub, 0, y, 1.22, 0.55, 1.1)
        sub.box((0, y + 0.85, 1.2), (1.18, 0.08, 0.06), STONE, 1.3)
    sub.box((0, 9.05, 0), (1.35, 0.1, 1.35), STONE, 1.3)
    bell_stage(sub, (0, 0, 0), 1.15, 9.1, 1.8)
    pyramid(sub, (0, 11.05, 0), 1.35, 1.7)
    merge(m, sub, Matrix.Translation((-3.2, 0, 0)))
    nave = Model()
    stucco(nave, 2.6, 1.6, 0, 4.6)
    for x in (-1.7, 1.7):
        arched(nave, x, 3.0, 1.6, 0.6, 1.4)
    arch_door(nave, 0, 1.64, 1.6, 2.6)
    hip(nave, 2.6, 1.6, 4.6, 0.8)
    nave.lathe(V(0, 4.6, 0), [(1.7, 0), (1.7, 1.4)], CANVAS, 1.0, segs=8, smooth=False)
    for i in range(8):
        a = (i + 0.5) / 8 * math.tau
        nave.box((math.cos(a) * 1.62, 5.3, math.sin(a) * 1.62), (0.25, 0.4, 0.03), LINING, 1.1, rot=Matrix.Rotation(math.pi / 2 - a, 3, 'Y'))
    dome = [(1.8 * math.cos(k / 8 * math.pi / 2), 1.9 * math.sin(k / 8 * math.pi / 2)) for k in range(8)] + [(0.28, 1.9)]
    nave.lathe(V(0, 6.0, 0), dome, ROOF, 1.0, segs=8, smooth=False)
    for i in range(8):
        a = i / 8 * math.tau
        sweep(nave, [V(math.cos(a) * (r + 0.02), 6.0 + y, math.sin(a) * (r + 0.02)) for r, y in dome], 0.05, 0.05, STONE)
    nave.lathe(V(0, 7.9, 0), [(0.35, 0), (0.3, 0.5), (0.02, 0.9)], STONE, 1.3, segs=8, smooth=False)
    nave.rock(V(0, 8.95, 0), 0.14, SACK, 1.4, 1.0, seed=4)
    merge(m, nave, Matrix.Translation((0.6, 0, 0)))
    return m


def vp_fountain():
    m = Model()
    stone = 1.35
    m.lathe(V(0, 0, 0), [(0.95, 0), (0.95, 0.12), (0.82, 0.16), (0.9, 0.55), (0.98, 0.62), (0.8, 0.62), (0.76, 0.4)], STONE, stone, segs=8, smooth=False)
    m.lathe(V(0, 0, 0), [(0.78, 0.46), (0.0, 0.46)], STEEL, 1.1, segs=8, smooth=False)
    m.lathe(V(0, 0.46, 0), [(0.18, 0), (0.1, 0.2), (0.09, 0.75), (0.42, 0.95), (0.44, 1.02), (0.12, 1.02), (0.07, 1.3), (0.13, 1.4), (0.02, 1.55)], STONE, stone, segs=8, smooth=False)
    for i in range(4):
        a = i * math.pi / 2 + 0.4
        pts = [V(math.cos(a) * (0.42 + 0.26 * k / 5), 1.46 - 0.98 * (k / 5) ** 2, math.sin(a) * (0.42 + 0.26 * k / 5)) for k in range(6)]
        sweep(m, pts, 0.016, 0.016, STEEL)
    return m


def vp_column():
    """The column of the Compact: a gilt winged lion on a marble shaft."""
    m = Model()
    for i, r in enumerate((0.6, 0.45)):
        m.box((0, 0.1 + i * 0.2, 0), (r, 0.1, r), STONE, 1.2 * tone(0.08), bevel=0.03)
    m.lathe(V(0, 0.4, 0), [(0.24, 0), (0.17, 0.1), (0.14, 2.2), (0.27, 2.35), (0.27, 2.45)], STONE, 1.4, segs=12, smooth=False)
    gold = 1.4
    for x, y, z, r in ((-0.1, 3.05, 0, 0.19), (0.1, 3.08, 0, 0.18), (0.27, 3.27, 0, 0.14), (0.38, 3.28, 0, 0.08)):
        m.rock((x, y, z), r, SACK, gold, 0.9, seed=int(r * 90))
    for x in (-0.2, 0.2):
        for z in (-0.09, 0.09):
            m.tube(V(x, 2.85, z), V(x, 3.02, z), 0.045, 0.055, SACK, gold, segs=6)
    for s in (-1, 1):
        wing = [V(-0.02, 3.15, s * 0.1), V(-0.42, 3.62, s * 0.24), V(-0.12, 3.5, s * 0.2), V(0.1, 3.58, s * 0.22), V(0.14, 3.2, s * 0.1)]
        m.face(wing, SACK, gold)
        m.face(wing[::-1], SACK, gold * 0.8)
    sweep(m, [V(-0.25, 3.05, 0), V(-0.45, 3.0, 0), V(-0.52, 3.2, 0), V(-0.42, 3.34, 0)], 0.03, 0.03, SACK)
    return m


def vp_paving():
    """Four metres of sandstone flags between pale kerbs, a brick band across each end."""
    m = Model()
    z = -1.7
    while z < 1.65:
        x = -1.45
        d = min(0.55, 1.7 - z)
        while x < 1.4:
            w = min(1.45 - x, 0.55 + rng.random() * 0.4)
            ashlar(m, (x + w / 2, 0.012, z + d / 2), (w / 2 - 0.015, 0.022, d / 2 - 0.015), ENDGRAIN, 0.92 * tone(0.14))
            x += w
        z += 0.567
    for end in (-1.85, 1.85):
        for i in range(12):
            ashlar(m, (-1.33 + i * 0.242, 0.012, end), (0.11, 0.022, 0.14), ROOF, 0.9 * tone(0.2))
    for s in (-1, 1):
        for i in range(5):
            ashlar(m, (s * 1.62, 0.035, -1.6 + i * 0.8), (0.14, 0.045, 0.39), STONE, 1.3 * tone(0.08))
    return m


# ---------------------------------------------------------------- the village

def vp_cypress():
    m = Model()
    m.tube(V(0, 0, 0), V(0, 0.4, 0), 0.09, 0.07, BARK, segs=6)
    segs = 9
    prof = [(0.12, 0.25), (0.42, 0.7), (0.46, 1.4), (0.4, 2.2), (0.29, 2.9), (0.15, 3.5), (0.01, 3.95)]
    rings = [[V(math.cos((i + k * 0.5) / segs * math.tau) * r * (0.82 + 0.36 * rng.random()), y + (rng.random() - 0.5) * 0.18,
                math.sin((i + k * 0.5) / segs * math.tau) * r * (0.82 + 0.36 * rng.random())) for i in range(segs)] for k, (r, y) in enumerate(prof)]
    for k in range(len(rings) - 1):
        for i in range(segs):
            j = (i + 1) % segs
            lo, hi = rings[k], rings[k + 1]
            m.face([lo[j], lo[i], hi[i]], LEAF, tone(0.3) * 0.78)
            m.face([lo[j], hi[i], hi[j]], LEAF, tone(0.3) * 0.78)
    return m


def vp_cottage():
    m = Model()
    hw, hd = 2.2, 1.45
    stucco(m, hw, hd, 0, 2.2)
    arch_door(m, -0.2, hd + 0.04, 0.95, 1.65)
    arched(m, 1.3, 1.15, hd, 0.44, 0.65, shutters=True)
    arched(m, -1.45, 1.15, hd, 0.44, 0.65, shutters=True)
    hip(m, hw, hd, 2.2, 0.95)
    chimney(m, -1.2, -0.4, 2.35, 3.3)
    pot(m, 0.65, hd + 0.35, 0.9)
    pot(m, 1.95, hd + 0.4, 0.75)
    return m


def vp_cottage_lit():
    m = Model()
    for x in (1.3, -1.45):
        glow_quad(m, x, 1.08, 1.47, 0.38, 0.46)
    return m


def vp_loggia():
    """The village's loggia: the elders sit behind five arches, a room over them and a bellcote."""
    m = Model()
    hw, hd = 3.5, 1.75
    sub = Model()
    stucco(sub, hw, 1.2, 0, 1.9)
    merge(m, sub, Matrix.Translation((0, 0, -0.55)))
    arch_door(m, 0, 0.69, 1.0, 1.5)
    arcade(m, -hw, hw, hd - 0.1, 5, 1.9)
    stucco(m, hw, hd, 2.03, 3.0)
    for x in (-2.6, -1.3, 1.3, 2.6):
        arched(m, x, 2.5, hd, 0.4, 0.62, shutters=True)
    heater(m, (0, 2.52, hd + 0.02), 0.26, CLOTH, SACK)
    hip(m, hw, hd, 3.0, 1.05)
    bell_stage(m, (0, 0, 0), 0.5, 3.85, 0.9)
    pyramid(m, (0, 4.9, 0), 0.62, 0.6)
    for s in (-1, 1):
        m.box((s * 1.9, 0.4, hd - 0.75), (0.7, 0.05, 0.2), WOOD)
        for dx in (-0.55, 0.55):
            m.box((s * 1.9 + dx, 0.19, hd - 0.75), (0.05, 0.19, 0.17), DARKWOOD)
    return m


def vp_loggia_lit():
    m = Model()
    for x in (-2.6, 2.6):
        glow_quad(m, x, 2.45, 1.77, 0.34, 0.44)
    glow_quad(m, 0, 0.75, 0.68, 0.7, 1.2)
    return m


def vp_barn():
    """An open barn on brick piers: hay, oil jars and a cask under tiles."""
    m = Model()
    for x in (-2.4, 0, 2.4):
        sub = Model()
        brick_walls(sub, 0.17, 0.17, 0, 2.05)
        merge(m, sub, Matrix.Translation((x, 0, 1.2)))
    brick(m, -2.4, 2.4, 0, 2.05, -1.3, 0.22)
    for s in (-1, 1):
        sub = Model()
        brick(sub, -1.3, 1.3, 0, 2.05, 0, 0.22)
        merge(m, sub, Matrix.Translation((s * 2.4, 0, 0)) @ Matrix.Rotation(math.pi / 2, 4, 'Y'))
    m.box((0, 2.1, 1.2), (2.55, 0.09, 0.09), DARKWOOD)
    hip(m, 2.45, 1.35, 2.2, 0.95)
    for x, y, z in ((-1.7, 0.28, -0.5), (-0.9, 0.28, -0.7), (-1.35, 0.8, -0.65)):
        m.box((x, y, z), (0.4, 0.27, 0.42), ENDGRAIN, tone(0.15), bevel=0.09)
    straw(m, (-0.4, 0, 0.1), 0.7, 90, 0.2, 0.5)
    for x, z, s in ((0.8, -0.5, 1.2), (1.35, -0.2, 1.0), (1.8, -0.65, 1.35)):
        pot(m, x, z, s)
    cm.barrel(m, (1.9, 0, 0.5), 0.75, 0.24)
    return m


MODELS.update({
    "vp_house": (vp_house, True), "vp_house_lit": (vp_house_lit, False), "vp_tavern": (vp_tavern, True), "vp_tavern_lit": (vp_tavern_lit, False),
    "vp_barracks": (vp_barracks, True), "vp_barracks_lit": (vp_barracks_lit, False), "vp_keep": (vp_keep, True), "vp_keep_lit": (vp_keep_lit, False),
    "vp_wall": (vp_wall, True), "vp_tower": (vp_tower, True), "vp_gate": (vp_gate, True), "vp_campanile": (vp_campanile, True),
    "vp_fountain": (vp_fountain, True), "vp_column": (vp_column, True), "vp_paving": (vp_paving, True), "vp_cypress": (vp_cypress, False),
    "vp_cottage": (vp_cottage, True), "vp_cottage_lit": (vp_cottage_lit, False), "vp_loggia": (vp_loggia, True), "vp_loggia_lit": (vp_loggia_lit, False),
    "vp_barn": (vp_barn, True),
})

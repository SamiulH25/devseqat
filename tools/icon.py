#!/usr/bin/env python3
"""Paints the game's icon (Icon.ico, Icon.bmp, Icon.png): a sword planted in a field at dusk, in a gold-rimmed shield.

Each size is drawn on its own pixel grid, dropping detail as it shrinks, so nothing is blurred by scaling. 256 and 512 are the
128 grid in whole pixels. Run from anywhere; needs numpy and Pillow. tools/icon.py --sheet out.png also writes every size on one sheet.
"""
import io, struct, sys
from pathlib import Path
import numpy as np
from PIL import Image

ROOT = Path(__file__).resolve().parent.parent
hexc = lambda h: np.array([int(h[i:i + 2], 16) for i in (0, 2, 4)], float)
ramp = lambda s: np.array([hexc(h) for h in s.split()])
GOLD = ramp("2e1608 5a2f12 8f5a1e c48a2e e8bd52 ffe58f fff8d2")
STEEL = ramp("1b2233 3a4763 66779a 9db0cc d3e0ee ffffff")
SKY = ramp("101a3c 1a2a58 2c3f78 534a86 8c4f7c c65f62 ee8548 ffb65a ffdc8a")
BAYER = (np.array([[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]]) + 0.5) / 16 - 0.5
INK = hexc("0c0a14")


def outline():
    """The heater shield's edge in unit space (y down), sampled round."""
    def bez(p, n=50):
        t = np.linspace(0, 1, n)[:, None]
        a, b, c, d = map(np.array, p)
        return (1 - t) ** 3 * a + 3 * (1 - t) ** 2 * t * b + 3 * (1 - t) * t ** 2 * c + t ** 3 * d
    right = [bez([(.5, .135), (.62, .185), (.79, .165), (.92, .115)]), bez([(.92, .115), (.955, .5), (.86, .8), (.5, .985)], 90)]
    r = np.concatenate(right)
    l = r[::-1].copy(); l[:, 0] = 1 - l[:, 0]
    return np.concatenate([r, l])


def field(n):
    """Signed distance to the shield's edge (inside positive) and its slope, per pixel."""
    P = outline(); Q = np.roll(P, -1, 0)
    y, x = (np.mgrid[0:n, 0:n] + 0.5) / n
    d = np.full((n, n), 9.0); inside = np.zeros((n, n), bool)
    for (ax, ay), (bx, by) in zip(P, Q):
        vx, vy = bx - ax, by - ay
        L = vx * vx + vy * vy
        if L < 1e-12: continue
        t = np.clip(((x - ax) * vx + (y - ay) * vy) / L, 0, 1)
        d = np.minimum(d, np.hypot(x - ax - t * vx, y - ay - t * vy))
        if ay != by: inside ^= ((ay > y) != (by > y)) & (x < (bx - ax) * (y - ay) / (by - ay) + ax)
    return np.where(inside, d, -d), x, y


def tone(r, v, n, dither=0.0):
    b = np.tile(BAYER, (n // 4 + 1, n // 4 + 1))[:n, :n] * dither
    return r[np.clip(np.round(v * (len(r) - 1) + b), 0, len(r) - 1).astype(int)]


def ridge(x, base, amp, seed):
    return base + amp * (np.sin(x * 9 + seed) * .5 + np.sin(x * 21 + seed * 2.3) * .3 + np.sin(x * 47 + seed * 1.7) * .2)


def paint(n):
    big, mid = n >= 96, n >= 40
    sd, x, y = field(n)
    px = 1 / n
    rgb = np.zeros((n, n, 3)); a = np.zeros((n, n), bool)
    put = lambda m, c: rgb.__setitem__(m, c[m] if getattr(c, "ndim", 0) == 3 else c)

    # The dusk inside.
    inner = sd > 0
    a |= inner
    sx, sy = .5, .56
    r = np.hypot(x - sx, y - sy)
    glow = np.clip(1 - r / .52, 0, 1)
    sky = np.clip((y - .13) / .62 * .62 + glow ** 1.5 * .5, 0, 1)
    put(inner, tone(SKY, sky, n, 1.0 if mid else .6))
    if mid: # the sun's rays
        ang = np.arctan2(y - sy, x - sx)
        rays = (np.sin(ang * 14 + .3) > .55) & (r > .2) & (r < .5) & inner & (y < sy + .02)
        rgb[rays] = np.minimum(255, rgb[rays] * 1.07 + np.array([12, 6, 0]))
    disc = inner & (r < .185)
    put(disc, tone(ramp("ff9a3c ffc050 ffe07a fff3b4 fffbe0"), np.clip(1.25 - (y - sy + .185) / .37, 0, 1), n, .9))
    if mid:
        edge = inner & (r >= .185) & (r < .185 + 1.2 * px)
        put(edge, hexc("ffd27a"))
        for cy, cx0, w in ((.33, .2, .24), (.385, .6, .24), (.50, .16, .2), (.47, .68, .16)): # cloud bars
            h = max(px, .009)
            bar = inner & (abs(y - cy) < h) & (x > cx0) & (x < cx0 + w)
            put(bar, hexc("7a4a78"))
            put(inner & (y - cy < -h) & (y - cy > -h - 1.01 * px) & (x > cx0 + .02) & (x < cx0 + w - .02), hexc("ffae66"))
    far = inner & (y > ridge(x, .60, .05, 1.2)); put(far, hexc("6b3f6e"))
    if mid: put(far & (y < ridge(x, .60, .05, 1.2) + 1.1 * px), hexc("ffa868"))
    near = inner & (y > ridge(x, .67, .035, 4.4)); put(near, hexc("3d2a56"))
    if mid: put(near & (y < ridge(x, .67, .035, 4.4) + 1.1 * px), hexc("b05a6a"))

    if mid: # the castle on its hill, right; the other bank is the company's banners
        hill = inner & (y > .66 - .07 * np.exp(-((x - .74) / .09) ** 2)); hill &= y < .72
        put(hill, hexc("241a3c"))
        def tower(cx, top, w, spire):
            t = inner & (abs(x - cx) < w) & (y > top) & (y < .66)
            put(t, hexc("241a3c"))
            put(t & (x < cx - w + 1.1 * px), hexc("d0705a"))
            if spire:
                h = .05
                put(inner & (y <= top) & (y > top - h) & (abs(x - cx) < (w + .008) * (1 - (top - y) / h)), hexc("1a1230"))
            else:
                put(inner & (y <= top) & (y > top - .014) & (abs(x - cx) < w) & (((x - cx + w) / px).astype(int) % 4 < 2), hexc("241a3c"))
        for t in ((.74, .475, .02, True), (.705, .53, .02, False), (.78, .54, .018, True), (.665, .585, .014, False), (.815, .59, .012, False)): tower(*t)
        wall = inner & (abs(x - .74) < .085) & (y > .60) & (y < .66); put(wall, hexc("241a3c"))
        if big:
            for wx, wy in ((.738, .52), (.707, .56), (.775, .57), (.746, .57)):
                put(inner & (abs(x - wx) < 1.01 * px) & (abs(y - wy) < 1.6 * px), hexc("ffcf6a"))
            put(inner & (abs(x - .74) < .6 * px) & (y > .40) & (y < .43), hexc("1a1230"))
            put(inner & (x > .742) & (x < .77) & (abs(y - .408 - (x - .742) * .25) < .009), hexc("c03a30"))

    # The iron field: furrows running to the sun.
    gy = ridge(x, .72, .012, 2.0)
    ground = inner & (y > gy)
    depth = np.clip((y - .71) / .26, 0, 1)
    lane = ((x - .5) / (.05 + depth * .5)) * 9
    put(ground, tone(ramp("3a2038 2b1a30 1f1428 150f1e"), depth, n, .8))
    if mid:
        lit = ground & (np.sin(lane * np.pi) > .62) & (depth < .9)
        put(lit, tone(ramp("d8743e 9c4a3c 5e3038 36203a"), np.clip(depth * 1.2 + abs(x - .5) * .8, 0, 1), n, .7))
        put(ground & (y < gy + 1.1 * px), hexc("ffb060"))
        for i, bx in enumerate((.17, .205, .24, .275, .31, .345, .38)): # the company's spears on the left
            base, top = .73, (.605 if i % 3 == 1 else .63) + .004 * (i % 2)
            put(inner & (abs(x - bx) < .55 * px) & (y > top) & (y < base), hexc("140e20"))
            put(inner & (abs(x - bx) < 1.6 * px) & (y > .685) & (y < base + .01), hexc("140e20"))
            put(inner & (abs(x - bx) < 1.1 * px) & (y > .67) & (y < .688), hexc("140e20"))
            if i % 3 == 1:
                fl = inner & (x > bx) & (x < bx + .042) & (y > top) & (y < top + .034 - (x - bx) * .3)
                put(fl, hexc("2f5fc4")); put(fl & (y < top + 1.1 * px), hexc("86aef2"))

    # A shade round the inside of the rim, so the picture sits down in it.
    rim = .062 if mid else .085
    sh = inner & (sd > rim) & (sd < rim + (.03 if mid else px))
    rgb[sh] *= np.where(x + y * .8 < .75, .5, .72)[sh][:, None]

    # The rim: a bevelled gold band.
    gyy, gxx = np.gradient(sd); g = np.hypot(gxx, gyy) + 1e-9
    nx, ny = -gxx / g, -gyy / g
    u = np.clip(sd / rim, 0, 1)
    slope = np.where(u < .5, 1, -1) * np.minimum(1, abs(u - .5) * 4)
    lam = .5 + .5 * (-.62 * nx - .78 * ny) * slope
    band = inner & (sd < rim)
    put(band, tone(GOLD, np.clip(lam * .82 + .1 + (.25 - y * .25), 0, 1), n, .7 if big else .3))
    if mid: put(inner & (sd < rim) & (sd > rim - 1.2 * px), hexc("2e1608"))
    if big:
        groove = inner & (abs(sd - rim * .5) < .5 * px)
        rgb[groove] = rgb[groove] * .72
        P = outline()
        for (cx, cy) in ((.155, .165), (.845, .165), (.105, .42), (.895, .42), (.18, .68), (.82, .68)): # rivets
            j = np.argmin(np.hypot(P[:, 0] - cx, P[:, 1] - cy)); e = P[j]
            c = e + (np.array([.5, .5]) - e) / np.hypot(*(np.array([.5, .5]) - e)) * rim * .62
            q = np.hypot(x - c[0], y - c[1])
            put(q < .023, hexc("3a1c0a"))
            put(q < .0165, tone(GOLD, np.clip(.85 - ((x - c[0]) + (y - c[1])) / .03 * .5, 0, 1), n, 0))

    # The sword, planted: its hilt rises over the shield's brow.
    cx, sw = .5, (.034 if big else .04 if mid else .06 if n >= 24 else .07)
    tip, guard = .80, .315
    blade = (abs(x - cx) < sw * np.where(y > .72, 1 - .12 * (y - .72) / .08, 1)) & (y > guard) & (y < tip + .012 * np.sin(x * 160))
    halo = 1.15 * px
    def shadowed(m): # an ink outline round a part
        out = m.copy()
        for dy, dx in ((0, 1), (0, -1), (1, 0), (-1, 0)): out |= np.roll(m, (dy, dx), (0, 1))
        return out & ~m
    if mid: # it throws a long shadow down the field toward us
        sha = inner & (y > tip - .01) & (y < .95) & (abs(x - cx) < sw * (1 + (y - tip) * 1.5)) & (sd > rim)
        rgb[sha] *= .5
    sides = (x - cx) / sw
    bv = np.where(sides < -.28, .9, np.where(sides < .28, .52, .34)) if mid else np.where(sides < 0, .95, .45)
    bv = bv + .12 * np.where(y < .5, 1, 0) - .22 * np.clip((y - .6) / .2, 0, 1)
    grip_w = sw * (.62 if mid else .8)
    grip = (abs(x - cx) < grip_w) & (y > .125) & (y <= guard)
    gw = .20 if mid else .27
    droop = .03 * np.clip(abs(x - cx) / gw, 0, 1) ** 2
    gh = .026 if mid else .05
    cross = (abs(x - cx) < gw) & (abs(y - guard - droop) < gh * (1 + .35 * (abs(x - cx) > gw - .035)))
    pr = .062 if mid else .09
    pq = np.hypot(x - cx, y - (.075 if mid else .1)); pom = pq < pr
    allm = blade | grip | cross | pom
    o = shadowed(allm)
    put(o, INK); a |= o | allm
    put(blade, tone(STEEL, np.clip(bv, 0, 1), n, .5 if big else 0))
    if mid:
        put(blade & (abs(sides) > 1 - 1.1 * px / sw) & (sides < 0), hexc("ffffff"))
        warm = blade & (sides > .28) & (y > .40) & (y < .74); rgb[warm] = rgb[warm] * .7 + hexc("ff9a50") * .3
        put(blade & (y < guard + gh + .02), tone(STEEL, np.clip(bv - .4, 0, 1), n, 0))
    if big: put(blade & (abs(sides) < 1.0 * px / sw) & (y < .68), hexc("4a5a7c"))
    wrap = (((y * n + (x - cx) * n * .5).astype(int)) % (5 if big else 3)) < (2 if big else 1)
    leather = tone(ramp("24100c 4a2114 7a3a1e a85a30"), np.clip(.62 - (x - cx) / grip_w * .42, 0, 1), n, 0)
    put(grip, leather)
    if mid: put(grip & wrap, hexc("2a120c"))
    put(cross, tone(GOLD, np.clip(.62 - (y - guard - droop) / gh * .42 - (x - cx) * .5, 0, 1), n, .5 if big else 0))
    put(pom, tone(GOLD, np.clip(.66 - ((x - cx) + (y - .075) * 1.2) / pr * .38, 0, 1), n, .5 if big else 0))
    if mid: # a blue stone in the pommel and in the cross
        for yy, rr in ((.075, .031), (guard, .02)) if n >= 64 else ():
            q = np.hypot(x - cx, y - yy)
            put(q < rr + 1.1 * px, hexc("2e1608"))
            put(q < rr, tone(ramp("10235e 1f48a8 3f78e0 9cc6ff"), np.clip(.6 - ((x - cx) + (y - yy)) / rr * .4, 0, 1), n, 0))
            if big: put(np.hypot(x - cx + rr * .4, y - yy + rr * .4) < .9 * px, hexc("ffffff"))
        if big: # a glint where the light takes the edge
            for k in range(-5, 6):
                c = hexc("ffffff") if abs(k) < 3 else hexc("ffe9b8")
                put((abs(x - (cx - sw + .5 * px) - k * px) < .5 * px) & (abs(y - .44) < .5 * px), c)
                put((abs(x - (cx - sw + .5 * px)) < .5 * px) & (abs(y - .44 - k * px * 1.0) < .5 * px), c)
        for k, (tx, h) in enumerate(((-.07, .03), (-.045, .042), (-.02, .026), (.015, .03), (.04, .045), (.068, .026))): # grass at its foot
            put((abs(x - cx - tx - (tip + .02 - y) * (.25 if k % 2 else -.2)) < .6 * px) & (y < tip + .02) & (y > tip + .02 - h), hexc("0f0a18"))
    ol = shadowed(a & (sd > 0)); ol &= ~a
    put(ol, INK); a |= ol
    img = np.zeros((n, n, 4), np.uint8)
    img[..., :3] = np.clip(rgb, 0, 255); img[..., 3] = a * 255; img[~a] = 0
    return Image.fromarray(img, "RGBA")


def main():
    at = {n: paint(n) for n in (16, 20, 24, 32, 40, 48, 64, 128)}
    at[256] = at[128].resize((256, 256), Image.NEAREST)
    at[512] = at[128].resize((512, 512), Image.NEAREST)
    at[512].save(ROOT / "Icon.png", optimize=True)
    # A version 4 BMP: it says where its alpha is, which SDL's window icon needs.
    raw = np.array(at[256])[::-1, :, [2, 1, 0, 3]].tobytes()
    v4 = struct.pack("<IiiHHIIiiII", 108, 256, 256, 1, 32, 3, len(raw), 2835, 2835, 0, 0) + struct.pack("<IIII", 0xFF0000, 0xFF00, 0xFF, 0xFF000000) + b"BGRs" + bytes(48)
    (ROOT / "Icon.bmp").write_bytes(struct.pack("<2sIHHI", b"BM", 122 + len(raw), 0, 0, 122) + v4 + raw)
    sizes = (16, 20, 24, 32, 40, 48, 64, 128, 256)
    blobs = []
    for n in sizes:
        b = io.BytesIO(); at[n].save(b, "PNG"); blobs.append(b.getvalue())
    off, head, body = 6 + 16 * len(sizes), struct.pack("<HHH", 0, 1, len(sizes)), b""
    for n, b in zip(sizes, blobs):
        head += struct.pack("<BBBBHHII", n % 256, n % 256, 0, 0, 1, 32, len(b), off + len(body)); body += b
    (ROOT / "Icon.ico").write_bytes(head + body)
    if "--sheet" in sys.argv:
        s = Image.new("RGBA", (1180, 560), (38, 42, 52, 255)); x = 20
        s.alpha_composite(at[512], (20, 24)); x = 560; y = 24
        for n in (128, 64, 48, 32, 24, 16):
            k = 1 if n == 128 else 2
            for m in {k, 1}:
                im = at[n].resize((n * m, n * m), Image.NEAREST); s.alpha_composite(im, (x if m == 1 else x + 150, y))
            y += max(n, n * k if n != 128 else n) // (1) + 4 if n > 48 else n * 2 + 6
        s.alpha_composite(at[256], (900, 24))
        s.save(sys.argv[sys.argv.index("--sheet") + 1])


main()

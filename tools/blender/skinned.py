"""Big monsters as one continuous skin on a skeleton, with keyed clips. Writes Data/meshes/<name>.rig (read by SkinnedRig.cs).

    blender -b -P tools/blender/skinned.py

Flesh is blobs, each tied to a bone, melted into one mesh; a vertex takes the two bones whose flesh is nearest. Horn and
claw ride one bone. Clips are functions of 0..1; legs are solved from where the foot is, so a planted foot never slides.
Axes are kit.py's (+y up, +z front); a man is about 1.75 tall, and the game scales by the troop's size.
"""
import math, os, struct, sys
from mathutils import Matrix

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
from monsters import V, Part, horn, spikes, sculpt, distance, ball, cap, eye, ROOT, PELT, SKINB

SIDES = (("L", -1), ("R", 1))

# ---------- Harrock: tall, starved, antlered ----------

BONES = [("hips", None, V(0, 0.92, -0.05)), ("spine", "hips", V(0, 1.08, -0.03)), ("chest", "spine", V(0, 1.28, 0.0)),
         ("neck", "chest", V(0, 1.52, 0.08)), ("head", "neck", V(0, 1.68, 0.22))]
for n, s in SIDES:
    BONES += [("arm" + n, "chest", V(s * 0.26, 1.44, 0.02)), ("fore" + n, "arm" + n, V(s * 0.40, 1.02, -0.05)), ("hand" + n, "fore" + n, V(s * 0.43, 0.60, 0.11)),
              ("thigh" + n, "hips", V(s * 0.13, 0.90, -0.05)), ("shin" + n, "thigh" + n, V(s * 0.18, 0.55, 0.15)), ("foot" + n, "shin" + n, V(s * 0.17, 0.25, -0.12))]
NAMES = [b[0] for b in BONES]
BIND = {n: p for n, _, p in BONES}
PARENT = {n: q for n, q, _ in BONES}
TOE = {n: V(s * 0.18, 0.035, 0.05) for n, s in SIDES}


def harrock():
    flesh = []  # (bone, blob)

    def add(bone, *blobs):
        flesh.extend((bone, b) for b in blobs)

    add("hips", cap((-0.09, 0.92, -0.05), (0.09, 0.92, -0.05), 0.11, 0.11, SKINB, 0.8))
    add("spine", cap((0, 0.96, -0.05), (0, 1.22, -0.03), 0.085, 0.08, SKINB, 0.7))
    add("chest", cap((0, 1.26, 0.0), (0, 1.44, 0.01), 0.16, 0.20, SKINB), cap((-0.24, 1.45, 0.0), (0.24, 1.45, 0.0), 0.085, 0.085, SKINB))
    add("chest", cap((0, 1.42, -0.09), (0, 1.58, 0.02), 0.13, 0.09, PELT))
    for s in (-1, 1):
        for y in (1.24, 1.32, 1.40):
            add("chest", cap((s * 0.02, y - 0.02, 0.18), (s * 0.19, y + 0.04, 0.02), 0.028, 0.026, 9, 0.85))
        add("chest", ball(s * 0.27, 1.52, -0.04, 0.11, PELT, 0.9))
    for y in (1.0, 1.12, 1.26, 1.40):
        add("spine" if y < 1.2 else "chest", ball(0, y, -0.16, 0.036, 9, 0.8))
    add("neck", cap((0, 1.50, 0.06), (0, 1.66, 0.19), 0.085, 0.07, SKINB, 0.85), cap((0, 1.52, 0.02), (0, 1.64, 0.12), 0.08, 0.06, PELT))
    add("head", ball(0, 1.71, 0.22, 0.095, 9), cap((0, 1.69, 0.28), (0, 1.53, 0.47), 0.062, 0.028, 9),
        cap((-0.05, 1.59, 0.29), (0, 1.48, 0.42), 0.030, 0.018, 9, 0.7), cap((0.05, 1.59, 0.29), (0, 1.48, 0.42), 0.030, 0.018, 9, 0.7))
    for n, s in SIDES:
        a, e, w, hip, knee, hock = BIND["arm" + n], BIND["fore" + n], BIND["hand" + n], BIND["thigh" + n], BIND["shin" + n], BIND["foot" + n]
        tip = V(s * 0.44, 0.43, 0.19)
        add("arm" + n, cap(a, e, 0.062, 0.038, SKINB), ball(*a, 0.085, SKINB))
        add("fore" + n, ball(*e, 0.058, 9, 0.8), cap(e, w, 0.042, 0.032, SKINB), ball(*e.lerp(w, 0.5), 0.045, 9, 0.8))
        add("hand" + n, ball(*w, 0.050, 9, 0.8), cap(w, tip, 0.036, 0.026, PELT))
        add("thigh" + n, cap(hip, knee, 0.085, 0.048, SKINB))
        add("shin" + n, ball(*knee, 0.062, 9, 0.8), cap(knee, hock, 0.046, 0.030, SKINB))
        add("foot" + n, ball(*hock, 0.044, 9, 0.8), cap(hock, TOE[n], 0.032, 0.030, PELT), cap(TOE[n], TOE[n] + V(0, -0.005, 0.09), 0.038, 0.020, PELT))

    skin = Part()
    sculpt(skin, [b for _, b in flesh], 3600, voxel=0.015, shade=0.95, mottle=0.12)

    def weights(v):
        near = {}
        for bone, blob in flesh:
            d = distance(v, blob)
            if d < near.get(bone, 9):
                near[bone] = d
        (a, da), (b, db) = sorted(near.items(), key=lambda kv: kv[1])[:2]
        # two bones only where their flesh meets; elsewhere the nearer has it all
        w = 1 - 0.5 * max(0, 1 - (db - da) / 0.055)
        return NAMES.index(a), NAMES.index(b), w

    tris = [(pts, slot, greys, normals, [weights(v) for v in pts]) for pts, slot, greys, normals in skin.t]

    def rigid(bone, part):
        w = (NAMES.index(bone), NAMES.index(bone), 1.0)
        tris.extend((pts, slot, greys, normals, [w] * 3) for pts, slot, greys, normals in part.t)

    h = Part()
    at = V(0, 1.71, 0.22)
    for s in (-1, 1):
        eye(h, s * 0.052, 1.70, 0.315, 0.022, 0.016)
        beam = [at + V(s * x, y, z) for x, y, z in ((0.05, 0.07, -0.02), (0.22, 0.21, -0.08), (0.42, 0.31, -0.07), (0.55, 0.49, -0.01), (0.56, 0.69, 0.05))]
        horn(h, beam, [0.036, 0.030, 0.024, 0.016, 0.002], 0, 0.9, 6)
        for k, tip in ((1, V(s * 0.20, 0.43, 0.02)), (2, V(s * 0.38, 0.55, -0.04)), (3, V(s * 0.74, 0.55, -0.02))):
            horn(h, [beam[k], (beam[k] + at + tip) / 2 + V(0, -0.02, 0.03), at + tip], [0.020, 0.013, 0.001], 0, 0.9, 5)
        horn(h, [at + V(s * 0.07, 0.03, 0.06), at + V(s * 0.16, 0.05, 0.21)], [0.018, 0.001], 0, 0.9, 5)
    rigid("head", h)
    for n, s in SIDES:
        c = Part()
        w, tip = BIND["hand" + n], V(s * 0.44, 0.43, 0.19)
        for x in (-0.05, 0.0, 0.05):
            horn(c, [tip + V(x * 0.4, 0.01, 0), tip + V(x, -0.12, 0.05), tip + V(x * 1.3, -0.23, 0.12)], [0.020, 0.013, 0.001], 0, 0.9, 4)
        rigid("hand" + n, c)
        m = Part()
        spikes(m, [(V(s * x, y, -0.07), V(s, 0.5, -0.5)) for x, y in ((0.25, 1.50), (0.30, 1.58), (0.18, 1.60))], 0.24, 0.05, PELT, V(0, -1.0, -0.4))
        rigid("chest", m)
    for y in (1.16, 1.31, 1.46, 1.58):
        q = Part()
        horn(q, [V(0, y, -0.17), V(0, y + 0.09, -0.33)], [0.030, 0.002], 0, 0.8, 5)
        rigid("spine" if y < 1.2 else "chest", q)
    return tris


# ---------- posing ----------

def rot(x=0, y=0, z=0):
    """Degrees. +x tips the top forward, +y turns to the left, +z rolls."""
    return Matrix.Rotation(math.radians(z), 4, "Z") @ Matrix.Rotation(math.radians(y), 4, "Y") @ Matrix.Rotation(math.radians(x), 4, "X")


def aim(frm, to, bind_from, bind_to):
    """The world matrix of a bone laid from `frm` to `to`, turned in the least way from how it lay when bound."""
    q = (bind_to - bind_from).rotation_difference(to - frm)
    return Matrix.Translation(frm) @ q.to_matrix().to_4x4()


def pose(root=V(0, 0, 0), turn=None, feet=None):
    """`turn`: bone -> local rotation. `feet`: side -> (forward, up) of the toe from where it stands. Returns skinning matrices."""
    turn, feet = turn or {}, feet or {}
    world = {}
    for n in NAMES:
        p = PARENT[n]
        if p is None:
            world[n] = Matrix.Translation(BIND[n] + root) @ turn.get(n, Matrix())
        elif not n.startswith(("thigh", "shin", "foot")):
            world[n] = world[p] @ Matrix.Translation(BIND[n] - BIND[p]) @ turn.get(n, Matrix())
    for side, _ in SIDES:
        th, sh, ft = "thigh" + side, "shin" + side, "foot" + side
        hip = world["hips"] @ (BIND[th] - BIND["hips"])
        ahead, up = feet.get(side, (0, 0))
        toe = TOE[side] + V(0, up, ahead)
        hock = toe + (BIND[ft] - TOE[side]) + V(0, up * 0.25, -up * 0.3)
        a, b = (BIND[sh] - BIND[th]).length, (BIND[ft] - BIND[sh]).length
        d = hock - hip
        reach = max(abs(a - b) + 0.01, min(a + b - 0.005, d.length))
        d.normalize()
        along = (a * a - b * b + reach * reach) / (2 * reach)
        out = math.sqrt(max(0, a * a - along * along))
        bend = V(0, 0, 1) - d * d.z  # the knee goes forward
        knee = hip + d * along + bend.normalized() * out
        end = hip + d * reach
        world[th] = aim(hip, knee, BIND[th], BIND[sh])
        world[sh] = aim(knee, end, BIND[sh], BIND[ft])
        world[ft] = aim(end, end + (toe - hock), BIND[ft], TOE[side])
    return [world[n] @ Matrix.Translation(-BIND[n]) for n in NAMES]


def smooth(t):
    t = max(0, min(1, t))
    return t * t * (3 - 2 * t)


def keys(t, *frames):
    """Frames of (time, value...) eased between."""
    if t <= frames[0][0]:
        return frames[0][1:]
    for a, b in zip(frames, frames[1:]):
        if t <= b[0]:
            k = smooth((t - a[0]) / (b[0] - a[0]))
            return tuple(x + (y - x) * k for x, y in zip(a[1:], b[1:]))
    return frames[-1][1:]


def both(**angles):
    """The same for both arms, mirrored: arm=(x, out), fore=x, hand=x."""
    t = {}
    for side, s in SIDES:
        t["arm" + side] = rot(angles["arm"][0], 0, s * angles["arm"][1])
        t["fore" + side] = rot(angles["fore"])
        t["hand" + side] = rot(angles["hand"])
    return t


# Arm angles: -x swings the hand forward and up, +out lifts it away from the side.

def idle(t):
    a = t * math.tau
    breath = math.sin(a)
    turn = {"spine": rot(3 + breath * 1.5), "chest": rot(4 - breath * 2.5), "neck": rot(-4, math.sin(a) * 8), "head": rot(2 + math.sin(a * 2) * 3, math.sin(a - 0.8) * 22, math.sin(a * 2 + 1) * 7)}
    turn.update(both(arm=(-6 + breath * 3, 4 + breath * 2), fore=-14 - breath * 5, hand=-8 + math.sin(a * 3) * 10))
    return pose(V(math.sin(a) * 0.012, -0.015 + breath * 0.012, 0), turn)


def gait(t, half, duty, bob, lean, lift, swing):
    """The foot path of Motion.cs `Gait.Foot`, so the clip covers the ground the game thinks it does."""
    feet = {}
    for side, offset in (("L", 0.0), ("R", 0.5)):
        c = (t + offset) % 1
        if c < duty:
            feet[side] = (half * (1 - 2 * c / duty), 0)
        else:
            k = (c - duty) / (1 - duty)
            feet[side] = (half * (2 * smooth(k) - 1), math.sin(k * math.pi) * lift)
    a = t * math.tau
    turn = {"hips": rot(lean * 0.3, math.sin(a) * 9, math.sin(a) * 4), "spine": rot(lean * 0.4 + math.cos(a * 2) * 3, -math.sin(a) * 8),
            "chest": rot(lean * 0.3 + math.cos(a * 2 - 0.7) * 4, -math.sin(a) * 9), "neck": rot(-lean * 0.45), "head": rot(-lean * 0.35 + math.cos(a * 2 - 1.4) * 5, math.sin(a) * 6)}
    for side, s in SIDES:
        sway = math.cos(a) * s  # an arm goes with the other side's leg
        turn["arm" + side] = rot(6 + sway * swing * 0.65, 0, s * 9)  # long arms hang back, the elbow giving on the way through
        turn["fore" + side] = rot(-12 + min(0, sway) * swing * 0.3)
        turn["hand" + side] = rot(-6 + math.sin(a - 1.2) * 14 * s)
    return pose(V(math.sin(a) * 0.025, -0.06 + math.cos(a * 2) * bob, 0), turn, feet)


def walk(t):
    return gait(t, 0.32, 0.62, 0.035, 14, 0.20, 24)


def run(t):
    return gait(t, 0.42, 0.34, 0.085, 36, 0.34, 52)


def attack(t):
    """0-0.45 it rears and hangs there, 0.45-0.62 both hands come down, then it hauls itself back."""
    y, z, spine, chest, neck, arm, out, fore, hand, step = keys(
        t,
        (0.00, -0.02, 0.00, 4, 4, -4, -6, 4, -14, -8, 0.00),
        (0.30, 0.06, -0.12, -14, -18, -8, -150, 30, -45, -30, 0.06),
        (0.45, 0.08, -0.14, -18, -22, -10, -165, 34, -55, -40, 0.10),
        (0.56, -0.20, 0.22, 30, 26, -18, -75, 6, -10, 20, 0.30),
        (0.68, -0.26, 0.24, 36, 30, -26, -34, -2, -8, 30, 0.30),
        (1.00, -0.02, 0.00, 4, 4, -4, -6, 4, -14, -8, 0.00))
    turn = {"spine": rot(spine), "chest": rot(chest), "neck": rot(neck), "head": rot(neck * 1.4)}
    turn.update(both(arm=(arm, out), fore=fore, hand=hand))
    return pose(V(0, y, z), turn, {"L": (step, math.sin(min(1, t / 0.5) * math.pi) * 0.12), "R": (-step * 0.4, 0)})


def leap(t):
    """Gathers, flings itself out long, folds, and takes the landing in its knees. The game carries it along the arc."""
    y, spine, arm, out, fore, up, ahead = keys(
        t,
        (0.00, -0.30, 34, 40, 10, -20, 0.00, 0.00),
        (0.18, 0.05, -10, -150, 28, -20, 0.05, -0.32),
        (0.55, 0.02, 12, -120, 40, -50, 0.42, 0.10),
        (0.82, 0.00, -8, -165, 26, -40, 0.26, 0.34),
        (1.00, -0.34, 40, -30, 12, -15, 0.00, 0.12))
    turn = {"spine": rot(spine * 0.5), "chest": rot(spine * 0.5), "neck": rot(-spine * 0.4), "head": rot(-spine * 0.4)}
    turn.update(both(arm=(arm, out), fore=fore, hand=-20))
    return pose(V(0, y, 0), turn, {"L": (ahead, up), "R": (ahead - 0.08, up * 0.8)})


def die(t):
    """The knees go, the arms drop, the head last. The game lays the whole of it over."""
    k, late = smooth(t / 0.7), smooth((t - 0.3) / 0.7)
    turn = {"spine": rot(16 * k, 0, 8 * k), "chest": rot(22 * k, 12 * k), "neck": rot(28 * late), "head": rot(30 * late, 0, 20 * late)}
    turn.update(both(arm=(-18 * k, 14 * k), fore=-30 * k + 20 * late, hand=24 * late))
    return pose(V(0, -0.42 * k, -0.08 * k), turn, {"L": (0.10 * k, 0), "R": (-0.14 * k, 0)})


CLIPS = [("idle", idle, 48), ("walk", walk, 32), ("run", run, 24), ("attack", attack, 48), ("leap", leap, 32), ("die", die, 24)]
LOOPS = ("idle", "walk", "run")


def write(name, tris):
    path = os.path.join(ROOT, "Data", "meshes", name + ".rig")
    with open(path, "wb") as f:
        f.write(b"RIG1" + struct.pack("<II", len(NAMES), len(tris) * 3))
        for pts, slot, greys, normals, ws in tris:
            for v, grey, n, (a, b, w) in zip(pts, greys, normals, ws):
                g = grey[0] if isinstance(grey, tuple) else grey
                f.write(struct.pack("<6f4Bf", v.x, v.y, v.z, n.x, n.y, n.z, slot, int(round(max(0, min(1, g)) * 255)), a, b, w))
        f.write(struct.pack("<I", len(CLIPS)))
        for clip, fn, frames in CLIPS:
            f.write(struct.pack("<H", len(clip)) + clip.encode() + struct.pack("<IB", frames, clip in LOOPS))
            for i in range(frames):
                for m in fn(i / (frames if clip in LOOPS else frames - 1)):
                    f.write(struct.pack("<12f", *m[0], *m[1], *m[2]))
    print(f"{name}: {len(tris)} tris, {len(NAMES)} bones, {len(CLIPS)} clips")


write("harrock", harrock())

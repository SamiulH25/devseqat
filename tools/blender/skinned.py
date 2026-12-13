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

class Skeleton:
    """`bones`: (name, parent, bind position). `legs`: (upper, lower, foot, toe position, way the middle joint points),
    solved from where the toe is."""

    def __init__(self, bones, legs):
        self.names = [b[0] for b in bones]
        self.bind = {n: p for n, _, p in bones}
        self.parent = {n: q for n, q, _ in bones}
        self.legs = legs
        self.solved = {n for leg in legs for n in leg[:3]}


def biped(hips, spine, chest, neck, head, arm, elbow, wrist, hip, knee, ankle, toe):
    bones = [("hips", None, V(0, *hips)), ("spine", "hips", V(0, *spine)), ("chest", "spine", V(0, *chest)),
             ("neck", "chest", V(0, *neck)), ("head", "neck", V(0, *head))]
    legs = []
    for n, s in SIDES:
        m = lambda p: V(s * p[0], p[1], p[2])
        bones += [("arm" + n, "chest", m(arm)), ("fore" + n, "arm" + n, m(elbow)), ("hand" + n, "fore" + n, m(wrist)),
                  ("thigh" + n, "hips", m(hip)), ("shin" + n, "thigh" + n, m(knee)), ("foot" + n, "shin" + n, m(ankle))]
        legs.append(("thigh" + n, "shin" + n, "foot" + n, m(toe), V(0, 0, 1)))
    return Skeleton(bones, legs)


def quadruped(spine_bones, front, hind, front_bend, hind_bend):
    """`front` and `hind`: shoulder, elbow, wrist, toe on the +x side. Legs are FL, FR, HL, HR."""
    bones, legs = [(n, p, V(*at)) for n, p, at in spine_bones], []
    for tag, parent, pts, bend in (("f", "chest", front, front_bend), ("h", "hips", hind, hind_bend)):
        for n, s in SIDES:
            m = [V(s * p[0], p[1], p[2]) for p in pts]
            names = [tag + part + n for part in ("up", "low", "paw")]
            bones += [(names[0], parent, m[0]), (names[1], names[0], m[1]), (names[2], names[1], m[2])]
            legs.append((*names, m[3], V(s * bend[0], bend[1], bend[2])))
    return Skeleton(bones, legs)


HARROCK = biped((0.92, -0.05), (1.08, -0.03), (1.28, 0.0), (1.52, 0.08), (1.68, 0.22),
                (0.26, 1.44, 0.02), (0.40, 1.02, -0.05), (0.43, 0.60, 0.11),
                (0.13, 0.90, -0.05), (0.18, 0.55, 0.15), (0.17, 0.25, -0.12), (0.18, 0.035, 0.05))
SODLING = biped((0.74, -0.04), (0.90, 0.0), (1.08, 0.04), (1.28, 0.14), (1.38, 0.24),
                (0.21, 1.20, 0.06), (0.31, 0.88, 0.04), (0.33, 0.56, 0.12),
                (0.11, 0.72, -0.04), (0.15, 0.42, 0.10), (0.14, 0.14, -0.05), (0.15, 0.035, 0.05))
BRUTE = biped((0.74, -0.04), (0.92, -0.02), (1.18, 0.0), (1.46, 0.06), (1.60, 0.14),
              (0.40, 1.40, 0.0), (0.56, 1.02, -0.02), (0.60, 0.64, 0.08),
              (0.21, 0.72, -0.03), (0.25, 0.42, 0.10), (0.25, 0.14, -0.04), (0.26, 0.04, 0.10))
WHINNER = quadruped((("hips", None, (0, 0.66, -0.34)), ("spine", "hips", (0, 0.68, -0.10)), ("chest", "spine", (0, 0.68, 0.18)),
                     ("neck", "chest", (0, 0.72, 0.36)), ("head", "neck", (0, 0.86, 0.50)), ("jaw", "head", (0, 0.81, 0.54)),
                     ("tail", "hips", (0, 0.70, -0.42)), ("tip", "tail", (0, 0.60, -0.64))),
                    ((0.12, 0.62, 0.26), (0.13, 0.38, 0.18), (0.13, 0.13, 0.28), (0.13, 0.03, 0.36)),
                    ((0.12, 0.62, -0.34), (0.14, 0.40, -0.19), (0.13, 0.19, -0.42), (0.13, 0.03, -0.33)),
                    (0, 0, -1), (0, 0, 1))
GRUBBER = quadruped((("hips", None, (0, 0.40, -0.22)), ("chest", "hips", (0, 0.42, 0.10)), ("head", "chest", (0, 0.40, 0.38)), ("jaw", "head", (0, 0.34, 0.44))),
                    ((0.17, 0.40, 0.18), (0.38, 0.36, 0.14), (0.41, 0.14, 0.30), (0.42, 0.03, 0.40)),
                    ((0.16, 0.38, -0.24), (0.35, 0.34, -0.16), (0.37, 0.13, -0.34), (0.38, 0.03, -0.25)),
                    (0.7, 1, -0.2), (0.7, 1, 0.2))


def skinned(sk, flesh, tris, voxel, mottle=0.12):
    """The flesh, (bone, blob) pairs, melted into one skin; each vertex takes the two bones whose flesh is nearest."""
    skin = Part()
    sculpt(skin, [b for _, b in flesh], tris, voxel=voxel, shade=0.95, mottle=mottle)

    def weights(v):
        near = {}
        for bone, blob in flesh:
            d = distance(v, blob)
            if d < near.get(bone, 9):
                near[bone] = d
        (a, da), (b, db) = sorted(near.items(), key=lambda kv: kv[1])[:2]
        # two bones only where their flesh meets; elsewhere the nearer has it all
        w = 1 - 0.5 * max(0, 1 - (db - da) / 0.055)
        return sk.names.index(a), sk.names.index(b), w

    return [(pts, slot, greys, normals, [weights(v) for v in pts]) for pts, slot, greys, normals in skin.t]


def rigid(sk, tris, bone, part):
    """Horn, claw, tooth and eye: carried whole by one bone."""
    w = (sk.names.index(bone), sk.names.index(bone), 1.0)
    tris.extend((pts, slot, greys, normals, [w] * 3) for pts, slot, greys, normals in part.t)


def harrock():
    sk = HARROCK
    BIND = sk.bind
    TOE = {n: V(s * 0.18, 0.035, 0.05) for n, s in SIDES}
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

    tris = skinned(sk, flesh, 3600, 0.015)

    h = Part()
    at = V(0, 1.71, 0.22)
    for s in (-1, 1):
        eye(h, s * 0.052, 1.70, 0.315, 0.022, 0.016)
        beam = [at + V(s * x, y, z) for x, y, z in ((0.05, 0.07, -0.02), (0.22, 0.21, -0.08), (0.42, 0.31, -0.07), (0.55, 0.49, -0.01), (0.56, 0.69, 0.05))]
        horn(h, beam, [0.036, 0.030, 0.024, 0.016, 0.002], 0, 0.9, 6)
        for k, tip in ((1, V(s * 0.20, 0.43, 0.02)), (2, V(s * 0.38, 0.55, -0.04)), (3, V(s * 0.74, 0.55, -0.02))):
            horn(h, [beam[k], (beam[k] + at + tip) / 2 + V(0, -0.02, 0.03), at + tip], [0.020, 0.013, 0.001], 0, 0.9, 5)
        horn(h, [at + V(s * 0.07, 0.03, 0.06), at + V(s * 0.16, 0.05, 0.21)], [0.018, 0.001], 0, 0.9, 5)
    rigid(sk, tris, "head", h)
    for n, s in SIDES:
        c = Part()
        w, tip = BIND["hand" + n], V(s * 0.44, 0.43, 0.19)
        for x in (-0.05, 0.0, 0.05):
            horn(c, [tip + V(x * 0.4, 0.01, 0), tip + V(x, -0.12, 0.05), tip + V(x * 1.3, -0.23, 0.12)], [0.020, 0.013, 0.001], 0, 0.9, 4)
        rigid(sk, tris, "hand" + n, c)
        m = Part()
        spikes(m, [(V(s * x, y, -0.07), V(s, 0.5, -0.5)) for x, y in ((0.25, 1.50), (0.30, 1.58), (0.18, 1.60))], 0.24, 0.05, PELT, V(0, -1.0, -0.4))
        rigid(sk, tris, "chest", m)
    for y in (1.16, 1.31, 1.46, 1.58):
        q = Part()
        horn(q, [V(0, y, -0.17), V(0, y + 0.09, -0.33)], [0.030, 0.002], 0, 0.8, 5)
        rigid(sk, tris, "spine" if y < 1.2 else "chest", q)
    return tris


# ---------- Sodling: a drowned thing, hunched, hung with weed ----------

def sodling():
    sk = SODLING
    B = sk.bind
    flesh = []

    def add(bone, *blobs):
        flesh.extend((bone, b) for b in blobs)

    add("hips", cap((-0.06, 0.74, -0.04), (0.06, 0.74, -0.04), 0.095, 0.095, SKINB, 0.75))
    add("spine", cap((0, 0.78, -0.02), (0, 1.00, 0.02), 0.095, 0.12, SKINB), ball(0.05, 0.86, 0.09, 0.085, 9, 0.9))
    add("chest", cap((0, 1.02, 0.02), (0, 1.18, 0.04), 0.14, 0.13, 9, 0.8), cap((-0.18, 1.20, 0.04), (0.18, 1.18, 0.04), 0.085, 0.080, SKINB),
        cap((0, 1.14, -0.07), (0, 1.28, 0.03), 0.12, 0.08, SKINB, 0.85))
    add("neck", cap((0, 1.24, 0.10), (0, 1.36, 0.22), 0.065, 0.055, SKINB))
    add("head", ball(0, 1.43, 0.26, 0.10, 9), cap((0, 1.37, 0.30), (0, 1.27, 0.32), 0.070, 0.045, SKINB, 0.8))
    for n, s in SIDES:
        a, e, w, hip, knee, ankle, toe = B["arm" + n], B["fore" + n], B["hand" + n], B["thigh" + n], B["shin" + n], B["foot" + n], sk.legs[0 if s < 0 else 1][3]
        add("arm" + n, ball(*a, 0.078, SKINB), cap(a, e, 0.056, 0.046, SKINB))
        add("fore" + n, cap(e, w, 0.050, 0.056, SKINB, 0.9))
        add("hand" + n, ball(*w, 0.062, PELT, 0.9), cap(w, w + V(s * 0.01, -0.13, 0.05), 0.048, 0.024, PELT))
        add("thigh" + n, cap(hip, knee, 0.078, 0.052, SKINB))
        add("shin" + n, cap(knee, ankle, 0.052, 0.036, SKINB))
        add("foot" + n, cap(ankle, toe, 0.040, 0.036, PELT), cap(toe, toe + V(0, -0.005, 0.07), 0.042, 0.022, PELT))
    tris = skinned(sk, flesh, 1500, 0.017, 0.16)

    h = Part()
    for s in (-1, 1):
        eye(h, s * 0.04, 1.445, 0.355, 0.022, 0.018)
    h.poly([V(-0.04, 1.37, 0.372), V(0, 1.29, 0.370), V(0.04, 1.37, 0.372), V(0, 1.385, 0.376)], 13, 0.15, V(0, 0, 1))
    spikes(h, [(V(x, 1.50, 0.22), V(x * 4, 0.1, -0.2)) for x in (-0.06, -0.02, 0.03, 0.06)], 0.28, 0.030, PELT, V(0, -2.4, 0))
    rigid(sk, tris, "head", h)
    weed = Part()
    spikes(weed, [(V(x, 1.18, 0.07), V(x * 2, -1, 0.3)) for x in (-0.18, -0.08, 0.04, 0.16)], 0.36, 0.070, PELT, V(0, -2.0, 0))
    rigid(sk, tris, "chest", weed)
    skirt = Part()
    spikes(skirt, [(V(x, 0.74, z), V(x * 2, -1, z)) for x, z in ((-0.13, 0.05), (0.12, 0.06), (0.0, -0.12), (-0.09, -0.09), (0.1, -0.08))], 0.30, 0.070, PELT, V(0, -2.0, 0))
    rigid(sk, tris, "hips", skirt)
    for n, s in SIDES:
        c = Part()
        w = B["hand" + n]
        for x in (-0.04, 0.0, 0.04):
            horn(c, [w + V(x * 0.5, -0.11, 0.05), w + V(x, -0.19, 0.09)], [0.014, 0.001], 0, 0.8, 4)
        rigid(sk, tris, "hand" + n, c)
    return tris


# ---------- Whinner: a hound with no flesh on it ----------

def whinner():
    sk = WHINNER
    B = sk.bind
    flesh = []

    def add(bone, *blobs):
        flesh.extend((bone, b) for b in blobs)

    add("hips", cap((0, 0.65, -0.38), (0, 0.66, -0.28), 0.10, 0.085, SKINB))
    add("spine", cap((0, 0.68, -0.26), (0, 0.67, 0.04), 0.060, 0.095, SKINB, 0.85))
    add("chest", cap((0, 0.63, 0.14), (0, 0.67, 0.26), 0.17, 0.13, SKINB))
    for s in (-1, 1):
        for z in (0.08, 0.16, 0.24):
            add("chest", cap((s * 0.14, 0.57, z), (s * 0.06, 0.75, z - 0.03), 0.022, 0.022, 9, 0.8))
    add("neck", cap((0, 0.70, 0.32), (0, 0.84, 0.47), 0.085, 0.062, PELT))
    add("head", ball(0, 0.88, 0.50, 0.085, SKINB), cap((0, 0.87, 0.55), (0, 0.83, 0.76), 0.050, 0.022, 9))
    add("jaw", cap((0, 0.80, 0.53), (0, 0.74, 0.71), 0.038, 0.016, SKINB, 0.7))
    add("tail", cap(B["tail"], B["tip"], 0.045, 0.028, SKINB))
    add("tip", cap(B["tip"], V(0, 0.52, -0.86), 0.028, 0.008, PELT))
    for i, (up, low, paw, toe, _) in enumerate(sk.legs):
        hind = i >= 2
        add(up, ball(*B[up], 0.085 if hind else 0.072, SKINB), cap(B[up], B[low], 0.066 if hind else 0.050, 0.034, SKINB))
        add(low, ball(*B[low], 0.040, 9, 0.8), cap(B[low], B[paw], 0.032, 0.022, SKINB))
        add(paw, cap(B[paw], toe, 0.025, 0.026, PELT), cap(toe, toe + V(0, -0.005, 0.045), 0.030, 0.018, PELT))
    tris = skinned(sk, flesh, 1600, 0.012, 0.08)

    for bone, y, z, h in (("neck", 0.80, 0.40, 0.18), ("chest", 0.77, 0.26, 0.30), ("chest", 0.78, 0.14, 0.27), ("spine", 0.75, 0.0, 0.18), ("spine", 0.74, -0.14, 0.14), ("hips", 0.74, -0.32, 0.12)):
        q = Part()
        horn(q, [V(0, y, z), V(0, y + h, z - h * 0.8)], [0.026, 0.001], 0, 0.8, 4)
        rigid(sk, tris, bone, q)
    head, jaw = Part(), Part()
    for s in (-1, 1):
        eye(head, s * 0.045, 0.895, 0.574, 0.022, 0.012)
        horn(head, [V(s * 0.05, 0.94, 0.49), V(s * 0.14, 1.07, 0.44), V(s * 0.13, 1.17, 0.48)], [0.022, 0.013, 0.001], 0, 0.9, 5)
        for z in (0.64, 0.70):
            horn(head, [V(s * 0.026, 0.828, z), V(s * 0.030, 0.768, z + 0.01)], [0.009, 0.001], 0, 0.95, 4)
        horn(jaw, [V(s * 0.020, 0.765, 0.68), V(s * 0.024, 0.815, 0.70)], [0.008, 0.001], 0, 0.95, 4)
    rigid(sk, tris, "head", head)
    rigid(sk, tris, "jaw", jaw)
    return tris


# ---------- Grubber: a low plated digger ----------

def grubber():
    sk = GRUBBER
    B = sk.bind
    flesh = []

    def add(bone, *blobs):
        flesh.extend((bone, b) for b in blobs)

    add("hips", cap((0, 0.38, -0.30), (0, 0.40, -0.08), 0.15, 0.21, SKINB))
    add("chest", cap((0, 0.42, -0.04), (0, 0.42, 0.20), 0.22, 0.19, SKINB), cap((0, 0.34, 0.24), (0, 0.36, 0.32), 0.14, 0.12, 9, 0.85))
    for bone, z, r in (("chest", 0.20, 0.19), ("chest", 0.04, 0.20), ("hips", -0.12, 0.17), ("hips", -0.26, 0.12)):
        add(bone, cap((-0.07, 0.53 + r * 0.2, z), (0.07, 0.53 + r * 0.2, z), r * 0.66, r * 0.66, PELT, 0.9))
    add("head", ball(0, 0.39, 0.42, 0.11, SKINB), cap((0, 0.38, 0.47), (0, 0.35, 0.59), 0.075, 0.040, 9), cap((-0.08, 0.45, 0.44), (0.08, 0.45, 0.44), 0.055, 0.055, PELT))
    add("jaw", cap((0, 0.32, 0.42), (0, 0.29, 0.55), 0.052, 0.028, SKINB, 0.7))
    for i, (up, low, paw, toe, _) in enumerate(sk.legs):
        front = i < 2
        add(up, cap(B[up], B[low], 0.085 if front else 0.075, 0.062, SKINB))
        add(low, cap(B[low], B[paw], 0.064, 0.056, SKINB, 0.9))
        add(paw, ball(*B[paw], 0.085 if front else 0.060, PELT, 0.9), cap(B[paw], toe, 0.072 if front else 0.050, 0.042, PELT))
    tris = skinned(sk, flesh, 1500, 0.017)

    for bone, z in (("chest", 0.16), ("chest", 0.0), ("hips", -0.16)):
        q = Part()
        horn(q, [V(0, 0.66, z), V(0, 0.82, z - 0.13)], [0.045, 0.002], 0, 0.7, 4)
        rigid(sk, tris, bone, q)
    head = Part()
    for s in (-1, 1):
        eye(head, s * 0.055, 0.42, 0.522, 0.016, 0.011)
        horn(head, [V(s * 0.07, 0.34, 0.50), V(s * 0.15, 0.30, 0.61), V(s * 0.03, 0.29, 0.70)], [0.030, 0.020, 0.001], 0, 0.9, 5)
    rigid(sk, tris, "head", head)
    for i, (up, low, paw, toe, _) in enumerate(sk.legs):
        c = Part()
        size = 1.0 if i < 2 else 0.55
        for x in (-0.07, 0.0, 0.07):
            horn(c, [toe + V(x * 0.6, 0.03, -0.02), toe + V(x, 0.02, 0.12 * size), toe + V(x * 1.2, -0.03, 0.22 * size)], [0.030 * size, 0.018 * size, 0.001], 0, 0.85, 4)
        rigid(sk, tris, paw, c)
    return tris


# ---------- the heavy ones: one frame, each its own flesh ----------

def limbs(add, sk, arm, fore, hand, thigh, shin, foot, skin, low, hand_slot, foot_slot):
    """Thick limbs along a biped's bones: radii for arm, forearm, fist, thigh, shin, foot."""
    B = sk.bind
    for n, s in SIDES:
        a, e, w, hip, knee, ankle, toe = B["arm" + n], B["fore" + n], B["hand" + n], B["thigh" + n], B["shin" + n], B["foot" + n], sk.legs[0 if s < 0 else 1][3]
        add("arm" + n, ball(*a, arm * 1.25, skin), cap(a, e, arm, arm * 0.78, skin))
        add("fore" + n, cap(e, w, fore * 0.8, fore, low, 0.9))
        add("hand" + n, ball(*w.lerp(w + V(0, -0.12, 0.03), 0.6), hand, hand_slot, 0.9))
        add("thigh" + n, cap(hip, knee, thigh, thigh * 0.74, skin, 0.9))
        add("shin" + n, cap(knee, ankle, shin, shin * 0.85, low, 0.8))
        add("foot" + n, cap(ankle, toe, foot, foot * 0.95, foot_slot, 0.8), cap(toe, toe + V(0, -0.005, 0.07), foot * 1.05, foot * 0.65, foot_slot, 0.75))


def sallow():
    sk = BRUTE
    B = sk.bind
    flesh = []

    def add(bone, *blobs):
        flesh.extend((bone, b) for b in blobs)

    add("hips", cap((-0.22, 0.80, 0.05), (0.22, 0.80, 0.05), 0.21, 0.21, SKINB, 0.85))
    add("spine", cap((0, 0.76, 0.08), (0, 0.96, 0.13), 0.33, 0.39, SKINB), cap((0, 0.86, 0.30), (0, 0.74, 0.26), 0.23, 0.19, 9, 0.9),
        cap((-0.28, 1.06, 0.02), (0.28, 1.06, 0.02), 0.17, 0.17, SKINB, 0.9))
    add("chest", cap((0, 1.06, 0.02), (0, 1.28, -0.02), 0.33, 0.27, SKINB), cap((-0.26, 1.40, -0.05), (0.26, 1.40, -0.05), 0.19, 0.19, SKINB),
        cap((0, 1.36, -0.17), (0, 1.56, -0.04), 0.25, 0.16, SKINB, 0.8))
    for x, y, z, r, bone in ((0.30, 1.28, 0.10, 0.09, "chest"), (-0.33, 0.94, 0.14, 0.10, "spine"), (0.10, 1.48, -0.28, 0.10, "chest"), (0.35, 0.82, -0.10, 0.09, "hips")):
        add(bone, ball(x, y, z, r, SKINB, 0.7))
    add("neck", cap((0, 1.42, 0.04), (0, 1.58, 0.12), 0.13, 0.12, SKINB, 0.85))
    add("head", ball(0, 1.66, 0.14, 0.15, SKINB), cap((-0.12, 1.60, 0.22), (0.12, 1.60, 0.22), 0.085, 0.085, SKINB), cap((-0.10, 1.52, 0.24), (0.10, 1.52, 0.24), 0.050, 0.050, 9, 0.9))
    limbs(add, sk, 0.125, 0.12, 0.13, 0.18, 0.15, 0.13, SKINB, SKINB, 9, PELT)
    tris = skinned(sk, flesh, 4200, 0.028, 0.14)

    head = Part()
    head.poly([V(-0.14, 1.575, 0.31), V(0, 1.555, 0.338), V(0.14, 1.575, 0.31), V(0, 1.52, 0.325)], 13, 0.2, V(0, 0, 1))
    for x in (-0.10, -0.05, 0.0, 0.05, 0.10):
        horn(head, [V(x, 1.57, 0.33), V(x * 1.1, 1.52, 0.34)], [0.014, 0.001], 0, 0.85, 4)
    for x, y, r in ((-0.075, 1.685, 0.030), (0.075, 1.685, 0.030), (0.0, 1.735, 0.019)):
        eye(head, x, y, 0.285, r, r * 0.7)
    spikes(head, [(V(x, 1.76, 0.10), V(x * 3, 0.2, -0.4)) for x in (-0.09, -0.03, 0.03, 0.09)], 0.36, 0.07, PELT, V(0, -2.0, -0.2))
    rigid(sk, tris, "head", head)
    chest, belly = Part(), Part()
    for x, y, z in ((0.22, 1.04, 0.37), (-0.28, 1.20, 0.25)):
        eye(chest, x, y, z, 0.034, 0.024)
    eye(belly, 0.05, 0.88, 0.51, 0.034, 0.024)
    spikes(chest, [(V(x, y, z), V(x * 2, -1, z)) for x in (-0.34, -0.2, 0.2, 0.34) for y, z in ((1.48, -0.14), (1.36, 0.12))], 0.52, 0.11, PELT, V(0, -2.2, 0))
    rigid(sk, tris, "chest", chest)
    rigid(sk, tris, "spine", belly)
    for n, s in SIDES:
        c = Part()
        w = B["hand" + n]
        for x in (-0.07, 0.0, 0.07):
            horn(c, [w + V(x, -0.15, 0.05), w + V(x * 1.4, -0.30, 0.10)], [0.045, 0.012], 9, 0.9, 5)
        rigid(sk, tris, "hand" + n, c)
    return tris


def gorm():
    sk = BRUTE
    B = sk.bind
    flesh = []

    def add(bone, *blobs):
        flesh.extend((bone, b) for b in blobs)

    add("hips", cap((-0.16, 0.76, 0), (0.16, 0.76, 0), 0.19, 0.19, SKINB, 0.8))
    add("spine", cap((0, 0.88, 0.02), (0, 1.08, 0.02), 0.19, 0.28, SKINB, 0.9), ball(-0.18, 1.12, 0.14, 0.13, SKINB, 0.7))
    add("chest", cap((-0.28, 1.32, -0.04), (0.28, 1.32, -0.04), 0.27, 0.27, SKINB), cap((0, 1.28, -0.20), (0, 1.66, -0.10), 0.30, 0.20, SKINB, 0.85),
        ball(-0.46, 1.50, -0.04, 0.23, PELT), ball(0.48, 1.42, -0.08, 0.20, PELT, 0.9), ball(0.12, 1.66, -0.22, 0.17, PELT, 0.85), ball(0.20, 1.22, 0.18, 0.13, 9, 0.85))
    add("neck", cap((0, 1.42, 0.04), (0, 1.56, 0.12), 0.13, 0.12, SKINB, 0.8))
    add("head", cap((-0.06, 1.60, 0.16), (0.06, 1.60, 0.16), 0.13, 0.13, SKINB), cap((-0.13, 1.68, 0.21), (0.13, 1.68, 0.21), 0.07, 0.07, PELT),
        cap((-0.08, 1.50, 0.21), (0.08, 1.50, 0.21), 0.08, 0.08, SKINB, 0.8))
    limbs(add, sk, 0.14, 0.15, 0.21, 0.17, 0.15, 0.15, SKINB, SKINB, PELT, PELT)
    tris = skinned(sk, flesh, 1900, 0.045, 0.16)  # few faces: it is slabs, not skin

    seams = Part()
    for a, b in ((V(-0.20, 1.34, 0.26), V(-0.04, 1.08, 0.31)), (V(-0.04, 1.08, 0.31), V(0.10, 1.14, 0.30)), (V(0.02, 1.40, 0.27), V(0.18, 1.48, 0.23))):
        side = V(0.020, 0.013, 0)
        seams.poly([a - side, b - side, b + side, a + side], 3, 1.0, V(0, 0, 1))
    for x, y, z, d in ((-0.50, 1.66, -0.06, V(-0.4, 1, 0)), (0.52, 1.56, -0.10, V(0.5, 1, 0)), (0.10, 1.80, -0.26, V(0, 1, -0.5)), (-0.20, 1.62, -0.32, V(-0.2, 0.7, -1))):
        at = V(x, y, z)
        horn(seams, [at - d.normalized() * 0.07, at + d.normalized() * 0.30], [0.08, 0.004], 4, 0.55, 4)
    rigid(sk, tris, "chest", seams)
    head = Part()
    eye(head, -0.065, 1.615, 0.292, 0.036, 0.015)
    eye(head, 0.065, 1.615, 0.292, 0.036, 0.015)
    for s in (-1, 1):
        horn(head, [V(s * 0.12, 1.70, 0.16), V(s * 0.25, 1.81, 0.14)], [0.06, 0.003], 4, 0.55, 4)
    rigid(sk, tris, "head", head)
    for n, s in SIDES:
        c = Part()
        w = B["hand" + n]
        for x, z in ((-0.12, 0.14), (0.12, 0.14), (0.0, 0.22)):
            horn(c, [w + V(x, -0.10, z * 0.6), w + V(x * 1.3, -0.30, z * 1.1)], [0.055, 0.003], 4, 0.6, 4)
        rigid(sk, tris, "hand" + n, c)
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
    """`turn`: bone -> local rotation. `feet`: leg number (a biped's "L"/"R") -> (forward, up) of the toe from where it stands.
    Returns skinning matrices for the skeleton in hand."""
    sk, turn, feet = SK, turn or {}, feet or {}
    feet = {{"L": 0, "R": 1}.get(k, k): v for k, v in feet.items()}
    world = {}
    for n in sk.names:
        p = sk.parent[n]
        if p is None:
            world[n] = Matrix.Translation(sk.bind[n] + root) @ turn.get(n, Matrix())
        elif n not in sk.solved:
            world[n] = world[p] @ Matrix.Translation(sk.bind[n] - sk.bind[p]) @ turn.get(n, Matrix())
    for i, (th, sh, ft, rest, way) in enumerate(sk.legs):
        p = sk.parent[th]
        hip = world[p] @ (sk.bind[th] - sk.bind[p])
        ahead, up = feet.get(i, (0, 0))
        toe = rest + V(0, up, ahead)
        hock = toe + (sk.bind[ft] - rest) + V(0, up * 0.25, -up * 0.3)
        a, b = (sk.bind[sh] - sk.bind[th]).length, (sk.bind[ft] - sk.bind[sh]).length
        d = hock - hip
        reach = max(abs(a - b) + 0.01, min(a + b - 0.005, d.length))
        d.normalize()
        along = (a * a - b * b + reach * reach) / (2 * reach)
        out = math.sqrt(max(0, a * a - along * along))
        bend = way - d * way.dot(d)
        knee = hip + d * along + bend.normalized() * out
        end = hip + d * reach
        world[th] = aim(hip, knee, sk.bind[th], sk.bind[sh])
        world[sh] = aim(knee, end, sk.bind[sh], sk.bind[ft])
        world[ft] = aim(end, end + (toe - hock), sk.bind[ft], rest)
    return [world[n] @ Matrix.Translation(-sk.bind[n]) for n in sk.names]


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


def attack_side(t):
    """One arm drawn wide and swept across the body, where `attack` hauls both hands overhead."""
    y, z, spine, chest, neck, arm, out, fore, hand, step, twist = keys(
        t,
        (0.00, -0.02, 0.00, 4, 4, -4, -6, 4, -14, -8, 0.00, 0),
        (0.30, 0.04, -0.10, -8, -12, -6, -24, 54, -30, -18, 0.05, -14),
        (0.45, 0.06, -0.12, -12, -16, -8, -34, 62, -38, -24, 0.08, -18),
        (0.56, -0.18, 0.20, 26, 22, -16, -86, -14, -14, 16, 0.28, 18),
        (0.70, -0.24, 0.22, 32, 26, -22, -58, -24, -10, 26, 0.28, 24),
        (1.00, -0.02, 0.00, 4, 4, -4, -6, 4, -14, -8, 0.00, 0))
    turn = both(arm=(-6, 4), fore=-14, hand=-8)
    turn.update({"spine": rot(spine, twist * 0.5), "chest": rot(chest, twist), "neck": rot(neck, -twist * 0.35), "head": rot(neck * 1.4, -twist * 0.5),
                 "armL": rot(arm, 0, -out), "foreL": rot(fore), "handL": rot(hand)})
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


# ---------- Sodling clips: a waterlogged shamble ----------

def sod_idle(t):
    a = t * math.tau
    turn = {"spine": rot(8 + math.sin(a) * 4, 0, math.sin(a) * 7), "chest": rot(8, math.sin(a - 1) * 8, math.sin(a - 0.8) * 6),
            "neck": rot(-6), "head": rot(math.sin(a * 2) * 10, math.sin(a - 2) * 18, math.sin(a - 1.5) * 20)}
    turn.update(both(arm=(-4 + math.sin(a - 1) * 6, 6), fore=-10 + math.sin(a - 1.8) * 8, hand=math.sin(a - 2.4) * 16))
    return pose(V(math.sin(a) * 0.035, -0.04 + math.sin(a * 2) * 0.01, 0), turn)


def sod_gait(t, half, duty, bob, lean, lift, swing):
    """Gait.Foot's path, one leg dragged low, the whole of it rolling over the good one."""
    feet = {}
    for i, offset in ((0, 0.0), (1, 0.5)):
        c = (t + offset) % 1
        if c < duty:
            feet[i] = (half * (1 - 2 * c / duty), 0)
        else:
            k = (c - duty) / (1 - duty)
            feet[i] = (half * (2 * smooth(k) - 1), math.sin(k * math.pi) * lift * (0.35 if i == 1 else 1))
    a = t * math.tau
    turn = {"hips": rot(lean * 0.3, math.sin(a) * 10, math.sin(a) * 9), "spine": rot(lean * 0.5 + math.cos(a * 2) * 5, 0, -math.sin(a) * 6),
            "chest": rot(lean * 0.4 + math.cos(a * 2 - 0.8) * 6, -math.sin(a) * 12, math.sin(a - 0.9) * 10),
            "neck": rot(-lean * 0.5), "head": rot(-lean * 0.4 + math.cos(a * 2 - 1.6) * 9, 0, math.sin(a - 1.8) * 22)}
    for side, s in SIDES:
        late = math.cos(a - 0.9) * s  # the arms follow behind, dead weight
        turn["arm" + side] = rot(4 + late * swing, 0, s * 8)
        turn["fore" + side] = rot(-12 + math.cos(a - 1.7) * s * swing * 0.5)
        turn["hand" + side] = rot(math.cos(a - 2.5) * s * 22)
    return pose(V(math.sin(a) * 0.05, -0.07 + math.cos(a * 2) * bob, 0), turn, feet)


def sod_walk(t):
    return sod_gait(t, 0.32, 0.62, 0.03, 20, 0.15, 22)


def sod_run(t):
    return sod_gait(t, 0.42, 0.34, 0.06, 40, 0.28, 46)


def sod_attack(t):
    """Both arms up and over, then it throws its whole weight down on you."""
    y, z, spine, chest, arm, out, fore, hand, step = keys(
        t,
        (0.00, -0.04, 0.00, 8, 8, -4, 6, -10, 0, 0.00),
        (0.45, 0.02, -0.14, -18, -14, -175, 18, -45, -30, 0.08),
        (0.58, -0.16, 0.30, 34, 30, -80, 4, -10, 25, 0.30),
        (0.74, -0.24, 0.32, 44, 34, -30, 0, -4, 35, 0.30),
        (1.00, -0.04, 0.00, 8, 8, -4, 6, -10, 0, 0.00))
    turn = {"spine": rot(spine), "chest": rot(chest), "neck": rot(-spine * 0.4), "head": rot(-spine * 0.8)}
    turn.update(both(arm=(arm, out), fore=fore, hand=hand))
    return pose(V(0, y, z), turn, {0: (step, math.sin(min(1, t / 0.55) * math.pi) * 0.10), 1: (-step * 0.3, 0)})


def sod_attack_side(t):
    """One arm drags back through the water and rakes across, the body rolling behind it."""
    y, z, spine, chest, arm, out, fore, hand, step, twist = keys(
        t,
        (0.00, -0.04, 0.00, 8, 8, -4, 6, -10, 0, 0.00, 0),
        (0.45, 0.02, -0.14, -12, -10, -28, 50, -30, -20, 0.08, -16),
        (0.58, -0.16, 0.30, 30, 26, -74, -10, -8, 20, 0.30, 18),
        (0.74, -0.24, 0.32, 42, 32, -46, -18, -4, 28, 0.30, 24),
        (1.00, -0.04, 0.00, 8, 8, -4, 6, -10, 0, 0.00, 0))
    turn = both(arm=(-4, 6), fore=-10, hand=0)
    turn.update({"spine": rot(spine, twist * 0.5), "chest": rot(chest, twist), "neck": rot(-spine * 0.4, -twist * 0.35), "head": rot(-spine * 0.8, -twist * 0.5),
                 "armL": rot(arm, 0, -out), "foreL": rot(fore), "handL": rot(hand)})
    return pose(V(0, y, z), turn, {0: (step, math.sin(min(1, t / 0.55) * math.pi) * 0.10), 1: (-step * 0.3, 0)})


def sod_die(t):
    """It comes apart at the middle and slumps like a wet sack."""
    k, late = smooth(t / 0.65), smooth((t - 0.25) / 0.75)
    turn = {"spine": rot(30 * k, 0, 16 * k), "chest": rot(36 * k, -18 * k, 12 * late), "neck": rot(24 * late), "head": rot(34 * late, 0, 34 * late)}
    turn.update(both(arm=(-30 * k, 24 * k), fore=-20 * late, hand=30 * late))
    return pose(V(0.06 * k, -0.46 * k, -0.04 * k), turn, {0: (0.06 * k, 0), 1: (-0.16 * k, 0)})


# ---------- heavy clips: everything arrives late and lands hard ----------

def hv_idle(t):
    a = t * math.tau
    breath = math.sin(a)
    turn = {"spine": rot(4 + breath * 2), "chest": rot(6 - breath * 3.5, math.sin(a - 1) * 4), "neck": rot(-4),
            "head": rot(3 + math.sin(a * 2) * 3, math.sin(a - 1.2) * 20)}
    turn.update(both(arm=(-3 + breath * 3, 6 + breath * 3), fore=-12 - breath * 4, hand=-4))
    return pose(V(math.sin(a) * 0.02, -0.02 + breath * 0.014, 0), turn)


def hv_gait(t, half, duty, bob, lean, lift, swing):
    """Gait.Foot's path; the weight drops onto each foot and the shoulders roll over it."""
    feet = {}
    for i, offset in ((0, 0.0), (1, 0.5)):
        c = (t + offset) % 1
        if c < duty:
            feet[i] = (half * (1 - 2 * c / duty), 0)
        else:
            k = (c - duty) / (1 - duty)
            feet[i] = (half * (2 * smooth(k) - 1), math.sin(k * math.pi) * lift)
    a = t * math.tau
    drop = -abs(math.sin(a)) ** 0.5 * bob
    turn = {"hips": rot(lean * 0.3, math.sin(a) * 8, math.sin(a) * 7), "spine": rot(lean * 0.4 + math.cos(a * 2) * 3, -math.sin(a) * 6, -math.sin(a) * 4),
            "chest": rot(lean * 0.3 + math.cos(a * 2 - 0.9) * 4, -math.sin(a) * 10, math.sin(a - 0.8) * 6), "neck": rot(-lean * 0.4), "head": rot(-lean * 0.4 + math.cos(a * 2 - 1.8) * 5)}
    for side, s in SIDES:
        sway = math.cos(a - 0.5) * s
        turn["arm" + side] = rot(2 + sway * swing, 0, s * 8)
        turn["fore" + side] = rot(-14 + min(0, math.cos(a - 1.1) * s) * swing * 0.5)
        turn["hand" + side] = rot(-4)
    return pose(V(math.sin(a) * 0.05, -0.03 + drop, 0), turn, feet)


def hv_walk(t):
    return hv_gait(t, 0.32, 0.62, 0.055, 12, 0.16, 26)


def hv_run(t):
    return hv_gait(t, 0.42, 0.34, 0.10, 28, 0.28, 48)


def hv_attack(t):
    """Both fists over its head, a long hang, and the ground gets them."""
    y, z, spine, chest, arm, out, fore, hand, step = keys(
        t,
        (0.00, -0.02, 0.00, 4, 6, -3, 8, -12, -4, 0.00),
        (0.30, 0.02, -0.08, -10, -14, -140, 34, -35, -20, 0.05),
        (0.45, 0.04, -0.12, -16, -20, -170, 30, -48, -30, 0.10),
        (0.56, -0.16, 0.20, 28, 26, -85, 6, -12, 10, 0.26),
        (0.74, -0.26, 0.22, 40, 30, -40, 8, -6, 20, 0.26),
        (1.00, -0.02, 0.00, 4, 6, -3, 8, -12, -4, 0.00))
    turn = {"spine": rot(spine), "chest": rot(chest), "neck": rot(-chest * 0.3), "head": rot(-chest * 0.6)}
    turn.update(both(arm=(arm, out), fore=fore, hand=hand))
    return pose(V(0, y, z), turn, {0: (step, math.sin(min(1, t / 0.52) * math.pi) * 0.14), 1: (-step * 0.4, 0)})


def hv_attack_side(t):
    """One fist drawn back and swung across; the other keeps its weight."""
    y, z, spine, chest, neck, arm, out, fore, hand, step, twist = keys(
        t,
        (0.00, -0.02, 0.00, 4, 6, -3, -3, 8, -12, -4, 0.00, 0),
        (0.30, 0.02, -0.08, -4, -8, -4, -18, 48, -24, -14, 0.05, -12),
        (0.45, 0.04, -0.12, -8, -12, -6, -30, 56, -30, -18, 0.10, -16),
        (0.56, -0.16, 0.20, 24, 20, -16, -78, -12, -10, 14, 0.26, 16),
        (0.74, -0.26, 0.22, 36, 28, -24, -50, -22, -6, 22, 0.26, 22),
        (1.00, -0.02, 0.00, 4, 6, -3, -3, 8, -12, -4, 0.00, 0))
    turn = both(arm=(-3, 8), fore=-12, hand=-4)
    turn.update({"spine": rot(spine, twist * 0.5), "chest": rot(chest, twist), "neck": rot(neck, -twist * 0.35), "head": rot(-chest * 0.6, -twist * 0.5),
                 "armL": rot(arm, 0, -out), "foreL": rot(fore), "handL": rot(hand)})
    return pose(V(0, y, z), turn, {0: (step, math.sin(min(1, t / 0.52) * math.pi) * 0.14), 1: (-step * 0.4, 0)})


def hv_die(t):
    k, late = smooth(t / 0.7), smooth((t - 0.3) / 0.7)
    turn = {"spine": rot(18 * k, 0, 8 * k), "chest": rot(24 * k, 10 * k), "neck": rot(20 * late), "head": rot(26 * late, 0, 18 * late)}
    turn.update(both(arm=(-16 * k, 16 * k), fore=-22 * k + 14 * late, hand=20 * late))
    return pose(V(0, -0.36 * k, -0.06 * k), turn, {0: (0.08 * k, 0), 1: (-0.12 * k, 0)})


# ---------- four feet ----------

LEG_TAGS = ("fupL", "fupR", "hupL", "hupR")


def strides(t, half, duty, run, lift):
    """Gait.Foot's path for each leg: a walk of four beats gathering into a bound, hinds then fores."""
    feet = {}
    walk_at, run_at = (0.25, 0.75, 0.0, 0.5), (0.44, 0.56, 0.0, 0.12)
    for i in range(4):
        c = (t + (run_at if run else walk_at)[i]) % 1
        if c < duty:
            feet[i] = (half * (1 - 2 * c / duty), 0)
        else:
            k = (c - duty) / (1 - duty)
            feet[i] = (half * (2 * smooth(k) - 1), math.sin(k * math.pi) * lift)
    return feet


def wh_pose(y, z, hips, chest, neck, head, jaw, tail, feet, yaw=0, spine=0):
    turn = {"hips": rot(hips, yaw * 0.5), "spine": rot(spine, -yaw * 0.5), "chest": rot(chest, -yaw * 0.5),
            "neck": rot(neck), "head": rot(head, yaw), "jaw": rot(jaw), "tail": rot(tail, yaw * 2), "tip": rot(tail * 0.8, yaw * 2.5)}
    return pose(V(0, y, z), turn, feet)


def wh_idle(t):
    """Never still: the head weaves, the jaw chatters."""
    a = t * math.tau
    chatter = max(0, math.sin(a * 3)) * abs(math.sin(a * 9))
    return wh_pose(-0.03 + math.sin(a * 2) * 0.012, 0, 0, math.sin(a * 2) * 2, 6 + math.sin(a) * 10, -4 + math.sin(a * 2 + 1) * 9,
                   6 + chatter * 28, math.sin(a * 2) * 8, {}, yaw=math.sin(a) * 9)


def wh_walk(t):
    a = t * math.tau
    return wh_pose(-0.05 + math.cos(a * 2) * 0.018, 0, math.sin(a * 2) * 3, -math.sin(a * 2) * 3, 16 + math.cos(a * 2) * 5, -8, 8, 4,
                   strides(t, 0.20, 0.60, False, 0.13), yaw=math.sin(a) * 6)


def wh_run(t):
    """The back coils and flings out with every bound."""
    a = t * math.tau
    coil = math.sin(a + 0.5)
    return wh_pose(-0.05 + math.sin(a - 0.4) * 0.07, 0, coil * 12, -coil * 10, 22 - coil * 8, -16 + coil * 6, 22, -18 + coil * 22,
                   strides(t, 0.34, 0.32, True, 0.24), spine=coil * 8)


def wh_attack(t):
    """Sinks onto its haunches, springs with the jaws open, and snaps them shut."""
    y, z, hips, chest, neck, head, jaw, fz, fy, hz = keys(
        t,
        (0.00, -0.03, 0.00, 0, 0, 6, -4, 6, 0.00, 0.00, 0.00),
        (0.45, -0.18, -0.16, -14, 6, 24, -26, 40, 0.02, 0.00, 0.05),
        (0.56, 0.12, 0.30, -6, -8, -8, -8, 52, 0.38, 0.26, -0.20),
        (0.66, -0.04, 0.36, 4, 8, 18, 18, 0, 0.30, 0.00, -0.14),
        (1.00, -0.03, 0.00, 0, 0, 6, -4, 6, 0.00, 0.00, 0.00))
    return wh_pose(y, z, hips, chest, neck, head, jaw, -hips, {0: (fz, fy), 1: (fz - 0.06, fy * 0.8), 2: (hz, 0), 3: (hz, 0)})


def wh_leap(t):
    y, pitch, neck, jaw, fz, fy, hz, hy = keys(
        t,
        (0.00, -0.22, -8, 20, 20, 0.00, 0.00, 0.04, 0.00),
        (0.22, 0.06, -26, -4, 40, 0.18, 0.28, -0.30, 0.04),
        (0.55, 0.02, 0, 6, 48, 0.34, 0.30, -0.24, 0.26),
        (0.84, 0.00, 20, -16, 36, 0.30, 0.08, 0.14, 0.24),
        (1.00, -0.20, 6, 18, 6, 0.08, 0.00, 0.10, 0.00))
    return wh_pose(y, 0, pitch * 0.6, pitch * 0.4, neck, -pitch * 0.6, jaw, -pitch, {0: (fz, fy), 1: (fz - 0.05, fy), 2: (hz, hy), 3: (hz - 0.05, hy)})


def wh_die(t):
    k, late = smooth(t / 0.7), smooth((t - 0.3) / 0.7)
    splay = {0: (0.22 * k, 0), 1: (0.10 * k, 0), 2: (-0.06 * k, 0), 3: (-0.20 * k, 0)}
    return wh_pose(-0.40 * k, 0, 6 * k, 12 * k, 30 * k, 24 * late, 44 * late, 20 * k, splay, yaw=18 * late)


def gr_pose(y, z, pitch, head, jaw, feet, yaw=0, roll=0):
    turn = {"hips": rot(pitch * 0.4, yaw * 0.6, roll), "chest": rot(pitch * 0.6, -yaw, -roll * 0.6), "head": rot(head, yaw), "jaw": rot(jaw)}
    return pose(V(0, y, z), turn, feet)


def gr_idle(t):
    """Snuffling at the ground, one claw scraping."""
    a = t * math.tau
    scrape = max(0, math.sin(a))
    return gr_pose(math.sin(a * 2) * 0.012, 0, 2 + math.sin(a * 2) * 2, 8 + math.sin(a * 4) * 7, 8 + max(0, math.sin(a * 3)) * 20,
                   {0: (math.sin(a * 4) * 0.07 * scrape, scrape * 0.05)}, yaw=math.sin(a) * 9)


def gr_gait(t, half, duty, run, lift, bob):
    a = t * math.tau
    return gr_pose(math.cos(a * 2) * bob, 0, math.sin(a * 2) * (7 if run else 2), 4, 12 if run else 6, strides(t, half, duty, run, lift),
                   yaw=0 if run else math.sin(a) * 11, roll=0 if run else math.sin(a) * 6)


def gr_walk(t):
    return gr_gait(t, 0.16, 0.64, False, 0.12, 0.018)


def gr_run(t):
    return gr_gait(t, 0.26, 0.54, True, 0.18, 0.04)


def gr_attack(t):
    """Up on its hind legs, claws spread, and down on top of you."""
    y, z, pitch, head, jaw, fz, fy = keys(
        t,
        (0.00, 0.00, 0.00, 0, 4, 6, 0.00, 0.00),
        (0.45, 0.14, -0.14, -34, 10, 34, 0.02, 0.50),
        (0.57, 0.02, 0.24, 6, -6, 46, 0.36, 0.22),
        (0.70, -0.14, 0.26, 16, 10, 0, 0.30, 0.00),
        (1.00, 0.00, 0.00, 0, 4, 6, 0.00, 0.00))
    return gr_pose(y, z, pitch, head, jaw, {0: (fz, fy), 1: (fz - 0.04, fy)})


def gr_die(t):
    k, late = smooth(t / 0.7), smooth((t - 0.3) / 0.7)
    return gr_pose(-0.24 * k, 0, 8 * k, 28 * late, 36 * late, {0: (0.14 * k, 0), 1: (0.06 * k, 0), 2: (-0.08 * k, 0), 3: (-0.16 * k, 0)}, roll=22 * late)


def clips(idle, walk, run, attack, die, leap=None, attack_side=None):
    out = [("idle", idle, 48), ("walk", walk, 32), ("run", run, 24), ("attack", attack, 48), ("die", die, 24)]
    if attack_side:
        mirror = Matrix.Diagonal((-1.0, 1.0, 1.0, 1.0))
        other = str.maketrans("LR", "RL")
        def right(t):
            # Reflect the left pose in bind space and swap limbs, leaving the skin's markings in place.
            left = dict(zip(SK.names, attack_side(t)))
            return [mirror @ left[name.translate(other)] @ mirror for name in SK.names]
        out.extend([("attack_left", attack_side, 48), ("attack_right", right, 48)])
    return out + ([("leap", leap, 32)] if leap else [])


CREATURES = (("harrock", HARROCK, harrock, clips(idle, walk, run, attack, die, leap=leap, attack_side=attack_side)),
             ("sallow", BRUTE, sallow, clips(hv_idle, hv_walk, hv_run, hv_attack, hv_die, attack_side=hv_attack_side)),
             ("gorm", BRUTE, gorm, clips(hv_idle, hv_walk, hv_run, hv_attack, hv_die, attack_side=hv_attack_side)),
             ("sodling", SODLING, sodling, clips(sod_idle, sod_walk, sod_run, sod_attack, sod_die, attack_side=sod_attack_side)),
             ("whinner", WHINNER, whinner, clips(wh_idle, wh_walk, wh_run, wh_attack, wh_die, wh_leap)),
             ("grubber", GRUBBER, grubber, clips(gr_idle, gr_walk, gr_run, gr_attack, gr_die)))
LOOPS = ("idle", "walk", "run")


def write(name, tris, keyed):
    path = os.path.join(ROOT, "Data", "meshes", name + ".rig")
    with open(path, "wb") as f:
        f.write(b"RIG2" + struct.pack("<II", len(SK.names), len(tris) * 3))
        for n in SK.names:  # the skeleton, for the ragdoll
            f.write(struct.pack("<i3f", SK.names.index(SK.parent[n]) if SK.parent[n] else -1, *SK.bind[n]))
        for pts, slot, greys, normals, ws in tris:
            for v, grey, n, (a, b, w) in zip(pts, greys, normals, ws):
                g = grey[0] if isinstance(grey, tuple) else grey
                f.write(struct.pack("<6f4Bf", v.x, v.y, v.z, n.x, n.y, n.z, slot, int(round(max(0, min(1, g)) * 255)), a, b, w))
        f.write(struct.pack("<I", len(keyed)))
        for clip, fn, frames in keyed:
            f.write(struct.pack("<H", len(clip)) + clip.encode() + struct.pack("<IB", frames, clip in LOOPS))
            for i in range(frames):
                for m in fn(i / (frames if clip in LOOPS else frames - 1)):
                    f.write(struct.pack("<12f", *m[0], *m[1], *m[2]))
    print(f"{name}: {len(tris)} tris, {len(SK.names)} bones, {len(keyed)} clips")


for creature, SK, body, keyed in CREATURES:
    write(creature, body(), keyed)

"""Monster parts, sculpted: shapes run together by a voxel remesh, thinned, and shaded by how closed in each point is.
Writes Data/meshes/monsters.bin, laid over the unit pack and kit.bin (a part of the same name replaces theirs).

    blender -b -P tools/blender/monsters.py [-- --sheet out.png]

Material slots and axes are kit.py's: +y up, +z front. Heads sit round the head's centre.
"""
import bpy, bmesh, math, os, struct, sys
from mathutils import Vector, noise
from mathutils.bvhtree import BVHTree

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import importlib, kit
importlib.reload(kit)
from kit import V, Part, horn, spikes, ROOT, SKIN, HAIR, DARK, TRIM, CLOTH, CLOTHDARK, LEATHER

RAYS = [V(math.sin(a) * math.sin(b), math.cos(b), math.cos(a) * math.sin(b)) for b in (0.5, 1.2, 1.9) for a in (0, 1.26, 2.5, 3.77, 5.03)]


def distance(p, blob):
    a, b, ra, rb = blob[:4]
    ab = b - a
    t = max(0, min(1, (p - a).dot(ab) / ab.length_squared)) if ab.length_squared > 1e-9 else 0
    return (p - a - ab * t).length - (ra + (rb - ra) * t)


def sculpt(part, blobs, tris, voxel=0.012, shade=0.9, mottle=0.06, flat=True):
    """`blobs` are tapered capsules (from, to, radius, radius, slot, tone); they melt into one skin of about `tris` faces."""
    bm = bmesh.new()
    for a, b, ra, rb, *_ in blobs:
        n = max(1, int((b - a).length / (min(ra, rb) * 0.35)) + 1)
        for i in range(n + 1 if (b - a).length > 1e-6 else 1):
            t = i / n
            made = bmesh.ops.create_icosphere(bm, subdivisions=2, radius=ra + (rb - ra) * t)
            bmesh.ops.translate(bm, verts=made["verts"], vec=a.lerp(b, t))
    me = bpy.data.meshes.new("sculpt")
    bm.to_mesh(me)
    bm.free()
    ob = bpy.data.objects.new("sculpt", me)
    bpy.context.scene.collection.objects.link(ob)
    remesh = ob.modifiers.new("r", "REMESH")
    remesh.mode, remesh.voxel_size = "VOXEL", voxel
    smooth = ob.modifiers.new("s", "SMOOTH")
    smooth.factor, smooth.iterations = 0.5, 4

    def evaluated():
        out = bpy.data.meshes.new_from_object(ob.evaluated_get(bpy.context.evaluated_depsgraph_get()))
        out.calc_loop_triangles()
        return out

    count = len(evaluated().loop_triangles)
    thin = ob.modifiers.new("d", "DECIMATE")
    thin.ratio = min(1.0, tris / max(1, count))
    me = evaluated()
    verts = [v.co.copy() for v in me.vertices]
    faces = [tuple(t.vertices) for t in me.loop_triangles]
    normals = [v.normal.copy() for v in me.vertices]
    tree = BVHTree.FromPolygons(verts, faces)

    def closed(p, n):
        hit = sum(1 for d in RAYS if d.dot(n) > 0.1 and tree.ray_cast(p + n * 0.004, d, 0.09)[0] is not None)
        seen = sum(1 for d in RAYS if d.dot(n) > 0.1)
        return hit / max(1, seen)

    occ = [closed(v, n) for v, n in zip(verts, normals)]
    for f in faces:
        mid = (verts[f[0]] + verts[f[1]] + verts[f[2]]) / 3
        blob = min(blobs, key=lambda b: distance(mid, b))
        slot, tone = blob[4], blob[5] if len(blob) > 5 else 1.0
        speck = 1 + mottle * noise.noise(mid * 38)
        face_normal = (verts[f[1]] - verts[f[0]]).cross(verts[f[2]] - verts[f[0]]).normalized()
        greys = [max(0.12, min(1, shade * tone * speck * (1 - 0.45 * occ[i]))) for i in f]
        part.t.append([[verts[i] for i in f], slot, greys, [face_normal] * 3 if flat else [normals[i] for i in f]])
    bpy.data.objects.remove(ob)
    return part


def ball(x, y, z, r, slot=SKIN, tone=1.0):
    return (V(x, y, z), V(x, y, z), r, r, slot, tone)


def cap(a, b, ra, rb, slot=SKIN, tone=1.0):
    return (V(*a), V(*b), ra, rb, slot, tone)


def eye(p, x, y, z, w=0.017, h=0.011, lit=True, socket=DARK):
    """A lit eye in a dark socket: two flat lozenges, so they stay sharp at a few pixels."""
    for dz, s, slot, grey in ((0, 1.7, socket, 0.25), (0.006, 1.0, TRIM, 1.0)):
        if slot == TRIM and not lit:
            continue
        c = V(x, y, z + dz)
        p.poly([c + V(-w * s, 0, 0), c + V(0, -h * s, 0), c + V(w * s, 0.003, 0), c + V(0, h * s, 0)], slot, grey, V(0, 0, 1))


# ---------- the Kobs: a hungry little skull, ears like leaves, a hooked nose, an underbite ----------

def head_goblin():
    p = Part()
    blobs = [ball(0, 0.045, -0.01, 0.112),
             cap((0, -0.01, 0.02), (0, -0.085, 0.075), 0.078, 0.040),                    # muzzle and jaw
             cap((-0.07, 0.060, 0.080), (-0.012, 0.045, 0.108), 0.030, 0.024, SKIN, 0.92),   # brows, drawn down
             cap((0.07, 0.060, 0.080), (0.012, 0.045, 0.108), 0.030, 0.024, SKIN, 0.92),
             cap((0, 0.030, 0.100), (0, -0.008, 0.175), 0.024, 0.021),                   # the nose
             cap((0, -0.008, 0.175), (0, -0.052, 0.170), 0.020, 0.008, SKIN, 0.86),
             cap((-0.055, -0.095, 0.055), (0.055, -0.095, 0.055), 0.024, 0.024, SKIN, 0.9)]  # underbite
    for sx in (-1, 1):
        blobs += [cap((sx * 0.055, -0.005, 0.075), (sx * 0.085, 0.012, 0.045), 0.030, 0.028),    # cheekbone
                  cap((sx * 0.095, 0.020, -0.01), (sx * 0.185, 0.062, -0.030), 0.034, 0.024),    # ear
                  cap((sx * 0.185, 0.062, -0.030), (sx * 0.285, 0.112, -0.055), 0.024, 0.006),
                  cap((sx * 0.100, 0.000, -0.01), (sx * 0.165, 0.020, -0.028), 0.022, 0.014)]
    sculpt(p, blobs, 520, voxel=0.0085, shade=0.96)
    for sx in (-1, 1):
        eye(p, sx * 0.045, 0.022, 0.108)
        horn(p, [V(sx * 0.034, -0.086, 0.088), V(sx * 0.042, -0.048, 0.104)], [0.011, 0.001], 0, 1.0, 4)  # tusk up
    mouth = [V(-0.055, -0.060, 0.087), V(0, -0.070, 0.112), V(0.055, -0.060, 0.087), V(0, -0.082, 0.108)]
    p.poly(mouth, DARK, 0.3, V(0, 0, 1))
    for x in (-0.018, 0.016):
        horn(p, [V(x, -0.064, 0.108), V(x, -0.078, 0.112)], [0.007, 0.001], 0, 0.95, 4)
    return p


def limb_part(blobs, length, tris, thick=1.3):
    """Limb parts run 0..1 along y whatever their length: sculpt in metres, then press y down."""
    p = sculpt(Part(), [cap((a.x, a.y * length, a.z), (b.x, b.y * length, b.z), ra * thick, rb * thick, s, t) for a, b, ra, rb, s, t in blobs], tris, voxel=0.008, shade=0.98)
    for t in p.t:
        t[0] = [V(v.x, v.y / length, v.z) for v in t[0]]
    return p


def chest_kob():
    p = Part()
    sculpt(p, [cap((0, 0.84, 0), (0, 1.00, 0.015), 0.115, 0.095),                          # hips and gut
               cap((0, 0.97, 0.035), (0, 1.02, 0.04), 0.085, 0.085),
               cap((0, 1.02, -0.01), (0, 1.22, -0.02), 0.085, 0.145),                      # ribs
               cap((-0.15, 1.30, -0.02), (0.15, 1.30, -0.02), 0.090, 0.090),               # shoulders
               cap((0, 1.18, -0.07), (0, 1.34, -0.085), 0.090, 0.085, SKIN, 0.86),         # hunched back
               cap((0, 1.30, -0.02), (0, 1.43, 0.02), 0.062, 0.052),                       # neck
               cap((-0.085, 1.22, 0.075), (-0.02, 1.21, 0.085), 0.050, 0.045),             # breast
               cap((0.085, 1.22, 0.075), (0.02, 1.21, 0.085), 0.050, 0.045),
               cap((-0.18, 1.36, 0.02), (0.13, 0.98, 0.125), 0.024, 0.024, LEATHER, 0.8),  # a strap across
               cap((-0.11, 0.91, 0.0), (0.11, 0.91, 0.0), 0.062, 0.062, LEATHER, 0.7)], 620, voxel=0.011, shade=0.98)
    for t in p.t:                                                                           # broad for its height
        t[0] = [V(v.x * 1.12, v.y, v.z * 1.1) for v in t[0]]
    for i in range(12):                                                                     # a ragged loincloth
        a0, a1 = i * math.tau / 12, (i + 1) * math.tau / 12
        drop = 0.66 + 0.09 * (0.5 + noise.noise(V(i * 1.7, 0.3, 0))) if abs(math.cos(a0 + 0.26)) < 0.6 else 0.60
        top = [V(math.sin(a) * 0.128, 0.93, math.cos(a) * 0.112) for a in (a0, a1)]
        low = [V(math.sin(a) * 0.150, drop + 0.04 * (k % 2), math.cos(a) * 0.135) for k, a in enumerate((a0, a1))]
        p.poly([top[0], top[1], low[1], low[0]], CLOTH if i % 3 else CLOTHDARK, 0.8 + 0.12 * (i % 2), top[0] - V(0, top[0].y, 0))
    return p


def uarm_kob():
    return limb_part([cap((0, 0.0, 0), (0, 0.45, 0), 0.058, 0.040), cap((0, 0.45, 0), (0, 1.0, 0), 0.040, 0.030),
                      cap((0, 1.0, -0.01), (0, 1.0, -0.01), 0.036, 0.036, SKIN, 0.85)], 0.34, 150)


def farm_kob():
    p = limb_part([cap((0, 0.0, 0), (0, 0.30, 0), 0.036, 0.046), cap((0, 0.30, 0), (0, 0.78, 0), 0.046, 0.025),
                   cap((0, 0.62, 0), (0, 0.76, 0), 0.037, 0.037, LEATHER, 0.75),                              # wrist wrap
                   cap((0, 0.84, 0.0), (0, 0.97, 0.012), 0.044, 0.040),                                       # a big hand
                   cap((-0.03, 0.88, 0.02), (-0.052, 1.0, 0.045), 0.016, 0.012)], 0.34, 190)
    for x in (-0.026, 0.0, 0.026):
        horn(p, [V(x, 0.98, 0.02), V(x * 1.2, 1.09, 0.045)], [0.012, 0.001], 0, 0.9, 4)
    return p


def thigh_kob():
    return limb_part([cap((0, 0.0, 0), (0, 0.40, 0.008), 0.078, 0.056), cap((0, 0.40, 0.008), (0, 1.0, 0), 0.056, 0.035),
                      cap((0, 1.0, 0.012), (0, 1.0, 0.012), 0.043, 0.043, SKIN, 0.85)], 0.40, 150)


def shin_kob():
    p = limb_part([cap((0, 0.0, 0), (0, 0.28, -0.018), 0.040, 0.052), cap((0, 0.28, -0.018), (0, 0.88, 0), 0.052, 0.026),
                   cap((0, 0.93, 0.0), (0, 0.96, 0.13), 0.040, 0.032)], 0.40, 190)                             # long bare foot
    for x in (-0.028, 0.0, 0.028):
        horn(p, [V(x, 0.97, 0.14), V(x * 1.15, 0.99, 0.205)], [0.013, 0.001], 0, 0.9, 4)
    return p


# ---------- the dead: a skull with a dropped jaw; the Draugs, swollen grave-flesh with long nails ----------

def head_skull():
    p = Part()
    blobs = [ball(0, 0.045, -0.012, 0.112), cap((0, 0.02, 0.01), (0, -0.04, 0.062), 0.082, 0.050),
             cap((-0.070, 0.050, 0.082), (0.070, 0.050, 0.082), 0.024, 0.024, SKIN, 1.05),        # brow ridge
             cap((-0.070, -0.015, 0.068), (-0.040, -0.030, 0.095), 0.022, 0.018),                 # cheekbones
             cap((0.070, -0.015, 0.068), (0.040, -0.030, 0.095), 0.022, 0.018),
             cap((-0.050, -0.062, 0.020), (-0.030, -0.128, 0.078), 0.018, 0.018),                 # the jaw, hanging
             cap((0.050, -0.062, 0.020), (0.030, -0.128, 0.078), 0.018, 0.018),
             cap((-0.030, -0.128, 0.078), (0.030, -0.128, 0.078), 0.021, 0.021)]
    sculpt(p, blobs, 420, voxel=0.0075, shade=1.0)
    for sx in (-1, 1):
        eye(p, sx * 0.039, 0.018, 0.104, 0.020, 0.015)
    p.poly([V(-0.012, -0.040, 0.116), V(0.012, -0.040, 0.116), V(0, -0.008, 0.110)], DARK, 0.3, V(0, 0, 1))   # nose hole
    for x in (-0.030, -0.010, 0.010, 0.030):
        horn(p, [V(x, -0.058, 0.098), V(x, -0.084, 0.100)], [0.008, 0.004], 0, 1.0, 4)
        horn(p, [V(x, -0.118, 0.094), V(x, -0.096, 0.098)], [0.008, 0.003], 0, 0.9, 4)
    return p


def head_ghoul():
    p = Part()
    blobs = [ball(0, 0.040, -0.015, 0.108), cap((0, 0.0, 0.015), (0, -0.105, 0.065), 0.075, 0.042),
             cap((-0.072, 0.052, 0.075), (0.072, 0.052, 0.075), 0.030, 0.030, SKIN, 0.85),
             cap((0, 0.02, 0.095), (0, -0.012, 0.108), 0.015, 0.017),
             cap((-0.045, -0.105, 0.060), (0.045, -0.105, 0.060), 0.028, 0.028, SKIN, 0.85),
             ball(-0.105, 0.010, -0.015, 0.030), ball(0.105, 0.010, -0.015, 0.030)]
    sculpt(p, blobs, 460, voxel=0.008, shade=0.95, mottle=0.2)
    for sx in (-1, 1):
        eye(p, sx * 0.040, 0.016, 0.103)
    p.poly([V(-0.048, -0.052, 0.092), V(0, -0.045, 0.110), V(0.048, -0.052, 0.092), V(0, -0.098, 0.105)], DARK, 0.2, V(0, 0, 1))
    for x in (-0.030, -0.008, 0.016, 0.034):
        horn(p, [V(x, -0.048, 0.106), V(x * 1.05, -0.068, 0.112)], [0.006, 0.001], 0, 0.8, 4)
    return p


def chest_draug():
    p = Part()
    sculpt(p, [cap((0, 0.84, 0), (0, 1.00, 0.01), 0.115, 0.100),
               cap((0, 0.98, 0.0), (0, 1.22, -0.02), 0.090, 0.150),
               cap((0, 1.04, 0.045), (0, 1.07, 0.05), 0.095, 0.095, SKIN, 0.8),                     # the bloat
               cap((-0.17, 1.31, -0.02), (0.17, 1.31, -0.02), 0.095, 0.095),
               cap((0, 1.20, -0.065), (0, 1.35, -0.075), 0.100, 0.090, SKIN, 0.8),
               cap((0, 1.30, -0.01), (0, 1.43, 0.025), 0.068, 0.058),
               cap((-0.13, 1.17, 0.095), (-0.02, 1.15, 0.115), 0.022, 0.022, SKIN, 1.05),           # ribs showing
               cap((0.02, 1.11, 0.110), (0.12, 1.12, 0.090), 0.020, 0.020, SKIN, 1.05),
               cap((-0.15, 1.38, 0.0), (0.04, 1.06, 0.130), 0.030, 0.024, CLOTHDARK, 0.8),          # what is left of a shroud
               cap((-0.115, 0.91, 0.0), (0.115, 0.91, 0.0), 0.062, 0.062, CLOTHDARK, 0.8)], 680, voxel=0.011, mottle=0.22)
    for i in range(11):
        a0, a1 = i * math.tau / 11, (i + 1) * math.tau / 11
        drop = 0.50 + 0.28 * (0.5 + noise.noise(V(i * 2.3, 1.1, 0)))
        top = [V(math.sin(a) * 0.13, 0.93, math.cos(a) * 0.112) for a in (a0, a1)]
        low = [V(math.sin(a) * 0.17, drop + 0.09 * (k % 2), math.cos(a) * 0.15) for k, a in enumerate((a0, a1))]
        if i % 5 != 3:
            p.poly([top[0], top[1], low[1], low[0]], CLOTH if i % 2 else CLOTHDARK, 0.8, top[0] - V(0, top[0].y, 0))
    return p


PARTS = [head_goblin, chest_kob, uarm_kob, farm_kob, thigh_kob, shin_kob, head_skull, head_ghoul, chest_draug]


# ---------- the great brutes (giants; the troll borrows the limbs): skin 11, hide and hair 12, bone 0 ----------

SKINB, PELT = 11, 12


def brute_body():
    p = Part()
    blobs = [cap((-0.10, 0.02, 0), (0.10, 0.02, 0), 0.20, 0.20, SKINB),                              # hips
             cap((0, 0.12, 0.07), (0, 0.24, 0.08), 0.24, 0.23, SKINB, 1.05),                         # belly
             cap((0, 0.28, -0.02), (0, 0.56, -0.02), 0.22, 0.31, SKINB),
             cap((-0.30, 0.74, -0.04), (0.30, 0.74, -0.04), 0.20, 0.20, SKINB),                      # shoulders
             cap((0, 0.62, -0.16), (0, 0.84, -0.12), 0.24, 0.22, SKINB, 0.85),                       # the hump
             cap((0, 0.74, -0.02), (0, 0.92, 0.04), 0.16, 0.12, SKINB),                              # no neck to speak of
             cap((-0.30, 0.18, 0.0), (0.30, 0.18, 0.0), 0.055, 0.055, PELT, 0.7),
             cap((-0.16, -0.01, 0.0), (0.16, -0.01, 0.0), 0.205, 0.205, PELT, 0.8)]
    for sx in (-1, 1):
        blobs += [cap((sx * 0.22, 0.60, 0.17), (sx * 0.03, 0.56, 0.22), 0.13, 0.12, SKINB, 1.05),    # slabs of breast
                  cap((sx * 0.10, 0.44, 0.17), (sx * 0.09, 0.30, 0.21), 0.075, 0.07, SKINB),         # belly muscle
                  cap((sx * 0.40, 0.76, -0.04), (sx * 0.48, 0.66, -0.04), 0.17, 0.12, SKINB)]
    sculpt(p, blobs, 1300, voxel=0.028, shade=0.95, mottle=0.1)
    for i in range(14):                                                                              # a skirt of ragged hide
        a0, a1 = i * math.tau / 14, (i + 1) * math.tau / 14
        drop = -0.30 - 0.14 * (0.5 + noise.noise(V(i * 1.9, 0.7, 0)))
        top = [V(math.sin(a) * 0.37, 0.05, math.cos(a) * 0.22) for a in (a0, a1)]
        low = [V(math.sin(a) * 0.40, drop + 0.10 * (k % 2), math.cos(a) * 0.27) for k, a in enumerate((a0, a1))]
        p.poly([top[0], top[1], low[1], low[0]], PELT, 0.75 + 0.2 * (i % 2), top[0] - V(0, top[0].y, 0))
    spikes(p, [(V(x, y, -0.30), V(x, 0.3, -1)) for x in (-0.14, 0.0, 0.14) for y in (0.72, 0.86)], 0.18, 0.07, PELT, V(0, -0.8, 0))
    return p


def brute_head():
    p = Part()
    blobs = [ball(0, 0.07, -0.02, 0.155, SKINB),
             cap((-0.11, 0.115, 0.105), (0.11, 0.115, 0.105), 0.055, 0.055, SKINB, 0.9),             # a shelf of a brow
             cap((0, 0.07, 0.13), (0, 0.005, 0.185), 0.040, 0.052, SKINB),                           # flat nose
             cap((-0.09, -0.07, 0.085), (0.09, -0.07, 0.085), 0.072, 0.072, SKINB, 0.95),            # the jaw juts
             cap((0, -0.09, 0.03), (0, -0.10, 0.12), 0.09, 0.07, SKINB)]
    for sx in (-1, 1):
        blobs += [cap((sx * 0.14, 0.04, -0.01), (sx * 0.235, 0.09, -0.04), 0.048, 0.022, SKINB),     # ears
                  cap((sx * 0.10, 0.0, 0.09), (sx * 0.12, 0.04, 0.05), 0.052, 0.050, SKINB)]
    sculpt(p, blobs, 700, voxel=0.013, shade=0.95, mottle=0.1)
    for sx in (-1, 1):
        eye(p, sx * 0.060, 0.056, 0.148, 0.020, 0.012, socket=PELT)
        horn(p, [V(sx * 0.070, -0.055, 0.155), V(sx * 0.092, 0.005, 0.175), V(sx * 0.094, 0.040, 0.170)], [0.026, 0.017, 0.002], 0, 1.0, 5)
    p.poly([V(-0.085, -0.038, 0.140), V(0, -0.046, 0.168), V(0.085, -0.038, 0.140), V(0, -0.062, 0.162)], PELT, 0.3, V(0, 0, 1))
    for x in (-0.036, -0.012, 0.012, 0.036):
        horn(p, [V(x, -0.062, 0.160), V(x, -0.036, 0.164)], [0.011, 0.005], 0, 0.85, 4)
    spikes(p, [(V(x, 0.20, z), V(x * 4, 1, 0)) for x in (-0.06, 0.0, 0.06) for z in (-0.08, -0.01)], 0.16, 0.045, PELT, V(0, -0.2, -1.2))
    for t in p.t:                                                                                   # heads read at a distance
        t[0] = [v * 1.35 for v in t[0]]
    return p


def brute_arm():
    p = limb_part([cap((0, 0.0, 0), (0, 0.36, 0), 0.145, 0.105, SKINB), cap((0, 0.30, 0.02), (0, 0.42, 0.02), 0.13, 0.12, SKINB),
                   cap((0, 0.42, 0), (0, 0.86, 0), 0.105, 0.080, SKINB), cap((0, 0.56, 0.0), (0, 0.66, 0.0), 0.125, 0.12, SKINB),
                   cap((0, 0.92, 0.01), (0, 1.0, 0.02), 0.105, 0.095, SKINB)], 0.55, 320, thick=1.0)
    return p


def brute_leg():
    p = limb_part([cap((0, 0.0, 0), (0, 0.30, -0.02), 0.13, 0.135, SKINB), cap((0, 0.30, -0.02), (0, 0.86, 0), 0.135, 0.085, SKINB),
                   cap((0, 0.93, 0.0), (0, 0.96, 0.17), 0.10, 0.085, SKINB)], 0.55, 320, thick=1.0)
    for x in (-0.065, 0.0, 0.065):
        horn(p, [V(x, 0.97, 0.22), V(x * 1.1, 1.0, 0.29)], [0.030, 0.003], 0, 0.9, 4)
    return p


# ---------- the werewolf: a wolf's head and a chest like a barrel on a man's frame ----------

def werewolf_body():
    p = Part()
    blobs = [cap((-0.07, 0.02, 0), (0.07, 0.02, 0), 0.11, 0.11, SKINB),
             cap((0, 0.08, 0.0), (0, 0.30, 0.0), 0.115, 0.13, SKINB),                                # a starved waist
             cap((0, 0.38, -0.02), (0, 0.56, 0.0), 0.19, 0.26, SKINB),
             cap((-0.24, 0.66, -0.04), (0.24, 0.66, -0.04), 0.15, 0.15, SKINB),
             cap((0, 0.58, -0.14), (0, 0.80, -0.08), 0.19, 0.15, 12),                                # hunched, maned
             cap((0, 0.66, 0.0), (0, 0.90, 0.06), 0.15, 0.10, 12)]
    for sx in (-1, 1):
        blobs += [cap((sx * 0.17, 0.52, 0.14), (sx * 0.03, 0.50, 0.18), 0.095, 0.09, 9, 0.95),
                  cap((sx * 0.06, 0.34, 0.09), (sx * 0.05, 0.14, 0.10), 0.060, 0.050, 9, 0.85)]
    sculpt(p, blobs, 900, voxel=0.022, shade=0.95, mottle=0.12)
    spikes(p, [(V(x, y, z), V(x * 3, 0.5, -1)) for x in (-0.12, -0.04, 0.04, 0.12) for y, z in ((0.80, -0.19), (0.68, -0.27), (0.56, -0.24), (0.44, -0.18))], 0.20, 0.055, 12, V(0, -0.3, -0.8))
    spikes(p, [(V(sx * 0.34, y, -0.05), V(sx, 0.2, 0)) for sx in (-1, 1) for y in (0.60, 0.72)], 0.16, 0.06, 12, V(0, -0.8, -0.3))
    spikes(p, [(V(x, 0.74, 0.12), V(x, -0.2, 1)) for x in (-0.07, 0.0, 0.07)], 0.15, 0.05, 12, V(0, -1.2, 0))
    return p


# ---------- the minotaur: a bull's head on a wrestler, hooves, a two-bladed axe ----------

def minotaur_body():
    p = Part()
    blobs = [cap((-0.09, 0.02, 0), (0.09, 0.02, 0), 0.16, 0.16, PELT),                               # shaggy hips
             cap((0, 0.10, 0.02), (0, 0.32, 0.03), 0.15, 0.17, SKINB),                               # a hard waist
             cap((0, 0.40, 0.0), (0, 0.58, 0.0), 0.22, 0.30, SKINB),
             cap((-0.33, 0.72, -0.02), (0.33, 0.72, -0.02), 0.19, 0.19, SKINB),
             cap((0, 0.66, -0.14), (0, 0.92, -0.02), 0.27, 0.17, PELT),                              # a bull's hump and neck
             cap((0, 0.78, 0.04), (0, 0.94, 0.12), 0.17, 0.13, PELT)]
    for sx in (-1, 1):
        blobs += [cap((sx * 0.22, 0.60, 0.16), (sx * 0.03, 0.57, 0.22), 0.13, 0.12, 9, 0.95),
                  cap((sx * 0.07, 0.42, 0.14), (sx * 0.06, 0.22, 0.14), 0.072, 0.062, 9, 0.85),
                  cap((sx * 0.42, 0.74, -0.02), (sx * 0.50, 0.64, -0.02), 0.17, 0.12, SKINB)]
    sculpt(p, blobs, 1300, voxel=0.026, shade=0.95, mottle=0.04)
    for i in range(12):                                                                              # a leather kilt
        a0, a1 = i * math.tau / 12, (i + 1) * math.tau / 12
        top = [V(math.sin(a) * 0.29, 0.06, math.cos(a) * 0.20) for a in (a0, a1)]
        low = [V(math.sin(a) * 0.33, -0.28 - 0.07 * (i % 2), math.cos(a) * 0.25) for a in (a0, a1)]
        p.poly([top[0], top[1], low[1], low[0]], 12, 0.9 + 0.1 * (i % 2), top[0] - V(0, top[0].y, 0))
    spikes(p, [(V(x, y, -0.30), V(x, 0.3, -1)) for x in (-0.10, 0.0, 0.10) for y in (0.72, 0.86)], 0.20, 0.06, PELT, V(0, -0.9, 0))
    return p


def minotaur_head():
    p = Part()
    blobs = [ball(0, 0.07, -0.02, 0.15, PELT),
             cap((-0.09, 0.11, 0.08), (0.09, 0.11, 0.08), 0.062, 0.062, PELT, 0.9),                  # a broad poll
             cap((0, 0.05, 0.08), (0, -0.09, 0.24), 0.10, 0.075, SKINB),                             # the long face
             cap((-0.035, -0.10, 0.25), (0.035, -0.10, 0.25), 0.072, 0.072, 9, 1.0),                 # pale muzzle
             cap((0, -0.12, 0.08), (0, -0.14, 0.20), 0.07, 0.05, SKINB)]
    for sx in (-1, 1):
        blobs += [cap((sx * 0.13, 0.04, -0.03), (sx * 0.27, 0.0, -0.06), 0.045, 0.016, PELT)]        # ears under the horns
    sculpt(p, blobs, 720, voxel=0.013, shade=0.95, mottle=0.05)
    for sx in (-1, 1):
        horn(p, [V(sx * 0.10, 0.14, 0.02), V(sx * 0.30, 0.17, 0.04), V(sx * 0.40, 0.29, 0.10), V(sx * 0.38, 0.40, 0.17)], [0.062, 0.046, 0.028, 0.002], 0, 0.95, 7)
        eye(p, sx * 0.085, 0.055, 0.150, 0.030, 0.015, socket=DARK)
        p.poly([V(sx * 0.050, -0.085, 0.322), V(sx * 0.028, -0.100, 0.326), V(sx * 0.050, -0.118, 0.322), V(sx * 0.064, -0.100, 0.318)], DARK, 0.2, V(0, 0, 1))
    horn(p, [V(-0.035, -0.115, 0.315), V(-0.030, -0.165, 0.325), V(0, -0.185, 0.330), V(0.030, -0.165, 0.325), V(0.035, -0.115, 0.315)], [0.009] * 5, TRIM, 1.0, 5)
    for t in p.t:
        t[0] = [v * 1.2 for v in t[0]]
    return p


def minotaur_shin():
    p = limb_part([cap((0, 0.0, 0), (0, 0.40, -0.02), 0.10, 0.085, PELT, 1.0), cap((0, 0.40, -0.02), (0, 0.80, 0.0), 0.085, 0.062, PELT, 1.0),
                   cap((0, 0.88, 0.02), (0, 1.0, 0.04), 0.085, 0.105, 12, 0.45)], 0.46, 340, thick=1.15)
    return p


def minotaur_axe():
    p = Part()
    horn(p, [V(0, -0.22, 0), V(0, 1.28, 0)], [0.036, 0.036], 12, 1.0, 7)
    for sx in (-1, 1):
        edge = [V(sx * 0.03, 1.04, 0), V(sx * 0.30, 0.80, 0), V(sx * 0.42, 1.06, 0), V(sx * 0.31, 1.36, 0), V(sx * 0.03, 1.18, 0)]
        for dz in (-0.022, 0.022):
            p.poly([v + V(0, 0, dz) for v in edge], 4, 0.55 if dz < 0 else 0.7, V(0, 0, dz))
        for a, b in zip(edge, edge[1:]):
            p.poly([a + V(0, 0, -0.022), b + V(0, 0, -0.022), b + V(0, 0, 0.022), a + V(0, 0, 0.022)], 4, 0.95, (a + b) / 2 - V(0, 1.08, 0))
    horn(p, [V(0, 1.28, 0), V(0, 1.46, 0)], [0.04, 0.002], 4, 0.8, 5)
    return p


# ---------- the gargoyle: carved stone that crouches, wings folded on its back; it does not fly ----------

def gargoyle_body():
    p = Part()
    blobs = [cap((-0.05, 0.03, 0.0), (0.05, 0.03, 0.0), 0.095, 0.095, SKINB, 0.65),
             cap((0, 0.10, 0.0), (0, 0.30, 0.02), 0.11, 0.14, SKINB),
             cap((0, 0.38, 0.0), (0, 0.56, 0.0), 0.18, 0.23, SKINB),
             cap((-0.22, 0.66, -0.02), (0.22, 0.66, -0.02), 0.14, 0.14, SKINB),
             cap((0, 0.62, 0.0), (0, 0.88, 0.07), 0.13, 0.09, SKINB)]
    for sx in (-1, 1):
        blobs += [cap((sx * 0.15, 0.53, 0.13), (sx * 0.02, 0.51, 0.17), 0.09, 0.085, 9, 0.95)]
    sculpt(p, blobs, 750, voxel=0.022, shade=0.95, mottle=0.03)
    for sx in (-1, 1):                                                                               # folded wings: high elbows, tips to the ground
        root, elbow, wrist = V(sx * 0.10, 0.66, -0.14), V(sx * 0.42, 1.14, -0.34), V(sx * 0.62, 0.90, -0.34)
        horn(p, [root, elbow, wrist], [0.055, 0.045, 0.030], 12, 0.9, 6)
        horn(p, [elbow, elbow + V(sx * 0.02, 0.17, 0.02)], [0.030, 0.002], 0, 0.9, 5)
        tips = [wrist + V(sx * 0.06, -0.62, -0.04), V(sx * 0.46, 0.14, -0.44), V(sx * 0.24, 0.20, -0.36), V(sx * 0.08, 0.34, -0.18)]
        rim = [wrist] + tips
        for i, (a, b) in enumerate(zip(rim, rim[1:])):
            p.poly([elbow, a, a.lerp(b, 0.5) + V(0, 0.10, 0), b], 12, 0.55 + 0.22 * (i % 2), V(0, 0, -1))
        p.poly([elbow, tips[-1], root], 12, 0.6, V(0, 0, -1))
        for tip in tips[:3]:
            horn(p, [elbow, tip], [0.022, 0.006], 12, 1.0, 4)
    return p


def gargoyle_head():
    p = Part()
    blobs = [ball(0, 0.05, -0.01, 0.135, SKINB),
             cap((-0.09, 0.10, 0.09), (0.09, 0.10, 0.09), 0.048, 0.048, 12, 1.0),
             cap((0, 0.03, 0.09), (0, -0.01, 0.19), 0.062, 0.048, 9, 1.0),
             cap((-0.06, -0.09, 0.07), (0.06, -0.09, 0.07), 0.055, 0.055, 9, 0.9),
             cap((0, -0.08, 0.0), (0, -0.10, 0.09), 0.09, 0.065, SKINB)]
    for sx in (-1, 1):
        blobs += [cap((sx * 0.11, 0.06, -0.02), (sx * 0.26, 0.17, -0.07), 0.048, 0.006, SKINB)]
    sculpt(p, blobs, 600, voxel=0.012, shade=0.95, mottle=0.03)
    for sx in (-1, 1):
        eye(p, sx * 0.058, 0.050, 0.135, 0.030, 0.016, socket=DARK)
        horn(p, [V(sx * 0.07, 0.15, 0.03), V(sx * 0.12, 0.27, -0.03), V(sx * 0.11, 0.31, -0.15)], [0.042, 0.026, 0.002], 0, 0.75, 6)
        horn(p, [V(sx * 0.052, -0.085, 0.125), V(sx * 0.062, -0.025, 0.150)], [0.020, 0.002], 0, 1.0, 4)
    p.poly([V(-0.07, -0.048, 0.115), V(0, -0.055, 0.155), V(0.07, -0.048, 0.115), V(0, -0.070, 0.150)], DARK, 0.2, V(0, 0, 1))
    for t in p.t:
        t[0] = [v * 1.18 for v in t[0]]
    return p


def gargoyle_thigh():
    # Lean at the hip: the skinchanger's round haunches, side by side in pale stone, read as buttocks from behind.
    return limb_part([cap((0, 0.0, 0), (0, 0.30, 0.02), 0.062, 0.088, SKINB, 0.72), cap((0, 0.30, 0.02), (0, 1.0, 0), 0.088, 0.050, SKINB, 0.9)], 0.34, 180, thick=1.0)


def gargoyle_tail():
    return limb_part([cap((0, 0.0, 0), (0, 0.55, 0), 0.060, 0.032, SKINB, 1.0), cap((0, 0.55, 0), (0, 0.88, 0), 0.032, 0.016, SKINB, 1.0),
                      cap((0, 0.90, 0), (0, 1.0, 0), 0.050, 0.004, 12, 1.0)], 0.7, 200, thick=1.0)


def werewolf_head():
    p = Part()
    blobs = [ball(0, 0.03, 0.0, 0.135, SKINB),
             cap((0, 0.045, 0.09), (0, 0.005, 0.43), 0.092, 0.048, SKINB),                           # a long muzzle
             cap((0, -0.075, 0.07), (0, -0.205, 0.36), 0.066, 0.028, 9, 0.9),                        # jaw gaping
             cap((-0.095, 0.095, 0.12), (-0.015, 0.075, 0.17), 0.045, 0.030, 12),                    # brows in a scowl
             cap((0.095, 0.095, 0.12), (0.015, 0.075, 0.17), 0.045, 0.030, 12),
             cap((0, 0.0, -0.08), (0, -0.12, -0.12), 0.15, 0.13, 12)]
    for sx in (-1, 1):
        blobs += [cap((sx * 0.09, 0.11, -0.03), (sx * 0.17, 0.23, -0.20), 0.060, 0.006, 12),         # ears laid back
                  cap((sx * 0.10, -0.02, 0.04), (sx * 0.22, -0.09, -0.07), 0.065, 0.016, 12)]        # cheek tufts
    sculpt(p, blobs, 760, voxel=0.013, shade=1.0, mottle=0.12)
    horn(p, [V(0, 0.015, 0.45), V(0, 0.010, 0.505)], [0.040, 0.018], DARK, 0.6, 6)
    p.poly([V(-0.066, -0.040, 0.10), V(0.066, -0.040, 0.10), V(0.030, -0.040, 0.42), V(-0.030, -0.040, 0.42)], DARK, 0.2, V(0, -1, 0.3))
    for sx in (-1, 1):
        eye(p, sx * 0.068, 0.055, 0.180, 0.040, 0.019)
        horn(p, [V(sx * 0.040, -0.028, 0.39), V(sx * 0.046, -0.130, 0.41)], [0.022, 0.001], 0, 1.0, 4)
        horn(p, [V(sx * 0.034, -0.185, 0.33), V(sx * 0.037, -0.105, 0.35)], [0.017, 0.001], 0, 0.95, 4)
        for z in (0.30, 0.23, 0.16):
            horn(p, [V(sx * 0.058, -0.036, z), V(sx * 0.060, -0.082, z + 0.006)], [0.012, 0.001], 0, 0.95, 4)
    return p


def werewolf_thigh():
    return limb_part([cap((0, 0.0, 0), (0, 0.34, 0.01), 0.125, 0.10, SKINB), cap((0, 0.34, 0.01), (0, 1.0, 0), 0.10, 0.058, SKINB)], 0.34, 180, thick=1.0)


def werewolf_shank():
    p = limb_part([cap((0, 0.0, 0), (0, 0.30, -0.01), 0.060, 0.062, SKINB), cap((0, 0.30, -0.01), (0, 1.0, 0), 0.062, 0.040, SKINB)], 0.32, 140, thick=1.0)
    spikes(p, [(V(sx * 0.03, 0.15, -0.05), V(sx * 0.3, 0, -1)) for sx in (-1, 1)], 0.12, 0.03, 12, V(0, 0.9, 0))
    return p


def werewolf_foot():
    p = limb_part([cap((0, 0.0, 0), (0, 0.70, 0), 0.042, 0.046, SKINB), cap((0, 0.82, 0.01), (0, 1.0, 0.06), 0.068, 0.062, 12)], 0.26, 160, thick=1.0)
    for x in (-0.045, 0.0, 0.045):
        horn(p, [V(x, 1.02, 0.10), V(x * 1.2, 1.12, 0.14)], [0.018, 0.001], 0, 0.9, 4)
    return p


# ---------- the Stoneback troll: moss-grey hide, slate slabs grown out of its back, arms to the ground ----------

def troll_body():
    p = Part()
    blobs = [cap((-0.12, 0.02, 0), (0.12, 0.02, 0), 0.17, 0.17, SKINB),
             cap((0, 0.10, 0.03), (0, 0.34, 0.05), 0.20, 0.25, 9, 0.9),                              # pale slack belly
             cap((0, 0.34, -0.03), (0, 0.62, -0.06), 0.27, 0.36, SKINB, 0.82),
             cap((-0.36, 0.72, 0.0), (0.36, 0.72, 0.0), 0.19, 0.19, SKINB),
             cap((0, 0.60, -0.20), (0, 0.88, -0.14), 0.30, 0.22, SKINB, 0.75),                       # the hump
             cap((0, 0.72, 0.04), (0, 0.88, 0.16), 0.17, 0.12, SKINB, 0.7),
             cap((-0.20, 0.0, 0.0), (0.20, 0.0, 0.0), 0.16, 0.16, PELT, 0.7)]
    for sx in (-1, 1):
        blobs += [cap((sx * 0.24, 0.60, 0.17), (sx * 0.05, 0.54, 0.24), 0.13, 0.12, SKINB),
                  cap((sx * 0.46, 0.76, -0.02), (sx * 0.52, 0.64, 0.02), 0.18, 0.13, SKINB)]
    sculpt(p, blobs, 1400, voxel=0.03, shade=0.95, mottle=0.05)
    for x, y, z, hx, hy, hz in ((0, 0.92, -0.38, 0.13, 0.14, 0.08), (-0.20, 0.76, -0.44, 0.11, 0.11, 0.07), (0.21, 0.74, -0.44, 0.10, 0.13, 0.07),
                                (0.02, 0.60, -0.48, 0.14, 0.09, 0.07), (-0.40, 0.88, -0.12, 0.11, 0.10, 0.11), (0.41, 0.89, -0.14, 0.09, 0.08, 0.10),
                                (-0.15, 0.42, -0.38, 0.09, 0.08, 0.06), (0.13, 0.98, -0.24, 0.07, 0.11, 0.07)):
        kit.rock(p, V(x, y, z), hx, hy, hz, 10, 0.9, 0.4)
    for i in range(9):
        x = -0.20 + i * 0.05
        p.poly([V(x - 0.03, 0.0, 0.17), V(x + 0.03, 0.0, 0.17), V(x + 0.012, -0.22 - 0.08 * (i % 3), 0.19)], PELT, 0.7 + 0.2 * (i % 2), V(0, 0, 1))
    return p


def troll_head():
    p = Part()
    blobs = [ball(0, 0.04, -0.02, 0.17, 9, 0.95),
             cap((-0.15, 0.09, 0.12), (0.15, 0.09, 0.12), 0.068, 0.068, PELT, 0.9),                 # brow like a ledge
             cap((0, 0.06, 0.16), (0, -0.07, 0.30), 0.045, 0.085, 9, 1.05),                      # a great drooping nose
             cap((-0.12, -0.13, 0.10), (0.12, -0.13, 0.10), 0.085, 0.085, 9, 0.9),              # underbite
             cap((0, -0.10, 0.0), (0, -0.14, 0.12), 0.13, 0.09, 9, 0.8)]
    for sx in (-1, 1):
        blobs += [cap((sx * 0.15, 0.05, -0.02), (sx * 0.30, 0.02, -0.06), 0.065, 0.045, SKINB),
                  cap((sx * 0.30, 0.02, -0.06), (sx * 0.42, -0.12, -0.08), 0.045, 0.010, SKINB)]     # long hanging ears
    sculpt(p, blobs, 900, voxel=0.016, shade=0.95, mottle=0.05)
    for sx in (-1, 1):
        eye(p, sx * 0.090, 0.028, 0.188, 0.040, 0.022, socket=PELT)
        horn(p, [V(sx * 0.105, -0.11, 0.17), V(sx * 0.160, -0.02, 0.24), V(sx * 0.150, 0.075, 0.23)], [0.048, 0.034, 0.003], 0, 1.0, 6)
    p.poly([V(-0.12, -0.085, 0.16), V(0, -0.10, 0.20), V(0.12, -0.085, 0.16), V(0, -0.125, 0.19)], PELT, 0.25, V(0, 0, 1))
    for x, y, z in ((-0.06, 0.19, -0.02), (0.04, 0.205, -0.07), (0.09, 0.17, 0.02)):
        kit.rock(p, V(x, y, z), 0.055, 0.045, 0.055, 10, 0.85, 0.45)
    for t in p.t:
        t[0] = [v * 1.22 for v in t[0]]
    return p


def troll_forearm():
    p = limb_part([cap((0, 0.0, 0), (0, 0.30, 0), 0.10, 0.14, SKINB), cap((0, 0.30, 0), (0, 0.76, 0), 0.14, 0.10, SKINB),
                   cap((0, 0.86, 0.01), (0, 0.98, 0.03), 0.17, 0.155, SKINB, 0.8)], 0.60, 460, thick=1.0)
    for x, y in ((0.10, 0.20), (-0.09, 0.45)):
        kit.rock(p, V(x, y, -0.09), 0.055, 0.09, 0.05, 10, 0.85, 0.4)
    for x in (-0.11, -0.037, 0.037, 0.11):
        horn(p, [V(x, 1.0, 0.10), V(x * 1.15, 1.13, 0.17)], [0.036, 0.003], 0, 0.85, 4)
    return p


# ---------- the Ettin: a gut, a slab of jaw, scraps of iron it took off someone ----------

def ogre_body():
    p = Part()
    blobs = [cap((-0.12, 0.02, 0), (0.12, 0.02, 0), 0.20, 0.20, SKINB),
             cap((0, 0.14, 0.10), (0, 0.28, 0.11), 0.28, 0.27, 9, 0.9),                              # the gut
             cap((0, 0.34, -0.02), (0, 0.58, -0.02), 0.25, 0.30, SKINB),
             cap((-0.29, 0.73, -0.04), (0.29, 0.73, -0.04), 0.19, 0.19, SKINB),
             cap((0, 0.70, -0.06), (0, 0.92, 0.02), 0.19, 0.13, SKINB),
             cap((-0.42, 0.84, 0.02), (0.30, 0.16, 0.33), 0.052, 0.052, 12, 0.8),                    # a strap across the gut
             cap((-0.32, 0.04, 0.0), (0.32, 0.04, 0.0), 0.085, 0.085, 12, 0.75),
             cap((0.40, 0.80, -0.04), (0.52, 0.68, -0.04), 0.17, 0.13, SKINB),
             cap((-0.38, 0.84, -0.04), (-0.54, 0.74, -0.04), 0.20, 0.16, 4, 0.5)]                    # one iron shoulder
    for sx in (-1, 1):
        blobs += [cap((sx * 0.22, 0.60, 0.17), (sx * 0.04, 0.56, 0.23), 0.13, 0.12, SKINB)]
    sculpt(p, blobs, 1400, voxel=0.028, shade=0.95, mottle=0.03)
    for x, z, d in ((-0.62, -0.04, V(-1, 0.4, 0)), (-0.52, 0.06, V(-0.5, 0.8, 0.4)), (-0.50, -0.16, V(-0.4, 0.8, -0.5))):
        horn(p, [V(x, 0.88, z), V(x, 0.88, z) + d.normalized() * 0.17], [0.036, 0.002], 4, 0.6, 5)
    horn(p, [V(0.07, 0.04, 0.27), V(0.07, 0.04, 0.34)], [0.075, 0.05], 4, 0.5, 8)                    # buckle
    for i in range(12):
        a0, a1 = i * math.tau / 12, (i + 1) * math.tau / 12
        drop = -0.26 - 0.16 * (0.5 + noise.noise(V(i * 2.1, 0.2, 0)))
        top = [V(math.sin(a) * 0.36, 0.03, math.cos(a) * 0.23) for a in (a0, a1)]
        low = [V(math.sin(a) * 0.38, drop + 0.08 * (k % 2), math.cos(a) * 0.28) for k, a in enumerate((a0, a1))]
        p.poly([top[0], top[1], low[1], low[0]], 12, 0.7 + 0.25 * (i % 2), top[0] - V(0, top[0].y, 0))
    return p


def ogre_head():
    p = Part()
    blobs = [ball(0, 0.08, -0.02, 0.15, SKINB),
             cap((-0.12, 0.11, 0.10), (0.12, 0.11, 0.10), 0.058, 0.058, 12, 1.0),
             cap((0, 0.08, 0.13), (0, 0.01, 0.20), 0.036, 0.055, SKINB),
             cap((-0.12, -0.08, 0.07), (0.12, -0.08, 0.07), 0.095, 0.095, 9, 0.95),
             cap((0, -0.10, 0.02), (0, -0.12, 0.11), 0.12, 0.09, SKINB),
             cap((0, 0.21, -0.02), (0, 0.30, -0.13), 0.050, 0.018, 10)]                              # a topknot
    for sx in (-1, 1):
        blobs += [cap((sx * 0.14, 0.05, -0.02), (sx * 0.24, 0.07, -0.06), 0.052, 0.028, SKINB),
                  cap((sx * 0.11, 0.0, 0.08), (sx * 0.13, 0.05, 0.04), 0.055, 0.050, SKINB)]
    sculpt(p, blobs, 800, voxel=0.014, shade=0.95, mottle=0.03)
    for sx in (-1, 1):
        eye(p, sx * 0.066, 0.056, 0.162, 0.034, 0.018, socket=DARK)
        horn(p, [V(sx * 0.088, -0.075, 0.150), V(sx * 0.140, 0.005, 0.200), V(sx * 0.132, 0.072, 0.188)], [0.044, 0.030, 0.003], 0, 1.0, 5)
    p.poly([V(-0.10, -0.045, 0.140), V(0, -0.055, 0.180), V(0.10, -0.045, 0.140), V(0, -0.082, 0.170)], 12, 0.25, V(0, 0, 1))
    for x in (-0.045, -0.015, 0.015, 0.045):
        horn(p, [V(x, -0.078, 0.170), V(x, -0.050, 0.172)], [0.012, 0.005], 0, 0.8, 4)
    for t in p.t:
        t[0] = [v * 1.42 for v in t[0]]
    return p


def ogre_forearm():
    p = limb_part([cap((0, 0.0, 0), (0, 0.28, 0), 0.10, 0.135, SKINB), cap((0, 0.28, 0), (0, 0.80, 0), 0.135, 0.09, SKINB),
                   cap((0, 0.56, 0), (0, 0.76, 0), 0.128, 0.118, 4, 0.5), cap((0, 0.90, 0.01), (0, 1.0, 0.02), 0.12, 0.11, SKINB)], 0.55, 420, thick=1.0)
    return p


def werewolf_arm():
    p = limb_part([cap((0, 0.0, 0), (0, 0.30, 0), 0.070, 0.088, SKINB), cap((0, 0.30, 0), (0, 0.84, 0), 0.088, 0.048, SKINB),
                   cap((0, 0.88, 0.0), (0, 1.0, 0.01), 0.082, 0.075, 12)], 0.46, 280, thick=1.0)
    spikes(p, [(V(sx * 0.05, 0.28, -0.06), V(sx * 0.4, 0, -1)) for sx in (-1, 1)], 0.16, 0.04, 12, V(0, 0.9, 0))
    for x in (-0.055, -0.018, 0.018, 0.055):
        horn(p, [V(x, 1.02, 0.03), V(x * 1.2, 1.14, 0.07), V(x * 1.3, 1.24, 0.06)], [0.022, 0.013, 0.001], 0, 1.0, 4)
    return p


# ---------- the wild wolf: one skinned mesh (Data/meshes/wolf_skinned.skin) on the bones SkinnedMesh3D animates ----------
# The tag where a slot would be is the leg's bone (3..6) or TORSO. UVs point into wolf_tex.png (build_skinned_wolf.mjs).

WOLF_BONES = [(0, 0.62, -0.32), (0, 0.64, 0.24), (0, 0.76, 0.44), (-0.15, 0.58, 0.34), (0.15, 0.58, 0.34), (-0.15, 0.58, -0.38), (0.15, 0.58, -0.38)]
TORSO, MANE_FUR, NOSE, FANG, AMBER = 20, 21, 22, 23, 24
SPOT = {NOSE: (0.75, 0.88), FANG: (0.75, 0.62), AMBER: (0.645, 0.18)}


def wolf_torso():
    blobs = [cap((0, 0.62, -0.46), (0, 0.65, -0.28), 0.155, 0.150, TORSO),                 # haunches
             cap((0, 0.65, -0.28), (0, 0.64, 0.02), 0.130, 0.140, TORSO),                  # the tucked waist
             cap((0, 0.62, 0.06), (0, 0.65, 0.28), 0.175, 0.205, TORSO),                   # deep chest
             cap((0, 0.76, 0.12), (0, 0.76, 0.28), 0.135, 0.140, TORSO),                   # shoulders high
             cap((0, 0.70, 0.30), (0, 0.82, 0.50), 0.150, 0.098, TORSO),                   # thick neck
             cap((0, 0.83, 0.50), (0, 0.835, 0.58), 0.115, 0.105, TORSO),                  # skull
             cap((0, 0.815, 0.62), (0, 0.790, 0.82), 0.066, 0.038, TORSO),                 # muzzle
             cap((0, 0.735, 0.55), (0, 0.685, 0.77), 0.052, 0.024, TORSO),                 # the jaw, open
             cap((-0.065, 0.865, 0.62), (0.065, 0.865, 0.62), 0.032, 0.032, TORSO),        # brow
             cap((0, 0.64, -0.56), (0, 0.55, -0.74), 0.062, 0.098, TORSO),                 # a heavy brush of a tail
             cap((0, 0.55, -0.74), (0, 0.42, -0.96), 0.098, 0.018, TORSO)]
    for sx in (-1, 1):
        blobs += [cap((sx * 0.090, 0.795, 0.58), (sx * 0.125, 0.765, 0.50), 0.040, 0.052, TORSO),   # cheek ruff
                  cap((sx * 0.072, 0.905, 0.52), (sx * 0.105, 1.045, 0.485), 0.040, 0.006, TORSO)]  # ears
        for bone, z, hind in ((3 if sx < 0 else 4, 0.32, False), (5 if sx < 0 else 6, -0.40, True)):
            x = sx * 0.150
            joints = ([(x * 0.8, 0.62, z), (x, 0.40, z + 0.075), (x, 0.19, z - 0.105), (x, 0.045, z - 0.035)] if hind else
                      [(x * 0.8, 0.62, z), (x, 0.38, z - 0.045), (x, 0.17, z + 0.005), (x, 0.045, z + 0.015)])
            thick = [0.100 if hind else 0.085, 0.056, 0.036, 0.034]
            blobs += [cap(joints[i], joints[i + 1], thick[i], thick[i + 1], bone) for i in range(3)]
            blobs += [cap((x, 0.032, joints[3][2]), (x, 0.030, joints[3][2] + 0.085), 0.040, 0.032, bone)]   # paw
    return blobs


def wolf_skin():
    blobs, p = wolf_torso(), Part()
    sculpt(p, blobs, 2200, voxel=0.013, shade=1.0, mottle=0.04)
    body = len(p.t)
    spikes(p, [(V(x, y, z), V(x * 4, 1, 0)) for x in (-0.035, 0.035) for y, z in ((0.87, 0.40), (0.88, 0.30), (0.87, 0.20), (0.86, 0.10), (0.78, -0.02), (0.76, -0.14))], 0.13, 0.034, MANE_FUR, V(0, 0, -1.3))
    spikes(p, [(V(sx * 0.115, y, 0.46), V(sx, -0.3, 0)) for sx in (-1, 1) for y in (0.80, 0.73)], 0.09, 0.034, MANE_FUR, V(0, 0, -1.0))
    horn(p, [V(0, 0.806, 0.815), V(0, 0.800, 0.862)], [0.030, 0.016], NOSE, 1.0, 6)
    p.poly([V(-0.045, 0.760, 0.60), V(0.045, 0.760, 0.60), V(0.022, 0.752, 0.80), V(-0.022, 0.752, 0.80)], NOSE, 1.0, V(0, -1, 0.3))   # roof of the mouth
    for sx in (-1, 1):
        horn(p, [V(sx * 0.030, 0.768, 0.775), V(sx * 0.032, 0.712, 0.785)], [0.012, 0.001], FANG, 1.0, 4)
        horn(p, [V(sx * 0.024, 0.702, 0.755), V(sx * 0.025, 0.740, 0.762)], [0.009, 0.001], FANG, 1.0, 4)
        c, side = V(sx * 0.062, 0.852, 0.652), V(sx * 0.7, 0.1, 0.7).normalized()
        across = V(0, 1, 0).cross(side).normalized()
        for s, slot, out in ((1.7, NOSE, 0.000), (1.0, AMBER, 0.006)):
            q = c + side * out
            p.poly([q - across * 0.017 * s, q - V(0, 0.011 * s, 0), q + across * 0.017 * s, q + V(0, 0.011 * s, 0)], slot, 1.0, side)
    torso = [b for b in blobs]

    def smooth(a, b, t):
        t = max(0, min(1, (t - a) / (b - a)))
        return t * t * (3 - 2 * t)

    def spine(z):
        if z <= -0.32:
            return [(0, 1.0)]
        if z < 0.24:
            s = smooth(-0.32, 0.24, z)
            return [(0, 1 - s), (1, s)]
        s = smooth(0.30, 0.50, z)
        return [(1, 1 - s), (2, s)]

    out = []
    for k, (pts, slot, greys, normals) in enumerate(p.t):
        for v, grey, n in zip(pts, greys, normals):
            tag = min(torso, key=lambda b: distance(v, b))[4] if k < body else TORSO
            weights = spine(v.z)
            if 3 <= tag <= 6:
                w = smooth(0.0, 0.16, 0.62 - v.y)
                weights = [(tag, w), (1 if tag < 5 else 0, 1 - w)]
            if slot in SPOT:
                uv = SPOT[slot]
                g = 1.0
            else:                                                       # fur: round the barrel across, nose to tail down
                around = abs(math.atan2(v.x, v.y - 0.62)) / math.pi
                u = 0.01 + 0.46 * (around if slot != MANE_FUR else 0.04)
                if 3 <= tag <= 6:
                    u = 0.15 + abs(v.x) * 0.4
                uv = (u, max(0.01, min(0.99, (v.z + 0.96) / 1.82)))
                g = max(0.45, min(1.0, (grey if isinstance(grey, float) else 0.86) * (0.86 + 0.2 * smooth(0.4, 0.9, v.y))))
            weights += [(0, 0.0)] * (4 - len(weights))
            out.append(struct.pack("<8f4B4B4f", v.x, v.y, v.z, n.x, n.y, n.z, uv[0], uv[1], *[int(g * 255)] * 3, 255,
                                   *[b for b, _ in weights], *[w for _, w in weights]))
    with open(os.path.join(ROOT, "Data", "meshes", "wolf_skinned.skin"), "wb") as f:
        f.write(b"SKN1" + struct.pack("<i", len(WOLF_BONES)) + b"".join(struct.pack("<3f", *b) for b in WOLF_BONES))
        f.write(struct.pack("<ii", len(out), len(out)) + b"".join(out) + b"".join(struct.pack("<H", i) for i in range(len(out))))
    print(f"monster skin wolf: {len(out) // 3} tris")


# The same wolf cut into the rig's parts, for a ridden one: coat 11, mane 12, dark 13, bone 0.

def moved(p, by):
    for t in p.t:
        t[0] = [v - by for v in t[0]]
    return p


def wolf_body():
    blobs = [(b[0], b[1], b[2], b[3], 11, 1.0) for b in wolf_torso()[:5]]
    blobs += [cap((0, 0.80, -0.34), (0, 0.86, 0.14), 0.045, 0.075, 12), cap((0, 0.86, 0.14), (0, 0.87, 0.40), 0.075, 0.050, 12)]
    p = sculpt(Part(), blobs, 800, voxel=0.016, shade=0.95, mottle=0.12)
    spikes(p, [(V(x, y, z), V(x * 4, 1, 0)) for x in (-0.035, 0.035) for y, z in ((0.88, 0.40), (0.90, 0.30), (0.78, -0.12), (0.77, -0.24))], 0.10, 0.032, 12, V(0, 0, -1.3))
    return moved(p, V(0, 0.62, 0))


def wolf_head():
    keep = [cap((0, 0.78, 0.43), (0, 0.835, 0.55), 0.085, 0.100, 11),
            cap((0, 0.83, 0.50), (0, 0.835, 0.58), 0.115, 0.105, 11),
            cap((0, 0.815, 0.62), (0, 0.790, 0.82), 0.066, 0.038, 11),
            cap((0, 0.735, 0.55), (0, 0.685, 0.77), 0.052, 0.024, 11, 0.9),
            cap((-0.065, 0.865, 0.62), (0.065, 0.865, 0.62), 0.032, 0.032, 12)]
    for sx in (-1, 1):
        keep += [cap((sx * 0.090, 0.795, 0.58), (sx * 0.125, 0.765, 0.50), 0.040, 0.052, 11),
                 cap((sx * 0.072, 0.905, 0.52), (sx * 0.105, 1.035, 0.485), 0.040, 0.006, 12)]
    p = sculpt(Part(), keep, 600, voxel=0.011, shade=0.95, mottle=0.12)
    horn(p, [V(0, 0.806, 0.815), V(0, 0.800, 0.862)], [0.030, 0.016], DARK, 0.6, 6)
    p.poly([V(-0.045, 0.760, 0.60), V(0.045, 0.760, 0.60), V(0.022, 0.752, 0.80), V(-0.022, 0.752, 0.80)], DARK, 0.25, V(0, -1, 0.3))
    for sx in (-1, 1):
        horn(p, [V(sx * 0.030, 0.768, 0.775), V(sx * 0.032, 0.712, 0.785)], [0.012, 0.001], 0, 1.0, 4)
        eye(p, sx * 0.050, 0.848, 0.668, 0.017, 0.011)
    return moved(p, V(0, 0.76, 0.40))


def wolf_tail():
    return limb_part([cap((0, 0.0, 0), (0, 0.45, 0), 0.062, 0.098, 11), cap((0, 0.45, 0), (0, 1.0, 0), 0.098, 0.016, 12)], 0.5, 220, thick=1.0)


def wolf_tack():
    """A stolen blanket and a strap: what a Kob rides on. Slot 0 keeps its own colour."""
    p = Part()
    red, hide = (0.46, 0.17, 0.12), (0.30, 0.18, 0.09)
    ring = lambda z: [V(x, y, z) for x, y in ((-0.20, -0.02), (-0.175, 0.14), (-0.09, 0.265), (0, 0.285), (0.09, 0.265), (0.175, 0.14), (0.20, -0.02))]
    for za, zb, colour, lift in ((-0.14, 0.20, red, 0.0), (0.03, 0.09, hide, 0.012)):
        a, b = ring(za), ring(zb)
        for i in range(len(a) - 1):
            q = [a[i], a[i + 1], b[i + 1], b[i]]
            q = [v * 1.0 + V(v.x, max(0, v.y), 0).normalized() * lift for v in q]
            mid = sum(q, V(0, 0, 0)) / 4
            p.poly(q, 0, tuple(c * (0.9 + 0.2 * (i % 2)) for c in colour), V(mid.x, mid.y, 0))
    return p


# ---------- the Underlain (docs/pre-demo/SUPERNATURAL.md) and their lesser creatures ----------

def sallow_body():
    """Vast and bloated, half water: a sagging belly, folds, weed hanging, sores that glow."""
    p = Part()
    blobs = [cap((0, -0.02, 0.04), (0, 0.18, 0.12), 0.33, 0.40, SKINB),                              # the belly
             cap((0, 0.30, 0.02), (0, 0.52, -0.02), 0.34, 0.28, SKINB),
             cap((-0.24, 0.66, -0.06), (0.24, 0.66, -0.06), 0.20, 0.20, SKINB),
             cap((0, 0.62, -0.18), (0, 0.82, -0.04), 0.26, 0.17, SKINB, 0.8),                        # the hump
             cap((0, 0.12, 0.30), (0, 0.00, 0.26), 0.24, 0.20, 9, 0.9),                              # pale underside
             cap((-0.26, 0.10, 0.08), (0.26, 0.10, 0.08), 0.20, 0.20, SKINB, 0.85),
             cap((-0.30, 0.34, 0.02), (0.30, 0.34, 0.02), 0.16, 0.16, SKINB, 0.9)]
    for x, y, z, r in ((0.30, 0.52, 0.10, 0.09), (-0.34, 0.20, 0.14, 0.10), (0.10, 0.74, -0.30, 0.10), (-0.16, 0.50, -0.26, 0.08), (0.36, 0.08, -0.10, 0.09)):
        blobs.append(ball(x, y, z, r, SKINB, 0.7))                                                   # growths
    sculpt(p, blobs, 1500, voxel=0.028, shade=0.95, mottle=0.14, flat=False)
    for x, y, z in ((0.22, 0.30, 0.36), (-0.28, 0.46, 0.24), (0.05, 0.14, 0.52), (-0.12, 0.62, 0.20)):
        eye(p, x, y, z, 0.034, 0.024)                                                                # sores that look back
    spikes(p, [(V(x, y, z), V(x * 2, -1, z)) for x in (-0.34, -0.2, -0.06, 0.1, 0.24, 0.34) for y, z in ((0.74, -0.14), (0.62, 0.12))], 0.52, 0.11, PELT, V(0, -2.2, 0))
    return p


def sallow_head():
    p = Part()
    blobs = [ball(0, 0.02, -0.02, 0.15, SKINB),
             cap((-0.12, -0.04, 0.06), (0.12, -0.04, 0.06), 0.085, 0.085, SKINB),                    # a mouth as wide as the head
             cap((-0.10, -0.12, 0.08), (0.10, -0.12, 0.08), 0.050, 0.050, 9, 0.9),
             cap((0, 0.08, 0.02), (0, 0.13, -0.08), 0.09, 0.06, SKINB, 0.75)]
    sculpt(p, blobs, 560, voxel=0.012, shade=0.95, mottle=0.10, flat=False)
    p.poly([V(-0.14, -0.065, 0.150), V(0, -0.085, 0.178), V(0.14, -0.065, 0.150), V(0, -0.115, 0.165)], DARK, 0.2, V(0, 0, 1))
    for x in (-0.10, -0.05, 0.0, 0.05, 0.10):
        horn(p, [V(x, -0.070, 0.170), V(x * 1.1, -0.115, 0.180)], [0.012, 0.001], 0, 0.85, 4)
    for x, y, r in ((-0.075, 0.045, 0.028), (0.075, 0.045, 0.028), (0.0, 0.095, 0.018)):
        eye(p, x, y, 0.130, r, r * 0.7)
    spikes(p, [(V(x, 0.12, -0.04), V(x * 3, 0.2, -0.4)) for x in (-0.09, -0.03, 0.03, 0.09)], 0.34, 0.07, PELT, V(0, -2.0, -0.2))
    return p


def sallow_arm():
    return limb_part([cap((0, 0.0, 0), (0, 0.5, 0), 0.11, 0.085, SKINB), cap((0, 0.5, 0), (0, 1.0, 0), 0.085, 0.10, SKINB, 0.85)], 0.55, 300, thick=1.1)


def sallow_fist():
    return limb_part([cap((0, 0.0, 0), (0, 0.62, 0), 0.085, 0.13, SKINB, 0.9), cap((0, 0.7, 0), (0.07, 1.12, 0.03), 0.055, 0.022, 9, 0.9),
                      cap((0, 0.7, 0), (-0.07, 1.10, 0.03), 0.055, 0.022, 9, 0.9), cap((0, 0.7, 0), (0, 1.20, 0.08), 0.055, 0.022, 9, 0.9)], 0.55, 380, thick=1.1)


def sallow_leg():
    return limb_part([cap((0, 0.0, 0), (0, 0.55, 0.02), 0.17, 0.13, SKINB, 0.6), cap((0, 0.55, 0.02), (0, 0.95, 0.06), 0.13, 0.16, PELT, 0.9)], 0.5, 260, thick=1.0)


def harrock_body():
    """Tall and starved: a cage of ribs, a spine that stands out, bark and moss on the shoulders."""
    p = Part()
    blobs = [cap((-0.06, 0.03, 0), (0.06, 0.03, 0), 0.10, 0.10, SKINB, 0.8),
             cap((0, 0.08, 0.0), (0, 0.34, 0.0), 0.07, 0.08, SKINB, 0.7),                            # a waist of nothing
             cap((0, 0.44, 0.02), (0, 0.66, 0.02), 0.17, 0.21, SKINB),
             cap((-0.27, 0.72, -0.02), (0.27, 0.72, -0.02), 0.10, 0.10, SKINB),
             cap((0, 0.70, -0.08), (0, 0.94, 0.08), 0.13, 0.08, PELT)]
    for sx in (-1, 1):
        for y in (0.42, 0.50, 0.58):
            blobs.append(cap((sx * 0.02, y - 0.02, 0.19), (sx * 0.20, y + 0.04, 0.02), 0.028, 0.026, 9, 0.85))   # ribs
        blobs.append(ball(sx * 0.31, 0.77, -0.04, 0.12, PELT, 0.9))                                  # moss on the shoulders
    for y in (0.14, 0.26, 0.40, 0.56):
        blobs.append(ball(0, y, -0.11 - y * 0.14, 0.04, 9, 0.8))
    sculpt(p, blobs, 1300, voxel=0.018, shade=0.95, mottle=0.10)
    spikes(p, [(V(sx * 0.30, y, -0.08), V(sx, 0.5, -0.5)) for sx in (-1, 1) for y in (0.70, 0.80)], 0.26, 0.05, PELT, V(0, -1.0, -0.4))
    for y in (0.30, 0.46, 0.62, 0.78):
        horn(p, [V(0, y, -0.14 - y * 0.12), V(0, y + 0.09, -0.30 - y * 0.10)], [0.030, 0.002], 0, 0.8, 5)
    return p


def harrock_head():
    """A stag's skull on it, antlers wider than its shoulders, two small lights."""
    p = Part()
    blobs = [ball(0, 0.04, -0.01, 0.095, 9),
             cap((0, 0.02, 0.05), (0, -0.14, 0.24), 0.062, 0.028, 9),
             cap((-0.05, -0.08, 0.06), (0, -0.19, 0.19), 0.030, 0.018, 9, 0.7),
             cap((0.05, -0.08, 0.06), (0, -0.19, 0.19), 0.030, 0.018, 9, 0.7),
             cap((0, 0.02, -0.04), (0, -0.14, -0.08), 0.085, 0.06, PELT)]
    sculpt(p, blobs, 560, voxel=0.0095, shade=0.98, mottle=0.08)
    for sx in (-1, 1):
        eye(p, sx * 0.052, 0.030, 0.092, 0.022, 0.016)
        beam = [V(sx * 0.05, 0.10, -0.01), V(sx * 0.22, 0.24, -0.06), V(sx * 0.42, 0.34, -0.04), V(sx * 0.55, 0.52, 0.02), V(sx * 0.56, 0.72, 0.08)]
        horn(p, beam, [0.036, 0.030, 0.024, 0.016, 0.002], 0, 0.9, 6)
        for k, tip in ((1, V(sx * 0.20, 0.46, 0.04)), (2, V(sx * 0.38, 0.58, -0.02)), (3, V(sx * 0.74, 0.58, 0.0))):
            horn(p, [beam[k], (beam[k] + tip) / 2 + V(0, -0.02, 0.03), tip], [0.020, 0.013, 0.001], 0, 0.9, 5)
        horn(p, [V(sx * 0.07, 0.06, 0.07), V(sx * 0.16, 0.08, 0.22)], [0.018, 0.001], 0, 0.9, 5)
    return p


def harrock_limb():
    """Thin, knotted, one knot too many."""
    return limb_part([cap((0, 0.0, 0), (0, 0.34, -0.03), 0.050, 0.030, SKINB), cap((0, 0.34, -0.03), (0, 0.38, -0.03), 0.055, 0.055, 9, 0.8),
                      cap((0, 0.38, -0.03), (0, 0.68, 0.04), 0.032, 0.028, SKINB), cap((0, 0.68, 0.04), (0, 0.72, 0.04), 0.050, 0.050, 9, 0.8),
                      cap((0, 0.72, 0.04), (0, 1.0, 0.0), 0.030, 0.022, PELT)], 0.65, 380, thick=1.15)


def harrock_claw():
    p = harrock_limb()
    for x in (-0.05, 0.0, 0.05):
        horn(p, [V(x * 0.4, 0.94, 0.01), V(x, 1.18, 0.05), V(x * 1.3, 1.36, 0.10)], [0.020, 0.013, 0.001], 0, 0.9, 4)
    return p


def gorm_body():
    """A slow heap of the hill itself: slabs, seams of iron, ore that glows in the cracks."""
    p = Part()
    blobs = [cap((-0.14, 0.04, 0), (0.14, 0.04, 0), 0.17, 0.17, SKINB, 0.8),
             cap((0, 0.18, 0.02), (0, 0.40, 0.02), 0.19, 0.28, SKINB, 0.9),
             cap((-0.30, 0.66, -0.04), (0.30, 0.66, -0.04), 0.25, 0.25, SKINB),
             cap((0, 0.62, -0.22), (0, 0.98, -0.10), 0.30, 0.20, SKINB, 0.85),
             ball(-0.46, 0.80, -0.04, 0.22, PELT), ball(0.48, 0.72, -0.08, 0.19, PELT, 0.9),
             ball(0.12, 0.98, -0.24, 0.16, PELT, 0.85), ball(-0.18, 0.42, 0.16, 0.12, SKINB, 0.7), ball(0.20, 0.54, 0.18, 0.13, 9, 0.85)]
    sculpt(p, blobs, 520, voxel=0.045, shade=0.92, mottle=0.16)
    for a, b in ((V(-0.20, 0.58, 0.25), V(-0.04, 0.34, 0.30)), (V(-0.04, 0.34, 0.30), V(0.10, 0.40, 0.29)), (V(0.02, 0.66, 0.27), V(0.18, 0.74, 0.23))):
        side = V(0.018, 0.012, 0)
        p.poly([a - side, b - side, b + side, a + side], TRIM, 1.0, V(0, 0, 1))                      # ore in the seams
    for x, y, z, d in ((-0.50, 0.96, -0.06, V(-0.4, 1, 0)), (0.52, 0.86, -0.10, V(0.5, 1, 0)), (0.10, 1.10, -0.28, V(0, 1, -0.5)), (-0.20, 0.92, -0.32, V(-0.2, 0.7, -1))):
        at = V(x, y, z)
        horn(p, [at - d.normalized() * 0.06, at + d.normalized() * 0.28], [0.075, 0.004], 4, 0.55, 4)   # iron standing out
    return p


def gorm_head():
    p = Part()
    blobs = [cap((-0.06, 0.0, 0), (0.06, 0.0, 0), 0.12, 0.12, SKINB), cap((-0.13, 0.08, 0.05), (0.13, 0.08, 0.05), 0.065, 0.065, PELT),
             cap((-0.08, -0.10, 0.05), (0.08, -0.10, 0.05), 0.075, 0.075, SKINB, 0.8)]
    sculpt(p, blobs, 220, voxel=0.028, shade=0.95, mottle=0.14)
    eye(p, -0.065, 0.015, 0.128, 0.034, 0.014)
    eye(p, 0.065, 0.015, 0.128, 0.034, 0.014)
    for sx in (-1, 1):
        horn(p, [V(sx * 0.12, 0.10, 0.0), V(sx * 0.24, 0.20, -0.02)], [0.055, 0.003], 4, 0.55, 4)
    return p


def gorm_arm():
    return limb_part([cap((0, 0.0, 0), (0, 0.32, 0), 0.13, 0.09, SKINB), cap((0, 0.50, 0), (0, 1.0, 0), 0.10, 0.13, SKINB, 0.85), cap((0, 0.42, 0), (0, 0.44, 0), 0.05, 0.05, TRIM, 0.9)], 0.5, 200, thick=1.15)


def gorm_fist():
    p = limb_part([cap((0, 0.0, 0), (0, 0.45, 0), 0.09, 0.10, SKINB), cap((0, 0.62, 0), (0, 0.98, 0), 0.19, 0.21, PELT, 0.9)], 0.5, 240, thick=1.1)
    for x, z in ((-0.12, 0.14), (0.12, 0.14), (0.0, 0.20)):
        horn(p, [V(x, 0.90, z * 0.7), V(x * 1.3, 1.14, z * 1.2)], [0.05, 0.003], 4, 0.6, 4)
    return p


def gorm_shin():
    return limb_part([cap((0, 0.0, 0), (0, 0.4, 0), 0.14, 0.11, SKINB), cap((0, 0.5, 0), (0, 1.0, 0.04), 0.12, 0.17, PELT, 0.75)], 0.5, 220, thick=1.05)


def sodling_body():
    p = Part()
    blobs = [cap((-0.05, 0.03, 0), (0.05, 0.03, 0), 0.09, 0.09, SKINB, 0.75),
             cap((0, 0.12, 0.02), (0, 0.38, 0.04), 0.09, 0.14, SKINB),
             cap((-0.17, 0.60, 0), (0.17, 0.58, 0), 0.09, 0.08, SKINB),
             cap((0, 0.40, 0.04), (0, 0.62, 0.0), 0.14, 0.12, 9, 0.8),
             ball(0.06, 0.24, 0.12, 0.09, 9, 0.9),
             cap((0, 0.58, 0.02), (0, 0.88, 0.18), 0.075, 0.055, SKINB)]
    sculpt(p, blobs, 620, voxel=0.017, shade=0.95, mottle=0.16, flat=False)
    spikes(p, [(V(x, y, 0.06), V(x * 2, -1, 0.3)) for x in (-0.18, -0.08, 0.04, 0.16) for y in (0.62, 0.20)], 0.34, 0.075, PELT, V(0, -2.0, 0))
    return p


def sodling_head():
    p = Part()
    blobs = [ball(0, 0.02, 0, 0.10, 9), cap((0, -0.04, 0.03), (0, -0.14, 0.05), 0.07, 0.045, SKINB, 0.8)]
    sculpt(p, blobs, 300, voxel=0.01, shade=0.95, mottle=0.12, flat=False)
    for sx in (-1, 1):
        eye(p, sx * 0.04, 0.015, 0.096, 0.022, 0.018)
    p.poly([V(-0.04, -0.06, 0.096), V(0, -0.14, 0.095), V(0.04, -0.06, 0.096), V(0, -0.05, 0.10)], DARK, 0.15, V(0, 0, 1))
    spikes(p, [(V(x, 0.09, -0.02), V(x * 4, 0.1, -0.2)) for x in (-0.06, -0.02, 0.03, 0.06)], 0.26, 0.028, PELT, V(0, -2.4, 0))
    return p


def whinner_body():
    """A hound with no flesh on it: deep chest, tucked belly, a ridge of quills."""
    p = Part()
    blobs = [cap((0, 0.0, 0.26), (0, 0.03, 0.34), 0.17, 0.14, SKINB),
             cap((0, 0.05, 0.10), (0, 0.03, -0.22), 0.11, 0.055, SKINB, 0.85),
             cap((0, 0.03, -0.28), (0, 0.04, -0.40), 0.09, 0.075, SKINB),
             cap((0, 0.06, 0.34), (0, 0.18, 0.46), 0.09, 0.065, PELT)]
    for sx in (-1, 1):
        for z in (0.10, 0.18, 0.26):
            blobs.append(cap((sx * 0.14, -0.05, z), (sx * 0.06, 0.12, z - 0.03), 0.022, 0.022, 9, 0.8))
    sculpt(p, blobs, 800, voxel=0.015, shade=0.95, mottle=0.08)
    for z, h in ((0.36, 0.24), (0.26, 0.30), (0.14, 0.26), (0.02, 0.18), (-0.12, 0.14), (-0.30, 0.12)):
        horn(p, [V(0, 0.10, z), V(0, 0.10 + h, z - h * 0.8)], [0.026, 0.001], 0, 0.8, 4)
    return p


def whinner_head():
    p = Part()
    blobs = [ball(0, 0.03, 0.0, 0.085, SKINB), cap((0, 0.02, 0.05), (0, -0.02, 0.26), 0.050, 0.022, 9),
             cap((0, -0.05, 0.02), (0, -0.11, 0.22), 0.040, 0.016, SKINB, 0.7)]
    sculpt(p, blobs, 360, voxel=0.0085, shade=0.98, mottle=0.08)
    p.poly([V(-0.045, -0.035, 0.12), V(0, -0.055, 0.25), V(0.045, -0.035, 0.12), V(0, -0.07, 0.15)], DARK, 0.2, V(0, 0, 1))
    for sx in (-1, 1):
        eye(p, sx * 0.045, 0.045, 0.074, 0.022, 0.012)
        horn(p, [V(sx * 0.05, 0.09, -0.01), V(sx * 0.14, 0.22, -0.06), V(sx * 0.13, 0.32, -0.02)], [0.022, 0.013, 0.001], 0, 0.9, 5)
        for z in (0.14, 0.20):
            horn(p, [V(sx * 0.026, -0.025, z), V(sx * 0.030, -0.085, z + 0.01)], [0.008, 0.001], 0, 0.95, 4)
    return p


def grubber_body():
    """Low, plated and broad: a digger's back."""
    p = Part()
    blobs = [cap((0, 0.0, -0.18), (0, 0.04, 0.14), 0.19, 0.23, SKINB), cap((0, -0.06, 0.20), (0, -0.04, 0.30), 0.14, 0.12, 9, 0.85)]
    for z, r in ((0.12, 0.19), (-0.04, 0.20), (-0.20, 0.17), (-0.34, 0.12)):
        blobs.append(cap((-0.07, 0.13 + r * 0.2, z), (0.07, 0.13 + r * 0.2, z), r * 0.66, r * 0.66, PELT, 0.9))
    sculpt(p, blobs, 820, voxel=0.02, shade=0.95, mottle=0.12)
    for z in (0.10, -0.06, -0.22):
        horn(p, [V(0, 0.26, z), V(0, 0.40, z - 0.12)], [0.045, 0.002], 0, 0.7, 4)
    return p


def grubber_head():
    p = Part()
    blobs = [ball(0, 0, 0, 0.11, SKINB), cap((0, -0.02, 0.05), (0, -0.05, 0.17), 0.075, 0.04, 9), cap((-0.08, 0.06, 0.02), (0.08, 0.06, 0.02), 0.055, 0.055, PELT)]
    sculpt(p, blobs, 320, voxel=0.012, shade=0.95, mottle=0.1)
    for sx in (-1, 1):
        eye(p, sx * 0.055, 0.025, 0.105, 0.014, 0.010)
        horn(p, [V(sx * 0.07, -0.06, 0.09), V(sx * 0.14, -0.10, 0.20), V(sx * 0.03, -0.11, 0.28)], [0.030, 0.020, 0.001], 0, 0.9, 5)
    return p


def grubber_claw():
    p = limb_part([cap((0, 0.0, 0), (0, 0.55, 0), 0.075, 0.06, SKINB), cap((0, 0.55, 0), (0, 0.86, 0), 0.06, 0.095, PELT, 0.9)], 0.4, 220, thick=1.0)
    for x in (-0.07, 0.0, 0.07):
        horn(p, [V(x * 0.5, 0.82, 0.02), V(x, 1.14, 0.06), V(x * 1.2, 1.28, 0.14)], [0.030, 0.018, 0.001], 0, 0.85, 4)
    return p


def grubber_mound():
    """The earth it heaves up as it goes: all that shows of it."""
    p = Part()
    blobs = [ball(0, -0.04, 0, 0.22, PELT, 0.8)]
    for x, y, z, r in ((0.2, 0.0, 0.1, 0.11), (-0.18, 0.02, -0.12, 0.13), (0.02, 0.08, -0.22, 0.09), (-0.1, 0.1, 0.18, 0.08), (0.14, 0.12, -0.04, 0.07)):
        blobs.append(ball(x, y, z, r, PELT, 0.9))
    return sculpt(p, blobs, 300, voxel=0.03, shade=0.9, mottle=0.2)


UNDERLAIN = [sallow_body, sallow_head, sallow_arm, sallow_fist, sallow_leg, harrock_body, harrock_head, harrock_limb, harrock_claw,
             gorm_body, gorm_head, gorm_arm, gorm_fist, gorm_shin, sodling_body, sodling_head, whinner_body, whinner_head,
             grubber_body, grubber_head, grubber_claw, grubber_mound]


def build():
    wolf_skin()
    parts = PARTS + [brute_body, brute_head, brute_arm, brute_leg, werewolf_body, werewolf_head, werewolf_arm, werewolf_thigh, werewolf_shank, werewolf_foot, troll_body, troll_head, troll_forearm, ogre_body, ogre_head, ogre_forearm, minotaur_body, minotaur_head, minotaur_shin, minotaur_axe, gargoyle_body, gargoyle_head, gargoyle_thigh, gargoyle_tail, wolf_body, wolf_head, wolf_tail, wolf_tack] + UNDERLAIN
    built = {}
    for fn in parts:
        built[fn.__name__] = fn()
        print(f"monster part {fn.__name__}: {len(built[fn.__name__].t)} tris")
    kit.write(os.path.join(ROOT, "Data", "meshes", "monsters.bin"), built)
    return built


if __name__ == "__main__":
    kit.BASE = kit.read_pack(os.path.join(ROOT, "Data", "meshes", "units3d.bin"))
    made = build()
    if "--sheet" in sys.argv:
        kit.preview(made, sys.argv[sys.argv.index("--sheet") + 1])

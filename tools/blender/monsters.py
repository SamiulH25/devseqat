"""Monster parts, sculpted: shapes run together by a voxel remesh, thinned, and shaded by how closed in each point is.
Writes Data/meshes/monsters.bin, laid over the unit pack and kit.bin (a part of the same name replaces theirs).

    blender -b -P tools/blender/monsters.py [-- --sheet out.png]

Material slots and axes are kit.py's: +y up, +z front. Heads sit round the head's centre.
"""
import bpy, bmesh, math, os, sys
from mathutils import Vector, noise
from mathutils.bvhtree import BVHTree

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import importlib, kit
importlib.reload(kit)
from kit import V, Part, horn, ROOT, SKIN, HAIR, DARK, TRIM, CLOTH, CLOTHDARK, LEATHER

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


def eye(p, x, y, z, w=0.017, h=0.011, lit=True):
    """A lit eye in a dark socket: two flat lozenges, so they stay sharp at a few pixels."""
    for dz, s, slot, grey in ((0, 1.7, DARK, 0.25), (0.006, 1.0, TRIM, 1.0)):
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


def build():
    built = {}
    for fn in PARTS:
        built[fn.__name__] = fn()
        print(f"monster part {fn.__name__}: {len(built[fn.__name__].t)} tris")
    kit.write(os.path.join(ROOT, "Data", "meshes", "monsters.bin"), built)
    return built


if __name__ == "__main__":
    kit.BASE = kit.read_pack(os.path.join(ROOT, "Data", "meshes", "units3d.bin"))
    made = build()
    if "--sheet" in sys.argv:
        kit.preview(made, sys.argv[sys.argv.index("--sheet") + 1])

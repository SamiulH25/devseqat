"""Remaster the game's own unit models: same shapes, proportions and colours; rounder surfaces and real materials.

Input is one dump a troop of the vertex buffer the game draws (36 bytes a vertex: position, normal, colour, uv;
colour alpha = pattern << 4 | metal, see Shaders/unit3d.glsl). Run inside Blender (MCP or `-b -P`):

    load(dumpdir, ids, tex)   builds the scene "Remaster": each troop as it is and remastered
    render(outdir)            one PNG each, `<id>_now.png` and `<id>_new.png`

Rounding is PN triangles: every original vertex stays where it was, smooth edges bow out along their normals,
sharp edges stay straight, so the silhouette and design are the game's.
"""
import math, os, struct
import bpy, bmesh
from mathutils import Vector

SCENE = "Remaster"
SHARP = math.radians(66)  # six-sided limbs (60 degrees) round off; boxes (90) stay crisp
FLAT = math.radians(21)
LEVEL = 5  # segments an edge


def lin(c):
    return c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4


def read(path):
    """Triangles of (position, rgb, pattern, metal, uv, cell). Game is Y up, +Z forward; Blender Z up, -Y forward."""
    raw = open(path, "rb").read()
    tris = []
    for t in range(len(raw) // 108):
        corners = []
        for k in range(3):
            x, y, z, nx, ny, nz, col, u, v = struct.unpack_from("<6fI2f", raw, (t * 3 + k) * 36)
            r, g, b, a = col & 255, col >> 8 & 255, col >> 16 & 255, col >> 24 & 255
            corners.append((Vector((x, -z, y)), (r / 255, g / 255, b / 255), a >> 4, (a & 15) / 15, u, v, Vector((nx, -nz, ny))))
        face = (corners[1][0] - corners[0][0]).cross(corners[2][0] - corners[0][0])
        if face.dot(corners[0][6] + corners[1][6] + corners[2][6]) < 0:
            corners[1], corners[2] = corners[2], corners[1]
        pat, metal, u0 = corners[0][2], corners[0][3], corners[0][4]
        cell = int(u0 // 100) - 1 if u0 > 50 else -1
        uvs = [(c[4] - (cell + 1) * 100, c[5]) if cell >= 0 else (c[4], c[5]) for c in corners]
        tris.append(([c[0] for c in corners], [c[1] for c in corners], pat, metal, uvs, cell))
    return tris


def kind(pat, metal):
    if pat in (1, 9):
        return "mail"
    if pat in (2, 10):
        return "scale"
    if pat == 5:
        return "fur"
    if metal > 0.35:
        return "metal"
    if pat in (3, 12):
        return "padded"
    if pat in (11, 13):
        return "cloth"
    if pat == 14:
        return "wood"
    if pat == 15:
        return "leather"
    return "plain"


# ---------------------------------------------------------------- materials

class Nodes:
    def __init__(self, m):
        self.nt = m.node_tree

    def new(self, type_, **inputs):
        n = self.nt.nodes.new(type_)
        for k, v in inputs.items():
            self.set(n.inputs[int(k[1:])], v)
        return n

    def set(self, socket, v):
        if isinstance(v, bpy.types.NodeSocket):
            self.nt.links.new(v, socket)
        else:
            socket.default_value = v

    def math(self, op, a, b=None):
        n = self.nt.nodes.new("ShaderNodeMath")
        n.operation = op
        self.set(n.inputs[0], a)
        if b is not None:
            self.set(n.inputs[1], b)
        return n.outputs[0]


def material(k, painted, tex):
    name = f"RM_{k}{'_p' if painted else ''}"
    m = bpy.data.materials.get(name)
    if m:
        return m
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    N = Nodes(m)
    bsdf = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    colour = N.new("ShaderNodeAttribute")
    colour.attribute_name = "col"
    base = colour.outputs["Color"]
    if painted:
        # the pixel-art detail painted on this part: atlas of 8 x 16 cells, multiplies the colour twice over
        at = N.new("ShaderNodeAttribute")
        at.attribute_name = "paint_at"
        cell = N.new("ShaderNodeAttribute")
        cell.attribute_name = "paint_cell"
        frac = N.new("ShaderNodeVectorMath")
        frac.operation = "FRACTION"
        N.set(frac.inputs[0], at.outputs["Vector"])
        sep = N.new("ShaderNodeSeparateXYZ", i0=frac.outputs[0])
        cs = N.new("ShaderNodeSeparateXYZ", i0=cell.outputs["Vector"])
        u = N.math("MULTIPLY", N.math("ADD", cs.outputs[0], sep.outputs[0]), 0.125)
        v = N.math("SUBTRACT", 1.0, N.math("MULTIPLY", N.math("ADD", cs.outputs[1], sep.outputs[1]), 0.0625))
        uv = N.new("ShaderNodeCombineXYZ", i0=u, i1=v)
        img = N.new("ShaderNodeTexImage")
        img.image = bpy.data.images.load(tex, check_existing=True)
        img.interpolation = "Cubic"
        N.set(img.inputs["Vector"], uv.outputs[0])
        double = N.new("ShaderNodeVectorMath")
        double.operation = "SCALE"
        N.set(double.inputs[0], img.outputs["Color"])
        double.inputs["Scale"].default_value = 1.7
        mul = N.new("ShaderNodeVectorMath")
        mul.operation = "MULTIPLY"
        N.set(mul.inputs[0], base)
        N.set(mul.inputs[1], double.outputs[0])
        base = mul.outputs[0]

    metal, rough = {"mail": (0.65, 0.40), "scale": (0.7, 0.4), "metal": (0.85, 0.30), "padded": (0.0, 0.85),
                    "cloth": (0.0, 0.85), "wood": (0.0, 0.6), "leather": (0.0, 0.55), "fur": (0.0, 0.8), "plain": (0.0, 0.66)}[k]
    bsdf.inputs["Metallic"].default_value = metal
    bsdf.inputs["Roughness"].default_value = rough

    pos = N.new("ShaderNodeNewGeometry").outputs["Position"]
    height, strength, distance, shade = None, 0.0, 0.004, None

    def noise(scale, stretch=(1, 1, 1), detail=3.0):
        mp = N.new("ShaderNodeVectorMath")
        mp.operation = "MULTIPLY"
        N.set(mp.inputs[0], pos)
        mp.inputs[1].default_value = stretch
        t = N.new("ShaderNodeTexNoise")
        t.inputs["Scale"].default_value = scale
        t.inputs["Detail"].default_value = detail
        N.set(t.inputs["Vector"], mp.outputs[0])
        return t.outputs[0]

    if k == "mail":
        # rows of rings, every other row shifted; on the part's own metre coordinates so the rows follow a limb
        if painted:
            sep = N.new("ShaderNodeSeparateXYZ", i0=pos)
            across, up_ = N.math("ADD", sep.outputs[0], sep.outputs[1]), sep.outputs[2]
        else:
            uvm = N.new("ShaderNodeAttribute")
            uvm.attribute_name = "paint_at"
            sep = N.new("ShaderNodeSeparateXYZ", i0=uvm.outputs["Vector"])
            across, up_ = sep.outputs[0], sep.outputs[1]
        row = N.math("MULTIPLY", up_, 68.0)
        shift = N.math("MULTIPLY", N.math("MODULO", N.math("FLOOR", row), 2.0), 0.5)
        along = N.math("MULTIPLY", across, 60.0)
        fx = N.math("SUBTRACT", N.math("FRACT", N.math("ADD", along, shift)), 0.5)
        fz = N.math("SUBTRACT", N.math("FRACT", row), 0.5)
        r = N.math("SQRT", N.math("ADD", N.math("MULTIPLY", fx, fx), N.math("MULTIPLY", fz, fz)))
        ring = N.math("MAXIMUM", N.math("SUBTRACT", 1.0, N.math("MULTIPLY", N.math("ABSOLUTE", N.math("SUBTRACT", r, 0.34)), 5.5)), 0.0)
        height, strength, distance = ring, 0.9, 0.006
        shade = N.math("ADD", 0.80, N.math("MULTIPLY", ring, 0.60))
    elif k == "scale":
        v = N.new("ShaderNodeTexVoronoi")
        v.inputs["Scale"].default_value = 34
        N.set(v.inputs["Vector"], pos)
        height, strength, distance = v.outputs["Distance"], 0.6, 0.008
        shade = N.math("SUBTRACT", 1.15, N.math("MULTIPLY", v.outputs["Distance"], 0.35))
    elif k == "metal":
        wear = noise(9, detail=6)
        height, strength, distance = noise(70), 0.04, 0.003
        shade = N.math("ADD", 0.98, N.math("MULTIPLY", wear, 0.24))
        rr = N.math("ADD", 0.20, N.math("MULTIPLY", noise(22, detail=5), 0.22))
        N.set(bsdf.inputs["Roughness"], rr)
    elif k in ("cloth", "padded", "plain"):
        weave = noise(260 if k != "plain" else 150, detail=1)
        height, strength, distance = weave, 0.35 if k != "plain" else 0.10, 0.002
        shade = N.math("ADD", 0.86, N.math("MULTIPLY", noise(11, detail=4), 0.28))
    elif k == "wood":
        grain = noise(14, (5.0, 5.0, 0.35), 5)
        height, strength = grain, 0.3
        shade = N.math("ADD", 0.55, N.math("MULTIPLY", grain, 0.9))
    elif k == "leather":
        grain = noise(120)
        height, strength, distance = grain, 0.35, 0.003
        shade = N.math("ADD", 0.68, N.math("MULTIPLY", noise(16, detail=5), 0.66))
    elif k == "fur":
        strands = noise(26, (3.0, 3.0, 0.4), 4)
        height, strength, distance = strands, 0.7, 0.008
        shade = N.math("ADD", 0.62, N.math("MULTIPLY", strands, 0.76))

    tint = N.new("ShaderNodeVectorMath")
    tint.operation = "SCALE"
    N.set(tint.inputs[0], base)
    N.set(tint.inputs["Scale"], shade if shade is not None else 1.0)
    N.set(bsdf.inputs["Base Color"], tint.outputs[0])
    bump = N.new("ShaderNodeBump")
    bump.inputs["Strength"].default_value = strength
    bump.inputs["Distance"].default_value = distance
    N.set(bump.inputs["Height"], height)
    N.set(bsdf.inputs["Normal"], bump.outputs["Normal"])
    return m


# ---------------------------------------------------------------- rounding

def key(p):
    return (round(p.x, 4), round(p.y, 4), round(p.z, 4))


def corner_normals(tris):
    """A normal for each corner: the faces round that point, split where they meet at a hard angle."""
    faces = []
    around = {}
    for i, t in enumerate(tris):
        a, b, c = t[0]
        n = (b - a).cross(c - a)
        faces.append(n.normalized() if n.length > 1e-12 else Vector((0, 0, 1)))
        for p in t[0]:
            around.setdefault(key(p), []).append(i)
    out = []
    for i, t in enumerate(tris):
        mine = []
        for p in t[0]:
            total = Vector((0, 0, 0))
            for j in around[key(p)]:
                if faces[i].dot(faces[j]) < math.cos(SHARP):
                    continue
                a, b, c = tris[j][0]
                k = next(x for x, q in enumerate((a, b, c)) if key(q) == key(p))
                q = (a, b, c)
                e1, e2 = q[(k + 1) % 3] - q[k], q[(k + 2) % 3] - q[k]
                w = e1.angle(e2, 0.0)
                total += faces[j] * w
            mine.append(total.normalized() if total.length > 1e-9 else faces[i])
        out.append(mine)
    return faces, out


def round_off(tris, level=LEVEL):
    faces, normals = corner_normals(tris)
    edges = {}
    for i, t in enumerate(tris):
        for k in range(3):
            a, b = key(t[0][k]), key(t[0][(k + 1) % 3])
            edges.setdefault((min(a, b), max(a, b)), []).append(i)

    def bows(a, b):
        """Round an edge only where the bend shows: near-flat surfaces stay put, or they poke through what lies on them."""
        fs = edges[(min(key(a), key(b)), max(key(a), key(b)))]
        return len(fs) == 2 and math.cos(SHARP) <= faces[fs[0]].dot(faces[fs[1]]) <= math.cos(FLAT)

    verts, polys, loops = [], [], []
    for i, (P, C, pat, metal, UV, cell) in enumerate(tris):
        Nn = normals[i]
        ctrl = {}
        for a, b in ((0, 1), (1, 2), (2, 0)):
            smooth = bows(P[a], P[b])
            for s, e in ((a, b), (b, a)):
                c = (P[s] * 2 + P[e]) / 3
                if smooth:
                    bow = (P[e] - P[s]).dot(Nn[s])
                    limit = (P[e] - P[s]).length * 0.45
                    c -= Nn[s] * (max(-limit, min(limit, bow)) / 3)
                ctrl[(s, e)] = c
        E = sum(ctrl.values(), Vector((0, 0, 0))) / 6
        mid = E + (E - (P[0] + P[1] + P[2]) / 3) / 2

        def at(u, v, w):
            return (P[0] * u ** 3 + P[1] * v ** 3 + P[2] * w ** 3
                    + ctrl[(0, 1)] * (3 * u * u * v) + ctrl[(1, 0)] * (3 * u * v * v)
                    + ctrl[(1, 2)] * (3 * v * v * w) + ctrl[(2, 1)] * (3 * v * w * w)
                    + ctrl[(2, 0)] * (3 * w * w * u) + ctrl[(0, 2)] * (3 * w * u * u) + mid * (6 * u * v * w))

        index = {}
        for r in range(level + 1):
            for s in range(level + 1 - r):
                u, v, w = (level - r - s) / level, r / level, s / level
                index[(r, s)] = len(verts)
                verts.append(at(u, v, w))
                mix = lambda vals: tuple(vals[0][n] * u + vals[1][n] * v + vals[2][n] * w for n in range(len(vals[0])))
                loops.append((mix(C), mix(UV), pat, metal, cell))
        for r in range(level):
            for s in range(level - r):
                polys.append((index[(r, s)], index[(r + 1, s)], index[(r, s + 1)], i))
                if s < level - r - 1:
                    polys.append((index[(r + 1, s)], index[(r + 1, s + 1)], index[(r, s + 1)], i))
    return verts, polys, loops


# ---------------------------------------------------------------- building

def build_object(name, tris, coll, tex, remaster):
    if remaster:
        verts, polys, info = round_off(tris)
    else:
        verts, polys, info = [], [], []
        for i, (P, C, pat, metal, UV, cell) in enumerate(tris):
            n = len(verts)
            verts += P
            info += [(C[k], UV[k], pat, metal, cell) for k in range(3)]
            polys.append((n, n + 1, n + 2, i))
    me = bpy.data.meshes.new(name)
    me.from_pydata([tuple(v) for v in verts], [], [p[:3] for p in polys])
    cols = me.attributes.new("col", "FLOAT_COLOR", "CORNER")
    at = me.attributes.new("paint_at", "FLOAT_VECTOR", "CORNER")
    cells = me.attributes.new("paint_cell", "FLOAT_VECTOR", "CORNER")
    slots = []
    li = 0
    for pi, p in enumerate(polys):
        src = tris[p[3]]
        cell = src[5]
        if remaster:
            m = material(kind(src[2], src[3]), cell >= 0, tex)
            if m.name not in slots:
                slots.append(m.name)
                me.materials.append(m)
            me.polygons[pi].material_index = slots.index(m.name)
        for vi in p[:3]:
            c, uv = info[vi][0], info[vi][1]
            cols.data[li].color = (lin(c[0]), lin(c[1]), lin(c[2]), 1.0)
            at.data[li].vector = (uv[0], uv[1], 0.0)
            cells.data[li].vector = (cell % 8, cell // 8, 0.0) if cell >= 0 else (0, 0, 0)
            li += 1
    if not remaster:
        # the game's own look, flat: its colours and painted detail on a matte surface
        for pi, p in enumerate(polys):
            src = tris[p[3]]
            m = flat_material(src[5] >= 0, tex)
            if m.name not in slots:
                slots.append(m.name)
                me.materials.append(m)
            me.polygons[pi].material_index = slots.index(m.name)
    bm = bmesh.new()
    bm.from_mesh(me)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=0.0002)
    bm.to_mesh(me)
    bm.free()
    if remaster:
        for p in me.polygons:
            p.use_smooth = True
        me.set_sharp_from_angle(angle=SHARP)
    o = bpy.data.objects.new(name, me)
    coll.objects.link(o)
    if remaster:
        # a hair of bevel so hard edges catch the light
        b = o.modifiers.new("bevel", "BEVEL")
        b.width, b.segments, b.limit_method, b.angle_limit = 0.004, 2, "ANGLE", SHARP
        b.use_clamp_overlap, b.harden_normals = True, False
    return o


def flat_material(painted, tex):
    m = material("plain", painted, tex).copy() if not bpy.data.materials.get(f"RM_flat{painted}") else bpy.data.materials[f"RM_flat{painted}"]
    if m.name != f"RM_flat{painted}":
        m.name = f"RM_flat{painted}"
        bsdf = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
        for link in list(bsdf.inputs["Normal"].links):
            m.node_tree.links.remove(link)
        tint = bsdf.inputs["Base Color"].links[0].from_node
        for link in list(tint.inputs["Scale"].links):
            m.node_tree.links.remove(link)
        tint.inputs["Scale"].default_value = 1.0
        bsdf.inputs["Roughness"].default_value = 0.9
    return m


def load(dumpdir, ids, tex):
    for o in [o for o in bpy.data.objects if o.name.startswith("RM_")]:
        bpy.data.objects.remove(o, do_unlink=True)
    for c in [c for c in bpy.data.collections if c.name.startswith("RM_")]:
        bpy.data.collections.remove(c)
    for group in (bpy.data.meshes, bpy.data.materials, bpy.data.lights, bpy.data.cameras):
        for d in [d for d in group if d.name.startswith("RM_") and d.users == 0]:
            group.remove(d)
    scene = bpy.data.scenes.get(SCENE) or bpy.data.scenes.new(SCENE)
    if bpy.context.window:
        bpy.context.window.scene = scene
    x = 0.0
    for uid in ids:
        tris = read(os.path.join(dumpdir, uid + ".bin"))
        for new in (False, True):
            tag = "new" if new else "now"
            c = bpy.data.collections.new(f"RM_{uid}_{tag}")
            scene.collection.children.link(c)
            o = build_object(f"RM_{uid}_{tag}", tris, c, tex, new)
            o.location = (x, 0.0 if new else 3.5, 0.0)
            print(uid, tag, len(o.data.polygons), "faces")
        x += 3.0
    setup(scene)


def setup(scene):
    c = bpy.data.collections.new("RM_lights")
    scene.collection.children.link(c)
    for name, energy, colour, rot in (("key", 3.4, (1.0, 0.95, 0.87), (50, 0, -38)), ("fill", 1.2, (0.74, 0.83, 1.0), (68, 0, 60)), ("rim", 3.2, (0.85, 0.90, 1.0), (55, 0, 155))):
        l = bpy.data.lights.new("RM_" + name, "SUN")
        l.energy, l.color, l.angle = energy, colour, math.radians(10)
        o = bpy.data.objects.new("RM_" + name, l)
        o.rotation_euler = tuple(math.radians(a) for a in rot)
        c.objects.link(o)
    cam = bpy.data.cameras.new("RM_cam")
    cam.type = "ORTHO"
    o = bpy.data.objects.new("RM_cam", cam)
    c.objects.link(o)
    scene.camera = o
    w = bpy.data.worlds.get("RM_world") or bpy.data.worlds.new("RM_world")
    w.use_nodes = True
    nt = w.node_tree
    nt.nodes.clear()
    co = nt.nodes.new("ShaderNodeTexCoord")
    sep = nt.nodes.new("ShaderNodeSeparateXYZ")
    mr = nt.nodes.new("ShaderNodeMapRange")
    mr.inputs["From Min"].default_value = -1.0
    ramp = nt.nodes.new("ShaderNodeValToRGB")
    e = ramp.color_ramp.elements
    e[0].position, e[0].color = 0.30, (0.06, 0.05, 0.045, 1)
    e[1].position, e[1].color = 0.95, (0.80, 0.87, 1.0, 1)
    ramp.color_ramp.elements.new(0.52).color = (0.36, 0.37, 0.40, 1)
    bg = nt.nodes.new("ShaderNodeBackground")
    out = nt.nodes.new("ShaderNodeOutputWorld")
    nt.links.new(co.outputs["Generated"], sep.inputs[0])
    nt.links.new(sep.outputs["Z"], mr.inputs["Value"])
    nt.links.new(mr.outputs[0], ramp.inputs[0])
    nt.links.new(ramp.outputs[0], bg.inputs[0])
    nt.links.new(bg.outputs[0], out.inputs[0])
    scene.world = w
    scene.render.engine = "BLENDER_EEVEE"
    scene.render.film_transparent = True
    scene.view_settings.view_transform = "Standard"
    scene.render.image_settings.file_format = "PNG"
    scene.render.image_settings.color_mode = "RGBA"


def render(outdir, azimuth=38, elevation=9, size=(1000, 1200), only=None):
    scene = bpy.data.scenes[SCENE]
    os.makedirs(outdir, exist_ok=True)
    names = [c.name for c in scene.collection.children if c.name != "RM_lights"]
    a, e = math.radians(azimuth), math.radians(elevation)
    to_eye = Vector((math.sin(a) * math.cos(e), -math.cos(a) * math.cos(e), math.sin(e)))
    right = Vector((math.cos(a), math.sin(a), 0))
    up = to_eye.cross(right).normalized()
    for name in names:
        if only and not any(name.startswith("RM_" + u) for u in only):
            continue
        for c in scene.collection.children:
            c.hide_render = c.name not in (name, "RM_lights")
        o = bpy.data.collections[name].objects[0]
        pts = [o.location + v.co for v in o.data.vertices]
        xs, ys, ds = [p.dot(right) for p in pts], [p.dot(up) for p in pts], [p.dot(to_eye) for p in pts]
        centre = right * (min(xs) + max(xs)) / 2 + up * (min(ys) + max(ys)) / 2 + to_eye * (min(ds) + max(ds)) / 2
        w, h = (max(xs) - min(xs)) * 1.08, (max(ys) - min(ys)) * 1.06
        cam = scene.camera
        cam.data.ortho_scale = max(h, w * size[1] / size[0])
        cam.location = centre + to_eye * 20
        cam.rotation_euler = to_eye.to_track_quat("Z", "Y").to_euler()
        scene.render.resolution_x, scene.render.resolution_y = size
        scene.render.filepath = os.path.join(outdir, name[3:] + ".png")
        bpy.ops.render.render(write_still=True, scene=scene.name)
    for c in scene.collection.children:
        c.hide_render = False

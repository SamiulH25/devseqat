"""Missiles and thrown war gear, built in Blender and written as an IMSH pack the game reads over units3d (Data/meshes/war.bin).

    blender -b -P tools/blender/war_assets.py

Run inside a live Blender (exec with __name__ = "__main__") it writes the pack and lays the models out in a scene IF_war.
Game axes: y runs up the weapon from the nock or hand, as in tools/gltf/parts/weapons.mjs. The slot is the unit material id
(Mesh3D `M`: steel 4, brass 6, leather 7, wood 8, dark 13, trim 3 = the side's colour). Shafts are far thicker than life:
a true arrow is thinner than one art pixel and vanishes.
"""
import bpy, math, os, struct, sys
from mathutils import Vector

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
sys.path.insert(0, os.path.join(ROOT, "tools", "blender"))
import camp_models as C

NEUTRAL, CLOTH, TRIM, STEEL, BRASS, LEATHER, WOOD, DARK = 0, 1, 3, 4, 6, 7, 8, 13
V = C.V


def blade(m, y0, y1, w, thick, slot=STEEL, barb=0.0):
    """A leaf or barbed point: four facets, so it catches the light as it turns."""
    mid = y0 + (y1 - y0) * (0.1 if barb else 0.35)
    tip, root = V(0, y1, 0), V(0, y0 + barb, 0)
    for sx in (-1, 1):
        edge = V(sx * w, mid if not barb else y0 - barb * 0.4, 0)
        for sz in (-1, 1):
            ridge = V(0, mid, sz * thick)
            m.face([tip, edge, ridge], slot, 1.15 if sz > 0 else 0.9)
            m.face([edge, root, ridge], slot, 0.95 if sz > 0 else 0.75)


def vanes(m, y0, y1, w, n=3, slot=TRIM):
    for i in range(n):
        a = i * math.tau / n
        d = V(math.cos(a), 0, math.sin(a))
        m.face([d * 0.012 + V(0, y1 + 0.03, 0), d * w + V(0, y1 - 0.03, 0), d * w + V(0, y0 - 0.02, 0), d * 0.012 + V(0, y0, 0)], slot, 1.1)


def arrow():
    m = C.Model()
    m.tube(V(0, 0.0, 0), V(0, 0.62, 0), 0.015, 0.015, WOOD, 1.2, segs=6)
    m.tube(V(0, -0.005, 0), V(0, 0.025, 0), 0.021, 0.021, DARK, segs=6)          # the nock
    blade(m, 0.60, 0.76, 0.046, 0.017, barb=0.045)
    vanes(m, 0.03, 0.16, 0.058)
    return m


def bolt():
    m = C.Model()
    m.tube(V(0, 0.0, 0), V(0, 0.60, 0), 0.022, 0.024, WOOD, 0.95, segs=6)
    blade(m, 0.56, 0.76, 0.040, 0.034)
    vanes(m, 0.02, 0.20, 0.055, n=2, slot=LEATHER)
    return m


def firepot():
    """A clay pot of liquid fire, bound in cord, its wick alight."""
    m = C.Model()
    prof = [(0.001, -0.06), (0.07, -0.045), (0.115, 0.03), (0.11, 0.10), (0.055, 0.165), (0.04, 0.19), (0.05, 0.215)]
    m.lathe(V(0, 0, 0), prof, LEATHER, 1.25, segs=10)
    m.tube(V(0, 0.05, 0), V(0, 0.075, 0), 0.122, 0.122, DARK, segs=10, caps=False)
    m.tube(V(0, 0.20, 0), V(0.025, 0.27, 0), 0.016, 0.010, TRIM, segs=5)
    blade(m, 0.25, 0.37, 0.035, 0.03, BRASS)
    return m


def net_weights(m, ring, r=0.022):
    for p in ring:
        m.tube(p + V(0, -r, 0), p + V(0, r, 0), r, r, DARK, segs=5)


def net_bundle():
    """Gathered in the hand: a loose roll of cords with the lead weights hanging."""
    m = C.Model()
    for i in range(7):
        a = i * math.tau / 7
        top = V(math.cos(a) * 0.02, 0.06, math.sin(a) * 0.02)
        low = V(math.cos(a) * 0.11, -0.22, math.sin(a) * 0.11)
        m.tube(top, low, 0.009, 0.009, LEATHER, 1.2, segs=4, caps=False)
        b = a + math.tau / 7
        m.tube(top.lerp(low, 0.6), V(math.cos(b) * 0.11, -0.22, math.sin(b) * 0.11).lerp(V(math.cos(b) * 0.02, 0.06, math.sin(b) * 0.02), 0.4), 0.007, 0.007, LEATHER, 1.0, segs=4, caps=False)
        net_weights(m, [low])
    return m


def net_spread():
    """In flight and over a man's head: an open web across x and z, sagging toward its weighted rim."""
    m = C.Model()
    n, rings = 8, (0.18, 0.38, 0.6)
    at = lambda i, r: V(math.cos(i * math.tau / n) * r, -r * r * 0.55, math.sin(i * math.tau / n) * r)
    for i in range(n):
        prev = V(0, 0, 0)
        for r in rings:
            m.tube(prev, at(i, r), 0.011, 0.011, LEATHER, 1.2, segs=4, caps=False)
            m.tube(at(i, r), at(i + 1, r), 0.011, 0.011, LEATHER, 1.05, segs=4, caps=False)
            prev = at(i, r)
    net_weights(m, [at(i, rings[-1]) for i in range(n)], 0.03)
    return m


def harpoon():
    m = C.Model()
    m.tube(V(0, -0.55, 0), V(0, 0.50, 0), 0.020, 0.022, WOOD, 1.1, segs=6)
    m.tube(V(0, 0.48, 0), V(0, 0.62, 0), 0.016, 0.016, STEEL, segs=6)
    blade(m, 0.60, 0.80, 0.075, 0.018, barb=0.07)
    for i in range(4):                                                            # the line, lapped round the haft
        y = -0.50 + i * 0.05
        m.tube(V(0, y, 0), V(0, y + 0.028, 0), 0.046, 0.046, LEATHER, 1.3 - i * 0.1, segs=8, caps=False)
    m.tube(V(0.04, -0.50, 0), V(0.09, -0.70, 0), 0.010, 0.010, LEATHER, 1.2, segs=4, caps=False)
    return m


MODELS = {"weapon_arrow": arrow, "weapon_bolt": bolt, "weapon_firepot": firepot, "weapon_net": net_bundle, "missile_net": net_spread, "weapon_harpoon": harpoon}


def faces(model):
    """(position, normal, slot, grey) triples, flat facets, lighter toward the point."""
    import bmesh
    bm = model.bm
    bmesh.ops.triangulate(bm, faces=bm.faces[:])
    bm.normal_update()
    out = []
    for f in bm.faces:
        for v in f.verts:
            out.append((v.co.copy(), f.normal.copy(), f[model.slot], min(1.0, 0.86 * f[model.tone])))
    return out


def write(path, parts):
    with open(path, "wb") as f:
        f.write(b"IMSH" + struct.pack("<II", 1, len(parts)))
        for name, tris in parts.items():
            f.write(struct.pack("<H", len(name)) + name.encode() + struct.pack("<I", len(tris)))
            for p, n, slot, grey in tris:
                g = int(round(max(0, min(1, grey)) * 255))
                f.write(struct.pack("<8f4B", p.x, p.y, p.z, n.x, n.y, n.z, slot, 0.0, g, g, g, 255))


def preview(parts):
    scene = bpy.data.scenes.get("IF_war") or bpy.data.scenes.new("IF_war")
    for ob in list(scene.collection.objects):
        bpy.data.objects.remove(ob, do_unlink=True)
    colours = {NEUTRAL: (.5, .5, .5), CLOTH: (.1, .2, .5), TRIM: (.7, .55, .15), STEEL: (.45, .5, .56), BRASS: (.9, .45, .05),
               LEATHER: (.25, .1, .04), WOOD: (.3, .17, .07), DARK: (.03, .03, .035)}
    for k, (name, tris) in enumerate(parts.items()):
        me = bpy.data.meshes.new(name)
        me.from_pydata([(p.x, -p.z, p.y) for p, _, _, _ in tris], [], [(i, i + 1, i + 2) for i in range(0, len(tris), 3)])
        slots = sorted({t[2] for t in tris})
        for s in slots:
            mat = bpy.data.materials.get(f"IFW_{s}") or bpy.data.materials.new(f"IFW_{s}")
            mat.use_nodes = True
            next(n for n in mat.node_tree.nodes if n.type == "BSDF_PRINCIPLED").inputs["Base Color"].default_value = (*colours[s], 1)
            mat.diffuse_color = (*colours[s], 1)
            me.materials.append(mat)
        for i, poly in enumerate(me.polygons):
            poly.material_index = slots.index(tris[i * 3][2])
        ob = bpy.data.objects.new(name, me)
        ob.location = (k * 0.55 + (0.5 if k > 3 else 0), 0, 0)
        scene.collection.objects.link(ob)
    bpy.context.window.scene = scene


if __name__ == "__main__":
    parts = {}
    for name, fn in MODELS.items():
        parts[name] = faces(fn())
        print(f"war part {name}: {len(parts[name]) // 3} tris")
    write(os.path.join(ROOT, "Data", "meshes", "war.bin"), parts)
    if not bpy.app.background:
        preview(parts)

"""The map's places, built in Blender with world_kit.py / arch_kit.py and written to Data/meshes/places.bin (IMSH v1) and places.json.

    blender -b -P tools/blender/place_models.py        # build and write the pack

Run inside a live Blender (exec; set HERE to this folder first): `build()` returns the parts and leaves the open scenes alone.

Houses (place_houses.py) come in `house_<kind>_<n>` pairs: `_body` (walls up to the eaves: x -w/2..w/2, y -d/2..d/2, z 0..h; the door faces +y, which the
game calls -d) and `_roof` (its foot at the eaves, rising `rise`), so the game can set a people's own roof pitch and stretch a house to its lot.
Towers, battlements and gates (place_towers.py) are `tower_<round|square>_shaft`, `..._head_<cap>`, `wall_tile`, `gate_block`. places.json lists each
house's size, rise and tags (PlaceKit3D.cs reads it); the game picks the variant nearest a lot's size.
"""
import math, os, sys, random, importlib, json

try:
    HERE = os.path.dirname(os.path.abspath(__file__))
except NameError:               # exec'd in a live Blender: the caller sets HERE
    pass
if HERE not in sys.path:
    sys.path.insert(0, HERE)
import world_kit as wk
importlib.reload(wk)
import arch_kit as ak
importlib.reload(ak)
import place_towers as pt
importlib.reload(pt)
import place_houses as ph
importlib.reload(ph)
from world_kit import Soup, V, clamp, lerp, mix, fbm, occlude, normalize, write_pack, to_blender, stage, clear, srgb, UP
from arch_kit import *
from mathutils import Matrix

META = {}        # written to places.json


def finish(s, reach=0.45, floor=0.5):
    """Bake occlusion, then bring each slot's mean grey back to 1 so the baked shade costs a model its shadows, not its colour."""
    bake(s, reach=reach, floor=floor)
    for sl in (WALL, ROOF, WOOD, STONE, DOOR, CAP, MASON):
        normalize(s, slots=(sl,), target=1.0)


TINT = {FIX: None, WALL: srgb(210, 196, 164), ROOF: srgb(70, 86, 118), WOOD: srgb(94, 66, 44), STONE: srgb(150, 146, 136),
        DOOR: srgb(94, 66, 44), GLASS: srgb(46, 40, 34), CAP: srgb(70, 86, 118), MASON: srgb(138, 134, 126)}


def preview(parts, name="IF_places", per_row=6, gap=4.0, tints=None):
    """Lay `parts` (name -> Soup, or a tuple whose first item is one) out in the preview scene with a style's colours."""
    scene = stage(name)
    clear(scene, "w_")
    obs = to_blender({k: (v[0] if isinstance(v, tuple) else v) for k, v in parts.items()}, scene, per_row=per_row, gap=gap, tints=tints or TINT)
    return scene, obs


def whole_soups(kinds=None):
    """Every house assembled (body and roof together), baked, for looking at: name -> (soup, n_body, z_eave, meta, kind, size)."""
    out = {}
    for kind, (gen, sizes) in ph.HOUSES.items():
        if kinds and kind not in kinds:
            continue
        for i, (w, d, h, opts) in enumerate(sizes):
            s, nb, ze, meta = gen(11 + i * 7 + len(kind), w, d, h, **opts)
            finish(s)
            out[f"{kind.lower()}_{i}"] = (s, nb, ze, meta, kind, (w, d, h))
    return out


def tower_parts():
    """Every tower shaft and head, the wall tiles and the gate block."""
    parts = {}
    for shape in ("round", "square"):
        parts[f"tower_{shape}_shaft"] = pt.finish_shaft(pt.shaft(shape, 5))
        for cap in ("cone", "pyramid", "merlons", "swallow", "dome", "onion"):
            parts[f"tower_{shape}_head_{cap}"] = pt.head(shape, cap, 9)
    parts["wall_tile"] = pt.wall_tile(3)
    parts["wall_tile_swallow"] = pt.wall_tile(3, swallow=True)
    parts["gate_block"] = pt.gate_block(4)
    return parts


def tower_preview(shape, cap):
    """A shaft under its head, as one soup, for looking at."""
    s = Soup()
    s.append(pt.finish_shaft(pt.shaft(shape, 5)))
    s.append(pt.head(shape, cap, 9), Matrix.Translation(V(0, 0, pt.T0)))
    return s


def build():
    """The whole pack: name -> Soup, with META (places.json) filled in."""
    parts = {}
    META.clear()
    META["houses"], META["chimneys"] = [], []
    for name, (s, nb, ze, meta, kind, (w, d, h)) in whole_soups().items():
        body, roof = split(s, nb, ze)
        parts[f"house_{name}_body"], parts[f"house_{name}_roof"] = body, roof
        META["houses"].append(dict(name=f"house_{name}", kind=kind, w=w, d=d, h=ze, rise=round(meta["rise"], 4), tags=meta.get("tags", [])))
    for k in range(3):
        parts[f"chimney_{k}"] = ph.chimney_part(31 + k * 5, k)
        META["chimneys"].append(dict(name=f"chimney_{k}"))
    parts.update(tower_parts())
    META["tower"] = dict(height=pt.T0)
    return parts


def main():
    root = os.path.dirname(os.path.dirname(HERE))
    parts = build()
    write_pack(os.path.join(root, "Data", "meshes", "places.bin"), parts)
    with open(os.path.join(root, "Data", "meshes", "places.json"), "w") as fh:
        json.dump(META, fh, indent=1)
    for name, soup in parts.items():
        print(f"places {name}: {soup.tris()} tris")
    print("places total", sum(p.tris() for p in parts.values()))


if __name__ == "__main__":
    main()

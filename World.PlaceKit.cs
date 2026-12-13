using Microsoft.Xna.Framework;

namespace Ironfield;

/// The places' buildings from the Blender kit (PlaceKit3D, tools/blender/place_models.py), laid where the code-built ones stood: each hook
/// returns false, laying nothing, when the pack holds no model near the size asked, and the code-built piece is built as before. Drawing only.
sealed partial class World
{
    /// How far a house's roof rises above its eaves (the people's pitch on the span the old code used).
    static float KitRise(HouseKind kind, PlaceStyle st, float w, float d) => kind switch
    {
        HouseKind.Tall => w * st.Pitch,
        HouseKind.Hall => d * st.Pitch * 1.2f,
        HouseKind.Stucco => MathF.Min(w, d) * st.Pitch,
        HouseKind.Cube or HouseKind.Yurt or HouseKind.Tent => 0,
        _ => d * st.Pitch,
    };

    /// The height of a house's roof above its walls' foot at (x, z) from the middle, the ridge `rise` above the eaves `h`.
    static float KitRoofY(HouseKind kind, float w, float d, float h, float rise, float x, float z)
    {
        float hw = w / 2, hd = d / 2;
        switch (kind)
        {
            case HouseKind.Tall: return h + rise * MathF.Max(0, 1 - MathF.Abs(x) / hw);
            case HouseKind.Stucco:
            {
                float rl = MathF.Max(0, hw - hd), s = MathF.Min(hw, hd);
                return h + rise * MathF.Max(0, MathF.Min(1 - MathF.Abs(z) / s, 1 - MathF.Max(0, MathF.Abs(x) - rl) / s));
            }
            case HouseKind.Cube: return h;
            default: return h + rise * MathF.Max(0, 1 - MathF.Abs(z) / hd);
        }
    }

    /// The colours a house takes from its people: walls, roof, timber, stone, doors (the glass is dark and lamplit at night, masonry shows its courses).
    PlaceKit3D.Palette KitPalette(PlaceStyle st, Color wall, Color roof, Color wood, Color stone, Color cap, Color? mason = null) => new PlaceKit3D.Palette()
        .Set(PlaceKit3D.Wall, wall).Set(PlaceKit3D.Roof, roof).Set(PlaceKit3D.Wood, wood).Set(PlaceKit3D.Stone, stone, Courses)
        .Set(PlaceKit3D.Door, st.DoorColour).Set(PlaceKit3D.Glass, Glass, WindowTag).Set(PlaceKit3D.Cap, cap).Set(PlaceKit3D.Mason, mason ?? wall, Courses);

    /// A house from the pack in place of `Dwelling`'s switch: its walls stand on `floor` (the footing, if the ground slopes, already laid), its
    /// roof on the eaves `h` up. The chimney, if asked for, stands near the ridge and smokes.
    bool KitHouse(Mesh m, HouseKind kind, PlaceStyle st, Vector3 b, Vector3 floor, float sink, float w, float d, float h, float yaw, Random r,
        bool chimney, Color wall, Color roof, Color wood)
    {
        var v = PlaceKit3D.Pick(kind.ToString(), w, d, h, r);
        if (v == null) return false;
        var ax = Dir3(yaw); var az = new Vector3(-ax.Z, 0, ax.X);
        var stone = Jitter(st.Stone, r, 0.05f);
        var pal = KitPalette(st, wall, roof, wood, stone, st.CapColour);
        float rise = KitRise(kind, st, w, d);
        // The ground's slope: a skirt of the people's stone from the lowest corner up into the plinth.
        if (sink > 0.03f)
        {
            m.Tag = Courses;
            m.Walls(floor, w * 1.01f, d * 1.01f, sink + 0.04f, yaw, stone);
            m.Tag = Vector2.Zero;
        }
        float sx = w / v.W, sz = d / v.D;
        PlaceKit3D.Lay(m, v.Body, b, ax, az, new Vector3(sx, h / v.H, sz), pal);
        PlaceKit3D.Lay(m, v.Top, b + Vector3.Up * h, ax, az, new Vector3(sx, v.Rise > 0.01f ? rise / v.Rise : 1, sz), pal);
        if (chimney && kind is HouseKind.Timber or HouseKind.Stone or HouseKind.Cabin or HouseKind.Chalet or HouseKind.Stucco or HouseKind.Tall && PlaceKit3D.Chimneys > 0)
        {
            float cx = w * 0.3f, cz = d * 0.1f, cw = MathF.Max(0.15f, d * 0.15f);
            float roofY = KitRoofY(kind, w, d, h, rise, cx, cz);
            float top = MathF.Max(roofY + 0.42f, h + rise + 0.12f), y0 = roofY - 0.22f;
            var at = b + ax * cx + az * cz;
            PlaceKit3D.LayChimney(m, r.Next(3), at + Vector3.Up * y0, ax, az, cw, top - y0, pal);
            m.Chimneys.Add(at + Vector3.Up * (top + 0.04f));
        }
        m.Tag = Vector2.Zero;
        return true;
    }

    // ---------- towers, walls, gates ----------

    /// The colours a tower, wall or gate takes: masonry in the wall's colour (with the courses the shader draws if `coursed`), trim a shade
    /// lighter, the cap, lamplit slits.
    PlaceKit3D.Palette MasonryPalette(PlaceStyle st, Color col, bool coursed, Color cap)
    {
        var tag = coursed ? Courses : Vector2.Zero;
        return new PlaceKit3D.Palette().Set(PlaceKit3D.Mason, col, tag).Set(PlaceKit3D.Stone, Kit.Mul(col, 1.1f), tag).Set(PlaceKit3D.Cap, cap)
            .Set(PlaceKit3D.Glass, Glass, WindowTag).Set(PlaceKit3D.Wood, st.Wood).Set(PlaceKit3D.Wall, col).Set(PlaceKit3D.Roof, st.RoofColour).Set(PlaceKit3D.Door, st.DoorColour);
    }

    /// A tower's body from the pack, its foot at `foot`, `total` tall, a little over `r` wide, narrowing by the style's taper; false if the pack has none.
    bool KitShaft(Mesh m, PlaceStyle st, Vector3 foot, float total, float r, float yaw, bool round, Color col, bool coursed)
    {
        var shaft = PlaceKit3D.Part(round ? "tower_round_shaft" : "tower_square_shaft");
        if (shaft == null) return false;
        var ax = Dir3(yaw); var az = new Vector3(-ax.Z, 0, ax.X);
        float s = r * 1.05f;
        PlaceKit3D.Lay(m, shaft, foot, ax, az, new Vector3(s, total / PlaceKit3D.TowerHeight, s), MasonryPalette(st, col, coursed, st.CapColour), st.Taper, PlaceKit3D.TowerHeight);
        return true;
    }

    /// What tops a tower, from the pack: a crown and its cap, on the shaft's top `top` (radius, or half side, `r`).
    bool KitCap(Mesh m, PlaceStyle st, Cap cap, Vector3 top, float r, float yaw, bool round, Color col, bool coursed)
    {
        string name = cap switch
        {
            Cap.Cone => round ? "cone" : "pyramid", Cap.Pyramid => "pyramid", Cap.Dome => "dome", Cap.Onion => "onion", Cap.Swallow => "swallow", _ => "merlons",
        };
        var head = PlaceKit3D.Part($"tower_{(round ? "round" : "square")}_head_{name}");
        if (head == null) return false;
        var ax = Dir3(yaw); var az = new Vector3(-ax.Z, 0, ax.X);
        var rng = new Random(Rng.Mix(BitConverter.SingleToInt32Bits(top.X), BitConverter.SingleToInt32Bits(top.Z), 3));
        float s = r / 0.965f, tall = cap is Cap.Cone or Cap.Pyramid ? st.Tall : 1;
        PlaceKit3D.Lay(m, head, top, ax, az, new Vector3(s, s * tall, s), MasonryPalette(st, col, coursed, Jitter(st.CapColour, rng, 0.07f)));
        return true;
    }

    /// The top of a curtain's length from `p0` along `along` (`seg` long, its outside `outN`): the pack's battlement, a tile to each merlon.
    bool KitBattlement(Mesh m, PlaceStyle st, Vector2 p0, Vector2 along, float seg, Vector2 outN, float top, float thick, float u, Color col, bool coursed)
    {
        var tile = PlaceKit3D.Part(st.Cap == Cap.Swallow ? "wall_tile_swallow" : "wall_tile");
        if (tile == null || thick < 0.05f) return false;
        int n = Math.Max(1, (int)MathF.Round(seg / (0.75f * u)));
        var a3 = new Vector3(along.X, 0, along.Y);
        if (Vector2.Dot(new Vector2(along.Y, -along.X), outN) < 0) a3 = -a3; // the tile's outside is its -az: turn it to face out
        var az = new Vector3(-a3.Z, 0, a3.X);
        var pal = MasonryPalette(st, col, coursed, st.CapColour);
        var scale = new Vector3(seg / (n * 0.75f), u, thick / 0.5f);
        for (int i = 0; i < n; i++) PlaceKit3D.Lay(m, tile, At(p0 + along * (seg * (i + 0.5f) / n), top), a3, az, scale, pal);
        return true;
    }

    /// A gatehouse's block from the pack (arched in both faces, battlemented), standing on the highest ground under it; false if the pack has none.
    bool KitGate(Mesh m, PlaceStyle st, Vector2 g, float lo, float hi, float gw, float gd, float gh, float yaw, Color col, bool coursed)
    {
        var block = PlaceKit3D.Part("gate_block");
        if (block == null) return false;
        var ax = Dir3(yaw); var az = new Vector3(-ax.Z, 0, ax.X);
        if (hi - lo > 0.02f) // a slope: the block's footing goes down to the lowest corner
        {
            m.Tag = coursed ? Courses : Vector2.Zero;
            m.Box(At(g, lo - 0.4f), gw, gd, hi - lo + 0.45f, yaw, col);
            m.Tag = Vector2.Zero;
        }
        PlaceKit3D.Lay(m, block, At(g, hi), ax, az, new Vector3(gw / 2.1f, gh / 2.86f, gd / 1.6f), MasonryPalette(st, col, coursed, st.CapColour));
        return true;
    }
}

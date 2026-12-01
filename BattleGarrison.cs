using Microsoft.Xna.Framework;

namespace Ironfield;

/// The garrison (docs/pre-demo/SIEGES.md "As rebuilt"): bows along the walkways, foot on the walls, behind the gate and at the heart,
/// horse kept within; men sent along the wall to where ladders come up; and the fall back by stages, wall, street, heart.
public sealed partial class Battle
{
    /// A stretch of walkway a company stands along.
    readonly record struct WallPost(Vector2 At, Vector2 Out, float Length);

    /// The walkways that face the attackers, cut into stretches a company can hold, nearest the gate first.
    static List<WallPost> WallPosts(Fortress w, int ring)
    {
        var posts = new List<WallPost>();
        var segs = w.Segments.Where(s => s.Ring == ring && !s.IsGate && !s.Breached).ToList();
        var facing = segs.Where(s => s.Out.Y < -0.2f).ToList();
        if (facing.Count == 0) facing = segs;
        for (int i = 0; i < facing.Count;)
        {
            int j = i + 1;
            float len = facing[i].Length;
            while (j < facing.Count && facing[j].Prev == facing[j - 1].Id && Vector2.Dot(facing[j].Out, facing[i].Out) > 0.99f && len < 22) len += facing[j++].Length;
            var mid = (facing[i].A + facing[j - 1].B) * 0.5f;
            posts.Add(new(mid - facing[i].Out * 0.9f, facing[i].Out, len));
            i = j;
        }
        var gate = w.Gates.FirstOrDefault(g => g.Ring == ring) ?? w.MainGate;
        return posts.OrderBy(p => Vector2.Distance(p.At, gate.Pos)).ToList();
    }

    void DeployDefenders(List<Company> onField)
    {
        var w = Wall!;
        var gate = w.MainGate;
        var wall = WallPosts(w, 0);
        if (w.InnerRing.Length >= 3) wall.InsertRange(Math.Min(4, wall.Count), WallPosts(w, 1).Take(2));
        // Starting morale from supplies and walls (SE3).
        float moraleMod = (w.Supplies < 10 ? -12f : w.Supplies < 20 ? -5f : 0f) + (w.WallsLevel >= 2 ? 6f : 0f);
        int post = 0, foot = 0, horse = 0;
        bool bows = onField.Any(c => Ironfield.Armies.RoleOf(c) == "archers");
        foreach (var c in onField.OrderBy(c => Ironfield.Armies.RoleOf(c) == "archers" ? 0 : 1))
        {
            string role = Ironfield.Armies.RoleOf(c);
            Vector2 at, front;
            int cols, layer;
            void OnWall()
            {
                var p = wall[post++ % wall.Count];
                (at, front, layer) = (p.At - p.Out * (post > wall.Count ? 1.3f : 0), p.Out, 0);
                cols = Math.Clamp((int)((p.Length - 1.5f) / 1.3f), 3, Math.Max(3, c.Count));
            }
            at = w.Heart; front = -Vector2.UnitY; cols = Math.Min(c.Count, 8); layer = 2;
            if (role == "archers") OnWall();
            else if (role == "horse") at = w.Heart + new Vector2((horse++ % 2 == 0 ? -1 : 1) * 7f, 2f + 4 * (horse / 2));
            else
                switch (foot++ % 4)
                {
                    case 0: at = gate.Pos - gate.Out * 11f; front = gate.Out; cols = Math.Min(c.Count, 10); layer = 0; break; // the yard behind the gate
                    case 1: OnWall(); break;
                    case 2 when !bows: OnWall(); break;
                    case 2: at = w.Heart - gate.Out * -8f; front = gate.Out; break; // the reserve, at the heart
                    default: OnWall(); break;
                }
            var s = AddSquad(1, Troops.Get(c.Troop), c.Count, at, cols, front, c);
            if (moraleMod != 0) foreach (var u in s.Units) u.Morale = Math.Clamp(u.Morale + moraleMod, 15, 100);
            Role(1, role).Add(s);
            lateral[s] = 0;
            posts[s] = at;
            postFront[s] = front;
            postCols[s] = cols;
            defLayer[s] = layer;
            if (layer == 2 && !s.Cavalry) defReserve ??= s;
        }
        defReserve ??= SquadsOf(1).FirstOrDefault(s => s != eGuard && defLayer.GetValueOrDefault(s) == 2);
        eGuard.Anchor = w.Heart + new Vector2(0, 5f);
        eGuard.Front = -Vector2.UnitY;
        foreach (var u in eGuard.Units) u.Pos = eGuard.Anchor;
        MountWallEngines();
    }

    readonly Dictionary<Squad, Vector2> postFront = new();
    readonly Dictionary<Squad, int> postCols = new();

    void PostAt(Squad s, Vector2 at, Vector2 front, int cols, int layer)
    {
        posts[s] = at;
        postFront[s] = front;
        postCols[s] = cols;
        defLayer[s] = layer;
    }

    /// The defenders' general: companies on the wall keep it and close on whoever climbs; a ladder or a tower's bridge with
    /// nobody near it draws the nearest foot along the walkway; a place broken open is met in the street behind it; beaten
    /// companies fall back on the heart, and the reserve goes to whoever has come furthest in.
    void SiegeDefend()
    {
        var w = Wall!;
        var inside = Units.Where(u => u.Team == 0 && u.Active && !u.Routing && (w.Inside(u.Pos) || u.Lift > 3)).ToList();
        bool heart = inside.Count(u => u.Lift < 2 && Vector2.Distance(u.Pos, w.Heart) < w.HeartRadius + 16f) >= 3;
        var heads = new List<(Vector2 Top, Vector2 Out)>();
        foreach (var l in w.Ladders) if (l.Planted && l.Down <= 0 && !w.Segments[l.SegmentId].Breached) heads.Add((l.Top, l.Out));
        foreach (var r in w.Ramps) heads.Add((r.Top, r.Out));
        var sent = new HashSet<Squad>();
        foreach (var h in heads) // who keeps each way up
        {
            Squad? keeper = null;
            float bd = 45;
            foreach (var s in SquadsOf(1))
            {
                if (s == eGuard || s.Alive == 0 || s.Works != null || s.Cavalry || sent.Contains(s) || !Garrisons(s) || defLayer.GetValueOrDefault(s) != 0) continue;
                if (!(s.Units.Count(u => u.Active && u.Lift > 2) * 2 > s.Alive) && heads.Count > 2) continue;
                float d = Vector2.Distance(s.Center, h.Top);
                if (d < bd) { bd = d; keeper = s; }
            }
            if (keeper == null) continue;
            sent.Add(keeper);
            HoldAt(keeper, h.Top + h.Out * 0.9f, h.Out, Math.Min(6, keeper.Alive));
        }
        foreach (var s in SquadsOf(1))
        {
            if (s == eGuard || s.Alive == 0 || s.Works != null) continue;
            var post = posts.TryGetValue(s, out var p) ? p : w.MainGate.Pos - w.MainGate.Out * 11f;
            int layer = defLayer.GetValueOrDefault(s);
            bool bows = s.Units.Any(u => u.Active && u.Ammo > 0);
            if (heart && layer < 2 && !bows && s.Units.Count(u => u.Lift > 2) * 2 < s.Alive)
                PostAt(s, post = w.Heart + new Vector2((s.Id % 3 - 1) * 5f, -4f), -Vector2.UnitY, Math.Min(8, s.Alive), layer = 2);
            else if (layer == 0 && s.Alive < s.StartCount * 0.4f && inside.Count(u => Vector2.Distance(u.Pos, s.Center) < 14f) > s.Alive * 1.6f)
                PostAt(s, post = Vector2.Lerp(s.Center, w.Heart, 0.55f), Vector2.Normalize(post - w.Heart + new Vector2(0, -0.01f)), Math.Min(8, s.Alive), layer = 1); // the street behind

            float reach = s.Cavalry ? 60 : s == defReserve ? 70 : layer == 0 ? 22 : 26;
            Unit? foe = null;
            bool up = s.Units.Count(u => u.Active && u.Lift > 2) * 2 > s.Alive;
            foreach (var u in inside)
            {
                if (s.Cavalry && (u.Lift > 1.5f || !w.Inside(u.Pos) || w.Gates.Any(g => Vector2.Distance(u.Pos, g.Pos) < 7f)) || up && u.Lift < 2) continue;
                float d = Vector2.Distance(u.Pos, s == defReserve ? w.Heart : s.Center);
                if (d < reach) { reach = d; foe = u; }
            }
            if (foe != null && (!bows || reach < 9))
            {
                // Never a charge: a company that hunts runs out of its own gate after them.
                var dir = foe.Pos - s.Center;
                HoldAt(s, foe.Pos, dir.LengthSquared() > 1 ? Vector2.Normalize(dir) : s.Front, Math.Min(s.Cavalry ? 5 : 8, s.Alive));
                continue;
            }
            if (sent.Contains(s)) continue;
            HoldAt(s, post, postFront.GetValueOrDefault(s, -Vector2.UnitY), postCols.GetValueOrDefault(s, 8));
        }
        eGuard.Front = -Vector2.UnitY;
        eGuard.Anchor = w.Heart + new Vector2(0, 5f);
    }

    /// Foot who fight hand to hand.
    static bool Garrisons(Squad s) => !s.Units.Any(u => u.Active && u.Ammo > 0) && !CasterCompany(s);
}

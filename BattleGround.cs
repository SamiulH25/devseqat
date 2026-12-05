using Microsoft.Xna.Framework;

namespace Ironfield;

/// A named place on the battlefield worth fighting for (docs/archive/TERRAIN.md T5).
public enum PlaceKind { Crest, Knoll, WoodEdge, Ford, Bridge, Hedge, Village }

/// A place and how good it is to hold, to shoot from and to hide in (0 = no use).
public readonly record struct Place(PlaceKind Kind, Vector2 Pos, float Hold, float Shoot, float Hide);

/// Battle: the ground survey (docs/archive/TERRAIN.md T5). Built once, the first time the AI or a sergeant asks, from the heights,
/// the ground layer, the rivers and the features. The general and the sergeants pick their ground from it.
public partial class Battle
{
    List<Place>? places;
    /// The good places on this field (crests, knolls, wood edges, fords, bridges, hedges, the village).
    public IReadOnlyList<Place> Places => places ??= Survey();

    List<Place> Survey()
    {
        var found = new List<Place>();
        var t = Terrain;
        if (t.IsFlat && t.Features.Count == 0 && t.Rivers.Count == 0) return found;
        float reach = MapRadius * 0.9f;
        var ring = new Vector2[8];
        for (int k = 0; k < 8; k++) ring[k] = new Vector2(MathF.Cos(k * MathF.Tau / 8), MathF.Sin(k * MathF.Tau / 8));
        var rises = new List<Place>();
        var edges = new List<Place>();
        for (float z = -reach; z <= reach; z += 8)
            for (float x = -reach; x <= reach; x += 8)
            {
                var p = new Vector2(x, z);
                if (t.WaterDepth(p) > 0) continue;
                // A rise: higher than the ring 14 m round it (all round: a knoll; most of the way: a crest).
                float h = t.Height(p), sum = 0;
                int lower = 0;
                foreach (var d in ring) { float hr = t.Height(p + d * 14); sum += hr; if (h - hr > 1) lower++; }
                float rise = h - sum / 8;
                if (rise > 1.2f && lower >= 5) rises.Add(new Place(lower == 8 ? PlaceKind.Knoll : PlaceKind.Crest, p, rise, rise, 0));
                // A wood edge: in cover, with open ground close by.
                if (t.CoverAt(p) >= 0.5f)
                {
                    int open = 0;
                    foreach (var d in ring) if (t.CoverAt(p + d * 8) < 0.25f) open++;
                    if (open >= 2) edges.Add(new Place(PlaceKind.WoodEdge, p, 1.5f, 0.5f, 2));
                }
            }
        if (t.Layout == FieldLayout.Ridge) // the ridge's crest always counts, even where its back slope is too gentle to stand out
            for (float x = -60; x <= 60; x += 20)
            {
                var p = new Vector2(x, t.RidgeCrest(x));
                float rise = MathF.Max(1.2f, t.Height(p) - t.Height(p + new Vector2(0, MathF.Sign(-t.RidgeZ) * 14)));
                rises.Add(new Place(PlaceKind.Crest, p, rise, rise, 0));
            }
        found.AddRange(Thin(rises, 22));
        found.AddRange(Thin(edges, 25));
        foreach (var r in t.Rivers)
        {
            foreach (var f in r.Fords) found.Add(new Place(PlaceKind.Ford, f, 1, 0, 0));
            foreach (var (at, _) in r.Bridges) found.Add(new Place(PlaceKind.Bridge, at, 1.5f, 0, 0));
        }
        foreach (var f in t.Features)
            if (f.Kind is FeatureKind.Hedge or FeatureKind.Wall) found.Add(new Place(PlaceKind.Hedge, (f.A + f.B) / 2, 1, 2, 0.5f));
        if (t.Layout == FieldLayout.Village) found.Add(new Place(PlaceKind.Village, t.VillageAt, 2.5f, 1, 1));
        return found;
    }

    /// Keep the best of places closer together than `apart` (best = highest Hold).
    static IEnumerable<Place> Thin(List<Place> list, float apart)
    {
        var kept = new List<Place>();
        foreach (var p in list.OrderByDescending(p => p.Hold))
            if (kept.All(k => Vector2.DistanceSquared(k.Pos, p.Pos) > apart * apart)) kept.Add(p);
        return kept;
    }

    /// The best place within `radius` of `near` by `score` (a near place beats a slightly better far one); null if none scores.
    public Place? BestPlace(Vector2 near, float radius, Func<Place, float> score)
    {
        Place? best = null;
        float bs = 0;
        foreach (var p in Places)
        {
            float d = Vector2.Distance(p.Pos, near);
            if (d > radius) continue;
            float s = score(p) * (1 - 0.5f * d / radius);
            if (s > bs) { bs = s; best = p; }
        }
        return best;
    }

    /// Where a sergeant told to hold or take `point` actually stands: the best place to hold within 25 m, else the point.
    Vector2 SnapToGround(Vector2 point) => BestPlace(point, 25, p => p.Kind is PlaceKind.Crest or PlaceKind.Knoll or PlaceKind.WoodEdge or PlaceKind.Village ? p.Hold : 0)?.Pos ?? point;

    // ---------- the general's eye for ground ----------

    /// Where each side's line began to hold its good ground (null: not holding), when, and how many men it had then.
    readonly Vector2?[] holdAt = new Vector2?[2];
    readonly float[] holdSince = new float[2];
    readonly int[] holdMen = new int[2];
    readonly bool[] holdDone = new bool[2];

    /// How long a side holding good ground waits for the enemy to come before it goes to him: a minute and more,
    /// less for an aggressive realm (`BattleOptions.EnemyAggression`, the enemy's temper).
    float Patience(int team) => Math.Clamp(70 / (team == 1 ? Options.EnemyAggression : 1), 25, 150) * (team == 1 ? Nature.Patience : 1);

    /// Is the line at `front` on better ground than the enemy at `foeFront`: clearly higher, or in a wood or village
    /// while they stand in the open?
    bool GoodGround(Vector2 front, Vector2 foeFront)
    {
        if (Terrain.Height(front) - Terrain.Height(foeFront) > 2.5f) return true;
        bool Covered(Vector2 p) => Terrain.CoverAt(p) >= 0.5f || Terrain.GroundAt(p) == GroundKind.Street;
        return Covered(front) && !Covered(foeFront);
    }

    /// Hold good ground (T5): while the line stands on better ground than the enemy and has not charged, it stays where it is
    /// and lets the enemy come up to it. It gives that up when its patience runs out or it bleeds while waiting.
    /// Returns where the line holds (null: it advances as usual).
    Vector2? HoldsGround(int team, Vector2 front, int foe)
    {
        if (holdDone[team] || charged[team]) return null;
        int men = SquadsOf(team).Sum(s => s.Alive);
        if (holdAt[team] is Vector2 at)
        {
            if (Time - holdSince[team] > Patience(team) || men < holdMen[team] * 0.85f && !charged[foe]) // shot from afar it comes down; charged, it receives them on its ground
            {
                holdDone[team] = true;
                Log(team == 1 ? "The enemy comes down off his ground." : "Your line leaves its ground and advances.");
                return null;
            }
            return at;
        }
        if (Time > 20 || !GoodGround(front, centroid[foe])) return null; // only the ground it starts on
        holdAt[team] = front; holdSince[team] = Time; holdMen[team] = men;
        Log(team == 1 ? "The enemy holds his ground and waits for you." : "Your line holds its ground.");
        return front;
    }

    /// An anchor the general would put in deep water or inside a building moves to clear ground nearby,
    /// so companies route around structures and take crossings instead of walking into walls (T5).
    /// A line's place in the river (`onward` given) is taken on the bank ahead, or the line would stop at the crossing.
    Vector2 DryAnchor(Vector2 anchor, Vector2 onward = default)
    {
        if (Terrain.Rivers.Count > 0 && Terrain.WaterDepth(anchor) >= 0.6f)
        {
            if (onward != default)
                for (float d = 4; d <= 20; d += 2)
                    if (Terrain.WaterDepth(anchor + onward * d) == 0) return anchor + onward * d;
            var crossing = BestPlace(anchor, 200, p => p.Kind is PlaceKind.Ford or PlaceKind.Bridge ? 1 : 0);
            if (crossing is { } cr) anchor = cr.Pos;
        }
        if (Terrain.House(anchor, 1.5f))
            Terrain.PushOut(ref anchor, 2.2f, true);
        return anchor;
    }

    /// How bad an enemy company's ground is for a horse charge: woods, mud, water, or well uphill (0 = good going).
    float HorseGoing(Squad horse, Squad target)
    {
        var g = Terrain.GroundAt(target.Center);
        float bad = g is GroundKind.Wood or GroundKind.DenseWood or GroundKind.Mud or GroundKind.Water ? 1 : 0;
        if (Terrain.Height(target.Center) - Terrain.Height(horse.Center) > 3) bad += 0.5f;
        return bad;
    }

    /// The side the horse goes round, and how far out: the flank with a wood on it (the horse rides round its outside,
    /// out of sight), else the right. Decided once, at the start.
    readonly (int Sign, float Out)?[] horseFlank = new (int, float)?[2];

    (int Sign, float Out) HorseFlank(int team, Vector2 front, Vector2 dir, Vector2 side)
    {
        if (horseFlank[team] is { } f) return f;
        f = (-1, 0);
        var wood = Places.Where(p => p.Kind == PlaceKind.WoodEdge)
            .Select(p => (p, lat: Vector2.Dot(p.Pos - front, side), fwd: Vector2.Dot(p.Pos - front, dir)))
            .Where(w => MathF.Abs(w.lat) is > 30 and < 100 && w.fwd is > -10 and < 60)
            .OrderBy(w => MathF.Abs(w.lat)).FirstOrDefault();
        if (wood.p.Kind == PlaceKind.WoodEdge) f = (MathF.Sign(wood.lat), MathF.Max(0, MathF.Abs(wood.lat) + 18 - 26));
        horseFlank[team] = f;
        return f;
    }

    // ---------- for the player (T6) ----------

    /// A warning for an order sending these companies to `dest`, in a few words (null when the way is fine):
    /// horse into a wood or a bog, a climb, or deep water on the way.
    public string? GroundWarning(IReadOnlyCollection<Squad> squads, Vector2 dest)
    {
        var live = squads.Where(s => s.Alive > 0).ToList();
        if (live.Count == 0) return null;
        var g = Terrain.GroundAt(dest);
        if (live.Any(s => s.Cavalry) && g is GroundKind.Wood or GroundKind.DenseWood) return "HORSE IN THE WOOD: SLOWED, NO CHARGE.";
        if (live.Any(s => s.Cavalry) && g == GroundKind.Mud) return "HORSE IN THE MUD: SLOWED, NO CHARGE.";
        if (g == GroundKind.Water) return "INTO DEEP WATER: NO FORMATION.";
        var at = live.Aggregate(Vector2.Zero, (a, s) => a + s.Center) / live.Count;
        if (live.Any(s => WayBlocked(s.Center, dest, s.Cavalry) && CrossesWater(s.Center, dest)))
            return Terrain.Rivers.Any(r => r.Fords.Length > 0 || r.Bridges.Length > 0) ? "ACROSS DEEP WATER: BY THE FORD." : "ACROSS DEEP WATER: THEY WILL WADE.";
        if (Terrain.Height(dest) - Terrain.Height(at) > 4) return "UPHILL: THEY ARRIVE TIRED.";
        return null;
    }

    bool CrossesWater(Vector2 a, Vector2 b)
    {
        float len = Vector2.Distance(a, b);
        for (float s = 0; s < len; s += 2.5f) if (Terrain.GroundAt(Vector2.Lerp(a, b, s / MathF.Max(len, 0.01f))) == GroundKind.Water) return true;
        return false;
    }

    /// Companies that have planted their stakes this battle (once each).
    readonly HashSet<Squad> staked = new();
    bool enemyStaked;
    /// Stakes planted this tick, for the replay.
    List<int>? stakeRecords;

    /// Can this company plant stakes now? Null if so, else the reason (for the screen).
    public string? CannotStake(Squad s)
    {
        if (s.Alive == 0 || s.Units.Count == 0 || !s.Units[0].Type.Has("stakes")) return "ONLY LONGBOWMEN CARRY STAKES";
        if (staked.Contains(s)) return "THEY HAVE PLANTED THEIR STAKES";
        if (s.Order != Order.Hold) return "THEY MUST BE HOLDING";
        if (EnemySquadNear(s.Center, 30, 1 - s.Team) != null) return "THE ENEMY IS TOO CLOSE";
        return null;
    }

    /// The horse's routes are built round the stakes: forget them when stakes are planted or ridden down.
    void ForgetHorseRoutes()
    {
        stepCost[1] = null; edgeBlock[1] = null;
        flowCache.RemoveAll(f => f.Horse);
    }

    /// Plant a row of sharpened stakes a pace in front of the company's front rank (T6): horse cannot cross it from the front
    /// (their own riders coming from behind ride a run down), men on foot slip between. Returns null on success, else the reason. The AI passes record: false (the sim does it again on playback).
    public string? PlantStakes(Squad s, bool record = true)
    {
        if (CannotStake(s) is string no) return no;
        staked.Add(s);
        if (record && Recording != null) (stakeRecords ??= new()).Add(Squads.IndexOf(s));
        var side = new Vector2(-s.Front.Y, s.Front.X);
        float half = (Math.Min(s.Columns, s.Alive) * s.Spacing) / 2 + 1.5f;
        var mid = s.Anchor + s.Front * 2.2f;
        for (float x = -half; x < half; x += 3.2f) // runs of 2.4 m with gaps a man can slip through
            Terrain.AddFeature(FeatureKind.Stakes, mid + side * x, mid + side * MathF.Min(half, x + 2.4f), s.Front);
        ForgetHorseRoutes(); // the horse's routes must go round them now
        if (s.Team == 0 || !enemyStaked) Log(s.Team == 0 ? $"The {s.Name} plant their stakes." : "The enemy archers plant stakes.");
        if (s.Team == 1) enemyStaked = true;
        return null;
    }
}

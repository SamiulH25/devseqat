using Microsoft.Xna.Framework;

namespace Ironfield;

/// A bolt or stone loosed from a deck engine (the screen flies it).
public readonly record struct SeaShot(float At, Vector2 From, Vector2 To, bool Hit);

/// The engines mounted on a hull (docs/post-demo/NAVAL.md NV2): each stands behind a mantlet at its own place on the deck
/// and looses only while one of her people stands to it. Her company tells off a man to each; you may stand to one yourself,
/// and then it winds twice as fast and shoots the ship you face.
public partial class Battle
{
    public const float MountReload = 10, MountManning = 2f, MantletCover = 0.6f;
    public readonly List<SeaShot> SeaShots = new();

    /// Engine `i` of a hull, in her own measure: one in the bows, the others aft at either side.
    public static Vector2 MountLocal(Vessel v, int i) => i == 0 ? new(v.HalfLength * 0.62f, 0)
        : new(-v.HalfLength * (0.42f + 0.16f * ((i - 1) / 2)), v.HalfBeam * (i % 2 == 1 ? 0.55f : -0.55f));

    public static Vector2 MountSpot(Vessel v, int i) => v.World(MountLocal(v, i));

    /// Where its man stands: a pace behind it, inboard.
    public static Vector2 GunnerSpot(Vessel v, int i)
    {
        var at = MountLocal(v, i);
        return v.World(i == 0 ? at - new Vector2(1.3f, 0) : new(at.X, at.Y - MathF.Sign(at.Y) * 1.3f));
    }

    /// Her man at engine `i`, if one stands to it with no foe on him: you before any other.
    public Unit? Gunner(Vessel v, int i)
    {
        var spot = GunnerSpot(v, i);
        bool Stands(Unit u) => u.Active && !u.Routing && u.Vessel == v && u.Team == v.Team && Vector2.DistanceSquared(u.Pos, spot) < 3.2f;
        if (Stands(Player)) return Player;
        foreach (var u in Units)
            if (Stands(u) && (u.Gun == i || !u.IsPlayer && u.Action == UnitAction.None)) return u;
        return null;
    }

    void Shooting(float dt)
    {
        foreach (var v in Vessels)
        {
            v.Blood = MathF.Max(0, v.Blood - dt);
            if (!v.Afloat || v.Sinking > 0 || v.Struck || v.Def.Engines == 0 || v.Order == SeaOrder.Flee) continue;
            for (int i = 0; i < v.Def.Engines; i++)
            {
                if (Gunner(v, i) is not { } by) continue; // nobody to wind it
                if ((v.MountReady[i] -= dt * (by == Player ? MountManning : MathF.Max(0.2f, v.CrewShare))) > 0) continue;
                var look = new Vector2(MathF.Cos(by.Facing), MathF.Sin(by.Facing));
                Vessel? mark = null;
                float best = float.MaxValue;
                foreach (var o in Vessels)
                {
                    if (o.Team == v.Team || !o.Afloat || o.Struck || o.Sinking > 0) continue;
                    float d = Vector2.Distance(o.Pos, v.Pos);
                    if (d >= MountRange) continue;
                    // you shoot what you face; her own men shoot the nearest
                    float score = by == Player ? MathF.Acos(Math.Clamp(Vector2.Dot(look, Unit1(o.Pos - v.Pos)), -1, 1)) : d;
                    if (score < best) (mark, best) = (o, score);
                }
                if (mark == null) { v.MountReady[i] = 1; continue; }
                v.MountReady[i] = MountReload;
                var from = MountSpot(v, i);
                float far = Vector2.Distance(mark.Pos, v.Pos);
                bool hit = rng.NextSingle() <= 0.8f - far / 200;
                SeaShots.Add(new SeaShot(Time, from, hit ? mark.Clamp(from) : mark.Pos + mark.Forward * (mark.HalfLength + 4), hit));
                if (SeaShots.Count > 64) SeaShots.RemoveAt(0);
                Sound(Cue.EngineRelease, from, priority: by == Player);
                if (!hit) continue;
                Hurt(mark, Rakes(v.Pos, mark) ? 130 : 65, SeaWay.Shoot);
                var aboard = Units.Where(u => u.Active && u.Vessel == mark && !u.IsPlayer).ToList();
                if (aboard.Count > 0 && rng.NextSingle() < 0.5f) FellDead(aboard[rng.Next(aboard.Count)]);
            }
        }
    }

    /// Behind his engine's mantlet most of what is loosed at a gunner sticks in the planks.
    bool Mantled(Unit u) => u.Vessel is { } v && v.Def.Engines > 0
        && (u.Gun >= 0 && u.Gun < v.Def.Engines && Vector2.DistanceSquared(u.Pos, GunnerSpot(v, u.Gun)) < 3.2f
            || u.IsPlayer && Enumerable.Range(0, v.Def.Engines).Any(i => Vector2.DistanceSquared(u.Pos, GunnerSpot(v, i)) < 3.2f));
}

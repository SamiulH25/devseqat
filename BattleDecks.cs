using Microsoft.Xna.Framework;

namespace Ironfield;

/// Battle: men on moving decks (docs/post-demo/NAVAL.md NV0). Vessels sail and carry everything aboard before the grid is
/// built; after Move, a man stays on his hull or a plank, and one thrown over the side is lost.
public partial class Battle
{
    public readonly List<Vessel> Vessels = new();
    public readonly List<Plank> Planks = new();
    public Sea? Sea { get; private set; }
    /// Men lost over the side, and how many of those the swell alone threw (for the self-tests).
    public int Overboard, SweptOver;

    public void SetSea(float state)
    {
        Sea = new Sea(Seed, state);
        Terrain.Deck = DeckHeight;
    }

    /// The spike's fight (tests, bench, shots): pairs of hulls lashed side by side, a mixed 65 on each. `charge`: they go at each other.
    public static Battle SeaSpike(int seed, float state, bool charge, int pairs = 1)
    {
        var b = Empty(seed);
        b.Player.Pos = new(-200, -200);
        b.EnemyCaptain.Pos = new(200, 200);
        b.SetSea(state);
        var mix = new[] { (UnitType.Shieldman, 30), (UnitType.Spearrunner, 20), (UnitType.Bowman, 15) };
        for (int i = 0; i < pairs; i++)
        {
            float y = (i - (pairs - 1) / 2f) * 36;
            Vessel a = b.AddVessel(new(0, y - 8), 0), z = b.AddVessel(new(0, y + 8), 0);
            b.Lash(a, new(0, 5.8f), z, new(0, -5.8f));
            Squad mine = b.AddAboard(a, 0, mix, new(0, 4), 13, Vector2.UnitY), theirs = b.AddAboard(z, 1, mix, new(0, -4), 13, -Vector2.UnitY);
            if (!charge) continue;
            mine.Order = theirs.Order = Order.Charge;
            (mine.Target, theirs.Target) = (theirs, mine);
        }
        return b;
    }

    public Vessel AddVessel(Vector2 pos, float yaw)
    {
        if (Sea == null) SetSea(0);
        var v = new Vessel(pos, yaw);
        v.Ride(Sea!, Time);
        Vessels.Add(v);
        return v;
    }

    /// Put a mixed group aboard under one order, riders on foot. `at` and `front` are in the hull's own coordinates.
    public Squad AddAboard(Vessel v, int team, (UnitType Type, int Count)[] mix, Vector2 at, int cols, Vector2 front)
    {
        var s = AddSquad(team, mix[0].Type, mix[0].Count, v.World(at), cols, Vessel.Rotate(front, v.Yaw));
        int n = mix.Sum(m => m.Count);
        foreach (var (type, count) in mix.Skip(1))
            for (int i = 0; i < count; i++)
            {
                var u = Spawn(type, team, s, s.Anchor);
                u.Place = s.Units.Count;
                u.Face(s.Front);
                u.Heading = u.ViewFacing = u.ViewHeading = u.Facing;
                s.MarchSpeed = MathF.Min(s.MarchSpeed, u.Type.Speed);
                s.Units.Add(u);
            }
        s.StartCount = s.Alive = n;
        s.Cavalry = false;
        for (int i = 0; i < n; i++)
        {
            var u = s.Units[i];
            u.Horse = null;
            u.Pos = u.Slot = v.Clamp(s.Slot(i, n));
            u.Vessel = v;
        }
        return s;
    }

    public Plank Lash(Vessel a, Vector2 localA, Vessel b, Vector2 localB)
    {
        var p = new Plank(a, localA, b, localB);
        Planks.Add(p);
        return p;
    }

    public bool Linked(Vessel a, Vessel b)
    {
        foreach (var p in Planks)
            if (!p.Broken && (p.A == a && p.B == b || p.A == b && p.B == a)) return true;
        return false;
    }

    public Vessel? VesselAt(Vector2 p)
    {
        foreach (var v in Vessels) if (v.Contains(p)) return v;
        return null;
    }

    float? DeckHeight(Vector2 p)
    {
        if (VesselAt(p) is { } v) return v.DeckHeight(p);
        foreach (var plank in Planks)
            if (plank.Holds(p))
            {
                plank.Nearest(p, out float k);
                return MathHelper.Lerp(plank.A.DeckHeight(plank.EndA), plank.B.DeckHeight(plank.EndB), k);
            }
        return Sea?.Height(p, Time);
    }

    /// Sail, ride the swell, and carry what is aboard. Before BuildGrid.
    void SailVessels(float dt)
    {
        foreach (var v in Vessels)
        {
            float turn = v.Turn * dt;
            var to = v.Pos + new Vector2(MathF.Cos(v.Yaw), MathF.Sin(v.Yaw)) * v.Speed * dt;
            if (turn != 0 || to != v.Pos) Carry(v, to, v.Yaw + turn);
            v.Ride(Sea!, Time);
        }
        foreach (var p in Planks)
            if (!p.Broken && Vector2.Distance(p.EndA, p.EndB) > Plank.Longest) p.Broken = true;
        foreach (var u in Units)
            if (u.Active && u.Vessel != null) Heel(u, dt);
    }

    /// Move a hull and everything aboard it: positions turn about her, directions turn with her.
    /// shortcut: units and companies only; arrows in the ground, standards, spell fields, engines and ring places come with NV1.
    internal void Carry(Vessel v, Vector2 to, float yaw)
    {
        var from = v.Pos;
        float turn = yaw - v.Yaw;
        Vector2 P(Vector2 p) => to + Vessel.Rotate(p - from, turn);
        Vector2 D(Vector2 d) => Vessel.Rotate(d, turn);
        foreach (var s in Squads)
        {
            if (!v.Contains(s.Anchor)) continue;
            s.Anchor = P(s.Anchor); s.FramePos = P(s.FramePos); s.LastSeen = P(s.LastSeen); s.ReliefTo = P(s.ReliefTo);
            s.CastAt = P(s.CastAt); s.VolleyAim = P(s.VolleyAim); s.RallyAt = P(s.RallyAt); s.FrontPos = P(s.FrontPos);
            s.Center = P(s.Center);
            s.Front = D(s.Front); s.FrameFront = D(s.FrameFront);
        }
        foreach (var u in Units)
        {
            if (u.Vessel != v) continue;
            var was = u.Pos;
            u.Pos = P(u.Pos); u.Slot = P(u.Slot); u.CastAim = P(u.CastAim); u.DiedFrom = P(u.DiedFrom); u.HitFrom = P(u.HitFrom);
            u.Vel = D(u.Vel); u.Wish = D(u.Wish); u.DodgeDir = D(u.DodgeDir); u.LungeVel = D(u.LungeVel);
            u.Facing += turn; u.Heading += turn; u.ViewFacing += turn; u.ViewHeading += turn;
            u.Motion?.Carried(u.Pos - was, turn); // or the drawing would walk him with the ship
        }
        v.Pos = to; v.Yaw = yaw;
    }

    /// A hard roll takes a man's feet and slides him downhill; drill and rank give sea legs.
    void Heel(Unit u, float dt)
    {
        var v = u.Vessel!;
        var tilt = new Vector2(v.Pitch, v.Roll);
        float over = tilt.Length() - HeelFrom;
        if (over <= 0 || u.Action == UnitAction.Stagger || u.IsPlayer) return;
        float legs = MathF.Max(0.3f, 1 - 0.14f * u.Type.Tier);
        if (rng.NextSingle() >= over * HeelRate * legs * dt) return;
        Stagger(u, 0.7f);
        u.Pos -= Vector2.Normalize(Vessel.Rotate(tilt, v.Yaw)) * HeelSlide;
        if (OnDeck(u)) return;
        if (v.RailHolds(u.Pos)) u.Pos = v.Clamp(u.Pos);
        else { LoseOverboard(u); SweptOver++; }
    }

    public const float HeelFrom = 0.07f, HeelRate = 0.8f, HeelSlide = 0.6f;

    /// Whether he stands on his hull, a plank or another hull (which he then belongs to).
    bool OnDeck(Unit u)
    {
        if (u.Vessel!.Contains(u.Pos)) return true;
        if (VesselAt(u.Pos) is { } other && Linked(u.Vessel, other)) { u.Vessel = other; return true; }
        foreach (var p in Planks)
        {
            if (p.A != u.Vessel && p.B != u.Vessel || !p.Holds(u.Pos)) continue;
            p.Nearest(u.Pos, out float k);
            u.Vessel = k < 0.5f ? p.A : p.B;
            return true;
        }
        return false;
    }

    /// The edge rule, after Move (as EnforceWall): a man staggered through a gate or off a plank is gone; the bulwark and his
    /// own feet hold everyone else.
    void EnforceDecks()
    {
        if (Vessels.Count == 0) return;
        foreach (var u in Units)
        {
            if (!u.Active || u.Vessel == null || OnDeck(u)) continue;
            if (u.Action == UnitAction.Stagger && !u.Vessel.RailHolds(u.Pos)) { LoseOverboard(u); continue; }
            var held = u.Vessel.Clamp(u.Pos);
            foreach (var p in Planks)
            {
                if (p.Broken || p.A != u.Vessel && p.B != u.Vessel) continue;
                var q = p.Nearest(u.Pos, out _);
                if (Vector2.DistanceSquared(q, u.Pos) < Vector2.DistanceSquared(held, u.Pos)) held = q;
            }
            u.Pos = held;
        }
    }

    void LoseOverboard(Unit u)
    {
        Overboard++;
        u.Overboard = u.Dead = true;
        FellFromRanks(u);
        u.DiedAt = Time;
        u.DiedFrom = u.Pos;
        u.Hp = 0;
        u.Action = UnitAction.None;
        u.Vel = u.Wish = Vector2.Zero;
        Log($"A man of {u.Squad?.Name} goes over the side.");
    }

    /// The way to a place on another hull: up to the plank, then across it.
    Vector2 DeckVia(Unit u, Vector2 dest)
    {
        if (u.Vessel == null || u.Vessel.Contains(dest) || VesselAt(dest) is not { } there) return dest;
        foreach (var p in Planks)
        {
            bool ab = p.A == u.Vessel && p.B == there, ba = p.B == u.Vessel && p.A == there;
            if (p.Broken || !ab && !ba) continue;
            Vector2 near = ab ? p.EndA : p.EndB, far = ab ? p.EndB : p.EndA;
            var step = Vector2.Normalize(far - near);
            return p.Holds(u.Pos) || Vector2.DistanceSquared(u.Pos, near) < 2.25f ? far + step * 1.5f : near - step * 0.5f;
        }
        return dest;
    }

    /// Shooting from or at a heeling deck scatters more.
    float DeckSpread(Unit u) => u.Vessel is { } v ? 1 + 6 * new Vector2(v.Pitch, v.Roll).Length() : 1;
}

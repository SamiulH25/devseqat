using Microsoft.Xna.Framework;

namespace Ironfield;

/// The swell (docs/post-demo/NAVAL.md): a function of place and time with no state, so the sim and the water drawn agree and
/// a seed replays exactly. State 0 is flat calm, 1 a rough sea.
public sealed class Sea
{
    public readonly float State;
    /// How much taller the waves stand than the state alone gives.
    public const float Swell = 1.6f;
    readonly (Vector2 K, float Amp, float Omega, float Phase)[] waves;

    public Sea(int seed, float state)
    {
        State = state;
        float wind = (Rng.Mix(seed, 71) & 1023) / 1024f * MathF.Tau;
        waves = new[] { (45f, 0.9f), (23f, 0.45f), (11f, 0.15f) }.Select((w, i) =>
        {
            float a = wind + (i - 1) * 0.5f, k = MathF.Tau / w.Item1;
            return (new Vector2(MathF.Cos(a), MathF.Sin(a)) * k, w.Item2 * state * Swell, MathF.Sqrt(9.81f * k), (Rng.Mix(seed, 72 + i) & 1023) / 163f);
        }).ToArray();
    }

    public float Height(Vector2 p, float time)
    {
        float h = 0;
        foreach (var w in waves) h += w.Amp * MathF.Sin(Vector2.Dot(w.K, p) - w.Omega * time + w.Phase);
        return h;
    }
}

/// A ship's walkable deck: a flat hexagon that sails, turns and rides the swell. Local x is toward the bow, y to starboard.
/// shortcut: one deck level and one hull shape; the castles, stairs and HullDef data come with NV1.
public sealed class Vessel
{
    public Vector2 Pos;
    public float Yaw, Speed, Turn; // m/s ahead, radians a second (her swing)
    /// The way she carries that is not along her keel: she skids in a turn and is shoved by a blow (m/s).
    public Vector2 Slip;
    /// How heavy she is to start, stop, swing and shove, by her size: 1 is a middling ship.
    public float Heft => Math.Clamp(HalfLength * HalfBeam * 4 / 250, 0.4f, 2.2f);
    public float HalfLength = 17, HalfBeam = 6, DeckY = 1.8f; // the spike's plain hull; a HullDef sets them
    /// The list a ram leaves her with, dying away (radians, + to starboard).
    public float Jolt;
    public float Heave, Pitch, Roll; // what the swell does to her now: metres, and rise per metre fore and starboard

    public Vessel(Vector2 pos, float yaw) { Pos = pos; Yaw = yaw; }

    public Vessel(HullDef def, int team, Vector2 pos, float yaw) : this(pos, yaw)
    {
        Def = def;
        (HalfLength, HalfBeam, DeckY) = (def.Length / 2, def.Beam / 2, def.Deck);
        (Team, FirstTeam, Hp, Crew, Pots, Name) = (team, team, def.Hp, def.Crew, def.Pots, def.Name);
        Order = SeaOrder.Hold;
    }

    public int Id, Team, FirstTeam;
    public SeaPost Post;
    public string Name = "";
    public HullDef Def = Hulls.Get("cog");
    /// Her fighting men's company (null for a prize or an empty hull).
    public Squad? Squad;
    /// The fighting men she sailed out with (for the count after).
    public List<Unit> Complement = new();
    public SeaOrder Order = SeaOrder.Hand;
    public Vessel? Target;
    public Vector2 Goal;
    public SeaWay Way;
    /// Whom she last rammed: if hooks follow, she is the boarder.
    public Vessel? Rammed;
    public float Hp, Crew, Oars = 1, Stamina = 1, Fire, Sinking, CutTimer, RamReady, KnockReady, PotReady = 4, Quiet, Blood;
    /// Seconds each deck engine has still to wind (BattleMounts.cs).
    public readonly float[] MountReady = { 6, 8, 10, 12, 14, 16 };
    public int Pots;
    public bool Struck, Sunk, Escaped, Aground;
    /// How she was lost, if she was: the way that did it.
    public SeaWay? LostBy;
    public bool Afloat => !Sunk && !Escaped;
    public Vector2 Forward { get { Trig(); return new Vector2(cos, sin); } }
    public float CrewShare => MathHelper.Clamp(Crew / Def.Crew, 0, 1);

    public static Vector2 Rotate(Vector2 v, float a)
    {
        float c = MathF.Cos(a), s = MathF.Sin(a);
        return new Vector2(v.X * c - v.Y * s, v.X * s + v.Y * c);
    }

    /// Half the gap in each bulwark amidships, where the plank falls and nothing stops a man going over.
    public const float Gate = 1.6f;
    public bool RailHolds(Vector2 world) => MathF.Abs(Local(world).X) > Gate;

    // Asked for many times a man a tick: the turn's cos and sin are kept until she turns again.
    float trigYaw = float.NaN, cos, sin;
    void Trig()
    {
        if (trigYaw == Yaw) return;
        (trigYaw, cos, sin) = (Yaw, MathF.Cos(Yaw), MathF.Sin(Yaw));
    }

    public Vector2 Local(Vector2 world)
    {
        Trig();
        var d = world - Pos;
        return new Vector2(d.X * cos + d.Y * sin, d.Y * cos - d.X * sin);
    }

    public Vector2 World(Vector2 local)
    {
        Trig();
        return Pos + new Vector2(local.X * cos - local.Y * sin, local.X * sin + local.Y * cos);
    }

    /// Half the deck's width at x: full amidships, narrowing to 40% over the last two fifths toward each end.
    float HalfAt(float x) => HalfBeam * (1 - 0.6f * MathHelper.Clamp((MathF.Abs(x) / HalfLength - 0.6f) / 0.4f, 0, 1));

    public bool Contains(Vector2 world)
    {
        float reach = HalfLength + HalfBeam;
        if (Vector2.DistanceSquared(world, Pos) > reach * reach) return false;
        var l = Local(world);
        return MathF.Abs(l.X) <= HalfLength + 0.01f && MathF.Abs(l.Y) <= HalfAt(l.X) + 0.01f;
    }

    /// The nearest place on deck.
    public Vector2 Clamp(Vector2 world)
    {
        var l = Local(world);
        l.X = MathHelper.Clamp(l.X, -HalfLength, HalfLength);
        float w = HalfAt(l.X);
        l.Y = MathHelper.Clamp(l.Y, -w, w);
        return World(l);
    }

    /// A broad stair runs up to each castle over this many metres; the castle itself begins where the model's does.
    public const float Stair = 4.5f, AftEdge = 0.64f, ForeEdge = 0.68f;

    /// How far the deck stands above the waist at `x` along her: the castles and the stairs to them.
    public float Rise(float x)
    {
        float aft = Def.AftCastle <= 0 || Name.Length == 0 ? 0 : Def.AftCastle * Math.Clamp((-AftEdge * HalfLength + Stair - x) / Stair, 0, 1);
        float fore = Def.ForeCastle <= 0 || Name.Length == 0 ? 0 : Def.ForeCastle * Math.Clamp((x - ForeEdge * HalfLength + Stair) / Stair, 0, 1);
        return MathF.Max(aft, fore);
    }

    public float DeckHeight(Vector2 world)
    {
        var l = Local(world);
        return DeckY + Heave + Pitch * l.X + Roll * l.Y + Rise(l.X);
    }

    public const float MaxList = 0.05f, SinkPitch = 0.11f;

    public void Ride(Sea sea, float time)
    {
        float Wave(float x, float y) => sea.Height(World(new Vector2(x, y)), time);
        float bow = Wave(HalfLength * 0.7f, 0), stern = Wave(-HalfLength * 0.7f, 0), port = Wave(0, -HalfBeam), starboard = Wave(0, HalfBeam);
        Heave = (bow + stern + port + starboard) / 4;
        Pitch = (bow - stern) / (HalfLength * 1.4f);
        Roll = (starboard - port) / (HalfBeam * 2) + Jolt * MathF.Cos(time * 2.6f);
        // a holed ship lists to the side that took the water, and goes down by the bow
        if (Name.Length == 0) return; // the spike's plain hulls carry no damage
        Roll += (Id % 2 == 0 ? 1 : -1) * MaxList * Math.Clamp(1 - Hp / (Def.Hp * 0.6f), 0, 1);
        Pitch -= SinkPitch * Math.Clamp(Sinking / Battle.SinkTime * 2, 0, 1);
    }
}

/// A plank or boarding bridge between two hulls, fixed to each in its own coordinates.
public sealed class Plank
{
    public const float Width = 2.7f, Longest = 7;
    public readonly Vessel A, B;
    /// The ship whose hooks or ram caught the other: she boards, the other defends (null: neither is told apart).
    public Vessel? By;
    /// When it was laid (battle time).
    public float At;
    readonly Vector2 onA, onB;
    public bool Broken;

    public Plank(Vessel a, Vector2 localA, Vessel b, Vector2 localB) { A = a; B = b; onA = localA; onB = localB; }

    public Vector2 EndA => A.World(onA);
    public Vector2 EndB => B.World(onB);

    /// The nearest point of the walkway, and how far along it (0 at A, 1 at B).
    public Vector2 Nearest(Vector2 p, out float along)
    {
        Vector2 a = EndA, ab = EndB - a;
        along = MathHelper.Clamp(Vector2.Dot(p - a, ab) / MathF.Max(1e-4f, ab.LengthSquared()), 0, 1);
        var spine = a + ab * along;
        var off = p - spine;
        float d = off.Length();
        return d <= Width / 2 ? p : spine + off * (Width / 2 / d);
    }

    public bool Holds(Vector2 p) => !Broken && Vector2.DistanceSquared(EndA, p) < (Longest + Width) * (Longest + Width)
        && Vector2.DistanceSquared(Nearest(p, out _), p) < 1e-6f;
}

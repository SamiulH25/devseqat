using Microsoft.Xna.Framework;

namespace Ironfield;

/// Battle: men as shapes and weapons as lines in the world (docs/pre-demo/CONTACT_COMBAT.md; the geometry is Contact.cs).
/// Read only: what a blow does with a touch is in the damage path.
public partial class Battle
{
    /// The most capsules one man is made of.
    public const int ShapesAMan = 16;

    /// How tall a man stands beside the common sort: his troop's size and his people's norm (never one man's own build,
    /// which is drawing only).
    internal static float ManScale(UnitType t) => t.Size / (1 + (t.Bulk - 1) * 0.35f) * (t.Look.Face == "man" ? Physique.NormOf(Physique.PeopleOf(t)).Height : 1);

    /// His frame on the ground (stairs, walkways and flight included).
    internal ManFrame FrameOf(Unit u) => new(new Vector3(u.Pos.X, Terrain.Height(u.Pos) + u.Lift + u.Altitude, u.Pos.Y), u.Facing, ManScale(u.Type));

    /// The weapon in his hand now (a shooter at blows has his knife out).
    internal static string WeaponLook(Unit u) => u.Type.SidearmDamage > 0 && !u.IsPlayer ? "knife" : u.Type.Look.Weapon;

    static StrikeSet StrikesOf(Unit u) => Strikes.For(Look.GripOf(WeaponLook(u)), u.Mounted);

    /// How far he steps into a blow: what his troop's reach asks of him beyond his arm and weapon, and never through the man
    /// he is striking at.
    static float StepOf(Unit u, WeaponGeo geo)
    {
        // A rider leans as far out of the saddle as the man below him needs.
        float step = u.Mounted ? 0.7f : Math.Clamp(u.Type.Reach - geo.Tip - 0.2f, 0, 0.75f);
        return u.Target is { Active: true } t ? MathF.Min(step, MathF.Max(0, Vector2.Distance(u.Pos, t.Pos) - 0.9f)) : u.Mounted ? 0.4f : step;
    }

    /// His present swing, ready to sweep.
    internal Swung SwingOf(Unit u)
    {
        var geo = WeaponGeo.Of(WeaponLook(u));
        var frame = FrameOf(u);
        // A rider is raised by his horse and twisted in the saddle toward the man he strikes at (you too: a foe on foot is
        // always beside a horse, never under its nose).
        float facing = u.Mounted && (u.IsPlayer ? u.StoopTo : u.Target) is { Active: true } t ? MathF.Atan2(t.Pos.Y - u.Pos.Y, t.Pos.X - u.Pos.X) : u.Facing;
        frame = new(frame.Origin + Vector3.Up * (RiderLift(u) - DipOf(u) * frame.Scale), facing, frame.Scale);
        return new(frame, StrikesOf(u).Swings[(int)u.Swing], geo, StepOf(u, geo));
    }

    /// How far he leans out of the saddle or stoops to bring his blow down to a foe below him. It lowers the sim's path
    /// and the drawn hand alike.
    internal static float DipOf(Unit u)
    {
        if ((u.IsPlayer ? u.StoopTo : u.Target) is not { Active: true } t) return u.Mounted ? 0.55f : 0;
        if (u.Mounted) return t.Mounted ? 0 : 0.65f;
        return t.Type.Look.Beast && !t.Type.Huge && !t.Mounted ? 0.45f : 0;
    }

    /// You pick no target: the nearest foe ahead of you is the one you stoop to (in the saddle, ahead or beside you: you turn to him).
    internal void PickStoop(Unit u)
    {
        var ahead = new Vector2(MathF.Cos(u.Facing), MathF.Sin(u.Facing));
        float best = 4.5f * 4.5f, side = u.Mounted ? -0.25f : 0;
        u.StoopTo = null;
        foreach (var o in Near(u.Pos, 4.5f, nearStoop))
            if (o.Team != u.Team && o.Active && Vector2.DistanceSquared(o.Pos, u.Pos) is var d && d < best && Vector2.Dot(o.Pos - u.Pos, ahead) > side * MathF.Sqrt(d)) (best, u.StoopTo) = (d, o);
    }
    readonly List<Unit> nearStoop = new();

    /// How far above the ground a rider's own man stands (the saddle, less how he sits in it).
    static float RiderLift(Unit u) => !u.Mounted ? 0 : u.Horse!.Deck > 0 ? u.Horse.Deck - 1.2f : 0.6f;

    static bool Creature(UnitType t) => t.Wild || t.Huge || t.Flying || t.Look.Beast;

    /// Where his weapon hand is and how the weapon lies, by what he is doing, with how far he is stepped in.
    internal static (WeaponPose Pose, float Step) HeldPose(Unit u)
    {
        var set = StrikesOf(u);
        var path = set.Swings[(int)u.Swing];
        float step = StepOf(u, WeaponGeo.Of(WeaponLook(u)));
        float dip = DipOf(u);
        WeaponPose Low(WeaponPose p, float share) => p with { Hand = p.Hand - Vector3.Up * (dip * share) };
        switch (u.Action)
        {
            case UnitAction.Windup:
                float w = u.WindupDuration > 0 ? 1 - Math.Clamp(u.ActionTimer / u.WindupDuration, 0, 1) : 1;
                return (Low(WeaponPose.Lerp(set.Rest, path.Raise, Ease.InOut(w)), w), 0);
            case UnitAction.Active:
                return (Low(path.At(u.SwingProgress), 1), step * u.SwingProgress);
            case UnitAction.Recover:
                // From where the swing stopped (SwingProgress): it sits there a moment, springing back off what turned it,
                // and then comes home. Never on through the man.
                float since = 1 - Math.Clamp(u.ActionTimer / MathF.Max(0.05f, u.Type.Recover), 0, 1);
                float at = u.SwingProgress - (u.Bounced ? 0.25f * Ease.Out(MathF.Min(1, since / 0.25f)) : 0);
                float home = Ease.InOut(Math.Clamp((since - 0.25f) / 0.75f, 0, 1));
                return (Low(WeaponPose.Lerp(path.At(at), set.Rest, home), 1 - home), step * u.SwingProgress * (1 - home));
            case UnitAction.Block:
                return (u.HasShield ? set.Rest : set.Guards[(int)u.GuardDir], 0); // a shield does the guarding: the weapon stays ready
            default:
                return (set.Rest, 0);
        }
    }

    /// The face of a shield, half its width and height in metres.
    internal static (float W, float H) ShieldSize(string look) => look switch
    {
        "buckler" or "rotella" => (0.18f, 0.18f),
        "kite" or "tarn_kite" or "cracked_kite" or "sun_kite" => (0.27f, 0.48f),
        "pavise" or "tower" or "ship_pavise" or "lantern_pavise" => (0.32f, 0.58f),
        _ when look.StartsWith("heater") => (0.27f, 0.34f),
        _ => (0.3f, 0.3f),
    };

    /// Where the shield is held: ready before the left breast, raised towards the side he guards, or knocked aside (a bash,
    /// a broken guard).
    static Vector3 ShieldAt(Unit u) => u.Action == UnitAction.Stagger ? new(-0.50f, 1.0f, 0.10f) : u.Action != UnitAction.Block ? new(-0.28f, 1.02f, 0.30f)
        : u.GuardDir switch
        {
            AttackDir.Overhead => new(-0.08f, 1.72f, 0.34f),
            AttackDir.Right => new(0.16f, 1.30f, 0.40f),
            AttackDir.Left => new(-0.34f, 1.30f, 0.34f),
            _ => new(-0.08f, 1.05f, 0.44f),
        };

    /// How far a blade held on guard reaches to either side of itself.
    const float ParryReach = 0.13f;

    /// His body, shield and weapon as capsules in the world. Returns how many were written (at most ShapesAMan).
    internal int ShapesOf(Unit u, Span<Capsule> into, bool weapon = true, bool guards = true)
    {
        var f = FrameOf(u);
        float s = f.Scale, girth = s * (1 + (u.Type.Bulk - 1) * 0.4f);
        if (!u.Mounted && Creature(u.Type)) return CreatureShapes(u, f, into);
        int n = 0;
        if (u.Mounted)
        {
            n = HorseShapes(u, into);
            f = new(f.Origin + Vector3.Up * RiderLift(u), u.Facing, s);
        }
        var (held, step) = HeldPose(u);
        float lean = u.Action == UnitAction.Stagger ? -0.18f : 0;
        var fwd = new Vector3(0, 0, step * 0.7f);
        Vector3 W(float x, float y, float z) => f.World(new Vector3(x, y, z) + fwd);

        var head = W(0, 1.66f, 0.03f + lean);
        into[n++] = new(head, head, 0.13f * s, HitRegion.Head);
        into[n++] = new(W(0, 0.98f, 0), W(0, 1.42f, lean), 0.19f * girth, HitRegion.Torso);
        bool shield = u.HasShield;
        var hand = held.Hand + new Vector3(0, 0, step * 0.3f); // the arm reaches on past the body's step
        var off = shield ? UnderFire(u) ? new(-0.08f, 1.45f, 0.36f) : ShieldAt(u) : hand + held.Dir * -0.14f; // no shield: the second hand is by the first
        into[n++] = new(W(0.22f, 1.40f, lean), f.World(hand + fwd), 0.06f * girth, HitRegion.Arm);
        into[n++] = new(W(-0.22f, 1.40f, lean), W(off.X, off.Y, off.Z - 0.06f), 0.06f * girth, HitRegion.Arm);
        if (u.Mounted) // astride: the legs hang down the horse's sides
        {
            into[n++] = new(f.World(new Vector3(0.2f, 0.92f, 0)), f.World(new Vector3(0.42f, 0.3f, 0.2f)), 0.095f * girth, HitRegion.Leg);
            into[n++] = new(f.World(new Vector3(-0.2f, 0.92f, 0)), f.World(new Vector3(-0.42f, 0.3f, 0.2f)), 0.095f * girth, HitRegion.Leg);
        }
        else
        {
            into[n++] = new(f.World(new Vector3(0.11f, 0.94f, step * 0.5f)), W(0.14f, 0.08f, 0.14f), 0.095f * girth, HitRegion.Leg);
            into[n++] = new(f.World(new Vector3(-0.11f, 0.94f, 0)), f.World(new Vector3(-0.15f, 0.08f, -0.08f)), 0.095f * girth, HitRegion.Leg);
        }
        if (shield && guards)
        {
            // The face as rows of capsules, narrowing top and bottom.
            var (w, h) = ShieldSize(u.Type.Look.Shield);
            if (u.Squad?.Formation == Formation.ShieldWall && InOrder(u)) (w, h) = (w * 1.15f, h * 1.15f); // locked rims
            int rows = Math.Clamp((int)MathF.Ceiling(h / 0.17f) * 2 - 1, 1, 5);
            for (int i = 0; i < rows; i++)
            {
                float y = rows == 1 ? 0 : MathHelper.Lerp(-h + 0.08f, h - 0.08f, i / (rows - 1f));
                float half = MathF.Max(0, w * MathF.Sqrt(MathF.Max(0, 1 - y / h * (y / h) * 0.6f)) - 0.08f);
                into[n++] = new(f.World(off + new Vector3(-half, y, 0) + fwd), f.World(off + new Vector3(half, y, 0) + fwd), 0.09f * s, HitRegion.Shield);
            }
        }
        if (weapon && guards && n < ShapesAMan && !(shield && u.Action == UnitAction.Block)) // behind a raised shield, his blade is out of it
        {
            var geo = WeaponGeo.Of(WeaponLook(u));
            var grip = f.World(held.Hand + new Vector3(0, 0, step));
            // A guard is not a still line: the blade moves to meet the blow, hilt and all.
            bool parrying = u.Action == UnitAction.Block && !shield;
            var foot = parrying ? grip - f.Dir(held.Dir) * (0.14f * s) : grip;
            into[n++] = new(foot, grip + f.Dir(held.Dir) * (geo.Tip * s), (geo.Radius + (parrying ? ParryReach : 0)) * s, HitRegion.Weapon);
        }
        return n;
    }

    /// Shot at from ahead and not busy: his shield is up over his face and chest (as he is drawn).
    bool UnderFire(Unit u)
    {
        if (u.Action != UnitAction.None || u.Squad is not { } q || Time >= q.FireUntil) return false;
        var from = q.FireFrom - u.Pos;
        return from.LengthSquared() > 1e-4f && Vector2.Dot(Vector2.Normalize(from), new(MathF.Cos(u.Facing), MathF.Sin(u.Facing))) > 0.3f;
    }

    /// A mount along the way it heads: barrel, neck and head, fore and hind legs.
    int HorseShapes(Unit u, Span<Capsule> into)
    {
        float k = u.Horse!.Deck > 0 ? 2.2f : 1;
        var f = new ManFrame(FrameOf(u).Origin, u.Heading, k);
        into[0] = new(f.World(new(0, 1.05f, -0.7f)), f.World(new(0, 1.08f, 0.6f)), 0.36f * k, HitRegion.Horse);
        into[1] = new(f.World(new(0, 1.3f, 0.75f)), f.World(new(0, 1.65f, 1.2f)), 0.18f * k, HitRegion.Horse);
        into[2] = new(f.World(new(0, 0.1f, 0.6f)), f.World(new(0, 0.8f, 0.6f)), 0.2f * k, HitRegion.Horse);
        into[3] = new(f.World(new(0, 0.1f, -0.65f)), f.World(new(0, 0.8f, -0.65f)), 0.2f * k, HitRegion.Horse);
        return 4;
    }

    /// A creature: a body as thick as it is on the ground (lying along it on four or eight legs, upright on two) and a head.
    static int CreatureShapes(Unit u, in ManFrame f, Span<Capsule> into)
    {
        float k = f.Scale, r = MathF.Max(0.3f, BodyRadius(u));
        if (u.Type.Look.Beast)
        {
            into[0] = new(f.Origin + f.Fwd * (-0.7f * k) + Vector3.Up * 0.7f * k, f.Origin + f.Fwd * (0.4f * k) + Vector3.Up * 0.75f * k, MathF.Max(r, 0.35f * k), HitRegion.Torso);
            var snout = f.Origin + f.Fwd * (0.9f * k) + Vector3.Up * 0.85f * k;
            into[1] = new(snout, snout, 0.25f * k, HitRegion.Head);
        }
        else
        {
            into[0] = new(f.World(new(0, 0.3f, 0)), f.World(new(0, 1.4f, 0)), r, HitRegion.Torso);
            var head = f.World(new(0, 1.65f, 0.05f));
            into[1] = new(head, head, 0.18f * k, HitRegion.Head);
        }
        return 2;
    }

    /// The first part of a man a thrown point or a lance touches on its way from `a` to `b`, and how far along it (0..1).
    internal bool Touches(Unit t, Vector3 a, Vector3 b, float radius, out HitRegion region, out float along)
    {
        Span<Capsule> shapes = stackalloc Capsule[ShapesAMan];
        int n = ShapesOf(t, shapes, weapon: false);
        (region, along) = (HitRegion.Torso, float.MaxValue);
        float best = float.MaxValue;
        for (int i = 0; i < n; i++)
        {
            var c = shapes[i];
            float reach = c.R + radius;
            if (Contact.Closest(a, b, c.A, c.B, out float s, out _, out _) >= reach * reach) continue;
            float score = s - (c.Region == HitRegion.Shield ? 0.1f : 0);
            if (score < best) (best, along, region) = (score, s, c.Region);
        }
        return best < float.MaxValue;
    }

    /// How long the weapon takes along its path, by how hard it is to get moving.
    internal static float ContactTimeOf(Unit u)
    {
        var w = Weapons.Of(WeaponLook(u));
        float inertia = Weapons.Shape(w).Inertia;
        float t = inertia > 0 ? 0.24f + 0.12f * MathF.Sqrt(inertia) : w.Grip switch { Grip.Two or Grip.Staff => 0.4f, Grip.Pole or Grip.Lance => 0.38f, _ => 0.28f };
        return Math.Clamp(u.Swing == AttackDir.Thrust ? t - 0.03f : t, 0.25f, 0.45f);
    }

    /// How long a guard stays up past the foe's wind-up: through his whole swing.
    float GuardHold(Unit threat, float usual) => threat.SwingsPaths ? ContactTimeOf(threat) + 0.05f : usual;

    const int ContactReachMen = 16;
    readonly Unit[] contactMen = new Unit[ContactReachMen];

    /// A blow that meets him by contact counts this much of the weapon's damage: blows now spend themselves on shields,
    /// arms and the weight behind them (CC9: set so equal companies lose about the men they used to).
    public const float ContactForce = 1.7f;
    /// Each point of Arms between two men moves a blow's force by this much, up to the cap (tiers stay worth their men).
    const float SkillEdge = 0.004f, SkillEdgeCap = 0.3f;

    /// Creatures carry no shields to spend a blow on, so it counts for less against them than against a man; the huge
    /// ones can be reached by many men at once. A mount is far the biggest thing to hit, so each blow on it counts for little.
    static float ForceOn(Unit a, Unit t, HitRegion part) =>
        (a.Mounted && !t.Mounted ? 1.4f : 1) * // struck down from the saddle, with the horse's weight behind it
        (1 + Math.Clamp((a.Type.Skills.Arms - t.Type.Skills.Arms) * SkillEdge, -SkillEdgeCap, SkillEdgeCap)) * // the better man gives with a blow and finds the opening
        (t.Type.Huge ? 0.85f : Creature(t.Type) ? 1.45f : part == HitRegion.Horse ? 0.5f : ContactForce);

    /// One tick of a swing: whatever the weapon touches first takes the blow, where it was touched. A blow that is not
    /// stopped may carry on into the next man, up to the swing's cap.
    void SweepContact(Unit a, float s0, float s1, float seconds)
    {
        float dmg = StyleBlow(a, (a.IsPlayer ? a.Type.Damage : a.Type.MeleeDamage) * a.Power);
        const int cap = 3; // the weight runs out of a blade before a fourth man
        Span<Capsule> shapes = stackalloc Capsule[ContactReachMen * ShapesAMan];
        Span<int> owners = stackalloc int[ContactReachMen * ShapesAMan];
        while (a.Action == UnitAction.Active && a.HitCount < cap)
        {
            int n = 0, men = 0;
            float reach = a.Type.Reach + 1.2f;
            foreach (var t in Near(a.Pos, reach, nearBrace))
            {
                if (t == a || !t.Active || (t.Team == a.Team && !(a.IsPlayer && Mad)) || a.AlreadyHit(t.Index)) continue;
                if (Vector2.DistanceSquared(t.Pos, a.Pos) > reach * reach || men == ContactReachMen) continue;
                // His blade is in the way only when he holds it as a guard, or swings it to meet yours.
                int k = ShapesOf(t, shapes[n..], weapon: t.Action == UnitAction.Block || Clashes(a, t));
                owners.Slice(n, k).Fill(men);
                contactMen[men++] = t;
                n += k;
            }
            if (!Contact.Sweep(SwingOf(a), s0, s1, seconds, shapes[..n], owners[..n], out var touch)) return;
            var met = contactMen[touch.Owner];
            if (touch.Region == HitRegion.Weapon && met.Action != UnitAction.Block && Clashes(a, met)) { TriggerClash(a, met); return; }
            var swing = SwingOf(a);
            var blow = Weigh(a, met, swing, touch);
            float carried = MathF.Pow(0.6f, a.HitCount); // each man it has gone through takes some of it
            a.RecordHit(met.Index);
            met.Bled = false;
            bool blocked = Hit(a, met, dmg * ForceOn(a, met, touch.Region) * carried * blow.Weight, false, region: touch.Region, impact: blow);
            var outcome = blocked ? BlowOutcome.Stopped : OutcomeOf(blow, met.Bled, !met.Active, HeavyCleaver(a));
            // A glance slides on past him; a blow that went through carries on; anything else stays where it met.
            if (a.Action == UnitAction.Active && (a.HitCount >= cap || outcome is BlowOutcome.Stopped or BlowOutcome.Bite)) EndSwing(a);
        }
    }

    /// Cost probe (`--bench-contact`): sweeps every swing under way against the foes round it, changing nothing.
    internal (int Swings, int Touches) ProbeContact(float dt)
    {
        Span<Capsule> shapes = stackalloc Capsule[ShapesAMan * 12];
        Span<int> owners = stackalloc int[ShapesAMan * 12];
        int swings = 0, touches = 0;
        foreach (var a in Units)
        {
            if (!a.Active || a.Action != UnitAction.Active || a.Mounted || a.Type.Wild) continue;
            swings++;
            int n = 0, men = 0;
            foreach (var t in Near(a.Pos, a.Type.Reach + 1.2f, nearBrace))
            {
                if (t.Team == a.Team || !t.Active || t.Mounted || t.Type.Wild) continue;
                int k = ShapesOf(t, shapes[n..]);
                owners.Slice(n, k).Fill(t.Index);
                n += k;
                if (++men == 12) break;
            }
            float s1 = a.SwingProgress, s0 = MathF.Max(0, s1 - dt / MathF.Max(0.01f, a.ActiveDuration));
            if (Contact.Sweep(SwingOf(a), s0, s1, dt, shapes[..n], owners[..n], out _)) touches++;
        }
        return (swings, touches);
    }
}

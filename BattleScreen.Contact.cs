using Microsoft.Xna.Framework;

namespace Ironfield;

/// IRONFIELD_HITSHAPES=1: the shapes and weapon lines the sim fights with, drawn over the men (docs/pre-demo/CONTACT_COMBAT.md).
partial class BattleScreen
{
    static readonly bool ShowHitShapes = Environment.GetEnvironmentVariable("IRONFIELD_HITSHAPES") == "1";

    // ---------- shots (IRONFIELD_SHOTS_FROM=contact): two men at blows seen from the side ----------

    List<(string Name, Action Stage)>? contactShots;
    int contactShot, contactFrame;

    List<(string, Action)> ContactShots(Battle b)
    {
        var a = b.AddSquad(0, Troops.Get("manor_foot"), 1, new(40, 0), 1, Vector2.UnitY).Units[0];
        var d = b.AddSquad(1, Troops.Get("iron_legionaries"), 1, new(40, 1.8f), 1, -Vector2.UnitY).Units[0];
        var list = new List<(string, Action)>();
        (a.ContactRules, d.ContactRules, a.Target, d.Target) = (true, true, d, a);
        void Pose(Unit u, UnitAction act, AttackDir dir, float s, Vector2 at, float facing)
        {
            (u.Pos, u.Vel, u.Facing, u.ViewFacing, u.Cooldown, u.Hp) = (at, Vector2.Zero, facing, facing, 9, u.Type.MaxHp);
            (u.Action, u.Swing, u.GuardDir, u.SwingProgress, u.ActiveDuration, u.ActionTimer, u.WindupDuration) = (act, dir, dir, s, 0.3f, 0.3f * (1 - s), 0.4f);
        }
        void Add(string name, UnitAction act, AttackDir dir, float s, UnitAction foe = UnitAction.None) => list.Add((name, () =>
        {
            Pose(a, act, dir, s, new(40, 0), MathHelper.PiOver2);
            Pose(d, foe, Dirs.Mirror(dir), 0, new(40, 1.8f), -MathHelper.PiOver2);
            if (act == UnitAction.Windup) a.ActionTimer = 0.4f * (1 - s);
            SetCommand(true); blend = 1; camFocus = new(40, 0.9f); camYaw = 0; camPitch = 0.3f; zoom = 7; shotNoMouse = true; hudHidden = true;
        }));
        foreach (var dir in Enum.GetValues<AttackDir>())
        {
            var n = $"contact-{dir}".ToLowerInvariant();
            Add(n + "-1-raised", UnitAction.Windup, dir, 0.95f);
            Add(n + "-2-mid", UnitAction.Active, dir, 0.55f);
            Add(n + "-3-struck", UnitAction.Active, dir, 0.9f);
            Add(n + "-4-guarded", UnitAction.Active, dir, 0.6f, UnitAction.Block);
        }
        // A rider over a man on foot (CC8).
        var r = b.AddSquad(0, Troops.All.First(t => t.Mount is { Deck: 0, Beast: false } && !t.Wild && t.Ammo == 0), 1, new(80, 0), 1, Vector2.UnitY).Units[0];
        var m = b.AddSquad(1, Troops.Get("iron_legionaries"), 1, new(80, 1.9f), 1, -Vector2.UnitY).Units[0];
        (r.ContactRules, m.ContactRules, r.Target, m.Target) = (true, true, m, r);
        foreach (var dir in new[] { AttackDir.Overhead, AttackDir.Right })
            foreach (var (tag, act, s) in new[] { ("1-raised", UnitAction.Windup, 0.95f), ("2-mid", UnitAction.Active, 0.55f), ("3-struck", UnitAction.Active, 0.9f) })
                list.Add(($"contact-rider-{dir}".ToLowerInvariant() + "-" + tag, () =>
                {
                    Pose(r, act, dir, s, new(80, 0), MathHelper.PiOver2);
                    Pose(m, UnitAction.None, dir, 0, new(80, 1.9f), -MathHelper.PiOver2);
                    (r.Heading, r.Speed) = (MathHelper.PiOver2, 0);
                    if (act == UnitAction.Windup) r.ActionTimer = 0.4f * (1 - s);
                    SetCommand(true); blend = 1; camFocus = new(80, 0.9f); camYaw = 0; camPitch = 0.25f; zoom = 11; shotNoMouse = true; hudHidden = true;
                }));
        return list;
    }

    bool StepContactShots()
    {
        if (pendingShot != null) return true;
        if (contactShot >= contactShots!.Count) return false;
        var (name, stage) = contactShots[contactShot];
        stage();
        if (++contactFrame == 20) pendingShot = name;
        if (contactFrame > 22) { contactShot++; contactFrame = 0; }
        return true;
    }

    void HitShapes()
    {
        if (!ShowHitShapes) return;
        Span<Capsule> shapes = stackalloc Capsule[Battle.ShapesAMan];
        var here = new Vector2(eye.X, eye.Z);
        foreach (var u in battle.Units)
        {
            if (!u.Active || u.Type.Wild || Vector2.DistanceSquared(u.Pos, here) > 30 * 30) continue;
            int n = battle.ShapesOf(u, shapes);
            for (int i = 0; i < n; i++)
            {
                var c = shapes[i];
                var colour = c.Region switch { HitRegion.Weapon => Color.Yellow, HitRegion.Shield => Color.Cyan, HitRegion.Head => Color.Red, _ => Color.White };
                CapsuleLines(c, colour);
            }
        }
    }

    /// Two rings and four sides: enough to read where a shape is and how thick.
    void CapsuleLines(in Capsule c, Color colour)
    {
        var axis = c.B - c.A;
        var d = axis.LengthSquared() > 1e-8f ? Vector3.Normalize(axis) : Vector3.Up;
        var x = Vector3.Normalize(Vector3.Cross(d, MathF.Abs(d.Y) > 0.9f ? Vector3.UnitX : Vector3.Up));
        var y = Vector3.Cross(d, x);
        float r = c.R;
        Vector3 Ring(int i) => (x * MathF.Cos(i * MathHelper.TwoPi / 8) + y * MathF.Sin(i * MathHelper.TwoPi / 8)) * r;
        for (int i = 0; i < 8; i++)
        {
            Line(c.A + Ring(i), c.A + Ring(i + 1), colour);
            Line(c.B + Ring(i), c.B + Ring(i + 1), colour);
            if (i % 2 == 0) Line(c.A + Ring(i), c.B + Ring(i), colour);
        }
        Line(c.A - d * c.R, c.A, colour);
        Line(c.B, c.B + d * c.R, colour);
    }
}

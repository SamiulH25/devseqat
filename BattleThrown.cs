using Microsoft.Xna.Framework;

namespace Ironfield;

/// Thrown gear that does more than wound (weapons.json tags): a fire pot leaves burning ground, a net holds a man where he
/// stands, a harpoon drags him out of his rank.
public sealed partial class Battle
{
    public sealed class Blaze
    {
        public Vector2 Pos;
        public float Until, Next;
        public Unit By = null!;
    }

    public readonly List<Blaze> Blazes = new();
    public const float BlazeRadius = 2.2f, BlazeTime = 5, NetHold = 2.5f, HookPull = 1.5f;
    const float BlazeTick = 0.5f, BlazeHurt = 0.2f, BlazeFear = 2; // hurt a tick, as a share of the thrower's own blow

    internal static bool Throws(Unit u, string tag) => Weapons.Of(u.Type.Look.Weapon).Has(tag);

    /// How far a gonne's ball is felt, and what it takes from the heart of a man right beside where it strikes.
    public const float GunshotReach = 5, GunshotShock = 5;
    readonly List<Unit> nearShot = new();

    /// Where a gonne's ball strikes, the men about it quail: the nearer, the worse.
    void Thunder(Projectile p)
    {
        var at = new Vector2(p.Pos.X, p.Pos.Z);
        foreach (var u in Near(at, GunshotReach, nearShot))
        {
            if (u.Team == p.Shooter.Team || !u.Active) continue;
            float d = Vector2.Distance(u.Pos, at);
            if (d < GunshotReach) u.Morale -= GunshotShock * (1 - d / GunshotReach) * MathF.Max(0, 1 + u.Mods.Shock);
        }
    }

    /// A fire pot breaks where it comes down.
    void Burst(Projectile p)
    {
        if (p.Powder) { Thunder(p); return; }
        if (p.Kind != Grip.Thrown || !Throws(p.Shooter, "burns")) return;
        Sound(Cue.FirePotShatter, new Vector2(p.Pos.X, p.Pos.Z));
        Blazes.Add(new Blaze { Pos = new(p.Pos.X, p.Pos.Z), Until = Time + BlazeTime, Next = Time, By = p.Shooter });
    }

    /// What a thrown thing does to the man it struck, past the wound.
    void Snare(Projectile p, Unit t)
    {
        if (p.Kind != Grip.Thrown || !t.Active || t.Type.Huge) return;
        if (Throws(p.Shooter, "snares"))
        {
            Stagger(t, NetHold);
            t.Speed = 0;
        }
        else if (Throws(p.Shooter, "hooks"))
        {
            var back = p.Shooter.Pos - t.Pos;
            if (back.LengthSquared() > 1e-4f) t.Pos += Vector2.Normalize(back) * HookPull;
            Stagger(t, 0.7f);
        }
    }

    /// Fire burns the foes who stand in it; the throwers' own side know where it is and keep clear.
    void UpdateBlazes()
    {
        for (int i = Blazes.Count - 1; i >= 0; i--)
        {
            var f = Blazes[i];
            if (Time >= f.Until) { Blazes.RemoveAt(i); continue; }
            if (Time < f.Next) continue;
            f.Next = Time + BlazeTick;
            foreach (var u in Near(f.Pos, BlazeRadius, new List<Unit>()).ToArray())
            {
                if (!u.Active || u.Team == f.By.Team || u.Altitude > 1 || Vector2.Distance(u.Pos, f.Pos) > BlazeRadius) continue;
                if (Time - u.BurntAt < BlazeTick) continue;
                u.BurntAt = Time;
                Burned(u);
                u.Morale -= BlazeFear;
                Damage(f.By, u, f.By.Type.Damage * BlazeHurt, 0, ranged: true);
            }
        }
    }
}

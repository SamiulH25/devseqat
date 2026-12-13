using Microsoft.Xna.Framework;

namespace Ironfield;

/// The Eyries' own ways (docs/pre-demo/TROOP_DESIGN.md): their bows put them up for a blade once the arrows are gone
/// (`UnitType.Blade`), their blade riders stay in a fight ("clings"), and their nobles ride through it ("ridethrough1-3").
public sealed partial class Battle
{
    public static readonly (string Trait, string Name, string Line)[] EyrieTraits =
    {
        ("clings", "STAYS ON THEM", "Does not wheel out of a melee: stays and cuts."),
        ("ridethrough1", "RIDE THROUGH", "With the blade out, rides through the front rank instead of stopping in it."),
        ("ridethrough2", "RIDE THROUGH", "With the blade out, rides clean through a company, cutting every man he passes."),
        ("ridethrough3", "STOOP", "Rides clean through a company, cutting as he goes; those he passes lose heart."),
    };

    /// Men a tier III noble passes before the press takes him; a swoop's cut beside a blow; the speed he keeps past each
    /// man; the speed he needs to ride through at all; the morale a stoop costs those round it.
    public const int FrontRank = 2;
    public const float SwoopCut = 0.8f, SwoopKeep = 0.96f, SwoopPace = 4, StoopFear = 4;

    /// A company with two weapons changes together: to the blade when its last arrow is gone, or when it is told to hold
    /// its arrows and charge; back to the bow when it may shoot again and has arrows left.
    void ChangeWeapons(Squad s)
    {
        bool two = false, spent = true;
        foreach (var u in s.Units)
        {
            if (!u.Active || u.IsPlayer || u.Type.Blade == null && u.Type.Bowed == null) continue;
            two = true;
            if (u.Ammo > 0) spent = false;
        }
        if (!two) return;
        bool blades = spent || !s.FireAtWill && s.Order == Order.Charge;
        foreach (var u in s.Units)
        {
            if (u.IsPlayer || u.Action != UnitAction.None) continue; // he finishes what he is at first
            // Gunners draw individually. Resolve their last shot before changing the shooter's damage type.
            bool powder = Weapons.Of((u.Type.Bowed ?? u.Type).Look.Weapon).Has("powder");
            bool swap = blades || powder && u.Ammo == 0;
            if (swap && u.Type.Blade is { } blade)
            {
                if (powder && Arrows.Any(p => p.Shooter == u && p.Stuck < 0)) continue;
                u.Type = blade; u.Pull = 0; u.ShotAt = null;
                if (powder)
                {
                    u.Mods = blade.Mods + s.Mods;
                    if (u.Ammo == 0) u.Cooldown = 0;
                }
            }
            else if (!swap && u.Type.Bowed is { } bow)
            {
                u.Type = bow;
                if (powder) u.Mods = bow.Mods + s.Mods;
            }
        }
    }

    /// How many men he can ride past in one go: none with a bow in his hand.
    static int RideDepth(Unit u) => u.Type.Ammo > 0 ? 0 : u.Type.Has("ridethrough2") || u.Type.Has("ridethrough3") ? int.MaxValue : u.Type.Has("ridethrough1") ? FrontRank : 0;

    /// A man with a long point set against horse: only he stops a rider who rides through.
    bool SetSpear(Unit f) => f.Type.VsMounted > 1.05f && Braced(f);

    /// Whether this rider goes past this man: still at speed, and the man is no troll and no set spear facing him.
    /// `n` points from the rider to the man.
    bool RidesPast(Unit r, Unit f, Vector2 n)
    {
        int depth = RideDepth(r);
        if (depth == 0 || r.Speed < SwoopPace || f.Type.Huge || SetSpear(f) && Vector2.Dot(-n, f.Dir) > 0.4f) return false;
        return r.Passed < depth || Time - r.PassedAt > 2; // a new run starts the count again
    }

    /// He cuts the man as he goes by and shoulders him aside, losing little of his way.
    void Swoop(Unit r, Unit f, Vector2 n)
    {
        if (f.ImpactCd > 0) return;
        if (Time - r.PassedAt > 2) r.Passed = 0;
        r.Passed++;
        r.PassedAt = Time;
        f.ImpactCd = 0.8f;
        r.Contact = true;
        r.Speed *= SwoopKeep;
        Sound(Cue.Impact, f.Pos);
        float real = Damage(r, f, r.Type.Damage * SwoopCut, 5);
        if (f.Active)
        {
            var aside = new Vector2(-r.HeadingDir.Y, r.HeadingDir.X);
            f.Pos += aside * (Vector2.Dot(aside, n) < 0 ? -0.5f : 0.5f);
            Stagger(f, 0.5f);
        }
        if (r.IsPlayer) PlayerHit = ($"SWOOP {real:0}", Time);
        if (!r.Type.Has("ridethrough3")) return;
        foreach (var u in Near(f.Pos, 5, nearBrace))
            if (u.Active && u.Team == f.Team && Vector2.DistanceSquared(u.Pos, f.Pos) < 25) u.Morale -= StoopFear;
    }
}

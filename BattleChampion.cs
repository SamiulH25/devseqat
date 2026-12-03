using Microsoft.Xna.Framework;

namespace Ironfield;

/// Battle: an enemy champion's aura (docs/archive/KNIGHT_ORDERS.md 6.1, K6): an order knight leading their army, or met in a
/// duel, with a pool like yours, a blade lit when in reach of a foe and aura armour from tier 3.
public partial class Battle
{
    public float FoeAura;
    public int FoeTier => Options.EnemyAura;
    float foeFought = -9;

    void SetupChampion() => FoeAura = FoeTier > 0 ? AuraMax : 0;

    /// His blade burns while a foe is in reach and he has aura for it (tier 2+).
    bool FoeBladeLit => FoeTier >= 2 && FoeAura >= AuraLow && EnemyCaptain is { Active: true, EnemyDist: < 4 };
    bool FoeBlade(Unit a, bool ranged) => !ranged && FoeTier >= 2 && a == EnemyCaptain && FoeBladeLit;

    void UpdateChampion(float dt)
    {
        EnemyPresence(dt);
        if (FoeTier <= 0 || !EnemyCaptain.Active) return;
        bool fighting = Time - foeFought < 4;
        if (FoeBladeLit) FoeAura = MathF.Max(0, FoeAura - BladeDrain * dt);
        else FoeAura = MathF.Min(AuraMax, FoeAura + (fighting ? (FoeTier >= 4 ? 1.5f : 0.5f) : 2f) * dt);
    }

    /// His aura armour (tier 3+, not spent) takes a share of a blow, as yours does.
    float FoeSoak(Unit a, Unit t, float real, bool ranged)
    {
        if (a == EnemyCaptain || t == EnemyCaptain) foeFought = Time;
        if (t != EnemyCaptain || FoeTier < 3 || FoeAura < AuraLow) return real;
        float soaked = real * (ranged ? ArrowSoak : ArmourSoak);
        FoeAura = MathF.Max(0, FoeAura - soaked * SoakCost);
        return real - soaked;
    }

}

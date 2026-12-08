using Microsoft.Xna.Framework;

namespace Ironfield;

/// Battle: the captain's two paths (docs/pre-demo/PATHS.md). **Blade** gifts change their own aura and blows; **Banner**
/// gifts change the companies near them and their circle. An enemy leader walks the same paths.
public sealed partial class Battle
{
    public const float LeadReach = 10, HearthReach = 25, HearthDraw = 0.5f;

    /// Corruption raised in this battle by the Black Flame's blade (docs/archive/KNIGHT_ORDERS.md 7).
    public float CorruptionRaised;
    bool lastBreathSpent;

    /// Has the captain taken this gift?
    public bool Has(string gift) => Options.Gifts.Contains(gift);
    public int BannerTier => Options.BannerTier;

    float RegenScale => Has("second_wind") ? 1.5f : 1;
    float BladeBurn => BladeDrain * (Has("long_burn") ? 0.65f : 1);
    /// How much harder the lit blade of this man strikes.
    float BladeBite(Unit a) => !a.IsPlayer ? BladeDamage : BladeDamage + (Has("keen_aura") ? 0.15f : 0) + (Options.BlackFlame ? 0.2f : 0);
    float SoakShare(bool ranged) => ranged ? ArrowSoak + (Has("arrow_ward") ? 0.25f : 0) : ArmourSoak + (Has("thick_aura") ? 0.12f : 0);
    float GiftEdge => Has("hard_edge") ? 1.1f : 1;

    float InspireReach => LeadReach + (Has("wide_banner") ? 8 : 0) + (BannerTier >= 3 ? 3 : 0);

    /// The captain fells a man: a Reaver drinks from it.
    void Reaped(Unit? killer)
    {
        if (killer is { IsPlayer: true } && AuraTier > 0 && Has("reaver")) Aura = MathF.Min(AuraMax, Aura + 6);
    }

    /// Last Breath: once a battle a mortal blow leaves the captain standing.
    bool LastBreath(Unit t)
    {
        if (!t.IsPlayer || lastBreathSpent || !Has("last_breath")) return false;
        lastBreathSpent = true;
        t.Hp = 25;
        PlayerHit = ("LAST BREATH", Time);
        return true;
    }

    /// Storm of Steel: the lit blade's blow carries into the next man.
    void StormBlade(Unit p)
    {
        if (!Has("storm_blade")) return;
        var next = Near(p.Pos + p.Dir * p.Type.Reach, 2.2f, nearKill)
            .Where(t => t.Active && t.Team != p.Team).OrderBy(t => Vector2.DistanceSquared(t.Pos, p.Pos)).ThenBy(t => t.Index).Skip(1).FirstOrDefault();
        if (next != null) Damage(p, next, p.Type.Damage * 0.6f, 3, 0.3f);
    }

    static AbilityDef Presence_(string effect) => new() { Id = effect, Name = effect, Icon = "star", Kind = "buff", Effect = effect, Duration = 1.5f, Radius = LeadReach, Tradition = "arms" };
    static readonly (string Gift, AbilityDef Def)[] BannerAuras =
    {
        ("marching_drum", Presence_("drum")), ("steady_voice", Presence_("steady_voice")), ("shield_line", Presence_("shield_line")),
        ("spear_line", Presence_("spear_line")), ("tireless", Presence_("banner_tireless")), ("iron_banner", Presence_("iron_banner")),
    };

    /// What a leader's presence lays on one of their companies, by the gifts they hold.
    void LayBanner(Squad s, IReadOnlySet<string> gifts)
    {
        AddTimed(s, Inspired, 1);
        foreach (var (g, def) in BannerAuras) if (gifts.Contains(g)) AddTimed(s, def, 1);
    }

    float enemyBannerTick;
    /// An enemy leader with a banner steadies the companies round them.
    void EnemyPresence(float dt)
    {
        enemyBannerTick += dt;
        if (enemyBannerTick < 0.5f) return;
        enemyBannerTick = 0;
        var c = EnemyCaptain;
        if (Options.EnemyBanner <= 0 || !c.Active) return;
        var gifts = Gifts.Usual(Gifts.Banner, Options.EnemyBanner).ToHashSet();
        foreach (var s in Squads)
            if (s.Team == c.Team && s.Alive > 0 && Vector2.Distance(s.Center, c.Pos) < LeadReach + s.Radius) LayBanner(s, gifts);
    }

    /// Rally Cry: men running near the captain turn back, once each.
    void RallyCry(Unit p)
    {
        if (!Has("rally_cry")) return;
        foreach (var u in Units)
            if (u.Active && u.Team == p.Team && u.Routing && u.Routs <= 1 && Vector2.DistanceSquared(u.Pos, p.Pos) < InspireReach * InspireReach)
            { u.Routing = false; u.Morale = MathF.Max(u.Morale, RallyAt + 10); }
    }

    /// A company of the captain's circle close enough to a Hearth captain to feel it.
    bool Hearthside(Squad? s) => s != null && s.Team == 0 && Has("hearth") && Player.Active
        && Vector2.Distance(s.Center, Player.Pos) < HearthReach + s.Radius;
}

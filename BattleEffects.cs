using Microsoft.Xna.Framework;

namespace Ironfield;

/// Battle: effects (docs/archive/COMPANIONS_MAGIC.md Part A). A man's totals (`Unit.Mods`) are his troop's passives
/// (`UnitType.Mods`, fixed at load) plus his company's (`Squad.Mods`: auras of his side's bearers), rebuilt every 0.5 s,
/// a quarter of the companies each tick-group so the cost stays per company, not per man.
public partial class Battle
{
    /// The passive traits a tier V-VII troop gets from its archetype when troops.json names none (D3): the first is its
    /// main trait, the second comes at tier VI.
    public static string[] PassivesFor(UnitType t)
    {
        var w = Weapons.Of(t.Look.Weapon);
        if (t.Mount != null) return w.MountedPassives ?? new[] { "swift", "fearsome" };
        if (w.Passives is { } own && !(w.PassivesUnshielded && t.HasShield))
            return w.Has("takes_pavise") && t.Look.Shield is "pavise" or "ship_pavise" ? new[] { "pavise", "steady_aim" } : own;
        return t.HasShield ? new[] { "locked_shields", "unshakeable" } : new[] { "tireless", "sure_footed" };
    }

    /// A culture's signature (D4): a third passive for its tier VII troops, where it fits the troop (a testudo needs
    /// shields, ghost riders a bow on horseback). Null: none for this troop.
    public static string? SignatureOf(UnitType t)
    {
        bool melee = t.Ammo == 0, foot = t.Mount == null;
        return t.Culture switch
        {
            "northern" when melee => "battle_fury",
            "azure" when foot && t.HasShield => "testudo",
            "crimson" when melee => "headsmen",
            "southern" when melee && foot => "whirlwind",
            "steppe" when !foot && !melee => "ghost_riders",
            "league" => "paid_in_full",
            "order" => "zeal",
            _ => null,
        };
    }

    /// A troop's passives: its archetype's two, and its culture's signature at tier VI.
    public static string[] PassivesWithSignature(UnitType t) =>
        t.Tier >= Troops.MaxTier && SignatureOf(t) is string sig ? PassivesFor(t).Append(sig).ToArray() : PassivesFor(t);

    /// How strongly a troop of this tier has its i-th passive: tier IV its first at 0.7; V the first in full and the
    /// second at 0.7; VI all three (the third is its culture's signature) in full. Never falls as the tier rises (D0).
    public static float PassiveWeight(int tier, int i) => tier switch
    {
        4 => i == 0 ? 0.7f : 0,
        5 => i == 0 ? 1 : i == 1 ? 0.7f : 0,
        >= 6 => i <= 2 ? 1 : 0,
        _ => 0,
    };

    /// The strength of a troop's i-th passive: by its tier and place, or in full for one marked whole.
    public static float PassiveWeight(UnitType t, int i) => Effects.Get(t.Passives[i]).Whole ? 1 : PassiveWeight(t.Tier, i);

    /// A troop's fixed totals from its passives (auras are left to the company pass).
    public static Mods TroopMods(UnitType t)
    {
        var m = new Mods();
        if (t.Has("ironclad")) m.ArrowArmour += 4;
        if (t.Has("holdfast")) { m.Shock -= 0.35f; m.Brace += 0.25f; }
        for (int i = 0; i < t.Passives.Length; i++)
        {
            var e = Effects.Get(t.Passives[i]);
            float k = PassiveWeight(t, i);
            if (k > 0 && e.Radius <= 0) m.Add(e, k);
        }
        return m;
    }

    readonly List<Unit> auraBearers = new();
    readonly HashSet<string> onceAuras = new();
    /// Some man on the field bears an aura (set at Spawn). Without one, a man's totals are his troop's and nothing is rebuilt.
    bool anyAura;

    /// Every 0.5 s per company (staggered): its totals rebuilt (RefreshMods). Skipped while nothing on the field can change them.
    void UpdateEffects()
    {
        if (!anyAura) return;
        auraBearers.Clear();
        foreach (var u in Units)
            if (u.Active && u.Type.HasAura) auraBearers.Add(u);
        for (int i = 0; i < Squads.Count; i++)
            if ((tick + i) % 30 == 0) RefreshMods(Squads[i]);
    }

    /// A company's totals now: auras of its side's bearers in reach, its timed effects, the fields over it and its standing
    /// effects (campaign buffs, its hero's calling); then each man's (his troop's passives plus these).
    void RefreshMods(Squad s)
    {
        s.Mods = AurasOn(s) + TimedOn(s) + FieldsOn(s) + s.Standing;
        foreach (var u in s.Units) u.Mods = u.Type.Mods + s.Mods;
    }

    /// Standing effects on a company for the whole battle (BattleOptions.Standing for your side, a hero's calling aura).
    void StandEffect(Squad s, string id, float k = 1)
    {
        if (!Effects.Has(id)) return;
        s.Standing.Add(Effects.Get(id), k);
        s.StandingIds.Add(id);
    }

    /// The auras on a company: each bearer of its side whose aura reaches the company's centre (its radius plus the company's).
    Mods AurasOn(Squad s)
    {
        var m = new Mods();
        onceAuras.Clear();
        foreach (var b in auraBearers)
        {
            for (int i = 0; i < b.Type.Passives.Length; i++)
            {
                var e = Effects.Get(b.Type.Passives[i]);
                float k = PassiveWeight(b.Type, i);
                if (e.Radius > 0 && k > 0 && (b.Team != s.Team) == e.Foes && Vector2.DistanceSquared(b.Pos, s.Center) < (e.Radius + s.Radius) * (e.Radius + s.Radius)
                    && (!e.Once || onceAuras.Add(e.Id))) m.Add(e, k);
            }
        }
        return m;
    }
}

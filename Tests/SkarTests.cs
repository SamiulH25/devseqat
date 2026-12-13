using Microsoft.Xna.Framework;

namespace Ironfield;

/// Self-tests of Skar's own ways (docs/pre-demo/TROOP_DESIGN.md; BattleSkar.cs).
public static partial class SelfTest
{
    /// Thick hides turn arrows but not blades, boar and bear riders carry their rules, no Skar town lacks hired bows,
    /// and a Holtman's net holds a rider where he is.
    static void SkarWays()
    {
        var hide = Troops.Get("berserkers");
        var bare = hide.Clone();
        bare.Traits = Array.Empty<string>();
        float Lost(UnitType target, bool ranged)
        {
            var (b, a, _) = StyleScene("brevon_fyrd");
            var t = b.AddSquad(1, target, 1, new(0, 1.3f), 1, Vector2.UnitY).Units[0];
            b.Update(0);
            t.Pos = new(0, 1.3f); t.Face(Vector2.UnitY); // his back to the blow: no block
            float hp = t.Hp;
            b.Hit(a, t, 40, ranged);
            return hp - t.Hp;
        }
        float arrow = Lost(hide, true), open = Lost(bare, true);
        Check(arrow < open * 0.8f, $"a thick hide turns part of an arrow ({arrow:0.0} against {open:0.0})");
        Check(MathF.Abs(Lost(hide, false) - Lost(bare, false)) < 0.01f, "but not a blade");

        foreach (var id in new[] { "storm_squires", "reaver_horsemen", "valkyrie_lancers" })
            Check(Troops.Get(id) is { Mount: not null } r && r.Has("goring") && r.Has("fear"), $"{id}: a rider of boar or bear gores and frightens");

        var field = Battle.Empty(71);
        var holt = field.AddSquad(0, Troops.Get("holt_bowmen"), 4, Vector2.Zero, 4, Vector2.UnitY);
        var rider = field.AddSquad(1, Troops.Get("brevon_lancers"), 1, new(0, 7), 1, -Vector2.UnitY).Units[0];
        bool netted = false;
        for (int i = 0; i < 60 && !netted; i++) { field.Update(1 / 60f); netted = field.Webbed(rider); }
        Check(netted && holt.Units.Count > 0, "a Holtman nets a rider who comes close");

        var c = Campaign.New(83);
        var towns = c.S.Settlements.Where(t => t.Kind == SettlementKind.Town && Factions.PeopleOf(t.Culture) == "northern").ToList();
        foreach (var t in towns)
        {
            c.RefreshMercenaries(t);
            Check(t.Mercenaries.Any(m => Rules.RoleOf(m) == "archers"), $"{t.Name} has crossbows for hire");
        }
        Console.WriteLine($"skar: arrow {arrow:0.0} against {open:0.0}, {towns.Count} towns with hired bows");
    }
}

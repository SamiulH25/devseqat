namespace Ironfield;

internal static partial class Lab
{
    // Round down to whole troops at the same budget. Keep the larger company at 32 or fewer.
    internal static (int A, int B) Counts(string basis, UnitType a, UnitType b)
    {
        if (basis == "numbers") return (16, 16);
        float Price(UnitType t) => basis == "cost" ? t.Cost : Rules.Wage(t);
        float x = Price(a), y = Price(b);
        if (x <= 0 || y <= 0) return (0, 0);
        float budget = 32 * Math.Min(x, y);
        return ((int)(budget / x), (int)(budget / y));
    }

    internal static IEnumerable<Match> SelectMatches(Plan plan)
    {
        int skipped = 0, emitted = 0;
        foreach (var m in Matrix(plan))
        {
            if (plan.Matrix != "troops" && skipped++ < plan.Offset) continue;
            yield return m;
            if (++emitted == plan.Limit) break;
        }
        if (emitted == 0) throw new ArgumentException("No eligible matchups. Check filters, budget and offset.");
    }

    static IEnumerable<Match> Matrix(Plan plan)
    {
        Match? Pair(string key, string a, string b, string role = "")
        {
            var (na, nb) = Counts(plan.Basis, Troops.Get(a), Troops.Get(b));
            if (na == 0 || nb == 0) return null;
            Company Line(string id, int n, int side) => new(id, n, role == "" ? Armies.RoleOf(new Company(id, n)) : role, side);
            return new($"{plan.Matrix}-{plan.Basis}-{key}", Line(a, na, 1), Line(b, nb, 2));
        }
        if (plan.Matrix == "core")
        {
            foreach (var m in Matches()) yield return m;
        }
        else if (plan.Matrix == "terrain")
        {
            foreach (var layout in Enum.GetValues<FieldLayout>())
                yield return new($"terrain-{layout}", new(Armies.LineTroop("horse", 3), 12, "horse", 1),
                    new(Armies.LineTroop("spears", 3), 16, "spears", 2), Scenario: $"terrain-{layout}");
        }
        else if (plan.Matrix == "siege")
        {
            foreach (string scenario in new[] { "siege-ladders", "siege-gate", "siege-breach", "siege-starved" })
                yield return new(scenario, new(Armies.LineTroop("infantry", 3), 32, "infantry", 1),
                    new(Armies.LineTroop("infantry", 3), 16, "infantry", 2), Scenario: scenario);
        }
        else if (plan.Matrix == "magic")
        {
            foreach (var t in Troops.All.Where(t => t.Class == UnitClass.Caster).OrderBy(t => t.Id, StringComparer.Ordinal))
                yield return new($"magic-{t.Id}", new(t.Id, 2, "casters", 1),
                    new(Armies.LineTroop("infantry", 3), 18, "infantry", 2), Scenario: "magic");
        }
        else if (plan.Matrix == "creatures")
        {
            foreach (var t in Troops.All.Where(t => t.Wild && t.Class != UnitClass.Captain).OrderBy(t => t.Id, StringComparer.Ordinal))
                yield return new($"creatures-{t.Id}", new(t.Id, t.Huge ? 1 : 8, Armies.RoleOf(new Company(t.Id, 1)), 1),
                    new(Armies.LineTroop("infantry", 3), 16, "infantry", 2), Scenario: "creatures");
        }
        else if (plan.Matrix == "troops")
        {
            var roster = Troops.All.Where(t => t.Class != UnitClass.Captain).OrderBy(t => t.Id, StringComparer.Ordinal).ToArray();
            // Skip whole triangular rows when all pairs qualify. Budgeted pages must still
            // count eligible pairs, but need no matchup strings, companies or role lookups until then.
            int focus = plan.Troop == "" ? -1 : Array.FindIndex(roster, t => t.Id == plan.Troop);
            if (plan.Troop != "" && focus < 0) yield break;
            int skip = plan.Offset;
            for (int i = 0; i < roster.Length && (focus < 0 || i <= focus); i++)
            {
                int start = focus > i ? focus : i;
                int end = focus > i ? focus + 1 : roster.Length;
                if (plan.Basis == "numbers")
                {
                    int advance = Math.Min(skip, end - start);
                    start += advance;
                    skip -= advance;
                }
                for (int j = start; j < end; j++)
                {
                    if (skip > 0)
                    {
                        var (na, nb) = Counts(plan.Basis, roster[i], roster[j]);
                        if (na > 0 && nb > 0) skip--;
                        continue;
                    }
                    if (Pair($"{i}-{j}", roster[i].Id, roster[j].Id) is { } m) yield return m;
                }
            }
        }
        else if (plan.Matrix == "tiers")
        {
            for (int i = 1; i <= Troops.MaxTier; i++)
                for (int j = i; j <= Troops.MaxTier; j++)
                    if (Pair($"{i}-{j}", Armies.LineTroop("infantry", i), Armies.LineTroop("infantry", j), "infantry") is { } m)
                        yield return m;
        }
        else
        {
            var realms = Factions.All;
            bool Included(FactionDef f) => f.Name.Contains(plan.Realm, StringComparison.OrdinalIgnoreCase) ||
                f.Culture.Equals(plan.Realm, StringComparison.OrdinalIgnoreCase);
            for (int i = 0; i < realms.Count; i++)
                for (int j = i + 1; j < realms.Count; j++)
                {
                    if (plan.Realm != "" && !Included(realms[i]) && !Included(realms[j])) continue;
                    foreach (string role in realms[i].Lines.Keys.Intersect(realms[j].Lines.Keys).Order(StringComparer.Ordinal))
                        for (int tier = 1; tier <= Troops.MaxTier; tier++)
                            if (Pair($"{i}-{j}-{role}-{tier}", Factions.Line(i, role, tier), Factions.Line(j, role, tier), role) is { } m)
                                yield return m with { RealmA = realms[i].Name, RealmB = realms[j].Name };
                }
        }
    }

    static int ListMatches(Plan plan)
    {
        if (plan.Mode is "campaign" or "progression") throw new ArgumentException(Usage);
        int count = 0, rows = 0;
        foreach (var m in SelectMatches(plan))
        {
            if (rows++ < 10) Console.WriteLine($"{m.Name}: {m.A.Count} {m.A.Troop}" +
                (m.Scenario == "magic" ? " + 16 infantry" : "") + $" vs {m.B.Count} {m.B.Troop}");
            count += m.Sides;
        }
        Console.WriteLine($"{rows} cases, {(long)count * plan.Pairs} maximum live samples before cache reuse");
        return 0;
    }
}

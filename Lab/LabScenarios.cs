namespace Ironfield;

internal static partial class Lab
{
    // The same company list drives the live army and the campaign party. Casters need a line to support.
    static Company[] Companies(Company main, string scenario) => scenario == "magic" && main.Id == 1
        ? [main, new(Armies.LineTroop("infantry", 3), 16, "infantry", 3)] : [main];

    static TerrainParams Ground(string scenario, int sideA)
    {
        if (!scenario.StartsWith("terrain-", StringComparison.Ordinal)) return TerrainParams.Meadow with { Layouts = null };
        var layout = Enum.Parse<FieldLayout>(scenario[8..]);
        var ground = layout switch
        {
            FieldLayout.Fen => TerrainParams.Marsh,
            FieldLayout.WoodedFlank or FieldLayout.ForestClearing => TerrainParams.Forest,
            FieldLayout.Village or FieldLayout.Hedgerows => TerrainParams.Farmland,
            FieldLayout.Ridge or FieldLayout.TwoHills or FieldLayout.Pass => TerrainParams.Hills,
            _ => TerrainParams.Meadow
        };
        return ground with { Layouts = [layout], River = layout == FieldLayout.RiverLine, Favour = 1 - sideA,
            Road = layout is FieldLayout.RiverLine or FieldLayout.Pass or FieldLayout.Village };
    }

    static Settlement FortressTown(string scenario) => new()
    {
        Kind = SettlementKind.Town, Supplies = scenario == "siege-starved" ? 3 : 30,
        Battered = scenario == "siege-breach" ? 1 : 0
    };

    static BattleOptions Options(string scenario, int sideA, Terrain? cachedTerrain = null)
    {
        var options = new BattleOptions { AutoPlayer = true, PlayerWounded = true, Ground = Ground(scenario, sideA), CachedTerrain = cachedTerrain };
        if (scenario.StartsWith("siege-", StringComparison.Ordinal))
        {
            var town = FortressTown(scenario);
            options.Siege = true;
            options.WallsLevel = 0;
            options.Ladders = scenario == "siege-gate" ? 0 : 2;
            options.Breaches = (int)town.Battered;
            options.GateHp = 1800;
            options.WallHp = 900 * (1 - 0.7f * town.Battered);
            options.SiegeSupplies = (int)town.Supplies;
            options.CachedTerrain = null;
        }
        return options;
    }

    // One observation per seed, not per orientation. Union bound over planned looks and both bounds.
    internal static double Radius(int n, double sum, double squares, int looks)
    {
        if (n < 2) return 1;
        double log = Math.Log(80.0 * looks);
        double variance = Math.Max(0, (squares - sum * sum / n) / (n - 1));
        double empirical = Math.Sqrt(2 * variance * Math.Log(160.0 * looks) / n)
            + 7 * Math.Log(160.0 * looks) / (3 * (n - 1));
        return Math.Min(1, Math.Min(Math.Sqrt(log / (2 * n)), empirical));
    }
}

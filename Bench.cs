using System.Diagnostics;

namespace Ironfield;

/// `dotnet run -c Release -- --bench [men per side]`: a headless battle at scale, printing ms per tick for each stage.
/// The check for every change that touches the battle's hot path (docs/archive/COMBAT_OVERHAUL.md 2.2).
public static class Bench
{
    public static void Run(int men, int seconds = 60)
    {
        var built = Stopwatch.StartNew();
        foreach (var g in new[] { TerrainParams.Meadow, TerrainParams.Forest, TerrainParams.Marsh }) _ = new Terrain(7, g);
        Console.WriteLine($"bench: terrain builds in {built.Elapsed.TotalMilliseconds / 3:0} ms (mean of Meadow, Forest, Marsh, ground layer included)");
        var rng = new Random(7);
        var b = new Battle(7, Armies.Divide(Armies.Large(rng, 2, 0, men)), Armies.Divide(Armies.Large(rng, 2, 1, men)),
            new BattleOptions { AutoPlayer = true, Cap = men * 2 + 20 });
        var profile = new double[Battle.Stages.Length];
        long markAt = 0;
        b.Probe = stage =>
        {
            long now = Stopwatch.GetTimestamp();
            if (stage >= 0) profile[stage] += (now - markAt) * 1000.0 / Stopwatch.Frequency;
            markAt = now;
        };
        var ticks = new List<double>();
        var clock = new Stopwatch();
        int on = b.Units.Count(u => u.Active);
        for (int i = 0; i < 60 * seconds && b.Winner < 0; i++)
        {
            clock.Restart();
            b.Update(1 / 60f);
            ticks.Add(clock.Elapsed.TotalMilliseconds);
        }
        ticks.Sort();
        double mean = ticks.Average();
        Console.WriteLine($"bench: {on} men on the field, {ticks.Count} ticks ({b.Time:0}s), winner {b.Winner}, {b.Units.Count(u => u.Dead)} dead; {b.Terrain.Layout} field, {b.FlowBuilds} paths built");
        Console.WriteLine($"  tick ms: mean {mean:0.00}, p95 {ticks[(int)(ticks.Count * 0.95)]:0.00}, max {ticks[^1]:0.00}");
        Console.WriteLine("  stages: " + string.Join(", ", Battle.Stages.Select((s, i) => $"{s} {profile[i] / ticks.Count:0.00}")));
    }

    /// `--bench-contact [men per side]`: duel and battle lengths, and what contact sweeps would cost at scale
    /// (docs/pre-demo/CONTACT_COMBAT.md CC0).
    public static void Contact(int men)
    {
        foreach (var (troop, contact) in new[] { ("manor_foot", false), ("manor_foot", true), ("iron_legionaries", false), ("iron_legionaries", true) })
        {
            float sum = 0;
            int done = 0;
            for (int seed = 1; seed <= 20; seed++)
            {
                var d = Battle.Empty(seed, new BattleOptions { Duel = true, AutoPlayer = true, Contact = contact });
                foreach (var leader in d.Units) leader.Dead = true; // the two men alone, not the empty field's captains
                var a = d.AddSquad(0, Troops.Get(troop), 1, new(0, -4), 1, new(0, 1));
                var b = d.AddSquad(1, Troops.Get(troop), 1, new(0, 4), 1, new(0, -1));
                (a.Order, a.Target, b.Order, b.Target) = (Order.Charge, b, Order.Charge, a);
                float t = 0;
                while (t < 120 && a.Units[0].Active && b.Units[0].Active && !a.Units[0].Routing && !b.Units[0].Routing) { d.Update(1 / 60f); t += 1 / 60f; }
                if (t < 120) { sum += t; done++; }
            }
            Console.WriteLine($"contact bench: {troop} {(contact ? "contact " : "")}duel {(done > 0 ? sum / done : 0):0.0} s mean, {done}/20 finished");
        }
        var rng = new Random(7);
        var battle = new Battle(7, Armies.Divide(Armies.Large(rng, 2, 0, men)), Armies.Divide(Armies.Large(rng, 2, 1, men)), new BattleOptions { AutoPlayer = true, Cap = men * 2 + 20, Contact = true });
        var clock = new Stopwatch();
        double update = 0, probe = 0;
        long swings = 0, touches = 0;
        int ticks = 0;
        while (ticks < 60 * 90 && battle.Winner < 0)
        {
            clock.Restart();
            battle.Update(1 / 60f);
            update += clock.Elapsed.TotalMilliseconds;
            clock.Restart();
            var (s, h) = battle.ProbeContact(1 / 60f);
            probe += clock.Elapsed.TotalMilliseconds;
            swings += s; touches += h; ticks++;
        }
        Console.WriteLine($"contact bench: {men * 2} men, {ticks} ticks: sim {update / ticks:0.00} ms, sweeps {probe / ticks:0.000} ms a tick ({swings / (double)ticks:0.0} swings under way, {(swings > 0 ? probe * 1000 / swings : 0):0.0} us a sweep), {touches} touches");
        Console.WriteLine($"contact bench: {battle.Units.Count(u => u.Dead)} dead after {battle.Time:0} s, winner {battle.Winner}");
    }

    /// `dotnet run -c Release -- --campaign-bench [days]`: a headless campaign for some days (the player idles, encounters
    /// are waved through), printing ms per day for each tick stage. The check for every change that grows the world (docs/archive/WORLD.md W0).
    public static void Campaign(int days)
    {
        var clock = Stopwatch.StartNew();
        var c = Ironfield.Campaign.New(11);
        double setup = clock.Elapsed.TotalMilliseconds;
        var profile = new double[Ironfield.Campaign.Stages.Length];
        long markAt = 0;
        c.Probe = stage =>
        {
            long now = Stopwatch.GetTimestamp();
            if (stage >= 0) profile[stage] += (now - markAt) * 1000.0 / Stopwatch.Frequency;
            markAt = now;
        };
        clock.Restart();
        for (int h = 0; h < days * 24; h++) { c.Tick(1); c.Encounter = null; c.Arrived = null; }
        double total = clock.Elapsed.TotalMilliseconds;
        Console.WriteLine($"campaign bench: {c.Map.Provinces.Count} provinces, {c.S.Settlements.Count} settlements, {c.Map.Roads.Count} roads, {c.S.Factions.Count} realms");
        Console.WriteLine($"  setup {setup:0} ms; {days} days, {total / days:0.0} ms a day; parties now {c.S.Parties.Count(p => !p.Down)} ({c.S.Parties.Count(p => p.Kind == PartyKind.Lord && !p.Down)} lords)");
        Console.WriteLine("  ms a day by stage: " + string.Join(", ", Ironfield.Campaign.Stages.Select((s, i) => $"{s} {profile[i] / days:0.0}")));
    }

    /// `dotnet run -c Release -- --world-bench [seed]`: build a new campaign's map terrain and its world meshes headless (what
    /// the loading screen waits for), printing ms and vertices by stage and a checksum of the result (a faster build must keep the same checksum).
    public static void World(int seed)
    {
        var clock = Stopwatch.StartNew();
        var c = Ironfield.Campaign.New(seed);
        double campaignMs = clock.Elapsed.TotalMilliseconds;
        c.Map.Season = c.SeasonIndex;
        clock.Restart();
        var terrain = c.Map.BuildTerrain();
        double terrainMs = clock.Elapsed.TotalMilliseconds;
        clock.Restart();
        var w = new Ironfield.World(terrain, 0.72f);
        double worldMs = clock.Elapsed.TotalMilliseconds;
        Console.WriteLine($"world bench (seed {seed}): terrain field {terrain.N}x{terrain.N}, {terrain.Foliage.Count} foliage items");
        Console.WriteLine("  " + string.Join(", ", terrain.Foliage.GroupBy(f => f.Kind).OrderByDescending(g => g.Count()).Select(g => $"{g.Key} {g.Count()}")));
        Console.WriteLine($"  campaign new {campaignMs:0} ms, map terrain {terrainMs:0} ms, world meshes {worldMs:0} ms (total CPU {campaignMs + terrainMs + worldMs:0} ms), checksum {w.Checksum():x16}");
        var size = w.Size();
        Console.WriteLine($"  {size.Tiles} culled tiles ({size.TileVerts:N0} verts), {size.AlwaysVerts:N0} verts always drawn, {size.Bytes / 1048576.0:0} MB of buffers");
        if (w.Streamed.Tiles > 0) Console.WriteLine($"  plants streamed: {w.Streamed.Items:N0} items in {w.Streamed.Tiles} tiles, built as the camera comes near");
        if (c.Map.DesignTimes.Count > 0)
        {
            Console.WriteLine("  -- FromDesign --");
            foreach (var (stage, ms) in c.Map.DesignTimes) Console.WriteLine($"  {stage,-28} {ms,8:0.0} ms");
        }
        Console.WriteLine("  -- BuildTerrain --");
        foreach (var (stage, ms) in c.Map.TerrainBuildTimes) Console.WriteLine($"  {stage,-28} {ms,8:0.0} ms");
        Console.WriteLine("  -- World meshes --");
        foreach (var (stage, ms, verts) in w.BuildTimes) Console.WriteLine($"  {stage,-28} {ms,8:0.0} ms {verts,10:N0} verts");
        Terrain.FlushGridCacheWrites();
        Ironfield.World.FlushCacheWrites();
    }
}

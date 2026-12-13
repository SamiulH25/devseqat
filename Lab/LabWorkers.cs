namespace Ironfield;

internal static partial class Lab
{
    sealed record Batch(List<Fight> Fights, List<World> Worlds, List<Career> Careers);

    /// Pre-load shared read-only game tables once on the main thread before spawning parallel worker threads.
    static void WarmData(Plan plan)
    {
        _ = Balance.Get();
        _ = Troops.All;
        _ = Factions.All;
        _ = Grounds.All;
        _ = BattleBarks.All;
        if (plan.Mode is "combat" or "resolve" or "tune") return;
        _ = Names.Get();
        _ = Gear.All;
        _ = KnightOrders.All;
        _ = TalkLines.All;
        _ = DialogueLibrary.All;
        _ = Callings.All;
        _ = CompanionLines.All;
        _ = Skills.All;
        _ = WorldDesign.Get();
        _ = WorldDesign.Draft();
    }

    /// Run `count` independent indexed jobs using dynamic work-stealing across up to `workers` threads.
    static void RunIndexed(int count, int workers, Action<int> body)
    {
        if (count <= 0) return;
        int threads = Math.Min(count, Math.Max(1, workers));
        if (threads == 1)
        {
            for (int i = 0; i < count; i++) body(i);
            return;
        }
        int next = -1;
        var tasks = new Task[threads];
        for (int t = 0; t < threads; t++)
            tasks[t] = Task.Run(() =>
            {
                while (true)
                {
                    int idx = Interlocked.Increment(ref next);
                    if (idx >= count) break;
                    body(idx);
                }
            });
        Task.WaitAll(tasks);
    }

    static Batch Collect(Plan plan, int workers, Action<string>? timing = null)
    {
        bool all = plan.Mode is "smoke" or "quick" or "standard" or "deep";
        var fights = all || plan.Mode is "combat" or "resolve" or "tune" ? Battles(plan, workers) : [];
        if (fights.Count > 0) timing?.Invoke("Battles");

        var worlds = new List<World>();
        if (all || plan.Mode == "campaign")
        {
            var results = new World[plan.Worlds];
            RunIndexed(plan.Worlds, workers, i => results[i] = Observe(plan.Seed + i, plan.Days));
            worlds.AddRange(results);
        }
        if (worlds.Count > 0) timing?.Invoke("Campaign");

        var careers = new List<Career>();
        if (all || plan.Mode == "progression")
        {
            var jobs = new List<(int Seed, Pilot.Style Profile)>();
            foreach (var profile in Profiles(plan.Profile))
                for (int i = 0; i < plan.Careers; i++)
                    jobs.Add((plan.Seed + i, profile));
            var results = new Career[jobs.Count];
            RunIndexed(jobs.Count, workers, idx =>
            {
                var (seed, profile) = jobs[idx];
                results[idx] = Play(seed, plan.Days, profile);
            });
            careers.AddRange(results);
        }
        if (careers.Count > 0) timing?.Invoke("Progression");

        return new(fights, worlds, careers);
    }
}

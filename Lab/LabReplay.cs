using System.Text.Json;

namespace Ironfield;

internal static partial class Lab
{
    sealed record Frame(int Second, int Active0, int Active1, int Fallen, int Fled, int Routing, double? Separation)
    {
        public static Frame From(Battle battle)
        {
            var a = battle.Units.Where(u => u.Active && u.Team == 0).ToList();
            var b = battle.Units.Where(u => u.Active && u.Team == 1).ToList();
            double? gap = a.Count * b.Count == 0 ? null : a.Min(x => b.Min(y => Microsoft.Xna.Framework.Vector2.Distance(x.Pos, y.Pos)));
            return new((int)Math.Round(battle.Time), a.Count, b.Count, battle.Units.Count(u => u.Dead),
                battle.Units.Count(u => u.Fled), battle.Units.Count(u => u.Routing), gap);
        }
    }

    sealed record Failure(string Matrix, string Basis, string Name, int Seed, int SideA, string A, int MenA, string B, int MenB);
    const string Failures = Folder + "/failures.json";

    static void Diagnose(Plan plan, List<Fight> fights)
    {
        var failures = fights.SelectMany(f => f.Unresolved.Select(t =>
            new Failure(plan.Matrix, plan.Basis, f.Name, t.Seed, t.SideA, f.A, f.MenA, f.B, f.MenB))).ToList();
        if (failures.Count == 0) return;
        Save(Failures, failures);
        // Cap automatic work to one rerun. Preserve every other seed for explicit reproduction.
        Replay(failures[0]);
    }

    static int Replay(string[] args)
    {
        if (args.Length > 2 || !int.TryParse(args.ElementAtOrDefault(1) ?? "1", out int index) || index < 1)
            throw new ArgumentException("--lab replay [failure number, starting at 1]");
        var failures = JsonSerializer.Deserialize<List<Failure>>(File.ReadAllText(Failures));
        if (failures == null || index > failures.Count) throw new ArgumentException("Unknown failure number");
        return Replay(failures[index - 1]);
    }

    static int Replay(Failure failure)
    {
        var plan = Parse(["combat", "--matrix", failure.Matrix, "--basis", failure.Basis]);
        var m = SelectMatches(plan).FirstOrDefault(m => m.Name == failure.Name);
        if (m == null || failure.SideA < 0 || failure.SideA >= m.Sides) throw new InvalidDataException("Unknown replay matchup");
        if ((failure.A, failure.MenA, failure.B, failure.MenB) != (m.A.Troop, m.A.Count, m.B.Troop, m.B.Count))
            throw new InvalidDataException("Roster changed since this failure; rerun the original batch.");
        var (left, right) = failure.SideA == 0 ? (m.A, m.B) : (m.B, m.A);
        var trace = new List<Frame>();
        var result = Simulate(failure.Seed, left, right, failure.SideA, m.Scenario, trace);
        var last = trace[^1];
        var earlier = trace[Math.Max(0, trace.Count - 7)];
        string diagnosis = result != null ? "Resolved on replay" : last.Fallen != earlier.Fallen || last.Fled != earlier.Fled
            ? "Still taking losses in final minute" : last.Separation == null ? "No active opponents" : last.Separation > 5 ? "Separated with no recent losses" : "No recent losses at close range";
        Save(Folder + "/replay.json", new { failure, left = left.Troop, right = right.Troop, diagnosis, result, trace });
        Console.WriteLine($"Replay {failure.Name}, seed {failure.Seed}, side {failure.SideA}: {diagnosis}");
        return result == null ? 1 : 0;
    }
}

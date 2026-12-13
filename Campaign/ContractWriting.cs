using System.Text.Json;
using Microsoft.Xna.Framework;

namespace Ironfield;

/// What makes a job read as someone asking for it: a title, who asks, what they say, and whether it is wanted in haste.
/// Everything is picked from the job's own id, so writing a job never touches the campaign's dice.
public sealed partial class Campaign
{
    static readonly string[] PatronNames = { "Aldo", "Berta", "Corm", "Dagny", "Edric", "Fenna", "Gorlan", "Hilde", "Ivo", "Jutta", "Kerrin", "Lothar", "Mabyn", "Osric", "Perrin", "Ragna", "Sibyl", "Tavish", "Ulla", "Warin" };

    /// Data/dialogue/jobs.json: pitches by job kind ({0} the quarry or place, {1} the place asking), thanks, and the haste line.
    sealed class JobWords { public Dictionary<string, List<JobPitch>> Pitches = new(); public Dictionary<string, List<Words>> Thanks = new(); public Words Rush = ""; }
    sealed class JobPitch { public string Title = ""; public Words Pitch = ""; }
    static JobWords? jobWords;
    static JobWords Jobs => jobWords ??= LoadJobs();

    static JobWords LoadJobs()
    {
        string path = new[] { AppContext.BaseDirectory, Directory.GetCurrentDirectory() }.Select(d => Path.Combine(d, "Data", "dialogue", "jobs.json")).FirstOrDefault(File.Exists)
            ?? throw new FileNotFoundException("job words not found");
        var opts = new JsonSerializerOptions { IncludeFields = true, PropertyNameCaseInsensitive = true, ReadCommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };
        return JsonSerializer.Deserialize<JobWords>(File.ReadAllText(path), opts)!;
    }

    /// Give a job its title and its words, if it has none yet.
    public void WriteJob(Contract c, Settlement from, ICollection<string>? taken = null)
    {
        if (c.Title != "") return;
        int h = Rng.Of($"{c.Id}/{c.Kind}/{from.Id}") & int.MaxValue;
        var set = Jobs.Pitches.GetValueOrDefault(c.Story != "" ? c.Story : c.Kind) ?? Jobs.Pitches["work"];
        int pick = h % set.Count;
        string about = c.Kind switch
        {
            "clear" or "rescue" or "hunt" => PartyById(c.Target) is Party p ? "the " + p.Name : "them",
            "visitsite" when c.Story != "patrol" => Sites.FirstOrDefault(x => x.Id == c.Target)?.Name ?? "that place",
            "escort" => from.Name,
            _ => c.Target >= 0 && c.Target < S.Settlements.Count ? S.Settlements[c.Target].Name : from.Name,
        };
        if (about.StartsWith("the The ")) about = about[4..];
        string Fill(string t) => string.Format(t, about, from.Name);
        // No two notices on one board under the same name, while there are names to spare.
        for (int i = 0; i < set.Count - 1 && taken != null && taken.Contains(Fill(set[pick].Title)); i++) pick = (pick + 1) % set.Count;
        c.Title = Fill(set[pick].Title);
        c.Pitch = Fill(set[pick].Pitch.In(from.Culture));
        string role = from.Kind == SettlementKind.Village ? "Elder" : c.Kind is "escort" or "deliver" ? "Merchant" : "Steward";
        c.Patron = $"{role} {PatronNames[h / 7 % PatronNames.Length]} of {from.Name}";
        if (c.Rush) c.Pitch += " " + Jobs.Rush.In(from.Culture);
    }

    /// Work any company may take, free or sworn: three of these on each town's board.
    void FreeCompanyOffers(Settlement s, Func<string, int, float, string, Contract> make)
    {
        var villages = S.Settlements.Where(v => v.Kind == SettlementKind.Village && !FactionsAtWar(s.Faction, v.Faction) && !Refuses(v))
            .OrderBy(v => Vector2.Distance(v.Pos, s.Pos)).Take(5).ToList();
        var jobs = new List<Func<Contract?>>();
        Contract Told(Contract c, string story) { c.Story = story; return c; }
        float Far(Vector2 p) => MathF.Min(260, Vector2.Distance(p, s.Pos) * 0.4f);
        if (villages.Count > 0)
        {
            var v = rng.Pick(villages);
            jobs.Add(() => Told(make("bring", v.Id, 130 + Far(v.Pos), $"Take {GrainDays} days of grain to {v.Name}."), "relief"));
            jobs.Add(() => Told(make("militia", v.Id, 90 + Far(v.Pos), $"Drill the militia of {v.Name} for {MilitiaHours} hours."), "drill"));
            jobs.Add(() => Told(make("visit", v.Id, 60 + Far(v.Pos), $"Carry a sealed letter to {v.Name}."), "letter"));
        }
        if (villages.Count > 1)
            jobs.Add(() =>
            {
                var (a, b) = (villages[0], villages[1]);
                var first = Told(make("visit", a.Id, 50, $"Patrol: show your banner at {a.Name}, then {b.Name}."), "patrol");
                first.Then = Told(make("visit", b.Id, 110 + Far(b.Pos), $"Patrol: show your banner at {b.Name}."), "patrol");
                return first;
            });
        if (Sites.Where(x => Vector2.Distance(x.Pos, s.Pos) < 90 * Map.Spread).OrderBy(x => Vector2.Distance(x.Pos, s.Pos)).Take(4).ToList() is { Count: > 0 } sites)
        {
            var site = rng.Pick(sites);
            jobs.Add(() => Told(make("visitsite", site.Id, 90 + Far(site.Pos), $"Survey {(site.Name.StartsWith("the ", StringComparison.OrdinalIgnoreCase) ? "" : "the ")}{site.Name} and report back."), "survey"));
        }
        if (WolfPacks.Where(w => Vector2.Distance(w.Pos, s.Pos) < 90 * Map.Spread).OrderBy(w => Vector2.Distance(w.Pos, s.Pos)).FirstOrDefault() is Party pack)
            jobs.Add(() => Told(make("clear", pack.Id, 100 + Rules.PerMan(Rules.Strength(pack) / 3), $"Hunt down the {pack.Name}."), "wolves"));
        foreach (var job in jobs.OrderBy(_ => rng.Next(1000)).Take(3).ToList())
            if (job() is Contract c) s.Offers.Add(c);
    }

    /// Finish a fresh board: no job you already hold, travel allowed for in the deadline, now and then one in haste for more
    /// coin, and every one written.
    void DressBoard(Settlement s)
    {
        s.Offers.RemoveAll(o => S.Contracts.Any(k => k.Kind == o.Kind && k.Target == o.Target && o.Kind != "escort"));
        foreach (var o in s.Offers)
        {
            if (o.Kind is "deliver" or "visit" or "bring" or "militia" && o.Target >= 0 && o.Target < S.Settlements.Count)
                o.Deadline += MathF.Ceiling(Vector2.Distance(s.Pos, S.Settlements[o.Target].Pos) / B.FootSpeed * 1.8f / 24) * 24;
            if (o.Reward > 0 && o.Then == null && o.Story == "" && o.Kind is "clear" or "defend" or "scout" or "deliver" && (Rng.Of($"{o.Id}/rush") & 3) == 0)
            {
                o.Rush = true;
                o.Deadline = MathF.Max((float)S.Hours + 4 * 24, o.Deadline - 4 * 24);
                o.Reward = o.BaseReward = MathF.Round(o.Reward * 1.4f);
            }
            WriteJob(o, s, s.Offers.Select(x => x.Title).ToList());
        }
    }

    /// What the patron says when the work is brought home.
    public string Thanks(Contract c)
    {
        string group = c.Kind switch
        {
            "clear" or "hunt" => "clear", "rescue" => "rescue", "escort" or "deliver" => "carry",
            "defend" or "militia" => "guard", "visit" or "bring" => "food", _ => "other",
        };
        var lines = Jobs.Thanks[group];
        var at = SettlementById(c.From);
        return lines[(Rng.Of($"{c.Id}/thanks") & int.MaxValue) % lines.Count].In(at?.Culture ?? CaptainPeople);
    }
}

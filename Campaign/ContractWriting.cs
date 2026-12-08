using Microsoft.Xna.Framework;

namespace Ironfield;

/// What makes a job read as someone asking for it: a title, who asks, what they say, and whether it is wanted in haste.
/// Everything is picked from the job's own id, so writing a job never touches the campaign's dice.
public sealed partial class Campaign
{
    static readonly string[] PatronNames = { "Aldo", "Berta", "Corm", "Dagny", "Edric", "Fenna", "Gorlan", "Hilde", "Ivo", "Jutta", "Kerrin", "Lothar", "Mabyn", "Osric", "Perrin", "Ragna", "Sibyl", "Tavish", "Ulla", "Warin" };

    /// {0} the quarry or place the job is about, {1} the place asking.
    static readonly Dictionary<string, (string Title, string Pitch)[]> Pitches = new()
    {
        ["clear"] = new[] {
            ("Blood on the road", "Three carts went out past {0} this month. One came back, and the driver will not speak of it. End them."),
            ("The price of a quiet night", "They light fires within sight of our walls now, and laugh. {1} has pooled its coin. Take it, and bring us quiet."),
            ("Vermin to be burned out", "I have buried two shepherds and I am not burying a third. Find {0} and do not leave enough of them to come back."),
            ("No tolls but ours", "Somebody is taxing my roads and it is not me. You will find {0} out there. Correct them, with steel.") },
        ["rescue"] = new[] {
            ("Taken in the night", "They came over the byre wall and carried off one of ours. We have no sword worth the name. You do."),
            ("Before they sell her", "There is a slaver due at the month's end. If {0} still hold the girl then, we will never see her again.") },
        ["defend"] = new[] {
            ("Hold the line at home", "Riders have been counting our roofs from the ridge. Stand your company among them for a day and let them count that."),
            ("A day under your banner", "The harvest at {0} must come in. The reapers will not go out unless there are spears at the field's edge.") },
        ["escort"] = new[] {
            ("The long wagons", "Everything {1} made this season is on those carts. Ride with them, sleep beside them, and see them sold."),
            ("A merchant's nerves", "My last guard ran at the first arrow. I want men who have heard one before. Walk my caravan in.") },
        ["deliver"] = new[] {
            ("A heavy purse", "This chest buys a man his life at {0}. It is counted, sealed, and I will know if it arrives light."),
            ("Ransom by hand", "No letter of credit, they say. Coin, carried by someone hard to rob. They are holding him at {0}.") },
        ["hunt"] = new[] {
            ("A lord to be humbled", "Beat that banner in the open field, where every croft can hear of it. The realm pays well for the lesson."),
            ("Break their captain", "While that lord rides, our villages burn. I do not care how you do it, so long as it is a field they cannot deny.") },
        ["scout"] = new[] {
            ("Eyes on their walls", "I need to know what stands behind the gates of {0}. Ride close, look long, and come back breathing."),
            ("Count their fires", "Our maps of {0} are ten years stale. Go and look, and do not let them look back too well.") },
        ["take"] = new[] {
            ("The keys of {0}", "No raid, no burning. I want {0} with our banner over it and its gate in working order. Name your terms."),
            ("Storm and hold", "Whoever hands the realm {0} will be remembered for it. Bring ladders.") },
        ["militia"] = new[] {
            ("Make farmers of spearmen", "We have hay forks and a great deal of fear. Give us half a day of drill and we may keep the one and lose the other.") },
        ["visit"] = new[] {
            ("Empty granary", "The mice have given up on us. There is grain to be had at {0}, if someone will go and speak for {1}.") },
        ["bring"] = new[] {
            ("Bread for the winter", "The children ask when the wagon comes. Bring the grain home to {1}.") },
        ["patrol"] = new[] {
            ("Walk the bounds", "Show your spears at both ends of our country. Thieves count patrols, and lately they have counted none."),
            ("The long round", "Two villages say they have seen lights. I cannot spare a man. Go and be seen in both.") },
        ["relief"] = new[] {
            ("Hungry mouths", "{0} lost its barley to the damp. Take them grain out of your own wagons and I will make it worth your while."),
            ("Before the frost", "There are children at {0} living on nettles. {1} has coin, but no one to carry the food.") },
        ["drill"] = new[] {
            ("Spears for the shire", "{0} has a militia on paper. Go and make it one in the flesh.") },
        ["letter"] = new[] {
            ("A sealed letter", "Put this in the reeve's own hand at {0}. Do not read it. I will know."),
            ("Overdue accounts", "{0} owes a quarter's dues. Take them my letter, and stand close while they read it.") },
        ["survey"] = new[] {
            ("What lies out there", "Travellers talk of {0}. I like my maps true. Go, look, and tell me what you find."),
            ("A scholar's fee", "I have read of {0} all my life and my knees will never take me. Be my eyes.") },
        ["wolves"] = new[] {
            ("Eyes in the dark", "The flocks come in short every morning. Find {0} before they learn the taste of herdsmen.") },
        ["visitsite"] = new[] {
            ("An old trail", "There is something out at {0} that was lost long ago. Go and see what is left of it.") },
    };

    /// Give a job its title and its words, if it has none yet.
    public void WriteJob(Contract c, Settlement from, ICollection<string>? taken = null)
    {
        if (c.Title != "") return;
        int h = Rng.Of($"{c.Id}/{c.Kind}/{from.Id}") & int.MaxValue;
        var set = Pitches.GetValueOrDefault(c.Story != "" ? c.Story : c.Kind) ?? new[] { ("Work for a captain", "There is work, and there is coin for it.") };
        int pick = h % set.Length;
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
        for (int i = 0; i < set.Length - 1 && taken != null && taken.Contains(Fill(set[pick].Title)); i++) pick = (pick + 1) % set.Length;
        c.Title = Fill(set[pick].Title);
        c.Pitch = Fill(set[pick].Pitch);
        string role = from.Kind == SettlementKind.Village ? "Elder" : c.Kind is "escort" or "deliver" ? "Merchant" : "Steward";
        c.Patron = $"{role} {PatronNames[h / 7 % PatronNames.Length]} of {from.Name}";
        if (c.Rush) c.Pitch += " And it cannot wait.";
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
        string[] lines = c.Kind switch
        {
            "clear" or "hunt" => new[] { "So it is done. I heard it from three mouths before yours, and each told it bloodier.", "I did not think I would sleep through a night again. Here is what was promised." },
            "rescue" => new[] { "She is home. There is not coin enough for that, but here is what coin there is." },
            "escort" or "deliver" => new[] { "Arrived, counted and nothing missing. You may be the only honest sword on this road." },
            "defend" or "militia" => new[] { "They stood a little straighter after you came. So did I." },
            "visit" or "bring" => new[] { "The pots will be full tonight. We will not forget who filled them." },
            _ => new[] { "Well done, captain. The ledger is open and your name is in it." },
        };
        return lines[(Rng.Of($"{c.Id}/thanks") & int.MaxValue) % lines.Length];
    }
}

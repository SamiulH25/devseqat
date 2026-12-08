using Microsoft.Xna.Framework;

namespace Ironfield;

/// One of the old things under the ground and the stone that holds it (docs/pre-demo/SUPERNATURAL.md).
public sealed class Binding
{
    /// 0 Sallow, 1 Harrock, 2 Gorm.
    public int Kind, Province, PartyId = -1;
    public Vector2 Pos;
    /// How far the land's Tide has been drawn off it (0-100) and what that has come to (`Campaign.Quiet` .. `Campaign.Woken`).
    public float Drain;
    public int Stage;
    /// You have read the stone: you know what the thing cannot bear.
    public bool Read;
}

/// Campaign: the Underlain. Three bound things, each in its own country. Every working draws on the Tide that holds them;
/// a drained place goes bad (springs, crops, beasts) and then the thing wakes and must be hunted. Put down, it goes back
/// under its stone.
public partial class Campaign
{
    public const int Quiet = 0, Stirring = 1, Failing = 2, Woken = 3;
    public const float StirAt = 35, FailAt = 70, WakeAt = 100;

    /// Each of the three: its name, troop, lesser creatures (how many of them) and the country it lies in.
    public static readonly (string Name, string Troop, string Lesser, int Count, string[] Land, string Weakness)[] Underlain =
    {
        ("Sallow", "sallow", "sodling", 10, new[] { "Marsh", "Coast" }, "SALLOW KNITS ITSELF IN WATER AND MUD. DRAW IT ONTO DRY GROUND."),
        ("Harrock", "harrock", "whinner", 8, new[] { "Forest", "Taiga" }, "HARROCK FEARS FIRE, AND A MAN OF VALOUR CAN STOP ITS CHARGE."),
        ("Gorm", "gorm", "grubber", 8, new[] { "Highlands", "Hills" }, "EDGES AND ARROWS SKATE OFF GORM. BRING HAMMERS AND BREAK ITS JOINTS."),
    };

    /// What each people calls them when it will not say the name (Sallow, Harrock, Gorm).
    public static string UnderlainByword(int kind, string culture) => (culture switch
    {
        "northern" => new[] { "Bogwife", "Highcrown", "Ironback" },
        "southern" => new[] { "Drinker", "Whistler", "Anvil" },
        "steppe" => new[] { "Mudbelly", "Manyknees", "Grinder" },
        "league" => new[] { "Silt", "Rattler", "Slag" },
        "crimson" => new[] { "Mother", "Huntsman", "Mason" },
        "order" => new[] { "Unbaptised", "Horned", "Unmoved" },
        _ => new[] { "Wallower", "Antlerman", "Oldstone" },
    })[kind];

    public static int UnderlainKind(string breed) => breed switch { "sallow" => 0, "harrock" => 1, "gorm" => 2, _ => -1 };

    /// Lay the three stones, once: the same places for a seed, from their own dice so nothing else moves.
    void EnsureBindings()
    {
        if (S.Bindings.Count > 0 || S.Provinces.Count == 0) return;
        for (int kind = 0; kind < Underlain.Length; kind++)
        {
            var dice = new Random(Rng.Mix(S.Seed, 0x0DEE, kind));
            var land = S.Provinces.Where(p => Underlain[kind].Land.Contains(p.Kind) && S.Bindings.All(b => b.Province != p.Id)).ToList();
            if (land.Count == 0) land = S.Provinces.Where(p => Wild(p) && S.Bindings.All(b => b.Province != p.Id)).ToList();
            if (land.Count == 0) continue;
            var prov = land[dice.Next(land.Count)];
            var at = prov.Center;
            for (int attempt = 0; attempt < 24; attempt++)
            {
                var spot = prov.Center + new Vector2(dice.Next(-14, 15), dice.Next(-14, 15)) * Map.Spread;
                if (Map.InSea(spot) || Map.ProvinceAt(spot).Id != prov.Id || S.Settlements.Any(s => Vector2.Distance(s.Pos, spot) < 8 * Map.Spread)) continue;
                at = spot;
                break;
            }
            // One of them is already troubled, so the first signs come early.
            float drain = kind == Math.Abs(S.Seed % Underlain.Length) ? 45 : dice.Next(5, 25);
            S.Bindings.Add(new Binding { Kind = kind, Province = prov.Id, Pos = at, Drain = drain, Stage = StageOf(drain) });
        }
    }

    static int StageOf(float drain) => drain >= WakeAt ? Woken : drain >= FailAt ? Failing : drain >= StirAt ? Stirring : Quiet;

    /// A province whose binding is failing or broken: its springs and wells give no Tide.
    public bool LandFailing(int province) => S.Bindings.Any(b => b.Province == province && b.Stage >= Failing);

    /// A working at `at` draws on the nearest stone within reach (black magic is counted twice by the battle).
    internal void DrainBindings(Vector2 at, float workings)
    {
        if (workings <= 0) return;
        var b = S.Bindings.Where(b => b.Stage < Woken).OrderBy(b => Vector2.Distance(b.Pos, at)).FirstOrDefault();
        if (b != null && Vector2.Distance(b.Pos, at) < 4 * MarchDay) Deepen(b, workings * B.CastDrain);
    }

    void Deepen(Binding b, float by)
    {
        // Only one walks at a time: the others strain but hold until it is put down.
        float cap = S.Bindings.Any(o => o != b && o.Stage == Woken) ? WakeAt - 1 : WakeAt;
        if (b.Stage >= Woken) return;
        b.Drain = MathF.Min(cap, b.Drain + by);
        int stage = StageOf(b.Drain);
        if (stage <= b.Stage) return;
        b.Stage = stage;
        var prov = S.Provinces[b.Province];
        if (stage == Stirring) LogAll($"In {prov.Title} the wells taste of iron, and an old stone has begun to lean.");
        else if (stage == Failing) LogAll($"The springs of {prov.Title} fail and its crops blacken. The beasts are leaving.");
        else Wake(b);
    }

    internal Party Wake(Binding b)
    {
        var (name, troop, lesser, count, _, _) = Underlain[b.Kind];
        var prov = S.Provinces[b.Province];
        b.Stage = Woken;
        b.Drain = WakeAt;
        var p = new Party
        {
            Id = S.NextId++, Kind = PartyKind.Monster, Breed = troop, Name = name, Pos = b.Pos, Goal = b.Pos, Task = "roam",
            PatrolProvince = b.Province, Tier = 6, Stage = Woken,
        };
        p.Companies.Add(NewCompany(troop, "infantry", 1, 0));
        p.Companies.Add(NewCompany(lesser, "infantry", Scaled(count), 0));
        S.Parties.Add(p);
        b.PartyId = p.Id;
        if (b.Read) TrackQuarry(p.Id);
        LogAll($"The stone in {prov.Title} is broken. {name} has risen.");
        Force($"wake_{troop}", new PendingEvent { Field = prov.Title }, 8);
        return p;
    }

    /// It walks its own country: whatever it can take, then the villages.
    void UnderlainThink(Party p)
    {
        float me = Rules.Might(p);
        p.TaskUntil = (float)S.Hours + 2;
        if (Visible(p, 16).Where(q => Hostile(p, q) && !q.Lair && Rules.Might(q) < me).OrderBy(q => Vector2.Distance(q.Pos, p.Pos)).FirstOrDefault() is Party prey)
        {
            p.Task = "hunt"; p.ChaseId = prey.Id; p.RaidOn = -1; p.Moving = true;
            return;
        }
        if (Ravage(p, 22)) return;
        Wander(p, 14, "roam");
    }

    internal void UnderlainDaily()
    {
        foreach (var b in S.Bindings)
        {
            if (b.Stage == Woken && PartyById(b.PartyId) is null or { Down: true })
            {
                b.Stage = Quiet; b.Drain = 0; b.PartyId = -1;
                LogAll($"{Underlain[b.Kind].Name} is back under its stone, and the land begins to heal.");
                continue;
            }
            Deepen(b, B.BindingCreep);
            if (b.Stage < Failing) continue;
            var prov = S.Provinces[b.Province];
            prov.Wildness = MathF.Min(100, prov.Wildness + 2);
            foreach (var v in S.Settlements.Where(s => s.Province == b.Province && s.Kind == SettlementKind.Village))
            {
                v.Prosperity = MathF.Max(0, v.Prosperity - 0.3f); // famine
                v.Recruits = Math.Min(v.Recruits, 2);
            }
        }
    }

    /// Riding up to a stone, you read what the old people cut into it.
    void ReadStones()
    {
        foreach (var b in S.Bindings)
        {
            if (Vector2.Distance(b.Pos, Player.Pos) > 6 * Map.Spread) continue;
            ReadStone(b);
        }
    }

    /// Its weakness is yours to know, and while it walks you know where.
    void ReadStone(Binding b)
    {
        if (b.Read) return;
        b.Read = true;
        if (b.PartyId >= 0) TrackQuarry(b.PartyId);
        LogYours($"You read the old stone. {Underlain[b.Kind].Weakness}");
    }

    /// You put one down: the land remembers it.
    void UnderlainBeaten(Party p, Province prov)
    {
        S.Gold += 1500;
        Captain.Renown += 60;
        Deed($"You put {p.Name} back under its stone in {prov.Title}.", "wild");
        RecordVerse("beast_bane", prov.Title, p.Pos, $"Put {p.Name} down in {prov.Title}.");
        if (Captain.AuraWall) BreakThrough($"Standing against {p.Name} broke the wall holding back your valour.");
    }

    /// A plundered village, and the town it sells to, put a price on whoever sent the raiders.
    void PostBounty(Settlement v, Party culprit)
    {
        var town = S.Settlements.Where(t => t.Kind == SettlementKind.Town && !FactionsAtWar(t.Faction, v.Faction) && Vector2.Distance(t.Pos, v.Pos) < 120 * Map.Spread)
            .OrderBy(t => Vector2.Distance(t.Pos, v.Pos)).FirstOrDefault();
        float reward = MathF.Round(150 + Rules.PerMan(Rules.Strength(culprit) / 2));
        bool posted = false;
        foreach (var at in new[] { v, town })
        {
            if (at == null || at.Offers.Any(o => o.Target == culprit.Id && o.Kind == "clear")) continue;
            at.Offers.Add(new Contract { Id = S.NextId++, Kind = "clear", Target = culprit.Id, Faction = -1, From = at.Id, Deadline = (float)S.Hours + 12 * 24, Reward = reward, Text = MonsterStake(culprit, v) });
            DressBoard(at);
            posted = true;
        }
        if (posted && Vector2.Distance(v.Pos, Player.Pos) < 3 * MarchDay) LogYours($"{v.Name} offers {reward:0} crowns for {culprit.Name}.");
    }
}

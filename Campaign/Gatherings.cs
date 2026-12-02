using Microsoft.Xna.Framework;

namespace Ironfield;

public enum GatheringKind { Tournament, Hunt, Feast, Fair, Pilgrimage }
public enum GatheringPhase { Announced, Open, Resolved }

/// One contestant in a cultural tournament bracket (Campaign/Tournaments.cs).
public sealed class TournamentEntrant
{
    public int Id;
    public string Name = "", Culture = "", Title = "", Weapon = "", Order = "";
    /// Character id (-1 = generated local champion, -2 = player captain, >= 0 = real lord or companion).
    public int CharId = -1;
    /// Named soldier id if the player sponsored a named sergeant (0 = none).
    public int SoldierId;
    public int Faction = -1, Tier = 3, Aura;
    public bool Eliminated, Sponsored;
    public float Skill = 35;
}

/// Persistent state of an active tournament once the player enters or inspects the bracket.
public sealed class TournamentState
{
    public int Round;                      // 0..2 (3 rounds: Quarter/Opening, Semi, Final)
    public bool Entered, Finished, Won;
    public bool BeastFinal;                // Skar Blood-Ring optional Crag-Bear final
    public int Wager, WagerRound = -1;
    public int PatronCharId = -1;          // Brevon: crowned Patron of the Lists
    public bool FavourClaimed;             // Vespra: claimed favour from finalist
    public List<int> SponsoredChars = new();
    public List<TournamentEntrant> Entrants = new();
    public List<string> RoundLog = new();
}

/// One rare lot on the auction block at a Great Trade Fair (Campaign/Fairs.cs).
public sealed class AuctionLot
{
    public int Id;
    public string Kind = "", Title = "", Detail = "", ItemId = "", Mark = "";
    public ItemQuality Quality = ItemQuality.Fine;
    public int Count = 1;
    public int BasePrice, CurrentBid, HighBidderCharId = -1; // -2 = player, >= 0 = AI lord
    public string HighBidderName = "";
    public int Round;                      // 0..3 bidding passes before hammer falls
    public bool Sold;
    public List<int> RivalCeilings = new();
    public List<int> RivalChars = new();
}

/// A living-world event on the Roven calendar (docs/pre-demo/LIVING_WORLD.md LW1).
/// Announced days ahead so both the player and AI lords can travel there; resolves with real AI outcomes if missed.
public sealed class WorldGathering
{
    public int Id;
    public GatheringKind Kind;
    public GatheringPhase Phase;
    public string Culture = "";            // realm people id ("azure", "crimson", "northern", "southern", "steppe", "league", "order")
    public string Title = "";
    public int SettlementId = -1;          // host town/castle/village (or destination for Pilgrimage)
    public int Faction = -1;
    public int HostCharId = -1;            // lord/ruler hosting it (-2 = player hosted)
    public int TargetId = -1;              // Hunt: monster party id; Pilgrimage: procession party id or site id
    public float AnnouncedAt, OpensAt, EndsAt;
    public int Purse;
    public bool PlayerHosted, PlayerJoined, FeastDeedsDone, FeastGiftDone, HuntTracked;
    public string HuntApproach = "";       // "dawn", "smoke", "ride"
    public List<int> AttendingLords = new();
    public List<int> ArrivedLords = new();
    public int WinnerCharId = -1;
    public string WinnerName = "", Summary = "";
    public TournamentState? Tourney;
    public List<AuctionLot> Lots = new();
}

/// Living World Gatherings & Calendar spine (docs/pre-demo/LIVING_WORLD.md LW1).
public sealed partial class Campaign
{
    /// Target simultaneous active/announced gatherings across Roven (settled design: 3-4).
    public const int GatheringsMin = 3, GatheringsMax = 4;
    /// A playable activity battle queued by a gathering, arena, vigil, or delve screen.
    public BattleSetup? PendingActivity;

    Rng WorldRng => Rng.World(S);

    public IEnumerable<WorldGathering> ActiveGatherings => S.Gatherings.Where(g => g.Phase != GatheringPhase.Resolved);
    public IEnumerable<WorldGathering> RecentGatherings => S.Gatherings.Where(g => g.Phase == GatheringPhase.Resolved).OrderByDescending(g => g.EndsAt).Take(6);
    public WorldGathering? GatheringById(int id) => id < 0 ? null : S.Gatherings.FirstOrDefault(g => g.Id == id);
    public WorldGathering? GatheringAt(Settlement s) => S.Gatherings.FirstOrDefault(g => g.Phase != GatheringPhase.Resolved && g.SettlementId == s.Id);
    public WorldGathering? OpenGatheringAt(Settlement s, GatheringKind kind) => S.Gatherings.FirstOrDefault(g => g.Phase == GatheringPhase.Open && g.SettlementId == s.Id && g.Kind == kind);

    public static string GatheringKindWord(GatheringKind k) => k switch
    {
        GatheringKind.Tournament => "TOURNAMENT",
        GatheringKind.Hunt => "ROYAL HUNT",
        GatheringKind.Feast => "GRAND FEAST",
        GatheringKind.Fair => "TRADE FAIR",
        _ => "PILGRIMAGE",
    };

    public static string GatheringIcon(GatheringKind k) => k switch
    {
        GatheringKind.Tournament => "sword",
        GatheringKind.Hunt => "arrow",
        GatheringKind.Feast => "crown",
        GatheringKind.Fair => "scales",
        _ => "star",
    };

    public string GatheringStatusLine(WorldGathering g)
    {
        if (g.Phase == GatheringPhase.Resolved) return g.Summary;
        if (g.Phase == GatheringPhase.Announced)
        {
            int days = Math.Max(1, (int)MathF.Ceiling((g.OpensAt - (float)S.Hours) / 24f));
            return $"OPENS IN {days}D";
        }
        int left = Math.Max(1, (int)MathF.Ceiling((g.EndsAt - (float)S.Hours) / 24f));
        return $"OPEN ({left}D LEFT)";
    }

    public string GatheringTitleFor(GatheringKind kind, Settlement s)
    {
        string people = Factions.PeopleOf(s.Culture);
        return kind switch
        {
            GatheringKind.Tournament => people switch
            {
                "azure" => $"The Grand Lists of {s.Name}",
                "crimson" => $"The Rose Court of {s.Name}",
                "northern" => $"The Blood-Ring of {s.Name}",
                "steppe" => $"The Grass Gathering at {s.Name}",
                "southern" => $"The Sun Games of {s.Name}",
                "league" => $"The Free-Company Proving of {s.Name}",
                "order" => $"The Pass Trials of {s.Name}",
                _ => $"The Lists of {s.Name}",
            },
            GatheringKind.Hunt => people switch
            {
                "northern" => $"The Great Hunt of {s.Name}",
                "steppe" => $"The Steppe Drive of {s.Name}",
                _ => $"The Royal Hunt of {s.Name}",
            },
            GatheringKind.Feast => people switch
            {
                "crimson" => $"The Signorial Banquet of {s.Name}",
                "northern" => $"The Midwinter Ting of {s.Name}",
                "southern" => $"The Oasis Majlis of {s.Name}",
                "steppe" => $"The Great Kurultai of {s.Name}",
                "league" => $"The Great Counting of {s.Name}",
                "order" => $"The Chapter Convocation of {s.Name}",
                _ => $"The Grand Feast of {s.Name}",
            },
            GatheringKind.Fair => people switch
            {
                "league" => $"The Salt Fair of {s.Name}",
                "southern" => $"The Spice Bazaar of {s.Name}",
                "crimson" => $"The Steel Market of {s.Name}",
                "steppe" => $"The Horse Fair of {s.Name}",
                _ => $"The Great Fair of {s.Name}",
            },
            _ => $"The Relic Procession to {s.Name}",
        };
    }

    /// Hourly: check gathering transitions (Announced -> Open -> Resolved), cancel besieged hosts, track lord arrivals.
    void GatheringsHourly()
    {
        foreach (var g in S.Gatherings.Where(x => x.Phase != GatheringPhase.Resolved).ToList())
        {
            var host = SettlementById(g.SettlementId);
            if (host == null || host.Besieged)
            {
                CancelGathering(g, host != null ? $"{g.Title} is called off as siege lines close on {host.Name}." : $"{g.Title} is called off.");
                continue;
            }
            // Record arriving lords
            foreach (int pid in g.AttendingLords)
            {
                var lp = PartyById(pid);
                if (lp == null || lp.Down || lp.Captive || lp.GatheringId != g.Id) continue;
                if (Vector2.Distance(lp.Pos, host.Pos) < 5 * Map.Spread && !g.ArrivedLords.Contains(pid))
                    g.ArrivedLords.Add(pid);
            }
            if (g.Kind == GatheringKind.Pilgrimage)
            {
                UpdatePilgrimageHourly(g);
                continue;
            }
            if (g.Phase == GatheringPhase.Announced && S.Hours >= g.OpensAt)
            {
                g.Phase = GatheringPhase.Open;
                if (g.Kind == GatheringKind.Tournament && g.Tourney == null) BuildTournamentRoster(g);
                if (g.Kind == GatheringKind.Fair && g.Lots.Count == 0) BuildFairLots(g);
                if (g.Kind == GatheringKind.Fair) SpawnFairCaravans(g);
                Log($"{g.Title} has opened at {host.Name}.", LogLevel.Notable);
            }
            else if (g.Phase == GatheringPhase.Open && S.Hours >= g.EndsAt)
            {
                ResolveGathering(g);
            }
        }
    }

    /// Seed the initial living-world calendar on Day 1 (uses WorldRng + NextGatheringId only, never shifts core RNG/NextId).
    internal void SeedInitialGatherings()
    {
        if (S.Gatherings.Count > 0 || S.Settlements.Count == 0) return;
        // Start with 1 open tournament near the player's homeland (within reach!) + 2 announced regional gatherings.
        var nearTown = S.Settlements
            .Where(s => s.Kind == SettlementKind.Town && !s.Besieged && s.Faction >= 0 && !Refuses(s))
            .OrderBy(s => Vector2.Distance(s.Pos, Player.Pos))
            .Skip(1).FirstOrDefault()
            ?? S.Settlements.FirstOrDefault(s => s.Kind == SettlementKind.Town && !s.Besieged);
        if (nearTown != null && SpawnWorldGathering(GatheringKind.Tournament, nearTown) is WorldGathering t)
        {
            t.OpensAt = (float)S.Hours;
            t.EndsAt = (float)S.Hours + 7 * 24f;
            t.Phase = GatheringPhase.Open;
            BuildTournamentRoster(t);
        }
        SpawnWorldGathering(GatheringKind.Fair);
        SpawnWorldGathering(GatheringKind.Feast);
        S.NextGatheringAt = (float)S.Hours + 4 * 24f;
    }

    /// Daily: keep 3-4 gatherings running across Roven (always at least 1 Tournament active/announced).
    void GatheringsDaily()
    {
        if (S.Settlements.Count == 0) return;
        // Trim old resolved history so saves stay compact.
        var resolved = S.Gatherings.Where(g => g.Phase == GatheringPhase.Resolved).OrderByDescending(g => g.EndsAt).Skip(12).ToList();
        foreach (var old in resolved) S.Gatherings.Remove(old);

        int active = ActiveGatherings.Count();
        bool hasTourney = ActiveGatherings.Any(g => g.Kind == GatheringKind.Tournament);
        if (!hasTourney)
        {
            SpawnWorldGathering(GatheringKind.Tournament);
            active = ActiveGatherings.Count();
        }
        if (active < GatheringsMin || (active < GatheringsMax && S.Hours >= S.NextGatheringAt))
        {
            var kind = PickSeasonalGatheringKind();
            if (SpawnWorldGathering(kind) != null)
                S.NextGatheringAt = (float)S.Hours + WorldRng.Range(3, 6) * 24f;
        }
    }

    GatheringKind PickSeasonalGatheringKind()
    {
        var wr = WorldRng;
        // SeasonIndex: 0 Spring, 1 Summer, 2 Autumn, 3 Winter
        int s = SeasonIndex;
        int roll = wr.Next(100);
        return s switch
        {
            0 => roll < 40 ? GatheringKind.Tournament : roll < 65 ? GatheringKind.Fair : roll < 85 ? GatheringKind.Pilgrimage : GatheringKind.Feast,
            1 => roll < 45 ? GatheringKind.Tournament : roll < 70 ? GatheringKind.Fair : roll < 88 ? GatheringKind.Hunt : GatheringKind.Feast,
            2 => roll < 30 ? GatheringKind.Tournament : roll < 60 ? GatheringKind.Hunt : roll < 85 ? GatheringKind.Fair : GatheringKind.Feast,
            _ => roll < 35 ? GatheringKind.Feast : roll < 60 ? GatheringKind.Tournament : roll < 82 ? GatheringKind.Hunt : GatheringKind.Pilgrimage,
        };
    }

    /// Create and announce a new World Gathering of `kind` at a suitable settlement (or a specific `forcedHost` when player-hosted).
    public WorldGathering? SpawnWorldGathering(GatheringKind kind, Settlement? forcedHost = null, bool playerHosted = false, int targetId = -1)
    {
        var wr = WorldRng;
        var busySettlements = ActiveGatherings.Select(g => g.SettlementId).ToHashSet();
        var busyFactions = ActiveGatherings.Where(g => g.Kind == kind).Select(g => g.Faction).ToHashSet();

        Settlement? host = forcedHost;
        int monsterTarget = targetId;
        if (host == null)
        {
            if (kind == GatheringKind.Hunt)
            {
                var quarry = PickHuntQuarry();
                if (quarry == null) kind = GatheringKind.Tournament;
                else
                {
                    monsterTarget = quarry.Id;
                    host = S.Settlements.Where(s => !s.Besieged && s.Faction >= 0 && !busySettlements.Contains(s.Id))
                        .OrderBy(s => Vector2.Distance(s.Pos, quarry.Pos)).FirstOrDefault();
                }
            }
            if (host == null)
            {
                var pool = S.Settlements.Where(s =>
                    !s.Besieged && s.Faction >= 0
                    && !busySettlements.Contains(s.Id)
                    && !busyFactions.Contains(s.Faction)
                    && (kind switch
                    {
                        GatheringKind.Tournament or GatheringKind.Fair => s.Kind == SettlementKind.Town,
                        GatheringKind.Feast => s.Kind != SettlementKind.Village,
                        GatheringKind.Pilgrimage => s.Kind == SettlementKind.Town,
                        _ => s.Kind != SettlementKind.Village,
                    })).ToList();
                if (pool.Count == 0)
                    pool = S.Settlements.Where(s => !s.Besieged && s.Faction >= 0 && s.Kind != SettlementKind.Village && !busySettlements.Contains(s.Id)).ToList();
                if (pool.Count == 0) return null;
                host = wr.Pick(pool);
            }
        }
        if (host == null) return null;

        float announceDays = playerHosted ? 5f : wr.Range(6f, 9f);
        float openDays = kind switch
        {
            GatheringKind.Tournament => 6f,
            GatheringKind.Fair => 7f,
            GatheringKind.Feast => 6f,
            GatheringKind.Hunt => 7f,
            _ => 10f,
        };
        int purse = kind == GatheringKind.Tournament
            ? (int)(350 + host.Prosperity * 5 + (Factions.PeopleOf(host.Culture) == "southern" ? 200 : 0))
            : kind == GatheringKind.Hunt ? (int)(260 + host.Prosperity * 2) : 0;

        var hostChar = playerHosted ? null : HolderOf(host) ?? RulerOf(host.Faction);
        var g = new WorldGathering
        {
            Id = S.NextGatheringId++,
            Kind = kind,
            Phase = GatheringPhase.Announced,
            Culture = Factions.PeopleOf(host.Culture),
            Title = GatheringTitleFor(kind, host),
            SettlementId = host.Id,
            Faction = host.Faction,
            HostCharId = playerHosted ? -2 : hostChar?.Id ?? -1,
            TargetId = monsterTarget,
            AnnouncedAt = (float)S.Hours,
            OpensAt = (float)S.Hours + announceDays * 24f,
            EndsAt = (float)S.Hours + (announceDays + openDays) * 24f,
            Purse = purse,
            PlayerHosted = playerHosted,
        };
        S.Gatherings.Add(g);

        if (kind == GatheringKind.Pilgrimage)
            StartPilgrimageGathering(g, host);
        else
            InviteLordsForGathering(g, host);

        Log(playerHosted
            ? $"Your heralds proclaim {g.Title} at {host.Name} (opens in {announceDays:0} days)."
            : $"Heralds proclaim {g.Title} at {host.Name} (opens in {announceDays:0} days).",
            playerHosted ? LogLevel.Yours : LogLevel.Notable);
        return g;
    }

    /// Invite eligible AI lords to ride to the gathering (capped at <=35% of a realm's lords so borders don't empty).
    void InviteLordsForGathering(WorldGathering g, Settlement host)
    {
        int maxLords = g.Kind switch { GatheringKind.Feast => 7, GatheringKind.Tournament => 6, GatheringKind.Hunt => 4, _ => 4 };
        var realmLords = S.Parties.Where(p => p.Kind == PartyKind.Lord && !p.Down && !p.Captive && p.Faction == host.Faction).ToList();
        int realmCap = Math.Max(2, (int)MathF.Ceiling(realmLords.Count * 0.35f));

        float LordAffinity(Party p)
        {
            var ch = CharacterOf(p);
            float score = 100f - Vector2.Distance(p.Pos, host.Pos) * 0.35f;
            if (ch == null) return score;
            if (g.Kind is GatheringKind.Tournament or GatheringKind.Hunt)
            {
                if (ch.Traits.Contains("Reckless") || ch.Traits.Contains("Proud") || ch.Traits.Contains("Ambitious")) score += 45;
                if (ch.Traits.Contains("Cautious")) score -= 25;
            }
            else if (g.Kind == GatheringKind.Feast)
            {
                if (ch.Traits.Contains("Honourable") || ch.Traits.Contains("Proud") || ch.Id == g.HostCharId) score += 35;
            }
            else if (g.Kind == GatheringKind.Fair)
            {
                if (ch.Traits.Contains("Greedy") || ch.Traits.Contains("Cautious")) score += 35;
            }
            if (p.Faction != host.Faction) score -= 20;
            return score;
        }

        bool CanAttend(Party p) =>
            p.Kind == PartyKind.Lord && !p.Down && !p.Captive && p.GatheringId < 0
            && p.SiegeTarget < 0 && p.ArmyId < 0 && p.BattleId < 0 && p.RideUntil <= S.Hours
            && p.Faction >= 0 && !FactionsAtWar(p.Faction, host.Faction)
            && (p.Faction == host.Faction || (g.Kind is GatheringKind.Tournament or GatheringKind.Fair && Vector2.Distance(p.Pos, host.Pos) < 160 * Map.Spread));

        var candidates = S.Parties.Where(CanAttend).OrderByDescending(LordAffinity).ToList();
        int realmCount = 0;
        foreach (var lp in candidates)
        {
            if (g.AttendingLords.Count >= maxLords) break;
            if (lp.Faction == host.Faction && realmCount >= realmCap) continue;
            lp.GatheringId = g.Id;
            g.AttendingLords.Add(lp.Id);
            if (lp.Faction == host.Faction) realmCount++;
        }
    }

    /// Called from CampaignAI.LordThink: invited lords travel to and attend active gatherings unless war calls them home.
    internal bool AttendGatheringThink(Party p)
    {
        if (p.GatheringId < 0) return false;
        var g = GatheringById(p.GatheringId);
        if (g == null || g.Phase == GatheringPhase.Resolved) { p.GatheringId = -1; return false; }
        var host = SettlementById(g.SettlementId);
        if (host == null || host.Besieged || FactionsAtWar(p.Faction, host.Faction)) { p.GatheringId = -1; return false; }

        // Drop out if own home province is actively under enemy threat.
        if (p.HomeId >= 0 && SettlementById(p.HomeId) is Settlement home && home.Besieged)
        {
            p.GatheringId = -1;
            return false;
        }
        // Only start riding once within 5 days of opening (or already open).
        if (g.Phase == GatheringPhase.Announced && g.OpensAt - S.Hours > 5 * 24) return false;

        p.Task = "attend";
        p.ChaseId = -1;
        p.Goal = host.Pos;
        float dist = Vector2.Distance(p.Pos, host.Pos);
        p.Moving = dist > 1.5f;
        if (!p.Moving && !g.ArrivedLords.Contains(p.Id)) g.ArrivedLords.Add(p.Id);
        p.TaskUntil = (float)S.Hours + (p.Moving ? 4 : 8);
        return true;
    }

    /// Release all lords from a finished or cancelled gathering.
    void ReleaseGatheringLords(WorldGathering g)
    {
        foreach (int pid in g.AttendingLords)
            if (PartyById(pid) is Party lp && lp.GatheringId == g.Id) lp.GatheringId = -1;
    }

    void CancelGathering(WorldGathering g, string reason)
    {
        g.Phase = GatheringPhase.Resolved;
        g.Summary = reason;
        ReleaseGatheringLords(g);
        Log(reason, LogLevel.Notable);
    }

    /// Resolve a gathering when its open window ends (or when finished early by player victory).
    internal void ResolveGathering(WorldGathering g)
    {
        if (g.Phase == GatheringPhase.Resolved) return;
        g.Phase = GatheringPhase.Resolved;
        switch (g.Kind)
        {
            case GatheringKind.Tournament: ResolveTournamentGathering(g); break;
            case GatheringKind.Hunt: ResolveHuntGathering(g); break;
            case GatheringKind.Feast: ResolveFeastGathering(g); break;
            case GatheringKind.Fair: ResolveFairGathering(g); break;
            case GatheringKind.Pilgrimage: ResolvePilgrimageGathering(g); break;
        }
        ReleaseGatheringLords(g);
    }

    /// Label for a lord travelling to or attending a gathering (shown on map tooltip).
    public string? GatheringTaskLabel(Party p)
    {
        if (p.Task != "attend" || p.GatheringId < 0 || GatheringById(p.GatheringId) is not WorldGathering g) return null;
        var s = SettlementById(g.SettlementId);
        bool arrived = g.ArrivedLords.Contains(p.Id);
        return arrived ? $"ATTENDING {g.Title.ToUpperInvariant()}" : $"RIDING TO {g.Title.ToUpperInvariant()} ({s?.Name.ToUpperInvariant()})";
    }

    /// Route finished playable activity battles back to their owning subsystem (called from CampaignBattle.FinishBattle).
    internal BattleReport? FinishActivityBattle(BattleResult r, BattleSetup setup) => setup.Activity switch
    {
        "tournament_round" => FinishTournamentRound(r, setup),
        "arena" => FinishArenaBout(r, setup),
        "hunt" => FinishHuntBattle(r, setup),
        "dawn_duel" => FinishDawnDuel(r, setup),
        "smuggle" => FinishSmuggleBattle(r, setup),
        "vigil" => FinishVigilBattle(r, setup),
        "delve" => FinishDelveBattle(r, setup),
        _ => null,
    };
}

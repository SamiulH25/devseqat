using Microsoft.Xna.Framework;

namespace Ironfield;

/// Relic Processions, Playable Night Vigils, Small-Squad Ruin Delves & Named Manhunts (docs/pre-demo/LIVING_WORLD.md LW8 & LW9).
public sealed partial class Campaign
{
    /// Pending site delve or night vigil prompt for the MapScreen modal (UI-transient).
    public Site? ActiveSiteActivity;
    public string SiteActivityKind = ""; // "vigil" or "delve"

    // ---------- LW8: Relic Processions ----------

    void StartPilgrimageGathering(WorldGathering g, Settlement dest)
    {
        var origin = S.Settlements.Where(s => s.Kind == SettlementKind.Town && s != dest && !s.Besieged && !FactionsAtWar(s.Faction, dest.Faction))
            .OrderByDescending(s => Vector2.Distance(s.Pos, dest.Pos)).Take(4).OrderBy(_ => WorldRng.Next(100)).FirstOrDefault();
        if (origin == null) return;
        g.Phase = GatheringPhase.Open;
        g.OpensAt = (float)S.Hours;
        g.EndsAt = (float)S.Hours + 14 * 24f;
        var p = new Party
        {
            Id = S.NextId++, Kind = PartyKind.Caravan, Breed = "pilgrims", Faction = origin.Faction,
            HomeId = origin.Id, GoalSettlement = dest.Id, GatheringId = g.Id,
            Name = $"Relic Procession to {dest.Name}",
            Pos = origin.Pos + new Vector2(2, 2), Goal = dest.Pos, Moving = true,
            Task = "pilgrimage", Gold = 80, Tier = 3,
        };
        string guard = Armies.LineTroop("infantry", 3, origin.Faction);
        p.Companies.Add(NewCompany(guard, "infantry", Scaled(6), 0, origin));
        S.Parties.Add(p);
        g.TargetId = p.Id;
    }

    void UpdatePilgrimageHourly(WorldGathering g)
    {
        var proc = PartyById(g.TargetId);
        var dest = SettlementById(g.SettlementId);
        if (proc == null || proc.Down || dest == null)
        {
            if (g.Phase != GatheringPhase.Resolved)
            {
                g.Phase = GatheringPhase.Resolved;
                g.Summary = $"{g.Title} was scattered on the road before reaching {dest?.Name ?? "the shrine"}.";
                Log(g.Summary, LogLevel.Notable);
                ReleaseGatheringLords(g);
            }
            return;
        }
        proc.Goal = dest.Pos;
        proc.Moving = true;
        if (Vector2.Distance(Player.Pos, proc.Pos) < 18 * Map.Spread) g.PlayerJoined = true;
        if (Vector2.Distance(proc.Pos, dest.Pos) < 4 * Map.Spread || S.Hours >= g.EndsAt)
        {
            proc.Down = true;
            ResolveGathering(g);
        }
    }

    void ResolvePilgrimageGathering(WorldGathering g)
    {
        var dest = SettlementById(g.SettlementId);
        if (dest != null)
        {
            dest.Unrest = Math.Clamp(dest.Unrest - 6, 0, 100);
            S.Provinces[dest.Province].Wildness = MathF.Max(0, S.Provinces[dest.Province].Wildness - 10);
        }
        if (g.PlayerJoined && dest != null && Vector2.Distance(Player.Pos, dest.Pos) < 35 * Map.Spread)
        {
            S.Omen = MathF.Max(0, S.Omen - 15);
            Captain.Corruption = MathF.Max(0, Captain.Corruption - 12);
            Captain.Renown += 12;
            AddBuff("shrine_blessing", 5);
            foreach (var st in Player.Companies.SelectMany(c => c.Stacks)) { st.Men += st.Wounded; st.Wounded = 0; }
            if (S.Orders.FirstOrDefault(o => o.Id == "lily" || o.Id == "ashen") is OrderState ord) ord.Standing = Math.Clamp(ord.Standing + 8, -100, 100);
            Deed($"Escorted {g.Title} safely into {dest.Name}. Wounds mended and Omen lifted.", "sites");
            g.Summary = $"{Me.Name} escorted {g.Title} safely into {dest.Name}.";
        }
        else
        {
            g.Summary = $"{g.Title} reached {dest?.Name ?? "its shrine"} under the Grey Light.";
        }
        Log(g.Summary, LogLevel.Notable);
    }

    // ---------- LW8: Playable Night Vigil (Dawn Survival vs The Unquiet) ----------

    public string? CannotKeepNightVigil(Site site)
    {
        if (site.Kind is not ("shrine" or "battlefield" or "stones")) return "NO SHRINE OR GRAVE FIELD HERE";
        if (!SiteReady(site)) return SiteWait(site);
        if (S.Hours < Captain.WoundedUntil) return "YOU ARE TOO HURT TO KEEP THE WATCH";
        return null;
    }

    /// Build a dusk-to-dawn survival battle against 3 waves of Risen & Draugs until the Grey Light breaks!
    public BattleSetup PrepareNightVigil(Site site, bool solo)
    {
        var myCompanies = new List<Company>();
        if (!solo)
        {
            string troop = PickBestPlayerTroop(false) ?? Armies.LineTroop("infantry", Math.Clamp(2 + Captain.Level / 3, 2, 5), Math.Max(0, Captain.Homeland));
            myCompanies.Add(new Company(troop, 6, Rules.TroopRole(troop), -1, "The Night Watch", 95));
        }

        int skelCount = solo ? 3 : 7;
        int ghoulCount = solo ? 1 : 3;
        var foes = new List<Company>
        {
            new("skeleton", skelCount, "infantry", -1, "Risen Dead", 95),
            new("ghoul", ghoulCount, "infantry", -1, "Barrow Draugs", 95),
        };

        return new BattleSetup
        {
            Seed = Rng.Mix(S.Seed, site.Id, (int)S.Hours, 509),
            EnemyName = $"The Night Vigil at {site.Name}",
            Activity = "vigil",
            ActivityId = site.Id,
            ActivityTag = solo ? "solo" : "band",
            Player = new ArmySpec(solo ? Me.Name : "The Watchers", 0, myCompanies),
            Enemy = new ArmySpec("The Unquiet", 0, foes),
            Options = new BattleOptions
            {
                Cap = 60, Scouted = true, NoRout = true, PlayerOnFoot = true,
                EnemyDamage = Settings.Current.EnemyDamage,
                EnemyLeader = Troops.Get("ghoul").Clone(),
                Ground = TerrainParams.Lists,
                Weather = new Weather(23.5f, 0, 0.35f, Winter), // dark night before dawn
                Palette = new[] { PlayerPalette, 3 },
                PlayerArms = PlayerBanner(),
                ArenaMode = "vigil",
                VigilWaves = 2, // 2 reinforcement waves after opening wave = 3 waves total!
            }.WithCaptain(Captain),
        };
    }

    public BattleReport AutoResolveVigil(Site site, bool solo)
    {
        var setup = PrepareNightVigil(site, solo);
        float odds = Math.Clamp(0.45f + Skill("Arms") / 160f + Captain.AuraTier * 0.1f + (solo ? -0.1f : 0.12f), 0.2f, 0.9f);
        bool won = WorldRng.Chance(odds);
        return FinishVigilBattle(new BattleResult(won ? 0 : 1, 0, new List<CompanyResult>(), won ? LeaderFate.Unhurt : LeaderFate.Wounded, LeaderFate.Slain, 0), setup);
    }

    BattleReport FinishVigilBattle(BattleResult r, BattleSetup setup)
    {
        bool won = r.Winner == 0;
        bool solo = setup.ActivityTag == "solo";
        var site = SiteById(setup.ActivityId);
        var skillsBefore = new Dictionary<string, float>(Captain.Skills);
        Practise("Arms", won ? 3f : 1.5f);
        GainAura(won ? (solo ? 8 : 5) : 2);

        float renown = won ? (solo ? 25 : 14) : 2;
        if (won && site != null)
        {
            S.SiteUntil[site.Id] = (float)S.Hours + 20 * 24f;
            S.Omen = MathF.Max(0, S.Omen - 12);
            Captain.Corruption = MathF.Max(0, Captain.Corruption - 10);
            S.Provinces[site.Province].Wildness = MathF.Max(0, S.Provinces[site.Province].Wildness - 15);
            if (!S.Relic) { S.Relic = true; S.RelicCharges = (int)RelicCharges; }
            else RelicFilled();
            if (solo && Captain.AuraWall) BreakThrough($"You held the solo Night Vigil at {site.Name} until the Grey Light broke.");
            else if (Captain.AuraTier < DuelBreaksBelow) BreakThrough($"You stood the Night Vigil at {site.Name}.");
            foreach (var c in Player.Companies) c.Cohesion = MathF.Min(100, c.Cohesion + 6);
            Deed($"Held the {(solo ? "solo " : "")}Night Vigil at {site.Name} until the Grey Light scattered the dead.", "sites");
            RecordVerse("vigil", site.Name, site.Pos, $"Hold {site.Name} through the long dark until dawn.", "The Unquiet");
        }
        else if (site != null)
        {
            Captain.WoundedUntil = MathF.Max(Captain.WoundedUntil, (float)S.Hours + 48);
            LogYours($"The dead drove you from {site.Name} before dawn.");
        }

        Captain.Renown += renown;
        Report = new BattleReport(won, setup.EnemyName, new List<CompanyReport>(), 0, 0, 0, renown, 0, r.Captain)
        {
            Rises = Skills.Rises(Captain, skillsBefore),
            Aura = TakeAuraNews(),
        };
        return Report;
    }

    // ---------- LW9: Small-Squad Ruin & Barrow Delves ----------

    public string? CannotDelveSite(Site site)
    {
        if (site.Kind is not ("ruin" or "battlefield")) return "NOTHING TO DELVE HERE";
        if (!SiteReady(site)) return SiteWait(site);
        if (S.Hours < Captain.WoundedUntil) return "YOU ARE TOO HURT TO DELVE";
        return null;
    }

    /// Pick which Older-World encounter occupies this ruin/battlefield deterministically ("kobs", "draugs", or "hollow").
    public string DelveKindFor(Site site)
    {
        int h = Math.Abs(Rng.Mix(S.Seed, site.Id, Day / 14, 613)) % 10;
        if (site.Kind == "battlefield") return h < 7 ? "draugs" : "hollow";
        return h < 4 ? "kobs" : h < 8 ? "draugs" : "hollow";
    }

    /// Build a compact small-squad combat delve (Captain + Companions + up to 6 picked Named Men).
    public BattleSetup PrepareRuinDelve(Site site)
    {
        string kind = DelveKindFor(site);
        string myTroop = PickBestPlayerTroop(false) ?? Armies.LineTroop("infantry", Math.Clamp(2 + Captain.Level / 3, 2, 5), Math.Max(0, Captain.Homeland));
        var myCompanies = new List<Company> { new(myTroop, 6, Rules.TroopRole(myTroop), -1, "Your Picked Band", 92) };

        var foes = new List<Company>();
        UnitType foeLeader;
        int foeAura = 0;
        string foeName;
        if (kind == "hollow")
        {
            foeName = $"Hollow Crown Cell of {site.Name}";
            foes.Add(new Company("hollow_squires", 4, "infantry", -1, "Black Squires", 95));
            foeLeader = Troops.Get("hollow_knights").Clone();
            foeAura = Math.Clamp(1 + Captain.AuraTier, 1, 3);
        }
        else if (kind == "draugs")
        {
            foeName = $"Barrow Vault of {site.Name}";
            foes.Add(new Company("skeleton", 6, "infantry", -1, "Vault Risen", 95));
            foes.Add(new Company("ghoul", 4, "infantry", -1, "Vault Draugs", 95));
            foeLeader = Troops.Get("necromancer").Clone();
        }
        else
        {
            foeName = $"Kob Warren of {site.Name}";
            foes.Add(new Company("goblin", 10, "infantry", -1, "Warren Kobs", 80));
            foes.Add(new Company("hobgoblin", 4, "infantry", -1, "Iron-Tooth Hobs", 88));
            foeLeader = Troops.Get("hobgoblin").Clone();
        }

        return new BattleSetup
        {
            Seed = Rng.Mix(S.Seed, site.Id, (int)S.Hours, 641),
            EnemyName = foeName,
            Activity = "delve",
            ActivityId = site.Id,
            ActivityTag = kind,
            Player = new ArmySpec("Delve Party", 0, myCompanies),
            Enemy = new ArmySpec(foeName, 0, foes),
            Options = new BattleOptions
            {
                Cap = 50, Scouted = true, PlayerOnFoot = true,
                EnemyDamage = Settings.Current.EnemyDamage,
                EnemyLeader = foeLeader,
                EnemyAura = foeAura,
                Ground = TerrainParams.Lists,
                Weather = new Weather(kind == "kobs" ? 16 : 21, 0, 0.2f, Winter),
                Palette = new[] { PlayerPalette, 3 },
                PlayerArms = PlayerBanner(),
                ArenaMode = "delve",
            }.WithCaptain(Captain),
        };
    }

    public BattleReport AutoResolveDelve(Site site)
    {
        var setup = PrepareRuinDelve(site);
        bool won = WorldRng.Chance(Math.Clamp(0.55f + Skill("Arms") / 180f, 0.25f, 0.9f));
        return FinishDelveBattle(new BattleResult(won ? 0 : 1, 0, new List<CompanyResult>(), won ? LeaderFate.Unhurt : LeaderFate.Wounded, LeaderFate.Slain, 0), setup);
    }

    BattleReport FinishDelveBattle(BattleResult r, BattleSetup setup)
    {
        bool won = r.Winner == 0;
        var site = SiteById(setup.ActivityId);
        string kind = setup.ActivityTag;
        var skillsBefore = new Dictionary<string, float>(Captain.Skills);
        Practise("Arms", won ? 2.5f : 1.2f);
        Practise("Scouting", won ? 1.5f : 0.8f);

        float coin = 0, renown = won ? (kind == "hollow" ? 22 : 12) : 2;
        string prize = "";
        ItemQuality make = ItemQuality.Fine;
        string mark = "";
        if (won && site != null)
        {
            S.SiteUntil[site.Id] = (float)S.Hours + 25 * 24f;
            coin = kind == "hollow" ? 380 : 220;
            S.Gold += coin;
            prize = SpoilFrom(kind == "hollow" ? 1400 : 900);
            if (prize != "")
            {
                make = kind == "hollow" ? ItemQuality.Masterwork : ItemQuality.Fine;
                mark = MarkFor(Gear.Get(prize).Slot);
                Own(prize, make, mark, $"recovered from {site.Name}, day {Day}", kind == "hollow" ? 4 : 3);
            }
            if (kind == "draugs") S.Goods["grave_dust"] = S.Goods.GetValueOrDefault("grave_dust") + 3;
            else if (kind == "hollow" && Captain.AuraWall) BreakThrough($"You felled a Hollow Crown knight in the ruins of {site.Name}.");
            S.Provinces[site.Province].Wildness = MathF.Max(0, S.Provinces[site.Province].Wildness - 10);
            Deed($"Cleared the {setup.EnemyName} and recovered Older-World spoils (+{coin:0}c).", "sites");
        }
        else if (site != null)
        {
            Captain.WoundedUntil = MathF.Max(Captain.WoundedUntil, (float)S.Hours + 36);
            LogYours($"You retreat from {site.Name} with bruised men.");
        }

        Captain.Renown += renown;
        Report = new BattleReport(won, setup.EnemyName, new List<CompanyReport>(), coin, 0, 0, renown, 0, r.Captain, prize)
        {
            Rises = Skills.Rises(Captain, skillsBefore),
            Aura = TakeAuraNews(),
            SpoilMake = make, SpoilTier = kind == "hollow" ? 4 : 3,
            SpoilMark = mark,
        };
        return Report;
    }
}

using Microsoft.Xna.Framework;

namespace Ironfield;

/// `dotnet run -- --selftest`: formation math, mechanic scenarios, and full headless battles that must reach a result.
public static partial class SelfTest
{
    /// Every test, in the order a serial run takes them. `Animation` stays last: it builds battles, and the sim draws from shared counters.
    static readonly Action[] Tests =
    {
        LabMetrics, RenderMath, PerfStatsTracksLatency,
        KeepsDistance, ArchersSkirmish, RingRoundCaptain, SeverAndRagdoll, Slots, UiScaling, ProseCase, UrgeLunges, Charge, Javelins, CavalryCycleCharge, CavalryBalance, LineScreensBows, HorseByWeight, KeepsDeployedFormation, Flanks, Parry, BlowsShown, FightsRead, EdgeLeadsBlow, MotionFollowsFight, BodyHasWeight, RigRagdolls, FirstPersonHands, ImmersionFeels, SimViewConfigWorks, LodFollowsFrameRate, HorseDown, ShieldsLead, Ground, HoldFire, TroopTree, UpgradeTreeVisibility, UpgradeNeverWorse, HigherTierWins, TierGap, TierMatrix, TierLadder, StylesByTier, SweepHitsBeside, KnockThrowsBack, ThrustThrough, CrushBeatsShields, PlungingShot, StylesOnlyAdd, EffectsValidate, PassivesByTier, PassivesBite, Doctrines, SignaturesBite, OrderPowers, AuraReachesCompanies, AuraKnights, SkarWays, EyrieWays, HollowFlame, PassivesOnlyAdd, AbilitiesValidate, MagesByTier, SpellWarns, MageWill, RouseBuffs, MistCoversArrows, FireNeedsDry, HorseHuntsMages, MagesHelp, StandingEffectsCarry, RitesWork, SuperMages, CastOnOrder, SpellbookCarries, SpellbookByTier, CircleMaster, MistHides, WardBreaksCast, SpectacleBeat, MagesInTheWorld, ArcanaCensus, WellsFromSites, TideFeedsOffers, TideShared, Overreach, CourtMage, UnweaveBreaks, SpellsBite, WorkingsBite, WorkingsRemembered, OmenTeeth, AuraIsKnown, CompanionGrows, HoldTheLine, EnemyChampions, CompanionLeaves, CompanionsTalk, CompanionsHaveReasons, CompanionsServe, CampMemorial, NotablePosts, Sprites, SpritesBaked, TroopVariety, BigBattle, SpearsStopHorse, CampaignMap, BanditsNearPlayer, VillagesBurn, PloysBite, MilestonesAndRankedWork, CampaignPersistence, LogLevels, StableMix, SaveMidRun, ReportMatchesRecord, CampaignRun, Progression, CampPromotion, CastleMuster, VillagesFeedCastle, CaravansTownToTown, Economy, Bridge, RiverRoadGivesBridge, RainMakesMud, DefenderChoosesGround, SameSpotSameField, AutoResolveGroundEdge, EncounterForecast, Calibration, LordsFightAsTheyAre, SiegeBattle, EnginesValidate, EngineShoots, EngineOrders, MannedEngine, EngineNeedsCrew, StoneSplashes, EngineBreaksGate, SectionsAndBreaches, TrebuchetBreaches, RamAtGate, TowerDocks, WallEnginesShoot, SiegeCaptureAndTimeout, SiegeCampaignWorks, SiegeLaddersStairsAndHorse, FieldEngines, HorseRidesForEngines, SiegeCamp, CompanyTrain, Formations, HorseFollowsRider, CaptainCombat, CaptainKit, SkillBouts, AuraBlade, AuraArmour, AuraBound, AuraPool, BlessingFeedsAura, CurseOnCaptain, BladeBreaksCast, ValourDeeds, TheUnderlain, RelicRaised, BreakInBattle, ClashRing, TranscendentLight, AuraGrows, OrdersOnMap, OrderLicence, OrderJobs, CoreAndTrials, AwakeningByDeeds, PathsGrow, PresenceShakes, ChampionsUseAura, OrderPolitics, BlackFlame, FlameTakesYou, OwnOrderFounded, DuelFight, BattleGoals, BannerAndLastStand, BannerDesigns, Liveries, BannersInCampaign, BanditKings, StandardsFought, StandardDeeds, RangedRoles, FatigueAndSupply, Generals, Rivers, GoesToFord, FilesThroughGap, RoundTheNearFence, OutOfTheYard, FlowCacheBound, ChargeFindsCaptain, EnemySeesCaptain, EnemyHuntsCaptain, CaptainKeepsGuard, BowLaysToMark, MountedArcheryAndSpearArc, HoldsTheCrest, HorseAvoidsBadGround, TakesTheFord, GroundForThePlayer, Stakes, Pathfinder, GroundLayer, GroundMoves, GroundFights, FieldsSound, Layouts, HedgesAndBridges, EveryLayoutResolves, SightAndCover, CampaignWar, RefuseOldSave, SaveFolders, Stacks, RollEarnsNames, FallenRemembered, BannerHonours, FameDraws, RetireAndSucceed, BuryNamed, Cultures, Characters, SkillTree, Armoury, WeaponRecipes, TroopKits, QadirKits, GearItems, WeaponPools, WeaponTiers, ShootersMatter, InventoryActions, GearSources, CompanyStorage, RegionalArmourers, MenHaveFaces, MenHaveNatures, CursorsBuild, KeysLabelled, WingsAndSpread, MenHaveTies, RollChoices, CampKnowsMood, CampEvents, CampTalk, CampModels, BookOfTheFallen, GravesOnTheMap, CaptainCanDie, NamedMenAffectBattle, MoveMenBetween, Duels, RidingAndBowcraft, PerkTiers, SkillRises, LastingWounds, CaptainTraits, HouseholdGuard, RankRewards, StartingRoad, CharacterCreator, Physiques, BalanceMatchesData, HorsesCostGold, GoodsSell, LordArmies, NobleBirth, NobleRecruits, HousesAndKin, PortraitsVary, TalkBondsWants, AudienceFavours, Career, PeerageLadder, LordSheets, LeadersAreTheirOwn, OwnOrderDesigned, LordsTakeTheField, AncestralSeats, LandlessHonours, HeirTakesCommand, CourtOffices, SecretsAndLeverage, PilotCareer, FreeCrown, FiefLife, WarAndPeace, EventsAndQuests, StackBattle, NamedMenFight, AutoResolveNamedMen, PullBack, NamedInTheFight, ReplayCaptain, ReplayExact, FoldCompanies, ShieldDamageAndBreak, RunsThemDown, AdvanceSteps, RelieveAndSplit, QueuedAndStanding, AlertsRaise, DeploymentMemory, ScaleBattle, DivisionGoals, OfficerSkill, AiOnPosts, SkirmishersRead, HoldsRanks, ArmourByKind, BlowsSoundTrue, ArmourByRegion, ContactLands, ContactReach, ContactBlocks, ContactWeight, ContactShapes, SwingPace, MeleeLasts, MarchesInFormation, RecklessCharge, RearRanksWait, StepsUp, FightsItsTarget, FrontRankDuels, LeviesLoseRanks, TierWins, PartsByCompany, RefusesFlank, VeteransWrap, ElitePincer, Reforms, HorseRegroup, BowsFallBack, MusterGrade, MightWeighsDrill, Holdouts, HoldoutMix, GoblinBattle, Wolves, Trolls, BeastsWeighed, TrollsAbroad, PlayerCreatures, WolfRiders, Undead, UndeadAbroad, MonsterLeaders, SpiderVenom, BearRage, WyvernFlight, MonstersAbroad, WildnessAndLairs, WildRosterAndHunts, LegendaryAndCrisis, WorldNames, Sites, MapIndexMatches, CacheStaysSmall, HomeGround, ArchersDraw, NoShotThroughHills, ThrownGear, GunshotShakes, PackBeastCrew, PackBeastsKeepApart, GarrisonOrders, BandsMixed, WorldDesignReads, DesignedMap, ReliefRaised, CliffsBar, MarchesKeepToLand, MendedMapIsDry, MarchTakesMinutes, RoadsideStops, FieldsApart, MapDressed, PlacesPlanned, TownsLaidOut, VillagesLaidOut, PlacesShowState, FieldsStyled, ShipTravel, NewLands, RiverWithinExact, MarchRoutes, RealmsFromData, ClimatesAndRidges, SevenRealms, SoundsMade, VoiceBankAndSpeech, FilmVoiced, VoicesForLife, BattleBarksAndParley, MapMusicSteady, BedFollows, CombatCuesEmitted, CreatureAndMagicCues, RealmTempers, Roads, Quests, QuestsListed, TownLife, EventSpread, EventsValidate, EventPacing, EventOddsMatch, EventChains, EventNeedsAndCosts, StoryRuns, FamilyAtStart, SetPieceBreather, SetPieceVillage, RatingMaths, Polish, ResolveBattles, Animation, PlaytestHarness, FirstCampaignTutorial, FirstFightLessons, LiveSkirmishes, FightAloneDeniesAllies, LegendsSystem, CombatReworkCR2, CombatReworkCR3CR4, DuelAISpacing, MovementMountedAndRanged, Pillar3CombatFeel, Pillar4BattlefieldPresence, LivingWorldGatherings, LivingWorldTournaments, LivingWorldArenaAndDice, LivingWorldHuntsFeastsFairsVigils, UnifiedMarketAndLoot,
    };

    public static void Run()
    {
        RunNames(Tests.Select(t => t.Method.Name).ToList());
    }

    /// Formation slots: the front rank centred, a drawn line facing its target.
    static void Slots()
    {
        var s = new Squad("t", 0) { Anchor = Vector2.Zero, Front = Vector2.UnitY, Columns = 4 };
        Check(Vector2.Distance(s.Slot(0, 8) + s.Slot(3, 8), Vector2.Zero) < 1e-4f, "front rank centred on anchor");
        Check(s.Slot(4, 8).Y < 0, "second rank behind the front");
        s.SetLine(new(-5, 10), new(5, 10), new(0, 20));
        Check(s.Front.Y > 0.99f && s.Anchor == new Vector2(0, 10), "drawn line faces the target side");
        s.SetLine(new(-5, 10), new(5, 10), new(0, 0));
        Check(s.Front.Y < -0.99f, "drawn line flips to face a target behind it");
    }

    /// Whole battles, the default armies and campaign-style ones at every level, fight to a result.
    static void ResolveBattles()
    {

        for (int seed = 1; seed <= 3; seed++)
        {
            var b = new Battle(seed);
            for (int step = 0; b.Winner < 0 && step < 60 * 600; step++) b.Update(1 / 60f);
            Check(b.Winner >= 0, $"battle {seed} resolves within 10 minutes");
            Console.WriteLine($"battle {seed}: team {b.Winner} won after {b.Time:0}s, {b.Units.Count(u => u.Dead)} dead, "
                + $"{b.Units.Count(u => u.Fled)} fled, {b.DeadHorses.Count} horses lost");
        }
        // Campaign-style armies at every level (both sides upgraded unevenly) still fight to a result.
        for (int level = 1; level <= 4; level++)
        {
            var rng = new Random(level);
            var b = new Battle(level, Armies.Random(rng, level, 0), Armies.Random(rng, level, 1));
            for (int step = 0; b.Winner < 0 && step < 60 * 600; step++) b.Update(1 / 60f);
            Check(b.Winner >= 0, $"level {level} battle resolves");
            Console.WriteLine($"level {level}: {string.Join(", ", b.Armies[0]!.Companies.Select(c => $"{c.Count} {Troops.Get(c.Troop).Name}"))}"
                + $" vs {string.Join(", ", b.Armies[1]!.Companies.Select(c => $"{c.Count} {Troops.Get(c.Troop).Name}"))}: team {b.Winner} won after {b.Time:0}s");
        }
    }

    public static void RunOne(string name)
    {
        var m = typeof(SelfTest).GetMethod(name, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public)
            ?? throw new ArgumentException("no test named " + name);
        m.Invoke(null, null);
        Console.WriteLine(name + " ok");
    }

    static Unit Lancer(Battle b)
    {
        var cav = b.AddSquad(0, UnitType.Lancer, 1, new(0, -25), 1, Vector2.UnitY);
        cav.Order = Order.Charge;
        var l = cav.Units[0];
        l.Speed = l.Horse!.Gallop;
        return l;
    }

    static void Run(Battle b, float seconds) { for (int i = 0; i < seconds * 60; i++) b.Update(1 / 60f); }

    static ArmySpec Scaled(ArmySpec a, float k, int idBase) =>
        a with { Companies = a.Companies.Select((c, i) => c with { Count = (int)(c.Count * k), Id = idBase + i }).ToList() };

    static Character MakeWanderer(Campaign c, Settlement t)
    {
        var w = new Character { Id = c.S.NextId++, Kind = "wanderer", Name = "Test Wanderer", Culture = t.Culture, Role = "Steward", AtSettlement = t.Id };
        c.S.Characters.Add(w);
        return w;
    }

    /// Let whole days pass on the map, brushing aside encounters and arrivals (Tick stops for them).
    static void Days(Campaign c, int days)
    {
        double until = c.S.Hours + days * 24;
        while (c.S.Hours < until - 1e-3)
        {
            c.Tick((float)Math.Min(1, until - c.S.Hours));
            if (c.Encounter != null) c.Encounter.Cooldown = 3; // let it pass by
            c.Encounter = null;
            c.Arrived = null;
        }
    }

    static ArmySpec Ids(ArmySpec a, int idBase) => a with { Companies = a.Companies.Select((c, i) => c with { Id = idBase + i }).ToList() };

    static void Check(bool ok, string what)
    {
        if (!ok) throw new Exception("selftest failed: " + what);
    }
}

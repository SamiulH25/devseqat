using Microsoft.Xna.Framework;

namespace Ironfield;

/// Grand Feasts, Tings & Realm Councils (docs/pre-demo/LIVING_WORLD.md LW6).
/// Gathers 4-8 lords into the 3D painted Audience Hall (MapScreen.Audience.Hall.cs) with Feast actions & Dawn Duels.
public sealed partial class Campaign
{
    public const int HostFeastCost = 450, FeastGiftCost = 180;

    /// Recite one of your real Legend Verses (Legends.cs) before the gathered court.
    public string? ReciteFeastDeeds(WorldGathering g, LegendVerse? verse = null)
    {
        if (g.Kind != GatheringKind.Feast || g.Phase != GatheringPhase.Open) return "NO FEAST IS OPEN";
        if (g.FeastDeedsDone) return "YOU HAVE ALREADY SPOKEN BEFORE THE HALL";
        var host = SettlementById(g.SettlementId)!;
        var audience = HallFolk(host).Where(c => c.Kind == "lord" && !c.Dead).ToList();
        g.FeastDeedsDone = true;

        var v = verse ?? S.Verses.LastOrDefault();
        float renown = v != null ? 8 : 3;
        int impressed = 0;
        foreach (var l in audience)
        {
            float delta = v == null ? 2 : v.Id switch
            {
                "duelist" or "tourney" => l.Traits.Contains("Honourable") || l.Traits.Contains("Proud") ? 8 : 4,
                "hunter" => l.Traits.Contains("Reckless") || Factions.PeopleOf(l.Culture) == "northern" ? 8 : 4,
                _ => v.Pillar == "WAR" && l.Traits.Contains("Ambitious") ? 8 : 5,
            };
            Remember(l, Me, v != null ? $"heard your tale at {g.Title}" : $"spoke well at {g.Title}", delta);
            if (delta >= 6) impressed++;
        }
        Captain.Renown += renown;
        AudioEngine.Current?.Play(Cue.FeastToast, 0.8f);
        LogYours(v != null
            ? $"You recite '{v.Line}' at {g.Title}. {impressed} lords raise their cups (+{renown:0} renown)."
            : $"You toast the hall at {g.Title} (+{renown:0} renown).");
        return null;
    }

    /// Present gifts / spoils to the host House at a Grand Feast for realm standing & courtship boost.
    public string? GiftAtFeast(WorldGathering g)
    {
        if (g.Kind != GatheringKind.Feast || g.Phase != GatheringPhase.Open) return "NO FEAST IS OPEN";
        if (g.FeastGiftDone) return "YOU HAVE ALREADY PRESENTED GIFTS";
        if (S.Gold < FeastGiftCost) return $"NEEDS {FeastGiftCost} CROWNS";
        var host = SettlementById(g.SettlementId)!;
        S.Gold -= FeastGiftCost;
        g.FeastGiftDone = true;

        var folk = HallFolk(host);
        foreach (var ch in folk)
        {
            Remember(ch, Me, $"gave generous gifts at {g.Title}", ch.Kind == "kin" ? 10 : 6);
            if (ch.Kind == "kin" && ch.Courted > 0 && ch.Courted < 3) ch.Courted++;
        }
        AddBuff("feasted", 4);
        AudioEngine.Current?.Play(Cue.Coin, 0.7f);
        LogYours($"You present silver and fine wine at {g.Title}. The hall warms to your banner.");
        return null;
    }

    /// Throw down the glove to a lord present at a Grand Feast -> formal Dawn Duel outside the walls!
    public string? CannotChallengeFeastDuel(WorldGathering g, Character lord)
    {
        if (g.Kind != GatheringKind.Feast || g.Phase != GatheringPhase.Open) return "NO FEAST IS OPEN";
        if (S.Hours < Captain.WoundedUntil) return "YOU ARE TOO HURT TO DUEL";
        if (lord.Dead || lord.Kind != "lord") return "ONLY A LORD ANSWERS A COURT CHALLENGE";
        if (lord.Traits.Contains("Cautious")) return $"{lord.Name.ToUpperInvariant()} REFUSES TO DUEL AT A FEAST";
        return null;
    }

    public BattleSetup PrepareDawnDuel(WorldGathering g, Character lord)
    {
        var lp = PartyOfChar(lord);
        var champ = lp != null ? LordChampion(lp) : Troops.Get("captain").Clone();
        int mePal = PlayerPalette, foePal = Style.PaletteOf(Math.Max(0, lord.Faction));
        if (foePal == mePal) foePal = 3;
        return new BattleSetup
        {
            Seed = Rng.Mix(S.Seed, g.Id, lord.Id, 307),
            EnemyName = $"{lord.Name} (Dawn Duel)",
            Activity = "dawn_duel",
            ActivityId = g.Id,
            ActivityTag = lord.Id.ToString(),
            Player = new ArmySpec(Me.Name, 0, new List<Company>()),
            Enemy = new ArmySpec(lord.Name, 0, new List<Company>()),
            Options = new BattleOptions
            {
                Duel = true, Tournament = true, NoRout = true, Cap = 10, Scouted = true,
                EnemyLeader = champ,
                EnemyVoice = VoiceProfile.ForCharacter(lord),
                EnemyAura = lp != null ? ChampionAura(lp) : lord.Aura,
                EnemyForms = lp != null ? ChampionFormsOf(lp) : Array.Empty<string>(),
                EnemyArms = lp != null ? ArmsOf(lp) : null,
                PlayerArms = PlayerBanner(),
                EnemyDamage = Settings.Current.EnemyDamage,
                Ground = TerrainParams.Lists,
                Weather = new Weather(6.5f, 0, 0.25f, Winter), // cold dawn mist
                Palette = new[] { mePal, foePal },
                ArenaMode = "lists",
            }.WithCaptain(Captain),
        };
    }

    BattleReport FinishDawnDuel(BattleResult r, BattleSetup setup)
    {
        bool won = r.Winner == 0;
        int lid = int.TryParse(setup.ActivityTag, out int id) ? id : -1;
        var lord = S.Characters.FirstOrDefault(c => c.Id == lid);
        var skillsBefore = new Dictionary<string, float>(Captain.Skills);
        Practise("Arms", (won ? 2.5f : 1.2f) + (r.Parries + r.Ripostes) * 0.15f);
        float renown = won ? 16 : 2;
        Captain.Renown += renown;
        if (won && lord != null)
        {
            Owe(lord, 1);
            Remember(lord, Me, "bested me in a dawn duel before the court", lord.Traits.Contains("Honourable") ? 6 : -10);
            Deed($"Bested {lord.Name} in a dawn duel before the court.", "duels");
        }
        else if (lord != null)
        {
            Captain.WoundedUntil = MathF.Max(Captain.WoundedUntil, (float)S.Hours + 36);
            LogYours($"{lord.Name} gets the better of you at dawn.");
        }
        Report = new BattleReport(won, setup.EnemyName, new List<CompanyReport>(), 0, 0, 0, renown, 0, won ? LeaderFate.Unhurt : LeaderFate.Wounded)
        {
            Rises = Skills.Rises(Captain, skillsBefore),
        };
        return Report;
    }

    /// Host a Grand Feast in one of your own fiefs (town or castle).
    public string? HostFeast(Settlement fief)
    {
        if (fief.Owner != Player.Id || fief.Kind == SettlementKind.Village) return "ONLY AT YOUR OWN TOWN OR CASTLE";
        if (fief.Besieged) return "NOT WHILE BESIEGED";
        if (GatheringAt(fief) != null) return "A GATHERING IS ALREADY SCHEDULED HERE";
        if (S.Gold < HostFeastCost) return $"NEEDS {HostFeastCost} CROWNS";
        S.Gold -= HostFeastCost;
        fief.Unrest = Math.Clamp(fief.Unrest - 8, 0, 100);
        SpawnWorldGathering(GatheringKind.Feast, fief, playerHosted: true);
        AudioEngine.Current?.Play(Cue.FeastToast, 0.85f);
        return null;
    }

    /// Headless resolution of a Feast / Ting / Council: attending lords warm to each other and boost host prosperity.
    void ResolveFeastGathering(WorldGathering g)
    {
        var host = SettlementById(g.SettlementId);
        if (host != null) host.Unrest = Math.Clamp(host.Unrest - 5, 0, 100);
        var lords = g.ArrivedLords.Concat(g.AttendingLords).Distinct()
            .Select(PartyById).Where(p => p != null && !p.Down).Select(p => CharacterOf(p!)).Where(c => c != null).Cast<Character>().ToList();
        for (int i = 0; i < lords.Count; i++)
            for (int j = i + 1; j < lords.Count; j++)
                lords[i].Opinion[lords[j].Id] = Math.Clamp(lords[i].Opinion.GetValueOrDefault(lords[j].Id) + 3, -100, 100);
        if (g.PlayerHosted)
            foreach (var l in lords) Remember(l, Me, $"hosted us at {g.Title}", 8);
        g.Summary = $"{g.Title} at {host?.Name ?? "the hall"} concluded with {lords.Count} lords in attendance.";
        Log(g.Summary, LogLevel.Notable);
    }
}

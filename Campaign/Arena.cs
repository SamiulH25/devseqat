using Microsoft.Xna.Framework;

namespace Ironfield;

/// One session of the tavern dice game "Crowns & Bones" (docs/pre-demo/LIVING_WORLD.md LW4).
public sealed class DiceGame
{
    public int SettlementId;
    public string Opponent = "Taproom Regular", OpponentKind = "regular", HouseRule = "", Culture = "";
    public int OpponentCharId = -1;
    public int Stake, Pot, Round;          // 0..2 (best of 3)
    public int MyWins, OppWins;
    public int[] MyDice = new int[3], OppDice = new int[3];
    public bool[] Hold = new bool[3];
    public bool Rolled, RerollUsed, Raised, Done, Won;
    public string LastLine = "";
}

/// Always-available town life: Practice Yard / Arena bouts and Crowns & Bones tavern dice (LW4).
public sealed partial class Campaign
{
    public const int PitBrawlPurseBase = 45, PitCooldownHours = 24;
    /// Active tavern dice session (UI-transient, not saved).
    public DiceGame? ActiveDice;

    public bool ArenaPaidReady(Settlement s) => S.ArenaPaidAt.GetValueOrDefault(s.Id) <= S.Hours;

    public string? CannotEnterArena(Settlement s, bool paid)
    {
        if (s.Kind == SettlementKind.Village) return "ONLY IN A TOWN OR CASTLE YARD";
        if (Refuses(s)) return "THIS PLACE REFUSES YOUR BANNER";
        if (S.Hours < Captain.WoundedUntil) return "YOU ARE TOO HURT TO SPAR";
        if (paid && !ArenaPaidReady(s)) return "THE YARD MASTER HAS NO MORE PURSES TODAY";
        return null;
    }

    /// Build a playable zero-death Practice Arena bout:
    /// mode = "spar" (companion/sergeant 1v1), "brawl" (1v3 paid pit fight), "archery" (bow duel), or "signature": the bout
    /// this people's yard alone holds (ArenaDef).
    public BattleSetup PrepareArenaBout(Settlement s, string mode, int partnerCharId = -1)
    {
        string people = Factions.PeopleOf(s.Culture);
        var yard = ArenaDef.Of(people);
        var sig = mode == "signature" ? yard : null;
        bool mounted = sig?.Mounted == true;
        bool archery = mode == "archery" || sig?.Archery == true;
        bool brawl = mode == "brawl";
        var partner = partnerCharId >= 0 ? S.Characters.FirstOrDefault(c => c.Id == partnerCharId) : null;

        var foeLeader = Troops.Get("captain").Clone();
        int up = partner != null ? Math.Clamp(partner.Level / 2, 0, 4) : Math.Clamp(1 + Captain.Level / 3, 1, 4);
        foeLeader.MaxHp += 8 * up;
        foeLeader.Damage += 1.5f * up;
        foeLeader.Armor += up;
        foeLeader.Mount = mounted ? Troops.Get("brevon_lancers").Mount : null;
        if (sig?.NoShield == true) foeLeader.Look = foeLeader.Look with { Shield = "none" };
        if (archery)
        {
            var bow = Troops.Get("longbowmen");
            foeLeader.Range = bow.Range; foeLeader.Ammo = 24; foeLeader.Damage = bow.Damage; foeLeader.Reload = bow.Reload;
            foeLeader.Look = foeLeader.Look with { Weapon = "longbow", Shield = "none" };
        }

        var enemies = new List<Company>();
        if (brawl)
        {
            string troop = Armies.LineTroop("infantry", Math.Clamp(2 + Captain.Level / 3, 2, 4), Math.Max(0, s.Faction));
            enemies.Add(new Company(troop, 2, "infantry", -1, "Yard Pit Fighters", 85));
        }

        var mine = new List<Company>();
        if (sig is { Foes: > 1 } or { Allies: > 0 })
        {
            string troop = Armies.LineTroop("infantry", Math.Clamp(2 + Captain.Level / 3, 2, 4), Math.Max(0, s.Faction));
            if (sig.Foes > 1) enemies.Add(new Company(troop, sig.Foes - 1, "infantry", -1, "Yard Fighters", 85));
            if (sig.Allies > 0) mine.Add(new Company(troop, sig.Allies, "infantry", -1, "Your Side", 90));
        }

        int mePal = PlayerPalette, foePal = Style.PaletteOf(s.Faction);
        if (foePal == mePal) foePal = 3;

        var opts = new BattleOptions
        {
            Tournament = true,
            Duel = !brawl, // a signature bout of several a side still lines up face to face (SetupDuel)
            DuelMounted = mounted,
            NoRout = true,
            Cap = 20,
            Scouted = true,
            PlayerOnFoot = !mounted,
            EnemyLeader = foeLeader,
            EnemyVoice = partner != null ? VoiceProfile.ForCharacter(partner) : null,
            EnemyDamage = Settings.Current.EnemyDamage,
            Ground = TerrainParams.Lists with { Look = yard.Look },
            Weather = new Weather(13),
            Palette = new[] { mePal, foePal },
            ArenaMode = mounted && !archery ? "joust" : archery ? "archery" : "lists",
            ArenaPeople = people,
            RingRadius = sig?.Ring ?? 0, SquareRing = sig?.SquareRing ?? false, YieldBelow = sig?.YieldBelow ?? 0, SunSap = sig?.SunSap ?? 0,
        }.WithCaptain(Captain);

        if (mounted) { opts.PlayerMount ??= Mount.Courser; opts.PlayerOnFoot = false; } // a horse is lent for the tilt
        if (sig?.NoShield == true && opts.PlayerType != null) { opts.PlayerType = opts.PlayerType.Clone(); opts.PlayerType.Look = opts.PlayerType.Look with { Shield = "none" }; }
        if (archery && opts.PlayerType != null && opts.PlayerType.Range <= 0)
        {
            var bow = Troops.Get("longbowmen");
            opts.PlayerType = opts.PlayerType.Clone();
            opts.PlayerType.Range = bow.Range; opts.PlayerType.Ammo = 24; opts.PlayerType.Damage = MathF.Max(18, bow.Damage); opts.PlayerType.Reload = bow.Reload;
            opts.PlayerType.Look = opts.PlayerType.Look with { Weapon = "longbow", Shield = "none" };
        }

        string label = mode switch
        {
            "spar" => partner != null ? $"Sparring {partner.Name}" : $"Yard Master of {s.Name}",
            "signature" => $"{Cased(yard.Bout)} at {s.Name}",
            "archery" => $"Archery Bout at {s.Name}",
            _ => $"Pit Brawl at {s.Name}",
        };
        return new BattleSetup
        {
            Seed = Rng.Mix(S.Seed, (int)(S.Hours * 4), s.Id, Rng.Of(mode)),
            EnemyName = label,
            Activity = "arena",
            ActivityId = s.Id,
            ActivityTag = partner != null ? $"{mode}:{partner.Id}" : mode,
            Player = new ArmySpec(Me.Name, 0, mine),
            Enemy = new ArmySpec(label, 0, enemies),
            Options = opts,
        };
    }

    static string Cased(string caps) => System.Globalization.CultureInfo.InvariantCulture.TextInfo.ToTitleCase(caps.ToLowerInvariant());

    /// The skill a bout in this place trains and is judged by.
    static string BoutSkill(Settlement? s, string mode) =>
        mode == "archery" ? "Bowcraft" : mode == "signature" && s != null ? ArenaDef.Of(Factions.PeopleOf(s.Culture)).Skill : "Arms";

    /// Headless resolve for practice arena bouts (tests & quick training).
    public BattleReport AutoResolveArena(Settlement s, string mode, int partnerCharId = -1)
    {
        var setup = PrepareArenaBout(s, mode, partnerCharId);
        float stat = Skill(BoutSkill(s, mode));
        bool won = WorldRng.Chance(Math.Clamp(0.45f + stat / 140f, 0.2f, 0.85f));
        return FinishArenaBout(new BattleResult(won ? 0 : 1, 0, new List<CompanyResult>(), LeaderFate.Unhurt, LeaderFate.Unhurt, 0), setup);
    }

    BattleReport FinishArenaBout(BattleResult r, BattleSetup setup)
    {
        bool won = r.Winner == 0;
        string[] parts = setup.ActivityTag.Split(':');
        string mode = parts[0];
        int partnerId = parts.Length > 1 && int.TryParse(parts[1], out int pid) ? pid : -1;
        var s = SettlementById(setup.ActivityId);
        var skillsBefore = new Dictionary<string, float>(Captain.Skills);

        string skill = BoutSkill(s, mode);
        if (skill != "Arms") Practise(skill, won ? 3.0f : 1.5f);
        else Practise("Arms", (won ? 2.5f : 1.2f) + (r.Parries + r.Ripostes) * 0.15f);

        float coin = 0, renown = 0;
        if (mode == "brawl" && s != null)
        {
            S.ArenaPaidAt[s.Id] = (float)S.Hours + PitCooldownHours;
            if (won)
            {
                coin = MathF.Round(PitBrawlPurseBase + s.Prosperity * 0.75f);
                S.Gold += coin;
                renown = 3;
                Captain.Renown += renown;
                LogYours($"You win the yard pit brawl at {s.Name} (+{coin:0}c).");
            }
            else LogYours($"You take a hard tumble in the pit at {s.Name}, none the worse for wear.");
        }
        else if (mode == "spar" && partnerId >= 0 && S.Characters.FirstOrDefault(c => c.Id == partnerId) is Character comp)
        {
            Closer(comp, 3);
            Stir(comp, 2);
            GainXp(comp, 2);
            LogYours($"You spar with {comp.Name} in the yard. Both of you leave sharper.");
        }
        else if (s != null)
        {
            S.ArenaPaidAt[s.Id] = (float)S.Hours + PitCooldownHours;
            if (won) { coin = 35; S.Gold += coin; renown = 1; Captain.Renown += renown; }
            LogYours($"You finish {(mode == "signature" ? ArenaDef.Of(Factions.PeopleOf(s.Culture)).Bout.ToLowerInvariant() : "an archery bout")} at {s.Name}.");
        }

        Report = new BattleReport(won, setup.EnemyName, new List<CompanyReport>(), coin, 0, 0, renown, 0, LeaderFate.Unhurt)
        {
            Rises = Skills.Rises(Captain, skillsBefore),
        };
        return Report;
    }

    // ---------- Crowns & Bones (Tavern Dice) ----------

    public static string DiceRuleName(string people) => people switch
    {
        "azure" => "Abbot's Pair (double 6s +1 bonus)",
        "northern" => "Oar-Cast (triples win double pot)",
        "league" => "Doge's Ledger (ties refund half stake)",
        "southern" => "Sun-Roll (sum of 15+ beats any pair)",
        _ => "Camp Rules (Crowns > Knights > Levies)",
    };

    public string? StartDiceGame(Settlement s, string opponentKind, int stake, Character? lord = null)
    {
        if (s.Kind != SettlementKind.Town) return "ONLY IN A TOWN TAVERN";
        if (stake <= 0) return "STAKE MUST BE POSITIVE";
        if (S.Gold < stake) return $"NEEDS {stake} CROWNS";
        string people = Factions.PeopleOf(s.Culture);
        S.Gold -= stake;
        ActiveDice = new DiceGame
        {
            SettlementId = s.Id,
            OpponentKind = opponentKind,
            Opponent = lord != null ? lord.Name : opponentKind == "merchant" ? "Travelling Factor" : "Taproom Regular",
            OpponentCharId = lord?.Id ?? -1,
            Culture = people,
            HouseRule = DiceRuleName(people),
            Stake = stake,
            Pot = stake * 2,
            LastLine = "Roll your three bones.",
        };
        AudioEngine.Current?.Play(Cue.Coin, 0.55f);
        return null;
    }

    public void DiceRoll()
    {
        var d = ActiveDice;
        if (d == null || d.Done) return;
        var wr = WorldRng;
        if (!d.Rolled)
        {
            for (int i = 0; i < 3; i++) { d.MyDice[i] = 1 + wr.Next(6); d.Hold[i] = false; }
            for (int i = 0; i < 3; i++) d.OppDice[i] = 1 + wr.Next(6);
            d.Rolled = true;
            d.RerollUsed = false;
            d.LastLine = $"You cast {d.MyDice[0]}-{d.MyDice[1]}-{d.MyDice[2]}. Hold dice and reroll once, or STAND.";
        }
        else if (!d.RerollUsed)
        {
            for (int i = 0; i < 3; i++) if (!d.Hold[i]) d.MyDice[i] = 1 + wr.Next(6);
            d.RerollUsed = true;
            d.LastLine = $"Reroll: {d.MyDice[0]}-{d.MyDice[1]}-{d.MyDice[2]}. Raise or STAND.";
        }
        AudioEngine.Current?.Play(Cue.Click, 0.7f);
    }

    public string? DiceRaise()
    {
        var d = ActiveDice;
        if (d == null || d.Done || !d.Rolled || d.Raised) return "CANNOT RAISE NOW";
        int add = d.Stake / 2;
        if (add <= 0 || S.Gold < add) return $"NEEDS {add} CROWNS";
        S.Gold -= add;
        d.Pot += add * 2;
        d.Raised = true;
        d.LastLine = $"You push {add}c more into the pot ({d.Pot}c).";
        AudioEngine.Current?.Play(Cue.Coin, 0.65f);
        return null;
    }

    /// Score a 3-dice hand: Triples (Crowns) > Pairs (Knights) > Sum (Levies), with cultural house rules.
    public static (int Score, string Label) ScoreDiceHand(int[] dice, string culture)
    {
        int a = dice[0], b = dice[1], c = dice[2];
        int sum = a + b + c;
        if (a == b && b == c) return (300 + a * 10, $"CROWNS ({a}s)");
        if (culture == "southern" && sum >= 15) return (280 + sum, $"SUN-ROLL ({sum})");
        if (a == b || b == c || a == c)
        {
            int pair = a == b ? a : b == c ? b : a;
            int bonus = culture == "azure" && pair == 6 ? 25 : 0;
            return (100 + pair * 15 + sum + bonus, $"KNIGHTS ({pair}s)");
        }
        return (sum, $"LEVIES ({sum})");
    }

    public void DiceStand()
    {
        var d = ActiveDice;
        if (d == null || d.Done || !d.Rolled) return;
        // Opponent rerolls un-paired low dice once.
        var wr = WorldRng;
        if (d.OppDice[0] != d.OppDice[1] && d.OppDice[1] != d.OppDice[2] && d.OppDice[0] != d.OppDice[2])
            for (int i = 0; i < 3; i++) if (d.OppDice[i] < 4) d.OppDice[i] = 1 + wr.Next(6);

        var (myS, myL) = ScoreDiceHand(d.MyDice, d.Culture);
        var (opS, opL) = ScoreDiceHand(d.OppDice, d.Culture);
        bool myWin = myS > opS;
        bool tie = myS == opS;
        if (myWin) d.MyWins++;
        else if (!tie) d.OppWins++;

        d.Round++;
        d.LastLine = $"You: {myL} vs {d.Opponent}: {opL} — {(myWin ? "ROUND WON" : tie ? "PUSH" : "ROUND LOST")}.";
        d.Rolled = false;
        d.RerollUsed = false;

        if (d.MyWins >= 2 || d.OppWins >= 2 || d.Round >= 3)
        {
            d.Done = true;
            d.Won = d.MyWins > d.OppWins;
            if (d.Won)
            {
                int payout = d.Pot;
                if (d.Culture == "northern" && myS >= 300) payout = (int)(payout * 1.5f);
                S.Gold += payout;
                d.LastLine = $"YOU WIN {payout} CROWNS ({d.MyWins}-{d.OppWins})!";
                if (d.OpponentCharId >= 0 && S.Characters.FirstOrDefault(c => c.Id == d.OpponentCharId) is Character lord)
                {
                    if (d.Stake >= 100) { Owe(lord, 1); d.LastLine += $" {lord.Name} owes you a Favour!"; }
                    if (lord.Traits.Contains("Greedy")) Remember(lord, Me, "cleaned me out at Crowns & Bones", -4);
                    else Remember(lord, Me, "good game of bones in the tavern", 3);
                }
                AudioEngine.Current?.Play(Cue.Coin, 0.8f);
            }
            else if (d.MyWins == d.OppWins)
            {
                int back = d.Culture == "league" ? d.Pot / 2 : d.Stake;
                S.Gold += back;
                d.LastLine = $"A DRAW ({d.MyWins}-{d.OppWins}). {back}c returned.";
            }
            else
            {
                d.LastLine = $"{d.Opponent} takes the pot ({d.MyWins}-{d.OppWins}).";
            }
        }
    }
}

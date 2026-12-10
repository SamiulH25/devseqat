namespace Ironfield;

/// A notable's skill: what the company he is posted to gets from him (the effect "notable_<id>" in Data/effects.json).
public sealed record NotableSkill(string Id, string Name, string Gives);

/// Notables: your named men, each with a skill. Post one to a company and the whole company fights with it; you yourself
/// give a smaller boon to the whole army. A notable keeps his own place in the ranks wherever he is posted.
public sealed partial class Campaign
{
    public static readonly NotableSkill[] NotableSkills =
    {
        new("shield", "Shield-bearer", "BLOCKS MORE BLOWS"),
        new("reaver", "Reaver", "STRIKES HARDER"),
        new("rallier", "Rallier", "HOLDS ITS NERVE"),
        new("pathfinder", "Pathfinder", "MOVES FASTER, TIRES SLOWER"),
        new("marksman", "Marksman", "SHOOTS TRUER AND QUICKER"),
        new("lancer", "Lancer", "CHARGES HARDER"),
    };

    public static NotableSkill? SkillOfMan(Soldier m) => NotableSkills.FirstOrDefault(s => s.Id == m.Skill);

    /// The skill a man of this troop picks up: bows shoot, horse charges, foot any of the rest.
    static string SkillFor(string troop, int roll)
    {
        var t = Troops.Get(troop);
        if (t.Mount != null) return "lancer";
        if (t.Ammo > 0) return "marksman";
        return new[] { "shield", "reaver", "rallier", "pathfinder" }[roll % 4];
    }

    /// Named men from before skills get one, the same each time.
    void FillSkills()
    {
        foreach (var m in S.Parties.SelectMany(p => p.Companies).SelectMany(c => c.Roll))
            if (m.Skill == "" && Troops.Has(m.Troop)) m.Skill = SkillFor(m.Troop, m.Id);
    }

    /// Every living named man of yours.
    public IEnumerable<Soldier> Notables => Player.Companies.SelectMany(c => c.Roll);

    /// The notable posted to this company, or null.
    public Soldier? NotableOf(CompanyRecord c) => c.Notable == 0 ? null : Notables.FirstOrDefault(m => m.Id == c.Notable);

    /// The company a notable is posted to, or null.
    public CompanyRecord? PostOf(Soldier m) => Player.Companies.FirstOrDefault(c => c.Notable == m.Id);

    /// Post a notable to a company (0: take its notable away). He serves one company at a time.
    public string? PostNotable(CompanyRecord c, int soldier)
    {
        if (soldier != 0 && Notables.All(m => m.Id != soldier)) return "NO SUCH MAN";
        if (soldier != 0) foreach (var o in Player.Companies.Where(o => o.Notable == soldier)) o.Notable = 0;
        c.Notable = soldier;
        return null;
    }

    /// How strongly notables' skills tell: a quarter more with the Sergeants' Mess.
    public float NotableStrength => Has("Sergeants") ? 1.25f : 1;

    /// Your army for battle: each company with its posted notable's skill, if he is fit to fight.
    ArmySpec WithNotables(ArmySpec army)
    {
        var posted = Player.Companies.Select(c => (c.Id, Man: NotableOf(c))).Where(x => x.Man is { Hurt: false, Skill: not "" })
            .ToDictionary(x => x.Id, x => x.Man!.Skill);
        return army with
        {
            Companies = army.Companies.Select(c => !c.Allied && posted.TryGetValue(c.Id, out var s) ? c with { Skill = s, SkillStrength = NotableStrength } : c).ToList(),
        };
    }

    /// Auto-resolve edge from posted notables: 1% each, at most 10%.
    public float NotableEdge => MathF.Min(0.1f, Player.Companies.Count(c => NotableOf(c) is { Hurt: false }) * 0.01f);

    /// A posted notable who has fought long enough joins your household as a companion, if there is room (3.3, L4).
    internal void NotableToCompanion(CompanyRecord c)
    {
        if (NotableOf(c) is not Soldier man || man.Battles < CompanionBattles || man.Hurt) return;
        if (Companions.Count() >= MaxCompanions || Companions.Any(k => k.CompanyId == c.Id)) return;
        var from = Player.Companies.FirstOrDefault(x => x.Roll.Contains(man));
        if (from?.Stacks.FirstOrDefault(s => s.Troop == man.Troop) is not TroopStack st || st.Men <= 0) return;
        var ch = NewCharacter("companion", man.Name, Captain.Contract, man.People != "" ? man.People : Me.Culture, 2);
        ch.Role = rng.Pick(CompanionRoles.Where(r => !Companions.Any(k => k != ch && k.Role == r)).DefaultIfEmpty("Quartermaster").ToList());
        ch.Temper = rng.Pick(new[] { "Bold", "Steady", "Steady", "Cautious" });
        ch.CompanyId = c.Id;
        ch.PartyId = Player.Id;
        ch.Ranks = man; ch.FromCompany = from.Id; // L4: he rose from its ranks
        st.Take(1);
        from.Roll.Remove(man);
        c.Notable = 0;
        from.Prune();
        ch.Opinion[S.CaptainChar] = 40;
        Remember(ch, Me, "you made me one of your household", 10);
        LogYours($"{man.Name} has fought {man.Battles} battles at your side and joins your household as {ch.Role.ToLowerInvariant()}.");
        RefreshHeroes();
    }

    // ---------- earning a name ----------

    /// The best claim to a name from the battle being applied: one man a battle, over the whole army.
    (float Score, CompanyRecord Company, string Troop, string Deed, int Kills)? claim;

    void Claim(float score, CompanyRecord c, string troop, string deed, int kills = 0)
    {
        if (claim == null || score > claim.Value.Score) claim = (score, c, troop, deed, kills);
    }

    /// After the battle: the strongest claim earns its man a name, unless one was earned lately or the army has enough.
    void NameFromBattle(bool won)
    {
        if (claim is not { } w) return;
        claim = null;
        if (Day - S.NamedDay < B.NamedGapDays && S.NamedDay > 0 || Notables.Count() >= B.NamedMax || !Player.Companies.Contains(w.Company)) return;
        if (NameMan(w.Company, w.Deed, w.Troop == "" ? null : w.Troop) is not Soldier m) return;
        S.NamedDay = Day;
        m.Battles = 1; m.Kills = w.Kills;
        if (won) S.MentionPool.Add(m.Id);
        rollNews.Add(("NAMED", $"{m.Name}, {Troops.Get(m.Troop).Name}, {w.Company.Name}.{Known(m)}"));
    }
}

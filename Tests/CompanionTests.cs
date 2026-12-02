using Microsoft.Xna.Framework;

namespace Ironfield;

/// Self-tests of companions in the field and as people (docs/archive/COMPANIONS_MAGIC.md B1-B5; Callings.cs, Bonds.cs).
public static partial class SelfTest
{
    /// A campaign with one companion leading the first company: (campaign, companion).
    static (Campaign c, Character k) WithCompanion(int seed, string traits = "Loyal")
    {
        var c = Campaign.New(seed);
        var k = new Character { Id = c.S.NextId++, Kind = "companion", Name = "Osric Test", Culture = "common", Role = "Scout", PartyId = c.Player.Id, CompanyId = c.Player.Companies[0].Id };
        k.Traits.AddRange(traits.Split(','));
        c.S.Characters.Add(k);
        c.RefreshHeroes();
        return (c, k);
    }

    /// B1-B3: a companion has a calling; XP raises his level, each level adds a talent, level 5 a second ability; all of it
    /// goes into battle with his company (its hero's abilities on the spell engine, its aura and talents as standing effects).
    static void CompanionGrows()
    {
        Check(!Callings.Validate().Any(), "companions.json validates: " + string.Join("; ", Callings.Validate()));
        var (c, k) = WithCompanion(53);
        Check(k.Calling == "Banner", $"a loyal man carries a banner ({k.Calling})");
        Check(Campaign.GiftsOf(k).Length == 1 && k.Level == 0, "he starts with one ability");
        c.GainXp(k, 100);
        Check(k.Level == 5 && Campaign.GiftsOf(k).Length == 2 && Campaign.TalentsOf(k).Count() == 6, $"at level 5 he has two abilities and five talents (level {k.Level})");
        var bandit = c.S.Parties.First(p => p.Kind == PartyKind.Bandit);
        bandit.Pos = c.Player.Pos;
        c.Encounter = bandit;
        var setup = c.PrepareBattle(bandit);
        var co = setup.Player.Companies.First(x => x.Id == k.CompanyId);
        Check(co.Hero == k.Name && co.HeroGifts!.Contains("rally_to_me") && co.Standing!.Contains("standard"), "his company goes into battle with his abilities and his standard");
        var b = new Battle(setup.Seed, setup.Player, setup.Enemy, setup.Options);
        var s = b.Squads.First(q => q.Company?.Id == k.CompanyId);
        Check(s.Spells.Any(a => a.Id == "rally_to_me") && s.ByHero.All(h => h) && s.Units.All(u => u.Mods.Shock < 0), "in battle his company knows his abilities and stands steadier under his banner");
    }

    /// C2: Hold the line when his company is fighting; Rally to me turns routing men near him.
    static void HoldTheLine()
    {
        var b = Battle.Empty(76);
        var mine = b.AddSquad(0, Troops.Get("manor_foot"), 12, new(0, 0), 6, Vector2.UnitY, new Company("manor_foot", 12, Hero: "Osric", HeroGifts: new[] { "hold_the_line", "rally_to_me" }, HeroLevel: 3));
        var foe = b.AddSquad(1, Troops.Get("manor_foot"), 16, new(0, 6), 8, -Vector2.UnitY);
        mine.Order = foe.Order = Order.Charge;
        mine.Target = foe; foe.Target = mine;
        for (int i = 0; i < 25 * 60 && !mine.Timed.Any(t => t.Effect.Id == "held"); i++) b.Update(1 / 60f);
        Check(mine.Timed.Any(t => t.Effect.Id == "held") && mine.Units.Where(u => u.Active).All(u => u.Mods.Holdfast > 0), "a Shield companion holds the line when his company is fighting");

        var r = Battle.Empty(77);
        var rs = r.AddSquad(0, Troops.Get("manor_foot"), 10, new(0, 0), 5, Vector2.UnitY, new Company("manor_foot", 10, Hero: "Osric", HeroGifts: new[] { "rally_to_me" }));
        r.AddSquad(1, Troops.Get("manor_foot"), 6, new(0, 60), 3, -Vector2.UnitY);
        Run(r, 0.2f);
        foreach (var u in rs.Units.Where(u => !u.Hero).Take(6)) { u.Routing = true; u.Routs = 1; u.Morale = 5; }
        Run(r, 9);
        Check(rs.Units.Count(u => u.Routing) < 3, $"Rally to me turns routing men near him ({rs.Units.Count(u => u.Routing)} still running)");
    }

    /// B4: an enemy lord of standing brings a champion with a calling.
    static void EnemyChampions()
    {
        var c = Campaign.New(54);
        var lords = c.S.Parties.Where(p => p.Kind == PartyKind.Lord && c.CharacterOf(p) != null).ToList();
        bool Champion(Party lord)
        {
            lord.Pos = c.Player.Pos;
            c.Encounter = lord;
            var setup = c.PrepareBattle(lord);
            c.Encounter = null;
            return setup.Enemy.Companies.Any(co => co.Hero != "" && co.HeroGifts is { Length: > 0 } && co.HeroLevel >= 3);
        }
        var great = lords.First(p => c.CharacterOf(p)!.Id % 3 == 0);
        great.Tier = 5;
        Check(Champion(great), "a great lord brings a champion with abilities");
        var small = lords.First(p => c.CharacterOf(p)!.Id % 3 != 0);
        small.Tier = 5;
        Check(!Champion(small), "most lords bring none: champions are rare");
        great.Tier = 2;
        Check(!Champion(great), "nor does a small lord");
    }

    /// B4, B5: two companions who fight five battles together swear brotherhood (an aura when both lead); a companion at level 4
    /// takes a student, who rises in his place when he falls; a companion you wrong warns you once, then leaves.
    static void CompanionLeaves()
    {
        var (c, a) = WithCompanion(55, "Loyal");
        var b = new Character { Id = c.S.NextId++, Kind = "companion", Name = "Wulf Test", Culture = "common", PartyId = c.Player.Id, CompanyId = c.Player.Companies[^1].Id };
        b.Traits.Add("Generous");
        c.S.Characters.Add(b);
        c.RefreshHeroes();
        for (int i = 0; i < Campaign.SwornAfter; i++) c.BondsAfterBattle(new List<Character> { a, b });
        Check(a.Sworn == b.Id && b.Sworn == a.Id, "five battles side by side make sworn brothers");

        var co = c.Player.Companies.First(x => x.Id == a.CompanyId);
        if (co.Roll.Count == 0) co.Roll.Add(new Soldier { Id = 999001, Name = "Edric the Test", Troop = co.Troop });
        c.GainXp(a, 70);
        Check(a.Student != 0, "at level 4 he takes a named man as his student");
        a.Dead = true;
        int before = c.Companions.Count();
        c.StudentRises(a);
        var heir = c.Companions.FirstOrDefault(k => k.Ranks?.Id == a.Student);
        Check(heir != null && heir.Calling == a.Calling && heir.Level >= 1 && c.Companions.Count() == before + 1, "when he falls his student rises with his calling");

        b.Opinion[c.S.CaptainChar] = -90;
        c.CompanionsWeekly();
        Check(b.Warned && b.Kind == "companion", "a wronged companion warns you first");
        c.CompanionsWeekly();
        Check(b.Kind == "gone" && b.CompanyId == -1, "then leaves");
    }

    /// Companions as people (docs/COMPANIONS.md): the data holds together, and every manner answers every topic with no hole left
    /// open, in every state of the camp; every scene a companion may come with can be played to its end.
    static void CompanionsTalk()
    {
        var bad = Campaign.ValidateCompanionTalk().ToList();
        Check(bad.Count == 0, "companions.json holds together: " + string.Join("; ", bad.Take(4)));
        var (c, k) = WithCompanion(61, "Greedy");
        var o = new Character { Id = c.S.NextId++, Kind = "companion", Name = "Wulf Test", Culture = "common", Role = "Surgeon", PartyId = c.Player.Id, CompanyId = c.Player.Companies[^1].Id };
        o.Traits.Add("Generous");
        c.S.Characters.Add(o);
        var gone = new Character { Id = c.S.NextId++, Kind = "companion", Dead = true, Name = "Ebba Test", Culture = "common" };
        gone.Together[k.Id] = 2;
        c.S.Characters.Add(gone);
        c.RefreshHeroes();
        Check(k.Manner != "" && k.Loves != k.Loathes && k.Ambition != "" && o.Manner != "", "a companion has a manner, tastes and an ambition");
        Check(k.Manner != o.Manner, $"two in one household differ ({k.Manner}, {o.Manner})");
        int topics = c.TopicsForCompanion(k).Count();
        k.Bond = 80; k.AmbitionTold = 1;
        Check(c.TopicsForCompanion(k).Count() > topics, "a closer companion can be asked more");
        foreach (var m in Campaign.Manners)
            foreach (float spirits in new[] { -7f, 0, 7 })
                foreach (float food in new[] { 0f, 20 })
                {
                    (k.Manner, k.Spirits, c.Player.Food) = (m, spirits, food);
                    foreach (var t in new[] { "greet" }.Concat(c.TopicsForCompanion(k).Select(x => x.Id)))
                    {
                        string line = c.CompanionSays(k, t);
                        Check(line != "" && !line.Contains('{'), $"{m} answers {t}: \"{line}\"");
                    }
                }
        foreach (var role in Campaign.CompanionRoles) { k.Role = role; Check(c.CompanionSays(k, "counsel") != "", $"a {role} has counsel"); }
        k.Bond = 0;
        float was = k.Bond;
        c.AskCompanion(k, "fare"); c.AskCompanion(k, "fare");
        Check(k.Bond == was + 1.5f, "asking after him counts once in a few days");
        Check(c.CompanionDoing(k) != "" && c.CompanionSummary(k) != "", "companion has camp activity and personality summary");
        var chats = c.CompanionChats(k).ToList();
        Check(chats.Count >= 5, $"companion has player-initiated campfire conversations ({chats.Count})");
        var chatRun = c.StartCompanionChat(k, "chat_drink");
        Check(chatRun != null && c.CompanionTurn(chatRun) != "", "can start campfire chat anytime");
        while (chatRun != null && c.AnswerCompanion(chatRun, chatRun.Current!.Choices[0])) { }
        Check(c.CompanionChats(k).First(x => x.Trigger == "chat_drink").Recent, "completed campfire chat is marked recent");

        // Every scene, every answer, to its end.
        c.S.Gold = 5000;
        foreach (var s in DialogueLibrary.All.Where(s => s.Context == "companion"))
        {
            var run = new DialogueRun { Scene = s, NodeId = s.Entry, Speaker = k };
            for (int pick = 0; pick < 4; pick++)
            {
                run.NodeId = s.Entry; k.Word = s.Trigger; k.WordOn = o.Id; k.AwayUntil = 0; k.Errand = "";
                bool on = true;
                for (int turn = 0; on && turn < 6; turn++)
                {
                    string said = c.CompanionTurn(run);
                    Check(said != "" && !said.Contains('{'), $"{s.Id}: \"{said}\"");
                    var open = run.Current!.Choices.Where(x => c.CannotAnswer(run, x) == null && !x.Do.Contains("fulfil")).ToList();
                    on = c.AnswerCompanion(run, open[Math.Min(pick, open.Count - 1)]);
                }
                Check(!on && k.Word == "", $"{s.Id} ends");
            }
        }
    }

    /// What a companion comes to you about, the chapters of his past, his spirits, and what closeness changes.
    static void CompanionsHaveReasons()
    {
        var (c, k) = WithCompanion(62, "Honourable");
        k.Word = "";
        c.CompanionsReact("rob");
        Check(k.Word == "rob" && k.Spirits < 0, "a companion you shame comes to have it out");
        var run = c.HearCompanion(k)!;
        c.AnswerCompanion(run, run.Current!.Choices[0]);
        c.EndWord(run);
        Check(k.Word == "" && k.Bond > 0, "and an honest answer brings you closer");
        c.WantsWord(k, "rob");
        Check(k.Word == "", "what has been said is not said again next day");
        k.Bond = 40;
        Check(Campaign.ChapterOpen(k) == 1, "known, he tells the first chapter");
        for (int n = 1; n <= 2; n++)
        {
            k.Word = "chapter";
            var ch = c.HearCompanion(k)!;
            Check(ch.Scene.Chapter == n && ch.Scene.Calling == k.Calling, $"chapter {n} of his own calling");
            c.AnswerCompanion(ch, ch.Current!.Choices[0]);
            c.AnswerCompanion(ch, ch.Current!.Choices[0]);
            Check(k.Chapter == n, $"chapter {n} is told");
        }
        Check(Campaign.ChapterOpen(k) == 0 && k.Vow == "mercy", "the third waits for his story, and he keeps the answer you gave");
        k.Story = 2; k.Word = "chapter";
        Check(c.HearCompanion(k)!.NodeId == "open_mercy", "and ends as you answered");
        // Trust bears more before he leaves.
        k.Bond = 70; k.Warned = false;
        c.Remember(k, c.Me, "a hard wrong", -45 - c.OpinionOfYou(k));
        c.CompanionsWeekly();
        Check(!k.Warned, $"a true friend bears what a stranger would leave over ({c.OpinionOfYou(k):0})");
    }

    /// Work away from your side: errands take him out of the field and bring something back; a trusted companion keeps a fief; his
    /// ambition can be given him.
    static void CompanionsServe()
    {
        var (c, k) = WithCompanion(63);
        var co = c.Player.Companies.First(x => x.Id == k.CompanyId);
        foreach (var e in Campaign.ErrandList.Where(e => e.Id is not ("word" or "recruit")))
        {
            k.Role = e.Role == "" ? k.Role : e.Role; k.Bond = 50; c.S.Gold = 1000; c.Player.Food = 10; k.Spirits = 0;
            Check(c.Send(k, e) == null && !c.Fit(k) && co.Hero == "", $"he goes ({e.Id}) and his company fights without him");
            Check(c.Send(k, e) != null, "a man away cannot be sent again");
            float food = c.Player.Food, gold = c.S.Gold;
            c.S.Hours += e.Days * 24 + 1;
            c.HouseholdDaily();
            Check(c.Fit(k) && k.Errand == "" && co.Hero == k.Name, $"and is back ({e.Id})");
            Check(e.Id switch { "buy" => c.Player.Food > food, "herbs" => c.HasBuff("poultices"), "ledger" => c.S.Gold > gold, "leave" => k.Spirits > 3, _ => true }, $"with what he went for ({e.Id})");
        }
        var fief = c.S.Settlements.First(s => s.Kind == SettlementKind.Castle);
        fief.Owner = c.Player.Id; fief.Unrest = 50;
        k.Bond = 50;
        Check(c.Keep(k, fief) == null && !c.Fit(k) && k.CompanyId == -1, "a trusted companion keeps your castle");
        c.HouseholdDaily();
        Check(fief.Unrest < 50, "it is calmer for it");
        fief.Owner = -1;
        c.HouseholdDaily();
        Check(k.PostAt < 0 && k.AwayUntil > c.S.Hours, "when it is lost he rides back to you");
        c.S.Hours += 49; c.HouseholdDaily(); c.RefreshHeroes();
        Check(c.Fit(k) && k.CompanyId >= 0, "and takes a company again");
        k.Ambition = "wealth"; k.AmbitionTold = 0; c.S.Gold = 1000;
        Check(c.Fulfil(k) != null, "you cannot give what he has not asked for");
        k.AmbitionTold = 1;
        Check(c.Fulfil(k) == null && c.S.Gold == 500 && k.AmbitionTold == 2, "his share is paid and his ambition met");
        var b = new Character { Id = c.S.NextId++, Kind = "companion", Name = "Wulf Test", Culture = "common", PartyId = c.Player.Id, Ambition = "home", AmbitionTold = 1 };
        c.S.Characters.Add(b); c.RefreshHeroes(); b.Ambition = "home"; b.Xp = 100;
        Check(c.Fulfil(b) == null && b.Kind == "home" && c.OnTheStone.Contains(b), "a companion goes home with honour, and is on the stone");
        // All of it is in the save.
        string path = Path.Combine(Path.GetTempPath(), "ironfield-companions.json");
        c.S.SaveFile(path);
        var k2 = CampaignState.LoadFile(path)!.Characters.First(x => x.Id == k.Id);
        File.Delete(path);
        Check(k2.Manner == k.Manner && k2.Bond == k.Bond && k2.AmbitionTold == 2, "who he is and how close is saved");
    }

    /// The stone in the camp: a companion who falls is on it with the day, place and foe; the living feel it; a drink poured for
    /// him is felt by those who knew him, and not again too soon.
    static void CampMemorial()
    {
        var (c, a) = WithCompanion(64);
        var b = new Character { Id = c.S.NextId++, Kind = "companion", Name = "Wulf Test", Culture = "common", PartyId = c.Player.Id, CompanyId = c.Player.Companies[^1].Id };
        c.S.Characters.Add(b);
        c.RefreshHeroes();
        c.BondsAfterBattle(new List<Character> { a, b });
        Check(c.OnTheStone.Count == 0, "nobody is lost yet");
        var co = c.Player.Companies.First(x => x.Id == a.CompanyId);
        for (int i = 0; i < 400 && !a.Dead; i++) { a.WoundedUntil = 0; c.HeroFell(co, "the Test"); }
        Check(a.Dead && c.OnTheStone.Single() == a && a.DiedDay == c.Day && a.DiedFoe == "the Test" && a.DiedAt != "" && a.Lost == "fell", "he is on the stone: the day, the place, the foe");
        Check(b.Word == "fell" && b.Spirits < 0 && c.WhoKnew(a).Contains(b), "those who knew him grieve, and come to you");
        Check(c.Epitaphs(a).Distinct().Count() == 3 && c.Carve(a, c.Epitaphs(a)[0]) == null && c.Carve(a, "x") != null, "words are cut for him, once");
        c.S.Gold = 100;
        float spirits = b.Spirits, coh = co.Cohesion = 5;
        Check(c.DrinkTo(a) == null && co.Cohesion > coh && b.Spirits > spirits && c.S.Gold == 90, "a drink poured for him lifts the fires");
        Check(c.DrinkTo(a) != null, "once in a while");
    }

    /// A sergeant from the ranks keeps his place: a save from before puts him back, and his post goes with him when he falls.
    static void SergeantKeepsPlace()
    {
        var c = Campaign.New(65);
        var co = c.Player.Companies[0];
        var m = new Soldier { Id = 990001, Name = "Hob the Test", Troop = co.Troop, Battles = 5, Nature = "Steady" };
        int men = co.Men;
        co.OldSergeant = m; co.Officer = "Sgt Hob the Test";
        c.SergeantsRejoin();
        Check(co.OfficerMan == m && co.Roll.Contains(m) && co.Men == men + 1 && co.OldSergeant == null, "an old save's sergeant rejoins his company");
        var army = Rules.Army("you", new[] { c.Player });
        var b = new Battle(5, army, new ArmySpec("foe", 1, new List<Company> { new("brevon_fyrd", 12, "infantry") }));
        b.AppointSergeants();
        var sq = b.Squads.First(s => s.Team == 0 && s.Sgt?.SoldierId == m.Id);
        Check(sq.Units.IndexOf(sq.Sgt!) > sq.Units.Count / 2, "and fights as its sergeant from the rear of it");
        c.Lose(co, m, "fell", "the Test");
        Check(co.Officer == "" && co.Sergeant == 0 && m.Deeds.Any(d => d.Contains("as sergeant")) && c.OnTheStoneMen.Contains(m), "when he falls the post is empty and his name is on the stone");
    }
}

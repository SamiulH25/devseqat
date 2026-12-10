using Microsoft.Xna.Framework;

namespace Ironfield;

public static partial class SelfTest
{
    /// Notables (Campaign/Notables.cs): a named man posted to a company gives it his skill in battle, one company a man; a hurt
    /// man gives nothing; the post goes when he falls; your own presence is on every company of yours.
    static void NotablePosts()
    {
        var c = Campaign.New(65);
        c.Player.Cooldown = 1e6f;
        c.Tick(24); c.Encounter = null; c.Arrived = null;
        var co = c.Player.Companies[0];
        var other = c.Player.Companies.First(k => k != co);
        var man = c.NameMan(co, "test")!;
        Check(Campaign.SkillOfMan(man) != null && Effects.Has("notable_" + man.Skill), "a named man has a skill with an effect behind it");
        Check(Campaign.NotableSkills.All(s => Effects.Has("notable_" + s.Id)), "every skill has its effect");
        Check(c.NotableOf(co) == null && c.NotableEdge == 0, "nobody is posted until you post him");
        Check(c.PostNotable(other, man.Id) == null && c.NotableOf(other) == man && c.NotableEdge > 0, "posting him works, and counts when a fight is auto-resolved");
        Check(c.PostNotable(co, man.Id) == null && c.NotableOf(co) == man && c.NotableOf(other) == null, "he serves one company at a time");
        Check(c.PostNotable(co, 12345678) != null, "only a man on your rolls can be posted");

        var bandit = c.S.Parties.First(p => p.Kind == PartyKind.Bandit && !p.Down);
        bandit.Pos = c.Player.Pos;
        c.Encounter = bandit;
        var setup = c.PrepareBattle(bandit);
        Check(setup.Player.Companies.Single(k => k.Id == co.Id).Skill == man.Skill && setup.Player.Companies.Where(k => k.Id != co.Id).All(k => k.Skill == ""),
            "his company, and no other, takes his skill into battle");
        var b = new Battle(setup.Seed, setup.Player, setup.Enemy, setup.Options);
        var mine = b.Squads.Where(s => s.Team == 0 && s.Company is { Allied: false }).ToList();
        Check(mine.Single(s => s.Company!.Id == co.Id).StandingIds.Contains("notable_" + man.Skill), "the squad carries it");
        Check(mine.All(s => s.StandingIds.Contains("captain_presence")), "and your presence is on every company of yours");
        Check(b.Squads.Where(s => s.Team == 1).All(s => !s.StandingIds.Contains("captain_presence")), "not on the enemy");

        man.Hurt = true;
        c.Encounter = bandit;
        Check(man.Hurt && c.PrepareBattle(bandit).Player.Companies.All(k => k.Skill == "") && c.NotableEdge == 0, "a hurt man gives nothing");
        var loaded = CampaignState.Deserialize(c.S.Serialize()).Parties.First(p => p.Kind == PartyKind.Player);
        Check(loaded.Companies.First(k => k.Id == co.Id).Notable == man.Id, "the post is saved");
        c.Lose(co, man, "fell", "the Test");
        Check(co.Notable == 0 && c.NotableOf(co) == null && c.OnTheStoneMen.Contains(man), "when he falls the post is empty and his name is on the stone");

        // A notable become a companion counts the battles he leads his company in (his "command" ambition).
        var next = c.NameMan(co, "test")!;
        next.Battles = Campaign.CompanionBattles;
        c.PostNotable(co, next.Id);
        c.NotableToCompanion(co);
        var k = c.Companions.Single(x => x.CompanyId == co.Id);
        bandit = c.S.Parties.First(p => p.Kind == PartyKind.Bandit && !p.Down);
        bandit.Pos = c.Player.Pos;
        c.Encounter = bandit;
        setup = c.PrepareBattle(bandit);
        var r = Rules.AutoResolve(setup.Side0, setup.Side1, new Rng(new CampaignState { Seed = 3 }));
        c.FinishBattle(r with { Winner = 0, Captain = LeaderFate.Unhurt }, setup);
        Check(k.CommandBattles == 1, $"his battle in command is counted ({k.CommandBattles})");
    }
}

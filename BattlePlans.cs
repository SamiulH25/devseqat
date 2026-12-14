using Microsoft.Xna.Framework;

namespace Ironfield;

/// What an enemy commander means to do with a line army, told to you as it draws up. Each has its answer.
public enum EnemyPlan
{
    /// No more than its host's way (BattleHosts.cs).
    None,
    /// His shields stand and wait, bows behind: a charge at the front breaks on them. Pin it and go round.
    Anvil,
    /// His horse and best foot mass on one wing, the rest held back. Meet that wing; break the other.
    Hammer,
}

/// Battle: the battle as a game of position. An enemy plan for line armies, a company that holds its ground takes blows
/// from the front the better, one pinned in front and struck in the flank is caught and shaken, and an army with its line
/// gone gives up the field instead of dying to the last man.
public partial class Battle
{
    EnemyPlan? enemyPlan;
    int planWing = 1;
    readonly bool[] armyBroke = new bool[2];

    public EnemyPlan Ploy => enemyPlan ??= JudgeEnemyPlan();

    List<Squad> PlanFoot() => Squads.Where(s => s.Team == 1 && s.Alive > 0 && !s.Cavalry && !Ranged(s) && !CasterCompany(s) && s != eGuard && s.Works == null).ToList();

    EnemyPlan JudgeEnemyPlan()
    {
        if (!Options.EnemyPlans || Options.Duel || Wall != null || HostOf(1) is not (Host.Line or Host.Wall or Host.Knights)) return EnemyPlan.None;
        var foot = PlanFoot();
        if (foot.Count < 2) return EnemyPlan.None;
        var can = new List<EnemyPlan>();
        if (foot.Any(Shielded) && Squads.Any(s => s.Team == 1 && s.Alive > 0 && Ranged(s))) can.Add(EnemyPlan.Anvil);
        if (Squads.Any(s => s.Team == 1 && s.Cavalry && s.Alive > 0)) can.Add(EnemyPlan.Hammer);
        if (can.Count == 0) return EnemyPlan.None;
        uint dice = (uint)Rng.Mix(seed, 0x91A5);
        planWing = (dice >> 8 & 1) == 0 ? 1 : -1;
        // A shooting host mostly stands to its bows.
        if (HostOf(1) == Host.Wall && can.Contains(EnemyPlan.Anvil) && (dice >> 12) % 3 != 0) return EnemyPlan.Anvil;
        return can[(int)(dice % (uint)can.Count)];
    }

    /// His plan and its answer, as your scouts put it; "" when there is none. Sides are yours, facing him.
    public string PlanLine
    {
        get
        {
            // His right (along his line's Right) is on your left: you face each other.
            string wing = planWing > 0 ? "left" : "right";
            return Ploy switch
            {
                EnemyPlan.Anvil => "The anvil: his shields wait while his bows shoot. Keep your foot behind shields and send horse round to the bows.",
                EnemyPlan.Hammer => $"The hammer: his weight comes on your {wing}. Stand in shield wall and let him break on it, then close in.",
                _ => "",
            };
        }
    }

    // ---------- the general's side of it ----------

    /// How far a company hangs back from its place in the line while the plan holds it back.
    float RefusedBy(Squad s, Vector2 side, List<Squad> inf)
    {
        if (inf.Count < 2 || charged[1] && Time - chargedAt[1] > 10 || GapTo(s, 0) < 10) return 0;
        float Along(Squad q) => Vector2.Dot(q.Center, side);
        return Ploy == EnemyPlan.Hammer && s != inf.MaxBy(q => Along(q) * planWing) ? 14 : 0;
    }

    /// Does this company lead the plan's attack (it goes in early and from far)?
    bool Spearhead(Squad s, Vector2 side, List<Squad> inf) => inf.Count > 1 && Ploy == EnemyPlan.Hammer && s == inf.MaxBy(q => Vector2.Dot(q.Center, side) * planWing);

    /// The anvil stands until he has been waited on long enough, or arrows have cost him too much.
    bool AnvilStands => Ploy == EnemyPlan.Anvil && Time < 150 && SquadsOf(1).Sum(s => s.Alive) > SquadsOf(1).Sum(s => s.StartCount) * 0.82f;

    /// Where the anvil is set down: near enough for his bows to reach your line, so that you must come to him.
    Vector2 AnvilSpot(Vector2 front)
    {
        var yours = centroid[0];
        var back = front - yours;
        float far = back.Length(), range = Squads.Where(s => s.Team == 1 && s.Alive > 0 && Ranged(s)).Max(s => s.Units[0].Type.Range);
        float near = MathF.Min(far, MathF.Max(35, range));
        return far < 1 ? front : DryAnchor(yours + back / far * near, -back / far);
    }

    /// The hammer comes on aslant, to lap round the end of your line on the side its weight is.
    void Overlap(LinePlan plan)
    {
        float want = Vector2.Dot(centroid[0], plan.Right) + planWing * 16, at = Vector2.Dot(plan.Mid, plan.Right);
        plan.Mid += plan.Right * Math.Clamp(want - at, -2, 2);
    }

    // ---------- position ----------

    /// A company in shield wall or square that has stood its ground a few seconds: blows from the front tell less on it.
    bool Set(Squad s) => s.Order == Order.Hold && s.Formation is Formation.ShieldWall or Formation.Square && !s.Broken && !s.Cavalry && s.Drill >= 0.25f && Time > 10 && Time - s.StillSince > 4;

    /// A blow on a company's front or flank. Pinned by one company and struck in the side by another, it is caught.
    void NoteSide(Squad hit, Squad by, bool front)
    {
        if (front) { hit.FrontFoe = by; hit.FrontAt = Time; return; }
        if (hit.FrontFoe == null || hit.FrontFoe == by || Time - hit.FrontAt > 3 || hit.Pressure < 1.5f || Time - hit.CaughtAt < 40) return;
        if (hit.Alive < 8 || by.Alive < hit.Alive * 0.3f || hit.Units[0].Type.Has("fearless")) return;
        hit.CaughtAt = Time;
        hit.Formed *= 0.4f;
        float shock = 30 * (1.2f - hit.Drill);
        foreach (var u in hit.Units)
            if (u.Active && !u.IsLeader) u.Morale = MathF.Max(0, u.Morale - shock);
        string name = hit.Company?.Name is { Length: > 0 } nm ? nm : hit.Name;
        Log(hit.Team == 0 ? $"{name} is caught between two!" : $"The enemy {name} is caught between two!");
        Sound(Cue.Shout, hit.Center);
    }

    /// Once most of an army's men are down or running, and the other side has clearly the better of it, the rest give up
    /// the field too: no fight goes on to the last man.
    void ArmyBreaks()
    {
        Span<int> all = stackalloc int[2], fit = stackalloc int[2];
        foreach (var u in Units)
        {
            if (u.IsLeader) continue;
            all[u.Team]++;
            if (u.Active && !u.Routing) fit[u.Team]++;
        }
        for (int t = 0; t < 2; t++)
        {
            if (!BossDown[t] && Units.Any(u => u.Team == t && u.Type.Has("craven"))) continue; // goblins scatter and come back while their boss lives
            if (armyBroke[t] || all[t] < 30 || fit[t] >= all[t] * (monsters ? 0.4f : 0.25f) || t == 1 && Wall != null && !Wall.AnyGateOpen) continue;
            if (fit[1 - t] / (float)Math.Max(1, all[1 - t]) < fit[t] / (float)all[t] * 1.6f) continue;
            armyBroke[t] = true;
            foreach (var u in Units)
            {
                if (u.Team != t || !u.Active || u.IsLeader || u.Type.Has("fearless") || u.Mods.Holdfast > 0) continue;
                if (!u.Routing) { u.Routing = true; u.Routs++; u.Action = UnitAction.None; u.Couched = false; }
                u.Morale = 0;
            }
            Log(t == 0 ? "Your army breaks and runs!" : "Their army breaks and runs!");
        }
    }
}

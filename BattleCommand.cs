using Microsoft.Xna.Framework;

namespace Ironfield;

/// Battle: companies marching on from the reserve, and the AI officers' losses and wits. You command every company of yours
/// yourself; only the AI's armies are grouped into divisions under officers (BattleDivision.cs).
public partial class Battle
{
    /// A reserve company takes the field from behind its side's lines, joining the division it was given in the army.
    Squad MarchOn(int team, Company c, string role)
    {
        float f = team == 0 ? 1 : -1;
        var t = Troops.Get(c.Troop);
        var s = AddSquad(team, t, c.Count, new Vector2(lateral.Count % 3 * 12 - 12, -rearLine[team]) * f, ColumnsFor(c.Count), new Vector2(0, f), c);
        s.Anchor = new Vector2(0, -30 - Back) * f;
        Role(team, role).Add(s);
        lateral[s] = 0;
        if (Divisions.FirstOrDefault(d => d.Team == team && d.SpecId >= 0 && d.SpecId == c.Division) is Division into)
        {
            into.Squads.Add(s);
            s.Division = into;
            if (into.Leader is not { Active: true } && (s.Units.FirstOrDefault(u => u.Hero) ?? (into.Squads.Count == 1 ? PickLeader(into) : null)) is Unit h) { into.Leader = h; h.Sergeant = true; }
        }
        if (team == 1 && charged[1] || team == 0 && Options.AutoPlayer) s.Order = Order.Charge;
        return s;
    }

    /// Every 5 s: how many of the division fell since the last look.
    void CountLosses(Division d)
    {
        if (Time < d.LossCheck) return;
        d.LossCheck = Time + 5;
        int alive = d.Alive;
        d.Losing = d.AliveThen < 0 ? 0 : Math.Max(0, d.AliveThen - alive);
        d.AliveThen = alive;
    }

    /// The grade of thinking an officer of this skill brings (the companies' fighting drill stays their own).
    public static Grade OfficerGrade(int skill) => skill >= 8 ? Grade.Elite : skill >= 5 ? Grade.Veteran : skill >= 3 ? Grade.Trained : Grade.Rabble;

    /// The grade a company thinks at: its own, or its living officer's if better.
    public static Grade WitsGrade(Squad s) => s.Division is { Leader.Active: true } d && !s.Swarm && OfficerGrade(d.Skill) > s.Grade ? OfficerGrade(d.Skill) : s.Grade;
}

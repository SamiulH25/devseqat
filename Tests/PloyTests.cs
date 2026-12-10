using Microsoft.Xna.Framework;

namespace Ironfield;

/// Self-tests of position (BattlePlans.cs): enemy plans have answers, and a head-on charge is not one.
public static partial class SelfTest
{
    /// How you fight an even battle against a plan: not at all, everyone straight in, or by its answer.
    enum Fought { Idle, Charge, Answer }

    static bool PloyBout(int seed, Fought style, out EnemyPlan ploy, out int lost)
    {
        var b = new Battle(seed, Armies.Standard(0), Armies.Standard(1), new BattleOptions { EnemyPlans = true });
        ploy = b.Ploy;
        var mine = b.Commanded.ToList();
        var foot = mine.Where(s => !s.Cavalry && s.Units[0].Type.Ammo == 0).ToList();
        var horse = mine.Where(s => s.Cavalry).ToList();
        var bows = mine.Where(s => !s.Cavalry && s.Units[0].Type.Ammo > 0).ToList();
        for (int i = 0; i < 60 * 420 && b.Winner < 0; i++)
        {
            if (i % 60 == 0 && style != Fought.Idle) PloyOrders(b, style, ploy, b.Time, foot, horse, bows);
            b.Update(1 / 60f);
        }
        lost = b.Units.Count(u => u.Team == 0 && !u.Active && !u.IsLeader);
        return b.Winner == 0;
    }

    static void PloyOrders(Battle b, Fought style, EnemyPlan ploy, float time, List<Squad> foot, List<Squad> horse, List<Squad> bows)
    {
        var foes = b.Squads.Where(s => s.Team == 1 && s.Alive > 0 && !s.Units[0].IsLeader).ToList();
        if (foes.Count == 0) return;
        var them = foes.Aggregate(Vector2.Zero, (a, s) => a + s.Center) / foes.Count;
        void Go(Squad s, Squad? at = null) { s.Order = Order.Charge; s.Target = at; }
        void To(Squad s, Vector2 p, Vector2 face) { s.Order = Order.Hold; s.Anchor = p; s.Front = face; }
        void Shields(Squad s) { if (s.CannotForm(Formation.ShieldWall) == null) s.Formation = Formation.ShieldWall; }
        foreach (var s in bows) if (s.Alive > 0 && s.Units.All(u => !u.Active || u.Ammo == 0)) Go(s);
        if (style == Fought.Charge) { foreach (var s in foot.Concat(horse)) Go(s); return; }
        var theirFoot = foes.Where(s => !s.Cavalry && s.Units[0].Type.Ammo == 0).ToList();
        bool contact = foot.Any(s => s.InContact);
        if (ploy == EnemyPlan.Anvil)
        {
            // Walk up behind shields to shooting range; the horse goes wide round to his bows.
            var theirBows = foes.FirstOrDefault(f => !f.Cavalry && f.Units[0].Type.Ammo > 0);
            float line = theirFoot.Count > 0 ? theirFoot.Average(s => s.Center.Y) : them.Y;
            foreach (var s in foot) { Shields(s); if (contact && !s.InContact) Go(s); else if (!contact) To(s, new Vector2(s.Anchor.X, MathF.Min(line - 48, s.Anchor.Y + 2)), new Vector2(0, 1)); }
            foreach (var s in bows) if (s.Alive > 0 && s.Order != Order.Charge) To(s, new Vector2(s.Anchor.X, MathF.Min(line - 54, s.Anchor.Y + 3)), new Vector2(0, 1));
            foreach (var s in horse)
                if (s.Center.Y < line + 6 && theirBows != null && s.Order != Order.Charge) To(s, new Vector2(them.X + 50, line + 12), new Vector2(-1, 0));
                else Go(s, theirBows);
        }
        else if (ploy == EnemyPlan.Hammer)
        {
            // Stand formed and let him break on it; once he is at blows the rest close in.
            foreach (var s in foot) { Shields(s); if (contact && !s.InContact && time > 20) Go(s); }
            foreach (var s in horse) if (contact) Go(s);
        }
    }

    /// An even battle against a plan is lost by standing about or charging straight in, and won by the plan's answer.
    static void PloysBite()
    {
        var wins = new int[3];
        var seen = new HashSet<EnemyPlan>();
        const int Seeds = 12;
        for (int seed = 1; seed <= Seeds; seed++)
            foreach (var style in new[] { Fought.Idle, Fought.Charge, Fought.Answer })
            {
                if (PloyBout(seed, style, out var ploy, out _)) wins[(int)style]++;
                seen.Add(ploy);
            }
        Console.WriteLine($"even fights against a plan, of {Seeds}: idle {wins[0]}, charge {wins[1]}, answer {wins[2]}");
        Check(seen.Contains(EnemyPlan.Anvil) && seen.Contains(EnemyPlan.Hammer), "both plans are met");
        Check(wins[1] <= Seeds / 3, $"a straight charge does not beat a plan ({wins[1]} of {Seeds})");
        Check(wins[2] >= Seeds * 2 / 3 && wins[2] >= wins[0] + Seeds / 3, $"the answer beats it ({wins[2]} against {wins[0]} idle, of {Seeds})");
    }
}

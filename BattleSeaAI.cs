using Microsoft.Xna.Framework;

namespace Ironfield;

/// The AI at sea (docs/post-demo/NAVAL.md NV3): a fleet general who picks a way, a helm for each ship, her fighting men's
/// posts, and the rule that no ship stays lashed to a fight that is over.
public partial class Battle
{
    public const float DeadFight = 10;
    readonly SeaWay?[] fleetWay = new SeaWay?[2];
    readonly bool[] changedMind = new bool[2], lashedUp = new bool[2];
    readonly int[] fleetStart = new int[2];

    public SeaWay? FleetWay(int team) => fleetWay[team];
    bool SeaCommands(int team) => team == 1 || Options.AutoPlayer;
    static bool Fighting(Vessel v) => v.Afloat && !v.Struck && v.Sinking <= 0;
    int Standing(Squad? s) => s == null ? 0 : s.Units.Count(u => u.Active && !u.Routing);
    int MenOf(int team) => Units.Count(u => u.Team == team && u.Active && !u.Routing);

    /// Once a second.
    void SeaGeneral()
    {
        for (int team = 0; team < 2; team++)
        {
            if (!SeaCommands(team)) continue;
            var fleet = Vessels.Where(v => v.Team == team && v.Order != SeaOrder.Hand && Fighting(v)).ToList();
            var foes = Vessels.Where(v => v.Team != team && Fighting(v)).ToList();
            if (fleet.Count == 0 || foes.Count == 0) continue;
            Choose(team, fleet, foes);
            var marks = new Dictionary<Vessel, int>();
            foreach (var v in fleet)
            {
                var foe = foes.OrderBy(f => Vector2.Distance(f.Pos, v.Pos) + 40 * marks.GetValueOrDefault(f)).ThenBy(f => f.Id).First();
                marks[foe] = marks.GetValueOrDefault(foe) + 1;
                HelmFor(v, foe, fleet);
            }
        }
        foreach (var v in Vessels)
            if (v.Afloat) CrewPosts(v);
    }

    void Choose(int team, List<Vessel> fleet, List<Vessel> foes)
    {
        int mine = MenOf(team), theirs = Math.Max(1, MenOf(1 - team));
        float ratio = (float)mine / theirs;
        if (fleetStart[team] == 0) fleetStart[team] = mine;
        if (fleetWay[team] != null)
        {
            if (!changedMind[team] && mine < fleetStart[team] * 0.6f && ratio < 0.8f)
            {
                changedMind[team] = true;
                fleetWay[team] = ratio < 0.5f ? SeaWay.Outsail : SeaWay.Board;
            }
            return;
        }
        int shooters = Units.Count(u => u.Team == team && u.Active && u.Ammo > 0), pots = fleet.Sum(v => v.Pots);
        float bows = (float)shooters / Math.Max(1, mine);
        var score = new float[6];
        foreach (SeaWay w in Enum.GetValues<SeaWay>()) score[(int)w] = fleet.Count(v => v.Def.GoodAt(w)) * 2f / fleet.Count + rng.NextSingle() * 1.2f;
        score[(int)SeaWay.Board] += (ratio - 1) * 4 - 1.6f;
        score[(int)SeaWay.Ram] += fleet.Average(v => v.Def.Ram) * 3 - 1.2f;
        score[(int)SeaWay.Shoot] += shooters == 0 ? -9 : bows * 4 - 1;
        score[(int)SeaWay.Burn] += pots == 0 ? -9 : MathF.Min(pots, 12) * 0.15f - 0.5f;
        score[(int)SeaWay.Lash] += fleet.Count >= 2 && ratio > 1.1f && foes.Count > fleet.Count ? 2 : -3;
        score[(int)SeaWay.Outsail] += ratio < 0.7f ? 4 : -6;
        fleetWay[team] = (SeaWay)Array.IndexOf(score, score.Max());
    }

    void HelmFor(Vessel v, Vessel foe, List<Vessel> fleet)
    {
        int own = Standing(v.Squad);
        var way = fleetWay[v.Team]!.Value;
        bool ammo = v.Squad != null && v.Squad.Units.Any(u => u.Active && u.Ammo > 0);
        float d = Vector2.Distance(v.Pos, foe.Pos);
        // lashed to an enemy: fight it out, or push off when losing
        if (Vessels.FirstOrDefault(o => o.Team != v.Team && Linked(v, o)) is { } grip)
        {
            int theirs = Standing(grip.Squad);
            bool losing = own < theirs * 0.5f && way != SeaWay.Lash && v.Squad != null && own > 0 && v.Squad.Units.Where(u => u.Active).Average(u => u.Morale) < 45;
            Helm(v, losing ? SeaOrder.Flee : SeaOrder.Board, grip, default);
            return;
        }
        if (own == 0) { Helm(v, SeaOrder.Flee, foe, default); return; } // nobody left to fight with: run for it
        if (v.Order == SeaOrder.Flee && v.Target != null && changedMind[v.Team]) return;
        if (Time > 240 && way is SeaWay.Shoot or SeaWay.Burn or SeaWay.Lash) way = SeaWay.Board; // close and finish it
        var order = SeaOrder.Board;
        switch (way)
        {
            case SeaWay.Ram when v.Def.Ram >= 0.5f && foe.Hp > foe.Def.Hp * 0.25f:
                if (v.RamReady <= 0) order = SeaOrder.Ram;
                else { Helm(v, SeaOrder.Move, foe, foe.Pos + Unit1(v.Pos - foe.Pos) * 70); return; } // back off for another run
                break;
            case SeaWay.Shoot: order = ammo ? SeaOrder.Shoot : SeaOrder.Board; break;
            case SeaWay.Burn: order = v.Pots > 0 ? SeaOrder.Burn : ammo ? SeaOrder.Shoot : SeaOrder.Board; break;
            case SeaWay.Outsail: order = Time > 300 ? SeaOrder.Flee : ammo && d > 22 ? SeaOrder.Shoot : SeaOrder.Flee; break;
            case SeaWay.Lash:
                if (Linked(v))
                {
                    if (d > 25) { Helm(v, SeaOrder.Hold, null, default); return; } // the floating field waits
                }
                else if (!lashedUp[v.Team] && fleet.Where(o => o != v && Vector2.Distance(o.Pos, v.Pos) < 70).OrderBy(o => Vector2.Distance(o.Pos, v.Pos)).FirstOrDefault() is { } mate && Time < 45 && d > 40)
                {
                    Helm(v, v.Id < mate.Id ? SeaOrder.Lash : SeaOrder.Hold, mate, default);
                    return;
                }
                break;
        }
        Helm(v, order, foe, default);
    }

    public const float RailMuster = 3;

    /// The fighting men look after themselves. The boarder gathers at the rail and goes over as a body; the ship she caught
    /// holds a line inboard and goes forward only when the boarders are outnumbered two to one. Your own word to board
    /// overrides that on your ships.
    void CrewPosts(Vessel v)
    {
        if (v.Order == SeaOrder.Hand || v.Squad is not { Alive: > 0 } s) return;
        bool was = s.HoldsRail;
        s.HoldsRail = false;
        PostCrew(v, s);
        if (s.HoldsRail != was) s.LayoutCols = -1; // deal the places afresh: shields to the front
    }

    void PostCrew(Vessel v, Squad s)
    {
        bool ai = SeaCommands(v.Team); // your ships post their own men too: you order the ship, not them
        Plank? link = null;
        bool took = false, caught = false;
        foreach (var p in Planks)
        {
            if (p.Broken || p.A != v && p.B != v || (p.A == v ? p.B : p.A).Team == v.Team) continue;
            if (p.By == v) took = true;
            else if (p.By != null) { caught = true; link = p; }
            link ??= p;
        }
        if (link != null && (link.A == v ? link.B : link.A) is { Squad: { Alive: > 0 } theirs })
        {
            // the middle of the boards laid to that ship, and how long a front they make
            var ends = Planks.Where(p => !p.Broken && p.A == link.A && p.B == link.B).Select(p => link.A == v ? p.EndA : p.EndB).ToList();
            var end = ends.Aggregate(Vector2.Zero, (sum, e) => sum + e) / ends.Count;
            var inward = Unit1(v.World(new(v.Local(end).X, 0)) - end); // square in from the side
            int wide = Math.Clamp((int)(ends.Max(a => ends.Max(c => Vector2.Distance(a, c))) / 1.2f) + 4, 6, 16);
            bool ordered = v.Order is SeaOrder.Board or SeaOrder.Lash;
            if (caught && !took)
            {
                // defending: the AI's order to a lashed ship is always BOARD, so it says nothing here
                if (Standing(theirs) * 2 <= Standing(s) || !ai && ordered) (s.Order, s.Target) = (Order.Charge, theirs);
                else Line(s, end + inward * 2.5f, -inward, wide);
                return;
            }
            if (!ordered || ai && Standing(s) * 2 < Standing(theirs)) Line(s, end + inward * 2.2f, -inward, wide);
            else if (link.By == v && Time - link.At < RailMuster && !Units.Any(u => u.Active && u.Team != v.Team && u.Vessel == v))
                Line(s, end + inward * 2, -inward, wide); // gather at the rail first
            else (s.Order, s.Target) = (Order.Charge, theirs);
            return;
        }
        if (Units.FirstOrDefault(u => u.Active && u.Team != v.Team && u.Vessel == v)?.Squad is { } on) { (s.Order, s.Target) = (Order.Charge, on); return; }
        // nothing to cross to: come home to the side nearest the foe
        float side = v.Target is { } t && v.Local(t.Pos).Y < 0 ? -1 : 1;
        var starboard = new Vector2(-v.Forward.Y, v.Forward.X);
        (s.Order, s.Target, s.Anchor, s.Front) = (Order.Hold, null, v.World(new(0, side * (v.HalfBeam - 1.5f))), starboard * side);
        s.Columns = Math.Clamp((int)(v.Def.Length * 0.55f / 1.3f), 4, 16);
    }

    static void Line(Squad s, Vector2 at, Vector2 front, int columns) =>
        (s.Order, s.Target, s.Anchor, s.Front, s.Columns, s.HoldsRail) = (Order.Hold, null, at, front, columns, true);

    /// A man in the rail line strikes what reaches it and steps no more than a pace out of his place.
    void HoldRail(Unit u, Squad s, Unit? enemy, float d)
    {
        float reach = enemy == null ? 0 : ReachOf(u);
        if (enemy != null && d <= reach)
        {
            u.Face(enemy.Pos - u.Pos);
            if (u.Cooldown <= 0) StartSwing(u, enemy);
            return;
        }
        float toSlot = Vector2.Distance(u.Pos, u.Slot);
        var to = enemy != null && d < reach + 1.2f && toSlot < 1 ? enemy.Pos - u.Pos : u.Slot - u.Pos;
        if (to.LengthSquared() > 0.16f)
        {
            u.Wish = Vector2.Normalize(to) * MathF.Min(u.Type.Speed, s.MarchSpeed);
            u.Face(to);
        }
        else u.Face(enemy != null && d < 8 ? enemy.Pos - u.Pos : s.Front);
    }

    /// Never stuck: lashed with nobody left at blows, her men are called home and the lines are cut within ten seconds.
    /// A fleet lashed together on purpose is let be until the fight comes to it or ninety seconds pass.
    void ComeFree(Vessel v)
    {
        if (!Linked(v)) { v.Quiet = 0; return; }
        bool friendsOnly = Planks.All(p => p.Broken || p.A != v && p.B != v || p.A.Team == p.B.Team);
        if (friendsOnly) lashedUp[v.Team] = true;
        if (friendsOnly && Time < 90 && !v.Struck) { v.Quiet = 0; return; }
        bool blows = false;
        foreach (var u in Units)
            if (u.Active && u.EnemyDist < 7 && u.Vessel != null && (u.Vessel == v || Linked(u.Vessel, v))) { blows = true; break; }
        if (blows) { v.Blood = 3; v.Quiet = 0; return; }
        v.Quiet += 1;
        if (v.Quiet >= DeadFight - 3 && v.Squad is { } s) (s.Order, s.Target, s.Anchor) = (Order.Hold, null, v.Pos);
        if (v.Quiet < DeadFight - 1) return;
        foreach (var o in Vessels)
            if (o != v && Linked(o, v) && o.Order is SeaOrder.Board or SeaOrder.Lash) Helm(o, SeaOrder.Hold, null, default); // or the hooks fly again at once
        Helm(v, SeaOrder.Hold, null, default);
        Unlash(v);
    }

    /// At sea, bows and mages stay on their own deck and shoot until boarded or the fight over there is nearly won
    /// (NV1b). True when this man is doing that instead of going with the charge.
    bool StaysAboard(Unit u, Squad s, Unit? enemy, float d)
    {
        if (s.Ship is not { } home || s.Order != Order.Charge || u.Vessel != home || u.IsPlayer) return false;
        if (u.Ammo <= 0 && u.Type.Class != UnitClass.Caster) return false;
        if (enemy == null || enemy.Vessel == home || d < 4 || s.Melee == 0) return false;
        if (s.Target is { } foe && foe.Alive * 4 < s.Alive) return false; // nearly won: everyone goes
        u.Wish = Vector2.Zero;
        u.Face(enemy.Pos - u.Pos);
        if (u.Ammo > 0 && s.FireAtWill && d < u.Type.Range && u.Cooldown <= 0) Shoot(u, enemy);
        return true;
    }

    /// What a company's men are, one by one (NV1b).
    static void CountParts(Squad s)
    {
        s.Shooters = s.Casters = s.Melee = s.Shields = 0;
        foreach (var u in s.Units)
        {
            if (!u.Active) continue;
            if (u.Type.Class == UnitClass.Caster) s.Casters++;
            else if (u.Ammo > 0) s.Shooters++;
            else s.Melee++;
            if (u.ShieldHp > 0) s.Shields++;
        }
    }

    VesselResult Tally(Vessel v)
    {
        var men = v.Complement;
        var by = men.GroupBy(u => u.FromCompany).Select(g => (g.Key, g.Count(), g.Count(u => u.Active), g.Count(u => u.Dead))).ToList();
        var lost = v.LostBy ?? (men.Count > 0 && !men.Any(u => u.Active) ? SeaWay.Shoot : null);
        return new VesselResult(v.Name, v.Def.Id, v.FirstTeam, v.Team, v.Hp / v.Def.Hp, v.Sunk || v.Sinking > 0, v.Struck, v.Escaped, lost, by);
    }
}

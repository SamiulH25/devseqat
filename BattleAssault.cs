using Microsoft.Xna.Framework;

namespace Ironfield;

/// The storming of a fortress (docs/pre-demo/SIEGES.md "As rebuilt"): ladders carried to the wall, raised, climbed and thrown
/// down; which way in each attacking company makes for; what it does once it is over the wall. The garrison: BattleGarrison.cs.
public sealed partial class Battle
{
    /// A ladder goes up in this many seconds with enough hands; its company sets it when it comes this near the face.
    const float RaiseTime = 4, PlantReach = 9;
    /// A ladder thrown down lies this long before it can be lifted; defenders need this long at its head to throw it.
    const float LadderDown = 8, ThrowTime = 8;
    /// Men this far apart in height are out of each other's reach by hand.
    const float LevelGap = 2.2f;

    /// The company carrying a ladder still to be set.
    public WallLadder? LadderOf(Squad s)
    {
        if (Wall is Fortress w) foreach (var l in w.Ladders) if (!l.Planted && l.Carrier == s) return l;
        return null;
    }

    /// One man stands on the wall, the other under it.
    internal bool Apart(Unit a, Unit b) => Wall != null && MathF.Abs(a.Lift - b.Lift) > LevelGap;

    /// Foot that storm: not bowmen, mages, horse, engine crews or the captain's own.
    static bool Storms(Squad s) => s.Company != null && s.Alive > 0 && s.Works == null && !s.Cavalry && !CasterCompany(s) && !s.Units.Any(u => u.Active && u.Ammo > 0);

    /// A side with no foot at all (the Eyries ride to a man) can neither climb a wall nor stand on one: before an assault its
    /// riders leave their horses behind the lines and fight on foot.
    void DismountForWalls()
    {
        if (Wall == null) return;
        for (int team = 0; team < 2; team++)
        {
            var companies = Squads.Where(s => s.Team == team && s.Company != null && s.Works == null && !CasterCompany(s)).ToList();
            if (companies.Count == 0 || companies.Any(s => !s.Cavalry)) continue;
            foreach (var s in companies)
            {
                s.Cavalry = false;
                foreach (var u in s.Units) if (!u.IsPlayer) u.Horse = null;
            }
        }
    }

    /// Hand the ladders out, left to right, to the companies that stand before the places they are meant for.
    void DealLadders()
    {
        if (Wall is not Fortress w) return;
        var free = Squads.Where(s => s.Team == 0 && Storms(s)).ToList();
        if (free.Count == 0) free = Squads.Where(s => s.Team == 0 && s.Alive > 0 && s.Works == null && !s.Cavalry).ToList();
        if (free.Count == 0) return;
        var hands = new List<Squad>(free);
        foreach (var l in w.Ladders.Where(l => !l.Planted).OrderBy(l => l.Pos.X))
        {
            if (hands.Count == 0) hands.AddRange(free);
            var s = hands.OrderBy(s => MathF.Abs(s.Center.X - l.Pos.X)).ThenBy(s => s.Id).First();
            hands.Remove(s);
            l.Carrier = s;
        }
    }

    /// Ladders: carried, set against the stones, raised, thrown down and lifted again.
    void UpdateLadders(float dt)
    {
        var w = Wall!;
        foreach (var l in w.Ladders)
        {
            if (l.Down > 0) { l.Down -= dt; continue; }
            if (!l.Planted) { CarryLadder(w, l); continue; }
            var seg = w.Segments[l.SegmentId];
            if (seg.Breached) continue; // the wall it leaned on is gone
            int raisers = 0, pushers = 0, atHead = 0, climbers = 0;
            foreach (var u in Units)
            {
                if (!u.Active || u.Routing || u.Mounted) continue;
                var d = u.Pos - l.Pos;
                float outward = Vector2.Dot(d, l.Out), along = MathF.Abs(Vector2.Dot(d, seg.Along));
                if (u.Team == 0)
                {
                    if (along < 4.5f && outward is > 0 and < 7) raisers++;
                    if (along < 4 && outward is < 0 and > -Fortress.WalkwayDepth) atHead++;
                    if (along < l.HalfWidth && outward is > 0 and < 2.4f) climbers++;
                }
                else if (along < 2.6f && outward is < 0.2f and > -3) pushers++;
            }
            if (!l.Up)
            {
                if (raisers > 0) l.RaiseProgress += MathF.Min(1, raisers / 4f) / RaiseTime * (pushers > 2 ? 0.6f : 1) * dt;
                if (l.RaiseProgress < 1) continue;
                l.RaiseProgress = 1;
                l.Push = 0;
                WallVersion++;
                InvalidatePath();
                Flash("ladderup", l.Pos, 2, 0, "", l.Out);
                Log("A ladder is up against the wall!");
                Sound(Cue.LadderHook, l.Pos, priority: true);
                continue;
            }
            // Defenders at its head with no foe beside them shove it off; once climbers weigh it down it holds.
            bool shove = pushers >= 3 && atHead == 0 && climbers < 3;
            l.Push = Math.Clamp(l.Push + (shove ? MathF.Min(1.5f, pushers / 3f) / (ThrowTime * (1 + 0.25f * climbers)) : -0.25f) * dt, 0, 1);
            if (l.Push >= 1) ThrowDown(l, seg);
        }
    }

    /// Their company brings it up: it goes against the nearest bare stretch of the face once they are under it.
    void CarryLadder(Fortress w, WallLadder l)
    {
        if (l.Carrier is not { Alive: > 0 })
        {
            // They are dead or fled: the nearest company on foot takes it up.
            Squad? next = null;
            float bd = 14 * 14;
            foreach (var s in Squads)
                if (s.Team == 0 && Storms(s) && Vector2.DistanceSquared(s.Center, l.Foot) is float d && d < bd) { bd = d; next = s; }
            if (next != null) l.Carrier = next;
            return;
        }
        var c = l.Carrier;
        int near = 0;
        WallSegment? at = null;
        float best = PlantReach;
        foreach (var seg in w.Segments)
        {
            if (seg.Ring != 0 || seg.IsGate || seg.Breached) continue;
            if (Vector2.Dot(c.Center - seg.A, seg.Out) < 0) continue;
            float d = Fortress.SegDist(seg.A, seg.B, c.Center);
            if (d < best) { best = d; at = seg; }
        }
        l.Foot = c.Center; // where it lies if they all fall
        if (at == null) return;
        foreach (var u in c.Units) if (u.Active && !u.Routing && Fortress.SegDist(at.A, at.B, u.Pos) < PlantReach) near++;
        if (near < Math.Min(4, c.Alive)) return;
        float t = Math.Clamp(Vector2.Dot(c.Center - at.A, at.Along), 1.8f, MathF.Max(1.8f, at.Length - 1.8f));
        for (int k = 0; k < 5; k++) // not on top of another
        {
            float tt = Math.Clamp(t + (k % 2 == 0 ? 1 : -1) * ((k + 1) / 2) * 3.4f, 1.8f, MathF.Max(1.8f, at.Length - 1.8f));
            var p = at.A + at.Along * tt;
            if (w.Ladders.Any(o => o != l && o.Planted && Vector2.DistanceSquared(o.Pos, p) < 3 * 3)) continue;
            l.SegmentId = at.Id;
            l.Pos = p;
            l.Foot = p + at.Out * 2.4f;
            l.Top = p - at.Out * 2.2f;
            l.Out = at.Out;
            l.Planted = true;
            l.RaiseProgress = 0;
            Sound(Cue.Horn, p);
            return;
        }
    }

    /// The garrison heaves it off the wall: whoever is on it comes down with it.
    void ThrowDown(WallLadder l, WallSegment seg)
    {
        l.Down = LadderDown;
        l.Push = 0;
        l.RaiseProgress = 0;
        l.FellAt = Time;
        WallVersion++;
        InvalidatePath();
        Log("A ladder is thrown down!");
        Sound(Cue.Crash, l.Foot, priority: true);
        Flash("ladderfall", l.Foot, 3, 1, "", l.Out);
        foreach (var u in Units)
        {
            if (!u.Active || u.Mounted) continue;
            var d = u.Pos - l.Pos;
            if (MathF.Abs(Vector2.Dot(d, seg.Along)) > l.HalfWidth + 0.7f || Vector2.Dot(d, l.Out) is < 0.1f or > 2.6f) continue;
            float fell = u.Lift;
            var land = l.Pos + l.Out * (2.8f + rng.NextSingle() * 1.5f) + seg.Along * ((rng.NextSingle() - 0.5f) * 2f);
            u.Pos = Wall!.Barred(u, u.Pos, land, out _, out _) ? l.Pos + l.Out * 3f : land;
            Stagger(u, 1.6f);
            if (fell > 1) Damage(EnemyCaptain, u, 8 + fell * 7, 6, 1);
        }
    }

    /// A routed man in a siege makes for a way out, not into the stones: attackers back to their camp, the garrison off the
    /// walls and into the streets.
    Vector2 RoutWay(Unit u, Vector2 away)
    {
        if (Wall is not Fortress w) return away;
        if (u.Team == 0 && !w.Inside(u.Pos) && !w.NearWall(u.Pos)) return away.Y < 0 ? away : Vector2.Normalize(new Vector2(away.X, -1));
        if (u.Team == 1 && u.Lift < 1) return away;
        var goal = u.Team == 0 ? w.MainGate.Pos + w.MainGate.Out * 60 : w.Heart;
        var d = Flow(goal, PathMode(u.Mounted, u.Team)).Dir(u.Pos);
        return d == Vector2.Zero ? away : d;
    }

    /// The garrison's horse do not ride out of their own broken gate.
    bool StaysIn(Unit u, Unit foe) => Wall is Fortress w && u.Team == 1 && (!w.Inside(foe.Pos) || u.Mounted && w.Gates.Any(g => Vector2.Distance(foe.Pos, g.Pos) < 7f));

    /// A way into the place: where to gather before it, and where it comes out.
    readonly record struct WayIn(Vector2 Foot, Vector2 Within, float Room);

    /// Every way in there is now. `Room`: how many companies it takes before the next had better look elsewhere.
    List<WayIn> WaysIn(Fortress w)
    {
        var ways = new List<WayIn>();
        foreach (var l in w.Ladders) if (l.Up) ways.Add(new(l.Foot + l.Out * 1.5f, l.Top, 2));
        foreach (var r in w.Ramps) ways.Add(new(r.Foot + r.Out * 2, r.Top, 2.5f));
        foreach (var g in w.Gates) if (g.Ring == 0 && g.Open) ways.Add(new(g.Pos + g.Out * 4, g.Pos - g.Out * 8, 3.5f));
        foreach (var s in w.Segments) if (s.Ring == 0 && s.Breached) ways.Add(new(s.Mid + s.Out * 5, s.Mid - s.Out * 9, 2.5f));
        return ways;
    }

    readonly Dictionary<Squad, Vector2> wayOf = new(); // the foot of the way in each company makes for

    /// The attackers' general: bows keep the parapets' heads down, ladder companies go to their places along the wall, one
    /// company works the gate with the ram, the rest wait out of bowshot and pour into whatever way is opened. Once over,
    /// a company clears the walkway, takes the gatehouse if it still stands shut, then makes for the heart.
    void SiegeAttack()
    {
        var w = Wall!;
        var ways = WaysIn(w);
        var gate = w.MainGate;
        var load = new Dictionary<Vector2, float>();
        foreach (var s in wayOf.Keys.Where(s => s.Alive == 0).ToList()) wayOf.Remove(s);
        int wallFoes = Units.Count(u => u.Team == 1 && u.Active && !u.Routing && u.Lift > 1);
        bool foesOnWall = wallFoes >= (w.AnyGateOpen || w.AnyBreach ? 12 : 1);
        bool horseWay = w.AnyGateOpen || w.AnyBreach;
        bool ram = Engines.Any(e => e.Team == 0 && !e.Wrecked && e.Def.Shot == "ram" && e.Crew.Alive > 0);
        bool rising = w.Ladders.Any(l => l.Planted ? l.Down <= 0 : l.Carrier is { Alive: > 0 });
        int atGate = 0, waiting = 0;
        foreach (var s in SquadsOf(0))
        {
            if (s.Company == null || s.Alive == 0 || s.Works != null || !(Options.AutoPlayer || s.AiControlled) || Time < 1.5f) continue;
            if (w.Inside(s.Center)) { StormWithin(w, s); continue; }
            if (s.Units.Any(u => u.Active && u.Ammo > 0) && foesOnWall)
            {
                // Bows before the part of the wall they face, a bowshot off.
                float off = Math.Clamp(s.Units[0].Type.Range * 0.55f, 22, 48);
                HoldAt(s, new Vector2(Math.Clamp(s.Center.X, gate.Pos.X - 50, gate.Pos.X + 50), gate.Pos.Y - off), Vector2.UnitY);
                continue;
            }
            if (s.Cavalry && !horseWay)
            {
                HoldAt(s, gate.Pos + gate.Out * 62 + gate.Along * (s.Center.X < gate.Pos.X ? -34 : 34), -gate.Out);
                continue;
            }
            bool shielded = !s.Cavalry && s.Units.Any(u => u.Active && u.Type.HasShield);
            // Their own ladder first: sprint to the stretch it is meant for, and stay until it stands.
            if (LadderOf(s) is { } mine)
            {
                var seg = w.Segments[mine.SegmentId];
                if (s.Formation == Formation.ShieldWall) s.Formation = Formation.Line;
                HoldAt(s, mine.Pos + seg.Out * 3.5f, -seg.Out, Math.Min(10, s.Alive));
                continue;
            }
            var raising = w.Ladders.Where(l => l.Planted && !l.Up && l.Carrier == s).FirstOrDefault();
            if (raising != null && ways.Count == 0) { if (s.Formation == Formation.ShieldWall) s.Formation = Formation.Line; HoldAt(s, raising.Foot + raising.Out * (raising.Down > 0 ? 8 : 1), -raising.Out, Math.Min(8, s.Alive)); continue; }
            WayIn? go = null;
            float best = float.MaxValue;
            foreach (var way in ways)
            {
                bool wide = w.Gates.Any(g => g.Open && Vector2.Distance(g.Pos, way.Foot) < 6) || w.Segments.Any(g => g.Breached && Vector2.Distance(g.Mid, way.Foot) < 7);
                if (s.Cavalry && !wide) continue;
                bool ramp = w.Ramps.Any(r => Vector2.Distance(r.Foot + r.Out * 2, way.Foot) < 2);
                float pref = wide ? -10f : (ramp ? -8f : 0f);
                float cost = Vector2.Distance(s.Center, way.Foot) + pref + 26 * load.GetValueOrDefault(way.Foot) / way.Room - (wayOf.TryGetValue(s, out var was) && Vector2.DistanceSquared(was, way.Foot) < 4 ? 18 : 0);
                if (cost < best) { best = cost; go = way; }
            }
            if (go is { } to)
            {
                load[to.Foot] = load.GetValueOrDefault(to.Foot) + 1;
                wayOf[s] = to.Foot;
                float ladders = MathF.Abs(Vector2.Distance(to.Foot, to.Within));
                bool there = Vector2.Distance(s.Center, to.Foot) < 12;
                var into = Vector2.Normalize(to.Within - to.Foot);
                // First wave goes straight in; trailing companies stage close behind under shields so the assault hits as a wave.
                if (load[to.Foot] > to.Room && ladders < 8)
                {
                    if (shielded && s.CannotForm(Formation.ShieldWall) == null) s.Formation = Formation.ShieldWall;
                    HoldAt(s, to.Foot - into * (7 + 4 * (load[to.Foot] - to.Room)), into, Math.Min(8, s.Alive));
                }
                else
                {
                    if (s.Formation == Formation.ShieldWall) s.Formation = Formation.Line;
                    if (!there) HoldAt(s, to.Foot, into, Math.Min(8, s.Alive));
                    else if (NearestFoe(s, to.Within, 28) is { } nearFoe) { s.Order = Order.Charge; s.Target = nearFoe; }
                    else HoldAt(s, to.Within, into, Math.Min(8, s.Alive));
                }
                continue;
            }
            // No way in yet: one company escorts the ram/works the gate; the rest form a close shielded staging line ready to surge.
            if (shielded && s.CannotForm(Formation.ShieldWall) == null) s.Formation = Formation.ShieldWall;
            if (atGate < (rising || ram ? 1 : 3)) { atGate++; HoldAt(s, gate.Pos + gate.Out * (ram ? 7 : 1.5f), -gate.Out, Math.Min(6, s.Alive)); }
            else { waiting++; HoldAt(s, gate.Pos + gate.Out * 24 + gate.Along * ((waiting % 2 == 0 ? 1 : -1) * 14 * ((waiting + 1) / 2)), -gate.Out); }
        }
    }

    static void HoldAt(Squad s, Vector2 at, Vector2 front, int cols = 0)
    {
        s.Order = Order.Hold;
        s.Target = null;
        s.Anchor = at;
        s.Front = front;
        if (cols > 0) s.Columns = cols;
    }

    /// Their nearest company to a place within the walls.
    Squad? NearestFoe(Squad s, Vector2 at, float within)
    {
        Squad? best = null;
        foreach (var o in Squads)
            if (o.Team != s.Team && o.Alive > 0 && Wall!.Inside(o.Center) && Vector2.Distance(o.Center, at) is float d && d < within) { within = d; best = o; }
        return best;
    }

    /// Over the wall: whoever is at hand, then the gatehouse if it is still shut, then the heart.
    void StormWithin(Fortress w, Squad s)
    {
        wayOf.Remove(s);
        if (s.Formation == Formation.ShieldWall) s.Formation = Formation.Line;
        bool onWall = s.Units.Count(u => u.Active && u.Lift > 2) * 2 > s.Alive;
        Unit? near = null;
        float bd = onWall ? 36 : 20;
        foreach (var u in Units)
            if (u.Team == 1 && u.Active && !u.Routing && (u.Lift > 2 == onWall || !onWall && u.Lift < 1) && Vector2.Distance(u.Pos, s.Center) is float d && d < bd) { bd = d; near = u; }
        if (near?.Squad is { } foe) { s.Order = Order.Charge; s.Target = foe; return; }
        FortressGate? shut = null;
        float gd = 55;
        foreach (var g in w.Gates)
            if (!g.Open && Vector2.Distance(g.Pos, s.Center) is float d && d < gd && (g.Ring == 0 || w.InnerRing.Length < 3 || w.InsideInner(s.Center))) { gd = d; shut = g; }
        if (shut != null) { HoldAt(s, shut.Pos - shut.Out * 4, -shut.Out, Math.Min(6, s.Alive)); return; }
        // An inner ring still shut: at its gate.
        if (w.InnerRing.Length >= 3 && !w.InsideInner(s.Center) && w.Gates.FirstOrDefault(g => g.Ring == 1) is { Open: false } inner)
        { HoldAt(s, inner.Pos + inner.Out * 1.5f, -inner.Out, Math.Min(6, s.Alive)); return; }
        var to = w.Heart - s.Center;
        HoldAt(s, w.Heart, to.LengthSquared() > 1 ? Vector2.Normalize(to) : Vector2.UnitY);
    }
}

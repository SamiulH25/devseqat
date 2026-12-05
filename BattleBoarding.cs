using Microsoft.Xna.Framework;

namespace Ironfield;

/// Hooks, planks and colours (docs/post-demo/NAVAL.md NV2): ships grapple, haul together and lay a plank; a ship is won
/// when her stern is held and her crew's nerve is gone, not when her last man dies.
public partial class Battle
{
    public const float HookReach = 10, HookTime = 6, CutTime = 4;
    readonly List<(Vessel A, Vessel B, float T)> grapples = new();

    /// The hooks in the air or biting now: the thrower, the caught, and how long since (for the screen).
    public IEnumerable<(Vessel A, Vessel B, float T)> Grapplings => grapples;

    /// The gap between two hulls' sides, metres.
    public static float Gap(Vessel a, Vessel b)
    {
        var onA = a.Clamp(b.Pos);
        return Vector2.Distance(onA, b.Clamp(onA));
    }

    public bool Linked(Vessel v)
    {
        foreach (var p in Planks)
            if (!p.Broken && (p.A == v || p.B == v)) return true;
        return false;
    }

    public bool Grappled(Vessel a, Vessel b) => Linked(a, b) || grapples.Any(g => g.A == a && g.B == b || g.A == b && g.B == a);

    void Grapples(float dt)
    {
        foreach (var v in Vessels)
            if (v.Afloat && v.Sinking <= 0 && v.Order is SeaOrder.Board or SeaOrder.Lash && v.Target is { Afloat: true, Sinking: <= 0 } w
                && !Grappled(v, w) && Gap(v, w) < HookReach && Vector2.Distance(v.Forward * v.Speed, w.Forward * w.Speed) < HookSpeed)
                grapples.Add(Aggressor(v, w) == v ? (v, w, 0) : (w, v, 0)); // the first of a grapple is the boarder
        for (int i = grapples.Count - 1; i >= 0; i--)
        {
            var (a, b, t) = grapples[i];
            if (!a.Afloat || !b.Afloat || a.Sinking > 0 || b.Sinking > 0 || Gap(a, b) > HookReach * 1.7f || a.Order == SeaOrder.Flee || b.Order == SeaOrder.Flee)
            {
                grapples.RemoveAt(i);
                continue;
            }
            grapples[i] = (a, b, t += dt);
            a.Speed *= 1 - MathF.Min(1, 1.5f * dt);
            b.Speed *= 1 - MathF.Min(1, 1.5f * dt);
            // haul her abreast: out to the side first, then up or down it, and swing her to lie along
            float off = MathHelper.WrapAngle(a.Yaw - b.Yaw);
            if (MathF.Abs(off) > MathHelper.PiOver2) off = MathHelper.WrapAngle(off + MathF.PI);
            var local = a.Local(b.Pos);
            float abreast = a.HalfBeam + b.HalfBeam + 1.5f, lap = MathF.Min(a.HalfLength, b.HalfLength) * 0.5f;
            float along = MathF.Abs(local.Y) < abreast - 1 ? local.X : MathHelper.Clamp(local.X, -lap, lap);
            var move = a.World(new(along, local.Y < 0 ? -abreast : abreast)) - b.Pos;
            var to = b.Pos + move * MathF.Min(1, 3.5f * dt / MathF.Max(0.01f, move.Length()));
            bool foul = Touches(a, b) >= 0 || Touches(b, a) >= 0;
            if (foul) to = b.Pos + Unit1(b.Pos - a.Pos) * 3 * dt;
            Carry(b, to, b.Yaw + MathHelper.Clamp(off, -0.4f * dt, 0.4f * dt));
            // alongside, or as near as she will come after a long haul
            bool lies = MathF.Abs(a.Local(b.Pos).X) <= lap + 2 && MathF.Abs(off) < 0.3f || t > HookTime * 4;
            if (t < HookTime || foul || !lies || Gap(a, b) > 4.5f) continue;
            var onA = a.Clamp(b.Pos);
            var onB = b.Clamp(onA);
            onA = a.Clamp(onB);
            var first = Lash(a, a.Local(Vector2.Lerp(onA, a.Pos, 0.03f)), b, b.Local(Vector2.Lerp(onB, b.Pos, 0.03f)));
            first.By = a;
            (a.Speed, a.Slip, a.Turn, b.Speed, b.Slip, b.Turn) = (0, default, 0, 0, default, 0); // made fast: or they slide into each other
            LaySide(first);
            (a.Jolt, b.Jolt) = (0.05f, -0.07f); // the hulls knock together
            Knocked(SeaKnockKind.Lash, (onA + onB) / 2, Unit1(b.Pos - a.Pos), 1.5f, a, b);
            a.Quiet = b.Quiet = 0;
            grapples.RemoveAt(i);
        }
        foreach (var v in Vessels) CutFree(v, dt);
    }

    /// Gangboards along the whole length where the two sides lie close, so boarding is a front and not one door.
    void LaySide(Plank first)
    {
        Vessel a = first.A, b = first.B;
        float side = MathF.Sign(a.Local(first.EndB).Y);
        var at = first.EndA;
        for (float x = -a.HalfLength * 0.7f; x <= a.HalfLength * 0.7f; x += Plank.Width)
        {
            var edge = a.Clamp(a.World(new(x, side * a.HalfBeam * 2)));
            var over = b.Clamp(edge);
            if (Vector2.Distance(edge, over) > Plank.Longest - 1 || Vector2.Distance(edge, at) < Plank.Width * 0.9f) continue;
            if (MathF.Abs(a.Rise(x) - b.Rise(b.Local(over).X)) > 1.5f) continue; // no board up a castle's side
            Lash(a, a.Local(Vector2.Lerp(edge, a.Pos, 0.03f)), b, b.Local(Vector2.Lerp(over, b.Pos, 0.03f))).By = a;
        }
    }

    /// Of two ships coming to hooks, which is the boarder: the one that rammed, else the only one sent to board, else the
    /// one bearing down faster, else the one with more men. `v` is sent to board or lash to `w`.
    Vessel Aggressor(Vessel v, Vessel w)
    {
        if (v.Rammed == w) return v;
        if (w.Rammed == v) return w;
        if (w.Target != v || w.Order is not (SeaOrder.Board or SeaOrder.Lash)) return v;
        var line = Unit1(w.Pos - v.Pos);
        float mine = Vector2.Dot(v.Forward * v.Speed, line), theirs = Vector2.Dot(w.Forward * w.Speed, -line);
        if (MathF.Abs(mine - theirs) > 0.5f) return mine > theirs ? v : w;
        return Standing(v.Squad) >= Standing(w.Squad) ? v : w;
    }

    /// Her sailors hack through the lines when she is ordered away, unless boarders stand over the plank.
    void CutFree(Vessel v, float dt)
    {
        bool wants = false;
        foreach (var p in Planks)
        {
            if (p.Broken || p.A != v && p.B != v) continue;
            var other = p.A == v ? p.B : p.A;
            if (v.Order is not (SeaOrder.Move or SeaOrder.Flee or SeaOrder.Shoot or SeaOrder.Burn or SeaOrder.Ram or SeaOrder.Follow)
                && !(v.Order == SeaOrder.Board && v.Target != other && other.Team == v.Team)) continue;
            wants = true;
        }
        v.CutTimer = !wants ? 0 : PlankHeld(v) ? v.CutTimer : v.CutTimer + dt;
        if (v.CutTimer < CutTime) return;
        Unlash(v);
    }

    void Unlash(Vessel v)
    {
        foreach (var p in Planks)
            if (p.A == v || p.B == v) p.Broken = true;
        grapples.RemoveAll(g => g.A == v || g.B == v);
        v.CutTimer = v.Quiet = 0;
    }

    /// The first plank on the way from one hull to another, over as many ships as it takes (null: no way across).
    (Plank Plank, bool FromA)? WayAcross(Vessel from, Vessel to)
    {
        if (Planks.Count == 0) return null;
        var seen = new HashSet<Vessel> { to };
        var queue = new Queue<Vessel>();
        queue.Enqueue(to); // searched from the far end, so the first plank that touches `from` is his next step
        while (queue.Count > 0)
        {
            var v = queue.Dequeue();
            foreach (var p in Planks)
            {
                if (p.Broken || p.A != v && p.B != v) continue;
                var next = p.A == v ? p.B : p.A;
                if (next == from) return (p, p.A == from);
                if (seen.Add(next)) queue.Enqueue(next);
            }
        }
        return null;
    }

    /// Whether the bulwark stops a man going over at p: not at the gate amidships, nor where a plank is laid.
    bool RailStops(Vessel v, Vector2 p)
    {
        if (!v.RailHolds(p)) return false;
        foreach (var plank in Planks)
            if (!plank.Broken && (plank.A == v && Vector2.DistanceSquared(plank.EndA, p) < Vessel.Gate * Vessel.Gate
                || plank.B == v && Vector2.DistanceSquared(plank.EndB, p) < Vessel.Gate * Vessel.Gate)) return false;
        return true;
    }

    /// Colours come down when boarders hold the stern and the crew's nerve is gone, or none of the crew are left standing.
    void Colours(float dt)
    {
        if (tick % 30 != 0) return;
        foreach (var v in Vessels)
        {
            if (!v.Afloat || v.Struck || v.Sinking > 0) continue;
            int foes = 0, own = 0, sternFoes = 0, sternOwn = 0;
            float nerve = 0;
            foreach (var u in Units)
            {
                if (!u.Active || u.Vessel != v) continue;
                bool stern = v.Local(u.Pos).X < -v.HalfLength * 0.45f;
                if (u.Team != v.Team) { foes++; if (stern) sternFoes++; }
                else if (!u.Routing) { own++; nerve += u.Morale; if (stern) sternOwn++; }
            }
            if (foes < 3) continue;
            bool gone = own * 3 <= foes || nerve / MathF.Max(1, own) < 40;
            bool held = sternFoes >= 3 && sternFoes > sternOwn;
            if (own == 0 || gone && (held || own * 6 <= foes)) Strike(v);
        }
    }

    /// A company whose own ship is lost to it takes over the unmanned deck of its side that it stands on.
    void TakeDecks()
    {
        foreach (var home in Vessels)
        {
            if (home.Squad is not { } s || Fighting(home) && s.Units.Any(u => u.Active && u.Vessel == home)) continue;
            var on = s.Units.FirstOrDefault(u => u.Active && u.Vessel is { Afloat: true, Sinking: <= 0 } w && w != home && w.Team == s.Team && w.Squad == null)?.Vessel;
            if (on == null) continue;
            (home.Squad, on.Squad, s.Ship, on.Struck) = (null, s, on, false);
            (s.Order, s.Target, s.Anchor) = (Order.Hold, null, on.Pos);
            Helm(on, SeaOrder.Hold, null, default);
            Log($"{s.Name} take over {on.Name}.");
        }
    }

    /// A beaten fleet's ships that are still afloat give up.
    void Surrender(int team)
    {
        foreach (var v in Vessels)
            if (v.Team == team && Fighting(v) && v.Squad != null)
                Strike(v, Units.Any(u => u.Active && u.Team != team && u.Vessel == v) ? SeaWay.Board : SeaWay.Shoot);
    }

    void Strike(Vessel v, SeaWay way = SeaWay.Board)
    {
        int captor = 1 - v.Team;
        foreach (var u in Units)
            if (u.Active && u.Vessel == v && u.Team == v.Team) u.Yielded = u.Fled = true;
        Log($"{v.Name} strikes her colours.");
        v.Struck = true;
        v.LostBy = way;
        v.Crew = 0; // her sailors give up with her
        v.Team = captor;
        v.Squad = null;
        Helm(v, SeaOrder.Hold, null, default);
        // a prize crew crosses from a ship lashed to her, so she can be sailed again
        if (Vessels.FirstOrDefault(o => o != v && o.Team == captor && Linked(o, v)) is { } by)
        {
            float lent = MathF.Min(by.Crew * 0.4f, v.Def.Crew);
            by.Crew -= lent;
            v.Crew = lent;
        }
    }

    /// A ship ordered to flee that clears the edge of the sea is gone, with everyone aboard.
    void Escapes()
    {
        foreach (var v in Vessels)
        {
            if (!v.Afloat || v.Order != SeaOrder.Flee || v.Pos.Length() < SeaRadius || Linked(v)) continue;
            v.Escaped = true;
            v.LostBy ??= SeaWay.Outsail;
            foreach (var u in Units)
                if (u.Active && u.Vessel == v) u.Fled = true;
            Log($"{v.Name} gets away.");
        }
    }

    /// A man in mail or plate sinks; a lighter one swims, and a friendly ship close by pulls him out (alive, out of the fight).
    internal void LoseOverboard(Unit u)
    {
        Overboard++;
        u.Overboard = true;
        Log($"A man of {u.Squad?.Name} goes over the side.");
        bool light = u.Type.Coat is not (CoatKind.Mail or CoatKind.Scale or CoatKind.Plate);
        if (light && Vessels.Any(v => v.Afloat && v.Sinking <= 0 && v.Team == u.Team && Vector2.Distance(v.Clamp(u.Pos), u.Pos) < 12))
        {
            u.Fled = true;
            PulledOut++;
            return;
        }
        if (u.Team == 0 && u.SoldierId != 0 && Player.Active && u != Player && Vector2.Distance(Player.Pos, u.Pos) < ReachOver)
        {
            u.Fled = true;
            PulledOut++;
            Log($"You catch {NameOf(u)} by the collar and haul him back.");
            Speak(u, "man_saved");
            PlayerHit = ("YOU HAUL HIM BACK", Time);
            return;
        }
        FellDead(u);
    }

    /// How near you must be to catch a named man going over, whatever he wears.
    public const float ReachOver = 4;

    /// Dead with no blow struck: drowned, or taken by an engine's shot.
    void FellDead(Unit u)
    {
        u.Dead = true;
        FellFromRanks(u);
        u.DiedAt = Time;
        u.DiedFrom = u.Pos;
        u.Hp = 0;
        u.Action = UnitAction.None;
        u.Vel = u.Wish = Vector2.Zero;
    }
}

using Microsoft.Xna.Framework;

namespace Ironfield;

/// What a people's elite troops visibly do (docs/pre-demo/DOCTRINES.md). A troop with a doctrine has no stat passives.
public enum Doctrine { None, OathGround, BloodDebt, FalseFlight }

/// Battle: doctrines. Men trigger their own; False flight can also be ordered. Rank 1-3 = tier IV-VI.
public sealed partial class Battle
{
    /// The doctrine of a troop's people and arm. Knight orders, mages and subcultures have none yet.
    public static Doctrine DoctrineFor(UnitType t) => (t.StyleRank == 0 && !HoldsEarly(t)) || t.Order != "" || t.Class == UnitClass.Caster ? Doctrine.None
        : t.Culture switch
        {
            "azure" when t.Mount == null && t.Ammo == 0 => Doctrine.OathGround,
            "northern" when t.Mount == null && t.Ammo == 0 => Doctrine.BloodDebt,
            "steppe" when t.Mount != null && t.Ammo > 0 => Doctrine.FalseFlight,
            _ => Doctrine.None,
        };

    /// Brevon's front line stops at tier III and still keeps its oath: it holds while the horse rides.
    static bool HoldsEarly(UnitType t) => t.Culture == "azure" && t.Tier == 3 && t.Mount == null && t.Ammo == 0 && !t.Noble;

    /// Name, card tag and the one line every screen shows.
    public static (string Name, string Tag, string Line) DoctrineText(Doctrine d) => d switch
    {
        Doctrine.OathGround => ("Oath-ground", "OATH", "Halted in good order, nothing throws or pushes them back."),
        Doctrine.BloodDebt => ("Blood-debt", "BLOOD", "When many comrades fall, they surge at the killers."),
        Doctrine.FalseFlight => ("False flight", "FLIGHT", "Charged, they ride away shooting, then turn."),
        _ => ("", "", ""),
    };

    /// What the next ranks add, for the promotion screen.
    public static string DoctrineGrowth(Doctrine d, int rank) => (d, rank) switch
    {
        (Doctrine.OathGround, 2) => "Flank blows and losses shake them less.",
        (Doctrine.OathGround, 3) => "Companies beside them cannot break.",
        (Doctrine.BloodDebt, 2) => "The surge strikes harder and lasts longer.",
        (Doctrine.BloodDebt, 3) => "Nothing frightens them while they surge.",
        (Doctrine.FalseFlight, 2) => "They draw the chase further.",
        (Doctrine.FalseFlight, 3) => "Chasers lose their ranks and their heart.",
        _ => "",
    };

    static Doctrine DoctrineOf(Squad s) => s.Units.Count > 0 ? s.Units[0].Type.Doctrine : Doctrine.None;
    static int DoctrineRank(Squad s) => s.Units.Count > 0 ? Math.Max(1, s.Units[0].Type.StyleRank) : 0;

    /// Its doctrine is at work now.
    public bool DoctrineOn(Squad s) => Time < s.DoctrineUntil;

    /// A man holding his oath-ground: nothing throws or shoves him.
    bool Oathbound(Unit u) => u.Type.Doctrine == Doctrine.OathGround && !u.Routing && u.Squad is { } s && DoctrineOn(s);

    /// How far a company of Oath-ground VI holds its neighbours.
    public const float OathReach = 20;

    int doctrineTick;

    void UpdateDoctrines()
    {
        if (doctrineTick++ % 15 != 0) return;
        foreach (var s in Squads) s.OathHeld = false;
        foreach (var s in Squads)
        {
            if (s.Alive < 4) continue;
            switch (DoctrineOf(s))
            {
                case Doctrine.OathGround: HoldOath(s); break;
                case Doctrine.FalseFlight:
                    if (s.FlightFrom != null && !DoctrineOn(s)) EndFlight(s);
                    else if (s.Order != Order.Follow && Time >= s.DoctrineAgain && Chaser(s) is Squad c) StartFlight(s, c);
                    break;
            }
        }
    }

    void HoldOath(Squad s)
    {
        if (s.Order != Order.Hold || s.Marching || s.Broken || s.Formation == Formation.Loose) return;
        if (!DoctrineOn(s) && s.InContact && s.Team == 0) Log($"The {s.Name} keep their oath-ground.");
        s.DoctrineUntil = Time + 0.5f;
        int r = DoctrineRank(s);
        if (r >= 2) Lay(s, "oath_ground", 1, 0.6f);
        if (r < 3) return;
        foreach (var o in Squads)
            if (o.Team == s.Team && Vector2.DistanceSquared(o.Center, s.Center) < (OathReach + o.Radius) * (OathReach + o.Radius)) o.OathHeld = true;
    }

    /// A timed effect from a doctrine (BattleEffects.cs reads it as any other).
    void Lay(Squad s, string id, float k, float seconds)
    {
        var e = Effects.Get(id);
        s.Timed.RemoveAll(t => t.Effect == e);
        s.Timed.Add(new TimedEffect(e, k, Time + seconds, id));
        anyAura = true;
        RefreshMods(s);
    }

    /// Blood-debt: a man of the company fell to a blade. Enough comrades close together call it in.
    void BloodSpilt(Unit t, Unit killer)
    {
        if (t.Squad is not { } s || t.Type.Doctrine != Doctrine.BloodDebt || killer.Team == t.Team || killer.Squad is not { } foe
            || Vector2.DistanceSquared(killer.Pos, t.Pos) > 25) return;
        s.Debt = s.Debt * MathF.Exp(-(Time - s.DebtAt) / 8) + 1;
        s.DebtAt = Time;
        if (Time < s.DoctrineAgain || s.Alive < 4 || (s.Debt < MathF.Max(4, s.StartCount * 0.1f))) return;
        int r = t.Type.StyleRank;
        float seconds = 4 + 4 * r;
        s.DoctrineUntil = Time + seconds;
        s.DoctrineAgain = Time + 35;
        s.Debt = 0;
        Lay(s, "blood_debt", r == 1 ? 0.7f : 1, seconds);
        if (r >= 3) Lay(s, "blood_unbroken", 1, seconds);
        if (s.Works == null && s.BreakOffUntil <= Time) { s.Order = Order.Charge; s.Target = foe; } // they leave their place for it
        Sound(Cue.Cheer, s.Center);
        Log(s.Team == 0 ? $"Blood-debt! The {s.Name} go at the killers." : $"The enemy {s.Name} surge for blood!");
    }

    /// An enemy company without bows closing on this one from near by.
    Squad? Chaser(Squad s)
    {
        foreach (var o in Squads)
        {
            if (o.Team == s.Team || o.Alive < 4 || o.Units[0].Type.Ammo > 0 || !Visible(o, s.Team)) continue;
            var to = s.Center - o.Center;
            float d = to.Length();
            if (d < 1 || d - o.Radius - s.Radius > 14) continue;
            var vel = Vector2.Zero;
            foreach (var u in o.Units) if (u.Active) vel += u.Vel;
            if (Vector2.Dot(vel / o.Alive, to / d) > 1) return o;
        }
        return null;
    }

    /// Why a company cannot feign flight now (null: it can).
    public string? CannotFeign(Squad s)
    {
        if (s.Alive < 4 || DoctrineOf(s) != Doctrine.FalseFlight) return "THEY DO NOT KNOW THE FALSE FLIGHT";
        if (DoctrineOn(s)) return "THEY ARE ALREADY AWAY";
        if (Time < s.DoctrineAgain) return "THEIR HORSES MUST RECOVER";
        return null;
    }

    /// Your order: away from the nearest enemy company.
    public string? FeignFlight(Squad s, bool record = true)
    {
        if (CannotFeign(s) is string no) return no;
        Squad? near = null;
        foreach (var o in Squads)
            if (o.Team != s.Team && o.Alive > 0 && (near == null || Vector2.DistanceSquared(o.Center, s.Center) < Vector2.DistanceSquared(near.Center, s.Center))) near = o;
        if (near == null) return "NO ONE TO FLEE FROM";
        if (record && Recording != null) (flightRecords ??= new()).Add(Squads.IndexOf(s));
        StartFlight(s, near);
        return null;
    }

    /// Flights ordered this tick, for the replay.
    List<int>? flightRecords;

    void StartFlight(Squad s, Squad from)
    {
        float seconds = 4 + DoctrineRank(s);
        s.FlightFrom = from;
        s.DoctrineUntil = Time + seconds;
        s.DoctrineAgain = Time + 30;
        Lay(s, "false_flight", 1, seconds);
        Log(s.Team == 0 ? $"The {s.Name} wheel away, shooting." : $"The enemy {s.Name} turn and run. Or do they?");
    }

    /// The turn: they stand to face the chase; the finest catch it strung out.
    void EndFlight(Squad s)
    {
        var from = s.FlightFrom!;
        s.FlightFrom = null;
        var to = from.Center - s.Center;
        if (to.LengthSquared() > 1) s.Front = Vector2.Normalize(to);
        if (s.Order == Order.Hold) s.Anchor = s.Center;
        if (DoctrineRank(s) < 3 || from.Alive == 0 || to.Length() > 45) return;
        from.Formed = MathF.Max(0, from.Formed - 0.35f);
        foreach (var u in from.Units) if (u.Active && !u.IsLeader) u.Morale = MathF.Max(0, u.Morale - 10);
    }

    /// A rider of a company in false flight: away from the chaser, bending in from the field's edge (he shoots as he goes).
    bool Feigning(Unit u, Squad s)
    {
        if (s.FlightFrom is not { } from || !DoctrineOn(s)) return false;
        var away = s.Center - from.Center;
        away = away.LengthSquared() > 1e-3f ? Vector2.Normalize(away) : -s.Front;
        if (u.Pos.Length() > MapRadius - 30)
        {
            var inward = -Vector2.Normalize(u.Pos);
            var side = new Vector2(-inward.Y, inward.X);
            away = Vector2.Normalize((Vector2.Dot(side, away) >= 0 ? side : -side) + inward * 0.5f);
        }
        u.Couched = false;
        u.Cav = CavState.Charge;
        u.Wish = Vector2.Normalize(Via(u, u.Pos + away * 12) - u.Pos + new Vector2(1e-4f, 0)) * u.Horse!.Gallop;
        return true;
    }
}

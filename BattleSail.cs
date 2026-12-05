using Microsoft.Xna.Framework;

namespace Ironfield;

/// The water a sea fight is fought on (docs/post-demo/NAVAL.md NV1).
public enum SeaField { Open, Coastal, Estuary, Harbour }

/// What a ship is told to do. Her master and sailors do it without further orders. Hand: speed and turn set directly (tests).
public enum SeaOrder { Hand, Hold, Move, Ram, Board, Lash, Shoot, Burn, Flee, Pass, Follow }

public sealed class CrewSpec
{
    public string Troop = "";
    public int Count;
    /// The land company these men came from (0: none), for the count ashore.
    public int Company;
}

public sealed class ShipSpec
{
    public string Hull = "cog", Name = "";
    public int Team;
    public float X, Y, Yaw;
    public List<CrewSpec> Men = new();
}

public sealed class NavalSpec
{
    public SeaField Field;
    /// The swell, 0 calm to 1 rough.
    public float State = 0.4f;
    public List<ShipSpec> Ships = new();
    /// Your captain sails on the first ship of side 0.
    public bool Captain;
}

/// One ship's tally: where she ended, and her men by the land company they came from (Company, Start, Standing, Fallen).
public sealed record VesselResult(string Name, string Hull, int Team, int EndTeam, float Hull01, bool Sunk, bool Struck, bool Escaped,
    SeaWay? LostBy, IReadOnlyList<(int Company, int Start, int Standing, int Fallen)> Companies);

/// Battle at sea: wind, sails and oars, shoals and shores (NV1). The helm carries out each ship's order.
public partial class Battle
{
    public const float SeaRadius = 220, SeaTimeLimit = 600;
    /// How much brisker ships go and turn than the figures in ships.json (the owner's feel pass, 2026-12-04).
    public const float SeaPace = 1.8f, SeaHandiness = 1.35f;
    /// What a middling hull gathers and loses of her way, m/s each second (heavy and committed: the owner, 2026-12-04).
    public const float GatherWay = 1, LoseWay = 0.8f;
    public bool AtSea => Vessels.Count > 0;
    public SeaField Field;
    /// Where the wind blows to, times its strength (0-1). It shifts slowly.
    public Vector2 Wind;
    float windDir, windStrength, windTimer;
    List<Replay.ShipOrder>? shipRecords;

    void SetupNaval()
    {
        var spec = Options.Naval!;
        Field = spec.Field;
        SetSea(spec.State);
        windDir = Weather.WindDir;
        windStrength = Weather.Wind;
        Wind = new Vector2(MathF.Cos(windDir), MathF.Sin(windDir)) * windStrength;
        // the captains stay out of it until they have a deck to stand on (NV4)
        Player.Pos = new(0, -SeaRadius);
        EnemyCaptain.Pos = new(0, SeaRadius);
        Player.Fled = EnemyCaptain.Fled = true;
        MapRadius = SeaRadius;
        foreach (var s in spec.Ships)
        {
            var v = AddShip(Hulls.Get(s.Hull), s.Team, new(s.X, s.Y), s.Yaw);
            v.Pos = ClearBerth(v);
            v.Ride(Sea!, Time);
            if (s.Name.Length > 0) v.Name = s.Name;
            else if (Vessels.Count(o => o != v && o.Def == v.Def && o.Team == v.Team) is > 0 and var same) v.Name = $"{v.Def.Name} {same + 1}";
            Man(v, s.Men);
        }
        if (spec.Captain) PutCaptainAboard();
        UpdateCentroids();
    }

    /// The nearest spot to where she was drawn up that keeps her whole length clear of shore, mole and rocks.
    Vector2 ClearBerth(Vessel v)
    {
        for (float off = 0; off <= 60; off += 3)
            for (int way = 0; way < 8; way++)
            {
                // toward the middle of the water first: along her own heading
                float a = v.Yaw + way * MathF.PI / 4;
                var at = v.Pos + new Vector2(MathF.Cos(a), MathF.Sin(a)) * off;
                if (BerthClear(v, at)) return at;
            }
        return v.Pos;
    }

    public bool BerthClear(Vessel v, Vector2 at)
    {
        var f = new Vector2(MathF.Cos(v.Yaw), MathF.Sin(v.Yaw));
        var side = new Vector2(-f.Y, f.X) * (v.HalfBeam + 4);
        for (float s = -v.HalfLength - 6; s <= v.HalfLength + 6; s += 3)
            foreach (var p in new[] { at + f * s, at + f * s + side, at + f * s - side })
                if (Depth(p) < MathF.Max(0.5f, v.Def.Draft)) return false;
        return true;
    }

    public Vessel AddShip(HullDef def, int team, Vector2 pos, float yaw)
    {
        if (Sea == null) SetSea(0);
        var v = new Vessel(def, team, pos, yaw) { Id = Vessels.Count };
        v.Ride(Sea!, Time);
        Vessels.Add(v);
        return v;
    }

    /// Put her men aboard under one order: blades in front, bows and mages behind them (NV1b), no more than her hold.
    public Squad Man(Vessel v, IReadOnlyList<CrewSpec> men)
    {
        var parts = men.Where(m => m.Count > 0).Select(m => (Type: Troops.Get(m.Troop), m.Count, m.Company))
            .OrderBy(m => m.Type.Ammo > 0 || m.Type.Class == UnitClass.Caster ? 1 : 0).ToList();
        int room = v.Def.Hold;
        for (int i = 0; i < parts.Count; i++)
        {
            int n = Math.Min(parts[i].Count, room);
            parts[i] = (parts[i].Type, n, parts[i].Company);
            room -= n;
        }
        parts.RemoveAll(p => p.Count == 0);
        int total = parts.Sum(p => p.Count), cols = Math.Clamp((int)(v.Def.Length * 0.55f / 1.3f), 4, 16);
        var s = AddAboard(v, v.Team, parts.Select(p => (p.Type, p.Count)).ToArray(), new(0, v.HalfBeam - 1.5f), Math.Min(cols, total), Vector2.UnitY);
        s.Name = v.Name; // her people are one company, and go by her name
        int at = 0;
        foreach (var p in parts)
            for (int i = 0; i < p.Count; i++) s.Units[at++].FromCompany = p.Company;
        v.Complement = s.Units.ToList();
        return s;
    }

    /// Give a ship her order. Yours are recorded for the replay; the AI's repeat by themselves.
    public void OrderShip(Vessel v, SeaOrder order, Vessel? target = null, Vector2 goal = default)
    {
        Helm(v, order, target, goal);
        v.Post = SeaPost.None; // your own word overrides her post
        if (Recording != null) (shipRecords ??= new()).Add(new Replay.ShipOrder { Ship = v.Id, Order = order, Target = target?.Id ?? -1, Goal = goal });
    }

    void Helm(Vessel v, SeaOrder order, Vessel? target, Vector2 goal) => (v.Order, v.Target, v.Goal) = (order, target, goal);

    /// Everything at sea that happens before the grid is built (BattleDecks.cs calls it).
    void SeaTick(float dt)
    {
        ShiftWind(dt);
        foreach (var v in Vessels) v.Jolt *= MathF.Exp(-0.8f * dt);
        if (!NoAdmirals && (generalTimer -= dt) <= 0) { generalTimer = 1; SeaGeneral(); Squadrons(); }
        foreach (var v in Vessels)
        {
            if (!v.Afloat) continue;
            if (v.Order == SeaOrder.Hand)
            {
                if (v.Speed != 0 || v.Turn != 0) Carry(v, v.Pos + v.Forward * v.Speed * dt, v.Yaw + v.Turn * dt);
            }
            else Sail(v, dt);
        }
        if (AtHelm && !Player.Active) LeaveHelm();
        Collide(dt);
        Unfoul();
        Grapples(dt);
        FirstAcross();
        if (tick % 60 == 0) TakeDecks();
        if (tick % 60 == 0)
            foreach (var v in Vessels)
                if (v.Afloat && v.Order != SeaOrder.Hand) ComeFree(v);
        Burning(dt);
        Shooting(dt);
        Colours(dt);
        Escapes();
    }

    void ShiftWind(float dt)
    {
        if (windStrength <= 0 || (windTimer -= dt) > 0) return;
        windTimer = 5;
        windDir += (rng.NextSingle() - 0.5f) * 0.2f;
        windStrength = MathHelper.Clamp(windStrength + (rng.NextSingle() - 0.5f) * 0.08f, 0.15f, 1);
        Wind = new Vector2(MathF.Cos(windDir), MathF.Sin(windDir)) * windStrength;
    }

    /// The share of her sail's best she makes on this heading: most running before the wind, none within 45 degrees of it.
    public float SailShare(Vector2 heading)
    {
        if (Wind == Vector2.Zero) return 0;
        float along = Vector2.Dot(heading, Vector2.Normalize(Wind));
        return along > -0.7f ? MathHelper.Lerp(0.35f, 1, (along + 0.7f) / 1.7f) : 0;
    }

    /// Her best on a heading: the stronger of canvas and oars, and half of the other on top, so a fair wind tells even in a galley.
    public float TopSpeed(Vessel v, Vector2 heading, out bool rowing)
    {
        float sail = v.Def.Sail * Wind.Length() * SailShare(heading);
        float oars = v.Def.Oars * v.Oars * v.CrewShare * (v.Blood > 0 ? 0.6f : 1) * (v.Stamina > 0 ? 1 : 0.35f);
        rowing = oars > sail;
        return (MathF.Max(sail, oars) + 0.5f * MathF.Min(sail, oars)) * SeaPace * (v.Hp < v.Def.Hp * 0.4f ? 0.7f : 1);
    }

    void Sail(Vessel v, float dt)
    {
        bool bound = Linked(v) || v.Sinking > 0;
        var (heading, throttle) = bound ? (v.Forward, 0f) : Helmed(v) ?? Steer(v);
        float wanted = MathF.Atan2(heading.Y, heading.X), off = MathHelper.WrapAngle(wanted - v.Yaw);
        float rate = v.Def.Turn * SeaHandiness * MathHelper.Clamp(0.35f + MathF.Abs(v.Speed) / 6, 0, 1) * (0.3f + 0.7f * v.CrewShare);
        // The rudder takes time to bite and to come off, and way takes time to gather and to lose: both more in a big hull.
        float heft = v.Heft;
        if (Linked(v)) (v.Speed, v.Turn) = (0, 0); // locked hulls neither drive nor swing
        float wantTurn = throttle != 0 ? MathHelper.Clamp(off * 1.6f, -rate, rate) : 0;
        float swing = rate / (0.8f * MathF.Sqrt(heft)) * dt;
        v.Turn += MathHelper.Clamp(wantTurn - v.Turn, -swing, swing);
        float turn = v.Turn * dt;
        float top = TopSpeed(v, v.Forward, out bool rowing);
        float target = top * throttle * MathHelper.Clamp(1.2f - MathF.Abs(off) / MathF.PI, 0.3f, 1);
        float heave = MathF.Pow(heft, 0.7f);
        float gain = GatherWay / heave * (1 + Wind.Length() * SailShare(v.Forward)) * dt, // a filled sail gets her going sooner
             lose = bound ? 4.5f * dt : (throttle < 0 ? 2 : 1) * LoseWay / heave * dt;
        // gathering is more way in the direction she already goes; anything else is checking her
        bool gathering = MathF.Abs(target) > MathF.Abs(v.Speed) && target * v.Speed >= 0;
        float step = gathering ? gain : lose;
        v.Speed += MathHelper.Clamp(target - v.Speed, -step, step);
        v.Stamina = MathHelper.Clamp(v.Stamina + (rowing && throttle > 0.5f ? -dt / 90 : dt / 60), 0, 1);
        var drift = Wind * (bound ? 0.25f : 0.35f); // leeway: she is set down the wind
        // her bow comes round before her way does
        var keel = v.Forward;
        v.Slip += (keel - Vessel.Rotate(keel, turn)) * v.Speed;
        v.Slip *= MathF.Exp(-(bound ? 3 : 1.1f / heft) * dt);
        var to = v.Pos + (v.Forward * v.Speed + v.Slip + drift) * dt;
        // close aboard her mark the sailors sweep and pole her sideways onto it: no hull has to turn a perfect circle to lay alongside
        if (!bound && v.Order is SeaOrder.Board or SeaOrder.Lash && v.Target is { Afloat: true } near && Gap(v, near) is > 1.5f and < 22)
            to += Unit1(near.Pos - v.Pos) * 0.9f * v.CrewShare * dt;
        v.Aground = false;
        if (Shoals(v, to, v.Yaw + turn))
        {
            // aground: only a move into deeper water is allowed, so she can be rowed off the way she came
            if (Depth(to) <= Depth(v.Pos) + 1e-4f)
            {
                if (MathF.Abs(v.Speed) > 3) v.Hp -= v.Speed * v.Speed * 4;
                if (MathF.Abs(v.Speed) > 1) Knocked(SeaKnockKind.Ground, v.World(new(MathF.Sign(v.Speed) * v.HalfLength, 0)), v.Forward * MathF.Sign(v.Speed), MathF.Abs(v.Speed), v, v);
                v.Speed = -0.4f * MathF.Sign(v.Speed);
                v.Slip = Vector2.Zero;
                v.Turn = 0;
                v.Aground = true;
                return;
            }
        }
        if (turn != 0 || to != v.Pos) Carry(v, to, v.Yaw + turn);
    }

    /// Where her master points her and how hard he drives, from her order.
    (Vector2 Heading, float Throttle) Steer(Vessel v)
    {
        var foe = v.Target is { Afloat: true } t ? t : null;
        Vector2 aim;
        float throttle = 1;
        switch (v.Order)
        {
            case SeaOrder.Move:
                aim = v.Goal; // her master takes the way off early enough to fetch up there
                float carries = v.Speed * v.Speed * MathF.Pow(v.Heft, 0.7f) / (2 * LoseWay);
                if (Vector2.Distance(v.Pos, aim) < 5 + carries) throttle = 0;
                break;
            case SeaOrder.Flee:
                var from = foe?.Pos ?? Vector2.Zero;
                aim = v.Pos + Unit1(v.Pos - from) * 60;
                break;
            case SeaOrder.Pass when foe != null:
                // run close down her side, shooting, and on past
                var rel = v.Pos - foe.Pos;
                var abeam = new Vector2(-v.Forward.Y, v.Forward.X);
                if (Vector2.Dot(abeam, rel) < 0) abeam = -abeam;
                if (Vector2.Dot(-rel, v.Forward) > 0) aim = foe.Pos + abeam * (v.HalfBeam + foe.HalfBeam + 12);
                else if (rel.Length() < 70) aim = v.Pos + v.Forward * 40;
                else { v.Order = SeaOrder.Hold; return (v.Forward, 0); }
                break;
            case SeaOrder.Follow when foe != null:
                // astern of her leader, each on her own quarter
                var astern = foe.Pos - foe.Forward * (foe.HalfLength + v.HalfLength + 12)
                    + new Vector2(-foe.Forward.Y, foe.Forward.X) * (v.Id % 2 == 0 ? 14 : -14);
                aim = astern;
                float off = Vector2.Distance(v.Pos, astern);
                throttle = off < 10 ? 0 : off < 28 ? 0.55f : 1;
                break;
            case SeaOrder.Ram when foe != null:
                aim = foe.Pos + foe.Forward * foe.Speed * MathF.Min(6, Vector2.Distance(v.Pos, foe.Pos) / MathF.Max(1, v.Speed));
                break;
            case SeaOrder.Board or SeaOrder.Lash when foe != null:
                float gap = Gap(v, foe);
                aim = foe.Pos + foe.Forward * foe.Speed * 3;
                if (gap < 12) { aim = foe.Pos; throttle = gap < 4 ? 0.15f : 0.6f; }
                break;
            case SeaOrder.Shoot or SeaOrder.Burn when foe != null:
                float want = v.Order == SeaOrder.Burn ? 26 : 38, d = Vector2.Distance(v.Pos, foe.Pos);
                var to = Unit1(foe.Pos - v.Pos);
                var side = new Vector2(-to.Y, to.X);
                if (Vector2.Dot(side, v.Forward) < 0) side = -side;
                aim = v.Pos + (side + to * MathHelper.Clamp((d - want) / 15, -1, 1)) * 40; // circle at the wanted range
                break;
            default: return (v.Forward, 0);
        }
        // the wind gauge: a hull that lives by her sail comes at a distant mark from windward
        if (foe != null && windStrength > 0 && v.Def.Sail > v.Def.Oars && v.Order is SeaOrder.Board or SeaOrder.Shoot or SeaOrder.Burn && Vector2.Distance(v.Pos, foe.Pos) > 80)
            aim = foe.Pos - Vector2.Normalize(Wind) * 40;
        var heading = Unit1(aim - v.Pos);
        // beating to windward under sail alone: come at it on a slant
        if (windStrength > 0 && SailShare(heading) == 0 && v.Def.Oars * v.CrewShare < 1.5f)
        {
            var wind = Vector2.Normalize(Wind);
            var across = new Vector2(-wind.Y, wind.X);
            heading = Unit1(-wind * 0.6f + across * (Vector2.Dot(across, heading) >= 0 ? 0.8f : -0.8f));
        }
        return (Avoid(v, heading, foe), throttle);
    }

    static Vector2 Unit1(Vector2 d) => d.LengthSquared() > 1e-6f ? Vector2.Normalize(d) : Vector2.UnitX;

    /// Turn off friends and shallow water (her mark excepted).
    Vector2 Avoid(Vessel v, Vector2 heading, Vessel? mark)
    {
        var push = Vector2.Zero;
        foreach (var o in Vessels)
        {
            if (o == v || o.Sunk || o.Escaped || o == mark || o.Team != v.Team && v.Order is SeaOrder.Board or SeaOrder.Ram) continue;
            var away = v.Pos - o.Pos;
            float d = away.Length(), clear = v.HalfLength + o.HalfLength + 6;
            if (d < clear && Vector2.Dot(-away, heading) > 0) push += away / MathF.Max(1, d) * (1 - d / clear) * 2;
        }
        heading = Unit1(heading + push);
        float ahead = v.HalfLength + 20;
        if (Depth(v.Pos + heading * ahead) >= v.Def.Draft + 0.3f) return heading;
        foreach (float a in new[] { 0.7f, -0.7f, 1.4f, -1.4f, 2.4f, -2.4f })
            if (Vessel.Rotate(heading, a) is var h && Depth(v.Pos + h * ahead) >= v.Def.Draft + 0.3f) return h;
        return -heading;
    }

    /// Depth of water at p, metres (0 and below: land, quay or mole).
    public float Depth(Vector2 p) => Field switch
    {
        SeaField.Coastal => MathF.Min((110 - p.Y) / 10, MathF.Min(Vector2.Distance(p, new(-60, 40)) / 8, Vector2.Distance(p, new(70, 10)) / 8)),
        SeaField.Estuary => (80 - MathF.Abs(p.X)) / 8,
        // jetties and moored boats fill the strip off the quay; the mole stands on a rubble foot
        SeaField.Harbour => p.Y > 91 || MathF.Abs(p.Y - 60) < 5 && p.X is > -82 and < 12 ? 0 : MathF.Min(8, (100 - p.Y) / 4 + 2),
        _ => 30,
    };

    bool Shoals(Vessel v, Vector2 at, float yaw)
    {
        var f = new Vector2(MathF.Cos(yaw), MathF.Sin(yaw)) * v.HalfLength * 0.9f;
        return Depth(at) < v.Def.Draft || Depth(at + f) < v.Def.Draft || Depth(at - f) < v.Def.Draft;
    }
}

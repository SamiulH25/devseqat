using Microsoft.Xna.Framework;

namespace Ironfield;

/// Battle: the Black Flame in Vespra's noble line (troop traits "hollow1" to "hollow3", docs/pre-demo/TROOP_DESIGN.md). Each man
/// carries about a tenth of what the captain's Black Flame forms do (Data/forms.json): the Signorial Cadets smoulder (I: a blow
/// scorches the foe and the man beside him), the Hollow Squires devour and burn at their feet (II: a share of each blow comes back
/// as health, and foes within reach of them burn), the Hollow Knights burst when they fall and call the foot near them to hold and
/// strike harder (III). The price is a blood tithe: a company that is neither at blows nor being struck for a few seconds has the
/// flame turn on its own men, very slowly and never to the death; the first blow or wound brings the fire back, and while it is
/// down none of the rest holds. Nothing here draws from the battle's dice, so replays stay exact.
public sealed partial class Battle
{
    /// The ranks as a troop card tells them.
    public static readonly (string Trait, string Name, string Line)[] HollowTraits =
    {
        ("hollow1", "BLACK FLAME I", "Smoulders: a blow scorches the foe and the man beside him. Out of the blows, the flame feeds on its own men."),
        ("hollow2", "BLACK FLAME II", "Devours a share of every blow as health, and black fire burns foes at their feet. Out of the blows, it feeds on them."),
        ("hollow3", "BLACK FLAME III", "A burst of black fire when he falls; foot near him hold and hit harder. Out of the blows, it feeds on them."),
    };

    /// A troop's rank of the Black Flame, 0 to 3.
    public static int HollowRankOf(UnitType t) => t.Has("hollow3") ? 3 : t.Has("hollow2") ? 2 : t.Has("hollow1") ? 1 : 0;

    // By rank, 0 (none) to III.
    /// A blow leaves the foe struck and the man beside him burning, this many hit points a second for HollowScorch seconds
    /// (the burns of many men do not add); the man beside also takes this share of the blow outright, unless his attacker
    /// has a sweep of his own (a greatsword's style carries into him already).
    static readonly float[] HollowScorchDps = { 0, 0.8f, 1, 1.2f }, HollowSplash = { 0, 0.1f, 0.12f, 0.15f };
    /// Devour: the share of the damage a blow does that comes back to the man as health.
    static readonly float[] HollowDevour = { 0, 0, 0.06f, 0.1f };
    /// Black fire underfoot: foes this near (m) burn at this many hit points a second, however many such men stand over them.
    static readonly float[] HollowFireReach = { 0, 0, 1.5f, 2 }, HollowFireDps = { 0, 0, 0.8f, 1.2f };
    public const float HollowScorch = 3, HollowBeside = 1.8f;
    /// The burst when a Knight falls: how far it reaches, how many foes, what it does to each and to their nerve.
    public const float HollowBurstReach = 3.5f, HollowBurstDamage = 20, HollowBurstShock = 10;
    public const int HollowBurstMen = 6;
    /// The Knights' call: foot companies whose centre is this near a lit Knight hold and hit harder (the "hollow_hold" effect).
    public const float HollowCall = 10;
    /// The tithe: seconds a company may go unfed before its flame turns on its men; the share of their health it takes a
    /// second; the least it ever leaves them; how long a blow or a wound keeps a company fed.
    public const float HollowGrace = 5, HollowBleed = 0.002f, HollowFloor = 0.25f, HollowFedFor = 3;

    static readonly AbilityDef HollowHold = new() { Id = "hollow_hold", Name = "Black fire at their backs", Icon = "skull", Kind = "buff", Effect = "hollow_hold", Duration = 1.5f, Radius = HollowCall, Tradition = "necromancy" };

    readonly List<Unit> hollowMen = new(), scorched = new();
    /// When each company was last fed (battle seconds).
    readonly Dictionary<Squad, float> hollowFed = new();
    readonly HashSet<Squad> hollowSquads = new(), hollowCalled = new();
    readonly List<Unit> hollowNear = new(32);
    float hollowTick;

    void KindleHollow(Unit u)
    {
        u.HollowRank = HollowRankOf(u.Type);
        if (u.HollowRank == 0) return;
        hollowMen.Add(u);
        if (u.Squad is { } s) hollowFed.TryAdd(s, Time);
    }

    float FedAt(Squad s) => hollowFed.TryGetValue(s, out var at) ? at : hollowFed[s] = Time;
    /// His company is fed: a blow landed or taken lately.
    void Feed(Squad? s) { if (s != null) hollowFed[s] = Time; }

    /// His company has gone unfed past its grace: the flame sinks, and none of what it gives holds.
    public bool HollowStarved(Unit u) => u.HollowRank > 0 && u.Squad is { } s && Time - FedAt(s) > HollowGrace;
    /// A man of the Black Flame whose fire burns.
    public bool HollowLit(Unit u) => u.HollowRank > 0 && u.Active && !HollowStarved(u);

    /// Every half second: each Hollow company is fed if it is at blows or a man of it was struck, else its flame feeds on
    /// its men; the lit burn the foes at their feet; the Knights call the foot near them.
    void UpdateHollow(float dt)
    {
        if (hollowMen.Count == 0 && scorched.Count == 0) return;
        hollowTick += dt;
        if (hollowTick < 0.5f) return;
        float step = hollowTick;
        hollowTick = 0;
        hollowMen.RemoveAll(u => u.Dead);

        hollowSquads.Clear();
        foreach (var u in hollowMen) if (u.Squad is { } s && hollowSquads.Add(s) && FedBy(s)) Feed(s);
        foreach (var u in hollowMen)
        {
            if (u.Squad is not { } s || Time - FedAt(s) <= HollowGrace) continue;
            float floor = u.Type.MaxHp * HollowFloor;
            if (u.Hp > floor) u.Hp = MathF.Max(floor, u.Hp - u.Type.MaxHp * HollowBleed * step); // not a wound: it neither stirs his morale nor feeds him
        }

        hollowCalled.Clear();
        foreach (var m in hollowMen)
        {
            if (m.HollowRank < 2 || !HollowLit(m)) continue;
            float reach = HollowFireReach[m.HollowRank];
            foreach (var f in Near(m.Pos, reach + 0.5f, hollowNear))
                if (f.Active && f.Team != m.Team && Vector2.DistanceSquared(f.Pos, m.Pos) <= reach * reach) Scorch(f, m, HollowFireDps[m.HollowRank], 1);
            if (m.HollowRank >= 3)
                foreach (var s in Squads)
                    if (s.Team == m.Team && s.Alive > 0 && !s.Cavalry && s.Units[0].Type.Class == UnitClass.Infantry && Vector2.Distance(s.Center, m.Pos) < HollowCall + s.Radius) hollowCalled.Add(s);
        }
        foreach (var s in hollowCalled) AddTimed(s, HollowHold, 1);

        for (int i = scorched.Count - 1; i >= 0; i--)
        {
            var u = scorched[i];
            if (!u.Active || Time >= u.ScorchUntil) { u.ScorchDps = 0; scorched.RemoveAt(i); continue; }
            float burn = Defied(u, u.ScorchDps * step); // a spell's fire: Valour turns part of it
            u.Hp -= burn;
            u.HurtAt = Time;
            u.Morale -= burn * 0.2f;
            Burned(u);
            if (u.Hp <= 0) Kill(u, u.ScorchBy ?? u);
        }
    }

    /// The company is at blows, or a man of it was struck, lately.
    bool FedBy(Squad s)
    {
        if (s.InContact) return true;
        foreach (var u in s.Units) if (u.Active && (u.EnemyDist < 3 || Time - u.HurtAt < HollowFedFor)) return true;
        return false;
    }

    /// Set a foe alight for a while, at least this hot (a hotter flame replaces a cooler, they never add).
    void Scorch(Unit foe, Unit by, float dps, float seconds)
    {
        if (!foe.Active || foe.Team == by.Team) return;
        if (foe.ScorchDps <= 0) scorched.Add(foe);
        foe.ScorchDps = MathF.Max(foe.ScorchDps, dps);
        foe.ScorchUntil = MathF.Max(foe.ScorchUntil, Time + seconds);
        if (foe.ScorchDps <= dps) foe.ScorchBy = by;
        Burned(foe);
    }

    /// A man of the Black Flame lands a melee blow that did `real` damage: his company is fed and his fire is back; the foe
    /// and the man beside him are scorched; from II a share of the blow comes back to him.
    void HollowLanded(Unit a, Unit t, float real)
    {
        Feed(a.Squad);
        int r = a.HollowRank;
        if (t.Active) Scorch(t, a, HollowScorchDps[r], HollowScorch);
        var beside = Near(t.Pos, HollowBeside + 0.5f, hollowNear).Where(o => o != t && o.Active && o.Team == t.Team && Vector2.DistanceSquared(o.Pos, t.Pos) <= HollowBeside * HollowBeside)
            .OrderBy(o => Vector2.DistanceSquared(o.Pos, t.Pos)).ThenBy(o => o.Index).FirstOrDefault();
        if (beside != null)
        {
            if (a.Type.Style != AttackStyle.Sweep) Damage(a, beside, real * HollowSplash[r], 1, 0.6f);
            if (beside.Active) Scorch(beside, a, HollowScorchDps[r], HollowScorch);
        }
        if (r >= 2 && a.Active) a.Hp = MathF.Min(a.Type.MaxHp, a.Hp + real * HollowDevour[r]);
        if (Flashes.Count < 24) Flash("scorch", t.Pos, 1.2f, a.Team);
    }

    /// The foes within r of a spot, nearest first, at most n.
    List<Unit> Foes(Vector2 at, float r, int n, int team) =>
        Near(at, r + 0.5f, hollowNear).Where(f => f.Active && f.Team != team && Vector2.DistanceSquared(f.Pos, at) <= r * r)
            .OrderBy(f => Vector2.DistanceSquared(f.Pos, at)).ThenBy(f => f.Index).Take(n).ToList();

    /// A Knight falls: the black fire he carried bursts out over the foes round his body.
    void HollowFalls(Unit t)
    {
        Flash("hollow:burst", t.Pos, HollowBurstReach, t.Team);
        Sound(Cue.Impact, t.Pos);
        foreach (var f in Foes(t.Pos, HollowBurstReach, HollowBurstMen, t.Team))
        {
            Damage(t, f, HollowBurstDamage, HollowBurstShock, 0.7f);
            Scorch(f, t, HollowScorchDps[3], HollowScorch);
        }
    }
}

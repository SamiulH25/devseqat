using Microsoft.Xna.Framework;

namespace Ironfield;

/// How a man fights on a deck (docs/post-demo/NAVAL.md NV3), in place of the land brain: no ranks, wits, urges or rings.
/// What he does comes from his kit. Shields take the gangboards first and plug them when she is caught; long arms stand
/// behind them and strike past; blades come after and go for the bows; bows and mages hold their own deck.
public sealed partial class Battle
{
    public enum DeckRole { Shield, Reach, Blade, Bow, Mage }

    public static DeckRole RoleOf(Unit u) => u.Type.Class == UnitClass.Caster ? DeckRole.Mage
        : u.Ammo > 0 ? DeckRole.Bow
        : u.ShieldHp > 0 ? DeckRole.Shield
        : u.Type.Reach > LongReach ? DeckRole.Reach
        : DeckRole.Blade;

    /// How long each row of boarders waits behind the one in front before it goes over.
    public const float WaveGap = 0.9f;
    /// Boarders on her deck before they stop holding the end of the boards and spread out.
    public const int Bridgehead = 5;

    /// The men's order of going: shields, then long arms, then blades. Dealt on boarding the ship and once a second (UpdateSquad).
    static void DealDeckRanks(Squad s)
    {
        int at = 0;
        var order = s.Units.Where(u => u.Active && !u.IsPlayer).OrderBy(RoleOf).ThenBy(u => u.Index).ToList();
        foreach (var u in order) { u.DeckRank = at++; u.Gun = -1; }
        // a man to each engine, taken from the back of the order (never a mage)
        int guns = s.Ship?.Def.Engines ?? 0, gun = 0;
        for (int i = order.Count - 1; i >= 0 && gun < guns; i--)
            if (RoleOf(order[i]) != DeckRole.Mage) order[i].Gun = gun++;
    }

    void ThinkDeck(Unit u, Squad s, float dt)
    {
        var here = u.Vessel!;
        var home = s.Ship ?? here;
        var (any, anyD) = Nearest(u);
        var (foe, d) = FoeOn(u, here);
        // across a gangboard counts too: it is as near as a man on this deck
        if (any != null && any.Vessel != here && anyD <= ReachOf(u)) (foe, d) = (any, anyD);
        u.EnemyDist = foe != null ? d : anyD;
        u.Wish = Vector2.Zero;
        var role = RoleOf(u);
        bool nearlyWon = s.Order == Order.Charge && s.Target is { } t && t.Alive * 4 < s.Alive;
        if (foe != null && d < 4.5f) UpdateGuardDir(u, foe, dt);
        // told off to an engine: he stands to it while no foe is near and his ship is not going over to them
        if (u.Gun >= 0 && here == home && u.Gun < home.Def.Engines && (foe == null || d > 5) && !(s.Order == Order.Charge && s.Melee > 0))
        {
            DeckStand(u, GunnerSpot(home, u.Gun), any?.Pos ?? u.Pos + s.Front);
            return;
        }
        if (role is DeckRole.Bow or DeckRole.Mage && !(nearlyWon && s.Melee > 0)) { DeckShooter(u, s, home, foe, d, any); return; }

        float reach = ReachOf(u);
        if (foe != null && d <= reach)
        {
            u.Face(foe.Pos - u.Pos);
            if (u.Cooldown <= 0) { u.Target = foe; StartSwing(u, foe); }
            else KeepDistance(u, foe, d, false);
            return;
        }
        var other = s.Order == Order.Charge && s.Target is { Ship: { } theirs } && theirs != home ? theirs : null;
        if (foe != null && foe.Vessel == home && here == home) { DeckGo(u, foe.Pos); return; } // boarders on our own planks: at them
        if (other != null) { Board(u, s, home, other, role); return; }
        if (here != home) { if (foe != null) DeckGo(u, foe.Pos); else Cross(u, here, home); return; }
        if (s.HoldsRail && Boards(home) is { Count: > 0 } boards) { PlugBoards(u, home, boards, foe, d); return; }
        if (foe != null && d < 6) { DeckGo(u, foe.Pos); return; }
        DeckStand(u, u.Slot, any?.Pos ?? u.Pos + s.Front);
    }

    /// A broken man has nowhere to run: back to his own ship if a board leads there, else to the end of the deck away from them.
    void DeckRout(Unit u)
    {
        var here = u.Vessel!;
        var home = u.Squad?.Ship ?? here;
        u.Wish = Vector2.Zero;
        u.EnemyDist = float.MaxValue;
        if (here != home && WayAcross(here, home) != null) { DeckGo(u, DeckVia(u, home.Pos)); return; }
        Vector2 bow = here.World(new(here.HalfLength * 0.8f, 0)), stern = here.World(new(-here.HalfLength * 0.8f, 0)), foe = centroid[1 - u.Team];
        DeckGo(u, Vector2.DistanceSquared(bow, foe) > Vector2.DistanceSquared(stern, foe) ? bow : stern);
    }

    /// The nearest enemy standing on that deck.
    (Unit? Unit, float D) FoeOn(Unit u, Vessel v, Func<Unit, bool>? only = null)
    {
        Unit? best = null;
        float bd = float.MaxValue;
        foreach (var o in Units)
        {
            if (o.Vessel != v || o.Team == u.Team || !o.Active || o.Routing || only?.Invoke(o) == false) continue;
            float d = Vector2.DistanceSquared(o.Pos, u.Pos);
            if (d < bd) (best, bd) = (o, d);
        }
        return (best, MathF.Sqrt(bd));
    }

    /// The gangboards between this hull and an enemy: each end on her deck and the far one.
    List<(Vector2 Near, Vector2 Far, float At)> Boards(Vessel home, Vessel? to = null)
    {
        var list = new List<(Vector2, Vector2, float)>();
        foreach (var p in Planks)
        {
            if (p.Broken || p.A != home && p.B != home) continue;
            var other = p.A == home ? p.B : p.A;
            if (to != null ? other != to : other.Team == home.Team) continue;
            list.Add(p.A == home ? (p.EndA, p.EndB, p.At) : (p.EndB, p.EndA, p.At));
        }
        return list;
    }

    static Vector2 Inboard(Vessel v, Vector2 end) => Unit1(v.World(new(v.Local(end).X, 0)) - end);

    /// The boarder: wait at the head of his board for his row's turn, go over, hold the far end until enough are across,
    /// then hunt.
    void Board(Unit u, Squad s, Vessel home, Vessel other, DeckRole role)
    {
        var here = u.Vessel!;
        var boards = Boards(home, other);
        if (boards.Count == 0)
        {
            // further than one gangboard, or none yet: over the hulls between, or wait at the side
            if (here == other) { if (FoeOn(u, here).Unit is { } on) DeckGo(u, on.Pos); }
            else if (WayAcross(here, other) != null) DeckGo(u, DeckVia(u, other.Pos));
            else DeckStand(u, u.Slot, other.Pos);
            return;
        }
        var (near, far, laid) = boards[u.DeckRank % boards.Count];
        int row = u.DeckRank / boards.Count;
        if (here == home)
        {
            bool onIt = Planks.Any(p => !p.Broken && p.Holds(u.Pos));
            float turn = laid + RailMuster + Math.Min(row, 4) * WaveGap;
            if (!onIt && Time < turn && FoeOn(u, home).Unit == null) { DeckStand(u, near + Inboard(home, near) * (0.8f + Math.Min(row, 3)), far); return; }
            if (onIt || Vector2.DistanceSquared(u.Pos, near) < 2.25f) DeckGo(u, far + Unit1(far - near) * 1.5f);
            else DeckGo(u, near - Unit1(far - near) * 0.5f);
            return;
        }
        if (here != other) { DeckGo(u, DeckVia(u, other.Pos)); return; }
        // blades slip past the front to the bows and mages; everyone else takes who is nearest
        var (foe, d) = FoeOn(u, other);
        if (role == DeckRole.Blade && FoeOn(u, other, o => o.Ammo > 0 || o.Type.Class == UnitClass.Caster) is (Unit soft, < 12) && d > 2.5f) (foe, d) = (soft, Vector2.Distance(u.Pos, soft.Pos));
        int across = 0;
        foreach (var o in s.Units) if (o.Active && o.Vessel == other) across++;
        if (across < Bridgehead && (foe == null || d > 3.5f))
        {
            var inward = Inboard(other, far);
            DeckStand(u, far + inward * (1.2f + 0.8f * (u.DeckRank % 3)), far + inward * 8);
            return;
        }
        if (foe != null) { u.Target = foe; DeckGo(u, foe.Pos); }
        else DeckStand(u, other.World(new(-other.HalfLength * 0.6f, 0)), other.Pos); // the deck is clear: take her stern
    }

    /// Caught: a few men stop each gangboard head, shields foremost, the rest behind them ready to fill it.
    void PlugBoards(Unit u, Vessel home, List<(Vector2 Near, Vector2 Far, float At)> boards, Unit? foe, float d)
    {
        var (near, far, _) = boards[u.DeckRank % boards.Count];
        int row = Math.Min(u.DeckRank / boards.Count, 4);
        var inward = Inboard(home, near);
        var spot = near + inward * (0.9f + row * 1.1f);
        float off = Vector2.Distance(u.Pos, spot);
        if (foe != null && d < ReachOf(u) + 1.2f && off < 1) DeckGo(u, foe.Pos); // a pace out to meet him, no more
        else DeckStand(u, spot, far);
    }

    /// Bows and mages: keep to their own deck, at the far side from the boards, shoot the men on the gangboards first, and
    /// step away from steel.
    void DeckShooter(Unit u, Squad s, Vessel home, Unit? foe, float d, Unit? any)
    {
        var here = u.Vessel!;
        bool steel = foe != null && foe.Ammo <= 0 && foe.Type.Class != UnitClass.Caster;
        if (steel && d < 3.5f)
        {
            u.Face(foe!.Pos - u.Pos);
            var back = u.Pos + Unit1(u.Pos - foe.Pos) * 2;
            if (here.Contains(back)) u.Wish = Unit1(back - u.Pos) * u.Type.Speed * 0.8f;
            else if (d <= ReachOf(u) && u.Cooldown <= 0) { u.Target = foe; StartSwing(u, foe); } // cornered
            return;
        }
        if (here != home) { Cross(u, here, home); return; }

        float range = MathF.Min(Weather.Vision, u.Type.Range);
        Unit? mark = null;
        float best = float.MaxValue;
        if (u.Ammo > 0 && s.FireAtWill)
            foreach (var o in Units)
            {
                if (o.Team == u.Team || !o.Active || o.Routing || o.Vessel == null) continue;
                float od = Vector2.Distance(o.Pos, u.Pos);
                if (od <= 3 || od >= range) continue;
                bool exposed = o.Vessel != home && !o.Vessel.Contains(o.Pos); // on a gangboard, with nowhere to hide
                float score = exposed ? od * 0.3f : o.Vessel == home ? od * 0.6f : od;
                if (score < best && Visible(o, u.Team) && (exposed || !HoldsFire(s, o))) (mark, best) = (o, score);
            }
        if (mark != null)
        {
            u.Face(mark.Pos - u.Pos);
            if (u.Cooldown <= 0) Shoot(u, mark);
            return;
        }
        var look = foe?.Pos ?? any?.Pos ?? u.Pos + s.Front;
        var linked = Boards(home);
        if (linked.Count == 0) { DeckStand(u, u.Slot, look); return; }
        // behind the fight: over by the far rail, strung out along it
        var mid = linked.Aggregate(Vector2.Zero, (sum, b) => sum + b.Near) / linked.Count;
        float side = home.Local(mid).Y < 0 ? 1 : -1;
        float along = ((u.DeckRank * 0.618f) % 1 - 0.5f) * home.HalfLength * 1.2f;
        DeckStand(u, home.Clamp(home.World(new(along, side * (home.HalfBeam - 1.2f)))), look);
    }

    /// Back to his own ship by the way he can.
    void Cross(Unit u, Vessel here, Vessel home)
    {
        if (WayAcross(here, home) != null) DeckGo(u, DeckVia(u, home.Pos));
        else if (FoeOn(u, here).Unit is { } foe) DeckGo(u, foe.Pos);
    }

    static void DeckGo(Unit u, Vector2 to)
    {
        var way = to - u.Pos;
        float l = way.Length();
        if (l < 0.05f) return;
        u.Wish = way / l * u.Type.Speed;
        u.Face(way);
    }

    static void DeckStand(Unit u, Vector2 spot, Vector2 look)
    {
        var way = spot - u.Pos;
        float l = way.Length();
        if (l > 0.4f)
        {
            u.Wish = way / l * u.Type.Speed * MathF.Min(1, l);
            u.Face(way);
        }
        else u.Face(look - u.Pos);
    }
}

using Microsoft.Xna.Framework;

namespace Ironfield;

/// Skirmishing archers: a company with `Squad.Skirmish` set (key N, the SKIRMISH button) shoots, and when a foe company
/// closes inside `KiteGap` it walks back from it, turns and shoots again, instead of standing to be run down. It gives up
/// the retreat when it is penned against the field's edge or has the foe's own bows to deal with, and then stands and
/// shoots as any company does. Men with a foe at their elbow fight with their sidearm (BattleAI.Think `pressed`).
public sealed partial class Battle
{
    /// A foe company's edge this close (m) sends a skirmishing company back, how far each step, and how far from the
    /// field's edge it will still give ground.
    public const float KiteGap = 20, KiteStep = 12, KiteEdge = 8;

    /// Called every tick from UpdateSquad; acts once a second.
    void Skirmish(Squad s)
    {
        if (!s.Skirmish || s.Alive == 0 || s.Cavalry || s.Works != null) return;
        if (s.Order is Order.Charge or Order.Follow || s.Division is { Post: Post.Skirmish }) return; // those have their own ways
        if (s.Units.Count == 0 || s.Units[0].Type.Ammo <= 0 || s.Units[0].Type.Class != UnitClass.Archer) return;
        if (tick % 60 != s.Id % 60 || s.Marching) return;
        int foe = 1 - s.Team;
        var e = EnemySquadNear(s.Center, KiteGap + 30, foe);
        if (e == null) return;
        s.FireAtWill = true;
        if (s.Target == null || s.Target.Alive == 0) s.Target = e;
        float gap = Vector2.Distance(s.Center, e.Center) - e.Radius;
        if (gap >= KiteGap) return;
        var to = Toward(s.Center, e.Center, s.Team);
        var back = s.Anchor - to * KiteStep;
        if (back.Length() > MapRadius - KiteEdge) return; // nowhere to go: stand and shoot
        s.Front = to;
        s.Anchor = back;
    }
}

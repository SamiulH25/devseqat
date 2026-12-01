using Microsoft.Xna.Framework;

namespace Ironfield;

/// Self-tests of how bodies are drawn moving (Motion.cs): what is seen is what the sim does, and nothing snaps.
public static partial class SelfTest
{
    static void MotionFollowsFight()
    {
        // A planted foot does not slide: while it is down it goes back exactly as fast as the body goes forward.
        foreach (var id in new[] { "men_at_arms", "goblin", "wolf", "bear", "boar", "troll", "ogre", "spider", "werewolf" })
            foreach (float speed in new[] { 1.2f, 3f, Troops.Get(id).Speed })
            {
                var u = new Unit { Type = Troops.Get(id) };
                var g = Gait.Of(u, speed);
                const float dt = 1 / 60f;
                float step = speed * dt / g.Length, slid = MathF.Abs((g.Foot(0.05f + step).Along - g.Foot(0.05f).Along) * u.Type.Size + speed * dt);
                Check(slid < 1e-3f, $"{id} at {speed:0.0} m/s: the planted foot slides {slid / dt:0.00} m/s");
                for (float c = 0; c < 1; c += 0.01f)
                    Check(MathF.Abs(g.Foot(c + 0.01f).Along - g.Foot(c).Along) < 0.1f, $"{id}: the foot never jumps ({c:0.00})");
                float pace = speed / g.Length;
                Check(pace < 4.5f, $"{id} at {speed:0.0} m/s takes {pace:0.0} strides a second: legs a blur");
            }

        // A blow is one unbroken movement from the coil through to the recovery, struck out when the sim lands it.
        foreach (var id in new[] { "troll", "wolf", "wyvern", "bear" })
        {
            var u = new Unit { Type = Troops.Get(id) };
            float at = 0, last = 0, worst = 0;
            void See() { var (w, h) = Motion.Blow(u); at = h - w; worst = MathF.Max(worst, MathF.Abs(at - last)); last = at; }
            u.Action = UnitAction.Windup; u.WindupDuration = u.Type.Windup;
            for (float t = 0; t < 1; t += 0.01f) { u.ActionTimer = u.WindupDuration * (1 - t); See(); }
            Check(at < -0.99f, $"{id}: the windup ends coiled");
            u.Action = UnitAction.Active;
            for (float t = 0; t <= 1; t += 0.01f) { u.SwingProgress = t; See(); if (t is > 0.45f and < 0.47f) Check(at > 0.95f, $"{id}: struck out as the blow lands ({at:0.00})"); }
            u.Action = UnitAction.Recover;
            for (float t = 0; t < 1; t += 0.01f) { u.ActionTimer = u.Type.Recover * (1 - t); See(); }
            Check(worst < 0.12f, $"{id}: the blow never snaps ({worst:0.00})");
        }

        // A real fight, drawn every tick: no hand jumps, a man swings once a blow, a thrown man is seen to fly, drawing changes nothing.
        if (MeshKit3D.TryLoad() is not { } kit) return;
        var b = MotionFight(out _);
        var plain = MotionFight(out _);
        var draw = new Puppet3D(kit, new Verts<VertexPNCT>()) { Detail = 0 };
        var verts = new Verts<VertexPNCT>();
        draw = new Puppet3D(kit, verts);
        var hand = new Dictionary<Unit, (Vector3 Shown, Vector3 Wanted, UnitAction Action)>();
        float seen = 0, posed = 0, fastest = 0;
        int snaps = 0, rawSnaps = 0, frozen = 0, freezable = 0;
        int changes = 0, recovers = 0, blows = 0, thrown = 0;
        for (int tick = 0; tick < 60 * 20; tick++)
        {
            b.Update(1 / 60f);
            plain.Update(1 / 60f);
            foreach (var u in b.Units)
            {
                u.ViewFacing += MathHelper.WrapAngle(u.Facing - u.ViewFacing) * 0.2f;
                verts.N = 0;
                draw.Now = b.Time;
                draw.TryDraw(u, 0);
                if (u.Motion is not { } m || u.Type.Look.Beast || u.Type.Breed == "troll" || u.Dead || u.Mounted) { hand.Remove(u); continue; }
                Vector3 V(Func<int, float> f) => new(f(Puppet3D.MHand), f(Puppet3D.MHand + 1), f(Puppet3D.MHand + 2));
                Vector3 s = V(m.Shown), w = V(m.Wanted);
                if (hand.TryGetValue(u, out var old))
                {
                    float ds = Vector3.Distance(s, old.Shown), dw = Vector3.Distance(w, old.Wanted);
                    fastest = MathF.Max(fastest, ds);
                    if (ds > 0.45f) snaps++;
                    if (dw > 0.45f) rawSnaps++;
                    if (old.Action != u.Action)
                    {
                        if (dw > 0.1f) { freezable++; if (ds < dw * 0.02f && Vector3.Distance(s, w) > 0.1f) frozen++; }
                        changes++;
                        seen = MathF.Max(seen, Vector3.Distance(s, old.Shown));
                        posed = MathF.Max(posed, Vector3.Distance(w, old.Wanted));
                        if (u.Action == UnitAction.Active) blows++;
                        if (u.Action == UnitAction.Recover && old.Action == UnitAction.Active) { recovers++; Check(!Motion.Replays(u), "a man who has struck is not drawn striking again"); }
                    }
                }
                if (m.Throw.Length() > 0.5f) thrown++;
                hand[u] = (s, w, u.Action);
            }
        }
        Console.WriteLine($"motion: {changes} changes of action, {blows} blows; the hand jumps {seen:0.00} m at most as drawn, {posed:0.00} m as posed; {thrown} man-ticks seen thrown");
        Check(blows > 20 && recovers > 10, "the fight was fought");
        Console.WriteLine($"motion: {snaps} snaps past 0.45 m a tick as drawn, {rawSnaps} as posed; fastest {fastest:0.00} m a tick; {frozen} of {freezable} changes froze");
        Check(snaps == 0 && rawSnaps > 0, $"the motion takes the snaps out ({snaps} of {rawSnaps} left)");
        Check(frozen == 0 && freezable > 20, $"no body stands frozen on a change of action ({frozen} of {freezable})");
        Check(thrown > 0, "a man a troll throws is seen to fly");
        for (int i = 0; i < b.Units.Count; i++)
            Check(b.Units[i].Pos == plain.Units[i].Pos && b.Units[i].Hp == plain.Units[i].Hp, "drawing never touches the sim");
    }

    static Battle MotionFight(out Unit troll)
    {
        var b = Battle.Empty(7, new BattleOptions { FullFidelity = true });
        var men = b.AddSquad(0, Troops.Get("men_at_arms"), 10, new Vector2(-4, 0), 5, Vector2.UnitY);
        var great = b.AddSquad(0, Troops.Get("greatswords"), 5, new Vector2(6, 0), 5, Vector2.UnitY);
        var foes = b.AddSquad(1, Troops.Get("clansmen"), 14, new Vector2(0, 10), 7, -Vector2.UnitY);
        var big = b.AddSquad(1, Troops.Get("troll"), 1, new Vector2(4, 14), 1, -Vector2.UnitY);
        foreach (var s in new[] { men, great, foes, big }) s.Order = Order.Charge;
        troll = big.Units[0];
        return b;
    }
}

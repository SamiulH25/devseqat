using Microsoft.Xna.Framework;

namespace Ironfield;

/// Self-tests of how bodies are drawn moving (Motion.cs): what is seen is what the sim does, and nothing snaps.
public static partial class SelfTest
{
    static void BodyHasWeight()
    {
        var u = new Unit { Type = Troops.Get("men_at_arms"), Stamina = 100, EnemyDist = 40 };
        u.Hp = u.Type.MaxHp;
        float now = 10;
        var m = Motion.Of(u, now);
        void Run(int ticks) { for (int i = 0; i < ticks; i++) m = Motion.Of(u, now += 1 / 60f); }

        // A blow from the front throws him back, overshoots as it comes home, and dies away.
        u.HitFrom = u.Pos + u.Dir * 2; u.HitFlash = 0.15f; u.Hp -= u.Type.MaxHp * 0.3f;
        float back = 0, over = 0;
        for (int i = 0; i < 90; i++) { Run(1); u.HitFlash = MathF.Max(0, u.HitFlash - 1 / 60f); back = MathF.Min(back, m.Lean.X); over = MathF.Max(over, m.Lean.X); }
        Check(back < -3 && over > 0.3f, $"struck from the front he goes back and rocks past ({back:0.0}, {over:0.0})");
        Check(MathF.Abs(m.Lean.X) < 0.5f && m.Gore > 0.1f, "and settles, bloodied");

        // Starting to run leans him into it, stopping rocks him back.
        u.Vel = u.Dir * 4; Run(6);
        Check(m.Lean.X > 1, $"he leans into a start ({m.Lean.X:0.0})");
        Run(90); u.Vel = Vector2.Zero; Run(6);
        Check(m.Lean.X < -1, $"and back out of a stop ({m.Lean.X:0.0})");

        // At rest he shifts from leg to leg and settles; winded, he breathes harder.
        float least = 0, most = 0, fresh = 0, spent = 0;
        for (int i = 0; i < 1200; i++) { Run(1); least = MathF.Min(least, m.Weight); most = MathF.Max(most, m.Weight); fresh = MathF.Max(fresh, MathF.Abs(m.Breath)); }
        Check(m.Still > 0.9f && least < -0.4f && most > 0.4f, "weight goes from one leg to the other at rest");
        u.Stamina = 0; Run(300);
        for (int i = 0; i < 300; i++) { Run(1); spent = MathF.Max(spent, MathF.Abs(m.Breath)); }
        Check(m.Tired > 0.9f && spent > fresh * 1.8f, "a blown man heaves");

        // A cut that bites checks the hand and reddens the blade; rain washes it.
        m.Bite(AttackDir.Right, false); Run(3);
        Check(m.Hand.X > 0.02f && m.BladeGore > 0.1f, "the blade drags and comes out red");
        float red = m.BladeGore; Motion.Rain = 1; Run(120); Motion.Rain = 0;
        Check(m.BladeGore < red, "rain washes it");
    }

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
                u.Speed = speed;
                float cycles = Motion.LoopSpan(u) * pace;
                Check(cycles >= 0.999f && MathF.Abs(cycles - MathF.Round(cycles)) < 0.001f,
                    $"{id}: animation wraps mid-stride at {cycles:0.00}");
                Check(pace < 4.5f, $"{id} at {speed:0.0} m/s takes {pace:0.0} strides a second: legs a blur");
            }

        foreach (var id in new[] { "clansmen", "greatswords" })
        {
            var u = new Unit { Type = Troops.Get(id), EnemyDist = 20 };
            var carry = Puppet.PoseOf(u, 10, 0.5f);
            u.EnemyDist = 10;
            var guard = Puppet.PoseOf(u, 10, 0.5f);
            Check(carry.TwoHand && guard.TwoHand && carry.WeapB > guard.WeapB + 15,
                $"{id}: two hands stay on, the high carry comes down to guard");
        }

        // Men blink every few seconds, each in his own time, never for long; the dead lie with their eyes shut.
        int together = 0;
        for (int seed = 1; seed <= 40; seed++)
        {
            int blinks = 0, was = 0, run = 0, longest = 0;
            for (int i = 1; i <= 3600; i++)
            {
                int lid = Motion.Blink(seed, i / 60f);
                if (lid > 0 && was == 0) blinks++;
                run = lid > 0 ? run + 1 : 0; longest = Math.Max(longest, run); was = lid;
            }
            Check(blinks is >= 10 and <= 28 && longest <= 13, $"blinks like a man: {blinks} in a minute, the longest {longest} frames");
            if (Motion.Blink(seed, 20f) > 0) together++;
        }
        Check(together < 12, $"they do not blink together ({together} of 40)");
        Check(Motion.Blink(3, 20f, 1f) == 2 && Motion.Blink(3, 0) == 0, "the dead's eyes are shut, a still picture's open");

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

    /// The hands in first person: every grip stays before the eye through a whole fight, and nothing jumps in a frame.
    static void FirstPersonHands()
    {
        var sound = new FpRig.Scene(0, 1 / 60f, 0, 0, 1, 0, false, 0.2f, false);
        foreach (var w in new[] { "sword", "greatsword", "spear", "lance", "bow", "crossbow", "javelin", "staff", "sling" })
            foreach (bool shield in new[] { false, true })
            {
                var u = new Unit { Type = Troops.Get("men_at_arms").Clone() };
                u.Type.Look = u.Type.Look with { Weapon = w };
                u.Ammo = 5;
                var rig = new FpRig();
                var last = Vector3.Zero;
                float worst = 0, far = 0;
                int frame = 0;
                void Run(int frames, Action<float> pose)
                {
                    for (int i = 0; i < frames; i++, frame++)
                    {
                        pose((i + 1f) / frames);
                        rig.Step(u, sound with { Time = frame / 60f, Yaw = 0.4f * MathF.Sin(frame * 0.05f), Shield = shield });
                        Check(float.IsFinite(rig.Hand.Length() + rig.Off.Length() + rig.Shield.Length() + rig.Roll) && MathF.Abs(rig.Dir.Length() - 1) < 0.01f, $"{w}: the hands are somewhere");
                        if (frame > 30) worst = MathF.Max(worst, Vector3.Distance(rig.Hand, last));
                        last = rig.Hand;
                        far = MathF.Max(far, rig.Hand.Length());
                    }
                }
                Run(60, _ => { });
                foreach (var d in Enum.GetValues<AttackDir>())
                {
                    Run(20, _ => { u.Action = UnitAction.Block; u.GuardDir = d; });
                    Run(20, t => { u.Action = UnitAction.None; u.Swing = d; u.Charging = true; u.Charge = t; });
                    Run(8, _ => { u.Charging = false; u.Action = UnitAction.Windup; u.WindupDuration = 0.13f; });
                    Run(12, t => { u.Action = UnitAction.Active; u.SwingProgress = t; });
                    Run(20, t => { u.Action = UnitAction.Recover; u.ActionTimer = 0.4f * (1 - t); u.Bounced = d == AttackDir.Right; });
                    Run(10, _ => { u.Action = UnitAction.Stagger; rig.Jolt(new Vector3(1, -1, -1), new Vector3(40, 40, 40)); });
                }
                Check(worst < 0.25f, $"{w}: the hand never leaps ({worst:0.00} m in a frame)");
                Check(far < 1.1f, $"{w}: the hand stays at the end of an arm ({far:0.00} m)");
                if (Look.GripOf(w) is Grip.One or Grip.Two)
                    Check(FpRig.Path(AttackDir.Left, 0, false).Hand.X < 0 && FpRig.Path(AttackDir.Left, 1, false).Hand.X > 0 && FpRig.Path(AttackDir.Right, 0, false).Hand.X > 0, "a cut goes from its own side to the other");
            }
    }

    /// A rigged creature, let go, ends up on the ground and in one piece.
    static void RigRagdolls()
    {
        foreach (var id in new[] { "harrock", "sallow", "gorm", "sodling", "whinner", "grubber" })
        {
            var rig = SkinnedRig.Get(id)!;
            if (id is "harrock" or "sallow" or "gorm" or "sodling")
            {
                Vector3[] Windup(AttackDir dir)
                {
                    rig.Blend(rig.Attack(dir), 0.45f, 1);
                    rig.Skin();
                    return rig.Mesh.Select(v => v.Pos).ToArray();
                }
                var overhead = Windup(AttackDir.Overhead);
                var left = Windup(AttackDir.Left);
                var right = Windup(AttackDir.Right);
                Check(Enumerable.Range(0, left.Length).Any(i => Vector3.Distance(left[i], right[i]) > 0.25f)
                    && Enumerable.Range(0, left.Length).Any(i => overhead[i].Y > left[i].Y + 0.4f)
                    && Enumerable.Range(0, right.Length).Any(i => overhead[i].Y > right[i].Y + 0.4f),
                    $"{id}: the side swings draw different arms back below the overhead pose");
            }
            rig.Blend("idle", 0, 1);
            rig.Skin();
            float stood = rig.Mesh.Max(v => v.Pos.Y);
            var b = Battle.Empty(3);
            b.AddSquad(1, Troops.Get(id), 1, Vector2.Zero, 1, -Vector2.UnitY);
            rig.Ragdoll(b.Units.First(u => u.Type.Id == id), new Vector3(0, 0, -2), 0, 4, 6);
            rig.Skin();
            float lies = rig.Mesh.Max(v => v.Pos.Y), wide = rig.Mesh.Max(v => v.Pos.Length());
            Check(lies < stood * 0.8f && wide < 4 && rig.Mesh.All(v => float.IsFinite(v.Pos.X + v.Pos.Y + v.Pos.Z)), $"{id} falls loose and holds together ({stood:0.00} -> {lies:0.00}, reach {wide:0.00})");
        }
    }

}

using Microsoft.Xna.Framework;

namespace Ironfield;

/// Headless tests for first- and third-person immersion state (Immersion.cs, FpRig.cs, AudioSynth.cs).
public static partial class SelfTest
{
    static void ImmersionFeels()
    {
        // 1. Helmet visor classification covers bare, open, visored, and enclosed helms cleanly.
        var plain = Troops.Get("men_at_arms").Look;
        Check(ImmersionState.VisorOf(plain with { Head = "none" }) == HelmVisorKind.None, "bare head has no visor");
        Check(ImmersionState.VisorOf(plain with { Head = "hood" }) == HelmVisorKind.None, "hood has no visor");
        Check(ImmersionState.VisorOf(plain with { Head = "kettle" }) == HelmVisorKind.Open, "kettle hat is an open helm");
        Check(ImmersionState.VisorOf(plain with { Head = "sallet_visored" }) == HelmVisorKind.Visored, "visored sallet is visored");
        Check(ImmersionState.VisorOf(plain with { Head = "greathelm" }) == HelmVisorKind.Enclosed, "greathelm is enclosed");
        Check(ImmersionState.HelmMuffleOf(HelmVisorKind.Enclosed) > ImmersionState.HelmMuffleOf(HelmVisorKind.Open)
            && ImmersionState.HelmMuffleOf(HelmVisorKind.Open) > ImmersionState.HelmMuffleOf(HelmVisorKind.None),
            "enclosed helms attenuate outside air more than open helms");
        Check(ImmersionState.ArmourClinkWeight(CoatKind.Plate) > ImmersionState.ArmourClinkWeight(CoatKind.Mail)
            && ImmersionState.ArmourClinkWeight(CoatKind.Mail) > ImmersionState.ArmourClinkWeight(CoatKind.Cloth),
            "heavier armour clinks louder");

        // 2. Synced footsteps (foot) and hoofbeats (mounted) fire cleanly from DrawCycle, plus mount dip and shield arrow hits.
        var im = new ImmersionState();
        var u = new Unit { Type = Troops.Get("men_at_arms").Clone() };
        u.Hp = u.Type.MaxHp;
        u.Vel = Vector2.UnitX * 3.8f;
        int footSteps = 0, leftSteps = 0, rightSteps = 0;
        for (int i = 0; i < 60; i++)
        {
            u.Anim = i / 30f; // DrawCycle = Anim * 0.5f => 0..1 over 60 frames
            var (st, _) = im.StepLocomotion(u, 1f / 60f, out _);
            if (st is { } s) { footSteps++; if (s.Pan < 0) leftSteps++; else rightSteps++; }
        }
        Check(footSteps >= 2 && leftSteps >= 1 && rightSteps >= 1, $"footsteps alternate left and right ({footSteps}, L={leftSteps} R={rightSteps})");

        u.Horse = Troops.Mount("warhorse");
        u.Speed = 9.5f;
        int hoofHits = 0;
        bool sawMountChange = false;
        for (int i = 0; i < 60; i++)
        {
            u.Anim = i / 30f;
            var (st, _) = im.StepLocomotion(u, 1f / 60f, out bool mc);
            if (mc) sawMountChange = true;
            if (st is { Mounted: true }) hoofHits++;
        }
        Check(sawMountChange && im.LandDip != 0f, "mounting triggers mount change and spring settle dip");
        Check(hoofHits >= 4, $"galloping triggers multi-beat hoof cadence ({hoofHits})");

        u.StuckArrows = 1;
        var (_, shHit) = im.StepLocomotion(u, 1f / 60f, out _);
        Check(shHit, "catching an arrow on your shield triggers a shield-arrow hit event");

        // 3. Arrow near-miss geometry reports side pan and closeness, and ignores far shafts.
        bool hitLeft = ImmersionState.NearMiss(new(-1.2f, 1.5f, -5f), new(-1.2f, 1.5f, 5f), new(0, 1.5f, 0), Vector3.UnitX, 3.8f, out float panL, out float closeL);
        bool hitRight = ImmersionState.NearMiss(new(1.0f, 1.5f, -5f), new(1.0f, 1.5f, 5f), new(0, 1.5f, 0), Vector3.UnitX, 3.8f, out float panR, out float closeR);
        bool farMiss = ImmersionState.NearMiss(new(8f, 1.5f, -5f), new(8f, 1.5f, 5f), new(0, 1.5f, 0), Vector3.UnitX, 3.8f, out _, out _);
        Check(hitLeft && panL < -0.5f && closeL > 0.5f, $"left near-miss pans left (pan={panL:0.00}, close={closeL:0.00})");
        Check(hitRight && panR > 0.5f && closeR > 0.5f, $"right near-miss pans right (pan={panR:0.00}, close={closeR:0.00})");
        Check(!farMiss, "far arrow does not trigger near-miss whiz");

        // 4. Free-look turns independently while held and springs smoothly back to zero on release.
        im.StepFreeLook(true, 1.4f, 0.25f, 1f / 60f);
        Check(im.FreeLookActive && im.FreeYaw > 1.3f, $"free-look turns cleanly ({im.FreeYaw:0.00})");
        for (int i = 0; i < 60; i++) im.StepFreeLook(false, 0f, 0f, 1f / 60f);
        Check(!im.FreeLookActive && MathF.Abs(im.FreeYaw) < 0.05f && MathF.Abs(im.FreePitch) < 0.05f, $"free-look springs back forward ({im.FreeYaw:0.00})");

        // 5. Vitals & breath cadence speed up under exhaustion, and daze decays cleanly.
        u.Stamina = 8f;
        im.AddDaze(0.85f);
        int puffs = 0, cues = 0;
        for (int i = 0; i < 180; i++)
        {
            var (puff, cue) = im.StepVitals(u, 1f / 60f, 0.6f, coldAir: true);
            if (puff) puffs++;
            if (cue) cues++;
        }
        Check(puffs >= 1 && cues >= 1, $"exhausted cold air emits breath mist & cues (puffs={puffs}, cues={cues})");
        Check(im.Daze < 0.05f && im.Rumble > 0.5f, $"daze decays ({im.Daze:0.00}) while rumble holds ({im.Rumble:0.00})");

        // 6. Dynamic & Minimal HUD modes hide calm peripheral plates and reveal them on combat/orders/InfoMode.
        u.Stamina = 100f; u.Hp = u.Type.MaxHp; u.Horse = null; u.Action = UnitAction.None;
        for (int i = 0; i < 180; i++)
            im.StepHudVisibility(FightHudMode.Dynamic, u, 25f, foeClose: false, infoMode: false, fieldCmd: false, wheelOpen: false, paused: false, speedChanged: false, hasSelection: false, 1f / 60f);
        Check(im.TopVis < 0.1f && im.VitalsVis < 0.1f && im.OrdersVis < 0.1f, $"dynamic HUD hides calm plates (top={im.TopVis:0.00} vit={im.VitalsVis:0.00} ord={im.OrdersVis:0.00})");

        im.NoteCombatActivity();
        im.NoteOrderActivity();
        for (int i = 0; i < 30; i++)
            im.StepHudVisibility(FightHudMode.Dynamic, u, 26f, foeClose: true, infoMode: false, fieldCmd: false, wheelOpen: false, paused: false, speedChanged: false, hasSelection: true, 1f / 60f);
        Check(im.VitalsVis > 0.85f && im.OrdersVis > 0.85f, $"dynamic HUD slides in on combat/orders (vit={im.VitalsVis:0.00} ord={im.OrdersVis:0.00})");

        for (int i = 0; i < 180; i++)
            im.StepHudVisibility(FightHudMode.Minimal, u, 30f, foeClose: true, infoMode: false, fieldCmd: false, wheelOpen: false, paused: false, speedChanged: false, hasSelection: false, 1f / 60f);
        Check(im.TopVis < 0.1f && im.VitalsVis < 0.1f, "minimal HUD stays diegetic even near foes when healthy");

        // 7. New foley cues synthesize non-silent valid PCM waveforms.
        foreach (var cue in new[] { Cue.BootGrass, Cue.ArmourClink, Cue.BreathHeavy, Cue.HoofBeat, Cue.HorseSnort, Cue.ArrowWhiz, Cue.EarRing, Cue.BowCreak, Cue.SaluteWhoosh })
        {
            var versions = Synth.Cues(cue);
            Check(versions.Length > 0 && versions[0].Length > 1000 && versions[0].Max(MathF.Abs) > 0.05f, $"cue {cue} synthesizes cleanly");
        }

        // 8. Commanding salutes, knockdown camera drop & press density advance and settle cleanly.
        im.TriggerSalute(SaluteKind.PointForward);
        for (int i = 0; i < 15; i++) im.StepVitals(u, 1f / 60f, 0f, coldAir: false, rawPress: 0.9f);
        Check(im.Salute == SaluteKind.PointForward && im.SaluteT > 0.2f && im.PressDensity > 0.5f, $"salute & press active ({im.SaluteT:0.00}, press={im.PressDensity:0.00})");
        for (int i = 0; i < 60; i++) im.StepVitals(u, 1f / 60f, 0f, coldAir: false, rawPress: 0f);
        Check(im.Salute == SaluteKind.None, "salute completes cleanly");

        bool fallStart = im.StepKnockdown(alive: false, allowFall: true, 1f / 60f, rollSide: -1f);
        Check(fallStart && im.FallingDown && im.FallRollDir < 0f && im.Daze > 0.8f, "knockdown starts fall sequence with daze");
        for (int i = 0; i < 95; i++) im.StepKnockdown(alive: false, allowFall: true, 1f / 60f, rollSide: -1f);
        Check(!im.FallingDown, "knockdown finishes and hands off to command view");

        // 9. FpRig weapon-weight, salute pose and VisorShift stay bounded and finite.
        var rig = new FpRig();
        u.Type.Look = u.Type.Look with { Weapon = "greatsword" };
        for (int i = 0; i < 40; i++)
            rig.Step(u, new FpRig.Scene(i / 60f, 1f / 60f, 0.3f * MathF.Sin(i * 0.1f), 0.1f, 1f, 0.5f, false, 0.2f, false, 0.5f, -0.04f, SaluteKind.PointForward, 0.4f));
        Check(float.IsFinite(rig.VisorShift.X) && float.IsFinite(rig.VisorShift.Y) && rig.VisorShift.Length() < 0.05f, $"visor shift bounded ({rig.VisorShift})");

        // 10. Skeleton-aware weapon holding: every grip stays within true human arm reach (no shoulder detachment) and 2H hands stay locked on hilt/shaft.
        const float plainShoulderX = 0.208f;
        foreach (var (w, fwd, offLen, hasSh) in new[]
        {
            ("sword", false, 0.20f, true),
            ("greatsword", false, 0.21f, false),
            ("spear", true, 0.30f, false),
            ("lance", false, 0.20f, true),
            ("bow", false, 0.20f, false),
            ("crossbow", false, 0.24f, false),
            ("javelin", false, 0.20f, false),
        })
        {
            var grip = Look.GripOf(w);
            bool two = grip is Grip.Two || grip is Grip.Pole or Grip.Lance && !hasSh;
            var wu = new Unit { Type = Troops.Get("men_at_arms").Clone(), Ammo = 10 };
            wu.Type.Look = wu.Type.Look with { Weapon = w };
            var wr = new FpRig();
            var scene = new FpRig.Scene(0, 1f / 60f, 0, 0, 0, 0, fwd, offLen, hasSh);
            for (int f = 0; f < 45; f++) wr.Step(wu, scene with { Time = f / 60f });
            float ty = FpRig.TorsoYawDeg(grip, two, false, wr.Hand.X);
            var shR = FpRig.ShoulderSocket(1, plainShoulderX, ty, wr.Hand);
            var shL = FpRig.ShoulderSocket(-1, plainShoulderX, ty, wr.Off);
            float dR = Vector3.Distance(shR, wr.Hand), dL = Vector3.Distance(shL, wr.Off);
            Check(dR <= FpRig.UpperArmLen + FpRig.ForearmLen + 0.01f, $"{w} ready right hand within real arm length ({dR:0.000} m)");
            Check(dL <= FpRig.UpperArmLen + FpRig.ForearmLen + 0.01f, $"{w} ready left hand within real arm length ({dL:0.000} m)");

            // Verify SolveTwoHand strictly enforces reach & preserves grip spacing even on extreme targets.
            if (two)
            {
                var h = wr.Hand; var d = wr.Dir;
                float signed = fwd ? offLen : -offLen;
                FpRig.SolveTwoHand(shR, shL, ref h, ref d, signed, out var o);
                Check(Vector3.Distance(shR, h) <= FpRig.MaxArmReach + 1e-3f && Vector3.Distance(shL, o) <= FpRig.MaxArmReach + 1e-3f, $"{w} solved 2H arms inside MaxArmReach");
                Check(MathF.Abs(Vector3.Distance(h, o) - offLen) < 0.02f, $"{w} solved 2H hands stay locked to hilt/shaft ({Vector3.Distance(h, o):0.000} vs {offLen:0.000})");
            }
        }

        // 11. KCD-style directional melee guard stances & KCD2 sight-down-the-shaft full bow draw stay distinct and within arm reach.
        var gs = new Unit { Type = Troops.Get("men_at_arms").Clone() };
        gs.Type.Look = gs.Type.Look with { Weapon = "greatsword" };
        Vector3 GuardPos(AttackDir aim)
        {
            var r = new FpRig();
            var sc = new FpRig.Scene(0, 1f / 60f, 0, 0, 0, 0, false, 0.21f, false, Aim: aim);
            for (int f = 0; f < 45; f++) r.Step(gs, sc with { Time = f / 60f });
            return r.Hand;
        }
        var gRight = GuardPos(AttackDir.Right);
        var gLeft = GuardPos(AttackDir.Left);
        var gOver = GuardPos(AttackDir.Overhead);
        Check(gLeft.X < 0f && gRight.X > 0f && gOver.Y > gRight.Y + 0.08f, $"greatsword shifts live across KCD directional guards (L={gLeft.X:0.00}, R={gRight.X:0.00}, O.Y={gOver.Y:0.00})");

        var archer = new Unit { Type = Troops.Get("men_at_arms").Clone(), Ammo = 10, Charging = true, Charge = 0.9f };
        archer.Type.Look = archer.Type.Look with { Weapon = "bow" };
        var bowRig = new FpRig();
        var bowSc = new FpRig.Scene(0, 1f / 60f, 0, 0, 0, 0, false, 0.20f, false);
        for (int f = 0; f < 45; f++) bowRig.Step(archer, bowSc with { Time = f / 60f });
        float bowYaw = FpRig.TorsoYawDeg(Grip.Bow, false, true, bowRig.Hand.X);
        var bShR = FpRig.ShoulderSocket(1, plainShoulderX, bowYaw, bowRig.Hand);
        var bShL = FpRig.ShoulderSocket(-1, plainShoulderX, bowYaw, bowRig.Off);
        Check(bowRig.Cant < 0.1f && bowRig.Hand.Z < 0.14f && Vector3.Distance(bShL, bowRig.Off) <= FpRig.MaxArmReach + 0.01f && Vector3.Distance(bShR, bowRig.Hand) <= FpRig.MaxArmReach + 0.01f,
            $"KCD2 full bow draw stands upright, anchors near cheek, and stays in reach (cant={bowRig.Cant:0.00}, anchorZ={bowRig.Hand.Z:0.00})");

        // 12. Left and Right horizontal cuts mirror cleanly around X=0 and stay inside real arm reach across the full sweep (zero clamp distortion).
        foreach (float t in new[] { 0f, 0.25f, 0.5f, 0.75f, 1f })
        {
            var r = FpRig.Path(AttackDir.Right, t, false);
            var l = FpRig.Path(AttackDir.Left, t, false);
            Check(MathF.Abs(r.Hand.X + l.Hand.X) < 1e-4f && MathF.Abs(r.Hand.Y - l.Hand.Y) < 1e-4f && MathF.Abs(r.Hand.Z - l.Hand.Z) < 1e-4f,
                $"left & right cut hands mirror at t={t:0.00} (R={r.Hand}, L={l.Hand})");
            Check(MathF.Abs(r.Dir.X + l.Dir.X) < 1e-4f && MathF.Abs(r.Dir.Y - l.Dir.Y) < 1e-4f && MathF.Abs(r.Dir.Z - l.Dir.Z) < 1e-4f,
                $"left & right cut blade dirs mirror at t={t:0.00}");
            float tyL = FpRig.TorsoYawDeg(Grip.One, false, true, l.Hand.X);
            float tyR = FpRig.TorsoYawDeg(Grip.One, false, true, r.Hand.X);
            float reachL = Vector3.Distance(FpRig.ShoulderSocket(1, plainShoulderX, tyL, l.Hand), l.Hand);
            float reachR = Vector3.Distance(FpRig.ShoulderSocket(1, plainShoulderX, tyR, r.Hand), r.Hand);
            Check(reachL <= FpRig.MaxArmReach && reachR <= FpRig.MaxArmReach,
                $"left & right cuts stay inside real arm reach without clamping at t={t:0.00} (L={reachL:0.000}, R={reachR:0.000})");
        }
    }
}

using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Ironfield;

/// BattleScreen: first- and third-person sensory immersion (drawing, camera & audio only; never touches the sim).
/// Personal terrain-synced footsteps/hooves, armour clink, heavy breathing, horse snorts, arrow near-miss whiz & flinch,
/// cavalry/beast/siege ground rumble, cold/exhausted breath mist, rain/mud lens drops, gallop wind wisps, concussion daze,
/// and subtle procedural pixel-art helmet visor framing in first person.
partial class BattleScreen
{
    readonly ImmersionState immersion = new();
    Battle? immersionFor;
    readonly HashSet<Projectile> whizzedArrows = new();
    readonly Dictionary<Projectile, Vector3> prevArrowPos = new();
    float snortTimer = 4f, prevSpeedPeak, stormFlashTimer = 9f, thunderDue = -1f, pressJostleTimer = 2f, fireGlint, battleHazeAcc;
    bool bowCreaked, wasDodging;

    struct LensDrop { public Vector2 Pos; public float Size, Age, Life, Fall; public bool Mud; }
    readonly List<LensDrop> lensDrops = new();
    Texture2D? dropTex, mudTex;
    readonly Dictionary<HelmVisorKind, Texture2D> visorTex = new();
    /// Optional shot-script override for helmet visor kind (null in normal play).
    HelmVisorKind? shotVisorOverride;
    /// Optional shot-script override for fight HUD mode (null in normal play).
    FightHudMode? shotHudOverride;

    /// Effective fight HUD mode: respects Settings.HudMode in play, stays Full during unrelated automated shots unless staged.
    FightHudMode EffectiveHudMode => shotHudOverride
        ?? (shotDir != null ? FightHudMode.Full : (FightHudMode)Math.Clamp(Settings.Current.HudMode, 0, 2));

    /// Cycle Full -> Dynamic -> Minimal fight HUD mode (Act.ToggleHud, F6).
    void CycleHudMode()
    {
        int next = (Settings.Current.HudMode + 1) % 3;
        Settings.Current.HudMode = next;
        if (shotDir == null && !Clip.On) Settings.Current.Save();
        host.Audio?.Play(Cue.Click, 0.45f);
        string word = (FightHudMode)next switch
        {
            FightHudMode.Dynamic => "DYNAMIC HUD",
            FightHudMode.Minimal => "MINIMAL HUD",
            _ => "FULL HUD",
        };
        hud.HudModeNote(word);
    }

    HelmVisorKind PlayerHelmVisor()
    {
        if (shotVisorOverride is { } ov) return ov;
        var p = battle.Player;
        if (!p.Active) return HelmVisorKind.None;
        bool enclosedMesh = puppet3D != null && host.MeshKit != null && host.MeshKit.Resolve(p.Type.Look).FullEnclosedHelm;
        return ImmersionState.VisorOf(p.Type.Look, enclosedMesh);
    }

    /// Low-frequency ground rumble vector from nearby cavalry charges, huge beasts and siege strikes.
    Vector3 RumbleOffset()
    {
        float r = immersion.Rumble * Settings.Current.CameraShake * (1f - MathHelper.SmoothStep(0, 1, blend));
        if (r <= 0.005f) return Vector3.Zero;
        float t = realTime * 19f;
        return new Vector3(
            MathF.Sin(t * 1.13f) * 0.45f,
            MathF.Sin(t * 1.91f + 0.7f) * 0.85f + MathF.Cos(t * 0.83f) * 0.35f,
            MathF.Cos(t * 1.37f) * 0.45f) * (0.042f * r);
    }

    /// GPU post-shader immersion vector: x = concussion edge blur/chromatic split, y = low-HP/daze colour drain,
    /// z = gallop radial speed focus, w = sun/fire lens warmth.
    Vector4 ImmersionShader()
    {
        if (command || Overlay || deploying || film != null) return Vector4.Zero;
        var p = battle.Player;
        if (!p.Active && !immersion.FallingDown) return Vector4.Zero;
        float viewScale = IsFirstPerson ? 1.0f : 0.78f;
        float hpFrac = p.Active ? p.Hp / MathF.Max(1f, p.Type.MaxHp) : 0f;
        float lowDrain = Math.Clamp((0.40f - hpFrac) / 0.35f, 0f, 1f);
        float fallBoost = immersion.FallingDown ? Math.Clamp(immersion.FallCamT / 0.9f, 0f, 1f) : 0f;
        float daze = Math.Clamp(MathF.Max(immersion.Daze, fallBoost * 0.85f) * viewScale, 0f, 1f);
        float drain = Math.Clamp(MathF.Max(lowDrain * 0.8f, daze * 0.75f), 0f, 1f);
        float speedFocus = Settings.Current.WeatherLens ? immersion.GallopWind * (IsFirstPerson ? 0.85f : 0.65f) : 0f;

        // Sun-glare warmth when facing toward the sun on clear days + fire warmth near burning oil/siege torches.
        var lookDir = IsFirstPerson ? fpAhead : Vector3.Normalize(focusPoint - eye + Vector3.UnitZ * 1e-4f);
        float sunDot = Math.Clamp(Vector3.Dot(lookDir, Vector3.Normalize(-World.SunDir)), 0f, 1f);
        float sunWarm = MathF.Pow(sunDot, 5f) * (1f - battle.Weather.Rain * 0.85f) * (1f - Sky.Night) * 0.65f;
        float warmth = Math.Clamp(MathF.Max(sunWarm, fireGlint * 0.72f), 0f, 1f);
        return new Vector4(daze, drain, speedFocus, warmth);
    }

    /// Close-to-eye steel clash sparks & warm flash in first person on parries, chambers and blocks.
    void EmitFpClashSparks(int count, Color col)
    {
        if (!IsFirstPerson || quality == Quality.Low || motes.Count > 1420) return;
        var origin = eye + fpAhead * 0.68f - fpUp * 0.08f + fpRight * 0.06f;
        for (int i = 0; i < count; i++)
        {
            var dir = new Vector3((fx.NextSingle() - 0.5f) * 2.2f, (fx.NextSingle() - 0.2f) * 1.8f, (fx.NextSingle() - 0.5f) * 1.4f);
            motes.Add(new Mote { Pos = origin, Vel = dir * (2.6f + fx.NextSingle() * 2.4f), Life = 0.24f + fx.NextSingle() * 0.14f, Max = 0.36f, Size = 0.036f, Col = col, Heavy = true });
        }
        AddGlow(battle.Player.Pos + battle.Player.Dir * 0.65f, battle.Player.Mounted ? 2.1f : 1.45f, col, 0.95f, 4.2f);
    }

    /// Physical commanding weapon salute + captain voice bark when issuing battle orders or rallying in fight view.
    void TriggerOrderSalute(Cmd c)
    {
        if (command || deploying || !battle.Player.Active) return;
        var kind = c switch
        {
            Cmd.Charge or Cmd.Engage or Cmd.Advance or Cmd.AttackMove => SaluteKind.PointForward,
            Cmd.Follow => SaluteKind.HoistSword,
            Cmd.Hold or Cmd.FormHere or Cmd.Spacing or Cmd.Formation => SaluteKind.HoldRaise,
            _ => SaluteKind.None,
        };
        if (kind == SaluteKind.None) return;
        immersion.TriggerSalute(kind);
        host.Audio?.Play(Cue.SaluteWhoosh, IsFirstPerson ? 0.52f : 0.36f);
        if (IsFirstPerson) rig.Jolt(new Vector3(0f, 0.14f, 0.24f), new Vector3(0f, -8f, 0f) * Settings.Current.CameraShake);
        if (Settings.Current.BattleBarks > 0 && VoiceProfile.ForUnit(battle.Player, battle.Options) is { } vp)
        {
            string line = kind switch { SaluteKind.PointForward => "Forward!", SaluteKind.HoistSword => "With me!", _ => "Hold fast!" };
            host.Audio?.Speak(vp, line, VoiceMood.Command, 0f, volume: 0.72f, priority: false, maxWords: 3);
        }
    }

    /// Per-frame immersion update: foley, breath mist, rumble, arrow near-misses, storms, press presence, lens drops, acoustics and dynamic HUD.
    void StepImmersion(float dt)
    {
        if (immersionFor != battle)
        {
            immersionFor = battle;
            immersion.Reset();
            whizzedArrows.Clear();
            prevArrowPos.Clear();
            lensDrops.Clear();
            snortTimer = 4f;
            prevSpeedPeak = 0f;
            stormFlashTimer = 9f;
            thunderDue = -1f;
            pressJostleTimer = 2f;
            fireGlint = 0f;
            bowCreaked = false;
            wasDodging = false;
        }

        var p = battle.Player;
        bool inFight = !command && !deploying && !Overlay && p.Active;
        bool liveSim = !paused && !menuOpen && !helpOpen && !deploying;
        float stepDt = liveSim ? dt : 0.0001f;

        // Trigger triumphant skyward sword hoist when pressing Rally in fight view.
        if (inFight && liveSim && battle.Input.Rally)
        {
            immersion.TriggerSalute(SaluteKind.HoistSword);
            host.Audio?.Play(Cue.SaluteWhoosh, IsFirstPerson ? 0.58f : 0.40f);
            if (IsFirstPerson) rig.Jolt(new Vector3(0f, 0.22f, 0.10f), new Vector3(0f, -14f, 0f) * Settings.Current.CameraShake);
        }

        // 1. Ground rumble, shoulder-to-shoulder press density & nearby firelight warmth.
        float rawRumble = 0f;
        float rawPress = 0f;
        bool foeClose = false;
        int nearFighting = 0;
        if (inFight && liveSim)
        {
            var eye2 = new Vector2(eye.X, eye.Z);
            var units = battle.Units;
            int pressMen = 0;
            for (int i = 0; i < units.Count; i++)
            {
                var u = units[i];
                if (!u.Active) continue;
                float d2 = Vector2.DistanceSquared(u.Pos, p.Pos);
                if (u.Team != p.Team && !u.Routing && d2 < 14f * 14f) foeClose = true;
                if (u == p) continue;
                if (d2 < 3.6f * 3.6f) pressMen++;
                if (d2 < 12f * 12f && u.Action is UnitAction.Windup or UnitAction.Active) nearFighting++;
                float ed2 = Vector2.DistanceSquared(u.Pos, eye2);
                if (u.Mounted && MathF.Abs(u.Speed) > 6.0f && ed2 < 16f * 16f)
                {
                    float prox = 1f - MathF.Sqrt(ed2) / 16f;
                    rawRumble += prox * prox * Math.Clamp((MathF.Abs(u.Speed) - 5.5f) / 6f, 0f, 1f) * 0.32f;
                    // Close charging horse brushing past kicks a tactile wind/shoulder nudge!
                    if (ed2 < 2.6f * 2.6f && fx.NextSingle() < stepDt * 3f)
                    {
                        float side = Vector2.Dot(Vector2.Normalize(u.Pos - p.Pos), RightOf(Forward(yaw)));
                        if (IsFirstPerson) rig.Jolt(new Vector3(-side * 0.14f, -0.05f, 0f), new Vector3(-side * 10f, 0f, -side * 12f) * Settings.Current.CameraShake);
                        else ThirdPersonJolt(new Vector3(0f, -side * 8f, -side * 12f));
                    }
                }
                else if (u.Type.Huge && ed2 < 18f * 18f && (u.Vel.LengthSquared() > 2f || u.Action == UnitAction.Active))
                {
                    float prox = 1f - MathF.Sqrt(ed2) / 18f;
                    rawRumble += prox * (u.Action == UnitAction.Active ? 0.65f : 0.30f);
                }
            }
            rawPress = Math.Clamp((pressMen - 1) / 5f, 0f, 1f);
            if (p.Mounted && MathF.Abs(p.Speed) > 7.5f)
                rawRumble += Math.Clamp((MathF.Abs(p.Speed) - 7.5f) / 5f, 0f, 1f) * 0.22f;
            foreach (var (cue, at) in battle.Sounds)
            {
                if (cue is Cue.WallFall or Cue.Crash or Cue.Ram or Cue.Thunder or Cue.TrollSweep || Synth.HeavyImpact(cue))
                {
                    float d = Vector2.Distance(at, eye2);
                    if (d < 30f)
                    {
                        float k = 1f - d / 30f;
                        rawRumble += k * (cue is Cue.WallFall or Cue.Crash ? 1.0f : 0.55f);
                        if (d < 9f && cue is Cue.WallFall or Cue.Crash or Cue.TrollSweep)
                            immersion.AddDaze(0.45f * k);
                    }
                }
            }

            // Compute warm firelight proximity from burning oil blazes or night siege torches
            float wantFire = 0f;
            foreach (var f in battle.Blazes)
            {
                float d = Vector2.Distance(f.Pos, p.Pos);
                if (d < 16f) wantFire = MathF.Max(wantFire, 1f - d / 16f);
            }
            if (battle.Options.Siege && Sky.Night > 0.25f) wantFire = MathF.Max(wantFire, 0.32f * Sky.Night);
            fireGlint += (wantFire - fireGlint) * (1f - MathF.Exp(-5f * stepDt));
        }
        else fireGlint = MathF.Max(0f, fireGlint - stepDt * 3f);

        // 2. Breath, exhaustion, daze decay, press density & exhale mist puffs.
        bool coldAir = battle.Weather.Snow || battle.Weather.Hour < 6.8f || battle.Weather.Hour > 20.2f;
        var (exhalePuff, breathCue) = immersion.StepVitals(p, stepDt, MathF.Min(1f, rawRumble), coldAir, rawPress);
        var audio = host.Audio;

        if (inFight && liveSim)
        {
            // 3. Synced personal footsteps, hoofbeats, armour clink, mount tack & shield-arrow hits.
            var (step, shieldArrow) = immersion.StepLocomotion(p, stepDt, out bool mountedChanged);
            float viewGain = IsFirstPerson ? 1.0f : 0.72f;
            if (mountedChanged && audio != null)
                audio.Play(Cue.HorseTack, 0.55f * viewGain, priority: true);

            // Bow string & yew stave creak when drawing past 55% tension
            bool drawingBow = Look.GripOf(p.Type.Look.Weapon) == Grip.Bow && p.Charging && p.Charge > 0.55f;
            if (drawingBow && !bowCreaked)
            {
                bowCreaked = true;
                audio?.Play(Cue.BowCreak, 0.45f * viewGain, 0.12f);
            }
            else if (!p.Charging) bowCreaked = false;

            // Player dodge boot-kick turf/snow/mud spray
            bool dodging = p.DodgeTimer > 0.05f;
            if (dodging && !wasDodging && quality != Quality.Low)
            {
                var gk = battle.Terrain.GroundAt(p.Pos);
                var col = battle.Weather.Snow ? new Color(230, 238, 246) : gk == GroundKind.Mud ? new Color(72, 54, 36) : new Color(168, 152, 118);
                Spray(p.Pos, 0.10f, 5, col, 2.2f, 0.55f, 0.08f, true);
                audio?.Play(Cue.ArmourClink, 0.32f * ImmersionState.ArmourClinkWeight(p.Type.Coat) * viewGain);
            }
            wasDodging = dodging;

            // Close-quarters shield-wall press jostle audio (armour brushing right beside left/right ear)
            if (immersion.PressDensity > 0.35f && audio != null)
            {
                pressJostleTimer -= stepDt * (0.7f + immersion.PressDensity);
                if (pressJostleTimer <= 0f)
                {
                    pressJostleTimer = 1.6f + fx.NextSingle() * 2.4f;
                    float pan = (fx.Next(2) == 0 ? -1f : 1f) * (0.55f + fx.NextSingle() * 0.35f);
                    audio.Play(Cue.ArmourClink, 0.16f + 0.16f * immersion.PressDensity, pan);
                }
            }

            // Heavy rainstorm distant lightning flash + delayed rolling thunder!
            if (battle.Weather.Rain > 0.55f && !battle.Weather.Snow && shotDir == null)
            {
                stormFlashTimer -= stepDt;
                if (stormFlashTimer <= 0f)
                {
                    stormFlashTimer = 14f + fx.NextSingle() * 18f;
                    Flash(0.42f);
                    Brighten(0.55f, new Vector3(0.86f, 0.93f, 1.0f));
                    thunderDue = 0.75f + fx.NextSingle() * 1.65f;
                }
                if (thunderDue > 0f)
                {
                    thunderDue -= stepDt;
                    if (thunderDue <= 0f)
                    {
                        audio?.Play(Cue.Thunder, 0.72f, (fx.NextSingle() - 0.5f) * 0.7f);
                        Kick(0.12f);
                    }
                }
            }

            // Hanging sun-lit battle dust & embers drifting through thick nearby melee
            battleHazeAcc += stepDt;
            if (battleHazeAcc >= 0.18f && quality != Quality.Low && motes.Count < 1380)
            {
                battleHazeAcc = 0f;
                if (nearFighting >= 4)
                {
                    var off = new Vector2((fx.NextSingle() - 0.5f) * 14f, (fx.NextSingle() - 0.5f) * 14f);
                    var hazeCol = battle.Weather.Rain > 0.3f ? new Color(132, 128, 120) : new Color(204, 188, 152);
                    motes.Add(new Mote { Pos = G(p.Pos + off, 0.6f + fx.NextSingle() * 1.4f), Vel = new Vector3(0.45f, 0.16f, 0.25f), Life = 2.6f, Max = 2.6f, Size = 0.52f, Grow = 0.42f, Col = hazeCol });
                }
            }

            if (shieldArrow)
            {
                if (IsFirstPerson) rig.Jolt(new Vector3(0.35f, -0.35f, -1.25f), new Vector3(-14, -10, 16) * Settings.Current.CameraShake);
                else ThirdPersonJolt(new Vector3(-16f, -14f, 22f));
                Kick(0.10f);
                audio?.Play(Cue.ArrowShield, 0.85f, -0.22f, priority: true);
                Spray(p.Pos + p.Dir * 0.5f, p.Mounted ? 1.9f : 1.25f, 5, new Color(205, 172, 124), 2.4f, 0.28f, 0.06f, true);
            }

            if (step is { } st && audio != null)
            {
                var kind = battle.Terrain.GroundAt(p.Pos);
                bool wet = battle.Terrain.WaterDepth(p.Pos) > 0.05f;
                Cue footCue = wet ? Cue.Splash
                    : kind == GroundKind.Mud ? Cue.Squelch
                    : battle.Weather.Snow ? Cue.SnowCrunch
                    : kind == GroundKind.Bridge ? Cue.Hollow
                    : st.Mounted ? Cue.HoofBeat
                    : kind is GroundKind.Road or GroundKind.Street or GroundKind.Stony ? Cue.GravelStep
                    : Cue.BootGrass;
                float vol = (st.Mounted ? 0.52f : 0.42f) * st.Strength * viewGain;
                audio.Play(footCue, vol, st.Pan * (IsFirstPerson ? 1f : 0.45f));

                float clink = ImmersionState.ArmourClinkWeight(p.Type.Coat);
                if (clink > 0.05f && (!st.Mounted || st.Hard || fx.NextSingle() < 0.45f))
                    audio.Play(Cue.ArmourClink, (0.14f + 0.24f * clink) * st.Strength * (st.Hard ? 1.25f : 0.8f) * viewGain, st.Pan * 0.5f);

                // Kick up splashes/mud flecks when running or riding through water or mud
                if ((wet || kind == GroundKind.Mud) && Settings.Current.WeatherLens && st.Strength > 0.55f && fx.NextSingle() < (st.Mounted ? 0.55f : 0.28f))
                    SpawnLensDrop(mud: !wet);
            }

            // Horse snort after galloping hard or pulling up sharply
            if (p.Mounted && audio != null)
            {
                float spd = MathF.Abs(p.Speed);
                if (spd > prevSpeedPeak) prevSpeedPeak = spd;
                else prevSpeedPeak = MathF.Max(spd, prevSpeedPeak - stepDt * 3.5f);
                snortTimer -= stepDt;
                if (snortTimer <= 0f && (spd > 6.5f || (prevSpeedPeak > 6.5f && spd < 2.2f)))
                {
                    snortTimer = 5.5f + fx.NextSingle() * 6.5f;
                    audio.Play(Cue.HorseSnort, 0.48f * viewGain, 0f);
                }
            }

            if (breathCue && audio != null)
            {
                float hpLow = Math.Clamp((0.35f - p.Hp / MathF.Max(1f, p.Type.MaxHp)) / 0.35f, 0f, 1f);
                float stress = MathF.Max(immersion.Exhaustion, hpLow);
                audio.Play(Cue.BreathHeavy, Math.Clamp(0.24f + 0.48f * stress, 0f, 0.72f) * (IsFirstPerson ? 1f : 0.65f), 0f);
            }

            if (exhalePuff && quality != Quality.Low && motes.Count < 1420)
                EmitBreathMist(p, coldAir);

            CheckArrowNearMisses();
        }

        // 4. Enclosed-helm & concussion acoustics on AudioEngine.
        float helmMuffle = IsFirstPerson && Settings.Current.HelmetVisor && !command ? ImmersionState.HelmMuffleOf(PlayerHelmVisor()) : 0f;
        audio?.SetImmersionAcoustics(inFight ? immersion.Daze : 0f, helmMuffle);

        // 5. Lens rain droplets & mud specks.
        StepLensDrops(stepDt, inFight);

        // 6. Dynamic / Minimal HUD slide visibility.
        immersion.StepHudVisibility(
            EffectiveHudMode, p, battle.Time, foeClose, infoMode, fieldCommand,
            wheelOpen || capWheel, paused, speed != NormalSpeed, selected.Count > 0, dt);
    }

    void EmitBreathMist(Unit p, bool coldAir)
    {
        float alpha = coldAir ? 0.62f : 0.36f;
        var col = new Color(228, 236, 244) * alpha;
        if (IsFirstPerson)
        {
            // Faint warm breath wisp drifting forward and slightly upward from below eye level (never blocks crosshair)
            var origin = eye + fpAhead * 0.58f - fpUp * 0.22f + fpRight * ((fx.NextSingle() - 0.5f) * 0.06f);
            var vel = fpAhead * 0.65f + Vector3.UnitY * 0.28f + new Vector3((fx.NextSingle() - 0.5f) * 0.2f, 0f, (fx.NextSingle() - 0.5f) * 0.2f);
            motes.Add(new Mote { Pos = origin, Vel = vel, Life = 0.75f, Max = 0.75f, Size = 0.14f, Grow = 0.28f, Fall = -0.35f, Col = col });
        }
        else
        {
            var fwd = new Vector3(MathF.Cos(p.ViewFacing), 0, MathF.Sin(p.ViewFacing));
            float mouthY = (p.Mounted ? 2.38f : 1.56f) * Physique.DrawnSize(p, p.Type.Look);
            var origin = G(p.Pos, mouthY) + fwd * 0.28f;
            motes.Add(new Mote { Pos = origin, Vel = fwd * 0.55f + Vector3.UnitY * 0.25f, Life = 0.9f, Max = 0.9f, Size = 0.16f, Grow = 0.32f, Fall = -0.35f, Col = col });
        }
        // Mounted horse nostrils steam in cold weather or after galloping!
        if (p.Mounted && (coldAir || MathF.Abs(p.Speed) > 5.5f))
        {
            var hFwd = new Vector3(MathF.Cos(p.ViewHeading), 0, MathF.Sin(p.ViewHeading));
            var hRight = new Vector3(-hFwd.Z, 0, hFwd.X);
            var nose = G(p.Pos, 1.52f) + hFwd * 1.18f;
            for (int side = -1; side <= 1; side += 2)
                motes.Add(new Mote { Pos = nose + hRight * (0.09f * side), Vel = hFwd * 0.5f + hRight * (0.28f * side) - Vector3.UnitY * 0.12f, Life = 0.85f, Max = 0.85f, Size = 0.15f, Grow = 0.34f, Fall = -0.32f, Col = col });
        }
    }

    /// Detect enemy arrows/bolts/javelins whipping past the camera eye and play stereo whiz + tiny micro-flinch.
    void CheckArrowNearMisses()
    {
        if (battle.Arrows.Count == 0)
        {
            if (prevArrowPos.Count > 0) prevArrowPos.Clear();
            if (whizzedArrows.Count > 0) whizzedArrows.Clear();
            return;
        }
        var right = IsFirstPerson ? fpRight : Matrix.Invert(view).Right;
        var audio = host.Audio;
        foreach (var a in battle.Arrows)
        {
            if (a.Stuck >= 0 || a.Shooter.IsPlayer) continue;
            if (!prevArrowPos.TryGetValue(a, out var prev)) prev = a.Pos - a.Vel * (1f / 60f);
            prevArrowPos[a] = a.Pos;
            if (whizzedArrows.Contains(a)) continue;
            if (ImmersionState.NearMiss(prev, a.Pos, eye, right, IsFirstPerson ? 3.8f : 3.2f, out float pan, out float close))
            {
                whizzedArrows.Add(a);
                audio?.Play(Cue.ArrowWhiz, Math.Clamp(0.45f + 0.55f * close, 0f, 1f), pan, priority: true);
                if (close > 0.35f)
                {
                    float flinch = (close - 0.35f) * Settings.Current.CameraShake;
                    if (IsFirstPerson) rig.Jolt(new Vector3(-pan * 0.18f, -0.12f, -0.10f) * flinch, new Vector3(-pan * 14f, 6f, -pan * 18f) * flinch);
                    else ThirdPersonJolt(new Vector3(5f, -pan * 10f, -pan * 14f) * flinch);
                }
            }
        }
        if (prevArrowPos.Count > 900) prevArrowPos.Clear();
        if (whizzedArrows.Count > 900) whizzedArrows.RemoveWhere(a => !battle.Arrows.Contains(a));
    }

    void SpawnLensDrop(bool mud)
    {
        if (lensDrops.Count >= 22) return;
        // Keep the centre combat zone clean: cluster droplets in the outer ring (r = 0.60..1.05).
        float a = mud ? MathHelper.Lerp(0.18f * MathF.PI, 0.82f * MathF.PI, fx.NextSingle()) : fx.NextSingle() * MathF.Tau;
        float r = mud ? 0.72f + 0.28f * fx.NextSingle() : 0.62f + 0.40f * fx.NextSingle();
        var pos = new Vector2(0.5f + 0.5f * MathF.Cos(a) * r, 0.5f + 0.5f * MathF.Sin(a) * r);
        lensDrops.Add(new LensDrop
        {
            Pos = pos,
            Size = mud ? (0.65f + fx.NextSingle() * 0.95f) : (0.55f + fx.NextSingle() * 0.95f),
            Age = 0f,
            Life = mud ? (2.2f + fx.NextSingle() * 1.4f) : (1.5f + fx.NextSingle() * 1.3f),
            Fall = mud ? (0.008f + fx.NextSingle() * 0.012f) : (0.045f + fx.NextSingle() * 0.065f),
            Mud = mud,
        });
    }

    void StepLensDrops(float dt, bool inFight)
    {
        for (int i = lensDrops.Count - 1; i >= 0; i--)
        {
            var d = lensDrops[i];
            d.Age += dt;
            d.Pos.Y += d.Fall * dt * (0.4f + 0.8f * (d.Age / d.Life));
            if (d.Age >= d.Life || d.Pos.Y > 1.08f) lensDrops.RemoveAt(i);
            else lensDrops[i] = d;
        }
        if (!inFight || !Settings.Current.WeatherLens || battle.Weather.Snow || battle.Weather.Rain < 0.18f) return;
        // Looking skyward catches more rain; looking down shields the brow
        float skyCatch = Math.Clamp(1.0f - pitch * 0.8f, 0.25f, 1.4f);
        float rate = battle.Weather.Rain * (IsFirstPerson ? 7.5f : 4.2f) * skyCatch;
        if (fx.NextSingle() < dt * rate) SpawnLensDrop(mud: false);
    }

    // ---------- procedural textures & overlay ----------

    void EnsureLensTextures()
    {
        if (dropTex != null) return;
        // 1. Glistening water droplet (16x22 teardrop with top highlight & dark refraction rim)
        const int dw = 16, dh = 22;
        var dp = new Color[dw * dh];
        for (int y = 0; y < dh; y++)
            for (int x = 0; x < dw; x++)
            {
                float nx = (x - dw * 0.5f + 0.5f) / (dw * 0.42f);
                float ny = (y - dh * 0.56f + 0.5f) / (dh * 0.42f);
                // Taper top into teardrop
                float taper = ny < 0f ? 1f + (-ny) * 0.65f : 1f;
                float r = MathF.Sqrt(nx * nx * taper * taper + ny * ny);
                if (r > 1f) { dp[y * dw + x] = Color.Transparent; continue; }
                float edge = Math.Clamp((1f - r) * 3.5f, 0f, 1f);
                float spec = MathF.Exp(-((nx + 0.28f) * (nx + 0.28f) + (ny + 0.30f) * (ny + 0.30f)) * 9f);
                float rim = r > 0.72f ? (r - 0.72f) / 0.28f : 0f;
                float a = Math.Clamp((0.16f + 0.36f * rim + 0.65f * spec) * edge, 0f, 0.85f);
                byte cr = (byte)(MathHelper.Lerp(170f, 255f, spec) * a);
                byte cg = (byte)(MathHelper.Lerp(196f, 255f, spec) * a);
                byte cb = (byte)(MathHelper.Lerp(214f, 255f, spec) * a);
                dp[y * dw + x] = new Color(cr, cg, cb, (byte)(a * 255f));
            }
        dropTex = new Texture2D(GraphicsDevice, dw, dh);
        dropTex.SetData(dp);

        // 2. Mud fleck (16x16 organic earth smear)
        const int mw = 16;
        var mp = new Color[mw * mw];
        var mr = new Random(73);
        float[] ma = new float[mw * mw];
        for (int k = 0; k < 6; k++)
        {
            float cx = 8 + (mr.NextSingle() - 0.5f) * 6, cy = 8 + (mr.NextSingle() - 0.5f) * 6, rad = 2.2f + mr.NextSingle() * 2.8f;
            for (int y = 0; y < mw; y++)
                for (int x = 0; x < mw; x++)
                {
                    float d = MathF.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
                    if (d < rad) ma[y * mw + x] = MathF.Max(ma[y * mw + x], Math.Clamp((rad - d) / (rad * 0.45f), 0f, 1f));
                }
        }
        for (int i = 0; i < mp.Length; i++)
        {
            float a = ma[i] * 0.78f;
            mp[i] = new Color((byte)(68 * a), (byte)(50 * a), (byte)(34 * a), (byte)(a * 255));
        }
        mudTex = new Texture2D(GraphicsDevice, mw, mw);
        mudTex.SetData(mp);
    }

    /// Procedurally paint a subtle, Ironfield pixel-art helmet framing overlay (320x180, premultiplied RGBA).
    /// Always leaves the central ~80%+ of the viewport completely open so combat sightlines stay razor-sharp.
    Texture2D VisorTexture(HelmVisorKind kind)
    {
        if (visorTex.TryGetValue(kind, out var cached)) return cached;
        const int w = 320, h = 180;
        var px = new Color[w * h];
        int[] bayer = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };

        for (int y = 0; y < h; y++)
        {
            float v = y / (float)(h - 1); // 0 top, 1 bottom
            for (int x = 0; x < w; x++)
            {
                float u = x / (float)(w - 1) * 2f - 1f; // -1 left .. +1 right
                float au = MathF.Abs(u);

                // Compute signed depth inside steel rim (> 0 means metal).
                float topRim = kind switch
                {
                    HelmVisorKind.Open => 0.055f + 0.045f * au * au,
                    HelmVisorKind.Visored => 0.085f + 0.085f * au * au,
                    HelmVisorKind.Enclosed => 0.115f + 0.115f * au * au,
                    _ => 0f,
                };
                // Subtle nasal dip at top center for open/visored/enclosed helms (kept shallow so horizon stays open).
                if (au < 0.08f)
                {
                    float nasal = (1f - au / 0.08f);
                    topRim += (kind == HelmVisorKind.Enclosed ? 0.055f : kind == HelmVisorKind.Visored ? 0.032f : 0.018f) * nasal * nasal;
                }

                float cheekRim = 0f;
                float bottomRim = 0f;
                if (kind == HelmVisorKind.Visored)
                {
                    // Tapered cheek-plates creeping gently in from lower-left and lower-right corners only
                    float lowK = Math.Clamp((v - 0.56f) / 0.44f, 0f, 1f);
                    cheekRim = 0.89f - 0.19f * lowK * lowK;
                    bottomRim = 0.965f - 0.045f * au * au;
                }
                else if (kind == HelmVisorKind.Enclosed)
                {
                    // Knightly helm cheek & chin frame (still leaves a wide, clear horizontal sightline!)
                    float sideCurve = 0.91f - 0.14f * MathF.Pow(Math.Clamp((v - 0.35f) / 0.65f, 0f, 1f), 1.4f) - 0.07f * MathF.Pow(Math.Clamp((0.35f - v) / 0.35f, 0f, 1f), 1.6f);
                    cheekRim = sideCurve;
                    bottomRim = 0.92f - 0.075f * au * au;
                }

                float dTop = topRim - v;
                float dSide = cheekRim > 0f ? au - cheekRim : -1f;
                float dBot = bottomRim > 0f ? v - bottomRim : -1f;
                float depth = MathF.Max(dTop, MathF.Max(dSide, dBot));

                if (depth <= -0.045f) { px[y * w + x] = Color.Transparent; continue; }

                if (depth <= 0f)
                {
                    // Soft inner penumbra shadow right inside the steel edge so it blends organically into the scene
                    float sh = 1f - (-depth / 0.045f);
                    float a = sh * sh * (kind == HelmVisorKind.Open ? 0.34f : 0.48f);
                    float dither = (bayer[(y & 3) * 4 + (x & 3)] + 0.5f) / 16f;
                    a = MathF.Floor(a * 10f + dither) / 10f;
                    px[y * w + x] = new Color((byte)(10 * a), (byte)(12 * a), (byte)(16 * a), (byte)(a * 255f));
                    continue;
                }

                // Inside the steel plate itself: dark brushed iron with subtle bevel catch-light, rivets & battle scratches
                bool innerLip = depth < 0.011f;
                bool breathHole = kind == HelmVisorKind.Enclosed && v > 0.935f && au is > 0.22f and < 0.64f && ((x / 5) % 2 == 0) && (y % 4 == 1);
                if (breathHole)
                {
                    px[y * w + x] = new Color(18, 20, 26, 175);
                    continue;
                }
                // Subtle forged iron rivets spaced cleanly along the brow rim
                bool rivet = kind != HelmVisorKind.Open && depth is > 0.022f and < 0.052f && v < 0.16f && (Math.Abs((x % 44) - 22) <= 1) && (Math.Abs(y - (int)(topRim * h - 7)) <= 1);
                // A few authentic short steel battle-scratches on the brow and cheek plates (no periodic dots)
                bool scratch = kind != HelmVisorKind.Open && depth > 0.016f
                    && ((x is >= 42 and <= 54 && Math.Abs((y - 9) - (x - 42) / 3) == 0)
                    || (x is >= 258 and <= 272 && Math.Abs((y - 12) + (x - 258) / 3) == 0)
                    || (v > 0.65f && x is >= 10 and <= 22 && Math.Abs((y - 138) - (x - 10) / 2) == 0));
                float grain = (((x * 13 + y * 37) & 7) - 3.5f) * 0.008f;
                float shade = rivet ? 0.34f : scratch ? 0.25f : innerLip ? 0.29f : MathHelper.Lerp(0.14f, 0.06f, Math.Clamp(depth / 0.09f, 0f, 1f)) + grain;
                // Cool forged-iron ramp (matches DESIGN.md selective cool shadow + subtle gilt/steel edge highlight)
                float aMetal = kind == HelmVisorKind.Open ? 0.72f : 0.82f;
                byte r = (byte)Math.Clamp(shade * 225f * aMetal, 0, 255);
                byte g = (byte)Math.Clamp(shade * 232f * aMetal, 0, 255);
                byte b = (byte)Math.Clamp(shade * 250f * aMetal, 0, 255);
                px[y * w + x] = new Color(r, g, b, (byte)(aMetal * 255f));
            }
        }
        var tex = new Texture2D(GraphicsDevice, w, h);
        tex.SetData(px);
        return visorTex[kind] = tex;
    }

    /// Draw first- and third-person sensory overlays (rain/mud lens drops, gallop wind wisps, exhaustion/daze vignette,
    /// and subtle first-person helmet visor framing) right alongside the blood vignette before the HUD.
    void DrawImmersionOverlay(Ui ui)
    {
        if (command || Overlay || deploying) return;
        var p = battle.Player;
        if (!p.Active) return;

        MakeVeil();
        EnsureLensTextures();
        var all = new Rectangle(0, 0, ui.W, ui.H);
        float viewScale = IsFirstPerson ? 1.0f : 0.70f;

        // 1. Exhaustion & concussion daze peripheral dim (works in BOTH 1st and 3rd person).
        if (immersion.Exhaustion > 0.08f)
        {
            float pulse = 0.5f + 0.5f * MathF.Sin(realTime * 4.2f);
            float a = Math.Clamp(immersion.Exhaustion * (0.24f + 0.12f * pulse) * viewScale, 0f, 0.42f);
            ui.Sb.Draw(veilTex!, all, new Color(8, 10, 14) * a);
        }
        if (immersion.Daze > 0.04f)
        {
            float a = Math.Clamp(immersion.Daze * 0.52f * viewScale, 0f, 0.58f);
            ui.Sb.Draw(veilTex!, all, new Color(18, 12, 16) * a);
        }

        // 2. Rain droplets & mud specks on the outer edges of the lens.
        if (Settings.Current.WeatherLens && lensDrops.Count > 0)
        {
            int u = Math.Max(1, (int)MathF.Round(ui.H / 360f));
            foreach (var d in lensDrops)
            {
                float lifeFrac = d.Age / d.Life;
                float fade = MathF.Min(1f, lifeFrac * 6f) * MathF.Min(1f, (1f - lifeFrac) * 2.5f) * viewScale;
                if (fade <= 0.02f) continue;
                var tex = d.Mud ? mudTex! : dropTex!;
                int w = (int)(tex.Width * d.Size * 0.72f) * u;
                int h = (int)(tex.Height * d.Size * 0.72f) * u;
                int cx = (int)(d.Pos.X * ui.W), cy = (int)(d.Pos.Y * ui.H);
                if (!d.Mud && d.Age > 0.12f)
                {
                    // Subtle glistening wet streak trail left above sliding raindrop
                    int trailH = Math.Min(ui.U(26), (int)(d.Fall * d.Age * ui.H * 0.75f));
                    int tw = Math.Max(1, w / 4);
                    if (trailH > u)
                        ui.Rect(new Rectangle(cx - tw / 2, cy - h / 2 - trailH, tw, trailH), new Color(185, 208, 224) * (fade * 0.24f));
                }
                var r = new Rectangle(cx - w / 2, cy - h / 2, w, h);
                ui.Sb.Draw(tex, r, Color.White * (fade * (d.Mud ? 0.78f : 0.88f)));
            }
        }

        // 3. Gallop speed-wind wisps around the outer periphery.
        if (Settings.Current.WeatherLens && immersion.GallopWind > 0.08f)
        {
            float gw = immersion.GallopWind * viewScale;
            var center = new Vector2(ui.W * 0.5f, ui.H * 0.5f);
            float radBase = MathF.Min(ui.W, ui.H) * 0.44f;
            for (int i = 0; i < 12; i++)
            {
                float ang = i * (MathF.Tau / 12f) + MathF.Sin(i * 3.7f) * 0.14f;
                float phase = (realTime * (2.6f + (i % 3) * 0.45f) + i * 0.37f) % 1f;
                float r0 = radBase * (0.82f + phase * 0.34f);
                float r1 = r0 + ui.U(22 + 34 * gw);
                var dir = new Vector2(MathF.Cos(ang) * 1.45f, MathF.Sin(ang));
                float a = MathF.Sin(phase * MathF.PI) * gw * 0.18f;
                var p0 = center + dir * r0;
                var p1 = center + dir * r1;
                var col = new Color(224, 232, 240) * a;
                var seg = p1 - p0;
                ui.Sb.Draw(font.Texture, p0, font.White, col, MathF.Atan2(seg.Y, seg.X), new Vector2(0, 0.5f), new Vector2(seg.Length(), Math.Max(1, ui.U(1.5f))), SpriteEffects.None, 0);
            }
        }

        // 4. Subtle first-person helmet visor / brim framing (shifts smoothly with head sway & bob), plus breath condensation.
        if (IsFirstPerson && Settings.Current.HelmetVisor)
        {
            var kind = PlayerHelmVisor();
            if (kind != HelmVisorKind.None)
            {
                bool coldOrWinded = battle.Weather.Snow || immersion.Exhaustion > 0.25f;
                if (kind is HelmVisorKind.Visored or HelmVisorKind.Enclosed && coldOrWinded)
                {
                    float pulse = 0.5f + 0.5f * MathF.Sin(realTime * (2.2f + immersion.Exhaustion * 2.4f));
                    float fogA = Math.Clamp((battle.Weather.Snow ? 0.14f : 0f) + immersion.Exhaustion * 0.20f, 0f, 0.28f) * (0.45f + 0.55f * pulse);
                    int fh = (int)(ui.H * 0.14f);
                    ui.Sb.Draw(veilTex!, new Rectangle(0, ui.H - fh, ui.W, fh * 2), new Color(214, 226, 238) * fogA);
                }
                var tex = VisorTexture(kind);
                int padX = (int)(ui.W * 0.032f), padY = (int)(ui.H * 0.032f);
                int ox = (int)(rig.VisorShift.X * ui.W), oy = (int)(rig.VisorShift.Y * ui.H);
                var vr = new Rectangle(-padX + ox, -padY + oy, ui.W + padX * 2, ui.H + padY * 2);
                ui.Sb.Draw(tex, vr, Color.White);
            }
        }
    }

    // ---------- immersion visual verification shots ----------

    List<(string Name, Action Stage)>? immShots;
    int immShot, immFrames;

    List<(string, Action)> ImmersionShots(Battle b)
    {
        var p = b.Player;
        b.AddSquad(1, Troops.Get("brevon_fyrd"), 6, new(0, -4f), 6, -Vector2.UnitY);
        var list = new List<(string, Action)>();
        void Prep(bool fp, HelmVisorKind visor, FightHudMode hudMode, bool mounted, float speed, bool rain, bool hurt)
        {
            firstPerson = fp;
            shotVisorOverride = visor;
            shotHudOverride = hudMode;
            Settings.Current.HelmetVisor = true;
            Settings.Current.WeatherLens = true;
            p.Action = UnitAction.None; p.Charging = false; p.Charge = p.Cooldown = p.CouchBlend = 0;
            p.Hp = hurt ? p.Type.MaxHp * 0.42f : p.Type.MaxHp;
            p.Stamina = hurt ? 20f : 100f;
            if (hurt && p.ShieldMaxHp > 0f) p.ShieldHp = p.ShieldMaxHp * 0.28f; // show battered shield wear in combat shot
            else if (p.ShieldMaxHp > 0f) p.ShieldHp = p.ShieldMaxHp;
            p.Horse = mounted ? Troops.Mount("warhorse") : null;
            p.HorseHp = p.Horse?.Hp ?? 0;
            p.Speed = speed;
            p.Pos = new(0, mounted ? -16f : -9.5f);
            p.Vel = mounted ? new Vector2(0, speed) : Vector2.Zero;
            p.Facing = p.Heading = p.ViewFacing = p.ViewHeading = yaw = MathHelper.PiOver2;
            pitch = mounted ? 0.14f : 0.08f;
            fieldDist = 3.2f;
            lensDrops.Clear();
            if (rain)
            {
                for (int i = 0; i < 12; i++) { SpawnLensDrop(mud: false); var ld = lensDrops[^1]; ld.Age = 0.45f; lensDrops[^1] = ld; }
                for (int i = 0; i < 4; i++) SpawnLensDrop(mud: true);
            }
            Tips.Drop("field"); Tips.Drop("listen"); Tips.Drop("fieldcmd");
            if (hurt)
            {
                p.HitFrom = p.Pos + new Vector2(2f, 2f);
                FirstPersonHurt(24f);
                immersion.AddDaze(0.42f);
                immersion.NoteCombatActivity();
            }
            else
            {
                hurtAt = -9f;
                wounds.Clear();
                blots.Clear();
                immersion.Reset();
                // Pre-settle Dynamic/Minimal HUD to its calm tucked state for the shot
                for (int k = 0; k < 180; k++)
                    immersion.StepHudVisibility(hudMode, p, 30f, foeClose: false, infoMode: false, fieldCmd: false, wheelOpen: false, paused: false, speedChanged: false, hasSelection: false, 1f / 60f);
                if (mounted && speed > 8f)
                    for (int k = 0; k < 40; k++) immersion.StepVitals(p, 1f / 60f, 0.35f, coldAir: true);
            }
        }
        list.Add(("imm-fp-open-helm", () => Prep(true, HelmVisorKind.Open, FightHudMode.Dynamic, false, 0f, false, false)));
        list.Add(("imm-fp-visored-rain", () => Prep(true, HelmVisorKind.Visored, FightHudMode.Minimal, false, 0f, true, false)));
        list.Add(("imm-fp-enclosed-combat", () => { Prep(true, HelmVisorKind.Enclosed, FightHudMode.Dynamic, false, 0f, false, true); rig.Blood = 0.78f; EmitFpClashSparks(14, new Color(255, 240, 175)); }));
        list.Add(("imm-fp-salute", () => { Prep(true, HelmVisorKind.Visored, FightHudMode.Minimal, false, 0f, false, false); immersion.TriggerSalute(SaluteKind.PointForward); }));
        list.Add(("imm-tp-gallop-wind", () => Prep(false, HelmVisorKind.None, FightHudMode.Dynamic, true, 11.5f, false, false)));
        list.Add(("imm-tp-minimal-duel", () => Prep(false, HelmVisorKind.None, FightHudMode.Minimal, false, 0f, false, true)));
        return list;
    }

    bool StepImmersionShots()
    {
        if (pendingShot != null) return true;
        if (immShot >= immShots!.Count) { shotVisorOverride = null; shotHudOverride = null; return false; }
        if (immFrames == 0) immShots[immShot].Stage();
        if (++immFrames >= 16)
        {
            pendingShot = immShots[immShot].Name;
            immShot++;
            immFrames = 0;
        }
        return true;
    }
}

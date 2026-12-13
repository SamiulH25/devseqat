using Microsoft.Xna.Framework;

namespace Ironfield;

/// Subtle first-person helmet silhouette classification (derived from Look.Head / HelmPiece).
public enum HelmVisorKind { None, Open, Visored, Enclosed }

/// Fight HUD presentation mode (0 = full classic, 1 = dynamic auto-fade, 2 = minimal diegetic).
public enum FightHudMode { Full = 0, Dynamic = 1, Minimal = 2 }

/// Physical command salute gesture performed by the captain when issuing battle orders or rallying.
public enum SaluteKind { None = 0, PointForward = 1, HoistSword = 2, HoldRaise = 3 }

/// Headless immersion state for first- and third-person combat (drawing, camera & audio only; never touches the sim).
/// Tracks synced stride/hoofbeat cadence, breath mist & heavy breathing, concussion daze, ground rumble,
/// arrow near-miss geometry, free-look gaze spring, and dynamic HUD visibility.
sealed class ImmersionState
{
    // ---------- helmet classification ----------

    /// Classify a captain's helmet for subtle first-person visor framing and enclosed-helm acoustics.
    public static HelmVisorKind VisorOf(Look look, bool fullEnclosedMesh = false)
    {
        string h = (look.Head ?? "").ToLowerInvariant();
        if (h is "" or "none" or "cap" or "hood" or "furcap" or "turban" or "coif" or "wool_coif"
            or "felt_bonnet" or "sea_cap" or "sack_hood" or "feather_cap" or "tarn_cowl"
            or "wolf_fur" or "bearhead" or "whitebear" or "war_mane" or "brigand_hat")
            return HelmVisorKind.None;

        if (h.Contains("greathelm") || h.Contains("great") || h.Contains("frogmouth")
            || h.Contains("armet") || h.Contains("bucket") || h.Contains("hollow_crown")
            || h.Contains("faceplate") || h.Contains("sun_slit") || h.Contains("veil_pot")
            || h.Contains("glass_visor") || h.Contains("lens_helm"))
            return HelmVisorKind.Enclosed;

        if (h.Contains("visor") || h.Contains("sallet") || h.Contains("bascinet") || h.Contains("barbute")
            || h.Contains("bevor") || h.Contains("mask") || h.Contains("gjermundbu")
            || h.Contains("vendel") || h.Contains("spectacle") || h.Contains("boar_helm")
            || h.Contains("wolfsworn") || h.Contains("lion"))
            return HelmVisorKind.Visored;

        if (fullEnclosedMesh) return HelmVisorKind.Visored;
        return HelmVisorKind.Open;
    }

    /// Subtle acoustic attenuation inside a helmet (0 = open air, up to 0.22 = full enclosed great helm).
    public static float HelmMuffleOf(HelmVisorKind k) => k switch
    {
        HelmVisorKind.Enclosed => 0.22f,
        HelmVisorKind.Visored => 0.12f,
        HelmVisorKind.Open => 0.04f,
        _ => 0f,
    };

    /// How loud a man's armour clinks per stride (0 = bare/cloth, 1 = full articulated plate).
    public static float ArmourClinkWeight(CoatKind coat) => coat switch
    {
        CoatKind.Plate => 1.0f,
        CoatKind.Scale => 0.78f,
        CoatKind.Mail => 0.68f,
        CoatKind.Padded => 0.26f,
        CoatKind.Leather => 0.22f,
        _ => 0f,
    };

    // ---------- weapon weight & inertia ----------

    /// Relative physical mass (0.7 = nimble bow/light blade, 1.0 = one-hander, 1.45 = heavy two-hander/lance)
    /// used to tune camera weight, sway lag and impact recoil across 1st and 3rd person.
    public static float WeaponWeight(string weapon) => Look.GripOf(weapon) switch
    {
        Grip.Two => 1.45f,
        Grip.Lance => 1.50f,
        Grip.Pole => 1.30f,
        Grip.Crossbow => 1.15f,
        Grip.Bow or Grip.Sling => 0.72f,
        Grip.Thrown => 0.85f,
        _ => 1.0f,
    };

    // ---------- stride & hoofbeat cadence ----------

    float lastCycle = -1f;
    bool wasMounted;
    int lastStuckArrows;
    public float LandDip { get; private set; }
    float landDipVel;

    /// A synced step or hoofbeat emitted this frame.
    public readonly record struct StepHit(bool Mounted, float Pan, float Strength, bool Hard);

    /// Detect footstep / horse hoofbeat strikes locked to `DrawCycle`, plus mount/dismount knee-dip and shield arrow hits.
    public (StepHit? Step, bool ShieldArrowHit) StepLocomotion(Unit u, float dt, out bool mountedChanged)
    {
        mountedChanged = u.Mounted != wasMounted;
        if (mountedChanged)
        {
            wasMounted = u.Mounted;
            lastCycle = u.DrawCycle;
            // Mounting or dropping from the saddle gives a crisp physical settle.
            landDipVel -= u.Mounted ? 1.4f : 2.3f;
        }

        // Spring the landing / mount knee-dip smoothly back to zero.
        dt = Math.Clamp(dt, 0.0001f, 0.05f);
        landDipVel += (-LandDip * 110f - landDipVel * 14f) * dt;
        LandDip = Math.Clamp(LandDip + landDipVel * dt, -0.22f, 0.12f);

        bool shieldArrowHit = u.StuckArrows > lastStuckArrows && u.HasShield;
        lastStuckArrows = u.StuckArrows;

        float speed = u.Mounted ? MathF.Abs(u.Speed) : u.Vel.Length();
        float cyc = u.DrawCycle;
        if (lastCycle < 0f || speed < (u.Mounted ? 0.7f : 0.65f) || !u.Active || u.Dead)
        {
            lastCycle = cyc;
            return (null, shieldArrowHit);
        }

        float prev = Mod1(lastCycle), now = Mod1(cyc);
        lastCycle = cyc;

        StepHit? hit = null;
        if (!u.Mounted)
        {
            bool run = speed > 4.2f;
            float strength = Math.Clamp(speed / 5.2f, 0.28f, 1f);
            if (Crossed(prev, now, 0.0f)) hit = new(false, -0.14f, strength, run);
            else if (Crossed(prev, now, 0.5f)) hit = new(false, 0.14f, strength, run);
        }
        else
        {
            bool gallop = speed > 7.2f, trot = speed > 3.2f;
            float strength = Math.Clamp(speed / 9.5f, 0.30f, 1f);
            if (gallop)
            {
                // Three-beat asymmetric gallop rhythm
                if (Crossed(prev, now, 0.0f)) hit = new(true, -0.10f, strength, true);
                else if (Crossed(prev, now, 0.24f)) hit = new(true, 0.10f, strength * 0.92f, true);
                else if (Crossed(prev, now, 0.54f)) hit = new(true, -0.05f, strength * 0.85f, true);
            }
            else if (trot)
            {
                if (Crossed(prev, now, 0.0f)) hit = new(true, -0.10f, strength, false);
                else if (Crossed(prev, now, 0.5f)) hit = new(true, 0.10f, strength, false);
            }
            else
            {
                // Four-beat walk
                if (Crossed(prev, now, 0.0f)) hit = new(true, -0.12f, strength * 0.65f, false);
                else if (Crossed(prev, now, 0.25f)) hit = new(true, 0.12f, strength * 0.60f, false);
                else if (Crossed(prev, now, 0.5f)) hit = new(true, -0.10f, strength * 0.65f, false);
                else if (Crossed(prev, now, 0.75f)) hit = new(true, 0.10f, strength * 0.60f, false);
            }
        }
        return (hit, shieldArrowHit);
    }

    public void TriggerDip(float impulse) => landDipVel -= impulse;

    static float Mod1(float x) { float r = x % 1f; return r < 0f ? r + 1f : r; }
    static bool Crossed(float prev, float now, float mark)
    {
        if (MathF.Abs(now - prev) > 0.45f) // wrapped across 1 -> 0
            return mark >= prev || mark < now;
        return prev <= mark && now > mark;
    }

    // ---------- breath, daze, salutes, knockdown & ground rumble ----------

    float breathPhase;
    public float Daze { get; private set; }
    public float Rumble { get; private set; }
    public float Exhaustion { get; private set; }
    public float GallopWind { get; private set; }
    /// Density of soldiers shoulder-to-shoulder around the captain (0 = open field, 1 = thick shield-wall press).
    public float PressDensity { get; private set; }
    /// Current command gesture and its 0..1 progress (expires in ~0.72 s).
    public SaluteKind Salute { get; private set; }
    public float SaluteT { get; private set; }
    float saluteAge;
    const float SaluteDur = 0.72f;
    /// Dramatic knockdown camera clock: > 0 while falling to the turf before rising to Command View (0..1.5 s).
    public float FallCamT { get; private set; }
    public bool FallingDown => FallCamT > 0f;
    public float FallRollDir { get; private set; } = 1f;
    bool wasAlive = true;

    /// Trigger a physical commanding gesture when issuing orders or rallying.
    public void TriggerSalute(SaluteKind kind) { Salute = kind; saluteAge = 0f; SaluteT = 0.01f; }

    /// Begin or continue the dramatic knockdown camera drop when the captain is struck down (1.45 s before Command View).
    /// Returns true while the knockdown sequence still owns the camera.
    public bool StepKnockdown(bool alive, bool allowFall, float dt, float rollSide)
    {
        dt = Math.Clamp(dt, 0.0001f, 0.05f);
        if (alive)
        {
            if (FallCamT > 0f) landDipVel -= 1.8f; // hauling yourself back up on Last Stand
            FallCamT = 0f;
            wasAlive = true;
            return false;
        }
        if (wasAlive && allowFall)
        {
            wasAlive = false;
            FallCamT = 0.001f;
            FallRollDir = rollSide < 0f ? -1f : 1f;
            AddDaze(0.95f);
            return true;
        }
        wasAlive = false;
        if (FallCamT <= 0f) return false;
        FallCamT += dt;
        if (FallCamT >= 1.45f) { FallCamT = 0f; return false; }
        return true;
    }

    /// Spike concussion daze (0..1) from heavy hits, guard breaks, or nearby explosions.
    public void AddDaze(float amount) => Daze = Math.Clamp(MathF.Max(Daze, amount), 0f, 1f);

    /// Step breath rhythm, exhaustion, daze decay, gallop wind rush, press density, salutes and nearby ground rumble.
    /// Returns whether an exhale mist puff or heavy breathing cue should fire this frame.
    public (bool ExhalePuff, bool HeavyBreathCue) StepVitals(Unit u, float dt, float rawRumble, bool coldAir, float rawPress = 0f)
    {
        dt = Math.Clamp(dt, 0.0001f, 0.05f);
        Daze = MathF.Max(0f, Daze - dt * 0.72f);
        Rumble += (Math.Clamp(rawRumble, 0f, 1f) - Rumble) * (1f - MathF.Exp(-9f * dt));
        PressDensity += (Math.Clamp(rawPress, 0f, 1f) - PressDensity) * (1f - MathF.Exp(-4f * dt));

        if (Salute != SaluteKind.None)
        {
            saluteAge += dt;
            if (saluteAge >= SaluteDur || u.Action != UnitAction.None || u.Charging)
            {
                Salute = SaluteKind.None;
                SaluteT = 0f;
            }
            else SaluteT = saluteAge / SaluteDur;
        }

        float wantExh = u.Active ? Math.Clamp((36f - u.Stamina) / 30f, 0f, 1f) : 0f;
        Exhaustion += (wantExh - Exhaustion) * (1f - MathF.Exp(-4f * dt));

        float wantWind = u.Active && u.Mounted ? Math.Clamp((MathF.Abs(u.Speed) - 7.4f) / 4.8f, 0f, 1f) : 0f;
        GallopWind += (wantWind - GallopWind) * (1f - MathF.Exp(-5f * dt));

        // Breath rate speeds up smoothly from 0.28 Hz calm to 0.72 Hz exhausted/critical.
        float hpLow = u.Active ? Math.Clamp((0.35f - u.Hp / MathF.Max(1f, u.Type.MaxHp)) / 0.35f, 0f, 1f) : 0f;
        float stress = MathF.Max(Exhaustion, hpLow);
        float hz = MathHelper.Lerp(0.28f, 0.72f, stress);
        float prev = breathPhase;
        breathPhase = (breathPhase + dt * hz) % 1f;
        bool exhaled = prev > breathPhase; // wrapped through 0: start of exhale
        bool puff = exhaled && u.Active && (coldAir || stress > 0.32f);
        bool cue = exhaled && u.Active && stress > 0.28f;
        return (puff, cue);
    }

    // ---------- arrow near-miss geometry ----------

    /// Test whether a flying missile segment passes close enough to the camera eye for a near-miss whiz & flinch.
    public static bool NearMiss(Vector3 prevPos, Vector3 curPos, Vector3 eye, Vector3 camRight, float radius, out float pan, out float closeness)
    {
        pan = 0f; closeness = 0f;
        var seg = curPos - prevPos;
        float len2 = seg.LengthSquared();
        Vector3 closest = len2 < 1e-6f ? curPos : prevPos + seg * Math.Clamp(Vector3.Dot(eye - prevPos, seg) / len2, 0f, 1f);
        var d = closest - eye;
        float dist = d.Length();
        if (dist >= radius || dist < 0.08f) return false;
        closeness = 1f - dist / radius;
        pan = Math.Clamp(Vector3.Dot(d / dist, camRight) * 0.9f, -0.9f, 0.9f);
        return true;
    }

    // ---------- free-look gaze spring ----------

    public float FreeYaw { get; private set; }
    public float FreePitch { get; private set; }
    public bool FreeLookActive { get; private set; }
    float freeYawVel, freePitchVel;
    const float MaxFreeYaw = 2.0f; // ~115 degrees each side
    const float MaxFreePitch = 0.85f;

    /// Update free-look offset: while held, mouse delta turns the head independently of body/horse; on release it springs back.
    public void StepFreeLook(bool held, float dYaw, float dPitch, float dt)
    {
        dt = Math.Clamp(dt, 0.0001f, 0.05f);
        FreeLookActive = held;
        if (held)
        {
            FreeYaw = Math.Clamp(FreeYaw + dYaw, -MaxFreeYaw, MaxFreeYaw);
            FreePitch = Math.Clamp(FreePitch + dPitch, -MaxFreePitch, MaxFreePitch);
            freeYawVel = freePitchVel = 0f;
            return;
        }
        // Critically damped spring back to forward gaze
        const float w = 13f;
        freeYawVel += (-w * w * FreeYaw - 2f * w * freeYawVel) * dt;
        FreeYaw += freeYawVel * dt;
        freePitchVel += (-w * w * FreePitch - 2f * w * freePitchVel) * dt;
        FreePitch += freePitchVel * dt;
        if (MathF.Abs(FreeYaw) < 0.001f && MathF.Abs(freeYawVel) < 0.005f) { FreeYaw = freeYawVel = 0f; }
        if (MathF.Abs(FreePitch) < 0.001f && MathF.Abs(freePitchVel) < 0.005f) { FreePitch = freePitchVel = 0f; }
    }

    // ---------- dynamic / minimal HUD visibility ----------

    public float TopVis { get; private set; } = 1f;
    public float VitalsVis { get; private set; } = 1f;
    public float OrdersVis { get; private set; } = 1f;
    float combatHold, orderHold;

    /// Call when the player gives an order or selects a company group so the Dynamic HUD slides in cleanly.
    public void NoteOrderActivity() => orderHold = 4.5f;

    /// Call when the player swings, blocks, shoots, or takes/deals damage.
    public void NoteCombatActivity() => combatHold = 4.5f;

    /// Step smooth 0..1 slide visibility for Top balance bar, Captain Vitals, and Arm Chips.
    public void StepHudVisibility(FightHudMode mode, Unit p, float battleTime, bool foeClose, bool infoMode, bool fieldCmd, bool wheelOpen, bool paused, bool speedChanged, bool hasSelection, float dt)
    {
        dt = Math.Clamp(dt, 0.0001f, 0.05f);
        combatHold = MathF.Max(0f, combatHold - dt);
        orderHold = MathF.Max(0f, orderHold - dt);

        if (p.Active && (p.Action != UnitAction.None || p.Charging || p.HitFlash > 0f))
            combatHold = MathF.Max(combatHold, 3.8f);

        float wantTop, wantVitals, wantOrders;
        if (mode == FightHudMode.Full || infoMode || fieldCmd)
        {
            wantTop = wantVitals = wantOrders = 1f;
        }
        else if (mode == FightHudMode.Minimal)
        {
            bool critHp = p.Active && p.Hp < p.Type.MaxHp * 0.30f;
            wantTop = paused || speedChanged ? 1f : 0f;
            wantVitals = !p.Active || critHp ? 1f : 0f;
            wantOrders = wheelOpen || orderHold > 1.5f ? 1f : 0f;
        }
        else // FightHudMode.Dynamic
        {
            bool vitalsNeeded = !p.Active
                || p.Hp < p.Type.MaxHp * 0.96f
                || p.Stamina < 86f
                || (p.Type.HasShield && p.ShieldMaxHp > 0f && (p.ShieldBroken || p.ShieldHp < p.ShieldMaxHp * 0.96f))
                || (p.Mounted && p.Horse != null && p.HorseHp < p.Horse.Hp * 0.96f)
                || foeClose
                || combatHold > 0f;
            wantVitals = vitalsNeeded ? 1f : 0f;
            wantTop = battleTime < 5f || paused || speedChanged || orderHold > 0f ? 1f : 0f;
            wantOrders = hasSelection || orderHold > 0f || wheelOpen ? 1f : 0f;
        }

        float Step(float cur, float want) => cur + (want - cur) * (1f - MathF.Exp(-(want > cur ? 11f : 3.2f) * dt));
        TopVis = Step(TopVis, wantTop);
        VitalsVis = Step(VitalsVis, wantVitals);
        OrdersVis = Step(OrdersVis, wantOrders);
    }

    public void Reset()
    {
        lastCycle = -1f;
        wasMounted = false;
        lastStuckArrows = 0;
        LandDip = landDipVel = 0f;
        breathPhase = 0f;
        Daze = Rumble = Exhaustion = GallopWind = PressDensity = 0f;
        Salute = SaluteKind.None; SaluteT = saluteAge = 0f;
        FallCamT = 0f; wasAlive = true;
        FreeYaw = FreePitch = freeYawVel = freePitchVel = 0f;
        FreeLookActive = false;
        TopVis = VitalsVis = OrdersVis = 1f;
        combatHold = orderHold = 0f;
    }
}

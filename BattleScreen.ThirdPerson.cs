using Microsoft.Xna.Framework;

namespace Ironfield;

/// The camera behind your back answering your body, as the first-person eye does (docs/pre-demo/THIRD_PERSON.md TP4), and
/// the strips that judge the third-person motion (IRONFIELD_SHOTS_FROM=thirdperson).
partial class BattleScreen
{
    Spring3 camBody;

    /// Punch the third-person camera spring on impacts, parries, guard breaks and hits taken (degrees/s: pitch, yaw, roll).
    void ThirdPersonJolt(Vector3 degPerSec)
    {
        if (IsFirstPerson || command) return;
        camBody.Rate += degPerSec;
    }

    /// Physical third-person camera response: weapon-weighted swing turn, dodge & cavalry turn bank,
    /// gallop saddle rock, sprint stride cadence, mount/landing dip, and impact jolts.
    Matrix AnswerTheBody(float dt, float command)
    {
        var p = battle.Player;
        var want = Vector3.Zero; // x pitch, y yaw, z roll, in degrees
        if (film == null && !Spectating && command < 0.5f && p.Active)
        {
            float mass = ImmersionState.WeaponWeight(p.Type.Look.Weapon);
            float wScale = MathHelper.Lerp(0.85f, 1.35f, Math.Clamp((mass - 0.7f) / 0.8f, 0f, 1f));
            float side = p.Swing switch { AttackDir.Right => 1, AttackDir.Left => -1, _ => 0 };
            float drive = p.Action switch { UnitAction.Windup => -0.55f * Motion.WoundUp(p), UnitAction.Active => Motion.Strike(p), _ => 0 };
            want = new Vector3(p.Swing == AttackDir.Overhead ? drive * 1.45f * wScale : 0, side * drive * 1.55f * wScale, side * drive * 1.05f * wScale);
            if (p.DodgeTimer > 0) want.Z += Vector2.Dot(p.DodgeDir, RightOf(Forward(yaw))) * 2.9f;
            if (p.Motion is { } m) want += new Vector3(m.Lean.X * 0.085f, 0, m.Lean.Z * 0.11f);

            // Stride & gallop physical weight (respects HeadBob setting so motion-sensitive players can soften or disable it).
            float bob = Settings.Current.HeadBob;
            if (bob > 0.01f)
            {
                float cyc = p.DrawCycle * MathF.Tau;
                if (p.Mounted)
                {
                    float gallop = Math.Clamp((MathF.Abs(p.Speed) - 3.5f) / 7.5f, 0f, 1f);
                    want.X += MathF.Sin(cyc - 0.5f) * 0.72f * gallop * gallop * bob + p.CouchBlend * 0.65f * gallop;
                    want.Z += MathF.Sin(cyc) * 0.42f * gallop * bob + Math.Clamp(battle.Input.Steer, -1f, 1f) * gallop * 2.5f * bob;
                }
                else
                {
                    float run = Math.Clamp((p.Vel.Length() - 3.2f) / 2.6f, 0f, 1f);
                    want.X += -MathF.Cos(cyc * 2f) * 0.34f * run * bob;
                    want.Z += MathF.Sin(cyc) * 0.45f * run * bob;
                }
            }
            want.X += immersion.LandDip * 9.5f;
        }
        // Sprung toward what is asked: it lags, runs a little past and settles.
        for (float left = dt; left > 1e-6f; left -= 1 / 120f)
        {
            float h = MathF.Min(left, 1 / 120f);
            camBody.Rate += ((want - camBody.At) * 145f - camBody.Rate * 14.5f) * h;
            camBody.At += camBody.Rate * h;
        }
        camBody.At = new Vector3(Math.Clamp(camBody.At.X, -8f, 8f), Math.Clamp(camBody.At.Y, -8f, 8f), Math.Clamp(camBody.At.Z, -10f, 10f));
        var a = camBody.At * (Settings.Current.CameraShake * (MathF.PI / 180f));
        return Matrix.CreateRotationY(a.Y) * Matrix.CreateRotationX(a.X) * Matrix.CreateRotationZ(a.Z);
    }

    // ---------- shots ----------

    List<(string Name, int Frames, Action<float> Stage)>? tpShots;
    int tpShot, tpFrame;
    bool tpDrawn = true;

    /// Each scenario played at 60 Hz from rest, six frames of it saved; `s` is seconds into it.
    List<(string, int, Action<float>)> ThirdPersonShots(Battle b)
    {
        var p = b.Player;
        var own = p.Type;
        var foe = b.AddSquad(1, Troops.Get("brevon_fyrd"), 1, new(0, -8.3f), 1, -Vector2.UnitY);
        var list = new List<(string, int, Action<float>)>();
        var men = b.Units.Where(u => u.Squad == foe).ToList();
        var others = b.Units.Where(u => u.Team == 1 && u.Squad != foe).Select(u => (u, u.Pos)).ToList();
        // The foe is a post: he stands where he is put and never strikes, so each strip shows only what it stages.
        void Hold()
        {
            foreach (var (u, at) in others) { u.Pos = at; u.Vel = Vector2.Zero; u.Action = UnitAction.None; u.Cooldown = 9; u.Ammo = 0; }
            foreach (var u in men) { u.Pos = new(0.2f, -8.3f); u.Vel = Vector2.Zero; u.Action = UnitAction.None; u.Cooldown = 9; u.Hp = u.Type.MaxHp; }
        }
        void Reset(bool mounted)
        {
            p.Type = own; p.Action = UnitAction.None; p.Charging = p.Bounced = p.GuardBroken = false; p.Charge = p.HitFlash = p.HitStop = p.DodgeTimer = 0;
            p.Hp = p.Type.MaxHp; p.Stamina = 100;
            p.Horse = mounted ? Troops.Mount("warhorse") : null; p.HorseHp = p.Horse?.Hp ?? 0; p.Speed = 0;
            p.Pos = new(0, -10); p.Vel = Vector2.Zero;
            p.Facing = p.Heading = p.ViewFacing = p.ViewHeading = yaw = MathHelper.PiOver2; pitch = 0.18f; fieldDist = 3.2f;
            firstPerson = false;
        }
        void Add(string name, int frames, Action<float> act, bool mounted = false) => list.Add((name, frames, s => { Hold(); if (s < 0) Reset(mounted); else { p.Hp = p.Type.MaxHp; act(s); } }));
        void Blow(AttackDir d, float s)
        {
            p.Swing = d;
            if (s < 0.4f) { p.Action = UnitAction.Windup; p.WindupDuration = 0.4f; p.ActionTimer = 0.4f - s; }
            else if (s < 0.6f) { p.Action = UnitAction.Active; p.ActiveDuration = 0.2f; p.SwingProgress = (s - 0.4f) / 0.2f; p.ActionTimer = 0.6f - s; }
            else if (s < 1.0f) { p.Action = UnitAction.Recover; p.ActionTimer = 1.0f - s; p.SwingProgress = 1; }
            else p.Action = UnitAction.None;
        }
        foreach (var d in Enum.GetValues<AttackDir>()) Add($"tp-swing-{d}".ToLowerInvariant(), 66, s => Blow(d, s));
        Add("tp-block", 48, s => { p.Action = UnitAction.Block; p.GuardDir = AttackDir.Overhead; p.HitStop = s is > 0.3f and < 0.35f ? 0.05f : 0; });
        Add("tp-parried", 60, s => { Blow(AttackDir.Right, s); if (s > 0.48f && p.Action != UnitAction.None) { p.Bounced = true; p.Action = UnitAction.Recover; p.ActionTimer = MathF.Max(0, 1.0f - s); p.SwingProgress = 0.45f; } });
        Add("tp-hurt", 48, s => { p.HitFrom = p.Pos + new Vector2(-2, 1); p.HitFlash = s > 0.2f ? MathF.Max(0, 0.15f - (s - 0.2f)) : 0; if (s > 0.2f) p.Hp = p.Type.MaxHp * 0.7f; });
        Add("tp-idle", 720, _ => { });
        Add("tp-tired", 150, _ => p.Stamina = 5);
        Add("tp-start-stop", 90, s => { p.Vel = s is > 0.15f and < 0.9f ? p.Dir * 4.5f : Vector2.Zero; p.Pos += p.Vel / 60; });
        Add("tp-walk", 60, _ => { p.Vel = p.Dir * 1.6f; p.Pos += p.Vel / 60; });
        Add("tp-strafe", 60, _ => { p.Vel = new Vector2(-p.Dir.Y, p.Dir.X) * 2.2f; p.Pos += p.Vel / 60; });
        Add("tp-dodge", 48, s => { var side = new Vector2(-p.Dir.Y, p.Dir.X); p.DodgeDir = side; p.DodgeTimer = s is > 0.1f and < 0.35f ? 0.35f - s : 0; p.Vel = p.DodgeTimer > 0 ? side * 6 : Vector2.Zero; p.Pos += p.Vel / 60; });
        Add("tp-mounted-cut", 66, s => { p.Speed = 6; Blow(AttackDir.Right, s); }, mounted: true);
        return list;
    }

    /// One drawn frame of the strips; false once all are saved.
    bool StepThirdPersonShots()
    {
        if (pendingShot != null) return true;
        if (tpShot >= tpShots!.Count) return false;
        var (name, frames, stage) = tpShots[tpShot];
        const int Settle = 40, Saved = 6;
        if (tpFrame == 0) stage(-1);
        float s = (tpFrame - Settle) / 60f;
        if (s >= 0) stage(s);
        int k = tpFrame - Settle, every = frames / Saved;
        if (k > 0 && k % every == 0) pendingShot = $"{name}-{k / every}";
        if (++tpFrame > Settle + every * Saved) { tpShot++; tpFrame = 0; }
        return true;
    }
}

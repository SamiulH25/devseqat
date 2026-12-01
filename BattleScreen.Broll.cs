using Microsoft.Xna.Framework;

namespace Ironfield;

/// Frame-locked cinematic B-roll recorder for trailers and website hero videos.
/// Activated by IRONFIELD_BROLL=<preset>[:seconds[:fps[:seed]]] and IRONFIELD_BROLL_DIR=/dir.
/// Advances the simulation at an exact 1/fps per rendered frame so software GL produces silky-smooth flowing 30/60fps footage.
partial class BattleScreen
{
    static readonly string? BrollSpec = Environment.GetEnvironmentVariable("IRONFIELD_BROLL") is { Length: > 0 } bs ? bs : null;
    static readonly string? BrollDir = Environment.GetEnvironmentVariable("IRONFIELD_BROLL_DIR") is { Length: > 0 } bd ? bd : null;
    internal static bool BrollActive => BrollSpec != null && BrollDir != null;

    string brollPreset = "clash-orbit";
    float brollSeconds = 5f;
    int brollFps = 30;
    int brollSeed = 7;
    int brollFrame, brollTotalFrames;
    bool brollRecording, brollInited, brollCamLocked;
    Vector2 brollAnchor;
    float brollBaseYaw;

    /// Set true on frames that ScreenHost should append to frames.rgba.
    public bool PendingBrollFrame { get; set; }
    public string? BrollOutputDir => BrollDir;
    public int BrollFps => brollFps;

    void InitBroll()
    {
        if (brollInited || !BrollActive) return;
        brollInited = true;
        var parts = BrollSpec!.Split(':');
        if (parts.Length >= 1 && parts[0].Length > 0) brollPreset = parts[0].ToLowerInvariant();
        if (parts.Length >= 2 && float.TryParse(parts[1], System.Globalization.CultureInfo.InvariantCulture, out var sec)) brollSeconds = Math.Clamp(sec, 0.5f, 60f);
        if (parts.Length >= 3 && int.TryParse(parts[2], out var fps)) brollFps = Math.Clamp(fps, 15, 60);
        if (parts.Length >= 4 && int.TryParse(parts[3], out var sd)) brollSeed = sd;
        brollTotalFrames = Math.Max(1, (int)MathF.Round(brollSeconds * brollFps));
        brollFrame = 0;
        brollRecording = false;
        brollCamLocked = false;
        contactAt = -1;
    }

    /// Fixed delta time override while B-roll recording is active (null = normal wall time).
    float? BrollFixedDt()
    {
        if (!BrollActive) return null;
        InitBroll();
        return brollRecording ? 1f / brollFps : 1f / 30f;
    }

    void BrollScript()
    {
        InitBroll();
        deploying = false;
        paused = false;
        hudHidden = true;
        intro = -1;

        if (!brollRecording)
        {
            // Fast-forward the simulation headless until the preset's action trigger moment.
            for (int step = 0; step < 60 * 50 && battle.Winner < 0; step++)
            {
                if (contactAt < 0 && battle.Units.Count(u => !u.Dead && u.EnemyDist < 2.5f) >= 24) contactAt = battle.Time;
                bool ready = brollPreset switch
                {
                    "march-dolly" => battle.Time >= 2.5f,
                    "hero-loop" => battle.Time >= 3.0f,
                    "charge-pan" or "fixed-charge" => battle.Time >= 8.0f,
                    "fixed-volley" => battle.Time >= 11.5f,
                    "fixed-line" => contactAt >= 0 && battle.Time >= contactAt + 0.3f,
                    "captain-follow" => contactAt >= 0 && battle.Time >= contactAt + 0.8f,
                    "overlook-crane" or "fixed-wide" => contactAt >= 0 && battle.Time >= contactAt + 1.5f,
                    _ => contactAt >= 0 && battle.Time >= contactAt + 2.5f, // clash-orbit, fixed-clash
                };
                if (ready) break;
                battle.Update(1f / 60f);
                battle.Sounds.Clear();
                battle.Flashes.Clear();
            }
            // Warm up 0.5s of particles/marks/debris so frame 0 is already alive with combat dust & sparks.
            for (int step = 0; step < 30 && battle.Winner < 0; step++)
            {
                battle.Update(1f / 60f);
                Effects(1f / 60f);
                LeaveMarks();
                battle.Sounds.Clear();
                battle.Flashes.Clear();
            }
            brollRecording = true;
            brollFrame = 0;
            brollCamLocked = false;
            CaptureBrollAnchor();
        }

        // Wait for ScreenHost.Draw -> CaptureBrollFrame to consume the previous frame before advancing.
        if (PendingBrollFrame) return;
        if (brollFrame >= brollTotalFrames)
        {
            Exit();
            return;
        }

        float t = brollTotalFrames <= 1 ? 0f : brollFrame / (float)(brollTotalFrames - 1);
        ApplyBrollCamera(t);
        PendingBrollFrame = true;
        brollFrame++;
    }

    void CaptureBrollAnchor()
    {
        var a = battle.Centroid(0);
        var b = battle.Centroid(1);
        var d = b - a;
        brollBaseYaw = MathF.Atan2(d.Y, d.X);
        var fighting = battle.Units.Where(u => !u.Dead && !u.Fled && u.EnemyDist < 3.0f).ToList();
        if (fighting.Count >= 6)
        {
            var core = fighting.OrderByDescending(u => fighting.Count(o => Vector2.DistanceSquared(o.Pos, u.Pos) < 64)).First();
            var near = fighting.Where(o => Vector2.DistanceSquared(o.Pos, core.Pos) < 100).ToList();
            brollAnchor = near.Aggregate(Vector2.Zero, (s, u) => s + u.Pos) / near.Count;
        }
        else
        {
            brollAnchor = (a + b) * 0.5f;
        }
    }

    void ApplyBrollCamera(float t)
    {
        float smooth = t * t * (3f - 2f * t);
        var a = battle.Centroid(0);
        var b = battle.Centroid(1);
        var d = b - a;
        var right = d.LengthSquared() > 1e-4f ? Vector2.Normalize(new Vector2(-d.Y, d.X)) : Vector2.UnitX;

        switch (brollPreset)
        {
            // ---------- FIXED-ANGLE TRIPOD SHOTS (zero camera motion; pure flowing combat through the frame) ----------
            case "fixed-clash":
            {
                if (!brollCamLocked)
                {
                    brollCamLocked = true;
                    Aim(brollAnchor, brollBaseYaw + 0.55f, 0.09f, 24f, 24f);
                }
                break;
            }
            case "fixed-line":
            {
                if (!brollCamLocked)
                {
                    brollCamLocked = true;
                    Aim(brollAnchor, brollBaseYaw + MathHelper.PiOver2 * 0.92f, 0.08f, 32f, 26f);
                }
                break;
            }
            case "fixed-charge":
            {
                if (!brollCamLocked)
                {
                    brollCamLocked = true;
                    var cav = battle.SquadsOf(0).Concat(battle.SquadsOf(1)).Where(s => s.Cavalry && s.Alive > 0).OrderByDescending(s => s.Alive).FirstOrDefault();
                    if (cav != null)
                    {
                        var men = battle.Units.Where(u => u.Squad == cav && !u.Dead).ToList();
                        var v = men.Aggregate(Vector2.Zero, (acc, u) => acc + u.Vel);
                        float head = v.LengthSquared() > 0.01f ? MathF.Atan2(v.Y, v.X) : brollBaseYaw;
                        var ahead = cav.Centroid() + new Vector2(MathF.Cos(head), MathF.Sin(head)) * 12f;
                        Aim(ahead, head + 2.45f, 0.07f, 28f, 26f);
                    }
                    else Aim(Vector2.Lerp(a, b, 0.5f), brollBaseYaw + 1.2f, 0.09f, 34f, 28f);
                }
                break;
            }
            case "fixed-volley":
            {
                if (!brollCamLocked)
                {
                    brollCamLocked = true;
                    var archers = battle.SquadsOf(0).Where(s => s.Alive > 0 && s.Units[0].Type.Ammo > 0).OrderByDescending(s => s.Alive).FirstOrDefault();
                    var pos = archers != null ? archers.Centroid() : a;
                    Aim(pos + new Vector2(MathF.Cos(brollBaseYaw), MathF.Sin(brollBaseYaw)) * 6f, brollBaseYaw + 0.35f, 0.11f, 26f, 32f);
                }
                break;
            }
            case "fixed-wide":
            {
                if (!brollCamLocked)
                {
                    brollCamLocked = true;
                    Aim(brollAnchor, brollBaseYaw + 0.85f, 0.34f, 78f, 36f);
                }
                break;
            }

            // ---------- MOVING CINEMATIC SHOTS ----------
            case "march-dolly":
            {
                SetCommand(true); blend = 1;
                var linePos = Vector2.Lerp(a, b, 0.28f) + right * MathHelper.Lerp(-22f, 22f, smooth);
                camFocus = linePos;
                camYaw = brollBaseYaw + MathHelper.Lerp(-0.22f, 0.22f, smooth);
                camPitch = MathHelper.Lerp(0.08f, 0.13f, smooth);
                zoom = MathHelper.Lerp(32f, 26f, smooth);
                pressFov = 30f;
                break;
            }
            case "charge-pan":
            {
                SetCommand(true); blend = 1;
                var cav = battle.SquadsOf(0).Concat(battle.SquadsOf(1)).Where(s => s.Cavalry && s.Alive > 0).OrderByDescending(s => s.Alive).FirstOrDefault();
                var target = cav != null ? cav.Centroid() : Vector2.Lerp(a, b, 0.5f);
                camFocus = Vector2.Lerp(camFocus == Vector2.Zero ? target : camFocus, target, 0.16f);
                camYaw = brollBaseYaw + MathHelper.Lerp(1.65f, 0.85f, smooth);
                camPitch = 0.08f;
                zoom = MathHelper.Lerp(38f, 24f, smooth);
                pressFov = 28f;
                break;
            }
            case "captain-follow":
            {
                var me = battle.Player;
                if (me.Active)
                {
                    SetCommand(false); blend = 0; pressFov = null;
                    var foe = battle.Units.Where(u => u.Active && u.Team != me.Team).OrderBy(u => Vector2.DistanceSquared(u.Pos, me.Pos)).FirstOrDefault();
                    float wantYaw = foe != null ? MathF.Atan2(foe.Pos.Y - me.Pos.Y, foe.Pos.X - me.Pos.X) : brollBaseYaw;
                    yaw = MathHelper.Lerp(yaw, wantYaw + MathF.Sin(t * MathF.Tau) * 0.10f, 0.08f);
                    pitch = 0.14f;
                }
                else
                {
                    SetCommand(true); blend = 1;
                    camFocus = brollAnchor;
                    camYaw = brollBaseYaw + MathHelper.Lerp(0.3f, 1.3f, smooth);
                    camPitch = 0.14f; zoom = 26f; pressFov = 30f;
                }
                break;
            }
            case "overlook-crane":
            {
                SetCommand(true); blend = 1;
                camFocus = Vector2.Lerp((a + b) * 0.5f, brollAnchor, smooth);
                camYaw = brollBaseYaw + MathHelper.Lerp(0.55f, 1.25f, smooth);
                camPitch = MathHelper.Lerp(0.55f, 0.13f, smooth);
                zoom = MathHelper.Lerp(115f, 34f, smooth);
                pressFov = MathHelper.Lerp(42f, 28f, smooth);
                break;
            }
            case "hero-loop":
            {
                SetCommand(true); blend = 1;
                float sway = MathF.Sin(t * MathF.Tau);
                camFocus = Vector2.Lerp(a, b, 0.45f) + right * (sway * 7f);
                camYaw = brollBaseYaw + 0.72f + sway * 0.18f;
                camPitch = 0.16f + MathF.Cos(t * MathF.Tau) * 0.02f;
                zoom = 46f + MathF.Sin(t * MathF.Tau) * 3f;
                pressFov = 32f;
                break;
            }
            default: // "clash-orbit"
            {
                SetCommand(true); blend = 1;
                var fighting = battle.Units.Where(u => !u.Dead && !u.Fled && u.EnemyDist < 3.0f).ToList();
                if (fighting.Count >= 6)
                {
                    var avg = fighting.Aggregate(Vector2.Zero, (s, u) => s + u.Pos) / fighting.Count;
                    brollAnchor = Vector2.Lerp(brollAnchor, avg, 0.05f);
                }
                camFocus = brollAnchor;
                camYaw = brollBaseYaw + MathHelper.Lerp(0.4f, 1.35f, smooth);
                camPitch = MathHelper.Lerp(0.10f, 0.17f, smooth);
                zoom = MathHelper.Lerp(30f, 22f, smooth);
                pressFov = MathHelper.Lerp(26f, 22f, smooth);
                break;
            }
        }
    }
}

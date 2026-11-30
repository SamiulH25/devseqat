using Microsoft.Xna.Framework;

namespace Ironfield;

/// Frame-locked cinematic B-roll recorder for trailers and website hero videos.
/// Activated by IRONFIELD_BROLL=<preset>[:seconds[:fps[:seed]]] and IRONFIELD_BROLL_DIR=/dir.
/// Advances the simulation at an exact 1/fps per rendered frame so software GL produces silky-smooth 30/60fps footage.
partial class BattleScreen
{
    static readonly string? BrollSpec = Environment.GetEnvironmentVariable("IRONFIELD_BROLL") is { Length: > 0 } bs ? bs : null;
    static readonly string? BrollDir = Environment.GetEnvironmentVariable("IRONFIELD_BROLL_DIR") is { Length: > 0 } bd ? bd : null;
    internal static bool BrollActive => BrollSpec != null && BrollDir != null;

    string brollPreset = "clash-orbit";
    float brollSeconds = 6f;
    int brollFps = 30;
    int brollSeed = 7;
    int brollFrame, brollTotalFrames;
    bool brollRecording, brollInited;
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
        if (parts.Length >= 2 && float.TryParse(parts[1], System.Globalization.CultureInfo.InvariantCulture, out var sec)) brollSeconds = Math.Clamp(sec, 1f, 60f);
        if (parts.Length >= 3 && int.TryParse(parts[2], out var fps)) brollFps = Math.Clamp(fps, 15, 60);
        if (parts.Length >= 4 && int.TryParse(parts[3], out var sd)) brollSeed = sd;
        brollTotalFrames = Math.Max(1, (int)MathF.Round(brollSeconds * brollFps));
        brollFrame = 0;
        brollRecording = false;
        contactAt = -1;
    }

    /// Fixed delta time override while B-roll recording is active (null = normal wall time).
    float? BrollFixedDt()
    {
        if (!BrollActive) return null;
        InitBroll();
        return brollRecording ? 1f / brollFps : 1f / 30f; // fast-forward pre-roll at 30 Hz sim steps per frame
    }

    void BrollScript()
    {
        InitBroll();
        hudHidden = true;
        paused = false;

        if (!brollRecording)
        {
            // Fast-forward the simulation headless until the preset's trigger moment (avoids rendering hundreds of pre-roll frames).
            for (int step = 0; step < 60 * 50 && battle.Winner < 0; step++)
            {
                if (contactAt < 0 && battle.Units.Count(u => !u.Dead && u.EnemyDist < 2.5f) >= 24) contactAt = battle.Time;
                bool ready = brollPreset switch
                {
                    "march-dolly" => battle.Time >= 2.0f,
                    "charge-pan" => battle.Time >= 7.5f,
                    "hero-loop" => battle.Time >= 1.5f,
                    "captain-follow" => contactAt >= 0 && battle.Time >= contactAt + 0.5f,
                    "overlook-crane" => contactAt >= 0 && battle.Time >= contactAt + 1.5f,
                    _ => contactAt >= 0 && battle.Time >= contactAt + 2.5f, // clash-orbit & default
                };
                if (ready) break;
                battle.Update(1f / 60f);
                battle.Sounds.Clear();
                battle.Flashes.Clear();
            }
            brollRecording = true;
            brollFrame = 0;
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
            case "march-dolly":
            {
                SetCommand(true); blend = 1;
                var linePos = Vector2.Lerp(a, b, 0.25f) + right * MathHelper.Lerp(-26f, 26f, smooth);
                camFocus = linePos;
                camYaw = brollBaseYaw + MathHelper.Lerp(-0.28f, 0.28f, smooth);
                camPitch = MathHelper.Lerp(0.08f, 0.14f, smooth);
                zoom = MathHelper.Lerp(34f, 28f, smooth);
                pressFov = 32f;
                break;
            }
            case "charge-pan":
            {
                SetCommand(true); blend = 1;
                var cav = battle.SquadsOf(0).Concat(battle.SquadsOf(1)).Where(s => s.Cavalry && s.Alive > 0).OrderByDescending(s => s.Alive).FirstOrDefault();
                var target = cav != null ? cav.Centroid() : Vector2.Lerp(a, b, 0.5f);
                camFocus = Vector2.Lerp(camFocus == Vector2.Zero ? target : camFocus, target, 0.14f);
                camYaw = brollBaseYaw + MathHelper.Lerp(1.65f, 0.85f, smooth);
                camPitch = 0.08f;
                zoom = MathHelper.Lerp(42f, 26f, smooth);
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
                    yaw = MathHelper.Lerp(yaw, wantYaw + MathF.Sin(t * MathF.Tau) * 0.12f, 0.08f);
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
                camYaw = brollBaseYaw + MathHelper.Lerp(0.55f, 1.35f, smooth);
                camPitch = MathHelper.Lerp(0.58f, 0.14f, smooth);
                zoom = MathHelper.Lerp(125f, 38f, smooth);
                pressFov = MathHelper.Lerp(44f, 30f, smooth);
                break;
            }
            case "hero-loop":
            {
                SetCommand(true); blend = 1;
                // Gentle pendulum orbit suited for muted looping website hero backgrounds.
                float sway = MathF.Sin(t * MathF.Tau);
                camFocus = Vector2.Lerp(a, b, 0.42f) + right * (sway * 8f);
                camYaw = brollBaseYaw + 0.75f + sway * 0.22f;
                camPitch = 0.18f + MathF.Cos(t * MathF.Tau) * 0.03f;
                zoom = 52f + MathF.Sin(t * MathF.Tau) * 4f;
                pressFov = 34f;
                break;
            }
            default: // "clash-orbit"
            {
                SetCommand(true); blend = 1;
                var fighting = battle.Units.Where(u => !u.Dead && !u.Fled && u.EnemyDist < 3.0f).ToList();
                if (fighting.Count >= 6)
                {
                    var avg = fighting.Aggregate(Vector2.Zero, (s, u) => s + u.Pos) / fighting.Count;
                    brollAnchor = Vector2.Lerp(brollAnchor, avg, 0.04f);
                }
                camFocus = brollAnchor;
                camYaw = brollBaseYaw + MathHelper.Lerp(0.35f, 1.65f, smooth);
                camPitch = MathHelper.Lerp(0.11f, 0.19f, smooth);
                zoom = MathHelper.Lerp(34f, 24f, smooth);
                pressFov = MathHelper.Lerp(26f, 22f, smooth);
                break;
            }
        }
    }
}

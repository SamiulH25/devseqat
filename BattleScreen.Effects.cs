using Microsoft.Xna.Framework;

namespace Ironfield;

/// BattleScreen: blows that land (docs/archive/VISUALS.md V3): the camera's kick, the hit pause, marks left on the ground, falling
/// banners. All of it is drawing only: nothing here touches the battle.
partial class BattleScreen
{
    // ---------- camera kick and hit pause ----------

    public const float CorpseKeepSec = 75f;
    float trauma, hitPause, fovKick, killFlash, streakTimer, killBannerAt = -10, lastHitAt = -1, lastPlayerHp = -1;
    int lastPlayerKills, killStreak;
    string killBannerText = "";
    Vector3 camKick, camKickVel;

    /// Directional camera kick (CR1): spring-damped impulse aligned to swing/impact vectors.
    void KickDir(Vector3 dir, float strength)
    {
        if (dir.LengthSquared() < 1e-6f) return;
        camKickVel += Vector3.Normalize(dir) * (strength * Settings.Current.CameraShake);
    }

    Vector3 UpdateCamKick()
    {
        float dt = MathF.Min(frameDt, 0.05f);
        // Critically damped spring back to zero (omega = 22 rad/s).
        const float w = 22f;
        var accel = -w * w * camKick - 2f * w * camKickVel;
        camKickVel += accel * dt;
        camKick += camKickVel * dt;
        if (camKick.LengthSquared() < 1e-6f && camKickVel.LengthSquared() < 1e-6f) { camKick = camKickVel = Vector3.Zero; }
        return camKick * (1 - MathHelper.SmoothStep(0, 1, blend));
    }

    /// Read what just happened near you: your blow landing, a blow on you, a charge striking close by.
    void Feel()
    {
        var p = battle.Player;
        if (battle.PlayerHit.At != lastHitAt)
        {
            lastHitAt = battle.PlayerHit.At;
            immersion.NoteCombatActivity();
            var text = battle.PlayerHit.Text;
            FirstPersonFelt(text);
            var f = new Vector3(MathF.Cos(p.Facing), 0, MathF.Sin(p.Facing));
            var r = new Vector3(-f.Z, 0, f.X);
            var swingKick = p.Swing switch
            {
                AttackDir.Left => r,
                AttackDir.Right => -r,
                AttackDir.Overhead => new Vector3(0, -1, 0),
                _ => f,
            };
            if (text.Contains("GUARD BREAK") || text.Contains("GUARD BROKEN"))
            {
                Kick(0.16f); KickDir(-f, 1.0f);
                ThirdPersonJolt(new Vector3(-34f, 0f, 44f));
                immersion.AddDaze(0.55f);
                host.Audio?.Play(Cue.EarRing, 0.42f, priority: true);
                AddSparkFlash(p.Pos + p.Dir * 0.9f, 1.3f, 0.38f, new Color(255, 220, 120));
            }
            else if (text.StartsWith("PARRY") || text.StartsWith("CHAMBER") || text.StartsWith("BLADE CLASH"))
            {
                Kick(0.10f); KickDir(-f, 0.8f);
                ThirdPersonJolt(new Vector3(-18f, 12f, 20f));
                AddSparkFlash(p.Pos + p.Dir * 0.85f, 1.35f, 0.34f, new Color(255, 245, 195));
            }
            else if (text.StartsWith("BLOCK"))
            {
                Kick(0.08f); KickDir(-f, 0.55f);
                ThirdPersonJolt(new Vector3(-14f, -10f, 14f));
            }
            else if (text.Contains("DMG"))
            {
                bool hasBlow = battle.Blows.Count > 0 && battle.Blows[^1] is { OnPlayer: false };
                var hitBlow = hasBlow ? battle.Blows[^1] : default;
                bool fatal = hasBlow && hitBlow.Fatal;
                bool bled = !hasBlow || hitBlow.Target.Bled;
                if (bled && (p.Type.Ammo <= 0 || !p.Charging)) p.Motion?.Bite(p.Swing, fatal); // the blade checks in the flesh
                bool heavy = hasBlow && (fatal || hitBlow.Amount >= hitBlow.Target.Type.MaxHp * 0.4f || p.Swing == AttackDir.Overhead || text.Contains("LANCE"));
                bool boss = fatal && (hitBlow.Target.IsLeader || hitBlow.Target.Hero || hitBlow.Target.Type.Huge || hitBlow.Target.Type.Has("boss"));
                if (fatal)
                {
                    bool decap = (hitBlow.Target.DiedSever & Sever.Head) != 0;
                    if (Settings.Current.HitPause && quality != Quality.Low)
                        hitPause = MathF.Max(hitPause, boss ? 0.11f : decap ? 0.095f : heavy ? 0.075f : 0.045f);
                    Kick(boss ? 0.42f : heavy ? 0.28f : 0.20f);
                    KickDir(swingKick, boss ? 1.85f : heavy ? 1.4f : 1.05f);
                    fovKick = MathF.Max(fovKick, boss ? 3.8f : heavy ? 2.6f : 1.7f);
                    killFlash = MathF.Max(killFlash, boss ? 1.0f : 0.65f);
                    // Directional blood spray cone aligned to the killing swing + armor sparks.
                    var sprayDir = p.Swing switch
                    {
                        AttackDir.Left => r * 0.85f + f * 0.45f,
                        AttackDir.Right => -r * 0.85f + f * 0.45f,
                        AttackDir.Overhead => f * 0.55f - Vector3.UnitY * 0.45f,
                        _ => f,
                    };
                    if (bled) SprayCone(hitBlow.Target.Pos, decap ? 1.48f : 1.18f, sprayDir, boss || decap ? 22 : heavy ? 13 : 9, new Color(168, 20, 18), boss || decap ? 5.2f : heavy ? 4.4f : 3.5f, 0.72f, 0.55f, 0.24f);
                    if (!bled && hitBlow.Target.Type.Coat >= CoatKind.Mail)
                        AddSparkFlash(hitBlow.Target.Pos, 1.25f, boss ? 0.65f : 0.45f, new Color(255, 232, 165));
                    SpawnKillDebris(hitBlow.Target, p.Pos, heavy || boss, isPlayerKill: true);
                    AudioEngine.Current?.Play(boss ? Cue.KillBoss : Cue.KillCleave, boss ? 0.95f : 0.78f);
                    NotePlayerKill(hitBlow.Target, boss);
                }
                else
                {
                    Kick(heavy ? 0.14f : 0.08f); KickDir(swingKick, heavy ? 0.9f : 0.55f);
                    if (hasBlow)
                        Spray(hitBlow.Target.Pos, 1.15f, heavy ? 5 : 3, new Color(170, 26, 22), heavy ? 3.4f : 2.2f, 0.42f, 0.22f, true, 0.25f);
                }
            }
            else if (text.EndsWith("BASH!") || text == "KICK!")
            {
                Kick(0.08f); KickDir(-f, 0.6f);
            }
        }
        if (lastPlayerHp >= 0 && p.Hp < lastPlayerHp - 0.5f)
        {
            float lost = lastPlayerHp - p.Hp;
            float hard = Math.Clamp(lost / MathF.Max(1f, p.Type.MaxHp * 0.22f), 0.35f, 1f);
            immersion.NoteCombatActivity();
            FirstPersonHurt(lost);
            Kick(0.22f);
            var from = p.Pos - p.HitFrom;
            if (from.LengthSquared() > 1e-4f)
            {
                KickDir(new Vector3(from.X, 0.2f, from.Y), 1.1f);
                float side = Vector2.Dot(Vector2.Normalize(from), RightOf(Forward(yaw)));
                ThirdPersonJolt(new Vector3(-34f * hard, side * 36f * hard, side * 48f * hard));
            }
            if (hard >= 0.65f || p.Hp < p.Type.MaxHp * 0.22f)
            {
                immersion.AddDaze(Math.Clamp(hard * 0.85f, 0.35f, 0.9f));
                host.Audio?.Play(Cue.EarRing, Math.Clamp(hard * 0.55f, 0.25f, 0.62f), priority: true);
            }
        }
        lastPlayerHp = p.Hp;

        // Catch ranged / trample / other player kills not routed through melee DMG text.
        if (battle.PlayerKills > lastPlayerKills)
        {
            if (killFlash <= 0.1f)
            {
                if (Settings.Current.HitPause && quality != Quality.Low) hitPause = MathF.Max(hitPause, 0.045f);
                Kick(0.18f);
                fovKick = MathF.Max(fovKick, 1.5f);
                killFlash = MathF.Max(killFlash, 0.55f);
                AudioEngine.Current?.Play(Cue.KillCleave, 0.72f);
                NotePlayerKill(null, false);
            }
            lastPlayerKills = battle.PlayerKills;
        }

        // Spawn ragdolls, gear & blood for the newly fallen. The window is wide so no frame rate misses one; each is done once.
        float now = battle.Time;
        if (now > 0.1f)
        {
            for (int i = 0; i < battle.Units.Count; i++)
            {
                var u = battle.Units[i];
                if (!u.Dead || u.DiedAt <= 0f) continue;
                float age = now - u.DiedAt;
                if (age >= 0f && age < 0.5f)
                    SpawnKillDebris(u, u.DiedFrom, u.DiedFall is Ironfield.Fall.Flung or Ironfield.Fall.Saddle, isPlayerKill: false);
            }
        }
    }

    void NotePlayerKill(Unit? victim, bool boss)
    {
        streakTimer = 6.5f;
        killStreak++;
        if (victim != null)
        {
            if (victim.IsLeader) { killBannerText = victim.Type.Wild ? $"{victim.Type.Name.ToUpperInvariant()} SLAIN!" : "ENEMY CAPTAIN SLAIN!"; killBannerAt = realTime; return; }
            if (victim.Hero) { killBannerText = "CHAMPION FELLED!"; killBannerAt = realTime; return; }
            if (victim.Type.Huge || victim.Type.Has("boss")) { killBannerText = $"{victim.Type.Name.ToUpperInvariant()} SLAIN!"; killBannerAt = realTime; return; }
            if ((victim.DiedSever & Sever.Head) != 0) { killBannerText = "BEHEADED!"; killBannerAt = realTime; return; }
        }
        if (killStreak == 3) { killBannerText = "3 SLAIN!"; killBannerAt = realTime; }
        else if (killStreak == 5) { killBannerText = "5 SLAIN — THE LINE ROARS!"; killBannerAt = realTime; }
        else if (killStreak == 8) { killBannerText = "8 SLAIN — UNSTOPPABLE!"; killBannerAt = realTime; }
        else if (killStreak >= 12 && killStreak % 4 == 0) { killBannerText = $"{killStreak} SLAIN — BUTCHER OF THE FIELD!"; killBannerAt = realTime; }
    }

    float smearYaw, smearPitch;

    /// Motion blur (the player's setting): how far across the screen a sixtieth of a second's turning carries the picture.
    /// Only in the fight view: the command camera, films and still shots stay sharp.
    Vector2 MotionSmear()
    {
        var d = new Vector2(MathHelper.WrapAngle(yaw - smearYaw), pitch - smearPitch);
        smearYaw = yaw; smearPitch = pitch;
        float amount = Settings.Current.MotionBlur;
        if (amount <= 0 || blend > 0.5f || film != null || shotDir != null || paused) return Vector2.Zero;
        if (d.LengthSquared() > 0.25f) return Vector2.Zero; // a cut of the camera, not a turn
        d *= amount * (1f / 60f) / Math.Max(frameDt, 1f / 240f);
        d *= new Vector2(0.55f, -0.8f); // radians to screen widths and heights
        float len = d.Length();
        return len > 0.06f ? d * (0.06f / len) : d;
    }

    /// Subtle crimson/gilt edge pulse on player kills + clean medieval banner for notable kills and streaks.
    void DrawKillOverlay(Ui ui)
    {
        if (killFlash > 0.01f && blend < 0.5f && Settings.Current.KillFlash)
        {
            float a = killFlash * killFlash * 0.22f * (1f - blend * 2f);
            var col = new Color(185, 38, 32) * a;
            int edge = ui.U(26);
            ui.Rect(new Rectangle(0, 0, ui.W, edge), col);
            ui.Rect(new Rectangle(0, ui.H - edge, ui.W, edge), col);
            ui.Rect(new Rectangle(0, edge, edge, ui.H - edge * 2), col);
            ui.Rect(new Rectangle(ui.W - edge, edge, edge, ui.H - edge * 2), col);
        }

        float bAge = realTime - killBannerAt;
        bool allowKillBanners = Settings.Current.KillBanners && EffectiveHudMode == FightHudMode.Full;
        if (allowKillBanners && killBannerText != "" && bAge >= 0f && bAge < 2.2f)
        {
            float alpha = bAge < 0.15f ? bAge / 0.15f : bAge > 1.65f ? (2.2f - bAge) / 0.55f : 1f;
            int tw = ui.TW(killBannerText, 2) + ui.U(36);
            int th = ui.U(26);
            int bx = (ui.W - tw) / 2;
            int by = ui.U(78) - (int)(MathF.Min(1f, bAge / 0.18f) * ui.U(6));
            var r = new Rectangle(bx, by, tw, th);
            ui.Rect(r, Kit.IronDark * (0.86f * alpha));
            ui.Rect(new Rectangle(r.X, r.Y, r.Width, ui.U(2)), Kit.Gilt * alpha);
            ui.Rect(new Rectangle(r.X, r.Bottom - ui.U(2), r.Width, ui.U(2)), Kit.Gilt * alpha);
            ui.TextC(killBannerText, r.Center.X, r.Y + ui.U(6), Kit.Gilt * alpha, 2);
        }
    }

    void Kick(float amount) => trauma = MathF.Min(1, trauma + amount);

    /// The camera's shake this frame (field view only; the command camera stays still), in world units.
    Vector3 Shake()
    {
        trauma = MathF.Max(0, trauma - frameDt * 2.4f);
        float k = trauma * trauma * Settings.Current.CameraShake * (1 - MathHelper.SmoothStep(0, 1, blend));
        if (k <= 0) return Vector3.Zero;
        float t = realTime * 31;
        return new Vector3(MathF.Sin(t) + MathF.Sin(t * 2.3f) * 0.5f, MathF.Sin(t * 1.7f + 1) * 0.7f, MathF.Cos(t * 1.3f)) * 0.09f * k;
    }

    // ---------- marks on the ground ----------

    struct Mark { public Vector2 Pos; public float Size, Rot; public Color Col; public bool Blood; }
    readonly Mark[] marks = new Mark[700];
    int markNext, markCount;

    int MarkCap => Settings.Current.RemainsLevel(quality) switch { 0 => 0, 1 => 250, _ => marks.Length };

    void AddMark(Vector2 at, float size, Color col, bool blood)
    {
        int cap = MarkCap;
        if (cap == 0) return;
        marks[markNext] = new Mark { Pos = at, Size = size, Rot = fx.NextSingle() * MathHelper.TwoPi, Col = col, Blood = blood };
        markNext = (markNext + 1) % cap;
        markCount = Math.Min(cap, markCount + 1);
    }

    /// Blood where men are cut, churned earth where a charge strikes, a wider dust wave along its front.
    void LeaveMarks()
    {
        bool wet = battle.Weather.Rain > 0.3f;
        var eye2 = new Vector2(eye.X, eye.Z);
        foreach (var (cue, at) in battle.Sounds)
            if (Synth.DrawsBlood(cue))
            {
                if (fx.NextSingle() < 0.45f)
                    AddMark(at + new Vector2(fx.NextSingle() - 0.5f, fx.NextSingle() - 0.5f) * 0.8f, 0.6f + fx.NextSingle() * 0.5f, new Color(255, 255, 255), true);
                if (Vector2.DistanceSquared(at, eye2) < 48f * 48f && fx.NextSingle() < 0.25f)
                {
                    Spray(at, 1.0f, 2, new Color(158, 22, 20), 2.1f, 1.1f, 0.22f, true, 0.25f);
                    Spray(at, 0.10f, 2, wet ? new Color(92, 78, 58) : new Color(188, 172, 134), 1.8f, 0.7f, 0.42f, false, 0.85f);
                }
            }
            else if (cue is Cue.Clash or Cue.BlockMetal or Cue.ParrySteel or Cue.RiposteRing or Cue.ChampionClash && Vector2.DistanceSquared(at, eye2) < 50f * 50f && fx.NextSingle() < 0.35f)
            {
                AddSparkFlash(at, 1.15f, 0.28f, new Color(255, 240, 185));
            }
            else if (Synth.HeavyImpact(cue) || cue == Cue.TrollSweep)
            {
                AddMark(at, 1.4f + fx.NextSingle() * 0.8f, wet ? new Color(70, 56, 40) : new Color(118, 98, 70), false);
                Spray(at, 0.12f, 10, wet ? new Color(96, 82, 60) : new Color(192, 176, 138), 5.0f, 1.8f, 0.52f, false, 1.25f); // wide impact dust wave (P4.2)
                Spray(at, 0.18f, 4, wet ? new Color(64, 52, 34) : new Color(92, 106, 54), 3.6f, 0.75f, 0.08f, true, 0f); // kicked grass & earth clods
            }
    }

    Microsoft.Xna.Framework.Graphics.Texture2D? bloodSplatTex;
    readonly Verts<Microsoft.Xna.Framework.Graphics.VertexPositionColorTexture> bloodVerts = new();

    Microsoft.Xna.Framework.Graphics.Texture2D BloodSplatTexture()
    {
        if (bloodSplatTex != null) return bloodSplatTex;
        const int S = 128;
        var alpha = new float[S * S];
        var rng = new Random(7);
        // Organic multi-droplet splatter: dense irregular core + scattered outer droplets, soft feathered edges, no ink outline.
        for (int i = 0; i < 95; i++)
        {
            float ang = rng.NextSingle() * MathF.Tau;
            float dist = MathF.Pow(rng.NextSingle(), 1.85f) * 48f;
            float cx = S * 0.5f + MathF.Cos(ang) * dist;
            float cy = S * 0.5f + MathF.Sin(ang) * dist;
            float rad = (1.6f + rng.NextSingle() * 13.5f) * (1f - dist / 58f);
            if (rad < 1.2f) rad = 1.2f;
            float feather = MathF.Max(1.2f, rad * 0.35f);
            int x0 = Math.Max(0, (int)MathF.Floor(cx - rad - feather));
            int x1 = Math.Min(S - 1, (int)MathF.Ceiling(cx + rad + feather));
            int y0 = Math.Max(0, (int)MathF.Floor(cy - rad - feather));
            int y1 = Math.Min(S - 1, (int)MathF.Ceiling(cy + rad + feather));
            for (int y = y0; y <= y1; y++)
            {
                float dy = y - cy;
                for (int x = x0; x <= x1; x++)
                {
                    float dx = x - cx;
                    float d = MathF.Sqrt(dx * dx + dy * dy);
                    if (d >= rad + feather) continue;
                    float a = d <= rad ? 1f : 1f - (d - rad) / feather;
                    a = a * a * (3f - 2f * a);
                    int idx = y * S + x;
                    if (a > alpha[idx]) alpha[idx] = a;
                }
            }
        }
        var px = new Color[S * S];
        for (int i = 0; i < px.Length; i++)
        {
            float a = alpha[i];
            if (a <= 0.004f) { px[i] = Color.Transparent; continue; }
            // Darker coagulated core, slightly warmer crimson rim (premultiplied alpha).
            float core = a * a;
            byte r = (byte)(MathHelper.Lerp(102f, 58f, core) * a);
            byte g = (byte)(MathHelper.Lerp(10f, 5f, core) * a);
            byte b = (byte)(MathHelper.Lerp(9f, 5f, core) * a);
            px[i] = new Color(r, g, b, (byte)(a * 215f));
        }
        bloodSplatTex = new Microsoft.Xna.Framework.Graphics.Texture2D(GraphicsDevice, S, S);
        bloodSplatTex.SetData(px);
        return bloodSplatTex;
    }

    void DrawMarks()
    {
        var t = battle.Terrain;
        var eye2 = new Vector2(eye.X, eye.Z);
        float range = Settings.Current.RemainsLevel(quality) == 2 ? 140 : 80;
        for (int i = 0; i < markCount; i++)
        {
            ref var m = ref marks[i];
            if (m.Blood) continue; // blood uses soft alpha-blended organic splatter in DrawBloodSplats
            if (Vector2.DistanceSquared(m.Pos, eye2) > range * range) continue;
            puppet.Decal(m.Pos, t.Height(m.Pos), m.Size, m.Rot, m.Col, "splat");
        }
    }

    void DrawBloodSplats(Matrix view, Matrix proj)
    {
        if (markCount == 0) return;
        var t = battle.Terrain;
        var eye2 = new Vector2(eye.X, eye.Z);
        float range = Settings.Current.RemainsLevel(quality) == 2 ? 120 : 70;
        float rangeSq = range * range;
        bloodVerts.N = 0;
        for (int i = 0; i < markCount; i++)
        {
            ref var m = ref marks[i];
            if (!m.Blood) continue;
            if (Vector2.DistanceSquared(m.Pos, eye2) > rangeSq) continue;
            float half = m.Size * 0.52f;
            float cs = MathF.Cos(m.Rot) * half, sn = MathF.Sin(m.Rot) * half;
            var rx = new Vector2(cs, sn);
            var rz = new Vector2(-sn, cs);
            float lift = 0.022f + (i % 32) * 0.0005f;
            var p0 = m.Pos - rx - rz;
            var p1 = m.Pos + rx - rz;
            var p2 = m.Pos + rx + rz;
            var p3 = m.Pos - rx + rz;
            var v0 = new Vector3(p0.X, t.Height(p0) + lift, p0.Y);
            var v1 = new Vector3(p1.X, t.Height(p1) + lift, p1.Y);
            var v2 = new Vector3(p2.X, t.Height(p2) + lift, p2.Y);
            var v3 = new Vector3(p3.X, t.Height(p3) + lift, p3.Y);
            var col = Color.White;
            bloodVerts.Add(new(v0, col, new Vector2(0, 0)));
            bloodVerts.Add(new(v1, col, new Vector2(1, 0)));
            bloodVerts.Add(new(v2, col, new Vector2(1, 1)));
            bloodVerts.Add(new(v0, col, new Vector2(0, 0)));
            bloodVerts.Add(new(v2, col, new Vector2(1, 1)));
            bloodVerts.Add(new(v3, col, new Vector2(0, 1)));
        }
        if (bloodVerts.N == 0) return;
        var gd = GraphicsDevice;
        var keepTex = shadowFx.Texture;
        var keepVcol = shadowFx.VertexColorEnabled;
        gd.BlendState = Microsoft.Xna.Framework.Graphics.BlendState.AlphaBlend;
        gd.DepthStencilState = Microsoft.Xna.Framework.Graphics.DepthStencilState.DepthRead;
        gd.SamplerStates[0] = Microsoft.Xna.Framework.Graphics.SamplerState.LinearClamp;
        gd.RasterizerState = Microsoft.Xna.Framework.Graphics.RasterizerState.CullNone;
        shadowFx.Texture = BloodSplatTexture();
        shadowFx.VertexColorEnabled = true;
        shadowFx.Alpha = 1f;
        shadowFx.View = view;
        shadowFx.Projection = proj;
        shadowFx.CurrentTechnique.Passes[0].Apply();
        bloodVerts.Draw(gd, Microsoft.Xna.Framework.Graphics.PrimitiveType.TriangleList, bloodVerts.N / 3);
        shadowFx.Texture = keepTex;
        shadowFx.VertexColorEnabled = keepVcol;
        gd.DepthStencilState = Microsoft.Xna.Framework.Graphics.DepthStencilState.Default;
        gd.SamplerStates[0] = Microsoft.Xna.Framework.Graphics.SamplerState.PointClamp;
    }

    // ---------- the trample map ----------

    /// Where men have walked and fought, on a 2 m grid over the middle 320 m of the field (red channel, 0..255): the grass
    /// shader flattens and bruises the blades and the earth shows through (Shaders/world.glsl). Stamped twice a second.
    const int TrampleN = 160;
    const float TrampleSize = 320;
    readonly byte[] trample = new byte[TrampleN * TrampleN];
    readonly Color[] tramplePx = new Color[TrampleN * TrampleN];
    Microsoft.Xna.Framework.Graphics.Texture2D? trampleTex;
    float trampleAt;
    bool trampleDirty;

    void Stamp(Vector2 p, int amount)
    {
        int x = (int)((p.X / TrampleSize + 0.5f) * TrampleN), y = (int)((p.Y / TrampleSize + 0.5f) * TrampleN);
        if ((uint)x >= TrampleN || (uint)y >= TrampleN) return;
        int i = y * TrampleN + x;
        trample[i] = (byte)Math.Min(255, trample[i] + amount);
        trampleDirty = true;
    }

    void Trample()
    {
        if (quality == Quality.Low || battle.Time - trampleAt < 0.5f) return;
        trampleAt = battle.Time;
        foreach (var u in battle.Units)
            if (u.Active && u.Vel.LengthSquared() > 0.25f) Stamp(u.Pos, u.Mounted ? 6 : 2);
            else if (u.Active && u.Target != null && u.Action != UnitAction.None) Stamp(u.Pos, 4); // men fighting where they stand churn it up
        foreach (var (cue, at) in battle.Sounds) if (Synth.HeavyImpact(cue)) Stamp(at, 60);
        foreach (var u in battle.Units) // a man going down tears the turf where he falls
            if (u.Dead && u.DiedAt > battle.Time - 0.5f) Stamp(u.Pos, 30);
    }

    /// Where men stand (green channel), for the command view: the foliage shader thins the leaves that lie between the
    /// camera and them, so a company in a wood is not lost under the canopy. Enemies you have not seen stay hidden.
    readonly byte[] men = new byte[TrampleN * TrampleN];
    bool menOn;
    float menAt = -1;

    void MenMap(float cut)
    {
        if (cut <= 0.01f)
        {
            if (menOn) { Array.Clear(men); menOn = false; trampleDirty = true; }
            return;
        }
        if (menOn && realTime - menAt < 0.1f) return;
        menAt = realTime;
        menOn = true;
        Array.Clear(men);
        foreach (var u in battle.Units)
        {
            if (!u.Active || u.Team == 1 && !u.IsLeader && !battle.Shown(u.Squad)) continue;
            int x = (int)((u.Pos.X / TrampleSize + 0.5f) * TrampleN), y = (int)((u.Pos.Y / TrampleSize + 0.5f) * TrampleN);
            for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                    if ((uint)(x + dx) < TrampleN && (uint)(y + dy) < TrampleN) men[(y + dy) * TrampleN + x + dx] = 255;
        }
        trampleDirty = true;
    }

    /// The trample map as a texture for the world shader (uploaded only when it changed).
    Microsoft.Xna.Framework.Graphics.Texture2D TrampleTexture()
    {
        trampleTex ??= new Microsoft.Xna.Framework.Graphics.Texture2D(GraphicsDevice, TrampleN, TrampleN);
        if (trampleDirty)
        {
            for (int i = 0; i < trample.Length; i++) tramplePx[i] = new Color((int)trample[i], (int)men[i], 0, 255);
            trampleTex.SetData(tramplePx);
            trampleDirty = false;
        }
        return trampleTex;
    }

    // ---------- rearing horses ----------

    /// Riders whose horses are held at the top of a rear (the pose sheet shot).
    readonly HashSet<Unit> frozenRear = new();

    float RearOf(Unit u, bool update)
    {
        if (!u.Mounted || u.Dead || u.Horse!.Barding == "wolf") return 0;
        if (frozenRear.Contains(u)) return 1;
        if (update)
        {
            float sp = MathF.Abs(u.Speed);
            if (u.RearPeak > 7.5f && sp < 2.5f && realTime - u.RearAt > 3) u.RearAt = realTime;
            u.RearPeak = MathF.Max(sp, u.RearPeak - frameDt * 24);
        }
        float k = (realTime - u.RearAt) / 1.1f;
        if (k < 0 || k >= 1) return 0;
        return k < 0.3f ? Ease.Out(k / 0.3f) : 1 - Ease.InOut((k - 0.3f) / 0.7f);
    }

    // ---------- banners ----------

    /// Who carried each company's banner last frame; when he falls, the banner topples before the next man takes it up.
    readonly Dictionary<Squad, Unit> bearers = new();
    struct Falling { public Vector2 Pos, Dir; public float Ground, Born; public Heraldry Arms; public int Streamers; public bool Fringe; }
    readonly List<Falling> falling = new();

    void BannerFalls(Squad s, Unit? bearer)
    {
        if (bearers.TryGetValue(s, out var old) && old != bearer && old.Dead && s.Company != null)
        {
            var at = old.Pos - old.Dir * 0.35f;
            var dir = old.DiedFrom == Vector2.Zero || old.Pos == old.DiedFrom ? -old.Dir : Vector2.Normalize(old.Pos - old.DiedFrom);
            falling.Add(new Falling { Pos = at, Dir = dir, Ground = battle.Terrain.Height(at), Born = realTime, Arms = battle.ArmsOf(s), Streamers = s.Company.Streamers, Fringe = s.Company.Fringe });
        }
        if (bearer != null) bearers[s] = bearer; else bearers.Remove(s);
    }

    void DrawFallingBanners(bool do3D = false)
    {
        for (int i = falling.Count - 1; i >= 0; i--)
        {
            var f = falling[i];
            float k = (realTime - f.Born) / 0.9f;
            if (k > 1.6f) { falling.RemoveAt(i); continue; } // it lies a moment, then the next man has it up again
            float lean = MathHelper.ToRadians(84) * Ease.In(MathF.Min(1, k));
            if (do3D && puppet3D != null) puppet3D.Banner(f.Pos, f.Ground, f.Arms, 0, 0, lean, f.Dir, f.Streamers, f.Fringe);
            else puppet.Banner(f.Pos, f.Ground, f.Arms, 0, 0, lean, f.Dir, f.Streamers, f.Fringe);
        }
    }

    // ---------- 3D melee slash arcs & parry starbursts ----------

    struct SlashArc { public Vector3 Origin; public float Yaw, Reach, Born, Life; public AttackDir Dir; public Color Col; public bool Heavy; }
    struct SparkFlash { public Vector3 At; public float Born, Life, Size; public int Seed; public Color Col; }
    readonly List<SlashArc> slashArcs = new();
    readonly List<SparkFlash> sparkFlashes = new();
    readonly Dictionary<int, float> lastSlashAt = new();

    void ResetCombatFx() { slashArcs.Clear(); sparkFlashes.Clear(); lastSlashAt.Clear(); }

    void AddSparkFlash(Vector2 at, float y, float size, Color col)
    {
        if (quality == Quality.Low || sparkFlashes.Count > 48) return;
        sparkFlashes.Add(new SparkFlash
        {
            At = G(at, y),
            Born = battle.Time,
            Life = 0.09f,
            Size = size,
            Seed = fx.Next(),
            Col = col,
        });
    }

    void TrackSlashes()
    {
        // Keep 3D swing ribbons exclusively for the player's lit Aura Blade (drops noisy melee ribbon clutter).
        if (quality == Quality.Low || !battle.AuraBlade || IsFirstPerson) return; // first person draws its own trail
        var u = battle.Player;
        if (!u.Active || u.Action != UnitAction.Active || u.SwingProgress < 0.05f) return;
        float now = battle.Time;
        if (lastSlashAt.TryGetValue(u.Index, out float prev) && now - prev < 0.25f) return;
        lastSlashAt[u.Index] = now;
        slashArcs.Add(new SlashArc
        {
            Origin = G(u.Pos, u.Mounted ? 2.05f : 1.28f),
            Yaw = u.ViewFacing,
            Reach = Math.Clamp(u.Type.Reach * 0.72f, 1.05f, 2.35f),
            Born = now,
            Life = 0.16f,
            Dir = u.Swing,
            Col = AuraColour,
            Heavy = false,
        });
    }

    /// Render tapered 3D weapon swing ribbons and steel parry starbursts in the alpha-blended ribbon pass.
    void DrawCombatFx()
    {
        float now = battle.Time;
        slashArcs.RemoveAll(s => now - s.Born > s.Life || now < s.Born);
        foreach (var s in slashArcs)
        {
            float k = (now - s.Born) / s.Life;
            float fade = Math.Clamp(1f - k * k, 0f, 1f);
            var fwd = new Vector3(MathF.Cos(s.Yaw), 0, MathF.Sin(s.Yaw));
            var right = new Vector3(-fwd.Z, 0, fwd.X);
            var up = Vector3.UnitY;

            if (s.Dir == AttackDir.Thrust)
            {
                var p0 = s.Origin + fwd * (0.35f + k * 0.45f);
                var p1 = s.Origin + fwd * (s.Reach * 1.15f + k * 0.25f);
                var core = Color.Lerp(s.Col, Color.White, 0.65f) * (0.85f * fade);
                BeamQuad(p0, p1, 0.04f * fade, 0.14f * fade, Color.Transparent, core);
                continue;
            }

            const int segs = 6;
            float r = s.Reach;
            float wBase = (s.Heavy ? 0.26f : 0.18f) * fade;
            Vector3 ArcPt(float t)
            {
                if (s.Dir == AttackDir.Overhead)
                {
                    float a = MathHelper.Lerp(-0.95f, 0.85f, t); // high overhead down to front
                    return s.Origin + fwd * (MathF.Cos(a) * r) + up * (MathF.Sin(-a) * r * 0.88f + 0.15f);
                }
                float sign = s.Dir == AttackDir.Left ? -1f : 1f;
                float ang = MathHelper.Lerp(-1.15f, 1.05f, t) * sign;
                return s.Origin + (fwd * MathF.Cos(ang) + right * MathF.Sin(ang)) * r + up * ((t - 0.5f) * 0.22f * sign);
            }

            // Sweep advances smoothly across the arc while trailing edge fades
            float headT = Math.Clamp(0.45f + k * 0.85f, 0.1f, 1f);
            float tailT = Math.Clamp(headT - 0.72f, 0f, headT);
            var prev = ArcPt(tailT);
            for (int j = 1; j <= segs; j++)
            {
                float f0 = (j - 1) / (float)segs, f1 = j / (float)segs;
                float t1 = MathHelper.Lerp(tailT, headT, f1);
                var next = ArcPt(t1);
                var c0 = Color.Lerp(s.Col, Color.White, f0 * 0.55f) * (fade * f0 * 0.78f);
                var c1 = Color.Lerp(s.Col, Color.White, f1 * 0.75f) * (fade * f1 * 0.92f);
                BeamQuad(prev, next, wBase * (0.25f + 0.75f * f0), wBase * (0.25f + 0.75f * f1), c0, c1);
                prev = next;
            }
        }

        sparkFlashes.RemoveAll(sp => now - sp.Born > sp.Life || now < sp.Born);
        foreach (var sp in sparkFlashes)
        {
            float k = (now - sp.Born) / sp.Life;
            float fade = Math.Clamp(1f - k, 0f, 1f);
            var core = Color.Lerp(sp.Col, Color.White, 0.7f) * (0.95f * fade);
            var outer = sp.Col * (0.55f * fade);
            float reach = sp.Size * (0.45f + 0.95f * Ease.OutCubic(k));
            for (int j = 0; j < 5; j++)
            {
                float a = j * MathF.Tau / 5f + (sp.Seed % 100) * 0.06f;
                float elev = ((j % 2) * 2 - 1) * 0.45f;
                var dir = Vector3.Normalize(new Vector3(MathF.Cos(a), elev, MathF.Sin(a)));
                BeamQuad(sp.At + dir * (reach * 0.15f), sp.At + dir * reach, 0.07f * fade, 0.01f, core, outer);
            }
        }
    }
}

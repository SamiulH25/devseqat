using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Ironfield;

/// BattleScreen: the fight through the captain's eyes. Changing the view (the key, or the wheel past its nearest), the camera in
/// his head, the hands before it (FpRig.cs, Puppet3D.FirstPerson.cs), what blows do to both, and blood and wounds on the screen.
/// Drawing only: the sim never knows which view you fight in.
partial class BattleScreen
{
    const float PerspectiveTime = 0.30f, HandsFov = 62;
    bool firstPerson = Settings.Current.FirstPerson && Environment.GetEnvironmentVariable("IRONFIELD_SHOTS") is null or "";
    /// 0 = over the shoulder, 1 = in his head (eased), and the raw clock behind it.
    float fpK, fpT;
    bool fpWas;
    readonly FpRig rig = new();
    Battle? rigFor;
    Vector3 fpRight = Vector3.UnitX, fpUp = Vector3.UnitY, fpAhead = Vector3.UnitZ;

    bool FirstPersonAble => puppet3D != null && quality != Quality.Low && shading != null;
    bool FirstPersonWanted => firstPerson && FirstPersonAble && battle.Player.Active && !battle.Player.Dead && battle.Manned == null && !fieldCommand
        && (ending < 0 || pursuing || shotDir != null);
    bool IsFirstPerson => !SetPieceCutting && FirstPersonWanted && fpK > 0.62f && blend < 0.35f;

    /// Change the view and remember it. The HUD says what it is now and how to go back.
    void SetPerspective(bool first)
    {
        if (first && !FirstPersonAble) { hud.PerspectiveNote("FIRST PERSON NEEDS THE FULL RENDERER"); return; }
        if (first == firstPerson) return;
        firstPerson = first;
        Settings.Current.FirstPerson = first;
        if (shotDir == null && !Clip.On) Settings.Current.Save();
        host.Audio?.Play(Cue.WeaponSwap, 0.35f);
        hud.PerspectiveNote("");
    }

    /// The settings screen's choice (it saves itself).
    public void PickPerspective(bool first) { firstPerson = Settings.Current.FirstPerson = first; hud.PerspectiveNote(""); }

    /// The wheel: rolled in past the nearest it steps into his head, rolled out it steps back. True when it did.
    bool WheelPerspective(int delta)
    {
        if (firstPerson) { if (delta < 0) { SetPerspective(false); fieldDist = 2.4f; } return true; }
        if (delta <= 0 || fieldDist > 2.41f || !FirstPersonAble) return false;
        SetPerspective(true);
        return true;
    }

    /// Once a frame, before the camera: the change of view, and the hands.
    void StepFirstPerson(float dt)
    {
        if (rigFor != battle) { rigFor = battle; rig.Reset(); wounds.Clear(); blots.Clear(); fpT = 0; }
        bool want = FirstPersonWanted;
        fpT = shotDir != null ? (want ? 1 : 0) : Math.Clamp(fpT + (want ? dt : -dt) / PerspectiveTime, 0, 1);
        fpK = Ease.InOut(fpT);
        bool on = IsFirstPerson;
        if (on && !fpWas) rig.Reset();
        fpWas = on;
        if (on && puppet3D != null)
        {
            var hold = puppet3D.FpHold(battle.Player);
            rig.Step(battle.Player, new FpRig.Scene(battle.Time, paused || menuOpen || helpOpen ? 0.0001f : dt, yaw + immersion.FreeYaw, pitch + immersion.FreePitch, Settings.Current.HeadBob, battle.Weather.Rain, hold.Forward, hold.Offset, hold.Shield, battle.Input.Steer, immersion.LandDip, immersion.Salute, immersion.SaluteT, aimDir));
        }
        wounds.RemoveAll(w => realTime - w.At > WoundShown || realTime < w.At);
        blots.RemoveAll(b => realTime - b.At > BlotLife || realTime < b.At);
        hud.Wounds = !command && !deploying ? wounds : null;
        hud.FirstPersonPicked = firstPerson;
    }

    /// The camera in his head, with the stride, the blows and the roll in it; null in third person. Sets the hands' axes.
    Matrix? FirstPersonView(float y, float pt, Vector3 focus, float k)
    {
        if (fpK <= 0 || k > 0.95f) return null;
        float amount = IsFirstPerson ? fpK * (1 - k) : 0, shakeOn = Settings.Current.CameraShake;
        var turn = rig.Turn * amount * MathF.Min(1, 0.35f + shakeOn);
        y += MathHelper.ToRadians(turn.X);
        pt += MathHelper.ToRadians(turn.Y);
        pt = Math.Clamp(pt, -1.45f, 1.5f);
        var ahead = new Vector3(MathF.Cos(y) * MathF.Cos(pt), -MathF.Sin(pt), MathF.Sin(y) * MathF.Cos(pt));
        var right = Vector3.Normalize(Vector3.Cross(ahead, Vector3.UnitY));
        var up = Vector3.Cross(right, ahead);
        eye += (right * rig.Bob.X + up * rig.Bob.Y) * amount;
        // Coming in from the shoulder the camera still looks at its focus; in the head it looks where he does. (Never aim at a point
        // a centimetre off: a shake of the eye would throw the view round.)
        var to = Vector3.Normalize(Vector3.Lerp(Vector3.Normalize(focus - eye + ahead * 0.02f), ahead, Ease.InOut(fpK * 1.6f)));
        right = Vector3.Normalize(Vector3.Cross(to, Vector3.UnitY));
        up = Vector3.Cross(right, to);
        float roll = MathHelper.ToRadians(rig.Roll * amount);
        var rolled = up * MathF.Cos(roll) + right * MathF.Sin(roll);
        fpAhead = to; fpUp = rolled; fpRight = Vector3.Normalize(Vector3.Cross(to, rolled));
        return Matrix.CreateLookAt(eye, eye + to, rolled);
    }

    /// Where the rein hand is in the world: the hands are drawn with a lens of their own, so it is shifted to line up in this one.
    Vector3? ReinHand()
    {
        if (!IsFirstPerson || !battle.Player.Mounted) return null;
        float s = MathF.Tan(MathHelper.ToRadians(camFov / 2)) / MathF.Tan(MathHelper.ToRadians(HandsFov / 2));
        return eye + fpRight * (rig.Off.X * s) + fpUp * (rig.Off.Y * s) + fpAhead * rig.Off.Z;
    }

    void DrawFirstPersonViewmodel(Shading sh, bool shadows)
    {
        var gd = GraphicsDevice;
        units3D.N = 0;
        var savedInst = puppet3D!.InstBatch;
        puppet3D.InstBatch = null;
        puppet3D.FirstPerson = false;
        puppet3D.Lod = 1f;
        puppet3D.Rear = 0f;
        puppet3D.DrawFirstPerson(battle.Player, rig, eye, fpRight, fpUp, fpAhead, battle.Time, battle.Riposting, battle.AuraBlade ? AuraColour : null, fireGlint);
        puppet3D.InstBatch = savedInst;
        if (units3D.N <= 0) return;

        var lens = Matrix.CreatePerspectiveFieldOfView(MathHelper.ToRadians(HandsFov), gd.Viewport.AspectRatio, 0.03f, 20f);
        sh.Setup(sh.Unit3D, view * lens, eye, realTime, shadows, 0.45f);
        sh.Unit3D.Parameters["View"].SetValue(view);
        gd.BlendState = BlendState.Opaque;
        gd.DepthStencilState = DepthStencilState.Default;
        gd.RasterizerState = RasterizerState.CullNone;
        sh.Unit3D.CurrentTechnique = sh.Unit3D.Techniques["Unit3D"];
        sh.Unit3D.CurrentTechnique.Passes[0].Apply();

        int n = units3D.N, slot = u3dVbIdx++ % U3dRingCount;
        var vb = u3dVbs[slot];
        if (vb == null || vb.IsDisposed || vb.VertexCount < n)
        {
            vb?.Dispose();
            int cap = 65536;
            while (cap < n) cap *= 2;
            u3dVbs[slot] = vb = new DynamicVertexBuffer(gd, VertexPNCT.Decl, cap, BufferUsage.WriteOnly);
        }
        vb.SetData(units3D.A, 0, n, SetDataOptions.Discard);
        gd.SetVertexBuffer(vb);
        gd.DrawPrimitives(PrimitiveType.TriangleList, 0, n / 3);
    }

    // ---------- what a blow does to the hands and the head ----------

    /// What just happened at the end of his arm (Battle.PlayerHit), felt in it.
    void FirstPersonFelt(string text)
    {
        if (!IsFirstPerson) return;
        float shake = Settings.Current.CameraShake;
        var p = battle.Player;
        bool shield = puppet3D!.FpHold(p).Shield;
        if (text.Contains("GUARD BR"))
        {
            rig.Jolt(new Vector3(0, -1.6f, -1.6f), new Vector3(0, -70, 60) * shake);
            EmitFpClashSparks(12, new Color(255, 224, 130));
        }
        else if (text.StartsWith("PARRY"))
        {
            rig.Jolt(new Vector3(0, 0.5f, 1.9f), new Vector3(0, -26, 14) * shake); // turned aside: the arms drive out
            EmitFpClashSparks(14, new Color(255, 244, 188));
        }
        else if (text.StartsWith("CHAMBER") || text.StartsWith("BLADE CLASH"))
        {
            rig.Jolt(new Vector3(0, 0.7f, -2.2f), new Vector3(0, -40, 26) * shake);
            EmitFpClashSparks(16, new Color(255, 240, 175));
        }
        else if (text.StartsWith("BLOCK"))
        {
            rig.Jolt(new Vector3(0, -0.5f, shield ? -1.9f : -1.4f), new Vector3(0, -22, 10) * shake);
            EmitFpClashSparks(shield ? 6 : 10, shield ? new Color(214, 176, 124) : new Color(255, 230, 155));
        }
        else if (text.Contains("DMG"))
        {
            bool fatal = battle.Blows.Count > 0 && battle.Blows[^1] is { OnPlayer: false, Fatal: true };
            rig.Blood = MathF.Min(1, rig.Blood + (fatal ? 0.28f : 0.10f));
            // The blade bites and drags: the hand checks against the way it was going.
            var drag = p.Swing switch { AttackDir.Left => new Vector3(-1.3f, 0, -0.3f), AttackDir.Right => new Vector3(1.3f, 0, -0.3f), AttackDir.Overhead => new Vector3(0, 1.2f, -0.3f), _ => new Vector3(0, 0.1f, -1.6f) };
            var head = p.Swing switch { AttackDir.Left => new Vector3(16, 4, 14), AttackDir.Right => new Vector3(-16, 4, -14), AttackDir.Overhead => new Vector3(0, 24, 0), _ => new Vector3(0, 12, 0) };
            if (p.Type.Ammo > 0) { drag = Vector3.Zero; head = Vector3.Zero; }
            rig.Jolt(drag * (fatal ? 1.2f : 0.9f), head * ((fatal ? 1.5f : 1) * shake));
            if (fatal && battle.Blows[^1] is var b && Vector2.DistanceSquared(b.Target.Pos, p.Pos) < 5 && !b.Target.Type.Has("bones")) Splash(5);
        }
        else if (text.EndsWith("BASH!") || text == "KICK!") rig.Jolt(new Vector3(0, 0, -0.9f), new Vector3(0, 16, 0) * shake);
    }

    internal readonly record struct Hurt(Vector2 From, float At, float Hard);
    const float WoundShown = 1.2f, BlotLife = 5.5f;
    readonly List<Hurt> wounds = new();
    float hurtAt = -9, hurtHard;

    /// A blow got through: track impact flash & directional wound in all fight views; in first person also jolt the head/arms and splash the lens.
    void FirstPersonHurt(float lost)
    {
        if (command) return;
        var p = battle.Player;
        float hard = Math.Clamp(lost / (p.Type.MaxHp * 0.22f), 0.35f, 1f);
        wounds.Add(new Hurt(p.HitFrom, realTime, hard));
        hurtAt = realTime;
        hurtHard = MathF.Max(hurtHard * 0.45f, hard);
        var d = p.Pos - p.HitFrom;
        var f = Forward(yaw);
        float side = d.LengthSquared() < 1e-4f ? 0 : Vector2.Dot(Vector2.Normalize(d), RightOf(f));
        hurtSide = -side; // side of screen the blow arrived from (-1 left, +1 right)
        if (!IsFirstPerson) return;
        float shake = Settings.Current.CameraShake;
        // Heavy KCD-style camera whip when taking a blow through your guard: head snaps back/aside with helmet weight.
        rig.Jolt(new Vector3(side * 0.95f, -0.82f, -0.95f) * hard, new Vector3(side * 88, -86, side * 98) * (hard * shake));
        Splash(3 + (int)(hard * 5));
    }

    // ---------- on the screen ----------

    readonly List<(Vector2 Pos, float Size, int Cell, float At)> blots = new();
    Texture2D? veilTex, veinTex, sideTex, blotTex;
    float hurtSide; // -1 left, 0 front/back, +1 right — drives directional crimson edge surge

    void Splash(int n)
    {
        if (!Settings.Current.ScreenBlood) return;
        for (int i = 0; i < n && blots.Count < 26; i++)
        {
            // Round the edges: the middle of the view stays clean.
            float a = fx.NextSingle() * MathF.Tau, r = 0.72f + 0.34f * fx.NextSingle();
            blots.Add((new Vector2(0.5f + 0.5f * MathF.Cos(a) * r, 0.5f + 0.5f * MathF.Sin(a) * r), 0.5f + fx.NextSingle() * fx.NextSingle() * 1.5f, fx.Next(4), realTime));
        }
    }

    /// Stylized pixel-art bloody vignette (premultiplied RGBA for MonoGame AlphaBlend):
    /// - veilTex: ragged blackened-crimson corner shadow (clear center, painterly dithered rim)
    /// - veinTex: deep arterial corner veins, clotted blood smears & rim spatter droplets
    /// - blotTex: four wet impact blots for the first-person lens
    void MakeVeil()
    {
        if (veilTex != null) return;
        const int w = 320, h = 180;
        var px = new Color[w * h];
        var vR = new float[w * h];
        var vG = new float[w * h];
        var vB = new float[w * h];
        var vA = new float[w * h];
        int[] bayer = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };

        static float Hash2(int ix, int iy)
        {
            uint n = (uint)(ix * 374761393 + iy * 668265263);
            n = (n ^ (n >> 13)) * 1274126177u;
            return ((n ^ (n >> 16)) & 0xFFFF) / 65535f;
        }
        static float Noise(float x, float y)
        {
            int ix = (int)MathF.Floor(x), iy = (int)MathF.Floor(y);
            float fx = x - ix, fy = y - iy;
            fx *= fx * (3f - 2f * fx); fy *= fy * (3f - 2f * fy);
            float a = Hash2(ix, iy), b = Hash2(ix + 1, iy), c = Hash2(ix, iy + 1), d = Hash2(ix + 1, iy + 1);
            return MathHelper.Lerp(MathHelper.Lerp(a, b, fx), MathHelper.Lerp(c, d, fx), fy);
        }

        // 1. Ragged, uneven outer vignette (keeps the center combat zone clean, heavy in the corners).
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float u = (x + 0.5f) / w * 2f - 1f, v = (y + 0.5f) / h * 2f - 1f;
                float n1 = Noise(x * 0.04f, y * 0.04f) * 0.14f + Noise(x * 0.10f, y * 0.10f) * 0.06f;
                float r = MathF.Sqrt(u * u * 0.88f + v * v * 1.06f) + n1 - 0.10f;
                float k = Math.Clamp((r - 0.58f) / 0.54f, 0f, 1f);
                float curve = k * k * (1.4f - 0.4f * k);
                float dither = (bayer[(y & 3) * 4 + (x & 3)] + 0.5f) / 16f;
                float q = MathF.Floor(curve * 12f + dither) / 12f;
                px[y * w + x] = Color.White * MathF.Min(1f, q);
            }
        veilTex = new Texture2D(GraphicsDevice, w, h);
        veilTex.SetData(px);

        // 2. Stylized deep-crimson corner smears, subtle arterial tendrils & rim spatter (stored straight, premultiplied on upload).
        void Blend(int x, int y, float cr, float cg, float cb, float a)
        {
            if ((uint)x >= w || (uint)y >= h || a <= 0.01f) return;
            int idx = y * w + x;
            float oa = vA[idx];
            float na = a + oa * (1f - a);
            if (na <= 1e-4f) return;
            vR[idx] = (cr * a + vR[idx] * oa * (1f - a)) / na;
            vG[idx] = (cg * a + vG[idx] * oa * (1f - a)) / na;
            vB[idx] = (cb * a + vB[idx] * oa * (1f - a)) / na;
            vA[idx] = na;
        }

        void PaintDot(float cx, float cy, float rad, Color core, Color rim, float alpha)
        {
            int x0 = Math.Max(0, (int)MathF.Floor(cx - rad - 1)), x1 = Math.Min(w - 1, (int)MathF.Ceiling(cx + rad + 1));
            int y0 = Math.Max(0, (int)MathF.Floor(cy - rad - 1)), y1 = Math.Min(h - 1, (int)MathF.Ceiling(cy + rad + 1));
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    float d = MathF.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
                    if (d > rad) continue;
                    bool isRim = d > rad - 0.9f && rad > 1.25f;
                    float fall = Math.Clamp((rad - d) / MathF.Max(0.55f, rad * 0.45f), 0.3f, 1f);
                    var c = isRim ? rim : core;
                    Blend(x, y, c.R / 255f, c.G / 255f, c.B / 255f, alpha * fall);
                }
        }

        // Painterly clotted blood-smear halo clinging to the four corners & outer rim
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float u = (x + 0.5f) / w * 2f - 1f, v = (y + 0.5f) / h * 2f - 1f;
                float n = Noise(x * 0.055f + 13f, y * 0.055f + 7f) * 0.24f + Noise(x * 0.14f, y * 0.14f) * 0.10f;
                float r = MathF.Sqrt(u * u * 0.92f + v * v * 1.05f) + n - 0.17f;
                if (r < 0.78f) continue;
                float k = Math.Clamp((r - 0.78f) / 0.40f, 0f, 1f);
                float dither = (bayer[(y & 3) * 4 + (x & 3)] + 0.5f) / 16f;
                float q = MathF.Floor(k * k * 8f + dither) / 8f;
                if (q <= 0.01f) continue;
                // Deeper wine-black at the very edge, richer arterial red on the inner fringe
                float cr = MathHelper.Lerp(0.52f, 0.22f, k);
                float cg = MathHelper.Lerp(0.03f, 0.01f, k);
                float cb = MathHelper.Lerp(0.04f, 0.02f, k);
                Blend(x, y, cr, cg, cb, MathF.Min(0.82f, q * 0.85f));
            }

        var vrnd = new Random(4099);
        void TraceVein(float sx, float sy, float ang, float len, float thick, int depth)
        {
            float cx = sx, cy = sy;
            int steps = Math.Max(6, (int)(len * 1.25f));
            for (int i = 0; i < steps; i++)
            {
                float t = i / (float)steps;
                ang += (vrnd.NextSingle() - 0.5f) * (0.28f + 0.10f * depth);
                cx += MathF.Cos(ang) * 0.9f;
                cy += MathF.Sin(ang) * 0.9f;
                // Stay tightly in the outer frame — never intrude into the center 70%
                float u = cx / w * 2f - 1f, v = cy / h * 2f - 1f;
                if (u * u * 0.88f + v * v * 1.04f < 0.62f) break;
                float r = thick * (1f - t * 0.75f);
                float a = (1f - t * 0.72f) * (depth == 0 ? 0.85f : 0.62f);
                Color col = t < 0.4f ? new Color(88, 6, 10) : new Color(138, 12, 16);
                PaintDot(cx, cy, MathF.Max(0.55f, r), col, new Color(36, 2, 5), a);
                if (depth < 1 && i > 6 && i < steps - 5 && vrnd.NextSingle() < 0.11f)
                {
                    float fork = ang + (vrnd.Next(2) == 0 ? 1 : -1) * (0.38f + vrnd.NextSingle() * 0.35f);
                    TraceVein(cx, cy, fork, len * 0.45f, MathF.Max(0.65f, r * 0.68f), depth + 1);
                }
            }
        }

        // 16 sculptural corner & rim veins creeping inward
        for (int i = 0; i < 16; i++)
        {
            bool left = (i & 1) == 0, top = (i & 2) == 0;
            float sx = i < 12 ? (left ? vrnd.NextSingle() * 34 : w - 1 - vrnd.NextSingle() * 34) : vrnd.NextSingle() * w;
            float sy = i < 12 ? (top ? vrnd.NextSingle() * 24 : h - 1 - vrnd.NextSingle() * 24) : (top ? 0 : h - 1);
            float toCenter = MathF.Atan2(h * 0.5f - sy, w * 0.5f - sx) + (vrnd.NextSingle() - 0.5f) * 0.45f;
            TraceVein(sx, sy, toCenter, 22 + vrnd.NextSingle() * 18, i < 12 ? 1.85f : 1.3f, 0);
        }

        // Crisp dark-rimmed blood spatter droplets along the outer 15% rim
        for (int i = 0; i < 42; i++)
        {
            float a = vrnd.NextSingle() * MathF.Tau;
            float rad = 0.84f + vrnd.NextSingle() * 0.24f;
            float sx = w * (0.5f + 0.5f * MathF.Cos(a) * rad);
            float sy = h * (0.5f + 0.5f * MathF.Sin(a) * rad);
            float sz = 1.2f + vrnd.NextSingle() * vrnd.NextSingle() * 3.0f;
            PaintDot(sx, sy, sz, new Color(132, 10, 14), new Color(40, 2, 5), 0.88f);
            for (int k = 0; k < 2; k++)
            {
                float da = a + MathF.PI + (vrnd.NextSingle() - 0.5f) * 1.2f;
                float dd = sz + 1.5f + vrnd.NextSingle() * 3.8f;
                PaintDot(sx + MathF.Cos(da) * dd, sy + MathF.Sin(da) * dd, 0.7f + vrnd.NextSingle() * 0.9f, new Color(148, 14, 16), new Color(46, 3, 6), 0.74f);
            }
        }
        // Subtle dark blood drips from the upper corners
        for (int i = 0; i < 10; i++)
        {
            float dx = i < 5 ? 6 + vrnd.NextSingle() * 72 : w - 78 + vrnd.NextSingle() * 72;
            float dlen = 7 + vrnd.NextSingle() * 15;
            for (int y = 0; y < (int)dlen; y++)
            {
                float t = y / dlen;
                PaintDot(dx + MathF.Sin(y * 0.35f) * 0.45f, y, t > 0.82f ? 1.45f : 0.85f, new Color(118, 8, 12), new Color(38, 2, 5), 0.84f * (1f - t * 0.2f));
            }
        }

        // Upload premultiplied RGBA so BlendState.AlphaBlend renders deep rich blood without bright pink halos.
        var vx = new Color[w * h];
        for (int i = 0; i < w * h; i++)
        {
            float a = Math.Clamp(vA[i], 0f, 1f);
            vx[i] = new Color(
                (byte)Math.Clamp(vR[i] * a * 255f, 0, 255),
                (byte)Math.Clamp(vG[i] * a * 255f, 0, 255),
                (byte)Math.Clamp(vB[i] * a * 255f, 0, 255),
                (byte)Math.Clamp(a * 255f, 0, 255));
        }
        veinTex = new Texture2D(GraphicsDevice, w, h);
        veinTex.SetData(vx);

        // Seamless horizontal edge-fade gradient (64x1) for directional impact surges (zero hard cutoff).
        const int sw = 64;
        var spx = new Color[sw];
        for (int x = 0; x < sw; x++)
        {
            float t = 1f - x / (float)(sw - 1);
            spx[x] = Color.White * (t * t * t);
        }
        sideTex = new Texture2D(GraphicsDevice, sw, 1);
        sideTex.SetData(spx);
        const int c = 24;
        var bl = new Color[c * 4 * c];
        var rnd = new Random(11);
        for (int cell = 0; cell < 4; cell++)
        {
            void Disc(float cx, float cy, float r)
            {
                for (int y = 0; y < c; y++)
                    for (int x = 0; x < c; x++)
                    {
                        float d = MathF.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
                        if (d <= r) bl[y * c * 4 + cell * c + x] = (d > r - 1.2f ? new Color(62, 6, 8) : y < cy - r * 0.3f && x < cx ? new Color(168, 26, 24) : new Color(118, 12, 14)) * 0.92f;
                    }
            }
            float a = rnd.NextSingle() * MathF.Tau;
            for (int i = 0; i < 7; i++) { float b = a + (rnd.NextSingle() - 0.5f) * 2.2f, r = 4 + rnd.NextSingle() * 6; Disc(12 + MathF.Cos(b) * r, 12 + MathF.Sin(b) * r, 0.8f + rnd.NextSingle() * 1.6f); }
            Disc(12, 12, 3 + rnd.NextSingle() * 2);
            Disc(12 + rnd.Next(-2, 3), 12 + rnd.Next(-2, 3), 3.4f);
        }
        blotTex = new Texture2D(GraphicsDevice, c * 4, c);
        blotTex.SetData(bl);
    }

    /// Visceral screen-edge blood vignette, low-HP heartbeat pulse, hit flash and (in first person) lens blood blots.
    /// Drawn in fight view before the HUD so the world edges go crimson while the interface stays crisp.
    void DrawFirstPersonOverlay(Ui ui)
    {
        if (command || Overlay || deploying) return;
        var p = battle.Player;
        if (!p.Active) return;
        MakeVeil();
        var all = new Rectangle(0, 0, ui.W, ui.H);
        float viewScale = IsFirstPerson ? 1.0f : 0.72f;

        // Sharp impact flash that decays over 0.85s after taking a blow
        float hurtAge = realTime - hurtAt;
        float hurt = hurtAge is >= 0f and < 0.85f ? MathF.Pow(1f - hurtAge / 0.85f, 1.5f) * hurtHard : 0f;

        // Persistent low-HP bloody vignette creeping in below 45% HP, pulsing with lub-dub heartbeat below 35%
        float hpFrac = p.Hp / MathF.Max(1f, p.Type.MaxHp);
        float low = Math.Clamp((0.45f - hpFrac) / 0.35f, 0f, 1f);
        float pulse = 0f;
        if (low > 0f)
        {
            float beat = (realTime % 0.95f) / 0.95f;
            pulse = MathF.Max(MathF.Exp(-beat * 9f), 0.72f * MathF.Exp(-MathF.Abs(beat - 0.22f) * 16f));
        }

        // 1. Deep blackened-crimson corner tunnel vision (painterly ragged vignette)
        float darkBlood = Math.Clamp(MathF.Max(hurt * 0.55f, low * (0.58f + 0.28f * pulse)) * viewScale, 0f, 0.92f);
        if (darkBlood > 0.01f)
            ui.Sb.Draw(veilTex!, all, new Color(54, 4, 8) * darkBlood);

        // 2. Crimson edge wash on impact + low-HP heartbeat swell
        float crimsonWash = Math.Clamp(MathF.Max(hurt * 0.78f, low * (0.28f + 0.36f * pulse)) * viewScale, 0f, 0.88f);
        if (crimsonWash > 0.01f)
            ui.Sb.Draw(veilTex!, all, new Color(158, 12, 16) * crimsonWash);

        // 3. Stylized arterial veins, creeping tendrils, rim spatter & corner drips — throbs slightly inward on heartbeat/hit!
        float veinAlpha = Math.Clamp(MathF.Max(hurt * 0.95f, low * (0.52f + 0.48f * pulse)) * viewScale, 0f, 1f);
        if (veinAlpha > 0.01f)
        {
            float throb = (low * pulse * 0.018f + hurt * 0.022f);
            int growX = (int)(ui.W * throb), growY = (int)(ui.H * throb);
            var vr = new Rectangle(-growX, -growY, ui.W + growX * 2, ui.H + growY * 2);
            Color tint = Color.Lerp(new Color(185, 155, 155), Color.White, MathF.Max(pulse, hurt));
            ui.Sb.Draw(veinTex!, vr, tint * veinAlpha);
        }

        // 4. Seamless directional crimson edge surge on the side the blow arrived from
        if (hurt > 0.04f && MathF.Abs(hurtSide) > 0.15f)
        {
            int bandW = (int)(ui.W * 0.30f);
            bool fromLeft = hurtSide < 0f;
            var dst = fromLeft ? new Rectangle(0, 0, bandW, ui.H) : new Rectangle(ui.W - bandW, 0, bandW, ui.H);
            var fx = fromLeft ? SpriteEffects.None : SpriteEffects.FlipHorizontally;
            ui.Sb.Draw(sideTex!, dst, null, new Color(195, 14, 18) * (hurt * MathF.Min(1f, MathF.Abs(hurtSide) * 1.3f) * 0.62f * viewScale), 0f, Vector2.Zero, fx, 0f);
        }

        // 5. Brief crimson flash on heavy impact
        if (hurt > 0.30f)
            ui.Rect(all, new Color(175, 12, 14) * ((hurt - 0.30f) * 0.20f * viewScale));

        if (!IsFirstPerson) return;

        int u = Math.Max(1, (int)MathF.Round(ui.H / 360f));
        foreach (var b in blots)
        {
            float age = (realTime - b.At) / BlotLife, a = MathF.Min(1f, (1f - age) * 1.8f);
            int size = (int)(24 * b.Size) * u;
            var r = new Rectangle((int)(b.Pos.X * ui.W) - size / 2, (int)(b.Pos.Y * ui.H + age * 10 * u) - size / 2, size, size);
            ui.Sb.Draw(blotTex!, r, new Rectangle(b.Cell * 24, 0, 24, 24), Color.White * (a * 0.92f));
        }
    }

    // ---------- shots ----------

    List<(string Name, Action<float> Stage)>? fpShots;
    /// Staged shots: the attack key held, so a bow stays drawn through the frames the input is read afresh.
    bool shotHoldsAttack;
    Action<float>? fpStage;
    int fpShot;

    /// The staged first-person frames: each sets the captain before the camera, `t` running 0..1 up to the frame saved.
    List<(string, Action<float>)> FirstPersonShots(Battle b)
    {
        var p = b.Player;
        var own = p.Type;
        b.AddSquad(1, Troops.Get("brevon_fyrd"), 5, new(0, -6.8f), 5, -Vector2.UnitY);
        UnitType Armed(string weapon)
        {
            var t = own.Clone();
            bool ranged = Look.GripOf(weapon) is Grip.Bow or Grip.Crossbow or Grip.Thrown;
            t.Look = t.Look with { Weapon = weapon, Shield = Look.GripOf(weapon) is Grip.Lance or Grip.One ? t.Look.Shield : "none" };
            t.Ammo = ranged ? 20 : 0;
            return t;
        }
        var list = new List<(string, Action<float>)>();
        void Shot(string name, string? weapon, Action<float> act, float look = 0.06f, bool mounted = false)
        {
            UnitType? type = null;
            list.Add((name, t =>
            {
                p.Type = type ??= weapon == null ? own : Armed(weapon);
                shotHoldsAttack = false;
                p.Action = UnitAction.None; p.Charging = false; p.Charge = p.Cooldown = p.CouchBlend = 0; p.Ammo = 20; p.HitFlash = 0; p.BashedAt = -9;
                p.Hp = p.Type.MaxHp;
                p.Horse = mounted ? Troops.Mount("warhorse") : null; p.HorseHp = p.Horse?.Hp ?? 0; p.Speed = 0;
                p.Pos = new(0, mounted ? -13 : -10); p.Vel = Vector2.Zero;
                p.Facing = p.Heading = p.ViewFacing = p.ViewHeading = yaw = MathHelper.PiOver2; pitch = look;
                foreach (var u in b.Units) if (u.Team == 1 && u.Action is UnitAction.Windup or UnitAction.Active) u.Action = UnitAction.None;
                act(t);
            }));
        }
        void Guard(AttackDir d) { p.Action = UnitAction.Block; p.GuardDir = d; }
        void Swing(AttackDir d, float t, float end)
        {
            p.Swing = d;
            if (t < 0.4f) { p.Action = UnitAction.Windup; p.WindupDuration = 0.3f; p.ActionTimer = 0.1f; return; }
            p.Action = UnitAction.Active; p.ActiveDuration = 0.2f; p.SwingProgress = Math.Clamp((t - 0.4f) / 0.6f, 0, 1) * end; p.ActionTimer = 0.2f * (1 - p.SwingProgress);
        }
        Shot("fp-foot-idle", null, _ => { });
        foreach (var d in Enum.GetValues<AttackDir>())
        {
            Shot($"fp-foot-block-{d}".ToLowerInvariant(), null, _ => Guard(d));
            Shot($"fp-foot-coil-{d}".ToLowerInvariant(), null, _ => { p.Swing = d; p.Charging = true; p.Charge = 0.6f; });
            Shot($"fp-foot-swing-{d}".ToLowerInvariant(), null, t => Swing(d, t, 0.55f));
        }
        Shot("fp-foot-bash", null, _ => p.BashedAt = b.Time - 0.08f);
        Shot("fp-foot-down", null, _ => { }, 1.1f);
        Shot("fp-foot-hurt", null, t => { p.Hp = p.Type.MaxHp * 0.2f; p.HitFrom = p.Pos + new Vector2(2, 1); if (t is > 0.85f and < 0.9f) FirstPersonHurt(22); });
        foreach (var w in new[] { "greatsword", "spear", "bow", "crossbow", "javelin" })
        {
            bool ranged = Look.GripOf(w) is Grip.Bow or Grip.Crossbow or Grip.Thrown;
            Shot($"fp-{w}-idle", w, _ => { });
            Shot($"fp-{w}-act", w, t => { if (ranged) { shotHoldsAttack = b.Input.Attack = true; p.Charging = true; p.Charge = MathF.Min(0.88f, t * 0.92f); } else Swing(w == "spear" ? AttackDir.Thrust : AttackDir.Right, t, 0.55f); });
            if (ranged) Shot($"fp-{w}-reload", w, _ => p.Cooldown = 0.8f);
        }
        Shot("fp-mounted", null, _ => { }, 0.12f, true);
        Shot("fp-mounted-swing", null, t => Swing(AttackDir.Right, t, 0.5f), 0.2f, true);
        Shot("fp-lance-couch", "lance", _ => p.CouchBlend = 1, 0.08f, true);
        Shot("fp-mounted-lookdown", null, _ => { }, 0.65f, true);
        Shot("fp-bow-third", "bow", t => { firstPerson = false; shotHoldsAttack = b.Input.Attack = true; p.Charging = true; p.Charge = MathF.Min(0.88f, t * 0.92f); });
        Shot("fp-third", null, _ => firstPerson = false);
        // Archery (fp-archery-*): the foes 30 m off, one draw and loose a frame a step, in each view, on foot and mounted.
        foreach (bool fp in new[] { true, false })
            foreach (bool horse in new[] { false, true })
            {
                string at = $"fp-archery-{(fp ? "first" : "third")}-{(horse ? "mounted" : "foot")}";
                void Far() { foreach (var u in b.Units) if (u.Team == 1 && u.Squad != null) { u.Pos = new(u.Pos.X, p.Pos.Y + 30); u.Vel = Vector2.Zero; } }
                void Pull(float to, float t) { firstPerson = fp; Far(); shotHoldsAttack = b.Input.Attack = true; p.Charging = true; p.Charge = to * MathF.Min(1, t * 1.4f); }
                Shot($"{at}-1-ready", "bow", _ => { firstPerson = fp; Far(); }, 0.02f, horse);
                Shot($"{at}-2-draw", "bow", t => Pull(0.35f, t), 0.02f, horse);
                Shot($"{at}-3-half", "bow", t => Pull(0.65f, t), 0.02f, horse);
                Shot($"{at}-4-full", "bow", t => Pull(0.9f, t), 0.02f, horse);
                Shot($"{at}-5-loose", "bow", t =>
                {
                    if (t < 0.7f) { Pull(0.9f, t); return; }
                    firstPerson = fp; Far(); shotHoldsAttack = b.Input.Attack = false; p.Charging = false; p.Charge = 0;
                    p.Action = UnitAction.Recover; p.ActionTimer = MathF.Max(0.02f, 0.25f - (t - 0.7f) * 0.8f); p.Cooldown = 1.0f - (t - 0.7f) * 0.8f;
                }, 0.02f, horse);
                Shot($"{at}-6-nock", "bow", _ => { firstPerson = fp; Far(); p.Cooldown = 0.6f; }, 0.02f, horse);
            }
        if (Environment.GetEnvironmentVariable("IRONFIELD_FP_ONLY") is { Length: > 0 } only) list.RemoveAll(s => !s.Item1.Contains(only));
        return list;
    }

    // ---------- first-person animation strips for GIF capture (IRONFIELD_SHOTS_FROM=fpanim) ----------

    List<(string Name, int Frames, int Every, Action<float> Stage)>? fpAnimShots;
    int fpAnimShot, fpAnimFrame;

    List<(string Name, int Frames, int Every, Action<float> Stage)> FirstPersonAnimShots(Battle b)
    {
        var p = b.Player;
        var own = p.Type;
        b.AddSquad(1, Troops.Get("brevon_fyrd"), 5, new(0, -6.8f), 5, -Vector2.UnitY);
        UnitType Armed(string weapon)
        {
            var t = own.Clone();
            bool ranged = Look.GripOf(weapon) is Grip.Bow or Grip.Crossbow or Grip.Thrown;
            t.Look = t.Look with { Weapon = weapon, Shield = Look.GripOf(weapon) is Grip.Lance or Grip.One ? t.Look.Shield : "none" };
            t.Ammo = ranged ? 20 : 0;
            return t;
        }
        var list = new List<(string, int, int, Action<float>)>();
        void Clip(string name, string? weapon, int frames, int every, Action<float> act, float look = 0.06f)
        {
            UnitType? type = null;
            list.Add((name, frames, every, s =>
            {
                firstPerson = true;
                p.Type = type ??= weapon == null ? own : Armed(weapon);
                shotHoldsAttack = false;
                p.Action = UnitAction.None; p.Charging = false; p.Charge = p.Cooldown = p.CouchBlend = 0; p.Ammo = 20; p.HitFlash = 0; p.BashedAt = -9;
                p.Hp = p.Type.MaxHp; p.Horse = null; p.Speed = 0;
                p.Pos = new(0, -10); p.Vel = Vector2.Zero;
                p.Facing = p.Heading = p.ViewFacing = p.ViewHeading = yaw = MathHelper.PiOver2; pitch = look;
                foreach (var u in b.Units) if (u.Team == 1) { u.Vel = Vector2.Zero; u.Action = UnitAction.None; u.Cooldown = 9; }
                act(s);
            }));
        }
        void PlayBlow(AttackDir d, float s)
        {
            aimDir = d;
            p.Swing = d;
            if (s < 0.06f) { p.Action = UnitAction.None; }
            else if (s < 0.36f) { p.Action = UnitAction.Windup; p.WindupDuration = 0.30f; p.ActionTimer = 0.36f - s; }
            else if (s < 0.58f) { p.Action = UnitAction.Active; p.ActiveDuration = 0.22f; p.SwingProgress = (s - 0.36f) / 0.22f; p.ActionTimer = 0.58f - s; }
            else if (s < 0.94f) { p.Action = UnitAction.Recover; p.ActionTimer = 0.94f - s; p.SwingProgress = 1f; }
            else { p.Action = UnitAction.None; }
        }
        Clip("fpanim-swing-right", null, 60, 2, s => PlayBlow(AttackDir.Right, s));
        Clip("fpanim-swing-left", null, 60, 2, s => PlayBlow(AttackDir.Left, s));
        Clip("fpanim-swing-overhead", null, 60, 2, s => PlayBlow(AttackDir.Overhead, s));
        Clip("fpanim-greatsword-lr", "greatsword", 114, 3, s => { if (s < 0.95f) PlayBlow(AttackDir.Right, s); else PlayBlow(AttackDir.Left, s - 0.95f); });
        Clip("fpanim-guards", "greatsword", 96, 3, s => { aimDir = s < 0.35f ? AttackDir.Right : s < 0.75f ? AttackDir.Left : s < 1.15f ? AttackDir.Overhead : AttackDir.Thrust; });
        Clip("fpanim-bow-shot", "bow", 96, 3, s =>
        {
            foreach (var u in b.Units) if (u.Team == 1 && u.Squad != null) u.Pos = new(u.Pos.X, p.Pos.Y + 30);
            if (s < 0.12f) { }
            else if (s < 0.95f) { shotHoldsAttack = b.Input.Attack = true; p.Charging = true; p.Charge = Math.Clamp((s - 0.12f) / 0.72f, 0f, 0.92f); }
            else if (s < 1.25f) { p.Action = UnitAction.Recover; p.ActionTimer = MathF.Max(0.02f, 1.25f - s); p.Cooldown = 1.0f - (s - 0.95f); }
            else { p.Cooldown = MathF.Max(0.05f, 0.7f - (s - 1.25f)); }
        }, 0.02f);
        if (Environment.GetEnvironmentVariable("IRONFIELD_FP_ONLY") is { Length: > 0 } only) list.RemoveAll(s => !s.Item1.Contains(only));
        return list;
    }

    bool StepFirstPersonAnimShots()
    {
        if (pendingShot != null) return true;
        if (fpAnimShot >= fpAnimShots!.Count) return false;
        var (name, frames, every, stage) = fpAnimShots[fpAnimShot];
        const int Settle = 20;
        if (fpAnimFrame == 0) { rig.Reset(); stage(0f); }
        float s = MathF.Max(0f, (fpAnimFrame - Settle) / 60f);
        stage(s);
        int k = fpAnimFrame - Settle;
        if (k >= 0 && k % every == 0) pendingShot = $"{name}-{k / every:D3}";
        if (++fpAnimFrame > Settle + frames) { fpAnimShot++; fpAnimFrame = 0; }
        return true;
    }
}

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

    bool FirstPersonAble => use3DPixel && puppet3D != null && quality != Quality.Low && shading != null;
    bool FirstPersonWanted => firstPerson && FirstPersonAble && battle.Player.Active && !battle.Player.Dead && battle.Manned == null && !fieldCommand
        && (ending < 0 || pursuing || shotDir != null);
    bool IsFirstPerson => FirstPersonWanted && fpK > 0.62f && blend < 0.35f;

    /// Change the view and remember it. The HUD says what it is now and how to go back.
    void SetPerspective(bool first)
    {
        if (first && !FirstPersonAble) { hud.PerspectiveNote("FIRST PERSON NEEDS MEDIUM QUALITY AND PIXEL ART (F10)"); return; }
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
            rig.Step(battle.Player, new FpRig.Scene(battle.Time, paused || menuOpen || helpOpen ? 0.0001f : dt, yaw, pitch, Settings.Current.HeadBob, battle.Weather.Rain, hold.Forward, hold.Offset, hold.Shield));
        }
        wounds.RemoveAll(w => realTime - w.At > WoundShown || realTime < w.At);
        blots.RemoveAll(b => realTime - b.At > BlotLife || realTime < b.At);
        hud.Wounds = on ? wounds : null;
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
        puppet3D.DrawFirstPerson(battle.Player, rig, eye, fpRight, fpUp, fpAhead, battle.Time, battle.Riposting, battle.AuraBlade ? AuraColour : null);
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
        if (text.Contains("GUARD BR")) rig.Jolt(new Vector3(0, -1.6f, -1.6f), new Vector3(0, -70, 60) * shake);
        else if (text.StartsWith("PARRY")) rig.Jolt(new Vector3(0, 0.5f, 1.9f), new Vector3(0, -26, 14) * shake); // turned aside: the arms drive out
        else if (text.StartsWith("CHAMBER") || text.StartsWith("BLADE CLASH")) rig.Jolt(new Vector3(0, 0.7f, -2.2f), new Vector3(0, -40, 26) * shake);
        else if (text.StartsWith("BLOCK")) rig.Jolt(new Vector3(0, -0.5f, shield ? -1.9f : -1.4f), new Vector3(0, -22, 10) * shake);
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

    /// A blow got through: the head snaps away from it, the side it came from burns, blood on the lens.
    void FirstPersonHurt(float lost)
    {
        if (!IsFirstPerson) return;
        var p = battle.Player;
        float hard = Math.Clamp(lost / (p.Type.MaxHp * 0.25f), 0.25f, 1), shake = Settings.Current.CameraShake;
        wounds.Add(new Hurt(p.HitFrom, realTime, hard));
        hurtAt = realTime; hurtHard = hard;
        var d = p.Pos - p.HitFrom;
        var f = Forward(yaw);
        float side = d.LengthSquared() < 1e-4f ? 0 : Vector2.Dot(Vector2.Normalize(d), RightOf(f));
        rig.Jolt(new Vector3(side * 0.8f, -0.7f, -0.8f) * hard, new Vector3(side * 70, -60, side * 80) * (hard * shake));
        Splash(2 + (int)(hard * 4));
    }

    // ---------- on the screen ----------

    readonly List<(Vector2 Pos, float Size, int Cell, float At)> blots = new();
    Texture2D? veilTex, blotTex;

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

    /// A dithered veil, clear in the middle, and four blots of blood on one strip, both as art pixels.
    void MakeVeil()
    {
        if (veilTex != null) return;
        const int w = 160, h = 90;
        var px = new Color[w * h];
        int[] bayer = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float u = (x + 0.5f) / w * 2 - 1, v = (y + 0.5f) / h * 2 - 1;
                float k = Math.Clamp((MathF.Sqrt(u * u * 0.8f + v * v * 0.9f) - 0.72f) / 0.55f, 0, 1);
                float q = MathF.Floor(k * k * 6 + (bayer[(y & 3) * 4 + (x & 3)] + 0.5f) / 16) / 6;
                px[y * w + x] = Color.White * MathF.Min(1, q);
            }
        veilTex = new Texture2D(GraphicsDevice, w, h);
        veilTex.SetData(px);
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

    void DrawFirstPersonOverlay(Ui ui)
    {
        if (!IsFirstPerson || Overlay) return;
        MakeVeil();
        var p = battle.Player;
        var all = new Rectangle(0, 0, ui.W, ui.H);
        float hurt = Math.Clamp(1 - (realTime - hurtAt) / 0.55f, 0, 1) * hurtHard;
        float low = Math.Clamp(1 - p.Hp / (p.Type.MaxHp * 0.35f), 0, 1);
        if (low > 0) { float beat = (realTime % 0.95f) / 0.95f; low *= 0.40f + 0.28f * MathF.Max(MathF.Exp(-beat * 9), 0.7f * MathF.Exp(-MathF.Abs(beat - 0.24f) * 16)); }
        float red = MathF.Max(hurt * 0.85f, low);
        if (red > 0.01f) ui.Sb.Draw(veilTex!, all, new Color(150, 12, 14) * red);
        float spent = Math.Clamp(1 - p.Stamina / 22, 0, 1) * 0.35f;
        if (spent > 0.02f) ui.Sb.Draw(veilTex!, all, Color.Black * spent);
        int u = Math.Max(1, (int)MathF.Round(ui.H / 360f));
        foreach (var b in blots)
        {
            float age = (realTime - b.At) / BlotLife, a = MathF.Min(1, (1 - age) * 1.8f);
            int size = (int)(24 * b.Size) * u;
            var r = new Rectangle((int)(b.Pos.X * ui.W) - size / 2, (int)(b.Pos.Y * ui.H + age * 10 * u) - size / 2, size, size);
            ui.Sb.Draw(blotTex!, r, new Rectangle(b.Cell * 24, 0, 24, 24), Color.White * (a * 0.9f));
        }
    }

    // ---------- shots ----------

    List<(string Name, Action<float> Stage)>? fpShots;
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
            Shot($"fp-{w}-act", w, t => { if (ranged) { p.Charging = true; p.Charge = t * 0.9f; } else Swing(w == "spear" ? AttackDir.Thrust : AttackDir.Right, t, 0.55f); });
            if (ranged) Shot($"fp-{w}-reload", w, _ => p.Cooldown = 0.8f);
        }
        Shot("fp-mounted", null, _ => { }, 0.12f, true);
        Shot("fp-mounted-swing", null, t => Swing(AttackDir.Right, t, 0.5f), 0.2f, true);
        Shot("fp-lance-couch", "lance", _ => p.CouchBlend = 1, 0.08f, true);
        Shot("fp-mounted-lookdown", null, _ => { }, 0.65f, true);
        Shot("fp-third", null, _ => firstPerson = false);
        return list;
    }
}

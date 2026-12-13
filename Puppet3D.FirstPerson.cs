using Microsoft.Xna.Framework;

namespace Ironfield;

/// The captain's arms and what they hold, drawn before the eye (first person). Where they are is the rig's (FpRig.cs).
sealed partial class Puppet3D
{
    /// Where the reins are held (world), set for the captain's own horse in first person.
    public Vector3? FpRein;
    Vector3 bit;
    const float FpBlade = 0.88f, FpShield = 0.74f;
    readonly Vector3[] fpTrail = new Vector3[20];
    readonly float[] fpTrailAt = new float[10];
    int fpTrailN;

    /// The weapon as the rig needs to know it: where the other hand goes (scaled to the 1P blade), and whether a shield is carried.
    public (bool Forward, float Offset, bool Shield) FpHold(Unit u)
    {
        var look = u.Type.Look;
        var lm = kit.Resolve(look);
        var grip = Look.GripOf(look.Weapon);
        float off = lm.OffHandOffset * (grip == Grip.Lance ? 1f : FpBlade);
        return (lm.OffHandForward && grip == Grip.Pole, off,
            u.HasShield && lm.HasShield && grip is Grip.One or Grip.Lance or Grip.Pole);
    }

    /// `aura`: the lit blade's colour, or null. `fireWarmth`: 0..1 warm firelight glint on the steel edge.
    public void DrawFirstPerson(Unit u, FpRig rig, Vector3 eye, Vector3 camRight, Vector3 camUp, Vector3 ahead, float now, bool riposte, Color? aura, float fireWarmth = 0f)
    {
        if (!u.Active || u.Dead) return;
        var look = ExactLook ? u.Type.Look : Variety.Of(u);
        var lm = kit.Resolve(look);
        var pPhys = Physique.Of(look);
        float shX = (look.Woman ? 0.184f : 0.208f) * pPhys.Breadth;
        float armRad = (look.Woman ? 0.70f : 0.85f) * (1f + (pPhys.Heft - 1f) * 0.8f);
        Color tint = u.HitFlash > 0 ? new Color(255, 196, 186) : Color.White;
        if (u.Poison > 0 && u.HitFlash <= 0) tint = Color.Lerp(tint, new Color(150, 230, 110), 0.4f);
        UnitMatTable.Fill(u.Palette, look.Visage, u.Coat, false, tint, palCols, look.Face, Colours);
        UnitMatTable.Dress(u, tint, palCols);
        palDirty = true;

        Vector3 Pt(Vector3 v) => camRight * v.X + camUp * v.Y + ahead * v.Z;
        Vector3 Way(Vector3 v) => Vector3.Normalize(Pt(v));
        WorldFrame(eye);

        var grip = Look.GripOf(look.Weapon);
        var hold = FpHold(u);
        bool bow = grip == Grip.Bow, two = grip is Grip.Two || grip is Grip.Pole or Grip.Lance && !u.HasShield;
        bool shield = hold.Shield;
        bool swinging = u.Charging || u.Action is UnitAction.Windup or UnitAction.Active or UnitAction.Recover or UnitAction.Block;

        // Real anatomical shoulders anchored to the player's skeleton (ribcage yaw + bounded clavicle glide; never detached forward!).
        float torsoYaw = FpRig.TorsoYawDeg(grip, two, swinging, rig.Hand.X);
        Vector3 handCam = rig.Hand, dirCam = rig.Dir, offCam = rig.Off;
        Vector3 shR = FpRig.ShoulderSocket(1, shX, torsoYaw, handCam);
        Vector3 shL = FpRig.ShoulderSocket(-1, shX, torsoYaw, offCam);
        if (two && !bow && grip != Grip.Crossbow && grip != Grip.Thrown)
        {
            float signedOff = hold.Forward ? MathF.Max(0.16f, hold.Offset) : -MathF.Max(0.16f, hold.Offset);
            FpRig.SolveTwoHand(shR, shL, ref handCam, ref dirCam, signedOff, out offCam);
        }
        else if (grip == Grip.Crossbow)
        {
            float xOff = Math.Clamp(Vector3.Dot(offCam - handCam, dirCam), 0.10f, 0.30f);
            FpRig.SolveTwoHand(shR, shL, ref handCam, ref dirCam, xOff, out offCam);
        }
        else
        {
            handCam = FpRig.ClampReach(shR, handCam);
            offCam = FpRig.ClampReach(shL, offCam);
        }

        (Vector3 El, Vector3 Hand) DrawFpArm(int side, Vector3 shCam, Vector3 handPos, Vector3 wristCam, Vector3 poleCam, float girth = 1f)
        {
            Vector3 s = Pt(shCam), h = Pt(handPos), e = Elbow(s, ref h, Pt(poleCam));
            Vector3 uarmFwd = h - e;
            if (uarmFwd.LengthSquared() < 1e-4f) uarmFwd = ahead;
            EmitBone(lm.UArm, s, e, uarmFwd, armRad * girth, lm.LimbPat);
            EmitBone(lm.FArm, e, h, Pt(wristCam), armRad * girth, lm.LimbPat);
            return (e, h);
        }

        Vector3 rightPole = bow ? new Vector3(0.85f, -0.18f, -0.22f)
            : grip == Grip.Thrown ? new Vector3(0.76f, -0.16f, -0.16f)
            : u.CouchBlend > 0.3f ? new Vector3(0.55f, -0.18f, -0.45f)
            : new Vector3(0.62f, -0.68f, -0.04f);
        Vector3 leftPole = bow ? new Vector3(-0.78f, -0.34f, 0.06f)
            : new Vector3(-0.62f, -0.68f, -0.04f);

        // ---- the weapon hand ----
        bool thrownAway = grip == Grip.Thrown && !rig.Loaded;
        // Subtly stain the weapon forearm/gauntlet with battle blood as rig.Blood rises
        Vector3 savedHandMat = palCols[10], savedArmMat = palCols[5];
        if (rig.Blood > 0.12f)
        {
            float armGore = Math.Clamp((rig.Blood - 0.12f) * 0.42f, 0f, 0.36f);
            var crimson = new Vector3(0.42f, 0.06f, 0.05f);
            palCols[10] = Vector3.Lerp(savedHandMat, crimson, armGore);
            palCols[5] = Vector3.Lerp(savedArmMat, crimson, armGore * 0.65f);
        }
        var (_, hilt) = DrawFpArm(1, shR, handCam, bow || grip == Grip.Crossbow ? Vector3.UnitY : rig.Edge, rightPole, bow ? 0.68f : 0.92f);
        palCols[10] = savedHandMat; palCols[5] = savedArmMat;
        Vector3 line = Way(dirCam), edge = Way(rig.Edge);
        if (lm.Weapon.Length > 0 && !bow && !thrownAway)
        {
            if (grip == Grip.Crossbow) EmitWeapon(lm.Weapon, hilt - line * 0.02f, line, camRight, lm.WeaponEdgeZ);
            else
            {
                // Firelight flicker, lit-blade aura, and open riposte gleam on the steel; blood stains the upper blade/tip (keeping the guard gleaming steel).
                Vector3 steel = palCols[4], iron = palCols[5];
                if (fireWarmth > 0.05f)
                {
                    float flick = 0.75f + 0.25f * MathF.Sin(now * 13.7f) * MathF.Cos(now * 7.3f);
                    palCols[4] = Vector3.Lerp(palCols[4], new Vector3(1.18f, 0.66f, 0.24f), fireWarmth * flick * 0.42f);
                }
                if (aura is Color a) { palCols[4] = Vector3.Lerp(palCols[4], a.ToVector3() * 1.25f, 0.65f); palCols[5] = Vector3.Lerp(palCols[5], a.ToVector3(), 0.5f); }
                else if (riposte) palCols[4] = Vector3.Lerp(palCols[4], new Vector3(1.0f, 0.90f, 0.52f), 0.4f + 0.2f * MathF.Sin(now * 22));
                float thick = grip is Grip.Lance ? 0.8f : grip is Grip.Two ? 0.72f : 0.78f;
                float sy = grip == Grip.Lance ? 1f : FpBlade;
                // Weapons.Place already seats Y=0 at the exact grip/balance point; only lances extend further back past the vamplate.
                Vector3 gripPos = grip == Grip.Lance ? hilt - line * 0.44f : hilt;
                float blood = Math.Clamp(rig.Blood, 0f, 1f);
                if (blood > 0.08f)
                    EmitBloodyWeapon(lm.Weapon, gripPos, line, edge, lm.WeaponEdgeZ, thick, sy, thick, blood);
                else
                    EmitWeapon(lm.Weapon, gripPos, line, edge, lm.WeaponEdgeZ, thick, sy, thick);
                palCols[4] = steel; palCols[5] = iron;
            }
        }
        if (grip is Grip.One or Grip.Two or Grip.Pole) BladeTrail(u, hilt, line, lm.BladeReach * FpBlade, now, aura);

        // ---- the other hand ----
        if (bow)
        {
            var (_, at) = DrawFpArm(-1, shL, offCam, new Vector3(-1f, 0.15f, 0f), leftPole, 0.84f);
            float draw = rig.Loaded ? Math.Clamp(rig.Draw, 0f, 1f) : 0f;
            Vector3 up = Way(new Vector3(rig.Cant, 1f, 0f)), rt = Way(new Vector3(1f, -rig.Cant, 0f));
            var mesh = lm.Weapon.Length > 0 ? lm.Weapon : kit.Bow;
            // KCD2-style upright bow held forward on the left arm: vertical stave just right of centre, arrow sighted straight down the shaft.
            const float tall = 0.64f;
            EmitBentBow(Unstrung(mesh), at, rt, up, ahead, 0.46f, tall, 0.46f, draw);

            // Arrow rests on the left knuckle shelf over the bow gauntlet, running straight from under the right eye into the sightline.
            Vector3 shelf = at + up * 0.042f - rt * 0.018f;
            Vector3 nock = hilt + Pt(new Vector3(-0.010f, 0.012f, 0.04f));
            float tipY = 0.68f * tall * BowSpan(mesh) * (1f - 0.07f * draw), tipBack = 0.085f + 0.075f * draw;
            Vector3 strMid = rig.Loaded ? nock : at - ahead * tipBack;
            foreach (float end in new[] { -tipY, tipY })
                Cord(at + up * end - ahead * tipBack, strMid, 0.0012f, new Vector3(0.84f, 0.80f, 0.68f));
            if (rig.Loaded && kit.Arrow.Length > 0)
            {
                var arrowVec = shelf - nock;
                float spanLen = arrowVec.Length();
                var arrowDir = spanLen > 1e-4f ? arrowVec / spanLen : ahead;
                float arrowLenScale = Math.Clamp((spanLen + 0.105f) / 0.76f, 0.52f, 1.15f);
                EmitWeapon(kit.Arrow, nock, arrowDir, up, false, 0.36f, arrowLenScale, 0.36f);
            }
        }
        else if (two || grip == Grip.Crossbow) DrawFpArm(-1, shL, offCam, dirCam, leftPole, 0.90f);
        else if (shield) Buckler(u, lm, rig, (wristCam) => DrawFpArm(-1, shL, offCam, wristCam, leftPole, 0.92f), Way);
        else if (u.Mounted) DrawFpArm(-1, shL, offCam, Vector3.UnitY, leftPole, 0.90f);
    }

    /// Emit a first-person weapon with realistic tip-and-edge arterial bloodstains while keeping the crossguard and pommel gleaming steel.
    void EmitBloodyWeapon(MeshKit3D.Vert[] part, Vector3 pos, Vector3 dir, Vector3 edgeHint, bool edgeAlongZ, float sx, float sy, float sz, float blood)
    {
        if (part.Length == 0) return;
        if (dir.LengthSquared() < 1e-5f) dir = Vector3.UnitY;
        else dir = Vector3.Normalize(dir);
        var e = edgeHint - dir * Vector3.Dot(edgeHint, dir);
        if (e.LengthSquared() < 1e-4f)
        {
            e = Vector3.Cross(dir, Vector3.UnitY);
            if (e.LengthSquared() < 1e-4f) e = Vector3.UnitX;
        }
        e.Normalize();
        Vector3 rx, fz;
        if (edgeAlongZ) { fz = e; rx = Vector3.Normalize(Vector3.Cross(dir, fz)); }
        else { rx = e; fz = Vector3.Normalize(Vector3.Cross(rx, dir)); }

        int len = part.Length;
        verts.Reserve(len);
        var dst = verts.A;
        int n = verts.N;
        Vector3 wPos = W(pos);
        Vector3 nR = WDir(rx), nU = WDir(dir), nF = WDir(fz);
        float sRx = scale * sx, sUy = scale * sy, sFz = scale * sz;
        var cols = palCols;
        var patAlpha = PatAlpha;
        var gore = new Vector3(0.36f, 0.022f, 0.018f);
        for (int i = 0; i < len; i++)
        {
            ref readonly var v = ref part[i];
            var wp = wPos + nR * (v.Pos.X * sRx) + nU * (v.Pos.Y * sUy) + nF * (v.Pos.Z * sFz);
            if (ShadowOnly) { dst[n++] = new VertexPNCT(wp, Vector3.Up, Color.White, Vector2.Zero); continue; }
            var wn = nR * v.Norm.X + nU * v.Norm.Y + nF * v.Norm.Z;
            int m = v.MatId;
            var mc = cols[m];
            // Only stain metal past the crossguard (v.Pos.Y > 0.14), heaviest toward the cutting edge and point.
            if ((m == 4 || m == 5) && v.Pos.Y > 0.14f)
            {
                float along = Math.Clamp((v.Pos.Y - 0.14f) / 0.52f, 0f, 1f);
                float streak = 0.62f + 0.38f * MathF.Sin(v.Pos.Y * 19f + v.Pos.X * 37f);
                float k = Math.Clamp(blood * along * streak * 0.92f, 0f, 0.88f);
                mc = Vector3.Lerp(mc, gore, k);
            }
            int cr = (int)(mc.X * v.R); if ((uint)cr > 255u) cr = cr < 0 ? 0 : 255;
            int cg = (int)(mc.Y * v.G); if ((uint)cg > 255u) cg = cg < 0 ? 0 : 255;
            int cb = (int)(mc.Z * v.B); if ((uint)cb > 255u) cb = cb < 0 ? 0 : 255;
            uint packed = (uint)(cr | (cg << 8) | (cb << 16) | (patAlpha[m] << 24));
            dst[n++] = new VertexPNCT(wp, wn, new Color { PackedValue = packed }, new Vector2(v.U, v.V));
        }
        verts.N = n;
    }

    /// Emit a bow mesh with physically flexing upper & lower limbs pulled backward along `-fz` by `draw` (0..1).
    void EmitBentBow(MeshKit3D.Vert[] bow, Vector3 pos, Vector3 rx, Vector3 uy, Vector3 fz, float sx, float sy, float sz, float draw)
    {
        if (draw <= 0.01f || bow.Length == 0) { EmitLocal(bow, pos, rx, uy, fz, sx, sy, sz); return; }
        int len = bow.Length;
        verts.Reserve(len);
        var dst = verts.A;
        int n = verts.N;
        Vector3 wPos = W(pos);
        Vector3 nR = WDir(rx), nU = WDir(uy), nF = WDir(fz);
        float sRx = scale * sx, sUy = scale * sy, sFz = scale * sz;
        var cols = palCols;
        var patAlpha = PatAlpha;
        for (int i = 0; i < len; i++)
        {
            ref readonly var v = ref bow[i];
            float y = v.Pos.Y, ay = MathF.Abs(y);
            float flex = ay > 0.08f ? (ay - 0.08f) * (ay - 0.08f) : 0f;
            float vx = v.Pos.X;
            float vy = y - MathF.Sign(y) * flex * 0.18f * draw;
            float vz = v.Pos.Z - flex * 0.34f * draw;
            var wp = wPos + nR * (vx * sRx) + nU * (vy * sUy) + nF * (vz * sFz);
            if (ShadowOnly)
            {
                dst[n++] = new VertexPNCT(wp, Vector3.Up, Color.White, Vector2.Zero);
                continue;
            }
            var wn = nR * v.Norm.X + nU * v.Norm.Y + nF * v.Norm.Z;
            int m = v.MatId;
            ref readonly var mc = ref cols[m];
            int cr = (int)(mc.X * v.R); if ((uint)cr > 255u) cr = cr < 0 ? 0 : 255;
            int cg = (int)(mc.Y * v.G); if ((uint)cg > 255u) cg = cg < 0 ? 0 : 255;
            int cb = (int)(mc.Z * v.B); if ((uint)cb > 255u) cb = cb < 0 ? 0 : 255;
            uint packed = (uint)(cr | (cg << 8) | (cb << 16) | (patAlpha[m] << 24));
            dst[n++] = new VertexPNCT(wp, wn, new Color { PackedValue = packed }, new Vector2(v.U, v.V));
        }
        verts.N = n;
    }

    readonly Dictionary<MeshKit3D.Vert[], MeshKit3D.Vert[]> unstrung = new();

    /// A bow without its string (the one long straight piece behind the grip): in first person the string is drawn to the hand.
    readonly Dictionary<MeshKit3D.Vert[], float> bowSpans = new(ReferenceEqualityComparer.Instance);

    /// How long this bow is against the one the string's ends were measured on (0.7 m above the hand).
    float BowSpan(MeshKit3D.Vert[] bow)
    {
        if (!bowSpans.TryGetValue(bow, out float span)) bowSpans[bow] = span = bow.Length == 0 ? 1 : bow.Max(v => v.Pos.Y) / 0.7f;
        return span;
    }

    MeshKit3D.Vert[] Unstrung(MeshKit3D.Vert[] bow)
    {
        if (unstrung.TryGetValue(bow, out var got)) return got;
        var keep = new List<MeshKit3D.Vert>(bow.Length);
        for (int i = 0; i + 2 < bow.Length; i += 3)
        {
            Vector3 a = bow[i].Pos, b = bow[i + 1].Pos, c = bow[i + 2].Pos;
            float tall = MathF.Max(a.Y, MathF.Max(b.Y, c.Y)) - MathF.Min(a.Y, MathF.Min(b.Y, c.Y)), front = MathF.Max(a.Z, MathF.Max(b.Z, c.Z));
            if (!(tall > 0.7f && front < -0.12f)) { keep.Add(bow[i]); keep.Add(bow[i + 1]); keep.Add(bow[i + 2]); }
        }
        return unstrung[bow] = keep.ToArray();
    }

    /// The shield strapped cleanly along the left forearm, seen from behind.
    void Buckler(Unit u, MeshKit3D.LookMeshes lm, FpRig rig, Func<Vector3, (Vector3 El, Vector3 Hand)> arm, Func<Vector3, Vector3> way)
    {
        var t = rig.Shield;
        Vector3 TurnedCam(Vector3 v) => RotY(RotX(RotZ(v, t.Z), t.Y), -t.X);
        var (el, hand) = arm(TurnedCam(Vector3.UnitZ));
        Vector3 rx = way(TurnedCam(Vector3.UnitX)), uy = way(TurnedCam(Vector3.UnitY)), fz = way(TurnedCam(Vector3.UnitZ));
        // Anchor the shield along the wrist/upper-forearm instead of dangling off the fingertips.
        var at = Vector3.Lerp(hand, el, 0.16f) + fz * 0.055f;
        float wear = u.ShieldMaxHp > 0f ? 1f - Math.Clamp(u.ShieldHp / u.ShieldMaxHp, 0f, 1f) : 0f;
        Vector3 savedWood = palCols[6];
        if (wear > 0.1f) palCols[6] = Vector3.Lerp(savedWood, new Vector3(0.24f, 0.18f, 0.12f), wear * 0.45f);
        EmitLocal(lm.Shield, at, rx, uy, fz, FpShield, FpShield, 0.7f, MeshKit3D.PatWoodPlank);
        palCols[6] = savedWood;
        // Visible splintered wood cracks across the back boards as shield durability wears down
        if (wear > 0.30f)
        {
            var crackCol = new Vector3(0.09f, 0.06f, 0.04f);
            var back = at - fz * 0.018f;
            Cord(back + rx * 0.04f + uy * 0.14f, back - rx * 0.09f + uy * 0.02f, 0.006f, crackCol);
            Cord(back - rx * 0.09f + uy * 0.02f, back - rx * 0.02f - uy * 0.12f, 0.005f, crackCol);
            if (wear > 0.62f)
            {
                Cord(back - rx * 0.11f + uy * 0.15f, back + rx * 0.08f + uy * 0.06f, 0.007f, crackCol);
                Cord(back + rx * 0.08f + uy * 0.06f, back + rx * 0.13f - uy * 0.10f, 0.006f, crackCol);
            }
        }
        // Enarmes (leather straps) wrapping around the real forearm/wrist.
        var leather = palCols[13];
        var armMid = Vector3.Lerp(hand, el, 0.32f);
        foreach (var (y, wrap) in new[] { (0.06f, hand), (-0.08f, armMid) })
        {
            var a = at + uy * y - fz * 0.005f;
            var backArm = wrap - fz * 0.022f;
            Cord(a - rx * 0.095f, backArm, 0.013f, leather);
            Cord(backArm, a + rx * 0.095f, 0.013f, leather);
        }
        int stuck = Math.Min(u.StuckArrows, 4);
        for (int i = 0; i < stuck && kit.Arrow.Length > 0; i++)
        {
            // The heads come through the boards toward you.
            var p = at + rx * ((i % 2 - 0.5f) * 0.18f) + uy * ((i / 2 - 0.4f) * 0.2f);
            EmitDir(kit.Arrow, p + fz * 0.50f, -fz + rx * (0.10f * (i - 1)), 0.7f, 0.85f, 0.7f);
        }
    }

    /// A ribbon of steel behind the blade while it cuts: the last places it was, thinning to nothing.
    void BladeTrail(Unit u, Vector3 hilt, Vector3 line, float reach, float now, Color? aura)
    {
        if (fpTrailN > 0 && (now < fpTrailAt[0] || now - fpTrailAt[0] > 0.2f)) fpTrailN = 0;
        bool cut = u.Action == UnitAction.Active && u.SwingProgress > 0.04f;
        if (!cut && u.Action != UnitAction.Recover) { fpTrailN = 0; return; }
        if (cut && (fpTrailN == 0 || now > fpTrailAt[0]))
        {
            fpTrailN = Math.Min(fpTrailN + 1, fpTrailAt.Length);
            for (int i = fpTrailN - 1; i > 0; i--) { fpTrailAt[i] = fpTrailAt[i - 1]; fpTrail[i * 2] = fpTrail[i * 2 - 2]; fpTrail[i * 2 + 1] = fpTrail[i * 2 - 1]; }
            fpTrailAt[0] = now; fpTrail[0] = hilt + line * (reach * 0.76f); fpTrail[1] = hilt + line * reach;
        }
        const float life = 0.085f;
        var n = Vector3.Normalize(-World.SunDir + Vector3.UnitY * 0.35f);
        Vector3 bright = aura is Color a ? Vector3.Lerp(a.ToVector3(), Vector3.One, 0.45f) : new Vector3(0.94f, 0.97f, 1);
        for (int i = 1; i < fpTrailN; i++)
        {
            float k0 = 1 - (now - fpTrailAt[i - 1]) / life, k1 = 1 - (now - fpTrailAt[i]) / life;
            if (k1 <= 0) break;
            Vector3 A(int j, float k) => Vector3.Lerp(fpTrail[j * 2 + 1], fpTrail[j * 2], Math.Clamp(k, 0, 1));
            Quad(fpTrail[i * 2 - 1], A(i - 1, k0), fpTrail[i * 2 + 1], A(i, k1), n, bright * (0.65f + 0.35f * k0), 15);
        }
    }

    void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n, Vector3 rgb, byte alpha = 0)
    {
        var col = new Color(rgb.X, rgb.Y, rgb.Z) { A = alpha };
        Vector3 wa = W(a), wb = W(b), wc = W(c), wd = W(d);
        verts.Reserve(6);
        n = Vector3.Normalize(n + Vector3.UnitY * 1.5f); // a thin thing takes the light of the sky
        foreach (var p in new[] { wa, wb, wc, wc, wb, wd }) verts.Add(new VertexPNCT(p, n, col, Vector2.Zero));
    }

    /// A thin strip of leather or cord between two points (two crossed faces).
    void Cord(Vector3 a, Vector3 b, float half, Vector3 rgb)
    {
        var d = b - a;
        if (d.LengthSquared() < 1e-6f) return;
        d.Normalize();
        var x = Vector3.Cross(d, MathF.Abs(d.Y) > 0.9f ? Vector3.UnitX : Vector3.UnitY); x.Normalize();
        var y = Vector3.Cross(d, x);
        Quad(a - x * half, a + x * half, b - x * half, b + x * half, y, rgb);
        Quad(a - y * half, a + y * half, b - y * half, b + y * half, x, rgb);
    }

    /// The reins of the captain's own horse, from the bit to his hand (world space).
    void Reins(Unit u)
    {
        if (FpRein is not Vector3 hand || u.Horse!.Beast) return;
        var side = new Vector3(-MathF.Sin(u.ViewHeading), 0, MathF.Cos(u.ViewHeading));
        var at = bit;
        WorldFrame(Vector3.Zero);
        foreach (float s in new[] { -1f, 1f })
        {
            Vector3 from = at + side * (s * 0.10f), prev = from;
            for (int i = 1; i <= 5; i++)
            {
                float t = i / 5f;
                var p = Vector3.Lerp(from, hand, t) + side * (s * 0.13f * MathF.Sin(t * MathF.PI)) - new Vector3(0, 0.07f * MathF.Sin(t * MathF.PI), 0);
                Cord(prev, p, 0.011f, palCols[13]);
                prev = p;
            }
        }
    }
}

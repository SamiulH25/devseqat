using Microsoft.Xna.Framework;

namespace Ironfield;

/// The captain's arms and what they hold, drawn before the eye (first person). Where they are is the rig's (FpRig.cs).
sealed partial class Puppet3D
{
    /// Where the reins are held (world), set for the captain's own horse in first person.
    public Vector3? FpRein;
    Vector3 bit;
    const float FpBlade = 0.88f, FpShield = 0.74f, FpElbowFrom = 0.06f;
    readonly Vector3[] fpTrail = new Vector3[20];
    readonly float[] fpTrailAt = new float[10];
    int fpTrailN;

    /// The weapon as the rig needs to know it: where the other hand goes, and whether a shield is carried.
    public (bool Forward, float Offset, bool Shield) FpHold(Unit u)
    {
        var look = u.Type.Look;
        var lm = kit.Resolve(look);
        var grip = Look.GripOf(look.Weapon);
        return (lm.OffHandForward && grip == Grip.Pole, lm.OffHandOffset,
            u.HasShield && lm.HasShield && grip is Grip.One or Grip.Lance or Grip.Pole && u.HasShield && lm.HasShield);
    }

    /// `aura`: the lit blade's colour, or null.
    public void DrawFirstPerson(Unit u, FpRig rig, Vector3 eye, Vector3 camRight, Vector3 camUp, Vector3 ahead, float now, bool riposte, Color? aura)
    {
        if (!u.Active || u.Dead) return;
        var look = ExactLook ? u.Type.Look : Variety.Of(u);
        var lm = kit.Resolve(look);
        Color tint = u.HitFlash > 0 ? new Color(255, 196, 186) : Color.White;
        if (u.Poison > 0 && u.HitFlash <= 0) tint = Color.Lerp(tint, new Color(150, 230, 110), 0.4f);
        UnitMatTable.Fill(u.Palette, look.Visage, u.Coat, false, tint, palCols, look.Face, Colours);
        UnitMatTable.Dress(u, tint, palCols);
        palDirty = true;

        Vector3 Pt(Vector3 v) => camRight * v.X + camUp * v.Y + ahead * v.Z;
        Vector3 Way(Vector3 v) => Vector3.Normalize(Pt(v));
        WorldFrame(eye);

        var grip = Look.GripOf(look.Weapon);
        bool bow = grip == Grip.Bow, two = grip is Grip.Two || grip is Grip.Pole or Grip.Lance && !u.HasShield;
        bool shield = FpHold(u).Shield;

        void Arm(int side, Vector3 hand, Vector3 wrist)
        {
            // The shoulder goes a little with the hand, so a long reach never pulls the hand off the hilt.
            var sh = new Vector3(side * 0.25f, -0.40f, -0.08f);
            var need = hand - sh;
            float most = (UpperArm + Forearm) * 0.985f;
            if (need.Length() > most) sh = hand - Vector3.Normalize(need) * most;
            Vector3 h = Pt(hand), s = Pt(sh), e = Elbow(s, ref h, Pt(new Vector3(side * 0.55f, -0.75f, FpElbowFrom)));
            EmitBone(lm.UArm, s, e, ahead, ArmRadial, lm.LimbPat);
            EmitBone(lm.FArm, e, h, Pt(wrist), ArmRadial, lm.LimbPat);
        }

        // ---- the weapon hand ----
        bool thrownAway = grip == Grip.Thrown && !rig.Loaded;
        // With a drawn bow the draw hand sits back at the cheek beside the eye (off-screen, like KCD2) so it never blocks the sightline.
        if (!bow || rig.Draw < 0.18f) Arm(1, rig.Hand, rig.Edge);
        Vector3 hilt = Pt(rig.Hand), line = Way(rig.Dir), edge = Way(rig.Edge);
        if (lm.Weapon.Length > 0 && !bow && !thrownAway)
        {
            if (grip == Grip.Crossbow) EmitWeapon(lm.Weapon, hilt - line * 0.06f, line, camRight, lm.WeaponEdgeZ);
            else
            {
                // Steel takes the blood, and the light of a lit blade or an open riposte.
                Vector3 steel = palCols[4], iron = palCols[5];
                float red = Math.Clamp(rig.Blood, 0, 1) * 0.72f;
                var gore = new Vector3(0.50f, 0.05f, 0.04f);
                palCols[4] = Vector3.Lerp(steel, gore, red); palCols[5] = Vector3.Lerp(iron, gore * 0.8f, red);
                if (aura is Color a) { palCols[4] = Vector3.Lerp(palCols[4], a.ToVector3() * 1.25f, 0.65f); palCols[5] = Vector3.Lerp(palCols[5], a.ToVector3(), 0.5f); }
                else if (riposte) palCols[4] = Vector3.Lerp(palCols[4], new Vector3(1.0f, 0.90f, 0.52f), 0.4f + 0.2f * MathF.Sin(now * 22));
                float thick = grip is Grip.Lance ? 0.8f : grip is Grip.Two ? 0.72f : 0.78f;
                EmitWeapon(lm.Weapon, hilt - line * (grip == Grip.Lance ? 0.44f : 0.02f), line, edge, lm.WeaponEdgeZ, thick, grip == Grip.Lance ? 1 : FpBlade, thick);
                palCols[4] = steel; palCols[5] = iron;
            }
        }
        if (grip is Grip.One or Grip.Two or Grip.Pole) BladeTrail(u, hilt, line, lm.BladeReach * FpBlade, now, aura);

        // ---- the other hand ----
        if (bow)
        {
            Arm(-1, rig.Off, Vector3.UnitY);
            Vector3 at = Pt(rig.Off);
            float draw = rig.Loaded ? Math.Clamp(rig.Draw, 0f, 1f) : 0f;
            // KCD2-style slim, nearly vertical warbow stave: gentle 12-deg cant at idle straightening to ~3 deg at full draw.
            float cant = MathHelper.Lerp(0.20f, 0.04f, Math.Clamp(draw * 1.8f, 0f, 1f));
            Vector3 up = Way(new Vector3(cant, 1f, 0f)), rt = Way(new Vector3(1f, -cant, 0f));
            var mesh = lm.Weapon.Length > 0 ? lm.Weapon : kit.Bow;
            EmitBentBow(Unstrung(mesh), at, rt, up, ahead, 0.52f, 0.82f, 0.54f, draw);

            // Arrow shelf sits cleanly on the right side of the bow grip; nock pulls smoothly back toward the lower-right cheek
            // so at full draw you sight straight down the wooden arrow shaft directly at the center reticle!
            Vector3 shelf = at + up * 0.024f + rt * 0.022f;
            Vector3 nockLocal = Vector3.Lerp(rig.Off + new Vector3(0.055f, -0.02f, -0.14f), new Vector3(0.052f, -0.138f, 0.17f), Ease.Out(draw));
            Vector3 nock = Pt(nockLocal);

            // Bowstring connects the flexed upper/lower tips cleanly to the nock (at idle/release, taut behind the stave).
            float tipY = 0.56f * BowSpan(mesh) * (1f - 0.07f * draw);
            float tipBack = 0.10f + 0.09f * draw;
            Vector3 strMid = draw > 0.02f ? nock : at - ahead * 0.10f;
            if (draw < 0.75f) // near full draw the string is back beside the eye, out of the center lens
                foreach (float end in new[] { -tipY, tipY })
                    Cord(at + up * end - ahead * tipBack, strMid, 0.0016f, new Vector3(0.84f, 0.80f, 0.68f));

            if (rig.Loaded && kit.Arrow.Length > 0)
            {
                Vector3 to = Vector3.Normalize(shelf - nock);
                // Place the arrow so its shaft runs straight from the lower-right draw point right across the bow shelf toward the reticle!
                EmitWeapon(kit.Arrow, nock, to, up, false, 0.72f, 0.92f, 0.72f);
            }
        }
        else if (two || grip == Grip.Crossbow) Arm(-1, rig.Off, rig.Dir);
        else if (shield) Buckler(u, lm, rig, Arm, Pt, Way);
        else if (u.Mounted) Arm(-1, rig.Off, Vector3.UnitY);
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

    /// The shield on his arm, seen from behind.
    void Buckler(Unit u, MeshKit3D.LookMeshes lm, FpRig rig, Action<int, Vector3, Vector3> arm, Func<Vector3, Vector3> pt, Func<Vector3, Vector3> way)
    {
        arm(-1, rig.Off, Vector3.UnitY);
        var t = rig.Shield;
        Vector3 Turned(Vector3 v) => way(RotY(RotX(RotZ(v, t.Z), t.Y), -t.X));
        Vector3 rx = Turned(Vector3.UnitX), uy = Turned(Vector3.UnitY), fz = Turned(Vector3.UnitZ);
        var at = pt(rig.Off) + fz * 0.05f;
        EmitLocal(lm.Shield, at, rx, uy, fz, FpShield, FpShield, 0.7f, MeshKit3D.PatWoodPlank);
        // The straps his arm goes through.
        var leather = palCols[13];
        foreach (float y in new[] { -0.07f, 0.07f })
        {
            var a = at + uy * y - fz * 0.005f;
            Cord(a - rx * 0.10f, a - fz * 0.06f, 0.014f, leather);
            Cord(a - fz * 0.06f, a + rx * 0.10f, 0.014f, leather);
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

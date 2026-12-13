using Microsoft.Xna.Framework;

namespace Ironfield;

/// Phase 2 & 3.5 3D articulated rigs for all beasts, brutes, and non-horse mounts:
/// Wolf / Dire Wolf / Warg, Bear, Spider, Wyvern, Boar, Harpy, Griffon, Basilisk, Sand Wurm, Werewolf, and Troll/Ogre/Giant Brutes.
sealed partial class Puppet3D
{
    bool DrawBeast3D(Unit u, float ground, Color tint, Look look)
    {
        switch (u.Type.Breed)
        {
            case "boar": DrawBoar3D(u, ground, tint); return true;
            case "harpy": DrawHarpy3D(u, ground + u.Altitude * Scale, tint); return true;
            case "griffon": DrawGriffon3D(u, ground + u.Altitude * Scale, tint); return true;
            case "basilisk": DrawBasilisk3D(u, ground, tint); return true;
            case "wurm": DrawSandWurm3D(u, ground, tint); return true;
            case "werewolf" or "gargoyle": DrawWerewolf3D(u, ground + u.Altitude * Scale, tint); return true;
            case "harrock" or "sodling" or "whinner" or "sallow" or "gorm": DrawRigged3D(u, ground + u.Altitude * Scale, tint); return true;
            case "troll" or "ogre" or "giant" or "golem" or "minotaur": DrawBrute3D(u, ground, tint); return true;
            case "grubber": DrawGrubber3D(u, ground, tint); return true;
        }
        switch (look.Face)
        {
            case "spider": DrawSpider3D(u, ground + u.Altitude * Scale, tint); return true;
            case "bear": DrawBear3D(u, ground, tint); return true;
            case "wyvern": DrawWyvern3D(u, ground + u.Altitude * Scale, tint); return true;
            default: DrawWolfUnit3D(u, ground, tint); return true;
        }
    }

    void DrawWolfUnit3D(Unit u, float ground, Color tint)
    {
        bool alpha = u.Type.Id == "alpha_wolf";
        bool hound = u.Type.Breed == "hound";
        bool dark = u.Type.Size > 1.1f;
        Color coat = alpha ? new Color(235, 238, 246)
            : hound ? new Color(156, 108, 66)
            : dark ? new Color(82, 78, 76)
            : new Color(148, 146, 142);
        Color mane = alpha ? new Color(200, 206, 218) : dark ? new Color(46, 42, 42) : new Color(92, 88, 84);
        UnitMatTable.FillBeast(coat, mane, new Color(42, 36, 34), tint, palCols); palDirty = true;
        float bank = Math.Clamp(MathHelper.WrapAngle(u.Facing - u.ViewFacing) * (8f + 14f * Gait.Of(u, u.DrawVel.Length()).Run), -14f, 14f);
        BeastFrame(u, ground, bank);
        DrawWolfRig();
    }

    /// A wolf in the frame already set: it sinks on its haunches to spring, leaps in with the forelegs reaching and the jaws
    /// driving down, and lands back on its feet.
    float DrawWolfRig()
    {
        var (bob, rock) = Bound();
        float leap = MathF.Sin(MathF.Min(1, bHit) * MathF.PI * 0.75f);
        float y = 0.62f + bob * 0.05f - bWind * 0.15f + leap * 0.13f;
        float z = bHit * 0.42f - bWind * 0.2f;
        float pitch = -rock * 9f + bWind * 5f - leap * 16f + bHit * 6f;
        Vector3 bU = RotX(Vector3.UnitY, pitch), bF = RotX(Vector3.UnitZ, pitch);
        Vector3 On(float x, float up, float ahead) => new Vector3(x, y, z) + bU * up + bF * ahead;
        for (int i = 0; i < 4; i++)
        {
            bool front = i < 2;
            float sd = i % 2 == 0 ? -1 : 1;
            var hip = On(sd * 0.15f, -0.04f, front ? 0.34f : -0.38f);
            var stand = new Vector3(sd * 0.15f, 0.03f, front ? 0.37f : -0.43f);
            // Coiled, the paws stay where they are; in the spring the fores reach for the foe and the hinds trail.
            var reach = front ? hip + new Vector3(sd * 0.02f, -0.3f, 0.46f) : hip + new Vector3(0, -0.5f, -0.22f);
            BeastLeg3(kit.QuadThigh, kit.QuadShank, kit.QuadFoot, hip, stand, QuadPhase(i), 0.13f + 0.1f * bGait.Run, 0.52f, !front, MeshKit3D.PatFur, reach, MathF.Min(1, bHit), 0.75f);
        }
        EmitLocal(kit.WolfBody, On(0, 0, 0), Vector3.UnitX, bU, bF, 1f, 1f, 1f, MeshKit3D.PatFur);
        if (bRider > 0) EmitLocal(kit.WolfTack, On(0, 0, 0), Vector3.UnitX, bU, bF);
        float head = pitch * 0.4f - bWind * 14f + bHit * 24f + rock * 4f + bDead * 18f;
        float look = Math.Clamp(MathHelper.ToDegrees(bTurn) * 0.4f, -26, 26);
        Vector3 hR = RotY(Vector3.UnitX, look), hU = RotY(RotX(Vector3.UnitY, head), look), hF = RotY(RotX(Vector3.UnitZ, head), look);
        EmitLocal(kit.WolfHead, On(0, 0.14f - bWind * 0.06f, 0.40f + bHit * 0.1f), hR, hU, hF, 1f, 1f, 1f, MeshKit3D.PatFur);
        if (Detail == 0)
        {
            float wag = MathF.Sin(bClock * 5.5f + origin.X * 0.1f) * 0.09f;
            EmitBone(kit.WolfTail, On(0, 0.08f, -0.50f), On(wag - bTurn * 0.15f, -0.14f + bGait.Run * 0.28f + bHit * 0.2f + bWind * 0.1f - rock * 0.08f, -0.94f - bGait.Run * 0.18f), Vector3.UnitZ, 1f, MeshKit3D.PatFur);
        }
        return (y + (bRider > 0 ? 0.27f : 0.06f)) * scale; // a rider sits on top of the ruff, not inside the barrel
    }

    /// Set by a screen that draws ridden wolves with the skinned mesh; otherwise the rig stands in.
    public bool SkinnedWargs;

    /// The rider's tier while a beast is being drawn under him (0: a wild one, no tack).
    int bRider;

    /// How big a ridden beast is drawn, and the half width its rider's legs go round (in its own units).
    static float BeastSize(string kind) => kind == "boar" ? 1.68f : kind == "bear" ? 1.62f : kind == "greatbeast" ? 1.75f : 1.32f; // the last: a warg, sized to its Kob
    static float BeastHalf(string kind) => kind == "bear" ? 0.37f : kind == "boar" ? 0.34f : kind == "greatbeast" ? 0.46f : 0.19f;

    /// A ridden beast (warg, war boar, war bear): the creature's own rig under a rider. Returns the saddle lift in metres.
    float DrawBeastMount3D(Unit u, float ground, Color tint, float turnDelta = 0f)
    {
        string kind = u.Horse!.Barding;
        if (SkinnedWargs && !u.Dead && SkinnedMesh3D.Warg(u))
        {
            // The screen draws the wolf itself; here only how high its back is, with the same bound and spring.
            var gait = Gait.Of(u, u.Speed);
            float a = u.DrawCycle * MathF.Tau * (gait.Run > 0.5f ? 1 : 2), run = Math.Clamp(u.Speed / 0.8f, 0, 1) * MathF.Abs(gait.Run - 0.5f) * 2;
            float back = 0.84f + MathF.Sin(a - 0.4f) * 0.05f * run;
            return (motion?.Hop ?? 0) + (back * SkinnedMesh3D.WargSize - 0.63f * u.Type.Size) * Scale;
        }
        var (size, hide, mane) = kind switch
        {
            "bear" => (BeastSize("bear"), new Color(104, 72, 48), new Color(66, 46, 32)),
            "boar" => (BeastSize("boar"), new Color(100, 72, 56), new Color(52, 38, 32)),
            "greatbeast" => (BeastSize("greatbeast"), new Color(150, 124, 96), new Color(86, 68, 54)),
            _ => (BeastSize(""), new Color(124, 112, 100), new Color(62, 54, 50)),
        };
        UnitMatTable.FillBeast(hide, mane, new Color(34, 30, 30), tint, palCols); palDirty = true;
        Frame(At(u), u.ViewHeading, ground + (motion?.Hop ?? 0), size * Scale);
        bGait = Gait.Of(u, u.Speed);
        bCycle = u.DrawCycle; bStride = Math.Clamp(u.Speed / 0.8f, 0, 1);
        bWind = bHit = bDead = 0; bClock = Now; bTurn = turnDelta;
        Lean(Math.Clamp(turnDelta * (8f + 14f * bGait.Run), -14f, 14f), 0);
        bRider = Math.Max(1, u.Type.Tier);
        float seat = kind == "bear" ? BearRig(u) : kind == "boar" ? BoarRig(u) : kind == "greatbeast" ? GreatRig(u, tint) : DrawWolfRig();
        bRider = 0;
        return seat - 0.63f * u.Type.Size * Scale;
    }

    /// Qadir's pack beast under its driver, who sits ahead of the crewed platform. Slow, so it only walks and nods.
    float GreatRig(Unit u, Color tint)
    {
        var (bob, rock) = Bound();
        float y = 0.92f + bob * 0.02f, pitch = -rock * 2.5f;
        Vector3 bU = RotX(Vector3.UnitY, pitch), bF = RotX(Vector3.UnitZ, pitch);
        Vector3 On(float x, float up, float ahead) => new Vector3(x, y, 0) + bU * up + bF * ahead;
        for (int i = 0; i < 4; i++)
        {
            bool front = i < 2;
            float sd = i % 2 == 0 ? -1 : 1;
            var stand = new Vector3(sd * 0.42f, 0.03f, front ? 0.44f : -0.56f);
            BeastLeg3(kit.GreatThigh, kit.GreatShin, kit.GreatFoot, On(sd * 0.38f, -0.08f, front ? 0.42f : -0.58f), stand, QuadPhase(i), 0.09f, 0.74f, !front);
        }
        EmitLocal(kit.GreatBody, On(0, 0, 0), Vector3.UnitX, bU, bF);
        float nod = pitch + 6f + bob * 3f;
        EmitLocal(kit.GreatHead, On(0, 0.02f, 0.84f), Vector3.UnitX, RotX(Vector3.UnitY, nod), RotX(Vector3.UnitZ, nod));
        var tower = QadirTack(u, MeshKit3D.KitsOf(u.Type.Look).Body);
        if (tower != null)
        {
            UnitMatTable.Fill(u.Palette, -1, u.Coat, false, tint, palCols, u.Type.Look.Face, Colours);
            palDirty = true;
        }
        EmitLocal(tower ?? kit.Howdah, On(0, 0, 0), Vector3.UnitX, bU, bF);
        return (y + 0.52f) * scale;
    }

    void DrawBear3D(Unit u, float ground, Color tint)
    {
        BeastFrame(u, ground);
        bool king = u.Type.Id == "bear_king";
        UnitMatTable.FillBeast(
            king ? new Color(92, 62, 42) : new Color(118, 82, 54),
            king ? new Color(48, 34, 24) : new Color(76, 52, 36),
            new Color(40, 32, 26), tint, palCols); palDirty = true;
        BearRig(u);
    }

    /// A bear in the frame already set. Returns its back's height above the frame.
    float BearRig(Unit u)
    {
        var (bob, rock) = Bound();
        bool overhead = u.Swing is AttackDir.Overhead or AttackDir.Thrust;
        float waddle = MathF.Sin(bCycle * MathF.Tau) * 0.05f * bStride;
        float y = 0.86f + bob * 0.04f - bHit * 0.06f;
        // It rears on its hind legs and hangs there, then comes down with its weight behind the paw; a side blow
        // rears less and sweeps one paw across.
        float rear = (overhead ? 52f : 24f) * bWind + (overhead ? 10f : 4f) * bHit, a = Rad(rear - rock * 5f), c = MathF.Cos(a), sn = MathF.Sin(a);
        float z = bHit * 0.2f - bWind * 0.06f;
        var pivot = new Vector3(0, y, -0.4f + z);
        Vector3 P(Vector3 v) { var d = v + new Vector3(0, 0, z) - pivot; return pivot + new Vector3(d.X, d.Y * c + d.Z * sn, -d.Y * 0 + d.Z * c - d.Y * sn); }
        for (int i = 0; i < 4; i++)
        {
            bool front = i < 2;
            float sd = i % 2 == 0 ? -1 : 1;
            var rest = new Vector3(sd * 0.35f + waddle * 0.4f, y - 0.06f, front ? 0.36f : -0.42f);
            var hip = front ? P(rest) : rest + new Vector3(0, 0, z);
            var stand = new Vector3(sd * 0.37f, 0.05f, front ? 0.42f : -0.46f);
            var reach = stand;
            bool paw = front && (overhead || sd == bSide);
            if (paw)
            {
                var cocked = overhead ? hip + new Vector3(sd * 0.24f, 0.06f, 0.34f) : hip + new Vector3(sd * 0.5f, 0.15f, 0.15f);
                var struck = overhead ? new Vector3(-sd * 0.08f, 0.28f, 1.0f) : new Vector3(-sd * 0.38f, 0.2f, 0.95f);
                reach = Vector3.Lerp(cocked, struck, bHit / MathF.Max(0.01f, bWind + bHit));
            }
            BeastLeg3(kit.BearThigh, kit.BearShin, kit.BearFoot, hip, stand, QuadPhase(i), 0.13f, 0.72f, !front, MeshKit3D.PatFur, reach, paw ? Math.Clamp(bWind + bHit, 0, 1) : 0);
        }
        float yaw = overhead ? waddle * 70f : bSide * (bWind * 14f - bHit * 18f) + waddle * 70f;
        Vector3 bR = RotY(Vector3.UnitX, yaw), bUp = RotY(new Vector3(0, c, -sn), yaw), bFwd = RotY(new Vector3(0, sn, c), yaw);
        EmitLocal(kit.BearBody, P(new Vector3(waddle * 0.5f, y, 0)), bR, bUp, bFwd, 1f, 1f, 1f, MeshKit3D.PatFur);
        if (bRider > 0) EmitLocal(kit.BearTack, P(new Vector3(waddle * 0.5f, y, 0)), bR, bUp, bFwd);
        float nod = 22f * bWind - 16f * bHit - bDead * 20f, look = yaw * 0.6f + Math.Clamp(MathHelper.ToDegrees(bTurn) * 0.35f, -20, 20);
        float hc = MathF.Cos(Rad(nod)), hs = MathF.Sin(Rad(nod));
        EmitLocal(kit.BearHead, P(new Vector3(waddle * 0.6f, y + 0.17f, 0.68f)), RotY(Vector3.UnitX, look), RotY(new Vector3(0, hc, -hs), look), RotY(new Vector3(0, hs, hc), look), 1f, 1f, 1f, MeshKit3D.PatFur);
        if (bRider > 0) EmitLocal(kit.BearHeadTack, P(new Vector3(waddle * 0.6f, y + 0.17f, 0.68f)), RotY(Vector3.UnitX, look), RotY(new Vector3(0, hc, -hs), look), RotY(new Vector3(0, hs, hc), look));
        if (bRider >= 4) EmitLocal(kit.BearGuard, P(new Vector3(waddle * 0.6f, y + 0.17f, 0.68f)), RotY(Vector3.UnitX, look), RotY(new Vector3(0, hc, -hs), look), RotY(new Vector3(0, hs, hc), look));
        return (y + (bRider > 0 ? 0.44f : 0.2f)) * scale; // a rider sits on the back, in the saddle
    }

    void DrawSpider3D(Unit u, float ground, Color tint)
    {
        BeastFrame(u, ground);
        Color hide = u.Type.Id == "brood_mother" ? new Color(108, 80, 116)
            : u.Type.Id == "spiderling" ? new Color(156, 134, 104)
            : new Color(102, 88, 76);
        Color accent = u.Type.Id == "brood_mother" ? new Color(198, 62, 48)
            : u.Type.Id == "spiderling" ? new Color(196, 174, 136)
            : new Color(184, 72, 48);
        Color joints = u.Type.Id == "brood_mother" ? new Color(172, 152, 166)
            : u.Type.Id == "spiderling" ? new Color(198, 182, 148)
            : new Color(166, 150, 124);
        UnitMatTable.FillBeast(hide, accent, joints, tint, palCols); palDirty = true;

        float rear = MathF.Max(bWind, bHit * 0.35f), lunge = bHit * 0.42f - bWind * 0.16f;
        float idle = MathF.Sin(bClock * 2.8f + u.Index) * 0.015f * (1f - bStride);
        float y = 0.42f + MathF.Sin(bCycle * MathF.Tau * 2f) * 0.022f * bStride + idle - bHit * 0.05f;

        for (int i = 0; i < 8; i++)
        {
            float sd = i % 2 == 0 ? -1 : 1;
            int pair = i / 2;
            float z = 0.20f - pair * 0.13f;
            bool set = (pair + (sd > 0 ? 1 : 0)) % 2 == 0;
            var (swing, lift) = Step(set ? 0 : 0.5f, 0.2f);
            var hip = new Vector3(sd * 0.14f, y, z + lunge * 0.5f);
            var foot = new Vector3(sd * (0.98f - MathF.Abs(1.5f - pair) * 0.08f), lift, z + (1.5f - pair) * 0.42f + swing);
            foot.Y += Footing(foot);
            // The fore pair goes up to strike and stabs down into the foe.
            if (pair == 0) foot = Vector3.Lerp(Vector3.Lerp(foot, new Vector3(sd * 0.56f, y + 0.62f, z + 0.5f), bWind), new Vector3(sd * 0.2f, 0.16f, z + 1.02f), MathF.Min(1, bHit));
            else if (pair == 1) foot = Vector3.Lerp(foot, new Vector3(sd * 0.86f, y + 0.22f, z + 0.34f), bWind * 0.65f);
            if (bDead > 0) foot = Vector3.Lerp(foot, new Vector3(sd * 0.16f, y - 0.4f, z * 0.7f), bDead); // curled up as it lies
            var knee = new Vector3((hip.X + foot.X) * 0.68f, y + 0.48f + lift * 0.5f + (pair == 0 ? rear * 0.18f : 0f), (hip.Z + foot.Z) * 0.5f);
            if (bDead > 0) knee = Vector3.Lerp(knee, new Vector3(sd * 0.5f, y - 0.05f, z), bDead);
            EmitBone(kit.SpiderLeg, hip, knee, Vector3.UnitY, 1f, MeshKit3D.PatScale);
            EmitBone(kit.SpiderLeg, knee, foot, Vector3.UnitY, 1f, MeshKit3D.PatScale);
        }
        float abdPitch = bWind * 24f - bHit * 10f + MathF.Sin(bCycle * MathF.Tau * 2f - 0.7f) * 5f * bStride + idle * 240f;
        Vector3 aU = RotX(Vector3.UnitY, abdPitch), aF = RotX(Vector3.UnitZ, abdPitch);
        EmitLocal(kit.SpiderAbdomen, new Vector3(0, y + 0.10f - rear * 0.06f, -0.46f + lunge * 0.4f), Vector3.UnitX, aU, aF, 1f, 1f, 1f, MeshKit3D.PatScale);
        Vector3 hU = RotX(Vector3.UnitY, bHit * 20f - bWind * 24f), hF = RotX(Vector3.UnitZ, bHit * 20f - bWind * 24f);
        EmitLocal(kit.SpiderHead, new Vector3(0, y + 0.06f + bWind * 0.20f, 0.10f + lunge), Vector3.UnitX, hU, hF, 1f, 1f, 1f, MeshKit3D.PatScale);
    }

    float Alive(Unit u) => u.Dead ? u.DiedAt : Now;

    void DrawWyvern3D(Unit u, float ground, Color tint)
    {
        // Deep emerald/bronze-scaled wyvern hide, leathery warm wing membranes, pale bone horns & sting
        bool drake = u.Type.Breed == "drake"; // the wingless kin: rust-brown, and it never leaves the ground
        UnitMatTable.FillBeast(drake ? new Color(142, 82, 52) : new Color(62, 102, 74), new Color(142, 114, 82), new Color(218, 206, 178), tint, palCols); palDirty = true;

        // Aloft it beats hard to climb and hardly at all in the stoop; it flares over its prey and drives the wings down on the blow.
        float air = Ease.InOut((u.Altitude - 0.15f) / 1.2f), work = Moved(4, u.Climbing || u.Routing ? 1.15f : 0.85f);
        float ph = (Alive(u) * Motion.WingRate(u) + Ease.Hash(u.Index)) * MathF.Tau;
        float flap = Beat(ph) * work, flapLag = Beat(ph - 0.7f) * work;
        (float w, float h) = u.Dead ? (0f, 0f) : Motion.Blow(u);
        float turn = MathHelper.WrapAngle(u.Facing - u.ViewFacing);
        BeastFrame(u, ground, Math.Clamp(turn * 26f, -24f, 24f) * air, (flapLag * 6f + h * 16f - w * 14f) * MathF.Max(air, MathF.Max(w, h) * 0.6f));
        flap = MathHelper.Lerp(MathHelper.Lerp(flap, 1.1f, bWind), -0.95f, MathF.Min(1, bHit));
        flapLag = MathHelper.Lerp(MathHelper.Lerp(flapLag, 0.7f, bWind), -0.65f, MathF.Min(1, bHit));
        float spread = MathF.Max(air, MathF.Min(1, bWind + bHit)), heave = -flapLag * 0.16f * air;
        float y = 0.92f + heave, lunge = 0.46f * bHit - 0.2f * bWind, rear = MathF.Max(bWind, bHit * 0.6f);
        if (u.Dead) { flap = -0.15f * bDead; spread = MathF.Max(spread, bDead * 0.8f); }

        // Huge articulated 3D bat-wings: dramatically mantled even when perched!
        for (int sd = -1; sd <= 1; sd += 2)
        {
            Vector3 root = new(sd * 0.22f, y + 0.14f, 0.22f);
            float span = MathHelper.Lerp(1.48f, 1.88f - MathF.Abs(flap) * 0.10f, spread);
            float roll = MathHelper.Lerp(0.42f, flap * 0.68f, spread);
            float yawSweep = MathHelper.Lerp(-0.34f, -0.16f - flapLag * 0.16f, spread);
            float cr = MathF.Cos(roll), sr = MathF.Sin(roll);
            float cy = MathF.Cos(yawSweep), sy = MathF.Sin(yawSweep);
            Vector3 wOut = Vector3.Normalize(new Vector3(sd * cr * cy, sr, sy * cr));
            Vector3 wUp = Vector3.Normalize(new Vector3(-sd * sr * cy, cr, -sy * sr));
            Vector3 wFwd = Vector3.Normalize(new Vector3(-sd * sy, 0, cy));
            if (!drake) EmitLocal(kit.WyvernWing, root, wOut, wUp, wFwd, span, 1.0f, MathHelper.Lerp(1.08f, 1.28f, spread));

            var hip = new Vector3(sd * 0.18f, y - 0.06f, -0.22f);
            var (stepAt, stepUp) = Step(sd > 0 ? 0 : 0.5f, 0.14f);
            var tread = new Vector3(sd * 0.26f, stepUp, -0.12f + stepAt);
            tread.Y += Footing(tread);
            var foot = Vector3.Lerp(tread, new Vector3(sd * 0.22f, y - 0.38f - flapLag * 0.08f, -0.58f), air);
            foot = Vector3.Lerp(foot, new Vector3(sd * 0.26f, y - 0.62f, 0.5f), MathF.Min(1, bHit + bWind * 0.5f) * air); // talons first
            var hock = Joint(hip, foot, 0.47f, 0.47f, false) + new Vector3(sd * 0.04f, 0, 0);
            EmitBone(kit.QuadThigh, hip, hock, Vector3.UnitZ);
            EmitBone(kit.WyvernLeg, hock, foot, Vector3.UnitZ);
        }

        EmitLocal(kit.WyvernBody, new Vector3(0, y, 0), Vector3.UnitX, Vector3.UnitY, Vector3.UnitZ);
        var neckA = new Vector3(0, y + 0.06f, 0.40f + lunge * 0.3f);
        var neckB = new Vector3(0, y + 0.42f + bWind * 0.2f - bHit * 0.24f - heave * 0.45f, 0.90f + lunge);
        EmitBone(kit.WyvernNeck, neckA, neckB, Vector3.UnitZ);
        float hPitch = 24f * bHit - 14f * bWind + flapLag * 6f * air;
        EmitLocal(kit.WyvernHead, neckB, Vector3.UnitX, RotX(Vector3.UnitY, hPitch), RotX(Vector3.UnitZ, hPitch));

        // Scorpion-curling venomous tail
        float sway = MathHelper.Lerp(MathF.Sin(bClock * 2.4f + u.Index), MathHelper.Lerp(MathF.Sin(bCycle * MathF.Tau), flapLag, air), bStride) * 0.18f - bTurn * 0.2f;
        float trailWave = flapLag * 0.16f * air;
        var t0 = new Vector3(0, y, -0.55f);
        var t1 = Vector3.Lerp(new Vector3(sway, y - 0.04f + trailWave * 0.6f, -1.05f), new Vector3(0, y + 0.48f, -0.94f), rear);
        var t2 = Vector3.Lerp(new Vector3(sway * 2, y - 0.08f + trailWave * 1.1f, -1.50f), new Vector3(0, y + 1.00f, -0.66f), rear);
        var t3 = Vector3.Lerp(new Vector3(sway * 2.5f, y - 0.06f + trailWave * 1.5f, -1.84f), new Vector3(0, y + 1.16f, -0.30f), rear);
        EmitBone(kit.WyvernTail, t0, t1, Vector3.UnitY);
        EmitBone(kit.WyvernTail, t1, t2, Vector3.UnitY);
        EmitBone(kit.WyvernSting, t2, t3, Vector3.UnitY);
    }

    void DrawBoar3D(Unit u, float ground, Color tint)
    {
        BeastFrame(u, ground, Math.Clamp(MathHelper.WrapAngle(u.Facing - u.ViewFacing) * 14f, -10f, 10f));
        bool great = u.Type.Id == "great_boar", tusker = u.Type.Id == "tusker";
        Color hide = great ? new Color(68, 56, 52) : tusker ? new Color(96, 68, 52) : new Color(112, 82, 62);
        Color mane = great ? new Color(36, 30, 30) : new Color(56, 40, 34);
        UnitMatTable.FillBeast(hide, mane, new Color(32, 26, 24), tint, palCols); palDirty = true;
        BoarRig(u);
    }

    /// A boar in the frame already set. Returns its back's height above the frame.
    float BoarRig(Unit u)
    {
        // It drops its head and digs in, then drives forward and rips the tusks upward.
        var (bob, rock) = Bound();
        float y = 0.68f + bob * 0.035f - bWind * 0.08f, z = bHit * 0.34f - bWind * 0.18f, pitch = -rock * 7f + bWind * 8f - bHit * 10f;
        Vector3 bU = RotX(Vector3.UnitY, pitch), bF = RotX(Vector3.UnitZ, pitch);
        Vector3 On(float x, float up, float ahead) => new Vector3(x, y, z) + bU * up + bF * ahead;
        for (int i = 0; i < 4; i++)
        {
            bool front = i < 2;
            float sd = i % 2 == 0 ? -1 : 1;
            var stand = new Vector3(sd * 0.31f, 0.03f, (front ? 0.34f : -0.34f) + bHit * (front ? 0.3f : -0.02f));
            float paw = front && sd == bSide ? MathF.Max(0, MathF.Sin(bWind * MathF.PI * 2)) : 0;
            BeastLeg3(kit.BoarThigh, kit.BoarLeg, kit.BoarFoot, On(sd * 0.29f, -0.04f, front ? 0.34f : -0.38f), stand, QuadPhase(i), 0.12f, 0.54f, !front, 0, stand + new Vector3(0, 0.14f, -0.12f), paw);
        }
        EmitLocal(kit.BoarBody, On(0, 0, 0), Vector3.UnitX, bU, bF);
        if (bRider > 0) EmitLocal(kit.BoarTack, On(0, 0, 0), Vector3.UnitX, bU, bF);
        float nod = pitch + 22f * bWind - 34f * bHit - rock * 4f, rip = bSide * 14f * bHit + Math.Clamp(MathHelper.ToDegrees(bTurn) * 0.35f, -18, 18);
        EmitLocal(kit.BoarHead, On(0, 0.06f - bWind * 0.07f + bHit * 0.07f, 0.60f + bHit * 0.1f), RotY(Vector3.UnitX, rip), RotY(RotX(Vector3.UnitY, nod), rip), RotY(RotX(Vector3.UnitZ, nod), rip));
        if (bRider > 0) EmitLocal(kit.BoarHeadTack, On(0, 0.06f - bWind * 0.07f + bHit * 0.07f, 0.60f + bHit * 0.1f), RotY(Vector3.UnitX, rip), RotY(RotX(Vector3.UnitY, nod), rip), RotY(RotX(Vector3.UnitZ, nod), rip));
        if (bRider >= 4) EmitLocal(kit.BoarGuard, On(0, 0.06f - bWind * 0.07f + bHit * 0.07f, 0.60f + bHit * 0.1f), RotY(Vector3.UnitX, rip), RotY(RotX(Vector3.UnitY, nod), rip), RotY(RotX(Vector3.UnitZ, nod), rip));
        return (y + (bRider > 0 ? 0.42f : 0.16f)) * scale;
    }

    void DrawHarpy3D(Unit u, float ground, Color tint)
    {
        UnitMatTable.FillBeast(new Color(128, 96, 86), new Color(68, 52, 64), new Color(42, 34, 32), tint, palCols); palDirty = true;
        float air = Ease.InOut((u.Altitude - 0.15f) / 0.9f), turn = MathHelper.WrapAngle(u.Facing - u.ViewFacing);
        float ph = (Alive(u) * Motion.WingRate(u) + Ease.Hash(u.Index)) * MathF.Tau, work = Moved(4, u.Climbing || u.Routing ? 1.15f : 0.85f);
        BeastFrame(u, ground, Math.Clamp(turn * 24f, -22f, 22f) * air);
        float flap = Beat(ph) * work, lag = Beat(ph - 0.7f) * work;
        flap = MathHelper.Lerp(MathHelper.Lerp(flap, 1.15f, bWind), -0.9f, MathF.Min(1, bHit));
        float spread = MathF.Max(MathF.Max(air, MathF.Min(1, bWind + bHit)), bDead * 0.8f);
        if (u.Dead) flap = -0.1f * bDead;
        float y = MathHelper.Lerp(0.80f, 0.94f - lag * 0.12f, air), z = bHit * 0.26f - bWind * 0.14f;
        for (int sd = -1; sd <= 1; sd += 2)
        {
            float roll = MathHelper.Lerp(0.36f, flap * 0.72f, spread), sweep = -0.18f - lag * 0.12f * spread;
            float cr = MathF.Cos(roll), sr = MathF.Sin(roll);
            EmitLocal(kit.HarpyWing, new(sd * 0.18f, y + 0.18f, 0.02f + z), new Vector3(sd * cr, sr, sweep), new Vector3(-sd * sr, cr, 0), Vector3.UnitZ, MathHelper.Lerp(1.32f, 1.50f, spread), 1f, 1.08f);
            var hip = new Vector3(sd * 0.12f, y - 0.24f, -0.02f + z);
            var (stepAt, stepUp) = Step(sd > 0 ? 0 : 0.5f, 0.14f);
            var tread = new Vector3(sd * 0.14f, stepUp, 0.04f + stepAt);
            tread.Y += Footing(tread);
            var foot = Vector3.Lerp(tread, new Vector3(sd * 0.15f, y - 0.6f, -0.2f - lag * 0.05f), air);
            foot = Vector3.Lerp(foot, hip + new Vector3(sd * 0.08f, -0.1f, 0.14f), bWind);        // talons drawn up
            foot = Vector3.Lerp(foot, hip + new Vector3(sd * 0.03f, -0.2f, 0.56f), MathF.Min(1, bHit)); // and raked forward
            var hock = Joint(hip, foot, 0.31f, 0.31f, false) + new Vector3(sd * 0.02f, 0, 0);
            EmitBone(kit.QuadThigh, hip, hock, Vector3.UnitZ);
            EmitBone(kit.WyvernLeg, hock, foot, Vector3.UnitZ);
        }
        float pitch = MathHelper.Lerp(10f, 24f + lag * 5f, air) - bWind * 14f - bHit * 22f, nod = bHit * 18f - bWind * 10f;
        EmitLocal(kit.HarpyBody, new Vector3(0, y, z), Vector3.UnitX, RotX(Vector3.UnitY, pitch), RotX(Vector3.UnitZ, pitch));
        EmitLocal(kit.HarpyHead, new Vector3(0, y, z) + RotX(new Vector3(0, 0.44f, 0.02f), pitch * 0.5f) + new Vector3(0, 0, 0.04f), Vector3.UnitX, RotX(Vector3.UnitY, nod), RotX(Vector3.UnitZ, nod));
    }

    void DrawGriffon3D(Unit u, float ground, Color tint)
    {
        // Warm golden-tawny lion body, deep bronze-brown eagle plumage, golden beak & eyes
        UnitMatTable.FillBeast(new Color(176, 134, 78), new Color(92, 62, 40), new Color(44, 34, 26), tint, palCols); palDirty = true;
        float air = Ease.InOut((u.Altitude - 0.15f) / 1.2f), turn = MathHelper.WrapAngle(u.Facing - u.ViewFacing);
        float ph = (Alive(u) * Motion.WingRate(u) + Ease.Hash(u.Index)) * MathF.Tau, work = Moved(4, u.Climbing || u.Routing ? 1.15f : 0.8f);
        float flap = Beat(ph) * work, lag = Beat(ph - 0.7f) * work;
        BeastFrame(u, ground, Math.Clamp(turn * 24f, -22f, 22f) * air, lag * 5f * air);
        flap = MathHelper.Lerp(MathHelper.Lerp(flap, 1.1f, bWind), -0.85f, MathF.Min(1, bHit));
        float spread = MathF.Max(MathF.Max(air, MathF.Min(1, bWind + bHit)), bDead * 0.8f);
        if (u.Dead) flap = -0.1f * bDead;
        var (bob, rock) = Bound();
        float y = MathHelper.Lerp(0.68f + bob * 0.04f, 0.90f - lag * 0.14f, air), z = bHit * 0.34f - bWind * 0.16f;
        // It rears over its prey with the talons up, and falls on it beak and claw.
        float pitch = -bWind * 26f + bHit * 10f - rock * 6f * (1 - air);
        Vector3 bU = RotX(Vector3.UnitY, pitch), bF = RotX(Vector3.UnitZ, pitch);
        Vector3 On(float x, float up, float ahead) => new Vector3(x, y, z - 0.4f) + bU * up + bF * (ahead + 0.4f);
        for (int sd = -1; sd <= 1; sd += 2)
        {
            float roll = MathHelper.Lerp(0.42f, flap * 0.65f, spread), cr = MathF.Cos(roll), sr = MathF.Sin(roll);
            EmitLocal(kit.HarpyWing, On(sd * 0.24f, 0.22f, 0.22f), new Vector3(sd * cr, sr, -0.22f - lag * 0.12f * spread), new Vector3(-sd * sr, cr, 0), Vector3.UnitZ, MathHelper.Lerp(1.56f, 1.88f, spread), 1.0f, 1.28f);
            int leg = sd > 0 ? 1 : 0;
            var fore = On(sd * 0.21f, -0.02f, 0.36f);
            var hind = On(sd * 0.20f, -0.04f, -0.40f);
            // In the air the fores are tucked under and the hinds trail; in the blow the talons go out ahead.
            var foreAir = Vector3.Lerp(fore + new Vector3(0, -0.42f, -0.1f), fore + new Vector3(sd * 0.06f, 0.05f, 0.5f), bWind);
            foreAir = Vector3.Lerp(foreAir, fore + new Vector3(0, -0.36f, 0.52f), MathF.Min(1, bHit));
            BeastLeg3(kit.QuadThigh, kit.QuadShank, kit.WyvernLeg, fore, new Vector3(sd * 0.21f, 0.03f, 0.42f), QuadPhase(leg), 0.16f, 0.60f, false, 0, foreAir, MathF.Max(air, MathF.Min(1, bWind + bHit)));
            BeastLeg3(kit.QuadThigh, kit.QuadShank, kit.QuadFoot, hind, new Vector3(sd * 0.20f, 0.03f, -0.42f), QuadPhase(leg + 2), 0.14f, 0.58f, true, 0, hind + new Vector3(0, -0.44f, -0.34f), air * (1 - MathF.Min(1, bWind + bHit) * 0.7f));
        }
        EmitLocal(kit.GriffonBody, On(0, 0, 0), Vector3.UnitX, bU, bF);
        float nod = bHit * 34f - bWind * 6f + pitch * 0.3f, look = Math.Clamp(MathHelper.ToDegrees(bTurn) * 0.35f, -20, 20);
        EmitLocal(kit.GriffonHead, On(0, 0.32f - bHit * 0.08f, 0.56f + bHit * 0.14f), RotY(Vector3.UnitX, look), RotY(RotX(Vector3.UnitY, nod), look), RotY(RotX(Vector3.UnitZ, nod), look));
        float wag = MathF.Sin(bClock * 3f + u.Index) * 0.14f - bTurn * 0.15f;
        EmitBone(kit.WolfTail, On(0, 0.04f, -0.56f), On(wag, -0.14f + air * 0.12f - lag * 0.06f * air, -1.06f), Vector3.UnitZ);
    }

    void DrawBasilisk3D(Unit u, float ground, Color tint)
    {
        BeastFrame(u, ground);
        // Deep venomous jade-olive scales, dark mossy carapace plates, glowing amber-gold eyes & crest
        UnitMatTable.FillBeast(new Color(64, 108, 66), new Color(36, 62, 42), new Color(28, 34, 24), tint, palCols); palDirty = true;
        // A wave runs back down its spine as it goes; it coils its neck back and whips the head out.
        float wave = bCycle * MathF.Tau, amp = 0.04f + 0.06f * bStride, idle = bClock * 1.1f + u.Index;
        float Sway(float lag) => (MathF.Sin(wave - lag) * bStride + MathF.Sin(idle - lag) * (1 - bStride) * 0.5f) * amp;
        float y = 0.38f - bHit * 0.05f + bWind * 0.05f, z = bHit * 0.26f - bWind * 0.12f;
        for (int i = 0; i < 6; i++)
        {
            float sd = i % 2 == 0 ? -1 : 1;
            int pair = i / 2;
            float at = 0.36f - pair * 0.36f;
            var (along, up) = Step(pair * 0.33f + (sd > 0 ? 0.5f : 0), 0.12f);
            var hip = new Vector3(sd * 0.24f + Sway(pair) * 0.4f, y, at + z);
            var foot = new Vector3(sd * 0.58f, up, at + along);
            foot.Y += Footing(foot);
            var knee = new Vector3(sd * 0.50f, y + 0.08f + up * 0.6f, at + z * 0.5f + along * 0.5f);
            EmitBone(kit.QuadThigh, hip, knee, Vector3.UnitY);
            EmitBone(kit.WyvernLeg, knee, foot, Vector3.UnitZ);
        }
        float bend = Sway(0) * 60f;
        EmitLocal(kit.BasiliskBody, new Vector3(Sway(1) * 0.4f, y, z), RotY(Vector3.UnitX, bend), Vector3.UnitY, RotY(Vector3.UnitZ, bend));
        float nod = 16f * bHit - 26f * bWind, look = Math.Clamp(MathHelper.ToDegrees(bTurn) * 0.4f, -24, 24) + bend;
        EmitLocal(kit.BasiliskHead, new Vector3(Sway(0), y + 0.10f + bWind * 0.24f - bHit * 0.08f, 0.62f + z - bWind * 0.12f + bHit * 0.22f),
            RotY(Vector3.UnitX, look), RotY(RotX(Vector3.UnitY, nod), look), RotY(RotX(Vector3.UnitZ, nod), look));
        var t0 = new Vector3(Sway(2) * 0.4f, y, -0.60f + z);
        var t1 = new Vector3(Sway(3) * 2.2f - bSide * bHit * 0.25f, y * 0.65f + bWind * 0.16f, -1.12f);
        var t2 = new Vector3(Sway(4) * 3f + bSide * (bWind * 0.2f - bHit * 0.5f), y * 0.35f + bWind * 0.34f, -1.62f);
        EmitBone(kit.WyvernTail, t0, t1, Vector3.UnitY);
        EmitBone(kit.WyvernTail, t1, t2, Vector3.UnitY);
    }

    void DrawSandWurm3D(Unit u, float ground, Color tint)
    {
        BeastFrame(u, ground);
        // Sun-baked ochre/sandstone carapace, burnt umber chitin rings, dark gullet & ivory teeth
        UnitMatTable.FillBeast(new Color(184, 148, 96), new Color(118, 84, 52), new Color(46, 32, 22), tint, palCols); palDirty = true;
        // It slithers by a wave down its length, rears up tall, and crashes down along the ground.
        float Wave(float lag) => MathF.Sin(bCycle * MathF.Tau - lag) * 0.26f * bStride + MathF.Sin(bClock * 2.2f + u.Index - lag) * 0.12f * (1 - bStride);
        float up = bWind * 0.5f - bHit * 0.2f, out_ = bHit * 0.75f - bWind * 0.34f, heave = MathF.Sin(bCycle * MathF.Tau * 2) * 0.06f * bStride;
        Vector3 Low(Vector3 v) => Vector3.Lerp(v, new Vector3(v.X * 1.6f, MathF.Min(v.Y, 0.2f), v.Z), bDead);
        var s0 = new Vector3(Wave(4.2f), 0.10f, -1.35f);
        var s1 = new Vector3(Wave(3.1f), 0.22f + heave * 0.5f, -0.82f);
        var s2 = new Vector3(Wave(2f), 0.44f + heave + up * 0.2f, -0.32f + out_ * 0.15f);
        var s3 = Low(new Vector3(Wave(1f) * 0.7f, 0.88f + up * 0.8f - bHit * 0.2f, 0.08f + out_ * 0.6f));
        var s4 = Low(new Vector3(Wave(0f) * 0.4f, 1.24f + up * 1.2f - bHit * 0.62f, 0.42f + out_));
        EmitBone(kit.WurmSeg, s0, s1, Vector3.UnitY);
        EmitBone(kit.WurmSeg, s1, s2, Vector3.UnitY);
        EmitBone(kit.WurmSeg, s2, s3, Vector3.UnitY);
        EmitBone(kit.WurmSeg, s3, s4, Vector3.UnitY);
        float hPitch = 18f + bHit * 40f - bWind * 34f;
        EmitLocal(kit.WurmHead, s4 + RotX(Vector3.UnitZ, hPitch) * 0.30f, Vector3.UnitX, RotX(Vector3.UnitY, hPitch), RotX(Vector3.UnitZ, hPitch));
    }

    void DrawWerewolf3D(Unit u, float ground, Color tint)
    {
        BeastFrame(u, ground, Math.Clamp(MathHelper.WrapAngle(u.Facing - u.ViewFacing) * 14f, -10f, 10f), 0, true);
        // Ash-charcoal pelage, dark iron mane, amber glowing eyes & ivory claws/fangs
        bool gargoyle = u.Type.Breed == "gargoyle";
        if (gargoyle) UnitMatTable.FillBeast(new Color(124, 130, 140), new Color(72, 76, 90), new Color(238, 178, 52), tint, palCols);
        else UnitMatTable.FillBeast(new Color(122, 104, 92), new Color(52, 42, 40), new Color(30, 26, 26), tint, palCols);
        palDirty = true;
        float step = MathF.Sin(bCycle * MathF.Tau) * bStride, bob = MathF.Cos(bCycle * MathF.Tau * 2) * bStride;
        bool both = u.Swing is AttackDir.Overhead or AttackDir.Thrust;
        float hipY = 0.66f + bob * 0.03f - bGait.Half * 0.12f * bStride - bWind * 0.1f - bHit * 0.06f, z = bHit * 0.28f - bWind * 0.12f;
        // Digitigrade legs; a claw drawn back over the shoulder, then raked across and down with the whole back behind it.
        for (int sd = -1; sd <= 1; sd += 2)
        {
            var stand = new Vector3(sd * 0.20f, 0.02f, 0.04f + (sd == bSide ? -0.12f : 0.12f) * MathF.Min(1, bWind + bHit) + (sd == bSide ? 0 : bHit * 0.2f));
            BeastLeg3(gargoyle ? kit.GargoyleThigh : kit.WereThigh, kit.WereShank, kit.WereFoot, new Vector3(sd * 0.19f, hipY, -0.08f + z * 0.7f), stand, sd > 0 ? 0 : 0.5f, 0.12f + 0.14f * bGait.Run, 0.68f, true);
        }
        float hunch = 32f + 12f * bGait.Run * bStride + 26f * bHit - 16f * bWind, yaw = (both ? 0 : bSide * (26f * bWind - 30f * bHit)) + step * 7f;
        hunch *= 1 - bDead;
        Vector3 bR = RotY(Vector3.UnitX, yaw), bU = RotY(RotX(Vector3.UnitY, hunch), yaw), bF = RotY(RotX(Vector3.UnitZ, hunch), yaw);
        var hips = new Vector3(0, hipY - 0.04f, z);
        Vector3 On(float x, float up, float ahead) => hips + bR * x + bU * up + bF * ahead;
        EmitLocal(gargoyle ? kit.GargoyleBody : kit.WerewolfBody, hips, bR, bU, bF);
        for (int sd = -1; sd <= 1; sd += 2)
        {
            bool strikes = both || sd == bSide;
            var sh = On(sd * 0.32f, 0.66f, -0.04f);
            var rest = On(sd * 0.46f, -0.02f, 0.30f - sd * step * 0.2f);
            var hand = rest;
            if (strikes)
            {
                hand = Vector3.Lerp(hand, sh + new Vector3(sd * 0.3f, 0.36f, -0.06f), bWind);
                hand = Vector3.Lerp(hand, sh + new Vector3(-sd * (both ? 0.1f : 0.36f), -0.36f, 0.62f), MathF.Min(1, bHit));
            }
            else hand += new Vector3(sd * 0.1f, 0.1f, -0.16f) * bHit;
            if (bDead > 0) hand = Plant(Vector3.Lerp(hand, On(sd * 0.70f, 0.12f, 0), bDead));
            var elbow = Vector3.Lerp(sh, hand, 0.48f) + new Vector3(sd * 0.12f, -0.06f, -0.12f * (1 - bHit * 0.6f));
            EmitBone(kit.WereThigh, sh, elbow, Vector3.UnitZ);
            EmitBone(kit.WerewolfArm, elbow, hand, Vector3.UnitZ);
        }
        float nod = 8f + bHit * 14f - bWind * 14f, look = yaw * 0.35f + Math.Clamp(MathHelper.ToDegrees(bTurn) * 0.4f, -24, 24);
        EmitLocal(gargoyle ? kit.GargoyleHead : kit.WerewolfHead, On(0, 0.90f, 0.20f * (1 - bDead)), RotY(Vector3.UnitX, look), RotY(RotX(Vector3.UnitY, nod), look), RotY(RotX(Vector3.UnitZ, nod), look));
        float wag = MathF.Sin(bClock * 4f + u.Index) * 0.10f - step * 0.1f;
        EmitBone(gargoyle ? kit.GargoyleTail : kit.WolfTail, hips + new Vector3(0, 0.06f, -0.14f), hips + new Vector3(wag, -0.24f + bGait.Run * bStride * 0.24f, -0.66f), Vector3.UnitZ);
    }

    void DrawBrute3D(Unit u, float ground, Color tint)
    {
        // Bespoke hulking hunched rig for Troll, Ogre, Hill Giant, and Giant Chief!
        BeastFrame(u, ground, 0, 0, u.Type.Breed != "troll");
        Color skin, pelt, trim;
        switch (u.Type.Id)
        {
            case "troll" or "troll_elder":
                skin = u.Type.Id == "troll_elder" ? new Color(94, 104, 84) : new Color(110, 122, 92); // lichen on grey stone
                pelt = new Color(84, 60, 42);     // damp peat fur & leather loincloth
                trim = new Color(224, 206, 124);  // amber eyes & pale tusks
                break;
            case "golem":
                skin = new Color(150, 146, 136);  // quarry stone
                pelt = new Color(96, 118, 58);    // moss
                trim = new Color(238, 178, 52);
                break;
            case "minotaur":
                skin = new Color(146, 96, 72);    // russet hide
                pelt = new Color(62, 40, 30);     // black-brown shag
                trim = new Color(236, 188, 70);   // eyes and nose ring
                break;
            case "ogre":
                skin = new Color(156, 132, 108);  // sallow weathered hide, apart from the troll's stone
                pelt = new Color(76, 52, 36);     // heavy rawhide war-kilt & harness straps
                trim = new Color(218, 196, 126);  // fangs & worn brass/bone accents
                break;
            case "giant_chief":
                skin = new Color(124, 128, 134);  // weathered mountain granite skin
                pelt = new Color(56, 46, 44);     // dark mammoth-fur mantle
                trim = new Color(214, 172, 78);   // brass-gold warband eyes & rings
                break;
            default: // hill_giant
                skin = new Color(138, 128, 116);  // weathered crag-grey/tan skin
                pelt = new Color(78, 62, 46);     // shaggy hill-pelt
                trim = new Color(190, 158, 86);
                break;
        }
        UnitMatTable.FillBeast(skin, pelt, trim, tint, palCols); palDirty = true;
        if (u.Type.Breed == "troll") palCols[10] = new Color(86, 90, 96).ToVector3() * tint.ToVector3(); // the slates in its back
        if (u.Type.Breed == "golem") palCols[13] = new Color(58, 56, 54).ToVector3() * tint.ToVector3(); // shadowed gaps; only the eyes are lit

        float windup = bWind, smash = bHit;

        // Trolls are bog brutes on all fours: knuckle-walking on all fours, no weapons,
        // rearing up to slam with both massive arms in melee!
        if (u.Type.Breed == "troll")
        {
            if (TryDrawAnimatedTroll(u)) return;
            DrawTrollRig(u);
            return;
        }

        bool golem = u.Type.Breed == "golem", bull = u.Type.Breed == "minotaur"; // the golem fights bare-handed
        // Each footfall drops his weight and rolls the shoulders over it.
        float step = MathF.Sin(bCycle * MathF.Tau) * bStride, bob = MathF.Cos(bCycle * MathF.Tau * 2) * 0.035f * bStride;
        float hipY = 0.78f + bob - bGait.Half * 0.14f * bStride - windup * 0.03f - smash * 0.12f, z = smash * 0.18f - windup * 0.1f;
        bool chop = u.Swing is AttackDir.Overhead or AttackDir.Thrust;
        float side = chop ? 0 : bSide;
        for (int sd = -1; sd <= 1; sd += 2)
        {
            float lead = sd > 0 ? -1 : 1;
            var stand = new Vector3(sd * 0.28f, 0.03f, 0.04f + lead * 0.1f * windup + lead * 0.22f * smash);
            BeastLeg(golem ? kit.GolemArm : kit.BruteArm, golem ? kit.GolemShin : bull ? kit.MinotaurShin : kit.BruteLeg, new Vector3(sd * 0.24f, hipY, -0.02f + z * 0.6f), stand, sd > 0 ? 0 : 0.5f, 0.14f, 0.82f, true, golem || bull || u.Type.Breed == "ogre" ? MeshKit3D.PatSmooth : MeshKit3D.PatScale);
        }

        bool ogre = u.Type.Breed == "ogre" && kit.OgreBody.Length > 0;
        byte brutePat = golem || ogre || bull ? MeshKit3D.PatSmooth : MeshKit3D.PatScale;
        // Hulking hunched torso + fierce head
        float hunch = (golem ? 6f : ogre || bull ? 10f : 18f) + smash * 32f - windup * 22f, yaw = side * (30f * windup - 36f * smash) + step * 6f, sway = step * 5f;
        hunch *= 1 - bDead;
        Vector3 Turn(Vector3 v) => RotY(RotX(RotZ(v, sway), hunch), yaw);
        Vector3 bR = Turn(Vector3.UnitX), bU = Turn(Vector3.UnitY), bF = Turn(Vector3.UnitZ);
        var hips = new Vector3(0, hipY - 0.04f, z);
        Vector3 On(float x, float up, float ahead) => hips + bR * x + bU * up + bF * ahead;
        EmitLocal(bull ? kit.MinotaurBody : golem ? kit.GolemBody : ogre ? kit.OgreBody : kit.BruteBody, hips, bR, bU, bF, 1f, 1f, 1f, brutePat);
        var headPos = On(0, golem ? 0.90f : ogre || bull ? 0.98f : 0.93f, golem ? 0.10f : bull ? 0.12f : ogre ? 0.0f : -0.08f);
        EmitLocal(bull ? kit.MinotaurHead : golem ? kit.GolemHead : ogre && kit.OgreHead.Length > 0 ? kit.OgreHead : kit.BruteHead, headPos, RotY(Vector3.UnitX, yaw * 0.4f), RotY(RotX(Vector3.UnitY, smash * 14f - windup * 10f), yaw * 0.4f), RotY(RotX(Vector3.UnitZ, smash * 14f - windup * 10f), yaw * 0.4f), 1f, 1f, 1f, brutePat);
        if (u.Type.Id == "giant_chief")
        {
            var crown = kit.Get("helm_spangen_horns");
            if (crown.Length > 0)
                EmitLocal(crown, headPos + new Vector3(0, 0.12f, -0.02f), Vector3.UnitX, Vector3.UnitY, Vector3.UnitZ, 1.38f, 1.38f, 1.38f);
        }

        // Massive 2-bone brute arms + gnarled tree-trunk club in right hand!
        for (int sd = -1; sd <= 1; sd += 2)
        {
            var sh = On(sd * (golem ? 0.56f : 0.44f), 0.74f, -0.08f);
            bool right = sd > 0;
            var hand = On(sd * 0.52f, 0.06f, 0.26f - sd * step * 0.18f);
            if (right)
            {
                // The club goes up behind the head for a chop, back over the shoulder (or across the body) for a sweep.
                hand = Vector3.Lerp(hand, sh + (chop ? new Vector3(0.04f, 0.46f, -0.14f) : new Vector3(side * 0.32f, 0.26f, side > 0 ? -0.2f : 0.2f)), windup);
                hand = Vector3.Lerp(hand, sh + (chop ? new Vector3(-0.22f, -0.5f, 0.52f) : new Vector3(-side * 0.42f, -0.26f, 0.56f)), MathF.Min(1, smash));
            }
            else hand = Vector3.Lerp(Vector3.Lerp(hand, sh + new Vector3(-0.2f, 0.02f, 0.42f), windup), sh + new Vector3(-0.22f, -0.42f, -0.26f), MathF.Min(1, smash)); // the off arm balances it
            if (bDead > 0) hand = Plant(Vector3.Lerp(hand, On(sd * 0.78f, 0.14f, 0), bDead));
            var elbow = Vector3.Lerp(sh, hand, 0.50f) + new Vector3(sd * 0.14f, -0.04f, -0.14f);
            EmitBone(golem ? kit.GolemArm : kit.BruteArm, sh, elbow, Vector3.UnitZ, 1f, brutePat);
            EmitBone(golem ? kit.GolemFist : ogre ? kit.OgreForearm : kit.BruteArm, elbow, hand, Vector3.UnitZ, 1f, brutePat);

            if (right && !golem) // a golem fights with its fists
            {
                // Hold the club/cleaver angled forward and outward so it reads cleanly beside the body instead of blocking the head.
                float back = Math.Clamp(windup, 0, 1), out_ = Math.Clamp(smash, 0, 1);
                var rest = new Vector3(0.34f, 0.1f, 0.94f);
                var cocked = chop ? new Vector3(0.1f, 0.75f, -0.66f) : new Vector3(side * 0.7f, 0.5f, -0.5f);
                var struck = chop ? new Vector3(-0.1f, -0.8f, 0.8f) : new Vector3(-side * 0.8f, -0.16f, 0.58f);
                var through = chop ? new Vector3(0, 0.8f, 0.6f) : new Vector3(side * 0.5f, 0.2f, 0.85f); // it whips over the top, not through him
                float mid = 4 * back * out_;
                Vector3 cU = Vector3.Normalize(rest * MathF.Max(0, 1 - back - out_) + cocked * back + struck * out_ + through * mid);
                if (bDead > 0) cU = Vector3.Normalize(Vector3.Lerp(cU, new Vector3(0.45f, -0.9f, 0.02f), bDead)); // dropped from his hand
                Vector3 cR = Vector3.Cross(cU, chop || mid < 0.01f ? Vector3.UnitZ : Vector3.UnitY);
                cR = cR.LengthSquared() < 0.01f ? Vector3.UnitX : Vector3.Normalize(cR);
                Vector3 cF = Vector3.Normalize(Vector3.Cross(cR, cU));
                EmitLocal(bull ? kit.MinotaurAxe : ogre && kit.OgreCleaver.Length > 0 ? kit.OgreCleaver : kit.BruteClub, hand, cR, cU, cF, 1f, 1f, 1f, MeshKit3D.PatBrushed);
            }
        }
    }

    /// A Grubber: under the ground only the earth it heaves up shows; out of it, its own skin and clips.
    void DrawGrubber3D(Unit u, float ground, Color tint)
    {
        if (!u.Buried) { DrawRigged3D(u, ground, tint); return; }
        UnitMatTable.FillBeast(new Color(150, 118, 96), new Color(96, 70, 48), new Color(40, 28, 20), tint, palCols); palDirty = true;
        BeastFrame(u, ground);
        float heave = MathF.Abs(MathF.Sin(bClock * 7 + u.Index)) * 0.25f * bStride;
        EmitLocal(kit.Deep["grubber_mound"], new Vector3(0, 0.04f, 0), Vector3.UnitX, Vector3.UnitY, Vector3.UnitZ, 1.2f, 0.8f + heave, 1.2f);
    }

    /// A big monster on its own skin and skeleton (SkinnedRig.cs): standing, walking, running, striking, leaping, dying,
    /// each a keyed clip, laid one over another by how far into it the body is.
    void DrawRigged3D(Unit u, float ground, Color tint)
    {
        if (SkinnedRig.Get(u.Type.Breed) is not { } rig) return;
        var (hide, growth, dark) = u.Type.Breed switch
        {
            "sallow" => (new Color(128, 148, 110), new Color(56, 86, 38), new Color(24, 36, 20)),
            "gorm" => (new Color(152, 140, 128), new Color(104, 88, 82), new Color(50, 40, 40)),
            "sodling" => (new Color(104, 124, 112), new Color(58, 84, 44), new Color(24, 36, 34)),
            "whinner" => (new Color(140, 120, 104), new Color(70, 50, 44), new Color(26, 18, 16)),
            "grubber" => (new Color(150, 118, 96), new Color(96, 70, 48), new Color(40, 28, 20)),
            _ => (new Color(104, 80, 58), new Color(78, 104, 48), new Color(34, 24, 18)),
        };
        UnitMatTable.FillBeast(hide, growth, dark, tint, palCols); palDirty = true;
        if (u.Type.Breed == "sallow") palCols[3] = new Color(196, 232, 90).ToVector3() * tint.ToVector3();
        if (u.Type.Breed == "gorm") palCols[3] = new Color(255, 120, 30).ToVector3() * tint.ToVector3();
        if (u.Dead && Now > 0) { DrawRigCorpse(rig, u, ground); return; }
        BeastFrame(u, ground, 0, 0, u.Type.Breed is not ("whinner" or "grubber"));

        rig.Blend("idle", Now * 0.22f + u.Index * 0.37f, 1);
        rig.Blend("walk", bCycle, bStride);
        rig.Blend("run", bCycle, bStride * bGait.Run);
        {
            // The clip is timed to the sim: rearing through the windup, down by the middle of the strike.
            var (t, k) = u.Action switch
            {
                UnitAction.Windup => (0.45f * Motion.WoundUp(u), Math.Min(1, Motion.WoundUp(u) * 5)),
                UnitAction.Active => (0.45f + 0.23f * u.SwingProgress, 1f),
                UnitAction.Recover => (0.68f + 0.32f * Motion.Recovered(u), 1f),
                _ => (0f, 0f),
            };
            float weight = Moved(4, k);
            if (weight > 0) rig.Blend(rig.Attack(u.Swing), t, weight);
            float air = (Now - u.LeapAt) / Battle.LeapTime;
            if (u.LeapAt >= 0 && air is >= 0 and < 1.25f) rig.Blend("leap", Math.Min(1, air), Math.Min(1, air * 8) * Math.Clamp((1.25f - air) * 4, 0, 1));
        }
        EmitRig(rig);
    }

    /// Its knees go by the keyed clip, then it is loose: a ragdoll, which lies a while and sinks away.
    void DrawRigCorpse(SkinnedRig rig, Unit u, float ground)
    {
        const float Buckle = 0.3f, Lies = 6f, Gone = 8f;
        float age = Now - u.DiedAt;
        if (age >= Gone) return;
        float size = u.Type.Size * Scale;
        ground -= u.Altitude * Scale; // killed in mid-leap, it comes down
        Frame(At(u), u.ViewFacing, ground - Ease.In((age - Lies) / (Gone - Lies)) * 0.55f * size, size);

        rig.Blend("idle", u.DiedAt * 0.22f + u.Index * 0.37f, 1);
        rig.Blend("die", Math.Min(age, Buckle) * 1.5f, Math.Min(1, age / Buckle * 2));
        if (age > Buckle)
        {
            Vector2 f = new(MathF.Cos(u.ViewFacing), MathF.Sin(u.ViewFacing)), from = u.Pos - u.DiedFrom;
            from = u.DiedFrom != Vector2.Zero && from.LengthSquared() > 1e-4f ? Vector2.Normalize(from) : -f;
            var push = new Vector3(Vector2.Dot(from, new Vector2(-f.Y, f.X)), 0, Vector2.Dot(from, f));
            rig.Ragdoll(u, push * 6f / MathF.Sqrt(size), u.Altitude / u.Type.Size, age - Buckle, 13.5f / size);
        }
        EmitRig(rig);
    }

    void EmitRig(SkinnedRig rig)
    {
        rig.Skin();
        float lod = Lod;
        Lod = 1; // the scratch mesh has no ladder of coarser copies
        EmitLocal(rig.Mesh, Vector3.Zero, Vector3.UnitX, Vector3.UnitY, Vector3.UnitZ);
        Lod = lod;
    }

}

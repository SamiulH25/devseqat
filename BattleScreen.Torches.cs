using Microsoft.Xna.Framework;

namespace Ironfield;

/// Torches in a night battle: some men of each company hold one up. Drawing only; the sim never sees them.
sealed partial class BattleScreen
{
    readonly List<(float Far, Unit Man)> torchMen = new();
    float torchSpark;
    readonly List<Vector3> torchAt = new();

    readonly Fireflies fireflies = new();

    /// Fireflies over the field on dry nights out of winter, round what the eye looks at.
    void SetFireflies(Shading sh)
    {
        float amount = battle.Weather.Snow || Sky.Rain > 0.08f ? 0 : MathHelper.Clamp((Sky.Night - 0.25f) * 2, 0, 1);
        var ahead = eye + new Vector3(-view.M13, -view.M23, -view.M33) * 20;
        fireflies.Gather(battle.Terrain, new Vector2(ahead.X, ahead.Z), 55, 13, 1, realTime, amount);
        fireflies.Light(sh, quality, 3);
    }

    /// The poles under the flames, as solid timber (drawn with the last frame's carriers).
    void TorchPoles()
    {
        var wood = new Color(74, 48, 28);
        foreach (var at in torchAt)
        {
            var low = at - new Vector3(0, 1.4f, 0);
            var x = new Vector3(0.05f, 0, 0);
            var z = new Vector3(0, 0, 0.05f);
            Quad3D(low - x, low + x, at + x, at - x, Vector3.UnitZ, wood);
            Quad3D(low - z, low + z, at + z, at - z, Vector3.UnitX, wood);
        }
    }

    // Who carries a torch is settled once a battle, so a torch stays with its man whatever the camera does.
    readonly HashSet<Unit> torchBearers = new();
    readonly HashSet<Squad> torchSquads = new();

    static float TorchUp(Unit u) => u.Mounted ? 3.5f : 2.5f;

    /// A steady flame over every carrier's pole.
    void TorchFlames()
    {
        foreach (var at in torchAt)
        {
            float flick = 0.85f + 0.15f * MathF.Sin(realTime * 13 + at.X * 1.7f) * MathF.Sin(realTime * 7.3f + at.Z);
            puppet.Glow(at, MathF.Max(0.8f, Vector3.Distance(at, eye) * 0.014f) * flick, new Color(255, 150, 50)); // never less than a few pixels
        }
    }

    /// Every carrier holds his flame; the eight nearest what the eye looks at also light the ground. None by day, on Low
    /// quality or in rain.
    void SetTorches(Shading sh)
    {
        Array.Clear(sh.Lamps);
        torchAt.Clear();
        float dark = MathHelper.Clamp(Sky.Night * 2, 0, 1) * MathHelper.Clamp(1 - Sky.Rain * 1.5f, 0, 1);
        if (dark <= 0.05f || quality == Quality.Low) return;
        foreach (var squad in battle.Squads)
            if (torchSquads.Add(squad))
                for (int k = 3; k < squad.Units.Count; k += 12) torchBearers.Add(squad.Units[k]); // one man in twelve
        torchMen.Clear();
        var ahead = eye + new Vector3(-view.M13, -view.M23, -view.M33) * 16; // light what is looked at, not what is behind
        var look = new Vector2(ahead.X, ahead.Z);
        bool spark = realTime >= torchSpark;
        if (spark) torchSpark = realTime + 0.05f;
        foreach (var man in torchBearers)
        {
            if (!man.Active || (man.Team == 1 && deploying && !battle.Options.Scouted)) continue;
            var side = new Vector2(-MathF.Sin(man.ViewFacing), MathF.Cos(man.ViewFacing)) * 0.32f;
            var hand = man.Pos + side;
            float up = TorchUp(man);
            torchAt.Add(new Vector3(hand.X, battle.Terrain.Height(man.Pos) + up, hand.Y));
            torchMen.Add((Vector2.DistanceSquared(man.Pos, look), man));
            if (!spark || torchMen[^1].Far > 90 * 90) continue;
            Spray(hand, up, 1, new Color(255, 150, 50), 0.15f, 0.25f, 0.5f, false);
        }
        torchMen.Sort((a, b) => a.Far.CompareTo(b.Far));
        int lit = 0;
        for (int c = 0; c < torchMen.Count && lit < sh.Lamps.Length; c++)
        {
            var man = torchMen[c].Man;
            bool crowded = false; // companies locked together would stack their light into a white blot
            for (int j = 0; j < lit; j++)
                crowded |= Vector2.DistanceSquared(man.Pos, new Vector2(sh.Lamps[j].X, sh.Lamps[j].Z)) < 121;
            if (crowded) continue;
            int i = lit++;
            float flick = 0.88f + 0.12f * MathF.Sin(realTime * 13 + man.Pos.X * 1.7f) * MathF.Sin(realTime * 7.3f + i);
            sh.Lamps[i] = new Vector4(man.Pos.X, battle.Terrain.Height(man.Pos) + TorchUp(man), man.Pos.Y, dark * flick);
        }
    }
}

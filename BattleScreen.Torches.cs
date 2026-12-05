using Microsoft.Xna.Framework;

namespace Ironfield;

/// Torches in a night battle: some men of each company hold one up. Drawing only; the sim never sees them.
sealed partial class BattleScreen
{
    readonly List<(float Far, Unit Man)> torchMen = new();
    float torchSpark;
    readonly List<Vector3> torchAt = new();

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

    /// Light the eight carriers nearest what the eye looks at and throw their flames. None by day, on Low quality or in rain.
    void SetTorches(Shading sh)
    {
        Array.Clear(sh.Lamps);
        torchAt.Clear();
        float dark = MathHelper.Clamp(Sky.Night * 2, 0, 1) * MathHelper.Clamp(1 - Sky.Rain * 1.5f, 0, 1);
        if (dark <= 0.05f || quality == Quality.Low) return;
        if (battle.AtSea) dark *= 0.65f; // pale decks throw it back: full light washes the men white
        torchMen.Clear();
        var ahead = eye + new Vector3(-view.M13, -view.M23, -view.M33) * 16; // light what is looked at, not what is behind
        var look = new Vector2(ahead.X, ahead.Z);
        foreach (var squad in battle.Squads)
            for (int k = 3; k < squad.Units.Count; k += 12) // one man in twelve could carry one
                if (squad.Units[k].Active)
                    torchMen.Add((Vector2.DistanceSquared(squad.Units[k].Pos, look), squad.Units[k]));
        torchMen.Sort((a, b) => a.Far.CompareTo(b.Far));
        bool spark = realTime >= torchSpark;
        if (spark) torchSpark = realTime + 0.05f;
        int lit = 0;
        foreach (var v in battle.Vessels.OrderBy(v => Vector2.DistanceSquared(v.Pos, look))) // at sea the lanterns are the only light
        {
            if (lit + 2 > sh.Lamps.Length) break;
            if (!v.Afloat || v.Sinking > 0) continue;
            foreach (var at in new[] { LanternAt(v), MastLanternAt(v) })
                sh.Lamps[lit++] = new Vector4(at.X, at.Y, at.Z, dark);
        }
        for (int c = 0; c < torchMen.Count && lit < sh.Lamps.Length && !battle.AtSea; c++)
        {
            var man = torchMen[c].Man;
            bool crowded = false; // companies locked together would stack their light into a white blot
            for (int j = 0; j < lit; j++)
                crowded |= Vector2.DistanceSquared(man.Pos, new Vector2(sh.Lamps[j].X, sh.Lamps[j].Z)) < 121;
            if (crowded) continue;
            int i = lit++;
            float up = man.Mounted ? 3.5f : 2.5f;
            float flick = 0.88f + 0.12f * MathF.Sin(realTime * 13 + i * 1.7f) * MathF.Sin(realTime * 7.3f + i);
            sh.Lamps[i] = new Vector4(man.Pos.X, battle.Terrain.Height(man.Pos) + up, man.Pos.Y, dark * flick);
            torchAt.Add(new Vector3(sh.Lamps[i].X, sh.Lamps[i].Y, sh.Lamps[i].Z));
            if (!spark) continue;
            Spray(man.Pos, up, 1, new Color(255, 150, 50), 0.15f, 0.25f, 0.5f, false);
            Spray(man.Pos, up, 1, new Color(255, 232, 150), 0.08f, 0.15f, 0.26f, false);
        }
    }
}

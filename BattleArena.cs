using Microsoft.Xna.Framework;

namespace Ironfield;

/// Battle extensions for Living World playable arenas: Night Vigil wave survival (docs/pre-demo/LIVING_WORLD.md LW8).
public sealed partial class Battle
{
    int vigilWavesSpawned;

    /// Called by CheckEnd: during a Night Vigil, clearing a wave raises the next wave of the Unquiet until dawn breaks.
    bool CheckVigilWave()
    {
        if (Options.VigilWaves <= 0 || vigilWavesSpawned >= Options.VigilWaves) return false;
        if (Units.Any(u => u.Team == 1 && u.Active && !u.Routing)) return false;

        vigilWavesSpawned++;
        bool final = vigilWavesSpawned >= Options.VigilWaves;
        bool solo = Squads.All(s => s.Team != 0 || s.Alive == 0);
        int skels = solo ? 3 + vigilWavesSpawned : 6 + vigilWavesSpawned * 2;
        int draugs = solo ? 1 + vigilWavesSpawned : 3 + vigilWavesSpawned;

        float ang = vigilWavesSpawned * 2.1f;
        var p1 = new Vector2(MathF.Cos(ang) * 24f, MathF.Sin(ang) * 24f);
        var p2 = new Vector2(MathF.Cos(ang + MathF.PI) * 24f, MathF.Sin(ang + MathF.PI) * 24f);

        var s1 = AddSquad(1, Troops.Get("skeleton"), skels, p1, Math.Min(6, skels), Vector2.Normalize(-p1), new Company("skeleton", skels, "infantry", -1, "Risen Dead", 95));
        s1.Order = Order.Charge;
        var s2 = AddSquad(1, Troops.Get("ghoul"), draugs, p2, Math.Min(4, draugs), Vector2.Normalize(-p2), new Company("ghoul", draugs, "infantry", -1, "Barrow Draugs", 95));
        s2.Order = Order.Charge;

        Sound(Cue.RaiseDead, p1);
        Log(final
            ? "FINAL WAVE! Hold the shrine until the Grey Light breaks!"
            : $"Wave {vigilWavesSpawned + 1} of the Unquiet rises from the dark!");
        return true;
    }
}

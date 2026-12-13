using Microsoft.Xna.Framework;

namespace Ironfield;

/// BattleScreen: what the Black Flame looks like on Vespra's noble line (BattleHollow.cs, docs/pre-demo/TROOP_DESIGN.md), on the spell
/// effects engine (Vfx.cs). I: embers lifting off the man; II: a ring of black fire at his feet and low black flames; III: a crown
/// of black flame over the helm. A company that has gone unfed has its flame sunk to ash-grey with a thin red mist, and a foe set
/// alight burns small black flames until it goes out. Drawing only.
partial class BattleScreen
{
    static readonly Color EmberPale = new(255, 200, 120), CharBlack = new(14, 6, 22);

    void HollowFx(float dt)
    {
        var eyeAt = new Vector2(eye.X, eye.Z);
        vfx.Deep = true; // deep colours keep their colour on grass
        foreach (var u in battle.Units)
        {
            if (!u.Active || u.HollowRank == 0 && u.ScorchDps <= 0) continue;
            float far = Vector2.DistanceSquared(u.Pos, eyeAt);
            if (far > 110 * 110) continue;
            if (u.ScorchDps > 0 && quality != Quality.Low && far < 50 * 50) Scorched(u, dt);
            if (u.HollowRank > 0) HollowMan(u, dt, far < 60 * 60 && quality != Quality.Low);
        }
        vfx.Deep = false;
    }

    static readonly Color PyreDeep = new(255, 110, 20), PyreBright = new(255, 196, 70);

    /// A foe the fire has caught: small flames and a few embers on him. Black from the Black Flame, orange from the Pyre's blades.
    void Scorched(Unit u, float dt)
    {
        float lift = u.Mounted ? 1.1f : 0;
        bool black = u.ScorchBy is { HollowRank: > 0 };
        var (from, to) = black ? (BlackDeep, Black) : (PyreDeep, PyreBright);
        for (int i = vfx.Rate(5, dt); i > 0; i--)
            vfx.Add(new FxPart
            {
                Kind = FxKind.Flame, Pos = vfx.At(u.Pos + vfx.Disc(0.3f), vfx.R(0.2f, 1.3f) + lift), Vel = new Vector3(0, vfx.R(0.8f, 1.6f), 0),
                Life = vfx.R(0.3f, 0.55f), Size = vfx.R(0.14f, 0.26f), Grow = -0.25f, From = from, To = to, Bright = black ? 1.1f : 1.8f, Seed = vfx.R(),
            });
        for (int i = vfx.Rate(3, dt); i > 0; i--)
            vfx.Add(new FxPart
            {
                Kind = FxKind.Mote, Pos = vfx.At(u.Pos + vfx.Disc(0.4f), vfx.R(0.3f, 1.4f) + lift), Vel = new Vector3(0, vfx.R(0.5f, 1.4f), 0),
                Life = vfx.R(0.5f, 1f), Size = vfx.R(0.04f, 0.07f), From = EmberPale, To = Ember, Bright = 2.4f, Seed = vfx.R(), Pivot = u.Pos, Swirl = 1.5f,
            });
    }

    /// One man of the Black Flame, this frame.
    void HollowMan(Unit u, float dt, bool near)
    {
        int rank = u.HollowRank;
        float lift = u.Mounted ? 1.1f : 0, breath = 0.85f + 0.15f * MathF.Sin(valourClock * 2.7f + u.Index);
        if (battle.HollowStarved(u))
        {
            // The flame has sunk: ash-grey, and a thin red mist off him. Nothing at his feet until he strikes or is struck.
            vfx.Decal(FxKind.Glow, u.Pos, 0.9f, Soot * 0.3f, 1f, 0);
            if (near)
                for (int i = vfx.Rate(1.2f + rank, dt), k = 0; i > 0; i--, k++)
                    Puff(u.Pos + vfx.Disc(0.4f), vfx.R(0.3f, 1.4f) + lift, new Vector3(0, vfx.R(0.2f, 0.6f), 0), k % 2 == 0 ? Soot : Blood * 0.5f, vfx.R(0.25f, 0.45f), vfx.R(0.8f, 1.4f), 0.5f, 0.45f);
            return;
        }
        if (rank >= 2)
        {
            // A ring of black fire at his feet, the size of the trickle it burns foes with.
            vfx.Decal(FxKind.Pool, u.Pos, 0.75f + 0.2f * rank, CharBlack * (0.8f * breath), 1f, 0.45f, 0, 0.4f);
            vfx.Decal(FxKind.Rune, u.Pos, 0.7f + 0.3f * rank, Black * (0.4f * breath), 1.2f, 1, valourClock * 0.4f + u.Index, 0.2f);
        }
        // A glow on the man himself, which reads in daylight where the ground does not: over the helm from III.
        if (rank >= 3 && !(u.IsPlayer && IsFirstPerson)) vfx.Sprite(FxKind.Glow, vfx.At(u.Pos, 1.95f + lift), 1.15f, Black * (0.5f * breath), 1.6f);
        if (!near) return;
        for (int i = vfx.Rate(2f + 2.5f * rank, dt); i > 0; i--) // embers lifting off him
            vfx.Add(new FxPart
            {
                Kind = FxKind.Mote, Pos = vfx.At(u.Pos + vfx.Disc(0.5f), vfx.R(0.5f, 1.7f) + lift), Vel = new Vector3(0, vfx.R(0.5f, 1.6f), 0),
                Life = vfx.R(0.8f, 1.5f), Size = vfx.R(0.04f, 0.08f), From = EmberPale, To = Ember, Bright = 2.6f, Seed = vfx.R(), Pivot = u.Pos, Swirl = 2f,
            });
        if (rank >= 2)
            for (int i = vfx.Rate(4 + 3 * rank, dt); i > 0; i--) // low black flames at his feet
                vfx.Add(new FxPart
                {
                    Kind = FxKind.Flame, Pos = vfx.At(u.Pos + vfx.Disc(0.4f + 0.2f * rank), vfx.R(0.05f, 0.5f) + lift), Vel = new Vector3(0, vfx.R(0.7f, 1.5f), 0),
                    Life = vfx.R(0.35f, 0.7f), Size = vfx.R(0.2f, 0.36f), Grow = -0.25f, From = BlackDeep, To = Black, Bright = 1.2f, Seed = vfx.R(),
                });
        if (rank >= 3)
            for (int i = vfx.Rate(9, dt); i > 0; i--) // a crown of black flame over his helm
            {
                var ring = vfx.Disc(0.28f);
                vfx.Add(new FxPart
                {
                    Kind = FxKind.Flame, Pos = vfx.At(u.Pos + ring, vfx.R(1.7f, 1.95f) + lift), Vel = new Vector3(ring.X * 0.6f, vfx.R(0.9f, 1.7f), ring.Y * 0.6f),
                    Life = vfx.R(0.4f, 0.75f), Size = vfx.R(0.2f, 0.34f), Grow = -0.25f, From = BlackDeep, To = Black, Bright = 1.3f, Seed = vfx.R(),
                });
            }
    }

    /// The Black Flame's moments (BattleHollow.cs): a blow that scorches, a Knight's fire bursting as he falls. True if it was one.
    bool HollowFlash(string what, Vector2 at, float radius)
    {
        switch (what)
        {
            case "scorch":
                Spray(at, 0.9f, 5, Black, 2.2f, 0.45f, 0.1f, false);
                Motes(at, 0.4f, 3, EmberPale, Ember, 1.8f, 0.07f, 0.9f);
                return true;
            case "hollow:burst":
                AddRipple(at, 0.4f, radius, 0.5f, Black);
                Spray(at, 0.3f, 26, BlackDeep, 4.5f, 0.8f, 0.14f, false);
                Spray(at, 0.3f, 16, Ember, 5f, 0.7f, 0.08f, false);
                Motes(at, radius * 0.5f, 14, EmberPale, Ember, 2.4f, 0.09f, 1.1f);
                if (Vector2.Distance(at, new Vector2(eye.X, eye.Z)) < 40) Kick(0.12f);
                return true;
        }
        return false;
    }
}

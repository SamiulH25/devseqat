using Microsoft.Xna.Framework;

namespace Ironfield;

/// BattleScreen: the field's answer round a captain of Valour (docs/archive/SPECTACLE.md S4-S6): the Black Flame, a clash of
/// champions dimming the field, a charge of horse taking the battle's beat. Valour itself is drawn in BattleScreen.ValourFx.cs. Drawing only.
partial class BattleScreen
{
    float clashSpark, chargeLook, warpNow;

    /// The order whose aura you carry, or "".
    string AuraOrder
    {
        get
        {
            if (battle.Mad) return "hollow";
            return battle.Options.Motif;
        }
    }

    void ResetLadder() { clashSpark = chargeLook = warpNow = 0; }

    /// Each frame: the tier's marks round you, the clash, the Black Flame, a charge worth the beat.
    void LadderFx(float dt)
    {
        var p = battle.Player;
        if (battle.Mad && p.Active && fx.NextSingle() < dt * 30) // black fire off you
            Spray(p.Pos + Jitter(0.4f), 0.4f + fx.NextSingle() * 1.4f, 1, fx.Next(3) == 0 ? new Color(20, 8, 24) : new Color(110, 40, 150), 0.3f, 0.9f, 0.12f, false, 0, -1.6f);
        warpNow += ((battle.Mad && quality != Quality.Low ? 1 : 0) - warpNow) * MathF.Min(1, dt * 2);
        ClashFx(dt);
        ChargeBeat(dt);
    }

    /// A clash of champions: the field dims round the ring, sparks leap where the blades meet.
    void ClashFx(float dt)
    {
        if (!battle.ClashOn) return;
        Omen(0.4f);
        clashSpark -= dt;
        var e = battle.EnemyCaptain;
        if (clashSpark <= 0 && battle.Player.Active && e.Active)
        {
            clashSpark = 0.45f + fx.NextSingle() * 0.4f;
            var mid = (battle.Player.Pos + e.Pos) / 2;
            ClashSparkFx(mid);
        }
    }

    /// Your horse going in at the gallop against a formed company, close to the eye: the battle's beat, if it is unspent.
    void ChargeBeat(float dt)
    {
        chargeLook -= dt;
        if (chargeLook > 0 || beats.Spent) return;
        chargeLook = 0.25f;
        var c = new Vector2(eye.X, eye.Z);
        foreach (var s in battle.Squads)
        {
            if (s.Team != 0 || !s.Cavalry || s.Order != Order.Charge || s.Alive < 8) continue;
            if (Vector2.Distance(s.Center, c) > 70 && !selected.Contains(s)) continue;
            float speed = s.Units.Where(u => u.Active && u.Mounted).Select(u => u.Speed).DefaultIfEmpty(0).Average();
            if (speed < 8) continue;
            foreach (var f in battle.Squads)
                if (f.Team == 1 && f.Alive >= 8 && !f.Cavalry && f.Formed > 0.7f && Vector2.Distance(f.Center, s.Center) < 14)
                {
                    Beat(BeatKind.Charge, (s.Center + f.Center) / 2, $"{s.Name.ToUpperInvariant()} CHARGE HOME", 2.2f);
                    return;
                }
        }
    }
}

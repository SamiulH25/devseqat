using System;
using Microsoft.Xna.Framework;

namespace Ironfield;

/// The Collegium's gunpowder on screen: the flash and smoke of a shot, and its shot run.
sealed partial class BattleScreen
{
    /// A gonne fires: a flash and sparks at the muzzle, then a bank of smoke rolling off downwind.
    void GunshotFx(Vector2 at, Vector2 dir, float height)
    {
        var muzzle = new Vector3(at.X + dir.X * 0.95f, battle.Terrain.Height(at) + height, at.Y + dir.Y * 0.95f);
        var ahead = new Vector3(dir.X, 0, dir.Y);
        var wind = new Vector3(Shading.Wind.X, 0, Shading.Wind.Y);
        motes.Add(new Mote { Pos = muzzle, Life = 0.09f, Max = 0.09f, Size = 0.55f, Col = new Color(255, 196, 80) });
        motes.Add(new Mote { Pos = muzzle + ahead * 0.35f, Life = 0.07f, Max = 0.07f, Size = 0.3f, Col = new Color(255, 244, 205) });
        int puffs = quality == Quality.Low ? 2 : 9;
        for (int i = 0; i < puffs && motes.Count < 1500; i++)
        {
            float life = 1.8f + fx.NextSingle() * 1.4f;
            var vel = ahead * (0.2f + i * 0.35f) + wind * 0.6f + new Vector3(fx.NextSingle() - 0.5f, 0.15f + fx.NextSingle() * 0.4f, fx.NextSingle() - 0.5f) * 0.5f;
            int grey = 170 + fx.Next(50);
            motes.Add(new Mote { Pos = muzzle + ahead * (i * 0.12f), Vel = vel, Life = life, Max = life, Size = 0.42f, Grow = 0.7f, Col = new Color(grey, grey - 5, grey - 14) });
        }
        if (quality == Quality.Low) return;
        for (int i = 0; i < 5; i++)
            motes.Add(new Mote { Pos = muzzle, Vel = ahead * (3 + fx.NextSingle() * 4) + new Vector3(fx.NextSingle() - 0.5f, fx.NextSingle() - 0.3f, fx.NextSingle() - 0.5f) * 2, Life = 0.25f, Max = 0.25f, Size = 0.04f, Col = new Color(255, 170, 60), Heavy = true });
    }

    /// Three companies of gunners, one a tier, over a line of shields; run until the first balls are away.
    void GunpowderScene()
    {
        battle = Battle.Empty(5);
        SetWorld();
        var b = battle;
        int i = 0;
        foreach (var id in new[] { "ghulam_foot", "faris_foot", "mamluk_foot" })
            b.AddSquad(0, Troops.Get(id), 6, new Vector2((i++ - 1) * 7, 0), 6, Vector2.UnitY);
        b.AddSquad(1, Troops.Get("brevon_fyrd"), 30, new Vector2(0, 24), 15, -Vector2.UnitY).Order = Order.Hold;
        b.Player.Pos = new Vector2(0, -30);
        b.EnemyCaptain.Pos = new Vector2(0, 60);
        ResetMagicFx();
        paused = hudHidden = true;
        SetCommand(true);
        blend = 1;
        camFocus = new Vector2(0, 2);
        camYaw = 0.35f;
        camPitch = 0.24f;
        zoom = 11;
        for (int n = 0; n < 600 && !b.Flashes.Exists(f => f.What == "gunshot"); n++) b.Update(1 / 60f);
        for (int n = 0; n < 2; n++) b.Update(1 / 60f);
        GunpowderRun(1 / 60f);
    }

    /// Runs the fight and its effects on by `seconds`.
    void GunpowderRun(float seconds)
    {
        for (float t = 0; t < seconds - 0.001f; t += 1 / 60f)
        {
            if (seconds > 0.05f) battle.Update(1 / 60f);
            Effects(1 / 60f);
            SpectacleFrame(1 / 60f);
        }
        foreach (var u in battle.Units) { u.ViewFacing = u.Facing; u.ViewHeading = u.Heading; }
    }
}

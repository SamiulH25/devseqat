using System;
using Microsoft.Xna.Framework;

namespace Ironfield;

/// The men on a great beast's platform. Each is a `Unit` of his own (mark, aim, ammunition, wounds) carried by the beast's
/// driver in `Unit.Crew`. They are not in `Units` or a company's roll: the beast is one man on the books, so they live and go
/// with it. The driver steers and throws nothing while either of them can.
public partial class Battle
{
    /// Where each stands on the platform, in metres from the driver: across, and behind.
    static readonly Vector2[] CrewPosts = { new(-0.39f, 0.60f), new(0.39f, 0.98f) };

    bool anyCrew;

    /// Man a beast that carries a platform (also used by the troop pictures, which have no battle).
    internal static void SeatCrew(Unit driver)
    {
        float deck = driver.Horse?.Deck ?? 0;
        if (deck <= 0) return;
        driver.Crew = new Unit[CrewPosts.Length];
        for (int i = 0; i < CrewPosts.Length; i++)
            driver.Crew[i] = new Unit
            {
                Type = driver.Type, Team = driver.Team, Squad = driver.Squad, Home = driver.Home, Palette = driver.Palette, Mods = driver.Mods,
                Index = 1_000_000 + driver.Index * CrewPosts.Length + i, // clear of every man in `Units`
                Deck = deck, Hp = driver.Type.MaxHp * 0.7f, Ammo = driver.Type.Ammo, Cooldown = 1.5f + i * 1.1f, EnemyDist = 999,
            };
        PlaceCrew(driver);
        foreach (var m in driver.Crew) m.Facing = m.ViewFacing = m.Heading = m.ViewHeading = driver.Heading;
    }

    static void PlaceCrew(Unit driver)
    {
        var ahead = driver.HeadingDir;
        var across = new Vector2(-ahead.Y, ahead.X);
        for (int i = 0; i < driver.Crew!.Length; i++)
        {
            var m = driver.Crew[i];
            m.Pos = driver.Pos + across * CrewPosts[i].X - ahead * CrewPosts[i].Y;
            m.Heading = driver.Heading;
        }
    }

    void UpdateCrew(Unit driver, float dt)
    {
        if (!driver.Mounted) { driver.Crew = null; driver.Ammo = 0; return; } // the beast is down: the platform with it
        PlaceCrew(driver);
        var s = driver.Squad;
        int left = 0;
        foreach (var m in driver.Crew!)
        {
            if (m.Hp <= 0) continue;
            m.Squad = s; // companies fold and split
            m.HitFlash = MathF.Max(0, m.HitFlash - dt);
            m.Cooldown -= dt;
            TickAction(m, dt);
            left = Math.Max(left, m.Ammo);

            // His own mark: kept while it stands and is in reach, else the nearest foe he can see.
            if ((m.CrewLook -= dt) <= 0 || m.Target is { Active: false })
            {
                m.CrewLook = 0.5f;
                if (m.Target is not { Active: true } t || Vector2.Distance(m.Pos, t.Pos) > m.Type.Range)
                    m.Target = CrewMark(m);
            }
            var mark = m.Target;
            m.EnemyDist = mark == null ? 999 : Vector2.Distance(m.Pos, mark.Pos);
            if (mark == null) { m.Facing = driver.Heading; continue; }
            m.Face(mark.Pos - m.Pos);
            if (driver.Routing || s is { FireAtWill: false } || m.Ammo <= 0 || m.Cooldown > 0 || m.Action != UnitAction.None) continue;
            if (m.EnemyDist > 4 && m.EnemyDist < m.Type.Range && (s == null || !HoldsFire(s, mark))) DrawAndShoot(m, mark);
        }
        driver.Ammo = left; // out of pots or out of crew, the beast closes and tramples
    }

    Unit? CrewMark(Unit m)
    {
        Unit? best = null;
        float near = m.Type.Range * m.Type.Range;
        foreach (var t in Units)
        {
            if (t.Team == m.Team || !t.Active) continue;
            float d = Vector2.DistanceSquared(m.Pos, t.Pos);
            if (d < near && d > 16 && Visible(t, m.Team)) (best, near) = (t, d);
        }
        return best;
    }

    /// A missile passing at the platform's height: the man it strikes, if any.
    bool CrewHit(Projectile p, Unit driver, Vector2 from, Vector2 to, float prevY)
    {
        foreach (var m in driver.Crew!)
        {
            if (m.Hp <= 0 || DistToSegmentK(m.Pos, from, to, out float k) > 0.36f) continue;
            float h = MathHelper.Lerp(prevY, p.Pos.Y, k) - Terrain.Height(driver.Pos) - m.Deck;
            if (h < 0 || h > 1.8f) continue;
            m.Hp -= MathF.Max(1, p.Damage - m.Type.Armor * 0.5f);
            m.HitFlash = 0.15f;
            if (m.Hp <= 0) m.Seated = true; // slumped against the rail
            return true;
        }
        return false;
    }
}

using Microsoft.Xna.Framework;

namespace Ironfield;

/// Battle: the standards fought over (docs/pre-demo/BANNERS.md BN7), with `BattleOptions.Standards`. The enemy's bearer stands with the
/// company nearest their captain. A standard falls with its bearer, or when he runs. Yours to take: stand over theirs, or
/// hold the ground it lies on with no foe at hand. They may take yours the same way. One that is taken is not raised again.
partial class Battle
{
    public struct Standard { public Unit? Bearer; public bool Up, Down, Taken; public Vector2 Pos; public float FellAt, Seize; }
    public Standard FoeStandard;
    /// They have your banner: it does not rise again this battle.
    public bool BannerTaken;
    float bannerSeize;

    public const float SeizeTime = 2.5f, TakenMoraleHit = 6, SeizeReach = 2.2f, StandardGuard = 4;

    void SetupFoeStandard()
    {
        if (!Options.Standards || Options.Duel || Options.Tournament || Options.Leaderless) return;
        var squad = Squads.Where(s => s.Team == 1 && s.Units.Any(u => !u.Hero && !u.IsLeader))
            .OrderBy(s => Vector2.DistanceSquared(s.Centroid(), EnemyCaptain.Pos)).FirstOrDefault();
        if (squad?.Units.First(u => !u.Hero && !u.IsLeader) is not Unit b) return;
        FoeStandard = new Standard { Bearer = b, Up = true, Pos = b.Pos };
    }

    void UpdateFoeStandard(float dt)
    {
        ref var f = ref FoeStandard;
        if (f.Taken || !f.Up && !f.Down) return;
        if (f.Up)
        {
            if (f.Bearer is { Active: true, Routing: false } b) { f.Pos = b.Pos; return; }
            f.Pos = f.Bearer?.Pos ?? f.Pos;
            f.Up = false; f.Down = true; f.Bearer = null; f.FellAt = Time; f.Seize = 0;
            Shake(1, BannerMoraleHit);
            Log("Their standard falls!");
            Sound(Cue.Rout, f.Pos);
            return;
        }
        bool yours = Player.Active && Vector2.DistanceSquared(Player.Pos, f.Pos) < BannerReach * BannerReach;
        if (yours || Seized(0, f.Pos, ref f.Seize, dt))
        {
            f.Down = false; f.Taken = true;
            Shake(1, TakenMoraleHit);
            Log(yours ? "You take their standard!" : "Your men have taken their standard!");
            Sound(Cue.Horn, f.Pos);
            return;
        }
        if (Time - f.FellAt < BannerPickup || Raiser(1, f.Pos) is not Unit u) return;
        f.Bearer = u; f.Up = true; f.Down = false;
        Shake(1, -BannerMoraleHit / 2);
        Log("Their standard flies again.");
    }

    /// A standard lying where their men may go for it: theirs to raise, else yours to carry off.
    Vector2? StandardOnGround() => FoeStandard.Down ? FoeStandard.Pos : Options.Standards && BannerDown && !BannerTaken ? BannerPos : null;

    float standardTimer;
    /// Twice a second: their nearest four footmen with nobody at hand go for a fallen standard.
    void SendForStandard(float dt)
    {
        if ((standardTimer -= dt) > 0) return;
        standardTimer = 0.5f;
        foreach (var u in Units) u.ForStandard = false;
        if (StandardOnGround() is not Vector2 at) return;
        foreach (var u in Units.Where(u => u.Active && !u.Routing && u.Team == 1 && !u.IsLeader && !u.Hero && !u.Mounted && !u.Type.Wild && Vector2.DistanceSquared(u.Pos, at) < 16 * 16)
                     .OrderBy(u => Vector2.DistanceSquared(u.Pos, at)).Take(4))
            u.ForStandard = true;
    }

    /// Men of `team` stand over a fallen standard with none of the other side at hand to stop them, long enough to take it.
    bool Seized(int team, Vector2 at, ref float held, float dt)
    {
        bool have = false, barred = false;
        foreach (var u in Units)
        {
            if (!u.Active || u.Routing) continue;
            float d = Vector2.DistanceSquared(u.Pos, at);
            if (u.Team == team && d < SeizeReach * SeizeReach) have = true;
            else if (u.Team != team && d < StandardGuard * StandardGuard) { barred = true; break; }
        }
        held = have && !barred ? held + dt : 0;
        return held >= SeizeTime;
    }

    Unit? Raiser(int team, Vector2 at) => Units.Where(u => u.Team == team && u.Active && !u.Routing && !u.IsLeader && Vector2.DistanceSquared(u.Pos, at) < 16)
        .OrderBy(u => Vector2.DistanceSquared(u.Pos, at)).FirstOrDefault();

    void Shake(int team, float by)
    {
        foreach (var u in Units) if (u.Team == team && u.Active && !u.IsPlayer) u.Morale = MathF.Min(100, u.Morale - by);
    }
}

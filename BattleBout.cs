using Microsoft.Xna.Framework;

namespace Ironfield;

/// The yard bouts' own rules: a ring that puts a man out, first blood, and the sun (Campaign/ArenaDefs.cs).
public sealed partial class Battle
{
    void UpdateBout(float dt)
    {
        if (Options.RingRadius <= 0 && Options.YieldBelow <= 0 && Options.SunSap <= 0) return;
        foreach (var u in Units)
        {
            if (!u.Active) continue;
            if (Options.SunSap > 0) u.Stamina = MathF.Min(u.Stamina, MathF.Max(25, 100 - Options.SunSap * Time));
            if (Options.YieldBelow > 0 && u.Hp < u.Type.MaxHp * Options.YieldBelow) Out(u, "yields at first blood");
            else if (Options.RingRadius > 0 && Reach(u.Pos) > Options.RingRadius)
            {
                // A man with his wits keeps inside the marks; one reeling is carried over them. You mind your own feet.
                if (u.IsPlayer || u.Action == UnitAction.Stagger) Out(u, "is out of the ring");
                else u.Pos *= Options.RingRadius / Reach(u.Pos);
            }
        }
    }

    float Reach(Vector2 p) => Options.SquareRing ? MathF.Max(MathF.Abs(p.X), MathF.Abs(p.Y)) : p.Length();

    void Out(Unit u, string how)
    {
        u.Fled = true; // off the field, unhurt: the bout counts him as beaten
        Log(u.IsPlayer ? $"You {how.Replace("yields", "yield").Replace("is out", "are out")}." : $"{(u.Team == 0 ? "Your man" : "A foe")} {how}.");
    }
}

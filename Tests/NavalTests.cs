using Microsoft.Xna.Framework;

namespace Ironfield;

/// War at sea (docs/post-demo/NAVAL.md NV0).
public static partial class SelfTest
{
    static (Battle B, Vessel A, Vessel Z) SeaFight(int seed, float state, bool charge)
    {
        var b = Battle.SeaSpike(seed, state, charge);
        return (b, b.Vessels[0], b.Vessels[1]);
    }

    static void SailFor(Battle b, float seconds)
    {
        for (int i = 0; i < seconds * 60; i++) b.Update(1 / 60f);
    }

    static void DecksHold()
    {
        int swept = 0, over = 0, crossed = 0, calmSwept = 0, calmWins = 0, roughWins = 0, calmLost = 0, roughLost = 0, calmDead = 0, roughDead = 0;
        for (int seed = 1; seed <= 20; seed++)
            foreach (float state in new[] { 0.15f, 1f })
            {
                var (b, a, z) = SeaFight(seed, state, true);
                for (int t = 0; t < 90 * 60; t++)
                {
                    b.Update(1 / 60f);
                    if (t % 30 != 0) continue;
                    foreach (var u in b.Units)
                        if (u.Active && u.Vessel != null)
                            Check(u.Vessel.Contains(u.Pos) || b.Planks.Any(p => p.Holds(u.Pos)) || b.Vessels.Any(v => Vector2.Distance(v.Clamp(u.Pos), u.Pos) < 0.05f),
                                $"seed {seed} sea {state}: a man stands off every deck at {u.Pos}");
                }
                var men = b.Units.Where(u => u.Vessel != null).ToList();
                int mine = men.Count(u => u.Team == 0 && u.Active), theirs = men.Count(u => u.Team == 1 && u.Active);
                int boarded = men.Count(u => u.Vessel != (u.Team == 0 ? a : z));
                int dead = men.Count(u => u.Dead);
                if (state < 0.5f) { calmSwept += b.SweptOver; calmDead += dead; if (mine > theirs) calmWins++; if (theirs > mine) calmLost++; }
                else { swept += b.SweptOver; over += b.Overboard; crossed += boarded; roughDead += dead; if (mine > theirs) roughWins++; if (theirs > mine) roughLost++; }
            }
        Console.WriteLine($"  sea fights over 20 seeds: calm dead {calmDead / 20f:0.0}, ahead {calmWins}/{calmLost}; rough dead {roughDead / 20f:0.0}, ahead {roughWins}/{roughLost}, " +
            $"overboard {over / 20f:0.0} (swell {swept / 20f:0.0}), boarded {crossed / 20f:0.0}");
        Check(calmSwept == 0, "the swell alone threw a man over in a calm");
        Check(crossed > 0, "nobody ever crossed the plank");
        Check(roughDead > 20 * 10, "the companies did not fight in a rough sea");
        Check(swept < roughDead / 4, "the swell is deciding the fights");
    }

    static void DeckRanksKeep()
    {
        float Error(Squad s) => s.Units.Average(u => Vector2.Distance(u.Pos, u.Slot));
        var (b, a, z) = SeaFight(3, 0, false);
        b.Planks.Clear();
        z.Pos = new(0, 60); // out of the way, so nobody stirs
        foreach (var u in b.Units) if (u.Team == 1 && u.Vessel == z) u.Pos += new Vector2(0, 52);
        b.Squads[^1].Anchor += new Vector2(0, 52);
        SailFor(b, 5);
        float still = Error(b.Squads[^2]);
        a.Speed = 5;
        a.Turn = 0.25f;
        SailFor(b, 12);
        float turning = Error(b.Squads[^2]);
        Check(Vector2.Distance(a.Pos, new(0, -8)) > 20 && a.Yaw > 2, "she did not sail and turn");
        Check(turning <= still * 1.5f + 0.05f, $"ranks broke in the turn: {turning:0.00} m against {still:0.00} still");
        var left = b.Squads[^2].Units.Where(u => !a.Contains(u.Pos)).ToList();
        Check(left.Count == 0, $"{left.Count} men were left behind by their ship");
    }

    static void CarryKnowsEveryPoint()
    {
        // Every point or direction a man or company holds is either carried by his ship or listed here as not needing it.
        string[] exemptUnit = { }, exemptSquad = { };
        var (b, a, _) = SeaFight(1, 0, false);
        var u = b.Squads[^2].Units[0];
        var s = b.Squads[^2];
        void Probe(object o, string[] exempt, Action reset)
        {
            foreach (var f in o.GetType().GetFields(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic))
            {
                if (f.FieldType != typeof(Vector2) && f.FieldType != typeof(Vector3) && f.FieldType != typeof(Vector2?) && f.FieldType != typeof(Vector3?) || exempt.Contains(f.Name)) continue;
                reset();
                var at = a.Pos + new Vector2(3, 1);
                Check(f.FieldType == typeof(Vector2), $"{o.GetType().Name}.{f.Name}: teach this test and Carry its type");
                f.SetValue(o, at);
                b.Carry(a, a.Pos + new Vector2(10, 0), a.Yaw + 0.5f);
                Check(Vector2.Distance((Vector2)f.GetValue(o)!, at) > 0.1f, $"{o.GetType().Name}.{f.Name} is left behind when the ship moves");
            }
        }
        void Reset() { u.Vessel = a; s.Anchor = a.Pos; }
        Probe(u, exemptUnit, Reset);
        Probe(s, exemptSquad, () => { });
    }

    static void SeaReplayExact()
    {
        string Fought()
        {
            var (b, a, _) = SeaFight(7, 1, true);
            a.Speed = 0.2f;
            SailFor(b, 40);
            return string.Join(';', b.Units.Select(u => $"{u.Pos.X:R},{u.Pos.Y:R},{u.Hp:R}"));
        }
        Check(Fought() == Fought(), "a sea fight is not the same twice from one seed");
    }
}

using Microsoft.Xna.Framework;

namespace Ironfield;

/// Set pieces (docs/SETPIECES.md): the data holds together and a captain who does what is asked wins the village fight.
public static partial class SelfTest
{
    static void SetPieceBreather()
    {
        var def = SetPieceDef.Load("village");
        var b = Battle.Empty(def.Seed, SetPiece.Prepare(def, new BattleOptions()));
        var f = new SetPiece(b, def, "Adela", "sister");
        f.SkipCut();
        foreach (var id in def.Beats[0].Until.Joined) { b.Player.Pos = f.Group(id)!.Anchor; f.Update(); }
        Check(f.At == 1 && f.Waiting > 5 && f.Group("raiders")!.Order == Order.Hold, "the raiders hold back while you get ready");
        for (int i = 0; i < 60 * 13 && f.Waiting > 0; i++) { b.Update(1 / 60f); f.Update(); }
        Check(f.Group("raiders")!.Order == Order.Charge, "then they come");
    }

    static Vector2 CartAt(SetPiece f, Battle b, SetPieceDef def, float along)
    {
        var p = def.Cart!.Path;
        float x = along * (p.Length - 1);
        int i = Math.Min((int)x, p.Length - 2);
        return Vector2.Lerp(b.Terrain.VillagePoint(p[i][0], p[i][1]), b.Terrain.VillagePoint(p[i + 1][0], p[i + 1][1]), x - i);
    }

    static void SetPieceVillage()
    {
        var def = SetPieceDef.Load("village");
        var bad = def.Validate().ToList();
        Check(bad.Count == 0, "village.json holds together: " + string.Join("; ", bad.Take(4)));
        var b = Battle.Empty(def.Seed, SetPiece.Prepare(def, new BattleOptions()));
        var f = new SetPiece(b, def, "Adela", "sister");
        Check(b.Terrain.Layout == FieldLayout.Village && f.At == 0 && f.Kin != null, "it opens in the village with your relative beside you");
        float limit = 600;
        var seen = new List<int>();
        bool met = false, broke = false;
        while (!f.Over && b.Time < limit)
        {
            if (f.Shot != null) f.SkipCut();
            // Stand in for the player: go where the goal is, and send everyone at whoever has come.
            var foe = b.Units.Where(u => u.Team == 1 && u.Active && !u.Routing).OrderBy(u => Vector2.Distance(u.Pos, b.Player.Pos)).FirstOrDefault();
            Vector2? to = f.Marks.Any() ? f.Marks.First().At : foe?.Pos;
            if (f.Beat.Until.Beaten.Contains("hunters"))
            {
                if (!met) Check(f.Group("hunters")!.Order == Order.Hold, "the men at the door wait there for you");
                met = true;
                to = foe?.Pos;
            }
            if (to is Vector2 t && Vector2.Distance(t, b.Player.Pos) > 1.5f) b.Player.Pos += Vector2.Normalize(t - b.Player.Pos) * 0.07f;
            if (foe != null) foreach (var s in b.Commanded) if (s.Order == Order.Follow && Vector2.Distance(s.Centroid(), foe.Pos) < 30) s.Order = Order.Charge;
            if (foe == null) foreach (var s in b.Commanded) if (s.Order == Order.Charge) s.Order = Order.Follow;
            b.Player.Hp = b.Player.Type.MaxHp; // the stand-in cannot fight well; a player does
            b.Update(1 / 60f);
            f.Update();
            broke |= def.Groups.Where(g => g.Value.Team == 1).Select(g => f.Group(g.Key)).Any(s => s != null && s.Units.Count(u => u.Active) > s.Units.Count / 2 && s.Units.Any(u => u.Active && u.Routing));
            if (!seen.Contains(f.At)) seen.Add(f.At);
        }
        Check(f.Won, $"the village holds (beat {f.At}, {b.Time:0} s, {b.Units.Count(u => u.Team == 1 && u.Active)} raiders left)");
        Check(f.News.Count >= 2, "what happens is announced");
        Check(!broke, "no raider runs while most of his band still stands");
        Check(f.Fires.All(x => b.Terrain.Foliage.Any(h => h.Kind == FoliageKind.House && h.Pos == x)), "every fire takes a roof");
        Check(met && seen.Count == f.Steps + 1 && f.Fires.Count >= 2, "every beat is played");
        Check(f.Group("captive") != null && f.Group("chief")!.Units.All(u => !u.Dead), "the chief is taken alive");
        Check(!f.Flags.Contains("grain_saved") && !f.CartShown, "the grain is driven off");
        Check(Enumerable.Range(0, 41).All(i => !b.Terrain.Blocked(CartAt(f, b, def, i / 40f), 0.5f)), "the cart's road is clear");
        Console.WriteLine($"village: {b.Time:0} s, {f.Fallen} neighbours fell");
    }
}

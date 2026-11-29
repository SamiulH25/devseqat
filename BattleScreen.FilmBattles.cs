using Microsoft.Xna.Framework;

namespace Ironfield;

/// BattleScreen: the opening film's battle, staged. Left to the AI, the fight was wherever it happened to be when a shot came
/// round; here each shot has its own clear field, with the companies put where the lens wants them and sent in on cue. The
/// blows, falls and horses are the sim's own.
partial class BattleScreen
{
    static readonly TerrainParams FilmGround = TerrainParams.Meadow with { HillsMin = 0, HillsMax = 0, Woods = 0, LoneTrees = 0, Bushes = 30, Layouts = new[] { FieldLayout.Open } };

    static Battle StagedField(float hour) => new(41, new ArmySpec("", 0, Array.Empty<Company>()), new ArmySpec("", 1, Array.Empty<Company>()),
        new BattleOptions { Lesson = true, Leaderless = true, PlayerOnFoot = true, AutoPlayer = true, Weather = new Weather(hour, 0, 0.1f), Ground = FilmGround });

    /// A row of companies abreast, facing the enemy, the middle of their front at `z`.
    static List<Squad> Row(Battle b, int team, float z, int cols, int men, params string[] troops)
    {
        var f = new Vector2(0, team == 0 ? 1 : -1);
        var made = new List<Squad>();
        float wide = cols * 1.25f + 2.5f;
        for (int i = 0; i < troops.Length; i++)
        {
            var t = Troops.Get(troops[i]);
            float w = t.Mount != null ? wide * 1.5f : wide;
            made.Add(b.AddSquad(team, t, men, new Vector2((i - (troops.Length - 1) / 2f) * w, z), cols, f));
        }
        return made;
    }

    static void Orrin(Battle b, Vector2 at)
    {
        b.Player.Pos = at;
        b.Player.Facing = b.Player.Heading = b.Player.ViewFacing = b.Player.ViewHeading = MathHelper.PiOver2;
        b.Player.Hp = b.Player.Type.MaxHp;
    }

    static void Roll(Battle b, float seconds) { for (float t = 0; t < seconds; t += 1 / 60f) b.Update(1 / 60f); b.Flashes.Clear(); b.Sounds.Clear(); }

    /// Two hosts drawn up, sixty metres apart.
    static Battle TheHosts()
    {
        var b = StagedField(8.2f);
        Row(b, 0, -28, 15, 60, "manor_foot", "men_at_arms", "men_at_arms", "manor_foot");
        Row(b, 0, -44, 15, 30, "crossbowmen", "crossbowmen");
        Row(b, 1, 28, 15, 60, "greatswords", "halberdiers", "greatswords", "halberdiers", "greatswords");
        Row(b, 1, 44, 15, 60, "longbowmen", "greatswords", "greatswords", "longbowmen");
        Row(b, 1, 64, 12, 36, "hobilars", "knights", "hobilars");
        Orrin(b, new Vector2(0, -20));
        return b;
    }

    /// A wedge of red horse at the gallop, a blue line waiting for them.
    static Battle TheCharge()
    {
        var b = StagedField(8.6f);
        var line = Row(b, 0, 0, 16, 64, "manor_foot", "men_at_arms", "manor_foot");
        var horse = Row(b, 1, 50, 12, 36, "knights", "hobilars");
        for (int i = 0; i < horse.Count; i++) { horse[i].Order = Order.Charge; horse[i].Target = line[1]; }
        Orrin(b, new Vector2(0, -14));
        Roll(b, 1.2f);
        return b;
    }

    /// The two lines at blows, four ranks deep.
    static Battle TheMelee()
    {
        var b = StagedField(10.5f);
        var blue = Row(b, 0, -2.5f, 14, 70, "manor_foot", "men_at_arms", "men_at_arms", "manor_foot");
        var red = Row(b, 1, 2.5f, 14, 70, "greatswords", "halberdiers", "greatswords", "greatswords");
        for (int i = 0; i < blue.Count; i++) { blue[i].Order = red[i].Order = Order.Charge; blue[i].Target = red[i]; red[i].Target = blue[i]; }
        Orrin(b, new Vector2(0, -1.5f));
        Roll(b, 3);
        return b;
    }

    /// Orrin a few paces before the line, fighting, the men behind looking on.
    Battle TheStand()
    {
        var b = StagedField(10.5f);
        Row(b, 0, -5, 14, 56, "men_at_arms", "manor_foot", "men_at_arms");
        Row(b, 1, 8, 14, 70, "greatswords", "halberdiers", "greatswords");
        var type = b.Player.Type;
        b.Player.Fled = true;
        b.Units.Remove(b.Player);
        var one = b.AddSquad(0, type, 1, Vector2.Zero, 1, Vector2.UnitY);
        var foes = b.AddSquad(1, Troops.Get("greatswords"), 3, new Vector2(0, 2.6f), 3, -Vector2.UnitY);
        one.Order = foes.Order = Order.Charge;
        one.Target = foes; foes.Target = one;
        filmOrrin = one.Units[0];
        filmOrrin.Hp = 2000; // not yet
        return b;
    }

    /// Noon: Vespra's line breaks and the blue companies follow, shouting.
    static Battle TheRout()
    {
        var b = StagedField(12.2f);
        var blue = Row(b, 0, -2.5f, 14, 56, "manor_foot", "men_at_arms", "men_at_arms", "manor_foot");
        var red = Row(b, 1, 2.5f, 14, 60, "greatswords", "halberdiers", "greatswords", "greatswords");
        for (int i = 0; i < blue.Count; i++) { blue[i].Order = red[i].Order = Order.Charge; blue[i].Target = red[i]; red[i].Target = blue[i]; }
        Orrin(b, new Vector2(0, -9));
        Roll(b, 14);
        foreach (var u in b.Units) if (u.Team == 1 && u.Active) { u.Routing = true; u.Morale = 0; u.Action = UnitAction.None; }
        foreach (var s in blue) s.Pursue = true;
        Roll(b, 1.2f);
        return b;
    }
}

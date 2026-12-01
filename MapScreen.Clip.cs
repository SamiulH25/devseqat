using Microsoft.Xna.Framework;

namespace Ironfield;

/// MapScreen: what a clip script asks of the map (Clip.cs): where things are, on the land and on the screen.
partial class MapScreen
{
    internal Campaign ClipCampaign => C;

    /// "town", "castle", "village" (nearest that lets you in), "castle!" (nearest enemy one), or a place's name.
    internal Settlement? ClipPlace(string what) => what switch
    {
        "castle!" => C.S.Settlements.Where(s => s.Kind == SettlementKind.Castle && C.Refuses(s)).OrderBy(s => Vector2.Distance(s.Pos, C.Player.Pos)).FirstOrDefault(),
        "town" or "castle" or "village" => C.S.Settlements.Where(s => s.Kind.ToString().Equals(what, StringComparison.OrdinalIgnoreCase) && !C.Refuses(s)).OrderBy(s => Vector2.Distance(s.Pos, C.Player.Pos)).FirstOrDefault(),
        _ when what.Contains(':') => C.S.Settlements.Where(s => s.Kind.ToString().Equals(what.Split(':')[0], StringComparison.OrdinalIgnoreCase) && Factions.PeopleOf(s.Culture) == what.Split(':')[1]).OrderBy(s => Vector2.Distance(s.Pos, C.Player.Pos)).FirstOrDefault(),
        _ => C.S.Settlements.FirstOrDefault(s => s.Name.Equals(what, StringComparison.OrdinalIgnoreCase)) ?? throw new Exception("no place " + what),
    };

    internal Vector2 ClipWho(string w) => w switch
    {
        "me" => C.Player.Pos,
        "foe" => C.S.Parties.Where(p => p != C.Player && !p.Down && C.Hostile(p, C.Player)).OrderBy(p => Vector2.Distance(p.Pos, C.Player.Pos)).First().Pos,
        _ when w.StartsWith("off:") => C.Player.Pos + new Vector2(float.Parse(w.Split(':')[1]), float.Parse(w.Split(':')[2])),
        _ => ClipPlace(w)!.Pos,
    };

    internal Vector2 ScreenOf(Vector2 at)
    {
        var v = gd.Viewport.Project(new Vector3(at.X, terrain.Height(at), at.Y), proj, view, Matrix.Identity);
        return new Vector2(v.X, v.Y);
    }
}

using Microsoft.Xna.Framework;

namespace Ironfield;

/// A ship's place in your fleet (the land divisions' posts, at sea). A posted ship works out her own orders until you give
/// her one of your own.
public enum SeaPost { None, Van, LeftWing, RightWing, Reserve }

public partial class Battle
{
    public const float WingOut = 45, ReserveBack = 45;

    /// Post a ship. Yours are recorded for the replay.
    public void PostShip(Vessel v, SeaPost post)
    {
        v.Post = post;
        if (Recording != null) (shipRecords ??= new()).Add(new Replay.ShipOrder { Ship = v.Id, Post = post });
    }

    /// Once a second, after the general: each posted ship takes the order her post calls for.
    void Squadrons()
    {
        foreach (var v in Vessels)
        {
            if (v.Post == SeaPost.None || v.Order == SeaOrder.Hand || !Fighting(v) || v.Squad == null) continue;
            var foes = Vessels.Where(o => o.Team != v.Team && Fighting(o)).ToList();
            if (foes.Count == 0) continue;
            var foe = foes.OrderBy(o => Vector2.DistanceSquared(o.Pos, v.Pos)).ThenBy(o => o.Id).First();
            if (Vessels.FirstOrDefault(o => o.Team != v.Team && Linked(v, o)) is { } grip) { Helm(v, SeaOrder.Board, grip, default); continue; }
            var friends = Vessels.Where(o => o.Team == v.Team && o != v && Fighting(o)).ToList();
            var middle = friends.Count == 0 ? v.Pos : friends.Aggregate(Vector2.Zero, (s, o) => s + o.Pos) / friends.Count;
            var theirs = foes.Aggregate(Vector2.Zero, (s, o) => s + o.Pos) / foes.Count;
            var ahead = Unit1(theirs - middle);
            switch (v.Post)
            {
                case SeaPost.Van: Helm(v, SeaOrder.Board, foe, default); break;
                case SeaPost.LeftWing or SeaPost.RightWing:
                {
                    // left as the fleet faces the foe: wide of them first, then in from the side
                    var left = new Vector2(ahead.Y, -ahead.X);
                    var wide = theirs + left * (v.Post == SeaPost.LeftWing ? WingOut : -WingOut);
                    bool round = Vector2.Distance(v.Pos, wide) < 15 || Vector2.Distance(v.Pos, foe.Pos) < 30 || v.Order == SeaOrder.Board;
                    Helm(v, round ? SeaOrder.Board : SeaOrder.Move, foe, wide);
                    break;
                }
                case SeaPost.Reserve:
                {
                    // wait astern until a friend is grappled by more men than she has, then go to her
                    Vessel? hard = null;
                    foreach (var f in friends)
                        if (foes.FirstOrDefault(o => Linked(f, o)) is { } on && Standing(on.Squad) > Standing(f.Squad)) { hard = on; break; }
                    if (hard != null || v.Order == SeaOrder.Board || friends.Count == 0) Helm(v, SeaOrder.Board, hard ?? (v.Target is { Afloat: true } t ? t : foe), default);
                    else Helm(v, SeaOrder.Move, null, middle - ahead * ReserveBack);
                    break;
                }
            }
        }
    }
}

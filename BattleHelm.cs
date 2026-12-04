using Microsoft.Xna.Framework;

namespace Ironfield;

/// You at sea (docs/post-demo/NAVAL.md NV4): your captain on his flagship's deck, the helm he can take, and drawing up
/// your ships before the fight.
public partial class Battle
{
    /// The ship you sailed out on; null when no captain is aboard (AI fights) or on land.
    public Vessel? Flagship;
    public bool AtHelm { get; private set; }
    float helmThrottle, helmSteer;
    bool boardedFirst;

    public const float HelmReach = 3, ShipZone = -40;

    /// Where the steering oar is.
    public static Vector2 HelmSpot(Vessel v) => v.World(new(-v.HalfLength * 0.7f, 0));

    void PutCaptainAboard()
    {
        if (Vessels.FirstOrDefault(v => v.Team == 0) is not { } v) return;
        Flagship = v;
        Player.Fled = false;
        Player.Horse = null;
        Player.Vessel = v;
        Player.Pos = v.World(new(-v.HalfLength * 0.62f, 0));
        Player.Facing = Player.Heading = Player.ViewFacing = Player.ViewHeading = v.Yaw;
    }

    public bool CanTakeHelm =>
        !AtHelm && Player.Active && Player.Vessel is { Team: 0 } v && Fighting(v) && !Linked(v) && Vector2.Distance(Player.Pos, HelmSpot(v)) < HelmReach;

    /// The use key at sea, and what the helm keys do while you hold it. Taking the movement keys: you stand to steer.
    void UpdateHelm(Unit p, ref PlayerInput inp, float dt)
    {
        if (AtHelm && (Commanding || p.Vessel is not { Team: 0 } on || !Fighting(on) || Vector2.Distance(p.Pos, HelmSpot(on)) > HelmReach + 1)) AtHelm = false;
        if (inp.Mount)
        {
            if (AtHelm) AtHelm = false;
            else if (CanTakeHelm) { AtHelm = true; helmThrottle = MathHelper.Clamp(p.Vessel!.Speed / MathF.Max(1, TopSpeed(p.Vessel, p.Vessel.Forward, out _)), 0.2f, 1); }
            inp.Mount = false; // no horses at sea
        }
        if (!AtHelm) return;
        helmThrottle = MathHelper.Clamp(helmThrottle + inp.Throttle * dt * 0.6f, 0, 1);
        helmSteer = MathHelper.Clamp(inp.Steer, -1, 1);
        inp.Move = Vector2.Zero;
        inp.Attack = inp.Block = inp.Dodge = inp.Bash = false;
    }

    /// While you steer, her heading and drive are yours instead of her order's.
    (Vector2 Heading, float Throttle)? Helmed(Vessel v) =>
        AtHelm && Player.Active && Player.Vessel == v
            ? (Vessel.Rotate(v.Forward, helmSteer * 0.9f), MathF.Max(helmThrottle, helmSteer != 0 ? 0.2f : 0)) : null;

    /// The first time you stand on an enemy's deck, those who came with you take heart.
    void FirstAcross()
    {
        if (boardedFirst || !Player.Active || Player.Vessel is not { } deck || deck.Team == Player.Team) return;
        boardedFirst = true;
        foreach (var u in Units)
            if (u.Active && u.Team == Player.Team && !u.IsPlayer && (u.Vessel == deck || u.Vessel == Flagship)) u.Morale = MathF.Min(100, u.Morale + 15);
        Log("First across! Your men take heart.");
    }

    /// Draw up before the fight: move and turn one of your ships behind your line, with all aboard her.
    public bool PlaceShip(Vessel v, Vector2 pos, float yaw)
    {
        if (Time > 0 || v.Team != 0) return false;
        // whole centimetres and milliradians, so that a replay puts her exactly where you did
        int x = (int)MathF.Round(pos.X * 100), y = (int)MathF.Round(Math.Clamp(pos.Y, -SeaRadius + 30, ShipZone) * 100), a = (int)MathF.Round(yaw * 1000);
        var to = new Vector2(x / 100f, y / 100f);
        if (to.Length() > SeaRadius - 20 || Depth(to) < v.Def.Draft + 0.3f) return false;
        if (Vessels.Any(o => o != v && o.Afloat && Vector2.Distance(o.Pos, to) < o.HalfBeam + v.HalfBeam + 2)) return false;
        Carry(v, to, a / 1000f);
        v.Ride(Sea!, Time);
        UpdateCentroids();
        if (Recording != null) (Recording.Setup ??= new()).Add(new[] { 2, v.Id, x, y, a });
        return true;
    }
}

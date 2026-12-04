using Microsoft.Xna.Framework;

namespace Ironfield;

/// The sailing view (docs/post-demo/NAVAL.md NV4): you drive your own ship from a chase camera. The board key leaves the
/// helm for the deck (and takes it again); the command view orders the others from above.
sealed partial class BattleScreen
{
    bool sailing, crossing;
    float sailDist = 30, sailYaw;

    /// At the helm: the fight view of a ship rather than of a man.
    bool Sailing => battle.AtSea && sailing && !command && !deploying && battle.CanSail;

    /// The other ships of your fleet, which the number keys speak to.
    List<Vessel> Consorts() => battle.Vessels.Where(v => v.Team == 0 && v.Afloat && !v.Struck && v.Squad != null && v != battle.Player.Vessel).ToList();

    /// The enemy ship you are looking at: the one nearest the middle of the view.
    Vessel? LookedShip()
    {
        var look = Forward(yaw);
        var from = battle.Player.Pos;
        return battle.Vessels.Where(v => v.Team != 0 && v.Afloat && !v.Struck && v.Sinking <= 0)
            .OrderByDescending(v => Vector2.Dot(Vector2.Normalize(v.Pos - from), look) - Vector2.Distance(v.Pos, from) / 2000).FirstOrDefault();
    }

    /// The board key and the fleet keys; they replace the land orders while you are on a deck.
    void SeaKeys()
    {
        if (command || deploying || !battle.Player.Active) return;
        if (ctl.Pressed(Act.Follow) && battle.CanSail)
        {
            // with a plank down it leads your people over; else it steps from helm to deck and back
            if (sailing && battle.BoardMark(battle.Player.Vessel!) != null) crossing = true;
            sailing = !sailing;
            if (sailing) TakeSailView();
            host.Audio?.Play(Cue.Order, 0.5f);
        }
        if (!Sailing) return;
        if (Pressed(Microsoft.Xna.Framework.Input.Keys.D1)) FleetOrder(SeaOrder.Follow, battle.Player.Vessel, "FOLLOW ME");
        if (Pressed(Microsoft.Xna.Framework.Input.Keys.D2) && LookedShip() is { } foe) FleetOrder(SeaOrder.Board, foe, "ATTACK THE " + foe.Name.ToUpperInvariant());
        if (Pressed(Microsoft.Xna.Framework.Input.Keys.D3)) FleetOrder(SeaOrder.Hold, null, "HOLD");
    }

    void FleetOrder(SeaOrder order, Vessel? target, string say)
    {
        var ships = Consorts();
        if (ships.Count == 0) { Prompt("NO OTHER SHIPS"); return; }
        foreach (var v in ships) battle.OrderShip(v, order, target);
        host.Audio?.Play(Cue.Order, 0.65f);
        Prompt("FLEET: " + say);
    }

    void TakeSailView()
    {
        if (battle.Player.Vessel is not { } v) return;
        yaw = sailYaw = v.Yaw;
        pitch = 0.55f; // over the sail
        sailDist = v.HalfLength * 2 + 24;
        skipMouse = true;
    }

    void SailControls(float dt)
    {
        var v = battle.Player.Vessel!;
        wheelOpen = capWheel = capDown = false;
        yaw += MathHelper.WrapAngle(v.Yaw - sailYaw); // the view comes round with her
        sailYaw = v.Yaw;
        battle.Input = new PlayerInput { Sail = true, Facing = yaw, Pitch = pitch };
        if (!IsActive) { skipMouse = true; return; }
        var c = new Point(GraphicsDevice.Viewport.Width / 2, GraphicsDevice.Viewport.Height / 2);
        var d = (ms.Position - c).ToVector2();
        if (!skipMouse)
        {
            float k = 0.0035f * ctl.Sensitivity;
            yaw += d.X * k;
            pitch = Math.Clamp(pitch + d.Y * k * (ctl.InvertY ? -1 : 1), 0.12f, 1.2f);
        }
        skipMouse = false;
        Inp.Warp(c.X, c.Y);
        sailDist = Math.Clamp(sailDist - (ms.ScrollWheelValue - pms.ScrollWheelValue) * 0.012f, 14, 90);
        battle.Input = new PlayerInput
        {
            Sail = true, Facing = yaw, Pitch = pitch,
            Throttle = ctl.Axis(Act.Forward, Act.Back),
            Steer = ctl.Axis(Act.Right, Act.Left),
            Hook = ctl.Down(Act.Dodge),
            Volley = ctl.Down(Act.Attack) ? SailAim() : null,
        };
    }

    /// Where the middle of the view meets the water: the mark your bows loose at.
    Vector2 SailAim() => GroundUnder(GraphicsDevice.Viewport.Width / 2, GraphicsDevice.Viewport.Height / 2);

    /// The mark of your bows, and the ship your hooks would take.
    void SailMarks()
    {
        if (!Sailing || battle.Player.Vessel is not { } v) return;
        var aim = SailAim();
        float range = v.Squad?.Units.Where(u => u.Active && u.Ammo > 0).Select(u => u.Type.Range).DefaultIfEmpty(0).Max() ?? 0;
        if (range > 0) DashedRing(aim, 3, Vector2.Distance(v.Pos, aim) <= range ? Gold : Color.Gray, 16);
        if (!battle.Held(v) && battle.HookMark(v) is { } mark) HullRing(mark, Gold, 2.5f);
        else if (battle.BoardMark(v) is { } held) HullRing(held, Foe, 2);
    }
}

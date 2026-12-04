using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace Ironfield;

/// Commanding ships (docs/post-demo/NAVAL.md NV4). The company you select is a ship: right-click water and she sails there,
/// right-click a foe for the ring of ways to fight her, right-click one of your own to lash to her. In deployment the right
/// button moves a ship, and a drag turns her too.
sealed partial class BattleScreen
{
    /// The enemy ship whose ring of orders is open, and where on screen.
    Vessel? seaRing;
    Point seaRingAt;

    /// Your ships that an order goes to: those of the companies chosen, else all of them.
    List<Vessel> OrderedShips()
    {
        var mine = battle.Vessels.Where(v => v.Team == 0 && v.Afloat && !v.Struck && v.Squad != null);
        var chosen = mine.Where(v => selected.Contains(v.Squad!)).ToList();
        return chosen.Count > 0 ? chosen : mine.ToList();
    }

    /// The ship at a point of the water, a little generously.
    Vessel? ShipAt(Vector2 p) =>
        battle.Vessels.Where(v => v.Afloat && Vector2.Distance(v.Clamp(p), p) < 3).OrderBy(v => Vector2.DistanceSquared(v.Pos, p)).FirstOrDefault();

    void SeaOrderShips(SeaOrder order, Vessel? target = null, Vector2 goal = default)
    {
        var ships = OrderedShips().Where(v => v != target).ToList();
        if (ships.Count == 0) return;
        var middle = ships.Aggregate(Vector2.Zero, (s, v) => s + v.Pos) / ships.Count;
        foreach (var v in ships)
            battle.OrderShip(v, order, target, order == SeaOrder.Move ? goal + (v.Pos - middle) : goal); // they keep their places
        host.Audio?.Play(Cue.Order, 0.65f);
        string what = order switch
        {
            SeaOrder.Move => "make sail", SeaOrder.Ram => "ram " + target?.Name, SeaOrder.Board => "board " + target?.Name,
            SeaOrder.Shoot => "shoot at " + target?.Name, SeaOrder.Burn => "burn " + target?.Name, SeaOrder.Pass => "pass close by " + target?.Name,
            SeaOrder.Lash => "lash to " + target?.Name, SeaOrder.Flee => "run for open water", _ => "hold",
        };
        if (!command) Prompt("SHIPS: " + what.ToUpperInvariant());
        battle.Log(string.Join(", ", ships.Select(v => v.Name)) + ": " + what);
    }

    /// The nearest enemy ship still fighting, to a point.
    Vessel? FoeShip(Vector2 from) =>
        battle.Vessels.Where(v => v.Team != 0 && v.Afloat && !v.Struck && v.Sinking <= 0).OrderBy(v => Vector2.DistanceSquared(v.Pos, from)).FirstOrDefault();

    /// The land orders, as far as they mean anything to a ship.
    void SeaCommand(Cmd c)
    {
        switch (c)
        {
            case Cmd.Charge or Cmd.Engage when OrderedShips() is { Count: > 0 } ships:
                var at = !command && LookFoe() is { Ship: { } looked } ? looked : FoeShip(ships[0].Pos);
                if (at != null) SeaOrderShips(SeaOrder.Board, at);
                break;
            case Cmd.Hold: SeaOrderShips(SeaOrder.Hold); break;
            case Cmd.FallBack: SeaOrderShips(SeaOrder.Flee, OrderedShips() is { Count: > 0 } s ? FoeShip(s[0].Pos) : null); break;
            default: battle.Log("At sea you order the ship; her people see to the rest."); break;
        }
    }

    /// The ring and the ship bar. True when the click was theirs.
    bool SeaLeftClick(Point p)
    {
        if (hud.SeaButtonAt(p) is SeaOrder order)
        {
            SeaOrderShips(order, seaRing ?? (order == SeaOrder.Flee && OrderedShips() is { Count: > 0 } s ? FoeShip(s[0].Pos) : null));
            seaRing = null;
            return true;
        }
        if (seaRing == null) return false;
        seaRing = null;
        return true;
    }

    /// The right button at sea; `from` is where it went down.
    void SeaRight(Vector2 from, Vector2 to)
    {
        seaRing = null;
        if (deploying)
        {
            if (OrderedShips() is not { Count: > 0 } ships) return;
            // one chosen ship goes where you press and heads along your drag; several move together
            var drag = to - from;
            var middle = ships.Aggregate(Vector2.Zero, (s, v) => s + v.Pos) / ships.Count;
            foreach (var v in ships)
                if (!battle.PlaceShip(v, from + (v.Pos - middle), drag.Length() > 4 ? MathF.Atan2(drag.Y, drag.X) : v.Yaw))
                    battle.Log(v.Name + " cannot lie there.");
            return;
        }
        if (ShipAt(to) is { } hit && !hit.Struck)
        {
            if (hit.Team != 0) { seaRing = hit; seaRingAt = ms.Position; return; }
            if (hit.Squad == null || !selected.Contains(hit.Squad)) { SeaOrderShips(SeaOrder.Lash, hit); return; }
        }
        OrderArrows(to);
        SeaOrderShips(SeaOrder.Move, goal: to);
    }

    /// A click on a deck of yours chooses that ship, even where no man stands.
    Squad? DeckPick(Vector2 p) => ShipAt(p) is { Team: 0 } v ? v.Squad : null;

    void SyncSeaHud()
    {
        if (seaRing is { Afloat: false } or { Struck: true } || !command) seaRing = null;
        hud.SeaRing = seaRing;
        hud.SeaRingAt = seaRingAt;
        hud.SeaShips = battle.AtSea ? OrderedShips().Count : 0;
    }

    void FrameFleet()
    {
        var mine = battle.Vessels.Where(v => v.Team == 0).ToList();
        if (mine.Count == 0) return;
        camFocus = mine.Aggregate(Vector2.Zero, (s, v) => s + v.Pos) / mine.Count + new Vector2(0, 20);
        camYaw = MathHelper.PiOver2;
        camPitch = 0.9f;
        zoom = 110;
    }

    void SeaTips()
    {
        if (deploying) Tips.Show("sea_deploy", "Draw up your fleet. Choose a ship, press the right button on water to put her there, and drag to turn her.\nShe stays behind the line. Press ENTER to begin.");
        else if (command) Tips.Show("sea_command", "You order ships. Right-click water to sail there. Right-click a foe: board, ram, shoot, burn or pass close.\nRight-click one of your own to lash to her. The streaks on the water show the wind.");
        else if (battle.Player.Active) Tips.Show("sea_deck", $"You are on your own deck. Stand at the stern and press {ctl.First(Act.Interact)} to take the helm.\nLeave it to fight: your ship master carries on with her last order.");
    }

    // ---------- marks on the water ----------

    void SeaLines()
    {
        if (!battle.AtSea) return;
        Vector3 At(Vector2 p, float up = 0.4f) => new(p.X, battle.Terrain.Height(p) + up, p.Y);
        if (deploying)
            for (float x = -Battle.SeaRadius + 40; x < Battle.SeaRadius - 40; x += 8)
                Band(At(new(x, Battle.ShipZone), 0.8f), At(new(x + 5, Battle.ShipZone), 0.8f), Sel * 0.8f);
        // the wind, as streaks on the water round what you look at
        if (command && battle.Wind != Vector2.Zero)
        {
            var dir = Vector2.Normalize(battle.Wind);
            var side = new Vector2(-dir.Y, dir.X);
            float len = 2 + 5 * battle.Wind.Length(), drift = battle.Time * 6 % 36;
            for (int i = -3; i <= 3; i++)
                for (int j = -3; j <= 3; j++)
                {
                    var p = new Vector2(MathF.Round(camFocus.X / 36) * 36 + i * 36, MathF.Round(camFocus.Y / 36) * 36 + j * 36) + dir * drift;
                    if (battle.VesselAt(p) != null) continue;
                    var tip = p + dir * len;
                    Band(At(p), At(tip), Color.White * 0.45f);
                    Band(At(tip), At(tip - dir * 1.6f + side), Color.White * 0.45f);
                    Band(At(tip), At(tip - dir * 1.6f - side), Color.White * 0.45f);
                }
        }
        // where your chosen ships are bound, and how far their people can shoot
        foreach (var v in battle.Vessels)
        {
            if (!v.Afloat || v.Team != 0 || v.Squad == null || !selected.Contains(v.Squad)) continue;
            Vector2? to = v.Order == SeaOrder.Move ? v.Goal : v.Target is { Afloat: true } t ? t.Pos : null;
            if (to is Vector2 g)
                for (int i = 0; i < 16; i += 2) Band(At(Vector2.Lerp(v.Pos, g, i / 16f)), At(Vector2.Lerp(v.Pos, g, (i + 1) / 16f)), v.Target != null && v.Order != SeaOrder.Move ? Foe : Gold);
            float range = v.Squad.Units.Where(u => u.Active && u.Ammo > 0).Select(u => u.Type.Range).DefaultIfEmpty(0).Max();
            if (range > 0) DashedRing(v.Pos, range, Gold * 0.5f, 36);
        }
        // who is who on a crowded deck: a man on a foreign ship is ringed in his own side's colour
        foreach (var u in battle.Units)
            if (u.Active && !u.IsPlayer && u.Vessel is { } on && on.FirstTeam != u.Team) Ring(u.Pos, 0.55f, u.Team == 0 ? Gold : Foe, 8);
    }
}

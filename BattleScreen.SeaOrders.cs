using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace Ironfield;

/// Commanding ships (docs/post-demo/NAVAL.md NV4). The company you select is a ship: right-click water and she sails there,
/// right-click a foe for the ring of ways to fight her, right-click one of your own to lash to her. In deployment the right
/// button moves a ship, and a drag turns her too.
sealed partial class BattleScreen
{
    /// Your ships that an order goes to: those of the companies chosen, else all of them.
    List<Vessel> OrderedShips()
    {
        var mine = battle.Vessels.Where(v => v.Team == 0 && v.Afloat && !v.Struck && v.Squad != null);
        var chosen = mine.Where(v => selected.Contains(v.Squad!)).ToList();
        return chosen.Count > 0 ? chosen : mine.ToList();
    }

    /// The ship at a point of the water, generously.
    Vessel? ShipAt(Vector2 p) =>
        battle.Vessels.Where(v => v.Afloat && Vector2.Distance(v.Clamp(p), p) < 6).OrderBy(v => Vector2.DistanceSquared(v.Clamp(p), p)).FirstOrDefault();

    /// The ship the mouse is on: her plate, or her hull.
    Vessel? ShipUnderMouse() => hud.SeaPlateAt(ms.Position) ?? (hud.Over(ms.Position) ? null : ShipAt(mouseGround));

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
            SeaOrder.Lash => "lash to " + target?.Name, SeaOrder.Follow => "follow " + target?.Name, SeaOrder.Flee => "run for open water", _ => "hold",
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
            case Cmd.Follow: break; // the key is the board key at sea (BattleScreen.SeaSail.cs)
            case Cmd.Hold: SeaOrderShips(SeaOrder.Hold); break;
            case Cmd.FallBack: SeaOrderShips(SeaOrder.Flee, OrderedShips() is { Count: > 0 } s ? FoeShip(s[0].Pos) : null); break;
            default: battle.Log("At sea you order the ship; her people see to the rest."); break;
        }
    }

    /// The order bar, and a click on a ship's plate. True when the click was theirs.
    bool SeaLeftClick(Point p)
    {
        if (hud.SeaButtonAt(p) is SeaOrder order)
        {
            var ships = OrderedShips();
            Vessel? target = null;
            if (ships.Count > 0 && order is not (SeaOrder.Hold))
                target = ships[0].Target is { Afloat: true, Struck: false } t && t.Team != 0 ? t : FoeShip(ships[0].Pos);
            SeaOrderShips(order, target);
            return true;
        }
        if (hud.SeaPostAt(p) is SeaPost post)
        {
            var posted = OrderedShips();
            var give = posted.All(v => v.Post == post) ? SeaPost.None : post;
            foreach (var s in posted) battle.PostShip(s, give);
            host.Audio?.Play(Cue.Order, 0.65f);
            battle.Log(string.Join(", ", posted.Select(s => s.Name)) + ": " + (give == SeaPost.None ? "no post" : post.ToString().ToLowerInvariant()));
            return true;
        }
        if (hud.SeaPlateAt(p) is not { } v) return false;
        SeaPick(v);
        return true;
    }

    /// Choose your ship (Shift adds or drops her).
    void SeaPick(Vessel v)
    {
        if (v.Team != 0 || v.Squad == null) return;
        if (!ctl.Down(Act.AddToSelection)) { selected.Clear(); selected.Add(v.Squad); }
        else if (!selected.Remove(v.Squad)) selected.Add(v.Squad);
    }

    /// A left click or drag box on the water.
    void SeaSelect(Rectangle box)
    {
        if (box.Width < 6 && box.Height < 6)
        {
            if (ShipUnderMouse() is { } v) SeaPick(v);
            else if (!ctl.Down(Act.AddToSelection)) selected.Clear();
            return;
        }
        if (!ctl.Down(Act.AddToSelection)) selected.Clear();
        foreach (var v in battle.Vessels)
            if (v.Team == 0 && v.Squad != null && v.Afloat && OnScreen(v.Pos, out var sp) && box.Contains(sp)) selected.Add(v.Squad);
    }

    /// The right button at sea; `from` is where it went down.
    void SeaRight(Vector2 from, Vector2 to)
    {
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
        if (ShipUnderMouse() is { Struck: false } hit)
        {
            if (hit.Team != 0) { SeaOrderShips(SeaOrder.Board, hit); return; }
            if (hit.Squad == null || !selected.Contains(hit.Squad)) { SeaOrderShips(SeaOrder.Lash, hit); return; }
        }
        OrderArrows(to);
        SeaOrderShips(SeaOrder.Move, goal: to);
    }

    void SyncSeaHud()
    {
        var ships = battle.AtSea ? OrderedShips() : new();
        hud.SeaShips = ships.Count;
        hud.SeaLead = ships.FirstOrDefault();
    }

    /// The outline of a ship on the water.
    void HullRing(Vessel v, Color c, float width)
    {
        Vector2[] pts = { new(1, 0.5f), new(0.55f, 1.25f), new(-0.55f, 1.25f), new(-1, 0.5f), new(-1, -0.5f), new(-0.55f, -1.25f), new(0.55f, -1.25f), new(1, -0.5f) };
        Vector3 P(Vector2 f)
        {
            var q = v.World(new(f.X * (v.HalfLength + 1.8f), f.Y * (v.HalfBeam + 0.4f)));
            return new(q.X, battle.Sea!.Height(q, battle.Time) + 0.4f, q.Y);
        }
        for (int i = 0; i < pts.Length; i++)
            for (int k = 0; k < 8; k++)
            {
                Vector3 a = P(Vector2.Lerp(pts[i], pts[(i + 1) % pts.Length], k / 8f)), b = P(Vector2.Lerp(pts[i], pts[(i + 1) % pts.Length], (k + 1) / 8f));
                Band(a - Vector3.UnitY * 0.05f, b - Vector3.UnitY * 0.05f, new Color(8, 12, 18) * 0.7f, width * 1.4f);
                Band(a, b, c, width * 0.8f);
            }
    }

    void FrameFleet()
    {
        var mine = battle.Vessels.Where(v => v.Team == 0).ToList();
        if (mine.Count == 0) return;
        // both fleets in the picture, the enemy's clear of the planning header
        static Vector2 Mid(List<Vessel> of) => of.Aggregate(Vector2.Zero, (s, v) => s + v.Pos) / of.Count;
        var foes = battle.Vessels.Where(v => v.Team != 0).ToList();
        var us = Mid(mine);
        camFocus = foes.Count > 0 ? Vector2.Lerp(us, Mid(foes), 0.3f) : us + new Vector2(0, 20);
        camYaw = MathHelper.PiOver2;
        camPitch = 1.0f;
        zoom = 170;
    }

    void SeaTips()
    {
        if (deploying) Tips.Show("sea_deploy", "Draw up your fleet. Choose a ship, press the right button on water to put her there, and drag to turn her.\nShe stays behind the line. Press ENTER to begin.");
        else if (command) Tips.Show("sea_command", "You order ships. Right-click water to sail there. Right-click a foe: board, ram, shoot, burn or pass close.\nRight-click one of your own to lash to her. The streaks on the water show the wind.\nThe screen is kept bare: hold {ctl.First(Act.InfoMode)} to see the ships' numbers.");
        else if (Sailing) Tips.Show("sea_helm", $"You sail your own ship. {ctl.First(Act.Forward)}/{ctl.First(Act.Back)} a notch faster or slower, {ctl.First(Act.Left)}/{ctl.First(Act.Right)} turn, {ctl.First(Act.Dodge)} hooks on or cuts loose.\nHold {ctl.First(Act.Attack)} and your bows loose where you look. {ctl.First(Act.Follow)} boards. {ctl.First(Act.CommandView)} commands from above.\nHold {ctl.First(Act.InfoMode)} to see your ship's numbers and the keys.");
        else if (battle.Player.Active) Tips.Show("sea_deck", $"You are on deck and fight on foot. {ctl.First(Act.Follow)} on your own ship takes the helm again.");
    }

    // ---------- marks on the water ----------

    void SeaLines()
    {
        if (!battle.AtSea) return;
        SailMarks();
        Vector3 At(Vector2 p, float up = 0.4f) => new(p.X, battle.Terrain.Height(p) + up, p.Y);
        if (deploying)
            for (float x = -Battle.SeaRadius + 40; x < Battle.SeaRadius - 40; x += 8)
                Band(At(new(x, Battle.ShipZone), 0.8f), At(new(x + 5, Battle.ShipZone), 0.8f), Sel * 0.8f);
        // the wind, as streaks on the water round what you look at
        if (command && (hud.InfoMode || deploying) && battle.Wind != Vector2.Zero)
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
        var over = command ? ShipUnderMouse() : null;
        var marked = OrderedShips().Select(v => v.Target).ToHashSet();
        foreach (var v in battle.Vessels)
        {
            if (!v.Afloat || !command) continue;
            if (v.Team == 0 && v.Squad != null && selected.Contains(v.Squad)) HullRing(v, Gold, 2.5f);
            else if (v.Team != 0 && marked.Contains(v)) HullRing(v, Foe, 2);
            else if (v == over) HullRing(v, v.Team == 0 ? Color.White : Foe, 1.5f);
        }
        // where your chosen ships are bound, and how far their people can shoot
        foreach (var v in battle.Vessels)
        {
            if (!v.Afloat || v.Team != 0 || v.Squad == null || !selected.Contains(v.Squad)) continue;
            Vector2? to = v.Order == SeaOrder.Move ? v.Goal : v.Target is { Afloat: true } t ? t.Pos : null;
            if (to is Vector2 g)
                for (int i = 0; i < 16; i += 2) Band(At(Vector2.Lerp(v.Pos, g, i / 16f)), At(Vector2.Lerp(v.Pos, g, (i + 1) / 16f)), v.Target != null && v.Order != SeaOrder.Move ? Foe : Gold);
            float range = v.Squad.Units.Where(u => u.Active && u.Ammo > 0).Select(u => u.Type.Range).DefaultIfEmpty(0).Max();
            if (range > 0 && hud.InfoMode) DashedRing(v.Pos, range, Gold * 0.5f, 36);
        }
        // who is who on a crowded deck: a man on a foreign ship is ringed in his own side's colour
        foreach (var u in battle.Units)
            if (u.Active && !u.IsPlayer && u.Vessel is { } on && on.FirstTeam != u.Team) Ring(u.Pos, 0.55f, u.Team == 0 ? Gold : Foe, 8);
    }
}

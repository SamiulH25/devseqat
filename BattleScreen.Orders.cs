using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace Ironfield;

/// BattleScreen: squad orders (command buttons and keys, drawn lines, slot previews).
partial class BattleScreen
{
    // ---------- orders ----------

    List<Squad> Targets() =>
        (selected.Count > 0 ? selected : battle.Commanded).Where(s => s.Alive > 0 && s.Works == null).ToList(); // an engine's crew take only its orders (EngineOrder)

    /// Companies selected that work a light or stone engine (docs/archive/SIEGECRAFT.md A5).
    List<Squad> SelectedCrews() => selected.Where(s => s.Alive > 0 && s.Works is { Wrecked: false, Def.Rolls: false }).ToList();

    /// A right-click with engine crews selected: an enemy company becomes their mark, a place on the ground (or the wall) too.
    void EngineOrder(Vector2 at, bool click)
    {
        if (!click) return;
        var foe = PickSquad(at, 1);
        foreach (var s in SelectedCrews())
            Send(s, q => { if (q.Works is { } e) battle.AimEngine(e, foe, foe == null ? at : null); });
        host.Audio?.Play(Cue.Order, 0.6f);
        Tips.Show("engines", "An engine's crew shoot at what you click: a company, a spot of ground, or the wall.\nHold position clears the mark. Stand by an engine in field view and press the use key to work it yourself.");
    }

    /// Crews picked out and told to charge leave their engines and go in with the rest.
    void LeaveEngines()
    {
        foreach (var s in SelectedCrews()) Send(s, q => { if (q.Works is { } e) battle.LeaveEngine(e); });
    }

    void Issue(string what, Action<Squad> act, bool move = false, Cue horn = Cue.Order, string? bark = null)
    {
        var list = Targets();
        if (list.Count == 0) return;
        foreach (var s in list) if (move) Move(s, act); else Send(s, act);
        if (move && queueing) what = "then " + what;
        host.Audio?.Play(horn, 0.65f);
        if (!deploying && bark != null) battle.SpeakSquadOrder(list, bark);
        if (!command) Prompt(hud.ListenWord() + ": " + what.ToUpperInvariant());
        battle.Log((selected.Count == 0 ? "All troops" : string.Join(", ", list.Select(s => s.Name))) + ": " + what);
    }

    /// Give one company an order: at once for your retinue (and anyone before the battle starts, snapping its men onto
    /// their new slots); a company in a division takes it on the next tick, and then follows it instead of its sergeant.
    void Send(Squad s, Action<Squad> act)
    {
        if (deploying)
        {
            var oldAnchor = s.Anchor;
            var oldFront = s.Front;
            act(s);
            if (s.Division is { Post: not Post.Front } && (s.Anchor != oldAnchor || s.Front != oldFront)) s.Override = true;
            battle.SnapSquad(s);
            return;
        }
        if (s.Division == null) act(s);
        else battle.Direct(s, act);
    }

    /// Shift held as a movement order is given: it is queued after the company's other orders (docs/archive/COMBAT_QOL.md Q3).
    bool queueing;

    /// A movement order: queued behind the company's orders while Shift is held, else it replaces them.
    void Move(Squad s, Action<Squad> act)
    {
        if (!queueing || deploying) { Send(s, q => { q.Queue.Clear(); q.StepTarget = null; q.Reckless = false; act(q); }); return; }
        // Work the order out on a stand-in, then queue the result as a step.
        var last = s.Queue.Count > 0 ? s.Queue[^1] : battle.StepOf(s);
        var ghost = new Squad(s.Name, s.Team) { Cavalry = s.Cavalry, Formation = s.Formation, Columns = last.Columns, Front = last.Front, Anchor = last.Anchor, Order = last.Order };
        act(ghost);
        var step = new OrderStep(ghost.Order, ghost.Anchor, ghost.Front, ghost.Columns, ghost.Target != null ? battle.Squads.IndexOf(ghost.Target) : -1);
        Send(s, q => q.Queue.Add(step));
    }

    /// An attack, on one company or the nearest. Engage (the default) keeps the line if the men are drilled enough to; a full
    /// charge (the FULL CHARGE order, or Shift held with engage instead of a queued step) sends every man in, no line kept.
    void Charge(Squad? foe, Cue horn = Cue.HornCharge, bool full = false)
    {
        bool held = queueing, reckless = full || queueing;
        queueing = false; // read again from the keys next frame
        string what = reckless ? (foe != null ? "full charge at " + foe.Name + "!" : "full charge!") : foe != null ? "engage " + foe.Name + "!" : "engage!";
        // An engage on one company spreads along their line (BattleListen.cs); a full charge sends everyone at it.
        var at = !reckless && foe != null && Targets().Count > 1 ? battle.SpreadAttack(Targets(), foe) : null;
        if (at != null && at.Values.Distinct().Count() > 1) what = "engage " + foe!.Name + " and the line beside it!";
        Issue(what, s => { s.Order = Order.Charge; s.Target = at?.GetValueOrDefault(s, foe) ?? foe; s.Reckless = reckless; }, move: true, horn, reckless ? "order_reckless" : "order_charge");
        queueing = held;
    }

    /// Cycle the standing rule of the selected companies (docs/archive/COMBAT_QOL.md Q3); each takes the next rule it can keep.
    void NextRule()
    {
        var list = Targets();
        if (list.Count == 0) return;
        var first = Battle.RulesFor(list[0]);
        var next = first[(Array.IndexOf(first, list[0].Rule) + 1) % first.Length];
        foreach (var s in list)
        {
            var r = Battle.RulesFor(s).Contains(next) ? next : StandingRule.None;
            Send(s, q => { q.Rule = r; q.RuleFired = false; });
        }
        battle.Log((selected.Count == 0 ? "All troops" : string.Join(", ", list.Select(s => s.Name))) + ": " + Battle.RuleText(next));
        Tips.Show("rules", "A standing order holds until you change it. Charge when they close: hold, then charge whoever comes within 25 m.\nFall back when worn: under half strength or shaken, walk out of the fight. Skirmish: bows keep their distance.");
    }

    /// Companies you can pick: your retinue and the companies of your divisions (orders to a division's company take it from its officer).
    IEnumerable<Squad> Selectable => battle.SquadsOf(0).Where(s => !s.AiControlled);

    /// Give a division a post and stance (it lands at once; with the horn plan on, it is kept until the horn).
    void GiveGoal(Division d, Goal g)
    {
        if (hornMode) { battle.SetHornPlan(d, g); host.Audio?.Play(Cue.Order, 0.65f); return; } // kept until the horn (SG2)
        battle.IssueGoal(d, g);
        Cue h = g.Stance switch
        {
            Stance.Charge or Stance.Advance or Stance.Swing => Cue.HornCharge,
            Stance.Hold or Stance.Guard or Stance.Wait or Stance.Follow or Stance.Screen => Cue.HornHold,
            _ => Cue.Order,
        };
        host.Audio?.Play(h, 0.65f);
    }

    /// The right button with an officer picked: his companies take the order directly (each then follows it, not him,
    /// until he gets new orders).
    void OrderDivisionCompanies(Division d)
    {
        selected.Clear();
        foreach (var s in d.Squads) if (s.Alive > 0) selected.Add(s);
        selectedDivision = null;
    }

    void Command(Cmd c)
    {
        var enemy = battle.Centroid(1);
        switch (c)
        {
            case Cmd.Charge or Cmd.Engage:
                LeaveEngines();
                // In the fight view the attack goes at the company you look at (BattleScreen.Fight.cs); else at the nearest.
                if (!command && !fieldCommand && LookFoe() is Squad lf) { OrderArrows(lf.Centroid()); Charge(lf, full: c == Cmd.Charge); }
                else Charge(null, full: c == Cmd.Charge);
                break;
            case Cmd.Stakes: PlantStakes(); break;
            case Cmd.Flight: FeignFlight(); break;
            case Cmd.Cast: NextSpell(); break;
            case Cmd.ShapeLine or Cmd.ShapeWall or Cmd.ShapeSquare or Cmd.ShapeWedge or Cmd.ShapeLoose: SetShape(Hud.ShapeOf(c)!.Value); break;
            case Cmd.AttackMove:
                if (command || fieldCommand) attackMoveMode = !attackMoveMode;
                else Issue("advance!", s => s.Shift(enemy, 15), move: true, Cue.HornCharge, "order_advance");
                break;
            case Cmd.Follow: Issue("follow me!", s => { s.Order = Order.Follow; s.Target = null; }, move: true, Cue.Order, "order_follow"); break;
            case Cmd.Hold:
                foreach (var cs in SelectedCrews()) Send(cs, q => { if (q.Works is { } e) battle.AimEngine(e, null, null); });
                Issue("hold position!", s => s.HoldInPlace(), move: true, Cue.HornHold, "order_hold"); break;
            case Cmd.Advance:
            {
                var ts = Targets();
                float pace = ts.Where(s => !s.Cavalry && s.Alive > 0).Select(s => s.MarchSpeed).DefaultIfEmpty(0).Min();
                Issue("advance!", s => { s.Shift(enemy, 15); if (!s.Cavalry && ts.Count > 1) s.GroupPace = pace; }, move: true, Cue.HornCharge, "order_advance");
                break;
            }
            case Cmd.FallBack: Issue("fall back!", s => s.Shift(enemy, -20), move: true, Cue.HornRetreat, "order_fallback"); break;
            case Cmd.Rule: NextRule(); break;
            case Cmd.Spacing:
            {
                bool loose = Targets().FirstOrDefault()?.Loose != true;
                Issue("change spacing", s => s.Loose = !s.Loose, bark: loose ? "form_loose" : "form_line");
                break;
            }
            case Cmd.Merge: MergeSelected(); break;
            case Cmd.Relieve: RelieveSelected(); break;
            case Cmd.Split: SplitSelected(); break;
            case Cmd.Shapes: hud.ShapesOpen = !hud.ShapesOpen; break;
            case Cmd.Formation:
            {
                var list = Targets();
                if (list.Count == 0) break;
                // Cycle from the first company's formation; each company takes the next one it can (horse has no shield wall).
                var first = list[0].Choices(list[0].Units[0].Type.HasShield);
                var next = first[(Array.IndexOf(first, list[0].Formation) + 1) % first.Length];
                SetShape(next);
                break;
            }
            case Cmd.FireAtWill:
            {
                var archers = Targets().Where(s => s.Units.Any(u => u.Type.Ammo > 0)).ToList();
                var casters = Targets().Where(Battle.CasterCompany).ToList();
                if (casters.Count > 0)
                {
                    // Casters hold their spells for your word, or cast at will again (docs/archive/MAGIC_AURA.md 3.1).
                    bool hold = !casters[0].HoldSpells;
                    foreach (var s in casters) Send(s, q => q.HoldSpells = hold);
                    if (!deploying) battle.SpeakSquadOrder(casters, hold ? "order_cast_hold" : "order_cast_free");
                    battle.Log(hold ? "Casters: hold your spells for my word!" : "Casters: cast at will!");
                }
                if (archers.Count == 0) { if (casters.Count == 0) battle.Log("No archers selected."); break; }
                bool fire = !archers[0].FireAtWill;
                foreach (var s in archers) Send(s, q => q.FireAtWill = fire);
                if (!deploying) battle.SpeakSquadOrder(archers, fire ? "order_fire" : "order_hold_fire");
                battle.Log(fire ? "Archers: fire at will!" : "Archers: hold your arrows!");
                break;
            }
            case Cmd.Skirmish:
            {
                var archers = Targets().Where(s => s.Units.Any(u => u.Type.Ammo > 0 && u.Type.Class == UnitClass.Archer)).ToList();
                if (archers.Count == 0) { battle.Log("No archers selected."); break; }
                bool kite = !archers[0].Skirmish;
                foreach (var s in archers) Send(s, q => q.Skirmish = kite);
                battle.Log(kite ? "Archers: skirmish, give ground and loose!" : "Archers: stand and shoot!");
                break;
            }
            case Cmd.FormHere:
            {
                var p = battle.Player;
                if (!p.Active) break;
                var center = p.Pos + p.Dir * 3;
                LineAt(center, center + p.Dir * 10, "order_form_here");
                battle.Log("Form up on me!");
                break;
            }
        }
    }

    /// Fold the selected companies into one (docs/archive/COMBAT_QOL.md Q1): the fullest takes in the rest (a company a
    /// companion leads always takes them in). A company in a division folds on the next tick.
    void MergeSelected()
    {
        var list = selected.Where(s => s.Alive > 0 && s.FoldedInto == null).ToList();
        if (list.Count < 2) { battle.Log("Select two or more companies to fold together: the weaker fall in with the fullest."); return; }
        var into = list.OrderByDescending(s => s.Units.Any(u => u.Hero && u.Active)).ThenByDescending(s => s.Alive).First();
        int sent = 0;
        foreach (var s in list.Where(s => s != into))
        {
            if (battle.CannotMerge(s, into) is string why) { battle.Log($"{s.Name} cannot fold in: {why.ToLowerInvariant()}."); continue; }
            Send(s, q => battle.Merge(q, into));
            sent++;
        }
        selected.RemoveWhere(s => s.FoldedInto != null);
        if (sent == 0) return;
        host.Audio?.Play(Cue.Order, 0.6f);
        if (!deploying) battle.SpeakSquadOrder(new[] { into }, "order_merge");
        Tips.Show("merge", "Folded companies fight as one: the newcomers fill the ranks from behind.\nThe fallen keep their own colours, so each company's men still go home to it after the battle.");
    }

    /// Relieve the line (docs/archive/COMBAT_QOL.md Q2): of two selected companies, the one fighting (else the more tired) is
    /// relieved by the other, which takes its line; the tired one falls back to the fresh one's place.
    void RelieveSelected()
    {
        var list = selected.Where(s => s.Alive > 0 && s.FoldedInto == null).ToList();
        if (list.Count != 2) { battle.Log("Select two companies: a tired one in the line and a fresh one to take its place."); return; }
        static float Weary(Squad s) => (s.InContact ? 1000 : 0) - s.Units.Where(u => u.Active).Select(u => u.Stamina).DefaultIfEmpty(100).Average();
        var tired = list.MaxBy(Weary)!;
        var fresh = list.First(s => s != tired);
        if (battle.CannotRelieve(tired, fresh) is string why) { battle.Log($"{fresh.Name} cannot relieve {tired.Name}: {why.ToLowerInvariant()}."); return; }
        Send(fresh, q => battle.Relieve(tired, q));
        host.Audio?.Play(Cue.Order, 0.6f);
        if (!deploying) battle.SpeakSquadOrder(new[] { fresh, tired }, "order_relieve");
        Tips.Show("relieve", "The fresh company marches onto the tired one's line. When it is close behind, the tired men\nbreak off and walk back to where the fresh ones stood. Tired men fight badly: relieve them before they break.");
    }

    /// Split each selected company in two, side by side (docs/archive/COMBAT_QOL.md Q2). FOLD IN joins them again.
    void SplitSelected()
    {
        var list = Targets();
        if (selected.Count == 0) { battle.Log("Select the company to split."); return; }
        foreach (var s in list)
        {
            if (battle.CannotSplit(s) is string why) { battle.Log($"{s.Name} cannot split: {why.ToLowerInvariant()}."); continue; }
            Send(s, q => battle.Split(q));
        }
        host.Audio?.Play(Cue.Order, 0.6f);
        if (!deploying) battle.SpeakSquadOrder(list, "order_split");
        Tips.Show("split", "A split company stands as two halves side by side, each with its own card.\nAfter the battle both count as the one company. FOLD IN joins the halves again.");
    }

    /// A company's key in a control group: its campaign company id, else its place in the battle (negative).
    int GroupKey(Squad s) => s.Company is { Id: > 0 } c && s.SplitFrom == null ? c.Id : -(battle.Squads.IndexOf(s) + 1);

    /// Ctrl+digit keeps the selection as a group; the digit picks it again, twice quickly looks at it (docs/archive/COMBAT_QOL.md Q6).
    void Group(int digit, bool save)
    {
        if (save)
        {
            if (selected.Count == 0) { groups.Remove(digit); battle.Log($"Group {digit} cleared."); return; }
            groups[digit] = selected.Select(GroupKey).ToList();
            battle.Log($"Group {digit}: " + string.Join(", ", selected.Select(s => s.Name)));
            Tips.Show("groups", "Ctrl and a number keeps the companies you have selected as a group; the number picks them again.\nPress it twice to look at them. In the campaign your groups carry on to the next battle.");
            return;
        }
        var keys = groups[digit];
        var members = Selectable.Where(s => s.Alive > 0 && keys.Contains(GroupKey(s))).ToList();
        if (members.Count == 0) { battle.Log($"Group {digit} has no one left."); return; }
        if (lastGroup == digit && realTime - lastGroupAt < DoubleClick) camFocus = members.Aggregate(Vector2.Zero, (a, s) => a + s.Centroid()) / members.Count;
        lastGroup = digit;
        lastGroupAt = realTime;
        selected.Clear();
        selectedDivision = null;
        foreach (var s in members) selected.Add(s);
    }

    /// Select a single division by slot/keybind (Shift adds/toggles; double-tap in command view focuses camera).
    void SelectDivisionKey(Squad sq, int slotIdx, bool add, bool fight)
    {
        selectedDivision = null;
        if (add)
        {
            if (!selected.Remove(sq)) selected.Add(sq);
        }
        else
        {
            bool sameSingle = selected.Count == 1 && selected.Contains(sq);
            if (sameSingle && command && lastGroup == slotIdx && realTime - lastGroupAt < DoubleClick && sq.Alive > 0)
                camFocus = sq.Centroid();
            selected.Clear();
            selected.Add(sq);
            lastGroup = slotIdx;
            lastGroupAt = realTime;
        }
        if (fight)
        {
            Prompt(selected.Count == 0 ? "ALL DIVISIONS LISTEN" : hud.ListenWord() + ": LISTEN");
            host.Audio?.Play(Cue.Order, 0.4f);
        }
    }

    void OrderKeys()
    {
        selected.RemoveWhere(s => s.FoldedInto != null);
        queueing = ctl.Down(Act.AddToSelection);
        var mine = battle.Commanded.ToList();
        bool fight = !command && !fieldCommand && !deploying;
        bool ctrl = !fieldCommand && (kb.IsKeyDown(Keys.LeftControl) || kb.IsKeyDown(Keys.RightControl));

        // Deployment division hotkey rebinding capture.
        if (deploying && rebindingSquad != null)
        {
            if (Pressed(Keys.Escape)) { rebindingSquad = null; return; }
            if (Pressed(Keys.Back) || Pressed(Keys.Delete))
            {
                rebindingSquad.CustomBind = null;
                battle.Log($"{rebindingSquad.Name}: hotkey reset to slot number.");
                rebindingSquad = null;
                return;
            }
            foreach (var k in kb.GetPressedKeys())
            {
                if (pkb.IsKeyDown(k)) continue;
                if (k is Keys.LeftShift or Keys.RightShift or Keys.LeftControl or Keys.RightControl or Keys.LeftAlt or Keys.RightAlt or Keys.Enter or Keys.Tab) continue;
                var nb = new Bind(k, null);
                foreach (var other in mine) if (other != rebindingSquad && other.CustomBind == nb) other.CustomBind = null;
                rebindingSquad.CustomBind = nb;
                battle.Log($"{rebindingSquad.Name}: hotkey set to {nb}.");
                host.Audio?.Play(Cue.Order, 0.45f);
                rebindingSquad = null;
                return;
            }
            return;
        }

        // First check custom division hotkeys (e.g. F1, Z, or remapped digits).
        var customHandled = new HashSet<Keys>();
        for (int i = 0; i < mine.Count; i++)
        {
            var sq = mine[i];
            if (sq.CustomBind is not { Key: Keys ck }) continue;
            if (!Pressed(ck)) continue;
            customHandled.Add(ck);
            SelectDivisionKey(sq, i + 1, queueing, fight);
        }

        // Number keys 1-9 select the single division at that slot (0 selects all); Ctrl+1-9 still manages control groups.
        for (int i = 0; i < 10; i++)
        {
            var key = i == 9 ? Keys.D0 : Keys.D1 + i;
            if (customHandled.Contains(key) || !Pressed(key)) continue;
            int digit = (i + 1) % 10;
            if (selectedDivision is { } sd && digit is >= 1 and <= 3) { GiveGoal(sd, new Goal(sd.Post, Goal.StancesOf(sd.Post)[digit - 1])); continue; } // an officer's stances (OF4)
            if (digit > 0 && (ctrl || (!fight && !fieldCommand && groups.ContainsKey(digit)))) { Group(digit, ctrl); continue; } // control groups (Q6)
            if (digit == 0)
            {
                selected.Clear();
                selectedDivision = null;
                if (fight) { Prompt("ALL DIVISIONS LISTEN"); host.Audio?.Play(Cue.Order, 0.4f); }
                continue;
            }
            if (i < mine.Count && mine[i].CustomBind == null)
                SelectDivisionKey(mine[i], digit, queueing, fight);
        }
        if (ctl.Pressed(Act.SelectAll)) { selected.Clear(); selectedDivision = null; }
        if (ctl.Pressed(Act.NextDivision)) NextDivision();
        if (ctl.Pressed(Act.Horn)) SoundHorn();
        if (ctl.Pressed(Act.GroundView)) groundView = !(groundView ?? deploying);
        if (ctl.Pressed(Act.Stakes))
        {
            if (Targets().Any(s => s.Units[0].Type.Doctrine == Doctrine.FalseFlight)) FeignFlight(); else PlantStakes();
        }
        if (ctl.Pressed(Act.Cast)) NextSpell();
        foreach (var (cmd, (_, act)) in Hud.Orders)
            if (act is Act k && ctl.Pressed(k) && !(fight && (cmd == Cmd.Hold
                || k == Act.Spacing && ctl.Share(k, Act.CameraView)
                || k == Act.FireAtWill && Battle.CanCouch(battle.Player) && ctl.Share(k, Act.Couch)
                || k == Act.FormHere && ctl.Share(k, Act.Bash)))) Command(cmd);
        if (fight && !shotHold) HoldKey(); // a tap holds them where they stand; held, it plants their line where you look
    }

    /// The caster you direct and the spell picked (docs/archive/MAGIC_AURA.md 3.1). The next left click on the field casts it there.
    Squad? castBy;
    int castPick = -1;

    /// Pick the next spell of a selected caster (a mage circle, or a company whose hero has abilities); past the last, none.
    void NextSpell()
    {
        var who = Targets().Where(s => s.Spells.Length > 0 && s.Team == 0).OrderByDescending(Battle.CasterCompany).FirstOrDefault();
        if (who == null) { battle.Log("Select a circle of mages, or a company led by a companion, to cast."); castBy = null; castPick = -1; return; }
        if (!command && !fieldCommand) { battle.Log($"Open the command view ({ctl.Name(Act.CommandView)}) or Command Mode ({ctl.Name(Act.FieldCommand)}) to direct your casters."); return; }
        if (castBy != who) { castBy = who; castPick = -1; }
        Tips.Show("tide", "The violet bar under the balance bar is the Tide: the power in this ground, set by the well near it.\nEvery cast draws on it, the enemy's too. Run dry, your order makes the circle overreach: twice the Will, and the working may turn on them.");
        castPick = castPick + 1 >= who.Spells.Length ? -1 : castPick + 1;
        if (castPick < 0) castBy = null;
        else Tips.Show("cast", "Click the ground to cast the spell there; attacks still glow before they land.\nAn ordered spell costs more Will. X makes your casters hold their spells for your word.");
    }

    /// Cast the picked spell on a spot.
    void CastAt(Vector2 spot)
    {
        if (castBy is not { } s || castPick < 0) return;
        int i = castPick;
        var a = s.Spells[i];
        Send(s, q => { q.CastSpell = i; q.CastAt = spot; q.CastSince = battle.Time; });
        if (battle.CannotCast(s, i) is string why) battle.Log($"{s.Name} will cast {a.Name} when they can ({why.ToLowerInvariant()}).");
        else battle.Log($"{s.Name}: cast {a.Name} there!");
        arrows.Add((s.Centroid(), spot, Ui.Now));
        castBy = null;
        castPick = -1;
    }

    /// Your selected longbowmen (or all of them) plant their stakes in front of their line (docs/archive/TERRAIN.md T6).
    void PlantStakes()
    {
        var bows = Targets().Where(s => s.Units[0].Type.Has("stakes")).ToList();
        if (bows.Count == 0) { battle.Log("Only longbowmen carry stakes."); return; }
        string? why = null;
        int planted = 0;
        foreach (var s in bows) { var no = battle.PlantStakes(s); if (no == null) planted++; else why ??= no; }
        if (planted == 0 && why != null) battle.Log($"No stakes: {why.ToLowerInvariant()}.");
        else Tips.Show("stakes", "Stakes stop horse: riders cannot cross them from the front, but your men on foot slip between.\nYour own riders coming from behind trample them flat.\nEach company of longbowmen plants them once, while it holds and no enemy is within 30 m.");
    }

    /// Your selected Naryn riders (or all of them) ride away shooting, then turn.
    void FeignFlight()
    {
        string? why = null;
        int off = 0;
        foreach (var s in Targets().Where(s => s.Units[0].Type.Doctrine == Doctrine.FalseFlight))
            if (battle.FeignFlight(s) is string no) why ??= no; else off++;
        if (off == 0 && why != null) battle.Log($"No flight: {why.ToLowerInvariant()}.");
    }

    /// The goal you pick next is the chosen sergeant's horn plan (docs/archive/SERGEANTS.md SG2).
    bool hornMode;

    /// Clicks on the command tray, a card's ADD and the horn; true when one was used.
    bool CommandClick(Point p)
    {
        if (hud.HornToggleAt(p)) { hornMode = !hornMode; return true; }
        if (hud.HornAt(p)) { SoundHorn(); return true; }
        if (hud.ReserveAt(p) is int ri)
        {
            if (battle.CallUp(0, ri, selectedDivision) is string no) battle.Log(no);
            else host.Audio?.Play(Cue.Order, 0.6f);
            return true;
        }
        if (hud.AddAt(p) is Division to) { MoveTo(to); return true; }
        if (hud.ToMeAt(p)) { MoveTo(null); return true; }
        if (hud.AutoFillAt(p))
        {
            int n = battle.AutoFill(0);
            battle.Log(n > 0 ? $"{n} compan{(n == 1 ? "y goes" : "ies go")} to the posts that suit them." : "No company of yours suits a post with room.");
            if (n > 0) host.Audio?.Play(Cue.Order, 0.6f);
            return true;
        }
        // Companies picked in deployment, and a click on a post zone (not on a company): they go under that officer.
        if (deploying && selected.Count > 0 && !hud.Over(p) && PickSquad(mouseGround, 0) == null && hud.ZoneAt(mouseGround) is Division zd) { MoveTo(zd); return true; }
        return false;
    }

    /// Before the battle: the selected companies go to a sergeant (or to you, when null) as far as there is room.
    void MoveTo(Division? to)
    {
        int moved = 0;
        string? why = null;
        foreach (var s in selected.ToList()) { if (battle.Assign(s, to) is string no) why ??= no; else moved++; }
        if (moved > 0) { battle.Log($"{moved} compan{(moved == 1 ? "y goes" : "ies go")} to {(to == null ? "you" : to.Name)}."); selected.Clear(); }
        else if (why != null) battle.Log(why);
        Tips.Show("tray", $"You lead at most {Armies.CommandCap} companies yourself; each officer up to {Armies.DivisionCap}. Drag a card onto a post, or AUTO-FILL.\nThe rest wait off the field: click one on the tray to call it up, to you or to the officer you have picked.");
    }

    void SoundHorn()
    {
        if (deploying) { battle.Log("The horn sounds once the battle has begun."); return; }
        if (battle.SoundHorn(0) > 0) host.Audio?.Play(Cue.HornCharge, 0.9f);
    }

    /// Cycle the division you give goals to: none, then each living one in turn, then none again.
    void NextDivision()
    {
        var list = battle.DivisionsOf(0).Where(d => d.Alive > 0).ToList();
        if (list.Count == 0) { battle.Log("You have no divisions. Make them on the campaign map (V)."); return; }
        int i = selectedDivision == null ? -1 : list.IndexOf(selectedDivision);
        selectedDivision = i + 1 < list.Count ? list[i + 1] : null;
        if (selectedDivision != null) { selected.Clear(); battle.Log($"{selectedDivision.Name}, {Goal.Label(selectedDivision.Post).ToLowerInvariant()}: {selectedDivision.Goal.Describe}"); }
    }

    /// Line of the selected squads' combined width, centred on `center`, facing `toward`.
    void LineAt(Vector2 center, Vector2 toward, string bark = "order_move")
    {
        var (a, b) = LineEnds(center, toward);
        Distribute(a, b, bark);
    }

    /// A click with several companies: they keep the order they stand in, moved as one onto the spot and turned as one
    /// to face `toward` (one company keeps its width; drag a line to draw them up abreast instead).
    void GroupAt(Vector2 center, Vector2 toward, string bark = "order_move")
    {
        var list = Targets();
        bool queued = queueing && !deploying;
        Vector2 From(Squad s) => queued && s.Queue.Count > 0 ? s.Queue[^1].Anchor : s.Anchor;
        Vector2 FrontOf(Squad s) => queued && s.Queue.Count > 0 ? s.Queue[^1].Front : s.Front;
        var face = list.Aggregate(Vector2.Zero, (a, s) => a + FrontOf(s));
        var to = toward - center;
        if (list.Count < 2 || face.LengthSquared() < 1e-3f || to.LengthSquared() < 1e-3f) { LineAt(center, toward, bark); return; }
        var mid = list.Aggregate(Vector2.Zero, (a, s) => a + From(s)) / list.Count;
        float turn = MathF.Atan2(to.Y, to.X) - MathF.Atan2(face.Y, face.X), c = MathF.Cos(turn), sn = MathF.Sin(turn);
        Vector2 Rot(Vector2 v) => new(v.X * c - v.Y * sn, v.X * sn + v.Y * c);
        foreach (var s in list)
        {
            var at = center + Rot(From(s) - mid);
            if (deploying) at = battle.ClampDeployPos(at); // behind the deployment line (BattleScreen.Planning.cs)
            var f = Vector2.Normalize(Rot(FrontOf(s)));
            Move(s, q => { q.Order = Order.Hold; q.Target = null; q.Anchor = at; q.Front = f; });
        }
        if (!deploying) battle.SpeakSquadOrder(list, bark);
    }

    (Vector2, Vector2) LineEnds(Vector2 center, Vector2 toward)
    {
        float w = Targets().Sum(s => Math.Min(s.Columns, s.Alive) * s.Spacing);
        var to = toward - center;
        if (to.LengthSquared() < 1e-3f) to = Vector2.UnitY;
        to.Normalize();
        var side = new Vector2(-to.Y, to.X);
        return (center - side * w / 2, center + side * w / 2);
    }

    /// Split the segment a-b between target squads, proportional to their size; all face the way the line was drawn.
    void Distribute(Vector2 a, Vector2 b, string bark = "order_move")
    {
        if (deploying) ClampToZone(ref a, ref b); // behind the deployment line (BattleScreen.Planning.cs)
        var pairs = Split(a, b).ToList();
        var toward = (a + b) / 2 + Squad.DragFront(a, b) * 1000; // one facing for every company on the line
        foreach (var (s, a1, b1) in pairs) Move(s, q => q.SetLine(a1, b1, toward));
        if (!deploying && pairs.Count > 0) battle.SpeakSquadOrder(pairs.Select(p => p.S).ToList(), bark);
    }

    IEnumerable<(Squad S, Vector2 A, Vector2 B)> Split(Vector2 a, Vector2 b)
    {
        var list = Targets();
        float total = list.Sum(s => s.Alive), acc = 0;
        foreach (var s in list)
        {
            var a1 = Vector2.Lerp(a, b, acc / total);
            acc += s.Alive;
            yield return (s, a1, Vector2.Lerp(a, b, acc / total));
        }
    }

    /// Where each man would stand if the line a-b were ordered now (drawn while dragging).
    IEnumerable<Vector2> PreviewSlots(Vector2 a, Vector2 b)
    {
        var toward = (a + b) / 2 + Squad.DragFront(a, b) * 1000;
        foreach (var (s, a1, b1) in Split(a, b))
        {
            var ghost = new Squad(s.Name, s.Team) { Cavalry = s.Cavalry, Loose = s.Loose, Columns = s.Columns, Front = s.Front, Anchor = s.Anchor };
            ghost.SetLine(a1, b1, toward);
            for (int i = 0; i < s.Alive; i++) yield return ghost.Slot(i, s.Alive);
        }
    }
}

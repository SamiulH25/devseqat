using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace Ironfield;

/// BattleScreen: input in field view (you fight) and command view (you direct squads), picking and the camera.
partial class BattleScreen
{
    // ---------- controls ----------

    static Vector2 Forward(float yaw) => new(MathF.Cos(yaw), MathF.Sin(yaw));
    static Vector2 RightOf(Vector2 f) => new(-f.Y, f.X); // screen right when looking along f

    void FieldControls(float dt)
    {
        if (Sailing) { SailControls(dt); return; }
        if (ctl.Pressed(Act.CameraView)) SetPerspective(!firstPerson);

        if (fieldCommand)
        {
            wheelOpen = shotWheel;
            capWheel = capDown = false;
            skipMouse = true;
            if (IsActive && ms.MiddleButton == ButtonState.Pressed && pms.MiddleButton == ButtonState.Pressed)
            {
                float k = 0.005f * ctl.Sensitivity;
                yaw += (ms.X - pms.X) * k;
                pitch = Math.Clamp(pitch + (ms.Y - pms.Y) * k * (ctl.InvertY ? -1 : 1), -0.58f, 1.1f);
            }
            int fcWheel = ms.ScrollWheelValue - pms.ScrollWheelValue;
            if (fcWheel != 0 && !hud.Over(ms.Position))
                fieldDist = Math.Clamp(fieldDist - fcWheel * 0.0035f, 2.4f, 10f);

            bool fcMounted = battle.Player.Mounted;
            battle.Reined = 0;
            var fcf = Forward(yaw);
            float fcFwd = ctl.Axis(Act.Forward, Act.Back), fcRight = ctl.Axis(Act.Right, Act.Left);
            var fcMove = fcMounted ? Vector2.Zero : fcf * fcFwd + RightOf(fcf) * fcRight;
            if (fcMove != Vector2.Zero) fcMove.Normalize();
            battle.Input = new PlayerInput
            {
                Move = fcMove,
                Throttle = fcMounted ? fcFwd : 0,
                Steer = fcMounted ? fcRight : 0,
                Dir = aimDir,
                Mount = ctl.Pressed(Act.Interact),
                Facing = yaw,
                Pitch = pitch,
                Sprint = ctl.Down(Act.Sprint),
                Rally = ctl.Pressed(Act.Rally),
            };
            capPending = null;
            FieldCommandPointer();
            return;
        }

        bool wasWheel = wheelOpen;
        wheelOpen = (ctl.Down(Act.OrderWheel) && !capWheel) || shotWheel;
        if (wheelOpen && !wasWheel) wheelVec = Vector2.Zero;

        // The captain's ring: hold its key a moment and it opens; a tap is the couch (when it shares the couch key).
        bool wasCap = capWheel, wasCapDown = capDown, couchTap = false;
        capDown = ctl.Down(Act.CaptainWheel) && !wheelOpen;
        if (capDown && !wasCapDown) capSince = Ironfield.Ui.Now;
        capWheel = shotCapWheel || capDown && Ironfield.Ui.Now - capSince > 0.18f;
        if (capWheel && !wasCap) wheelVec = Vector2.Zero;
        if (wasCapDown && !capDown && !wasCap && ctl.First(Act.CaptainWheel) == ctl.First(Act.Couch)) couchTap = true;

        bool attackDown = IsActive && !wheelOpen && !capWheel && ctl.Down(Act.Attack);
        bool blockDown = IsActive && !wheelOpen && !capWheel && ctl.Down(Act.Block);
        // Lock-on-press for attacks only: holding RMB still lets you flick to switch guard direction live.
        bool dirLocked = !Settings.Current.MoveDirControl && attackDown;

        if (IsActive)
        {
            // shortcut: mouse look by warping to the centre; switch to SDL relative mode if a platform refuses warps.
            var c = new Point(GraphicsDevice.Viewport.Width / 2, GraphicsDevice.Viewport.Height / 2);
            var d = (ms.Position - c).ToVector2();
            if (!skipMouse)
            {
                if (wheelOpen || capWheel)
                {
                    wheelVec += d;
                    if (wheelVec.Length() > 120) wheelVec = Vector2.Normalize(wheelVec) * 120;
                }
                else
                {
                    float k = 0.0035f * ctl.Sensitivity * (IsFirstPerson ? Math.Clamp(camFov / 74f, 0.45f, 1) * Settings.Current.FirstPersonSensitivity : 1); // a drawn bow narrows the view: the hand steadies with it
                    yaw += d.X * k;
                    pitch = Math.Clamp(pitch + d.Y * k * (ctl.InvertY ? -1 : 1), -0.58f, 1.1f);
                    // Decoupled mouse-flick direction (CR1): deadzone + idle decay + lock-on-press.
                    if (!Settings.Current.MoveDirControl)
                    {
                        aimAcc *= MathF.Exp(-10f * dt);
                        if (!dirLocked && d.LengthSquared() >= 4.8f)
                        {
                            aimAcc += d;
                            if (aimAcc.LengthSquared() > 64f)
                            {
                                aimDir = MathF.Abs(aimAcc.X) > MathF.Abs(aimAcc.Y)
                                    ? (aimAcc.X > 0 ? AttackDir.Right : AttackDir.Left)
                                    : (aimAcc.Y < 0 ? AttackDir.Overhead : AttackDir.Thrust);
                                aimAcc = Vector2.Zero;
                            }
                        }
                    }
                }
            }
            skipMouse = false;
            Inp.Warp(c.X, c.Y);
        }
        else skipMouse = true;

        if (wasCap && !capWheel && CapSector(wheelVec) is int cs) capPending = Hud.CaptainRing[cs];
        if (wasWheel && !wheelOpen && Sector(wheelVec, selectedDivision != null ? Hud.WheelGoals(selectedDivision).Length : Hud.WheelOrder.Length) is int sector)
        {
            if (selectedDivision is { } dv) GiveGoal(dv, Hud.WheelGoals(dv)[sector]);
            else Command(Hud.WheelOrder[sector]);
        }

        int wheelDelta = ms.ScrollWheelValue - pms.ScrollWheelValue;
        if (wheelDelta != 0 && !WheelPerspective(wheelDelta))
            fieldDist = Math.Clamp(fieldDist - wheelDelta * 0.0035f, 2.4f, 10f);

        bool mounted = battle.Player.Mounted;
        if (IsFirstPerson && mounted) yaw += battle.Reined; // in the saddle the view turns with the horse; the mouse still looks freely
        battle.Reined = 0; // in third person the camera is delocked from the horse's heading
        var f = Forward(yaw);
        float fwdAxis = ctl.Axis(Act.Forward, Act.Back), rightAxis = ctl.Axis(Act.Right, Act.Left);
        var move = mounted ? Vector2.Zero : f * fwdAxis + RightOf(f) * rightAxis;
        if (move != Vector2.Zero) move.Normalize();
        if (Settings.Current.MoveDirControl && !mounted && (fwdAxis != 0 || rightAxis != 0))
        {
            aimDir = MathF.Abs(rightAxis) > MathF.Abs(fwdAxis)
                ? (rightAxis > 0 ? AttackDir.Right : AttackDir.Left)
                : (fwdAxis > 0 ? AttackDir.Overhead : AttackDir.Thrust);
        }

        battle.Input = new PlayerInput
        {
            Move = move,
            Throttle = mounted ? fwdAxis : 0, // on horseback forward/back is the rein, left/right turns the horse
            Steer = mounted ? rightAxis : 0,
            Dir = aimDir,
            Cross = crossing,
            Couch = couchTap || ctl.Pressed(Act.Couch) && !ctl.Share(Act.Couch, Act.CaptainWheel) || capPending == Hud.CapCmd.Couch,
            Mount = ctl.Pressed(Act.Interact) || capPending == Hud.CapCmd.Mount,
            Facing = yaw, // the player looks (and strikes) where the camera looks
            Pitch = pitch,
            EngineAim = battle.Manned != null ? GroundUnder(GraphicsDevice.Viewport.Width / 2, GraphicsDevice.Viewport.Height / 2) : null, // an engine you work looses where the crosshair is
            Sprint = ctl.Down(Act.Sprint),
            Attack = attackDown,
            Block = blockDown,
            Dodge = IsActive && !wheelOpen && !capWheel && !mounted && ctl.Pressed(Act.Dodge),
            Feint = IsActive && !wheelOpen && !capWheel && (couchTap || (battle.Player.Action == UnitAction.Windup && ctl.Pressed(Act.Couch))),
            Rally = ctl.Pressed(Act.Rally),
            Bash = ctl.Pressed(Act.Bash),
            Swap = ctl.Pressed(Act.SwapWeapon) || capPending == Hud.CapCmd.Swap,
            Aura = IsActive && !wheelOpen && !capWheel && ctl.Down(Act.AuraBlade),
            Relic = ctl.Pressed(Act.Relic) || capPending == Hud.CapCmd.Relic,
        };
        capPending = null;
        crossing = false;
    }

    void FieldCommandPointer()
    {
        if (!IsActive) return;
        mouseGround = GroundUnderMouse();
        bool add = ctl.Down(Act.AddToSelection);
        Cursors.Want = CommandCursor();
        if (wheelOpen) return;

        if (castBy != null && (castBy.Alive == 0 || !selected.Contains(castBy) && selected.Count > 0)) { castBy = null; castPick = -1; }
        if (castBy != null && ms.RightButton == ButtonState.Pressed && pms.RightButton == ButtonState.Released) { castBy = null; castPick = -1; return; }
        if (castBy != null && LmbPressed && !hud.Over(ms.Position)) { CastAt(mouseGround); return; }
        if (battle.AtSea && LmbPressed && SeaLeftClick(ms.Position)) return;
        if (LmbPressed && CommandClick(ms.Position)) return;
        if (attackMoveMode)
        {
            if (ms.RightButton == ButtonState.Pressed && pms.RightButton == ButtonState.Released) { attackMoveMode = false; return; }
            if (LmbPressed && !hud.Over(ms.Position))
            {
                attackMoveMode = false;
                if (selectedDivision is { } dv) OrderDivisionCompanies(dv);
                if (PickSquad(mouseGround, 1) is Squad foe) { OrderArrows(foe.Centroid()); Charge(foe, Cue.Order); }
                else
                {
                    OrderArrows(mouseGround); GroupAt(mouseGround, battle.Centroid(1));
                    foreach (var s in Targets().Where(s => Battle.RulesFor(s).Contains(StandingRule.ChargeWhenClose)))
                        Send(s, q => { q.Rule = StandingRule.ChargeWhenClose; q.RuleFired = false; });
                    battle.Log((selected.Count == 0 ? "All troops: " : "Squads: ") + "march there, and charge what comes near");
                }
                return;
            }
        }

        if (LmbPressed)
        {
            if (hud.DeckTitleAt(ms.Position)) { selected.Clear(); selectedDivision = null; return; }
            if (hud.GoalCloseAt(ms.Position)) { selectedDivision = null; return; }
            if (selectedDivision != null && hud.GoalAt(ms.Position) is Goal gg) { GiveGoal(selectedDivision, gg); return; }
            if (hud.DivisionAt(ms.Position) is Division dc)
            {
                selectedDivision = selectedDivision == dc ? null : dc;
                if (selectedDivision != null) selected.Clear();
                return;
            }
            if (hud.ButtonAt(ms.Position) is Cmd cmd) { Command(cmd); return; }
            if (hud.AlertAt(ms.Position) is Alert al)
            {
                if (al.Squad is { } q && Selectable.Contains(q)) { selected.Clear(); selected.Add(q); selectedDivision = null; }
                return;
            }
            if (hud.CardAt(ms.Position) is Squad card)
            {
                dragCard = battle.AtSea ? null : card; dragStartPos = ms.Position; dragMoved = false;
                dragGrabOffset = hud.CardRectOf(card) is Rectangle cr ? new Point(ms.X - cr.X, ms.Y - cr.Y) : new Point(24, 14);
                selectedDivision = null;
                if (add) { if (!selected.Remove(card)) selected.Add(card); }
                else { selected.Clear(); selected.Add(card); }
                return;
            }
            if (battle.AtSea && !hud.Over(ms.Position)) SeaSelect(Rectangle.Empty);
            else if (!hud.Over(ms.Position))
            {
                var badge = hud.BannerAt(ms.Position);
                var sq = (badge is { Team: 0, AiControlled: false } ? badge : null) ?? PickSquad(mouseGround, 0);
                if (sq?.AiControlled == true) sq = null;
                if (sq != null) selectedDivision = null;
                if (sq == null) { if (!add) selected.Clear(); }
                else if (add) { if (!selected.Remove(sq)) selected.Add(sq); }
                else if (sq == lastFieldSquad && realTime - lastFieldClick < DoubleClick)
                {
                    selected.Clear();
                    var kind = sq.Units.FirstOrDefault(u => u.Active)?.Type.Id;
                    foreach (var s in Selectable)
                        if (s == sq || (kind != null && s.Units.Any(u => u.Active && u.Type.Id == kind))) selected.Add(s);
                }
                else { selected.Clear(); selected.Add(sq); }
                if (sq != null) { lastFieldSquad = sq; lastFieldClick = realTime; }
            }
        }

        UpdateCardDrag();
        // Right button: move / draw a line / attack enemy target directly from horseback.
        if (ms.RightButton == ButtonState.Pressed && pms.RightButton == ButtonState.Released && !hud.Over(ms.Position)) dragStart = mouseGround;
        if (ms.RightButton == ButtonState.Released && dragStart is Vector2 a)
        {
            dragStart = null;
            if (battle.AtSea) { SeaRight(a, mouseGround); return; }
            var enemy = battle.Centroid(1);
            bool click = Vector2.Distance(a, mouseGround) < 2;
            if (selectedDivision is { } dv) OrderDivisionCompanies(dv);
            if (SelectedCrews().Count > 0)
            {
                EngineOrder(mouseGround, click);
                if (!selected.Any(s => s.Works == null)) return;
            }
            if (click && PickSquad(mouseGround, 1, 4.5f) is Squad foe)
            {
                OrderArrows(foe.Centroid());
                Charge(foe, Cue.Order);
                return;
            }
            OrderArrows(click ? mouseGround : (a + mouseGround) / 2);
            if (click) GroupAt(mouseGround, enemy);
            else Distribute(a, mouseGround);
            battle.Log((selected.Count == 0 ? "All troops: " : "Squads: ") + (queueing ? "then move there" : "move"));
        }
    }

    int? WheelSector() => wheelOpen ? Sector(wheelVec, selectedDivision != null ? Hud.WheelGoals(selectedDivision).Length : Hud.WheelOrder.Length) : capWheel ? CapSector(wheelVec) : null;
    static int? CapSector(Vector2 v) => Sector(v, Hud.CaptainRing.Length);
    static int? Sector(Vector2 v, int n)
    {
        if (v.Length() < 30) return null;
        float a = MathF.Atan2(v.Y, v.X) + MathHelper.PiOver2; // 0 = up, clockwise
        return ((int)MathF.Round(a / MathHelper.TwoPi * n) % n + n) % n;
    }

    void CommandControls(float dt)
    {
        wheelOpen = shotWheel; // the ring is the fight view's; here the deck and the right button give orders
        capWheel = capDown = false;
        var vp = GraphicsDevice.Viewport;
        var f = Forward(camYaw);
        var pan = f * ctl.Axis(Act.Forward, Act.Back) + RightOf(f) * ctl.Axis(Act.Right, Act.Left);
        if (IsActive && vp.Bounds.Contains(ms.Position))
        {
            // Edge scrolling.
            const int edge = 6;
            if (ms.X < edge) pan -= RightOf(f); else if (ms.X > vp.Width - edge) pan += RightOf(f);
            if (ms.Y < edge) pan += f; else if (ms.Y > vp.Height - edge) pan -= f;
        }
        camFocus += pan * zoom * 0.9f * dt;
        if (!float.IsFinite(camFocus.X) || !float.IsFinite(camFocus.Y)) camFocus = battle.Player.Pos;
        float reach = battle.AtSea ? Battle.SeaRadius : battle.Terrain.Half - 20;
        if (camFocus.Length() > reach) camFocus = Vector2.Normalize(camFocus) * reach;
        if (battle.AtSea || !TurnDeployed(dt)) camYaw += ctl.Axis(Act.RotateRight, Act.RotateLeft) * 1.6f * dt; // in deployment Q/E turn the chosen companies
        if (IsActive && ms.MiddleButton == ButtonState.Pressed && pms.MiddleButton == ButtonState.Pressed)
        {
            // Middle-drag orbits: horizontal turns, vertical tilts.
            camYaw += (ms.X - pms.X) * 0.006f;
            camPitch = Math.Clamp(camPitch + (ms.Y - pms.Y) * 0.006f, 0.25f, 1.45f);
        }
        float oldZoom = zoom;
        zoom = Math.Clamp(zoom - (ms.ScrollWheelValue - pms.ScrollWheelValue) * 0.03f, 10, MathHelper.Clamp(battle.MapRadius * 1.3f, 110, 260)); // a big field lets you pull further out
        if (zoom < oldZoom && IsActive && !hud.Over(ms.Position))
            camFocus += (GroundUnderMouse() - camFocus) * ((oldZoom - zoom) / oldZoom) * 0.65f;
        battle.Input = new PlayerInput { Dir = aimDir };
        if (!IsActive) return;
        mouseGround = GroundUnderMouse();
        bool add = ctl.Down(Act.AddToSelection);
        Cursors.Want = CommandCursor();
        if (wheelOpen) return;

        // Left button: HUD first (buttons, cards, minimap), then the field (click or box select).
        if (castBy != null && (castBy.Alive == 0 || !selected.Contains(castBy) && selected.Count > 0)) { castBy = null; castPick = -1; }
        if (castBy != null && ms.RightButton == ButtonState.Pressed && pms.RightButton == ButtonState.Released) { castBy = null; castPick = -1; return; }
        if (castBy != null && LmbPressed && !hud.Over(ms.Position)) { CastAt(mouseGround); return; }
        if (battle.AtSea && LmbPressed && SeaLeftClick(ms.Position)) return;
        if (LmbPressed && CommandClick(ms.Position)) return; // tray, ADD, answers, the horn (BattleScreen.Orders.cs)
        if (attackMoveMode && IsActive)
        {
            if (ms.RightButton == ButtonState.Pressed && pms.RightButton == ButtonState.Released) { attackMoveMode = false; return; }
            if (LmbPressed)
            {
                Vector2? at = hud.MinimapAt(ms.Position) is Vector2 mw ? mw : !hud.Over(ms.Position) ? mouseGround : null;
                if (at is Vector2 pt)
                {
                    attackMoveMode = false;
                    if (selectedDivision is { } dv && !deploying) OrderDivisionCompanies(dv);
                    if (PickSquad(pt, 1) is Squad foe) { OrderArrows(foe.Centroid()); Charge(foe, Cue.Order); }
                    else
                    {
                        // March there, and charge whoever comes near on the way: the move plus the standing rule for it.
                        OrderArrows(pt); GroupAt(pt, battle.Centroid(1));
                        foreach (var s in Targets().Where(s => Battle.RulesFor(s).Contains(StandingRule.ChargeWhenClose)))
                            Send(s, q => { q.Rule = StandingRule.ChargeWhenClose; q.RuleFired = false; });
                        battle.Log((selected.Count == 0 ? "All troops: " : "Squads: ") + "march there, and charge what comes near");
                    }
                    return;
                }
            }
        }
        if (ms.RightButton == ButtonState.Pressed && pms.RightButton == ButtonState.Released && hud.MinimapAt(ms.Position) is Vector2 rmw)
        {
            if (selectedDivision is { } dv && !deploying) OrderDivisionCompanies(dv);
            OrderArrows(rmw); GroupAt(rmw, battle.Centroid(1));
            return;
        }
        // The turn buttons under the minimap turn the view while held.
        if (ms.LeftButton == ButtonState.Pressed && hud.MapButtonAt(ms.Position) is 0 or 2 && hud.MapButtonAt(ms.Position) is int turn)
        {
            camYaw += (turn == 0 ? -1 : 1) * 1.6f * dt;
            return;
        }
        if (LmbPressed)
        {
            if (hud.MapButtonAt(ms.Position) == 1) { groundView = !(groundView ?? deploying); return; }
            if (hud.DeckTitleAt(ms.Position)) { selected.Clear(); selectedDivision = null; return; }
            if (hud.PauseAt(ms.Position)) { paused = !paused; return; }
            if (hud.SpeedAt(ms.Position) is int si) { speed = si; paused = false; return; }
            if (hud.ModeAt(ms.Position) && battle.Player.Active && !deploying) { SetCommand(false); return; }
            if (hud.CaptainAt(ms.Position))
            {
                // The captain's picture: look at him; twice quickly, step into him.
                if (realTime - lastCaptainClick < DoubleClick && battle.Player.Active && !deploying) { SetCommand(false); return; }
                lastCaptainClick = realTime;
                camFocus = battle.Player.Pos;
                return;
            }
            if (hud.GoalCloseAt(ms.Position)) selectedDivision = null;
            else if (selectedDivision != null && hud.GoalAt(ms.Position) is Goal gg) GiveGoal(selectedDivision, gg);
            else if (hud.DivisionAt(ms.Position) is Division dc)
            {
                selectedDivision = selectedDivision == dc ? null : dc;
                if (selectedDivision != null)
                {
                    selected.Clear();
                    if (realTime - lastCardClick < DoubleClick && dc.Squads.Any(s => s.Alive > 0)) camFocus = dc.Squads.First(s => s.Alive > 0).Centroid();
                }
                lastCardClick = realTime;
            }
            else if (hud.DeployToggleAt(ms.Position) && memory != null)
            {
                memory.DeployAsLast = !memory.DeployAsLast;
                battle.ApplyDeployment(memory.DeployAsLast ? memory.LastDeploy : defaultDeploy);
                battle.Log(memory.DeployAsLast ? "As in your last battle." : "The usual array.");
            }
            else if (hud.ButtonAt(ms.Position) is Cmd cmd) Command(cmd);
            else if (hud.AlertAt(ms.Position) is Alert al)
            {
                // An alert: look there, and pick the company if it is yours to command.
                camFocus = al.Squad is { Alive: > 0 } aq ? aq.Centroid() : al.At;
                if (al.Squad is { } q && Selectable.Contains(q)) { selected.Clear(); selected.Add(q); selectedDivision = null; }
            }
            else if (deploying && hud.BindBadgeAt(ms.Position) is Squad bindSq)
            {
                rebindingSquad = rebindingSquad == bindSq ? null : bindSq;
                selectedDivision = null;
                selected.Clear(); selected.Add(bindSq);
            }
            else if (hud.CardAt(ms.Position) is Squad card)
            {
                rebindingSquad = null;
                dragCard = battle.AtSea ? null : card; dragStartPos = ms.Position; dragMoved = false;
                dragGrabOffset = hud.CardRectOf(card) is Rectangle cr ? new Point(ms.X - cr.X, ms.Y - cr.Y) : new Point(24, 14);
                if (card == lastCardSquad && realTime - lastCardClick < DoubleClick) camFocus = card.Centroid(); // double-click: look at it
                lastCardSquad = card;
                lastCardClick = realTime;
                selectedDivision = null;
                if (add) { if (!selected.Remove(card)) selected.Add(card); }
                else { selected.Clear(); selected.Add(card); }
            }
            else if (hud.MinimapAt(ms.Position) is Vector2 w) { rebindingSquad = null; camFocus = w; }
            else if (!hud.Over(ms.Position)) { rebindingSquad = null; if (!battle.AtSea) GrabDeployed(); boxStart = ms.Position; } // on a chosen company in deployment: drag it
        }
        DragDeployed();
        if (UpdateCardDrag()) return;
        if (LmbReleased && boxStart is Point start)
        {
            boxStart = null;
            var box = BoxOf(start, ms.Position);
            if (battle.AtSea) SeaSelect(box);
            else if (box.Width < 6 && box.Height < 6)
            {
                var sq = PickSquad(mouseGround, 0);
                if (sq?.AiControlled == true) sq = null;
                if (sq != null) selectedDivision = null;
                if (sq == null) { if (!add) selected.Clear(); }
                else if (add) { if (!selected.Remove(sq)) selected.Add(sq); }
                else if (sq == lastFieldSquad && realTime - lastFieldClick < DoubleClick)
                {
                    selected.Clear();
                    var kind = sq.Units.FirstOrDefault(u => u.Active)?.Type.Id;
                    foreach (var s in Selectable)
                        if (s == sq || (kind != null && s.Units.Any(u => u.Active && u.Type.Id == kind))) selected.Add(s);
                }
                else { selected.Clear(); selected.Add(sq); }
                if (sq != null) { lastFieldSquad = sq; lastFieldClick = realTime; }
            }
            else
            {
                if (!add) selected.Clear();
                foreach (var s in Selectable)
                    if (s.Units.Any(u => u.Active && !u.Routing && OnScreen(u.Pos, out var sp) && box.Contains(sp))) selected.Add(s);
            }
        }

        // Right button: move / draw a line / attack.
        if (ms.RightButton == ButtonState.Pressed && pms.RightButton == ButtonState.Released && !hud.Over(ms.Position)) dragStart = mouseGround;
        if (ms.RightButton == ButtonState.Released && dragStart is Vector2 a)
        {
            dragStart = null;
            if (battle.AtSea) { SeaRight(a, mouseGround); return; }
            var enemy = battle.Centroid(1);
            bool click = Vector2.Distance(a, mouseGround) < 2;
            if (selectedDivision is { } dv && !deploying) OrderDivisionCompanies(dv); // an officer takes posts and stances; RMB orders his companies
            if (!deploying && SelectedCrews().Count > 0)
            {
                EngineOrder(mouseGround, click);
                if (!selected.Any(s => s.Works == null)) return;
            }
            if (click && PickSquad(mouseGround, 1) is Squad foe)
            {
                OrderArrows(foe.Centroid());
                Charge(foe, Cue.Order); // click an enemy: attack it (Shift: a reckless charge)
                return;
            }
            OrderArrows(click ? mouseGround : (a + mouseGround) / 2);
            if (click) GroupAt(mouseGround, enemy);   // click: move as they stand, keep width
            else Distribute(a, mouseGround);   // drag: draw the line
            battle.Log((selected.Count == 0 ? "All troops: " : "Squads: ") + (queueing ? "then move there" : "move"));
        }
    }

    /// Handle dragging a division card to reorder (deployment), merge same-type up to max (deployment & battle), or assign to an officer post (deployment).
    bool UpdateCardDrag()
    {
        if (dragCard == null) return false;
        if (ms.LeftButton == ButtonState.Pressed)
        {
            if (Math.Abs(ms.X - dragStartPos.X) > 4 || Math.Abs(ms.Y - dragStartPos.Y) > 4 || hud.CardAt(ms.Position) != dragCard)
                dragMoved = true;
            return false;
        }
        if (!LmbReleased) return false;
        var dragged = dragCard;
        bool moved = dragMoved;
        dragCard = null;
        dragMoved = false;
        if (!moved) return false;

        var (mergeTarget, insertIndex) = hud.RosterDropAt(ms.Position, dragged);
        if (mergeTarget != null)
        {
            if (battle.CannotMergeSameType(dragged, mergeTarget, deploying) is string why)
            {
                battle.Log(why);
                return true;
            }
            var (from, into) = Battle.MergePair(dragged, mergeTarget);
            int movedMen = battle.MergeUpToMax(dragged, mergeTarget, deploying);
            if (movedMen > 0)
            {
                selected.Clear();
                selected.Add(into);
                selected.RemoveWhere(s => s.FoldedInto != null);
                host.Audio?.Play(Cue.Order, 0.6f);
                if (!deploying) battle.SpeakSquadOrder(new[] { into }, "order_merge");
            }
            return true;
        }
        if (deploying && insertIndex >= 0)
        {
            var mine = battle.Commanded.ToList();
            int oldIdx = mine.IndexOf(dragged);
            int targetIdx = insertIndex > oldIdx ? insertIndex - 1 : insertIndex;
            battle.ReorderCommanded(dragged, targetIdx);
            host.Audio?.Play(Cue.Order, 0.4f);
            return true;
        }
        if (deploying && (hud.DivisionAt(ms.Position) ?? (hud.Over(ms.Position) ? null : hud.ZoneAt(mouseGround))) is Division to)
        {
            if (!selected.Contains(dragged)) { selected.Clear(); selected.Add(dragged); }
            MoveTo(to);
            return true;
        }
        return false;
    }

    /// The cursor for what a click would do here: attack a company, select yours, sight an engine or a spell, send the
    /// companies to the ground, drag a box, turn the camera (the kinds are in Cursors.cs).
    CursorKind CommandCursor()
    {
        var p = ms.Position;
        if (wheelOpen) return CursorKind.Pointer;
        if (ms.MiddleButton == ButtonState.Pressed) return CursorKind.Turn;
        if (boxStart is Point bs && (Math.Abs(p.X - bs.X) > 6 || Math.Abs(p.Y - bs.Y) > 6)) return CursorKind.Box;
        if (hud.Over(p))
            return hud.CardAt(p) != null || hud.ButtonAt(p) != null || hud.PauseAt(p) || hud.SpeedAt(p) != null || hud.ModeAt(p) || hud.CaptainAt(p) || hud.AlertAt(p) != null || hud.DivisionAt(p) != null || hud.GoalAt(p) != null || hud.MinimapAt(p) != null
                ? CursorKind.Hand : CursorKind.Pointer;
        if (battle.AtSea) return ShipUnderMouse() is { } ship ? ship.Team == 0 ? CursorKind.Select : CursorKind.Attack : CursorKind.Move;
        if (castBy != null) return CursorKind.Cast;
        if (attackMoveMode) return CursorKind.Attack;
        if (!deploying && SelectedCrews().Count > 0) return CursorKind.Aim;
        bool canOrder = selectedDivision != null || Targets().Count > 0;
        if (canOrder && !deploying && PickSquad(mouseGround, 1) != null) return CursorKind.Attack;
        if (PickSquad(mouseGround, 0) is { AiControlled: false }) return CursorKind.Select;
        return canOrder ? CursorKind.Move : CursorKind.Pointer;
    }

    static Rectangle BoxOf(Point a, Point b) => new(Math.Min(a.X, b.X), Math.Min(a.Y, b.Y), Math.Abs(a.X - b.X), Math.Abs(a.Y - b.Y));

    bool OnScreen(Vector2 p, out Point sp)
    {
        var v = GraphicsDevice.Viewport.Project(new Vector3(p.X, battle.Terrain.Height(p) + 1, p.Y), proj, view, Matrix.Identity);
        sp = new Point((int)v.X, (int)v.Y);
        return v.Z is > 0 and < 1;
    }

    Squad? PickSquad(Vector2 p, int team, float radius = 2f)
    {
        Unit? best = null;
        float bd = radius * radius;
        foreach (var u in battle.Units)
        {
            if (u.Team != team || u.Squad == null || !u.Active || u.Routing) continue;
            float d = Vector2.DistanceSquared(u.Pos, p);
            if (d < bd) { bd = d; best = u; }
        }
        return best?.Squad;
    }

    /// Ray-march the mouse ray onto the terrain.
    Vector2 GroundUnderMouse() => GroundUnder(ms.X, ms.Y);

    Vector2 GroundUnder(int x, int y)
    {
        var vp = GraphicsDevice.Viewport;
        var near = vp.Unproject(new Vector3(x, y, 0), proj, view, Matrix.Identity);
        var far = vp.Unproject(new Vector3(x, y, 1), proj, view, Matrix.Identity);
        if (!float.IsFinite(near.X) || !float.IsFinite(near.Y) || !float.IsFinite(near.Z)
            || !float.IsFinite(far.X) || !float.IsFinite(far.Y) || !float.IsFinite(far.Z)
            || (far - near).LengthSquared() < 1e-8f)
            return camFocus;
        return GroundPick.March(near, far, battle.Terrain, 800, 600) ?? camFocus; // bisects the crossing
    }

    void UpdateCamera()
    {
        if (UpdateSpectatorCamera()) return;
        // Both views are an orbit (focus, yaw, pitch, distance); the transition eases every parameter.
        var t = battle.Terrain;
        var p = battle.Player.Pos;
        bool mounted = battle.Player.Mounted;
        float dt = MathF.Min(MathF.Max(frameDt, 1f / 120f), 0.05f);

        StepFirstPerson(frameDt);

        // Critically damped focus height (CR1/P3.1): eliminates terrain-ripple jitter while keeping 1:1 mouse-look responsiveness.
        float targetY = t.Height(p) + MathHelper.Lerp(mounted ? 2.42f : 1.65f, mounted ? 2.52f : 1.66f, fpK);
        float targetShoulder = MathHelper.Lerp(0.48f, 0.68f, Math.Clamp(fieldDist - 2.4f, 0, 1)); // close in it is a duel camera
        bool atBlows = battle.Player.Action is UnitAction.Windup or UnitAction.Active || battle.Player.Charging;
        if (atBlows && fieldDist < 5) targetShoulder += 0.16f; // the strike shows past your own back
        float targetSpeedPull = mounted ? Math.Clamp((MathF.Abs(battle.Player.Speed) - 4f) / 8f, 0f, 1f) * 0.42f : 0f;
        if (!camInit || shotDir != null)
        {
            camFocusY = targetY;
            camFocusYVel = 0;
            camShoulder = targetShoulder;
            camSpeedPull = targetSpeedPull;
            camFov = 62f;
            camInit = true;
        }
        else
        {
            float w = battle.AtSea && Settings.Current.SteadySea ? 1.2f : 14f; // steadied, the view drifts over the swell
            float acc = w * w * (targetY - camFocusY) - 2f * w * camFocusYVel;
            camFocusYVel += acc * dt;
            camFocusY += camFocusYVel * dt;
            camShoulder = MathHelper.Lerp(camShoulder, targetShoulder, 1f - MathF.Exp(-10f * dt));
            camSpeedPull = MathHelper.Lerp(camSpeedPull, targetSpeedPull, 1f - MathF.Exp(-6f * dt));
        }

        var shoulder = new Vector3(-MathF.Sin(yaw), 0, MathF.Cos(yaw)) * (camShoulder * (1 - fpK)); // over the right shoulder
        var fpFwd = new Vector3(MathF.Cos(yaw), 0, MathF.Sin(yaw)) * (0.14f * fpK);
        var fieldFocus = new Vector3(p.X, camFocusY, p.Y) + shoulder + fpFwd;
        if (Sailing && p == battle.Player.Pos && battle.Player.Vessel is { } ship) {
            var ahead = ship.World(new(ship.HalfLength * 0.45f, 0)) + new Vector2(-MathF.Sin(yaw), MathF.Cos(yaw)) * (ship.HalfBeam + 2);
            fieldFocus = new Vector3(ahead.X, (Settings.Current.SteadySea ? ship.DeckY : ship.DeckHeight(ship.Pos)) + 3.5f, ahead.Y);
        }
        var cmdFocus = new Vector3(camFocus.X, t.Height(camFocus) + filmLift, camFocus.Y);
        float k = MathHelper.SmoothStep(0, 1, blend);
        var focus = Vector3.Lerp(fieldFocus, cmdFocus, k);
        float y = yaw + MathHelper.WrapAngle(camYaw - yaw) * k; // shortest way round
        float pt = MathHelper.Lerp(pitch, camPitch, k);
        float dist = MathHelper.Lerp(MathHelper.Lerp(Sailing ? sailDist : fieldDist + (mounted ? 0.58f + camSpeedPull : 0), 0.01f, fpK), zoom, k);
        if (intro >= 0)
        {
            // The opening: from high over the far side the camera swings round and down to where you deploy.
            float e = Ease.InOut(intro / IntroTime), o = 1 - e;
            focus = Vector3.Lerp(new Vector3(0, t.Height(Vector2.Zero), 0), focus, e);
            y += 2.2f * o; pt = MathHelper.Lerp(pt, 0.85f, 0.5f * o); dist *= 1 + 0.9f * o;
        }
        if (ending >= 0 && !pursuing && shotDir == null)
        {
            // The fight is decided: the camera draws up and back to show the field.
            float r = Ease.InOut(Math.Clamp(ending / 2.5f, 0, 1)) * (1 - k);
            dist += 7 * r; pt += 0.3f * r;
        }
        var look = new Vector3(MathF.Cos(y) * MathF.Cos(pt), -MathF.Sin(pt), MathF.Sin(y) * MathF.Cos(pt));
        var shake = film != null ? FilmShake() : Shake() + UpdateCamKick();
        var rawEye = focus - look * dist;
        if (k < 0.5f && dist > 0.25f) rawEye = PullCameraIn(focus, rawEye);
        eye = rawEye + shake * (1 - 0.65f * fpK);
        focus += shake * 0.6f;
        focusPoint = focus;
        eye.Y = MathF.Max(eye.Y, t.Height(new Vector2(eye.X, eye.Z)) + 0.45f); // never under the ground

        // Dynamic FOV (CR1): wider base in 1st person, +5 deg on sprint/gallop, -4/-10 deg on charged swings/bow draw.
        bool sprinting = battle.Player.Active && (mounted ? MathF.Abs(battle.Player.Speed) > 7f : battle.Input.Sprint && battle.Input.Move != Vector2.Zero);
        float drawZoom = battle.Player.Type.Ammo > 0 ? 10f : 4f;
        float baseFov = MathHelper.Lerp(Settings.Current.ThirdPersonFov, Settings.Current.FirstPersonFov, fpK);
        if (fpK > 0.5f) drawZoom = battle.Player.Type.Ammo > 0 ? 20f : 3f;
        float targetFov = baseFov + (Sailing && Settings.Current.FovEffects && battle.Player.Vessel is { } under ? MathF.Min(10, MathF.Abs(under.Speed)) : 0) + (!Settings.Current.FovEffects ? 0f : (sprinting ? 5f : 0f) - (battle.Player.Charging ? drawZoom * battle.Player.Charge : 0f));
        camFov = MathHelper.Lerp(camFov, targetFov, 1f - MathF.Exp(-8f * dt));
        fovKick = MathF.Max(0f, fovKick - frameDt * 12f);
        float fov = (pressFov is float pf && k > 0.5f ? pf : MathHelper.Lerp(camFov, 45f, k)) - (Settings.Current.FovEffects ? fovKick : 0) * (1f - MathHelper.SmoothStep(0, 1, k));

        proj = Matrix.CreatePerspectiveFieldOfView(MathHelper.ToRadians(fov), GraphicsDevice.Viewport.AspectRatio, fpK > 0.5f ? 0.08f : 0.15f, battle.AtSea ? 3000 : 700);
        if (film != null) proj.M31 += filmShift;
        view = FirstPersonView(y, pt, focus, k) ?? Matrix.CreateLookAt(eye, focus, FilmUp(focus - eye)) * AnswerTheBody(dt, k);
        hud.CamYaw = y;
        hud.CamFocus = camFocus;
    }

    /// Wall & building pull-in (CR1): clip segment from focus to eye against Fortress walls, towers and buildings.
    Vector3 PullCameraIn(Vector3 focus, Vector3 desiredEye)
    {
        var wall = battle.Wall;
        if (wall == null) return desiredEye;
        var a = new Vector2(focus.X, focus.Z);
        var b = new Vector2(desiredEye.X, desiredEye.Z);
        var d = b - a;
        if (d.LengthSquared() < 0.04f) return desiredEye;
        float bestT = 1f;

        // Fortress walls (skip breached segments and open gates).
        foreach (var seg in wall.Segments)
        {
            if (seg.Breached) continue;
            if (seg.IsGate && seg.GateIndex >= 0 && seg.GateIndex < wall.Gates.Count && wall.Gates[seg.GateIndex].Open) continue;
            float hitT = SegSegT(a, b, seg.A, seg.B);
            if (hitT < bestT)
            {
                float yAtHit = MathHelper.Lerp(focus.Y, desiredEye.Y, hitT);
                float groundAtHit = battle.Terrain.Height(Vector2.Lerp(a, b, hitT));
                if (yAtHit < groundAtHit + seg.Height + 0.4f) bestT = hitT;
            }
        }
        // Fortress towers.
        foreach (var tw in wall.Towers)
        {
            float hitT = SegCircleT(a, b, tw.Pos, tw.Radius + 0.35f);
            if (hitT < bestT) bestT = hitT;
        }
        // Interior buildings / village houses.
        foreach (var bld in wall.Buildings)
        {
            float hitT = SegObbT(a, b, bld.Pos, bld.Along, bld.Across, bld.W * 0.5f + 0.35f, bld.D * 0.5f + 0.35f);
            if (hitT < bestT) bestT = hitT;
        }
        if (bestT >= 0.999f) return desiredEye;
        return Vector3.Lerp(focus, desiredEye, Math.Clamp(bestT * 0.9f, 0.15f, 1f));
    }

    static float SegSegT(Vector2 p, Vector2 p2, Vector2 q, Vector2 q2)
    {
        var r = p2 - p;
        var s = q2 - q;
        float denom = r.X * s.Y - r.Y * s.X;
        if (MathF.Abs(denom) < 1e-6f) return 1f;
        var qp = q - p;
        float t = (qp.X * s.Y - qp.Y * s.X) / denom;
        float u = (qp.X * r.Y - qp.Y * r.X) / denom;
        return t is > 0.02f and < 1f && u is >= 0f and <= 1f ? t : 1f;
    }

    static float SegCircleT(Vector2 a, Vector2 b, Vector2 c, float r)
    {
        var d = b - a;
        var f = a - c;
        float qa = Vector2.Dot(d, d);
        if (qa < 1e-6f) return 1f;
        float qb = 2f * Vector2.Dot(f, d);
        float qc = Vector2.Dot(f, f) - r * r;
        float disc = qb * qb - 4f * qa * qc;
        if (disc < 0) return 1f;
        float t = (-qb - MathF.Sqrt(disc)) / (2f * qa);
        return t is > 0.02f and < 1f ? t : 1f;
    }

    static float SegObbT(Vector2 a, Vector2 b, Vector2 c, Vector2 along, Vector2 across, float hx, float hy)
    {
        var da = a - c;
        var db = b - c;
        float ax = Vector2.Dot(da, along), ay = Vector2.Dot(da, across);
        float bx = Vector2.Dot(db, along), by = Vector2.Dot(db, across);
        float dx = bx - ax, dy = by - ay;
        float tmin = 0f, tmax = 1f;
        if (MathF.Abs(dx) < 1e-6f) { if (MathF.Abs(ax) > hx) return 1f; }
        else
        {
            float t1 = (-hx - ax) / dx, t2 = (hx - ax) / dx;
            if (t1 > t2) (t1, t2) = (t2, t1);
            tmin = MathF.Max(tmin, t1); tmax = MathF.Min(tmax, t2);
            if (tmin > tmax) return 1f;
        }
        if (MathF.Abs(dy) < 1e-6f) { if (MathF.Abs(ay) > hy) return 1f; }
        else
        {
            float t1 = (-hy - ay) / dy, t2 = (hy - ay) / dy;
            if (t1 > t2) (t1, t2) = (t2, t1);
            tmin = MathF.Max(tmin, t1); tmax = MathF.Min(tmax, t2);
            if (tmin > tmax) return 1f;
        }
        return tmin is > 0.02f and < 1f ? tmin : 1f;
    }
}

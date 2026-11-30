using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace Ironfield;

/// Dev Arena / AI-vs-AI in-person spectator camera (Free-Cam, Unit Follow-Cam, Tactical Overview)
/// and fast iteration controls (0.1x slow-mo, single-tick step, instant rematch, live No-Rout toggle, HUD hide).
partial class BattleScreen
{
    enum SpectatorCam { Free, Follow, Tactical }

    /// True when watching a pure AI-vs-AI battle with no live player captain on the field.
    bool Spectating => battle != null && battle.Options.AutoPlayer && !battle.Player.Active && shotDir == null && film == null;

    SpectatorCam specCam = SpectatorCam.Free;
    SpectatorCam specLastInPerson = SpectatorCam.Free;
    Vector3 specPos;
    float specYaw = MathHelper.Pi, specPitch = 0.08f, specSpeed = 12f;
    Unit? specFollow;
    float specFollowDist = 3.2f;
    bool singleStep;

    /// Position the spectator camera at eye level on the flank of the clash line so you start in person.
    void InitSpectator()
    {
        var c0 = battle.Centroid(0);
        var c1 = battle.Centroid(1);
        var mid = (c0 + c1) * 0.5f;
        float sep = Vector2.Distance(c0, c1);
        float sideOff = Math.Clamp(sep * 0.4f, 8f, 22f);
        var at = mid + new Vector2(sideOff, 0);
        specPos = new Vector3(at.X, battle.Terrain.Height(at) + 1.9f, at.Y);
        var toMid = mid - at;
        specYaw = toMid.LengthSquared() > 0.01f ? MathF.Atan2(toMid.Y, toMid.X) : MathHelper.Pi;
        specPitch = 0.06f;
        specSpeed = 12f;
        specFollow = null;
        specFollowDist = 3.2f;
        specCam = SpectatorCam.Free;
        specLastInPerson = SpectatorCam.Free;
        command = false;
        blend = 0;
        skipMouse = true;
    }

    /// Dev iteration hotkeys available in any Quick Battle / AI Arena run.
    /// Returns true if the battle was restarted this frame.
    bool SpectatorDevKeys()
    {
        if (shotDir != null || film != null || menuOpen || helpOpen) return false;
        bool inLab = lastQuickConfig != null || Spectating;
        if (!inLab) return false;

        // H: hide/show HUD for clean visual evaluation.
        if (Pressed(Keys.H)) { hudHidden = !hudHidden; battle.Log(hudHidden ? "HUD hidden (H to restore)" : "HUD shown"); }

        // F3: toggle No-Rout (fight to the death) live.
        if (Pressed(Keys.F3))
        {
            battle.Options.NoRout = !battle.Options.NoRout;
            if (battle.Options.NoRout)
                foreach (var u in battle.Units)
                    if (u.Active && u.Routing) { u.Routing = false; u.Morale = MathF.Max(u.Morale, 60f); }
            battle.Log(battle.Options.NoRout ? "No-Rout: ON (fight to the death)" : "No-Rout: OFF");
        }

        // Period (.): pause and advance exactly 1 sim tick (1/60s).
        if (Pressed(Keys.OemPeriod) && !deploying)
        {
            paused = true;
            singleStep = true;
        }

        // R: instant rematch (same seed); Shift+R: rematch with a new random seed.
        if (lastQuickConfig != null && Pressed(Keys.R))
        {
            bool shift = kb.IsKeyDown(Keys.LeftShift) || kb.IsKeyDown(Keys.RightShift);
            if (shift) lastQuickConfig.Seed = Random.Shared.Next(1, 99999);
            var prevCam = specCam;
            BeginQuickBattle(lastQuickConfig);
            if (Spectating && prevCam == SpectatorCam.Tactical)
            {
                specCam = SpectatorCam.Tactical;
                SetCommand(true);
            }
            return true;
        }
        return false;
    }

    void SetSpectatorCam(SpectatorCam next)
    {
        if (next == SpectatorCam.Follow && (specFollow == null || !specFollow.Active))
            specFollow = PickFollowTarget(preferTeam: -1);
        if (next == SpectatorCam.Follow && specFollow == null) next = SpectatorCam.Free;
        if (next != SpectatorCam.Tactical) specLastInPerson = next;
        specCam = next;
        bool tac = next == SpectatorCam.Tactical;
        if (tac != command) SetCommand(tac);
        if (tac) { camFocus = new Vector2(specPos.X, specPos.Z); camYaw = specYaw; camPitch = 0.95f; }
        else { blend = 0; skipMouse = true; }
    }

    void SpectatorControls(float dt)
    {
        if (ctl.Pressed(Act.CameraView))
            SetSpectatorCam(specCam switch { SpectatorCam.Free => SpectatorCam.Follow, SpectatorCam.Follow => SpectatorCam.Tactical, _ => SpectatorCam.Free });
        else if (ctl.Pressed(Act.CommandView))
            SetSpectatorCam(specCam == SpectatorCam.Tactical ? specLastInPerson : SpectatorCam.Tactical);

        if (specCam == SpectatorCam.Tactical)
        {
            CommandControls(dt);
            if (Pressed(Keys.F) && PickUnitNear(mouseGround, 5f) is Unit hover)
            {
                specFollow = hover;
                SetSpectatorCam(SpectatorCam.Follow);
            }
            return;
        }

        // In-person Free-Cam or Follow-Cam: locked mouse-look.
        if (IsActive)
        {
            var c = new Point(GraphicsDevice.Viewport.Width / 2, GraphicsDevice.Viewport.Height / 2);
            var d = (ms.Position - c).ToVector2();
            if (!skipMouse)
            {
                float k = 0.0035f * ctl.Sensitivity;
                specYaw += d.X * k;
                specPitch = Math.Clamp(specPitch + d.Y * k * (ctl.InvertY ? -1 : 1), -1.25f, 1.35f);
            }
            skipMouse = false;
            Mouse.SetPosition(c.X, c.Y);
        }
        else skipMouse = true;

        int wheel = ms.ScrollWheelValue - pms.ScrollWheelValue;

        if (specCam == SpectatorCam.Free)
        {
            if (wheel != 0) specSpeed = Math.Clamp(specSpeed * (wheel > 0 ? 1.18f : 0.85f), 2.5f, 55f);
            float mult = kb.IsKeyDown(Keys.LeftShift) || kb.IsKeyDown(Keys.RightShift) ? 3.2f
                : kb.IsKeyDown(Keys.LeftControl) || kb.IsKeyDown(Keys.RightControl) ? 0.3f : 1f;
            var f = Forward(specYaw);
            var r = RightOf(f);
            float fwd = ctl.Axis(Act.Forward, Act.Back);
            float right = ctl.Axis(Act.Right, Act.Left);
            float up = (kb.IsKeyDown(Keys.E) ? 1f : 0f) - (kb.IsKeyDown(Keys.Q) ? 1f : 0f);
            var move2 = f * fwd + r * right;
            if (move2.LengthSquared() > 1f) move2.Normalize();
            float step = specSpeed * mult * dt;
            specPos.X += move2.X * step;
            specPos.Z += move2.Y * step;
            specPos.Y += up * step * 0.75f;

            // Keep within terrain bounds and safely above the ground.
            float lim = battle.Terrain.Half - 10f;
            specPos.X = Math.Clamp(specPos.X, -lim, lim);
            specPos.Z = Math.Clamp(specPos.Z, -lim, lim);
            float ground = battle.Terrain.Height(new Vector2(specPos.X, specPos.Z));
            if (Pressed(Keys.G)) specPos.Y = ground + 1.75f;
            else specPos.Y = Math.Clamp(specPos.Y, ground + 0.55f, ground + 120f);

            if (LmbPressed || Pressed(Keys.F))
            {
                var target = PickUnitAlongRay(specPos, LookDir(specYaw, specPitch), 45f) ?? PickFollowTarget(-1);
                if (target != null) { specFollow = target; SetSpectatorCam(SpectatorCam.Follow); }
            }
        }
        else // SpectatorCam.Follow
        {
            if (specFollow == null || !specFollow.Active)
            {
                int prefTeam = specFollow?.Team ?? -1;
                specFollow = PickFollowTarget(prefTeam, specFollow?.Pos);
                if (specFollow == null) { SetSpectatorCam(SpectatorCam.Free); return; }
            }
            if (wheel != 0) specFollowDist = Math.Clamp(specFollowDist - wheel * 0.004f, 0.15f, 16f);

            if (Pressed(Keys.F)) { specPos = eye; SetSpectatorCam(SpectatorCam.Free); return; }
            if (Pressed(Keys.N) || Pressed(Keys.Right) || LmbPressed) specFollow = CycleFollowUnit(specFollow, +1);
            else if (Pressed(Keys.B) || Pressed(Keys.Left) || (ms.RightButton == ButtonState.Pressed && pms.RightButton == ButtonState.Released))
                specFollow = CycleFollowUnit(specFollow, -1);
            else if (Pressed(Keys.T))
                specFollow = PickFollowTarget(1 - specFollow.Team, specFollow.Pos) ?? specFollow;
        }
    }

    static Vector3 LookDir(float y, float pt) => new(MathF.Cos(y) * MathF.Cos(pt), -MathF.Sin(pt), MathF.Sin(y) * MathF.Cos(pt));

    /// Compute view/proj for Free-Cam or Follow-Cam when spectating in person. Returns true if handled.
    bool UpdateSpectatorCamera()
    {
        if (!Spectating || specCam == SpectatorCam.Tactical) return false;
        var t = battle.Terrain;
        var look = LookDir(specYaw, specPitch);
        if (specCam == SpectatorCam.Free)
        {
            eye = specPos;
            focusPoint = eye + look * 10f;
            camFocus = new Vector2(specPos.X, specPos.Z);
        }
        else
        {
            if (specFollow == null || !specFollow.Active) specFollow = PickFollowTarget(-1);
            if (specFollow == null)
            {
                eye = specPos;
                focusPoint = eye + look * 10f;
            }
            else
            {
                var u = specFollow;
                float h = t.Height(u.Pos) + (u.Mounted ? 2.4f : 1.55f);
                var target = new Vector3(u.Pos.X, h, u.Pos.Y);
                var rawEye = target - look * specFollowDist;
                if (specFollowDist > 0.25f) rawEye = PullCameraIn(target, rawEye);
                rawEye.Y = MathF.Max(rawEye.Y, t.Height(new Vector2(rawEye.X, rawEye.Z)) + 0.45f);
                eye = rawEye;
                focusPoint = target;
                specPos = eye;
                camFocus = u.Pos;
            }
        }
        proj = Matrix.CreatePerspectiveFieldOfView(MathHelper.ToRadians(62f), GraphicsDevice.Viewport.AspectRatio, 0.15f, 700f);
        view = Matrix.CreateLookAt(eye, focusPoint, Vector3.Up);
        hud.CamYaw = specYaw;
        hud.CamFocus = camFocus;
        return true;
    }

    Unit? PickUnitNear(Vector2 pos, float radius)
    {
        Unit? best = null;
        float bd = radius * radius;
        for (int i = 0; i < battle.Units.Count; i++)
        {
            var u = battle.Units[i];
            if (!u.Active) continue;
            float d = Vector2.DistanceSquared(u.Pos, pos);
            if (d < bd) { bd = d; best = u; }
        }
        return best;
    }

    Unit? PickUnitAlongRay(Vector3 origin, Vector3 dir, float maxDist)
    {
        Unit? best = null;
        float bestScore = float.MaxValue;
        for (int i = 0; i < battle.Units.Count; i++)
        {
            var u = battle.Units[i];
            if (!u.Active) continue;
            var up = new Vector3(u.Pos.X, battle.Terrain.Height(u.Pos) + (u.Mounted ? 1.8f : 1.1f), u.Pos.Y);
            var to = up - origin;
            float along = Vector3.Dot(to, dir);
            if (along < 0.8f || along > maxDist) continue;
            float perp = (to - dir * along).Length();
            if (perp > 1.8f + along * 0.06f) continue;
            float score = perp + along * 0.04f;
            if (score < bestScore) { bestScore = score; best = u; }
        }
        return best;
    }

    Unit? PickFollowTarget(int preferTeam, Vector2? near = null)
    {
        var refPos = near ?? new Vector2(specPos.X, specPos.Z);
        Unit? best = null;
        float bestDist = float.MaxValue;
        for (int pass = 0; pass < 2 && best == null; pass++)
        {
            for (int i = 0; i < battle.Units.Count; i++)
            {
                var u = battle.Units[i];
                if (!u.Active) continue;
                if (pass == 0 && preferTeam >= 0 && u.Team != preferTeam) continue;
                float d = Vector2.DistanceSquared(u.Pos, refPos);
                if (d < bestDist) { bestDist = d; best = u; }
            }
        }
        return best;
    }

    Unit? CycleFollowUnit(Unit current, int dir)
    {
        var active = new List<Unit>(64);
        for (int i = 0; i < battle.Units.Count; i++)
            if (battle.Units[i].Active && battle.Units[i].Team == current.Team) active.Add(battle.Units[i]);
        if (active.Count == 0) return PickFollowTarget(-1);
        int idx = active.IndexOf(current);
        if (idx < 0) return active[0];
        return active[(idx + dir + active.Count) % active.Count];
    }

    /// Minimal, readable spectator overlay drawn on top of the battle when watching AI vs AI.
    void DrawSpectatorOverlay()
    {
        if (!Spectating || hudHidden || Overlay) return;
        var vp = GraphicsDevice.Viewport;
        int u = Math.Max(1, vp.Height / 720);
        int U(float v) => (int)MathF.Round(v * u);
        var ui = tipUi;
        ui.Begin(vp, ms.Position, false);

        // Top-center compact scoreboard (only when in-person, since Tactical view already draws Hud.TopBar).
        if (specCam != SpectatorCam.Tactical)
        {
            int alive0 = 0, alive1 = 0;
            for (int i = 0; i < battle.Units.Count; i++)
            {
                var un = battle.Units[i];
                if (!un.Active) continue;
                if (un.Team == 0) alive0++; else alive1++;
            }
            int bw = U(380), bh = U(34);
            var bar = new Rectangle((vp.Width - bw) / 2, U(10), bw, bh);
            ui.Rect(bar, new Color(12, 14, 18) * 0.78f);
            ui.Frame(bar, Kit.GiltDark * 0.8f, U(1));

            int pal0 = battle.Options.Palette[0], pal1 = battle.Options.Palette[1];
            Color c0 = Style.Sides[Math.Clamp(pal0, 0, Style.Sides.Length - 1)].Ui;
            Color c1 = Style.Sides[Math.Clamp(pal1, 0, Style.Sides.Length - 1)].Ui;
            float frac = alive0 + alive1 == 0 ? 0.5f : alive0 / (float)(alive0 + alive1);
            int pad = U(10), tw = bw - pad * 2;
            int t = (int)battle.Time;
            string mid = paused ? "PAUSED" : Speeds[speed] != 1f ? $"X{Speeds[speed]:0.##}" : $"{t / 60}:{t % 60:00}";
            if (battle.Options.NoRout) mid += " · NO-ROUT";
            ui.Text($"{alive0}", bar.X + pad, bar.Y + U(5), c0, 1);
            ui.TextC(mid, bar.Center.X, bar.Y + U(5), paused ? Gold : Style.Text, 1);
            ui.TextR($"{alive1}", bar.Right - pad, bar.Y + U(5), c1, 1);
            ui.TugBar(new Rectangle(bar.X + pad, bar.Y + U(21), tw, U(6)), frac, c0, c1);
        }

        // Bottom-left unit card when following a fighter.
        if (specCam == SpectatorCam.Follow && specFollow is { Active: true } fu)
        {
            int cw = U(250), ch = U(68);
            var card = new Rectangle(U(14), vp.Height - ch - U(34), cw, ch);
            ui.Rect(card, new Color(12, 14, 18) * 0.82f);
            Color tc = Style.Sides[Math.Clamp(fu.Palette, 0, Style.Sides.Length - 1)].Ui;
            ui.Frame(card, tc * 0.85f, U(1));
            int x = card.X + U(8), y = card.Y + U(6);
            string teamLbl = fu.Team == 0 ? "TEAM 0" : "TEAM 1";
            ui.TextFit($"{fu.Type.Name.ToUpperInvariant()} (T{fu.Type.Tier}) · {teamLbl}", x, y, cw - U(16), tc, 1);
            y += U(14);
            string act = fu.Routing ? "ROUTING" : fu.Action == UnitAction.None ? (fu.Mounted ? "RIDING" : "MOVING") : fu.Action.ToString().ToUpperInvariant();
            ui.TextFit($"STATE: {act}   MORALE: {fu.Morale:0}", x, y, cw - U(16), Style.Text, 1);
            y += U(16);
            int barW = cw - U(16);
            float hpF = Math.Clamp(fu.Hp / MathF.Max(1f, fu.Type.MaxHp), 0f, 1f);
            ui.Rect(new Rectangle(x, y, barW, U(8)), Color.Black * 0.6f);
            ui.Rect(new Rectangle(x, y, (int)(barW * hpF), U(8)), new Color(195, 58, 52));
            ui.Text($"HP {fu.Hp:0}/{fu.Type.MaxHp:0}", x + U(4), y, Color.White, 1);
            y += U(12);
            float stF = Math.Clamp(fu.Stamina / 100f, 0f, 1f);
            ui.Rect(new Rectangle(x, y, barW, U(6)), Color.Black * 0.6f);
            ui.Rect(new Rectangle(x, y, (int)(barW * stF), U(6)), Kit.Gilt);
        }

        // Bottom-center key legend strip.
        string legend = specCam switch
        {
            SpectatorCam.Free => $"FREE CAM ({specSpeed:0}M/S)  |  WASD MOVE · Q/E HEIGHT · G GROUND · LMB/F FOLLOW · V/TAB VIEW · SPACE PAUSE · . STEP · [/] SPEED · R REMATCH · F3 NO-ROUT · H HUD",
            SpectatorCam.Follow => "FOLLOW CAM  |  MOUSE ORBIT · SCROLL ZOOM · N/B NEXT/PREV · T TEAM · F FREE · V/TAB VIEW · SPACE PAUSE · . STEP · [/] SPEED · R REMATCH · F3 NO-ROUT · H HUD",
            _ => "TACTICAL CAM  |  WASD PAN · MMB ORBIT · F FOLLOW UNIT · V/TAB IN-PERSON · SPACE PAUSE · . STEP · [/] SPEED · R REMATCH · F3 NO-ROUT · H HUD",
        };
        int lh = U(20);
        var strip = new Rectangle(U(14), vp.Height - lh - U(8), vp.Width - U(28), lh);
        ui.Rect(strip, new Color(10, 12, 16) * 0.72f);
        ui.TextC(ui.Fit(legend, strip.Width - U(12)), strip.Center.X, strip.Y + U(5), Style.Dim, 1);

        ui.End();
    }
}

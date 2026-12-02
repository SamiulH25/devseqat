using Microsoft.Xna.Framework;

namespace Ironfield;

/// Hud: the full-screen overlays: the menu, the after-action result (with the strength of both sides over the battle) and
/// the controls sheet, all as iron plates with a ribbon title.
sealed partial class Hud
{
    // Each side's strength sampled every second of battle time, for the chart on the result.
    readonly List<(float S0, float S1)> strength = new();
    Battle? sampled;
    float sampledAt = -1;

    /// Record both sides' strength once a second; a new battle (or a replay rewinding) starts the record again.
    void SampleStrength()
    {
        if (sampled != B || B.Time < sampledAt) { strength.Clear(); sampled = B; sampledAt = -1; }
        if (B.Winner >= 0 && strength.Count > 0) return;
        if (B.Time - sampledAt < 1 && strength.Count > 0) return;
        strength.Add((Strength(0), Strength(1)));
        sampledAt = B.Time;
    }

    void Overlay(Rectangle r, string title, Color tc)
    {
        Rect(new Rectangle(0, 0, W, H), Color.Black * 0.5f);
        kit.PlateBody(r, Kit.Gilt);
        if (title != "") kit.Ribbon(r.Center.X, r.Y - U(12), title, Kit.Mul(tc, 0.66f), 2);
    }

    void MenuButtons()
    {
        foreach (var (r, m) in menu)
            kit.Gilded(r, m switch { MenuItem.Resume => "RESUME", MenuItem.Controls => "CONTROLS", MenuItem.NewBattle => "REMATCH", MenuItem.BattleSetup => "BATTLE LAB", MenuItem.Withdraw => "WITHDRAW",
                MenuItem.Continue => "CONTINUE", MenuItem.Title => "QUIT TO TITLE", MenuItem.Settings => "SETTINGS", _ => "QUIT" }, tone: m is MenuItem.Continue or MenuItem.Resume ? Ok : null);
    }

    void Menu()
    {
        var top = menu.Count > 0 ? menu[0].R.Y : H / 2;
        var r = new Rectangle(W / 2 - U(140), top - U(30), U(280), menu.Count * U(38) + U(44));
        Overlay(r, "IRONFIELD", Gold);
        MenuButtons();
    }

    /// Where the result panel sits (Layout puts its buttons along the bottom).
    Rectangle ResultBox => new(W / 2 - U(400), H / 2 - U(176), U(800), U(352));

    /// Clean non-blocking VICTORY banner + bottom pursuit prompt during ride-down (Pillar 4 P4.4).
    void DrawVictoryBanner()
    {
        float fade = Math.Clamp(VictorySince < 0 ? 1f : VictorySince / 0.45f, 0f, 1f);
        int fleeing = 0;
        for (int i = 0; i < B.Units.Count; i++)
            if (B.Units[i].Team == 1 && B.Units[i].Active && B.Units[i].Routing) fleeing++;

        // Top-center atmospheric VICTORY banner below the tally bar.
        int bw = U(380), bh = U(58);
        int bx = (W - bw) / 2, by = U(46);
        var banner = new Rectangle(bx, by, bw, bh);
        var chrome = UiChrome.For(sb.GraphicsDevice);
        int cb = Math.Max(4, U(6));
        chrome.Draw9(sb, banner, UiChrome.PlateFill, 10, cb, Color.White * (0.93f * fade));
        chrome.Draw9(sb, banner, UiChrome.PlateFrame, 10, cb, Kit.Gilt * (0.96f * fade));
        // Gilded rules optically centered on the spaced "V I C T O R Y" headline
        string title = "V I C T O R Y";
        int titleW = TW(title, 3);
        int ry = by + U(20);
        int ruleW = Math.Max(U(24), (bw - titleW) / 2 - U(28));
        Rect(new Rectangle(bx + U(16), ry, ruleW, U(2)), Kit.Gilt * (0.78f * fade));
        Rect(new Rectangle(banner.Right - U(16) - ruleW, ry, ruleW, U(2)), Kit.Gilt * (0.78f * fade));
        TextC(title, W / 2f, by + U(10), Gold * fade, 3);
        string sub = fleeing > 0 ? $"THE ENEMY FLEES   -   {fleeing} ROUTING" : "THE FIELD IS YOURS";
        TextC(sub, W / 2f, by + U(38), Kit.Parchment * (0.96f * fade), 1);

        // Quiet bottom-center pursuit prompt in the open bottom strip between vitals and arm chips.
        string prompt = $"[{Ctl.First(Act.CommandView)}] / [ENTER] LEAVE FIELD   -   OR RIDE DOWN THE ROUTING FOE";
        int pw = Math.Max(U(380), TW(prompt, 1) + U(30)), ph = U(22);
        var card = new Rectangle((W - pw) / 2, H - U(16) - ph, pw, ph);
        chrome.Draw9(sb, card, UiChrome.PlateFill, 10, Math.Max(3, U(5)), Color.White * (0.86f * fade));
        chrome.Draw9(sb, card, UiChrome.PlateFrame, 10, Math.Max(3, U(5)), Kit.Gilt * (0.78f * fade));
        TextC(prompt, W / 2f, card.Y + U(7), Kit.Parchment * (0.94f * fade), 1);
    }

    /// The after-action report: the tally side against side, the strength of both over the battle, and how it went.
    void Result()
    {
        bool won = B.Winner == 0;
        var r = ResultBox;
        float since = Ironfield.Ui.Since(9001);
        Rect(new Rectangle(0, 0, W, H), Color.Black * (0.5f * Math.Clamp(since / 0.4f, 0, 1)));
        kit.PlateBody(r, won ? Kit.Gilt : Bad);
        kit.Ribbon(r.Center.X, r.Y - U(16), won ? "VICTORY" : "DEFEAT", Kit.Mul(won ? Kit.Gilt : Bad, 0.66f), 3);
        if (since < 1) Kit.Shine(kit, new Rectangle(r.X, r.Y - U(30), r.Width, U(30)), since);
        int pad = U(16), lw = U(420);
        var tally = Well(new Rectangle(r.X + pad, r.Y + U(28), lw, U(160)), "THE TALLY", Gold);
        Tally(tally);
        var chart = Well(new Rectangle(r.X + pad, r.Y + U(196), lw, r.Height - U(196) - U(54)), "STRENGTH", Friendly);
        StrengthChart(chart);
        var how = Well(new Rectangle(r.X + pad + lw + U(10), r.Y + U(28), r.Width - lw - 2 * pad - U(10), r.Height - U(82)), "HOW IT WENT", Gold);
        int ty = how.Y;
        foreach (var (text, at) in B.History.TakeLast(Math.Max(1, how.Height / U(14))))
        {
            int s = (int)at;
            var line = text.ToUpperInvariant();
            int fit = (how.Width - U(46)) / U(6);
            if (line.Length > fit) line = line[..Math.Max(1, fit - 1)] + ".";
            bool foe = line.StartsWith("ENEMY") || line.StartsWith("THE ENEMY");
            Rect(new Rectangle(how.X + U(1), ty + U(5), U(1), U(10)), Color.White * 0.1f);
            Rect(new Rectangle(how.X, ty + U(2), U(3), U(3)), foe ? Foe : Gold);
            Text($"{s / 60}:{s % 60:00}", how.X + U(8), ty, Dim, 1);
            Text(line, how.X + U(42), ty, foe ? Foe : Color.White, 1);
            ty += U(14);
        }
        MenuButtons();
    }

    /// A sunken box with a small heading; returns the inside.
    Rectangle Well(Rectangle r, string title, Color c)
    {
        Rect(r, Color.Black * 0.22f);
        Frame(r, Color.White * 0.06f, U(1));
        Rect(new Rectangle(r.X, r.Y, U(2), U(14)), c);
        Text(title, r.X + U(8), r.Y + U(4), c, 1);
        return new Rectangle(r.X + U(8), r.Y + U(18), r.Width - U(16), r.Height - U(24));
    }

    /// Both sides' shields and mirrored bars for men, fallen, fled, standing and horses lost.
    void Tally(Rectangle c)
    {
        kit.Shield(new Rectangle(c.X, c.Y, U(24), U(29)), SideArms(0));
        kit.Shield(new Rectangle(c.Right - U(24), c.Y, U(24), U(29)), SideArms(1));
        Text("YOUR ARMY", c.X + U(30), c.Y + U(4), SideArms(0).Ui);
        TextR("THE ENEMY", c.Right - U(30), c.Y + U(4), Foe);
        var rows = new (string Label, Func<int, int> F)[]
        {
            ("MEN", t => B.Units.Count(u => u.Team == t)),
            ("FALLEN", t => B.Units.Count(u => u.Team == t && u.Dead)),
            ("FLED", t => B.Units.Count(u => u.Team == t && (u.Fled || (u.Active && u.Routing)))),
            ("STANDING", t => B.Units.Count(u => u.Team == t && u.Active && !u.Routing)),
            ("HORSES LOST", t => B.DeadHorses.Count(h => h.Team == t)),
        };
        int y = c.Y + U(36), mid = c.Center.X, half = c.Width / 2 - U(44) - U(30); // room at each end for the number, on the bar's own row
        int max = Math.Max(1, Math.Max(rows[0].F(0), rows[0].F(1)));
        foreach (var (label, f) in rows)
        {
            int a = f(0), b = f(1);
            TextC(label, mid, y + U(1), Dim, 1);
            int wa = (int)(half * a / (float)max), wb = (int)(half * b / (float)max);
            Rect(new Rectangle(mid - U(44) - half, y, half, U(8)), Color.Black * 0.4f);
            Rect(new Rectangle(mid + U(44), y, half, U(8)), Color.Black * 0.4f);
            kit.VGrad(new Rectangle(mid - U(44) - wa, y, wa, U(8)), Kit.Mul(SideArms(0).Ui, 1.1f), Kit.Mul(SideArms(0).Ui, 0.6f), 1);
            kit.VGrad(new Rectangle(mid + U(44), y, wb, U(8)), Kit.Mul(Foe, 1.1f), Kit.Mul(Foe, 0.6f), 1);
            TextR($"{a}", mid - U(48) - half, y + U(1), a > 0 ? Color.White : Dim, 1);
            Text($"{b}", mid + U(48) + half, y + U(1), b > 0 ? Color.White : Dim, 1);
            y += U(19);
        }
        int time = (int)B.Time;
        TextC($"YOUR KILLS {B.PlayerKills}   BATTLE TIME {time / 60}:{time % 60:00}", mid, c.Bottom - U(7), Gold, 1);
    }

    /// Both sides' strength over the battle as two lines on one scale.
    void StrengthChart(Rectangle c)
    {
        if (strength.Count < 2) { Text("TOO SHORT TO CHART.", c.X, c.Y, Dim, 1); return; }
        float max = MathF.Max(1, strength.Max(s => MathF.Max(s.S0, s.S1)));
        var area = new Rectangle(c.X, c.Y + U(4), c.Width, c.Height - U(16));
        for (int k = 1; k < 4; k++) Rect(new Rectangle(area.X, area.Y + area.Height * k / 4, area.Width, U(1)), Color.White * 0.05f);
        kit.Chart(area, strength.Select(s => s.S1 / max).ToArray(), Foe, false);
        kit.Chart(area, strength.Select(s => s.S0 / max).ToArray(), SideArms(0).Ui);
        int end = (int)sampledAt;
        Text("0:00", area.X, area.Bottom + U(5), Dim * 0.8f, 1);
        TextR($"{end / 60}:{end % 60:00}", area.Right, area.Bottom + U(5), Dim * 0.8f, 1);
    }

    void Help()
    {
        int oh = Math.Min(U(560), H - U(24)), ow = Math.Min(U(840), W - U(24));
        var r = new Rectangle((W - ow) / 2, (H - oh) / 2, ow, oh);
        Overlay(r, "CONTROLS", Gold);
        // Only what is not on the screen: orders, formations, speeds and the captain's forms are on buttons and rings (each
        // shows its own shortcut key), so they are not listed here.
        string move = $"{Ctl.First(Act.Forward)}{Ctl.First(Act.Left)}{Ctl.First(Act.Back)}{Ctl.First(Act.Right)}";
        var cols = new (string Title, (string Label, string Key)[] Rows)[]
        {
            ("IN THE FIELD", new (string, string)[]
            {
                ("MOVE / RIDE", move), ("FIRST / THIRD PERSON", $"{Ctl.First(Act.CameraView)} / WHEEL"), (Controls.Labels[Act.Sprint], Ctl.Name(Act.Sprint)), (Controls.Labels[Act.Attack], Ctl.Name(Act.Attack)),
                (Controls.Labels[Act.Block], Ctl.Name(Act.Block)), ("SWING / BLOCK DIRECTION", "MOVE MOUSE"), ("FEINT", "BLOCK IN WINDUP"), ("RIPOSTE", "SWING JUST AFTER A PARRY"),
                (Controls.Labels[Act.Bash], Ctl.Name(Act.Bash)), (Controls.Labels[Act.AuraBlade], Ctl.Name(Act.AuraBlade)),
                (Controls.Labels[Act.Interact], Ctl.Name(Act.Interact)), (Controls.Labels[Act.Rally], Ctl.Name(Act.Rally)),
                ("ORDER RING (HOLD)", Ctl.Name(Act.OrderWheel)),
                ("CAPTAIN'S RING: FORMS, HORSE (HOLD)", Ctl.Name(Act.CaptainWheel)), ("COUCH / RAISE LANCE (AUTO GALLOP)", Ctl.Name(Act.Couch)),
                ("SWAP WEAPON", Ctl.Name(Act.SwapWeapon)),
                ("SELECT SINGLE DIVISION", "1-9"), ("ALL LISTEN", "0"),
                ("HOLD THE GROUND YOU LOOK AT", $"HOLD {Ctl.Name(Act.HoldPosition)}"),
            }),
            ("COMMAND VIEW", new (string, string)[]
            {
                ("SELECT SQUAD / BOX", "LMB / DRAG"), ("ADD TO SELECTION", Ctl.Name(Act.AddToSelection)), ("MOVE (KEEP WIDTH)", "RMB"),
                ("DRAW FORMATION LINE", "RMB DRAG"), ("ATTACK ENEMY SQUAD", "RMB ON ENEMY"), ("RECKLESS CHARGE", $"{Ctl.Name(Act.AddToSelection)} + CHARGE"),
                ("QUEUE A MOVE AFTER THE LAST", $"{Ctl.Name(Act.AddToSelection)} + RMB"),
                ("PICK AN OFFICER / HIS STANCE", "CLICK HIS CARD / 1-3"), ("PUT COMPANIES ON A POST", "DRAG CARD TO POST"), ("ORDER HIS COMPANIES", "RMB / BACK"),
                ("PAN", $"{move} / SCREEN EDGES"), ("ROTATE", "MMB DRAG / TURN BUTTONS"), ("ZOOM", "WHEEL"), ("JUMP CAMERA", "CLICK MINIMAP"),
                ("LOOK AT THE CAPTAIN / BE HIM", "CLICK HIS PICTURE / TWICE"), ("FOCUS SQUAD", "DOUBLE-CLICK CARD"), ("JUMP TO AN ALERT", "CLICK IT"), ("WHAT THE GROUND DOES", "HOVER IT"),
            }),
            ("EVERYWHERE", new (string, string)[]
            {
                (Controls.Labels[Act.CommandView], Ctl.Name(Act.CommandView)), (Controls.Labels[Act.Pause], Ctl.Name(Act.Pause)),
                (Controls.Labels[Act.Menu], Ctl.Name(Act.Menu)), (Controls.Labels[Act.Help], Ctl.Name(Act.Help)),
                ("SELECT SINGLE DIVISION", "1-9 (0 ALL)"), ("REORDER / REBIND / MERGE", "DEPLOYMENT ROSTER"),
                ("ORDERS, FORMATIONS, FIRE, STAKES, CAST", "ORDER BUTTONS"), ("BATTLE SPEED", "SPEED BARS"), ("ALL COMPANIES", "CLICK THE DECK'S TITLE"),
                ("THE GROUND MAP", "MAP BUTTON"), ("YOUR FORMS AND THE RELIC", "CAPTAIN'S RING"),
                ("EACH BUTTON AND RING SLOT", "SHOWS ITS KEY"),
            }),
        };
        int cw = (r.Width - U(40)) / 3, room = cw - U(16), avail = r.Height - U(56) - U(24) - U(32);
        // One row per action, its key at the right; a pair too long for one row puts the key on a second line.
        bool Long((string Label, string Key) row) => TW(row.Label, 1) + U(10) + TW(row.Key, 1) > room;
        // Rows close up so the longest column always fits above the footer line.
        int step = cols.Min(c => Math.Clamp((avail - U(9) * c.Rows.Count(Long)) / Math.Max(1, c.Rows.Length), U(11), U(18)));
        for (int i = 0; i < cols.Length; i++)
        {
            int x = r.X + U(20) + i * cw, y = r.Y + U(56);
            Text(cols[i].Title, x, y, Gold);
            y += U(24);
            for (int k = 0; k < cols[i].Rows.Length; k++)
            {
                var row = cols[i].Rows[k];
                int h = step + (Long(row) ? U(9) : 0);
                if (k % 2 == 0) Rect(new Rectangle(x - U(4), y - (step - U(7)) / 2, room + U(8), h), Color.White * 0.035f);
                Text(row.Label, x, y, Style.Text * 0.8f, 1);
                TextR(row.Key, x + room, y + (Long(row) ? U(9) : 0), Gold, 1);
                y += h;
            }
        }
        TextC($"REBIND IN {Controls.FileName.ToUpperInvariant()}  (RUN WITH --WRITE-CONTROLS FOR A TEMPLATE)    {Ctl.Name(Act.Help)} / {Ctl.Name(Act.Menu)} CLOSE",
            W / 2f, r.Bottom - U(20), Dim, 1);
    }
}

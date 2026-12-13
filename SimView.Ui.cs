using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace Ironfield;

/// SimView: dark-slate tactical HUD, interactive scenario controls, AI Inspector, legend, and live event log.
public sealed partial class SimView
{
    static readonly Color PanelBg = new(16, 20, 27, 236);
    static readonly Color CardBg = new(24, 30, 40, 236);
    static readonly Color PanelBorder = new(56, 68, 86);
    static readonly Color TextBright = new(235, 240, 248);
    static readonly Color TextMuted = new(146, 160, 180);
    static readonly Color Gold = new(246, 202, 88);

    void DrawUi()
    {
        int w = GraphicsDevice.Viewport.Width;
        int h = GraphicsDevice.Viewport.Height;

        DrawTopBar(w);
        if (showInspector) DrawInspector(w, h);
        DrawEventLog(h);
        DrawBottomBar(w, h);
        DrawTooltip(w, h);
    }

    void DrawTopBar(int w)
    {
        DrawBox(new Rectangle(0, 0, w, TopBarH), PanelBg, PanelBorder);
        int x = 10;
        int y = 9;

        // Preset + Seed + Layout pills
        x += Pill(x, y, $"PRESET: {config.Preset}", Gold, () => { config.CyclePreset(1); RebuildBattle(); }, "Cycle preset [P]") + 6;
        x += Pill(x, y, $"SEED {config.Seed}", TextBright, () => { config.Seed = (config.Seed % 9999) + 1; RebuildBattle(); }, "Next seed [N]") + 6;
        x += Pill(x, y, $"LAY: {battle.Terrain.Layout.ToString().ToUpperInvariant()}", TextMuted, () => { config.CycleLayout(1); RebuildBattle(); }, "Cycle terrain layout [L]") + 6;
        x += Pill(x, y, "RESTART", new Color(142, 230, 164), RebuildBattle, "Restart battle [R]") + 10;

        // Playback pills
        string playLbl = paused ? "PAUSED" : $"{SpeedSteps[speedIdx]:0.##}X";
        Color playCol = paused ? new Color(255, 168, 82) : new Color(118, 224, 152);
        x += Pill(x, y, playLbl, playCol, () => paused = !paused, "Pause / Resume [Space]") + 4;
        x += Pill(x, y, "-", TextBright, () => speedIdx = Math.Max(0, speedIdx - 1), "Slower [[]") + 3;
        x += Pill(x, y, "+", TextBright, () => speedIdx = Math.Min(SpeedSteps.Length - 1, speedIdx + 1), "Faster []]") + 3;
        x += Pill(x, y, "STEP", TextMuted, () => { paused = true; if (battle.Winner < 0) battle.Update(FixedDt); }, "Step 1 tick [.]") + 10;

        // Right side: Battle clock + Army tug-of-war bar
        int a0 = CountAlive(0), a1 = CountAlive(1);
        int s0 = CountStart(0), s1 = CountStart(1);
        string status = battle.Winner == 0 ? "BLUE WINS" : battle.Winner == 1 ? "RED WINS" : $"{battle.Time:0.0}S";
        Color stCol = battle.Winner == 0 ? Team0Base : battle.Winner == 1 ? Team1Base : TextBright;

        int barW = Math.Clamp(w - x - 170, 100, 260);
        int barX = w - barW - 14;
        if (barX > x + 90)
        {
            string clockStr = $"{status}  {a0}v{a1}";
            int cw = (int)PixelFont.WidthPixel(clockStr, 1.5f);
            font.DrawPixel(sb, clockStr, new Vector2(barX - cw - 12, 14), stCol, 1.5f, false);

            // Strength tug-of-war bar
            int tot = Math.Max(1, a0 + a1);
            int w0 = (int)(barW * (a0 / (float)tot));
            var barR = new Rectangle(barX, 10, barW, 12);
            sb.Draw(px, barR, new Color(34, 40, 50));
            sb.Draw(px, new Rectangle(barX, 10, w0, 12), Team0Base);
            sb.Draw(px, new Rectangle(barX + w0, 10, barW - w0, 12), Team1Base);
            DrawBox(barR, Color.Transparent, PanelBorder);

            string sub = $"BLUE {a0}/{s0} ({battle.HostOf(0)})  VS  RED {a1}/{s1} ({battle.HostOf(1)})";
            font.DrawPixel(sb, Trim(sub, barW + 24, 1f), new Vector2(barX, 26), TextMuted, 1f, true);
        }
    }

    void DrawBottomBar(int w, int h)
    {
        int y0 = h - BottomBarH;
        DrawBox(new Rectangle(0, y0, w, BottomBarH), PanelBg, PanelBorder);
        int x = 10, y = y0 + 5;

        // Color modes
        x += TogglePill(x, y, "C:TEAM", colorMode == SimColorMode.TeamState, Team0Base, () => colorMode = SimColorMode.TeamState, "Team + combat state [C]") + 4;
        x += TogglePill(x, y, "BEHAV", colorMode == SimColorMode.Behavior, new Color(242, 112, 232), () => colorMode = SimColorMode.Behavior, "AI Behavior state [C]") + 4;
        x += TogglePill(x, y, "MORALE", colorMode == SimColorMode.Morale, new Color(110, 224, 130), () => colorMode = SimColorMode.Morale, "Morale heatmap [C]") + 4;
        x += TogglePill(x, y, "STAM", colorMode == SimColorMode.Stamina, new Color(84, 228, 245), () => colorMode = SimColorMode.Stamina, "Stamina map [C]") + 12;

        // Tactical overlays
        x += TogglePill(x, y, "1:ORD", ovOrders, Gold, () => ovOrders = !ovOrders, "Squad anchors & target arrows [1]") + 4;
        x += TogglePill(x, y, "2:LBL", ovLabels, Gold, () => ovLabels = !ovLabels, "Squad labels & morale [2]") + 4;
        x += TogglePill(x, y, "3:SLOT", ovSlots, Gold, () => ovSlots = !ovSlots, "Formation slot tether lines [3]") + 4;
        x += TogglePill(x, y, "4:DUEL", ovDuels, Gold, () => ovDuels = !ovDuels, "Unit duels, shots & rings [4]") + 4;
        x += TogglePill(x, y, "5:PROJ", ovArrows, Gold, () => ovArrows = !ovArrows, "Arrows & siege shots [5]") + 4;
        x += TogglePill(x, y, "6:PATH", ovPaths, Gold, () => ovPaths = !ovPaths, "Cavalry rally & pathing [6]") + 4;
        x += TogglePill(x, y, "7:DEAD", ovDead, Gold, () => ovDead = !ovDead, "Casualty markers [7]") + 10;

        // Fit & Inspector toggle on the right
        int rx = w - 10;
        rx -= PillRight(rx, y, showInspector ? "HIDE INFO" : "SHOW INFO", TextMuted, () => showInspector = !showInspector, "Toggle inspector [Tab]") + 6;
        PillRight(rx, y, "FIT", TextBright, () => { followSelected = false; FitCamera(); }, "Fit battlefield [F]");
    }

    void DrawInspector(int w, int h)
    {
        int x0 = w - InspectorW;
        int y0 = TopBarH;
        int ih = h - TopBarH - BottomBarH;
        DrawBox(new Rectangle(x0, y0, InspectorW, ih), PanelBg, PanelBorder);

        int pad = 10;
        int cw = InspectorW - pad * 2;
        int y = y0 + 8;

        // 1. Army & AI Doctrine Comparison Card
        y = DrawArmiesCard(x0 + pad, y, cw) + 8;

        // 2. Active Color Legend Card
        y = DrawLegendCard(x0 + pad, y, cw) + 8;

        // 3. Selected Squad or Selected Unit Inspector
        int rem = (y0 + ih - 8) - y;
        if (rem >= 90) DrawSelectionCard(x0 + pad, y, cw, rem);
    }

    int DrawArmiesCard(int x, int y, int w)
    {
        int h = 128;
        DrawBox(new Rectangle(x, y, w, h), CardBg, PanelBorder);
        font.DrawPixel(sb, "ARMIES / AI DOCTRINE", new Vector2(x + 8, y + 6), Gold, 1.25f, true);

        int half = (w - 18) / 2;
        DrawSideCol(x + 8, y + 24, half, 0, activeQuick.Player.Faction, Team0Base);
        DrawSideCol(x + 10 + half, y + 24, half, 1, activeQuick.Enemy.Faction, Team1Base);

        // Ploy / Terrain footer
        string ploy = battle.Ploy == EnemyPlan.None ? "PLOY: HOST DEFAULT" : $"RED PLOY: {battle.Ploy.ToString().ToUpperInvariant()}";
        font.DrawPixel(sb, Trim(ploy, w - 16, 1f), new Vector2(x + 8, y + h - 16), new Color(255, 206, 118), 1f, true);
        return y + h;
    }

    void DrawSideCol(int x, int y, int w, int team, int faction, Color col)
    {
        string fname = Trim(QuickBattleConfig.FactionName(faction), w - 6, 1f);
        int btnW = Math.Min(w, (int)PixelFont.WidthPixel(fname, 1f) + 10);
        var r = new Rectangle(x, y, btnW, 16);
        DrawBox(r, new Color(30, 38, 52), col);
        font.DrawPixel(sb, fname, new Vector2(x + 5, y + 4), col, 1f, true);
        buttons.Add((r, () => { config.CycleFaction(team, faction, 1); RebuildBattle(); }, $"Cycle {(team == 0 ? "Blue" : "Red")} faction [F{team + 1}]"));

        var st = ComputeTeamStats(team);
        int ly = y + 20;
        font.DrawPixel(sb, $"HOST: {battle.HostOf(team).ToString().ToUpperInvariant()}", new Vector2(x, ly), TextBright, 1f, true); ly += 12;
        font.DrawPixel(sb, $"LIVE:{st.Alive} RT:{st.Routing} DD:{st.Dead}", new Vector2(x, ly), TextMuted, 1f, true); ly += 12;
        font.DrawPixel(sb, $"MELEE:{st.ContactSq}/{st.LiveSq} BRK:{st.BrokenSq}", new Vector2(x, ly), TextMuted, 1f, true); ly += 12;
        font.DrawPixel(sb, $"MOR:{st.AvgMorale:0} STRAY:{st.StrayPct:0}%", new Vector2(x, ly), HeatColor(st.AvgMorale / 100f), 1f, true);
    }

    int DrawLegendCard(int x, int y, int w)
    {
        var items = colorMode switch
        {
            SimColorMode.TeamState => new[]
            {
                (Team0Base, "BLUE INF"), (Team1Base, "RED INF"),
                (new Color(76, 214, 232), "BOW/SKIRM"), (new Color(255, 245, 165), "SWINGING"),
                (new Color(255, 140, 42), "LUNGING"), (new Color(242, 244, 248), "ROUTING"),
            },
            SimColorMode.Behavior => new[]
            {
                (new Color(96, 214, 124), "HOLD/ADV"), (new Color(84, 164, 255), "SHLD/SQR"),
                (new Color(255, 188, 54), "CHARGE"), (new Color(246, 78, 78), "MELEE"),
                (new Color(242, 92, 232), "FLANK"), (new Color(72, 228, 242), "SHOOT/KITE"),
                (new Color(198, 114, 255), "WITHDRAW"), (new Color(255, 122, 46), "BROKE/LNG"),
            },
            SimColorMode.Morale => new[]
            {
                (new Color(86, 224, 126), "HIGH >70"), (new Color(248, 178, 52), "SHAKEN"),
                (new Color(235, 58, 58), "BREAKING"), (new Color(242, 244, 248), "ROUTING"),
            },
            _ => new[]
            {
                (new Color(78, 232, 246), "FRESH"), (new Color(62, 148, 182), "TIRED"),
                (new Color(45, 76, 126), "WINDED"), (new Color(242, 244, 248), "ROUTING"),
            },
        };

        int rows = (items.Length + 1) / 2;
        int h = 24 + rows * 14 + 18;
        DrawBox(new Rectangle(x, y, w, h), CardBg, PanelBorder);
        font.DrawPixel(sb, $"LEGEND: {colorMode.ToString().ToUpperInvariant()}", new Vector2(x + 8, y + 6), Gold, 1.25f, true);

        int colW = (w - 16) / 2;
        for (int i = 0; i < items.Length; i++)
        {
            int ix = x + 8 + (i % 2) * colW;
            int iy = y + 24 + (i / 2) * 14;
            sb.Draw(discTex, new Vector2(ix + 4, iy + 4), null, items[i].Item1, 0, new Vector2(16, 16), 0.25f, SpriteEffects.None, 0);
            font.DrawPixel(sb, items[i].Item2, new Vector2(ix + 13, iy), TextBright, 1f, true);
        }
        font.DrawPixel(sb, "DOT=INF  DIAM=BOW  OVAL=CAV  GOLD=LDR", new Vector2(x + 8, y + h - 14), TextMuted, 1f, true);
        return y + h;
    }

    void DrawSelectionCard(int x, int y, int w, int h)
    {
        DrawBox(new Rectangle(x, y, w, h), CardBg, PanelBorder);
        int ly = y + 7;

        var sq = selectedSquad ?? hoveredSquad;
        var u = selectedUnit ?? hoveredUnit;
        if (sq == null)
        {
            font.DrawPixel(sb, "CLICK ANY DOT OR SQUAD", new Vector2(x + 8, ly), Gold, 1.25f, true); ly += 18;
            font.DrawPixel(sb, "PAN: WASD / RMB DRAG", new Vector2(x + 8, ly), TextMuted, 1f, true); ly += 13;
            font.DrawPixel(sb, "ZOOM: SCROLL / + -   FIT: F", new Vector2(x + 8, ly), TextMuted, 1f, true); ly += 13;
            font.DrawPixel(sb, "SPEED: [ ]  PAUSE: SPACE  STEP: .", new Vector2(x + 8, ly), TextMuted, 1f, true); ly += 13;
            font.DrawPixel(sb, "PRESET: P  SEED: N  LAYOUT: L", new Vector2(x + 8, ly), TextMuted, 1f, true); ly += 13;
            font.DrawPixel(sb, "FACTIONS: F1 (BLUE) / F2 (RED)", new Vector2(x + 8, ly), TextMuted, 1f, true); ly += 13;
            font.DrawPixel(sb, "COLORS: C   OVERLAYS: 1 - 7", new Vector2(x + 8, ly), TextMuted, 1f, true);
            return;
        }

        Color tc = sq.Team == 0 ? Team0Base : Team1Base;
        string header = $"SQ {sq.Id} {sq.Name.ToUpperInvariant()}";
        font.DrawPixel(sb, Trim(header, w - 58, 1.25f), new Vector2(x + 8, ly), tc, 1.25f, true);
        if (sq == selectedSquad)
            PillRight(x + w - 6, ly - 2, followSelected ? "LOCKED" : "FOLLOW", followSelected ? Gold : TextMuted, () => followSelected = !followSelected, "Follow squad [G]");
        ly += 18;

        font.DrawPixel(sb, $"MEN: {sq.Alive}/{sq.StartCount}  KILLS: {sq.Kills}  FLNK: {sq.FlankHits}", new Vector2(x + 8, ly), TextBright, 1f, true); ly += 13;
        font.DrawPixel(sb, $"ORD: {sq.Order.ToString().ToUpperInvariant()}  FORM: {sq.Formation.ToString().ToUpperInvariant()}", new Vector2(x + 8, ly), TextBright, 1f, true); ly += 13;
        font.DrawPixel(sb, $"PLAN: {sq.Plan.ToString().ToUpperInvariant()}  DRILL: {sq.Grade.ToString().ToUpperInvariant()} ({sq.Formed * 100:0}%)", new Vector2(x + 8, ly), Gold, 1f, true); ly += 13;

        if (sq.Division is Division d)
        {
            string div = $"DIV: {d.Post.ToString().ToUpperInvariant()}:{d.Stance.ToString().ToUpperInvariant()} ({d.Temper}, SK{d.Skill} P{d.Phase})";
            font.DrawPixel(sb, Trim(div, w - 16, 1f), new Vector2(x + 8, ly), new Color(172, 224, 255), 1f, true); ly += 13;
        }

        var tgt = sq.Target ?? sq.Foe;
        string tgtStr = tgt != null ? $"FOE: SQ {tgt.Id} {tgt.Name.ToUpperInvariant()} ({tgt.Alive})" : "FOE: NONE";
        font.DrawPixel(sb, Trim(tgtStr, w - 16, 1f), new Vector2(x + 8, ly), TextMuted, 1f, true); ly += 13;

        // Flags line
        var flags = new List<string>();
        if (sq.InContact) flags.Add("CONTACT");
        if (sq.Broken) flags.Add("BROKEN");
        if (sq.BrokeRanks) flags.Add("BROKE_RANKS");
        if (sq.Reckless) flags.Add("RECKLESS");
        if (sq.Rallying) flags.Add("RALLY");
        if (sq.Skirmish) flags.Add("SKIRMISH");
        if (sq.Bend > 0.1f) flags.Add($"WRAP:{sq.Bend * 90:0}D");
        string flagStr = flags.Count > 0 ? string.Join(" ", flags) : "IN ORDER";
        font.DrawPixel(sb, Trim(flagStr, w - 16, 1f), new Vector2(x + 8, ly), flags.Count > 0 ? new Color(255, 168, 92) : new Color(118, 224, 152), 1f, true); ly += 16;

        // Unit deep breakdown when a unit is selected/hovered
        if (u != null && ly + 64 < y + h)
        {
            sb.Draw(px, new Rectangle(x + 8, ly, w - 16, 1), PanelBorder); ly += 6;
            font.DrawPixel(sb, Trim($"UNIT: {u.Type.Name.ToUpperInvariant()} (T{u.Type.Tier})", w - 16, 1.15f), new Vector2(x + 8, ly), Gold, 1.15f, true); ly += 15;
            font.DrawPixel(sb, $"HP:{u.Hp:0}/{u.Type.MaxHp:0}  MOR:{u.Morale:0}  STAM:{u.Stamina:0}", new Vector2(x + 8, ly), TextBright, 1f, true); ly += 13;
            string act = u.Action == UnitAction.None ? "IDLE" : $"{u.Action.ToString().ToUpperInvariant()} ({u.Swing})";
            string cav = u.Mounted ? $" CAV:{u.Cav.ToString().ToUpperInvariant()}" : "";
            font.DrawPixel(sb, Trim($"ACT: {act}{cav}", w - 16, 1f), new Vector2(x + 8, ly), TextBright, 1f, true); ly += 13;
            font.DrawPixel(sb, $"URGE:{u.Urge * 100:0}%  GRD:{u.GuardDir}  SLOPE:{u.Slope:0.00}", new Vector2(x + 8, ly), TextMuted, 1f, true); ly += 13;
            if (ly + 12 < y + h)
            {
                string duel = u.Duel != null ? $"DUEL: {u.Duel.Type.Name.ToUpperInvariant()}" : u.Ring != null ? $"RING T{u.RingTier}" : u.Lunging ? "LUNGING!" : u.Hesitant ? "HESITANT" : "RANK " + u.Rank;
                font.DrawPixel(sb, Trim(duel, w - 16, 1f), new Vector2(x + 8, ly), new Color(255, 220, 120), 1f, true);
            }
        }
    }

    void DrawEventLog(int h)
    {
        if (battle.Events.Count == 0) return;
        const int maxLines = 6;
        int start = Math.Max(0, battle.Events.Count - maxLines);
        int count = battle.Events.Count - start;
        int boxW = 360;
        int boxH = count * 13 + 10;
        int x = 10;
        int y = h - BottomBarH - boxH - 8;

        DrawBox(new Rectangle(x, y, boxW, boxH), new Color(14, 18, 24, 198), new Color(46, 56, 72));
        for (int i = 0; i < count; i++)
        {
            var ev = battle.Events[start + i];
            float age = battle.Time - ev.At;
            Color c = age < 3.5f ? Gold : TextMuted;
            string line = $"{ev.At,5:0.0}S  {ev.Text.ToUpperInvariant()}";
            font.DrawPixel(sb, Trim(line, boxW - 12, 1f), new Vector2(x + 6, y + 5 + i * 13), c, 1f, true);
        }
    }

    void DrawTooltip(int w, int h)
    {
        if (string.IsNullOrEmpty(hoverTip)) return;
        var mp = Mouse.GetState().Position;
        int tw = (int)PixelFont.WidthPixel(hoverTip, 1f) + 12;
        int bx = Math.Clamp(mp.X + 12, 8, w - tw - 8);
        int by = Math.Clamp(mp.Y - 24, TopBarH + 4, h - BottomBarH - 22);
        DrawBox(new Rectangle(bx, by, tw, 18), new Color(12, 16, 22, 242), Gold);
        font.DrawPixel(sb, hoverTip, new Vector2(bx + 6, by + 5), TextBright, 1f, true);
    }

    int Pill(int x, int y, string label, Color col, Action onClick, string tip)
    {
        int w = (int)PixelFont.WidthPixel(label, 1f) + 12;
        var r = new Rectangle(x, y, w, 24);
        DrawBox(r, CardBg, PanelBorder);
        font.DrawPixel(sb, label, new Vector2(x + 6, y + 8), col, 1f, true);
        buttons.Add((r, onClick, tip));
        return w;
    }

    int PillRight(int rightX, int y, string label, Color col, Action onClick, string tip)
    {
        int w = (int)PixelFont.WidthPixel(label, 1f) + 12;
        return Pill(rightX - w, y, label, col, onClick, tip);
    }

    int TogglePill(int x, int y, string label, bool on, Color onCol, Action onClick, string tip)
    {
        int w = (int)PixelFont.WidthPixel(label, 1f) + 10;
        var r = new Rectangle(x, y, w, 24);
        DrawBox(r, on ? new Color(34, 44, 60) : new Color(18, 22, 28), on ? onCol : PanelBorder);
        font.DrawPixel(sb, label, new Vector2(x + 5, y + 8), on ? onCol : TextMuted, 1f, true);
        buttons.Add((r, onClick, tip));
        return w;
    }

    string Trim(string s, int maxPx, float scale)
    {
        if (PixelFont.WidthPixel(s, scale) <= maxPx) return s;
        while (s.Length > 3 && PixelFont.WidthPixel(s + "..", scale) > maxPx) s = s[..^1];
        return s + "..";
    }

    int CountAlive(int team)
    {
        int n = 0;
        foreach (var u in battle.Units) if (u.Team == team && u.Active && !u.Routing) n++;
        return n;
    }

    int CountStart(int team)
    {
        int n = 0;
        foreach (var s in battle.Squads) if (s.Team == team) n += s.StartCount;
        return n;
    }

    readonly record struct TeamStats(int Alive, int Routing, int Dead, int LiveSq, int ContactSq, int BrokenSq, float AvgMorale, float StrayPct);

    TeamStats ComputeTeamStats(int team)
    {
        int alive = 0, routing = 0, dead = 0, stray = 0;
        float moraleSum = 0;
        foreach (var u in battle.Units)
        {
            if (u.Team != team) continue;
            if (u.Dead || u.Fled) { dead++; continue; }
            if (u.Routing) { routing++; continue; }
            alive++;
            moraleSum += u.Morale;
            if (u.Squad != null && Vector2.DistanceSquared(u.Pos, u.Slot) > 9f) stray++;
        }
        int liveSq = 0, contactSq = 0, brokenSq = 0;
        foreach (var s in battle.Squads)
        {
            if (s.Team != team || s.Alive <= 0) continue;
            liveSq++;
            if (s.InContact) contactSq++;
            if (s.Broken) brokenSq++;
        }
        return new TeamStats(
            alive, routing, dead, liveSq, contactSq, brokenSq,
            alive > 0 ? moraleSum / alive : 0f,
            alive > 0 ? 100f * stray / alive : 0f);
    }
}

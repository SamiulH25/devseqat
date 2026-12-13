using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Ironfield;

/// Unified Tactical HUD shared by on-horseback Command Mode (Left Ctrl) and high-altitude Command View (Tab) (Pillar 1 P1.2):
/// left-edge vertical company roster, bottom-left selected company card with formation/stance toggles, and bottom compact order bar.
sealed partial class Hud
{
    Rectangle selectedCard, compactBar;
    readonly List<(Rectangle R, Cmd C)> cardBtns = new();
    readonly List<(Rectangle R, Squad S)> bindBadges = new();
    readonly Dictionary<Squad, float> cardExpand = new();
    float lastRosterTime = -1;
    /// Company currently awaiting a new hotkey press in deployment.
    public Squad? RebindingSquad;
    /// Grab offset inside the dragged card so the lifted card tracks the cursor naturally.
    public Point DragGrabOffset;

    /// Current screen rectangle of a roster card, or null if not shown.
    public Rectangle? CardRectOf(Squad s)
    {
        for (int i = 0; i < cards.Count; i++) if (cards[i].S == s) return cards[i].R;
        return null;
    }

    /// The key a company answers to, as its card says it. The keys, the badges and the help all read one list (`CompanyKeys`), so a
    /// loss never changes a number and no two cards show one key.
    public string BindLabelOf(Squad s) => CompanyKeys.Label(keyOf.GetValueOrDefault(s));

    /// A company's name on a card, as its label ("ARCHERS II" when you lead several of them): the same on every card, the roster
    /// and in every word you are told. A troop with no twin shows its whole name where that fits.
    string CardName(Squad s, int room)
    {
        string label = B.CompanyLabel(s).ToUpperInvariant(), full = s.Name.ToUpperInvariant();
        return label.Contains(' ') || TW(full, 1) > room ? FitLabel(label, room) : full;
    }

    /// A label cut to a width without losing its numeral: in a narrow card ARCHERS III reads ARCHE.. III, never ARCHERS.. (which
    /// is what every one of the four would say).
    string FitLabel(string label, int room)
    {
        if (TW(label, 1) <= room) return label;
        int sp = label.LastIndexOf(' ');
        if (sp < 3) return Fit(label, room);
        for (int n = sp - 1; n >= 3; n--)
        {
            string cut = label[..n] + ".." + label[sp..];
            if (TW(cut, 1) <= room) return cut;
        }
        return Fit(label, room);
    }

    /// Hit-test the clickable keybind badge on a roster row (deployment only).
    public Squad? BindBadgeAt(Point p) => Deploying ? bindBadges.FirstOrDefault(b => b.R.Contains(p)).S : null;

    /// What dropping `dragged` at screen point `p` onto the left roster would do:
    /// either merge into a same-type company (`MergeTarget`), or reorder to `InsertIndex` (deployment only).
    public (Squad? MergeTarget, int InsertIndex) RosterDropAt(Point p, Squad dragged)
    {
        if (cards.Count == 0) return (null, -1);
        if (dockCards)
        {
            if (!Rectangle.Union(cards[0].R, dock).Contains(p)) return (null, -1);
            for (int ci = 0; ci < cards.Count; ci++)
            {
                var (r, s) = cards[ci];
                if (!r.Contains(p)) continue;
                if (s == dragged) return (null, -1);
                float relX = (p.X - r.X) / (float)Math.Max(1, r.Width);
                if (dragged.PrimaryTroopId.Length > 0 && dragged.PrimaryTroopId == s.PrimaryTroopId && (!Deploying || relX is >= 0.22f and <= 0.78f)) return (s, -1);
                return Deploying ? (null, relX < 0.5f ? ci : ci + 1) : (null, -1);
            }
            return (null, Deploying ? cards.Count : -1);
        }
        var bounds = new Rectangle(cards[0].R.X - U(12), cards[0].R.Y - U(10), cards[0].R.Width + U(24), cards[^1].R.Bottom - cards[0].R.Y + U(20));
        if (!bounds.Contains(p)) return (null, -1);
        for (int ci = 0; ci < cards.Count; ci++)
        {
            var (r, s) = cards[ci];
            if (!r.Contains(p)) continue;
            if (s == dragged) return (null, -1);
            bool sameType = dragged.PrimaryTroopId.Length > 0 && dragged.PrimaryTroopId == s.PrimaryTroopId;
            if (sameType)
            {
                if (!Deploying) return (s, -1);
                float relY = (p.Y - r.Y) / (float)Math.Max(1, r.Height);
                if (relY is >= 0.22f and <= 0.78f) return (s, -1);
            }
            if (!Deploying) return (null, -1);
            int idx = p.Y < r.Center.Y ? ci : ci + 1;
            return (null, idx);
        }
        if (!Deploying) return (null, -1);
        if (p.Y < cards[0].R.Y) return (null, 0);
        if (p.Y >= cards[^1].R.Bottom) return (null, cards.Count);
        for (int ci = 0; ci < cards.Count - 1; ci++)
            if (p.Y >= cards[ci].R.Bottom && p.Y < cards[ci + 1].R.Y) return (null, ci + 1);
        return (null, -1);
    }

    string shortNameOf(Squad s) => B.CompanyLabel(s).ToUpperInvariant();

    static string RoleIconOf(Squad s)
    {
        if (Battle.CasterCompany(s)) return "star";
        if (s.Cavalry) return "horse";
        if (s.Units.Count > 0 && s.Units[0].Type.Class == UnitClass.Archer) return "arrow";
        if (s.Units.Count > 0 && Look.GripOf(s.Units[0].Type.Look.Weapon) is Grip.Pole or Grip.Lance) return "spear";
        return "sword";
    }

    static (string Word, Color Col) RosterState(Squad s, int active, int routing, int morale)
    {
        if (active == 0) return ("LOST", Dim);
        if (routing * 2 > active) return ("ROUTING", Bad);
        if (morale < Battle.RoutAt) return ("BROKEN", Bad);
        if (morale < Battle.RallyAt) return ("WAVERING", Warn);
        if (s.InContact) return ("ENGAGING", Orange);
        if (s.Order == Order.Charge) return ("CHARGING", Orange);
        if (s.Order == Order.Follow) return ("FOLLOWING", Friendly);
        if (s.Rule == StandingRule.Skirmish) return ("SKIRMISH", Gold);
        bool moving = Vector2.DistanceSquared(s.Center, s.Anchor) > 9f;
        if (moving) return ("MOVING", Style.Text);
        return s.Order == Order.Hold ? ("HOLDING", Ok) : ("IDLE", Dim);
    }

    static string MoraleWord(int morale, bool routing) => routing ? "ROUTING" : morale >= 82 ? "INSPIRED" : morale >= 60 ? "CONFIDENT" : morale >= Battle.RallyAt ? "STEADY" : morale >= Battle.RoutAt ? "WAVERING" : "BROKEN";

    static string StanceWord(Squad s) => s.Rule switch
    {
        StandingRule.NoChase => "DEFENSIVE",
        StandingRule.ChargeWhenClose => "OFFENSIVE",
        StandingRule.Skirmish => "SKIRMISH",
        StandingRule.FallBackWhenWorn => "CAUTIOUS",
        _ => s.Order == Order.Charge ? "OFFENSIVE" : s.Formation is Formation.ShieldWall or Formation.Square ? "DEFENSIVE" : "NEUTRAL",
    };

    static string FormationIconOf(Formation f) => f switch
    {
        Formation.ShieldWall => "f_wall",
        Formation.Square => "f_square",
        Formation.Wedge => "f_wedge",
        Formation.Loose => "f_loose",
        _ => "f_line",
    };

    /// The cards lie in the bottom dock (command view); else they stand down the left edge (on horseback).
    bool dockCards;
    Rectangle dock;

    /// Where a tip's top goes: under the score bar (in deployment, under its header), and under your goals, so it never covers one.
    public int TipTop => Math.Max(Deploying ? Math.Max(U(134), PlanningBottom) : Paused ? PauseBox.Bottom + U(8) : U(80), GoalsBottom > 0 ? GoalsBottom + U(6) : 0);
    /// The battle tip stays right of this: the ground map, while it is up.
    public int TipLeft => GroundView && Command ? groundRight + U(8) : 0;
    int groundRight;

    /// The command view's cards: rows along the bottom between the captain's plate and the order deck.
    void LayoutRosterDock(int left, int right, int bottom)
    {
        bindBadges.Clear();
        dockCards = true;
        var mine = Mine;
        int ch = U(58), gap = U(4), room = Math.Max(U(120), right - left);
        int per = Math.Max(1, (room + gap) / (U(76) + gap));
        if (mine.Count <= per) per = Math.Max(1, mine.Count);
        int rows = Math.Min(3, (mine.Count + per - 1) / per);
        int cw = Math.Min(U(132), (room - gap * (per - 1)) / per);
        int x0 = left + (room - per * (cw + gap) + gap) / 2, y0 = bottom - rows * (ch + gap) + gap;
        int shown = Math.Min(mine.Count, rows * per);
        for (int i = 0; i < shown; i++)
        {
            var r = new Rectangle(x0 + i % per * (cw + gap), y0 + i / per * (ch + gap), cw, ch);
            cards.Add((r, mine[i]));
            bindBadges.Add((new Rectangle(r.X + U(5), r.Y + U(7), U(18), U(15)), mine[i]));
        }
        dock = shown == 0 ? Rectangle.Empty : new Rectangle(x0, y0, per * (cw + gap) - gap, bottom - y0);
        hiddenCards = mine.Count - shown;
    }

    void LayoutRosterLeft(int maxBottom)
    {
        bindBadges.Clear();
        dockCards = false;
        var mine = Mine;
        float now = Ironfield.Ui.Now;
        float dt = lastRosterTime < 0 ? 1f / 60f : Math.Clamp(now - lastRosterTime, 0.001f, 0.05f);
        lastRosterTime = now;
        float lerpK = 1f - MathF.Exp(-15f * dt);

        int baseW = U(236), extraW = U(14), baseH = U(32), extraH = U(22), gap = U(4);
        int x = U(10), y = U(12);

        // Determine which card is hovered using previous frame's smooth expansion heights (stable, no flicker).
        Squad? hovered = null;
        if (Dragging == null && Mouse.X >= x - U(4) && Mouse.X <= x + baseW + extraW + U(6))
        {
            int py = y;
            for (int i = 0; i < mine.Count; i++)
            {
                float ex = cardExpand.GetValueOrDefault(mine[i]);
                int ch = baseH + (int)MathF.Round(extraH * ex);
                if (py + ch > maxBottom) break;
                if (Mouse.Y >= py && Mouse.Y < py + ch + gap) { hovered = mine[i]; break; }
                py += ch + gap;
            }
        }

        // Smoothly ease each card's expansion (0 = compact, 1 = expanded on hover in Command View / Deployment).
        bool allowExpand = Command || Deploying;
        int curY = y;
        int shown = 0;
        for (int i = 0; i < mine.Count; i++)
        {
            var s = mine[i];
            float target = allowExpand && Dragging == null && s == hovered ? 1f : 0f;
            float ex = cardExpand.GetValueOrDefault(s);
            ex = MathF.Abs(ex - target) < 0.004f ? target : MathHelper.Lerp(ex, target, lerpK);
            cardExpand[s] = ex;

            int ch = baseH + (int)MathF.Round(extraH * ex);
            int cw = baseW + (int)MathF.Round(extraW * ex);
            if (shown > 0 && curY + ch > maxBottom) break;
            var r = new Rectangle(x, curY, cw, ch);
            cards.Add((r, s));
            bool showGrip = Deploying || ex > 0.15f;
            bindBadges.Add((new Rectangle(r.X + U(showGrip ? 18 : 8), r.Y + U(6), U(20), U(16)), s));
            curY += ch + gap;
            shown++;
        }
        hiddenCards = mine.Count - shown;
    }

    void LayoutSelectedCard(int x, int bottomY)
    {
        cardBtns.Clear();
        selectedCard = Rectangle.Empty;
        if (Selected.Count == 0 && !FieldCommand) return;
        int cw = U(262), ch = U(82);
        selectedCard = new Rectangle(x, bottomY - ch, cw, ch);

        var who = Listening();
        if (who.Count == 0) return;
        // Formation toggle buttons inside the selected card's lower strip.
        int bx = selectedCard.X + U(62), by = selectedCard.Bottom - U(25), bw = U(30), bh = U(19), bg = U(3);
        for (int i = 0; i < ShapeRow.Length; i++)
        {
            var c = ShapeRow[i];
            var shape = ShapeOf(c)!.Value;
            bool ok = who.Any(s => s.Units.Count > 0 && Array.IndexOf(s.Shapes(s.Units[0].Type.HasShield), shape) >= 0);
            if (!ok) continue;
            var r = new Rectangle(bx, by, bw, bh);
            cardBtns.Add((r, c));
            buttons.Add((r, c));
            bx += bw + bg;
        }
        // Quick stance / standing-rule cycle button on the right of the formation row.
        if (!Deploying && bx + U(30) <= selectedCard.Right - U(6))
        {
            var sr = new Rectangle(selectedCard.Right - U(36), by, U(30), bh);
            cardBtns.Add((sr, Cmd.Rule));
            buttons.Add((sr, Cmd.Rule));
        }
    }

    static readonly Cmd[] CompactOrders = { Cmd.Charge, Cmd.Engage, Cmd.AttackMove, Cmd.Advance, Cmd.Hold, Cmd.Follow, Cmd.FallBack };

    void LayoutFieldCommand()
    {
        LayoutRosterLeft(H - U(104));
        LayoutSelectedCard(U(10), H - U(10));

        // Bottom-center / right compact order bar (+ Fire at Will if any listening company shoots). Each button is as wide as its
        // label as drawn plus padding (never under 52 units), so long words get the room and short ones keep the usual size; only
        // when the bar would not fit beside the selected card does the padding close up.
        var who = Listening();
        var list = new List<Cmd>(CompactOrders);
        if (who.Any(Shoots)) list.Add(Cmd.FireAtWill);
        int bh = U(44), gap = U(4);
        int minX = selectedCard.IsEmpty ? U(10) : selectedCard.Right + U(12);
        int[] Widths(int least, int pad) => list.Select(c => Math.Max(least, TW(Info[c].Short, 1) + pad)).ToArray();
        var widths = Widths(U(52), U(10));
        if (widths.Sum() + (list.Count - 1) * gap > W - U(12) - minX) { gap = U(2); widths = Widths(U(36), U(4)); }
        int totalW = widths.Sum() + (list.Count - 1) * gap;
        int x0 = Math.Max(minX, (W - totalW) / 2);
        if (x0 + totalW > W - U(12)) x0 = W - U(12) - totalW;
        int y0 = H - bh - U(12);
        compactBar = new Rectangle(x0 - U(6), y0 - U(6), totalW + U(12), bh + U(12));
        for (int i = 0, x = x0; i < list.Count; x += widths[i] + gap, i++)
            buttons.Add((new Rectangle(x, y0, widths[i], bh), list[i]));
    }

    /// One card of the dock: its key, arm and head count, its name, what it is doing, strength and morale.
    void DockCard(int ci, Rectangle r, Squad s, int active, int morale, bool sel, bool lifted, (string Word, Color Col) state)
    {
        var coHd = CompanyArms(s);
        var nb = bindBadges[ci].R;
        Rect(nb, sel ? new Color(132, 98, 34) : new Color(22, 24, 30));
        Frame(nb, sel || RebindingSquad == s ? Gold : Kit.GiltDark * 0.7f, U(1));
        TextC(Fit(RebindingSquad == s ? "?" : BindLabelOf(s), nb.Width - U(2)), nb.Center.X, nb.Y + U(3), sel ? Color.White : Kit.Parchment, 1);
        kit.Icon(RoleIconOf(s), nb.Right + U(5), r.Y + U(8), active == 0 ? Dim : coHd.Ui, 2);
        TextR(Deploying ? $"{active}/{Battle.MaxDivisionSize(s)}" : $"{active}", r.Right - U(7), r.Y + U(10), active == 0 ? Dim : Color.White, 1);
        Text(CardName(s, r.Width - U(12)), r.X + U(6), r.Y + U(26), sel ? Kit.Parchment : Style.Text, 1);
        Text(Fit(state.Word, r.Width - U(12)), r.X + U(6), r.Y + U(39), state.Col, 1);
        int gw = (r.Width - U(16)) / 2, by = r.Bottom - U(6);
        float men = Math.Clamp(active / (float)Math.Max(1, Deploying ? Battle.MaxDivisionSize(s) : s.StartCount), 0f, 1f);
        Rect(new Rectangle(r.X + U(6), by, gw, U(3)), Color.Black * 0.72f);
        Rect(new Rectangle(r.X + U(6), by, (int)(gw * men), U(3)), coHd.Ui);
        Rect(new Rectangle(r.X + U(10) + gw, by, gw, U(3)), Color.Black * 0.72f);
        Rect(new Rectangle(r.X + U(10) + gw, by, (int)(gw * (morale / 100f)), U(3)), MoraleColor(morale));
        if (lifted) Rect(r, Color.Black * 0.55f);
    }

    void DrawRosterLeft()
    {
        if (cards.Count == 0) return;
        var chrome = UiChrome.For(sb.GraphicsDevice);
        int b = Math.Max(4, U(6));
        var drop = Dragging != null ? RosterDropAt(Mouse, Dragging) : (MergeTarget: (Squad?)null, InsertIndex: -1);
        for (int ci = 0; ci < cards.Count; ci++)
        {
            var (r, s) = cards[ci];
            int active = 0, routing = 0;
            float moraleSum = 0;
            foreach (var u in s.Units) if (u.Active) { active++; if (u.Routing) routing++; moraleSum += u.Morale; }
            int morale = active == 0 ? 0 : (int)(moraleSum / active);
            var (state, sc) = RosterState(s, active, routing, morale);
            if (active > 0 && routing < active && B.DoctrineOn(s)) (state, sc) = (Battle.DoctrineText(s.Units[0].Type.Doctrine).Tag, Gold); // its doctrine at work
            bool sel = Selected.Contains(s);
            bool hover = r.Contains(Mouse);
            bool isDragged = Dragging == s;
            bool isMergeTarget = drop.MergeTarget == s && Dragging != null;
            int mergeGain = isMergeTarget ? B.MergeGain(Dragging!, s, Deploying) : 0;

            // Forged-iron row plate with aged-brass accent when selected or hovered.
            var fillTint = isMergeTarget
                ? (mergeGain > 0 ? new Color(155, 235, 180) * 0.96f : new Color(245, 195, 130) * 0.92f)
                : sel ? new Color(255, 240, 200) * 0.96f
                : Color.White * (isDragged ? 0.45f : hover ? 0.95f : 0.88f);
            var frameTint = isMergeTarget ? (mergeGain > 0 ? Ok : Warn) : sel ? Gold : hover ? Kit.Gilt * 0.85f : Kit.GiltDark * 0.7f;
            chrome.Draw9(sb, r, UiChrome.PlateFill, 10, b, fillTint);
            chrome.Draw9(sb, r, UiChrome.PlateFrame, 10, b, frameTint);
            if (sel) Rect(new Rectangle(r.X + U(2), r.Y + U(4), U(3), r.Height - U(8)), Gold);
            if (active == 0) Rect(r, Color.Black * 0.45f);
            if (OrderFlash(s) is float fl and > 0) { Rect(r, Gold * (0.28f * fl)); Frame(r, Gold, U(1)); }

            float ex = cardExpand.GetValueOrDefault(s);

            // Recessed placeholder look while this card is lifted and being dragged.
            if (isDragged && !dockCards)
            {
                Rect(r, Color.Black * 0.45f);
                Frame(r, Gold * 0.45f, U(1));
                TextC($"MOVING {shortNameOf(s)}...", r.Center.X, r.Y + (r.Height - U(7)) / 2, Dim * 0.85f, 1);
                continue;
            }

            if (dockCards)
            {
                DockCard(ci, r, s, active, morale, sel, isDragged, isMergeTarget ? (mergeGain > 0 ? ($"MERGE +{mergeGain}", Ok) : ("FULL", Warn)) : (state, sc));
                continue;
            }

            // Drag-grip dots in deployment, or fading in smoothly on hover in Command View.
            if (Deploying || ex > 0.15f)
            {
                float gripAlpha = Deploying ? 1f : Math.Clamp((ex - 0.15f) / 0.5f, 0f, 1f);
                var dotCol = (hover ? Gold : Dim * 0.75f) * gripAlpha;
                for (int dy = 0; dy < 3; dy++)
                {
                    Rect(new Rectangle(r.X + U(9), r.Y + U(8) + dy * U(5), U(2), U(2)), dotCol);
                    Rect(new Rectangle(r.X + U(13), r.Y + U(8) + dy * U(5), U(2), U(2)), dotCol);
                }
            }

            // Crisp keycap badge (rich bronze + white text when selected — never dark-on-yellow smear!).
            var nb = ci < bindBadges.Count ? bindBadges[ci].R : new Rectangle(r.X + U(8), r.Y + U(6), U(20), U(16));
            bool rebinding = RebindingSquad == s;
            bool badgeHover = Deploying && nb.Contains(Mouse);
            string bindText = rebinding ? "?" : BindLabelOf(s);
            Color badgeFill = rebinding ? new Color(160, 118, 36)
                : sel ? new Color(132, 98, 34)
                : badgeHover ? new Color(92, 72, 34)
                : new Color(22, 24, 30);
            Rect(nb, badgeFill);
            Frame(nb, rebinding || badgeHover || sel ? Gold : s.CustomBind != null ? Kit.Gilt : Kit.GiltDark * 0.7f, U(1));
            TextC(Fit(bindText, nb.Width - U(2)), nb.Center.X, nb.Y + U(4), rebinding || sel || badgeHover ? Color.White : Kit.Parchment, 1);

            // Role icon + alive count (shows cur/max in deployment so merge room is immediately visible!).
            var coHd = CompanyArms(s);
            kit.Icon(RoleIconOf(s), nb.Right + U(5), r.Y + U(7), active == 0 ? Dim : coHd.Ui, 2);
            int maxCap = Battle.MaxDivisionSize(s);
            string countStr = Deploying ? $"{active}/{maxCap}" : $"{active}";
            int countX = nb.Right + U(22);
            Text(countStr, countX, r.Y + U(8), active == 0 ? Dim : Color.White, 1);

            string shortName = shortNameOf(s);
            int nameX = countX + TW(countStr, 1) + U(6);
            string rightWord = isMergeTarget ? (mergeGain > 0 ? $"MERGE +{mergeGain}" : "FULL") : state;
            Color rightCol = isMergeTarget ? (mergeGain > 0 ? Ok : Warn) : sc;
            int stateW = TW(rightWord, 1);
            int nameRoom = Math.Max(U(24), r.Right - U(10) - stateW - nameX);
            Text(Fit(shortName, nameRoom), nameX, r.Y + U(8), sel ? Kit.Parchment : Style.Text * 0.9f, 1);

            // Live state word (or merge preview badge) on right.
            TextR(rightWord, r.Right - U(8), r.Y + U(8), rightCol, 1);

            // Smoothly revealed second detail row when hovered/expanded in Command View or Deployment.
            if (ex > 0.35f)
            {
                float a = Math.Clamp((ex - 0.35f) / 0.45f, 0f, 1f);
                int row2Y = r.Y + U(26);
                kit.Icon(FormationIconOf(s.Formation), r.X + U(10), row2Y + U(1), (sel ? Gold : Style.Text * 0.85f) * a, 1);
                string formTxt = FormationName(s.Formation);
                Text(formTxt, r.X + U(21), row2Y, (sel ? Kit.Parchment : Style.Text * 0.85f) * a, 1);
                string morTxt = $"{MoraleWord(morale, routing * 2 > Math.Max(1, active))} {morale}%";
                Text(morTxt, r.X + U(26) + TW(formTxt, 1), row2Y, MoraleColor(morale) * a, 1);
                string dragHint = Deploying ? "DRAG" : "DRAG MERGE";
                TextR(dragHint, r.Right - U(8), row2Y, Gold * (0.8f * a), 1);
            }

            // Clean bottom strength + morale bars with dark trough.
            int barX = r.X + U(8), barY = r.Bottom - U(6), barWTotal = r.Width - U(16);
            int gw = (barWTotal - U(4)) / 2;
            float fillFrac = Deploying ? Math.Clamp(active / (float)Math.Max(1, maxCap), 0f, 1f) : Math.Clamp(active / (float)Math.Max(1, s.StartCount), 0f, 1f);
            Rect(new Rectangle(barX, barY, gw, U(3)), Color.Black * 0.72f);
            Rect(new Rectangle(barX, barY, (int)(gw * fillFrac), U(3)), coHd.Ui);
            Rect(new Rectangle(barX + gw + U(4), barY, gw, U(3)), Color.Black * 0.72f);
            Rect(new Rectangle(barX + gw + U(4), barY, (int)(gw * (morale / 100f)), U(3)), MoraleColor(morale));
        }
        // Deployment reorder insertion line between cards.
        if (Deploying && dockCards && Dragging != null && drop.MergeTarget == null && drop.InsertIndex >= 0)
        {
            var at = cards[Math.Min(drop.InsertIndex, cards.Count - 1)].R;
            Rect(new Rectangle(drop.InsertIndex < cards.Count ? at.X - U(3) : at.Right + U(1), at.Y, U(2), at.Height), Gold);
        }
        else if (Deploying && Dragging != null && drop.MergeTarget == null && drop.InsertIndex >= 0 && cards.Count > 0)
        {
            int iy = drop.InsertIndex < cards.Count ? cards[drop.InsertIndex].R.Y - U(2) : cards[^1].R.Bottom + U(1);
            int ix = cards[0].R.X, iw = cards[0].R.Width;
            Rect(new Rectangle(ix, iy, iw, U(2)), Gold);
            Rect(new Rectangle(ix - U(2), iy - U(2), U(6), U(6)), Gold);
            Rect(new Rectangle(ix + iw - U(4), iy - U(2), U(6), U(6)), Gold);
        }
        if (Deploying && RebindingSquad != null)
        {
            var last = cards[^1].R;
            string hint = $"PRESS A KEY FOR {shortNameOf(RebindingSquad)}  (BKSP RESET, ESC CANCEL, 0 IS ALL)";
            var hr = dockCards ? new Rectangle(dock.X, dock.Y - U(20), TW(hint, 1) + U(12), U(16)) : new Rectangle(last.X, last.Bottom + U(4), TW(hint, 1) + U(12), U(16));
            Panel(hr, Gold);
            Text(hint, hr.X + U(6), hr.Y + U(4), Gold, 1);
        }
        if (hiddenCards > 0)
        {
            var last = cards[^1].R;
            Text($"+{hiddenCards} MORE", last.X + U(4), last.Bottom + U(4), Gold, 1);
        }
    }

    void DrawSelectedCard()
    {
        if (selectedCard.IsEmpty) return;
        var r = selectedCard;
        Panel(r, Selected.Count > 0 ? Gold : null, 1);
        var who = Listening();
        if (who.Count == 0)
        {
            Text("NO COMPANIES", r.X + U(10), r.Y + U(10), Dim, 1);
            return;
        }
        var lead = who[0];
        var coHd = CompanyArms(lead);

        // Left crest / portrait box.
        var port = new Rectangle(r.X + U(6), r.Y + U(6), U(50), r.Height - U(12));
        kit.VGrad(port, Kit.Mul(coHd.Cloth, 0.55f), Kit.IronDark, 2);
        var type = lead.Units.Count > 0 ? lead.Units[0].Type : UnitType.Shieldman;
        Icon(type, new Rectangle(port.X + U(4), port.Y + U(2), port.Width - U(8), port.Height - U(4)));
        Frame(port, Selected.Count > 0 ? Gold * 0.8f : Kit.GiltDark, U(1));

        // Title + headcount.
        int tx = port.Right + U(6), tw = r.Right - U(7) - tx;
        string title = Selected.Count == 0 ? "ALL COMPANIES"
            : who.Count == 1 ? (lead.Company?.Name is { Length: > 0 } cn ? cn : lead.Name).ToUpperInvariant()
            : $"{who.Count} COMPANIES";
        string cnt = $"{who.Sum(s => s.Alive)}/{who.Sum(s => s.StartCount)}";
        Text(Fit(title, tw - TW(cnt, 1) - U(6)), tx, r.Y + U(6), Gold, 1);
        TextR(cnt, r.Right - U(7), r.Y + U(6), Kit.Parchment, 1);

        // Morale | Stance | Action strip.
        int active = 0, routing = 0; float mSum = 0;
        foreach (var s in who) foreach (var u in s.Units) if (u.Active) { active++; if (u.Routing) routing++; mSum += u.Morale; }
        int morale = active == 0 ? 0 : (int)(mSum / active);
        var (actWord, actCol) = RosterState(lead, lead.Alive, lead.Units.Count(u => u.Active && u.Routing), morale);
        string moraleWord = MoraleWord(morale, routing * 2 > Math.Max(1, active)), status = $"{moraleWord} | {StanceWord(lead)} | {actWord}";
        if (TW(status, 1) > tw) status = $"{moraleWord} | {actWord}"; // the stance goes first: what they are doing matters more
        Text(Fit(status, tw), tx, r.Y + U(18), actCol == Dim ? Style.Text : actCol, 1);

        // Morale bar + formation label.
        kit.Gauge(new Rectangle(tx, r.Y + U(30), tw, U(5)), morale / 100f, MoraleColor(morale));
        Text(FormationName(lead.Formation), tx, r.Y + U(39), Dim, 1);
        if (lead.Rule != StandingRule.None) TextR(Battle.RuleTag(lead.Rule), r.Right - U(7), r.Y + U(39), Gold, 1);

        // Formation + stance icon toggle buttons (forged dark-iron tinting).
        var chrome = UiChrome.For(sb.GraphicsDevice);
        int bb = Math.Max(3, U(5));
        foreach (var (br, c) in cardBtns)
        {
            bool lit = Lit(c, who), hover = br.Contains(Mouse), locked = Unlearned(c, who) != null;
            var info = Info[c];
            var fill = locked ? new Color(26, 25, 29) : lit ? new Color(118, 90, 36) : hover ? new Color(82, 68, 42) : new Color(44, 42, 48);
            chrome.Draw9(sb, br, UiChrome.BtnFill, 8, bb, fill);
            chrome.Draw9(sb, br, UiChrome.BtnFrame, 8, bb, lit || hover ? Gold : Kit.GiltDark * 0.85f);
            var ic = locked ? Dim * 0.6f : lit ? Color.White : hover ? Kit.Parchment : Style.Text;
            kit.Icon(info.Icon, br.X + (br.Width - U(14)) / 2, br.Y + (br.Height - U(14)) / 2, ic, 2);
        }
    }

    void DrawCompactOrderBar()
    {
        if (compactBar.IsEmpty) return;
        Panel(compactBar);
        var who = Listening();
        var chrome = UiChrome.For(sb.GraphicsDevice);
        int bb = Math.Max(4, U(6));
        Cmd? over = null;
        foreach (var (r, c) in buttons)
        {
            if (!compactBar.Contains(r.Center)) continue;
            bool lit = Lit(c, who), hover = r.Contains(Mouse);
            if (hover) over = c;
            var info = Info[c];
            var fill = lit ? new Color(118, 90, 36) : hover ? new Color(82, 68, 42) : new Color(44, 42, 48);
            chrome.Draw9(sb, r, UiChrome.BtnFill, 8, bb, fill);
            chrome.Draw9(sb, r, UiChrome.BtnFrame, 8, bb, lit || hover ? Gold : Kit.GiltDark * 0.85f);
            var col = lit ? Color.White : hover ? Kit.Parchment : Style.Text;
            kit.Icon(info.Icon, r.X + (r.Width - U(21)) / 2, r.Y + U(5), col, 3);
            TextC(Fit(info.Short, r.Width - U(4)), r.Center.X, r.Bottom - U(12), col, 1);
            if (info.Key is Act k && Ctl.First(k) is { Length: > 0 and <= 2 } key)
                TextR(key, r.Right - U(4), r.Y + U(3), lit ? Kit.Parchment : hover ? Gold : Dim, 1);
        }
        if (over is Cmd oc)
        {
            // The card is sized for the whole line, name and description together; on a window too narrow for one line they take two.
            var oi = Info[oc];
            string line = $"{oi.Name}: {oi.Tip}";
            bool two = TW(line, 1) + U(18) > W - U(16);
            int hw = Math.Min(W - U(16), Math.Max(compactBar.Width, (two ? Math.Max(TW(oi.Name, 1), TW(oi.Tip, 1)) : TW(line, 1)) + U(18))), hh = two ? U(30) : U(18);
            var hr = new Rectangle(Math.Clamp(compactBar.Center.X - hw / 2, U(8), W - hw - U(8)), compactBar.Y - hh - U(6), hw, hh);
            Panel(hr, Gold);
            if (two) { TextC(oi.Name, hr.Center.X, hr.Y + U(5), Color.White, 1); TextC(Fit(oi.Tip, hw - U(10)), hr.Center.X, hr.Y + U(17), Dim, 1); }
            else TextC(line, hr.Center.X, hr.Y + U(5), Color.White, 1);
        }
    }
}

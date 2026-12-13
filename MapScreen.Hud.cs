using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace Ironfield;

/// MapScreen: the always-on map interface (top bar, feed, overview, captain panel, company cards, tooltips) and modal helpers.
partial class MapScreen
{
    // ---------- interface ----------

    static Color SideColor(int side) => side == -1 ? Style.Dim : Style.Sides[Style.PaletteOf(side)].Ui;
    /// Who a party is, in the tooltip and the encounter panel.
    string Allegiance(Party p) => p.Kind switch
    {
        PartyKind.Bandit => C.OutlawAllegiance(p),
        PartyKind.Player => "YOU",
        PartyKind.Caravan => p.Breed == "pilgrims" ? "PILGRIMS" : $"MERCHANTS {OfRealm(p.Faction)}",
        PartyKind.Monster => p.Crisis ? $"CRISIS — {(p.Lair ? "SEAT" : "HOST")}"
            : p.Legendary ? $"LEGENDARY {p.Breed.ToUpperInvariant()}"
            : p.Lair ? $"{p.Breed.ToUpperInvariant()} {Campaign.LairWord(p.Breed)}" : Campaign.Plural(p.Breed).ToUpperInvariant(),
        _ when C.OrderOf(p) is OrderDef o => $"{o.Name.ToUpperInvariant()}, FOR THE {C.FactionNames[p.Faction].ToUpperInvariant()}",
        _ => C.FactionNames[p.Faction].ToUpperInvariant(),
    };
    Color PartyColor(Party p) => p.Kind == PartyKind.Player ? Style.Accent : p.Kind == PartyKind.Bandit ? OutlawColor(p) : SideColor(C.SideOf(p));

    static readonly Color BeastColor = new(190, 70, 190);

    Color OutlawColor(Party p)
    {
        if (p.CharId >= 0) return new Color(230, 68, 68);
        if (p.HomeId >= 0) return new Color(224, 108, 62);
        return p.Breed switch
        {
            "poachers" => new Color(108, 186, 104),
            "deserters" => p.PatrolProvince >= 0 && p.PatrolProvince < C.S.Provinces.Count && C.S.Provinces[p.PatrolProvince].Faction >= 0
                ? Color.Lerp(SideColor(C.S.Provinces[p.PatrolProvince].Faction), new Color(148, 162, 178), 0.35f)
                : new Color(138, 166, 196),
            "reivers" => new Color(224, 168, 68),
            "corsairs" => new Color(84, 182, 194),
            "robbers" => new Color(214, 72, 72),
            _ => new Color(212, 134, 68),
        };
    }

    static string OutlawIcon(Party p) => p.CharId >= 0 ? "crown"
        : p.Lair ? "fire"
        : p.HomeId >= 0 ? "flag"
        : p.Breed switch
        {
            "poachers" => "arrow",
            "deserters" => "shield",
            "reivers" => "horse",
            "corsairs" => "anchor",
            "robbers" => "helm",
            _ => "sword",
        };

    PanelKind lastPanel;
    float panelSince;

    int namesDay = -1;

    void DrawUi()
    {
        if (bare) return;
        if (namesDay != C.Day)
        {
            namesDay = C.Day;
            Casing.Learn(C.FactionNames.Concat(C.S.Settlements.Select(s => s.Name)).Concat(C.S.Characters.Select(c => c.Name))
                .Concat(C.Player.Companies.Select(c => c.Name)).Concat(C.Map.Provinces.Select(p => p.Name)).Concat(C.S.Parties.Select(p => p.Name)));
        }
        bool click = pendingClick;
        pendingClick = false;
        ui.Begin(gd.Viewport, ms.Position, click);
        try
        {
            if (Arriving) { DrawArrival(); return; }
            // A panel has the screen to itself (docs/archive/PLAYTEST.md PT2a): the map's labels, clock, feed, minimap, captain's card,
            // company cards and contracts are drawn only while no panel is open (the panels show the crowns and men they need).
            if (panel == PanelKind.None)
            {
                Flags();
                TopBar();
                if (C.CrisisBannerText() is { Length: > 0 } cb)
                {
                    int bw = Math.Min(ui.W - ui.U(40), ui.TW(cb, 1) + ui.U(24));
                    var br = new Rectangle((ui.W - bw) / 2, ui.U(46), bw, ui.U(18));
                    ui.Rect(br, new Color(76, 18, 22) * 0.92f);
                    ui.Frame(br, new Color(210, 82, 74), ui.U(1));
                    ui.TextC(cb, br.Center.X, br.Y + ui.U(5), new Color(255, 228, 210), 1);
                }
                Feed();
                Overview();
                Cards();
                Contracts();
                nextRect = Rectangle.Empty;
                if (!C.TutorialActive) NextChip(); // Alden says what is next
                QuestMark();
                TutorialCard();
            }
            if (panel == PanelKind.None) { Tooltip(); Hints(); }
            switch (panel)
            {
                case PanelKind.Encounter: EncounterPanel(); break;
                case PanelKind.Settlement: SettlementPanel(); break;
                case PanelKind.Party: PartyPanel(); break;
                case PanelKind.Upgrade: UpgradePanel(); break;
                case PanelKind.Roll: RollPanel(); break;
                case PanelKind.Results: ResultsPanel(); break;
                case PanelKind.Menu: MenuPanel(); break;
                case PanelKind.Saves: SavesPanel(); break;
                case PanelKind.GameOver: GameOverPanel(); break;
                case PanelKind.Siege: SiegePanel(); break;
                case PanelKind.Characters: CharactersPanel(); break;
                case PanelKind.Family: FamilyPanel(); break;
                case PanelKind.Talk: TalkPanel(); break;
                case PanelKind.Skills: SkillsPanel(); break;
                case PanelKind.Realm: RealmPanel(); break;
                case PanelKind.Beat: BeatPanel(); break;
                case PanelKind.Event: EventPanel(); break;
                case PanelKind.Quests: QuestsPanel(); break;
                case PanelKind.Atlas: AtlasPanel(); break;
                case PanelKind.Inventory: InventoryPanel(); break;
                case PanelKind.Camp: CampPanel(); break;
                case PanelKind.Fallen: BookPanel(); break;
                case PanelKind.Legend: LegendScrollPanel(); break;
                case PanelKind.Monument: MonumentPanel(); break;
                case PanelKind.SiteActivity: SiteActivityPanel(); break;
                case PanelKind.Help: HelpPanel(); break;
            }
            if (panel != PanelKind.None && modalIn < 1) ui.Rect(modalRect, Kit.IronDark * (1 - modalIn)); // the panel's entrance: it comes up out of the dark
            if (panel != lastPanel) { lastPanel = panel; panelSince = Ui.Now; }
            // Tips draw last so nothing covers them; over an open panel they sit at the top, clear of its buttons. A tip that was
            // already waiting when the panel opened keeps waiting for the map (only tips about the panel itself show over it).
            if (panel == PanelKind.None) Tips.Draw(ui, ui.U(138)); // above the company strip
            else { TutorialStrip(); if (Tips.Since >= panelSince) Tips.DrawAt(ui, ui.U(6)); }
        }
        finally { ui.End(); }
        if (panel == PanelKind.None && click && !ui.Blocks(ms.Position)) pendingClick = true; // the map gets it
    }

    Vector2? Screen(Vector3 w)
    {
        var p = gd.Viewport.Project(w, proj, view, Matrix.Identity);
        return p.Z is > 0 and < 1 ? new Vector2(p.X, p.Y) : null;
    }

    /// One map label waiting to be placed: lower Pri wins a crowded spot. Party labels that lose to another party's label fold
    /// into it as "+N" (S7).
    sealed class Label
    {
        public int Pri, More;
        public Rectangle R;
        public bool Party;
        public Party? PartyRef;
        public Settlement? TownRef;
        public Site? SiteRef;
        public Action<Label> Draw = null!;
        /// The banner that hangs at the tag's left, and how tall the name plate beside it is. None for sites and badges.
        public Heraldry? Arms;
        public int PlateH;
    }

    int TagBannerW => ui.U(30);
    int TagBannerH => ui.U(40);

    /// A tag's box: the banner and its name plate together, so neither is covered by another tag.
    Rectangle TagBox(Vector2 foot, int plateW, int plateH)
    {
        int w = TagBannerW + plateW;
        return new Rectangle((int)foot.X - w / 2, (int)foot.Y - plateH, w, Math.Max(plateH, TagBannerH));
    }

    /// Draw the banner at the tag's left (one screen pixel a texel, however coarse the world is) and give back the plate.
    Rectangle TagPlate(Label l, Rectangle r)
    {
        if (l.Arms is not { } arms) return r;
        ui.MiniBanner(new Rectangle(r.X, r.Y, TagBannerW, TagBannerH), arms);
        return new Rectangle(r.X + TagBannerW, r.Y, r.Width - TagBannerW, l.PlateH);
    }

    /// The blue night flattens the places and your company into the ground: a pool of lamplight lies under each.
    /// shortcut: drawn on the screen, so a pool also lies over a tree in front of its place; light it in world.glsl if that shows.
    void NightMarks(float cullR2)
    {
        float night = MathHelper.Clamp((Sky.NightHue - 0.2f) * 2, 0, 1); // the hue, not Night: the map floors Night at 0.4
        if (night <= 0) return;
        void Pool(Vector2 at, Color col, float size)
        {
            if (Screen(G(at, 1)) is not Vector2 sp) return;
            int rx = (int)(ui.U(size) * Math.Clamp(110 / MathF.Max(40, zoom), 0.4f, 1.6f)), step = Math.Max(2, ui.U(2));
            if (sp.X < -rx || sp.X > ui.W + rx || sp.Y < -rx || sp.Y > ui.H + rx) return;
            foreach (var (k, a) in new[] { (1f, 0.10f), (0.65f, 0.12f), (0.35f, 0.15f) })
            {
                int h = Math.Max(step, (int)(rx * k * 0.5f));
                for (int y = -h; y < h; y += step)
                {
                    int w = (int)(rx * k * MathF.Sqrt(MathF.Max(0, 1 - y * (float)y / (h * h))));
                    ui.Rect(new Rectangle((int)sp.X - w, (int)sp.Y + y, w * 2, step), col * (a * night));
                }
            }
        }
        foreach (var v in C.S.Settlements)
            if (Vector2.DistanceSquared(v.Pos, focus) <= cullR2) Pool(v.Pos, new Color(255, 196, 120), 46);
        Pool(bearers.TryGetValue(C.Player.Id, out var me) ? me.Pos : C.Player.Pos, new Color(236, 240, 255), 38);
    }

    readonly List<Label> flagAll = new(64), flagPlaced = new(64);
    readonly List<Rectangle> hudZones = new(8);

    void Flags()
    {
        flagAll.Clear();
        var all = flagAll;
        var pl = C.Player;
        int target = pl.ChaseId >= 0 ? pl.ChaseId : -1, goalTown = pl.GoalSettlement;
        float cullR = MathF.Max(160f, zoom * 3.5f), cullR2 = cullR * cullR;
        var settlements = C.S.Settlements;
        for (int si = 0; si < settlements.Count; si++)
        {
            var s = settlements[si];
            if (s.Id != goalTown)
            {
                if (s.Kind == SettlementKind.Village && zoom > 150) continue;
                if (s.Size == 1 && zoom > 300) continue;
                if (Vector2.DistanceSquared(s.Pos, focus) > cullR2) continue;
            }
            if (Screen(G(s.Pos, s.Kind == SettlementKind.Village ? 6 : s.Size == 3 ? 15 : 11)) is not Vector2 sp) continue;
            if (sp.X < -220 || sp.X > ui.W + 220 || sp.Y < -40 || sp.Y > ui.H + 40) continue;
            var col = SideColor(s.Faction);
            string label = s.Name.ToUpperInvariant() + (s.Besieged ? " (BESIEGED)" : "") + (s.Owner == C.Player.Id ? " *" : "");
            int scale = s.Kind == SettlementKind.Town && zoom <= 450 ? 2 : 1;
            int w = ui.TW(label, scale) + ui.U(10);
            int ph = ui.U(scale == 2 ? 18 : 13);
            var r = TagBox(sp, w, ph);
            all.Add(new Label
            {
                Arms = C.ArmsOver(s), PlateH = ph,
                Pri = s.Id == goalTown ? 0 : s.Kind switch { SettlementKind.Town => 1, SettlementKind.Village => 4, _ => s.Size == 1 ? 3 : 2 }, R = r, TownRef = s,
                Draw = l =>
                {
                    var plate = TagPlate(l, l.R);
                    ui.Rect(plate, Color.Black * 0.45f);
                    ui.Rect(new Rectangle(plate.X, plate.Bottom - ui.U(2), plate.Width, ui.U(2)), col);
                    ui.TextC(label, plate.Center.X, plate.Y + ui.U(3), Color.White, scale);
                },
            });
        }
        NightMarks(cullR2);
        DrawGatheringBadges(all, cullR2);
        // Sites: small pale labels, only close in; a spent one is dimmed, one you have never visited is marked "?".
        if (zoom <= 200)
            foreach (var site in C.Sites)
            {
                if (site.Id != C.S.GoalSite && (Vector2.DistanceSquared(site.Pos, focus) > cullR2 || !Knows(site.Pos))) continue;
                if (Screen(G(site.Pos, 5)) is not Vector2 sp) continue;
                if (sp.X < -220 || sp.X > ui.W + 220 || sp.Y < -40 || sp.Y > ui.H + 40) continue;
                bool ready = C.SiteReady(site);
                string label = site.Name.ToUpperInvariant() + (C.SiteSeen(site) ? "" : " ?");
                int w = ui.TW(label, 1) + ui.U(8);
                all.Add(new Label
                {
                    Pri = site.Id == C.S.GoalSite ? 0 : 5, R = new Rectangle((int)sp.X - w / 2, (int)sp.Y - ui.U(12), w, ui.U(12)), SiteRef = site,
                    Draw = l => { ui.Rect(l.R, Color.Black * (ready ? 0.4f : 0.25f)); ui.TextC(label, l.R.Center.X, l.R.Y + ui.U(2), ready ? Kit.Parchment : Style.Dim, 1); },
                });
            }
        // Smoke rises over villages that were threatened or stripped.
        for (int si = 0; si < settlements.Count; si++)
        {
            var v = settlements[si];
            if (v.ThreatUntil <= C.S.Hours && v.Raider < 0 || Vector2.DistanceSquared(v.Pos, focus) > cullR2 || !Watches(v.Pos)) continue;
            for (int i = 0; i < 6; i++)
            {
                float ph = (time * 0.25f + i / 6f) % 1;
                if (Screen(G(v.Pos + new Vector2(MathF.Sin(ph * 3 + i) * 1.5f, ph * 2), 3 + ph * 14)) is not Vector2 sp) continue;
                int r = ui.U(4 + ph * 10 * 110 / MathF.Max(40, zoom));
                ui.Rect(new Rectangle((int)sp.X - r / 2, (int)sp.Y - r / 2, r, r), new Color(70, 66, 62) * (0.75f * (1 - ph)));
            }
        }
        Sacks();
        if (zoom < 240) Life();
        foreach (var sk in C.S.Skirmishes)
        {
            if (!Watches(sk.Pos) || Screen(G(sk.Pos, 10)) is not Vector2 sp) continue;
            var sideA = sk.SideA.Select(C.PartyById).Where(x => x != null && !x.Down).Cast<Party>().ToList();
            var sideB = sk.SideB.Select(C.PartyById).Where(x => x != null && !x.Down).Cast<Party>().ToList();
            int mA = sideA.Sum(x => x.Men), mB = sideB.Sum(x => x.Men);
            if (mA <= 0 && mB <= 0) continue;
            string label = $"{mA} v {mB}";
            int w = Math.Max(ui.U(56), ui.TW(label, 1) + ui.U(14));
            Color colA = sideA.Count > 0 ? PartyColor(sideA[0]) : Style.Accent;
            Color colB = sideB.Count > 0 ? PartyColor(sideB[0]) : Style.Foe;
            all.Add(new Label
            {
                Pri = 1, Party = false, R = new Rectangle((int)sp.X - w / 2 - TagBannerW, (int)sp.Y - ui.U(16), w + TagBannerW * 2, TagBannerH),
                Draw = l =>
                {
                    var box = l.R;
                    if (sideA.Count > 0) ui.MiniBanner(new Rectangle(box.X, box.Y, TagBannerW, TagBannerH), C.ArmsOf(sideA[0]));
                    if (sideB.Count > 0) ui.MiniBanner(new Rectangle(box.Right - TagBannerW, box.Y, TagBannerW, TagBannerH), C.ArmsOf(sideB[0]));
                    l.R = new Rectangle(box.X + TagBannerW, box.Y, box.Width - TagBannerW * 2, ui.U(16));
                    ui.Frame(l.R, Kit.Gilt, ui.U(1));
                    ui.TextC(label, l.R.Center.X, l.R.Y + ui.U(3), Kit.Gilt, 1);
                    float frac = mA / MathF.Max(1f, mA + mB);
                    var bar = new Rectangle(l.R.X + ui.U(2), l.R.Bottom - ui.U(4), l.R.Width - ui.U(4), ui.U(2));
                    int split = (int)(bar.Width * frac);
                    ui.Rect(new Rectangle(bar.X, bar.Y, split, bar.Height), colA);
                    ui.Rect(new Rectangle(bar.X + split, bar.Y, bar.Width - split, bar.Height), colB);
                },
            });
        }
        var parties = C.S.Parties;
        for (int pi = 0; pi < parties.Count; pi++)
        {
            var p = parties[pi];
            if (p.Down || p.BattleId >= 0 || !Sees(p)) continue;
            bool mine = p == pl || p.Id == target || p == C.Encounter;
            if (!mine && zoom > 260 && p.Kind == PartyKind.Caravan) continue;
            var pos = bearers.TryGetValue(p.Id, out var bu) ? bu.Pos : p.Pos;
            if (!mine && Vector2.DistanceSquared(pos, focus) > cullR2) continue;
            if (Screen(G(pos, 9)) is not Vector2 sp) continue;
            if (sp.X < -220 || sp.X > ui.W + 220 || sp.Y < -40 || sp.Y > ui.H + 40) continue;
            // A knight order's army wears its order's name, so it is never taken for one more lord.
            var order = C.OrderOf(p);
            string label = p == pl ? $"YOU  ·  {p.Men}" : order != null ? $"{order.Short.ToUpperInvariant()}  ·  {p.Name.ToUpperInvariant()} {p.Men}" : $"{p.Name.ToUpperInvariant()} {p.Men}";
            bool beast = p.Kind == PartyKind.Monster, outlaw = beast || p.Kind == PartyKind.Bandit;
            int padW = outlaw ? ui.U(20) : ui.U(8);
            int w = ui.TW(label, 1) + padW;
            all.Add(new Label
            {
                Pri = mine ? 0 : order != null ? 1 : p.Kind is PartyKind.Lord ? 2 : p.Lair ? 3 : 4, Party = true, PartyRef = p, R = TagBox(sp, w, ui.U(12)),
                Arms = C.ArmsOf(p), PlateH = ui.U(12),
                Draw = l =>
                {
                    string text = l.More > 0 ? $"{label} +{l.More}" : label;
                    var whole = l.More > 0 ? new Rectangle(l.R.X, l.R.Y, TagBannerW + ui.TW(text, 1) + padW, l.R.Height) : l.R;
                    whole.X = Math.Min(whole.X, Math.Max(ui.U(4), ui.W - ui.U(4) - whole.Width));
                    var r = TagPlate(l, whole);
                    if (outlaw)
                    {
                        var accent = beast ? BeastColor : OutlawColor(p);
                        ui.Rect(r, new Color(24, 22, 20) * 0.90f);
                        ui.Rect(new Rectangle(r.X, r.Y, ui.U(3), r.Height), accent);
                        if (beast || p.Lair || p.CharId >= 0) ui.Frame(r, accent * 0.92f, ui.U(1));
                        ui.Icon(beast ? "skull" : OutlawIcon(p), r.X + ui.U(5), r.Y + ui.U(2), accent, 1);
                        ui.TextPlain(text, r.X + ui.U(15), r.Y + ui.U(3), new Color(238, 232, 220), 1);
                    }
                    else
                    {
                        ui.Rect(r, PartyColor(p) * 0.85f);
                        if (p == pl) ui.Frame(new Rectangle(r.X - ui.U(2), r.Y - ui.U(2), r.Width + ui.U(4), r.Height + ui.U(4)), Color.White, ui.U(2)); // yours stands out at night
                        ui.TextPlainC(text, r.Center.X, r.Y + ui.U(3), Color.Black, 1);
                    }
                },
            });
        }
        // Place by priority (stable bucket pass 0..6, zero sort allocation), then draw.
        flagPlaced.Clear();
        var placed = flagPlaced;
        hudZones.Clear();
        foreach (var z in HudZones()) hudZones.Add(z);
        for (int pri = 0; pri <= 6; pri++)
        {
            for (int i = 0; i < all.Count; i++)
            {
                var l = all[i];
                if (l.Pri != pri) continue;
                // A label cut by the edge slides in to stay whole on the screen; one wholly off it is not drawn.
                if (l.R.Right <= 0 || l.R.X >= ui.W || l.R.Bottom <= 0 || l.R.Y >= ui.H) continue;
                if (pri > 0)
                {
                    bool blocked = false;
                    for (int zi = 0; zi < hudZones.Count; zi++) if (hudZones[zi].Intersects(l.R)) { blocked = true; break; }
                    if (blocked) continue;
                }
                l.R.X = Math.Clamp(l.R.X, ui.U(4), Math.Max(ui.U(4), ui.W - ui.U(4) - l.R.Width));
                var pad = new Rectangle(l.R.X - ui.U(2), l.R.Y - ui.U(1), l.R.Width + ui.U(4), l.R.Height + ui.U(2));
                Label? hit = null;
                if (pri > 0)
                    for (int pi = 0; pi < placed.Count; pi++)
                        if (placed[pi].R.Intersects(pad))
                        {
                            hit = placed[pi];
                            // An order's banner is never dropped: it climbs above whatever stands in its place.
                            if (l.PartyRef?.KnightOrder is not (null or "") && pad.Y > ui.U(60))
                            {
                                l.R.Y = hit.R.Y - l.R.Height - ui.U(4);
                                pad.Y = l.R.Y - ui.U(1);
                                hit = null; pi = -1;
                                continue;
                            }
                            break;
                        }
                if (hit == null) placed.Add(l);
                else if (l.Party && hit.Party && hit.Pri > 0) hit.More++;
            }
        }
        for (int i = placed.Count - 1; i >= 0; i--) placed[i].Draw(placed[i]);
    }

    /// The land lives: dust kicked up behind parties on the move (docs/archive/VISUALS.md V4; chimney smoke is 3D soft puffs).
    /// Villages being sacked: a red cry over each in view, with the hours it has left.
    void Sacks()
    {
        foreach (var v in C.S.Settlements)
        {
            if (v.Raider < 0 || !Watches(v.Pos)) continue;
            // Flames among the roofs and a black pall over them.
            for (int i = 0; i < 16; i++)
            {
                float ph = (time * (i < 9 ? 1.7f : 0.3f) + i * 0.37f) % 1;
                var off = new Vector2(MathF.Sin(i * 2.4f), MathF.Cos(i * 1.7f)) * (1.5f + i % 3);
                if (Screen(G(v.Pos + off + new Vector2(ph * (i < 9 ? 0.3f : 3), 0), 1 + ph * (i < 9 ? 3 : 22))) is not Vector2 f) continue;
                int d = Math.Max(2, ui.U((i < 9 ? 7 * (1 - ph) : 6 + ph * 14) * 110 / MathF.Max(40, zoom)));
                var col = i < 9 ? Color.Lerp(new Color(255, 214, 90), new Color(200, 54, 20), ph) * (1 - ph * 0.4f) : new Color(44, 38, 36) * (0.8f * (1 - ph));
                ui.Disc(new Vector2(f.X, f.Y), d / 2 + 1, col);
            }
            if (Screen(G(v.Pos, 16)) is not Vector2 sp) continue;
            var view = gd.Viewport;
            string label = $"{v.Name.ToUpperInvariant()} BURNING {C.HoursToBurn(v)}H";
            int w = ui.TW(label, 1) + ui.U(14), h = ui.U(15);
            if (sp.X < 0 || sp.Y < 0 || sp.X > view.Width || sp.Y > view.Height) continue;
            var at = new Vector2(Math.Clamp(sp.X, w / 2 + ui.U(6), view.Width - w / 2 - ui.U(6)), Math.Clamp(sp.Y, ui.U(60), view.Height - ui.U(90)));
            var r = new Rectangle((int)at.X - w / 2, (int)at.Y - h, w, h);
            float beat = 0.5f + 0.5f * MathF.Sin(time * 6);
            ui.Rect(r, Color.Lerp(new Color(110, 24, 18), new Color(190, 66, 28), beat));
            ui.TextC(label, r.Center.X, r.Y + ui.U(4), new Color(255, 236, 200), 1);
        }
    }

    void Life()
    {
        float fade = Math.Clamp((240 - zoom) / 80, 0, 1);
        float cullR = MathF.Max(140f, zoom * 3.2f), cullR2 = cullR * cullR;
        var parties = C.S.Parties;
        for (int pi = 0; pi < parties.Count; pi++)
        {
            var p = parties[pi];
            if (p.Down || Vector2.DistanceSquared(p.Pos, focus) > cullR2 || !bearers.TryGetValue(p.Id, out var u) || u.Speed <= 0) continue;
            var back = -new Vector2(MathF.Cos(p.Facing), MathF.Sin(p.Facing));
            for (int i = 0; i < 4; i++)
            {
                float ph = (time * 1.4f + i / 4f + p.Id * 0.21f) % 1;
                if (Screen(G(p.Pos + back * (1.2f + ph * 3) + new Vector2(-back.Y, back.X) * MathF.Sin(i * 2.3f) * 0.6f, 0.4f + ph * 1.5f)) is not Vector2 sp) continue;
                int r = Math.Max(1, ui.U((2 + ph * 4) * 110 / MathF.Max(40, zoom)));
                ui.Rect(new Rectangle((int)sp.X - r / 2, (int)sp.Y - r / 2, r, r), new Color(150, 132, 104) * (0.35f * (1 - ph) * fade));
            }
        }
    }

    /// The one bar across the top (docs/UI_REDESIGN.md): the day and the war, the purse and the host, the clock.
    void TopBar()
    {
        var cap = C.Captain;
        var r = new Rectangle(0, 0, ui.W, ui.U(40));
        ui.Rect(r, Kit.IronDark * 0.95f);
        ui.Rect(new Rectangle(0, r.Bottom - ui.U(2), ui.W, ui.U(2)), Kit.GiltDark);
        ui.Block(r);
        int hour = (int)(C.S.Hours % 24);
        ui.Text($"DAY {C.Day}  {hour:00}:00  {C.Season.ToUpperInvariant()}", ui.U(12), ui.U(5), C.Winter ? Style.Friendly : Style.Text);
        int me = Math.Max(0, cap.Contract);
        var foes = Enumerable.Range(0, C.S.Factions.Count).Where(f => C.FactionsAtWar(me, f)).Select(f => C.FactionNames[f].Split(' ').Last().ToUpperInvariant()).ToList();
        string war = cap.Contract < 0 ? "FREE CAPTAIN" : foes.Count > 0 ? "WAR: " + string.Join(", ", foes) : "AT PEACE";
        ui.TextFit(war, ui.U(12), ui.U(25), ui.U(250), foes.Count > 0 ? Style.Foe : Style.Ok, 1);

        // The captain: stage and renown, with the bar running to the next thing renown buys.
        var (unlock, at) = Rules.NextRenownUnlock(cap);
        var rank = new Rectangle(ui.U(272), ui.U(4), ui.U(190), ui.U(32));
        ui.TextFit("CAPTAIN  " + C.Stage, rank.X, ui.U(7), rank.Width, Style.Accent, 1);
        ui.Bar(new Rectangle(rank.X, ui.U(24), rank.Width, ui.U(5)), cap.Renown / MathF.Max(1, at), Style.Accent);
        if (ui.Hover(rank))
        {
            string contract = cap.Contract >= 0 ? $"{C.Stage} OF THE {C.FactionNames[cap.Contract].ToUpperInvariant()}" : "FREE COMPANY: NO PAY";
            ui.Tooltip(rank.Center.X, ui.U(110), contract, $"NEXT: {unlock}", $"RENOWN {cap.Renown:0} / {at:0}");
        }

        int sx = ui.U(484);
        void Stat(string icon, string text, Color c, string tip, string line)
        {
            int w = ui.TW(text, 1) + ui.U(20);
            var hit = new Rectangle(sx, ui.U(8), w, ui.U(24));
            ui.Icon(icon, sx, ui.U(13), c, 2);
            ui.Text(text, sx + ui.U(20), ui.U(15), c, 1);
            if (ui.Hover(hit)) ui.Tooltip(hit.Center.X, ui.U(100), tip, line);
            sx += w + ui.U(14);
        }
        float bal = C.S.LastWeekBalance;
        Stat("coin", $"{C.S.Gold:0}" + (MathF.Abs(bal) < 0.5f ? "" : $" ({(bal > 0 ? "+" : "")}{bal:0}/WK)"), bal < -0.5f ? Style.Bad : Kit.Gilt, "CROWNS", "THE PURSE, AND WHAT LAST WEEK ADDED OR TOOK.");
        int limit = Rules.MenLimit(cap);
        Stat("flag", C.Player.Wounded > 0 ? $"{C.Player.Men}+{C.Player.Wounded}W / {limit}" : $"{C.Player.Men} / {limit}", C.Player.Men > limit ? Style.Bad : Style.Text,
            "MEN", $"{C.Player.Companies.Count} OF {Rules.CompanySlots(cap)} COMPANIES. {limit} MEN AT MOST.");
        Stat("bread", $"{C.Player.Food:0} DAYS", C.Player.Food < 3 ? Style.Bad : Style.Text, "FOOD", "DAYS OF FOOD LEFT. BUY MORE IN A TOWN.");
        Stat("horse", $"{C.Player.Horses}", Style.Text, "SPARE HORSES", "FOR MEN PROMOTED INTO CAVALRY.");
        if (C.PrisonerCount > 0) Stat("chain", $"{C.PrisonerCount}", Style.Text, "PRISONERS", "SELL OR RANSOM THEM IN A TOWN.");

        string[] labels = { "II", ">", ">>", ">>>" };
        int[] speeds = { 0, 1, 3, 8 };
        for (int i = 0; i < 4; i++)
            if (ui.Button(new Rectangle(ui.W - ui.U(6 + (4 - i) * 46), ui.U(6), ui.U(42), ui.U(22)), labels[i], true, "", speed == speeds[i])) speed = speeds[i];
        ui.Bar(new Rectangle(ui.W - ui.U(190), ui.U(31), ui.U(180), ui.U(4)), (float)(C.S.Hours % 168 / 168), Style.Accent); // the week to pay day
        BuffChips(new Rectangle(ui.W - ui.U(460), ui.U(60), ui.U(450), 0));
        CaptainStatus();
    }

    /// Wounded, or besieging (then the line is a button to the siege screen), as a plate under the bar.
    void CaptainStatus()
    {
        var cap = C.Captain;
        bool wounded = C.S.Hours < cap.WoundedUntil;
        string? status = wounded ? $"WOUNDED: {(cap.WoundedUntil - C.S.Hours) / 24:0.0} DAYS"
            : C.Besieging is Settlement sg ? $"BESIEGING {sg.Name.ToUpperInvariant()} ({ctl.First(Act.SiegeScreen)})" : null;
        if (status == null) return;
        bool siege = !wounded && C.Besieging is Settlement && C.Player.SiegeTarget >= 0 && !C.Player.Moving && C.Encounter == null && panel == PanelKind.None;
        int w = ui.TW(status, 1) + ui.U(24);
        var sr = new Rectangle(ui.W - ui.U(10) - w, ui.U(46), w, ui.U(18));
        if (siege) { if (ui.Button(sr, status) && C.Besieging is Settlement bs) { this.at = bs; panel = PanelKind.Siege; } }
        else { ui.Panel(sr); ui.TextC(status, sr.Center.X, sr.Y + ui.U(5), wounded ? Style.Bad : Style.Warn, 1); }
    }

    int logSeen;
    float logAt;

    /// The newest news under the bar. It shows for a while after something happens, then gets out of the way;
    /// the LOG switch brings it back while the mouse is on it.
    void Feed()
    {
        int y = ui.U(48), room = Math.Max(ui.U(80), ui.U(360));
        var level = Settings.Current.LogLevel;
        string[] names = { "YOURS", "NOTABLE", "EVERYTHING" };
        var sw = new Rectangle(ui.U(10), y, ui.U(130), ui.U(17));
        if (ui.Button(sw, $"LOG: {names[(int)level]}"))
        {
            Settings.Current.LogLevel = (LogLevel)(((int)level + 1) % 3);
            Settings.Current.Save();
            logAt = Ui.Now;
        }
        y += ui.U(23);
        if (C.S.Log.Count != logSeen) { logSeen = C.S.Log.Count; logAt = Ui.Now; }
        var rows = new List<(string Text, Color C)>();
        if (Ui.Instant || Ui.Now - logAt < 8 || ui.Hover(sw))
            foreach (var e in C.S.Log.Where(e => e.Level <= Settings.Current.LogLevel && C.S.Hours - e.At < 72).Reverse().Take(3))
            {
                float age = (float)(C.S.Hours - e.At) / 24;
                var c = Color.White * Math.Clamp(1.4f - age * 0.25f, 0.45f, 1);
                var wrapped = ui.Wrap(e.Text.ToUpperInvariant(), room);
                if (rows.Count + wrapped.Count > 3) break;
                for (int i = 0; i < wrapped.Count; i++) rows.Add(((i > 0 ? "  " : "") + wrapped[i], c));
            }
        if (rows.Count > 0)
        {
            ui.Rect(new Rectangle(ui.U(10), y - ui.U(5), rows.Max(r => ui.TW(r.Text, 1)) + ui.U(12), rows.Count * ui.U(14) + ui.U(6)), Color.Black * 0.75f);
            foreach (var (t, c) in rows) { ui.Text(t, ui.U(16), y, c, 1); y += ui.U(14); }
        }
        feedBottom = y;
    }

    void Overview()
    {
        int size = ui.U(170);
        var r = new Rectangle(ui.W - size - ui.U(10), ui.H - size - ui.U(10), size, size);
        mapRect = new Rectangle(r.X - ui.U(3), r.Y - ui.U(40), r.Width + ui.U(6), r.Height + ui.U(43));
        ui.Panel(new Rectangle(r.X - ui.U(3), r.Y - ui.U(3), r.Width + ui.U(6), r.Height + ui.U(6)));
        ui.Sb.Draw(world!.Minimap, r, Color.White);
        if (!Unveiled && miniVeil != null) ui.Sb.Draw(miniVeil, r, Color.White);
        Vector2 M(Vector2 w) { var m = World.WorldToMinimap(w, terrain.MinimapRange); return new Vector2(r.X + m.X * r.Width, r.Y + m.Y * r.Height); }
        var settlements = C.S.Settlements;
        for (int i = 0; i < settlements.Count; i++)
        {
            var s = settlements[i];
            if (s.Kind == SettlementKind.Village) continue;
            var p = M(s.Pos);
            ui.Rect(new Rectangle((int)p.X - ui.U(2), (int)p.Y - ui.U(2), ui.U(5), ui.U(5)), SideColor(s.Faction));
        }
        var parties = C.S.Parties;
        for (int i = 0; i < parties.Count; i++)
        {
            var p = parties[i];
            if (p.Down || !Sees(p)) continue;
            var q = M(p.Pos);
            int d = ui.U(p.Kind == PartyKind.Player ? 5 : 3);
            ui.Rect(new Rectangle((int)q.X - d / 2, (int)q.Y - d / 2, d, d), PartyColor(p));
        }
        ui.Frame(r, Style.PanelEdge, ui.U(1));
        if (ui.Clicked(r))
        {
            focus = World.MinimapToWorld(new Vector2((ui.Mouse.X - r.X) / (float)r.Width, (ui.Mouse.Y - r.Y) / (float)r.Height), terrain.MinimapRange);
            follow = false;
        }
    }

    string nextChipText = "";
    (double H, float Gold, int Men, int Wounded, int Contracts, float Renown, int Faction) nextChipKey;

    /// The one thing to do next (`Campaign.NextStep`), above the quest card at the bottom left.
    void NextChip()
    {
        var key = (C.S.Hours, C.S.Gold, C.Player.Men, C.Player.Wounded, C.S.Contracts.Count, C.Captain.Renown, C.Captain.Contract);
        if (nextChipText == "" || key != nextChipKey) { nextChipKey = key; nextChipText = "NEXT: " + C.NextStep().Text.ToUpperInvariant(); }
        string t = nextChipText;
        // Sitting on the quest card: the two read as one tracker, and a long step takes a second line.
        var lines = ui.Wrap(t, ui.U(246)).Take(3).ToList();
        int high = ui.U(11 + 12 * lines.Count);
        var r = new Rectangle(ui.U(10), questTop - high + ui.U(1), ui.U(270), high);
        nextRect = r;
        ui.Panel(r);
        ui.Icon("star", r.X + ui.U(6), r.Y + ui.U(7), Kit.Gilt, 1);
        for (int i = 0; i < lines.Count; i++) ui.Text(lines[i], r.X + ui.U(18), r.Y + ui.U(6 + 13 * i), Style.Accent, 1);
    }

    Rectangle mapRect, nextRect, cardsRect;
    int questTop;
    int feedBottom;

    /// Where the map's HUD sits this frame: a map label under any of these is not drawn, so names never peek out from
    /// behind the feed, the clock or the cards.
    IEnumerable<Rectangle> HudZones()
    {
        yield return new Rectangle(0, 0, ui.W, ui.U(44));
        yield return new Rectangle(0, 0, ui.U(380), feedBottom);
        yield return nextRect;
        yield return new Rectangle(0, questTop, ui.U(280), ui.H - questTop);
        yield return mapRect;
        yield return cardsRect;
    }

    /// What the company carries into its next battle (Buffs.cs, Rites.cs): a chip each under the top bar, red when it hurts;
    /// hover one for what it does and the days left.
    void BuffChips(Rectangle r)
    {
        int x = r.X, y = r.Y + ui.U(10);
        var ids = C.ActiveBuffs.ToList();
        if (C.RelicReady) ids.Add("relic");
        foreach (var id in ids)
        {
            var e = Effects.Get(id);
            string text = e.Name.ToUpperInvariant() + (id == "relic" ? $" {C.S.RelicCharges}" : C.Lasting(id) ? "" : $" {C.BuffDays(id):0}D");
            if (x + ui.TW(text, 1) + ui.U(20) > r.Right) break;
            int w = ui.Chip(x, y, text, e.Harmful ? Style.Bad : Kit.Gilt, e.Icon == "" ? null : e.Icon);
            if (ui.Hover(new Rectangle(x, y, w, ui.U(13)))) note = e.Line.ToUpperInvariant() + (C.Lasting(id) ? " LASTS THE WHOLE CAMPAIGN." : "");
            x += w + ui.U(4);
        }
    }

    /// How much renown the last rung of the ladder covered, so the bar runs from there to the next unlock.
    static float RenownStep(CaptainState cap, float next) => MathF.Min(cap.Renown, MathF.Max(0, next - Balance.Get().MenRenownDivisor));

    /// The companies along the bottom: a face and a head count each, the full cards while the mouse is on them.
    void Cards()
    {
        var list = C.Player.Companies;
        cardsRect = Rectangle.Empty;
        if (list.Count == 0) return;
        int left = ui.U(290), right = ui.W - ui.U(190);
        int gap = ui.U(4), cw = Math.Min(ui.U(96), (right - left - gap * (list.Count - 1)) / list.Count), total = list.Count * cw + (list.Count - 1) * gap;
        int x0 = left + (right - left - total) / 2;
        bool open = ui.Hover(new Rectangle(x0, ui.H - ui.U(stripOpen ? 118 : 62), total, ui.U(118)));
        stripOpen = open;
        int ch = ui.U(open ? 108 : 58);
        cardsRect = new Rectangle(x0, ui.H - ch - ui.U(22), total, ch + ui.U(22));
        for (int i = 0; i < list.Count; i++)
        {
            var c = list[i];
            var r = new Rectangle(x0 + i * (cw + gap), ui.H - ch - ui.U(10), cw, ch);
            if (open) Card(c, r, i + 1);
            else
            {
                ui.Panel(r, c.Ready > 0 ? Style.Accent : Style.PanelEdge, c.Ready > 0 ? 2 : 1);
                ui.Portrait(c.Type, new Rectangle(r.X + ui.U(4), r.Y + ui.U(2), r.Width - ui.U(8), ui.U(32)));
                ui.TextC(c.Wounded > 0 ? $"{c.Men}+{c.Wounded}W" : $"{c.Men}", r.X + r.Width / 2f, r.Y + ui.U(37), c.Ready > 0 ? Style.Accent : Style.Text, 1);
                string role = Rules.RoleOf(c);
                ui.Icon(RoleIcon(role), r.X + ui.U(3), r.Y + ui.U(3), RoleColor(role), 1);
                ui.Bar(new Rectangle(r.X + ui.U(5), r.Y + ui.U(49), r.Width - ui.U(10), ui.U(4)), c.Cohesion / 30f, c.Cohesion >= 15 ? Style.Ok : c.Cohesion >= 8 ? Style.Warn : Style.Bad);
            }
            ui.Block(r);
            if (panel == PanelKind.None && ui.Clicked(r)) OpenScreen(PanelKind.Party);
        }
    }

    bool stripOpen;

    static string RoleIcon(string role) => RoleLook.FirstOrDefault(l => l.Role == role).Label switch
    {
        "SPEARS" => "spear", "BOWS" => "arrow", "HORSE" => "horse", _ => "helm",
    };

    void Card(CompanyRecord c, Rectangle r, int index)
    {
        int ready = c.Ready;
        var main = c.Main;
        ui.Panel(r, ready > 0 ? Style.Accent : Style.PanelEdge, ready > 0 ? 2 : 1);
        ui.Text($"{index}", r.X + ui.U(5), r.Y + ui.U(5), Style.Dim, 1);
        ui.Text(Style.Numerals[Math.Clamp(c.Type.Tier, 0, 7)], r.X + ui.U(5), r.Y + ui.U(16), Style.Accent, 1);
        ui.Portrait(c.Type, new Rectangle(r.X + ui.U(20), r.Y + ui.U(4), r.Width - ui.U(40), ui.U(44)));
        string raw = c.Name.ToUpperInvariant();
        string name = ui.Fit(raw, r.Width - ui.U(10));
        if (name != raw)
        {
            int sp = raw.LastIndexOf(' ');
            if (sp > 0 && raw[(sp + 1)..] is "II" or "III" or "IV" or "V")
            {
                string suf = raw[sp..];
                name = ui.Fit(raw[..sp], r.Width - ui.U(10) - ui.TW(suf, 1)) + suf;
            }
        }
        ui.TextC(name, r.X + r.Width / 2f, r.Y + ui.U(50), Style.Text, 1);
        ui.TextFitC(c.Stacks.Count > 1 ? $"{c.Type.Name.ToUpperInvariant()} +{c.Stacks.Count - 1}" : c.Type.Name.ToUpperInvariant(), r.X + r.Width / 2f, r.Y + ui.U(60), r.Width - ui.U(8), Style.Dim, 1);
        ui.TextC(c.Wounded > 0 ? $"{c.Men}+{c.Wounded}W" : $"{c.Men}", r.X + r.Width / 2f, r.Y + ui.U(71), Style.Text);
        TierStrip(c, new Rectangle(r.X + ui.U(6), r.Y + ui.U(86), r.Width - ui.U(12), ui.U(3)));
        float cap = c.Stacks.Sum(x => x.PoolCap), pool = c.Stacks.Sum(x => x.Xp);
        ui.Bar(new Rectangle(r.X + ui.U(6), r.Y + ui.U(91), r.Width - ui.U(12), ui.U(4)), cap > 0 ? pool / cap : 1, ready > 0 ? Style.Accent : Style.Friendly);
        ui.Bar(new Rectangle(r.X + ui.U(6), r.Y + ui.U(98), r.Width - ui.U(12), ui.U(3)), c.Cohesion / 30f, Style.Ok);
        if (ready > 0) ui.TextC($"{ready} READY", r.X + r.Width / 2f, r.Y - ui.U(11), Style.Accent, 1);
    }

    /// A strip split by the company's men per tier, darker to brighter, so a mixed company reads at a glance.
    void TierStrip(CompanyRecord c, Rectangle r)
    {
        int total = Math.Max(1, c.Men + c.Wounded), x = r.X;
        foreach (var st in c.Stacks.OrderBy(t => t.Type.Tier))
        {
            int w = (int)MathF.Round(r.Width * (st.Men + st.Wounded) / (float)total);
            if (w <= 0) continue;
            ui.Rect(new Rectangle(x, r.Y, Math.Min(w, r.Right - x), r.Height), Color.Lerp(Style.Dim, Style.Accent, (st.Type.Tier - 1) / 6f));
            x += w;
        }
    }

    /// Over the minimap: the captain's book (every management screen), back to your company, and the keys.
    void Hints()
    {
        int x = mapRect.X, y = mapRect.Y, w = mapRect.Width;
        if (ui.Button(new Rectangle(x, y, w - ui.U(78), ui.U(34)), "BOOK", true, ctl.First(Act.PartyScreen))) OpenScreen(PanelKind.Party);
        bool find = ui.Button(new Rectangle(x + w - ui.U(74), y, ui.U(36), ui.U(34)), "", !follow);
        ui.Icon("eye", x + w - ui.U(63), y + ui.U(7), follow ? Style.Dim : Kit.Gilt, 2);
        ui.TextC(ctl.First(Act.FollowParty), x + w - ui.U(56), y + ui.U(23), Style.Dim, 1);
        if (find) follow = true;
        else if (ui.Hover(new Rectangle(x + w - ui.U(74), y, ui.U(36), ui.U(34)))) ui.Tooltip(x + w - ui.U(56), y, "FIND ME", $"KEY {ctl.First(Act.FollowParty)}");
        if (ui.Button(new Rectangle(x + w - ui.U(36), y, ui.U(36), ui.U(34)), "?")) panel = PanelKind.Help;
    }

    /// The map's keys (F1), laid out like the battle's controls.
    void HelpPanel()
    {
        var r = Modal(860, 470, "CONTROLS");
        string Pan() => $"{ctl.First(Act.Forward)}{ctl.First(Act.Left)}{ctl.First(Act.Back)}{ctl.First(Act.Right)}";
        var cols = new (string Title, (string Label, string Key)[] Rows)[]
        {
            ("ON THE MAP", new (string, string)[]
            {
                ("MARCH / ENTER / CHASE", "LMB"), ("PAN", $"{Pan()} / SCREEN EDGES"), ("TURN", $"{ctl.First(Act.RotateLeft)} {ctl.First(Act.RotateRight)} / MMB DRAG"),
                ("ZOOM", "WHEEL"), (Controls.Labels[Act.FollowParty], ctl.Name(Act.FollowParty)), ("PAUSE", ctl.Name(Act.Pause)),
                ("SPEED X1 / X3 / X8", $"{ctl.First(Act.Speed1)} {ctl.First(Act.Speed2)} {ctl.First(Act.Speed3)}"), ("LOOK THERE", "CLICK THE MINIMAP"),
            }),
            ("SCREENS", new[] { Act.PartyScreen, Act.SkillsScreen, Act.LordsScreen, Act.RealmScreen, Act.AtlasScreen, Act.InventoryScreen, Act.QuestsScreen, Act.CampScreen, Act.LegendScreen, Act.SiegeScreen }
                .Select(a => (Controls.Labels[a].Replace(" (MAP)", ""), ctl.Name(a))).ToArray()),
            ("THE GAME", new[] { Act.QuickSave, Act.QuickLoad, Act.Menu, Act.Help, Act.Graphics }
                .Select(a => (Controls.Labels[a], ctl.Name(a))).Append(("DISMISS A TIP", "ENTER")).Append(("NEXT PAGE OF THE BOOK", $"{ctl.First(Act.RotateLeft)} {ctl.First(Act.RotateRight)}")).ToArray()),
        };
        int cw = (r.Width - ui.U(40)) / 3;
        for (int i = 0; i < cols.Length; i++)
        {
            int x = r.X + ui.U(20) + i * cw, y = r.Y + ui.U(30);
            ui.Text(cols[i].Title, x, y, Kit.Gilt);
            y += ui.U(22);
            foreach (var (label, key) in cols[i].Rows)
            {
                ui.Text(label, x, y, Style.Dim, 1);
                ui.Text(key, x, y + ui.U(13), Style.Text, 1);
                y += ui.U(30);
            }
        }
        ui.TextC($"REBIND IN SETTINGS (MENU) OR {Controls.FileName.ToUpperInvariant()}", r.Center.X, r.Bottom - ui.U(56), Style.Dim, 1);
        if (ui.Button(new Rectangle(r.Center.X - ui.U(90), r.Bottom - ui.U(40), ui.U(180), ui.U(30)), "CLOSE", note: ctl.Name(Act.Help))) panel = PanelKind.None;
    }

    void Tooltip()
    {
        if (ui.Blocks(ms.Position)) return;
        var (p, s, site, _) = hover;
        Cursors.Want = p != null ? (C.Hostile(C.Player, p) ? CursorKind.Attack : CursorKind.Hand) : s != null || site != null ? CursorKind.Hand : CursorKind.Move;
        if (p == null && s == null && site == null) return;
        var linesOut = new List<(string, Color)>();
        if (site != null)
        {
            linesOut.Add((site.Name.ToUpperInvariant(), Kit.Parchment));
            linesOut.Add((site.What, Style.Dim));
            linesOut.Add((C.S.Provinces[site.Province].Title.ToUpperInvariant(), Style.Dim));
            string wait = C.SiteWait(site);
            linesOut.Add((wait != "" ? wait : C.SiteSeen(site) ? "CLICK TO GO THERE" : "NOT YET VISITED: CLICK TO GO THERE", wait != "" ? Style.Dim : Style.Ok));
        }
        else if (p != null)
        {
            linesOut.Add((p.Name.ToUpperInvariant(), PartyColor(p)));
            linesOut.Add((Allegiance(p), Style.Dim));
            if (p.Lair) linesOut.Add(($"A HOARD OF ABOUT {MathF.Round(p.Gold / 50) * 50:0} CROWNS", Style.Warn));
            else if (C.Sacking(p) is Settlement sacked) linesOut.Add(($"SACKING {sacked.Name.ToUpperInvariant()}", Style.Bad));
            else if (p.Kind == PartyKind.Bandit && p.Task == "raid" && p.RaidOn >= 0) linesOut.Add(($"OUT TO BURN {C.SettlementById(p.RaidOn).Name.ToUpperInvariant()}", Style.Warn));
            else if (p.Breed == "troll") linesOut.Add((p.Task == "rest" ? "ASLEEP UNTIL DUSK" : p.Task == "hunt" ? "ON THE HUNT" : p.Task == "ravage" && p.RaidOn >= 0 ? $"OUT TO RAVAGE {C.SettlementById(p.RaidOn).Name.ToUpperInvariant()}" : "ABROAD IN THE DARK", Style.Warn));
            else if (p.Breed == "undead") linesOut.Add((p.Task == "rest" ? "LIES IN THE EARTH BY DAY" : p.Task == "hunt" ? "HUNTS THE LIVING" : "WALKS IN THE DARK", Style.Warn));
            else if (p.Breed == "wolf") linesOut.Add((p.Task == "rest" ? "LYING UP IN THE WOODS" : p.Task == "hunt" ? "ON THE HUNT" : "ON THE PROWL", Style.Warn));
            else if (p.Breed == "wyvern") linesOut.Add((p.Task == "rest" ? "ROOSTING UNTIL DAWN" : p.Task == "hunt" ? "STOOPING ON ITS PREY" : p.Task == "ravage" && p.RaidOn >= 0 ? $"FLYING AT {C.SettlementById(p.RaidOn).Name.ToUpperInvariant()}" : "ON THE WING", Style.Warn));
            else if (p.Breed == "bear") linesOut.Add((p.Task == "rest" ? "ASLEEP IN ITS DEN" : p.Task == "hunt" ? "CHARGING" : "KEEPS ITS COUNTRY. DO NOT GO NEAR.", Style.Warn));
            else if (p.Kind == PartyKind.Monster && p.Task == "ravage" && p.RaidOn >= 0) linesOut.Add(($"OUT TO RAVAGE {C.SettlementById(p.RaidOn).Name.ToUpperInvariant()}", Style.Warn));
            else if (p.Kind == PartyKind.Monster && p.Task == "raid" && p.RaidOn >= 0) linesOut.Add(($"OUT TO PLUNDER {C.SettlementById(p.RaidOn).Name.ToUpperInvariant()}", Style.Warn));
            linesOut.Add(($"{p.Men} {(p.Kind == PartyKind.Monster ? "STRONG" : "MEN")} IN {p.Companies.Count} {(p.Companies.Count == 1 ? "COMPANY" : "COMPANIES")}", Style.Text));
            if (p != C.Player)
            {
                // A glimpse of who they are: the biggest kinds of troop in the party (you can see them, so you can count).
                var kinds = p.Companies.SelectMany(c => c.Stacks).Where(st => st.Men > 0).GroupBy(st => st.Troop)
                    .Select(g => (Name: Troops.Get(g.Key).Name, Tier: Troops.Get(g.Key).Tier, Men: g.Sum(st => st.Men))).OrderByDescending(k => k.Men).ToList();
                foreach (var k in kinds.Take(4)) linesOut.Add(($"  {k.Men} {k.Name.ToUpperInvariant()} (TIER {Style.Numerals[Math.Clamp(k.Tier, 0, Style.Numerals.Length - 1)]})", Style.Dim));
                if (kinds.Count > 4) linesOut.Add(($"  AND {kinds.Count - 4} OTHER KINDS", Style.Dim));
                float ratio = Rules.Strength(p) / MathF.Max(1, Rules.Strength(C.Player));
                linesOut.Add((ratio > 1.25f ? "STRONGER THAN YOU" : ratio < 0.8f ? "WEAKER THAN YOU" : "A FAIR MATCH", ratio > 1.25f ? Style.Bad : ratio < 0.8f ? Style.Ok : Style.Warn));
                linesOut.Add((C.Hostile(p, C.Player) ? "HOSTILE" : "NOT HOSTILE", C.Hostile(p, C.Player) ? Style.Foe : Style.Dim));
                if (p.Kind == PartyKind.Lord)
                {
                    string taskStr = C.GatheringTaskLabel(p) ?? $"TASK: {p.Task.ToUpperInvariant()}";
                    linesOut.Add((taskStr, p.Task == "attend" ? Kit.Gilt : Style.Dim));
                }
                if (C.ArmyOf(p) is LordArmy army && C.PartyById(army.Leader) is Party chief && C.S.Settlements.FirstOrDefault(s => s.Id == army.Target) is Settlement goal)
                    linesOut.Add(((chief == p ? $"LEADS AN ARMY OF {army.Members.Count}" : $"RIDES IN {chief.Name.ToUpperInvariant()}'S ARMY") + (army.Aim == "relieve" ? $" TO RELIEVE {goal.Name.ToUpperInvariant()}" : $" ON {goal.Name.ToUpperInvariant()}"), Style.Warn));
                if (C.CharacterOf(p) is Character pc)
                {
                    float op = C.OpinionOfYou(pc);
                    linesOut.Add(($"{string.Join(", ", pc.Traits).ToUpperInvariant()}", Style.Dim));
                    linesOut.Add(($"THINKS {OpinionWord(op)} OF YOU ({op:+0;-0;0})", OpinionColor(op)));
                }
            }
        }
        else
        {
            linesOut.Add((s!.Name.ToUpperInvariant(), SideColor(s.Faction)));
            linesOut.Add(($"{s.KindWord} OF THE {C.FactionNames[s.Faction].ToUpperInvariant()}", Style.Dim));
            linesOut.Add(($"{C.S.Provinces[s.Province].Title.ToUpperInvariant()}, {s.Culture.ToUpperInvariant()} PEOPLE", Style.Dim));
            float pw = C.WildnessOf(s.Province);
            if (pw >= 25) linesOut.Add(($"WILDNESS: {Campaign.WildnessWord(pw)} ({pw:0}%)", pw >= 50 ? Style.Bad : Style.Warn));
            if (s.Raider >= 0 && C.PartyById(s.Raider) is Party looters) linesOut.Add(($"UNDER ATTACK BY {looters.Name.ToUpperInvariant()}", Style.Bad));
            else if (C.Burnt(s)) linesOut.Add(($"BURNT: NOTHING TO GIVE FOR {MathF.Ceiling((float)(s.BurntUntil - C.S.Hours) / 24):0} DAYS", Style.Bad));
            else if (s.Kind == SettlementKind.Village) linesOut.Add((s.ThreatUntil > C.S.Hours ? "THREATENED: NO RECRUITS" : $"{s.Recruits} RECRUITS", Style.Text));
            if (s.Kind == SettlementKind.Town) linesOut.Add(($"{s.Mercenaries.Count} MERCENARY COMPANIES, {s.Horses} HORSES", Style.Text));
            if (C.GatheringAt(s) is WorldGathering sg)
            {
                linesOut.Add(($"{sg.Title.ToUpperInvariant()} ({C.GatheringStatusLine(sg)})", Kit.Gilt));
                if (sg.Kind == GatheringKind.Fair) linesOut.Add(("  LIVE AUCTION & +35% EXOTIC GOODS", Style.Ok));
            }
            linesOut.Add(($"PROSPERITY {s.Prosperity:0}" + (s.Kind != SettlementKind.Village ? $"   UNREST {s.Unrest:0}" : ""), s.Unrest >= Campaign.RevoltAt ? Style.Bad : Style.Dim));
            if (s.Kind != SettlementKind.Village && s.Buildings.Count > 0)
                linesOut.Add((string.Join(", ", s.Buildings.Select(b => (Campaign.BuildingOf(b.Key)?.Name ?? b.Key) + (b.Value > 1 ? " " + Style.Numerals[b.Value] : ""))).ToUpperInvariant(), Style.Dim));
            if (s.Owner >= 0 && s.Owner != C.Player.Id && C.PartyById(s.Owner) is Party holder) linesOut.Add(($"FIEF OF {holder.Name.ToUpperInvariant()}", Style.Dim));
            if (C.IsPort(s)) linesOut.Add(("A PORT: SHIPS SAIL FROM ITS HARBOUR", Style.Text));
            if (C.Refuses(s)) linesOut.Add(("WILL NOT TRADE WITH YOU", Style.Foe));
        }
        int w = linesOut.Max(l => ui.TW(l.Item1, 1)) + ui.U(16), h = linesOut.Count * ui.U(13) + ui.U(10);
        var r = new Rectangle(Math.Min(ms.X + ui.U(16), ui.W - w - 4), Math.Min(ms.Y + ui.U(16), ui.H - h - 4), w, h);
        ui.Panel(r);
        for (int i = 0; i < linesOut.Count; i++) ui.Text(linesOut[i].Item1, r.X + ui.U(8), r.Y + ui.U(6) + i * ui.U(13), linesOut[i].Item2, 1);
    }

    /// The open modal and how far its entrance has run (0..1): the panel fades in from dark as it rises into place.
    Rectangle modalRect;
    float modalIn = 1;

    Rectangle Modal(int w, int h, string title, Color? tc = null)
    {
        ui.Dim(0.45f);
        if (InBook(panel))
        {
            // A page of the book fills the screen under the tabs; the lit tab is its title.
            var page = new Rectangle(ui.U(8), ui.U(44), ui.W - ui.U(16), ui.H - ui.U(52));
            modalIn = 1;
            modalRect = page;
            ui.PlateBody(page, Kit.Gilt);
            BookStrip();
            return page;
        }
        int pw = Math.Min(ui.U(w), ui.W - ui.U(16)), ph = Math.Min(ui.U(h), ui.H - ui.U(28)); // never wider or taller than the screen
        float t = Ui.Since(HashCode.Combine(title, 0x30da1));
        modalIn = Ease.OutCubic(t / 0.12f);
        var r = new Rectangle((ui.W - pw) / 2, (ui.H - ph) / 2 + ui.U(6) + (int)((1 - modalIn) * ui.U(6)), pw, ph);
        modalRect = r;
        ui.PlateBody(r, Kit.Gilt);
        ui.Ribbon(r.Center.X, r.Y - ui.U(10), title, Kit.Mul(tc ?? Kit.Gilt, 0.66f));
        if (t < 0.7f) Kit.Shine(ui, new Rectangle(r.Center.X - ui.TW(title, 2) / 2 - ui.U(20), r.Y - ui.U(10), ui.TW(title, 2) + ui.U(40), ui.U(22)), t / 0.7f);
        return r;
    }

    void Note(Rectangle r)
    {
        if (note == "") return;
        var lines = ui.Wrap(note, r.Width - ui.U(40));
        for (int i = 0; i < lines.Count; i++) ui.TextC(lines[i], r.X + r.Width / 2f, r.Bottom - ui.U(54 + 13 * (lines.Count - 1 - i)), Style.Warn, 1);
    }
}

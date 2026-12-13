using Microsoft.Xna.Framework;

namespace Ironfield;

/// The quests screen (J, docs/archive/PLAYTEST.md PT3): what you hold, what is offered on the boards you have seen, and what you
/// finished or failed. SHOW ME looks at the place on the map; PIN puts one quest on the HUD.
sealed partial class MapScreen
{
    int questTab;
    /// The quest SHOW ME marked on the map; its mark goes when the quest does.
    QuestView? questMark;

    /// A rumour's or a lord's spot marked on the map, until you get there.
    Vector2? spotMark;

    /// Where the marked quest points now (a finished job points to where it is turned in); forgets one that is over.
    Vector2? ShownQuest()
    {
        if (questMark is not { } q) return null;
        if (q.Id >= 0)
        {
            if (C.S.Contracts.FirstOrDefault(c => c.Id == q.Id) is Contract held) return C.PlaceOf(held).Place;
            if (q.State == "AVAILABLE" && C.S.Settlements.Any(s => s.Offers.Any(o => o.Id == q.Id))) return q.Place;
        }
        else if (C.QuestList().Any(o => o.Id == q.Id && o.State == q.State && o.Title == q.Title)) return q.Place; // promises and loans
        questMark = null;
        return null;
    }

    void QuestsPanel()
    {
        var all = C.QuestList();
        var groups = new[] { all.Where(q => q.State == "ACTIVE").ToList(), all.Where(q => q.State == "AVAILABLE").ToList(), all.Where(q => q.State is "DONE" or "FAILED").ToList() };
        var r = Modal(1240, 680, "QUESTS");
        // The list on the left, the quest picked told in full on the right.
        int lw = ui.U(500), top = r.Y + ui.U(24);
        var tabs = new List<string> { $"YOURS ({groups[0].Count})", $"ON OFFER ({groups[1].Count})", "ENDED" };
        if (C.S.Story) tabs.Add("STORY");
        else questTab = Math.Min(questTab, 2);
        int pick = ui.Tabs(new Rectangle(r.X + ui.U(20), top, lw, ui.U(22)), tabs.ToArray(), questTab);
        if (pick >= 0) { questTab = pick; note = ""; questPick = null; }
        if (questTab == 3) { StoryPage(new Rectangle(r.X + ui.U(20), top + ui.U(36), r.Width - ui.U(40), r.Height - ui.U(84))); Note(r); return; }
        var list = groups[questTab];
        int x = r.X + ui.U(20), y = top + ui.U(34), rh = ui.U(46);
        if (questPick == null || !list.Contains(questPick)) questPick = list.FirstOrDefault();
        if (list.Count == 0)
            foreach (var l in ui.Wrap(Casing.Sentence(questTab switch
            {
                0 => "YOU HOLD NO QUESTS. A TOWN'S STEWARD, A VILLAGE'S ELDERS AND THE LORDS YOU TALK TO HAVE WORK.",
                1 => "NO OFFERS YET. VISIT A TOWN'S STEWARD OR A VILLAGE'S ELDERS TO SEE THEIR WORK.",
                _ => "NOTHING FINISHED YET.",
            }), lw)) { ui.Text(l, x, y, Style.Dim, 1); y += ui.U(13); }
        foreach (var q in list)
        {
            if (y + rh > r.Bottom - ui.U(34)) { ui.Text($"+{list.Count - list.IndexOf(q)} MORE", x, y, Style.Dim, 1); break; }
            QuestRow(q, new Rectangle(x, y, lw, rh));
            y += rh + ui.U(5);
        }
        if (questPick != null) QuestDetail(new Rectangle(r.X + lw + ui.U(36), top, r.Width - lw - ui.U(56), r.Height - ui.U(60)), questPick);
        Note(r);
    }

    QuestView? questPick;

    string QuestTime(QuestView q)
    {
        float days = (q.Deadline - (float)C.S.Hours) / 24;
        return q.State is "DONE" or "FAILED" ? $"DAY {(int)(q.Deadline / 24) + 1}" : q.Ready || float.IsPositiveInfinity(days) ? "NO LIMIT" : days < 2 ? $"{days:0.0} DAYS" : $"{days:0} DAYS";
    }

    void QuestRow(QuestView q, Rectangle box)
    {
        bool pinned = q.State == "ACTIVE" && q.Id >= 0 && C.S.PinnedQuest == q.Id, picked = q == questPick;
        ui.Rect(box, q.Ready ? Style.Ok * 0.10f : picked ? Kit.Gilt * 0.10f : Color.White * (ui.Hover(box) ? 0.08f : 0.04f));
        ui.Frame(box, picked ? Kit.Gilt : q.Ready ? Style.Ok : Color.White * 0.10f, ui.U(1));
        int tx = box.X + ui.U(10), titleX = tx;
        if (q.Ready) titleX += ui.Chip(tx, box.Y + ui.U(7), "TURN IN", Style.Ok) + ui.U(6);
        if (pinned) ui.Icon("flag", box.Right - ui.U(16), box.Y + ui.U(9), Kit.Gilt, 1);
        ui.TextFit(q.Title.ToUpperInvariant(), titleX, box.Y + ui.U(10), box.Right - ui.U(20) - titleX, Style.Text, 1);
        ui.TextFit(q.Giver.ToUpperInvariant(), tx, box.Y + ui.U(28), box.Width - ui.U(150), Style.Dim, 1);
        ui.TextR((q.Reward > 0 && q.State is not ("DONE" or "FAILED") ? $"{q.Reward:0}C  ·  " : "") + QuestTime(q), box.Right - ui.U(10), box.Y + ui.U(28), q.State == "FAILED" ? Style.Bad : Kit.Gilt, 1);
        if (ui.Clicked(box)) { questPick = q; note = ""; }
    }

    /// The picked quest: the pitch as the patron put it, what it pays, how long is left, where it is, and what to do about it.
    void QuestDetail(Rectangle b, QuestView q)
    {
        ui.Rect(b, Color.Black * 0.22f);
        ui.Frame(b, Color.White * 0.08f, ui.U(1));
        var job = q.Id < 0 ? null : C.S.Contracts.FirstOrDefault(c => c.Id == q.Id) ?? C.S.Settlements.SelectMany(s => s.Offers).FirstOrDefault(c => c.Id == q.Id);
        int x = b.X + ui.U(14), w = b.Width - ui.U(28), y = b.Y + ui.U(14);
        int headX = x, headW = w, headBottom = 0;
        if (job is { Patron.Length: > 0 })
        {
            var face = new Rectangle(x, y, ui.U(64), ui.U(80));
            ui.Face(PatronFace(job), face);
            ui.Frame(face, Kit.GiltDark, ui.U(1));
            headX += ui.U(76); headW -= ui.U(76); headBottom = face.Bottom + ui.U(8);
        }
        foreach (var l in ui.Wrap(q.Title.ToUpperInvariant(), headW).Take(2)) { ui.Text(l, headX, y, Kit.Gilt, 1); y += ui.U(14); }
        ui.TextFit("FROM " + q.Giver.ToUpperInvariant() + (q.Where != "" ? "  ·  " + q.Where.ToUpperInvariant() : ""), headX, y, headW, Style.Dim, 1);
        y = Math.Max(y + ui.U(20), headBottom);
        if (job?.Pitch is { Length: > 0 } pitch)
        {
            foreach (var l in ui.Wrap(Casing.Sentence(pitch.ToUpperInvariant()), w).Take(7)) { ui.Text(l, x, y, Style.Text, 1); y += ui.U(13); }
            y += ui.U(8);
        }
        ui.Icon("coin", x, y, Kit.Gilt, 1); ui.Text($"{q.Reward:0} CROWNS", x + ui.U(12), y, Kit.Gilt, 1);
        ui.Icon("clock", x + ui.U(140), y, Style.Dim, 1); ui.Text(QuestTime(q), x + ui.U(152), y, Style.Text, 1);
        y += ui.U(15);
        if (q.AdvancePaid > 0) { ui.Text($"{q.AdvancePaid:0} CROWNS PAID IN ADVANCE.", x, y, Style.Dim, 1); y += ui.U(15); }
        if (q.MoreSteps) { ui.Text("THERE IS MORE TO DO AFTER THIS.", x, y, Style.Dim, 1); y += ui.U(15); }
        int by = b.Bottom - ui.U(34), size = Math.Min(w, by - y - ui.U(16));
        if (q.Place is Vector2 at && size >= ui.U(80))
        {
            var map = new Rectangle(x, y + ui.U(6), size, size);
            ui.Sb.Draw(world!.Minimap, map, Color.White);
            ui.Frame(map, Style.PanelEdge, ui.U(1));
            void Dot(Vector2 p, Color c, int d)
            {
                var m = World.WorldToMinimap(p, terrain.MinimapRange);
                ui.Rect(new Rectangle(map.X + (int)(m.X * map.Width) - d / 2, map.Y + (int)(m.Y * map.Height) - d / 2, d, d), c);
            }
            Dot(C.Player.Pos, Color.White, ui.U(6));
            Dot(at, Color.Black, ui.U(10));
            Dot(at, Kit.Gilt, ui.U(6));
        }
        int bx = x, bw = ui.U(130);
        if (q.Place is Vector2 show)
        {
            if (ui.Button(new Rectangle(bx, by, bw, ui.U(24)), "SHOW ME")) { questMark = q; spotMark = null; focus = show; follow = false; panel = PanelKind.None; }
            bx += bw + ui.U(8);
        }
        if (q.State != "ACTIVE" || q.Id < 0) return;
        bool pinned = C.S.PinnedQuest == q.Id;
        var pb = new Rectangle(bx, by, bw, ui.U(24));
        if (ui.Button(pb, pinned ? "PINNED" : "PIN", true, "", pinned)) C.S.PinnedQuest = pinned ? -1 : q.Id;
        if (ui.Hover(pb)) note = pinned ? "ON THE MAP'S CORNER. CLICK TO TAKE IT OFF." : "PUT THIS QUEST IN THE MAP'S CORNER.";
        bx += bw + ui.U(8);
        if (!q.Ready && C.S.Contracts.FirstOrDefault(c => c.Id == q.Id) is Contract active)
        {
            var ab = new Rectangle(bx, by, bw, ui.U(24));
            if (ui.Button(ab, "ABANDON")) note = C.AbandonContract(active) ?? "CONTRACT ABANDONED";
            if (ui.Hover(ab)) note = "WALK AWAY FROM THIS JOB (-4 RENOWN; ANY ADVANCE RETURNED).";
        }
    }

    static readonly HashSet<string> PatronWomen = new() { "Berta", "Dagny", "Fenna", "Hilde", "Jutta", "Mabyn", "Ragna", "Sibyl", "Ulla" };

    /// A patron is only a name ("Reeve Hilde of Ash"): the face is made up from it, the same every time, in the town's people and colours.
    Face PatronFace(Contract job)
    {
        int h = 17;
        foreach (char ch in job.Patron) h = h * 31 + ch;
        h &= 0xFFFF;
        var from = C.S.Settlements.FirstOrDefault(s => job.Patron.EndsWith(" of " + s.Name));
        var who = new Character
        {
            Id = h, Kind = "kin", Female = job.Patron.Split(' ').Any(PatronWomen.Contains), Age = 25 + h % 40,
            Culture = from == null ? "" : Factions.PeopleOf(from.Culture), Faction = from?.Faction ?? -1,
        };
        return PortraitPainter.Of(C, who);
    }

    /// The pinned quest's place (or the last one SHOW ME marked, or the first-campaign tutorial beacon) as a gold marker on the map.
    void QuestMark()
    {
        if (spotMark is { } spot && Vector2.Distance(spot, C.Player.Pos) < 3) spotMark = null;
        Vector2? at = spotMark ?? ShownQuest();
        string tag = "QUEST";
        bool tutBeacon = false;
        if (C.S.Contracts.FirstOrDefault(c => c.Id == C.S.PinnedQuest) is Contract pin && C.PlaceOf(pin).Place is Vector2 p) at ??= p;
        if (at == null && !C.TutorialActive && C.StoryPlace() is { } sp0) { at = sp0.Pos; tag = "STORY"; }
        if (at == null && C.TutorialActive)
        {
            var tp = C.TutorialPrompt();
            if (tp.Beacon is Vector2 tb) { at = tb; tag = tp.BeaconLabel != "" ? tp.BeaconLabel : "TUTORIAL"; tutBeacon = true; }
        }
        if (at is not Vector2 w) return;
        if (!OnScreen(w, out var sp, out _))
        {
            if (!tutBeacon) return;
            // Off-screen tutorial beacon: pin a pulsing gilt pointer at the screen edge toward the target.
            var dir = sp - new Vector2(ui.W * 0.5f, ui.H * 0.5f);
            if (dir.LengthSquared() < 1) dir = Vector2.UnitX;
            dir.Normalize();
            float pad = ui.U(52);
            var edge = new Vector2(
                Math.Clamp(ui.W * 0.5f + dir.X * (ui.W * 0.45f), pad, ui.W - pad),
                Math.Clamp(ui.H * 0.5f + dir.Y * (ui.H * 0.45f), ui.U(120), ui.H - pad));
            float pulse = Ui.Instant ? 1f : 0.65f + 0.35f * MathF.Sin(Ui.Now * 5f);
            int ew = ui.TW(tag, 1) + ui.U(22), eh = ui.U(18);
            var er = new Rectangle((int)edge.X - ew / 2, (int)edge.Y - eh / 2, ew, eh);
            ui.Rect(er, Kit.IronDark * 0.94f);
            ui.Frame(er, Kit.Gilt * pulse, ui.U(2));
            ui.TextC($"> {tag} <", edge.X, er.Y + ui.U(5), Kit.Gilt, 1);
            return;
        }
        // A gold ring on the ground round the place, breathing, with a gold plate under it.
        float k = 1 + 0.14f * MathF.Sin(Ui.Now * 3.5f);
        float rx = ui.U(18) * k, ry = ui.U(8) * k;
        for (int i = 0; i < 32; i++)
        {
            float a2 = i / 32f * MathF.Tau;
            int px = (int)(sp.X + MathF.Cos(a2) * rx), py = (int)(sp.Y + MathF.Sin(a2) * ry);
            ui.Rect(new Rectangle(px - ui.U(2), py - ui.U(2), ui.U(5), ui.U(5)), Color.Black * 0.7f);
            ui.Rect(new Rectangle(px - ui.U(1), py - ui.U(1), ui.U(3), ui.U(3)), Kit.Gilt);
        }
        if (tutBeacon)
        {
            // Expanding outer ripple ring + bobbing pointer arrow above the tutorial target.
            float rip = Ui.Instant ? 0.5f : (Ui.Now * 0.85f) % 1f;
            float rrx = ui.U(18 + 26 * rip), rry = ui.U(8 + 12 * rip);
            float ra = (1f - rip) * 0.85f;
            for (int i = 0; i < 32; i++)
            {
                float a2 = i / 32f * MathF.Tau;
                int px = (int)(sp.X + MathF.Cos(a2) * rrx), py = (int)(sp.Y + MathF.Sin(a2) * rry);
                ui.Rect(new Rectangle(px - ui.U(1), py - ui.U(1), ui.U(3), ui.U(3)), Kit.Gilt * ra);
            }
            float bob = Ui.Instant ? 0f : MathF.Sin(Ui.Now * 5.5f) * ui.U(4);
            int ay = (int)(sp.Y - ry - ui.U(26) + bob);
            for (int row = 0; row < 6; row++)
            {
                int hw = ui.U(6 - row);
                ui.Rect(new Rectangle((int)sp.X - hw, ay + row * ui.U(2), hw * 2 + ui.U(1), ui.U(2)), Kit.Gilt);
            }
        }
        var lr = new Rectangle((int)sp.X - ui.TW(tag, 1) / 2 - ui.U(6), (int)(sp.Y + ry + ui.U(4)), ui.TW(tag, 1) + ui.U(12), ui.U(14));
        ui.Rect(new Rectangle(lr.X - ui.U(1), lr.Y - ui.U(1), lr.Width + ui.U(2), lr.Height + ui.U(2)), Color.Black * 0.85f);
        ui.Rect(lr, Kit.Gilt); // a gold plate, unlike the map's party tags
        ui.TextC(tag, sp.X, lr.Y + ui.U(3), Kit.IronDark, 1);
    }
}

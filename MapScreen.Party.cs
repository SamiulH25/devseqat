using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace Ironfield;

/// MapScreen: party, characters, skills and upgrade panels.
partial class MapScreen
{
    /// What a lord's opinion of you is, in one word for the lords list.
    static string Regard(float op) => op switch { >= 50 => "DEVOTED", >= 20 => "FRIENDLY", > -20 => "INDIFFERENT", > -50 => "HOSTILE", _ => "HATES YOU" };

    static string OpinionWord(float op) => op switch { >= 50 => "THE WORLD", >= 20 => "WELL", > -20 => "LITTLE", > -50 => "ILL", _ => "THE WORST" };
    static Color OpinionColor(float op) => op >= 20 ? Style.Ok : op > -20 ? Style.Dim : Style.Bad;
    static string RoleTextOf(string role) => Campaign.RoleText.TryGetValue(role, out var t) ? t : "";

    int charTab;
    /// The realm screen's tab: 0 the realms, 1 your career.
    int realmTab;

    /// The Characters screen (3.2): lords by realm with their traits, what they think of you and why; and your household.
    /// How the lords tab sorts a realm's lords: 0 by their opinion of you, 1 by the men they lead.
    int lordSort;

    void CharactersPanel()
    {
        if (campChar != null) { CompanionPage(); return; }
        var r = Modal(1000, 600, "LORDS AND COMPANIONS");
        int realms = C.S.Factions.Count;
        // One tab per realm and the household: its shield and whole name, over two lines when it is long.
        int tw = (r.Width - ui.U(40) - realms * ui.U(4)) / (realms + 1), tx = r.X + ui.U(20);
        for (int i = 0; i <= realms; i++)
        {
            var tab = new Rectangle(tx + i * (tw + ui.U(4)), r.Y + ui.U(34), tw, ui.U(34));
            if (ui.Button(tab, "", true, "", charTab == i)) { charTab = i; note = ""; lordPick = null; }
            string label = i < realms ? C.FactionNames[i].ToUpperInvariant() : "YOUR HOUSEHOLD";
            int ix = tab.X + ui.U(5);
            if (i < realms) { ui.Shield(new Rectangle(ix, tab.Y + ui.U(8), ui.U(15), ui.U(18)), Style.Sides[Style.PaletteOf(i)]); ix += ui.U(19); }
            var words = ui.Wrap(label, tab.Right - ix - ui.U(4)).Take(2).ToList();
            for (int k = 0; k < words.Count; k++) ui.TextFit(words[k], ix, tab.Y + (words.Count == 1 ? ui.U(13) : ui.U(7) + k * ui.U(13)), tab.Right - ix - ui.U(4), charTab == i ? Color.White : Style.Text, 1);
        }
        // A realm's lords leave room on the right for the one picked.
        int side = charTab < realms ? ui.U(330) : 0;
        int x = r.X + ui.U(24), y = r.Y + ui.U(100), colW = (r.Width - side - ui.U(60)) / 2, rowH = ui.U(52);
        // Sort the realm's lords by what you came to find: who likes you, or whose host is strongest (docs/archive/PLAYTEST.md PT2e).
        if (charTab < realms && ui.WordTabs(x + ui.U(4), r.Y + ui.U(76), new[] { "FRIENDLIEST FIRST", "STRONGEST FIRST" }, lordSort) is int ls and >= 0) lordSort = ls;
        var lords = C.S.Characters.Where(ch => ch.Kind == "lord" && !ch.Dead && ch.Faction == charTab);
        var list = charTab < realms
            ? (lordSort == 0 ? lords.OrderByDescending(C.OpinionOfYou) : lords.OrderByDescending(ch => ch.PartyId >= 0 && C.PartyById(ch.PartyId) is Party pp ? pp.Men : 0)).ToList()
            : C.Companions.ToList();
        if (list.Count == 0) ui.Text(charTab < realms ? "NO LORDS." : $"NOBODY YET. OFFICERS WHO LIVE THROUGH {Campaign.CompanionBattles} BATTLES JOIN YOU, AND WANDERERS WAIT IN SOME TOWNS' TAVERNS.", x, y, Style.Dim, 1);
        if (charTab == realms) // the household: a full card a companion (C8)
        {
            int cardH = ui.U(list.Count <= 4 ? 150 : 112), shown = 0;
            foreach (var ch in list)
            {
                var card = new Rectangle(x + shown % 2 * (colW + ui.U(12)), y + shown / 2 * (cardH + ui.U(8)), colW, cardH);
                if (card.Bottom > r.Bottom - ui.U(60)) break;
                CompanionCard(ch, card);
                shown++;
            }
            Vassals(r, y + (shown + 1) / 2 * (cardH + ui.U(8)) + ui.U(4));
            Note(r);
            return;
        }
        if (lordPick == null || !list.Contains(lordPick)) lordPick = list.FirstOrDefault();
        int i2 = 0;
        foreach (var ch in list)
        {
            var box = new Rectangle(x + i2 % 2 * (colW + ui.U(12)), y + i2 / 2 * (rowH + ui.U(4)), colW, rowH);
            if (box.Bottom > r.Bottom - ui.U(20)) break;
            LordRow(ch, box);
            i2++;
        }
        if (lordPick != null && LordDetail(new Rectangle(r.Right - side - ui.U(12), y, side - ui.U(8), r.Bottom - y - ui.U(20)), lordPick)) return;
        Note(r);
    }

    Character? lordPick;
    (Rectangle Box, string Title, string[] Lines)? hoverLordGear;

    string LordState(Character ch) => C.PartyById(ch.PartyId) is not Party party || ch.PartyId < 0 ? ""
        : party.Captive ? "YOUR PRISONER" : party.Down ? "SCATTERED" : $"{C.TitleOf(ch).ToUpperInvariant()}, {party.Men} MEN";

    /// His opinion of you as a bar from the middle, with the number.
    void OpinionBar(Rectangle r, float op)
    {
        ui.Rect(r, Color.Black * 0.6f);
        int mid = r.Center.X, len = (int)(r.Width / 2 * Math.Clamp(Math.Abs(op) / 100f, 0, 1));
        ui.Rect(new Rectangle(op >= 0 ? mid : mid - len, r.Y, len, r.Height), OpinionColor(op));
        ui.Rect(new Rectangle(mid, r.Y - ui.U(1), ui.U(1), r.Height + ui.U(2)), Style.Dim);
        ui.Text($"{op:+0;-0;0}", r.Right + ui.U(5), r.Y - ui.U(2), OpinionColor(op), 1);
    }

    void LordRow(Character ch, Rectangle box)
    {
        bool picked = lordPick == ch, hover = ui.Hover(box);
        ui.Rect(box, picked ? Kit.Gilt * 0.12f : Color.White * (hover ? 0.08f : 0.04f));
        if (picked) ui.Frame(box, Kit.Gilt, ui.U(1));
        ui.Face(PortraitPainter.Of(C, ch), new Rectangle(box.X + ui.U(2), box.Y + ui.U(2), ui.U(40), box.Height - ui.U(4)));
        int tx = box.X + ui.U(48);
        var off = C.OfficeOf(ch);
        var (word, col) = off is Office o ? (C.OfficeWord(ch.Faction, o).ToUpperInvariant(), Kit.Gilt) : Stance(ch.Faction);
        int cw = ui.TW(word, 1) + ui.U(14);
        ui.Chip(box.Right - cw - ui.U(4), box.Y + ui.U(5), word, col);
        ui.TextFit(ch.Name.ToUpperInvariant(), tx, box.Y + ui.U(8), box.Right - cw - tx - ui.U(10), picked ? Kit.Gilt : Style.Text, 1);
        ui.TextFit(LordState(ch), tx, box.Y + ui.U(22), box.Right - tx - ui.U(6), Style.Dim, 1);
        OpinionBar(new Rectangle(tx, box.Y + ui.U(39), box.Width - ui.U(96), ui.U(5)), C.OpinionOfYou(ch));
        if (ui.Clicked(box)) { lordPick = ch; note = ""; }
    }

    /// The lord picked: face, arms, seat, office, kit & heirloom (NH0-NH4), family, traits, memories. True when the screen changed.
    bool LordDetail(Rectangle b, Character ch)
    {
        hoverLordGear = null;
        ui.Rect(b, Color.Black * 0.24f);
        ui.Frame(b, Color.White * 0.09f, ui.U(1));
        int x = b.X + ui.U(10), w = b.Width - ui.U(20), y = b.Y + ui.U(10);

        // ---- Identity header: portrait + house shield + name/title/office ----
        var face = new Rectangle(x, y, ui.U(68), ui.U(84));
        ui.Face(PortraitPainter.Of(C, ch), face);
        ui.Frame(face, Color.White * 0.18f, ui.U(1));
        int ix = face.Right + ui.U(10), iw = b.Right - ix - ui.U(10);
        int headW = iw - ui.U(28);
        ui.Shield(new Rectangle(b.Right - ui.U(34), y, ui.U(24), ui.U(28)), C.ArmsOf(ch));
        foreach (var l in ui.Wrap(ch.Name.ToUpperInvariant(), headW).Take(2)) { ui.Text(l, ix, y, Kit.Gilt, 1); y += ui.U(12); }
        ui.TextFit($"{C.TitleOf(ch).ToUpperInvariant()} · AGE {ch.Age}", ix, y + ui.U(2), headW, Style.Text, 1); y += ui.U(15);
        if (C.HouseOf(ch) is House hs) { ui.TextFit(hs.Name.ToUpperInvariant(), ix, y, iw, Style.Dim, 1); y += ui.U(13); }
        int chipX = ix;
        if (C.OfficeOf(ch) is Office off) chipX += ui.Chip(chipX, y + ui.U(2), C.OfficeWord(ch.Faction, off).ToUpperInvariant(), Kit.Gilt) + ui.U(4);
        else if (C.StationOf(ch) is var st && st != Landless.None) chipX += ui.Chip(chipX, y + ui.U(2), C.StationWord(ch.Faction, st, ch.Female).ToUpperInvariant(), Style.Warn) + ui.U(4);
        if (C.CourtPartyDefOf(ch) is CourtPartyDef cp && chipX + ui.TW(cp.Name.ToUpperInvariant(), 1) + ui.U(12) <= b.Right - ui.U(10))
            ui.Chip(chipX, y + ui.U(2), cp.Name.ToUpperInvariant(), Style.Dim);

        y = face.Bottom + ui.U(8);
        // ---- Ancestral seat status (NH2) ----
        if (C.SeatLine(ch) is var seatLine && seatLine != "")
        {
            bool rooted = C.Rooted(ch), held = C.HouseOf(ch) is House sh && C.HoldsSeat(sh);
            ui.TextFit(seatLine + (rooted ? " · ROOTED" : ""), x, y, w, held ? Kit.Gilt * 0.9f : Style.Bad, 1);
            y += ui.U(14);
        }

        // ---- Opinion bar ----
        float op = C.OpinionOfYou(ch);
        ui.Text(Regard(op), x, y, OpinionColor(op), 1);
        OpinionBar(new Rectangle(x + ui.U(74), y + ui.U(2), w - ui.U(110), ui.U(5)), op);
        y += ui.U(16);

        // ---- Arms & Kit strip (NH0 / NH1) ----
        var sheet = C.SheetOf(ch);
        ui.Divider(x, y, w, Kit.Gilt * 0.35f); y += ui.U(6);
        ui.Text("ARMS & RETINUE", x, y, Kit.Gilt, 1);
        if (Troops.Has(sheet.Household)) ui.TextR(ui.Fit($"{sheet.HouseholdMen} {Troops.Get(sheet.Household).Name.ToUpperInvariant()}", w - ui.U(100)), b.Right - ui.U(10), y, Style.Dim, 1);
        y += ui.U(13);
        int gs = ui.U(32), gx = x;
        var slots = new[] { (sheet.Weapon, sheet.HoldsHeirloom, sheet.Heirloom), (sheet.Shield, false, ""), (sheet.Body, false, ""), (sheet.Helm, false, "") };
        int pal = Style.PaletteOf(ch.Faction);
        foreach (var (gid, isHeirloom, hname) in slots)
        {
            if (Gear.Find(gid) is not GearDef gd || gd.Free) continue;
            var sq = new Rectangle(gx, y, gs, gs);
            ui.Rect(sq, Color.Black * 0.45f);
            ui.Frame(sq, isHeirloom ? Kit.Gilt : Color.White * 0.16f, ui.U(1));
            ui.GearSprite(gd, Kit.Inset(sq, ui.U(2)), pal);
            if (ui.Hover(sq))
            {
                string title = isHeirloom ? $"{hname.ToUpperInvariant()} (HEIRLOOM)" : gd.Name.ToUpperInvariant();
                hoverLordGear = (sq, title, new[] { isHeirloom ? $"{gd.Name.ToUpperInvariant()} · NAMED" : gd.Slot.ToUpperInvariant(), GearStats(gd, isHeirloom ? 4 : 2) });
            }
            gx += gs + ui.U(6);
        }
        if (sheet.HoldsHeirloom && gx + ui.U(40) < b.Right - ui.U(10))
        {
            ui.TextFit("HEIRLOOM", gx + ui.U(2), y + ui.U(4), b.Right - gx - ui.U(14), Style.Dim, 1);
            ui.TextFit(sheet.Heirloom.ToUpperInvariant(), gx + ui.U(2), y + ui.U(16), b.Right - gx - ui.U(14), Kit.Gilt, 1);
        }
        y += gs + ui.U(8);
        ui.Divider(x, y, w, Color.White * 0.08f); y += ui.U(6);

        void Block(string head, string text, int max)
        {
            if (text == "" || y > b.Bottom - ui.U(74)) return;
            ui.Text(head, x, y, Kit.Gilt, 1); y += ui.U(12);
            foreach (var l in ui.Wrap(Casing.Sentence(text), w).Take(max)) { if (y > b.Bottom - ui.U(62)) break; ui.Text(l, x, y, Style.Text, 1); y += ui.U(12); }
            y += ui.U(4);
        }
        Block("FAMILY", C.FamilyLine(ch) is var fam && fam != "" ? fam.ToUpperInvariant() + "." : "", 2);
        Block("TRAITS", ch.Traits.Count > 0 ? string.Join(", ", ch.Traits).ToUpperInvariant() + "." : "", 1);
        if (ch.WantKnown && ch.Want != "") Block("WANTS", C.WantText(ch).ToUpperInvariant(), 2);
        if (C.KnownSecretsOf(ch).FirstOrDefault() is Secret sec && y + ui.U(36) <= b.Bottom - ui.U(58))
        {
            ui.Text("SECRET", x, y, Style.Bad, 1); y += ui.U(12);
            ui.TextFit(sec.Text, x, y, w, Style.Text, 1); y += ui.U(14);
            if (!sec.Spent)
            {
                int hw = (w - ui.U(6)) / 2;
                if (ui.Button(new Rectangle(x, y, hw, ui.U(18)), "BLACKMAIL")) note = C.BlackmailFavour(sec) ?? "";
                if (ui.Button(new Rectangle(x + hw + ui.U(6), y, hw, ui.U(18)), "EXPOSE")) note = C.ExposeSecret(sec) ?? "";
                y += ui.U(22);
            }
            else { ui.Text("LEVERAGE SPENT.", x, y, Style.Dim, 1); y += ui.U(14); }
        }
        Block("REMEMBERS", string.Join("; ", C.MemoriesOf(ch, C.Me).Take(3).Select(m => $"{m.What.ToUpperInvariant()} ({m.Weight:+0;-0})")), 3);
        var party = ch.PartyId >= 0 ? C.PartyById(ch.PartyId) : null;
        int by = b.Bottom - ui.U(54);
        if (ui.Button(new Rectangle(x, by, w, ui.U(22)), "TALK"))
        {
            if (C.CannotTalk(ch) is string cant) note = cant;
            else { OpenTalk(ch, PanelKind.Characters); return true; }
        }
        if (ui.Button(new Rectangle(x, by + ui.U(26), w, ui.U(22)), "SHOW ON MAP", party is { Down: false, Captive: false }))
        {
            focus = party!.Pos; follow = false; spotMark = party.Pos; questMark = null; panel = PanelKind.None;
            return true;
        }
        if (hoverLordGear is var (hb, ht, hl)) ui.Tooltip(hb.Center.X, hb.Y - ui.U(4), ht, hl);
        return false;
    }

    /// A companion of your household as a card (docs/archive/COMPANY.md C8): his face, calling and level, the company he leads,
    /// where he rose from, what he thinks of you, and what he brings. A click moves him to the next company; hover for the rest.
    void CompanionCard(Character ch, Rectangle b)
    {
        bool hurt = C.S.Hours < ch.WoundedUntil;
        ui.Rect(b, Color.White * 0.04f);
        ui.Frame(b, ui.Hover(b) ? Kit.Gilt : Kit.IronDark, ui.U(1));
        var fb = new Rectangle(b.X + ui.U(6), b.Y + ui.U(6), ui.U(80), Math.Min(b.Height - ui.U(12), ui.U(100))); // a bust is 4:5
        ui.Rect(new Rectangle(fb.X - 1, fb.Y - 1, fb.Width + 2, fb.Height + 2), Kit.GiltDark);
        ui.Face(PortraitPainter.Of(C, ch), fb);
        int tx = fb.Right + ui.U(10), tw = b.Right - tx - ui.U(8), y = b.Y + ui.U(8);
        // Fixed rows (C8 review): name over a rule, then calling, XP, company, where he rose from, abilities, talents; regard at the foot.
        ui.TextFit(ch.Name.ToUpperInvariant(), tx, y, tw - ui.U(70), Kit.Gilt, 1);
        if (hurt || !C.InCamp(ch) || ch.Word != "") ui.TextR(hurt ? "WOUNDED" : ch.PostAt >= 0 ? "KEEPER" : !C.InCamp(ch) ? "AWAY" : "A WORD", b.Right - ui.U(8), y, hurt ? Style.Warn : Kit.Gilt, 1);
        y += ui.U(13);
        ui.Divider(tx, y, tw, Kit.Gilt * 0.5f);
        y += ui.U(6);
        ui.TextFit($"{ch.Calling.ToUpperInvariant()}, LEVEL {ch.Level}. " + (ch.Role != "" ? $"{ch.Role.ToUpperInvariant()}. " : "") + $"AGE {ch.Age}", tx, y, tw, Style.Text, 1);
        y += ui.U(14);
        string xp = ch.Level >= Campaign.MaxCompanionLevel ? "TOP LEVEL" : $"{Campaign.XpToNext(ch)} XP TO LEVEL {ch.Level + 1}";
        ui.TextFit(xp, tx, y, tw, Style.Dim, 1);
        y += ui.U(14);
        string leads = C.Player.Companies.FirstOrDefault(co => co.Id == ch.CompanyId) is CompanyRecord led ? $"LEADS {led.Name.ToUpperInvariant()}" : "LEADS NO COMPANY";
        ui.TextFit(leads, tx, y, tw, Style.Text, 1);
        y += ui.U(14);
        if (C.RoseFrom(ch) is var rose and not "") { ui.TextFit(rose, tx, y, tw, Kit.Mul(Kit.Parchment, 0.85f), 1); y += ui.U(14); }
        int foot = b.Bottom - ui.U(22);
        var gifts = Campaign.GiftsOf(ch).Select(a => Abilities.Get(a).Name.ToUpperInvariant()).ToList();
        if (gifts.Count > 0 && y + ui.U(12) <= foot) { ui.TextFit("ABILITIES: " + string.Join(", ", gifts), tx, y, tw, Kit.Mul(Kit.Parchment, 0.85f), 1); y += ui.U(14); }
        var talents = Campaign.TalentsOf(ch).Select(t => Effects.Get(t).Name.ToUpperInvariant()).Distinct().ToList();
        if (talents.Count > 0 && y + ui.U(12) <= foot) ui.TextFit("BRINGS " + string.Join(", ", talents), tx, y, tw, Style.Dim, 1);
        float op = C.OpinionOfYou(ch);
        ui.Chip(tx, foot, Regard(op), OpinionColor(op), "heart");
        if (ch.Warned) ui.TextR("MAY LEAVE YOU", b.Right - ui.U(8), b.Bottom - ui.U(14), Style.Bad, 1);
        if (ui.Clicked(b)) { OpenCompanion(ch); return; }
        if (ui.Hover(b))
        {
            var why = C.MemoriesOf(ch, C.Me).Take(3).Select(m => $"{m.What.ToUpperInvariant()} ({m.Weight:+0;-0}, DAY {m.Day})").ToList();
            note = "CLICK TO TALK OR GIVE WORK. " + CompanionNote(ch) + (ch.Traits.Count > 0 ? ". " + string.Join(", ", ch.Traits).ToUpperInvariant() : "")
                + $". THINKS {OpinionWord(op)} OF YOU ({op:+0;-0;0})" + (why.Count > 0 ? ": " + string.Join("; ", why) : "");
        }
    }

    /// A companion's sheet in one line (docs/archive/COMPANIONS_MAGIC.md B1-B5): calling and what it does, abilities, talents,
    /// XP to the next level, his story, his sworn brother and his student.
    string CompanionNote(Character ch)
    {
        var parts = ch.Role != "" ? new List<string> { $"{ch.Role.ToUpperInvariant()}: {RoleTextOf(ch.Role)}" } : new List<string>();
        if (Callings.Get(ch.Calling) is CallingDef cd) parts.Add($"{cd.Id.ToUpperInvariant()}: {cd.Line.ToUpperInvariant()}");
        parts.Add("ABILITIES: " + string.Join(", ", Campaign.GiftsOf(ch).Select(a => Abilities.Get(a).Name.ToUpperInvariant())));
        var talents = Campaign.TalentsOf(ch).Select(t => Effects.Get(t).Name.ToUpperInvariant()).Distinct().ToList();
        if (talents.Count > 0) parts.Add("BRINGS: " + string.Join(", ", talents));
        parts.Add(ch.Level >= Campaign.MaxCompanionLevel ? "TOP LEVEL" : $"{Campaign.XpToNext(ch)} XP TO LEVEL {ch.Level + 1}");
        if (ch.Story == 1) parts.Add($"STORY: {Campaign.StoryOf(ch).ToUpperInvariant()} ({ch.StoryWins}/{Campaign.StoryWinsNeeded} WINS)");
        if (ch.Sworn >= 0 && C.CharacterById(ch.Sworn) is Character b) parts.Add($"SWORN BROTHER OF {b.Name.ToUpperInvariant()}");
        if (ch.Warned) parts.Add("MAY LEAVE YOU");
        return string.Join(". ", parts);
    }

    /// A company's story for the party screen: origin, honours, and its last fights.
    static string CompanyNote(CompanyRecord c)
    {
        var parts = new List<string>();
        parts.Add(c.Home != "" ? $"RAISED IN {c.Home.ToUpperInvariant()} ({c.Culture.ToUpperInvariant()})" : "NO HOME");
        parts.Add($"{c.Battles} BATTLES, {c.Kills} KILLS");
        if (c.BattleHonours.Count > 0) parts.Add("BATTLE HONOURS: " + string.Join(", ", c.BattleHonours).ToUpperInvariant());
        if (c.Honours.Count > 0) parts.Add("HONOURS: " + string.Join(", ", c.Honours.Select(h => Honours.Get(h) is HonourDef d ? $"{d.Name.ToUpperInvariant()} ({d.Text.ToUpperInvariant()})" : h)));
        if (c.Traits.Count > 0) parts.Add($"{c.Officer.ToUpperInvariant()}: " + string.Join(", ", c.Traits.Select(t => t.ToUpperInvariant())));
        if (c.Hero != "") parts.Add($"LED BY {c.Hero.ToUpperInvariant()}");
        if (c.Ledger.Count > 0) parts.Add("LAST: " + string.Join("; ", c.Ledger.TakeLast(3).Reverse().Select(l => $"DAY {l.Day} {(l.Won ? "WON" : "LOST")}{(l.Name != "" ? $" AT {l.Name.ToUpperInvariant()}" : "")} VS {l.Foe.ToUpperInvariant()}, {l.Kills} KILLS, {l.Lost} LOST")));
        return string.Join(". ", parts);
    }

    /// A division's post and stance as two buttons side by side (docs/archive/OFFICERS.md OF6): each click steps to the next post, or
    /// the next of the post's stances. True when one was clicked.
    bool PostButtons(DivisionRecord d, Rectangle area, string? arrow, bool captions = false)
    {
        var g = Campaign.GoalOf(d);
        int half = (area.Width - ui.U(4)) * 4 / 7; // the post's names are the longer ("RIGHT WING")
        var pb = new Rectangle(area.X, area.Y, half, area.Height);
        var sb = new Rectangle(area.X + half + ui.U(4), area.Y, area.Width - half - ui.U(4), area.Height);
        int room = pb.Width - ui.U(arrow != null ? 22 : 8), sroom = sb.Width - ui.U(arrow != null ? 22 : 8);
        // Which is which: a caption over each, or the word in the button where it fits.
        string Named(string head, string word) => captions || ui.TW(head + word, 1) > (head == "POST: " ? room : sroom) ? word : head + word;
        if (captions)
        {
            ui.Text("POST", pb.X + ui.U(1), pb.Y - ui.U(9), Style.Text * 0.75f, 1);
            ui.Text("STANCE", sb.X + ui.U(1), sb.Y - ui.U(9), Style.Text * 0.75f, 1);
        }
        bool hit = false;
        if (ui.Button(pb, ui.Fit(Named("POST: ", Goal.Label(g.Post)), room), true, arrow ?? ""))
        {
            var posts = Enum.GetValues<Post>();
            C.SetDivisionPost(d, posts[(Array.IndexOf(posts, g.Post) + 1) % posts.Length]);
            hit = true;
        }
        if (ui.Button(sb, ui.Fit(Named("STANCE: ", Goal.Label(g.Stance)), sroom), true, arrow ?? ""))
        {
            var st = Goal.StancesOf(g.Post);
            C.SetDivisionStance(d, st[(Array.IndexOf(st, g.Stance) + 1) % st.Length]);
            hit = true;
        }
        if (ui.Hover(pb)) note = "HIS POST WHEN THE BATTLE OPENS: THE FRONT, A WING, THE SKIRMISHERS OR THE RESERVE. CLICK FOR THE NEXT.";
        if (ui.Hover(sb)) note = $"HIS STANCE AT THAT POST: HE WILL {g.Describe.ToUpperInvariant()}. CLICK FOR THE NEXT.";
        return hit;
    }

    /// Divisions (docs/archive/COMBAT_OVERHAUL.md 1.5): group companies under a companion or a sergeant, who leads them in battle
    /// by goals and hears your orders late. Companies in no division are your retinue: they obey you at once.
    /// The company picked on the divisions screen (its id), to move with the next click on a division card; -1 for none.
    int divPick = -1;

    /// The divisions screen (docs/archive/PLAYTEST.md PT2f): a card per sergeant (your retinue first) with his temper, command and
    /// starting goal, and his companies as chips. Click a chip, then a card, to move that company there. The last card
    /// makes a new division.
    void DivisionsPanel()
    {
        var divs = C.S.Divisions.ToList();
        // Four cards a row (retinue, up to six divisions and the new card fill two at most); the panel is as tall as its
        // rows of cards (112 + 10 each), the hint and CLOSE.
        int cols = 4, rows = (divs.Count + (divs.Count < Campaign.MaxDivisions ? 2 : 1) + cols - 1) / cols;
        var r = Modal(1000, 46 + rows * 122 + 106, "DIVISIONS");
        int x = r.X + ui.U(20), y = r.Y + ui.U(46), gap = ui.U(10);
        int cw = (r.Width - ui.U(40) - gap * (cols - 1)) / cols;
        int ch = Math.Min(ui.U(320), (r.Height - ui.U(150) - gap * (rows - 1)) / rows);
        if (divPick >= 0 && C.Player.Companies.All(c => c.Id != divPick)) divPick = -1;
        Rectangle Slot(int i) => new(x + i % cols * (cw + gap), y + i / cols * (ch + gap), cw, ch);
        DivisionCard(null, Slot(0), divs);
        for (int i = 0; i < divs.Count; i++) DivisionCard(divs[i], Slot(i + 1), divs);
        if (divs.Count < Campaign.MaxDivisions) NewDivisionCard(Slot(divs.Count + 1));
        // What a click does now, under the cards.
        var picked = C.Player.Companies.FirstOrDefault(c => c.Id == divPick);
        string hint = picked != null ? $"NOW CLICK THE DIVISION {picked.Name.ToUpperInvariant()} SHOULD JOIN."
            : "CLICK A COMPANY, THEN THE DIVISION IT SHOULD JOIN.";
        // Right under the last row of cards, not down by CLOSE.
        ui.TextFitC(hint, r.Center.X, y + rows * (ch + gap) + ui.U(4), r.Width - ui.U(40), picked != null ? Kit.Gilt : Style.Text, 1);
        Note(r);
    }

    /// One division's card (null = your retinue: the companies you lead yourself).
    void DivisionCard(DivisionRecord? d, Rectangle box, List<DivisionRecord> divs)
    {
        var comps = C.Player.Companies.Where(c => d == null ? divs.All(v => v.Id != c.Division) : c.Division == d.Id).ToList();
        bool target = divPick >= 0 && comps.All(c => c.Id != divPick) && ui.Hover(box);
        ui.Rect(box, Color.White * 0.04f);
        ui.Frame(box, target ? Kit.Gilt : Color.White * 0.14f, ui.U(target ? 2 : 1));
        int px = box.X + ui.U(8), py = box.Y + ui.U(8), pw = box.Width - ui.U(16);
        ui.TextFit(d == null ? "YOUR RETINUE" : C.DivisionName(d).ToUpperInvariant(), px, py, pw, Style.Accent, 1);
        py += ui.U(14);
        if (d == null) { ui.Text("YOU LEAD THESE YOURSELF", px, py + ui.U(3), Style.Dim, 1); py += ui.U(18); }
        else
        {
            string temper = C.TemperOf(d).ToUpperInvariant();
            var tb = new Rectangle(px, py, ui.Chip(px, py, temper, Style.Text, temper == "BOLD" ? "fire" : temper == "CAUTIOUS" ? "shield" : "flag"), ui.U(13));
            if (ui.Hover(tb)) note = temper switch { "BOLD" => "BOLD: CHARGES EARLY AND CHASES FAR.", "CAUTIOUS" => "CAUTIOUS: KEEPS A SHORT LEASH AND LETS THE ENEMY COME.", _ => "STEADY: KEEPS FORMATION AND WAITS FOR CONTACT." };
            int cmd = C.CommandOf(d), qx = tb.Right + ui.U(10);
            ui.Text("COMMAND", qx, py + ui.U(3), Style.Dim, 1);
            var pr = new Rectangle(qx + ui.TW("COMMAND ", 1), py + ui.U(3), ui.U(48), ui.U(7));
            ui.Pips(pr, cmd / 6f, Kit.Gilt, 6);
            ui.Text($"{cmd}/6", pr.Right + ui.U(5), py + ui.U(3), Style.Text, 1);
            if (ui.Hover(new Rectangle(qx, py, pr.Right - qx, ui.U(13)))) note = $"COMMAND {cmd} OF 6: HE IS QUICKER TO ACT AND TO HEAR YOUR ORDERS.";
            py += ui.U(20);
        }
        // The companies as chips; a click picks one (and the same click again lets it go).
        bool chipClicked = false;
        int cx = px, cy = py;
        foreach (var c in comps)
        {
            string label = ui.Fit(c.Name.ToUpperInvariant(), pw - ui.U(40)) + $" {c.Men}";
            int w = ui.TW(label, 1) + ui.U(10);
            if (cx + w > box.Right - ui.U(8)) { cx = px; cy += ui.U(17); }
            if (cy + ui.U(13) > box.Bottom - ui.U(30)) break;
            var cr = new Rectangle(cx, cy, w, ui.U(13));
            bool on = c.Id == divPick;
            // Companies are bright chips that light gold under the mouse: things to pick, not labels.
            ui.Chip(cx, cy, label, on || ui.Hover(cr) ? Kit.Gilt : Style.Friendly);
            if (on) ui.Frame(new Rectangle(cr.X - ui.U(1), cr.Y - ui.U(1), cr.Width + ui.U(2), cr.Height + ui.U(2)), Kit.Gilt, ui.U(1));
            if (ui.Clicked(cr)) { divPick = on ? -1 : c.Id; chipClicked = true; note = ""; }
            cx += w + ui.U(5);
        }
        if (comps.Count == 0) ui.Text(d == null ? "NONE. EVERY COMPANY HAS A SERGEANT." : "NO COMPANIES YET.", px, cy, d == null ? Style.Dim : Style.Warn, 1);
        if (d != null)
        {
            if (PostButtons(d, new Rectangle(px, box.Bottom - ui.U(28), pw - ui.U(88), ui.U(20)), null)) chipClicked = true;
            var db = new Rectangle(box.Right - ui.U(80), box.Bottom - ui.U(28), ui.U(72), ui.U(20));
            if (ui.Button(db, "DISBAND")) { C.DisbandDivision(d); chipClicked = true; }
        }
        // A click elsewhere on the card moves the picked company here.
        if (!chipClicked && target && ui.Clicked(box) && C.Player.Companies.FirstOrDefault(c => c.Id == divPick) is CompanyRecord mv)
        {
            note = C.AssignDivision(mv, d?.Id ?? -1) ?? "";
            divPick = -1;
        }
    }

    /// The last card: who could lead a new division, one button each.
    void NewDivisionCard(Rectangle box)
    {
        ui.Rect(box, Color.White * 0.02f);
        ui.Frame(box, Color.White * 0.12f, ui.U(1));
        int px = box.X + ui.U(8), py = box.Y + ui.U(8), pw = box.Width - ui.U(16);
        ui.Text("NEW DIVISION", px, py, Style.Accent, 1);
        py += ui.U(18);
        var leaders = C.DivisionLeaders().ToList();
        if (leaders.Count == 0)
        {
            foreach (var w in ui.Wrap("NOBODY FREE TO LEAD ONE. COMPANIONS AND COMPANY SERGEANTS CAN.", pw)) { ui.Text(w, px, py, Style.Dim, 1); py += ui.U(12); }
            return;
        }
        ui.Text("UNDER:", px, py, Style.Dim, 1);
        py += ui.U(14);
        foreach (var (name, chr, co) in leaders)
        {
            var b = new Rectangle(px, py, pw, ui.U(20));
            if (b.Bottom > box.Bottom - ui.U(6)) break;
            if (ui.Button(b, ui.Fit(name.ToUpperInvariant(), pw - ui.U(10)))) note = C.MakeDivision(chr, co) ?? "";
            if (ui.Hover(b)) note = chr >= 0 ? "A COMPANION: HE GROWS BETTER AT COMMAND WITH EVERY TWO BATTLES." : "A COMPANY SERGEANT: HIS COMMAND GROWS WITH HIS BATTLES (AT MOST 6).";
            py += ui.U(24);
        }
    }
}

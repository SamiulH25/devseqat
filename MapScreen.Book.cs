using Microsoft.Xna.Framework;

namespace Ironfield;

/// MapScreen: the captain's book (docs/UI_REDESIGN.md). The management screens share one full-screen frame with a tab strip,
/// so any of them is one click (or Q / E) from any other.
partial class MapScreen
{
    static readonly (string Label, PanelKind Panel, string Icon, Act Key)[] BookTabs =
    {
        ("COMPANY", PanelKind.Party, "flag", Act.PartyScreen), ("CAPTAIN", PanelKind.Skills, "crown", Act.SkillsScreen),
        ("KIT", PanelKind.Inventory, "anvil", Act.InventoryScreen), ("CAMP", PanelKind.Camp, "fire", Act.CampScreen),
        ("QUESTS", PanelKind.Quests, "scroll", Act.QuestsScreen), ("LORDS", PanelKind.Characters, "helm", Act.LordsScreen),
        ("REALMS", PanelKind.Realm, "tower", Act.RealmScreen), ("MAP", PanelKind.Atlas, "eye", Act.AtlasScreen),
        ("CHRONICLE", PanelKind.Legend, "star", Act.LegendScreen),
    };

    /// The screens drawn in the book's frame (the camp and the legend scroll are painted scenes of their own).
    static bool InBook(PanelKind k) => k is PanelKind.Party or PanelKind.Divisions or PanelKind.Skills or PanelKind.Inventory
        or PanelKind.Quests or PanelKind.Characters or PanelKind.Realm or PanelKind.Atlas;

    /// The tab the open screen belongs to: career, legend, orders and peerage are the captain's pages, the sergeants (V) the company's.
    PanelKind BookTab => panel == PanelKind.Realm && realmTab != 0 ? PanelKind.Skills : panel == PanelKind.Divisions ? PanelKind.Party : panel;

    void OpenTab(PanelKind kind)
    {
        if (kind == PanelKind.Realm) realmTab = 0;
        if (campChar != null) CloseCompanion();
        if (from == PanelKind.Party) from = PanelKind.None; // Esc closes the book; only a place is gone back to
        panel = kind; note = "";
    }

    /// The tab strip, the purse and the one way out on its right, and Q / E to leaf through.
    void BookStrip()
    {
        int y = ui.U(6), h = ui.U(30), x = ui.U(8), tw = ui.U(97);
        ui.Rect(new Rectangle(0, 0, ui.W, ui.U(42)), Kit.IronDark);
        foreach (var (label, kind, icon, key) in BookTabs)
        {
            var r = new Rectangle(x, y, tw, h);
            bool on = BookTab == kind;
            if (ui.Button(r, "", true, "", on) && panel != kind) OpenTab(kind);
            ui.Icon(icon, r.X + ui.U(5), r.Y + ui.U(11), on ? Kit.Gilt : Style.Dim, 1);
            ui.TextFit(label, r.X + ui.U(16), r.Y + ui.U(11), tw - ui.U(18), on ? Color.White : Style.Text, 1);
            ui.TextR(ctl.First(key), r.Right - ui.U(4), r.Y + ui.U(2), Style.Dim * 0.8f, 1);
            x += tw + ui.U(2);
        }
        var shut = new Rectangle(ui.W - ui.U(62), y, ui.U(54), h);
        if (ui.Button(shut, "X  ESC")) { renaming = null; disbandConfirm = null; panel = CameFrom(panel); return; }
        int men = C.Player.Men, limit = Rules.MenLimit(C.Captain);
        int px = x + ui.U(10);
        void Part(string icon, string text, Color c)
        {
            if (px + ui.U(11) + ui.TW(text, 1) > shut.X - ui.U(4)) return;
            ui.Icon(icon, px, y + ui.U(11), c, 1);
            ui.Text(text, px + ui.U(11), y + ui.U(11), c, 1);
            px += ui.U(20) + ui.TW(text, 1);
        }
        Part("coin", $"{C.S.Gold:0}", Kit.Gilt);
        Part("helm", $"{men}/{limit}", men > limit ? Style.Bad : Style.Text);
        Part("bread", $"{C.Player.Food:0}D", C.Player.Food < 4 ? Style.Warn : Style.Text);
        if (renaming != null || saves.Typing) return;
        int step = ctl.Pressed(Act.RotateRight) ? 1 : ctl.Pressed(Act.RotateLeft) ? -1 : 0;
        if (step == 0) return;
        int i = Array.FindIndex(BookTabs, t => t.Panel == BookTab);
        if (i >= 0) OpenTab(BookTabs[(i + step + BookTabs.Length) % BookTabs.Length].Panel);
    }

    /// The captain's own pages, as a row under the book's tabs.
    void CaptainPages(Rectangle r)
    {
        var pages = new[] { "THE SHEET", "CAREER", "THE LEGEND", "ORDERS", "PEERAGE", "COURT" };
        int now = panel == PanelKind.Skills ? 0 : realmTab;
        int pick = ui.Tabs(new Rectangle(r.X + ui.U(20), r.Y + ui.U(8), ui.U(760), ui.U(22)), pages, now);
        if (pick < 0 || pick == now) return;
        if (pick == 0) panel = PanelKind.Skills; else { realmTab = pick; panel = PanelKind.Realm; }
        note = "";
    }
}

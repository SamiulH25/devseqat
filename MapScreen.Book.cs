using Microsoft.Xna.Framework;

namespace Ironfield;

/// MapScreen: the captain's book (docs/UI_REDESIGN.md). The management screens share one full-screen frame with a tab strip,
/// so any of them is one click (or Q / E) from any other.
partial class MapScreen
{
    static readonly (string Label, PanelKind Panel)[] BookTabs =
    {
        ("COMPANY", PanelKind.Party), ("SERGEANTS", PanelKind.Divisions), ("CAPTAIN", PanelKind.Skills), ("KIT", PanelKind.Inventory),
        ("CAMP", PanelKind.Camp), ("QUESTS", PanelKind.Quests), ("LORDS", PanelKind.Characters), ("REALMS", PanelKind.Realm),
        ("MAP", PanelKind.Atlas), ("SCROLL", PanelKind.Legend),
    };

    /// The screens drawn in the book's frame (the camp and the legend scroll are painted scenes of their own).
    static bool InBook(PanelKind k) => k is PanelKind.Party or PanelKind.Divisions or PanelKind.Skills or PanelKind.Inventory
        or PanelKind.Quests or PanelKind.Characters or PanelKind.Realm or PanelKind.Atlas;

    /// The tab the open screen belongs to: career, legend, orders and peerage are the captain's pages.
    PanelKind BookTab => panel == PanelKind.Realm && realmTab != 0 ? PanelKind.Skills : panel;

    void OpenTab(PanelKind kind)
    {
        if (kind == PanelKind.Realm) realmTab = 0;
        if (campChar != null) CloseCompanion();
        if (from == PanelKind.Party) from = PanelKind.None; // Esc closes the book; only a place is gone back to
        panel = kind; note = "";
    }

    /// The tab strip, the purse on its right, and Q / E to leaf through.
    void BookStrip()
    {
        int y = ui.U(6), h = ui.U(30), x = ui.U(8), tw = ui.U(92);
        ui.Rect(new Rectangle(0, 0, ui.W, ui.U(42)), Kit.IronDark);
        foreach (var (label, kind) in BookTabs)
        {
            if (ui.Button(new Rectangle(x, y, tw, h), label, true, "", BookTab == kind) && BookTab != kind) OpenTab(kind);
            x += tw + ui.U(3);
        }
        string purse = $"{C.S.Gold:0} CROWNS   {C.Player.Men} / {Rules.MenLimit(C.Captain)} MEN   {C.Player.Food:0} DAYS FOOD";
        ui.TextFit(purse, x + ui.U(12), y + ui.U(11), ui.W - x - ui.U(20), Style.Text, 1);
        if (renaming != null || saves.Typing) return;
        int step = ctl.Pressed(Act.RotateRight) ? 1 : ctl.Pressed(Act.RotateLeft) ? -1 : 0;
        if (step == 0) return;
        int i = Array.FindIndex(BookTabs, t => t.Panel == BookTab);
        if (i >= 0) OpenTab(BookTabs[(i + step + BookTabs.Length) % BookTabs.Length].Panel);
    }

    /// The captain's own pages, as a row under the book's tabs.
    void CaptainPages(Rectangle r)
    {
        var pages = new[] { "THE SHEET", "CAREER", "THE LEGEND", "ORDERS", "PEERAGE" };
        int now = panel == PanelKind.Skills ? 0 : realmTab;
        int pick = ui.Tabs(new Rectangle(r.X + ui.U(20), r.Y + ui.U(8), ui.U(650), ui.U(22)), pages, now);
        if (pick < 0 || pick == now) return;
        if (pick == 0) panel = PanelKind.Skills; else { realmTab = pick; panel = PanelKind.Realm; }
        note = "";
    }
}

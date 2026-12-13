using Microsoft.Xna.Framework;

namespace Ironfield;

/// MapScreen: the knight orders (Licences.cs): THE ORDERS tab on the realm screen (R) and the CHAPTER tab on an order's chapter
/// town (the trial, rising, renewing, brothers and an army).
partial class MapScreen
{
    /// Every order: its patron, chapter, creed and troops, and where you stand with it.
    void OrdersTab(Rectangle a)
    {
        int x = a.X + ui.U(4), w = a.Width - ui.U(8), y = a.Y;
        ui.Text("LICENCES", x, y, Kit.Gilt, 2);
        y += ui.U(20);
        ui.Text(ui.Fit($"TAKE AN ORDER'S JOB AT ITS CHAPTER HOUSE. {Campaign.LicenceJobs[1]} JOBS EARN ITS TRIAL; THE LICENCE COSTS {Campaign.LicenceFee} CROWNS.", w), x, y, Style.Dim, 1);
        y += ui.U(26);
        foreach (var o in C.S.Orders)
        {
            if (y > a.Bottom - ui.U(56)) break;
            var def = KnightOrders.Get(o.Id);
            var row = new Rectangle(x - ui.U(4), y - ui.U(3), w + ui.U(8), ui.U(54));
            ui.Rect(row, o.Licence > 0 ? Kit.Gilt * 0.12f : Color.White * 0.04f);
            ui.Shield(new Rectangle(x, y, ui.U(28), ui.U(34)), C.ArmsOf(o));
            int tx = x + ui.U(38);
            string patron = C.FactionNames[o.Patron].ToUpperInvariant();
            if (!patron.StartsWith("THE ")) patron = "THE " + patron;
            string where = o.Gone ? "GONE" : $"FOR {patron}, CHAPTER AT {C.SettlementById(o.Chapter)?.Name.ToUpperInvariant() ?? "NOWHERE"}";
            ui.Text(def.Name.ToUpperInvariant(), tx, y, Style.Text, 1);
            ui.Text(ui.Fit(where, w / 2), tx + ui.TW(def.Name.ToUpperInvariant(), 1) + ui.U(10), y, Style.Dim, 1);
            ui.TextR(LicenceLine(o), x + w, y, C.Privilege(o) > 0 ? Style.Ok : o.Licence > 0 ? Style.Warn : Style.Dim, 1);
            ui.Text(ui.Fit(def.Creed.ToUpperInvariant(), w - ui.U(40)), tx, y + ui.U(14), Kit.Parchment, 1);
            string hunts = def.Hunts == "" ? "" : $"HUNTS {def.Hunts.ToUpperInvariant()}   ";
            string brothers = string.Join(", ", def.Troops.Select(t => Troops.Get(t).Name.ToUpperInvariant()));
            ui.Text(ui.Fit($"{hunts}TROOPS: {brothers}", w - ui.U(40)), tx, y + ui.U(28), Style.Dim, 1);
            y += ui.U(60);
        }
    }

    string LicenceLine(OrderState o) => o.Licence == 0 ? $"{o.Jobs} OF {Campaign.LicenceJobs[1]} JOBS"
        : $"{Campaign.LicenceRanks[o.Licence].ToUpperInvariant()}, {o.Jobs} JOBS{(C.Suspended(o) ? " (SUSPENDED: WAR)" : C.Lapsed(o) ? " (LAPSED)" : "")}";

    static string VowWord(string vow) => vow switch
    {
        "no_rob" => "NEVER ROB THE ROAD",
        "no_slaves" => "NEVER SELL PRISONERS",
        "no_auto" => "MEET EVERY FOE IN PERSON",
        "no_desert" => "NEVER FLEE A BATTLE",
        "contract" => "NEVER FAIL A CONTRACT",
        "no_craft" => "NO CRAFT",
        _ => vow.ToUpperInvariant(),
    };

    /// An order's chapter house: seek its trial, or (licensed) rise, renew, take brothers, ask for an army.
    void ChapterTab(Settlement s, Rectangle body)
    {
        var o = C.ChapterAt(s)!;
        var def = KnightOrders.Get(o.Id);
        int x = body.X, y = body.Y, w = body.Width;
        ui.Text($"CHAPTER HOUSE: {def.Name.ToUpperInvariant()}", x, y, Kit.Gilt, 2);
        y += ui.U(22);
        ui.Text(ui.Fit(def.Text.ToUpperInvariant(), w), x, y, Style.Dim, 1);
        y += ui.U(14);
        ui.Text(ui.Fit(def.Creed.ToUpperInvariant(), w), x, y, Kit.Parchment, 1);
        y += ui.U(14);
        string gm = C.CharacterById(o.GrandMaster) is Character g && !g.Dead ? g.Name.Replace("Grand Master ", "").ToUpperInvariant() : "NONE";
        ui.Text(ui.Fit($"GRAND MASTER: {gm}.   {LicenceLine(o)}.", w), x, y, Style.Dim, 1);
        y += ui.U(26);
        var bw = ui.U(250);
        bool Row(string text, string button, string? why, string tip = "")
        {
            ui.Text(ui.Fit(why ?? text, w - bw - ui.U(12)), x, y + ui.U(8), why == null ? Style.Text : Style.Dim, 1);
            bool hit = ui.Button(new Rectangle(x + w - bw, y, bw, ui.U(28)), button, why == null, tip);
            y += ui.U(36);
            return hit;
        }
        var job = C.JobFor(o.Id);
        if (Row($"THEIR WORK: {Campaign.JobKind(o.Id)}.", "TAKE THEIR JOB", C.CannotTakeJob(o.Id), job == null ? "" : "TAKEN"))
            note = C.TakeJob(o.Id) ?? "THE JOB IS YOURS (QUESTS)";
        if (o.Id == "lantern" && Row($"HIRE ONE OF THEIR ARMIES FOR {Campaign.HireDays} DAYS.", "HIRE AN ARMY", C.CannotHireLanterns(), $"{Campaign.HireFee} CROWNS"))
            note = C.HireLanterns() ?? "AN ARMY IS ON ITS WAY";
        if (o.Id == "sky" && Row($"WORD OF EVERY ARMY AND BEAST FOR {Campaign.WordDays} DAYS.", "BUY THEIR WORD", C.CannotBuyWord(), $"{Campaign.WordFee} CROWNS"))
            note = C.BuyWord() ?? "THEIR RIDERS WILL SEND WORD";
        if (o.Id == "lily") { ui.Text("YOUR WOUNDED MEND FASTER WHILE ONE OF THEIR ARMIES IS NEAR.", x, y, Kit.Parchment, 1); y += ui.U(20); }
        if (o.Id == "wolf") { ui.Text("BRING DOWN A BEAST NEAR THEIR HUNTERS AND THEY PAY A SHARE.", x, y, Kit.Parchment, 1); y += ui.U(20); }
        if (o.Licence == 0)
        {
            if (Row($"WIN THE DUEL IN THE YARD AND PAY {Campaign.LicenceFee} CROWNS FOR THE LICENCE.", "SEEK THE TRIAL", C.CannotSeekTrial(o.Id)))
            {
                C.TrialPending = o.Id;
                panel = PanelKind.None;
            }
            return;
        }
        int next = Math.Min(o.Licence + 1, Campaign.LicenceRanks.Length - 1);
        if (Row($"RISE TO {Campaign.LicenceRanks[next].ToUpperInvariant()}.", "RISE A RANK", C.CannotRise(o.Id)))
            note = C.Rise(o.Id) ?? $"YOU ARE {Campaign.LicenceRanks[o.Licence].ToUpperInvariant()}";
        double days = Math.Max(0, (o.PaidUntil - C.S.Hours) / 24);
        if (Row($"PAID FOR {days:0} MORE DAYS.", "RENEW A YEAR", null, $"{Campaign.RenewFee} CROWNS"))
            note = C.Renew(o.Id) ?? "YOUR LICENCE IS RENEWED";
        string troop = C.BrotherTroop(o);
        if (Row($"{C.BrotherMen} {Troops.Get(troop).Name.ToUpperInvariant()} RIDE WITH YOU (ONCE A WEEK).", "TAKE BROTHERS", C.Privilege(o) > 0 ? null : "YOUR LICENCE IS NOT IN FORCE", $"{C.BrothersPrice(o)} CROWNS"))
            note = C.RecruitBrothers(s) ?? "THE BROTHERS JOIN YOU";
        if (Row($"AN ARMY OF THE ORDER RIDES WITH YOU FOR {Campaign.AidDays} DAYS.", "ASK FOR AN ARMY", C.CannotRequestAid(o.Id)))
            note = C.RequestAid(o.Id) ?? "AN ARMY IS ON ITS WAY";
    }
}

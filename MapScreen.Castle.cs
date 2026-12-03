using Microsoft.Xna.Framework;

namespace Ironfield;

/// MapScreen: the castle's MUSTER tab (docs/archive/HOLDS.md HD2): the demesne's recruits pooled, the stables, the granary and the yard.
partial class MapScreen
{
    void MusterTab(Settlement s, Rectangle body)
    {
        var B = Balance.Get();
        string? why = C.CannotMuster(s);
        var villages = C.Demesne(s).ToList();
        int pool = C.MusterRecruits(s);
        var levy = Troops.Get(villages.Count > 0 ? C.RecruitTroopFor(villages.MaxBy(v => v.Recruits)!) : Factions.Root(s.Culture));
        int gap = ui.U(10), cw = (body.Width - gap * 2) / 3, ch = ui.U(100);
        var offer = new Rectangle(body.X, body.Y, body.Width, body.Height - ch - gap);
        TroopOffer(s, offer, levy, Style.PaletteOf(s.Faction), $"{villages.Count} VILLAGE{(villages.Count == 1 ? "" : "S")}", pool, n => C.MusterCost(s, n),
            new[] { "THE MEN OF ALL ITS VILLAGES, IN ONE PLACE", $"THE CASTELLAN TAKES {(B.MusterMarkup - 1) * 100:0}% ON TOP" }, why, n => C.Muster(s, n), $"muster{s.Id}");
        int cy = offer.Bottom + gap;
        Rectangle Col(int i) => new(body.X + i * (cw + gap), cy, cw, ch);

        // Stables: remounts bred at the castle (buy or sell).
        var k = Card(Col(0), s.Horses > 0 ? Kit.Gilt : null, true);
        ui.Text("STABLES", k.X, k.Y, Kit.Gilt, 1);
        Stat(k.X, k.Y + ui.U(16), "horse", $"{s.Horses}", "HORSES", s.Horses > 0 ? Style.Text : Style.Dim);
        Price(k.X, k.Y + ui.U(46), C.HorsePrice, "EACH");
        int bw = (k.Width - ui.U(6)) / 2;
        int bw3 = (k.Width - ui.U(8)) / 3;
        if (ui.Button(new Rectangle(k.X, k.Bottom - ui.U(24), bw3, ui.U(24)), "BUY 1", why == null && s.Horses > 0))
            note = C.BuyHorses(s, 1) ?? $"BOUGHT. {s.Horses} LEFT";
        if (ui.Button(new Rectangle(k.X + bw3 + ui.U(4), k.Bottom - ui.U(24), bw3, ui.U(24)), "BUY 5", why == null && s.Horses > 0))
            note = C.BuyHorses(s, 5) ?? $"BOUGHT. {s.Horses} LEFT";
        if (ui.Button(new Rectangle(k.X + (bw3 + ui.U(4)) * 2, k.Bottom - ui.U(24), k.Width - (bw3 + ui.U(4)) * 2, ui.U(24)), "SELL 1", C.CannotSellHorses(s, 1) == null))
            note = C.SellHorses(s, 1) ?? $"SOLD FOR {C.HorseSellPrice}C";

        // Granary: food from the castle's stores, fed by its villages.
        int spare = C.GranaryDays(s);
        k = Card(Col(1), spare > 0 ? Kit.Gilt : null, true);
        ui.Text("GRANARY", k.X, k.Y, Kit.Gilt, 1);
        Stat(k.X, k.Y + ui.U(16), "bread", $"{spare}", "DAYS TO SPARE", spare > 0 ? Style.Text : Style.Dim);
        ui.TextFit($"YOU HAVE {C.Player.Food:0} DAYS", k.X, k.Y + ui.U(48), k.Width, Style.Dim, 1);
        foreach (var (days, i) in new[] { (3, 0), (7, 1) })
        {
            int price = C.GranaryPrice(Math.Min(days, Math.Max(1, spare)));
            if (ui.Button(new Rectangle(k.X + i * (bw + ui.U(6)), k.Bottom - ui.U(24), bw, ui.U(24)), $"+{days} DAYS", why == null && spare > 0 && C.S.Gold >= price, $"{price}"))
                note = C.BuyFromGranary(s, days) ?? "BOUGHT";
        }

        // The yard: promotion past the camp's tier.
        int ready = C.Player.Companies.Sum(c => c.Stacks.Where(st => st.Type.UpgradesTo.Any(t => C.CanTrainHere(C.Player, t))).Sum(st => st.Ready));
        k = Card(Col(2), ready > 0 ? Kit.Gilt : null, true);
        ui.Text("THE YARD", k.X, k.Y, Kit.Gilt, 1);
        Stat(k.X, k.Y + ui.U(16), "up", $"TIER {Style.Numerals[Math.Clamp(B.CastleYardTier, 1, 7)]}", "TRAINS UP TO", Style.Text);
        ui.TextFit($"{ready} MEN READY HERE", k.X, k.Y + ui.U(48), k.Width, ready > 0 ? Kit.Gilt : Style.Dim, 1);
        if (ui.Button(new Rectangle(k.X, k.Bottom - ui.U(24), k.Width, ui.U(24)), "TO THE YARD", why == null, "", ready > 0)) { tab = "TRAIN"; note = ""; }
    }
}

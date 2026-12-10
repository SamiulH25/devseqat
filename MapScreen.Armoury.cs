using Microsoft.Xna.Framework;

namespace Ironfield;

/// MapScreen: the armourer & smith in a town or castle: left pane shows this week's stocked gear (scrollable, by slot);
/// right pane shows every piece you own (including duplicates) to wear, carry second, name, mend, improve, mark, or sell.
partial class MapScreen
{
    int gearSlot, bladeName, armBuyScroll, armOwnScroll;
    GearItem? armPicked;
    string armPickedFree = "";
    static readonly string[] GearTabs = { "ALL", "WEAPONS", "SHIELDS", "ARMOUR", "HELMS", "YOUR HORSE" };

    void ArmourerWell(Settlement s, Rectangle c)
    {
        C.EnsureMarketStock(s);
        if (ui.WordTabs(c.X + ui.U(2), c.Y, GearTabs, gearSlot) is int t and >= 0)
        {
            gearSlot = t; armBuyScroll = 0; armOwnScroll = 0;
        }
        string? slotFilter = gearSlot == 0 ? null : Gear.Slots[gearSlot - 1];

        int footH = ui.U(18), smithH = ui.U(56), gap = ui.U(10);
        int top = c.Y + ui.U(24);
        var smith = C.Smithy();
        int paneH = c.Bottom - top - footH - (smith != null ? smithH + ui.U(6) : ui.U(4));
        int half = (c.Width - gap) / 2;

        var left = Well(new Rectangle(c.X, top, half, paneH), "ARMOURER'S STOCK", Kit.Gilt);
        var right = Well(new Rectangle(c.X + half + gap, top, c.Width - half - gap, paneH), "YOUR GEAR & BAGGAGE", Kit.Gilt);

        ArmourerBuyPane(s, left, slotFilter);
        ArmourerOwnPane(s, right, slotFilter);

        if (smith != null)
        {
            var sr = new Rectangle(c.X, top + paneH + ui.U(4), c.Width, smithH);
            ArmourerSmithBar(smith, sr);
        }
        Baggage(new Rectangle(c.X, c.Bottom - footH + ui.U(2), c.Width, footH - ui.U(2)));
    }

    void ArmourerBuyPane(Settlement s, Rectangle c, string? slotFilter)
    {
        var stock = C.MarketGearStock(s)
            .Where(i => Gear.Find(i.Def) is GearDef g && (slotFilter == null || g.Slot == slotFilter))
            .OrderBy(i => Array.IndexOf(Gear.Slots, Gear.Get(i.Def).Slot))
            .ThenBy(i => Gear.Get(i.Def).Cost).ThenBy(i => i.Def).ThenBy(i => i.Tier).ToList();

        int rh = ui.U(44), barH = ui.U(18);
        int listH = c.Height - barH - ui.U(2);
        int vis = Math.Max(1, listH / rh);
        int maxScroll = Math.Max(0, stock.Count - vis);
        var area = new Rectangle(c.X, c.Y, c.Width, listH);
        int wheel = ms.ScrollWheelValue - pms.ScrollWheelValue;
        if (wheel != 0 && ui.Hover(area)) armBuyScroll = Math.Clamp(armBuyScroll - Math.Sign(wheel), 0, maxScroll);
        armBuyScroll = Math.Clamp(armBuyScroll, 0, maxScroll);

        if (stock.Count == 0)
            ui.TextFit("NOTHING OF THIS KIND FOR SALE HERE THIS WEEK.", c.X + ui.U(2), c.Y + ui.U(8), c.Width - ui.U(4), Style.Dim, 1);

        int y = c.Y;
        for (int i = armBuyScroll; i < stock.Count && i < armBuyScroll + vis; i++)
        {
            ArmourerStockRow(s, stock[i], new Rectangle(c.X, y, c.Width, rh - ui.U(3)));
            y += rh;
        }
        MarketScrollBar(new Rectangle(c.X, c.Bottom - barH, c.Width, barH), ref armBuyScroll, maxScroll, $"{stock.Count} FOR SALE");
    }

    void ArmourerStockRow(Settlement s, GearItem item, Rectangle r)
    {
        var g = Gear.Get(item.Def);
        TownRow(r);
        var qcol = MakeColour(item.Quality);
        int sSize = r.Height - ui.U(6);
        var sbox = new Rectangle(r.X + ui.U(3), r.Y + ui.U(3), sSize, sSize);
        ui.Rect(sbox, Color.Black * 0.45f);
        ui.Frame(sbox, Kit.Mul(qcol, 0.6f), ui.U(1));
        ui.GearSprite(g, Kit.Inset(sbox, ui.U(2)), C.PlayerPalette);

        int bw = ui.U(60), bx = r.Right - ui.U(3) - bw, tx = sbox.Right + ui.U(6);
        int tier = Campaign.TierOf(g, item);
        int cost = Campaign.PriceOf(g, item.Quality, item.Marks.Count, tier);
        string? why = C.CannotBuyMarketGear(s, item);
        string? cantUse = C.CannotUse(g, tier);
        string priceTag = $"{cost}C";
        int pw = ui.TW(priceTag, 1) + ui.U(8);
        int tw = bx - pw - tx - ui.U(4);

        string title = Campaign.ItemName(item, g).ToUpperInvariant() + (item.Marks.Count > 0 ? " *" : "");
        ui.TextFit(title, tx, r.Y + ui.U(5), tw, qcol, 1);
        ui.TextR(priceTag, bx - ui.U(6), r.Y + ui.U(5), why == null ? Kit.Gilt : Style.Warn, 1);

        string stats = GearStats(g, tier);
        StatColumns(g, "", tx, r.Y + ui.U(17), bx - tx - ui.U(6), tier);
        // Against what you wear: better in green, worse in red.
        int dx = tx;
        foreach (var (text, better) in Compare(g, tier))
        {
            if (dx + ui.TW(text, 1) > bx - ui.U(6)) break;
            ui.Text(text, dx, r.Y + ui.U(29), better ? Style.Ok : Style.Bad, 1);
            dx += ui.TW(text, 1) + ui.U(10);
        }

        if (ui.Button(new Rectangle(bx, r.Center.Y - ui.U(10), bw, ui.U(20)), "BUY", why == null))
            note = C.BuyMarketGear(s, item, equipNow: cantUse == null) ?? (cantUse == null ? $"YOU WEAR THE {Campaign.ItemName(item, g).ToUpperInvariant()}" : $"PUT {Campaign.ItemName(item, g).ToUpperInvariant()} IN BAGGAGE");

        if (ui.Hover(r))
        {
            var lines = new List<string> { stats, $"PRICE: {cost} CROWNS." };
            var cmp = Compare(g, tier);
            if (cmp.Count > 0) lines.Add(string.Join("  ", cmp.Select(x => x.Text)) + " AGAINST WORN");
            foreach (var m in item.Marks.Where(Effects.Has).Select(Effects.Get))
                lines.AddRange(ui.Wrap($"{m.Name.ToUpperInvariant()}: {m.Line.ToUpperInvariant()}", ui.U(210)));
            if (why != null) lines.Add(why);
            else if (cantUse != null) lines.Add($"{cantUse} TO WEAR (CAN STILL BUY INTO BAGGAGE)");
            ui.Tooltip(r.Center.X, r.Y - ui.U(2), Campaign.ItemName(item, g).ToUpperInvariant(), lines.ToArray());
        }
    }

    void ArmourerOwnPane(Settlement s, Rectangle c, string? slotFilter)
    {
        var list = new List<(GearDef Gear, GearItem? Item)>();
        var inBagDefs = new HashSet<string>();
        foreach (var i in C.Captain.Baggage)
        {
            if (Gear.Find(i.Def) is not GearDef g || g.Look == "none") continue;
            inBagDefs.Add(g.Id);
            if (slotFilter == null || g.Slot == slotFilter) list.Add((g, i));
        }
        foreach (var g in Gear.All.Where(g => g.Free && g.Look != "none" && g.Id != "on_foot" && !inBagDefs.Contains(g.Id)))
            if (slotFilter == null || g.Slot == slotFilter) list.Add((g, null));

        list = list.OrderByDescending(x => x.Item != null && Campaign.IsWorn(C.Captain, x.Item) ? 2 : x.Item == null && C.Wears(x.Gear.Id) ? 1 : 0)
            .ThenBy(x => Array.IndexOf(Gear.Slots, x.Gear.Slot))
            .ThenByDescending(x => x.Gear.Cost).ToList();

        int rh = ui.U(44), barH = ui.U(18);
        int listH = c.Height - barH - ui.U(2);
        int vis = Math.Max(1, listH / rh);
        int maxScroll = Math.Max(0, list.Count - vis);
        var area = new Rectangle(c.X, c.Y, c.Width, listH);
        int wheel = ms.ScrollWheelValue - pms.ScrollWheelValue;
        if (wheel != 0 && ui.Hover(area)) armOwnScroll = Math.Clamp(armOwnScroll - Math.Sign(wheel), 0, maxScroll);
        armOwnScroll = Math.Clamp(armOwnScroll, 0, maxScroll);

        int y = c.Y;
        for (int i = armOwnScroll; i < list.Count && i < armOwnScroll + vis; i++)
        {
            var (g, item) = list[i];
            ArmourerOwnRow(s, g, item, new Rectangle(c.X, y, c.Width, rh - ui.U(3)));
            y += rh;
        }
        MarketScrollBar(new Rectangle(c.X, c.Bottom - barH, c.Width, barH), ref armOwnScroll, maxScroll, $"{list.Count} OWNED . CLICK TO SMITH");
    }

    void ArmourerOwnRow(Settlement s, GearDef g, GearItem? item, Rectangle r)
    {
        string wornSlot = item != null ? Campaign.WornSlotOf(C.Captain, item)
            : (C.Wears(g.Id) && Campaign.ItemOf(C.Captain, g.Id) == null ? (C.Captain.Kit.Weapon == g.Id ? "weapon" : C.Captain.Kit.Side == g.Id ? "side" : g.Slot) : "");
        bool main = wornSlot == "weapon" || (g.Slot != "weapon" && wornSlot != "");
        bool second = wornSlot == "side";
        bool picked = item != null ? armPicked == item : armPicked == null && armPickedFree == g.Id;

        ui.Rect(r, picked ? Kit.Mul(Kit.Gilt, 0.2f) : Color.White * (ui.Hover(r) ? 0.07f : 0.03f));
        if (picked) ui.Frame(r, Kit.Mul(Kit.Gilt, 0.65f), ui.U(1));

        var make = item?.Quality ?? ItemQuality.Plain;
        var col = main || second ? Kit.Gilt : MakeColour(make);
        int sSize = r.Height - ui.U(6);
        var sbox = new Rectangle(r.X + ui.U(3), r.Y + ui.U(3), sSize, sSize);
        ui.Rect(sbox, Color.Black * 0.45f);
        ui.Frame(sbox, item is { Battered: true } ? Style.Bad : Kit.Mul(col, 0.6f), ui.U(1));
        ui.GearSprite(g, Kit.Inset(sbox, ui.U(2)), C.PlayerPalette);

        int tx = sbox.Right + ui.U(6), by = r.Center.Y - ui.U(10), bh = ui.U(20);
        int bx = r.Right - ui.U(3);
        Rectangle B(int w) { bx -= w; var b = new Rectangle(bx, by, w, bh); bx -= ui.U(3); return b; }

        if (item != null && Campaign.MayName(item))
        {
            string offer = Campaign.BladeNames[bladeName % Campaign.BladeNames.Length];
            if (ui.Button(B(ui.U(44)), "NEXT")) bladeName++;
            if (ui.Button(B(ui.U(48)), "NAME")) note = C.NameItem(item, offer) ?? $"IT IS {offer.ToUpperInvariant()} NOW";
            ui.TextFit($"{Campaign.ItemName(item, g).ToUpperInvariant()} -> {offer.ToUpperInvariant()}?", tx, r.Y + ui.U(5), bx - tx - ui.U(4), Kit.Gilt, 1);
            ui.TextFit($"{item.Kills} KILLS . EARNED A NAME", tx, r.Y + ui.U(18), bx - tx - ui.U(4), Style.Dim, 1);
            return;
        }

        string? cant = C.CannotUse(g, Campaign.TierOf(g, item));
        int sells = Campaign.SellPrice(g, item);
        if (second && ui.Button(B(ui.U(44)), "OFF")) C.ClearSide();
        if (!main && !second && item != null)
        {
            var sb = B(ui.U(58));
            if (ui.Button(sb, $"SELL {sells}"))
            {
                if (armPicked == item) armPicked = null;
                note = C.SellGearAt(s, item) ?? $"SOLD FOR {sells} CROWNS";
                return;
            }
            if (ui.Hover(sb)) ui.Tooltip(sb.Center.X, sb.Y - ui.U(2), "SELL", new[] { $"PAYS {sells} CROWNS." });
        }
        if (g.Slot == "weapon" && !second && !main && ui.Button(B(ui.U(34)), "2ND", cant == null))
            note = (item != null ? C.EquipItem(item, side: true) : C.Equip(g.Id, side: true)) ?? "";
        if (!main && ui.Button(B(ui.U(44)), "WEAR", cant == null))
            note = (item != null ? C.EquipItem(item) : C.Equip(g.Id)) ?? "";
        if (main && wornSlot != "weapon" && !g.Free && ui.Button(B(ui.U(44)), "OFF"))
            note = C.TakeOff(wornSlot) ?? "TAKEN OFF";

        int tw = bx - tx - ui.U(4);
        string state = main ? (g.Slot == "weapon" ? " . HAND" : " . WORN") : second ? " . 2ND" : "";
        string title = Campaign.ItemName(item, g).ToUpperInvariant() + state + (item is { Battered: true } ? " !" : item is { Marks.Count: > 0 } ? " *" : "");
        ui.TextFit(title, tx, r.Y + ui.U(5), tw, item is { Battered: true } ? Style.Bad : col, 1);
        StatColumns(g, item is { Kills: > 0 } ? $"{item.Kills}K" : "", tx, r.Y + ui.U(18), tw, Campaign.TierOf(g, item));

        var clickZone = new Rectangle(r.X, r.Y, Math.Max(ui.U(40), bx - r.X), r.Height);
        if (ui.Clicked(clickZone)) { armPicked = item; armPickedFree = item == null ? g.Id : ""; }
        if (ui.Hover(clickZone))
        {
            var lines = new List<string> { GearStats(g, Campaign.TierOf(g, item)) };
            if (item is { Battered: true }) lines.Add("BATTERED: FIGHTS ONE MAKE LOWER UNTIL MENDED.");
            if (item != null)
                foreach (var m in item.Marks.Where(Effects.Has).Select(Effects.Get))
                    lines.AddRange(ui.Wrap($"{m.Name.ToUpperInvariant()}: {m.Line.ToUpperInvariant()}", ui.U(210)));
            if (item is { From.Length: > 0 }) lines.AddRange(ui.Wrap(item.From.ToUpperInvariant() + (item.Battles > 0 ? $". {item.Battles} BATTLES." : "."), ui.U(210)));
            lines.Add("CLICK TO SELECT FOR THE SMITH BELOW.");
            ui.Tooltip(clickZone.Center.X, r.Y - ui.U(2), Campaign.ItemName(item, g).ToUpperInvariant(), lines.ToArray());
        }
    }

    void ArmourerSmithBar(Settlement smith, Rectangle r)
    {
        if (armPicked != null && !C.Captain.Baggage.Contains(armPicked)) armPicked = null;
        string defId = armPicked?.Def ?? (armPickedFree != "" ? armPickedFree : C.Captain.Kit.Weapon);
        if (Gear.Find(defId) is not GearDef g) return;
        var item = armPicked ?? Campaign.ItemOf(C.Captain, g.Id);
        SmithRow(g, item, r, smith);
    }

    /// The baggage line under the armourer: what it carries against its room (C9), red when the march is slowed.
    void Baggage(Rectangle r)
    {
        int load = C.BaggageLoad(), room = C.BaggageRoom();
        bool over = load > room;
        string text = over ? $"BAGGAGE {load} / {room} . OVERLOADED: THE MARCH IS {(1 - C.BaggageDrag()) * 100:0}% SLOWER" : $"BAGGAGE {load} / {room}";
        ui.Rect(new Rectangle(r.X, r.Y - ui.U(2), r.Width, 1), Kit.Mul(Kit.Gilt, 0.35f));
        var col = over ? Style.Bad : Style.Text;
        ui.Icon("horse", r.X, r.Y + ui.U(2), col, 1);
        ui.Text(text, r.X + ui.U(12), r.Y + ui.U(4), col, 1);
        var bar = new Rectangle(r.Right - ui.U(90), r.Y + ui.U(4), ui.U(90), ui.U(7));
        if (r.X + ui.U(12) + ui.TW(text, 1) + ui.U(8) < bar.X)
        {
            ui.Rect(bar, Color.Black * 0.5f);
            ui.Rect(new Rectangle(bar.X, bar.Y, (int)(bar.Width * MathF.Min(1, load / (float)Math.Max(1, room))), bar.Height), over ? Style.Bad : Kit.Mul(Kit.Gilt, 0.8f));
        }
    }

    /// How a piece differs from the one worn in its slot (the weapon in hand for weapons): the stats that change.
    List<(string Text, bool Good)> Compare(GearDef g, int tier = 2)
    {
        var k = C.Captain.Kit;
        var worn = Gear.Find(g.Slot switch { "weapon" => k.Weapon, "shield" => k.Shield, "body" => k.Body, "helm" => k.Helm, _ => k.Horse });
        var d = new List<(string, bool)>();
        if (worn == null) return d;
        int wornTier = Campaign.TierOf(worn, Campaign.ItemInSlot(C.Captain, g.Slot));
        if (worn.Id == g.Id && wornTier == Campaign.TierOf(g, new GearItem { Tier = tier })) return d;
        void Add(string what, float delta, string fmt, bool more = true) { if (MathF.Abs(delta) >= 0.05f) d.Add(($"{delta.ToString(fmt)} {what}", delta > 0 == more)); }
        switch (g.Slot)
        {
            case "weapon": Add("DMG", g.Damage * Campaign.TierDamage(g, tier) - worn.Damage * Campaign.TierDamage(worn, wornTier), "+0;-0"); if (!g.Ranged && !worn.Ranged) Add("REACH", g.Reach - worn.Reach, "+0.0;-0.0"); break;
            case "shield": Add("BLOCK", (g.Block - worn.Block) * 100, "+0;-0"); break;
            case "horse":
                var a = g.Mount != "" && Troops.HasMount(g.Mount) ? Troops.Mount(g.Mount) : null;
                var b = worn.Mount != "" && Troops.HasMount(worn.Mount) ? Troops.Mount(worn.Mount) : null;
                Add("HEALTH", (a?.Hp ?? 0) - (b?.Hp ?? 0), "+0;-0"); Add("GALLOP", (a?.Gallop ?? 0) - (b?.Gallop ?? 0), "+0.0;-0.0");
                break;
            default: Add("ARMOUR", Armour.ShownPiece(g) - Armour.ShownPiece(worn), "+0;-0"); Add("SPEED", g.Speed - worn.Speed, "+0.0;-0.0"); break;
        }
        return d;
    }

    /// A row's stats in fixed columns, so a list reads down as well as across: the main number, the second, then the rest.
    void StatColumns(GearDef g, string extra, int x, int y, int w, int tier = 2)
    {
        var parts = GearStats(g, tier).Split("  ", StringSplitOptions.RemoveEmptyEntries);
        int c1 = ui.U(68), c2 = ui.U(82);
        if (parts.Length > 0) ui.TextFit(parts[0], x, y, g.Slot == "horse" ? c1 + ui.U(20) : c1 - ui.U(4), Style.Dim, 1);
        if (parts.Length > 1) ui.TextFit(parts[1], x + (g.Slot == "horse" ? c1 + ui.U(24) : c1), y, Math.Min(c2 + ui.U(24), w - c1), Style.Dim, 1);
        string rest = string.Join("  ", parts.Skip(2).Append(extra).Where(p => p != ""));
        int at = x + c1 + c2;
        if (rest != "" && at < x + w - ui.U(20)) ui.TextFit(rest, at, y, x + w - at, Style.Dim * 0.85f, 1);
    }

    /// One short line of what a piece does.
    static string GearStats(GearDef g, int tier = 2) => g.Slot switch
    {
        "weapon" => g.Ranged ? $"DMG {g.Damage * Campaign.TierDamage(g, tier):0}  RANGE {g.Range:0} M  {g.Ammo} SHOTS" + (g.Pierce > 0 ? $"  PIERCE {g.Pierce * 100:0}%" : "")
            : $"DMG {g.Damage * Campaign.TierDamage(g, tier):0}  REACH {g.Reach:0.0}" + (g.Pierce > 0 ? $"  PIERCE {g.Pierce * 100:0}%" : "") + (g.TwoHanded ? "  2 HANDS" : "") + (g.Thrust ? "  THRUSTS" : ""),
        "shield" => $"BLOCK {g.Block * 100:0}%" + (g.Speed != 0 ? $"  SPEED {g.Speed:+0.0;-0.0}" : ""),
        "horse" => g.Mount != "" && Troops.HasMount(g.Mount) && Troops.Mount(g.Mount) is var m ? $"HEALTH {m.Hp:0}  GALLOP {m.Gallop:0.0} M/S" : "ON FOOT",
        _ => (g.Kind == "" ? "" : g.Kind.ToUpperInvariant() + "  ") + $"ARMOUR {Armour.ShownPiece(g):0}" + (g.Speed != 0 ? $"  SPEED {g.Speed:+0.0;-0.0}" : ""),
    };
}

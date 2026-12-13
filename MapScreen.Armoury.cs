using Microsoft.Xna.Framework;

namespace Ironfield;

/// MapScreen: the armourer & smith in a town or castle: the week's pieces on a stall (MapScreen.Stall.cs) to buy, and your
/// own to wear, carry second, name, mend, improve, mark or sell.
partial class MapScreen
{
    int gearSlot, bladeName;
    bool armOwned;
    static readonly string[] ArmsModes = { "FOR SALE", "YOURS" };
    static readonly string[] GearTabs = { "ALL", "WEAPONS", "ARMOUR", "HELMS", "HORSES" };

    void ArmourerWell(Settlement s, Rectangle c)
    {
        C.EnsureMarketStock(s);
        if (ui.WordTabs(c.X, c.Y + ui.U(4), ArmsModes, armOwned ? 1 : 0) is int m and >= 0) { armOwned = m == 1; stallPick = ""; stallScroll = 0; }
        int tabsW = GearTabs.Sum(t => ui.TW(t, 1) + ui.U(24)) - ui.U(16);
        if (ui.WordTabs(c.Right - tabsW, c.Y + ui.U(4), GearTabs, gearSlot) is int g and >= 0) { gearSlot = g; stallPick = ""; stallScroll = 0; }

        var counter = new Rectangle(c.X, c.Bottom - ui.U(176), c.Width, ui.U(176));
        var shelf = new Rectangle(c.X, c.Y + ui.U(32), c.Width, counter.Y - ui.U(16) - c.Y - ui.U(32));
        if (armOwned) OwnedStall(s, shelf, counter);
        else StockStall(s, shelf, counter);
    }

    bool InTab(GearDef g) => gearSlot switch { 1 => g.Slot == "weapon", 2 => g.Slot is "shield" or "body", 3 => g.Slot == "helm", 4 => g.Slot == "horse", _ => true };

    static string PieceName(GearItem? item, GearDef g) => Campaign.ItemName(item, g).ToUpperInvariant();

    string[] PieceTip(GearItem? item, GearDef g)
    {
        var lines = new List<string> { GearStats(g, Campaign.TierOf(g, item)) };
        if (item is { Battered: true }) lines.Add("BATTERED: FIGHTS ONE MAKE LOWER.");
        if (item != null)
            foreach (var m in item.Marks.Where(Effects.Has).Select(Effects.Get))
                lines.AddRange(ui.Wrap($"{m.Name.ToUpperInvariant()}: {m.Line.ToUpperInvariant()}", ui.U(240)));
        if (item is { From.Length: > 0 }) lines.AddRange(ui.Wrap(item.From.ToUpperInvariant() + ".", ui.U(240)));
        return lines.ToArray();
    }

    /// The armourer's shelves: this week's pieces, and the counter with the one you picked.
    void StockStall(Settlement s, Rectangle shelf, Rectangle counter)
    {
        var stock = C.MarketGearStock(s)
            .Where(i => Gear.Find(i.Def) is GearDef g && InTab(g))
            .OrderBy(i => Array.IndexOf(Gear.Slots, Gear.Get(i.Def).Slot))
            .ThenBy(i => Gear.Get(i.Def).Cost).ThenBy(i => i.Def).ThenBy(i => i.Tier).ToList();
        var byWare = new Dictionary<Ware, GearItem>();
        var wares = new List<Ware>();
        foreach (var item in stock)
        {
            var g = Gear.Get(item.Def);
            int price = Campaign.PriceOf(g, item.Quality, item.Marks.Count, Campaign.TierOf(g, item));
            var w = new Ware($"{item.Def}/{item.Tier}/{wares.Count}", PieceName(item, g), 1, price, C.CannotBuyMarketGear(s, item) == null,
                MakeColour(item.Quality), box => ui.GearSprite(g, box, C.PlayerPalette), PieceTip(item, g));
            wares.Add(w); byWare[w] = item;
        }
        var picked = Stall(shelf, wares, 5, 2, "SOLD OUT");
        ui.Rect(counter, Color.Black * 0.3f);
        var pay = new Rectangle(counter.Right - ui.U(240), counter.Bottom - ui.U(56), ui.U(232), ui.U(48));
        BaggageGauge(new Rectangle(pay.X, counter.Y + ui.U(16), pay.Width, ui.U(24)));
        if (picked == null) return;
        var it = byWare[picked];
        var def = Gear.Get(it.Def);
        PieceCard(counter, it, def);
        string? why = C.CannotBuyMarketGear(s, it);
        string? cantUse = C.CannotUse(def, Campaign.TierOf(def, it));
        if ((why ?? cantUse) is { } warn) ui.TextFitC(warn, pay.Center.X, pay.Y - ui.U(16), pay.Width, Style.Warn, 1);
        else CoinTag(pay.Center.X, pay.Y - ui.U(24), picked.Price, true);
        if (ui.Gilded(pay, cantUse == null ? "BUY AND WEAR" : "BUY", "", why == null))
            note = C.BuyMarketGear(s, it, equipNow: cantUse == null) ?? $"BOUGHT {PieceName(it, def)}";
    }

    /// The counter's left half: the picked piece large, its numbers, and how it differs from the one worn.
    void PieceCard(Rectangle r, GearItem? item, GearDef g)
    {
        var pic = new Rectangle(r.X + ui.U(8), r.Y + ui.U(8), ui.U(128), ui.U(128));
        ui.Rect(pic, Color.Black * 0.45f);
        if (item is { Battered: true }) ui.Frame(pic, Style.Bad, ui.U(4));
        ui.GearSprite(g, Kit.Inset(pic, ui.U(8)), C.PlayerPalette);
        int x = pic.Right + ui.U(16), w = r.Right - ui.U(256) - x, tier = Campaign.TierOf(g, item);
        ui.Text(ui.Fit(PieceName(item, g), w, 2), x, r.Y + ui.U(12), MakeColour(item?.Quality ?? ItemQuality.Plain), 2);
        ui.TextFit(GearStats(g, tier), x, r.Y + ui.U(36), w, Style.Text, 1);
        int cx = x;
        foreach (var (text, good) in Compare(g, tier))
        {
            if (cx + ui.TW(text, 1) + ui.U(12) > x + w) break;
            ui.Icon(good ? "up" : "down", cx, r.Y + ui.U(52), good ? Style.Ok : Style.Bad, 1);
            ui.Text(text, cx + ui.U(12), r.Y + ui.U(52), good ? Style.Ok : Style.Bad, 1);
            cx += ui.TW(text, 1) + ui.U(24);
        }
    }

    /// Your own pieces on the shelves; the counter wears, sells and smiths the one you picked.
    void OwnedStall(Settlement s, Rectangle shelf, Rectangle counter)
    {
        var list = new List<(GearDef Gear, GearItem? Item)>();
        var inBag = new HashSet<string>();
        foreach (var i in C.Captain.Baggage)
        {
            if (Gear.Find(i.Def) is not GearDef g || g.Look == "none") continue;
            inBag.Add(g.Id);
            if (InTab(g)) list.Add((g, i));
        }
        foreach (var g in Gear.All.Where(g => g.Free && g.Look != "none" && g.Id != "on_foot" && !inBag.Contains(g.Id)))
            if (InTab(g)) list.Add((g, null));

        string WornIn(GearDef g, GearItem? item) => item != null ? Campaign.WornSlotOf(C.Captain, item)
            : (C.Wears(g.Id) && Campaign.ItemOf(C.Captain, g.Id) == null ? (C.Captain.Kit.Weapon == g.Id ? "weapon" : C.Captain.Kit.Side == g.Id ? "side" : g.Slot) : "");

        var byWare = new Dictionary<Ware, (GearDef Gear, GearItem? Item, string Worn)>();
        var wares = new List<Ware>();
        foreach (var (g, item) in list.OrderByDescending(x => WornIn(x.Gear, x.Item) != "").ThenBy(x => Array.IndexOf(Gear.Slots, x.Gear.Slot)).ThenByDescending(x => x.Gear.Cost))
        {
            string worn = WornIn(g, item);
            var w = new Ware($"{g.Id}/{(item == null ? "free" : C.Captain.Baggage.IndexOf(item).ToString())}", PieceName(item, g), 1, 0, true,
                item is { Battered: true } ? Style.Bad : MakeColour(item?.Quality ?? ItemQuality.Plain), box => ui.GearSprite(g, box, C.PlayerPalette), PieceTip(item, g),
                item is { Battered: true } ? "BROKEN" : worn == "" ? "" : worn == "weapon" ? "HAND" : worn == "side" ? "SECOND" : "WORN");
            wares.Add(w); byWare[w] = (g, item, worn);
        }
        var picked = Stall(shelf, wares, 5, 2, "NOTHING OWNED");
        ui.Rect(counter, Color.Black * 0.3f);
        BaggageGauge(new Rectangle(counter.Right - ui.U(240), counter.Y + ui.U(16), ui.U(232), ui.U(24)));
        if (picked == null) return;
        var (def, it, slot) = byWare[picked];
        PieceCard(counter, it, def);

        // Bottom right: the one thing to do with it. Beside it, the rest.
        var main = new Rectangle(counter.Right - ui.U(240), counter.Bottom - ui.U(56), ui.U(232), ui.U(48));
        var other = new Rectangle(main.X, main.Y - ui.U(40), ui.U(112), ui.U(32));
        var third = new Rectangle(main.Right - ui.U(112), other.Y, ui.U(112), ui.U(32));
        string? cant = C.CannotUse(def, Campaign.TierOf(def, it));
        bool held = slot is "weapon" or "side";
        if (slot == "")
        {
            if (cant != null) ui.TextFitC(cant, main.Center.X, main.Bottom - ui.U(64) - ui.U(8), main.Width, Style.Warn, 1);
            if (ui.Gilded(main, "WEAR", "", cant == null)) note = (it != null ? C.EquipItem(it) : C.Equip(def.Id)) ?? "";
            if (def.Slot == "weapon" && ui.Button(other, "SECOND", cant == null)) note = (it != null ? C.EquipItem(it, side: true) : C.Equip(def.Id, side: true)) ?? "";
            if (it != null && ui.Button(third, $"SELL {Campaign.SellPrice(def, it)}"))
            { note = C.SellGearAt(s, it) ?? "SOLD"; stallPick = ""; return; }
        }
        else if (slot == "side") { if (ui.Gilded(main, "PUT AWAY")) C.ClearSide(); }
        else if (slot != "weapon" && !def.Free) { if (ui.Gilded(main, "TAKE OFF")) note = C.TakeOff(slot) ?? "TAKEN OFF"; }

        var junk = C.SurplusWornGear();
        if (slot != "" && junk.Count > 0 && (held || def.Free) && ui.Button(third, $"SELL WORN +{junk.Sum(i => Campaign.SellPrice(Gear.Get(i.Def), i))}"))
            note = C.SellWornGear(s) ?? "SOLD";

        int left = counter.X + ui.U(152), room = main.X - ui.U(16) - left;
        if (it != null && Campaign.MayName(it))
        {
            string offer = Campaign.BladeNames[bladeName % Campaign.BladeNames.Length];
            var name = new Rectangle(left, counter.Y + ui.U(72), room - ui.U(64), ui.U(24));
            if (ui.Button(name, $"NAME: {offer.ToUpperInvariant()}")) note = C.NameItem(it, offer) ?? "NAMED";
            if (ui.Button(new Rectangle(name.Right + ui.U(8), name.Y, ui.U(56), name.Height), "NEXT")) bladeName++;
        }
        if (C.Smithy() is { } smith) SmithRow(def, it ?? Campaign.ItemOf(C.Captain, def.Id), new Rectangle(left, counter.Bottom - ui.U(64), room, ui.U(56)), smith);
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

using Microsoft.Xna.Framework;

namespace Ironfield;

/// Banners (docs/pre-demo/BANNERS.md): shapes, designs, painting, whose arms are whose, the standards fought over.
public static partial class SelfTest
{
    /// A brigand king: his own colour and banner, his host wears the rag, and beating him yields the banner.
    static void BanditKings()
    {
        var c = Campaign.New(77);
        var band = c.S.Parties.First(p => p.Kind == PartyKind.Bandit && !p.Lair && !p.Down);
        c.Crown(band);
        var king = c.CharacterOf(band)!;
        var arms = c.ArmsOf(band);
        Check(arms.Cloth == Campaign.RagOf(king) && arms.Design != null, "a king flies his own banner on his own colour");
        c.S.Event = null;
        var setup = c.PrepareBattle(band);
        Check(setup.Options.Rag == Campaign.RagOf(king), "his host is told to wear it");
        c.ThreatFalls(band, true);
        var taken = c.Captain.Standards.Single(t => t.Lord == king.Id);
        Check(taken.Design != null && c.ReturnStandard(taken) == "ITS LORD IS DEAD" && c.BurnStandard(taken) == null, "his banner is a trophy, and only yours to keep or burn");
    }

    /// No template captain: every man at the head of a party is his own, and the same man each time.
    static void LeadersAreTheirOwn()
    {
        var c = Campaign.New(77);
        var men = Enumerable.Range(1, 12).Select(i => c.PersonFighter(new Character { Id = 5000 + i, Culture = "azure", Kind = "captain", Age = 20 + i * 3 }, Peer.Knight)).ToList();
        Check(men.Select(m => (m.Look.Weapon, m.Look.Body, m.Look.Head)).Distinct().Count() >= 6, "twelve captains are armed in many ways");
        Check(men.Select(m => m.Look.Visage + ":" + m.Look.Features + ":" + m.Look.Build).Distinct().Count() >= 10, "with faces and bodies of their own");
        Check(men.Select(m => m.Skills.Arms).Distinct().Count() >= 8, "and skills of their own");
        var chief = c.PersonFighter(new Character { Id = 9000, Culture = "azure", Kind = "brigand" }, Peer.Count, rough: true);
        Check(chief.Look.Kit == "bandit_spoils", "a brigand king wears his band's spoils");
    }

    /// Your order wears what you chose: armour, weapon, power and banner, and it is saved.
    static void OwnOrderDesigned()
    {
        var c = Campaign.New(77);
        c.S.OwnOrder = new FoundedOrder { Name = "Order of the Test" };
        var body = Campaign.OwnPieces("body")[1];
        var banner = BannerPresets.All[2].Design;
        Check(c.DesignOrder("GREY WARDENS", body, "", "", "poleaxe", "winter_howl", banner) == null, "a design is sworn");
        var t = c.OwnKinds()["sworn_masters"];
        Check(t.Look.BodyPiece == body && t.Look.Weapon == Gear.Get("poleaxe").Look && !t.HasShield && t.Passives.Contains("winter_howl"), "its knights are armed so");
        Check(c.DesignOrder("X", "no_such", "", "", "", "", null) != null, "only modelled pieces");
        var back = CampaignState.Deserialize(c.S.Serialize()).OwnOrder!;
        Check(back.Name == "GREY WARDENS" && back.Body == body && back.Banner?.Key == banner.Key, "and it is saved");
        var battle = new Battle(3, Armies.Standard(0), Armies.Standard(1), new BattleOptions { OwnKinds = c.OwnKinds() });
        var man = battle.Spawn(Troops.Get("sworn_masters"), 0, null, Microsoft.Xna.Framework.Vector2.Zero);
        Check(man.Type.Look.BodyPiece == body, "and take the field so");
    }

    /// Whatever the banner, its men wear three colours that stand apart, led by the side's cloth where the banner shows it.
    static void Liveries()
    {
        static float Apart(Color a, Color b) => new Vector3(a.R - b.R, a.G - b.G, a.B - b.B).Length();
        foreach (var side in Style.Sides)
            foreach (var (name, design) in BannerPresets.All)
            {
                var l = Livery.Of(side with { Design = design });
                Check(Apart(l.Main, l.Second) > 70 && Apart(l.Main, l.Third) > 70 && Apart(l.Second, l.Third) > 70, $"{side.Name} under {name} wears three colours");
            }
        var vespra = Style.Sides[1];
        Check(Livery.Of(vespra).Main == vespra.Cloth, "a side's own arms dress its men in its cloth");
    }

    static void BannerDesigns()
    {
        Check(BannerShapes.All.Count > 340, $"the shape library is read ({BannerShapes.All.Count})");
        foreach (var s in BannerShapes.All)
        {
            int n = 0;
            for (int y = 0; y < 32; y++) for (int x = 0; x < 32; x++) if (s.Sample((x + 0.5f) / 32, (y + 0.5f) / 32) != 0) n++;
            Check(n > 8, $"{s.Id} shows something ({n} of 1024)");
        }
        foreach (var f in BannerShapes.Families) Check(BannerShapes.All.Any(s => s.Family == f.Id), $"family {f.Id} has shapes");
        Check(BannerShapes.All.All(s => BannerShapes.Families.Any(f => f.Id == s.Family)), "every shape is in a drawer");
        foreach (var p in BannerParts.Finials) Check(p.Id == "none" || BannerShapes.Has(p.Id), $"finial {p.Id} has a shape");
        foreach (var (name, d) in BannerPresets.All) Check(d.Clamped().Key == d.Key, $"preset {name} is sound");
        var orderArms = new[] { "lily", "wolf", "sky", "lantern" }.Select(id => BannerPresets.OfOrder(id)!).ToList();
        foreach (var d in orderArms) Check(d.Clamped().Key == d.Key && d.Layers.All(l => BannerShapes.Has(l.Shape)), $"an order's banner is sound: {d.Key} -> {d.Clamped().Key}");
        Check(orderArms.Select(d => d.Key).Distinct().Count() == 4, "each order flies its own banner");
        for (int i = 0; i < Style.Sides.Length; i++) Check(Style.Sides[i].Design is { } d && d.Clamped().Key == d.Key, $"side {i}'s arms are sound");
        foreach (var k in new[] { "goblin", "undead", "band" }) { var d = BannerPresets.Outlaw(k); Check(d.Clamped().Key == d.Key, $"the {k} rag is sound"); }
        foreach (var c in BannerParts.ClothList)
            Check(c.W is > 0 and <= 120 && c.H is > 0 and <= 120 && BannerPainter.Flag(Style.Sides[0] with { Design = new BannerDesign { Cloth = c.Id } }, out _, out _).Count(p => p.A > 0) > c.W * c.H / 4, $"cloth {c.Id} is mostly cloth");
        // Every cloth's picture, the shield and the finial fit a cell of the field's texture.
        foreach (var c in BannerParts.ClothList)
            Check(c.W <= 80 ? c.W + 42 <= 128 && c.H <= 128 : c.H + 50 <= 128, $"cloth {c.Id} fits its cell");
        // Two draws with one number are the same, with two are not; a share code brings the design back whole.
        Check(BannerPresets.Draw(7, false).Key == BannerPresets.Draw(7, false).Key && BannerPresets.Draw(7, false).Key != BannerPresets.Draw(8, false).Key, "arms are drawn from their number");
        var mine = BannerPresets.Draw(99, false, "steppe").Copy();
        var px = new byte[BannerDesign.PaintW * BannerDesign.PaintH];
        for (int i = 0; i < px.Length; i++) px[i] = (byte)(i * 7 % 33);
        mine.SetPixels(px);
        Check(BannerDesign.FromCode(mine.Code())?.Key == mine.Key && BannerDesign.FromCode(mine.Code())!.Pixels()!.SequenceEqual(px), "a shared code brings back the design, paint and all");
        foreach (var bad in new[] { "", "IFB1.", "IFB1.!!!!", "hello", mine.Code()[..40] }) Check(BannerDesign.FromCode(bad) == null, $"\"{bad}\" is no design");
        var wild = new BannerDesign { Cloth = "nonsense", Finial = "nonsense", Base = 900, Size = float.NaN, Layers = { new() { Shape = "nonsense" }, new() { W = float.PositiveInfinity, X = float.NaN, Count = 9999, C1 = -77 } }, Paint = "zz:9,21:99999999" }.Clamped();
        Check(wild.Layers.Count == 1 && wild.Layers[0].Count == 12 && BannerParts.Cloth(wild.Cloth).Id == "square", "a broken design is made sound");
        BannerPainter.Flag(Style.Sides[0] with { Design = wild }, out _, out _);
        // An old save's plain arms keep their picture's colours and charge.
        var old = Style.BannerOf(0, (int)Emblem.Cross, 2, 1, (int)BannerDivision.PerPale, 3, (int)BannerBorder.Bordure, 0);
        Check(old.Design == null && BannerDesign.From(old) is { } od && od.Layers.Count == 2 && od.Hem == "plain", "plain arms become a design");
        Check(BannerDesign.From(old).Key == BannerDesign.From(old with { }).Key, "and the same one each time");
    }

    static void BannersInCampaign()
    {
        var c = Campaign.New(77);
        c.Captain.Design = BannerPresets.All[0].Design;
        var back = CampaignState.Deserialize(c.S.Serialize());
        Check(back.Captain.Design?.Key == c.Captain.Design.Key, "your design is saved");
        Check(c.PlayerBanner().Design == c.Captain.Design, "and it is your banner");
        var co = c.Player.Companies[0];
        Check(c.CompanyBannerOf(co).Design!.Key == c.Captain.Design.Key, "your first company bears it whole");
        var own = BannerPresets.All[3].Design;
        co.Design = own;
        Check(c.CompanyBannerOf(co).Design == own, "a company may have its own");
        var lords = c.S.Characters.Where(k => k.House >= 0 && k.Faction >= 0).Take(40).ToList();
        Check(lords.Select(l => c.ArmsOf(l).Design!.Key).Distinct().Count() > lords.Select(l => l.House).Distinct().Count() / 2, "houses have arms of their own");
        Check(lords.All(l => c.ArmsOf(l).Cloth == Style.Sides[Style.PaletteOf(l.Faction)].Cloth), "in their realm's colours");
        // Earned parts.
        var rich = own.Copy(); rich.Finial = "crown"; rich.Hung.Add("scale"); rich.Pole = "wyrm";
        var plain = c.WithEarned(rich);
        Check(plain.Finial == "spear" && plain.Hung.Count == 0 && plain.Pole == "ash", "parts not earned come off");
        c.EarnBanner("crown"); c.EarnBanner("wyvern");
        Check(c.WithEarned(rich).Key == rich.Key, "and stay once earned");
        Check(BannerParts.PlainOnly(rich).Finial == "spear" && BannerParts.PlainOnly(own) == own, "a new captain flies plain parts");
    }

    static void StandardDeeds()
    {
        var c = Campaign.New(78);
        var lord = c.S.Characters.First(k => k.Faction >= 0 && k.House >= 0 && c.RulerOf(k.Faction) != k);
        TakenStandard Take() { var t = new TakenStandard { From = lord.Name, Field = "a field", Lord = lord.Id, Faction = lord.Faction }; c.Captain.Standards.Add(t); return t; }
        float at = lord.Opinion.GetValueOrDefault(c.S.CaptainChar), gold = c.S.Gold;
        Check(c.RansomStandard(Take()) == null && c.S.Gold == gold + c.StandardPrice && c.Captain.Standards.Count == 0, "a standard is sold back once, for its price");
        Check(c.BurnStandard(Take()) == null && lord.Opinion[c.S.CaptainChar] < at, "burning one angers its lord");
        var t0 = Take();
        c.Captain.Contract = -1;
        Check(c.GiveStandard(t0) != null && c.Captain.Standards.Contains(t0), "nobody to give it to");
        c.Captain.Contract = Enumerable.Range(0, c.S.Factions.Count).First(f => f != lord.Faction && c.RulerOf(f) != null);
        Check(c.GiveStandard(t0) == null && c.GiveStandard(t0) != null, "given to your ruler, once");
        c.Captain.StandardLostTo.Add(lord.Faction);
        c.S.Gold = 0;
        Check(c.BuyBackBanner(lord.Faction) != null, "a lost banner is not bought with nothing");
        c.S.Gold = c.StandardPrice * 2;
        Check(c.BuyBackBanner(lord.Faction) == null && c.S.Gold == 0 && c.Captain.StandardLostTo.Count == 0, "and is with the price");
        // Their men go for one that lies on the ground.
        var b = new Battle(5, Armies.Random(new Random(3), 2, 0), Armies.Random(new Random(4), 2, 1), new BattleOptions { Banner = true, Standards = true });
        b.Update(1 / 60f);
        if (b.FoeStandard.Bearer is not Unit u) { Check(false, "the enemy has a bearer"); return; }
        b.KillForTest(u, b.Player);
        for (int i = 0; i < 60; i++) b.Update(1 / 60f);
        Check(b.Units.Count(m => m.ForStandard) is > 0 and <= 4 && b.Units.All(m => !m.ForStandard || m.Team == 1), "a few of their men go for their fallen standard");
        for (int i = 0; i < 600 && b.FoeStandard.Down; i++) b.Update(1 / 60f);
        Check(b.FoeStandard.Up, "and raise it");
    }

    static void StandardsFought()
    {
        Battle Field(int seed) => new(seed, Armies.Standard(0), Armies.Standard(1), new BattleOptions { Banner = true, Standards = true, Cap = 200 });
        var b = Field(52);
        Check(b.FoeStandard is { Up: true, Bearer.Team: 1 }, "they fight under a standard");
        b.FoeStandard.Bearer!.Dead = true;
        b.Update(1 / 60f);
        Check(b.FoeStandard.Down, "it falls with its bearer");
        b.Player.Pos = b.FoeStandard.Pos;
        b.Update(1 / 60f);
        Check(b.FoeStandard.Taken, "you take it where it lies");
        for (int i = 0; i < 60 * 5; i++) b.Update(1 / 60f);
        Check(b.FoeStandard is { Taken: true, Up: false }, "and it does not rise again");
        var c = Field(53);
        c.FoeStandard.Bearer!.Dead = true;
        for (int i = 0; i < 60 * 5; i++) c.Update(1 / 60f);
        Check(c.FoeStandard is { Up: true, Bearer: { Active: true, Team: 1 } }, "left alone, they raise it");
        var d = Field(54);
        d.Bearer!.Dead = true;
        d.Update(1 / 60f);
        foreach (var u in d.Units) if (u.Team == 0) u.Pos += new Vector2(0, 60);
        var foe = d.Units.First(u => u.Team == 1 && !u.IsLeader && u.Active);
        for (int i = 0; i < 60 * 4 && !d.BannerTaken; i++)
        {
            foreach (var u in d.Units) if (u.Team == 0 && Vector2.Distance(u.Pos, d.BannerPos) < 30) u.Pos = d.BannerPos + new Vector2(0, 60);
            foe.Pos = d.BannerPos;
            d.Update(1 / 60f);
        }
        Check(d.BannerTaken, "they take yours if they hold the ground it lies on");
        var e = Field(55);
        e.Bearer!.Routing = true;
        e.Update(1 / 60f);
        Check(e.BannerDown, "a bearer who runs throws it down");
        // The campaign keeps what you took and remembers what you lost.
        var k = Campaign.New(78);
        var lord = k.S.Parties.First(p => p.Kind == PartyKind.Lord && !p.Down && k.SideOf(p) >= 0);
        var setup = k.PrepareBattle(lord);
        Check(setup.Options.Standards && setup.Options.EnemyArms != null && setup.Enemy.Companies.All(x => x.Arms != null), "a lord's army comes under his arms");
        var r = new Battle(setup.Seed, setup.Player, setup.Enemy, setup.Options).Result();
        k.FinishBattle(r with { Winner = 0, Duration = 60, StandardTaken = true }, setup);
        Check(k.Captain.Standards.Count == 1 && k.BannerHas("standard"), "a standard taken is kept, and earns its part");
        var taken = k.Captain.Standards[0];
        if (k.S.Characters.FirstOrDefault(x => x.Id == taken.Lord) is Character l)
        {
            float was = l.Opinion.GetValueOrDefault(k.S.CaptainChar);
            Check(k.ReturnStandard(taken) == null && k.Captain.Standards.Count == 0 && l.Opinion[k.S.CaptainChar] > was, "sent home, its lord thinks better of you");
        }
    }
}

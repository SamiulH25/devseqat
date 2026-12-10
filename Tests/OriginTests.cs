namespace Ironfield;

/// Self-tests of the character creator's origins (Origins.cs, Campaign/Making.cs, Data/origins.json).
public static partial class SelfTest
{
    /// The data validates; the creator's preview is exactly the captain the campaign makes; a deserter starts free and
    /// out of favour; a plain campaign is untouched; an origin's events come only to captains of that origin.
    static void CharacterCreator()
    {
        Check(!Origins.Validate().Any(), "origins.json validates: " + string.Join("; ", Origins.Validate()));
        var icons = Kit.IconNames.ToHashSet();
        Check(Origins.Births.Concat(Origins.Pasts).Concat(Origins.Roads).All(o => icons.Contains(o.Icon)), "every origin has a known icon");
        Check(Origins.Pasts.All(p => Campaign.Events.Any(e => e.When.Contains("origin:" + p.Id))), "every past has its own story event");

        var m = new CaptainMaking { Name = "TESTA OF THE FORD", Company = "THE TEST BAND", Realm = 0, Birth = "highborn", Past = "hedge_knight", Road = "lance", Skin = 3, Hair = 5, Beard = 2, Nose = 2, Scar = 1, Arms = (int)Emblem.Sun };
        var c = Campaign.New(77, m.Realm, m);
        var preview = Origins.Preview(m);
        Check(c.Me.Name == m.Name && c.Player.Name == m.Company && c.Me.Age == Origins.Age(m) && c.Me.Age == Origins.BaseAge + 6 + 9, "the name, the company's name and the age are the creator's");
        Check(Skills.All.All(s => Skills.Level(c.Captain, s.Id) == Skills.Level(preview, s.Id)), "the campaign's skills are the preview's");
        Check(c.Skill("Riding") == 25, "the lance road (Riding 10) and the past (+15) add up");
        Check(c.Has("MountedLord") && c.Captain.BonusPerks.Contains("MountedLord") && Skills.Picks(c.Captain, "Riding") == 1, "the past's perk is free of the branch's marks");
        Check(c.Captain.Kit.Horse == "courser" && c.Owns("courser") && c.Captain.Kit.Weapon == "lance" && c.Owns("lance") && c.Captain.Kit.Side == "arming_sword", "the kit is the road's and the past's");
        Check(c.S.Gold == Balance.Get().StartGold + 300 && c.Captain.Renown == Balance.Get().StartRenown + 45, "gold and renown are the creator's sums");
        Check(c.Captain.Homeland == 0 && c.Captain.Contract == -1 && c.Captain.Birth == "highborn" && c.Captain.Origin == "hedge_knight", "born in your homeland as an independent free company, and the origin is saved");
        int skar = Enumerable.Range(0, Factions.All.Count).First(f => Factions.CultureOf(f) == "northern");
        UnitType Born(int realm) => Rules.CaptainType(Origins.Preview(new CaptainMaking { Realm = realm }));
        Check(Born(skar).Bulk == Troops.SkarBulk && Born(skar).Size > 1 && Born(0).Bulk == 1, "a captain born in the Skarlands is as big as their men");
        float homeOp = c.S.Characters.Where(x => x.Kind == "lord" && !x.Dead && x.Faction == 0).Average(c.OpinionOfYou);
        float foreignOp = c.S.Characters.Where(x => x.Kind == "lord" && !x.Dead && x.Faction != 0).Average(c.OpinionOfYou);
        Check(homeOp > foreignOp + 10, $"homeland lords favour you over foreign lords ({homeOp:0.0} vs {foreignOp:0.0})");
        var homeVillage = c.S.Settlements.First(s => s.Kind == SettlementKind.Village && s.Faction == 0);
        Check(c.RecruitPriceFactor(homeVillage) < 1f, "homeland villages give a favour discount on recruits");
        var look = Rules.CaptainType(c.Captain).Look;
        Check(look.Visage == m.Visage && Variety.Parts(look.Visage) == (3, 5, 2) && look.NeutralHead, "the face you chose is the face you fight with");
        Check(look.Features == Variety.PackFeatures(m.Look), "the captain's 3D head carries every portrait feature");
        var unpacked = Variety.UnpackFeatures(look.Features);
        Check(unpacked.Cut == m.Cut && unpacked.Beard == m.Beard && unpacked.Eye == m.Eye && unpacked.Brow == m.Brow && unpacked.Nose == m.Nose && unpacked.Jaw == m.Jaw && unpacked.Scar == m.Scar, "packed face features round-trip cleanly");
        var manFace = PortraitPainter.OfMan(42, Troops.Get("brevon_fyrd"), 0, 26, false, 0, 1);
        var manStyle = Variety.Parts(Variety.Visage(Troops.Get("brevon_fyrd").Culture, PortraitPainter.SoldierSeed(42))).Style;
        var manFeat = Variety.DeriveFeatures(PortraitPainter.SoldierSeed(42), manStyle, false, 26);
        Check(manFeat.Cut == manFace.Cut && manFeat.Beard == manFace.Beard && manFeat.Eye == manFace.Eye && manFeat.Brow == manFace.Brow && manFeat.Nose == manFace.Nose && manFeat.Jaw == manFace.Jaw, "3D soldier head features match PortraitPainter.OfMan");
        Check(c.S.Event == null && c.OriginNote == "Born in a Lesser House, once a Hedge Knight", "no road event after the creator, and the K sheet names the origin");
        var back = new Campaign(CampaignState.Deserialize(c.S.Serialize()));
        Check(back.Captain.Origin == "hedge_knight" && back.Captain.Visage == m.Visage, "origin and face survive a save");
        var face = PortraitPainter.Of(back, back.Me);
        Check(face.Beard == 2 && face.Nose == 2 && face.Scar >= 1 && face.Skin == 3 && face.Charge == Emblem.Sun, "the painted face and arms are the creator's, after a save");
        Check(c.Player.Men == 0 && c.Player.Companies.Count == 0, "creator start without special-unit origins spawns with 0 men and no levies");
        Check(c.Player.Companies.All(co => co.Banner == (int)Emblem.Sun), "your first companies fly your arms");
        // Boons: the birth's and the past's map buffs, for their days; a lasting one never runs out and a renewal never shortens it.
        Check(c.HasBuff("house_name") && c.HasBuff("heralds_cry") && c.Lasting("heralds_cry"), "the origin's boons are laid for their days");
        Check(Origins.Boons(m).Count() == 2 && Origins.Describe(Origins.Find("guild")!).Any(l => l.StartsWith("BOON: WELL-BOUGHT HARNESS (60 DAYS)")), "the creator names the boons it lays");
        Check(back.HasBuff("house_name"), "boons survive a save");
        Check(new CaptainMaking { Cut = 4, Beard = 1 }.Style == 3 && new CaptainMaking { Cut = 4, Beard = 0 }.Style == 0, "a bald, bearded face is the bald battle head");
        foreach (var road in Origins.Roads)
        {
            int home = Enumerable.Range(0, Factions.All.Count).First(f => Factions.CultureOf(f) == road.People);
            var rc = Campaign.New(79, home, new CaptainMaking { Realm = home, Road = road.Id });
            var held = Gear.Get(rc.Captain.Kit.Weapon);
            Check(Origins.RoadGives(road.Id).Count >= 2 && held.Id == road.Weapon && rc.CannotUse(held) == null, $"the {road.Id} road gives skills and kit you can use");
            foreach (var id in rc.Captain.Kit.Worn) Check(rc.CannotUse(Gear.Get(id)) == null, $"the {road.Id} road: the captain can use {id}");
        }
        var pavise = Origins.Preview(new CaptainMaking { Road = "pavise" });
        Check(Rules.CaptainType(pavise).Look.Shield == Gear.Get("pavise").Look, "a pavise stays up behind the crossbow");
        // Origin events: only yours, and only after the first fortnight.
        Check(Campaign.EventOf("origin_hedge_knight")!.When.Contains("day>=14") && !c.Holds("day>=14"), "the past waits a fortnight");
        c.S.Hours = 15 * 24;
        Check(c.Holds("day>=14") && c.Holds("origin:hedge_knight") && c.Holds("origin:highborn") && !c.Holds("origin:poacher"), "an origin's events come only to its captain");

        // A deserter flies their own banner, with riders at their back and their homeland's lords cold.
        var d = new CaptainMaking { Name = "RUNAWAY", Realm = 4, Birth = "felt", Past = "deserter", Road = "sabre" };
        var dc = Campaign.New(78, d.Realm, d);
        Check(dc.Captain.Contract == -1 && dc.Me.Faction == -1, "a deserter starts as a free company");
        Check(dc.Player.Companies.Count == 1 && dc.Player.Companies[0].Stacks.Any(s => s.Troop == "herd_riders" && s.Men == 4), "a deserter of the tumen brings four riders and no levies");
        var noLevy = Campaign.New(78, 0, new CaptainMaking { Birth = "highborn", Past = "steward", Road = "sword" });
        Check(noLevy.Player.Men == 0 && noLevy.Player.Companies.Count == 0, "creator start never spawns levies");
        noLevy.Tick(26);
        Check(noLevy.Player.Men == 0, "lone-captain start does not auto-spawn 30 levies on day 1 midnight");
        var homeLords = dc.S.Characters.Where(l => l.Kind == "lord" && !l.Dead && l.Faction == 4).ToList();
        Check(dc.RecruitPriceFactor(dc.S.Settlements.First(s => s.Faction == 4)) >= 1 && homeLords.Count > 0, "a deserter gets no homeland favour");
        Check(dc.S.Log.Any(e => e.Text.Contains("own banner")), "the log says you fly your own banner");
        Check(dc.Lasting("saddle_born") && dc.Lasting("run_before"), "lasting boons last the whole campaign");
        dc.AddBuff("saddle_born", 2);
        dc.S.Hours += 2000 * 24;
        Check(dc.HasBuff("saddle_born") && dc.ActiveBuffs.Contains("run_before"), "a renewal never shortens a lasting boon, and it is still on years later");
        Check(Origins.Births.Concat(Origins.Pasts).All(o => Origins.Boons(o).Any()), "every birth and past lays a boon");

        // Every people's choices are its own, and every one of them starts a campaign.
        var gifts = new HashSet<string>();
        for (int r = 0; r < Factions.All.Count; r++)
        {
            string people = Factions.CultureOf(r);
            var births = Origins.BirthsOf(people); var pasts = Origins.PastsOf(people); var roads = Origins.RoadsOf(people);
            for (int i = 0; i < pasts.Count; i++)
            {
                var m1 = new CaptainMaking { Realm = r, Birth = births[i % births.Count].Id, Past = pasts[i].Id, Road = roads[i % roads.Count].Id };
                var c1 = Campaign.New(100 + r * 10 + i, r, m1);
                Check(c1.Player.Men == Origins.Men(m1).Sum(x => x.Men), $"{m1.Birth}/{m1.Past}: the men promised follow ({c1.Player.Men})");
                foreach (var (verb, a) in births[i % births.Count].Effects.Concat(pasts[i].Effects).Select(Origins.Parse))
                    if (verb is "gear" or "wear") Check(c1.CannotUse(Gear.Get(a[0])) == null, $"{m1.Birth}/{m1.Past}: the captain can use {a[0]}");
            }
            gifts.Add(string.Join("|", births.Concat(pasts).SelectMany(o => o.Gifts.Keys).Distinct().OrderBy(k => k)));
        }
        Check(gifts.Count == Factions.All.Count, "no two peoples offer the same set of rules");

        // Each homeland dresses the captain in its own starting kit, owned and usable, matching the preview.
        var realmKits = new HashSet<string>();
        for (int r = 0; r < Factions.All.Count; r++)
        {
            string folk = Factions.CultureOf(r);
            var rm = new CaptainMaking { Realm = r, Birth = Origins.BirthsOf(folk)[0].Id, Past = Origins.PastsOf(folk)[0].Id, Road = Origins.RoadsOf(folk)[0].Id };
            var rc = Campaign.New(80 + r, r, rm);
            var rp = Origins.Preview(rm);
            var k = rc.Captain.Kit;
            Check(k.Body == rp.Kit.Body && k.Helm == rp.Kit.Helm && k.Shield == rp.Kit.Shield && k.Weapon == rp.Kit.Weapon && k.Horse == rp.Kit.Horse, $"realm {r} campaign kit matches preview");
            foreach (var id in k.Worn) Check(rc.Owns(id) && rc.CannotUse(Gear.Get(id)) == null, $"realm {r} captain owns and can use {id}");
            Check(rc.PlayerPalette == Factions.All[r].Palette && PortraitPainter.Of(rm).Palette == Factions.All[r].Palette, $"realm {r} captain wears its faction palette");
            realmKits.Add($"{k.Body}|{k.Helm}|{k.Shield}|{k.Weapon}|{k.Horse}");
        }
        Check(realmKits.Count == Factions.All.Count, "every realm gives its own distinct starting kit");
        Check(dc.PlayerPalette == Factions.All[4].Palette && PortraitPainter.Of(d).Palette == Factions.All[4].Palette, "a deserter still wears their homeland's colours");
        // The start is a poor man's: no realm's kit is worth more than a few hundred crowns, and none gives a horse.
        for (int r = 0; r < Factions.All.Count; r++)
        {
            var (body, helm, shield, weapon, horse) = Origins.RealmKit(Factions.CultureOf(r));
            int worth = new[] { body, helm, shield, weapon }.Sum(id => Gear.Get(id).Cost);
            Check(horse == "" && worth <= 250, $"realm {r}'s starting kit is plain ({worth} crowns, horse '{horse}')");
        }

        // Birth and past act in day-to-day systems through their gifts.
        var cloister = Campaign.New(91, 6, new CaptainMaking { Realm = 6, Birth = "cloister", Past = "pilgrim", Road = "staff" });
        Check(cloister.Player.Companies.Where(c => Rules.RoleOf(c) == "casters").Sum(c => c.Men) == 2, "a returned pilgrim brings two novices");
        Check(cloister.CanWork("faith") && cloister.Captain.Road == "staff", "cloister/pilgrim can work Faith camp rites from day 1, and Road is saved");
        var forge = Campaign.New(92, 1, new CaptainMaking { Realm = 1, Birth = "forge", Past = "sellsword", Road = "great" });
        var swDef = Gear.Get("arming_sword");
        Check(forge.MendPrice(swDef) == 0 && forge.RemarkPrice(swDef) < Campaign.RemarkCost(swDef), "forge-born captains mend for free and pay less at the smith");
        var guild = Campaign.New(93, 5, new CaptainMaking { Realm = 5, Birth = "guild", Past = "factor", Road = "pike" });
        var plainTown = guild.S.Settlements.First(t => t.Kind == SettlementKind.Town && t.Faction == 5);
        var plainCmp = Campaign.New(93, 5);
        Check(guild.GoodsPrice(Campaign.GoodsOf("armour"), plainTown) > plainCmp.GoodsPrice(Campaign.GoodsOf("armour"), plainCmp.SettlementById(plainTown.Id)), "guild-born captains earn higher goods prices");
        var high = Campaign.New(94, 0, new CaptainMaking { Realm = 0, Birth = "highborn", Past = "tourney", Road = "lance" });
        var lord0 = high.S.Characters.First(x => x.Kind == "lord" && !x.Dead && x.Faction == 0);
        Check(high.Greeting(lord0).Contains("lost money on you"), "lords greet a captain by his past");
        Check(high.SettlementWelcome(high.S.Settlements.First(s => s.Faction == 0)).Contains("HOMELAND FAVOUR"), "homeland settlement welcomes its own");
        Check(new BattleOptions().WithCaptain(high.Captain).CaptainRoad == "lance", "Road carries into BattleOptions");
        var march = Campaign.New(95, 0, new CaptainMaking { Realm = 0, Birth = "marcher", Past = "tourney", Road = "mace" });
        var foe = march.S.Parties.First(p => p.Kind == PartyKind.Bandit && p.Men > 0 && p.Companies.All(k => k.Type.Mount == null)); // a band without scouts of its own
        foe.ChaseId = -1;
        Check(march.GroundChooser(foe) == 0, "marcher wildcraft wins ground choice even when attacking");
        var comp = new Character { Id = 9999, Kind = "companion", Name = "Bram", Faction = -1 };
        Check(march.Greeting(comp).Contains("been through a helm"), "companions acknowledge the captain's road");

        // Without the creator nothing changes.
        var plain = Campaign.New(77);
        Check(plain.Captain.Origin == "" && plain.Captain.Visage == -1 && plain.Me.Name == "You" && Rules.CaptainType(plain.Captain).Look.Visage == -1, "a campaign without the creator is the plain captain");
    }

    /// Every man's body is his own, rolled from his people and his seed (the Skar a good head over the rest), and the same
    /// man keeps it; the captain's sliders move his body about his people's average; a lord carries his; all survive packing.
    static void Physiques()
    {
        string[] peoples = { "azure", "crimson", "northern", "southern", "steppe", "league", "order", "common" };
        var mean = peoples.ToDictionary(p => p, p => Enumerable.Range(0, 400).Average(s => Physique.Born(p, s).Height));
        float others = peoples.Where(p => p != "northern").Max(p => mean[p]);
        Check(mean["northern"] > others * 1.12f, $"the Skar stand a good chunk over every other people ({mean["northern"]:0.000} vs {others:0.000})");
        var azure = Enumerable.Range(0, 400).Select(s => Physique.Born("azure", s)).ToList();
        Check(azure.Max(p => p.Height) - azure.Min(p => p.Height) > 0.12f && azure.Select(p => p.Heft).Distinct().Count() > 300 && azure.Select(p => p.Breadth).Distinct().Count() > 300,
            "men of one people differ in height, frame and weight");
        Check(Physique.Born("azure", 7) == Physique.Born("azure", 7) && Physique.Born("azure", 7, woman: true).Height < Physique.Born("azure", 7).Height, "a man keeps his body; a woman stands shorter");
        var any = Physique.Born("northern", 3);
        var back = Physique.Unpack(any.Pack());
        Check(MathF.Abs(back.Height - any.Height) < 0.002f && MathF.Abs(back.Breadth - any.Breadth) < 0.002f && MathF.Abs(back.Heft - any.Heft) < 0.002f && Physique.Unpack(-1) == Physique.Plain, "a body survives packing");

        int skar = Enumerable.Range(0, Factions.All.Count).First(f => Factions.CultureOf(f) == "northern");
        int brevon = Enumerable.Range(0, Factions.All.Count).First(f => Factions.CultureOf(f) == "azure");
        Physique Captain(int realm, float h = 0.5f, float b = 0.5f, float k = 0.5f) =>
            Physique.Of(Rules.CaptainType(Origins.Preview(new CaptainMaking { Realm = realm, Height = h, Breadth = b, Heft = k })).Look);
        Check(Captain(skar).Height > Captain(brevon).Height * 1.12f, "a Skar captain of average make stands well over a Brevon one");
        Check(Captain(brevon, h: 0).Height < Captain(brevon).Height && Captain(brevon, h: 1).Height > Captain(brevon).Height, "the height slider moves the captain about his people's average");
        Check(Captain(skar, h: 0).Height > Captain(brevon).Height, "even a short Skar is taller than an average Brevon");
        Check(Captain(brevon, b: 1).Breadth > Captain(brevon).Breadth && Captain(brevon, k: 0).Heft < Captain(brevon).Heft, "the frame and weight sliders shape the body");
        var c = Campaign.New(91, brevon, new CaptainMaking { Realm = brevon, Height = 0.9f, Heft = 0.2f });
        var saved = new Campaign(CampaignState.Deserialize(c.S.Serialize()));
        Check(Physique.Of(Rules.CaptainType(saved.Captain).Look) == Physique.Of(Rules.CaptainType(c.Captain).Look) && saved.Captain.Likeness!.Height == 0.9f, "the captain's body survives a save");

        var b = new Battle(5);
        var men = b.Units.Where(u => u.Type.Look.Face == "man" && !u.IsPlayer).Take(60).ToList();
        var bodies = men.Select(u => Physique.Of(u, Variety.Of(u))).ToList();
        Check(bodies.Distinct().Count() > 40, "the men of a battle each have their own body");
        Check(men.Select(u => Physique.Of(u, Variety.Of(u))).SequenceEqual(bodies), "a man's body holds from frame to frame");
        Check(b.Units.Where(u => u.Type.Look.Face != "man").All(u => Physique.Of(u, u.Type.Look) == Physique.Plain), "creatures keep their own shape");
    }
}

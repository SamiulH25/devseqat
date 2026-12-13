using Microsoft.Xna.Framework;
namespace Ironfield;

/// The captain's gear as things (docs/archive/COMPANY.md C9-C11).
public static partial class SelfTest
{
    /// C9: an old save's owned ids become plain pieces; quality scales a piece's numbers and price; a smith's mark reaches the
    /// captain's Mods in battle (the weapon's only while in hand); an overloaded baggage slows the march; a weapon counts its
    /// kills and earns a name; and pieces survive a save.
    /// Weapons made of parts (docs/archive/WEAPON_PARTS.md): a recipe of its own parts changes nothing, and a longer,
    /// heavier head reaches further and swings slower.
    static void WeaponRecipes()
    {
        // Every weapon is put together from parts, and no troop kit brings its own.
        foreach (var w in Weapons.All) Check(w.Recipe.Length > 0, $"{w.Id}: no recipe");
        var baked = string.Concat(Directory.GetFiles(Path.Combine("Data", "meshes"), "*.bin").Select(f => System.Text.Encoding.Latin1.GetString(File.ReadAllBytes(f))));
        Check(!System.Text.RegularExpressions.Regex.IsMatch(baked, "kit_[a-z0-9_]+_(weapon|blade|lance)_[abc]_"), "a kit mesh pack carries its own weapon");

        var sword = Weapons.Of("sword");
        var plain = Gear.Piece("weapon", "sword");
        var shape = Weapons.Shape(sword);
        var same = plain.Make("sword", shape, shape);
        Check(same.Damage == plain.Damage && same.Reach == plain.Reach && same.Windup == plain.Windup && same.Recover == plain.Recover && same.Pierce == plain.Pierce, "a weapon's own parts leave its numbers alone");
        var big = new WeaponDef { Recipe = sword.Recipe.Select(r => r.StartsWith("blade") ? r + "*1.2" : r).ToArray() };
        var long_ = plain.Make("sword", shape, Weapons.Shape(big));
        Check(long_.Reach > plain.Reach && long_.Windup > plain.Windup && long_.Damage >= plain.Damage, $"a longer blade reaches further and swings slower ({long_.Reach} {long_.Windup} {long_.Damage})");
        foreach (var w in Weapons.All.Where(w => !w.LooksOnly))
            Check(Weapons.Shape(w) is { Tip: > 0, Mass: > 0, Inertia: > 0 }, $"{w.Id}: its recipe adds up");
        var own = Troops.All.Where(t => !t.Wild && Weapons.Of(t.Look.Weapon).Base != "").ToList();
        Check(own.Count > 100, $"the peoples' troops carry their own makes ({own.Count})");
        string Of(UnitType t) => t.Culture == "bandit" ? Campaign.OutlawHome(t.Id) ?? t.Culture : t.Culture; // an outlaw carries what their land makes
        Check(own.Where(t => Weapons.Of(t.Look.Weapon).People.Length > 0).All(t => Weapons.Of(t.Look.Weapon) is var m && m.People.Any(p => Of(t) == p || Of(t).StartsWith(p + "_"))), "only their own people's");
        var kit = MeshKit3D.TryLoad();
        var unbuilt = Weapons.All.Where(w => w.Recipe.Length > 0 && kit!.Get("made_" + w.Id).Length == 0).Select(w => w.Id).ToList();
        Check(unbuilt.Count == 0, "every recipe is modelled: " + string.Join(", ", unbuilt));
    }

    static void QadirKits()
    {
        var kit = MeshKit3D.TryLoad()!;
        Check(Troops.All.Count(t => MeshKit3D.KitsOf(t.Look).Body.StartsWith("qadir_")) == 20, "Qadir's company, crew and regional kits");
        Check(Campaign.NobleTroop("southern", false) == "ghulam_foot" && Campaign.NobleTroop("southern", true) == "ghulam_foot", "one Qadir noble line");
        Check(Campaign.UpNobleLine("ghulam_foot", 5) == "mamluk_foot" && Rules.TroopRole("ghulam_foot") == "archers", "the powder company promotes to Proofmasters");
        Check(new[] { "qadir_spears", "sun_javelins", "naffatun" }.Select(id => Troops.Get(id).Ammo).SequenceEqual(new[] { 3, 4, 5 }), "each fire-pot promotion adds a flask");
        var campaign = Campaign.New(11);
        var castle = campaign.S.Settlements.First(s => s.Kind == SettlementKind.Castle && Factions.PeopleOf(s.Culture) == "southern");
        campaign.Captain.Contract = castle.Faction;
        campaign.Captain.Renown = 200;
        campaign.S.Gold = 5000;
        castle.Nobles = 4;
        Check(campaign.RecruitNobles(castle, false, 2) == null && castle.Nobles == 2 && campaign.S.Gold < 5000
            && campaign.Player.Companies.Any(c => Rules.RoleOf(c) == "archers" && c.Stacks.Any(x => x.Troop == "ghulam_foot" && x.Men >= 2)), "a Qadir castle recruits powder cadets into a ranged company");
        Check(Troops.All.All(t => !t.UpgradesTo.Contains(Campaign.GreatBeast)), "no drill makes a Great Beast");
        var town = campaign.S.Settlements.First(Campaign.SellsBeast);
        campaign.S.Gold = Campaign.BeastPrice + 10;
        Check(campaign.BuyGreatBeast(town) == null && campaign.S.Gold == 10 && !campaign.BeastReady(town)
            && campaign.Player.Companies.Any(c => c.Stacks.Any(x => x.Troop == Campaign.GreatBeast && x.Men == 1)), "a Qadir town sells one Great Beast");
        int shots = 0;
        foreach (var id in new[] { "ghulam_foot", "faris_foot", "mamluk_foot" })
        {
            var t = Troops.Get(id);
            shots++;
            Check(t.Noble && t.Muster == 4 && t.Ammo == shots && t.Blade is { Ammo: 0 } && t.Blade.Bowed == t, $"{id}: charges and mace");
            var gun = kit.Resolve(t.Look);
            var mace = kit.Resolve(t.Blade!.Look);
            Check(gun.Weapon.Length > 0 && mace.Weapon.Length > 0 && gun.Weapon != mace.Weapon, $"{id}: different hand meshes");
        }
        var b = Battle.Empty(5);
        var squad = b.AddSquad(0, Troops.Get("ghulam_foot"), 3, Microsoft.Xna.Framework.Vector2.Zero, 3, Microsoft.Xna.Framework.Vector2.UnitY);
        b.AddSquad(1, Troops.Get("brigands"), 6, new(0, 24), 6, -Microsoft.Xna.Framework.Vector2.UnitY);
        bool fired = false;
        for (int i = 0; i < 360; i++)
        {
            b.Update(1 / 60f);
            fired |= b.Arrows.Any(p => p.Powder);
        }
        Check(fired && squad.Units.Any(u => u.Ammo == 0 && u.Type.Bowed != null), "cadets spend a shot and draw the mace");

        // A ball goes through a shield an arrow would stick in.
        var v = Battle.Empty(5);
        var gunner = v.AddSquad(0, Troops.Get("ghulam_foot"), 1, Microsoft.Xna.Framework.Vector2.Zero, 1, Microsoft.Xna.Framework.Vector2.UnitY).Units[0];
        var guard = v.AddSquad(1, Troops.Get("brevon_fyrd"), 1, new(0, 12), 1, -Microsoft.Xna.Framework.Vector2.UnitY).Units[0];
        float hp = guard.Hp;
        v.Hit(gunner, guard, gunner.Type.Damage, true, region: HitRegion.Shield);
        Check(guard.Type.HasShield && guard.Hp < hp && guard.StuckArrows == 0, "a ball goes through a shield");
    }

    /// A troop's kit (Mesh3D.Kits.cs) is in the pack, whole in every mix, and lighter at a distance.
    static void TroopKits()
    {
        var kit = MeshKit3D.TryLoad()!;
        // A modelled piece is one thing: the captain who buys it wears its model and its numbers.
        var worn = Gear.All.Where(g => g.Wears != "").ToList();
        Check(worn.Count >= 40, $"the armourers sell the modelled pieces ({worn.Count})");
        var captain = new CaptainState();
        captain.Kit.Body = "brevon_oriflamme_coat";
        var dressed = Rules.CaptainType(captain);
        var drawn = kit.Resolve(dressed.Look);
        Check(drawn.Kit == "brevon_oriflamme" && drawn.HelmKit == "" && dressed.Armor > Rules.CaptainType(new CaptainState()).Armor, "a bought coat is drawn and protects, his own helm kept");
        // A pool is as big as the pack makes it: a fourth helm added to a kit is counted and worn.
        var levy = kit.Resolve(Troops.All.First(t => MeshKit3D.KitsOf(t.Look).Body == "brevon_levy").Look);
        int before = kit.Makes("kit_brevon_levy_helm_").Length;
        kit.Parts["kit_brevon_levy_helm_d_helm"] = kit.Parts["kit_brevon_levy_helm_a_helm"];
        kit.CountMakesAgain();
        Check(kit.Makes("kit_brevon_levy_helm_").Length == before + 1 && Enumerable.Range(0, MeshKit3D.KitMixes).Any(i => kit.MakeOf(levy, "helm", i) == 'd'), "a new make joins the pool");
        kit.Parts.Remove("kit_brevon_levy_helm_d_helm");
        kit.CountMakesAgain();
        var wearers = Troops.All.Where(t => MeshKit3D.KitsOf(t.Look).Body.Length > 0).ToList();
        Check(MeshKit3D.Kits.Keys.All(k => wearers.Any(t => MeshKit3D.KitsOf(t.Look).Body == k)), "every kit has a troop that wears it");
        foreach (var t in wearers)
        {
            var lm = kit.Resolve(t.Look);
            Check(lm.Kit == MeshKit3D.KitsOf(t.Look).Body, $"{t.Id}: kit {MeshKit3D.KitsOf(t.Look).Body} is in the pack");
            for (int mix = 0; mix < MeshKit3D.KitMixes; mix++)
            {
                var m = kit.Mix(lm, mix);
                var parts = new[] { m.Chest, m.Skirt, m.Belt, m.Shoulders, m.PauldronL, m.PauldronR, m.Helm, m.UArm, m.FArm, m.Thigh, m.Shin, m.Weapon, m.Shield };
                // Not every kit has shoulder pieces or a shield.
                Check(parts.Where(p => p != m.PauldronL && p != m.PauldronR && p != m.Shield).All(p => p.Length > 0), $"{t.Id} mix {mix}: every part is there {string.Join(',', parts.Select(p => p.Length))}");
                int near = parts.Sum(p => p.Length) / 3, far = parts.Sum(p => kit.ForLod(p, 0.5f).Length) / 3, tiny = parts.Sum(p => kit.ForLod(p, 0.1f).Length) / 3;
                Check(near < 4500 && far < 2600 && tiny < 1600 && tiny < far && far < near, $"{t.Id} mix {mix}: cheap enough ({near}, {far}, {tiny} triangles)");
            }
            var traits = MeshKit3D.Kits[lm.Kit];
            Check(Enumerable.Range(0, MeshKit3D.KitMixes).All(i => kit.MakeOf(lm, "helm", i) is var h && (h == '\0' || kit.Mix(lm, i).FullEnclosedHelm != (traits.Open(h) || traits.Bare(h)))), $"{t.Id}: an open helm shows the man's own face");
            Check((lm.LanceBanner > 0) == t.Look.Weapon.Contains("lance"), $"{t.Id}: a rider's lance flies the company's banner");
            Check(!t.HasShield || lm.ShieldKind == "shield_kit", $"{t.Id}: a man with a shield carries the kit's");
            foreach (var slot in new[] { "helm", "torso", "arms", "legs" })
            {
                var seen = Enumerable.Range(0, MeshKit3D.KitMixes).Select(i => kit.MakeOf(lm, slot, i)).Where(c => c != '\0').Distinct().Count();
                Check(seen == kit.Makes($"kit_{(slot == "helm" ? lm.HelmKit : lm.Kit)}_{slot}_").Length, $"{t.Id}: every make of the {slot} is worn by someone");
            }
        }
    }

    /// A man fights by the weapon he is dealt, from all his troop's arsenal.
    static void WeaponPools()
    {
        var t = Troops.Get("cutthroats").Clone();
        t.Pool = Troops.Arm(t, "spear", "daneaxe", "sword+round");
        Check(t.Pool.Length == 3 && t.Pool.All(u => u.Id == t.Id), $"a troop's arsenal is itself with other weapons: {string.Join("; ", Troops.Validate())} ({t.Pool.Length})");
        Check(t.Pool.Select(u => (u.Damage, u.Reach, u.Windup)).Distinct().Count() == 3 && t.Pool[0].Reach > t.Pool[2].Reach, "each fights as what he holds does");
        Check(!t.Pool[1].HasShield && t.Pool[2].HasShield, "two hands leave no shield; a shield is taken up with a one-handed weapon");
        var battle = new Battle(7);
        var men = Enumerable.Range(0, 80).Select(_ => battle.Spawn(t, 0, null, Vector2.Zero)).ToList();
        Check(men.Select(u => u.Type.Look.Weapon).Distinct().Count() == 4, "a company is dealt every arm in the pool");
        var again = new Battle(7);
        Check(men.All(u => again.Spawn(t, 0, null, Vector2.Zero).Type == u.Type), "the same seed arms the same men");
    }

    /// A weapon's grade: what it hits for, what it costs and sells for, who may buy and wield it; armour reads far apart.
    static void WeaponTiers()
    {
        var c = Campaign.New(23);
        var cap = c.Captain;
        var sword = Gear.Get("arming_sword");
        cap.Kit.Weapon = sword.Id; cap.Kit.Body = "mail"; cap.Kit.Helm = "kettle_hat";
        var hits = new float[6];
        for (int tier = 1; tier <= 5; tier++)
        {
            cap.Baggage.RemoveAll(i => i.Def == sword.Id);
            cap.Baggage.Add(new GearItem { Def = sword.Id, Tier = tier });
            hits[tier] = Rules.CaptainType(cap).Damage;
        }
        Check(Enumerable.Range(2, 4).All(t => hits[t] > hits[t - 1] * 1.18f), $"each grade hits much harder ({string.Join(" ", hits.Skip(1).Select(h => h.ToString("0")))})");
        var asked = Enumerable.Range(1, 5).Select(t => Campaign.PriceOf(sword, ItemQuality.Plain, 0, t)).ToList();
        Check(asked[1] == sword.Cost && asked[3] > 5000 && asked[4] > 25000, $"prices climb steeply ({string.Join(" ", asked)})");
        Check(Campaign.SellPrice(sword, new GearItem { Def = sword.Id, Tier = 5 }) < asked[4] / 40, "a spoil fetches little beside the asking price");
        c.S.Gold = 1_000_000;
        cap.Baggage.Clear();
        Check(c.CannotBuy(sword, tier: 4) != null && c.CannotUse(sword, 5)!.Contains("ARMS"), "the best asks rank and skill");
        Check(Campaign.ItemName(new GearItem { Def = sword.Id, Tier = 4 }, sword) == "Knight's arming sword", "the grade is in the name");

        // What it takes to cut down a mailed man in a kettle hat, grade by grade, and by what he wears.
        cap.Kit.Body = "mail";
        float Hits(float damage, string body, BlowKind kind)
        {
            cap.Kit.Body = body;
            var t = Rules.CaptainType(cap);
            return MathF.Ceiling(t.MaxHp / Battle.CoatSoak(t.Torso.Coat, kind, damage, t.Torso.Armor, 0));
        }
        Console.WriteLine("  hits to fell a mailed man by grade: " + string.Join(" ", hits.Skip(1).Select(h => Hits(h, "mail", BlowKind.Cut))));
        foreach (var body in new[] { "tunic", "bear_pelt", "gambeson", "mail", "brigandine", "plate", "lords_harness" })
            Console.WriteLine($"  {body}: shown {Armour.ShownPiece(Gear.Get(body)):0}, soldier's sword cut/pierce/blunt {Hits(hits[2], body, BlowKind.Cut)}/{Hits(hits[2], body, BlowKind.Pierce)}/{Hits(hits[2], body, BlowKind.Blunt)}");
        Check(Hits(hits[2], "mail", BlowKind.Cut) >= Hits(hits[2], "bear_pelt", BlowKind.Cut) * 1.7f, "mail takes far more cutting than a pelt");
    }

    static void GearItems()
    {
        // Migration: Owned ids (before C9) become plain items, the list is emptied, unknown ids are dropped.
        var c = Campaign.New(23);
        var st = c.S;
        st.Captain.Kit.Owned.AddRange(new[] { "boar_spear", "plate", "no_such_piece" });
        st.Captain.Baggage.Clear();
        var moved = new Campaign(st);
        Check(moved.Owns("boar_spear") && moved.Owns("plate") && st.Captain.Kit.Owned.Count == 0, "an old save's owned gear becomes pieces in the baggage");
        Check(st.Captain.Baggage.All(i => i.Quality == ItemQuality.Plain && Gear.Find(i.Def) != null), "as plain pieces, and nothing unknown");

        // Quality: a fine sword hits harder than a plain one, a worn one softer, and costs more.
        c = Campaign.New(23);
        var cap = c.Captain;
        cap.Kit.Weapon = "arming_sword"; cap.Kit.Body = "gambeson";
        float Hit(ItemQuality q)
        {
            cap.Baggage.RemoveAll(i => i.Def == "arming_sword");
            if (q != ItemQuality.Plain) cap.Baggage.Add(new GearItem { Def = "arming_sword", Quality = q });
            return Rules.CaptainType(cap).Damage;
        }
        float worn = Hit(ItemQuality.Worn), plain = Hit(ItemQuality.Plain), fine = Hit(ItemQuality.Fine), master = Hit(ItemQuality.Masterwork);
        Check(worn < plain && plain < fine && fine < master, $"make scales the blow ({worn:0.0} < {plain:0.0} < {fine:0.0} < {master:0.0})");
        float Arm(ItemQuality q) { cap.Baggage.RemoveAll(i => i.Def == "gambeson"); if (q != ItemQuality.Plain) cap.Baggage.Add(new GearItem { Def = "gambeson", Quality = q }); return Rules.CaptainType(cap).Armor; }
        Check(Arm(ItemQuality.Worn) < Arm(ItemQuality.Plain) && Arm(ItemQuality.Plain) < Arm(ItemQuality.Masterwork), "make scales body armour upward too");
        Check(Gear.Get("claymore").TwoHanded && Gear.Get("varangian_axe").TwoHanded, "two-handed weapons require two hands");
        var spear = Gear.Get("boar_spear");
        Check(Campaign.PriceOf(spear, ItemQuality.Fine) > spear.Cost && Campaign.PriceOf(spear, ItemQuality.Fine, 1) > Campaign.PriceOf(spear, ItemQuality.Fine), "a finer piece and a mark cost more");
        c.S.Gold = 5000;
        Check(c.BuyGear(spear, ItemQuality.Fine, "keen") == null && Campaign.ItemOf(cap, "boar_spear") is { Quality: ItemQuality.Fine } bought && bought.Marks.Contains("keen") && bought.From.StartsWith("bought"),
            "a fine piece bought carries its mark and where it came from");
        Check(c.SellGear(Gear.Get("boar_spear")) == "TAKE IT OFF FIRST", "worn pieces are not sold");
        Check(Campaign.MarksFor("weapon").Any() && Campaign.MarksFor("horse").Any() && !Campaign.MarksFor("weapon").Any(e => e.Id == "sure_seated"), "marks fit their slots");

        // A mark reaches the battle: in hand, the keen spear's edge is on the captain; swap to the side weapon and it is not.
        c.Equip("worn_blade"); c.Equip("boar_spear", side: true);
        var o = new BattleOptions().WithCaptain(cap);
        var b = Battle.Empty(31, o);
        Check(b.Player.Mods.Damage == 0, "the sword in hand has no mark");
        c.Equip("boar_spear");
        b = Battle.Empty(31, new BattleOptions().WithCaptain(cap));
        Check(MathF.Abs(b.Player.Mods.Damage - Effects.Get("keen").Damage) < 1e-4f, "the keen spear in hand: its edge rides on the captain's Mods");

        // Baggage: over the room, the march slows; nothing is thrown away.
        c = Campaign.New(24);
        float free = c.Speed(c.Player);
        c.S.Goods["arms"] = (c.BaggageRoom() + 5) * 10;
        Check(c.BaggageLoad() > c.BaggageRoom() && c.Speed(c.Player) < free * 0.95f, $"an overloaded baggage slows the march ({c.Speed(c.Player):0.00} against {free:0.00})");
        Check(c.S.Goods["arms"] == (c.BaggageRoom() + 5) * 10, "and nothing is thrown away");
        c.Player.Horses += 6;
        Check(c.BaggageRoom() > Balance.Get().BaggageBase, "spare horses carry more");

        // A piece's story: the weapon in hand counts kills; fifty earn it a name; the name and make survive a save.
        c = Campaign.New(25);
        cap = c.Captain;
        var sword = Campaign.Own(cap, "arming_sword", ItemQuality.Fine, "keen")!;
        Check(c.NameItem(sword, "Wolfsbane") != null, "an untried blade has no name to earn");
        sword.Kills = Campaign.NameAtKills;
        Check(c.NameItem(sword, "Wolfsbane") == null && sword.Quality == ItemQuality.Named && Campaign.ItemName(sword, Gear.Get("arming_sword")) == "Wolfsbane", "fifty kills and it takes the name you give it");
        var back = CampaignState.Deserialize(c.S.Serialize());
        var again = Campaign.ItemOf(back.Captain, "arming_sword");
        Check(again is { Name: "Wolfsbane", Quality: ItemQuality.Named, Kills: Campaign.NameAtKills } && again.Marks.SequenceEqual(new[] { "keen" }), "pieces survive a save round trip");
    }

    /// C10: the kit changes anywhere: wear, carry second, take off (refused for the main hand), leave behind (refused when worn,
    /// named or free); every refusal changes nothing.
    static void InventoryActions()
    {
        var c = Campaign.New(26);
        var cap = c.Captain;
        var k = cap.Kit;
        Check(c.Wardrobe().All(g => c.Owns(g.Id)) && c.Wardrobe().Any(g => g.Id == "worn_blade"), "the wardrobe is what you own, the free kit with it");
        Check(c.TakeOff("weapon") != null && k.Weapon == "worn_blade", "the main hand always holds a weapon");
        cap.Skills["Arms"] = 60;
        Campaign.Own(cap, "arming_sword");
        Check(c.Equip("arming_sword", side: true) == null && k.Side == "arming_sword", "equipping a second weapon sets the side slot");
        Check(c.TakeOff("side") == null && k.Side == "" && c.TakeOff("side") != null, "the second weapon comes off, once");
        string free = Gear.InSlot("helm").First(g => g.Free).Id;
        Campaign.Own(cap, "great_helm");
        Check(c.Equip("great_helm") == null && k.Helm == "great_helm", "a piece in the baggage goes on away from any market");
        Check(c.DropItem("great_helm") == "TAKE IT OFF FIRST" && c.Owns("great_helm"), "a worn piece is not left behind");
        Check(c.TakeOff("helm") == null && k.Helm == free, "taking off the helm puts the plain one back on");
        Check(c.TakeOff("helm") == "NOTHING TO TAKE OFF", "nothing more to take off");
        Check(c.DropItem("great_helm") == null && !c.Owns("great_helm"), "a piece not worn can be left behind");
        Check(c.DropItem("worn_blade") != null && c.Owns("worn_blade"), "the free kit is never lost");
        var named = Campaign.Own(cap, "boar_spear")!;
        named.Kills = Campaign.NameAtKills;
        c.NameItem(named, "Greyfang");
        Check(c.DropItem("boar_spear") == "A NAMED PIECE IS NOT LEFT BEHIND", "a named piece is never left behind");
        Check(c.Equip("boar_spear", side: true) == null && k.Side == "boar_spear", "carry it second from the baggage");
    }

    /// C11: spoils come better made from greater foes; falling batters a piece (it fights a make lower) and a smith mends it;
    /// the smith raises a make for crowns and goods, refuses a horse, masterwork outside a great town and an unfit mark.
    static void GearSources()
    {
        var c = Campaign.New(27);
        float Mean(bool lord, bool great) => (float)Enumerable.Range(0, 400).Average(_ => (int)c.SpoilMake(lord, great, true));
        float brigand = Mean(false, false), lord = Mean(true, false), champion = Mean(true, true);
        Check(brigand < lord && lord < champion, $"spoils come better made from greater foes ({brigand:0.00} < {lord:0.00} < {champion:0.00})");
        Check(Enumerable.Range(0, 200).All(_ => c.SpoilMake(true, true, false) >= ItemQuality.Fine), "a champion's gear is fine or better");

        // Battered: a fine sword battered fights as a plain one, until mended.
        var cap = c.Captain;
        cap.Kit.Weapon = "arming_sword";
        var sword = Campaign.Own(cap, "arming_sword", ItemQuality.Fine)!;
        float fine = Rules.CaptainType(cap).Damage;
        sword.Battered = true;
        float battered = Rules.CaptainType(cap).Damage;
        cap.Baggage.Remove(sword);
        float plain = Rules.CaptainType(cap).Damage;
        cap.Baggage.Add(sword);
        Check(MathF.Abs(battered - plain) < 1e-3f && battered < fine, $"a battered piece fights one make lower ({battered:0.0} against {fine:0.0})");

        // The smith: only where there is one.
        c.Player.Pos = new Microsoft.Xna.Framework.Vector2(-9999, -9999);
        Check(c.Mend(sword) == "NO SMITH HERE", "no smith out on the road");
        var town = c.S.Settlements.First(s => s.Kind == SettlementKind.Town && !c.Refuses(s));
        c.Player.Pos = town.Pos;
        c.S.Gold = 5000;
        Check(c.Improve(sword) == "MEND IT FIRST", "a battered piece is mended before it is bettered");
        float gold = c.S.Gold;
        Check(c.Mend(sword) == null && !sword.Battered && c.S.Gold == gold - Campaign.MendCost(Gear.Get("arming_sword")), "the smith mends it for a tenth of its price");
        // Improving: goods lots are needed; a great town's smith for masterwork.
        c.S.Goods.Clear();
        Check(c.Improve(sword)!.Contains("LOTS OF ARMS"), "raising a make needs lots of arms");
        c.S.Goods["arms"] = 10;
        town.Prosperity = 30; town.Buildings.Remove("market");
        Check(c.Improve(sword) == "MASTERWORK NEEDS A GREAT TOWN'S SMITH", "masterwork needs a great town's smith");
        town.Prosperity = 80;
        var (crowns, _, lots) = Campaign.ImproveCost(Gear.Get("arming_sword"), ItemQuality.Fine);
        gold = c.S.Gold;
        Check(c.Improve(sword) == null && sword.Quality == ItemQuality.Masterwork && c.S.Gold == gold - crowns && c.S.Goods["arms"] == 10 - lots, "a great town's smith makes it masterwork for crowns and lots");
        Check(c.Improve(sword) == "NO SMITH CAN BETTER IT", "nothing betters a masterwork");
        // Marks: one that fits, struck anew; a horse cannot be forged.
        Check(c.Remark(sword, "sure_seated") == "THAT MARK DOES NOT FIT IT", "a horse's mark does not fit a sword");
        Check(c.Remark(sword, "keen") == null && c.Remark(sword, "balanced") == null && sword.Marks.Count == 2, "a masterwork takes two marks");
        Check(c.Remark(sword, "keen") == "IT BEARS THAT MARK", "not the same mark twice");
        var horse = c.SmithItem(cap.Kit.Horse);
        Check(c.CannotImprove(horse) == "A HORSE IS BRED, NOT FORGED", "a horse is bred, not forged");
        // A free starting piece improved becomes a thing in the baggage.
        var helm = c.SmithItem(cap.Kit.Helm);
        c.S.Goods["armour"] = 5;
        Check(c.Improve(helm) == null && Campaign.ItemOf(cap, cap.Kit.Helm) is { Quality: ItemQuality.Fine }, "a plain starting helm made fine joins the baggage");
    }

    /// KT6 (See it): every soldier's kit lists piece by piece with effects, skills format cleanly, and promotions report kit changes.
    static void TroopKitDisplay()
    {
        var sh = Troops.Get("manor_foot");
        var maa = Troops.Get("men_at_arms");
        var kit = Fighter.KitList(sh);
        Check(kit.Count >= 4 && kit.Any(x => x.Slot == "WEAPON" && x.Effect.Contains("DMG"))
            && kit.Any(x => x.Slot == "SHIELD" && x.Effect.Contains("BLK"))
            && kit.Any(x => x.Slot == "BODY" && x.Effect.Contains("ARM")), "shieldmen list weapon, shield and armour pieces with effects");
        Check(Fighter.KitLine(sh).Contains("ARMING SWORD") && Fighter.KitLine(sh).Contains("GAMBESON"), "hover kit line names the worn pieces");
        Check(Fighter.SkillsLine(maa).Contains("ARMS 40") && Fighter.SkillsLine(maa).Contains("RIDING 0") && Fighter.SkillsLine(maa).Contains("BOW 0"), "skills line shows all three skills");
        var changes = Fighter.KitChanges(sh, maa);
        Check(changes.Count > 0 && changes.Any(x => x.Text.Contains("ARM +") && x.Sign > 0), "promotion from shieldmen to men-at-arms lists armour gains");
        var troll = Troops.Get("troll");
        Check(Fighter.KitList(troll).Count == 0 && Fighter.KitLine(troll) == "" && Fighter.SkillsLine(troll) == "", "wild creatures have no kit or skills lines");
    }

    /// Company storage: duplicate item instances, baggage wagons, road goods jettisoning, keep vault, and baked item sprites.
    static void CompanyStorage()
    {
        var c = Campaign.New(28);
        c.S.Gold = 5000;
        c.Captain.Skills["Arms"] = 40;
        // Duplicate item instances: own two arming swords of different make/marks, equip one, sell the other.
        var wornBlade = c.AddItem("arming_sword", ItemQuality.Worn, "", "taken from a brigand");
        var fineBlade = c.AddItem("arming_sword", ItemQuality.Fine, "keen", "forged in a town");
        Check(wornBlade.Id > 0 && fineBlade.Id > 0 && wornBlade.Id != fineBlade.Id, "each item instance gets a unique id");
        Check(c.EquipItem(fineBlade) == null && Campaign.ItemInSlot(c.Captain, "weapon") == fineBlade, "equipping a specific instance binds that exact item");
        Check(Campaign.IsWorn(c.Captain, fineBlade) && !Campaign.IsWorn(c.Captain, wornBlade), "only the equipped copy counts as worn");
        Check(Campaign.MarkMods(c.Captain, false).Damage > 0, "the equipped copy's mark applies");
        Check(c.SellGearItem(fineBlade) == "TAKE IT OFF FIRST", "cannot sell the worn copy");
        Check(c.SellGearItem(wornBlade) == null && !c.Captain.Baggage.Contains(wornBlade) && c.Captain.Baggage.Contains(fineBlade), "can sell the unworn duplicate while wearing the other");

        // Baggage wagons & load breakdown.
        var town = c.S.Settlements.First(s => s.Kind == SettlementKind.Town && !c.Refuses(s));
        int baseRoom = c.BaggageRoom();
        Check(c.BuyWagon(town) == null && c.Player.Wagons == 1 && c.BaggageRoom() > baseRoom, "buying a wagon expands baggage room");
        c.S.Goods["arms"] = 25;
        var bd = c.BaggageLoadBreakdown();
        Check(bd.Goods == 3 && bd.Room == c.BaggageRoom(), "load breakdown counts goods lots cleanly");
        Check(c.DropGoods("arms", 10) == null && c.S.Goods["arms"] == 15, "excess goods can be dropped on the road");
        Check(c.SellWagon(town) == null && c.Player.Wagons == 0, "wagons can be sold back in town");

        // Keep vault at an owned settlement.
        var castle = c.S.Settlements.First(s => s.Kind == SettlementKind.Castle);
        var spare = c.AddItem("boar_spear", ItemQuality.Masterwork, "balanced", "gift");
        Check(c.StoreItem(castle, spare) != null, "cannot store in a castle you do not own");
        castle.Owner = c.Player.Id;
        c.Player.Pos = castle.Pos;
        Check(c.VaultAt() == castle, "standing at your own castle opens its vault");
        Check(c.StoreItem(castle, fineBlade) == "TAKE IT OFF FIRST", "cannot store a worn item");
        Check(c.StoreItem(castle, spare) == null && castle.Vault.Contains(spare) && !c.Captain.Baggage.Contains(spare), "spare gear moves into the keep vault");
        Check(c.StoreGoods(castle, "arms", 10) == null && castle.VaultGoods["arms"] == 10 && c.S.Goods["arms"] == 5, "goods move into the keep vault");
        // Survives save round-trip.
        var back = new Campaign(CampaignState.Deserialize(c.S.Serialize()));
        var backCastle = back.S.Settlements.First(s => s.Id == castle.Id);
        Check(backCastle.Vault.Count == 1 && backCastle.Vault[0].Def == "boar_spear" && backCastle.VaultGoods["arms"] == 10, "vault gear and goods survive a save");
        Check(back.TakeStoredItem(backCastle, backCastle.Vault[0]) == null && back.Captain.Baggage.Any(i => i.Def == "boar_spear"), "taking an item returns it to baggage");
        Check(back.TakeStoredGoods(backCastle, "arms", 10) == null && back.S.Goods["arms"] == 15, "taking goods returns them to baggage");

        // Baked item sprites exist in the atlas for every goods kind and store icon.
        var sheet = new SpriteSheet();
        foreach (var k in Campaign.GoodsKinds) Check(sheet.Rects.ContainsKey($"goods.{k.Id}/n"), $"goods sprite goods.{k.Id}/n exists");
        foreach (var k in new[] { "food", "horse", "wagon", "vault" }) Check(sheet.Rects.ContainsKey($"store.{k}/n"), $"store sprite store.{k}/n exists");
    }

    /// Unified market (buying/selling goods, gear instances with buyback, horses, food) and overhauled battle loot
    /// (meaningful coin/goods/food/salvaged gear from parties, guaranteed trophies from great beasts, auto-resolve horses).
    static void UnifiedMarketAndLoot()
    {
        var c = Campaign.New(31);
        var town = c.S.Settlements.First(s => s.Kind == SettlementKind.Town && !c.Refuses(s));
        var castle = c.S.Settlements.First(s => s.Kind == SettlementKind.Castle && !c.Refuses(s));
        var village = c.S.Settlements.First(s => s.Kind == SettlementKind.Village && !c.Refuses(s));
        c.Player.Pos = town.Pos;
        c.S.Gold = 5000;
        c.Captain.Skills["Arms"] = 40;

        // 1. Trade goods buying & selling: weekly stock never sells WantedGoods, buy > sell in same town, partial sell works.
        var stockGoods = c.MarketGoodsStock(town);
        Check(stockGoods.Count >= 3, $"town stocks multiple trade goods ({stockGoods.Count})");
        string wanted = c.WantedGoods(town);
        Check(!stockGoods.ContainsKey(wanted), "a town does not sell the good it is short of");
        string buyKind = stockGoods.Keys.First();
        var gk = Campaign.GoodsOf(buyKind);
        int buyP = c.GoodsBuyPrice(gk, town), sellP = c.GoodsPrice(gk, town);
        Check(buyP > sellP, $"buying ({buyP}) costs more than selling ({sellP}) in the same town");
        int hadStock = stockGoods[buyKind];
        float g0 = c.S.Gold;
        Check(c.BuyGoods(town, buyKind, 2) == null && c.S.Goods[buyKind] == 2 && c.S.Gold == g0 - 2 * buyP && town.MarketGoods[buyKind] == hadStock - 2, "buying goods deducts stock and gold");
        Check(c.SellGoods(town, buyKind, 1) == null && c.S.Goods[buyKind] == 1 && town.MarketGoods[buyKind] == hadStock - 1, "selling 1 lot returns it to town stock");
        Check(c.SellGoods(town) == null && c.GoodsCount == 0, "selling all empties goods");

        // 2. Unified gear market: buying duplicates, selling at town/castle, buyback, and bulk-selling worn salvage.
        var townGear = c.MarketGearStock(town);
        var castleGear = c.MarketGearStock(castle);
        Check(townGear.Count > 0 && castleGear.Count > 0, "towns and castles both stock gear instances");
        var buyItem = townGear.First(i => Gear.Get(i.Def).Rank == 0);
        int gearBefore = townGear.Count;
        Check(c.BuyMarketGear(town, buyItem, equipNow: false) == null && buyItem.Id > 0 && c.Captain.Baggage.Contains(buyItem) && town.MarketGear.Count == gearBefore - 1, "buying stocked gear moves it into baggage with an Id");
        // Sell it back and verify buyback.
        float g1 = c.S.Gold;
        int expectedPay = Campaign.SellPrice(Gear.Get(buyItem.Def), buyItem);
        Check(c.SellGearAt(town, buyItem) == null && c.S.Gold == g1 + expectedPay && !c.Captain.Baggage.Contains(buyItem) && town.MarketGear.Contains(buyItem), "selling gear pays SellPrice and adds it to merchant stock");
        Check(c.SellGearAt(village, c.AddItem("arming_sword", ItemQuality.Worn)) != null, "villages do not buy gear");
        // Bulk sell worn salvage keeps fine & worn-equipped items intact.
        var fineKeep = c.AddItem("boar_spear", ItemQuality.Fine, "keen", "looted");
        var junk1 = c.AddItem("arming_sword", ItemQuality.Worn, "", "looted");
        var junk2 = c.AddItem("round_shield", ItemQuality.Worn, "", "looted");
        Check(c.SellWornGear(castle) == null && !c.Captain.Baggage.Contains(junk1) && !c.Captain.Baggage.Contains(junk2) && c.Captain.Baggage.Contains(fineKeep), "bulk selling worn gear clears salvage and keeps fine pieces");

        // 3. Selling horses & surplus food.
        c.Player.Horses = 5;
        int townHorses = town.Horses;
        g1 = c.S.Gold;
        Check(c.SellHorses(town, 2) == null && c.Player.Horses == 3 && town.Horses == townHorses + 2 && c.S.Gold == g1 + 2 * c.HorseSellPrice, "spare horses sell back to town/castle stables");
        c.Player.Food = 10;
        g1 = c.S.Gold;
        Check(c.SellFood(town, 3) == null && MathF.Abs(c.Player.Food - 7f) < 0.01f && c.S.Gold == g1 + c.FoodSellPrice(3), "surplus provisions can be sold");

        // 4. Battle loot overhaul: bandit band drops coin, goods, provisions, AND salvaged gear into baggage.
        var rng = new Rng(new CampaignState { Seed = 77 });
        var band = new Party { Id = c.S.NextId++, Kind = PartyKind.Bandit, Name = "Redcap Raiders", Pos = c.Player.Pos, Faction = -1 };
        band.Companies.Add(c.NewCompany("brigands", "infantry", 24, 0));
        band.Companies.Add(c.NewCompany("raiders", "infantry", 12, 0));
        c.S.Parties.Add(band);
        c.Encounter = band;
        var setup = c.PrepareBattle(band);
        var res = Rules.AutoResolve(setup.Side0, setup.Side1, rng);
        int bagBefore = c.Captain.Baggage.Count;
        var rep = c.FinishBattle(res with { Winner = 0, Captain = LeaderFate.Unhurt }, setup);
        Check(rep.Loot > 20, $"beating 36 bandits yields meaningful coin ({rep.Loot:0})");
        Check(rep.Goods.Sum(x => x.Count) >= 2, $"beating 36 bandits yields multiple goods lots ({rep.Goods.Sum(x => x.Count)})");
        Check(rep.Food >= 0.5f, $"beating human foes salvages provisions ({rep.Food:0.#} days)");
        Check(rep.LootGear.Count >= 1 && c.Captain.Baggage.Count == bagBefore + rep.LootGear.Count, $"beating bandits drops salvaged gear straight into baggage ({rep.LootGear.Count})");

        // 5. Mounted foes in auto-resolve yield captured horses.
        var lord = new Party { Id = c.S.NextId++, Kind = PartyKind.Lord, Name = "Lord Vane", Pos = c.Player.Pos, Faction = 1 };
        lord.Companies.Add(c.NewCompany("men_at_arms", "infantry", 18, 0));
        lord.Companies.Add(c.NewCompany("reaver_horsemen", "horse", 18, 0));
        c.S.Parties.Add(lord);
        c.Encounter = lord;
        var lSetup = c.PrepareBattle(lord);
        var lRes = Rules.AutoResolve(lSetup.Side0, lSetup.Side1, rng, edge0: 10f);
        var lRep = c.FinishBattle(lRes with { Winner = 0, Captain = LeaderFate.Unhurt }, lSetup);
        Check(lRep.Horses > 0, $"auto-resolving against cavalry captures horses ({lRep.Horses})");

        // 6. Great beasts ALWAYS drop their trophy goods (wyvern_sting, troll_hide, bear_pelt).
        void CheckBeast(string troop, int count, string expectedGoods)
        {
            var m = new Party { Id = c.S.NextId++, Kind = PartyKind.Monster, Breed = Troops.Get(troop).Breed, Name = troop, Pos = c.Player.Pos, Faction = -1 };
            m.Companies.Add(c.NewCompany(troop, "infantry", count, 0));
            c.S.Parties.Add(m);
            c.Encounter = m;
            var ms = c.PrepareBattle(m);
            var mr = new BattleResult(0, 10, new List<CompanyResult>
            {
                new(1, m.Companies[0].Id, count, 0, 0, count, 0, new int[8], true, new[] { new StackResult(troop, count, 0, 0, count) })
            }, LeaderFate.Unhurt, LeaderFate.Slain, 0);
            var mrep = c.FinishBattle(mr, ms);
            int got = mrep.Goods.Where(g => g.Kind == expectedGoods).Sum(g => g.Count);
            Check(got >= count, $"slaying {count} {troop} yields >= {count} {expectedGoods} (got {got})");
        }
        CheckBeast("wyvern", 1, "wyvern_sting");
        CheckBeast("troll", 2, "troll_hide");
        CheckBeast("bear", 2, "bear_pelt");

        // 7. Market stock survives save round-trip.
        var reloaded = new Campaign(CampaignState.Deserialize(c.S.Serialize()));
        var rTown = reloaded.S.Settlements.First(s => s.Id == town.Id);
        Check(rTown.MarketWeek == town.MarketWeek && rTown.MarketGoods.Count == town.MarketGoods.Count && rTown.MarketGear.Count == town.MarketGear.Count, "market stock survives save round-trip");
    }

    /// Armourers stock their own people's kit and what every people wears; another people's pieces only now and then in a town.
    static void RegionalArmourers()
    {
        var c = Campaign.New(17);
        Check(Campaign.PeoplesOf(Gear.Get("scimitar")).SequenceEqual(new[] { "southern" }), "the scimitar is Qadir kit: " + string.Join(",", Campaign.PeoplesOf(Gear.Get("scimitar"))));
        Check(Campaign.PeoplesOf(Gear.Get("arming_sword")).Length == 0, "the arming sword is every people's");
        Check(Campaign.PeoplesOf(Gear.Get("war_boar")).SequenceEqual(new[] { "northern" }) && Gear.Get("war_bear").Mount == "war_bear", "boar and bear are Skar mounts");
        var skar = c.S.Settlements.Where(s => Factions.PeopleOf(s.Culture) == "northern").ToList();
        Check(skar.Count > 0, "the map has Skar places");
        int native = 0, foreign = 0; bool boar = false, bear = false;
        for (int w = 0; w < 8; w++, c.S.Hours += 24 * 7)
            foreach (var s in skar)
                foreach (var g in c.ArmourerStock(s))
                {
                    var ps = Campaign.PeoplesOf(g);
                    if (ps.Length > 0 && !ps.Contains("northern")) { foreign++; Check(s.Kind == SettlementKind.Town, $"{g.Id} is foreign kit, only a town brings it in"); }
                    else native++;
                    boar |= g.Id == "war_boar"; bear |= g.Id == "war_bear";
                }
        Console.WriteLine($"  skar armourers over 8 weeks: {native} own or common pieces, {foreign} brought in");
        Check(foreign * 6 < native, "foreign kit is a small part of a Skar armourer's stock");
        Check(boar && bear, "Skar armourers sell war boars and war bears");
    }
}

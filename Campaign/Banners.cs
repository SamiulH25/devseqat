using Microsoft.Xna.Framework;

namespace Ironfield;

/// Whose banner is whose on the campaign (docs/pre-demo/BANNERS.md): yours, your companies', a lord's house's, a band's; the parts
/// earned in play (BN8). Houses' arms are drawn from their own number, never stored.
public sealed partial class Campaign
{
    /// Your banner: the design made in the workshop, else the arms chosen part by part.
    public Heraldry PlayerBanner() => Style.BannerOf(
        PlayerPalette, Captain.Arms, Captain.BannerField, Captain.BannerTrim,
        Captain.BannerDivision, Captain.BannerField2, Captain.BannerBorder, Captain.BannerCut) with { Design = Captain.Design ?? (PlainArms ? Style.Sides[PlayerPalette].Design : null) };

    bool PlainArms => Captain.Arms < 0 && Captain.BannerField < 0 && Captain.BannerTrim < 0 && Captain.BannerDivision == 0 && Captain.BannerBorder == 0 && Captain.BannerCut == 0;

    /// A company's banner: its own if it has one, else made out of yours (your first company bears it whole).
    public Heraldry CompanyBannerOf(CompanyRecord c)
    {
        bool flagship = Player.Companies.Count > 0 && Player.Companies[0].Id == c.Id;
        var mine = PlayerBanner();
        return c.Design != null ? mine with { Design = c.Design } : Style.CompanyBanner(mine with { Design = BannerDesign.From(mine) }, c.Id, Rules.RoleOf(c), c.Banner, flagship);
    }

    /// The arms a party marches under.
    public Heraldry ArmsOf(Party p)
    {
        if (p == Player) return PlayerBanner();
        var side = Style.Sides[Style.PaletteOf(SideOf(p))];
        if (p.Kind == PartyKind.Monster)
            return side with { Design = BannerPresets.Outlaw(p.Companies.Any(c => c.Type.Culture == "wild" && (c.Type.Breed ?? "").Contains("goblin") || c.Troop.Contains("goblin")) ? "goblin" : "undead") };
        if (p.KnightOrder != "" && S.Orders.FirstOrDefault(o => o.Id == p.KnightOrder) is OrderState order) return ArmsOf(order);
        if (BrigandKing(p) is Character king) return KingArms(king);
        if (SideOf(p) < 0) return side with { Design = BannerPresets.Outlaw("band" + p.Breed) };
        return p.Kind == PartyKind.Lord && CharacterOf(p) is Character lord ? ArmsOf(lord) : side;
    }

    /// The rags a brigand king can knot on his men: each king his own.
    static readonly Color[] Rags = { new(172, 40, 34), new(206, 162, 40), new(56, 122, 62), new(62, 92, 168), new(128, 62, 146), new(214, 208, 190), new(214, 108, 34), new(40, 132, 140) };

    Character? BrigandKing(Party p) => p.Kind == PartyKind.Bandit && CharacterOf(p) is { Kind: "brigand" } ch ? ch : null;

    /// The colour a brigand king's host wears (drawing only).
    public static Color RagOf(Character king) => Rags[(uint)Rng.Mix(king.Id, 0x4a6) % Rags.Length];

    /// His own banner: a design of his own on a cloth of his rag's colour.
    public Heraldry KingArms(Character king)
    {
        var rag = RagOf(king);
        return Style.Sides[3] with { Name = king.Name, Cloth = rag, ClothDark = Color.Lerp(rag, Color.Black, 0.45f), Ui = rag, Design = BannerPresets.Outlaw("king" + king.Id) };
    }

    /// A lord's arms: his house's in his realm's colours; a ruler bears the realm's.
    public Heraldry ArmsOf(Character c)
    {
        var side = Style.Sides[Style.PaletteOf(c.Faction)];
        if (c.Faction < 0 || c.Faction < S.Factions.Count && S.Factions[c.Faction].Ruler == c.Id) return side;
        return side with { Design = HouseArms(c.House >= 0 ? c.House : 100000 + c.Id, c.Culture) };
    }

    /// The arms that fly over a place: its holder's, else its realm's.
    public Heraldry ArmsOver(Settlement s) => s.Owner == Player.Id ? PlayerBanner() : s.Owner >= 0 && PartyById(s.Owner) is Party p ? ArmsOf(p) : Style.Sides[Style.PaletteOf(s.Faction)];

    static readonly Dictionary<(int, string), BannerDesign> houseArms = new();
    static BannerDesign HouseArms(int house, string culture)
    {
        lock (houseArms) return houseArms.TryGetValue((house, culture), out var d) ? d : houseArms[(house, culture)] = BannerPresets.Draw(Rng.Mix(house, 0x5a11), true, culture);
    }

    /// Each company goes into the battle under its own lord's arms.
    void DressArmies(BattleSetup setup)
    {
        ArmySpec Dress(ArmySpec a, List<Party> side) => a with
        {
            Companies = a.Companies.Select(c =>
            {
                foreach (var p in side)
                    if (p.Companies.FirstOrDefault(k => k.Id == c.Id) is CompanyRecord k)
                        return c with { Arms = p == Player && S.OwnOrder?.Banner is { } order && k.Stacks.Any(x => OwnTroops.Contains(x.Troop)) ? PlayerBanner() with { Design = order }
                        : p == Player ? CompanyBannerOf(k) : p.Kind == PartyKind.Garrison ? ArmsOf(p) : Style.CompanyBanner(ArmsOf(p), c.Id, c.Role, c.Banner, p.Companies[0] == k) };
                return c;
            }).ToList(),
        };
        setup.Player = Dress(setup.Player, setup.Side0);
        setup.Enemy = Dress(setup.Enemy, setup.Side1);
    }

    // ---------- standards taken and lost (BN7) ----------

    /// Lords and garrisons of the realms fight under a standard; bands and beasts have none worth taking.
    bool StandardOf(Party p) => SideOf(p) >= 0 && p.Kind is PartyKind.Lord or PartyKind.Garrison && SideOf(p) >= 0;

    void StandardsAfterBattle(BattleResult r, BattleSetup setup, Party foe, int faction)
    {
        // A fight left to your men: now and then they bring one home, or lose yours (by the battle's seed, no dice drawn).
        bool fought = r.Duration > 0;
        uint luck = (uint)Rng.Mix(setup.Seed, 0x57d) % 100;
        bool taken = fought ? r.StandardTaken : r.Winner == 0 && luck < 20, lost = fought ? r.StandardLost && r.Winner != 0 : r.Winner == 1 && luck < 20;
        if (taken)
        {
            var lord = CharacterOf(foe);
            var arms = setup.Options.EnemyArms;
            Captain.Standards.Add(new TakenStandard { From = lord?.Name ?? foe.Name, Field = setup.Field, Lord = lord?.Id ?? -1, Faction = faction, Palette = Style.PaletteOf(faction), Day = Day, Design = arms?.Design });
            Captain.Renown += 8;
            EarnBanner("standard");
            if (Captain.Standards.Count >= 3) EarnBanner("standards3");
            rollNews.Add(("HONOUR", $"You took the standard of {lord?.Name ?? foe.Name}."));
            LogYours($"You took the standard of {lord?.Name ?? foe.Name} at {setup.Field}.");
        }
        if (r.Winner == 0 && Captain.StandardLostTo.Remove(faction))
        {
            Captain.Renown += 5;
            LogYours($"You win back the banner the {FactionNames[faction]} took from you.");
        }
        if (lost)
        {
            Captain.StandardLostTo.Add(faction);
            Captain.Renown = MathF.Max(0, Captain.Renown - 5);
            rollNews.Add(("LOST", $"The {FactionNames[faction]} carried off your banner. Beat them to win it back."));
            LogYours($"The {FactionNames[faction]} carried off your banner at {setup.Field}.");
        }
    }

    /// Send a taken standard home: its lord thinks better of you. The part it earned stays earned.
    public string? ReturnStandard(TakenStandard t)
    {
        if (!Captain.Standards.Contains(t)) return "NOT YOURS TO SEND";
        if (S.Characters.FirstOrDefault(c => c.Id == t.Lord) is not { Dead: false } lord) return "ITS LORD IS DEAD";
        Captain.Standards.Remove(t);
        Regard(lord, 15);
        LogYours($"You send {lord.Name} the standard you took at {t.Field}.");
        return null;
    }

    /// What its realm pays for a taken standard.
    public int StandardPrice => Scaled(60);

    /// Sell it back to its lord.
    public string? RansomStandard(TakenStandard t)
    {
        if (!Captain.Standards.Contains(t)) return "NOT YOURS TO SELL";
        if (S.Characters.FirstOrDefault(c => c.Id == t.Lord) is not { Dead: false } lord) return "ITS LORD IS DEAD";
        Captain.Standards.Remove(t);
        S.Gold += StandardPrice;
        LogYours($"{lord.Name} buys back the standard you took at {t.Field} for {StandardPrice} crowns.");
        return null;
    }

    /// Burn it before the company: a name for hardness, and its lord hates you for it.
    public string? BurnStandard(TakenStandard t)
    {
        if (!Captain.Standards.Remove(t)) return "NOT YOURS TO BURN";
        Captain.Renown += 6;
        if (S.Characters.FirstOrDefault(c => c.Id == t.Lord) is Character lord)
        {
            Regard(lord, -30);
            foreach (var kin in S.Characters.Where(c => c.House >= 0 && c.House == lord.House && c != lord)) Regard(kin, -10);
        }
        LogYours($"You burn the standard of {t.From}, taken at {t.Field}.");
        return null;
    }

    /// Lay it at the feet of the ruler you serve.
    public string? GiveStandard(TakenStandard t)
    {
        if (!Captain.Standards.Contains(t)) return "NOT YOURS TO GIVE";
        if (Captain.Contract < 0 || RulerOf(Captain.Contract) is not Character liege || liege == Me) return "YOU SERVE NOBODY";
        if (t.Faction == Captain.Contract) return "IT IS HIS OWN";
        Captain.Standards.Remove(t);
        Regard(liege, 20);
        Captain.Renown += 4;
        LogYours($"You lay the standard of {t.From} before {liege.Name}.");
        return null;
    }

    /// Buy back your own banner from a realm that took it.
    public string? BuyBackBanner(int faction)
    {
        if (!Captain.StandardLostTo.Contains(faction)) return "THEY DO NOT HAVE IT";
        if (S.Gold < StandardPrice * 2) return $"{StandardPrice * 2} CROWNS NEEDED";
        S.Gold -= StandardPrice * 2;
        Captain.StandardLostTo.Remove(faction);
        LogYours($"You buy your banner back from the {FactionNames[faction]}.");
        return null;
    }

    void Regard(Character who, int by) => who.Opinion[S.CaptainChar] = Math.Clamp(who.Opinion.GetValueOrDefault(S.CaptainChar) + by, -100, 100);

    /// A knight order's arms, in its patron's colours.
    public Heraldry ArmsOf(OrderState o) => Style.Sides[Style.PaletteOf(o.Patron)] with { Design = BannerPresets.OfOrder(o.Id) ?? BannerPresets.Draw((int)((uint)Rng.Mix(o.Id.Sum(ch => ch * 31), 0x0d3) % 100000), true, "ashen") };

    // ---------- earned parts ----------

    public bool BannerHas(string earn) => earn == "" || Captain.BannerEarned.Contains(earn);

    /// Mark a deed that earns banner parts; the first time, the chronicle says what it opened.
    public void EarnBanner(string earn)
    {
        if (Captain.BannerEarned.Contains(earn)) return;
        Captain.BannerEarned.Add(earn);
        var got = BannerParts.Earned.Where(p => p.Earn == earn).Select(p => p.Name.ToLowerInvariant()).Distinct().ToList();
        if (got.Count > 0) Log($"Your banner maker may now use: {string.Join(", ", got)}.");
    }

    /// A design with the parts its owner has not earned changed for plain ones (a pasted code, a preset).
    public BannerDesign WithEarned(BannerDesign d)
    {
        string Keep(BannerPart[] of, string id, string plain) => of.FirstOrDefault(p => p.Id == id) is { } p && BannerHas(p.Earn) ? id : plain;
        var o = d.Copy();
        o.Hem = Keep(BannerParts.Hems, d.Hem, "plain");
        o.Pole = Keep(BannerParts.Poles, d.Pole, "ash");
        o.Finial = Keep(BannerParts.Finials, d.Finial, "spear");
        o.Cords = Keep(BannerParts.CordKinds, d.Cords, "none");
        o.Tails = Keep(BannerParts.TailKinds, d.Tails, "none");
        o.Bells = Keep(BannerParts.BellKinds, d.Bells, "none");
        o.Hung.RemoveAll(h => BannerParts.Trophies.FirstOrDefault(t => t.Id == h) is not { } t || !BannerHas(t.Earn));
        return o;
    }

    /// What you have by what you are: looked over once a day (the deeds that have a moment are marked where they happen).
    void BannerDaily()
    {
        foreach (var c in Player.Companies)
        {
            if (c.Battles >= 10) EarnBanner("battles10");
            if (c.Battles >= 25) EarnBanner("battles25");
            if (c.Battles >= 50) EarnBanner("battles50");
            if (c.BattleHonours.Count >= 3) EarnBanner("honours3");
            if (c.BattleHonours.Count >= 5) EarnBanner("honours5");
        }
        if (Fame >= 150) EarnBanner("fame");
        if (S.Verses.Count >= 5) EarnBanner("verses");
        if (MyPeer >= Peer.Baron) EarnBanner("baron");
        if (Rank == Rank.King) EarnBanner("crown");
        if (Captain.Pact) EarnBanner("flame");
        if (BestLicence > 1) EarnBanner("order");
        if (Captain.AuraTier >= 3) EarnBanner("aura3");
        if (RelicReady) EarnBanner("relic");
        if (Circle != null) EarnBanner("circle");
        if (Player.Voyage.Count > 0) EarnBanner("sail");
    }

    /// After a won battle: what the beaten host was made of.
    void BannerAfterWin(BattleSetup setup)
    {
        foreach (var p in setup.Side1)
            foreach (var c in p.Companies)
                foreach (var st in c.Stacks)
                {
                    string id = st.Troop;
                    if (id.Contains("troll") || id.Contains("ogre")) EarnBanner("troll");
                    if (id.Contains("wyvern")) EarnBanner("wyvern");
                    if (id.Contains("spider")) EarnBanner("spider");
                    if (id.Contains("wolf") || id.Contains("wolves")) EarnBanner("wolf");
                    if (id.Contains("goblin")) EarnBanner("goblin");
                    if (id is "bear_king" or "barrow_king" or "basilisk" or "sand_wurm" or "giant_chief" or "brood_mother" or "troll_elder") EarnBanner("legendary");
                    if (id.Contains("bear") || c.Type.Mount == null && id.Contains("boar") || id is "tusker" or "griffon") EarnBanner("bear");
                    if (id.Contains("skeleton") || id.Contains("ghoul") || id.Contains("wight") || id.Contains("wraith") || id is "death_knight" or "drowned_dead" or "barrow_king") EarnBanner("undead");
                }
    }
}

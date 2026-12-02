namespace Ironfield;

/// Companions as people (docs/COMPANIONS.md): each has a manner of speech, something he loves and something he loathes, an
/// ambition, spirits that rise and fall with the road you lead him on, and a bond with you that grows as you talk and fight
/// together. All of it follows from who he is (his id, traits, calling and nature): no dice are drawn here.
public sealed partial class Campaign
{
    public static readonly string[] Manners = { "Gruff", "Wry", "Earnest", "Courtly", "Devout", "Blunt", "Brooding", "Merry" };
    public static readonly string[] Tastes = { "Feasts", "Sieges", "The road", "Towns", "Winter", "Riches", "Graves", "Battle" };
    public static readonly string[] Ambitions = { "land", "command", "mastery", "home", "knighthood", "wealth" };

    /// What turns each trait, calling or nature lends a manner.
    static readonly (string Of, string Manner, float Weight)[] MannerLean =
    {
        ("Honourable", "Earnest", 0.6f), ("Honourable", "Courtly", 0.5f), ("Cruel", "Brooding", 0.7f), ("Cruel", "Blunt", 0.5f), ("Cautious", "Gruff", 0.5f),
        ("Reckless", "Merry", 0.5f), ("Reckless", "Blunt", 0.5f), ("Greedy", "Wry", 0.7f), ("Generous", "Merry", 0.6f), ("Pious", "Devout", 0.9f),
        ("Ambitious", "Courtly", 0.7f), ("Loyal", "Gruff", 0.5f), ("Loyal", "Earnest", 0.5f), ("Fickle", "Wry", 0.6f),
        ("Priest", "Devout", 0.9f), ("Cunning", "Wry", 0.5f), ("Cunning", "Brooding", 0.4f), ("Lance", "Courtly", 0.4f),
        ("Steady", "Gruff", 1.2f), ("Bold", "Blunt", 1.2f), ("Grim", "Brooding", 1.2f), ("Merry", "Merry", 1.2f), ("Pious", "Devout", 0.5f), ("Sly", "Wry", 1.2f), ("Proud", "Courtly", 1.2f), ("Gentle", "Earnest", 1.2f),
    };

    static readonly (string Of, string Ambition, float Weight)[] AmbitionLean =
    {
        ("Ambitious", "land", 0.8f), ("Ambitious", "command", 0.6f), ("Greedy", "wealth", 1f), ("Honourable", "knighthood", 0.8f), ("Loyal", "command", 0.4f),
        ("Cautious", "home", 0.6f), ("Generous", "home", 0.4f), ("Reckless", "mastery", 0.5f), ("Cruel", "land", 0.4f), ("Lance", "land", 0.4f),
        ("Sword", "mastery", 0.5f), ("Bow", "mastery", 0.4f), ("Banner", "command", 0.4f), ("Shield", "knighthood", 0.3f), ("Priest", "home", 0.4f), ("Fickle", "wealth", 0.4f),
    };

    /// Every companion has a personality, the first time he is seen without one. Two in one household seldom share a manner.
    internal void EnsurePersonalities()
    {
        foreach (var k in S.Characters.Where(k => k.Kind == "companion" && !k.Dead && k.Manner == ""))
        {
            float H(int salt) => Ease.Hash(k.Id * 131 + salt * 977);
            bool Is(string of) => k.Traits.Contains(of) || k.Calling == of || k.Ranks?.Nature == of;
            var taken = Companions.Where(o => o != k).Select(o => o.Manner).ToHashSet();
            k.Manner = Manners.Select((m, i) => (m, w: H(i) + MannerLean.Where(l => l.Manner == m && Is(l.Of)).Sum(l => l.Weight) - (taken.Contains(m) ? 0.8f : 0))).MaxBy(x => x.w).m;
            var wants = Companions.Where(o => o != k).Select(o => o.Ambition).ToHashSet();
            k.Ambition = Ambitions.Select((a, i) => (a, w: H(20 + i) + AmbitionLean.Where(l => l.Ambition == a && Is(l.Of)).Sum(l => l.Weight) - (wants.Contains(a) ? 0.4f : 0))).MaxBy(x => x.w).a;
            var order = Tastes.Select((t, i) => (t, w: H(40 + i))).OrderBy(x => x.w).Select(x => x.t).ToList();
            k.Loves = order[0]; k.Loathes = order[1];
            if (S.Hours > 0) WantsWord(k, "first");
        }
    }

    /// Able to serve now: not lying wounded, not away on an errand, not keeping a fief.
    public bool Fit(Character k) => S.Hours >= k.WoundedUntil && S.Hours >= k.AwayUntil && k.PostAt < 0;
    /// In the camp, where you can speak to him (a wounded companion is).
    public bool InCamp(Character k) => S.Hours >= k.AwayUntil && k.PostAt < 0;

    // ---------- spirits ----------

    internal static void Stir(Character k, float by) => k.Spirits = Math.Clamp(k.Spirits + by, -10, 10);

    public static string SpiritsWord(Character k) => k.Spirits switch { >= 5 => "in high spirits", >= 1.5f => "in good heart", > -1.5f => "steady", > -5 => "out of sorts", _ => "in a black mood" };

    /// What this companion is doing around the fire right now — gives each NPC a living presence in camp.
    public string CompanionDoing(Character k)
    {
        if (S.Hours < k.WoundedUntil) return "Resting on a pallet with fresh linen over a wound.";
        if (k.Spirits <= -5) return "Staring into the embers, saying little to anyone.";
        int h = Rng.Mix(k.Id * 17, Day);
        return k.Role switch
        {
            "Quartermaster" => (h & 1) == 0 ? "Tallying salt pork and flour sacks by the supply wagon." : "Checking the iron hoops on the water casks.",
            "Surgeon" => (h & 1) == 0 ? "Boiling linen strips over a small pot of coals." : "Grinding willow bark and comfrey into a tin box.",
            "Scout" => (h & 1) == 0 ? "Oiling boots and squinting out past the pickets." : "Fletching a pair of grey-feathered shafts by the fire.",
            "Drillmaster" => (h & 1) == 0 ? "Running a whetstone down a chipped billhook." : "Chalking footwork lines in the dirt for the newer lads.",
            "Steward" => (h & 1) == 0 ? "Scratching columns into a battered ledger by rushlight." : "Weighing silver pennies against a pocket scale.",
            _ => k.Manner switch
            {
                "Devout" => "Muttering vespers with knuckles pressed to the chin.",
                "Merry" => "Trading jokes over a battered tin cup with the watch.",
                "Brooding" => "Cleaning steel slowly, back turned to the loudest fire.",
                "Wry" => "Watching the dice game with a dry half-smile.",
                "Courtly" => "Brushing road dust from a cloak with steady patience.",
                _ => (h & 1) == 0 ? "Mending a leather strap beside the camp pot." : "Warming hands over the coals and watching the pickets.",
            },
        };
    }

    /// A short grounded summary of who this companion is: calling, home, manner, and vow.
    public string CompanionSummary(Character k)
    {
        string home = k.Ranks?.Home is { Length: > 0 } hm ? $"from {hm}" : "of the road";
        string role = k.Role != "" ? $"{k.Role.ToLowerInvariant()} and {k.Calling.ToLowerInvariant()}" : k.Calling.ToLowerInvariant();
        string vow = k.Vow != "" ? $" Keeps a vow of {k.Vow}." : "";
        return $"{k.Manner} {role}, {home}.{vow}";
    }

    /// A deed that a taste answers to.
    static string TasteOf(string deed) => deed switch { "feast" => "Feasts", "siege" => "Sieges", "bury" or "drink" => "Graves", "won" => "Battle", _ => "" };

    /// A deed lifts those who love such things and wears on those who loathe them; a win or a defeat moves everyone.
    void TastesReact(string deed)
    {
        string taste = TasteOf(deed);
        foreach (var k in Companions.Where(InCamp))
        {
            if (deed == "won") Stir(k, 1.5f);
            if (deed == "lost") Stir(k, -3);
            if (taste == "") continue;
            if (k.Loves == taste) { Stir(k, 3); if (deed != "won") Remember(k, Me, $"you gave me my fill of {taste.ToLowerInvariant()}", 2); }
            if (k.Loathes == taste) Stir(k, -2.5f);
        }
    }

    /// How a taste is met today: the road under him, a town's streets, the snow, a full chest.
    float TasteToday(string taste) => taste switch
    {
        "The road" => InTown(Player) ? -0.2f : Player.Moving ? 0.6f : 0,
        "Towns" => InTown(Player) ? 1.2f : -0.05f,
        "Winter" => Winter ? 0.6f : 0,
        "Riches" => S.Gold >= 2000 ? 0.5f : S.Gold < 150 ? -0.5f : 0,
        _ => 0,
    };

    /// Daily: spirits settle, tastes and hunger move them, errands end, and what has been on his mind goes stale.
    internal void HouseholdDaily()
    {
        foreach (var k in Companions.ToList())
        {
            ErrandDaily(k);
            k.Spirits *= 0.92f;
            if (k.Word != "" && k.Word != "ready" && k.Word != "first" && Day - k.WordDay > 14) k.Word = "";
            if (!InCamp(k)) continue;
            Stir(k, TasteToday(k.Loves) - TasteToday(k.Loathes) * 0.7f);
            if (Player.Food <= 0) { Stir(k, -1); if (k.Role is "Quartermaster" or "Surgeon") WantsWord(k, "hungry"); }
            if (S.UnpaidWeeks > 0) { Stir(k, -0.5f); if (k.Role == "Steward" || k.Traits.Contains("Greedy")) WantsWord(k, "unpaid"); }
            if (k.Spirits <= -6) WantsWord(k, "low");
            if (LedBy(k) is CompanyRecord co && co.Cohesion < 5 && co.Battles > 0) WantsWord(k, "fraying");
            if (BondLevel(k) >= 2 && k.AmbitionTold == 0) WantsWord(k, "want");
            if (k.AmbitionTold == 1 && CannotFulfil(k) == null && k.Ambition != "home") WantsWord(k, "ready");
            if (ChapterReady(k) > 0) WantsWord(k, "chapter");
            if (k.Word == "" && Companions.FirstOrDefault(o => o != k && InCamp(o) && k.Together.GetValueOrDefault(o.Id) == SwornAfter - 2) is Character friend) WantsWord(k, "friend", friend.Id);
            // Spirits show at his company's fire: a companion in good heart draws it together a little, a black mood frays it.
            if (LedBy(k) is CompanyRecord led)
                led.Cohesion = k.Spirits >= 5 ? MathF.Min(MathF.Max(led.Cohesion, 15), led.Cohesion + 0.2f) : k.Spirits <= -6 ? MathF.Max(0, led.Cohesion - 0.2f) : led.Cohesion;
        }
        FiefKeepersDaily();
    }

    public CompanyRecord? LedBy(Character k) => Player.Companies.FirstOrDefault(c => c.Id == k.CompanyId);

    // ---------- the bond ----------

    public const float KnownBond = 15, TrustedBond = 35, FriendBond = 65;

    public static int BondLevel(Character k) => k.Bond >= FriendBond ? 3 : k.Bond >= TrustedBond ? 2 : k.Bond >= KnownBond ? 1 : 0;
    public static string BondWord(Character k) => BondLevel(k) switch { 0 => "A STRANGER", 1 => "KNOWN TO YOU", 2 => "TRUSTS YOU", _ => "A TRUE FRIEND" };

    /// He comes closer to you (talk, battles fought together); at each step he opens up a little more.
    internal void Closer(Character k, float by)
    {
        int was = BondLevel(k);
        k.Bond = Math.Clamp(k.Bond + by, 0, 100);
        if (BondLevel(k) <= was) return;
        LogYours(BondLevel(k) switch
        {
            1 => $"You begin to know {k.Name}.",
            2 => $"{k.Name} trusts you.",
            _ => $"{k.Name} is a true friend to you now, and would not leave you lightly.",
        });
    }

    /// How far his regard must fall before he leaves: a companion who trusts you bears more.
    static float LeaveAt(Character k) => LeaveBelow - 15 * Math.Max(0, BondLevel(k) - 1);

    /// He wants a word with you (shown in the camp and the log). One thing at a time; a thing said is not raised again for a while.
    internal void WantsWord(Character k, string about, int on = -1)
    {
        if (about == "" || k.Word == about || k.Dead) return;
        bool urgent = about is "leaving" or "brother_fell" or "ready";
        if (k.Word != "" && !(urgent && k.Word is not ("leaving" or "brother_fell"))) return;
        if (Day - k.Asked.GetValueOrDefault("word:" + about, -1000) < WordRest(about)) return;
        k.Word = about; k.WordOn = on; k.WordDay = Day;
        if (about != "first") LogYours($"{k.Name} wants a word with you in the camp.");
    }

    static int WordRest(string about) => about switch { "won" => 25, "lost" => 12, "chapter" => 3, "quarrel" => 13, "ready" => 10, "leaving" => 5, "want" or "first" or "student" => 10000, "named" => 30, _ => 20 };

    /// After a battle of yours: what they saw of it sends one of them to you.
    void CompanionsHaveWords(bool won)
    {
        var there = Companions.Where(k => InCamp(k) && k.Word == "").OrderBy(k => Ease.Hash(k.Id * 17 + Day)).ToList();
        foreach (var k in there.Where(k => S.Hours < k.WoundedUntil)) WantsWord(k, "wounded");
        foreach (var k in there)
            if (k.Word == "" && LedBy(k)?.Roll.FirstOrDefault(m => m.Joined == Day && !m.Hurt) is Soldier m) { WantsWord(k, "named", m.Id); break; }
        if (there.FirstOrDefault(k => k.Word == "") is Character speaker) WantsWord(speaker, won ? "won" : "lost");
    }
}

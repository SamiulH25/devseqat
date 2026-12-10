namespace Ironfield;

/// The stone in the camp (docs/COMPANIONS.md): the companions you have lost, where and how, the words cut for them, and a drink
/// poured for one of them, which those who knew them feel.
public sealed partial class Campaign
{
    public const int DrinkRest = 20, DrinkCost = 10;

    /// Kept as he falls: the day, the place, the foe.
    void Remembered(Character k, CompanyRecord c, string foe)
    {
        k.Lost = "fell"; k.DiedDay = Day; k.DiedFoe = foe;
        k.DiedAt = rollField != "" ? rollField : Map.ProvinceAt(Player.Pos).Name;
        if (k.DiedFoe == "") k.DiedFoe = c.Ledger.Count > 0 ? c.Ledger[^1].Foe : "";
        k.Word = ""; k.Errand = "";
        foreach (var o in Companions.Where(o => o != k && InCamp(o)))
        {
            Stir(o, -4);
            if (o.Sworn != k.Id) WantsWord(o, "fell", k.Id);
        }
    }

    /// The companions lost, the latest first: the dead, then those who went home. A companion who left you in anger is not on the stone.
    public List<Character> OnTheStone => S.Characters.Where(k => k.Kind == "companion" && k.Dead || k.Kind == "home")
        .OrderBy(k => k.Kind == "home").ThenByDescending(k => k.DiedDay).ThenByDescending(k => k.Id).ToList();

    /// Your named men who fell or went missing: their names are on the stone with the companions'.
    public List<Soldier> OnTheStoneMen => S.Fallen.Where(m => m.Fate is "fell" or "missing").OrderByDescending(m => m.DiedDay).ToList();

    /// Who of the living knew him: fought beside him, swore brotherhood, or were taught by him.
    public IEnumerable<Character> WhoKnew(Character dead) => Companions.Where(k => k.Together.ContainsKey(dead.Id) || dead.Together.ContainsKey(k.Id) || dead.Sworn == k.Id || k.Ranks != null && k.Ranks.Id == dead.Student);

    /// Words that could be cut for him, from what he was.
    public List<string> Epitaphs(Character k)
    {
        var list = new List<string>
        {
            k.Manner switch
            {
                "Gruff" => "Said little. Meant it.", "Wry" => "Would have laughed at this stone.", "Earnest" => "Kept every word given.", "Courtly" => "Gracious to the last.",
                "Devout" => "Gone where the prayers went.", "Blunt" => "Told us the truth.", "Brooding" => "At rest, at last.", "Merry" => "The fire burns lower now.", _ => "One of ours.",
            },
            k.Calling switch
            {
                "Sword" => "First through every gap.", "Shield" => "The line did not break.", "Banner" => "The colours never touched the ground.", "Bow" => "Never wasted a shaft.",
                "Lance" => "Rode ahead of us.", "Priest" => "Shrove us all. Who shrove the priest?", "Cunning" => "Knew the old names of things.", _ => "Stood with us.",
            },
            k.Story == 2 ? "Settled what was owed." : k.Sworn == -2 || k.Sworn >= 0 ? "Sworn, and true to it." : "Marched with us to the end.",
        };
        return list;
    }

    public string? CannotDrink(Character k) =>
        S.Gold < DrinkCost ? $"NEEDS {DrinkCost} CROWNS" : Day - k.Honoured < DrinkRest ? $"YOU DRANK TO {k.Name.ToUpperInvariant()} {N(Day - k.Honoured, "DAY")} AGO" : null;

    /// Pour one out: the companies draw together a little, and those who knew him are the better for it.
    public string? DrinkTo(Character k)
    {
        if (CannotDrink(k) is string why) return why;
        S.Gold -= DrinkCost;
        k.Honoured = Day;
        foreach (var c in Player.Companies) c.Cohesion = MathF.Min(MathF.Max(15, c.Cohesion), c.Cohesion + 1);
        foreach (var o in WhoKnew(k).Where(InCamp).ToList()) { Stir(o, 3); Closer(o, 2); Remember(o, Me, $"you drank to {k.Name}", 2); }
        TastesReact("drink");
        LogYours(k.Kind == "home" ? $"The company drinks to {k.Name}, safe at home in {k.DiedAt}." : $"You pour one out for {k.Name}. The fires are quiet a while.");
        return null;
    }

    /// Cut words for him on the stone (once).
    public string? Carve(Character k, string words)
    {
        if (k.Epitaph != "") return "THE WORDS ARE CUT";
        k.Epitaph = words;
        foreach (var o in WhoKnew(k).Where(InCamp)) Stir(o, 1);
        return null;
    }

    /// For the camp's shots only: four living companions, two dead and one gone home.
    internal void StageHousehold()
    {
        S.Hours += 24 * 40;
        (string Name, string Calling, string Role, string Trait)[] living = { ("Edmer Stroud", "Shield", "Drillmaster", "Loyal"), ("Aldith Marsh", "Bow", "Scout", "Cautious"), ("Corwin Ashe", "Cunning", "Surgeon", "Greedy"), ("Berengar Holt", "Lance", "Steward", "Ambitious") };
        var cos = Player.Companies;
        for (int i = 0; i < living.Length; i++)
        {
            var (n, call, role, trait) = living[i];
            var k = new Character { Id = S.NextId++, Kind = "companion", Name = n, Culture = cos[i % cos.Count].Culture == "" ? Me.Culture : cos[i % cos.Count].Culture, Calling = call, Role = role, Level = 3 + i, Xp = 40 + 20 * i, Age = 27 + 5 * i, PartyId = Player.Id, CompanyId = i < cos.Count ? cos[i].Id : -1, Female = i == 1, Story = 1, StoryDay = Day };
            k.Traits.Add(trait);
            k.Opinion[S.CaptainChar] = 20 + 10 * i;
            S.Characters.Add(k);
            RefreshHeroes();
            k.Bond = 18 + 20 * i; k.Spirits = 6 - 4 * i; k.AmbitionTold = i > 1 ? 1 : 0;
        }
        var all = Companions.TakeLast(4).ToList();
        foreach (var k in Companions) k.Word = "";
        all[0].Word = "won"; all[1].Word = "chapter"; all[2].Word = "low";
        (string Name, string Calling, string How, string Foe, string At)[] lost = { ("Osric Vane", "Sword", "fell", "the Red Lances", "the Battle of Harrow Ford"), ("Maude Tarn", "Priest", "fell", "the Barrow Host", "the Fight at Greywater"), ("Old Wilmar", "Banner", "home", "", "Ashby") };
        for (int i = 0; i < lost.Length; i++)
        {
            var (n, call, how, foe, at) = lost[i];
            var k = new Character { Id = S.NextId++, Kind = how == "home" ? "home" : "companion", Dead = how == "fell", Name = n, Culture = Me.Culture, Calling = call, Role = "Scout", Level = 4, Age = 31 + i * 9, Lost = how, DiedDay = Day - 8 * (i + 1), DiedAt = at, DiedFoe = foe, Manner = Manners[i + 5], Female = i == 1 };
            k.Together[all[0].Id] = 4; k.Together[all[2].Id] = 2;
            S.Characters.Add(k);
        }
        S.Characters[^3].Epitaph = "First through every gap.";
        int fallen = 0;
        foreach (var c in cos.Take(2))
            for (int i = 0; i < 2; i++)
                if (NameMan(c, "Killed 9 against the Red Lances.") is Soldier m) { m.Battles = 4 + fallen; m.Kills = 9 + fallen * 3; Lose(c, m, "fell", "the Red Lances"); m.DiedDay = Day - 3 - fallen * 11; m.Field = "the Battle of Harrow Ford"; fallen++; }
    }
}

namespace Ironfield;

/// The captain's two paths on the map (docs/pre-demo/PATHS.md). **Blade** is the aura itself (tiers, walls and trials:
/// Aura.cs). **Banner** grows from battles won with the company kept alive, and needs no aura. Each tier offers a choice
/// of two gifts; an order's rank lets its brother take both at a tier.
public sealed partial class Campaign
{
    /// Banner XP that fills each tier (index = the tier you stand at).
    public static readonly float[] BannerNeeds = { 18, 45, 100, 220, 450 };
    public static readonly string[] BannerNames = { "No banner", "Rallier", "Standard", "Warleader", "Marshal", "Legend of the Field" };
    public static string BannerName(int tier) => BannerNames[Math.Clamp(tier, 0, Gifts.Top)];

    public int PathTier(string path) => path == Gifts.Blade ? Captain.AuraTier : Captain.BannerTier;

    /// What stands between a full banner and its next tier, in the words the K sheet and the quests use.
    public static string BannerTrial(int tier) => tier switch
    {
        0 => "WIN A BATTLE.",
        1 or 2 => "WIN A BATTLE LOSING NO MORE THAN A QUARTER OF YOUR MEN.",
        3 => "WIN AGAINST A STRONGER FOE (ODDS 1.3), LOSING NO MORE THAN A THIRD.",
        _ => "WIN AGAINST ODDS OF 1.8.",
    };

    static bool BannerTrialMet(int tier, float lost, float odds) => tier switch
    {
        0 => true,
        1 or 2 => lost <= 0.25f,
        3 => odds >= 1.3f && lost <= 0.34f,
        _ => odds >= 1.8f,
    };

    /// After any battle of yours: the banner grows from a win with the company kept alive. lost = the share of your men
    /// who fell; a fought battle teaches twice what a watched one does.
    internal void CommandAfterBattle(bool won, float lost, float odds, bool fought)
    {
        if (Captain.BannerTier >= Gifts.Top || S.GameOver) return;
        float xp = (won ? 4 : 1) * (1.2f - Math.Clamp(lost, 0, 1)) * (fought ? 1 : 0.6f)
            * (1 + Skill("Leadership") / 200f) * (1 + 0.03f * Companions.Count()) * (Captain.Design != null && Captain.BannerEarned.Count > 0 ? 1.1f : 1);
        float need = BannerNeeds[Captain.BannerTier];
        Captain.BannerXp = MathF.Min(need, Captain.BannerXp + xp);
        if (Captain.BannerXp < need || !won || !BannerTrialMet(Captain.BannerTier, lost, odds)) return;
        Captain.BannerTier++;
        Captain.BannerXp = 0;
        string name = BannerName(Captain.BannerTier);
        Deed($"Your men follow you as {name}.", "aura");
        if (auraNews == "") auraNews = $"YOUR BANNER RISES: {name.ToUpperInvariant()}. CHOOSE A GIFT (K).";
        Captain.Renown += 3 * Captain.BannerTier;
    }

    /// Tiers at which you may hold both gifts: your order teaches one for every two ranks.
    public int SecondGifts => Captain.Order != "" ? Captain.OrderRank / 2 : 0;
    int DoubledTiers => Captain.Gifts.Select(Gifts.Find).OfType<Gift>().GroupBy(g => (g.Path, g.Tier)).Count(g => g.Count() > 1);

    /// Why this gift cannot be taken now, or null.
    public string? CannotChooseGift(string id)
    {
        if (Gifts.Find(id) is not Gift g) return "NO SUCH GIFT";
        if (Captain.Gifts.Contains(id)) return "YOURS ALREADY";
        if (PathTier(g.Path) < g.Tier) return $"NEEDS {g.Path.ToUpperInvariant()} TIER {g.Tier}";
        if (Gifts.At(g.Path, g.Tier).Any(o => Captain.Gifts.Contains(o.Id)) && DoubledTiers >= SecondGifts) return "YOU HAVE CHOSEN AT THIS TIER";
        return null;
    }

    /// Take a gift, for good.
    public string? ChooseGift(string id)
    {
        if (CannotChooseGift(id) is string why) return why;
        Captain.Gifts.Add(id);
        LogYours($"You take the gift of {Gifts.Find(id)!.Name}.");
        return null;
    }

    /// A gift is waiting to be chosen.
    public bool GiftWaiting => Gifts.All.Any(g => CannotChooseGift(g.Id) == null && !Gifts.At(g.Path, g.Tier).Any(o => Captain.Gifts.Contains(o.Id)));

    /// Take the first choice at every open tier (the stand-in captain).
    internal void ChooseUsualGifts()
    {
        foreach (var path in new[] { Gifts.Blade, Gifts.Banner })
            for (int t = 1; t <= PathTier(path); t++)
                if (!Gifts.At(path, t).Any(o => Captain.Gifts.Contains(o.Id))) ChooseGift(Gifts.At(path, t)[0].Id);
    }

    /// Saves from before the paths: the Banner and Hearth roads become banner tiers; the forms are gone.
    void EnsurePaths()
    {
        if (Captain.Path is "banner" or "hearth") Captain.BannerTier = Math.Max(Captain.BannerTier, Math.Max(1, Captain.AuraTier));
        Captain.Path = "";
    }

    /// The enemy leader's banner: a lord's by the quality of their army.
    internal int BannerOf(Party p) => p.Kind == PartyKind.Lord ? Math.Clamp(p.Tier - 2, 0, 3) : 0;
}

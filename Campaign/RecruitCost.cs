namespace Ironfield;

/// What a chosen number of recruits would cost and how many can be taken at once, for the recruiting yard to show before you pay.
/// The sums are the ones `RecruitLevies`, `Muster` and `RecruitNobles` take.
public sealed partial class Campaign
{
    public int FreeRoom => Math.Max(0, RoomForMen);

    public int LevyCost(Settlement s, int n) => (int)MathF.Ceiling(n * Rules.PerMan(Troops.Get(RecruitTroopFor(s)).Cost) * RecruitPriceFactor(s));

    public int NobleCost(Settlement s, bool mounted, int n) => (int)MathF.Ceiling(n * Rules.PerMan(Troops.Get(NobleTroop(s.Culture, mounted)).Cost) * B.NobleMarkup);

    /// The fullest village first, each at its own price and the castellan's cut.
    public int MusterCost(Settlement castle, int n)
    {
        float sum = 0;
        foreach (var v in Demesne(castle).Where(v => v.ThreatUntil <= S.Hours).OrderByDescending(RecruitsForYou))
        {
            int k = Math.Min(n, RecruitsForYou(v));
            if (k <= 0) continue;
            sum += MathF.Ceiling(k * Rules.PerMan(Troops.Get(RecruitTroopFor(v)).Cost) * RecruitPriceFactor(v) * B.MusterMarkup);
            n -= k;
        }
        return (int)sum;
    }

    /// The most of `ready` men you have both the room and the crowns for.
    public int CanTake(int ready, Func<int, int> cost)
    {
        int n = Math.Min(ready, FreeRoom);
        while (n > 0 && cost(n) > S.Gold) n--;
        return n;
    }
}

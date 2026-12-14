namespace Ironfield;

/// The troop rating run's arithmetic (Lab/LabRatings.cs).
public static partial class SelfTest
{
    static void RatingMaths()
    {
        Check(Lab.TrimmedMean(new[] { 5f, 1, 2, 6, 0, 7 }, 2) == 5, "the two worst styles are dropped");
        int[] men = { 0, 12, 24 };
        float[] margins = { -0.4f, 0, 0.4f };
        Check(Lab.MenFor(men, margins, 0.2f) == 18 && Lab.MenFor(men, margins, -1) == 0 && Lab.MenFor(men, margins, 1) == 24, "a margin reads back as ordinary men");
        Check(Lab.MenFor(men, new[] { 0f, -0.1f, 0.2f }, 0.1f) == 18, "noise never makes more men do worse");
    }
}

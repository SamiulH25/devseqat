namespace Ironfield;

/// One line of a film: what is said, how long its shot is, how the first sentence is spoken and how the rest are.
public sealed record FilmLine(float Seconds, string Text, VoiceMood Mood, VoiceMood Then);

/// What Sergeant Alden says in the films (docs/pre-demo/FIRST_HOUR.md): an old soldier who has seen everything in the country that
/// bites, enjoys telling it, and shouts when it matters. Plain sentences; Orrin's pronouns are never given.
public static class AldenLines
{
    const VoiceMood Warm = VoiceMood.Warm, Rage = VoiceMood.Rage, Dry = VoiceMood.Even, Bitter = VoiceMood.Grudge, Grief = VoiceMood.Grief;

    public static readonly FilmLine[] Opening =
    {
        new(3.44f, "RULE ONE OF SOLDIERING, CAPTAIN.", Warm, Warm),
        new(4.92f, "DON'T STAND IN FRONT OF THE STONEBACK!", Rage, Rage),
        new(4.4f, "SIT DOWN. THERE ARE MORE RULES, AND THERE'S SOUP.", Dry, Warm),
        new(3.93f, "SEVEN REALMS, AND NO TWO OF THEM CAN SHARE A FENCE.", Warm, Warm),
        new(7.87f, "THEY QUARREL, THEY PAY US, AND WE RIDE!", Rage, Rage),
        new(3.93f, "IF THEY HIDE BEHIND A WALL, WE CHARGE EXTRA.", Warm, Warm),
        new(4.43f, "THEN THE SUN GOES DOWN, AND THE ODD JOBS COME IN.", Dry, Dry),
        new(3.93f, "KOBS STEAL YOUR CHICKENS.", Warm, Warm),
        new(4.43f, "CRAG-WYRMS STEAL YOUR COWS.", Warm, Warm),
        new(4.43f, "A BROOD-WIDOW STEALS THE WHOLE VILLAGE.", Warm, Warm),
        new(5.9f, "THE DEAD DON'T STEAL A THING. THEY ONLY WANT COMPANY.", Dry, Dry),
        new(3.93f, "SO WE HIRE SINGERS WHO CALL DOWN THE LIGHTNING!", Warm, Warm),
        new(4.43f, "AND KNIGHTS WHOSE SWORDS CATCH FIRE!", Rage, Rage),
        new(4.92f, "AND IF A THING IS TOO BIG FOR ONE MAN TO HIT...", Dry, Dry),
        new(7.87f, "WE ALL HIT IT AT ONCE!", Rage, Rage),
        new(5.0f, "OLD CAPTAIN ORRIN GOT RICH AND BOUGHT A VINEYARD.", Warm, Warm),
        new(4.7f, "SO THERE'S A SWORD GOING SPARE, AND SIXTY FOOLS WITH IT.", Warm, Warm),
        new(4.9f, "IT'S YOURS. NOW, WHAT WAS RULE ONE?", Dry, Warm),
    };

    public static readonly FilmLine[] FirstFight =
    {
        new(6.3f, "RED-CAP BANDITS BURNED A MILL HERE LAST NIGHT. THE MILLER WAS STILL INSIDE!", Bitter, Rage),
        new(6.5f, "LOOK AT THEM, CAPTAIN. HALF HAVE NEVER SEEN A MAN KILLED.", Bitter, Grief),
        new(7.6f, "I LOST ONE CAPTAIN TO A VINEYARD. I WON'T LOSE ONE TO BANDITS! STAY BY ME.", Dry, Rage),
    };
}

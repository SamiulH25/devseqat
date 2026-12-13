namespace Ironfield;

/// Which screen answers a press of Enter in a battle. It is worked out once per update, from what was showing when the update
/// began, so one press is one step: it never answers a tip and also starts the battle, and it never leaves the pursuit and then
/// closes the tally that the pursuit's end brings up.
public static class EnterRoute
{
    public enum To { Nothing, Tip, Start, Pursuit, Result }

    /// `menuOrHelp`: the menu or the key list is open (they keep Enter to themselves). `tipUp`: a tip is showing and not held back.
    /// `resultUp`: the battle's tally is on screen and past its first moments.
    public static To Of(bool menuOrHelp, bool tipUp, bool deploying, bool pursuing, bool resultUp) =>
        menuOrHelp ? To.Nothing
        : resultUp ? To.Result
        : tipUp ? To.Tip // a tip is answered before the battle starts or the pursuit ends
        : deploying ? To.Start
        : pursuing ? To.Pursuit
        : To.Nothing;
}

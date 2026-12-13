using Microsoft.Xna.Framework.Input;

namespace Ironfield;

/// Self-tests of the battle HUD's keys, names and input (the HUD audit of 2026-12-11; docs/DEVELOPING.md "Battle HUD").
public static partial class SelfTest
{
    /// A company's key and its name stay put: a loss, a fold and a company on works leave every other company's key where it
    /// was, the badge and the key press read one list, no key belongs to two companies, 0 stays for all, and four companies of
    /// one troop are told apart.
    static void CompanyKeysHold()
    {
        var mine = new ArmySpec("mine", 0, new List<Company>
        {
            new("longbowmen", 20, "archers", 1, "Ash Bows"), new("manor_foot", 30, "infantry", 2, "Hill Foot"),
            new("longbowmen", 20, "archers", 3, "Dun Bows"), new("longbowmen", 20, "archers", 4, "Fen Bows"),
            new("longbowmen", 20, "archers", 5, "Elm Bows"),
        });
        var theirs = new ArmySpec("theirs", 0, new List<Company> { new("brevon_fyrd", 30, "infantry", 9) });
        var b = new Battle(77, mine, theirs, new BattleOptions());
        var roster = b.Commanded.ToList();
        Squad Of(int id) => roster.First(s => s.Company?.Id == id);
        var (foot, ash, dun, fen, elm) = (Of(2), Of(1), Of(3), Of(4), Of(5));
        string[] Says(IReadOnlyList<Squad> r) => CompanyKeys.Resolve(r).Select(CompanyKeys.Label).ToArray();
        Check(Says(roster).SequenceEqual(new[] { "1", "2", "3", "4", "5" }), "the companies take 1 to 5 in the order of the roster");

        var names = roster.Select(b.CompanyLabel).ToList();
        Check(names.Distinct().Count() == names.Count, $"no two companies share a name on the cards ({string.Join(", ", names)})");
        Check(b.CompanyLabel(ash).EndsWith(" I") && b.CompanyLabel(dun).EndsWith(" II") && b.CompanyLabel(fen).EndsWith(" III") && b.CompanyLabel(elm).EndsWith(" IV")
            && !b.CompanyLabel(foot).Contains(' '), $"four companies of one troop are numbered in the order they were raised; a troop alone keeps its plain name ({string.Join(", ", names)})");

        // the fight begins: a loss leaves the others' keys and names alone
        b.SettleKeyPlaces();
        var killer = b.SquadsOf(1).First().Units[0];
        foreach (var u in roster[0].Units.ToList()) b.Kill(u, killer);
        b.Update(1 / 60f); // the roster counts its men each tick
        Check(roster[0].Alive == 0 && b.Commanded.Contains(roster[0]), "the first company is wiped out and stays on the roster");
        Check(Says(b.Commanded.ToList()).SequenceEqual(new[] { "1", "2", "3", "4", "5" }), "a loss changes nobody's key");
        Check(roster.Select(b.CompanyLabel).SequenceEqual(names), "a loss changes nobody's name");
        var held = CompanyKeys.Resolve(roster);
        Check(CompanyKeys.Holder(held, Keys.D2) == 1 && CompanyKeys.Label(held[1]) == "2", "key 2 still means the card that says 2");

        // a fold in the fight leaves a gap; the later companies keep their keys
        b.MergeUpToMax(fen, dun, deploying: false);
        var now = b.Commanded.ToList();
        Check(fen.FoldedInto == dun && !now.Contains(fen), "the fourth company folds into the third");
        string KeyOf(Squad s) => CompanyKeys.Label(CompanyKeys.Resolve(now)[now.IndexOf(s)]);
        Check(KeyOf(elm) == "5" && KeyOf(dun) == "3" && KeyOf(ash) == "2", "a fold moves nobody else's key");
        Check(roster.Select(b.CompanyLabel).SequenceEqual(names), "a fold changes nobody's name");

        // ten companies: the tenth has no key and says so
        var ten = new ArmySpec("ten", 0, Enumerable.Range(1, 10).Select(i => new Company("manor_foot", 10, "infantry", i)).ToList());
        var t = new Battle(78, ten, theirs, new BattleOptions());
        var says = Says(t.Commanded.ToList());
        Check(says.Take(9).SequenceEqual(new[] { "1", "2", "3", "4", "5", "6", "7", "8", "9" }) && says[9] == "-", "the tenth company has no key and its card says -");
    }

    /// A key given to a company never leaves two companies on one key; 0 and a key an order answers to are refused; a key
    /// another company holds is traded; saved keys are held to the same rules when they are put back.
    static void CompanyKeysTrade()
    {
        var mine = new ArmySpec("mine", 0, new List<Company>
        {
            new("longbowmen", 20, "archers", 1), new("manor_foot", 30, "infantry", 2), new("longbowmen", 20, "archers", 3), new("manor_foot", 30, "infantry", 4),
        });
        var theirs = new ArmySpec("theirs", 0, new List<Company> { new("brevon_fyrd", 30, "infantry", 9) });
        Battle Fresh() => new(79, mine, theirs, new BattleOptions());
        var ctl = new Controls();
        string[] Says(IReadOnlyList<Squad> r) => CompanyKeys.Resolve(r).Select(CompanyKeys.Label).ToArray();
        bool Alone(IReadOnlyList<Squad> r) => CompanyKeys.Resolve(r).Where(k => k != null).Distinct().Count() == CompanyKeys.Resolve(r).Count(k => k != null);

        var b = Fresh();
        var r = b.Commanded.ToList();
        var (done, say) = CompanyKeys.Assign(r, r[0], Keys.D2, ctl, b.CompanyLabel);
        Check(done && Says(r).SequenceEqual(new[] { "2", "1", "3", "4" }), $"giving the first company 2 trades keys with the second ({say})");
        Check(Alone(r), "no two cards read one key after a trade");

        (done, _) = CompanyKeys.Assign(r, r[0], Keys.D0, ctl, b.CompanyLabel);
        Check(!done && Says(r).SequenceEqual(new[] { "2", "1", "3", "4" }), "0 is refused: it stays for all companies");
        (done, say) = CompanyKeys.Assign(r, r[2], Keys.W, ctl, b.CompanyLabel);
        Check(!done && say.Contains("move") && Says(r)[2] == "3", $"a key a move answers to is refused, and says what it is ({say})");
        (done, _) = CompanyKeys.Assign(r, r[3], Keys.Y, ctl, b.CompanyLabel);
        Check(done && Says(r)[3] == "Y", "a free letter is given");
        (done, say) = CompanyKeys.Assign(r, r[2], Keys.Y, ctl, b.CompanyLabel);
        Check(done && Says(r)[2] == "Y" && Says(r)[3] == "3" && Alone(r), $"a key another company holds is traded for the one given up ({say})");

        // a company with no key of its own that is given one a place holds: the place is lost, not shared
        CompanyKeys.Reset(r, r[2], b.CompanyLabel);
        Check(Alone(r) && Says(r)[2] == "3", "a reset hands the key back to its place");

        // saved keys: 0 and a move's key are dropped, the rest traded, none shared
        var c = Fresh();
        var cr = c.Commanded.ToList();
        var saved = new Dictionary<int, string> { [1] = "0", [2] = "W", [3] = "Y", [4] = "Y" };
        var dropped = CompanyKeys.Restore(cr, saved, ctl, c.CompanyLabel);
        Check(dropped.Count == 2 && Alone(cr), $"keys saved before the rules are put right when they are loaded ({string.Join(" / ", dropped)})");
        Check(!CompanyKeys.Resolve(cr).Any(k => k is { Key: Keys.D0 }), "no company is left on 0");
    }

    /// One press of Enter is one step: a tip is answered before the battle starts or the pursuit ends, the pursuit ends without
    /// closing the tally it brings up, and the tally closes only if it was already up when the press came.
    static void EnterGoesToOneScreen()
    {
        var no = false;
        // deployment: a tip up takes the press, then the same key starts the battle
        Check(EnterRoute.Of(no, tipUp: true, deploying: true, pursuing: no, resultUp: no) == EnterRoute.To.Tip, "a tip in deployment answers Enter, not the start");
        Check(EnterRoute.Of(no, tipUp: no, deploying: true, pursuing: no, resultUp: no) == EnterRoute.To.Start, "with no tip Enter starts the battle");
        // victory with men still running: the pursuit is the screen; its end is one step and the tally waits for a fresh press
        Check(EnterRoute.Of(no, tipUp: no, deploying: no, pursuing: true, resultUp: no) == EnterRoute.To.Pursuit, "Enter ends the pursuit");
        Check(EnterRoute.Of(no, tipUp: true, deploying: no, pursuing: true, resultUp: no) == EnterRoute.To.Tip, "a tip answers Enter before the pursuit ends");
        // the update after: the pursuit is over and the tally is up; the next press, and only it, closes the tally
        Check(EnterRoute.Of(no, tipUp: no, deploying: no, pursuing: no, resultUp: true) == EnterRoute.To.Result, "Enter closes the tally that is up");
        Check(EnterRoute.Of(no, tipUp: no, deploying: no, pursuing: no, resultUp: no) == EnterRoute.To.Nothing, "a tally still coming (the first moments of the win) takes no Enter");
        // the menu and the key list keep Enter to themselves, so a result under the key list is not closed by it
        Check(EnterRoute.Of(menuOrHelp: true, tipUp: true, deploying: true, pursuing: true, resultUp: true) == EnterRoute.To.Nothing, "the menu or the key list takes Enter");
    }
}

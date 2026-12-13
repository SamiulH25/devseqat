using Microsoft.Xna.Framework.Input;

namespace Ironfield;

/// The keys of the companies you command, worked out in one place for the key presses, the badges on the cards and the help.
/// A company answers to the key it was given, else to its place in the roster: 1 to 9, and none from the tenth on. A place
/// is held dead or alive, and once the fight begins it is fixed (`Squad.KeyPlace`), so a loss or a fold never moves anyone
/// else's key. No key belongs to two companies and 0 always means all.
public static class CompanyKeys
{
    /// Orders go to every company.
    public const Keys All = Keys.D0;

    /// The key a place in the roster carries when nobody chose another: 1-9 for the first nine, none after.
    public static Bind? Place(int index) => index is >= 0 and < 9 ? new Bind(Keys.D1 + index, null) : null;

    /// The place each company of `roster` holds: its place in the roster until the fight begins, then the one it had (a
    /// company raised since, by a split or a relief, takes the next).
    static int[] Places(IReadOnlyList<Squad> roster)
    {
        var places = new int[roster.Count];
        int next = 0;
        foreach (var s in roster) if (s.KeyPlace >= next) next = s.KeyPlace + 1;
        for (int i = 0; i < roster.Count; i++) places[i] = roster[i].KeyPlace >= 0 ? roster[i].KeyPlace : next > 0 ? next++ : i;
        return places;
    }

    /// What each company of `roster` answers to, in the same order (null: no key). A key someone chose beats a place and the
    /// first to hold it keeps it; a place a chosen key has taken, and the tenth place onward, have none.
    public static Bind?[] Resolve(IReadOnlyList<Squad> roster)
    {
        var keys = new Bind?[roster.Count];
        var held = new HashSet<Bind>();
        for (int i = 0; i < roster.Count; i++)
            if (roster[i].CustomBind is { Key: not Keys.D0 } b && held.Add(b)) keys[i] = b;
        var places = Places(roster);
        for (int i = 0; i < roster.Count; i++)
            if (keys[i] == null && Place(places[i]) is Bind p && held.Add(p)) keys[i] = p;
        return keys;
    }

    /// A key as a card or the help shows it: "-" for a company with none.
    public static string Label(Bind? key) => key?.ToString() ?? "-";

    /// The place in `roster` of the company a key press means (`keys` from `Resolve`), or -1.
    public static int Holder(Bind?[] keys, Keys pressed)
    {
        for (int i = 0; i < keys.Length; i++) if (keys[i] is { Key: Keys k } && k == pressed) return i;
        return -1;
    }

    /// The keys as the help says them: "1-9" for a run of digits, else each company's own, in order.
    public static string Say(IReadOnlyList<Squad> roster)
    {
        var keys = Resolve(roster);
        var own = new List<Bind>();
        for (int i = 0; i < keys.Length; i++)
            if (keys[i] is Bind k && roster[i].Alive > 0) own.Add(k);
        if (own.Count == 0) return "-";
        bool run = own.Count > 1;
        for (int i = 1; i < own.Count && run; i++)
            run = own[i].Key is Keys b && own[i - 1].Key is Keys a && a >= Keys.D0 && b <= Keys.D9 && b == a + 1;
        return run ? $"{own[0]}-{own[^1]}" : string.Join(" ", own);
    }

    /// Why `key` cannot be a company's key, or null if it can: 0 is kept for all companies, and a key an order or a move
    /// already answers to would do both at once. The map's own keys do not count: the field is another screen.
    public static string? Refuse(Controls ctl, Keys key)
    {
        if (key == All) return "0 is kept for all companies.";
        var bind = new Bind(key, null);
        foreach (var (act, list) in ctl.Binds)
            if (list.Contains(bind) && Controls.Labels.TryGetValue(act, out var what) && !what.EndsWith("(MAP)"))
                return $"{bind} is already {what.ToLowerInvariant()}.";
        return null;
    }

    /// Give `s` the key `key` and say what came of it. Another company that answers to it trades: it takes the key `s` had
    /// (or none), so two companies never wear one key. A refused key changes nothing (`Refuse`).
    public static (bool Done, string Say) Assign(IReadOnlyList<Squad> roster, Squad s, Keys key, Controls ctl, Func<Squad, string> name)
    {
        if (Refuse(ctl, key) is string why) return (false, $"{name(s)}: {why}");
        int me = IndexOf(roster, s);
        if (me < 0) return (false, $"{name(s)} is not yours to give a key.");
        var keys = Resolve(roster);
        var want = new Bind(key, null);
        if (keys[me] == want) return (true, $"{name(s)}: hotkey stays {want}.");
        int other = Holder(keys, key);
        var had = keys[me];
        s.CustomBind = want;
        if (other < 0) return (true, $"{name(s)}: hotkey set to {want}.");
        // the one that held it takes what this one gave up: a company with nothing to take goes back to its place, or has none
        roster[other].CustomBind = had;
        return (true, Resolve(roster)[other] is Bind gave
            ? $"{name(s)}: hotkey set to {want}; {name(roster[other])} takes {gave}."
            : $"{name(s)}: hotkey set to {want}; {name(roster[other])} has none now.");
    }

    /// Hand a company's key back to its place; a company on that key trades it for the one this had.
    public static string Reset(IReadOnlyList<Squad> roster, Squad s, Func<Squad, string> name)
    {
        int me = IndexOf(roster, s);
        if (me >= 0 && Place(Places(roster)[me]) is { Key: Keys at })
        {
            var keys = Resolve(roster);
            int other = Holder(keys, at);
            if (other >= 0 && other != me) roster[other].CustomBind = keys[me];
        }
        s.CustomBind = null;
        var now = me < 0 ? null : Resolve(roster)[me];
        return now is Bind b ? $"{name(s)}: hotkey back to {b}." : $"{name(s)}: no key; its place is past 9.";
    }

    /// Put the keys a campaign remembered (company id -> key) on the companies of `roster`, by the same rules as a key given in
    /// deployment: one that is refused or unreadable is dropped, and one another company already answers to trades. Returns what
    /// was dropped, for the log.
    public static List<string> Restore(IReadOnlyList<Squad> roster, IReadOnlyDictionary<int, string> saved, Controls ctl, Func<Squad, string> name)
    {
        var dropped = new List<string>();
        foreach (var s in roster)
        {
            if (s.Company is not { } co || !saved.TryGetValue(co.Id, out var text)) continue;
            if (Bind.Parse(text) is not { Key: Keys k }) { dropped.Add($"{name(s)}: {text} is not a key."); continue; }
            var (done, say) = Assign(roster, s, k, ctl, name);
            if (!done) dropped.Add(say);
        }
        return dropped;
    }

    static int IndexOf(IReadOnlyList<Squad> roster, Squad s)
    {
        for (int i = 0; i < roster.Count; i++) if (roster[i] == s) return i;
        return -1;
    }
}

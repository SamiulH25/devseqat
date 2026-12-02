using Microsoft.Xna.Framework;

namespace Ironfield;

/// Folding a company into another in battle (docs/archive/COMBAT_QOL.md Q1): a worn company's standing men join a fuller one and
/// fill its ranks from behind. The fallen and the fled stay with their own colours, so each company's result still goes back to it.
public sealed partial class Battle
{
    /// How far apart two companies may stand and still fold together (metres between their centres).
    public const float MergeReach = 120;

    /// Folds made this tick, for the replay (from, into, maxMove; 0 = all).
    List<(int From, int Into, int Count)>? mergeRecords;

    /// Reorder a commanded company to slot index `toIndex` (0-based) among Commanded.
    public void ReorderCommanded(Squad s, int toIndex)
    {
        var list = Commanded.ToList();
        int fromIndex = list.IndexOf(s);
        if (fromIndex < 0) return;
        toIndex = Math.Clamp(toIndex, 0, list.Count - 1);
        if (fromIndex == toIndex) return;
        list.RemoveAt(fromIndex);
        list.Insert(toIndex, s);
        for (int i = 0; i < list.Count; i++) list[i].RosterOrder = i;
    }

    /// Maximum men a division of this troop type can hold (campaign company cap, or its own size if larger).
    public static int MaxDivisionSize(Squad s)
    {
        string id = s.PrimaryTroopId;
        int cap = 0;
        if (id.Length > 0 && Troops.Has(id))
        {
            string role = s.Company?.Role is { Length: > 0 } r ? r : Rules.TroopRole(id);
            cap = Rules.CapOf(id, role);
        }
        return Math.Max(Math.Max(1, cap), Math.Max(s.StartCount, s.Alive));
    }

    /// Resolve which of two same-type divisions receives men: the larger division takes men from the smaller (ties go to drop target `b`).
    public static (Squad From, Squad Into) MergePair(Squad a, Squad b)
    {
        if (a.Alive > b.Alive) return (b, a);
        if (b.Alive > a.Alive) return (a, b);
        bool aHero = a.Units.Any(u => u.Hero && u.Active), bHero = b.Units.Any(u => u.Hero && u.Active);
        if (aHero && !bHero) return (b, a);
        return (a, b);
    }

    /// Why two dragged divisions cannot merge (same troop type, space in the larger division); null if they can.
    public string? CannotMergeSameType(Squad a, Squad b, bool deploying)
    {
        if (a == b) return "PICK TWO DIVISIONS";
        if (a.Team != b.Team) return "NOT YOUR DIVISION";
        if (a.FoldedInto != null || b.FoldedInto != null || a.Alive == 0 || b.Alive == 0) return "THAT DIVISION IS GONE";
        if (a.AiControlled || b.AiControlled) return "AN ALLY KEEPS ITS OWN COLOURS";
        if (a.Division != b.Division) return "DIFFERENT OFFICER POSTS";
        if (a.Swarm || b.Swarm) return "CREATURES KEEP TO THEIR OWN PACK";
        string ta = a.PrimaryTroopId, tb = b.PrimaryTroopId;
        if (ta.Length == 0 || ta != tb) return "ONLY DIVISIONS OF THE SAME TYPE CAN MERGE";
        var (from, into) = MergePair(a, b);
        if (!deploying)
        {
            if (from.InContact) return $"${from.Name.ToUpperInvariant()} IS AT BLOWS: PULL IT OUT FIRST";
            float d = Vector2.Distance(from.Center, into.Center);
            if (d > MergeReach) return $"TOO FAR APART (${d:0} M): BRING THEM WITHIN ${MergeReach:0} M";
        }
        if (!Movers(from).Any()) return $"NO MEN TO MOVE FROM ${from.Name.ToUpperInvariant()}";
        int max = MaxDivisionSize(into);
        if (into.Alive >= max) return $"${into.Name.ToUpperInvariant()} IS FULL (${into.Alive}/${max})";
        return null;
    }

    /// How many men would transfer when dragging `a` onto `b` (0 if blocked).
    public int MergeGain(Squad a, Squad b, bool deploying)
    {
        if (CannotMergeSameType(a, b, deploying) != null) return 0;
        var (from, into) = MergePair(a, b);
        int space = Math.Max(0, MaxDivisionSize(into) - into.Alive);
        return Math.Min(Movers(from).Count(), space);
    }

    /// Drag-and-drop merge of two same-type divisions: fills the larger division up to its max cap.
    /// Returns the number of men moved (0 if blocked).
    public int MergeUpToMax(Squad a, Squad b, bool deploying = false, bool record = true)
    {
        if (CannotMergeSameType(a, b, deploying) != null) return 0;
        var (from, into) = MergePair(a, b);
        int space = Math.Max(0, MaxDivisionSize(into) - into.Alive);
        int move = Math.Min(Movers(from).Count(), space);
        if (move <= 0) return 0;
        if (record && Recording != null) (mergeRecords ??= new()).Add((Squads.IndexOf(from), Squads.IndexOf(into), move));
        return FoldCount(from, into, move, snap: deploying);
    }

    /// The men of `from` who would walk over: standing, not fleeing, not its companion.
    static IEnumerable<Unit> Movers(Squad from) => from.Units.Where(u => u.Active && !u.Routing && !u.Hero);

    /// Why `from` cannot fold into `into` now; null if it can.
    public string? CannotMerge(Squad from, Squad into)
    {
        if (from == into) return "PICK TWO COMPANIES";
        if (from.Team != into.Team) return "NOT YOUR COMPANY";
        if (from.FoldedInto != null || into.FoldedInto != null || from.Alive == 0 || into.Alive == 0) return "THAT COMPANY IS GONE";
        if (from.AiControlled || into.AiControlled) return "AN ALLY'S COMPANY KEEPS ITS OWN COLOURS";
        if (from.Division != into.Division) return "THEY SERVE IN DIFFERENT DIVISIONS";
        if (from.Swarm || into.Swarm) return "CREATURES KEEP TO THEIR OWN PACK";
        if (CasterCompany(from) || CasterCompany(into)) return "MAGES KEEP THEIR OWN CIRCLE";
        if (from.Cavalry != into.Cavalry) return "HORSE AND FOOT CANNOT FORM ONE COMPANY";
        if (from.Units[0].Type.Ammo > 0 != into.Units[0].Type.Ammo > 0) return "ARCHERS AND MEN AT ARMS FIGHT APART";
        if (from.Units.Any(u => u.Hero && u.Active)) return $"A COMPANION LEADS {from.Name.ToUpperInvariant()}: FOLD THE OTHER INTO IT";
        if (from.InContact) return $"{from.Name.ToUpperInvariant()} IS AT BLOWS: PULL IT OUT FIRST";
        if (Movers(from).Count() == from.Units.Count && Root(from) != Root(into)) return $"{from.Name.ToUpperInvariant()} HAS LOST NO MEN"; // halves of a split company may rejoin whole
        float d = Vector2.Distance(from.Center, into.Center);
        if (d > MergeReach) return $"TOO FAR APART ({d:0} M): BRING THEM WITHIN {MergeReach:0} M";
        return null;
    }

    /// Fold `from` into `into`: its standing men join `into` (they walk to the back of its ranks), the drill and order of
    /// the joined company are the weighted mix, a little shaken. Returns the men moved (0 and nothing done if it cannot).
    public int Merge(Squad from, Squad into, bool record = true)
    {
        if (CannotMerge(from, into) != null) return 0;
        if (record && Recording != null) (mergeRecords ??= new()).Add((Squads.IndexOf(from), Squads.IndexOf(into), 0));
        return FoldCount(from, into, 0, snap: false);
    }

    /// Move `maxMove` (0 = all) standing men from `from` into `into`. When all of `from` moves, `from` folds completely;
    /// otherwise `from` stays on the field with its remaining men.
    int FoldCount(Squad from, Squad into, int maxMove, bool snap = false)
    {
        var allMovers = Movers(from).ToList();
        int n = maxMove > 0 ? Math.Min(maxMove, allMovers.Count) : allMovers.Count;
        int had = into.Alive;
        if (n == 0) return 0;
        var movers = allMovers.Take(n).ToList();
        float w = n / (float)(had + n);
        into.Drill = MathHelper.Lerp(into.Drill, from.Drill, w);
        into.Formed = MathHelper.Lerp(into.Formed, from.Formed, w) * (1 - 0.3f * w); // newcomers shuffle the ranks for a while
        foreach (var u in movers)
        {
            from.Units.Remove(u);
            into.Units.Add(u);
            u.Squad = into;
            u.Mods = u.Type.Mods + into.Mods;
            into.MarchSpeed = MathF.Min(into.MarchSpeed, u.Type.Speed);
        }
        // Two unhurt halves rejoining leave one empty: it keeps a stand-in (not on the field, never active) so the
        // company is never without a first man.
        if (from.Units.Count == 0) from.Units.Add(new Unit { Type = movers[0].Type, Team = from.Team, Squad = from, Fled = true, Index = -1, Palette = movers[0].Palette });
        into.StartCount += n;
        from.StartCount = Math.Max(0, from.StartCount - n);
        into.Alive += n;
        from.Alive = from.Units.Count(u => u.Active && !u.Routing);
        into.LayoutN = -1; // deal the places again (BattleRanks.PlaceMen)
        from.LayoutN = -1;
        bool emptied = from.Alive == 0;
        if (emptied)
        {
            from.FoldedInto = into;
            from.Order = Order.Hold;
            from.Target = null;
        }
        Bounds(into);
        if (!emptied) Bounds(from);
        if (snap)
        {
            SnapSquad(into);
            if (!emptied) SnapSquad(from);
        }
        Log(emptied
            ? $"{from.Name}: {n} men fall in with {into.Name}."
            : $"{from.Name}: {n} men reinforce {into.Name} ({into.Alive}/{MaxDivisionSize(into)}).");
        return n;
    }

    /// Replay: repeat a recorded fold (or partial fill-till-max merge).
    public void ReplayMerge(int from, int into, int count = 0) => FoldCount(Squads[from], Squads[into], count, snap: false);
}

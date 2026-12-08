using Microsoft.Xna.Framework;

namespace Ironfield;

/// One side's shared battle-line plan (docs/pre-demo/COMBAT_SHAPE.md CS2):
/// a single middle, facing, and non-overlapping slot per company so the AI general,
/// Front/Wing/Skirmish/Reserve divisions, and Form all place companies from one geometry.
public sealed class LinePlan
{
    public Vector2 Mid;
    public Vector2 Fwd;
    public Vector2 Right => new(Fwd.Y, -Fwd.X);
    public float LeftEnd, RightEnd, FootDepth;
    /// Per-company offset from Mid: X = along Right (+ right, - left), Y = along Fwd (+ ahead, - behind).
    public readonly Dictionary<Squad, Vector2> Slots = new();
    /// Cached count of live companies when Slots were last laid out; when a company falls, slots close up cleanly.
    public int LiveCount = -1;
}

public partial class Battle
{
    readonly LinePlan?[] linePlans = new LinePlan?[2];
    /// Minimum angle off the line's facing before the plan turns toward the foe (35 degrees; cos 35° ≈ 0.819).
    const float LineTurnCos = 0.819f;
    const float LineGap = 4.5f;

    static float SquadWidth(Squad s) => Math.Clamp(s.Columns, 1, Math.Max(1, s.Alive)) * s.Spacing;
    static float SquadDepth(Squad s) => (s.Alive + Math.Max(1, s.Columns) - 1) / Math.Max(1, s.Columns) * s.Spacing;

    /// Build or update a side's shared LinePlan: keeps non-overlapping slots, advances at the pace of the slowest
    /// company, only turns when the foe is > 35° off facing, and closes gaps when a company falls.
    LinePlan EnsureLinePlan(int team, Vector2? holdSpot = null, bool advance = false)
    {
        var plan = linePlans[team];
        var defaultFwd = new Vector2(0, team == 0 ? 1 : -1);
        var active = Squads.Where(s => s.Team == team && s.Alive > 0 && s.FoldedInto == null && s != eGuard && s != Player.Squad && s.Works == null).ToList();

        if (plan == null)
        {
            plan = new LinePlan { Fwd = defaultFwd };
            var footInit = active.Where(s => IsPlanFront(s, team)).ToList();
            plan.Mid = footInit.Count > 0
                ? footInit.Aggregate(Vector2.Zero, (a, s) => a + s.Center) / footInit.Count
                : active.Count > 0 ? active.Aggregate(Vector2.Zero, (a, s) => a + s.Center) / active.Count : centroid[team];
            linePlans[team] = plan;
            RebuildLineSlots(team, plan, active);
        }
        else if (active.Count != plan.LiveCount || active.Any(s => !plan.Slots.ContainsKey(s)))
        {
            RebuildLineSlots(team, plan, active);
        }

        // Turn facing only when the enemy centroid is more than 35 degrees off the current facing.
        int foe = 1 - team;
        var toFoe = centroid[foe] - plan.Mid;
        if (toFoe.LengthSquared() > 16f)
        {
            var foeDir = Vector2.Normalize(toFoe);
            if (Vector2.Dot(plan.Fwd, foeDir) < LineTurnCos)
                plan.Fwd = foeDir;
        }

        if (holdSpot is Vector2 hs)
        {
            plan.Mid = hs;
        }
        else if (advance)
        {
            // Advance at the pace of the slowest live front-line company so the line moves as one body.
            float slowest = float.MaxValue;
            foreach (var s in active)
            {
                if (!IsPlanFront(s, team) || s.Order == Order.Charge || !plan.Slots.TryGetValue(s, out var off)) continue;
                float prog = Vector2.Dot(s.Center - plan.Mid, plan.Fwd) - off.Y;
                if (prog < slowest) slowest = prog;
            }
            if (slowest < float.MaxValue)
            {
                // Step up to 6 m ahead of the slowest company, never racing ahead of stragglers.
                float delta = Math.Clamp(slowest + 6f, 0f, 6f);
                if (delta > 0.1f) plan.Mid += plan.Fwd * delta;
            }
        }
        return plan;
    }

    bool IsPlanFront(Squad s, int team)
    {
        if (s == reserveSquad[team]) return false;
        if (s.Division is { } d) return d.Post == Post.Front;
        return !s.Cavalry && !Ranged(s) && !CasterCompany(s) && !Role(team, "spears").Contains(s);
    }

    /// Lay out every live company of `team` into disjoint lateral/depth slots around `plan.Mid`.
    /// Companies keep their left-to-right order so closing a gap never crosses files.
    void RebuildLineSlots(int team, LinePlan plan, List<Squad> active)
    {
        plan.Slots.Clear();
        plan.LiveCount = active.Count;
        var right = plan.Right;
        float LatOf(Squad s) => Vector2.Dot(s.Center - plan.Mid, right);

        var front = new List<Squad>();
        var leftWing = new List<Squad>();
        var rightWing = new List<Squad>();
        var bows = new List<Squad>();
        var reserve = new List<Squad>();

        var spearsList = Role(team, "spears");
        foreach (var s in active)
        {
            if (s == reserveSquad[team] || s.Division is { Post: Post.Reserve }) { reserve.Add(s); continue; }
            if (s.Division is { Post: Post.LeftWing }) { leftWing.Add(s); continue; }
            if (s.Division is { Post: Post.RightWing }) { rightWing.Add(s); continue; }
            if (s.Division is { Post: Post.Skirmish } || Ranged(s) || CasterCompany(s)) { bows.Add(s); continue; }
            if (s.Division is { Post: Post.Front }) { front.Add(s); continue; }
            if (s.Cavalry) { rightWing.Add(s); continue; }
            if (spearsList.Contains(s)) { leftWing.Add(s); continue; }
            front.Add(s);
        }

        // If no foot remain in front, bows become the front row.
        if (front.Count == 0 && bows.Count > 0) { front.AddRange(bows); bows.Clear(); }

        // The general's shield foot makes the first row; foot without shields stands behind it, out of the arrows' way.
        var behind = new List<Squad>();
        if (GeneralLed(team) && front.Any(Shielded)) { behind = front.Where(s => !Shielded(s)).ToList(); front.RemoveAll(s => !Shielded(s)); }

        // 1. Front row: packed left-to-right with guaranteed LineGap clearance.
        front.Sort((a, b) => LatOf(a).CompareTo(LatOf(b)));
        float totalFront = front.Sum(SquadWidth) + LineGap * Math.Max(0, front.Count - 1);
        float cursor = -totalFront * 0.5f;
        float maxDepth = 0f;
        foreach (var s in front)
        {
            float w = SquadWidth(s);
            plan.Slots[s] = new Vector2(cursor + w * 0.5f, 0f);
            cursor += w + LineGap;
            maxDepth = MathF.Max(maxDepth, SquadDepth(s));
        }
        plan.LeftEnd = front.Count > 0 ? -totalFront * 0.5f : -10f;
        plan.RightEnd = front.Count > 0 ? totalFront * 0.5f : 10f;
        plan.FootDepth = MathF.Max(4f, maxDepth);
        if (behind.Count > 0)
        {
            behind.Sort((a, b) => LatOf(a).CompareTo(LatOf(b)));
            float at = -(behind.Sum(SquadWidth) + LineGap * (behind.Count - 1)) * 0.5f, deep = 0f, back = plan.FootDepth + 4f;
            foreach (var s in behind)
            {
                float w = SquadWidth(s);
                plan.Slots[s] = new Vector2(at + w * 0.5f, -back);
                at += w + LineGap;
                deep = MathF.Max(deep, SquadDepth(s));
            }
            plan.FootDepth = back + deep;
        }

        // 2. Left wing (spears / left division): strictly past LeftEnd, expanding outward to the left.
        leftWing.Sort((a, b) => LatOf(b).CompareTo(LatOf(a))); // inner-most first
        float lx = plan.LeftEnd - 7f;
        foreach (var s in leftWing)
        {
            float w = SquadWidth(s);
            plan.Slots[s] = new Vector2(lx - w * 0.5f, -1.5f);
            lx -= w + LineGap;
        }

        // 3. Right wing (horse / right division): strictly past RightEnd, expanding outward to the right.
        rightWing.Sort((a, b) => LatOf(a).CompareTo(LatOf(b))); // inner-most first
        float rx = plan.RightEnd + 7f;
        foreach (var s in rightWing)
        {
            float w = SquadWidth(s);
            plan.Slots[s] = new Vector2(rx + w * 0.5f, -2.5f);
            rx += w + LineGap;
        }

        // 4. Bows & casters: packed cleanly behind the front row's depth.
        bows.Sort((a, b) => LatOf(a).CompareTo(LatOf(b)));
        float totalBows = bows.Sum(SquadWidth) + LineGap * Math.Max(0, bows.Count - 1);
        float bx = -totalBows * 0.5f;
        float bowDepth = 0f;
        float bowY = -(plan.FootDepth + 7f);
        foreach (var s in bows)
        {
            float w = SquadWidth(s);
            float extra = CasterCompany(s) ? -6f : 0f;
            plan.Slots[s] = new Vector2(bx + w * 0.5f, bowY + extra);
            bx += w + LineGap;
            bowDepth = MathF.Max(bowDepth, SquadDepth(s));
        }

        // 5. Reserve: cleanly behind both foot and bows.
        reserve.Sort((a, b) => LatOf(a).CompareTo(LatOf(b)));
        float totalRes = reserve.Sum(SquadWidth) + LineGap * Math.Max(0, reserve.Count - 1);
        float resX = -totalRes * 0.5f;
        float resY = -(plan.FootDepth + (bows.Count > 0 ? bowDepth + 14f : 14f));
        foreach (var s in reserve)
        {
            float w = SquadWidth(s);
            plan.Slots[s] = new Vector2(resX + w * 0.5f, resY);
            resX += w + LineGap;
        }
    }

    /// World-space dry anchor for a company in its side's LinePlan.
    Vector2 PlanAnchor(LinePlan plan, Squad s)
    {
        var off = plan.Slots.TryGetValue(s, out var v) ? v : Vector2.Zero;
        return DryAnchor(plan.Mid + plan.Right * off.X + plan.Fwd * off.Y, plan.Fwd);
    }
}

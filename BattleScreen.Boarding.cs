using Microsoft.Xna.Framework;

namespace Ironfield;

/// A boarding as it looks (docs/post-demo/NAVAL.md): grapnels whirled across with their lines, the hulls hauled in, gangboards
/// swung up and slammed down one after another, spray and splinters between the sides, and men going over the rails on them.
/// Drawing and sound only: the sim lays the way across at once (BattleBoarding.cs).
sealed partial class BattleScreen
{
    const float BoardFall = 0.55f, BoardRipple = 0.13f, Vault = 0.95f;
    static readonly Color HookCol = new(66, 60, 56, 5), LineCol = new(112, 88, 56, 0), SpikeCol = new(96, 104, 116, 9), GangCol = new(206, 166, 108, 0);

    /// When each gangboard starts to fall, and whether it has struck home.
    readonly Dictionary<Plank, (float From, bool Down)> boards = new();
    readonly HashSet<(Vessel, Vessel, int)> hooksThrown = new(), hooksHome = new();
    object? boardedFor;

    void DrawBoarding(Sea sea)
    {
        if (boardedFor != battle) { boardedFor = battle; boards.Clear(); hooksThrown.Clear(); hooksHome.Clear(); scrumAt.Clear(); }
        foreach (var (a, b, t) in battle.Grapplings) Grapnels(a, b, t);
        TeamFeet();
        // a pair let go may be hooked again
        hooksThrown.RemoveWhere(h => !battle.Grappled(h.Item1, h.Item2));
        hooksHome.RemoveWhere(h => !battle.Grappled(h.Item1, h.Item2));
        foreach (var p in battle.Planks)
        {
            if (p.Broken) continue;
            if (!boards.TryGetValue(p, out var s)) boards[p] = s = (NewBoard(p), false);
            float age = battle.Time - s.From;
            Lines(p.A, p.B, p);
            if (age < 0) continue;
            if (!s.Down && age >= BoardFall) { boards[p] = (s.From, true); Slam(p, sea); }
            Gangboard(p, age);
            if (s.Down) Scrum(p, sea);
        }
    }

    /// A small ring in his side's colour under each man of two crews that share a way across: steel looks like steel.
    void TeamFeet()
    {
        foreach (var u in battle.Units)
        {
            if (!u.Active || u.Vessel is not { } v || !battle.Planks.Any(p => !p.Broken && (p.A == v || p.B == v))) continue;
            var col = Style.Sides[battle.Options.Palette[u.Team]].Ui;
            Vector3 At(float a)
            {
                var p = u.Pos + new Vector2(MathF.Cos(a), MathF.Sin(a)) * 0.45f;
                return new(p.X, battle.Terrain.Height(p) + 0.07f, p.Y);
            }
            for (int i = 0; i < 8; i++) Beam3D(At(i * MathF.Tau / 8), At((i + 1) * MathF.Tau / 8), 0.025f, new Color(col.R * 3 / 4, col.G * 3 / 4, col.B * 3 / 4, 0));
        }
    }

    /// The time a board just laid begins to fall: each a beat after the one before it between the same hulls, and for the first
    /// of them the horn, the shout and the shudder.
    float NewBoard(Plank p)
    {
        int already = boards.Keys.Count(o => !o.Broken && o.A == p.A && o.B == p.B);
        if (already == 0 && battle.Time - p.At < 1)
        {
            var boarder = p.By ?? p.A;
            var caught = boarder == p.A ? p.B : p.A;
            hud.SeaShout($"THE {boarder.Name.ToUpperInvariant()} BOARDS THE {caught.Name.ToUpperInvariant()}!", boarder.Team == 0);
            host.Audio?.Play(Cue.HornCharge, 0.8f, priority: true);
            host.Audio?.Play(Cue.Cheer, 0.7f);
            if (battle.Player.Vessel is { } on && (on == p.A || on == p.B)) Kick(0.6f);
        }
        return p.At + already * BoardRipple;
    }

    void Slam(Plank p, Sea sea)
    {
        var mid = (p.EndA + p.EndB) / 2;
        var along = p.EndB - p.EndA;
        float water = sea.Height(mid, battle.Time);
        Splash(mid, water + 0.3f, Vector2.Zero, 26, 5.5f, FoamCol, 0.32f); // the sea squeezed up between the sides
        foreach (var (end, hull) in new[] { (p.EndA, p.A), (p.EndB, p.B) })
            Splash(end, hull.DeckHeight(end) + 0.9f, Vessel.Rotate(along, MathHelper.PiOver2) * 0.2f, 9, 3.2f, SplinterCol, 0.2f);
        host.Audio?.Play(Cue.Crash, 0.28f);
        if (battle.Player.Vessel is { } on && (on == p.A || on == p.B)) Kick(0.14f);
    }

    /// How high above the straight line a board rides over the two rails, by the share of the way along it.
    static float Arch(float along) => Vault * MathHelper.SmoothStep(0, 1, MathHelper.Clamp(MathF.Min(along, 1 - along) / 0.24f, 0, 1));

    /// A man on a gangboard is up over the rails on it, springing as he runs.
    float BoardingLift(Unit u)
    {
        if (!u.Active) return 0;
        foreach (var p in battle.Planks)
        {
            if (p.Broken || !p.Holds(u.Pos)) continue;
            p.Nearest(u.Pos, out float along);
            if (along <= 0.02f || along >= 0.98f) continue;
            float spring = u.Vel.LengthSquared() > 0.5f ? MathF.Abs(MathF.Sin(battle.Time * 7 + u.Index)) * (u.Index % 3 == 0 ? 1.8f : 0.4f) : 0; // some leap the gap outright
            return Arch(along) + spring * MathF.Sin(along * MathF.PI);
        }
        return 0;
    }

    readonly Dictionary<Plank, float> scrumAt = new();

    /// Where both sides meet at the end of a board: sparks off steel, shields and splinters knocked into the gap, the sea
    /// splashing up under what falls.
    void Scrum(Plank p, Sea sea)
    {
        if (scrumAt.TryGetValue(p, out float next) && battle.Time < next) return;
        scrumAt[p] = battle.Time + 0.18f + (float)seaDice.NextDouble() * 0.3f;
        var along = p.EndB - p.EndA;
        foreach (var end in new[] { p.EndA, p.EndB })
        {
            bool ours = false, theirs = false;
            foreach (var u in battle.Units)
                if (u.Active && Vector2.DistanceSquared(u.Pos, end) < 5) { if (u.Team == 0) ours = true; else theirs = true; }
            if (!ours || !theirs) continue;
            var at = end + new Vector2(Spread(1), Spread(1));
            var gap = (p.EndA + p.EndB) / 2 + Vessel.Rotate(along, MathHelper.PiOver2) * Spread(0.3f);
            AddSparkFlash(at, 1.4f, 0.7f, new Color(255, 232, 170));
            Spray(at, 1.3f, 16, new Color(255, 232, 165), 5.5f, 0.35f, 0.11f, true);
            if (seaDice.Next(3) == 0) Spray(at, 1.0f, 3, new Color(150, 144, 136), 0.8f, 2.2f, 0.4f, false, 0.9f); // the dust and breath of it
            if (seaDice.Next(4) == 0) Splash(gap + new Vector2(Spread(2), Spread(2)), sea.Height(gap, battle.Time) + 0.2f, Vector2.Zero, 34, 6.5f, FoamCol, 0.34f);
            var water = sea.Height(gap, battle.Time);
            Throw(at, battle.Terrain.Height(at) + 1.2f, (gap - at) * 0.8f, 3, 2.6f, 0.6f, 0.08f, seaDice.Next(2) == 0 ? SplinterCol : OarCol);
            Splash(gap, water + 0.1f, Vector2.Zero, 14, 3, FoamCol, 0.22f);
        }
    }

    void Gangboard(Plank p, float age)
    {
        Vector3 from = new(p.EndA.X, p.A.DeckHeight(p.EndA) + 0.12f, p.EndA.Y), to = new(p.EndB.X, p.B.DeckHeight(p.EndB) + 0.12f, p.EndB.Y);
        var run = to - from;
        float length = run.Length();
        if (length < 0.2f) return;
        var flat = Vector3.Normalize(new Vector3(run.X, 0, run.Z));
        var side = new Vector3(-flat.Z, 0, flat.X) * (Plank.Width * 0.42f);
        // stood nearly upright at the boarder's rail, it falls faster and faster and bounces once
        float k = MathHelper.Clamp(age / BoardFall, 0, 1), up = (1 - k * k) * 1.55f;
        if (age > BoardFall && age < BoardFall + 0.3f) up = MathF.Sin((age - BoardFall) / 0.3f * MathF.PI) * 0.09f;
        var pivot = from - flat * 0.5f;
        Vector3 At(float s, float lift)
        {
            float d = (s * (length + 1f)), along = MathHelper.Clamp((d - 0.5f) / length, 0, 1);
            var straight = pivot + (flat * d + Vector3.UnitY * (run.Y * along));
            float high = Arch(along) * k + lift;
            if (up <= 0) return straight + Vector3.UnitY * high;
            return pivot + flat * (d * MathF.Cos(up)) + Vector3.UnitY * (run.Y * along * k + d * MathF.Sin(up) + high);
        }
        const int parts = 8;
        for (int i = 0; i < parts; i++)
        {
            float a = i / (float)parts, b = (i + 1f) / parts;
            Slab3D(At(a, 0) - side, At(b, 0) - side, At(b, 0) + side, At(a, 0) + side, 0.18f, GangCol);
            Slab3D(At(a, 0.07f) - side * 0.96f, At(a + 0.02f, 0.07f) - side * 0.96f, At(a + 0.02f, 0.07f) + side * 0.96f, At(a, 0.07f) + side * 0.96f, 0.07f, RailCol); // cleats
            foreach (float e in new[] { -1f, 1f })
            {
                Beam3D(At(a, 0.09f) + side * e, At(b, 0.09f) + side * e, 0.1f, RailCol);
                Beam3D(At(a, 0.95f) + side * e, At(b, 0.95f) + side * e, 0.04f, LineCol); // hand rope
                if (i % 2 == 0) Beam3D(At(a, 0) + side * e, At(a, 1) + side * e, 0.06f, RailCol);
            }
        }
        // the iron beak that bites her deck
        Beam3D(At(0.97f, 0.05f), At(1, -0.45f), 0.11f, SpikeCol);
    }

    /// A slab by its four top corners: top, underside and edges, in the deck's boards.
    void Slab3D(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float thick, Color col)
    {
        var drop = new Vector3(0, thick, 0);
        void Face(Vector3 p, Vector3 q, Vector3 r, Vector3 s)
        {
            var n = Vector3.Cross(r - p, s - q);
            if (n.LengthSquared() < 1e-10f) return;
            n.Normalize();
            if (Vector3.Dot(n, eye - p) < 0) n = -n;
            VertexPNCT At(Vector3 v, float u, float w) => new(v, n, col, new Vector2(105 * MeshKit3D.PaintedFrom + u, w)); // cell 104, the deck tile
            float run = Vector3.Distance(p, q) / 2, wide = Vector3.Distance(p, s) / 2;
            units3D.Add(At(p, 0, 0)); units3D.Add(At(q, 0, run)); units3D.Add(At(r, wide, run));
            units3D.Add(At(p, 0, 0)); units3D.Add(At(r, wide, run)); units3D.Add(At(s, wide, 0));
        }
        Face(a, b, c, d);
        Face(a - drop, b - drop, c - drop, d - drop);
        Face(a, b, b - drop, a - drop);
        Face(d, c, c - drop, d - drop);
    }

    /// A hanging line from p to q, sagging by `sag` at the middle.
    void Rope3D(Vector3 p, Vector3 q, float sag)
    {
        var last = p;
        for (int i = 1; i <= 12; i++)
        {
            float s = i / 12f;
            var next = Vector3.Lerp(p, q, s) - new Vector3(0, MathF.Sin(s * MathF.PI) * sag, 0);
            Beam3D(last, next, 0.028f, LineCol);
            last = next;
        }
    }

    /// A rail point on `on`'s side toward `to`, so far along her length (-1 stern to 1 bow).
    static Vector3 RailPoint(Vessel on, Vessel to, float share)
    {
        float side = MathF.Sign(on.Local(to.Pos).Y);
        var q = on.Clamp(on.World(new(share * on.HalfLength * 0.72f, (side == 0 ? 1 : side) * on.HalfBeam * 2)));
        return new(q.X, on.DeckHeight(q) + 0.9f, q.Y);
    }

    /// Five grapnels thrown a beat apart, each whirling over in an arc with its line paying out; once home they hold and
    /// the lines come taut as she is hauled in.
    void Grapnels(Vessel a, Vessel b, float t)
    {
        for (int i = 0; i < 5; i++)
        {
            float start = i * 0.21f + 0.05f * (i % 3), flight = 0.75f, age = t - start;
            if (age < 0) continue;
            float share = -0.9f + 1.8f * ((i * 3) % 5) / 4f;
            Vector3 from = RailPoint(a, b, share), to = RailPoint(b, a, share * (Vector2.Dot(a.Forward, b.Forward) < 0 ? -1 : 1));
            if (hooksThrown.Add((a, b, i))) host.Audio?.Play(Cue.Throw, 0.35f);
            // the line runs back from the rail to the hands that threw it, well inboard
            var inboard = Vector2.Lerp(new(from.X, from.Z), a.Pos + a.Forward * share * a.HalfLength * 0.72f, 0.75f);
            from = new(inboard.X, a.DeckHeight(inboard) + 1.1f, inboard.Y);
            float k = MathHelper.Clamp(age / flight, 0, 1), high = 2.5f + Vector3.Distance(from, to) * 0.18f;
            var at = Vector3.Lerp(from, to, k) + new Vector3(0, MathF.Sin(k * MathF.PI) * high, 0);
            if (k >= 1 && hooksHome.Add((a, b, i)))
            {
                host.Audio?.Play(Cue.LadderHook, 0.4f);
                Splash(new(to.X, to.Z), to.Y, Vector2.Zero, 7, 2.6f, SplinterCol, 0.18f);
            }
            float haul = MathHelper.Clamp((age - flight) / (Battle.HookTime - flight), 0, 1);
            Rope3D(from, at, k < 1 ? 0.5f : 1.1f * (1 - haul) + 0.2f);
            // three flukes, turning as it flies
            var along = Vector3.Normalize(to - from);
            var across = Vector3.Normalize(Vector3.Cross(along, Vector3.UnitY));
            var over = Vector3.Cross(across, along);
            Beam3D(at - along * 0.3f, at + along * 0.1f, 0.045f, HookCol);
            for (int f = 0; f < 3; f++)
            {
                float turn = (k < 1 ? age * 14 : 0) + f * MathHelper.TwoPi / 3;
                var out2 = across * MathF.Cos(turn) + over * MathF.Sin(turn);
                var tip = at + along * 0.1f + out2 * 0.2f;
                Beam3D(at + along * 0.1f, tip, 0.035f, HookCol);
                Beam3D(tip, tip - along * 0.18f, 0.028f, HookCol);
            }
        }
    }

    /// Once made fast, a lashing at each end of the line of boards.
    void Lines(Vessel a, Vessel b, Plank p)
    {
        if (battle.Planks.FirstOrDefault(o => !o.Broken && o.A == a && o.B == b) != p) return;
        foreach (float share in new[] { -0.95f, 0.95f })
            Rope3D(RailPoint(a, b, share), RailPoint(b, a, share * (Vector2.Dot(a.Forward, b.Forward) < 0 ? -1 : 1)), 0.5f);
    }
}

using System.Runtime.CompilerServices;
using Microsoft.Xna.Framework;

namespace Ironfield;

/// A rigged body gone loose: a point at every joint (and at the end of every limb) falling in the body's own space, held at
/// their lengths, and the bones laid back along them. Drawing only.
sealed partial class SkinnedRig
{
    int[] parent = null!;
    Vector3[] bind = null!;
    /// The points, as bound: one a bone, then one past the end of each limb.
    Vector3[] points = null!;
    int[] owner = null!;
    /// Each bone's way along (a point), and the pair of points across it that stop it spinning (-1 for a plain limb).
    int[] along = null!, left = null!, right = null!;
    (int A, int B, float Len, float Min)[] links = null!;

    public sealed class Corpse
    {
        public Vector3[] P = null!, Prev = null!;
        public float Age, DiedAt;
    }

    static readonly ConditionalWeakTable<Unit, Corpse> corpses = new();

    void Skeleton()
    {
        var kids = Enumerable.Range(0, bones).Select(b => Enumerable.Range(0, bones).Where(c => parent[c] == b).ToList()).ToArray();
        var pts = bind.ToList();
        var own = Enumerable.Range(0, bones).ToList();
        along = new int[bones]; left = new int[bones]; right = new int[bones];
        for (int b = 0; b < bones; b++)
        {
            left[b] = right[b] = -1;
            if (kids[b].Count == 0)
            {
                var flesh = verts.Where(v => v.A == b).Select(v => v.Pos).ToList();
                var mid = flesh.Count > 0 ? flesh.Aggregate(Vector3.Zero, (s, p) => s + p) / flesh.Count : bind[b];
                var tip = bind[b] + (mid - bind[b]) * 1.6f;
                if (Vector3.Distance(tip, bind[b]) < 0.06f) tip = bind[b] + Vector3.UnitZ * 0.1f;
                along[b] = pts.Count; pts.Add(tip); own.Add(b);
                continue;
            }
            // Along: the child on the body's midline (the spine, the neck) if there is one.
            along[b] = kids[b].OrderBy(c => MathF.Abs(bind[c].X - bind[b].X)).First();
            var sides = kids[b].Where(c => c != along[b]).OrderBy(c => bind[c].X).ToList();
            if (sides.Count >= 2) { left[b] = sides[0]; right[b] = sides[^1]; }
        }
        points = pts.ToArray();
        owner = own.ToArray();

        var list = new List<(int, int, float, float)>();
        void Link(int a, int b, float min = 1) => list.Add((a, b, Vector3.Distance(points[a], points[b]), min));
        int Up(int p) => p < bones ? parent[p] : owner[p];
        for (int p = 1; p < points.Length; p++)
        {
            if (Up(p) < 0) continue;
            Link(p, Up(p));
            if (Up(Up(p)) >= 0) Link(p, Up(Up(p)), 0.92f); // a joint folds only so far
        }
        for (int b = 0; b < bones; b++)
            if (left[b] >= 0) { Link(left[b], right[b]); Link(left[b], along[b]); Link(right[b], along[b]); }
        links = list.ToArray();
    }

    /// Lets the body go from the pose in hand and lays the bones where its points have fallen to, `age` seconds on.
    /// `push` and `gravity` are in the body's own units.
    public void Ragdoll(Unit u, Vector3 push, float height, float age, float gravity)
    {
        const float Step = 1f / 60f;
        var c = corpses.GetValue(u, _ => new Corpse());
        if (c.P == null || c.DiedAt != u.DiedAt || age < c.Age - 0.1f) // first sight of it (or it rose and fell again)
        {
            c.P = new Vector3[points.Length];
            c.Prev = new Vector3[points.Length];
            float top = points.Max(p => p.Y);
            for (int i = 0; i < points.Length; i++)
            {
                c.P[i] = Posed(owner[i], points[i]) + Vector3.UnitY * height;
                c.Prev[i] = c.P[i] - push * (c.P[i].Y / top) * Step; // the blow takes the top of it furthest
            }
            c.Age = 0;
            c.DiedAt = u.DiedAt;
        }
        for (float until = Math.Min(age, 5f); c.Age < until; c.Age += Step)
        {
            for (int i = 0; i < c.P.Length; i++)
            {
                var v = (c.P[i] - c.Prev[i]) * 0.985f;
                c.Prev[i] = c.P[i];
                c.P[i] += v;
                c.P[i].Y -= gravity * Step * Step;
            }
            for (int it = 0; it < 6; it++)
            {
                foreach (var (a, b, len, min) in links)
                {
                    var d = c.P[b] - c.P[a];
                    float l = d.Length();
                    if (l < 1e-5f || min < 1 && l >= len * min) continue;
                    var fix = d * (0.5f * (l - len * min) / l);
                    c.P[a] += fix;
                    c.P[b] -= fix;
                }
                for (int i = 0; i < c.P.Length; i++)
                {
                    float floor = i < bones && (parent[i] < 0 || left[i] >= 0) ? 0.14f : 0.06f; // a trunk is thicker than a limb
                    if (c.P[i].Y >= floor) continue;
                    c.P[i].Y = floor;
                    c.Prev[i] = Vector3.Lerp(c.Prev[i], c.P[i], 0.12f); // drag on the ground
                }
            }
        }
        for (int b = 0; b < bones; b++) Lay(b, c.P);
    }

    Vector3 Posed(int b, Vector3 p)
    {
        var q = new Vector4(p, 1);
        return new Vector3(Vector4.Dot(pose[b].X, q), Vector4.Dot(pose[b].Y, q), Vector4.Dot(pose[b].Z, q));
    }

    /// A bone's matrix from where its points are now.
    void Lay(int b, Vector3[] p)
    {
        Vector3 was = points[along[b]] - bind[b], now = p[along[b]] - p[b];
        if (was.LengthSquared() < 1e-8f || now.LengthSquared() < 1e-8f) return;
        Vector3 b1 = Vector3.Normalize(was), n1 = Vector3.Normalize(now), b2, b3, n2, n3;
        if (left[b] >= 0)
        {
            b3 = Vector3.Normalize(Vector3.Cross(points[right[b]] - points[left[b]], b1));
            n3 = Vector3.Normalize(Vector3.Cross(p[right[b]] - p[left[b]], n1));
            b2 = Vector3.Cross(b3, b1);
            n2 = Vector3.Cross(n3, n1);
        }
        else
        {
            // The shortest turn from how it was bound.
            var axis = Vector3.Cross(b1, n1);
            var turn = axis.LengthSquared() > 1e-8f
                ? Quaternion.CreateFromAxisAngle(Vector3.Normalize(axis), MathF.Acos(Math.Clamp(Vector3.Dot(b1, n1), -1, 1)))
                : Quaternion.Identity;
            b2 = Vector3.Normalize(Vector3.Cross(b1, MathF.Abs(b1.X) < 0.9f ? Vector3.UnitX : Vector3.UnitZ));
            b3 = Vector3.Cross(b1, b2);
            n2 = Vector3.Transform(b2, turn);
            n3 = Vector3.Transform(b3, turn);
        }
        Vector4 Row(float x, float y, float z, float at)
        {
            var r = b1 * x + b2 * y + b3 * z;
            return new Vector4(r, at - Vector3.Dot(r, bind[b]));
        }
        pose[b] = new Bone { X = Row(n1.X, n2.X, n3.X, p[b].X), Y = Row(n1.Y, n2.Y, n3.Y, p[b].Y), Z = Row(n1.Z, n2.Z, n3.Z, p[b].Z) };
    }
}

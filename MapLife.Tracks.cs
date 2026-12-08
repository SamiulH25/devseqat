using Microsoft.Xna.Framework;

namespace Ironfield;

/// What walks the country leaves prints: a trail of dark marks behind each monster band near enough to find, so that one can
/// be followed to its owner (docs/pre-demo/SUPERNATURAL.md). Drawing only, remembered while the screen lives.
sealed partial class MapLife
{
    const int TrailLength = 40;
    const float Stride = 3.5f;
    readonly Dictionary<int, List<(Vector2 At, Vector2 Along)>> prints = new();
    readonly Dictionary<int, Vector2> lastPrint = new();

    public void SetWalkers(IEnumerable<(int Id, Vector2 Pos)> walkers)
    {
        foreach (var (id, pos) in walkers)
        {
            if (!lastPrint.TryGetValue(id, out var from)) { lastPrint[id] = pos; continue; }
            var step = pos - from;
            if (step.LengthSquared() < Stride * Stride) continue;
            if (!prints.TryGetValue(id, out var trail)) prints[id] = trail = new();
            trail.Add((pos, Vector2.Normalize(step)));
            if (trail.Count > TrailLength) trail.RemoveAt(0);
            lastPrint[id] = pos;
        }
    }

    void BuildTracks()
    {
        mesh.Tag = BadGround;
        var r = new Random(5);
        foreach (var trail in prints.Values)
            for (int i = 0; i < trail.Count; i++)
            {
                var (at, along) = trail[i];
                var p = at + new Vector2(-along.Y, along.X) * (i % 2 == 0 ? 0.6f : -0.6f);
                mesh.Box(new Vector3(p.X, t.Height(p), p.Y), 0.9f, 0.55f, 0.06f, MathF.Atan2(along.Y, along.X), Ash);
            }
        mesh.Tag = Vector2.Zero;
    }
}

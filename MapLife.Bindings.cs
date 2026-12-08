using Microsoft.Xna.Framework;

namespace Ironfield;

/// The binding stones of the Underlain: a great carved stone in a ring of small ones. It leans as the land is drained,
/// the ground round it dies, and when the thing wakes it lies broken over a hole. Drawing only, from `CampaignState.Bindings`.
sealed partial class MapLife
{
    readonly List<(int Kind, Vector2 Pos, int Stage)> bindings = new();

    public void SetBindings(IEnumerable<(int Kind, Vector2 Pos, int Stage)> list)
    {
        bindings.Clear();
        bindings.AddRange(list);
    }

    static readonly Color OldStone = new(140, 140, 132), OldDark = new(88, 90, 86), DeadEarth = new(74, 62, 52), Pit = new(18, 14, 14);
    /// Each one's own light in the carving: Sallow's, Harrock's, Gorm's.
    static readonly Color[] Marks = { new(170, 230, 90), new(240, 200, 90), new(255, 120, 40) };

    void BuildBindings()
    {
        foreach (var (kind, pos, stage) in bindings)
        {
            var r = new Random(kind * 977 + 31);
            var b = new Vector3(pos.X, t.Height(pos), pos.Y);
            const float k = 1.6f; // big enough to read at the map's zoom
            mesh.Tag = Vector2.Zero;
            if (stage >= 2) mesh.Lump(b + Vector3.Up * 0.05f, new Vector3(5.5f, 0.18f, 5f) * k, DeadEarth, r, 0.3f); // nothing grows here now
            for (int i = 0; i < 8; i++) // the ring
            {
                float a = i * MathF.Tau / 8;
                float h = (0.8f + r.NextSingle() * 0.5f) * (stage >= 3 ? 0.45f : 1);
                mesh.Box(b + new Vector3(MathF.Cos(a) * 3.4f, 0, MathF.Sin(a) * 3.4f) * k, 0.55f * k, 0.4f * k, h * k, a, i % 2 == 0 ? OldStone : OldDark);
            }
            if (stage >= 3) // broken over the hole it left
            {
                mesh.Lump(b + Vector3.Up * 0.25f, new Vector3(2.1f, 0.25f, 1.9f) * k, Pit, r, 0.2f);
                for (int i = 0; i < 4; i++)
                {
                    float a = i * 1.7f + 0.4f;
                    mesh.Box(b + new Vector3(MathF.Cos(a) * 2.1f, 0.1f, MathF.Sin(a) * 2.1f) * k, 1.5f * k, 0.5f * k, 0.55f * k, a + 1.2f, OldStone);
                }
                continue;
            }
            // The great stone, cut in slices so that it can lean.
            float lean = stage == 0 ? 0 : stage == 1 ? 0.12f : 0.3f;
            for (int i = 0; i < 7; i++)
            {
                float up = i * 0.62f, wide = 1.5f - i * 0.13f;
                mesh.Box(b + new Vector3(up * lean * 1.6f, up, 0) * k, wide * k, 0.7f * k, 0.66f * k, 0, i % 3 == 1 ? OldDark : OldStone);
                if (i is >= 2 and <= 4)
                    for (int face = -1; face <= 1; face += 2) // cut into both faces: the camera turns
                        mesh.Box(b + new Vector3(up * lean * 1.6f, up + 0.2f, face * 0.38f) * k, (i == 3 ? 0.8f : 0.4f) * k, 0.06f * k, 0.14f * k, 0, Color.Lerp(OldDark, Marks[kind], stage == 0 ? 0.35f : 1));
            }
        }
    }
}

using System.Text.Json;
using Microsoft.Xna.Framework;

namespace Ironfield;

/// Where the weapon hand is and which way the weapon points, in the man's own frame
/// (x to his right, y up, z ahead; metres for a man of size 1).
public readonly record struct WeaponPose(Vector3 Hand, Vector3 Dir)
{
    public static WeaponPose Lerp(in WeaponPose a, in WeaponPose b, float t) =>
        new(Vector3.Lerp(a.Hand, b.Hand, t), Unit(Vector3.Lerp(a.Dir, b.Dir, t)));
    internal static Vector3 Unit(Vector3 v) => v.LengthSquared() > 1e-8f ? Vector3.Normalize(v) : Vector3.UnitZ;
}

/// One swing: raised, through the middle, struck.
public readonly record struct StrikePath(WeaponPose Raise, WeaponPose Mid, WeaponPose End)
{
    /// A smooth curve through all three, 0 raised to 1 struck.
    public WeaponPose At(float s)
    {
        s = Math.Clamp(s, 0, 1);
        float a = (1 - s) * (1 - s), b = 2 * (1 - s) * s, c = s * s;
        var hand = Mid.Hand * 2 - (Raise.Hand + End.Hand) * 0.5f;
        var dir = Mid.Dir * 2 - (Raise.Dir + End.Dir) * 0.5f;
        return new(Raise.Hand * a + hand * b + End.Hand * c, WeaponPose.Unit(Raise.Dir * a + dir * b + End.Dir * c));
    }
}

/// One way of holding a weapon: the ready pose, a path a swing direction and a guard a direction (both in AttackDir order).
public sealed record StrikeSet(WeaponPose Rest, StrikePath[] Swings, WeaponPose[] Guards);

/// The weapon paths (Data/strikes.json; docs/pre-demo/CONTACT_COMBAT.md). The sim owns them: the renderer follows.
public static class Strikes
{
    sealed class SetDto { public float[] Rest = []; public Dictionary<string, float[][]> Swings = new(); public Dictionary<string, float[]> Guards = new(); }
    sealed class FileDto { public Dictionary<string, SetDto> Sets = new(); }
    static readonly Dictionary<string, StrikeSet> sets = Load();

    public static StrikeSet One => sets["one"];

    /// The set for a grip: riders cut from the saddle, long arms and lances use the pole paths.
    public static StrikeSet For(Grip grip, bool mounted) => sets[grip is Grip.Pole or Grip.Lance or Grip.Staff ? "pole"
        : mounted ? "saddle" : grip == Grip.Two ? "two" : "one"];

    static Dictionary<string, StrikeSet> Load()
    {
        string path = new[] { AppContext.BaseDirectory, Directory.GetCurrentDirectory() }.Select(d => Path.Combine(d, "Data", "strikes.json")).FirstOrDefault(File.Exists)
            ?? throw new FileNotFoundException("strike data not found", "Data/strikes.json");
        var opts = new JsonSerializerOptions { IncludeFields = true, PropertyNameCaseInsensitive = true, ReadCommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };
        var file = JsonSerializer.Deserialize<FileDto>(File.ReadAllText(path), opts)!;
        WeaponPose Pose(float[] v) => v.Length == 6 ? new(new(v[0], v[1], v[2]), WeaponPose.Unit(new(v[3], v[4], v[5])))
            : throw new InvalidDataException("strikes.json: a pose is six numbers");
        var dirs = Enum.GetValues<AttackDir>();
        return file.Sets.ToDictionary(s => s.Key, s => new StrikeSet(Pose(s.Value.Rest),
            dirs.Select(d => s.Value.Swings[d.ToString()]).Select(k => new StrikePath(Pose(k[0]), Pose(k[1]), Pose(k[2]))).ToArray(),
            dirs.Select(d => Pose(s.Value.Guards[d.ToString()])).ToArray()));
    }
}

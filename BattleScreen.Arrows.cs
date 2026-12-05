using Microsoft.Xna.Framework;

namespace Ironfield;

/// Arrows you can see (docs/archive/COMPANY.md C14). Drawing only: `Battle.Arrows` and every hit stay as they are. Near the camera
/// each missile is a real sprite turned along its flight (the bowmen's own "arrow" part, a short thick bolt, the javelin),
/// with its fletching in the shooting side's cloth; far off it thins to a light streak so a volley of hundreds reads as one
/// flight. Arrows that come down stand in the ground at the angle they fell, for the whole battle (capped, the oldest
/// fading), so a beaten zone can be read from above; a miss kicks up dust, mud or water. Low quality keeps the old lines.
sealed partial class BattleScreen
{
    /// An arrow standing where it fell: the point in the ground, the way it came down, what it was and whose.
    readonly record struct Landed(Vector3 At, Vector3 Dir, Grip Kind, int Palette, float Time, Vessel? On = null, (int, int) Cell = default);

    /// Where a standing arrow is now: one stuck in a deck rides with the ship (kept in her own measure).
    static Landed Now(Landed l)
    {
        if (l.On is not { } v) return l;
        var p = v.World(new(l.At.X, l.At.Z));
        var d = Vessel.Rotate(new(l.Dir.X, l.Dir.Z), v.Yaw);
        return l with { At = new(p.X, v.DeckHeight(p) + l.At.Y, p.Y), Dir = new(d.X, l.Dir.Y, d.Y) };
    }

    readonly List<Landed> landed = new();
    readonly HashSet<Projectile> seenLanding = new();
    readonly Dictionary<(int, int), int> landedIn = new();
    /// Most standing arrows kept in one 0.95 m patch of ground.
    const int LandedPerCell = 2;
    const float LandedCell = 0.95f;
    /// Most arrows left standing in the ground, and the metres within which missiles are sprites rather than streaks.
    const int LandedCap = 1200;
    const float SpriteNear = 35;

    void ResetArrows() { landed.Clear(); seenLanding.Clear(); landedIn.Clear(); }

    /// Each frame the battle runs: note arrows that have just come down (they stand there for the battle) and kick up the
    /// ground where they fell.
    void TrackArrows()
    {
        if (battle.Arrows.Count == 0 && seenLanding.Count > 0) seenLanding.Clear();
        foreach (var a in battle.Arrows)
        {
            if (a.Stuck < 0 || a.Kind == Grip.Sling || !seenLanding.Add(a)) continue;
            var dir = a.Vel.LengthSquared() > 1e-4f ? Vector3.Normalize(a.Vel) : Vector3.Down;
            dir = Steep(dir); // it stands in the ground, leaning the way it came
            var cell = ((int)MathF.Floor(a.Pos.X / LandedCell), (int)MathF.Floor(a.Pos.Z / LandedCell));
            int n = landedIn.GetValueOrDefault(cell);
            if (n < LandedPerCell) // a thick fall reads as a thicket, not a mat
            {
                landedIn[cell] = n + 1;
                var mark = new Landed(a.Pos, dir, a.Kind, a.Shooter.Palette, battle.Time, Cell: cell);
                if (battle.AtSea)
                {
                    var at = new Vector2(a.Pos.X, a.Pos.Z);
                    if (battle.VesselAt(at) is not { } v) continue; // into the sea, and gone
                    var local = v.Local(at);
                    var flat = Vessel.Rotate(new(dir.X, dir.Z), -v.Yaw);
                    mark = mark with { At = new(local.X, a.Pos.Y - v.DeckHeight(at), local.Y), Dir = new(flat.X, dir.Y, flat.Y), On = v };
                }
                landed.Add(mark);
                if (landed.Count > LandedCap) { var old = landed[0]; landed.RemoveAt(0); var oc = old.Cell; landedIn[oc] = Math.Max(0, landedIn.GetValueOrDefault(oc) - 1); }
            }
            if (quality != Quality.Low) Puff(new Vector2(a.Pos.X, a.Pos.Z));
        }
        if (seenLanding.Count > 4000) seenLanding.RemoveWhere(p => p.Stuck < 0 || !battle.Arrows.Contains(p));
    }

    /// An arrow that comes down stands at least 55 degrees from the ground, leaning the way it flew.
    static Vector3 Steep(Vector3 dir)
    {
        const float MinDown = 0.82f; // sin 55
        if (-dir.Y >= MinDown) return dir;
        var flat = new Vector2(dir.X, dir.Z);
        flat = flat.LengthSquared() > 1e-6f ? Vector2.Normalize(flat) * MathF.Sqrt(1 - MinDown * MinDown) : Vector2.Zero;
        return new Vector3(flat.X, -MinDown, flat.Y);
    }

    /// A miss kicks up what it lands in: water, mud or dust.
    void Puff(Vector2 at)
    {
        var t = battle.Terrain;
        if (t.WaterDepth(at) > 0.05f) Spray(at, 0.05f, 3, new Color(200, 214, 220), 1.4f, 0.45f, 0.05f, true);
        else if (t.GroundAt(at) == GroundKind.Mud) Spray(at, 0.05f, 2, new Color(70, 54, 36), 1.1f, 0.5f, 0.05f, true);
        else Spray(at, 0.05f, 2, new Color(176, 160, 128), 0.7f, 0.6f, 0.09f, false, 0.4f);
    }

    /// The sprite part, length (m) and thickness scale of each kind of missile.
    static (string Part, float Len, float Thick) MissileLook(Grip kind) => kind switch
    {
        Grip.Thrown => ("javelin", 1.3f, 0.34f),
        Grip.Crossbow => ("arrow", 0.38f, 0.28f), // a short thick bolt
        _ => ("arrow", 0.65f, 0.25f),
    };

    /// Missiles near the camera as 3D meshes (3D pixel-art mode) or sprites (classic mode), in flight and standing.
    void DrawMissiles(bool do3D = false)
    {
        if (quality == Quality.Low) return;
        var eye2 = new Vector2(eye.X, eye.Z);
        float near2 = SpriteNear * SpriteNear;
        foreach (var a in battle.Arrows)
        {
            if (a.Kind == Grip.Sling || a.Stuck >= 0 || Vector2.DistanceSquared(new Vector2(a.Pos.X, a.Pos.Z), eye2) > near2) continue;
            var dir = a.Vel.LengthSquared() > 1e-4f ? Vector3.Normalize(a.Vel) : Vector3.Down;
            var (part, len, thick) = MissileLook(a.Kind);
            if (do3D && puppet3D != null) puppet3D.DrawMissile(a.Pos, a.Pos - dir * len, a.Kind, a.Shooter.Palette);
            else puppet.Missile(a.Pos, a.Pos - dir * len, part, thick, Style.Sides[Math.Clamp(a.Shooter.Palette, 0, Style.Sides.Length - 1)].Cloth);
        }
        foreach (var stuck in landed)
        {
            if (stuck.On is { Afloat: false }) continue;
            var l = Now(stuck);
            if (Vector2.DistanceSquared(new Vector2(l.At.X, l.At.Z), eye2) > near2) continue;
            var (part, len, thick) = MissileLook(l.Kind);
            float embed = 0.16f + Ease.Hash((int)(l.At.X * 197 + l.At.Z * 503)) * 0.22f;
            var head = l.At + l.Dir * embed; // the point sunk deep into the turf
            if (do3D && puppet3D != null) puppet3D.DrawMissile(head, head - l.Dir * len, l.Kind, l.Palette);
            else puppet.Missile(head, head - l.Dir * len, part, thick, Style.Sides[Math.Clamp(l.Palette, 0, Style.Sides.Length - 1)].Cloth);
        }
    }

    /// Missiles as lines: everything on Low; far ones as a light streak (in flight) or a short dark stub (standing) otherwise.
    void MissileLines()
    {
        var eye2 = new Vector2(eye.X, eye.Z);
        float near2 = quality == Quality.Low ? -1 : SpriteNear * SpriteNear;
        foreach (var a in battle.Arrows)
        {
            var dir = a.Vel.LengthSquared() > 0 ? Vector3.Normalize(a.Vel) : Vector3.Down;
            if (a.Kind == Grip.Sling)
            {
                if (a.Stuck < 0) Line(a.Pos, a.Pos - dir * 0.12f, StoneColor); // a stone: a dark speck, gone once it lands
                continue;
            }
            if (a.Stuck >= 0) continue; // standing arrows are drawn from `landed`
            float len = MissileLook(a.Kind).Len;
            bool sprite = Vector2.DistanceSquared(new Vector2(a.Pos.X, a.Pos.Z), eye2) <= near2;
            if (quality == Quality.Low) { Line(a.Pos, a.Pos - dir * len, ArrowColor); continue; }
            if (!sprite) { Line(a.Pos, a.Pos - dir * 0.14f, ArrowHead); Line(a.Pos - dir * 0.14f, a.Pos - dir * (len + 0.9f), ArrowStreak); } // far: a bright head and compact streak
            else Line(a.Pos - dir * len, a.Pos - dir * (len + 0.35f), ArrowStreak); // subtle tail flicker behind near sprite arrows
        }
        foreach (var stuck in landed)
        {
            if (stuck.On is { Afloat: false }) continue;
            var l = Now(stuck);
            if (Vector2.DistanceSquared(new Vector2(l.At.X, l.At.Z), eye2) <= near2) continue;
            float len = MissileLook(l.Kind).Len * 0.6f;
            Line(l.At, l.At - l.Dir * len, ArrowColor);
        }
    }

    /// Tapered alpha-blended volley ribbons & glowing fire-arrow trails (at dusk, night, or during sieges).
    void DrawArrowRibbons()
    {
        if (quality == Quality.Low || battle.Arrows.Count == 0) return;
        bool flaming = battle.Options.Siege || battle.Weather.Hour < 6.5f || battle.Weather.Hour > 18.2f;
        var eye2 = new Vector2(eye.X, eye.Z);
        float maxD2 = 110f * 110f;
        int drawn = 0;
        foreach (var a in battle.Arrows)
        {
            if (a.Stuck >= 0 || a.Kind == Grip.Sling) continue;
            if (IsFirstPerson && Vector3.Distance(a.Pos, eye) < (a.Shooter.IsPlayer ? 6 : 3)) continue; // end on at the eye it is a fog
            if (Vector2.DistanceSquared(new Vector2(a.Pos.X, a.Pos.Z), eye2) > maxD2) continue;
            var dir = a.Vel.LengthSquared() > 1e-4f ? Vector3.Normalize(a.Vel) : Vector3.Down;
            if (flaming)
            {
                var core = new Color(255, 240, 170) * 0.92f;
                var tail = new Color(255, 118, 28) * 0.52f;
                BeamQuad(a.Pos, a.Pos - dir * 0.45f, 0.085f, 0.055f, core, tail);
                BeamQuad(a.Pos - dir * 0.45f, a.Pos - dir * 1.9f, 0.055f, 0.01f, tail, Color.Transparent);
                if (motes.Count < 1400 && fx.NextSingle() < 0.08f)
                    motes.Add(new Mote { Pos = a.Pos - dir * 0.2f, Vel = new Vector3((fx.NextSingle() - 0.5f) * 0.6f, 0.4f, (fx.NextSingle() - 0.5f) * 0.6f), Life = 0.45f, Max = 0.45f, Size = 0.055f, Col = new Color(255, 165, 52) });
            }
            else
            {
                var streak = new Color(236, 234, 222) * 0.36f;
                BeamQuad(a.Pos - dir * 0.35f, a.Pos - dir * 2.1f, 0.045f, 0.008f, streak, Color.Transparent);
            }
            if (++drawn >= 160) break;
        }
    }
}

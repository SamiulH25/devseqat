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
    readonly record struct Landed(Vector3 At, Vector3 Dir, Grip Kind, int Palette, float Time, string Weapon);

    readonly List<Landed> landed = new();
    readonly HashSet<Projectile> seenLanding = new();
    readonly Dictionary<(int, int), int> landedIn = new();
    /// Most standing arrows kept in one 0.95 m patch of ground.
    const int LandedPerCell = 2;
    const float LandedCell = 0.95f;
    /// Most arrows left standing in the ground, and the metres within which missiles are sprites rather than streaks.
    const int LandedCap = 1200;
    const float SpriteNear = 90;

    void ResetArrows() { landed.Clear(); seenLanding.Clear(); landedIn.Clear(); burst.Clear(); }

    /// Each frame the battle runs: note arrows that have just come down (they stand there for the battle) and kick up the
    /// ground where they fell.
    void TrackArrows()
    {
        if (battle.Arrows.Count == 0 && seenLanding.Count > 0) seenLanding.Clear();
        foreach (var a in battle.Arrows)
        {
            if (a.Powder) // a ball leaves nothing standing; it kicks up where it lands
            {
                if (a.Stuck >= 0 && quality != Quality.Low && seenLanding.Add(a)) Puff(new Vector2(a.Pos.X, a.Pos.Z));
                continue;
            }
            if (a.Stuck < 0 || a.Kind == Grip.Sling || !seenLanding.Add(a)) continue;
            if (Battle.Throws(a.Shooter, "burns") || Battle.Throws(a.Shooter, "snares")) continue; // a pot breaks, a net lies flat
            var dir = a.Vel.LengthSquared() > 1e-4f ? Vector3.Normalize(a.Vel) : Vector3.Down;
            dir = Steep(dir); // it stands in the ground, leaning the way it came
            var cell = ((int)MathF.Floor(a.Pos.X / LandedCell), (int)MathF.Floor(a.Pos.Z / LandedCell));
            int n = landedIn.GetValueOrDefault(cell);
            if (n < LandedPerCell) // a thick fall reads as a thicket, not a mat
            {
                landedIn[cell] = n + 1;
                landed.Add(new Landed(a.Pos, dir, a.Kind, a.Shooter.Palette, battle.Time, a.Shooter.Type.Look.Weapon));
                if (landed.Count > LandedCap) { var old = landed[0]; landed.RemoveAt(0); var oc = ((int)MathF.Floor(old.At.X / LandedCell), (int)MathF.Floor(old.At.Z / LandedCell)); landedIn[oc] = Math.Max(0, landedIn.GetValueOrDefault(oc) - 1); }
            }
            if (quality != Quality.Low) Puff(new Vector2(a.Pos.X, a.Pos.Z));
        }
        if (seenLanding.Count > 4000) seenLanding.RemoveWhere(p => !battle.Arrows.Contains(p));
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
        Grip.Crossbow => ("arrow", 0.6f, 0.34f), // a short thick bolt
        _ => ("arrow", 0.95f, 0.3f),
    };

    /// Missiles near the camera as 3D meshes (3D pixel-art mode) or sprites (classic mode), in flight and standing.
    void DrawMissiles(bool do3D = false)
    {
        if (quality == Quality.Low) return;
        var eye2 = new Vector2(eye.X, eye.Z);
        float near2 = SpriteNear * SpriteNear;
        foreach (var a in battle.Arrows)
        {
            if (a.Powder || a.Kind == Grip.Sling || a.Stuck >= 0 || Vector2.DistanceSquared(new Vector2(a.Pos.X, a.Pos.Z), eye2) > near2) continue;
            if (IsFirstPerson && a.Shooter.IsPlayer && Vector3.Distance(a.Pos, eye) < 4) continue; // your own shaft leaving the bow: a blur past the eye, not a beam
            var dir = a.Vel.LengthSquared() > 1e-4f ? Vector3.Normalize(a.Vel) : Vector3.Down;
            var (part, len, thick) = MissileLook(a.Kind);
            if (do3D && puppet3D != null) puppet3D.DrawMissile(a.Pos, a.Pos - dir * len, a.Kind, a.Shooter.Palette, a.Shooter.Type.Look.Weapon, battle.Time * 9);
            else puppet.Missile(a.Pos, a.Pos - dir * len, part, thick, Style.Sides[Math.Clamp(a.Shooter.Palette, 0, Style.Sides.Length - 1)].Cloth);
        }
        foreach (var l in landed)
        {
            if (Vector2.DistanceSquared(new Vector2(l.At.X, l.At.Z), eye2) > near2) continue;
            var (part, len, thick) = MissileLook(l.Kind);
            float embed = 0.16f + Ease.Hash((int)(l.At.X * 197 + l.At.Z * 503)) * 0.22f;
            var head = l.At + l.Dir * embed; // the point sunk deep into the turf
            if (do3D && puppet3D != null) puppet3D.DrawMissile(head, head - l.Dir * len, l.Kind, l.Palette, l.Weapon);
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
            if (a.Powder)
            {
                if (a.Stuck < 0) { Line(a.Pos, a.Pos - dir * 0.5f, TracerHead); Line(a.Pos - dir * 0.5f, a.Pos - dir * 2.6f, TracerTail); } // a hot streak
                continue;
            }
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
                    }
        foreach (var l in landed)
        {
            if (Vector2.DistanceSquared(new Vector2(l.At.X, l.At.Z), eye2) <= near2) continue;
            float len = MissileLook(l.Kind).Len * 0.6f;
            Line(l.At, l.At - l.Dir * len, ArrowColor);
        }
    }

    /// Tapered alpha-blended volley ribbons & glowing fire-arrow trails (at dusk, night, or during sieges).
    void DrawArrowRibbons()
    {
        BlazeFlames(); HouseFlames();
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
                var streak = new Color(236, 234, 222) * 0.16f;
                BeamQuad(a.Pos - dir * 1.0f, a.Pos - dir * 1.9f, 0.022f, 0.004f, streak, Color.Transparent);
            }
            if (++drawn >= 160) break;
        }
    }

    readonly HashSet<Battle.Blaze> burst = new();

    /// A fire pot: the shatter and fireball the moment it breaks, then flames, embers and smoke while the ground burns.
    void BlazeFx(float dt)
    {
        foreach (var f in battle.Blazes)
        {
            float near = Vector2.Distance(f.Pos, new Vector2(eye.X, eye.Z));
            if (burst.Add(f)) Explode(f.Pos, near);
            float left = Math.Clamp((f.Until - battle.Time) / 2f, 0, 1); // it dies down over the last two seconds
            if (near < 70) Shimmer(0.35f * left);
            if (fx.NextSingle() < dt * 14 * left) Spray(f.Pos + Jitter(1.6f), 0.7f, 1, new Color(255, 214, 110), 2.4f, 1.1f, 0.07f, true, 0, -1.6f); // embers
            if (fx.NextSingle() < dt * 7) Spray(f.Pos + Jitter(1.1f), 1.7f, 1, new Color(50, 44, 40), 0.5f, 2.8f, 0.55f, false, 0.7f, -1.7f); // smoke
        }
        if (burst.Count > 200) burst.RemoveWhere(f => !battle.Blazes.Contains(f));
    }

    void Explode(Vector2 at, float near)
    {
        Spray(at, 0.4f, 30, new Color(255, 236, 170), 4.5f, 0.3f, 0.09f, true, 0.3f);           // sparks off the break
        Spray(at, 0.5f, 40, new Color(255, 136, 30), 6f, 0.55f, 0.11f, true, 0.1f, 4f);          // burning oil thrown out
        Spray(at, 0.4f, 18, new Color(120, 66, 38), 6.5f, 0.9f, 0.06f, true, 0, 9f);             // shards of the pot
        Spray(at, 1.2f, 7, new Color(44, 38, 34), 1.4f, 2.2f, 0.4f, false, 0.9f, -1.3f);         // the black puff after
        AddScar(at, 3.2f + fx.NextSingle(), ScarKind.Scorch);
        AddRipple(at, 0.3f, Battle.BlazeRadius * 1.7f, 0.4f, new Color(255, 180, 70), 0.5f);
        AddAwe(at, Battle.BlazeRadius * 2.2f, 0.8f);
        if (near < 60) { Flash(0.12f); Kick(0.14f); }
    }

    /// The burning ground itself: tongues of flame in three skins (red, orange, a yellow core), each flickering on its own
    /// beat; in the first moments they stand twice as high and wide, the burst of the pot.
    void BlazeFlames()
    {
        var side = new Vector3(view.M11, view.M21, view.M31);
        foreach (var f in battle.Blazes)
        {
            float age = battle.Time - (f.Until - Battle.BlazeTime), left = Math.Clamp((f.Until - battle.Time) / 1.8f, 0, 1);
            float burstK = Math.Clamp(1 - age / 0.4f, 0, 1);
            int seed = (int)(f.Pos.X * 131 + f.Pos.Y * 977);
            for (int i = 0; i < 13; i++)
            {
                float h1 = Ease.Hash(seed + i * 7), h2 = Ease.Hash(seed + i * 7 + 3), a = i * 2.4f;
                float r = MathF.Sqrt((i + 0.5f) / 13f) * Battle.BlazeRadius * 0.82f * (1 - burstK * 0.4f);
                var at = f.Pos + new Vector2(MathF.Cos(a), MathF.Sin(a)) * r;
                var foot = new Vector3(at.X, battle.Terrain.Height(at) + 0.02f, at.Y);
                float tall = (0.75f + h1 * 0.8f) * (1.25f - r / Battle.BlazeRadius * 0.55f) * left * (1 + burstK * 1.5f);
                FlameTongues(foot, side, tall, (0.34f + h2 * 0.2f) * (0.4f + 0.6f * left) * (1 + burstK), h1, h2);
            }
        }
    }

    /// One flame: three skins, leaning and leaping on its own beat.
    void FlameTongues(Vector3 foot, Vector3 side, float tall, float wide, float h1, float h2)
    {
        float beat = realTime * (7 + h1 * 5) + h2 * MathF.Tau;
        tall *= 0.78f + 0.22f * MathF.Sin(beat);
        var sway = side * (MathF.Sin(beat * 0.6f) * 0.16f);
        void Tongue(float h, float w, Color low, Color tip)
        {
            var mid = foot + Vector3.Up * (tall * h * 0.45f) + sway * 0.4f;
            BeamQuad(foot, mid, wide * w * 0.55f, wide * w, low, low);
            BeamQuad(mid, foot + Vector3.Up * (tall * h) + sway, wide * w, 0.01f, low, tip);
        }
        Tongue(1f, 1f, new Color(214, 58, 12) * 0.8f, new Color(150, 30, 8) * 0.35f);
        Tongue(0.72f, 0.62f, new Color(255, 134, 24) * 0.92f, new Color(255, 100, 14) * 0.55f);
        Tongue(0.42f, 0.34f, new Color(255, 228, 130), new Color(255, 190, 60) * 0.8f);
    }
}

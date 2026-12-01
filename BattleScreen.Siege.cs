using Microsoft.Xna.Framework;

namespace Ironfield;

/// The look of an assault (docs/pre-demo/SIEGES.md "As rebuilt"): ladders borne, raised, shaken and thrown down; walls, towers and gates
/// coming apart in flying stone and dust; oil, burning shot, houses on fire and their smoke. Drawing only: the sim's moments
/// come as flashes (`SiegeFlash`), the rest is read off the fortress each frame.
sealed partial class BattleScreen
{
    struct Chunk { public Vector3 Pos, Vel, Axis; public float Len, Half, Spin, Rest; public Color Col; }
    struct Burn { public Vector2 At; public float Y, Born, Life, Size; public bool House; }

    readonly List<Chunk> chunks = new();
    readonly List<Burn> burns = new();
    readonly Dictionary<EngineShot, Vector3> shotSeen = new();
    float burnAcc;
    const int MaxChunks = 260, MaxBurns = 14;
    static readonly Color Smoke = new(64, 60, 58), PaleDust = new(196, 182, 158), FireCol = new(255, 150, 50);

    void ResetSiegeFx() { chunks.Clear(); burns.Clear(); shotSeen.Clear(); burnAcc = 0; }

    /// Great soft clouds of dust rolling out from a fall.
    void DustCloud(Vector2 at, float spread, float high, int n, Color col)
    {
        for (int i = 0; i < n; i++)
            Spray(at + new Vector2((fx.NextSingle() - 0.5f) * spread, (fx.NextSingle() - 0.5f) * 3), 0.4f + fx.NextSingle() * high, 1,
                Kit.Mul(col, 0.8f + 0.25f * fx.NextSingle()), 1.6f, 4.5f, 0.9f + 0.6f * fx.NextSingle(), false, 0.75f, -0.15f);
    }

    /// Stones (or timbers) flung out of a wall: `at` along `dir`, thrown mostly `outward`.
    void Fling(Vector2 at, float y0, float y1, Vector2 outward, float spread, int n, Color col, bool timber = false)
    {
        float g = battle.Terrain.BaseHeight(at);
        for (int i = 0; i < n && chunks.Count < MaxChunks; i++)
        {
            var side = new Vector2(-outward.Y, outward.X);
            var p = at + side * ((fx.NextSingle() - 0.5f) * spread);
            var v = outward * ((fx.NextSingle() * 1.3f - 0.35f) * 6.5f) + side * ((fx.NextSingle() - 0.5f) * 4);
            chunks.Add(new Chunk
            {
                Pos = new Vector3(p.X, g + MathHelper.Lerp(y0, y1, fx.NextSingle()), p.Y), Vel = new Vector3(v.X, 1 + fx.NextSingle() * 5, v.Y),
                Axis = Vector3.Normalize(new Vector3(fx.NextSingle() - 0.5f, fx.NextSingle() - 0.5f, fx.NextSingle() - 0.5f) + new Vector3(0.01f)),
                Len = timber ? 0.8f + fx.NextSingle() * 1.2f : 0.25f + fx.NextSingle() * 0.55f, Half = timber ? 0.1f : 0.16f + fx.NextSingle() * 0.28f,
                Spin = 2 + fx.NextSingle() * 7, Col = Kit.Mul(col, 0.8f + 0.4f * fx.NextSingle()),
            });
        }
    }

    Color FortColour => (battle.Terrain.Params.Style is string s ? Architecture.Of(s) : Architecture.Of("azure_heart")) is var st && st.Defence == Defence.Brick ? new Color(176, 112, 84) : Kit.Mul(st.Stone, 1.05f);

    /// The sim's siege moments; true if `what` was one.
    bool SiegeFlash(string what, Vector2 at, Vector2 dir, float radius, int team, string tag)
    {
        if (battle.Wall is not Fortress w) return false;
        float near = Vector2.Distance(at, new Vector2(eye.X, eye.Z)), shake = Math.Clamp(1 - near / 160f, 0.15f, 1);
        switch (what)
        {
            case "wallfall":
            {
                bool wood = tag == "wood";
                var col = wood ? OakMid : FortColour;
                float h = wood ? Fortress.PalisadeHeight : Fortress.WallHeight;
                for (int k = -2; k <= 2; k++) Fling(at + new Vector2(-dir.Y, dir.X) * (k * radius * 0.2f), 1, h, dir, radius * 0.25f, wood ? 12 : 26, col, wood);
                DustCloud(at, radius, h, 60, wood ? new Color(150, 128, 98) : PaleDust);
                DustCloud(at + dir * 4, radius * 1.2f, 1.5f, 26, PaleDust);
                AddScar(at + dir * 3, 4, ScarKind.Crack);
                AddAwe(at, 26, 2.2f);
                Kick(0.75f * shake);
                SiegeBeat(at, "THE WALL IS DOWN", "POUR THROUGH THE BREACH", true);
                return true;
            }
            case "towerfall":
                Fling(at, 4, Battle.TowerTop(w) + 2, dir, 4.5f, 80, FortColour);
                DustCloud(at, 6, 9, 50, PaleDust);
                AddAwe(at, 22, 1.8f);
                Kick(0.6f * shake);
                SiegeBeat(at, "A TOWER FALLS", "ITS BOWS ARE SILENT", true);
                return true;
            case "gatefall":
                Fling(at, 0.4f, 4.4f, -dir, radius * 2, 46, OakMid, timber: true);
                DustCloud(at, radius * 2, 4, 26, new Color(150, 128, 98));
                for (int i = 0; i < 30; i++) Spray(at, 1 + fx.NextSingle() * 3, 1, OakLight, 5, 0.8f, 0.07f, true);
                AddAwe(at, 20, 1.6f);
                Kick(0.6f * shake);
                SiegeBeat(at, "THE GATE IS DOWN", "THE WAY IS OPEN", true);
                return true;
            case "gateopen": AddRipple(at, 1, 9, 1.1f, Gold); SiegeBeat(at, "THE GATEHOUSE IS OURS", "THE GATE IS THROWN OPEN", true); return true;
            case "ladderup": DustCloud(at + dir * 2, 2, 0.5f, 4, PaleDust); Kick(0.1f * shake); SiegeBeat(at, "LADDER UP", "", false); return true;
            case "ladderfall":
                Spray(at, 0.3f, 14, PaleDust, 2.4f, 1.2f, 0.3f, false, 0.6f);
                Kick(0.25f * shake);
                SiegeBeat(at, "A LADDER IS THROWN DOWN", "", false, bad: true);
                return true;
            case "towertaken":
                AddRipple(at, 1, 7, 1.1f, team == 0 ? Gold : Style.Foe);
                SiegeBeat(at, team == 0 ? "A TOWER IS TAKEN" : "THEY RETAKE A TOWER", "", false, bad: team != 0);
                return true;
            case "heart":
                for (int i = 0; i < 3; i++) ripples.Add(new Ripple { At = at, R0 = 1, R1 = radius * 2, Born = battle.Time + i * 0.18f, Life = 1.2f, Col = team == 0 ? Gold : Style.Foe, Y = 0.15f });
                AddAwe(at, 24, 1.6f);
                PlayCue(Cue.Shout, at, 200);
                SiegeBeat(at, team == 0 ? "THE HEART IS OURS" : "THEY TAKE BACK THE HEART", team == 0 ? "HOLD IT FOR A MINUTE" : "", true, bad: team != 0);
                return true;
            case "oil":
            {
                // Poured from the gallery: a burning sheet falling, then fire across the ground before the gate.
                float h = Fortress.WallHeight;
                var side = new Vector2(-dir.Y, dir.X);
                for (int i = 0; i < 46; i++)
                {
                    var p = at + side * ((fx.NextSingle() - 0.5f) * 4.5f);
                    motes.Add(new Mote { Pos = new Vector3(p.X, battle.Terrain.BaseHeight(p) + h - fx.NextSingle() * 1.5f, p.Y), Vel = new Vector3(dir.X * 1.2f, -2 - fx.NextSingle() * 5, dir.Y * 1.2f),
                        Life = 1.0f, Max = 1.0f, Size = 0.14f + fx.NextSingle() * 0.12f, Col = fx.Next(3) == 0 ? new Color(255, 226, 120) : FireCol, Heavy = true });
                }
                for (int i = 0; i < 6; i++) AddBurn(at + side * ((i - 2.5f) * 0.9f) + dir * fx.NextSingle(), 0.1f, 3.5f, 0.5f);
                AddScar(at, 3.2f, ScarKind.Scorch);
                AddAwe(at, 9, 0.9f);
                Kick(0.2f * shake);
                return true;
            }
            case "stone":
            {
                // On the stones: chips and dust where it struck. Among the roofs: fire, if it was burning shot.
                if (w.NearestSegment(at, 4.5f) is { } seg && !seg.IsGate)
                {
                    Fling(seg.Mid + seg.Along * Math.Clamp(Vector2.Dot(at - seg.Mid, seg.Along), -seg.Length / 2, seg.Length / 2), 3, seg.Height, seg.Out, 2, 14, seg.IsPalisade ? OakMid : FortColour, seg.IsPalisade);
                    DustCloud(at, 3, seg.Height, 12, PaleDust);
                    Kick(0.3f * shake);
                }
                foreach (var b in w.Buildings)
                    if (b.Contains(at, 2.5f)) { AddBurn(b.Pos, 3.2f, 400, 1.6f, house: true); Fling(b.Pos, 2.5f, 4.5f, dir.LengthSquared() > 0 ? dir : Vector2.UnitY, b.W, 14, new Color(130, 70, 52)); break; }
                return false; // and the field's own crater with it
            }
        }
        return false;
    }

    void AddBurn(Vector2 at, float y, float life, float size, bool house = false)
    {
        if (house && burns.Any(b => b.House && Vector2.DistanceSquared(b.At, at) < 4)) return;
        if (burns.Count(b => b.House == house) >= MaxBurns) return;
        burns.Add(new Burn { At = at, Y = y, Born = battle.Time, Life = life, Size = size, House = house });
    }

    /// A great moment: its words across the field, and for the greatest the beat that slows it.
    void SiegeBeat(Vector2 at, string head, string line, bool great, bool bad = false)
    {
        hud.Proclaim(head, line, great, bad);
        if (great && !bad) Beat(BeatKind.Charge, at, head, 1.8f);
    }

    /// Each frame: stones in the air, fires and their smoke, burning shot; a place stormed catches as the fight goes through it.
    void SiegeFx(float dt)
    {
        if (battle.Wall is not Fortress w) return;
        for (int i = chunks.Count - 1; i >= 0; i--)
        {
            var c = chunks[i];
            if (c.Rest > 0) { c.Rest -= dt; if (c.Rest <= 0) { chunks.RemoveAt(i); continue; } chunks[i] = c; continue; }
            c.Vel.Y -= 11 * dt;
            c.Pos += c.Vel * dt;
            c.Axis = Vector3.Normalize(Vector3.Transform(c.Axis, Matrix.CreateFromAxisAngle(Vector3.Normalize(new Vector3(c.Vel.Z, 0.2f, -c.Vel.X)), c.Spin * dt)));
            float g = battle.Terrain.Height(new Vector2(c.Pos.X, c.Pos.Z)) + c.Half;
            if (c.Pos.Y < g && c.Vel.Y < 0)
            {
                c.Pos.Y = g;
                if (c.Vel.Y < -5) { c.Vel = new Vector3(c.Vel.X * 0.45f, -c.Vel.Y * 0.25f, c.Vel.Z * 0.45f); if (fx.Next(3) == 0) Spray(new Vector2(c.Pos.X, c.Pos.Z), 0.1f, 2, PaleDust, 1, 0.8f, 0.2f, false, 0.5f); }
                else { c.Vel = Vector3.Zero; c.Rest = 25 + fx.NextSingle() * 10; }
            }
            chunks[i] = c;
        }
        burnAcc += dt;
        if (burnAcc >= 0.06f && motes.Count < 1300 && quality != Quality.Low)
        {
            float step = burnAcc;
            burnAcc = 0;
            for (int i = burns.Count - 1; i >= 0; i--)
            {
                var b = burns[i];
                float age = battle.Time - b.Born;
                if (age > b.Life) { burns.RemoveAt(i); continue; }
                float k = b.House ? MathF.Min(1, 0.25f + age / 12) : MathF.Min(1, (b.Life - age) / 1.2f);
                var p = b.At + new Vector2(fx.NextSingle() - 0.5f, fx.NextSingle() - 0.5f) * b.Size * 2.4f;
                if (fx.NextSingle() < step * 16 * k) Spray(p, b.Y, 1, fx.Next(3) == 0 ? new Color(255, 216, 110) : FireCol, 0.5f, 0.7f, 0.28f * b.Size, false, -0.1f, -3.4f);
                if (fx.NextSingle() < step * (b.House ? 4.5f : 1.6f) * k) Spray(p, b.Y + 1.2f, 1, Kit.Mul(Smoke, 0.7f + 0.5f * fx.NextSingle()), 0.3f, b.House ? 8 : 2.5f, 0.6f * b.Size, false, 0.5f, -1.3f);
                if (fx.NextSingle() < step * 3 * k) Spray(p, b.Y + 0.8f, 1, new Color(255, 180, 80), 1.2f, 2.2f, 0.05f, false, 0, -1.8f);
            }
        }
        // Shot in flight: a mangonel's burns, a trebuchet's trails grit.
        foreach (var s in battle.EngineShots)
        {
            if (s.From.Def.Shot != "stone" || motes.Count > 1300) continue;
            var p = new Vector2(s.Pos.X, s.Pos.Z);
            float y = s.Pos.Y - battle.Terrain.Height(p);
            if (s.From.Def.Id == "mangonel")
            {
                Spray(p, y, 2, fx.Next(2) == 0 ? new Color(255, 206, 96) : FireCol, 0.5f, 0.5f, 0.3f, false, -0.1f);
                if (fx.Next(2) == 0) Spray(p, y, 1, Smoke, 0.25f, 2.0f, 0.3f, false, 0.5f, -0.5f);
            }
            else if (fx.Next(3) == 0) Spray(p, y, 1, PaleDust, 0.3f, 0.8f, 0.16f, false, 0.2f);
        }
        // Fighting in the streets sets roofs alight, one after another.
        if (fx.NextSingle() < dt * 0.12f && w.Buildings.Count > 0)
        {
            var b = w.Buildings[fx.Next(w.Buildings.Count)];
            if (b.Use == LotUse.House && !b.Barricade && battle.Units.Any(u => u.Team == 0 && u.Active && u.Lift < 1 && w.Inside(u.Pos) && Vector2.DistanceSquared(u.Pos, b.Pos) < 400))
                AddBurn(b.Pos, 3.2f, 400, 1.6f, house: true);
        }
    }

    /// Fires light what is round them.
    void SiegeLights()
    {
        foreach (var b in burns)
        {
            float flick = 0.85f + 0.15f * MathF.Sin(realTime * 11 + b.At.X) * MathF.Sin(realTime * 6.3f + b.At.Y);
            AddGlow(b.At, b.Y + 0.6f, FireCol, (b.House ? 0.45f : 0.3f) * flick, b.House ? 11 : 5);
        }
        foreach (var s in battle.EngineShots)
            if (s.From.Def.Id == "mangonel") AddGlow(new Vector2(s.Pos.X, s.Pos.Z), s.Pos.Y - battle.Terrain.Height(new Vector2(s.Pos.X, s.Pos.Z)), FireCol, 1.1f, 9);
    }

    static readonly Color LadderWood = new(176, 134, 84);

    void DrawSiege3D()
    {
        if (battle.Wall is not Fortress w) return;
        foreach (var l in w.Ladders) Ladder3D(w, l);
        foreach (var c in chunks)
        {
            var a = c.Axis * c.Len * 0.5f;
            Beam3D(c.Pos - a, c.Pos + a, c.Half * (c.Rest > 0 ? MathF.Min(1, c.Rest / 4) : 1), c.Col);
        }
    }

    /// A ladder where it is now: over its bearers' heads, rising against the stones, standing, shaking, falling, or lying.
    void Ladder3D(Fortress w, WallLadder l)
    {
        var seg = w.Segments[l.SegmentId];
        float len = seg.Height + 1.3f;
        Vector3 foot, up;
        if (!l.Planted)
        {
            var c = l.Carrier;
            var dir2 = c is { Alive: > 0 } ? c.Front : Vector2.UnitY;
            var at = c is { Alive: > 0 } ? c.Center : l.Foot;
            float y = c is { Alive: > 0 } ? 1.95f + 0.04f * MathF.Sin(realTime * 7 + l.Id) : 0.1f;
            foot = G(at - dir2 * len * 0.5f, y);
            up = G(at + dir2 * len * 0.5f, y) - foot;
            up.Normalize();
        }
        else
        {
            foot = new Vector3(l.Foot.X, battle.Terrain.BaseHeight(l.Foot), l.Foot.Y);
            // Its angle from lying outward on the ground (0) to leaning on the wall (1).
            float lean = MathF.Atan2(seg.Height + 0.6f, 2.4f), k = Ease.InOut(Math.Clamp(l.RaiseProgress, 0, 1));
            if (l.Down > 0) { float t = MathF.Min(1, (battle.Time - l.FellAt) / 1.1f); k = 1 - t * t; }
            else if (l.Up && l.Push > 0.15f) k = 1 - 0.05f * l.Push * (1 + 0.5f * MathF.Sin(realTime * 9));
            float ang = MathHelper.Lerp(0.03f, MathF.PI - lean, k);
            up = new Vector3(l.Out.X * MathF.Cos(ang), MathF.Sin(ang), l.Out.Y * MathF.Cos(ang));
        }
        var top = foot + up * len;
        var flat = new Vector3(up.X, 0, up.Z);
        var side = Vector3.Cross(Vector3.Up, flat.LengthSquared() > 1e-4f ? Vector3.Normalize(flat) : new Vector3(l.Out.X, 0, l.Out.Y)) * 0.55f;
        Beam3D(foot - side, top - side, 0.085f, LadderWood);
        Beam3D(foot + side, top + side, 0.085f, LadderWood);
        for (float s = 0.45f; s < len - 0.1f; s += 0.5f) Beam3D(foot + up * s - side, foot + up * s + side, 0.05f, Kit.Mul(LadderWood, 0.8f));
        if (l.Planted && l.RaiseProgress > 0.6f || l.Up) // iron hooks at its head
            foreach (float s in new[] { -1f, 1f }) Beam3D(top + side * s, top + side * s - new Vector3(l.Out.X, 0.25f, l.Out.Y) * 0.5f, 0.06f, IronDark);
    }
}

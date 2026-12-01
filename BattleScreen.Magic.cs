using Microsoft.Xna.Framework;

namespace Ironfield;

/// BattleScreen: the look of magic and aura (docs/archive/MAGIC_AURA.md 6). Drawn only: it reads `Battle.Flashes` (moments the sim
/// marks) and the live state (fields, timed effects, the blade, presence), and turns them into motes, ripples, pillars and
/// bolts. Lines are opaque, so a ripple fades by darkening.
partial class BattleScreen
{
    /// A ring that grows (or shrinks) from r0 to r1 over its life.
    struct Ripple { public Vector2 At; public float R0, R1, Born, Life, Y; public Color Col; }
    /// A beam drawn for a moment: a pillar of light (straight up) or a bolt (jagged, from the sky).
    struct Beam { public Vector2 At; public float Born, Life, Radius; public Color Col; public bool Bolt; public int Seed; }

    readonly List<Ripple> ripples = new();
    readonly List<Beam> beams = new();
    /// The aura blade's tip over the last moments, for its trail.
    readonly List<(Vector3 Tip, Vector3 Base, float At)> bladeTrail = new();
    float presencePulse;

    /// Your aura's colour: your order's if you fight with one of its forms, else the plain aura blue.
    Color AuraColour
    {
        get
        {
            var o = AuraOrder;
            return o != "" ? OrderColour(o) : Style.Aura;
        }
    }

    static Color OrderColour(string order) => order switch
    {
        "lily" => new Color(232, 236, 250), "rose" => new Color(240, 80, 90), "wolf" => new Color(170, 215, 255),
        "falcon" => new Color(255, 176, 64), "sky" => new Color(150, 232, 255), "lantern" => new Color(255, 214, 120),
        "ashen" => new Color(255, 150, 70), "hollow" => new Color(130, 50, 170), "own" => new Color(245, 210, 110),
        _ => Style.Aura,
    };

    /// The colour of a moment: a tradition's for spells, an order's (or yours) for forms; the foe's own forms run cold.
    Color FlashColour(string what, string tag, int team)
    {
        if (what.StartsWith("form:") || what.StartsWith("land:") || what is "blade" or "soak")
        {
            var c = tag != "" ? OrderColour(tag) : team == 0 ? AuraColour : Style.Aura;
            return team == 0 ? c : Color.Lerp(c, Style.Foe, 0.5f);
        }
        return SpellColor(tag);
    }

    /// What fading light turns into: the sky's own colour, so a dying beam does not leave dark poles in daylight.
    static Color Fade => Color.Lerp(Sky.Horizon, Color.Black, 0.15f);

    /// A new battle: nothing of the last one's magic stays on screen.
    void ResetMagicFx() { ripples.Clear(); beams.Clear(); bladeTrail.Clear(); motes.Clear(); presencePulse = 0; breakAt = -10; ResetWorkings(); ResetLadder(); ResetCombatFx(); ResetSiegeFx(); }

    void AddRipple(Vector2 at, float r0, float r1, float life, Color col, float y = 0.12f) =>
        ripples.Add(new Ripple { At = at, R0 = r0, R1 = r1, Born = battle.Time, Life = life, Col = col, Y = y });

    /// Rising motes over a disc (blessings, healing, black fire): light, slow, drifting up.
    void Rise(Vector2 at, float radius, int n, Color col, float size = 0.09f, float life = 1.4f)
    {
        for (int i = 0; i < n; i++)
        {
            float a = fx.NextSingle() * MathF.Tau, r = MathF.Sqrt(fx.NextSingle()) * radius;
            Spray(at + new Vector2(MathF.Cos(a), MathF.Sin(a)) * r, 0.3f + fx.NextSingle() * 1.2f, 1, col, 0.3f, life, size, false, 0, -1.4f);
        }
    }

    /// Each frame: take the sim's moments, then the steady effects (fields, buffs, the blade, presence).
    void MagicFx(float dt)
    {
        foreach (var f in battle.Flashes) FlashFx(f.What, f.At, f.Dir, f.Radius, f.Team, f.Tag);
        battle.Flashes.Clear();
        GatherFx(dt);
        WorkingsFx(dt);
        SiegeFx(dt); // BattleScreen.Siege.cs
        LadderFx(dt);
        if (motes.Count > 1200) return; // a crowded sky: the steady effects wait
        FieldFx(dt);
        BuffFx(dt);
        AuraFx(dt);
    }

    void FlashFx(string what, Vector2 at, Vector2 dir, float radius, int team, string tag)
    {
        if (SiegeFlash(what, at, dir, radius, team, tag)) return;
        var col = FlashColour(what, tag, team);
        float near = Vector2.Distance(at, new Vector2(eye.X, eye.Z));
        switch (what)
        {
            case "web": // a spider's web lands (BattleMonsters.cs): strands burst out over the men it pins
                Spray(at, 0.9f, 18, new Color(236, 236, 242), 2.6f, 0.6f, 0.05f, false);
                AddRipple(at, radius * 0.3f, radius, 0.45f, new Color(236, 236, 245));
                break;
            case "cast": Rise(at, 0.8f, 8, col, 0.07f, 0.9f); AddRipple(at, 2.2f, 0.4f, 0.6f, col); break;
            case "stone": // an engine's stone lands (BattleEngines.cs): earth thrown up, a dent in the ground
                Spray(at, 0.6f, 22, new Color(96, 78, 58), 3.5f, 0.8f, 0.09f, false);
                AddScar(at, MathF.Max(1.5f, radius * 0.6f), ScarKind.Crack);
                if (near < 70) Kick(0.18f);
                break;
            case "breakthrough": // the wall breaks in the field (MA7): a white shock, a rising column, a moment held
                AddRipple(at, 0.5f, radius, 1.4f, Color.White, 0.4f);
                AddRipple(at, 0.5f, radius * 0.6f, 1.0f, col);
                Rise(at, 2.5f, 80, col, 0.12f, 1.6f);
                Kick(0.6f);
                AddScar(at, 4.5f, ScarKind.Crack);
                AddAwe(at, radius * 1.5f, 1.6f);
                PlayCue(Cue.Shout, at, 160); // the men roar
                if (Beat(BeatKind.Breakthrough, at, "YOUR AURA BREAKS THROUGH", 3.2f)) breakAt = realTime; // colour drains from all but him, then floods back
                else if (Settings.Current.HitPause && quality != Quality.Low) hitPause = 0.3f;
                break;
            case "clash": AddRipple(at, radius, radius, 8f, col, 0.08f); AddRipple(at, 0.3f, radius * 1.6f, 0.6f, Color.White, 0.5f); Kick(0.3f); Beat(BeatKind.Clash, at, "THE CHAMPIONS CLASH"); break; // the ring the men give (MA7)
            case "broken": Spray(at, 1.2f, 24, col, 5f, 0.5f, 0.06f, false); AddRipple(at, radius, 0.3f, 0.35f, Color.White); break; // a working shattered (MA5)
            case "spell:attack":
                if (tag == "faith") { beams.Add(new Beam { At = at, Born = battle.Time, Life = 0.7f, Radius = MathF.Max(1, radius), Col = col }); Spray(at, 0.4f, 24, new Color(255, 244, 200), 3f, 0.7f, 0.08f, true); AddScar(at, MathF.Max(2, radius * 0.9f), ScarKind.Glass); }
                else { Spray(at, 0.3f, 26, new Color(255, 140, 40), 3.2f, 0.9f, 0.1f, true); Spray(at, 0.6f, 10, new Color(60, 52, 46), 0.8f, 2.2f, 0.4f, false, 0.9f); AddScar(at, MathF.Max(2, radius), ScarKind.Scorch); }
                AddAwe(at, MathF.Max(6, radius * 3), 1.3f);
                AddRipple(at, 0.5f, radius * 1.4f, 0.5f, col);
                if (near < 60) Kick(0.12f);
                break;
            case "bolt":
                beams.Add(new Beam { At = at, Born = battle.Time, Life = 0.35f, Col = new Color(230, 240, 255), Bolt = true, Seed = fx.Next() });
                Spray(at, 0.5f, 18, new Color(220, 235, 255), 4f, 0.4f, 0.07f, true);
                AddRipple(at, 0.3f, 3f, 0.3f, Color.White);
                if (near < 80) Kick(0.25f);
                Flash(near < 150 ? 1 : 0.5f); // the whole field lights for a moment
                AddScar(at, 1.8f, ScarKind.Scorch);
                AddAwe(at, 10, 0.9f);
                break;
            case "spell:heal": Rise(at, radius, 26, new Color(150, 240, 150)); break;
            case "spell:buff": case "spell:rally": Rise(at, radius * 0.8f, 30, col); AddRipple(at, 1, radius, 0.9f, col); break;
            case "spell:debuff":
                for (int i = 0; i < 18; i++) Spray(at + new Vector2(fx.NextSingle() - 0.5f, fx.NextSingle() - 0.5f) * radius, 3.5f, 1, new Color(70, 30, 90), 0.4f, 1.6f, 0.11f, false, 0, 1.5f);
                AddRipple(at, radius, 1, 0.9f, new Color(150, 70, 190));
                break;
            case "spell:field": case "spell:officer": AddRipple(at, 0.5f, MathF.Max(2, radius), 0.8f, col); break;
            case "form:shout":
                for (int i = 0; i < 3; i++) ripples.Add(new Ripple { At = at, R0 = 1, R1 = radius, Born = battle.Time + i * 0.12f, Life = 0.7f, Col = col, Y = 0.15f });
                Spray(at, 0.1f, 14, new Color(176, 160, 124), 2.5f, 1f, 0.25f, false, 0.6f);
                if (team == 0) Kick(0.2f);
                break;
            case "form:burst":
                AddRipple(at, 0.5f, radius * 1.2f, 0.45f, Color.White, 0.6f);
                AddRipple(at, 0.5f, radius, 0.7f, col);
                Spray(at, 1.0f, 50, col, 5f, 0.6f, 0.12f, true);
                Spray(at, 0.1f, 16, new Color(176, 160, 124), 3f, 1.2f, 0.3f, false, 0.7f);
                if (team == 0) Kick(0.35f);
                break;
            case "form:buff": AddRipple(at, 1, radius, 1.1f, col); Rise(at, MathF.Min(radius, 12), 36, col); break;
            case "form:focus": case "form:edge": case "form:counter": case "form:guard":
                for (int i = 0; i < 12; i++) { float a = i * MathF.Tau / 12; Spray(at + new Vector2(MathF.Cos(a), MathF.Sin(a)) * 1.6f, 1.1f, 1, col, 0.6f, 0.5f, 0.07f, false); }
                AddRipple(at, 1.6f, 0.3f, 0.4f, col, 1.1f);
                break;
            case "form:drain": AddRipple(at, radius, 0.5f, 0.8f, new Color(150, 40, 60)); Rise(at, 1, 16, new Color(190, 40, 60)); break;
            case "form:burn": Spray(at + dir * 4, 0.3f, 20, new Color(120, 40, 160), 2f, 1.2f, 0.12f, false, 0, -1f); break;
            case "land:leap":
                for (int i = 0; i < 10; i++) Spray(at - dir * (radius * i / 10f), 1.0f, 1, col, 0.4f, 0.6f, 0.08f, false);
                AddRipple(at, 0.5f, 3f, 0.5f, col);
                Spray(at, 0.1f, 14, new Color(176, 160, 124), 2.4f, 1.1f, 0.28f, false, 0.6f);
                if (team == 0) Kick(0.2f);
                break;
            case "land:slash":
            {
                var side = new Vector2(-dir.Y, dir.X);
                for (int i = 0; i <= 14; i++)
                {
                    float s = i / 14f * 2 - 1, reach = radius * (0.75f + 0.25f * (1 - s * s));
                    Spray(at + dir * reach + side * s * radius * 0.45f, 1.0f, 2, col, 1.2f, 0.45f, 0.08f, true);
                }
                break;
            }
            case "land:volley": Spray(at, 0.6f, 30, col, 4f, 0.6f, 0.08f, true); AddRipple(at, 0.5f, radius * 1.3f, 0.5f, col); break;
            case "soak": Spray(at, 1.2f, 7, col, 2.6f, 0.3f, 0.06f, true); AddRipple(at, 0.6f, 1.4f, 0.25f, col, 1.0f); break;
            case "blade": Spray(at, 1.1f, 6, Color.Lerp(col, Color.White, 0.4f), 3f, 0.3f, 0.06f, true); if (team == 0) Motif(AuraOrder, at, false); break;
            default: if (what.StartsWith("work:")) WorkFx(what[5..], at, at + dir, radius, team); break;
        }
        if (team == 0 && what is "land:slash" or "land:leap" or "form:burst") Motif(tag != "" ? tag : AuraOrder, at, true);
    }

    /// Fields burn, drift or shine: fire and smoke over burning ground, grey banks of mist and smoke, light at a ward's edge.
    void FieldFx(float dt)
    {
        // Channeling casters pull arcane motes inward while winding up a working
        if (quality != Quality.Low && motes.Count < 1400)
            foreach (var s in battle.Squads)
            {
                if (s.Alive == 0 || s.Units.Count == 0 || s.Units[0].Type.Class != UnitClass.Caster) continue;
                foreach (var u in s.Units)
                {
                    if (!u.Active || u.Action != UnitAction.Windup || fx.NextSingle() > dt * 14f) continue;
                    float a = fx.NextSingle() * MathF.Tau, r = 1.4f + fx.NextSingle() * 1.2f;
                    var off = new Vector2(MathF.Cos(a), MathF.Sin(a)) * r;
                    var col = u.Team == 0 ? new Color(135, 220, 255) : new Color(210, 110, 255);
                    motes.Add(new Mote { Pos = G(u.Pos + off, 0.25f + fx.NextSingle() * 0.8f), Vel = new Vector3(-off.X, 0.9f, -off.Y) * 1.15f, Life = 0.65f, Max = 0.65f, Size = 0.075f, Col = col });
                }
            }

        foreach (var f in battle.Fields)
        {
            string id = f.Effect?.Id ?? "";
            // Motes a square metre a second: fire is thick, mist and smoke are few but large and long-lived.
            float rate = id switch { "burning" => 1.2f, "mist" or "smoke" => 0.12f, "warded" => 0.5f, "storm" => 0.6f, "mirage" => 1.2f, _ => 0.15f };
            if (id == "burning" && f.Dps <= 0) rate = 0;
            float want = MathF.Min(600, MathF.PI * f.Radius * f.Radius) * rate * dt;
            int n = (int)want + (fx.NextSingle() < want % 1 ? 1 : 0);
            for (int i = 0; i < n; i++)
            {
                float a = fx.NextSingle() * MathF.Tau, r = MathF.Sqrt(fx.NextSingle()) * f.Radius;
                var p = f.Pos + new Vector2(MathF.Cos(a), MathF.Sin(a)) * r;
                switch (id)
                {
                    case "burning":
                        bool black = f.A.Tradition == "necromancy";
                        Spray(p, 0.1f, 1, black ? new Color(110, 40, 150) : fx.Next(3) == 0 ? new Color(255, 220, 110) : new Color(255, 120, 30), 0.4f, 0.9f, 0.3f, false, -0.2f, -1.8f);
                        if (fx.Next(5) == 0) Spray(p, 1.4f, 1, new Color(84, 78, 72), 0.3f, 2f, 0.18f, false, 0.2f, -0.9f);
                        break;
                    case "mist" or "smoke":
                        Spray(p, 0.35f + fx.NextSingle() * 1.1f, 1, id == "mist" ? new Color(196, 206, 204) : new Color(118, 116, 112), 0.08f, 4.8f, 2.5f + fx.NextSingle() * 0.8f, false, 0.55f);
                        break;
                    case "warded":
                        if (r > f.Radius * 0.8f) Spray(p, 0.2f, 1, new Color(255, 246, 210), 0.2f, 1.5f, 0.07f, false, 0, -1.2f);
                        break;
                    case "mirage": // the faint shapes of men that are not there (MA8): a shimmer at head height, never a sprite
                        Spray(p, 0.9f + fx.NextSingle() * 0.8f, 1, new Color(200, 190, 255), 0.05f, 0.7f, 0.06f, false, 0, -0.2f);
                        break;
                    case "storm":
                        Spray(p, 6f, 1, new Color(170, 190, 210), 0.1f, 0.6f, 0.05f, false, 0, 9f);
                        break;
                    default:
                        if (f.Effect?.Harmful == true) Spray(p, 0.3f, 1, new Color(90, 40, 110), 0.2f, 1.2f, 0.09f, false, 0, -0.8f);
                        break;
                }
            }
        }
    }

    /// A company under a blessing glitters now and then; under a curse, dark motes hang over it.
    void BuffFx(float dt)
    {
        foreach (var s in battle.Squads)
        {
            if (s.Alive == 0 || s.Timed.Count == 0 || fx.NextSingle() > dt * 6) continue;
            var t = s.Timed[fx.Next(s.Timed.Count)];
            if (t.Until <= battle.Time) continue;
            var u = s.Units[fx.Next(s.Units.Count)];
            if (!u.Active) continue;
            var col = t.Effect.Harmful ? new Color(110, 50, 140) : new Color(250, 222, 130);
            Spray(u.Pos, 1.8f, 1, col, 0.2f, 1.1f, 0.07f, false, 0, t.Effect.Harmful ? 0.6f : -0.9f);
        }
    }

    /// Your aura: sparks off the lit blade and its trail, a stir of dust round a Master's presence.
    void AuraFx(float dt)
    {
        var p = battle.Player;
        var col = AuraColour;
        float lift = p.Mounted ? 1.2f : 0;
        if (battle.AuraBlade && p.Active)
        {
            var tip = G(p.Pos + p.Dir * (p.Type.Reach + 0.3f), 1.0f + lift);
            var root = G(p.Pos + p.Dir * 0.35f, 1.25f + lift);
            bladeTrail.Add((tip, root, battle.Time));
            AddGlow(p.Pos + p.Dir * 0.8f, 1.2f + lift, col, 0.85f, 5.2f);
            for (int i = 0; i < 3; i++) // a haze of sparks along the edge, thicker at a higher tier
                if (fx.NextSingle() < dt * (10 + 7 * battle.AuraTier))
                {
                    var drift = AuraOrder switch
                    {
                        "hollow" => new Vector3((fx.NextSingle() - 0.5f) * 0.4f, 0.9f, (fx.NextSingle() - 0.5f) * 0.4f),
                        "wolfsworn" => new Vector3(-p.Dir.X * 1.1f, 0.45f, -p.Dir.Y * 1.1f),
                        _ => new Vector3((fx.NextSingle() - 0.5f) * 0.25f, 0.75f, (fx.NextSingle() - 0.5f) * 0.25f),
                    };
                    motes.Add(new Mote { Pos = Vector3.Lerp(root, tip, fx.NextSingle()) + new Vector3(fx.NextSingle() - 0.5f, fx.NextSingle() - 0.5f, fx.NextSingle() - 0.5f) * 0.12f, Vel = drift, Life = 0.52f, Max = 0.52f, Size = 0.068f, Col = Color.Lerp(col, Color.White, fx.NextSingle() * 0.55f) });
                }
        }
        bladeTrail.RemoveAll(b => battle.Time - b.At > TrailLife || battle.Time < b.At);
        if (battle.AuraTier >= 4 && !battle.Spent && p.Active)
        {
            for (int i = 0; i < 2; i++)
            {
                if (fx.NextSingle() > dt * 12) continue;
                float a = fx.NextSingle() * MathF.Tau, r = 2 + fx.NextSingle() * (Battle.PresenceRadius - 2);
                var d = new Vector2(MathF.Cos(a), MathF.Sin(a));
                motes.Add(new Mote { Pos = G(p.Pos + d * r, 0.1f), Vel = new Vector3(d.X, 0.2f, d.Y) * 1.6f, Life = 1f, Max = 1f, Size = 0.07f, Grow = 0.05f, Col = new Color(196, 184, 150) });
            }
            presencePulse += dt;
            if (presencePulse > 2)
            {
                presencePulse = 0;
                AddRipple(p.Pos, 1, Battle.PresenceRadius, 1.4f, col * 0.75f);
                for (int i = 0; i < 16; i++) { float a = i * MathF.Tau / 16; Stamp(p.Pos + new Vector2(MathF.Cos(a), MathF.Sin(a)) * 3.2f, 40); } // the grass pressed flat round him (S4)
                AddAwe(p.Pos, 8, 1.1f, 1 - p.Team); // the foe near him flinch
            }
        }
    }

    /// Lines and soft ribbons for the magic: ripples, beams, the blade and its trail.
    void MagicLines()
    {
        float now = battle.Time;
        ripples.RemoveAll(r => now - r.Born > r.Life || now < r.Born - 1);
        void DrawSigil(Vector2 at, float rad, float rot, Color sigCol, float y = 0.14f, int points = 6)
        {
            int seg = Math.Clamp((int)(rad * 5), 14, 36);
            var ringC = sigCol * 0.68f;
            var starC = Color.Lerp(sigCol, Color.White, 0.45f) * 0.52f;
            for (int i = 0; i < seg; i++)
            {
                float a0 = rot + i * MathF.Tau / seg, a1 = rot + (i + 1) * MathF.Tau / seg;
                Band(G(at + new Vector2(MathF.Cos(a0), MathF.Sin(a0)) * rad, y), G(at + new Vector2(MathF.Cos(a1), MathF.Sin(a1)) * rad, y), ringC, 0.35f);
            }
            // Inscribed geometric star (two overlapping triangles for 6-point, or pentagram/square)
            int step = points >= 6 ? 2 : 1;
            for (int i = 0; i < points; i++)
            {
                float a0 = rot + i * MathF.Tau / points, a1 = rot + ((i + step) % points) * MathF.Tau / points;
                Band(G(at + new Vector2(MathF.Cos(a0), MathF.Sin(a0)) * (rad * 0.94f), y + 0.02f), G(at + new Vector2(MathF.Cos(a1), MathF.Sin(a1)) * (rad * 0.94f), y + 0.02f), starC, 0.22f);
            }
        }

        // Rotating ground rune sigils under active magical fields & channeling casters
        if (quality != Quality.Low)
        {
            foreach (var f in battle.Fields)
            {
                string id = f.Effect?.Id ?? "";
                if (id is "mist" or "smoke") continue;
                Color sc = id switch
                {
                    "warded" => new Color(255, 240, 182),
                    "burning" => f.A.Tradition == "necromancy" ? new Color(160, 72, 220) : new Color(255, 138, 48),
                    "storm" => new Color(140, 200, 255),
                    "mirage" => new Color(205, 185, 255),
                    _ => f.Effect?.Harmful == true ? new Color(168, 76, 210) : new Color(150, 220, 255),
                };
                float pulse = 0.72f + 0.28f * MathF.Sin(now * 3.4f + f.Pos.X);
                DrawSigil(f.Pos, MathF.Min(f.Radius, 10f), now * 0.35f, sc * pulse, 0.14f, 6);
            }
            foreach (var s in battle.Squads)
            {
                if (s.Alive == 0 || s.Units.Count == 0 || s.Units[0].Type.Class != UnitClass.Caster) continue;
                foreach (var u in s.Units)
                {
                    if (!u.Active || u.Action != UnitAction.Windup) continue;
                    Color cc = u.Team == 0 ? new Color(128, 218, 255) : new Color(215, 108, 255);
                    DrawSigil(u.Pos, 1.45f, now * 1.4f + u.Index, cc * 0.85f, 0.14f, 6);
                }
            }
            if (battle.AuraTier >= 4 && !battle.Spent && battle.Player.Active)
                DrawSigil(battle.Player.Pos, 2.3f, -now * 0.55f, AuraColour * 0.55f, 0.12f, 6);
        }

        foreach (var r in ripples)
        {
            if (now < r.Born) continue;
            float k = (now - r.Born) / r.Life, rad = MathHelper.Lerp(r.R0, r.R1, Ease.OutCubic(k));
            float fade = 1 - k;
            var c = r.Col * (fade * 0.72f);
            var inner = Color.Lerp(r.Col, Color.White, 0.65f) * (fade * fade * 0.80f);
            int seg = Math.Clamp((int)(rad * 4), 12, 48);
            for (int i = 0; i < seg; i++)
            {
                float a0 = i * MathF.Tau / seg, a1 = (i + 1) * MathF.Tau / seg;
                Band(G(r.At + new Vector2(MathF.Cos(a0), MathF.Sin(a0)) * rad, r.Y), G(r.At + new Vector2(MathF.Cos(a1), MathF.Sin(a1)) * rad, r.Y), c, 0.90f);
                if (rad > 0.6f)
                    Band(G(r.At + new Vector2(MathF.Cos(a0), MathF.Sin(a0)) * (rad * 0.88f), r.Y + 0.03f), G(r.At + new Vector2(MathF.Cos(a1), MathF.Sin(a1)) * (rad * 0.88f), r.Y + 0.03f), inner, 0.35f);
            }
        }
        beams.RemoveAll(b => now - b.Born > b.Life || now < b.Born);
        foreach (var b in beams)
        {
            float k = (now - b.Born) / b.Life;
            float fade = Math.Clamp(1 - k * k * 0.85f, 0, 1);
            if (b.Bolt)
            {
                // A jagged bolt from the sky: glowing energy ribbon with bright core and tapered forks.
                var rnd = new Random(b.Seed);
                var glowCol = b.Col * (0.65f * fade);
                var coreCol = Color.Lerp(b.Col, Color.White, 0.78f) * (0.95f * fade);
                var top = G(b.At, 32);
                var prev = top;
                for (int i = 1; i <= 8; i++)
                {
                    float y = 32 * (1 - i / 8f);
                    var next = i == 8 ? G(b.At, 0.2f) : G(b.At + new Vector2(rnd.NextSingle() - 0.5f, rnd.NextSingle() - 0.5f) * 3.5f, y);
                    BeamQuad(prev, next, 0.42f * fade, 0.36f * fade, glowCol, glowCol);
                    BeamQuad(prev, next, 0.13f * fade, 0.10f * fade, coreCol, coreCol);
                    if (i is 3 or 5) // a fork that branches again (S3)
                    {
                        var f = next;
                        var dir = new Vector3(rnd.NextSingle() * 6 - 3, -5, rnd.NextSingle() * 6 - 3);
                        for (int j = 0; j < 3; j++)
                        {
                            float fj0 = 1 - j * 0.25f, fj1 = MathF.Max(0.05f, 1 - (j + 1) * 0.28f);
                            var g = f + dir * (0.6f - j * 0.1f) + new Vector3(rnd.NextSingle() - 0.5f, 0, rnd.NextSingle() - 0.5f) * 1.5f;
                            BeamQuad(f, g, 0.20f * fade * fj0, 0.12f * fade * fj1, glowCol * fj0, glowCol * fj1);
                            BeamQuad(f, g, 0.06f * fade * fj0, 0.03f * fade * fj1, coreCol * fj0, coreCol * fj1);
                            if (j == 1)
                            {
                                var sub = g + new Vector3(rnd.NextSingle() * 3 - 1.5f, -2.5f, rnd.NextSingle() * 3 - 1.5f);
                                BeamQuad(g, sub, 0.11f * fade, 0.02f * fade, glowCol * 0.55f, Color.Transparent);
                            }
                            f = g;
                        }
                    }
                    prev = next;
                }
            }
            else
            {
                // A pillar of light: translucent volumetric shafts from the ground up, bright at the foot and dimming above.
                int n = 6;
                float rad = b.Radius * (1 - 0.4f * k), h = 9 * (1 - 0.3f * k);
                var baseGlow = b.Col * (0.34f * fade);
                var coreCol = Color.Lerp(b.Col, Color.White, 0.68f) * (0.78f * fade);
                BeamQuad(G(b.At, 0.05f), G(b.At, h * 1.35f), rad * 0.9f, rad * 0.4f, baseGlow * 0.65f, Color.Transparent);
                for (int i = 0; i < n; i++)
                {
                    float a = i * MathF.Tau / n + now * 0.9f;
                    var foot = b.At + new Vector2(MathF.Cos(a), MathF.Sin(a)) * rad * (0.45f + 0.35f * (i % 2));
                    BeamQuad(G(foot, 0.08f), G(foot, h * (0.85f + 0.15f * (i % 2))), 0.32f, 0.12f, baseGlow, Color.Transparent);
                }
                BeamQuad(G(b.At, 0.08f), G(b.At, h * 1.25f), 0.24f, 0.07f, coreCol, Color.Transparent);
            }
        }
        // The lit blade: a bright edge and a fading ribbon of where its tip has been.
        var col = AuraColour;
        if (IsFirstPerson) bladeTrail.Clear(); // the blade before the eye is lit itself (Puppet3D.FirstPerson.cs)
        if (battle.AuraBlade && battle.Player.Active && bladeTrail.Count > 0)
        {
            var (tip, root, _) = bladeTrail[^1];
            float pulse = 0.85f + 0.15f * MathF.Sin(now * 9);
            var edge = Color.Lerp(col, Color.White, 0.35f * pulse);
            BeamQuad(root, tip, 0.14f, 0.07f, edge * 0.85f, Color.White * 0.9f);
        }
        for (int i = 1; i < bladeTrail.Count; i++)
        {
            float k = (now - bladeTrail[i].At) / TrailLife;
            float fadeT = Math.Clamp(1 - k, 0, 1);
            var c = col * (0.55f * fadeT);
            BeamQuad(bladeTrail[i - 1].Tip, bladeTrail[i].Tip, 0.15f * fadeT, 0.15f * fadeT, c, c);
            BeamQuad(Vector3.Lerp(bladeTrail[i - 1].Base, bladeTrail[i - 1].Tip, 0.6f), Vector3.Lerp(bladeTrail[i].Base, bladeTrail[i].Tip, 0.6f), 0.1f * fadeT, 0.1f * fadeT, c * 0.6f, c * 0.6f);
        }
        DrawCombatFx();
        DrawArrowRibbons();
        WorkingLines();
        LadderLines();
    }
}

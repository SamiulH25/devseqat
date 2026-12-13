using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Ironfield;

/// SimView: 2D cartographic terrain baking, semantic troop dots, and toggleable AI diagnostic overlays.
public sealed partial class SimView
{
    static readonly Color Team0Base = new(74, 166, 255);
    static readonly Color Team1Base = new(242, 86, 86);
    static readonly Color Team0Dim = new(44, 102, 162);
    static readonly Color Team1Dim = new(160, 56, 56);

    void BuildShapeTextures()
    {
        discTex = MakeShape(32, (x, y) =>
        {
            float r = MathF.Sqrt(x * x + y * y);
            return Math.Clamp((0.88f - r) * 8f, 0f, 1f);
        });
        ringTex = MakeShape(32, (x, y) =>
        {
            float r = MathF.Sqrt(x * x + y * y);
            float band = 1f - MathF.Abs(r - 0.80f) / 0.14f;
            return Math.Clamp(band * 2.2f, 0f, 1f);
        });
        diamondTex = MakeShape(32, (x, y) =>
        {
            float r = MathF.Abs(x) + MathF.Abs(y);
            return Math.Clamp((0.92f - r) * 7f, 0f, 1f);
        });
        ovalTex = MakeShape(32, (x, y) =>
        {
            float r = MathF.Sqrt(x * x * 0.92f + y * y * 2.4f);
            return Math.Clamp((0.88f - r) * 7f, 0f, 1f);
        });
        arcTex = MakeShape(32, (x, y) =>
        {
            // Front shield arc facing +X (rotated per unit facing)
            float r = MathF.Sqrt(x * x + y * y);
            if (x < 0.15f) return 0f;
            float band = 1f - MathF.Abs(r - 0.82f) / 0.16f;
            float ang = MathF.Abs(MathF.Atan2(y, x));
            float fan = Math.Clamp((1.05f - ang) * 5f, 0f, 1f);
            return Math.Clamp(band * 2.4f, 0f, 1f) * fan;
        });
    }

    Texture2D MakeShape(int size, Func<float, float, float> alphaAt)
    {
        var tex = new Texture2D(GraphicsDevice, size, size);
        var data = new Color[size * size];
        float inv = 2f / (size - 1);
        for (int py = 0; py < size; py++)
            for (int px = 0; px < size; px++)
            {
                float a = alphaAt(px * inv - 1f, py * inv - 1f);
                byte ab = (byte)Math.Clamp((int)(a * 255f), 0, 255);
                data[py * size + px] = new Color((byte)255, (byte)255, (byte)255, ab);
            }
        tex.SetData(data);
        return tex;
    }

    void BuildTerrainTexture()
    {
        terrainTex?.Dispose();
        const int N = 256;
        terrainExtent = MathF.Max(120f, battle.MapRadius + 28f);
        if (battle.Wall is Fortress fw)
            terrainExtent = MathF.Max(terrainExtent, fw.Center.Length() + fw.Radius + 36f);
        var t = battle.Terrain;
        var data = new Color[N * N];
        var heights = new float[N * N];
        float step = (terrainExtent * 2f) / (N - 1);

        for (int py = 0; py < N; py++)
        {
            float wy = terrainExtent - py * step; // top of texture = +Y
            for (int px = 0; px < N; px++)
            {
                float wx = -terrainExtent + px * step;
                heights[py * N + px] = t.Height(wx, wy);
            }
        }

        for (int py = 0; py < N; py++)
        {
            float wy = terrainExtent - py * step;
            for (int px = 0; px < N; px++)
            {
                float wx = -terrainExtent + px * step;
                var wp = new Vector2(wx, wy);
                float h = heights[py * N + px];
                float hx = heights[py * N + Math.Min(N - 1, px + 1)] - heights[py * N + Math.Max(0, px - 1)];
                float hy = heights[Math.Max(0, py - 1) * N + px] - heights[Math.Min(N - 1, py + 1) * N + px];
                float shade = Math.Clamp(1f + (hx * -0.11f + hy * 0.14f) / MathF.Max(0.5f, step), 0.72f, 1.24f);

                Color baseCol = GroundColor(t.GroundAt(wp), t.Params.Look);
                float wd = t.WaterDepth(wp);
                if (wd > 0.05f)
                {
                    float deep = Math.Clamp(wd / 1.4f, 0f, 1f);
                    baseCol = Color.Lerp(new Color(44, 88, 118), new Color(20, 48, 76), deep);
                }

                // Subtle 2 m contour lines
                float frac = MathF.Abs((h * 0.5f) - MathF.Round(h * 0.5f));
                if (frac < 0.045f && wd <= 0.05f)
                    baseCol = Color.Lerp(baseCol, new Color(18, 22, 18), 0.24f);

                // Playable boundary vignette (keep fortress interior well-lit on sieges)
                float dist = wp.Length();
                float lim = battle.Wall != null ? terrainExtent - 18f : battle.MapRadius;
                if (dist > lim)
                    baseCol = Color.Lerp(baseCol, new Color(10, 12, 15), Math.Clamp((dist - lim) / 14f, 0.25f, 0.72f));

                data[py * N + px] = ScaleRgb(baseCol, shade);
            }
        }

        terrainTex = new Texture2D(GraphicsDevice, N, N);
        terrainTex.SetData(data);
    }

    static Color GroundColor(GroundKind k, GroundLook look) => k switch
    {
        GroundKind.Road or GroundKind.Street => new Color(64, 58, 49),
        GroundKind.Bridge => new Color(92, 74, 52),
        GroundKind.Ford => new Color(62, 86, 98),
        GroundKind.Water => new Color(26, 62, 92),
        GroundKind.Mud => new Color(50, 44, 34),
        GroundKind.Wood => new Color(31, 48, 34),
        GroundKind.DenseWood => new Color(22, 37, 25),
        GroundKind.Crops => new Color(64, 62, 36),
        GroundKind.Stony => new Color(56, 56, 54),
        GroundKind.Scrub => new Color(45, 53, 38),
        GroundKind.Sand => new Color(82, 73, 52),
        _ => look switch
        {
            GroundLook.Sand => new Color(76, 67, 48),
            GroundLook.Frost => new Color(54, 61, 66),
            GroundLook.Dry => new Color(62, 56, 40),
            GroundLook.Moss => new Color(36, 49, 39),
            GroundLook.Moor => new Color(46, 48, 39),
            _ => new Color(39, 51, 39),
        },
    };

    static Color ScaleRgb(Color c, float s) => new(
        (byte)Math.Clamp((int)(c.R * s), 0, 255),
        (byte)Math.Clamp((int)(c.G * s), 0, 255),
        (byte)Math.Clamp((int)(c.B * s), 0, 255),
        c.A);

    void DrawWorld()
    {
        var vp = ViewportRect();
        if (terrainTex != null)
        {
            var tl = WorldToScreen(new Vector2(-terrainExtent, terrainExtent));
            var br = WorldToScreen(new Vector2(terrainExtent, -terrainExtent));
            var dst = new Rectangle((int)tl.X, (int)tl.Y, Math.Max(1, (int)(br.X - tl.X)), Math.Max(1, (int)(br.Y - tl.Y)));
            sb.Draw(terrainTex, dst, Color.White);
        }

        DrawGridLines(vp);
        DrawTerrainFeatures();
        if (battle.Wall != null) DrawFortress(battle.Wall);
        DrawEngines();

        if (ovDead) DrawCasualties();
        if (ovSlots) DrawFormationSlots();
        if (ovPaths) DrawPathsAndRally();
        if (ovOrders) DrawOrdersAndTargets();
        if (ovDuels) DrawDuelsAndRings();

        DrawUnits();
        if (ovArrows) DrawProjectiles();
        if (ovLabels) DrawSquadLabels();
        DrawSelectionHighlight();
    }

    void DrawGridLines(Rectangle vp)
    {
        float step = zoom < 2.5f ? 50f : zoom < 7f ? 20f : 10f;
        var minW = ScreenToWorld(new Point(vp.Left, vp.Bottom));
        var maxW = ScreenToWorld(new Point(vp.Right, vp.Top));
        var col = new Color(210, 226, 244, 20);

        float x0 = MathF.Floor(minW.X / step) * step;
        for (float x = x0; x <= maxW.X; x += step)
        {
            float sx = WorldToScreen(new Vector2(x, 0)).X;
            sb.Draw(px, new Rectangle((int)sx, vp.Top, 1, vp.Height), col);
        }
        float y0 = MathF.Floor(minW.Y / step) * step;
        for (float y = y0; y <= maxW.Y; y += step)
        {
            float sy = WorldToScreen(new Vector2(0, y)).Y;
            sb.Draw(px, new Rectangle(vp.Left, (int)sy, vp.Width, 1), col);
        }
    }

    void DrawTerrainFeatures()
    {
        foreach (var f in battle.Terrain.Features)
        {
            Color col = f.Kind switch
            {
                FeatureKind.Wall => new Color(155, 152, 144, f.Broken ? 90 : 220),
                FeatureKind.Hedge => new Color(46, 98, 52, f.Broken ? 90 : 210),
                FeatureKind.Stakes => new Color(224, 152, 54, f.Broken ? 80 : 230),
                _ => new Color(138, 108, 72, f.Broken ? 80 : 195),
            };
            float w = f.Kind == FeatureKind.Hedge ? 1.4f : f.Kind == FeatureKind.Wall ? 1.1f : 0.8f;
            float thick = Math.Clamp(w * zoom * 0.65f, 1.5f, 6f);
            DrawLine(WorldToScreen(f.A), WorldToScreen(f.B), col, thick);
            if (f.Kind == FeatureKind.Stakes && !f.Broken && zoom >= 4f)
            {
                var mid = (f.A + f.B) * 0.5f;
                DrawLine(WorldToScreen(mid), WorldToScreen(mid + f.Facing * 1.6f), new Color(255, 198, 92, 220), 1.5f);
            }
        }
    }

    void DrawFortress(Fortress fort)
    {
        // Buildings
        foreach (var b in fort.Buildings)
        {
            var c = WorldToScreen(b.Pos);
            float w = MathF.Max(3f, b.W * zoom);
            float d = MathF.Max(3f, b.D * zoom);
            Color col = b.Barricade ? new Color(138, 96, 54, 210) : new Color(76, 74, 72, 200);
            sb.Draw(px, c, null, col, -b.Yaw, new Vector2(0.5f, 0.5f), new Vector2(w, d), SpriteEffects.None, 0);
        }

        // Heart capture zone
        var heartS = WorldToScreen(fort.Heart);
        float hr = MathF.Max(8f, fort.HeartRadius * zoom * 2f);
        Color hc = fort.HeartOwner == 0 ? new Color(74, 166, 255, 160) : new Color(242, 86, 86, 150);
        sb.Draw(ringTex, heartS, null, hc, 0, new Vector2(16, 16), hr / 32f, SpriteEffects.None, 0);

        // Wall segments
        foreach (var seg in fort.Segments)
        {
            if (seg.IsGate) continue;
            var a = WorldToScreen(seg.A);
            var b = WorldToScreen(seg.B);
            Color c = seg.Breached
                ? new Color(120, 74, 54, 110)
                : seg.IsPalisade
                    ? new Color(148, 108, 66, 235)
                    : Color.Lerp(new Color(185, 182, 174), new Color(165, 105, 80), seg.Wear * 0.45f);
            DrawLine(a, b, c, Math.Clamp(zoom * (seg.Breached ? 0.6f : 1.5f), 2.5f, 10f));
        }

        // Gates
        foreach (var g in fort.Gates)
        {
            var a = WorldToScreen(g.Pos - g.Along * g.HalfWidth);
            var b = WorldToScreen(g.Pos + g.Along * g.HalfWidth);
            Color c = g.Open ? new Color(96, 232, 142, 200) : new Color(235, 182, 72, 240);
            DrawLine(a, b, c, Math.Clamp(zoom * 1.4f, 3f, 9f));
        }

        // Towers
        foreach (var tw in fort.Towers)
        {
            var p = WorldToScreen(tw.Pos);
            float sz = Math.Clamp(tw.Radius * zoom * 2f, 6f, 22f);
            Color c = tw.Silenced ? new Color(90, 90, 90, 160) : tw.Owner == 0 ? Team0Base : new Color(210, 198, 178);
            sb.Draw(discTex, p, null, c, 0, new Vector2(16, 16), sz / 32f, SpriteEffects.None, 0);
        }

        // Ladders & siege ramps
        foreach (var l in fort.Ladders)
        {
            if (!l.Planted) continue;
            Color c = l.Up ? new Color(255, 220, 110, 235) : new Color(175, 120, 70, 140);
            DrawLine(WorldToScreen(l.Foot), WorldToScreen(l.Top), c, 2.2f);
        }
        foreach (var r in fort.Ramps)
            DrawLine(WorldToScreen(r.Foot), WorldToScreen(r.Top), new Color(245, 196, 84, 240), 3.5f);
    }

    void DrawEngines()
    {
        foreach (var e in battle.Engines)
        {
            var p = WorldToScreen(e.Pos);
            float sz = Math.Clamp(zoom * 2.2f, 7f, 18f);
            Color col = e.Wrecked ? new Color(85, 80, 76, 150) : e.Team == 0 ? new Color(120, 200, 255) : new Color(255, 130, 110);
            sb.Draw(diamondTex, p, null, col, 0, new Vector2(16, 16), sz / 32f, SpriteEffects.None, 0);
            if (!e.Wrecked && !e.Abandoned)
                DrawLine(p, WorldToScreen(e.Pos + e.Front * 3.2f), col, 1.8f);
        }
    }

    void DrawCasualties()
    {
        float sz = Math.Clamp(zoom * 0.55f, 2.2f, 5.5f);
        foreach (var u in battle.Units)
        {
            if (!u.Dead || u.Raised) continue;
            var p = WorldToScreen(u.Pos);
            Color c = u.Team == 0 ? new Color(56, 108, 165, 85) : new Color(168, 56, 56, 85);
            sb.Draw(px, new Rectangle((int)(p.X - sz * 0.5f), (int)(p.Y - 0.5f), (int)sz, 1), c);
            sb.Draw(px, new Rectangle((int)(p.X - 0.5f), (int)(p.Y - sz * 0.5f), 1, (int)sz), c);
        }
    }

    void DrawFormationSlots()
    {
        foreach (var u in battle.Units)
        {
            if (!u.Active || u.Routing || u.Squad == null) continue;
            float d2 = Vector2.DistanceSquared(u.Pos, u.Slot);
            if (d2 < 0.25f) continue;
            bool stray = d2 > 9f;
            Color c = stray
                ? new Color(255, 146, 56, 130)
                : u.Team == 0 ? new Color(90, 175, 255, 70) : new Color(255, 105, 105, 70);
            DrawLine(WorldToScreen(u.Pos), WorldToScreen(u.Slot), c, 1f);
        }
    }

    void DrawPathsAndRally()
    {
        foreach (var s in battle.Squads)
        {
            if (s.Alive <= 0) continue;
            Color tc = s.Team == 0 ? new Color(110, 195, 255, 170) : new Color(255, 128, 128, 170);
            if (s.Rallying)
            {
                var r = WorldToScreen(s.RallyAt);
                DrawLine(WorldToScreen(s.Center), r, new Color(208, 132, 255, 165), 1.4f);
                sb.Draw(ringTex, r, null, new Color(208, 132, 255, 220), 0, new Vector2(16, 16), 0.45f, SpriteEffects.None, 0);
            }
            if (s.Path != null)
            {
                var cur = s.Center;
                for (int step = 0; step < 6; step++)
                {
                    var dir = s.Path.Dir(cur);
                    if (dir.LengthSquared() < 0.01f) break;
                    var nxt = cur + Vector2.Normalize(dir) * 5f;
                    DrawLine(WorldToScreen(cur), WorldToScreen(nxt), tc, 1.3f);
                    cur = nxt;
                }
            }
        }
    }

    void DrawOrdersAndTargets()
    {
        foreach (var s in battle.Squads)
        {
            if (s.Alive <= 0) continue;
            bool sel = s == selectedSquad;
            Color teamCol = s.Team == 0 ? Team0Base : Team1Base;
            Color lineCol = sel ? Color.White : new Color((int)teamCol.R, (int)teamCol.G, (int)teamCol.B, 145);

            // Formation front bar + facing tick
            var front = s.Framed ? s.FrameFront : s.Front;
            if (front.LengthSquared() < 0.01f) front = Vector2.UnitY;
            front = Vector2.Normalize(front);
            var right = new Vector2(-front.Y, front.X);
            var anchor = s.Framed ? s.FramePos : s.Anchor;
            float halfW = MathF.Max(2.2f, MathF.Min(s.Columns, s.Alive) * s.Spacing * 0.5f);

            var leftPt = anchor - right * halfW;
            var rightPt = anchor + right * halfW;
            DrawLine(WorldToScreen(leftPt), WorldToScreen(rightPt), new Color((int)lineCol.R, (int)lineCol.G, (int)lineCol.B, sel ? 230 : 120), sel ? 2.4f : 1.5f);
            DrawLine(WorldToScreen(anchor), WorldToScreen(anchor + front * 2.8f), lineCol, sel ? 2.2f : 1.4f);

            // Wrap/bend wings when flanking/enveloping
            if (s.Bend > 0.05f)
            {
                var bendDir = Vector2.Normalize(front * s.Bend + right * (1f - s.Bend));
                var bendDirL = Vector2.Normalize(front * s.Bend - right * (1f - s.Bend));
                DrawLine(WorldToScreen(rightPt), WorldToScreen(rightPt + bendDir * 3.5f), new Color(245, 118, 255, 200), 1.8f);
                DrawLine(WorldToScreen(leftPt), WorldToScreen(leftPt + bendDirL * 3.5f), new Color(245, 118, 255, 200), 1.8f);
            }

            // March line Center -> Anchor (when moving)
            if (Vector2.DistanceSquared(s.Center, s.Anchor) > 9f)
                DrawArrow(WorldToScreen(s.Center), WorldToScreen(s.Anchor), new Color(115, 224, 152, sel ? 225 : 115), sel ? 1.8f : 1.2f);

            // Target / Foe attack vector
            var foe = s.Target ?? s.Foe;
            if (foe is { Alive: > 0 })
            {
                Color atkCol = s.Plan == Plan.Flank || s.Plan == Plan.RollUp
                    ? new Color(245, 112, 245, sel ? 235 : 145)
                    : s.Order == Order.Charge
                        ? new Color(255, 186, 66, sel ? 235 : 135)
                        : new Color((int)teamCol.R, (int)teamCol.G, (int)teamCol.B, sel ? 200 : 85);
                DrawArrow(WorldToScreen(s.Center), WorldToScreen(foe.Center), atkCol, sel ? 2.1f : 1.3f);
            }

            // Flank threat warning line
            if (s.Threat is { Alive: > 0 })
                DrawLine(WorldToScreen(s.Center), WorldToScreen(s.Threat.Center), new Color(255, 76, 76, 110), 1.1f);
        }
    }

    void DrawDuelsAndRings()
    {
        foreach (var u in battle.Units)
        {
            if (!u.Active || u.Routing) continue;
            var p = WorldToScreen(u.Pos);
            if (u.Duel is { Active: true } d && u.Index < d.Index)
                DrawLine(p, WorldToScreen(d.Pos), new Color(255, 232, 115, 175), 1.3f);
            else if (u.ShotAt is { Active: true } st)
                DrawLine(p, WorldToScreen(st.Pos), new Color(96, 236, 255, 85), 1f);
            else if (u.Target is { Active: true } tg && Vector2.DistanceSquared(u.Pos, tg.Pos) < 64f)
                DrawLine(p, WorldToScreen(tg.Pos), new Color(255, 150, 90, 75), 1f);

            if (u.AsFoe != null)
            {
                float r = MathF.Max(10f, 3.5f * zoom * 2f);
                sb.Draw(ringTex, p, null, new Color(255, 210, 92, 155), 0, new Vector2(16, 16), r / 32f, SpriteEffects.None, 0);
            }
        }
    }

    void DrawUnits()
    {
        float baseR = Math.Clamp(zoom * 0.56f, 2.4f, 10.5f);
        foreach (var u in battle.Units)
        {
            if (!u.Active) continue;
            var p = WorldToScreen(u.Pos);
            float rad = baseR * (u.Type.Huge ? 1.85f : u.Mounted ? 1.32f : u.IsLeader || u.Sergeant ? 1.25f : 1f);
            Color col = UnitColor(u);

            // Team outline halo in non-Team modes so Team 0 vs Team 1 always stays legible
            if (colorMode != SimColorMode.TeamState)
            {
                Color halo = u.Team == 0 ? new Color(74, 166, 255, 200) : new Color(242, 86, 86, 200);
                sb.Draw(ringTex, p, null, halo, 0, new Vector2(16, 16), (rad * 2.55f) / 32f, SpriteEffects.None, 0);
            }

            // Pick silhouette texture by unit class
            Texture2D shape = u.Mounted ? ovalTex
                : u.Type.Class is UnitClass.Archer or UnitClass.Skirmisher or UnitClass.Caster ? diamondTex
                : discTex;
            float angle = u.Mounted ? -u.Heading : -u.Facing;
            sb.Draw(shape, p, null, col, angle, new Vector2(16, 16), (rad * 2f) / 32f, SpriteEffects.None, 0);

            // Shield front arc (shows facing & shield orientation when zoomed in enough)
            if (u.HasShield && zoom >= 4.2f)
            {
                Color sc = u.Action == UnitAction.Block ? new Color(245, 248, 255, 235) : new Color(235, 224, 198, 175);
                sb.Draw(arcTex, p, null, sc, -u.Facing, new Vector2(16, 16), (rad * 2.65f) / 32f, SpriteEffects.None, 0);
            }
            else if (zoom >= 5.5f)
            {
                // Facing tick for unshielded troops / cavalry / archers
                var fDir = u.Dir;
                var tip = p + new Vector2(fDir.X, -fDir.Y) * (rad + 2.5f);
                DrawLine(p, tip, new Color(255, 255, 255, 160), 1.1f);
            }

            // Officer / hero gold crown ring
            if (u.IsLeader || u.Hero || u.Sergeant)
                sb.Draw(ringTex, p, null, new Color(255, 215, 78, 230), 0, new Vector2(16, 16), (rad * 2.8f) / 32f, SpriteEffects.None, 0);

            // Combat micro-state accents (active swing flash, lunge/urge ring, cav cycle ring, hit flash)
            if (u.Action == UnitAction.Active)
                sb.Draw(ringTex, p, null, new Color(255, 248, 170, 240), 0, new Vector2(16, 16), (rad * 3.1f) / 32f, SpriteEffects.None, 0);
            else if (u.Lunging)
                sb.Draw(ringTex, p, null, new Color(255, 140, 42, 220), 0, new Vector2(16, 16), (rad * 2.75f) / 32f, SpriteEffects.None, 0);
            else if (u.Mounted && u.Cav != CavState.Melee && zoom >= 3.2f)
            {
                Color cc = u.Cav == CavState.Charge ? new Color(255, 198, 66, 195) : new Color(204, 126, 255, 200);
                sb.Draw(ringTex, p, null, cc, 0, new Vector2(16, 16), (rad * 2.7f) / 32f, SpriteEffects.None, 0);
            }

            if (u.HitFlash > 0.01f)
                sb.Draw(discTex, p, null, new Color(255, 255, 255, (int)(Math.Clamp(u.HitFlash * 3f, 0f, 1f) * 210)), 0, new Vector2(16, 16), (rad * 2.2f) / 32f, SpriteEffects.None, 0);
        }
    }

    Color UnitColor(Unit u)
    {
        if (u.Routing) return new Color(242, 244, 248);

        return colorMode switch
        {
            SimColorMode.TeamState => TeamStateColor(u),
            SimColorMode.Behavior => BehaviorColor(u),
            SimColorMode.Morale => HeatColor(Math.Clamp(u.Morale / 100f, 0f, 1f)),
            SimColorMode.Stamina => Color.Lerp(new Color(45, 76, 126), new Color(78, 232, 246), Math.Clamp(u.Stamina / 100f, 0f, 1f)),
            _ => TeamStateColor(u),
        };
    }

    static Color TeamStateColor(Unit u)
    {
        Color baseC = u.Team == 0 ? Team0Base : Team1Base;
        if (u.Type.Class is UnitClass.Archer or UnitClass.Skirmisher)
            baseC = u.Team == 0 ? new Color(76, 214, 232) : new Color(255, 138, 86);
        else if (u.Type.Class == UnitClass.Caster)
            baseC = u.Team == 0 ? new Color(138, 130, 255) : new Color(230, 96, 218);
        else if (u.Mounted)
            baseC = u.Team == 0 ? new Color(112, 196, 255) : new Color(255, 108, 122);

        if (u.Action == UnitAction.Active) return Color.Lerp(baseC, new Color(255, 245, 165), 0.72f);
        if (u.Action == UnitAction.Stagger) return Color.Lerp(baseC, new Color(160, 145, 130), 0.55f);
        if (u.Squad is { Broken: true }) return Color.Lerp(baseC, Color.White, 0.25f);
        return baseC;
    }

    static Color BehaviorColor(Unit u)
    {
        if (u.Mounted)
        {
            if (u.Cav == CavState.Withdraw || u.Squad is { Rallying: true }) return new Color(198, 114, 255); // purple: withdraw/rally
            if (u.Cav == CavState.Charge) return new Color(255, 188, 54); // amber: cavalry charge
        }
        if (u.Lunging || u.Squad is { BrokeRanks: true } or { Reckless: true }) return new Color(255, 122, 46); // orange: broke ranks / lunging
        if (u.Squad is { Plan: Plan.Flank or Plan.RollUp }) return new Color(242, 92, 232); // magenta: flanking / wrapping
        if (u.Squad is { Plan: Plan.Refuse or Plan.Reform or Plan.Regroup or Plan.Shelter }) return new Color(166, 142, 255); // violet: reform/refuse
        if (u.Action != UnitAction.None || u.Duel != null || u.Squad is { InContact: true }) return new Color(246, 78, 78); // red: melee contact
        if (u.ShotAt != null || u.Pull > 0.05f || u.Squad is { Skirmish: true }) return new Color(72, 228, 242); // cyan: shooting / skirmishing
        if (u.Squad is { Order: Order.Charge }) return new Color(255, 196, 68); // gold: charging
        if (u.Squad is { Formation: Formation.ShieldWall or Formation.Square }) return new Color(84, 164, 255); // steel blue: shield wall / square
        return new Color(96, 214, 124); // green: hold / advance in order
    }

    static Color HeatColor(float t)
    {
        if (t < 0.35f) return Color.Lerp(new Color(235, 58, 58), new Color(248, 178, 52), t / 0.35f);
        return Color.Lerp(new Color(248, 178, 52), new Color(86, 224, 126), (t - 0.35f) / 0.65f);
    }

    void DrawProjectiles()
    {
        foreach (var a in battle.Arrows)
        {
            if (a.Stuck >= 0) continue;
            var pos = new Vector2(a.Pos.X, a.Pos.Z);
            var vel = new Vector2(a.Vel.X, a.Vel.Z);
            var tail = vel.LengthSquared() > 1f ? pos - Vector2.Normalize(vel) * 2.2f : pos;
            Color c = a.Powder
                ? new Color(255, 226, 120, 240)
                : a.Shooter.Team == 0 ? new Color(156, 226, 255, 215) : new Color(255, 174, 134, 215);
            DrawLine(WorldToScreen(tail), WorldToScreen(pos), c, a.Powder ? 2.2f : 1.4f);
        }
        foreach (var e in battle.EngineShots)
        {
            if (e.Done) continue;
            var pos = WorldToScreen(new Vector2(e.Pos.X, e.Pos.Z));
            sb.Draw(discTex, pos, null, new Color(255, 206, 86, 240), 0, new Vector2(16, 16), 0.32f, SpriteEffects.None, 0);
        }
    }

    void DrawSquadLabels()
    {
        var vp = ViewportRect();
        foreach (var s in battle.Squads)
        {
            if (s.Alive <= 0) continue;
            var sc = WorldToScreen(s.Center);
            if (sc.X < vp.Left - 40 || sc.X > vp.Right + 40 || sc.Y < vp.Top - 20 || sc.Y > vp.Bottom + 20) continue;

            string tag = SquadShortTag(s);
            string info = $"{s.Alive}/{s.StartCount} {tag}";
            int tw = (int)PixelFont.WidthPixel(info, 1f);
            int bw = tw + 8;
            int bh = 16;
            int bx = (int)sc.X - bw / 2;
            int by = (int)sc.Y - (int)Math.Clamp(s.Radius * zoom * 0.55f, 12f, 34f) - bh;

            bool sel = s == selectedSquad || s == hoveredSquad;
            Color bg = sel ? new Color(18, 24, 34, 232) : new Color(14, 18, 24, 185);
            Color border = sel ? new Color(255, 218, 102, 240) : s.Team == 0 ? Team0Dim : Team1Dim;
            DrawBox(new Rectangle(bx, by, bw, bh), bg, border);
            font.DrawPixel(sb, info, new Vector2(bx + 4, by + 2), s.Team == 0 ? new Color(172, 218, 255) : new Color(255, 178, 174), 1f, true);

            // Mini morale bar along bottom of label
            float morale = AvgMorale(s) / 100f;
            sb.Draw(px, new Rectangle(bx + 2, by + bh - 4, bw - 4, 2), new Color(36, 40, 48));
            sb.Draw(px, new Rectangle(bx + 2, by + bh - 4, Math.Max(1, (int)((bw - 4) * morale)), 2), HeatColor(morale));
        }
    }

    static string SquadShortTag(Squad s)
    {
        if (s.Rallying) return "RALLY";
        if (s.BrokeRanks) return "BROKE";
        if (s.Plan != Plan.None) return s.Plan.ToString().ToUpperInvariant();
        if (s.Division != null) return s.Division.Stance.ToString().ToUpperInvariant();
        return s.Order.ToString().ToUpperInvariant();
    }

    void DrawSelectionHighlight()
    {
        if (selectedSquad is { Alive: > 0 } s)
        {
            var c = WorldToScreen(s.Center);
            float d = MathF.Max(18f, (s.Radius + 1.5f) * zoom * 2f);
            sb.Draw(ringTex, c, null, new Color(255, 224, 96, 200), 0, new Vector2(16, 16), d / 32f, SpriteEffects.None, 0);
        }
        if (selectedUnit is { Active: true } u)
        {
            var c = WorldToScreen(u.Pos);
            sb.Draw(ringTex, c, null, Color.White, 0, new Vector2(16, 16), 0.7f, SpriteEffects.None, 0);
        }
    }

    void DrawLine(Vector2 a, Vector2 b, Color c, float thickness)
    {
        var d = b - a;
        float len = d.Length();
        if (len < 0.5f) return;
        float ang = MathF.Atan2(d.Y, d.X);
        sb.Draw(px, a, null, c, ang, new Vector2(0f, 0.5f), new Vector2(len, thickness), SpriteEffects.None, 0);
    }

    void DrawArrow(Vector2 a, Vector2 b, Color c, float thickness)
    {
        var d = b - a;
        float len = d.Length();
        if (len < 3f) return;
        DrawLine(a, b, c, thickness);
        var dir = d / len;
        var perp = new Vector2(-dir.Y, dir.X);
        float head = Math.Clamp(thickness * 4.5f, 5f, 10f);
        DrawLine(b, b - dir * head + perp * (head * 0.55f), c, thickness);
        DrawLine(b, b - dir * head - perp * (head * 0.55f), c, thickness);
    }

    void DrawBox(Rectangle r, Color fill, Color border)
    {
        sb.Draw(px, r, fill);
        sb.Draw(px, new Rectangle(r.X, r.Y, r.Width, 1), border);
        sb.Draw(px, new Rectangle(r.X, r.Bottom - 1, r.Width, 1), border);
        sb.Draw(px, new Rectangle(r.X, r.Y, 1, r.Height), border);
        sb.Draw(px, new Rectangle(r.Right - 1, r.Y, 1, r.Height), border);
    }

    static float AvgMorale(Squad s)
    {
        float sum = 0; int n = 0;
        foreach (var u in s.Units) if (u.Active && !u.Routing) { sum += u.Morale; n++; }
        return n > 0 ? sum / n : 0;
    }
}

using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Ironfield;

/// Hud: man against man in the field view. The foe you are fighting and the men you have just hit get health bars that
/// show the bite taken, with the damage beside them (yours rises in red over your head); the foe also has a plain word on
/// what he is doing: winding up (and where to block), blocking, reeling (strike now) or spent. In single combat both fighters' health stand at the top. Drawing only.
sealed partial class Hud
{
    /// How long a hit stays on screen after the last blow, in battle seconds (the battle keeps blows a little longer).
    const float BlowShown = 1.8f;
    const int MaxFoeBars = 5;
    static readonly Color BiteTaken = new(255, 232, 140);

    /// What a man has taken in the blows still on screen: summed, so a flurry reads as one figure that climbs.
    (float Sum, float At, bool Fatal, string Tag) Taken(Unit t, bool onPlayer)
    {
        var taken = (Sum: 0f, At: -10f, Fatal: false, Tag: "");
        foreach (var b in B.Blows)
        {
            float age = B.Time - b.At;
            if (b.Target != t || b.OnPlayer != onPlayer || age < 0 || age > BlowShown || b.Amount < 0.5f) continue;
            taken = (MathF.Min(taken.Sum + b.Amount, t.Type.MaxHp), b.At, taken.Fatal || b.Fatal, b.Tag);
        }
        return taken;
    }

    /// A health bar thick enough to read at a glance: dark edge, what is left in colour, what was just taken in pale gold
    /// (white for the instant it lands).
    void HealthBar(Rectangle r, Unit u, float taken, float age, Color fill)
    {
        float max = MathF.Max(1f, u.Type.MaxHp);
        int left = (int)MathF.Ceiling(r.Width * Math.Clamp(u.Hp / max, 0, 1));
        int lost = Math.Min(r.Width - left, (int)MathF.Ceiling(r.Width * taken / max));
        int edge = Math.Max(2, U(2));
        Rect(new Rectangle(r.X - edge, r.Y - edge, r.Width + edge * 2, r.Height + edge * 2), Color.Black * 0.85f);
        Rect(new Rectangle(r.X, r.Y, r.Width, r.Height), new Color(46, 20, 20));
        Rect(new Rectangle(r.X, r.Y, left, r.Height), fill);
        if (lost > 0) Rect(new Rectangle(r.X + left, r.Y, lost, r.Height), age < 0.12f ? Color.White : BiteTaken);
    }

    /// Over the foe you are fighting and every man your blows have just found: his health bar with the bite taken out of it
    /// and the damage beside it. The foe you fight also has his name and what he is doing. Your own hurts rise in red.
    void FoeBars()
    {
        if (HudMode == FightHudMode.Minimal && !InfoMode && !B.Options.Duel) return;
        var foe = B.Player.Active ? Opponent() : null;
        var men = new List<Unit>();
        if (foe != null) men.Add(foe);
        for (int i = B.Blows.Count - 1; i >= 0 && men.Count < MaxFoeBars; i--)
        {
            var b = B.Blows[i];
            if (!b.OnPlayer && B.Time - b.At <= BlowShown && b.Amount >= 0.5f && !men.Contains(b.Target)) men.Add(b.Target);
        }
        var drawn = new List<Rectangle>();
        foreach (var u in men) FoeBar(u, u == foe, drawn);
        HurtNumber();
    }

    bool OverHead(Unit u, float headY, out Point at)
    {
        var v = new Viewport(0, 0, W, H).Project(new Vector3(u.Pos.X, B.Terrain.Height(u.Pos) + headY, u.Pos.Y), Proj, View, Matrix.Identity);
        at = new Point((int)v.X, (int)v.Y);
        return v.Z is > 0 and < 1 && at.X > U(60) && at.X < W - U(60) && at.Y > U(48) && at.Y < H - U(120);
    }

    void FoeBar(Unit u, bool opponent, List<Rectangle> drawn)
    {
        float headY = (FirstPerson ? (u.Mounted ? 2.55f : 1.75f) : (u.Mounted ? 2.85f : 2.02f)) * Physique.DrawnSize(u, Variety.Of(u));
        if (!OverHead(u, headY, out var at)) return;
        bool elite = u.IsLeader || u.Hero;
        int bw = U(opponent ? (elite ? 100 : 84) : 56), bh = U(opponent ? 10 : 7);
        var bar = new Rectangle(at.X - bw / 2, at.Y, bw, bh);
        var room = new Rectangle(bar.X, bar.Y, bar.Width + U(48), bar.Height); // the number stands beside it
        for (int i = 0; i < drawn.Count; i++) // men stand close: lift a bar clear of the ones already up
            if (drawn[i].Intersects(room)) { bar.Y = room.Y = drawn[i].Y - bh - U(10); i = -1; }
        drawn.Add(room);

        var taken = Taken(u, false);
        float age = B.Time - taken.At;
        HealthBar(bar, u, taken.Sum, age, Foe);
        if (elite) Frame(new Rectangle(bar.X - U(2), bar.Y - U(2), bar.Width + U(4), bar.Height + U(4)), Kit.Gilt, U(1));

        if (taken.Sum > 0 && Settings.Current.DamageNumbers)
        {
            float fade = age < BlowShown - 0.35f ? 1 : MathF.Max(0, (BlowShown - age) / 0.35f);
            int scale = taken.Fatal || taken.Sum >= u.Type.MaxHp * 0.4f ? 3 : 2;
            if (age < 0.1f) scale++; // the pop as it lands
            string num = $"{taken.Sum:0}";
            var col = taken.Fatal ? Orange : Color.White;
            Shadowed(num, bar.Right + U(7) + TW(num, scale) / 2f, bar.Center.Y - scale * U(4), col * fade, scale, fade);
            string note = taken.Fatal ? "FELLED" : taken.Tag;
            if (note != "") Shadowed(note, bar.Right + U(7) + TW(note, 1) / 2f, bar.Center.Y + scale * U(4), (taken.Fatal ? Orange : Gold) * fade, 1, fade);
        }

        if (!opponent) return;
        string name = (Battle.NameOf(u) is { Length: > 0 } n ? n : u.Type.Name).ToUpperInvariant();
        Shadowed(name, bar.Center.X, bar.Y - U(14), elite ? Gold : Kit.Parchment, 1, 1);
        if (!u.Active) return;
        var (word, wordCol) = Intent(u);
        if (word != "") Shadowed(word, bar.Center.X, bar.Bottom + U(5), wordCol, 1, 1);
    }

    /// What you have just taken, rising red over your own head. In first person the marks and the vitals carry it.
    void HurtNumber()
    {
        var p = B.Player;
        if (FirstPerson || !Settings.Current.DamageNumbers) return;
        var taken = Taken(p, true);
        if (taken.Sum <= 0 || !OverHead(p, p.Mounted ? 2.9f : 2.1f, out var at)) return;
        float age = B.Time - taken.At;
        float fade = age < BlowShown - 0.35f ? 1 : MathF.Max(0, (BlowShown - age) / 0.35f);
        Shadowed($"-{taken.Sum:0}", at.X - U(64), at.Y - age * U(14), Bad * fade, age < 0.1f ? 4 : 3, fade);
    }

    /// Centred text with a dark edge so it reads over sky, grass and men alike.
    void Shadowed(string s, float cx, float y, Color c, int scale, float fade)
    {
        int o = Math.Max(1, U(scale >= 3 ? 2 : 1));
        TextC(s, cx + o, y + o, Color.Black * (0.8f * fade), scale);
        TextC(s, cx, y, c, scale);
    }

    /// The man you are fighting: in single combat the champion; else the last man you struck while he is close, else the
    /// nearest foe in front of you or coming for you, within a few paces.
    Unit? Opponent()
    {
        var p = B.Player;

        int duelFoes = B.Options.Duel ? B.Units.Count(u => u.Active && u.Team != p.Team) : 0;
        if (B.Options.Duel && duelFoes <= 1 && B.EnemyCaptain.Active) return B.EnemyCaptain;
        for (int i = B.Blows.Count - 1; i >= 0; i--)
        {
            var b = B.Blows[i];
            if (!b.OnPlayer && b.Target.Active && b.Target.Team != p.Team && B.Time - b.At < 3 && Vector2.DistanceSquared(b.Target.Pos, p.Pos) < 36) return b.Target;
        }
        Unit? best = null;
        float bestScore = float.MaxValue;
        float maxRange = B.Options.Duel ? 18f : 5f;
        foreach (var u in B.Units)
        {
            if (!u.Active || u.Team == p.Team || u.Routing) continue;
            var to = u.Pos - p.Pos;
            float d = to.Length();
            if (d > maxRange || d < 1e-3f) continue;
            float score = d - (u.Target == p ? 2 : 0) - (Vector2.Dot(to / d, p.Dir) > 0.5f ? 1 : 0);
            if (score < bestScore) { bestScore = score; best = u; }
        }
        return best;
    }

    /// CR6: 4-chevron directional combat reticle around centre screen + compact melee stamina/posture bar.
    /// Gilt = your active attack/guard direction; flashing crimson = incoming enemy swing to block/parry; bright gold pulse = riposte/chamber window.
    void CombatReticle(int cx, int cy)
    {
        var p = B.Player;
        bool ripostePulse = B.Riposting || (B.Time - p.ClashedAt < 0.35f);
        float pulse = 0.65f + 0.35f * MathF.Sin(B.Time * 22f);

        bool hiCon = Settings.Current.HighContrastMark;
        // Centre dot (bright gold during riposte/chamber window) + brief hitmarker X on hit/kill/parry.
        Rect(new Rectangle(cx - U(2), cy - U(2), U(5), U(5)), Color.Black * (hiCon ? 0.85f : 0.55f)); // its dark edge
        Rect(new Rectangle(cx - U(1), cy - U(1), U(3), U(3)), ripostePulse ? Gold : Color.White * 0.9f);
        float hitAge = B.Time - B.PlayerHit.At;
        bool isKill = B.Blows.Count > 0 && B.Blows[^1] is { OnPlayer: false, Fatal: true } fb && B.Time - fb.At < 0.28f;
        float hitDur = isKill ? 0.26f : 0.16f;
        if (hitAge >= 0 && hitAge < hitDur)
        {
            var ht = B.PlayerHit.Text;
            bool isSpecial = ht.StartsWith("PARRY") || ht.StartsWith("CHAMBER") || ht.Contains("GUARD BREAK");
            bool isDmg = ht.Contains("DMG") || ht.Contains("KILL");
            if (isKill || isSpecial || isDmg)
            {
                float hf = 1f - hitAge / hitDur;
                var hc = (isKill ? Foe : isSpecial ? Gold : Color.White) * hf;
                float g0 = U(isKill ? 6 : 5), g1 = U(isKill ? 15 : 11);
                float lw = U(isKill ? 3 : 2);
                Line(new Vector2(cx - g1, cy - g1), new Vector2(cx - g0, cy - g0), hc, lw);
                Line(new Vector2(cx + g1, cy - g1), new Vector2(cx + g0, cy - g0), hc, lw);
                Line(new Vector2(cx - g1, cy + g1), new Vector2(cx - g0, cy + g0), hc, lw);
                Line(new Vector2(cx + g1, cy + g1), new Vector2(cx + g0, cy + g0), hc, lw);
                if (isKill)
                {
                    // Outer gilt diamond accent on fatal blows.
                    var gc = Gold * (hf * 0.9f);
                    float d0 = U(16), d1 = U(20);
                    Line(new Vector2(cx - d1, cy - d1), new Vector2(cx - d0, cy - d0), gc, U(2));
                    Line(new Vector2(cx + d1, cy - d1), new Vector2(cx + d0, cy - d0), gc, U(2));
                    Line(new Vector2(cx - d1, cy + d1), new Vector2(cx - d0, cy + d0), gc, U(2));
                    Line(new Vector2(cx + d1, cy + d1), new Vector2(cx + d0, cy + d0), gc, U(2));
                }
            }
        }

        var incoming = new bool[4];
        bool foeNear = B.Options.Duel;
        foreach (var u in B.Units)
        {
            if (!u.Active || u.Team == p.Team || u.Routing) continue;
            float d2 = Vector2.DistanceSquared(u.Pos, p.Pos);
            if (d2 < 36f) foeNear = true;
            if (d2 < 20f && u.Action is UnitAction.Windup or UnitAction.Active && (u.Target == p || d2 < 9f))
                incoming[(int)Dirs.Mirror(u.Swing)] = true;
        }

        bool minimal = HudMode == FightHudMode.Minimal && !InfoMode;
        bool spearOutOfArc = Battle.IsMountedSpear(p) && !p.Couched && !B.PlayerInMountedArc;
        float rad = U(21), len = U(8);
        var activeDir = p.Action == UnitAction.Block ? p.GuardDir : p.Charging || p.Action is UnitAction.Windup or UnitAction.Active ? p.Swing : Aim;
        for (int i = 0; i < 4; i++)
        {
            var d = (AttackDir)i;
            var dir = d switch { AttackDir.Overhead => -Vector2.UnitY, AttackDir.Thrust => Vector2.UnitY, AttackDir.Left => -Vector2.UnitX, _ => Vector2.UnitX };
            var side = new Vector2(-dir.Y, dir.X);
            bool isInc = incoming[i];
            bool isMine = d == activeDir;
            if (minimal && !isInc && !(isMine && (p.Action is UnitAction.Block or UnitAction.Windup or UnitAction.Active || p.Charging))) continue;
            float extra = isInc ? U(2) * pulse : isMine ? U(1) : 0;
            var tip = new Vector2(cx, cy) + dir * (rad + len + extra);
            var col = ripostePulse && isMine ? Color.Lerp(Gold, Color.White, pulse * 0.55f)
                : isInc ? Color.Lerp(Foe, new Color(255, 110, 90), pulse)
                : spearOutOfArc && isMine && p.Action != UnitAction.Block ? Bad * 0.6f
                : isMine ? (p.Action == UnitAction.Block ? Kit.Gilt : Gold)
                : Color.White * (hiCon ? 0.7f : 0.28f);
            float w = isInc ? U(3.5f) : isMine ? U(3f) : U(hiCon ? 2.4f : 1.8f);
            // A dark outline under every chevron so it reads over bright sky and snow and over pale faces alike: heavy under the active
            // and incoming ones, a subtle one under the idle ones (heavier with the high-contrast mark).
            float edge = isInc || isMine ? 0.65f : hiCon ? 0.8f : 0.4f;
            Line(tip, tip - dir * len + side * len, Color.Black * edge, w + U(hiCon ? 2.4f : 1.6f));
            Line(tip, tip - dir * len - side * len, Color.Black * edge, w + U(hiCon ? 2.4f : 1.6f));
            Line(tip, tip - dir * len + side * len, col, w);
            Line(tip, tip - dir * len - side * len, col, w);
            if (isInc)
            {
                // A second, pale chevron beyond the first: a blow coming is a pair of strokes, the active guard or swing one, so the two
                // differ in shape as well as colour (and stay apart in greyscale).
                var tip2 = tip + dir * U(6);
                Line(tip2, tip2 - dir * len + side * len, Color.Black * 0.65f, U(4f));
                Line(tip2, tip2 - dir * len - side * len, Color.Black * 0.65f, U(4f));
                Line(tip2, tip2 - dir * len + side * len, Color.White * (0.55f + 0.4f * pulse), U(2.4f));
                Line(tip2, tip2 - dir * len - side * len, Color.White * (0.55f + 0.4f * pulse), U(2.4f));
            }
        }

        // Melee swing charge bar + compact Stamina / Posture bar beneath the reticle.
        int barY = cy + U(34);
        if (p.Charging && p.Charge > 0.02f)
        {
            int bw = U(52), bh = U(3), bx = cx - bw / 2;
            Rect(new Rectangle(bx - U(1), barY - U(1), bw + U(2), bh + U(2)), Color.Black * 0.65f);
            Bar(new Rectangle(bx, barY, bw, bh), Math.Clamp(p.Charge, 0f, 1f), p.Charge >= 0.85f ? Gold : Color.White * 0.9f);
            barY += U(6);
        }
        if ((!minimal && (foeNear || p.Stamina < 99.5f)) || (minimal && p.Stamina < 25f))
        {
            int bw = U(52), bh = U(4), bx = cx - bw / 2;
            float frac = Math.Clamp(p.Stamina / 100f, 0f, 1f);
            var barCol = frac < 0.25f ? Bad : frac < 0.5f ? Warn : Ok;
            Rect(new Rectangle(bx - U(1), barY - U(1), bw + U(2), bh + U(2)), Color.Black * 0.65f);
            Bar(new Rectangle(bx, barY, bw, bh), frac, barCol);
            barY += bh + U(6);
        }
        if (Battle.IsMountedSpear(p)) MountedArcGauge(cx, barY + U(2));
    }

    /// Dynamic ranged reticle: 4-tick spread cross that tightens as you draw, glows gold in the bow sweet spot,
    /// includes a subtle drop tick for long shots, and displays crossbow/bow reload state.
    /// Custom medieval archery sight: converging bow-tension prongs (reflecting Arms + Bowcraft + movement accuracy),
    /// graduated 3-range ballistic drop ladder, gold sweet-spot flash, and crisp draw/reload gauge.
    void RangedReticle(int cx, int cy)
    {
        var p = B.Player;
        var kind = Look.GripOf(p.Type.Look.Weapon);
        bool isCrossbow = kind == Grip.Crossbow;
        bool sweetBow = !isCrossbow && p.Charging && p.Charge is >= 0.78f and <= 0.96f;
        bool overdrawn = !isCrossbow && p.Charging && p.Charge > 0.96f;
        bool reloading = p.Cooldown > 0.05f;
        bool empty = p.Ammo <= 0;
        int px = Math.Max(1, U(1));

        // Skill & movement tighten or widen the sight aperture to match real shot dispersion.
        float skillTight = (1f - 0.25f * B.BowEdge) * (1f - 0.22f * B.ArmsEdge);
        float moveBloom = p.Mounted ? MathF.Min(1.6f, 1f + 0.08f * MathF.Abs(p.Speed)) : (p.Vel.LengthSquared() > 1f ? 1.25f : 1f);
        float baseGap = empty ? U(20)
            : reloading ? U(22)
            : p.Charging ? MathHelper.Lerp(isCrossbow ? U(14) : U(30), isCrossbow ? U(5) : (sweetBow ? U(4.5f) : U(6.5f)), Ease.Out(p.Charge))
            : (isCrossbow ? U(14) : U(24));
        float spreadGap = Math.Clamp(baseGap * skillTight * moveBloom, U(4), U(36));

        bool outOfArc = Battle.IsMountedArchery(p) && !B.PlayerInMountedArc;
        Color col = empty ? Bad
            : outOfArc ? Bad * 0.72f
            : reloading ? Dim
            : sweetBow ? Gold
            : overdrawn ? Color.Lerp(Gold, Warn, 0.55f)
            : p.Charging ? Color.Lerp(Kit.Parchment, Gold, p.Charge * 0.65f)
            : Kit.Parchment * 0.9f;

        bool hiCon = Settings.Current.HighContrastMark;
        void SightLine(Vector2 a, Vector2 b, Color c, float thick)
        {
            if (hiCon) Line(a, b, Color.White * 0.4f, thick + Math.Max(3.4f, U(3.8f))); // a pale halo outside the dark edge: it reads on dark ground too
            Line(a, b, Color.Black * (hiCon ? 0.9f : 0.78f), thick + Math.Max(1.5f, U(1.8f)));
            Line(a, b, c, thick);
        }

        // 1. Center aiming pip (outlined dot; X mark when outside the mounted firing arc)
        int dot = Math.Max(2, U(2.5f));
        Rect(new Rectangle(cx - dot / 2 - px, cy - dot / 2 - px, dot + px * 2, dot + px * 2), Color.Black * 0.85f);
        Rect(new Rectangle(cx - dot / 2, cy - dot / 2, dot, dot), col);
        if (outOfArc)
        {
            float xr = Math.Max(3f, U(5f));
            SightLine(new Vector2(cx - xr, cy - xr), new Vector2(cx + xr, cy + xr), Bad, Math.Max(1.4f, U(1.6f)));
            SightLine(new Vector2(cx + xr, cy - xr), new Vector2(cx - xr, cy + xr), Bad, Math.Max(1.4f, U(1.6f)));
        }

        // 2. Converging curved-style archery bracket prongs (left, right, top) + subtle wing hooks
        float prongLen = Math.Max(4f, U(isCrossbow ? 8f : 9f));
        float thick = Math.Max(1.4f, U(sweetBow ? 2.2f : 1.7f) + (hiCon ? U(0.5f) : 0));
        var cPos = new Vector2(cx, cy);
        // Left & right sight prongs with subtle inward archery hooks
        foreach (float s in new[] { -1f, 1f })
        {
            var inner = cPos + new Vector2(s * spreadGap, 0);
            var outer = cPos + new Vector2(s * (spreadGap + prongLen), 0);
            SightLine(inner, outer, col, thick);
            if (!isCrossbow)
            {
                float hook = Math.Max(2.5f, U(3.5f));
                SightLine(outer, outer + new Vector2(-s * hook * 0.45f, -hook), col * 0.9f, Math.Max(1.2f, thick * 0.8f));
                SightLine(outer, outer + new Vector2(-s * hook * 0.45f, hook), col * 0.9f, Math.Max(1.2f, thick * 0.8f));
            }
        }
        // Top vertical sight post
        SightLine(cPos + new Vector2(0, -spreadGap), cPos + new Vector2(0, -(spreadGap + prongLen * 0.85f)), col, thick);

        // 3. Graduated 3-range ballistic drop ladder below center (tighter for flat-shooting crossbows)
        if (!empty && !reloading)
        {
            float dropScale = isCrossbow ? 0.65f : Weapons.Of(p.Type.Look.Weapon).Has("longbow") ? 0.85f : 1.0f;
            float ladderStart = MathF.Max(spreadGap, U(8));
            SightLine(cPos + new Vector2(0, ladderStart), cPos + new Vector2(0, ladderStart + U(24 * dropScale)), col * 0.55f, Math.Max(1f, U(1.1f)));
            int[] offs = { (int)U(10 * dropScale), (int)U(20 * dropScale), (int)U(32 * dropScale) };
            int[] halfW = { Math.Max(4, U(6)), Math.Max(3, U(4.5f)), Math.Max(2, U(3)) };
            for (int i = 0; i < 3; i++)
            {
                int ty = cy + offs[i];
                if (ty < cy + spreadGap - U(1)) continue;
                int hw = halfW[i];
                Rect(new Rectangle(cx - hw - px, ty - px, hw * 2 + px * 2, px * 3), Color.Black * 0.65f);
                Rect(new Rectangle(cx - hw, ty, hw * 2, px), col * (0.85f - i * 0.18f));
            }
        }

        // 4. Crisp draw-tension / reload bar below the drop ladder
        int bw = U(62), bh = Math.Max(4, U(5)), bx = cx - bw / 2, by = cy + U(42);
        if (empty)
            Shadowed("NO AMMO", cx, by - U(2), Bad, 1, 1);
        else if (reloading)
        {
            float maxCd = isCrossbow ? MathF.Max(0.9f, 1.35f * p.Type.Reload) : MathF.Max(0.3f, 0.30f + (p.Type.Reload - 1f) * 1.1f);
            float prog = 1f - Math.Clamp(p.Cooldown / maxCd, 0f, 1f);
            Rect(new Rectangle(bx - px, by - px, bw + px * 2, bh + px * 2), Color.Black * 0.78f);
            Bar(new Rectangle(bx, by, bw, bh), prog, Dim);
            Shadowed(isCrossbow ? "SPANNING" : "NOCKING", cx, by + bh + U(4), Dim, 1, 1);
        }
        else if (p.Charging)
        {
            Rect(new Rectangle(bx - px, by - px, bw + px * 2, bh + px * 2), Color.Black * 0.78f);
            if (!isCrossbow)
            {
                // Highlight the sweet-spot zone (78%..96%) directly inside the trough
                int s0 = bx + (int)(bw * 0.78f), s1 = bx + (int)(bw * 0.96f);
                Rect(new Rectangle(s0, by, Math.Max(2, s1 - s0), bh), Gold * 0.28f);
            }
            Bar(new Rectangle(bx, by, bw, bh), p.Charge, sweetBow ? Gold : overdrawn ? Warn : Kit.Parchment * 0.92f);
            if (!isCrossbow)
            {
                int s0 = bx + (int)(bw * 0.78f), s1 = bx + (int)(bw * 0.96f);
                Rect(new Rectangle(s0, by - U(2), px, bh + U(4)), Gold);
                Rect(new Rectangle(s1, by - U(2), px, bh + U(4)), Gold);
                if (sweetBow) Shadowed("SWEET SPOT", cx, by + bh + U(4), Gold, 1, 1);
            }
        }
        else if (p.Ammo <= 5)
        {
            Shadowed($"{p.Ammo} LEFT", cx, by - U(1), Warn, 1, 1);
        }
        if (Battle.IsMountedArchery(p)) MountedArcGauge(cx, by + bh + U(sweetBow || reloading ? 22 : 12));
    }

    /// Compact horizontal saddle-arc compass beneath the reticle for mounted archery and spear/lance work:
    /// shows the horse's nose at center, the valid firing/thrusting angle band, and the live mouse-aim pip.
    void MountedArcGauge(int cx, int y)
    {
        var p = B.Player;
        var (minArc, maxArc) = Battle.MountedArc(p);
        float rel = MathHelper.WrapAngle(CamYaw - p.Heading);
        bool inArc = rel >= minArc && rel <= maxArc;
        int px = Math.Max(1, U(1));
        int bw = U(76), bh = Math.Max(4, U(5)), bx = cx - bw / 2;
        int XOf(float rad) => bx + (int)MathF.Round((Math.Clamp(rad, -MathF.PI, MathF.PI) / MathF.PI * 0.5f + 0.5f) * bw);

        // Dark trough
        Rect(new Rectangle(bx - px, y - px, bw + px * 2, bh + px * 2), Color.Black * 0.80f);
        Rect(new Rectangle(bx, y, bw, bh), new Color(18, 20, 26) * 0.88f);

        // Valid saddle arc band + crisp boundary ticks
        int x0 = XOf(minArc), x1 = XOf(maxArc);
        Color bandCol = p.Couched ? Gold * 0.55f : inArc ? Kit.Gilt * 0.45f : Kit.Gilt * 0.24f;
        Rect(new Rectangle(x0, y, Math.Max(2, x1 - x0), bh), bandCol);
        Rect(new Rectangle(x0, y - px, px, bh + px * 2), Kit.Gilt * 0.85f);
        Rect(new Rectangle(x1 - px, y - px, px, bh + px * 2), Kit.Gilt * 0.85f);

        // Horse nose center tick (0°)
        Rect(new Rectangle(cx - px / 2, y - px * 2, Math.Max(1, px), bh + px * 4), Color.White * 0.65f);

        // Live mouse aim pip
        int ax = Math.Clamp(XOf(rel), bx + px, bx + bw - px);
        int pw = Math.Max(2, U(2.5f));
        Color pipCol = !inArc ? Bad : p.Couched ? Gold : Kit.Parchment;
        Rect(new Rectangle(ax - pw / 2 - px, y - px * 2, pw + px * 2, bh + px * 4), Color.Black * 0.85f);
        Rect(new Rectangle(ax - pw / 2, y - px, pw, bh + px * 2), pipCol);

        if (!inArc && !p.Couched)
            Shadowed("OUT OF ARC", cx, y + bh + U(5), Bad, 1, 1);
    }

    /// What he is doing, in a crisp word you can act on (direction is shown on the 4-chevron reticle; CR6).
    (string Text, Color Col) Intent(Unit u)
    {
        if (u.Action == UnitAction.Stagger) return (u.GuardBroken ? "GUARD BROKEN!" : "STAGGERED", Gold);
        if (u.Action is UnitAction.Windup or UnitAction.Active && u.Target == B.Player) return (u.Action == UnitAction.Active ? "STRIKING" : "WINDING UP", Foe);
        if (u.Action == UnitAction.Block) return (u.GuardDir switch { AttackDir.Overhead => "GUARD HIGH", AttackDir.Thrust => "GUARD LOW", AttackDir.Left => "GUARD LEFT", _ => "GUARD RIGHT" }, Dim);
        if (u.Action == UnitAction.Recover) return ("OPEN", Ok);
        if (u.Stamina < 25) return ("SPENT", Ok);
        return ("", Dim);
    }

    /// Single combat: both fighters' health at the top in a forged-brass plate, yours on the left, his on the right, with names and numbers.
    void DuelBars()
    {
        if (!B.Options.Duel) return;
        int bw = U(220), y = U(82), gap = U(24);
        var mine = new Rectangle(W / 2 - gap / 2 - bw, y, bw, U(13));
        var his = new Rectangle(W / 2 + gap / 2, y, bw, U(13));
        var plate = new Rectangle(mine.X - U(10), y - U(20), bw * 2 + gap + U(20), U(42));
        var chrome = UiChrome.For(sb.GraphicsDevice);
        int cb = Math.Max(4, U(6));
        chrome.Draw9(sb, plate, UiChrome.PlateFill, 10, cb, Color.White * 0.94f);
        chrome.Draw9(sb, plate, UiChrome.PlateFrame, 10, cb, Kit.Gilt * 0.9f);
        int myAlive = B.Units.Count(u => u.Active && u.Team == 0);
        int foeAlive = B.Units.Count(u => u.Active && u.Team == 1);
        string title = B.Units.Count <= 2 ? "SINGLE COMBAT" : $"DUEL  {myAlive}V{foeAlive}";
        TextC(title, W / 2f, y - U(15), Gold, 1);
        var foe = Opponent() ?? (B.EnemyCaptain.Active ? B.EnemyCaptain : B.Units.FirstOrDefault(u => u.Active && u.Team == 1) ?? B.EnemyCaptain);
        Fighter(mine, B.Player, false);
        Fighter(his, foe, true);
    }

    void Fighter(Rectangle r, Unit u, bool foe)
    {
        string name = (Battle.NameOf(u) is { Length: > 0 } n ? n : u.Type.Name).ToUpperInvariant();
        if (foe) TextR(Fit(name, r.Width - U(40)), r.Right, r.Y - U(11), Kit.Parchment, 1);
        else Text(Fit(name, r.Width - U(40)), r.X, r.Y - U(11), Kit.Parchment, 1);
        float f = Math.Clamp(u.Hp / MathF.Max(1f, u.Type.MaxHp), 0, 1);
        Bar(r, f, foe ? Foe : SideArms(0).Ui, HashCode.Combine(0x0d1, foe ? 1 : 0, u.Index));
        string hp = $"{MathF.Max(0, u.Hp):0}";
        if (foe) ShadowL(hp, r.X + U(4), r.Y + U(3), Kit.Parchment, 1);
        else ShadowR(hp, r.Right - U(4), r.Y + U(3), Kit.Parchment, 1);
    }
}

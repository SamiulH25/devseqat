using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace Ironfield;

/// BattleScreen: the hands of a clip script in the fight (Clip.cs `bot`). It plays the captain through the same keys and
/// buttons a player has: turns the view to a foe, walks up, swings from alternating sides, blocks the blow it reads.
/// Words: `foot`, `ride`, `bow`, `hardy` (his wounds are kept off: staging), `track:clash|horse|mage|captain|beast` (the command camera follows), `blade`.
partial class BattleScreen
{
    Unit? botFoe;
    float botSwing, botRest, botGuard, botTurn;
    int botSide;
    Vector2 botAt;
    static readonly AttackDir[] BotSwings = { AttackDir.Left, AttackDir.Right, AttackDir.Overhead, AttackDir.Left, AttackDir.Overhead, AttackDir.Right };

    internal void Bot(List<string> words)
    {
        var p = battle.Player;
        if (words.Contains("hardy")) { p.Hp = MathF.Max(p.Hp, p.Type.MaxHp * 0.55f); p.Stamina = MathF.Max(p.Stamina, 45); if (p.Mounted) p.HorseHp = MathF.Max(p.HorseHp, 60); }
        if (words.Contains("calm")) foreach (var u in battle.Units) if (u.Team == 0 && u.Active) u.Morale = MathF.Max(u.Morale, 60);
        foreach (var w in words) if (w.StartsWith("track:")) BotTrack(w[6..]);
        if (command || deploying || !p.Active) return;
        void Hold(Keys k, bool on) { if (on) Clip.Held.Add(k); else Clip.Held.Remove(k); }
        if (words.Contains("blade")) Hold(Keys.LeftAlt, true);
        if (words.Contains("foot")) BotFoot(p, Hold);
        else if (words.Contains("ride")) BotRide(p, Hold);
        else if (words.Contains("bow")) BotBow(p);
    }

    Unit? BotPick(Unit p, float keep)
    {
        if (botFoe is { Active: true } f && !f.Routing && Vector2.Distance(f.Pos, p.Pos) < keep && Clip.Now % 2.5f > Clip.Dt) return f;
        Unit? best = null; float score = float.MaxValue;
        foreach (var u in battle.Units)
        {
            if (!u.Active || u.Team == p.Team || u.Altitude > 2) continue;
            var d = u.Pos - p.Pos;
            float off = MathF.Abs(MathHelper.WrapAngle(MathF.Atan2(d.Y, d.X) - yaw));
            float s = d.Length() * (1 + off * 0.45f) + (u.Routing ? 14 : 0) + (u.Target == p ? -0.6f : 0);
            if (s < score) { score = s; best = u; }
        }
        return best;
    }

    void BotLook(Vector2 at, float rate, float tilt)
    {
        var d = at - battle.Player.Pos;
        float off = MathHelper.WrapAngle(MathF.Atan2(d.Y, d.X) - yaw);
        // A hand on a mouse: the turn speeds up and slows down, it never snaps.
        botTurn += (Math.Clamp(off * rate, -5.5f, 5.5f) - botTurn) * 0.22f;
        yaw += botTurn * Clip.Dt;
        pitch += (tilt - pitch) * 0.06f;
    }

    void BotFoot(Unit p, Action<Keys, bool> hold)
    {
        botFoe = BotPick(p, 5);
        if (botFoe is not Unit foe) { hold(Keys.W, false); return; }
        float dist = Vector2.Distance(foe.Pos, p.Pos), reach = p.Type.Reach * 0.85f + 0.2f;
        BotLook(foe.Pos, 7, 0.13f);
        bool closing = dist > reach;
        hold(Keys.W, closing);
        hold(Keys.LeftShift, dist > 7 && battle.Time > 1);
        hold(Keys.S, dist < 0.9f);
        bool circle = dist < 4 && (int)(Clip.Now / 1.7f) % 2 == 0;
        hold(Keys.A, dist < 4 && !circle && !closing); hold(Keys.D, circle && !closing);

        // A blow coming at him: the guard goes up on its side, late enough to parry.
        Unit? threat = null;
        foreach (var u in battle.Units)
            if (u.Active && u.Team != p.Team && u.Target == p && u.Action == UnitAction.Windup && u.ActionTimer < 0.22f && Vector2.Distance(u.Pos, p.Pos) < u.Type.Reach + 1.2f) { threat = u; break; }
        if (botSide % 3 != 0) threat = null; // he presses two blows in three
        bool mid = p.Action is UnitAction.Windup or UnitAction.Active;
        if (threat != null && !mid && botRest > 0) { botGuard = 0.28f; aimDir = Dirs.Mirror(threat.Swing); BotLook(threat.Pos, 5, 0.13f); }
        botGuard -= Clip.Dt;
        Clip.Rmb = botGuard > 0 && !mid;
        if (Clip.Rmb) { Clip.Lmb = false; botSwing = 0; return; }

        botRest -= Clip.Dt;
        if (botSwing > 0)
        {
            botSwing -= Clip.Dt;
            Clip.Lmb = botSwing > 0;
            if (botSwing <= 0) botRest = 0.22f;
        }
        else if (botRest <= 0 && dist < reach + 1.1f && !mid)
        {
            aimDir = BotSwings[botSide++ % BotSwings.Length];
            botSwing = botSide % 4 == 0 ? 0.6f : 0.18f; // now and then a heavy one
            Clip.Lmb = true;
        }
        else Clip.Lmb = false;
    }

    void BotRide(Unit p, Action<Keys, bool> hold)
    {
        botFoe = BotPick(p, 60);
        if (botFoe is not Unit foe || !p.Mounted) { if (!p.Mounted) BotFoot(p, hold); return; }
        var d = foe.Pos - p.Pos;
        float dist = d.Length();
        // Ride to pass on the foe's left, so he comes by on the sword side.
        var side = new Vector2(d.Y, -d.X) / MathF.Max(dist, 0.1f);
        var line = dist > 3 ? d + side * 1.3f : p.HeadingDir;
        float turn = MathHelper.WrapAngle(MathF.Atan2(line.Y, line.X) - p.Heading);
        hold(Keys.W, true); hold(Keys.LeftShift, true);
        hold(Keys.D, turn > 0.06f); hold(Keys.A, turn < -0.06f);
        BotLook(p.Pos + Vector2.Lerp(p.HeadingDir, d / MathF.Max(dist, 0.1f), dist < 12 ? 0.45f : 0.75f) * 10, 4.5f, 0.15f);
        botRest -= Clip.Dt;
        if (botSwing > 0) { botSwing -= Clip.Dt; if (botSwing <= 0) botRest = 0.25f; }
        else if (botRest <= 0 && dist < 4.2f + MathF.Abs(p.Speed) * 0.22f)
        {
            float off = MathHelper.WrapAngle(MathF.Atan2(d.Y, d.X) - yaw);
            aimDir = off > 0 ? AttackDir.Right : AttackDir.Left;
            botSwing = 0.2f;
        }
        Clip.Lmb = botSwing > 0;
    }

    void BotBow(Unit p)
    {
        botFoe = BotPick(p, 90);
        if (botFoe is not Unit foe) return;
        float dist = Vector2.Distance(foe.Pos, p.Pos);
        BotLook(foe.Pos + foe.Vel * (dist / 45f), 4, 0.05f - dist * 0.0016f);
        botRest -= Clip.Dt;
        if (botSwing > 0) { botSwing -= Clip.Dt; Clip.Lmb = botSwing > 0; if (botSwing <= 0) botRest = 0.5f; }
        else if (botRest <= 0) { botSwing = 0.95f; Clip.Lmb = true; }
    }

    /// Where the fighting is thickest.
    Vector2 BotClash(Vector2 near)
    {
        var men = battle.Units.Where(u => u.Active && !u.Routing && u.EnemyDist < 3).ToList();
        var foot = men.Where(u => !u.Mounted).ToList();
        if (foot.Count >= 24) men = foot;
        if (men.Count == 0) return (battle.Centroid(0) + battle.Centroid(1)) / 2;
        var core = men.OrderByDescending(u => Math.Min(men.Count(o => o.Team == 0 && Vector2.DistanceSquared(o.Pos, u.Pos) < 100), men.Count(o => o.Team == 1 && Vector2.DistanceSquared(o.Pos, u.Pos) < 100)) - Vector2.Distance(u.Pos, near) * 0.15f).First();
        return men.Where(o => Vector2.DistanceSquared(o.Pos, core.Pos) < 100).Aggregate(Vector2.Zero, (s, u) => s + u.Pos) / men.Count(o => Vector2.DistanceSquared(o.Pos, core.Pos) < 100);
    }

    Vector2 BotMiddle(string what)
    {
        IEnumerable<Unit> men = what switch
        {
            "horse" => battle.Squads.Where(s => s.Team == 0 && s.Cavalry && s.Alive > 0).OrderByDescending(s => s.Alive).Take(1).SelectMany(s => s.Units),
            "foehorse" => battle.Squads.Where(s => s.Team == 1 && s.Cavalry && s.Alive > 0).OrderByDescending(s => s.Alive).Take(1).SelectMany(s => s.Units),
            "mage" => battle.Units.Where(u => u.Team == 0 && u.Type.Class == UnitClass.Caster),
            "bows" => battle.Squads.Where(s => s.Team == 0 && s.Alive > 0 && s.Units[0].Type.Ammo > 0 && !s.Cavalry).OrderByDescending(s => s.Alive).Take(1).SelectMany(s => s.Units),
            "beast" => battle.Units.Where(u => u.Team == 1 && u.Type.Huge).OrderBy(u => u.EnemyDist).Take(1),
            "wall" => battle.Units.Where(u => u.Team == 0 && u.EnemyDist < 14).OrderBy(u => u.EnemyDist).Take(30),
            "front" => BotFront(),
            "meet" => BotFront().Concat(BotFront().Select(u => battle.Units.Where(o => o.Active && o.Team == 1 && !o.Mounted).MinBy(o => Vector2.DistanceSquared(o.Pos, u.Pos))!).Where(o => o != null)), // between them and the men they run at
            "mine" => battle.Units.Where(u => u.Team == 0 && u != battle.Player),
            "foes" => battle.Units.Where(u => u.Team == 1),
            "captain" => new[] { battle.Player },
            _ => Array.Empty<Unit>(),
        };
        var live = men.Where(u => u.Active).ToList();
        return live.Count == 0 ? BotClash(camFocus) : live.Aggregate(Vector2.Zero, (s, u) => s + u.Pos) / live.Count;
    }

    /// The men of one front company, kept for the whole shot: the one whose way to the foe is shortest, its nearest twenty-four.
    List<Unit> BotFront()
    {
        if (botFront.Count(u => u.Active) >= 12) return botFront;
        float Way(Squad s) => Vector2.Distance(s.Units.Where(u => u.Active).Aggregate(Vector2.Zero, (a, u) => a + u.Pos) / Math.Max(1, s.Alive), battle.Centroid(1));
        var q = battle.Squads.Where(s => s.Team == 0 && s.Alive >= 20 && !s.Cavalry && s.Units[0].Type.Ammo == 0).OrderBy(Way).FirstOrDefault();
        return botFront = q == null ? new() : q.Units.Where(u => u.Active && u != battle.Player).OrderBy(u => Vector2.Distance(u.Pos, battle.Centroid(1))).Take(24).ToList();
    }
    List<Unit> botFront = new();

    /// Put the captain so far before (or behind) his front company, his face to the foe.
    internal void ClipJoin(float ahead)
    {
        botFront = new(); var m = BotMiddle("front"); var d = Vector2.Normalize(battle.Centroid(1) - m);
        battle.Player.Pos = m + d * ahead; yaw = MathF.Atan2(d.Y, d.X); battle.Player.Facing = battle.Player.Heading = yaw;
    }

    /// How far the front company is from the foe.
    internal float ClipGap => BotFront().Where(u => u.Active).Select(u => battle.Units.Where(o => o.Active && o.Team == 1 && !o.Mounted).Min(o => Vector2.Distance(o.Pos, u.Pos))).DefaultIfEmpty(0).Min();

    int botTick;
    void BotTrack(string what)
    {
        if (botAt == default || ++botTick % 6 == 0) botAt = BotMiddle(what);
        camFocus += (botAt - camFocus) * MathF.Min(1, Clip.Dt * (what is "horse" or "foehorse" or "captain" or "front" ? 5 : 0.7f));
    }

    /// `view <what> <yaw from the line of battle> <pitch> <zoom> [fov]`: the command camera on it, at once.
    internal void ClipView(string spec)
    {
        var a = spec.Split(' ');
        float F(int i) => float.Parse(a[i], System.Globalization.CultureInfo.InvariantCulture);
        var d = battle.Centroid(1) - battle.Centroid(0);
        SetCommand(true);
        blend = 1; botAt = default; botFront = new();
        camFocus = BotMiddle(a[0]);
        if (a[0] == "clash") // along the seam where they meet just here, not where the armies' middles lie
        {
            Vector2 Mean(int team) { var m = battle.Units.Where(u => u.Active && u.Team == team && Vector2.Distance(u.Pos, camFocus) < 9).ToList(); return m.Count == 0 ? battle.Centroid(team) : m.Aggregate(Vector2.Zero, (s, u) => s + u.Pos) / m.Count; }
            d = Mean(1) - Mean(0);
        }
        camYaw = MathF.Atan2(d.Y, d.X) + F(1); camPitch = F(2); zoom = F(3);
        pressFov = a.Length > 4 ? F(4) : null;
    }

    internal void ClipFight(bool foot) { hudHidden = false; pressFov = null; SetCommand(false); blend = 0; intro = -1; var d = battle.Centroid(1) - battle.Player.Pos; yaw = MathF.Atan2(d.Y, d.X); if (!battle.Player.Mounted || foot) battle.Player.Horse = null; else battle.Player.Heading = yaw; battle.Player.Speed = 0; pitch = 0.15f; skipMouse = true; }

    /// Put the captain by the fight: before a foe at the end of his line, where there is room to see him.
    internal void ClipClose()
    {
        var p = battle.Player;
        var foes = battle.Units.Where(u => u.Active && u.Team == 1 && !u.Mounted && u.EnemyDist < 12).ToList();
        if (foes.Count == 0) return;
        var foe = foes.OrderBy(u => battle.Units.Count(o => o.Active && o.Team == 0 && Vector2.DistanceSquared(o.Pos, u.Pos) < 49) + (foes.Count(o => Vector2.DistanceSquared(o.Pos, u.Pos) < 64) < 5 ? 40 : 0)).First();
        var mid = foes.Where(o => Vector2.DistanceSquared(o.Pos, foe.Pos) < 100).Aggregate(Vector2.Zero, (s, o) => s + o.Pos) / foes.Count(o => Vector2.DistanceSquared(o.Pos, foe.Pos) < 100);
        var away = foe.Pos - mid;
        away = away.Length() < 0.5f ? Vector2.Normalize(battle.Centroid(0) - foe.Pos) : Vector2.Normalize(away);
        p.Pos = foe.Pos + away * 6;
        yaw = MathF.Atan2(-away.Y, -away.X); p.Facing = p.Heading = yaw; botFoe = foe;
    }

    internal string ClipState() => $"t {battle.Time:0.0} men {battle.Units.Count(u => u.Team == 0 && u.Active)} v {battle.Units.Count(u => u.Team == 1 && u.Active)}, winner {battle.Winner}, "
        + $"captain {battle.Player.Hp:0}/{battle.Player.Type.MaxHp:0} {(battle.Player.Mounted ? "mounted" : "on foot")}, kills {battle.Player.Kills}, nearest foe {battle.Units.Where(u => u.Team == 1 && u.Active).Select(u => Vector2.Distance(u.Pos, battle.Player.Pos)).DefaultIfEmpty(-1).Min():0.0}, command {command}";
}

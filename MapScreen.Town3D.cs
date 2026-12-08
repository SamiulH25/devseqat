using Microsoft.Xna.Framework;

namespace Ironfield;

/// MapScreen: a settlement as a 3D scene on the camp's renderer, models from tools/blender/town_models.py. So far the places of
/// the Skarlands, Brevon, Vespra, Qadir and Naryn (`KitOf`); what stands where is MapScreen.Town3D.Layout.cs; every other people keeps its painted street (MapScreen.Street.cs).
partial class MapScreen
{
    CampStage? townStage;
    CampWorld townWorld = new();
    readonly List<Unit> townMen = new();
    /// Each building's door-sign anchor: its foot-to-roof middle and half width, in metres.
    readonly List<(string Place, Vector3 At, float Half, float Tall)> townSigns = new();
    long townTick;
    float townClock;
    /// Townsfolk going to and fro between two spots, waiting at each end.
    readonly List<(Unit U, Vector2 A, Vector2 B, float Offset)> townWalkers = new();
    /// Men at practice: a pair trading blows, a man at a post or an anvil (Foe null), or a bowman.
    readonly List<(Unit U, Unit? Foe, float Offset)> townDrill = new();
    /// Sheep and hens about their home spot; each is a model with an upright and a head-down pose.
    readonly List<(string Part, Vector2 Home, float Range, int Seed)> townBeasts = new();

    bool Has3D(Settlement s) => shading != null && campKit != null && KitOf(LookOf(s, 12)) != null;

    void PrepareTown3D()
    {
        if (panel != PanelKind.Settlement || bare || at == null || !Has3D(at)) return;
        townStage ??= new CampStage(gd, art, shading, campKit, () => lifeQuality, new Vector3(0, 5.6f, 21f), new Vector3(0, 3.1f, -4f), 0.62f);
        long now = Environment.TickCount64;
        float dt = Clip.On ? Clip.Dt : townTick == 0 ? 0 : Math.Min(0.1f, (now - townTick) / 1000f);
        townTick = now;
        townClock = Ui.Instant ? 3.2f : townClock + dt;
        int w = gd.Viewport.Width, h = gd.Viewport.Height;
        float hour = (float)(C.S.Hours % 24);
        var look = LookOf(at, hour);
        string key = $"town{at.Id}|{at.Kind}|{(int)(hour * 4)}|{look.Snow}|{at.Faction}";
        if (townWorld.Key != key) LayTown3D(at, look, hour, key);
        StepTown(dt);
        var arms = C.ArmsOver(at);
        townStage.ArmsOf = _ => arms;
        townStage.RenderCamp(w, h, townWorld, townMen, Math.Max(2, h / 300), false, dt, lifeQuality != Quality.Low);
        shadowValid = false;
    }

    /// The painted sky, the scene's texture, the smoke, and where each building can be clicked.
    void Street3D(Settlement s)
    {
        if (townStage?.Texture == null) { ui.Rect(new Rectangle(0, 0, ui.W, ui.H), Kit.IronDark); return; }
        float t = townClock, hour = (float)(C.S.Hours % 24);
        var l = LookOf(s, hour);
        var c = ColoursOf(l);
        int horizon = (int)townStage.Project(new Vector3(0, 5.6f, -400)).Y;
        var sky = new Rectangle(0, 0, ui.W, horizon);
        ui.VGrad(sky, Sky.Zenith, Sky.Horizon, 2);
        ui.Rect(new Rectangle(0, horizon, ui.W, ui.H - horizon), Sky.Horizon);
        if (l.Night) { ui.Stars(new Rectangle(0, 0, ui.W, horizon * 2 / 3), t, 70); Orb(new Rectangle(0, horizon / 5, ui.W, horizon * 4 / 5), l, 0.62f); }
        else Clouds(sky, l, c, t, s.Id);
        ui.Sb.Draw(townStage.Texture, new Rectangle(0, 0, ui.W, ui.H), Color.White);
        TownSmoke(l, t);
        foreach (var (place, p, half, tall) in townSigns)
        {
            var top = townStage.Project(p + new Vector3(0, tall, 0));
            var foot = townStage.Project(p);
            float wide = townStage.PerMetre(p.Z) * half;
            Spot(place, new Rectangle((int)(foot.X - wide), (int)top.Y, (int)(wide * 2), (int)(foot.Y - top.Y)));
        }
    }

    readonly List<Vector3> townChimneys = new();

    /// Each beast ambles to a new spot near home, then stands with its head down, lifting it now and then.
    void StepBeasts()
    {
        townWorld.Moving.Clear();
        foreach (var (part, home, range, seed) in townBeasts)
        {
            bool hen = part == "hen";
            float period = (hen ? 4f : 9f) + Ease.Hash(seed) * 3, t = townClock / period + Ease.Hash(seed + 1) * 20;
            int k = (int)t;
            Vector2 Spot(int n) => home + new Vector2(Ease.Hash(seed * 31 + n * 7) - 0.5f, (Ease.Hash(seed * 17 + n * 13) - 0.5f) * 0.6f) * 2 * range;
            var (from, to) = (Spot(k), Spot(k + 1));
            float part01 = t - k, move = Math.Min(1, part01 / 0.35f);
            var p = Vector2.Lerp(from, to, Ease.InOut(move));
            bool going = move < 1, down = !going && (hen ? (int)(townClock * 3 + seed) % 3 != 0 : (int)(townClock * 0.5f + seed) % 4 != 0);
            float bob = going ? MathF.Abs(MathF.Sin(townClock * (hen ? 14 : 7) + seed)) * (hen ? 0.04f : 0.03f) : 0;
            var way = to - from;
            townWorld.Moving.Add(new CampPiece(down ? hen ? "hen_peck" : "sheep_graze" : part, new Vector3(p.X, CampStage.Height(p.X, p.Y, townWorld) + bob, p.Y),
                MathF.Atan2(-way.Y, way.X), hen ? 1.15f : 1.1f, townKit.Canvas, townCloth, townLeaf, townKit.Roof));
        }
    }

    void StepTown(float dt)
    {
        StepBeasts();
        const float pace = 1.1f, wait = 2.5f;
        foreach (var (u, a, b, offset) in townWalkers)
        {
            float walk = Vector2.Distance(a, b) / pace, t = (townClock + offset) % (2 * (walk + wait));
            bool back = t >= walk + wait;
            if (back) t -= walk + wait;
            var (from, to) = back ? (b, a) : (a, b);
            bool going = t < walk;
            u.Pos = Vector2.Lerp(from, to, Math.Min(1, t / walk));
            u.Speed = going ? pace : 0;
            u.Vel = going ? Vector2.Normalize(to - from) * pace : Vector2.Zero;
            var dir = going ? to - from : from - to; // waiting: turned round for the way back
            float face = MathF.Atan2(dir.Y, dir.X);
            u.Facing = u.ViewFacing = u.Heading = u.ViewHeading = u.Facing + MathHelper.WrapAngle(face - u.Facing) * (1 - MathF.Exp(-dt * 7));
            u.Anim += dt * Battle.StrideRate(u.Speed, false);
            u.Altitude = CampStage.Height(u.Pos.X, u.Pos.Y, townWorld);
        }
        foreach (var (u, foe, offset) in townDrill)
        {
            const float beat = 2.4f;
            float t = townClock + offset;
            if (u.Type.Ammo > 0 && foe == null) { Loose(u, t % 2.6f); continue; }
            // Partners take it in turns; a lone man always strikes.
            bool mine = foe == null || (int)(t / beat) % 2 == 0;
            var swing = foe == null ? AttackDir.Overhead : ((int)(t / beat / 2) % 3) switch { 0 => AttackDir.Right, 1 => AttackDir.Overhead, _ => AttackDir.Left };
            if (mine) Blow(u, swing, t % beat);
            if (foe == null) continue;
            var (hits, guards) = mine ? (u, foe) : (foe, u);
            if (!mine) Blow(hits, swing, t % beat);
            guards.Action = t % beat is > 0.2f and < 1.1f ? UnitAction.Block : UnitAction.None;
            guards.GuardDir = Dirs.Mirror(swing);
            guards.Charging = false; guards.Charge = 0;
        }
    }

    /// One blow `s` seconds into its beat: raised, let go, recovered.
    static void Blow(Unit u, AttackDir swing, float s)
    {
        const float raise = 0.55f, wind = 0.15f, act = 0.22f, recover = 0.4f;
        u.Swing = swing;
        u.Charging = s < raise;
        u.Charge = u.Charging ? Ease.Out(s / raise) : 0;
        if (s < raise) { u.Action = UnitAction.None; return; }
        if ((s -= raise) < wind) { u.Action = UnitAction.Windup; u.WindupDuration = wind; u.ActionTimer = wind - s; }
        else if ((s -= wind) < act) { u.Action = UnitAction.Active; u.ActionTimer = act - s; u.SwingProgress = s / act; }
        else if ((s -= act) < recover) { u.Action = UnitAction.Recover; u.ActionTimer = recover - s; }
        else u.Action = UnitAction.None;
    }

    static void Loose(Unit u, float s)
    {
        u.Ammo = 10;
        u.EnemyDist = s < 2f ? 10 : float.MaxValue;
        u.Action = s is >= 1.1f and < 1.4f ? UnitAction.Recover : UnitAction.None;
        u.Cooldown = s < 1.1f ? 1.1f - s : 0;
    }

    void TownSmoke(TownLook l, float t)
    {
        var grey = l.Night ? new Color(116, 108, 128) : new Color(214, 210, 212);
        foreach (var from in townChimneys)
            for (int i = 0; i < 12; i++)
            {
                float k = (t * 0.08f + i / 12f + from.X * 0.13f + 5) % 1;
                var p = townStage!.Project(from + new Vector3(MathF.Sin(k * 5 + i) * 0.25f + k * k * 2.2f, k * 4.5f, 0));
                ui.Disc(p, townStage.PerMetre(from.Z) * (0.14f + k * 0.55f), grey * (0.28f * (1 - k) * Math.Min(1, k * 6)));
            }
    }
}

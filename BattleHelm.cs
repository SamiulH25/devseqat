using Microsoft.Xna.Framework;

namespace Ironfield;

/// You at sea (docs/post-demo/NAVAL.md NV4): your captain on his flagship's deck, the helm he can take, and drawing up
/// your ships before the fight.
public partial class Battle
{
    /// The ship you sailed out on; null when no captain is aboard (AI fights) or on land.
    public Vessel? Flagship;
    public bool AtHelm { get; private set; }
    float helmSteer;
    int helmNotch, prevThrottle;
    /// The speeds the helm steps through, and what each is called.
    public static readonly (float Drive, string Name)[] Notches = { (-0.35f, "BACKING"), (0, "STOPPED"), (0.35f, "SLOW"), (0.7f, "HALF"), (1, "FULL") };
    const int Stopped = 1;
    public string HelmWord => Notches[helmNotch].Name;
    public int HelmNotch => helmNotch;
    bool boardedFirst;

    public const float ShipZone = -40, HookSpeed = 9, HelmCover = 0.75f;
    Vessel? helmShip;
    bool helmFireAtWill, prevHook;

    /// Where the steering oar is.
    public static Vector2 HelmSpot(Vessel v) => v.World(new(-v.HalfLength * 0.7f, 0));

    void PutCaptainAboard()
    {
        if (Vessels.Where(v => v.Team == 0).MaxBy(v => v.Def.Hp) is not { } v) return;
        Flagship = v;
        Player.Fled = false;
        Player.Horse = null;
        Player.Vessel = v;
        Player.Pos = v.World(new(-v.HalfLength * 0.62f, 0));
        Player.Facing = Player.Heading = Player.ViewFacing = Player.ViewHeading = v.Yaw;
    }

    /// You can sail any ship of yours whose deck you stand on.
    public bool CanSail => Player.Active && Player.Vessel is { Team: 0 } v && Fighting(v);

    /// The enemy your hooks would reach from v: close aboard and not tearing past.
    public Vessel? HookMark(Vessel v) =>
        Vessels.Where(w => w.Team != v.Team && w.Afloat && !w.Struck && w.Sinking <= 0 && Gap(v, w) < HookReach
            && Vector2.Distance(v.Forward * v.Speed, w.Forward * w.Speed) < HookSpeed).OrderBy(w => Gap(v, w)).FirstOrDefault();

    /// The enemy lashed to v by a plank: the one you can board.
    public Vessel? BoardMark(Vessel v)
    {
        foreach (var p in Planks)
            if (!p.Broken && (p.A == v || p.B == v) && (p.A == v ? p.B : p.A) is var w && w.Team != v.Team) return w;
        return null;
    }

    /// Whether hooks or planks hold v to anything.
    public bool Held(Vessel v) => Linked(v) || grapples.Any(g => g.A == v || g.B == v);

    /// Your own hand on your ship: the helm while you sail, the hooks, the bows, and the word to board.
    void UpdateHelm(Unit p, ref PlayerInput inp, float dt)
    {
        bool hook = inp.Hook && !prevHook;
        prevHook = inp.Hook;
        bool want = inp.Sail && !Commanding && CanSail;
        if (AtHelm && (!want || p.Vessel != helmShip)) LeaveHelm();
        if (want && !AtHelm) TakeHelm(p.Vessel!);
        if (inp.Cross && CanSail && BoardMark(p.Vessel!) is { } foe) Helm(p.Vessel!, SeaOrder.Board, foe, default);
        if (!AtHelm) return;
        var v = helmShip!;
        int push = Math.Sign(inp.Throttle);
        if (push != 0 && push != prevThrottle) helmNotch = Math.Clamp(helmNotch + push, 0, Notches.Length - 1);
        prevThrottle = push;
        helmSteer = MathHelper.Clamp(inp.Steer, -1, 1);
        p.Pos = HelmSpot(v);
        inp.Move = Vector2.Zero;
        inp.Attack = inp.Block = inp.Dodge = inp.Bash = inp.Mount = false;
        if (hook) ThrowOrCut(v);
        if (inp.Volley is Vector2 at) Volley(v, at);
    }

    void TakeHelm(Vessel v)
    {
        AtHelm = true;
        helmShip = v;
        float share = v.Speed / MathF.Max(1, TopSpeed(v, v.Forward, out _));
        helmNotch = Enumerable.Range(0, Notches.Length).MinBy(i => MathF.Abs(Notches[i].Drive - share));
        Helm(v, SeaOrder.Hold, null, default); // no order of hers may throw hooks while you have her
        if (v.Squad is { } s) { helmFireAtWill = s.FireAtWill; s.FireAtWill = false; } // her bows wait for your word
    }

    /// Hands off: she holds her course if she had way on, and her bows shoot on their own again.
    void LeaveHelm()
    {
        AtHelm = false;
        var v = helmShip!;
        if (v.Squad is { } s) s.FireAtWill = helmFireAtWill;
        if (v.Order == SeaOrder.Hold && helmNotch > Stopped && !Held(v)) Helm(v, SeaOrder.Move, null, v.Pos + v.Forward * 90);
    }

    void ThrowOrCut(Vessel v)
    {
        if (Held(v))
        {
            if (PlankHeld(v)) { Log("Their men hold the plank: she cannot cut loose."); return; }
            Unlash(v);
            Log($"{v.Name} cuts loose.");
        }
        else if (HookMark(v) is { } w)
        {
            grapples.Add((v, w, 0));
            Sound(Cue.LadderHook, v.Pos, priority: true);
            Log($"Hooks away! {v.Name} grapples {w.Name}.");
        }
        else Log("No ship within reach of your hooks.");
    }

    bool PlankHeld(Vessel v)
    {
        foreach (var p in Planks)
        {
            if (p.Broken || p.A != v && p.B != v) continue;
            var end = p.A == v ? p.EndA : p.EndB;
            if (Units.Any(u => u.Active && u.Team != v.Team && Vector2.DistanceSquared(u.Pos, end) < 9)) return true;
        }
        return false;
    }

    /// Every bow aboard that is ready and can reach looses at the point, or at the man nearest it.
    void Volley(Vessel v, Vector2 at)
    {
        if (v.Squad is not { } s) return;
        var mark = Units.Where(u => u.Active && u.Team != v.Team && Vector2.DistanceSquared(u.Pos, at) < 25).OrderBy(u => Vector2.DistanceSquared(u.Pos, at)).FirstOrDefault();
        foreach (var u in s.Units)
        {
            if (!u.Active || u.IsPlayer || u.Vessel != v || u.Ammo <= 0 || u.Cooldown > 0 || u.Action != UnitAction.None) continue;
            var to = mark?.Pos ?? at;
            if (Vector2.Distance(u.Pos, to) > u.Type.Range) continue;
            u.Facing = MathF.Atan2(to.Y - u.Pos.Y, to.X - u.Pos.X);
            if (mark != null) Shoot(u, mark);
            else { SetReload(u); Loose(u, to, null, u.Type.Damage, 1); }
        }
    }

    /// While you steer, her heading and drive are yours instead of her order's.
    (Vector2 Heading, float Throttle)? Helmed(Vessel v) =>
        AtHelm && Player.Active && helmShip == v
            ? (Vessel.Rotate(v.Forward, helmSteer * 0.9f), helmNotch != Stopped ? Notches[helmNotch].Drive : helmSteer != 0 ? 0.2f : 0) : null;

    /// The first time you stand on an enemy's deck, those who came with you take heart.
    void FirstAcross()
    {
        if (boardedFirst || !Player.Active || Player.Vessel is not { } deck || deck.Team == Player.Team) return;
        boardedFirst = true;
        foreach (var u in Units)
            if (u.Active && u.Team == Player.Team && !u.IsPlayer && (u.Vessel == deck || u.Vessel == Flagship)) u.Morale = MathF.Min(100, u.Morale + 15);
        Log("First across! Your men take heart.");
    }

    /// Draw up before the fight: move and turn one of your ships behind your line, with all aboard her.
    public bool PlaceShip(Vessel v, Vector2 pos, float yaw)
    {
        if (Time > 0 || v.Team != 0) return false;
        // whole centimetres and milliradians, so that a replay puts her exactly where you did
        int x = (int)MathF.Round(pos.X * 100), y = (int)MathF.Round(Math.Clamp(pos.Y, -SeaRadius + 30, ShipZone) * 100), a = (int)MathF.Round(yaw * 1000);
        var to = new Vector2(x / 100f, y / 100f);
        if (to.Length() > SeaRadius - 20 || Depth(to) < v.Def.Draft + 0.3f) return false;
        if (Vessels.Any(o => o != v && o.Afloat && Vector2.Distance(o.Pos, to) < o.HalfBeam + v.HalfBeam + 2)) return false;
        Carry(v, to, a / 1000f);
        v.Ride(Sea!, Time);
        UpdateCentroids();
        if (Recording != null) (Recording.Setup ??= new()).Add(new[] { 2, v.Id, x, y, a });
        return true;
    }
}

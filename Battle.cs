using Microsoft.Xna.Framework;

namespace Ironfield;

public struct PlayerInput
{
    public Vector2 Move;      // on foot: world-space wish direction, length 0..1
    public float Throttle;    // mounted: +1 forward, -1 rein back
    public float Steer;       // mounted: +1 turn right, -1 turn left
    public float Facing;      // where the player looks (and strikes)
    public float Pitch;       // vertical camera pitch (radians, + down / - up) for manual 3D ranged aiming
    public AttackDir Dir;     // attack / block direction, picked by mouse movement
    public bool Sprint, Attack, Block, Rally, Couch, Mount, Bash, Swap, Dodge, Feint;
    public Vector2? EngineAim; // where the crosshair meets the ground: the mark of an engine you work (docs/archive/SIEGECRAFT.md A5)
    public Vector3? AimAt;     // with a bow: what the crosshair is on (a foe's chest, else the ground); the shot is laid to land there
    public bool Aura;         // held: the aura blade burns (docs/archive/KNIGHT_ORDERS.md K1)
    public bool Relic;        // pressed: raise the relic (docs/archive/MAGIC_AURA.md 3.4)
}

public sealed class Projectile
{
    public Vector3 Pos, Vel;
    public Unit Shooter = null!;
    public float Damage, Stuck = -1; // Stuck >= 0: seconds spent lying in the ground
    /// What flies: an arrow or bolt, a javelin or a sling stone (drawn and heard differently; the flight is the same).
    public Grip Kind = Grip.Bow;
    public bool Powder; // a gonne's ball: through any shield, drawn as a tracer
}

/// Headless battle simulation. No graphics, so the self-test can run it.
public sealed partial class Battle
{
    public const float Gravity = 9.8f, ArrowSpeed = 28, RallyRadius = 15;

    /// Muzzle speed (m/s) by ranged weapon class: crossbows fly flat and fast, longbows reach far, thrown weapons arc heavily.
    /// Combat shield durability by shield silhouette and troop tier (fresh every battle; never damages campaign gear).
    public static float ShieldMaxHpOf(UnitType t)
    {
        if (!t.HasShield) return 0f;
        float baseHp = t.Look.Shield switch
        {
            "buckler" => 70f,
            "round" or "targe" or "pelta" => 115f,
            "heater" or "kite" or "teardrop" => 155f,
            "pavise" or "ship_pavise" or "tower" or "scutum" => 220f,
            _ => 130f,
        };
        float tierScale = 1f + 0.14f * Math.Max(0, t.Tier - 1);
        return MathF.Round(baseHp * tierScale * (t.Leader ? 1.35f : 1f));
    }

    public static float ProjectileSpeed(Grip kind, string weapon) => kind switch
    {
        Grip.Crossbow => Weapons.Of(weapon).Has("powder") ? 92f : 52f,
        Grip.Bow => Weapons.Of(weapon).Has("longbow") ? 44f : 38f,
        Grip.Sling => 32f,
        Grip.Thrown => 24f,
        _ => ArrowSpeed,
    };
    /// How far men can run before they have left the field: 95 m for a few hundred men, wider for a big battle.
    public float MapRadius { get; private set; } = 95;
    /// Morale at which a company breaks (Stubborn officers and men behind an unbroken wall hold to a little less).
    public const float RoutAt = 12, RallyAt = 32;
    /// Men against men hold their nerve, so battles are fought out and do not end in early flight. Creatures on the field
    /// keep the old terrors (set in UpdateMorale).
    bool monsters;
    /// How much of each blow to a man's nerve he feels.
    float Grit => monsters ? 1 : 0.65f;
    public readonly BattleOptions Options;
    /// Sound cues from the last Update (the screen plays them; headless runs ignore them).
    public readonly List<(Cue Cue, Vector2 Pos)> Sounds = new();
    void Sound(Cue c, Vector2 at, bool priority = false)
    {
        if (Sounds.Count < 256) Sounds.Add((c, at));
        else if (priority) Sounds[^1] = (c, at);
    }
    /// Moments of magic and aura for the screen to draw (docs/archive/MAGIC_AURA.md 6): what ("cast", "spell:attack",
    /// "land:leap", "soak", "blade"...), where, which way, how far it reaches, whose, and a tag (a tradition or an order).
    /// The screen takes them as it draws; nothing in the sim reads them, so it stays at most 64 long without one.
    public readonly List<(string What, Vector2 At, Vector2 Dir, float Radius, int Team, string Tag)> Flashes = new();
    internal void Flash(string what, Vector2 at, float radius, int team, string tag = "", Vector2 dir = default) { if (Flashes.Count < 64) Flashes.Add((what, at, dir, radius, team, tag)); }
    const float LanceFrom = 0.9f, LanceTip = 3.3f, BraceExtra = 0.8f;
    public static bool IsLance(Unit u) => Look.GripOf(u.Type.Look.Weapon) == Grip.Lance;

    public readonly List<Unit> Units = new();
    public readonly List<Squad> Squads = new();
    public readonly List<Projectile> Arrows = new();
    public readonly List<LooseHorse> LooseHorses = new();
    /// Live in-battle skill-up toasts emitted when combat deeds cross an integer threshold (Pillar 3 P3.4).
    public readonly List<SkillToast> SkillToasts = new();
    readonly Dictionary<string, float> liveSkills = new();
    public readonly List<DeadHorse> DeadHorses = new();
    public readonly ArmySpec?[] Armies = new ArmySpec?[2];
    public readonly List<(string Text, float At)> Events = new();
    public readonly Terrain Terrain;
    public Weather Weather => Options.Weather;
    public Unit Player = null!, EnemyCaptain = null!;
    public PlayerInput Input;
    public bool Commanding; // player is in command view: no leadership aura, body stands idle
    public int Winner = -1, PlayerKills;
    /// Your own deeds this battle (P3): see BattleResult.
    public int SaddleKills, ArrowKills, LanceHits, ArrowHits, Parries, Ripostes, Blocks;
    public float Time, RallyCooldown;
    public (string Text, float At) PlayerHit = ("", -10); // last thing the player's weapon did, shown under the crosshair
    /// Blows that landed by or on the player in the last two seconds (drawing only: the numbers over the man hit; the sim never reads it).
    public readonly List<Blow> Blows = new();

    readonly Random rng;
    readonly List<Unit> nearArrow = new(32), nearKill = new(64);
    readonly Vector2[] centroid = new Vector2[2];
    readonly bool scripted; // self-test scenario: no enemy general
    Squad eGuard = null!;
    readonly Dictionary<string, List<Squad>>[] roles = { new(), new() };
    readonly Dictionary<Squad, float> lateral = new(); // sideways place within its role group, in metres
    bool enemyCharged, enemyHorseCharged;
    float generalTimer, reinforceTimer;
    readonly bool[] charged = new bool[2], horseCharged = new bool[2];
    /// A side whose boss has fallen (docs/archive/CREATURES.md): its craven creatures no longer rally.
    public readonly bool[] BossDown = new bool[2];
    /// Companies waiting off the field for room on it.
    readonly List<(Company C, string Role)>[] reserves = { new(), new() };
    readonly List<(Company C, int Team)> heldBack = new(); // companies that never reached the field

    /// The prototype's standard battle (level 2 armies on both sides).
    public Battle(int seed) : this(seed, Ironfield.Armies.Standard(0), Ironfield.Armies.Standard(1)) { }

    /// A battle between two armies as the campaign map would hand them over.
    public Battle(int seed, ArmySpec player, ArmySpec enemy, BattleOptions? options = null) : this(seed, false, options, FieldScale(player, enemy, options))
    {
        var mount = Options.PlayerOnFoot ? null : (Options.PlayerMount ?? Mount.Courser); // on foot if unmounted or in a siege assault
        Player.Horse = Options.Siege ? null : mount;
        Player.HorseHp = mount?.Hp ?? 0;
        // The field holds at most Options.Cap men; each side gets its share and the rest wait as reinforcements.
        int total = player.Companies.Sum(c => c.Count) + enemy.Companies.Sum(c => c.Count);
        float share = total > Options.Cap ? Options.Cap / (float)total : 1;
        MapRadius = 95 * FieldScale(player, enemy, Options) + (Back - 15); // the deeper stand needs room behind the lines
        Deploy(0, player, (int)(player.Companies.Sum(c => c.Count) * share));
        Deploy(1, enemy, (int)(enemy.Companies.Sum(c => c.Count) * share));
        SetupUnderlain(enemy);
        DismountForWalls(); // an army of horse alone goes at a wall on foot (BattleAssault.cs)
        foreach (var u in Units) u.Buried = u.Type.Has("lurk");
        UpdateCentroids();
        BuildDivisions(0, player);
        BuildDivisions(1, enemy);
        PlaceDivisions(0);
        PlaceDivisions(1);
        if (!Options.Siege && !Options.Duel)
            foreach (var s in SquadsOf(0).Where(s => s.Order == Order.Follow))
            {
                var toEnemy = centroid[1] - Player.Pos;
                if (toEnemy.LengthSquared() > 1) s.Front = Vector2.Normalize(toEnemy);
                int rank = SquadsOf(0).TakeWhile(o => o != s).Count();
                s.Anchor = Player.Pos - s.Front * (3 + rank * 5);
                SnapSquad(s);
            }
        DealLadders(); // who carries which ladder (BattleAssault.cs)
        DeployEngines(); // engines of war and their crews (BattleEngines.cs)
        if (Options.PlayerWounded) Player.Fled = true; // too hurt to ride: you command from the rear
        foreach (var u in Units) if (u.Team == 1 && !u.IsLeader) u.Morale = Math.Clamp(u.Morale + Options.EnemyMorale, 5, 100);
        if (Options.Duel) SetupDuel();
        UpdateCentroids();
        SetupBanner();
        DrawGoals(seed);
    }

    /// Single or multi-fighter duel (P2 / Battle Lab): fighters face each other a few paces apart and charge immediately.
    void SetupDuel()
    {
        float dist = Options.DuelMounted ? 11f : 5f;
        float step = Options.DuelMounted ? 3.2f : 2.2f;
        void Place(int team, Unit leader, float y, Vector2 face)
        {
            var others = Units.Where(u => u.Team == team && u != leader).ToList();
            var line = new List<Unit>(others.Count + 1);
            int mid = others.Count / 2;
            for (int i = 0; i < mid; i++) line.Add(others[i]);
            line.Add(leader);
            for (int i = mid; i < others.Count; i++) line.Add(others[i]);
            float x0 = -(line.Count - 1) * step * 0.5f;
            for (int i = 0; i < line.Count; i++)
            {
                var u = line[i];
                if (Options.DuelMounted)
                {
                    if (u.Horse == null) { var m = u.Type.Mount ?? Mount.Courser; u.Horse = m; u.HorseHp = m.Hp; }
                }
                else { u.Horse = null; u.HorseHp = 0; }
                u.Pos = new Vector2(x0 + i * step, y);
                u.Face(face);
                u.Morale = 100;
            }
            foreach (var s in SquadsOf(team)) { s.Order = Order.Charge; s.Anchor = new Vector2(0, y); s.Front = face; }
        }
        Place(0, Player, -dist, new Vector2(0, 1));
        Place(1, EnemyCaptain, dist, new Vector2(0, -1));
    }

    List<Squad> Role(int team, string role) => roles[team].TryGetValue(role, out var l) ? l : roles[team][role] = new List<Squad>();

    /// Deployment spots per role on your side (the enemy's are mirrored through the centre): infantry in front,
    /// archers behind, spears on the left flank, horse on the right. Several companies of one role stand side by side.
    void Deploy(int team, ArmySpec army, int budget)
    {
        Armies[team] = army;
        float f = team == 0 ? 1 : -1;
        // Biggest companies take the field first; the rest wait in reserve.
        var onField = new List<Company>();
        int used = 0;
        foreach (var c in army.Companies.Where(c => c.Count > 0).OrderByDescending(c => c.Count))
        {
            if (onField.Count == 0 || used + c.Count <= budget) { onField.Add(c); used += c.Count; }
            else reserves[team].Add((c, Ironfield.Armies.RoleOf(c)));
        }
        if (Options.Siege && team == 1) { DeployDefenders(onField); return; }
        // Lay out every role's lines first: how wide the centre ends up decides how far out the flanks stand.
        var layout = onField.GroupBy(Ironfield.Armies.RoleOf)
            .ToDictionary(g => g.Key, g => Rows(g.ToList(), g.Key == "infantry" ? MaxLine : MaxLine / 2));
        // The general draws up his shield foot in front and the rest of his foot behind it.
        if (GeneralLed(team) && layout.ContainsKey("infantry"))
        {
            var foot = onField.Where(c => Ironfield.Armies.RoleOf(c) == "infantry").ToList();
            var screen = foot.Where(c => Troops.Get(c.Troop).HasShield).ToList();
            if (screen.Count > 0 && screen.Count < foot.Count) layout["infantry"] = Rows(screen, MaxLine).Concat(Rows(foot.Except(screen).ToList(), MaxLine)).ToList();
        }
        float Half(string role) => layout.TryGetValue(role, out var rows) ? rows.Max(r => r.Sum(x => x.w) + 4 * (r.Count - 1)) / 2 : 0;
        float Depth(string role) => layout.TryGetValue(role, out var rows) ? rows.Sum(r => r.Max(x => (x.c.Count + x.cols - 1) / x.cols * (x.t.Mount != null ? 3f : 1.3f)) + 5) - 5 : 0;
        float centre = MathF.Max(Half("infantry"), Half("archers")), infDepth = MathF.Max(0, Depth("infantry") - 2.6f);
        // Spears stand off the left of the line, horse off the right, archers behind it; a wide centre pushes them out.
        bool customDist = Options.StartDistance > 0 && !Options.Siege && !Options.Duel;
        float halfDist = customDist ? MathF.Max(4f, Options.StartDistance * 0.5f) : 0f;
        float flankPad = customDist && Options.StartDistance <= 30 ? 8f : 22f;
        float spearsX = MathF.Max(flankPad, centre + 6 + Half("spears")), horseX = MathF.Max(flankPad + 2, centre + 6 + Half("horse"));
        flankOut[team] = (spearsX - 22, horseX - 24);
        foreach (var (role, rows) in layout)
        {
            var spot = customDist
                ? role switch
                {
                    "archers" => new Vector2(0, -halfDist - 8 - infDepth), "casters" => new Vector2(0, -halfDist - 14 - infDepth),
                    "spears" => new Vector2(-spearsX, -halfDist - 1), "horse" => new Vector2(horseX, -halfDist - 3),
                    _ => new Vector2(0, -halfDist),
                }
                : role switch
                {
                    "archers" => new Vector2(0, -38 - infDepth), "casters" => new Vector2(0, -44 - infDepth), "spears" => new Vector2(-spearsX, -31), "horse" => new Vector2(horseX, -33), _ => new Vector2(0, -30),
                } - new Vector2(0, Back);
            float back = 0;
            foreach (var row in rows)
            {
                float total = row.Sum(x => x.w) + 4 * (row.Count - 1), at = -total / 2, deep = 0;
                foreach (var (c, t, cols, w) in row)
                {
                    float off = at + w / 2;
                    at += w + 4;
                    var pos = (spot + new Vector2(off, -back)) * f;
                    var s = AddSquad(team, t, c.Count, pos, cols, new Vector2(0, f), c);
                    Role(team, role).Add(s);
                    lateral[s] = off;
                    depth[s] = back;
                    deep = MathF.Max(deep, (c.Count + cols - 1) / cols * (t.Mount != null ? 3f : 1.3f));
                }
                back += deep + 5;
            }
        }
        rearLine[team] = customDist ? MathF.Max(halfDist + 18, halfDist + 14 + infDepth) : MathF.Max(48, 44 + infDepth) + Back;
    }

    /// How much further back than the old 30 m line each side deploys, so the armies start about 130 m apart.
    public const float Stand = 35;
    /// Stand on a field; assaults start further back from the walls for a proper siege approach.
    float Back => Options.Siege ? 20f : Stand;
    /// The widest a role's line may stand before its companies form a second line behind (the infantry's; flanks half).
    const float MaxLine = 110;
    /// How far each side's flanks were pushed out by a wide infantry line (the general keeps them there).
    readonly (float Spears, float Horse)[] flankOut = new (float, float)[2];
    /// How many metres behind its role's front line a company was deployed (0 = in the first line).
    readonly Dictionary<Squad, float> depth = new();
    /// How far behind the centre reserves march on from: just behind each side's deployment.
    readonly float[] rearLine = { 48, 48 };

    /// Ranks a company stands in: two for a small company, deeper for a big one, so a large army is not one thin line.
    public static int Ranks(int men) => men <= 30 ? 2 : men <= 80 ? 3 : men <= 160 ? 4 : 6;
    public static int ColumnsFor(int men) => (men + Ranks(men) - 1) / Ranks(men);

    /// Companies laid out left to right, wrapping into another line when the line would grow wider than maxWidth.
    static List<List<(Company c, UnitType t, int cols, float w)>> Rows(List<Company> list, float maxWidth)
    {
        var rows = new List<List<(Company, UnitType, int, float)>> { new() };
        float width = 0;
        foreach (var c in list)
        {
            var t = Troops.Get(c.Troop);
            int cols = ColumnsFor(c.Count);
            float w = cols * (t.Mount != null ? 3f : 1.3f);
            if (rows[^1].Count > 0 && width + 4 + w > maxWidth) { rows.Add(new()); width = 0; }
            width += (rows[^1].Count > 0 ? 4 : 0) + w;
            rows[^1].Add((c, t, cols, w));
        }
        return rows;
    }

    /// An empty field with only the two leaders, far apart; scenarios add squads with <see cref="AddSquad"/>.
    public static Battle Empty(int seed) => new(seed, true);
    public static Battle Empty(int seed, BattleOptions options) => new(seed, true, options);

    /// How big the field is for these armies: 1 up to 450 men on it, growing to about 2.4 at 2,600 (the room to flee, the clear ground).
    static float FieldScale(ArmySpec player, ArmySpec enemy, BattleOptions? options)
    {
        int total = player.Companies.Sum(c => c.Count) + enemy.Companies.Sum(c => c.Count);
        return Math.Clamp(MathF.Sqrt(Math.Min(total, (options ?? new BattleOptions()).Cap) / 450f), 1, 230 / 95f);
    }

    readonly int seed;

    Battle(int seed, bool scripted, BattleOptions? options = null, float scale = 1)
    {
        this.seed = seed;
        rng = new Random(seed);
        float wind = (uint)Rng.Mix(seed, 0x317D) % 360 * MathF.PI / 180;
        WindDir = new Vector2(MathF.Cos(wind), MathF.Sin(wind));
        this.scripted = scripted;
        Options = options ?? new BattleOptions();
        Terrain = scripted && Options.CachedTerrain == null ? Terrain.Flat()
            : Options.CachedTerrain != null && !Options.Siege ? Options.CachedTerrain.CloneForBattle()
            : new Terrain(seed, (Options.Ground ?? TerrainParams.Meadow) with { Scale = scale },
                Options.Siege ? new Fortress(Options.Fortress ?? FortressSpec.Procedural(seed, Options.FortressKind, Options.WallsLevel, Options.SiegeSupplies), Options.Ladders, Options.GateHp, Options.WallHp, seed) : null);
        Player = Spawn(Options.PlayerType ?? UnitType.Captain, 0, null, new Vector2(0, scripted ? -80 : -34 - Back));
        Player.IsPlayer = Player.IsLeader = true;
        SetupCaptain();
        if (Options.TrackSkills)
        {
            liveSkills["Arms"] = Options.Arms;
            liveSkills["Riding"] = Options.Riding;
            liveSkills["Bowcraft"] = Options.Bowcraft;
            liveSkills["Leadership"] = Options.Leadership;
            liveSkills["Tactics"] = Options.Tactics;
        }
        SetupAura();
        SetupChampion();
        SetupTide();
        Player.Facing = Player.Heading = MathHelper.PiOver2;
        eGuard = AddSquad(1, Options.EnemyLeader ?? UnitType.Captain, 1, new(0, scripted ? 80 : 34 + Back), 1, -Vector2.UnitY);
        EnemyCaptain = eGuard.Units[0];
        EnemyCaptain.IsLeader = true;
        if (Options.Leaderless) // a stand-in that never takes the field: nothing sees, counts or fights him
        {
            EnemyCaptain.Fled = true;
            Units.Remove(EnemyCaptain);
            eGuard.StartCount = 0;
        }
        UpdateCentroids();
    }

    public IEnumerable<Squad> SquadsOf(int team) => Squads.Where(s => s.Team == team);
    public Vector2 Centroid(int team) => centroid[team];
    public void Log(string text) { Events.Add((text, Time)); if (!text.Contains(": ") || text.Contains("charge")) History.Add((text, Time)); }
    /// Every notable event of the battle, kept for the post-battle timeline (orders you give are left out).
    public readonly List<(string Text, float At)> History = new();

    public Squad AddSquad(int team, UnitType type, int n, Vector2 anchor, int cols, Vector2 front, Company? company = null)
    {
        var s = new Squad(type.Name, team) { Anchor = anchor, Columns = cols, Front = front, StartCount = n, Cavalry = type.Mount != null, Company = company, RosterOrder = Squads.Count,
            AiControlled = company?.Allied == true && team == 0, LastSeen = anchor, PathTimer = Squads.Count % 8 * 0.06f,
            Loosen = 1 + (1 - Terrain.GroundDefAt(anchor).Order) * 0.5f }; // squads look for routes on different ticks
        if (type.Bound || type.Huge || type.Look.Beast) s.Formation = Formation.Loose; // goblins and beasts come on as a mob
        // A mixed company spawns each stack in turn, largest first; a one-off squad is n men of `type`.
        var types = company?.Mix is { Length: > 1 } ? company.Stacks.SelectMany(x => Enumerable.Repeat(Troops.Get(x.Troop), x.Count)).Take(n).ToList() : null;
        for (int i = 0; i < n; i++)
        {
            var slot = s.Slot(i, n);
            var u = Spawn(types != null && i < types.Count ? types[i] : type, team, s, slot);
            u.Place = i;
            s.MarchSpeed = MathF.Min(s.MarchSpeed, u.Type.Speed);
            if (company != null) u.Morale = company.Morale;
            u.Face(front);
            u.Heading = u.ViewFacing = u.ViewHeading = u.Facing;
            s.Units.Add(u);
        }
        // Named men (docs/archive/LEGACY.md L2) are the first men of their troop, so they stand in its front rank.
        foreach (var m in company?.Named ?? Array.Empty<NamedSpec>())
            if (s.Units.FirstOrDefault(x => x.SoldierId == 0 && x.Type.Id == m.Troop) is Unit nu)
            {
                nu.SoldierId = m.Id;
                nu.Avenging = m.Avenging;
                nu.Armed = m.Armed;
                nu.VeteranBonus = MathF.Min(0.18f, (m.Battles / 3) * 0.03f) + (m.Banner ? 0.08f : 0);
                nu.Hp *= 1 + nu.VeteranBonus + (m.Armed ? 0.12f : 0);
                anyNamed = true;
            }
        // A companion fights at the head of his company as a hero (CAMPAIGN_OVERHAUL.md 3.3): the captain's kit, the AI's hands.
        if (company is { Hero.Length: > 0 })
        {
            var ht = company.HeroType?.Clone() ?? Troops.Get("captain").Clone();
            if (company.HeroType == null) ht.Look = ht.Look with { Build = Physique.Born(Physique.PeopleOf(type), Rng.Mix(Squads.Count, company.Id, 29)).Pack() };
            var h = Spawn(ht, team, s, s.Slot(0, n));
            h.Hero = true;
            h.Morale = company.Morale + 10;
            h.Face(front);
            h.Heading = h.ViewFacing = h.ViewHeading = h.Facing;
            s.Units.Add(h);
        }
        s.Drill = DrillOf(s, company);
        LearnSpells(s, company);
        // Standing effects for the battle: the campaign's on your side (A5), and the company's own (its hero's calling, C1).
        if (team == 0) foreach (var id in Options.Standing) StandEffect(s, id);
        foreach (var id in company?.Standing ?? Array.Empty<string>()) StandEffect(s, id);
        if (company is { Skill.Length: > 0 }) StandEffect(s, "notable_" + company.Skill, company.SkillStrength); // the notable posted to it
        if (team == 0 && Options.Presence > 0 && company is { Allied: false }) StandEffect(s, "captain_presence", Options.Presence);
        if (s.StandingIds.Count > 0) { anyAura = true; RefreshMods(s); }
        s.Id = Squads.Count;
        s.Alive = s.Units.Count; // standing from the start, so a charge ordered before the first tick keeps its target
        if (s.Swarm) s.Formation = Formation.Loose; // goblins come on as a mob
        if (team == 0 && company?.Has("Household") == true) s.Order = Order.Follow; // the household guard keeps at your side (P5)
        Squads.Add(s);
        SnapSquad(s);
        return s;
    }

    public Unit Spawn(UnitType t, int team, Squad? s, Vector2 pos)
    {
        if (team == 0 && Options.OwnKinds?.GetValueOrDefault(t.Id) is { } mine) t = mine;
        // Each man takes the field with one of his troop's arms, all alike often; from the seed, so a replay arms him the same.
        if (t.Pool.Length > 0 && (uint)Rng.Mix(seed, Units.Count) % (t.Pool.Length + 1) is var at && at > 0) t = t.Pool[at - 1];
        var u = new Unit { Type = t, Index = Units.Count, Team = team, Squad = s, Home = s, Pos = pos, Hp = t.MaxHp, Ammo = t.Ammo, Anim = rng.NextSingle() * 2, Coat = rng.Next(Style.Coats.Length),
            Palette = Options.Palette[Math.Clamp(team, 0, 1)], Grit = GritOf(Units.Count), Mods = t.Mods,
            Rag = team == 1 ? Options.Rag : null };
        if (t.Mount != null) { u.Horse = t.Mount; u.HorseHp = t.Mount.Hp; } // horse stay in sieges (SE2)
        if (t.HasShield) { u.ShieldMaxHp = ShieldMaxHpOf(t); u.ShieldHp = u.ShieldMaxHp; }
        if (u.Horse?.Deck > 0) { SeatCrew(u); anyCrew = true; }
        anyAura |= t.HasAura;
        if (t.Flying) { flyers = true; u.Altitude = FlyHigh; } // a wyvern takes the field on the wing
        if (t.Wild && t.Has("web")) u.Spit = 1.5f + Units.Count % 5 * 0.5f; // spiders find their range before they spit
        KindleKnight(u);
        KindleHollow(u);
        Units.Add(u);
        return u;
    }

    /// Set by the bench (`--bench`): called at the end of each tick stage (index into <see cref="Stages"/>; -1 = tick start).
    /// The sim itself never reads a clock, so replays stay exact.
    public Action<int>? Probe;
    public static readonly string[] Stages = { "grid", "general", "sight", "squads", "think", "move", "lances", "arrows", "morale", "end" };
    void Mark(int stage) => Probe?.Invoke(stage);

    /// Run the battle on by `seconds` in steps of at most a sixtieth (fast forward runs several ticks a frame, so the sim
    /// keeps its usual step; docs/archive/COMBAT_QOL.md Q4). At most 8 steps: a long hitch is cut short rather than run in full.
    public void Advance(float seconds)
    {
        if (seconds <= 0) return;
        int steps = Math.Clamp((int)MathF.Ceiling(seconds * 60 - 0.01f), 1, 8);
        for (int i = 0; i < steps; i++) Update(seconds / steps);
    }

    public void Update(float dt)
    {
        Mark(-1);
        ApplyDirects(); // before recording, so a replay sees the order land on the same tick
        if (Recording != null) RecordFrame(dt);
        Sounds.Clear();
        Time += dt;
        tick++;
        BuildGrid();
        UpdateLastStand();
        RallyCooldown = MathF.Max(0, RallyCooldown - dt);
        UpdateCentroids();
        UpdateRings(); // places and turns round a lone foe (BattleRing.cs)
        CountMarks(); // who holds the captain as his mark (BattleNotice.cs)
        Mark(0);
        if (!scripted && !Options.Lesson && (generalTimer -= dt) <= 0)
        {
            generalTimer = 0.5f;
            General(1);
            if (Options.AutoPlayer || Squads.Any(q => q.AiControlled && q.Alive > 0)) General(0);
        }
        UpdateDivisions();
        UpdateEffects();
        UpdateAbilities(dt);
        Batter(dt);
        UpdateSiege(dt);
        if ((reinforceTimer -= dt) <= 0) { reinforceTimer = 1; Reinforce(); }
        RaiseDead(dt);
        UpdateBrood(dt);
        Mark(1);
        UpdateSight(dt);
        Mark(2);
        UpdateCalledHorse(dt);
        Resupply(dt);
        UpdateReliefs();
        foreach (var s in Squads) UpdateSquad(s, dt);
        UpdateDoctrines();
        Mark(3);
        foreach (var u in Units)
        {
            if (!u.Active) continue;
            u.HitFlash = MathF.Max(0, u.HitFlash - dt);
            u.Cooldown -= dt;
            u.ImpactCd -= dt;
            u.BraceCd -= dt;
            if (u.IsPlayer) UpdatePlayer(u, dt); else if (u.LeapAt >= 0) { } else if (Time < u.FrenzyUntil) Frenzied(u); else if (ThinkNow(u)) Think(u, dt);
            float couchTarget = u.Couched ? 1f : 0f;
            if (u.CouchBlend != couchTarget) u.CouchBlend = Approach(u.CouchBlend, couchTarget, (u.Couched ? 1f / 0.28f : 1f / 0.32f) * dt);
            TickAction(u, dt);
            if (u.Crew != null) UpdateCrew(u, dt);
            if (u.Pull > 0 && Time - u.PullHeld > 0.2f) u.Pull = 0; // lost his mark: the string goes slack
            Tire(u, dt);
            if (u.Type.Has("regen")) Regen(u, dt);
            if (u.Type.Has("onrush")) Rush(u);
            if (u.Type.Has("netter")) CastNet(u, dt);
            if (u.Poison > 0 || u.Type.Wild) UpdateBeast(u, dt); // poison, webs, flight (BattleMonsters.cs)
        }
        Mark(4);
        Move(dt);
        Mark(5);
        Braces();
        Lances();
        Mark(6);
        UpdateChampion(dt);
        UpdateKnights(dt);
        UpdateHollow(dt); // the Black Flame's foot: its tithe, its fire, its call (BattleHollow.cs)
        UpdateArrows(dt);
        UpdateBlazes();
        UpdateEngines(dt); // engines of war (BattleEngines.cs)
        Mark(7);
        UpdateMorale(dt);
        UpdateUrge(dt); // each man's itch to go in, or hang back (BattleUrge.cs)
        DrainPendingBarks(); // delayed command rebounds & brother replies (BattleVoice.cs): read-only
        UpdateAlerts(dt); // what needs you (BattleAlerts.cs): reads the sim, changes nothing
        UpdateHunt(dt); // the stand goal when four come for you (BattleHunt.cs)
        UpdateBanner(dt);
        UpdateRescue(dt);
        UpdateBout(dt); // a yard's own rules (BattleBout.cs)
        Mark(8);
        CheckEnd();
        Mark(9);
        Events.RemoveAll(e => Time - e.At > 6);
    }

    /// Deterministic live skill progress tracker for in-battle toasts (Pillar 3 P3.4).
    /// Matches Campaign.Skills.Raise diminishing-returns math; campaign SkillsAfterBattle remains authoritative at battle end.
    internal void AwardBattleSkill(string skill, float rawAmount)
    {
        if (!Options.TrackSkills || rawAmount <= 0) return;
        float mult = Options.SkillMult.GetValueOrDefault(skill, 1f);
        float now = liveSkills.GetValueOrDefault(skill);
        int before = (int)now;
        float gain = rawAmount * mult * Balance.Get().SkillPractice * MathF.Max(0.08f, MathF.Pow(1f - now / 115f, 1.5f));
        float after = MathF.Min(100f, now + gain);
        liveSkills[skill] = after;
        int next = (int)after;
        if (next > before) SkillToasts.Add(new SkillToast(skill, next, Time));
    }

    /// Each squad's bounding circle (Squad.Center, Radius), so distance questions can skip far squads.
    static void Bounds(Squad s)
    {
        var sum = Vector2.Zero;
        int n = 0;
        foreach (var u in s.Units) if (u.Active) { sum += u.Pos; n++; }
        if (n == 0) { s.Center = s.Anchor; s.Radius = 0; return; }
        s.Center = sum / n;
        float r = 0;
        foreach (var u in s.Units) if (u.Active) r = MathF.Max(r, Vector2.DistanceSquared(u.Pos, s.Center));
        s.Radius = MathF.Sqrt(r);
    }

    int tick;
    /// Men far from any enemy think every 4th tick (riders, and men within 25 m, every 2nd), spread by index so the work
    /// is even; men within 6 m of the enemy, or mid-action, think every tick. Deterministic, so replays still match.
    bool ThinkNow(Unit u) => u.EnemyDist < 6 || u.Action is not (UnitAction.None or UnitAction.Block) || u.Routing || u.Type.Flying
        || (tick + u.Index) % (u.EnemyDist < 25 || u.Mounted ? 2 : 4) == 0;

    void UpdateCentroids()
    {
        foreach (var s in Squads) Bounds(s);
        for (int t = 0; t < 2; t++)
        {
            var sum = Vector2.Zero;
            int n = 0;
            foreach (var u in Units) if (u.Team == t && u.Active && !u.Routing) { sum += u.Pos; n++; }
            if (n > 0) centroid[t] = sum / n;
        }
    }

    void UpdateSquad(Squad s, float dt)
    {
        s.Pressure *= MathF.Exp(-0.6f * dt);
        if (Vector2.DistanceSquared(s.Center, s.StillAt) > 6) { s.StillAt = s.Center; s.StillSince = Time; }
        if (s.Order != Order.Charge) s.Reckless = false; // a reckless charge ends with the charge
        s.Loosen = 1 + (1 - Terrain.GroundDefAt(s.Anchor).Order) * 0.5f; // bad ground opens the ranks (docs/archive/TERRAIN.md T2)
        s.Chasing = Chases(s);
        UpdatePath(s, dt);
        if (s.Target is { } foe && (foe.Alive == 0 || Broke(foe)))
        {
            if (HorseReinIn(s)) s.Target = null; // your horse ride back once the company they were sent at breaks (BattleWings.cs)
            else if (foe.Alive == 0) s.Target = null; // target broken: fall back to the nearest enemy
        }
        if (s.GroupPace > 0 && (s.Order != Order.Hold || Vector2.DistanceSquared(s.Center, s.Anchor) < 4f)) s.GroupPace = 0;
        if (s.Order == Order.Follow && Player.Active)
        {
            var toEnemy = centroid[1 - s.Team] - Player.Pos;
            if (toEnemy.LengthSquared() > 1) s.Front = Vector2.Normalize(toEnemy);
            int rank = SquadsOf(s.Team).TakeWhile(o => o != s).Count();
            s.Anchor = Player.Pos - s.Front * (3 + rank * 5); // squads queue up behind the player
        }
        int n = 0;
        foreach (var u in s.Units) if (u.Active && !u.Routing) n++;
        s.Alive = n;
        UpdateOrders(s); // queued steps and the standing rule (BattleQueue.cs)
        Skirmish(s);    // archers set to skirmish give ground to a closing foe (BattleSkirmish.cs)
        ChangeWeapons(s); // bows put up for blades (BattleEyries.cs)
        if (!s.RoutSounded && n > 0 && s.Units.Count(u => u.Active && u.Routing) > n) { s.RoutSounded = true; Sound(Cue.Rout, s.Centroid()); if (s.Team == 1) { Sound(Cue.Cheer, s.Centroid()); AwardBattleSkill("Tactics", 0.5f); } }
        Tactics(s);     // its own wits: refuse a flank, wrap, re-form (BattleTactics.cs)
        March(s, dt);   // the formation marches to its orders as a block (BattleMarch.cs)
        PlaceMen(s, n); // places in the ranks, and slots (BattleRanks.cs)
        Close(s, dt);   // a charging company closes as a body
        UpdateFormed(s, dt); // its order: lost and won back (BattleDrill.cs)
        if (tick % 60 == 0) TipCompany(s); // a company whose men have lunged one by one goes in as a body (BattleUrge.cs)
    }

    /// Nearest active, non-routing enemy; restricted to squad `only` when given.
    (Unit? unit, float dist) Nearest(Unit u, Squad? only = null) => NearestFast(u, only);

    /// Spears set their points whenever they are standing (whatever the order); other foot need to be holding tight.
    internal static bool CanBrace(Unit b) =>
        !b.Mounted && !b.Routing && b.Squad is { } s && s.Formation != Formation.Loose
        && (b.Type.Class == UnitClass.Skirmisher || s.Formation is Formation.ShieldWall or Formation.Square
            || (b.Type.Class == UnitClass.Infantry && s.Order == Order.Hold));

    bool Braced(Unit b) => CanBrace(b) && b.Action is UnitAction.None or UnitAction.Block && b.Vel.LengthSquared() < 1 && InOrder(b);

    /// Can a man keep his place in the ranks here? Not in a wood or deep water (Data/ground.json `order` below 0.6):
    /// no braced points, no locked shields.
    bool InOrder(Unit u) => Terrain.GroundDefAt(u.Pos).Order >= 0.6f || AtHome(u);

    /// A man's reach on this ground: a long weapon (past 2 m) loses part of its length among trees (ground `reach`).
    float ReachOf(Unit u)
    {
        float r = u.Type.Reach;
        return r <= 2 ? r : 2 + (r - 2) * Terrain.GroundDefAt(u.Pos).Reach;
    }

    AttackDir RandomSwing(Unit u) => u.Type.Class is UnitClass.Skirmisher or UnitClass.Cavalry
        ? (rng.Next(4) == 0 ? AttackDir.Overhead : AttackDir.Thrust)
        : (AttackDir)rng.Next(4);

    void StartSwing(Unit u, Unit target, AttackDir? forcedDir = null)
    {
        u.Action = UnitAction.Windup;
        u.ActionTimer = u.Type.Windup * (Raging(u) ? RageWindup : 1); // a wounded bear lashes out quicker
        u.WindupDuration = u.ActionTimer;
        u.Target = target;
        if (u.Type.SidearmDamage > 0 && !u.IsPlayer) u.SidearmUntil = Time + u.ActionTimer + 1.5f; // the knife comes out (drawn by the puppets)
        u.Swing = u.Type.ThrustOnly || IsLance(u) ? AttackDir.Thrust : forcedDir ?? (FightTier(u) >= 3 && !u.Type.Look.Beast && !u.Type.Huge ? SmartSwingDir(u, target) : StyleSwing(u) ?? RandomSwing(u));
        u.ClearHits();
        u.Morphed = false;
        u.Bounced = false;
        u.Face(target.Pos - u.Pos);
        u.Stamina = MathF.Max(0, u.Stamina - 3);
        StyleSwingStarts(u);
    }

    /// Reserves march on when the side's strength on the field drops: from behind its own lines.
    void Reinforce()
    {
        for (int team = 0; team < 2; team++)
        {
            if (reserves[team].Count == 0) continue;
            int onField = Units.Count(u => u.Team == team && u.Active && !u.Routing && !u.IsLeader);
            int started = Squads.Where(s => s.Team == team && s.Company != null).Sum(s => s.StartCount);
            bool thin = onField <= started * 0.6f || Time >= 600;
            int i = thin ? 0 : -1;
            if (i < 0) continue;
            var (c, role) = reserves[team][i];
            reserves[team].RemoveAt(i);
            var t = Troops.Get(c.Troop);
            MarchOn(team, c, role);
            Log(team == 0 ? $"Reinforcements: {t.Name} join the fight!" : $"Enemy reinforcements: {t.Name}!");
        }
    }

    /// What happened, company by company, for the campaign: who stands, who fled, who fell, and whom they killed.
    public BattleResult Result()
    {
        var list = new List<CompanyResult>();
        foreach (var s in Squads.Where(s => s.Company != null && s.SplitFrom == null)) // a split half reports with its company
        {
            var men = Units.Where(u => u.Home == s && !u.Hero).ToList();
            var kin = Squads.Where(o => Root(o) == s).ToList();
            var byTier = new int[8];
            foreach (var o in kin) for (int i = 0; i < 8; i++) byTier[i] += o.KillsByTier[i];
            var stacks = men.GroupBy(u => u.Type.Id).Select(g => new StackResult(g.Key, g.Count(),
                Standing: g.Count(u => u.Active && !u.Routing), Fled: g.Count(u => u.Fled || (u.Active && u.Routing)), Fallen: g.Count(u => u.Dead))).ToList();
            int fled = men.Count(u => u.Fled || (u.Active && u.Routing));
            var named = men.Where(u => u.SoldierId != 0).Select(u => new NamedResult(u.SoldierId, u.Kills, u.Dead, u.Fled || (u.Active && u.Routing), u.FelledLeader, u.Saved)).ToList();
            var best = men.Where(u => u.SoldierId == 0).OrderByDescending(u => u.FelledLeader).ThenByDescending(u => u.Kills).FirstOrDefault();
            int start = men.Count; // StartCount moves with a fold; the men who began in it do not
            list.Add(new CompanyResult(s.Team, s.Company!.Id, start,
                Standing: men.Count(u => u.Active && !u.Routing),
                Fled: fled,
                Fallen: men.Count(u => u.Dead),
                Kills: byTier.Sum(), KillsByTier: byTier, Deployed: true, Stacks: stacks, HorseKills: kin.Sum(o => o.HorseKills),
                Routed: fled * 2 > start || kin.Any(o => o.RoutSounded), HeroFell: s.Units.Any(u => u.Hero && u.Dead),
                Named: named, BestKills: best?.Kills ?? 0, BestTroop: best?.Type.Id ?? "", BestFelledLeader: best?.FelledLeader == true));
        }
        for (int team = 0; team < 2; team++)
            foreach (var (c, _) in reserves[team])
                list.Add(new CompanyResult(team, c.Id, c.Count, c.Count, 0, 0, 0, new int[8], Deployed: false,
                    Stacks: c.Stacks.Select(x => new StackResult(x.Troop, x.Count, x.Count, 0, 0)).ToList()));
        bool blunt = Options.Tournament || Options.Duel; // the lists and single combat: a fall is a yield
        var captain = Player.Dead || Options.PlayerWounded || FoughtOn ? (Winner == 1 && !blunt ? LeaderFate.Captured : LeaderFate.Wounded) : LeaderFate.Unhurt;
        var foeLeader = EnemyCaptain.Dead ? (Options.Tournament ? LeaderFate.Unhurt : Options.Duel ? LeaderFate.Wounded : LeaderFate.Slain) : LeaderFate.Unhurt;
        int horses = LooseHorses.Count(h => h.Team == 1);
        return new BattleResult(Winner, Time, list, captain, foeLeader, Winner == 0 ? horses : 0, PlayerKills, SaddleKills, ArrowKills, LanceHits, ArrowHits, Parries, Ripostes)
        {
            Goals = Goals.Select(g => g.Id).ToList(), GoalsMet = GoalsMet(), GoalTexts = Goals.Select(GoalText).ToList(), Omen = OmenRaised, BlackCasts = BlackCasts, Workings = Workings, Corruption = CorruptionRaised, MadSpells = MadSpells, RelicRaised = RelicRaised, BrokeThrough = BrokeThrough, StandardTaken = Winner == 0 && FoeStandard.Taken, StandardLost = BannerTaken, Wonders = Wonders.ToList(),
        };
    }

    /// The gap between squad s and the nearest active man of `team`. Exact, but squads whose bounding circles
    /// are already further than the best gap found are skipped (this runs for every company, twice a second).
    float GapTo(Squad s, int team)
    {
        float best = float.MaxValue;
        void Pair(Unit b) { foreach (var a in s.Units) if (a.Active) best = MathF.Min(best, Vector2.DistanceSquared(a.Pos, b.Pos)); }
        foreach (var e in Squads.Where(e => e.Team == team && e.Units.Any(u => u.Active)).OrderBy(e => Vector2.Distance(e.Center, s.Center) - e.Radius))
        {
            float lb = Vector2.Distance(e.Center, s.Center) - e.Radius - s.Radius;
            if (lb > 0 && lb * lb >= best) break;
            foreach (var b in e.Units) if (b.Active) Pair(b);
        }
        if (Player.Team == team && Player.Active) Pair(Player);
        return MathF.Sqrt(best);
    }

    /// Give up the field: the battle ends as a defeat, and your men on the field count as fled (they live).
    public void Withdraw()
    {
        if (Winner >= 0) return;
        if (Recording != null) withdrawRequested = true;
        Winner = 1;
        foreach (var u in Units) if (u.Team == 0 && u.Active && !u.IsPlayer) u.Routing = true;
        Log("You sound the retreat.");
    }

    void CheckEnd()
    {
        if (Winner >= 0 || Options.Lesson) return;
        if (CheckSiegeEnd()) return;
        if (CheckVigilWave()) return;
        for (int t = 0; t < 2; t++)
        {
            if (Units.Any(u => u.Team == t && u.Active && !u.Routing) || reserves[t].Count > 0 && Units.Any(u => u.Team == t && u.Active && u.Routing)) continue;
            Winner = 1 - t;
            Log(Winner == 0 ? "Victory! The field is yours." : "Defeat. Your army is broken.");
            if (Winner == 0) SpeakVictory();
            return;
        }
    }
}

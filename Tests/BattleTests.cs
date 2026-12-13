using Microsoft.Xna.Framework;

namespace Ironfield;

/// Self-tests of the battle sim: mechanics scenarios (charges, parries, flanks, cavalry, ranged), troops, sprites, full battles, replays.
public static partial class SelfTest
{
    /// A cut lands with the edge: through every swing the edge faces the way the striking end is moving (drawing only).
    static void EdgeLeadsBlow()
    {
        foreach (var (grip, weapon) in new[] { (Grip.One, "axe"), (Grip.One, "sword"), (Grip.Two, "daneaxe"), (Grip.Two, "greatsword"), (Grip.Pole, "halberd") })
            foreach (var dir in new[] { AttackDir.Overhead, AttackDir.Right, AttackDir.Left })
                foreach (bool mounted in new[] { false, true })
                {
                    if (grip == Grip.Pole && (mounted || dir != AttackDir.Overhead)) continue; // those are thrusts
                    var (_, raise, strike) = Puppet.Keys(grip, dir, mounted, false);
                    Puppet.Key At(float f) => new(raise.Alpha + (strike.Alpha - raise.Alpha) * f, raise.Pitch + (strike.Pitch - raise.Pitch) * f,
                        raise.Yaw + (strike.Yaw - raise.Yaw) * f, raise.Reach + (strike.Reach - raise.Reach) * f);
                    Vector3 Tip(Puppet.Key k) => Hand(k) + Puppet.WeaponDirOf(k.Pitch, k.Yaw) * 0.8f;
                    static Vector3 Hand(Puppet.Key k) => Puppet.WeaponDirOf(k.Alpha - 90, k.Yaw) * 0.6f * k.Reach;
                    for (float f = 0.1f; f < 0.95f; f += 0.1f)
                    {
                        var k = At(f);
                        var edge = Puppet.SwingEdge(raise, strike, k, 1);
                        var axis = Puppet.WeaponDirOf(k.Pitch, k.Yaw);
                        var v = Tip(At(f + 0.01f)) - Tip(At(f - 0.01f));
                        v -= axis * Vector3.Dot(v, axis);
                        Check(edge != Vector3.Zero && Vector3.Dot(edge, Vector3.Normalize(v)) > 0.95f, $"{weapon} {dir} mounted {mounted}: the edge leads the blow at {f:0.0}");
                    }
                }
    }

    /// Animation curves and poses (docs/archive/VISUALS.md V1-V2): easing keeps its ends, a windup ends raised, a strike overshoots,
    /// and the drawn pose never touches the sim (a killed man only remembers where the blow came from).
    static void Animation()
    {
        foreach (var f in new Func<float, float>[] { Ease.In, Ease.Out, Ease.OutCubic, Ease.InOut, t => Ease.OutBack(t), t => Ease.Spring(t) })
            Check(MathF.Abs(f(0)) < 0.01f && MathF.Abs(f(1) - 1) < 0.02f, "easing curves run from 0 to 1");
        for (float t = 0; t < 1; t += 0.05f) Check(Ease.InOut(t + 0.05f) >= Ease.InOut(t) && Ease.Out(t + 0.05f) >= Ease.Out(t), "InOut and Out never go back");
        Check(Ease.OutBack(0.6f) > 1, "OutBack overshoots (the follow-through)");
        Check(Ease.Kick(0) == 0 && Ease.Kick(1) < 0.01f && Ease.Kick(0.25f) > 0.5f, "a kick rises and falls back");
        Check(Ease.Hash(1) != Ease.Hash(2) && Ease.Hash(7) == Ease.Hash(7), "the per-man phase is stable and varied");
        var b = Battle.Empty(1);
        var horseBow = b.AddSquad(0, Troops.Get("kheshig_riders"), 1, new Vector2(30, 0), 1, Vector2.UnitY).Units[0];
        horseBow.Pull = 0.6f; horseBow.Vel = Vector2.UnitY * 7;
        Check(Puppet.PoseOf(horseBow, 1, 0.5f) is { Aim: true, Draw: > 0.3f }, "a horse archer draws his bow at the gallop");
        horseBow.Pull = 0; horseBow.Cooldown = 0.5f; horseBow.Ammo--; horseBow.EnemyDist = 10;
        Check(Puppet.PoseOf(horseBow, 1, 0.5f) is { Aim: true, Draw: 0 }, "and reaches for the next arrow between shots");
        var u = b.AddSquad(0, UnitType.Shieldman, 1, Vector2.Zero, 1, Vector2.UnitY).Units[0];
        var (_, raise, strike) = Puppet.Keys(Look.GripOf(u.Type.Look.Weapon), AttackDir.Right);
        u.Action = UnitAction.Windup; u.Swing = AttackDir.Right; u.ActionTimer = u.Type.Windup * 0.1f;
        Check(MathF.Abs(Puppet.PoseOf(u, 1, 0.5f).ArmA - raise.Alpha) < 1, "the windup holds at the top");
        u.Action = UnitAction.Recover; u.ActionTimer = u.Type.Recover * (1 - 0.15f);
        float through = Puppet.PoseOf(u, 1, 0.5f).Yaw;
        Check(through < strike.Yaw, $"the strike swings past its mark ({through:0} < {strike.Yaw:0})");
        u.Action = UnitAction.None; u.Routing = true;
        Check(!Puppet.PoseOf(u, 1, 0.5f).Armed, "a routed man has thrown his weapon away");
        var two = b.AddSquad(0, Troops.Get("greatswords"), 1, new Vector2(4, 0), 1, Vector2.UnitY).Units[0];
        Check(Puppet.PoseOf(two, 1, 0.5f).TwoHand, "a greatsword is held in both hands");
        Check(!Puppet.PoseOf(b.AddSquad(0, Troops.Get("oasis_levy"), 1, new Vector2(6, 0), 1, Vector2.UnitY).Units[0], 1, 0.5f).TwoHand,
            "a spear with a shield is held in one hand");
        var rider = b.AddSquad(0, Troops.Get("sand_raiders"), 1, new Vector2(8, 0), 1, Vector2.UnitY).Units[0];
        rider.Action = UnitAction.Recover; rider.Swing = AttackDir.Thrust; rider.ActionTimer = rider.Type.Recover * 0.8f;
        Check(Puppet.PoseOf(rider, 1, 0.2f).WeapB < 0, "a sword in the saddle cuts down, it does not thrust");
        var xbow = b.AddSquad(0, Troops.Get("crossbowmen"), 1, new Vector2(10, 0), 1, Vector2.UnitY).Units[0];
        xbow.Ammo = 5; xbow.EnemyDist = 20; xbow.Cooldown = 3;
        Check(Puppet.PoseOf(xbow, 1, 0.5f).Haul >= 0, "a crossbowman spans his bow between shots");
        xbow.Cooldown = 0.01f;
        Check(Puppet.PoseOf(xbow, 1, 0.5f) is { Aim: true, Draw: > 0.95f, Haul: < 0 }, "then levels it at the shoulder");
        var jav = b.AddSquad(0, Troops.Get("dune_skirmishers"), 1, new Vector2(12, 0), 1, Vector2.UnitY).Units[0];
        jav.Ammo = 3; jav.EnemyDist = 15; jav.Cooldown = 0.1f;
        Check(Puppet.PoseOf(jav, 1, 0.5f).ArmA > 160, "a javelin is drawn back over the shoulder");
        jav.Action = UnitAction.Recover; jav.ActionTimer = 0.1f;
        Check(Puppet.PoseOf(jav, 1, 0.5f).Empty, "and leaves the hand");
        var mage = b.AddSquad(0, Troops.Get("hedge_witches"), 1, new Vector2(14, 0), 1, Vector2.UnitY).Units[0];
        mage.CastStart = 0.5f; mage.CastFire = 2;
        Check(Puppet.PoseOf(mage, 1.5f, 0.5f) is { Cast: > 0 and < 1, ArmA: > 120 }, "a caster lifts his staff as he gathers a spell");
        var wall = b.AddSquad(0, UnitType.Shieldman, 1, new Vector2(16, 0), 1, Vector2.UnitY).Units[0];
        wall.Squad!.Formation = Formation.ShieldWall;
        Check(Puppet.PoseOf(wall, 1, 0.5f) is { ShieldUp: true, Crouch: > 0 }, "a shield wall crouches behind its shields");
        var pike = b.AddSquad(0, Troops.Get("league_pikes"), 1, new Vector2(18, 0), 1, Vector2.UnitY).Units[0];
        float upright = Puppet.PoseOf(pike, 1, 0.5f).WeapB;
        pike.EnemyDist = 7; pike.Rank = 0;
        Check(Puppet.PoseOf(pike, 1, 0.5f).WeapB < upright - 40, "the front rank sets its pikes at a foe close by");
        pike.Rank = 4;
        Check(Puppet.PoseOf(pike, 1, 0.5f).WeapB > upright - 10, "the ranks behind hold theirs up");
        var bow = b.AddSquad(0, Troops.Get("longbowmen"), 4, new Vector2(20, 0), 2, Vector2.UnitY).Units[0];
        bow.Ammo = 5; bow.EnemyDist = 20; bow.Rank = 0; bow.Squad!.Alive = 4;
        Check(Puppet.PoseOf(bow, 1, 0.5f).Kneel, "the front rank of bows kneels to shoot");
        var foe = b.AddSquad(1, UnitType.Shieldman, 1, new Vector2(0, 2), 1, -Vector2.UnitY).Units[0];
        b.Kill(foe, u);
        Check(foe.Dead && foe.DiedFrom == u.Pos, "a dead man remembers where the blow came from");
        // Idle life, reactions, riders and falls (A5-A6).
        var kinds = new HashSet<int>();
        for (int i = 0; i < 200; i++) kinds.Add(Puppet.IdleOf(i, 30).Kind);
        Check(kinds.SetEquals(new[] { 0, 1, 2, 3 }), "men at ease take up every idle, and some none");
        var ease = b.AddSquad(0, Troops.Get("men_at_arms"), 1, new Vector2(24, 0), 1, Vector2.UnitY).Units[0];
        ease.EnemyDist = float.MaxValue;
        int look = Enumerable.Range(0, 5000).First(i => Puppet.IdleOf(i, 30) is (2, > 0.99f));
        ease.Index = look;
        Check(Puppet.PoseOf(ease, 30, 0.5f).Look != 0, "a man at ease looks round");
        ease.EnemyDist = 10;
        Check(Puppet.PoseOf(ease, 30, 0.5f).Look == 0, "but not with a foe close");
        ease.HitFlash = 0.09f; ease.HitFrom = ease.Pos + new Vector2(-3, 0);
        Check(Puppet.PoseOf(ease, 30, 0.5f).LeanX != 0, "a blow from the side knocks him sideways");
        ease.HitFlash = 0; ease.ThrownAt = 29.8f;
        Check(Puppet.PoseOf(ease, 30, 0.5f).LeanZ > 40, "a man whose horse fell is pitched forward");
        var knight = b.AddSquad(1, Troops.Get("demi_lancers"), 1, new Vector2(26, 0), 1, -Vector2.UnitY).Units[0];
        b.Kill(knight, u);
        Check(knight.DiedFall == Fall.Saddle, "a rider killed in the saddle slides from it");
        var cut = b.AddSquad(1, UnitType.Shieldman, 1, u.Pos + new Vector2(1, 0), 1, -Vector2.UnitY).Units[0];
        u.Swing = AttackDir.Left;
        b.Kill(cut, u);
        Check(cut.DiedFall == Fall.Cut, "a man killed by a side cut is spun round");
    }

    /// Lethal edged cuts can sever heads or arms deterministically (without touching battle rng);
    /// pooled Verlet ragdolls conform to terrain, skip severed constraints, spray arterial blood, and sleep cleanly.
    static void SeverAndRagdoll()
    {
        var b = Battle.Empty(19);
        var p = b.Player;
        p.Pos = Vector2.Zero;
        p.Power = 1.4f;
        int heads = 0, arms = 0, helms = 0;
        for (int i = 0; i < 60; i++)
        {
            var foe = b.AddSquad(1, UnitType.Shieldman, 1, new Vector2(1.2f, 0), 1, -Vector2.UnitX).Units[0];
            p.Swing = i % 3 == 0 ? AttackDir.Overhead : (i % 3 == 1 ? AttackDir.Left : AttackDir.Right);
            b.Kill(foe, p);
            if ((foe.DiedSever & Sever.Head) != 0) heads++;
            if ((foe.DiedSever & (Sever.RightArm | Sever.LeftArm)) != 0) arms++;
            if ((foe.DiedSever & Sever.HelmLost) != 0) helms++;
        }
        Check(heads > 0 && arms > 0, $"player edged cuts produce both decapitations ({heads}) and arm amputations ({arms})");

        // Thrusts never sever heads or arms.
        p.Swing = AttackDir.Thrust;
        int thrustSevers = 0;
        for (int i = 0; i < 20; i++)
        {
            var foe = b.AddSquad(1, UnitType.Shieldman, 1, new Vector2(1.2f, 0), 1, -Vector2.UnitX).Units[0];
            b.Kill(foe, p);
            if ((foe.DiedSever & (Sever.Head | Sever.RightArm | Sever.LeftArm)) != 0) thrustSevers++;
        }
        Check(thrustSevers == 0, "thrusts never sever heads or arms");

        // Verlet ragdoll with decapitation: head detaches from neck, stays finite, sprays blood, and lands on terrain.
        var pool = new RagdollPool();
        var victim = b.AddSquad(1, UnitType.Shieldman, 1, new Vector2(3, 2), 1, -Vector2.UnitX).Units[0];
        victim.Dead = true;
        victim.DiedAt = 1.0f;
        victim.DiedFrom = Vector2.Zero;
        victim.DiedFall = Fall.Cut;
        victim.DiedSever = Sever.Head | Sever.RightArm;
        // He was last drawn leaning well forward: the ragdoll starts from that, not from a standing pose.
        var drawn = new Vector3[RagdollPool.RootL];
        var at = new Vector3(victim.Pos.X, b.Terrain.Height(victim.Pos), victim.Pos.Y);
        for (int side = 0; side < 2; side++)
        {
            float x = side == 0 ? -0.2f : 0.2f;
            drawn[RagdollPool.ShL + side] = at + new Vector3(x, 1.0f, 0.7f);
            drawn[RagdollPool.ElL + side] = at + new Vector3(x, 0.75f, 0.8f);
            drawn[RagdollPool.HaL + side] = at + new Vector3(x, 0.5f, 0.9f);
            drawn[RagdollPool.HipL + side] = at + new Vector3(x * 0.5f, 0.8f, 0);
            drawn[RagdollPool.KnL + side] = at + new Vector3(x * 0.5f, 0.4f, 0.1f);
            drawn[RagdollPool.FtL + side] = at + new Vector3(x * 0.5f, 0, 0);
        }
        victim.Motion = new Motion { Seen = drawn, SeenMask = Motion.SeenAll, SeenAt = victim.DiedAt };
        var rag = pool.Spawn(victim, b.Terrain, Vector2.Zero, 1.0f, 1.0f, hasWeapon: true, hasShield: true, heavy: true);
        int sprays = 0, lands = 0;
        Check(rag.J[RagdollPool.Neck].Z - at.Z > 0.5f, "ragdoll starts from the pose he was last drawn in");
        for (int i = 0; i < 60 * 3; i++)
            pool.Update(1f / 60f, b.Terrain, (_, _) => sprays++, (_, _) => lands++);

        Check(pool.TryGet(victim.Index, out var found) && found == rag, "ragdoll pool looks up active unit by index");
        Check(sprays > 10, $"severed ragdoll emits arterial blood sprays ({sprays})");
        Check(lands == 1, "ragdoll triggers landing splat once");
        float headDist = Vector3.Distance(rag.J[RagdollPool.Head], rag.J[RagdollPool.Neck]);
        float armDist = Vector3.Distance(rag.J[RagdollPool.RootR], rag.J[RagdollPool.ShR]);
        Check(headDist > 0.45f, $"severed head separates from neck ({headDist:0.00}m)");
        Check(armDist > 0.35f, $"severed right arm separates from shoulder ({armDist:0.00}m)");
        for (int i = 0; i < RagdollPool.JointCount; i++)
        {
            var j = rag.J[i];
            Check(float.IsFinite(j.X) && float.IsFinite(j.Y) && float.IsFinite(j.Z), "all ragdoll joints stay finite");
            float g = b.Terrain.Height(new Vector2(j.X, j.Z));
            Check(j.Y >= g + 0.06f, "all ragdoll joints rest a body's thickness above terrain");
        }
    }

    /// Javelin men throw what they carry as the foe comes on, then close with the last one in hand (docs/archive/ANIMATION_ROSTER.md R1).
    /// An archer pulls before he looses, and shoots no faster than one arrow in three seconds.
    static void ArchersDraw()
    {
        var b = Battle.Empty(5);
        var bows = b.AddSquad(0, Troops.Get("poachers"), 6, Vector2.Zero, 6, Vector2.UnitY);
        b.AddSquad(1, Troops.Get("brigands"), 6, new Vector2(0, 30), 6, -Vector2.UnitY);
        var man = bows.Units[0];
        int ammo = man.Ammo, shots = 0;
        float first = -1, pulled = 0;
        for (int i = 0; i < 60 * 12; i++)
        {
            b.Update(1 / 60f);
            pulled = MathF.Max(pulled, man.Pull);
            if (man.Ammo < ammo) { shots++; ammo = man.Ammo; if (first < 0) first = b.Time; }
        }
        Check(pulled > 0.8f && first >= 1.1f, $"he pulls the string before the first arrow (loosed at {first:0.0} s)");
        Check(shots is >= 1 and <= 4, $"no faster than an arrow in three seconds ({shots} in 12 s)");
    }

    /// A shaft has to clear the ground between: a bow lobs it over a crest, a crossbow holds its bolt.
    static void NoShotThroughHills()
    {
        var g = TerrainParams.Hills with { Layouts = new[] { FieldLayout.Ridge }, HillsMin = 0, HillsMax = 0 };
        var none = new ArmySpec("a", 1, new List<Company>());
        (int shots, int shortOf) Volley(string shooters)
        {
            var b = new Battle(13, none, none, new BattleOptions { Ground = g });
            float side = b.Terrain.RidgeSide == 0 ? -1 : 1, z = b.Terrain.RidgeZ;
            var bows = b.AddSquad(0, Troops.Get(shooters), 6, new Vector2(0, z - side * 24), 6, Vector2.UnitY * side);
            var foes = b.AddSquad(1, Troops.Get("brigands"), 6, new Vector2(0, z + side * 16), 6, -Vector2.UnitY * side);
            bows.Order = foes.Order = Order.Hold;
            b.EnemyCaptain.Pos = new Vector2(8, z + side * 16); // their captain with them, not standing on the crest
            var men = foes.Units.Append(b.EnemyCaptain).Distinct().ToArray();
            var stand = men.Select(u => u.Pos).ToArray(); // they stay behind the crest, whatever their general says
            int shots = 0, shortOf = 0;
            var seen = new HashSet<Projectile>();
            var done = new HashSet<Projectile>();
            for (int i = 0; i < 60 * 10; i++)
            {
                for (int k = 0; k < stand.Length; k++) men[k].Pos = stand[k];
                b.Player.Pos = new Vector2(-8, z + side * 8); // your own eyes on the crest: the company knows they are there
                b.Update(1 / 60f);
                foreach (var p in b.Arrows)
                {
                    if (p.Shooter.Team != 0 || p.Vel.Z * side < 0) continue; // only what flies over the ridge, not at a leader behind them
                    if (seen.Add(p)) shots++;
                    if (p.Stuck >= 0 && done.Add(p) && side * (stand[0].Y - p.Pos.Z) > 8) shortOf++;
                }
            }
            var crest = Enumerable.Range(0, 40).Max(i => b.Terrain.Height(new Vector2(0, z + side * (i - 24))));
            Console.WriteLine($"  {shooters}: ground {b.Terrain.Height(new Vector2(0, z - side * 24)):0.0} to {b.Terrain.Height(new Vector2(0, z + side * 16)):0.0}, crest {crest:0.0}, {shots} shafts, {shortOf} short");
            return (shots, shortOf);
        }
        var bow = Volley("poachers");
        var crossbow = Volley("crossbowmen");
        Check(bow.shots > 0 && bow.shortOf <= bow.shots / 6, "bows lob over a crest instead of shooting into it");
        Check(crossbow.shots == 0, "a flat-shooting weapon holds its bolt when the hill is in the way");
    }

    /// A gonne's ball shakes the men about where it strikes, hit or not, and nobody far off.
    static void GunshotShakes()
    {
        var b = Battle.Empty(9);
        var gunner = b.AddSquad(0, Troops.Get("qadir_spears"), 1, new Vector2(0, -20), 1, Vector2.UnitY).Units[0];
        var near = b.AddSquad(1, Troops.Get("brigands"), 1, new Vector2(1, 0), 1, -Vector2.UnitY).Units[0];
        var far = b.AddSquad(1, Troops.Get("brigands"), 1, new Vector2(30, 0), 1, -Vector2.UnitY).Units[0];
        float n = near.Morale, f = far.Morale;
        b.Update(1 / 60f); // fills the grid
        n = near.Morale; f = far.Morale;
        b.Arrows.Add(new Projectile { Shooter = gunner, Powder = true, Pos = new(0, b.Terrain.Height(Vector2.Zero) + 0.01f, 0), Vel = new(0, -20, 0) });
        b.Update(1 / 60f);
        Check(near.Morale < n - 3 && far.Morale >= f - 0.1f, $"the shot shakes the men beside it ({n - near.Morale:0.0}, {f - far.Morale:0.0})");
    }

    /// Thrown gear does more than wound: pots leave fire, nets hold, harpoons drag.
    static void ThrownGear()
    {
        foreach (var (id, tag) in new[] { ("naffatun", "burns"), ("fire_tower", "burns"), ("lasso_men", "snares"), ("dune_skirmishers", "hooks") })
        {
            var type = Troops.Get(id);
            if (tag == "hooks") // no troop carries the harpoon since the outlaw tree was cut: a javelin man takes one up
            {
                type = type.Clone();
                type.Look = type.Look with { Weapon = "harpoon" };
            }
            var b = Battle.Empty(9);
            var us = b.AddSquad(0, type, 8, Vector2.Zero, 8, Vector2.UnitY);
            var them = b.AddSquad(1, Troops.Get("brigands"), 12, new Vector2(0, 11), 6, -Vector2.UnitY);
            Check(Battle.Throws(us.Units[0], tag), $"{id} throws what {tag}");
            bool seen = false;
            for (int i = 0; i < 60 * 10 && !seen; i++)
            {
                b.Update(1 / 60f);
                seen = tag == "burns" ? b.Blazes.Count > 0
                    : them.Units.Any(u => u.Action == UnitAction.Stagger && u.ActionTimer > (tag == "snares" ? 1.5f : 0.4f));
            }
            Check(seen, $"{id}: the throw takes effect");
        }
    }

    /// A pack beast's two crew mark, throw and fall on their own; the driver throws nothing while they can.
    static void PackBeastCrew()
    {
        var b = Battle.Empty(9);
        var tower = b.AddSquad(0, Troops.Get("fire_tower"), 1, Vector2.Zero, 1, Vector2.UnitY);
        var them = b.AddSquad(1, Troops.Get("brigands"), 12, new Vector2(0, 14), 6, -Vector2.UnitY);
        var beast = tower.Units[0];
        Check(beast.Crew is { Length: 2 }, "the platform is manned");
        int full = beast.Type.Ammo;
        for (int i = 0; i < 60 * 12; i++) b.Update(1 / 60f);
        Check(beast.Crew!.All(m => m.Ammo < full), "each of the crew throws his own pots");
        Check(beast.Crew!.All(m => m.Hp > 0), "both stand while nothing shoots at them");
        var man = beast.Crew![0];
        man.Hp = 1;
        var h = b.Terrain.Height(beast.Pos) + man.Deck + 1;
        b.Arrows.Add(new Projectile { Pos = new(man.Pos.X, h, man.Pos.Y + 0.4f), Vel = new(0, 0.2f, -30), Shooter = them.Units[0], Damage = 40, Kind = Grip.Bow });
        b.Update(1 / 60f);
        Check(man.Hp <= 0 && beast.Hp > 0, "an arrow at the platform takes a crewman, not the driver");
        Check(beast.Crew!.Length == 2 && b.Units.Count(u => u.Team == 0 && u.Type.Id == "fire_tower") == 1, "the crew are not extra men on the roll");
    }

    static void PackBeastsKeepApart()
    {
        var b = Battle.Empty(5);
        var towers = b.AddSquad(0, Troops.Get("fire_tower"), 3, Vector2.Zero, 3, Vector2.UnitY);
        b.AddSquad(1, Troops.Get("brigands"), 1, new Vector2(0, 90), 1, -Vector2.UnitY);
        for (int i = 0; i < 60 * 8; i++) b.Update(1 / 60f);
        var u = towers.Units;
        float near = Math.Min(Vector2.Distance(u[0].Pos, u[1].Pos), Math.Min(Vector2.Distance(u[1].Pos, u[2].Pos), Vector2.Distance(u[0].Pos, u[2].Pos)));
        Check(near > 3.5f, $"great beasts do not stand inside each other ({near:0.0} m)");
    }

    static void Javelins()
    {
        var b = Battle.Empty(3);
        var jav = b.AddSquad(0, Troops.Get("dune_nomads"), 12, new Vector2(0, -12), 6, Vector2.UnitY);
        var foe = b.AddSquad(1, Troops.Get("brevon_fyrd"), 12, new Vector2(0, 12), 6, -Vector2.UnitY);
        jav.Order = foe.Order = Order.Charge; jav.Target = foe; foe.Target = jav;
        bool flew = false;
        for (int i = 0; i < 60 * 20 && !flew; i++) { b.Update(1 / 60f); flew |= b.Arrows.Any(a => a.Kind == Grip.Thrown && a.Stuck < 0); }
        Check(flew, "javelins fly as javelins");
        for (int i = 0; i < 60 * 25; i++) b.Update(1 / 60f);
        Check(jav.Units.Where(u => u.Active).All(u => u.Ammo < jav.Units[0].Type.Ammo), "every javelin man has thrown");
        Check(b.Units.Any(u => u.Team == 1 && u.Dead), "the javelins and the spears kill");
    }

    /// A gallop into loose infantry hurts it; a braced spear line hurts the horse instead.
    static void Charge()
    {
        var b = Battle.Empty(1);
        var l = Lancer(b);
        var foot = b.AddSquad(1, UnitType.Shieldman, 1, Vector2.Zero, 1, -Vector2.UnitY);
        foot.Loose = true; // not braced
        var f = foot.Units[0];
        Run(b, 3);
        Check(f.Hp < f.Type.MaxHp, "couched lance / trample hurts unbraced infantry");
        Check(l.Mounted && l.HorseHp == l.Horse!.Hp, "an unbraced man does not hurt the horse");

        b = Battle.Empty(2);
        l = Lancer(b);
        var spear = b.AddSquad(1, UnitType.Spearrunner, 1, Vector2.Zero, 1, -Vector2.UnitY).Units[0];
        Run(b, 3);
        Check(!l.Mounted || l.HorseHp < UnitType.Lancer.Mount!.Hp, "a braced spear catches the horse");
        Check(spear.Active, "the braced spearman survives the charge");
    }

    /// Balance guards: a horse is not a free win, and a broken company can come back instead of always dissolving.
    /// A formed foot company is a wall to horse: knights sent at the archers behind it are held up at the line, and only
    /// a few get through, so the bows are not ridden down. Loose or broken foot lets them through.
    /// Every action has a key and a label for the controls screen; the captain's ring holds each of its things once,
    /// and its key shares the couch key by default (a tap couches, a hold opens the ring).
    /// The fight view's groups and a spread engage (BattleListen.cs): foot listens by the wing it stands on, facing the
    /// enemy; an engage on one company sends enough to beat it and the rest at the foes in front of them.
    static void WingsAndSpread()
    {
        var b = Battle.Empty(7);
        var t = Troops.Get("men_at_arms");
        float[] xs = { -30, -10, 10, 30 };
        var mine = xs.Select(x => b.AddSquad(0, t, 30, new(x, 0), 10, Vector2.UnitY)).ToList();
        var foes = xs.Select(x => b.AddSquad(1, t, 30, new(x, 40), 10, -Vector2.UnitY)).ToList();
        foreach (var s in b.Squads) s.Order = Order.Hold;
        b.Update(1 / 60f);
        var wings = b.FootWings(mine);
        // Facing +Y the screen's right is -X (BattleScreen.RightOf), so the company at +30 is the left wing.
        Check(wings[mine[3]] == Battle.WingLeft && wings[mine[0]] == Battle.WingRight, "the wings are as you see them facing the foe");
        Check(wings[mine[1]] == Battle.WingCentre && wings[mine[2]] == Battle.WingCentre, "the middle companies are the centre");
        Check(b.FootWings(mine.Take(1)).Values.Single() == Battle.WingCentre, "one company is the centre");
        // A big army: the companies either side of a wing's edge trade places, and each keeps its wing; one sent across does not.
        var big = Enumerable.Range(0, 12).Select(i => b.AddSquad(0, t, 30, new(-55 + i * 10, -20), 10, Vector2.UnitY)).ToList();
        b.Update(1 / 60f);
        var before = b.FootWings(big);
        var (l, c) = (big[^4], big[^5]); // ranked 4th and 5th from the left (screen left is +X): left wing, then centre
        Check(before[l] == Battle.WingLeft && before[c] == Battle.WingCentre, "the edge between left and centre");
        foreach (var u in l.Units) u.Pos.X -= 11;
        foreach (var u in c.Units) u.Pos.X += 11;
        var after = b.FootWings(big);
        Check(after[l] == Battle.WingLeft && after[c] == Battle.WingCentre, "neighbours trading places keep their wings");
        foreach (var u in l.Units) u.Pos.X -= 60;
        Check(b.FootWings(big)[l] != Battle.WingLeft, "a company sent well across changes wing");
        var at = b.SpreadAttack(mine, foes[2]);
        int onFoe = at.Values.Count(e => e == foes[2]);
        Check(onFoe == 2, $"enough to beat it take the target ({onFoe})");
        Check(at[mine[0]] == foes[0], "the far company takes the foe in front of it");
        Check(at.Values.GroupBy(e => e).Max(g => g.Count()) <= 2, "no foe is piled on");
    }

    static void KeysLabelled()
    {
        foreach (var a in Enum.GetValues<Act>())
        {
            Check(Controls.Defaults.ContainsKey(a), $"{a} has a default key");
            Check(Controls.Labels.ContainsKey(a), $"{a} has a label");
        }
        Check(Hud.CaptainRing.Distinct().Count() == Enum.GetValues<Hud.CapCmd>().Length, "the captain's ring holds each thing once");
        Check(Controls.Defaults[Act.Couch][0] == "X", "X couches/raises the lance");
        Check(Controls.Defaults[Act.SwapWeapon][0] == "Q", "Q swaps weapons");
        Check(Controls.Defaults[Act.CaptainWheel][0] == "Z", "Z opens the captain's ring without conflicting with couch");
        Check(Controls.Defaults[Act.Bash][0] != Controls.Defaults[Act.FieldCommand][0], "bash does not conflict with field command mode");
        Check(Controls.Defaults[Act.CameraView][0] == "V", "V changes between first and third person");
        // A controls file written when F4 alone changed the view gets V too, unless V does something else in the fight.
        var old = new Controls();
        old.Binds[Act.CameraView] = new() { Bind.Parse("F4")!.Value };
        old.Refresh();
        Check(old.First(Act.CameraView) == "V" && old.Share(Act.CameraView, Act.Spacing), "an old controls file gets the view key");
        old.Binds[Act.CameraView] = new() { Bind.Parse("F4")!.Value };
        old.Binds[Act.Rally] = new() { Bind.Parse("V")!.Value };
        old.Refresh();
        Check(old.First(Act.CameraView) == "F4", "a key you gave to something else is left to it");
        Check(Controls.Defaults[Act.FieldCommand][0] == "CTRL" && Controls.Defaults[Act.InfoMode][0] == "ALT", "field command and info mode default to Ctrl and Alt");
    }

    static void LineScreensBows()
    {
        (int through, int bowsLost) Run1(Formation f)
        {
            var b = Battle.Empty(44);
            var foot = b.AddSquad(0, Troops.Get("men_at_arms"), 40, new(0, 0), 20, Vector2.UnitY);
            foot.Formation = f;
            var bows = b.AddSquad(0, Troops.Get("longbowmen"), 30, new(0, -12), 10, Vector2.UnitY);
            bows.FireAtWill = false;
            var horse = b.AddSquad(1, Troops.Get("demi_lancers"), 20, new(0, 40), 10, -Vector2.UnitY);
            horse.Order = Order.Charge;
            horse.Target = bows;
            int through = 0;
            var past = new HashSet<Unit>();
            for (int i = 0; i < 60 * 15; i++)
            {
                b.Update(1 / 60f);
                foreach (var u in horse.Units) if (u.Active && u.Pos.Y < -5 && past.Add(u)) through++;
            }
            return (through, bows.StartCount - bows.Alive);
        }
        var (formed, formedLost) = Run1(Formation.Line);
        var (loose, looseLost) = Run1(Formation.Loose);
        Console.WriteLine($"horse at bows behind a line: {formed} of 20 riders through, {formedLost} bows lost; behind loose foot {loose} through, {looseLost} lost");
        Check(formed <= 6, $"a formed line holds most of the horse ({formed} of 20 got through)");
        Check(formedLost <= 8, $"so the bows behind it are not ridden down ({formedLost} of 30 lost)");
        Check(loose > formed, $"loose foot lets more through ({loose} vs {formed})");
    }

    /// Horse against foot goes by weight (Battle.BraceMass): the same knights that a drilled line stops head-on ride
    /// A company keeps the formation and facing it was deployed in once its officer takes it over.
    static void KeepsDeployedFormation()
    {
        var b = Battle.Empty(73);
        var s = b.AddSquad(0, Troops.Get("manor_foot"), 30, new(0, -20), 10, Vector2.UnitX);
        s.Formation = Formation.Square; s.Order = Order.Hold; s.Anchor = new(20, -25); s.Front = Vector2.UnitX;
        b.SnapSquad(s);
        b.AddDivision(0, "Front", new[] { s }, Temper.Steady, 5, new Goal(Post.Front, Stance.Hold));
        b.Update(1 / 60f);
        Check(Battle.RankError(s) < 0.05f, $"a 30-man company does not scramble on tick 1 (rank error {Battle.RankError(s):0.00})");
        for (int i = 0; i < 300; i++) b.Update(1 / 60f);
        Console.WriteLine($"keeps deployed: {s.Formation}, front {s.Front}, anchor {s.Anchor}");
        Check(s.Formation == Formation.Square, "a deployed square stays a square");
        Check(Vector2.Dot(s.Front, Vector2.UnitX) > 0.9f, "and keeps the facing it was given");
        Check(Vector2.Distance(s.Anchor, new(20, -25)) < 1f, "and a Front division company dragged >12 m keeps its deployed spot");
        // A full divided army spawns its non-Front divisions already at their posts (skirmishers ahead, wings beside) with zero rank error.
        var rng = new Random(74);
        var divBattle = new Battle(74, Armies.Divide(Armies.Large(rng, 3, 0, 300)), Armies.Divide(Armies.Large(rng, 3, 1, 300)), new BattleOptions());
        divBattle.Update(1 / 60f);
        float maxErr = divBattle.SquadsOf(0).Where(q => q.Alive > 0).Max(Battle.RankError);
        Check(maxErr < 0.1f, $"divided army starts in formation on tick 1 without scrambling (max rank error {maxErr:0.00})");
    }

    /// through green levies, and through that drilled line when they take it from behind.
    static void HorseByWeight()
    {
        int Through(string foot, bool rear)
        {
            var b = Battle.Empty(45);
            float side = rear ? -1 : 1; // the horse comes from +Y (at the line's front) or from -Y (at its back)
            var line = b.AddSquad(0, Troops.Get(foot), 40, new(0, 0), 20, Vector2.UnitY);
            line.Formation = Formation.Line;
            var bows = b.AddSquad(0, Troops.Get("longbowmen"), 30, new(0, -12 * side), 10, Vector2.UnitY);
            bows.FireAtWill = false;
            var horse = b.AddSquad(1, Troops.Get("demi_lancers"), 20, new(0, 40 * side), 10, -Vector2.UnitY * side);
            horse.Order = Order.Charge;
            horse.Target = bows; // the line is in their way
            var past = new HashSet<Unit>();
            for (int i = 0; i < 60 * 12; i++)
            {
                b.Update(1 / 60f);
                foreach (var u in horse.Units) if (u.Active && u.Pos.Y * side < -4) past.Add(u);
            }
            return past.Count;
        }
        int drilled = Through("men_at_arms", false), green = Through("brevon_fyrd", false), behind = Through("men_at_arms", true);
        Console.WriteLine($"horse by weight: through men-at-arms head-on {drilled} of 20, levies head-on {green}, men-at-arms from behind {behind}");
        Check(green >= drilled + 5, $"knights ride through levies ({green}) far more than a drilled line ({drilled})");
        Check(behind >= drilled + 5, $"a drilled line taken from behind does not hold them ({behind} vs {drilled} head-on)");
    }

    /// Melee cavalry on Charge consistently charge, break through or disengage, turn around, and recharge until the enemy
    /// company is broken/eliminated — never getting stuck in CavState.Melee.
    /// Smooth 0.25x-stepped UI scaling fitted to both width and height across common resolutions.
    static void ProseCase()
    {
        Casing.Learn(new[] { "Azure Crown", "Orvik" });
        var got = Casing.Line("YOU SERVE THE AZURE CROWN AT ORVIK. PRESS V OR LMB.");
        Check(got == "You serve the Azure Crown at Orvik. Press V or LMB.", got);
        Check(Casing.Line("YOUR COMPANY") == "YOUR COMPANY", "headings stay in capitals");
        Check(Casing.Line("INFANTRY . 35 MEN") == "INFANTRY  ·  35 MEN", "separators");
    }

    static void UiScaling()
    {
        float saved = Settings.Current.UiScale;
        try
        {
            Settings.Current.UiScale = 0;
            Check(Settings.UiFor(1280, 720) == 1.0f, $"720p -> 1.0x ({Settings.UiFor(1280, 720)})");
            Check(Settings.UiFor(1280, 800) == 1.0f, $"800p -> 1.0x ({Settings.UiFor(1280, 800)})");
            Check(Settings.UiFor(1600, 900) == 1.25f, $"900p -> 1.25x ({Settings.UiFor(1600, 900)})");
            Check(Settings.UiFor(1920, 1080) == 1.5f, $"1080p -> 1.5x ({Settings.UiFor(1920, 1080)})");
            Check(Settings.UiFor(2560, 1440) == 2.0f, $"1440p -> 2.0x ({Settings.UiFor(2560, 1440)})");
            Check(Settings.UiFor(3440, 1440) == 2.0f, $"ultrawide 1440p -> 2.0x ({Settings.UiFor(3440, 1440)})");
            Check(Settings.UiFor(3840, 2160) == 3.0f, $"4K -> 3.0x ({Settings.UiFor(3840, 2160)})");
            Settings.Current.UiScale = 2;
            Check(Settings.UiFor(1280, 720) == 1.0f && Settings.UiFor(2560, 1440) == 2.0f, "a chosen scale is held to what fits");
            Settings.Current.UiScale = 0;
            Check(Settings.UiFor(1024, 768) == 1.0f, $"narrow 1024x768 clamped to 1.0x ({Settings.UiFor(1024, 768)})");
            Settings.Current.UiScale = 1.75f;
            Check(Settings.UiFor(2560, 1440) == 1.75f, "manual UiScale override respected");
            Check(PixelFont.Width("TEST", 1.5f) == 36, $"fractional PixelFont.Width ({PixelFont.Width("TEST", 1.5f)})");
            var px = new Color[PortraitPainter.W * PortraitPainter.H];
            foreach (int h in new[] { 60, 75, 90, 105 })
                Check(PortraitPainter.Resample(px, PortraitPainter.W, new Rectangle(0, 0, PortraitPainter.W, PortraitPainter.H), h * 4 / 5, h).Length == h * 4 / 5 * h, $"portrait resample at h={h}");
        }
        finally { Settings.Current.UiScale = saved; }
    }

    static void CavalryCycleCharge()
    {
        (int recharges, int meleeTicks, int enemyLeft, int rallied) Sim(float drill)
        {
            var b = Battle.Empty(61);
            var foot = b.AddSquad(0, Troops.Get("manor_foot"), 24, new(0, 0), 8, Vector2.UnitY);
            foot.Order = Order.Hold;
            var horse = b.AddSquad(1, Troops.Get("brevon_lancers"), 16, new(0, 45), 8, -Vector2.UnitY);
            horse.Drill = drill;
            horse.Order = Order.Charge;
            horse.Target = foot;
            var prev = horse.Units.Select(u => u.Cav).ToArray();
            int recharges = 0, meleeTicks = 0;
            for (int i = 0; i < 60 * 50 && foot.Alive > 0 && horse.Alive > 0; i++)
            {
                b.Update(1 / 60f);
                for (int k = 0; k < horse.Units.Count; k++)
                {
                    var u = horse.Units[k];
                    if (!u.Active || u.Routing) continue;
                    if (u.Cav == CavState.Melee) meleeTicks++;
                    if (prev[k] == CavState.Withdraw && u.Cav == CavState.Charge) recharges++;
                    prev[k] = u.Cav;
                }
            }
            return (recharges, meleeTicks, foot.Alive, horse.Rallied);
        }
        var trained = Sim(0.45f);
        var vet = Sim(0.75f);
        Console.WriteLine($"cav cycle: trained {trained.recharges} recharges, {trained.meleeTicks} melee ticks, {trained.enemyLeft} foot left; veteran {vet.recharges} recharges ({vet.rallied} rallies), {vet.meleeTicks} melee ticks, {vet.enemyLeft} foot left");
        Check(trained.meleeTicks == 0, $"trained cav on Charge never get stuck in Melee ({trained.meleeTicks} ticks)");
        Check(trained.recharges >= 12, $"trained cav repeatedly break through, turn around and recharge ({trained.recharges})");
        Check(trained.enemyLeft < 12, $"trained cav cycle-charging wear down and break foot ({trained.enemyLeft} left)");
        Check(vet.meleeTicks == 0, $"veteran cav on Charge never get stuck in Melee ({vet.meleeTicks} ticks)");
        Check(vet.recharges >= 8 && vet.rallied >= 1, $"veteran cav rally and recharge together ({vet.recharges} recharges, {vet.rallied} rallies)");
        Check(vet.enemyLeft < 12, $"veteran cav cycle-charging wear down and break foot ({vet.enemyLeft} left)");
    }

    static void CavalryBalance()
    {
        // A rider's reach in a standing fight is a man's reach, not its lance's: foot can hit back.
        Check(Battle.MountedMeleeReach < UnitType.Lancer.Reach && Battle.MountedMeleeReach >= UnitType.Shieldman.Reach,
            $"a rider reaches as far as a footman, not as far as its lance ({Battle.MountedMeleeReach})");

        // The same charge costs the horse more against a set shield wall than against loose ranks.
        float HorseLoss(Formation f)
        {
            var b = Battle.Empty(40);
            var foot = b.AddSquad(0, UnitType.Shieldman, 12, new(0, 0), 6, Vector2.UnitY);
            foot.Formation = f;
            var horse = b.AddSquad(1, Troops.Get("demi_lancers"), 5, new(0, 24), 5, -Vector2.UnitY);
            horse.Order = Order.Charge;
            float before = horse.Units.Sum(u => u.HorseHp);
            Run(b, 20);
            return before - horse.Units.Sum(u => u.Active ? u.HorseHp : 0);
        }
        float wall = HorseLoss(Formation.ShieldWall), open = HorseLoss(Formation.Loose);
        Console.WriteLine($"knights into a shield wall lose {wall:0} horse hp, into loose ranks {open:0}");
        Check(wall > open, $"a set shield wall hurts the horse more than loose ranks ({wall:0} vs {open:0})");

        // Horse standing to receive foot (no charge of their own) still fight: they rein in and hack down from the saddle.
        var st = Battle.Empty(7);
        var riders = st.AddSquad(0, Troops.Get("hobilars"), 30, new(0, -1.5f), 10, Vector2.UnitY);
        var come = st.AddSquad(1, Troops.Get("manor_foot"), 30, new(0, 1.5f), 10, -Vector2.UnitY);
        riders.Order = Order.Hold; come.Order = Order.Charge;
        Run(st, 25);
        int lost = 30 - come.Alive, rode = 30 - riders.Alive;
        Console.WriteLine($"hobilars holding against shieldmen: {lost} foot down or fled, {rode} riders");
        Check(lost >= rode, $"horse holding their ground fight foot of their tier at least evenly ({lost} foot vs {rode} riders)");

        // Sent at a company of bowmen, your horse break it and then ride back on Hold, not on into the next enemy.
        var rb = Battle.Empty(8);
        var sent = rb.AddSquad(0, Troops.Get("brevon_lancers"), 30, new(0, -30), 10, Vector2.UnitY);
        var bowmen = rb.AddSquad(1, Troops.Get("commons_bowmen"), 30, new(0, 30), 10, -Vector2.UnitY);
        sent.Order = Order.Charge; sent.Target = bowmen; bowmen.Order = Order.Hold;
        Run(rb, 30);
        Console.WriteLine($"lancers at bowmen: {sent.Alive} riders left, bowmen {bowmen.Alive} standing, horse {sent.Order}");
        Check(sent.Order == Order.Hold && sent.Target == null && sent.Alive >= 20, $"horse that break their target rein in and ride back ({sent.Order}, {sent.Alive} left)");

        // Morale: a broken man's nerve returns once he is clear of the fight, but a man who breaks twice is done.
        var m = Battle.Empty(50);
        var squad = m.AddSquad(0, UnitType.Shieldman, 1, new(0, 0), 1, Vector2.UnitY);
        m.AddSquad(1, UnitType.Shieldman, 1, new(0, 20), 1, -Vector2.UnitY);
        var man = squad.Units[0];
        man.Pos = new Vector2(0, -40); // clear of the enemy, with room before the map's edge
        man.Routing = true;
        man.Routs = 1;
        man.Morale = 20;
        Run(m, 10);
        Check(!man.Routing && man.Morale > Battle.RallyAt, $"a broken man comes back once he is clear ({man.Morale:0})");
        man.Routing = true;
        man.Routs = 2;
        man.Morale = 5;
        Run(m, 2);
        Check(man.Routing, "a man who breaks twice stays broken");
    }

    /// Blows from behind land harder than blows from the side.
    static void Flanks()
    {
        var b = Battle.Empty(3);
        var a = b.AddSquad(0, UnitType.Shieldman, 1, new(0, 0), 1, Vector2.UnitY).Units[0];
        var t = b.AddSquad(1, UnitType.Shieldman, 2, new(0, 2), 2, Vector2.UnitY).Units[0]; // faces away from a
        float hp = t.Hp;
        b.Hit(a, t, 30, false);
        float rear = hp - t.Hp;
        t.Facing = 0; // now a stands at its side
        hp = t.Hp;
        b.Hit(a, t, 30, false);
        float flank = hp - t.Hp;
        Check(rear > flank && flank > 0, $"rear hits ({rear:0}) beat flank hits ({flank:0})");
    }

    /// Blocking in the direction the blow comes from is a parry: no damage, the attacker staggers.
    static void Parry()
    {
        var b = Battle.Empty(4);
        var p = b.Player;
        var foe = b.AddSquad(1, UnitType.Shieldman, 1, p.Pos + new Vector2(0, 1.5f), 1, -Vector2.UnitY).Units[0];
        p.Facing = MathHelper.PiOver2;
        p.Action = UnitAction.Block;
        foe.Swing = AttackDir.Right;
        b.Input.Dir = Dirs.Mirror(foe.Swing);
        float hp = p.Hp, st = p.Stamina;
        b.Hit(foe, p, 30, false);
        Check(p.Hp == hp && foe.Action == UnitAction.Stagger && p.Stamina > st - 5, "matched block parries");
        b.Input.Dir = AttackDir.Overhead;
        foe.Action = UnitAction.None;
        st = p.Stamina;
        b.Hit(foe, p, 30, false);
        Check(p.Hp == hp && p.Stamina < st - 5, "unmatched shield block holds but costs stamina");
        // A guard held too long is only a block: parries need timing.
        b.Time += 1;
        b.Input.Dir = Dirs.Mirror(foe.Swing);
        foe.Action = UnitAction.None;
        p.Action = UnitAction.Block;
        st = p.Stamina;
        b.Hit(foe, p, 30, false);
        Check(p.Stamina < st - 5, "a stale guard does not parry (it blocks, at a cost)");
    }

    /// Blows by and on the player are kept for the numbers over the man hit: amount after armour, a kill, why it bit; old ones go.
    static void BlowsShown()
    {
        var b = Battle.Empty(4);
        var p = b.Player;
        var foe = b.AddSquad(1, UnitType.Shieldman, 1, p.Pos + new Vector2(0, 1.5f), 1, -Vector2.UnitY).Units[0];
        p.Facing = MathHelper.PiOver2;
        foe.Facing = MathHelper.PiOver2; // his back to you
        b.Hit(p, foe, 10, false);
        Check(b.Blows.Count == 1 && b.Blows[0].Target == foe && !b.Blows[0].OnPlayer && b.Blows[0].Amount > 0 && b.Blows[0].Tag == "REAR", "your blow is kept, with why it bit");
        Check(!b.PlayerHit.Text.StartsWith("0") && b.PlayerHit.Text.Contains("DMG"), "the hit line still says it landed");
        b.Hit(p, foe, 500, false);
        Check(b.Blows[^1].Fatal && foe.Dead, "a killing blow is marked");
        var foe2 = b.AddSquad(1, UnitType.Shieldman, 1, p.Pos + new Vector2(0, 1.5f), 1, -Vector2.UnitY).Units[0];
        p.Action = UnitAction.None;
        b.Hit(foe2, p, 20, false);
        Check(b.Blows[^1].OnPlayer && b.Blows[^1].Target == p, "a blow on you is kept too");
        b.Time += 3;
        b.Hit(foe2, p, 20, false);
        Check(b.Blows.Count == 1, "old blows are let go");
    }

    /// A company's fight is read from its men: the foe they are at blows with, where they meet; none while it stands off.
    static void FightsRead()
    {
        var b = Battle.Empty(5);
        var mine = b.AddSquad(0, UnitType.Shieldman, 12, new Vector2(0, -3), 6, Vector2.UnitY);
        var theirs = b.AddSquad(1, UnitType.Shieldman, 12, new Vector2(0, 3), 6, -Vector2.UnitY);
        var far = b.AddSquad(1, UnitType.Shieldman, 12, new Vector2(80, 60), 6, -Vector2.UnitY);
        Check(b.FightOf(mine) == null, "no fight before they meet");
        mine.Order = Order.Charge;
        for (int i = 0; i < 60 * 8 && b.FightOf(mine) == null; i++) b.Update(1 / 60f);
        var f = b.FightOf(mine);
        Check(f is { Shooting: false } && f.Value.Foe == theirs && f.Value.Engaged > 0, "the company fights the foe its men strike");
        Check(f != null && MathF.Abs(f.Value.Front.Y) < 6, "they meet between the two");
        Check(b.FightOf(far) == null, "a company far off fights nobody");
    }

    /// Roadmap C1-C7 mechanics, each in a small scenario.
    static void Formations()
    {
        // A dragged line faces by how it was drawn, whatever the cursor's jitter: it never flips toward the far side.
        var from = new Vector2(-10, 0);
        foreach (float jitter in new[] { -0.5f, 0f, 0.5f })
            Check(Squad.DragFront(from, new Vector2(10, jitter)).Y < -0.9f && Squad.DragFront(new Vector2(10, jitter), from).Y > 0.9f, "a dragged line faces by its drag");
        Check(Squad.DragFront(Vector2.Zero, new Vector2(0, 10)).X > 0.9f && Squad.DragFront(Vector2.Zero, new Vector2(0.4f, 10)).X > 0.9f, "and holds toward and away from the enemy");
        float ArrowLoss(Formation f)
        {
            var b = Battle.Empty(8);
            var wall = b.AddSquad(0, UnitType.Shieldman, 16, new(0, 0), 8, -Vector2.UnitY);
            wall.Formation = f;
            var bows = b.AddSquad(1, UnitType.Bowman, 16, new(0, -26), 8, Vector2.UnitY);
            float before = wall.Units.Sum(u => u.Hp);
            Run(b, 20);
            return before - wall.Units.Sum(u => u.Hp);
        }
        float line = ArrowLoss(Formation.Line), shields = ArrowLoss(Formation.ShieldWall), square = ArrowLoss(Formation.Square);
        Console.WriteLine($"arrows: line loses {line:0} hp, shield wall {shields:0}, square {square:0}");
        Check(shields < line * 0.8f, "a shield wall stops more arrows");
        Check(square > shields, "a square is a better mark for archers than a shield wall");
        var s = new Squad("t", 0) { Anchor = Vector2.Zero, Front = Vector2.UnitY, Formation = Formation.Square };
        var dirs = Enumerable.Range(0, 16).Select(i => s.FaceAt(s.Slot(i, 16))).ToList();
        Check(dirs.Any(d => d.Y > 0.9f) && dirs.Any(d => d.Y < -0.9f) && dirs.Any(d => d.X > 0.9f) && dirs.Any(d => d.X < -0.9f), "a square faces every way");
        s.Formation = Formation.Wedge;
        Check(s.Slot(0, 9) == Vector2.Zero && s.Slot(1, 9).Y < 0 && s.Slot(4, 9).Y < s.Slot(1, 9).Y, "a wedge narrows to its point");
        // Rear charge on a square: no flank pressure.
        var c = Battle.Empty(9);
        var sq = c.AddSquad(0, UnitType.Shieldman, 16, new(0, 0), 4, Vector2.UnitY);
        sq.Formation = Formation.Square;
        var t = sq.Units[^1];
        c.Hit(c.EnemyCaptain, t, 5, false);
        Check(sq.Pressure == 0, "a square cannot be taken in the flank");
    }

    /// On horseback the camera and horse are delocked: looking behind never turns the horse, the rider's torso stays within
    /// MountReach of the horse's head, and only A/D steering turns the horse.
    static void HorseFollowsRider()
    {
        var b = Battle.Empty(12);
        var p = b.Player;
        p.Horse = Mount.Warhorse;
        float start = p.Heading, back = MathHelper.WrapAngle(start + MathHelper.Pi - 0.2f);
        float worst = 0;
        for (int i = 0; i < 60 * 2; i++)
        {
            b.Input = new PlayerInput { Facing = back };
            b.Update(1 / 60f);
            worst = MathF.Max(worst, MathF.Abs(MathHelper.WrapAngle(p.Facing - p.Heading)));
        }
        Check(worst <= Battle.MountReach + 1e-3f, $"he never faces more than MountReach from the horse's head ({worst:0.00} rad)");
        Check(MathF.Abs(MathHelper.WrapAngle(p.Heading - start)) < 1e-4f, "looking behind does not swerve the horse");
        b.Reined = 0;
        float h = p.Heading;
        b.Input = new PlayerInput { Facing = p.Heading, Steer = 1 };
        b.Update(1 / 60f);
        Check(MathF.Abs(b.Reined - MathHelper.WrapAngle(p.Heading - h)) < 1e-4f && b.Reined > 0, "A/D steering turns the horse independently");
    }

    static void CaptainCombat()
    {
        var b = Battle.Empty(10);
        var p = b.Player;
        p.Horse = null;
        var foe = b.AddSquad(1, UnitType.Shieldman, 1, p.Pos + new Vector2(0, 1.2f), 1, -Vector2.UnitY).Units[0];
        p.Facing = MathHelper.PiOver2;
        b.Input = new PlayerInput { Facing = MathHelper.PiOver2, Bash = true };
        b.Update(1 / 60f);
        Check(foe.Action == UnitAction.Stagger, "a shield bash staggers the man in front");
        b.Input = new PlayerInput { Facing = MathHelper.PiOver2 };
        Run(b, 2);
        b.Input = new PlayerInput { Facing = MathHelper.PiOver2, Swap = true };
        b.Update(1 / 60f);
        Check(b.TwoHanded && p.Type.Look.Weapon == "greatsword" && !p.Type.HasShield, "N swaps to the two-handed sword");
        // Chambering: striking into a blow from the mirrored side turns it.
        p.Action = UnitAction.Windup;
        foe.Action = UnitAction.None;
        foe.Swing = AttackDir.Left;
        p.Swing = Dirs.Mirror(foe.Swing);
        float hp = p.Hp;
        b.Hit(foe, p, 30, false);
        Check(p.Hp == hp && foe.Action == UnitAction.Stagger, "a chambered blow does no harm");
    }

    /// The captain's kit in battle (P1): a thrusting spear, a crossbow as the second weapon with its own bolts, a mace through plate.
    static void CaptainKit()
    {
        var cap = new CaptainState();
        cap.Kit.Weapon = "boar_spear";
        cap.Kit.Side = "crossbow";
        var b = Battle.Empty(12, new BattleOptions { PlayerType = Rules.CaptainType(cap), PlayerSide = Rules.CaptainType(cap, side: true) });
        var p = b.Player;
        p.Horse = null;
        float up = MathHelper.PiOver2;
        b.Input = new PlayerInput { Facing = up, Attack = true, Dir = AttackDir.Left };
        b.Update(1 / 60f);
        Check(p.Charging && p.Swing == AttackDir.Thrust, "the boar spear only thrusts");
        b.Input = new PlayerInput { Facing = up };
        Run(b, 1.4f); // the swing is as long as its path takes (contact combat)
        b.Input = new PlayerInput { Facing = up, Swap = true };
        b.Update(1 / 60f);
        b.Input = new PlayerInput { Facing = up };
        Run(b, 0.6f);
        Check(p.Type.Look.Weapon == "crossbow" && p.Ammo == 16 && b.TwoHanded, "swapping takes up the crossbow, with its 16 bolts");
        var foe = b.AddSquad(1, Troops.Get("brevon_fyrd"), 1, p.Pos + new Vector2(0, 25), 1, -Vector2.UnitY).Units[0];
        foe.Type = foe.Type.Clone();
        foe.Type.BlockChance = 0;
        foe.ShieldBroken = true; // a whole shield stops arrows whatever his skill
        int shots = 0;
        while (shots < 6 && foe.Hp >= foe.Type.MaxHp && !foe.Dead)
        {
            b.Input = new PlayerInput { Facing = up, Attack = true };
            Run(b, 0.6f);
            b.Input = new PlayerInput { Facing = up };
            Run(b, 2.2f);
            shots++;
        }
        Check(p.Ammo == 16 - shots, $"each shot costs a bolt ({p.Ammo} left after {shots})");
        Check(foe.Hp < foe.Type.MaxHp || foe.Dead, $"the captain's bolts find the man in front ({shots} shots)");
        Check(b.ArrowHits >= 1 && b.Result().ArrowHits == b.ArrowHits, "your arrow hits are counted for Bowcraft");
        b.Input = new PlayerInput { Facing = up, Swap = true };
        b.Update(1 / 60f);
        b.Input = new PlayerInput { Facing = up };
        Run(b, 0.6f);
        Check(p.Type.Look.Weapon == "spear" && p.Ammo == 0, "back to the spear");
        // A mace and a sword strike a knight with the same blow: the mace does more through his plate.
        float Blow(string weapon)
        {
            var k = Battle.Empty(13);
            var me = k.Player;
            me.Type = Rules.CaptainType(new CaptainState { Kit = { Weapon = weapon } });
            var knight = k.AddSquad(1, Troops.Get("patrician_guard"), 1, me.Pos + new Vector2(0, 1.5f), 1, -Vector2.UnitY).Units[0];
            knight.Type = knight.Type.Clone();
            knight.Type.BlockChance = 0;
            float hp = knight.Hp;
            k.Hit(me, knight, 30, false);
            return hp - knight.Hp;
        }
        float mace = Blow("mace"), sword = Blow("arming_sword");
        Check(mace > sword * 1.3f, $"a mace bites through plate ({mace:0.0} against the sword's {sword:0.0})");
    }

    /// Skill beats spam (roadmap C3, PROGRESSION P2): a scripted captain who parries and ripostes against two tier III
    /// men-at-arms, and one who only swings, ten bouts each; then the riposte and the Arms skill on their own.
    static void SkillBouts()
    {
        int parried = 0, spammed = 0;
        for (int seed = 0; seed < 10; seed++)
        {
            if (Bout(300 + seed, parry: true, men: 2)) parried++;
            if (Bout(300 + seed, parry: false, men: 2)) spammed++;
        }
        Console.WriteLine($"bouts: a parrying captain wins {parried}/10, a swinging one {spammed}/10");
        Check(parried >= 8, $"a captain who parries and ripostes wins most bouts against two men-at-arms ({parried}/10)");
        Check(spammed <= 5, $"a captain who only swings loses at least half ({spammed}/10)");

        // A parry opens a riposte: a quick blow a tier III man cannot block.
        var b = Battle.Empty(14);
        var p = b.Player;
        p.Horse = null;
        var foe = b.AddSquad(1, Troops.Get("men_at_arms"), 1, p.Pos + new Vector2(0, 1.6f), 1, -Vector2.UnitY).Units[0];
        float up = MathHelper.PiOver2;
        foe.Swing = AttackDir.Left;
        b.Input = new PlayerInput { Facing = up, Block = true, Dir = Dirs.Mirror(foe.Swing) };
        b.Update(1 / 60f);
        b.Hit(foe, p, 26, false);
        Check(b.Riposting && foe.Action == UnitAction.Stagger, "a parry staggers him and opens a riposte");
        foe.Action = UnitAction.None; // he recovers at once, guard up
        b.Input = new PlayerInput { Facing = up, Attack = true, Dir = AttackDir.Right };
        b.Update(1 / 60f);
        b.Input = new PlayerInput { Facing = up };
        b.Update(1 / 60f);
        float windup = p.ActionTimer;
        Run(b, 0.3f);
        Check(foe.Hp < foe.Type.MaxHp, "the riposte slips his guard");
        Check(!b.Riposting, "and is spent with one blow");
        // Arms: a practised captain's blows come quicker and his parry window is wider.
        var green = Battle.Empty(15);
        var old = Battle.Empty(15, new BattleOptions { Arms = 100 });
        Check(old.ArmsEdge == 1 && green.ArmsEdge == 0, "Arms 15 is a new captain, 100 a master");
        float Windup(Battle k)
        {
            k.Player.Horse = null;
            k.Input = new PlayerInput { Facing = up, Attack = true };
            k.Update(1 / 60f);
            k.Input = new PlayerInput { Facing = up };
            k.Update(1 / 60f);
            return k.Player.ActionTimer;
        }
        Check(Windup(old) < Windup(green) * 0.9f, "a master's blows come quicker");
        Check(windup < Windup(Battle.Empty(16)) * 0.6f, "a riposte winds up in half the time");
    }

    /// One bout on flat ground against `men` men-at-arms; true if the captain is standing when the last falls.
    static bool Bout(int seed, bool parry, int men = 1)
    {
        var b = Battle.Empty(seed);
        var p = b.Player;
        p.Horse = null;
        b.EnemyCaptain.Pos = new Vector2(0, 400); // the enemy's own captain stays out of it
        var foes = b.AddSquad(1, Troops.Get("men_at_arms"), men, p.Pos + new Vector2(0, 3), men, -Vector2.UnitY).Units;
        bool won = Fight(b, foes, parry);
        if (Environment.GetEnvironmentVariable("BOUT_DEBUG") != null) Console.WriteLine($"bout {seed} parry={parry} men={men}: t={b.Time:0.0} hp {p.Hp:0}/{p.Type.MaxHp:0} left {foes.Count(f => f.Active)} stam {p.Stamina:0} chain {b.Chain}");
        return won;
    }

    /// A scripted captain fights `foes` on foot for up to a minute: parrying and riposting, or only swinging.
    /// True if he is standing when the last of them falls.
    static bool Fight(Battle b, IReadOnlyList<Unit> foes, bool parry, bool aura = false)
    {
        var p = b.Player;
        float hold = 0;
        for (int i = 0; i < 60 * 60 && p.Active && foes.Any(f => f.Active); i++)
        {
            var foe = foes.Where(f => f.Active).MinBy(f => Vector2.DistanceSquared(f.Pos, p.Pos))!;
            var threat = foes.Where(f => f.Active && f.Action == UnitAction.Windup && f.Target == p).MinBy(f => f.ActionTimer);
            if (threat != null) foe = threat;
            var d = foe.Pos - p.Pos;
            var inp = new PlayerInput { Facing = MathF.Atan2(d.Y, d.X), Dir = AttackDir.Left };
            if (d.Length() > p.Type.Reach) inp.Move = Vector2.Normalize(d);
            if (parry && threat != null)
            {
                // Read the blow and meet it from the mirrored side just before it lands.
                if (threat.ActionTimer < 0.25f) { inp.Block = true; inp.Dir = Dirs.Mirror(threat.Swing); }
                hold = 0;
            }
            else if (!parry || foe.Action is UnitAction.Stagger or UnitAction.Recover || b.Riposting)
            {
                // Swing: the spammer always, the parrier into an opening.
                hold += 1 / 60f;
                inp.Attack = hold < (parry ? 0.12f : 0.3f);
                if (!inp.Attack) hold = 0;
                inp.Dir = (AttackDir)(i / 40 % 4);
            }
            inp.Aura = aura && (b.AuraBlade ? b.Aura > Battle.AuraLow + 10 : b.Aura > 60); // light the blade when full, let it rest before the pool is spent
            b.Input = inp;
            b.Update(1 / 60f);
        }
        return p.Active && foes.All(f => !f.Active);
    }

    /// Single combat (P2): the two leaders alone on foot; the lord comes for you; a fall is a yield.
    static void BattleGoals()
    {
        Battle Make(bool goals) => new(51, Armies.Standard(0), Armies.Standard(1), new BattleOptions { Goals = goals, AutoPlayer = true, Cap = 200 });
        var b = Make(true);
        Check(b.Goals.Count == 2 && b.Goals.Distinct().Count() == 2, "a field battle draws two personal goals");
        Check(Make(true).Goals.SequenceEqual(b.Goals), "the same battle draws the same goals");
        Check(Make(false).Goals.Count == 0, "no goals unless asked for");
        Check(new Battle(51, Armies.Standard(0), Armies.Standard(1), new BattleOptions { Goals = true, Duel = true }).Goals.Count == 0, "none in single combat");
        // Live state: the hand goal fills with your kills; the quick win lapses after three minutes.
        Check(b.GoalState(Battle.Goal("hand")) == 0, "a goal starts open");
        b.PlayerKills = Battle.HandKills;
        Check(b.GoalState(Battle.Goal("hand")) == 1, "five by your own hand");
        b.Time = Battle.QuickWin + 1;
        Check(b.GoalState(Battle.Goal("quick")) == -1, "too late for a quick win");
        // To the end: the result names the goals and those met.
        var c = Make(true);
        for (int i = 0; i < 60 * 600 && c.Winner < 0; i++) c.Update(1 / 60f);
        var r = c.Result();
        Check(r.Goals.SequenceEqual(c.Goals.Select(g => g.Id)) && r.GoalsMet.All(r.Goals.Contains) && c.Goals.All(g => c.GoalState(g) != 0),
            $"every goal is settled at the end ({string.Join(",", r.GoalsMet)} of {string.Join(",", r.Goals)})");
    }

    static void BannerAndLastStand()
    {
        var b = new Battle(52, Armies.Standard(0), Armies.Standard(1), new BattleOptions { Banner = true, Goals = true, Cap = 200 });
        Check(b.Bearer is { Team: 0, IsPlayer: false }, "a man of yours carries your banner");
        var bearer = b.Bearer!;
        var mate = bearer.Squad!.Units.First(u => u != bearer);
        b.Update(1 / 60f);
        float morale = mate.Morale;
        bearer.Dead = true; // cut down
        b.Update(1 / 60f);
        Check(b.BannerDown && b.BannerEverFell && mate.Morale < morale - 5, $"the banner falls with him, and the men lose heart ({b.BannerDown} {morale:0} -> {mate.Morale:0})");
        b.Player.Pos = b.BannerPos;
        b.Update(1 / 60f);
        Check(!b.BannerDown && b.Bearer == b.Player, "you pick it up");
        Check(!b.Goals.Any(g => g.Id == "banner") || b.GoalState(Battle.Goal("banner")) == -1, "a banner that fell is a goal lost");
        // Left alone, a fallen banner is picked up by the nearest man.
        var c = new Battle(53, Armies.Standard(0), Armies.Standard(1), new BattleOptions { Banner = true, Cap = 200 });
        c.Bearer!.Dead = true;
        for (int i = 0; i < 60 * 5; i++) c.Update(1 / 60f);
        Check(c.Bearer is { IsPlayer: false, Active: true } && !c.BannerDown, "after a moment one of your men raises it");
        // The last stand: down, then rally to fight on at a quarter of your health; a second fall is the end.
        var d = Battle.Empty(54, new BattleOptions { LastStand = true });
        d.Hit(d.EnemyCaptain, d.Player, 5000, false);
        Check(d.Player.Active && d.DownSince >= 0, "your first fall puts you down, not out");
        d.Input = new PlayerInput { Rally = true };
        d.Update(1 / 60f);
        Check(d.DownSince < 0 && d.FoughtOn && MathF.Abs(d.Player.Hp - d.Player.Type.MaxHp * Battle.LastStandHealth) < 1, "rally to fight on at a quarter of your health");
        d.Input = new PlayerInput();
        d.Hit(d.EnemyCaptain, d.Player, 5000, false);
        Check(!d.Player.Active, "a second fall is the end");
        Check(d.Result().Captain != LeaderFate.Unhurt, "fighting on still counts as a fall");
        var e = Battle.Empty(55, new BattleOptions { LastStand = true });
        e.Hit(e.EnemyCaptain, e.Player, 5000, false);
        for (int i = 0; i < 60 * 5; i++) e.Update(1 / 60f);
        Check(!e.Player.Active && e.PlayerKills == 0, "without a rally you are carried off when the moment passes");
    }

    static void DuelFight()
    {
        int won = 0;
        for (int seed = 0; seed < 6; seed++)
        {
            var none = new ArmySpec("none", 0, new List<Company>());
            var lordParty = new Party { Tier = 4 };
            var b = new Battle(400 + seed, none, none, new BattleOptions { Duel = true, EnemyLeader = Campaign.LordChampion(lordParty), PlayerMount = Mount.Warhorse });
            Check(!b.Player.Mounted && b.Units.Count(u => u.Active) == 2, "a duel is the two leaders, on foot");
            Check(b.EnemyCaptain.Type.MaxHp > UnitType.Captain.MaxHp, "a lord of a strong army fights better than a plain captain");
            bool w = Fight(b, new[] { b.EnemyCaptain }, parry: true);
            for (int i = 0; i < 120 && b.Winner < 0; i++) b.Update(1 / 60f);
            var r = b.Result();
            Check(b.Winner >= 0, "the duel ends");
            Check(r.Captain != LeaderFate.Captured && r.EnemyLeader != LeaderFate.Slain, "a fall in single combat is a yield, not a death or capture");
            if (w) won++;
        }
        Console.WriteLine($"duels: a parrying captain beats a tier IV lord {won}/6");
        Check(won >= 3, $"a captain who parries well wins most duels against a strong lord ({won}/6)");
    }

    static void RangedRoles()
    {
        var b = Battle.Empty(11);
        var xb = b.AddSquad(0, Troops.Get("crossbowmen"), 1, new(0, 0), 1, Vector2.UnitY).Units[0];
        var bow = b.AddSquad(0, Troops.Get("commons_bowmen"), 1, new(4, 0), 1, Vector2.UnitY).Units[0];
        var knight = b.AddSquad(1, Troops.Get("patrician_guard"), 1, new(0, 20), 1, -Vector2.UnitY).Units[0];
        knight.Type = knight.Type.Clone();
        knight.Type.BlockChance = 0;
        // On the body, past the shield: this is about the armour.
        float h0 = knight.Hp; b.Hit(xb, knight, xb.Type.Damage, true, region: HitRegion.Torso); float bolt = h0 - knight.Hp;
        h0 = knight.Hp; b.Hit(bow, knight, bow.Type.Damage, true, region: HitRegion.Torso); float arrow = h0 - knight.Hp;
        Check(bolt > arrow * 2, $"a bolt punches through armour an arrow cannot ({bolt:0} vs {arrow:0})");
        var c = Battle.Empty(12);
        var ha = c.AddSquad(0, Troops.Get("steppe_bows"), 6, new(0, -10), 6, Vector2.UnitY);
        ha.Order = Order.Charge;
        c.AddSquad(1, UnitType.Shieldman, 12, new(0, 15), 6, -Vector2.UnitY);
        Run(c, 12);
        Check(ha.Units.Sum(u => u.Type.Ammo - u.Ammo) > 6, "horse archers shoot from the saddle");
        Check(ha.Units.All(u => u.Mounted), "and keep their distance (no horse lost)");
    }

    /// Archers with a foe at their elbow fight with the sidearm instead of loosing, and a company set to skirmish gives ground.
    static void ArchersSkirmish()
    {
        // A far target is ordered, a man is hitting the archers: they must not keep loosing at the far one.
        var b = Battle.Empty(31);
        var bows = b.AddSquad(0, Troops.Get("commons_bowmen"), 6, new(0, 0), 6, Vector2.UnitY);
        var far = b.AddSquad(1, UnitType.Shieldman, 6, new(0, 30), 6, -Vector2.UnitY);
        var near = b.AddSquad(1, UnitType.Shieldman, 1, new(0, 2.5f), 1, -Vector2.UnitY);
        bows.Target = far; bows.FireAtWill = true;
        foreach (var u in bows.Units) u.Slot = u.Pos;
        int shot0 = bows.Units.Sum(u => u.Type.Ammo - u.Ammo);
        Run(b, 4);
        int shots = bows.Units.Sum(u => u.Type.Ammo - u.Ammo) - shot0;
        Check(shots <= 2, $"archers with a foe at their elbow do not keep loosing at a far target ({shots} shots)");

        // Set to skirmish, a company backs away from a closing foot company.
        var c = Battle.Empty(32);
        var kite = c.AddSquad(0, Troops.Get("commons_bowmen"), 8, new(0, 0), 8, Vector2.UnitY);
        c.AddSquad(1, UnitType.Shieldman, 12, new(0, 14), 6, -Vector2.UnitY);
        kite.Skirmish = true;
        float y0 = kite.Center.Y;
        Run(c, 6);
        Check(kite.Center.Y < y0 - 3 || kite.Anchor.Y < -3, $"a skirmishing company gives ground ({y0:0.0} -> {kite.Center.Y:0.0}, anchor {kite.Anchor.Y:0.0})");
        var d = Battle.Empty(33);
        var stand = d.AddSquad(0, Troops.Get("commons_bowmen"), 8, new(0, 0), 8, Vector2.UnitY);
        d.AddSquad(1, UnitType.Shieldman, 12, new(0, 14), 6, -Vector2.UnitY);
        Run(d, 6);
        Check(stand.Anchor.Y > -3, "and one not set to skirmish stands");
    }

    static void FatigueAndSupply()
    {
        var b = Battle.Empty(13);
        var runners = b.AddSquad(0, UnitType.Shieldman, 4, new(0, 0), 4, Vector2.UnitY);
        foreach (var u in runners.Units) u.Wish = Vector2.UnitY * u.Type.Speed;
        runners.Anchor = new(0, 70);
        Run(b, 20);
        Check(runners.Units.All(u => u.Stamina < 80), "running tires men");
        var archers = b.AddSquad(0, UnitType.Bowman, 4, b.Wagons[0], 4, Vector2.UnitY);
        foreach (var u in archers.Units) u.Ammo = 0;
        Run(b, 5);
        Check(archers.Units.All(u => u.Ammo > 0) && b.WagonStock[0] < 300, "archers at the wagon draw arrows");
        var w = new Weather(Hour: 23, Rain: 1, Fog: 0);
        Check(w.Night && w.Vision <= 40 && w.Spread > 1.5f && w.MudFactor < 1, "night and rain blind archers and bog horses");
    }

    /// The ground layer (docs/archive/TERRAIN.md T0): the data validates, the same seed gives the same ground, and the layer marks
    /// what is on the field: water and fords on the river, the road, the woods; grass on a flat test field.
    static void GroundLayer()
    {
        Check(!Grounds.Validate().Any(), "ground.json validates: " + string.Join("; ", Grounds.Validate()));
        Check(Grounds.All.Count == Enum.GetValues<GroundKind>().Length, "every kind of ground has its rules");
        var p = TerrainParams.Meadow with { River = true };
        var a = new Terrain(21, p);
        Check(a.GroundHash() == new Terrain(21, p).GroundHash() && a.GroundHash() != new Terrain(22, p).GroundHash(), "the same seed gives the same ground");
        var r = a.Rivers.Single();
        var open = r.Path.Skip(55).First(q => !r.AtBridge(q) && !r.AtFord(q) && !r.AtBridge(q + new Vector2(3, 0)) && !r.AtBridge(q - new Vector2(3, 0)));
        Check(a.GroundAt(open) == GroundKind.Water && a.GroundAt(r.Fords[0]) == GroundKind.Ford, "the river is water, shallow at its fords");
        var road = Enumerable.Range(0, 40).Select(i => a.RoadAt(-200 + i * 10)).First(q => a.Rivers.All(rv => rv.Dist(q) > 12));
        Check(a.GroundAt(road) == GroundKind.Road, "the road is road (away from the river: no bridges yet)");
        var trunks = a.Foliage.Where(f => f.Kind is FoliageKind.Pine or FoliageKind.Broadleaf && f.Radius > 0).ToList();
        int inWood = trunks.Count(f => a.GroundAt(f.Pos) == GroundKind.Wood);
        Check(inWood > trunks.Count / 2, $"most trees stand on wood ground ({inWood} of {trunks.Count})");
        Check(a.GroundAt(Vector2.Zero) is not (GroundKind.Wood or GroundKind.DenseWood), "the middle of the field is open");
        var flat = Terrain.Flat();
        Check(flat.GroundAt(new Vector2(30, 30)) == GroundKind.Grass && flat.CoverAt(Vector2.Zero) == 0, "a flat test field is all grass");
        var b = Battle.Empty(3);
        b.StartRecording(3);
        Check(b.Recording!.TerrainVersion == Terrain.Version && Replay.Deserialize("{\"Seed\":1}").TerrainVersion == 0, "a replay keeps the ground version it was made on");
    }

    /// Ground that changes how men move (docs/archive/TERRAIN.md T1): a wood slows horse far more than foot, a road is quick,
    /// mud tires an armoured man, a slope tells on a horse more than on a man.
    static void GroundMoves()
    {
        float Ride(UnitType t, GroundKind k, Func<Battle, Unit, float>? measure = null)
        {
            var b = Battle.Empty(5);
            b.Terrain.Paint(new Vector2(40, 0), 30, k);
            var s = b.AddSquad(0, t, 1, new(40, -10), 1, Vector2.UnitY);
            s.Order = Order.Hold; s.Anchor = new(40, 60); s.Front = Vector2.UnitY;
            var u = s.Units[0];
            if (u.Mounted) u.Speed = u.Horse!.Gallop;
            u.Stamina = 50;
            Run(b, 2);
            return measure?.Invoke(b, u) ?? u.Pos.Y + 10;
        }
        float horseGrass = Ride(UnitType.Lancer, GroundKind.Grass), horseWood = Ride(UnitType.Lancer, GroundKind.Wood);
        float footGrass = Ride(UnitType.Shieldman, GroundKind.Grass), footWood = Ride(UnitType.Shieldman, GroundKind.Wood), footRoad = Ride(UnitType.Shieldman, GroundKind.Road);
        Console.WriteLine($"ground: 2 s ride grass {horseGrass:0.0} m, wood {horseWood:0.0}; walk grass {footGrass:0.0}, wood {footWood:0.0}, road {footRoad:0.0}");
        Check(horseWood < horseGrass * 0.7f && footWood < footGrass && footWood / footGrass > horseWood / horseGrass, "a wood slows horse more than foot");
        Check(footRoad > footGrass, "the road is quicker");
        var heavy = Troops.Get("sworn_masters");
        float Tired(GroundKind k) => Ride(heavy, k, (b, u) => u.Stamina);
        Check(Tired(GroundKind.Mud) < Tired(GroundKind.Grass), "mud tires an armoured man");
        var t = new Terrain(11, TerrainParams.Hills);
        var steep = Enumerable.Range(0, 900).Select(i => new Vector2(-45 + i % 30 * 3, -45 + i / 30 * 3)).MaxBy(q => t.Gradient(q).Length());
        var up = Vector2.Normalize(t.Gradient(steep));
        Check(Battle.SlopeFactor(t, steep, up, true) < Battle.SlopeFactor(t, steep, up), "a horse feels a climb more than a man");
    }

    /// Ground that changes how men fight (docs/archive/TERRAIN.md T1): spears in a wood cannot brace, a horse on stones stumbles
    /// (and the same seed stumbles the same way), high ground is a smooth curve, a downhill charge hits harder,
    /// height carries arrows further.
    static void GroundFights()
    {
        float HorseHurt(GroundKind k)
        {
            var b = Battle.Empty(7);
            b.Terrain.Paint(new Vector2(0, 0), 12, k);
            b.AddSquad(1, Troops.Get("shire_billmen"), 12, new(0, 0), 6, -Vector2.UnitY);
            var l = Lancer(b);
            float hp = l.HorseHp;
            Run(b, 3.5f);
            return l.Mounted ? hp - l.HorseHp : hp; // the braced points wound the horse first
        }
        float grass = HorseHurt(GroundKind.Grass), wood = HorseHurt(GroundKind.Wood);
        Console.WriteLine($"ground: a lancer's horse riding into spears loses {grass:0} hp on grass, {wood:0} in a wood");
        Check(wood < grass, "spears in a wood cannot brace against horse");
        (float speed, Vector2 pos) Gallop(int seed)
        {
            var b = Battle.Empty(seed);
            b.Terrain.Paint(new Vector2(0, 40), 70, GroundKind.Stony);
            var s = b.AddSquad(0, UnitType.Lancer, 1, new(0, -10), 1, Vector2.UnitY);
            s.Order = Order.Hold; s.Anchor = new(0, 90); s.Front = Vector2.UnitY;
            var u = s.Units[0];
            float slowest = float.MaxValue;
            for (int i = 0; i < 60 * 8; i++) { u.Speed = MathF.Max(u.Speed, i % 30 == 0 ? u.Horse!.Gallop : 0); b.Update(1 / 60f); slowest = MathF.Min(slowest, u.Speed); }
            return (slowest, u.Pos);
        }
        var g1 = Gallop(4);
        Check(g1.speed < UnitType.Lancer.Mount!.Gallop * 0.5f, "a horse galloping over stones stumbles");
        Check(Gallop(4).pos == g1.pos, "and the same seed stumbles the same way");
        Check(Battle.HighGround(1, 0, 0) > 0 && Battle.HighGround(1, 0, 0) < Battle.HighGround(3, 0, 0) && Battle.HighGround(30, 0, 0) <= 0.15f
            && Battle.HighGround(-3, 0, 0) < 0 && Battle.HighGround(0, 0, 0) == 0, "high ground: a smooth edge up to 15%");
        Check(Battle.HighGround(1, -0.1f, 6) > Battle.HighGround(1, -0.1f, 1) + 0.05f && Battle.HighGround(1, 0.1f, 6) == Battle.HighGround(1, 0.1f, 1), "a charge down a slope hits harder");
        Check(Battle.HeightRange(0) == 1 && Battle.HeightRange(-5) == 1 && Battle.HeightRange(3) > 1 && Battle.HeightRange(50) == 1.25f, "height carries arrows further, up to a quarter");
    }

    /// Fields built to a layout (docs/archive/TERRAIN.md T2): the deployment ground stays clear at every size of battle, a ridge
    /// rises in front of one army, two hills stand on the wings, broken ground is stony and the fen is mud.
    /// Every kind of ground, many seeds (docs/pre-demo/BATTLEFIELDS.md BF1): always a way across and room to stand; the
    /// steep or uneven deployments the old generator still makes may only grow fewer.
    static void FieldsSound()
    {
        var grounds = new[] { "Meadow", "Farmland", "Forest", "Hills", "Marsh", "Steppe", "Badlands", "Coast", "Taiga", "Highlands", "Tundra", "Desert", "Oasis" };
        int steep = 0, uneven = 0;
        foreach (var name in grounds)
            for (int seed = 1; seed <= 8; seed++)
            {
                var m = TerrainChecks.Of(new Terrain(seed, TerrainParams.Named(name)!));
                Check(m.Frontage >= TerrainChecks.MinFrontage, $"{name} {seed}: a way between the armies ({m.Frontage:0} m)");
                Check(m.Blocked <= 0.1f, $"{name} {seed}: room to deploy ({m.Blocked:P0} blocked)");
                if (m.Slope > TerrainChecks.MaxDeploySlope) steep++;
                if (MathF.Abs(m.HeightGap) > TerrainChecks.MaxHeightGap) uneven++;
            }
        Console.WriteLine($"fields: {steep} of 104 deploy on a steep slope, {uneven} uneven");
        Check(steep == 0 && uneven == 0, "no deployment on a steep slope, neither side far above the other");
    }

    static void Layouts()
    {
        foreach (var g in new[] { TerrainParams.Meadow, TerrainParams.Forest, TerrainParams.Hills, TerrainParams.Marsh, TerrainParams.Badlands })
            foreach (float scale in new[] { 1f, 2.4f })
            {
                var t = new Terrain(13, g with { Scale = scale });
                Check(!t.Foliage.Any(f => f.Radius > 0 && t.Core(f.Pos) && MathF.Abs(f.Pos.Y) > Terrain.MiddleDepth * scale), $"{g.Name} at scale {scale}: no trees or boulders where the armies deploy");
                Check(t.Core(new Vector2(0, -30 * scale)) && t.Core(new Vector2(48 * scale, 0)), $"{g.Name} at scale {scale}: the clear ground grows with the battle");
            }
        Terrain Built(FieldLayout l, int seed = 13) => new(seed, TerrainParams.Hills with { Layouts = new[] { l }, HillsMin = 0, HillsMax = 0 });
        var ridge = Built(FieldLayout.Ridge);
        float side = ridge.RidgeSide == 0 ? -1 : 1;
        Check(ridge.Layout == FieldLayout.Ridge && MathF.Abs(ridge.RidgeZ) > 20 && MathF.Sign(ridge.RidgeZ) == side, "a ridge lies on one army's side");
        Check(ridge.Height(new Vector2(0, ridge.RidgeZ)) > ridge.Height(Vector2.Zero) + 2.5f && ridge.Height(new Vector2(0, ridge.RidgeZ)) > ridge.Height(new Vector2(0, ridge.RidgeZ + side * 28)) + 1,
            "the ridge stands above the field and above the ground behind it");
        var two = Built(FieldLayout.TwoHills);
        Check(two.Height(new Vector2(-48, 0)) > two.Height(Vector2.Zero) + 2 || two.Height(new Vector2(48, 0)) > two.Height(Vector2.Zero) + 2, "two hills stand on the wings");
        int Count(Terrain t, GroundKind k) => Enumerable.Range(0, 41 * 41).Count(i => t.GroundAt(new Vector2(-100 + i % 41 * 5, -100 + i / 41 * 5)) == k);
        var broken = new Terrain(13, TerrainParams.Badlands with { Layouts = new[] { FieldLayout.Broken } });
        var fen = new Terrain(13, TerrainParams.Marsh);
        var forest = new Terrain(13, TerrainParams.Forest);
        Console.WriteLine($"layouts: broken {Count(broken, GroundKind.Stony)} stony, {Count(broken, GroundKind.Scrub)} scrub; fen {Count(fen, GroundKind.Mud)} mud; forest {Count(forest, GroundKind.DenseWood)} thick wood (of 1681)");
        Check(Count(broken, GroundKind.Stony) > 20 && Count(broken, GroundKind.Scrub) > 100, "broken ground is stony and scrubby");
        Check(fen.Layout == FieldLayout.Fen && Count(fen, GroundKind.Mud) > 400, "the fen is mud");
        Check(Count(forest, GroundKind.DenseWood) > 0, "big woods have a thick heart");
        Check(new Terrain(13, TerrainParams.Meadow with { Layouts = null }).Layout == FieldLayout.Open, "no layouts means an open field");
    }

    /// Line features and the rest of the layouts (docs/archive/TERRAIN.md T2): a hedge stops a man except at its gaps, a road over
    /// a river gets a bridge you can walk across dry-shod, a village has houses and fences, a pass has high sides, and a
    /// company in a wood opens its ranks.
    static void HedgesAndBridges()
    {
        var b = Battle.Empty(5);
        b.Terrain.AddFeature(FeatureKind.Hedge, new Vector2(-20, 0), new Vector2(20, 0));
        var s = b.AddSquad(0, UnitType.Shieldman, 1, new(0, -6), 1, Vector2.UnitY);
        s.Order = Order.Hold; s.Anchor = new(0, 10); s.Front = Vector2.UnitY;
        Run(b, 6);
        Check(s.Units[0].Pos.Y < 0, "a hedge stops a man");
        var gap = b.AddSquad(0, UnitType.Shieldman, 1, new(25, -6), 1, Vector2.UnitY);
        gap.Order = Order.Hold; gap.Anchor = new(25, 10); gap.Front = Vector2.UnitY;
        Run(b, 8);
        Check(gap.Units[0].Pos.Y > 8, "but not past its end");
        Check(b.Terrain.CrossesFeature(new Vector2(0, -5), new Vector2(0, 5)) && !b.Terrain.CrossesFeature(new Vector2(25, -5), new Vector2(25, 5)), "a line across a hedge crosses it");

        var river = new Terrain(21, TerrainParams.Meadow with { Layouts = new[] { FieldLayout.RiverLine } });
        var r = river.Rivers.Single();
        Check(river.Layout == FieldLayout.RiverLine && r.Bridges.Length == 1, "a river line has a bridge where the road crosses");
        var (at, along) = r.Bridges[0];
        Check(river.WaterDepth(at) == 0 && river.GroundAt(at) == GroundKind.Bridge && river.Features.Count(f => f.Kind == FeatureKind.Rail) == 2, "the bridge is dry, with a rail each side");
        int seg = Enumerable.Range(0, r.Path.Length - 1).MinBy(i => Vector2.DistanceSquared(r.Path[i], at));
        var aside = at + Vector2.Normalize(r.Path[seg + 1] - r.Path[seg]) * 7; // along the river, off the deck
        Check(river.WaterDepth(aside) > 0.5f || r.AtFord(aside), "beside the bridge is the river");
        Check(MathF.Abs(river.Height(at) - river.Height(at + along * 8)) < 1.2f, "the bridge runs level from bank to bank");

        var village = new Terrain(9, TerrainParams.Farmland with { Layouts = new[] { FieldLayout.Village } });
        Check(village.Foliage.Count(f => f.Kind == FoliageKind.House) >= 6 && village.Features.Any(f => f.Kind == FeatureKind.Fence), "a village has houses and fences");
        Check(village.GroundAt(village.VillageAt) is GroundKind.Street or GroundKind.Road, "with streets between the houses");
        Check(!village.Foliage.Any(f => f.Radius > 0 && MathF.Abs(f.Pos.X) < 50 && MathF.Abs(f.Pos.Y) is > 22 and < 54), "and none of it where the armies deploy");
        var hedges = new Terrain(9, TerrainParams.Farmland with { Layouts = new[] { FieldLayout.Hedgerows } });
        Check(hedges.Features.Count(f => f.Kind == FeatureKind.Hedge) > 8, "hedgerows have hedges");
        Check(!hedges.Features.Any(f => MathF.Abs(f.A.Y) > 22 || MathF.Abs(f.B.Y) > 22), "but not where the armies deploy");
        var pass = new Terrain(9, TerrainParams.Hills with { Layouts = new[] { FieldLayout.Pass }, HillsMin = 0, HillsMax = 0 });
        Check(pass.Height(new Vector2(-110, 0)) > pass.Height(Vector2.Zero) + 6 && pass.Height(new Vector2(110, 0)) > pass.Height(Vector2.Zero) + 6, "a pass has high ground both sides");
        foreach (var l in new[] { FieldLayout.WoodedFlank, FieldLayout.ForestClearing })
        {
            var w = new Terrain(9, TerrainParams.Forest with { Layouts = new[] { l } });
            Check(!w.Foliage.Any(f => f.Radius > 0 && w.Core(f.Pos)), $"{l}: the deployment ground is clear");
        }

        var wood = Battle.Empty(5);
        wood.Terrain.Paint(new Vector2(0, 0), 30, GroundKind.Wood);
        var inWood = wood.AddSquad(0, UnitType.Shieldman, 12, new(0, 0), 6, Vector2.UnitY);
        var open = wood.AddSquad(0, UnitType.Shieldman, 12, new(0, 60), 6, Vector2.UnitY);
        Run(wood, 0.1f);
        Check(inWood.Spacing > open.Spacing * 1.15f, "a company in a wood opens its ranks");
    }

    /// Every layout fights to a result with an idle player (nobody stuck behind a fence, in a village or a bog).
    static void EveryLayoutResolves()
    {
        foreach (var l in Enum.GetValues<FieldLayout>())
        {
            var g = (l switch
            {
                FieldLayout.Hedgerows or FieldLayout.Village => TerrainParams.Farmland,
                FieldLayout.Fen => TerrainParams.Marsh,
                FieldLayout.ForestClearing or FieldLayout.WoodedFlank => TerrainParams.Forest,
                FieldLayout.Broken => TerrainParams.Badlands,
                _ => TerrainParams.Hills,
            }) with { Layouts = new[] { l } };
            var rng = new Random(2);
            var b = new Battle(2, Armies.Random(rng, 3, 0), Armies.Random(rng, 3, 1), new BattleOptions { Ground = g });
            for (int step = 0; b.Winner < 0 && step < 60 * 600; step++) b.Update(1 / 60f);
            Check(b.Winner >= 0, $"a battle on a {l} field resolves");
        }
    }

    /// Sight and cover (docs/archive/TERRAIN.md T3): a wood soaks up arrows, a hedge stops flat shots, a crest hides what is behind
    /// it, men in a wood are unseen from afar, and a hidden company that is found close to the enemy is an ambush.
    static void SightAndCover()
    {
        int Hits(Action<Battle> ground)
        {
            var b = Battle.Empty(8);
            ground(b);
            var bows = b.AddSquad(0, UnitType.Bowman, 12, new(0, -28), 6, Vector2.UnitY);
            var mark = b.AddSquad(1, UnitType.Shieldman, 12, new(0, 0), 6, -Vector2.UnitY);
            bows.Target = mark;
            foreach (var u in mark.Units) u.Hp = 100000; // a mark that does not fall (the troop type itself is shared: leave it be)
            Run(b, 20);
            return mark.Units.Sum(u => (int)(100000 - u.Hp));
        }
        int open = Hits(_ => { }), wood = Hits(b => b.Terrain.Paint(Vector2.Zero, 20, GroundKind.Wood)),
            hedge = Hits(b => b.Terrain.AddFeature(FeatureKind.Hedge, new Vector2(-20, -3.5f), new Vector2(20, -3.5f)));
        Console.WriteLine($"cover: arrow damage on a mark in the open {open}, in a wood {wood}, behind a hedge {hedge}");
        Check(wood < open * 0.8f, "a wood soaks up arrows");
        Check(hedge < open * 0.8f, "a hedge stops flat shots");

        var g = TerrainParams.Hills with { Layouts = new[] { FieldLayout.Ridge }, HillsMin = 0, HillsMax = 0 };
        var none = new ArmySpec("a", 1, new List<Company>());
        var rb = new Battle(13, none, none, new BattleOptions { Ground = g });
        float side = rb.Terrain.RidgeSide == 0 ? -1 : 1;
        var behind = new Vector2(0, rb.Terrain.RidgeZ + side * 22);
        Check(!rb.ClearLine(new Vector2(0, -side * 35), behind), "a crest hides what is behind it");
        Check(rb.ClearLine(new Vector2(0, -side * 35), new Vector2(0, -side * 5)), "but not the open field in front");

        var flat = TerrainParams.Meadow with { Layouts = null, HillsMin = 0, HillsMax = 0, Road = false, Woods = 0, LoneTrees = 0 };
        var wb = new Battle(14, none, none, new BattleOptions { Ground = flat, PlayerWounded = true });
        wb.Terrain.Paint(new Vector2(0, 20), 22, GroundKind.DenseWood);
        var lurk = wb.AddSquad(1, UnitType.Shieldman, 12, new(0, 20), 6, -Vector2.UnitY);
        var walk = wb.AddSquad(0, UnitType.Shieldman, 12, new(0, -40), 6, Vector2.UnitY);
        Run(wb, 1.2f);
        Check(!wb.Visible(lurk, 0) && wb.Visible(walk, 1), "men in a wood are not seen from afar; men in the open are");
        foreach (var u in walk.Units) u.Pos += new Vector2(0, 46); // walk up to the edge of the wood
        walk.Anchor += new Vector2(0, 46);
        Run(wb, 1.2f);
        Check(wb.Visible(lurk, 0), "close up you see them");
        Check(wb.History.Any(h => h.Text.Contains("from cover")), "and a company found that close is an ambush");
    }

    /// A battlefield river: carved below its banks, slow to wade, quicker at the fords; the map has rivers with bridges.
    static void Rivers()
    {
        var t = new Terrain(21, TerrainParams.Meadow with { River = true });
        var r = t.Rivers.Single();
        var mid = r.Path.Skip(55).First(q => !r.AtBridge(q) && !r.AtBridge(q + new Vector2(6, 0)) && !r.AtBridge(q - new Vector2(6, 0)) && !r.AtFord(q)); // open water, off the bridge
        Check(t.Height(mid) < t.Height(mid + new Vector2(0, 12)) - 0.8f || t.Height(mid) < t.Height(mid - new Vector2(0, 12)) - 0.8f, "the river runs below its banks");
        Check(t.WaterDepth(mid) > 1 && t.WaterDepth(r.Fords[0]) is > 0 and < 0.5f, "deep in the stream, shallow at a ford");
        Check(!t.Foliage.Any(f => f.Radius > 0 && t.WaterDepth(f.Pos) > 0), "no trees in the water");
        float Cross(Vector2 at)
        {
            var b = new Battle(3, new ArmySpec("a", 1, new List<Company>()), new ArmySpec("b", 1, new List<Company>()), new BattleOptions { Ground = TerrainParams.Meadow with { River = true }, PlayerWounded = true });
            var s = b.AddSquad(0, UnitType.Shieldman, 1, at - new Vector2(0, 8), 1, Vector2.UnitY);
            s.Anchor = at + new Vector2(0, 8);
            float time = 0;
            while (s.Units[0].Pos.Y < at.Y + 6 && time < 30) { b.Update(1 / 60f); time += 1 / 60f; }
            return time;
        }
        var br = new Terrain(3, TerrainParams.Meadow with { River = true }).Rivers.Single();
        float deep = Cross(br.Path[50]), ford = Cross(br.Fords[0]);
        Console.WriteLine($"river: wading takes {deep:0.0}s, the ford {ford:0.0}s");
        Check(deep > ford * 1.2f, "a ford is the quick way over");
        var m = WorldMap.Generate(11);
        Check(m.Rivers.Count == 4 && m.Rivers.All(rv => rv.Fords.Length > 0), "the map has four rivers with bridges");
        Check(m.Settlements.All(s => m.RiverDist(s.Pos) > 4), "no settlement stands in a river");
    }

    /// The AI reads the ground (docs/archive/TERRAIN.md T5): on a ridge, the side on the crest lets the other come up to it, and
    /// still fights to a result.
    static void HoldsTheCrest()
    {
        var g = TerrainParams.Hills with { Layouts = new[] { FieldLayout.Ridge }, HillsMin = 0, HillsMax = 0 };
        for (int seed = 1; seed <= 3; seed++)
        {
            var b = new Battle(seed, Armies.Random(new Random(seed), 2, 0), Armies.Random(new Random(seed), 2, 1), new BattleOptions { Ground = g, AutoPlayer = true, PlayerWounded = true });
            Check(b.Places.Any(p => p.Kind is PlaceKind.Crest or PlaceKind.Knoll), "the survey finds the ridge");
            int r = b.Terrain.RidgeSide, low = 1 - r;
            Vector2 Line(int team) { var l = b.SquadsOf(team).Where(s => s.Company != null && Armies.RoleOf(s.Company) == "infantry" && s.Alive > 0).ToList(); return l.Count == 0 ? b.Centroid(team) : l.Aggregate(Vector2.Zero, (a, s) => a + s.Center) / l.Count; }
            var start = Line(r);
            var fwd = Vector2.Normalize(Line(low) - start);
            float moved = 0;
            while (b.Winner < 0 && b.Time < 600)
            {
                b.Update(1 / 60f);
                if (Vector2.Distance(Line(r), Line(low)) < 32) break; // lines met: the crest meets a charge at its foot (its counter-charge trigger)
                moved = MathF.Max(moved, Vector2.Dot(Line(r) - start, fwd));
            }
            Console.WriteLine($"crest {seed}: the side on the ridge came {moved:0.0} m forward before the lines met at {b.Time:0}s");
            Check(moved < 8, "the side on the crest does not leave it first");
            while (b.Winner < 0 && b.Time < 600) b.Update(1 / 60f);
            Check(b.Winner >= 0, "a battle on a ridge resolves");
        }
    }

    /// The AI's horse picks a company on good going over one standing in mud.
    static void HorseAvoidsBadGround()
    {
        var flat = TerrainParams.Steppe with { HillsMin = 0, HillsMax = 0, Layouts = new[] { FieldLayout.Open } };
        var mine = new ArmySpec("a", 1, new List<Company> { new("commons_bowmen", 16, "archers"), new("commons_bowmen", 16, "archers") });
        var theirs = new ArmySpec("b", 1, new List<Company> { new("brevon_lancers", 12, "horse") });
        foreach (int muddy in new[] { 0, 1 })
        {
            var b = new Battle(4, mine, theirs, new BattleOptions { Ground = flat, PlayerWounded = true });
            var bows = b.SquadsOf(0).Where(s => s.Company?.Troop == "commons_bowmen").ToList();
            b.Terrain.Paint(bows[muddy].Center, 6, GroundKind.Mud);
            var horse = b.SquadsOf(1).First(s => s.Cavalry && s.Company != null);
            while (horse.Target == null && b.Time < 60) b.Update(1 / 60f);
            Check(horse.Target == bows[1 - muddy], "the horse charges the company on firm ground, not the one in mud");
        }
    }

    /// On a river line the AI never sets a company's ground in deep water: it goes over by the crossing.
    static void TakesTheFord()
    {
        var g = TerrainParams.Meadow with { Layouts = new[] { FieldLayout.RiverLine } };
        var rng = new Random(6);
        var b = new Battle(6, Armies.Random(rng, 2, 0), Armies.Random(rng, 2, 1), new BattleOptions { Ground = g, AutoPlayer = true, PlayerWounded = true });
        Check(b.Places.Any(p => p.Kind is PlaceKind.Ford or PlaceKind.Bridge), "the survey finds the crossings");
        int wet = 0, looks = 0;
        while (b.Winner < 0 && b.Time < 600)
        {
            b.Update(1 / 60f);
            if (b.Time < 90 && (int)(b.Time * 60) % 30 == 0)
                foreach (var s in b.Squads.Where(s => s.Alive > 0 && s.Order == Order.Hold && s.Company != null))
                {
                    looks++;
                    if (b.Terrain.WaterDepth(s.Anchor) > 0.6f) wet++;
                }
        }
        Check(looks > 0 && wet == 0, "no company is told to stand in deep water");
        Check(b.Winner >= 0, "a battle on a river line resolves");
    }

    /// Tools for the player (docs/archive/TERRAIN.md T6): the ground's line, order warnings, stakes, and the Pathfinder perk.
    static void GroundForThePlayer()
    {
        Check(Grounds.Describe(GroundKind.Grass) == "GRASS. GOOD GOING.", "plain grass is good going");
        var wood = Grounds.Describe(GroundKind.Wood);
        Check(wood.StartsWith("WOOD. COVER FROM ARROWS. HORSE SLOWED. NO FORMATION."), "a wood says what it does: " + wood);
        Check(Grounds.Describe(GroundKind.Road).Contains("QUICK GOING"), "a road is quick");

        var b = Battle.Empty(5);
        b.Terrain.Paint(new Vector2(0, 40), 12, GroundKind.Wood);
        var horse = b.AddSquad(0, Troops.Get("brevon_lancers"), 6, Vector2.Zero, 6, Vector2.UnitY);
        var foot = b.AddSquad(0, UnitType.Shieldman, 6, new(20, 0), 6, Vector2.UnitY);
        Run(b, 0.1f);
        Check(b.GroundWarning(new[] { horse }, new Vector2(0, 40)) == "HORSE IN THE WOOD: SLOWED, NO CHARGE.", "sending horse into a wood warns you");
        Check(b.GroundWarning(new[] { foot }, new Vector2(20, 40)) == null, "open ground does not");
        b.Terrain.AddFeature(FeatureKind.Hedge, new Vector2(-30, 20), new Vector2(30, 20));
        Check(b.GroundWarning(new[] { foot }, new Vector2(20, 40)) == null, "a hedge in the way is no warning (they go round)");
    }

    /// Longbowmen's stakes stop horse but let men on foot through; each company plants them once.
    static void Stakes()
    {
        var bows = Troops.Get("longbowmen");
        Check(bows.Has("stakes") && !Troops.Get("town_crossbows").Has("stakes"), "longbowmen carry stakes");
        float Crossed(bool mounted, out string? second)
        {
            var b = Battle.Empty(5);
            var archers = b.AddSquad(0, bows, 10, new(0, -4), 10, Vector2.UnitY);
            archers.Order = Order.Hold; archers.Anchor = new(0, -4); archers.Front = Vector2.UnitY;
            Run(b, 0.1f);
            var shield = b.AddSquad(0, UnitType.Shieldman, 4, new(-60, -60), 4, Vector2.UnitY);
            Check(b.CannotStake(shield) != null, "only longbowmen can plant stakes");
            Check(b.PlantStakes(archers) == null, "longbowmen plant stakes");
            second = b.PlantStakes(archers);
            foreach (var u in archers.Units) u.Pos += new Vector2(0, -30); // out of the way
            archers.Anchor = new(0, -34);
            var came = b.AddSquad(1, mounted ? Troops.Get("brevon_lancers") : UnitType.Shieldman, 8, new(0, 14), 8, -Vector2.UnitY);
            came.Order = Order.Hold; came.Anchor = new(0, -12); came.Front = -Vector2.UnitY;
            var stakes = b.Terrain.Features.Where(f => f.Kind == FeatureKind.Stakes).ToList();
            float half = stakes.Max(f => MathF.Max(MathF.Abs(f.A.X), MathF.Abs(f.B.X))), line = stakes[0].A.Y;
            var through = new HashSet<Unit>();
            for (int i = 0; i < 60 * 12; i++)
            {
                var was = came.Units.Select(u => u.Pos).ToList();
                b.Update(1 / 60f);
                for (int k = 0; k < came.Units.Count; k++) // crossed the staked front itself, not round its end
                    if (was[k].Y >= line && came.Units[k].Pos.Y < line && MathF.Abs(came.Units[k].Pos.X) < half) through.Add(came.Units[k]);
            }
            return through.Count;
        }
        float riders = Crossed(true, out var again), men = Crossed(false, out _);
        Console.WriteLine($"stakes: {riders} of 8 riders and {men} of 8 men on foot got through");
        Check(again != null, "a company plants its stakes once");
        Check(riders == 0, "horse cannot cross stakes");
        Check(men >= 4, "men on foot slip between them");

        // From behind (the side that planted them) their own riders go over the stakes and break them.
        var b = Battle.Empty(5);
        var archers = b.AddSquad(0, bows, 10, new(0, -4), 10, Vector2.UnitY);
        archers.Order = Order.Hold; archers.Anchor = new(0, -4); archers.Front = Vector2.UnitY;
        Run(b, 0.1f);
        Check(b.PlantStakes(archers) == null, "stakes planted for the ride from behind");
        foreach (var u in archers.Units) u.Pos += new Vector2(60, 0); // out of the way
        archers.Anchor = new(60, -4);
        var line = b.Terrain.Features.First(f => f.Kind == FeatureKind.Stakes).A.Y;
        var own = b.AddSquad(0, Troops.Get("brevon_lancers"), 8, new(0, -14), 8, Vector2.UnitY);
        own.Order = Order.Hold; own.Anchor = new(0, 12); own.Front = Vector2.UnitY;
        Run(b, 10);
        int over = own.Units.Count(u => u.Pos.Y > line + 1);
        int broken = b.Terrain.Features.Count(f => f.Kind == FeatureKind.Stakes && f.Broken);
        Console.WriteLine($"stakes from behind: {over} of 8 riders over, {broken} runs broken");
        Check(over >= 6 && broken > 0, "riders from behind ride their own stakes down");
    }

    /// Pathfinder: your men lose half the pace a wood costs.
    static void Pathfinder()
    {
        float Walk(bool perk)
        {
            var o = new BattleOptions();
            if (perk) o.Perks.Add("Pathfinder");
            var b = Battle.Empty(5, o);
            b.Terrain.Paint(new Vector2(0, 15), 25, GroundKind.Wood);
            var s = b.AddSquad(0, UnitType.Shieldman, 1, Vector2.Zero, 1, Vector2.UnitY);
            s.Order = Order.Hold; s.Anchor = new(0, 30); s.Front = Vector2.UnitY;
            float time = 0;
            while (s.Units[0].Pos.Y < 28 && time < 60) { b.Update(1 / 60f); time += 1 / 60f; }
            return time;
        }
        float plain = Walk(false), finder = Walk(true);
        Console.WriteLine($"pathfinder: 30 m of wood in {plain:0.0}s, {finder:0.0}s with the perk");
        Check(finder < plain * 0.93f, "Pathfinder men cross a wood quicker");
    }

    /// Pathing (docs/archive/TERRAIN.md T4): an order across a river goes by the ford when one is near, rather than wading the deep.
    static void GoesToFord()
    {
        var g = TerrainParams.Meadow with { River = true, Road = false, Layouts = new[] { FieldLayout.Open } };
        var r = new Terrain(3, g with { Scale = 1 }).Rivers.Single();
        var ford = r.Fords[0];
        int fi = Enumerable.Range(0, r.Path.Length).MinBy(i => Vector2.DistanceSquared(r.Path[i], ford));
        var at = r.Path[Math.Min(r.Path.Length - 1, fi + 7)]; // up the river from the ford
        float Crossing(bool paths, out float deepest)
        {
            var b = new Battle(3, new ArmySpec("a", 1, new List<Company>()), new ArmySpec("b", 1, new List<Company>()), new BattleOptions { Ground = g, PlayerWounded = true });
            var s = b.AddSquad(0, UnitType.Shieldman, 6, at - new Vector2(0, 16), 3, Vector2.UnitY);
            s.Order = Order.Hold; s.Anchor = at + new Vector2(0, 16); s.Front = Vector2.UnitY;
            if (!paths) s.PathTimer = float.MaxValue;
            float time = 0;
            deepest = 0;
            while (s.Units.Any(u => !u.Dead && Vector2.Distance(u.Pos, s.Anchor) > 6) && time < 90)
            {
                b.Update(1 / 60f); time += 1 / 60f;
                foreach (var u in s.Units) if (b.Terrain.WaterDepth(u.Pos) > 0.6f) deepest += 1 / 60f; // man-seconds in deep water
            }
            return time;
        }
        float straight = Crossing(false, out float wade), routed = Crossing(true, out float ford2);
        Console.WriteLine($"river: straight over {straight:0.0}s ({wade:0} man-s in deep water), by the ford {routed:0.0}s ({ford2:0} man-s)");
        Check(ford2 < wade * 0.5f, "a company sent over a river crosses at the ford"); // its outer files may still step off the ford
        Check(routed < 90, "and gets there");
    }

    /// Pathing: a wide company sent through a long hedge finds the gap and all of it gets through.
    static void FilesThroughGap()
    {
        var b = Battle.Empty(5);
        b.Terrain.AddFeature(FeatureKind.Hedge, new Vector2(-60, 0), new Vector2(18, 0));
        b.Terrain.AddFeature(FeatureKind.Hedge, new Vector2(26, 0), new Vector2(60, 0));
        var s = b.AddSquad(0, UnitType.Shieldman, 16, new(-20, -14), 8, Vector2.UnitY);
        s.Order = Order.Hold; s.Anchor = new(-20, 14); s.Front = Vector2.UnitY;
        bool routed = false;
        float time = 0;
        while (s.Units.Any(u => u.Pos.Y < 4) && time < 60) { b.Update(1 / 60f); time += 1 / 60f; routed |= s.Path != null; }
        Console.WriteLine($"hedge: a company of 16 through the gap in {time:0.0}s");
        Check(routed && s.Units.All(u => u.Pos.Y > 4), "a company finds the gap in a hedge and all of it gets through");
        Check(!b.WayBlocked(new Vector2(-20, -14), new Vector2(-20, -40), false) && b.WayBlocked(new Vector2(-20, -14), new Vector2(-20, 14), false), "a hedge blocks the way, open ground does not");
        // The dotted line you see while drawing an order goes the same way: through the gap.
        var c = Battle.Empty(5);
        c.Terrain.AddFeature(FeatureKind.Hedge, new Vector2(-60, 0), new Vector2(18, 0));
        c.Terrain.AddFeature(FeatureKind.Hedge, new Vector2(26, 0), new Vector2(60, 0));
        var q = c.AddSquad(0, UnitType.Shieldman, 16, new(6, -14), 8, Vector2.UnitY);
        c.Update(1 / 60f);
        var route = c.Route(q, new(6, 14));
        Check(route != null && route.Any(p => MathF.Abs(p.Y) < 2 && p.X > 17 && p.X < 27) && c.Route(q, new(6, -40)) == null, "the order's dotted line shows the way through the gap, and none on open ground");
    }

    /// Pathing close up: a company whose places lie a few metres past a short fence walks round its end (the last enemy bows
    /// once stood pressed to a village fence with their places 4 m beyond it, never settled, never shot, and the battle stalled).
    static void RoundTheNearFence()
    {
        var b = Battle.Empty(6);
        b.Terrain.AddFeature(FeatureKind.Fence, new Vector2(-5, 0), new Vector2(5, 0));
        var s = b.AddSquad(0, UnitType.Shieldman, 8, new(0, -2), 8, Vector2.UnitY);
        s.Order = Order.Hold; s.Anchor = new(0, 4); s.Front = Vector2.UnitY;
        float time = 0;
        while ((s.Marching || time == 0 || s.Units.Any(u => Vector2.Distance(u.Pos, u.Slot) > 1.5f)) && time < 40) { b.Update(1 / 60f); time += 1 / 60f; } // slots march with the company (BattleMarch.cs): wait till it is there
        Console.WriteLine($"fence: a company 6 m off its places, past a fence, settles in {time:0.0}s");
        Check(s.Units.All(u => u.Pos.Y > 0.5f && Vector2.Distance(u.Pos, u.Slot) <= 1.5f), "it walks round the near fence and settles in its places");
    }

    /// Pathing: a company in a fenced yard finds its 2.4 m gate. Fences once closed every 2.5 m cell they touched, so gaps under
    /// about 5 m were shut to the flow field: the last enemy bows walked into a village garden, never got out, and the battle stalled.
    static void OutOfTheYard()
    {
        var b = Battle.Empty(7);
        b.Terrain.AddFeature(FeatureKind.Fence, new Vector2(-10, 0), new Vector2(5, 0)); // the front, the gate near one end, away from the way out
        b.Terrain.AddFeature(FeatureKind.Fence, new Vector2(7.4f, 0), new Vector2(10, 0));
        b.Terrain.AddFeature(FeatureKind.Fence, new Vector2(-10, 0), new Vector2(-10, 12));
        b.Terrain.AddFeature(FeatureKind.Fence, new Vector2(10, 0), new Vector2(10, 12));
        b.Terrain.AddFeature(FeatureKind.Fence, new Vector2(-10, 12), new Vector2(10, 12));
        var s = b.AddSquad(0, UnitType.Shieldman, 8, new(-5, 6), 4, -Vector2.UnitY);
        s.Order = Order.Hold; s.Anchor = new(-5, -20); s.Front = -Vector2.UnitY;
        float time = 0;
        while (s.Units.Any(u => u.Pos.Y > -1) && time < 60) { b.Update(1 / 60f); time += 1 / 60f; }
        Console.WriteLine($"yard: a company of 8 out through a 2.4 m gate in {time:0.0}s");
        Check(s.Units.All(u => u.Pos.Y < -1), "a company finds the narrow gate out of a fenced yard");
    }

    /// Pathing: a charge with no company left to hit goes round the hedge for the captain behind it (a battle once stalled
    /// with the last enemy company pressed against a hedge, the lone captain on the far side).
    static void ChargeFindsCaptain()
    {
        var b = Battle.Empty(5);
        b.Terrain.AddFeature(FeatureKind.Hedge, new Vector2(-60, 0), new Vector2(18, 0));
        b.Terrain.AddFeature(FeatureKind.Hedge, new Vector2(26, 0), new Vector2(60, 0));
        b.Player.Pos = new(-20, -10);
        var s = b.AddSquad(1, UnitType.Shieldman, 8, new(-20, 10), 4, -Vector2.UnitY);
        s.Order = Order.Charge;
        float time = 0;
        while (!b.Player.Dead && s.Units.All(u => Vector2.Distance(u.Pos, b.Player.Pos) > 3) && time < 60) { b.Update(1 / 60f); time += 1 / 60f; }
        Console.WriteLine($"hedge: the charge reaches the captain in {time:0.0}s");
        Check(time < 60, "a charge with no company to hit goes round the hedge for the captain");
    }

    /// Pathing: flow fields are cached, the cache stays small, and the same goal is not built twice.
    static void FlowCacheBound()
    {
        var b = Battle.Empty(5);
        b.Terrain.AddFeature(FeatureKind.Hedge, new Vector2(-80, 0), new Vector2(80, 0));
        var s = b.AddSquad(0, UnitType.Shieldman, 4, new(0, -20), 2, Vector2.UnitY);
        s.Order = Order.Hold; s.Front = Vector2.UnitY;
        for (int i = 0; i < 80; i++) { s.Anchor = new(-60 + i * 1.5f, 30); s.PathTimer = 0; s.Path = null; b.Update(1 / 60f); }
        Check(b.FlowCached <= 48 && b.FlowBuilds > 0, "the flow cache stays bounded");
        int built = b.FlowBuilds;
        s.Anchor = new(-60, 30); s.PathTimer = 0; s.Path = null; b.Update(1 / 60f);
        s.Anchor = new(-60.5f, 30.5f); s.PathTimer = 0; s.Path = null; b.Update(1 / 60f);
        Check(b.FlowBuilds <= built + 1, "a goal near one already built uses the cached field");
    }

    /// Two AI generals: the reserve stays back until it is needed, and the field still resolves.
    static void Generals()
    {
        var rng = new Random(3);
        var a = Armies.Random(rng, 2, 0);
        a = a with { Companies = a.Companies.Concat(new[] { new Company("manor_foot", 16, "infantry"), new Company("manor_foot", 12, "infantry") }).ToList() };
        var b = new Battle(14, a, Armies.Random(rng, 2, 1), new BattleOptions { AutoPlayer = true, PlayerWounded = true });
        bool heldBack = false;
        for (int step = 0; b.Winner < 0 && step < 60 * 600; step++)
        {
            b.Update(1 / 60f);
            var inf = b.SquadsOf(0).Where(s => s.Company != null && s.Alive > 0 && Armies.RoleOf(s.Company) == "infantry").ToList();
            if (inf.Any(s => s.Order == Order.Charge) && inf.Any(s => s.Order == Order.Hold)) heldBack = true; // one company waits while the line charges
        }
        Check(b.Winner >= 0, "an AI-vs-AI battle with a reserve resolves");
        Check(heldBack, "the AI keeps an infantry reserve back");
    }

    static void ShieldsLead()
    {
        Company C(string id) => new(id, 40, "infantry");
        var army = new ArmySpec("mix", 1, new List<Company> { C("greatswords"), C("men_at_arms"), C("greatswords"), C("men_at_arms") });
        var b = new Battle(3, army, army, new BattleOptions());
        float Ahead(bool shield) => b.SquadsOf(1).Where(s => s.Company != null && s.Units[0].Type.HasShield == shield).Average(s => -s.Center.Y);
        Check(Ahead(true) > Ahead(false) + 3, "the general draws up his shields in front");
        for (int i = 0; i < 60 * 12; i++) b.Update(1 / 60f);
        Check(Ahead(true) > Ahead(false) + 3, $"and they stay in front on the march ({Ahead(true):0} vs {Ahead(false):0})");
    }

    static void HorseDown()
    {
        var b = Battle.Empty(5);
        var l = Lancer(b);
        b.HitHorse(l, 999, b.EnemyCaptain);
        Check(!l.Mounted && b.DeadHorses.Count == 1 && l.Action == UnitAction.Stagger, "a slain horse throws its rider");
    }

    /// The heightmap matches its grid, the centre field is open, trunks are solid and slopes slow you down.
    static void Ground()
    {
        var t = new Terrain(42);
        Check(MathF.Abs(t.Height(new Vector2(-Terrain.BattleHalf + 10 * Terrain.BattleStep, -Terrain.BattleHalf + 7 * Terrain.BattleStep)) - t.GridHeight(10, 7)) < 1e-4f,
            "height samples the mesh vertices exactly");
        for (float x = -200; x <= 200; x += 7)
            for (float z = -200; z <= 200; z += 7)
                Check(float.IsFinite(t.Height(new Vector2(x, z))) && MathF.Abs(t.Height(new Vector2(x, z))) < 60, "heights stay sane");
        Check(t.Foliage.Count(f => f.Kind is FoliageKind.Broadleaf or FoliageKind.Pine) > 150, "the land is wooded");
        Check(!t.Foliage.Any(f => f.Radius > 0 && t.Core(f.Pos) && MathF.Abs(f.Pos.Y) > Terrain.MiddleDepth), "no trees or boulders where the armies deploy");
        var tree = t.Foliage.First(f => f.Kind == FoliageKind.Broadleaf);
        var p = tree.Pos + new Vector2(0.05f, 0);
        Check(t.PushOut(ref p, 0.35f) && Vector2.Distance(p, tree.Pos) >= tree.Radius + 0.34f, "trunks push units out");

        // Walking up a slope is slower than walking down it.
        var steepest = Vector2.Zero;
        for (float x = -45; x <= 45; x += 3)
            for (float z = -50; z <= 50; z += 3)
                if (t.Gradient(new Vector2(x, z)).Length() > t.Gradient(steepest).Length()) steepest = new Vector2(x, z);
        var up = Vector2.Normalize(t.Gradient(steepest));
        Check(Battle.SlopeFactor(t, steepest, up) < 1 && Battle.SlopeFactor(t, steepest, -up) > 1, "uphill is slower than downhill");
    }

    /// Archers told to hold their arrows do not shoot.
    static void HoldFire()
    {
        var b = Battle.Empty(6);
        var bows = b.AddSquad(0, UnitType.Bowman, 4, new(0, -10), 4, Vector2.UnitY);
        bows.FireAtWill = false;
        b.AddSquad(1, UnitType.Shieldman, 4, new(0, 15), 4, -Vector2.UnitY);
        Run(b, 3);
        Check(b.Arrows.Count == 0, "held arrows stay on the string");
        bows.FireAtWill = true;
        Run(b, 3);
        Check(b.Arrows.Count > 0, "fire at will looses arrows");
    }

    /// A soldier's worth for TroopTree: how long he stands (`Troops.Toughness`) times how hard he hits (`Troops.Offence`), a man who
    /// shoots counted twice (he strikes from afar before the lines meet) and one who rides twice again (his horse takes blows and charges).
    static float Power(UnitType t) => Troops.Toughness(t) * Troops.Offence(t) * (t.Ammo > 0 ? 2 : 1) * (t.Mount != null ? 2 : 1);

    /// The upgrade trees are sound: every line climbs in tier, and higher tiers are better soldiers.
    static void TroopTree()
    {
        Check(!Troops.Validate().Any(), "troops.json validates: " + string.Join("; ", Troops.Validate()));
        var levies = Troops.Get("brevon_fyrd");
        var clansmen = Troops.Get("clansmen");
        Check(levies.Tier == 1 && levies.UpgradesTo.Length >= 4, "levies branch into several lines");
        Check(clansmen.Tier == 1 && clansmen.UpgradesTo.Length >= 3, "clansmen branch into several lines");
        foreach (var t in Troops.All) Check(t.UpgradesTo.Length == 0 || t.UpgradeXp > 0, $"{t.Name} has upgradeXp when it upgrades");
        var weaker = Troops.All.SelectMany(t => t.UpgradesTo.Select(Troops.Get).Where(n => Power(n) <= Power(t)).Select(n => $"{t.Id} -> {n.Id} ({Power(t):0.0} -> {Power(n):0.0})")).ToList();
        Check(weaker.Count == 0, "every upgrade is a better soldier: " + string.Join("; ", weaker));
        // Skar peaks at V too: its kinsmen climb to IV, its boar and bear riders from III to V.
        for (int tier = 1; tier <= 4; tier++) Check(Troops.Tree("clansmen").Any(t => t.Tier == tier), $"clansmen tree reaches tier {Style.Numerals[tier]}");
        Check(Troops.Tree("storm_squires").Any(t => t.Tier == 5 && t.Order == ""), "the riders reach tier V");
        // Brevon peaks at V (docs/pre-demo/TROOP_DESIGN.md): its levies climb to it, the last step by knighting.
        for (int tier = 1; tier <= 5; tier++) Check(Troops.Tree("brevon_fyrd").Any(t => t.Tier == tier), $"levies tree reaches tier {Style.Numerals[tier]}");
        Check(Troops.Tree("brevon_fyrd").All(t => t.Tier <= 5), "and stops there");
        Check(Troops.All.Count(t => !t.Leader && !t.Wild) >= 80, $"6-tier troop tree ({Troops.All.Count(t => !t.Leader)} troops)");
        var roots = Factions.Cultures.SelectMany(cul => new[] { cul.Root, Factions.NobleFoot(cul.Id), Factions.NobleHorse(cul.Id) }).Where(id => id != "").Append("cutthroats").Distinct();
        var reachable = roots.SelectMany(Troops.Tree).Select(t => t.Id).ToHashSet(); // all culture/subculture roots, castle noble roots, and cutthroats
        var missed = Troops.All.Where(t => !t.Leader && !t.Wild && t.Class != UnitClass.Caster && t.Id != Campaign.GreatBeast && !reachable.Contains(t.Id)).Select(t => t.Id).ToList(); // the Great Beast is bought, not drilled
        Check(missed.Count == 0, "every troop can be reached by upgrading a culture's recruits: " + string.Join(", ", missed));
        var mageRoots = Factions.Cultures.Select(cul => Factions.MageRoot(cul.Id)).Where(id => id != "").Distinct();
        var magi = mageRoots.SelectMany(Troops.Tree).Select(t => t.Id).ToHashSet(); // mages are super units: hired at each realm's mage root, never drilled from recruits
        var badMagi = Troops.All.Where(t => !t.Wild && t.Class == UnitClass.Caster && (!magi.Contains(t.Id) || reachable.Contains(t.Id))).Select(t => t.Id).ToList();
        Check(badMagi.Count == 0, "every mage rises from its culture's mage root, and no recruit becomes one: " + string.Join(", ", badMagi));
    }

    /// The sprites are PNG files (SpriteBake): Data/sprites holds every part the code paints, at the size the rig expects,
    /// for both colour schemes, and the PNG codec reads back what it writes.
    static void SpritesBaked()
    {
        var img = new Color[] { Color.Transparent, new(12, 200, 90), new(255, 255, 255), new(1, 2, 3), Color.Transparent, new(90, 40, 200) };
        var (back, w, h) = Png.Decode(Png.Encode(img, 3, 2));
        Check(w == 3 && h == 2 && back.AsSpan().SequenceEqual(img), "a PNG reads back as written");
        foreach (bool cb in new[] { false, true })
        {
            var baked = SpriteBake.Load(cb);
            Check(baked != null, "Data/sprites is baked (run --bake-sprites)");
            if (baked == null) return;
            var painted = SpriteSheet.Paint(cb ? Style.ColorBlind() : Style.Standard());
            var have = baked.ToDictionary(p => p.Key);
            var missing = painted.Where(p => !have.ContainsKey(p.Key)).Select(p => p.Key).ToList();
            Check(missing.Count == 0, $"every painted part is baked (run --bake-sprites): {string.Join(", ", missing.Take(8))}");
            var resized = painted.Where(p => have.TryGetValue(p.Key, out var b) && (b.W != p.W || b.H != p.H)).Select(p => p.Key).ToList();
            Check(resized.Count == 0, $"baked parts keep the rig's size: {string.Join(", ", resized.Take(8))}");
            Check(baked.Count == painted.Count, "no baked part the code does not know");
        }
    }

    /// Every sprite any troop's look can ask for exists, for every side.
    static void Sprites()
    {
        var sheet = new SpriteSheet();
        IEnumerable<string> Keys(UnitType t)
        {
            var l = t.Look;
            if (l.Beast) yield break; // a beast is drawn from neutral w* parts, checked below
            foreach (var v in new[] { "f", "s", "b" })
            {
                yield return $"torso.{l.Body}.{v}";
                yield return $"boot.{l.Feet}.{v}";
                yield return $"{l.HeadKey}.{v}";
                if (l.Head != "none") yield return $"helm.{l.Head}.{v}";
                if (l.Tabard) yield return $"tabard.{v}";
            }
            yield return $"sleeve.{l.Body}"; yield return $"leg.{l.Legs}"; yield return $"hand.{l.Hands}"; yield return Weapons.Of(l.Weapon).Art; // a make is drawn as its base
            if (l.Shield != "none") yield return $"shield.{l.Shield}";
            if (l.Plume) yield return "plume";
            if (l.Cape) yield return "cape";
            if (t.Mount != null) { yield return "hbody.saddle"; yield return "hbody.caparison"; }
        }
        foreach (var t in Troops.All)
            foreach (var k in Keys(t))
                for (int p = 0; p < Style.Sides.Length; p++)
                    Check(sheet.Rects.ContainsKey($"{k}/{p}"), $"sprite {k}/{p} for {t.Name}");
        foreach (var k in new[] { "hbody", "hneck", "hhead", "hchest", "hrump", "hface", "hleg", "htail", "wbody", "whead", "wleg", "wtail" })
            Check(sheet.Rects.ContainsKey(k + "/n"), $"horse coat sprite {k}");
        foreach (var e in Enum.GetValues<Emblem>())
            for (int p = 0; p < Style.Sides.Length; p++) Check(sheet.Rects.ContainsKey($"flag.{(int)e}/{p}"), $"company banner flag.{(int)e}/{p}");
        var torso = sheet.Rects["torso.mail.f/0"];
        Check(MathF.Abs((torso.Height - 2) * Style.Px - 0.675f) < 0.05f, "a torso keeps its size in metres");
        Check(sheet.Rects.Values.Any(r => r.Height > 90), "polearms are painted at full length");
        Console.WriteLine($"sprites: {sheet.Rects.Count} parts for {Style.Sides.Length} palettes, atlas {sheet.Filled * 100 / SpriteSheet.H}% full");
    }

    /// Two men of one troop can look different (face, helm, weapon, height), the same man always looks the same,
    /// the player and creatures are drawn as their look says, and every varied look has its sprites.
    static void TroopVariety()
    {
        var sheet = new SpriteSheet();
        var b = Battle.Empty(3);
        var men = b.AddSquad(1, Troops.Get("manor_foot"), 40, new(0, 20), 8, -Vector2.UnitY).Units;
        var looks = men.Select(Variety.Of).ToList();
        Check(looks.Select(l => l.Visage).Distinct().Count() >= 12, $"forty shieldmen show many faces ({looks.Select(l => l.Visage).Distinct().Count()})");
        Check(looks.Select(l => l.Head).Distinct().Count() > 1 && looks.Select(l => l.Weapon).Distinct().Count() > 1, "some wear another helm or carry another weapon");
        Check(looks.Count(l => l.Head == men[0].Type.Look.Head) > 15, "most keep the troop's own helm");
        Check(men.All(u => ReferenceEquals(Variety.Of(u), Variety.Of(u))), "a man's look is the same every frame");
        var heights = men.Select(u => Physique.Of(u, Variety.Of(u)).Height).ToList();
        Check(heights.Distinct().Count() > 30 && heights.Max() - heights.Min() > 0.15f && heights.All(h => h > 0.78f && h < 1.22f), "heights differ a good deal, about their people's norm");
        var player = b.Units.First(u => u.IsPlayer);
        Check(Variety.Of(player) == player.Type.Look && Physique.Of(player, player.Type.Look) == Physique.Of(player.Type.Look), "the player is drawn exactly as his kit, in his own body");
        var wolf = Troops.All.First(t => t.Look.Beast);
        Check(Variety.Of(wolf, 5) == wolf.Look, "a creature is drawn as its troop");
        var named = men[0];
        named.SoldierId = 42;
        var first = Variety.Of(named);
        named.Index = 999;
        Check(Variety.Of(named) == first, "a named man keeps his looks wherever he stands");
        int missing = 0;
        foreach (var t in Troops.All)
            for (int seed = 0; seed < 60; seed++)
            {
                var l = Variety.Of(t, seed);
                if (l.NeutralHead) foreach (var v in new[] { "f", "s", "b" }) if (!sheet.Rects.ContainsKey($"{l.HeadKey}.{v}/n")) missing++;
                if (l.Head != "none" && !sheet.Rects.ContainsKey($"helm.{l.Head}.f/0")) missing++;
                if (!sheet.Rects.ContainsKey(l.Weapon + "/0") || !SpriteSheet.Grip.ContainsKey(l.Weapon)) missing++;
            }
        Check(missing == 0, $"every varied look has its sprites ({missing} missing)");
        Console.WriteLine($"variety: {Variety.Visages} faces, {looks.Select(l => (l.Visage, l.Head, l.Weapon)).Distinct().Count()} looks among 40 shieldmen");
    }

    // ---------- campaign (docs/CAMPAIGN.md section 11) ----------

    /// A battle bigger than the field holds: reserves wait, march on, and every man is accounted for; 200 men run in real time.
    static void BigBattle()
    {
        var rng = new Random(5);
        var b = new Battle(5, Scaled(Armies.Random(rng, 2, 0), 2.2f, 100), Scaled(Armies.Random(rng, 2, 1), 2.2f, 200),
            new BattleOptions { AutoPlayer = true, PlayerWounded = true, Cap = 200 });
        int fielded = b.Units.Count(u => !u.IsLeader), firstCompanies = b.Squads.Count(q => q.Company != null);
        Check(fielded <= 210, $"the field holds about 200 men ({fielded})");
        var watch = System.Diagnostics.Stopwatch.StartNew();
        for (int i = 0; i < 600; i++) b.Update(1 / 60f);
        double tps = 600 / watch.Elapsed.TotalSeconds;
        Console.WriteLine($"big battle: {fielded} men fielded, {tps:0} ticks/s");
        Check(tps >= 60, $"a 200-man battle runs in real time ({tps:0} ticks/s)");
        for (int step = 0; b.Winner < 0 && step < 60 * 900; step++) b.Update(1 / 60f);
        var r = b.Result();
        Check(r.Winner >= 0, "the big battle ends");
        Check(r.Companies.All(c => c.Standing + c.Fled + c.Fallen == c.Start), "every man is standing, fled or fallen");
        Check(r.Companies.Count(c => c.Deployed) > firstCompanies, $"reserves marched on ({firstCompanies} -> {r.Companies.Count(c => c.Deployed)} companies)");
        // Roadmap E1: 400 men on the field still run faster than real time.
        var h = new Battle(6, Scaled(Armies.Random(rng, 3, 0), 3.4f, 300), Scaled(Armies.Random(rng, 3, 1), 3.4f, 400),
            new BattleOptions { AutoPlayer = true, PlayerWounded = true });
        int huge = h.Units.Count(u => !u.IsLeader);
        for (int i = 0; i < 120; i++) h.Update(1 / 60f); // warm up
        watch.Restart();
        for (int i = 0; i < 600; i++) h.Update(1 / 60f);
        double htps = 600 / watch.Elapsed.TotalSeconds;
        Console.WriteLine($"huge battle: {huge} men fielded, {htps:0} ticks/s");
        Check(huge is > 320 and <= 410, $"the field holds about 400 men ({huge})");
        Check(htps >= 60, $"a 400-man battle runs in real time ({htps:0} ticks/s)");
    }

    static void StackBattle()
    {
        var c = Campaign.New(82);
        c.Player.Pos = c.S.Settlements.First(t => t.Kind == SettlementKind.Town && !c.Refuses(t)).Pos;
        c.S.Gold = 2000;
        var co = c.Player.Companies.First(k => Rules.RoleOf(k) == "infantry");
        co.Stack("brevon_fyrd").AddXp(1e6f);
        c.Promote(co, co.Stack("brevon_fyrd"), "manor_foot", 5);
        var bandit = c.S.Parties.First(p => p.Kind == PartyKind.Bandit);
        bandit.Pos = c.Player.Pos;
        c.Encounter = bandit;
        var setup = c.PrepareBattle(bandit);
        setup.Options.AutoPlayer = true;
        setup.Options.PlayerWounded = true;
        var spec = setup.Player.Companies.First(k => k.Id == co.Id);
        Check(spec.Mix != null && spec.Mix.Length == 2, "the battle gets both stacks of the company");
        var b = new Battle(setup.Seed, setup.Player, setup.Enemy, setup.Options);
        var squads = b.Squads.Where(q => q.Company?.Id == co.Id).ToList();
        Check(squads.Count == 1, "a mixed company is one squad");
        Check(squads[0].Units.Select(u => u.Type.Id).Distinct().Count() == 2, "of two kinds of men");
        for (int step = 0; b.Winner < 0 && step < 60 * 600; step++) b.Update(1 / 60f);
        var result = b.Result();
        var cr = result.Companies.First(r => r.Id == co.Id);
        Check(cr.Stacks != null && cr.Stacks.Count == 2 && cr.Stacks.Sum(st => st.Start) == cr.Start, "its result comes back per stack");
        Check(cr.Stacks!.All(st => st.Start == st.Standing + st.Fled + st.Fallen), "every man of every stack is accounted for");
        int before = co.Men + co.Wounded;
        var report = c.FinishBattle(result, setup);
        var line = report.Companies.First(r => r.Name == co.Name);
        Check(line.MenBefore == line.MenAfter + line.Killed + line.Wounded + line.Captured + line.FledLost, "the report accounts for every man");
        Check(co.Ledger.Count == 1 && co.Battles >= 1, "the company's ledger records the fight");
        Console.WriteLine($"stack battle: {(report.Won ? "won" : "lost")}, {co.Name} {before} -> {co.Men}+{co.Wounded}W [{string.Join(", ", cr.Stacks.Select(st => $"{st.Troop} {st.Start}->{st.Standing}"))}]");
    }

    /// Named men in battle (docs/archive/LEGACY.md L2): placed as real units, their kills and fates come back by id and reach the roll,
    /// the company's best man may earn a name, and a battle with named men replays exactly.
    static void NamedMenFight()
    {
        var c = Campaign.New(84);
        c.Player.Cooldown = 1e6f;
        c.Tick(24); c.Encounter = null; c.Arrived = null;
        foreach (var k in c.Player.Companies) for (int i = 0; i < 3; i++) c.NameMan(k, "test");
        int named = c.Player.Companies.Sum(k => k.Roll.Count);
        var bandit = c.S.Parties.First(p => p.Kind == PartyKind.Bandit && !p.Down);
        bandit.Pos = c.Player.Pos;
        c.Encounter = bandit;
        var setup = c.PrepareBattle(bandit);
        setup.Options.AutoPlayer = true;
        setup.Options.PlayerWounded = true;
        Check(setup.Player.Companies.Sum(k => k.Named?.Length ?? 0) == named, "the battle gets every fit named man");
        var b = new Battle(setup.Seed, setup.Player, setup.Enemy, setup.Options);
        b.StartRecording(setup.Seed);
        int placed = b.Units.Count(u => u.SoldierId != 0);
        int onField = setup.Player.Companies.Where(k => b.Squads.Any(q => q.Company?.Id == k.Id)).Sum(k => k.Named?.Length ?? 0);
        Check(placed == onField && placed > 0, $"each named man of a company on the field is one of its units ({placed} of {onField})");
        Check(b.Units.Where(u => u.SoldierId != 0).All(u => setup.Player.Companies.Any(k => k.Named?.Any(m => m.Id == u.SoldierId && m.Troop == u.Type.Id) == true)), "of his own troop");
        for (int step = 0; b.Winner < 0 && step < 60 * 600; step++) b.Update(1 / 60f);
        var result = b.Result();
        var fates = result.Companies.Where(r => r.Named != null).SelectMany(r => r.Named!).ToList();
        Check(fates.Count == placed, "each named man's fate comes back");
        Check(result.Companies.Where(r => r.Named != null).All(r => r.Named!.Sum(n => n.Kills) <= r.Kills), "his kills are among the company's");
        var rec = b.FinishRecording()!;
        var back = Replay.Deserialize(rec.Serialize());
        Check(back.Matches(back.Play()), "a battle with named men replays exactly");
        var before = c.Player.Companies.SelectMany(k => k.Roll).ToDictionary(m => m.Id, m => m.Kills);
        c.FinishBattle(result, setup);
        foreach (var f in fates)
        {
            var m = c.Player.Companies.SelectMany(k => k.Roll).Concat(c.S.Fallen).FirstOrDefault(x => x.Id == f.Id);
            Check(m != null && m.Kills == before[f.Id] + f.Kills, "his kills reach the roll");
            Check(!f.Fell || m!.Hurt || m.Fate != "", "one who fell is hurt or lost");
            Check(f.Fell || f.Fled || m!.Fate is "" or "left", "one who stood comes home");
        }
        Console.WriteLine($"named men fight: {(result.Winner == 0 ? "won" : "lost")}, {placed} placed, {fates.Count(f => f.Fell)} fell, {fates.Sum(f => f.Kills)} kills; " +
            $"best man {result.Companies.Max(r => r.BestKills)} kills");
    }

    /// Auto-resolve (L2): named men share their stack's odds, so a hard-lost fight costs named men too.
    static void AutoResolveNamedMen()
    {
        int lost = 0, men = 0;
        for (int seed = 0; seed < 6; seed++)
        {
            var c = Campaign.New(90 + seed);
            c.Player.Cooldown = 1e6f;
            c.Tick(24); c.Encounter = null; c.Arrived = null;
            foreach (var k in c.Player.Companies) for (int i = 0; i < 5; i++) c.NameMan(k, "test");
            int had = c.Player.Companies.Sum(k => k.Roll.Count);
            men += had;
            var lord = c.S.Parties.Where(p => p.Kind == PartyKind.Lord && !p.Down && c.Hostile(c.Player, p)).OrderByDescending(p => p.Men).First();
            lord.Pos = c.Player.Pos;
            c.Encounter = lord;
            var setup = c.PrepareBattle(lord);
            var r = Rules.AutoResolve(setup.Side0, setup.Side1, new Rng(new CampaignState { Seed = seed + 1 }));
            Check(r.Companies.All(x => x.Named == null), "auto-resolve hands back no fought fates");
            c.FinishBattle(r with { Winner = 1, Captain = LeaderFate.Wounded }, setup);
            lost += had - c.Player.Companies.Sum(k => k.Roll.Count); // a company wiped out takes its roll with it
        }
        Console.WriteLine($"auto-resolve named men: {lost} of {men} lost in six lost fights");
        Check(lost > 0, "auto-resolving a lost fight costs named men too");
    }

    /// Fighting for your men (docs/archive/LEGACY.md L8): a fallen named man you stand over is got out (saved), which the result
    /// carries; the "bring him home" goal names him and is lost if he dies; your named men are heard in the log.
    static void PullBack()
    {
        var spec = new Company("manor_foot", 10, "infantry", 7, "Test Guard", Named: new[] { new NamedSpec(5, "manor_foot", "Hob the Red") });
        var b = new Battle(5, new ArmySpec("mine", 0, new List<Company> { spec }), new ArmySpec("theirs", 0, new List<Company> { new("brevon_fyrd", 30, "infantry", 9) }),
            new BattleOptions { Goals = true });
        var hob = b.Units.First(u => u.SoldierId == 5);
        Check(Battle.NameOf(hob) == "Hob the Red", "a named man is known by name in the battle");
        b.Ward = hob;
        var goal = Battle.GoalKinds.First(g => g.Id == "bringhome");
        Check(b.GoalText(goal) == "BRING HOB THE RED HOME", "the goal names him");
        // He falls; you stand over him.
        b.KillForTest(hob, b.SquadsOf(1).First().Units[0]);
        Check(b.Events.Any(e => e.Text.Contains("Hob the Red is down")), "his fall is heard");
        Check(b.Rescuable(hob), "he can still be got out");
        b.Player.Pos = hob.Pos + new Vector2(1, 0);
        b.Player.Fled = false;
        for (int i = 0; i < 60 * 3 && !hob.Saved && b.Winner < 0; i++) { b.Player.Pos = hob.Pos + new Vector2(1, 0); b.Update(1 / 60f); }
        Check(hob.Saved && !b.Rescuable(hob), "standing over him gets him out");
        Check(b.Result().Companies.First(r => r.Id == 7).Named!.First(n => n.Id == 5) is { Fell: true, Saved: true }, "the result says he fell but was saved");
        Check(b.GoalState(goal) >= 0, "and the goal is not lost");
        // A second battle: he dies and nobody comes.
        var b2 = new Battle(6, new ArmySpec("mine", 0, new List<Company> { spec }), new ArmySpec("theirs", 0, new List<Company> { new("brevon_fyrd", 30, "infantry", 9) }), new BattleOptions());
        var hob2 = b2.Units.First(u => u.SoldierId == 5);
        b2.Ward = hob2;
        b2.KillForTest(hob2, b2.SquadsOf(1).First().Units[0]);
        b2.Player.Pos = hob2.Pos + new Vector2(30, 0);
        for (int i = 0; i < 60 * 65 && b2.Winner < 0; i++) b2.Update(1 / 60f);
        Check(!hob2.Saved && b2.GoalState(goal) == -1, "left where he fell, he is lost, and the goal with him");
    }

    /// Named men in the fight (docs/archive/COMPANY.md C6): a man of yours hard pressed near you raises an alert, at most one every
    /// 20 s; he speaks by his nature when he fells a captain or a horseman and when his brother falls; the battle plays as before.
    static void NamedInTheFight()
    {
        var named = new[] { new NamedSpec(5, "manor_foot", "Hob the Red", Nature: "Grim", Brothers: new[] { 6 }), new NamedSpec(6, "manor_foot", "Wat", Nature: "Merry", Brothers: new[] { 5 }, Lad: true) };
        Battle Make() => new(5, new ArmySpec("mine", 0, new List<Company> { new("manor_foot", 10, "infantry", 7, "Test Guard", Named: named) }),
            new ArmySpec("theirs", 0, new List<Company> { new("brevon_fyrd", 30, "infantry", 9), new("march_scouts", 6, "cavalry", 10) }), new BattleOptions());
        var b = Make();
        var hob = b.Units.First(u => u.SoldierId == 5);
        var foe = b.SquadsOf(1).First().Units[0];
        Check(Battle.NamedOf(hob)?.Nature == "Grim" && Battle.NamedOf(b.Units.First(u => u.SoldierId == 6))?.Lad == true, "the battle knows his nature and the lad");
        void Press() { hob.Hp = hob.Type.MaxHp * 0.3f; foe.Hp = foe.Type.MaxHp; foe.Pos = hob.Pos + new Vector2(1, 0); hob.Target = foe; b.Player.Pos = hob.Pos + new Vector2(20, 0); }
        for (int i = 0; i < 40; i++) { Press(); b.Update(1 / 60f); }
        Check(b.Alerts.Count(a => a.Kind == "pressed") == 1 && b.Alerts.First(a => a.Kind == "pressed").Text == "Hob the Red is hard pressed", "a named man hard pressed raises the alert");
        for (int i = 0; i < 60 * 5; i++) { Press(); b.Update(1 / 60f); }
        Check(b.Alerts.Count(a => a.Kind == "pressed") == 1, "and not again within 20 s");
        // He fells a horseman, then their captain; then his brother falls.
        var rider = b.Units.First(u => u.Team == 1 && u.Mounted && !u.IsLeader);
        b.KillForTest(rider, hob);
        Check(b.Spoken.Count == 1 && b.Spoken[0].Text == "Got the horseman. Next.", "he speaks when he fells a rider (by his nature)");
        b.KillForTest(b.Units.First(u => u.Team == 1 && u.IsLeader), hob);
        Check(b.Spoken.Count == 2 && b.Spoken[1].Text.Contains("captain"), "and when he fells their captain");
        b.KillForTest(b.Units.First(u => u.SoldierId == 6), foe);
        Check(b.Spoken.Count == 3 && b.Spoken[2].Text == "They killed Wat. They will pay for it.", "and when his brother falls");
        // Words change nothing: two battles from the same start, one with men who speak, end the same.
        var quiet = new Battle(5, new ArmySpec("mine", 0, new List<Company> { new("manor_foot", 10, "infantry", 7, "Test Guard") }),
            new ArmySpec("theirs", 0, new List<Company> { new("brevon_fyrd", 30, "infantry", 9), new("march_scouts", 6, "cavalry", 10) }), new BattleOptions());
        var loud = Make();
        for (int i = 0; i < 60 * 40 && loud.Winner < 0; i++) { loud.Update(1 / 60f); quiet.Update(1 / 60f); }
        Check(loud.Units.Count(u => u.Active) == quiet.Units.Count(u => u.Active) && loud.Time == quiet.Time, "the fight goes the same with or without them");
    }

    /// A recorded battle with player orders and input, saved to JSON and played back, ends exactly the same.
    /// A replay of a battle with your own captain in it (his built unit type rides in the options) saves and plays back.
    static void ReplayCaptain()
    {
        var cap = new CaptainState();
        var opts = new BattleOptions { PlayerType = Rules.CaptainType(cap), PlayerSide = Rules.CaptainType(cap, side: true), AutoPlayer = true };
        var b = new Battle(31, Armies.Random(new Random(31), 2, 0), Armies.Random(new Random(32), 2, 1), opts);
        b.StartRecording(31);
        for (int i = 0; i < 60 * 20 && b.Winner < 0; i++) b.Update(1 / 60f);
        var rec = b.FinishRecording()!;
        var again = Replay.Deserialize(rec.Serialize()).Play();
        Check(rec.Winner == again.Winner && again.Units.Count(u => u.Dead) == rec.Dead, "a replay with your captain plays back the same");
    }

    static void ReplayExact()
    {
        var rng = new Random(9);
        var b = new Battle(31, Armies.Random(rng, 2, 0), Armies.Random(rng, 2, 1), new BattleOptions { Weather = new Weather(17, 0.5f) });
        b.StartRecording(31);
        var mine = b.Commanded.ToList();
        for (int step = 0; b.Winner < 0 && step < 60 * 300; step++)
        {
            if (step == 60) foreach (var s in mine) { s.Order = Order.Charge; }
            if (step == 120) mine[0].Formation = Formation.ShieldWall;
            if (step == 200) mine[^1].Target = b.SquadsOf(1).First();
            b.Input = new PlayerInput { Facing = MathHelper.PiOver2, Move = new Vector2(0, step % 300 < 150 ? 1 : 0), Attack = step % 50 < 20, Dir = (AttackDir)(step / 70 % 4) };
            b.Update(1 / 60f);
        }
        var rec = b.FinishRecording()!;
        var back = Replay.Deserialize(rec.Serialize());
        var again = back.Play();
        Console.WriteLine($"replay: {rec.Frames.Count} ticks, winner {again.Winner} after {again.Time:0.0}s, {again.Units.Count(u => u.Dead)} dead (recorded {rec.Winner}, {rec.Time:0.0}s, {rec.Dead})");
        Check(back.Matches(again), "a replay reproduces its battle exactly");
        // With the banner, the last stand and goals (P6), rallying now and then.
        var p6 = new Battle(32, Armies.Random(rng, 2, 0), Armies.Random(rng, 2, 1), new BattleOptions { Banner = true, LastStand = true, Goals = true });
        p6.StartRecording(32);
        for (int step = 0; p6.Winner < 0 && step < 60 * 300; step++)
        {
            p6.Input = new PlayerInput { Facing = MathHelper.PiOver2, Move = new Vector2(0, 1), Attack = step % 50 < 20, Rally = step % 400 == 399 };
            p6.Update(1 / 60f);
        }
        var rec6 = p6.FinishRecording()!;
        var back6 = Replay.Deserialize(rec6.Serialize());
        Check(back6.Matches(back6.Play()), "and with a banner, a last stand and goals");
    }

    /// Folding a worn company into a fuller one (docs/archive/COMBAT_QOL.md Q1): its standing men join, the fallen stay home, each
    /// company's result still counts its own men, refusals have reasons, and a replay repeats the fold.
    static void RunsThemDown()
    {
        var b = Battle.Empty(5);
        var mine = b.AddSquad(0, Troops.Get("manor_foot"), 20, new Vector2(0, -8), 10, new Vector2(0, 1));
        var theirs = b.AddSquad(1, Troops.Get("brevon_fyrd"), 20, new Vector2(0, 8), 10, new Vector2(0, -1));
        void Break() { foreach (var u in b.Units.Where(u => u.Team == 1 && u.Active)) { u.Routing = true; u.Routs = 9; u.Morale = 0; } }
        Break();
        int Down() => theirs.Units.Count(u => u.Dead);
        for (int i = 0; i < 60 * 40; i++) { Break(); b.Update(1 / 60f); }
        Check(b.Winner == 0, "a broken army has lost the field");
        Check(Down() >= 5, $"your men on Hold run down the broken after the win ({Down()} of {theirs.Units.Count} cut down)");
        Check(mine.Chasing, "and are still after them");
    }

    static void FoldCompanies()
    {
        ArmySpec Mine() => new("mine", 0, new List<Company> { new("manor_foot", 16, "infantry", 1, "Full"), new("manor_foot", 12, "infantry", 2, "Worn",
            Named: new[] { new NamedSpec(9, "manor_foot", "Wat") }), new("march_scouts", 8, "cavalry", 3, "Horse") });
        ArmySpec Theirs() => new("theirs", 0, new List<Company> { new("brevon_fyrd", 30, "infantry", 9) });
        var b = new Battle(41, Mine(), Theirs(), new BattleOptions());
        b.StartRecording(41);
        Squad Of(Battle x, int id) => x.Squads.First(s => s.Company?.Id == id);
        var (full, worn, horse) = (Of(b, 1), Of(b, 2), Of(b, 3));
        Check(b.CannotMerge(worn, full)?.Contains("LOST NO MEN") == true, "an unhurt company has no gaps to bring");
        var killer = b.SquadsOf(1).First().Units[0];
        foreach (var u in worn.Units.Where(u => u.SoldierId == 0).Take(8).ToList()) b.KillForTest(u, killer);
        b.Update(1 / 60f);
        Check(b.CannotMerge(horse, full) != null && b.CannotMerge(worn, horse) != null, "horse and foot do not fold together");
        Check(b.CannotMerge(worn, full) == null, $"a worn company can fold into a full one ({b.CannotMerge(worn, full)})");
        int n = b.Merge(worn, full);
        Check(n == 4 && full.Alive == 20 && full.Units.Count(u => u.Active) == 20, $"its four standing men join the full company ({n}, {full.Alive})");
        Check(worn.FoldedInto == full && worn.Alive == 0 && !b.Commanded.Contains(worn), "the worn company leaves your command");
        Check(b.CannotMerge(full, worn) != null, "and cannot take men in");
        for (int i = 0; i < 60 * 4 && b.Winner < 0; i++) b.Update(1 / 60f);
        Check(b.Units.First(u => u.SoldierId == 9).Squad == full, "the named man fights in his new company");
        var res = b.Result().Companies;
        var r1 = res.First(r => r.Id == 1);
        var r2 = res.First(r => r.Id == 2);
        Check(r1.Start == 16 && r2.Start == 12 && r2.Fallen >= 8, $"each company's result counts its own men (full {r1.Start}, worn {r2.Start}, worn fallen {r2.Fallen})");
        Check(r2.Named!.Any(m => m.Id == 9) && r1.Named!.All(m => m.Id != 9), "the named man's deeds go home to his own company");
        // A replay: archers thin a company (hand-made kills are not recorded), then it folds in.
        var levies = new ArmySpec("mine", 0, new List<Company> { new("brevon_fyrd", 16, "infantry", 1), new("brevon_fyrd", 12, "infantry", 2) });
        var c = new Battle(42, levies, new ArmySpec("theirs", 0, new List<Company> { new("crossbowmen", 30, "archers", 9) }), new BattleOptions());
        c.StartRecording(42);
        var (cFull, cWorn) = (Of(c, 1), Of(c, 2));
        int at = -1;
        for (int i = 0; i < 60 * 120 && c.Winner < 0 && (at < 0 || i < at + 60 * 5); i++)
        {
            if (at < 0 && cFull.Units.Any(u => u.Dead) && c.Merge(cFull, cWorn) > 0) at = i; // the front company is shot first
            c.Update(1 / 60f);
        }
        var rec = c.FinishRecording()!;
        var again = Replay.Deserialize(rec.Serialize()).Play();
        Check(at >= 0 && Of(again, 1).FoldedInto == Of(again, 2) && rec.Matches(again), $"a replay repeats the fold (folded at tick {at})");
    }

    /// Reordering divisions, custom hotkeys, and drag-and-drop same-type fill-till-max merging (in deployment & battle, plus replay).
    static void DivisionReorderAndMerge()
    {
        var mine = new ArmySpec("mine", 0, new List<Company>
        {
            new("manor_foot", 40, "infantry", 1, "First Foot"),
            new("longbowmen", 20, "archers", 2, "Bows"),
            new("manor_foot", 36, "infantry", 3, "Second Foot"),
            new("manor_foot", 12, "infantry", 4, "Third Foot"),
        });
        var theirs = new ArmySpec("theirs", 0, new List<Company> { new("brevon_fyrd", 30, "infantry", 9) });
        var b = new Battle(77, mine, theirs, new BattleOptions());
        Squad Of(Battle x, int id) => x.Squads.First(s => s.Company?.Id == id);

        // 1. ReorderCommanded changes Commanded order without shifting Battle.Squads indices.
        var s1 = Of(b, 1); var s2 = Of(b, 2); var s3 = Of(b, 3); var s4 = Of(b, 4);
        var beforeOrder = b.Commanded.ToList();
        int origIdx1 = b.Squads.IndexOf(s1), origIdx3 = b.Squads.IndexOf(s3);
        b.ReorderCommanded(s3, 0);
        var ordered = b.Commanded.ToList();
        Check(ordered[0] == s3 && ordered.Count == beforeOrder.Count && ordered[1] == beforeOrder.First(x => x != s3), "reordering moves division to slot 1");
        Check(b.Squads.IndexOf(s1) == origIdx1 && b.Squads.IndexOf(s3) == origIdx3, "Squads indices stay stable for replays");

        // 2. Different-type divisions cannot drag-merge.
        Check(b.CannotMergeSameType(s2, s1, deploying: true) != null, "archers cannot merge into infantry");

        // 3. Same-type fill-till-max partial merge: 40 + 36 -> cap 66, so 26 move into s1 (leaving 10 in s3).
        int cap = Battle.MaxDivisionSize(s1);
        Check(cap == 66, $"manor_foot max division size is 66 (got {cap})");
        int moved = b.MergeUpToMax(s3, s1, deploying: true);
        Check(moved == 26 && s1.Alive == 66 && s3.Alive == 10 && s3.FoldedInto == null,
            $"partial merge fills larger division to max ({moved} moved, s1={s1.Alive}, s3={s3.Alive})");

        // 4. Already-full division rejects further merges.
        Check(b.CannotMergeSameType(s4, s1, deploying: true)?.Contains("FULL") == true, "full division cannot take more men");

        // 5. Smaller same-type divisions merge completely when all fit (10 + 12 -> 22 in larger s4, s3 folds).
        int moved2 = b.MergeUpToMax(s3, s4, deploying: true);
        Check(moved2 == 10 && s4.Alive == 22 && s3.Alive == 0 && s3.FoldedInto == s4,
            $"full merge folds smaller division into larger ({moved2} moved, s4={s4.Alive})");

        // 6. Replay reproduces partial fill-till-max merges in battle.
        var c = new Battle(78, mine, theirs, new BattleOptions());
        c.StartRecording(78);
        var (c1, c3) = (Of(c, 1), Of(c, 3));
        c.Update(1 / 60f);
        int repMoved = c.MergeUpToMax(c3, c1, deploying: false);
        Check(repMoved == 26 && c1.Alive == 66 && c3.Alive == 10, "in-battle fill-till-max merge works");
        for (int i = 0; i < 60 && c.Winner < 0; i++) c.Update(1 / 60f);
        var rec = c.FinishRecording()!;
        var again = Replay.Deserialize(rec.Serialize()).Play();
        Check(Of(again, 1).Alive == c1.Alive && Of(again, 3).Alive == c3.Alive && rec.Matches(again),
            "replay reproduces partial fill-till-max merge");

        // 7. CampaignState persists DivisionOrder and DivisionBinds through JSON round-trip.
        var st = new CampaignState
        {
            DivisionOrder = new List<int> { 3, 1, 2, 4 },
            DivisionBinds = new Dictionary<int, string> { [3] = "F1", [1] = "1" },
        };
        var back = CampaignState.Deserialize(st.Serialize());
        Check(back.DivisionOrder.SequenceEqual(new[] { 3, 1, 2, 4 }) && back.DivisionBinds[3] == "F1",
            "save keeps division order and custom division keybinds");
    }

    /// Lances are thrust-only, auto-couch at full gallop, toggle/cancel cleanly, and connect on a charge.
    static void LanceCombatAndAutoCouch()
    {
        var lanceGear = Gear.Get("lance");
        Check(lanceGear.Thrust, "lance gear is marked thrust-only");
        var cap = new CaptainState();
        cap.Kit.Weapon = "lance";
        cap.Kit.Horse = "courser";
        var opts = new BattleOptions
        {
            PlayerType = Rules.CaptainType(cap),
            PlayerMount = Mount.Warhorse,
        };
        var b = Battle.Empty(91, opts);
        var p = b.Player;
        p.Horse = Mount.Warhorse;
        p.HorseHp = p.Horse.Hp;
        Check(Battle.IsLance(p) && Battle.CanCouch(p), "mounted captain with lance can couch");

        // 1. Attacking with a lance always thrusts (even when AimDir is Left).
        b.Input = new PlayerInput { Attack = true, Dir = AttackDir.Left, Facing = 0 };
        b.Update(1 / 60f);
        Check(p.Swing == AttackDir.Thrust, "lance attack locks to Thrust, never sideways slash");
        b.Input = new PlayerInput { Attack = false, Dir = AttackDir.Left, Facing = 0 };
        for (int i = 0; i < 90; i++) b.Update(1 / 60f);

        // 2. Galloping with a lance auto-couches without pressing Couch.
        p.Pos = new Vector2(0, 0);
        p.Heading = p.Facing = 0;
        for (int i = 0; i < 180; i++)
        {
            b.Input = new PlayerInput { Throttle = 1, Sprint = true, Facing = 0 };
            b.Update(1 / 60f);
        }
        Check(p.Couched, $"galloping with a lance auto-couches (speed={p.Speed:0.0})");

        // 3. Pressing Couch raises the lance and suppresses auto-couch until slowing down.
        b.Input = new PlayerInput { Throttle = 1, Sprint = true, Couch = true, Facing = 0 };
        b.Update(1 / 60f);
        Check(!p.Couched && p.CouchSuppressed, "pressing Couch raises the lance");
        for (int i = 0; i < 20; i++)
        {
            b.Input = new PlayerInput { Throttle = 1, Sprint = true, Facing = 0 };
            b.Update(1 / 60f);
        }
        Check(!p.Couched, "lance stays raised while still in the same gallop");

        // 4. Pressing Couch again re-couches immediately; pressing Block cleanly raises it.
        b.Input = new PlayerInput { Throttle = 1, Sprint = true, Couch = true, Facing = 0 };
        b.Update(1 / 60f);
        Check(p.Couched, "pressing Couch re-couches immediately");
        b.Input = new PlayerInput { Throttle = 1, Sprint = true, Block = true, Facing = 0 };
        b.Update(1 / 60f);
        Check(!p.Couched && p.Action == UnitAction.Block, "blocking cleanly cancels couch into block");

        // 5. Couched lance charge hits a footman ahead with knockback.
        var foe = b.AddSquad(1, Troops.Get("brevon_fyrd"), 1, new Vector2(p.Pos.X + 12f, p.Pos.Y), 1, -Vector2.UnitX).Units[0];
        foe.Pos = new Vector2(p.Pos.X + 12f, p.Pos.Y);
        p.CouchSuppressed = false;
        p.Couched = true;
        int hitsBefore = b.LanceHits;
        for (int i = 0; i < 120 && b.LanceHits == hitsBefore; i++)
        {
            b.Input = new PlayerInput { Throttle = 1, Sprint = true, Facing = 0 };
            b.Update(1 / 60f);
        }
        Check(b.LanceHits > hitsBefore, "couched lance charge connects cleanly");
    }

    /// Battle speed (docs/archive/COMBAT_QOL.md Q4): fast forward runs the sim in its usual small steps, so three sixtieths at once
    /// play exactly as three ticks one by one.
    static void AdvanceSteps()
    {
        var rng = new Random(4);
        var (a, e) = (Armies.Random(rng, 2, 0), Armies.Random(rng, 2, 1));
        var one = new Battle(51, a, e, new BattleOptions());
        var fast = new Battle(51, a, e, new BattleOptions());
        foreach (var s in one.Commanded) s.Order = Order.Charge;
        foreach (var s in fast.Commanded) s.Order = Order.Charge;
        for (int i = 0; i < 60 * 20; i++) one.Update(1 / 60f);
        for (int i = 0; i < 20 * 20; i++) fast.Advance(3 / 60f);
        Check(MathF.Abs(one.Time - fast.Time) < 1e-3f && one.Units.Count(u => u.Dead) == fast.Units.Count(u => u.Dead)
            && one.Units.Zip(fast.Units).All(p => Vector2.DistanceSquared(p.First.Pos, p.Second.Pos) < 1e-6f), "three ticks at once play as three ticks one by one");
    }

    /// Relieving the line and splitting a company (docs/archive/COMBAT_QOL.md Q2).
    static void RelieveAndSplit()
    {
        // A tired company at blows is relieved: the fresh one takes the line, the tired one ends behind it.
        var b = Battle.Empty(61);
        var tired = b.AddSquad(0, Troops.Get("men_at_arms"), 16, new(0, 0), 8, Vector2.UnitY); // relieving the line needs tier III (TI1)
        var fresh = b.AddSquad(0, Troops.Get("men_at_arms"), 16, new(0, -18), 8, Vector2.UnitY);
        var foe = b.AddSquad(1, Troops.Get("brevon_fyrd"), 30, new(0, 8), 10, -Vector2.UnitY);
        var horse = b.AddSquad(0, Troops.Get("march_scouts"), 8, new(20, -10), 8, Vector2.UnitY);
        tired.Order = Order.Charge;
        tired.Target = foe;
        for (int i = 0; i < 60 * 20 && !tired.InContact; i++) b.Update(1 / 60f);
        Check(tired.InContact, "the tired company is at blows");
        Check(b.CannotRelieve(tired, horse) != null, "horse cannot relieve foot");
        Check(b.Relieve(tired, fresh) == null && fresh.Anchor == tired.Anchor, $"a fresh company takes the tired one's line ({b.CannotRelieve(tired, fresh)})");
        bool broke = false;
        for (int i = 0; i < 60 * 40 && b.Winner < 0; i++) { b.Update(1 / 60f); broke |= tired.BreakOffUntil > 0; }
        float behind = Vector2.Dot(tired.Centroid() - fresh.Centroid(), Vector2.UnitY);
        Check(broke && tired.RelievedBy == null && behind < -4, $"the tired men broke off and stand behind the fresh line ({behind:0.0} m)");

        // A split company stands as two halves that report as one, and rejoin whole.
        var c = new Battle(62, new ArmySpec("mine", 0, new List<Company> { new("men_at_arms", 20, "infantry", 5), new("manor_foot", 20, "infantry", 6) }), new ArmySpec("theirs", 0, new List<Company> { new("brevon_fyrd", 20, "infantry", 9) }), new BattleOptions());
        c.StartRecording(62);
        var s = c.Squads.First(q => q.Company?.Id == 5);
        Check(c.CannotSplit(c.Squads.First(q => q.Company?.Id == 6)) == "SPLITTING NEEDS TIER III", "a tier II company cannot split (TI1)");
        var h = c.Split(s)!;
        Check(h != null && s.Alive == 10 && h.Alive == 10 && c.Commanded.Contains(h), "a company splits into two halves of ten");
        var r = c.Result().Companies.Where(x => x.Id == 5).ToList();
        Check(r.Count == 1 && r[0].Start == 20 && r[0].Standing == 20, "and still reports as one company of twenty");
        for (int i = 0; i < 60 * 3; i++) c.Update(1 / 60f);
        Check(c.CannotMerge(h, s) == null && c.Merge(h, s) == 10 && s.Alive == 20 && h.Units.Count == 1 && !h.Units[0].Active, "the unhurt halves rejoin whole");
        for (int i = 0; i < 60 * 5; i++) c.Update(1 / 60f);
        var rec = c.FinishRecording()!;
        var again = Replay.Deserialize(rec.Serialize()).Play();
        Check(rec.Matches(again) && again.Squads.Count == c.Squads.Count, "a replay repeats the split and the rejoining");
    }

    /// Queued and standing orders (docs/archive/COMBAT_QOL.md Q3).
    static void QueuedAndStanding()
    {
        // A queue of two marches: the company walks the first leg, then the second.
        var b = Battle.Empty(71);
        var s = b.AddSquad(0, Troops.Get("manor_foot"), 16, new(0, 0), 8, Vector2.UnitY);
        s.Queue.Add(new OrderStep(Order.Hold, new(0, -20), Vector2.UnitY, 8));
        s.Queue.Add(new OrderStep(Order.Hold, new(20, -20), Vector2.UnitY, 8));
        bool firstLeg = false;
        for (int i = 0; i < 60 * 40; i++) { b.Update(1 / 60f); firstLeg |= s.Queue.Count == 1 && s.Anchor == new Vector2(0, -20); }
        Check(firstLeg && s.Queue.Count == 0 && Vector2.Distance(s.Center, new(20, -20)) < 5, $"a queued march walks both legs (now at {s.Center})");

        // Charge when they close: it holds until the enemy is near, then charges.
        var c = Battle.Empty(72);
        var w = c.AddSquad(0, Troops.Get("shire_billmen"), 16, new(0, 0), 8, Vector2.UnitY);
        var foe = c.AddSquad(1, Troops.Get("brevon_fyrd"), 16, new(0, 70), 8, -Vector2.UnitY);
        w.Rule = StandingRule.ChargeWhenClose;
        foe.Order = Order.Charge;
        foe.Target = w;
        float gapAtCharge = -1;
        for (int i = 0; i < 60 * 30 && gapAtCharge < 0; i++)
        {
            c.Update(1 / 60f);
            if (w.Order == Order.Charge) gapAtCharge = Vector2.Distance(foe.Center, w.Center) - foe.Radius - w.Radius;
        }
        Check(gapAtCharge > 0 && gapAtCharge <= Battle.CloseCharge + 1, $"charge when they close waits for the enemy, then charges ({gapAtCharge:0.0} m)");

        // Skirmish: bows walk back from foot coming at them.
        var d = Battle.Empty(73);
        var bows = d.AddSquad(0, Troops.Get("commons_bowmen"), 12, new(0, 0), 6, Vector2.UnitY);
        var rush = d.AddSquad(1, Troops.Get("brevon_fyrd"), 20, new(0, 45), 10, -Vector2.UnitY);
        bows.Rule = StandingRule.Skirmish;
        rush.Order = Order.Charge;
        rush.Target = bows;
        for (int i = 0; i < 60 * 8; i++) d.Update(1 / 60f);
        Check(bows.Center.Y < -8, $"skirmishing bows give ground ({bows.Center.Y:0.0})");

        // Fall back when worn: half the company down, it walks out of the fight.
        var e = Battle.Empty(74);
        var worn = e.AddSquad(0, Troops.Get("manor_foot"), 16, new(0, 0), 8, Vector2.UnitY);
        var killer = e.AddSquad(1, Troops.Get("brevon_fyrd"), 4, new(0, 60), 4, -Vector2.UnitY).Units[0];
        worn.Rule = StandingRule.FallBackWhenWorn;
        foreach (var u in worn.Units.Take(9).ToList()) e.KillForTest(u, killer);
        e.Update(1 / 60f);
        Check(worn.RuleFired && worn.BreakOffUntil > e.Time && worn.Anchor.Y < -20, $"a worn company falls back ({worn.Anchor})");

        // A recorded battle with a queue and a rule replays.
        var rng = new Random(7);
        var f = new Battle(75, Armies.Random(rng, 2, 0), Armies.Random(rng, 2, 1), new BattleOptions());
        f.StartRecording(75);
        var mine = f.Commanded.ToList();
        mine[0].Queue.Add(new OrderStep(Order.Hold, mine[0].Anchor + new Vector2(0, 10), Vector2.UnitY, mine[0].Columns));
        mine[0].Queue.Add(new OrderStep(Order.Charge, Vector2.Zero, Vector2.UnitY, mine[0].Columns, f.Squads.IndexOf(f.SquadsOf(1).First())));
        mine[^1].Rule = Battle.RulesFor(mine[^1])[1];
        for (int i = 0; i < 60 * 60 && f.Winner < 0; i++) f.Update(1 / 60f);
        var rec = f.FinishRecording()!;
        Check(rec.Matches(Replay.Deserialize(rec.Serialize()).Play()), "a battle with queued and standing orders replays");
    }

    /// Alerts (docs/archive/COMBAT_QOL.md Q5): each fires once while its state holds, and again only after it clears.
    static void AlertsRaise()
    {
        var b = Battle.Empty(81);
        var bows = b.AddSquad(0, Troops.Get("commons_bowmen"), 10, new(-20, 0), 5, Vector2.UnitY);
        var foot = b.AddSquad(0, Troops.Get("manor_foot"), 20, new(20, 0), 10, Vector2.UnitY);
        var killer = b.AddSquad(1, Troops.Get("brevon_fyrd"), 4, new(0, 80), 4, -Vector2.UnitY).Units[0];
        foreach (var u in bows.Units) u.Ammo = 0;
        foreach (var u in foot.Units.Take(14).ToList()) b.KillForTest(u, killer);
        for (int i = 0; i < 60 * 3; i++) b.Update(1 / 60f);
        int Count(string kind, Squad s) => b.Alerts.Count(a => a.Kind == kind && a.Squad == s);
        Check(Count("arrows", bows) == 1, $"an archer company out of arrows raises one alert ({Count("arrows", bows)})");
        Check(Count("worn", foot) == 1 && b.RecentAlerts().Any(a => a.Squad == foot), "a badly worn company raises one, and it is shown");
        Check(Count("flank", foot) == 0, "no flank alert without flank blows");
        foot.Pressure = 3;
        b.Update(1 / 60f);
        for (int i = 0; i < 40; i++) { foot.Pressure = 3; b.Update(1 / 60f); }
        Check(Count("flank", foot) == 1, "blows in the flank raise one");
        foreach (var u in bows.Units) u.Ammo = 5;
        for (int i = 0; i < 40; i++) b.Update(1 / 60f);
        foreach (var u in bows.Units) u.Ammo = 0;
        for (int i = 0; i < 40; i++) b.Update(1 / 60f);
        Check(Count("arrows", bows) == 2, "once the state clears it can fire again");
        // Morale state transition pills (Pillar 1 P1.2): inspired, wavering, breaking (routing), obliterated fire once per transition.
        foreach (var u in bows.Units) if (u.Active) u.Morale = 90;
        for (int i = 0; i < 40; i++) b.Update(1 / 60f);
        Check(Count("inspired", bows) == 1, $"high morale raises one inspired alert ({Count("inspired", bows)})");
        foreach (var u in bows.Units) if (u.Active) u.Morale = 28;
        for (int i = 0; i < 40; i++) b.Update(1 / 60f);
        Check(Count("wavering", bows) == 1, $"low morale raises one wavering alert ({Count("wavering", bows)})");
        foreach (var u in bows.Units) if (u.Active) u.Morale = 5;
        for (int i = 0; i < 40; i++) b.Update(1 / 60f);
        Check(Count("breaking", bows) == 1, $"routing raises one breaking alert ({Count("breaking", bows)})");
        foreach (var u in bows.Units.ToList()) if (u.Active) b.KillForTest(u, killer);
        for (int i = 0; i < 40; i++) b.Update(1 / 60f);
        Check(Count("obliterated", bows) == 1, $"wiping a company raises one obliterated alert ({Count("obliterated", bows)})");
    }

    /// Remembered deployments and control groups (docs/archive/COMBAT_QOL.md Q6).
    static void DeploymentMemory()
    {
        ArmySpec Mine(params int[] ids) => new("mine", 0, ids.Select(i => new Company(i == 3 ? "commons_bowmen" : "manor_foot", 12, i == 3 ? "archers" : "infantry", i)).ToList());
        var theirs = new ArmySpec("theirs", 0, new List<Company> { new("brevon_fyrd", 20, "infantry", 9) });
        var a = new Battle(91, Mine(1, 2, 3), theirs, new BattleOptions());
        // Draw them up out of the usual: the foot on the right wing (one company a shield wall), the bows on the left.
        Squad Of(Battle x, int id) => x.Squads.First(s => s.Company?.Id == id);
        Of(a, 1).SetLine(new(10, -30), new(16, -30), Vector2.UnitY);
        Of(a, 2).SetLine(new(18, -30), new(24, -30), Vector2.UnitY);
        Of(a, 2).Formation = Formation.ShieldWall;
        Of(a, 3).SetLine(new(-30, -20), new(-20, -20), Vector2.UnitY);
        var spots = a.DeploymentOf();
        Check(spots.Count == 3, "each campaign company's line is read");
        // The next battle: a new company has joined (id 4) and company 2 is gone.
        var b = new Battle(92, Mine(1, 3, 4), theirs, new BattleOptions());
        var fresh = Of(b, 4).Anchor;
        Check(b.ApplyDeployment(spots) == 2, "the companies still with you are placed");
        Check(Vector2.Distance(Of(b, 1).Anchor, Of(a, 1).Anchor) < 1 && Vector2.Distance(Of(b, 3).Anchor, Of(a, 3).Anchor) < 1, "each where it stood last time");
        Check(Of(b, 1).Units.All(u => Vector2.Distance(u.Pos, Of(b, 1).Slot(u.Place, Of(b, 1).Alive)) < 0.01f)
            && Of(b, 3).Units.All(u => Vector2.Distance(u.Pos, Of(b, 3).Slot(u.Place, Of(b, 3).Alive)) < 0.01f), "applied deployment snaps the men onto their slots");
        Check(Of(b, 4).Anchor == fresh, "a new company keeps its usual place");
        b.PlaceCaptain(new(25, -40));
        Check(b.Player.Pos == new Vector2(25, -40), "the captain starts where you put them");
        b.PlaceCaptain(new(0, 60));
        Check(b.Player.Pos.Y <= Battle.DeployFront, "but behind the deployment line");
        // An enemy-side spot is kept out of the enemy's part of the field.
        var c = new Battle(93, Mine(1), theirs, new BattleOptions());
        c.ApplyDeployment(new[] { new DeploySpot { Company = 1, X = 0, Y = 50, FX = 0, FY = 1, Columns = 6 } });
        Check(Of(c, 1).Anchor.Y <= Battle.DeployFront, "a remembered line never stands in the enemy's third");
        // The deployment line (Pillar 2 P2.1): one rule for the clamps, the screen and the line drawn on the ground.
        var (x0, x1, y0, y1) = c.DeployBounds();
        Check(y1 == Battle.DeployFront && x0 < 0 && x1 > 0 && y0 < y1, "the deployment bounds face your way");
        var held = c.ClampDeployPos(new Vector2(x1 + 40, 60));
        Check(held == new Vector2(x1, Battle.DeployFront) && c.InDeployZone(held), "a spot past the line or the edge is held on it");
        Check(c.ClampDeployPos(new Vector2(5, -30)) == new Vector2(5, -30) && !c.InDeployZone(new Vector2(0, 0)), "a spot behind the line stays; the middle is out");
        // The save keeps both.
        var st = new CampaignState { LastDeploy = spots, DeployAsLast = false };
        st.ControlGroups[2] = new List<int> { 1, 3 };
        var back = CampaignState.Deserialize(st.Serialize());
        Check(back.LastDeploy.Count == 3 && back.LastDeploy[2].X == spots[2].X && !back.DeployAsLast && back.ControlGroups[2].SequenceEqual(new[] { 1, 3 }), "the save keeps the deployment and the groups");
    }

    /// Braced spears hurt a lancer charging into them (also the example in docs/DEVELOPING.md 9).
    static void SpearsStopHorse()
    {
        var b = Battle.Empty(7);
        b.AddSquad(1, Troops.Get("shire_billmen"), 12, new(0, 0), 6, -Vector2.UnitY);
        var l = Lancer(b);                       // team 0, galloping at the spears
        Run(b, 6);
        Check(l.Dead || l.Hp < l.Type.MaxHp, "braced spears hurt a charging lancer");
    }

    /// Battle scale (docs/archive/COMBAT_OVERHAUL.md 2.7): a 1,200-man battle deploys without companies on top of each other,
    /// stays on a wider field, runs well under a frame per tick, and replays exactly.
    static void ScaleBattle()
    {
        var rng = new Random(12);
        var b = new Battle(12, Armies.Divide(Armies.Large(rng, 2, 0, 600)), Armies.Divide(Armies.Large(rng, 3, 1, 600)), new BattleOptions { Cap = 1500 });
        Check(b.DivisionsOf(0).Count() >= 2 && b.DivisionsOf(1).Count() >= 2 && b.Divisions.All(d => d.Leader?.Sergeant == true), $"big AI armies split into wings under leaders ({b.Divisions.Count})");
        int men = b.Units.Count(u => u.Active);
        Check(men >= 1200, $"a big battle puts everyone on the field ({men})");
        Check(b.MapRadius > 120, "a big battle is fought on a wider field");
        var sq = b.Squads.Where(q => q.Company != null).ToList();
        int overlaps = 0;
        for (int i = 0; i < sq.Count; i++)
            for (int j = i + 1; j < sq.Count; j++)
                if (sq[i].Units.Any(u => sq[j].Units.Any(o => Vector2.DistanceSquared(u.Pos, o.Pos) < 0.5f))) overlaps++;
        Check(overlaps == 0, $"no two companies deploy on top of each other ({overlaps})");
        b.StartRecording(12);
        var mine = b.Commanded.ToList();
        var clock = System.Diagnostics.Stopwatch.StartNew();
        int ticks = 0;
        for (; b.Winner < 0 && ticks < 60 * 40; ticks++)
        {
            if (ticks == 30) foreach (var s in mine) s.Order = Order.Charge;
            b.Update(1 / 60f);
        }
        double ms = clock.Elapsed.TotalMilliseconds / ticks;
        Console.WriteLine($"scale: {men} men, field {b.MapRadius:0} m, {ms:0.00} ms per tick, {b.Units.Count(u => u.Dead)} dead after {b.Time:0}s");
        Check(ms < 12, $"a 1,200-man battle runs under 12 ms per tick ({ms:0.0})");
        Check(b.Units.All(u => float.IsFinite(u.Pos.X) && float.IsFinite(u.Pos.Y)), "nobody's position goes bad in a big battle");
        Check(b.Units.Count(u => u.Dead) > 50, "the big armies meet and fight");
        var rec = b.FinishRecording()!;
        var again = Replay.Deserialize(rec.Serialize()).Play();
        Check(rec.Winner == again.Winner && again.Units.Count(u => u.Dead) == rec.Dead, "a big battle replays exactly");
    }

    /// Officers at posts (docs/archive/OFFICERS.md OF1): orders land at once and a newer one replaces the last; Hold stands and never
    /// chases; Advance walks the line forward and halts at contact; Guard stands beside the line's end; Swing goes round the
    /// flank; Loose gives way to foot; Plug sends a company where the line breaks; an officer never changes his own stance;
    /// a fallen sergeant is replaced; direct orders land at once; old goal names map to posts; and a battle replays exactly.
    static void DivisionGoals()
    {
        Check(Goal.FromName("FlankLeft") == new Goal(Post.LeftWing, Stance.Swing) && Goal.FromName("Attack") == new Goal(Post.Front, Stance.Charge)
            && Goal.FromName("Skirmish:Harass") == new Goal(Post.Skirmish, Stance.Harass) && Goal.FromName("Reserve:Charge") == new Goal(Post.Reserve, Stance.Wait),
            "old goal names map to the nearest post, and a stance that does not fit the post falls back to its first");

        // Orders land at once (docs/archive/OFFICERS.md OF0); a newer one replaces the last.
        var b = Battle.Empty(21);
        var a = b.AddSquad(0, Troops.Get("manor_foot"), 16, new(0, -20), 8, Vector2.UnitY);
        var d = b.AddDivision(0, "Sgt Test", new[] { a }, Temper.Steady, 3);
        Run(b, 0.5f);
        b.IssueGoal(d, new Goal(Post.Front, Stance.Advance));
        b.Update(1 / 60f);
        Check(d.Stance == Stance.Advance && d.Pending == null, "the stance is his on the next tick");
        b.IssueGoal(d, new Goal(Post.Reserve, Stance.Wait));
        b.Update(1 / 60f);
        Check(d.Post == Post.Reserve && d.Stance == Stance.Wait, "newer orders replace the last");

        // Direct order: lands at once, then the company follows it and not its officer.
        b.Direct(a, s => { s.Order = Order.Charge; });
        b.Update(1 / 60f);
        Check(a.Override && a.Order == Order.Charge, "the direct order lands and the officer leaves it alone");
        b.IssueGoal(d, new Goal(Post.Front, Stance.Hold));
        Run(b, 6);
        Check(!a.Override, "new orders hand the company back to its officer");

        // Hold against an enemy that comes close and then draws off: the line stands, fights what reaches it, and does not chase.
        b = Battle.Empty(22);
        var mine = b.AddSquad(0, Troops.Get("men_at_arms"), 20, new(0, 0), 10, Vector2.UnitY);
        var bait = b.AddSquad(1, Troops.Get("brevon_fyrd"), 12, new(0, 14), 6, -Vector2.UnitY);
        d = b.AddDivision(0, "Sgt Hold", new[] { mine }, Temper.Bold, 5, new Goal(Post.Front, Stance.Hold));
        bait.Order = Order.Charge;
        float farthest = 0;
        for (int i = 0; i < 60 * 40; i++)
        {
            if (i == 60 * 4) { bait.Order = Order.Hold; bait.Anchor = new(0, 70); } // draw off
            b.Update(1 / 60f);
            farthest = MathF.Max(farthest, mine.Centroid().Length());
        }
        Console.WriteLine($"divisions: hold leash {farthest:0} m");
        Check(mine.Centroid().Length() < 8 && mine.Order == Order.Hold, "a Hold line comes back to its ground");
        Check(farthest < 20, "even a bold officer on Hold does not chase");
        Check(d.Stance == Stance.Hold, "an officer never changes his own stance");

        // Advance: the line walks forward and halts at contact.
        b = Battle.Empty(26);
        var adv = b.AddSquad(0, Troops.Get("manor_foot"), 20, new(0, -20), 10, Vector2.UnitY);
        var wall = b.AddSquad(1, Troops.Get("manor_foot"), 20, new(0, 40), 10, -Vector2.UnitY);
        wall.Order = Order.Hold; wall.Anchor = new(0, 40);
        d = b.AddDivision(0, "Sgt Advance", new[] { adv }, Temper.Steady, 5, new Goal(Post.Front, Stance.Advance));
        Run(b, 12);
        float y12 = adv.Centroid().Y;
        Run(b, 20);
        float gap = Vector2.Distance(adv.Center, wall.Center) - wall.Radius - adv.Radius;
        Console.WriteLine($"divisions: advance at {y12:0} after 12 s, gap {gap:0} m after 32 s");
        Check(y12 > -10, "Advance walks the line forward in order");
        Check(gap < 10 && d.Spot is Vector2 sp && sp.Y < 40, "and halts it at contact");

        // Guard: a wing stands beside the end of the line on its side.
        b = Battle.Empty(27);
        var mid = b.AddSquad(0, Troops.Get("manor_foot"), 30, new(0, 0), 15, Vector2.UnitY);
        b.AddSquad(1, Troops.Get("manor_foot"), 30, new(0, 90), 15, -Vector2.UnitY).Order = Order.Hold;
        var rw = b.AddSquad(0, Troops.Get("brevon_lancers"), 12, new(0, -20), 6, Vector2.UnitY);
        d = b.AddDivision(0, "Sgt Right", new[] { rw }, Temper.Steady, 5, new Goal(Post.RightWing, Stance.Guard));
        Run(b, 15);
        var line = b.FrontLine(0);
        Console.WriteLine($"divisions: right wing at {rw.Centroid().X:0},{rw.Centroid().Y:0}, line's right end {line.RightEndPos.X:0}");
        Check(rw.Centroid().X > line.RightEndPos.X + 2 && MathF.Abs(rw.Centroid().Y - mid.Centroid().Y) < 8, "a guarding wing stands beside the line's end");

        // Swing: around the side of a holding line, then into it.
        b = Battle.Empty(23);
        var held = b.AddSquad(1, Troops.Get("manor_foot"), 30, new(0, 30), 15, -Vector2.UnitY);
        var wing = b.AddSquad(0, Troops.Get("men_at_arms"), 16, new(0, -10), 8, Vector2.UnitY);
        d = b.AddDivision(0, "Sgt Wing", new[] { wing }, Temper.Bold, 6, new Goal(Post.RightWing, Stance.Swing));
        float wide = 0, pressure = 0;
        for (int i = 0; i < 60 * 70 && (i < 2 || held.Alive > 0); i++)
        {
            b.Update(1 / 60f);
            wide = MathF.Max(wide, MathF.Abs(wing.Centroid().X));
            pressure = MathF.Max(pressure, held.Pressure);
        }
        Console.WriteLine($"divisions: swing went {wide:0} m wide, line pressure {pressure:0.0}");
        Check(wide > 20, "a swinging wing goes wide of the enemy line");
        Check(pressure > 0.5f, "and lands on its side or rear");

        // Loose: bows stand ahead of the line and give way behind it when foot comes.
        b = Battle.Empty(28);
        b.AddSquad(0, Troops.Get("manor_foot"), 20, new(0, 0), 10, Vector2.UnitY);
        var bows = b.AddSquad(0, Troops.Get("commons_bowmen"), 12, new(0, 10), 6, Vector2.UnitY);
        var foot = b.AddSquad(1, Troops.Get("brevon_fyrd"), 20, new(0, 110), 10, -Vector2.UnitY);
        foot.Order = Order.Hold; foot.Anchor = new(0, 110);
        d = b.AddDivision(0, "Sgt Bows", new[] { bows }, Temper.Steady, 5, new Goal(Post.Skirmish, Stance.Loose));
        Run(b, 8);
        bool ahead = bows.Anchor.Y > 12 && d.Phase == 0;
        foot.Anchor = new(0, -10);
        bool gaveWay = false;
        for (int i = 0; i < 60 * 40 && !gaveWay; i++) { b.Update(1 / 60f); gaveWay = d.Phase == 1 && bows.Anchor.Y < 0; }
        Check(ahead, "skirmishers on Loose stand ahead of the line");
        Check(gaveWay && d.Stance == Stance.Loose, "and give way behind it when foot comes, without changing stance");

        // Plug: a breaking company of the line gets a reserve company sent in.
        b = Battle.Empty(29);
        var weak = b.AddSquad(0, Troops.Get("brevon_fyrd"), 20, new(0, 0), 10, Vector2.UnitY);
        var press = b.AddSquad(1, Troops.Get("men_at_arms"), 20, new(0, 6), 10, -Vector2.UnitY);
        press.Order = Order.Charge; press.Target = weak;
        var fresh = b.AddSquad(0, Troops.Get("men_at_arms"), 16, new(0, -30), 8, Vector2.UnitY);
        d = b.AddDivision(0, "Sgt Reserve", new[] { fresh }, Temper.Steady, 5, new Goal(Post.Reserve, Stance.Plug));
        Run(b, 2);
        Check(d.Plugs.Count == 0 && fresh.Order == Order.Hold, "the reserve waits while the line holds");
        foreach (var u in weak.Units.Take(12)) u.Dead = true;
        Run(b, 2);
        Check(d.Plugs.Count == 1 && fresh.Order == Order.Charge && fresh.Target == press && d.Stance == Stance.Plug, "a breaking company gets a reserve company sent in");

        // A fallen sergeant: the men fight on, then someone takes over.
        b = Battle.Empty(24);
        var c1 = b.AddSquad(0, Troops.Get("manor_foot"), 12, new(-10, 0), 6, Vector2.UnitY);
        var c2 = b.AddSquad(0, Troops.Get("commons_bowmen"), 10, new(10, 0), 5, Vector2.UnitY);
        d = b.AddDivision(0, "Sgt Doomed", new[] { c1, c2 }, Temper.Steady, 3);
        var first = d.Leader!;
        Run(b, 1);
        first.Dead = true;
        Run(b, 1);
        Check(d.Leaderless, "a division without its sergeant is leaderless for a while");
        Run(b, 11);
        Check(!d.Leaderless && d.Leader != first && d.Leader!.Active, "the best man left takes command after a while");

        // Replay with divisions built from the army and orders sent during the fight.
        var rng = new Random(25);
        ArmySpec Div(ArmySpec x) => x with
        {
            Companies = x.Companies.Select((c, i) => c with { Id = 100 + i, Division = i < 2 ? 0 : i == 2 ? 1 : -1 }).ToList(),
            Divisions = new[] { new DivisionSpec(0, "Sgt Left", "Bold", 4, "LeftWing:Guard"), new DivisionSpec(1, "Sgt Bows", "Cautious", 2, "Skirmish:Loose") },
        };
        b = new Battle(25, Div(Armies.Random(rng, 2, 0)), Armies.Random(rng, 2, 1), new BattleOptions());
        Check(b.DivisionsOf(0).Count() == 2 && b.DivisionsOf(0).All(x => x.Squads.Count > 0 && x.Leader != null), "divisions are built from the army's specs");
        Check(b.Divisions[0].Goal == new Goal(Post.LeftWing, Stance.Guard), "with the post and stance the spec names");
        b.StartRecording(25);
        for (int step = 0; b.Winner < 0 && step < 60 * 200; step++)
        {
            if (step == 90) b.IssueGoal(b.Divisions[0], new Goal(Post.LeftWing, Stance.Swing));
            if (step == 200) b.IssueGoal(b.Divisions[1], new Goal(Post.Skirmish, Stance.Harass));
            if (step == 300) b.Direct(b.Divisions[1].Squads[0], s => s.Formation = Formation.Loose);
            if (step == 400) b.IssueGoal(b.Divisions[0], new Goal(Post.LeftWing, Stance.Charge));
            b.Update(1 / 60f);
        }
        var rec = b.FinishRecording()!;
        var back = Replay.Deserialize(rec.Serialize());
        var replayed = back.Play();
        Check(back.Matches(replayed), "a battle with divisions and orders replays exactly");
    }
    /// The battle's detail distances follow the frame rate inside their clamps: smooth frames keep the full look, slow ones
    /// pull it in to the floor and no further, and it climbs back slowly, not straight into the same stutter.
    static void LodFollowsFrameRate()
    {
        var g = new LodGovernor();
        for (int i = 0; i < 600; i++) g.Frame(1 / 60f);
        Check(g.Level == 1f, "at 60 fps the detail stays at the ceiling");
        var full = g.Distances();
        Check(full.Near == LodGovernor.NearMax && full.Mid == LodGovernor.MidMax && full.FullCap == LodGovernor.FullCapMax, "the ceiling is the max clamp");

        for (int i = 0; i < 30 * 5; i++) g.Frame(1 / 30f);
        Check(g.Level == 0f, $"five seconds at 30 fps drop it to the floor (level {g.Level:0.00})");
        var low = g.Distances();
        Check(low.Near == LodGovernor.NearMin && low.Mid == LodGovernor.MidMin && low.FullCap == LodGovernor.FullCapMin, "the floor is the min clamp");
        for (int i = 0; i < 60 * 20; i++) g.Frame(1 / 15f);
        Check(g.Distances().Near >= LodGovernor.NearMin, "it never goes past the floor");

        var h = new LodGovernor();
        for (int i = 0; i < 20; i++) h.Frame(1 / 40f);
        float dropped = h.Level;
        Check(dropped < 1f && dropped > 0.5f, $"a short stutter costs a little, not everything (level {dropped:0.00})");
        for (int i = 0; i < 60; i++) h.Frame(1 / 60f);
        Check(h.Level <= dropped, "it waits for smooth frames before it climbs");
        dropped = h.Level;
        for (int i = 0; i < 60 * 30; i++) h.Frame(1 / 60f);
        Check(h.Level > dropped && h.Level <= h.Ceiling, $"then climbs back slowly under its ceiling (level {h.Level:0.00})");
        h.Frame(2f);
        Check(h.Level > dropped, "a long pause (a load, a window drag) is not read as a slow frame");

        var p = new LodGovernor();
        p.Pin(0.25f);
        Check(MathF.Abs(p.Distances().Near - (LodGovernor.NearMin + (LodGovernor.NearMax - LodGovernor.NearMin) * 0.25f)) < 1e-3f, "a pinned level sets the distances");

        var capped = new LodGovernor();
        for (int i = 0; i < 30 * 10; i++) capped.Frame(1 / 30f, 30);
        Check(capped.Level == 1f, $"a 30 fps limit that is met keeps full detail (level {capped.Level:0.00})");
        for (int i = 0; i < 15 * 10; i++) capped.Frame(1 / 15f, 30);
        Check(capped.Level == 0f, "a machine that misses the limit still drops");

        // After dropping to the floor, returning to smooth frames (even 56 fps) recovers all the way back to full distance promptly.
        var rec = new LodGovernor();
        for (int i = 0; i < 30 * 5; i++) rec.Frame(1 / 30f);
        Check(rec.Level == 0f, "drops to floor under load");
        for (int i = 0; i < 56 * 10; i++) rec.Frame(1 / 56f);
        Check(rec.Level >= 0.99f && rec.Distances().Near >= LodGovernor.NearMax - 0.5f, $"recovers to full render distance when smooth frames return (level {rec.Level:0.00})");
    }

    /// Charging infantry and cavalry route around a solid building directly between them and the enemy instead of stalling against its wall.
    static void ChargeAroundBuilding()
    {
        // Foot charge around a house directly in the way (close enough that PathNear would once have sent them straight into it).
        var b = Battle.Empty(91);
        b.Terrain.AddProp(new Foliage(FoliageKind.House, new Vector2(0, 0), 1f, 3.6f, 1));
        Check(b.Terrain.CrossesHouse(new(0, -8), new(0, 8)), "CrossesHouse detects a building on the straight line");
        var detour = b.Terrain.AvoidObstacle(new(0, -6.5f), Vector2.UnitY, 0.5f, 5f);
        Check(detour != Vector2.Zero && MathF.Abs(detour.X) > 0.35f, $"AvoidObstacle steers laterally around the building ({detour})");

        var foot = b.AddSquad(0, UnitType.Shieldman, 12, new(0, -10), 6, Vector2.UnitY);
        var foe = b.AddSquad(1, UnitType.Shieldman, 12, new(0, 10), 6, -Vector2.UnitY);
        foot.Order = Order.Charge; foot.Target = foe;
        foe.Order = Order.Hold; foe.Anchor = new(0, 10); foe.Front = -Vector2.UnitY;
        bool reached = false;
        for (int i = 0; i < 60 * 25; i++)
        {
            b.Update(1 / 60f);
            if (foot.Units.Any(u => u.Active && u.Pos.Y > 3)) { reached = true; break; }
        }
        Check(reached, $"charging foot route around a house to reach the enemy behind it (center {foot.Center})");

        // Cavalry charge around a house directly between them and the enemy.
        var c = Battle.Empty(92);
        c.Terrain.AddProp(new Foliage(FoliageKind.House, new Vector2(0, 0), 1f, 3.6f, 2));
        var cav = c.AddSquad(0, UnitType.Lancer, 8, new(0, -18), 4, Vector2.UnitY);
        var target = c.AddSquad(1, UnitType.Shieldman, 12, new(0, 14), 6, -Vector2.UnitY);
        cav.Order = Order.Charge; cav.Target = target;
        target.Order = Order.Hold; target.Anchor = new(0, 14); target.Front = -Vector2.UnitY;
        bool cavReached = false;
        for (int i = 0; i < 60 * 20; i++)
        {
            c.Update(1 / 60f);
            if (cav.Units.Any(u => u.Active && u.Pos.Y > 4)) { cavReached = true; break; }
        }
        Check(cavReached, $"charging cavalry curve around a house to reach the enemy behind it (center {cav.Center})");
    }

    /// Every Battle Lab / Quick Battle preset builds a valid battle and ticks cleanly (field, village, river, sieges, sergeants, arcana, monsters, duel).
    static void BattleLabPresets()
    {
        foreach (var name in QuickBattleConfig.PresetNames)
        {
            var cfg = QuickBattleConfig.FromPreset(name, 777);
            var (seed, pArmy, eArmy, opts) = cfg.Build();
            var b = new Battle(seed, pArmy, eArmy, opts);
            for (int i = 0; i < 30; i++) b.Update(1 / 60f);
            Check(b.Units.Count > 0, $"preset {name} spawned units");
            if (name == "WINGS") Check(b.Divisions.Count >= 2, $"WINGS preset created divisions ({b.Divisions.Count})");
            if (name.Contains("SIEGE") || name == "GREAT CASTLE") Check(b.Wall != null, $"{name} preset built a fortress");
        }
    }

    /// Selectable Duel Arena matchups (1v1, 1v2, 1v3, 2v2, 3v3, mounted) spawn exact fighter counts in duel range and charge.
    static void SelectableDuels()
    {
        foreach (var (allies, enemies, mounted) in new[] { (1, 1, false), (1, 2, false), (1, 3, false), (2, 2, false), (3, 3, false), (1, 2, true) })
        {
            var cfg = QuickBattleConfig.FromDuel(allies, enemies, mounted, 777);
            var (seed, pArmy, eArmy, opts) = cfg.Build();
            var b = new Battle(seed, pArmy, eArmy, opts);
            Check(b.Options.Duel && b.Options.DuelMounted == mounted, $"duel {allies}v{enemies} options");
            int team0 = b.Units.Count(u => u.Team == 0 && u.Active);
            int team1 = b.Units.Count(u => u.Team == 1 && u.Active);
            Check(team0 == allies && team1 == enemies, $"duel {allies}v{enemies} spawned {team0}v{team1}");
            Check(b.Units.All(u => MathF.Abs(u.Pos.Y) <= 12f), $"duel {allies}v{enemies} placed in duel range");
            Check(b.Units.All(u => mounted ? u.Horse != null : u.Horse == null), $"duel {allies}v{enemies} mount state");
            for (int i = 0; i < 60; i++) b.Update(1 / 60f);
            Check(b.Units.All(u => !u.Routing), $"duel {allies}v{enemies} fighters do not rout");
        }
        var parsed = QuickBattleConfig.ParseDuelEnv("2v3:mounted");
        Check(parsed != null && parsed.DuelAllies == 2 && parsed.DuelEnemies == 3 && parsed.DuelMounted, "ParseDuelEnv parses 2v3:mounted");
        Check(QuickBattleConfig.ParseDuelEnv("setup") == null, "ParseDuelEnv returns null for setup");
    }

    /// Dev Arena / AI-vs-AI spectate: pure AI with no stray captains, custom start distance, NoRout, uncapped counts, and IRONFIELD_ARENA parsing.
    static void DevArenaSpectate()
    {
        // 1. AI ARENA preset: symmetric AI-vs-AI with both leaders absent, NoRout, and close StartDistance.
        var arena = QuickBattleConfig.FromPreset("AI ARENA", 777);
        var (seed, pArmy, eArmy, opts) = arena.Build();
        var b = new Battle(seed, pArmy, eArmy, opts);
        Check(b.Options.AutoPlayer && b.Options.PlayerWounded && b.Options.Leaderless, "AI ARENA sets pure AI options");
        Check(b.Options.NoRout, "AI ARENA enables NoRout");
        Check(!b.Player.Active && !b.EnemyCaptain.Active, "AI ARENA has no active captains skewing the fight");
        float sep = Vector2.Distance(b.Centroid(0), b.Centroid(1));
        Check(sep < 50f, $"AI ARENA StartDistance=30 places armies close ({sep:0.0}m)");

        // 2. NoRout keeps fighters from routing even during prolonged melee.
        for (int i = 0; i < 600; i++) b.Update(1 / 60f);
        Check(b.Units.All(u => !u.Routing), "NoRout prevents any unit from routing");

        // 3. Small exact counts (1v1, 5v5) and large uncapped counts (12 custom companies all deploy).
        foreach (int n in new[] { 1, 5 })
        {
            var small = QuickBattleConfig.FromPreset("AI ARENA", 123);
            small.Player.Men = n; small.Enemy.Men = n;
            var (s0, pa, ea, o0) = small.Build();
            var bs = new Battle(s0, pa, ea, o0);
            int a0 = bs.Units.Count(u => u.Team == 0 && u.Active);
            int a1 = bs.Units.Count(u => u.Team == 1 && u.Active);
            Check(a0 == n && a1 == n, $"AI ARENA {n}v{n} spawned exact {a0}v{a1}");
        }
        var many = QuickBattleConfig.FromPreset("AI ARENA", 456);
        many.Player.Custom = true; many.Enemy.Custom = true;
        many.Player.Companies = Enumerable.Repeat(("brevon_fyrd", 10), 12).ToList();
        many.Enemy.Companies = Enumerable.Repeat(("brevon_fyrd", 10), 12).ToList();
        var (sm, pam, eam, om) = many.Build();
        var bm = new Battle(sm, pam, eam, om);
        int onField0 = bm.Units.Count(u => u.Team == 0 && u.Active);
        Check(onField0 == 120, $"all 12 companies deploy ({onField0} men)");

        // 4. IRONFIELD_ARENA env parser.
        var p1 = QuickBattleConfig.ParseArenaEnv("100v100");
        Check(p1 != null && p1.AutoPlayer && p1.Player.Men == 100 && p1.Enemy.Men == 100, "ParseArenaEnv parses 100v100");
        var p2 = QuickBattleConfig.ParseArenaEnv("10xbrevon_fyrd+5xbrevon_lancers:15xgoblin:dist=15:norout:seed=42");
        Check(p2 != null && p2.Player.Custom && p2.Player.Companies.Count == 2 && p2.Enemy.Companies.Count == 1
            && p2.Enemy.Companies[0] == ("goblin", 15) && p2.StartDistance == 15f && p2.NoRout && p2.Seed == 42,
            "ParseArenaEnv parses custom roster and flags");
        Check(QuickBattleConfig.ParseArenaEnv("setup") == null, "ParseArenaEnv returns null for setup");
    }

    /// Dynamic 1v1 / 5v5 AI-on-AI combat: verifies FullFidelity DuelThink produces blocks, weapon bounces, hitstop, clashes/feints, and decisive kills.
    static void DynamicDuelAI()
    {
        var cfg = QuickBattleConfig.FromPreset("AI ARENA", 777);
        cfg.Player.Men = 6; cfg.Enemy.Men = 6;
        cfg.Player.Tier = 5; cfg.Enemy.Tier = 5;
        cfg.StartDistance = 12f;
        cfg.NoRout = true;
        var (seed, pArmy, eArmy, opts) = cfg.Build();
        var b = new Battle(seed, pArmy, eArmy, opts);
        Check(b.Options.FullFidelity, "AI ARENA 6v6 enables FullFidelity");
        bool sawBlock = false, sawBounce = false, sawHitStop = false, sawClashOrFeint = false;
        for (int i = 0; i < 1800 && b.Winner < 0; i++)
        {
            b.Update(1 / 60f);
            foreach (var u in b.Units)
            {
                if (!u.Active) continue;
                if (u.Action == UnitAction.Block) sawBlock = true;
                if (u.Bounced) sawBounce = true;
                if (u.HitStop > 0) sawHitStop = true;
                if (u.Morphed || u.ClashedAt > 0) sawClashOrFeint = true;
            }
        }
        int dead = b.Units.Count(u => u.Dead);
        Check(sawBlock, "AI-vs-AI fighters actively raise directional blocks");
        Check(sawBounce, "Blocked AI attacks trigger weapon bounce recoil");
        Check(sawHitStop, "Blocks/clashes trigger per-unit micro hitstop");
        Check(sawClashOrFeint, "Veterans execute blade clashes or mid-windup feints");
        Check(dead >= 2, $"AI-vs-AI 6v6 resolves dynamically ({dead} dead, winner {b.Winner})");
    }

    /// CS2: Shared LinePlan keeps marching companies from overlapping on Open, Ridge, and WoodedFlank layouts.
    static void LinePlanNoOverlap()
    {
        foreach (var layout in new[] { FieldLayout.Open, FieldLayout.Ridge, FieldLayout.WoodedFlank })
        {
            var cfg = QuickBattleConfig.FromPreset("OPEN FIELD", 21);
            cfg.AutoPlayer = true; cfg.SkipDeploy = true;
            cfg.Layout = layout;
            cfg.Player.Men = 200; cfg.Enemy.Men = 200;
            var (seed, pArmy, eArmy, opts) = cfg.Build();
            var b = new Battle(seed, pArmy, eArmy, opts);
            for (int t = 0; t < 10; t++)
            {
                for (int i = 0; i < 60; i++) b.Update(1 / 60f);
                for (int team = 0; team < 2; team++)
                {
                    var hold = b.Squads.Where(s => s.Team == team && s.Alive > 0 && s.Order == Order.Hold && s.Company != null && !s.Cavalry && s.Units[0].Type.Ammo == 0).ToList();
                    for (int a = 0; a < hold.Count; a++)
                        for (int c = a + 1; c < hold.Count; c++)
                        {
                            float d = Vector2.Distance(hold[a].Anchor, hold[c].Anchor);
                            Check(d >= 3.5f, $"CS2 {layout} team {team} t={t}s: companies {hold[a].Name} and {hold[c].Name} overlap ({d:0.1}m)");
                        }
                }
            }
        }
    }

    /// CS5: Cohesive cavalry charges keep >= 80% of active riders within 40 m of their company's middle.
    static void HorseChargeCohesion()
    {
        var cfg = QuickBattleConfig.FromPreset("CAVALRY", 77);
        cfg.AutoPlayer = true; cfg.SkipDeploy = true;
        cfg.Player.Men = 120; cfg.Enemy.Men = 120;
        var (seed, pArmy, eArmy, opts) = cfg.Build();
        var b = new Battle(seed, pArmy, eArmy, opts);
        int inside = 0, total = 0;
        for (int i = 0; i < 3600 && b.Winner < 0; i++)
        {
            b.Update(1 / 60f);
            if (i % 15 != 0) continue;
            foreach (var s in b.Squads)
            {
                if (!s.Cavalry || s.Alive < 4) continue;
                foreach (var u in s.Units)
                {
                    if (!u.Active || u.Routing) continue;
                    total++;
                    if (Vector2.DistanceSquared(u.Pos, s.Center) <= 40f * 40f) inside++;
                }
            }
        }
        float pct = total == 0 ? 1f : inside / (float)total;
        Check(total > 0 && pct >= 0.80f, $"CS5 cavalry cohesion: {pct * 100:0.1}% within 40m (target >= 80%)");
    }

    /// CS6: Low-drill broken levies collapse as a body when flanked and shake neighbours, while drilled formed veterans hold.
    static void DrillCohesionBreaks()
    {
        var b = Battle.Empty(99);
        var levies = b.AddSquad(0, Troops.Get("brevon_fyrd"), 20, new Vector2(0, 0), 10, Vector2.UnitY);
        var neighbour = b.AddSquad(0, Troops.Get("brevon_fyrd"), 20, new Vector2(12, 0), 10, Vector2.UnitY);
        var vets = b.AddSquad(1, Troops.Get("greatswords"), 20, new Vector2(0, 40), 10, -Vector2.UnitY);
        // Simulate levies: half dead, low drill, shattered cohesion, flanked, low morale.
        levies.Drill = 0.20f; levies.Broken = true; levies.Formed = 0.25f; levies.Pressure = 2.5f;
        for (int i = 0; i < 10; i++) levies.Units[i].Dead = true;
        foreach (var u in levies.Units) if (u.Active) u.Morale = 28f;
        float nbBefore = neighbour.Units.Average(u => u.Morale);

        // Simulate veterans: same 40% losses & flank pressure, but high drill + formed ranks.
        vets.Drill = 0.88f; vets.Broken = false; vets.Formed = 0.90f; vets.Pressure = 2.0f;
        for (int i = 0; i < 8; i++) vets.Units[i].Dead = true;
        foreach (var u in vets.Units) if (u.Active) u.Morale = 30f;

        for (int i = 0; i < 65; i++)
        {
            levies.Pressure = 2.5f; levies.Broken = true; levies.Formed = 0.25f;
            vets.Pressure = 2.0f; vets.Broken = false; vets.Formed = 0.90f;
            b.Update(1 / 60f);
        }
        Check(levies.CompanyBroke, "Low-drill broken levies break as a body when flanked");
        Check(levies.Units.Where(u => u.Active).All(u => u.Routing), "All remaining levies rout together on company break");
        Check(neighbour.Units.Average(u => u.Morale) < nbBefore - 3f, "Adjacent friendly company is shaken by neighbour breaking");
        Check(!vets.CompanyBroke, "High-drill formed veterans hold against the same flank pressure");
    }

    /// CR2: Active sweep hit timing, sequential cleave, chamber/blade clash, feint cancel, dodge impulse, and opposite-side combo cancel.
    static void CombatReworkCR2()
    {
        // 1. Active sweep hit timing + sequential cleave with a greatsword.
        var gs = Troops.Get("greatswords").Clone();
        gs.Leader = true;
        var b = Battle.Empty(11);
        b.Player.Type = gs; b.Player.Horse = null; b.Player.Pos = Vector2.Zero; b.Player.Facing = 0;
        var f1 = b.AddSquad(1, Troops.Get("brevon_fyrd"), 1, new Vector2(1.6f, -0.7f), 1, -Vector2.UnitX).Units[0];
        var f2 = b.AddSquad(1, Troops.Get("brevon_fyrd"), 1, new Vector2(1.6f, 0.7f), 1, -Vector2.UnitX).Units[0];
        f1.Type = f1.Type.Clone(); f1.Type.BlockChance = 0;
        f2.Type = f2.Type.Clone(); f2.Type.BlockChance = 0;
        // Charge then release a Left horizontal sweep.
        b.Input = new PlayerInput { Facing = 0, Dir = AttackDir.Left, Attack = true };
        for (int i = 0; i < 6; i++) b.Update(1 / 60f);
        b.Input = new PlayerInput { Facing = 0, Dir = AttackDir.Left, Attack = false };
        b.Update(1 / 60f);
        Check(b.Player.Action == UnitAction.Windup, "release enters Windup");
        Check(f1.Hp == f1.Type.MaxHp && f2.Hp == f2.Type.MaxHp, "no damage during Windup");
        bool sawActive = false;
        for (int i = 0; i < 35; i++)
        {
            b.Update(1 / 60f);
            if (b.Player.Action == UnitAction.Active) sawActive = true;
        }
        Check(sawActive, "swing passes through Active phase");
        Check(f1.Hp < f1.Type.MaxHp && f2.Hp < f2.Type.MaxHp, $"greatsword horizontal sweep cleaves both light targets ({f1.Hp:0}, {f2.Hp:0})");

        // 2. Feint cancel during first 60% of Windup.
        var b2 = Battle.Empty(12);
        b2.Player.Horse = null; b2.Player.Pos = Vector2.Zero; b2.Player.Stamina = 100;
        b2.Input = new PlayerInput { Facing = 0, Dir = AttackDir.Right, Attack = true };
        for (int i = 0; i < 4; i++) b2.Update(1 / 60f);
        b2.Input = new PlayerInput { Facing = 0, Dir = AttackDir.Right, Attack = false };
        b2.Update(1 / 60f);
        Check(b2.Player.Action == UnitAction.Windup, "feint test in Windup");
        b2.Input = new PlayerInput { Facing = 0, Dir = AttackDir.Right, Block = true };
        b2.Update(1 / 60f);
        Check(b2.Player.Action == UnitAction.Block && b2.PlayerHit.Text == "FEINT", $"RMB in early Windup feints into Block ({b2.Player.Action}, {b2.PlayerHit.Text})");

        // 3. Sidestep / Dodge impulse on foot.
        var b3 = Battle.Empty(13);
        b3.Player.Horse = null; b3.Player.Pos = Vector2.Zero; b3.Player.Stamina = 100;
        b3.Input = new PlayerInput { Facing = 0, Move = Vector2.UnitY, Dodge = true };
        b3.Update(1 / 60f);
        Check(b3.Player.DodgeTimer > 0 && b3.Player.Stamina < 80, "dodge activates burst and spends stamina");
        b3.Input = new PlayerInput { Facing = 0 };
        for (int i = 0; i < 14; i++) b3.Update(1 / 60f);
        Check(b3.Player.Pos.Y > 1.3f, $"dodge moves player laterally ({b3.Player.Pos.Y:0.00}m)");

        // 4. Blade clash / chamber when mirrored swings intersect.
        var b4 = Battle.Empty(14);
        b4.Player.Horse = null; b4.Player.Pos = Vector2.Zero; b4.Player.Facing = 0;
        var foe = b4.AddSquad(1, UnitType.Shieldman, 1, new Vector2(1.5f, 0), 1, -Vector2.UnitX).Units[0];
        foe.Facing = MathF.PI;
        b4.Player.Action = UnitAction.Active; b4.Player.ActiveDuration = 0.16f; b4.Player.ActionTimer = 0.16f; b4.Player.Swing = AttackDir.Left; b4.Player.ClearHits();
        foe.Action = UnitAction.Windup; foe.WindupDuration = 0.35f; foe.ActionTimer = 0.35f; foe.Swing = AttackDir.Right; foe.ClearHits();
        for (int i = 0; i < 8 && b4.Player.ClashedAt < 0; i++) b4.Update(1 / 60f);
        Check(b4.Player.ClashedAt >= 0 && foe.ClashedAt >= 0 && foe.Hp == foe.Type.MaxHp, $"mirrored swings clash/chamber without damage (hit={b4.PlayerHit.Text})");

        // 5. Opposite-side combo cancel during early Recover.
        var b5 = Battle.Empty(15);
        b5.Player.Horse = null; b5.Player.Pos = Vector2.Zero; b5.Player.Stamina = 100;
        b5.Player.Action = UnitAction.Recover; b5.Player.ActionTimer = 0.15f; b5.Player.LastSwing = AttackDir.Left;
        b5.Input = new PlayerInput { Facing = 0, Dir = AttackDir.Right, Attack = true };
        b5.Update(1 / 60f);
        Check(b5.Player.Action == UnitAction.Windup && b5.Player.Swing == AttackDir.Right, $"opposite-side attack in Recover combos into Windup ({b5.Player.Action}, {b5.Player.Swing})");
    }

    /// CR3 & CR4: Directional GuardDir blocking, axe/mace guard-crush stamina break, polearm tip sweet-spot, and 2H overhead poise.
    static void CombatReworkCR3CR4()
    {
        // 1. Unshielded 2H fighter: matching GuardDir blocks cleanly, wrong-side GuardDir takes bleed-through.
        var b = Battle.Empty(21);
        b.Player.Horse = null; b.Player.Pos = Vector2.Zero; b.Player.Facing = 0;
        var gs = b.AddSquad(1, Troops.Get("greatswords"), 1, new Vector2(1.5f, 0), 1, -Vector2.UnitX).Units[0];
        gs.Facing = MathF.PI; gs.Action = UnitAction.Block; gs.ActionTimer = 0.5f; gs.GuardDir = AttackDir.Right; gs.BlockStart = -1f;
        b.Player.Swing = AttackDir.Left; // mirrored = Right -> matched!
        float hp0 = gs.Hp;
        bool blocked = b.Hit(b.Player, gs, 24f, false);
        Check(blocked && gs.Hp == hp0 && gs.Stamina < 100f, $"matched 2H GuardDir blocks cleanly and drains stamina (hp={gs.Hp:0}/{hp0:0}, stam={gs.Stamina:0})");

        gs.Action = UnitAction.Block; gs.ActionTimer = 0.5f; gs.GuardDir = AttackDir.Overhead; gs.Stamina = 100f;
        b.Player.Swing = AttackDir.Left; // wrong side!
        bool blockedWrong = b.Hit(b.Player, gs, 24f, false);
        Check(!blockedWrong && gs.Hp < hp0, $"wrong-side 2H GuardDir takes bleed-through damage ({gs.Hp:0} < {hp0:0})");

        // Getting parried bounces the player's weapon into Recover without zeroing movement speed.
        gs.Action = UnitAction.Block; gs.ActionTimer = 0.5f; gs.GuardDir = AttackDir.Right; gs.BlockStart = b.Time; gs.Stamina = 100f;
        b.Player.Swing = AttackDir.Left; b.Player.Action = UnitAction.Active; b.Player.ActionTimer = 0.1f;
        bool parried = b.Hit(b.Player, gs, 24f, false);
        b.Input = new PlayerInput { Facing = 0, Move = Vector2.UnitX };
        b.Update(1 / 60f);
        Check(parried && b.PlayerHit.Text == "PARRIED!" && b.Player.Action == UnitAction.Recover && b.Player.Bounced && b.Player.Wish.X > 0.1f,
            $"parried player recovers without movement freeze (act={b.Player.Action}, bounced={b.Player.Bounced}, wish={b.Player.Wish.X:0.00})");

        // 2. Crush weapon (axe/mace) deals 1.6x posture damage vs shield and triggers Guard Break at 0 stamina.
        var b2 = Battle.Empty(22);
        var axe = Troops.Get("berserkers").Clone(); axe.Leader = true;
        b2.Player.Type = axe; b2.Player.Horse = null; b2.Player.Pos = Vector2.Zero; b2.Player.Facing = 0;
        var sh = b2.AddSquad(1, UnitType.Shieldman, 1, new Vector2(1.4f, 0), 1, -Vector2.UnitX).Units[0];
        sh.Facing = MathF.PI; sh.Action = UnitAction.Block; sh.ActionTimer = 0.5f; sh.GuardDir = AttackDir.Overhead; sh.BlockStart = -1f;
        sh.Stamina = 30f;
        b2.Player.Swing = AttackDir.Left;
        b2.Hit(b2.Player, sh, 30f, false);
        Check(sh.GuardBroken && sh.Action == UnitAction.Stagger, $"crush weapon breaks low-stamina shield guard (broken={sh.GuardBroken}, act={sh.Action})");

        // 3. Polearm thrust tip sweet-spot deals more damage at optimal range than crowded face-to-face.
        var b3 = Battle.Empty(23);
        var pole = Troops.Get("vespra_billmen").Clone(); pole.Leader = true;
        b3.Player.Type = pole; b3.Player.Horse = null; b3.Player.Pos = Vector2.Zero; b3.Player.Facing = 0; b3.Player.Swing = AttackDir.Thrust;
        var nearFoe = b3.AddSquad(1, Troops.Get("brevon_fyrd"), 1, new Vector2(0.7f, 0), 1, -Vector2.UnitX).Units[0];
        var tipFoe = b3.AddSquad(1, Troops.Get("brevon_fyrd"), 1, new Vector2(2.2f, 0), 1, -Vector2.UnitX).Units[0];
        nearFoe.Type = nearFoe.Type.Clone(); nearFoe.Type.BlockChance = 0;
        tipFoe.Type = tipFoe.Type.Clone(); tipFoe.Type.BlockChance = 0;
        b3.Hit(b3.Player, nearFoe, 25f, false);
        b3.Hit(b3.Player, tipFoe, 25f, false);
        float nearDmg = nearFoe.Type.MaxHp - nearFoe.Hp;
        float tipDmg = tipFoe.Type.MaxHp - tipFoe.Hp;
        Check(tipDmg > nearDmg * 1.3f, $"polearm thrust tip sweet-spot beats crowded hit ({tipDmg:0.0} vs {nearDmg:0.0})");

        // 4. Hit-interrupt stagger: light chip hits do not interrupt windups; bosses resist stagger; heavy blows still can.
        var b4 = Battle.Empty(24);
        var levy = b4.AddSquad(0, Troops.Get("brevon_fyrd"), 1, Vector2.Zero, 1, Vector2.UnitX).Units[0];
        var chief = b4.AddSquad(1, Troops.Get("goblin_chief"), 1, new Vector2(1.4f, 0), 1, -Vector2.UnitX).Units[0];
        chief.Action = UnitAction.Windup; chief.WindupDuration = 0.5f; chief.ActionTimer = 0.4f;
        float chipChance = Battle.HitStaggerChance(levy, chief, 8f, false);
        Check(chipChance == 0f, $"chip hit under 10% MaxHp does not stagger ({chipChance:0.00})");
        float bossHeavy = Battle.HitStaggerChance(levy, chief, 60f, false);
        float levyHeavy = Battle.HitStaggerChance(chief, levy, 22f, false);
        Check(bossHeavy > 0f && bossHeavy < levyHeavy, $"boss resists stagger more than a levy ({bossHeavy:0.00} < {levyHeavy:0.00})");
        float rangedChip = Battle.HitStaggerChance(levy, levy, 8f, true);
        Check(rangedChip == 0f, $"light arrow chip does not stagger ({rangedChip:0.00})");
    }

    /// CR5: In a 1v3 duel, enemies space and circle around flanks instead of stacking onto one blob.
    static void DuelAISpacing()
    {
        var cfg = QuickBattleConfig.FromDuel(1, 3, mounted: false, seed: 42);
        var (seed, pArmy, eArmy, opts) = cfg.Build();
        var b = new Battle(seed, pArmy, eArmy, opts);
        b.Player.Hp = b.Player.Type.MaxHp = 5000f; // hold center so 3 enemies engage and circle
        b.Input = new PlayerInput { Facing = MathHelper.PiOver2, Block = true, Dir = AttackDir.Overhead };
        for (int i = 0; i < 60 * 5; i++) b.Update(1 / 60f);
        var foes = b.Units.Where(u => u.Team == 1 && u.Active).ToList();
        Check(foes.Count == 3, "all 3 duel enemies active");
        var angs = foes.Select(f => MathF.Atan2(f.Pos.Y - b.Player.Pos.Y, f.Pos.X - b.Player.Pos.X)).OrderBy(a => a).ToList();
        float maxGap = 0;
        for (int i = 0; i < angs.Count; i++)
        {
            float gap = (i + 1 < angs.Count ? angs[i + 1] - angs[i] : angs[0] + MathF.Tau - angs[i]);
            if (gap > maxGap) maxGap = gap;
        }
        float spread = MathF.Tau - maxGap; // smallest arc containing all 3 foes
        Check(spread > 1.2f, $"1v3 duel enemies spread around flanks instead of stacking (arc={spread:0.00} rad)");
    }

    /// Foot acceleration & directional speed, mounted directional swings & lance couch gating, and manual 3D ranged aiming.
    static void MovementMountedAndRanged()
    {
        // 1. Foot movement accelerates smoothly rather than snapping in 1 tick, and backpedaling is slower & cannot sprint.
        var b = Battle.Empty(901);
        b.Player.Horse = null;
        b.Player.Facing = 0f;
        b.Input = new PlayerInput { Facing = 0f, Move = new Vector2(1, 0), Sprint = true };
        b.Update(1 / 60f);
        float v1 = b.Player.Vel.Length();
        for (int i = 0; i < 30; i++) b.Update(1 / 60f);
        float vFwdSprint = b.Player.Vel.Length();
        Check(v1 > 0.1f && v1 < vFwdSprint * 0.45f, $"foot movement accelerates smoothly instead of snapping (v1={v1:0.00}, top={vFwdSprint:0.00})");

        b.Input = new PlayerInput { Facing = 0f, Move = new Vector2(-1, 0), Sprint = true };
        for (int i = 0; i < 45; i++) b.Update(1 / 60f);
        float vBack = b.Player.Vel.Length();
        Check(vBack < vFwdSprint * 0.55f, $"backpedaling is slower and cannot sprint (back={vBack:0.00}, fwdSprint={vFwdSprint:0.00})");

        // 2. Mounted CanCouch rejects swords and accepts lances; mounted Left swing hits left, not behind.
        var m = Battle.Empty(902);
        m.Player.Horse = Troops.Mount("warhorse");
        m.Player.HorseHp = m.Player.Horse.Hp;
        m.Player.Speed = 8f;
        m.Player.Facing = m.Player.Heading = 0f;
        Check(!Battle.CanCouch(m.Player), "cannot couch a sword");
        m.Input = new PlayerInput { Facing = 0f, Throttle = 1, Sprint = true, Couch = true };
        m.Update(1 / 60f);
        Check(!m.Player.Couched, "sword does not enter couched state");

        var lanceType = m.Player.Type.Clone();
        lanceType.Look = lanceType.Look with { Weapon = "lance" };
        m.Player.Type = lanceType;
        Check(Battle.CanCouch(m.Player), "can couch a lance");
        m.Player.Speed = 8f;
        m.Input = new PlayerInput { Facing = 0f, Throttle = 1, Sprint = true, Couch = true };
        m.Update(1 / 60f);
        Check(m.Player.Couched, "lance enters couched state at gallop");

        // Mounted Left swing hits a foe on the left, not one standing behind the horse.
        var mc = Battle.Empty(903);
        mc.Player.Horse = Troops.Mount("warhorse");
        mc.Player.HorseHp = mc.Player.Horse.Hp;
        mc.Player.Pos = Vector2.Zero;
        mc.Player.Facing = mc.Player.Heading = 0f;
        var rearSq = mc.AddSquad(1, Troops.Get("brevon_fyrd"), 1, new(-1.8f, 0f), 1, Vector2.UnitX);
        var rearFoe = rearSq.Units[0];
        rearFoe.Pos = new(-1.8f, 0f);
        float rearHp0 = rearFoe.Hp;
        mc.Input = new PlayerInput { Facing = 0f, Dir = AttackDir.Left, Attack = true };
        for (int i = 0; i < 12; i++) mc.Update(1 / 60f);
        mc.Input = new PlayerInput { Facing = 0f, Dir = AttackDir.Left, Attack = false };
        for (int i = 0; i < 25; i++) mc.Update(1 / 60f);
        Check(rearFoe.Hp == rearHp0, "mounted swing does not hit a foe standing behind the horse");

        // 3. Manual 3D ranged aiming respects camera Pitch (higher pitch launches steeper) and crossbows fire on quick click.
        var r = Battle.Empty(904);
        r.Player.Horse = null;
        var bowType = Troops.Get("commons_bowmen").Clone();
        bowType.Class = UnitClass.Captain;
        r.Player.Type = bowType;
        r.Player.Ammo = 10;
        r.Player.Facing = 0f;
        // Aim level (Pitch = 0)
        r.Input = new PlayerInput { Facing = 0f, Pitch = 0f, Attack = true };
        for (int i = 0; i < 35; i++) r.Update(1 / 60f);
        r.Input = new PlayerInput { Facing = 0f, Pitch = 0f, Attack = false };
        r.Update(1 / 60f);
        Check(r.Arrows.Count == 1, "manual bow release spawns an arrow");
        float vyLevel = r.Arrows[0].Vel.Y;
        r.Arrows.Clear();
        for (int i = 0; i < 30; i++) r.Update(1 / 60f); // clear recover/cooldown
        // Aim upward (Pitch = -0.35 rad)
        r.Input = new PlayerInput { Facing = 0f, Pitch = -0.35f, Attack = true };
        for (int i = 0; i < 35; i++) r.Update(1 / 60f);
        r.Input = new PlayerInput { Facing = 0f, Pitch = -0.35f, Attack = false };
        r.Update(1 / 60f);
        Check(r.Arrows.Count == 1 && r.Arrows[0].Vel.Y > vyLevel + 5f, $"aiming up with Pitch launches steeper (level={vyLevel:0.0}, up={r.Arrows[0].Vel.Y:0.0})");

        // Crossbow fires on quick click without requiring 0.25+ draw hold.
        var xbowType = Troops.Get("crossbowmen").Clone();
        xbowType.Class = UnitClass.Captain;
        r.Player.Type = xbowType;
        r.Player.Ammo = 10;
        r.Player.Cooldown = 0;
        r.Player.Action = UnitAction.None;
        r.Arrows.Clear();
        r.Input = new PlayerInput { Facing = 0f, Pitch = 0f, Attack = true };
        r.Update(1 / 60f);
        r.Input = new PlayerInput { Facing = 0f, Pitch = 0f, Attack = false };
        r.Update(1 / 60f);
        Check(r.Arrows.Count == 1 && r.Arrows[0].Vel.Length() > 45f, $"pre-spanned crossbow fires fast bolt on quick click (spd={r.Arrows[0].Vel.Length():0.0})");
    }

    /// Pillar 3 (P3.2 & P3.4): AI lance cavalry couches smoothly on charge and uncrouches when stalled;
    /// live in-battle SkillToasts fire deterministically when TrackSkills / WithCaptain is enabled.
    static void Pillar3CombatFeel()
    {
        // 1. AI lance cavalry couches on charge within 20 m, blends CouchBlend -> 1, then uncrouches & blends back when stalled.
        var b = Battle.Empty(910);
        var cavSq = b.AddSquad(0, UnitType.Lancer, 1, new(0, -16), 1, Vector2.UnitY);
        b.AddSquad(1, Troops.Get("brevon_fyrd"), 2, new(0, 0), 2, -Vector2.UnitY);
        cavSq.Order = Order.Charge;
        var l = cavSq.Units[0];
        l.Speed = l.Horse!.Gallop;
        bool sawCouched = false;
        float maxBlend = 0f;
        for (int i = 0; i < 40; i++)
        {
            b.Update(1 / 60f);
            if (l.Couched) sawCouched = true;
            if (l.CouchBlend > maxBlend) maxBlend = l.CouchBlend;
            if (maxBlend > 0.7f) break;
        }
        Check(sawCouched && maxBlend > 0.5f, $"AI lancer couches on charge and blends smoothly (couched={sawCouched}, maxBlend={maxBlend:0.00})");

        // Stall the lancer: it must uncrouch and blend CouchBlend back toward 0.
        l.Speed = 1.5f;
        l.Wish = Vector2.Zero;
        for (int i = 0; i < 30; i++) { l.Speed = MathF.Min(l.Speed, 2.0f); b.Update(1 / 60f); }
        Check(!l.Couched && l.CouchBlend < maxBlend * 0.5f, $"stalled lancer uncrouches and lifts lance (couched={l.Couched}, blend={l.CouchBlend:0.00})");

        // 2. Deterministic live SkillToasts when TrackSkills is enabled (and via WithCaptain).
        static List<SkillToast> RunSkillFight(int seed)
        {
            var opts = new BattleOptions { TrackSkills = true, Arms = 5.95f, Riding = 5.95f, Leadership = 5.92f };
            var f = Battle.Empty(seed, opts);
            f.Player.Horse = Troops.Mount("warhorse");
            f.Player.HorseHp = f.Player.Horse.Hp;
            f.Player.Pos = Vector2.Zero;
            f.Player.Facing = f.Player.Heading = 0f;
            var ally = f.AddSquad(0, Troops.Get("march_watch"), 3, new(-2f, 2f), 3, Vector2.UnitX); // short axes: a spear would reach your foe first
            ally.Units[0].Morale = 30f;
            var foeSq = f.AddSquad(1, Troops.Get("commons_bowmen"), 2, new(1.6f, 0f), 1, -Vector2.UnitX);
            foreach (var u in foeSq.Units) { u.Hp = 1f; u.Pos = new(1.6f, 0f); u.Cooldown = 9; } // they stand and take it: a mirrored swing would meet yours
            // Rally triggers Leadership toast (5.7 + 0.45 * ~0.95 -> 6.13 -> 6)
            f.Input = new PlayerInput { Facing = 0f, Rally = true };
            f.Update(1 / 60f);
            // Mounted melee strike kills unshielded foe -> Arms + Riding toasts
            f.Input = new PlayerInput { Facing = 0f, Dir = AttackDir.Overhead, Attack = true };
            for (int i = 0; i < 12; i++) f.Update(1 / 60f);
            f.Input = new PlayerInput { Facing = 0f, Dir = AttackDir.Overhead, Attack = false };
            for (int i = 0; i < 45; i++) f.Update(1 / 60f);
            return f.SkillToasts.ToList();
        }

        var t1 = RunSkillFight(911);
        var t2 = RunSkillFight(911);
        Check(t1.Any(x => x.Skill == "Leadership" && x.NewLevel == 6), "Rally emits live Leadership skill-up toast");
        Check(t1.Any(x => x.Skill == "Arms" && x.NewLevel == 6), "Melee kill emits live Arms skill-up toast");
        Check(t1.Any(x => x.Skill == "Riding" && x.NewLevel == 6), "Mounted kill emits live Riding skill-up toast");
        Check(t1.SequenceEqual(t2), "SkillToasts are deterministic across identical runs");

        // WithCaptain wires TrackSkills and SkillMult automatically.
        var cap = new CaptainState();
        Campaign.StartingSkills(cap);
        cap.Focus["Arms"] = 2;
        var capOpts = new BattleOptions().WithCaptain(cap);
        Check(capOpts.TrackSkills && MathF.Abs(capOpts.SkillMult["Arms"] - 2f) < 0.01f, "WithCaptain enables TrackSkills and carries FocusMult");
    }

    /// Pillar 4 (P4.3 & P4.4): Unit.Braced sets on spear infantry facing cavalry and clears when moving/routing;
    /// routing enemies slain after Winner == 0 (ride-down pursuit) count as Fallen rather than Fled in Battle.Result().
    static void Pillar4BattlefieldPresence()
    {
        // 1. Braced spear state: sets when standing spear infantry faces nearby cavalry, clears when moving or routing.
        var b = Battle.Empty(920);
        var spears = b.AddSquad(1, Troops.Get("shire_billmen"), 6, new(0, 0), 6, -Vector2.UnitY);
        spears.Order = Order.Hold;
        var cav = b.AddSquad(0, UnitType.Lancer, 4, new(0, -18), 4, Vector2.UnitY);
        cav.Order = Order.Charge;
        b.Update(1 / 60f);
        Check(spears.Units.Any(u => u.Braced), "standing spear infantry sets Unit.Braced when cavalry approaches");

        // Moving or routing clears Unit.Braced.
        foreach (var u in spears.Units) { u.Vel = new Vector2(3f, 0f); u.Routing = true; }
        b.Update(1 / 60f);
        Check(spears.Units.All(u => !u.Braced), "moving/routing spearmen clear Unit.Braced");

        // 2. Ride-down pursuit after Winner == 0: killing a routing enemy updates Fallen vs Fled cleanly in Battle.Result().
        var p = Battle.Empty(921);
        var foes = p.AddSquad(1, Troops.Get("brevon_fyrd"), 4, new(0, 0), 4, -Vector2.UnitY);
        foes.Company = new Company("brevon_fyrd", 4, "infantry", 42);
        foreach (var u in p.Units) if (u.Team == 1) { u.Routing = true; u.Morale = 0f; }
        p.Update(1 / 60f);
        Check(p.Winner == 0, "battle declares victory when all enemies are routing");
        var rBefore = p.Result().Companies.Single(c => c.Id == 42);
        Check(rBefore.Fallen == 0 && rBefore.Fled == 4, $"before ride-down: 0 fallen, 4 fled (got {rBefore.Fallen}/{rBefore.Fled})");

        p.KillForTest(foes.Units[0], p.Player);
        p.KillForTest(foes.Units[1], p.Player);
        var rAfter = p.Result().Companies.Single(c => c.Id == 42);
        Check(rAfter.Fallen == 2 && rAfter.Fled == 2, $"after riding down 2 routers: 2 fallen, 2 fled (got {rAfter.Fallen}/{rAfter.Fled})");
    }

    static void ShieldDamageAndBreak()
    {
        var b = Battle.Empty(930);
        var defSquad = b.AddSquad(1, Troops.Get("manor_foot"), 1, new(0, 1.5f), 1, -Vector2.UnitY);
        var axeSquad = b.AddSquad(0, Troops.Get("axemen"), 1, new(0, 0), 1, Vector2.UnitY);
        var def = defSquad.Units[0];
        var atk = axeSquad.Units[0];
        Check(def.HasShield && def.ShieldMaxHp > 0 && def.ShieldHp == def.ShieldMaxHp, "shielded unit spawns with intact combat shield durability");

        // Active block absorbs melee blow and damages shield; axes deal bonus shield-splitting damage.
        float startSh = def.ShieldHp;
        def.Action = UnitAction.Block; def.ActionTimer = 1f; def.BlockStart = -10f; def.GuardDir = AttackDir.Left;
        atk.Swing = AttackDir.Left;
        b.Hit(atk, def, 25f, ranged: false);
        Check(def.ShieldHp < startSh - 30f, $"axe blow deals heavy shield damage ({startSh:0} -> {def.ShieldHp:0})");
        Check(!def.ShieldBroken && def.HasShield, "shield stays intact while durability remains");

        // Repeated heavy blows shatter the shield in combat: sets ShieldBroken, staggers defender, emits shield_break flash.
        b.Flashes.Clear();
        for (int i = 0; i < 8 && !def.ShieldBroken; i++)
        {
            def.Action = UnitAction.Block; def.ActionTimer = 1f; def.BlockStart = -10f; def.Stamina = 100f; def.Hp = def.Type.MaxHp;
            b.Hit(atk, def, 35f, ranged: false);
        }
        Check(def.ShieldBroken && !def.HasShield && def.ShieldHp == 0f, "shield shatters at 0 durability and disables shield blocking");
        Check(def.Action == UnitAction.Stagger && def.GuardBroken, "shattering shield staggers and guard-breaks defender");
        Check(b.Flashes.Any(f => f.What == "shield_break"), "shattering shield emits shield_break splinter flash");

        // Fresh battle spawns fresh intact shield (combat-only breaking: never destroys campaign gear).
        var b2 = Battle.Empty(931);
        var fresh = b2.AddSquad(1, Troops.Get("manor_foot"), 1, new(0, 0), 1, -Vector2.UnitY).Units[0];
        Check(fresh.HasShield && !fresh.ShieldBroken && fresh.ShieldHp == fresh.ShieldMaxHp, "new battle starts with fresh intact shield");
    }
}


using Microsoft.Xna.Framework;

namespace Ironfield;

/// War at sea (docs/post-demo/NAVAL.md NV0).
public static partial class SelfTest
{
    static (Battle B, Vessel A, Vessel Z) SeaFight(int seed, float state, bool charge)
    {
        var b = Battle.SeaSpike(seed, state, charge);
        return (b, b.Vessels[0], b.Vessels[1]);
    }

    static void SailFor(Battle b, float seconds)
    {
        for (int i = 0; i < seconds * 60; i++) b.Update(1 / 60f);
    }

    static void DecksHold()
    {
        int swept = 0, over = 0, crossed = 0, calmSwept = 0, calmWins = 0, roughWins = 0, calmLost = 0, roughLost = 0, calmDead = 0, roughDead = 0;
        for (int seed = 1; seed <= 20; seed++)
            foreach (float state in new[] { 0.15f, 1f })
            {
                var (b, a, z) = SeaFight(seed, state, true);
                for (int t = 0; t < 90 * 60; t++)
                {
                    b.Update(1 / 60f);
                    if (t % 30 != 0) continue;
                    foreach (var u in b.Units)
                        if (u.Active && u.Vessel != null)
                            Check(u.Vessel.Contains(u.Pos) || b.Planks.Any(p => p.Holds(u.Pos)) || b.Vessels.Any(v => Vector2.Distance(v.Clamp(u.Pos), u.Pos) < 0.05f),
                                $"seed {seed} sea {state}: a man stands off every deck at {u.Pos}");
                }
                var men = b.Units.Where(u => u.Vessel != null).ToList();
                int mine = men.Count(u => u.Team == 0 && u.Active), theirs = men.Count(u => u.Team == 1 && u.Active);
                int boarded = men.Count(u => u.Vessel != (u.Team == 0 ? a : z));
                int dead = men.Count(u => u.Dead);
                if (state < 0.5f) { calmSwept += b.SweptOver; calmDead += dead; if (mine > theirs) calmWins++; if (theirs > mine) calmLost++; }
                else { swept += b.SweptOver; over += b.Overboard; crossed += boarded; roughDead += dead; if (mine > theirs) roughWins++; if (theirs > mine) roughLost++; }
            }
        Console.WriteLine($"  sea fights over 20 seeds: calm dead {calmDead / 20f:0.0}, ahead {calmWins}/{calmLost}; rough dead {roughDead / 20f:0.0}, ahead {roughWins}/{roughLost}, " +
            $"overboard {over / 20f:0.0} (swell {swept / 20f:0.0}), boarded {crossed / 20f:0.0}");
        Check(calmSwept == 0, "the swell alone threw a man over in a calm");
        Check(crossed > 0, "nobody ever crossed the plank");
        Check(roughDead > 20 * 10, "the companies did not fight in a rough sea");
        Check(swept < roughDead / 4, "the swell is deciding the fights");
    }

    static void DeckRanksKeep()
    {
        float Error(Squad s) => s.Units.Average(u => Vector2.Distance(u.Pos, u.Slot));
        var (b, a, z) = SeaFight(3, 0, false);
        b.Planks.Clear();
        z.Pos = new(0, 60); // out of the way, so nobody stirs
        foreach (var u in b.Units) if (u.Team == 1 && u.Vessel == z) u.Pos += new Vector2(0, 52);
        b.Squads[^1].Anchor += new Vector2(0, 52);
        SailFor(b, 5);
        float still = Error(b.Squads[^2]);
        a.Speed = 5;
        a.Turn = 0.25f;
        SailFor(b, 12);
        float turning = Error(b.Squads[^2]);
        Check(Vector2.Distance(a.Pos, new(0, -8)) > 20 && a.Yaw > 2, "she did not sail and turn");
        Check(turning <= still * 1.5f + 0.05f, $"ranks broke in the turn: {turning:0.00} m against {still:0.00} still");
        var left = b.Squads[^2].Units.Where(u => !a.Contains(u.Pos)).ToList();
        Check(left.Count == 0, $"{left.Count} men were left behind by their ship");
    }

    static void CarryKnowsEveryPoint()
    {
        // Every point or direction a man or company holds is either carried by his ship or listed here as not needing it.
        string[] exemptUnit = { }, exemptSquad = { };
        var (b, a, _) = SeaFight(1, 0, false);
        var u = b.Squads[^2].Units[0];
        var s = b.Squads[^2];
        void Probe(object o, string[] exempt, Action reset)
        {
            foreach (var f in o.GetType().GetFields(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic))
            {
                if (f.FieldType != typeof(Vector2) && f.FieldType != typeof(Vector3) && f.FieldType != typeof(Vector2?) && f.FieldType != typeof(Vector3?) || exempt.Contains(f.Name)) continue;
                reset();
                var at = a.Pos + new Vector2(3, 1);
                Check(f.FieldType == typeof(Vector2), $"{o.GetType().Name}.{f.Name}: teach this test and Carry its type");
                f.SetValue(o, at);
                b.Carry(a, a.Pos + new Vector2(10, 0), a.Yaw + 0.5f);
                Check(Vector2.Distance((Vector2)f.GetValue(o)!, at) > 0.1f, $"{o.GetType().Name}.{f.Name} is left behind when the ship moves");
            }
        }
        void Reset() { u.Vessel = a; s.Anchor = a.Pos; }
        Probe(u, exemptUnit, Reset);
        Probe(s, exemptSquad, () => { });
    }

    static NavalSpec Duel(string a, string b, int men, int foes, float apart = 80) => new()
    {
        State = 0.3f,
        Ships =
        {
            new() { Hull = a, Team = 0, Y = -apart / 2, Yaw = 0, Men = { new() { Troop = UnitType.Shieldman.Id, Count = men * 2 / 3, Company = 1 }, new() { Troop = UnitType.Bowman.Id, Count = men / 3, Company = 2 } } },
            new() { Hull = b, Team = 1, Y = apart / 2, Yaw = 0, Men = { new() { Troop = UnitType.Shieldman.Id, Count = foes * 2 / 3 }, new() { Troop = UnitType.Bowman.Id, Count = foes / 3 } } },
        },
    };

    /// A sea battle with no admirals: the test gives the orders.
    static Battle Quiet(int seed, NavalSpec spec, float wind = 0, float windDir = 0)
    {
        var none = new ArmySpec("fleet", 0, new List<Company>());
        return new Battle(seed, none, none, new BattleOptions { Naval = spec, Weather = new Weather(12, 0, 0, false, wind, windDir) }) { NoAdmirals = true };
    }

    static void ShipsSail()
    {
        // oars: she goes where she is sent
        var b = Quiet(1, Duel("longship", "cog", 30, 30, 200));
        var v = b.Vessels[0];
        b.OrderShip(v, SeaOrder.Move, goal: new(80, -100));
        SailFor(b, 40);
        Check(Vector2.Distance(v.Pos, new(80, -100)) < 15, $"the longship did not get there: {v.Pos}");
        Check(v.Squad!.Units.Where(u => u.Active).All(u => v.Contains(u.Pos)), "her men did not go with her");
        // sail alone is faster before the wind than into it
        var w = Quiet(2, Duel("cog", "cog", 30, 30, 200), 1, 0);
        var cog = w.Vessels[0];
        float down = w.TopSpeed(cog, Vector2.UnitX, out _), up = w.TopSpeed(cog, -Vector2.UnitX, out bool rowed);
        Check(down > 4 * Battle.SeaPace && up < 1.5f * Battle.SeaPace && rowed, $"the wind does not matter: {down:0.0} before it, {up:0.0} into it");
        // and a galley under oars feels it too
        var g = Quiet(2, Duel("longship", "longship", 30, 30, 200), 1, 0);
        float running = g.TopSpeed(g.Vessels[0], Vector2.UnitX, out _), beating = g.TopSpeed(g.Vessels[0], -Vector2.UnitX, out _);
        Check(running > beating * 1.4f, $"a fair wind does not speed a galley: {running:0.0} before it, {beating:0.0} into it");
        // a deep hull grounds where a shallow one floats
        var spec = Duel("cog", "reed_skiff", 20, 20, 200);
        spec.Field = SeaField.Coastal;
        var c = Quiet(3, spec);
        c.OrderShip(c.Vessels[0], SeaOrder.Move, goal: new(0, 130));
        SailFor(c, 90);
        Check(c.Depth(c.Vessels[0].Pos) >= c.Vessels[0].Def.Draft - 0.1f, $"the cog sailed onto the land: {c.Vessels[0].Pos}");
        // a ram holes her
        var m = Quiet(4, Duel("war_galley", "cog", 30, 30, 120));
        m.Vessels[0].Yaw = MathHelper.PiOver2;
        m.Vessels[0].Pos = new(0, -90);
        foreach (var u in m.Vessels[0].Squad!.Units) u.Pos = m.Vessels[0].Pos;
        m.OrderShip(m.Vessels[0], SeaOrder.Ram, m.Vessels[1]);
        SailFor(m, 40);
        Check(m.Vessels[1].Hp < m.Vessels[1].Def.Hp - 100, $"the ram did nothing: {m.Vessels[1].Hp:0}");
        Check(m.SeaKnocks.FirstOrDefault(k => k.Kind == Battle.SeaKnockKind.Ram) is { Into: { } hit, Closing: >= Battle.RamSpeed } && hit == m.Vessels[1], "the ram was not told to the screen");
    }

    static void MixedCrewFights()
    {
        var spec = Duel("cog", "cog", 45, 45, 40);
        spec.Ships[0].Men.Add(new() { Troop = Mage(), Count = 3, Company = 3 });
        var b = Quiet(5, spec);
        Vessel a = b.Vessels[0], z = b.Vessels[1];
        var mine = a.Squad!;
        b.OrderShip(a, SeaOrder.Board, z);
        int shots = 0, crossedBows = 0;
        bool cast = false;
        for (int t = 0; t < 60 * 60 && b.Winner < 0; t++)
        {
            b.Update(1 / 60f);
            if (t % 60 != 0) continue;
            if (b.Linked(a, z) && z.Squad is { } theirs && mine.Alive > 0) { mine.Order = Order.Charge; mine.Target = theirs; }
            cast |= mine.SpellReady != null && mine.SpellReady.Any(x => x > 8);
            if (z.Squad is { } on && on.Alive * 4 >= mine.Alive)
                crossedBows = Math.Max(crossedBows, mine.Units.Count(u => u.Active && u.Vessel == z && u.Type.Id == UnitType.Bowman.Id));
        }
        shots = mine.Units.Where(u => u.Type.Id == UnitType.Bowman.Id).Sum(u => u.Type.Ammo - u.Ammo);
        int boarded = mine.Units.Count(u => u.Vessel == z);
        Console.WriteLine($"  mixed crew: {shots} arrows, cast {cast}, {boarded} of {mine.Units.Count} crossed, {crossedBows} bows early");
        Check(shots > 20, "the shooters did not shoot");
        Check(cast, "the mage did not cast");
        Check(boarded >= 5, "the blades did not board");
        Check(crossedBows <= 2, "the bows went over with the blades");
    }

    static string Mage() => Troops.All.First(t => t.Class == UnitClass.Caster && t.Spells.Length > 0 && t.Mount == null).Id;

    static void LandCompaniesUnchanged()
    {
        var b = Battle.Empty(11);
        var bows = b.AddSquad(0, UnitType.Bowman, 10, new(0, -20), 5, Vector2.UnitY);
        var blades = b.AddSquad(1, UnitType.Shieldman, 10, new(0, 20), 5, -Vector2.UnitY);
        SailFor(b, 1);
        Check(!b.AtSea && bows.Ship == null && blades.Ship == null, "a land battle has no ships");
        Check(bows.Bows && !blades.Bows && bows.ShotRange == UnitType.Bowman.Range, "a land company answers as its one kind of man");
        Check(bows.Shooters + blades.Melee == 0, "land companies are never counted by parts");
    }

    static void SeaColoursStrike()
    {
        var spec = Duel("cog", "cog", 60, 18, 40);
        spec.Ships[0].Men = new() { new() { Troop = UnitType.Shieldman.Id, Count = 40, Company = 1 }, new() { Troop = UnitType.Spearrunner.Id, Count = 20, Company = 2 } };
        var b = Quiet(6, spec);
        Vessel a = b.Vessels[0], z = b.Vessels[1];
        b.OrderShip(a, SeaOrder.Board, z);
        for (int t = 0; t < 150 * 60 && !z.Struck && b.Winner < 0; t++)
        {
            b.Update(1 / 60f);
            if (t % 60 == 0 && b.Linked(a, z) && z.Squad is { } theirs) { a.Squad!.Order = Order.Charge; a.Squad.Target = theirs; }
        }
        var res = b.Result();
        Check(z.Struck && z.Team == 0, $"an outmanned ship never struck her colours: t {b.Time:0} linked {b.Linked(a, z)} z left {b.Units.Count(u => u.Active && u.Team == 1)} stern foes {b.Units.Count(u => u.Active && u.Vessel == z && u.Team == 0)}, in stern {b.Units.Count(u => u.Active && u.Vessel == z && u.Team == 0 && z.Local(u.Pos).X < -z.HalfLength * 0.45f)} routing {b.Units.Count(u => u.Active && u.Team == 1 && u.Routing)} winner {b.Winner} hp {z.Hp:0}");
        Check(b.Units.Any(u => u.Yielded), "nobody yielded: she was fought to the last man");
        Check(res.Vessels.First(v => v.Team == 1).LostBy == SeaWay.Board, "the result does not say she was boarded");
        Check(res.Vessels.First(v => v.Team == 0).Companies.Select(c => c.Company).OrderBy(c => c).SequenceEqual(new[] { 1, 2 }), "the men's land companies are not counted");
    }

    static void ShipsComeFree()
    {
        var b = Quiet(7, Duel("cog", "cog", 30, 12, 40));
        Vessel a = b.Vessels[0], z = b.Vessels[1];
        b.OrderShip(a, SeaOrder.Board, z);
        for (int t = 0; t < 60 * 60 && !b.Linked(a, z); t++) b.Update(1 / 60f);
        Check(b.Linked(a, z), $"they never lashed: gap {Battle.Gap(a, z):0.0} a {a.Pos} yaw {a.Yaw:0.00} v {a.Speed:0.0} order {a.Order} z {z.Pos} yaw {z.Yaw:0.00}");
        foreach (var u in z.Squad!.Units) u.Fled = true; // the fight there is over, whatever happened
        b.NoVictory = true;
        SailFor(b, Battle.DeadFight + 1);
        Check(!b.Linked(a), $"still lashed to a dead fight after ten seconds: quiet {a.Quiet}/{z.Quiet} order {a.Order} {z.Order} near {b.Units.Count(u => u.Active && u.EnemyDist < 7)}");
        Check(a.Squad!.Units.Where(u => u.Active).Count(u => a.Contains(u.Pos)) >= a.Squad.Units.Count(u => u.Active) - 2, "the lines were cut with her men still over there");
    }

    static void SeaReplayExact()
    {
        var b = Quiet(8, Duel("longship", "balinger", 40, 40, 70), 0.6f, 1);
        b.NoAdmirals = false;
        b.StartRecording(8);
        b.OrderShip(b.Vessels[0], SeaOrder.Move, goal: new(30, 0));
        for (int t = 0; t < 40 * 60 && b.Winner < 0; t++)
        {
            if (t == 600) b.OrderShip(b.Vessels[0], SeaOrder.Board, b.Vessels[1]);
            b.Update(1 / 60f);
        }
        var rec = b.FinishRecording()!;
        var again = Replay.Deserialize(rec.Serialize()).Play();
        string Where(Battle x) => string.Join(';', x.Units.Select(u => $"{u.Pos.X:R},{u.Pos.Y:R},{u.Hp:R}"));
        Check(rec.Frames.Any(f => f.ShipOrders != null) && Where(b) == Where(again), "a sea fight with orders does not replay exactly");
    }

    /// You hook on with your own key, and the word to board sends your people over.
    static void SeaHookAndCross()
    {
        var (seed, mine, theirs, opts) = QuickBattleConfig.FromPreset("SEA FIGHT", 777).Build();
        var own = opts.Naval!.Ships.Where(s => s.Team == 0).MaxBy(s => Hulls.Get(s.Hull).Hp)!;
        var foeSpec = opts.Naval.Ships.First(s => s.Team == 1);
        (foeSpec.X, foeSpec.Y, foeSpec.Yaw) = (own.X + 11, own.Y, own.Yaw);
        opts.Naval.Captain = true;
        var b = new Battle(seed, mine, theirs, opts) { NoVictory = true, NoAdmirals = true };
        var flag = b.Flagship!;
        var foe = b.Vessels.First(v => v.Team == 1);
        void Run(PlayerInput input, float seconds) { for (int t = 0; t < seconds * 60; t++) { b.Input = input; b.Update(1 / 60f); } }
        Run(new PlayerInput { Sail = true }, 0.2f);
        Check(b.HookMark(flag) == foe, "a ship alongside is out of reach of the hooks");
        Check(flag.Order == SeaOrder.Hold && !b.Linked(flag, foe), "she hooked on by herself");
        b.NoAdmirals = false; // from here her crew is posted, as in play
        Run(new PlayerInput { Sail = true, Hook = true }, 0.1f);
        Run(new PlayerInput { Sail = true }, 12);
        Check(b.BoardMark(flag) != null, "the hooks never made fast");
        Run(new PlayerInput { Cross = true }, 0.1f);
        Check(flag.Order == SeaOrder.Board && !b.AtHelm, "the word to board did not send them over");
        bool duels = false;
        for (int t = 0; t < 40 * 60 && !duels; t++) { b.Input = default; b.Update(1 / 60f); duels = b.Units.Any(u => u.Active && u.Vessel != null && u.Ring != null); }
        Check(duels, "men at blows aboard never used the duel brain");
    }

    static void SeaBoards()
    {
        var (seed, mine, theirs, opts) = QuickBattleConfig.FromPreset("SEA FIGHT", 777).Build();
        foreach (var v in new Battle(seed, mine, theirs, opts).Vessels)
            Check(v.Complement.Any(u => u.Ammo > 0), $"{v.Name} has no bows aboard");
        foreach (var order in new[] { SeaOrder.Board, SeaOrder.Ram })
            for (int i = 0; i < 3; i++)
            {
                var b = new Battle(seed, mine, theirs, opts) { NoVictory = true };
                Vessel a = b.Vessels[i], foe = b.Vessels[4];
                b.OrderShip(a, order, foe);
                bool hooked = false;
                for (int t = 0; t < 60 * 60 && !hooked; t++)
                {
                    b.Input = new PlayerInput { Facing = 0 };
                    b.Update(1 / 60f);
                    hooked = b.Linked(a, foe);
                }
                // a karve sent alone at a castled cog's engines is sunk on the way as often as not
                Check(hooked || a.Hp <= 0, $"{a.Name} sent to {order} {foe.Name} never got a plank across");
            }
    }

    static void SeaCaptain()
    {
        var cfg = QuickBattleConfig.FromPreset("SEA FIGHT", 11);
        var (seed, mine, theirs, opts) = cfg.Build();
        foreach (var s in opts.Naval!.Ships) if (s.Team == 1) s.Y = 150; // out of bowshot while the helm is tried
        var b = new Battle(seed, mine, theirs, opts);
        b.StartRecording(seed);
        var flag = b.Flagship!;
        Check(b.Player.Active && b.Player.Vessel == flag && flag.Squad!.Name == flag.Name, "your captain is not aboard his flagship");
        Check(b.PlaceShip(flag, flag.Pos + new Vector2(0, 20), flag.Yaw) && b.Player.Vessel == flag && flag.Contains(b.Player.Pos), "drawing up did not carry the captain");
        Check(!b.PlaceShip(b.Vessels.First(v => v.Team == 1), Vector2.Zero, 0), "you drew up an enemy ship");
        b.Player.Pos = Battle.HelmSpot(flag);
        float yaw = flag.Yaw;
        var was = flag.Pos;
        for (int t = 0; t < 20 * 60; t++)
        {
            b.Input = new PlayerInput { Sail = true, Throttle = t % 40 < 20 && t < 200 ? 1 : 0, Steer = t < 600 ? 0 : 1, Facing = flag.Yaw };
            b.Update(1 / 60f);
            if (t == 1) Check(b.AtHelm, "sailing did not take the helm");
        }
        Check(Vector2.Distance(was, flag.Pos) > 15 && MathF.Abs(MathHelper.WrapAngle(flag.Yaw - yaw)) > 0.4f, "the helm did not sail and turn her");
        Check(flag.Order == SeaOrder.Hold, "your ship took an order nobody gave");
        b.Input = new PlayerInput { Facing = flag.Yaw };
        b.Update(1 / 60f);
        Check(!b.AtHelm, "she was not let go of");
        var foe = b.Vessels.First(v => v.Team == 1);
        b.OrderShip(flag, SeaOrder.Pass, foe);
        for (int t = 0; t < 30 * 60 && b.Winner < 0; t++) { b.Input = new PlayerInput { Facing = flag.Yaw }; b.Update(1 / 60f); }
        var again = Replay.Deserialize(b.FinishRecording()!.Serialize()).Play();
        string Where(Battle x) => string.Join(';', x.Units.Select(u => $"{u.Pos.X:R},{u.Pos.Y:R},{u.Hp:R}"));
        Check(Where(b) == Where(again), "a fight with your ship drawn up and steered does not replay exactly");
    }

    /// The ship that was caught holds her rail while the boarder comes over; outnumbering the boarders two to one, she goes at them.
    static void SeaDefenderHolds()
    {
        (Battle B, Vessel A, Vessel Z) Caught(int attackers, int defenders)
        {
            var c = Quiet(8, Duel("longship", "longship", attackers, defenders, 24));
            c.NoVictory = true;
            Vessel a = c.Vessels[0], z = c.Vessels[1];
            c.OrderShip(a, SeaOrder.Board, z);
            for (int t = 0; t < 60 * 60 && !c.Linked(a, z); t++) c.Update(1 / 60f);
            Check(c.Linked(a, z) && c.Planks[^1].By == a, $"the ship sent to board is not the boarder: linked {c.Linked(a, z)} gap {Battle.Gap(a, z):0.0}");
            c.NoAdmirals = false; // her AI takes over, and orders her to BOARD as it does every lashed ship
            return (c, a, z);
        }
        var (b, a, z) = Caught(45, 45);
        int crossed = 0, strayed = 0;
        for (int t = 0; t < 20 * 60; t++)
        {
            b.Update(1 / 60f);
            crossed = Math.Max(crossed, b.Units.Count(u => u.Active && u.Team == 0 && u.Vessel == z));
            strayed = Math.Max(strayed, b.Units.Count(u => u.Active && u.Team == 1 && u.Vessel == a));
        }
        Console.WriteLine($"  rail defence: {crossed} boarders went over, {strayed} defenders strayed");
        Check(crossed >= 5, $"the boarders did not go over: {crossed}");
        Check(strayed <= 2, $"the defenders charged: {strayed} of them aboard the boarder");
        var (c2, _, big) = Caught(18, 60);
        SailFor(c2, 3);
        Check(big.Squad is { HoldsRail: false, Order: Order.Charge }, "outnumbering the boarders three to one, the defenders still stood");
    }

    /// Every knock of timber is told to the screen and heard: a bump, a hull run aground, a lashing, and none from hulls at rest.
    static void SeaListsAndSinks()
    {
        var b = Battle.Empty(3);
        b.SetSea(0);
        var v = new Vessel(Hulls.Get("cog"), 0, Vector2.Zero, 0);
        v.Ride(b.Sea!, 0);
        Check(v.Roll == 0 && v.Pitch == 0, "a sound ship sits level on flat water");
        v.Hp = v.Def.Hp * 0.1f;
        v.Ride(b.Sea!, 0);
        Check(MathF.Abs(v.Roll) is > 0.03f and <= Vessel.MaxList, $"a holed ship lists ({v.Roll:0.000})");
        v.Sinking = Battle.SinkTime / 2;
        v.Ride(b.Sea!, 0);
        Check(v.DeckHeight(v.World(new(v.HalfLength, 0))) < v.DeckHeight(v.World(new(-v.HalfLength, 0))) - 1, "a sinking ship goes down by the bow");
    }

    static void SeaCatchesAndCarries()
    {
        var (b, a, _) = SeaFight(5, 0, false);
        var man = b.Units.First(u => u.Team == 0 && !u.IsPlayer && u.Vessel == a && u.Type.Coat is CoatKind.Mail or CoatKind.Plate or CoatKind.Scale
            || u.Team == 0 && !u.IsPlayer && u.Vessel == a);
        man.SoldierId = 77;
        b.Player.Pos = man.Pos + new Vector2(1, 0);
        b.LoseOverboard(man);
        Check(!man.Dead && man.Fled, "your named man going over beside you is hauled back");
        var f = new Field { Pos = a.Pos + new Vector2(2, 0), Radius = 3, Until = 100, By = b.Player };
        b.Fields.Add(f);
        var was = a.Local(f.Pos);
        b.Carry(a, a.Pos + new Vector2(9, 4), a.Yaw + 0.5f);
        Check(Vector2.Distance(a.Local(f.Pos), was) < 0.01f, "a spell on her deck goes with her");
    }

    static void SeaEnginesNeedHands()
    {
        var b = Battle.Empty(4);
        b.SetSea(0);
        b.NoAdmirals = true;
        Vessel a = b.AddShip(Hulls.Get("war_galley"), 0, new(0, 0), 0), z = b.AddShip(Hulls.Get("cog"), 1, new(0, 50), 0);
        Check(a.Def.Engines > 0, "a war galley carries engines");
        for (int i = 0; i < 600; i++) b.Update(1 / 60f);
        Check(b.SeaShots.Count == 0, "an engine with nobody to wind it never looses");
        var s = b.AddAboard(a, 0, new[] { (UnitType.Shieldman, 12) }, Vector2.Zero, 6, Vector2.UnitY);
        for (int i = 0; i < 1500; i++) b.Update(1 / 60f);
        int told = s.Units.Count(u => u.Gun >= 0);
        Check(told == a.Def.Engines, $"a man told off to each engine ({told} of {a.Def.Engines})");
        Check(b.SeaShots.Count > 0, "and manned, they loose");
        Console.WriteLine($"  {b.SeaShots.Count} shots from {told} engines");
    }

    static void SeaCastlesStandHigh()
    {
        var b = Battle.Empty(5);
        b.SetSea(0);
        var v = b.AddShip(Hulls.Get("castled_cog"), 0, Vector2.Zero, 0);
        float waist = v.DeckHeight(v.Pos), aft = v.DeckHeight(v.World(new(-v.HalfLength * 0.9f, 0))), fore = v.DeckHeight(v.World(new(v.HalfLength * 0.9f, 0)));
        Check(aft - waist > 4 && fore - waist > 3.5f, $"castles stand over the waist ({aft - waist:0.0}, {fore - waist:0.0} m)");
        for (float x = -v.HalfLength; x < v.HalfLength; x += 0.25f)
            Check(MathF.Abs(v.Rise(x + 0.25f) - v.Rise(x)) < 0.35f, $"a stair, not a wall, at {x:0.0}");
        var s = b.AddAboard(v, 0, new[] { (UnitType.Shieldman, 8) }, new(-v.HalfLength * 0.8f, 0), 4, Vector2.UnitX);
        for (int i = 0; i < 120; i++) b.Update(1 / 60f);
        Check(s.Units.Any(u => u.Active && b.Terrain.Height(u.Pos) > v.DeckHeight(v.Pos) + 2), "men stand up on the castle");
    }

    static void SeaSquadronsKeepPosts()
    {
        var b = Battle.Empty(6);
        b.SetSea(0);
        Vessel van = b.AddShip(Hulls.Get("longship"), 0, new(-20, -60), MathF.PI / 2), left = b.AddShip(Hulls.Get("longship"), 0, new(0, -60), MathF.PI / 2),
            held = b.AddShip(Hulls.Get("longship"), 0, new(20, -60), MathF.PI / 2), foe = b.AddShip(Hulls.Get("cog"), 1, new(0, 50), -MathF.PI / 2);
        foreach (var v in b.Vessels) b.AddAboard(v, v.Team, new[] { (UnitType.Shieldman, 10) }, Vector2.Zero, 5, Vector2.UnitX);
        b.NoAdmirals = false;
        b.PostShip(van, SeaPost.Van); b.PostShip(left, SeaPost.LeftWing); b.PostShip(held, SeaPost.Reserve);
        for (int i = 0; i < 90; i++) b.Update(1 / 60f);
        Check(van.Order == SeaOrder.Board && van.Target == foe, "the van goes straight in");
        Check(left.Order == SeaOrder.Move && left.Goal.X < foe.Pos.X - 30 || left.Order == SeaOrder.Move && left.Goal.X > foe.Pos.X + 30, $"the wing goes wide ({left.Order} {left.Goal.X:0})");
        Check(held.Order == SeaOrder.Move && held.Goal.Y < van.Pos.Y, "the reserve waits astern");
        b.OrderShip(held, SeaOrder.Hold);
        Check(held.Post == SeaPost.None, "your own order takes her off her post");
    }

    static void SeaHullsStayApart()
    {
        float worst = 0;
        for (int seed = 0; seed < 6; seed++)
        {
            var b = BalanceNaval.Fight(2000 + seed);
            for (int i = 0; i < 60 * 150 && b.Winner < 0; i++)
            {
                b.Update(1 / 60f);
                if (i % 15 != 0) continue;
                for (int p = 0; p < b.Vessels.Count; p++)
                    for (int q = p + 1; q < b.Vessels.Count; q++)
                    {
                        Vessel a = b.Vessels[p], c = b.Vessels[q];
                        if (!a.Escaped && !c.Escaped && !a.Sunk && !c.Sunk) worst = MathF.Max(worst, Battle.Overlap(a, c).Length());
                    }
            }
        }
        Check(worst < 0.6f, $"no hull stands inside another (worst {worst:0.00} m)");
    }

    static void SeaKnocksHeard()
    {
        (int Knocks, List<Cue> Heard) Run(Battle b, Battle.SeaKnockKind kind, float seconds, Action? each = null)
        {
            var heard = new List<Cue>();
            for (int t = 0; t < seconds * 60; t++)
            {
                each?.Invoke();
                b.Sounds.Clear();
                b.Update(1 / 60f);
                heard.AddRange(b.Sounds.Select(s => s.Cue));
            }
            return (b.SeaKnocks.Count(k => k.Kind == kind), heard);
        }
        var rest = Quiet(3, Duel("cog", "cog", 12, 12, 60));
        Check(Run(rest, Battle.SeaKnockKind.Bump, 5).Knocks == 0, "hulls at rest knock");

        var head = Duel("cog", "cog", 12, 12, 30);
        head.Ships[0].Yaw = MathHelper.PiOver2; // bows on to the other's side
        var bump = Quiet(3, head);
        Vessel a = bump.Vessels[0], z = bump.Vessels[1];
        var (knocks, heard) = Run(bump, Battle.SeaKnockKind.Bump, 20, () => { if (bump.SeaKnocks.Count == 0) a.Speed = 2.4f; });
        a.Speed = 0;
        Check(knocks is > 0 and < 12 && heard.Contains(Cue.Scrape), $"a slow bump was not told once and heard: {knocks} knocks");

        var lash = Quiet(8, Duel("longship", "longship", 20, 20, 24));
        lash.NoVictory = true;
        lash.OrderShip(lash.Vessels[0], SeaOrder.Board, lash.Vessels[1]);
        var (lashed, hooks) = Run(lash, Battle.SeaKnockKind.Lash, 40);
        Check(lashed == 1 && hooks.Contains(Cue.Scrape), $"the hulls made fast without a knock: {lashed}");

        var cfg = Duel("cog", "cog", 12, 12, 120);
        cfg.Field = SeaField.Coastal;
        (cfg.Ships[0].Y, cfg.Ships[0].Yaw) = (55, MathHelper.PiOver2); // making for the land
        cfg.Ships[1].X = -150;
        var shore = Quiet(3, cfg);
        var v = shore.Vessels[0];
        var (ran, ground) = Run(shore, Battle.SeaKnockKind.Ground, 20, () => { if (!v.Aground && shore.SeaKnocks.Count == 0) v.Speed = 5; });
        Check(ran > 0 && ground.Contains(Cue.Scrape), $"she ran aground in silence: {ran}, at {v.Pos}");
    }

    /// Men fight a deck by their kit: shields go over first and plug the boards, bows hold their own deck back from them.
    static void SeaDeckRoles()
    {
        var spec = Duel("longship", "longship", 0, 0, 24);
        foreach (var ship in spec.Ships)
        {
            ship.Men.Clear();
            ship.Men.Add(new() { Troop = "manor_foot", Count = 16, Company = 1 });
            ship.Men.Add(new() { Troop = UnitType.Spearrunner.Id, Count = 12, Company = 2 });
            ship.Men.Add(new() { Troop = UnitType.Bowman.Id, Count = 12, Company = 3 });
        }
        var c = Quiet(8, spec);
        c.NoVictory = true;
        Vessel a = c.Vessels[0], z = c.Vessels[1];
        c.OrderShip(a, SeaOrder.Board, z);
        for (int t = 0; t < 60 * 60 && !c.Linked(a, z); t++) c.Update(1 / 60f);
        c.NoAdmirals = false;
        var first = new List<Battle.DeckRole>();
        var crossed = new HashSet<Unit>();
        int bowsOver = 0;
        float shieldGap = 0, bowGap = 0;
        for (int t = 0; t < 14 * 60; t++)
        {
            c.Update(1 / 60f);
            foreach (var u in c.Units)
                if (u.Active && u.Team == 0 && u.Vessel == z && crossed.Add(u) && first.Count < 8) first.Add(Battle.RoleOf(u));
            bowsOver = Math.Max(bowsOver, c.Units.Count(u => u.Active && u.Vessel != null && u.Ammo > 0 && u.Vessel != (u.Team == 0 ? a : z)));
            if (t != 4 * 60) continue;
            float Gap(Battle.DeckRole role) => c.Units.Where(u => u.Active && u.Team == 1 && Battle.RoleOf(u) == role)
                .Average(u => c.Planks.Where(p => !p.Broken).Min(p => Vector2.Distance(u.Pos, p.A == z ? p.EndA : p.EndB)));
            (shieldGap, bowGap) = (Gap(Battle.DeckRole.Shield), Gap(Battle.DeckRole.Bow));
        }
        int shields = first.Count(r => r == Battle.DeckRole.Shield);
        Console.WriteLine($"  first over: {string.Join(" ", first)}; defenders from the boards: shields {shieldGap:0.0} m, bows {bowGap:0.0} m; bows over {bowsOver}");
        Check(first.Count == 8 && shields >= 6, $"the shields did not lead: {string.Join(" ", first)}");
        Check(shieldGap + 1 < bowGap, $"the defenders' bows stand as far forward as their shields: {bowGap:0.0} against {shieldGap:0.0} m");
        Check(bowsOver == 0, $"{bowsOver} bows left their own deck while the fight was open");

        // a broken man makes for the end of his own deck, away from them
        var (r, ra, rz) = SeaFight(1, 0, false);
        r.Planks.Clear();
        var man = r.Units.First(u => u.Team == 1 && u.Vessel == rz && !u.IsLeader);
        man.Pos = rz.World(Vector2.Zero);
        for (int t = 0; t < 4 * 60; t++) { man.Routing = true; r.Update(1 / 60f); }
        Check(man.Active && MathF.Abs(rz.Local(man.Pos).X) > rz.HalfLength * 0.6f, $"a broken man did not make for an end: {rz.Local(man.Pos)}");
    }

    /// Ships are heavy: a big one is slow to gather way, her swing carries on after the helm is let go, and a ram shoves
    /// and turns the ship it strikes.
    static void SeaWeight()
    {
        float Gather(string hull)
        {
            var b = Quiet(3, Duel(hull, "longship", 12, 12, 180), 1, 0);
            var v = b.Vessels[0];
            b.OrderShip(v, SeaOrder.Move, goal: v.Pos + v.Forward * 150);
            float top = b.TopSpeed(v, v.Forward, out _), t = 0;
            while (v.Speed < top * 0.6f && t < 60) { b.Update(1 / 60f); t += 1 / 60f; }
            return t;
        }
        float small = Gather("karve"), big = Gather("castled_cog");
        Console.WriteLine($"  to 6/10 of her speed: karve {small:0.0} s, castled cog {big:0.0} s");
        Check(big > small * 1.8f && big > 4, $"a great ship gathers way like a small one: {big:0.0} s against {small:0.0} s");

        var c = Quiet(3, Duel("cog", "longship", 12, 12, 180));
        var s = c.Vessels[0];
        c.OrderShip(s, SeaOrder.Move, goal: s.Pos + Vessel.Rotate(s.Forward, 1.5f) * 150);
        SailFor(c, 4);
        float swing = s.Turn, yaw = s.Yaw;
        c.OrderShip(s, SeaOrder.Hold);
        SailFor(c, 0.5f);
        Check(MathF.Abs(swing) > 0.03f && MathF.Abs(MathHelper.WrapAngle(s.Yaw - yaw)) > 0.01f, $"her swing stopped dead with the helm: {swing:0.000}");

        var r = Quiet(3, Duel("cog", "karve", 12, 12, 180));
        Vessel ram = r.Vessels[0], hit = r.Vessels[1];
        r.Carry(ram, new(-40, 0), 0);
        r.Carry(hit, new(8, 3), MathHelper.PiOver2);
        var was = hit.Pos;
        float faced = hit.Yaw;
        r.OrderShip(ram, SeaOrder.Hand);
        r.OrderShip(hit, SeaOrder.Hold);
        for (int t = 0; t < 8 * 60 && !r.SeaKnocks.Any(k => k.Kind == Battle.SeaKnockKind.Ram); t++) { ram.Speed = 9; r.Update(1 / 60f); }
        Check(r.SeaKnocks.Any(k => k.Kind == Battle.SeaKnockKind.Ram), "the ram never struck");
        ram.Speed = MathF.Min(ram.Speed, 9);
        r.OrderShip(ram, SeaOrder.Hold);
        SailFor(r, 3);
        Console.WriteLine($"  rammed karve shoved {Vector2.Distance(was, hit.Pos):0.0} m, swung {MathHelper.WrapAngle(hit.Yaw - faced):0.00}");
        Check(Vector2.Distance(was, hit.Pos) > 3, $"a cog's ram barely moved a karve: {Vector2.Distance(was, hit.Pos):0.0} m");
        Check(MathF.Abs(MathHelper.WrapAngle(hit.Yaw - faced)) > 0.03f, "a blow off the middle did not swing her");
    }

    /// Two hulls alongside are boarded along their length, not through one door.
    static void SeaSideBoards()
    {
        var b = Quiet(8, Duel("longship", "longship", 45, 30, 24));
        b.NoVictory = true;
        Vessel a = b.Vessels[0], z = b.Vessels[1];
        b.OrderShip(a, SeaOrder.Board, z);
        for (int t = 0; t < 60 * 60 && !b.Linked(a, z); t++) b.Update(1 / 60f);
        int boards = b.Planks.Count(p => !p.Broken);
        var used = new HashSet<Plank>();
        for (int t = 0; t < 30 * 60; t++)
        {
            b.Update(1 / 60f);
            if (t % 10 == 0)
                foreach (var u in b.Units)
                    if (u.Active && u.Team == 0 && b.Planks.FirstOrDefault(p => !p.Broken && p.Holds(u.Pos)) is { } on) used.Add(on);
        }
        Console.WriteLine($"  alongside: {boards} boards, boarders seen on {used.Count}");
        Check(boards >= 4, $"only {boards} boards between two longships alongside");
        Check(used.Count >= 3, $"the boarders queued at {used.Count} of {boards} boards");
    }

    static void SeaFleetsFinish()
    {
        int fought = 0;
        for (int seed = 1; seed <= 4; seed++)
        {
            var b = BalanceNaval.Fight(seed);
            while (b.Winner < 0) b.Update(1 / 60f);
            Check(b.Time <= Battle.SeaTimeLimit + 1, "a fleet fight ran past its limit");
            if (b.Units.Any(u => u.Dead)) fought++;
        }
        Check(fought >= 3, "the fleets never came to blows");
    }

    /// No ship of a quick sea fight starts with her timbers through a shore, mole or skerry.
    static void SeaFleetsStartClear()
    {
        foreach (var field in Enum.GetValues<SeaField>())
        {
            var cfg = QuickBattleConfig.FromPreset("SEA FIGHT", 3);
            cfg.Water = field;
            var (seed, us, them, options) = cfg.Build();
            var b = new Battle(seed, us, them, options);
            foreach (var v in b.Vessels) Check(b.BerthClear(v, v.Pos), $"{field}: {v.Name} starts fouled at {v.Pos}");
        }
    }
}

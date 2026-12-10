using Microsoft.Xna.Framework;

namespace Ironfield;

/// Contact combat (docs/pre-demo/CONTACT_COMBAT.md): what the weapon touches is what is hit.
static partial class SelfTest
{
    /// A weapon line through men's shapes: a high cut goes over a crouched man, a thrust past a shoulder misses, and the
    /// same fight gives the same blows.
    static void ContactLands()
    {
        var geo = WeaponGeo.Of("sword");
        var set = Strikes.One;
        var frame = new ManFrame(Vector3.Zero, MathHelper.PiOver2, 1); // faces +z
        bool Hits(AttackDir dir, ReadOnlySpan<Capsule> shapes) => Contact.Sweep(new Swung(frame, set.Swings[(int)dir], geo, 0), 0, 1, 0.3f, shapes, stackalloc int[shapes.Length], out _);
        Capsule Head(float x, float y, float z) => new(new(x, y, z), new(x, y, z), 0.13f, HitRegion.Head);
        Check(Hits(AttackDir.Right, new[] { Head(0, 1.45f, 1.2f) }), "a cut meets a head in its path");
        Check(!Hits(AttackDir.Right, new[] { Head(0, 0.9f, 1.2f) }), "a high cut passes over a crouched man");
        Check(Hits(AttackDir.Thrust, new[] { Head(-0.05f, 1.33f, 1.4f) }), "a thrust meets what is ahead of it");
        Check(!Hits(AttackDir.Thrust, new[] { Head(0.6f, 1.33f, 1.4f) }), "a thrust past the shoulder misses");

        string Fight()
        {
            var b = Battle.Empty(51, new BattleOptions { Contact = true });
            var a = b.AddSquad(0, Troops.Get("manor_foot"), 6, new(0, -3), 6, Vector2.UnitY);
            var d = b.AddSquad(1, Troops.Get("manor_foot"), 6, new(0, 3), 6, -Vector2.UnitY);
            (a.Order, a.Target, d.Order, d.Target) = (Order.Charge, d, Order.Charge, a);
            var log = new System.Text.StringBuilder();
            var hp = b.Units.Select(u => u.Hp).ToArray();
            for (int i = 0; i < 60 * 40 && b.Winner < 0; i++)
            {
                b.Update(1 / 60f);
                for (int k = 0; k < hp.Length; k++)
                    if (b.Units[k].Hp < hp[k]) log.Append($"{i} {k} {hp[k] - b.Units[k].Hp:0.0} {b.Units[k].StruckAt};");
                for (int k = 0; k < hp.Length; k++) hp[k] = b.Units[k].Hp;
            }
            return log.ToString();
        }
        string one = Fight();
        Check(one.Length > 0, "men at blows in a contact battle hurt each other");
        Check(one == Fight(), "the same fight gives the same contacts");
        var met = one.Split(';', StringSplitOptions.RemoveEmptyEntries).Select(x => x.Split(' ')[^1]).GroupBy(x => x).ToDictionary(g => g.Key, g => g.Count());
        Console.WriteLine($"  contact fight: {string.Join(", ", met.Select(m => $"{m.Key} {m.Value}"))}");
        Check(met.GetValueOrDefault("Torso") > 0 && met.GetValueOrDefault("Head") > 0, "blows land on the head and the body");
    }

    /// Arrows, lances, riders and beasts against their own shapes (CC8).
    static void ContactShapes()
    {
        var b = Battle.Empty(57, new BattleOptions { Contact = true });
        var foot = b.AddSquad(1, Troops.Get("manor_foot"), 1, new(0, 10), 1, -Vector2.UnitY).Units[0];
        var horse = b.AddSquad(1, Troops.All.First(t => t.Mount is { Deck: 0 } && !t.Wild), 1, new(10, 10), 1, -Vector2.UnitY).Units[0];
        (foot.Pos, horse.Pos, foot.Facing, horse.Facing, horse.Heading) = (new(0, 10), new(10, 10), -MathHelper.PiOver2, -MathHelper.PiOver2, -MathHelper.PiOver2);
        HitRegion? Shot(Unit t, float x, float h) => b.Touches(t, new(t.Pos.X + x, h, t.Pos.Y - 3), new(t.Pos.X + x, h, t.Pos.Y + 0.5f), 0.03f, out var part, out _) ? part : null;
        Check(Shot(foot, 0.05f, 1.66f) == HitRegion.Head, "an arrow at head height takes the head");
        Check(Shot(foot, 0.05f, 2.4f) == null && Shot(foot, 1.2f, 1.2f) == null, "an arrow over his head or past him misses");
        Check(Shot(foot, -0.28f, 1.02f) == HitRegion.Shield, "an arrow at the shield is caught by it");
        Check(Shot(foot, 0.12f, 0.4f) == HitRegion.Leg, "a low arrow takes the leg");
        Check(Shot(horse, 0, 1.05f) == HitRegion.Horse, "a low arrow at a rider takes the horse");
        Span<Capsule> parts = stackalloc Capsule[Battle.ShapesAMan];
        float top = 0;
        foreach (var c in parts[..b.ShapesOf(horse, parts, weapon: false)]) if (c.Region == HitRegion.Head) top = c.A.Y;
        Check(top > 2 && Shot(horse, 0, top) == HitRegion.Head, "a high one takes the rider's head, up in the saddle");
        var beast = b.AddSquad(1, Troops.All.First(t => t.Wild && t.Look.Beast && !t.Huge && !t.Flying && t.Mount == null), 1, new(20, 10), 1, -Vector2.UnitY).Units[0];
        Check(Shot(beast, 0, 0.7f) != null && Shot(beast, 0, 2.6f) == null, "a beast is met at its own height");
    }

    /// The weight of a blow (CC6): what every blow kind does to every coat, and what the point, the haft, a graze and a maul do.
    static void ContactWeight()
    {
        var man = Troops.Get("manor_foot");
        float armour = 8;
        var real = new Dictionary<(CoatKind, BlowKind), float>();
        foreach (var coat in Enum.GetValues<CoatKind>())
        {
            var row = new List<string>();
            foreach (var kind in Enum.GetValues<BlowKind>())
            {
                float r = real[(coat, kind)] = Battle.CoatSoak(coat, kind, 30, armour, 0);
                bool bled = Armour.Bleeds(coat, kind, r / 30);
                var outcome = Battle.OutcomeOf(new(1, 20, false), bled, false, false);
                row.Add($"{kind} {r:0.0} {outcome}");
            }
            Console.WriteLine($"  {coat}: {string.Join(", ", row)}");
        }
        bool Held(CoatKind c, BlowKind k) => !Armour.Bleeds(c, k, real[(c, k)] / 30);
        Check(Held(CoatKind.Plate, BlowKind.Cut), "a sword does not cut plate");
        Check(real[(CoatKind.Plate, BlowKind.Blunt)] > real[(CoatKind.Plate, BlowKind.Cut)] * 1.5f, "a mace hurts through plate");
        Check(real[(CoatKind.Mail, BlowKind.Pierce)] > real[(CoatKind.Mail, BlowKind.Cut)], "a point finds mail's weakness");
        Check(!Held(CoatKind.Cloth, BlowKind.Cut) && !Held(CoatKind.None, BlowKind.Pierce), "a bare or shirted man is cut");

        var tip = Battle.Weigh(11, 11, 0, 1, 1.4f, BlowKind.Cut);
        var haft = Battle.Weigh(3, 11, 0, 1, 1.4f, BlowKind.Cut);
        var graze = Battle.Weigh(11, 11, 0, 0.1f, 1.4f, BlowKind.Cut);
        var maul = Battle.Weigh(16, 16, 0, 1, 3, BlowKind.Blunt);
        var knife = Battle.Weigh(7, 7, 0, 1, 0.8f, BlowKind.Pierce);
        Check(tip.Weight is > 0.95f and < 1.25f && haft.Weight < tip.Weight * 0.75f, "the point bites and the haft does not");
        Check(graze.Glance && graze.Weight < tip.Weight * 0.5f && Battle.OutcomeOf(graze, true, false, true) == BlowOutcome.Glance, "a graze slides off");
        Check(Battle.Weigh(11, 11, 4, 1, 1.4f, BlowKind.Cut).Weight > tip.Weight, "two men closing hit harder");
        Check(Battle.Jolts(maul, man, 10) && !Battle.Jolts(knife, man, 10), "a maul staggers where a knife does not");
        Check(Battle.ShoveOf(maul, man) > 0.2f && Battle.ShoveOf(tip, man) == 0, "a maul drives a man back and a sword does not");
        Check(Battle.OutcomeOf(tip, true, true, false) == BlowOutcome.Through && Battle.OutcomeOf(tip, true, false, false) == BlowOutcome.Bite, "only a felling or heavy blow carries on");
    }

    /// Shields and blades stop what meets them and nothing else: which guards catch which blows (CC5).
    static void ContactBlocks()
    {
        var shielded = Troops.Get("men_at_arms");
        var open = Troops.Get("greatswords");
        var met = new Dictionary<string, HitRegion?>();
        foreach (var dir in Enum.GetValues<AttackDir>())
            foreach (var (name, type, guard) in new[] { ("shield up", shielded, (AttackDir?)Dirs.Mirror(dir)), ("shield ready", shielded, null), ("blade up", open, Dirs.Mirror(dir)), ("open", open, null) })
            {
                var b = Battle.Empty(53, new BattleOptions { Contact = true });
                var a = b.AddSquad(0, Troops.Get("men_at_arms"), 1, new(0, 0), 1, Vector2.UnitY).Units[0];
                var t = b.AddSquad(1, type, 1, new(0, 1.5f), 1, -Vector2.UnitY).Units[0];
                (a.Pos, t.Pos, a.Facing, t.Facing) = (new(0, 0), new(0, 1.5f), MathHelper.PiOver2, -MathHelper.PiOver2);
                (a.Swing, a.Action, a.Target) = (dir, UnitAction.Active, t);
                if (guard is { } g) (t.Action, t.GuardDir) = (UnitAction.Block, g);
                Span<Capsule> shapes = stackalloc Capsule[Battle.ShapesAMan];
                int n = b.ShapesOf(t, shapes, weapon: guard != null);
                met[$"{dir} {name}"] = Contact.Sweep(b.SwingOf(a), 0, 1, 0.3f, shapes[..n], stackalloc int[n], out var touch) ? touch.Region : null;
            }
        foreach (var dir in Enum.GetValues<AttackDir>())
            Console.WriteLine($"  {dir}: " + string.Join(", ", new[] { "shield up", "shield ready", "blade up", "open" }.Select(k => $"{k} -> {met[$"{dir} {k}"]?.ToString() ?? "miss"}")));
        foreach (var dir in Enum.GetValues<AttackDir>())
        {
            Check(met[$"{dir} shield up"] == HitRegion.Shield, $"a shield raised the right way catches a {dir} blow");
            if (dir is AttackDir.Overhead or AttackDir.Left)
                Check(met[$"{dir} shield ready"] != HitRegion.Shield, $"a shield not yet raised leaves a way in for a {dir} blow");
            Check(met[$"{dir} blade up"] == HitRegion.Weapon, $"a blade held the right way meets a {dir} blow");
            Check(met[$"{dir} open"] is not (null or HitRegion.Shield or HitRegion.Weapon), $"an unguarded man takes a {dir} blow");
        }
    }

    /// How far each way of holding a weapon reaches with its swings, against the reach its troop is rated for.
    static void ContactReach()
    {
        var poor = new List<string>();
        var foot = Troops.All.Where(t => !t.Wild && t.Mount == null && t.Ammo == 0 && t.Class != UnitClass.Caster && !t.Leader);
        Span<Capsule> shapes = stackalloc Capsule[Battle.ShapesAMan];
        Span<int> owners = stackalloc int[Battle.ShapesAMan];
        foreach (var type in foot.GroupBy(t => t.Look.Weapon).Select(g => g.First()))
        {
            string id = type.Id;
            var line = new System.Text.StringBuilder();
            foreach (var dir in Enum.GetValues<AttackDir>())
            {
                float near = 99, far = 0;
                for (float dist = 0.8f; dist <= 4.5f; dist += 0.05f)
                {
                    var b = Battle.Empty(52, new BattleOptions { Contact = true });
                    var a = b.AddSquad(0, type, 1, new(0, 0), 1, Vector2.UnitY).Units[0];
                    var t = b.AddSquad(1, Troops.Get("manor_foot"), 1, new(0, dist), 1, -Vector2.UnitY).Units[0];
                    (a.Pos, t.Pos) = (new(0, 0), new(0, dist));
                    (a.Facing, t.Facing) = (MathHelper.PiOver2, -MathHelper.PiOver2);
                    (a.Swing, a.Action, a.Target) = (dir, UnitAction.Active, t);
                    int n = b.ShapesOf(t, shapes, guards: false);
                    if (!Contact.Sweep(b.SwingOf(a), 0, 1, 0.3f, shapes[..n], owners[..n], out _)) continue;
                    (near, far) = (MathF.Min(near, dist), MathF.Max(far, dist));
                }
                line.Append($"  {dir} {near:0.00}-{far:0.00}");
                if (far < type.Reach - 0.2f || near > MathF.Max(1f, type.Reach * 0.65f)) poor.Add($"{id} {dir} {near:0.00}-{far:0.00} of {type.Reach:0.0}");
            }
            var w = Weapons.Of(type.Look.Weapon);
            Console.WriteLine($"  reach {id} {type.Look.Weapon} ({type.Reach:0.0} m, {Battle.ContactTimeOf(new Unit { Type = type }):0.00} s):{line}");
        }
        Check(poor.Count == 0, "swings that fall short or pass over: " + string.Join("; ", poor));
    }
}

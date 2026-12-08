using Microsoft.Xna.Framework;

namespace Ironfield;

/// A spell or ability on its way (docs/archive/COMPANIONS_MAGIC.md E3): it fires at `FireAt` on the spot it glowed on, if its
/// caster still stands. The screen draws the glow (BattleScreen.Draw).
public sealed class Cast
{
    public AbilityDef A = null!;
    public Squad By = null!;
    public bool Hero;
    public Vector2 At;
    public Unit? On;
    public float Started, FireAt, Power;
}

/// A patch of ground under a spell (mist, smoke, a ward, a storm, burning ground) until `Until`.
public sealed class Field
{
    public AbilityDef A = null!;
    public EffectDef? Effect;
    public int Team;
    public Unit By = null!;
    public Vector2 Pos;
    public float Radius, Until, Power, Dps, Started;
}

/// Battle: casters and their spells (docs/archive/COMPANIONS_MAGIC.md E1-E5, B3). A company with spells (mage troops, or a
/// companion's abilities) thinks every 0.5 s: Will comes back, and the first spell that is ready, affordable and whose
/// rule finds a target starts a cast. Nobody presses a button: the player steers casters by where he puts them.
public partial class Battle
{
    public readonly List<Cast> Casts = new();
    public readonly List<Field> Fields = new();
    /// Where Heave split the ground, and where Gale still blows (it carries arrows with it).
    readonly List<(Vector2 At, float Radius, int Team)> broken = new();
    readonly List<(Vector2 At, float Radius, Vector2 Dir, float Until)> gusts = new();
    public const float GustTime = 6, GustForce = 30, FireCreep = 0.5f;
    /// The day's wind, from the seed, taking nothing from the battle's dice.
    public Vector2 WindDir { get; private set; }

    void Blown(Projectile p, float dt)
    {
        foreach (var g in gusts)
            if (Time < g.Until && Vector2.DistanceSquared(new Vector2(p.Pos.X, p.Pos.Z), g.At) < g.Radius * g.Radius)
                p.Vel += new Vector3(g.Dir.X, 0, g.Dir.Y) * (GustForce * dt);
    }
    /// Some company on the field can cast (set in AddSquad): without one, nothing here runs.
    bool anyCaster;
    /// Omen the player's side raised with craft this battle (handed to the campaign, C2).
    public float OmenRaised;
    /// Black spells the player's side cast this battle: the land pays, and holy realms hear of it.
    public int BlackCasts;
    /// Workings cast by either side, black ones twice: what the land pays (Campaign.DrainBindings).
    public int Workings;

    /// The company's spells: its casters' (the best tier's list), or its hero's abilities.
    void LearnSpells(Squad s, Company? company)
    {
        var ids = new List<(string id, bool hero)>();
        var best = s.Units.Where(u => u.Type.Spells.Length > 0).OrderByDescending(u => u.Type.Tier).FirstOrDefault();
        var book = company?.Spells is { Length: > 0 } prepared ? prepared.Where(Abilities.Has).ToArray() : best?.Type.Spells; // the spells you prepared (MA4)
        if (best != null && book != null) ids.AddRange(book.OrderByDescending(id => Abilities.Get(id).Great).Select(id => (id, false))); // a great working when it is time, before the rest
        s.CasterStart = s.Units.Count(u => u.Type.Spells.Length > 0);
        s.MasterRank = company?.MasterRank ?? 0;
        s.Will = s.CasterStart == 0 ? WillCap(s) : WillCap(s) * CircleShare(s, s.CasterStart, 0.6f, 0);
        if (company?.Leaderless == true) s.GreatDone = true; // no great working without a master
        if (company is { HeroGifts.Length: > 0 } && s.Units.Any(u => u.Hero)) ids.AddRange(company.HeroGifts.Where(Abilities.Has).Select(id => (id, true)));
        if (ids.Count == 0) return;
        s.Spells = ids.Select(x => Abilities.Get(x.id)).ToArray();
        s.ByHero = ids.Select(x => x.hero).ToArray();
        s.SpellReady = s.Spells.Select(a => 3 + rng.NextSingle() * 4).ToArray(); // nobody casts in the first moments
        s.HeroLevel = company?.HeroLevel ?? 0;
        anyCaster = anyAura = true;
    }

    static bool IsCaster(Unit u) => u.Type.Spells.Length > 0;

    /// A circle's full Will: 100, and 10 more for each rank of its master (MA4).
    float WillCap(Squad s) => (100 + 10 * s.MasterRank) * (s.Team == 0 && Has("deep_circle") ? 1.25f : 1);
    /// What a spell costs this company: a master of rank 3 works the great working for 15 less.
    static float WillCost(Squad s, AbilityDef a) => a.Will - (a.Great && s.MasterRank >= 3 ? 15 : 0);
    public static bool CasterCompany(Squad s) => s.Units.Count > 0 && s.Units[0].Type.Class == UnitClass.Caster;

    /// What a circle is worth by its mages still standing: one `alone`, each more adding up to the full three. Creatures that
    /// cast keep the old rule, the share of their number left.
    static float CircleShare(Squad s, int alive, float alone, float oldFloor) => s.Units.Count > 0 && s.Units[0].Type.Wild
        ? oldFloor + (1 - oldFloor) * alive / (float)Math.Max(1, s.CasterStart)
        : alive == 0 ? 0 : alone + (1 - alone) * (Math.Min(alive, Rules.MaxMages) - 1) / (Rules.MaxMages - 1);

    /// How strong a company's spells land: a caster's tier (0.6 at II, 1 at IV, 1.4 at VI) and how many mages still stand
    /// (`CircleShare`); a hero's by his level.
    float SpellPower(Squad s, bool hero)
    {
        if (hero) return 1 + 0.05f * s.HeroLevel;
        int tier = 0, alive = 0;
        foreach (var u in s.Units) if (u.Active && !u.Routing && IsCaster(u)) { alive++; tier = Math.Max(tier, u.Type.Tier); }
        return alive == 0 ? 0 : (0.6f + 0.2f * (tier - 2)) * CircleShare(s, alive, 0.7f, 0.5f);
    }

    /// The caster who speaks for the company now: its hero for his abilities, else its best standing caster.
    Unit? Speaker(Squad s, bool hero) => hero ? s.Units.FirstOrDefault(u => u.Hero && u.Active)
        : s.Units.Where(u => u.Active && !u.Routing && IsCaster(u)).OrderByDescending(u => u.Type.Tier).ThenBy(u => u.Index).FirstOrDefault();

    Cast AddCast(Cast c) { Casts.Add(c); return c; }

    /// The men who gather a cast raise their staffs for it (drawing only, Puppet.PoseOf).
    void MarkCast(Cast c)
    {
        foreach (var u in c.By.Units)
            if (u.Active && (c.Hero ? u.Hero : IsCaster(u))) { u.CastStart = c.Started; u.CastFire = c.FireAt; u.CastAim = c.At; }
    }

    void UpdateAbilities(float dt)
    {
        if (!anyCaster && Casts.Count == 0 && Fields.Count == 0) return;
        TideTick(dt);
        for (int i = 0; i < Squads.Count; i++)
            if (Squads[i].Spells.Length > 0 && (tick + i * 7) % 30 == 0) ThinkSpells(Squads[i], 0.5f);
        for (int i = Casts.Count - 1; i >= 0; i--)
        {
            if (i >= Casts.Count) continue; // a working fired before may have unwoven others (Unweave)
            if (Time >= Casts[i].FireAt) { var c = Casts[i]; Casts.RemoveAt(i); Fire(c); }
        }
        if (tick % 30 == 0) UpdateFields(0.5f);
    }

    /// Will comes back (twice as fast standing), then one cast if a spell is ready and its rule finds a target.
    void ThinkSpells(Squad s, float dt)
    {
        int casters = 0, tier = 0;
        bool still = true;
        foreach (var u in s.Units)
            if (u.Active && !u.Routing && IsCaster(u)) { casters++; tier = Math.Max(tier, u.Type.Tier); if (u.Vel.LengthSquared() > 1) still = false; }
        float cap = s.CasterStart == 0 || casters == 0 ? 0 : WillCap(s) * CircleShare(s, casters, 0.6f, 0); // it is the men who cast
        s.Will = MathF.Min(cap, s.Will + (0.5f + 0.5f * Math.Max(0, tier - 2)) * (still ? 2 : 1) * dt);
        if (Casts.Any(c => c.By == s)) return;
        bool engaged = casters > 0 && s.Units.Any(u => u.Active && IsCaster(u) && u.EnemyDist < 3); // a mage with a blade at him cannot work
        if (s.CastSpell >= 0 && OrderedCast(s, casters, engaged)) return;
        if (s.HoldSpells) return; // they keep their Will for your word
        for (int i = 0; i < s.Spells.Length; i++)
        {
            var a = s.Spells[i];
            bool hero = s.ByHero[i];
            if (Time < s.SpellReady[i] || (a.Great && s.GreatDone)) continue;
            if (hero ? Speaker(s, true) == null : casters == 0 || engaged || s.Will < WillCost(s, a) || s.Will < 20) continue; // under 20 Will a company is drained
            if (!hero && !TideHolds(a, WillCost(s, a), s) && !(a.Great && s.Will >= WillCost(s, a) * 2)) continue; // the Tide is low: wait, but a great working may overreach (BattleTide.cs)
            if (Target(s, a, out var at, out var on) is false) continue;
            float power = SpellPower(s, hero);
            if (power <= 0) continue;
            if (!hero && !PayForCast(s, a, WillCost(s, a), a.Great)) continue;
            s.SpellReady[i] = Time + a.Cooldown;
            if (a.Great) s.GreatDone = true;
            MarkCast(AddCast(new Cast { A = a, By = s, Hero = hero, At = at, On = on, Started = Time, FireAt = Time + a.Warn, Power = power }));
            Begun(s, a, at, Speaker(s, hero)?.Pos ?? s.Center);
            if (a.Great) Log(s.Team == 0 ? $"Your {s.Name} call down {a.Name}!" : $"The enemy's casters call down {a.Name}!");
            Sound(hero ? Cue.Shout : Cue.Spell, Speaker(s, hero)?.Pos ?? s.Center);
            return;
        }
    }

    /// A cast has started: the screen's picture of the spell begins with it, and the land and the Omen are charged.
    void Begun(Squad s, AbilityDef a, Vector2 at, Vector2 from)
    {
        if (a.School == "") Flash("cast", from, 1, s.Team, a.Tradition);
        else Flash("begin:" + a.Id, at, a.Radius, s.Team, a.Tradition, from - at);
        if (a.School != "") Workings += a.School == "black" ? 2 : 1; // either side drinks the same land
        if (s.Team != 0) return;
        if (a.Tradition == "craft") OmenRaised += a.Omen;
        if (a.School == "black") BlackCasts++;
    }

    // ---- casts you order (docs/archive/MAGIC_AURA.md 3.1) ----

    /// An ordered cast costs this much more Will (they break their rhythm for you), and the order lapses after this long.
    public const float OrderedWill = 5, OrderLasts = 30;

    /// The ordered spell i would have to overreach for (the spell fan's warning).
    public bool WouldOverreach(Squad s, int i) => i >= 0 && i < s.Spells.Length && !s.ByHero[i] && !TideHolds(s.Spells[i], WillCost(s, s.Spells[i]) + OrderedWill, s);

    /// Why the company cannot cast spell i now, or null (the HUD's spell fan; the spot is not known yet).
    public string? CannotCast(Squad s, int i)
    {
        if (i < 0 || i >= s.Spells.Length) return "NO SUCH SPELL";
        var a = s.Spells[i];
        bool hero = s.ByHero[i];
        if (Speaker(s, hero) == null) return hero ? "HE IS DOWN" : "THE CASTERS ARE DOWN";
        if (a.Great && s.GreatDone) return "SPENT";
        if (Time < s.SpellReady[i]) return $"IN {s.SpellReady[i] - Time:0}";
        if (!hero && (s.Will < WillCost(s, a) + OrderedWill || s.Will < 20)) return "NO WILL";
        if (!hero && !TideHolds(a, WillCost(s, a) + OrderedWill, s) && s.Will < (WillCost(s, a) + OrderedWill) * 2) return "NO TIDE";
        return null;
    }

    /// Cast the spell you ordered: walk into range, wait for it to be ready, then cast on your spot. True while the order
    /// stands (nothing else is cast meanwhile); false once it is given up.
    bool OrderedCast(Squad s, int casters, bool engaged)
    {
        int i = s.CastSpell;
        if (i >= s.Spells.Length || Time - s.CastSince > OrderLasts) { DropCast(s, "the working could not be done"); return false; }
        var a = s.Spells[i];
        bool hero = s.ByHero[i];
        if (a.Great && s.GreatDone) { DropCast(s, "that working is spent"); return false; }
        var me = Speaker(s, hero);
        if (me == null || Time < s.SpellReady[i]) return true;
        if (!hero && (casters == 0 || engaged || s.Will < WillCost(s, a) + OrderedWill || s.Will < 20)) return true;
        if (!hero && !TideHolds(a, WillCost(s, a) + OrderedWill, s) && s.Will < (WillCost(s, a) + OrderedWill) * 2) return true; // wait for the Tide, or the Will to overreach
        var at = a.Self ? s.Center : s.CastAt;
        if (!a.Self && Vector2.Distance(me.Pos, at) > a.Range)
        {
            float gap = Vector2.Distance(s.Anchor, at);
            if (gap > a.Range * 0.9f && !Engaged(s)) s.Shift(at, gap - a.Range * 0.8f); // close in once; the anchor then stays
            return true;
        }
        if (a.Needs != "" && !(a.Needs == "dry" ? Dry(at) : Raining(at))) { DropCast(s, a.Needs == "dry" ? $"{a.Name} needs dry ground" : $"{a.Name} needs rain"); return false; }
        Unit? on = null;
        if (a.When == "officer" || a.Kind == "officer")
        {
            on = Units.Where(u => u.Active && u.Team != s.Team && (u.Sergeant || u.Hero || u.IsLeader) && Vector2.DistanceSquared(u.Pos, at) < 64)
                .OrderBy(u => Vector2.DistanceSquared(u.Pos, at)).ThenBy(u => u.Index).FirstOrDefault();
            if (on == null) { DropCast(s, "no officer there"); return false; }
            at = on.Pos;
        }
        float power = SpellPower(s, hero);
        if (power <= 0) return true;
        if (!hero && !PayForCast(s, a, WillCost(s, a) + OrderedWill, true)) return true; // your word: they overreach if they must
        s.SpellReady[i] = Time + a.Cooldown;
        if (a.Great) s.GreatDone = true;
        s.CastSpell = -1;
        MarkCast(AddCast(new Cast { A = a, By = s, Hero = hero, At = at, On = on, Started = Time, FireAt = Time + a.Warn, Power = power }));
        Begun(s, a, at, me.Pos);
        if (s.Team == 0) Log($"{s.Name}: {a.Name}!");
        Sound(hero ? Cue.Shout : Cue.Spell, me.Pos);
        return true;
    }

    void DropCast(Squad s, string why)
    {
        s.CastSpell = -1;
        if (s.Team == 0) Log($"{s.Name}: {why}.");
    }

    // ---- the rules (`when`) ----

    bool Target(Squad s, AbilityDef a, out Vector2 at, out Unit? on)
    {
        at = s.Center;
        on = null;
        var me = Speaker(s, false) ?? Speaker(s, true);
        var from = me?.Pos ?? s.Center;
        float range = a.Range;
        Squad? pick = null;
        switch (a.When)
        {
            case "self":
                if (!(Engaged(s) || s.Units.Any(u => u.Hero && u.Active && u.EnemyDist < 4))) return false;
                pick = s;
                break;
            case "closing":
                pick = Own(s, from, range, o => !Carries(o, a) && FoeGap(o) < 30);
                break;
            case "fighting":
                pick = Own(s, from, range, o => !Carries(o, a) && Engaged(o));
                break;
            case "wavering":
                pick = Own(s, from, range, o => !Carries(o, a) && AvgMorale(o) < 45);
                break;
            case "hurt":
                pick = Own(s, from, range, o => o.Units.Count(u => u.Active && u.Hp < u.Type.MaxHp * 0.6f) >= 3 || (a.Kind == "mend" && o.Units.Count(u => Mendable(u, s.Team)) >= 3));
                break;
            case "archers":
                if (a.Kind == "buff") pick = Own(s, from, range, o => !Carries(o, a) && o.Units[0].Type.Ammo > 0 && o.Units.Any(u => u.Active && u.Ammo > 0) && FoeGap(o) < o.Units[0].Type.Range);
                else pick = Foe(s, from, range, e => e.Units[0].Type.Ammo > 0 && !Carries(e, a));
                break;
            case "shot":
                pick = Own(s, from, range, o => !Covered(o, a) && Squads.Any(e => e.Team != s.Team && e.Alive > 0 && e.Units[0].Type.Ammo > 0
                    && Time - e.LooseAt < 3 && Vector2.Distance(e.Center, o.Center) < e.Units[0].Type.Range + o.Radius));
                if (a.Kind == "field" && a.Tag == "undead" && pick == null)
                    pick = Own(s, from, range, o => !Covered(o, a) && Squads.Any(e => e.Team != s.Team && e.Alive > 0 && Hates("undead", e.Units[0].Type) && Vector2.Distance(e.Center, o.Center) < 25));
                break;
            case "massed":
                pick = Foe(s, from, range, e => e.Alive >= 5 && !Carries(e, a) && (a.On != "all" || a.Kind == "attack" || !OwnNear(s.Team, e.Center, a.Radius + 3)) && Ready(e, a));
                break;
            case "foes":
                pick = Foe(s, from, range, e => !Carries(e, a));
                break;
            case "horse":
                pick = Foe(s, from, range, e => e.Cavalry && e.Units.Any(u => u.Active && u.Speed > 4));
                break;
            case "undead":
                pick = Foe(s, from, range, e => Hates("undead", e.Units[0].Type));
                break;
            case "officer":
                on = Units.Where(u => u.Active && u.Team != s.Team && (u.Sergeant || u.Hero || u.IsLeader) && Vector2.DistanceSquared(u.Pos, from) < range * range)
                    .OrderBy(u => Vector2.DistanceSquared(u.Pos, from)).ThenBy(u => u.Index).FirstOrDefault();
                if (on == null || (a.Kind == "debuff" && on.Squad != null && Carries(on.Squad, a))) return false;
                at = on.Pos;
                return true;
            case "routing":
                if (!Units.Any(u => u.Active && u.Routing && u.Team == s.Team && u.Routs <= 1 && Vector2.DistanceSquared(u.Pos, from) < a.Radius * a.Radius)) return false;
                at = from;
                return true;
            case "corpses":
                foreach (var c in Units)
                    if (Corpse(c) && Vector2.DistanceSquared(c.Pos, from) < range * range && Units.Count(o => Corpse(o) && Vector2.DistanceSquared(o.Pos, c.Pos) < a.Radius * a.Radius) >= 3)
                    { at = c.Pos; return true; }
                return false;
            case "casting": // the counterspell (AR4): an enemy working being gathered within range
                if (Casts.Where(c => c.By.Team != s.Team && c.FireAt > Time + a.Warn && !c.Hero && Vector2.Distance(c.By.Center, from) < range)
                        .OrderBy(c => c.FireAt).FirstOrDefault() is not Cast foeCast) return false;
                at = foeCast.By.Center;
                return true;
            case "losing":
                if (!Losing(s.Team)) return false;
                if (a.Kind is "rally" or "buff") { at = centroid[s.Team]; return true; }
                pick = Foe(s, from, range, e => e.Alive >= 6 && !OwnNear(s.Team, e.Center, a.Radius + 3) && Ready(e, a));
                break;
        }
        if (pick == null) return false;
        at = pick.Center;
        return true;
    }

    /// The nearest company of the caster's side within range that meets the rule (the caster's own counts).
    Squad? Own(Squad s, Vector2 from, float range, Func<Squad, bool> ok)
    {
        Squad? best = null;
        float bd = range * range;
        foreach (var o in Squads)
        {
            if (o.Team != s.Team || o.Alive == 0) continue;
            float d = Vector2.DistanceSquared(o.Center, from);
            if (d <= bd && ok(o)) { bd = d; best = o; }
        }
        return best;
    }

    /// The fullest enemy company within range that meets the rule (most men under the glow).
    Squad? Foe(Squad s, Vector2 from, float range, Func<Squad, bool> ok)
    {
        Squad? best = null;
        int most = 0;
        foreach (var e in Squads)
        {
            if (e.Team == s.Team || e.Alive == 0 || Vector2.DistanceSquared(e.Center, from) > range * range || !ok(e)) continue;
            if (e.Alive > most) { most = e.Alive; best = e; }
        }
        return best;
    }

    /// Gap from a company's centre to the nearest enemy company's edge.
    float FoeGap(Squad s)
    {
        float best = float.MaxValue;
        foreach (var e in Squads)
            if (e.Team != s.Team && e.Alive > 0) best = MathF.Min(best, Vector2.Distance(e.Center, s.Center) - e.Radius - s.Radius);
        return best;
    }

    bool Engaged(Squad s) => s.Alive > 0 && FoeGap(s) < 3;
    bool Carries(Squad s, AbilityDef a) => a.Effect != "" && s.Timed.Any(t => t.Effect.Id == a.Effect && t.Until > Time + 2);
    bool Covered(Squad s, AbilityDef a) => Fields.Any(f => f.A == a && f.Team == s.Team && Vector2.Distance(f.Pos, s.Center) < f.Radius);
    bool OwnNear(int team, Vector2 p, float r) => Squads.Any(o => o.Team == team && o.Alive > 0 && Vector2.Distance(o.Center, p) < r + o.Radius);

    /// The side is losing: fewer men standing than the foe by a sixth, or two companies of it wavering.
    bool Losing(int team)
    {
        int mine = 0, theirs = 0, wavering = 0;
        foreach (var o in Squads)
        {
            if (o.Team == team) { mine += o.Alive; if (o.Alive > 0 && AvgMorale(o) < 40) wavering++; }
            else theirs += o.Alive;
        }
        return mine < theirs * 0.85f || wavering >= 2;
    }

    /// Ground and weather allow it here: fire needs dry burnable ground and no rain.
    bool Ready(Squad e, AbilityDef a) => a.Needs switch
    {
        "dry" => Dry(e.Center),
        "rain" => Raining(e.Center),
        _ => true,
    };

    internal bool Dry(Vector2 p) => Weather.Rain < 0.3f && Terrain.GroundAt(p) is GroundKind.Grass or GroundKind.Crops or GroundKind.Scrub or GroundKind.Wood or GroundKind.DenseWood or GroundKind.Stony;
    bool Raining(Vector2 p) => Weather.Rain >= 0.3f;

    // ---- what a cast does when it lands ----

    void Fire(Cast c)
    {
        var a = c.A;
        var by = Speaker(c.By, c.Hero);
        if (by == null) { Flash("fizzle", c.At, a.Radius, c.By.Team); return; } // the caster fell: the working dies with him
        if (a.Needs != "" && !(a.Needs == "dry" ? Dry(c.At) : Raining(c.At))) { Flash("fizzle", c.At, a.Radius, c.By.Team); return; }
        int team = c.By.Team;
        if (a.Kind is "attack" or "bolt" or "debuff" or "frenzy" or "leech" && Warded(c.At, team)) { Flash("fizzle", c.At, a.Radius, team); Flash("broken", c.At, a.Radius, team, a.Tradition); Sound(Cue.WardShatter, c.At); return; } // a ward breaks the working (MA8)
        if (a.School == "") Flash("spell:" + a.Kind, c.At, a.Radius, team, a.Tradition);
        if (a.Great) Wonder(team == 0 ? a.Name + " was worked for us." : "The foe worked " + a.Name + ".");
        if (a.School == "white") Sound(Cue.Holy, c.At);
        else if (a.School == "black") Sound(a.Id == "raise" ? Cue.CastNecro : Cue.CastHex, c.At);
        else if (a.Id == "lightning") Sound(Cue.Thunder, c.At);
        else if (a.School == "wild") Sound(Cue.CastGaldr, c.At);
        if (a.Effect == "burning") Sound(Cue.Flame, c.At);
        switch (a.Kind)
        {
            case "unweave": Unweave(c, team); break;
            case "buff":
                if (a.Self) AddTimed(c.By, a, c.Power);
                else foreach (var o in Squads) if (o.Team == team && o.Alive > 0 && Vector2.Distance(o.Center, c.At) < a.Radius + o.Radius) AddTimed(o, a, c.Power);
                FeedOnBuff(a, a.Self ? c.By.Center : c.At, team);
                break;
            case "debuff":
                foreach (var e in Squads) if (e.Team != team && e.Alive > 0 && Vector2.Distance(e.Center, c.At) < a.Radius + e.Radius && !InLight(e)) AddTimed(e, a, c.Power); // not in a Transcendent's light (MA7)
                CurseCaptain(a, c.At, team);
                break;
            case "field":
                AddField(a, a.Effect, team, by, c.At, a.Radius, a.Duration, c.Power, a.Dps);
                if (a.Damage > 0) Strike(by, a, c.At, team, c.Power); // a wall of fire hits as it arrives
                break;
            case "attack":
                Strike(by, a, c.At, team, c.Power);
                if (a.Burn > 0) AddField(a, "burning", team, by, c.At, a.Radius, a.Burn, c.Power, a.Dps);
                else if (a.Effect != "") AddField(a, a.Effect, team, by, c.At, a.Radius, a.Duration, c.Power, 0);
                Sound(Cue.Impact, c.At);
                break;
            case "bolt":
                // Lightning finds the tallest: a rider, then an officer, then the man nearest the glow.
                var bolt = Near(c.At, a.Radius + 0.5f, nearKill).Where(t => t.Active && t.Team != team && Vector2.DistanceSquared(t.Pos, c.At) < a.Radius * a.Radius)
                    .OrderByDescending(t => t.Mounted).ThenByDescending(t => t.Sergeant || t.Hero || t.IsLeader).ThenBy(t => Vector2.DistanceSquared(t.Pos, c.At)).ThenBy(t => t.Index).FirstOrDefault();
                if (bolt != null) { Blast(by, bolt, a, c.Power); if (bolt.Mounted) HitHorse(bolt, a.Damage * c.Power * 0.5f, by); }
                Flash("bolt", bolt?.Pos ?? c.At, 1, team, a.Tradition);
                Sound(Cue.Thunder, c.At);
                break;
            case "heal":
                foreach (var u in Units)
                    if (u.Active && u.Team == team && Vector2.DistanceSquared(u.Pos, c.At) < a.Radius * a.Radius) u.Hp = MathF.Min(u.Type.MaxHp, u.Hp + a.Heal * c.Power);
                break;
            case "rally":
                foreach (var u in Units)
                    if (u.Active && u.Team == team && u.Routing && (a.Great || u.Routs <= 1) && Vector2.DistanceSquared(u.Pos, c.At) < a.Radius * a.Radius)
                    { u.Routing = false; u.Morale = MathF.Max(u.Morale, RallyAt + 12); }
                if (a.Effect != "") foreach (var o in Squads) if (o.Team == team && o.Units.Count > 0 && Vector2.Distance(o.Center, c.At) < a.Radius + o.Radius) AddTimed(o, a, c.Power);
                FeedOnBuff(a, c.At, team);
                if (team == 0 && c.Hero) Log($"{c.By.Name}: \"Rally to me!\"");
                break;
            case "mend": MendMen(a, c.At, team, c.Power); break;
            case "frenzy": Madden(a, c.At, team, c.Power); break;
            case "leech": Drink(a, by, c.At, team, c.Power); break;
            case "raise": RaiseAt(a, by, c.At, c.Power); break;
            case "officer":
                if (c.On is not { Active: true } foe || Vector2.Distance(foe.Pos, by.Pos) > a.Range + 5) return;
                Damage(by, foe, a.Damage * c.Power, a.Shock);
                if (foe.Dead && foe.Squad != null) foreach (var u in foe.Squad.Units) if (u.Active) u.Morale -= a.Shock;
                if (team == 0 && foe.Dead) Log($"{c.By.Name}'s champion cuts down an enemy officer!");
                break;
        }
        Buffet(a, c.At, by.Pos, team, c.Power);
        if (a.Id == "heave") broken.Add((c.At, a.Radius, team)); // a split in the earth stays: no horse charges over it
        if (a.Id == "gale") gusts.Add((c.At, a.Radius * 2, Vector2.Normalize(c.At - by.Pos + new Vector2(0, 0.001f)), Time + GustTime));
        if (a.Id == "rot") Crumble(a, c.At, team);
    }

    /// An attack spell's blow on one man: through his armour as a blade would, harder on its tag (the dead, for Smite).
    /// What a tagged working bites: its breed, and for holy fire on the dead also the Underlain and theirs.
    static bool Hates(string tag, UnitType t) => t.Breed == tag || tag == "undead" && t.Breed is "sallow" or "sodling" or "harrock" or "whinner" or "gorm" or "grubber";

    /// A spell's blow on the nearest `MaxHit` foes under it.
    void Strike(Unit by, AbilityDef a, Vector2 at, int team, float power)
    {
        foreach (var t in Near(at, a.Radius + 0.5f, nearKill).Where(t => t.Active && t.Team != team && Vector2.DistanceSquared(t.Pos, at) < a.Radius * a.Radius)
                     .OrderBy(t => Vector2.DistanceSquared(t.Pos, at)).ThenBy(t => t.Index).Take(a.MaxHit).ToList())
            Blast(by, t, a, power);
    }

    void Blast(Unit by, Unit t, AbilityDef a, float power)
    {
        float dmg = a.Damage * power * (a.Tag != "" && Hates(a.Tag, t.Type) ? a.VsTag : 1);
        Damage(by, t, Defied(t, dmg), a.Shock);
    }

    /// A timed effect on a company, refreshed if it already carries it; its totals change at once.
    internal void AddTimed(Squad s, AbilityDef a, float power)
    {
        if (a.Effect == "") return;
        var e = Effects.Get(a.Effect);
        s.Timed.RemoveAll(t => t.Effect == e);
        s.Timed.Add(new TimedEffect(e, MathF.Min(power, 1.5f), Time + a.Duration, a.Id));
        anyAura = true;
        RefreshMods(s);
    }

    internal void AddField(AbilityDef a, string effect, int team, Unit by, Vector2 at, float radius, float duration, float power, float dps)
    {
        Fields.Add(new Field { A = a, Effect = effect == "" ? null : Effects.Get(effect), Team = team, By = by, Pos = at, Radius = radius, Until = Time + duration, Power = power, Dps = dps, Started = Time });
        anyAura = true;
        foreach (var s in Squads) if (Vector2.Distance(s.Center, at) < radius + s.Radius) RefreshMods(s);
    }

    /// Fields end, and burn the men in them (a tagged field burns only its tag: a ward, the dead).
    void UpdateFields(float dt)
    {
        foreach (var (at, r, team) in broken)
            foreach (var u in Near(at, r + 0.5f, nearKill))
                if (u.Team != team && Vector2.DistanceSquared(u.Pos, at) < r * r) u.Charging = false;
        for (int i = Fields.Count - 1; i >= 0; i--)
        {
            var f = Fields[i];
            if (Time >= f.Until) { Fields.RemoveAt(i); continue; }
            if (f.A.Id == "fire") f.Pos += WindDir * FireCreep * dt; // the front runs before the wind
            if (f.Effect?.Id == "mire")
                foreach (var u in Near(f.Pos, f.Radius + 0.5f, nearKill))
                    if (u.Team != f.Team && Vector2.DistanceSquared(u.Pos, f.Pos) < f.Radius * f.Radius) u.Charging = false; // a charge founders
            if (f.Dps <= 0) continue;
            foreach (var u in Near(f.Pos, f.Radius + 0.5f, nearKill).ToList())
            {
                if (!u.Active || Vector2.DistanceSquared(u.Pos, f.Pos) > f.Radius * f.Radius) continue;
                if (f.A.Tag != "" ? !Hates(f.A.Tag, u.Type) || u.Team == f.Team : f.A.On == "foes" && u.Team == f.Team) continue;
                if (f.A.Push > 0) Shove(u, f.Pos, f.A.Push); // men run from the flames
                u.Hp -= Defied(u, f.A.Id == "fire" ? FireOn(u, f.Dps * f.Power * dt) : f.Dps * f.Power * dt);
                if (f.A.Id == "fire") Burned(u);
                u.HurtAt = Time;
                u.Morale -= f.Dps * 0.2f * dt;
                if (u.Hp <= 0) Kill(u, f.By);
            }
        }
    }

    /// The fields over a company (its centre inside, to whom the field speaks).
    Mods FieldsOn(Squad s)
    {
        var m = new Mods();
        foreach (var f in Fields)
        {
            if (f.Effect == null || Vector2.Distance(f.Pos, s.Center) > f.Radius + s.Radius * 0.5f) continue;
            bool own = s.Team == f.Team;
            if (f.A.On == "all" || (f.A.On == "own") == own) m.Add(f.Effect, MathF.Min(f.Power, 1.5f));
        }
        return m;
    }

    Mods TimedOn(Squad s)
    {
        var m = new Mods();
        s.Timed.RemoveAll(t => t.Until <= Time);
        foreach (var t in s.Timed) m.Add(t.Effect, t.K);
        return m;
    }

    /// The counterspell lands (docs/archive/ARCANA.md AR4): every enemy working still gathering by casters within its glow comes apart.
    /// Their Will is spent all the same.
    void Unweave(Cast c, int team)
    {
        bool Caught(Cast o) => o.By.Team != team && o.FireAt > Time && !o.Hero && Vector2.Distance(o.By.Center, c.At) < c.A.Radius + o.By.Radius;
        foreach (var o in Casts) if (Caught(o)) Flash("fizzle", o.At, o.A.Radius, o.By.Team);
        int n = Casts.RemoveAll(Caught);
        if (n == 0) return;
        Flash("broken", c.At, c.A.Radius, 1 - team, c.A.Tradition);
        Sound(Cue.WardShatter, c.At);
        Log(team == 0 ? $"{c.By.Name} unweave the enemy's working!" : "The enemy's casters unweave your working!");
    }
}


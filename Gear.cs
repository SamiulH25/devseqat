using System.Text.Json;

namespace Ironfield;

/// One piece of kit from Data/gear.json: the captain's (docs/archive/PROGRESSION.md P1) and every part a soldier wears
/// (docs/pre-demo/KIT.md KT1; `Troop` pieces are not sold to the captain).
public sealed class GearDef
{
    public string Id = "", Slot = "", Name = "", Look = "", Legs = "cloth", Feet = "boots", Mount = "", Text = "";
    /// The skill `Needs` counts (Arms by default; Riding for great horses, Bowcraft for the war bow).
    public string Skill = "Arms";
    public int Cost, Needs, Rank, Ammo;
    public float Damage, Reach, Windup, Recover, Pierce, Range, Reload = 1, Block, Armor, Speed, VsMounted = 1;
    /// What a weapon's blow does (`BlowKind`: cut, pierce, blunt) and what a body piece is made of (`CoatKind`); see Armour.cs.
    public string Hits = "", Kind = "";
    /// How well a weapon parries without a shield (the bare block times this): a bow is no blade.
    public float Parry = 1;
    /// A soldier's piece: no armourer sells it to the captain.
    public bool Troop;
    /// The unit kit (Data/meshes, Mesh3D.Kits.cs) whose model this piece is: a body piece its torso, arms and legs, a helm its
    /// helm, a shield its shield. Empty: the plain model of its `Look`. A troop or captain wears it by this piece's id.
    public string Wears = "";
    /// The realm cultures whose armourers stock it (empty: the peoples whose troops wear it, `Campaign.PeoplesOf`).
    public string[] People = Array.Empty<string>();
    /// Two hands on the weapon (no shield); a spear that only thrusts.
    public bool TwoHanded, Thrust;
    /// A pavise stands up behind a crossbow though it takes both hands.
    public bool Slings(string shield) => Ranged && shield == "pavise" && Look.Contains("crossbow");
    public bool Ranged => Ammo > 0;
    /// Gear that costs nothing is the captain's from the start.
    public bool Free => Cost == 0;
    public override string ToString() => Name;

    /// This weapon piece made from another recipe (docs/archive/WEAPON_PARTS.md): the typed numbers are the plain
    /// weapon's, moved by how the make's parts differ. A heavier head further out swings slower and hits harder.
    public GearDef Make(string look, WeaponShape plain, WeaponShape make, bool even = false)
    {
        var g = (GearDef)MemberwiseClone();
        float inertia = make.Inertia / plain.Inertia, time = Math.Clamp(MathF.Pow(inertia, 0.12f), 0.95f, 1.05f);
        bool shot = Ironfield.Look.Missile(look);
        g.Look = look;
        g.Pierce = Math.Clamp(Pierce + make.Pierce - plain.Pierce, 0, 0.8f);
        if (make.Hits != "") g.Hits = make.Hits;
        if (even) return g;
        g.Windup = MathF.Round(Windup * time, 2);
        g.Recover = MathF.Round(Recover * time, 2);
        // A make is a sidegrade: a blow is never more than a twenty-fifth up or down (armour makes every point of a blow count).
        g.Damage = MathF.Round(Damage * Math.Clamp(make.Damage / plain.Damage * (shot ? 1 : MathF.Pow(inertia, 0.05f)), 0.96f, 1.04f));
        if (!shot) g.Reach = MathF.Round(Reach + Math.Clamp(make.Tip - plain.Tip, -0.1f, 0.1f), 2);
        return g;
    }
}

/// The gear data: the captain's weapons, shields, body armour, helms and horses, every soldier's kit piece (KT1) and the
/// fighters' bases (`FighterBase`, read by `Fighter.Build`).
public static class Gear
{
    public const string FileName = "Data/gear.json";
    /// The captain's slots (his kit, the armourer, the baggage).
    public static readonly string[] Slots = { "weapon", "shield", "body", "helm", "horse" };
    /// Slots only soldiers fill: the captain's legs, feet and hands come with his body piece.
    public static readonly string[] TroopSlots = { "legs", "feet", "hands" };
    static Dictionary<string, GearDef>? gear;
    static Dictionary<(string, string), GearDef>? byLook;
    static Dictionary<string, FighterBase>? bases;

    /// The captain's pieces (no `Troop` piece).
    public static IReadOnlyCollection<GearDef> All { get { Load(); return captains!; } }
    /// Every piece, the soldiers' too.
    public static IReadOnlyCollection<GearDef> Every { get { Load(); return gear!.Values; } }
    static List<GearDef>? captains;
    public static GearDef Get(string id) { Load(); return gear!.TryGetValue(id, out var g) ? g : throw new KeyNotFoundException("no gear " + id); }
    public static GearDef? Find(string id) { Load(); return gear!.GetValueOrDefault(id); }
    public static IEnumerable<GearDef> InSlot(string slot) => All.Where(g => g.Slot == slot);
    /// The piece a man wearing sprite part `look` in `slot` has on (body, helm, legs, feet, hands, shield, weapon); null if none.
    public static GearDef? PieceOf(string slot, string look) { Load(); return byLook!.GetValueOrDefault((slot, look)); }
    public static GearDef Piece(string slot, string look) => PieceOf(slot, look) ?? throw new KeyNotFoundException($"no {slot} piece for look {look}");
    public static FighterBase Base(string id) { Load(); return bases!.TryGetValue(id, out var b) ? b : throw new KeyNotFoundException("no fighter base " + id); }
    public static bool HasBase(string id) { Load(); return bases!.ContainsKey(id); }

    sealed class FileDto { public List<GearDef> Gear = new(); public List<FighterBase> Bases = new(); }

    static void Load()
    {
        if (gear != null) return;
        string path = new[] { AppContext.BaseDirectory, Directory.GetCurrentDirectory() }.Select(d => Path.Combine(d, FileName)).FirstOrDefault(File.Exists)
            ?? throw new FileNotFoundException("gear data not found", FileName);
        var opts = new JsonSerializerOptions { IncludeFields = true, PropertyNameCaseInsensitive = true, ReadCommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };
        var file = JsonSerializer.Deserialize<FileDto>(File.ReadAllText(path), opts)!;
        gear = new Dictionary<string, GearDef>();
        byLook = new();
        foreach (var g in file.Gear) { gear[g.Id] = g; if (g.Wears == "") byLook.TryAdd((g.Slot, g.Look), g); }
        // A make of a weapon has no row of its own: it keeps the plain piece's id (spoils and saves see that one).
        foreach (var w in Weapons.All.Where(w => w.Base != ""))
            if (byLook.GetValueOrDefault(("weapon", w.Base)) is { } plain)
                byLook[("weapon", w.Id)] = plain.Make(w.Id, Weapons.Shape(Weapons.Of(w.Base)), Weapons.Shape(w), w.Even);
        captains = gear.Values.Where(g => !g.Troop).ToList();
        bases = file.Bases.ToDictionary(b => b.Id);
        var problems = Validate().ToList();
        if (problems.Count > 0) throw new InvalidDataException("gear.json: " + string.Join("; ", problems));
    }

    /// Data checks: known slots and sprite parts, mounts exist, bows have arrows, and every slot has free starting gear.
    public static IEnumerable<string> Validate()
    {
        Load();
        foreach (var g in gear!.Values)
        {
            if (!Slots.Contains(g.Slot) && !TroopSlots.Contains(g.Slot)) { yield return $"{g.Id}: unknown slot {g.Slot}"; continue; }
            if (TroopSlots.Contains(g.Slot) && !g.Troop) yield return $"{g.Id}: {g.Slot} pieces are soldiers' only (troop)";
            if (g.Slot != "horse" && g.Wears == "" && byLook![(g.Slot, g.Look)] != g) yield return $"{g.Id}: another {g.Slot} piece already has look {g.Look}";
            if (g.Armor < 0 || g.VsMounted <= 0) yield return $"{g.Id}: armour or vs horse out of range";
            if (g.Cost < 0 || g.Needs is < 0 or > 100 || g.Rank is < 0 or > 5) yield return $"{g.Id}: cost, needs or rank out of range";
            if (!Skills.All.Any(s => s.Id == g.Skill)) yield return $"{g.Id}: unknown skill {g.Skill}";
            if (g.Slot is "helm" or "legs" or "feet" or "hands" && g.Kind != "" && !Armour.TryCoat(g.Kind, out _))
                yield return $"{g.Id}: kind must be cloth, padded, leather, mail, scale or plate (none for a bare part)";
            switch (g.Slot)
            {
                case "weapon":
                    if (!Ironfield.Look.Weapons.Contains(g.Look)) yield return $"{g.Id}: unknown weapon look {g.Look}";
                    if (Ironfield.Look.Missile(g.Look) != g.Ranged) yield return $"{g.Id}: a bow, sling or javelins need ammo, and only they have it";
                    if (g.Ranged && g.Range <= 0 || Ironfield.Look.Ranged(g.Look) && !g.TwoHanded) yield return $"{g.Id}: a missile needs range, a bow both hands";
                    if (g.Damage <= 0 || g.Reach <= 0 || g.Windup <= 0 || g.Recover <= 0) yield return $"{g.Id}: a weapon needs damage, reach, windup and recover";
                    if (!Armour.TryBlow(g.Hits, out _)) yield return $"{g.Id}: hits must be cut, pierce or blunt";
                    break;
                case "shield":
                    if (!Ironfield.Look.Shields.Contains(g.Look)) yield return $"{g.Id}: unknown shield look {g.Look}";
                    if (g.Block is <= 0 or > 1) yield return $"{g.Id}: block chance out of range";
                    break;
                case "body":
                    if (!Ironfield.Look.Bodies.Contains(g.Look) || !Ironfield.Look.LegsKinds.Contains(g.Legs) || !Ironfield.Look.FeetKinds.Contains(g.Feet))
                        yield return $"{g.Id}: unknown body, legs or feet look";
                    if (!Armour.TryCoat(g.Kind, out _)) yield return $"{g.Id}: kind must be cloth, padded, leather, mail, scale or plate";
                    break;
                case "helm":
                    if (!Ironfield.Look.Heads.Contains(g.Look)) yield return $"{g.Id}: unknown head look {g.Look}";
                    break;
                case "horse":
                    if (g.Mount != "" && !Troops.HasMount(g.Mount)) yield return $"{g.Id}: unknown mount {g.Mount}";
                    break;
                case "legs": if (!Ironfield.Look.LegsKinds.Contains(g.Look)) yield return $"{g.Id}: unknown legs look {g.Look}"; break;
                case "feet": if (!Ironfield.Look.FeetKinds.Contains(g.Look)) yield return $"{g.Id}: unknown feet look {g.Look}"; break;
                case "hands": if (!Ironfield.Look.HandsKinds.Contains(g.Look)) yield return $"{g.Id}: unknown hands look {g.Look}"; break;
            }
        }
        foreach (var slot in Slots)
            if (!captains!.Any(g => g.Slot == slot && g.Free)) yield return $"slot {slot} has no free starting gear";
        foreach (var id in new[] { "man", "captain" })
            if (!bases!.ContainsKey(id)) yield return $"no fighter base {id}";
        // The captain's suit: his legs, feet and hands come with his body piece, so each must have a piece of its own.
        foreach (var g in captains!.Where(g => g.Slot == "body"))
            if (PieceOf("legs", g.Legs) == null || PieceOf("feet", g.Feet) == null) yield return $"{g.Id}: its legs or feet have no piece";
        foreach (var id in new CaptainKit().Worn)
            if (!gear.ContainsKey(id)) yield return $"the starting kit names unknown gear {id}";
    }
}

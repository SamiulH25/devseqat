namespace Ironfield;

/// The look of your own order, yours to choose: its name, banner, the modelled armour its knights wear, one weapon and one
/// power. Cosmetic choices are free; the weapon and armour set the knights' numbers as any man's gear does.
public sealed partial class Campaign
{
    public static readonly (string Id, string Name, string Does)[] OwnPowers =
    {
        ("burning_blades", "Burning Blades", "Their wounds keep burning."),
        ("winter_howl", "Winter Howl", "Their first blow on a company shakes it."),
        ("pyre_light", "Pyre Light", "Foes near them lose heart."),
        ("pearl_wall", "Pearl Wall", "Those near them stand firm and shrug off arrows."),
    };

    public static readonly string[] OwnWeapons = { "longsword", "knightly_sword", "arming_sword", "mace", "war_hammer", "poleaxe", "halberd" };

    /// The two troops of your order.
    public static readonly string[] OwnTroops = { "sworn_brothers", "sworn_masters" };

    /// The modelled pieces of a slot ("" first: as they are trained).
    public static string[] OwnPieces(string slot) => Gear.All.Where(g => g.Slot == slot && g.Wears != "").Select(g => g.Id).Prepend("").ToArray();

    /// Set your order's look. Null = done, else why not.
    public string? DesignOrder(string name, string body, string helm, string shield, string weapon, string power, BannerDesign? banner)
    {
        if (S.OwnOrder is not FoundedOrder own) return "FOUND YOUR ORDER FIRST";
        name = name.Trim();
        if (name.Length == 0) return "IT NEEDS A NAME";
        if (!OwnPieces("body").Contains(body) || !OwnPieces("helm").Contains(helm) || !OwnPieces("shield").Contains(shield)) return "NO SUCH PIECE";
        if (weapon != "" && !OwnWeapons.Contains(weapon) || power != "" && OwnPowers.All(p => p.Id != power)) return "NO SUCH ARM";
        (own.Name, own.Body, own.Helm, own.Shield, own.Weapon, own.Power, own.Banner) = (name, body, helm, shield, weapon, power, banner);
        return null;
    }

    /// Your order's two troops as you designed them.
    public Dictionary<string, UnitType> OwnKinds() => S.OwnOrder is { } own ? OwnTroops.ToDictionary(id => id, id => OwnKind(own, id)) : new();

    public static UnitType OwnKind(FoundedOrder own, string id)
    {
        var t = Troops.Get(id).Clone();
        var look = t.Look;
        if (Gear.Find(own.Weapon) is { } w) look = look with { Weapon = w.Look };
        if (Gear.Find(own.Body) is { } b) look = look with { Body = b.Look, Legs = b.Legs, Feet = b.Feet, BodyPiece = b.Id };
        if (Gear.Find(own.Helm) is { } h) look = look with { Head = h.Look, HelmPiece = h.Id };
        if (Gear.Find(own.Shield) is { } s) look = look with { Shield = s.Look, ShieldPiece = s.Id };
        if (FighterKit.Of(look)?.Weapon.TwoHanded == true) look = look with { Shield = "none", ShieldPiece = "" };
        t.Look = look;
        if (own.Power != "" && !t.Passives.Contains(own.Power)) t.Passives = t.Passives.Append(own.Power).ToArray();
        if (FighterKit.Of(look) is { } kit) Fighter.Build(t, Gear.Base("man"), t.Skills, kit);
        t.Mods = Battle.TroopMods(t);
        t.HasAura = t.Passives.Any(p => Effects.Get(p).Radius > 0);
        t.Pool = Array.Empty<UnitType>();
        return t;
    }
}

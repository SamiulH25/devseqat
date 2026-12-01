namespace Ironfield;

/// Battle: whose arms each side and company shows (docs/pre-demo/BANNERS.md BN5, BN6). Drawing only, nothing here touches the fight.
partial class Battle
{
    /// A side's arms: the captain's own design, the lord's house, else the realm's.
    public Heraldry SideArms(int team) => (team == 0 ? Options.PlayerArms : Options.EnemyArms)
        ?? Style.Sides[Math.Clamp(Options.Palette[Math.Clamp(team, 0, 1)], 0, Style.Sides.Length - 1)];

    /// For the shots only: other arms for a company.
    public static Func<Squad, Heraldry>? ArmsForShots;
    readonly Dictionary<Squad, Heraldry> squadArms = new();
    /// A company's arms: those it was sent with, else a variant of its side's.
    public Heraldry ArmsOf(Squad s)
    {
        if (squadArms.TryGetValue(s, out var a)) return a;
        if (ArmsForShots?.Invoke(s) is { } shown) return squadArms[s] = shown;
        var main = SideArms(s.Team);
        if (s.Company is Company c) main = c.Arms ?? Style.CompanyBanner(main, c.Id, c.Role, c.Banner);
        return squadArms[s] = main;
    }
}

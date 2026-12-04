using Microsoft.Xna.Framework;

namespace Ironfield;

/// The Battle Lab's SEA mode: each side's fleet, and the water (docs/post-demo/NAVAL.md NV4).
sealed partial class QuickBattleScreen
{
    void DrawSeaSide(int x, int y, int w, QuickSideConfig s, int side, bool block)
    {
        var peoples = QuickBattleConfig.FleetPeoples;
        s.Fleet = Stepper(x, y, w, "HULLS", peoples[Math.Clamp(s.Fleet, 0, peoples.Length - 1)].ToUpperInvariant(), s.Fleet, peoples.Length, block); y += U(24);
        s.Ships = NumStepper(x, y, w, "SHIPS", s.Ships, 1, 6, 1, block); y += U(24);
        s.MenAShip = NumStepper(x, y, w, "MEN A SHIP", s.MenAShip, 10, 65, 5, block); y += U(24);
        s.Tier = NumStepper(x, y, w, "TROOP TIER", s.Tier, 1, 6, 1, block); y += U(28);
        ui.Text("HER HULLS:", x, y, Kit.Gilt, 1); y += U(13);
        var hulls = Hulls.All.Where(h => h.People == peoples[Math.Clamp(s.Fleet, 0, peoples.Length - 1)]).ToList();
        foreach (var h in hulls)
        {
            ui.TextFit($"{h.Name.ToUpperInvariant()}: HOLDS {h.Hold}", x, y, w, Style.Dim, 1);
            y += U(13);
        }
    }

    void DrawSeaCenter(int x, int y, int w, bool block)
    {
        var fields = Enum.GetValues<SeaField>();
        C.Water = fields[Stepper(x, y, w, "WATERS", C.Water.ToString().ToUpperInvariant(), (int)C.Water, fields.Length, block)]; y += U(22);
        C.Swell = Stepper(x, y, w, "SWELL", QuickBattleConfig.SwellNames[C.Swell], C.Swell, 3, block); y += U(22);
        C.SeaWind = Stepper(x, y, w, "WIND", QuickBattleConfig.WindNames[C.SeaWind], C.SeaWind, 3, block); y += U(22);
        C.WindTo = Stepper(x, y, w, "BLOWS", QuickBattleConfig.WindToNames[C.WindTo], C.WindTo, 8, block); y += U(22);
        int hi = Math.Max(0, Array.IndexOf(QuickBattleConfig.Hours, C.Hour));
        C.Hour = QuickBattleConfig.Hours[Stepper(x, y, w, "HOUR", QuickBattleConfig.HourNames[hi], hi, QuickBattleConfig.Hours.Length, block)]; y += U(22);
        C.WeatherKind = Stepper(x, y, w, "WEATHER", QuickBattleConfig.WeatherNames[C.WeatherKind], C.WeatherKind, 4, block); y += U(26);
        C.AutoPlayer = Toggle(x, y, w, "WATCH: AI SAILS BOTH", C.AutoPlayer, block); y += U(22);
        ui.TextFit("YOU SAIL SOUTH TO NORTH. YOUR CAPTAIN IS ON THE FIRST SHIP.", x, y, w, Style.Dim, 1);
    }
}

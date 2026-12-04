using Microsoft.Xna.Framework;

namespace Ironfield;

/// Quick battle at sea (docs/post-demo/NAVAL.md NV4): two fleets built from each side's faction host.
public sealed partial class QuickBattleConfig
{
    public SeaField Water = SeaField.Open;
    /// 0 calm, 1 choppy, 2 rough.
    public int Swell = 1;
    /// 0 light, 1 fresh, 2 strong.
    public int SeaWind = 1;
    /// Which way it blows, in eighths of a turn.
    public int WindTo = 0;

    public static readonly string[] SwellNames = { "CALM", "CHOPPY", "ROUGH" };
    public static readonly string[] WindNames = { "LIGHT", "FRESH", "STRONG" };
    public static readonly string[] WindToNames = { "EAST", "NORTH EAST", "NORTH", "NORTH WEST", "WEST", "SOUTH WEST", "SOUTH", "SOUTH EAST" };
    public static string[] FleetPeoples => Hulls.All.Select(h => h.People).Distinct().ToArray();

    (int Seed, ArmySpec Player, ArmySpec Enemy, BattleOptions Options) BuildSea()
    {
        var rng = new Random(Seed);
        var spec = new NavalSpec { Field = Water, State = new[] { 0f, 0.4f, 0.8f }[Math.Clamp(Swell, 0, 2)], Captain = !AutoPlayer };
        var sides = new[] { Player, Enemy };
        for (int team = 0; team < 2; team++)
        {
            var side = sides[team];
            var hulls = Hulls.All.Where(h => h.People == FleetPeoples[Math.Clamp(side.Fleet, 0, FleetPeoples.Length - 1)]).ToList();
            int ships = Math.Clamp(side.Ships, 1, 6);
            var fleet = new List<ShipSpec>();
            float gap = Water == SeaField.Estuary ? 24 : 45;
            for (int i = 0; i < ships; i++)
                fleet.Add(new ShipSpec
                {
                    Hull = hulls[i % hulls.Count].Id, Team = team, X = (i - (ships - 1) / 2f) * gap,
                    Y = team == 0 ? -70 : 35, Yaw = team == 0 ? MathHelper.PiOver2 : -MathHelper.PiOver2,
                });
            // the side's host, dealt round the ships so that each carries a mix
            var room = fleet.Select(s => Math.Min(Math.Clamp(side.MenAShip, 10, 65), Hulls.Get(s.Hull).Hold)).ToArray();
            int men = room.Sum();
            var host = side.Custom && side.Companies.Count > 0 ? side.Companies : BuildFactionCompanies(side.Faction, men, side.Tier, new Random(Seed + team));
            var aboard = new List<(string Troop, int Company)>();
            for (int c = 0; c < host.Count; c++)
                if (!Troops.Get(host[c].Troop).Huge)
                    for (int n = 0; n < host[c].Count && aboard.Count < men; n++) aboard.Add((host[c].Troop, c + 1));
            // dealt one at a time to the ship with the smallest share of that kind, so bows and blades spread alike
            var dealt = new List<(string Troop, int Company)>[ships];
            for (int i = 0; i < ships; i++) dealt[i] = new();
            foreach (var man in aboard)
            {
                int to = Enumerable.Range(0, ships).Where(i => dealt[i].Count < room[i])
                    .OrderBy(i => (dealt[i].Count(m => m == man) + 0.5f) / room[i]).ThenBy(i => (float)dealt[i].Count / room[i]).First();
                dealt[to].Add(man);
            }
            for (int i = 0; i < ships; i++)
                fleet[i].Men = dealt[i].GroupBy(a => a).Select(g => new CrewSpec { Troop = g.Key.Troop, Company = g.Key.Company, Count = g.Count() }).ToList();
            spec.Ships.AddRange(fleet);
        }
        var none = new ArmySpec("fleet", 0, new List<Company>());
        int pPal = PaletteOf(Player.Faction), ePal = PaletteOf(Enemy.Faction);
        if (pPal == ePal) ePal = pPal == 1 ? 0 : 1;
        var capState = Origins.Preview(new CaptainMaking { Realm = Math.Clamp(Player.Faction, 0, Factions.All.Count - 1), FreeStart = Player.Faction < 0, Road = Road });
        var opts = new BattleOptions
        {
            Naval = spec, EnemyDamage = Settings.Current.EnemyDamage, Cap = 2000, AutoPlayer = AutoPlayer, PlayerOnFoot = true,
            Weather = new Weather(Hour, Rain: WeatherKind is 1 or 2 ? 0.6f : 0, Fog: WeatherKind == 3 ? 0.75f : 0,
                Wind: new[] { 0.3f, 0.6f, 1f }[Math.Clamp(SeaWind, 0, 2)], WindDir: WindTo * MathHelper.PiOver4),
            Palette = new[] { pPal, ePal }, PlayerType = Rules.CaptainType(capState),
            PlayerSide = capState.Kit.Side != "" ? Rules.CaptainType(capState, side: true) : null,
            NoRout = NoRout, Scouted = true,
        };
        return (Seed, none, none, opts);
    }
}

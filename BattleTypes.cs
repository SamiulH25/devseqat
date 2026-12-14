using Microsoft.Xna.Framework;

namespace Ironfield;

/// One engine a side brings to a battle (BattleOptions.Engines).
public sealed class EngineSpec
{
    public int Team;
    public string Id = "";
    /// An allied lord's: crewed from his companies, not yours.
    public bool Ally;
}

/// Everything about a battle that is not the two armies: who you are, what you have learned, and the ground.
public sealed class BattleOptions
{
    /// Most men on the field at once (both sides together); the rest wait as reinforcements.
    public int Cap = 400;
    public float AuraRadius = 12, RallyBonus = 25, RallyCooldown = 12;
    /// Effects on every company of your side for the whole battle (campaign buffs: a shrine's blessing, a feast, hunger; A5).
    public string[] Standing = Array.Empty<string>();
    /// How strongly the captain's presence tells on his whole army (0: no captain of yours in it).
    public float Presence;
    /// Your Arms skill (0-100; a new captain has 15): quicker blows, a wider parry window, less stamina a swing (P2).
    public float Arms = 15;
    /// Your Riding and Bowcraft skills (P3; a new captain has 5) and the perks you hold that act in battle.
    public float Riding = 5, Bowcraft = 5, Leadership = 5, Tactics = 5;
    /// Emit live in-battle skill-up toasts when combat deeds cross an integer skill level (Pillar 3 P3.4).
    public bool TrackSkills;
    /// Per-skill learning speed multipliers (FocusMult) passed from the campaign captain.
    public Dictionary<string, float> SkillMult = new();
    public HashSet<string> Perks = new();
    /// The captain's aura tier (docs/archive/KNIGHT_ORDERS.md 5.1): 0 unawakened, 1 kindled, 2 aura blade, 3 aura armour, 4 master, 5 transcendent.
    public int AuraTier;
    /// The hidden colour of each leader's Valour, a number the screen turns into a hue (-1: drawn by chance).
    public int Hue = -1, FoeHue = -1;
    /// The colour of the rag a brigand king's host wears (drawing only); null for anyone else.
    public Color? Rag;
    /// Your own order's troops as you designed them, by troop id.
    public Dictionary<string, UnitType>? OwnKinds;
    /// Your renown: how worth noticing you are to the enemy (docs/archive/COMPANY.md C12; full at 500).
    public float Renown;
    /// A lord with a grudge leads the enemy (docs/archive/COMPANY.md C13): the line he swore, empty for none. He comes for you himself.
    public string Grudge = "";
    /// The captain's banner tier and the gifts taken on both paths (docs/pre-demo/PATHS.md; Gifts.cs).
    public int BannerTier;
    public HashSet<string> Gifts = new();
    /// The captain has the Black Flame's pact: the blade bites harder and corrupts.
    public bool BlackFlame;
    /// The sworn order whose motif the aura shows ("" = none).
    public string Motif = "";
    /// You stand at your aura's wall: felling a champion of your tier or above breaks it in the field (MA7).
    public bool AtWall;
    /// The enemy leader's aura tier (an order knight, a champion: BattleChampion.cs) and banner tier.
    public int EnemyAura, EnemyBanner;
    /// The Black Flame's hold on you (docs/archive/KNIGHT_ORDERS.md 7, K7): a chance a second that it takes you (0 = never; BattleFlame.cs).
    public float Madness;
    /// The captain's lasting wounds (P4); the battle reads "eye" (a shorter parry window).
    public HashSet<string> Wounds = new();
    /// Iron Will perk: companies near you will not rout while a third of them stand.
    public bool IronWill;
    /// A king's first rally of the battle calls every broken company back, wherever it runs (P5).
    public bool KingsCharge;
    /// Draw personal goals for the captain (P6; the campaign's field battles and assaults).
    public bool Goals;
    /// A man carries your banner (its fall takes your aura); your first fall is a last stand (P6).
    public bool Banner, LastStand;
    /// You are wounded: you command from the rear (command view only).
    public bool PlayerWounded;
    /// An AI general commands your side too (headless tests and auto-resolve calibration).
    public bool AutoPlayer;
    /// Fight to the death: disables morale breaks, routing, and AI retreat (dev/arena testing).
    public bool NoRout;
    /// Optional initial front-line separation in metres (0 = default layout; dev/arena testing).
    public float StartDistance;
    /// Run full per-tick angular sweeps and DuelThink AI for all melee fighters (deterministic; used in AI Arena skirmishes).
    public bool FullFidelity;
    /// Your companies get to see the enemy during deployment (Outriders or the Tactician perk).
    public bool Scouted = true;
    public UnitType? PlayerType;
    /// Your second weapon (N swaps to it). Null with a PlayerType means none; with neither, the quick battle's greatsword.
    public UnitType? PlayerSide;
    public Mount? PlayerMount;
    public bool PlayerOnFoot;
    public TerrainParams? Ground;
    /// Optional prebuilt battle terrain to clone instead of rebuilding the heightmap and foliage (used by headless lab batches).
    [System.Text.Json.Serialization.JsonIgnore] internal Terrain? CachedTerrain;
    /// The enemy realm's temper (Factions.Aggression, 0.3-3): how soon an AI holding good ground loses patience and attacks.
    public float EnemyAggression = 1;
    /// A way of fighting forced on each team's AI general (the lab's ratings); Plain leaves the army to its own.
    public AiStyle[] Styles = { AiStyle.Plain, AiStyle.Plain };
    /// A line army's commander fights to a plan, told to you as he draws up (BattlePlans.cs).
    public bool EnemyPlans;
    /// The enemy lord's traits (docs/archive/PLAYTEST.md PT6b): Reckless, Cautious, Ambitious, Honourable... read by the general
    /// (`Battle.Nature`, BattleNature.cs). Empty for brigands, monsters and quick battles.
    public string[] LeaderTraits = Array.Empty<string>();
    /// Heraldry palette per team (Style.Sides index): your colours and theirs (3 = bandits).
    public int[] Palette = { 0, 1 };
    /// Optional custom part-by-part heraldry for the player's side (team 0); null falls back to Style.Sides[Palette[0]].
    public Heraldry? PlayerArms;
    /// The same for the enemy: the lord's house or a band's rag (docs/pre-demo/BANNERS.md BN6).
    public Heraldry? EnemyArms;
    /// The enemy too fights under a standard that can be felled and taken, and yours can be taken (BN7).
    public bool Standards;
    /// Difficulty: the enemy's blows are multiplied by this.
    public float EnemyDamage = 1;
    /// An assault on a walled town or castle (docs/pre-demo/SIEGES.md): team 1 holds the fortress; ladders built and the gate's strength.
    public bool Siege;
    public int Ladders = 2;
    public float GateHp = 500;
    /// Each section of the wall's face (docs/archive/SIEGECRAFT.md A2; 0: half again the gate's) and the springalds on its walkway.
    public float WallHp;
    public int WallEngines;
    /// Sections of the wall already down when the assault begins (a battered wall, docs/archive/SIEGECRAFT.md A3).
    public int Breaches;
    /// The fortress plan for an assault (SE1): built from the settlement's PlacePlan in campaign, or generated from FortressKind.
    public FortressSpec? Fortress;
    public FortressKind FortressKind = FortressKind.Town;
    public int WallsLevel = 1;
    public int SiegeSupplies = 30;
    /// Engines each side brings (a siege camp's works, a company's train: docs/archive/SIEGECRAFT.md A3, A4); each is crewed by men
    /// detached from one of its side's foot companies (Battle.DeployEngines).
    public List<EngineSpec> Engines = new();
    public Weather Weather = Weather.Clear;
    /// A tournament (S5): blunt weapons, so your captain is never taken and the champion who leads them is not slain.
    public bool Tournament;
    /// Single combat before a battle (P2): you on foot against the enemy leader, nobody else; a fall is a yield, not a death.
    public bool Duel;
    /// A first fight (BattleFirstFight.cs): no enemy general and no end while the lessons run.
    public bool Lesson;
    /// Keep mounts in a duel (for mounted combat / couched lance testing in Battle Lab).
    public bool DuelMounted;
    /// The enemy leader's own type (a lord's champion in a duel); null = the plain captain.
    public UnitType? EnemyLeader;
    /// The voice the enemy captain has on the map (VoiceProfile.cs); null = one for the battle. Sound only, so replays do not keep it.
    [System.Text.Json.Serialization.JsonIgnore] public VoiceProfile? EnemyVoice;
    /// The enemy has no captain at all: a regular brigand band (Campaign.RegularBand).
    public bool Leaderless;
    /// The voice a brigand band shouts in ("bandit_reivers"; empty = the enemy are not a regular band). Read by BattleVoice.cs.
    public string Band = "";
    /// Added to every enemy man's morale at the start (a duel lost by his lord: -15).
    public float EnemyMorale;
    /// The Tide of the field (docs/archive/ARCANA.md AR3): the strength (0-3) of the well that reaches it, and its tradition ("" none).
    /// A quick battle stands on a middling field (1); the campaign sets the real one (0 where no well reaches).
    public int Tide = 1;
    public string TideTradition = "";
    /// The captain's path (docs/archive/ARCANA.md AR6): "sword", "banner", "hearth", or "" (none chosen: as before).
    /// The captain's chosen road (sword, lance, bow, great, pole; PF2): personal battle & duel edge.
    public string CaptainRoad = "";
    /// Living World arena/special encounter flavour ("", "lists", "joust", "archery", "vigil", "hunt", "delve").
    public string ArenaMode = "";
    /// Whose yard the bout is fought in (its scenery, World.Arena.cs; "" = the plain lists).
    public string ArenaPeople = "";
    /// A bout's own rules (BattleBout.cs): a ring that puts a man out (square: the raft), first blood, the sun on stamina.
    public float RingRadius, YieldBelow, SunSap;
    public bool SquareRing;
    /// Extra waves spawned after the opening enemy force falls (Night Vigil dawn-survival fights).
    public int VigilWaves;
    /// Heraldic banners of attending lords flown on pavilions around the Lists (visual flavour only).
    [System.Text.Json.Serialization.JsonIgnore] public List<Heraldry>? SpectatorArms;
}

/// When and in what weather a battle is fought (roadmap C4). The campaign passes its hour and season.
public sealed record Weather(float Hour = 13, float Rain = 0, float Fog = 0, bool Snow = false)
{
    /// Weather for a campaign battle: the hour, and rain, snow or fog by season (deterministic from the seed). `rain` scales the
    /// chance of rain by the country (docs/archive/WORLDMAP.md WM3); a cold country snows outside summer, a hot one never.
    public static Weather For(float hour, int season, int seed, float rain = 1, string climate = "")
    {
        var r = new Random(seed);
        float wet = season switch { 0 => 0.25f, 1 => 0.1f, 2 => 0.35f, _ => 0.3f } * rain;
        float fall = r.NextSingle() < wet ? 0.4f + r.NextSingle() * 0.6f : 0;
        float fog = (hour is > 4 and < 10 ? 0.35f : 0.08f) > r.NextSingle() ? 0.4f + r.NextSingle() * 0.5f : 0;
        bool snow = climate != "hot" && (season == 3 || climate == "cold" && season != 1);
        return new Weather(hour, fall, fog, snow && fall > 0);
    }

    public static readonly Weather Clear = new();
    public bool Night => Hour < 5.5f || Hour > 20.5f;
    /// Rain wets bowstrings and fog hides the mark: arrows scatter more.
    public float Spread => 1 + Rain * 0.6f + Fog * 0.25f;
    /// Mud slows horses.
    public float MudFactor => 1 - Rain * 0.2f;
    /// How far archers can pick out a target.
    public float Vision => MathF.Min(Night ? 40 : 200, Fog > 0 ? 140 - Fog * 95 : 200);
    public string Describe => (Night ? "night" : Hour < 8 ? "dawn" : Hour > 18 ? "dusk" : "day") + (Rain > 0.3f ? Snow ? ", snow" : ", rain" : "") + (Fog > 0.3f ? ", fog" : "");
}

/// Live in-battle skill increase notification emitted deterministically by Battle (Pillar 3 P3.4).
public readonly record struct SkillToast(string Skill, int NewLevel, float Time);

public enum LeaderFate { Unhurt, Wounded, Captured, Slain }

/// One company's battle: Standing at the end, Fled (ran, alive), Fallen (killed or wounded: the campaign decides which).
/// Stacks breaks the same counts down by troop type, so the campaign takes casualties off the right stack (CAMPAIGN_OVERHAUL.md 2.3).
public sealed record CompanyResult(int Team, int Id, int Start, int Standing, int Fled, int Fallen, int Kills, int[] KillsByTier, bool Deployed,
    IReadOnlyList<StackResult>? Stacks = null, int HorseKills = 0, bool Routed = false, bool HeroFell = false,
    IReadOnlyList<NamedResult>? Named = null, int BestKills = 0, string BestTroop = "", bool BestFelledLeader = false);

/// What one named man did in a fought battle (docs/archive/LEGACY.md L2): his kills, and whether he fell or fled. Null on a
/// CompanyResult when the battle was not fought (auto-resolve): then named men share their stack's odds instead.
/// BestKills/BestTroop on the CompanyResult are the company's best unnamed man, who may earn a name.
public sealed record NamedResult(int Id, int Kills, bool Fell, bool Fled, bool FelledLeader, bool Saved = false);

/// One troop type's part of a company's battle.
public sealed record StackResult(string Troop, int Start, int Standing, int Fled, int Fallen);

/// What a battle hands back to the campaign. Winner: 0 you, 1 the enemy (also when you withdraw).
/// PlayerKills counts all your kills; of them SaddleKills from horseback and ArrowKills with your bow. LanceHits, ArrowHits,
/// Parries and Ripostes are what you did with your own hands (P3: each feeds a skill).
public sealed record BattleResult(int Winner, float Duration, IReadOnlyList<CompanyResult> Companies, LeaderFate Captain, LeaderFate EnemyLeader, int HorsesTaken,
    int PlayerKills = 0, int SaddleKills = 0, int ArrowKills = 0, int LanceHits = 0, int ArrowHits = 0, int Parries = 0, int Ripostes = 0)
{
    /// The battle's personal goals (P6, `Battle.GoalKinds` ids) and those met.
    public IReadOnlyList<string> Goals { get; init; } = Array.Empty<string>();
    public IReadOnlyList<string> GoalsMet { get; init; } = Array.Empty<string>();
    /// Each goal's text as shown (a goal about a named man carries his name), in the order of Goals.
    public IReadOnlyList<string> GoalTexts { get; init; } = Array.Empty<string>();
    /// Standards (docs/pre-demo/BANNERS.md BN7): you took theirs, they took yours.
    public bool StandardTaken { get; init; }
    public bool StandardLost { get; init; }
    /// Omen your side's craft raised (docs/archive/COMPANIONS_MAGIC.md C2).
    public float Omen { get; init; }
    /// Black spells your side cast: holy realms hear of it.
    public int BlackCasts { get; init; }
    public int Workings { get; init; }
    public float Corruption { get; init; }
    /// How often the Black Flame took you this battle (K7).
    public int MadSpells { get; init; }
    /// You raised the relic in this battle (docs/archive/MAGIC_AURA.md 3.4): it costs a charge more.
    public bool RelicRaised { get; init; }
    /// Your wall broke in the fight (docs/archive/MAGIC_AURA.md 4.6).
    public bool BrokeThrough { get; init; }
    /// The wonders the men saw (docs/archive/SPECTACLE.md S7): great workings, a wall broken, a clash. Lines for the report.
    public IReadOnlyList<string> Wonders { get; init; } = Array.Empty<string>();
}

/// A blow by or on the player, for the numbers over the man hit (Battle.Blows): the damage after armour, whether it felled him,
/// and what made it hit hard (flank, rear, couched lance...).
public record struct Blow(Unit Target, float Amount, bool Fatal, bool OnPlayer, float At, string Tag = "");

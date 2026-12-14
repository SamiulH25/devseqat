using Microsoft.Xna.Framework;

namespace Ironfield;

/// Caster: a mage (docs/archive/COMPANIONS_MAGIC.md E1): poor in melee, casts the spells in `UnitType.Spells` (BattleAbilities.cs).
public enum UnitClass { Infantry, Archer, Skirmisher, Captain, Cavalry, Caster }
public enum UnitAction { None, Windup, Active, Recover, Block, Stagger }

/// Swing direction, named from the attacker's side (Left = the blade comes from the attacker's left).
/// The defender sees Left/Right mirrored, see <see cref="Dirs.Mirror"/>.
public enum AttackDir { Overhead, Thrust, Left, Right }

/// How the killing blow felled a man (drawing only): a plain fall away, spun round by a cut, folded over a thrust,
/// flung by a huge blow, or slid from the saddle.
public enum Fall { Plain, Cut, Thrust, Flung, Saddle }

/// Parts severed or knocked loose by the killing blow (drawing only; deterministic from Rng.Mix).
[Flags]
public enum Sever : byte { None = 0, Head = 1, RightArm = 2, LeftArm = 4, HelmLost = 8 }

/// How a weapon is held, which picks the man's poses (Puppet.Keys). Drawing only, except Thrown and Sling, which are shot.
public enum Grip { One, Two, Pole, Lance, Bow, Crossbow, Staff, Thrown, Sling }

/// Cavalry charge cycle: ride in, (bog down and fight), ride out, turn, ride in again.
public enum CavState { Charge, Melee, Withdraw }

public static class Dirs
{
    public static AttackDir Mirror(AttackDir d) => d switch { AttackDir.Left => AttackDir.Right, AttackDir.Right => AttackDir.Left, _ => d };
}

/// A horse. Speeds in m/s, Accel in m/s^2, TurnRate in rad/s at a standstill (it falls as speed rises).
/// Barding is what it wears: "saddle" (saddle cloth) or "caparison" (full cloth barding and a steel chanfron);
/// "wolf" is not a horse at all but a warg, drawn with the wolf rig (docs/archive/CREATURES.md).
/// "camel" is the horse rig in a sand coat with a hump (docs/archive/WORLD.md W4).
public sealed record Mount(string Id, string Name, float Hp, float Trot, float Gallop, float Accel, float TurnRate, string Barding)
{
    /// A ridden beast, not a horse: it runs off when its rider falls and nobody else can take it.
    public bool Beast => Barding is "wolf" or "boar" or "bear" or "greatbeast";
    /// A crewed platform on its back, this high off the ground (BattleCrew.cs); 0 for every other mount.
    public float Deck => Barding == "greatbeast" ? 2.45f : 0;
    public static Mount Courser => Troops.Mount("courser");
    public static Mount Warhorse => Troops.Mount("warhorse");
}

/// What a troop wears and carries; every field names a sprite family in Art (e.g. Head "kettle" = "helm.kettle.f/s/b").
/// Face is whose head it is ("man", or a creature's: "goblin" = "head.goblin.f/s/b").
/// Visage is one man's own face (skin, hair, beard; see Variety), -1 for the troop's plain head. Drawing only.
public sealed record Look(string Head, string Body, string Legs, string Feet, string Hands, string Shield, string Weapon,
    bool Tabard, bool Plume, bool Cape, string Face = "man", int Visage = -1, int Features = -1, bool Gown = false, int Build = -1, bool Northern = false, string Kit = "",
    string BodyPiece = "", string HelmPiece = "", string ShieldPiece = "")
{
    // The three *Piece ids (gear.json) name a piece with its own model (`GearDef.Wears`); Body, Head and Shield stay the plain
    // art names that sprites and the old models know. `Kit` dresses a troop whose armour is not yet split into pieces.
    /// Whether the body is a woman's (packed with the face). `Gown`: she wears a gown to the ground. Drawing only.
    public bool Woman => Features >= 0 && Variety.UnpackFeatures(Features).Female;

    /// "wolf", "bear", "spider" and "wyvern" are whole beasts: the puppet draws each with its own rig and sprites
    /// (w*, b*, s*, y*), ignoring the rest of the look.
    public static readonly string[] Faces = { "man", "goblin", "wolf", "troll", "skull", "ghoul", "bear", "spider", "wyvern" };
    public bool Beast => Face is "wolf" or "bear" or "spider" or "wyvern";
    /// The sprite family of the bare head. A man's own visage is painted once, in the neutral palette ("head.v12.f/n").
    public string HeadKey => Face != "man" ? "head." + Face : Visage >= 0 ? "head.v" + Visage : "head";
    public bool NeutralHead => Face == "man" && Visage >= 0;
    // "coif": a mail hood.
    public static readonly string[] Heads = { "none", "cap", "hood", "kettle", "kettle_brimmed", "kettle_bevor", "nasal", "sallet", "sallet_visored", "sallet_crest", "sallet_bevor", "greathelm", "austere_greathelm", "greathelm_sugarloaf", "greathelm_visor", "greathelm_horns", "greathelm_wings", "greathelm_crown", "armet", "bascinet", "gjermundbu", "vendel_helm", "morion", "cabasset", "kulah", "spangen", "spangen_spectacle", "spangen_horns", "spangen_wolf", "turban", "steppe", "steppe_mask", "steppe_horns", "steppe_plumed_helm", "coif", "spike", "barbute", "barbute_crest", "furcap", "bucket", "brigand_hat", "frogmouth", "galea", "ibex", "dragon", "bearhead", "spike_turban", "litham", "corsair", "tug", "faceplate", "lion", "chapel", "greathelm_sun", "winged_sallet", "frogmouth_gilt", "winged_sallet_gilt", "morion_gilt", "galea_gilt", "ibex_gilt", "dragon_gilt", "spike_turban_gilt", "litham_gilt", "corsair_gilt", "tug_gilt", "faceplate_gilt", "chapel_gilt", "bascinet_gilt", "whitebear", "lily_armet", "rose_sallet", "tarn_cowl", "hollow_crown", "wolfsworn", "falcon_kulah", "sky_mask", "lantern_burgonet", "arsenal_pot", "wool_coif", "felt_bonnet", "sea_cap", "cervelliere", "sack_hood", "dented_pot", "half_visor", "boar_helm", "antler_helm", "war_mane", "lens_helm", "glass_visor", "lily_great", "burgonet", "feather_cap", "wolf_fur", "veil_pot", "sun_slit" };
    // Goblin kit: "rags" (bare green arms), "hide" (bare green legs), "bare" feet, "claw" hands.
    // Undead kit: "bones" (a ribcage and bare bone), "shroud" (a ghoul's grave wrappings over grey skin), "robe" (a necromancer's), "bone" feet and hands.
    // The new realms (docs/archive/WORLD.md W4): "lamellar" (rows of small plates), "deel" (a long wrapped steppe coat), "brigandine"
    // (cloth over riveted plates); the "turban" wound over a spiked cap, the fur-brimmed "steppe" helm; the tall "pavise".
    public static readonly string[] Bodies = { "tunic", "gambeson", "gambeson_fur", "mail", "mail_hauberk", "plate", "plate_fluted", "plate_surcoat", "plate_gilded", "plate_fur", "breastplate", "coatofplates", "scale", "scale_iron", "mail_fur", "lamellar_gilded", "leather", "fur", "rags", "bones", "shroud", "robe", "lamellar", "deel", "deel_fur", "brigandine", "brigandine_gilded", "muscle", "kaftan", "mirror", "jupon", "lamellar_dark", "burnous", "plate_lily", "plate_vespran", "plate_tarn", "plate_hollow", "jarl_scale", "mirror_qadir", "lamellar_khan", "plate_lantern", "jubbah", "tarn_habit", "buffcoat", "oilskin_coat", "slashed_doublet", "crag_plaid", "bear_pelt", "kazaghand", "corsair_vest", "lacquered_lamellar", "reed_cloak", "grey_plate_surcoat", "linen_doublet", "sailor_vest", "marsh_smock", "novice_habit", "padded_habit", "crag_tunic", "mariner_jerkin", "wolf_hide", "fyrd_smock", "raider_hide", "patched_gambeson", "patched_leather", "rusty_mail", "torn_tabard", "odd_plate", "war_paint", "glass_lamellar", "fire_coat", "siphon_coat", "quartered_surcoat", "half_plate", "silk_lamellar", "tug_lamellar", "boarding_jack", "scapular_plate" };
    public static readonly string[] LegsKinds = { "cloth", "mail", "splint", "plate", "furlegs", "hide", "bones", "shroud" };
    public static readonly string[] FeetKinds = { "boots", "ridingboots", "furboots", "sabatons", "bare", "bone" };
    public static readonly string[] HandsKinds = { "skin", "gauntlets", "claw", "bone" };
    public static readonly string[] Shields = { "none", "round", "round_bossed", "round_iron", "kite", "tower", "heater", "heater_gilded", "heater_quartered", "pavise", "buckler", "targe", "rotella", "dhal", "kalkan", "lantern_pavise", "tarn_kite", "sun_kalkan", "plank", "cracked_kite", "war_round", "mirror_shield", "notched_heater", "engraved_rotella", "ship_pavise", "sun_kite" };
    public static readonly string[] Weapons = Ironfield.Weapons.All.Select(w => w.Id).ToArray();
    public static bool Ranged(string weapon) => GripOf(weapon) is Grip.Bow or Grip.Crossbow;
    /// Anything that is shot or thrown, so needs ammo: bows, javelins and slings.
    public static bool Missile(string weapon) => GripOf(weapon) is Grip.Bow or Grip.Crossbow or Grip.Thrown or Grip.Sling;
    public static Grip GripOf(string weapon) => Ironfield.Weapons.Of(weapon).Grip;
}

/// A troop type from Data/troops.json: stats, place in the upgrade tree, and look.
public sealed class UnitType
{
    public string Id = "", Name = "";
    /// A culture id from Data/factions.json, "common" (open to every culture) or "wild" (creatures).
    /// "wild" is a creature (docs/archive/CREATURES.md): never recruited from a village and outside every upgrade tree.
    public string Culture = "common";
    /// A knight order's signature troop (docs/archive/KNIGHT_ORDERS.md 4.1): its order id, "" for every other troop.
    public string Order = "";
    /// "common" or "noble" (docs/pre-demo/NOBILITY.md): XP promotion never crosses from common to noble; nobles come from castles or by knighting.
    public string Stock = "common";
    public bool Noble => Stock == "noble";
    /// What a wild troop is ("goblin"); empty for men.
    public string Breed = "";
    public UnitClass Class;
    public int Tier, Cost, UpgradeXp;
    public string[] UpgradesTo = Array.Empty<string>();
    public float MaxHp, Damage, Armor, Reach, Windup, Recover, Speed, BlockChance, Range, VsMounted = 1, Pierce, Reload = 1;
    /// What covers each part of a man (`Armour.Dress`); creatures are not Regional and have flat Armor all over.
    public Cover Head, Torso, Arm, Leg;
    public bool Regional;
    /// What he wears where, in two lines: "HEAD PLATE  BODY MAIL" and "ARMS MAIL  LEGS CLOTH".
    public string CoverText => $"HEAD {Wears(Head)}  BODY {Wears(Torso)}\nARMS {Wears(Arm)}  LEGS {Wears(Leg)}";
    static string Wears(Cover c) => c.Coat == CoatKind.None ? "BARE" : c.Coat.ToString().ToUpperInvariant();
    public Cover CoverOf(HitRegion r) => !Regional ? new(Coat, Armor) : r switch { HitRegion.Head => Head, HitRegion.Arm => Arm, HitRegion.Leg => Leg, _ => Torso };
    /// A shooter's blow hand to hand, with his sidearm (`Fighter.Build`); 0 = his weapon's `Damage` (men who do not shoot,
    /// creatures). Once a shooter's knife hit as hard as his arrows: a longbowman as hard as a man-at-arms with a sword.
    public float SidearmDamage;
    /// What his blow does and what his coat is made of (Armour.cs, from his kit in `Fighter.Build`; creatures: Cut and None).
    public BlowKind Hits;
    public CoatKind Coat;
    /// What a blow hand to hand does: the sidearm's damage for a shooter, else the weapon's.
    public float MeleeDamage => SidearmDamage > 0 ? SidearmDamage : Damage;
    /// A man's Arms, Riding and Bowcraft (docs/pre-demo/KIT.md); his numbers above are built from them and his kit. Zero for creatures.
    public FighterSkills Skills;
    /// Damage against creatures (wild troops), like VsMounted against riders. Above 1, a monster's fear does not reach them.
    public float VsMonster = 1;
    /// Drill (docs/archive/MELEE.md D1) when the troop data sets it (0-1); -1: from its tier.
    public float Drill = -1;
    /// Drawn size (1 = a man). Goblins are small, bosses and trolls big.
    public float Size = 1;
    /// Creature traits (docs/archive/CREATURES.md): "craven" (breaks early, rallies again and again while its boss lives),
    /// "pack" (wolves: circle to a foe's flank before they bite), "boss" (his fall shakes every craven or pack
    /// creature of his side and stops their rallies: a goblin boss, a pack's alpha). A troll's: "sweep" (a blow hits
    /// the men beside its target too), "knockback" (throws men down and back), "fear" (unnerves foes near it),
    /// "regen" (heals when left alone a moment), "daylight" (slow and weak in sunlight, no healing), "fearless" (never routs).
    /// The undead's: "bones" (arrows do little to a skeleton), "raise" (a necromancer: raises the fallen around him
    /// to fight for him), "raised" (held up by a necromancer: falls apart when the last one of its side falls),
    /// "feed" (a ghoul: a kill heals it). The beasts' (docs/archive/MONSTERS.md): "poison" (a bite or sting that lands keeps
    /// hurting, through armour), "web" (a spider spits webs that pin the men they land on), "brood" (a brood mother lays
    /// spiderlings as she fights), "rage" (a wounded bear hits harder and faster), "flying" (a wyvern: out of reach of
    /// blades while aloft, it dives to strike and climbs away). Men's: "stakes" (longbowmen carry stakes to plant before their line, docs/archive/TERRAIN.md T6);
    /// "valour1" to "valour3" (Brevon's noble horse, BattleValourKnights.cs); "hollow1" to "hollow3" (Vespra's Black Flame foot, BattleHollow.cs).
    public string[] Traits = Array.Empty<string>();
    public static readonly string[] KnownTraits = { "craven", "boss", "pack", "sweep", "knockback", "fear", "regen", "daylight", "fearless", "bones", "raised", "raise", "feed", "stakes",
        "poison", "web", "brood", "rage", "flying",
        "trample", "boulder", "prey_bows", "seize", "gaze", "burrow", "damp", "silver_weak", "spectral", "leap", "lurk", "sallow", "harrock", "gorm",
        "thickhide", "onrush", "goring", "netter", "clings", "ridethrough1", "ridethrough2", "ridethrough3", "outrider", "hillborn", "woodwise", "sandborn", "fenborn", "ironclad", "holdfast", "valour1", "valour2", "valour3", "hollow1", "hollow2", "hollow3" };
    /// A body big enough to take more room, shove men aside and stand up to a horse (a troll).
    public bool Huge => Size >= 1.6f;
    /// Bound to its boss: loses heart when he falls.
    public bool Bound => Has("craven") || Has("pack");
    /// How much of a man this is beside the common sort (Skar warriors): more life and weight of blow, fewer to a company.
    public float Bulk = 1;
    /// How many men's places in a company one of these takes (the Eyries' horse are few: `muster` in troops.json).
    public float Muster = 1;
    public bool Has(string trait) => Traits.Length > 0 && Array.IndexOf(Traits, trait) >= 0;
    /// Has the "flying" trait (set once on load: the sim asks every tick).
    public bool Flying;
    public int Ammo;
    public bool Leader;
    /// A spear that only thrusts (the captain's boar spear): every swing is a thrust.
    public bool ThrustOnly;
    /// How this troop's blows land (docs/archive/COMPANIONS_MAGIC.md D2): tiers V-VII only, from the weapon unless troops.json
    /// names one (`attack`); StyleRank 1-3 for tiers IV-VI (0: no style).
    public AttackStyle Style;
    public int StyleRank;
    /// Passive traits (effect ids, docs/archive/COMPANIONS_MAGIC.md D3): from the archetype unless troops.json names them
    /// (`passives`); weighed by tier (`Battle.PassiveWeight`). Mods = their fixed totals; HasAura: one reaches companies.
    public string[] Passives = Array.Empty<string>();
    public Mods Mods;
    public bool HasAura;
    /// What its people's elite visibly do (BattleDoctrine.cs); it replaces the passives.
    public Doctrine Doctrine;
    /// A caster's spells (ability ids from Data/abilities.json, BattleAbilities.cs): tier IV knows one, V two, VI all three
    /// and its tradition's great working.
    public string[] Spells = Array.Empty<string>();
    public Mount? Mount;
    public Look Look = null!;

    public bool HasShield => Look.Shield != "none";
    public bool Wild => Culture == "wild";
    public UnitType Clone() => (UnitType)MemberwiseClone();

    /// A shooter who carries a second weapon (`blade` in troops.json): himself with it in his hand, and on that copy the
    /// way back to the bow. The sim swaps a company over together (BattleEyries.cs).
    [System.Text.Json.Serialization.JsonIgnore] public UnitType? Blade;
    [System.Text.Json.Serialization.JsonIgnore] public UnitType? Bowed;

    /// The other ways this troop's men are armed (`arsenal`): each is the troop with another weapon in hand, its numbers
    /// built from it. A man is dealt one when he takes the field (`Battle.Spawn`).
    [System.Text.Json.Serialization.JsonIgnore] public UnitType[] Pool = Array.Empty<UnitType>();

    UnitType? sidearmed;
    /// This shooter as he is drawn with his sidearm out (drawing only): the weapon his blows hand to hand are made with.
    [System.Text.Json.Serialization.JsonIgnore] // each copy would make its own, without end
    public UnitType Sidearmed => sidearmed ??= MakeSidearmed();
    UnitType MakeSidearmed()
    {
        var t = Clone();
        t.Look = Look with { Weapon = Blade?.Look.Weapon ?? "knife" };
        t.SidearmDamage = 0; // the drawn copy is not a shooter: nothing draws it a second time
        t.sidearmed = null;
        return t;
    }
    public override string ToString() => Name;

    // The troops the prototype battles and tests refer to by name.
    public static UnitType Shieldman => Troops.Get("manor_foot");
    public static UnitType Bowman => Troops.Get("commons_bowmen");
    public static UnitType Spearrunner => Troops.Get("shire_billmen");
    public static UnitType Lancer => Troops.Get("brevon_lancers");
    public static UnitType Captain => Troops.Get("captain");
}

/// One soldier (or the player). Positions are on the ground plane: Pos.X = world X, Pos.Y = world Z.
public sealed class Unit
{
    public UnitType Type = null!;
    public int Team;
    public bool BareHanded; // standing easy with nothing in hand (drawing only: a lord's hall)
    public bool Seated; // down on one knee for a posed scene (drawing only: the opening film)
    public Squad? Squad;
    /// The company he started the battle in (his results go back to it even after it folds into another, Battle.Merge).
    public Squad? Home;
    public bool IsPlayer, IsLeader;
    /// A companion leading his company (F3): fights in its ranks but is not one of its men (not counted in its results).
    public bool Hero;
    /// Leads a division (drawn with a pennant; his fall leaves the division without orders for a while).
    public bool Sergeant;
    /// A named man of his company (docs/archive/LEGACY.md L2): his Soldier id, 0 for the rest.
    public int SoldierId;
    /// A named man out to avenge a brother or kin (docs/archive/COMPANY.md C3): his blows land harder, and he takes more risk.
    public bool Avenging;
    /// A named man personally armed from camp baggage/loot (PF3): extra armour, HP and damage on the field.
    public bool Armed;
    /// Battle-hardened bonus from a named man's battles and banner mentions (PF3): scales his HP and damage.
    public float VeteranBonus;
    /// Enemies he has killed this battle, and whether one was a captain or a hero.
    public int Kills;
    public bool FelledLeader;
    /// A fallen named man you stood over (L8): seconds so far, and whether you got him out (wounded, not dead).
    public float Rescue;
    public bool Saved;
    public Vector2 Pos, Vel, Wish, Slot;
    public float Facing, ViewFacing; // radians on the ground plane; ViewFacing is the eased value the renderer draws
    public float Hp, Morale = 70, Stamina = 100, EnemyDist = float.MaxValue;
    /// A knight of Valour's rank (0: none, to III) and what is left of it (BattleValourKnights.cs).
    public int ValourRank;
    public float Valour;
    /// A man of the Black Flame's rank (0: none, to III), and the fire laid on him by one: its heat, its end, whose it is (BattleHollow.cs).
    public int HollowRank;
    public float ScorchDps, ScorchUntil;
    public Unit? ScorchBy;
    /// Battle time of the last wound (a troll heals only when left alone).
    public float HurtAt = -99;
    /// His last wound drew blood: false when his coat held and only the shock came through (`Armour.Bleeds`).
    public bool Bled = true;
    /// The last blow only grazed him.
    public bool Grazed;
    /// The foe you were facing when you began your swing: your blow is brought down to him (Battle.DipOf).
    public Unit? StoopTo;
    /// His weapon follows a path the sim owns, and is drawn there (creatures keep their own blows).
    public bool SwingsPaths => !Type.Wild && !Type.Flying && !Type.Huge && !Type.Look.Beast;
    /// The coat his last wound met, and where it was (null: this battle does not tell parts apart).
    public CoatKind Met;
    public HitRegion? StruckAt;
    /// A corpse a necromancer has raised: it walks again as a new man, so it is no longer drawn on the ground.
    public bool Raised;
    /// Spells on him (BattleSpells.cs): brought back once, driven off, maddened.
    public bool Mended;
    public Vector2 Shove;
    public float ShoveUntil, FrenzyUntil;
    public int Ammo;
    public UnitAction Action;
    public AttackDir Swing;
    public float ActionTimer, Cooldown, Charge, Power = 1, HitFlash, Anim;
    /// An archer's string: how far back (0-1), and when this pull began and was last held.
    public float Pull, PullSince, PullHeld = -1;
    /// Which way (world angle) he last drew on a man: a rider turns in the saddle to it (drawing only).
    public float AimYaw;
    /// The man a shooter is marking, and when he may look again if he found none (BattleShooting.cs).
    public Unit? ShotAt;
    public float LookAt;
    /// A shooter's knife is out until this time: set when he swings hand to hand, cleared when he looses (drawing only).
    public float SidearmUntil;
    /// A rider going through a company: the men passed on this run, and when the last one was (BattleEyries.cs).
    public int Passed;
    public float PassedAt = -9;
    /// When fire last bit him: overlapping fires burn a man no faster than one.
    public float BurntAt = -9;
    // CR2-CR3: 3-phase swing (Windup -> Active -> Recover), explicit directional guard, dodge & lunge footwork.
    public float WindupDuration, ActiveDuration, SwingProgress;
    public int HitCount, Hit0 = -1, Hit1 = -1, Hit2 = -1;
    public bool MassSwung; // mass-battle fast path fired its single Active check
    public AttackDir GuardDir = AttackDir.Overhead;
    public float GuardSwitchCd;
    public bool GuardBroken;
    /// Combat-only shield durability (reset every battle; never damages campaign gear).
    public float ShieldHp, ShieldMaxHp;
    public bool ShieldBroken;
    public bool HasShield => Type.HasShield && !ShieldBroken;
    public float ClashedAt = -99, BashedAt = -99;
    public float DodgeTimer, DodgeCd, LungeTimer;
    public Vector2 DodgeDir, LungeVel;
    public AttackDir LastSwing = AttackDir.Overhead;
    public bool Morphed;
    /// True during Recover when the swing bounced off a shield, parry, or plate (drives recoil pose and initiative transfer).
    public bool Bounced;
    /// Brief per-unit impact freeze (seconds, visual + action timer pause on heavy contact / parry / clash).
    public float HitStop;

    public void ClearHits() { HitCount = 0; Hit0 = Hit1 = Hit2 = -1; MassSwung = false; }
    public bool AlreadyHit(int idx) => (HitCount > 0 && Hit0 == idx) || (HitCount > 1 && Hit1 == idx) || (HitCount > 2 && Hit2 == idx);
    public void RecordHit(int idx)
    {
        if (HitCount == 0) Hit0 = idx;
        else if (HitCount == 1) Hit1 = idx;
        else if (HitCount == 2) Hit2 = idx;
        HitCount++;
    }
    /// Drawing only (the sim never reads them): when the cast this man is gathering began and fires, and where it goes.
    public float CastStart = -99, CastFire = -99;
    public Vector2 CastAim;
    public bool Charging; // player holding the attack button
    public float BlockStart; // when the player raised the guard (parries need fresh timing)
    public Unit? Target;
    /// The routing man he is running down (BattlePursuit.cs).
    public Unit? Quarry;
    /// He holds the enemy captain as his mark (docs/archive/COMPANY.md C12; counted against `Battle.MarkCap`).
    public bool OnCaptain;
    /// His nearest foe is a beast or a giant: men crowd in on those (BattleSpacing.cs).
    public bool NearBeast;
    /// The ring he stands in round a lone foe, his part in it and his place (BattleRing.cs).
    public Ring? Ring;
    public int RingTier, RingPlace, RingBlows, RingSeen;
    public float RingRest;
    /// The foe he is locked onto in a duel (BattleDuelLock.cs), since when, and when they were parted (-1: not parted).
    public Unit? Duel;
    public float DuelSince, DuelApart = -1;
    /// The ring of men round him, if any (BattleRing.cs).
    public Ring? AsFoe;
    /// His place in the ring round his own captain (docs/archive/COMPANY.md C13; -1: none).
    public int GuardSlot = -1;
    /// Sent for a standard lying on the ground (BattleStandard.cs).
    public bool ForStandard;
    public bool Dead, Fled, Routing;
    /// A blow that would kill him takes him off the field instead (a story fight's prisoner).
    public bool Yields;
    public int Routs;        // how many times this man has broken (a second rout is final)
    public float DiedAt;     // battle time of death (the fall is animated)
    public Vector2 DiedFrom; // where the killing blow came from (the body falls away from it; drawing only)
    /// Drawing only: how the killing blow felled him, where the last blow came from, when his horse fell under him.
    public Fall DiedFall;
    public Sever DiedSever;
    public Vector2 HitFrom;
    public float ThrownAt = -99;
    public int StuckArrows;  // arrows caught in the shield (drawn)
    /// How far above the ground he stands in a siege: on a walkway, a ladder, the steps (kept by the grid each tick).
    public float Lift;
    public int Index;        // place in Battle.Units (the spatial grid orders pairs by it)
    internal UnitType? RenderLookFor;
    internal Look? RenderLook;
    /// Drawing only: his body rolled once (`Physique.Of`, packed; -1 not yet).
    internal int RenderBuild = -1;
    internal float RearPeak, RearAt = -99;
    /// Drawing only: how his body moves from frame to frame (Motion.cs).
    internal Motion? Motion;
    internal Vector2 DrawVel => Motion?.Vel ?? Vel;
    internal float DrawCycle => Motion?.Cycle ?? (Mounted || Type.Look.Beast ? Anim : Anim * 0.5f);

    // Mounted state. The horse moves along Heading at Speed; the rider looks (and strikes) along Facing.
    public Mount? Horse;
    /// The men on a great beast's platform (BattleCrew.cs), and for one of them how high he stands and when he next looks.
    public Unit[]? Crew;
    public float Deck, CrewLook;
    public int Coat;                       // horse coat colour (index into Style.Coats)
    public int Palette;                    // heraldry to paint (Style.Sides index); the battle sets it per team
    public Color? Rag;                     // a brigand king's colour on his outlaws (drawing only)
    public float HorseHp, Heading, ViewHeading, Speed;
    /// Till when a horse is caught in a formed company's press (Battle.Impact): it cannot get back above a walk.
    public float BoggedUntil;
    public bool Couched, Contact, Braced, CouchSuppressed;  // lance lowered; charge contact; braced spear vs horse; manual raise
    public float CouchBlend;               // 0 = upright lance carry, 1 = fully couched horizontal (P3.2)
    public CavState Cav;
    public float CavTimer, Bogged, ImpactCd, BraceCd;
    /// Last tick's ground and slope on his pace (1 = level grass), and the slope along his way (rise a metre, negative downhill; BattleMove.cs).
    public float GroundPace = 1, Slope;
    /// His place in the company's ranks (BattleRanks.cs): kept for the battle, so a death moves only the man behind
    /// into the gap. Rank 0 is the front. -1: not placed (new, or back from a rout).
    public int Place = -1, Rank;
    /// A fixed 0-1 draw for this man: how readily he leaves the ranks when discipline is poor (low = first to go).
    public float Grit;
    /// His itch to go in without orders (0-1, BattleUrge.cs); at the top he Lunges out of the ranks alone. Hesitant: a drilled man who holds back from the blows.
    public float Urge;
    public bool Lunging, Hesitant;
    public float LungeAt = -99;
    /// His guard is up on purpose against a blow he saw coming (a drilled man's choice, BattleRanks.Guard): he blocks
    /// better, and strikes back at once if it holds.
    public bool Guard;
    /// Attack styles (BattleStyles.cs): blows struck so far (every third is a shield bash), and a riposte owed after a block.
    public int Blows;
    public bool RiposteReady;
    /// His effect totals: his troop's passives plus his company's auras (BattleEffects.cs, rebuilt every 0.5 s).
    public Mods Mods;
    /// Poison still to work (hp, dealt over a few seconds through armour) and who gave it (docs/archive/MONSTERS.md).
    public float Poison;
    public Unit? PoisonedBy;
    /// Caught in a spider's web until then: barely moves, barely guards. Spit: a spider's time until its next web.
    public float WebbedUntil = -99, Spit, RushedAt = -9;
    /// A flyer's height above the ground (metres); Climbing: it has struck and is pulling away until ClimbUntil.
    public float Altitude, ClimbUntil;
    /// The Underlain (BattleUnderlain.cs): a leap under way (-1: none), under the ground, last burnt, hammer blows taken.
    public float LeapAt = -1, BurnedAt = -99;
    public Vector2 LeapFrom, LeapTo;
    public bool Buried;
    public int HammerBlows;
    public bool Climbing;

    public bool Active => !Dead && !Fled;
    public bool Mounted => Horse != null;
    public Vector2 Dir => new(MathF.Cos(Facing), MathF.Sin(Facing));
    public Vector2 HeadingDir => new(MathF.Cos(Heading), MathF.Sin(Heading));
    public void Face(Vector2 d) { if (d.LengthSquared() > 1e-6f) Facing = MathF.Atan2(d.Y, d.X); }
}

/// A riderless horse standing on the field: the player can mount it.
public sealed class LooseHorse
{
    public Mount Mount = null!;
    public Vector2 Pos;
    public float Heading, Hp, Speed, Anim;
    public int Team, Coat;
}

/// A horse killed under its rider; `At` is the battle time it fell (the screen animates it going down).
public readonly record struct DeadHorse(Vector2 Pos, float Heading, int Team, int Coat, string Barding, float At = 0);

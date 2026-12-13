using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Ironfield;

/// `IRONFIELD_ANIM=/dir`: draws soldier, mount, and beast animations as strips of frames on a plain board and quits:
/// one row per clip, twelve frames a row, rendered through Puppet3D + Unit3D + PixelPost at 2x pixel scale. Written twice,
/// from three-quarter front (`anim-front.png`) and from the side (`anim-side.png`), for judging motion without playing.
/// Drawing only: the units here are never in a battle.
sealed class AnimSheet
{
    /// `IRONFIELD_ANIM_ZOOM=2`: the camera that much closer, for looking at a pose.
    static readonly float Zoom = float.TryParse(Environment.GetEnvironmentVariable("IRONFIELD_ANIM_ZOOM"), System.Globalization.CultureInfo.InvariantCulture, out float z) && z > 0 ? z : 1;
    static readonly int Cols = int.TryParse(Environment.GetEnvironmentVariable("IRONFIELD_ANIM_COLS"), out int n) ? Math.Clamp(n, 1, 512) : 12;
    const int PixelScale = 2, HalfW = 230, HalfH = 120, CellW = HalfW * PixelScale, CellH = HalfH * PixelScale;

    readonly GraphicsDevice gd;
    readonly Shading? sh;
    readonly Puppet puppet;
    readonly Puppet3D? puppet3D;
    readonly SkinnedMesh3D? skinnedBear, skinnedWolf;
    readonly Verts<VertexPositionColorTexture> sprites = new();
    readonly Verts<VertexPNCT> units3D = new();
    readonly AlphaTestEffect fx;
    readonly BasicEffect flat;

    AnimSheet(GraphicsDevice gd, Art art, Shading? sh)
    {
        this.gd = gd;
        this.sh = sh;
        puppet = new Puppet(art, sprites);
        var kit = sh != null ? MeshKit3D.TryLoad() : null;
        if (sh != null)
        {
            skinnedBear = SkinnedMesh3D.TryLoad(gd, "bear_skinned.skin", "bear_tex.png");
            skinnedWolf = SkinnedMesh3D.TryLoad(gd, "wolf_skinned.skin", "wolf_tex.png");
        }
        if (kit != null)
        {
            puppet3D = new Puppet3D(kit, units3D);
            puppet3D.NoteArrow = (tail, dir) => lastArrow = (tail, dir, puppet3D.Now);
        }
        fx = new AlphaTestEffect(gd) { Texture = art.Atlas, VertexColorEnabled = true, AlphaFunction = CompareFunction.Greater, ReferenceAlpha = 128 };
        flat = new BasicEffect(gd) { VertexColorEnabled = true };
    }

    /// One clip: its name and how to set the unit (and the clock) for frame k of n.
    record Clip(string Name, string Troop, Action<Unit, float> Set, string? Horse = null, float Span = 1, bool Loop = false, bool Fixed = false);

    /// A whole blow as the sim runs it: Windup, Active (the sweep, by SwingProgress), Recover.
    static Clip Swing(string name, string troop, AttackDir dir, string? horse = null, float pace = 0)
    {
        var t = Troops.Get(troop);
        const float Act = 0.16f;
        float total = t.Windup + Act + t.Recover + 0.15f;
        return new(name, troop, (u, k) =>
        {
            float s = k * total;
            u.Swing = dir; u.Vel = u.Dir * pace; u.ActiveDuration = Act;
            if (t.Flying) u.Altitude = 1.2f * (1 - Ease.InOut(Math.Clamp((s - t.Windup * 0.7f) / (t.Windup * 0.3f + Act), 0, 1))
                + Ease.InOut(Math.Clamp((s - t.Windup - Act) / t.Recover, 0, 1)));
            if (s < t.Windup) { u.Action = UnitAction.Windup; u.ActionTimer = u.WindupDuration = t.Windup; u.ActionTimer -= s; }
            else if ((s -= t.Windup) < Act) { u.Action = UnitAction.Active; u.ActionTimer = Act - s; u.SwingProgress = s / Act; }
            else if ((s -= Act) < t.Recover) { u.Action = UnitAction.Recover; u.ActionTimer = t.Recover - s; u.SwingProgress = 1; }
            else u.Action = UnitAction.None;
        }, horse, total);
    }

    /// A horse archer's whole shot, his aim `off` radians from the horse's nose, at `pace` m/s: nock, draw, hold, loose.
    static Clip HorseBow(string name, float off, float pace) => new(name, "kheshig_riders", (u, k) =>
    {
        u.Ammo = u.Type.Ammo - 1; u.EnemyDist = 20; u.Vel = u.HeadingDir * pace;
        u.ViewFacing = u.Facing = u.AimYaw = u.Heading + off;
        u.Pull = k is < 0.7f ? Math.Clamp((k - 0.35f) / 0.25f, 0, 1) : 0;
        u.Action = k is >= 0.7f and < 0.87f ? UnitAction.Recover : UnitAction.None;
        u.ActionTimer = u.Action == UnitAction.Recover ? 0.25f * (0.87f - k) / 0.17f : 0;
        u.Cooldown = k <= 0.35f ? MathF.Max(0.001f, 0.99f * (1 - k / 0.35f)) : k >= 0.87f ? 0.99f : 0;
    }, "steppe_horse", 1.6f);

    static Clip Dies(string name, string troop, float up = 0) => new(name, troop, (u, k) =>
    {
        if (k < 0.15f) { u.Vel = u.Dir * 3; u.Altitude = up; return; }
        if (!u.Dead) { u.Dead = true; u.DiedAt = 10 + k * 1.6f; u.DiedFrom = u.Pos + u.Dir + new Vector2(-u.Dir.Y, u.Dir.X) * 0.6f; u.Vel = Vector2.Zero; }
    }, Span: 1.6f);

    static Clip Goes(string name, string troop, float speed, float up = 0) =>
        new(name, troop, (u, k) => { u.Vel = u.Dir * speed; u.Altitude = up; }, Loop: true);

    static IEnumerable<Clip> Beasts()
    {
        foreach (var (id, dirs) in new[] { ("wolf", "T"), ("bear", "RO"), ("spider", "T"), ("boar", "T"), ("basilisk", "T"), ("sand_wurm", "T"), ("werewolf", "RO"), ("troll", "ROL"), ("ogre", "RO"), ("hill_giant", "L"), ("minotaur", "RO"), ("gargoyle", "RO"), ("golem", "RO"), ("sallow", "RO"), ("harrock", "RO"), ("gorm", "RO"), ("sodling", "RO"), ("whinner", "T"), ("grubber", "T"), ("wyvern", "T"), ("griffon", "T"), ("harpy", "T") })
        {
            var t = Troops.Get(id);
            float up = t.Flying ? 1.2f : 0;
            yield return Goes(id + " walk", id, 1.4f);
            yield return Goes(id + " run", id, t.Speed, up);
            foreach (char d in dirs) yield return Swing(id + " blow " + d, id, d switch { 'R' => AttackDir.Right, 'L' => AttackDir.Left, 'O' => AttackDir.Overhead, _ => AttackDir.Thrust });
            yield return Dies(id + " dies", id, up);
        }
    }

    /// Carrying with no foe near, down onto guard as one closes, and back.
    static Clip Stance(string name, string troop) => new("stance " + name, troop, (u, k) =>
        u.EnemyDist = 18 - 8 * Ease.InOut(Math.Clamp((k - 0.25f) / 0.15f, 0, 1)) + 8 * Ease.InOut(Math.Clamp((k - 0.72f) / 0.15f, 0, 1)), Span: 4);

    /// Arrows coming in from ahead: the shield goes up, holds, and comes down when they stop.
    static Clip Under(string name, string troop, float walk = 0) => new("under fire " + name, troop, (u, k) =>
    {
        u.EnemyDist = 30; u.Vel = u.Dir * walk;
        u.Squad ??= new Squad("shot at", 0) { FireSince = 10 + 0.6f, FireUntil = 10 + 3.2f };
        u.Squad.FireFrom = u.Pos + u.Dir * 40;
    }, Span: 4);

    static readonly Clip[] Clips =
    {
        Under("sword", "men_at_arms"),
        Under("axe", "raiders"),
        Under("spear", "oasis_levy"),
        Under("marching", "men_at_arms", 1.4f),
        Stance("sword", "men_at_arms"),
        Stance("axe", "clansmen"),
        Stance("spear", "shire_billmen"),
        Stance("spear and shield", "brevon_fyrd"),
        Stance("greatsword", "greatswords"),
        Stance("dane axe", "axemen"),
        Stance("halberd", "vespra_billmen"),
        Stance("pike", "league_pikes"),
        Goes("walk", "men_at_arms", 1.6f),
        Goes("run", "men_at_arms", 4.6f),
        new("idle", "men_at_arms", (u, k) => { }, Span: 6),
        Swing("sword right", "men_at_arms", AttackDir.Right),
        Swing("sword overhead", "men_at_arms", AttackDir.Overhead),
        Swing("sword thrust", "men_at_arms", AttackDir.Thrust),
        Swing("great right", "greatswords", AttackDir.Right),
        Swing("great overhead", "greatswords", AttackDir.Overhead),
        Swing("sword left", "men_at_arms", AttackDir.Left),
        Swing("axe right", "clansmen", AttackDir.Right),
        Swing("axe left", "clansmen", AttackDir.Left),
        Swing("axe overhead", "clansmen", AttackDir.Overhead),
        Swing("sabre right", "yurt_foot", AttackDir.Right),
        Swing("dane axe right", "axemen", AttackDir.Right),
        Swing("dane axe overhead", "axemen", AttackDir.Overhead),
        Swing("halberd overhead", "vespra_billmen", AttackDir.Overhead),
        Swing("halberd thrust", "vespra_billmen", AttackDir.Thrust),
        Swing("pike thrust", "league_pikes", AttackDir.Thrust),
        Swing("two-hand spear thrust", "shire_billmen", AttackDir.Thrust),
        Swing("spear+shield thrust", "oasis_levy", AttackDir.Thrust),
        Swing("spear+shield overarm", "oasis_levy", AttackDir.Overhead),
        new("block", "men_at_arms", (u, k) =>
        {
            u.Action = k is >= 0.12f and < 0.72f ? UnitAction.Block : UnitAction.None;
            u.HitStop = k >= 0.4f ? MathF.Max(0, 0.5f - k) : 0;
        }),
        new("bow", "commons_bowmen", (u, k) => { u.Ammo = 10; u.EnemyDist = 20; u.Pull = Math.Clamp((k - 0.15f) / 0.45f, 0, 1); if (k > 0.75f) { u.Pull = 0; u.Action = UnitAction.Recover; u.ActionTimer = 0.25f * (1 - (k - 0.75f) * 4); } else u.Cooldown = k < 0.15f ? 0.4f * (1 - k / 0.15f) : 0; }),
        HorseBow("horsebow front", 0, 0),
        HorseBow("horsebow left", -MathHelper.PiOver2, 0),
        HorseBow("horsebow right", 1.25f, 0),
        HorseBow("horsebow back", MathHelper.ToRadians(-150), 0),
        HorseBow("horsebow gallop left", -MathHelper.PiOver2, 7.5f),
        HorseBow("horsebow gallop back", MathHelper.ToRadians(-150), 7.5f),
        new("crossbow", "crossbowmen", (u, k) => { u.Ammo = 10; u.EnemyDist = 20;
            if (k < 0.5f) u.Cooldown = 2.0f - k * 1.5f;
            else if (k < 0.75f) u.Cooldown = 1.0f - (k - 0.5f) / 0.25f;
            else { u.Action = UnitAction.Recover; u.ActionTimer = 0.25f * (1 - (k - 0.75f) * 4); } }, Span: 2.0f),
        new("fall", "men_at_arms", (u, k) => { if (k < 0.1f) u.Action = UnitAction.Block; else if (!u.Dead) { u.Dead = true; u.DiedAt = 10 + k * 1.2f; u.DiedFall = Fall.Cut; u.DiedFrom = u.Pos + u.Dir; } }, Span: 1.2f),
        new("hit in windup", "men_at_arms", (u, k) => { u.Swing = AttackDir.Right; u.WindupDuration = 0.5f; if (k < 0.5f) { u.Action = UnitAction.Windup; u.ActionTimer = 0.5f - k; } else if (k < 0.75f) { u.Action = UnitAction.Stagger; u.ActionTimer = 0.75f - k; u.HitFlash = MathF.Max(0, 0.65f - k); } else u.Action = UnitAction.None; }, Span: 1.0f),
        new("thrown", "men_at_arms", (u, k) =>
        {
            if (k < 0.2f) return;
            if (k < 0.8f && u.Action == UnitAction.None) u.Pos -= u.Dir * 1.3f;
            u.ActionTimer = MathF.Max(0, 0.8f - k);
            u.Action = u.ActionTimer > 0 ? UnitAction.Stagger : UnitAction.None;
        }, Fixed: true),
        new("rider gallop", "paladin_knights", (u, k) => { u.Vel = u.Dir * 8.6f; u.Couched = true; }, Horse: "warhorse", Loop: true),
        new("rider trot", "reaver_horsemen", (u, k) => u.Vel = u.Dir * 4f, Horse: "warhorse", Loop: true),
        new("rider look", "reaver_horsemen", (u, k) => { u.Vel = u.Dir * 1.6f; u.Facing = u.ViewFacing = u.Heading - MathF.Cos(k * MathF.Tau) * 1.8f; }, Horse: "warhorse", Loop: true),
        Swing("rider cut", "reaver_horsemen", AttackDir.Right, "warhorse", 6.2f),
    };

    record ShowcaseItem(string Label, string Body, string Legs, string Head, int Palette, bool Tabard = false, string Face = "man", string Shield = "none", string Weapon = "none", bool Plume = false, bool Cape = false, int Visage = 1, float? CamYaw = null);

    static readonly ShowcaseItem[] Armors =
    {
        new("Tunic", "tunic", "cloth", "cap", 0),
        new("Gambeson", "gambeson", "cloth", "kettle", 0),
        new("Gambeson + Fur", "gambeson_fur", "cloth", "furcap", 4),
        new("Leather Jerkin", "leather", "cloth", "brigand_hat", 3),
        new("Jupon", "jupon", "mail", "sallet", 1),
        new("Mail + Surcoat", "mail", "mail", "nasal", 0, Tabard: true),
        new("Mail Hauberk", "mail_hauberk", "mail", "coif", 0),
        new("Mail + Fur", "mail_fur", "mail", "spangen", 4),
        new("Coat of Plates", "coatofplates", "mail", "kettle", 1),
        new("Brigandine", "brigandine", "mail", "sallet", 1),
        new("Gilded Brigandine", "brigandine_gilded", "plate", "sallet_crest", 1),
        new("Half-Plate", "breastplate", "plate", "morion", 7),
        new("Mirror Armor", "mirror", "mail", "turban", 5),
        new("Gothic Plate", "plate", "plate", "sallet_crest", 0),
        new("Fluted Plate", "plate_fluted", "plate", "armet", 0),
        new("Dark Plate", "plate_dark", "plate", "greathelm_horns", 1),
        new("Jousting Plate", "plate_lance", "plate", "bascinet", 0),
        new("Gilded Plate", "plate_gilded", "plate", "greathelm_sun", 2, Tabard: true),
        new("Plate + Surcoat", "plate_surcoat", "plate", "greathelm", 8, Tabard: true),
        new("Plate + Fur", "plate_fur", "plate", "spangen_horns", 4),
        new("Lamellar", "lamellar", "cloth", "turban", 5),
        new("Gilded Lamellar", "lamellar_gilded", "mail", "tug", 6),
        new("Dark Lamellar", "lamellar_dark", "mail", "spike_turban", 5),
        new("Scale Hauberk", "scale", "mail", "spangen", 6),
        new("Iron Scale", "scale_iron", "plate", "bascinet", 7),
        new("Northern Fur", "fur", "cloth", "bearhead", 4),
        new("Steppe Deel", "deel", "cloth", "steppe", 6),
        new("Deel + Fur", "deel_fur", "cloth", "furcap", 6),
        new("Desert Kaftan", "kaftan", "cloth", "spike_turban", 5),
        new("Caster Robe", "robe", "cloth", "hood", 0),
    };

    static readonly ShowcaseItem[] PlateShowcase =
    {
        new("Half-Plate", "breastplate", "plate", "morion", 7),
        new("Gothic Plate", "plate", "plate", "sallet_crest", 0),
        new("Fluted Maximilian", "plate_fluted", "plate", "armet", 0),
        new("Jousting Lance-Plate", "plate_lance", "plate", "bascinet", 0),
        new("Dark Iron Plate", "plate_dark", "plate", "greathelm_horns", 1),
        new("Gilded Royal Plate", "plate_gilded", "plate", "greathelm_sun", 2),
        new("Plate + Surcoat", "plate_surcoat", "plate", "greathelm", 8, Tabard: true),
        new("Nordic Plate + Fur", "plate_fur", "plate", "spangen_horns", 4),
        new("Gilded Brigandine", "brigandine_gilded", "plate", "barbute", 1),
        new("Iron Scale Plate", "scale_iron", "plate", "sallet", 7),
    };

    static readonly ShowcaseItem[] Helms =
    {
        new("Cap", "gambeson", "cloth", "cap", 0),
        new("Hood", "robe", "cloth", "hood", 0),
        new("Fur Cap", "deel", "cloth", "furcap", 6),
        new("Brigand Hat", "gambeson", "cloth", "brigand_hat", 3),
        new("Mail Coif", "mail", "mail", "coif", 0),
        new("Kettle", "mail", "mail", "kettle", 0),
        new("Nasal", "mail", "mail", "nasal", 0),
        new("Spike", "mail", "mail", "spike", 1),
        new("Spangen", "fur", "mail", "spangen", 4),
        new("Spangen Horns", "fur", "mail", "spangen_horns", 4),
        new("Bearhead", "fur", "cloth", "bearhead", 4),
        new("Sallet", "brigandine", "plate", "sallet", 1),
        new("Sallet Crest", "plate", "plate", "sallet_crest", 1),
        new("Barbute", "plate", "plate", "barbute", 7),
        new("Morion", "breastplate", "plate", "morion", 7),
        new("Bascinet", "plate", "plate", "bascinet", 0),
        new("Armet", "plate", "plate", "armet", 0),
        new("Greathelm", "plate", "plate", "greathelm", 8),
        new("Winged Greathelm", "plate_gilded", "plate", "greathelm_wings", 0),
        new("Sun Greathelm", "plate_gilded", "plate", "greathelm_sun", 8),
        new("Horned Greathelm", "plate", "plate", "greathelm_horns", 1),
        new("Dragon Helm", "plate_gilded", "plate", "dragon", 1),
        new("Steppe Helm", "deel", "cloth", "steppe", 6),
        new("Khan Tug", "lamellar", "mail", "tug", 6),
        new("Turban Helm", "lamellar", "cloth", "turban", 5),
        new("Spike Turban", "lamellar", "mail", "spike_turban", 5),
    };

    static readonly ShowcaseItem[] LoreShowcase =
    {
        new("Silver Lily", "plate_lily", "plate", "lily_armet", 0, Shield: "heater_quartered", Weapon: "longsword"),
        new("Red Rose", "plate_vespran", "plate", "rose_sallet", 1, Weapon: "greatsword", Cape: true),
        new("Knights of Tarn", "plate_tarn", "plate", "tarn_cowl", 8, Shield: "tarn_kite", Weapon: "longsword"),
        new("Hollow Crown", "plate_hollow", "plate", "hollow_crown", 1, Weapon: "greatsword", Cape: true),
        new("Wolfsworn", "jarl_scale", "mail", "wolfsworn", 4, Weapon: "daneaxe", Cape: true),
        new("Burning Falcon", "mirror_qadir", "mail", "falcon_kulah", 5, Shield: "sun_kalkan", Weapon: "scimitar"),
        new("Eternal Sky", "lamellar_khan", "splint", "sky_mask", 6, Weapon: "bow"),
        new("Lantern Co.", "plate_lantern", "splint", "lantern_burgonet", 7, Shield: "lantern_pavise", Weapon: "pike"),
        new("Qadiri Jubbah", "jubbah", "cloth", "litham", 5, Shield: "dhal", Weapon: "scimitar"),
        new("Tarn Habit", "tarn_habit", "mail", "tarn_cowl", 8, Shield: "tarn_kite", Weapon: "mace"),
        new("Arsenal Buffcoat", "buffcoat", "cloth", "morion", 7, Shield: "lantern_pavise", Weapon: "crossbow"),
    };

    public static void WriteArmorShowcase(GraphicsDevice gd, Art art, Shading? sh, string dir)
    {
        Directory.CreateDirectory(dir);
        Sky.Set(new Weather(13, 0, 0));
        var sheet = new AnimSheet(gd, art, sh);
        sheet.RenderGrid(LoreShowcase, cols: 4, halfW: 120, halfH: 140, camYaw: 0.24f, dist: 3.45f, targetY: 0.96f, eyeLift: 0.40f, Path.Combine(dir, "lore_3d_front.png"));
        sheet.RenderGrid(LoreShowcase, cols: 4, halfW: 120, halfH: 140, camYaw: 0.85f, dist: 3.45f, targetY: 0.96f, eyeLift: 0.40f, Path.Combine(dir, "lore_3d_3q.png"));
        sheet.RenderGrid(PlateShowcase, cols: 5, halfW: 112, halfH: 132, camYaw: 0.24f, dist: 3.55f, targetY: 0.95f, eyeLift: 0.42f, Path.Combine(dir, "plate_front_raw.png"));
        sheet.RenderGrid(PlateShowcase, cols: 5, halfW: 112, halfH: 132, camYaw: 0.85f, dist: 3.55f, targetY: 0.95f, eyeLift: 0.42f, Path.Combine(dir, "plate_3q_raw.png"));
        sheet.RenderGrid(Armors, cols: 6, halfW: 100, halfH: 122, camYaw: 0.18f, dist: 3.85f, targetY: 0.96f, eyeLift: 0.45f, Path.Combine(dir, "body_armor_front_raw.png"));
        sheet.RenderGrid(Armors, cols: 6, halfW: 100, halfH: 122, camYaw: 0.78f, dist: 3.85f, targetY: 0.96f, eyeLift: 0.45f, Path.Combine(dir, "body_armor_3q_raw.png"));
        sheet.RenderGrid(Helms, cols: 7, halfW: 88, halfH: 96, camYaw: 0.32f, dist: 2.35f, targetY: 1.54f, eyeLift: 0.22f, Path.Combine(dir, "helmets_raw.png"));
        var factionItems = new List<ShowcaseItem>();
        // 5 rows (armor tiers) x 9 columns (all 9 factions: Azure..Ashen Sun)!
        for (int p = 0; p < Style.Sides.Length; p++) factionItems.Add(new(Style.Sides[p].Name, "gambeson", "cloth", "kettle", p, Shield: "round", Weapon: "spear"));
        for (int p = 0; p < Style.Sides.Length; p++) factionItems.Add(new(Style.Sides[p].Name, "mail", "mail", "nasal", p, Tabard: true, Shield: "heater", Weapon: "sword"));
        for (int p = 0; p < Style.Sides.Length; p++) factionItems.Add(new(Style.Sides[p].Name, "brigandine", "mail", "sallet", p, Weapon: "halberd"));
        for (int p = 0; p < Style.Sides.Length; p++) factionItems.Add(new(Style.Sides[p].Name, "plate", "plate", "greathelm", p, Tabard: true, Shield: "heater", Weapon: "sword", Plume: true, Cape: true));
        for (int p = 0; p < Style.Sides.Length; p++) factionItems.Add(new(Style.Sides[p].Name, "plate_fluted", "plate", "armet", p, Weapon: "greatsword"));
        sheet.RenderGrid(factionItems.ToArray(), cols: Style.Sides.Length, halfW: 86, halfH: 108, camYaw: 0.45f, dist: 4.15f, targetY: 1.00f, eyeLift: 0.55f, Path.Combine(dir, "factions_raw.png"));
        Console.WriteLine($"Armor ({Armors.Length}), Helmet ({Helms.Length}) & Factions ({Style.Sides.Length}x5) showcase -> {dir}");
    }

    public static void WriteFaceShowcase(GraphicsDevice gd, Art art, Shading? sh, string dir)
    {
        Directory.CreateDirectory(dir);
        Sky.Set(new Weather(13, 0, 0));
        var sheet = new AnimSheet(gd, art, sh);
        int Vis(int skin, int hair, int style) => skin + Variety.Skins.Length * (hair + Variety.Hairs.Length * style);
        var items = new List<ShowcaseItem>();
        // 4 human styles x 6 angles/helms: Front, 3/4 Left, 3/4 Right, Profile, Kettle, Spangen
        int[] skins = { 0, 1, 2, 1 };
        int[] hairs = { 1, 2, 0, 5 }; // chestnut, brown, black, grey (veteran bald+beard!)
        for (int st = 0; st < 4; st++)
        {
            int v = Vis(skins[st], hairs[st], st);
            items.Add(new($"S{st} Front",   "gambeson", "cloth", "none",    0, Visage: v, CamYaw: 0.00f));
            items.Add(new($"S{st} 3/4 L",   "gambeson", "cloth", "none",    0, Visage: v, CamYaw: 0.55f));
            items.Add(new($"S{st} 3/4 R",   "gambeson", "cloth", "none",    0, Visage: v, CamYaw: -0.55f));
            items.Add(new($"S{st} Profile", "gambeson", "cloth", "none",    0, Visage: v, CamYaw: 1.35f));
            items.Add(new($"S{st} Kettle",  "gambeson", "cloth", "kettle",  0, Visage: v, CamYaw: 0.35f));
            items.Add(new($"S{st} Spangen", "mail",     "mail",  "spangen", 4, Visage: v, CamYaw: 0.35f));
        }
        // Row 5: 4 skin tones + 2 races, Row 6: remaining races (front & 3/4)
        items.Add(new("Skin 0", "gambeson", "cloth", "none", 0, Visage: Vis(0, 3, 0), CamYaw: 0.32f));
        items.Add(new("Skin 3", "gambeson", "cloth", "none", 5, Visage: Vis(3, 0, 1), CamYaw: 0.32f));
        items.Add(new("Goblin", "leather",  "cloth", "none", 3, Face: "goblin", CamYaw: 0.35f));
        items.Add(new("Troll",  "fur",      "cloth", "none", 3, Face: "troll",  CamYaw: 0.35f));
        items.Add(new("Skull",  "mail",     "mail",  "none", 3, Face: "skull",  CamYaw: 0.35f));
        items.Add(new("Ghoul",  "tunic",    "cloth", "none", 3, Face: "ghoul",  CamYaw: 0.35f));
        sheet.RenderGrid(items.ToArray(), cols: 6, halfW: 96, halfH: 96, camYaw: 0.32f, dist: 1.65f, targetY: 1.54f, eyeLift: 0.14f, Path.Combine(dir, "faces_raw.png"));
        Console.WriteLine($"Faces showcase ({items.Count} cells) -> {dir}");
    }

    void RenderGrid(ShowcaseItem[] items, int cols, int halfW, int halfH, float camYaw, float dist, float targetY, float eyeLift, string path)
    {
        if (sh == null || puppet3D == null) return;
        int rows = (items.Length + cols - 1) / cols;
        int hw = cols * halfW, hh = rows * halfH;
        int w = hw * PixelScale, h = hh * PixelScale;
        using var rtCol = new RenderTarget2D(gd, hw, hh, false, SurfaceFormat.Color, DepthFormat.Depth24, 0, RenderTargetUsage.PreserveContents);
        using var rtNd = new RenderTarget2D(gd, hw, hh, false, SurfaceFormat.Color, DepthFormat.None, 0, RenderTargetUsage.PreserveContents);
        using var rtOut = new RenderTarget2D(gd, w, h, false, SurfaceFormat.Color, DepthFormat.None);

        gd.SetRenderTarget(rtNd);
        gd.Clear(Color.Transparent);
        gd.SetRenderTarget(rtCol);
        gd.Clear(new Color(122, 134, 118));

        const float Facing = MathHelper.PiOver2;
        for (int i = 0; i < items.Length; i++)
        {
            int row = i / cols, col = i % cols;
            var it = items[i];
            var look = new Look(it.Head, it.Body, it.Legs, "boots", "gloves", it.Shield, it.Weapon, it.Plume, it.Cape, it.Tabard, it.Face, it.Visage);
            var ut = new UnitType { Id = "showcase", Class = UnitClass.Infantry, Size = 1f, Look = look };
            var u = new Unit { Index = 11, Palette = it.Palette, Coat = 1, Type = ut, Facing = Facing, ViewFacing = Facing, Heading = Facing, ViewHeading = Facing, EnemyDist = 20 };

            float a = Facing + (it.CamYaw ?? camYaw);
            var target = new Vector3(0, targetY, 0);
            var eye = target + new Vector3(MathF.Cos(a) * dist, eyeLift, MathF.Sin(a) * dist);
            var view = Matrix.CreateLookAt(eye, target, Vector3.Up);
            var proj = Matrix.CreatePerspectiveFieldOfView(0.55f, halfW / (float)halfH, 0.1f, 100);
            var vp = new Viewport(col * halfW, row * halfH, halfW, halfH);

            gd.SetRenderTarget(rtCol);
            gd.Viewport = vp;
            gd.Clear(ClearOptions.DepthBuffer, Color.Black, 1, 0);
            Ground(view, proj);

            units3D.N = 0;
            puppet3D.Now = 1f;
            puppet3D.Detail = 0;
            puppet3D.ExactLook = true;
            puppet3D.BeginCamera(view);
            puppet3D.TryDraw(u, 0);
            if (units3D.N == 0) continue;

            gd.SetRenderTargets(rtCol, rtNd);
            gd.Viewport = vp;
            gd.BlendState = BlendState.Opaque;
            gd.DepthStencilState = DepthStencilState.Default;
            gd.RasterizerState = RasterizerState.CullNone;
            sh.Setup(sh.Unit3D, view * proj, eye, 1f, false, 0.45f);
            sh.Unit3D.Parameters["View"].SetValue(view);
            sh.Unit3D.CurrentTechnique = sh.Unit3D.Techniques["Unit3D"];
            sh.Unit3D.CurrentTechnique.Passes[0].Apply();
            units3D.Draw(gd, PrimitiveType.TriangleList, units3D.N / 3);
        }

        sh.PixelPostTo(rtOut, rtCol, rtNd, PixelScale, Vector3.One);
        gd.SetRenderTarget(null);
        var px = new Color[w * h];
        rtOut.GetData(px);
        File.WriteAllBytes(path, SpriteDump.Png(px, w, h));
    }

    public static void Write(GraphicsDevice gd, Art art, Shading? sh, string dir, string filter)
    {
        Directory.CreateDirectory(dir);
        Sky.Set(new Weather(13, 0, 0));
        var sheet = new AnimSheet(gd, art, sh);
        var filters = filter.Split(',');
        var clips = Clips.Concat(Beasts()).Where(c => filters.Any(f => c.Name.Contains(f))).ToArray();
        if (clips.Length == 0) throw new ArgumentException($"No animations match '{filter}'");
        for (int i = 0; i < clips.Length; i++)
            if (clips[i].Loop) clips[i] = clips[i] with { Span = Motion.LoopSpan(MakeUnit(clips[i], 0, out _)) };
        if (Environment.GetEnvironmentVariable("IRONFIELD_ANIM_VIEW") is { } view)
        {
            using var index = File.CreateText(Path.Combine(dir, "clips.tsv"));
            foreach (var c in clips)
            {
                int count = Math.Max(12, (int)MathF.Round(c.Span * 30));
                string name = c.Name.Replace("+", "and").Replace(' ', '-');
                sheet.Render([c], view == "side" ? 1.45f : 0.6f, Path.Combine(dir, name + ".png"), count);
                index.WriteLine($"{name}\t{count}\t{(int)MathF.Round(c.Span * 100)}");
            }
            return;
        }
        int page = 0;
        foreach (var rows in clips.Chunk(Math.Min(48, Math.Max(1, 360 / Cols))))
        {
            string suffix = page++ == 0 ? "" : $"-{page}";
            sheet.Render(rows, 0.6f, Path.Combine(dir, $"anim-front{suffix}.png"), Cols);
            sheet.Render(rows, 1.45f, Path.Combine(dir, $"anim-side{suffix}.png"), Cols);
        }
        Console.WriteLine($"{clips.Length} clips -> {dir} ({(sheet.puppet3D != null ? "3D 2x" : "2D")}): " + string.Join(", ", clips.Select(c => c.Name)));
    }

    void Render(Clip[] clips, float camYaw, string path, int count)
    {
        int cols = count <= 32 ? count : 16, rows = (count + cols - 1) / cols;
        int w = cols * CellW, h = clips.Length * rows * CellH;
        Color[] px;
        if (sh != null && puppet3D != null)
        {
            int hw = w / PixelScale, hh = h / PixelScale;
            using var rtCol = new RenderTarget2D(gd, hw, hh, false, SurfaceFormat.Color, DepthFormat.Depth24, 0, RenderTargetUsage.PreserveContents);
            using var rtNd = new RenderTarget2D(gd, hw, hh, false, SurfaceFormat.Color, DepthFormat.None, 0, RenderTargetUsage.PreserveContents);
            using var rtOut = new RenderTarget2D(gd, w, h, false, SurfaceFormat.Color, DepthFormat.None);

            gd.SetRenderTarget(rtNd);
            gd.Clear(Color.Transparent);
            gd.SetRenderTarget(rtCol);
            gd.Clear(new Color(128, 140, 122));

            for (int row = 0; row < clips.Length; row++)
            {
                var clip = clips[row];
                var camera = Fit(clip, camYaw, count);
                Play(clip, count, (u, now, i) =>
                {
                    var anchor = clip.Fixed ? Vector2.Zero : u.Pos;
                    var target = new Vector3(anchor.X, 0, anchor.Y) + camera.Centre;
                    var eye = target + camera.Offset;
                    var view = Matrix.CreateLookAt(eye, target, Vector3.Up);
                    float travel = u.Speed * clip.Span;
                    float spacing = clip.Loop ? travel / Math.Max(1, MathF.Round(travel)) : 1;
                    Cell3D(rtCol, rtNd, row * rows + i / cols, i % cols, u, now, view, eye, anchor, spacing);
                });
            }

            sh.PixelPostTo(rtOut, rtCol, rtNd, PixelScale, Vector3.One, outlineCfg: new Vector4(0.95f, 0.85f, 0.90f, -1));
            gd.SetRenderTarget(null);
            px = new Color[w * h];
            rtOut.GetData(px);
        }
        else
        {
            using var rt = new RenderTarget2D(gd, w, h, false, SurfaceFormat.Color, DepthFormat.Depth24);
            gd.SetRenderTarget(rt);
            gd.Clear(new Color(118, 128, 112));
            for (int row = 0; row < clips.Length; row++)
                for (int col = 0; col < count; col++)
                {
                    gd.Viewport = new Viewport(col % cols * CellW, (row * rows + col / cols) * CellH, CellW, CellH);
                    gd.Clear(ClearOptions.DepthBuffer, Color.Black, 1, 0);
                    Cell2D(clips[row], col / (float)count, camYaw);
                }
            gd.SetRenderTarget(null);
            px = new Color[w * h];
            rt.GetData(px);
        }

        File.WriteAllBytes(path, SpriteDump.Png(px, w, h));
    }

    // Warm up the motion springs, then sample on exact frame boundaries, with substeps no longer than a battle tick.
    void Play(Clip c, int count, Action<Unit, float, int> sample)
    {
        var u = MakeUnit(c, 0, out _);
        lastArrow = null;
        int substeps = (int)MathF.Ceiling(c.Span * 60 / count), steps = substeps * count;
        float dt = c.Span / steps;
        for (int n = -(int)MathF.Ceiling(0.5f / dt); n < steps; n++)
        {
            c.Set(u, Math.Max(0, n) / (float)steps);
            if (n < 0 && u.Action == UnitAction.Windup) u.Action = UnitAction.None;
            u.Speed = u.Vel.Length();
            if (!u.Dead) u.Pos += u.Vel * dt;
            float now = 10 + n * dt;
            u.CouchBlend = u.Couched ? 1 : 0;
            if (n >= 0 && n % substeps == 0) sample(u, now, n / substeps);
            else Draw3D(u, now, Matrix.Identity);
        }
    }

    // Fit the full swept silhouette once, not each pose: the lens must not pump as the body moves.
    (Vector3 Centre, Vector3 Offset) Fit(Clip clip, float yaw, int count)
    {
        var unit = MakeUnit(clip, 0, out _);
        float a = MathHelper.PiOver2 + yaw;
        var back = Vector3.Normalize(new Vector3(MathF.Cos(a), 0.18f, MathF.Sin(a)));
        if (Skinned(unit))
            return (Vector3.Up * (unit.Type.Breed == "bear" ? 0.9f : 0.55f), back * ((unit.Type.Breed == "bear" ? 6.5f : 4.2f) / Zoom));
        var axes = Matrix.CreateLookAt(Vector3.Zero, -back, Vector3.Up);
        var min = new Vector3(float.MaxValue);
        var max = new Vector3(float.MinValue);
        Play(clip, count, (u, now, i) =>
        {
            var origin = clip.Fixed ? Vector3.Zero : new Vector3(u.Pos.X, 0, u.Pos.Y);
            Draw3D(u, now, axes);
            for (int j = 0; j < units3D.N; j++)
            {
                var p = Vector3.Transform(units3D.A[j].Position - origin, axes);
                min = Vector3.Min(min, p);
                max = Vector3.Max(max, p);
            }
        });
        var extent = (max - min) * 0.5f;
        float radius = MathF.Max(extent.Y, extent.X * HalfH / HalfW);
        float distance = extent.Z + radius * 1.1f / MathF.Tan(0.275f);
        return (Vector3.Transform((min + max) * 0.5f, Matrix.Transpose(axes)), back * (distance / Zoom));
    }

    static Unit MakeUnit(Clip c, float k, out float now)
    {
        const float Facing = MathHelper.PiOver2;
        var u = new Unit { Index = 3, Palette = 0, Coat = 1, Type = Troops.Get(c.Troop), Facing = Facing, ViewFacing = Facing, Heading = Facing, ViewHeading = Facing, EnemyDist = 2 };
        if (c.Horse != null) u.Horse = Troops.Mount(c.Horse);
        c.Set(u, k);
        u.Speed = u.Vel.Length();
        now = 10 + k * c.Span;
        return u;
    }

    static (Matrix view, Matrix proj, Vector3 eye) CellCamera(Unit u, float camYaw, float aspect)
    {
        const float Facing = MathHelper.PiOver2;
        bool wyvern = u.Type.Look.Face == "wyvern";
        bool brute = u.Type.Size >= 1.5f;
        bool beast = u.Type.Look.Beast;
        brute |= u.Type.Flying && u.Type.Size >= 1.4f;
        bool rider = u.Mounted;
        float dist = (wyvern || brute ? 14f : rider ? 7.6f : beast ? 6.4f : 4.7f) / Zoom;
        float y = wyvern ? 2.15f : brute ? 1.55f : rider ? 1.50f : beast ? 0.90f : Zoom > 1.5f ? 1.25f : 1.02f;
        float eyeLift = wyvern ? 1.3f : 0.9f;
        float a = Facing + camYaw;
        var target = new Vector3(u.Pos.X, y, u.Pos.Y);
        var eye = target + new Vector3(MathF.Cos(a) * dist, eyeLift, MathF.Sin(a) * dist);
        return (Matrix.CreateLookAt(eye, target, Vector3.Up), Matrix.CreatePerspectiveFieldOfView(0.55f, aspect, 0.1f, 100), eye);
    }

    bool Skinned(Unit u) => (u.Type.Breed is "wolf" or "hound" ? skinnedWolf : u.Type.Breed == "bear" ? skinnedBear : null) != null;

    (Vector3 Tail, Vector3 Dir, float Time)? lastArrow;

    void Draw3D(Unit u, float now, Matrix view)
    {
        units3D.N = 0;
        puppet3D!.Now = now;
        puppet3D.Detail = 0;
        puppet3D.BeginCamera(view);
        if (Skinned(u)) Motion.Of(u, now);
        else
        {
            puppet3D.TryDraw(u, 0);
            // In a battle the missile list takes over from the hand; here show the first few frames of flight.
            if (u.Action == UnitAction.Recover && lastArrow is { } shot && now - shot.Time < 0.14f)
            {
                var grip = Look.GripOf(u.Type.Look.Weapon);
                var tail = shot.Tail + shot.Dir * ((now - shot.Time) * 16);
                puppet3D.DrawMissile(tail + shot.Dir * (grip == Grip.Crossbow ? 0.47f : 0.75f), tail, grip, u.Palette);
            }
        }
    }

    void Cell3D(RenderTarget2D rtCol, RenderTarget2D rtNd, int row, int col, Unit u, float now, Matrix view, Vector3 eye, Vector2 anchor, float spacing)
    {
        var proj = Matrix.CreatePerspectiveFieldOfView(0.55f, HalfW / (float)HalfH, 0.1f, 100);
        var vp = new Viewport(col * HalfW, row * HalfH, HalfW, HalfH);

        gd.SetRenderTarget(rtCol);
        gd.Viewport = vp;
        gd.Clear(ClearOptions.DepthBuffer, Color.Black, 1, 0);
        Ground(view, proj, anchor, spacing);

        Draw3D(u, now, view);
        if (units3D.N == 0 && !Skinned(u)) return;

        gd.SetRenderTargets(rtCol, rtNd);
        gd.Viewport = vp;
        gd.BlendState = BlendState.Opaque;
        gd.DepthStencilState = DepthStencilState.Default;
        gd.RasterizerState = RasterizerState.CullNone;
        if (Skinned(u))
        {
            sh!.Setup(sh.SkinnedUnit3D, view * proj, eye, now, false, 0.45f);
            sh.SkinnedUnit3D.Parameters["View"]?.SetValue(view);
            var mesh = u.Type.Breed == "bear" ? skinnedBear! : skinnedWolf!;
            mesh.Now = now;
            if (u.Type.Breed == "bear") mesh.DrawBear(gd, sh, u, 0, 1, "Unit3D"); else mesh.DrawWolf(gd, sh, u, 0, 1, "Unit3D");
            return;
        }
        sh!.Setup(sh.Unit3D, view * proj, eye, now, false, 0.45f);
        sh.Unit3D.Parameters["View"].SetValue(view);
        sh.Unit3D.CurrentTechnique = sh.Unit3D.Techniques["Unit3D"];
        sh.Unit3D.CurrentTechnique.Passes[0].Apply();
        units3D.Draw(gd, PrimitiveType.TriangleList, units3D.N / 3);
    }

    void Cell2D(Clip c, float k, float camYaw)
    {
        var u = MakeUnit(c, k, out float now);
        var (view, proj, _) = CellCamera(u, camYaw, CellW / (float)CellH);
        Ground(view, proj);
        sprites.N = 0;
        puppet.Now = now;
        puppet.Begin(view);
        if (Environment.GetEnvironmentVariable("IRONFIELD_ANIM_DEBUG") == c.Name) Console.WriteLine($"{k:0.00} {Puppet.PoseOf(u, now, Ease.Hash(u.Index))}");
        puppet.Draw(u, 0);
        if (sprites.N == 0) return;
        gd.BlendState = BlendState.Opaque;
        gd.DepthStencilState = DepthStencilState.Default;
        gd.RasterizerState = RasterizerState.CullNone;
        gd.SamplerStates[0] = SamplerState.PointClamp;
        fx.World = Matrix.Identity; fx.View = view; fx.Projection = proj;
        fx.CurrentTechnique.Passes[0].Apply();
        sprites.Draw(gd, PrimitiveType.TriangleList, sprites.N / 3);
    }

    /// A flat square of turf under the unit with a cross at the origin, so drift and sliding feet show.
    void Ground(Matrix view, Matrix proj, Vector2 under = default, float spacing = 1)
    {
        float shift = under.Y % spacing;
        var g = new Color(96, 114, 80);
        var m = new Color(64, 74, 54);
        var v = new List<VertexPositionColor>();
        void Q(float x0, float z0, float x1, float z1, Color c)
        {
            v.Add(new(new(x0, 0, z0), c)); v.Add(new(new(x1, 0, z0), c)); v.Add(new(new(x0, 0, z1), c));
            v.Add(new(new(x1, 0, z0), c)); v.Add(new(new(x1, 0, z1), c)); v.Add(new(new(x0, 0, z1), c));
        }
        const float edge = 7;
        Q(-edge, -edge, edge, edge, g);
        for (int i = -7; i <= 7; i++) Q(i - 0.015f, -edge, i + 0.015f, edge, m);
        for (float z = -shift - MathF.Floor(edge / spacing) * spacing; z <= edge; z += spacing)
            if (z >= -edge) Q(-edge, z - 0.015f, edge, z + 0.015f, m);
        gd.DepthStencilState = DepthStencilState.None;
        gd.RasterizerState = RasterizerState.CullNone;
        flat.World = Matrix.CreateTranslation(under.X, 0, under.Y); flat.View = view; flat.Projection = proj;
        flat.CurrentTechnique.Passes[0].Apply();
        gd.DrawUserPrimitives(PrimitiveType.TriangleList, v.ToArray(), 0, v.Count / 3);
    }
}

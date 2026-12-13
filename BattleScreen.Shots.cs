using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace Ironfield;

/// BattleScreen: the staged screenshot script (IRONFIELD_SHOTS).
partial class BattleScreen
{
    bool shotOrders, shotHold;
    internal static int ModelProtoMode; // MODEL_PROTO (throwaway)

    void ShotScript()
    {
        if (Environment.GetEnvironmentVariable("IRONFIELD_MODEL_PROTO") == "1") { ModelProtoScript(); return; } // MODEL_PROTO (throwaway)
        var b = battle;
        var cav = b.SquadsOf(1).FirstOrDefault(s => s.Cavalry) ?? b.SquadsOf(1).First();
        if (shotIndex is >= 400 and < 900) { SpellShots(); return; }
        switch (shotIndex)
        {
            case 0 when b.Time > 0.5f:
                b.Player.Pos = new(17, -37 - Battle.Stand); b.Player.Heading = 0.35f; yaw = 0.35f; pitch = 0.12f; // beside our own lancers
                pendingShot = "field-horses"; shotIndex++; break;
            case 1 when b.Time > 2f:
                b.Player.Pos = new(0, -34 - Battle.Stand); yaw = MathHelper.PiOver2; pitch = 0.2f; aimDir = AttackDir.Right; // looking across the field
                pendingShot = "field-view"; shotIndex++; break;
            case 2 when b.Time > 3f:
                shotWheel = wheelOpen = true; wheelVec = new Vector2(60, -60);
                pendingShot = "order-wheel"; shotIndex++; break;
            case 3 when b.Time > 13f:
                shotWheel = wheelOpen = false;
                SetCommand(true); blend = 1; camFocus = cav.Centroid(); camYaw = 2.4f; camPitch = 0.55f; zoom = 26;
                selected.Add(b.Commanded.First());
                pendingShot = "command-cav-charge"; shotIndex++; break;
            case 4 when b.Time > 20f:
                camFocus = b.Centroid(0); camYaw = 1.9f; camPitch = 0.9f; zoom = 60;
                pendingShot = "command-overview"; shotIndex++; break;
            case 5 when b.Time > 20.5f && !shotOrders: // orders as pictures (docs/archive/PLAYTEST.md PT4): two companies sent at a foe, bows holding, the deck lit
            {
                shotOrders = true;
                var mine = b.Commanded.Where(q => q.Alive > 0).ToList();
                var foe = b.SquadsOf(1).Where(q => q.Alive > 0).OrderBy(q => Vector2.Distance(q.Centroid(), b.Centroid(0))).First();
                selected.Clear();
                foreach (var q in mine.Where(q => q.Units[0].Type.Ammo == 0).OrderBy(q => Vector2.Distance(q.Centroid(), b.Centroid(0))).Take(2)) { q.Order = Order.Charge; q.Target = foe; selected.Add(q); }
                if (mine.FirstOrDefault(q => q.Units[0].Type.Ammo > 0) is Squad bows) bows.FireAtWill = false;
                camFocus = b.Centroid(0); camYaw = 1.9f; camPitch = 0.9f; zoom = 60; // as the overview, so the two compare
                pendingShot = "command-orders"; break;
            }
            case 5 when b.Time > 20.5f && pendingShot == null:
                camFocus = new Vector2(0, -60); camYaw = MathHelper.PiOver2; camPitch = 0.32f; zoom = 90;
                if (b.Terrain.Layout == FieldLayout.Shore) { camFocus = new Vector2(b.Terrain.ShoreSide * 40, -40); camYaw = MathF.Atan2(0.5f, b.Terrain.ShoreSide); } // the sea on the flank in view
                pendingShot = "landscape"; shotIndex++; break;
            case 6 when b.Time > 21f && groundView != true && pendingShot == null: // after "landscape" is saved (two updates can run before a draw)
                groundView = true; camFocus = b.Centroid(0) + new Vector2(0, 25); zoom = 50; camPitch = 0.7f;
                pendingShot = "ground-map"; break; // the ground map (docs/archive/TERRAIN.md T6)
            case 6 when groundView == true && pendingShot == null:
                groundView = false; helpOpen = true;
                pendingShot = "controls"; shotIndex++; break;
            case 7 when pendingShot == null:
                helpOpen = false; b.Winner = 0; // the after-action overlay, staged as a win
                shotFrames = 0; shotIndex++; break;
            case 8 when shotFrames > 3:
                pendingShot = "battle-result"; shotIndex++; break;
            case 9 when pendingShot == null:
                Gallery();
                shotFrames = 0; shotIndex++; break;
            case 10 when shotFrames > 20:
                pendingShot = "gallery-front"; shotIndex++; break;
            case >= 11 and <= 13 when pendingShot == null:
                // Close-ups: foot, foot, horse.
                zoom = 7.5f; camPitch = 0.08f;
                camFocus = new Vector2(new[] { -5.6f, -16.8f, -31f }[shotIndex - 11], 0.6f);
                pendingShot = $"gallery-close{shotIndex - 10}"; shotIndex++; break;
            case 14 when pendingShot == null:
                foreach (var u in b.Units.Where(u => !u.IsLeader)) { u.Team = 1; u.Facing = u.Heading = 0; }
                zoom = 21; camPitch = 0.1f; camFocus = new Vector2(-19, 0);
                shotFrames = 0; shotIndex++; break;
            case 15 when shotFrames > 20:
                pendingShot = "gallery-side"; shotIndex++; break;
            case 16 when pendingShot == null:
                zoom = 7.5f; camPitch = 0.08f; camFocus = new Vector2(-31f, 0.6f);
                pendingShot = "gallery-side-close"; shotIndex++; break;
            case 17 when pendingShot == null:
                Gallery(new[] { "clansmen", "axemen", "berserkers", "greatswords", "crossbowmen", "steppe_bows" }, 4);
                shotFrames = 0; shotIndex++; break;
            case 18 when shotFrames > 20:
                pendingShot = "gallery-north"; shotIndex++; break;
            case 19 when pendingShot == null:
                zoom = 8.5f; camPitch = 0.08f; camFocus = new Vector2(-9.8f, 0.6f);
                pendingShot = "gallery-north-close"; shotIndex++; break;
            case 20 when pendingShot == null:
                Gallery(new[] { "goblin", "goblin_archer", "hobgoblin", "goblin_boss", "goblin_wolf_rider", "wolf", "dire_wolf", "troll", "war_hounds", "ogre", "beast_hunters", "manor_foot" }, 3); // creatures (docs/archive/CREATURES.md), a man for scale
                shotFrames = 0; shotIndex++; break;
            case 21 when shotFrames > 20:
                zoom = 11f; camPitch = 0.1f; camFocus = new Vector2(-9.8f, 0.6f);
                pendingShot = "gallery-goblins"; shotIndex++; break;
            case 22 when pendingShot == null:
                foreach (var u in b.Units.Where(u => !u.IsLeader)) u.Facing = u.Heading = u.ViewFacing = u.ViewHeading = 0;
                shotFrames = 0; shotIndex++; break;
            case 23 when shotFrames > 20:
                pendingShot = "gallery-creatures-side"; shotIndex++; break;
            case 24 when pendingShot == null:
                foreach (var u in b.Units.Where(u => !u.IsLeader)) u.Facing = u.Heading = u.ViewFacing = u.ViewHeading = -MathHelper.PiOver2;
                zoom = 12f; camPitch = 0.12f; camFocus = b.Units.First(u => u.Type.Id == "troll").Pos + new Vector2(-4f, 0.6f);
                shotFrames = 0; shotIndex++; break;
            case 25 when shotFrames > 20:
                pendingShot = "gallery-troll"; shotIndex++; break;
            case 26 when pendingShot == null:
                Gallery(new[] { "skeleton", "ghoul", "necromancer", "skeleton", "ghoul", "manor_foot" }, 3); // the undead (phase 5), a man for scale
                zoom = 9f; camPitch = 0.1f;
                shotFrames = 0; shotIndex++; break;
            case 27 when shotFrames > 20:
                pendingShot = "gallery-undead"; shotIndex++; break;
            case 28 when pendingShot == null:
                foreach (var u in b.Units.Where(u => !u.IsLeader)) u.Facing = u.Heading = u.ViewFacing = u.ViewHeading = 0;
                shotFrames = 0; shotIndex++; break;
            case 29 when shotFrames > 20:
                pendingShot = "gallery-undead-side"; shotIndex++; break;
            case >= 30 and <= 37 when pendingShot == null && shotIndex % 2 == 0:
                // The four realms of docs/archive/WORLD.md W3-W4, each in its own colours.
                Gallery(NewRealms[(shotIndex - 30) / 2].Troops, NewRealms[(shotIndex - 30) / 2].Palette);
                zoom = 19; camYaw = MathHelper.PiOver2 + 0.5f; camPitch = 0.14f;
                foreach (var u in battle.Units.Where(u => !u.IsLeader)) u.Facing = u.Heading = u.ViewFacing = u.ViewHeading = -0.9f; // three-quarter view
                shotFrames = 0; shotIndex++; break;
            case >= 31 and <= 37 when shotFrames > 20 && shotIndex % 2 == 1:
                pendingShot = $"gallery-{NewRealms[(shotIndex - 31) / 2].Name}"; shotIndex++; break;
            case 38 or 40 or 42 when pendingShot == null:
                PoseSheet((shotIndex - 38) / 2); shotFrames = 0; shotIndex++; break;
            case 39 or 41 or 43 when shotFrames > 3:
                pendingShot = new[] { "pose-sheet", "pose-sheet2", "pose-horses" }[(shotIndex - 39) / 2]; shotIndex++; break;
            case 44 or 46 when pendingShot == null:
                // Variety: a row of one troop, every man with his own face, and some another helm or weapon.
                Gallery(Enumerable.Repeat(shotIndex == 44 ? "manor_foot" : "brevon_fyrd", 7).ToArray());
                zoom = 12f; camPitch = 0.06f;
                shotFrames = 0; shotIndex++; break;
            case 45 or 47 when shotFrames > 20:
                pendingShot = shotIndex == 45 ? "gallery-variety" : "gallery-variety2"; shotIndex++; break;
            case 48 when pendingShot == null:
                // Armour: one man in each body armour, close up, front then side.
                Gallery(new[] { "manor_foot", "men_at_arms", "patrician_guard", "dune_skirmishers", "league_pikes", "steppe_bows", "clansmen", "rose_blades" });
                zoom = 9.5f; camPitch = 0.06f; camFocus = new Vector2(-5.6f, 0.6f);
                shotFrames = 0; shotIndex++; break;
            case 49 when shotFrames > 20:
                pendingShot = "gallery-armour"; shotIndex++; break;
            case 50 when pendingShot == null:
                camFocus = new Vector2(-16.8f, 0.6f);
                pendingShot = "gallery-armour2"; shotIndex++; break;
            case 51 when pendingShot == null:
                foreach (var u in battle.Units.Where(u => !u.IsLeader)) u.Facing = u.Heading = u.ViewFacing = u.ViewHeading = 0;
                camFocus = new Vector2(-5.6f, 0.6f);
                shotFrames = 0; shotIndex++; break;
            case 52 when shotFrames > 20:
                pendingShot = "gallery-armour-side"; shotIndex++; break;
            case 53 or 55 when pendingShot == null:
                // Melee (docs/archive/MELEE.md): three companies a side, 14 s after they charged; levies, then elites.
                Clash(shotIndex == 53 ? "brevon_fyrd" : "senate_guard"); shotFrames = 0; shotIndex++; break;
            case 54 or 56 when shotFrames > 20:
                pendingShot = shotIndex == 54 ? "clash-levies" : "clash-elites"; shotIndex++; break;
            case 57 or 59 when pendingShot == null:
                MagicScene(shotIndex == 57); shotFrames = 0; shotIndex++; break;
            case 58 or 60 when shotFrames > 12:
                pendingShot = shotIndex == 58 ? "magic-spells" : "magic-aura"; shotIndex++; break;
            case 61 or 63 or 65 when pendingShot == null:
                SpectacleScene((shotIndex - 61) / 2); shotFrames = 0; shotIndex++; break;
            case 62 or 64 or 66 when shotFrames > 12:
                pendingShot = shotIndex switch { 62 => "spectacle-night", 64 => "spectacle-breakthrough", _ => "gather-great" }; shotIndex++; break;
            case >= 67 and < 73 when shotIndex % 2 == 1 && pendingShot == null:
                WorkScene((shotIndex - 67) / 2); shotFrames = 0; shotIndex++; break;
            case >= 67 and < 73 when shotIndex % 2 == 0 && shotFrames > 12:
                pendingShot = WorkShots[(shotIndex - 68) / 2]; shotIndex = shotIndex == 72 ? 83 : shotIndex + 1; break;
            case 83 or 85 or 87 when pendingShot == null && (shotIndex > 83 || shotFrames > 30): // the first waits for the window to settle
                PoseSheet(3 + (shotIndex - 83) / 2); shotFrames = 0; shotIndex++; break;
            case 84 or 86 or 88 when shotFrames > 20:
                pendingShot = new[] { "pose-grips", "pose-shooters", "pose-stances" }[(shotIndex - 84) / 2]; shotIndex++; break;
            case >= 89 and < 97 when shotIndex % 2 == 1 && pendingShot == null:
                // The roster pass (docs/archive/ANIMATION_ROSTER.md R3-R4): each realm's own recruits and its new branches.
                Gallery(RosterShots[(shotIndex - 89) / 2].Troops, RosterShots[(shotIndex - 89) / 2].Palette);
                zoom = 24; camPitch = 0.12f;
                foreach (var u in battle.Units.Where(u => !u.IsLeader)) u.Facing = u.Heading = u.ViewFacing = u.ViewHeading = -MathHelper.PiOver2 - 0.6f; // three-quarter view
                shotFrames = 0; shotIndex++; break;
            case >= 89 and < 97 when shotIndex % 2 == 0 && shotFrames > 20:
                pendingShot = $"gallery-{RosterShots[(shotIndex - 90) / 2].Name}"; shotIndex++; break;
            case 97 when pendingShot == null:
                PoseSheet(6); shotFrames = 0; shotIndex++; break;
            case 98 when shotFrames > (shotIndex > 97 ? 20 : 30):
                pendingShot = "pose-life"; shotIndex++; break;
            case 99 or 101 when pendingShot == null:
                // The beasts of docs/archive/MONSTERS.md and the leaders of monster hosts, a man for scale; the wyvern on the wing.
                Gallery(new[] { "goblin_chief", "alpha_wolf", "spiderling", "spider", "bear", "brood_mother", "troll_elder", "ogre", "manor_foot" }, 3);
                zoom = shotIndex == 99 ? 24 : 20; camPitch = shotIndex == 99 ? 0.20f : 0.12f;
                camFocus = battle.Units.First(u => u.Type.Id == "bear").Pos + new Vector2(shotIndex == 99 ? -0.5f : -1.5f, 0.4f);
                foreach (var u in battle.Units.Where(u => !u.IsLeader))
                {
                    u.Facing = u.Heading = u.ViewFacing = u.ViewHeading = shotIndex == 99 ? -MathHelper.PiOver2 - 0.6f : 0;
                    u.Altitude = u.Type.Flying ? 2.5f : 0;
                }
                shotFrames = 0; shotIndex++; break;
            case 100 or 102 when shotFrames > 20:
                pendingShot = shotIndex == 100 ? "gallery-beasts" : "gallery-beasts-side"; shotIndex++; break;
            case 103 when pendingShot == null:
                BeastScene(); shotFrames = 0; shotIndex++; break;
            case 104 when shotFrames > 150:
                pendingShot = "beasts-fight"; shotIndex++; break;
            case 105 when shotFrames > 330:
                pendingShot = "beasts-fight-late"; shotIndex++; break;
            case 106 when pendingShot == null:
                MarkedScene(); shotFrames = 0; shotIndex++; break;
            case 107 when shotFrames > 20:
                pendingShot = "captain-marked"; shotIndex++; break;
            case 108 when pendingShot == null:
                HuntedScene(); shotFrames = 0; shotIndex++; break;
            case 109 when shotFrames > 60:
                pendingShot = "captain-hunted"; shotIndex++; break;
            case 110 or 112 or 114 when pendingShot == null:
                ArrowScene((shotIndex - 110) / 2); shotFrames = 0; shotIndex++; break;
            case 111 or 113 or 115 when shotFrames > 60:
                pendingShot = shotIndex switch { 111 => "arrows-volley", 113 => "arrows-field", _ => "arrows-ground" }; shotIndex++; break;
            case 116 when pendingShot == null: NamedScene(); shotFrames = 0; shotIndex = 200; break;
            case 200 when shotFrames > 20: pendingShot = "named-fight"; shotIndex++; break;
            case 201 when pendingShot == null: NamedScene(far: true); shotFrames = 0; shotIndex++; break;
            case 202 when shotFrames > 20: pendingShot = "named-banner"; shotIndex++; break;
            case 203 when pendingShot == null: Exit(); break;
            // Banners (docs/pre-demo/BANNERS.md; IRONFIELD_SHOTS_FROM=banners): companies under the presets, six a shot.
            case 900 or 902 or 904 or 906 when pendingShot == null: BannerScene((shotIndex - 900) / 2); shotFrames = 0; shotIndex++; break;
            case 901 or 903 or 905 or 907 when shotFrames > 20: pendingShot = $"banners-{(shotIndex - 900) / 2 + 1}"; shotIndex++; break;
            case 908 when pendingShot == null: Exit(); break;
            // IRONFIELD_SHOTS_FROM=bannercharge: every fourth frame of the charge for a GIF.
            case 910 when pendingShot == null: BannerChargeScene(); shotIndex++; break;
            case 911: if (!StepBannerChargeShots()) Exit(); break;
            // IRONFIELD_SHOTS_FROM=gunpowder: a volley's flash and balls, its smoke, the loading (BattleScreen.Gunpowder.cs).
            case 340 when pendingShot == null: GunpowderScene(); shotFrames = 0; shotIndex++; break;
            case 341 or 343 or 345 when pendingShot == null && shotFrames > 3:
                pendingShot = shotIndex switch { 341 => "gunpowder-volley", 343 => "gunpowder-smoke", _ => "gunpowder-loading" }; shotIndex++; break;
            case 342 when pendingShot == null: GunpowderRun(0.6f); shotFrames = 0; shotIndex++; break;
            case 344 when pendingShot == null: GunpowderRun(2f); camPitch = 0.12f; zoom = 7; camFocus = new Vector2(0, 0); shotFrames = 0; shotIndex++; break;
            case 346 when pendingShot == null: Exit(); break;
            case 330 when pendingShot == null: HollowScene(); shotFrames = 0; shotIndex++; break;
            case 331 when shotFrames > 40: pendingShot = "hollow-flame"; shotIndex++; break;
            case 332 when pendingShot == null: camFocus = new Vector2(-6, 2); camYaw = MathHelper.PiOver2 + 0.5f; camPitch = 0.32f; zoom = 9; shotFrames = 0; shotIndex++; break;
            case 333 when shotFrames > 30: pendingShot = "hollow-flame-close"; shotIndex++; break;
            case 334 when pendingShot == null: camFocus = new Vector2(-26, -12); camYaw = MathHelper.PiOver2 + 0.5f; camPitch = 0.3f; zoom = 10; shotFrames = 0; shotIndex++; break;
            case 335 when shotFrames > 30: pendingShot = "hollow-hungry"; shotIndex++; break;
            case 336 when pendingShot == null: Exit(); break;
            // Doctrines (docs/pre-demo/DOCTRINES.md; IRONFIELD_SHOTS_FROM=doctrines): each pilot at work, from above.
            case 150 or 152 or 154 when pendingShot == null: DoctrineScene((shotIndex - 150) / 2); shotFrames = 0; shotIndex++; break;
            case 151 or 153 or 155 when shotFrames > 20: pendingShot = shotIndex switch { 151 => "doctrine-oath", 153 => "doctrine-blood", _ => "doctrine-flight" }; shotIndex++; break;
            case 156 when pendingShot == null: Exit(); break;
            case 124 when pendingShot == null:
                // Battle planning (Pillar 2): back to deployment, a company pushed against the line, then the drop onto the captain.
                deploying = true; SetCommand(true); blend = 1; shotNoMouse = true; groundView = false;
                camFocus = new Vector2(b.Centroid(0).X, Battle.DeployFront - 10); camYaw = MathHelper.PiOver2 + 0.5f; camPitch = 0.62f; zoom = 80;
                selected.Clear();
                if (b.Commanded.FirstOrDefault() is { } ps)
                {
                    selected.Add(ps);
                    var (pa, pb) = LineEnds(ps.Anchor + new Vector2(0, 40), b.Centroid(1));
                    Distribute(pa, pb); // pushed past the line: held on it, the line glowing
                    camFocus = new Vector2(ps.Anchor.X, Battle.DeployFront - 4); camYaw = MathHelper.PiOver2 + 0.35f; camPitch = 0.7f; zoom = 55;
                }
                shotFrames = 0; shotIndex = 300; break;
            case 300 when shotFrames > 10:
                pendingShot = "planning-line"; shotIndex++; break;
            case 301 when pendingShot == null:
                selected.Clear(); BeginFight(); shotFrames = 0; shotIndex++; break;
            case 302 when shotFrames > 30:
                pendingShot = "planning-drop"; shotIndex++; break;
            case 303 when pendingShot == null && dropIn < 0:
                pendingShot = "planning-landed"; shotIndex++; break;
            case 304 when pendingShot == null: Exit(); break;
            // Pillar 3 (combat feel, camera, upright/couched lances, nearby enemy HP bars, mount prompt, skill toast): IRONFIELD_SHOTS_FROM=pillar3
            case 310 when b.Time > 0.5f:
            {
                // Shot 1: Grounded mounted OTS framing with upright lances at trot.
                var lanceType = b.Player.Type.Clone();
                lanceType.Look = lanceType.Look with { Weapon = "lance" };
                b.Player.Type = lanceType;
                b.Player.Horse ??= Troops.Mount("warhorse");
                b.Player.HorseHp = b.Player.Horse.Hp;
                b.Player.Pos = new(0, -28); b.Player.Facing = b.Player.Heading = b.Player.ViewFacing = b.Player.ViewHeading = MathHelper.PiOver2;
                b.Player.Speed = 3.5f; b.Player.Couched = false; b.Player.CouchBlend = 0f;
                foreach (var u in b.Units) if (u.Mounted && u.Team == 0 && !u.IsPlayer) { u.Couched = false; u.CouchBlend = 0f; }
                var cavA = b.AddSquad(0, UnitType.Lancer, 4, new(2.5f, -21f), 4, Vector2.UnitY);
                foreach (var u in cavA.Units) { u.Facing = u.Heading = u.ViewFacing = u.ViewHeading = MathHelper.PiOver2; u.Speed = 3f; u.Couched = false; u.CouchBlend = 0f; }
                yaw = MathHelper.PiOver2; pitch = 0.16f;
                shotFrames = 0; shotIndex++; break;
            }
            case 311 when shotFrames > 4:
                pendingShot = "p3-mounted-lances"; shotIndex++; break;
            case 312 when pendingShot == null:
            {
                // Shot 2: Couched lance charge at gallop with speed-reactive camera pullback.
                b.Player.Facing = b.Player.Heading = b.Player.ViewFacing = b.Player.ViewHeading = MathHelper.PiOver2;
                b.Player.Speed = 11.5f; b.Player.Couched = true; b.Player.CouchBlend = 1f;
                var targetLine = b.AddSquad(1, Troops.Get("brevon_fyrd"), 6, new(2.5f, -6f), 6, -Vector2.UnitY);
                foreach (var q in b.SquadsOf(0)) if (q.Cavalry) { q.Order = Order.Charge; q.Target = targetLine; }
                foreach (var u in b.Units) if (u.Mounted && u.Team == 0 && !u.IsPlayer) { u.Facing = u.Heading = u.ViewFacing = u.ViewHeading = MathHelper.PiOver2; u.Speed = 11f; u.Couched = true; u.CouchBlend = 1f; }
                yaw = MathHelper.PiOver2; pitch = 0.16f;
                shotFrames = 0; shotIndex++; break;
            }
            case 313 when shotFrames > 4:
                pendingShot = "p3-couched-charge"; shotIndex++; break;
            case 314 when pendingShot == null:
            {
                // Shot 3: Close melee with nearby enemy HP bars + live skill-up toasts.
                b.Player.Couched = false; b.Player.CouchBlend = 0f; b.Player.Speed = 0f;
                b.Player.Pos = new(0, -10); b.Player.Facing = b.Player.Heading = b.Player.ViewFacing = b.Player.ViewHeading = MathHelper.PiOver2;
                var foes = b.AddSquad(1, Troops.Get("brevon_fyrd"), 5, new(0, -6.5f), 5, -Vector2.UnitY);
                foes.Units[0].Hp = foes.Units[0].Type.MaxHp * 0.45f;
                foes.Units[1].Hp = foes.Units[1].Type.MaxHp * 0.72f;
                foes.Units[2].Hp = foes.Units[2].Type.MaxHp * 0.25f;
                foreach (var u in foes.Units.Take(3)) { u.Facing = u.Heading = MathHelper.PiOver2; b.Hit(b.Player, u, 22, false); } // their backs to you: the blows land
                foes.Units[3].Facing = MathHelper.PiOver2;
                b.Hit(b.Player, foes.Units[3], 500, false);
                b.Hit(foes.Units[4], b.Player, 20, false);
                b.SkillToasts.Clear();
                b.SkillToasts.Add(new SkillToast("Arms", 14, b.Time - 0.5f));
                b.SkillToasts.Add(new SkillToast("Riding", 11, b.Time - 0.35f));
                yaw = MathHelper.PiOver2; pitch = 0.18f;
                shotFrames = 0; shotIndex++; break;
            }
            case 315 when shotFrames > 4:
                pendingShot = "p3-melee-bars-toast"; shotIndex++; break;
            case 316 when pendingShot == null:
            {
                // Shot 4: On-foot near loose horse showing [E] MOUNT HORSE prompt + horse HP bar.
                b.Player.Type = UnitType.Captain;
                b.Player.Horse = null; b.Player.Speed = 0f;
                b.Player.Pos = new(0, -28); b.Player.Facing = b.Player.ViewFacing = MathHelper.PiOver2;
                b.SkillToasts.Clear();
                b.LooseHorses.Add(new LooseHorse { Mount = Troops.Mount("warhorse"), Hp = 115f, Pos = new(0.8f, -26.2f), Heading = 0.4f, Team = 0, Coat = 1 });
                yaw = MathHelper.PiOver2; pitch = 0.20f;
                shotFrames = 0; shotIndex++; break;
            }
            case 317 when shotFrames > 4:
                pendingShot = "p3-mount-prompt"; shotIndex++; break;
            case 318 when pendingShot == null: Exit(); break;
            // First-person shots (IRONFIELD_SHOTS_FROM=firstperson): every grip at rest, guarding and striking, the body and the horse
            // looked down at, a wound, and the moment the view changes. Each is held a few frames, for the hands are on springs.
            case 360 when b.Time > 0.3f:
                firstPerson = true;
                fpShots = FirstPersonShots(b);
                shotFrames = 0; shotIndex++; break;
            case 361:
                fpStage = fpShots![fpShot].Stage;
                fpStage(0);
                shotFrames = 0; shotIndex++; break;
            case 362 when shotFrames <= 26: fpStage!(shotFrames / 26f); break;
            case 362: fpStage!(1); pendingShot = fpShots![fpShot].Name; shotIndex++; break;
            case 363 when pendingShot == null:
                shotIndex = ++fpShot < fpShots!.Count ? 361 : 368; break;
            case 368 when pendingShot == null: Exit(); break;
            // Third-person strips (IRONFIELD_SHOTS_FROM=thirdperson): BattleScreen.ThirdPerson.cs.
            case 370 when b.Time > 0.3f: tpShots = ThirdPersonShots(b); shotIndex++; break;
            case 371: if (!StepThirdPersonShots()) Exit(); break;
            case 380 when b.Time > 0.3f: contactShots = ContactShots(b); shotIndex++; break;
            case 381: if (!StepContactShots()) Exit(); break;
            // Immersion shots (IRONFIELD_SHOTS_FROM=immersion): BattleScreen.Immersion.cs.
            case 390 when b.Time > 0.3f: immShots = ImmersionShots(b); shotIndex++; break;
            case 391: if (!StepImmersionShots()) Exit(); break;
            // First-person animation strips for GIF verification (IRONFIELD_SHOTS_FROM=fpanim): BattleScreen.FirstPerson.cs.
            case 395 when b.Time > 0.3f: fpAnimShots = FirstPersonAnimShots(b); shotIndex++; break;
            case 396: if (!StepFirstPersonAnimShots()) Exit(); break;
            // Pillar 4 (taller waving standards + flank pennons, cavalry dust plumes, braced spears, ride-down victory): IRONFIELD_SHOTS_FROM=pillar4
            case 320 when b.Time > 0.8f:
            {
                // Shot 1: Prominent waving heraldic standards & secondary flank pennons (friendly line foreground + enemy across valley).
                b.Player.Pos = new(-6f, -78f); b.Player.Facing = b.Player.Heading = b.Player.ViewFacing = b.Player.ViewHeading = MathHelper.PiOver2;
                b.Player.Speed = 0f;
                yaw = MathHelper.PiOver2; pitch = 0.14f;
                shotFrames = 0; shotIndex++; break;
            }
            case 321 when shotFrames > 6:
                pendingShot = "p4-standards-valley"; shotIndex++; break;
            case 322 when pendingShot == null:
            {
                // Shot 2: Galloping cavalry kicking up sustained warm hoof dust wakes across the field.
                var cavSq = b.AddSquad(0, UnitType.Lancer, 10, new(0, -34f), 5, Vector2.UnitY);
                cavSq.Order = Order.Charge;
                b.Player.Pos = new(-8f, -36f); b.Player.Facing = b.Player.Heading = b.Player.ViewFacing = b.Player.ViewHeading = 1.05f;
                b.Player.Speed = 11f;
                foreach (var u in cavSq.Units) { u.Speed = 11.5f; u.Heading = u.Facing = u.ViewHeading = u.ViewFacing = MathHelper.PiOver2; u.Vel = new Vector2(0, 11.5f); }
                yaw = 1.05f; pitch = 0.16f;
                shotFrames = 0; shotIndex++; break;
            }
            case 323 when shotFrames > 22:
                pendingShot = "p4-cavalry-dust"; shotIndex++; break;
            case 324 when pendingShot == null:
            {
                // Shot 3: Shield-bearing spear wall in unmistakable braced anti-cavalry posture (3/4 oblique angle shows lean + angled spears).
                b.Player.Hp = b.Player.Type.MaxHp; b.Player.Dead = false;
                b.Player.Pos = new(64.5f, -14.2f);
                var toSpears = new Vector2(60f, -8.5f) - b.Player.Pos;
                float ang = MathF.Atan2(toSpears.Y, toSpears.X);
                b.Player.Facing = b.Player.Heading = b.Player.ViewFacing = b.Player.ViewHeading = ang;
                b.Player.Speed = 0f;
                var spearSq = b.AddSquad(1, Troops.Get("league_pikes"), 8, new(60f, -8.5f), 8, -Vector2.UnitY);
                spearSq.Order = Order.Hold; spearSq.Formation = Formation.ShieldWall;
                foreach (var u in spearSq.Units) { u.Facing = u.ViewFacing = -MathHelper.PiOver2; u.Vel = Vector2.Zero; u.Braced = true; }
                yaw = ang; pitch = 0.15f;
                shotFrames = 0; shotIndex++; break;
            }
            case 325 when shotFrames > 5:
                pendingShot = "p4-braced-spears"; shotIndex++; break;
            case 326 when pendingShot == null:
            {
                // Shot 4: Live horseback Field View riding down turned, fleeing enemies under the clean VICTORY banner.
                b.Player.Hp = b.Player.Type.MaxHp; b.Player.Dead = false;
                b.Player.Horse ??= Troops.Mount("warhorse"); b.Player.HorseHp = b.Player.Horse.Hp;
                SetCommand(false); blend = 0; paused = false;
                b.Winner = 0;
                pursuing = true;
                ending = 1.2f;
                b.Player.Pos = new(60f, -20f); b.Player.Facing = b.Player.Heading = b.Player.ViewFacing = b.Player.ViewHeading = MathHelper.PiOver2;
                b.Player.Speed = 9.5f;
                foreach (var u in b.Units) if (u.Team == 1 && u.Active) { u.Routing = true; u.Morale = 0f; u.Facing = u.ViewFacing = MathHelper.PiOver2; }
                yaw = MathHelper.PiOver2; pitch = 0.15f;
                shotFrames = 0; shotIndex++; break;
            }
            case 327 when shotFrames > 20:
                b.Player.Hp = b.Player.Type.MaxHp;
                pendingShot = "p4-victory-pursuit"; shotIndex++; break;
            case 328 when pendingShot == null: Exit(); break;
            // The two views (docs/archive/PLAYTEST.md PT4, "As rebuilt"; IRONFIELD_SHOTS_FROM=hud): the fight view bare, an arm told to
            // attack, the order ring, the hold-there marker; then the command view, companies sent at a foe, one company's deck.
            case 125 when b.Time > 2f:
                b.Player.Pos = new(0, -34 - Battle.Stand); yaw = MathHelper.PiOver2; pitch = 0.2f; aimDir = AttackDir.Right;
                pendingShot = "fight-view"; shotIndex++; break;
            case 126 when pendingShot == null:
                // Horseback Command Mode (Pillar 1): left roster, selected company card, compact order bar, 3D blue banner cursor + white ground footprints.
                fieldCommand = true;
                selected.Clear();
                if (b.Commanded.FirstOrDefault(q => q.Alive > 0) is Squad firstSq) selected.Add(firstSq);
                shotNoMouse = true;
                pitch = 0.28f;
                shotGround = b.Player.Pos + new Vector2(2f, 19f);
                shotFrames = 0; shotIndex++; break;
            case 127 when shotFrames > 4:
                pendingShot = "fight-command-mode"; shotIndex++; break;
            case 128 when pendingShot == null:
                // Hovering an enemy company in horseback Command Mode: crimson 3D banner with crossed swords snapped to enemy centroid.
                if (b.SquadsOf(1).Where(q => q.Alive > 0).OrderBy(q => Vector2.Distance(q.Centroid(), b.Player.Pos)).FirstOrDefault() is Squad nearFoe)
                {
                    var foePos = nearFoe.Centroid();
                    b.Player.Pos = foePos + new Vector2(-10f, -26f);
                    shotGround = foePos;
                    var toFoe = foePos - b.Player.Pos;
                    yaw = MathF.Atan2(toFoe.Y, toFoe.X);
                    pitch = 0.20f;
                }
                shotFrames = 0; shotIndex++; break;
            case 129 when shotFrames > 4:
                pendingShot = "fight-command-attack"; shotIndex++; break;
            case 130 when pendingShot == null:
                fieldCommand = false; shotNoMouse = false; shotGround = null;
                b.Player.Pos = new(0, -34 - Battle.Stand); yaw = MathHelper.PiOver2; pitch = 0.2f;
                ListenArm(1, false); Command(Cmd.Advance);
                shotFrames = 0; shotIndex++; break;
            case 131 when shotFrames > 6:
                pendingShot = "fight-orders"; shotIndex++; break;
            case 132 when pendingShot == null:
                shotWheel = wheelOpen = true; wheelVec = new Vector2(60, -60);
                pendingShot = "fight-ring"; shotIndex++; break;
            case 133 when pendingShot == null && !shotCapWheel:
                shotWheel = wheelOpen = false; shotCapWheel = capWheel = true; wheelVec = new Vector2(60, -60); // the captain's ring, leaning to a form
                pendingShot = "fight-captain-ring"; break;
            case 133 when pendingShot == null:
                shotCapWheel = capWheel = false; wheelVec = Vector2.Zero; shotHold = true; holdHeld = 1; pitch = 0.32f; ListenArm(0, false);
                shotFrames = 0; shotIndex++; break;
            case 134 when shotFrames > 3:
                pendingShot = "fight-hold"; shotIndex++; break;
            case 135 when pendingShot == null && b.Time > 20f:
                shotHold = false; holdHeld = -1;
                SetCommand(true); blend = 1; camFocus = b.Centroid(0); camYaw = 1.9f; camPitch = 0.9f; zoom = 60; shotNoMouse = true;
                pendingShot = "command-view"; shotIndex++; break;
            case 136 when pendingShot == null:
            {
                var mine = b.Commanded.Where(q => q.Alive > 0).ToList();
                var foe = b.SquadsOf(1).Where(q => q.Alive > 0).OrderBy(q => Vector2.Distance(q.Centroid(), b.Centroid(0))).First();
                foreach (var q in mine.Where(q => q.Units[0].Type.Ammo == 0).OrderBy(q => Vector2.Distance(q.Centroid(), b.Centroid(0))).Take(2)) { q.Order = Order.Charge; q.Target = foe; selected.Add(q); }
                if (mine.FirstOrDefault(q => q.Units[0].Type.Ammo > 0) is Squad bows) bows.FireAtWill = false;
                shotFrames = 0; shotIndex++; break;
            }
            case 137 when shotFrames > 3:
                pendingShot = "command-attack"; shotIndex++; break;
            case 138 when pendingShot == null:
                selected.Clear();
                if (b.Commanded.FirstOrDefault(q => q.Alive > 0 && q.Units[0].Type.Ammo > 0) is Squad one) selected.Add(one);
                paused = true; shotFrames = 0; shotIndex++; break;
            case 139 when shotFrames > 3:
                shotMouse = hud.ButtonCentre(Cmd.FireAtWill);
                shotFrames = 0; shotIndex++; break;
            case 140 when shotFrames > 2:
                pendingShot = "command-bows"; shotIndex++; break;
            case 141 when pendingShot == null: Exit(); break;
        }
    }

    /// A live fight with the beasts: spiders and their brood mother on a shield line, a wyvern stooping on archers, a bear.
    void ModelProtoScript() // MODEL_PROTO (throwaway)
    {
        switch (shotIndex)
        {
            case 0:
                battle = Battle.Empty(77, new BattleOptions { Ground = TerrainParams.Meadow, Weather = new Weather(11.0f, 0f, 0.05f) });
                SetWorld();
                battle.Player.Pos = new Vector2(80, 80);
                battle.AddSquad(0, Troops.Get("manor_foot"), 1, Vector2.Zero, 1, -Vector2.UnitY);
                paused = true; hudHidden = true;
                SetCommand(true); blend = 1;
                camFocus = new Vector2(0, 0);
                camYaw = MathHelper.PiOver2 + 0.42f;
                camPitch = 0.14f;
                zoom = 3.0f;
                ModelProtoMode = 0;
                shotFrames = 0; shotIndex++; break;
            case 1 when shotFrames > 6:
                pendingShot = "00-current"; shotIndex++; break;
            case 2 when pendingShot == null:
                ModelProtoMode = 1; shotFrames = 0; shotIndex++; break;
            case 3 when shotFrames > 4:
                pendingShot = "01-voxel-knight"; shotIndex++; break;
            case 4 when pendingShot == null:
                ModelProtoMode = 2; shotFrames = 0; shotIndex++; break;
            case 5 when shotFrames > 4:
                pendingShot = "02-lowpoly-faceted"; shotIndex++; break;
            case 6 when pendingShot == null:
                ModelProtoMode = 3; shotFrames = 0; shotIndex++; break;
            case 7 when shotFrames > 4:
                pendingShot = "03-tabletop-pawn"; shotIndex++; break;
            case 8 when pendingShot == null:
                ModelProtoMode = 4; shotFrames = 0; shotIndex++; break;
            case 9 when shotFrames > 4:
                pendingShot = "04-layered-standee"; shotIndex++; break;
            case 10 when pendingShot == null:
                host.Exit(); break;
        }
    }

    void BeastScene()
    {
        battle = Battle.Empty(11, new BattleOptions
        {
            Ground = TerrainParams.Forest,
            Weather = new Weather(17.8f, 0f, 0.28f),
        });
        SetWorld();
        battle.AddSquad(0, Troops.Get("manor_foot"), 20, new Vector2(-6, -4), 10, Vector2.UnitY);
        battle.AddSquad(0, Troops.Get("commons_bowmen"), 12, new Vector2(10, -8), 6, Vector2.UnitY);
        battle.AddSquad(1, Troops.Get("spider"), 10, new Vector2(-6, 10), 5, -Vector2.UnitY).Order = Order.Charge;
        battle.AddSquad(1, Troops.Get("brood_mother"), 1, new Vector2(-6, 16), 1, -Vector2.UnitY).Order = Order.Charge;
        battle.AddSquad(1, Troops.Get("troll"), 1, new Vector2(2, 12), 1, -Vector2.UnitY).Order = Order.Charge;
        paused = false; hudHidden = true;
        SetCommand(true);
        blend = 1;
        camFocus = new Vector2(0, 3);
        camYaw = MathHelper.PiOver2 + 0.32f;
        camPitch = 0.28f;
        zoom = 24;
    }

    /// The roster pass's line-ups. IRONFIELD_GALLERY=id,id,... (and IRONFIELD_GALLERY_PALETTE=n) puts one of your own in front as
    /// `gallery-custom.png`: with IRONFIELD_SHOTS_FROM=roster it is the first picture the run saves.
    static (string Name, int Palette, string[] Troops)[] RosterShots =>
        Environment.GetEnvironmentVariable("IRONFIELD_GALLERY") is { Length: > 0 } ids
            ? RosterShotList.Skip(1).Prepend(("custom", int.TryParse(Environment.GetEnvironmentVariable("IRONFIELD_GALLERY_PALETTE"), out var p) ? p : 0, ids.Split(','))).ToArray()
            : RosterShotList;
    static readonly (string Name, int Palette, string[] Troops)[] RosterShotList =
    {
        ("recruits", 0, new[] { "town_crossbows", "crown_squires", "commons_bowmen", "hobilars", "taiga_trappers", "storm_squires", "steppe_herdsmen", "herd_riders", "militia_crossbows", "light_horse" }),
        ("sunward-branches", 5, new[] { "slingers", "sand_archers", "camel_scouts", "desert_riders", "qadir_spears", "sun_javelins", "naffatun", "fire_tower" }),
        ("steppe-league-branches", 6, new[] { "steppe_lancers", "kheshig", "kheshig_riders", "yurt_guards", "canal_guards", "senate_guard", "league_pikes", "league_pikes" }),
        ("order-wild-branches", 8, new[] { "pilgrim_bows", "pilgrim_riders", "hammer_brothers", "iron_hammers", "order_riders", "goblin_warlord", "wight", "death_knight" }),
    };

    static readonly (string Name, int Palette, string[] Troops)[] NewRealms =
    {
        ("sunward", 5, new[] { "oasis_levy", "qadir_foot", "ghazis", "ghulam_foot", "faris_foot", "mamluk_foot", "dune_nomads", "dune_skirmishers", "sand_raiders" }),
        ("eyries", 6, new[] { "steppe_herdsmen", "herd_riders", "steppe_bows", "kheshig_riders", "grass_skirmishers", "steppe_lancers", "yurt_foot", "yurt_guards", "kheshig_youths", "noyan_squires", "kheshig" }),
        ("saltmarsh", 7, new[] { "canal_guards", "canal_guards", "senate_guard", "league_pikes", "league_crossbows", "pavisiers", "pavisiers", "stradiots", "stradiots" }),
        ("order", 8, new[] { "order_sergeants", "hammer_brothers", "iron_hammers", "order_spears", "chapter_pikes", "order_crossbows", "vow_postulants", "order_riders", "saints_militant" }),
    };

    /// The pose sheet (docs/archive/VISUALS.md V1): one man frozen at each moment of each action along a row, so every pose can be
    /// checked in one still. Sheet 0: the melee and the march; 1: the bow, the fall and the cheer; 2: riders at a stand, walk, trot, canter and gallop, the last with his lance couched, then a horse rearing, one falling and one dead.
    void PoseSheet(int sheet)
    {
        battle = Battle.Empty(1);
        SetWorld();
        battle.Time = 20;
        var b = battle;
        float x = 0;
        Unit Add(string troop, int team = 0)
        {
            var t = Troops.Get(troop);
            x += t.Mount != null ? 2.4f : 1.25f;
            var u = b.AddSquad(team, t, 1, new Vector2(-x, 0), 1, -Vector2.UnitY).Units[0];
            u.ViewFacing = u.ViewHeading = u.Facing = u.Heading = -MathHelper.PiOver2 - 0.6f; // three-quarter view
            u.Palette = 0;
            x += t.Mount != null ? 2.4f : 1.25f;
            return u;
        }
        if (sheet == 2)
        {
            foreach (var (speed, anim) in new[] { (0f, 0f), (1.8f, 0.3f), (4f, 0.3f), (7.5f, 0.3f), (11f, 0.3f), (11f, 0.8f) })
            {
                var u = Add("vespra_lancers");
                u.Speed = speed; u.Anim = anim; u.Vel = u.HeadingDir * speed;
                if (speed > 8) u.Couched = anim > 0.5f;
            }
            frozenRear.Add(Add("vespra_lancers")); // a horse rearing at the top
            foreach (var k in new[] { 0.8f, 2f }) // a horse going down, and one lying dead
            {
                x += 2.4f;
                b.DeadHorses.Add(new DeadHorse(new Vector2(-x, 0), -MathHelper.PiOver2 - 0.6f, 0, 1, "", b.Time - k * 0.7f));
                x += 2.4f;
            }
        }
        else if (sheet == 3) GripSheet(Add);
        else if (sheet == 4) ShooterSheet(Add);
        else if (sheet == 5) StanceSheet(Add);
        else if (sheet == 6) LifeSheet(Add);
        else if (sheet == 0)
        {
            const string foot = "men_at_arms";
            Add(foot); // idle
            var w = Add(foot); w.Action = UnitAction.Windup; w.Swing = AttackDir.Right; w.ActionTimer = w.Type.Windup * 0.5f;
            w = Add(foot); w.Action = UnitAction.Windup; w.Swing = AttackDir.Overhead; w.ActionTimer = w.Type.Windup * 0.05f;
            w = Add(foot); w.Action = UnitAction.Recover; w.Swing = AttackDir.Overhead; w.ActionTimer = w.Type.Recover * 0.88f; // the strike
            w = Add(foot); w.Action = UnitAction.Recover; w.Swing = AttackDir.Right; w.ActionTimer = w.Type.Recover * 0.4f;
            w = Add(foot); w.Action = UnitAction.Block;
            w = Add(foot); w.Action = UnitAction.Stagger; w.HitFlash = 0.1f;
            w = Add(foot); w.Vel = w.Dir * 1.4f; w.Anim = 0.5f; // walking
            w = Add(foot); w.Vel = w.Dir * 4.5f; w.Anim = 0.5f; // running
            w = Add(foot); w.Routing = true; w.Vel = w.Dir * 4f; w.Anim = 1.5f;
        }
        else
        {
            const string foot = "men_at_arms";
            var a = Add("longbowmen"); a.Ammo = 10; a.EnemyDist = 20; a.Cooldown = 1.0f; // nocking
            a = Add("longbowmen"); a.Ammo = 10; a.EnemyDist = 20; a.Cooldown = 0.05f; // full draw
            a = Add("longbowmen"); a.Action = UnitAction.Recover; a.Ammo = 10; // the release
            foreach (var k in new[] { 0.5f, 0.9f }) // hand to hand: the knife is out
            {
                a = Add("longbowmen"); a.Ammo = 10; a.Action = UnitAction.Windup; a.Swing = AttackDir.Right; a.ActionTimer = a.Type.Windup * k; a.SidearmUntil = b.Time + 5;
            }
            foreach (var k in new[] { 0.35f, 0.7f })
            {
                var d = Add(foot); d.Dead = true; d.DiedAt = b.Time - k * 0.6f; d.DiedFrom = d.Pos + d.Dir * 2; // falling back
            }
            var dead = Add(foot); dead.Dead = true; dead.DiedAt = 0; dead.DiedFrom = dead.Pos + dead.Dir * 2;
            var cheer = Add(foot, 1); cheer.Palette = 0; b.Winner = 1; // the battle won: he cheers
        }
        paused = hudHidden = true;
        SetCommand(true);
        blend = 1;
        camFocus = new Vector2(-x / 2, 0.6f);
        camYaw = MathHelper.PiOver2;
        camPitch = 0.1f;
        zoom = x * 0.8f;
    }

    /// Sheet 3: how each grip swings (docs/archive/ANIMATION_ROSTER.md A1): a two-hander, a pike, a spear over a shield, a sword from the saddle.
    static void GripSheet(Func<string, int, Unit> add)
    {
        void Swing(string troop, AttackDir dir, UnitAction act, float k)
        {
            var w = add(troop, 0); w.Action = act; w.Swing = dir;
            w.ActionTimer = (act == UnitAction.Windup ? w.Type.Windup : w.Type.Recover) * k;
        }
        add("greatswords", 0);
        Swing("greatswords", AttackDir.Right, UnitAction.Windup, 0.1f);
        Swing("greatswords", AttackDir.Right, UnitAction.Recover, 0.88f);
        Swing("greatswords", AttackDir.Overhead, UnitAction.Windup, 0.05f);
        Swing("greatswords", AttackDir.Overhead, UnitAction.Recover, 0.85f);
        add("greatswords", 0).Action = UnitAction.Block;
        add("league_pikes", 0);
        Swing("league_pikes", AttackDir.Thrust, UnitAction.Windup, 0.1f);
        Swing("league_pikes", AttackDir.Thrust, UnitAction.Recover, 0.85f);
        Swing("vespra_billmen", AttackDir.Overhead, UnitAction.Windup, 0.05f);
        Swing("vespra_billmen", AttackDir.Overhead, UnitAction.Recover, 0.85f);
        Swing("dune_skirmishers", AttackDir.Overhead, UnitAction.Recover, 0.85f);
        Swing("sand_raiders", AttackDir.Thrust, UnitAction.Windup, 0.1f);
        Swing("sand_raiders", AttackDir.Thrust, UnitAction.Recover, 0.85f);
    }

    /// Sheet 4: crossbows, casters, javelins and slings (A3).
    void ShooterSheet(Func<string, int, Unit> add)
    {
        float now = battle.Time;
        Unit Shot(string troop, float cooldown, bool loosed = false)
        {
            var u = add(troop, 0);
            u.Ammo = 5; u.EnemyDist = 18; u.Cooldown = cooldown;
            if (loosed) { u.Action = UnitAction.Recover; u.ActionTimer = 0.12f; }
            return u;
        }
        add("crossbowmen", 0); // carried
        Shot("crossbowmen", 3.0f); // spanning
        Shot("crossbowmen", 0.5f); // coming up
        Shot("crossbowmen", 0.02f); // aimed
        Shot("crossbowmen", 4f, true); // the kick
        add("sun_javelins", 0);
        Shot("sun_javelins", 0.25f); // drawn back
        Shot("sun_javelins", 2f, true); // thrown
        foreach (var (from, fire) in new[] { (-99f, -99f), (-1f, 1.2f), (-2.2f, -0.12f) }) // standing, gathering, the release
        {
            var c = add("hedge_witches", 0);
            c.CastStart = now + from; c.CastFire = now + fire;
        }
        if (Troops.All.Any(t => t.Id == "slingers"))
        {
            Shot("slingers", 1.5f); // ready
            Shot("slingers", 0.3f); // whirling
            Shot("slingers", 2f, true); // let fly
        }
    }

    /// Sheet 5: stances in a line (A2, A4).
    void StanceSheet(Func<string, int, Unit> add)
    {
        var w = add("men_at_arms", 0); w.Squad!.Formation = Formation.ShieldWall; // locked behind the shield
        w = add("league_pikes", 0); w.EnemyDist = 7; w.Rank = 0; // points set, front rank
        w = add("league_pikes", 0); w.EnemyDist = 7; w.Rank = 3; // a rear rank holds his pike up
        w = add("vespra_billmen", 0); w.EnemyDist = 7; w.Rank = 0;
        foreach (var troop in new[] { "longbowmen", "crossbowmen" })
        {
            w = add(troop, 0); w.Ammo = 10; w.EnemyDist = 20; w.Cooldown = troop == "crossbowmen" ? 0.02f : 0.1f;
            var sq = w.Squad!; sq.Columns = 2; // one of a front rank of two with men behind: he kneels
            sq.Alive = 4; w.Rank = 0;
        }
        w = add("men_at_arms", 0); w.Facing = w.ViewFacing + 1.2f; // turning on the spot: he steps round
        w = add("greatswords", 0); w.Action = UnitAction.Recover; w.Swing = AttackDir.Overhead; w.ActionTimer = w.Type.Recover * 0.85f; // the weight goes down into it
        w = add("men_at_arms", 0); w.Vel = w.Dir * 4.5f; w.Anim = 0.5f; // running: the knee comes up behind
        w = add("men_at_arms", 0); w.Vel = w.Dir * 4.5f; w.Anim = 1.5f;
    }

    /// Sheet 6: idle life, reactions, riders and falls (docs/archive/ANIMATION_ROSTER.md A5-A6): the three idles, a flinch from a blow on
    /// his left, a rider thrown as his horse falls, a horse archer shooting back, a horse pawing, then a man spun by a cut,
    /// folded over a thrust, flung by a troll, and a rider sliding from the saddle.
    void LifeSheet(Func<string, int, Unit> add)
    {
        var b = battle;
        Unit AtEase(string troop, int kind)
        {
            var u = add(troop, 0);
            u.EnemyDist = float.MaxValue;
            for (int i = 1000; i < 100000; i++) // find a man whose idle at this moment is `kind`, fully taken up
                if (Puppet.IdleOf(i, b.Time) is var (k, w) && k == kind && w > 0.99f) { u.Index = i; break; }
            return u;
        }
        AtEase("league_pikes", 1);
        AtEase("greatswords", 1);
        AtEase("men_at_arms", 1);
        AtEase("men_at_arms", 2);
        AtEase("men_at_arms", 3);
        var w = add("men_at_arms", 0); w.HitFlash = 0.09f; w.HitFrom = w.Pos + new Vector2(MathF.Sin(w.Facing), -MathF.Cos(w.Facing)) * 2; // struck from his left
        w = add("men_at_arms", 0); w.ThrownAt = b.Time - 0.25f; // his horse fell under him
        w = add("steppe_bows", 0); w.Ammo = 10; w.EnemyDist = 20; w.Cooldown = 0.05f; w.Facing = w.ViewFacing = w.Heading + 2.6f; // a shot back over the tail
        w = add("vespra_lancers", 0); // a horse pawing the ground
        for (int i = 1000; i < 100000; i++) if (Puppet.HorseIdle(Ease.Hash(i), b.Time) is (2, > 0.05f and < 0.09f)) { w.Index = i; break; }
        foreach (var (fall, k) in new[] { (Ironfield.Fall.Cut, 0.5f), (Ironfield.Fall.Thrust, 0.6f), (Ironfield.Fall.Flung, 0.5f), (Ironfield.Fall.Saddle, 0.5f) })
        {
            var d = add(fall == Ironfield.Fall.Saddle ? "vespra_lancers" : "men_at_arms", 0);
            d.DiedFall = fall;
            d.DiedFrom = fall == Ironfield.Fall.Cut ? d.Pos + new Vector2(-MathF.Sin(d.Facing), MathF.Cos(d.Facing)) * 2 : d.Pos + d.Dir * 2;
            if (fall == Ironfield.Fall.Saddle) { d.Horse = null; d.Pos -= new Vector2(-d.HeadingDir.Y, d.HeadingDir.X); }
            d.Dead = true;
            d.DiedAt = b.Time - k * (fall switch { Ironfield.Fall.Saddle => 0.75f, Ironfield.Fall.Flung => 0.6f, _ => 0.45f + Ease.Hash(d.Index) * 0.3f });
        }
    }

    /// The Black Flame at work (BattleHollow.cs; IRONFIELD_SHOTS_FROM=hollow): a company of Hollow Knights and one of Squires in the thick of it,
    /// burning the levies they fight, and a company of Cadets left standing far from any blow until its flame has sunk. The sim runs on
    /// as the shots are taken, since the fire is drawn only while it does.
    void HollowScene()
    {
        battle = Battle.Empty(31);
        SetWorld();
        var b = battle;
        var fyrd = Troops.Get("brevon_fyrd");
        var knights = b.AddSquad(0, Troops.Get("hollow_knights"), 8, new Vector2(-6, -3), 4, Vector2.UnitY);
        var squires = b.AddSquad(0, Troops.Get("hollow_squires"), 12, new Vector2(6, -3), 6, Vector2.UnitY);
        b.AddSquad(0, Troops.Get("signorial_cadets"), 8, new Vector2(-26, -12), 4, Vector2.UnitY); // far from the fight: it goes hungry
        var foeA = b.AddSquad(1, fyrd, 30, new Vector2(-6, 7), 6, -Vector2.UnitY);
        var foeB = b.AddSquad(1, fyrd, 30, new Vector2(6, 7), 6, -Vector2.UnitY);
        knights.Order = squires.Order = foeA.Order = foeB.Order = Order.Charge;
        (knights.Target, squires.Target, foeA.Target, foeB.Target) = (foeA, foeB, knights, squires);
        for (int i = 0; i < 60 * 9; i++) { b.Update(1 / 60f); Effects(1 / 60f); LeaveMarks(); Trample(); }
        foreach (var u in b.Units) { u.ViewFacing = u.Facing; u.ViewHeading = u.Heading; }
        paused = false;
        hudHidden = shotNoMouse = true;
        SetCommand(true);
        blend = 1;
        camFocus = new Vector2(0, 1);
        camYaw = MathHelper.PiOver2 + 0.5f;
        camPitch = 0.4f;
        zoom = 17;
    }

    /// Three companies of `troop` a side charge each other; the sim runs 14 s, then the view is held from above one flank.
    void Clash(string troop)
    {
        battle = Battle.Empty(7);
        SetWorld();
        var b = battle;
        var t = Troops.Get(troop);
        var mine = new List<Squad>();
        var theirs = new List<Squad>();
        for (int i = -1; i <= 1; i++)
        {
            mine.Add(b.AddSquad(0, t, 24, new Vector2(i * 14, -14), 8, Vector2.UnitY));
            theirs.Add(b.AddSquad(1, t, 24, new Vector2(i * 14, 14), 8, -Vector2.UnitY));
        }
        for (int i = 0; i < 3; i++) { mine[i].Order = theirs[i].Order = Order.Charge; mine[i].Target = theirs[i]; theirs[i].Target = mine[i]; }
        for (int i = 0; i < 60 * 14; i++) { b.Update(1 / 60f); Effects(1 / 60f); LeaveMarks(); Trample(); } // as in play: blood, sparks, trodden ground
        foreach (var u in b.Units) { u.ViewFacing = u.Facing; u.ViewHeading = u.Heading; }
        paused = hudHidden = true;
        SetCommand(true);
        blend = 1;
        camFocus = Vector2.Zero;
        camYaw = MathHelper.PiOver2 + 0.35f;
        camPitch = 0.6f;
        zoom = 19;
    }

    /// The enemy sees you (docs/archive/COMPANY.md C12), staged for a shot: a famed captain on foot with his men either side, a rabble
    /// coming at him from the front, a veteran company sending its best man, and one foe behind (an edge mark). Field view.
    void MarkedScene()
    {
        battle = Battle.Empty(14, new BattleOptions { Renown = 500, AuraTier = 3 });
        SetWorld();
        var b = battle;
        b.Player.Pos = Vector2.Zero;
        b.Player.Facing = b.Player.Heading = MathHelper.PiOver2;
        b.AddSquad(0, Troops.Get("men_at_arms"), 8, new Vector2(-7, 0), 4, Vector2.UnitY);
        b.AddSquad(0, Troops.Get("men_at_arms"), 8, new Vector2(7, 0), 4, Vector2.UnitY);
        b.AddSquad(1, Troops.Get("brevon_fyrd"), 1, new Vector2(1, -4), 1, Vector2.UnitY).Drill = 0.1f; // behind you: an edge mark
        var mob = b.AddSquad(1, Troops.Get("brevon_fyrd"), 10, new Vector2(-2, 7), 5, -Vector2.UnitY);
        mob.Drill = 0.1f;
        var vets = b.AddSquad(1, Troops.Get("men_at_arms"), 8, new Vector2(5, 9), 4, -Vector2.UnitY);
        vets.Drill = 0.7f;
        for (int i = 0; i < 50; i++) b.Update(1 / 60f);
        foreach (var u in b.Units) { u.ViewFacing = u.Facing; u.ViewHeading = u.Heading; }
        paused = true;
        hudHidden = false;
        SetCommand(false);
        blend = 0;
        yaw = MathHelper.PiOver2;
        pitch = 0.18f;
    }

    /// One pilot doctrine at work: the oath before a charge, blood called in, riders feigning.
    void DoctrineScene(int which)
    {
        battle = Battle.Empty(21 + which);
        SetWorld();
        var b = battle;
        b.Player.Pos = new(-30, -10);
        var mine = b.AddSquad(0, Troops.Get(which switch { 0 => "senate_guard", 1 => "ulfhednar", _ => "kheshig" }), which == 2 ? 10 : 18, Vector2.Zero, which == 2 ? 5 : 9, Vector2.UnitY);
        var foe = b.AddSquad(1, Troops.Get("brevon_fyrd"), 18, new(0, which == 1 ? 4 : 14), 9, -Vector2.UnitY);
        b.Update(1 / 60f);
        if (which == 1) foreach (var u in mine.Units.Take(6).ToList()) { foe.Units[0].Pos = u.Pos + Vector2.UnitY; b.Kill(u, foe.Units[0]); }
        if (which == 2) b.FeignFlight(mine);
        for (int i = 0; i < (which == 2 ? 120 : 45); i++) b.Update(1 / 60f);
        foreach (var u in b.Units) { u.ViewFacing = u.Facing; u.ViewHeading = u.Heading; }
        paused = true;
        hudHidden = false;
        SetCommand(true);
        blend = 1;
        selected.Clear();
        selected.Add(mine);
        camFocus = mine.Center + new Vector2(0, 3);
        camYaw = MathHelper.PiOver2 + 0.4f;
        camPitch = 0.7f;
        zoom = which == 2 ? 36 : 24;
        shotNoMouse = true;
        groundView = false;
    }

    /// Six companies side by side facing the camera, each under a preset, for the banners' shots.
    void BannerScene(int page)
    {
        var all = BannerPresets.All;
        var mine = Enumerable.Range(0, 6).Select(i => new Company(i % 2 == 0 ? "men_at_arms" : "brevon_fyrd", 5, "infantry", 20 + i, "Company", Streamers: i, Fringe: i % 3 == 0)).ToList();
        Battle.ArmsForShots = s => s.Company is { } c && c.Id >= 20 ? Style.Sides[page] with { Design = all[(page * 6 + c.Id - 20) % all.Length].Design } : Style.Sides[page];
        battle = new Battle(16, new ArmySpec("mine", 0, mine), new ArmySpec("theirs", 0, new List<Company> { new("brevon_fyrd", 5, "infantry", 9) }), new BattleOptions());
        SetWorld();
        var b = battle;
        b.Player.Pos = new Vector2(0, -20);
        b.Player.Facing = b.Player.Heading = MathHelper.PiOver2;
        int n = 0;
        foreach (var s in b.SquadsOf(0).Where(s => s.Company?.Id >= 20))
        {
            float x = (n++ - 2.5f) * 3.6f;
            for (int i = 0; i < s.Units.Count; i++)
            {
                var u = s.Units[i];
                u.Pos = new Vector2(x + (i - 2) * 0.75f, -9 + (i == 0 ? 0.4f : 0));
                u.Facing = u.Heading = u.ViewFacing = u.ViewHeading = -MathHelper.PiOver2;
            }
        }
        foreach (var u in b.Units) if (u.Team == 1) u.Pos = new Vector2(0, 90);
        paused = true;
        hudHidden = true;
        SetCommand(false);
        blend = 0;
        yaw = MathHelper.PiOver2;
        pitch = -0.02f;
    }

    int bannerFrame;
    Squad? bannerSquad;

    /// Stagger the riders and their strides so each pennant is visible against the sky.
    void BannerChargeScene()
    {
        battle = Battle.Empty(16, new BattleOptions());
        SetWorld();
        var b = battle;
        b.Player.Pos = new Vector2(0, -80);
        bannerSquad = b.AddSquad(0, Troops.Get("brevon_lancers"), 4, new Vector2(0, -10), 4, Vector2.UnitX);
        bannerSquad.Order = Order.Hold;
        bannerFrame = 0;
        paused = true;
        hudHidden = true;
        SetCommand(true);
        blend = 1;
        selected.Clear();
        camFocus = new Vector2(0, -9);
        camYaw = MathHelper.PiOver2 + 0.12f;
        camPitch = 0.16f;
        zoom = 17f;
        shotNoMouse = true;
    }

    /// One frame of the banner charge: 24 frames, one every fourth, the camera keeping pace with the company.
    bool StepBannerChargeShots()
    {
        if (pendingShot != null) return true;
        const int Frames = 92, Every = 4;
        if (bannerFrame > Frames || bannerSquad == null) return false;
        float t = bannerFrame / 60f;
        battle.Time = 10 + t;
        const float Pace = 7.2f;
        float sum = 0;
        for (int i = 0; i < bannerSquad.Units.Count; i++)
        {
            var u = bannerSquad.Units[i];
            u.Pos = new Vector2(-5.4f + i * 3.6f + Pace * t, -10.5f + (i % 2) * 0.9f);
            u.Facing = u.Heading = u.ViewFacing = u.ViewHeading = 0;
            u.Speed = Pace;
            u.Vel = new Vector2(Pace, 0f);
            u.Couched = false;
            u.CouchBlend = 0.04f + i * 0.055f;
            u.Anim = i * 0.23f + t * Pace / Gait.Of(u, Pace).Length;
            sum += u.Pos.X;
        }
        camFocus = new Vector2(sum / bannerSquad.Units.Count + 0.5f, -10f);
        if (bannerFrame % Every == 0) pendingShot = $"banners-charge-{bannerFrame / Every:000}";
        bannerFrame++;
        return true;
    }

    /// Named men in the fight (docs/archive/COMPANY.md C6), staged for a shot: your company's banner with three honours and the
    /// fringe, one man out for vengeance and a lad among the marks, a man hard pressed (the alert) and two of them speaking.
    /// `far`: close behind the banner, to see the streamers and the fringe.
    void NamedScene(bool far = false)
    {
        var named = new[]
        {
            new NamedSpec(5, "men_at_arms", "Hob the Red", Nature: "Grim", Brothers: new[] { 6 }, Avenging: true),
            new NamedSpec(6, "men_at_arms", "Wat Lightfoot", Nature: "Merry", Brothers: new[] { 5 }),
            new NamedSpec(7, "men_at_arms", "Pip of Peyrolles", Nature: "Bold", Lad: true),
        };
        var mine = new Company("men_at_arms", 12, "infantry", 7, "Fallowby Shields", Banner: 2, Named: named, Streamers: 3, Fringe: true);
        battle = new Battle(16, new ArmySpec("mine", 0, new List<Company> { mine }),
            new ArmySpec("theirs", 0, new List<Company> { new("brevon_fyrd", 14, "infantry", 9), new("march_scouts", 4, "cavalry", 10) }), new BattleOptions());
        SetWorld();
        var b = battle;
        var sq = b.SquadsOf(0).First(s => s.Company?.Id == 7);
        var bearer = sq.Units.First(u => u.Active);
        b.Player.Pos = (far ? bearer.Pos : sq.Center) + new Vector2(far ? 1.2f : 0, far ? -4.5f : -9); // behind the company, or close behind the banner
        b.Player.Facing = b.Player.Heading = MathHelper.PiOver2;
        var hob = b.Units.First(u => u.SoldierId == 5);
        var foe = b.SquadsOf(1).First().Units[0];
        foe.Pos = hob.Pos + new Vector2(0, 1.2f);
        for (int i = 0; i < 40; i++) { hob.Hp = hob.Type.MaxHp * 0.3f; hob.Target = foe; foe.Pos = hob.Pos + new Vector2(0, 1.2f); b.Update(1 / 60f); }
        b.KillForTest(b.Units.First(u => u.Team == 1 && u.Mounted && !u.IsLeader), b.Units.First(u => u.SoldierId == 7));
        b.KillForTest(b.Units.First(u => u.SoldierId == 6), foe);
        foreach (var u in b.Units) { u.ViewFacing = u.Facing; u.ViewHeading = u.Heading; }
        paused = true;
        hudHidden = false;
        SetCommand(false);
        blend = 0;
        yaw = MathHelper.PiOver2;
        pitch = far ? 0.02f : 0.18f;
    }

    /// The enemy hunts you (docs/archive/COMPANY.md C13), staged for a shot: elite bows have marked the captain standing in the open
    /// (the warning ring on the ground) and the enemy horse is sent for him (the alert). Field view, looking at the bows.
    void HuntedScene()
    {
        battle = Battle.Empty(15, new BattleOptions { Renown = 400 });
        SetWorld();
        var b = battle;
        b.Player.Pos = Vector2.Zero;
        b.Player.Facing = b.Player.Heading = MathHelper.PiOver2;
        b.AddSquad(0, Troops.Get("men_at_arms"), 8, new Vector2(-12, -6), 4, Vector2.UnitY);
        var bows = b.AddSquad(1, Troops.Get("longbowmen"), 12, new Vector2(4, 30), 6, -Vector2.UnitY);
        bows.Drill = 0.95f;
        b.AddSquad(1, Troops.Get("vespra_lancers"), 6, new Vector2(-24, 40), 3, -Vector2.UnitY);
        for (int i = 0; i < 40; i++) b.Update(1 / 60f);
        b.HuntGeneral();
        b.SendHunterNow();
        for (int i = 0; i < 15; i++) b.Update(1 / 60f);
        foreach (var u in b.Units) { u.ViewFacing = u.Facing; u.ViewHeading = u.Heading; }
        paused = true;
        hudHidden = false;
        SetCommand(false);
        blend = 0;
        yaw = MathHelper.PiOver2 + 0.15f;
        pitch = 0.62f;
    }

    /// Arrows you can see (docs/archive/COMPANY.md C14), staged for a shot: two bow companies a side shooting across 45 m at men
    /// holding their ground. 0: a volley in the air from command view; 1: the field view under it; 2: the beaten zone two
    /// minutes on, from above.
    void ArrowScene(int which)
    {
        battle = Battle.Empty(16);
        SetWorld();
        ResetArrows();
        var b = battle;
        b.Player.Pos = new Vector2(3, -26);
        b.Player.Facing = b.Player.Heading = MathHelper.PiOver2;
        b.AddSquad(0, Troops.Get("men_at_arms"), 24, new Vector2(0, -22), 8, Vector2.UnitY);
        b.AddSquad(0, Troops.Get("longbowmen"), 16, new Vector2(-16, -24), 8, Vector2.UnitY);
        foreach (var x in new[] { -10f, 10f }) b.AddSquad(1, Troops.Get("longbowmen"), 18, new Vector2(x, 14), 9, -Vector2.UnitY);
        b.AddSquad(1, Troops.Get("crossbowmen"), 12, new Vector2(22, 8), 6, -Vector2.UnitY);
        foreach (var s in b.Squads) if (s.Team == 0 && s.Units.Count > 1 && s.Units[0].Type.Ammo == 0) s.Formation = Formation.ShieldWall;
        int ticks = which == 2 ? 60 * 120 : 60 * 7 + 18;
        for (int i = 0; i < ticks; i++) { b.Update(1 / 60f); TrackArrows(); }
        foreach (var u in b.Units) { u.ViewFacing = u.Facing; u.ViewHeading = u.Heading; }
        paused = true;
        hudHidden = which != 1;
        if (which == 1)
        {
            SetCommand(false);
            blend = 0;
            yaw = MathHelper.PiOver2;
            pitch = 0.05f;
            return;
        }
        SetCommand(true);
        blend = 1;
        camFocus = which == 2 ? new Vector2(0, -22) : new Vector2(0, -6);
        camYaw = MathHelper.PiOver2 + (which == 2 ? 0.2f : 0.6f);
        camPitch = which == 2 ? 0.95f : 0.42f;
        zoom = which == 2 ? 22 : 36;
    }

    /// Magic and aura staged for a shot (docs/archive/MAGIC_AURA.md 6): spells (a smite's pillar, lightning, burning ground, mist, a
    /// ward, a blessing) or the captain's aura (the blade lit, a burst, a slash, presence).
    void MagicScene(bool spells)
    {
        battle = Battle.Empty(9, new BattleOptions { AuraTier = 4, BannerTier = 4, Motif = "rose" });
        SetWorld();
        var b = battle;
        var circle = b.AddSquad(0, Troops.Get("saints_militant"), 3, new Vector2(-6, -14), 3, Vector2.UnitY);
        var mine = b.AddSquad(0, Troops.Get("men_at_arms"), 16, new Vector2(6, -10), 8, Vector2.UnitY);
        var foes = b.AddSquad(1, Troops.Get("brevon_fyrd"), 24, new Vector2(0, 12), 8, -Vector2.UnitY);
        var foes2 = b.AddSquad(1, Troops.Get("commons_bowmen"), 16, new Vector2(-18, 16), 8, -Vector2.UnitY);
        circle.Order = mine.Order = foes.Order = foes2.Order = Order.Hold;
        b.Player.Pos = new Vector2(0, 2);
        b.Player.Facing = b.Player.Heading = MathHelper.PiOver2;
        b.Input = new PlayerInput { Aura = !spells, Dir = AttackDir.Right, Facing = MathHelper.PiOver2 };
        for (int i = 0; i < 30; i++) b.Update(1 / 60f);
        var by = circle.Units[0];
        if (spells)
        {
            b.AddField(Abilities.Get("fire"), "burning", 0, by, new Vector2(-18, 16), 6, 60, 1, 10);
            b.AddField(Abilities.Get("fog"), "mist", 0, by, new Vector2(18, 14), 9, 60, 1, 0);
            b.AddField(Abilities.Get("ward"), "warded", 0, by, new Vector2(6, -10), 8, 60, 1, 6);
            b.AddTimed(mine, Abilities.Get("rouse"), 1);
        }
        for (int i = 0; i < 110; i++) Effects(1 / 60f); // the steady effects (fire, mist, presence) build up first
        if (spells)
        {
            PlaySpell("lightning", new Vector2(0, 12), by.Pos, 5.5f);
            PlaySpell("ward", new Vector2(6, -10), by.Pos, 8, 60);
            PlaySpell("fire", new Vector2(-18, 16), by.Pos, 6, 60);
        }
        else
        {
            b.Flash("blade", b.Player.Pos + Vector2.UnitY * 2, 1, 0);
        }
        for (int i = 0; i < 14; i++) { b.Update(1 / 60f); Effects(1 / 60f); SpectacleFrame(1 / 60f); } // a moment on: rings spread, sparks fly
        foreach (var u in b.Units) { u.ViewFacing = u.Facing; u.ViewHeading = u.Heading; }
        paused = hudHidden = true;
        SetCommand(true);
        blend = 1;
        camFocus = spells ? new Vector2(0, 4) : b.Player.Pos;
        camYaw = MathHelper.PiOver2 + 0.5f;
        camPitch = spells ? 0.55f : 0.45f;
        zoom = spells ? 46 : 16;
    }

    /// The spectacle pass (docs/archive/SPECTACLE.md). 0: a smite falling at night beside a burning field, a Transcendent captain
    /// shining, to show the moving lights and the glass and scorch scars. 1: a breakthrough at its height, the colour drained
    /// from all but the captain, the beat's bars drawn, the men near him leaning back. 2: a great working (the Tempest) at
    /// 70% gathered beside a smite at half (S2): the sigils, the pull, the column and the darkened sky.
    void SpectacleScene(int which)
    {
        bool night = which == 0;
        var opt = new BattleOptions { AuraTier = night ? 5 : 3, Motif = "rose", Weather = night ? new Weather(23.5f) : Weather.Clear };
        battle = Battle.Empty(11, opt);
        SetWorld();
        var b = battle;
        var circle = b.AddSquad(0, Troops.Get("saints_militant"), 3, new Vector2(-8, -14), 3, Vector2.UnitY);
        var mine = b.AddSquad(0, Troops.Get("men_at_arms"), 20, new Vector2(4, -6), 10, Vector2.UnitY);
        var foes = b.AddSquad(1, Troops.Get("brevon_fyrd"), 30, new Vector2(0, 12), 10, -Vector2.UnitY);
        circle.Order = mine.Order = foes.Order = Order.Hold;
        b.Player.Pos = new Vector2(0, 0);
        b.Player.Facing = b.Player.Heading = MathHelper.PiOver2;
        b.Input = new PlayerInput { Aura = true, Dir = AttackDir.Right, Facing = MathHelper.PiOver2 };
        for (int i = 0; i < 30; i++) b.Update(1 / 60f);
        var by = circle.Units[0];
        if (night)
        {
            b.AddField(Abilities.Get("fire"), "burning", 0, by, new Vector2(-14, 14), 5, 60, 1, 10);
            PlaySpell("fire", new Vector2(-14, 14), by.Pos, 5, 60);
            AddScar(new Vector2(14, 6), 3, ScarKind.Glass); // an earlier smite
            AddScar(new Vector2(-4, 18), 2, ScarKind.Scorch);
        }
        for (int i = 0; i < 90; i++) { Effects(1 / 60f); SpectacleFrame(1 / 60f); }
        if (night) PlaySpell("sunburst", new Vector2(6, 13), by.Pos, 7);
        else if (which == 2)
        {
            StageCast("heave", circle, new Vector2(0, 14), 0.7f);
            StageCast("lightning", circle, new Vector2(14, 8), 0.5f);
            for (int i = 0; i < 120; i++) { Effects(1 / 60f); SpectacleFrame(1 / 60f); } // the sky darkens, the pull builds
        }
        else
        {
            b.Flash("breakthrough", b.Player.Pos, Battle.BreakRally, 0);
            beats.Ask(BeatKind.Breakthrough, b.Player.Pos, realTime - 1f, 30); // held at its height for the shot
            breakAt = realTime - 0.3f;
        }
        for (int i = 0; i < 10; i++) { b.Update(1 / 60f); Effects(1 / 60f); SpectacleFrame(1 / 60f); }
        foreach (var u in b.Units) { u.ViewFacing = u.Facing; u.ViewHeading = u.Heading; }
        paused = hudHidden = true;
        SetCommand(true);
        blend = 1;
        camFocus = new Vector2(0, 5);
        camYaw = MathHelper.PiOver2 + 0.4f;
        camPitch = 0.42f;
        zoom = 34;
    }

    static readonly string[] WorkShots = { "aura-ladder", "clash-beat", "black-flame" };

    /// The aura's moments, each caught a moment after it lands (docs/archive/SPECTACLE.md S4-S5).
    void WorkScene(int which)
    {
        string shot = WorkShots[which];
        var opt = new BattleOptions
        {
            AuraTier = shot == "aura-ladder" ? 5 : 4, EnemyAura = shot == "clash-beat" ? 4 : 0,
            Motif = shot == "aura-ladder" ? "lily" : "rose", Weather = Weather.Clear,
        };
        battle = Battle.Empty(12 + which, opt);
        SetWorld();
        var b = battle;
        var mine = b.AddSquad(0, Troops.Get("men_at_arms"), 20, new Vector2(4, -6), 10, Vector2.UnitY);
        var foes = b.AddSquad(1, Troops.Get("brevon_fyrd"), 30, new Vector2(0, 12), 10, -Vector2.UnitY);
        mine.Order = foes.Order = Order.Hold;
        b.Player.Pos = shot == "aura-ladder" ? new Vector2(-6, 2) : Vector2.Zero;
        b.Player.Facing = b.Player.Heading = MathHelper.PiOver2;
        b.Input = new PlayerInput { Aura = true, Dir = AttackDir.Right, Facing = MathHelper.PiOver2 };
        float run = shot == "aura-ladder" ? 1.5f : 1;
        if (shot == "clash-beat") { b.StageClash(); beats.Ask(BeatKind.Clash, b.ClashAt, realTime - 1f, 30); }
        if (shot == "black-flame") b.MadUntil = 30;
        for (int i = 0; i < (int)(run * 60); i++)
        {
            if (shot == "aura-ladder") b.Player.Pos += new Vector2(0.06f, 0.03f); // walking, so he leaves his footprints
            b.Update(1 / 60f); Effects(1 / 60f); SpectacleFrame(1 / 60f);
        }
        foreach (var u in b.Units) { u.ViewFacing = u.Facing; u.ViewHeading = u.Heading; }
        paused = hudHidden = true;
        SetCommand(true);
        blend = 1;
        camFocus = new Vector2(0, 4);
        camYaw = MathHelper.PiOver2 + 0.4f;
        camPitch = 0.42f;
        zoom = shot == "aura-ladder" ? 36 : 30;
    }

    /// A cast frozen part-way through its gathering, for a shot (S1.7): `g` of its warning gone, so the frozen frame shows it.
    void StageCast(string id, Squad by, Vector2 at, float g)
    {
        var a = Abilities.Get(id);
        float warn = MathF.Max(0.5f, a.Warn);
        battle.Casts.Add(new Cast { A = a, By = by, At = at, Started = battle.Time - warn * g, FireAt = battle.Time + warn * (1 - g), Power = 1 });
    }

    // IRONFIELD_SHOTS_FROM=spells: every spell, three moments each (spell-<id>-1..3.png). IRONFIELD_SPELL=fire,gale narrows it.
    string[]? spellList;
    float spellRan;

    void SpellShots()
    {
        spellList ??= Environment.GetEnvironmentVariable("IRONFIELD_SPELL") is { Length: > 0 } only ? only.Split(',') : SpellIds;
        if (Environment.GetEnvironmentVariable("IRONFIELD_SPELL_FILM") == "1") { SpellFilm(); return; }
        int n = shotIndex - 400, spell = n / 4, step = n % 4;
        if (pendingShot != null || (step == 0 && shotFrames < 20)) return;
        if (spell >= spellList.Length) { Exit(); return; }
        string id = spellList[spell];
        if (step == 0) { SpellScene(id); shotFrames = 0; shotIndex++; return; }
        if (shotFrames < 4) return;
        // Each moment is timed from when the spell lands: just after, in its stride, and late.
        float lands = id.StartsWith("v_") ? -0.1f : SpellGather + (id switch { "sunburst" or "lightning" => 0.7f, "unweave" => 0.55f, "heave" => 0.5f, "hail" => 0.7f, _ => 0f });
        float want = lands + (step switch { 1 => id is "lightning" ? 0.06f : 0.2f, 2 => 0.9f, _ => 2.4f });
        for (; spellRan < want; spellRan += 1 / 60f) { Effects(1 / 60f); SpectacleFrame(1 / 60f); }
        pendingShot = $"spell-{id}-{step}"; shotFrames = 0; shotIndex++;
    }

    /// IRONFIELD_SPELL_FILM=1: each spell as a run of frames, 20 a second of its own time (film-<n>.png), for a video.
    void SpellFilm()
    {
        const int Frames = 84;
        int n = shotIndex - 400, spell = n / Frames, frame = n % Frames;
        if (pendingShot != null || (n == 0 && shotFrames < 20)) return;
        if (spell >= spellList!.Length) { Exit(); return; }
        if (frame == 0 && spellRan >= 0) { SpellScene(spellList[spell]); spellRan = -1; return; }
        for (int i = 0; i < 3; i++) { Effects(1 / 60f); SpectacleFrame(1 / 60f); }
        pendingShot = $"film-{n:0000}"; shotIndex++; spellRan = 0;
    }

    // IRONFIELD_SPELL=v_stand,v_swing,v_cleave,v_roar,v_defy,v_break: Valour instead of a spell.
    void ValourScene(string id)
    {
        battle = Battle.Empty(14, new BattleOptions { Weather = new Weather(id == "stand" ? 20.5f : 17), Hue = int.TryParse(Environment.GetEnvironmentVariable("IRONFIELD_VALOUR_HUE"), out var hue) ? hue : 0, FoeHue = 6, AuraTier = id is "swing" or "cleave" or "roar" ? 3 : 5, EnemyAura = id == "stand" ? 3 : 0 });
        SetWorld();
        var b = battle;
        var p = b.Player;
        var foes = b.AddSquad(1, Troops.Get("brevon_fyrd"), 24, new Vector2(0, 4.5f), 8, -Vector2.UnitY);
        foes.Order = Order.Hold;
        p.Horse = null;
        p.Pos = Vector2.Zero;
        b.EnemyCaptain.Pos = id == "stand" ? new Vector2(5, 1.5f) : new Vector2(0, 60);
        p.Facing = p.Heading = MathHelper.PiOver2;
        b.Input = new PlayerInput { Aura = true, Facing = MathHelper.PiOver2 };
        b.Update(1 / 60f);
        foreach (var u in b.Units) { u.ViewFacing = u.Facing; u.ViewHeading = u.Heading; }
        ResetMagicFx();
        b.Flashes.Clear();
        Effects(1 / 60f);
        for (int i = 0; i < 60; i++) { Effects(1 / 60f); SpectacleFrame(1 / 60f); }
        var ahead = new Vector2(0, 2);
        if (id == "swing") { p.Action = UnitAction.Active; p.Swing = AttackDir.Right; p.ActiveDuration = 0.25f; }
        if (id == "cleave") FlashFx("cleave", ahead, Vector2.UnitY * 2, 2, 0, "");
        if (id == "roar") FlashFx("roar", p.Pos, Vector2.UnitY, Battle.RoarReach, 0, "");
        if (id == "defy") { PlaySpell("lightning", p.Pos, new Vector2(-9, 9), 5); for (int i = 0; i < (SpellGather + 0.7f) * 60; i++) { Effects(1 / 60f); SpectacleFrame(1 / 60f); } FlashFx("defy", p.Pos, Vector2.UnitY, 1, 0, ""); }
        if (id == "break") { vfx.Deep = true; BreakthroughFx(p.Pos, AuraColour, Battle.BreakRally / 2); vfx.Deep = false; }
        spellRan = 0;
        paused = hudHidden = true;
        SetCommand(true);
        blend = 1;
        camFocus = new Vector2(0, 1.5f);
        camYaw = MathHelper.PiOver2 + 0.8f;
        camPitch = 0.3f;
        zoom = id == "break" ? 20 : 11;
    }

    void SpellScene(string id)
    {
        if (id.StartsWith("v_")) { ValourScene(id[2..]); return; }
        battle = Battle.Empty(14, new BattleOptions { Weather = Weather.Clear });
        SetWorld();
        var b = battle;
        var circle = b.AddSquad(0, Troops.Get("saints_militant"), 3, new Vector2(-9, -9), 3, Vector2.UnitY);
        var mine = b.AddSquad(0, Troops.Get("men_at_arms"), 20, new Vector2(8, -9), 10, Vector2.UnitY);
        var foes = b.AddSquad(1, Troops.Get("brevon_fyrd"), 36, new Vector2(0, 11), 12, -Vector2.UnitY);
        circle.Order = mine.Order = foes.Order = Order.Hold;
        foreach (var s in b.Squads) s.Will = 0;
        b.Player.Pos = new Vector2(30, -20);
        for (int i = 0; i < 30; i++) b.Update(1 / 60f);
        foreach (var u in b.Units) { u.ViewFacing = u.Facing; u.ViewHeading = u.Heading; }
        bool own = id is "mend" or "ward" or "rouse";
        var at = own ? mine.Centroid() : foes.Centroid();
        ResetMagicFx();
        PlaySpell(id, at, circle.Centroid(), id is "heave" or "unweave" ? 6 : 7.5f);
        spellRan = 0;
        paused = hudHidden = true;
        SetCommand(true);
        blend = 1;
        camFocus = Vector2.Lerp(circle.Centroid(), at, id == "leech" ? 0.55f : 0.78f);
        camYaw = MathHelper.PiOver2 + 0.5f;
        camPitch = 0.3f;
        zoom = id == "leech" ? 30 : 22;
    }

    /// Debug lineup of every troop, left to right along each upgrade line, facing the camera.
    void Gallery(string[]? only = null, int palette = 0)
    {
        battle = Battle.Empty(1);
        SetWorld();
        var order = only ?? new[] { "brevon_fyrd", "manor_foot", "men_at_arms", "patrician_guard", "shire_billmen", "league_pikes", "commons_bowmen", "longbowmen",
            "march_scouts", "brevon_lancers", "vespra_lancers", "captain" };
        float x = 0;
        foreach (var id in order)
        {
            var t = Troops.Get(id);
            x += t.Mount != null ? 2.2f : 1.4f;
            var u = battle.AddSquad(0, t, 1, new Vector2(-x, 0), 1, -Vector2.UnitY).Units[0];
            u.ViewFacing = u.ViewHeading = u.Facing;
            u.Palette = palette;
            x += t.Mount != null ? 2.2f : 1.4f;
        }
        paused = hudHidden = shotNoMouse = true; // a pointer parked at the screen's edge would scroll the view away
        SetCommand(true);
        blend = 1;
        camFocus = new Vector2(-x / 2, 0);
        camYaw = MathHelper.PiOver2;
        camPitch = 0.1f;
        zoom = MathF.Max(25f, x * 0.78f + 6f);
    }
}

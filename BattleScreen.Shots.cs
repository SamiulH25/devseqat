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
                Gallery(new[] { "clansmen", "axemen", "huscarls", "greatswords", "crossbowmen", "horse_archers" }, 4);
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
                Gallery(new[] { "manor_foot", "men_at_arms", "ironguard", "dune_spears", "league_pikes", "steppe_bows", "clansmen", "foot_knights" });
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
                Clash(shotIndex == 53 ? "brevon_fyrd" : "iron_legionaries"); shotFrames = 0; shotIndex++; break;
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
            case >= 67 and < 83 when shotIndex % 2 == 1 && pendingShot == null:
                WorkScene((shotIndex - 67) / 2); shotFrames = 0; shotIndex++; break;
            case >= 67 and < 83 when shotIndex % 2 == 0 && shotFrames > 12:
                pendingShot = WorkShots[(shotIndex - 68) / 2]; shotIndex++; break;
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
            // War at sea (docs/post-demo/NAVAL.md; IRONFIELD_SHOTS_FROM=sea): drawing up, the orders, the fight, your own deck.
            case 950 when pendingShot == null: SeaScene(); shotNoMouse = true; shotFrames = 0; shotIndex++; break;
            case 951 when shotFrames > 20: pendingShot = "sea-deploy"; shotIndex = 970; break;
            // each hull close to, as she lies drawn up (IRONFIELD_FLEETS=a,b picks the two peoples)
            case >= 970 and < 982 when pendingShot == null && shotIndex % 2 == 0:
                if ((shotIndex - 970) / 2 is var n && n >= battle.Vessels.Count) { shotIndex = 952; break; }
                var close = battle.Vessels[n];
                SetCommand(true); blend = 1; camFocus = close.Pos; camYaw = close.Yaw + 2.3f; camPitch = 0.32f; zoom = close.HalfLength * 2 + 4; shotFrames = 0; shotIndex++; break;
            case >= 970 and < 982 when shotFrames > 8 && shotIndex % 2 == 1: pendingShot = "sea-hull-" + battle.Vessels[(shotIndex - 971) / 2].Def.Id; shotIndex++; break;
            case 982 when pendingShot == null: shotIndex = 952; break;
            case 952 when pendingShot == null:
                BeginFight(); SetCommand(true); blend = 1;
                SeaOrderShips(SeaOrder.Board, FoeShip(Vector2.Zero));
                selected.Add(battle.Flagship!.Squad!);
                camFocus = new(0, -20); camYaw = MathHelper.PiOver2; camPitch = 0.9f; zoom = 150; shotFrames = 0; shotIndex++; break;
            case 953 when shotFrames > 40:
                shotFrames = 0; shotIndex++; break;
            case 954 when shotFrames > 3: pendingShot = "sea-orders"; shotIndex++; break;
            case 955 when pendingShot == null && (battle.Grapplings.Any(g => g.T > 1.15f) || battle.Planks.Count > 0 || battle.Time > 150):
                SeaClose(16, hooks: true); shotFrames = 0; shotIndex = 983; break;
            case 983 when shotFrames > 1: pendingShot = "sea-hooks"; shotIndex++; break;
            case 984 when pendingShot == null && (battle.Planks.Count > 0 || battle.Time > 150):
                SeaClose(24); boardsSeenAt = battle.Time; shotIndex++; break;
            case 985 when battle.Time > boardsSeenAt + 0.45f: pendingShot = "sea-boards"; shotIndex++; break;
            case 986 when pendingShot == null && battle.Time > boardsSeenAt + 3.5f: SeaClose(20); shotFrames = 0; shotIndex++; break;
            case 987 when shotFrames > 1: pendingShot = "sea-vault"; shotIndex = 988; break;
            case 988 when pendingShot == null && battle.Time > 20 || battle.Time > 150:
                camFocus = battle.Planks.Count > 0 ? battle.Planks[0].EndA : battle.Flagship!.Pos; camPitch = 0.75f; zoom = 40; shotFrames = 0; shotIndex = 956; break;
            case 956 when shotFrames > 10: pendingShot = "sea-fight"; shotIndex++; break;
            case 957 when pendingShot == null: SetCommand(false); blend = 0; yaw = battle.Flagship!.Yaw; pitch = 0.25f; shotFrames = 0; shotIndex++; break;
            case 958 when shotFrames > 30: pendingShot = "sea-deck"; shotIndex++; break;
            // a ram, struck on purpose: her bow into the other's side, then the burst and what floats after
            case 959 when pendingShot == null:
                SetCommand(true); blend = 1; StageRam(); shotFrames = 0; shotIndex = 989; break;
            case 989 when RamStruck() is { } at && battle.Time > at + 0.35f: pendingShot = "sea-ram"; shotIndex++; break;
            case 990 when pendingShot == null && RamStruck() is { } then && battle.Time > then + 2.5f: pendingShot = "sea-ram-after"; shotIndex++; break;
            // a holed hull close to, then the same with INFO MODE held
            case 991 when pendingShot == null:
                var hurt = battle.Vessels.First(v => v.Team == 1 && v.Afloat);
                hurt.Hp = hurt.Def.Hp * 0.35f; SeaOrderShips(SeaOrder.Hold, null); selected.Clear();
                SetCommand(true); blend = 1; camFocus = hurt.Pos; camYaw = hurt.Yaw + MathHelper.PiOver2; camPitch = 0.3f; zoom = hurt.HalfLength * 2 + 6; shotFrames = 0; shotIndex = 992; break;
            case 992 when shotFrames > 8: pendingShot = "sea-scars"; shotIndex++; break;
            case 993 when pendingShot == null: shotInfo = true; zoom = 90; camPitch = 0.8f; shotFrames = 0; shotIndex++; break;
            case 994 when shotFrames > 8: pendingShot = "sea-info"; shotIndex++; break;
            case 989 when shotFrames > 600: case 995 when pendingShot == null: Exit(); break;
            // Sergeants (docs/archive/SERGEANTS.md; IRONFIELD_SHOTS_FROM=sergeants starts deploying): the tray and ADD in deployment,
            // a horn plan in the goal panel, a question and the division rings in battle, the question in field view.
            case 117 when shotFrames > 10:
                camFocus = b.Centroid(0) + new Vector2(0, 10); camYaw = MathHelper.PiOver2; camPitch = 0.75f; zoom = 70;
                groundView = false; shotNoMouse = true; // no ground map or hover card over the tray and the cards
                foreach (var s in b.Commanded.Take(2)) selected.Add(s);
                pendingShot = "sergeants-deploy"; shotIndex++; break;
            case 118 when pendingShot == null:
                selected.Clear(); deploying = false; zoom = 100; camPitch = 0.95f; camFocus = b.DivisionsOf(0).FirstOrDefault(x => x.Squads.Count > 0) is { } hd ? Vector2.Lerp(hd.Squads[0].Center, b.Centroid(1), 0.12f) : b.Centroid(0); // the horse's wing and the foe in view
                if (b.DivisionsOf(0).FirstOrDefault(x => x.Squads.Count > 0) is { } d0) { selectedDivision = d0; hornMode = true; GiveGoal(d0, new Goal(d0.Post, Stance.Swing)); }
                shotFrames = 0; shotIndex++; break;
            case 119 when shotFrames > 20:
                pendingShot = "sergeants-horn"; shotIndex++; break;
            case 120 when pendingShot == null:
                hornMode = false; selectedDivision = null;
                if (b.DivisionsOf(0).Skip(1).FirstOrDefault() is { } d1 && b.ReservesOf(0).Count > 0) b.CallUp(0, 0, d1);
                // Company sergeants at work on the cards (OF5): one down, one dressing loose ranks, one rallying shaken men.
                b.AppointSergeants();
                var sc = b.Commanded.Where(s => s.Sgt != null).Take(3).ToList();
                if (sc.Count > 0) sc[0].Sgt!.Dead = true;
                if (sc.Count > 1) sc[1].Formed = 0.7f;
                if (sc.Count > 2) foreach (var u in sc[2].Units) u.Morale = 30;
                camFocus = b.Centroid(0) + new Vector2(0, 20); camPitch = 0.8f; zoom = 75;
                shotFrames = 0; shotIndex++; break;
            case 121 when shotFrames > 70: // a second, so each sergeant has looked
                pendingShot = "sergeants-callup"; shotIndex++; break;
            case 122 when pendingShot == null:
                SetCommand(false); blend = 0; b.Player.Pos = b.Centroid(0) - new Vector2(0, 12); yaw = MathHelper.PiOver2; pitch = 0.2f;
                shotFrames = 0; shotIndex++; break;
            case 123 when shotFrames > 20:
                pendingShot = "sergeants-field"; shotIndex++; break;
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
                var spearSq = b.AddSquad(1, Troops.Get("pikemen"), 8, new(60f, -8.5f), 8, -Vector2.UnitY);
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

    static readonly (string Name, int Palette, string[] Troops)[] RosterShots =
    {
        ("recruits", 0, new[] { "town_crossbows", "crown_squires", "commons_bowmen", "hobilars", "hunters", "fell_riders", "herd_boys", "herd_riders", "militia_crossbows", "light_horse" }),
        ("sunward-branches", 5, new[] { "slingers", "storm_slingers", "camel_scouts", "camel_guard", "naffatun", "sun_fire", "dervishes", "sword_dancers" }),
        ("steppe-league-branches", 6, new[] { "steppe_lancers", "khans_lancers", "wolf_runners", "noyan_guard", "marines", "admirals_guard", "lagoon_wall", "captains_of_fortune" }),
        ("order-wild-branches", 8, new[] { "pilgrim_bows", "pilgrim_riders", "hammer_brothers", "hammers_of_the_sun", "chapter_turcopoles", "goblin_warlord", "wight", "death_knight" }),
    };

    static readonly (string Name, int Palette, string[] Troops)[] NewRealms =
    {
        ("sunward", 5, new[] { "sun_javelins", "ghazis", "jandars", "emir_guard", "sand_archers", "falcon_eyes", "desert_riders", "mamluks", "emir_mamluks" }),
        ("khaganate", 6, new[] { "yurt_guards", "torguud", "noyan_guard", "grass_spears", "sky_spears", "steppe_archers", "steppe_bows", "kheshig", "khan_guard" }),
        ("saltmarsh", 7, new[] { "canal_guards", "brigandiers", "doge_guard", "league_pikes", "league_crossbows", "pavisiers", "doge_arbalesters", "stradiots", "doge_lances" }),
        ("order", 8, new[] { "order_sergeants", "ashen_brothers", "sun_templars", "order_spears", "pilgrim_guard", "order_crossbows", "sun_arbalests", "order_riders", "ashen_knights" }),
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
                var u = Add("knights");
                u.Speed = speed; u.Anim = anim; u.Vel = u.HeadingDir * speed;
                if (speed > 8) u.Couched = anim > 0.5f;
            }
            frozenRear.Add(Add("knights")); // a horse rearing at the top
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
        add("pikemen", 0);
        Swing("pikemen", AttackDir.Thrust, UnitAction.Windup, 0.1f);
        Swing("pikemen", AttackDir.Thrust, UnitAction.Recover, 0.85f);
        Swing("halberdiers", AttackDir.Overhead, UnitAction.Windup, 0.05f);
        Swing("halberdiers", AttackDir.Overhead, UnitAction.Recover, 0.85f);
        Swing("dune_spears", AttackDir.Overhead, UnitAction.Recover, 0.85f);
        Swing("mamluks", AttackDir.Thrust, UnitAction.Windup, 0.1f);
        Swing("mamluks", AttackDir.Thrust, UnitAction.Recover, 0.85f);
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
        w = add("pikemen", 0); w.EnemyDist = 7; w.Rank = 0; // points set, front rank
        w = add("pikemen", 0); w.EnemyDist = 7; w.Rank = 3; // a rear rank holds his pike up
        w = add("halberdiers", 0); w.EnemyDist = 7; w.Rank = 0;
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
        AtEase("pikemen", 1);
        AtEase("greatswords", 1);
        AtEase("men_at_arms", 1);
        AtEase("men_at_arms", 2);
        AtEase("men_at_arms", 3);
        var w = add("men_at_arms", 0); w.HitFlash = 0.09f; w.HitFrom = w.Pos + new Vector2(MathF.Sin(w.Facing), -MathF.Cos(w.Facing)) * 2; // struck from his left
        w = add("men_at_arms", 0); w.ThrownAt = b.Time - 0.25f; // his horse fell under him
        w = add("horse_archers", 0); w.Ammo = 10; w.EnemyDist = 20; w.Cooldown = 0.05f; w.Facing = w.ViewFacing = w.Heading + 2.6f; // a shot back over the tail
        w = add("knights", 0); // a horse pawing the ground
        for (int i = 1000; i < 100000; i++) if (Puppet.HorseIdle(Ease.Hash(i), b.Time) is (2, > 0.05f and < 0.09f)) { w.Index = i; break; }
        foreach (var (fall, k) in new[] { (Ironfield.Fall.Cut, 0.5f), (Ironfield.Fall.Thrust, 0.6f), (Ironfield.Fall.Flung, 0.5f), (Ironfield.Fall.Saddle, 0.5f) })
        {
            var d = add(fall == Ironfield.Fall.Saddle ? "knights" : "men_at_arms", 0);
            d.DiedFall = fall;
            d.DiedFrom = fall == Ironfield.Fall.Cut ? d.Pos + new Vector2(-MathF.Sin(d.Facing), MathF.Cos(d.Facing)) * 2 : d.Pos + d.Dir * 2;
            if (fall == Ironfield.Fall.Saddle) { d.Horse = null; d.Pos -= new Vector2(-d.HeadingDir.Y, d.HeadingDir.X); }
            d.Dead = true;
            d.DiedAt = b.Time - k * (fall switch { Ironfield.Fall.Saddle => 0.75f, Ironfield.Fall.Flung => 0.6f, _ => 0.45f + Ease.Hash(d.Index) * 0.3f });
        }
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
        b.AddSquad(1, Troops.Get("knights"), 6, new Vector2(-24, 40), 3, -Vector2.UnitY);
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
            b.AddField(Abilities.Get("wildfire"), "burning", 0, by, new Vector2(-18, 16), 6, 60, 1, 10);
            b.AddField(Abilities.Get("mist"), "mist", 0, by, new Vector2(18, 14), 9, 60, 1, 0);
            b.AddField(Abilities.Get("ward"), "warded", 0, by, new Vector2(6, -10), 8, 60, 1, 6);
            b.AddField(Abilities.Get("mirage"), "mirage", 0, by, new Vector2(20, -6), 5, 60, 1, 0);
            b.AddTimed(mine, Abilities.Get("blessing"), 1);
        }
        for (int i = 0; i < 110; i++) Effects(1 / 60f); // the steady effects (fire, mist, presence) build up first
        if (spells)
        {
            b.Flash("spell:attack", new Vector2(0, 12), 3, 0, "faith");
            b.Flash("bolt", new Vector2(8, 13), 1, 0, "craft");
            b.Flash("cast", by.Pos, 1, 0, "faith");
            b.Flash("spell:buff", mine.Center, 10, 0, "faith");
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
            b.AddField(Abilities.Get("wildfire"), "burning", 0, by, new Vector2(-14, 14), 5, 60, 1, 10);
            AddScar(new Vector2(14, 6), 3, ScarKind.Glass); // an earlier smite
            AddScar(new Vector2(-4, 18), 2, ScarKind.Scorch);
        }
        for (int i = 0; i < 90; i++) { Effects(1 / 60f); SpectacleFrame(1 / 60f); }
        if (night) b.Flash("spell:attack", new Vector2(6, 13), 3, 0, "faith");
        else if (which == 2)
        {
            StageCast("tempest", circle, new Vector2(0, 14), 0.7f);
            StageCast("smite", circle, new Vector2(14, 8), 0.5f);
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

    static readonly string[] WorkShots = { "smite-strike", "miracle", "tempest", "wildfire", "crows", "aura-ladder", "clash-beat", "black-flame" };

    /// The strong workings and the aura's moments, each caught a moment after it lands (docs/archive/SPECTACLE.md S3-S5).
    void WorkScene(int which)
    {
        string shot = WorkShots[which];
        bool aura = shot is "aura-ladder" or "clash-beat" or "black-flame";
        var opt = new BattleOptions
        {
            AuraTier = aura ? (shot == "aura-ladder" ? 5 : 4) : 2, EnemyAura = shot == "clash-beat" ? 4 : 0,
            Motif = shot == "aura-ladder" ? "lily" : "rose",
            Weather = shot == "wildfire" ? new Weather(20.5f) : shot == "tempest" ? new Weather(15, 0.5f) : Weather.Clear,
        };
        battle = Battle.Empty(12 + which, opt);
        SetWorld();
        var b = battle;
        var circle = b.AddSquad(0, Troops.Get(shot is "miracle" or "smite-strike" ? "saints_militant" : "sky_callers"), 3, new Vector2(-10, -16), 3, Vector2.UnitY);
        var mine = b.AddSquad(0, Troops.Get("men_at_arms"), 20, new Vector2(4, -6), 10, Vector2.UnitY);
        var foes = b.AddSquad(1, Troops.Get("brevon_fyrd"), 30, new Vector2(0, 12), 10, -Vector2.UnitY);
        circle.Order = mine.Order = foes.Order = Order.Hold;
        foreach (var s in b.Squads) s.Will = 0; // no casts of their own in the shot
        b.Player.Pos = shot == "aura-ladder" ? new Vector2(-6, 2) : Vector2.Zero;
        b.Player.Facing = b.Player.Heading = MathHelper.PiOver2;
        b.Input = new PlayerInput { Aura = true, Dir = AttackDir.Right, Facing = MathHelper.PiOver2 };
        var by = circle.Units[0];
        var at = new Vector2(0, 13);
        float run = 0.3f;
        void Work(string id, string kind, float r)
        {
            b.Flash("spell:" + kind, at, r, 0, Abilities.Get(id).Tradition);
            b.Flash("work:" + id, at, r, 0, Abilities.Get(id).Tradition, by.Pos - at);
        }
        switch (shot)
        {
            case "smite-strike": Work("smite", "attack", 3); run = 0.1f; break;
            case "miracle": Work("miracle", "rally", 16); run = 1.4f; break;
            case "tempest": Work("tempest", "field", 14); b.AddField(Abilities.Get("tempest"), "storm", 0, by, at, 14, 30, 1, 0); run = 2.5f; break;
            case "wildfire": Work("wildfire", "field", 7); b.AddField(Abilities.Get("wildfire"), "burning", 0, by, at, 7, 30, 1, 10); run = 1.2f; break;
            case "crows": Work("crows", "debuff", 9); run = 3.2f; break;
            case "aura-ladder": run = 1.5f; break;
            case "clash-beat": b.StageClash(); beats.Ask(BeatKind.Clash, b.ClashAt, realTime - 1f, 30); run = 1f; break;
            case "black-flame": b.MadUntil = 30; run = 1f; break;
        }
        for (int i = 0; i < (int)(run * 60); i++)
        {
            if (shot == "aura-ladder") b.Player.Pos += new Vector2(0.06f, 0.03f); // walking, so he leaves his footprints
            b.Update(1 / 60f); Effects(1 / 60f); SpectacleFrame(1 / 60f);
        }
        foreach (var u in b.Units) { u.ViewFacing = u.Facing; u.ViewHeading = u.Heading; }
        paused = hudHidden = true;
        SetCommand(true);
        blend = 1;
        camFocus = shot is "tempest" or "crows" or "smite-strike" ? new Vector2(0, 9) : new Vector2(0, 4);
        camYaw = MathHelper.PiOver2 + 0.4f;
        camPitch = shot is "tempest" or "crows" or "smite-strike" or "miracle" ? 0.16f : 0.42f;
        zoom = shot is "tempest" or "crows" ? 40 : shot == "aura-ladder" ? 36 : 30;
    }

    /// A cast frozen part-way through its gathering, for a shot (S1.7): `g` of its warning gone, so the frozen frame shows it.
    void StageCast(string id, Squad by, Vector2 at, float g)
    {
        var a = Abilities.Get(id);
        float warn = MathF.Max(0.5f, a.Warn);
        battle.Casts.Add(new Cast { A = a, By = by, At = at, Started = battle.Time - warn * g, FireAt = battle.Time + warn * (1 - g), Power = 1 });
    }

    /// Debug lineup of every troop, left to right along each upgrade line, facing the camera.
    void Gallery(string[]? only = null, int palette = 0)
    {
        battle = Battle.Empty(1);
        SetWorld();
        var order = only ?? new[] { "brevon_fyrd", "manor_foot", "men_at_arms", "ironguard", "shire_billmen", "pikemen", "commons_bowmen", "longbowmen",
            "march_scouts", "brevon_lancers", "knights", "captain" };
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
        paused = hudHidden = true;
        SetCommand(true);
        blend = 1;
        camFocus = new Vector2(-x / 2, 0);
        camYaw = MathHelper.PiOver2;
        camPitch = 0.1f;
        zoom = MathF.Max(25f, x * 0.78f + 6f);
    }
}

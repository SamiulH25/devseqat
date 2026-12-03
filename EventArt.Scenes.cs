using Microsoft.Xna.Framework;

namespace Ironfield;

/// What each event picture shows: the setting named by the event's scene, and the event's own subject in it. The middle
/// of the picture carries the subject; the corners are left for the faces of the cast.
public sealed partial class EventArt
{
    static readonly Color Canvas = new(206, 190, 156), Stone = new(128, 126, 136), Timber = new(176, 150, 116), Thatch = new(150, 110, 62), Tile = new(158, 70, 52);

    void Compose(string scene)
    {
        switch (scene)
        {
            case "road": RoadScene(); break;
            case "ford": Ford(); break;
            case "forest": Forest(); break;
            case "hills": Hills(); break;
            case "sea": Sea(); break;
            case "village": Village(false); break;
            case "burning": Village(true); break;
            case "town": Town(); break;
            case "court" when id is "lord_insult" or "liege_summons_feast" or "lord_plot" or "lord_favour" or "lord_calls_favour" or "origin_disinherited" or "origin_highborn" or "free_crown": Hall(); break;
            case "court": Court(); break;
            case "field": Battlefield(); break;
            case "flame": BlackFire(); break;
            case "shrine": Shrine(); break;
            case "site_ruin": Ruin(); break;
            case "site_stones": Stones(); break;
            case "site_cairn": Cairn(); break;
            case "site_mine": Mine(); break;
            case "site_hermit": Hermit(); break;
            case "site_watchtower": Watchtower(); break;
            case "site_spring": Spring(); break;
            case "site_inn": Inn(); break;
            case "site_toll": Toll(); break;
            case "site_mill": Mill(); break;
            case "taproom": Taproom(); break;
            case "yard": DrillYard(); break;
            default: Camp(); break;
        }
    }

    void Country(bool snowCaps = false)
    {
        Range(60, 30, 62, 0.72f, 3, snowCaps);
        Range(66, 20, 40, 0.45f, 11);
        for (int x = -4; x < W + 4; x += 5) // a far treeline
            if (Noise(x / 30f, 77) > 0.42f) Pine(x + r.Next(3), 68 + r.Next(3), 6 + r.Next(7), Leaf(0.42f));
    }

    void Camp()
    {
        Country();
        Ground(68);
        for (int i = 0; i < 9; i++) Tent(16 + i * 30 + r.Next(10), 70 + r.Next(2), 9 + r.Next(4), 7 + r.Next(3), Mix(Canvas, haze, 0.35f), Dark && i % 3 == 1);
        bool mirrored = r.Next(2) == 0;
        int At(int x) => mirrored ? W - x : x;
        Tent(At(58 + r.Next(12)), 79 + r.Next(3), 32 + r.Next(8), 21 + r.Next(5), Canvas, Dark);
        Tent(At(206 + r.Next(14)), 77 + r.Next(3), 26 + r.Next(8), 17 + r.Next(5), Canvas, Dark && r.Next(3) == 0);
        Banner(At(mirrored ? 98 : 84), 82, 38, 13, 20, arms);
        switch (r.Next(4)) // what else stands about
        {
            case 0: Wagon(At(222), 86, false); break;
            case 1: Rack(At(76), 88); break;
            case 2: Man("horse", At(214), 86, C(100, 70, 48), !mirrored); Man("mule", At(234), 83, C(120, 96, 76), mirrored); break;
            default: Rack(At(196), 87); Oak(At(228), 80, 34 + r.Next(10), Leaf()); break;
        }
        int fx = 134, fy = 87;
        switch (id)
        {
            case "men_wager" or "men_dice":
                Fire(168, fy, 0.9f);
                Fill(110, fy - 5, 13, 8, Mix(C(110, 74, 44), ink, 0.3f)); Line(110, fy - 5, 122, fy - 5, rim); // the drum they throw on
                Fill(114, fy - 7, 2, 2, C(230, 226, 214)); Fill(118, fy - 7, 2, 2, C(230, 226, 214));
                Man("sit", 101, fy + 4, AnyCloth(), false, 1, null, 168); Man("kneel", 132, fy + 4, AnyCloth(), true, 1, null, 168);
                Man("cheer", 146, fy + 1, AnyCloth(), true); Man("stand", 190, fy + 2, AnyCloth(), true);
                break;
            case "men_song":
                Fire(fx, fy);
                Man("lute", 112, fy + 2, C(130, 62, 52)); Man("sit", 158, fy + 1, AnyCloth(), true); Man("sit", 172, fy + 5, AnyCloth(), true);
                Man("sit", 96, fy + 6, AnyCloth()); Man("cheer", 186, fy, AnyCloth(), true);
                for (int i = 0; i < 4; i++) { int nx = 108 + i * 11, ny = 62 - i * 6 + i % 2 * 3; Fill(nx, ny, 2, 2, rim); Line(nx + 1, ny, nx + 1, ny - 4, rim); Set(nx + 2, ny - 4, rim); } // the notes going up
                break;
            case "men_prayers" or "relic_prayer" or "aura_vigil":
                Fire(fx, fy, 0.7f);
                Line(160, 84, 160, 60, Mix(Timber, ink, 0.3f), 2); Line(154, 66, 167, 66, Mix(Timber, ink, 0.3f), 2);
                for (int i = 0; i < 3; i++) Man("kneel", 98 + i * 13, fy + 1 + i % 2 * 3, AnyCloth());
                Man("kneel", 184, fy + 3, AnyCloth(), true);
                if (id == "relic_prayer") { Fill(166, 78, 8, 5, C(214, 170, 70)); lights.Add(new(170, 78, 18, C(90, 70, 20))); motes = true; }
                break;
            case "men_blows" or "prisoners_trouble" when id == "men_blows":
                Fire(fx, fy + 4, 0.8f);
                Man("cheer", 124, 84, C(130, 62, 52)); Man("cheer", 142, 84, C(80, 88, 112), true);
                for (int i = 0; i < 5; i++) Man(i % 2 == 0 ? "stand" : "cheer", i < 3 ? 94 + i * 9 : 158 + (i - 3) * 12, 83 + i % 2 * 3, AnyCloth(), i >= 3);
                break;
            case "prisoners_trouble":
                Fire(fx + 30, fy);
                for (int i = 0; i < 4; i++) Man("kneel", 96 + i * 12, fy + i % 2 * 3, C(110, 98, 90), false, 1, C(110, 98, 90));
                Line(94, fy - 3, 134, fy - 1, Mix(Thatch, ink, 0.2f));
                Man("spear", 188, fy + 1, AnyCloth(), true);
                break;
            case "men_nights_up" or "men_watch" or "night_alarm":
                Fire(190, fy, 0.5f);
                Man("spear", 126, 84, AnyCloth(), false, 2, null, 190);
                if (id == "night_alarm") { Man("cheer", 164, fy, AnyCloth()); Man("spear", 150, fy + 4, AnyCloth(), true); for (int i = 0; i < 5; i++) eyes.Add((16 + i * 11, 66 + i % 3 * 3)); }
                break;
            case "men_wont_lie_still" or "summer_fever" or "omen_fever" or "dying_stranger":
                Fire(fx + 18, fy);
                Man("lie", 108, fy + 3, C(150, 140, 120)); Man("lie", 184, fy + 5, C(110, 100, 96), true);
                Man("kneel", 124, fy + 1, AnyCloth(), true); Man("stand", 94, fy - 2, AnyCloth());
                break;
            case "men_bread" or "unpaid_men" or "veterans_ask" or "war_weary":
                Fire(fx + 40, fy);
                Man("stand", 118, fy, C(80, 88, 112), false, 1);
                for (int i = 0; i < 5; i++) Man(i % 3 == 0 ? "spear" : "stand", 138 + i * 9 + (i > 2 ? 22 : 0), fy - 1 + i % 2 * 4, AnyCloth(), true);
                if (id == "men_bread") { Disc(127, fy - 6, 2.5f, C(190, 140, 80)); }
                if (id == "unpaid_men") { Disc(127, fy - 6, 2, C(230, 190, 80)); }
                break;
            case "men_going_home" or "men_father" or "origin_deserter" or "origin_deserter_again":
                Fire(98, fy);
                Man("sit", 80, fy + 2, AnyCloth());
                Man("walk", 168, fy, AnyCloth()); Road(222, 70, 150, 40); Man("walk", 168, fy, AnyCloth());
                break;
            case "men_old_story" or "men_companion_word" or "aura_grief" or "aura_mourned":
                Fire(fx, fy);
                Man("old", 160, fy + 1, C(110, 90, 100), true);
                for (int i = 0; i < 4; i++) Man("sit", 90 + i * 11 + i % 2 * 4, fy + (i % 2 == 0 ? 0 : 6), AnyCloth());
                break;
            case "men_oath" or "men_side_by_side" or "men_first_charge" or "men_lad_banner":
                Fire(190, fy, 0.8f);
                Man("spear", 122, fy, AnyCloth(), false, 1, null, 190); Man("spear", 136, fy, AnyCloth(), true, 1, null, 190);
                if (id == "men_lad_banner") Banner(152, fy, 34, 12, 17, arms);
                if (id == "men_first_charge") { Man("sit", 160, fy + 4, AnyCloth(), true); }
                break;
            case "bury_named":
                Mound(138, fy + 2);
                Man("bow", 112, fy + 1, AnyCloth()); Man("bow", 100, fy + 4, AnyCloth()); Man("bow", 166, fy + 2, AnyCloth(), true); Man("spear", 182, fy, AnyCloth(), true);
                Fire(208, fy + 3, 0.5f);
                break;
            case "omen_crows":
                Fire(fx, fy, 0.35f); crows = 16;
                Man("stand", 108, fy, AnyCloth()); Man("stand", 160, fy + 2, AnyCloth(), true);
                Man("crow", 176, 79, C(30, 26, 34)); Man("crow", 90, 90, C(30, 26, 34), true);
                break;
            case "lord_pays_favour":
                Fire(98, fy);
                Man("rider", 160, fy + 1, C(120, 40, 48), true); Man("mule", 190, fy + 2, C(120, 96, 76), true); Man("stand", 128, fy + 1, AnyCloth());
                break;
            case "origin_drillmaster":
                for (int i = 0; i < 5; i++) Man("spear", 112 + i * 15, 83, AnyCloth(), true);
                Man("cheer", 90, 88, C(130, 62, 52));
                break;
            case "start_road":
                Fire(fx - 34, fy);
                Man("spear", 128, fy, AnyCloth()); Man("sit", 82, fy + 3, AnyCloth()); Man("horse", 170, fy + 1, C(100, 70, 48));
                break;
            case "battle_after_win":
                Fire(fx, fy, 1.2f);
                Man("cheer", 112, fy, AnyCloth()); Man("cheer", 158, fy + 1, AnyCloth(), true); Man("sit", 96, fy + 5, AnyCloth()); Man("cheer", 176, fy + 4, AnyCloth(), true);
                break;
            default:
                Fire(fx, fy);
                Man("sit", 114, fy + 2, AnyCloth()); Man("sit", 156, fy + 3, AnyCloth(), true); Man("stand", 176, fy - 1, AnyCloth(), true); Man("kneel", 98, fy + 5, AnyCloth());
                break;
        }
        smokes.Add((flames.Count > 0 ? flames[0].X : fx, 74, 0.7f, Mix(haze, Color.Gray, 0.4f)));
        fireflies = !winter && Dark;
        Frame(true);
    }

    /// Spears stood together and shields leant on them.
    void Rack(int x, int y)
    {
        var shaft = Mix(Timber, ink, Dark ? 0.45f : 0.3f);
        for (int i = -1; i <= 1; i++) { Line(x + i * 6, y, x - i * 3, y - 24, shaft); Fill(x - i * 3, y - 27, 1, 3, C(176, 184, 196)); }
        Disc(x - 5, y - 4, 4.5f, Mix(arms.Cloth, ink, Dark ? 0.45f : 0.2f)); Disc(x - 5, y - 4, 1.2f, rim);
        Disc(x + 6, y - 3, 3.5f, Mix(Timber, ink, 0.4f)); Disc(x + 6, y - 3, 1, rim);
    }

    void Mound(int x, int y)
    {
        var c = Mix(C(98, 76, 56), ink, 0.3f);
        Poly(c, (x - 17, y), (x - 9, y - 5), (x + 7, y - 6), (x + 17, y));
        Line(x - 12, y - 4, x + 8, y - 6, Mix(c, rim, 0.4f));
        Line(x, y - 5, x, y - 24, C(150, 150, 162)); Line(x - 4, y - 18, x + 4, y - 18, C(96, 70, 44), 2);
    }

    void RoadScene()
    {
        Country(id == "snow_pass");
        Ground(66);
        for (int i = 0; i < 7; i++) { int x = new[] { 20, 46, 66, 190, 214, 240, 94 }[i]; Oak(x, 70 + i % 3 * 3, 18 + i % 3 * 6, Leaf(0.15f)); }
        Road(150, 66, 120, 118);
        switch (id)
        {
            case "broken_axle":
                Wagon(122, 90, true);
                Man("kneel", 100, 92, AnyCloth()); Man("stand", 158, 88, AnyCloth(), true); Man("horse", 184, 83, C(100, 70, 48));
                break;
            case "road_peddler":
                Man("mule", 138, 90, C(120, 96, 76)); Man("old", 116, 91, C(130, 62, 52)); Man("spear", 172, 92, AnyCloth(), true); Man("dog", 98, 93, C(150, 120, 90));
                break;
            case "road_deserters":
                for (int i = 0; i < 4; i++) Man(i == 2 ? "spear" : "stand", 114 + i * 15, 84 + i % 2 * 5, C(104, 94, 84), true, 1, C(90, 70, 60));
                break;
            case "rain_march":
                rain = true;
                for (int i = 0; i < 9; i++) Man(i % 3 == 0 ? "spear" : "walk", 160 - i * 12 + (i % 2) * 3, 74 + i * 2.4f, AnyCloth(), true);
                break;
            case "snow_pass":
                for (int i = 0; i < 6; i++) Man(i % 2 == 0 ? "walk" : "spear", 106 + i * 17, 90 - i * 3.4f, AnyCloth());
                break;
            case "province_boundary":
                Fill(148, 58, 7, 24, Mix(Stone, ink, 0.2f)); Line(148, 58, 154, 58, rim); Fill(150, 62, 3, 3, arms.Cloth);
                Man("rider", 112, 89, arms.ClothDark); Man("spear", 172, 82, C(120, 40, 48), true, 1, C(160, 40, 40));
                break;
            case "origin_pilgrim":
                for (int i = 0; i < 3; i++) Man("old", 112 + i * 20, 90 - i * 5, AnyCloth());
                break;
            default:
                Man("rider", 126, 88, AnyCloth()); Banner(142, 82, 28, 9, 12, arms);
                for (int i = 0; i < 4; i++) Man(i % 2 == 0 ? "spear" : "walk", 108 - i * 13, 90 + i, AnyCloth());
                break;
        }
        birds = id == "rain_march" ? 0 : 4;
        Frame(true);
    }

    void Wagon(int x, int y, bool broken)
    {
        var wood = Mix(C(120, 82, 48), ink, Dark ? 0.55f : 0.15f);
        var dark = Mix(wood, ink, 0.55f);
        int tilt = broken ? 7 : 0;
        Poly(Mix(Canvas, ink, Dark ? 0.5f : 0.1f), (x - 20, y - 20), (x - 14, y - 30), (x + 8, y - 30 + tilt / 2), (x + 17, y - 20 + tilt));
        for (int i = -12; i <= 8; i += 7) Line(x + i, y - 29 + (i + 14) * tilt / 40, x + i + 1, y - 19 + (i + 14) * tilt / 36, Mix(Canvas, ink, 0.35f));
        Poly(wood, (x - 22, y - 20), (x + 20, y - 20 + tilt), (x + 19, y - 11 + tilt), (x - 21, y - 11));
        Line(x - 22, y - 20, x + 20, y - 20 + tilt, Mix(wood, rim, 0.5f));
        Line(x - 21, y - 15, x + 19, y - 15 + tilt, dark);
        void Wheel(int wx, int wy, bool flat)
        {
            for (int a = 0; a < 40; a++)
            {
                float t = a * MathF.Tau / 40;
                Fill(wx + (int)MathF.Round(MathF.Cos(t) * (flat ? 10 : 8)), wy + (int)MathF.Round(MathF.Sin(t) * (flat ? 3 : 8)), 2, 2, dark);
            }
            for (int s = 0; s < 4; s++)
            {
                float t = s * MathF.PI / 4 + 0.3f;
                float dx = MathF.Cos(t) * (flat ? 9 : 7), dy = MathF.Sin(t) * (flat ? 2 : 7);
                Line(wx - dx, wy - dy, wx + dx, wy + dy, wood);
            }
            Disc(wx + 0.5f, wy + 0.5f, 1.6f, rim);
        }
        Wheel(x - 13, y - 8, false);
        if (broken) { Wheel(x + 32, y - 1, true); Fill(x + 8, y - 5, 12, 4, dark); } else Wheel(x + 12, y - 8, false);
    }

    void Ford()
    {
        Country();
        Ground(64);
        for (int x = 8; x < W; x += 23) Oak(x, 68 + r.Next(2), 12 + r.Next(10), Leaf(0.2f));
        Water(72, 90);
        Ground(90, null, 2);
        if (id == "spring_floods")
        {
            rain = true;
            Water(68, 94); Ground(95, null, 1);
            Oak(100, 80, 24, Leaf()); House(158, 82, 20, 9, Timber, Thatch);
            Line(112, 86, 134, 84, Mix(C(90, 60, 40), ink, 0.3f), 3);
        }
        else
        {
            for (int x = 96; x < 180; x += 13) Disc(x, 80 + x % 3, 3, Mix(Stone, ink, 0.35f)); // stepping stones
            Poly(Mix(C(96, 66, 42), ink, 0.2f), (128, 78), (166, 78), (160, 84), (133, 84)); // the toll boat
            Line(128, 78, 166, 78, rim);
            Man("old", 150, 80, C(110, 90, 70), true); Line(160, 56, 156, 84, Mix(Timber, ink, 0.4f));
            Line(70, 76, 128, 79, Mix(Stone, rim, 0.3f));
            House(184, 70, 20, 11, Timber, Thatch);
            Man("rider", 96, 94, AnyCloth());
        }
        birds = 3;
        Frame(true);
    }

    void Forest()
    {
        Range(58, 22, 50, 0.7f, 5);
        for (int layer = 0; layer < 3; layer++)
        {
            float far = 0.62f - layer * 0.25f;
            for (int x = -6; x < W + 10; x += 9 + layer * 4)
            {
                int px = x + r.Next(-3, 4);
                if (layer > 0 && Math.Abs(px - 140) < 14 + layer * 16) continue;
                Pine(px, 70 + layer * 8 + r.Next(4), 30 + layer * 14 + r.Next(14), Leaf(far));
            }
            if (layer == 0) Ground(70, Mix(land, ink, 0.25f));
        }
        Road(142, 70, 126, 76);
        // Shafts of light between the trunks.
        if (!Dark)
            for (int s = 0; s < 4; s++)
                for (int y = 0; y < 88; y++)
                    for (int x = 0; x < 9 - s % 2 * 4; x++)
                        if (Dith(x, y) < 0.7f) Blend((int)(112 + s * 23 - y * 0.35f) + x, y, orb, 0.16f);
        switch (id)
        {
            case "men_scout": Man("kneel", 118, 90, C(96, 104, 80)); Man("bow", 142, 86, AnyCloth()); break;
            case "origin_poacher": Man("kneel", 114, 90, C(96, 104, 80)); Line(122, 78, 122, 90, Timber); Man("dog", 164, 84, C(150, 100, 60), true); break;
            case "origin_outlaw": for (int i = 0; i < 4; i++) Man(i % 2 == 0 ? "stand" : "spear", 112 + i * 18, 86 + i % 2 * 5, C(80, 92, 66), i > 1); Fire(142, 92, 0.6f); break;
            case "grim_wolves":
                Man("wolf", 112, 88, C(90, 92, 104)); Man("wolf", 170, 83, C(70, 70, 82), true); Man("wolf", 146, 94, C(104, 100, 108), true);
                for (int i = 0; i < 7; i++) eyes.Add((new[] { 56, 78, 100, 180, 204, 228, 36 }[i], 66 + i % 3 * 5));
                break;
            case "weaver_road":
                var silk = C(220, 226, 236);
                for (int i = 0; i < 11; i++) { float a = i * MathF.PI / 10; for (int d = 0; d < 34; d++) Blend((int)(142 - MathF.Cos(a) * d * 1.5f), (int)(34 + MathF.Sin(a) * d), silk, 0.55f); }
                for (int ring = 8; ring < 34; ring += 7) for (int i = 0; i < 60; i++) { float a = i * MathF.PI / 59; Blend((int)(142 - MathF.Cos(a) * ring * 1.5f), (int)(34 + MathF.Sin(a) * ring), silk, 0.45f); }
                Man("lie", 130, 90, C(190, 196, 204)); Man("spear", 170, 92, AnyCloth(), true);
                break;
            case "lost_in_woods": Man("stand", 130, 86, AnyCloth()); Man("stand", 148, 87, AnyCloth(), true); Man("horse", 112, 94, C(100, 70, 48)); eyes.Add((76, 70)); break;
            default: Man("walk", 134, 88, AnyCloth()); Man("spear", 152, 84, AnyCloth()); break;
        }
        smokes.Add((70, 78, 0.8f, haze)); smokes.Add((200, 80, 0.8f, haze));
        fireflies = !winter;
        Frame(true, true);
    }

    void Hills()
    {
        Range(56, 38, 54, 0.66f, 23, true);
        Range(68, 30, 70, 0.38f, 29);
        Ground(70, null, 9);
        Oak(206, 70, 22, Leaf(0.15f));
        for (int i = 0; i < 12; i++) Disc(30 + r.Next(210), 78 + r.Next(16), 1 + r.Next(3), Mix(Stone, ink, 0.3f));
        switch (id)
        {
            case "kob_tracks":
                Poly(Mix(Stone, ink, 0.4f), (136, 76), (148, 44), (170, 38), (192, 52), (200, 78));
                Poly(Mix(Stone, ink, 0.55f), (170, 38), (192, 52), (200, 78), (184, 76), (178, 56));
                for (int i = 0; i < 40; i++) { int x = r.Next(148, 192), y = r.Next(48, 74); Line(x, y, x + r.Next(2, 7), y + r.Next(-2, 3), Mix(Stone, i % 3 == 0 ? rim : ink, i % 3 == 0 ? 0.25f : 0.6f)); }
                Line(148, 44, 170, 38, rim); Line(170, 38, 192, 52, Mix(Stone, rim, 0.3f));
                Poly(C(10, 6, 10), (160, 77), (163, 62), (172, 58), (180, 64), (182, 77)); // the cave
                eyes.Add((167, 68)); eyes.Add((174, 72));
                for (int i = 0; i < 9; i++) { Fill(92 + i * 7, 91 - i * 2 + i % 2 * 3, 3, 1, ink); Set(95 + i * 7, 90 - i * 2 + i % 2 * 3, ink); }
                Man("kneel", 104, 87, C(96, 104, 80)); Man("spear", 86, 89, AnyCloth());
                smokes.Add((171, 58, 0.5f, Color.Gray));
                break;
            case "map_found":
                var oak = Mix(C(112, 72, 42), ink, 0.15f);
                Poly(Mix(oak, ink, 0.3f), (131, 81), (129, 72), (147, 72), (146, 81)); // the lid thrown back
                Fill(130, 82, 17, 9, oak); Fill(133, 82, 2, 9, ink); Fill(142, 82, 2, 9, ink); Fill(130, 81, 17, 2, C(240, 196, 80));
                lights.Add(new(138, 80, 16, C(90, 66, 16))); motes = true;
                Man("kneel", 118, 91, AnyCloth()); Man("stand", 160, 90, AnyCloth(), true); Fill(150, 82, 7, 6, C(226, 210, 170));
                break;
            default:
                for (int i = 0; i < 13; i++) Man("sheep", 88 + r.Next(110), 76 + i * 1.5f, C(214, 208, 192), i % 2 == 0);
                Man("old", 112, 90, C(122, 92, 66)); Man("dog", 132, 92, C(90, 70, 56));
                break;
        }
        birds = 5;
        Frame(false);
    }

    void Sea()
    {
        // Headlands on the left, the open water, a cog far out, and the strand.
        for (int x = 0; x < 96; x++)
        {
            int top = (int)(40 + x * x * 0.0035f + Noise(x * 0.12f, 51) * 5);
            Fill(x, top, 1, 66 - top, Mix(Mix(Stone, ink, 0.4f), haze, 0.35f)); Set(x, top, Mix(land, rim, 0.3f)); Set(x, top + 1, Mix(land, haze, 0.35f));
        }
        Water(64, 86);
        var hull = Mix(C(74, 50, 36), ink, 0.25f);
        Poly(hull, (164, 66), (194, 65), (188, 71), (170, 71));
        Line(179, 44, 179, 66, hull);
        Poly(Mix(Canvas, haze, 0.15f), (170, 48), (190, 48), (188, 62), (171, 61));
        for (int x = 173; x < 189; x += 5) Line(x, 48, x, 61, Mix(arms.Cloth, haze, 0.15f), 2);
        Ground(84, Mix(C(178, 154, 112), ink, Dark ? 0.55f : 0.05f), 3, false);
        for (int x = 0; x < W; x++) { int y = 84 - (int)(3 * (Noise(x / 46f, 31) - 0.5f) * 2); Set(x, y, C(220, 230, 232)); if (Noise(x * 0.3f, 8) > 0.5f) Set(x, y - 1, C(220, 230, 232)); if (x % 7 == 0) glints.Add((x, y - 1, 5)); }
        for (int i = 0; i < 7; i++) Disc(new[] { 30, 44, 58, 210, 228, 90, 190 }[i], 86 + i % 3 * 3, 3 + i % 3 * 2, Mix(Stone, ink, 0.5f));
        if (id == "coast_wreck")
        {
            var rib = Mix(hull, ink, 0.3f);
            Poly(rib, (96, 88), (150, 92), (140, 97), (108, 95));
            for (int i = 0; i < 6; i++) Line(104 + i * 8, 90 + i / 3, 100 + i * 8, 74 + i % 3 * 4, rib, 2);
            Line(124, 90, 152, 66, rib, 2); Poly(Mix(Canvas, ink, 0.2f), (150, 68), (156, 82), (146, 84), (142, 75));
            Fill(160, 90, 9, 7, Mix(C(130, 88, 50), ink, 0.2f)); Man("kneel", 176, 96, AnyCloth(), true);
        }
        else { Man("spear", 118, 94, AnyCloth(), true); Man("old", 136, 95, AnyCloth(), true); }
        birds = 7;
        Frame(false);
    }

    void Village(bool burning)
    {
        Country();
        Ground(68);
        if (id == "famine") for (int y = 72; y < 98; y += 4) for (int x = 20 + y % 9; x < 246; x += 6) Line(x, y, x - 1, y - 2 - y % 3, Mix(C(170, 140, 90), ink, 0.3f)); // stubble, nothing standing
        for (int i = 0; i < 5; i++) Oak(34 + i * 52 + r.Next(14), 70, 16 + r.Next(9), id is "famine" ? Mix(C(110, 90, 66), ink, 0.35f) : Leaf(0.3f));
        Tower(176, 74, 11, 28, Stone, true, 0.2f);
        House(150, 74, 18, 9, Timber, Thatch, false, 0.3f);
        House(70, 80, 28, 15, Timber, Thatch, true, 0, burning);
        House(108, 76, 20, 11, Timber, Tile, true, 0.12f);
        House(164, 83, 30, 15, Timber, Thatch, true, 0, burning && id != "pretender");
        House(204, 76, 18, 10, Timber, Thatch, false, 0.2f, burning);
        if (burning)
        {
            foreach (var (x, y, s) in new[] { (84, 66, 1.4f), (178, 69, 1.2f), (213, 66, 0.8f), (118, 70, 0.7f) }) { Fire(x, y, s, false); smokes.Add((x, y - 12, 1.4f, C(46, 36, 44))); }
            if (id == "brigand_king") { Man("rider", 128, 90, C(70, 50, 44)); Man("spear", 152, 91, C(70, 50, 44), false, 1, C(120, 30, 30)); Man("cheer", 104, 92, C(80, 60, 44)); }
            else if (id == "pretender") { Man("rider", 132, 90, C(110, 40, 60)); Banner(148, 86, 36, 12, 16, Style.Sides[1]); for (int i = 0; i < 4; i++) Man("cheer", 96 + i * 10 + (i > 1 ? 56 : 0), 92 + i % 2 * 2, AnyCloth(), i > 1); }
            else { Man("walk", 116, 92, AnyCloth(), true); Man("woman", 136, 90, AnyCloth(), true); Man("walk", 154, 93, AnyCloth()); }
        }
        else
        {
            Road(132, 76, 128, 60);
            Well(142, 84);
            switch (id)
            {
                case "famine": Man("old", 116, 92, C(110, 96, 90)); Man("woman", 130, 91, C(104, 88, 88)); Man("lie", 156, 94, C(120, 104, 92)); Man("crow", 100, 88, C(30, 26, 34)); crows = 4; break;
                case "recruits_square": for (int i = 0; i < 5; i++) Man("stand", 92 + i * 12, 90 + i % 2 * 2, AnyCloth()); Man("spear", 168, 92, arms.ClothDark, true); break;
                case "unkept_village": crows = 7; Man("old", 120, 92, C(110, 96, 90)); Man("woman", 164, 93, AnyCloth(), true); break;
                case "origin_surgeon": Man("lie", 112, 93, C(160, 150, 130)); Man("kneel", 132, 94, C(130, 62, 52), true); Man("woman", 96, 90, AnyCloth()); break;
                default: Man("woman", 104, 90, AnyCloth()); Man("old", 124, 91, AnyCloth(), true); Man("stand", 160, 93, AnyCloth(), true); Man("dog", 90, 94, C(150, 120, 90)); Man("sheep", 190, 92, C(214, 208, 192), true); break;
            }
            smokes.Add((88, 58, 0.6f, Mix(haze, Color.White, 0.3f))); birds = 4;
        }
        Frame(true);
    }

    void Well(int x, int y)
    {
        var c = Mix(Stone, ink, Dark ? 0.55f : 0.2f);
        Fill(x - 6, y - 5, 12, 6, c); Line(x - 6, y - 5, x + 5, y - 5, Mix(c, rim, 0.5f));
        Line(x - 6, y - 5, x - 6, y - 15, Mix(Timber, ink, 0.5f)); Line(x + 5, y - 5, x + 5, y - 15, Mix(Timber, ink, 0.5f));
        Poly(Mix(Thatch, ink, 0.3f), (x - 9, y - 14), (x, y - 20), (x + 9, y - 14));
    }

    void Town()
    {
        Country();
        Ground(68);
        for (int i = 0; i < 8; i++) House(32 + i * 27 + r.Next(5), 66 + r.Next(4), 17 + r.Next(7), 10 + r.Next(8), Timber, i % 2 == 0 ? Tile : Thatch, false, 0.42f);
        Tower(78, 68, 10, 34, Stone, true, 0.35f); Tower(188, 68, 13, 26, Stone, false, 0.35f);
        House(36, 80, 30, 22, Timber, Tile); House(70, 78, 26, 17, Timber, Thatch, true, 0.08f);
        House(172, 78, 24, 19, Timber, Thatch, true, 0.08f); House(200, 81, 32, 24, Timber, Tile);
        // The cobbled square.
        for (int y = 80; y < H; y += 3) for (int x = 40 + y / 3 % 2 * 4; x < 228; x += 8) { Line(x, y, x + 4, y, Mix(Stone, ink, Dark ? 0.6f : 0.35f)); Set(x + 1, y - 1, Mix(Stone, rim, 0.2f)); }
        switch (id)
        {
            case "smith_offer": Forge(); break;
            case "men_wedding":
                for (int i = 0; i <= 20; i++) { int x = 80 + i * 6, y = 58 + (int)(MathF.Sin(i * MathF.PI / 10) * 5); Line(x, y, x + 6, y + (i % 20 < 10 ? 1 : -1), ink); Fill(x, y + 1, 3, 3, i % 3 == 0 ? arms.Cloth : i % 3 == 1 ? C(226, 190, 90) : C(190, 70, 70)); }
                Man("woman", 134, 90, C(222, 214, 200)); Man("stand", 146, 90, arms.Cloth, true);
                Man("cheer", 110, 92, AnyCloth()); Man("cheer", 170, 92, AnyCloth(), true); Man("lute", 188, 94, C(130, 62, 52), true); Man("woman", 94, 94, AnyCloth());
                break;
            case "tavern_brawl":
                House(100, 80, 62, 24, Timber, Thatch); lights.Add(new(131, 76, 34, C(120, 64, 18))); Fill(124, 66, 15, 14, C(250, 170, 70));
                Line(160, 62, 170, 62, ink); Fill(163, 63, 7, 8, C(170, 60, 44));
                Man("cheer", 118, 92, C(130, 62, 52)); Man("cheer", 134, 91, C(80, 88, 112), true); Man("lie", 156, 94, AnyCloth()); Man("bow", 98, 93, AnyCloth());
                break;
            case "tavern" or "origin_tourney" or "trait_lionheart":
                Man("cheer", 130, 90, arms.ClothDark); for (int i = 0; i < 5; i++) Man("stand", 90 + i * 12 + (i > 2 ? 36 : 0), 92 + i % 2 * 3, AnyCloth(), i > 2);
                break;
            case "origin_forge": Forge(); break;
            case "fief_unrest":
                for (int i = 0; i < 9; i++) Man(i % 2 == 0 ? "cheer" : "stand", 88 + i * 11, 88 + i % 3 * 4, AnyCloth(), i > 4);
                Fire(104, 78, 0.35f, false); Fire(170, 79, 0.35f, false); Line(104, 80, 104, 88, ink); Line(170, 81, 170, 88, ink);
                break;
            default:
                Stall(104, 86, arms.Cloth); Stall(166, 88, C(170, 120, 50));
                Man("stand", 126, 92, AnyCloth()); Man("woman", 146, 91, AnyCloth(), true); Man("old", 190, 94, AnyCloth(), true); Man("dog", 86, 94, C(150, 120, 90));
                break;
        }
        smokes.Add((46, 50, 0.6f, Mix(haze, Color.White, 0.3f))); birds = 5;
        Frame(false);
    }

    void Stall(int x, int y, Color awning)
    {
        var c = Mix(awning, ink, Dark ? 0.5f : 0.12f);
        Line(x - 11, y, x - 11, y - 15, Mix(Timber, ink, 0.4f)); Line(x + 11, y, x + 11, y - 15, Mix(Timber, ink, 0.4f));
        Fill(x - 12, y - 8, 25, 4, Mix(Timber, ink, 0.2f));
        for (int i = -10; i < 10; i += 4) Disc(x + i, y - 9, 1.6f, i % 8 == 0 ? C(190, 80, 50) : C(200, 160, 70));
        for (int i = -14; i < 14; i += 4) Poly(i % 8 == 0 ? Mix(Canvas, ink, 0.15f) : c, (x + i, y - 19), (x + i + 4, y - 19), (x + i + 4, y - 14), (x + i + 2, y - 12), (x + i, y - 14));
    }

    /// The smith's open front: the forge's mouth glowing, the anvil in its light, sparks off the hammer.
    void Forge()
    {
        var timber = Mix(C(92, 62, 42), ink, 0.3f);
        Fill(92, 52, 86, 36, Mix(C(40, 26, 22), ink, 0.3f));
        Poly(Mix(Thatch, ink, 0.35f), (84, 54), (104, 40), (170, 40), (188, 54));
        Line(84, 53, 104, 40, rim); Line(104, 40, 170, 40, Mix(Thatch, rim, 0.4f));
        Fill(92, 52, 3, 36, timber); Fill(175, 52, 3, 36, timber); Fill(92, 52, 86, 2, timber);
        Fill(100, 56, 44, 32, Mix(Stone, ink, 0.4f));
        Poly(C(150, 48, 18), (107, 80), (109, 66), (122, 60), (135, 66), (137, 80));
        Poly(C(240, 128, 40), (112, 80), (115, 69), (122, 65), (129, 69), (132, 80));
        Fire(122, 69, 0.45f, false); // above the anvil: what moves is laid over the painting smokes.Add((122, 40, 0.8f, C(70, 62, 66)));
        // The anvil, big and plain against the fire's light.
        var iron = C(24, 22, 30);
        Fill(117, 83, 16, 7, timber);
        Fill(120, 77, 9, 6, iron); Fill(113, 72, 25, 5, iron); Poly(iron, (113, 72), (101, 73), (113, 76));
        Line(102, 72, 108, 72, C(255, 214, 140)); Line(126, 72, 137, 72, Mix(iron, rim, 0.5f));
        Man("bow", 150, 91, C(150, 100, 70), true, 1, C(90, 60, 40), 122);
        Line(141, 74, 134, 63, timber); Fill(131, 60, 7, 5, C(150, 150, 164));
        for (int i = 0; i < 14; i++) Set(126 + r.Next(-10, 11), 70 - r.Next(0, 10), i % 2 == 0 ? C(255, 230, 150) : C(255, 150, 60));
        lights.Add(new(124, 70, 20, C(70, 40, 12)));
    }

    /// Inside a lord's hall: coursed stone, tall windows on the evening, banners, torches, and who sits or stands there.
    /// The muster yard before the barracks: palisade, arms on their racks, straw butts, trodden earth.
    void DrillYard()
    {
        Country();
        Ground(66);
        var wood = Mix(Timber, haze, 0.15f);
        for (int x = -2; x < W; x += 6)
        {
            int top = 46 + r.Next(3);
            Fill(x, top, 5, 68 - top, Mix(wood, ink, 0.15f + r.Next(3) * 0.07f));
            Poly(Mix(wood, rim, 0.2f), (x, top), (x + 2.5f, top - 4), (x + 5, top));
        }
        Fill(0, 54, W, 2, Mix(wood, ink, 0.4f));
        for (int y = 68; y < H; y++)
            for (int x = 0; x < W; x++)
                if (Noise(x / 9f, y / 3) > 0.55f - (y - 68) * 0.008f) Blend(x, y, C(118, 90, 60), 0.75f);
        foreach (int x in new[] { 22, 244 }) { Disc(x, 56, 7, Thatch); Disc(x, 56, 4, C(160, 50, 44)); Disc(x, 56, 2, Thatch); Line(x - 4, 62, x - 6, 70, ink); Line(x + 4, 62, x + 6, 70, ink); }
        Rack(54, 68); Rack(210, 68);
        Banner(92, 66, 40, 12, 18, arms); Banner(174, 66, 40, 12, 18, arms);
    }

    /// A tavern's common room: the hearth, the barrels and the bar, drinkers at the trestles.
    void Taproom()
    {
        var wall = C(78, 52, 40);
        Fill(0, 0, W, 76, wall);
        for (int x = 0; x < W; x += 12) { Line(x, 0, x, 75, Mix(wall, ink, 0.35f)); Line(x + 1, 0, x + 1, 75, Mix(wall, rim, 0.06f)); }
        var beam = C(58, 36, 24);
        Fill(0, 0, W, 7, beam); Fill(0, 7, W, 1, ink); Fill(0, 30, W, 3, beam);
        foreach (int x in new[] { 4, 88, 178, 258 }) { Fill(x, 0, 5, 76, beam); Line(x, 7, x, 75, Mix(beam, rim, 0.2f)); }
        // The hearth, stone about a black mouth.
        var stone = C(110, 100, 96);
        Fill(112, 22, 46, 54, Mix(stone, ink, 0.3f)); Fill(108, 36, 54, 5, stone);
        for (int y = 42; y < 76; y += 6) for (int x = 113 + y / 6 % 2 * 4; x < 154; x += 9) Fill(x, y, 7, 4, Mix(stone, ink, 0.15f + r.Next(3) * 0.1f));
        Disc(135, 58, 13, C(16, 10, 12)); Fill(122, 58, 27, 18, C(16, 10, 12));
        Fire(135, 72, 1.25f);
        Banner(135, 34, 22, 13, 14, arms);
        // Barrels on their stands and the bar before them.
        foreach (var (bx, by) in new[] { (22, 46), (40, 46), (58, 46), (31, 33), (49, 33) })
        {
            Disc(bx, by + 8, 8, C(116, 74, 42)); Disc(bx, by + 8, 5, C(138, 92, 54)); Line(bx - 7, by + 5, bx + 7, by + 5, C(60, 58, 62)); Line(bx - 7, by + 11, bx + 7, by + 11, C(60, 58, 62));
            Fill(bx, by + 11, 2, 3, C(196, 160, 80));
        }
        Man("stand", 74, 66, C(120, 90, 70), true);
        Fill(8, 62, 80, 4, C(146, 100, 62)); Fill(10, 66, 76, 14, C(96, 62, 40)); Line(8, 62, 87, 62, rim);
        for (int x = 16; x < 82; x += 9) Fill(x, 58, 3, 4, C(170, 150, 110));
        // A window on the night, and shelves of crocks.
        Fill(196, 12, 22, 17, Mix(wall, ink, 0.6f)); Fill(198, 14, 18, 13, skyMid); Line(207, 14, 207, 26, ink); Line(198, 20, 215, 20, ink);
        Fill(224, 44, 32, 2, beam);
        for (int x = 226; x < 252; x += 7) Fill(x, 38, 5, 6, Mix(C(150, 110, 80), ink, r.Next(3) * 0.2f));
        // The floor and the trestles.
        for (int y = 76; y < H; y++)
            for (int x = 0; x < W; x++)
                Set(x, y, Mix(C(96, 66, 44), ink, 0.25f + ((y - 76) % 7 == 0 || (x + (y - 76) / 7 * 23) % 46 == 0 ? 0.3f : 0)));
        foreach (int tx in new[] { 84, 188 })
        {
            Man("sit", tx - 4, 90, AnyCloth()); Man(tx < 100 ? "lute" : "sit", tx + 40, 90, AnyCloth(), true);
            Fill(tx, 84, 34, 3, C(150, 102, 62)); Line(tx, 84, tx + 33, 84, rim); Fill(tx + 3, 87, 3, 9, ink); Fill(tx + 28, 87, 3, 9, ink);
            Fill(tx + 8, 80, 3, 4, C(190, 170, 120)); Fill(tx + 22, 81, 3, 3, C(190, 170, 120));
            Fill(tx + 15, 78, 2, 6, C(228, 220, 190)); Fire(tx + 16, 77, 0.2f, false);
        }
        Man("cheer", 176, 82, AnyCloth()); Man("dog", 154, 92, C(140, 96, 60), true);
        motes = true;
    }

    void Hall()
    {
        bool plot = id == "lord_plot";
        var wall = Mix(Stone, C(40, 26, 34), plot ? 0.75f : 0.5f);
        Fill(0, 0, W, 76, wall);
        for (int y = 2; y < 76; y += 6)
            for (int x = -(y / 6 % 2) * 7; x < W; x += 14) { Line(x, y, x + 13, y, Mix(wall, ink, 0.4f)); Line(x, y, x, y + 5, Mix(wall, ink, 0.3f)); }
        foreach (int x in new[] { 74, 192 })
        {
            var pane = plot ? C(36, 48, 90) : skyLow;
            Disc(x, 26, 9, Mix(wall, ink, 0.55f)); Fill(x - 9, 26, 19, 30, Mix(wall, ink, 0.55f));
            Disc(x, 26, 7, pane); Fill(x - 7, 26, 15, 28, pane);
            Line(x, 19, x, 53, ink); Line(x - 7, 36, x + 7, 36, ink);
            for (int y = 40; y < 96; y++) for (int i = 0; i < 14; i++) if (Dith(i, y) < 0.5f) Blend(x - 7 + i + (y - 40) / 2, y, pane, 0.1f);
        }
        foreach (int x in new[] { 40, 104, 162, 226 })
        {
            Fill(x - 5, 0, 10, 76, Mix(wall, ink, 0.2f)); Fill(x - 5, 0, 2, 76, Mix(wall, rim, 0.18f)); Fill(x - 7, 70, 14, 6, Mix(wall, ink, 0.1f));
        }
        Banner(94, 62, 52, 15, 28, arms); Banner(155, 62, 52, 15, 28, id == "lord_insult" ? Style.Sides[1] : arms);
        // The floor: flags running back, and a red runner.
        for (int y = 76; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                float k = (y - 76) / 24f, u = (x - 133) / (0.6f + k);
                var c = Mix(Mix(Stone, ink, 0.55f), ink, ((int)MathF.Floor(u / 34) + (y - 76) / 6) % 2 == 0 ? 0.25f : 0);
                if (Math.Abs(u) < 26) c = Mix(C(130, 40, 40), ink, Math.Abs(u) > 22 ? 0.1f : 0.4f);
                Set(x, y, c);
            }
        foreach (int x in new[] { 40, 104, 162, 226 }) { Line(x, 44, x, 50, ink, 2); if (!plot || x == 162) Fire(x, 43, 0.3f, false); }
        switch (id)
        {
            case "liege_summons_feast" or "lord_insult":
                for (int i = 0; i < 6; i++) Man("sit", 82 + i * 20, 82, AnyCloth(), i > 2);
                Fill(66, 79, 136, 5, Mix(C(130, 86, 52), ink, 0.15f)); Line(66, 79, 201, 79, rim); Fill(70, 84, 3, 9, ink); Fill(196, 84, 3, 9, ink);
                for (int i = 0; i < 9; i++) { Fill(74 + i * 14, 76, 3, 3, i % 3 == 0 ? C(200, 130, 60) : C(214, 180, 90)); }
                lights.Add(new(133, 76, 40, C(70, 44, 14)));
                Man(id == "lord_insult" ? "cheer" : "stand", 120, 96, C(120, 40, 60)); Man("stand", 160, 96, arms.ClothDark, true);
                break;
            case "lord_plot":
                Fill(116, 78, 34, 4, Mix(C(120, 80, 50), ink, 0.2f)); Fill(120, 82, 3, 12, ink); Fill(143, 82, 3, 12, ink);
                Fill(132, 71, 2, 7, C(226, 218, 190)); Fire(133, 70, 0.18f, false); Fill(122, 76, 8, 2, C(220, 206, 168));
                Man("old", 106, 92, C(40, 28, 44)); Man("stand", 160, 92, C(34, 34, 52), true);
                break;
            default:
                Fill(121, 50, 25, 28, Mix(C(110, 70, 44), ink, 0.2f)); Fill(124, 54, 19, 22, Mix(C(140, 40, 46), ink, 0.2f)); Line(121, 50, 145, 50, rim);
                Fill(116, 76, 35, 4, Mix(Stone, ink, 0.2f));
                Man("sit", 133, 77, C(130, 50, 90));
                Man(id == "free_crown" ? "kneel" : "bow", 112, 93, arms.ClothDark);
                Man("spear", 90, 84, AnyCloth()); Man("spear", 180, 84, AnyCloth(), true);
                break;
        }
        motes = !plot;
    }

    void Court()
    {
        Country();
        Ground(70);
        // The castle on its rise.
        Poly(Mix(land, ink, 0.3f), (70, 74), (100, 62), (176, 62), (212, 74));
        Tower(108, 66, 12, 36, Stone, true, 0.1f); Tower(160, 66, 12, 32, Stone, true, 0.1f);
        Wall(116, 162, 66, 18, Stone, 0.1f);
        Tower(128, 52, 18, 28, Stone, false, 0.16f); Tower(94, 70, 14, 22, Stone); Tower(170, 70, 14, 22, Stone);
        Wall(106, 172, 70, 11, Stone);
        Poly(C(16, 10, 16), (134, 70), (134, 63), (139, 60), (144, 63), (144, 70));
        Banner(134, 24, 12, 11, 8, arms);
        Road(139, 70, 134, 54);
        if (id == "tournament" || id is "rival_lists")
        {
            for (int i = 0; i < 6; i++) { int x = 28 + i * 42 + (i > 2 ? 4 : 0); var cl = Style.Sides[i % 4].Cloth; Fill(x - 8, 66, 17, 11, Mix(Canvas, ink, 0.2f)); for (int s = -6; s < 8; s += 6) Fill(x + s, 66, 3, 11, Mix(cl, ink, 0.15f)); Poly(Mix(cl, ink, 0.1f), (x - 11, 67), (x, 54), (x + 12, 67)); }
            Man("rider", 100, 88, arms.Cloth); Man("rider", 182, 88, C(150, 50, 50), true, 1, C(190, 60, 50));
            Line(106, 76, 134, 80, Mix(Timber, rim, 0.3f), 2); Line(176, 76, 146, 80, Mix(Timber, rim, 0.3f), 2);
            Fill(60, 90, 150, 2, Mix(Timber, ink, 0.2f)); for (int x = 64; x < 210; x += 18) Fill(x, 86, 2, 10, Mix(Timber, ink, 0.35f));
        }
        else
        {
            Banner(84, 90, 40, 14, 22, arms); Banner(184, 90, 40, 14, 22, Style.Sides[1]);
            switch (id)
            {
                case "peace_offer": Man("rider", 140, 90, C(210, 206, 192), true); Line(134, 62, 134, 78, Timber); Fill(124, 62, 10, 7, C(234, 232, 224)); break;
                case "lord_gift": Man("mule", 150, 90, C(120, 96, 76), true); Man("bow", 124, 91, C(110, 50, 70)); break;
                case "free_crown": Man("kneel", 124, 91, arms.Cloth); Man("stand", 142, 90, C(130, 50, 90), true); Fill(130, 78, 7, 3, C(240, 200, 80)); Set(130, 76, C(240, 200, 80)); Set(133, 76, C(240, 200, 80)); Set(136, 76, C(240, 200, 80)); motes = true; break;
                default: Man("stand", 126, 90, arms.ClothDark); Man("stand", 152, 90, C(120, 40, 60), true, 1, C(160, 50, 50)); break;
            }
            Man("spear", 104, 88, AnyCloth()); Man("spear", 168, 88, AnyCloth(), true);
        }
        birds = 4;
        Frame(false);
    }

    void Battlefield()
    {
        Country();
        Ground(66, Mix(land, C(80, 50, 40), 0.4f));
        for (int i = 0; i < 38; i++) // spears and broken things left standing
        {
            int x = r.Next(20, 246), y = r.Next(70, 94);
            float far = Math.Clamp((80 - y) / 14f, 0, 0.5f);
            var c = Mix(Mix(Timber, ink, 0.55f), haze, far);
            Line(x, y, x + r.Next(-5, 6), y - 8 - (y - 66) / 3 - r.Next(5), c);
            if (i % 4 == 0) { Disc(x + 4, y, 3, Mix(c, ink, 0.3f)); Disc(x + 4, y - 0.5f, 1, rim); }
        }
        Man("lie", 74, 84, C(100, 90, 84)); Man("lie", 190, 88, C(110, 70, 60), true); Man("lie", 124, 76, Mix(C(90, 90, 100), haze, 0.3f));
        Banner(204, 82, 38, 13, 18, Style.Sides[1]);
        switch (id)
        {
            case "battle_looting": Man("kneel", 100, 89, AnyCloth()); Man("kneel", 160, 92, AnyCloth(), true); Man("walk", 138, 86, AnyCloth()); break;
            case "battle_wounded_foe": Man("lie", 142, 92, C(120, 50, 50), false, 1, C(150, 40, 40)); Man("spear", 118, 90, arms.ClothDark); break;
            case "bury_dead": Mound(112, 90); Mound(156, 94); Man("bow", 134, 91, AnyCloth()); Man("kneel", 180, 93, AnyCloth(), true); break;
            default: Man("stand", 118, 90, arms.ClothDark); Man("spear", 156, 91, AnyCloth(), true); break;
        }
        Man("crow", 92, 92, C(30, 26, 34)); Man("crow", 174, 80, C(30, 26, 34), true);
        crows = 9;
        smokes.Add((58, 76, 1, C(60, 50, 56))); smokes.Add((168, 68, 0.7f, C(60, 50, 56)));
        Frame(false);
    }

    void BlackFire()
    {
        Range(62, 28, 50, 0.5f, 61);
        Ground(70);
        foreach (var (x, w, h) in new[] { (44, 12, 28), (70, 16, 48), (182, 14, 40), (212, 10, 22) }) { Tower(x, 74, w, h, Stone, false, 0.2f); for (int i = 0; i < w; i += 3) Fill(x + i, 74 - h - 4, 2, r.Next(5, 12), Mix(skyMid, ink, 0.2f)); }
        // The fire that gives no smoke: black at the heart, edged in red, with the hollow crown over it.
        lights.Add(new(133, 80, 66, C(130, 14, 40)));
        for (int i = -13; i <= 13; i++)
        {
            float e = 1 - Math.Abs(i) / 15f;
            int h = (int)(36 * e * (0.6f + 0.4f * Noise(i * 0.7f, 5)));
            for (int j = 0; j < h; j++) Set(133 + i + (int)(MathF.Sin(j * 0.2f + i) * 2), 84 - j, j > h - 5 ? C(200, 40, 66) : j > h - 11 ? C(110, 14, 44) : C(14, 4, 14));
        }
        var iron = C(20, 14, 22);
        Fill(118, 28, 31, 5, iron);
        for (int i = 0; i < 5; i++) Poly(iron, (118 + i * 7, 29), (119.5f + i * 7, 18 + i % 2 * 5), (122 + i * 7, 29));
        Line(118, 32, 148, 32, C(210, 56, 70));
        switch (id)
        {
            case "flame_rival": Man("spear", 100, 90, arms.ClothDark); Man("spear", 168, 90, C(80, 20, 40), true, 1, C(40, 10, 20)); break;
            case "flame_end": Man("kneel", 108, 91, arms.ClothDark); break;
            default: Man("stand", 108, 90, arms.ClothDark); Man("old", 160, 89, C(40, 20, 40), true); break;
        }
        motes = true; crows = 5;
        Frame(false);
    }

    void Shrine()
    {
        Country();
        Ground(70);
        Oak(76, 78, 44, Leaf()); Oak(200, 74, 30, Leaf(0.2f));
        var stone = Mix(Stone, C(210, 200, 180), 0.35f);
        House(118, 76, 34, 20, stone, C(90, 80, 104), false);
        Tower(142, 76, 11, 34, stone, true);
        Line(147, 24, 147, 33, C(226, 190, 90)); Line(144, 27, 150, 27, C(226, 190, 90));
        Fill(130, 62, 5, 14, C(250, 180, 90)); lights.Add(new(132, 72, 22, C(100, 66, 20)));
        Road(132, 76, 124, 46);
        if (id.Contains("pilgrims")) for (int i = 0; i < 4; i++) Man("old", 96 + i * 17, 94 - i * 4, AnyCloth());
        else if (id == "lector_blessing") { Man("old", 152, 90, C(220, 212, 192), true); for (int i = 0; i < 4; i++) Man("kneel", 90 + i * 13, 90 + i % 2 * 4, AnyCloth()); }
        else { Man("kneel", 116, 91, AnyCloth()); Man("old", 156, 89, C(200, 190, 170), true); }
        motes = true; birds = 3;
        Frame(true);
    }

    void Ruin()
    {
        Country();
        Ground(70);
        var stone = Mix(Stone, haze, 0.08f);
        foreach (var (x, w, h) in new[] { (72, 10, 20), (90, 14, 44), (162, 12, 36), (186, 9, 14) })
        {
            Tower(x, 78, w, h, stone);
            for (int i = 0; i < w + 2; i += 2) { int cut = r.Next(3, 11); for (int y = 78 - h - 5; y < 78 - h + cut; y++) Set(x - 1 + i, y, Get(x - 14 + i, y)); }
        }
        // A broken arch springing from two piers.
        foreach (int x in new[] { 101, 160 }) { Fill(x, 55, 7, 24, Mix(stone, ink, 0.3f)); Fill(x + 5, 55, 2, 24, Mix(stone, rim, 0.25f)); Fill(x - 1, 54, 9, 3, Mix(stone, rim, 0.15f)); }
        for (int i = 0; i < 40; i++) { float a = MathF.PI * i / 52; float x = 133 - MathF.Cos(a) * 29, y = 56 - MathF.Sin(a) * 22; Fill((int)x - 2, (int)y - 2, 5, 5, Mix(stone, ink, 0.35f)); Set((int)x, (int)y - 2, Mix(stone, rim, 0.4f)); }
        for (int i = 0; i < 22; i++) { int x = r.Next(76, 192), y = r.Next(79, 90); Fill(x, y, 3 + r.Next(5), 2 + r.Next(2), Mix(stone, ink, 0.45f)); Fill(x, y, 3, 1, Mix(stone, rim, 0.3f)); }
        for (int i = 0; i < 40; i++) Disc(90 + r.Next(15), 40 + r.Next(36), 1, Leaf());
        if (id.Contains("chapel")) { Fill(130, 62, 5, 18, Mix(stone, ink, 0.2f)); Fill(124, 66, 17, 4, Mix(stone, ink, 0.2f)); motes = true; }
        Man("spear", 112, 92, AnyCloth()); Man("kneel", 148, 93, AnyCloth(), true);
        crows = 5;
        Frame(true);
    }

    void Stones()
    {
        Country();
        Ground(72, null, 6);
        var stone = Mix(Stone, ink, 0.2f);
        for (int i = 0; i < 9; i++)
        {
            float a = i * MathF.PI / 8, x = 133 - MathF.Cos(a) * 62, y = 78 - MathF.Sin(a) * 9 + (i is 0 or 8 ? 6 : 0);
            int h = 18 + r.Next(14), hw = 4 + r.Next(3);
            float far = MathF.Sin(a) * 0.3f;
            Poly(Mix(stone, haze, far), (x - hw, y), (x - hw + 1, y - h), (x + r.Next(-2, 3), y - h - 4), (x + hw - 1, y - h + 2), (x + hw, y));
            Line(x - hw, y, x - hw + 1, y - h, Mix(Mix(stone, rim, 0.55f), haze, far));
            if (i % 3 == 1) { Fill((int)x - 1, (int)y - h / 2, 3, 1, C(110, 220, 200)); Fill((int)x, (int)y - h / 2 - 2, 1, 5, C(110, 220, 200)); lights.Add(new((int)x, (int)y - h / 2, 14, C(16, 90, 76))); }
        }
        lights.Add(new(133, 84, 40, C(20, 62, 62)));
        Man("stand", 124, 90, C(100, 80, 96)); Man("kneel", 146, 92, AnyCloth(), true);
        motes = true; fireflies = true;
        Frame(false);
    }

    void Cairn()
    {
        Range(58, 32, 58, 0.66f, 19);
        Range(70, 18, 44, 0.4f, 7);
        Ground(72, null, 7);
        var stone = Mix(Stone, ink, 0.18f);
        for (int row = 0; row < 5; row++)
            for (int i = 0; i < 6 - row; i++)
            {
                float x = 112 + row * 5 + i * 10 + r.Next(-1, 2), y = 87 - row * 6;
                float a = r.Next(5, 8), b = r.Next(3, 6), t = r.Next(-2, 3);
                Poly(Mix(stone, ink, 0.55f), (x - a - 1, y + 1), (x - a + 1, y - b - 1), (x + t, y - b - 3), (x + a, y - b + 1), (x + a + 1, y + 2), (x, y + 4));
                Poly(Mix(stone, ink, r.NextSingle() * 0.25f), (x - a, y), (x - a + 2, y - b), (x + t, y - b - 2), (x + a - 1, y - b + 2), (x + a - 1, y), (x, y + 2));
                Line(x - a + 2, y - b, x + t, y - b - 2, Mix(stone, rim, 0.55f)); Line(x + t, y - b - 2, x + a - 1, y - b + 2, Mix(stone, rim, 0.35f));
            }
        Banner(137, 62, 34, 15, 19, arms);
        Man("bow", 98, 92, AnyCloth()); Man("kneel", 178, 93, AnyCloth(), true);
        birds = 5; motes = true;
        Frame(false);
    }

    void Mine()
    {
        Country(true);
        Ground(72);
        Poly(Mix(Mix(Stone, land, 0.3f), ink, 0.35f), (68, 80), (92, 48), (122, 34), (158, 40), (184, 56), (204, 80));
        Line(92, 48, 122, 34, Mix(Stone, rim, 0.4f)); Line(122, 34, 158, 40, Mix(Stone, rim, 0.4f)); Line(158, 40, 184, 56, Mix(Stone, rim, 0.25f));
        for (int i = 0; i < 24; i++) { int x = r.Next(94, 176), y = r.Next(46, 74); Line(x, y, x + r.Next(2, 8), y + r.Next(-1, 3), Mix(Stone, ink, 0.55f)); }
        var timber = Mix(C(140, 100, 62), ink, 0.25f);
        Fill(119, 56, 30, 24, C(8, 5, 8));
        Fill(116, 54, 4, 27, timber); Fill(148, 54, 4, 27, timber); Fill(113, 52, 42, 5, timber); Line(113, 52, 154, 52, Mix(timber, rim, 0.5f));
        Line(120, 62, 127, 56, timber, 2); Line(147, 62, 140, 56, timber, 2);
        Line(126, 80, 108, 99, Mix(Stone, rim, 0.2f)); Line(142, 80, 148, 99, Mix(Stone, rim, 0.2f));
        for (int i = 0; i < 5; i++) Line(125 - i * 4, 82 + i * 4, 143 + i, 82 + i * 4, timber);
        Fire(156, 64, 0.25f, false); eyes.Add((131, 68));
        Man("kneel", 106, 88, AnyCloth()); Man("spear", 164, 90, AnyCloth(), true);
        Frame(true, true);
    }

    void Hermit()
    {
        Range(58, 28, 50, 0.6f, 13);
        for (int x = 0; x < W; x += 11) Pine(x + r.Next(5), 72 + r.Next(4), 34 + r.Next(24), Leaf(0.3f));
        Ground(72);
        Poly(Mix(Thatch, ink, 0.3f), (108, 80), (134, 50), (162, 80));
        Line(108, 80, 134, 50, Mix(Thatch, rim, 0.45f));
        for (int i = 0; i < 26; i++) { int x = r.Next(116, 154), y = r.Next(62, 79); Line(x, y, x + (x < 134 ? -2 : 2), y + 4, Mix(Thatch, ink, 0.55f)); }
        Poly(C(250, 166, 70), (129, 80), (129, 70), (134, 66), (140, 70), (140, 80)); lights.Add(new(134, 76, 30, C(110, 58, 14)));
        smokes.Add((136, 50, 0.8f, Mix(haze, Color.White, 0.25f)));
        Man("old", 156, 90, C(120, 100, 80), true); Man("stand", 106, 91, AnyCloth());
        fireflies = true;
        Frame(true, true);
    }

    void Watchtower()
    {
        Range(60, 30, 66, 0.7f, 3);
        Range(70, 16, 40, 0.45f, 17);
        Ground(74);
        Poly(Mix(land, ink, 0.2f), (84, 80), (116, 60), (150, 60), (188, 80));
        Line(84, 80, 116, 60, Mix(land, rim, 0.3f));
        Tower(122, 64, 22, 46, Stone);
        Poly(C(14, 9, 14), (128, 64), (128, 56), (133, 52), (138, 56), (138, 64));
        Fire(133, 16, 0.5f, false); smokes.Add((133, 8, 0.8f, C(80, 70, 76)));
        Banner(144, 30, 20, 10, 13, arms);
        Road(133, 66, 116, 44);
        Man("spear", 112, 88, AnyCloth()); Man("spear", 160, 90, AnyCloth(), true);
        birds = 5;
        Frame(true);
    }

    void Spring()
    {
        Country();
        Ground(68);
        for (int x = 24; x < W; x += 31) Oak(x, 72 + r.Next(3), 24 + r.Next(14), Leaf(Math.Abs(x - 133) < 46 ? 0.35f : 0.1f));
        var stone = Mix(Stone, ink, 0.2f);
        Poly(Mix(stone, ink, 0.25f), (100, 80), (106, 62), (118, 52), (136, 48), (154, 56), (164, 68), (170, 80));
        Poly(Mix(stone, ink, 0.5f), (136, 48), (154, 56), (164, 68), (170, 80), (146, 80));
        Line(106, 62, 118, 52, Mix(stone, rim, 0.45f)); Line(118, 52, 136, 48, Mix(stone, rim, 0.45f));
        for (int i = 0; i < 44; i++) { int x = r.Next(106, 160), y = r.Next(55, 78); Line(x, y, x + r.Next(2, 7), y + r.Next(-1, 2), i % 3 == 0 ? Mix(stone, rim, 0.3f) : Mix(stone, ink, 0.55f)); }
        for (int i = 0; i < 70; i++) Disc(106 + r.Next(54), 49 + r.Next(10), 1, Leaf());
        for (int j = -9; j <= 9; j++)
        {
            int hw = (int)(46 * MathF.Sqrt(1 - j * j / 100f));
            for (int x = 134 - hw; x < 134 + hw; x++) { Set(x, 84 + j, Mix(Mix(C(80, 160, 170), skyLow, 0.3f), ink, (9 - j) / 40f + (Dark ? 0.45f : 0))); }
            if (j % 3 == 0) glints.Add((134 - hw / 2, 84 + j, 6)); glints.Add((134 + (j * 7) % 20, 84 + j, 3));
        }
        Line(134, 56, 134, 76, C(200, 236, 240), 2); smokes.Add((134, 82, 0.4f, C(220, 244, 248)));
        for (int i = 0; i < 18; i++) { int x = 86 + r.Next(96); int y = x < 100 || x > 168 ? 84 : 94; Line(x, y, x + r.Next(-2, 3), y - 5 - r.Next(5), Leaf()); }
        Man("kneel", 94, 90, AnyCloth());
        motes = true; birds = 3;
        Frame(true);
    }

    void Inn()
    {
        Country();
        Ground(70);
        Oak(66, 78, 36, Leaf()); Oak(210, 74, 26, Leaf(0.2f));
        House(96, 80, 58, 22, Timber, Thatch); House(148, 80, 30, 16, Timber, Tile);
        foreach (int x in new[] { 105, 119, 140 }) { Fill(x, 64, 6, 7, C(255, 184, 84)); Line(x + 3, 64, x + 3, 70, C(80, 50, 30)); lights.Add(new(x + 3, 70, 18, C(80, 42, 10))); }
        Line(190, 82, 190, 54, Mix(Timber, ink, 0.4f), 2); Line(190, 56, 202, 56, Mix(Timber, ink, 0.4f));
        Fill(193, 58, 10, 11, Mix(C(170, 60, 44), ink, 0.15f)); Disc(198, 63, 2.4f, C(226, 190, 90));
        smokes.Add((110, 48, 0.7f, Mix(haze, Color.White, 0.25f)));
        Road(130, 80, 120, 70);
        Man("horse", 84, 88, C(100, 70, 48)); Man("stand", 130, 90, AnyCloth()); Man("woman", 146, 89, AnyCloth(), true); Man("sit", 166, 91, AnyCloth(), true);
        birds = 2;
        Frame(true);
    }

    void Toll()
    {
        Country();
        Ground(66);
        for (int x = 16; x < W; x += 27) Oak(x, 70 + r.Next(2), 14 + r.Next(10), Leaf(0.25f));
        Water(74, 96);
        var stone = Mix(Stone, ink, Dark ? 0.5f : 0.15f);
        for (int x = 54; x <= 214; x++)
        {
            float k = (x - 134) / 80f;
            int top = (int)(66 + k * k * 16), arch = (int)(86 - 12 * MathF.Max(0, MathF.Sin((x - 54) % 53 / 53f * MathF.PI)));
            Fill(x, top, 1, Math.Max(3, arch - top), x % 9 == 0 ? Mix(stone, ink, 0.2f) : stone);
            Set(x, top, Mix(stone, rim, 0.55f)); Set(x, top - 3, Mix(stone, ink, 0.2f));
            if (x % 12 == 0) Fill(x, top - 3, 2, 3, stone);
        }
        for (int x = 54; x <= 214; x += 53) Fill(x - 3, 74, 7, 18, Mix(stone, ink, 0.25f));
        Tower(188, 76, 16, 30, Stone, true);
        Line(146, 68, 146, 56, ink, 2); for (int i = 0; i < 9; i++) Fill(146 - i * 5 - 4, 57, 5, 3, i % 2 == 0 ? C(190, 50, 40) : C(230, 224, 210));
        Man("spear", 156, 66, C(120, 96, 66), true); Man("rider", 92, 69, AnyCloth());
        Ground(96, null, 1);
        birds = 4;
        Frame(true);
    }

    void Mill()
    {
        Country();
        Ground(70);
        for (int y = 74; y < 98; y += 3) for (int x = 24 + y % 7; x < 244; x += 4) Line(x, y, x + 1, y - 3 - y % 2, Mix(winter ? Stone : C(214, 170, 80), ink, Dark ? 0.55f : 0.2f)); // standing corn
        var wall = Mix(Timber, ink, Dark ? 0.5f : 0.1f);
        Poly(wall, (122, 80), (127, 44), (147, 44), (152, 80));
        Poly(Mix(wall, ink, 0.3f), (141, 44), (147, 44), (152, 80), (142, 80));
        Poly(Mix(Tile, ink, 0.2f), (123, 45), (137, 33), (151, 45));
        Line(123, 45, 137, 33, rim);
        Fill(133, 68, 7, 12, Mix(C(70, 46, 30), ink, 0.3f)); Fill(134, 54, 4, 5, Dark ? C(255, 184, 84) : ink);
        for (int s = 0; s < 4; s++)
        {
            float a = 0.5f + s * MathF.PI / 2, dx = MathF.Cos(a), dy = MathF.Sin(a), nx = -dy * 7, ny = dx * 7;
            Poly(Mix(Canvas, ink, Dark ? 0.45f : 0.08f), (137 + dx * 9, 47 + dy * 9), (137 + dx * 34, 47 + dy * 34), (137 + dx * 34 + nx, 47 + dy * 34 + ny), (137 + dx * 9 + nx, 47 + dy * 9 + ny));
            for (int k = 10; k <= 34; k += 6) Line(137 + dx * k, 47 + dy * k, 137 + dx * k + nx, 47 + dy * k + ny, Mix(Timber, ink, 0.5f));
            Line(137, 47, 137 + dx * 35, 47 + dy * 35, Mix(Timber, ink, 0.55f), 2);
        }
        Disc(137.5f, 47.5f, 2.5f, ink);
        House(170, 80, 22, 11, Timber, Thatch);
        Man("old", 108, 90, AnyCloth()); Man("mule", 160, 93, C(150, 130, 100), true);
        birds = 7;
        Frame(true);
    }
}

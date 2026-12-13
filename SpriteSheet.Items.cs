using Microsoft.Xna.Framework;

namespace Ironfield;

/// Neutral pixel-art sprites for looted goods and company baggage stores (painted into Data/sprites/neutral/).
public sealed partial class SpriteSheet
{
    void ItemSprites()
    {
        var steelM = new Mat(Style.Steel);
        var plateM = new Mat(Color.Lerp(Style.Steel, Style.Iron, 0.45f), Pattern.Plate);
        var mailM = new Mat(Color.Lerp(Style.Steel, Style.Iron, 0.35f), Pattern.Mail);
        var ironM = new Mat(Style.Iron);
        var woodM = new Mat(Style.Wood, Pattern.Wood);
        var leatherM = new Mat(Style.Leather);
        var leatherDk = new Mat(Color.Lerp(Style.Leather, Color.Black, 0.32f));
        var brassM = new Mat(Style.Brass);
        var silverM = new Mat(new Color(218, 224, 232));
        var goldM = new Mat(new Color(236, 198, 78));
        var rubyM = new Mat(new Color(196, 44, 52));
        var furM = new Mat(new Color(132, 98, 66), Pattern.Hair);
        var furLt = new Mat(new Color(172, 138, 102), Pattern.Hair);
        var linenM = new Mat(Style.Linen, Pattern.Cloth);
        var grainM = new Mat(new Color(214, 182, 96), Pattern.Cloth);
        var breadM = new Mat(new Color(188, 128, 64));
        var cheeseM = new Mat(new Color(232, 198, 86));
        var bayM = new Mat(new Color(132, 86, 54), Pattern.Hair);
        var maneM = new Mat(new Color(52, 36, 26));
        var oakM = new Mat(new Color(112, 74, 44), Pattern.Wood);
        var inkM = Mat.Flat(new Color(32, 24, 30));

        // The six market goods and the stores are painted at twice the old size: they stand large on the stall.
        // goods.arms: a stand of crossed weapons, sword, spear and axe, tied with a strap
        {
            var c = new Canvas(36, 36);
            c.Line(5, 31, 28, 6, woodM, 0.45f, 2);       // spear shaft
            c.Line(27, 8, 32, 2, steelM, 0.8f, 3);       // spearhead
            c.Line(32, 3, 34, 1, steelM, 0.95f, 1);
            c.Line(31, 31, 10, 9, woodM, 0.35f, 3);      // axe haft
            c.Ellipse(9, 9, 6.5f, 5.5f, plateM, 0.15f);  // axe head
            c.Line(4, 6, 6, 12, steelM, 0.95f, 2);       // its edge
            c.Line(18, 3, 18, 24, steelM, 0.7f, 3);      // sword blade
            c.Line(18, 4, 18, 22, silverM, 0.95f, 1);    // fuller
            c.Set(18, 2, silverM, 1f);
            c.Line(12, 25, 24, 25, brassM, 0.7f, 2);     // crossguard
            c.Line(18, 27, 18, 31, leatherM, 0.4f, 3);   // grip
            c.Ellipse(18, 33, 2.2f, 2.2f, brassM, 0.6f); // pommel
            c.Rect(13, 17, 23, 21, leatherDk, 0.1f);     // the strap round them
            c.Rect(16, 18, 20, 20, goldM, 0.5f);
            Add("goods.arms/n", c);
        }

        // goods.armour: a breastplate with shoulder plates over a mail skirt, on a wooden stand
        {
            var c = new Canvas(36, 36);
            c.Line(18, 28, 18, 34, oakM, 0.3f, 3); c.Line(11, 34, 25, 34, oakM, 0.4f, 2);
            c.Body(22, 29, y => (9 - (y - 22) * 0.3f, 27 + (y - 22) * 0.3f), mailM, -0.05f);
            c.Body(6, 23, y => y < 14 ? (8 + (y - 6) * 0.1f, 28 - (y - 6) * 0.1f) : (9 + (y - 14) * 0.25f, 27 - (y - 14) * 0.25f), plateM, 0.12f);
            c.Ellipse(7.5f, 9, 4.8f, 4.2f, plateM, 0.22f); c.Ellipse(28.5f, 9, 4.8f, 4.2f, plateM, 0.02f); // pauldrons
            c.Ellipse(18, 6, 4.5f, 2.6f, inkM, 0.2f);    // neck
            c.Line(13, 6, 18, 9, brassM, 0.8f, 1); c.Line(18, 9, 23, 6, brassM, 0.8f, 1);
            c.Line(18, 10, 18, 21, silverM, 0.85f, 1);   // the ridge down the breast
            c.Rect(10, 21, 26, 24, leatherM, 0.1f);      // belt
            c.Rect(16, 21, 20, 24, goldM, 0.6f); c.Set(18, 22, inkM, 0.2f);
            Add("goods.armour/n", c);
        }

        // goods.harness: a saddle on its tree with girth and stirrup
        {
            var c = new Canvas(36, 36);
            c.Ellipse(18, 17, 14, 7.5f, leatherM, 0.08f);       // flap
            c.Body(9, 18, y => (7 + (y - 9) * 0.1f, 29 - (y - 9) * 0.1f), leatherDk, 0.1f); // seat
            c.Ellipse(8, 11, 4, 5, leatherM, 0.2f);             // pommel
            c.Ellipse(28, 10, 4.5f, 5.5f, leatherM, 0.05f);     // cantle
            c.Ellipse(18, 12, 7, 3, leatherDk, -0.15f);
            for (int x = 7; x <= 29; x += 4) c.Set(x, 20, goldM, 0.8f); // studs
            c.Line(17, 22, 17, 29, leatherDk, 0.4f, 2);         // stirrup leather
            c.Ellipse(17, 31, 4.5f, 3.8f, brassM, 0.35f); c.Ellipse(17, 31, 2.4f, 1.9f, inkM, 0.1f);
            c.Rect(13, 33, 21, 34, brassM, 0.55f);
            c.Line(26, 22, 29, 33, linenM, 0.3f, 3);            // girth
            Add("goods.harness/n", c);
        }

        // goods.silver: a chased platter, a tall ewer and a goblet
        {
            var c = new Canvas(36, 36);
            c.Ellipse(14, 19, 12.5f, 12.5f, silverM, 0.1f);     // platter
            c.Ellipse(14, 19, 9.5f, 9.5f, plateM, 0.05f);
            c.Ellipse(14, 19, 3.5f, 3.5f, silverM, 0.3f);
            for (int i = 0; i < 8; i++) c.Set(14 + (int)MathF.Round(MathF.Cos(i * 0.785f) * 7), 19 + (int)MathF.Round(MathF.Sin(i * 0.785f) * 7), goldM, 0.8f);
            c.Body(12, 27, y => y < 17 ? (25, 29) : (27 - MathF.Sin((y - 17) / 10f * 3.14f) * 4.5f - 1, 27 + MathF.Sin((y - 17) / 10f * 3.14f) * 4.5f + 1), silverM, 0.25f); // ewer
            c.Rect(24, 28, 30, 31, silverM, 0.15f); c.Line(24, 11, 31, 10, goldM, 0.85f, 1);
            c.Line(29, 14, 33, 18, silverM, 0.4f, 2); c.Line(33, 18, 30, 23, silverM, 0.3f, 2); // handle
            c.Body(24, 29, y => (6 + (y - 24) * 0.6f, 15 - (y - 24) * 0.6f), goldM, 0.3f);      // goblet
            c.Rect(9, 30, 12, 33, goldM, 0.2f); c.Rect(7, 33, 14, 34, goldM, 0.5f);
            Add("goods.silver/n", c);
        }

        // goods.trinkets: a velvet purse spilling coin, beads and a ring
        {
            var c = new Canvas(36, 36);
            var velvet = new Mat(new Color(120, 46, 62), Pattern.Cloth);
            c.Ellipse(15, 21, 11, 10, velvet, 0.08f);
            c.Body(7, 13, y => (11 + (y - 7) * 0.3f, 19 - (y - 7) * 0.3f), velvet, 0.02f);
            c.Ellipse(15, 7, 5.5f, 2.6f, velvet, 0.2f);
            c.Line(9, 13, 21, 13, goldM, 0.8f, 2); c.Line(20, 13, 23, 19, goldM, 0.55f, 1);
            foreach (var (x, y) in new[] { (26f, 31f), (20f, 32f), (31f, 29f), (27f, 27f), (13f, 32f) })
            { c.Ellipse(x, y, 3.4f, 2.2f, goldM, 0.25f); c.Set((int)x - 1, (int)y - 1, goldM, 0.95f); }
            c.Ellipse(29, 18, 4, 4, goldM, 0.3f); c.Ellipse(29, 18, 2, 2, inkM, 0.1f); c.Ellipse(29, 13.5f, 2.2f, 2.2f, rubyM, 0.6f);
            for (int i = 0; i < 7; i++) c.Ellipse(3 + i * 2.2f, 30 + MathF.Sin(i) * 2, 1.3f, 1.3f, silverM, 0.5f); // beads
            Add("goods.trinkets/n", c);
        }

        // goods.furs: rolled pelts, stacked and corded
        {
            var c = new Canvas(36, 36);
            void Roll(float y, float half, Mat m, float bias)
            {
                c.Ellipse(19, y, half, 5.2f, m, bias);
                c.Ellipse(19 - half + 2, y, 3.6f, 5, leatherDk, 0.05f);
                c.Ellipse(19 - half + 2, y, 1.8f, 2.6f, m, 0.35f);
            }
            Roll(28, 15, furM, -0.05f);
            Roll(19, 14, furLt, 0.1f);
            Roll(10, 12, new Mat(new Color(96, 72, 56), Pattern.Hair), 0.05f);
            foreach (int x in new[] { 15, 25 }) { c.Line(x, 5, x, 33, linenM, 0.25f, 2); c.Set(x, 19, brassM, 0.85f); }
            Add("goods.furs/n", c);
        }

        // Monster spoils (THE_WILD.md WI3/WI5): 8 trophy & reagent icons
        void Spoil(string id, Color body, Color trim, bool sharp = false)
        {
            var bm = new Mat(body); var tm = new Mat(trim);
            var c = new Canvas(18, 18);
            if (sharp)
            {
                c.Line(4, 14, 13, 4, bm, 0.2f, 3);
                c.Line(6, 13, 14, 5, tm, 0.5f, 1);
                c.Ellipse(5, 13, 2.4f, 2.2f, leatherDk, 0.05f);
            }
            else
            {
                c.Ellipse(9, 10, 5.8f, 4.6f, bm, 0.05f);
                c.Ellipse(9, 8.5f, 3.8f, 2.6f, tm, 0.25f);
                c.Line(5, 13, 13, 13, leatherDk, 0.1f, 1);
            }
            Add($"goods.{id}/n", c);
        }
        Spoil("troll_hide", new Color(82, 104, 68), new Color(114, 136, 94));
        Spoil("wyvern_sting", new Color(72, 112, 78), new Color(218, 206, 174), sharp: true);
        Spoil("spider_silk", new Color(216, 218, 226), new Color(244, 246, 252));
        Spoil("bear_pelt", new Color(112, 76, 48), new Color(148, 108, 72));
        Spoil("dire_fang", new Color(224, 218, 202), new Color(248, 244, 232), sharp: true);
        Spoil("grave_dust", new Color(108, 114, 126), new Color(164, 182, 198));
        Spoil("basilisk_eye", new Color(64, 108, 66), new Color(238, 186, 62));
        Spoil("harpy_quills", new Color(118, 86, 82), new Color(188, 152, 136), sharp: true);

        // store.food: a tied grain sack, a loaf and a wheel of cheese with a wedge cut from it
        {
            var c = new Canvas(36, 36);
            c.Ellipse(12, 22, 10.5f, 11.5f, linenM, 0.02f);
            c.Body(6, 13, y => (9 + (y - 6) * 0.2f, 15 - (y - 6) * 0.2f), linenM, -0.05f);
            c.Ellipse(12, 6, 5, 2.4f, linenM, 0.2f); c.Line(8, 11, 16, 11, leatherM, 0.6f, 2);
            c.Ellipse(12, 5.5f, 3, 1.4f, grainM, 0.3f);
            c.Ellipse(26, 29, 9, 5.5f, breadM, 0.12f);
            for (int i = 0; i < 3; i++) c.Line(21 + i * 4, 26, 23 + i * 4, 29, grainM, 0.55f, 1);
            c.Body(14, 22, y => (20, 34), cheeseM, 0.15f); c.Ellipse(27, 14, 7, 2.8f, cheeseM, 0.4f);
            c.Line(27, 14, 33, 22, leatherM, 0.4f, 1); c.Set(24, 18, leatherM, 0.3f); c.Set(29, 20, leatherM, 0.3f);
            Add("store.food/n", c);
        }

        // store.horse: a bay horse, head and neck, in a bridle
        {
            var c = new Canvas(36, 36);
            c.Body(9, 34, y => (7 - (y - 9) * 0.12f, 20 + (y - 9) * 0.25f), bayM, 0.05f);  // neck
            c.Ellipse(16, 11, 7.5f, 7, bayM, 0.12f);                                        // skull
            c.Columns(17, 31, x => (7 + (x - 17) * 0.45f, 16 + (x - 17) * 0.5f), bayM, 0.12f); // face
            c.Ellipse(29.5f, 19.5f, 3.6f, 4, new Mat(new Color(70, 48, 38)), 0.1f);          // muzzle
            c.Line(13, 6, 12, 1, bayM, 0.5f, 3); c.Line(18, 6, 20, 2, bayM, 0.3f, 2);        // ears
            c.Line(11, 6, 4, 33, maneM, 0.35f, 4); c.Line(15, 4, 20, 9, maneM, 0.45f, 2);    // mane and forelock
            c.Set(20, 11, inkM, 0.2f); c.Set(21, 11, inkM, 0.2f); c.Set(20, 10, linenM, 0.9f);
            c.Set(30, 19, inkM, 0.1f);
            c.Line(15, 7, 26, 20, leatherDk, 0.6f, 2); c.Line(24, 14, 20, 19, leatherDk, 0.6f, 2);
            c.Ellipse(26, 21, 2, 2, brassM, 0.8f); c.Line(25, 22, 14, 27, leatherDk, 0.4f, 1);
            Add("store.horse/n", c);
        }

        // store.wagon: a covered supply wagon on spoked wheels
        {
            var c = new Canvas(36, 36);
            c.Body(4, 21, y => (18 - 15 * MathF.Sqrt(MathF.Max(0, 1 - MathF.Pow((21 - y) / 17f, 2))), 18 + 15 * MathF.Sqrt(MathF.Max(0, 1 - MathF.Pow((21 - y) / 17f, 2)))), linenM, 0.1f);
            foreach (int x in new[] { 10, 18, 26 }) c.Line(x, 7, x, 20, grainM, 0.3f, 1);
            c.Rect(2, 21, 34, 26, oakM, 0.08f); c.Line(2, 23, 34, 23, inkM, 0.15f, 1);
            foreach (int x in new[] { 9, 27 })
            {
                c.Ellipse(x, 29, 6, 6, leatherDk, 0.2f); c.Ellipse(x, 29, 4.4f, 4.4f, woodM, -0.1f);
                for (int i = 0; i < 4; i++) c.Line(x - (int)MathF.Round(MathF.Cos(i * 0.785f) * 4), 29 - (int)MathF.Round(MathF.Sin(i * 0.785f) * 4), x + (int)MathF.Round(MathF.Cos(i * 0.785f) * 4), 29 + (int)MathF.Round(MathF.Sin(i * 0.785f) * 4), oakM, 0.55f, 1);
                c.Ellipse(x, 29, 1.6f, 1.6f, ironM, 0.6f);
            }
            Add("store.wagon/n", c);
        }

        // store.vault: iron-bound oak strongbox
        {
            var c = new Canvas(18, 18);
            c.Body(4, 8, y => (3, 15), oakM, 0.15f);     // arched lid
            c.Rect(3, 8, 15, 15, oakM, 0.02f);           // chest body
            c.Rect(5, 4, 6, 15, ironM, 0.15f);           // left iron band
            c.Rect(12, 4, 13, 15, ironM, 0.15f);         // right iron band
            c.Rect(3, 8, 15, 9, ironM, 0.1f);            // lid seam
            c.Rect(8, 8, 10, 11, brassM, 0.3f);          // lockplate
            c.Set(9, 9, inkM, 0.2f);                     // keyhole
            Add("store.vault/n", c);
        }
    }
}

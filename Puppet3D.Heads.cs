using Microsoft.Xna.Framework;

namespace Ironfield;

/// Puppet3D: people's heads, put together from the portrait's own features (jaw, eyes, nose, brows, hair, beard, scars, crown).
/// The parts are authored in tools/gltf/parts/people.mjs from the portrait's measures; `IRONFIELD_FACES=/dir` shows both.
sealed partial class Puppet3D
{
    static Vector3 Rgb(int r, int g, int b) => new(r / 255f, g / 255f, b / 255f);

    /// The fur anyone wears: brown, a ruler's ermine. Never the wearer's hair colour, or beard and pelt are one mass.
    static Vector3 FurOf(Look look) => look.Features >= 0 && Variety.UnpackFeatures(look.Features).Crown ? Rgb(236, 230, 214) : Rgb(132, 96, 62);

    void EmitHumanHead(Look look, MeshKit3D.LookMeshes lm, int seed, Vector3 pos, Vector3 rx, Vector3 uy, Vector3 fz, float hs = 1f, int lid = 0)
    {
        int style = look.Visage >= 0 ? Variety.Parts(look.Visage).Style : 0;
        var feat = look.Features >= 0 ? Variety.UnpackFeatures(look.Features) : Variety.DeriveFeatures(seed, style, way: look.Head == "war_mane" ? Variety.Hairway.Wild : look.Northern ? Variety.Hairway.North : Variety.Hairway.Common);
        var set = feat.Female ? kit.Women : kit.Men;

        // The mount's slots serve for the face meanwhile: 11 the iris, 12 the lips (then scars); hair greys with age, as painted.
        Vector3 saved10 = palCols[10], saved11 = palCols[11], saved12 = palCols[12], saved13 = palCols[13], tv = palCols[0], skin = palCols[9], white = palCols[0];
        if (!ShadowOnly)
        {
            var eye = PortraitPainter.EyeColours[Math.Clamp(feat.Eye, 0, PortraitPainter.EyeColours.Length - 1)].ToVector3();
            palCols[0] = Vector3.Lerp(Rgb(214, 204, 192) * tv, skin, 0.38f); // never whiter than the face can carry: bright whites stare
            palCols[11] = eye * 0.92f * tv;
            palCols[12] = feat.Female ? Vector3.Lerp(skin * 0.84f, Rgb(178, 78, 76) * tv, 0.40f) : Vector3.Lerp(skin * 0.80f, Rgb(158, 72, 66) * tv, 0.20f);
            palCols[13] = Vector3.Lerp(Vector3.Lerp(saved10, Rgb(58, 42, 40) * tv, 0.6f) * 1.1f, skin, 0.22f); // lid and pupil carry some skin, or small eyes are black holes
            float grey = look.Features >= 0 ? Math.Clamp((feat.Age - 40) / 25f, 0, 0.88f) : 0;
            palCols[10] = Vector3.Lerp(saved10, Rgb(204, 202, 198) * tv, grey);
            palDirty = true;
        }
        void Put(MeshKit3D.Vert[] part) { if (part.Length > 0) EmitLocal(part, pos, rx, uy, fz, hs, hs, hs); }

        Put(set.Head[Math.Clamp(feat.Jaw, 0, 2)]);
        if (Lod >= 0.75f)
        {
            Put(set.Nose[Math.Clamp(feat.Nose, 0, 2)]);
            if (lid > 0 && !ShadowOnly) Put(set.Lid[Math.Min(lid, 2) - 1]);
            Put(set.Brow[Math.Clamp(feat.Brow, 0, 2)]);
            if (feat.Scar > 0 && feat.Scar < kit.ScarStyle.Length)
            {
                if (!ShadowOnly) { palCols[12] = Vector3.Lerp(skin, Rgb(150, 66, 62) * tv, 0.45f); palDirty = true; }
                Put(kit.ScarStyle[feat.Scar]);
            }
        }
        if (!feat.Female && feat.Beard > 0 && feat.Beard < kit.BeardStyle.Length) Put(kit.BeardStyle[feat.Beard]);

        if (lm.Helm.Length == 0 || lm.BareHead)
        {
            int cut = Math.Clamp(feat.Cut, 0, Variety.Cuts - 1);
            // Young men with a shaved head show no fringe, as their portraits do.
            if (cut != Variety.CutBald || feat.Age >= 30 || Ease.Hash(seed * 31 + 42 * 977) >= 0.6f) Put(set.Hair[cut]);
            if (feat.Crown) Put(set.Crown);
        }
        else if (!lm.HoodOrCoif) Put(set.Under[Math.Clamp(feat.Cut, 0, Variety.Cuts - 1)]); // long hair runs out from under an open helm

        palCols[0] = white; palCols[10] = saved10; palCols[11] = saved11; palCols[12] = saved12; palCols[13] = saved13; palDirty = true;
    }
}

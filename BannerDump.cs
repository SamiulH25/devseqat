using Microsoft.Xna.Framework;

namespace Ironfield;

/// `--banners out.png`: every banner shape, then every cloth, hem and preset, on one PNG (docs/pre-demo/BANNERS.md).
public static class BannerDump
{
    public static void Run(string path)
    {
        const int Cols = 22, S = 48, G = 4;
        var shapes = BannerShapes.All;
        int rows = (shapes.Count + Cols - 1) / Cols, top = rows * (S + G) + 12;
        var flags = new List<Heraldry>();
        var side = Style.Sides[0];
        foreach (var c in BannerParts.ClothList) flags.Add(side with { Design = new BannerDesign { Cloth = c.Id, Layers = { new() { Shape = "lion", C1 = 4, C2 = 1 } } } });
        foreach (var h in BannerParts.Hems) flags.Add(side with { Design = new BannerDesign { Hem = h.Id, HemColor = 4, Layers = { new() { Shape = "eagle", C1 = 9, C2 = 4 } } } });
        for (int w = 1; w < 4; w++) flags.Add(side with { Design = new BannerDesign { Wear = w, Layers = { new() { Shape = "rays", C1 = 4, W = 1, H = 1 } } } });
        foreach (var p in BannerPresets.All) flags.Add(side with { Design = p.Design });
        flags.AddRange(Style.Sides);
        const int FW = 124;
        int fcols = Cols * (S + G) / FW;
        int W = Cols * (S + G) + G, H = top + (flags.Count + fcols - 1) / fcols * FW;
        var px = Enumerable.Repeat(new Color(60, 66, 62), W * H).ToArray();
        void Blit(Color[] src, int w, int h, int ox, int oy)
        {
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) if (src[y * w + x].A > 0 && ox + x < W && oy + y < H) px[(oy + y) * W + ox + x] = src[y * w + x];
        }
        for (int i = 0; i < shapes.Count; i++)
            Blit(BannerPainter.Cutout(shapes[i].Id, S, S, new Color(230, 214, 170), new Color(178, 52, 44)), S, S, G + i % Cols * (S + G), G + i / Cols * (S + G));
        for (int i = 0; i < flags.Count; i++)
            Blit(BannerPainter.Flag(flags[i], out int w, out int h), w, h, G + i % fcols * FW, top + i / fcols * FW);
        File.WriteAllBytes(path, Png.Encode(px, W, H));
        Console.WriteLine($"{shapes.Count} shapes, {flags.Count} flags -> {path}");
        for (int i = 0; i < shapes.Count; i += Cols) Console.WriteLine(string.Join(" ", shapes.Skip(i).Take(Cols).Select(s => s.Id)));
    }
}

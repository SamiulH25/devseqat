using System.Collections.Concurrent;
using Microsoft.Xna.Framework;

namespace Ironfield;

/// The colours a man's clothes take from the banner he serves under (drawing only, headless): the three that cover most of
/// its picture, kept apart enough to read as three. A one-colour banner is made up from its trim.
public readonly record struct Livery(Color Main, Color Second, Color Third)
{
    static readonly ConcurrentDictionary<(int, Color, Color, Color), Livery> all = new();
    static readonly Color Cream = new(234, 214, 170), Sable = new(34, 33, 40);

    public static Livery Of(Heraldry h) => all.GetOrAdd((BannerDesign.From(h).Number, h.Cloth, h.ClothDark, h.Trim), _ => Read(h));

    static Livery Read(Heraldry h)
    {
        var count = new Dictionary<Color, int>();
        int seen = 0;
        foreach (var c in BannerPainter.Flag(h, out _, out _, plain: true))
            if (c.A > 0) { count[c] = count.GetValueOrDefault(c) + 1; seen++; }
        var ranked = count.OrderByDescending(p => p.Value).ThenBy(p => p.Key.PackedValue).ToList();
        // The side's own cloth leads where the banner shows a fair amount of it, so friend and foe still tell apart.
        var main = count.GetValueOrDefault(h.Cloth) * 4 >= seen || ranked.Count == 0 ? h.Cloth : ranked[0].Key;

        // The next colour that covers enough of the cloth and stands apart from those already taken, else the first spare that does.
        Color Next(params Color[] taken)
        {
            bool Apart(Color c) => taken.All(t => Distance(c, t) > 70);
            foreach (var p in ranked)
                if (p.Value * 25 >= seen && Apart(p.Key)) return p.Key;
            foreach (var c in new[] { h.Trim, Cream, Sable, h.Cloth })
                if (Apart(c)) return c;
            return Cream;
        }

        var second = Next(main);
        return new(main, second, Next(main, second));
    }

    static float Distance(Color a, Color b) => new Vector3(a.R - b.R, a.G - b.G, a.B - b.B).Length();
}

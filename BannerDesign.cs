using System.IO.Compression;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Xna.Framework;

namespace Ironfield;

/// How a layer is repeated over the cloth.
public enum BannerRepeat { None, Row, Column, Grid, Scatter, Ring }

/// One layer of a banner: a shape (BannerShapes), where it lies and how it is turned and coloured. X, Y are its middle as
/// fractions of the cloth; a `field` shape's W, H are fractions of the whole cloth, any other's of its shorter side.
public sealed class BannerLayer
{
    public string Shape = "lion";
    public float X = 0.5f, Y = 0.5f, W = 0.7f, H = 0.7f, Turn;
    public bool FlipX, FlipY, Clip, Hidden, Locked;
    /// Colours: an index into `BannerDesign.Tinctures`, or a realm colour (below 0).
    public int C1 = BannerDesign.RealmTrim, C2 = BannerDesign.RealmDark;
    /// 4 whole, 3, 2, 1 thinner and thinner (dithered).
    public int Solid = 4;
    public BannerRepeat Repeat;
    public int Count = 3;

    public BannerLayer Copy() => (BannerLayer)MemberwiseClone();
}

/// A banner as its owner designed it (docs/pre-demo/BANNERS.md): the cloth and its layers, pixels painted by hand, and the
/// standard it hangs from. Treat one in use as fixed: the editor changes a `Copy` and hands that over (its picture is
/// found by `Key`, kept after the first time).
public sealed class BannerDesign
{
    public const int MaxLayers = 16, PaintW = 64, PaintH = 64;
    public const int RealmCloth = -1, RealmDark = -2, RealmTrim = -3;

    public int Base = RealmCloth;
    public string Cloth = "square";
    public List<BannerLayer> Layers = new();
    /// The painted pixels, PaintW x PaintH of them, as runs "colour+1 in hex : count" ("" = none painted); 0 is see-through.
    public string Paint = "";
    public string Hem = "none";
    public int HemColor = RealmTrim;
    // The standard.
    public string Pole = "ash", Finial = "spear", Cords = "none", Tails = "none", Bells = "none";
    public int Metal = 4, CordColor = RealmTrim, TailColor = 26;
    /// 0 new, 1 worn, 2 torn, 3 battle-ruined; and how large it is flown (0.8 to 1.25).
    public int Wear;
    public float Size = 1;
    /// Trophies sewn on or hung (ids of `BannerParts.Trophies`, at most three).
    public List<string> Hung = new();

    public static readonly (string Name, Color C)[] Tinctures =
    {
        ("AZURE", new(54, 94, 176)), ("CRIMSON", new(172, 48, 42)), ("SABLE", new(34, 33, 40)), ("FOREST", new(46, 108, 72)),
        ("GOLD", new(226, 178, 60)), ("ROYAL", new(112, 60, 152)), ("IRON", new(96, 102, 114)), ("TEAL", new(38, 128, 138)),
        ("OCHRE", new(196, 114, 38)), ("ARGENT", new(232, 228, 216)), ("BURGUNDY", new(112, 28, 46)), ("SLATE", new(64, 86, 112)),
        ("CREAM", new(234, 214, 170)), ("SCARLET", new(214, 62, 48)), ("ROSE", new(206, 112, 130)), ("PLUM", new(84, 40, 92)),
        ("LILAC", new(162, 134, 200)), ("NAVY", new(28, 42, 84)), ("SKY", new(112, 172, 224)), ("ICE", new(192, 222, 232)),
        ("SEA", new(30, 84, 92)), ("JADE", new(86, 170, 130)), ("MOSS", new(104, 122, 56)), ("LIME", new(168, 190, 78)),
        ("PINE", new(26, 58, 46)), ("STRAW", new(226, 204, 122)), ("UMBER", new(78, 52, 36)), ("RUST", new(140, 66, 34)),
        ("TAN", new(172, 136, 94)), ("COPPER", new(206, 124, 70)), ("SILVER", new(170, 178, 190)), ("BLOOD", new(88, 14, 18)),
    };

    public BannerDesign Copy()
    {
        var d = (BannerDesign)MemberwiseClone();
        d.Layers = Layers.Select(l => l.Copy()).ToList();
        d.Hung = new List<string>(Hung);
        d.key = null;
        d.pixels = null;
        return d;
    }

    string? key;
    /// What tells this design from any other: all of it, as text. Asked for once, then kept.
    [JsonIgnore] public string Key => key ??= JsonSerializer.Serialize(this, Opt);

    static readonly Dictionary<string, int> numbers = new();
    int number;
    /// A small number that stands for `Key` while the game runs (never saved): the same design, the same number.
    [JsonIgnore] public int Number
    {
        get
        {
            if (number != 0 && key != null) return number;
            lock (numbers) return number = numbers.TryGetValue(Key, out int n) ? n : numbers[Key] = numbers.Count + 1;
        }
    }

    static readonly JsonSerializerOptions Opt = new() { IncludeFields = true, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingDefault };
    static readonly JsonSerializerOptions Full = new() { IncludeFields = true };

    static Color Shade(int i, Heraldry h) => i switch
    {
        RealmCloth => h.Cloth, RealmDark => h.ClothDark, RealmTrim => h.Trim,
        >= 0 when i < Tinctures.Length => Tinctures[i].C,
        _ => h.Cloth,
    };
    public static Color ColorOf(int i, Heraldry h) => Shade(i, h);
    public static string ColorName(int i) => i switch
    {
        RealmCloth => "REALM CLOTH", RealmDark => "REALM DARK", RealmTrim => "REALM TRIM",
        >= 0 when i < Tinctures.Length => Tinctures[i].Name, _ => "?",
    };

    // ---------- painted pixels ----------

    byte[]? pixels;
    /// The painted pixels (0 = see-through, else a tincture + 1). Not to be written to: see `SetPixels`.
    public byte[]? Pixels()
    {
        if (Paint == "") return null;
        if (pixels != null) return pixels;
        var px = new byte[PaintW * PaintH];
        int at = 0;
        foreach (var run in Paint.Split(','))
        {
            int c = run.IndexOf(':');
            if (c < 1 || !int.TryParse(run.AsSpan(0, c), System.Globalization.NumberStyles.HexNumber, null, out int v) || !int.TryParse(run.AsSpan(c + 1), out int n)) continue;
            if (v < 0 || v > Tinctures.Length) v = 0;
            for (int i = 0; i < n && at < px.Length; i++) px[at++] = (byte)v;
        }
        return pixels = px;
    }

    public void SetPixels(byte[] px)
    {
        var sb = new StringBuilder();
        for (int i = 0; i < px.Length;)
        {
            int j = i;
            while (j < px.Length && px[j] == px[i]) j++;
            if (j == px.Length && px[i] == 0) break; // what is left is see-through
            if (sb.Length > 0) sb.Append(',');
            sb.Append(px[i].ToString("x")).Append(':').Append(j - i);
            i = j;
        }
        Paint = sb.ToString();
        pixels = null;
        key = null;
    }

    // ---------- checking, sharing ----------

    /// Make a design from anywhere (a save, a pasted code) safe to draw: unknown shapes and parts dropped, numbers in range.
    public BannerDesign Clamped()
    {
        static float F(float v, float lo, float hi) => float.IsFinite(v) ? Math.Clamp(v, lo, hi) : lo;
        static int Col(int c) => c >= RealmTrim && c < Tinctures.Length ? c : RealmTrim;
        var d = Copy();
        d.Base = Col(Base); d.HemColor = Col(HemColor); d.CordColor = Col(CordColor); d.TailColor = Col(TailColor); d.Metal = Col(Metal);
        d.Layers = d.Layers.Where(l => l != null && BannerShapes.Has(l.Shape)).Take(MaxLayers).ToList();
        foreach (var l in d.Layers)
        {
            l.X = F(l.X, -0.5f, 1.5f); l.Y = F(l.Y, -0.5f, 1.5f); l.W = F(l.W, 0.04f, 3); l.H = F(l.H, 0.04f, 3);
            l.Turn = F(l.Turn, -720, 720) % 360; l.C1 = Col(l.C1); l.C2 = Col(l.C2);
            l.Solid = Math.Clamp(l.Solid, 1, 4); l.Count = Math.Clamp(l.Count, 2, 12);
            if (!Enum.IsDefined(l.Repeat)) l.Repeat = BannerRepeat.None;
        }
        if (d.Paint == null || d.Paint.Length > 60000) d.Paint = "";
        d.Cloth = BannerParts.Id(BannerParts.Cloths, Cloth, "square");
        d.Hem = BannerParts.Id(BannerParts.Hems, Hem, "none");
        d.Pole = BannerParts.Id(BannerParts.Poles, Pole, "ash");
        d.Finial = BannerParts.Id(BannerParts.Finials, Finial, "spear");
        d.Cords = BannerParts.Id(BannerParts.CordKinds, Cords, "none");
        d.Tails = BannerParts.Id(BannerParts.TailKinds, Tails, "none");
        d.Bells = BannerParts.Id(BannerParts.BellKinds, Bells, "none");
        d.Wear = Math.Clamp(Wear, 0, 3); d.Size = F(Size, 0.8f, 1.25f);
        d.Hung = d.Hung.Where(h => BannerParts.Trophies.Any(t => t.Id == h)).Distinct().Take(3).ToList();
        return d;
    }

    const string CodeMark = "IFB1.";
    /// The design as a line of text to share.
    public string Code()
    {
        var ms = new MemoryStream();
        using (var z = new DeflateStream(ms, CompressionLevel.SmallestSize, true)) z.Write(JsonSerializer.SerializeToUtf8Bytes(this, Full));
        return CodeMark + Convert.ToBase64String(ms.ToArray());
    }

    /// A design from a shared line, or null if it is not one. Never more than 256 KB is unpacked. Earned parts do not travel
    /// with the line: `Campaign` takes off what its owner has not earned.
    public static BannerDesign? FromCode(string code)
    {
        code = new string(code.Where(c => !char.IsWhiteSpace(c)).ToArray());
        if (!code.StartsWith(CodeMark) || code.Length > 100000) return null;
        try
        {
            using var z = new DeflateStream(new MemoryStream(Convert.FromBase64String(code[CodeMark.Length..])), CompressionMode.Decompress);
            var buf = new byte[256 * 1024];
            int n = 0, got;
            while (n < buf.Length && (got = z.Read(buf, n, buf.Length - n)) > 0) n += got;
            return n == buf.Length ? null : JsonSerializer.Deserialize<BannerDesign>(buf.AsSpan(0, n), Full)?.Clamped();
        }
        catch (Exception e) when (e is FormatException or InvalidDataException or JsonException or NullReferenceException) { return null; }
    }

    // ---------- old banners ----------

    static readonly Dictionary<(Emblem, BannerDivision, Color?, BannerBorder, BannerCut), BannerDesign> old = new();
    /// The design a plain heraldry (a save from before designs, a side) is drawn with: what it always looked like.
    public static BannerDesign From(Heraldry h)
    {
        if (h.Design != null) return h.Design;
        var k = (h.Charge, h.Division, h.Field2, h.Border, h.Cut);
        lock (old)
        {
            if (old.TryGetValue(k, out var d)) return d;
            d = new BannerDesign
            {
                Cloth = h.Cut switch { BannerCut.Pennant => "pennon", BannerCut.Square => "square", BannerCut.Forked => "fork", _ => "swallowtail" },
                Hem = h.Border switch { BannerBorder.Bordure => "plain", BannerBorder.Checkered => "checked", BannerBorder.Double => "double", _ => "none" },
            };
            int f2 = RealmDark;
            if (h.Field2 is Color c2)
            {
                float best = float.MaxValue;
                for (int i = 0; i < Tinctures.Length; i++)
                {
                    float m = Vector3.DistanceSquared(Tinctures[i].C.ToVector3(), c2.ToVector3());
                    if (m < best) { best = m; f2 = i; }
                }
            }
            if (h.Division != BannerDivision.Plain) d.Layers.Add(new BannerLayer { Shape = "div." + h.Division, W = 1, H = 1, C1 = f2 });
            if (h.Charge != Emblem.None) d.Layers.Add(new BannerLayer { Shape = BannerPresets.ShapeOf(h.Charge) ?? "em." + h.Charge, W = 0.86f, H = 0.86f });
            return old[k] = d;
        }
    }
}

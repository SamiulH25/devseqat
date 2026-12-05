using Microsoft.Xna.Framework;

namespace Ironfield;

/// The rig (docs/post-demo/NAVAL.md): yards braced to the wind, sails that fill, belly and shake with it, and a pennant
/// that streams down it. The masts are part of the hull models. Drawing only.
sealed partial class BattleScreen
{
    // The ships' canvas tile (cell 108 of the painted atlas) and plain grain for the spars (cell 107).
    const float CanvasU = 109 * MeshKit3D.PaintedFrom, SparU = 108 * MeshKit3D.PaintedFrom;
    static readonly Color SparCol = new(88, 56, 32, 0), SheetCol = new(185, 164, 119, 0), SailCream = new(232, 220, 190, 0);
    const int SailCols = 12, SailRows = 9;

    /// How each ship's canvas stands now: it comes round and fills over a moment, never at once.
    struct Rigging { public float Trim, Fill, Draw; }
    readonly Dictionary<Vessel, Rigging> rigs = new();
    readonly Vector3[] sailAt = new Vector3[(SailCols + 1) * (SailRows + 1)];
    float rigAt = -1, rigStep;
    object? riggedFor;

    void Rig3D(Vessel v)
    {
        if (riggedFor != battle) { riggedFor = battle; rigs.Clear(); rigAt = battle.Time; }
        float now = battle.Time;
        if (now != rigAt) (rigStep, rigAt) = (MathHelper.Clamp(now - rigAt, 0, 0.1f), now);
        var mast = v.World(new(-v.HalfLength * 0.35f, 0));
        float deck = v.DeckHeight(mast), top = deck + 7 + v.Def.Length * 0.12f;
        var wind = battle.Wind;
        float blow = MathHelper.Clamp(wind.Length(), 0, 1), draws = battle.SailShare(v.Forward);
        // the angle the wind blows to, from her bow: nought is dead astern of her, pi in her teeth
        float off = blow > 0 ? MathHelper.WrapAngle(MathF.Atan2(wind.Y, wind.X) - v.Yaw) : 0;
        var want = new Rigging { Trim = MathHelper.Clamp(off * 0.5f, -0.75f, 0.75f), Fill = blow * draws, Draw = draws };
        if (!rigs.TryGetValue(v, out var r)) r = want;
        else
        {
            float k = 1 - MathF.Exp(-1.4f * rigStep);
            r.Trim += (want.Trim - r.Trim) * k;
            r.Fill += (want.Fill - r.Fill) * k;
            r.Draw += (want.Draw - r.Draw) * k;
        }
        rigs[v] = r;
        var side = Style.Sides[battle.Options.Palette[v.Team]].Ui;
        side.A = 0;
        Vector3 Up(Vector2 p, float y) => new(p.X, y, p.Y);
        // the canvas comes down where it would hide your own deck from above or from the helm
        bool reefed = command || Sailing && battle.Player.Vessel == v;
        float phase = v.Id * 1.7f;
        if (v.Def.People == "Qadir") Lateen(v, r, mast, deck, top, side, reefed, phase, now);
        else Square(v, r, mast, deck, top, side, reefed, phase, now);

        // the pennant, always down the wind
        var down = blow > 0.01f ? Vector2.Normalize(wind) : -v.Forward;
        var across = new Vector2(-down.Y, down.X);
        float length = 2.5f + v.Def.Length * 0.07f, lift = 0.35f + 0.65f * blow;
        Vector3 Tail(float s, float edge)
        {
            float wave = MathF.Sin(now * (5 + 6 * blow) - s * 7 + phase) * 0.45f * s;
            var p = mast + down * (s * length * lift) + across * wave;
            return Up(p, top + 0.45f - s * s * (1 - blow) * 2.6f + edge * 0.32f * (1 - s * 0.9f));
        }
        for (int i = 0; i < 10; i++)
        {
            float a = i / 10f, b = (i + 1) / 10f;
            Cloth3D(Tail(a, -1), Tail(b, -1), Tail(b, 1), Tail(a, 1), side, new(a, 0), new(b, 0), new(b, 0.3f), new(a, 0.3f));
        }
    }

    /// A square sail on a yard across her, braced half way to the wind, bellied down it, shaking when it does not draw.
    void Square(Vessel v, Rigging r, Vector2 mast, float deck, float top, Color side, bool reefed, float phase, float now)
    {
        var ahead = Vessel.Rotate(v.Forward, r.Trim);
        var along = new Vector2(-ahead.Y, ahead.X);
        float half = v.HalfBeam * 0.92f, head = top - 0.7f;
        float drop = (head - (deck + 4.2f)) * (reefed ? 0.5f : 1);
        Vector3 Yard(float u, float y) => new(mast.X + ahead.X * 0.35f + along.X * u * half, y, mast.Y + ahead.Y * 0.35f + along.Y * u * half);
        Spar(Yard(-1.1f, head), Yard(0, head + 0.12f), 0.09f, 0.17f);
        Spar(Yard(0, head + 0.12f), Yard(1.1f, head), 0.17f, 0.09f);
        if (v.Struck || v.Sinking > 0)
        {
            Spar(Yard(-1, head - 0.25f), Yard(1, head - 0.25f), 0.28f, 0.28f, CanvasU, SailCream); // furled
            return;
        }
        float belly = v.HalfBeam * (0.1f + 0.62f * r.Fill), shake = (1 - r.Draw) * 0.55f + 0.05f + 0.05f * r.Fill;
        for (int j = 0; j <= SailRows; j++)
        {
            float w = j / (float)SailRows;
            for (int i = 0; i <= SailCols; i++)
            {
                float u = i * 2f / SailCols - 1;
                float swell = (1 - u * u * 0.8f) * MathF.Sin(w * 2.5f);
                float ripple = MathF.Sin(now * (4 + 5 * r.Draw) + u * 4.5f - w * 5 + phase) * shake * w;
                float forward = swell * belly + ripple;
                var p = Yard(u * (1 - 0.07f * MathF.Sin(w * MathF.PI)), head - w * drop + w * w * (1 - u * u) * drop * 0.14f * r.Fill);
                sailAt[j * (SailCols + 1) + i] = p + new Vector3(ahead.X * forward, 0, ahead.Y * forward);
            }
        }
        SailFaces(side, half * 2, drop);
        // sheets from the lower corners to the rails
        foreach (int i in new[] { 0, SailCols })
        {
            var corner = sailAt[SailRows * (SailCols + 1) + i];
            var rail = v.World(new(-v.HalfLength * 0.5f, MathF.Sign(v.Local(new(corner.X, corner.Z)).Y) * v.HalfBeam));
            Beam3D(corner, new(rail.X, v.DeckHeight(rail) + 0.85f, rail.Y), 0.035f, SheetCol);
        }
    }

    /// The Qadir lateen: a long slanting yard fore and aft and a three-cornered sail let out to leeward.
    void Lateen(Vessel v, Rigging r, Vector2 mast, float deck, float top, Color side, bool reefed, float phase, float now)
    {
        var line = Vessel.Rotate(v.Forward, r.Trim * 0.6f);
        var lee = new Vector2(-line.Y, line.X) * (r.Trim >= 0 ? 1 : -1);
        float reach = v.HalfLength * 0.62f;
        Vector3 At(float along, float y, float out2 = 0) => new(mast.X + line.X * along + lee.X * out2, y, mast.Y + line.Y * along + lee.Y * out2);
        Vector3 fore = At(reach, deck + 4.4f, 0.4f), aft = At(-reach * 0.75f, top + 1.4f, 0.4f), clew = At(-reach * 0.7f, deck + 4.2f, 0.4f + v.HalfBeam * 0.55f * r.Fill);
        if (reefed) clew = Vector3.Lerp((fore + aft) / 2, clew, 0.4f);
        Spar(fore, aft, 0.15f, 0.08f);
        if (v.Struck || v.Sinking > 0) { Spar(fore, aft, 0.26f, 0.18f, CanvasU, SailCream); return; }
        float belly = v.HalfBeam * (0.12f + 0.55f * r.Fill), shake = (1 - r.Draw) * 0.5f + 0.04f + 0.05f * r.Fill;
        for (int j = 0; j <= SailRows; j++)
        {
            float w = j / (float)SailRows;
            for (int i = 0; i <= SailCols; i++)
            {
                float u = i / (float)SailCols;
                float swell = MathF.Sin(u * MathF.PI) * MathF.Sin(w * 2.6f);
                float push = swell * belly + MathF.Sin(now * (4 + 5 * r.Draw) + u * 6 + w * 4 + phase) * shake * w * (1 - w * 0.5f);
                var p = Vector3.Lerp(Vector3.Lerp(fore, aft, u), clew, w);
                sailAt[j * (SailCols + 1) + i] = p + new Vector3(lee.X * push, 0, lee.Y * push);
            }
        }
        SailFaces(side, reach * 1.75f, top - deck - 4);
        var rail = v.World(new(-v.HalfLength * 0.8f, 0));
        Beam3D(clew, new(rail.X, v.DeckHeight(rail) + 0.9f, rail.Y), 0.035f, SheetCol);
    }

    /// The cloth in sailAt: broad stripes of the side's colour and bare canvas, sewn from the painted tile.
    void SailFaces(Color side, float wide, float tall)
    {
        for (int j = 0; j < SailRows; j++)
            for (int i = 0; i < SailCols; i++)
            {
                int a = j * (SailCols + 1) + i, b = a + 1, c = b + SailCols + 1, d = c - 1;
                var col = i / 2 % 2 == 0 ? side : SailCream;
                if (j == 0 || j == SailRows - 1) col = Color.Lerp(col, new Color(60, 40, 24, 0), 0.25f); // the bolt rope's hem
                col.A = 0;
                float u0 = i * wide / SailCols / 2, u1 = (i + 1) * wide / SailCols / 2, w0 = j * tall / SailRows / 2, w1 = (j + 1) * tall / SailRows / 2;
                Cloth3D(sailAt[a], sailAt[b], sailAt[c], sailAt[d], col, new(u0, w0), new(u1, w0), new(u1, w1), new(u0, w1));
            }
    }

    /// A patch of canvas, lit on whichever face you see.
    void Cloth3D(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color col, Vector2 ta, Vector2 tb, Vector2 tc, Vector2 td)
    {
        var n = Vector3.Cross(c - a, d - b);
        if (n.LengthSquared() < 1e-8f) return;
        n.Normalize();
        if (Vector3.Dot(n, eye - a) < 0) n = -n;
        var o = new Vector2(CanvasU, 0);
        VertexPNCT At(Vector3 p, Vector2 t) => new(p, n, col, o + t);
        units3D.Add(At(a, ta)); units3D.Add(At(b, tb)); units3D.Add(At(c, tc));
        units3D.Add(At(a, ta)); units3D.Add(At(c, tc)); units3D.Add(At(d, td));
    }

    /// A round spar, tapering, in the ships' grain (or furled canvas).
    void Spar(Vector3 a, Vector3 b, float ra, float rb, float tile = SparU, Color? col = null)
    {
        var d = b - a;
        float len = d.Length();
        if (len < 1e-3f) return;
        d /= len;
        var s = Vector3.Normalize(Vector3.Cross(d, MathF.Abs(d.Y) < 0.9f ? Vector3.UnitY : Vector3.UnitX));
        var t = Vector3.Cross(d, s);
        var c = col ?? SparCol;
        const int sides = 8;
        for (int i = 0; i < sides; i++)
        {
            float x = i * MathHelper.TwoPi / sides, y = (i + 1) * MathHelper.TwoPi / sides;
            Vector3 n0 = s * MathF.Cos(x) + t * MathF.Sin(x), n1 = s * MathF.Cos(y) + t * MathF.Sin(y);
            VertexPNCT At(Vector3 p, Vector3 n, float u, float w) => new(p, n, c, new Vector2(tile + u, w));
            float u0 = i / (float)sides, u1 = (i + 1f) / sides, run = len / 2;
            units3D.Add(At(a + n0 * ra, n0, u0, 0)); units3D.Add(At(a + n1 * ra, n1, u1, 0)); units3D.Add(At(b + n1 * rb, n1, u1, run));
            units3D.Add(At(a + n0 * ra, n0, u0, 0)); units3D.Add(At(b + n1 * rb, n1, u1, run)); units3D.Add(At(b + n0 * rb, n0, u0, run));
        }
    }
}

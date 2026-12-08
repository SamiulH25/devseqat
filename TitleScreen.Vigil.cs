using Microsoft.Xna.Framework;

namespace Ironfield;

/// The captain's vigil: leave the title alone and the menu draws off, the camera comes down to the captain's fire, and the names
/// of the last save's company are written on the dusk one by one. The living walk into the firelight; a candle is lit for each of
/// the fallen. Then the camera draws back, waits, and keeps the vigil again until something is touched. Drawing only.
sealed partial class TitleScreen
{
    // Seconds: left alone before it starts; the glide each way; each name; the wide view between two rounds.
    const float VigilAfter = 20, Glide = 4, NameFor = 5, Rest = 8;
    /// How long nothing has been touched, and how far into the vigil's round (negative: not keeping it).
    float idle, vigilT = -1;
    /// How far the menu is drawn off, and how near the camera has come.
    float veil, nearFire;
    List<VigilName> names = new();
    Unit? visitor;
    int visiting = -1;

    float RoundFor => Glide * 2 + names.Count * NameFor + Rest;
    /// The name being written now (-1: none), and for how long.
    (int At, float For) Naming
    {
        get
        {
            float t = vigilT - Glide;
            return vigilT < 0 || t < 0 || t >= names.Count * NameFor ? (-1, 0) : ((int)(t / NameFor), t % NameFor);
        }
    }
    int VigilAway => (int)(Ease.InOut(veil) * ui.W * 0.7f);

    /// True on the touch that ends the vigil, which does nothing else.
    bool VigilStep(float dt)
    {
        bool quiet = ms == pms && !click && kb.GetPressedKeyCount() == 0 && !creator.Open && !quickBattle.Open && !saves.Open && !legends.Open;
        idle = quiet ? idle + dt : 0;
        bool woke = !quiet && veil > 0.3f && vigilT >= 0;
        if (!quiet) vigilT = -1;
        else if (vigilT >= 0) vigilT = (vigilT + dt) % RoundFor;
        else if (idle >= VigilAfter && ShotsDir == null && VistaOn) { names = VigilNames(); vigilT = 0; }
        veil = Math.Clamp(veil + (vigilT >= 0 ? dt / 1.2f : -dt / 0.35f), 0, 1);
        float end = RoundFor - Rest;
        float want = vigilT < 0 ? 0 : Math.Clamp(Math.Min(vigilT, end - vigilT) / Glide, 0, 1);
        nearFire = vigilT >= 0 ? want : Math.Max(0, nearFire - dt * 2);
        return woke;
    }

    void EndVigil()
    {
        idle = veil = nearFire = 0;
        vigilT = -1;
        Dismiss();
        vistaWorld.Candles.Clear();
    }

    void Dismiss()
    {
        if (visitor != null) vistaMen.Remove(visitor);
        visitor = null;
        visiting = -1;
    }

    /// The captain first, then the card's names; a card from before the vigil is read from its save.
    List<VigilName> VigilNames()
    {
        var latest = Saves.Latest();
        if (latest?.Meta is not { } meta) return new() { new() { Name = "No company yet", Line = "someone has to raise one" } };
        var list = meta.Vigil ?? (Saves.Load(latest.Path) is { } state ? SaveMeta.Of(state).Vigil : null) ?? new();
        return list.Prepend(new() { Name = meta.Captain, Line = meta.Company != "" && meta.Company != meta.Captain ? meta.Company : $"day {meta.Day}" }).ToList();
    }

    /// The camera, the man at the fire and the candles, before the picture is rendered.
    void VigilScene(float dt)
    {
        float k = Ease.InOut(nearFire);
        vista!.Aim(Vector3.Lerp(new(0, 5.2f, 22), new(-3.3f, 2.3f, 14.5f), k), Vector3.Lerp(new(0, 4.1f, -10), new(-3.1f, 1.65f, -10), k), MathHelper.Lerp(0.64f, 0.5f, k));
        var w = vistaWorld;
        var (at, t) = Naming;
        int lit = vigilT < 0 ? 0 : names.Take(at >= 0 ? at + 1 : vigilT >= Glide ? names.Count : 0).Count(n => n.Fell);
        if (lit == 0) w.Candles.Clear();
        while (w.Candles.Count < lit)
        {
            int i = w.Candles.Count;
            float x = -4.9f + i * 0.45f, z = 5.4f + i % 2 * 0.3f;
            w.Candles.Add(new Vector3(x, CampStage.Height(x, z, w) + 0.08f, z));
        }
        if (at < 0 || names[at].Fell || !Troops.Has(names[at].Troop)) { Dismiss(); return; }
        if (visiting != at)
        {
            Dismiss();
            var type = Troops.Get(names[at].Troop).Clone();
            type.Mount = null;
            visitor = new Unit { Index = vistaMen.Count, Type = type, Palette = vistaMen.FirstOrDefault()?.Palette ?? 0, Hp = type.MaxHp, EnemyDist = float.MaxValue, SoldierId = names[at].Id };
            vistaMen.Add(visitor);
            visiting = at;
        }
        // He walks in from beyond the fire and turns to face you.
        Vector2 from = new(-8.5f, 4.2f), to = new(-3.9f, 5.8f);
        float walk = Math.Clamp(t / 2.2f, 0, 1), pace = walk < 1 ? Vector2.Distance(from, to) / 2.2f : 0;
        var u = visitor!;
        u.Pos = Vector2.Lerp(from, to, walk);
        u.Speed = pace;
        u.Vel = Vector2.Normalize(to - from) * pace;
        u.Facing = u.ViewFacing = u.Heading = u.ViewHeading = walk < 1 ? MathF.Atan2(to.Y - from.Y, to.X - from.X) : 1.4f;
        u.Anim += dt * Battle.StrideRate(pace, false);
        u.Altitude = CampStage.Height(u.Pos.X, u.Pos.Y, w);
    }

    /// The name and its few words, written by hand on the sky.
    void DrawVigil()
    {
        var (at, t) = Naming;
        if (at < 0) return;
        float fade = Math.Clamp((NameFor - t) / 0.6f, 0, 1);
        string name = names[at].Name.ToUpperInvariant(), line = names[at].Line.ToUpperInvariant();
        float big = MathF.Min(U(5), ui.W * 0.5f / HandScript.HandWidth(name, 1)), small = MathF.Min(U(5) * 0.52f, ui.W * 0.5f / HandScript.HandWidth(line, 1));
        float x = U(54), y = ui.H * 0.17f;
        var ink = names[at].Fell ? new Color(255, 214, 140) : new Color(242, 232, 208);
        int boil = (int)(t * 5) % 3;
        int a = HandScript.Write(ui, name, default, big, 0, 0, ink, 0), b = HandScript.Write(ui, line, default, small, 0, 0, ink, 0);
        foreach (var (off, c) in new[] { (U(1), Color.Black * (0.7f * fade)), (0, ink * fade) })
        {
            var o = new Vector2(off, off);
            HandScript.Write(ui, name, new Vector2(x, y) + o, big, (t - 0.4f) / 1.1f * a, U(4), c, boil);
            HandScript.Write(ui, line, new Vector2(x + small * 2, y + big * 10) + o, small, (t - 1.6f) / 1.1f * b, U(2), c, boil);
        }
    }

    /// Moments of the vigil as PNGs (title shots): the captain named, a living man at the fire, the last of the fallen.
    static readonly float[] VigilShots = { 0, 1, 2 };

    void StageVigil(float which)
    {
        if (vigilT < 0) names = VigilNames();
        int living = names.FindIndex(1, names.Count - 1, n => !n.Fell), fallen = names.FindLastIndex(n => n.Fell);
        int at = which == 0 ? 0 : which == 1 ? Math.Max(0, living) : fallen >= 0 ? fallen : names.Count - 1;
        vigilT = Glide + at * NameFor + 3.4f;
        veil = nearFire = 1;
    }
}

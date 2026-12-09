using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Ironfield;

/// MapScreen: where an audience is held (docs/pre-demo/AUDIENCE.md). In a lord's hall the room is `HallPainter`'s picture, its
/// people the battle's own puppets on the same camera; fires, light and dust move over it. On the road it is the field between
/// (MapScreen.Encounter.Field.cs), he standing out before his men, or your prisoner between two of yours.
partial class MapScreen
{
    CampStage? hallNear, hallWide;
    Texture2D? hallBack;
    HallPainter? hallPaint;
    string hallKey = "";
    readonly List<Unit> hallMen = new();
    readonly List<(Unit U, Character Ch)> hallWho = new();
    long hallTick;
    /// The hall you stand in (null: the talk is in the field) and whether you are only looking round it.
    Settlement? hallAt;
    bool HallOpen => panel == PanelKind.Talk && hallAt != null;
    CampStage HallStage => talkWith == null ? hallWide! : hallNear!;
    const float LordX = 0f, LordZ = 1.6f;

    /// A person as the battle would draw them, dressed for a hall as their portrait is: the same face, hair and dress, the head
    /// bare and the hands empty. Women wear long gowns; a lord armed for the field keeps the sword (`bare` false).
    Unit Courtier(Character ch, Vector2 pos, float face, int index, bool bare = true)
    {
        var t = Troops.Get(Factions.NobleFoot(ch.Culture)).Clone();
        t.Mount = null;
        var painted = PortraitPainter.Of(C, ch);
        t.Look = HallLook(painted, Factions.PeopleOf(ch.Culture), ch.Kind == "kin") with { Build = Physique.Born(ch.Culture, ch.Id * 7919 + 29, painted.Female).Pack() };
        var u = Standing(t, Style.PaletteOf(ch.Faction), pos, face, index, ch.Id);
        u.Hero = true; u.BareHanded = bare;
        u.RenderLook = t.Look; u.RenderLookFor = t; // exactly so: no man-to-man variety
        return u;
    }

    /// What a person wears in a hall, as their portrait is painted: the same face, hair and dress (a woman's is a gown).
    internal static Look HallLook(Face f, string people, bool kin)
    {
        string cloth = people switch { "southern" => f.Female ? "jubbah" : "kaftan", "steppe" => f.Dress == 1 && !f.Female ? "deel_fur" : "deel", "league" => "slashed_doublet", "northern" => f.Dress == 1 ? "gambeson_fur" : "tunic", _ => f.Dress == 1 ? "gambeson_fur" : "linen_doublet" };
        string body = f.Female ? people is "southern" or "steppe" ? cloth : f.Dress == 1 ? "gambeson_fur" : "tunic" : f.Dress switch
        {
            3 => "plate_surcoat", 2 => people is "southern" ? "mirror" : people is "steppe" ? "lamellar" : "mail_hauberk", 4 => "gambeson", _ => cloth,
        };
        bool armour = !f.Female && f.Dress is 2 or 3;
        return new Look("none", body, armour ? f.Dress == 3 ? "plate" : "mail" : "cloth", armour && f.Dress == 3 ? "sabatons" : people == "northern" ? "furboots" : "ridingboots", armour ? "gauntlets" : "skin", "none", "sword",
            f.Dress == 3, false, (!kin || f.Dress == 2) && !f.Female, Visage: f.Skin + Variety.Skins.Length * f.Hair, Features: Variety.PackFeatures(f), Gown: f.Female);
    }

    static Unit Standing(UnitType t, int palette, Vector2 pos, float face, int index, int seed) => new()
    {
        Index = index, Type = t, Palette = palette, Hp = t.MaxHp, Anim = Ease.Hash(seed) * 2, Pos = pos, Facing = face, ViewFacing = face, Heading = face, ViewHeading = face, EnemyDist = float.MaxValue,
    };

    /// Draw the hall's people into their texture before the frame's sprites (from `Draw`).
    void PrepareAudience()
    {
        if (!HallOpen || bare) return;
        var s = hallAt!;
        hallNear ??= new CampStage(gd, art, shading, campKit, () => lifeQuality, new Vector3(0f, 1.9f, 9.2f), new Vector3(0f, 1.05f, 0), 0.5f);
        hallWide ??= new CampStage(gd, art, shading, campKit, () => lifeQuality, new Vector3(0, 2.5f, 11.2f), new Vector3(0, 1.75f, 0), 0.5f);
        long now = Environment.TickCount64; float dt = hallTick == 0 ? 0 : Math.Min(0.1f, (now - hallTick) / 1000f); hallTick = now;
        var st = HallStage; int w = gd.Viewport.Width, h = gd.Viewport.Height; st.Frame(w, h);
        hallMen.Clear(); hallWho.Clear();
        var folk = C.HallFolk(s); int index = 1;
        if (talkWith is Character him && !folk.Contains(him)) folk.Insert(0, him);
        float front = MathHelper.PiOver2;
        if (talkWith is Character lord)
        {
            var u = Courtier(lord, new Vector2(LordX, LordZ), front - 0.28f, index++);
            hallMen.Add(u); hallWho.Add((u, lord));
            int k = 0;
            foreach (var m in folk.Where(f => f != lord && f.Age >= 14).Take(4))
            {
                var at = new[] { new Vector2(-1.75f, -2.9f), new Vector2(1.5f, -3.4f), new Vector2(-2.5f, -4.4f), new Vector2(2.4f, -4.6f) }[k++];
                hallMen.Add(Courtier(m, at, front - at.X * 0.1f, index++));
            }
        }
        else
        {
            var list = folk.Where(f => f.Age >= 10).Take(7).ToList();
            for (int i = 0; i < list.Count; i++)
            {
                // The first before the high seat, the rest in two lines down the sides of the room.
                var at = i == 0 ? new Vector2(0, -0.4f) : new Vector2((i % 2 == 0 ? 1 : -1) * (1.5f + (i - 1) / 2 * 0.45f), -0.2f + (i - 1) / 2 * 1.25f);
                var u = Courtier(list[i], at, front + (at.X > 0 ? 0.3f : at.X < 0 ? -0.3f : 0), index++);
                hallMen.Add(u); hallWho.Add((u, list[i]));
            }
        }
        // Two of the garrison on the dais.
        var guard = Troops.Get(Factions.NobleFoot(s.Culture)).Clone(); guard.Mount = null;
        guard.Look = guard.Look with { Weapon = "halberd", Shield = "none" };
        foreach (int side in new[] { -1, 1 }) hallMen.Add(Standing(guard, Style.PaletteOf(s.Faction), new Vector2(side * 2f, -5.4f), front - side * 0.12f, index++, 40 + side));
        var arms = C.ArmsOver(s);
        st.ArmsOf = _ => arms;
        bool night = C.S.Hours % 24 is >= 20 or < 5;
        st.Render(w, h, hallMen, EncPixel, night ? 0.72f : 0.94f, false, dt, hour: 13);
        var look = LookOf(s, (float)(C.S.Hours % 24));
        string key = $"{s.Id}|{talkWith == null}|{w}x{h}|{look.Night}|{look.Dusk}|{C.S.Factions.Count}|{s.Faction}";
        if (key == hallKey && hallBack != null) return;
        hallKey = key;
        var pal = Style.Sides[Style.PaletteOf(s.Faction)]; var style = Architecture.Of(s.Culture);
        hallPaint = new HallPainter(look.Build, look.Culture, Kit.Mul(pal.Cloth, 0.86f), pal.Field2 ?? pal.Trim, style.Wall, style.Wood, look.Night, look.Dusk, s.Id * 13 + 5);
        int px = EncPixel, lw = (w + px - 1) / px, lh = (h + px - 1) / px;
        var pix = hallPaint.Paint(lw, lh, (x, y) => st.RayAt(x * px, y * px));
        HallShadows(pix, lw, lh, px, st);
        hallBack?.Dispose();
        hallBack = new Texture2D(gd, lw, lh);
        hallBack.SetData(pix);
    }

    /// Each person's shadow on the floor, soft and thrown from the fire's side.
    void HallShadows(Color[] pix, int lw, int lh, int px, CampStage st)
    {
        foreach (var u in hallMen)
        {
            float lift = u.Pos.Y < -5.1f ? 0.34f : u.Pos.Y < -4.5f ? 0.16f : 0;
            var f = st.Project(new Vector3(u.Pos.X - 0.1f, lift, u.Pos.Y)); float pm = st.PerMetre(u.Pos.Y) / px, rx = pm * 0.5f, ry = pm * 0.11f;
            for (int y = (int)(f.Y / px - ry); y <= f.Y / px + ry; y++)
                for (int x = (int)(f.X / px - rx); x <= f.X / px + rx; x++)
                {
                    if (x < 0 || y < 0 || x >= lw || y >= lh) continue;
                    float dx = (x - f.X / px) / rx, dy = (y - f.Y / px) / ry, d = dx * dx + dy * dy;
                    if (d < 1) pix[y * lw + x] = Kit.Mul(pix[y * lw + x], d < 0.45f ? 0.42f : 0.66f);
                }
        }
    }

    /// The room, its banners, the people, and what moves: flames, shafts of light, dust.
    void HallScene(float t)
    {
        if (hallBack == null || hallPaint == null) { ui.Rect(new Rectangle(0, 0, ui.W, ui.H), Kit.IronDark); return; }
        var st = HallStage; int px = EncPixel; var s = hallAt!;
        ui.Sb.Draw(hallBack, new Rectangle(0, 0, hallBack.Width * px, hallBack.Height * px), Color.White);
        float s0 = ui.S; ui.S = px;
        try
        {
            var look = LookOf(s, (float)(C.S.Hours % 24)); var arms = C.ArmsOver(s);
            void Hang(float x, float y, float z, float w, float h, Heraldry hd, float ph)
            {
                var p = st.Project(new Vector3(x, y, z)); float pm = st.PerMetre(z);
                ui.Banner((int)p.X, (int)p.Y, (int)(w * pm), (int)(h * pm), hd, t * 0.5f + ph);
                // The cloth takes the room's light.
                ui.Rect(new Rectangle((int)(p.X - w * pm / 2 - ui.U(3)), (int)p.Y, (int)(w * pm) + ui.U(6), (int)(h * pm) + ui.U(4)), new Color(16, 10, 18) * (look.Night ? 0.34f : 0.16f));
            }
            bool tent = look.Build == "tent";
            Hang(0, tent ? 4.1f : 4.75f, HallPainter.Back + 0.25f, 1.25f, 1.75f, C.HolderOf(s) is Character owner ? C.ArmsOf(owner) : arms, 0);
            if (!tent) foreach (int side in new[] { -1, 1 }) Hang(side * 2.3f, 4.4f, HallPainter.Back + 0.25f, 0.85f, 2.3f, Style.Sides[Style.PaletteOf(s.Faction)], side);
            foreach (var (at, size) in hallPaint.Flames.Where(f => f.At.Z < 0 || f.Size < 0.5f)) Flicker(st, at, size, t);
            if (!tent && !look.Night) Shafts(st, look, t);
        }
        finally { ui.S = s0; }
        if (st.Texture != null) ui.Sb.Draw(st.Texture, new Rectangle(0, 0, ui.W, ui.H), Color.White);
        ui.S = px;
        try { Motes(t); }
        finally { ui.S = s0; }
        ui.Vignette(0.5f);
    }

    void Flicker(CampStage st, Vector3 at, float size, float t)
    {
        var p = st.Project(at); float pm = st.PerMetre(at.Z), k = size * pm; int u = Math.Max(1, ui.U(1));
        if (k < u) return;
        float breath = 1 + 0.12f * MathF.Sin(t * 9 + at.X * 7) + 0.08f * MathF.Sin(t * 17 + at.Z * 5);
        for (int i = 1; i <= 7; i++) ui.Disc(p - new Vector2(0, k * 0.5f), k * (0.35f + i * 0.27f) * breath, new Color(255, 150, 60) * 0.022f);
        // A torch is one tongue; a hearth's fire is several, each breathing on its own.
        int tongues = size > 0.4f ? 7 : 1; float th = k * (size > 0.4f ? 1.25f : 1.5f), tw = size > 0.4f ? k * 0.2f : k * 0.4f;
        foreach (int layer in new[] { 0, 1, 2 })
            for (int j = 0; j < tongues; j++)
            {
                float off = tongues == 1 ? 0 : (j - 3) / 3f, high = th * (1 - off * off * 0.55f) * (0.8f + 0.2f * MathF.Sin(t * (6 + j % 3) + j * 2.1f + at.X)) * breath * (layer == 0 ? 1 : layer == 1 ? 0.72f : 0.42f);
                var col = layer == 0 ? new Color(206, 78, 30) : layer == 1 ? new Color(250, 150, 54) : new Color(255, 232, 160);
                for (float y = 0; y < high; y += u)
                {
                    float f = y / high, half = tw * (layer == 0 ? 1 : layer == 1 ? 0.7f : 0.38f) * MathF.Pow(1 - f, 0.7f) * (0.75f + f * 0.5f);
                    int ww = Math.Max(u, (int)(half * 2) / u * u), x = (int)(p.X + off * k * 0.75f * (1 - f * 0.3f) + MathF.Sin(t * 5 + f * 4 + j * 1.7f + at.Z) * tw * 0.35f * f);
                    ui.Rect(new Rectangle((x - ww / 2) / u * u, (int)(p.Y - y) / u * u - u, ww, u), col);
                }
            }
        if (size > 0.4f) for (int i = 0; i < 7; i++)
            {
                float a = (t * 0.45f + i * 0.143f) % 1;
                ui.Rect(new Rectangle((int)(p.X + MathF.Sin(a * 7 + i * 2) * k * 0.5f) / u * u, (int)(p.Y - k - a * pm * 1.5f) / u * u, u, u), new Color(255, 190, 90) * (1 - a));
            }
    }

    /// Light standing in the air from the left wall's windows, in slanting bands.
    void Shafts(CampStage st, TownLook look, float t)
    {
        var col = look.Dusk ? new Color(255, 150, 84) : new Color(255, 236, 196); int u = Math.Max(1, ui.U(1));
        foreach (float wz in new[] { -5.6f, -1.6f })
        {
            var a = st.Project(new Vector3(-HallPainter.W, HallPainter.Win1 - 0.2f, wz)); var b = st.Project(new Vector3(-HallPainter.W, HallPainter.Win0, wz));
            var c = st.Project(new Vector3(-HallPainter.W + 4.4f, 0.3f, wz + 0.8f)); var d = st.Project(new Vector3(-HallPainter.W + 2.2f, 0, wz + 0.5f));
            int x0 = (int)a.X, x1 = (int)c.X;
            for (int x = Math.Max(0, x0 / u * u); x < x1; x += u)
            {
                float f = (x - x0) / (float)Math.Max(1, x1 - x0); float top = MathHelper.Lerp(a.Y, c.Y, f), bot = MathHelper.Lerp(b.Y, d.Y, MathF.Min(1, (x - b.X) / MathF.Max(1, d.X - b.X)));
                if (bot < top) bot = MathHelper.Lerp(b.Y, c.Y, f);
                ui.Rect(new Rectangle(x, (int)top / u * u, u, Math.Max(u, (int)(bot - top) / u * u)), col * ((0.085f + 0.015f * MathF.Sin(t * 0.6f + f * 9 + wz)) * (1 - f * 0.75f)));
            }
        }
    }

    /// Dust hanging in the light.
    void Motes(float t)
    {
        int u = Math.Max(1, ui.U(1));
        for (int i = 0; i < 46; i++)
        {
            float sp = 0.006f + 0.008f * Ease.Hash(i * 3), x = (Ease.Hash(i * 7) + MathF.Sin(t * 0.2f + i) * 0.02f + t * sp) % 1, y = (Ease.Hash(i * 11) + t * sp * 0.6f + MathF.Sin(t * 0.3f + i * 2) * 0.015f + 1) % 1;
            float a = 0.10f + 0.22f * MathF.Max(0, MathF.Sin(t * 0.7f + i * 1.7f));
            ui.Rect(new Rectangle((int)(x * ui.W) / u * u, (int)(y * ui.H * 0.85f) / u * u, u, u), new Color(255, 224, 170) * a);
        }
    }

    // ---------- in the field ----------

    /// The party whose ground the talk is on when it is not in a hall.
    Party? TalkGround => talkParty ?? (talkWith is Character ch && C.PartyById(ch.PartyId) is Party p ? p : null);
    bool FieldTalk => panel == PanelKind.Talk && hallAt == null && talkWith != null && TalkGround != null;

    /// He stands out before his men; a prisoner between two of yours.
    void FieldTalkLayout(Party e, int w, int h)
    {
        bool captive = e.Captive;
        EncounterLayout(e, w, h, parleyOnly: true);
        if (captive) { encMen.Clear(); encBlocks.Clear(); }
        if (e.Kind == PartyKind.Monster) return;
        float face = MathHelper.PiOver2;
        var him = talkWith!;
        float sz = captive ? 1.8f : 7.8f;
        if (C.CharacterOf(e) == him) encMen.Add(Courtier(him, new Vector2(0f, sz), face, 900, bare: !C.Hostile(C.Player, e) || captive));
        else
        {
            var t = (e.Companies.FirstOrDefault(c => c.Men > 0)?.Type ?? UnitType.Captain).Clone(); t.Mount = null;
            encMen.Add(Standing(t, Style.PaletteOf(C.SideOf(e)), new Vector2(0f, sz), face, 900, e.Id));
        }
        if (!captive) return;
        var g = (C.Player.Companies.Where(c => c.Men > 0).OrderByDescending(c => c.Type.Tier).FirstOrDefault()?.Type ?? UnitType.Captain).Clone(); g.Mount = null;
        foreach (int side in new[] { -1, 1 }) encMen.Add(Standing(g, C.PlayerPalette, new Vector2(side * 1.45f, 1.1f), face, 902 + side, 60 + side));
    }

    void FieldTalkScene(Party e, float t)
    {
        var st = ActiveEncStage;
        if (st == null || encMen.Count == 0) { ui.Rect(new Rectangle(0, 0, ui.W, ui.H), Kit.IronDark); return; }
        var l = CampLook(); var c = ColoursOf(l); var (ground, layout) = C.FieldOf(e); float s0 = ui.S;
        encHover = -1;
        try { FieldScene(e, l, c, ground, layout, t); } finally { ui.S = s0; }
        if (st.Texture != null) ui.Sb.Draw(st.Texture, new Rectangle(0, 0, ui.W, ui.H), Color.White);
        ui.S = EncPixel;
        try { FieldWeather(l, c, C.WeatherFor(e), t); } finally { ui.S = s0; }
        ui.Vignette(0.4f);
    }
}

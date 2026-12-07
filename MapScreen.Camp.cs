using Microsoft.Xna.Framework;

namespace Ironfield;

/// MapScreen: the camp (docs/archive/COMPANY.md C5, key C). Where the company is between battles: the country at the hour it
/// is, the tents, a fire for each company with its banner and its named men standing round it (the battle's own puppets and
/// faces, `CampStage`), the hurt ones on pallets by the surgeon's tent. Click a man for his page. Drawing and input only; what
/// the camp knows is in Campaign/Camp.cs.
partial class MapScreen
{
    /// Fires on one screen; more companies page with the arrows on the bar.
    const int CampPerPage = 4;
    CampStage? campStage;
    readonly MeshKit3D? campKit;
    /// The men drawn this frame and where their fires are (laid out by `CampLayout`, the same in the draw and the UI).
    readonly List<(Unit U, Soldier M, CompanyRecord K)> campMen = new();
    readonly List<(CompanyRecord K, Vector3 Fire)> campFires = new();
    readonly List<CampProp3D> campProps = new();
    int campPage;
    /// Whether the dedicated company banner designer modal is open in camp.
    bool campBannerOpen;
    /// The man whose page is open (null: the camp).
    Soldier? campMan;
    CompanyRecord? campManOf;
    /// What you last asked the man whose page is open ("man_greet" when you have asked nothing).
    string campTopic = "man_greet";
    Soldier? campTopicOf;
    long campTick;

    /// The art pixel of the camp (like the street's: about 240 to the screen's height).
    int CampPixel => Math.Max(2, gd.Viewport.Height / 240);

    float CampLight(TownLook l) => l.Night ? 0.52f : l.Dusk ? 0.78f : 1f;

    /// The look of the country you camp in, as a town's is read (`LookOf`): its people's land, the hour, snow.
    TownLook CampLook()
    {
        var prov = C.Map.ProvinceAt(C.Player.Pos);
        string people = prov.Faction >= 0 && prov.Faction < C.S.Factions.Count ? C.S.Factions[prov.Faction].Culture : "azure";
        float hour = (float)(C.S.Hours % 24);
        bool night = hour is >= 20 or < 5;
        bool snow = C.Winter ? !Lands.Of(prov.Kind).Hot : prov.Kind == "Tundra" && C.SeasonIndex != 1;
        return new TownLook(people, "timber", prov.Kind, "", snow, night, !night && hour >= 17);
    }

    /// Lay out the fires of this page and the men round them. Fit men stand in an arc behind their fire, facing it (so their faces
    /// are to you); after a lost field they stand farther off.
    void CampLayout(int w, int h)
    {
        campStage!.Frame(w, h);
        campMen.Clear(); campFires.Clear(); campProps.Clear();
        var all = C.CampFires();
        int pages = Math.Max(1, (all.Count + CampPerPage - 1) / CampPerPage);
        campPage = Math.Clamp(campPage, 0, pages - 1);
        var shown = all.Skip(campPage * CampPerPage).Take(CampPerPage).ToList();
        var mood = C.MoodOfCamp();
        int pal = Style.PaletteOf(Math.Max(0, C.Captain.Contract)), index = 1;
        for (int i = 0; i < shown.Count; i++)
        {
            var k = shown[i];
            var fire = FireSpot(i, shown.Count);
            campFires.Add((k, fire));
            var (fit, _) = Campaign.AtFire(k);
            int n = Math.Min(7, fit.Count); // six and the sergeant
            float r = mood == Campaign.CampMood.Lost ? 2.1f : 1.55f;
            for (int j = 0; j < n; j++)
            {
                var m = fit[j];
                // From the left of the fire round behind it to the right; a lone man stands just behind.
                float a = MathF.PI * 0.9f + MathF.PI * 1.2f * (j + 1) / (n + 1);
                var pos = new Vector2(fire.X + MathF.Cos(a) * r, fire.Z + MathF.Sin(a) * r * 0.75f);
                float face = MathF.Atan2(fire.Z - pos.Y, fire.X - pos.X) * 0.6f + MathHelper.PiOver2 * 0.4f; // half to the fire, half to you
                var t = Troops.Get(Troops.Has(m.Troop) ? m.Troop : "brevon_fyrd");
                var u = new Unit
                {
                    Index = index++, SoldierId = m.Id, Type = t, Palette = pal, Coat = m.Id % Style.Coats.Length, Hp = t.MaxHp, Anim = Ease.Hash(m.Id) * 2,
                    Pos = pos, Facing = face, ViewFacing = face, Heading = face, ViewHeading = face, EnemyDist = float.MaxValue,
                };
                campMen.Add((u, m, k));
            }
        }
        LayCampFolk(pal);
        // 3D camp props (tents, wagon, spear rack, surgeon's tent + pallets, barrels, log + saddle, cauldron, sacks).
        var l = CampLook();
        var c = ColoursOf(l);
        var hd = C.PlayerBanner();
        var canvas = Color.Lerp(c.Near, new Color(214, 200, 170), 0.85f);
        float back = -7.5f, hw = campStage!.HalfWidth(back);
        int seed = C.Map.ProvinceAt(C.Player.Pos).Id;
        var rng = new Random(seed * 31 + 5);
        for (float x = -hw + 1.6f; x < hw - 1; x += 3.4f + (float)rng.NextDouble())
            campProps.Add(new("tent", new(x, 0, back - 1.4f), 0.08f * ((x % 2) - 0.5f), Kit.Mul(canvas, 0.88f)));
        foreach (var (k, fire) in campFires)
            campProps.Add(new("tent", new(fire.X + 0.4f, 0, back), 0, Color.Lerp(canvas, hd.Cloth, 0.55f)));
        campProps.Add(new("wagon", new(-campStage.HalfWidth(-4.5f) + 2.5f, 0, -4.5f), 0.28f, Kit.Mul(canvas, 0.94f)));
        campProps.Add(new("spears", new(-1.4f, 0, -5.8f), 0.15f, hd.Cloth));

        var hurt = C.Player.Companies.SelectMany(k => Campaign.AtFire(k).Hurt.Select(m => (m, k))).Take(6).ToList();
        if (hurt.Count > 0 || C.Player.Wounded > 0)
        {
            float sz = -5.6f, sx = campStage.HalfWidth(sz) - 1.9f;
            var surgCanvas = Color.Lerp(c.Near, new Color(226, 218, 200), 0.85f);
            campProps.Add(new("tent", new(sx, 0, sz - 1.2f), -0.15f, surgCanvas, Flag: true));
            for (int i = 0; i < hurt.Count; i++)
                campProps.Add(new("pallet", new(sx - 1.5f + i % 3 * 1.0f, 0, sz + 0.9f + i / 3 * 1.0f), 0, Kit.Mul(hd.Cloth, 0.92f)));
        }

        campProps.Add(new("barrels", new(-3.35f, 0, 10.6f), 0.2f, Color.White));
        campProps.Add(new("log", new(-1.8f, 0, 10.2f), -0.12f, Color.White));
        campProps.Add(new("cauldron", new(0.6f, 0, 9.5f), 0.35f, Color.White));
        campProps.Add(new("sacks", new(3.1f, 0, 9.6f), -0.18f, Color.White));
    }

    /// Where the `i`th of `n` fires burns: two near, wide apart, and the others farther back between them, so the field has depth
    /// and no group stands in front of another.
    static Vector3 FireSpot(int i, int n) => (n, i) switch
    {
        (1, _) => new Vector3(0, 0, 2f),
        (2, _) => new Vector3(i == 0 ? -3.2f : 3.2f, 0, i == 0 ? 2.6f : 1.4f),
        (3, 2) => new Vector3(0, 0, -2.6f),
        (_, 0) => new Vector3(-4.4f, 0, 4.2f),
        (_, 1) => new Vector3(4.4f, 0, 4.2f),
        (_, 2) => new Vector3(-1.7f, 0, -2.8f),
        _ => new Vector3(1.9f, 0, -3.4f),
    };

    /// Draw the men into their texture before the frame's sprites (from `Draw`).
    void PrepareCamp()
    {
        if (panel != PanelKind.Camp || bare) return;
        campStage ??= new CampStage(gd, art, shading, campKit, () => lifeQuality);
        long now = Environment.TickCount64;
        float dt = campTick == 0 ? 0 : Math.Min(0.1f, (now - campTick) / 1000f);
        campTick = now;
        int w = gd.Viewport.Width, h = gd.Viewport.Height;
        CampLayout(w, h);
        var look = CampLook();
        float hour = (float)(C.S.Hours % 24);
        var mineArms = C.PlayerBanner();
        campStage.ArmsOf = _ => mineArms;
        campStage.Render(w, h, campMen.Select(x => x.U).ToList(), CampPixel, look.Night ? 0.4f : CampLight(look), C.MoodOfCamp() == Campaign.CampMood.Won, dt, campProps.Where(p => p.Pos.Z <= 8.5f).ToList(), hour);
        folkStage ??= new CampStage(gd, art, shading, campKit, () => lifeQuality); // your companions stand before the fires, so they are drawn over them
        folkStage.Render(w, h, campFolk.Select(x => x.U).ToList(), CampPixel, look.Night ? 0.4f : CampLight(look), false, dt, campProps.Where(p => p.Pos.Z > 8.5f).ToList(), hour);
    }

    void CampPanel()
    {
        modalIn = 1;
        ui.Block(new Rectangle(0, 0, ui.W, ui.H));
        if (campStage == null) { ui.Rect(new Rectangle(0, 0, ui.W, ui.H), Kit.IronDark); return; } // the first frame: the men are drawn from the next
        var l = CampLook();
        var c = ColoursOf(l);
        var mood = C.MoodOfCamp();
        float t = Ui.Instant ? 3.2f : Environment.TickCount64 / 1000f;
        var bar = new Rectangle(0, ui.H - ui.U(48), ui.W, ui.U(48));
        float s0 = ui.S;
        ui.S = CampPixel;
        try { CampScene(l, c, mood, t); }
        finally { ui.S = s0; }
        if (campStage.Texture != null) ui.Sb.Draw(campStage.Texture, new Rectangle(0, 0, ui.W, ui.H), Color.White);
        ui.S = CampPixel;
        try { foreach (var (fk, fire) in campFires.OrderBy(f => f.Fire.Z)) Fire(campStage.Project(fire), campStage.PerMetre(fire.Z), mood, l, t, fk.Id, Cold(fk, mood)); }
        finally { ui.S = s0; }
        ui.S = CampPixel;
        try { CampEmbersAndShadows(l, t); }
        finally { ui.S = s0; }
        FolkShadows();
        if (folkStage?.Texture != null) ui.Sb.Draw(folkStage.Texture, new Rectangle(0, 0, ui.W, ui.H), Color.White);
        CampStone(l, t);
        if (l.Snow) { ui.S = CampPixel; try { Snowfall(new Rectangle(0, 0, ui.W, ui.H), t, l.Night); } finally { ui.S = s0; } }
        bool open = campMan != null || campChar != null || memorialOpen || campBannerOpen;
        var hover = !open ? CampMarks() : null;
        var folk = CampFolkMarks();
        CampPlate(new Rectangle(ui.U(10), ui.U(50), Math.Min(ui.U(490), ui.W / 2), ui.U(84)), mood);
        if (!open) CampRites(new Rectangle(ui.W - ui.U(310), ui.U(50), ui.U(300), 0));
        if (!open) BookStrip();
        if (!open) CampCompanionStrip(bar);
        CampBar(bar);
        if (!open) StoneMark();
        if (folk != null && ui.Clicked(FolkBox(folk))) OpenCompanion(folk);
        else if (hover is (Soldier m, CompanyRecord k) && ui.Clicked(ManBox(m))) { campMan = m; campManOf = k; note = ""; }
        if (campChar != null) CompanionPage();
        else if (memorialOpen) MemorialPage();
        else if (campMan != null) ManPage();
        else if (campBannerOpen) CampBannerModal(t);
    }

    // ---------- the scene ----------

    /// The sky, the country, the field, the tents, the banners and the surgeon's: everything behind the men.
    void CampScene(TownLook l, TownColours c, Campaign.CampMood mood, float t)
    {
        var st = campStage!;
        hurtSpots.Clear(); // laid again with the surgeon's pallets
        int seed = C.Map.ProvinceAt(C.Player.Pos).Id;
        var full = new Rectangle(0, 0, ui.W, ui.H);
        int horizon = (int)st.Project(new Vector3(0, 0, -60)).Y;
        var sky = new Rectangle(0, 0, ui.W, horizon);
        ui.VGrad(sky, c.SkyTop, c.SkyLow, 2);
        if (l.Night) ui.Stars(new Rectangle(0, 0, ui.W, horizon * 2 / 3), t, 70);
        else Clouds(sky, l, c, t, seed);
        Orb(sky, l, 0.78f);
        snowCap = l.Snow ? c.Snow : Color.Transparent;
        var far = Color.Lerp(Color.Lerp(c.Far, c.SkyTop, 0.5f), c.SkyLow, 0.35f);
        if (l.Country != "Coast") ui.Hills(full, horizon - ui.U(40), ui.U(14), 1.6f + seed % 5, far);
        Country(full, l, c, horizon, new Random(seed * 7 + 3));
        // The field: grass from the horizon down to your feet, darker near, and the snow over it in winter.
        Color grass = l.Snow ? c.Snow : Lands.Of(l.Country).Hot ? Color.Lerp(c.Near, new Color(196, 168, 118), CampLight(l) - 0.2f)
            : Color.Lerp(c.Near, new Color(96, 120, 64), l.Night ? 0.35f : l.Dusk ? 0.6f : 0.9f);
        ui.VGrad(new Rectangle(0, horizon, ui.W, ui.H - horizon), Color.Lerp(grass, c.Far, 0.35f), Kit.Mul(grass, 0.78f), 2);
        var rng = new Random(seed * 31 + 5);
        for (int i = 0; i < 70; i++) // tufts, thicker near
        {
            float d = rng.NextSingle();
            int y = horizon + (int)((ui.H - horizon) * d * d + ui.U(2)), x = rng.Next(ui.W);
            ui.Rect(new Rectangle(x, y, ui.U(2 + (int)(d * 3)), ui.U(1)), Kit.Mul(grass, l.Snow ? 0.92f : 0.82f));
        }
        // Soft contact shadows under the 3D props + hurt-men click marks above the surgeon's tent.
        foreach (var pr in campProps)
        {
            var sp = st.Project(pr.Pos);
            float pm = st.PerMetre(pr.Pos.Z);
            int sw = (int)((pr.Kind == "tent" || pr.Kind == "wagon" ? 2.2f : pr.Kind == "log" ? 1.8f : 1.1f) * pm);
            ui.Rect(new Rectangle((int)sp.X - sw / 2, (int)sp.Y - ui.U(1), sw, ui.U(2)), Color.Black * 0.16f);
        }
        SurgeonMarks();
        foreach (var (k, fire) in campFires) // the smoke goes up behind the men
            if (mood != Campaign.CampMood.Lost || !Cold(k, mood)) Smoke((int)st.Project(fire).X, (int)st.Project(fire + new Vector3(0, 0.9f, 0)).Y, t, l.Night);
        // Each company's banner by its fire, on the company's charge.
        foreach (var (k, fire) in campFires)
        {
            var foot = new Vector3(fire.X + 1.05f, 0, fire.Z - 1.1f);
            var p = st.Project(foot);
            float pm = st.PerMetre(foot.Z);
            int ps = Math.Max(1, (int)ui.S), top = (int)(p.Y - 3.2f * pm), bw = Math.Max(ui.U(8), (int)(0.75f * pm)) / ps * ps;
            ui.Rect(new Rectangle((int)p.X - ui.U(1), top, ui.U(2), (int)p.Y - top), l.Night ? new Color(44, 32, 28) : new Color(96, 68, 44));
            ui.Banner((int)p.X + bw / 2 + ui.U(2), top + ui.U(2), bw, (int)(1.15f * pm), C.CompanyBannerOf(k), t * 1.3f + k.Id);
        }
        snowCap = Color.Transparent;
    }

    void SurgeonMarks()
    {
        var st = campStage!;
        var hurt = C.Player.Companies.SelectMany(k => Campaign.AtFire(k).Hurt.Select(m => (m, k))).Take(6).ToList();
        if (hurt.Count == 0 && C.Player.Wounded == 0) return;
        float z = -5.6f, x = st.HalfWidth(z) - 1.9f;
        var p = st.Project(new Vector3(x, 0, z - 1.2f));
        float pm = st.PerMetre(z - 1.2f);
        for (int i = 0; i < hurt.Count; i++)
        {
            var (m, k) = hurt[i];
            int mx = (int)p.X + (int)((i - (hurt.Count - 1) / 2f) * ui.U(20)), my = (int)(p.Y - pm * 2.3f);
            hurtSpots.Add((m, k, new Rectangle(mx - ui.U(8), my, ui.U(16), ui.U(16))));
        }
    }

    readonly List<(Soldier M, CompanyRecord K, Rectangle Head)> hurtSpots = new();
    readonly Dictionary<string, Microsoft.Xna.Framework.Graphics.Texture2D> campSprites = new();

    Microsoft.Xna.Framework.Graphics.Texture2D? CampSprite(string name)
    {
        if (campSprites.TryGetValue(name, out var cached)) return cached;
        foreach (var root in new[] { AppContext.BaseDirectory, Directory.GetCurrentDirectory() })
        {
            string p = Path.Combine(root, "Data", "camp", name + ".png");
            if (File.Exists(p))
            {
                using var fs = File.OpenRead(p);
                var tex = Microsoft.Xna.Framework.Graphics.Texture2D.FromStream(gd, fs);
                var px = new Color[tex.Width * tex.Height];
                tex.GetData(px);
                for (int i = 0; i < px.Length; i++)
                    if (px[i].A < 255)
                        px[i] = new Color(px[i].R * px[i].A / 255, px[i].G * px[i].A / 255, px[i].B * px[i].A / 255, px[i].A);
                tex.SetData(px);
                campSprites[name] = tex;
                return tex;
            }
        }
        return null;
    }

    void DrawCampSprite(string name, int cx, int bottomY, Color tint, bool flipX = false)
    {
        if (CampSprite(name) is not { } tex) return;
        int s = CampPixel;
        int w = tex.Width * s, h = tex.Height * s;
        int x = ((cx - w / 2) / s) * s, y = ((bottomY - h) / s) * s;
        ui.Sb.Draw(tex, new Rectangle(x, y, w, h), null, tint, 0f, Vector2.Zero,
            flipX ? Microsoft.Xna.Framework.Graphics.SpriteEffects.FlipHorizontally : Microsoft.Xna.Framework.Graphics.SpriteEffects.None, 0f);
    }

    /// A fire at `foot` (`pm` pixels a metre there): trodden earth, a ring of stones, logs, flames that move and their light;
    /// after a lost field it is embers. Drawn over the men, so those behind it stand in its light.
    /// After a lost field only every other company keeps its fire lit: "few fires tonight".
    bool Cold(CompanyRecord k, Campaign.CampMood mood) => mood == Campaign.CampMood.Lost && campFires.FindIndex(f => f.K == k) % 2 == 1;

    void Fire(Vector2 foot, float pm, Campaign.CampMood mood, TownLook l, float t, int seed, bool cold = false)
    {
        int x = (int)foot.X, y = (int)foot.Y, s = Math.Max(1, ui.U(1));
        float glow = l.Night ? 1f : l.Dusk ? 0.6f : 0.25f, hgt = mood == Campaign.CampMood.Lost ? 0.28f : 0.62f;
        var warm = new Color(255, 170, 80);
        if (!cold) for (int i = 0; i < 10; i++) ui.Disc(new Vector2(x, y - pm * 0.3f), pm * (2.6f - i * 0.22f), warm * ((l.Night ? 0.024f : 0.016f) * glow));
        int rx = (int)(0.5f * pm), ry = Math.Max(s * 2, (int)(0.14f * pm));
        for (int i = 0; i < 12; i++) // the stones
        {
            float a = i / 12f * MathHelper.TwoPi;
            ui.Rect(new Rectangle(x + (int)(MathF.Cos(a) * rx) - s, y + (int)(MathF.Sin(a) * ry) - s, s * 3, s * 2), l.Night ? new Color(70, 60, 64) : new Color(120, 114, 108));
        }
        var log = l.Night ? new Color(46, 30, 24) : new Color(84, 56, 36);
        ui.Rect(new Rectangle(x - rx * 2 / 3, y - s * 2, rx * 4 / 3, s * 2), log);
        ui.Rect(new Rectangle(x - rx / 3, y - s * 4, rx * 2 / 3, s * 2), Kit.Mul(log, 1.2f));
        if (cold) { ui.Rect(new Rectangle(x - rx / 2, y - s * 2, rx, s * 2), l.Night ? new Color(40, 38, 40) : new Color(70, 66, 64)); return; } // grey ash, no flame
        int tongues = mood == Campaign.CampMood.Lost ? 2 : 4;
        for (int i = 0; i < tongues; i++)
        {
            float f = 0.75f + 0.25f * MathF.Sin(t * (5.3f + i * 1.7f) + seed * 1.3f + i * 2.1f);
            int fh = (int)(hgt * pm * f * (i == 1 || i == 2 ? 1 : 0.7f)), fx = x + (int)((i - (tongues - 1) / 2f) * rx * 0.42f);
            for (int row = 0; row < fh; row += s)
            {
                float k = row / (float)Math.Max(1, fh);
                int half = (int)((1 - k) * rx * 0.3f) + s;
                var col = k < 0.35f ? new Color(255, 236, 170) : k < 0.7f ? new Color(250, 160, 60) : new Color(206, 76, 36);
                int sway = (int)(MathF.Sin(t * 7 + i + row * 0.2f) * k * s * 2);
                ui.Rect(new Rectangle(fx - half + sway, y - s * 3 - row, half * 2, s), col);
            }
        }
    }

    void CampEmbersAndShadows(TownLook l, float t)
    {
        var st = campStage!;
        int s = Math.Max(1, ui.U(1));
        var cp = st.Project(new Vector3(0.6f, 0, 9.5f));
        int X = (int)cp.X, Y = (int)cp.Y;
        float ember = 0.75f + 0.25f * MathF.Sin(t * 6.4f);
        for (int g = 0; g < 5; g++)
            ui.Disc(new Vector2(X, Y - 5 * s), (22 - g * 3) * s, new Color(255, 140, 50) * ((l.Night ? 0.035f : 0.016f) * ember));
        ui.Rect(new Rectangle(X - 4 * s, Y - 2 * s, 8 * s, s * 2), new Color(180, 62, 24));
        ui.Rect(new Rectangle(X - 2 * s, Y - 2 * s, 4 * s, s), new Color(250, 178, 72) * ember);
    }

    /// A few words with him (C5): what he says, and the questions you can put to him as buttons under it.
    void ManTalk(Soldier m, CompanyRecord k, Rectangle box)
    {
        if (campTopicOf != m) { campTopicOf = m; campTopic = "man_greet"; }
        var topics = C.TopicsForMan(m).ToList();
        if (campTopic != "man_greet" && !topics.Any(t => t.Id == campTopic)) campTopic = "man_greet";
        string said = C.ManLine(m, k, campTopic);
        var speech = new Rectangle(box.X, box.Y, box.Width, ui.U(36));
        ui.Rect(speech, Kit.Mul(Kit.Parchment, 0.16f));
        ui.Frame(speech, Kit.Mul(Kit.Parchment, 0.35f), ui.U(1));
        int ly = speech.Y + ui.U(7);
        foreach (var line in ui.Wrap($"\"{said.ToUpperInvariant()}\"", speech.Width - ui.U(16)).Take(2)) { ui.Text(line, speech.X + ui.U(8), ly, Kit.Parchment, 1); ly += ui.U(12); }
        int bx = box.X, by = speech.Bottom + ui.U(6);
        foreach (var (id, label) in topics)
        {
            int bw = Math.Min(ui.TW(label, 1) + ui.U(16), box.Right - bx);
            if (bw < ui.U(40)) break;
            if (ui.Button(new Rectangle(bx, by, bw, ui.U(20)), ui.Fit(label, bw - ui.U(10)), true, "", id == campTopic)) campTopic = id;
            bx += bw + ui.U(6);
        }
    }

    /// The camp rites (Rites.cs), the circle's spellbook and its relic, on a plate at the top right: the camp is where they are worked.
    void CampRites(Rectangle at)
    {
        var rites = Campaign.RiteList.Where(rt => C.CanWork(rt.Tradition)).ToList();
        var circle = C.Player.Companies.FirstOrDefault(k => Rules.RoleOf(k) == "casters");
        if (rites.Count == 0 && circle == null) return;
        int rows = (rites.Count + 1) / 2 + (circle != null ? 1 : 0);
        var p = new Rectangle(at.X, at.Y, at.Width, ui.U(26) + rows * ui.U(21));
        ui.Rect(p, Kit.IronDark * 0.86f);
        ui.Frame(p, Kit.Mul(Kit.GiltDark, 0.8f), ui.U(1));
        int x = p.X + ui.U(8), w = p.Width - ui.U(16), y = p.Y + ui.U(8);
        ui.Text(C.S.Relic ? $"CAMP RITES   RELIC {C.S.RelicCharges}/{Campaign.RelicCharges:0}" : "CAMP RITES", x, y, Kit.Gilt, 1);
        y += ui.U(14);
        for (int i = 0; i < rites.Count; i++)
        {
            var rt = rites[i];
            var rb = new Rectangle(x + i % 2 * (w / 2 + ui.U(2)), y + i / 2 * ui.U(21), w / 2 - ui.U(2), ui.U(18));
            if (ui.Button(rb, ui.Fit(rt.Name, rb.Width - ui.U(8)), C.S.Gold >= rt.Gold)) note = C.Rite(rt.Id) ?? rt.Line;
            if (ui.Hover(rb)) ui.Tooltip(rb.X - ui.U(120), rb.Bottom + ui.U(4), rt.Name, ui.Wrap(rt.Line.ToUpperInvariant() + (rt.Gold > 0 ? $" {rt.Gold:0} CROWNS." : ""), ui.U(220)).ToArray());
        }
        y += (rites.Count + 1) / 2 * ui.U(21);
        if (circle != null && ui.Button(new Rectangle(x, y, w, ui.U(18)), $"THE SPELLBOOK OF {circle.Name.ToUpperInvariant()}")) { rollOf = circle; rollPick = null; panel = PanelKind.Roll; note = ""; }
        if (note != "" && campMan == null) ui.TextC(note, ui.W / 2f, ui.H - ui.U(62), Style.Warn, 1);
    }

    // ---------- the men's marks ----------

    /// Where a man stands on the screen: from the mark over his head to his feet.
    Rectangle ManBox(Soldier m)
    {
        foreach (var (u, mm, _) in campMen)
            if (mm == m)
            {
                var feet = campStage!.Project(new Vector3(u.Pos.X, 0, u.Pos.Y));
                var head = campStage.Project(new Vector3(u.Pos.X, 2.0f * Variety.Stature(u), u.Pos.Y));
                int w = (int)(campStage.PerMetre(u.Pos.Y) * 0.7f);
                return new Rectangle((int)feet.X - w / 2, (int)head.Y - ui.U(20), w, (int)(feet.Y - head.Y) + ui.U(20));
            }
        foreach (var (mm, _, r) in hurtSpots) if (mm == m) return r;
        return Rectangle.Empty;
    }

    /// A small face over each named man (and each hurt one); under the mouse his name and nature. Returns the man under it.
    (Soldier, CompanyRecord)? CampMarks()
    {
        (Soldier, CompanyRecord)? over = null;
        var marks = campMen.Select(x => (x.M, x.K, Hurt: false)).Concat(hurtSpots.Select(x => (x.M, x.K, Hurt: true))).ToList();
        foreach (var (m, k, hurt) in marks)
        {
            var box = ManBox(m);
            if (box.IsEmpty) continue;
            if (box.Contains(ui.Mouse) && ui.Mouse.Y < ui.H - ui.U(48)) over = (m, k);
        }
        var placed = new List<Rectangle>();
        foreach (var (m, k, hurt) in marks)
        {
            var box = ManBox(m);
            if (box.IsEmpty) continue;
            bool on = over?.Item1 == m;
            int fs = ui.U(16);
            var fb = new Rectangle(box.Center.X - fs / 2, hurt ? box.Y - fs / 2 : box.Y, fs, fs);
            for (int tries = 0; tries < 6 && placed.Any(q => q.Intersects(new Rectangle(fb.X - ui.U(2), fb.Y - ui.U(2), fb.Width + ui.U(4), fb.Height + ui.U(4)))); tries++)
                fb.Y = placed.Where(q => q.Intersects(new Rectangle(fb.X - ui.U(2), fb.Y - ui.U(2), fb.Width + ui.U(4), fb.Height + ui.U(4)))).Min(q => q.Y) - fs - ui.U(3);
            placed.Add(fb);
            ui.Rect(new Rectangle(fb.X - ui.U(1), fb.Y - ui.U(1), fb.Width + ui.U(2), fb.Height + ui.U(2)), on ? Kit.Gilt : Campaign.OfBanner(m) ? Kit.Mul(Kit.Gilt, 0.7f) : Kit.IronDark);
            ui.FaceHead(PortraitPainter.Of(m, k), fb);
            if (m.Avenging) ui.Rect(new Rectangle(fb.X, fb.Bottom - ui.U(2), fb.Width, ui.U(2)), Style.Warn);
            if (!on) continue;
            Ui.Hovered(box);
            string name = m.Name.ToUpperInvariant(), sub = $"{m.Nature.ToUpperInvariant()}{(m.Nature != "" ? ", " : "")}{Troops.Get(m.Troop).Name.ToUpperInvariant()}{(hurt ? ", HURT" : "")}";
            int w = Math.Max(ui.TW(name, 1), ui.TW(sub, 1)) + ui.U(12);
            var tag = new Rectangle(Math.Clamp(fb.Center.X - w / 2, ui.U(4), ui.W - w - ui.U(4)), fb.Y - ui.U(28), w, ui.U(25));
            ui.Rect(tag, Color.Black * 0.75f);
            ui.Frame(tag, Kit.Gilt * 0.7f, ui.U(1));
            ui.TextC(name, tag.Center.X, tag.Y + ui.U(4), Kit.Gilt, 1);
            ui.TextC(sub, tag.Center.X, tag.Y + ui.U(14), Style.Dim, 1);
        }
        return over;
    }

    // ---------- the plates ----------

    /// The camp's plate at the top left: where you lie, the day, how the men are.
    void CampPlate(Rectangle p, Campaign.CampMood mood)
    {
        var wants = C.Companions.Where(k => k.Word != "" && C.InCamp(k)).Select(k => k.Name.ToUpperInvariant()).ToList();
        string wantText = wants.Count == 0 ? "" : (wants.Count == 1 ? wants[0] + " WANTS" : string.Join(", ", wants) + " WANT") + " A WORD.";
        var wantLines = wantText == "" ? new List<string>() : ui.Wrap(wantText, p.Width - ui.U(24)).Take(2).ToList();
        p.Height = ui.U(74) + (wantLines.Count > 0 ? ui.U(8) + wantLines.Count * ui.U(12) : 0);
        ui.Rect(p, Kit.IronDark * 0.86f);
        ui.Frame(p, Kit.Mul(Kit.GiltDark, 0.8f), ui.U(1));
        int x = p.X + ui.U(12), y = p.Y + ui.U(8);
        ui.Text("THE CAMP", x, y, Style.Text, 3);
        var prov = C.Map.ProvinceAt(C.Player.Pos);
        ui.TextFit($"{prov.Title.ToUpperInvariant()}, DAY {C.Day}", x, y + ui.U(24), p.Width - ui.U(24), Kit.Gilt, 1);
        string line = mood switch
        {
            Campaign.CampMood.Won => "THE MEN DRINK TO THE DAY'S WORK.",
            Campaign.CampMood.Lost => "FEW FIRES TONIGHT. THE MEN SIT APART.",
            _ => "THE COMPANY RESTS.",
        };
        int named = C.Player.Companies.Sum(k => k.Roll.Count);
        ui.TextFit(line, x, y + ui.U(38), p.Width - ui.U(24), Kit.Mul(Kit.Parchment, 0.9f), 1);
        ui.TextFit($"{named} NAMED {(named == 1 ? "MAN" : "MEN")}, {C.Player.Wounded} WOUNDED. CLICK A COMPANION OR MAN TO SPEAK.", x, y + ui.U(51), p.Width - ui.U(24), Style.Dim, 1);
        int wy = y + ui.U(65);
        foreach (var wl in wantLines) { ui.Text(wl, x, wy, Kit.Gilt, 1); wy += ui.U(12); }
    }

    /// The bar along the bottom: the purse, the companies at these fires (arrows for more), rest, and the way out.
    void CampBar(Rectangle bar)
    {
        ui.VGrad(bar, new Color(30, 32, 40), Kit.IronDark, 1);
        ui.Rect(new Rectangle(bar.X, bar.Y, bar.Width, ui.U(1)), Kit.GiltDark);
        Purse(new Rectangle(bar.X, bar.Y, bar.Width, ui.U(48)));
        var leave = new Rectangle(bar.Right - ui.U(190), bar.Y + ui.U(10), ui.U(176), ui.U(28));
        int pages = Math.Max(1, (C.CampFires().Count + CampPerPage - 1) / CampPerPage);
        int mid = bar.X + ui.U(410), right = leave.X - ui.U(160), stoneX = right - ui.U(120), bannerX = stoneX - ui.U(100);
        if (pages > 1)
        {
            if (ui.Button(new Rectangle(mid, bar.Y + ui.U(10), ui.U(28), ui.U(28)), "<", campPage > 0)) campPage--;
            if (ui.Button(new Rectangle(bannerX - ui.U(36), bar.Y + ui.U(10), ui.U(28), ui.U(28)), ">", campPage < pages - 1)) campPage++;
        }
        string fires = string.Join(" . ", campFires.Select(f => f.K.Name.ToUpperInvariant()));
        ui.TextFitC(fires, (mid + ui.U(36) + bannerX - ui.U(36)) / 2f, bar.Y + ui.U(14), Math.Max(ui.U(80), bannerX - mid - ui.U(80)), Kit.Mul(Kit.Parchment, 0.9f), 1);
        if (pages > 1) ui.TextC($"FIRES {campPage + 1} OF {pages}", (mid + bannerX) / 2f, bar.Y + ui.U(28), Style.Dim, 1);
        if (ui.Button(new Rectangle(bannerX, bar.Y + ui.U(10), ui.U(92), ui.U(28)), "BANNER")) { campBannerOpen = !campBannerOpen; workshopOf = null; campMan = null; campChar = null; memorialOpen = false; note = ""; }
        if (ui.Button(new Rectangle(stoneX, bar.Y + ui.U(10), ui.U(110), ui.U(28)), "MEMORIAL")) { memorialOpen = !memorialOpen; campMan = null; campBannerOpen = false; if (campChar != null) CloseCompanion(); note = ""; }
        if (ui.Button(new Rectangle(right, bar.Y + ui.U(10), ui.U(148), ui.U(28)), "REST A DAY", C.Encounter == null)) { C.Rest(24); note = ""; }
        if (ui.Gilded(leave, "LEAVE", ctl.Name(Act.Menu))) { panel = CameFrom(PanelKind.Camp); campMan = null; campBannerOpen = false; memorialOpen = false; if (campChar != null) CloseCompanion(); }
    }

    // ---------- a man's page ----------

    /// One named man, all of him: his face large, who he is, what he has done, whom he stands with, and what you can do for him.
    void ManPage()
    {
        var m = campMan!;
        var k = campManOf;
        if (k == null || !k.Roll.Contains(m)) { campMan = null; return; } // he left the roll (sent home, moved off)
        int mh = Math.Clamp(330 + m.Deeds.Count * 22 + (m.Ties.Count > 0 || m.Avenging ? 52 : 0), 360, 500);
        var r = Modal(740, mh, m.Name.ToUpperInvariant());
        var fb = new Rectangle(r.X + ui.U(24), r.Y + ui.U(34), PortraitPainter.W * 2, PortraitPainter.H * 2);
        if (fb.Height > r.Height - ui.U(150)) fb = new Rectangle(fb.X, fb.Y, PortraitPainter.W, PortraitPainter.H);
        ui.Rect(new Rectangle(fb.X - ui.U(2), fb.Y - ui.U(2), fb.Width + ui.U(4), fb.Height + ui.U(4)), Campaign.OfBanner(m) ? Kit.Gilt : Kit.GiltDark);
        ui.Face(PortraitPainter.Of(m, k), fb);
        int x = fb.Right + ui.U(20), w = r.Right - ui.U(24) - x, y = fb.Y;
        var t = Troops.Get(Troops.Has(m.Troop) ? m.Troop : "brevon_fyrd");
        ui.Text(t.Name.ToUpperInvariant() + (m.Hurt ? "  .  HURT" : ""), x, y, m.Hurt ? Style.Warn : Kit.Gilt, 2);
        y += ui.U(20);
        ui.TextFit($"{k.Name.ToUpperInvariant()}. AGE {Soldier.AgeOf(m)}" + (m.Home != "" ? $", FROM {m.Home.ToUpperInvariant()}" : "") + $". ON THE ROLL SINCE DAY {m.Joined}.", x, y, w, Style.Text, 1);
        y += ui.U(13);
        ui.TextFit($"{Campaign.N(m.Battles, "BATTLE")}, {Campaign.N(m.Kills, "KILL")}, {Campaign.N(m.Wounds, "WOUND")}" + (m.Mentions > 0 ? (Campaign.OfBanner(m) ? ". OF THE BANNER" : $". MENTIONED X{m.Mentions}") : "") + (C.S.OwnOrder?.Knights.Contains(m.Id) == true ? ". A KNIGHT OF YOUR ORDER" : m.Knight ? ". A KNIGHT" : "") + (k.Sergeant == m.Id ? ". SERGEANT" : ""), x, y, w, Style.Dim, 1);
        y += ui.U(18);
        if (m.Nature != "")
        {
            bool felt = Campaign.Senior(k) == m;
            ui.Text(m.Nature.ToUpperInvariant(), x, y, felt ? Kit.Gilt : Style.Friendly, 2);
            foreach (var line in ui.Wrap(Campaign.NatureLine(m.Nature).ToUpperInvariant() + (felt ? " HIS COMPANY FEELS IT: HE IS ITS SENIOR MAN." : " HIS COMPANY FEELS ITS SENIOR MAN'S NATURE, NOT HIS."), w).Take(2))
            { y += ui.U(18); ui.Text(line, x, y, Style.Dim, 1); y -= ui.U(6); }
            y += ui.U(22);
        }
        ui.Text("WHAT HE IS KNOWN FOR", x, y, Kit.Gilt, 1);
        y += ui.U(12);
        foreach (var d in m.Deeds)
            foreach (var line in ui.Wrap(d.ToUpperInvariant(), w - ui.U(10)))
            { ui.Text(line, x + ui.U(8), y, Style.Text, 1); y += ui.U(11); }
        if (m.Carries != "") { ui.TextFit($"HE CARRIES {m.Carries.ToUpperInvariant()}.", x + ui.U(8), y, w - ui.U(8), Kit.Gilt, 1); y += ui.U(11); }
        y += ui.U(6);
        if (m.Ties.Count > 0 || m.Avenging)
        {
            ui.Text("WHOM HE STANDS WITH", x, y, Kit.Gilt, 1);
            y += ui.U(12);
            foreach (var tie in m.Ties)
            {
                if (C.LivingMan(tie.Other) is not Soldier o) continue;
                var ok = C.Player.Companies.FirstOrDefault(z => z.Roll.Contains(o));
                var tb = new Rectangle(x + ui.U(8), y, ui.U(22), ui.U(22));
                ui.FaceHead(PortraitPainter.Of(o, ok), tb);
                string kind = tie.Kind switch { "Brothers" => "BROTHER TO", "Kin" => "KIN TO", "Rivals" => "RIVAL TO", "Master" => "MASTER TO", _ => "LAD TO" };
                ui.TextFit($"{kind} {o.Name.ToUpperInvariant()}" + (ok != null && ok != k ? $", OF {ok.Name.ToUpperInvariant()}" : ""), tb.Right + ui.U(8), y + ui.U(7), w - ui.U(40), Style.Friendly, 1);
                var row = new Rectangle(x, y, w, ui.U(22));
                if (ui.Clicked(row) && ok != null) { campMan = o; campManOf = ok; note = ""; }
                if (ui.Hover(row)) Ui.Hovered(row);
                y += ui.U(25);
            }
            if (m.Avenging) { ui.TextFit("OUT FOR VENGEANCE: HE STRIKES HARDER NEXT BATTLE, AND TAKES MORE RISK.", x + ui.U(8), y, w - ui.U(8), Style.Warn, 1); y += ui.U(12); }
        }
        int talkTop = Math.Min(Math.Max(y + ui.U(6), fb.Bottom - ui.U(68)), r.Bottom - ui.U(184));
        ManTalk(m, k, new Rectangle(x, talkTop, w, ui.U(66)));
        ManActions(k, m, r.X + ui.U(24), r.Bottom - ui.U(82), r.Width - ui.U(48), () => campMan = null);
        Note(r);
        if (ui.Button(new Rectangle(r.X + r.Width / 2 - ui.U(90), r.Bottom - ui.U(42), ui.U(180), ui.U(30)), "BACK TO THE FIRES", note: ctl.Name(Act.Menu))) campMan = null;
    }

    /// Dedicated Company Banner designer modal opened from the Camp bar: changes take effect immediately across all camp & company banners.
    void CampBannerModal(float t)
    {
        var target = C.Player.Companies.FirstOrDefault(k => k.Id == bannerFor);
        if (target == null && bannerFor != -2) bannerFor = -1;
        var r = Modal(1000, 560, target == null ? "YOUR BANNER" : target.Name.ToUpperInvariant());
        int pad = ui.U(18);
        // Whose banner: yours, or a company's own.
        int x = r.X + pad, y = r.Y + ui.U(22), w = Math.Min(ui.U(96), (r.Width - pad * 2) / (C.Player.Companies.Count + 2) - ui.U(4));
        for (int i = -1; i < C.Player.Companies.Count; i++, x += w + ui.U(4))
        {
            int id = i < 0 ? -1 : C.Player.Companies[i].Id;
            if (ui.Button(new Rectangle(x, y, w, ui.U(18)), ui.Fit(i < 0 ? "YOURS" : C.Player.Companies[i].Name.ToUpperInvariant(), w - ui.U(8)), active: id == bannerFor)) { bannerFor = id; workshopOf = null; }
        }
        if (ui.Button(new Rectangle(x, y, w, ui.U(18)), "TAKEN", active: bannerFor == -2)) bannerFor = -2;
        var body = new Rectangle(r.X + pad, y + ui.U(24), r.Width - pad * 2, r.Bottom - ui.U(50) - y - ui.U(24));
        if (bannerFor == -2) TakenStandards(body);
        else
        {
            var arms = target == null ? C.PlayerBanner() : C.CompanyBannerOf(target);
            workshop.Base = Style.Sides[C.PlayerPalette];
            workshop.Earned = C.BannerHas;
            if (workshopOf != (target?.Id ?? -1) + 1) { workshop.Load(BannerDesign.From(arms)); workshopOf = (target?.Id ?? -1) + 1; }
            if (workshop.Draw(ui, body, t))
            {
                var d = C.WithEarned(workshop.Design);
                if (d.Key != workshop.Design.Key) workshop.Design = d;
                if (target == null) C.Captain.Design = workshop.Design; else target.Design = workshop.Design;
            }
            if (target?.Design != null && ui.Button(new Rectangle(r.Right - pad - ui.U(150), r.Bottom - ui.U(40), ui.U(150), ui.U(24)), "FOLLOW MINE")) { target.Design = null; workshopOf = null; }
        }
        if (ui.Gilded(new Rectangle(r.X + r.Width / 2 - ui.U(90), r.Bottom - ui.U(42), ui.U(180), ui.U(30)), "DONE", ctl.Name(Act.Menu)))
            campBannerOpen = false;
    }

    readonly BannerWorkshop workshop = new();
    int bannerFor = -1;
    int? workshopOf;

    /// For the shots: the workshop open at a drawer, a preset on the cloth.
    void StageWorkshop(string what)
    {
        panel = PanelKind.Camp; campMan = null; campChar = null; memorialOpen = false; campBannerOpen = true; note = "";
        bannerFor = what switch { "company" => C.Player.Companies[^1].Id, "taken" => -2, _ => -1 };
        workshopOf = null;
        int n = what switch { "layers" => 4, "shapes" => 0, "paint" => 9, "cloth" => 2, "hem" => 11, "finial" => 3, "presets" => 17, _ => 7 };
        foreach (var e in new[] { "wyvern", "standard", "troll", "crown" }) C.EarnBanner(e);
        C.Captain.Design = C.WithEarned(BannerPresets.All[n].Design);
        if (what == "taken")
            foreach (var p in C.S.Parties.Where(p => p.Kind == PartyKind.Lord && C.SideOf(p) >= 0).DistinctBy(p => C.SideOf(p)).Take(6))
                C.Captain.Standards.Add(new TakenStandard { From = p.Name, Field = "Harrow Ford", Day = 12, Palette = Style.PaletteOf(C.SideOf(p)), Design = C.ArmsOf(p).Design, Lord = C.CharacterOf(p)?.Id ?? -1 });
        workshop.Show(what switch { "shapes" => 1, "paint" => 2, "cloth" or "hem" or "finial" => 3, "presets" => 4, _ => 0 }, what switch { "hem" => 1, "finial" => 3, _ => 0 });
    }

    /// The standards you took from lords (BN7), each to keep or to send home.
    void TakenStandards(Rectangle r)
    {
        var list = C.Captain.Standards;
        for (int k = 0; k < C.Captain.StandardLostTo.Count; k++) // yours, in their hands
        {
            int f = C.Captain.StandardLostTo[k];
            int ly = r.Bottom - ui.U(24) * (k + 1);
            ui.TextFit($"THE {C.FactionNames[f].ToUpperInvariant()} HOLD A BANNER OF YOURS. BEAT THEM OR PAY.", r.X + ui.U(6), ly + ui.U(6), r.Width - ui.U(190), Style.Bad, 1);
            if (ui.Button(new Rectangle(r.Right - ui.U(170), ly, ui.U(164), ui.U(20)), $"BUY BACK {C.StandardPrice * 2}", C.S.Gold >= C.StandardPrice * 2)) { note = C.BuyBackBanner(f) ?? ""; break; }
        }
        if (list.Count == 0) { ui.TextC("NONE YET. FELL A LORD'S BANNER BEARER AND STAND OVER THE BANNER.", r.Center.X, r.Center.Y, Style.Dim, 1); return; }
        int cols = Math.Max(1, r.Width / ui.U(150)), i = 0;
        foreach (var s in list.ToList())
        {
            var b = new Rectangle(r.X + i % cols * ui.U(150), r.Y + ui.U(6) + i / cols * ui.U(190), ui.U(140), ui.U(180));
            if (b.Bottom > r.Bottom) break;
            i++;
            ui.Panel(b);
            ui.Banner(b.Center.X, b.Y + ui.U(10), ui.U(56), ui.U(88), Style.Sides[Math.Clamp(s.Palette, 0, Style.Sides.Length - 1)] with { Design = s.Design ?? BannerPresets.OfPalette(s.Palette) }, Ui.Now + i);
            ui.TextFitC(s.From.ToUpperInvariant(), b.Center.X, b.Y + ui.U(110), b.Width - ui.U(8), Kit.Gilt, 1);
            ui.TextFitC($"{s.Field.ToUpperInvariant()}, DAY {s.Day}", b.Center.X, b.Y + ui.U(124), b.Width - ui.U(8), Style.Dim, 1);
            bool home = C.S.Characters.Any(c => c.Id == s.Lord);
            int bw = (b.Width - ui.U(18)) / 2, by = b.Bottom - ui.U(44);
            void Deed(int col, int row, string label, bool may, Func<TakenStandard, string?> act)
            {
                if (ui.Button(new Rectangle(b.X + ui.U(6) + col * (bw + ui.U(6)), by + row * ui.U(20), bw, ui.U(18)), label, may)) note = act(s) ?? "";
            }
            bool liege = C.Captain.Contract >= 0 && s.Faction != C.Captain.Contract && C.RulerOf(C.Captain.Contract) is Character ruler && ruler != C.Me;
            Deed(0, 0, "SEND HOME", home, C.ReturnStandard);
            Deed(1, 0, $"SELL {C.StandardPrice}", home, C.RansomStandard);
            Deed(0, 1, "GIVE LIEGE", liege, C.GiveStandard);
            Deed(1, 1, "BURN", true, C.BurnStandard);
        }
    }
}

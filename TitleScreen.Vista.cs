using Microsoft.Xna.Framework;

namespace Ironfield;

/// The title's picture in 3D, drawn by the camp's renderer: a road winding up to a castle on its hill, a company marching in at
/// the gate for ever, its captain watching from the near rise, the painted sky (`SkyView`) behind. It follows the last save's
/// hour, winter, colours and mounts.
sealed partial class TitleScreen
{
    CampStage? vista;
    readonly CampWorld vistaWorld = new();
    readonly SkyView vistaSky = new();
    readonly List<Unit> vistaMen = new();
    /// A marcher: how far behind the head of the column, how far to the side of the road, and whether he bears a standard.
    readonly List<(Unit Man, float Back, float Side, bool Standard)> column = new();
    readonly List<Vector3> vistaSmoke = new();
    string vistaKey = "";
    (int HourQ, bool Winter, int Men, bool Mounted, string? Land, string? MenP, int Pal, uint Cloth) vistaTuple;
    bool hasVistaTuple;
    float vistaClock, vistaLast;
    bool vistaHot, vistaCold;
    static readonly string? envPeople = Environment.GetEnvironmentVariable("IRONFIELD_TITLE_PEOPLE");

    static TownKit KitFor(string people) => TownKit.Of(Architecture.Of(people).Build, Factions.PeopleOf(people)) ?? TownKit.Brevon;

    /// The road, from off the right edge down to the left and back up to the castle's gate.
    static readonly Vector2[] Road =
    {
        new(24, 5), new(15, 4), new(8, 1.5f), new(3, -2.5f), new(1.5f, -8), new(4, -13), new(9, -18), new(12.5f, -24), new(13, -29), new(13, -34),
    };
    float columnLoop = 92, columnHead = 46;

    static (Vector2 At, Vector2 Along) OnRoad(float d)
    {
        for (int i = 1; ; i++)
        {
            var step = Road[i] - Road[i - 1];
            float len = step.Length();
            if (d <= len || i == Road.Length - 1) return (Road[i - 1] + step / len * Math.Min(d, len), step / len);
            d -= len;
        }
    }

    static readonly float RoadLength = Enumerable.Range(1, Road.Length - 1).Sum(i => Vector2.Distance(Road[i - 1], Road[i]));

    bool VistaOn => host.Shading != null && host.MeshKit != null && host.Quality != Quality.Low;
    int VistaPixel => Math.Max(2, host.GraphicsDevice.Viewport.Height / 300);

    void PrepareVista()
    {
        if (!VistaOn) return;
        RefreshSaveCache();
        var save = cachedSave;
        var arms = cachedArms;
        ResolveSceneState(save);
        float hour = save == null && envHour == null ? 18.2f : sceneHour;
        vista ??= new CampStage(host.GraphicsDevice, host.Art, host.Shading, host.MeshKit, () => host.Quality, new Vector3(0, 5.2f, 22), new Vector3(0, 4.1f, -10), 0.64f);
        var vt = ((int)(hour * 4), sceneWinter, save?.Men ?? -1, save?.Mounted ?? true, save?.LandPeople, save?.MenPeople, save?.Palette ?? -1, arms.Cloth.PackedValue);
        if (!hasVistaTuple || vt != vistaTuple)
        {
            hasVistaTuple = true;
            vistaTuple = vt;
            string key = $"{vt.Item1}|{vt.Item2}|{vt.Item3}|{vt.Item4}|{vt.Item5}|{vt.Item6}|{vt.Item7}|{vt.Item8}";
            LayVista(save, hour, vistaKey = key);
        }
        float dt = Math.Clamp(time - vistaLast, 0, 0.1f);
        vistaLast = time;
        vistaClock = titleShots != null ? 3 : vistaClock + dt;
        March(dt, arms);
        VigilScene(dt);
        vista.ArmsOf = _ => arms;
        var gd = host.GraphicsDevice;
        vista.RenderCamp(gd.Viewport.Width, gd.Viewport.Height, vistaWorld, vistaMen, VistaPixel, false, dt, true);
    }

    bool Vista()
    {
        if (!VistaOn || vista?.Texture == null) return false;
        float hour = vistaWorld.Hour;
        var mood = hour is >= 20 or < 5 ? SkyMood.Night : hour >= 17 ? SkyMood.Dusk : hour < 8 ? SkyMood.Dawn : SkyMood.Day;
        int px = VistaPixel, horizon = (int)vista.Project(new Vector3(0, vista.EyeAt.Y, -400)).Y;
        var haze = Sky.Horizon;
        var brief = new SkyBrief((ui.W + px - 1) / px, Math.Max(8, (horizon + px - 1) / px), mood, sceneWinter, vistaHot,
            mood == SkyMood.Night && vistaCold, 11, new Color(haze.R & 0xfc, haze.G & 0xfc, haze.B & 0xfc), mood == SkyMood.Day ? 0.8f : 0.6f);
        vistaSky.Draw(ui, brief, px, vistaClock);
        ui.Sb.Draw(vista.Texture, new Rectangle(0, 0, ui.W, ui.H), Color.White);
        var grey = mood == SkyMood.Night ? new Color(116, 108, 138) : new Color(226, 214, 214);
        foreach (var from in vistaSmoke)
            for (int i = 0; i < 12; i++)
            {
                float k = (vistaClock * 0.07f + i / 12f + from.X * 0.13f + 5) % 1;
                var p = vista.Project(from + new Vector3(MathF.Sin(k * 5 + i) * 0.3f + k * k * 3, k * 6, 0));
                vistaSky.Smoke(ui, p, vista.PerMetre(from.Z) * (0.2f + k * 0.8f), i, px, grey * (0.45f * (1 - k) * Math.Min(1, k * 6)));
            }
        // Shade behind the name and the menu.
        ui.HGrad(new Rectangle(0, 0, (int)(ui.W * 0.5f), ui.H), Color.Black * (mood == SkyMood.Day ? 0.55f : 0.42f), Color.Black * 0f, 6);
        ui.Vignette(0.55f);
        return true;
    }

    void LayVista(SaveMeta? save, float hour, string key)
    {
        bool snow = sceneWinter, dark = CampStage.DarkAt(hour) > 0.5f;
        var w = vistaWorld;
        w.Pieces.Clear(); w.Fires.Clear(); w.Lanterns.Clear(); w.Banners.Clear(); w.Trodden.Clear(); w.Candles.Clear();
        vistaMen.Clear(); column.Clear(); vistaSmoke.Clear(); EndVigil();
        w.Key = "title|" + key; w.Seed = 5; w.Hour = hour; w.Flat = 42; w.Roll = 1.1f; w.Shade = 62; w.Reach = 2.6f; w.Moon = 1.5f;
        w.Mound = new Vector4(13, -42, 11, 4.2f);
        // The land and its castle are the kingdom's you stand in; the column is your own people's.
        string landOf = envPeople ?? save?.LandPeople ?? "azure", menOf = Factions.PeopleOf(envPeople ?? save?.MenPeople ?? "azure");
        TownKit land = KitFor(landOf), men = KitFor(menOf);
        vistaHot = Factions.PeopleOf(landOf) == "southern";
        vistaCold = snow || land == TownKit.Skar;
        (w.Grass, w.Earth, w.Hill) = snow ? (new Color(206, 214, 226), new Color(150, 138, 130), new Color(188, 200, 220))
            : land.Land ?? (new Color(86, 106, 54), new Color(146, 112, 76), new Color(58, 84, 56));
        if (vistaHot && snow) snow = vistaCold = false;
        string rider = Factions.Culture(menOf)?.NobleHorse is { Length: > 0 } r && Troops.Has(r) ? r : "tourney_squires";
        var arms = Colours;
        var leaf = snow ? new Color(120, 148, 140) : land.Leaf;
        var rng = new Random(9);
        void Put(string part, float x, float z, float yaw = 0, float scale = 1) =>
            w.Pieces.Add(new CampPiece(part, new Vector3(x, 0, z), yaw, scale, land.Canvas, arms.Cloth, leaf, land.Roof));
        void Lit(string part, float x, float z, float yaw, float scale)
        {
            Put(part, x, z, yaw, scale);
            if (!dark && hour < 17) return;
            Put(part + "_lit", x, z, yaw, scale);
            w.Lanterns.Add(new Vector3(x, CampStage.Height(x, z, w) + 1.6f, z + 3 * scale));
        }

        // The castle on its hill: keep behind, curtain wall and towers before it, the road in at the gate.
        Lit(land.Keep, 14, -45, -0.12f, 1.15f);
        if (land.Landmark != "") Lit(land.Landmark, 21.5f, -43, -0.4f, 0.8f);
        foreach (float x in new[] { 5.5f, 9.3f, 16.7f, 20.5f }) Put(land.Wall, x, -36);
        Put(land.Gate, 13, -36);
        Put(land.Tower, 3.5f, -36, 0, 1.05f); Put(land.Tower, 22.5f, -36, 0, 1.15f); Put(land.Tower, 6, -45, 0, 1.2f);
        if (dark) // braziers at the gate and the corners, so the walls are not lost in the night
            foreach (var (x, size) in new[] { (11f, 1.3f), (15f, 1.3f), (4.5f, 1.8f), (21.5f, 1.8f) })
            {
                Put("brazier", x, -33.8f);
                w.Fires.Add(new CampBlaze(new Vector3(x, CampStage.Height(x, -33.8f, w) + 1.02f, -33.8f), size, true));
            }
        // A hamlet under the walls.
        Lit(land.Cottage, -4, -22, 0.5f, 0.95f); Lit(land.Cottage, -9.5f, -27, 0.3f, 1); Lit(land.Barn, -3, -31, -0.2f, 0.9f);
        vistaSmoke.Add(new Vector3(-4, 3.4f, -22)); vistaSmoke.Add(new Vector3(-9.5f, 3.4f, -27));
        Put(land.Field, 20, -17, 0.5f); Put(land.Field, 22, -12, 0.5f); Put("wagon", 17, -9, -0.8f);

        // The road, trodden bare.
        for (float d = 0; d < RoadLength; d += 1.2f) w.Trodden.Add((OnRoad(d).At, 1.7f));

        // Woods: the far skyline, then clumps framing the picture; nothing on the road or the castle.
        bool Clear(float x, float z) => w.Trodden.All(t => Vector2.Distance(t.At, new Vector2(x, z)) > 2.6f) && !(x is > 1 and < 25 && z < -31 && z > -50);
        for (int i = 0; i < land.Woods * 12 / 5; i++)
        {
            float x = rng.NextSingle() * 120 - 60, z = -34 - rng.NextSingle() * 30;
            if (Clear(x, z)) Put(i % 3 == 0 ? land.Tree2 : land.Tree, x, z, rng.NextSingle() * 6, 1 + rng.NextSingle() * 0.8f);
        }
        foreach (var (cx, cz, n) in new[] { (-17f, -8f, 14), (-20f, -22f, 12), (23f, -3f, 9), (26f, -20f, 10), (-13f, 1f, 5) })
            for (int i = 0; i < n; i++)
            {
                float x = cx + rng.NextSingle() * 8 - 4, z = cz + rng.NextSingle() * 7 - 3.5f;
                if (Clear(x, z)) Put(i % 4 == 0 ? land.Tree2 : land.Tree, x, z, rng.NextSingle() * 6, (land == TownKit.Naryn ? 0.45f : 1) * (1 + rng.NextSingle() * 0.6f)); // gers are not trees: kept small close by
            }
        for (int i = 0; i < 420; i++)
        {
            float x = rng.NextSingle() * 44 - 22, z = rng.NextSingle() * 30 - 14;
            if (Clear(x, z)) Put("tuft", x, z, rng.NextSingle() * 6, 0.6f + rng.NextSingle() * 0.8f);
        }

        // The near rise: the captain in the saddle watching the column go by, a guard and the standard at their side, a fire.
        Unit Man(string troop, Vector2 at, float face, bool mounted)
        {
            var type = Troops.Get(troop).Clone();
            if (!mounted) type.Mount = null;
            int i = vistaMen.Count;
            var u = new Unit
            {
                Index = i, Type = type, Palette = save?.Palette ?? 0, Hp = type.MaxHp, Anim = Ease.Hash(i) * 2, Pos = at, EnemyDist = float.MaxValue, SoldierId = 71 + i * 13,
                Facing = face, ViewFacing = face, Heading = face, ViewHeading = face, Altitude = CampStage.Height(at.X, at.Y, w),
            };
            if (mounted) { u.Horse = type.Mount; u.HorseHp = type.Mount?.Hp ?? 0; }
            vistaMen.Add(u);
            return u;
        }
        bool mounted = save?.Mounted ?? true;
        var up = new Vector2(2, -9); // toward the road's far bend
        Man(rider, new Vector2(0.2f, 5.2f), MathF.Atan2(up.Y, up.X) + 0.45f, mounted);
        int near = int.TryParse(envMen, out int few) ? few : save?.Men ?? 60;
        if (near > 0) Man(men.Guard, new Vector2(-2.2f, 4.8f), -0.9f, false);
        w.Banners.Add((new Vector3(1.8f, 0, 4.4f), arms, 2));
        Put("logseat", -7.2f, 4.2f, -0.4f);
        w.Fires.Add(new CampBlaze(new Vector3(-5.7f, 0.1f, 4.9f), 0.8f, true));
        if (near > 1) Man(men.Levy, new Vector2(-7.3f, 4.8f), 0.2f, false);

        // The column is your army: a figure a man up to thirty, then one for every few, so five hundred fill the road. The two
        // by the captain count among them. Horse lead, foot follow, bows bring up the rear, in the save's own shares.
        int army = int.TryParse(envMen, out int em) ? em : save?.Men ?? 60;
        int figures = army <= 30 ? army : Math.Min(165, 30 + (army - 30) * 3 / 10);
        int counted = save == null ? 0 : save.Infantry + save.Archers + save.Cavalry + save.Mages;
        float horseShare = counted > 0 ? save!.Cavalry / (float)counted : 0.15f, bowShare = counted > 0 ? save!.Archers / (float)counted : 0.25f;
        int marching = Math.Max(0, figures - 2), horse = (int)MathF.Round(marching * horseShare), bows = (int)MathF.Round(marching * bowShare), foot = Math.Max(0, marching - horse - bows);
        float back = 0;
        void March(string troop, float behind, float side, bool rides, bool standard = false) =>
            column.Add((Man(troop, Road[0], MathHelper.Pi, rides), behind, side, standard));
        for (int i = 0; i < horse; i++)
        {
            March(rider, back + i % 2 * 0.5f, horse == 1 ? 0 : i % 2 == 0 ? -0.7f : 0.8f, true, i == 0);
            if (i % 2 == 1 || i == horse - 1) back += 2.5f;
        }
        int abreast = foot + bows > 60 ? 3 : 2;
        for (int i = 0; i < foot + bows; i++)
        {
            string troop = i >= foot ? men.Bow : i % 2 == 0 ? men.Foot : men.Levy;
            March(troop, back + i % abreast * 0.2f, (i % abreast - (abreast - 1) / 2f) * (abreast == 3 ? 0.95f : 1.3f), false, i % 24 == (horse > 0 ? 12 : 0));
            if (i % abreast == abreast - 1) back += 1.4f;
        }
        columnLoop = Math.Max(92, back + 10);
        columnHead = Math.Clamp(back + 20, 40, RoadLength - 2); // a long column already fills the road
    }

    /// Every marcher a step further up the road; past the gate they come round again from off the picture.
    void March(float dt, Heraldry arms)
    {
        const float pace = 1.15f;
        var w = vistaWorld;
        int fixedFlags = 1; // the one by the captain
        if (w.Banners.Count > fixedFlags) w.Banners.RemoveRange(fixedFlags, w.Banners.Count - fixedFlags);
        float road = RoadLength;
        foreach (var (u, behind, side, standard) in column)
        {
            float d = ((vistaClock * pace + columnHead - behind) % columnLoop + columnLoop) % columnLoop;
            var (at, along) = OnRoad(d);
            at += new Vector2(-along.Y, along.X) * side;
            if (d > road) at = new Vector2(0, 80); // inside the walls: waiting out of sight
            u.Pos = at;
            u.Speed = pace;
            u.Vel = along * pace;
            u.Facing = u.ViewFacing = u.Heading = u.ViewHeading = MathF.Atan2(along.Y, along.X);
            u.Anim += dt * Battle.StrideRate(pace, false);
            u.Altitude = CampStage.Height(at.X, at.Y, w);
            if (standard && d <= road)
            {
                var foot = at + new Vector2(-along.Y, along.X) * 0.35f;
                w.Banners.Add((new Vector3(foot.X, u.Altitude + (u.Horse != null ? 0.8f : 0), foot.Y), arms, behind));
            }
        }
    }
}

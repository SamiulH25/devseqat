using Microsoft.Xna.Framework;

namespace Ironfield;

/// MapScreen: a settlement as a 3D scene on the camp's renderer, models from tools/blender/town_models.py. Prototype: the
/// Skarlands' town and castle only, behind IRONFIELD_TOWN3D=1; every other place keeps its painted street (MapScreen.Street.cs).
partial class MapScreen
{
    static readonly bool town3D = Environment.GetEnvironmentVariable("IRONFIELD_TOWN3D") == "1";

    CampStage? townStage;
    CampWorld townWorld = new();
    readonly List<Unit> townMen = new();
    /// Each building's door-sign anchor: its foot-to-roof middle and half width, in metres.
    readonly List<(string Place, Vector3 At, float Half, float Tall)> townSigns = new();
    long townTick;

    bool Has3D(Settlement s) => town3D && s.Kind != SettlementKind.Village && LookOf(s, 12).Build == "log";

    void PrepareTown3D()
    {
        if (panel != PanelKind.Settlement || bare || at == null || !Has3D(at)) return;
        townStage ??= new CampStage(gd, art, shading, campKit, () => lifeQuality, new Vector3(0, 5.6f, 21f), new Vector3(0, 3.1f, -4f), 0.62f);
        long now = Environment.TickCount64;
        float dt = townTick == 0 ? 0 : Math.Min(0.1f, (now - townTick) / 1000f);
        townTick = now;
        int w = gd.Viewport.Width, h = gd.Viewport.Height;
        float hour = (float)(C.S.Hours % 24);
        var look = LookOf(at, hour);
        string key = $"town{at.Id}|{at.Kind}|{(int)(hour * 4)}|{look.Snow}|{at.Faction}";
        if (townWorld.Key != key) LayTown3D(at, look, hour, key);
        var arms = C.ArmsOver(at);
        townStage.ArmsOf = _ => arms;
        townStage.RenderCamp(w, h, townWorld, townMen, Math.Max(2, h / 300), false, dt, lifeQuality != Quality.Low);
        shadowValid = false;
    }

    /// The painted sky, the scene's texture, the smoke, and where each building can be clicked.
    void Street3D(Settlement s)
    {
        if (townStage?.Texture == null) { ui.Rect(new Rectangle(0, 0, ui.W, ui.H), Kit.IronDark); return; }
        float t = Ui.Instant ? 3.2f : Environment.TickCount64 / 1000f, hour = (float)(C.S.Hours % 24);
        var l = LookOf(s, hour);
        var c = ColoursOf(l);
        int horizon = (int)townStage.Project(new Vector3(0, 5.6f, -400)).Y;
        var sky = new Rectangle(0, 0, ui.W, horizon);
        ui.VGrad(sky, Sky.Zenith, Sky.Horizon, 2);
        ui.Rect(new Rectangle(0, horizon, ui.W, ui.H - horizon), Sky.Horizon);
        if (l.Night) { ui.Stars(new Rectangle(0, 0, ui.W, horizon * 2 / 3), t, 70); Orb(new Rectangle(0, horizon / 5, ui.W, horizon * 4 / 5), l, 0.62f); }
        else Clouds(sky, l, c, t, s.Id);
        ui.Sb.Draw(townStage.Texture, new Rectangle(0, 0, ui.W, ui.H), Color.White);
        TownSmoke(l, t);
        foreach (var (place, p, half, tall) in townSigns)
        {
            var top = townStage.Project(p + new Vector3(0, tall, 0));
            var foot = townStage.Project(p);
            float wide = townStage.PerMetre(p.Z) * half;
            Spot(place, new Rectangle((int)(foot.X - wide), (int)top.Y, (int)(wide * 2), (int)(foot.Y - top.Y)));
        }
    }

    readonly List<Vector3> townChimneys = new();

    void TownSmoke(TownLook l, float t)
    {
        var grey = l.Night ? new Color(116, 108, 128) : new Color(214, 210, 212);
        foreach (var from in townChimneys)
            for (int i = 0; i < 12; i++)
            {
                float k = (t * 0.08f + i / 12f + from.X * 0.13f + 5) % 1;
                var p = townStage!.Project(from + new Vector3(MathF.Sin(k * 5 + i) * 0.25f + k * k * 2.2f, k * 4.5f, 0));
                ui.Disc(p, townStage.PerMetre(from.Z) * (0.14f + k * 0.55f), grey * (0.28f * (1 - k) * Math.Min(1, k * 6)));
            }
    }

    void LayTown3D(Settlement s, TownLook l, float hour, string key)
    {
        bool snow = l.Snow, castle = s.Kind == SettlementKind.Castle, dark = CampStage.DarkAt(hour) > 0.5f;
        var w = townWorld = new CampWorld
        {
            Key = key, Seed = s.Id, Hour = hour, Flat = 34, Roll = 0, Shade = 60, Reach = 3.2f, Moon = 1.45f, Mound = new Vector4(0, castle ? -17 : -27, 9, castle ? 1.6f : 2.8f),
            Grass = snow ? new Color(206, 214, 226) : new Color(88, 108, 58),
            Earth = snow ? new Color(150, 138, 130) : new Color(118, 92, 66),
            Hill = snow ? new Color(188, 200, 220) : new Color(60, 88, 58),
        };
        townMen.Clear(); townSigns.Clear(); townChimneys.Clear();
        var pal = Style.PaletteOf(s.Faction);
        var cloth = Style.Sides[pal].Cloth;
        var canvas = new Color(206, 190, 160);
        var leaf = snow ? new Color(120, 148, 140) : new Color(60, 94, 52);
        var rng = new Random(s.Id * 41 + 3);
        void Put(string part, float x, float z, float yaw = 0, float scale = 1, float y = 0) =>
            w.Pieces.Add(new CampPiece(part, new Vector3(x, y, z), yaw, scale, canvas, cloth, leaf));
        // A building with its lit windows after dark, and the lamp light they throw out.
        void House(string part, float x, float z, float yaw, float scale = 1, float front = 2.6f)
        {
            Put(part, x, z, yaw, scale);
            if (!dark) return;
            Put(part + "_lit", x, z, yaw, scale);
            w.Lanterns.Add(new Vector3(x + MathF.Sin(yaw) * front * scale, 1.4f, z + MathF.Cos(yaw) * front * scale));
        }
        void Brazier(float x, float z, float size = 0.42f)
        {
            Put("brazier", x, z);
            w.Fires.Add(new CampBlaze(new Vector3(x, 1.02f, z), size, true));
        }
        void Trod(float x, float z, float r) => w.Trodden.Add((new Vector2(x, z), r));
        int index = 0;
        Unit Man(string troop, float x, float z, float face, bool bare = false, float up = 0)
        {
            var type = Troops.Get(troop).Clone();
            type.Mount = null;
            if (bare) type.Look = type.Look with { Head = "none", Shield = "none" };
            var u = Standing(type, pal, new Vector2(x, z), face, index++, s.Id * 31 + index * 7);
            u.BareHanded = bare; u.Altitude = up; u.SoldierId = s.Id * 97 + index;
            townMen.Add(u);
            return u;
        }
        void Folk(float x, float z, float face)
        {
            bool woman = rng.Next(2) == 0;
            var type = Troops.Get("clansmen").Clone();
            type.Mount = null;
            int seed = s.Id * 53 + index * 11, visage = Variety.Visage(s.Culture, seed);
            var feat = Variety.DeriveFeatures(seed, Variety.Parts(visage).Item3, woman, 20 + rng.Next(30));
            type.Look = new Look("none", rng.Next(3) == 0 ? "gambeson_fur" : "tunic", "cloth", "furboots", "skin", "none", "sword", false, false, false,
                Visage: visage, Features: Variety.PackFeatures(woman ? 1 + rng.Next(2) : feat.Cut, woman ? 0 : feat.Beard, feat.Eye, feat.Brow, feat.Nose, feat.Jaw, 0, woman), Gown: woman);
            var u = Standing(type, rng.Next(3) == 0 ? pal : 3, new Vector2(x, z), face, index++, seed);
            u.BareHanded = true; u.SoldierId = s.Id * 89 + index; u.RenderLook = type.Look; u.RenderLookFor = type;
            townMen.Add(u);
        }
        const float toYou = MathHelper.PiOver2, away = -MathHelper.PiOver2, right = 0, left = MathHelper.Pi;

        // The country behind, and the pines.
        for (int i = 0; i < 110; i++)
        {
            float x = rng.NextSingle() * 116 - 58, z = -36 - rng.NextSingle() * 22;
            if (MathF.Abs(x) < 8 && z > -42) continue;
            Put("pine", x, z, rng.NextSingle() * 6, 1.1f + rng.NextSingle() * 0.7f);
        }
        for (int i = 0; i < 110; i++)
        {
            float x = rng.NextSingle() * 30 - 15, z = rng.NextSingle() * 24 - 10;
            if (MathF.Abs(x) < (castle ? 8 : 3.5f)) continue;
            Put("tuft", x, z, rng.NextSingle() * 6, 0.6f + rng.NextSingle() * 0.5f);
        }

        if (castle)
        {
            // The yard seen from inside the gate: the jarl's hall on its knoll, the palisade round, towers in the corners.
            House("greathall", 0, -17, 0, 1.0f, 3.6f);
            townChimneys.Add(new Vector3(-1.8f, 8.2f, -17));
            for (float x = -14; x <= 14.1f; x += 4) Put("palisade", x, -26);
            for (float z = -24; z <= 10; z += 4) { Put("palisade", -16, z, MathHelper.PiOver2); if (z is < -6 or > -1) Put("palisade", 16, z, -MathHelper.PiOver2); }
            Put("gate", 16, -3.5f, -MathHelper.PiOver2);
            Put("watchtower", -14.5f, -22, 0.4f); Put("watchtower", 14.5f, -22, -0.4f);
            House("barracks", -11, -8, 0.85f, 1, 2.6f);
            House("house", 11.5f, -11, -0.8f, 1, 2.5f);
            Put("rack", -7.6f, -4.5f, 0.7f); Put("rack", -9.4f, -1, 1.1f);
            Put("anvil", 8.6f, -7.5f, -0.4f); Brazier(9.6f, -8.2f, 0.55f);
            Put("stores", 10.5f, -0.5f, -0.9f); Put("woodpile", -11, 2, 1.2f); Put("wagon", 11, 3.5f, -1.1f);
            Put("dummy", -6.2f, 0.5f, 0.3f); Put("dummy", -7.2f, 3.2f, 0.5f);
            Put("butt", 6.8f, -2.5f, -0.9f); Put("butt", 8.2f, 0.2f, -1.0f);
            Put("runestone", -4.6f, -9.5f, 0.3f);
            Brazier(-2.9f, -11.2f); Brazier(2.9f, -11.2f); Brazier(6.5f, 5, 0.5f);
            Trod(0, 0, 9); Trod(0, -9, 5); Trod(8, -6, 4); Trod(-8, -4, 4); Trod(11, -3.5f, 4); Trod(0, 9, 7);
            // Drill: two files facing each other, a master over them; archers at the butts; guards and sentries.
            for (int i = 0; i < 4; i++)
            {
                Man(i % 2 == 0 ? "clansmen" : "raiders", -2.6f, -4.2f + i * 1.7f, right);
                Man(i % 2 == 0 ? "raiders" : "clansmen", -1.0f, -4.2f + i * 1.7f, left);
            }
            Man("jarl_guard", 0.9f, -1.6f, left);
            Man("hearthguard", -5.1f, 0.6f, left); Man("hearthguard", -6.2f, 3.1f, left);
            Man("hunters", 3.6f, -2.2f, right - 0.05f); Man("rangers", 4.3f, 0.4f, right);
            Man("axemen", 7.6f, -7.2f, left, bare: true);
            Man("jarl_guard", -1.9f, -11.6f, toYou); Man("jarl_guard", 1.9f, -11.6f, toYou);
            Man("hearthguard", 14.2f, -1.4f, left); Man("hearthguard", 14.2f, -5.6f, left);
            Man("rangers", -14.5f, -22, toYou, up: 5.1f); Man("rangers", 14.5f, -22, toYou, up: 5.1f);
            townSigns.Add(("YARD", new Vector3(-11, 0, -7), 3, 4.6f));
            townSigns.Add(("KEEP", new Vector3(0, 1.6f, -14.4f), 4.5f, 7.6f));
        }
        else
        {
            // A street of boards running up to the hall: the barracks to the left, the mead hall to the right, the market between.
            for (float z = 18; z > -19; z -= 4) Put("planks", 0, z);
            House("barracks", -11, -4.5f, 0.7f, 1.05f);
            House("longhall", 10.2f, -4.8f, -0.62f, 1.0f, 3);
            townChimneys.Add(new Vector3(9, 4.8f, -5.6f));
            House("greathall", 0, -27, 0, 1.05f, 3.8f);
            townChimneys.Add(new Vector3(-1.8f, 9.6f, -27));
            foreach (var (x, z, yaw, k) in new[] { (-7.2f, -14f, 0.45f, 1f), (-13.5f, -12f, 0.6f, 0.92f), (7f, -15f, -0.45f, 0.95f), (13.8f, -13.5f, -0.6f, 1f), (-5.4f, -20f, 0.3f, 0.9f), (5.8f, -21f, -0.3f, 0.92f), (-12f, -21f, 0.35f, 1f), (12.4f, -22f, -0.35f, 0.95f) })
            {
                House("house", x, z, yaw, k, 2.4f);
                if (rng.Next(2) == 0) townChimneys.Add(new Vector3(x, 3.6f * k, z));
            }
            for (float x = -26; x <= 26.1f; x += 4) if (MathF.Abs(x) > 8) Put("palisade", x, -29, 0, 1.15f);
            Put("watchtower", -17.5f, -18, 0.4f); Put("watchtower", 18, -19, -0.4f);
            Put("stall_fish", -3.9f, -2.6f, 0.42f); Put("stall_furs", -3.4f, -9.2f, 0.28f); Put("stall_iron", 3.8f, -7.4f, -0.36f);
            Put("well", 3.4f, -0.2f, 0.5f);
            Put("runestone", -9.2f, 3.8f, 0.5f, 0.85f);
            Put("rack", -7.4f, -0.6f, 0.9f); Put("dummy", -8.6f, 2.4f, 0.6f); Put("anvil", 5.6f, -9.8f, -0.4f);
            Put("table", 7.4f, 1.0f, -0.6f); Put("logseat", 7.0f, 2.3f, -0.6f); Put("stores", 12.4f, 1.2f, -0.8f);
            Put("woodpile", -12.8f, 1.2f, 1.1f); Put("wagon", -11.5f, 5.5f, 0.9f); Put("sacks", 4.9f, -5.6f, 0.4f);
            Brazier(-2.1f, 3.4f); Brazier(5.2f, -2.4f); Brazier(-2.2f, -15.5f); Brazier(2.2f, -15.5f);
            Trod(0, 0, 6); Trod(0, -10, 6); Trod(0, -18, 5); Trod(-8, -1, 4); Trod(8, 0, 5); Trod(0, 8, 6);

            // The market: sellers behind their boards, buyers before them.
            Folk(-4.2f, -3.3f, toYou - 0.4f); Folk(-3.0f, -0.9f, away - 0.3f); Folk(-4.6f, -0.7f, away + 0.2f);
            Folk(-3.6f, -9.9f, toYou - 0.3f); Folk(-2.2f, -7.7f, away - 0.5f);
            Folk(4.1f, -8.1f, toYou + 0.4f); Folk(3.0f, -5.7f, away + 0.4f); Man("axemen", 5.6f, -9f, toYou, bare: true);
            // At the well, on the street, outside the mead hall.
            Folk(2.4f, 0.7f, right - 0.4f); Folk(4.3f, 0.9f, left + 0.6f);
            Folk(-0.7f, -5.2f, away); Folk(0.6f, -12.4f, toYou); Folk(1.2f, -12.8f, toYou + 0.2f); Folk(-0.3f, 5.4f, away);
            Folk(-1.2f, -18f, toYou); Folk(8.0f, 1.9f, left + 0.3f); Man("clansmen", 6.3f, 0.8f, right + 0.4f, bare: true); Man("raiders", 6.9f, -0.4f, toYou, bare: true);
            // The barracks and the watch.
            Man("hearthguard", -8.2f, -1.6f, toYou - 0.5f); Man("clansmen", -7.7f, 2.6f, left); Man("jarl_guard", -2.0f, -20.5f, toYou); Man("jarl_guard", 2.0f, -20.5f, toYou);
            Man("rangers", -17.5f, -18, toYou, up: 5.1f); Man("rangers", 18, -19, toYou, up: 5.1f);

            townSigns.Add(("BARRACKS", new Vector3(-11, 0, -2.8f), 2.8f, 4.5f));
            townSigns.Add(("MARKET", new Vector3(-3.9f, 0, -2.6f), 1.8f, 2.8f));
            townSigns.Add(("TAVERN", new Vector3(9.4f, 0, -2.6f), 4, 4.8f));
            townSigns.Add(("KEEP", new Vector3(0, 2.8f, -24), 3.5f, 7.5f));
        }
        var banners = castle ? new[] { new Vector3(-4.2f, 0, -12.5f), new Vector3(4.2f, 0, -12.5f) } : new[] { new Vector3(-3.2f, 0, -18f), new Vector3(3.2f, 0, -18f) };
        foreach (var b in banners) w.Banners.Add((b + new Vector3(0, w.Mound.W * 0.4f, 0), C.ArmsOver(s), b.X));
    }
}

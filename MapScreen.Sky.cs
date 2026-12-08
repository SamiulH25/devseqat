using Microsoft.Xna.Framework;

namespace Ironfield;

/// What the sky is over the 3D town and camp (`SkyView` draws it), and the chimney smoke.
sealed partial class MapScreen
{
    readonly SkyView skyView = new();

    /// The sky down to `horizon` (screen pixels), `px` screen pixels to each of its own.
    void PaintedSky(TownLook l, int horizon, int px, float t, int seed)
    {
        float hour = (float)(C.S.Hours % 24);
        var mood = l.Night ? SkyMood.Night : hour >= 17 ? SkyMood.Dusk : hour < 8 ? SkyMood.Dawn : SkyMood.Day;
        bool cold = l.Snow || l.Build == "log" || l.Country is "Taiga" or "Tundra";
        float sunAt = mood switch { SkyMood.Night => 0.62f, SkyMood.Dawn => 0.66f, SkyMood.Dusk => 0.37f, _ => 0.68f };
        var haze = Sky.Horizon;
        // The haze is rounded so a slowly turning hour does not repaint every frame.
        haze = new Color(haze.R & 0xfc, haze.G & 0xfc, haze.B & 0xfc);
        var b = new SkyBrief((ui.W + px - 1) / px, Math.Max(8, (horizon + px - 1) / px), mood, l.Snow, ColoursHot(l),
            mood == SkyMood.Night && cold, seed, haze, sunAt);
        skyView.Draw(ui, b, px, t);
    }

    static bool ColoursHot(TownLook l) => l.Country is "Badlands" or "Desert" or "Oasis" || l.Culture == "southern";

    void SmokePuff(Vector2 at, float radius, int which, int px, Color col) => skyView.Smoke(ui, at, radius, which, px, col);
}

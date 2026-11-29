using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace Ironfield;

/// MapScreen: the arrival (docs/pre-demo/FIRST_HOUR.md). A new campaign's map opens high over the realm and comes down to the
/// company on its road, bars top and bottom, with the place, who you are and what Alden thinks of the stores in the lower one. Any key or click ends it. Drawing only.
partial class MapScreen
{
    const float ArrivalFor = 8.5f, ArrivalHigh = 520, ArrivalTurn = 0.75f, ArrivalPitch = 1.2f;
    float arrival = -1, arriveZoom, arriveYaw, arrivePitch;
    public bool Arriving => arrival >= 0;

    public void BeginArrival()
    {
        if (!Settings.Current.Cinematics) return;
        arrival = 0;
        arriveZoom = zoom; arriveYaw = yaw; arrivePitch = pitch;
        focus = C.Player.Pos; follow = true;
        speed = 0;
        kb = pkb = Keyboard.GetState(); ms = pms = Mouse.GetState();
        pendingClick = false;
        ArrivalCamera();
    }

    /// A frame of the arrival; true while it has the camera.
    bool ArrivalStep(float dt)
    {
        if (arrival < 0) return false;
        arrival += dt;
        time += dt; // the world is alive under it though the clock stands
        bool press = arrival > 0.4f && (kb.GetPressedKeys().Any(k => !pkb.IsKeyDown(k)) || pendingClick);
        pendingClick = false;
        if (press || arrival >= ArrivalFor) { arrival = -1; zoom = arriveZoom; yaw = arriveYaw; pitch = arrivePitch; return true; }
        ArrivalCamera();
        return true;
    }

    /// Staged captures: hold the arrival at a time.
    public void ArriveAt(float t) { if (arrival < 0) BeginArrival(); arrival = t; ArrivalCamera(); }

    /// Staged captures: the street of the nearest town.
    public void OpenTownForShot()
    {
        at = C.S.Settlements.Where(s => s.Kind == SettlementKind.Town && !C.Refuses(s)).OrderBy(s => Vector2.DistanceSquared(s.Pos, C.Player.Pos)).First();
        C.Player.Pos = at.Pos; C.Player.Moving = false;
        tab = ""; note = ""; panel = PanelKind.Settlement;
    }

    void ArrivalCamera()
    {
        float k = Ease.InOut(arrival / ArrivalFor);
        zoom = ArrivalHigh * MathF.Pow(arriveZoom / ArrivalHigh, k); // an even fall to the eye
        yaw = arriveYaw + ArrivalTurn * (1 - k);
        pitch = MathHelper.Lerp(ArrivalPitch, arrivePitch, k);
        focus = C.Player.Pos;
    }

    /// The lines, in the order they come.
    string[] ArrivalLines()
    {
        var p = C.Player;
        var origin = Origins.Pasts.FirstOrDefault(o => o.Id == C.Captain.Origin);
        return new[]
        {
            C.Map.ProvinceAt(p.Pos).Name.ToUpperInvariant(),
            origin is { Line.Length: > 0 } ? origin.Line.ToUpperInvariant() : p.Name.ToUpperInvariant(),
            $"{p.Men} MEN TO LEAD, {C.S.Gold:N0} CROWNS, AND FOOD FOR {Math.Max(0, (int)p.Food)} DAYS.",
        };
    }

    void DrawArrival()
    {
        float black = 1 - Ease.InOut(arrival / 1f), open = 1 - Ease.InOut((arrival - ArrivalFor + 0.6f) / 0.6f);
        ui.Rect(new Rectangle(0, 0, ui.W, ui.H), Color.Black * black);
        int bar = (int)(ui.H * 0.115f * open);
        ui.Rect(new Rectangle(0, 0, ui.W, bar), Color.Black);
        ui.Rect(new Rectangle(0, ui.H - bar, ui.W, bar), Color.Black);
        var lines = ArrivalLines();
        float each = (ArrivalFor - 0.6f) / lines.Length;
        int i = Math.Clamp((int)(arrival / each), 0, lines.Length - 1);
        float t = arrival - i * each, a = MathF.Min(Ease.InOut((t - 0.25f) / 0.4f), Ease.InOut((each - t) / 0.35f));
        ui.TextFitC(lines[i], ui.W / 2f, ui.H - bar / 2f - ui.U(10), ui.W - ui.U(40), (i == 0 ? Kit.Gilt : Kit.Parchment) * a, 3);
        ui.TextR("ANY KEY: SKIP", ui.W - ui.U(14), bar / 2f - ui.U(4), Style.Dim * Math.Clamp(arrival - 1, 0, 1) * open, 1);
    }
}

namespace Ironfield;

/// ScreenHost: straight into a set piece from the command line (`--village`), with a captain made for it. Nothing is saved.
sealed partial class ScreenHost
{
    public static (string Id, string Birth)? SetPieceAsked;

    public void StartSetPiece(string id, string birth)
    {
        var born = Origins.Find(birth) ?? Origins.Find("yeoman")!;
        var making = new CaptainMaking { Birth = born.Id, Realm = Math.Max(0, Factions.All.ToList().FindIndex(f => f.Culture == born.People)) };
        var c = Campaign.New(7, making.Realm, making);
        battle.BeginSetPiece(c, id, ToTitle);
        mode = Mode.Battle;
    }

    // ---------- staged shots ----------

    static readonly string? setPieceShots = Environment.GetEnvironmentVariable("IRONFIELD_SETPIECE_SHOTS") is { Length: > 0 } s ? s : null;
    int pieceBeat = -1, pieceFrames;

    /// Debug: with --village and IRONFIELD_SETPIECE_SHOTS=dir, a frame of each beat and of the end, then quit. The captain is walked
    /// to whatever the beat asks, and the raiders of a beat are struck down once it has been seen.
    void SetPieceShots()
    {
        if (setPieceShots == null || battle.Piece is not { } f || pendingShot != null) return;
        int now = f.Over ? f.Def.Beats.Count : f.At;
        if (now != pieceBeat) { pieceBeat = now; pieceFrames = 0; }
        pieceFrames++;
        var b = battle.Battle;
        if (now == 1 && pieceFrames < 90) // stand off the burning house and look at it
        {
            var fire = f.Fires[0];
            for (int i = 0; i < 16; i++) // open ground with a clear view of it
            {
                var side = new Microsoft.Xna.Framework.Vector2(MathF.Cos(i * MathF.Tau / 16), MathF.Sin(i * MathF.Tau / 16));
                if (new[] { 8f, 11, 14, 17, 20 }.Any(d => b.Terrain.Blocked(fire + side * d, 2))) continue;
                b.Player.Pos = fire + side * 15;
                break;
            }
            battle.LookToward(fire);
        }
        if (pieceFrames == 90) pendingShot = $"village-{now + 1}";
        if (pieceFrames < 92) return;
        if (f.Over) { Exit(); return; }
        if (f.Marks.Any()) { var to = f.Marks.First().At; var d = to - b.Player.Pos; b.Player.Pos += d * MathF.Min(1, 0.25f / MathF.Max(0.01f, d.Length())); }
        if (f.Beat.Until.Beaten.Count > 0) foreach (var u in b.Units) if (u.Team == 1) u.Fled = true;
    }
}

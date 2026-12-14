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
        pieceCampaign = c;
        battle.BeginSetPiece(c, id, _ => ToTitle());
        mode = Mode.Battle;
    }

    /// The story fight the campaign waits on (Campaign/Opening.cs). Leaving it goes to the title; the save still asks for it.
    void PlayStoryFight(bool arriving = false)
    {
        battle.BeginSetPiece(campaign!, campaign!.StoryFight, piece =>
        {
            if (!piece.Won) { ToTitle(); return; }
            campaign!.FinishStoryFight(piece.Flags, piece.Fallen);
            Saves.Save(campaign.S, SaveKind.Auto);
            mode = Mode.Map;
            if (arriving) map.BeginArrival();
        });
        mode = Mode.Battle;
    }

    // ---------- staged shots ----------

    static readonly string? setPieceShots = Environment.GetEnvironmentVariable("IRONFIELD_SETPIECE_SHOTS") is { Length: > 0 } s ? s : null;
    string pieceStage = "";
    int pieceFrames;
    Campaign? pieceCampaign;

    /// Debug: with --village and IRONFIELD_SETPIECE_SHOTS=dir, a frame of each cutscene shot, prompt and beat and of the end, then
    /// quit. The captain is walked to whatever the beat asks, and the raiders of a beat are struck down once it has been seen.
    void SetPieceShots()
    {
        if (setPieceShots == null || pendingShot != null) return;
        if (mode == Mode.Map) { StorySceneShots(); return; }
        if (battle.Piece is not { } f) return;
        int now = f.Over ? f.Def.Beats.Count : f.At;
        string stage = f.Shot != null && !f.Over ? $"{now + 1}-cut{f.ShotIndex + 1}" : $"{now + 1}";
        if (stage != pieceStage) { pieceStage = stage; pieceFrames = 0; }
        pieceFrames++;
        var b = battle.Battle;
        if (f.Shot != null && !f.Over)
        {
            if (pieceFrames == 60) pendingShot = $"village-{stage}";
            return;
        }
        if (!f.Over && pieceFrames == 30) pendingShot = $"village-{stage}-ask";
        if (pieceFrames < 200 && !f.Over) return;
        if (pieceFrames == 200) pendingShot = $"village-{stage}";
        if (pieceFrames < 202) return;
        if (f.Over) // on to the story that follows (Campaign/Opening.cs)
        {
            campaign = pieceCampaign!;
            campaign.StartOpening();
            campaign.FinishStoryFight(f.Flags, f.Fallen);
            campaign.S.Hours = MorningStart;
            map.Open(campaign);
            mode = Mode.Map;
            pieceFrames = 0;
            return;
        }
        if (f.Marks.Any()) { var to = f.Marks.First().At; var d = to - b.Player.Pos; b.Player.Pos += d * MathF.Min(1, 0.25f / MathF.Max(0.01f, d.Length())); }
        if (f.Beat.Until.Beaten.Count > 0) foreach (var u in b.Units) if (u.Team == 1) u.Fled = true;
    }

    /// The same run's end: each story scene after the fight, answered with its first choice, then the map with its first task.
    void StorySceneShots()
    {
        var c = campaign!;
        string name = c.S.Event?.Id ?? "story-road";
        pieceFrames++;
        if (pieceFrames == 2 && c.S.Event != null) map.Stage("event");
        if (pieceFrames == 90) pendingShot = $"village-{name}";
        if (pieceFrames < 92) return;
        if (c.S.Event == null) { Exit(); return; }
        c.Choose(0);
        c.EventOutcome = null;
        c.StoryTick();
        if (c.S.Event == null) c.StoryTick();
        map.Stage("");
        pieceFrames = 0;
    }
}

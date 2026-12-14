using Microsoft.Xna.Framework;

namespace Ironfield;

/// ScreenHost: how the game opens (docs/pre-demo/FIRST_HOUR.md): the film at every launch, the title's entrance, a new
/// campaign's first fight and its arrival on the map, and the staged shots of them.
sealed partial class ScreenHost
{
    bool newCampaign;
    /// The hour a campaign begins at on screen (the sim starts at midnight; headless runs keep that).
    const float MorningStart = 8;
    public bool AtTitle => mode == Mode.Title;
    /// Hidden until the opening film is ready; flip to true to re-enable launch and the Settings button.
    public static readonly bool OpeningFilmEnabled = false;

    /// The first screen: the maker's mark, the opening film, then the title coming in.
    void Boot()
    {
        if (Settings.Current.Cinematics) title.BeginMaker(OpenGame);
        else OpenGame();
    }

    void OpenGame()
    {
        if (OpeningFilmEnabled && Settings.Current.Cinematics) PlayFilm();
        else title.BeginIntro(true);
    }

    public void PlayFilm()
    {
        plateName = "";
        battle.BeginOpeningFilm(() => { mode = Mode.Title; title.BeginIntro(true); });
        mode = Mode.Battle;
    }

    void ToTitle() { mode = Mode.Title; title.BeginIntro(false); }

    /// A new campaign's map is ready: a new player fights first, then everyone rides in.
    void OpenNewCampaign()
    {
        newCampaign = false;
        if (campaign!.StoryFight.Length > 0) { Saves.Save(campaign.S, SaveKind.Auto); PlayStoryFight(arriving: true); return; }
        if (!campaign!.TutorialActive) { map.BeginArrival(); return; }
        Saves.Save(campaign.S, SaveKind.Auto);
        plateName = "";
        battle.BeginFirstFight(campaign, won =>
        {
            if (won) campaign!.FirstFightWon();
            mode = Mode.Map;
            map.BeginArrival();
        });
        mode = Mode.Battle;
    }

    // ---------- staged shots ----------

    /// Debug: with IRONFIELD_OPENING_ONLY=1 a campaign shots run saves only the opening: a frame of each shot of the film, each lesson
    /// of the first fight played by a script, the arrival and the map's steps (`opening-*.png`).
    static readonly bool openingOnly = Environment.GetEnvironmentVariable("IRONFIELD_OPENING_ONLY") == "1";
    int openStage, openSeen = -1, openLate = -1;
    FirstFight.Step? openLesson;
    float openAt;

    void OpeningShots()
    {
        if (pendingShot != null) return;
        switch (openStage)
        {
            case 0:
                battle.BeginOpeningFilm(() => openStage = 1);
                mode = Mode.Battle;
                openStage = -1;
                break;
            case -1:
            case -2:
                var (shot, t) = battle.FilmPlace;
                if (shot != openSeen && t > MathF.Min(2, battle.FilmLength * 0.5f)) { openSeen = shot; pendingShot = $"opening-{(openStage == -1 ? "film" : "fight")}-{shot + 1}"; }
                else if (openStage == -1 && pendingShot == null && t > MathF.Min(4.2f, battle.FilmLength * 0.9f) && openLate != shot) { openLate = shot; pendingShot = $"opening-film-{shot + 1}-late"; }
                if (openStage == -2 && !battle.Filming) openStage = 2;
                break;
            case 1:
                campaign!.BeginTutorial();
                openSeen = -1;
                battle.BeginFirstFight(campaign, _ => openStage = 3);
                openStage = -2;
                break;
            case 2:
                if (battle.Lesson is not { } f) { openStage = 3; break; }
                if (f.At != openLesson) { openLesson = f.At; openAt = battle.Battle.Time; openSeen = 0; }
                float into = battle.Battle.Time - openAt;
                if (openSeen == 0) battle.StandForLesson();
                if (openSeen == 0 && into > 2.4f) { openSeen = 1; pendingShot = $"opening-lesson-{(int)f.At + 1}-{f.At.ToString().ToLowerInvariant()}"; break; }
                if (openSeen == 1) { battle.PlayLesson(); if (f.DoneAt >= 0) openSeen = 2; }
                if (openSeen == 2 && into > 3 && f.At == FirstFight.Step.Walk) { openSeen = 3; pendingShot = "opening-lesson-tick"; }
                if (into > 90) { Console.WriteLine($"opening: lesson {f.At} was not met"); Exit(); }
                break;
            case 3:
                mode = Mode.Map;
                map.BeginArrival();
                openStage = 4; openAt = 0; shotFrames = 0;
                break;
            case 4:
                map.ArriveAt(openAt = shotFrames < 30 ? 1.2f : shotFrames < 60 ? 4.2f : 7.2f);
                if (shotFrames is 25 or 55 or 85) pendingShot = $"opening-arrival-{shotFrames / 30 + 1}";
                if (shotFrames > 86) { map.ArriveAt(99); openStage = 5; openSeen = 10; Tips.Dismiss(); shotFrames = 0; }
                break;
            case 5:
                if (shotFrames < 20) break;
                shotFrames = 0;
                switch (openSeen++)
                {
                    case 10: pendingShot = "opening-map-march"; break;
                    case 11: campaign!.S.TutorialStep = 1; map.OpenTownForShot(); break;
                    case 12: pendingShot = "opening-map-town"; break;
                    case 13: campaign!.S.TutorialStep = 4; break;
                    case 14: pendingShot = "opening-map-contract"; break;
                    default: Exit(); break;
                }
                break;
        }
    }
}

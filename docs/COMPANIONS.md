# Companions: who they are, talking to them, the work they do, the stone

Built 2026-12-01. Combat side (callings, talents, abilities, sworn brothers, students) is older: `Campaign/Callings.cs`, `Campaign/Bonds.cs`.

## Who a companion is (`Campaign/Personality.cs`)
Given by `EnsurePersonalities` (from `RefreshHeroes`) the first time he is seen; old saves get it on load. No dice: it follows from his id, traits, calling and the nature he had in the ranks.
- **Manner** (8): how he speaks. Two in one household seldom share one.
- **Loves / Loathes** (of 8 tastes): feasts, sieges, the road, towns, winter, riches, graves, battle. `TastesReact` (deeds) and `TasteToday` (daily) move his spirits. Told you once you know him.
- **Spirits** -10..10: settle 8% a day; moved by tastes, wins, losses, hunger, wages, quarrels, deaths. At 5+ his company's cohesion creeps up to 15; at -6 it frays. Also weigh on errands.
- **Bond** 0-100 with you: stranger, known (15), trusted (35), true friend (65). Grows by asking (once in 4 days a topic), answers, battles and errands. Opens topics, chapters, errands and keeping a fief; a trusted companion leaves at -45, a friend at -60 (`LeaveAt`), others at -30.
- **Ambition** (6): land, command, mastery, home, knighthood, wealth. Told at trust. `CannotFulfil` says what is missing, `Fulfil` (Errands.cs) gives it.

## Talk (`Campaign/CompanionTalk.cs`, `Data/dialogue/companions.json`)
- **Asking:** `TopicsForCompanion`; `lines` by topic, manner and `when`. COUNSEL is written in code by role and always true (`Counsel`).
- **A word:** `WantsWord(k, trigger, on)` sets `Character.Word`; he is marked in the camp and the household, and the log says so. One at a time, with a rest per trigger (`WordRest`). `HearCompanion` plays the scene on the parley engine (`DialogueRun`); `AnswerCompanion` applies an answer's `do` (`TalkVerbs`), `EndWord` closes it. Putting it off before answering keeps it.
- **Triggers:** first, won, lost, wounded, brother_fell, fell, quarrel, hungry, unpaid, low, fraying, leaving, student, named, friend, rob, sell_prisoners, flame, want, ready, chapter.
- **His past:** three chapters per calling (known; trusted; when his story's three wins are won). The second asks you a question; the answer (`Character.Vow`: mercy or blood) changes how the third ends (nodes `open_mercy` / `open_blood`).
- Add a line or scene: edit the JSON; `--selftest CompanionsTalk` checks topics, manners, verbs, lengths and dead ends and plays every answer. A new trigger goes in `WordTriggers` and something must call `WantsWord`. Write lines without he/she about the speaker: companions may be women ({he}, {his}, {him} exist).

## Work (`Campaign/Errands.cs`)
- **Errands** (`ErrandList`): scout, stores, herbs, drill yard, debts (by role), and for anyone: recruit in a village, carry word to a lord, go home a while. `AwayUntil` makes him unfit (`Fit`); every "is he able" check goes through `Fit`.
- **Keeping a fief:** `Keep` / `Recall` (`Character.PostAt`): unrest down, prosperity up, out of the field. A lost fief sends him back.
- **Ambitions met:** vassal (land), +2 command, a school (XP to his company), home with honour (`Kind == "home"`; that village offers a quarter more of its recruits), knighted, or a 500 crown share.

## The stone (`Campaign/Memorial.cs`, `MapScreen.Memorial.cs`)
In the camp, at the right of the fires (or MEMORIAL on the bar). Companions who fell and those who went home; sergeants and men of the banner are named below. A companion who left in anger is not on it. You may cut words (once) and pour a drink (10 crowns, once in 20 days: cohesion +1 for every company, spirits and bond for those who knew him). Fields: `Character.DiedDay/DiedAt/DiedFoe/Lost/Epitaph/Honoured`, set by `Remembered` in `HeroFell`. A companion lost before this was built shows without a place or day.

## Fixed with it
- A sergeant risen from the ranks keeps his place on the roll and in the ranks (`CompanyRecord.Sergeant` is his id; `OfficerMan` reads the roll). He fights as himself from the rear, does not count against the roll's limit, and his death in battle empties the post. Old saves: `SergeantsRejoin`. The old 25% roll for a sergeant's death now only applies to a sergeant who is not a named man.
- Two men named in the same battle may become brothers (`NamedToday`, even odds on the roll's dice).
- Your own order's knights are `OwnOrder.Knights`; `Soldier.Knight` only says a man was knighted.
- A man who brought down a leader is named before one with more kills.
- One recruit in four is nine years older when named, so the pension age is reached in play.
- Talents differ by level for each calling.
- `Pilot.Worth` crashed on horse gear with no mount; the pilot's distances scale with `Map.Spread`.

Tests: `CompanionsTalk`, `CompanionsHaveReasons`, `CompanionsServe`, `CampMemorial`, `SergeantKeepsPlace`. Shots (`IRONFIELD_CAMP_ONLY=1`): `campaign-companions[-night].png`, `campaign-companion[-word|-work].png`, `campaign-memorial[-words].png`.

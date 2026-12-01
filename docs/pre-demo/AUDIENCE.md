# Audience: talking to lords (built 2026-12-01)

Every talk (lord, kin, knight, prisoner, parley) is one full-screen scene, and a lord is worth talking to because he can owe you.

## Favours (`Campaign/Favours.cs`)
- `Character.Favour` is -3..3: above 0 he owes you, below 0 you owe him. Earned by work done for him (1), a battle won beside him
  (1 in ten days), his want met (1, or 2 with a promise), his coffers filled, a prisoner freed (2).
- Spent on: his party riding with you (7 days), a company lent (14 days), a council vote, safe passage (10 days), a word with his
  king, esquires, horses. At regard 25 he gives one on trust, and you owe it.
- A debt unpaid for 25 days sours. Lent men who do not come home (dead, or kept in your ranks) cost 15 regard and a favour.
- Loans: 400 crowns, 460 back in 30 days. Parole: half the ransom, and 20 days without a fight (`Sworn`).
- A want can be promised (`deal`, 40 days). Promising land or the marshal's staff means you stand aside and back him in the vote.
- Lords with nothing pressing keep their halls (`KeepsHall`). `news`, `walls` and `hearts` mark a place (`TalkMark`, SHOW ME ON THE MAP).

## The conversation (`Campaign/Audience.cs`)
`Replies(ch, menu)` gives spoken lines in small menus; `Speak(ch, reply)` says one and lists what changed. `CourtScene` opens a
hall talk with a "lord" scene of Data/dialogue/parley.json, at most every ten days.

## The screen
- `MapScreen.Talk.cs`: the flow, the panel (portrait, regard, seals, words, replies on 1-9, change chips), the hall's own view.
- `MapScreen.Audience.Hall.cs`: the people as battle puppets dressed as their portraits (`Courtier`, `Unit.BareHanded`), fires,
  light, dust; the field talk (`FieldTalkLayout`).
- `HallPainter.cs`: the room, ray cast once a pixel through the people's own camera (`CampStage.RayAt`), by people and hour.
- Shots: `IRONFIELD_TALK_ONLY=1` with `IRONFIELD_CAMPAIGN_SHOTS`. Tests: `AudienceFavours`, `TalkBondsWants`.

## Gotchas
- Prose is wider than capitals at some scales: wrap it with `MapScreen.Prose`, not `ui.Wrap`.
- A puppet's man-to-man variety overrides its `Look`: a courtier sets `RenderLook` to keep the portrait's face.

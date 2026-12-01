# The peerage: noble titles

Built 2026-12-01. `Campaign/Peerage.cs`, `MapScreen.Peerage.cs` (R, THE PEERAGE), test `PeerageLadder`, shots `campaign-career.png`, `campaign-peerage.png` (`IRONFIELD_CAMP_ONLY=1`).

The ladder: Free Company, Sworn Sword, then the titles Knight (the oath), Baron, Count, Duke, Crown. Marshal is an office a count or duke may hold, not a step. Each people has its own words (`PeerWords`), a man's and a woman's, after docs/LORE.md.

| Title | Seats | Renown | Ruler's regard | Crowns | Opens |
|---|---|---|---|---|---|
| Knight | 0 | 150 | +10 | - | hold land, a vote, the guard |
| Baron | 1 | 250 | +10 | 300 | knight companions (150 crowns), veterans knighted at half cost, the levy, tax +10%, 5 men (x army scale) |
| Count | 2 | 480 | +15 | 800 | raise vassals, move for war, stand for marshal, hold court, rebel, tax +20%, 10 men, 1 more vote |
| Duke | 4, a town | 900 | +25 | 2000 | call banners, make vassals counts (500 crowns), tax +30%, 20 men, 2 more votes |
| Crown | found a realm | | | | all of these, and vassals up to duke |

- **Yours** (`Captain.Peerage`, `MyPeer`): granted by `SeekTitle`, kept if land is lost, dormant while unsworn. Sworn to another realm you are received one step lower, a baron at most.
- **`Rank` still gates the older code:** `Rank.Lord` is now "count or higher" (it was 2 fiefs and 480 renown, read live); a baron is `Rank.Vassal`. Show `RankTitle(rank)`, not `RankName`. Gear rank 3 reads FOR A COUNT.
- **Lords** (`Character.Peerage`, `PeerOf`): most seats start as crown land, so `SeedPeers` deals titles by house prestige, once. Later a lord with more seats (1 baron, 2 count, 4 duke) rises a step a week; heirs inherit. Lords use votes only, not the powers.
- **Powers:** levy (14 days, near your land, unrest +3 a village), court (20 days, unrest -25, prosperity +5), banners (14 days, 3 lords beneath you who do not dislike you).
- **Companions:** `Dub` needs baron and a bond of 15 (or that it is their told ambition), gives +1 command, once (`Character.Knighted`). A companion given land is a baron.
- **Old saves:** `EnsurePeers` gives a sworn captain the title earned, and one who was a lord at least count. Not stored twice: titles of lords are seeded only if no lord has one.

# Families and the family tree

Code: `Campaign/Family.cs`, `Campaign/Houses.cs` (lords' houses), `Campaign/YourHouse.cs` (heirs), `MapScreen.Family.cs`.
Test: `--selftest FamilyAtStart`. Shots: `family`, `family-lord` (`IRONFIELD_CAMP_ONLY=1`).

## The captain's family
Made only for a captain from the creator (`Campaign.New` with `making`), from the birth in `Data/origins.json`:
`kin` = who walks out with you (`younger`, `older`, `cousin`, `foster`), `noble` = born to a house.

- Dead grandparents (father's side), living parents, an uncle's household, a brother or sister at home.
- The relative is your first companion (in your first company), can fall like any companion, never walks out on you,
  and is your heir until you have children. They are `CaptainState.Relative`; a foster sibling has `Character.Fostered`.
- A common family is a `House` with `Common` set: untitled, no seat, no realm (so no lord is raised from it). A barony
  makes it a named house (`RaiseFamily`, through `EnsureMyHouse`). `House.Home` is the village it comes from.
- Grown unwed kin marry spouses from outside (`FamilyMarries`), so the family keeps having children.
- Dice: none of the campaign streams; every draw is mixed from the seed and the birth.

## Lords
Each lord's house now has a dead father (`LateFather`), so brothers and sisters are linked and the tree has a root.

## The tree
LORDS screen: FAMILY TREE on your household, FAMILY on a lord's sheet. Last four generations; names by `KinWord`.

## Limits
- Portraits paint children with adult faces.
- Saves from before this have no family for the captain.
- The cloister birth gives a cousin although its text says a basket on the step.

# Open-Source Audio Credits (All CC0 1.0 Public Domain)

All external audio assets used in Ironfield's SFX, ambient beds, and offline orchestral sample rendering are **CC0 1.0 Universal (Public Domain)**:

- **VSCO 2 Community Edition** and **Versilian Community Sample Library (VCSL)** — Versilian Studios, CC0. Single-note recordings packed into `instruments.bank` as the speech voices (`say_*`) by `tools/build_bank.py`.
- **VSCO 2 Community Edition (SFZ)** — Versilian Studios (`sgossner/VSCO-2-CE`), CC0. Used offline by `tools/sfz_engine.py` to render orchestral & folk music, war horns, rite drums, omen drones, and aura swells.
- **Medieval Sound Effects - Weapon Impacts** — OpenGameArt, CC0. 192 kHz real steel-on-steel, mace-on-blade, and blade-on-haft impacts.
- **80 CC0 RPG SFX / 100 CC0 Metal & Wood SFX / 75 CC0 Breaking-Falling-Hit SFX / 40 CC0 Water-Splash-Slime SFX / 80 CC0 Creature SFX / 100 CC0 SFX #2** — rubberduck (OpenGameArt), CC0. Metal/wood hits, breaking timber/stone/glass, hammers, chains, water/slime, creatures, fire/spells, thunder.
- **Grunts of Male Death and Pain** & **Hurt Sound Effects** — OpenGameArt, CC0. Real human vocal combat pain & death grunts.
- **Crowd Shouting/Speaking Ambience** & **Applause in a Large Hall** — OpenGameArt, CC0. Battle din, distant roar, shouts, cheers, town & tavern crowd layers.
- **Battle Sound Effects** — ArtisticDude (OpenGameArt), CC0. Bow release and weapon swishes.
- **Swishes Sound Pack** — OpenGameArt, CC0. Arrow volleys, javelins, slings, and weapon swings.
- **Deep Bone Crack/Break SFX** & **SkeletonSFXShortPack** — OpenGameArt, CC0. Bone impacts, skeleton collapse, and cleave crunch layers.
- **Dog Snarl Grunt Grumble** — OpenGameArt, CC0. Canine/wolf snarls and growls.
- **Fireplace Sound Loop / Ambient Bird Sounds / Crickets Ambient Noise / Sea and River Wave Sounds (Vistula) / Rain + Long Thunder** — OpenGameArt, CC0. Hearth fire, woodland birds, crickets, river/surf, and thunder.
- **RPG Sound Pack** — ArtisticDude (OpenGameArt), CC0. Sword unsheathe, chainmail/armour, coins, metal ringing, UI.
- **50 RPG Sound Effects** — Kenney.nl (OpenGameArt), CC0. Parchment/book flips, footsteps, leather/cloth, knife slices, coins, creaks.
- **20 Sword Sound Effects (Attacks and Clashes)** — StarNinjas (OpenGameArt), CC0. Sword slashes and blade cuts.
- **37 Hits/Punches** — Independent.nu (OpenGameArt), CC0. Low-end impact thud layers.
- **Rain, Wind, and Horse Trotting Ambience** — OpenGameArt, CC0 (`amb-rain-loop-1`, `mild-wind-background-noise`, `horse-trotting`).

## Battle ambience pass (`tools/build_battle_audio.py`)

Beds `Host`, `FarBattle`, `Din`, `Wind` and the `Clash` cues are built from these CC0 recordings (OpenGameArt):

- **Fantasy Weapons and Apparel SFX Library** — Jan Schupke, CC0. Sword clashes, buckles, quivers, sheaths, boots.
- **Crowd Shouting/Speaking Ambience** — OpenGameArt, CC0. The army's murmur and the far roar.
- **Amb Outside 1** — OpenGameArt, CC0. Open-air room tone.
- **Windy Ambient Noise** — OpenGameArt, CC0. Wind.

## Sonniss GDC 2024 pass (`tools/build_sonniss_audio.py`)

The cues `SlashHeavy`, `SlashLight`, `KillCleave`, `BluntFlesh`, `BluntPlate`, `MailHit`, `BlockMetal`, `ParrySteel`,
`Squelch`, `BoneHit`, `BashThud` and the beds `Birds`, `Forest`, `Crickets`, `Rain`, `River` are built from the
**Sonniss GDC 2024 Game Audio Bundle** (royalty-free for use in games, no attribution required; the raw files may
not be redistributed, so they are not in this repository). Packs used:

- Justsoundeffects: Melee Weapons, Gore Mini Pack, Forest Ambiences, Forests of Norway
- Pole Position: The Metal Hit Sweeteners Library, Wind In Trees, Winter Forest Stream
- Systematic Sound: General Ambience Series (Rural Countryside 01, Nightscapes 01)

# Suit Tailor

A Lethal Company mod for designing your own suit. It adds a **Suits** tab to MoreCompany's cosmetics screen, in the main menu and in game.

## What you can do

- **Colour each part of the suit**: shirt, pants (or keep them matching the shirt), straps, helmet, backpack and visor. Pick colours with a colour square and hue bar, or type a hex code.
- **Add a pattern to any part**: vertical, horizontal, diagonal-left or diagonal-right stripes, or a checkerboard, each in two colours. A slider sets the stripe size. The backpack can also be two-tone, with light parts in one colour and dark parts in another.
- **Tint the visor** with any colour, as strong or as faint as you like.
- **Save designs.** They're stored next to the game's own saves, so they stay across save files, mod profiles and reinstalls.
- **Share designs with a code.** *Copy code* puts something like `ST1-AQEc...` on your clipboard. A friend clicks *Paste code* and the suit lands in their list.
- **Start from 164 presets**, one for each Company R&D robot paint job. Presets live in their own folder, apart from your suits. Use *Save copy* to change one.

## Wearing it

There is one new suit on the ship's rack, the **Tailored Suit**. Whoever puts it on is drawn in their own design: the one they chose with *Wear this suit*. Everyone with the mod sees everyone's design. Designs also show on dead bodies and on Masked that copy a player.

Players without the mod see the Tailored Suit as the plain orange suit.

## Requirements

- [MoreCompany](https://thunderstore.io/c/lethal-company/p/notnotnotswipez/MoreCompany/): the designer lives in its cosmetics screen.
- Works alongside More Suits and TooManySuits.

## How it works

The suit is painted onto the game's own suit texture. `tools/bake_regions.py` reads the player model from your game install and works out which part of the texture is shirt, pants, straps, helmet, backpack or visor. It also records where each texel sits on the body, so stripes run straight around the suit. The result is `src/SuitTailor/Resources/regions.bin`. Folds and shading are kept from the original; gloves and boots stay as they are.

## Testing

Tested on Lethal Company v81, on one Windows PC, with **one player** only. **Multiplayer hasn't been tested.** Suit Tailor has no automated test of its own: 0.1.0 and 0.2.0 were tried by hand in game, and 0.2.1's interface for other mods (`SuitTailor.Api`) was checked by [Crew Expendable](https://github.com/9-7-8/LC_CrewExpendable)'s automated in-game self-test.

### How a test run works

1. **By hand (0.1.0 and 0.2.0, before each release):** start the game from a small mod profile with MoreCompany, open MoreCompany's cosmetics screen on the main menu, use the Suits tab (make and edit suits, flick through presets), then host a game alone and put on the Tailored Suit from the ship's rack. Anything wrong was fixed and tried again.
2. **Through Crew Expendable's self-test (0.2.1):** its `tools/selftest.sh` starts the game with a test profile, hosts a LAN game alone on a throwaway save, lands on a moon, places bodies, runs scripted checks and quits, writing a pass/fail list to a file in the profile. With Suit Tailor installed, it checks that Suit Tailor's presets can be read through `SuitTailor.Api` (more than 100 of them), that some bodies wear a Suit Tailor design and some don't, and that every body given a design is really painted with it.

### Runs

| Date | Version | Mods installed | What was checked | Result |
|---|---|---|---|---|
| 2026-11-27 | 0.1.0 (before release) | Small profile with MoreCompany | Suits tab, designing, presets, wearing the suit on the ship | Worked. Fixed after feedback: the mouse wheel jumped to the end of the list, the arrow keys didn't step through suits, and one oxygen-tank band wasn't coloured as backpack |
| 2026-11-27 | 0.2.0 (before release) | Same | Glow, main-menu Suits tab | Glow first turned the whole suit white; after the fix it was confirmed working in game. The main-menu tab was changed to only make and edit suits |
| 2026-11-28 | 0.2.1 | Crew Expendable, LethalLib, MoreCompany, Suit Tailor | Crew Expendable's self-test on Titan, including the Suit Tailor checks above | Several runs; the last passed 66 of 66 |
| 2026-11-28 | 0.2.1 | A copy of a real modpack (171 plugins), including More Suits and TooManySuits | Crew Expendable's full-pack test on Experimentation | Bodies wore Suit Tailor designs (checked). The one failed check was about another mod's items, not suits |

### Not tested

- Anything with a second player: seeing each other's designs, players joining late, a player without the mod seeing the plain orange suit, and share codes passed between two people.
- Designs on dead player bodies and on Masked copying a player, in a real game.
- Each 0.2.0 feature on its own (custom textures, gloves and boots, tank bands, mask filters, Random). Only glow and the main-menu tab are recorded as checked.
- Changing suits from the quick menu mid-game, and the suit on the rack alongside More Suits or TooManySuits (they were installed in the full-pack test, which checked suits on bodies, not the rack).

## Building

`dotnet build -c Release` in `src/SuitTailor` builds the mod and copies it into a test profile (`TestProfile` in the csproj), but only when the game is closed.

To regenerate the data files:

- `python -I tools/bake_regions.py` rebuilds the region map. It needs `pip install UnityPy` and the game installed.
- `python -I tools/make_presets.py` rebuilds the presets from Company R&D's palettes.
- `python -I tools/paint_preview.py OUTDIR` renders suits without the game.

## Licence

GPL-3.0, like Company R&D.

<details>
<summary>Every test run (17)</summary>

| Date | Mod version | Game | Players | Other mods installed | What was done | Result |
|---|---|---|---|---|---|---|
| 2026-11-27 | 0.1.0 (before release) | v81 | 1 | Small profile with MoreCompany | Played by hand (number of sessions not recorded): Suits tab, designing, presets, wearing the suit on the ship | Worked; scrolling, arrow keys and a backpack band fixed after it |
| 2026-11-27 | 0.2.0 (before release) | v81 | 1 | Same | Played by hand (number of sessions not recorded): glow, main-menu Suits tab | Glow turned the suit white at first; after the fix it worked |
| 2026-11-28 | 0.2.1 (before release) | v81 | 1 | Crew Expendable, LethalLib, MoreCompany | Crew Expendable self-test, run 1 | 23 of 23 passed |
| 2026-11-28 | 0.2.1 (before release) | v81 | 1 | Same | Crew Expendable self-test on Titan | 27 of 27 passed |
| 2026-11-28 | 0.2.1 (before release) | v81 | 1 | Same | Crew Expendable self-test on Titan | 40 passed, 1 failed (a Crew Expendable note; fixed) |
| 2026-11-28 | 0.2.1 (before release) | v81 | 1 | Same | Crew Expendable self-test on Titan | 57 of 57 passed |
| 2026-11-28 | 0.2.1 (before release) | v81 | 1 | Same | Crew Expendable self-test on Titan | 48 passed, 2 failed (the test grabbed the wrong item; test fixed) |
| 2026-11-28 | 0.2.1 (before release) | v81 | 1 | Same | Crew Expendable self-test on Titan | 66 of 66 passed, including "Suit Tailor's suits can be used" (164 presets, 1 saved suit) and "some bodies wear a design" |
| 2026-11-28 | 0.2.1 (before release) | v81 | 1 | Same + Mirage and what it needs | Crew Expendable self-test on Titan | 65 passed, 1 failed (Crew Expendable's Mirage limit; fixed) |
| 2026-11-28 | 0.2.1 (before release) | v81 | 1 | Same + Mirage | Crew Expendable self-test on Titan | 72 of 72 passed |
| 2026-11-28 | 0.2.1 (before release) | v81 | 1 | Crew Expendable, LethalLib, MoreCompany, Remnants | Crew Expendable self-test on Titan | 72 passed, 1 failed (the test's own order; fixed). Suit Tailor checks passed |
| 2026-11-28 | 0.2.1 (before release) | v81 | 1 | Same as the Mirage runs | Crew Expendable self-test on Titan | Stopped for low memory before its checks; no result |
| 2026-11-28 | 0.2.1 (before release) | v81 | 1 | Same as the Mirage runs | Crew Expendable self-test on Titan | 77 of 77 passed, Suit Tailor checks included |
| 2026-11-28 | 0.2.1 (before release) | v81 | 1 | Crew Expendable, LethalLib, MoreCompany, Company R&D | Crew Expendable self-test on Titan | 81 of 81 passed |
| 2026-11-28 | 0.2.1 (before release) | v81 | 1 | Same | Crew Expendable self-test on Titan | 83 of 83 passed, Suit Tailor checks included |
| 2026-11-28 | 0.2.1 | v81 | 1 | Copy of a real modpack (171 plugins, with More Suits and TooManySuits) | Crew Expendable full-pack test on Experimentation | 60 passed, 3 failed (scrap totals with GeneralImprovements, MoreCompany cosmetics' physics, another mod's items; none about suits) |
| 2026-11-28 | 0.2.1 | v81 | 1 | Same | Crew Expendable full-pack retest on Experimentation | 63 passed, 1 failed (another mod's items). Suit Tailor checks passed |

</details>

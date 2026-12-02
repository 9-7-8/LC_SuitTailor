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

**Help test it with two players:** [how to test](https://9-7-8.github.io/LC_SuitTailor/test-logs/HOW-TO-TEST.html) gives the mods to install, who does what, and where to send the logs.

**Test logs:** [automated two-client LAN checks](https://github.com/9-7-8/LC_SuitTailor/tree/master/test-logs): two copies of the game on one PC over LAN, driven by a test plugin. They catch basic multiplayer errors; they are our own automated checks, not human play.

Lethal Company v81, on one Windows PC, with **one player** only. **No human multiplayer play has been done yet**, so anything between two players is untested. 0.1.0 and 0.2.0 were played by hand alone. Suit Tailor has no automated check of its own; 0.2.1's interface for other mods (`SuitTailor.Api`) was exercised by [Crew Expendable](https://github.com/9-7-8/LC_CrewExpendable)'s automated in-game self-test. Those runs are our own automated checks, not proof that it has been tested.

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

Every run, one row each: [TESTING.md](TESTING.md#every-test-run-17).

## Building

`dotnet build -c Release` in `src/SuitTailor` builds the mod and copies it into a test profile (`TestProfile` in the csproj), but only when the game is closed.

To regenerate the data files:

- `python -I tools/bake_regions.py` rebuilds the region map. It needs `pip install UnityPy` and the game installed.
- `python -I tools/make_presets.py` rebuilds the presets from Company R&D's palettes.
- `python -I tools/paint_preview.py OUTDIR` renders suits without the game.

## Licence

GPL-3.0, like Company R&D.

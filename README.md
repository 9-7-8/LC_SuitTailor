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

## Building

`dotnet build -c Release` in `src/SuitTailor` builds the mod and copies it into a test profile (`TestProfile` in the csproj), but only when the game is closed.

To regenerate the data files:

- `python -I tools/bake_regions.py` rebuilds the region map. It needs `pip install UnityPy` and the game installed.
- `python -I tools/make_presets.py` rebuilds the presets from Company R&D's palettes.
- `python -I tools/paint_preview.py OUTDIR` renders suits without the game.

## Licence

GPL-3.0, like Company R&D.

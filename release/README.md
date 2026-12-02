# Suit Tailor: custom suit maker and suit customization for Lethal Company

![Lethal Company: tested on v81](https://img.shields.io/badge/Lethal%20Company-tested%20on%20v81-d6409f?style=flat-square&labelColor=1d1f24)
[![needs: BepInEx 5](https://img.shields.io/badge/needs-BepInEx%205-d6409f?style=flat-square&labelColor=1d1f24)](https://thunderstore.io/c/lethal-company/p/BepInEx/BepInExPack/)
[![needs: MoreCompany](https://img.shields.io/badge/needs-MoreCompany-d6409f?style=flat-square&labelColor=1d1f24)](https://thunderstore.io/c/lethal-company/p/notnotnotswipez/MoreCompany/)
![who needs it: everyone, to see suits](https://img.shields.io/badge/who%20needs%20it-everyone%2C%20to%20see%20suits-d6409f?style=flat-square&labelColor=1d1f24)
[![licence: GPL-3.0](https://img.shields.io/badge/licence-GPL--3.0-d6409f?style=flat-square&labelColor=1d1f24)](https://github.com/9-7-8/LC_SuitTailor/blob/HEAD/LICENSE)

Design your own **custom suits** in game. Suit Tailor adds a **Suits** tab to MoreCompany's cosmetics screen, in the main menu and in game, with a full **suit editor**: colours, stripes, patterns, textures and glow for every part of the suit. Put on the **Tailored Suit** from the ship's suit rack and you're wearing your design. Your crew sees it too.

No image editing and no suit texture packs needed: make your own suits and skins in seconds, save them, and share them with a code.

![Heart texture on the suit](https://raw.githubusercontent.com/9-7-8/LC_SuitTailor/master/docs/screenshots/texture-heart.jpg)

## Suit customization

- **Colour every part of the suit**: shirt, pants (or keep them matching), straps, helmet, oxygen tanks and their bands, gloves and boots, and the visor.
- **Patterns**: vertical, horizontal and diagonal stripes or a checkerboard, in any two colours, each with its own size slider.
- **Custom textures**: drop black-and-white PNGs into the textures folder and tile them on any part. White takes colour 1, black colour 2, and greys blend between them. A heart and a star are included.
- **Glow**: make any part, or the visor, glow in its own colours.
- **Tinted visor**, as faint or as strong as you like.
- **Colour picker**: a colour square and hue bar, a hex box, and a **Random** button.
- **Live preview**: the model beside the editor shows the suit as you change it.

![Suit editor with the Bubblegum preset](https://raw.githubusercontent.com/9-7-8/LC_SuitTailor/master/docs/screenshots/presets-bubblegum.jpg)

![Hearts with bright straps](https://raw.githubusercontent.com/9-7-8/LC_SuitTailor/master/docs/screenshots/hearts-straps.jpg)

## 164 preset suits

Start from **164 ready-made suit colour schemes**, kept in their own Presets folder so they don't clutter your suits. Flick through them with the mouse wheel or the up and down arrow keys; in a lobby, picking a suit wears it straight away. *Save copy* turns a preset into your own suit to edit.

![Icy Blue Berry Red preset](https://raw.githubusercontent.com/9-7-8/LC_SuitTailor/master/docs/screenshots/presets-icy-blue.jpg)

## Save and share suits

- **Save as many custom suits as you like.** They stay across save files, mod profiles and updates.
- **Share codes**: *Copy code* gives you a short code (`ST1-...`). Send it to a friend, and *Paste code* adds the suit to their list.

## Multiplayer

- There's one new suit on the ship's rack, the **Tailored Suit**. Everyone who wears it shows their own design, and everyone with the mod sees everyone's.
- Works for players who join late. Your suit also shows on your body and on Masked that copy you.
- Change your suit mid-game from the quick menu's cosmetics screen.
- Players without the mod see the Tailored Suit as the plain orange suit.
- Custom textures are shared by name: friends need the same PNG in their textures folder to see it.

## Compatibility

- **Needs MoreCompany**: the suit maker lives in its cosmetics screen, next to your hats and cosmetics.
- Works alongside More Suits, TooManySuits and other suit mods.
- Everyone in the lobby should have Suit Tailor to see each other's suits.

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

## Source and feedback

Source code and issues: https://github.com/9-7-8/LC_SuitTailor

![MoreCompany cosmetics with the new Suits tab](https://raw.githubusercontent.com/9-7-8/LC_SuitTailor/master/docs/screenshots/cosmetics-tab.jpg)

## Making a video?

**We'd love to see our mods in YouTube videos!** If you use one, please [open an issue on GitHub](https://github.com/9-7-8/LC_SuitTailor/issues/new) and leave us a comment with the link, so we can watch it.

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

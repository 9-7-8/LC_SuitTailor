# Testing Suit Tailor

2026-11-27: The user tried it in game (menu, designing, presets, wearing it on the ship) and says it works great; scrolling, arrow keys and the backpack band were fixed after her feedback.
Still unconfirmed: the **multiplayer** section below (needs a friend with the mod).

## New in 0.2.0 (untested in game)
1. Main menu cosmetics screen: the Cosmetics / Suits tabs are visible (they were cropped off before).
2. Picking a suit wears it (the list marks it with •); no Wear button.
3. Random under the hex box gives a random colour.
4. Pattern dropdown: stripes, checks, and Texture: heart / star; Size slider changes tile size; Textures folder button opens the folder.
5. Glow slider on any part and the visor: does it glow in the dark (ship lights off / inside)?
6. Gloves & boots tab; tank bands vs tanks on Backpack; mask filters follow the straps colour.

## Main menu (no lobby needed)
1. Open MoreCompany's cosmetics screen. There are now **Cosmetics** and **Suits** tabs above the list.
2. **Suits** tab: the list shows *My suits* (empty at first) and *Presets* (164).
3. Click presets: the model on the right changes to each one.
4. **+ New suit**, then pick parts, patterns and colours. The model should update as you drag the colour square.
5. Pants: *Same as shirt* toggles separate pants.
6. Visor: colour plus a tint slider.
7. **Save**, then quit and restart the game. The suit should still be in *My suits*.
8. **Copy code**, **Delete**, then **Paste code**: the suit comes back.
9. **Wear this suit**: the list marks it with •.

## In a lobby
1. The ship's rack has a **Tailored Suit**. Put it on: you're drawn in your design (check with a mirror or a friend; your own arms show it too).
2. Change your design in the quick menu's cosmetics screen and click *Wear this suit*. You update straight away.
3. Die while wearing it: your body keeps the design.

## Multiplayer (needs a friend with the mod)
1. Both wear the Tailored Suit in different designs; each sees the other's.
2. A friend joining late still sees your design.
3. A friend without the mod sees the plain orange suit (no errors).

## Logs to send me
`[ST]` lines in BepInEx/LogOutput.log.

## Every test run (17)

These are our own automated checks, plus hand play where the rows say so, all with one player. Nobody has played it in multiplayer yet.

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

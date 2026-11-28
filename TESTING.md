# Testing Suit Tailor

2026-11-27: the user tried it in game (menu, designing, presets, wearing it on the ship) and says it works great; scrolling, arrow keys and the backpack band were fixed after her feedback.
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

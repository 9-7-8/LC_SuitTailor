# Suit Tailor: automated two-client LAN check, 2026-12-11 (0.5.0 Debug, glow look check, queue 5ig)

**This is an automated check, not human play.** Two copies of Lethal Company on one PC over LAN, driven by the Modpack Builder
smoke-test plugin and Suit Tailor's Debug-only self-test (`--st-selftest`).

## Setup
- Lethal Company v81, BepInEx 5, LAN mode; Suit Tailor 0.5.0 Debug build at c0415ff (the new glow look check), More Suits,
  Core essentials (MoreCompany included, so the quick-menu checks were skipped), Blame Finder, the smoke-test driver.

## Result
- Host 31 of 33, client 31 of 33. The 2 failures on each side are the new glow look checks; every other check passed, the
  rainbow glow checks included. Host and client game state the same (`compare.txt`: 0 differences).
- **The glow look check was wrong, not the suit.** The pictures (`*-SuitTailor-glow-*.png`) show the ship's rack in full
  light: the test copied the rack suit's SkinnedMeshRenderer, which kept the rack's bones, so the copy drew at the rack,
  behind other suits, not alone at the dark spot. The ship's white wall made the "white" count (51071) and almost every
  pixel was lit (407638 of 518400).
- Measured afterwards on the same pictures, only the pixels that differ between the no-glow and green-glow pictures:
  host 6008 changed, 439 green, 4 white; client 2901 changed, 122 green, 5 white. Where the glowing shirt shows, it glows
  green, not white. The shirt was mostly hidden, so this is a hint, not a pass.
- Blame Finder: host 3 errors, client 4, none in mod code: the LethalLevelLoader globalTimeSpeedMultiplier error at load,
  IngamePlayerSettings at start, and a body's Invalid Destroy as the ship left (also in the 2026-12-09 run).

## Fixed for the next run (not run yet)
The check now bakes the suit into a plain mesh at y=-900 (alone, away from the ship's lights) and counts green and white
only among the pixels the glowing shirt changed.

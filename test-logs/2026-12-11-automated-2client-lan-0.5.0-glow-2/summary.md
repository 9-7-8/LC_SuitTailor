# Suit Tailor: automated two-client LAN check, 2026-12-11 run 2 (0.5.0 Debug, fixed glow look check, queue 5ig)

**This is an automated check, not human play.** Two copies of Lethal Company on one PC over LAN, driven by the Modpack Builder
smoke-test plugin and Suit Tailor's Debug-only self-test (`--st-selftest`).

## Setup
Same as run 1 (`../2026-12-11-automated-2client-lan-0.5.0-glow/`), with the Debug build at 6e07b29: the glow look check bakes
the suit into a plain mesh alone at y=-900 and counts green and white only among the pixels the glowing shirt changed.

## Result
- Host 33 of 33, client 33 of 33. Host and client game state the same (`compare.txt`: 0 differences).
- Glow look, both sides: 59146 pixels changed by the glowing shirt, 56496 of them green, 0 white. The pictures
  (`*-SuitTailor-glow-dark.png`, `*-glow-green-shirt.png`): with no glow the suit is black in the dark; with the green
  glow the shirt shines green. The other lit pixels are the sky behind it. The suit is seen from above at an angle; that
  doesn't change the colour check.
- So the glow works and isn't pure white (queue 5ig: done).

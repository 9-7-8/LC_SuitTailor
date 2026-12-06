# Suit Tailor: automated two-client LAN check, 2026-12-06 (Masked wear the copied player's own paint, unreleased)

**This is an automated check, not human play.** Two copies of Lethal Company on one PC over LAN (127.0.0.1), driven by the
Modpack Builder smoke-test plugin and Suit Tailor's Debug-only self-test (`--st-selftest`). Neither is part of a release.

## Why
In a two-player session with Mirage (Suit Tailor 0.3.2), every Masked looked like one of the players, though Mirage's log
shows Masked copying both. Both players' Masked go through `MaskedPlayerEnemy.SetSuit`. Gaps found in Suit Tailor:
the game calls `SetSuit` before it sets `mimickingPlayer` (so the Masked got the default design), and paint jobs were not
numbered (a slower one, e.g. the default design, could finish last and win). A design arriving after the Masked was
painted didn't repaint it either.

## Setup
- Lethal Company v81, BepInEx 5.4.23.5, LAN mode, no Steam
- 9_7_8-SuitTailor master plus this change (Debug build), x753-More_Suits, Verity-TooManySuits, TeamXiaolan-DawnLib 0.9.27
  and its dependencies (no MoreCompany, no Mirage)
- Blame Finder and the smoke-test driver (test profiles only)

## New checks
Both players put on the Tailored Suit in different designs (the client wears a test design that isn't saved). On each
side, a Masked body (the network prefab, copied under an inactive parent, never spawned) takes each player in the
game's order (SetSuit, then mimickingPlayer, then the SetEnemyOutside repaint, called directly because an unspawned copy
can't run SetEnemyOutside) and in Mirage's order (mimickingPlayer, then SetSuit). After 3 s its three LOD renderers must
use exactly the material on that player's model.

## Result: PASS
- Suit Tailor self-test: 37 of 37 on the host and 37 of 37 on the client (4 new Masked checks each side).
- Smoke test: both sides DONE, 0 differences.
- Blame Finder: host 3 distinct errors (4 in all), client 2; none with mod code in the stack (HDRP shadow manager etc.).
- Not covered: a real Masked spawned and played against with Mirage in a two-player game.

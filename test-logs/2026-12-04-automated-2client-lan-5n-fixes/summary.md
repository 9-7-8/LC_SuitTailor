# Suit Tailor: automated two-client LAN check, 2026-12-04 (unreleased fixes after 0.3.2)

**This is an automated check, not human play.** Two copies of Lethal Company ran on one PC over LAN (127.0.0.1), driven by
the Modpack Builder smoke-test plugin and Suit Tailor's own Debug-only self-test (`--st-selftest`). Neither is part of a release.

## Setup
- Lethal Company v81, BepInEx 5.4.23.5, LAN mode, no Steam
- 9_7_8-SuitTailor 0.3.2 plus the unreleased fixes (Debug build), x753-More_Suits 1.5.4, Verity-TooManySuits 2.0.4 (no MoreCompany)
- Blame Finder and the smoke-test driver (test profiles only)

## What was new in this run
- The paint template is the rack's own suit material in a lobby (log: `now painting onto 'DefaultPlayerSuit' (Rack; ...)`).
- After the host wore the Tailored Suit, the host forced a ship sync (`SyncShipUnlockablesServerRpc`, what a player joining
  causes); the host's model was still painted on both screens.
- In the quick-menu designer: edit a preset without saving, open My suits, go back to Presets: the edits were still there,
  the Save button said "Save copy", and picking another suit dropped them.

## Result: PASS
- Suit Tailor self-test: 25 of 25 on the host and 25 of 25 on the client.
- Smoke test: host and client DONE, 0 differences in what both sides saw. Each side logged the same two errors seen in every
  run that week, with no mod code in the stack (a NullReferenceException in `IngamePlayerSettings.waitToLoadSettings` at
  start-up and a ragdoll "Invalid Destroy" when the ship left).

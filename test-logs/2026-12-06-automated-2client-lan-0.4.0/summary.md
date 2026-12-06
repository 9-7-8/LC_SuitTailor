# Suit Tailor: automated two-client LAN check, 2026-12-06 (0.4.0 fixes: wear again, Masked copying the host)

**This is an automated check, not human play.** Two copies of Lethal Company on one PC over LAN (127.0.0.1), driven by the
Modpack Builder smoke-test plugin and Suit Tailor's Debug-only self-test (`--st-selftest`). Neither is part of a release.

## Why
From a two-player session on 0.3.2 (with Mirage, More Suits, TooManySuits and Suit Saver):
1. Clicking the Tailored Suit on the rack did nothing until another suit was put on first. The game's
   `UnlockableSuit.SwitchSuitToThis` skips the suit the player already wears; in 0.3.2 a player joining reset everyone in the
   Tailored Suit to the plain look while they still "wore" it (fixed since in `SyncSuitsPatch`). Suit Saver's log shows the
   same click pattern: Tailored Suit, another suit, Tailored Suit. Now a click on the Tailored Suit or a shared suit that is
   already worn puts it on again and repaints it on every screen (`WearAgainPatch`).
2. Many Masked looked like the other player. Every path that gives a Masked a suit was re-checked (the game on the host:
   SetSuit, then mimickingPlayer, then SetEnemyOutside; the game on a client and Mirage: mimickingPlayer, then SetSuit, then
   SetEnemyOutside; Masked Fixes' random suits; Emergency Dice's zombie). The design is always looked up from the mimicked
   player, never from the last design painted or the suit ID. Two gaps closed: an empty player slot (stale client id) no
   longer resolves to someone's design, and a Masked wearing a shared-suit slot follows that slot's paint when it arrives.

## Setup
- Lethal Company v81, BepInEx 5, LAN mode, no Steam
- Suit Tailor master with these changes (Debug build; it still called itself 0.3.2, the version was raised to 0.4.0 after
  this run with no code change), the Core essentials (MoreCompany, LethalLib, ReservedItemSlotCore, InputUtils,
  ReservedFlashlightSlot, LethalLevelLoader, Lategame Upgrades, HookGenPatcher, LethalConfig, FixPluginTypesSerialization,
  Coroner, MonoDetour, CSync, Interactive Terminal API, Modpack Harmonizer 0.1.11), More Suits, TooManySuits, DawnLib 0.9.27
  and their dependencies (no Mirage)
- Blame Finder and the smoke-test driver (test profiles only)

## New checks
- **Wear again:** the host wears the Tailored Suit; both sides set the host's model back to the plain suit material (the
  0.3.2 state); the host clicks the Tailored Suit on the rack. On both sides the host must then be in the Tailored Suit and
  painted (model and arms).
- **Masked copying the host:** after both players wear the Tailored Suit in different designs, the other player changes
  design again (so theirs is the last one painted). Masked copies (the network prefab under an inactive parent, never
  spawned) then copy the host in the game's host-side order and in the client-side / Mirage order: they must wear exactly
  the host's material, never the other player's. A Masked given the Tailored Suit with nobody to copy keeps the plain suit.

## Result: PASS
- Suit Tailor self-test: 32 of 32 on the host and 32 of 32 on the client (with MoreCompany, so no quick-menu checks).
- Smoke test: both sides finished, 0 differences (`compare.txt`).
- Blame Finder: 2 distinct errors on each side, none from mod code (the game's `IngamePlayerSettings.waitToLoadSettings` at
  start-up; a vanilla ragdoll "Invalid Destroy" while leaving).
- Main-menu test without MoreCompany with the 0.4.0 Debug build: 17 of 17 (`../2026-12-06-ui-test-0.4.0/`).
- Not covered: two people playing, a real Masked spawned with Mirage in a two-player game.

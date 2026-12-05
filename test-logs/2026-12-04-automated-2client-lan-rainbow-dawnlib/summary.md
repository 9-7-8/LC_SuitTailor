# Suit Tailor: automated two-client LAN check, 2026-12-04 (rainbow glow and DawnLib, unreleased)

**This is an automated check, not human play.** Two copies of Lethal Company on one PC over LAN (127.0.0.1), driven by the
Modpack Builder smoke-test plugin and Suit Tailor's Debug-only self-test (`--st-selftest`). Neither is part of a release.

## Setup
- Lethal Company v81, BepInEx 5.4.23.5, LAN mode, no Steam
- 9_7_8-SuitTailor 0.3.2 plus the unreleased changes (Debug build), x753-More_Suits 1.5.4, Verity-TooManySuits 2.0.4,
  TeamXiaolan-DawnLib 0.9.27 and its dependencies (no MoreCompany)
- Blame Finder and the smoke-test driver (test profiles only)

## New checks
- Rainbow glow: the share code keeps it; painting gives the shirt only cycling glow texels; the glow texture's colours
  change within 0.7 s; the painted suit keeps the game's own suit shader.
- DawnLib: all 64 shared-suit slots are registered under `suit_tailor:` keys and have no shop entry. The logs have no
  "has no shop selection node" warning (before: 64 per launch).

## Result: PASS
- Suit Tailor self-test: 30 of 30 on the host and 30 of 30 on the client.
- Smoke test: both sides DONE, 0 differences. Each side logged the same two errors seen in every run that week (no mod
  code in the stack). DawnLib logged one "UnlockableItem Orange suit is already registered by the same creator" warning
  while taking stock of the suits; it isn't about Suit Tailor's suits, and wasn't checked further.

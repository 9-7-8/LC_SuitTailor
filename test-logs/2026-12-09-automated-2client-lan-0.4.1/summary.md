# Suit Tailor: automated two-client LAN check, 2026-12-09 (0.4.1, quick-menu watcher)

**This is an automated check, not human play.** Two copies of Lethal Company on one PC over LAN, driven by the Modpack Builder
smoke-test plugin and Suit Tailor's Debug-only self-test (`--st-selftest`).

## Why
0.4.1 drops the `QuickMenuManager.OpenQuickMenu` / `CloseQuickMenu` postfixes (queue item 5gy, fewer patches). The button
shown in the quick menu when MoreCompany is not installed now follows `isMenuOpen` through a small watcher component.
The quick-menu checks only run without MoreCompany.

## Setup
- Lethal Company v81, BepInEx 5, LAN mode
- Suit Tailor 0.4.1 (Debug build), More Suits, TooManySuits, DawnLib
- Core essentials with MoreCompany taken out, Blame Finder, the smoke-test driver

## Result
- Host 43 of 43, client 43 of 43 (`host-SuitTailor-selftest.txt`, `client-SuitTailor-selftest.txt`), all quick-menu checks
  included: the button shows, sits lower right, opens the designer, hides while it's open, comes back on close; closing the
  quick menu closes the designer and hides the button.
- Host and client game state the same (`compare.txt`: 0 differences).
- Blame Finder: 2 errors on each side, neither in mod code (IngamePlayerSettings.waitToLoadSettings at start; a body's
  Invalid Destroy as the ship left).

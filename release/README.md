# Suit Tailor: custom suit maker and suit customization for Lethal Company

![Lethal Company: tested on v81](https://img.shields.io/badge/Lethal%20Company-tested%20on%20v81-d6409f?style=flat-square&labelColor=1d1f24)
[![needs: BepInEx 5](https://img.shields.io/badge/needs-BepInEx%205-d6409f?style=flat-square&labelColor=1d1f24)](https://thunderstore.io/c/lethal-company/p/BepInEx/BepInExPack/)
[![works with: MoreCompany](https://img.shields.io/badge/works%20with-MoreCompany%20(optional)-d6409f?style=flat-square&labelColor=1d1f24)](https://thunderstore.io/c/lethal-company/p/notnotnotswipez/MoreCompany/)
![who needs it: everyone, to see suits](https://img.shields.io/badge/who%20needs%20it-everyone%2C%20to%20see%20suits-d6409f?style=flat-square&labelColor=1d1f24)
[![licence: GPL-3.0](https://img.shields.io/badge/licence-GPL--3.0-d6409f?style=flat-square&labelColor=1d1f24)](https://github.com/9-7-8/LC_SuitTailor/blob/HEAD/LICENSE)

**Stop looking like every other orange employee.** Suit Tailor lets you design your own **custom suit** inside Lethal Company: pick the colours, stripes, patterns, textures and glow for every part of it, put on the **Tailored Suit** from the ship's rack, and your whole crew sees your look. No image editing, no texture packs, no hunting for the right suit mod.

![A suit covered in pink hearts](https://raw.githubusercontent.com/9-7-8/LC_SuitTailor/master/docs/screenshots/texture-heart.jpg)

## Problems this solves
- "How do I make my own suit in Lethal Company?" without Unity, Photoshop or a custom suit pack
- Everyone on the crew looks the same, so you can't tell who's who
- Suit mods only give you a fixed set of skins you didn't choose
- Too many suit packs cluttering the suit rack
- Wanting matching team colours for a crew or a stream

## What you get
- **Colour every part**: shirt, pants (or keep them matching), straps, helmet, oxygen tanks and their bands, gloves and boots, and a tinted visor. A live preview shows every change.
- **Patterns**: vertical, horizontal and diagonal stripes or a checkerboard, in any two colours, each with its own size slider.
- **Skeleton suit**: bones on the shirt, pants, or gloves and boots. Pick the bone and suit colours.
- **Custom textures**: drop black-and-white PNGs into the textures folder and tile them on any part. A heart and a star are included. Your friends see them too: only the picture is sent, never its file name.
- **Glow**: make any part, or the visor, glow. On a pattern, pick which colour glows, or choose a flowing rainbow.
- **164 preset suits** to start from, a **Random** button, and as many saved suits as you like. They stay across save files, mod profiles and updates.
- **Share codes**: *Copy code* gives you a short code (`ST1-...`). A friend pastes it and has your suit.
- **Your crew's suits on the rack** (with More Suits): every suit anyone in the lobby saves hangs on the ship's rack, painted and named, for everyone to wear.
- **One suit, endless looks.** One new suit goes on the rack, the **Tailored Suit**. Everyone who wears it shows their own design, on their body and on Masked that copy them too.

![The suit editor with the Bubblegum preset](https://raw.githubusercontent.com/9-7-8/LC_SuitTailor/master/docs/screenshots/presets-bubblegum.jpg)

![The Skeleton pattern: white bones on a black suit](https://raw.githubusercontent.com/9-7-8/LC_SuitTailor/master/docs/screenshots/skeleton.jpg)

## What it needs
- Lethal Company v81 and BepInEx. Nothing else is required.
- Everyone who should see the suits needs Suit Tailor, in the same version. Players without it see the Tailored Suit as the plain orange suit.
- **MoreCompany is optional.** With it, the suit maker is a Suits tab in its cosmetics screen. Without it, Suit Tailor has its own button in the bottom-right corner of the main menu and the pause menu.
- **More Suits** is needed for the crew's saved suits on the rack. **TooManySuits** gives the rack more pages.
- **Crew Expendable** can dress the bodies of earlier crews in Suit Tailor's suits. **Armor Tailor** adds an Armor tab.

![Suit Tailor's own button in the pause menu](https://raw.githubusercontent.com/9-7-8/LC_SuitTailor/master/docs/screenshots/own-button.jpg)

## Settings
In the BepInEx config file, or in LethalConfig in game: `SavedSuitsOnRack` (on), *Texture sharing* (send and receive custom textures, size limits of 256 px and 128 KB) and *Memory* (how many painted suits are kept).

## Known limits
- Everyone needs the same suit mods, as with any suit mod.
- Up to 64 crew suits on the rack at once.
- With MoreCompany, glow doesn't show in the main-menu preview. It shows in a lobby.

## Links
- Source code and developer notes: [LC_SuitTailor on GitHub](https://github.com/9-7-8/LC_SuitTailor)
- Bugs and ideas: [GitHub issues](https://github.com/9-7-8/LC_SuitTailor/issues)

## Making a video?
**We'd love to see our mods in YouTube videos.** If you use one, please [open an issue on GitHub](https://github.com/9-7-8/LC_SuitTailor/issues/new) and leave us a comment with the link, so we can watch it.

## Testing
Played by hand on Lethal Company v81 with one player, and checked with automated tests on two copies of the game over LAN, with and without MoreCompany. Sending custom textures to friends has not been run in the game yet. Not yet played with a second player: if you try it, please tell us how it went. Logs are in [test-logs on GitHub](https://github.com/9-7-8/LC_SuitTailor/tree/master/test-logs).

<details><summary>Every test run (34)</summary>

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
| 2026-12-02 | 0.2.1 | v81 | 2 copies (automated) | MoreCompany | Two-client LAN check (test plugin; suits not checked) | Passed |
| 2026-12-02 | 0.2.1 | v81 | 2 copies (automated) | All our mods + forks | Two-client LAN check | Client couldn't join (Diversity v81 Patch, not this mod) |
| 2026-12-03 | 0.2.1 | v81 | 2 copies (automated) | Our six released mods + dependencies | Two-client LAN check | Passed |
| 2026-12-03 | 0.3.0 (before release) | v81 | 2 copies (automated) | MoreCompany, More Suits, TooManySuits | Suit Tailor self-test, run 1: shared suits | 12 of 12 passed on each side |
| 2026-12-03 | 0.3.0 (before release) | v81 | 2 copies (automated) | Same | Suit Tailor self-test, run 2: shared suits + rack pictures | 14 of 14 passed on each side |
| 2026-12-03 | 0.3.0 (before release) | v81 | 1 (automated) | More Suits, TooManySuits (no MoreCompany) | Main-menu button and screen (`--st-ui`), 5 runs while fixing the test | First 3: test stuck on the launch screen; then 6 of 6 twice |
| 2026-12-03 | 0.3.0 (before release) | v81 | 2 copies (automated) | More Suits, TooManySuits (no MoreCompany) | Suit Tailor self-test: shared suits + quick-menu button | 22 of 22 passed on each side |
| 2026-12-03 | 0.3.0 (before release) | v81 | 2 copies (automated) | MoreCompany, More Suits, TooManySuits | Suit Tailor self-test: shared suits, Suits tab | 14 of 14 passed on each side |
| 2026-12-03 | 0.3.1 (before release) | v81 | 1 (automated) | More Suits, TooManySuits (no MoreCompany) | Main-menu test with the Skeleton pattern, 2 runs | First: the white-pixel check was too strict for thin bones (picture looked right); after the fix 8 of 8 |
| 2026-12-03 | 0.3.1 (before release) | v81 | 1 (automated) | More Suits, TooManySuits (no MoreCompany) | Main-menu test with which-colour-glows checks, 2 runs (second after widening the Glow label) | 14 of 14 both times |
| 2026-12-04 | 0.3.2 + unreleased fixes (Debug) | v81 | 2 (automated, LAN) | More Suits, TooManySuits (no MoreCompany) | Self-test with the new checks: rack material as paint template, still painted after a ship sync, unsaved edits kept across My suits / Presets ([logs](test-logs/2026-12-04-automated-2client-lan-5n-fixes/summary.md)) | 25 of 25 on host and client |
| 2026-12-04 | 0.3.2 + unreleased rainbow glow and DawnLib (Debug) | v81 | 2 (automated, LAN) | More Suits, TooManySuits, DawnLib (no MoreCompany) | Self-test with rainbow glow and DawnLib checks ([logs](test-logs/2026-12-04-automated-2client-lan-rainbow-dawnlib/summary.md)) | 30 of 30 on host and client; no DawnLib shared-suit warnings |
| 2026-12-05 | 0.3.2 + unreleased opaque panel (Debug) | v81 | 1 (automated) | none (no MoreCompany) | Main-menu test (`--st-ui`) after making the designer panel opaque black (the menu logo showed through it) ([logs](test-logs/2026-12-05-ui-test-opaque-panel/)) | 17 of 17; Blame Finder: 1 game error (IngamePlayerSettings at start-up, no mod code) |
| 2026-12-06 | master + Masked fix (unreleased) | v81 | 2 copies (LAN) | More Suits, TooManySuits, DawnLib (no MoreCompany, no Mirage) | Self-test with new Masked checks: a Masked copy takes each player in the game's order and in Mirage's order (test-logs/2026-12-06-automated-2client-lan-masked) | 37 of 37 on each side; smoke test 0 differences |
| 2026-12-06 | 0.4.0 (before release; Debug, still named 0.3.2) | v81 | 2 copies (LAN) | Core essentials (MoreCompany, Modpack Harmonizer 0.1.11 and the rest), More Suits, TooManySuits, DawnLib (no Mirage) | Self-test with new checks: clicking the Tailored Suit already worn (plain look) puts it on painted on both sides; Masked copying the host after the other player's design was painted last wear the host's paint ([logs](test-logs/2026-12-06-automated-2client-lan-0.4.0/summary.md)) | 32 of 32 on each side; smoke test 0 differences; Blame Finder: no mod errors |
| 2026-12-06 | 0.4.0 (before release; Debug) | v81 | 1 (automated) | Same without MoreCompany | Main-menu test (`--st-ui`) ([logs](test-logs/2026-12-06-ui-test-0.4.0/)) | 17 of 17; Blame Finder: 1 game error at start-up, no mod code |
| 2026-12-09 | 0.4.1 (before release; Debug) | v81 | 2 copies (LAN) | Core essentials without MoreCompany (so the quick menu's own button is used), More Suits, TooManySuits, DawnLib, Blame Finder | Self-test after replacing the OpenQuickMenu/CloseQuickMenu patches with a watcher (test-logs/2026-12-09-automated-2client-lan-0.4.1) | 43/43 on each side, all quick-menu checks included; Blame Finder: 2 errors, both game-only |

</details>

## Licence and credits
GPL-3.0. Presets come from Company R&D's robot palettes. The Skeleton pattern's bone shapes come from [More Suits](https://github.com/x753/Lethal-Company-More-Suits)' skeleton suit by x753 (MIT; notice in [CREDITS.md](https://github.com/9-7-8/LC_SuitTailor/blob/master/CREDITS.md)). With [MoreCompany](https://thunderstore.io/c/lethal-company/p/notnotnotswipez/MoreCompany/) (by notnotnotswipez) the designer is built into its cosmetics screen, and without it Suit Tailor's own button sits where MoreCompany's does (our own code and picture); the Tailored Suit is added the way More Suits adds suits.

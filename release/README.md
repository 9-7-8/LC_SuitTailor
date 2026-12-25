# Suit Tailor: custom suit maker and suit customization for Lethal Company

![Lethal Company: tested on v81](https://img.shields.io/badge/Lethal%20Company-tested%20on%20v81-d6409f?style=flat-square&labelColor=1d1f24)
[![needs: BepInEx 5](https://img.shields.io/badge/needs-BepInEx%205-d6409f?style=flat-square&labelColor=1d1f24)](https://thunderstore.io/c/lethal-company/p/BepInEx/BepInExPack/)
[![works with: MoreCompany](https://img.shields.io/badge/works%20with-MoreCompany%20(optional)-d6409f?style=flat-square&labelColor=1d1f24)](https://thunderstore.io/c/lethal-company/p/notnotnotswipez/MoreCompany/)
![who needs it: everyone, to see suits](https://img.shields.io/badge/who%20needs%20it-everyone%2C%20to%20see%20suits-d6409f?style=flat-square&labelColor=1d1f24)
[![licence: GPL-3.0](https://img.shields.io/badge/licence-GPL--3.0-d6409f?style=flat-square&labelColor=1d1f24)](https://github.com/9-7-8/LC_SuitTailor/blob/HEAD/LICENSE)

**Stop looking like every other orange employee.** Suit Tailor lets you design your own **custom suit** right inside Lethal Company: pick the colours, stripes, patterns, textures and glow for every part of it, put on the **Tailored Suit** from the ship's rack, and your whole crew sees your look. No image editing, no texture packs, no hunting for the right suit mod: click the suit button in the corner of the menu (or MoreCompany's cosmetics screen, if you have it) on Lethal Company v81 and start designing. And every suit your friends save **hangs on the ship's rack**, so the whole crew can try on each other's looks.

![A suit covered in pink hearts](https://raw.githubusercontent.com/9-7-8/LC_SuitTailor/master/docs/screenshots/texture-heart.jpg)

## Why install it

- **Be recognisable.** Tell your friends apart at a glance on the moon, and make your suit glow in the dark.
- **Make it yours in seconds.** A live preview shows every change as you drag the colour picker.
- **Never run out of ideas.** 164 ready-made colour schemes to start from, plus a **Random** button.
- **Share your designs.** Copy a short code, paste it to a friend, and they have your suit.
- **One suit, endless looks.** Only one new suit is added to the rack, so it doesn't crowd out your other suit mods.

## Problems this solves

- "How do I make my own suit in Lethal Company?" without Unity, Photoshop or a custom suit pack
- Everyone on the crew looks the same, so you can't tell who's who
- Suit mods only give you a fixed set of skins you didn't choose
- Too many suit packs cluttering the suit rack
- Wanting matching team colours for a crew or a stream

## Design every part of the suit

- **Colour every part**: shirt, pants (or keep them matching), straps, helmet, oxygen tanks and their bands, gloves and boots, and the visor.
- **Patterns**: vertical, horizontal and diagonal stripes or a checkerboard, in any two colours, each with its own size slider.
- **Skeleton suit**: put bones on the shirt, pants, or gloves and boots: a ribcage, spine, arm and leg bones, bony hands. Pick the bone and suit colours, mix it per part, and make the bones glow for a spooky glow-in-the-dark skeleton costume.
- **Custom textures**: drop black-and-white PNGs into the textures folder and tile them on any part. White takes colour 1, black colour 2, and greys blend between them. A heart and a star are included.
- **Glow**: make any part, or the visor, glow in its own colours. On stripes, checks, textures and the skeleton, pick which colour glows: one, the other, or both. Glow-in-the-dark bones, neon stripes, glowing hearts.
- **Tinted visor**, as faint or as strong as you like.
- **Colour picker**: a colour square and hue bar, a hex box, and a **Random** button.

![The suit editor with the Bubblegum preset](https://raw.githubusercontent.com/9-7-8/LC_SuitTailor/master/docs/screenshots/presets-bubblegum.jpg)

![The Skeleton pattern: white bones on a black suit](https://raw.githubusercontent.com/9-7-8/LC_SuitTailor/master/docs/screenshots/skeleton.jpg)

![Hearts with bright straps](https://raw.githubusercontent.com/9-7-8/LC_SuitTailor/master/docs/screenshots/hearts-straps.jpg)

## 164 preset suits

Start from **164 ready-made suit colour schemes**, kept in their own Presets folder so they don't clutter your suits. Flick through them with the mouse wheel or the up and down arrow keys; in a lobby, picking a suit wears it straight away. *Save copy* turns a preset into your own suit to edit.

![The Icy Blue Berry Red preset](https://raw.githubusercontent.com/9-7-8/LC_SuitTailor/master/docs/screenshots/presets-icy-blue.jpg)

## Save and share suits

- **Save as many custom suits as you like.** They stay across save files, mod profiles and updates.
- **Share codes**: *Copy code* gives you a short code (`ST1-...`). Send it to a friend, and *Paste code* adds the suit to their list.

## Your crew's suits on the rack

- **Save a suit and it appears on the ship's suit rack** for everyone in the lobby to wear, painted in your design and named after it.
- Your friends' saved suits show up too, after all the other suits, so a crew can match outfits or swap looks in seconds.
- Delete a suit or leave and it comes down (unless someone is still wearing it). Presets stay off the rack.
- Pairs well with **More Suits** and **TooManySuits**, which give the rack more pages.
- Don't want it? Turn off `SavedSuitsOnRack` in the config (or in LethalConfig, in game).

## No MoreCompany? No problem

Suit Tailor runs on its own. Without MoreCompany you get a suit button in the bottom-right corner of the main menu and the pause (quick) menu, right where MoreCompany's cosmetics button would be. It opens straight into the suit designer, with a 3D model of you to turn and admire.

![Suit Tailor's own button in the pause menu](https://raw.githubusercontent.com/9-7-8/LC_SuitTailor/master/docs/screenshots/own-button.jpg)

![The suit designer, opened from Suit Tailor's own button](https://raw.githubusercontent.com/9-7-8/LC_SuitTailor/master/docs/screenshots/own-screen.jpg)

## Playing with friends

- There's one new suit on the ship's rack, the **Tailored Suit**. Everyone who wears it shows their own design, and everyone with the mod sees everyone's.
- Made to work for players who join late, and your suit also shows on your body and on Masked that copy you.
- Change your suit mid-game from the quick menu (Suit Tailor's button, or MoreCompany's cosmetics screen).
- Players without the mod see the Tailored Suit as the plain orange suit.
- **Custom textures are sent to your friends** (new in 0.6.0): they see your PNG textures on your suit, your body and the rack without having the file. Only the picture is sent, never its file name. Settings in `Texture sharing`: turn sending or receiving off, and limit the size (default 256 px, 128 KB).
- **Light on memory in big modpacks** (new in 0.6.1): a saved suit on the rack is painted when you look at its page or someone wears it, not all at once, and suits nobody has seen for a while give their memory back in orbit. Settings in `Memory`.
- **Seeing each other's suits hasn't been tested with two people yet** (see Testing). If you try it, please tell us how it went.

## Compatibility

- **MoreCompany is optional**: with it, the suit maker is a Suits tab in its cosmetics screen next to your hats; without it, Suit Tailor has its own button.
- Works alongside More Suits, TooManySuits and other suit mods.
- **Crew Expendable** can dress the bodies of earlier crews in Suit Tailor's presets and the host's saved suits.
- Everyone in the lobby should have Suit Tailor (the same version) to see each other's suits.
- **LethalConfig** (optional) shows the setting in game.

## Links

- Source code: [LC_SuitTailor on GitHub](https://github.com/9-7-8/LC_SuitTailor)
- Bugs and ideas: [GitHub issues](https://github.com/9-7-8/LC_SuitTailor/issues)

![MoreCompany's cosmetics screen with the new Suits tab](https://raw.githubusercontent.com/9-7-8/LC_SuitTailor/master/docs/screenshots/cosmetics-tab.jpg)

## Making a video?

**We'd love to see our mods in YouTube videos!** If you use one, please [open an issue on GitHub](https://github.com/9-7-8/LC_SuitTailor/issues/new) and leave us a comment with the link, so we can watch it.

## Testing

Played by hand on Lethal Company v81 with **one player**: designing suits, presets, glow, the main-menu Suits tab and wearing the Tailored Suit on the ship. It was also used in Crew Expendable's automated self-tests (one player), which dressed bodies in Suit Tailor presets and saved suits. **Multiplayer hasn't been tested by people yet**, so seeing each other's designs, late joiners and sharing codes between two people are still unchecked.

On 2026-12-02 there were also two automated two-client LAN checks (two copies of the game on one PC, driven by a test plugin; not human play, and they didn't check suits): 0.2.1 alone passed, with only the errors every session that day showed; in the combined pack of all our mods the client couldn't join because of another mod (the Diversity v81 Patch). Their logs are in [test-logs on GitHub](https://github.com/9-7-8/LC_SuitTailor/tree/master/test-logs).

On 2026-12-03, 0.3.0 passed its own automated two-copy checks with and without MoreCompany: crew suits on the rack (painted, named, last, coming and going), wearing one, and the corner button and designer. Still automated, not people playing.

On 2026-12-06, 0.4.0 passed the same kind of automated two-copy check with the Core essentials modpack (MoreCompany, LethalConfig, Lategame Upgrades and more): putting the Tailored Suit back on with one click, and Masked wearing the right player's suit. Still automated, not two people playing.

<details><summary>Every test run (33)</summary>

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

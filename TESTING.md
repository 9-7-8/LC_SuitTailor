# Testing Suit Tailor

2026-11-27: The user tried it in game (menu, designing, presets, wearing it on the ship) and says it works great; scrolling, arrow keys and the backpack band were fixed after her feedback.
Still unconfirmed: the **multiplayer** section below (needs a friend with the mod).

## New in 0.6.1: memory (builds; not run in the game yet)
Needs More Suits; best with TooManySuits and two players, each with several saved suits (more than one rack page of shared suits).
1. **Rack page:** in the ship, open the page with the shared suits: each shows its design within about a second (the plain suit for a moment is expected). Flip to the next page: the same. The log has no `painting failed`.
2. **Wearing:** B puts on a shared suit from a page A has never opened: A sees B in the design (a moment of plain suit at most). A Masked copying B shows it too; B's body shows it after B dies.
3. **Late joiner:** C joins while B wears a shared suit: C sees B's design without opening the rack.
4. **Orbit:** with more than 16 shared suits, look at every page, land, play, return to orbit and wait a minute away from those pages: the log says `let go of N painted suits`. Open the pages again: every suit is painted again and looks the same.
5. **Setting off:** `PaintRackSuitsWhenSeen` off: all shared suits are painted straight away, as in 0.6.0, and nothing is let go while it hangs on the rack.
6. **Glow and rainbow glow:** a glowing suit and a rainbow-glow suit look and cycle as in 0.6.0, on players, the rack and the designer's preview; stop editing for 10 seconds, then edit again: the preview still updates.
7. **Skeleton pattern, custom textures (0.6.0 list below), the Tailored Suit on rack/body/Masked:** unchanged.
8. **`CompressSuitTextures` on:** pictures of the same suits with it off and on, side by side (smooth one-colour parts are where banding would show); rainbow glow still cycles.
9. **Numbers:** `ram-audit/run_variant.sh` in the ship with 20+ shared suits, 0.6.0 against 0.6.1.

## New in 0.6.0: custom textures for everyone (builds; not run in the game yet)
Two players, A (host) and B, both on 0.6.0, with a PNG in A's textures folder that B doesn't have (say `dog.png`, black and white).
1. **B sees A's texture:** A puts the Texture pattern `dog` on the shirt and wears the Tailored Suit. Within a few seconds B sees the dog shirt on A. A's log: `texture 'dog' is shared as ~…`; B's log: `texture ~… arrived (…x…, … KB)`.
2. **The other way:** B uses one of B's own textures; A sees it (the host fetches it from B).
3. **Late joiner:** a third player C (or B after leaving) joins after A is already wearing it: C sees the dog shirt.
4. **Bodies:** A dies: the body shows the dog shirt on B's screen. With Crew Expendable (Suit Tailor bodies, host saved suits on), a body in one of the host's textured suits shows the texture on B's screen. A Masked copying A shows it too.
5. **Rack:** A saves the textured suit: its rack copy shows the texture for B.
6. **Opt-out:** B sets `ReceiveTextures` off and rejoins: A's shirt is in colour 1 on B's screen, nothing `arrived` in B's log. `ShareMyTextures` off on A: B sees colour 1.
7. **Limits:** a 1024x1024 PNG arrives scaled to 256 a side; with `MaxTextureKB` at 8 and a noisy texture, A's log says it isn't sent.
8. **Disk cache:** B leaves and A hosts again: B's log says `from the disk cache` and nothing is downloaded.
9. **Old version:** a friend on 0.5.1 sees colour 1 (and the heart and star examples still as hearts and stars).

## New in 0.5.1 (builds; not run in the game yet)
1. **Shared suit after rejoining, two clients, Suit Saver installed:** the guest saves a suit and puts on its rack copy, leaves and joins again. Within a few seconds they wear it on both screens, and the guest's log says `put your last shared suit back on`. Then the same after the host rehosts.
2. **Other suits win:** with a shared suit remembered, the guest puts on a normal suit, leaves and rejoins: they wear the normal suit and the log has no such line.
3. **Owner not there:** the guest's last suit was someone else's shared suit and that player isn't in the lobby: the guest stays in the default suit, and the log says so after 2 minutes.
4. **Without Suit Saver:** nothing changes on joining.

## New in 0.4.0 (automated checks only; check by hand)
1. **Glow in the big pack:** in the friends pack, a suit with a glowing part glows only on that part, not white all over (look in a lobby, ship lights off). Log: `now painting onto 'DefaultPlayerSuit' (Rack; ...)`.
2. **Someone joins:** wear the Tailored Suit, then have a friend join: you keep your design on both screens.
3. **Unsaved edits:** change a preset, open My suits, go back to Presets: the changes are still there. Picking another suit drops them.
4. **Suit after routing (her report 2026-12-04, gone since):** wear the Tailored Suit, route to another moon and land: it stays.
5. **Rainbow glow:** set Glow on the shirt, press the button next to it until it says *Rainbow*: in a lobby with the lights off, the shirt glows in moving rainbow colours; the rest of the suit looks as before. A friend on 0.3.2 sees the shirt glow in its own colour.
6. **DawnLib:** with DawnLib installed, no "Shared suit N has no shop selection node" lines in the log, and no "Shared suit" in the terminal store.
7. **Masked (friends session 2026-12-05: every Masked looked like one player):** both players in the Tailored Suit in different designs, with Mirage: a Masked copying you wears your design, one copying the other player wears theirs, on both screens. Same with a player killed by a Masked (the one that rises wears that player's design).
8. **Wear again (her report 2026-12-06):** after a friend joins, click the Tailored Suit on the rack: it is put on in your design straight away, no other suit needed first.

## New in 0.3.0 (automated checks only; check by hand)
1. **Without MoreCompany:** the suit button is in the lower right of the main menu, and of the quick menu while it's open. Clicking opens the designer; the model can be dragged to turn; X, or closing the quick menu, closes it and wears the edited suit.
2. **With MoreCompany:** no extra button; the Suits tab is still in its cosmetics screen.
3. **Shared suits (two people):** save a suit; it appears at the end of the rack for both, painted and named. The other player wears it and looks right to both. Delete it: it comes down unless someone is wearing it. Leave: your suits come down.
4. Turn `SavedSuitsOnRack` off in LethalConfig: your suits come down; on again: they come back.
5. **Skeleton pattern (0.3.1):** pick it on shirt, pants and gloves; bones line up on the body in a lobby; glow on bones; a friend on 0.3.1 sees it. The button by Glow (both / colour 1 / colour 2) glows only that colour in the dark.
6. Still to take: a player's-eye screenshot of the rack with shared suits on it for the store page.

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

## Every test run (33)

These are our own automated checks, plus hand play where the rows say so. "2 copies" means two copies of the game on one PC driven by a test plugin, not two people. Nobody has played it in multiplayer yet.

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
| 2026-12-10 | 0.5.0 (before release; Debug) | v81 | 1 (automated) | Core essentials without MoreCompany, More Suits, TooManySuits, Company Armor 0.3.0 and Armor Tailor 0.1.0 (Debug), Blame Finder | Main-menu test (`--st-ui`) with an add-on tab (the own screen now shows Suits and Armor tabs) | 17 of 17 |
| 2026-12-10 | 0.5.0 (before release; Debug) | v81 | 1 and 2 copies (automated) | Armor Tailor's self-tests (with and without MoreCompany, and LAN) | The Armor tab next to Suits (`Api.AddTab`), switching tabs, Armor Tailor reusing the designer's parts | 27 of 27, 27 of 27, 25 of 25 each side (see LC_ArmorTailor) |

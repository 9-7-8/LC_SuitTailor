# Changelog

## 0.6.2
- Code clean-up; no change in behaviour.

## 0.6.1
- **Much less memory with many saved suits.** A saved suit on the rack is now painted when its rack page is showing or someone wears it, not the moment it's shared. Before, every player's saved suits were all painted on every computer and kept for the whole lobby: about 110 MB for 20 suits, 360 MB for a full rack of 64. In orbit, suits nobody has worn or looked at for 45 seconds give their paint back. A suit you see for the first time can show the plain suit for a moment while it's painted. Setting `PaintRackSuitsWhenSeen` (on) turns this off.
- Joining a lobby with many shared suits no longer paints them all at once: two at a time, one finished suit a frame.
- New setting `MaxPaintedSuits` (16): how many painted suits are kept once nothing shows them. Suits being worn or shown are always kept.
- New setting `CompressSuitTextures` (off): compresses painted suits to about an eighth of the memory. Colours can band slightly on smooth shading, so compare before leaving it on.
- 8 MB less memory all the time (a smaller suit map, loaded when it's first needed), 7 MB less once you've used the designer (its preview lets go of half its memory when you stop editing), and 2 MB less for each rainbow glow.
- The designer opens faster in big modpacks after the first time (it no longer searches every loaded material again).
- For other mods: each painted suit's material and textures now have their own name (`SuitTailor suit 1a2b3c4d`), and `Api.IsPaintedSuit` says whether a material is one of them. Nothing looks different.

## 0.6.0
- **Custom textures are shared with the lobby.** The PNG textures on your suit now show for everyone with Suit Tailor 0.6.0, on you, on your body, on Masked copying you, on your saved suits on the rack, and on Crew Expendable's bodies. Players who join later get them too. They no longer need the same file in their own textures folder.
- Only the picture's grey levels are sent, scaled down and compressed, named by a hash of its pixels: never the file name, where it is, or anything else in the file.
- New settings, section `Texture sharing`: `ShareMyTextures` and `ReceiveTextures` (both on), `MaxTextureSide` (256 px; bigger textures are scaled down) and `MaxTextureKB` (128 KB; bigger ones aren't sent or accepted), and `DiskCache` (on: received textures are kept, so they aren't downloaded again).
- Friends on 0.5.1 or older see a part with one of your own textures in colour 1, as before. The heart and star examples still show for them.

## 0.5.1
- Fixed: with Suit Saver installed, a player whose last suit was one of the crew's shared suits came back in the default suit after joining. Suit Saver looks for the suit before the host has hung it on the rack; Suit Tailor now puts it back on once it's there. Put a shared suit on once with this version so it's remembered.

## 0.5.0
- Add-on tabs: other mods can add a tab next to Suits in the tailor screen (`SuitTailor.Api.AddTab`). Armor Tailor uses it for an Armor tab that recolours Company Armor's armor. Without an add-on nothing changes.

## 0.4.1
- Smaller: without MoreCompany, Suit Tailor's own button follows the pause menu opening and closing by watching it, instead of patching the game's open and close methods (2 game patches fewer). No change in what you see.

## 0.4.0
- **New look for the designer**, matching the game's own terminal: its font in capitals, one orange, black panels with thin frames, and the picked or hovered choice in orange with black text.
- **Rainbow glow**: the button next to Glow has a new last choice, *Rainbow*: the part glows in a rainbow that flows up the suit, while the suit keeps its normal look and shading. Friends on Suit Tailor 0.3.2 or older see that part glow in its own colours instead.
- With DawnLib installed, the log no longer fills with 64 "Shared suit N has no shop selection node" warnings: the shared-suit slots are registered with DawnLib, and stay out of the store.
- Fixed: glow could turn the whole suit white in big modpacks. Some mods carry their own copy of the game's suit material, and Suit Tailor could pick one of those copies to paint on; it now always paints on the rack's own suit in a lobby.
- Fixed: when a player joined, everyone in the Tailored Suit looked like the plain default suit again until they changed suits.
- Fixed: a Masked copying a player in the Tailored Suit could show the wrong suit: when a Masked takes a player the game sets its suit before saying whose it is, so it could stay in the plain default design, and a slower paint job could finish last and win. A Masked now wears exactly the paint the player it copies is wearing, follows that player's design when it changes, and keeps the plain suit when it copies nobody.
- Fixed: clicking the Tailored Suit sometimes did nothing until you had put on another suit first. The game ignores a click on the suit you already wear, and after someone joined you could still be "wearing" the Tailored Suit while looking like the plain suit. Clicking the Tailored Suit, or a shared suit, now always puts it on and paints it again for everyone.
- Fixed: a Masked wearing one of the crew's shared suits now shows that suit's paint even if it was still being painted when the Masked appeared. A Masked copying an empty player slot is no longer painted as whoever had that slot before.
- Fixed: unsaved changes to a suit were lost when you looked at My suits and went back to Presets (or the other way round). They now stay until you pick another suit.

## 0.3.2
- Fixed: with DawnLib installed, saving logged "Unlockable: Tailored Suit doesn't have a DawnUnlockableInfo" and DawnLib couldn't keep the suit in the save. The Tailored Suit is now added before DawnLib takes stock of the suits.

## 0.3.1
- **Skeleton pattern** for the shirt, pants, and gloves and boots: ribs, spine, pelvis, arm and leg bones and hand bones, in any two colours (*Bones* and *Suit*). Each part picks it on its own, so you can have skeleton arms with plain pants, or glowing bones. The bone shapes come from More Suits' skeleton suit (x753, MIT licence; see CREDITS.md).
- **Pick which colour glows**: on any part with two colours (stripes, checks, textures, skeleton, tanks and bands), a button next to Glow chooses colour 1 only, colour 2 only, or both. Glowing bones on a dark suit, or glowing stripes, are now possible.
- Suit Tailor 0.3.0 and older show a Skeleton part as solid bone colour, and a part where only one colour glows as solid colour 1.

## 0.3.0
- **MoreCompany is optional now.** Without it, Suit Tailor puts its own suit button in the lower right of the main menu and the quick menu (where MoreCompany's cosmetics button sits), which opens straight into the suit designer, with a 3D model you can turn. With MoreCompany installed nothing changes: the designer is still the Suits tab in its cosmetics screen.
- **Your crew's saved suits on the rack.** Every saved suit of every player in the lobby hangs on the ship's rack (after all the other suits), painted in its design and named after it, so anyone can walk up and wear it. Save a suit and it shows up; delete it, or leave, and it comes down (unless someone is wearing it). Presets aren't put up. Best with More Suits / TooManySuits, which page the rack. Setting: `Shared suits / SavedSuitsOnRack` (on by default; LethalConfig can change it in game).
- **LethalConfig** support (optional): the setting above, with its description.

## 0.2.1
- **For mod authors:** other mods can now use Suit Tailor's presets and saved suits (`SuitTailor.Api`).
- Painted suits on models that are switched off are no longer cleared from memory.
- Cleaned up the build: the DLL no longer includes debug information.

## 0.2.0
- **Custom textures**: drop black-and-white PNGs in the textures folder (there's a button for it) and tile them on any part. White takes colour 1, black colour 2, and greys blend between them. A heart and a star are included as examples.
- **Glow**: any part, and the visor, can glow in its own colours.
- **Gloves and boots** are now their own part. In presets they're the trim colour.
- **Oxygen tanks**: the tanks are one colour and the bands round them another.
- **Mask filters** take the straps (trim) colour instead of staying black.
- **Pattern dropdown**: patterns and textures are picked from a dropdown, and each part has its own size slider.
- **Random** button under the hex box for a random colour.
- In a lobby, picking a suit wears it straight away, so the *Wear this suit* button is gone. Your edits are worn too.
- The Cosmetics / Suits tabs now show on the main menu's cosmetics screen; before, they were off the top of the screen.
- The main menu's Suits tab is for making and editing suits; the suit you wear is picked in a lobby (quick menu → cosmetics).
- The Suits tab reopens on the suit you picked last, even after a restart.
- Glow uses the game's own suit material, so only the glowing parts light up.
- Share codes from 0.1.0 still work.

## 0.1.0 (2026-11-27)
First release.
- A Suits tab in MoreCompany's cosmetics screen, with a designer for the shirt, pants, straps, helmet, backpack and visor.
- Stripes, checks and a two-tone backpack, in any colours.
- Saved designs, share codes and 164 presets.
- The Tailored Suit on the ship's rack; everyone sees everyone's design in multiplayer.

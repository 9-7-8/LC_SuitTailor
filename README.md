# Suit Tailor

Design your own suit in Lethal Company (v81). Pick the colours, patterns, textures and glow for every part of the suit, put on the **Tailored Suit** from the ship's rack, and your whole crew sees your look.

![The Suits tab in MoreCompany's cosmetics screen](docs/screenshots/cosmetics-tab.jpg)

## What you get
- **A designer for six parts** of the suit: shirt, pants, straps, helmet, backpack, and gloves and boots. The visor has its own colour, tint and glow. A live preview shows every change.
- **Patterns per part**: solid, stripes (vertical, horizontal, diagonal), checkerboard, a Skeleton pattern, or your own black-and-white PNG from the textures folder. Each has two colours and a size slider.
- **Glow** on any part: both colours, one of them, or a flowing rainbow.
- **164 presets**, a **Random** button, and as many saved suits as you like. Saved suits stay across save files, mod profiles and reinstalls.
- **Share codes**: *Copy code* gives a short code (`ST1-...`), *Paste code* adds a friend's suit to yours.
- **The Tailored Suit** on the ship's rack. Whoever wears it is drawn in their own design, on dead bodies and on Masked copying them too. In a lobby, picking or editing a suit wears it straight away.
- **Everyone's saved suits on the rack** (with More Suits): they hang after all other suits, painted and named, so anyone can wear them.
- **Your custom textures are sent to the lobby**, so friends see them without having the file. Only the picture is sent, never its file name.

| Hearts on the straps | Bubblegum preset | Skeleton pattern |
|---|---|---|
| ![](docs/screenshots/hearts-straps.jpg) | ![](docs/screenshots/presets-bubblegum.jpg) | ![](docs/screenshots/skeleton.jpg) |

## What it needs
- Lethal Company v81 with BepInEx. Nothing else is required.
- **Everyone who should see the suits needs the mod**, in the same version and with the same suit mods. Players without it see the Tailored Suit as the plain orange suit.
- **MoreCompany** (optional): with it, the designer is a **Suits** tab in its cosmetics screen. Without it, Suit Tailor has its own button in the lower right of the main menu and the quick menu.
- **More Suits** (optional): needed for everyone's saved suits on the rack. **TooManySuits** gives the rack more pages.
- Works with [Crew Expendable](https://github.com/9-7-8/LC_CrewExpendable) (dead earlier crews wear your suits), [Armor Tailor](https://github.com/9-7-8/LC_ArmorTailor) (an Armor tab), DawnLib and LethalConfig.

## Settings
In the BepInEx config file (`nine78.suittailor.cfg`), or in LethalConfig in game:
- `SavedSuitsOnRack` (on): hang every player's saved suits on the rack. The host's setting decides.
- *Texture sharing*: `ShareMyTextures` and `ReceiveTextures` (both on), and size limits (256 px a side, 128 KB).
- *Memory*: how many painted suits are kept (`MaxPaintedSuits`, 16), and `CompressSuitTextures` (off).

The full table is in [DEVELOPERS.md](DEVELOPERS.md#settings).

## Install
Download the zip from [Releases](https://github.com/9-7-8/LC_SuitTailor/releases) and import it into your mod manager, or unzip it into your profile folder. It is also on [Thunderstore](https://thunderstore.io/c/lethal-company/p/9_7_8/SuitTailor/), where the version can be older.

## Known limits
- One Tailored Suit on the rack. The rack copy shows your own design.
- Up to 64 shared suits at once. Extras wait for a free place.
- A custom texture shows as a plain colour until it has arrived.
- With MoreCompany, the main-menu preview can't glow. Glow shows in a lobby.

## Testing
Played by hand with one player, and checked with automated in-game tests on two copies of the game over LAN on one PC, with and without MoreCompany. Texture sharing has not been run in the game yet. Not yet played with a second player. Want to help? See [how to test](https://9-7-8.github.io/LC_SuitTailor/test-logs/HOW-TO-TEST.html).

## Licence and credits
GPL-3.0, like Company R&D. Presets come from Company R&D's robot palettes. The Skeleton pattern's bone shapes come from [More Suits](https://github.com/x753/Lethal-Company-More-Suits)' skeleton suit by x753 (MIT; notice in [CREDITS.md](CREDITS.md), shipped in the package). With [MoreCompany](https://thunderstore.io/c/lethal-company/p/notnotnotswipez/MoreCompany/) (by notnotnotswipez) the designer is built into its cosmetics screen, and without it Suit Tailor's own button sits where MoreCompany's does (our own code and picture); the Tailored Suit is added the way More Suits adds suits.

Developers: how it works, the patched game methods, the API and the test runs are in [DEVELOPERS.md](DEVELOPERS.md).

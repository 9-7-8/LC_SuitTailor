# Suit Tailor

A Lethal Company (v81) BepInEx mod for designing your own suit: a **Suits** tab in MoreCompany's cosmetics screen, and one **Tailored Suit** on the ship's rack that each player wears in their own design. This README is for developers and modders: what the mod does, how it works, every game method it patches and how it has been tested.

- **Player page (Thunderstore README):** [release/README.md](release/README.md)
- **Thunderstore:** [9_7_8-SuitTailor](https://thunderstore.io/c/lethal-company/p/9_7_8/SuitTailor/) (0.1.0 and 0.2.0 on 2026-11-27, 0.2.1 on 2026-11-28)
- **Changelog:** [release/CHANGELOG.md](release/CHANGELOG.md)
- **Licence:** GPL-3.0 ([LICENSE](LICENSE))
- **Plugin GUID:** `nine78.suittailor`, version 0.2.1. Hard dependency: MoreCompany (`me.swipez.melonloader.morecompany`). Soft dependency (load order only): More Suits (`x753.More_Suits`).

![The Suits tab in MoreCompany's cosmetics screen](docs/screenshots/cosmetics-tab.jpg)

## What it does

- **A designer for six parts** of the suit: shirt, pants (or *Same as shirt*), straps (also the mask's air filters), helmet, backpack (tanks and the bands round them), and gloves and boots. The visor gets its own colour, tint strength and glow.
- **Colours** from a colour square and hue bar, a hex box, or *Random*.
- **Patterns per part**, picked from a dropdown: solid, vertical, horizontal, diagonal-left and diagonal-right stripes, checkerboard and *Texture*; the backpack also has *Tanks + bands* (tanks one colour, the bands round them another). A *Rainbow* pattern exists only in presets (the editor shows it but can't pick it). Each part has its own size slider (stripes or tiles per body height, default 28).
- **Custom textures:** black-and-white PNGs in a textures folder (a button opens it) tile on any part. White takes colour 1, black colour 2, greys blend, transparent counts as black. A heart and a star are written there as examples the first time. A player who lacks a texture sees that part in colour 1.
- **Glow:** any part, and the visor, can glow in its own colours (an emission texture on the game's suit material).
- **Saved designs** in `%USERPROFILE%/AppData/LocalLow/ZeekerssRBLX/Lethal Company/SuitTailor/designs.json` (Unity's `Application.persistentDataPath`), so they survive new saves, other mod profiles and reinstalls. The Suits tab reopens on the suit picked last.
- **Share codes:** *Copy code* puts `ST1-<base64url>` on the clipboard; *Paste code* adds it to *My suits*. 0.1.0 and 0.2.0 codes still read.
- **164 presets**, one per Company R&D robot paint job, kept in their own folder and never changed (*Save copy* to edit one).
- **The Tailored Suit** on the ship's rack. Whoever wears it is drawn in their own worn design; everyone with the mod sees everyone's design, including on dead bodies and on Masked copying a player. In a lobby, picking or editing a suit wears it straight away. The main menu's Suits tab only makes and edits suits.
- **An API for other mods** (`SuitTailor.Api`, used by Crew Expendable): get designs as share codes, paint one onto a renderer.

Players without the mod see the Tailored Suit as the plain orange suit.

| Hearts on the straps | Bubblegum preset | Icy Blue preset | Heart texture |
|---|---|---|---|
| ![](docs/screenshots/hearts-straps.jpg) | ![](docs/screenshots/presets-bubblegum.jpg) | ![](docs/screenshots/presets-icy-blue.jpg) | ![](docs/screenshots/texture-heart.jpg) |

### Configuration

None. The mod has no BepInEx config entries (no `Config.Bind` calls), so there is nothing for LethalConfig to show. Everything is chosen in the Suits tab and saved in `designs.json`.

## How it works

### Files and classes

| File | Class | Job |
|---|---|---|
| `src/SuitTailor/Plugin.cs` | `Plugin` | Entry point. Loads the region map, presets, saved designs and textures, then applies Harmony patches **class by class** (`CreateClassProcessor(t).Patch()` in a try/catch per class, so one patch the game no longer matches can't stop the rest). Creates a hidden `DontDestroyOnLoad` object with a `Pump`. |
| `src/SuitTailor/Api.cs` | `Api` | Public interface for other mods. Names and parameters are frozen so mods can find them by reflection. |
| `src/SuitTailor/Designs/Design.cs`, `Design.ShareCode.cs` | `Design` | A design (name, six parts, visor colour/alpha/glow, pants-match flag), and its share code: `ST1-` + base64url of a versioned byte layout (version 3 now; versions 1 and 2 still parse). `LookKey()` is the code without the name, used as the paint cache key. |
| `src/SuitTailor/Designs/Part.cs`, `Pattern.cs` | `Part`, `Pattern` | One part of a design (pattern, two colours, glow, stripe size, texture name); the pattern numbers stored in share codes. |
| `src/SuitTailor/Designs/PresetJson.cs` | `PresetJson`, `PresetPartJson` | The shape of the embedded `presets.json`. |
| `src/SuitTailor/Designs/Library.cs` | `Library` | Presets (embedded `presets.json`) and the player's saved designs and worn design (`designs.json`, Newtonsoft.Json). Raises `WornChanged` when the worn design changes. |
| `src/SuitTailor/Painting/RegionMap.cs` | `RegionMap` | Reads the embedded `regions.bin`: each texel's part and body coordinates. |
| `src/SuitTailor/Painting/Painter.cs` (+ `Painter.Template.cs`, `.Preview.cs`, `.Materials.cs`, `.Paint.cs`) | `Painter` | Paints 1024×1024 suit textures from designs on a worker thread (`Task.Run`, `Painter.Paint.cs`), plus a 512×512 emission texture when anything glows. Keeps the vanilla texture's folds and shading by scaling each texel's luminance (`Painter.Template.cs` reads the vanilla texture back once). Caches up to 16 painted materials (about 5 MB each), trimming the least recently used ones that no `SkinnedMeshRenderer` still uses (`Painter.cs`). Separate live-preview job for the designer (`Painter.Preview.cs`). Texture and shader-keyword setup, including the glow variant, in `Painter.Materials.cs`. |
| `src/SuitTailor/Painting/PixelMath.cs` | `PixelMath` | Pure colour and number helpers used by the worker threads. |
| `src/SuitTailor/Painting/Textures.cs` | `Textures` | The textures folder next to `designs.json`: creates it with the two examples, loads every PNG (up to 1024 px a side) as greyscale for the Texture pattern. |
| `src/SuitTailor/Painting/Pump.cs` | `Pump` | `Update` finishes paint jobs each frame. |
| `src/SuitTailor/Resources/regions.bin` | (data) | Gzipped map from texel to part (10 regions) plus each texel's body coordinates, so stripes run straight around the body. Built by `tools/bake_regions.py`. |
| `src/SuitTailor/Suits/Suits.cs` | `Suits` | Registers the Tailored Suit unlockable and applies designs to players, the rack suit, dead bodies and Masked. |
| `src/SuitTailor/Suits/SuitPatches.cs` | `RegisterSuitPatch`, `SwitchSuitPatch`, `RackSuitPatch`, `DeadBodyPatch`, `MaskedSuitPatch` | The game patches (below), one class per patched method. |
| `src/SuitTailor/Network/Net.cs` | `Net` | Shares everyone's worn design over Netcode named messages (below). |
| `src/SuitTailor/UI/TailorTab.cs` (+ `.Layout.cs`, `.List.cs`, `.Editor.cs`, `.PatternDropdown.cs`, `.Actions.cs`) | `TailorTab` | The Suits tab built into MoreCompany's `CosmeticsScreen`: Cosmetics/Suits tab buttons (`TailorTab.cs`), building the panel (`Layout`), folder list and wearing what's picked (`List`), part editor (`Editor`), pattern dropdown (`PatternDropdown`), new/save/delete/copy/paste (`Actions`). Previews on MoreCompany's display model. |
| `src/SuitTailor/UI/CosmeticGuiPatch.cs` | `CosmeticGuiPatch` | Adds the tab after MoreCompany builds its cosmetics screen. |
| `src/SuitTailor/UI/Ui.cs`, `UiButton.cs`, `ColorPicker.cs` | `Ui`, `UiButton`, `ColorPicker` | uGUI helpers (rectangles, buttons, inputs, sliders, scroll lists) and the colour square / hue bar / hex picker. |
| `src/SuitTailor/UI/Widgets/` | `Ticker`, `WheelStep`, `ArrowKeys` | Small components: the tab's per-frame work, mouse-wheel stepping by rows, arrow-key stepping through the list. |

### Flow

1. **Start-up (`Plugin.Awake`):** read `regions.bin`, presets, `designs.json`, the textures folder; hook `Library.WornChanged` to `Suits.ApplyAll`; patch.
2. **Cosmetics screen:** after MoreCompany's `CosmeticRegistry.SpawnCosmeticGUI`, `TailorTab.Attach` finds `CosmeticsScreen` and adds the tabs and panel (once). On the main menu MoreCompany's display model's material is the paint template; in a lobby the game's own suit material is used (MoreCompany's menu copy can't glow, its shader lacks the variants).
3. **Ship load (`StartOfRound.Start`):** the prefix copies the first already-unlocked suit into a new `UnlockableItem` named "Tailored Suit" (fresh material instance) and appends it to `unlockablesList`, once per game launch, at low Harmony priority so More Suits adds its suits first. Its index is the same on every machine that has the same suit mods. The postfix starts networking and paints the rack suit.
4. **Wearing:** after `UnlockableSuit.SwitchSuitForPlayer` with the Tailored Suit's index, the player's LOD0/1/2 and arms renderers get that player's painted material (the local player's own worn design; other players' designs from `Net`, or the default design if none has arrived). Painting is asynchronous: the material is set by callback once the worker thread finishes.
5. **Rack, bodies, Masked:** `PositionSuitsOnRack` repaints the rack suit in the local player's design; `SpawnDeadBody` repaints the body; `MaskedPlayerEnemy.SetSuit` paints a Masked in the design of the player it mimics.

### Networking (host vs client)

Two Netcode named messages, both `ReliableFragmentedSequenced`, payload a string:

- `SuitTailor.Mine` (client → host): the client's worn share code, sent at ship load and whenever the worn design changes.
- `SuitTailor.Table` (host → clients): `clientId=code` entries separated by `;`. The host sends one entry to every other client when someone's design changes, and the whole table to a player who joins.

The host keeps the table and drops a player's entry when they disconnect. Codes longer than 200 characters or that don't parse are ignored. No `NetworkObject`, no RPCs and no prefab registration, so nothing changes the network prefab list. A player without the mod never sends a code and is drawn in the default design by those who have it; they see the Tailored Suit as the plain orange suit. Each machine paints locally from the codes; no textures are sent.

### Integrations

- **MoreCompany** (hard): the designer lives in its cosmetics screen. Built against MoreCompany with a publicized reference (`CosmeticRegistry.cosmeticGUIGlobalScale`).
- **More Suits** (soft): only orders loading, so More Suits' suits keep their places before the Tailored Suit is appended. Also used alongside TooManySuits.
- **Crew Expendable** calls `SuitTailor.Api` to dress dead earlier crews in presets or saved designs.
- **LethalConfig:** not used, since there are no config entries.

### `SuitTailor.Api`

```csharp
public const string SuitName;                          // "Tailored Suit"
public static string[] GetDesigns(bool includeSaved);  // preset share codes, plus this PC's saved suits if includeSaved
public static bool Paint(Renderer renderer, string code); // paints soon after; false if the code can't be read or the game's suit hasn't loaded
```

Call from the main thread.

## Patched game methods

7 Harmony patches on 6 methods, generated on 2026-12-02 from the release DLL in `release/SuitTailor-0.2.1.zip` with a Mono.Cecil inventory of every Harmony attribute, manual `Harmony.Patch` call and MonoMod hook, then checked against the source. There are no transpilers, no prefixes that skip the original, no manual patches and no MonoMod hooks.

| Type::Method | Patch kind | Can skip original? | Why |
|---|---|---|---|
| `StartOfRound::Start` | Prefix (`RegisterSuitPatch`, priority Low) | No (returns void) | Appends the Tailored Suit to `unlockablesList` before the ship's suits are spawned, after More Suits has added its own. Also takes the game's suit material as the paint template. |
| `StartOfRound::Start` | Postfix (`RegisterSuitPatch`) | No | Registers the named-message handlers and join/leave callbacks, sends this player's design, paints the rack suit. |
| `UnlockableSuit::SwitchSuitForPlayer` | Postfix (`SwitchSuitPatch`) | No | When the new suit is the Tailored Suit, paints that player in their design. |
| `StartOfRound::PositionSuitsOnRack` | Postfix (`RackSuitPatch`) | No | Suits are re-hung after they spawn or one is bought; repaints the rack copy in the local design. |
| `GameNetcodeStuff.PlayerControllerB::SpawnDeadBody` | Postfix (`DeadBodyPatch`) | No | Paints the new body in the player's design. |
| `MaskedPlayerEnemy::SetSuit` | Postfix (`MaskedSuitPatch`) | No | A Masked copying a player in the Tailored Suit gets that player's design. |
| `MoreCompany.Cosmetics.CosmeticRegistry::SpawnCosmeticGUI` | Postfix (`CosmeticGuiPatch`) | No | MoreCompany method, not the game's: adds the Suits tab to its cosmetics screen. |

Other game state it touches without patching: `StartOfRound.unlockablesList`, `UnlockableSuit.suitRenderer` / `syncedSuitID`, the player's `thisPlayerModel*` renderers, `DeadBodyInfo` renderers, `MaskedPlayerEnemy.rendererLOD0-2`, `NetworkManager.CustomMessagingManager` and its client connect/disconnect callbacks.

## Building

- **Requirements:** .NET SDK, the game installed in the default Steam folder, and a Thunderstore Mod Manager profile with BepInEx and MoreCompany (the csproj reads them from the `HomeBase-dev` profile; change `Profile` and `GameManaged` for your machine). `BepInEx.AssemblyPublicizer.MSBuild` publicizes `Assembly-CSharp` and MoreCompany at build time.
- **Build:** `dotnet build -c Release` in `src/SuitTailor`. After each build the `DeployToProfile` target copies the DLL into a test profile (`TestProfile` in the csproj, `CE-SelfTest-Mods`), and does nothing if `Lethal Company.exe` is running. To build without installing anywhere, change `TestProfile` or build with `-p:TestProfile=<scratch folder>`.
- **Configurations:** Debug and Release compile the same code. This mod has no test code, `#if DEBUG` blocks or self-test; Release (no PDB, so no local paths in the DLL) is what ships.
- **Packaging:** `python -I tools/package_release.py` builds `release/SuitTailor-<version>.zip` (manifest, icon, `release/README.md`, `release/CHANGELOG.md`, LICENSE, `plugins/SuitTailor/SuitTailor.dll`). It first decompiles the Release DLL with `ilspycmd` and **refuses to package** if it finds test-code patterns (`SelfTest`, `smoketest`, a `*Test*` class, `GetCommandLineArgs`, `GetEnvironmentVariable`, `TestLog`); `python -I tools/package_release.py --check <dll>` runs only that check. It also checks that `Plugin.cs` and the csproj agree on the version and that no private names are in the package.
- **Data files:**
  - `python -I tools/bake_regions.py` rebuilds `Resources/regions.bin` from the player model in your game install (needs `pip install UnityPy`).
  - `python -I tools/make_presets.py` rebuilds `Resources/presets.json` from Company R&D's `palettes.json` (panels → suit, metal → helmet, trim → straps, visor = trim translucent, backpack = metal + trim).
  - `python -I tools/paint_preview.py OUTDIR` and `tools/render_preview.py` render suits without the game; `tools/make_example_textures.py` makes the heart and star.
- **Logs:** lines tagged `[ST]` in the profile's `BepInEx/LogOutput.log`.

## Testing

Lethal Company v81, on one Windows PC. **No human multiplayer play has been done yet**, so anything between two players is untested by people. 0.1.0 and 0.2.0 were played by hand alone. Suit Tailor has no automated check of its own; 0.2.1's `SuitTailor.Api` was exercised by [Crew Expendable](https://github.com/9-7-8/LC_CrewExpendable)'s automated in-game self-test, which checks that more than 100 presets can be read through the API, that some bodies wear a Suit Tailor design and some don't, and that every body given a design is really painted with it. Those are our own automated checks, not proof that it has been tested.

**Help test it with two players:** [how to test](https://9-7-8.github.io/LC_SuitTailor/test-logs/HOW-TO-TEST.html) gives the mods to install, who does what, and where to send the logs. The manual checklist is in [TESTING.md](TESTING.md).

**Automated two-client LAN checks** ([test-logs/](test-logs/)): two copies of the game on one PC over LAN, driven by a test plugin that is never part of a release. They catch basic multiplayer errors; they are not human play.
- [2026-12-02, Suit Tailor 0.2.1 + MoreCompany](test-logs/2026-12-02-automated-2client-lan/summary.md): PASS. Both sides logged one `NullReferenceException` at the main menu and one ragdoll "Invalid Destroy" error, which showed up in every session that day, including one with only BepInEx and Collider Fix.
- [2026-12-02, combined pack](test-logs/2026-12-02-automated-2client-lan-combined-pack/summary.md): the client could not join because of the Diversity v81 Patch 81.1.0, not this mod.

### Not tested

- Anything with a second human player: seeing each other's designs, players joining late, a player without the mod seeing the plain orange suit, and share codes passed between two people.
- Designs on dead player bodies and on Masked copying a player, in a real game.
- Each 0.2.0 feature on its own (custom textures, gloves and boots, tank bands, mask filters, Random). Only glow and the main-menu tab are recorded as checked.
- Changing suits from the quick menu mid-game, and the suit on the rack alongside More Suits or TooManySuits (they were installed in the full-pack test, which checked suits on bodies, not the rack).

<details><summary>Every test run</summary>

These are our own automated checks, plus hand play where the rows say so, all with one player. Nobody has played it in multiplayer yet.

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

</details>

## Known limits

- The Tailored Suit's place in the unlockables list must match between host and clients. It is appended after the other suits, so everyone needs the same suit mods (as with any suit mod).
- One Tailored Suit on the rack; the rack copy always shows the local player's design.
- Players without the mod see the plain orange suit; textures a player doesn't have show as that part's colour 1.
- Painting takes a moment on a worker thread; a player can show the previous material briefly.
- The main menu's preview uses MoreCompany's display model, which can't glow; glow shows in a lobby.
- The region map is baked from the v81 player model. If the game's suit texture layout changes, `regions.bin` must be rebuilt.
- MoreCompany is required: without its cosmetics screen there is no designer.

## Licence and credits

GPL-3.0, like Company R&D. Presets come from Company R&D's robot palettes. The designer is built into [MoreCompany](https://thunderstore.io/c/lethal-company/p/notnotnotswipez/MoreCompany/)'s cosmetics screen by notnotnotswipez; the Tailored Suit is added the way More Suits adds suits.

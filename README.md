# Suit Tailor

A Lethal Company (v81) BepInEx mod for designing your own suit: a **Suits** tab in MoreCompany's cosmetics screen (or, without MoreCompany, its own button and screen), one **Tailored Suit** on the ship's rack that each player wears in their own design, and every player's saved suits hung on the rack for anyone to wear. This README is for developers and modders: what the mod does, how it works, every game method it patches and how it has been tested.

- **Player page (Thunderstore README):** [release/README.md](release/README.md)
- **Thunderstore:** [9_7_8-SuitTailor](https://thunderstore.io/c/lethal-company/p/9_7_8/SuitTailor/) (0.1.0 and 0.2.0 on 2026-11-27, 0.2.1 on 2026-11-28)
- **Changelog:** [release/CHANGELOG.md](release/CHANGELOG.md)
- **Licence:** GPL-3.0 ([LICENSE](LICENSE))
- **Plugin GUID:** `nine78.suittailor`, version 0.6.2. Soft dependencies: MoreCompany (`me.swipez.melonloader.morecompany`; with it the designer is a tab in its screen, without it Suit Tailor builds its own), More Suits (`x753.More_Suits`, load order only), LethalConfig (`ainavt.lc.lethalconfig`), DawnLib (`com.github.teamxiaolan.dawnlib`, load order and its unlockables list). Only BepInEx is required.

![The Suits tab in MoreCompany's cosmetics screen](docs/screenshots/cosmetics-tab.jpg)

## What it does

- **A designer for six parts** of the suit: shirt, pants (or *Same as shirt*), straps (also the mask's air filters), helmet, backpack (tanks and the bands round them), and gloves and boots. The visor gets its own colour, tint strength and glow.
- **Colours** from a colour square and hue bar, a hex box, or *Random*.
- **Patterns per part**, picked from a dropdown: solid, vertical, horizontal, diagonal-left and diagonal-right stripes, checkerboard, *Texture* and (0.3.1) *Skeleton* on the shirt, pants and gloves and boots; the backpack also has *Tanks + bands* (tanks one colour, the bands round them another). A *Rainbow* pattern exists only in presets (the editor shows it but can't pick it). Each part has its own size slider (stripes or tiles per body height, default 28).
- **Skeleton pattern** (0.3.1): bones in colour 1 (*Bones*) on colour 2 (*Suit*): ribs, spine and arm bones on the shirt, pelvis and leg bones on the pants, hand bones on the gloves. The mask (`Resources/skeleton.bin`, `Painting/SkeletonMask.cs`) is one byte per texel, laid out like `regions.bin`; `tools/make_skeleton.py` makes it from More Suits' MIT-licensed `Skeleton.png` (x753), keeping only near-white texels on those three parts. Share codes store it as pattern 9; 0.3.0 and older read it as solid colour 1.
- **Custom textures:** black-and-white PNGs in a textures folder (a button opens it) tile on any part. White takes colour 1, black colour 2, greys blend, transparent counts as black. A heart and a star are written there as examples the first time. Since 0.6.0 everyone in the lobby sees them: each texture a worn or shared design uses is sent to the other players (see *Texture sharing* below). A player who opts out, or is on an older version, sees that part in colour 1.
- **Glow:** any part, and the visor, can glow in its own colours (an emission texture on the game's suit material). On a two-colour pattern a button picks which colour glows: both, colour 1 or colour 2 (`Part.GlowOn`, 0.3.1; stored in the top two bits of the part's pattern byte in share codes, so old codes read as *both*; 0.3.0 and older read a one-colour glow part as solid colour 1). Painting weighs each texel's share of colour 1 (`a1` in `Painter.Paint.cs`) and scales the glow by it, or by 1 - a1.
- **Rainbow glow** (0.4.0): the same button's last choice, *Rainbow*, makes the whole part glow in a rainbow that flows up the suit. `GlowOn.Rainbow` is the value 3 in those two bits, which 0.3.1-0.3.2 read as *both*, so players on those versions see the part glow in its own colours; no new share-code version. Painting records each rainbow glow texel's strength and place on the rainbow (`Painter.Paint.cs`, `RainbowTexels`), and `Painter.Rainbow.cs` recolours those texels of the glow texture 15 times a second (one trip round the colours every 4 s). Only the glow texture changes: the suit keeps the game's own shader, normal map and shading. One readable glow texture per painted design (about 2.4 MB more than a fixed glow), shared by everyone wearing it.
- **Saved designs** in `%USERPROFILE%/AppData/LocalLow/ZeekerssRBLX/Lethal Company/SuitTailor/designs.json` (Unity's `Application.persistentDataPath`), so they survive new saves, other mod profiles and reinstalls. The Suits tab reopens on the suit picked last.
- **Share codes:** *Copy code* puts `ST1-<base64url>` on the clipboard; *Paste code* adds it to *My suits*. 0.1.0 and 0.2.0 codes still read.
- **164 presets**, one per Company R&D robot paint job, kept in their own folder and never changed (*Save copy* to edit one).
- **The Tailored Suit** on the ship's rack. Whoever wears it is drawn in their own worn design; everyone with the mod sees everyone's design, including on dead bodies and on Masked copying a player. In a lobby, picking or editing a suit wears it straight away. The main menu's Suits tab only makes and edits suits.
- **Shared suits on the rack** (0.3.0): every saved design (not presets) of every player in the lobby hangs on the ship's rack after all other suits, painted and named after the design, so anyone can wear it. Saving one puts it up; deleting it or leaving takes it down, unless someone is wearing it. Setting `Shared suits / SavedSuitsOnRack` (default on).
- **Works without MoreCompany** (0.3.0): a button in the lower right of the main menu and of the quick menu (where MoreCompany puts its cosmetics button, same size and place, our own picture) opens Suit Tailor's own screen straight into the designer, with a 3D preview you drag to turn.
- **An API for other mods** (`SuitTailor.Api`, used by Crew Expendable): get designs as share codes, paint one onto a renderer; since 0.5.0, add a tab next to Suits (`AddTab`, used by [Armor Tailor](https://github.com/9-7-8/LC_ArmorTailor)). Armor Tailor also reuses the designer's internal parts through `InternalsVisibleTo("ArmorTailor")`.

Players without the mod see the Tailored Suit as the plain orange suit.

| Hearts on the straps | Bubblegum preset | Icy Blue preset | Heart texture |
|---|---|---|---|
| ![](docs/screenshots/hearts-straps.jpg) | ![](docs/screenshots/presets-bubblegum.jpg) | ![](docs/screenshots/presets-icy-blue.jpg) | ![](docs/screenshots/texture-heart.jpg) |

| Without MoreCompany: the button in the quick menu | and the screen it opens | Skeleton pattern |
|---|---|---|
| ![](docs/screenshots/own-button.jpg) | ![](docs/screenshots/own-screen.jpg) | ![](docs/screenshots/skeleton.jpg) |

### Configuration

One entry, `nine78.suittailor.cfg` (`Config/Settings.cs`), shown in LethalConfig if it's installed (`Config/LethalConfigSupport.cs`, soft dependency, changes apply live):

| Section / key | Default | What it does |
|---|---|---|
| `Shared suits` / `SavedSuitsOnRack` | `true` | Hang every player's saved suits on the rack. The host's setting decides what goes up; each player's own setting decides whether they offer their suits. |
| `Texture sharing` / `ShareMyTextures` | `true` | Send the custom textures your suits use to the other players. Off: they see those parts in colour 1. |
| `Texture sharing` / `ReceiveTextures` | `true` | Download and show other players' textures. Off: nothing is downloaded for you (a host still passes textures on). |
| `Texture sharing` / `MaxTextureSide` | `256` (16-1024) | Your textures are scaled down to fit this many pixels a side before they're sent; bigger ones that arrive are scaled down to it. |
| `Texture sharing` / `MaxTextureKB` | `128` (8-1024) | Largest texture sent or accepted, compressed. Bigger: not sent, or refused on arrival. |
| `Texture sharing` / `DiskCache` | `true` | Keep received textures in `SuitTailor/texture-cache` (at most 200 files), so they aren't downloaded again. |
| `Memory` / `PaintRackSuitsWhenSeen` | `true` | 0.6.1. Paint a shared rack suit only once its rack page is showing or someone wears it; in orbit, give the paint back after 45 seconds unneeded. Off: every shared suit is painted when it's shared and kept (0.6.0's way). |
| `Memory` / `MaxPaintedSuits` | `16` (4-128) | 0.6.1. Painted suits kept in memory; above it, the least recently used ones that nothing shows are destroyed. Suits in use are never dropped. |
| `Memory` / `CompressSuitTextures` | `false` | 0.6.1. `Texture2D.Compress` (DXT1) on each painted suit: about 0.7 MB instead of 5.6 MB. Off until compared in the game. Never the preview or a rainbow glow. |

Designs themselves are chosen in the designer and saved in `designs.json`.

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
| `src/SuitTailor/Painting/RegionMap.cs` | `RegionMap` | Reads the embedded `regions.bin` when the first suit template is set: each texel's part, and the body coordinates of the painted texels in texel order (3 MB; no per-texel index table since 0.6.1). |
| `src/SuitTailor/Painting/Painter.cs` (+ `Painter.Template.cs`, `.Preview.cs`, `.Materials.cs`, `.Paint.cs`) | `Painter` | Paints 1024×1024 suit textures from designs on a worker thread (`Task.Run`, `Painter.Paint.cs`), plus a 512×512 emission texture when anything glows. Keeps the vanilla texture's folds and shading by scaling each texel's luminance (`Painter.Template.cs` reads the vanilla texture back once). `Painter.cs` holds the cache: one material and its textures per look, named `SuitTailor suit <8 hex digits>` / `SuitTailor_<digits>` / `SuitTailor_<digits>_glow` (a hash of the look, so memory tools and other mods can tell designs apart). Requests wait in a queue: two paint jobs run at a time and one finished job a frame becomes a texture (0.6.1; before, a lobby with N shared designs started N jobs at once). Textures are uploaded non-readable, 5.6 MB each with mipmaps (1.4 MB more for a glow). Above `MaxPaintedSuits` it destroys the least recently used ones that no `SkinnedMeshRenderer` and no rack slot uses, checked when a suit is painted or released and every 10 seconds while over the limit (not every frame). Separate live-preview job for the designer (`Painter.Preview.cs`): its two textures stay readable while you edit, and five seconds after the last edit their system-memory copy (7 MB) is let go. Texture and shader-keyword setup, including the glow variant, in `Painter.Materials.cs`. |
| `src/SuitTailor/Painting/PixelMath.cs` | `PixelMath` | Pure colour and number helpers used by the worker threads. |
| `src/SuitTailor/Painting/Textures.cs` | `Textures` | The textures folder next to `designs.json`: creates it with the two examples, loads every PNG (up to 1024 px a side) as greyscale for the Texture pattern. |
| `src/SuitTailor/Painting/Pump.cs` | `Pump` | The one per-frame hook: `Update` runs `Painter.Pump`, `TexShare.Tick`, `SharedSuits.Tick` and `WearAgainOnJoin.Tick`. |
| `src/SuitTailor/Resources/regions.bin` | (data) | Gzipped map from texel to part (10 regions) plus each texel's body coordinates, so stripes run straight around the body. Built by `tools/bake_regions.py`. |
| `src/SuitTailor/Suits/Suits.cs` | `Suits` | Registers the Tailored Suit unlockable and applies designs to players, the rack suit, dead bodies and Masked. |
| `src/SuitTailor/Suits/SuitPatches.cs` | `RegisterSuitPatch`, `SwitchSuitPatch`, `WearAgainPatch`, `RackSuitPatch`, `SyncSuitsPatch`, `DeadBodyPatch`, `MaskedSuitPatch`, `MaskedOutsidePatch` | The game patches (below), one class per patched method. |
| `src/SuitTailor/Suits/WearAgainOnJoin.cs` | `WearAgainOnJoin`, `SuitChosenPatch` | With Suit Saver: remembers the shared suit last put on and puts it back on once the host has hung it. |
| `src/SuitTailor/Compat/DawnLibCompat.cs` | `DawnLibCompat` | The only code that names DawnLib's types: registers the shared suit slots with it so it doesn't warn about them. |
| `src/SuitTailor/Network/Net.cs` | `Net` | Shares everyone's worn design over Netcode named messages (below). |
| `src/SuitTailor/Network/TexShare.cs` | `TexShare` | Sends custom textures to the other players (0.6.0): ids from the pixels, chunked transfer through the host, memory and disk cache (below). |
| `src/SuitTailor/UI/TailorTab.cs` (+ `.Layout.cs`, `.List.cs`, `.Editor.cs`, `.PatternDropdown.cs`, `.Actions.cs`) | `TailorTab` | The Suits tab built into MoreCompany's `CosmeticsScreen`: Cosmetics/Suits tab buttons (`TailorTab.cs`), building the panel (`Layout`), folder list and wearing what's picked (`List`), part editor (`Editor`), pattern dropdown (`PatternDropdown`), new/save/delete/copy/paste (`Actions`). Previews on MoreCompany's display model. |
| `src/SuitTailor/Compat/MoreCompanyUi.cs` | `MoreCompanyUi` | The only code that names MoreCompany's types (NoInlining, run only when it's installed). Patches `CosmeticRegistry.SpawnCosmeticGUI` by hand and adds the Suits tab. |
| `src/SuitTailor/UI/OwnMenu.cs` | `OwnMenu`, `OwnMenuMainMenuPatch`, `OwnMenuQuickMenuPatch` | Without MoreCompany: the lower-right button and Suit Tailor's own screen, on the main menu (own overlay canvas, x2 scale like MoreCompany's) and in the quick menu (`Systems/UI/Canvas`, x0.9, shown only while the quick menu is open). |
| `src/SuitTailor/UI/PreviewModel.cs` | `PreviewModel` | The own screen's 3D model: a copy of the Masked enemy prefab's player model (mask, scripts, colliders and physics removed), standing at y = -2400 with its own camera and HDRP lights, drawn into a RenderTexture; drag to turn. |
| `src/SuitTailor/Suits/SharedSuits.cs` | `SharedSuits` | Shared suits: 64 extra unlockable slots appended on every machine, the host's slot table, hanging and taking down rack suits, painting each slot. |
| `src/SuitTailor/Config/` | `Settings`, `LethalConfigSupport` | The config entry and the optional LethalConfig registration (reflection only). |
| `src/SuitTailor/Painting/SkeletonMask.cs`, `Resources/skeleton.bin` | `SkeletonMask` | The Skeleton pattern's bone mask (built by `tools/make_skeleton.py`; credits in `CREDITS.md`). |
| `src/SuitTailor/Resources/button.png` | | The button picture: the mod icon on a transparent background (`tools/make_button.py`). |
| `src/SuitTailor/Tests/` | `SelfTest`, `UiTest` | Debug-only in-game self-tests (`--st-selftest`, `--st-ui`); never compiled into Release. |
| `src/SuitTailor/UI/Ui.cs`, `UiButton.cs`, `ColorPicker.cs` | `Ui`, `UiButton`, `ColorPicker` | uGUI helpers (rectangles, buttons, inputs, sliders, scroll lists) and the colour square / hue bar / hex picker. |
| `src/SuitTailor/UI/Widgets/` | `Ticker`, `WheelStep`, `ArrowKeys` | Small components: the tab's per-frame work, mouse-wheel stepping by rows, arrow-key stepping through the list. |

### Flow

1. **Start-up (`Plugin.Awake`):** read presets, `designs.json`, the textures folder (`regions.bin` is read with the first suit template, `skeleton.bin` with the first Skeleton pattern painted); hook `Library.WornChanged` to `Suits.ApplyAll`; patch.
2. **Designer:** without MoreCompany, `OwnMenu` builds the button and screen after `MenuManager.Start` (main menu) and `QuickMenuManager.Start` (lobby), and `TailorTab.AttachOwn` fills the screen with the designer (no Cosmetics/Suits tabs). With MoreCompany, after its `CosmeticRegistry.SpawnCosmeticGUI`, `TailorTab.Attach` finds `CosmeticsScreen` and adds the tabs and panel (once). On the main menu MoreCompany's display model's material is the paint template; in a lobby the game's own suit material is used (MoreCompany's menu copy can't glow, its shader lacks the variants).
3. **Ship load (`StartOfRound.Start`):** the prefix copies the first already-unlocked suit into a new `UnlockableItem` named "Tailored Suit" (fresh material instance) and appends it to `unlockablesList`, once per game launch, at low Harmony priority so More Suits adds its suits first. Its index is the same on every machine that has the same suit mods. The postfix starts networking and paints the rack suit.
4. **Wearing:** after `UnlockableSuit.SwitchSuitForPlayer` with the Tailored Suit's index, the player's LOD0/1/2 and arms renderers get that player's painted material (the local player's own worn design; other players' designs from `Net`, or the default design if none has arrived). Painting is asynchronous: the material is set by callback once the worker thread finishes.
5. **Shared suits:** `SharedSuits.Register` (in the same `StartOfRound.Start` prefix) appends 64 slots ("Shared suit N", clones of the default suit, never unlocked, so the game never spawns or saves them) after every other suit. Each player sends their saved share codes to the host (`SuitTailor.Saved`) at join and after each save or delete. Every 3 seconds the host frees slots nobody offers or wears, fills free ones, spawns a rack suit (`suitPrefab`, `syncedSuitID` = slot) for each new one and despawns the old, then sends the table (`SuitTailor.Slots`) and calls `SyncSuitsServerRpc` so the rack is re-hung. Every machine names each slot after its design and paints the slot's own `suitMaterial`, so the game's own code draws the rack suit, the wearers and Masked correctly. More Suits / TooManySuits sort the rack by ID, so the slots come last.
   **Painting the slots (0.6.1, `PaintRackSuitsWhenSeen`):** filling a slot no longer paints it. Four times a second `SharedSuits.Watch` marks a slot needed when its rack suit is being drawn (renderer enabled and object active: with TooManySuits, the page that is showing), when a player wears it, or when a Masked wears it; `SwitchSuitForPlayer` and `MaskedPlayerEnemy.SetSuit` mark it at once. A needed slot is painted (`Painter.Request`), and until the paint arrives it keeps the plain suit material. In orbit (`inShipPhase`) a slot not needed for 45 seconds goes back to the plain material and the painter may free its textures; never on a moon, where a body can still wear it. A slot whose design is replaced while painted is repainted straight away.
   **After joining (0.5.1, only with Suit Saver installed):** Suit Saver looks up the last suit by name once, right after connecting, before the host has hung the joining player's shared suits. `WearAgainOnJoin` keeps the share code of the last shared suit chosen on the rack (`SwitchSuitToThis` postfix, `lastShared` in designs.json). In a new lobby it waits up to 2 minutes for that design's slot and rack suit, wears it through `SwitchSuitForPlayer` and `SwitchSuitServerRpc`, and puts it on again if the host's join-time suit sync undoes it within 10 seconds. Choosing any suit by hand cancels it.
6. **Rack, bodies, Masked:** `PositionSuitsOnRack` repaints the rack suit in the local player's design; `SpawnDeadBody` repaints the body; `MaskedPlayerEnemy.SetSuit` notes which suit a Masked got; if it is the Tailored Suit, the Masked wears exactly the material on the mimicked player's model (or, if that player isn't painted yet, their design from the painter). The game sets the suit before `mimickingPlayer` when a Masked takes a player, so the `SetEnemyOutside` postfix (called right after) paints it again; each paint job is numbered and only the latest counts, and a design arriving later for that player repaints Masked copying them. A Masked copying nobody keeps the game's plain suit. The design is always looked up from the mimicked player (`Suits.DesignFor`: the local player's worn design, or that player's code from `Net` by client id); an empty player slot (neither controlled nor dead) resolves to nothing, since its stale client id could name someone else. A Masked wearing a shared-suit slot follows the slot's paint when it arrives or changes (`Suits.RepaintMasksInSuit`, from `SharedSuits.Show`).
7. **Clicking a suit you already wear:** the game's `UnlockableSuit.SwitchSuitToThis` does nothing when `currentSuitID` already equals the clicked suit. If the paint was lost while the ID stayed (0.3.2: a player joining reset the look), the Tailored Suit could not be put back on without changing suits first. A prefix (`WearAgainPatch`) runs the switch anyway for the Tailored Suit and the shared slots: `SwitchSuitForPlayer` (repainted by `SwitchSuitPatch`) and `SwitchSuitServerRpc`, so everyone repaints. The game's own check then skips its duplicate switch.

### Networking (host vs client)

Two Netcode named messages, both `ReliableFragmentedSequenced`, payload a string:

- `SuitTailor.Mine` (client → host): the client's worn share code, sent at ship load and whenever the worn design changes.
- `SuitTailor.Table` (host → clients): `clientId=code` entries separated by `;`. The host sends one entry to every other client when someone's design changes, and the whole table to a player who joins.
- `SuitTailor.Saved` (client → host): that player's saved share codes, one per line (only when the list changed).
- `SuitTailor.Slots` (host → clients): the shared-suit table, `slot=owner|code` lines; sent on every change and to a player who joins.

The host keeps the table and drops a player's entry when they disconnect. Codes longer than 320 characters (200 before 0.6.0) or that don't parse are ignored. No `NetworkObject`, no RPCs and no prefab registration, so nothing changes the network prefab list. A player without the mod never sends a code and is drawn in the default design by those who have it; they see the Tailored Suit as the plain orange suit. Each machine paints locally from the codes; only custom textures are sent (below).

### Texture sharing (0.6.0)

Custom textures are files on one player's PC, so before 0.6.0 a texture showed only for players with a PNG of the same name. Now:

- **Ids, not names.** Every code sent to others (`Design.NetCode()`: worn design, saved suits for the rack, `Api.GetDesigns`) names each custom texture by an id made from its pixels: `~` + the first 12 bytes of a SHA-256 of its size and grey levels, base64url (17 characters). The file name, its folder and anything else in the PNG (metadata chunks) are never sent. The built-in heart and star, if unchanged, keep their names, so older versions still show them. *Copy code* still uses names.
- **What's sent:** the texture's grey levels (the same 0-255 values painting uses), scaled down with a box filter to fit `MaxTextureSide`, deflated. Refused if larger than `MaxTextureKB` compressed; the receiver also refuses anything over 1024 px a side or `MaxTextureKB`, checks that the inflated pixels give the id, and scales what's bigger than its own `MaxTextureSide` down for painting.
- **Messages** (`TexShare.cs`): `SuitTailor.TexWant` (an id) and `SuitTailor.TexPart` (id, width, height, total size, offset, then up to 4 KB of data), `ReliableFragmentedSequenced`, at most 4 chunks a frame. Clients only talk to the host: a client that paints a design with an id it doesn't have asks the host; the host sends it if it has it, otherwise asks the players whose worn or saved designs use it (`TexShare.Hint`; everyone, if nobody is known), then passes it to everyone who asked. Unanswered asks are repeated after 20 s, up to 3 times; a sender leaving mid-transfer makes the host ask someone else.
- **Cache:** received textures are kept in memory by id (at most 128), so the same one is never sent to the same player twice, and in `SuitTailor/texture-cache/<hash>.stx` if `DiskCache` is on (at most 200 files, oldest dropped; checked against the id when read).
- **Late joiners** get the codes in the join-time tables and ask for the textures like anyone else; the host keeps every texture it has passed on, so it can send it even after its owner left.
- **Repainting:** `Painter.Request` notes which ids a design was painted without and asks for them. When one arrives (`TexShare.Arrived` → `Painter.TextureArrived`) the design is painted again and the new pixels go into the **same material**, so everything showing it updates at once: the player model, dead bodies, Masked, the rack's shared suits, and renderers other mods painted through `Api.Paint` (Crew Expendable's bodies). Armor Tailor 0.1.1 does the same for armor looks.
- Players on 0.5.1 or older see a shared texture's part in colour 1, as before.

### Integrations

- **MoreCompany** (soft, 0.3.0): with it, the designer is a tab in its cosmetics screen and Suit Tailor adds no button. Built against MoreCompany with a publicized reference (`CosmeticRegistry.cosmeticGUIGlobalScale`, `displayGuy`), used only in `Compat/MoreCompanyUi.cs`, whose methods are NoInlining and run only when `Chainloader.PluginInfos` has MoreCompany, so the DLL loads without it.
- **More Suits** (soft): only orders loading, so More Suits' suits keep their places before the Tailored Suit and the shared slots are appended. **TooManySuits** pages the rack; shared suits are on its last pages.
- **Crew Expendable** calls `SuitTailor.Api` to dress dead earlier crews in presets or saved designs.
- **LethalConfig** (soft): registers the config entry through reflection; nothing happens without it.
- **DawnLib** (soft, 0.4.0): DawnLib takes stock of every unlockable in its own `StartOfRound.Start` prefix and warned "Unlockable Shared suit N has no shop selection node and is not already unlocked" for each of the 64 shared-suit slots. Just before that (same prefix as the slots are added), `Compat/DawnLibCompat.cs` registers each slot with `DawnLib.DefineUnlockable` under the key `suit_tailor:shared_suit_N`, cost 0, then sets the slot's `shopSelectionNode` back to null: DawnLib gives an unlockable that isn't unlocked a shop node, and the game would then put it in the ship-decor rotation. DawnLib's own store list only shows `alwaysInStock` unlockables, and its save only writes unlocked ones, so the slots never appear in the store or the save. Only the NoInlining method there mentions DawnLib's types; built against DawnLib 0.9.27.

### `SuitTailor.Api`

```csharp
public const string SuitName;                          // "Tailored Suit"
public static string[] GetDesigns(bool includeSaved);  // preset share codes, plus this PC's saved suits if includeSaved
public static bool Paint(Renderer renderer, string code); // paints soon after; false if the code can't be read or the game's suit hasn't loaded
public static void AddTab(string label, Func<RectTransform, Transform, Action<bool>> build); // 0.5.0: a tab next to Suits; call from Awake
public const string MaterialPrefix;                    // 0.6.1: "SuitTailor": every material and texture Suit Tailor makes starts with it
public static bool IsPaintedSuit(Material material);   // 0.6.1: one of the painted suits in the cache (made in code: don't free its textures)
```

`AddTab`: each time a tailor screen is built (MoreCompany's cosmetics screen, or Suit Tailor's own screen, which then gets tabs too), `build` receives an empty 600 x 480 panel where the designer sits and the preview model's root (or null), and returns what to call when the tab is shown (true) or hidden (false).

Call from the main thread.

## Patched game methods

Since 0.4.1 the quick menu's own button (no MoreCompany) is not patched in: a small component on the button's canvas watches `QuickMenuManager.isMenuOpen` each frame and shows or hides the button (and closes the designer) when it changes.

13 Harmony patches on 11 methods (14 on 13 in 0.4.0; 0.4.1 took two out and 0.5.1 added one; the 0.2.1 list was generated on 2026-12-02 from the release DLL in `release/SuitTailor-0.2.1.zip` with a Mono.Cecil inventory of every Harmony attribute, manual `Harmony.Patch` call and MonoMod hook, then checked against the source; the 0.3.0 and later rows were added from the source and checked against every `HarmonyPatch` attribute in it on 2026-12-06). There are no transpilers, no prefixes that skip the original and no MonoMod hooks; the MoreCompany patch is applied by hand (`Harmony.Patch`) and only when MoreCompany is installed.

| Type::Method | Patch kind | Can skip original? | Why |
|---|---|---|---|
| `StartOfRound::Start` | Prefix (`RegisterSuitPatch`, priority Low) | No (returns void) | Appends the Tailored Suit and the 64 shared-suit slots to `unlockablesList` before the ship's suits are spawned, after More Suits has added its own. Also takes the game's suit material as the paint template. |
| `StartOfRound::Start` | Postfix (`RegisterSuitPatch`) | No | Registers the named-message handlers and join/leave callbacks, sends this player's design, paints the rack suit. |
| `UnlockableSuit::SwitchSuitForPlayer` | Postfix (`SwitchSuitPatch`) | No | When the new suit is the Tailored Suit, paints that player in their design. When it is a shared suit slot still waiting for its paint (0.6.1), paints the slot now. |
| `UnlockableSuit::SwitchSuitToThis` | Prefix (`WearAgainPatch`, 0.4.0) | No (returns void) | Clicking the Tailored Suit or a shared suit you already wear puts it on again and repaints it on every screen (the game ignores that click). |
| `UnlockableSuit::SwitchSuitToThis` | Postfix (`SuitChosenPatch`, 0.5.1) | No | The local player chose a suit on the rack: with Suit Saver installed, remembers it if it is a shared suit, and stops waiting to put the last one back on. |
| `StartOfRound::PositionSuitsOnRack` | Postfix (`RackSuitPatch`) | No | Suits are re-hung after they spawn or one is bought; repaints the rack copy in the local design. |
| `StartOfRound::SyncShipUnlockablesClientRpc` | Postfix (`SyncSuitsPatch`, 0.4.0) | No | When a player joins, the game ends this sync by setting each player's model straight to the suit's plain material; repaints everyone in the Tailored Suit. |
| `GameNetcodeStuff.PlayerControllerB::SpawnDeadBody` | Postfix (`DeadBodyPatch`) | No | Paints the new body in the player's design. |
| `MaskedPlayerEnemy::SetSuit` | Postfix (`MaskedSuitPatch`) | No | A Masked copying a player in the Tailored Suit gets that player's own paint. |
| `MaskedPlayerEnemy::SetEnemyOutside` | Postfix (`MaskedOutsidePatch`) | No | Paints again once the Masked knows whose suit it wears (the game sets `mimickingPlayer` after `SetSuit`). |
| `MoreCompany.Cosmetics.CosmeticRegistry::SpawnCosmeticGUI` | Postfix (`MoreCompanyUi.AfterSpawnGui`, manual, only with MoreCompany) | No | MoreCompany method, not the game's: adds the Suits tab to its cosmetics screen. |
| `MenuManager::Start` | Postfix (`OwnMenuMainMenuPatch`) | No | Without MoreCompany: builds the main menu's button and screen (not in the init scene). |
| `QuickMenuManager::Start` | Postfix (`OwnMenuQuickMenuPatch`) | No | Without MoreCompany: builds the in-game button and screen on the HUD canvas. |

Other game state it touches without patching: `StartOfRound.unlockablesList`, `UnlockableSuit.suitRenderer` / `syncedSuitID`, the player's `thisPlayerModel*` renderers, `DeadBodyInfo` renderers, `MaskedPlayerEnemy.rendererLOD0-2`, `NetworkManager.CustomMessagingManager` and its client connect/disconnect callbacks.

## Building

- **Requirements:** .NET SDK, the game installed in the default Steam folder, and a Thunderstore Mod Manager profile with BepInEx and MoreCompany (MoreCompany is only needed to build, not to run; the csproj reads them from the `HomeBase-dev` profile; change `Profile` and `GameManaged` for your machine). `BepInEx.AssemblyPublicizer.MSBuild` publicizes `Assembly-CSharp` and MoreCompany at build time.
- **Build:** `dotnet build -c Release` in `src/SuitTailor`. After each build the `DeployToProfile` target copies the DLL into a test profile (`TestProfile` in the csproj, `CE-SelfTest-Mods`), and does nothing if `Lethal Company.exe` is running. To build without installing anywhere, change `TestProfile` or build with `-p:TestProfile=<scratch folder>`.
- **Configurations:** Debug adds the in-game self-tests in `Tests/` (`--st-selftest`: shared suits and, without MoreCompany, the quick-menu button, on host and client; `--st-ui`: the main-menu button and screen, run with `sh tools/ui_test.sh <MP-profile>`). Release removes `Tests/**` and the `#if DEBUG` calls; Release (no PDB, so no local paths in the DLL) is what ships.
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
- [2026-12-03, our six mods together](test-logs/2026-12-03-automated-2client-lan-our-six-mods/summary.md): PASS.
- [2026-12-03, 0.3.0 without MoreCompany](test-logs/2026-12-03-automated-2client-lan-st030-no-morecompany/summary.md) (More Suits + TooManySuits): Suit Tailor's own self-test, 22 of 22 on host and client: shared suits on the rack (painted, named, last, up and down as suits are saved and dropped, the client wearing one is drawn in it on the host) and the quick-menu button and screen.
- [2026-12-03, 0.3.0 with MoreCompany](test-logs/2026-12-03-automated-2client-lan-st030-with-morecompany/summary.md): 14 of 14 on host and client, and the Suits tab was added to MoreCompany's screen.
- [2026-12-06, 0.4.0 with the Core essentials](test-logs/2026-12-06-automated-2client-lan-0.4.0/summary.md) (MoreCompany, Modpack Harmonizer and the rest, More Suits, TooManySuits, DawnLib): 32 of 32 on host and client, 0 differences, Blame Finder found no errors from mod code. New: clicking the Tailored Suit while already wearing it (in the plain look) puts it on painted on both screens; Masked copying the host wear the host's paint even right after the other player's design was painted, in the game's order and in Mirage's.
- Main menu without MoreCompany (`--st-ui`, one copy): 6 of 6, button in the lower right, opens the designer, preview model in the worn suit, closes. With 0.3.1: 14 of 14, adding the skeleton mask, the preview showing white bones on a black suit, and for glow on bones only / suit only / both: the share code keeps the choice, and painting makes only that colour glow.

### Not tested

- Anything with a second human player: seeing each other's designs, players joining late, a player without the mod seeing the plain orange suit, and share codes passed between two people.
- Designs on dead player bodies and on Masked copying a player, in a real game.
- Each 0.2.0 feature on its own (custom textures, gloves and boots, tank bands, mask filters, Random). Only glow and the main-menu tab are recorded as checked.
- Changing suits from the quick menu mid-game, and the suit on the rack alongside More Suits or TooManySuits (they were installed in the full-pack test, which checked suits on bodies, not the rack).

<details><summary>Every test run (33)</summary>

These are our own automated checks, plus hand play where the rows say so, with one player or two automated copies of the game. Nobody has played it in multiplayer yet.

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

</details>

## Known limits

- The Tailored Suit's place in the unlockables list must match between host and clients. It is appended after the other suits, so everyone needs the same suit mods (as with any suit mod).
- One Tailored Suit on the rack; the rack copy always shows the local player's design.
- Up to 64 shared suits at once (extras wait for a free slot). Everyone needs Suit Tailor 0.3.0 for the slots to line up; players without it see the shared suits as orange suits.
- Players without the mod see the plain orange suit. A custom texture shows in colour 1 until it has arrived, and stays so for players on 0.5.1 or older or with `ReceiveTextures` off.
- Painting takes a moment on a worker thread; a player can show the previous material briefly.
- With MoreCompany, the main menu's preview uses MoreCompany's display model, which can't glow; glow shows in a lobby.
- Several mods (Crest, Outpost 31, FNAF Moon, Wesley's Enemy Variants, Blood Witch, Lategame Upgrades, found 2026-12-04) load their own copy of the suit material, also called `DefaultPlayerSuit`, with a copy of the shader that lacks the glow variant. When more than one is loaded on the main menu, the menu preview paints without glow; in a lobby the rack's own suit material is always used (`Painter.TemplateFrom`).
- The region map is baked from the v81 player model. If the game's suit texture layout changes, `regions.bin` must be rebuilt.

## Licence and credits

GPL-3.0, like Company R&D. Presets come from Company R&D's robot palettes. The Skeleton pattern's bone shapes come from [More Suits](https://github.com/x753/Lethal-Company-More-Suits)' skeleton suit by x753 (MIT; notice in [CREDITS.md](CREDITS.md), shipped in the package). With [MoreCompany](https://thunderstore.io/c/lethal-company/p/notnotnotswipez/MoreCompany/) (by notnotnotswipez) the designer is built into its cosmetics screen, and without it Suit Tailor's own button sits where MoreCompany's does (our own code and picture); the Tailored Suit is added the way More Suits adds suits.

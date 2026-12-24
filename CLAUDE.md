# Suit Tailor (LC_SuitTailor) — read this first

A Lethal Company mod by the user: a suit designer in a Suits tab of MoreCompany's cosmetics screen, or (0.3.0, without MoreCompany) behind its own lower-right button; plus every player's saved suits on the rack. Started 2026-11-27.

- **Repo:** github.com/9-7-8/LC_SuitTailor (her LC repos all start with `LC_`). Commit **and push** after every set of changes, only when the build succeeds.
- **Thunderstore:** `9_7_8-SuitTailor`, https://thunderstore.io/c/lethal-company/p/9_7_8/SuitTailor/ — 0.1.0 and 0.2.0 released 2026-11-27, 0.2.1 on 2026-11-28 (categories AI Generated, Suits, Cosmetics, BepInEx, Mods), each with a GitHub release. Upload like Company R&D: old.thunderstore.io upload form, team 9_7_8.
- **Release:** `python -I tools/package_release.py` → `release/SuitTailor-<version>.zip` (Thunderstore name `SuitTailor`, dep BepInExPack only since 0.3.0; MoreCompany is soft). Store page text is `release/README.md`.
- **Store page:** The user wants SEO-rich wording on Thunderstore (suit, suits, custom suit, suit customization, suit colors, skins, cosmetics, MoreCompany) so suit-mod searches find it (2026-11-27).
- **Build:** `dotnet build -c Release` in `src/SuitTailor` copies it to the CE-SelfTest-Mods profile (`TestProfile` in the csproj), never while the game runs. Never put a build in a real modpack (2026.11.27.01 or HomeBase-dev): those get the released version from the mod manager (the user, 2026-11-28).
- **Logs:** lines tagged `[ST]` in `BepInEx/LogOutput.log` of the profile.

## Map
| Path | What |
|---|---|
| `src/SuitTailor/Designs/` | A design and its share code (`Design.cs`, `Design.ShareCode.cs`: `ST1-` + base64url), `Part`, `Pattern`, `PresetJson`; `Library.cs`: saved designs (`%USERPROFILE%/AppData/LocalLow/ZeekerssRBLX/Lethal Company/SuitTailor/designs.json`) and presets |
| `src/SuitTailor/Painting/` | `Painter` partials (cache, Template, Preview, Materials, Paint on a worker thread), `RegionMap` (regions.bin), `PixelMath`, `Textures` (the textures folder), `Pump` |
| `src/SuitTailor/Suits/` | `Suits.cs`: the "Tailored Suit" rack unlockable, applies designs to players, bodies, Masked; `SuitPatches.cs`: its game patches, one class per method |
| `src/SuitTailor/Suits/SharedSuits.cs` | Saved suits of everyone in the lobby on the rack (64 slots; host decides) |
| `src/SuitTailor/Tests/` | Debug-only self-tests: `--st-selftest` (2 clients via modpack-builder lan.py), `--st-ui` (`sh tools/ui_test.sh MP-<profile>`) |
| `src/SuitTailor/Api.cs` | For other mods (Crew Expendable uses it): designs as share codes, and painting one onto a renderer. Don't rename anything in it |
| `src/SuitTailor/Network/Net.cs` | Named messages: everyone's worn design, host relays |
| `src/SuitTailor/Network/TexShare.cs` | Custom textures sent to the lobby (0.6.0): ids from pixels (never file names), chunked via the host, memory + disk cache; `Painter.TextureArrived` repaints in place |
| `src/SuitTailor/UI/` | The UI inside MoreCompany's screen: `TailorTab` partials (Layout, List, Editor, PatternDropdown, Actions), `OwnMenu` + `PreviewModel` (own button/screen without MoreCompany; MoreCompany-typed code only in `Compat/MoreCompanyUi.cs`), `Ui`/`UiButton` helpers, `ColorPicker`, `Widgets/` |
| `tools/bake_regions.py` | Builds `Resources/regions.bin` from the game's player model |
| `tools/make_presets.py` | 164 presets from Company R&D's `palettes.json` (panels → suit, metal → helmet, trim → straps, visor = trim translucent, backpack = metal + trim) |
| `tools/paint_preview.py`, `tools/render_preview.py` | Offline renders of suits |
| `TESTING.md` | What still needs checking in game, and every test run (moved out of the READMEs 2026-12-02) |

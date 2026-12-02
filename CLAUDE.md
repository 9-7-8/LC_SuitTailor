# Suit Tailor (LC_SuitTailor) — read this first

A Lethal Company mod by the user: a suit designer in a Suits tab of MoreCompany's cosmetics screen. Started 2026-11-27.

- **Repo:** github.com/9-7-8/LC_SuitTailor (her LC repos all start with `LC_`). Commit **and push** after every set of changes, only when the build succeeds.
- **Thunderstore:** `9_7_8-SuitTailor`, https://thunderstore.io/c/lethal-company/p/9_7_8/SuitTailor/ — 0.1.0 and 0.2.0 released 2026-11-27, 0.2.1 on 2026-11-28 (categories AI Generated, Suits, Cosmetics, BepInEx, Mods), each with a GitHub release. Upload like Company R&D: old.thunderstore.io upload form, team 9_7_8.
- **Release:** `python -I tools/package_release.py` → `release/SuitTailor-<version>.zip` (Thunderstore name `SuitTailor`, deps BepInExPack + MoreCompany). Store page text is `release/README.md`.
- **Store page:** The user wants SEO-rich wording on Thunderstore (suit, suits, custom suit, suit customization, suit colors, skins, cosmetics, MoreCompany) so suit-mod searches find it (2026-11-27).
- **Build:** `dotnet build -c Release` in `src/SuitTailor` copies it to the CE-SelfTest-Mods profile (`TestProfile` in the csproj), never while the game runs. Never put a build in a real modpack (2026.11.27.01 or HomeBase-dev): those get the released version from the mod manager (the user, 2026-11-28).
- **Logs:** lines tagged `[ST]` in `BepInEx/LogOutput.log` of the profile.

## Map
| Path | What |
|---|---|
| `src/SuitTailor/Design.cs` | A design and its share code (`ST1-` + base64url) |
| `src/SuitTailor/Library.cs` | Saved designs (`%USERPROFILE%/AppData/LocalLow/ZeekerssRBLX/Lethal Company/SuitTailor/designs.json`) and presets |
| `src/SuitTailor/Painter.cs` | Paints textures from designs (worker thread), cache and live preview |
| `src/SuitTailor/Suits.cs` | The "Tailored Suit" rack unlockable; applies designs to players, bodies, Masked |
| `src/SuitTailor/Api.cs` | For other mods (Crew Expendable uses it): designs as share codes, and painting one onto a renderer. Don't rename anything in it |
| `src/SuitTailor/Net.cs` | Named messages: everyone's worn design, host relays |
| `src/SuitTailor/TailorTab.cs`, `UiKit.cs`, `ColorPicker.cs` | The UI inside MoreCompany's screen |
| `tools/bake_regions.py` | Builds `Resources/regions.bin` from the game's player model |
| `tools/make_presets.py` | 164 presets from Company R&D's `palettes.json` (panels → suit, metal → helmet, trim → straps, visor = trim translucent, backpack = metal + trim) |
| `tools/paint_preview.py`, `tools/render_preview.py` | Offline renders of suits |
| `TESTING.md` | What still needs checking in game, and every test run (moved out of the READMEs 2026-12-02) |

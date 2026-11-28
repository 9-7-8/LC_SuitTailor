"""python -I tools/package_release.py
Builds the Thunderstore package release/SuitTailor-<version>.zip: manifest.json, icon.png, README.md (the player
README in release/), CHANGELOG.md, LICENSE and plugins/SuitTailor/SuitTailor.dll. Build the DLL first
(dotnet build -c Release in src/SuitTailor)."""
import json, os, re, zipfile

R = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
plugin = open(os.path.join(R, "src/SuitTailor/Plugin.cs"), encoding="utf-8").read()
version = re.search(r'Version = "([0-9.]+)"', plugin).group(1)
csproj = open(os.path.join(R, "src/SuitTailor/SuitTailor.csproj"), encoding="utf-8").read()
assert f"<Version>{version}</Version>" in csproj, "Plugin.cs and the csproj disagree on the version"

manifest = {
    "name": "SuitTailor",
    "version_number": version,
    "website_url": "https://github.com/9-7-8/LC_SuitTailor",
    "description": "Design your own suit in a new Suits tab of MoreCompany's cosmetics screen: colours and stripes or checks for every part, saved designs, share codes and 164 presets. Wear it with the Tailored Suit; works in multiplayer.",
    "dependencies": ["BepInEx-BepInExPack-5.4.2305", "notnotnotswipez-MoreCompany-1.14.0"],
}
assert len(manifest["description"]) <= 250, len(manifest["description"])

dll = os.path.join(R, "src/SuitTailor/bin/Release/netstandard2.1/SuitTailor.dll")
for f in (dll, os.path.join(R, "release/icon.png"), os.path.join(R, "release/README.md"), os.path.join(R, "release/CHANGELOG.md")):
    assert os.path.exists(f), f

out = os.path.join(R, "release", f"SuitTailor-{version}.zip")
with zipfile.ZipFile(out, "w", zipfile.ZIP_DEFLATED) as z:
    z.writestr("manifest.json", json.dumps(manifest, indent=2))
    z.write(os.path.join(R, "release/icon.png"), "icon.png")
    z.write(os.path.join(R, "release/README.md"), "README.md")
    z.write(os.path.join(R, "release/CHANGELOG.md"), "CHANGELOG.md")
    z.write(os.path.join(R, "LICENSE"), "LICENSE")
    z.write(dll, "plugins/SuitTailor/SuitTailor.dll")
print("PACKAGE", out, os.path.getsize(out) // 1024, "KB")
for i in zipfile.ZipFile(out).infolist(): print("  ", i.filename, i.file_size)

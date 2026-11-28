#!/bin/sh
# Waits for Lethal Company to close, then copies the built SuitTailor.dll into the test profiles.
# Usage: sh tools/install_when_closed.sh [profile ...]   (default: HomeBase-dev 2026.11.27.01)
DLL="$(dirname "$0")/../src/SuitTailor/bin/Release/netstandard2.1/SuitTailor.dll"
BASE="$APPDATA/Thunderstore Mod Manager/DataFolder/LethalCompany/profiles"
[ $# -eq 0 ] && set -- HomeBase-dev 2026.11.27.01
while tasklist //FI "IMAGENAME eq Lethal Company.exe" //NH | grep -qi "lethal company"; do sleep 5; done
for p in "$@"; do
  mkdir -p "$BASE/$p/BepInEx/plugins/9_7_8-SuitTailor"
  cp "$DLL" "$BASE/$p/BepInEx/plugins/9_7_8-SuitTailor/" && echo "installed into $p"
done

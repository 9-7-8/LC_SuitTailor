#!/bin/sh
# Waits for Lethal Company to close, then copies the built SuitTailor.dll into test profiles.
# Usage: sh tools/install_when_closed.sh [profile ...]   (default: CE-SelfTest-Mods)
# Only for testing: real modpacks (2026.11.27.01 and HomeBase-dev) get the released version from the mod manager.
DLL="$(dirname "$0")/../src/SuitTailor/bin/Release/netstandard2.1/SuitTailor.dll"
BASE="$APPDATA/Thunderstore Mod Manager/DataFolder/LethalCompany/profiles"
[ $# -eq 0 ] && set -- CE-SelfTest-Mods
for p in "$@"; do
  case "$p" in
    *SelfTest*|*-Test) ;;
    *) echo "$p isn't a test profile, so nothing was installed. Update it in the mod manager instead."; exit 1 ;;
  esac
done
while tasklist //FI "IMAGENAME eq Lethal Company.exe" //NH | grep -qi "lethal company"; do sleep 5; done
for p in "$@"; do
  [ -d "$BASE/$p" ] || { echo "no profile called $p"; continue; }
  # where the test profiles have it, so there's only ever one copy
  mkdir -p "$BASE/$p/BepInEx/plugins/SuitTailor"
  cp "$DLL" "$BASE/$p/BepInEx/plugins/SuitTailor/" && echo "installed into $p"
done

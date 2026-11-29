#!/bin/sh
# Waits for Lethal Company to close, then copies the built SuitTailor.dll into test profiles.
# Usage: sh tools/install_when_closed.sh [profile ...]   (default: HomeBase-dev)
# Only for testing: real modpacks (named by date, like 2026.11.27.01) get the released version from the mod manager.
DLL="$(dirname "$0")/../src/SuitTailor/bin/Release/netstandard2.1/SuitTailor.dll"
BASE="$APPDATA/Thunderstore Mod Manager/DataFolder/LethalCompany/profiles"
[ $# -eq 0 ] && set -- HomeBase-dev
for p in "$@"; do
  case "$p" in
    HomeBase-dev|HomeBase-dev2|*SelfTest*|*-Test) ;;
    *) echo "$p isn't a test profile, so nothing was installed. Update it in the mod manager instead."; exit 1 ;;
  esac
done
while tasklist //FI "IMAGENAME eq Lethal Company.exe" //NH | grep -qi "lethal company"; do sleep 5; done
for p in "$@"; do
  [ -d "$BASE/$p" ] || { echo "no profile called $p"; continue; }
  # where its package puts it, so there's only ever one copy
  mkdir -p "$BASE/$p/BepInEx/plugins/9_7_8-SuitTailor/SuitTailor"
  cp "$DLL" "$BASE/$p/BepInEx/plugins/9_7_8-SuitTailor/SuitTailor/" && echo "installed into $p"
done

#!/bin/sh
# Suit Tailor's main-menu UI test (Debug build, --st-ui): starts one copy of Lethal Company with a test profile, without
# Steam (LAN mode, like modpack-builder/tools/smoketest/lan.py), waits for BepInEx/SuitTailor-uitest.txt, prints it.
# The game quits by itself when done; if it doesn't within 3 minutes, only the copy this script started is closed (by PID).
# Usage: sh tools/ui_test.sh <MP-profile>
PROFILE="$1"
case "$PROFILE" in MP-*) ;; *) echo "Only test profiles called MP-something"; exit 2 ;; esac
BASE="$APPDATA/Thunderstore Mod Manager/DataFolder/LethalCompany/profiles/$PROFILE"
GAME="/c/Program Files (x86)/Steam/steamapps/common/Lethal Company/Lethal Company.exe"
OUT="$BASE/BepInEx/SuitTailor-uitest.txt"
if tasklist //FI "IMAGENAME eq Lethal Company.exe" //NH | grep -qi "lethal company"; then echo "Lethal Company is already running: not starting."; exit 2; fi
# Her settings and saves are shared by every profile: snapshot them now, put them back when this script exits (guard.sh, 2026-12-07).
GUARD="$(dirname "$0")/../../modpack-builder/tools/smoketest/guard.sh"
if [ -f "$GUARD" ]; then . "$GUARD"; guard_begin || exit 4; else echo "WARNING: $GUARD not found, so her settings file is NOT protected"; fi
FREE=$(powershell -NoProfile -Command "[int]((Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory/1024)" | tr -d '\r')
echo "Memory available: $FREE MB"
[ "$FREE" -ge 5500 ] || { echo "Not enough memory: not starting."; exit 3; }
rm -f "$OUT" "$BASE/BepInEx/"SuitTailor-*.png
# Blame Finder in every mod test (her rule, 2026-12-05); skipped with MB_NO_BLAME=1
[ -f "$(dirname "$0")/../../blame-finder/tools/add-to-profile.sh" ] && sh "$(dirname "$0")/../../blame-finder/tools/add-to-profile.sh" "$BASE"
PRELOADER="$(cygpath -w "$BASE/BepInEx/core/BepInEx.Preloader.dll")"
cd "$(dirname "$GAME")"
"$GAME" --doorstop-enabled true --doorstop-target-assembly "$PRELOADER" --st-ui -screen-fullscreen 0 -screen-width 1600 -screen-height 900 >/dev/null 2>&1 &
PID=$!
WINPID=$(ps -p $PID -o winpid= 2>/dev/null | tr -d ' ')
for i in $(seq 1 90); do
  sleep 2
  if [ -f "$OUT" ] && ! head -1 "$OUT" | grep -q RUNNING; then break; fi
  kill -0 $PID 2>/dev/null || break
done
sleep 3
if kill -0 $PID 2>/dev/null; then echo "still open: closing the copy this script started"; [ -n "$WINPID" ] && taskkill //PID "$WINPID" //T //F >/dev/null 2>&1; kill $PID 2>/dev/null; fi
cat "$OUT" 2>/dev/null || echo "no result"

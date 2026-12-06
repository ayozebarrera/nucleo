#!/usr/bin/env bash
# Builds the Windows (x64, Mono) player into Builds/Windows/HeartOfTellur/ and zips it to Builds/Windows/HeartOfTellur-windows.zip.
# Cross-built from the Mac (IL2CPP for Windows would need a Windows host). Close the Editor first: project lock.
# Usage: tools/build/build-windows.sh
set -euo pipefail
ROOT="$(cd "$(dirname "$0")/../.." && pwd)"
UNITY="${UNITY:-/Applications/Unity/Hub/Editor/6000.6.8f1/Unity.app/Contents/MacOS/Unity}"
DIR="$ROOT/Builds/Windows/HeartOfTellur"
ZIP="$ROOT/Builds/Windows/HeartOfTellur-windows.zip"
LOG="$ROOT/Builds/build-windows.log"
mkdir -p "$ROOT/Builds/Windows"
[[ -d "$DIR" ]] && rm -rf "${DIR:?}"
set +e
"$UNITY" -batchmode -nographics -projectPath "$ROOT" -buildTarget Win64 \
  -executeMethod Nucleo.EditorTools.NucleoBuild.BuildWindows -quit -logFile "$LOG"
CODE=$?
set -e
grep -E "\[NucleoBuild\]|error CS|Shader error|shader error" "$LOG" || true
[[ $CODE -eq 0 ]] || exit $CODE
[[ -f "$DIR/Heart of Tellur.exe" && -d "$DIR/Heart of Tellur_Data" ]] || { echo "missing exe or _Data in $DIR"; exit 1; }
# Burst/debug side folders are never shipped to players ("..._BackUpThisFolder_ButDontShipItWithYourGame").
find "$DIR" -maxdepth 1 -type d \( -name "*_BackUpThisFolder_ButDontShipItWithYourGame" -o -name "*_BurstDebugInformation_DoNotShip" \) -exec rm -rf {} +
[[ -f "$ZIP" ]] && rm -f "${ZIP:?}"
(cd "$ROOT/Builds/Windows" && zip -qr -X "$ZIP" "HeartOfTellur")
du -sh "$DIR" "$ZIP"

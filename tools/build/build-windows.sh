#!/usr/bin/env bash
# Builds the Windows (x64, Mono) player into Builds/Windows/HeartOfTellur/ and zips it to Builds/Windows/HeartOfTellur-windows.zip.
# Cross-built from the Mac (IL2CPP for Windows would need a Windows host). Close the Editor first: project lock.
# Usage: tools/build/build-windows.sh [--demo]
#   --demo  the free demo (NUCLEO_DEMO; design/lanzamiento/demo.md): Builds/Windows-demo/HeartOfTellurDemo/ and
#           Builds/Windows-demo/HeartOfTellurDemo-windows.zip
set -euo pipefail
ROOT="$(cd "$(dirname "$0")/../.." && pwd)"
UNITY="${UNITY:-/Applications/Unity/Hub/Editor/6000.6.8f1/Unity.app/Contents/MacOS/Unity}"
BASE="$ROOT/Builds/Windows"; NAME="HeartOfTellur"; EXE="Heart of Tellur"; EXTRA=()
[[ "${1:-}" == "--demo" ]] && { BASE="$ROOT/Builds/Windows-demo"; NAME="HeartOfTellurDemo"; EXE="Heart of Tellur Demo"; EXTRA=(-nucleoDemo); }
DIR="$BASE/$NAME"
ZIP="$BASE/$NAME-windows.zip"
LOG="$ROOT/Builds/build-windows.log"
mkdir -p "$BASE"
[[ -d "$DIR" ]] && rm -rf "${DIR:?}"
set +e
"$UNITY" -batchmode -nographics -projectPath "$ROOT" -buildTarget Win64 \
  -executeMethod Nucleo.EditorTools.NucleoBuild.BuildWindows ${EXTRA[@]+"${EXTRA[@]}"} -quit -logFile "$LOG"
CODE=$?
set -e
grep -E "\[NucleoBuild\]|error CS|Shader error|shader error" "$LOG" || true
[[ $CODE -eq 0 ]] || exit $CODE
[[ -f "$DIR/$EXE.exe" && -d "$DIR/${EXE}_Data" ]] || { echo "missing exe or _Data in $DIR"; exit 1; }
# Burst/debug side folders are never shipped to players ("..._BackUpThisFolder_ButDontShipItWithYourGame").
find "$DIR" -maxdepth 1 -type d \( -name "*_BackUpThisFolder_ButDontShipItWithYourGame" -o -name "*_BurstDebugInformation_DoNotShip" \) -exec rm -rf {} +
[[ -f "$ZIP" ]] && rm -f "${ZIP:?}"
(cd "$BASE" && zip -qr -X "$ZIP" "$NAME")
du -sh "$DIR" "$ZIP"

#!/usr/bin/env bash
# Builds Builds/macOS/Nucleo.app (regenerates the VisualTest scene first). Adapted from The Pilgrim's Penance.
# Usage: tools/build/build-macos.sh [--test]   (close the Editor first: project lock)
#   --test  builds Builds/macOS-test/Nucleo.app instead (never touches the app the developer may be playing)
set -euo pipefail
ROOT="$(cd "$(dirname "$0")/../.." && pwd)"
UNITY="${UNITY:-/Applications/Unity/Hub/Editor/6000.6.8f1/Unity.app/Contents/MacOS/Unity}"
mkdir -p "$ROOT/Builds"
OUT=(); APPDIR="$ROOT/Builds/macOS/Nucleo.app"
[[ "${1:-}" == "--test" ]] && { OUT=(-nucleoBuildOut "Builds/macOS-test/Nucleo.app"); APPDIR="$ROOT/Builds/macOS-test/Nucleo.app"; }
LOG="$ROOT/Builds/build-macos.log"
set +e
"$UNITY" -batchmode -nographics -projectPath "$ROOT" -buildTarget OSXUniversal \
  -executeMethod Nucleo.EditorTools.NucleoBuild.BuildMacOS ${OUT[@]+"${OUT[@]}"} -quit -logFile "$LOG"
CODE=$?
set -e
grep -E "\[NucleoBuild\]|error CS|Shader error|shader error" "$LOG" || true
[[ $CODE -eq 0 ]] && du -sh "$APPDIR"
exit $CODE
